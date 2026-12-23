// Taps with a strength (Haptics.cs). Style: 0 light, 1 medium, 2 heavy.
#import <UIKit/UIKit.h>

extern "C" void PocketPetHaptic(int style, float strength)
{
    static UIImpactFeedbackGenerator *taps[3];
    int i = style < 0 ? 0 : style > 2 ? 2 : style;
    if (!taps[i])
    {
        UIImpactFeedbackStyle kinds[3] = { UIImpactFeedbackStyleLight, UIImpactFeedbackStyleMedium, UIImpactFeedbackStyleHeavy };
        taps[i] = [[UIImpactFeedbackGenerator alloc] initWithStyle:kinds[i]];
    }
    [taps[i] impactOccurredWithIntensity:strength];
    [taps[i] prepare];
}
