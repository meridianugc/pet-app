// The loading screen: pictures of the game's own places that drift slowly and fade into each other, the name of the
// game, a tip and a bar that fills at the pace this phone really took last time.
//
// Building the world keeps the phone's main thread busy for eight or nine seconds, so Unity can't draw anything
// itself. Core Animation can: once a movement has been handed over, iOS plays it in another process. So the screen
// lies over Unity's window as plain layers, is handed over before the long wait begins, and costs the launch next to
// nothing. Launch.cs says when a step is done (PocketPetLoadingStep) and when the game is there (PocketPetLoadingDone).
//
// Pictures and words: Data/Raw/Loading (Assets/StreamingAssets/Loading), listed in loading.json.
#import <UIKit/UIKit.h>
#import <QuartzCore/QuartzCore.h>
#import <objc/runtime.h>
#import <sys/sysctl.h>
#import <unistd.h>

static const int kShown = 3;              // pictures at hand each launch: the last one is only for a launch that takes long
static const double kEach = 4.6, kFade = 0.9;
static NSString* const kTimes = @"PocketPetLoadingTimes";   // when each step was done last time, in seconds since the start
static NSString* const kNext = @"PocketPetLoadingNext";

static double SinceStart(void)
{
    struct kinfo_proc info; size_t size = sizeof(info);
    int what[4] = { CTL_KERN, KERN_PROC, KERN_PROC_PID, getpid() };
    if (sysctl(what, 4, &info, &size, NULL, 0) != 0) return 0;
    struct timeval start = info.kp_proc.p_starttime;
    return [[NSDate date] timeIntervalSince1970] - (start.tv_sec + start.tv_usec / 1e6);
}

@interface PocketPetLoadingView : UIView
- (void)step;
- (void)done;
@end

static PocketPetLoadingView* gView;
static BOOL gOver;                        // this launch has had its loading screen

@implementation PocketPetLoadingView
{
    NSMutableArray<UIView*>* pages;       // a picture with its place and tip, one above the other
    UILabel* name;
    CALayer *track, *fill;
    NSArray<NSNumber*>* before;           // last launch's times
    NSMutableArray<NSNumber*>* now;
    double end;                           // how long the whole launch took last time
    double each;                          // how long a picture stays
    CGFloat reached;                      // how far the bar has been sent
    CGSize laid;
    NSTimer* watch; int quiet;
}

static NSString* Folder(void)
{
    for (NSBundle* b in @[[NSBundle bundleForClass:[PocketPetLoadingView class]], [NSBundle mainBundle]])
    {
        NSString* at = [b.bundlePath stringByAppendingPathComponent:@"Data/Raw/Loading"];
        if ([[NSFileManager defaultManager] fileExistsAtPath:at]) return at;
    }
    return nil;
}

static UILabel* Words(NSString* text, UIFont* font, CGFloat alpha)
{
    UILabel* l = [UILabel new];
    l.text = text; l.font = font; l.textColor = [UIColor colorWithWhite:1 alpha:alpha]; l.numberOfLines = 2;
    l.layer.shadowColor = [UIColor blackColor].CGColor; l.layer.shadowOpacity = 0.55f; l.layer.shadowRadius = 5; l.layer.shadowOffset = CGSizeMake(0, 1);
    return l;
}

