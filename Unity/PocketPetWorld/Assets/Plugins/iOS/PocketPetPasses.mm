// What the graphics chip spends a picture on. A picture is drawn in passes (the shadows, the world, the finishing
// touches, the buttons), and the chip can note the time at which it starts and ends the corners and the dots of each one.
// PerfLog has it do that for a few pictures now and then, and perf.txt gets one CHIP PASSES line. The chip changes its
// own speed all the time, so it's the shares that count, not the milliseconds.
#import <Foundation/Foundation.h>
#import <Metal/Metal.h>
#import <objc/runtime.h>
#import <os/lock.h>
#include <algorithm>
#include <map>
#include <string>
#include <vector>

#if !__has_feature(objc_arc)
#error Compile this with ARC
#endif

static const NSUInteger Most = 512;       // passes in one look; four times each
typedef id<MTLRenderCommandEncoder> (*NewPass)(id, SEL, MTLRenderPassDescriptor *);

static NewPass engines = NULL;
static id<MTLDevice> chip;
static id<MTLCounterSampleBuffer> times;
static os_unfair_lock lock = OS_UNFAIR_LOCK_INIT;
static bool looking = false;
static std::vector<std::string> passes;   // what each one draws on, in order
static MTLTimestamp cpuFrom, gpuFrom;

/// "2048x2048 depth" is a shadow picture, "1966x904 x4 2 colors + depth" the world.
static std::string DrawsOn(MTLRenderPassDescriptor *d)
{
    id<MTLTexture> first = nil, depth = d.depthAttachment.texture; int colors = 0;
    for (NSUInteger i = 0; i < 8; i++) { id<MTLTexture> t = d.colorAttachments[i].texture; if (t) { colors++; if (!first) first = t; } }
    id<MTLTexture> t = first ?: depth;
    if (!t) return "nothing";
    char words[96];
    NSUInteger level = first ? d.colorAttachments[0].level : d.depthAttachment.level;
    snprintf(words, sizeof(words), "%lux%lu", (unsigned long)std::max<NSUInteger>(1, t.width >> level), (unsigned long)std::max<NSUInteger>(1, t.height >> level));
    std::string s = words;
    if (t.sampleCount > 1) s += " x" + std::to_string(t.sampleCount);
    if (colors > 1) s += " " + std::to_string(colors) + " colors";
    if (first && depth) s += " + depth"; else if (!first) s += " depth";
    return s;
}

static id<MTLRenderCommandEncoder> Pass(id self, SEL how, MTLRenderPassDescriptor *d)
{
    id<MTLCounterSampleBuffer> into = nil; NSUInteger at = 0;
    os_unfair_lock_lock(&lock);
    if (looking && d && passes.size() < Most) { into = times; at = passes.size() * 4; passes.push_back(DrawsOn(d)); }
    os_unfair_lock_unlock(&lock);
    if (!into) return engines(self, how, d);
    MTLRenderPassSampleBufferAttachmentDescriptor *a = d.sampleBufferAttachments[0];
    a.sampleBuffer = into;
    a.startOfVertexSampleIndex = at; a.endOfVertexSampleIndex = at + 1;
    a.startOfFragmentSampleIndex = at + 2; a.endOfFragmentSampleIndex = at + 3;
    id<MTLRenderCommandEncoder> pass = engines(self, how, d);
    a.sampleBuffer = nil;                 // the engine uses its descriptors again
    return pass;
}

