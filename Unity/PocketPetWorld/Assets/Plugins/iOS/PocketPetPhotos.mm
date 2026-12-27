// Puts a picture from the game into the phone's own Photos (LifePhotoMode.cs). iOS asks the first time.
#import <UIKit/UIKit.h>

static int lastResult = 0;      // 0 not yet, 1 saved, 2 refused or failed

@interface PocketPetPhotoSaver : NSObject
@end

@implementation PocketPetPhotoSaver
- (void)image:(UIImage *)image didFinishSavingWithError:(NSError *)error contextInfo:(void *)info { lastResult = error == nil ? 1 : 2; }
@end

extern "C" void PocketPetSavePhoto(const char *path)
{
    static PocketPetPhotoSaver *saver;
    if (!saver) saver = [PocketPetPhotoSaver new];
    lastResult = 0;
    UIImage *picture = path ? [UIImage imageWithContentsOfFile:[NSString stringWithUTF8String:path]] : nil;
    if (!picture) { lastResult = 2; return; }
    UIImageWriteToSavedPhotosAlbum(picture, saver, @selector(image:didFinishSavingWithError:contextInfo:), nil);
}

extern "C" int PocketPetPhotoResult() { return lastResult; }
