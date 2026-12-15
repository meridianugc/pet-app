// Spoken lines for Pocket Life, using the iPhone's built-in voices (works offline, free).
#import <Foundation/Foundation.h>
#import <AVFoundation/AVFoundation.h>

static AVSpeechSynthesizer* pocketSynth = nil;

static NSArray<AVSpeechSynthesisVoice*>* PocketVoices(BOOL female)
{
    NSMutableArray* list = [NSMutableArray array];
    for (AVSpeechSynthesisVoice* v in [AVSpeechSynthesisVoice speechVoices])
    {
        if (![v.language hasPrefix:@"en"]) continue;
        if (@available(iOS 13.0, *))
        {
            if (v.gender == AVSpeechSynthesisVoiceGenderUnspecified) continue;
            if ((v.gender == AVSpeechSynthesisVoiceGenderFemale) != female) continue;
        }
        [list addObject:v];
    }
    [list sortUsingComparator:^NSComparisonResult(AVSpeechSynthesisVoice* a, AVSpeechSynthesisVoice* b) { return [a.identifier compare:b.identifier]; }];
    return list;
}

extern "C" void PocketPetSpeak(const char* text, int female, int variant, float pitch, float rate, float volume, int interrupt)
{
    if (text == NULL) return;
    if (pocketSynth == nil)
    {
        pocketSynth = [[AVSpeechSynthesizer alloc] init];
        // Mix with the game's sound instead of stopping it.
        [[AVAudioSession sharedInstance] setCategory:AVAudioSessionCategoryAmbient withOptions:AVAudioSessionCategoryOptionMixWithOthers error:nil];
    }
    if (interrupt && pocketSynth.isSpeaking) [pocketSynth stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];
    AVSpeechUtterance* u = [AVSpeechUtterance speechUtteranceWithString:[NSString stringWithUTF8String:text]];
    NSArray* voices = PocketVoices(female != 0);
    if (voices.count > 0) u.voice = voices[(NSUInteger)abs(variant) % voices.count];
    else u.voice = [AVSpeechSynthesisVoice voiceWithLanguage:@"en-US"];
    u.pitchMultiplier = pitch;
    u.rate = AVSpeechUtteranceDefaultSpeechRate * rate;
    u.volume = volume;
    [pocketSynth speakUtterance:u];
}

extern "C" void PocketPetStopSpeaking()
{
    if (pocketSynth != nil) [pocketSynth stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];
}
