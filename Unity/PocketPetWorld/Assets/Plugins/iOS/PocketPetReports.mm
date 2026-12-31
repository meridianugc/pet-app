// If the phone closed the game, iOS itself knows why. It hands that over the next time the game opens (MetricKit); here
// it goes into perf.txt as one CRASH line with the place in the code, so nobody has to dig a report out of the
// Settings app. Also names long hangs. And every 15 seconds it notes the power the
// processor drew for this game and how busy the graphics chip was with it: that's what makes a phone hot.
#import <Foundation/Foundation.h>
#import <MetricKit/MetricKit.h>
#import <Metal/Metal.h>
#import <objc/runtime.h>
#include <dlfcn.h>
#include <os/lock.h>
#include <mach/mach.h>
#include <time.h>
#include <fcntl.h>
#include <unistd.h>

#if !__has_feature(objc_arc)
#error Compile this with ARC
#endif

static void WriteLine(NSString *line)
{
    NSString *folder = NSSearchPathForDirectoriesInDomains(NSDocumentDirectory, NSUserDomainMask, YES).firstObject;
    NSData *d = [[line stringByAppendingString:@"\n"] dataUsingEncoding:NSUTF8StringEncoding];
    int f = open([[folder stringByAppendingPathComponent:@"perf.txt"] fileSystemRepresentation], O_WRONLY | O_APPEND | O_CREAT, 0644);
    if (f < 0) return;
    write(f, d.bytes, d.length);
    close(f);
}

/// "UnityFramework+1234 < UnityFramework+987 ...", innermost first: the thread that stopped the game.
static NSString *Places(NSData *json, NSUInteger most)
{
    NSDictionary *all = json ? [NSJSONSerialization JSONObjectWithData:json options:0 error:nil] : nil;
    if (![all isKindOfClass:NSDictionary.class]) return @"";
    NSArray *stacks = all[@"callStacks"];
    NSDictionary *blamed = nil;
    for (NSDictionary *s in stacks) if ([s[@"threadAttributed"] boolValue]) { blamed = s; break; }
    if (!blamed) blamed = stacks.firstObject;
    NSMutableArray *names = [NSMutableArray array];
    for (NSDictionary *frame = [blamed[@"callStackRootFrames"] firstObject]; frame && names.count < most; frame = [frame[@"subFrames"] firstObject])
        [names addObject:[NSString stringWithFormat:@"%@+%@", frame[@"binaryName"] ?: @"?", frame[@"offsetIntoBinaryTextSegment"] ?: @"?"]];
    return [names componentsJoinedByString:@" < "];
}

@interface PocketPetReports : NSObject <MXMetricManagerSubscriber>
@end

@implementation PocketPetReports

- (void)tell:(NSArray<MXDiagnosticPayload *> *)payloads from:(NSString *)when
{
    for (MXDiagnosticPayload *p in payloads)
    {
        for (MXCrashDiagnostic *c in p.crashDiagnostics)
            WriteLine([NSString stringWithFormat:@"CRASH (%@) build %@, up to %@: signal %@, exception %@ code %@, %@ %@ | %@", when, c.metaData.applicationBuildVersion, p.timeStampEnd,
                c.signal, c.exceptionType, c.exceptionCode, c.terminationReason ?: @"", c.virtualMemoryRegionInfo ?: @"", Places(c.callStackTree.JSONRepresentation, 40)]);
        for (MXHangDiagnostic *h in p.hangDiagnostics)
            WriteLine([NSString stringWithFormat:@"HANG (%@) build %@: %.1f s | %@", when, h.metaData.applicationBuildVersion,
                [h.hangDuration measurementByConvertingToUnit:NSUnitDuration.seconds].doubleValue, Places(h.callStackTree.JSONRepresentation, 12)]);
    }
}

/// Once a day iOS counts how the game ended, and why while it waited behind other apps.
- (void)count:(NSArray<MXMetricPayload *> *)payloads
{
    NSDateFormatter *f = [NSDateFormatter new]; f.dateFormat = @"MMM d HH:mm";
    for (MXMetricPayload *p in payloads)
    {
        MXBackgroundExitData *b = p.applicationExitMetrics.backgroundExitData; MXForegroundExitData *g = p.applicationExitMetrics.foregroundExitData;
        if (!b) continue;
        WriteLine([NSString stringWithFormat:@"CLOSED %@ to %@, build %@, while another app was in front: %lu to make room, %lu over its own limit, %lu the normal way, %lu crashed, %lu too slow, %lu held a file, %lu took too long to stop; while playing: %lu over its limit, %lu the normal way, %lu crashed, %lu too slow",
            [f stringFromDate:p.timeStampBegin], [f stringFromDate:p.timeStampEnd], p.metaData.applicationBuildVersion,
            (unsigned long)b.cumulativeMemoryPressureExitCount, (unsigned long)b.cumulativeMemoryResourceLimitExitCount, (unsigned long)b.cumulativeNormalAppExitCount, (unsigned long)(b.cumulativeAbnormalExitCount + b.cumulativeBadAccessExitCount + b.cumulativeIllegalInstructionExitCount),
            (unsigned long)b.cumulativeAppWatchdogExitCount, (unsigned long)b.cumulativeSuspendedWithLockedFileExitCount, (unsigned long)b.cumulativeBackgroundTaskAssertionTimeoutExitCount,
            (unsigned long)g.cumulativeMemoryResourceLimitExitCount, (unsigned long)g.cumulativeNormalAppExitCount, (unsigned long)(g.cumulativeAbnormalExitCount + g.cumulativeBadAccessExitCount + g.cumulativeIllegalInstructionExitCount), (unsigned long)g.cumulativeAppWatchdogExitCount]);
    }
}

