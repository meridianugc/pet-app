// Spoken lines for Pocket Life, using the iPhone's built-in voices (works offline, free).
#import <Foundation/Foundation.h>
#import <AVFoundation/AVFoundation.h>

static AVSpeechSynthesizer* pocketSynth = nil;

// Everything about voices happens on this queue, in order: asking the phone for its voices and starting a line
// take about a tenth of a second each time, and the game stood still for it with every spoken line.
static dispatch_queue_t PocketSpeakQueue()
{
    static dispatch_queue_t q; static dispatch_once_t once;
    dispatch_once(&once, ^{ q = dispatch_queue_create("pocketpet.speak", dispatch_queue_attr_make_with_qos_class(DISPATCH_QUEUE_SERIAL, QOS_CLASS_UTILITY, 0)); });
    return q;
}

static NSArray<AVSpeechSynthesisVoice*>* pocketVoices[2];

static NSArray<AVSpeechSynthesisVoice*>* PocketVoices(BOOL female)
{
    int which = female ? 1 : 0;
    if (pocketVoices[which].count > 0) return pocketVoices[which];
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
    pocketVoices[which] = list;
    return list;
}

static void PocketSay(NSString* text, int female, int variant, float pitch, float rate, float volume, int interrupt)
{
    if (pocketSynth == nil)
    {
        pocketSynth = [[AVSpeechSynthesizer alloc] init];
        // Mix with the game's sound instead of stopping it.
        [[AVAudioSession sharedInstance] setCategory:AVAudioSessionCategoryAmbient withOptions:AVAudioSessionCategoryOptionMixWithOthers error:nil];
    }
    if (interrupt && pocketSynth.isSpeaking) [pocketSynth stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];
    AVSpeechUtterance* u = [AVSpeechUtterance speechUtteranceWithString:text];
    NSArray* voices = PocketVoices(female != 0);
    if (voices.count > 0) u.voice = voices[(NSUInteger)abs(variant) % voices.count];
    else u.voice = [AVSpeechSynthesisVoice voiceWithLanguage:@"en-US"];
    u.pitchMultiplier = pitch;
    u.rate = AVSpeechUtteranceDefaultSpeechRate * rate;
    u.volume = volume;
    [pocketSynth speakUtterance:u];
}

extern "C" void PocketPetSpeak(const char* text, int female, int variant, float pitch, float rate, float volume, int interrupt)
{
    if (text == NULL) return;
    NSString* line = [NSString stringWithUTF8String:text];      // copied now: the game frees its own when this returns
    if (line == nil) return;
    dispatch_async(PocketSpeakQueue(), ^{ @autoreleasepool { PocketSay(line, female, variant, pitch, rate, volume, interrupt); } });
}

extern "C" void PocketPetStopSpeaking()
{
    dispatch_async(PocketSpeakQueue(), ^{ if (pocketSynth != nil) [pocketSynth stopSpeakingAtBoundary:AVSpeechBoundaryImmediate]; });
}
