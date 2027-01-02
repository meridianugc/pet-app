using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace PocketPet
{
    /// Watches how fast the game runs and how much memory it uses on the phone. Writes a line
    /// every 15 seconds to perf.txt, with what held up every long frame, turns the prettiest things down
    /// a notch if the phone can't keep up (and back up once it can), and remembers what was going on if the phone closed the game. Tap the clock three times
    /// to see the numbers live.
    public class PerfLog : MonoBehaviour
    {
        public static PerfLog I { get; private set; }
        public float Fps { get; private set; } = 60;
        /// 0 is everything on; 1 and 2 are lighter.
        public int Tier { get; private set; }
        /// A phone with 6 GB of memory or less (an iPhone 12 Pro, say): it starts at look 1 and stays there or
        /// below. That only softens shadows and edges a little; what you can see stays the same as on any phone.
        public static readonly bool OlderPhone = Application.platform == RuntimePlatform.IPhonePlayer && SystemInfo.systemMemorySize < 6500;
        static int Best => OlderPhone ? 1 : 0;
        /// Where the player is, for the log.
        public Func<string> Where;
        /// Filled in at launch if last time ended with the phone closing the game.
        public string LastCrash { get; private set; }

        /// Holds the frames to an even beat (60, 40 or 30 a second).
        public readonly FramePace Pace = new FramePace();
        /// The big map is up over a frozen game: the moment to measure what the picture costs.
        public Func<bool> Covered;
        ChipTest chip;
        /// Seconds the graphics chip has worked for the game so far, without the waiting in between (0 where nobody can tell).
        public static double ChipWorked => PocketPetChipWorked();
        /// Test tours run as fast as they can.
        public bool Free;

        string file, alive;
        PerfMail mail;
        float clock, slow, worst, since;
        int frames; float span;
        GUIStyle style;
        public bool Showing;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern long PocketPetMemoryUsed();
        [DllImport("__Internal")] static extern long PocketPetMemoryLeft();
        [DllImport("__Internal")] static extern int PocketPetHeat();
        [DllImport("__Internal")] static extern int PocketPetLowPower();
        [DllImport("__Internal")] static extern int PocketPetScreenRate();
        [DllImport("__Internal")] static extern long PocketPetMemoryGraphics();
        [DllImport("__Internal")] static extern int PocketPetBuildNumber();
        [DllImport("__Internal")] static extern void PocketPetShareSmallShapes(int share);
        [DllImport("__Internal")] static extern void PocketPetTidyShapes();
        [DllImport("__Internal")] static extern void PocketPetShapeGoes(int points, int indexes);
        [DllImport("__Internal")] static extern long PocketPetSmallShapes(int what);
        [DllImport("__Internal")] static extern int PocketPetHeldList(int kind, int most, byte[] words, int room);
        [DllImport("__Internal")] static extern double PocketPetChipWorked();
        [DllImport("__Internal")] static extern int PocketPetPassesLook(int start);
        [DllImport("__Internal")] static extern int PocketPetPassesRead(int pictures, byte[] words, int room);
#else
        static int PocketPetPassesLook(int start) => 0;
        static int PocketPetPassesRead(int pictures, byte[] words, int room) => 0;
        static int PocketPetHeldList(int kind, int most, byte[] words, int room) => 0;
        static void PocketPetShareSmallShapes(int share) { }
        static void PocketPetTidyShapes() { }
        static void PocketPetShapeGoes(int points, int indexes) { }
        static long PocketPetSmallShapes(int what) => 0;
        static double PocketPetChipWorked() => 0;
        static long PocketPetMemoryGraphics() => 0;
        static int PocketPetBuildNumber() => 0;
        static int PocketPetHeat() => 0;
        static int PocketPetLowPower() => 0;
        static int PocketPetScreenRate() => 60;
        /// Everything the game holds, graphics included, the way the phone counts it (on Linux the graphics are
        /// drawn by the processor, so they're in here too).
        static long PocketPetMemoryUsed()
        {
            try { foreach (var line in File.ReadLines("/proc/self/status")) if (line.StartsWith("RssAnon:")) return long.Parse(line.Substring(8).Replace("kB", "").Trim()) * 1024; }
            catch (Exception) { }
            return UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong();
        }
        static long PocketPetMemoryLeft() => 0;
#endif

        // Small shapes share blocks of graphics memory (PocketPetShapes.mm), from the very start, which is where most of the
        // town's shapes come from: about 100,000 of them, and some 400 MB of empty pages at home. The first try (TestFlight 410)
        // never got through building the world, most likely because iOS closes a game that takes over 10 seconds to open; the
        // loading screen fixed that in 454, and sharing from 25 seconds on has given no trouble since 448. Each launch leaves a
        // mark until it has run for a minute. If a launch doesn't get there, the next one waits until the world is up, and if
        // that doesn't last a minute either, this version goes without from then on.
        const string Sharing = "smallShapesGaveUp", Early = "smallShapesEarly";
        static bool sharing, sure, early, told; float sharedAt;

        /// Before the world is built. After a launch that didn't last it only counts what the engine asks for.
        public static void ShareSmallShapes()
        {
            string game = Application.buildGUID;
            early = sharing = PlayerPrefs.GetString(Early, "") != game && PlayerPrefs.GetString(Sharing, "") != game;
            if (early) { PlayerPrefs.SetString(Early, game); PlayerPrefs.Save(); }
            PocketPetShareSmallShapes(early ? 1 : 0);
        }

        void ShareWhenReady()
        {
            if (early && !told) { told = true; Write("SMALL SHAPES from the very start in shared blocks"); }
            if (sure || Time.realtimeSinceStartup < 25) return;
            if (!sharing)
            {
                if (PlayerPrefs.GetString(Sharing, "") == Application.buildGUID) { sure = true; return; }
                PlayerPrefs.SetString(Sharing, Application.buildGUID); PlayerPrefs.Save();
                Write("SMALL SHAPES from here on in shared blocks"); sharing = true; sharedAt = Time.unscaledTime;
                PocketPetShareSmallShapes(1);
            }
            else if (Time.unscaledTime - sharedAt > 60) SharedFine();
        }

        static void SharedFine() { sure = true; PlayerPrefs.DeleteKey(Sharing); PlayerPrefs.DeleteKey(Early); PlayerPrefs.Save(); }

        // What the graphics chip spends a picture on (PocketPetPasses.mm): twelve pictures long, once a minute.
        const int Pictures = 12; float nextLook = 40; int lookFrom = -1; float lookEnd, keptFrom, keptIn; int looks; string hiddenWord = ""; readonly byte[] passWords = new byte[2000];

        void LookAtPasses()
        {
            if (lookFrom < 0)
            {
                if (Time.unscaledTime < nextLook) return;
                nextLook = Time.unscaledTime + 60;
                if (PocketPetPassesLook(1) == 0) { nextLook = float.MaxValue; return; }
                // Every fourth look with all the shadows drawn every picture, to see on the phone what the turns save.
                Lighting.FarInTurn = ++looks % 4 != 0; hiddenWord = OutOfSight.Word; if (OutOfSight.On && looks % 4 == 2) { OutOfSight.On = false; hiddenWord += " but all drawn for this look"; } keptFrom = Lighting.FarKept;
                lookFrom = Time.frameCount; lookEnd = 0;
            }
            else if (lookEnd == 0) { if (Time.frameCount - lookFrom >= Pictures) { PocketPetPassesLook(0); lookEnd = Time.unscaledTime; keptIn = Lighting.FarKept - keptFrom; Lighting.FarInTurn = true; if (hiddenWord.EndsWith("this look")) OutOfSight.On = true; } }
            else if (Time.unscaledTime - lookEnd > 1)
            {
                lookFrom = -1; int n = PocketPetPassesRead(Pictures, passWords, passWords.Length);
                if (n > 0) Write($"{DateTime.Now:HH:mm:ss} CHIP PASSES (corners + dots, ms a picture), a far shadow slice kept in {keptIn:0} of {Pictures}{hiddenWord}, {HeatWords[Mathf.Clamp(Heat, 0, 3)]}, {(Where != null ? Where() : "")}: " + System.Text.Encoding.UTF8.GetString(passWords, 0, n));
            }
        }

        /// A shape about to go to the graphics chip that ShapeShelf will put away again: kept apart from the ones that stay,
        /// or a few of those would hold on to nearly every shared block (TestFlight 468: 378 MB of blocks for 139 in use).
        public static void ComesAndGoes(int points, int indexes) => PocketPetShapeGoes(points, indexes);

        // Every two minutes: which pictures and which sizes of buffer hold the memory. It climbs while driving round home on the phone
        // (473: 1.0 to 1.5 GB in half an hour; 480: pictures 265 to 410 MB, buffers 330 to 840) and never in a test.
        float nextList = 60; readonly byte[] listWords = new byte[1200];
        void SayHeld()
        {
            if (Time.unscaledTime < nextList) return; nextList = Time.unscaledTime + 120;
            string Kind(int k, int most) { int n = PocketPetHeldList(k, most, listWords, listWords.Length); return n > 0 ? System.Text.Encoding.UTF8.GetString(listWords, 0, n) : ""; }
            string pictures = Kind(2, 14), buffers = Kind(0, 8); if (pictures != "") Write($"HELD IN PICTURES, MB: {pictures} | IN BUFFERS: {buffers}");
        }

        static string SmallShapes()
        {
            PocketPetTidyShapes();
            if (PocketPetSmallShapes(2) + PocketPetSmallShapes(4) == 0) return "";
            return $"SMALL SHAPES {(sharing ? "in shared blocks" : "on their own")}: {PocketPetSmallShapes(0)} MB of blocks, {PocketPetSmallShapes(1) >> 20} MB of it in use; so far {PocketPetSmallShapes(2)} shared, {PocketPetSmallShapes(3) >> 20} MB of empty pages saved; {PocketPetSmallShapes(4)} on their own, {PocketPetSmallShapes(5) >> 20} MB empty; no room {PocketPetSmallShapes(6)} times; {PocketPetSmallShapes(7)} known to come and go, in {PocketPetSmallShapes(9)} MB with {PocketPetSmallShapes(8) >> 20} in use; besides those {PocketPetSmallShapes(10) >> 20} MB in {PocketPetSmallShapes(11)} buffers and {PocketPetSmallShapes(12) >> 20} MB in {PocketPetSmallShapes(13)} blocks of the engine's own, {PocketPetSmallShapes(14) >> 20} MB in {PocketPetSmallShapes(15)} pictures; far view {ShapeShelf.FarPieces} pieces, {ShapeShelf.FarBytes >> 20} MB";
        }

        public static float UsedGb => PocketPetMemoryUsed() / 1073741824f;
        /// Where it goes: what the engine set aside and really uses, the scripts, and the graphics.
        public static string Split()
        {
            long MB(long b) => b / 1048576;
            return $"engine {MB(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong())} of {MB(UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong())} MB, scripts {MB(UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong())} of {MB(UnityEngine.Profiling.Profiler.GetMonoHeapSizeLong())} MB, graphics {MB(PocketPetMemoryGraphics())} MB" + ShapeShelf.Word;
        }
        /// 0 cool, 1 warm, 2 hot (the phone slows itself down), 3 critical.
        public static int Heat => PocketPetHeat();
        static readonly int ScreenRate = PocketPetScreenRate();
        static readonly string[] HeatWords = { "cool", "warm", "hot", "critical" };
        public static float LeftGb => PocketPetMemoryLeft() / 1073741824f;

        public static PerfLog Build(Transform parent)
        {
            var go = new GameObject("Perf log");
            go.transform.SetParent(parent, false);
            I = go.AddComponent<PerfLog>();
            I.Tier = Best;
            I.file = Path.Combine(Application.persistentDataPath, "perf.txt");
            I.alive = Path.Combine(Application.persistentDataPath, "perf-alive.txt");
            try
            {
                if (File.Exists(I.alive)) { I.LastCrash = File.ReadAllText(I.alive); File.Delete(I.alive); }
                if (File.Exists(I.file) && new FileInfo(I.file).Length > 200000) { File.Delete(I.file); PerfMail.StartOver(); }
                I.Write((I.LastCrash != null ? "closed by the phone last time: " + I.LastCrash + "\n" : "") + "--- " + DateTime.Now.ToString("MMM d HH:mm") + " " + SystemInfo.deviceModel + " " + SystemInfo.systemMemorySize + " MB, build " + PocketPetBuildNumber() + $", the phone allows {UsedGb + LeftGb:0.00} GB, {Screen.width}x{Screen.height} at up to {ScreenRate} a second");
            }
            catch (Exception) { }
            if (Application.platform == RuntimePlatform.IPhonePlayer || Environment.GetEnvironmentVariable("POCKET_MAIL") == "1") I.mail = new PerfMail(I.file, PocketPetBuildNumber());
            Application.lowMemory += I.Low;
            FrameParts.Start();
            return I;
        }

        void OnDestroy() { Application.lowMemory -= Low; }

        void Low()
        {
            Write("LOW MEMORY " + Line());
            Resources.UnloadUnusedAssets();
        }

        // How fast the battery drains is the one true reading of the heat the whole phone makes. A phone
        // on the charger, or with its screen turned right up, gets hot without the game's help.
        static string Battery() => SystemInfo.batteryLevel < 0 ? "" : $", battery {SystemInfo.batteryLevel * 100:0}%{(SystemInfo.batteryStatus == BatteryStatus.Charging ? " and charging" : SystemInfo.batteryStatus == BatteryStatus.Discharging ? "" : " and plugged in")}, screen {Screen.brightness * 100:0}% bright";

        string Line() => $"{DateTime.Now:HH:mm:ss} {Fps:0} fps of {Pace.Target}, {Pace.Uneven * 100:0}% uneven, slowest {worst * 1000:0} ms, {Work()}{UsedGb:0.00} GB used, {LeftGb:0.00} GB left ({Split()}), {HeatWords[Mathf.Clamp(Heat, 0, 3)]}{(PocketPetLowPower() != 0 ? ", low power mode" : "")}{Battery()}, look {Tier}, {(Where != null ? Where() : "")}";

        // How long the scripts, the draw commands and the graphics chip each took, so a slow stretch shows which one it was.
        readonly FrameTiming[] timing = new FrameTiming[1];
        double scriptsMs, drawMs, graphicsMs; int timed;

        void Time3()
        {
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timing) == 0) return;
            scriptsMs += timing[0].cpuMainThreadFrameTime; drawMs += timing[0].cpuRenderThreadFrameTime; graphicsMs += timing[0].gpuFrameTime; timed++;
        }

        string Work() => timed == 0 ? "" : $"game {scriptsMs / timed:0} ms, draw calls {drawMs / timed:0} ms, graphics chip {graphicsMs / timed:0} ms, ";

        public void Write(string s) { try { File.AppendAllText(file, s + "\n"); } catch (Exception) { } }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            since += dt;
            mail?.Tick(dt);
            if (Measure()) return;
            frames++; span += dt;
            if (since > 8 && dt < 1) worst = Mathf.Max(worst, dt);
            Held(dt);
            LookAtPasses();
            KeepPace(dt);
            Time3();
            if (span >= 1) { Fps = frames / span; frames = 0; span = 0; if (since > 20 && !resting) Judge(); }
            if ((clock += dt) < (LeftGb > 0 && LeftGb < 0.4f ? 4 : 15)) return;      // more often when it's getting tight
            clock = 0;
            string parts = FrameParts.Line(); Write(Line()); Write(parts); if (Free) Debug.Log("[PocketPet] " + Line() + "\n" + parts);
            ShareWhenReady(); string small = SmallShapes(); if (small != "") Write(small); SayHeld();
            try { File.WriteAllText(alive, Line()); } catch (Exception) { }
            if (rests > 0) { Write($"at rest {restedFor:0} s of the last 15, at 30 a second"); rests = resting ? 1 : 0; restedFor = 0; }
            worst = 0; scriptsMs = drawMs = graphicsMs = 0; timed = 0;
        }

        // ---------- What held up a frame ----------

        static string part = "", longestPart = "";
        static long partFrom, longest;
        static readonly System.Text.StringBuilder built = new System.Text.StringBuilder();
        static string builtBefore = "";   // what was done earlier in the frame that is only now over: a tap comes before this Update
        int collections = -1; float nextHeld;

        /// Which part of the game runs from here on. Costs next to nothing, so every tick calls it.
        public static void At(string name)
        {
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            if (now - partFrom > longest) { longest = now - partFrom; longestPart = part; }
            FrameParts.Add(part, now - partFrom);
            part = name; partFrom = now;
        }

        /// Something big was just built or taken down: worth naming if this frame turns out long.
        public static void Did(string what) { if (built.Length < 160) built.Append(built.Length > 0 ? ", " : "").Append(what); }

        /// A frame over a tenth of a second: writes down the likely cause.
        void Held(float dt)
        {
            At("");
            int gc = GC.CollectionCount(0);
            if (dt > 0.1f && since - dt > 8 && Time.unscaledTime > nextHeld && !away)
            {
                nextHeld = Time.unscaledTime + 2;
                double ms = longest * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                Write($"{DateTime.Now:HH:mm:ss} HELD {dt * 1000:0} ms, most of it in {(longestPart == "" ? "drawing or loading" : longestPart)} ({ms:0} ms)"
                    + $", longest step {FrameParts.Longest(out double step)} {step:0} ms"
                    + (builtBefore.Length + built.Length > 0 ? ", just did: " + builtBefore + (builtBefore != "" && built.Length > 0 ? ", " : "") + built : "") + (collections >= 0 && gc > collections ? ", script memory cleaned" : "") + ", " + (Where != null ? Where() : ""));
            }
            FrameParts.NextFrame();
            away = false; collections = gc; builtBefore = built.Length > 0 ? built.ToString() : ""; built.Clear(); longest = 0; longestPart = "";
        }

        /// Another app was in front: the time away is no freeze.
        bool away;
        bool measuring; float mapUp, nextCount;

        public static bool TestChip = Application.platform != RuntimePlatform.IPhonePlayer;

        bool Measure()
        {
            // Both only on request now: counting froze the phone for 1.8 s when the map opened (TestFlight 439), and the chip
            // test runs the graphics chip flat out on a phone that's too hot already.
            if (!TestChip) return false;
            chip ??= new ChipTest(Write);
            // The big map covers a frozen game: a good moment to count what's in memory.
            if (Covered != null && Covered()) { if ((mapUp += Time.unscaledDeltaTime) > 0.6f && Time.unscaledTime > nextCount) { nextCount = Time.unscaledTime + 420; Did("counted what's in memory"); Write(Inventory.Take()); } } else mapUp = 0;
            bool was = measuring;
            measuring = chip.Tick(Covered != null && Covered());
            if (measuring) { At(""); longest = 0; return true; }
            if (was) { if (!Free) Application.targetFrameRate = Pace.Target; Pace.Rest(); frames = 0; span = 0; }
            return false;
        }

        void KeepPace(float dt)
        {
            if (Free) return;
            bool still = Still(dt);
            if (still != resting) { resting = still; Application.targetFrameRate = resting ? Math.Min(Pace.Target, 30) : Pace.Target; Pace.Rest(); if (resting) { slow = 0; rests++; } }
            if (resting) { restedFor += dt; return; }
            int was = Pace.Target;
            if (!Pace.Feed(dt, Heat, ScreenRate)) return;
            Application.targetFrameRate = Pace.Target;
            Write($"{DateTime.Now:HH:mm:ss} pace {was} to {Pace.Target} a second, {Pace.Uneven * 100:0}% of frames were uneven, {HeatWords[Mathf.Clamp(Heat, 0, 3)]}");
        }

        /// The camera, to see whether the view is standing still.
        public Transform Eye;
        bool resting; int rests; float restedFor, stillFor; Vector3 eyeWas; Quaternion turnWas;

        /// Nobody touches the screen and the view hasn't moved for a few seconds: half the pictures look the same then, and
        /// the phone cools down. The first touch brings the full beat back at once.
        bool Still(float dt)
        {
            if (Eye == null || dt <= 0) return false;
            Eye.GetPositionAndRotation(out var at, out var turn);
            bool moved = (at - eyeWas).magnitude > 0.08f * dt + 0.0005f || Quaternion.Angle(turn, turnWas) > 1.5f * dt + 0.02f;
            eyeWas = at; turnWas = turn;
            stillFor = moved || Input.touchCount > 0 ? 0 : stillFor + dt;
            return stillFor > 4;
        }

        float good, patience = 60, turnedUp = -1000;

        /// Ten slow seconds in a row drop the look one notch. A good minute brings it back; if that
        /// turns out too much for the phone, it waits twice as long before trying again.
        void Judge()
        {
            // Behind means a slower beat than the phone's heat allows, or not even keeping that one.
            slow = Pace.Target < Pace.Most || Fps < Pace.Target * 0.85f ? slow + 1 : Mathf.Max(0, slow - 2);
            // A warm phone soon slows itself down. Drawing fewer dots now keeps it from getting that far.
            if (Heat >= 1 && Tier == 0) slow = 10;
            good = Fps > 56 && Heat == 0 ? good + 1 : 0;
            if (slow >= 10 && Tier < 2)
            {
                if (Time.unscaledTime - turnedUp < 90) patience = Mathf.Min(patience * 2, 960);
                slow = 0; good = 0; Tier++; Pace.Lighter();
                Write((Heat >= 1 && Tier == 1 ? "warm" : "too slow") + ", drawn at " + Lighting.Scales[Tier] * 100 + "% from here (look " + Tier + ")");
            }
            else if (good >= patience && Tier > Best)
            {
                good = 0; Tier--; turnedUp = Time.unscaledTime;
                Write("running well, look back up to " + Tier);
            }
        }

        /// Leaving the game the normal way isn't a crash.
        /// A screenshot, the control center or a call lying over the game stops it too: named, so it isn't taken for a freeze.
        void OnApplicationFocus(bool focused) { Did(focused ? "back in front" : "something of the phone's came over the game"); }
        void OnApplicationPause(bool paused) { if (paused && sharing && !sure) SharedFine(); Pace.Rest(); if (!paused) { away = true; Write($"{DateTime.Now:HH:mm:ss} back from another app"); } else Write($"{DateTime.Now:HH:mm:ss} leaving for another app, {UsedGb:0.00} GB used"); if (paused) try { File.Delete(alive); } catch (Exception) { } }
        void OnApplicationQuit() { try { File.Delete(alive); } catch (Exception) { } }

        void OnGUI()
        {
            if (!Showing) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(18, Screen.height / 34), normal = { textColor = Color.white } };
            var r = new Rect(Screen.width * 0.36f, 12, Screen.width * 0.3f, Screen.height * 0.12f);
            GUI.Box(r, GUIContent.none);
            GUI.Label(new Rect(r.x + 14, r.y + 6, r.width - 20, r.height), $"{Fps:0} fps   {UsedGb:0.0} GB   {LeftGb:0.0} left   {HeatWords[Mathf.Clamp(Heat, 0, 3)]}   look {Tier}", style);
        }
    }
}
