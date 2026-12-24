using System;

namespace PocketPet
{
    /// Keeps the frames coming at an even beat. A screen only shows a new picture on its own ticks, so a phone
    /// that manages 45 frames a second shows some for one tick and some for two, and everything that moves past
    /// the car judders. When 60 can't be held this settles on 40 (every third tick of a 120 Hz iPhone screen) or
    /// 30 (24 if even that is too much), each evenly spaced, and tries the next one up again once things have been calm for a while.
    public class FramePace
    {
        static readonly int[] Beats = { 60, 40, 30, 24 };
        const float Window = 2, Settle = 1, FirstWait = 40, LongestWait = 640;

        public int Target => Beats[at];
        /// The most it asks for right now: a hot phone gets an even beat it can keep up without getting hotter.
        public int Most => Beats[top];
        /// Frames in the last window that came off the beat, 0 to 1.
        public float Uneven { get; private set; }

        int at, top, frames, off, badWindows;
        float span, settle = 6, calm, wait = FirstWait, sinceUp = 1000;

        /// Feed every frame's length, how hot the phone is (0 to 3) and how often its screen can change.
        /// True when the target just changed.
        public bool Feed(float dt, int heat, int screen)
        {
            // 40 only comes out even on a 120 Hz screen.
            top = heat >= 3 ? 2 : heat == 2 ? screen >= 120 ? 1 : 2 : 0;
            if (at < top) { Go(top); return true; }
            if (settle > 0) { settle -= Math.Min(dt, 0.1f); return false; }
            sinceUp += dt;
            if (dt > 0.12f) return false;                 // something loading, not the pace
            frames++; span += dt;
            if (Math.Abs(dt * Target - 1) > 0.3f) off++;
            if (span < Window) return false;
            Uneven = off / (float)frames;
            bool bad = Uneven > 0.12f;
            float fps = frames / span;
            frames = off = 0; span = 0;
            badWindows = bad ? badWindows + 1 : Math.Max(0, badWindows - 1);
            calm = bad ? 0 : calm + Window;
            if (badWindows >= 2 && at < Beats.Length - 1)
            {
                // A try at going faster that didn't last: wait twice as long before the next one.
                wait = sinceUp < 60 ? Math.Min(wait * 2, LongestWait) : FirstWait;
                // Straight to a beat this speed can hold, not one step at a time.
                int to = at + 1;
                while (to < Beats.Length - 1 && Beats[to] > fps + 1) to++;
                Go(to);
                return true;
            }
            if (at > top && calm >= wait) { Go(at - 1); sinceUp = 0; return true; }
            return false;
        }

        /// Drawing just got lighter: worth trying the faster beat again soon.
        public void Lighter() { wait = 6; }

        /// Back from the background or a loading screen: don't count the first moments.
        public void Rest() { settle = 3; frames = off = 0; span = 0; }

        void Go(int to) { at = to; settle = Settle; badWindows = 0; calm = 0; frames = off = 0; span = 0; }
    }
}
