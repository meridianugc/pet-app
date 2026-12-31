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
#include <string.h>
#include <algorithm>
#include <atomic>
#include <map>
#include <string>
#include <unordered_map>
#include <vector>

#if !__has_feature(objc_arc)
#error Compile this with ARC
#endif

typedef id (*NewBuffer)(id, SEL, NSUInteger, MTLResourceOptions) NS_RETURNS_RETAINED;
typedef id (*NewHeap)(id, SEL, MTLHeapDescriptor *) NS_RETURNS_RETAINED;
typedef id (*NewPicture)(id, SEL, MTLTextureDescriptor *) NS_RETURNS_RETAINED;
typedef id (*NewFilled)(id, SEL, const void *, NSUInteger, MTLResourceOptions) NS_RETURNS_RETAINED;

static const NSUInteger Page = 16384, Largest = 32768, Block = 1 << 16;
static NewBuffer engines = NULL;
static bool on = false;
static os_unfair_lock lock = OS_UNFAIR_LOCK_INIT;
/// Blocks for shapes that live about as long: 0 small ones, which mostly stay for good, 1 the ones the game puts away and
/// fetches again as you move (it says so first, PocketPetShapeGoes), 2 other big ones. One that stays holds its block.
struct Pool
{
    std::vector<id<MTLHeap>> blocks;
    std::vector<NSUInteger> room;     // the biggest gap in each block when last looked at: gaps made since then show at the next look
    int since = 0;
};
static Pool pools[3];
static std::unordered_map<NSUInteger, int> going; static long long seen = 0;     // sizes said to come and go, not made yet
static long long shared = 0, saved = 0, alone = 0, wasted = 0, failed = 0;

static NSUInteger Pages(NSUInteger length) { return (length + Page - 1) / Page * Page; }

/// What the engine holds outside the shared blocks: 0 buffers with pages of their own, 1 blocks it made itself, 2 pictures outside
/// those. A Counted hangs on each one and goes when it goes.
static std::atomic<long long> holds[3], many[3];
/// The same by sort: pictures by their size and format, buffers by how big they are. A lock of its own, held for a moment only.
struct Sort { long long bytes = 0, count = 0; };
static std::map<unsigned long long, Sort> sorts[3];
static os_unfair_lock sorting = OS_UNFAIR_LOCK_INIT;
static void Sorted(int kind, unsigned long long sort, long long size, int one)
{
    os_unfair_lock_lock(&sorting);
    Sort &s = sorts[kind][sort]; s.bytes += size; s.count += one; if (s.count <= 0) sorts[kind].erase(sort);
    os_unfair_lock_unlock(&sorting);
}
@interface PocketPetCounted : NSObject { @public long long size; int kind; unsigned long long sort; }
@end
@implementation PocketPetCounted
- (void)dealloc { holds[kind] -= size; many[kind]--; Sorted(kind, sort, -size, -1); }
@end
static void Count(id thing, int kind, long long size, unsigned long long sort = 0)
{
    static char key; if (!thing) return;
    if (kind == 0) { sort = 65536; while ((long long)sort < size) sort *= 2; }
    PocketPetCounted *c = [PocketPetCounted new]; c->size = size; c->kind = kind; c->sort = sort; holds[kind] += size; many[kind]++; Sorted(kind, sort, size, 1);
    objc_setAssociatedObject(thing, &key, c, OBJC_ASSOCIATION_RETAIN);
}

static NewHeap heaps = NULL;
static id Heap(id self, SEL how, MTLHeapDescriptor *d) NS_RETURNS_RETAINED;
static id Heap(id self, SEL how, MTLHeapDescriptor *d) { id h = heaps(self, how, d); Count(h, 1, (long long)[(id<MTLHeap>)h size]); return h; }

static NewPicture pictures = NULL;
static id Picture(id self, SEL how, MTLTextureDescriptor *d) NS_RETURNS_RETAINED;
static id Picture(id self, SEL how, MTLTextureDescriptor *d) { id t = pictures(self, how, d); Count(t, 2, (long long)[(id<MTLTexture>)t allocatedSize], (unsigned long long)d.width << 40 | (unsigned long long)d.height << 20 | (unsigned long long)d.pixelFormat); return t; }
static NewFilled filled = NULL;
static id Filled(id self, SEL how, const void *from, NSUInteger length, MTLResourceOptions options) NS_RETURNS_RETAINED;
static id Filled(id self, SEL how, const void *from, NSUInteger length, MTLResourceOptions options) { id b = filled(self, how, from, length, options); Count(b, 0, (long long)Pages(length)); return b; }

