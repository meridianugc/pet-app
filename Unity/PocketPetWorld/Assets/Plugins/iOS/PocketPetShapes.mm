// Metal gives every buffer its own 16 KB pages, however small it is. The engine puts a shape's buffers together in
// bigger blocks only when no picture is being drawn at that moment; a shape that arrives while you play gets pages of
// its own, and the town is thousands of small shapes. Here those small buffers come out of shared blocks too.
// Nothing is drawn differently. Compiled with ARC, like every plugin. A method called "new..." hands its caller a
// reference to keep, so the function that stands in for one has to say so (NS_RETURNS_RETAINED), or the buffer would be
// let go of twice.
// Tools/metal/shapestest.mm runs this on a Mac (.github/workflows/metal.yml).
#import <Foundation/Foundation.h>
#import <Metal/Metal.h>
#import <objc/runtime.h>
#import <os/lock.h>
#include <TargetConditionals.h>
#include <string.h>
#include <vector>

#if !__has_feature(objc_arc)
#error Compile this with ARC
#endif

typedef id (*NewBuffer)(id, SEL, NSUInteger, MTLResourceOptions) NS_RETURNS_RETAINED;

static const NSUInteger Page = 16384, Largest = 32768, Block = 4 << 20;
static NewBuffer engines = NULL;
static bool on = false;
static os_unfair_lock lock = OS_UNFAIR_LOCK_INIT;
static std::vector<id<MTLHeap>> blocks;
static size_t current = 0;
static long long shared = 0, saved = 0, alone = 0, wasted = 0, failed = 0;

static NSUInteger Pages(NSUInteger length) { return (length + Page - 1) / Page * Page; }

static id<MTLHeap> NewBlock(id<MTLDevice> device)
{
    MTLHeapDescriptor *d = [MTLHeapDescriptor new];
    d.size = Block;
    d.storageMode = MTLStorageModeShared;
    d.cpuCacheMode = MTLCPUCacheModeDefaultCache;
    // Metal keeps the order of reads and writes right by itself, as it does for a buffer of its own.
    d.hazardTrackingMode = MTLHazardTrackingModeTracked;
    return [device newHeapWithDescriptor:d];
}

/// Called with the lock held. Nil if there's no room and no new block to be had.
static id FromBlock(id<MTLDevice> device, NSUInteger length, MTLResourceOptions options) NS_RETURNS_RETAINED;
static id FromBlock(id<MTLDevice> device, NSUInteger length, MTLResourceOptions options)
{
    MTLSizeAndAlign need = [device heapBufferSizeAndAlignWithLength:length options:options];
    // The last block that had room first, then the others: a shape put away leaves a gap somewhere.
    size_t n = blocks.size();
    for (size_t k = 0; k < n; k++)
    {
        size_t i = (current + k) % n;
        if ([blocks[i] maxAvailableSizeWithAlignment:need.align] < need.size) continue;
        id b = [blocks[i] newBufferWithLength:length options:options];
        if (b) { current = i; return b; }
    }
    id<MTLHeap> h = NewBlock(device);
    if (!h) return nil;
    blocks.push_back(h); current = blocks.size() - 1;
    return [h newBufferWithLength:length options:options];
}

static id Shared(id self, SEL how, NSUInteger length, MTLResourceOptions options) NS_RETURNS_RETAINED;
static id Shared(id self, SEL how, NSUInteger length, MTLResourceOptions options)
{
    // Only plain ones the processor and the graphics chip both see; anything special is left to the engine.
    bool small = length > 0 && length <= Largest, plain = options == MTLResourceStorageModeShared || options == (MTLResourceStorageModeShared | MTLResourceHazardTrackingModeTracked);
    if (!small || !plain || !on)
    {
        if (small) { os_unfair_lock_lock(&lock); alone++; wasted += Pages(length) - length; os_unfair_lock_unlock(&lock); }
        return engines(self, how, length, options);
    }
    os_unfair_lock_lock(&lock);
    id b = FromBlock((id<MTLDevice>)self, length, options);
    if (b) { shared++; saved += Pages(length) - length; } else failed++;
    os_unfair_lock_unlock(&lock);
    if (!b) return engines(self, how, length, options);
    // A buffer of its own starts empty too. Asking for its contents makes ARC hold on to it until the pool empties.
    @autoreleasepool { memset([(id<MTLBuffer>)b contents], 0, length); }
    return b;
}

/// share 0: only count what the engine asks for.
extern "C" void PocketPetShareSmallShapes(int share)
{
    // Off on phones for now: the first launch of TestFlight 410 with this on never reached its first line in the log, and
    // nothing says why yet. PocketPetReports.mm will. The Mac test keeps trying it.
#if TARGET_OS_IPHONE
    on = false;
#else
    on = share != 0;
#endif
    if (engines) return;
    id<MTLDevice> device = MTLCreateSystemDefaultDevice();
    if (!device) return;
    SEL how = @selector(newBufferWithLength:options:);
    Class c = object_getClass(device);
    Method m = class_getInstanceMethod(c, how);
    if (m)
    {
        engines = (NewBuffer)method_getImplementation(m);
        if (!class_addMethod(c, how, (IMP)Shared, method_getTypeEncoding(m))) method_setImplementation(m, (IMP)Shared);
    }
}

/// Gives back blocks that nothing uses any more. Call now and then.
extern "C" void PocketPetTidyShapes(void)
{
    os_unfair_lock_lock(&lock);
    for (size_t i = blocks.size(); i-- > 0;)
        if ([blocks[i] usedSize] == 0) blocks.erase(blocks.begin() + i);
    current = 0;
    os_unfair_lock_unlock(&lock);
}

/// 0 blocks, 1 bytes used in them, 2 buffers handed out of them so far, 3 bytes that saved so far, 4 small buffers with
/// pages of their own so far, 5 bytes those left empty, 6 times there was no room.
extern "C" long long PocketPetSmallShapes(int what)
{
    os_unfair_lock_lock(&lock);
    long long used = 0;
    if (what == 1) for (id<MTLHeap> h : blocks) used += [h usedSize];
    long long r = what == 0 ? (long long)blocks.size() : what == 1 ? used : what == 2 ? shared : what == 3 ? saved : what == 4 ? alone : what == 5 ? wasted : failed;
    os_unfair_lock_unlock(&lock);
    return r;
}
