// Does PocketPetPasses.mm name each pass and time it, and leave the engine's descriptor as it was?
#import <Foundation/Foundation.h>
#import <Metal/Metal.h>
#include <string.h>
#include <unistd.h>
extern "C" int PocketPetPassesLook(int start);
extern "C" int PocketPetPassesRead(int pictures, char *words, int room);

int main()
{
    @autoreleasepool
    {
        id<MTLDevice> d = MTLCreateSystemDefaultDevice(); id<MTLCommandQueue> q = [d newCommandQueue];
        if (!PocketPetPassesLook(1)) { printf("PASSES this chip can't time its passes: nothing to check\n"); return 0; }
        MTLTextureDescriptor *t = [MTLTextureDescriptor texture2DDescriptorWithPixelFormat:MTLPixelFormatBGRA8Unorm width:2048 height:1024 mipmapped:NO];
        t.usage = MTLTextureUsageRenderTarget; t.storageMode = MTLStorageModePrivate;
        MTLRenderPassDescriptor *p = [MTLRenderPassDescriptor renderPassDescriptor];
        p.colorAttachments[0].texture = [d newTextureWithDescriptor:t]; p.colorAttachments[0].loadAction = MTLLoadActionClear; p.colorAttachments[0].storeAction = MTLStoreActionStore;
        for (int i = 0; i < 24; i++)
        {
            id<MTLCommandBuffer> c = [q commandBuffer]; id<MTLRenderCommandEncoder> e = [c renderCommandEncoderWithDescriptor:p];
            [e endEncoding]; [c commit]; [c waitUntilCompleted];
        }
        PocketPetPassesLook(0); usleep(100000);
        char words[2000]; int n = PocketPetPassesRead(12, words, sizeof(words));
        bool good = n > 0 && strstr(words, "2.0 passes a picture") && strstr(words, "2048x1024") && p.sampleBufferAttachments[0].sampleBuffer == nil;
        printf("PASSES %s\n%s\n", n > 0 ? words : "nothing came back", good ? "PASSES ALL GOOD" : "PASSES FAILED");
        return good ? 0 : 1;
    }
}
