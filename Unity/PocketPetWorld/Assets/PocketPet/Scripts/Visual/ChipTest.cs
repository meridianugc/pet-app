using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Finds out what each part of the picture costs the graphics chip on the phone it runs on. While the big
    /// map covers a frozen game it switches one thing at a time for half a second, measures, and puts it back.
    /// Closing the map halts it; the next time the map opens it goes on. perf.txt gets the list once it's through.
    public class ChipTest
    {
        const int SettleFrames = 12, Frames = 24;

        readonly FrameTiming[] timing = new FrameTiming[1];
        readonly List<string> found = new List<string>();
        readonly Action<string> write;
        int step, frame, counted;
        double sum, normal;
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
            if (++frame <= SettleFrames) return true;
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0) { sum += timing[0].gpuFrameTime; counted++; }
            if (frame < SettleFrames + Frames) return true;
            double ms = counted > 0 ? sum / counted : 0;
            // The normal picture is measured again before each change, so a phone that slows down on the way doesn't blur the result.
            if (plain) { normal = ms; plain = false; Begin(); return true; }
            found.Add(Lighting.Trials[step] + " " + (ms - normal).ToString("+0.0;-0.0;0.0") + " of " + normal.ToString("0.0"));
            plain = true;
            if (++step < Lighting.Trials.Length) { Begin(); return true; }
            Halt();
            Done = true;
            write("CHIP TEST, ms each change makes: " + string.Join(", ", found));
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
            running = false;
            Lighting.Trial(-1);
        }
    }
}
