#import "PocketPetBridge.h"

static PocketPetBridgeHandler gHandler = nil;

@implementation PocketPetBridge
+ (void)setHandler:(PocketPetBridgeHandler)handler { gHandler = [handler copy]; }
@end

extern "C" void PocketPetSendToNative(const char* topic, const char* json)
{
    if (gHandler == nil) return;
    NSString* t = [NSString stringWithUTF8String:topic ? topic : ""];
    NSString* j = [NSString stringWithUTF8String:json ? json : "{}"];
    dispatch_async(dispatch_get_main_queue(), ^{ if (gHandler) gHandler(t, j); });
}
