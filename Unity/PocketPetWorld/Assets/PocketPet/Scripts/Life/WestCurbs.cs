using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Cars left along the curbs and in the lots of every town in the West outside downtown Santa Monica (that one is in
    /// WestStreetLife.cs): Venice, the Palisades, Los Angeles, the desert, Texas and the mountains.
    public partial class Town
    {
        /// A stretch of curb with room to park. Along is x or z, Curb the edge of the asphalt, Out the way from it into the road (1 or -1).
        struct CurbRun { public bool AlongX; public float Curb, From, To; public int Out; }

        const float CurbSpace = 6.2f;

        /// Fills about half the spaces of these runs. A car faces the way the lane beside it goes.
        IEnumerator CurbCarSteps(CurbRun[] runs, float y, int seed, System.Func<float, float, bool> free = null)
        {
            var k = new Kit { Chart = true }; int n = seed; foreach (var r in runs)
            {
                float yaw = r.AlongX ? r.Out > 0 ? 90 : 270 : r.Out > 0 ? 180 : 0;
                float c = r.Curb + r.Out * 1.1f; for (float a = r.From + CurbSpace / 2; a <= r.To - CurbSpace / 2; a += CurbSpace)
                {
                    n++; if ((n * 7 + seed) % 11 >= 6) continue; float x = r.AlongX ? a : c, z = r.AlongX ? c : a; if (free != null && !free(x, z)) continue;
                    BayCar(k, V(x, y + 0.04f, z), yaw, n * 3 + seed); Solids.Add(r.AlongX ? new Rect(x - 2.15f, z - 0.85f, 4.3f, 1.7f) : new Rect(x - 0.85f, z - 2.15f, 1.7f, 4.3f)); if (n % 5 == 4) yield return null;
                }
            }
            var steps = k.BuildSteps(root, "Parked cars", true, true); while (steps.MoveNext()) yield return null;
        }

        /// A parking lot with palms between its bays, and somebody's car in every third one.
        void CoastLot(Kit k, Kit lit, CityFronts fronts, Rect r)
        {
            PalmLot(k, lit, fronts, r); int bays = Mathf.FloorToInt((r.width - 1) / 2.8f), seed = Mathf.Abs(Mathf.RoundToInt(r.x * 3 + r.y)); float x0 = r.center.x - bays * 1.4f;
            foreach (int e in r.height > 15 ? new[] { -1, 1 } : new[] { 1 }) for (int i = 0; i < bays; i++)
            {
                if (i % 8 == 4 || (i * 7 + seed + e * 3 + 3) % 10 > 2) continue; float x = x0 + i * 2.8f + 1.4f, z = r.center.y + e * (r.height / 2 - 3.1f); if (r.x < -4400 && Mathf.Abs(x + 4356) < 1.5f) continue;      // the way through to the Country Mart's court stays open
                BayCar(k, V(x, 0.04f, z), e > 0 ? 0 : 180, seed + i * 5 + e); Solids.Add(new Rect(x - 0.85f, z - 2.15f, 1.7f, 4.3f));
            }
        }

        void PlanWestCurbs()
        {
            // The village: Antioch Street, the shop side of Sunset, and the streets between them where no lot opens onto them.
            for (int b = 0; b < 3; b++)
            {
                var (x0, x1) = West.VillageX(b); var s = West.VillageStreets[b + 1]; float a = x0 + 9, c = x1 - 9; const float z = West.AntiochZ;
                var runs = new[]
                {
                    new CurbRun { AlongX = true, Curb = z - 5.5f, Out = 1, From = a, To = c }, new CurbRun { AlongX = true, Curb = z + 5.5f, Out = -1, From = a, To = c }, new CurbRun { AlongX = true, Curb = West.SunsetZ - 7, Out = 1, From = a, To = c },
                    new CurbRun { Curb = s.x + s.half, Out = -1, From = b == 2 ? 292 : 251, To = 322 }, new CurbRun { Curb = s.x - s.half, Out = 1, From = b == 1 ? 292 : 251, To = 322 },
                };
                int n = b; Put("Village curb " + b, x0 - 14, z - 8, x1, West.SunsetZ, 190, West.BluffY, t => t.CurbCarSteps(runs, 0, 11 + n * 17, (x, z) => !West.AtGas(x, z, 2)));
            }
            // Venice: Pacific Avenue, Abbot Kinney, and the first streets between them.
            for (int b = 0; b < 5; b++)
            {
                var (x0, x1) = VeniceX[b]; float a = x0 + 9, c = x1 - 9; var runs = new System.Collections.Generic.List<CurbRun>
                {
                    new CurbRun { AlongX = true, Curb = 56, Out = 1, From = a, To = c }, new CurbRun { AlongX = true, Curb = 72, Out = -1, From = a, To = c }, new CurbRun { AlongX = true, Curb = 137, Out = 1, From = a, To = c }, new CurbRun { AlongX = true, Curb = 151, Out = -1, From = a, To = c },
                };
                if (b < 3) { var s = West.VeniceStreets[b]; foreach (int e in new[] { -1, 1 }) { runs.Add(new CurbRun { Curb = s.x + e * s.half, Out = -e, From = 82, To = 95 }); runs.Add(new CurbRun { Curb = s.x + e * s.half, Out = -e, From = 116, To = 129 }); } }
                int n = b; var all = runs.ToArray(); var p = Put("Venice curb " + b, x0, 54, x1 + 18, 152, 190, 0, t => t.CurbCarSteps(all, 0, 70 + n * 13, (x, z) => !West.AtGas(x, z, 2))); p.Hi = 1e5f;
            }
            // Everywhere laid out in blocks: along every side with a street wide enough for it.
            foreach (var cell in West.Cells)
            {
                var c = cell; if (c.Kind == West.Lot.Homes || c.Kind == West.Lot.Under || c.Kind == West.Lot.Keep || c.Kind == West.Lot.Desert || c.Kind == West.Lot.Range || c.Kind == West.Lot.Alpine) continue; var r = c.R; var runs = new System.Collections.Generic.List<CurbRun>(); const float End = 11;
                if (c.X0 > 0 && West.RoomToPark(true, r.xMin - c.X0, r.center.y)) runs.Add(new CurbRun { Curb = r.xMin - c.X0, Out = -1, From = r.yMin + End, To = r.yMax - End });
                if (c.X1 > 0 && West.RoomToPark(true, r.xMax + c.X1, r.center.y)) runs.Add(new CurbRun { Curb = r.xMax + c.X1, Out = 1, From = r.yMin + End, To = r.yMax - End });
                if (c.Z0 > 0 && West.RoomToPark(false, r.yMin - c.Z0, r.center.x)) runs.Add(new CurbRun { AlongX = true, Curb = r.yMin - c.Z0, Out = -1, From = r.xMin + End, To = r.xMax - End });
                if (c.Z1 > 0 && West.RoomToPark(false, r.yMax + c.Z1, r.center.x)) runs.Add(new CurbRun { AlongX = true, Curb = r.yMax + c.Z1, Out = 1, From = r.xMin + End, To = r.xMax - End });
                if (runs.Count == 0) continue; var all = runs.ToArray(); Put("Curb " + c.N, r.xMin - c.X0 - 2, r.yMin - c.Z0 - 2, r.xMax + c.X1 + 2, r.yMax + c.Z1 + 2, 170, West.TownY, t => t.CurbCarSteps(all, 0, 100 + c.N * 7, (x, z) => ClearCurb(c, x, z)));
            }
        }

        /// Not across the way into a parking lot, on a slanting street or against a freeway's post.
        static bool ClearCurb(West.Cell c, float x, float z)
        {
            if (West.AtGas(x, z, 2) || LaOnSlant(new Vector2(x, z), 4) || West.Roofed(x, z, 3)) return false; var r = c.R;
            foreach (var q in West.PlotOf(c).Cars)
            {
                if ((x < r.xMin && q.xMin < r.xMin + 3 || x > r.xMax && q.xMax > r.xMax - 3) && z > q.yMin - 3 && z < q.yMax + 3) return false;
                if ((z < r.yMin && q.yMin < r.yMin + 3 || z > r.yMax && q.yMax > r.yMax - 3) && x > q.xMin - 3 && x < q.xMax + 3) return false;
            }
            return true;
        }
    }

    public static partial class West
    {
        /// Is the street whose asphalt ends here wide enough to leave a car on, with the lane beside it still open?
        public static bool RoomToPark(bool inland, float curb, float mid)
        {
            foreach (var r in LaRoads)
            {
                if (r == SunsetSlant || r == MonicaSlant || r.Country || r.Half < 5.4f || r.Half > 10 && r.Half < 11.4f || Mathf.Abs(r.P[0].x - r.P[r.P.Count - 1].x) < 0.1f != inland) continue;
                if (Mathf.Abs(Mathf.Abs((inland ? r.P[0].x : r.P[0].z) - curb) - r.Half) > 0.3f) continue; float a = inland ? r.Box.yMin : r.Box.xMin, b = inland ? r.Box.yMax : r.Box.xMax; if (mid > a && mid < b) return true;
            }
            return false;
        }
    }
}
