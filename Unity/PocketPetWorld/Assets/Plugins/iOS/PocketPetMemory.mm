// How much memory the game is using, how much the phone will still give it, and how hot it is (PerfLog.cs).
#import <Foundation/Foundation.h>
#import <Metal/Metal.h>
#import <mach/mach.h>
#import <os/proc.h>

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
