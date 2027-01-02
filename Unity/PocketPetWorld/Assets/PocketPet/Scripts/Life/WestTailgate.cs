using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Game day outside Lone Star Stadium: rows of cars and trucks on both sides, and between them the people who came hours early, with
    /// tents, smokers, flags and a game of cornhole.
    public partial class Town
    {
        void PlanTailgate()
        {
            const float y = West.TownY; var r = West.TxPlace("Lone Star Stadium"); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { int a = e, b = f; float x = r.center.x + e * 128, z = r.center.y + f * 47; Put("Tailgate", x - 23, z - 29, x + 23, z + 29, 420, y, t => t.TailgateSteps(V(x, 0, z), a, b)); }
        }

        IEnumerator TailgateSteps(Vector3 c, int e, int f)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(new Rect(c.x - 23, c.z - 29, 46, 58)); var line = Pt("#E8E6DE", 0.2f); int seed = (e + 1) * 9 + (f + 1) * 4 + 3;
            // Three double rows of bays, cars nose in from both lanes.
            for (int row = 0; row < 3; row++)
            {
                float x = c.x - 15 + row * 15; k.Ground(line, Rect.MinMaxRect(x - 0.06f, c.z - 25.2f, x + 0.06f, c.z + 25.2f), 0.024f); for (int i = 0; i <= 18; i++) k.Ground(line, Rect.MinMaxRect(x - 5, c.z - 25.2f + i * 2.8f - 0.05f, x + 5, c.z - 25.2f + i * 2.8f + 0.05f), 0.022f);
                for (int i = 0; i < 18; i++) foreach (int s in new[] { -1, 1 })
                    {
                        int q = seed + row * 31 + i * 7 + s * 3; float z = c.z - 23.8f + i * 2.8f; if (row == 1 && i % 6 > 1 && i % 6 < 5) continue; if (q * 13 % 10 > 6) continue; var at = V(x + s * 2.6f, 0.03f, z); if (q % 5 < 2) ParkedCars.Put("bl-hauler", at, s > 0 ? 270 : 90, new[] { "#E9E8E4", "#1F3E5A", "#8E1F24", "#1F2226", "#5C6369" }[q % 7 % 5]); else BayCar(at, s > 0 ? 270 : 90, q); Solids.Add(new Rect(at.x - 2.5f, z - 0.95f, 5, 1.9f)); if (Pace.Long) yield return null;
                    }
            }
            // The parties, three along the middle row.
            for (int i = 0; i < 3; i++)
            {
                var o = V(c.x, 0, c.z - 15.4f + i * 16.8f); string a = new[] { "#1F3E7A", "#B5281E", "#C9CDD0", "#2F5A3C" }[(seed + i) % 4]; var top = Pt(a, 0.2f); var pole = Pt("#C9CDD0", 0.7f); foreach (int u in new[] { -1, 1 }) foreach (int w in new[] { -1, 1 }) { k.Tube(pole, o + V(u * 1.7f, 0, w * 1.7f), o + V(u * 1.7f, 2.4f, w * 1.7f), 0.04f, 6); Spot(o + V(u * 1.7f, 0, w * 1.7f), 0.06f); }
                for (int j = 0; j < 4; j++) { var q = Quaternion.Euler(0, j * 90, 0); Vector3 p0 = o + q * V(-1.8f, 2.4f, 1.8f), p1 = o + q * V(1.8f, 2.4f, 1.8f), tip = o + Vector3.up * 3.5f; k.Tri(top, p0, p1, tip, Vector2.zero, Vector2.right, Vector2.up); k.Tri(top, p0, tip, p1, Vector2.zero, Vector2.up, Vector2.right); Sheet(k, j % 2 == 0 ? Pt("#F4F1EA", 0.2f) : top, p0 - V(0, 0.35f, 0), p1 - V(0, 0.35f, 0), p1, p0); Sheet(k, j % 2 == 0 ? Pt("#F4F1EA", 0.2f) : top, p1 - V(0, 0.35f, 0), p0 - V(0, 0.35f, 0), p0, p1); }
                // A smoker with its stack, a table of food, flags on a tall pole off the tailgate.
                var g = o + V(3.3f, 0, 0.6f); var iron = Pt("#22262B", 0.4f); k.Tube(iron, g + V(-0.8f, 0.95f, 0), g + V(0.8f, 0.95f, 0), 0.4f, 14); k.Tube(iron, g + V(0.7f, 1.2f, 0), g + V(0.7f, 2.1f, 0), 0.07f, 8); foreach (int u in new[] { -1, 1 }) k.Tube(iron, g + V(u * 0.6f, 0, 0), g + V(u * 0.6f, 0.7f, 0), 0.05f, 6); Solids.Add(new Rect(g.x - 0.9f, g.z - 0.45f, 1.8f, 0.9f)); k.Box(Pt("#F4F1EA", 0.3f), o + V(0, 0.76f, -0.4f), V(2.4f, 0.05f, 0.8f), 0, 0.5f, true, true); foreach (int u in new[] { -1, 1 }) k.Box(pole, o + V(u, 0.38f, -0.4f), V(0.05f, 0.76f, 0.6f)); Solids.Add(new Rect(o.x - 1.2f, o.z - 0.8f, 2.4f, 0.8f)); FairFlag(k, o + V(-2.6f, 0, -2.2f), 6.5f, a, "#F4F1EA"); Spot(o + V(-2.6f, 0, -2.2f), 0.1f);
                SeatAt(g + V(0, 0.02f, 1), 180, Rest.Stand); SeatAt(o + V(0.6f, 0.02f, 0.7f), 190, Rest.Stand); SeatAt(o + V(-0.7f, 0.02f, 0.8f), 160, Rest.Stand); var ch = o + V(-3, 0, 1.4f); int n = seed + i; foreach (float dz in new[] { 0f, 1.1f }) { k.Box(top, ch + V(0, 0.42f, dz), V(0.55f, 0.04f, 0.5f), 0, 0.5f, true, true); k.Box(top, ch + V(-0.28f, 0.72f, dz), V(0.04f, 0.6f, 0.5f), 0, 0.5f, true, true); foreach (int u in new[] { -1, 1 }) foreach (int w in new[] { -1, 1 }) k.Tube(pole, ch + V(u * 0.24f, 0, dz + w * 0.22f), ch + V(u * 0.24f, 0.42f, dz + w * 0.22f), 0.014f, 4, false); SeatAt(ch + V(0, 0.44f, dz), 90, Rest.Chair); } Solids.Add(new Rect(ch.x - 0.3f, ch.z - 0.3f, 0.6f, 1.7f));
                // Cornhole.
                foreach (int u in new[] { -1, 1 }) { var b = o + V(u * 3.2f, 0, 3.9f); k.Box(Sf("timber", "#C79A62"), b + V(0, 0.2f, 0), V(1.2f, 0.06f, 0.6f), Quaternion.Euler(0, 0, u * 14), Vector2.one, true, true); k.Disc(iron, b + V(u * 0.32f, 0.33f, 0), 0.08f, 10); } SeatAt(o + V(-3.4f, 0.02f, 4.7f), 90, Rest.Stand); SeatAt(o + V(3.4f, 0.02f, 4.8f), 270, Rest.Stand);
                fronts.Details.Add(d => { for (int j = 0; j < 9; j++) { var q = o + V(-1 + j % 5 * 0.5f, 0.79f, -0.58f + j / 5 * 0.34f); if (j % 3 == 0) d.Cyl(Pt("#C8322E", 0.4f), q, 0.04f, 0.12f, 8, true, 0.5f, 0.05f); else if (j % 3 == 1) { d.Cyl(Pt("#E7E2D6", 0.5f), q, 0.13f, 0.02f, 12); for (int m = 0; m < 4; m++) d.Dome(Pt("#8A4A26", 0.3f), q + V(Mathf.Cos(m * 1.6f) * 0.05f, 0.02f, Mathf.Sin(m * 1.6f) * 0.05f), 0.04f, 0.04f, 6, 2); } else d.Block(Pt("#F2C23A", 0.3f), q, V(0.16f, 0.2f, 0.07f)); } foreach (float x in new[] { -1.5f, -2.1f }) { d.Block(Pt(n % 2 == 0 ? "#2F6FB8" : "#C8322E", 0.4f), o + V(x, 0.02f, -1.2f), V(0.52f, 0.34f, 0.36f)); d.Block(Pt("#F4F1EA", 0.4f), o + V(x, 0.36f, -1.2f), V(0.54f, 0.06f, 0.38f)); } d.Dome(Pt("#7A4A2A", 0.3f), o + V(1.8f, 0.03f, 3), 0.09f, 0.15f, 9, 4); }); yield return null;
            }
            for (int i = 0; i < 3; i++) RoadLamp(k, V(c.x - 15 + i * 15, 0, c.z + f * 26.6f), V(0, 0, -f), 9); var done = Done(k, lit, fronts, "Tailgate"); while (done.MoveNext()) yield return null;
        }
    }
}
