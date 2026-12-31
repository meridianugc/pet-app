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
#include <vector>

#if !__has_feature(objc_arc)
#error Compile this with ARC
#endif

typedef id (*NewBuffer)(id, SEL, NSUInteger, MTLResourceOptions) NS_RETURNS_RETAINED;

static const NSUInteger Page = 16384, Largest = 32768, Block = 1 << 16;
static NewBuffer engines = NULL;
static bool on = false;
static os_unfair_lock lock = OS_UNFAIR_LOCK_INIT;
static std::vector<id<MTLHeap>> blocks;
static std::vector<NSUInteger> room;     // the biggest gap in each block when last looked at: gaps made since then show at the next look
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

/// How big a gap each block has now, the fullest first. Called with the lock held.
static void Look()
{
    std::vector<std::pair<NSUInteger, id<MTLHeap>>> all;
    for (id<MTLHeap> h : blocks) all.push_back({ [h usedSize], h });
    std::sort(all.begin(), all.end(), [](const auto &a, const auto &b) { return a.first > b.first; });
    room.resize(blocks.size());
    for (size_t i = 0; i < all.size(); i++) { blocks[i] = all[i].second; room[i] = [blocks[i] maxAvailableSizeWithAlignment:256]; }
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
    static int since = 0;
    if (++since > 4000) { since = 0; Look(); }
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
    SEL how = @selector(newBufferWithLength:options:);
    Class c = object_getClass(device);
    Method m = class_getInstanceMethod(c, how);
    if (m)
    {
        engines = (NewBuffer)method_getImplementation(m);
        if (!class_addMethod(c, how, (IMP)Shared, method_getTypeEncoding(m))) method_setImplementation(m, (IMP)Shared);
    }
}

/// Gives back blocks that nothing uses any more, and puts the fullest first. Call now and then.
extern "C" void PocketPetTidyShapes(void)
{
    os_unfair_lock_lock(&lock);
    for (size_t i = blocks.size(); i-- > 0;)
        if ([blocks[i] usedSize] == 0) blocks.erase(blocks.begin() + i);
    Look();
    os_unfair_lock_unlock(&lock);
}

/// 0 MB of blocks (rounded up), 1 bytes used in them, 2 buffers handed out of them so far, 3 bytes that saved so far, 4 small buffers with
/// pages of their own so far, 5 bytes those left empty, 6 times there was no room.
extern "C" long long PocketPetSmallShapes(int what)
{
    os_unfair_lock_lock(&lock);
    long long used = 0;
    if (what == 1) for (id<MTLHeap> h : blocks) used += [h usedSize];
    long long r = what == 0 ? (long long)((blocks.size() * Block + (1 << 20) - 1) >> 20) : what == 1 ? used : what == 2 ? shared : what == 3 ? saved : what == 4 ? alone : what == 5 ? wasted : failed;
    os_unfair_lock_unlock(&lock);
    return r;
}
