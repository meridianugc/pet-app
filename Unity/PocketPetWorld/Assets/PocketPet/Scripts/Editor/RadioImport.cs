using UnityEditor;
using UnityEngine;

namespace PocketPet.EditorTools
{
    /// The car radio: songs play straight from storage, so a station costs next to no memory. A car speaker is one speaker, and
    /// these songs have almost nothing above 12 kHz, so one channel at 24 kHz keeps the package small.
    public class RadioImport : AssetPostprocessor
    {
        public override uint GetVersion() => 3;   // bump to reimport the songs after a change here

        void OnPreprocessAudio()
        {
            string at = assetPath.Replace('\\', '/'); if (!at.Contains("/PocketPet/Radio/")) return;
            var radio = (AudioImporter)assetImporter; bool hiss = at.EndsWith("/static.ogg");
            radio.forceToMono = true; radio.loadInBackground = !hiss;
            var r = radio.defaultSampleSettings;
            r.loadType = hiss ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.Streaming; r.compressionFormat = AudioCompressionFormat.Vorbis; r.quality = 0; r.preloadAudioData = hiss;
            r.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate; r.sampleRateOverride = 24000;
            radio.defaultSampleSettings = r;
        }
    }
}
