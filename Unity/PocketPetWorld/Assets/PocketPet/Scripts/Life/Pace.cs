using System.Diagnostics;

namespace PocketPet
{
    /// The clock of whatever is being put up while you play. A builder asks it in its long loops and stops for this frame when it
    /// has had its time: if (Pace.Long) yield return null;
    public static class Pace
    {
        static readonly Stopwatch clock = Stopwatch.StartNew();
        public const double Limit = 4;      // ms

        /// On while the pieces of the West go up as you drive: big kits are then worked out on another core (KitAside).
        public static bool Aside;
        /// The piece waits for that: nothing more to do for it in this frame.
        public static bool Waiting;

        public static void Begin() => clock.Restart();

        /// True once each time the limit is up, so a routine nobody gave a clock isn't sent away at every turn of its loop.
        public static bool Long { get { if (clock.Elapsed.TotalMilliseconds < Limit) return false; clock.Restart(); return true; } }
    }
}
