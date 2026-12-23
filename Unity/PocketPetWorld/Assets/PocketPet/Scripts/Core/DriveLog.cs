using UnityEngine;

namespace PocketPet
{
    /// Watches how smoothly the game runs: frames per second, the worst stretch and where it was, and
    /// memory in use. One log for the whole game; hold the speedometer for two seconds to see it.
    public class DriveLog : MonoBehaviour
    {
        public static string Place = "";              // where you are, set by whoever knows
        public static string Summary { get; private set; } = "Measuring...";
        public static float Fps { get; private set; }          // average over the last second
        public static float Low { get; private set; }          // from the slowest 1 in 20 frames of the last 5 seconds
        public static float WorstFps { get; private set; } = 999;
        public static string WorstPlace { get; private set; } = "";
        public static int Hitches { get; private set; }        // frames longer than a tenth of a second

        readonly float[] recent = new float[300], sorted = new float[300];
        int count, frames; float clock, settle = 5;

        public static void Begin(GameObject on) { if (on.GetComponent<DriveLog>() == null) on.AddComponent<DriveLog>(); }

        public static void Clear() { WorstFps = 999; WorstPlace = ""; Hitches = 0; }

        void OnApplicationPause(bool paused) { settle = 3; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (settle > 0) { settle -= Mathf.Min(dt, 0.1f); clock = 0; frames = 0; return; }     // loading doesn't count
            recent[count++ % recent.Length] = dt;
            if (dt > 0.1f) Hitches++;
            clock += dt; frames++;
            if (clock < 1) return;
            Fps = frames / clock; clock = 0; frames = 0;
            int n = Mathf.Min(count, recent.Length);
            System.Array.Copy(recent, sorted, n);
            System.Array.Sort(sorted, 0, n);
            Low = 1 / Mathf.Max(sorted[Mathf.Clamp((int)(n * 0.95f), 0, n - 1)], 1e-4f);
            if (Fps < WorstFps) { WorstFps = Fps; WorstPlace = Place; }
            long mb = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576;
            Summary = Mathf.RoundToInt(Fps) + " fps, slow frames " + Mathf.RoundToInt(Low) + " fps\nWorst " + Mathf.RoundToInt(WorstFps) + " fps at " + WorstPlace + "\nHitches " + Hitches + ", memory " + mb + " MB";
        }
    }
}
