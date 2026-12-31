using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The High Five, north of Dallas: US 75 and the 635 cross over the old Central Expressway, and four flyovers swing across both
    /// of them on two more levels, the highest almost ninety feet up. Every way in has a way out to the left and to the right. The
    /// Bush Turnpike joins the far ends, so you can drive it round and round.
    public static partial class West
    {
        public const float FiveX = -1300, FiveZ = 8830, FiveThird = TownY + 20.7f, FiveTop = TownY + 27.2f, BushX = -1980, BushZ = 9560;
        static readonly Rect FiveBox = Rect.MinMaxRect(FiveX - 270, FiveZ - 270, FiveX + 270, FiveZ + 270);
        public static Freeway Central => Freeways[3];
        public static Freeway Lbj => Freeways[4];
        /// The four flyovers: from the 75 north, the 75 south, the 635 east and the 635 west, each to the left.
        public static readonly List<Road> Flyovers = new List<Road>();

        static void PlanHighFive()
        {
            const float Climb = 0.075f; Flyovers.Clear(); float Level(float s, float len, float top) => Mathf.Min(top, FreeFoot + Mathf.Min(s, len - s) * Climb);
            var c = new List<Vector3>(); for (float x = -764, s = 0; x >= BushX + 15.9f; x -= 4, s += 4) c.Add(new Vector3(x, Level(s, 1200, OverY), FiveZ)); AddFreeway("US-75", c);
            var l = new List<Vector3>(); for (float z = 8420, s = 0; z <= BushZ - 15.9f; z += 4, s += 4) l.Add(new Vector3(FiveX, Level(s, 1124, FreeY), z)); AddFreeway("I-635", l);
            foreach (var d in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                // Seen from a driver going along d: r is to the right, and a left turn leaves along -r.
                var r = new Vector3(d.z, 0, -d.x); Vector3 P(float along, float right) => new Vector3(FiveX, 0, FiveZ) + d * along + r * right; bool top = d.x != 0; const float Bend = 150, Lat = 18.1f;
                AddRamp("Ramp", new[] { P(-172, 10.8f), P(-155, 11.4f), P(-124, 17.8f), P(-92, 33), P(-64, 62), P(-33, 92), P(-17.8f, 124), P(-11.4f, 155), P(-10.8f, 172) });
                var fly = new List<Vector3> { P(-355, 10.8f), P(-330, 11.4f), P(-296, 17.9f), P(-270, Lat), P(-210, Lat) }; for (int i = 0; i <= 9; i++) { float a = i * 10 * Mathf.Deg2Rad; fly.Add(P(-Bend + Mathf.Sin(a) * (Bend + Lat), -Bend + Mathf.Cos(a) * (Bend + Lat))); }
                fly.AddRange(new[] { P(Lat, -210), P(Lat, -270), P(17.9f, -296), P(11.4f, -330), P(10.8f, -355) }); AddRamp("Flyover", fly.ToArray(), top ? FiveTop : FiveThird); Flyovers.Add(Ramps[Ramps.Count - 1]);
            }
        }

        /// A line to drive along one carriageway, over a ramp and on along the next to its end, in the lane that the ramps leave from.
        public static List<Vector3> Through(Road from, Road ramp, Road to)
        {
            var l = new List<Vector3>(); void Lane(Road r, float s0, float s1) { for (float s = s0; s < s1; s += 4) { var p = r.At(s, out var d); d.y = 0; d.Normalize(); l.Add(W(p + new Vector3(d.z, 0, -d.x) * 3.4f)); } }
            from.Off(ramp.P[0].x, ramp.P[0].z, out _, out float off); to.Off(ramp.P[ramp.P.Count - 1].x, ramp.P[ramp.P.Count - 1].z, out _, out float on); Lane(from, 2, off - 6); foreach (var p in ramp.P) l.Add(W(p)); Lane(to, on + 6, to.Len - 2); return l;
        }
    }
}
