using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

namespace PocketPet
{
    /// Where the processor's time goes in a frame, for perf.txt: the engine's own steps (everyone's Update, their
    /// LateUpdate, animation, the screens, drawing...) and, inside the scripts, the parts PerfLog.At names.
    /// A stopwatch reading at each edge, so it can stay on in the shipped game.
    public static class FrameParts
    {
        class Part { public string Name; public long Sum, Most, From; }

        static readonly List<Part> steps = new List<Part>();
        static readonly Dictionary<string, Part> named = new Dictionary<string, Part>();
        static readonly List<Part> order = new List<Part>();
        static readonly Comparison<Part> Biggest = (a, b) => b.Sum.CompareTo(a.Sum);
        static int frames; static bool on;
        static Part longest;

        static readonly (Type type, string name)[] Watched =
        {
            (typeof(FixedUpdate), "physics"), (typeof(Update.ScriptRunBehaviourUpdate), "updates"), (typeof(Update.ScriptRunDelayedDynamicFrameRate), "coroutines"),
            (typeof(PreLateUpdate.DirectorUpdateAnimationBegin), "animation"), (typeof(PreLateUpdate.DirectorUpdateAnimationEnd), "animation end"),
            (typeof(PreLateUpdate.ScriptRunBehaviourLateUpdate), "late updates"), (typeof(PostLateUpdate.PlayerUpdateCanvases), "screen layout"),
            (typeof(PostLateUpdate.PlayerEmitCanvasGeometry), "screen shapes"), (typeof(PostLateUpdate.UpdateAllSkinnedMeshes), "skin"), (typeof(PostLateUpdate.ParticleSystemEndUpdateAll), "particles"),
            (typeof(PostLateUpdate.UpdateAllRenderers), "movers"), (typeof(PostLateUpdate.FinishFrameRendering), "drawing"), (typeof(EarlyUpdate.UpdatePreloading), "loading"),
        };

        /// Puts a mark before and after each step. Once, at launch.
        public static void Start()
        {
            if (on) return;
            on = true;
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            Mark(ref loop);
            PlayerLoop.SetPlayerLoop(loop);
        }

        static void Mark(ref PlayerLoopSystem loop)
        {
            if (loop.subSystemList == null) return;
            var all = new List<PlayerLoopSystem>();
            foreach (var s in loop.subSystemList)
            {
                var step = s; string name = null;
                foreach (var (type, n) in Watched) if (type == s.type) name = n;
                if (name == null) { Mark(ref step); all.Add(step); continue; }
                var p = new Part { Name = name }; steps.Add(p);
                all.Add(new PlayerLoopSystem { type = typeof(FrameParts), updateDelegate = () => p.From = Stopwatch.GetTimestamp() });
                all.Add(step);
                all.Add(new PlayerLoopSystem { type = typeof(FrameParts), updateDelegate = () => Took(p, Stopwatch.GetTimestamp() - p.From) });
            }
            loop.subSystemList = all.ToArray();
        }

        static void Took(Part p, long ticks) { p.Sum += ticks; if (ticks > p.Most) p.Most = ticks; if (longest == null || ticks > longestTicks) { longest = p; longestTicks = ticks; } }
        static long longestTicks;

        /// A named part of the scripts ran for this long.
        public static void Add(string name, long ticks)
        {
            if (name.Length == 0) return;
            if (!named.TryGetValue(name, out var p)) named[name] = p = new Part { Name = name };
            p.Sum += ticks; if (ticks > p.Most) p.Most = ticks;
        }

        /// "using var part = FrameParts.In("traffic");" at the top of an Update counts all of it under that name.
        public static Scope In(string name) => new Scope(name);
        public readonly struct Scope : IDisposable
        {
            readonly string name; readonly long from;
            public Scope(string n) { name = n; from = Stopwatch.GetTimestamp(); }
            public void Dispose() => Add(name, Stopwatch.GetTimestamp() - from);
        }

        /// The engine step that took longest since the last frame, for a frame that was held up.
        public static string Longest(out double ms) { ms = longestTicks * 1000.0 / Stopwatch.Frequency; return longest?.Name ?? ""; }
        public static void NextFrame() { frames++; longest = null; longestTicks = 0; }

        /// "Processor, ms a frame: updates 5.1 (12), drawing 2.0 (9) ... | in scripts: cars 1.2 (4) ...", then starts over.
        public static string Line()
        {
            if (frames == 0) return "";
            var text = new StringBuilder("  processor, ms a frame (longest):");
            Put(text, steps, 9); text.Append(" | in scripts:"); Put(text, named.Values, 12);
            foreach (var p in steps) p.Sum = p.Most = 0;
            foreach (var p in named.Values) p.Sum = p.Most = 0;
            frames = 0;
            return text.ToString();
        }

        static void Put(StringBuilder text, IEnumerable<Part> parts, int most)
        {
            order.Clear(); order.AddRange(parts); order.Sort(Biggest);
            double ms = 1000.0 / Stopwatch.Frequency;
            for (int i = 0; i < order.Count && i < most; i++)
            {
                double each = order[i].Sum * ms / frames;
                if (each < 0.05) break;
                text.Append(i == 0 ? " " : ", ").Append(order[i].Name).Append(' ').Append(each.ToString("0.0")).Append(" (").Append((order[i].Most * ms).ToString("0")).Append(')');
            }
        }
    }
}
