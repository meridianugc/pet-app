using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;

namespace PocketPet
{
    /// Times the launch: how long the phone took before the game's own code ran, then every step of building the
    /// world, and how much of it went into a few jobs that many steps share (packing shapes, saving them, clearing
    /// script memory). One line in perf.txt each launch says where the wait went.
    public static class Launch
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern double PocketPetSinceStart();
        // The loading screen over it all (PocketPetLoading.mm): a step is done, and the game is there.
        [DllImport("__Internal")] static extern void PocketPetLoadingStep();
        [DllImport("__Internal")] static extern void PocketPetLoadingDone();
#else
        static void PocketPetLoadingStep() { }
        static void PocketPetLoadingDone() { }
        static double PocketPetSinceStart() { try { return (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalSeconds; } catch (Exception) { return 0; } }
#endif
        static readonly List<(string what, double ms, int gc)> steps = new List<(string, double, int)>(); static int gcWas;
        static readonly Dictionary<string, (double ms, int n)> jobs = new Dictionary<string, (double, int)>();
        static long from; static double before, engine; static int cleaned; static bool on;

        public static long Now => Stopwatch.GetTimestamp();
        static double Since(long t) => (Stopwatch.GetTimestamp() - t) * 1000.0 / Stopwatch.Frequency;

        public static void Begin()
        {
            on = true; steps.Clear(); jobs.Clear(); gcWas = GC.CollectionCount(0);
            before = PocketPetSinceStart(); engine = UnityEngine.Time.realtimeSinceStartupAsDouble;
            cleaned = GC.CollectionCount(0); from = Now;
            // (Cleaning script memory by hand while building saved 1 second in 34 and left the game 400 MB bigger. Don't.)
        }

        // (Taking 96 MB of script memory at once at the start was tried Jan 1: 254 cleanings in "roads" instead of 75, and 8 MB bigger. Don't.)
        /// Script memory handed out since "was" (Held before the work), unless it was cleaned in between. For finding who asks for so much.
        static readonly bool counts = UnityEngine.Application.platform == UnityEngine.RuntimePlatform.LinuxPlayer;
        public static long Held => on && counts ? GC.GetTotalMemory(false) : 0;
        static readonly Dictionary<string, (long bytes, int n)> grew = new Dictionary<string, (long, int)>();
        public static void Grew(string what, long was) { if (!on || !counts) return; long d = GC.GetTotalMemory(false) - was; if (d < 0) return; grew.TryGetValue(what, out var g); grew[what] = (g.bytes + d, g.n + 1); }

        /// Everything since the last call was this step.
        public static void Did(string what) { if (!on) return; int gc = GC.CollectionCount(0); steps.Add((what, Since(from), gc - gcWas)); gcWas = gc; PocketPetLoadingStep(); from = Now; }

        /// Runs the steps one after the other and times each.
        public static void Run(params Action[] all) { foreach (var a in all) { a(); Did(a.Method.Name); } }

        /// Time a shared job took, inside whatever step it belongs to: t is Launch.Now from when it began.
        public static void Job(string what, long t) { if (!on) return; jobs.TryGetValue(what, out var j); jobs[what] = (j.ms + Since(t), j.n + 1); }

        /// Every step and its milliseconds, for a test computer's log.
        public static string All => "Launch steps: " + string.Join(", ", steps.Select(s => $"{s.what} {s.ms:0}{(s.gc > 0 ? " (" + s.gc + ")" : "")}")) + ". Script memory asked for: " + string.Join(", ", grew.Select(g => $"{g.Key} {g.Value.bytes >> 10} KB in {g.Value.n}"));

        /// The first picture is up. most: how many of the slowest steps to name.
        public static string End(int most)
        {
            if (!on) return "";
            on = false; PocketPetLoadingDone();
            double world = steps.Sum(s => s.ms);
            return $"LAUNCH {PocketPetSinceStart():0.0} s: {before:0.0} s before the game's code ran (engine {engine:0.0}), {world / 1000:0.0} s building the world, script memory cleaned {GC.CollectionCount(0) - cleaned} times. Shared jobs: "
                + string.Join(", ", jobs.OrderByDescending(j => j.Value.ms).Select(j => $"{j.Key} {j.Value.ms / 1000:0.0} s ({j.Value.n})"))
                + ". Slowest steps: " + string.Join(", ", steps.OrderByDescending(s => s.ms).Take(most).Select(s => $"{s.what} {s.ms / 1000:0.00}{(s.gc > 2 ? " (cleaned " + s.gc + ")" : "")}"));
        }
    }
}