- (void)didReceiveMetricPayloads:(NSArray<MXMetricPayload *> *)payloads { [self count:payloads]; }

- (void)didReceiveDiagnosticPayloads:(NSArray<MXDiagnosticPayload *> *)payloads { [self tell:payloads from:@"new"]; }

@end

static PocketPetReports *reports;

// ---------- How long the graphics chip really worked ----------

// iOS doesn't tell a game that (its own counter stays at 0), and the time from a frame's first piece of work to its last
// holds all the waiting in between. So every piece of work handed to the chip says when it started and ended, and the
// stretches are added up without counting overlaps twice.
static os_unfair_lock busyLock = OS_UNFAIR_LOCK_INIT;
static double busyFor, busyUntil;
static void (*commitWas)(id, SEL);

static void Commit(id<MTLCommandBuffer> work, SEL name)
{
    [work addCompletedHandler:^(id<MTLCommandBuffer> done) {
        double from = done.GPUStartTime, to = done.GPUEndTime;
        if (!(to > from)) return;
        os_unfair_lock_lock(&busyLock);
        if (to > busyUntil) { busyFor += to - (from > busyUntil ? from : busyUntil); busyUntil = to; }
        os_unfair_lock_unlock(&busyLock);
    }];
    commitWas(work, name);
}

static void WatchChip(void)
{
    @autoreleasepool
    {
        id<MTLCommandBuffer> one = [[MTLCreateSystemDefaultDevice() newCommandQueue] commandBuffer];
        Method m = one ? class_getInstanceMethod(object_getClass(one), @selector(commit)) : NULL;
        if (!m) return;
        commitWas = (void (*)(id, SEL))method_getImplementation(m);
        method_setImplementation(m, (IMP)Commit);
    }
}

/// Seconds the graphics chip has worked for this game so far.
extern "C" double PocketPetChipWorked(void)
{
    os_unfair_lock_lock(&busyLock); double s = busyFor; os_unfair_lock_unlock(&busyLock);
    return s;
}

static dispatch_source_t meter;

static void ReadPower(void)
{
    static uint64_t energy, at, wakes; static double chip;
    task_power_info_v2_data_t p; mach_msg_type_number_t n = TASK_POWER_INFO_V2_COUNT;
    if (task_info(mach_task_self(), TASK_POWER_INFO_V2, (task_info_t)&p, &n) != KERN_SUCCESS) return;
    uint64_t now = clock_gettime_nsec_np(CLOCK_UPTIME_RAW), e = p.task_energy, w = p.cpu_energy.task_interrupt_wakeups;
    double s = (now - at) / 1e9, g = PocketPetChipWorked();
    // Not the first time, nor after a stay in the background.
    if (at && s < 25)
    {
        NSDateFormatter *f = [NSDateFormatter new]; f.dateFormat = @"HH:mm:ss";
        WriteLine([NSString stringWithFormat:@"%@ POWER processor %.2f W, graphics chip busy %.0f%%, %.0f wakes a second", [f stringFromDate:NSDate.date], (e - energy) / 1e9 / s, (g - chip) * 100 / s, (w - wakes) / s]);
    }
    energy = e; chip = g; at = now; wakes = w;
}

// Opened by name, so the Xcode project needs no extra framework.
__attribute__((constructor)) static void StartReports(void)
{
    WatchChip();
    meter = dispatch_source_create(DISPATCH_SOURCE_TYPE_TIMER, 0, 0, dispatch_get_global_queue(QOS_CLASS_UTILITY, 0));
    dispatch_source_set_timer(meter, dispatch_time(DISPATCH_TIME_NOW, 15 * NSEC_PER_SEC), 15 * NSEC_PER_SEC, NSEC_PER_SEC);
    dispatch_source_set_event_handler(meter, ^{ ReadPower(); });
    dispatch_resume(meter);
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, 20 * NSEC_PER_SEC), dispatch_get_main_queue(), ^{
        if (!dlopen("/System/Library/Frameworks/MetricKit.framework/MetricKit", RTLD_LAZY)) return;
        MXMetricManager *m = [NSClassFromString(@"MXMetricManager") sharedManager];
        if (!m) return;
        reports = [PocketPetReports new];
        [m addSubscriber:reports];
        [reports tell:m.pastDiagnosticPayloads from:@"earlier"]; [reports count:m.pastPayloads];
    });
}
