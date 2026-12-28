// A stand-in for the game, to see the loading screen in the iPhone simulator (check.sh): it opens the way Unity 6.3
// does, holds the main thread for as long as the real launch, and reports the same steps.
#import <UIKit/UIKit.h>
#import <objc/runtime.h>

extern "C" void PocketPetLoadingStep(void);
extern "C" void PocketPetLoadingDone(void);

@interface UnityAppController : UIResponder <UIApplicationDelegate> { UIWindow* _window; }
- (void)initUnityWithScene:(UIWindowScene*)scene;
@end
static UnityAppController* gApp;

@interface GameController : UIViewController @end
@implementation GameController
- (void)loadView { UIView* v = [UIView new]; v.backgroundColor = [UIColor colorWithRed:0.9 green:0.45 blue:0.1 alpha:1]; self.view = v; }
- (UIInterfaceOrientationMask)supportedInterfaceOrientations { return UIInterfaceOrientationMaskLandscape; }
- (BOOL)prefersStatusBarHidden { return YES; }
@end

@implementation UnityAppController { CADisplayLink* link; int frames; }
- (BOOL)application:(UIApplication*)a didFinishLaunchingWithOptions:(NSDictionary*)o { gApp = self; return YES; }
- (void)initUnityWithScene:(UIWindowScene*)scene
{
    if (_window) return;
    _window = [[UIWindow alloc] initWithWindowScene:scene];
    _window.rootViewController = [GameController new];
    [UIView setAnimationsEnabled:NO];
    [_window makeKeyAndVisible];
    [self startUnity];
}
- (void)startUnity
{
    NSLog(@"HOST engine starts");
    usleep(1500000);
    // 85 steps, three of them long, about 8 seconds: the way the 16 Pro takes them.
    for (int i = 0; i < 85; i++) { usleep(i == 12 ? 2600000 : i == 40 ? 1200000 : i == 80 ? 1400000 : 32000); PocketPetLoadingStep(); }
    NSLog(@"HOST world built");
    _window.rootViewController = _window.rootViewController; [_window bringSubviewToFront:_window.rootViewController.view];
    link = [CADisplayLink displayLinkWithTarget:self selector:@selector(frame)]; [link addToRunLoop:[NSRunLoop currentRunLoop] forMode:NSRunLoopCommonModes];
}
- (void)frame { if (++frames < 3) { usleep(150000); PocketPetLoadingStep(); } else if (frames == 3) { PocketPetLoadingDone(); NSLog(@"HOST done"); } else if (frames == 90) NSLog(@"HOST views over the game: %lu", (unsigned long)_window.subviews.count); }
@end

@interface UnityScene : UIResponder <UIWindowSceneDelegate> @end
@implementation UnityScene
- (void)sceneWillEnterForeground:(UIScene*)scene { [gApp initUnityWithScene:(UIWindowScene*)scene]; }
@end

int main(int argc, char** argv) { @autoreleasepool { return UIApplicationMain(argc, argv, nil, @"UnityAppController"); } }
