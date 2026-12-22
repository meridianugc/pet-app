using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace PocketPet
{
    /// Watches how fast the game runs and how much memory it uses on the phone. Writes a line
    /// every 15 seconds to perf.txt, turns the prettiest things down a notch if the phone can't keep
    /// up, and remembers what was going on if the phone closed the game. Tap the clock three times
    /// to see the numbers live.
    public class PerfLog : MonoBehaviour
    {
        public static PerfLog I { get; private set; }
        public float Fps { get; private set; } = 60;
        /// 0 is everything on; 1 and 2 are lighter.
        public int Tier { get; private set; }
        /// Where the player is, for the log.
        public Func<string> Where;
        /// Filled in at launch if last time ended with the phone closing the game.
        public string LastCrash { get; private set; }

        string file, alive;
        float clock, slow, worst, since;
        int frames; float span;
        GUIStyle style;
        public bool Showing;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern long PocketPetMemoryUsed();
        [DllImport("__Internal")] static extern long PocketPetMemoryLeft();
#else
        static long PocketPetMemoryUsed() => UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong();
        static long PocketPetMemoryLeft() => 0;
#endif

        public static float UsedGb => PocketPetMemoryUsed() / 1073741824f;
        public static float LeftGb => PocketPetMemoryLeft() / 1073741824f;

        public static PerfLog Build(Transform parent)
        {
            var go = new GameObject("Perf log");
            go.transform.SetParent(parent, false);
            I = go.AddComponent<PerfLog>();
            I.file = Path.Combine(Application.persistentDataPath, "perf.txt");
            I.alive = Path.Combine(Application.persistentDataPath, "perf-alive.txt");
            try
            {
                if (File.Exists(I.alive)) { I.LastCrash = File.ReadAllText(I.alive); File.Delete(I.alive); }
                if (File.Exists(I.file) && new FileInfo(I.file).Length > 200000) File.Delete(I.file);
                I.Write((I.LastCrash != null ? "closed by the phone last time: " + I.LastCrash + "\n" : "") + "--- " + DateTime.Now.ToString("MMM d HH:mm") + " " + SystemInfo.deviceModel + " " + SystemInfo.systemMemorySize + " MB");
            }
            catch (Exception) { }
            Application.lowMemory += I.Low;
            return I;
        }

        void OnDestroy() { Application.lowMemory -= Low; }

        void Low()
        {
            Write("LOW MEMORY " + Line());
            Resources.UnloadUnusedAssets();
        }

        string Line() => $"{DateTime.Now:HH:mm:ss} {Fps:0} fps, slowest {worst * 1000:0} ms, {UsedGb:0.00} GB used, {LeftGb:0.00} GB left, look {Tier}, {(Where != null ? Where() : "")}";

        void Write(string s) { try { File.AppendAllText(file, s + "\n"); } catch (Exception) { } }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            since += dt;
            frames++; span += dt;
            if (since > 8 && dt < 1) worst = Mathf.Max(worst, dt);
            if (span >= 1) { Fps = frames / span; frames = 0; span = 0; if (since > 20) Judge(); }
            if ((clock += dt) < 15) return;
            clock = 0;
            Write(Line());
            try { File.WriteAllText(alive, Line()); } catch (Exception) { }
            worst = 0;
        }

        /// Ten slow seconds in a row drop the look one notch for the rest of the session.
        void Judge()
        {
            slow = Fps < 46 ? slow + 1 : Mathf.Max(0, slow - 2);
            if (slow < 10 || Tier >= 2) return;
            slow = 0;
            Tier++;
            Write("too slow, look turned down to " + Tier);
        }

        /// Leaving the game the normal way isn't a crash.
        void OnApplicationPause(bool paused) { if (paused) try { File.Delete(alive); } catch (Exception) { } }
        void OnApplicationQuit() { try { File.Delete(alive); } catch (Exception) { } }

        void OnGUI()
        {
            if (!Showing) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(18, Screen.height / 34), normal = { textColor = Color.white } };
            var r = new Rect(Screen.width * 0.36f, 12, Screen.width * 0.3f, Screen.height * 0.12f);
            GUI.Box(r, GUIContent.none);
            GUI.Label(new Rect(r.x + 14, r.y + 6, r.width - 20, r.height), $"{Fps:0} fps   {UsedGb:0.0} GB   {LeftGb:0.0} left   look {Tier}", style);
        }
    }
}
