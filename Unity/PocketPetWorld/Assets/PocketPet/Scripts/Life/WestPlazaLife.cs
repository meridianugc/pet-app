using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// People and things on the big squares of Fort Worth and Dallas: picnics, a band and table tennis in Woodall Park, children in the
    /// water jets and carts at Sundance Square, flower beds and a bronze rider at the courthouse, lunch under the towers.
    public partial class Town
    {
        void PlanPlazaLife()
        {
            float T = West.TownY; void Life(string name, System.Func<Town, Rect, IEnumerator> make) { var c = West.Cells.Find(o => o.Name == name); if (c == null) return; var r = c.R; Put(name + " life", r.xMin, r.yMin, r.xMax, r.yMax, 170, T, t => make(t, r)); }
            Life("Woodall Park", (t, r) => t.WoodallLifeSteps(r)); Life("Sundance Square", (t, r) => t.SundanceLifeSteps(r)); Life("Courthouse", (t, r) => t.CourtLifeSteps(r)); Life("Eyeball plaza", (t, r) => t.EyeLifeSteps(r)); Life("Emerald Tower", (t, r) => t.LunchLifeSteps(r, r.center.x, 24.5f, 38)); Life("Prism Tower", (t, r) => t.LunchLifeSteps(r, r.center.x - 6, 23, 23));
        }

        // ---------- Things to put down ----------

        /// A checked blanket with a basket on it and somebody stretched out.
        void Blanket(Kit k, CityFronts fronts, Vector3 at, float yaw, int seed)
        {
            var q = Quaternion.Euler(0, yaw, 0); string[] hue = { "#C8452F", "#2F6FA8", "#4C8B3B", "#E8B84A", "#7A5AA0" }; k.Box(Pt("#F4EFE2", 0.1f), at + V(0, 0.012f, 0), V(2.1f, 0.02f, 1.9f), yaw); SeatAt(at + q * V(-0.4f, 0.03f, 0), yaw, Rest.Towel); if (seed % 2 == 0) SeatAt(at + q * V(1.6f, 0, 0.3f), yaw + 250, Rest.Stand);
            fronts.Details.Add(d => { var m = Pt(hue[seed % 5], 0.1f); for (int i = 0; i < 5; i++) { d.Box(m, at + q * V(-0.84f + i * 0.42f, 0.024f, 0), V(0.17f, 0.012f, 1.9f), yaw); d.Box(m, at + q * V(0, 0.027f, -0.76f + i * 0.38f), V(2.1f, 0.012f, 0.15f), yaw); } var b = at + q * V(0.65f, 0.03f, 0.35f); d.Box(Sf("weave", "#B08A5A"), b + V(0, 0.13f, 0), V(0.5f, 0.26f, 0.34f), yaw, 0.5f, true, true); for (int i = 0; i < 6; i++) { float a = Mathf.PI * i / 6, e = Mathf.PI * (i + 1) / 6; d.Tube(Sf("weave", "#8E6A40"), b + q * V(Mathf.Cos(a) * 0.23f, 0.26f + Mathf.Sin(a) * 0.24f, 0), b + q * V(Mathf.Cos(e) * 0.23f, 0.26f + Mathf.Sin(e) * 0.24f, 0), 0.016f, 5); } d.Dome(Pt("#7FA83C", 0.4f), at + q * V(0.7f, 0.03f, -0.4f), 0.17f, 0.17f, 10, 3); d.Cyl(Pt("#F4EFE2", 0.5f), at + q * V(0.35f, 0.03f, -0.5f), 0.12f, 0.02f, 12); d.Cyl(Pt("#3E8A5A", 0.8f), at + q * V(0.3f, 0.03f, 0.55f), 0.04f, 0.24f, 8, true, 0.5f, 0.015f); });
        }

        /// A cart on two wheels under a parasol: popcorn (0), hot dogs (1), ice cream (2), flowers (3).
        void StreetCart(Kit k, CityFronts fronts, Vector3 at, float yaw, int kind)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z); string[] hue = { "#C8302A", "#E8B42C", "#7FC4C8", "#6E8B4A" }; var paint = Pt(hue[kind & 3], 0.5f); var white = Pt("#F7F5EF", 0.4f); var steel = Pt("#C4CACF", 0.75f); var dark = Pt("#24282C", 0.4f);
            k.Box(paint, P(0, 0.72f, 0), V(1.7f, 0.62f, 0.85f), yaw, 0.5f, true, true); k.Box(steel, P(0, 1.05f, 0), V(1.8f, 0.05f, 0.95f), yaw, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Tube(dark, P(-0.45f, 0.36f, e * 0.46f), P(-0.45f, 0.36f, e * 0.53f), 0.36f, 18); k.Tube(steel, P(-0.45f, 0.36f, e * 0.45f), P(-0.45f, 0.36f, e * 0.545f), 0.09f, 8); k.Tube(dark, P(0.75f, 0, e * 0.35f), P(0.7f, 0.42f, e * 0.35f), 0.03f, 6); } foreach (int e in new[] { -1, 1 }) k.Tube(steel, P(0.85f, 0.95f, e * 0.3f), P(1.25f, 1.02f, e * 0.3f), 0.02f, 6); k.Tube(steel, P(1.25f, 1.02f, -0.3f), P(1.25f, 1.02f, 0.3f), 0.02f, 6);
            Solids.Add(Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.7f ? new Rect(at.x - 0.55f, at.z - 0.9f, 1.1f, 1.8f) : new Rect(at.x - 0.9f, at.z - 0.55f, 1.8f, 1.1f)); Parasol(PenAt(k, at, yaw), 0.3f, 0.2f, 2.5f, 1.35f, hue[kind & 3], "#F7F5EF"); SeatAt(P(0.1f, 0, 0.95f), yaw + 180, Rest.Stand); SeatAt(P(-0.3f, 0, -1.2f), yaw, Rest.Stand); if (kind % 2 == 0) SeatAt(P(0.7f, 0, -1.7f), yaw - 15, Rest.Stand);
            fronts.Details.Add(d =>
            {
                Vector3 D(float x, float y, float z) => P(x, y, z); switch (kind & 3)
                {
                    case 0: foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) d.Tube(paint, D(-0.35f + a * 0.38f, 1.07f, b * 0.33f), D(-0.35f + a * 0.38f, 1.85f, b * 0.33f), 0.025f, 5); d.Box(paint, D(-0.35f, 1.9f, 0), V(0.86f, 0.1f, 0.76f), yaw, 0.5f, true, true); d.Box(Pt("#F6E8B8", 0.2f), D(-0.35f, 1.2f, 0), V(0.72f, 0.24f, 0.62f), yaw); for (int i = 0; i < 26; i++) d.Dome(Pt(i % 3 == 0 ? "#F0D890" : "#FBF4DC", 0.2f), D(-0.65f + i * 7 % 13 * 0.047f, 1.31f, -0.26f + i * 5 % 11 * 0.052f), 0.045f, 0.05f, 6, 2); for (int i = 0; i < 4; i++) d.Box(i % 2 == 0 ? white : paint, D(0.2f + i * 0.15f, 1.18f, -0.25f), V(0.11f, 0.2f, 0.11f), yaw, 0.5f, true, true); break;
                    case 1: for (int i = 0; i < 6; i++) { d.Tube(Pt("#D9A45C", 0.2f), D(-0.62f + i * 0.14f, 1.11f, -0.16f), D(-0.62f + i * 0.14f, 1.11f, 0.06f), 0.045f, 7); d.Tube(Pt("#A8442A", 0.5f), D(-0.62f + i * 0.14f, 1.15f, -0.18f), D(-0.62f + i * 0.14f, 1.15f, 0.08f), 0.028f, 6); } foreach (var (x, h) in new[] { (0.35f, "#C8302A"), (0.47f, "#E8B42C"), (0.59f, "#F7F5EF") }) { d.Cyl(Pt(h, 0.5f), D(x, 1.07f, -0.25f), 0.04f, 0.17f, 8); d.Cyl(Pt(h, 0.5f), D(x, 1.24f, -0.25f), 0.03f, 0.07f, 7, true, 0.5f, 0.006f); } break;
                    case 2: for (int i = 0; i < 6; i++) { d.Cyl(steel, D(-0.55f + i % 3 * 0.3f, 1.07f, -0.17f + i / 3 * 0.3f), 0.12f, 0.03f, 12); d.Dome(Pt(new[] { "#F6E2C0", "#E8A0B4", "#7A4A2E", "#A8D8B0", "#F0C46A", "#F4EFE8" }[i], 0.3f), D(-0.55f + i % 3 * 0.3f, 1.1f, -0.17f + i / 3 * 0.3f), 0.11f, 0.06f, 10, 3); } for (int i = 0; i < 4; i++) d.Cyl(Pt("#D9A45C", 0.2f), D(0.45f + i % 2 * 0.13f, 1.07f, -0.2f + i / 2 * 0.13f), 0.02f, 0.24f, 8, true, 0.5f, 0.055f); break;
                    default: for (int i = 0; i < 8; i++) { var b = D(-0.7f + i % 4 * 0.42f, 1.07f, -0.2f + i / 4 * 0.38f); d.Cyl(steel, b, 0.1f, 0.2f, 9, true, 0.5f, 0.13f); for (int m = 0; m < 7; m++) d.Dome(Pt(new[] { "#E8452F", "#F0B03C", "#D85A9A", "#F4EFE2", "#8A5AA8" }[(i + m / 4) % 5], 0.2f), b + V(Mathf.Cos(m * 2.4f) * 0.09f, 0.27f + m % 3 * 0.03f, Mathf.Sin(m * 2.4f) * 0.09f), 0.055f, 0.06f, 6, 2); } break;
                }
            });
        }

        /// A drum kit, two amplifiers and microphones, three people playing and singing.
        void StreetBand(Kit k, CityFronts fronts, Vector3 at, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z); var dark = Pt("#1F2124", 0.35f); foreach (int e in new[] { -1, 1 }) { k.Box(dark, P(e * 2.7f, 0.5f, 0.9f), V(0.8f, 1, 0.5f), yaw, 0.5f, true, true); var a = P(e * 2.7f, 0, 0.9f); Spot(a, 0.42f); }
            SeatAt(P(-1.4f, 0, -0.3f), yaw + 180, Rest.Stand); SeatAt(P(0, 0, -0.7f), yaw + 180, Rest.Stand); SeatAt(P(1.4f, 0, -0.2f), yaw + 180, Rest.Stand); SeatAt(P(0, 0.52f, 2), yaw + 180, Rest.Chair); { var a = P(0, 0, 1.2f); Spot(a, 0.55f); }
            fronts.Details.Add(d =>
            {
                var red = Pt("#A8302A", 0.6f); var skin = Pt("#F4EFE2", 0.3f); var steel = Pt("#C4CACF", 0.8f); var brass = Pt("#D9B24A", 0.8f); d.Tube(red, P(0, 0.32f, 0.85f), P(0, 0.32f, 1.35f), 0.31f, 20); d.Tube(skin, P(0, 0.32f, 0.84f), P(0, 0.32f, 0.86f), 0.29f, 20); foreach (var (x, y, z, r) in new[] { (-0.5f, 0.5f, 1.45f, 0.18f), (0.55f, 0.36f, 1.5f, 0.21f), (-0.18f, 0.7f, 1.12f, 0.14f), (0.18f, 0.7f, 1.12f, 0.14f) }) { d.Cyl(red, P(x, y, z), r, 0.17f, 14); d.Cyl(skin, P(x, y + 0.17f, z), r - 0.01f, 0.005f, 14); d.Tube(steel, P(x, 0, z), P(x, y, z), 0.014f, 4); } foreach (var (x, y) in new[] { (-0.85f, 0.98f), (0.8f, 1.12f) }) { d.Tube(steel, P(x, 0, 1.25f), P(x, y, 1.25f), 0.012f, 4); d.Cyl(brass, P(x, y, 1.25f), 0.24f, 0.015f, 18); }
                foreach (float x in new[] { -1.4f, 0, 1.4f }) { d.Cyl(dark, P(x, 0, -1.1f), 0.14f, 0.025f, 12); d.Tube(steel, P(x, 0, -1.1f), P(x, 1.5f, -1.1f), 0.012f, 5); d.Tube(dark, P(x, 1.5f, -1.12f), P(x, 1.58f, -0.98f), 0.028f, 7); } foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 2; i++) d.Tube(Pt("#3A3D42", 0.3f), P(e * 2.7f, 0.28f + i * 0.42f, 0.64f), P(e * 2.7f, 0.28f + i * 0.42f, 0.66f), 0.17f, 16); d.Box(Pt("#6E4A2E", 0.3f), P(0, 0.06f, -2.2f), V(1.1f, 0.1f, 0.42f), yaw + 8, 0.5f, true, true); d.Box(Pt("#8E3B2E", 0.15f), P(0, 0.115f, -2.2f), V(1, 0.015f, 0.34f), yaw + 8);
            });
        }

        /// A table tennis table and two people at it.
        void PingPong(Kit k, Vector3 at, bool alongX, int seed)
        {
            float yaw = alongX ? 90 : 0; var q = Quaternion.Euler(0, yaw, 0); var top = Pt(seed % 2 == 0 ? "#2F6F9A" : "#2F7F5A", 0.4f); var white = Pt("#F7F5EF", 0.4f); var steel = Pt("#5A6066", 0.5f); k.Box(top, at + V(0, 0.74f, 0), V(1.52f, 0.05f, 2.74f), yaw, 0.5f, true, true); k.Box(white, at + V(0, 0.767f, 0), V(0.02f, 0.004f, 2.74f), yaw); foreach (int e in new[] { -1, 1 }) { k.Box(white, at + q * V(e * 0.75f, 0.767f, 0), V(0.03f, 0.004f, 2.74f), yaw); k.Box(white, at + q * V(0, 0.767f, e * 1.355f), V(1.52f, 0.004f, 0.03f), yaw); foreach (int f in new[] { -1, 1 }) k.Tube(steel, at + q * V(f * 0.6f, 0, e * 1.05f), at + q * V(f * 0.6f, 0.72f, e * 0.95f), 0.03f, 6); } k.Box(Pt("#DDE3E6", 0.3f), at + V(0, 0.84f, 0), V(1.7f, 0.15f, 0.02f), yaw, 0.5f, true, true);
            Solids.Add(alongX ? new Rect(at.x - 1.37f, at.z - 0.76f, 2.74f, 1.52f) : new Rect(at.x - 0.76f, at.z - 1.37f, 1.52f, 2.74f)); SeatAt(at + q * V(0.2f, 0, 2), yaw + 180, Rest.Stand); SeatAt(at + q * V(-0.2f, 0, -2), yaw, Rest.Stand);
        }

        /// A round bed of flowers in rings of one color each, a stone edge round it.
        void FlowerRound(Kit k, CityFronts fronts, Vector3 at, float r, int seed)
        {
            k.Ring(Sf("ashlar", "#D9CFBE"), at, r, 0.32f, 24); k.Disc(Sf("soil", "#4A3828"), at + V(0, 0.27f, 0), r - 0.05f, 24); SolidRound(new Vector2(at.x, at.z), r, r); string[] hue = { "#C8302A", "#F0B03C", "#D85A9A", "#F4EFE2", "#7A5AB0", "#E8722E" };
            fronts.Details.Add(d => { var p = PenAt(d, at); for (float q = r - 0.35f; q > 0.2f; q -= 0.5f) { int ring = Mathf.RoundToInt(q / 0.5f), n = Mathf.Max(4, Mathf.RoundToInt(q * 6.28f / 0.45f)); for (int i = 0; i < n; i++) { float a = i * 6.2832f / n; Shrub(p, Mathf.Cos(a) * q, Mathf.Sin(a) * q, 0.23f, "4E7A3C", hue[(ring + seed) % 6], seed + i + ring * 7, 0.26f); } } });
        }

        // ---------- The squares ----------

        IEnumerator WoodallLifeSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); float cx = r.center.x, cz = r.center.y, y = 0.045f;
            // The lawn: picnics, a yoga class on its mats, a game of catch, dogs' owners talking.
            float x0 = r.xMin + 26, x1 = r.xMax - 26, z0 = r.yMin + 17, z1 = cz + 14; for (int i = 0; i < 9; i++) { var at = V(Mathf.Lerp(x0, x1, (i * 37 % 100) / 100f), y, Mathf.Lerp(z0, z1 - 14, (i * 61 % 100) / 100f)); Blanket(k, fronts, at, i * 53, i); if (Pace.Long) yield return null; }
            for (int i = 0; i < 8; i++) { var at = V(cx - 9 + i % 4 * 6, y, z1 - 7 + i / 4 * 3.6f); k.Box(Pt(new[] { "#7A5AA0", "#2F8C8C", "#E07FA0", "#4C6B9A" }[i % 4], 0.2f), at + V(0, 0.012f, 0), V(0.65f, 0.02f, 1.8f)); SeatAt(at + V(0, 0.02f, 0), 0, i % 3 == 0 ? Rest.Towel : Rest.Stand); } yield return null;
            // The band on the stage and the people in front of it.
            StreetBand(k, fronts, V(cx, 0.7f, cz + 31), 0); for (int i = 0; i < 14; i++) SeatAt(V(cx - 9 + i * 1.45f, 0.03f, cz + 21.4f + (i * 7 % 5) * 0.7f), i * 13 % 30 - 15, Rest.Stand); yield return null;
            // Table tennis, chess and a wall of books to borrow along the east walk.
            for (int i = 0; i < 2; i++) PingPong(k, V(r.xMin + 13, 0.03f, cz + 24 + i * 7), false, i); { var b = V(r.xMin + 6, 0.03f, cz + 38); var wood = Sf("timber", "#8E6A46"); foreach (int e in new[] { -1, 1 }) k.Box(wood, b + V(e * 2.2f, 1.1f, 0), V(0.1f, 2.2f, 0.5f), 0, 0.5f, true, true); for (int i = 0; i < 5; i++) k.Box(wood, b + V(0, 0.15f + i * 0.5f, 0), V(4.4f, 0.06f, 0.5f), 0, 0.5f, true, true); k.Box(Pt("#C8452F", 0.4f), b + V(0, 2.3f, 0), V(4.9f, 0.12f, 1), 0, 0.5f, true, true); Solids.Add(new Rect(b.x - 2.3f, b.z - 0.5f, 4.6f, 1)); fronts.Details.Add(d => { for (int i = 0; i < 4; i++) for (int j = 0; j < 34; j++) { if ((i * 5 + j) % 11 == 0) continue; float h = 0.26f + (i * 7 + j * 3) % 5 * 0.03f; d.Box(Pt(new[] { "#8E3B2E", "#2F5A6A", "#C9A45C", "#4C6B3A", "#3A3A5A", "#D8CDB8" }[(i * 5 + j * 7) % 6], 0.3f), b + V(-2.05f + j * 0.122f, 0.18f + i * 0.5f + h / 2, 0), V(0.085f, h, 0.24f + j % 3 * 0.04f), 0, 0.5f, true, true); } }); SeatAt(b + V(0.6f, 0, -1), 0, Rest.Stand); SeatAt(b + V(-1.2f, 0, -1.1f), 10, Rest.Stand); }
            for (int i = 0; i < 3; i++) { StreetCart(k, fronts, V(cx - 26 + i * 26, 0.03f, cz + 20.5f), i == 1 ? 180 : 0, i); FlowerRound(k, fronts, V(cx - 30 + i * 30, 0.03f, r.yMax - 6), 2.1f, i * 2); } yield return null;
            // Bulbs over the tables by the food trucks, children in the splash court.
            for (int i = 0; i < 4; i++) { var a = V(r.xMin + 22 + i * 18, 0, r.yMin + 7.8f); k.Cyl(Sf("timber", "#6E5138"), a, 0.09f, 4, 8); Spot(a, 0.14f); if (i < 3) fronts.Details.Add(d => { BulbString(d, a + V(0, 3.9f, 0), a + V(18, 3.9f, 0), 0.9f); BulbString(d, a + V(0, 3.9f, 0), a + V(9, 3, 4.4f), 0.4f); }); SeatAt(a + V(6, 0, -0.6f), 180, Rest.Stand); SeatAt(a + V(9.4f, 0, 0.2f), 170, Rest.Stand); } for (int i = 0; i < 6; i++) { float a = i * 1.05f; SeatAt(V(r.xMax - 16 + Mathf.Cos(a) * (i % 2 == 0 ? 4.6f : 9.8f), 0.05f, r.yMax - 18 + Mathf.Sin(a) * (i % 2 == 0 ? 4.6f : 9.8f)), 270 - a * Mathf.Rad2Deg, Rest.Stand); }
            var done = Done(k, lit, fronts, "Woodall life"); while (done.MoveNext()) yield return null;
        }

        IEnumerator SundanceLifeSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); var c = V(r.center.x, 0.03f, r.center.y);
            for (int i = 0; i < 9; i++) SeatAt(V(c.x - 35.5f + i % 3 * 5.6f, 0.03f, c.z - 14 + i * 3.7f), i * 67, Rest.Stand); for (int i = 0; i < 3; i++) { StreetCart(k, fronts, V(c.x + 30, 0.03f, c.z - 24 + i * 22), 90, i == 2 ? 3 : i); if (Pace.Long) yield return null; }
            StreetBand(k, fronts, V(c.x + 1, 0.03f, c.z + 1), 90); for (int i = 0; i < 9; i++) SeatAt(V(c.x - 5 - i % 3 * 1.2f, 0.03f, c.z - 5 + i * 1.25f), 90 + i * 11 % 24 - 12, Rest.Stand); yield return null;
            // Raised beds between the umbrellas and the street, seats round them.
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { var at = V(c.x - 12 + i * 13, 0.03f, c.z + e * 34); if (at.z < r.yMin + 9 || at.z > r.yMax - 5) at.z = e < 0 ? r.yMin + 11 : r.yMax - 6; FlowerRound(k, fronts, at, 2.2f, i + e + 1); if (i % 2 == 0) SeatAt(at + V(1.6f, 0.32f, -1.4f), 130, Rest.Chair); if (Pace.Long) yield return null; }
            // Hitching rails, barrels and wagon wheels along the painted wall, folk admiring it.
            fronts.Details.Add(d => { for (int i = 0; i < 6; i++) CurbThing(d, V(r.xMin + 10, 0.03f, c.z - 25 + i * 10), 90, CowCurb[i % CowCurb.Length], i * 3); }); for (int i = 0; i < 4; i++) SeatAt(V(r.xMin + 13.5f + i % 2, 0.03f, c.z - 19 + i * 11), 270, Rest.Stand);
            for (int i = 0; i < 10; i++) if (i % 3 != 1) SeatAt(c + V(-6 + i % 5 * 6.2f + 0.95f, 0.45f, -20 + i / 5 * 40), 270, Rest.Chair);
            var done = Done(k, lit, fronts, "Sundance life"); while (done.MoveNext()) yield return null;
        }

        IEnumerator CourtLifeSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); var c = V(r.center.x, 0.03f, r.center.y); var stone = Sf("ashlar", "#C9A08E"); var bronze = Pt("#5E4A34", 0.6f);
            // A bronze rider on a pink granite block, where the walk leaves Main Street.
            {
                var at = V(c.x + 38, 0.03f, c.z + 9.5f); k.Block(stone, at, V(2.6f, 0.4f, 4.2f)); k.Block(stone, at + V(0, 0.4f, 0), V(2, 1.7f, 3.5f)); Solids.Add(new Rect(at.x - 1.3f, at.z - 2.1f, 2.6f, 4.2f)); Vector3 H(float x, float y, float z) => at + V(x, 2.1f + y, z); k.Tube(bronze, H(0, 1.35f, -0.85f), H(0, 1.42f, 0.75f), 0.42f, 14, true, 0.4f); k.Dome(bronze, H(0, 1.2f, -0.85f), 0.42f, 0.55f, 12, 4); k.Tube(bronze, H(0, 1.5f, 0.75f), H(0, 2.3f, 1.35f), 0.3f, 12, true, 0.19f); k.Tube(bronze, H(0, 2.32f, 1.25f), H(0, 1.98f, 1.85f), 0.18f, 10, true, 0.1f); foreach (int e in new[] { -1, 1 }) { k.Tube(bronze, H(e * 0.08f, 2.4f, 1.24f), H(e * 0.12f, 2.6f, 1.24f), 0.05f, 5, true, 0.01f); k.Tube(bronze, H(e * 0.24f, 1.2f, -0.95f), H(e * 0.26f, 0.62f, -1.1f), 0.17f, 9, true, 0.1f); k.Tube(bronze, H(e * 0.26f, 0.62f, -1.1f), H(e * 0.26f, 0, -0.95f), 0.09f, 8, true, 0.08f); } k.Tube(bronze, H(-0.24f, 1.2f, 0.75f), H(-0.26f, 0.6f, 0.8f), 0.14f, 9, true, 0.09f); k.Tube(bronze, H(-0.26f, 0.6f, 0.8f), H(-0.26f, 0, 0.8f), 0.08f, 8); k.Tube(bronze, H(0.24f, 1.2f, 0.75f), H(0.26f, 0.95f, 1.35f), 0.14f, 9, true, 0.09f); k.Tube(bronze, H(0.26f, 0.95f, 1.35f), H(0.26f, 0.42f, 1.2f), 0.08f, 8); k.Tube(bronze, H(0, 1.5f, -1.2f), H(0, 0.6f, -1.55f), 0.12f, 8, true, 0.04f);
                k.Tube(bronze, H(0, 1.75f, -0.1f), H(0, 2.55f, 0), 0.24f, 12, true, 0.27f); k.Dome(bronze, H(0, 2.66f, 0.02f), 0.15f, 0.3f, 10, 4); k.Cyl(bronze, H(0, 2.86f, 0.02f), 0.36f, 0.035f, 16); k.Cyl(bronze, H(0, 2.89f, 0.02f), 0.18f, 0.2f, 12, true, 0.5f, 0.15f); foreach (int e in new[] { -1, 1 }) { k.Tube(bronze, H(e * 0.2f, 1.75f, -0.05f), H(e * 0.46f, 1.2f, 0.3f), 0.13f, 8, true, 0.1f); k.Tube(bronze, H(e * 0.46f, 1.2f, 0.3f), H(e * 0.47f, 0.68f, 0.12f), 0.1f, 8, true, 0.08f); k.Tube(bronze, H(e * 0.27f, 2.45f, 0), H(e * 0.36f, 2.0f, 0.2f), 0.08f, 7); k.Tube(bronze, H(e * 0.36f, 2.0f, 0.2f), H(e * 0.08f, 1.95f, 0.55f), 0.07f, 7); } Sign(at + V(1.02f, 1.3f, 0), 90, "THE TRAIL BOSS", "#5E4A34", 1.9f, 0.32f, root); SeatAt(at + V(3, 0, 0.7f), 270, Rest.Stand); SeatAt(at + V(3.3f, 0, -0.6f), 280, Rest.Stand);
            }
            yield return null;
            // Beds of roses along the four walks, folk on the steps, a wedding in front of the portico, a preacher's stand, a cart at the curb.
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { FlowerRound(k, fronts, V(c.x + e * (30 + i * 13), 0.03f, c.z - 10.5f), 1.8f, i * 2 + e + 1); if (Pace.Long) yield return null; } for (int i = 0; i < 6; i++) SeatAt(V(c.x + 25.5f + i % 2 * 1.4f, 0.03f, c.z - 3 + i * 1.2f), i % 2 == 0 ? 270 : 90, Rest.Stand); StreetCart(k, fronts, V(r.xMax - 4, 0.03f, c.z + 7), 270, 1); StreetCart(k, fronts, V(r.xMin + 5, 0.03f, c.z - 7), 90, 3); foreach (int f in new[] { -1, 1 }) for (int i = 0; i < 2; i++) Blanket(k, fronts, V(c.x + 32 + i * 12, 0.03f, c.z + f * 38 + i * 4), i * 80 + f * 30, i * 2 + f + 1);
            foreach (int f in new[] { -1, 1 }) { FairFlag(k, V(c.x + 27, 0, c.z + f * 9.5f), 12, f > 0 ? "#1F3E7A" : "#B3261E", "#F4F1E8"); Spot(V(c.x + 27, 0, c.z + f * 9.5f), 0.14f); }
            var done = Done(k, lit, fronts, "Courthouse life"); while (done.MoveNext()) yield return null;
        }

        IEnumerator EyeLifeSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); var c = V(r.center.x, 0.03f, r.center.y); for (int i = 0; i < 7; i++) SeatAt(V(c.x + 10 + i % 3 * 1.6f, 0.03f, c.z - 5 + i * 1.7f), 270 + i * 9 % 20 - 10, Rest.Stand); for (int i = 0; i < 6; i++) { Blanket(k, fronts, V(r.xMin + 14 + i * 16 % 76, 0.03f, c.z + (i % 2 == 0 ? -12 : 12) + i % 3), i * 47, i + 1); if (Pace.Long) yield return null; }
            foreach (int e in new[] { -1, 1 }) { StreetCart(k, fronts, V(c.x + 32, 0.05f, c.z + e * 20.5f), 270, e > 0 ? 2 : 1); for (int i = 0; i < 4; i++) { FlowerRound(k, fronts, V(r.xMin + 14 + i * 26, 0.03f, c.z + e * 38), 2, i + e + 1); if (Pace.Long) yield return null; } }
            // A low wire fence with a gate toward Main Street keeps the football off the road.
            for (int i = 0; i < 4; i++) SeatAt(V(c.x - 22 + i * 7, 0.03f, c.z + (i % 2 == 0 ? 7 : 13)), i % 2 == 0 ? 30 : 200, Rest.Stand);
            var done = Done(k, lit, fronts, "Eyeball life"); while (done.MoveNext()) yield return null;
        }

        /// Lunch hour under a tower: carts, beds of flowers, people from the offices. The tower reaches `hx` and `hz` from (cx, the middle).
        IEnumerator LunchLifeSteps(Rect r, float cx, float hx, float hz)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); float cz = r.center.y; int n = 0; bool pools = hz < 30; foreach (int e in new[] { -1, 1 })
            {
                float x = cx + e * (hx + 6); if (x > r.xMax - 3 || x < r.xMin + 3) x = e > 0 ? r.xMax - 4 : r.xMin + 4; for (float z = cz - (pools ? 17 : 44); z < cz + (pools ? 18 : 45); z += pools ? 8.5f : 11)
                {
                    n++; var at = V(x, 0.03f, z); if (n % 3 == 0) StreetCart(k, fronts, at, e > 0 ? 270 : 90, n / 3); else if (n % 3 == 1) FlowerRound(k, fronts, at, 1.5f, n); else for (int i = 0; i < 3; i++) SeatAt(at + V(Mathf.Cos(i * 2.1f) * 0.8f, 0, Mathf.Sin(i * 2.1f) * 0.8f), 270 - i * 120, Rest.Stand); if (Pace.Long) yield return null;
                }
            }
            var done = Done(k, lit, fronts, "Lunch life"); while (done.MoveNext()) yield return null;
        }
    }
}
