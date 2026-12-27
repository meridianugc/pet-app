// Does the meter in PocketPetReports.mm count the graphics chip's work, once, without the waiting in between?
#import <Foundation/Foundation.h>
#import <Metal/Metal.h>
#include <unistd.h>
extern "C" double PocketPetChipWorked(void);

int main()
{
    @autoreleasepool
    {
        id<MTLDevice> d = MTLCreateSystemDefaultDevice(); id<MTLCommandQueue> q = [d newCommandQueue];
        id<MTLBuffer> a = [d newBufferWithLength:64 << 20 options:MTLResourceStorageModeShared], b = [d newBufferWithLength:64 << 20 options:MTLResourceStorageModeShared];
        double from = PocketPetChipWorked(), sum = 0;
        for (int i = 0; i < 20; i++)
        {
            id<MTLCommandBuffer> c = [q commandBuffer]; id<MTLBlitCommandEncoder> e = [c blitCommandEncoder];
            for (int k = 0; k < 8; k++) [e copyFromBuffer:k % 2 ? a : b sourceOffset:0 toBuffer:k % 2 ? b : a destinationOffset:0 size:64 << 20];
            [e endEncoding]; [c commit]; [c waitUntilCompleted]; sum += c.GPUEndTime - c.GPUStartTime; usleep(20000);
        }
        usleep(100000);
        double got = PocketPetChipWorked() - from; bool good = sum > 0 && got > sum * 0.9 && got < sum * 1.05;
        printf("CHIP the work took %.1f ms, the meter says %.1f ms: %s\n", sum * 1000, got * 1000, good ? "ALL GOOD" : "FAILED");
        return good ? 0 : 1;
    }
}
