using System.Diagnostics;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// The usual taps, on a stopwatch: a button that holds the game up gets its words into perf.txt, next to the freeze.
    public class TapWatch : StandaloneInputModule
    {
        public override void Process()
        {
            var was = eventSystem.currentSelectedGameObject;
            // The words are read before the tap is handled: the button is often gone afterwards.
            string words = "";
            if (was != null) { foreach (var t in was.GetComponentsInChildren<Text>()) if (t.text.Length > 0) { words = t.text; break; } if (words == "") words = was.name; }
            var clock = Stopwatch.StartNew();
            base.Process();
            long took = clock.ElapsedMilliseconds;
            FrameParts.Add("taps", clock.ElapsedTicks);
            if (took < 60) return;
            var now = eventSystem.currentSelectedGameObject;
            if (now != null && now != was) words = now.name;
            PerfLog.Did("tap \"" + (words.Length > 40 ? words.Substring(0, 40) : words) + "\" " + took + " ms");
        }
    }
}
