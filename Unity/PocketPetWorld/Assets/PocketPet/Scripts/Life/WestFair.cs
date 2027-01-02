using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The rides of the State Fair of Texas round the midway: chairs that fly out on chains, a tower that drops you, a ship that
    /// swings, a red and white big top, a food court. And the yards round the towers of the big downtowns.
    public partial class Town
    {
        void PlanTexasFair()
        {
            const float y = West.TownY; Put("Fair rides west", -130, 9280, -24, 9440, 420, y, t => t.FairWestSteps()); Put("Fair rides east", 24, 9280, 126, 9460, 420, y, t => t.FairEastSteps()); PlanFairGrounds(); PlanFairLife();
        }

        IEnumerator FairWestSteps()
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(-130, 9280, -24, 9440)); var pave = Sf("slabs", "#CFC4B0"); var steel = Pt("#E9ECEE", 0.6f); var red = Pt("#C8322E", 0.45f); var gold = Pt("#F2C23A", 0.5f); var cream = Pt("#F4EEDC", 0.3f); var blue = Pt("#1F3E7A", 0.45f);
            k.Ground(pave, Rect.MinMaxRect(-120, 9302, -9, 9310), 0.031f); k.Ground(pave, Rect.MinMaxRect(-120, 9398, -9, 9406), 0.031f); k.Ground(pave, Rect.MinMaxRect(-74, 9310, -66, 9398), 0.031f);
            // The chairs: a painted mast, a crown that turns and tilts, sixteen seats on chains.
            var c = V(-98, 0, 9330); k.Cyl(cream, c, 9, 0.35f, 40); k.Cyl(red, c + Vector3.up * 0.35f, 1.7f, 1.2f, 24); k.Cyl(cream, c + Vector3.up * 1.5f, 0.9f, 9.5f, 20); for (int i = 0; i < 8; i++) k.Tube(gold, c + Quaternion.Euler(0, i * 45, 0) * V(0, 1.6f, 0.93f), c + Quaternion.Euler(0, i * 45 + 90, 0) * V(0, 10.8f, 0.93f), 0.07f, 6); SolidRound(new Vector2(c.x, c.z), 1.8f, 1.8f); FairRail(k, c, 13.5f, 180); yield return null;
            var crown = new GameObject("Crown").transform; crown.SetParent(root, false); crown.localPosition = c + Vector3.up * 11; var w = new Kit { Chart = true }; string[] hue = { "#C8322E", "#F2C23A", "#2FA3A8", "#F4EEDC" }; const int N = 16;
            for (int i = 0; i < N; i++) { Vector3 On(float a, float r, float y) => Quaternion.Euler(0, a, 0) * V(0, y, r); float a0 = i * 22.5f, a1 = a0 + 22.5f; var m = Pt(hue[i % 4], 0.4f); w.Quad(m, On(a0, 7, 0.5f), On(a0, 0.4f, 2.6f), On(a1, 0.4f, 2.6f), On(a1, 7, 0.5f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); w.Quad(cream, On(a1, 7, 0.5f), On(a1, 0.4f, 0.3f), On(a0, 0.4f, 0.3f), On(a0, 7, 0.5f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); w.Quad(m, On(a0, 7, 0.5f), On(a1, 7, 0.5f), On(a1, 7, -0.4f), On(a0, 7, -0.4f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up); w.Dome(Shapes.Glow(Shapes.Hex("#FFE3A0")), On(a0 + 11, 7.02f, 0.02f), 0.13f, 0.13f, 7, 2); }
            w.Dome(gold, V(0, 2.5f, 0), 0.6f, 0.8f, 14, 4); w.Build(crown, "Crown"); var seats = new Transform[N]; for (int i = 0; i < N; i++) { var s = new GameObject("Seat").transform; s.SetParent(crown, false); s.localPosition = Quaternion.Euler(0, i * 22.5f, 0) * V(0, 0, 6.4f); s.localRotation = Quaternion.Euler(0, i * 22.5f, 0); seats[i] = s; if (i > 0) { Object.Instantiate(seats[0].GetChild(0).gameObject, s, false); continue; } var q = new Kit { Chart = true }; foreach (int e in new[] { -1, 1 }) { q.Tube(steel, V(0.1f, 0, e * 0.24f), V(0.1f, -6.6f, e * 0.24f), 0.014f, 4, false); q.Tube(steel, V(-0.28f, -6.4f, e * 0.24f), V(0.1f, -5, e * 0.24f), 0.012f, 4, false); } q.Box(red, V(-0.08f, -6.95f, 0), V(0.42f, 0.05f, 0.5f)); q.Box(red, V(0.12f, -6.66f, 0), V(0.05f, 0.55f, 0.5f)); q.Tube(steel, V(-0.3f, -6.5f, -0.25f), V(-0.3f, -6.5f, 0.25f), 0.018f, 5); q.Build(s, "Seat"); } yield return null;
            parcel.Ticks.Add(t => { if (crown == null) return; float u = t % 70, go = Mathf.SmoothStep(0, 1, Mathf.Clamp01(u / 14)) * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((u - 50) / 14))); crown.localRotation = Quaternion.Euler(0, FairSpin(u), 0); for (int i = 0; i < N; i++) if (seats[i] != null) seats[i].localRotation = Quaternion.Euler(-42 * go, i * 22.5f, 0); });
            // The ship: two leaning frames, a painted hull with rows of benches, a dragon at each end.
            var h = V(-100, 0, 9378); foreach (int e in new[] { -1, 1 }) { foreach (int f in new[] { -1, 1 }) { k.Tube(blue, h + V(e * 3.2f, 0, f * 5), h + V(e * 2.6f, 11, 0), 0.26f, 12); k.Cyl(cream, h + V(e * 3.2f, 0, f * 5), 0.55f, 0.4f, 14); SolidRound(new Vector2(h.x + e * 3.2f, h.z + f * 5), 0.4f, 0.4f); } } k.Tube(gold, h + V(-2.9f, 11, 0), h + V(2.9f, 11, 0), 0.32f, 14); FairRail(k, h, 13.5f, 90);
            var ship = new GameObject("Ship").transform; ship.SetParent(root, false); ship.localPosition = h + Vector3.up * 11; w = new Kit { Chart = true }; foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) w.Tube(steel, V(e * 1.5f, 0, 0), V(e * 1.35f, -8.4f, f * 4.4f), 0.1f, 8); const int H = 14; var rim = new Vector3[H + 1]; var keel = new Vector3[H + 1]; for (int i = 0; i <= H; i++) { float u = i / (float)H * 2 - 1; rim[i] = V(1.5f * Mathf.Sqrt(1 - u * u * 0.92f), -8.2f + u * u * 2.6f, u * 6.6f); keel[i] = V(0, -10 + u * u * u * u * 3.4f, u * 5.9f); }
            for (int i = 0; i < H; i++) foreach (int e in new[] { -1, 1 }) { Vector3 M(Vector3 p) => V(p.x * e, p.y, p.z); var m = i % 2 == 0 ? red : gold; Vector3 a = M(rim[i]), b = M(rim[i + 1]), d = M(keel[i + 1]), g = M(keel[i]); w.Quad(m, a, b, d, g, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); w.Quad(m, g, d, b, a, Vector2.up, Vector2.one, Vector2.right, Vector2.zero); w.Tube(gold, a, b, 0.09f, 6); }
            for (int i = 0; i < 6; i++) w.Box(blue, V(0, -8.6f + Mathf.Pow((i - 2.5f) / 2.5f, 2) * 0.9f, (i - 2.5f) * 1.7f), V(2, 0.12f, 0.5f)); foreach (int f in new[] { -1, 1 }) { w.Tube(gold, V(0, -5.8f, f * 6.4f), V(0, -4.1f, f * 7.2f), 0.34f, 12, true, 0.24f); w.Dome(gold, V(0, -4.3f, f * 7.35f), 0.42f, 0.5f, 12, 4); w.Tube(red, V(0, -4.1f, f * 7.5f), V(0, -4.2f, f * 8.2f), 0.2f, 10, true, 0.12f); foreach (int e in new[] { -1, 1 }) w.Dome(Pt("#16181B", 0.6f), V(e * 0.3f, -4.0f, f * 7.6f), 0.07f, 0.08f, 7, 2); }
            w.Build(ship, "Ship"); parcel.Ticks.Add(t => { if (ship == null) return; float u = t % 64, go = Mathf.Clamp01(u / 26) * Mathf.Clamp01((58 - u) / 14); ship.localRotation = Quaternion.Euler(Mathf.Sin(u * 1.12f) * 52 * go, 0, 0); }); yield return null;
            // Booths and trees along the walk, picnic tables in the shade.
            for (int i = 0; i < 6; i++) { FairStand(k, fronts, lit, V(-59, 0, 9317 + i * 14.6f), i % 2 == 0 ? 90 : 270, i); if (i % 2 == 1) yield return null; }
            for (int i = 0; i < 9; i++) StreetTree(V(-80 + i % 2 * 0.6f, 0, 9314 + i * 10.2f), i * 3); for (int i = 0; i < 6; i++) StreetTree(V(-34, 0, 9314 + i * 16), i * 5 + 1);
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 8; i++) { BayTable(d, V(-44 + i % 2 * 5, 0, 9312 + i / 2 * 24), i * 37, i % 2 == 0 ? "#C8322E" : "#1F3E7A", "#F4EEDC"); } for (int i = 0; i < 5; i++) { Bench(p, -76.4f, 9312 + i * 21, 90); Bin(d, V(-76.4f, 0, 9314.2f + i * 21)); } });
            var done = Done(k, lit, fronts, "Fair west"); while (done.MoveNext()) yield return null;
        }

        /// How far round the chairs have come, u seconds into their ride: a slow start, a long run, a slow stop.
        static float FairSpin(float u) { const float V = 62; return u < 14 ? V * u * u / 28 : u < 50 ? V * (7 + u - 14) : u < 64 ? V * (43 + (u - 50) - (u - 50) * (u - 50) / 28) : V * 50; }

        /// A low fence round a ride with a gap to get on at.
        void FairRail(Kit k, Vector3 c, float r, float gap)
        {
            var white = Pt("#F1ECE0", 0.4f); const int n = 28; Vector3 On(int i, float y) => c + Quaternion.Euler(0, gap + 13 + i * 334f / n, 0) * V(0, y, r); for (int i = 0; i <= n; i++) { k.Tube(white, On(i, 0), On(i, 1.05f), 0.035f, 6); if (i == n) break; foreach (float y in new[] { 0.45f, 1.03f }) k.Tube(white, On(i, y), On(i + 1, y), 0.026f, 6, false); for (int j = 0; j <= 3; j++) { var q = Vector3.Lerp(On(i, 0), On(i + 1, 0), j / 3f); SolidRound(new Vector2(q.x, q.z), 0.15f, 0.15f); } }
        }

        static readonly (string name, string a, string b)[] FairFood = { ("CORN DOGS", "#C8322E", "#F2C23A"), ("LEMONADE", "#F2C23A", "#F4EEDC"), ("FUNNEL CAKE", "#8E4F9A", "#F4EEDC"), ("TURKEY LEGS", "#A8542A", "#F4EEDC"), ("KETTLE CORN", "#2F6B9A", "#F2C23A"), ("SNOW CONES", "#2FA3A8", "#F4EEDC") };

        /// A food stand on wheels: striped sides, a lit counter, a big round sign, what it sells piled up. It faces yaw.
        void FairStand(Kit k, CityFronts fronts, Kit lit, Vector3 at, float yaw, int n)
        {
            var (name, a, b) = FairFood[n % 6]; var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z); void Box(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, P(x, y, z), V(sx, sy, sz), yaw, 0.5f, true, true); var ma = Pt(a, 0.4f); var mb = Pt(b, 0.4f); var steel = Pt("#C9CDD0", 0.8f); var warm = Shapes.Glow(Shapes.Hex("#FFE6B0"));
            for (int i = 0; i < 12; i++) Box(i % 2 == 0 ? ma : mb, -2.75f + i * 0.5f, 0.75f, 1.2f, 0.5f, 1.1f, 0.08f); Box(mb, 0, 1.5f, -1.2f, 6, 2.6f, 0.1f); foreach (int e in new[] { -1, 1 }) Box(ma, e * 2.95f, 1.5f, 0, 0.1f, 2.6f, 2.4f); Box(steel, 0, 0.24f, 0, 6, 0.1f, 2.4f); Box(ma, 0, 2.86f, 0.1f, 6.3f, 0.16f, 2.9f); Box(steel, 0, 1.33f, 1.32f, 6, 0.06f, 0.5f); Box(warm, 0, 2.72f, 0.6f, 5.4f, 0.05f, 0.16f); foreach (int e in new[] { -1, 1 }) k.Tube(Pt("#17181A", 0.2f), P(e * 1.8f, 0.3f, 1.05f), P(e * 1.8f, 0.3f, -1.05f), 0.3f, 14);
            for (int i = 0; i < 13; i++) { var m = i % 2 == 0 ? ma : mb; float x0 = -3.25f + i * 0.5f; Vector3 u = P(x0, 2.8f, 1.5f), v = P(x0 + 0.5f, 2.8f, 1.5f), w = P(x0 + 0.5f, 2.4f, 2.4f), z = P(x0, 2.4f, 2.4f); k.Quad(m, u, z, w, v, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, v, w, z, u, Vector2.right, Vector2.one, Vector2.up, Vector2.zero); }
            Box(mb, 0, 3.7f, 0.9f, 5, 1.4f, 0.16f); for (int i = 0; i < 16; i++) { float x = -2.4f + i % 8 * 0.686f; k.Dome(warm, P(x, i < 8 ? 3.1f : 4.32f, 1.0f), 0.06f, 0.06f, 6, 2); } Sign(P(0, 3.7f, 1.0f), yaw, name, a, 4.6f, 0.95f, root);
            fronts.Details.Add(d => BoothBack(d, at, yaw, -1.25f, 5.9f, 2.7f, 2.95f, 2.3f, 0, a, b, n)); bool flat = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.5f; Solids.Add(flat ? new Rect(at.x - 1.5f, at.z - 3, 3, 6) : new Rect(at.x - 3, at.z - 1.5f, 6, 3));
            fronts.Details.Add(d => { var food = Pt(new[] { "#C98F3A", "#F4DE6A", "#D9A860", "#8A4A26", "#F4E6B0", "#7FD0E8" }[n % 6], 0.35f); for (int i = 0; i < 10; i++) { var c = P(-2.4f + i * 0.5f, 1.36f, 1.3f); if (n % 2 == 1) { d.Cyl(Pt(b, 0.5f), c, 0.05f, 0.16f, 9, true, 0.5f, 0.065f); d.Dome(food, c + Vector3.up * 0.16f, 0.065f, 0.05f, 8, 2); } else { d.Tube(Pt("#E3CFA0", 0.2f), c, c + Vector3.up * 0.12f, 0.012f, 5); d.Tube(food, c + Vector3.up * 0.1f, c + Vector3.up * 0.32f, 0.04f, 8); } } d.Box(steel, P(-1.4f, 1.6f, -0.9f), V(1.2f, 0.7f, 0.5f), yaw); d.Box(Pt("#2A2420", 0.2f), P(1.4f, 2.1f, -1.12f), V(2, 0.8f, 0.04f), yaw); for (int i = 0; i < 8; i++) d.Box(Pt("#F1EADA", 0.2f), P(0.9f + i % 2, 2.36f - i / 2 * 0.17f, -1.09f), V(0.8f, 0.04f, 0.01f), yaw); });
        }

        IEnumerator FairEastSteps()
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(24, 9280, 126, 9460)); var pave = Sf("slabs", "#CFC4B0"); var steel = Pt("#E9ECEE", 0.6f); var red = Pt("#C8322E", 0.45f); var cream = Pt("#F4EEDC", 0.3f); var gold = Pt("#F2C23A", 0.5f);
            k.Ground(pave, Rect.MinMaxRect(9, 9302, 120, 9310), 0.031f); k.Ground(pave, Rect.MinMaxRect(9, 9398, 120, 9406), 0.031f); k.Ground(pave, Rect.MinMaxRect(56, 9310, 64, 9398), 0.031f);
            // The drop: a lattice tower thirty-eight metres high and a ring of seats that goes up slowly and comes down fast.
            var c = V(92, 0, 9326); const float Hi = 38; k.Cyl(cream, c, 6.5f, 0.35f, 36); for (int i = 0; i < 4; i++) { Vector3 A(int j, float y) => c + Quaternion.Euler(0, 45 + j * 90, 0) * V(0, y, 1.15f); k.Tube(red, A(i, 0), A(i, Hi), 0.13f, 8, false); for (float y = 1; y < Hi - 1; y += 2.4f) k.Tube(steel, A(i, y), A(i + 1, y + 2.4f), 0.05f, 5, false); } k.Cyl(gold, c + Vector3.up * Hi, 2, 1, 20); k.Dome(red, c + Vector3.up * (Hi + 1), 2, 1.4f, 20, 5); k.Tube(steel, c + Vector3.up * (Hi + 2), c + Vector3.up * (Hi + 6), 0.06f, 6); SolidRound(new Vector2(c.x, c.z), 2.6f, 2.6f); FairRail(k, c, 9.5f, 270); yield return null;
            var car = new GameObject("Drop").transform; car.SetParent(root, false); car.localPosition = c + Vector3.up * 1.2f; var w = new Kit { Chart = true }; w.Ring(gold, V(0, 0.9f, 0), 1.75f, 0.35f, 24); w.Ring(gold, V(0, -0.1f, 0), 1.75f, 0.35f, 24); for (int i = 0; i < 16; i++) { var q = Quaternion.Euler(0, i * 22.5f, 0); w.Box(i % 2 == 0 ? red : Pt("#1F3E7A", 0.45f), q * V(0, 0.45f, 1.95f), V(0.58f, 1.3f, 0.12f), i * 22.5f, 0.5f, true, true); w.Box(Pt("#1B1D20", 0.4f), q * V(0, 0.0f, 2.2f), V(0.52f, 0.1f, 0.45f), i * 22.5f, 0.5f, true, true); } w.Build(car, "Seats");
            parcel.Ticks.Add(t => { if (car == null) return; float u = t % 40, y = u < 8 ? 0 : u < 26 ? Mathf.SmoothStep(0, 1, (u - 8) / 18) : u < 30 ? 1 : u < 32 ? 1 - Mathf.Pow((u - 30) / 2, 2) * 0.82f : u < 36 ? Mathf.Lerp(0.18f, 0, Mathf.SmoothStep(0, 1, (u - 32) / 4)) : 0; car.localPosition = c + Vector3.up * (1.2f + y * (Hi - 5)); });
            // The big top: striped canvas on four masts, flags, an open front with a ring of sawdust and benches inside.
            var b = V(94, 0, 9376); const float R0 = 17, Low = 4.4f, High = 12; const int N = 24; var ma = Sf("weave", "#C8322E"); var mb = Sf("weave", "#F4EEDC"); k.Disc(Sf("dirt", "#B08A5C"), b + Vector3.up * 0.05f, R0 - 0.3f, 36); k.Ring(gold, b, 5, 0.45f, 28); for (int i = 0; i < N; i++)
            {
                float a0 = i * 15, a1 = a0 + 15; Vector3 On(float a, float r, float y) => b + Quaternion.Euler(0, a, 0) * V(0, y, r); var m = i % 2 == 0 ? ma : mb; void Both(Vector3 p, Vector3 q, Vector3 s, Vector3 t) { k.Quad(m, p, q, s, t, Vector2.zero, Vector2.up * 3, Vector2.one * 3, Vector2.right * 3); k.Quad(m, t, s, q, p, Vector2.right * 3, Vector2.one * 3, Vector2.up * 3, Vector2.zero); }
                Both(On(a0, R0, Low), On(a0, 6, 8), On(a1, 6, 8), On(a1, R0, Low)); Both(On(a0, 6, 8), On(a0, 0.3f, High), On(a1, 0.3f, High), On(a1, 6, 8)); Both(On(a0, R0 + 0.25f, Low - 0.6f), On(a0, R0, Low), On(a1, R0, Low), On(a1, R0 + 0.25f, Low - 0.6f)); bool open = i >= 16 && i <= 19; if (!open) { Both(On(a0, R0, 0), On(a0, R0, Low), On(a1, R0, Low), On(a1, R0, 0)); for (int j = 0; j < 8; j++) { var q = On(Mathf.Lerp(a0, a1, (j + 0.5f) / 8), R0, 0); SolidRound(new Vector2(q.x, q.z), 0.3f, 0.3f); } }
                k.Tube(steel, On(a0, R0, 0), On(a0, R0, Low), 0.06f, 6, false); k.Tube(cream, On(a0, R0, Low), On(a0, R0 + 3.4f, 0), 0.02f, 4, false); if (!open && i % 2 == 0) for (int s = 0; s < 3; s++) { var q = On(a0 + 7.5f, 10 + s * 1.9f, 0.3f + s * 0.38f); k.Box(Sf("timber", "#A98A64"), q, V(3.4f, 0.09f, 0.5f), a0 + 7.5f, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(steel, q + Quaternion.Euler(0, a0 + 7.5f, 0) * V(e * 1.4f, -(0.3f + s * 0.38f) / 2, 0), V(0.06f, 0.3f + s * 0.38f, 0.06f), a0 + 7.5f); if (s == 1) SolidRound(new Vector2(q.x, q.z), 1.3f, 1.3f); }
                if (i % 6 == 0) yield return null;
            }
            foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { var q = b + V(e * 4, 0, f * 4); k.Tube(cream, q, q + Vector3.up * 9, 0.14f, 9); SolidRound(new Vector2(q.x, q.z), 0.2f, 0.2f); } k.Tube(steel, b + Vector3.up * High, b + Vector3.up * (High + 3), 0.06f, 6); k.Tri(red, b + V(0, High + 3, 0), b + V(1.8f, High + 2.5f, 0), b + V(0, High + 2, 0), Vector2.zero, Vector2.right, Vector2.up); k.Tri(red, b + V(0, High + 2, 0), b + V(1.8f, High + 2.5f, 0), b + V(0, High + 3, 0), Vector2.up, Vector2.right, Vector2.zero); Sign(b + V(-R0 - 0.4f, Low + 1.2f, 0), 270, "BIG TEX CIRCUS", "#1F3E7A", 9, 1.3f, root); foreach (int e in new[] { -1, 1 }) k.Tube(steel, b + V(-R0 - 0.3f, 0, e * 4.6f), b + V(-R0 - 0.3f, Low + 1.9f, e * 4.6f), 0.1f, 8); yield return null;
            for (int i = 0; i < 6; i++) { FairStand(k, fronts, lit, V(48.5f, 0, 9317 + i * 14.6f), i % 2 == 0 ? 270 : 90, i + 3); if (i % 2 == 1) yield return null; }
            for (int i = 0; i < 6; i++) StreetTree(V(34, 0, 9314 + i * 16), i * 5 + 2); for (int i = 0; i < 5; i++) StreetTree(V(68.5f, 0, 9314 + i * 10), i * 3 + 2);
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 8; i++) BayTable(d, V(39 + i % 2 * 4.4f, 0, 9318 + i / 2 * 24), i * 53, i % 2 == 0 ? "#F2C23A" : "#C8322E", "#F4EEDC"); for (int i = 0; i < 4; i++) { Bench(p, 66.4f, 9312 + i * 13, 270); Bin(d, V(66.4f, 0, 9314.2f + i * 13)); } });
            var done = Done(k, lit, fronts, "Fair east"); while (done.MoveNext()) yield return null;
        }

        /// The edges of a block of towers: raised beds of hedge and flowers, café tables under umbrellas, a cart, a place to lock bikes.
        void TowerYards(Kit k, CityFronts fronts, West.Cell c, West.Plot plot)
        {
            var r = c.R; bool Free(float x, float z, float pad) { foreach (var s in plot.Shells) if (x > s.Foot.xMin - pad && x < s.Foot.xMax + pad && z > s.Foot.yMin - pad && z < s.Foot.yMax + pad) return false; foreach (var q in plot.Cars) if (x > q.xMin - 3 && x < q.xMax + 3 && z > q.yMin - 3 && z < q.yMax + 3) return false; return !West.AtGas(x, z, pad) && !LaOnSlant(new Vector2(x, z), 4) && !West.Roofed(x, z, 3); }
            var stone = Sf("ashlar", "#CFC6B6"); var soil = Sf("dirt", "#5A4634"); int n = c.N; for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2; float at = side == 0 ? r.yMin + 1.5f : side == 1 ? r.yMax - 1.5f : side == 2 ? r.xMin + 1.5f : r.xMax - 1.5f, a = alongX ? r.xMin : r.yMin, b = alongX ? r.xMax : r.yMax; float yaw = side == 0 ? 0 : side == 1 ? 180 : side == 2 ? 90 : 270;
                for (float s = a + 9; s < b - 8; s += 10.5f)
                {
                    n++; float x = alongX ? s : at, z = alongX ? at : s; if (!Free(x, z, 3.4f)) continue; var q = V(x, 0, z); int seed = n; if (n % 3 != 1)
                    {
                        // The bed: a stone edge you can sit on, a clipped hedge, flowers in front.
                        k.Box(stone, q + Vector3.up * 0.25f, V(4.6f, 0.5f, 1.3f), yaw, 0.5f, true, true); k.Box(soil, q + Vector3.up * 0.505f, V(4.3f, 0.02f, 1.0f), yaw, 0.5f, true, true); Solids.Add(alongX ? new Rect(x - 2.3f, z - 0.65f, 4.6f, 1.3f) : new Rect(x - 0.65f, z - 2.3f, 1.3f, 4.6f));
                        k.Box(LeafMat("4F7F3F"), q + Quaternion.Euler(0, yaw, 0) * V(0, 0.8f, 0.2f), V(4.1f, 0.6f, 0.5f), yaw, 0.5f, true, true); fronts.Details.Add(d => { var p = PenAt(d, q, yaw); for (int i = 0; i < 9; i++) Shrub(p, -1.9f + i * 0.475f, -0.25f, 0.2f, "6F9444", new[] { "#E07FA0", "#F0B03C", "#F4EFE2", "#C8452F" }[(seed + i / 3) % 4], seed + i, 0.5f); });
                    }
                    else fronts.Details.Add(d => { var o = Quaternion.Euler(0, yaw, 0); if (seed % 2 == 0) foreach (int e in new[] { -1, 1 }) BayTable(d, q + o * V(e * 1.7f, 0, 0.3f), seed * 31 + e * 20, seed % 4 == 0 ? "#2F6B4A" : "#C8452F", "#F4EEDC"); else for (int i = 0; i < 4; i++) { var u = q + o * V(-1.5f + i, 0, 0); d.Tube(Pt("#6E767B", 0.6f), u, u + Vector3.up * 0.85f, 0.03f, 6); if (i < 3) Bike(d, u + o * V(0.3f, 0, 0), yaw + 90, SlimPaint[(seed + i) % 8]); } });
                }
            }
        }
    }
}
