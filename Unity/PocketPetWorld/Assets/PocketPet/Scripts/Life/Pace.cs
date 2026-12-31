using System.Diagnostics;

namespace PocketPet
{
    /// The clock of whatever is being put up while you play. A builder asks it in its long loops and stops for this frame when it
    /// has had its time: if (Pace.Long) yield return null;
    public static class Pace
    {
        static readonly Stopwatch clock = Stopwatch.StartNew();
        public const double Limit = 4;      // ms

        public static void Begin() => clock.Restart();

        /// True once each time the limit is up, so a routine nobody gave a clock isn't sent away at every turn of its loop.
        public static bool Long { get { if (clock.Elapsed.TotalMilliseconds < Limit) return false; clock.Restart(); return true; } }
    }
}
