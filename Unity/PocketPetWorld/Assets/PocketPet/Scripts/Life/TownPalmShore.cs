using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Main Beach and the boardwalk rail, the shacks on the sand, and the rocky Coast Highway east of the river.
    public partial class Town
    {
        static readonly string[] BeachCloth = { "#E8694F", "#F2C14E", "#2FA3A8", "#4F7CC7", "#E86A9A", "#F2A23A" };

        // ---------- Main Beach ----------

        /// Places on the sand something already stands: x, z, how much room it needs.
        static readonly Vector3[] BeachTaken = { new Vector3(-10, -661, 9), new Vector3(255, -664, 9), new Vector3(143, -659, 9), new Vector3(110, -676, 9), new Vector3(160, -676, 9), new Vector3(PierX, -676, 13) };
        static bool BeachFree(float x, float z, float r)
        {
            foreach (var t in BeachTaken) if (Mathf.Abs(x - t.x) < t.z + r && (t.x == PierX || Mathf.Abs(z - t.y) < 6 + r)) return false;
            foreach (float l in LifeguardX) if (Mathf.Abs(x - l) < 4 + r && Mathf.Abs(z + 668) < 6 + r) return false;
            foreach (float f in FirePitX) if (Mathf.Abs(x - f) < 5 + r && Mathf.Abs(z - FirePitZ) < 5 + r) return false;
            return true;
        }

        void BeachLife()
        {
            const float Part = 57.3f; int parts = Mathf.CeilToInt((HarborWest - CliffEast) / Part);
            for (int n = 0; n < parts; n++)
            {
                float x0 = CliffEast + n * Part, x1 = Mathf.Min(HarborWest - 2, x0 + Part); var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(x0, SandEdge, x1, -646));
                BoardwalkRail(k, lit, fronts, x0, x1, n); BeachCamps(k, fronts, x0, x1, n);
                foreach (float l in LifeguardX) if (l >= x0 && l < x1) LifeguardTower(k, fronts, V(l, 0, -668), n);
                foreach (float v in new[] { 110f, 160f }) if (v >= x0 && v < x1) VolleyCourt(k, fronts, V(v, 0, -676), v < 130);
                foreach (float f in FirePitX) if (f >= x0 && f < x1) FirePit(k, fronts, V(f, 0, FirePitZ), n);
                if (SurfShack.x >= x0 && SurfShack.x < x1) SurfHut(k, lit, fronts); if (TikiAt.x >= x0 && TikiAt.x < x1) TikiBar(k, lit, fronts); if (RideRollAt.x >= x0 && RideRollAt.x < x1) RideRoll(k, lit, fronts);
                var go = CloseFronts(fronts, k, "Main Beach " + n); LitAfterDark(lit, go.transform, "Beach lights " + n);
            }
            for (float x = CliffEast + 8; x < HarborWest; x += 22) Palm(V(x, 0, -657.5f), 7 + (x * 13 % 5));
        }

        /// The rail on the sea side with its lamps, benches, showers and the steps down to the sand.
        void BoardwalkRail(Kit k, Kit lit, CityFronts fronts, float x0, float x1, int n)
        {
            var post = Sf("timber", "#8E7250"); var rail = Sf("timber", "#A98A60"); var steel = Pt("#B9C0C4", 0.7f); const float Z = -654.3f, Every = 2.45f; k.Box(Sf("timber", "#7A6046"), V((x0 + x1) / 2, -0.03f, -654.5f), V(x1 - x0, 0.16f, 0.22f));
            for (float x = x0; x < x1 - 0.5f; x += Every)
            {
                float b = Mathf.Min(x + Every, x1); int i = Mathf.RoundToInt(x / Every); bool pier = x > PierX - 10 && b < PierX + 12; bool gap = Mathf.Abs(i % 9) == 4; if (pier) continue;
                k.Box(post, V(x, 0.55f, Z), V(0.14f, 1.1f, 0.14f)); k.Box(rail, V(x, 1.12f, Z), V(0.2f, 0.05f, 0.2f)); if (gap) { float c = (x + b) / 2; fronts.Details.Add(d => { for (int s = 0; s < 2; s++) d.Box(rail, V(c, 0.03f - s * 0.01f, Z - 0.35f - s * 0.34f), V(Every - 0.3f, 0.05f, 0.3f)); }); continue; }
                k.Box(rail, V((x + b) / 2, 1.04f, Z), V(b - x, 0.06f, 0.2f), 0, 0.5f, true, true); k.Box(rail, V((x + b) / 2, 0.9f, Z), V(b - x, 0.09f, 0.05f), 0, 0.5f, true, true); foreach (float y in new[] { 0.25f, 0.46f, 0.67f }) k.Tube(steel, V(x, y, Z), V(b, y, Z), 0.014f, 4, false);
            }
            for (float x = Mathf.Ceil((x0 + 6) / 16) * 16; x < x1; x += 16) if (Mathf.Abs(x - PierX) > 10) { GlobeLamp(k, V(x, 0.03f, -653.6f), 3.9f); }
            fronts.Details.Add(d =>
            {
                var p = PenAt(d, V(0, 0.03f, 0)); var rng = new System.Random(n * 7 + 3);
                for (float x = x0 + 5; x < x1 - 3; x += 12.5f) if (Mathf.Abs(x - PierX) > 14) { Bench(p, x, -653.3f, 0); var bin = V(x + 2.1f, 0.03f, -653.5f); d.Cyl(Sf("boards", "#2F7F86"), bin, 0.28f, 0.85f, 14); d.Cyl(Pt("#2B3034", 0.5f), bin + Vector3.up * 0.85f, 0.3f, 0.06f, 14, true, 0.5f, 0.2f); }
                // An outdoor shower on its slab, a stand of flags, gulls on the rail.
                { var s = V(x0 + 20, 0, -655.6f); if (Mathf.Abs(s.x - PierX) > 14) { d.Box(Sf("slabs", "#CFC6B4"), s + V(0, 0.02f, 0), V(1.7f, 0.06f, 1.4f)); d.Tube(Pt("#2FA3A8", 0.5f), s, s + Vector3.up * 2.3f, 0.06f, 9); foreach (int e in new[] { -1, 1 }) { d.Tube(steel, s + Vector3.up * 2.15f, s + V(e * 0.4f, 2.2f, 0), 0.02f, 6); d.Cyl(steel, s + V(e * 0.4f, 2.1f, 0), 0.09f, 0.08f, 10, true, 0.5f, 0.03f); d.Tube(steel, s + V(e * 0.06f, 1.1f, 0), s + V(e * 0.16f, 1.1f, 0), 0.03f, 6); } } }
                for (int i = 0; i < 4; i++) { float x = x0 + 4 + (float)rng.NextDouble() * (x1 - x0 - 8); if (Mathf.Abs(x - PierX) < 14) continue; bool up = i < 2; Gull(d, up ? V(x, 1.07f, Z) : V(x, 0.01f, -690 + i * 5), rng.Next(360)); }
            });
        }

        /// Umbrellas with everything people carry to a beach.
        void BeachCamps(Kit k, CityFronts fronts, float x0, float x1, int n)
        {
            var rng = new System.Random(77 + n * 13); var spots = new List<(float x, float z, int kind, int seed)>();
            for (float x = x0 + 3 + (float)rng.NextDouble() * 4; x < x1 - 2; x += 5.5f + (float)rng.NextDouble() * 4.5f) for (int row = 0; row < 2; row++) { float z = (row == 0 ? -664 : -677) - (float)rng.NextDouble() * (row == 0 ? 7 : 2.4f);     // past it the sand stays clear: planes land there
                float xx = x + row * 2.6f; int kind = rng.Next(7), seed = rng.Next(1000); if (rng.NextDouble() < 0.18 || !BeachFree(xx, z, 2)) continue; spots.Add((xx, z, kind, seed)); }
            var s = PenAt(k, V(0, 0, 0)); foreach (var c in spots) if (c.kind < 5) Parasol(s, c.x, c.z, 2.1f + c.seed % 3 * 0.12f, 1.25f, BeachCloth[c.seed % 6], c.seed % 4 == 0 ? BeachCloth[(c.seed + 2) % 6] : "#FBF8F0"); else if (c.kind == 5) BeachTent(s, c.x, c.z, c.seed % 50 - 25, BeachCloth[c.seed % 6]);
            for (int part = 0; part < spots.Count; part += 4) { int from = part; fronts.Details.Add(d =>
            {
                var p = PenAt(d, V(0, 0, 0)); for (int i = from; i < Mathf.Min(from + 4, spots.Count); i++)
                {
                    var c = spots[i];
                    var q = PenOn(p, c.x, 0, c.z, c.seed % 40 - 20 + 180);
                    if (c.kind % 2 == 0) { BeachTowel(q, -0.9f, -0.3f, c.seed); BeachTowel(q, 0.75f, -0.4f, c.seed + 3); } else { BeachChair(q, -0.8f, 0, 8, BeachCloth[(c.seed + 1) % 6]); BeachChair(q, 0.6f, 0.1f, -10, BeachCloth[(c.seed + 4) % 6]); BeachTowel(q, 0, 1.9f, c.seed + 2); }
                    // A cool box, a ball, a bucket with its castle, flip-flops.
                    var box = Pt(c.seed % 2 == 0 ? "#D9432E" : "#2F6FC0", 0.5f); Bit(q, box, 1.55f, 2.1f, 0, 0.34f, 0.2f, 0.58f); Bit(q, Pt("#F6F4EC", 0.4f), 1.52f, 2.13f, 0.34f, 0.42f, 0.17f, 0.61f); q.Tube(Pt("#F6F4EC"), V(1.56f, 0.3f, 0.15f), V(2.09f, 0.3f, 0.15f), 0.02f, 5);
                    if (c.seed % 3 == 0) BeachBall(d, q.P(-2.1f, 0.24f, 0.9f), 0.24f, c.seed); if (c.seed % 4 == 1) SandCastle(q, -2.2f, -1.2f); if (c.seed % 5 < 2) Surfboard(q, V(2.5f, 0.02f, -0.4f), Quaternion.Euler(4, 20, c.seed % 2 * 6), 2.1f, c.seed); foreach (int e in new[] { 0, 1 }) q.K.Box(Pt(BeachCloth[(c.seed + 5) % 6]), q.P(-0.2f + e * 0.16f, 0.02f, -1.5f + e * 0.1f), V(0.1f, 0.03f, 0.27f), q.Turn * Quaternion.Euler(0, e * 24, 0), Vector2.one);
                }
            }); }
            fronts.Details.Add(d =>
            {
                // Lines of weed and shells the tide left, footprints of the wind.
                for (int i = 0; i < 26; i++) { float x = x0 + (i + 0.5f) * (x1 - x0) / 26, z = SandEdge + 3.4f + Mathf.Sin(x * 0.31f) * 0.9f; if (Mathf.Abs(x - PierX) < 8) continue; if (i % 3 == 0) d.Dome(Sf("weave", "#4F5A34"), V(x, 0, z), 0.32f, 0.07f, 7, 2); else d.Dome(Pt(i % 3 == 1 ? "#F2E3D2" : "#D9A58C", 0.4f), V(x, 0, z + 0.4f * (i % 4)), 0.06f, 0.05f, 6, 2); }
            });
        }

        static void BeachTowel(Pen p, float x, float z, int seed)
        {
            if (p == null) return; var a = Sf("weave", BeachCloth[seed % 6]); var b = Sf("weave", seed % 2 == 0 ? "#FBF8F0" : BeachCloth[(seed + 3) % 6]); var q = PenOn(p, x, 0, z, seed % 14 - 7); SeatAt(q.P(0, 0.03f, -0.85f), q.Turn.eulerAngles.y + 180, Rest.Towel);
            for (int i = 0; i < 9; i++) Bit(q, i % 2 == 0 ? a : b, -0.45f, 0.45f, 0.006f, 0.026f, -0.95f + i * 0.211f, -0.95f + (i + 1) * 0.211f, false); if (seed % 3 == 0) { Bit(q, b, -0.32f, 0.1f, 0.026f, 0.16f, 0.62f, 0.88f); q.K.Box(Pt("#2F6FC0", 0.4f), q.P(0.24f, 0.04f, 0.3f), V(0.15f, 0.03f, 0.22f), q.Turn * Quaternion.Euler(0, 20, 0), Vector2.one); }
        }

        static void BeachChair(Pen p, float x, float z, float yaw, string cloth)
        {
            if (p == null) return; var q = PenOn(p, x, 0, z, yaw); var wood = Sf("timber", "#C9A874"); var m = Sf("weave", cloth); SeatAt(q.P(0, 0.44f, -0.05f), q.Turn.eulerAngles.y + 180, Rest.Chair);
            foreach (int e in new[] { -1, 1 }) { q.Tube(wood, V(e * 0.3f, 0.02f, -0.42f), V(e * 0.3f, 1.0f, 0.42f), 0.022f, 6); q.Tube(wood, V(e * 0.27f, 0.02f, 0.38f), V(e * 0.27f, 0.42f, -0.4f), 0.022f, 6); q.Tube(wood, V(e * 0.3f, 0.6f, 0.08f), V(e * 0.3f, 0.6f, -0.36f), 0.02f, 6); } foreach (var (y, zz) in new[] { (1.0f, 0.42f), (0.42f, -0.4f) }) q.Tube(wood, V(-0.3f, y, zz), V(0.3f, y, zz), 0.02f, 6);
            Vector3 S(float t) => V(0, Mathf.Lerp(1.0f, 0.42f, t) - Mathf.Sin(t * Mathf.PI) * 0.26f, Mathf.Lerp(0.42f, -0.4f, t)); var o = Vector2.zero; for (int i = 0; i < 6; i++) { var a = S(i / 6f); var b = S((i + 1) / 6f); Vector3 P(Vector3 v, float w) => q.P(w, v.y, v.z); q.K.Quad(m, P(a, -0.26f), P(a, 0.26f), P(b, 0.26f), P(b, -0.26f), o, Vector2.right, Vector2.one, Vector2.up); q.K.Quad(m, P(b, -0.26f), P(b, 0.26f), P(a, 0.26f), P(a, -0.26f), o, Vector2.right, Vector2.one, Vector2.up); }
        }

        static void BeachTent(Pen p, float x, float z, float yaw, string cloth)
        {
            var q = PenOn(p, x, 0, z, yaw); var m = Sf("weave", cloth); var inside = Sf("weave", "#F2EEE2"); var o = Vector2.zero; const int N = 8; Vector3 A(int i, float zz, float s) { float a = Mathf.PI * i / N; return q.P(Mathf.Cos(a) * 1.15f * s, Mathf.Sin(a) * 1.25f * s, zz); }
            for (int i = 0; i < N; i++) { q.K.Quad(m, A(i, -0.6f, 1), A(i, 0.7f, 0.92f), A(i + 1, 0.7f, 0.92f), A(i + 1, -0.6f, 1), o, Vector2.up, Vector2.one, Vector2.right); q.K.Quad(inside, A(i + 1, -0.6f, 0.99f), A(i + 1, 0.7f, 0.91f), A(i, 0.7f, 0.91f), A(i, -0.6f, 0.99f), o, Vector2.up, Vector2.one, Vector2.right); q.K.Tri(m, A(i, 0.7f, 0.92f), q.P(0, 0.35f, 1.25f), A(i + 1, 0.7f, 0.92f), o, o, o); q.K.Tri(inside, A(i + 1, 0.7f, 0.9f), q.P(0, 0.35f, 1.23f), A(i, 0.7f, 0.9f), o, o, o); } Bit(q, Sf("weave", "#3F6F8F"), -1.1f, 1.1f, 0.005f, 0.03f, -1.2f, 0.7f, false);
        }

        static void BeachBall(Kit k, Vector3 c, float r, int seed)
        {
            string[] g = { "#FBF8F0", "#E8453C", "#FBF8F0", "#F2C14E", "#FBF8F0", "#2F7FC0" }; for (int i = 0; i < 6; i++) for (int j = 0; j < 3; j++) for (int l = 0; l < 6; l++) { Vector3 S(float u, float v) { float a = (i + u / 3f) * Mathf.PI / 3, b = v / 6f * Mathf.PI; return c + Quaternion.Euler(24, seed, 12) * V(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)) * r; } var o = Vector2.zero; k.Quad(Pt(g[i], 0.55f), S(j, l + 1), S(j, l), S(j + 1, l), S(j + 1, l + 1), o, o, o, o); }
        }

        static void SandCastle(Pen p, float x, float z)
        {
            if (p == null) return; var s = Sf("sand", "#CDB07A"); var q = PenOn(p, x, 0, z, 12); Bit(q, s, -0.45f, 0.45f, 0, 0.16f, -0.45f, 0.45f, false); foreach (int e in new[] { -1, 1 }) foreach (int g in new[] { -1, 1 }) { q.K.Cyl(s, q.P(e * 0.42f, 0, g * 0.42f), 0.15f, 0.34f, 9, true, 0.5f, 0.12f); q.K.Cyl(s, q.P(e * 0.42f, 0.34f, g * 0.42f), 0.14f, 0.14f, 9, false, 0.5f, 0.01f); } q.K.Cyl(s, q.P(0, 0.16f, 0), 0.2f, 0.36f, 9, true, 0.5f, 0.15f); q.Tube(Pt("#8A6A48"), V(0, 0.5f, 0), V(0, 0.8f, 0), 0.008f, 4); Bit(q, Pt("#E8453C"), 0, 0.16f, 0.68f, 0.79f, -0.004f, 0.004f); q.K.Cyl(Pt("#F2C14E", 0.5f), q.P(0.85f, 0, -0.3f), 0.09f, 0.2f, 10, false, 0.5f, 0.12f);
        }

        void LifeguardTower(Kit k, CityFronts fronts, Vector3 at, int seed)
        {
            string[] paint = { "#4FB3BF", "#F2A65A", "#E8806E" }, trim = { "#E8E05A", "#2F7F86", "#FBF8F0" }; int c = at.x < 100 ? 0 : at.x < 300 ? 1 : 2; var s = PenAt(k, at); var wall = Sf("boards", paint[c]); var t = Pt(trim[c], 0.35f); var white = Pt("#FBF8F0", 0.35f); var wood = Sf("timber", "#B08B5E"); const float F = 2.3f;
            foreach (int e in new[] { -1, 1 }) { foreach (int g in new[] { -1, 1 }) s.Tube(wood, V(e * 1.45f, -0.1f, g * 1.45f), V(e * 1.25f, F, g * 1.25f), 0.11f, 8); foreach (int g in new[] { -1, 1 }) { s.Tube(wood, V(e * 1.42f, 0.3f, -1.42f * g), V(e * 1.28f, F - 0.2f, 1.28f * g), 0.05f, 6); s.Tube(wood, V(-1.42f * g, 0.3f, e * 1.42f), V(1.28f * g, F - 0.2f, e * 1.28f), 0.05f, 6); } }
            Bit(s, Sf("planks", "#C9A874"), -2.1f, 2.1f, F, F + 0.12f, -2.0f, 2.1f); Bit(s, white, -2.14f, 2.14f, F - 0.1f, F + 0.06f, -2.04f, 2.14f);
            // The hut: slanting fronts, a wide window to the sea, open shutters.
            Bit(s, wall, -1.35f, 1.35f, F + 0.12f, F + 1.05f, -0.85f, 1.35f); foreach (int e in new[] { -1, 1 }) { Bit(s, wall, e * 1.35f - (e > 0 ? 0.12f : 0), e * 1.35f + (e > 0 ? 0 : 0.12f), F + 1.05f, F + 2.3f, -0.85f, 1.35f); Bit(s, FarPane, e * 1.36f - 0.02f, e * 1.36f + 0.02f, F + 1.15f, F + 2.0f, -0.5f, 0.6f); } Bit(s, wall, -1.35f, 1.35f, F + 1.05f, F + 2.3f, 1.23f, 1.35f); Bit(s, FarPane, -1.23f, 1.23f, F + 1.1f, F + 2.05f, -0.83f, -0.79f); Bit(s, wall, -1.35f, 1.35f, F + 2.05f, F + 2.3f, -0.85f, -0.73f); foreach (float x in new[] { -1.29f, -0.42f, 0.42f, 1.29f }) Bit(s, t, x - 0.05f, x + 0.05f, F + 1.0f, F + 2.1f, -0.9f, -0.8f); Bit(s, t, -1.4f, 1.4f, F + 0.98f, F + 1.1f, -0.92f, 1.4f);
            s.K.Box(t, s.P(0, F + 2.3f, -1.35f), V(2.6f, 0.05f, 1.0f), s.Turn * Quaternion.Euler(-14, 0, 0), Vector2.one, true, true); s.K.Hip(Sf("corrugated", trim[c]), s.P(0, F + 2.3f, 0.25f), 3.1f, 2.6f, 0.7f, 0, 0.35f); Bit(s, white, -1.9f, 1.9f, F + 2.2f, F + 2.32f, -1.4f, 1.9f);
            // Rails and the ramp up from the walk.
            foreach (int e in new[] { -1, 1 }) { foreach (float y in new[] { 0.6f, 1.05f }) s.Tube(white, V(e * 2.02f, F + y, -1.92f), V(e * 2.02f, F + y, 2.02f), 0.035f, 6); foreach (float z in new[] { -1.92f, 0.05f, 2.02f }) s.Tube(white, V(e * 2.02f, F, z), V(e * 2.02f, F + 1.07f, z), 0.04f, 6); foreach (float y in new[] { 0.6f, 1.05f }) s.Tube(white, V(e * 2.02f, F + y, 2.02f), V(e * 0.65f, F + y, 2.02f), 0.035f, 6); s.Tube(white, V(e * 0.62f, F, 2.05f), V(e * 0.62f, F + 1.07f, 2.05f), 0.04f, 6); s.Tube(white, V(e * 0.62f, F + 1.0f, 2.05f), V(e * 0.62f, 0.9f, 6.3f), 0.035f, 6); s.Tube(white, V(e * 0.62f, 0, 6.3f), V(e * 0.62f, 0.92f, 6.3f), 0.04f, 6); s.Tube(wood, V(e * 0.55f, F, 2.05f), V(e * 0.55f, 0, 6.4f), 0.07f, 6); }
            foreach (float y in new[] { 0.6f, 1.05f }) s.Tube(white, V(-2.02f, F + y, -1.92f), V(2.02f, F + y, -1.92f), 0.035f, 6); for (int i = 0; i < 12; i++) { float u = (i + 0.5f) / 12; s.K.Box(Sf("timber", "#C9A874"), s.P(0, F * (1 - u) + 0.05f, 2.05f + 4.35f * u), V(1.15f, 0.04f, 0.33f), s.Turn * Quaternion.Euler(28, 0, 0), Vector2.one * 0.5f, true, true); }
            s.Tube(white, V(1.6f, F + 2.3f, 1.6f), V(1.6f, F + 5, 1.6f), 0.035f, 6); FlagOn(k, s.P(1.6f, F + 4.9f, 1.6f), Vector3.right, at.x < 100 ? "#F2C14E" : "#3DA66A"); Solids.Add(new Rect(at.x - 1.5f, at.z - 1.5f, 3, 3));
            fronts.Details.Add(d =>
            {
                var n = PenAt(d, at); n.K.Box(Pt("#E8453C", 0.5f), n.P(-1.52f, F + 0.9f, 0.4f), V(0.12f, 0.22f, 1.0f), n.Turn, Vector2.one, true, true); Hoop(d, Pt("#F6F4EC", 0.5f), n.P(0.75f, F + 0.62f, -0.92f), Vector3.right, 0.28f, 0.07f, 0, 360, 18); foreach (int i in new[] { 0, 1, 2, 3 }) Hoop(d, Pt("#E8453C", 0.5f), n.P(0.75f, F + 0.62f, -0.92f), Vector3.right, 0.28f, 0.075f, i * 90 - 14, i * 90 + 14, 4);
                Surfboard(n, V(-1.95f, 0.02f, -0.6f), Quaternion.Euler(-10, 90, 0), 2.6f, 3); BeachChair(PenAt(d, at + V(0, F + 0.1f, 0)), -0.4f, -1.4f, 0, "#E8453C"); foreach (int e in new[] { -1, 1 }) n.Tube(Pt("#2B3034", 0.5f), V(e * 1.7f, F + 2.05f, -1.5f), V(e * 1.7f, F + 2.05f, -1.75f), 0.15f, 10); foreach (float x in new[] { -4, 4 }) { n.Tube(white, V(x, 0, -4.5f), V(x, 1.5f, -4.5f), 0.02f, 5); FlagOn(d, n.P(x, 1.5f, -4.5f), Vector3.right, "#E8453C"); }
                var g = new GameObject("Tower number").transform; g.SetParent(fronts.Near.transform, false); g.position = n.P(-0.6f, F + 0.6f, -0.88f); Letters(g, Vector3.zero, "TOWER " + (c + 1), Shapes.Hex(trim[c]), 1.3f, 0.4f);
            });
        }

        void VolleyCourt(Kit k, CityFronts fronts, Vector3 at, bool blue)
        {
            var s = PenAt(k, at); var pole = Pt("#D9DDE0", 0.6f); var pad = Pt(blue ? "#2F6FC0" : "#E8694F", 0.4f); foreach (int e in new[] { -1, 1 }) { s.Tube(pole, V(e * 4.6f, 0, 0), V(e * 4.6f, 2.5f, 0), 0.05f, 9); s.Tube(pad, V(e * 4.6f, 0.1f, 0), V(e * 4.6f, 1.8f, 0), 0.13f, 10); s.Tube(Pt("#E8E2D0"), V(e * 4.6f, 2.45f, 0), V(e * 6.4f, 0, 0), 0.012f, 4); } foreach (float y in new[] { 1.5f, 2.42f }) Bit(s, Pt("#F6F4EC", 0.3f), -4.55f, 4.55f, y - 0.035f, y + 0.035f, -0.012f, 0.012f);
            var tape = Pt("#2F6FC0", 0.3f); foreach (int e in new[] { -1, 1 }) { Bit(s, tape, -4, 4, 0.006f, 0.02f, e * 5.5f - 0.03f, e * 5.5f + 0.03f, false); Bit(s, tape, e * 4 - 0.03f, e * 4 + 0.03f, 0.006f, 0.02f, -5.5f, 5.5f, false); }
            fronts.Details.Add(d => { var n = PenAt(d, at); var cord = Pt("#2B3034", 0.2f); for (int i = 1; i < 60; i++) { float x = -4.55f + i * 9.1f / 60; Bit(n, cord, x - 0.005f, x + 0.005f, 1.5f, 2.42f, -0.004f, 0.004f, false); } for (int i = 1; i < 7; i++) n.Tube(cord, V(-4.55f, 1.5f + i * 0.131f, 0), V(4.55f, 1.5f + i * 0.131f, 0), 0.005f, 3); d.Dome(Pt("#F6E9B0", 0.4f), at + V(1.6f, 0.11f, 2.4f), 0.11f, 0.11f, 12, 4); Under(d, Pt("#2F6FC0", 0.4f), at + V(1.6f, 0.11f, 2.4f), 0.11f, 0.11f, 12, 4); Bench(n, -2, 6.6f, 180); Bench(n, 2, 6.6f, 180); });
        }

        void FirePit(Kit k, CityFronts fronts, Vector3 at, int seed)
        {
            var rng = new System.Random(seed); for (int i = 0; i < 11; i++) { float a = i * Mathf.PI * 2 / 11; Boulder(k, at + V(Mathf.Cos(a) * 1.05f, 0.05f, Mathf.Sin(a) * 1.05f), 0.32f, 0.26f, i * 7 + seed, "#8E8478"); } k.Disc(Pt("#2B2724"), at + Vector3.up * 0.03f, 0.95f, 16); var log = Sf("timber", "#5E4630"); for (int i = 0; i < 5; i++) { float a = i * 72 * Mathf.Deg2Rad; k.Tube(log, at + V(Mathf.Cos(a) * 0.6f, 0.08f, Mathf.Sin(a) * 0.6f), at + V(Mathf.Cos(a) * -0.05f, 0.62f, Mathf.Sin(a) * -0.05f), 0.08f, 7); }
            var seat = Sf("timber", "#A98A60"); for (int i = 0; i < 5; i++) { float a = (i * 72 + 20) * Mathf.Deg2Rad; var c = at + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * 2.9f; var r = V(-Mathf.Sin(a), 0, Mathf.Cos(a)); k.Tube(seat, c - r * 0.95f + Vector3.up * 0.2f, c + r * 0.95f + Vector3.up * 0.2f, 0.22f, 10); }
            fronts.Details.Add(d => { var n = PenAt(d, at); BeachChair(n, 3.6f, -2.6f, 130, "#4F7CC7"); BeachChair(n, -3.4f, -2.8f, 210, "#E8694F"); for (int i = 0; i < 7; i++) d.Tube(log, at + V(-3.6f + i % 4 * 0.24f, 0.11f + i / 4 * 0.2f, 2.9f), at + V(-3.6f + i % 4 * 0.24f, 0.11f + i / 4 * 0.2f, 3.8f), 0.11f, 7); });
        }

        // ---------- The shacks on the sand ----------

        void SurfHut(Kit k, Kit lit, CityFronts fronts)
        {
            var a = SurfShack; var s = PenAt(k, a); var wall = Sf("boards", "#C9B083"); var teal = Pt("#2EA8A0", 0.45f); var white = Pt("#FBF8F0", 0.35f); var wood = Sf("timber", "#8E6A44");
            Bit(s, Sf("planks", "#A9875A"), -4.3f, 4.3f, 0, 0.1f, -3.5f, 1.9f); Bit(s, wall, -3.5f, 3.5f, 0.1f, 2.9f, -3.2f, -3.05f); foreach (int e in new[] { -1, 1 }) Bit(s, wall, e * 3.5f - (e > 0 ? 0.15f : 0), e * 3.5f + (e > 0 ? 0 : 0.15f), 0.1f, 2.9f, -3.2f, 0); Bit(s, wall, -3.5f, 3.5f, 0.1f, 1.05f, -0.12f, 0); Bit(s, wall, -3.5f, 3.5f, 2.45f, 2.9f, -0.12f, 0); Bit(s, wood, -3.6f, 3.6f, 1.05f, 1.13f, -0.35f, 0.5f); for (int i = 0; i < 5; i++) Bit(s, white, -3.5f + i * 1.7f, -3.4f + i * 1.7f, 1.1f, 2.5f, -0.14f, 0.02f);
            for (int i = 0; i < 8; i++) Bit(s, Sf("weave", i % 2 == 0 ? "#2EA8A0" : "#FBF8F0"), -3.6f + i * 0.9f, -2.7f + i * 0.9f, 2.42f, 2.46f, 0, 1.5f); s.K.Box(Sf("corrugated", "#5FB3AE"), s.P(0, 3.35f, -1.6f), V(8.2f, 0.08f, 4.6f), s.Turn * Quaternion.Euler(-9, 0, 0), Vector2.one * 0.5f, true, true); Bit(s, wall, -3.5f, 3.5f, 2.9f, 3.45f, -0.1f, 0); foreach (int e in new[] { -1, 1 }) s.Tube(wood, V(e * 3.55f, 0.1f, 1.45f), V(e * 3.55f, 2.44f, 1.45f), 0.06f, 7);
            foreach (int e in new[] { -1, 1 }) s.Tube(wood, V(e * 2.2f, 3.3f, 0.45f), V(e * 2.2f, 4.9f, 0.45f), 0.05f, 6); Bit(s, teal, -2.6f, 2.6f, 3.95f, 4.9f, 0.5f, 0.6f); Bit(s, white, -2.7f, 2.7f, 3.85f, 3.95f, 0.47f, 0.63f); Bit(s, white, -2.7f, 2.7f, 4.9f, 5.0f, 0.47f, 0.63f); Surfboard(s, V(0, 4.75f, 0.45f), Quaternion.Euler(0, 0, 14), 2.7f, 1); foreach (float x in new[] { -3.5f, 0, 3.5f }) { k.Cyl(Pt("#2B3034", 0.4f), s.P(x, 2.25f, 0.9f), 0.12f, 0.12f, 9, true, 0.5f, 0.04f); lit.Dome(Shapes.Glow(Shapes.Hex("#FFE3AC")), s.P(x, 2.18f, 0.9f), 0.08f, 0.07f, 8, 3); }
            // The side door the business goes by, a rack of boards to the west, one of wetsuits to the east.
            Bit(s, teal, 3.5f, 3.56f, 0.1f, 2.2f, -2.1f, -1.1f); Bit(s, white, 3.5f, 3.58f, 0.1f, 2.3f, -2.2f, -2.1f); Bit(s, white, 3.5f, 3.58f, 0.1f, 2.3f, -1.1f, -1.0f); foreach (float y in new[] { 0.5f, 1.5f }) s.Tube(wood, V(-4.4f, y, -3.1f), V(-4.4f, y, 0.2f), 0.05f, 7); foreach (float z in new[] { -3.1f, 0.2f }) s.Tube(wood, V(-4.4f, 0, z), V(-4.4f, 1.7f, z), 0.06f, 7); for (int i = 0; i < 7; i++) Surfboard(s, V(-4.75f, 0.03f, -2.9f + i * 0.48f), Quaternion.Euler(0, 90, 0) * Quaternion.Euler(-9, 0, 0), 2.35f + i % 3 * 0.25f, i * 5 + 1);
            Solids.Add(new Rect(a.x - 3.9f, a.z - 3.3f, 7.8f, 3.1f)); Solids.Add(new Rect(a.x - 5f, a.z - 3.3f, 0.8f, 3.1f)); Roofs.Add((new Rect(a.x - 3.5f, a.z - 3.2f, 7, 3.2f), 2.9f));
            fronts.Details.Add(d =>
            {
                var n = PenAt(d, a); for (int i = 0; i < 10; i++) Bit(n, Sf("weave", BeachCloth[i % 6]), -3.1f + i * 0.34f, -2.85f + i * 0.34f, 1.3f, 1.95f, -2.98f, -2.92f); foreach (float y in new[] { 1.2f, 1.75f }) Bit(n, wood, 0.6f, 3.2f, y, y + 0.05f, -3.04f, -2.7f); for (int i = 0; i < 12; i++) n.K.Cyl(Pt(BeachCloth[(i * 5) % 6], 0.6f), n.P(0.8f + i % 6 * 0.42f, i < 6 ? 1.25f : 1.8f, -2.87f), 0.07f, 0.2f, 9); Cup(n, -1.2f, 1.13f, 0.1f, "#E8694F"); Bit(n, Pt("#2B3034", 0.5f), 1.4f, 1.75f, 1.13f, 1.35f, -0.1f, 0.15f);
                n.Tube(wood, V(4.6f, 0.1f, 0.4f), V(4.6f, 1.8f, 0.4f), 0.03f, 6); n.Tube(wood, V(6.4f, 0.1f, 0.4f), V(6.4f, 1.8f, 0.4f), 0.03f, 6); n.Tube(wood, V(4.6f, 1.8f, 0.4f), V(6.4f, 1.8f, 0.4f), 0.03f, 6); for (int i = 0; i < 6; i++) { float x = 4.8f + i * 0.28f; var suit = Pt("#23282D", 0.3f); Bit(n, suit, x - 0.1f, x + 0.1f, 1.05f, 1.72f, 0.36f, 0.44f); foreach (int e in new[] { -1, 1 }) Bit(n, suit, x + e * 0.06f - 0.045f, x + e * 0.06f + 0.045f, 0.45f, 1.05f, 0.37f, 0.43f); Bit(n, Pt(BeachCloth[i], 0.4f), x - 0.105f, x + 0.105f, 1.4f, 1.47f, 0.355f, 0.445f); }
                BulbString(d, n.P(-3.55f, 2.4f, 1.45f), n.P(3.55f, 2.4f, 1.45f), 0.25f); var g = new GameObject("Surf sign").transform; g.SetParent(fronts.Near.transform, false); g.SetPositionAndRotation(n.P(0, 4.43f, 0.62f), Quaternion.Euler(0, 180, 0)); Letters(g, Vector3.zero, "SWELL SURF", Color.white, 4.8f, 0.75f);
            });
        }

        void TikiBar(Kit k, Kit lit, CityFronts fronts)
        {
            var a = TikiAt; var s = PenAt(k, a); var cane = Pt("#B58A4C", 0.35f); var wood = Sf("timber", "#7A5434"); var top = Sf("planks", "#6E4526"); Bit(s, Sf("planks", "#A9875A"), -4.6f, 4.6f, 0, 0.3f, -3.1f, 3.0f); Bit(s, Sf("planks", "#A9875A"), -4.6f, 4.6f, 0, 0.15f, 3.0f, 3.4f);
            foreach (float x in new[] { -4.2f, 0, 4.2f }) foreach (int e in new[] { -1, 1 }) { if (x == 0 && e > 0) continue; s.Tube(cane, V(x, 0.3f, e * 2.7f), V(x, 3.1f, e * 2.7f), 0.11f, 9); foreach (float y in new[] { 0.9f, 1.6f, 2.3f }) s.Tube(Pt("#8A6638"), V(x, y, e * 2.7f), V(x, y + 0.05f, e * 2.7f), 0.125f, 9); } Thatch(k, a + Vector3.up * 3.0f, 10.6f, 7.4f, 2.6f, 5);
            // A bar of split bamboo across the front and down both sides, bottles at the back.
            for (int i = 0; i < 50; i++) { float x = -3.7f + i * 0.151f; s.Tube(i % 2 == 0 ? cane : Pt("#C49A5C", 0.35f), V(x, 0.3f, 2.72f), V(x, 1.33f, 2.72f), 0.075f, 6); } Bit(s, top, -3.95f, 3.95f, 1.33f, 1.41f, 2.2f, 3.05f); foreach (int e in new[] { -1, 1 }) { Bit(s, wood, e * 3.7f - 0.06f, e * 3.7f + 0.06f, 0.3f, 1.33f, 0.2f, 2.7f); Bit(s, top, e * 3.65f - 0.3f, e * 3.65f + 0.3f, 1.33f, 1.41f, 0.1f, 2.3f); }
            Bit(s, Sf("weave", "#B8925A"), -4.1f, 4.1f, 0.3f, 2.9f, -2.74f, -2.66f); foreach (float y in new[] { 1.2f, 1.7f, 2.2f }) Bit(s, wood, -2.9f, 2.9f, y, y + 0.05f, -2.66f, -2.3f); Bit(s, wood, -2.9f, 2.9f, 0.3f, 1.1f, -2.66f, -2.0f); foreach (float x in new[] { -5.6f, 5.6f }) foreach (float z in new[] { -3.2f, 3.6f }) TikiTorch(k, lit, a + V(x, 0, z)); lit.Quad(LampPool, a + V(-5, 0.33f, -3), a + V(-5, 0.33f, 3), a + V(5, 0.33f, 3), a + V(5, 0.33f, -3), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            Bit(s, Sf("timber", "#5E3E24"), -2.3f, 2.3f, 2.9f, 3.6f, 4.05f, 4.15f); foreach (int e in new[] { -1, 1 }) { TikiFace(k, a + V(e * 4.9f, 0, 3.1f), 180, 2.1f); }
            Solids.Add(new Rect(a.x - 4.5f, a.z - 3, 9, 5.9f)); Roofs.Add((new Rect(a.x - 4.4f, a.z - 2.8f, 8.8f, 5.6f), 3.0f)); SetSite("tiki", a + V(0, 0, 3.2f), 180); Pins.Add((new Vector2(a.x, a.z), Shapes.Hex("#E07A2E"), "Tiki Tide"));
            fronts.Details.Add(d =>
            {
                var n = PenAt(d, a); Fringe(d, a + Vector3.up * 3.0f, 10.8f, 7.6f, 4); string[] glass = { "#3F7A4A", "#B8702E", "#DCE6EA", "#8A2F2A", "#E8C15A" }; for (int i = 0; i < 48; i++) { var b = n.P(-2.7f + i % 16 * 0.36f, 1.25f + i / 16 * 0.5f, -2.48f); float h = 0.2f + i * 7 % 3 * 0.04f; d.Tube(Pt(glass[i * 3 % 5], 0.8f), b, b + Vector3.up * h, 0.045f, 7); d.Tube(Pt("#2B2B2B"), b + Vector3.up * h, b + Vector3.up * (h + 0.09f), 0.015f, 5); }
                for (int i = 0; i < 5; i++) { float x = -3 + i * 1.5f; n.K.Cyl(Sf("weave", "#C9A668"), n.P(x, 0.92f, 3.75f), 0.24f, 0.1f, 12); foreach (int e in new[] { -1, 1 }) foreach (int g in new[] { -1, 1 }) n.Tube(cane, V(x + e * 0.2f, 0, 3.75f + g * 0.2f), V(x + e * 0.12f, 0.93f, 3.75f + g * 0.12f), 0.025f, 6); n.K.Ring(cane, n.P(x, 0.4f, 3.75f), 0.23f, 0.03f, 12); Cup(n, x + 0.3f, 1.41f, 2.75f, BeachCloth[i]); }
                foreach (int i in new[] { 0, 1, 2, 3 }) { var c = n.P(-3.1f + i * 2.05f, 2.75f, 1.2f); d.Tube(Pt("#2B2B2B"), c, c + Vector3.up * 0.5f, 0.01f, 4); Blob(d, Pt(new[] { "#2FA3A8", "#E8694F", "#F2C14E", "#6FA05A" }[i], 0.7f), c, 0.17f, 1, 1, 12); } for (int i = 0; i < 3; i++) { var c = n.P(2.4f + i * 0.34f, 1.5f, 2.45f); Blob(d, Sf("weave", "#6E4A2A"), c, 0.12f, 1, 0.8f, 10); } BulbString(d, n.P(-4.2f, 2.95f, 3.3f), n.P(4.2f, 2.95f, 3.3f), 0.35f);
                var t = new GameObject("Tiki sign").transform; t.SetParent(fronts.Near.transform, false); t.SetPositionAndRotation(n.P(0, 3.25f, 4.17f), Quaternion.Euler(0, 180, 0)); Letters(t, Vector3.zero, "TIKI TIDE", Shapes.Hex("#F2C14E"), 4.0f, 0.56f);
            });
        }

        /// A carved post with a big-mouthed face.
        static void TikiFace(Kit k, Vector3 at, float yaw, float high)
        {
            var p = PenAt(k, at, yaw); var w = Sf("timber", "#8A5E34"); var dark = Pt("#3A2616"); var pale = Pt("#F2E3C4", 0.3f); k.Cyl(w, at, 0.34f, high, 12); foreach (float y in new[] { 0.08f, 0.36f, 0.9f }) k.Cyl(w, at + Vector3.up * high * y, 0.38f, 0.09f, 12); for (int i = 0; i < 7; i++) { float a = i * 51 * Mathf.Deg2Rad; k.Tube(w, at + V(Mathf.Cos(a) * 0.26f, high, Mathf.Sin(a) * 0.26f), at + V(Mathf.Cos(a) * 0.42f, high + 0.38f, Mathf.Sin(a) * 0.42f), 0.09f, 6, true, 0.02f); }
            foreach (int e in new[] { -1, 1 }) { Bit(p, pale, e * 0.15f - 0.09f, e * 0.15f + 0.09f, high * 0.7f, high * 0.79f, -0.37f, -0.2f); Bit(p, dark, e * 0.15f - 0.045f, e * 0.15f + 0.045f, high * 0.715f, high * 0.775f, -0.385f, -0.2f); k.Box(w, p.P(e * 0.15f, high * 0.83f, -0.34f), V(0.26f, 0.08f, 0.14f), p.Turn * Quaternion.Euler(0, 0, e * 16), Vector2.one, true, true); } Bit(p, w, -0.07f, 0.07f, high * 0.55f, high * 0.72f, -0.45f, -0.2f); Bit(p, dark, -0.23f, 0.23f, high * 0.4f, high * 0.53f, -0.37f, -0.2f); for (int i = 0; i < 6; i++) Bit(p, pale, -0.21f + i * 0.072f, -0.155f + i * 0.072f, i % 2 == 0 ? high * 0.475f : high * 0.4f, i % 2 == 0 ? high * 0.53f : high * 0.45f, -0.385f, -0.2f);
        }

        void RideRoll(Kit k, Kit lit, CityFronts fronts)
        {
            var a = RideRollAt; var s = PenAt(k, a); var wall = Sf("boards", "#F2F0E6"); var gold = Pt("#F2B705", 0.45f); var blue = Pt("#2F7F86", 0.45f); var steel = Pt("#B9C0C4", 0.7f); Bit(s, Sf("planks", "#A9875A"), -2.5f, 8.2f, 0, 0.07f, -1.9f, 1.4f);
            Bit(s, wall, -2, 2, 0.07f, 2.7f, -1.8f, -1.65f); foreach (int e in new[] { -1, 1 }) Bit(s, wall, e * 2 - (e > 0 ? 0.14f : 0), e * 2 + (e > 0 ? 0 : 0.14f), 0.07f, 2.7f, -1.8f, 0.8f); Bit(s, wall, -2, 2, 0.07f, 1.05f, 0.68f, 0.8f); Bit(s, Sf("timber", "#8E6A44"), -2.1f, 2.1f, 1.05f, 1.12f, 0.4f, 1.1f); Bit(s, blue, -2.02f, 2.02f, 0.4f, 0.55f, 0.66f, 0.82f); Bit(s, wall, -2, 2, 2.35f, 2.7f, 0.68f, 0.8f); for (int i = 0; i < 6; i++) Bit(s, Sf("weave", i % 2 == 0 ? "#F2B705" : "#FBF8F0"), -2.2f + i * 0.733f, -1.467f + i * 0.733f, 2.3f, 2.34f, 0.7f, 1.9f); Bit(s, gold, -2.35f, 2.35f, 2.7f, 2.85f, -2.1f, 1.1f);
            Bit(s, blue, -1.9f, 1.9f, 2.95f, 3.65f, 0.75f, 0.85f); foreach (int e in new[] { -1, 1 }) s.Tube(steel, V(e * 1.6f, 2.8f, 0.6f), V(e * 1.6f, 3.6f, 0.74f), 0.03f, 6); // a wheel over the roof
            { var c = s.P(0, 4.45f, 0.4f); Hoop(k, Pt("#23282D", 0.4f), c, Vector3.right, 0.72f, 0.05f, 0, 360, 28); Hoop(k, steel, c, Vector3.right, 0.66f, 0.02f, 0, 360, 28); for (int i = 0; i < 12; i++) { float g = i * 30 * Mathf.Deg2Rad; k.Tube(steel, c, c + V(Mathf.Cos(g), Mathf.Sin(g), 0) * 0.66f, 0.008f, 4); } k.Tube(gold, c + V(0, 0, -0.07f), c + V(0, 0, 0.07f), 0.09f, 10); }
            string[] paint = { "#4F9BD9", "#E86A9A", "#3DDC97", "#F2803A", "#9B6BD9" }; fronts.Details.Add(d => { for (int i = 0; i < 6; i++) ParkedCruiser(d, a + V(3.4f + i * 0.75f, 0.07f, -0.5f), 0, paint[i % paint.Length]); });
            foreach (float z in new[] { 0.32f }) { s.Tube(steel, V(2.9f, 0.1f, z), V(7.7f, 0.1f, z), 0.03f, 6); for (int i = 0; i < 6; i++) foreach (int e in new[] { -1, 1 }) s.Tube(steel, V(3.4f + i * 0.75f + e * 0.05f, 0.1f, z), V(3.4f + i * 0.75f + e * 0.05f, 0.5f, z + 0.1f), 0.012f, 5); }
            Solids.Add(new Rect(a.x - 2.1f, a.z - 1.9f, 8.6f, 2.8f)); Roofs.Add((new Rect(a.x - 2, a.z - 1.8f, 4, 2.6f), 2.7f)); SetSite("rideroll", a + V(0, 0, 0.9f), 180); lit.Dome(Shapes.Glow(Shapes.Hex("#FFE3AC")), s.P(0, 2.2f, 1.4f), 0.09f, 0.08f, 8, 3); lit.Quad(LampPool, a + V(-3, 0.1f, -0.5f), a + V(-3, 0.1f, 4), a + V(3, 0.1f, 4), a + V(3, 0.1f, -0.5f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            fronts.Details.Add(d => { var n = PenAt(d, a); for (int i = 0; i < 6; i++) { var c = n.P(-1.6f + i * 0.62f, 1.75f, -1.55f); Blob(d, Pt(BeachCloth[i], 0.7f), c, 0.15f, 1, 0.5f, 12); } Bit(n, Sf("timber", "#8E6A44"), -1.8f, 1.8f, 1.62f, 1.67f, -1.65f, -1.35f); Bit(n, Pt("#2B3034", 0.5f), 0.9f, 1.25f, 1.12f, 1.35f, 0.5f, 0.75f); n.Tube(steel, V(-1.3f, 1.12f, 0.7f), V(-1.3f, 1.5f, 0.7f), 0.012f, 5); FlagOn(d, n.P(-1.3f, 1.5f, 0.7f), Vector3.right * 0.3f, "#F2B705"); var g = new GameObject("Ride sign").transform; g.SetParent(fronts.Near.transform, false); g.SetPositionAndRotation(n.P(0, 3.3f, 0.87f), Quaternion.Euler(0, 180, 0)); Letters(g, Vector3.zero, "RIDE AND ROLL", Shapes.Hex("#F2B705"), 3.5f, 0.5f); });
        }

        /// The rental hut at the head of the marina dock.
        void MarinaHut()
        {
            var m = MarinaDesk; var c = m + V(-3.2f, 0, 0.2f); var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(new Rect(c.x - 5, c.z - 5, 10, 10)); var s = PenAt(k, c); var wall = Sf("boards", "#F2F0E6"); var navy = Pt("#1F3A5F", 0.45f); var white = Pt("#FBF8F0", 0.35f);
            Bit(s, wall, -1.5f, 1.5f, 0, 1.05f, -1.2f, 1.2f); Bit(s, wall, -1.5f, 1.5f, 2.25f, 2.6f, -1.2f, 1.2f); foreach (int e in new[] { -1, 1 }) foreach (int g in new[] { -1, 1 }) Bit(s, wall, e * 1.4f - 0.1f, e * 1.4f + 0.1f, 1.05f, 2.25f, g * 1.1f - 0.1f, g * 1.1f + 0.1f); Bit(s, FarPane, -1.3f, 1.3f, 1.05f, 2.25f, 1.08f, 1.12f); Bit(s, FarPane, -1.42f, -1.38f, 1.05f, 2.25f, -1.0f, 1.0f); Bit(s, Sf("timber", "#8E6A44"), -1.7f, 1.7f, 1.05f, 1.12f, -1.6f, -1.0f); Bit(s, Sf("timber", "#8E6A44"), 1.2f, 1.9f, 1.05f, 1.12f, -1.2f, 1.2f); Bit(s, navy, -1.53f, 1.53f, 0.3f, 0.5f, -1.23f, 1.23f); s.K.Hip(Sf("corrugated", "#2F5F8F"), s.P(0, 2.6f, 0), 3, 2.4f, 0.9f, 0, 0.5f); Bit(s, navy, -1.7f, 1.7f, 2.68f, 3.3f, -1.78f, -1.7f);
            foreach (int e in new[] { -1, 1 }) s.Tube(white, V(e * 1.5f, 2.6f, -1.6f), V(e * 1.5f, 3.25f, -1.7f), 0.03f, 6); Solids.Add(new Rect(m.x - 4.7f, m.z - 1, 3, 2.4f)); lit.Dome(Shapes.Glow(Shapes.Hex("#FFE3AC")), s.P(0, 2.35f, -1.4f), 0.09f, 0.08f, 8, 3);
            fronts.Details.Add(d => { var n = PenAt(d, c); for (int i = 0; i < 5; i++) { var q = n.P(-1.95f, 0, -0.8f + i * 0.4f); d.Tube(Sf("timber", "#C9A874"), q, q + V(0.3f, 2.0f, 0), 0.02f, 5); d.Box(Pt(BeachCloth[i], 0.5f), q + V(0.32f, 2.1f, 0), V(0.03f, 0.45f, 0.17f), 0, 0.5f, true, true); } for (int i = 0; i < 6; i++) Bit(n, Pt(i % 2 == 0 ? "#E8642E" : "#F2C14E", 0.3f), -1.2f + i * 0.42f, -0.88f + i * 0.42f, 1.35f, 1.95f, 0.9f, 1.03f); Hoop(d, Pt("#E8642E", 0.5f), n.P(1.55f, 0.75f, 0.2f), Vector3.forward, 0.28f, 0.07f, 0, 360, 18); });
            var go = CloseFronts(fronts, k, "Marina rentals"); LitAfterDark(lit, go.transform, "Marina light"); Letters(go.transform, V(c.x, 2.99f, c.z - 1.79f), "MARINA RENTALS", Color.white, 3.1f, 0.45f);
        }

        // ---------- The Coast Highway ----------

        /// Weathered rock. Its picture covers about six meters, so shapes made of it use CragUv.
        static Material CragMat(string hex) => HouseMat.For("Rock#" + hex);
        const float CragUv = 6;

        /// A lumpy rock: a ball pushed in and out, flat shaded, sunk a little into the ground.
        static void Boulder(Kit k, Vector3 at, float r, float h, int seed, string hex, float longer = 1)
        {
            const int S = 9, T = 5; var m = CragMat(hex.Substring(1)); Vector3 P(int i, int j) => BoulderAt(at, r, h, seed, longer, i, j);
            for (int j = 0; j < T; j++) for (int i = 0; i < S; i++) { Vector3 a = P(i, j + 1), b = P(i, j), c = P(i + 1, j), d = P(i + 1, j + 1); Vector2 U(Vector3 v) => new Vector2(v.x + v.z, v.y) / CragUv; if (j > 0) k.Tri(m, a, b, c, U(a), U(b), U(c)); k.Tri(m, a, c, d, U(a), U(c), U(d)); }
        }

        static Vector3 BoulderAt(Vector3 at, float r, float h, int seed, float longer, int i, int j)
        {
            const int S = 9, T = 5; var turn = Quaternion.Euler(0, seed * 47 % 360, 0); float v = Mathf.Sin((i % S) * 12.99f + j * 78.2f + seed * 3.7f) * 43758.5f; v -= Mathf.Floor(v); float a = i * Mathf.PI * 2 / S, b = (j / (float)T) * Mathf.PI * 0.58f, q = j == 0 ? 0.92f : 0.78f + v * 0.38f;
            return at + turn * V(Mathf.Sin(b) * Mathf.Cos(a) * r * q * longer, Mathf.Cos(b) * h * q - h * 0.05f, Mathf.Sin(b) * Mathf.Sin(a) * r * q);
        }

        /// What a big boulder stops you with: its own outline at knee height, in strips.
        void SolidBoulder(Vector3 at, float r, float h, int seed, float longer = 1)
        {
            var o = new Vector2[9]; for (int i = 0; i < 9; i++) for (int j = 4; j >= 0; j--) { Vector3 a = BoulderAt(at, r, h, seed, longer, i, j + 1), b = BoulderAt(at, r, h, seed, longer, i, j); if (b.y < 0.6f) continue; var p = Vector3.Lerp(a, b, Mathf.Clamp01((0.6f - a.y) / Mathf.Max(b.y - a.y, 0.01f))); o[i] = new Vector2(p.x, p.z); break; }
            float z0 = 1e9f, z1 = -1e9f; foreach (var p in o) { z0 = Mathf.Min(z0, p.y); z1 = Mathf.Max(z1, p.y); } int n = Mathf.Max(3, Mathf.CeilToInt((z1 - z0) / 0.8f)); float d = (z1 - z0) / n;
            for (int i = 0; i < n; i++)
            {
                float z = z0 + d * (i + 0.5f), x0 = 1e9f, x1 = -1e9f; for (int j = 0; j < 9; j++) { var a = o[j]; var b = o[(j + 1) % 9]; if ((z - a.y) * (z - b.y) > 0 || a.y == b.y) continue; float x = Mathf.Lerp(a.x, b.x, (z - a.y) / (b.y - a.y)); x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); }
                if (x1 > x0) Solids.Add(Rect.MinMaxRect(x0, z - d / 2, x1, z + d / 2));
            }
        }

        /// Smooth noise from 0 to 1, the same every time.
        static float Soft(float x, float z)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(z); float u = x - i, v = z - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
            float N(int a, int b) { unchecked { int h = a * 374761393 + b * 668265263; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; } }
            return Mathf.Lerp(Mathf.Lerp(N(i, j), N(i + 1, j), u), Mathf.Lerp(N(i, j + 1), N(i + 1, j + 1), u), v);
        }

        static float CoastNoise(float x, float z) => Soft(x * 0.055f + 31.7f, z * 0.055f + 8.3f) * 0.6f + Soft(x * 0.15f + 3.1f, z * 0.15f + 57f) * 0.28f + Soft(x * 0.4f + 9, z * 0.4f + 2) * 0.12f;

        /// How high the rock stands at a spot along the coast: low by the road, a ridge, then a drop to the sand.
        float CoastRock(float x, float z)
        {
            float ends = Mathf.SmoothStep(0, 1, (x - RiverE - 6) / 16) * Mathf.SmoothStep(0, 1, (World.xMax - x) / 10); foreach (float v in new[] { 1060f, 1210f }) ends *= Mathf.SmoothStep(0.12f, 1, (Mathf.Abs(x - v) - 13) / 20);
            float ridge = 7 + 13 * Soft(x * 0.021f + 4.4f, 0.7f), edge = -652 - 14 * Soft(x * 0.034f, 9.1f) - 4 * Soft(x * 0.13f, 2.2f); float up = Mathf.SmoothStep(0, 1, (-606 - z) / 26), down = Mathf.Clamp01((z - edge) / 7); down = Mathf.Pow(down, 0.55f);
            return ends * ridge * up * down * (0.62f + 0.75f * CoastNoise(x, z)) - 0.25f;
        }

        void CoastCliffs()
        {
            const float Part = 85; var grass = Sf("grass", "#97A464"); var rock = CragMat("A08E76"); var dark = CragMat("8C7B64"); Look.Ground(root, Rect.MinMaxRect(RiverE, SandEdge - 1, World.xMax, CoastZ - 6), 0.0f, Surf.Get("sand", "#CDB98E", 1, true), "Coast shelf");
            for (float p0 = RiverE + 4; p0 < World.xMax - 2; p0 += Part)
            {
                float p1 = Mathf.Min(World.xMax, p0 + Part); var k = new Kit { Chart = true }; var fronts = OpenFronts(Rect.MinMaxRect(p0, SandEdge, p1, -604)); const float D = 2.6f; int nx = Mathf.RoundToInt((p1 - p0) / D), nz = Mathf.RoundToInt(74 / D); float dx = (p1 - p0) / nx, dz = 74f / nz; var hs = new Vector3[nx + 1, nz + 1]; k.Ground(Sf("grass", "#B3A766"), Rect.MinMaxRect(p0, -612, p1, CoastZ - 7), 0.012f);
                for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++) { float x = p0 + i * dx, z = -604 - j * dz; float jx = i == 0 || i == nx ? 0 : (CoastNoise(x * 7, z * 5) - 0.5f) * 2.0f; hs[i, j] = V(x + jx, CoastRock(x, z), z + (CoastNoise(z * 6, x * 4) - 0.5f) * 1.8f); }
                for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
                {
                    Vector3 a = hs[i, j + 1], b = hs[i, j], c = hs[i + 1, j], d = hs[i + 1, j + 1]; if (Mathf.Max(Mathf.Max(a.y, b.y), Mathf.Max(c.y, d.y)) < -0.05f) continue;
                    void T(Vector3 q0, Vector3 q1, Vector3 q2) { var up = Vector3.Cross(q1 - q0, q2 - q0).normalized; bool flat = up.y > 0.8f && q0.y > 1.2f; Vector2 U(Vector3 v) => (up.y > 0.7f ? new Vector2(v.x, v.z) : Mathf.Abs(up.z) > Mathf.Abs(up.x) ? new Vector2(v.x, v.y) : new Vector2(v.z, v.y)) / (flat ? 2 : CragUv); k.Tri(flat ? grass : (i * 7 + j * 3) % 5 < 2 ? dark : rock, q0, q1, q2, U(q0), U(q1), U(q2)); } T(a, b, c); T(a, c, d);
                }
                // Walls where the rock is too tall to step over, and boulders in the surf below.
                for (float x = p0; x < p1 - 0.1f; x += 3) { float x1 = Mathf.Min(x + 3, p1), m = (x + x1) / 2, lo = 0, hi = 0, peak = 0; for (float z = -605; z > -678; z -= 0.5f) { float h = CoastRock(m, z); if (h > 0.6f) { if (lo == 0) lo = z; hi = z; peak = Mathf.Max(peak, h); } } if (lo == 0) continue; Solids.Add(Rect.MinMaxRect(x, hi, x1, lo)); if (peak > 5) Roofs.Add((Rect.MinMaxRect(x, (lo + hi) / 2 - 3, x1, (lo + hi) / 2 + 3), peak * 0.55f)); }
                var rng = new System.Random((int)p0); for (int i = 0; i < 13; i++) { float x = p0 + (float)rng.NextDouble() * Part, z = -676 - (float)rng.NextDouble() * 30, r = 0.7f + (float)rng.NextDouble() * 2.3f; if (x > p1 - 2) continue; Boulder(k, V(x, z < SandEdge ? OceanY - 0.2f : -0.1f, z), r, r * (z < SandEdge ? 1.3f : 0.8f), rng.Next(900), i % 2 == 0 ? "#8E7E68" : "#A08E76", 1.25f); }
                { float x = p0 + 20 + (float)rng.NextDouble() * 40; Boulder(k, V(x, OceanY - 1, -712 - rng.Next(16)), 4.5f, 11 + rng.Next(6), rng.Next(900), "#86765F"); Boulder(k, V(x + 9, OceanY - 1, -716), 2.6f, 5, rng.Next(900), "#A08E76"); }
                fronts.Details.Add(d => { var n = PenAt(d, V(0, 0, 0)); var r = new System.Random((int)p0 + 1); string[] bloom = { "#F2A23A", "#E8567A", "#F4E36A", null }; for (int i = 0; i < 60; i++) { float x = p0 + (float)r.NextDouble() * (p1 - p0), z = -573 - (float)r.NextDouble() * 60; if (z > -583 && (Mathf.Abs(x - 1060) < 14 || Mathf.Abs(x - 1210) < 14)) continue; bool tunnel = Mathf.Abs(x - 980) < 26 || Mathf.Abs(x - 1150) < 26; if (tunnel && z > -598) continue; float y = Mathf.Max(0, z < -604 ? CoastRock(x, z) - 0.1f : 0); if (i % 5 == 0) Agave(PenAt(d, V(0, y, 0)), x, z, 0.7f + i % 3 * 0.2f, i); else Shrub(n, x, z, 0.35f + i % 4 * 0.14f, i % 2 == 0 ? "6F7F4A" : "7F8F5A", bloom[i % 4], i, y); } });
                CloseFronts(fronts, k, "Coast rocks");
            }
            foreach (float t in new[] { 980f, 1150f }) RockTunnel(t);
            CoastBridge(); foreach (float x in new[] { 1060f, 1210f }) Lookout(x);
        }

        /// A short tunnel through a spur of rock: stone portals, a round barrel with lamps.
        void RockTunnel(float tx)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(tx - 24, CoastZ - 32, tx + 24, CoastZ + 32)); const float Len = 18, Half = 4.5f + Sidewalk + 0.4f, Spring = 2.2f, Crown = 11.2f; var stone = Sf("ashlar", "#A9977C"); var lining = Sf("concrete", "#8F8A80"); var trim = Sf("ashlar", "#CDBD9F"); var rock = CragMat("A08E76"); var dark = CragMat("8C7B64"); var grass = Sf("grass", "#97A464");
            // The barrel: walls, then the round.
            var o = Vector2.zero; Vector3 Arc(float t, float x, float r = Half) { float a = Mathf.PI * (1 - t); return V(x, Spring + Mathf.Sin(a) * r * 0.86f, CoastZ + Mathf.Cos(a) * r); } const int S = 18; float x0 = tx - Len / 2, x1 = tx + Len / 2;
            foreach (int e in new[] { -1, 1 }) { float z = CoastZ + e * Half; Vector3 a = V(x0, 0, z), b = V(x0, Spring, z), c = V(x1, Spring, z), d = V(x1, 0, z); Vector2 U(Vector3 v) => new Vector2(v.x, v.y) / 2; if (e > 0) k.Quad(lining, a, b, c, d, U(a), U(b), U(c), U(d)); else k.Quad(lining, d, c, b, a, U(d), U(c), U(b), U(a)); k.Box(Pt("#F2C14E", 0.3f), V(tx, 1.05f, z - e * 0.03f), V(Len, 0.16f, 0.06f), 0, 0.5f, true, true); Solids.Add(Rect.MinMaxRect(x0, Mathf.Min(z, z + e * 5), x1, Mathf.Max(z, z + e * 5))); }
            for (int i = 0; i < S; i++) { Vector3 a = Arc(i / (float)S, x0), b = Arc((i + 1) / (float)S, x0), c = Arc((i + 1) / (float)S, x1), d = Arc(i / (float)S, x1); k.Quad(lining, d, c, b, a, new Vector2(Len, i) / 2, new Vector2(Len, i + 1) / 2, new Vector2(0, i + 1) / 2, new Vector2(0, i) / 2); }
            foreach (int e in new[] { -1, 1 })
            {
                // A portal: the wall round the arch, a ring of cut stones, a cornice.
                float px = e < 0 ? x0 : x1; Vector3 W(float z, float y, float by = 0) => V(px + e * by, y, z); void Face(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Vector2 U(Vector3 v) => new Vector2(v.z, v.y) / 2; if (e > 0) k.Quad(m, a, b, c, d, U(a), U(b), U(c), U(d)); else k.Quad(m, d, c, b, a, U(d), U(c), U(b), U(a)); }
                for (int i = 0; i < S; i++) { var a = Arc(i / (float)S, px); var b = Arc((i + 1) / (float)S, px); Face(stone, W(a.z, a.y), W(a.z, Crown), W(b.z, Crown), W(b.z, b.y)); }
                foreach (int g in new[] { -1, 1 }) { float z0 = CoastZ + g * Half, z1 = CoastZ + g * (Half + 3.4f); Face(stone, W(Mathf.Min(z0, z1), 0), W(Mathf.Min(z0, z1), Crown), W(Mathf.Max(z0, z1), Crown), W(Mathf.Max(z0, z1), 0)); k.Box(trim, V(px + e * 0.25f, Crown / 2, CoastZ + g * (Half + 2.7f)), V(0.6f, Crown, 1.3f)); }
                k.Box(trim, V(px + e * 0.1f, Crown + 0.25f, CoastZ), V(1.1f, 0.5f, Half * 2 + 7.4f), 0, 0.5f, true, true); k.Box(stone, V(px, Crown + 0.95f, CoastZ), V(0.6f, 0.9f, Half * 2 + 6.8f)); const int R = 17; for (int i = 0; i < R; i++) { float t = (i + 0.5f) / R, a = Mathf.PI * (1 - t); var c = V(px + e * 0.16f, Spring + Mathf.Sin(a) * (Half + 0.5f) * 0.86f, CoastZ + Mathf.Cos(a) * (Half + 0.5f)); k.Box(i == R / 2 ? trim : i % 2 == 0 ? trim : stone, c, V(0.45f, i == R / 2 ? 1.5f : 1.05f, 1.25f), Quaternion.Euler(-(a * Mathf.Rad2Deg - 90), 0, 0), Vector2.one * 0.5f, true, true); }
            }
            // The rock over it: a hill with the road cut out.
            float Hill(float x, float z) { float u = (x - tx) / 25, w = (z - CoastZ) / 33; float b = Mathf.Clamp01(1 - u * u) * Mathf.Clamp01(1 - w * w); return Mathf.Pow(b, 0.6f) * 19 * (0.7f + 0.6f * CoastNoise(x + tx, z)) - 0.3f; }
            const float D = 2.4f; for (int i = -11; i < 11; i++) for (int j = -14; j < 14; j++)
            {
                float zEdge = Half + 0.05f; float Z(int q) { float z = q * D; return z; } float ax = tx + i * D, bx = ax + D, az = CoastZ + Z(j), bz = az + D; bool over = az < CoastZ + zEdge && bz > CoastZ - zEdge; bool inside = ax >= x0 - 0.01f - D && bx <= x1 + 0.01f + D; bool roofed = ax > x0 - 0.1f && bx < x1 + 0.1f; if (over && !roofed) { if (!inside) continue; ax = Mathf.Clamp(ax, x0, x1); bx = Mathf.Clamp(bx, x0, x1); if (bx - ax < 0.05f) continue; }
                float H(float x, float z) { bool lane = Mathf.Abs(z - CoastZ) < zEdge + 3; float h = Hill(x, z); return lane && x > x0 - 0.2f && x < x1 + 0.2f ? Mathf.Max(h, Crown + 0.6f) : h; }
                Vector3 P(float x, float z) => V(x, H(x, z), z); Vector3 a = P(ax, az), b = P(ax, bz), c = P(bx, bz), d = P(bx, az); if (Mathf.Max(Mathf.Max(a.y, b.y), Mathf.Max(c.y, d.y)) < 0) continue;
                void T(Vector3 q0, Vector3 q1, Vector3 q2) { var up = Vector3.Cross(q1 - q0, q2 - q0).normalized; Vector2 U(Vector3 v) => (up.y > 0.7f ? new Vector2(v.x, v.z) : Mathf.Abs(up.z) > Mathf.Abs(up.x) ? new Vector2(v.x, v.y) : new Vector2(v.z, v.y)) / (up.y > 0.78f ? 2 : CragUv); k.Tri(up.y > 0.78f ? grass : (i * 7 + j * 3 + 90) % 5 < 2 ? dark : rock, q0, q1, q2, U(q0), U(q1), U(q2)); } T(a, b, c); T(a, c, d);
            }
            float cut = Mathf.Ceil(Half / D) * D;
            // The face of the hill above each portal.
            foreach (int e in new[] { -1, 1 }) for (float z = CoastZ - cut; z < CoastZ + cut - 0.01f; z += D) { float px = e < 0 ? x0 : x1, lo = Crown + 0.4f, ha = Hill(px, z), hb = Hill(px, z + D); if (Mathf.Max(ha, hb) < lo) continue; Vector3 a = V(px, lo, z), b = V(px, Mathf.Max(lo, ha), z), c = V(px, Mathf.Max(lo, hb), z + D), d = V(px, lo, z + D); Vector2 U(Vector3 v) => new Vector2(v.z, v.y) / CragUv; if (e > 0) k.Quad(rock, a, b, c, d, U(a), U(b), U(c), U(d)); else k.Quad(rock, d, c, b, a, U(d), U(c), U(b), U(a)); }
            // The cut beside the road outside the portals.
            foreach (int e in new[] { -1, 1 }) for (int i = -11; i < 11; i++) { float ax = tx + i * D, bx = ax + D; if (ax < x0) bx = Mathf.Min(bx, x0); else if (bx > x1) ax = Mathf.Max(ax, x1); else continue; float z = CoastZ + e * cut; float ha = Hill(ax, z), hb = Hill(bx, z); if (Mathf.Max(ha, hb) < 0.1f) continue; Vector3 a = V(ax, -0.3f, z), b = V(ax, ha, z), c = V(bx, hb, z), d = V(bx, -0.3f, z); Vector2 U(Vector3 v) => new Vector2(v.x, v.y) / CragUv; if (e > 0) k.Quad(rock, a, b, c, d, U(a), U(b), U(c), U(d)); else k.Quad(rock, d, c, b, a, U(d), U(c), U(b), U(a)); }
            // You can't walk into the hill, all the way round: strips from the road's side out to where it runs into the ground.
            foreach (int e in new[] { -1, 1 }) for (int i = -11; i < 11; i++)
            {
                float ax = tx + i * D, bx = ax + D, from = bx > x0 && ax < x1 ? Half : cut, far = 0; for (float d = from; d < 34; d += 0.5f) if (Hill((ax + bx) / 2, CoastZ + e * d) > 0.6f) far = d;
                if (far > from) Solids.Add(Rect.MinMaxRect(ax, CoastZ + (e > 0 ? from : -far), bx, CoastZ + (e > 0 ? far : -from)));
            }
            Roofs.Add((Rect.MinMaxRect(x0, CoastZ - 18, x1, CoastZ - Half - 1), 7)); Roofs.Add((Rect.MinMaxRect(x0, CoastZ + Half + 1, x1, CoastZ + 18), 7));
            var lamp = Pt("#F6EBCB", 0.6f); var glow = Shapes.Glow(Shapes.Hex("#FFE7B0")); for (float x = x0 + 2.2f; x < x1; x += 4.5f) foreach (int e in new[] { -1, 1 }) { var c = V(x, Spring + 3.6f, CoastZ + e * 4.6f); k.Box(Pt("#4B4F55", 0.4f), c + V(0, 0.09f, 0), V(1.3f, 0.12f, 0.4f), 0, 0.5f, true, true); k.Box(glow, c, V(1.2f, 0.07f, 0.3f), 0, 0.5f, true, true); }
            CloseFronts(fronts, k, "Rock tunnel");
        }

        /// The bridge over the river mouth: two steel arches over a stone-footed deck.
        void CoastBridge()
        {
            var k = new Kit { Chart = true }; var fronts = OpenFronts(Rect.MinMaxRect(RiverW, CoastZ - 9, RiverE, CoastZ + 9)); const float Half = 4.5f + Sidewalk; float x0 = RiverW - 1, x1 = RiverE + 1, len = x1 - x0, mx = (x0 + x1) / 2; var con = Sf("concrete", "#CFC8BA"); var steel = Pt("#E9E4D6", 0.45f); var green = Pt("#3F7F78", 0.45f); var cable = Pt("#8F989E", 0.6f); var stone = Sf("ashlar", "#B3A48A");
            k.Box(con, V(mx, -0.62f, CoastZ), V(len, 1.16f, Half * 2 + 0.8f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { float z = CoastZ + e * (Half + 0.25f); k.Box(con, V(mx, 0.25f, z), V(len, 0.5f, 0.3f), 0, 0.5f, true, true); for (float x = x0; x <= x1; x += 3) k.Box(steel, V(x, 0.85f, z), V(0.1f, 0.75f, 0.1f)); foreach (float y in new[] { 0.7f, 0.95f, 1.2f }) k.Tube(steel, V(x0, y, z), V(x1, y, z), y > 1.1f ? 0.05f : 0.028f, 6, false); Solids.Add(Rect.MinMaxRect(x0, z - 0.2f, x1, z + 0.2f)); k.Box(green, V(mx, -0.7f, CoastZ + e * (Half + 1.1f)), V(len, 1.3f, 0.5f), 0, 0.5f, true, true); }
            for (float x = RiverW + 20; x < RiverE - 10; x += 30) { k.Box(stone, V(x, RiverY - 0.8f, CoastZ), V(3.4f, 3.4f, 13.4f)); k.Box(con, V(x, RiverY + 0.95f, CoastZ), V(3.9f, 0.35f, 14)); foreach (int e in new[] { -1, 1 }) k.Cyl(stone, V(x, RiverY - 2.5f, CoastZ + e * 6.7f), 1.7f, 3.4f, 14); }
            const int N = 30; Vector3 A(int i, float z, float drop = 0) { float t = i / (float)N; return V(Mathf.Lerp(RiverW, RiverE, t), 14 * 4 * t * (1 - t) - 0.4f - drop, z); } foreach (int e in new[] { -1, 1 }) { float z = CoastZ + e * (Half + 1.1f); for (int i = 0; i < N; i++) { Vector3 a = A(i, z), b = A(i + 1, z), m = (a + b) / 2; k.Box(steel, m, V(0.7f, 1.0f, (b - a).magnitude + 0.12f), Quaternion.LookRotation(b - a), Vector2.one * 0.5f, true, true); foreach (int g in new[] { -1, 1 }) k.Box(green, m, V(0.9f, 0.1f, (b - a).magnitude + 0.12f), Quaternion.LookRotation(b - a) * Quaternion.identity, Vector2.one * 0.5f, true, true); if (i > 1 && i < N - 1 && i % 2 == 0) k.Tube(cable, a, V(a.x, -0.1f, z), 0.045f, 6, false); } foreach (int g in new[] { 0, N }) { var f = A(g, z); k.Box(stone, V(f.x, 0.2f, z), V(3.2f, 3.4f, 1.9f)); k.Box(con, V(f.x, 2.0f, z), V(3.5f, 0.3f, 2.2f)); k.Dome(con, V(f.x, 2.15f, z), 0.7f, 0.6f, 14, 4); } }
            for (int i = 7; i <= N - 7; i += 2) { k.Tube(steel, A(i, CoastZ - Half - 1.1f), A(i, CoastZ + Half + 1.1f), 0.16f, 8); if (i < N - 7) { k.Tube(steel, A(i, CoastZ - Half - 1.1f), A(i + 2, CoastZ + Half + 1.1f), 0.08f, 6); k.Tube(steel, A(i, CoastZ + Half + 1.1f), A(i + 2, CoastZ - Half - 1.1f), 0.08f, 6); } }
            fronts.Details.Add(d => { for (int i = 0; i < 9; i++) Gull(d, V(RiverW + 9 + i * 13, 1.25f, CoastZ + (i % 2 == 0 ? 1 : -1) * (Half + 0.25f)), i * 80); }); CloseFronts(fronts, k, "Coast bridge"); Map.Add((Rect.MinMaxRect(RiverW, CoastZ - 6, RiverE, CoastZ + 6), Shapes.Hex("#E8E2D6"), 3));
        }

        /// A place to pull over: stone wall, coin telescopes, benches, a painted board of what you see.
        void Lookout(float x)
        {
            var k = new Kit { Chart = true }; var r = new Rect(x - 12, CoastZ - 15, 24, 9); var fronts = OpenFronts(r); k.Ground(Sf("asphalt", "#5A5B5E"), r, 0.03f); Map.Add((r, MapLot, 2)); var line = Pt("#F1EFE8", 0.2f); for (int i = 0; i < 7; i++) k.Box(line, V(x - 9.6f + i * 3.2f, 0.034f, CoastZ - 11.6f), V(0.1f, 0.01f, 5)); var wall = Sf("ashlar", "#B3A48A"); k.Box(wall, V(x, 0.4f, r.yMin - 1.9f), V(24, 0.8f, 0.5f)); k.Box(Sf("concrete", "#CFC8BA"), V(x, 0.84f, r.yMin - 1.9f), V(24.3f, 0.1f, 0.7f), 0, 0.5f, true, true); k.Ground(Sf("slabs", "#CFC6B4"), Rect.MinMaxRect(x - 12, r.yMin - 1.7f, x + 12, r.yMin), 0.05f); Solids.Add(new Rect(x - 12, r.yMin - 2.15f, 24, 0.5f));
            var wood = Sf("timber", "#7A5C42"); var at = V(x - 8.5f, 0, r.yMin - 1.0f); foreach (int e in new[] { -1, 1 }) k.Tube(wood, at + V(e * 1.6f, 0, 0), at + V(e * 1.6f, 3.0f, 0), 0.13f, 8); k.Box(Sf("boards", "#2F6E4F"), at + V(0, 2.3f, 0), V(3.0f, 1.0f, 0.12f), 0, 0.5f, true, true);
            fronts.Details.Add(d => { var n = PenAt(d, V(0, 0, 0)); Bench(n, x - 2.5f, r.yMin - 0.7f, 0); Bench(n, x + 2.0f, r.yMin - 0.7f, 0); foreach (float o in new[] { 5.5f, 9.0f }) { var c = V(x + o, 0.05f, r.yMin - 1.2f); var st = Pt("#5F8A8F", 0.6f); d.Cyl(st, c, 0.2f, 0.1f, 12); d.Cyl(st, c, 0.07f, 1.15f, 9); d.Tube(st, c + V(0, 1.32f, 0.2f), c + V(0, 1.27f, -0.25f), 0.15f, 12, true, 0.11f); foreach (int e in new[] { -1, 1 }) d.Tube(Pt("#23282D", 0.6f), c + V(e * 0.06f, 1.34f, 0.2f), c + V(e * 0.06f, 1.35f, 0.28f), 0.04f, 8); d.Box(Pt("#C9A84A", 0.6f), c + V(0.12f, 1.1f, 0.05f), V(0.09f, 0.16f, 0.09f)); } });
            var go = CloseFronts(fronts, k, "Lookout"); Letters(go.transform, at + V(0, 2.3f, 0.07f), "SCENIC VIEW", Color.white, 2.7f, 0.55f, 180);
        }
    }
}
