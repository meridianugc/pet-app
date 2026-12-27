using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Finds out what each part of the picture costs the graphics chip on the phone it runs on. While the big
    /// map covers a frozen game it switches one thing at a time off and on again, three times over, and measures both.
    /// Closing the map halts it; the next time the map opens it goes on. perf.txt gets the list once it's through.
    public class ChipTest
    {
        const int SettleFrames = 8, Frames = 12, Rounds = 3;

        readonly FrameTiming[] timing = new FrameTiming[1];
        readonly List<string> found = new List<string>();
        readonly Action<string> write;
        int step, frame, counted;
        double sum, normal, lastNormal, worked; int round;
        readonly double[] change = new double[Rounds];
        bool plain = true, running;
        float calm;

        public bool Done { get; private set; }

        public ChipTest(Action<string> write) { this.write = write; }

        /// Every frame. True while it's measuring: the game's pace isn't judged on these frames.
        public bool Tick(bool covered)
        {
            if (Done) return false;
            if (!covered) { if (running) Halt(); calm = 0; return false; }
            // Let the map finish sliding in first.
            if ((calm += Time.unscaledDeltaTime) < 1) return false;
            if (!running) { running = true; plain = true; Begin(); return true; }
            FrameTimingManager.CaptureFrameTimings();
            if (++frame <= SettleFrames) { worked = PerfLog.ChipWorked; return true; }
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0) { sum += timing[0].gpuFrameTime; counted++; }
            if (frame < SettleFrames + Frames) return true;
            // The chip's own work where the phone tells it, or else the time from a frame's first work to its last, waiting and all.
            double real = PerfLog.ChipWorked - worked, ms = real > 0 ? real * 1000 / Frames : counted > 0 ? sum / counted : 0;
            // Normal and changed take turns: the chip changes its own speed all the time, and this way both get the same share of it.
            if (plain) { normal += ms; lastNormal = ms; plain = false; Begin(); return true; }
            change[round] = (ms / Math.Max(lastNormal, 0.01) - 1) * 100;
            if (++round < Rounds) { plain = true; Begin(); return true; }
            // The middle one of the three, and how far apart they were: a wide spread means the chip changed speed meanwhile.
            Array.Sort(change);
            found.Add(Lighting.Trials[step] + " " + change[Rounds / 2].ToString("+0;-0;0") + "% (" + change[0].ToString("+0;-0;0") + " to " + change[Rounds - 1].ToString("+0;-0;0") + ") of " + (normal / Rounds).ToString("0.0"));
            round = 0; normal = 0;
            plain = true;
            if (++step < Lighting.Trials.Length) { Begin(); return true; }
            Halt();
            Done = true;
            write("CHIP TEST, what each change does to the chip's ms: " + string.Join(", ", found));
            return false;
        }

        void Begin()
        {
            frame = counted = 0; sum = 0;
            Application.targetFrameRate = 120;      // flat out, or the chip just slows itself down to fit
            Lighting.Trial(plain ? -1 : step);
        }

        void Halt()
        {
            running = false; round = 0; normal = 0;
            if (step < Lighting.Trials.Length && found.Count > 0) write("CHIP TEST so far: " + string.Join(", ", found));
            Lighting.Trial(-1);
        }
    }
}