- (instancetype)initWithFrame:(CGRect)frame
{
    self = [super initWithFrame:frame];
    self.backgroundColor = [UIColor colorWithRed:0.043 green:0.055 blue:0.078 alpha:1];
    self.autoresizingMask = UIViewAutoresizingFlexibleWidth | UIViewAutoresizingFlexibleHeight;
    self.clipsToBounds = YES;
    self.layer.zPosition = 10000;         // above Unity's own view, however often it is put back in front

    NSString* folder = Folder();
    NSData* data = folder ? [NSData dataWithContentsOfFile:[folder stringByAppendingPathComponent:@"loading.json"]] : nil;
    NSDictionary* list = data ? [NSJSONSerialization JSONObjectWithData:data options:0 error:nil] : nil;
    NSArray* pictures = list[@"pictures"]; NSArray* tips = list[@"tips"];
    NSUserDefaults* kept = [NSUserDefaults standardUserDefaults];
    NSInteger first = MAX(0, [kept integerForKey:kNext]);
    int n = (int)MIN((NSUInteger)kShown, pictures.count);
    before = [kept arrayForKey:kTimes]; now = [NSMutableArray array];
    end = before.count > 1 ? MAX(2, before.lastObject.doubleValue) : 9;
    // The launch is shared out evenly, with a second to spare, so no new picture comes up just before the game does.
    int seen = (int)MAX(1, MIN(n, lround(end / kEach)));
    each = MAX(kEach, (end + 1) / seen);
    // The next launch goes on with the first picture that wasn't seen.
    if (pictures.count) [kept setInteger:(first + seen) % (NSInteger)(pictures.count * MAX(1, tips.count)) forKey:kNext];

    // Unpacked side by side, so three take no longer than one.
    NSMutableArray* images = [NSMutableArray array];
    for (int i = 0; i < n; i++) [images addObject:[NSNull null]];
    dispatch_apply((size_t)n, dispatch_get_global_queue(QOS_CLASS_USER_INTERACTIVE, 0), ^(size_t i) {
        NSString* file = pictures[(first + i) % pictures.count][@"file"];
        UIImage* raw = [UIImage imageWithContentsOfFile:[folder stringByAppendingPathComponent:file]];
        UIImage* ready = [raw imageByPreparingForDisplay] ?: raw;
        if (ready) @synchronized (images) { images[i] = ready; }
    });

    pages = [NSMutableArray array];
    for (int i = 0; i < n; i++)
    {
        if (images[i] == [NSNull null]) continue;
        UIView* page = [UIView new];
        UIImageView* picture = [[UIImageView alloc] initWithImage:images[i]];
        picture.contentMode = UIViewContentModeScaleAspectFill;
        [page addSubview:picture];
        [page addSubview:Words([pictures[(first + i) % pictures.count][@"place"] uppercaseString], [UIFont systemFontOfSize:13 weight:UIFontWeightBold], 0.95)];
        [page addSubview:Words(tips.count ? tips[(first + i) % tips.count] : @"", [UIFont systemFontOfSize:15 weight:UIFontWeightMedium], 0.88)];
        [self addSubview:page]; [pages addObject:page];
    }

    NSArray* dark = @[(id)[UIColor colorWithWhite:0 alpha:0.30].CGColor, (id)[UIColor colorWithWhite:0 alpha:0].CGColor, (id)[UIColor colorWithWhite:0 alpha:0].CGColor, (id)[UIColor colorWithWhite:0 alpha:0.78].CGColor];
    for (UIView* page in pages) { CAGradientLayer* own = [CAGradientLayer layer]; own.colors = dark; own.locations = @[@0, @0.3, @0.45, @1]; own.name = @"shade"; [page.layer insertSublayer:own atIndex:1]; }

    name = Words(@"POCKET LIFE", nil, 1);
    [self addSubview:name];

    track = [CALayer layer]; track.backgroundColor = [UIColor colorWithWhite:1 alpha:0.24].CGColor; track.masksToBounds = YES;
    fill = [CALayer layer]; fill.backgroundColor = [UIColor colorWithRed:0.243 green:0.878 blue:0.612 alpha:1].CGColor; fill.anchorPoint = CGPointMake(0, 0);
    [track addSublayer:fill]; [self.layer addSublayer:track];

    return self;
}

- (void)layoutSubviews
{
    [super layoutSubviews];
    CGSize s = self.bounds.size;
    if (CGSizeEqualToSize(s, laid) || s.width < 1) return;
    laid = s;
    [CATransaction begin]; [CATransaction setDisableActions:YES];
    UIEdgeInsets safe = self.window ? self.window.safeAreaInsets : UIEdgeInsetsZero;
    CGFloat left = MAX(28, safe.left + 6), right = MAX(28, safe.right + 6), low = MAX(24, safe.bottom + 10);
    CGFloat big = MIN(76, s.height * 0.17);
    name.font = [UIFont systemFontOfSize:big weight:UIFontWeightHeavy width:UIFontWidthCompressed];
    CGSize title = [name sizeThatFits:s];
    CGFloat bar = s.height - low - 4;
    track.frame = CGRectMake(left, bar, s.width - left - right, 4); track.cornerRadius = 2;
    fill.bounds = CGRectMake(0, 0, track.bounds.size.width, 4); fill.position = CGPointZero;
    name.frame = CGRectMake(left - 2, bar - 14 - title.height, title.width + 4, title.height);
    int n = (int)pages.count;
    for (int i = 0; i < n; i++)
    {
        UIView* page = pages[i]; page.frame = self.bounds;
        page.subviews[0].bounds = self.bounds; page.subviews[0].center = CGPointMake(s.width / 2, s.height / 2);
        for (CALayer* l in page.layer.sublayers) if ([l.name isEqualToString:@"shade"]) l.frame = self.bounds;
        // Place and tip stand on the right, their last line level with the foot of the name.
        CGFloat wide = MIN(380, s.width - left - right - title.width - 40);
        UILabel *place = (UILabel*)page.subviews[1], *tip = (UILabel*)page.subviews[2];
        CGFloat high = ceil([tip sizeThatFits:CGSizeMake(wide, 200)].height);
        tip.textAlignment = place.textAlignment = NSTextAlignmentRight;
        tip.frame = CGRectMake(s.width - right - wide, bar - 20 - high, wide, high);
        place.frame = CGRectMake(s.width - right - wide, tip.frame.origin.y - 21, wide, 18);
        [self move:page number:i of:n];
    }
    if (reached <= 0) [self sendBar:0]; else fill.transform = CATransform3DMakeScale(reached, 1, 1);
    [CATransaction commit];
}

