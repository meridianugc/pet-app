// Runs the small-shape blocks (Assets/Plugins/iOS/PocketPetShapes.mm) on a Mac the way the game does: thousands of
// small buffers made and put away on several threads while the graphics chip reads them, every byte checked.
#import <Foundation/Foundation.h>
#import <Metal/Metal.h>
#include <atomic>
#include <random>
#include <thread>
#include <vector>

extern "C" void PocketPetShareSmallShapes(int share);
extern "C" void PocketPetTidyShapes(void);
extern "C" long long PocketPetSmallShapes(int what);

struct One { id<MTLBuffer> b; uint8_t mark; };
static std::atomic<int> bad{0};

static One Make(id<MTLDevice> d, std::mt19937 &r)
{
    NSUInteger size = 40 + r() % 9000; if (r() % 20 == 0) size = 9000 + r() % 40000;
    One o { [d newBufferWithLength:size options:MTLResourceStorageModeShared], (uint8_t)(1 + r() % 250) };
    if (!o.b || o.b.length != size) { bad++; return o; }
    uint8_t *p = (uint8_t *)o.b.contents;
    for (NSUInteger i = 0; i < size; i++) if (p[i]) { bad++; break; }
    memset(p, o.mark, size);
    return o;
}

static void Check(One &o)
{
    uint8_t *p = (uint8_t *)o.b.contents;
    for (NSUInteger i = 0; i < o.b.length; i++) if (p[i] != o.mark) { bad++; return; }
}

/// The graphics chip copies them all out; what arrives must be what was put in.
static void Chip(id<MTLCommandQueue> q, id<MTLDevice> d, std::vector<One> &all)
{
    NSUInteger total = 0; for (auto &o : all) total += (o.b.length + 255) / 256 * 256;
    id<MTLBuffer> out = [d newBufferWithLength:total options:MTLResourceStorageModeShared];
    id<MTLCommandBuffer> c = [q commandBufferWithUnretainedReferences];
    id<MTLBlitCommandEncoder> e = [c blitCommandEncoder];
    NSUInteger at = 0;
    for (auto &o : all) { [e copyFromBuffer:o.b sourceOffset:0 toBuffer:out destinationOffset:at size:o.b.length / 4 * 4]; at += (o.b.length + 255) / 256 * 256; }
    [e endEncoding]; [c commit]; [c waitUntilCompleted];
    if (c.status != MTLCommandBufferStatusCompleted) { printf("the chip said %s\n", c.error.description.UTF8String); bad++; }
    uint8_t *p = (uint8_t *)out.contents; at = 0;
    for (auto &o : all) { for (NSUInteger i = 0; i < o.b.length / 4 * 4; i++) if (p[at + i] != o.mark) { bad++; break; } at += (o.b.length + 255) / 256 * 256; }
    [out release];
}

static double Run(id<MTLDevice> d, const char *name)
{
    long long before = d.currentAllocatedSize; bad = 0;
    std::vector<std::vector<One>> all(4); std::vector<std::thread> t;
    CFAbsoluteTime from = CFAbsoluteTimeGetCurrent();
    for (int k = 0; k < 4; k++) t.emplace_back([&, k] {
        @autoreleasepool {
            std::mt19937 r(k + 1); auto &mine = all[k]; id<MTLCommandQueue> q = [d newCommandQueue];
            for (int i = 0; i < 4000; i++) mine.push_back(Make(d, r));
            for (int round = 0; round < 5; round++)
            {
                for (int i = 0; i < 1500; i++) { size_t at = r() % mine.size(); Check(mine[at]); [mine[at].b release]; mine[at] = Make(d, r); }
                Chip(q, d, mine);
            }
            [q release];
        }
    });
    for (auto &x : t) x.join();
    double took = CFAbsoluteTimeGetCurrent() - from, holds = 0, takes = d.currentAllocatedSize - before; int n = 0;
    for (auto &v : all) for (auto &o : v) { Check(o); holds += o.b.length; n++; }
    printf("SHAPES %s: %d buffers holding %.1f MB take %.1f MB, %.1f s, %d wrong\n", name, n, holds / 1048576, takes / 1048576, took, bad.load());
    for (auto &v : all) for (auto &o : v) [o.b release];
    return bad ? -1 : takes / holds;
}

/// As the game does it: a big town goes up, more than half of it is put away again, and then things come and go.
static bool Drain(id<MTLDevice> d)
{
    std::mt19937 r(7); std::vector<One> all; bad = 0;
    for (int i = 0; i < 40000; i++) all.push_back(Make(d, r));
    long long most = PocketPetSmallShapes(0);
    std::vector<One> kept; for (size_t i = 0; i < all.size(); i++) if (i / 40 % 2 == 0 && r() % 10 < 9) kept.push_back(all[i]); else [all[i].b release];
    PocketPetTidyShapes(); long long after = PocketPetSmallShapes(0), used = PocketPetSmallShapes(1) >> 20;
    for (int round = 0; round < 20; round++)
    {
        for (int i = 0; i < 2000; i++) { size_t at = r() % kept.size(); Check(kept[at]); [kept[at].b release]; kept[at] = Make(d, r); }
        PocketPetTidyShapes();
    }
    long long end = PocketPetSmallShapes(0), usedEnd = PocketPetSmallShapes(1) >> 20;
    printf("SHAPES town up %lld MB of blocks, half put away %lld (%lld MB in use), after coming and going %lld (%lld MB in use), %d wrong\n", most, after, used, end, usedEnd, bad.load());
    for (auto &o : kept) [o.b release];
    return bad == 0 && after < most && end <= usedEnd * 1.4;
}

int main()
{
    @autoreleasepool
    {
        id<MTLDevice> d = MTLCreateSystemDefaultDevice();
        if (!d) { printf("no graphics chip\n"); return 1; }
        printf("SHAPES on %s\n", d.name.UTF8String);
        PocketPetShareSmallShapes(0);
        double alone = Run(d, "each with its own pages");
        PocketPetShareSmallShapes(1);
        double together = Run(d, "in shared blocks");
        printf("SHAPES MB of blocks %lld, used %lld bytes, handed out %lld, saved so far %.1f MB, alone %lld, no room %lld\n", PocketPetSmallShapes(0), PocketPetSmallShapes(1), PocketPetSmallShapes(2), PocketPetSmallShapes(3) / 1048576.0, PocketPetSmallShapes(4), PocketPetSmallShapes(6));
        PocketPetTidyShapes(); bool drains = Drain(d); PocketPetTidyShapes();
        printf("SHAPES MB of blocks left once everything is put away: %lld\n", PocketPetSmallShapes(0));
        bool good = alone > 0 && together > 0 && together < 1.5 && drains && PocketPetSmallShapes(0) == 0;
        printf("SHAPES %s\n", good ? "ALL GOOD" : "FAILED");
        return good ? 0 : 1;
    }
}
