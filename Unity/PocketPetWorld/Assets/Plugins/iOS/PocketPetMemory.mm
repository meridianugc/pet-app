// How much memory the game is using, and how much the phone will still give it (PerfLog.cs).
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
