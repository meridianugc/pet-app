using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine.Scripting;

namespace PocketPet
{
    /// Times the launch: how long the phone took before the game's own code ran, then every step of building the
    /// world, and how much of it went into a few jobs that many steps share (packing shapes, saving them, clearing
    /// script memory). One line in perf.txt each launch says where the wait went.
    public static class Launch
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern double PocketPetSinceStart();
#else
        static double PocketPetSinceStart() { try { return (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalSeconds; } catch (Exception) { return 0; } }
#endif
        static readonly List<(string what, double ms)> steps = new List<(string, double)>();
        static readonly Dictionary<string, (double ms, int n)> jobs = new Dictionary<string, (double, int)>();
        static long from; static double before, engine; static int cleaned; static bool on, holding; static long kept; static int heldAt;

        public static long Now => Stopwatch.GetTimestamp();
        static double Since(long t) => (Stopwatch.GetTimestamp() - t) * 1000.0 / Stopwatch.Frequency;

        public static void Begin()
        {
            on = true; steps.Clear(); jobs.Clear();
            before = PocketPetSinceStart(); engine = UnityEngine.Time.realtimeSinceStartupAsDouble;
            cleaned = GC.CollectionCount(0); from = Now;
            // Left alone, script memory is searched for garbage every few megabytes: hundreds of times while the world is
            // built, each one stopping everything. Building decides when instead (Breathe).
            holding = true; heldAt = UnityEngine.Time.frameCount; kept = GC.GetTotalMemory(false);
            GarbageCollector.GCMode = GarbageCollector.Mode.Manual;
        }

        const long Room = 96L << 20;      // how much may pile up before it's cleaned

        /// Called often while the world is built: cleans script memory once enough has piled up since last time.
        public static void Breathe()
        {
            if (!holding || GC.GetTotalMemory(false) < kept + Room) return;
            long t = Now; GC.Collect(); kept = GC.GetTotalMemory(false); Job("clearing script memory", t);
        }

        /// Back to cleaning by itself. Called every frame, so it's back on even if the building broke off halfway.
        public static void LetGo()
        {
            if (!holding || UnityEngine.Time.frameCount <= heldAt) return;
            holding = false; GarbageCollector.GCMode = GarbageCollector.Mode.Enabled;
        }

        /// Everything since the last call was this step.
        public static void Did(string what) { if (!on) return; Breathe(); steps.Add((what, Since(from))); from = Now; }

        /// Runs the steps one after the other and times each.
        public static void Run(params Action[] all) { foreach (var a in all) { a(); Did(a.Method.Name); } }

        /// Time a shared job took, inside whatever step it belongs to: t is Launch.Now from when it began.
        public static void Job(string what, long t) { if (!on) return; jobs.TryGetValue(what, out var j); jobs[what] = (j.ms + Since(t), j.n + 1); }

        /// Every step and its milliseconds, for a test computer's log.
        public static string All => "Launch steps: " + string.Join(", ", steps.Select(s => $"{s.what} {s.ms:0}"));

        /// The first picture is up. most: how many of the slowest steps to name.
        public static string End(int most)
        {
            if (!on) return "";
            on = false;
            double world = steps.Sum(s => s.ms);
            return $"LAUNCH {PocketPetSinceStart():0.0} s: {before:0.0} s before the game's code ran (engine {engine:0.0}), {world / 1000:0.0} s building the world, script memory cleaned {GC.CollectionCount(0) - cleaned} times. Shared jobs: "
                + string.Join(", ", jobs.OrderByDescending(j => j.Value.ms).Select(j => $"{j.Key} {j.Value.ms / 1000:0.0} s ({j.Value.n})"))
                + ". Slowest steps: " + string.Join(", ", steps.OrderByDescending(s => s.ms).Take(most).Select(s => $"{s.what} {s.ms / 1000:0.00}"));
        }
    }
}
