using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Pacific Plunge's track (see RailCurve for how it's ridden).
    public static class CoasterTrack
    {
        /// x, height, z. The first four are the straight through the station, heading out to sea level's north.
        static readonly Vector3[] Points =
        {
            P(310.7f, -896, 1.2f), P(310.7f, -886, 1.2f), P(310.7f, -876, 1.2f), P(310.7f, -866, 1.2f),
            // The lift hill, alongside the pier.
            P(310.5f, -856, 2.6f), P(309, -846, 6.6f), P(308, -836, 11), P(308, -826, 15.4f), P(308, -816, 19.8f), P(308, -806, 24.2f), P(307.5f, -796, 27.8f),
            // Round the top and down the big drop.
            P(304, -786, 29.2f), P(295, -780, 28.6f), P(286, -783, 26.4f), P(282.3f, -793, 20.6f), P(282, -803, 13.2f), P(282, -813, 6.8f), P(282, -823, 3.0f), P(282, -834, 3.4f),
            // A hill you float over, then a low fast turn just above the waves.
            P(282, -845, 7.8f), P(282, -856, 11.6f), P(282, -867, 11), P(282, -878, 6.8f), P(281, -889, 3.6f), P(276, -899, 2.8f), P(266, -904, 2.9f), P(256, -901, 3.6f), P(250, -892, 5.2f),
            P(248.5f, -881, 7.8f), P(248.5f, -870, 9.2f), P(248.5f, -859, 7.4f), P(248.5f, -848, 4.6f), P(248.5f, -837, 4.6f), P(248.5f, -826, 7.2f), P(248.8f, -815, 9.4f),
            // The high banked turn.
            P(249.6f, -803, 10.4f), P(254.5f, -793, 10.6f), P(263, -790, 10), P(270, -796, 8.8f), P(271.5f, -808, 7.2f), P(270.5f, -820, 5.2f), P(269, -833, 4.4f), P(268.5f, -844, 5.8f),
            // Back over the low turn and round to the station.
            P(268.5f, -855, 7.4f), P(268.5f, -866, 8.2f), P(268.5f, -877, 8.2f), P(269, -888, 8), P(270, -899, 7.8f), P(274, -909, 7.2f), P(283, -916, 6.6f), P(294, -917, 5), P(304, -912, 3), P(309.5f, -904, 1.6f),
        };
        static Vector3 P(float x, float z, float h) => new Vector3(x, h, z);

        /// Everywhere the track goes, with room to spare (boats stay out).
        public static readonly Rect Area = Rect.MinMaxRect(243, -922, 314, -774);

        static readonly RailCurve rail = new RailCurve(Points, new Vector3(310.7f, 1.2f, -877.2f), 5.5f);
        public static RailCurve Rail => rail;

        public static float Length => rail.Length;
        /// How far round the ride the top of the lift hill is.
        public static float Lift => rail.Lift;
        public static void Pose(float s, out Vector3 pos, out Vector3 forward, out Vector3 upward) => rail.Pose(s, out pos, out forward, out upward);
        public static Vector3 At(float s) => rail.At(s);
        public static float Speed(float run) => rail.Speed(run);
        public static float Advance(float run, float dt) => rail.Advance(run, dt);
        public static void Eye(float s, out Vector3 eye, out Vector3 look, out Vector3 head) => rail.Eye(s, out eye, out look, out head);
        public static IEnumerable<(float s, Vector3 p, Vector3 f, Vector3 u)> Every(float gap) => rail.Every(gap);
        public static bool TrackBelow(Vector3 p, float s, float room) => rail.TrackBelow(p, s, room);
    }
}