/// Puts ours in the engine's way. What was there is written down first: another thread may ask for one right then.
static void Stand(Class c, SEL how, IMP ours, IMP *was)
{
    Method m = class_getInstanceMethod(c, how); if (!m) return;
    *was = method_getImplementation(m);
    if (!class_addMethod(c, how, ours, method_getTypeEncoding(m))) method_setImplementation(m, ours);
}

static id<MTLHeap> NewBlock(id<MTLDevice> device)
{
    MTLHeapDescriptor *d = [MTLHeapDescriptor new];
    d.size = Block;
    d.storageMode = MTLStorageModeShared;
    d.cpuCacheMode = MTLCPUCacheModeDefaultCache;
    // Metal keeps the order of reads and writes right by itself, as it does for a buffer of its own.
    d.hazardTrackingMode = MTLHazardTrackingModeTracked;
    return heaps ? heaps(device, @selector(newHeapWithDescriptor:), d) : [device newHeapWithDescriptor:d];
}

/// How big a gap each block has now, the fullest first. Called with the lock held.
static void Look(Pool &p)
{
    std::vector<std::pair<NSUInteger, id<MTLHeap>>> all;
    for (id<MTLHeap> h : p.blocks) all.push_back({ [h usedSize], h });
    std::sort(all.begin(), all.end(), [](const auto &a, const auto &b) { return a.first > b.first; });
    p.room.resize(p.blocks.size());
    for (size_t i = 0; i < all.size(); i++) { p.blocks[i] = all[i].second; p.room[i] = [p.blocks[i] maxAvailableSizeWithAlignment:256]; }
}

/// Called with the lock held. Nil if there's no room and no new block to be had.
static id FromBlock(id<MTLDevice> device, NSUInteger length, MTLResourceOptions options) NS_RETURNS_RETAINED;
static id FromBlock(id<MTLDevice> device, NSUInteger length, MTLResourceOptions options)
{
    MTLSizeAndAlign need = [device heapBufferSizeAndAlignWithLength:length options:options];
    // The fullest blocks come first (PocketPetTidyShapes), and a new shape goes into the first gap it fits: so the emptier
    // ones run dry and are given back. Opening the game takes twice the blocks that playing does (TestFlight 460), and
    // spread evenly they'd all stay. Blocks are small (64 KB) because one shape that stays keeps its whole block.
    // Asking a block is slow, so that's only done where there was room last time.
    int kind = length > 6000 ? 2 : 0;
    auto told = going.find((length + 15) / 16);
    if (told != going.end()) { kind = 1; seen++; if (--told->second <= 0) going.erase(told); }
    Pool &p = pools[kind]; auto &blocks = p.blocks; auto &room = p.room;
    if (++p.since > 4000) { p.since = 0; Look(p); }
    for (size_t i = 0, asked = 0; i < blocks.size() && asked < 24; i++)
    {
        if (room[i] < need.size + need.align) continue;
        asked++; room[i] = [blocks[i] maxAvailableSizeWithAlignment:need.align];
        if (room[i] < need.size) continue;
        id b = [blocks[i] newBufferWithLength:length options:options];
        if (b) return b;
        room[i] = 0;
    }
    id<MTLHeap> h = NewBlock(device);
    if (!h) return nil;
    blocks.push_back(h); room.push_back(Block);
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
        id own = engines(self, how, length, options); Count(own, 0, (long long)Pages(length)); return own;
    }
    os_unfair_lock_lock(&lock);
    id b = FromBlock((id<MTLDevice>)self, length, options);
    if (b) { shared++; saved += Pages(length) - length; } else failed++;
    os_unfair_lock_unlock(&lock);
    if (!b) { b = engines(self, how, length, options); Count(b, 0, (long long)Pages(length)); return b; }
    // A buffer of its own starts empty too. Asking for its contents makes ARC hold on to it until the pool empties.
    @autoreleasepool { memset([(id<MTLBuffer>)b contents], 0, length); }
    return b;
}