/// Each picture shows for a few seconds, drifting closer, then fades into the next, round and round.
- (void)move:(UIView*)page number:(int)i of:(int)n
{
    [page.layer removeAllAnimations]; for (UIView* v in page.subviews) [v.layer removeAllAnimations];
    if (n < 2) return;
    double round = each * n, in0 = each * i / round, fade = kFade / round, out0 = each * (i + 1) / round;
    CAKeyframeAnimation* seen = [CAKeyframeAnimation animationWithKeyPath:@"opacity"];
    // The one below stays whole while the next comes up over it, so it never dips to dark in between.
    // The first lies at the bottom: at the end of the round it is back in place while the last one fades off it.
    BOOL last = i == n - 1;
    if (i == 0) { seen.values = @[@1, @1, @0, @0, @1, @1]; seen.keyTimes = @[@0, @(out0 + fade), @(out0 + fade), @(1 - fade), @(1 - fade), @1]; }
    else if (last) { seen.values = @[@0, @0, @1, @1, @0]; seen.keyTimes = @[@0, @(in0), @(in0 + fade), @(1 - fade), @1]; }
    else { double gone = out0 + fade; seen.values = @[@0, @0, @1, @1, @0, @0]; seen.keyTimes = @[@0, @(in0), @(in0 + fade), @(gone), @(gone), @1]; }
    seen.duration = round; seen.repeatCount = HUGE_VALF; seen.removedOnCompletion = NO;
    [page.layer addAnimation:seen forKey:@"seen"];
    // One picture's words are gone before the next one's come up, so they never stand in each other.
    CAKeyframeAnimation* read = [CAKeyframeAnimation animationWithKeyPath:@"opacity"];
    double off = last ? 1 - fade : out0, half = fade / 2;
    if (i == 0) { read.values = @[@1, @1, @0, @0, @1]; read.keyTimes = @[@0, @(off), @(off + half), @(1 - half), @1]; }
    else { read.values = @[@0, @0, @1, @1, @0, @0]; read.keyTimes = @[@0, @(in0 + half), @(in0 + fade), @(off), @(off + half), @1]; }
    read.duration = round; read.repeatCount = HUGE_VALF; read.removedOnCompletion = NO;
    [page.subviews[1].layer addAnimation:read forKey:@"read"]; [page.subviews[2].layer addAnimation:read forKey:@"read"];
    if (UIAccessibilityIsReduceMotionEnabled()) return;
    CGFloat w = self.bounds.size.width, side = i % 2 ? -1 : 1;
    CAKeyframeAnimation* drift = [CAKeyframeAnimation animationWithKeyPath:@"transform"];
    CATransform3D from = CATransform3DTranslate(CATransform3DMakeScale(1.05, 1.05, 1), -side * w * 0.012, 0, 0), to = CATransform3DTranslate(CATransform3DMakeScale(1.15, 1.15, 1), side * w * 0.02, 0, 0);
    NSValue *a = [NSValue valueWithCATransform3D:from], *b = [NSValue valueWithCATransform3D:to];
    double gone = MIN(1, out0 + fade);
    drift.values = i == 0 ? @[a, b, a, a] : @[a, a, b, b];
    drift.keyTimes = i == 0 ? @[@0, @(gone), @(gone), @1] : @[@0, @(in0), @(gone), @1];
    drift.duration = round; drift.repeatCount = HUGE_VALF; drift.removedOnCompletion = NO;
    [page.subviews[0].layer addAnimation:drift forKey:@"drift"];
}