static bool Ready(void)
{
    static bool tried = false;
    if (tried) return times != nil;
    tried = true;
    chip = MTLCreateSystemDefaultDevice();
    if (![chip supportsCounterSampling:MTLCounterSamplingPointAtStageBoundary]) return false;
    id<MTLCounterSet> clock = nil;
    for (id<MTLCounterSet> s in chip.counterSets) if ([s.name isEqualToString:MTLCommonCounterSetTimestamp]) clock = s;
    if (!clock) return false;
    MTLCounterSampleBufferDescriptor *d = [MTLCounterSampleBufferDescriptor new];
    d.counterSet = clock; d.storageMode = MTLStorageModeShared; d.sampleCount = Most * 4;
    id<MTLCounterSampleBuffer> made = [chip newCounterSampleBufferWithDescriptor:d error:nil];
    @autoreleasepool
    {
        id<MTLCommandBuffer> one = [[chip newCommandQueue] commandBuffer];
        SEL how = @selector(renderCommandEncoderWithDescriptor:);
        Class c = object_getClass(one); Method m = one ? class_getInstanceMethod(c, how) : NULL;
        if (!m) return false;
        engines = (NewPass)method_getImplementation(m);
        if (!class_addMethod(c, how, (IMP)Pass, method_getTypeEncoding(m))) method_setImplementation(m, (IMP)Pass);
    }
    times = made;
    return times != nil;
}

/// 1 starts a look, 0 ends it. False if this phone can't.
extern "C" int PocketPetPassesLook(int start)
{
    if (!Ready()) return 0;
    os_unfair_lock_lock(&lock);
    if (start) { passes.clear(); [chip sampleTimestamps:&cpuFrom gpuTimestamp:&gpuFrom]; }
    looking = start != 0;
    os_unfair_lock_unlock(&lock);
    return 1;
}

/// The result, once the chip is through with those pictures (a second after the end is plenty). Milliseconds a picture.
extern "C" int PocketPetPassesRead(int pictures, char *words, int room)
{
    if (room < 1) return 0;
    words[0] = 0;
    std::vector<std::string> what;
    os_unfair_lock_lock(&lock); if (!looking) what.swap(passes); os_unfair_lock_unlock(&lock);
    if (!times || what.empty() || pictures < 1) return 0;
    MTLTimestamp cpu, gpu; [chip sampleTimestamps:&cpu gpuTimestamp:&gpu];
    double ms = gpu > gpuFrom ? (double)(cpu - cpuFrom) / (gpu - gpuFrom) / 1e6 : 1e-6;
    @autoreleasepool
    {
        NSData *got = [times resolveCounterRange:NSMakeRange(0, what.size() * 4)];
        if (got.length < what.size() * 4 * sizeof(MTLCounterResultTimestamp)) return 0;
        const MTLCounterResultTimestamp *t = (const MTLCounterResultTimestamp *)got.bytes;
        struct Sum { double corners = 0, dots = 0; int times = 0; };
        std::map<std::string, Sum> sums; double corners = 0, dots = 0;
        auto took = [&](size_t i) { uint64_t a = t[i].timestamp, b = t[i + 1].timestamp; return a == MTLCounterErrorValue || b == MTLCounterErrorValue || a == 0 || b <= a ? 0.0 : (b - a) * ms; };
        for (size_t i = 0; i < what.size(); i++)
        {
            double c = took(i * 4), d = took(i * 4 + 2); Sum &s = sums[what[i]];
            s.corners += c; s.dots += d; s.times++; corners += c; dots += d;
        }
        std::vector<std::pair<std::string, Sum>> list(sums.begin(), sums.end());
        std::sort(list.begin(), list.end(), [](auto &a, auto &b) { return a.second.corners + a.second.dots > b.second.corners + b.second.dots; });
        char line[160];
        snprintf(line, sizeof(line), "corners %.1f ms, dots %.1f ms in %.1f passes a picture: ", corners / pictures, dots / pictures, (double)what.size() / pictures);
        std::string all = line;
        for (size_t i = 0; i < list.size() && i < 14; i++)
        {
            Sum &s = list[i].second;
            snprintf(line, sizeof(line), "%s%s %.1f + %.1f (%.1f)", i ? ", " : "", list[i].first.c_str(), s.corners / pictures, s.dots / pictures, (double)s.times / pictures);
            all += line;
        }
        strlcpy(words, all.c_str(), room);
        return (int)strlen(words);
    }
}