/// share 0: only count what the engine asks for. The game turns it on once it's up and running, and leaves it off for
/// good if it didn't last (PerfLog.ShareWhenReady).
extern "C" void PocketPetShareSmallShapes(int share)
{
#if TARGET_OS_SIMULATOR
    // The simulator has no blocks that both chips can see: asking for one ends the game.
    return;
#endif
    on = share != 0;
    if (engines) return;
    id<MTLDevice> device = MTLCreateSystemDefaultDevice();
    if (!device) return;
    Class c = object_getClass(device);
    Stand(c, @selector(newHeapWithDescriptor:), (IMP)Heap, (IMP *)&heaps);
    Stand(c, @selector(newTextureWithDescriptor:), (IMP)Picture, (IMP *)&pictures);
    Stand(c, @selector(newBufferWithBytes:length:options:), (IMP)Filled, (IMP *)&filled);
    Stand(c, @selector(newBufferWithLength:options:), (IMP)Shared, (IMP *)&engines);
}

/// A shape with this much in its two buffers is about to be made, and will be put away again.
extern "C" void PocketPetShapeGoes(int points, int indexes)
{
    if (!on) return;
    os_unfair_lock_lock(&lock);
    for (int n : { points, indexes }) if (n > 0 && n <= (int)Largest) going[((NSUInteger)n + 15) / 16]++;
    os_unfair_lock_unlock(&lock);
}

/// Gives back blocks that nothing uses any more, and puts the fullest first. Call now and then.
extern "C" void PocketPetTidyShapes(void)
{
    os_unfair_lock_lock(&lock);
    for (Pool &p : pools)
    {
        for (size_t i = p.blocks.size(); i-- > 0;)
            if ([p.blocks[i] usedSize] == 0) p.blocks.erase(p.blocks.begin() + i);
        Look(p);
    }
    os_unfair_lock_unlock(&lock);
}

/// 0 MB of blocks (rounded up), 1 bytes used in them, 2 buffers handed out of them so far, 3 bytes that saved so far, 4 small buffers with
/// pages of their own so far, 5 bytes those left empty, 6 times there was no room,
/// 7 buffers of shapes that come and go so far, 8 bytes used by those there now, 9 MB of blocks for them,
/// 10 bytes in the engine's other buffers now, 11 how many, 12 bytes in blocks the engine made, 13 how many, 14 bytes in pictures, 15 how many.
extern "C" long long PocketPetSmallShapes(int what)
{
    if (what >= 10) return what % 2 ? many[(what - 10) / 2 % 3] : holds[(what - 10) / 2 % 3];
    os_unfair_lock_lock(&lock);
    long long used = 0, count = 0;
    for (Pool &p : pools)
    {
        if ((what == 8 || what == 9) && &p != &pools[1]) continue;
        count += p.blocks.size();
        if (what == 1 || what == 8) for (id<MTLHeap> h : p.blocks) used += [h usedSize];
    }
    long long r = what == 0 || what == 9 ? (long long)((count * Block + (1 << 20) - 1) >> 20) : what == 1 || what == 8 ? used : what == 7 ? seen : what == 2 ? shared : what == 3 ? saved : what == 4 ? alone : what == 5 ? wasted : failed;
    os_unfair_lock_unlock(&lock);
    return r;
}

/// The most of them, by sort: kind 0 buffers up to a size in KB, 2 pictures as width x height and Metal's number for the format.
/// "count of what: MB", the biggest first. Hands back how much it wrote.
extern "C" int PocketPetHeldList(int kind, int most, char *into, int length)
{
    if (kind < 0 || kind > 2 || !into || length < 1) return 0;
    std::vector<std::pair<unsigned long long, Sort>> all;
    os_unfair_lock_lock(&sorting);
    for (auto &s : sorts[kind]) all.push_back(s);
    os_unfair_lock_unlock(&sorting);
    std::sort(all.begin(), all.end(), [](const auto &a, const auto &b) { return a.second.bytes > b.second.bytes; });
    std::string out; char one[96];
    for (size_t i = 0; i < all.size() && (int)i < most; i++)
    {
        unsigned long long k = all[i].first; const Sort &s = all[i].second;
        if (kind == 2) snprintf(one, sizeof one, "%s%lld of %llux%llu f%llu: %.0f", i ? ", " : "", s.count, k >> 40, k >> 20 & 0xFFFFF, k & 0xFFFFF, s.bytes / 1048576.0);
        else snprintf(one, sizeof one, "%s%lld up to %llu KB: %.0f", i ? ", " : "", s.count, k >> 10, s.bytes / 1048576.0);
        out += one;
    }
    int n = std::min((int)out.size(), length - 1); memcpy(into, out.data(), n); into[n] = 0; return n;
}
