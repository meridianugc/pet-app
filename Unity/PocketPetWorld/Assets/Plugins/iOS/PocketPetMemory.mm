// How much memory the game is using, how much the phone will still give it, and how hot it is (PerfLog.cs).
#import <Foundation/Foundation.h>
#import <Metal/Metal.h>
#import <UIKit/UIKit.h>
#import <mach/mach.h>
#import <os/proc.h>
#import <sys/sysctl.h>
#import <unistd.h>

extern "C" long long PocketPetMemoryUsed(void)
{
    task_vm_info_data_t info;
    mach_msg_type_number_t count = TASK_VM_INFO_COUNT;
    if (task_info(mach_task_self(), TASK_VM_INFO, (task_info_t)&info, &count) != KERN_SUCCESS) return 0;
    return (long long)info.phys_footprint;
}

extern "C" long long PocketPetMemoryLeft(void)
{
    return (long long)os_proc_available_memory();
}

// How hot the phone says it is: 0 fine, 1 warm, 2 hot (iOS starts slowing the game down), 3 critical.
extern "C" int PocketPetHeat(void)
{
    return (int)[[NSProcessInfo processInfo] thermalState];
}

// Low Power Mode is on. iOS slows the chips and the screen down with it.
extern "C" int PocketPetLowPower(void)
{
    return [[NSProcessInfo processInfo] isLowPowerModeEnabled] ? 1 : 0;
}

// How many pictures a second the screen can show: 120 on a Pro since the 13, 60 on others.
extern "C" int PocketPetScreenRate(void)
{
    return (int)[UIScreen mainScreen].maximumFramesPerSecond;
}

// What the graphics chip's shapes and pictures take, part of the memory used above.
extern "C" long long PocketPetMemoryGraphics(void)
{
    static id<MTLDevice> device = MTLCreateSystemDefaultDevice();
    return (long long)[device currentAllocatedSize];
}

// The TestFlight build number, for perf.txt.
extern "C" int PocketPetBuildNumber(void)
{
    return [[[NSBundle mainBundle] objectForInfoDictionaryKey:@"CFBundleVersion"] intValue];
}

// Seconds since the phone started the app, engine loading included (Launch.cs).
extern "C" double PocketPetSinceStart(void)
{
    struct kinfo_proc info; size_t size = sizeof(info);
    int what[4] = { CTL_KERN, KERN_PROC, KERN_PROC_PID, getpid() };
    if (sysctl(what, 4, &info, &size, NULL, 0) != 0) return 0;
    struct timeval start = info.kp_proc.p_starttime;
    return [[NSDate date] timeIntervalSince1970] - (start.tv_sec + start.tv_usec / 1e6);
}
