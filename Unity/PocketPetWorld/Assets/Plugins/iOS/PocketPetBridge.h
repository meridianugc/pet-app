// Lets the native Pocket Pet app hear events from the Unity world.
// The host sets a handler; Unity calls it with a topic and a JSON string.
#import <Foundation/Foundation.h>

typedef void (^PocketPetBridgeHandler)(NSString * _Nonnull topic, NSString * _Nonnull json);

__attribute__((visibility("default")))
@interface PocketPetBridge : NSObject
+ (void)setHandler:(nullable PocketPetBridgeHandler)handler;
@end
