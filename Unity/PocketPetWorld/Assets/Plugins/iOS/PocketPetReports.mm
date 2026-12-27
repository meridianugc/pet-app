// If the phone closed the game, iOS itself knows why. It hands that over the next time the game opens (MetricKit); here
// it goes into perf.txt as one CRASH line with the place in the code, so nobody has to dig a report out of the
// Settings app. Also names long hangs. Nothing here runs while you play.
#import <Foundation/Foundation.h>
#import <MetricKit/MetricKit.h>
#include <dlfcn.h>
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

- (void)didReceiveDiagnosticPayloads:(NSArray<MXDiagnosticPayload *> *)payloads { [self tell:payloads from:@"new"]; }

@end

static PocketPetReports *reports;

// Opened by name, so the Xcode project needs no extra framework.
__attribute__((constructor)) static void StartReports(void)
{
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, 20 * NSEC_PER_SEC), dispatch_get_main_queue(), ^{
        if (!dlopen("/System/Library/Frameworks/MetricKit.framework/MetricKit", RTLD_LAZY)) return;
        MXMetricManager *m = [NSClassFromString(@"MXMetricManager") sharedManager];
        if (!m) return;
        reports = [PocketPetReports new];
        [m addSubscriber:reports];
        [reports tell:m.pastDiagnosticPayloads from:@"earlier"];
    });
}