/// Sends the bar on its way to where it should be when the next step is done, at last launch's pace: a long step
/// moves it slowly instead of leaving it standing.
- (void)sendBar:(NSUInteger)step
{
    double t = SinceStart(), goal, takes;
    if (before.count > step + 1) { double next = before[step].doubleValue; goal = next / end; takes = MAX(0.12, next - t); }
    else if (before.count > 1) { goal = 0.985; takes = 0.5; }
    else { goal = 0.94; takes = MAX(0.5, end - t); }      // the first launch: nine seconds is about right
    goal = MIN(0.985, goal);
    if (goal <= reached && step > 0) return;
    CGFloat from = reached;
    CALayer* shown = fill.presentationLayer;
    if (step > 0 && shown) from = shown.transform.m11;
    reached = MAX(goal, from);
    CABasicAnimation* go = [CABasicAnimation animationWithKeyPath:@"transform.scale.x"];
    go.fromValue = @(MAX(0.004, from)); go.toValue = @(reached); go.duration = takes; go.removedOnCompletion = NO; go.fillMode = kCAFillModeBoth;
    if (before.count <= 1) go.timingFunction = [CAMediaTimingFunction functionWithName:kCAMediaTimingFunctionEaseOut];
    [CATransaction begin]; [CATransaction setDisableActions:YES];
    fill.transform = CATransform3DMakeScale(reached, 1, 1);
    [fill addAnimation:go forKey:@"go"];
    [CATransaction commit];
}

- (void)didMoveToWindow
{
    [super didMoveToWindow];
    if (!self.window || watch) return;
    // If the game breaks while loading, nothing would ever take the screen away. The clock only runs while the main
    // thread is free, so a long step doesn't count.
    __weak PocketPetLoadingView* me = self;
    watch = [NSTimer scheduledTimerWithTimeInterval:1 repeats:YES block:^(NSTimer* t) {
        PocketPetLoadingView* v = me;
        if (!v) { [t invalidate]; return; }
        if (++v->quiet > (v->now.count ? 6 : 20)) [v leave];
    }];
}

- (void)step
{
    [now addObject:@(SinceStart())]; quiet = 0;
    [self sendBar:now.count];
    [CATransaction flush];                // hands it over now: the main thread won't be free for a while
}

- (void)done
{
    [now addObject:@(SinceStart())];
    [[NSUserDefaults standardUserDefaults] setObject:now forKey:kTimes];
    [CATransaction begin]; [CATransaction setDisableActions:YES];
    CALayer* shown = fill.presentationLayer;
    CABasicAnimation* go = [CABasicAnimation animationWithKeyPath:@"transform.scale.x"];
    go.fromValue = @(shown ? shown.transform.m11 : reached); go.toValue = @1; go.duration = 0.18; go.removedOnCompletion = NO; go.fillMode = kCAFillModeBoth;
    fill.transform = CATransform3DIdentity; [fill addAnimation:go forKey:@"go"];
    [CATransaction commit];
    [self leave];
}

- (void)leave
{
    [watch invalidate]; watch = nil;
    if (gView != self) return;
    gView = nil; gOver = YES;
    self.userInteractionEnabled = NO;     // the game can be played from the first moment it shows
    CABasicAnimation* away = [CABasicAnimation animationWithKeyPath:@"opacity"];
    away.fromValue = @1; away.toValue = @0; away.beginTime = CACurrentMediaTime() + 0.12; away.duration = 0.5; away.fillMode = kCAFillModeBoth; away.removedOnCompletion = NO;
    [self.layer addAnimation:away forKey:@"away"];
    [CATransaction flush];
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(0.7 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{ [self removeFromSuperview]; });
}
@end

static void Show(UIWindow* window)
{
    if (gView || gOver || !window) return;
    gView = [[PocketPetLoadingView alloc] initWithFrame:window.bounds];
    [window addSubview:gView];
    [gView layoutIfNeeded];
    [CATransaction flush];
}

// Unity starts its engine and builds the whole world inside the very call in which iOS opens the app, and iOS keeps
// its blank launch picture up until that call returns. So startUnity waits a moment: this screen goes up first.
// (Unity's own development builds put startUnity off the same way.)
@interface NSObject (PocketPetLoading)
- (void)pocketPetStartUnity;
@end
@implementation NSObject (PocketPetLoading)
- (void)pocketPetStartUnity
{
    Ivar at = class_getInstanceVariable([self class], "_window");
    UIWindow* window = at ? object_getIvar(self, at) : nil;
    if (gView || gOver || ![window isKindOfClass:[UIWindow class]]) { [self pocketPetStartUnity]; return; }
    Show(window);
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(0.05 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{ [self pocketPetStartUnity]; });
}
@end

@interface PocketPetLoadingStart : NSObject @end
@implementation PocketPetLoadingStart
+ (void)load
{
    Class app = objc_getClass("UnityAppController");
    Method theirs = app ? class_getInstanceMethod(app, @selector(startUnity)) : NULL, ours = class_getInstanceMethod([NSObject class], @selector(pocketPetStartUnity));
    if (theirs && ours) method_exchangeImplementations(theirs, ours);
}
@end

extern "C" void PocketPetLoadingStep(void) { [gView step]; }
extern "C" void PocketPetLoadingDone(void) { [gView done]; }
