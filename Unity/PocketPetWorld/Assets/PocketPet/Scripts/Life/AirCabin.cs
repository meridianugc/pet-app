using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The cabin of a real plane, inside its own body: real windows with the world outside, seats you can walk to and sit in,
    /// galleys, bathrooms with a door that opens, a stair to the upper deck on the big one. Made only for the plane you're in.
    public class AirCabin
    {
        /// Where you can walk, in the plane's own space: a strip from z0 to z1 whose floor goes from Y0 to Y1.
        public struct Strip { public float X0, X1, Z0, Z1, Y0, Y1; public float Y(float z) => Mathf.Lerp(Y0, Y1, Mathf.InverseLerp(Z0, Z1, z)); }
        /// Something to do: a seat, the way out, the flight deck, the galley, a bathroom, a bar, a bed.
        public class Spot { public string Kind, Say; public Vector3 At, Look; public float Near = 0.75f, Yaw; }
        /// A door that folds or slides away as you come up to it.
        public class Door { public Transform T; public Vector3 At, Shut, Slide; public float Turn, Open; }

        public Transform T; public readonly List<Strip> Strips = new List<Strip>(); public readonly List<Spot> Spots = new List<Spot>(); public readonly List<Door> Doors = new List<Door>();
        public Vector3 Start; public float StartYaw, Tall = 1.62f; public int Seats; public bool CanWalk => Strips.Count > 0;

        /// The floor here, on the level you're on already; false where you can't stand.
        public bool Floor(float x, float z, float from, out float y)
        {
            y = from; float best = 0.45f; bool found = false;
            foreach (var s in Strips) { if (x < s.X0 || x > s.X1 || z < s.Z0 || z > s.Z1) continue; float h = s.Y(z), off = Mathf.Abs(h - from); if (off < best) { best = off; y = h; found = true; } }
            return found;
        }

        /// One step: along the wall when the way ahead is blocked. Out of a tight spot you're drawn to the middle of the aisle.
        public Vector3 Step(Vector3 at, Vector3 by)
        {
            for (int part = 0; part < 4; part++)
            {
                var d = by / 4; if (Floor(at.x + d.x, at.z + d.z, at.y, out float y)) { at = new Vector3(at.x + d.x, y, at.z + d.z); continue; }
                if (Mathf.Abs(d.z) > 1e-5f && Floor(at.x, at.z + d.z, at.y, out y)) { at = new Vector3(at.x, y, at.z + d.z); continue; }
                if (Mathf.Abs(d.x) > 1e-5f && Floor(at.x + d.x, at.z, at.y, out y)) { at = new Vector3(at.x + d.x, y, at.z); continue; }
                // Beside a strip that goes on: slide over to it.
                if (Mathf.Abs(d.z) > Mathf.Abs(d.x) * 0.6f) foreach (int s in new[] { -1, 1 }) for (float off = 0.05f; off < 0.5f; off += 0.05f) if (Floor(at.x + s * off, at.z + d.z, at.y, out _) && Floor(at.x + s * 0.02f, at.z, at.y, out y)) { at = new Vector3(at.x + s * 0.02f, y, at.z); off = 9; }
            }
            return at;
        }

        public void Tick(float dt, Vector3 me)
        {
            foreach (var d in Doors)
            {
                var flat = me - d.At; bool near = Mathf.Abs(flat.y) < 1.2f && new Vector2(flat.x, flat.z).magnitude < 1.05f; d.Open = Mathf.MoveTowards(d.Open, near ? 1 : 0, dt * 2.6f); float t = Mathf.SmoothStep(0, 1, d.Open);
                d.T.localPosition = d.Shut + d.Slide * t; if (d.Turn != 0) d.T.localRotation = Quaternion.Euler(0, d.Turn * t, 0);
            }
        }

        /// The nearest thing to do from here, a little happier with what you're looking at.
        public Spot Best(Vector3 me, Vector3 look)
        {
            Spot best = null; float low = 9; look.y = 0; look.Normalize();
            foreach (var s in Spots) { var to = s.At - me; if (Mathf.Abs(to.y) > 1) continue; to.y = 0; float far = to.magnitude; if (far > s.Near) continue; float mark = far - 0.45f * Vector3.Dot(to.normalized, look) + (s.Kind == "seat" ? 0.25f : 0); if (mark < low) { low = mark; best = s; } }
            return best;
        }
    }

    public partial class Airframe
    {
        // ---------- The cabin ----------

        public float CabinFloor => S.Floor;
        /// Where the wall behind the pilots stands.
        public float BackD { get { if (S.Bubble) return S.EyeD + 0.36f; float d = GlassD(0.94f); if (S.Upper <= 0) foreach (float o in S.Doors) if (o > d * 0.7f && o - DoorHalf - 0.10f < d) d = Mathf.Max(o - DoorHalf - 0.10f, GlassD(0.78f)); return d; } }
        /// The upper deck's floor on the one that has it.
        float DeckTwo => Eye.y - 1.22f * Room.y;
        const float Lining = 0.085f;

        /// Half the width inside at this height.
        float InsideAt(float d, float y)
        {
            Section(d, out float top, out float low, out float half); float inset = S.U < 0.55f ? 0.05f : Lining, mid = (top + low) / 2, b = (top - low) / 2 - inset, c = Mathf.Clamp((y - mid) / b, -1, 1), x = (half - inset) * Mathf.Sqrt(Mathf.Max(0, 1 - c * c));
            if (S.Upper > 0 && c > 0) x *= 1 - 0.30f * c * c * Mathf.Clamp01(((top - low) / S.Tall - 0.98f) / S.Upper); return x;
        }

        class CabinWork
        {
            public Kit K, Lit; public AirCabin C; public Transform T; public float F, Ceil; public System.Random R = new System.Random(7); public List<float> Last = new List<float>();
            public Material Wall, Shade, Ceiling, Bin, Floor, Hard, Seat, Seat2, Head, Trim, Metal, Black, Screen, Glow, Warm, Wood, Leather, Pale, Red, Green, White, Glass, Cushion, Gold;
        }

        /// Everything behind the pilots. The seats and the carpet are in the airline's own colors.
        public AirCabin Cabin(Transform on)
        {
            var w = new CabinWork { C = new AirCabin(), T = new GameObject("Cabin").transform }; w.T.SetParent(on, false); w.C.T = w.T; w.K = new Kit { Chart = true }; w.Lit = new Kit { Chart = true }; w.F = CabinFloor;
            Material M(string hex, float smooth) => Shapes.Mat(Shapes.Hex(hex), smooth); Material Tint(Color c, float light, float smooth) { c = Color.Lerp(c, light < 0 ? Color.black : Color.white, Mathf.Abs(light)); return Shapes.Mat(new Color(Mathf.Round(c.r * 32) / 32, Mathf.Round(c.g * 32) / 32, Mathf.Round(c.b * 32) / 32), smooth); }
            Color brand = Shapes.Hex(paint.Tail), second = Shapes.Hex(paint.Stripe); bool fancy = S.Power == AirSpec.Drive.Tail && S.Id != "crj7" || S.Id is "kingair" or "pc12", living = S.Id is "g650" or "cl650" or "f8x";
            w.Wall = M(fancy ? "#EFE8DA" : "#E9EAEC", 0.35f); w.Shade = M(fancy ? "#D9CDB8" : "#CFD2D6", 0.3f); w.Ceiling = M("#F4F4F2", 0.3f); w.Bin = M("#F1F2F4", 0.55f); w.Hard = M("#8C9198", 0.35f); w.Metal = M("#B9BEC4", 0.75f); w.Black = M("#1B1D21", 0.35f); w.Pale = M("#DADDE1", 0.4f); w.White = M("#F7F7F5", 0.6f); w.Red = M("#B3261E", 0.4f); w.Green = Shapes.Glow(Shapes.Hex("#3DDC97")); w.Screen = Shapes.Glow(Shapes.Hex("#2A5C8C")); w.Glow = Shapes.Glow(new Color(1.15f, 1.12f, 1.04f)); w.Warm = Shapes.Glow(new Color(1.2f, 0.98f, 0.70f));
            if (S.Fit != null && S.Fit.Has(AirFit.Mood)) { w.Glow = Shapes.Glow(new Color(0.62f, 0.42f, 1.5f)); w.Trim = Shapes.Glow(new Color(0.20f, 0.55f, 1.25f)); } w.Glass = M("#9FB7C4", 0.92f); w.Gold = M("#B99658", 0.8f); w.Wood = M("#5B3A22", 0.78f); w.Leather = M("#D8C6A6", 0.45f); w.Cushion = M("#8D6B4A", 0.3f);
            w.Seat = fancy || S.U < 0.55f ? S.U < 0.36f ? M("#4A4038", 0.4f) : w.Leather : Tint(brand, -0.18f, 0.18f); w.Seat2 = Tint(brand, -0.42f, 0.4f); w.Head = fancy ? M("#EFE4CC", 0.4f) : M("#ECE7DC", 0.2f); w.Trim = Tint(second, 0, 0.45f); w.Floor = Look.Carpet(fancy ? "#7A6A55" : S.U < 0.36f ? "#3A3A3C" : "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Color.Lerp(brand, Color.gray, 0.45f), Color.black, 0.35f)));
            w.Ceil = Mathf.Min(S.U < 0.55f ? 9 : S.Half > 2.5f ? 2.36f : 2.14f, S.Belly + S.Tall - Lining - w.F - 0.03f);
            w.C.Tall = Mathf.Min(1.64f, w.Ceil - 0.17f); if (S.U < 0.55f) w.C.Tall = Mathf.Min(1.64f, S.Belly + S.Tall - 0.05f - w.F - 0.14f);
            if (S.Upper > 0) Jumbo(w); else if (S.U >= 0.55f && !living) Liner(w); else if (living) LongJet(w); else if (S.U >= 0.36f && !S.Bubble) SmallCabin(w); else BackSeats(w);
            w.K.Build(w.T, "Cabin", true); w.Lit.Build(w.T, "Cabin lights", false);
            foreach (var r in w.T.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return w.C;
        }

        // ---------- Walls, floor, ceiling ----------

        /// A sheet facing the way you say.
        static void Soft(Kit k, Vector3[,] g, Vector3 toward, System.Func<int, int, Material> pick)
        {
            int n = g.GetLength(0), m = g.GetLength(1), a = n / 2, b = m / 2; if (a >= n - 1) a = n - 2; if (b >= m - 1) b = m - 2;
            if (Vector3.Dot(Vector3.Cross(g[a, b + 1] - g[a, b], g[a + 1, b] - g[a, b]), toward) >= 0) { k.Sheet(g, pick); return; }
            var f = new Vector3[n, m]; for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) f[i, j] = g[i, m - 1 - j]; k.Sheet(f, (i, j) => pick(i, m - 2 - j));
        }

        /// A flat four-sided piece seen from the side you say.
        static void Pane4(Kit k, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 toward, float uv = 0.5f)
        {
            float w = (d - a).magnitude * uv, h = (b - a).magnitude * uv; Vector2 u0 = Vector2.zero, u1 = new Vector2(0, h), u2 = new Vector2(w, h), u3 = new Vector2(w, 0);
            if (Vector3.Dot(Vector3.Cross(b - a, d - a) + Vector3.Cross(d - c, b - c), toward) >= 0) k.Quad(m, a, b, c, d, u0, u1, u2, u3); else k.Quad(m, d, c, b, a, u3, u2, u1, u0);
        }

        /// The lining along a stretch of cabin: carpet, side walls with their windows, and either lockers over the seats or a plain arch.
        void Shell(CabinWork w, float d0, float d1, bool bins, bool windows = true, float locker = 0.62f, float well = 0)
        {
            if (Airline.Freight(S) || S.Id == "dc3") bins = false; float F = w.F, wl = S.Mid + S.WinLow - F, wh = S.Mid + S.WinTop - F, C = w.Ceil; bool small = S.U < 0.55f; locker = Mathf.Clamp(InsideAt((d0 + d1) / 2, F + C - 0.35f) - 0.66f, 0.20f, locker);
            // Rows at the edges of the window cells, so the holes line up with the ones in the skin.
            var rows = new List<float> { d0 }; for (float d = S.WindowsFrom; d < S.WindowsTo + 0.01f; d += S.Pitch) if (d > d0 + 0.02f && d < d1 - 0.02f) rows.Add(d); if (rows[rows.Count - 1] < d1 - 0.9f || rows.Count == 1) { float last = rows[rows.Count - 1]; int n = Mathf.CeilToInt((d1 - last) / 0.8f); for (int i = 1; i < n; i++) rows.Add(Mathf.Lerp(last, d1, i / (float)n)); } rows.Add(d1); if (rows[1] - rows[0] > 1.0f) { int n = Mathf.CeilToInt((rows[1] - rows[0]) / 0.8f); float a = rows[0], b = rows[1]; for (int i = 1; i < n; i++) rows.Insert(i, Mathf.Lerp(a, b, i / (float)n)); }
            float doorA = S.Entry - DoorHalf, doorB = S.Entry + DoorHalf, open = 0; if (ajar && S.Entry > d0 && S.Entry < d1) { open = WayTall(w); rows.RemoveAll(q => q > doorA - 0.05f && q < doorB + 0.05f && q > d0 && q < d1); foreach (float cut in new[] { doorA, doorB }) if (cut > d0 && cut < d1) rows.Add(cut); rows.Sort(); }
            // Up the side: height over the floor, and how far in from the wall.
            var ys = new List<(float y, float x)> { (0, 0), (0.10f, 0), (Mathf.Min(0.42f, wl * 0.55f), 0), (wl, 0), (wh, 0) }; int belt = 3;
            if (small) { float top = S.Belly + S.Tall - 0.05f - F; for (int i = 1; i <= 5; i++) ys.Add((Mathf.Lerp(wh, top, Mathf.Sin(i / 5f * Mathf.PI / 2)), 0)); }
            else if (bins) { float under = Mathf.Max(wh + 0.10f, C - 0.60f); ys.Add((under - 0.03f, 0)); ys.Add((under, 0.05f)); ys.Add((under + 0.02f, locker * 0.86f)); ys.Add((under + 0.07f, locker * 0.97f)); ys.Add((under + 0.18f, locker)); ys.Add((under + 0.32f, locker * 0.96f)); ys.Add((under + 0.42f, locker * 0.86f)); ys.Add((C - 0.05f, locker * 0.80f)); ys.Add((C - 0.03f, -1)); ys.Add((C, 9)); }
            else { ys.Add((Mathf.Lerp(wh, C, 0.45f), 0)); ys.Add((C - 0.12f, 0)); ys.Add((C - 0.03f, 0.12f)); ys.Add((C - 0.01f, -1)); ys.Add((C, 9)); }
            int m = ys.Count; float X(float d, int j) { var (y, x) = ys[j]; float side = InsideAt(d, F + (small ? y : Mathf.Max(y, 0.40f))); if (x == 9) return well; if (x < 0) { float edge = InsideAt(d, F + C - 0.05f) - (bins ? locker * 0.80f : 0.12f); return Mathf.Max(0, Mathf.Min(edge, InsideAt(d, F + C - 0.04f))) * 0.55f; } if (small && j == m - 1) return 0; return Mathf.Max(0, side - x); }
            foreach (int s in new[] { -1, 1 })
            {
                var g = new Vector3[rows.Count, m]; for (int i = 0; i < rows.Count; i++) for (int j = 0; j < m; j++) g[i, j] = V(s * X(rows[i], j), F + ys[j].y, S.Z(rows[i]));
                bool Cell(int i) { if (!windows) return false; float mid = (rows[i] + rows[i + 1]) / 2; if (rows[i + 1] - rows[i] < S.Pitch * 0.97f || mid < S.WindowsFrom || mid > S.WindowsTo) return false; foreach (float o in S.Doors) if (Mathf.Abs(mid - o) < DoorHalf + S.Pitch * 0.83f) return false; return true; }
                bool Gone(int i, int j) => open > 0 && s < 0 && (rows[i] + rows[i + 1]) / 2 > doorA && (rows[i] + rows[i + 1]) / 2 < doorB && ys[j].y < open - 0.001f;
                if (open > 0 && s < 0) for (int i = 0; i + 1 < rows.Count; i++) for (int j = 0; j + 1 < m; j++) if (Gone(i, j) && ys[j + 1].y > open) { float t = (open - ys[j].y) / (ys[j + 1].y - ys[j].y); Pane4(w.K, w.Wall, Vector3.Lerp(g[i, j], g[i, j + 1], t), g[i, j + 1], g[i + 1, j + 1], Vector3.Lerp(g[i + 1, j], g[i + 1, j + 1], t), V(1, 0.05f, 0)); }
                Soft(w.K, g, V(-s, 0.05f, 0), (i, j) => Gone(i, j) ? null : j == belt && Cell(i) ? null : j < 2 ? w.Shade : bins && !small && j >= 6 && j < 13 ? w.Bin : j > belt + 1 ? w.Ceiling : w.Wall);
                for (int i = 0; i + 1 < rows.Count; i++) if (Cell(i)) Window(w, g[i, belt], g[i, belt + 1], g[i + 1, belt + 1], g[i + 1, belt], (rows[i] + rows[i + 1]) / 2, s);
                // The rail along the wall in the airline's color; the seams between lockers, with their catches; the lamps and air over each row.
                if (small) continue; for (int i = 0; i + 1 < rows.Count; i++) { Vector3 a = V(s * (InsideAt(rows[i], F + 0.44f) - 0.012f), F + 0.44f, S.Z(rows[i])), b = V(s * (InsideAt(rows[i + 1], F + 0.44f) - 0.012f), F + 0.44f, S.Z(rows[i + 1])); w.K.Tube(w.Trim, a, b, 0.012f, 5, false); }
                if (!bins) continue; foreach (float d in new[] { d0 + 0.01f, d1 - 0.01f }) { float far = InsideAt(d, F + ys[6].y) + 0.02f, near = InsideAt(d, F + ys[9].y) - locker * 0.98f; Across(w, w.Bin, d, s > 0 ? near : -far, s > 0 ? far : -near, F + ys[6].y, C - ys[6].y, 9, 9, 1.95f, 0.02f); if (s > 0) Across(w, w.Ceiling, d, -near, near, F + C - 0.07f, 0.09f, 9, 9, 1.95f, 0.02f); }
                float lo = ys[8].y, hi = ys[11].y; for (float d = d0 + 1.05f; d < d1 - 0.3f; d += 1.05f) { float x = InsideAt(d, F + ys[9].y) - locker; for (int j = 8; j < 12; j++) { Vector3 a = V(s * (X(d, j) - 0.004f), F + ys[j].y, S.Z(d)), b = V(s * (X(d, j + 1) - 0.004f), F + ys[j + 1].y, S.Z(d)); w.K.Tube(w.Shade, a, b, 0.003f, 4, false); } w.K.Box(w.Metal, V(s * (X(d + 0.52f, 8) - 0.004f), F + lo + 0.035f, S.Z(d + 0.52f)), V(0.02f, 0.03f, 0.10f), 0, 0.5f, true, true); }
                for (float d = d0 + 0.55f; d < d1 - 0.2f; d += 0.8f) { float x = InsideAt(d, F + ys[7].y) - locker * 0.45f, y = F + ys[6].y + 0.004f; w.K.Box(w.Pale, V(s * x, y, S.Z(d)), V(0.34f, 0.018f, 0.16f), 0, 0.5f, false, true); foreach (int e in new[] { -1, 0, 1 }) { w.Lit.Box(w.Warm, V(s * x + e * 0.09f, y - 0.010f, S.Z(d) + 0.035f), V(0.028f, 0.004f, 0.028f), 0, 0.5f, false, true); w.K.Tube(w.Hard, V(s * x + e * 0.09f, y - 0.006f, S.Z(d) - 0.035f), V(s * x + e * 0.09f, y - 0.022f, S.Z(d) - 0.035f), 0.014f, 8); } }
            }
            // Carpet, and light washing the ceiling from over the lockers (or a strip along the middle).
            for (int i = 0; i + 1 < rows.Count; i++) { float a = InsideAt(rows[i], F + (small ? 0 : 0.4f)) + 0.02f, b = InsideAt(rows[i + 1], F + (small ? 0 : 0.4f)) + 0.02f; Pane4(w.K, w.Floor, V(-a, F, S.Z(rows[i])), V(a, F, S.Z(rows[i])), V(b, F, S.Z(rows[i + 1])), V(-b, F, S.Z(rows[i + 1])), Vector3.up); }
            if (small) { foreach (int s in new[] { -1, 1 }) for (float d = d0 + 0.35f; d < d1 - 0.2f; d += 0.7f) { float y = F + ys[7].y, x = InsideAt(d, y) - 0.01f; w.Lit.Tube(w.Warm, V(s * x, y, S.Z(d)), V(s * (x - 0.012f), y - 0.012f, S.Z(d)), 0.028f, 10); } return; }
            foreach (int s in new[] { -1, 1 }) for (float d = d0; d < d1 - 0.05f; d += 1.2f) { float e = Mathf.Min(d + 1.16f, d1), x0 = InsideAt(d, F + C - 0.05f) - (bins ? locker * 0.80f : 0.14f) - 0.02f, x1 = InsideAt(e, F + C - 0.05f) - (bins ? locker * 0.80f : 0.14f) - 0.02f; if (x0 < 0.05f || x1 < 0.05f) continue; w.Lit.Tube(w.Glow, V(s * x0, F + C - 0.055f, S.Z(d)), V(s * x1, F + C - 0.055f, S.Z(e)), 0.022f, 6, false); }
        }

        /// A window from inside: a rounded hole with a sleeve out to the skin, and a shade somebody has pulled down a little.
        void Window(CabinWork w, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float at, int s)
        {
            // a low front, b high front, c high back, d low back.
            Vector3 P(float u, float v) => Vector3.Lerp(Vector3.Lerp(a, b, v), Vector3.Lerp(d, c, v), u); const int N = 16; var o = Vector2.zero; var toward = V(-s, 0, 0); var outward = V(s * (S.U < 0.55f ? 0.050f : Lining + 0.005f), 0, 0); float Soft1(float q) => Mathf.Sign(q) * Mathf.Pow(Mathf.Abs(q), S.RoundWindows ? 1 : 0.62f);
            Vector2 Rim(int i) { i = (i % N + N) % N; int q = i / 4; float t = i % 4 / 4f; return q == 0 ? new Vector2(t, 0) : q == 1 ? new Vector2(1, t) : q == 2 ? new Vector2(1 - t, 1) : new Vector2(0, 1 - t); }
            Vector2 Hole(int i, float grow) { var e = Rim(i) * 2 - Vector2.one; e.Normalize(); return new Vector2(0.5f + Soft1(e.x) * S.WinWide * grow, 0.5f + Soft1(e.y) * S.WinTall * grow); }
            for (int i = 0; i < N; i++)
            {
                Vector2 r0 = Rim(i), r1 = Rim(i + 1), h0 = Hole(i, 1.06f), h1 = Hole(i + 1, 1.06f), q0 = Hole(i, 0.86f), q1 = Hole(i + 1, 0.86f); Vector3 f0 = P(r0.x, r0.y), f1 = P(r1.x, r1.y), e0 = P(h0.x, h0.y), e1 = P(h1.x, h1.y), p0 = P(q0.x, q0.y) + outward, p1 = P(q1.x, q1.y) + outward;
                Pane4(w.K, w.Wall, f0, f1, e1, e0, toward); Pane4(w.K, w.Pale, e0, e1, p1, p0, P(0.5f, 0.5f) - (e0 + e1) / 2);
            }
            float down = w.R.Next(5) switch { 0 => 0.42f, 1 => 0.2f, _ => 0.05f }; float top = 0.5f + S.WinTall * 1.02f, low = top - S.WinTall * 2 * down, wide = S.WinWide * 0.98f; var off = outward * 0.35f; Pane4(w.K, w.White, P(0.5f - wide, low) + off, P(0.5f - wide, top) + off, P(0.5f + wide, top) + off, P(0.5f + wide, low) + off, toward); var g0 = P(0.5f - wide * 0.4f, low) + off * 0.9f; var g1 = P(0.5f + wide * 0.4f, low) + off * 0.9f; w.K.Tube(w.Shade, g0, g1, 0.006f, 5, false);
        }

        /// A wall across the cabin, cut to the shape of the body, from x0 to x1, with a doorway in it if you like. Seen from both sides.
        void Across(CabinWork w, Material m, float d, float x0, float x1, float f = -1, float ceil = -1, float gap0 = 9, float gap1 = 9, float gapTop = 1.95f, float thick = 0.05f)
        {
            if (f < 0) f = w.F; if (ceil < 0) ceil = S.U < 0.55f ? S.Belly + S.Tall - 0.05f - f : w.Ceil; const float step = 0.16f; var cuts = new List<float>(); for (float x = x0; x < x1 - 0.001f; x += step) cuts.Add(x); cuts.Add(x1); if (gap0 < 9) { cuts.Add(gap0); cuts.Add(gap1); cuts.Sort(); }
            Section(d, out float top, out float low, out float half); float mid = (top + low) / 2, b = (top - low) / 2 - 0.05f, a = half - 0.05f; float Up(float x) { float q = Mathf.Abs(x) / a; return q >= 1 ? mid : mid + b * Mathf.Sqrt(1 - q * q); } float Dn(float x) { if (S.U >= 0.55f) return -9; float q = Mathf.Abs(x) / a; return q >= 1 ? mid : mid - b * Mathf.Sqrt(1 - q * q); }
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                float a0 = cuts[i], a1 = cuts[i + 1]; if (a1 - a0 < 0.004f) continue; bool open = (a0 + a1) / 2 > gap0 && (a0 + a1) / 2 < gap1; float l0 = Mathf.Max(f, Dn(a0)), l1 = Mathf.Max(f, Dn(a1)), h0 = Mathf.Min(f + ceil, Up(a0)), h1 = Mathf.Min(f + ceil, Up(a1)); if (open) l0 = l1 = f + gapTop; if (h0 <= l0 && h1 <= l1) continue; h0 = Mathf.Max(h0, l0); h1 = Mathf.Max(h1, l1);
                foreach (int s in new[] { -1, 1 }) { float z = S.Z(d) + s * thick / 2; Pane4(w.K, m, V(a0, l0, z), V(a0, h0, z), V(a1, h1, z), V(a1, l1, z), V(0, 0, s)); } if (open) Pane4(w.K, w.Metal, V(a0, l0, S.Z(d) - thick / 2), V(a1, l1, S.Z(d) - thick / 2), V(a1, l1, S.Z(d) + thick / 2), V(a0, l0, S.Z(d) + thick / 2), Vector3.down);
            }
            if (gap0 < 9) foreach (float x in new[] { gap0, gap1 }) { w.K.Box(w.Metal, V(x, f + gapTop / 2, S.Z(d)), V(0.035f, gapTop, thick + 0.02f), 0, 0.5f, false); }
        }

        /// The door you came in by, from inside: its padded panel, the big handle, the slide pack, the little window, and an exit sign over it.
        float WayTall(CabinWork w) => Mathf.Min(DoorTop + 0.02f - w.F, w.Ceil - 0.12f);
        void Way(CabinWork w, float d, int s, bool out1)
        {
            if (ajar && s < 0 && d == S.Entry) { OpenWay(w, d, out1); return; }
            float F = w.F, tall = Mathf.Min(DoorTop + 0.02f - F, w.Ceil - 0.12f), dh = DoorHalf, x0 = InsideAt(d, F + tall * 0.55f); var k = w.K; int n = 6; var g = new Vector3[2, n + 1]; for (int j = 0; j <= n; j++) for (int i = 0; i < 2; i++) { float dd = d + (i == 0 ? -dh : dh), y = tall * j / n; g[i, j] = V(s * (InsideAt(dd, F + y) - 0.035f), F + y + 0.01f, S.Z(dd)); }
            Soft(k, g, V(-s, 0, 0), (i, j) => j == 0 ? w.Hard : w.Pale); foreach (int e in new[] { -1, 1 }) for (int j = 0; j < n; j++) k.Tube(w.Metal, g[e < 0 ? 0 : 1, j], g[e < 0 ? 0 : 1, j + 1], 0.018f, 6, false); k.Tube(w.Metal, g[0, n], g[1, n], 0.018f, 6, false);
            float xs = InsideAt(d, F + 0.36f) - 0.07f; if (S.U >= 0.55f) k.Box(w.Shade, V(s * xs, F + 0.36f, S.Z(d)), V(0.16f, 0.42f, dh * 1.5f), 0, 0.5f, true, true); k.Tube(w.Hard, V(s * (x0 - 0.04f), F + tall * 0.55f, S.Z(d)), V(s * (x0 - 0.10f), F + tall * 0.55f, S.Z(d)), 0.05f, 12); k.Tube(w.Red, V(s * (x0 - 0.09f), F + tall * 0.55f, S.Z(d)), V(s * (x0 - 0.09f), F + tall * 0.55f + 0.05f, S.Z(d) + 0.24f), 0.018f, 8);
            w.Lit.Box(w.Green, V(s * (InsideAt(d, F + tall + 0.08f) - 0.10f), F + tall + 0.07f, S.Z(d)), V(0.03f, 0.10f, 0.30f), 0, 0.5f, true, true);
            if (out1) { w.C.Spots.Add(new AirCabin.Spot { Kind = "out", Say = "Get off", At = V(s * Mathf.Max(0.1f, x0 - 0.45f), F, S.Z(d)), Near = Mathf.Max(0.8f, x0 - 0.1f), Yaw = s * 90 }); w.C.Start = V(s * Mathf.Max(0, x0 - 0.75f), F, S.Z(d)); w.C.StartYaw = -s * 90; }
        }

        /// The same door standing open: a metal frame through the wall to the skin, a sill to step over, and the sign.
        void OpenWay(CabinWork w, float d, bool out1)
        {
            float F = w.F, tall = WayTall(w), dh = DoorHalf, x0 = InsideAt(d, F + tall * 0.55f); const int n = 6; Vector3 In(int e, int j) { float dd = d + e * dh, y = tall * j / n; return V(-(InsideAt(dd, F + y) - 0.03f), F + y, S.Z(dd)); } Vector3 Outer(int e, int j) => In(e, j) + V(-(Lining + 0.10f), 0, 0);
            foreach (int e in new[] { -1, 1 }) for (int j = 0; j < n; j++) { Pane4(w.K, w.Hard, In(e, j), In(e, j + 1), Outer(e, j + 1), Outer(e, j), V(0, 0, e)); w.K.Tube(w.Metal, In(e, j), In(e, j + 1), 0.022f, 6, false); }
            Pane4(w.K, w.Hard, In(-1, n), In(1, n), Outer(1, n), Outer(-1, n), Vector3.down); w.K.Tube(w.Metal, In(-1, n), In(1, n), 0.022f, 6, false); Pane4(w.K, w.Metal, In(-1, 0) + V(0.05f, 0.012f, 0), In(1, 0) + V(0.05f, 0.012f, 0), Outer(1, 0) + V(0, 0.012f, 0), Outer(-1, 0) + V(0, 0.012f, 0), Vector3.up);
            w.Lit.Box(w.Green, V(-(InsideAt(d, F + tall + 0.08f) - 0.10f), F + tall + 0.07f, S.Z(d)), V(0.03f, 0.10f, 0.30f), 0, 0.5f, true, true);
            if (out1) { w.C.Spots.Add(new AirCabin.Spot { Kind = "out", Say = "Get off", At = V(-Mathf.Max(0.1f, x0 - 0.45f), F, S.Z(d)), Near = Mathf.Max(0.8f, x0 - 0.1f), Yaw = -90 }); w.C.Start = V(-Mathf.Max(0, x0 - 0.75f), F, S.Z(d)); w.C.StartYaw = 90; }
        }

        void Walk(CabinWork w, float x0, float x1, float d0, float d1, float y = -1, float y1 = -1) { if (y < 0) y = w.F; if (y1 < 0) y1 = y; w.C.Strips.Add(new AirCabin.Strip { X0 = x0, X1 = x1, Z0 = S.Z(d1), Z1 = S.Z(d0), Y0 = y1, Y1 = y }); }

        // ---------- Seats ----------

        // The side of a seat, from under the front edge up over the cushion and the back, and down behind: z, y, and how much narrower.
        static readonly Vector3[] SeatSide =
        {
            new Vector3(0.20f, 0.30f, 0.02f), new Vector3(0.265f, 0.36f, 0), new Vector3(0.255f, 0.425f, 0), new Vector3(0.17f, 0.455f, 0), new Vector3(-0.08f, 0.435f, 0), new Vector3(-0.185f, 0.465f, 0), new Vector3(-0.215f, 0.60f, 0), new Vector3(-0.222f, 0.78f, 0), new Vector3(-0.270f, 0.98f, 0.01f), new Vector3(-0.275f, 1.10f, 0.035f), new Vector3(-0.305f, 1.165f, 0.055f), new Vector3(-0.345f, 1.14f, 0.04f), new Vector3(-0.365f, 1.0f, 0.015f), new Vector3(-0.335f, 0.72f, 0), new Vector3(-0.30f, 0.44f, 0), new Vector3(-0.22f, 0.32f, 0.02f), new Vector3(0.20f, 0.30f, 0.02f),
        };

        /// A padded shape: the side above, as wide as you want, with rounded edges.
        static void Padded(Kit k, Material m, Vector3 at, float yaw, float wide, float deep = 1, float tall = 1, float lean = 0)
        {
            var q = Quaternion.Euler(0, yaw, 0); int n = SeatSide.Length; float h = wide / 2; float[] xs = { -1, -0.86f, 0, 0.86f, 1 }; var g = new Vector3[n, 5]; var mid = new Vector2(-0.05f, 0.5f);
            for (int i = 0; i < n; i++) for (int j = 0; j < 5; j++) { var p = SeatSide[i]; float z = p.x, y = p.y; if (y > 0.47f) z -= (y - 0.47f) * lean; if (j == 0 || j == 4) { z = Mathf.Lerp(z, i < 6 || i > 14 ? 0.02f : -0.29f - (y > 0.47f ? (y - 0.47f) * lean : 0), 0.13f); y = Mathf.Lerp(y, i < 6 || i > 14 ? 0.38f : 0.80f, 0.06f); } else if (j == 2 && i > 2 && i < 10) { if (i < 6) y -= 0.012f; else z -= 0.012f; } g[i, j] = at + q * V(xs[j] * (h - p.z), y * tall, z * deep); }
            Soft(k, g, q * V(0, 0.2f, 1), (i, j) => m); var o = Vector2.zero;
            foreach (int e in new[] { 0, 4 }) for (int i = 0; i + 1 < n; i++) { var c = at + q * V(xs[e] * (h - 0.012f), (i < 6 || i > 13 ? 0.39f : 0.8f) * tall, (i < 6 || i > 13 ? 0.0f : -0.285f) * deep); Vector3 a = g[i, e], b = g[i + 1, e]; bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), q * V(xs[e], 0, 0)) < 0; if (flip) (a, b) = (b, a); k.Tri(m, a, b, c, o, o, o); }
            // Where the cushion's side meets the back's.
            foreach (int e in new[] { 0, 4 }) { Vector3 a = at + q * V(xs[e] * (h - 0.012f), 0.39f * tall, 0), b = g[6, e], c = at + q * V(xs[e] * (h - 0.012f), 0.8f * tall, -0.285f * deep), d = g[14, e]; if (Vector3.Dot(Vector3.Cross(b - a, d - a), q * V(xs[e], 0, 0)) < 0) (b, d) = (d, b); k.Tri(m, a, b, c, o, o, o); k.Tri(m, a, c, d, o, o, o); }
        }

        /// A row seat with its arm, headrest cover, belt, and behind it a screen, a folded table and a pocket with things in it.
        void RowSeat(CabinWork w, Vector3 at, float wide, bool first, bool armL, bool armR, bool screen, string name, float look)
        {
            var k = w.K; var m = first ? w.Seat2 : w.Seat; float tall = first ? 1.04f : 1; Padded(k, m, at, 0, wide, first ? 1.12f : 1, tall, first ? 0.10f : 0.03f); float b = first ? -0.31f : -0.262f;
            k.Box(w.Head, at + V(0, 1.03f * tall, b - 0.004f), V(wide * 0.60f, 0.16f, 0.012f), Quaternion.Euler(-9, 0, 0), Vector2.one, true, true); if (first) k.Box(w.Trim, at + V(0, 0.92f * tall, b + 0.002f), V(wide * 0.72f, 0.02f, 0.012f), Quaternion.Euler(-9, 0, 0), Vector2.one, true, true);
            // The belt lies crossed on the cushion.
            k.Box(w.Hard, at + V(-wide * 0.18f, 0.462f, -0.04f), V(wide * 0.42f, 0.006f, 0.035f), 24, 0.5f); k.Box(w.Hard, at + V(wide * 0.18f, 0.462f, -0.04f), V(wide * 0.42f, 0.006f, 0.035f), -24, 0.5f); k.Box(w.Metal, at + V(0.02f, 0.468f, 0.0f), V(0.05f, 0.010f, 0.04f), 8, 0.5f);
            foreach (int s in new[] { -1, 1 }) if (s < 0 ? armL : armR) { float x = s * (wide / 2 + (first ? 0.045f : 0.018f)), aw = first ? 0.085f : 0.045f; k.Box(first ? w.Pale : w.Black, at + V(x, 0.655f, -0.02f), V(aw, 0.035f, 0.40f), 0, 0.5f, true, true); k.Box(first ? w.Seat2 : w.Hard, at + V(x, 0.49f, -0.08f), V(aw * 0.7f, 0.31f, 0.22f), 0, 0.5f, false); }
            foreach (int s in new[] { -1, 1 }) k.Box(w.Metal, at + V(s * wide * 0.36f, 0.155f, -0.03f), V(0.025f, 0.31f, 0.36f), 0, 0.5f, false);
            // Behind.
            float r = first ? -0.44f : -0.372f; var back = Quaternion.Euler(-6, 0, 0); if (screen) { k.Box(w.Black, at + V(0, 0.965f * tall, r + 0.002f), V(wide * 0.60f, 0.175f, 0.014f), back, Vector2.one, true, true); w.Lit.Box(w.Screen, at + V(0, 0.965f * tall, r - 0.006f), V(wide * 0.54f, 0.145f, 0.004f), back, Vector2.one, true, true); }
            k.Box(w.Pale, at + V(0, 0.745f * tall, r + 0.024f), V(wide * 0.80f, 0.20f, 0.018f), Quaternion.Euler(-8, 0, 0), Vector2.one, true, true); k.Box(w.Hard, at + V(0, 0.855f * tall, r + 0.008f), V(0.05f, 0.022f, 0.016f), 0, 0.5f, true, true); k.Box(w.Seat2, at + V(0, 0.52f, r + 0.052f), V(wide * 0.78f, 0.19f, 0.022f), Quaternion.Euler(-9, 0, 0), Vector2.one, true, true); if (w.R.Next(3) > 0) k.Box(w.R.Next(2) == 0 ? w.White : w.Trim, at + V(w.R.Next(-5, 6) * 0.01f, 0.60f, r + 0.046f), V(0.12f, 0.12f, 0.008f), Quaternion.Euler(-9, 0, w.R.Next(-5, 6)), Vector2.one, true, true);
            w.C.Seats++; w.C.Spots.Add(new AirCabin.Spot { Kind = "seat", Say = "Sit in " + name, At = at, Look = V(look, 0, 1), Near = 1.8f });
        }

        /// A pod in the front cabin of the big ones: a shell round a wide seat, a footrest, a side table with a lamp and a big screen.
        void Pod(CabinWork w, Vector3 at, float wide, int side, string name)
        {
            var k = w.K; float h = wide / 2; Padded(k, w.Seat, at + V(-side * 0.12f, 0, -0.12f), 0, 0.58f, 1.2f, 1.02f, 0.16f); k.Box(w.Head, at + V(-side * 0.12f, 1.04f, -0.50f), V(0.42f, 0.2f, 0.014f), Quaternion.Euler(-14, 0, 0), Vector2.one, true, true);
            k.Box(w.Pale, at + V(0, 0.60f, -0.66f), V(wide, 1.2f, 0.05f), 0, 0.5f); foreach (int s in new[] { -1, 1 }) k.Box(w.Pale, at + V(s * (h - 0.02f), s == side ? 0.56f : 0.45f, s == side ? 0.20f : -0.30f), V(0.04f, s == side ? 1.12f : 0.90f, s == side ? 1.75f : 0.75f), 0, 0.5f);
            k.Box(w.Wood, at + V(side * (h - 0.17f), 0.62f, -0.05f), V(0.28f, 0.04f, 1.1f), 0, 0.5f, true, true); k.Box(w.Pale, at + V(side * (h - 0.17f), 0.30f, -0.05f), V(0.26f, 0.60f, 1.05f), 0, 0.5f); k.Tube(w.Gold, at + V(side * (h - 0.12f), 0.64f, -0.50f), at + V(side * (h - 0.12f), 0.86f, -0.50f), 0.010f, 6); w.Lit.Tube(w.Warm, at + V(side * (h - 0.12f), 0.84f, -0.50f), at + V(side * (h - 0.12f), 0.93f, -0.50f), 0.045f, 12, true, 0.03f);
            k.Box(w.Seat, at + V(-side * 0.12f, 0.36f, 0.86f), V(0.50f, 0.14f, 0.34f), 0, 0.5f, true, true); k.Box(w.Pale, at + V(0, 0.52f, 1.06f), V(wide, 1.05f, 0.04f), 0, 0.5f); k.Box(w.Black, at + V(-side * 0.06f, 0.86f, 1.03f), V(0.50f, 0.30f, 0.02f), 0, 0.5f, true, true); w.Lit.Box(w.Screen, at + V(-side * 0.06f, 0.86f, 1.017f), V(0.47f, 0.27f, 0.006f), 0, 0.5f, true, true);
            k.Box(w.White, at + V(-side * 0.12f, 0.53f, -0.06f), V(0.34f, 0.10f, 0.22f), 9, 0.5f, true, true); w.C.Seats++; w.C.Spots.Add(new AirCabin.Spot { Kind = "seat", Say = "Sit in " + name, At = at + V(-side * 0.12f, 0, -0.10f), Look = V(side * 0.4f, 0, 1), Near = 2.05f });
        }

        /// A big leather chair on a swivel, the kind private jets have.
        void Club(CabinWork w, Vector3 at, float yaw, float wide, float tall, string name)
        {
            var k = w.K; var q = Quaternion.Euler(0, yaw, 0); Padded(k, w.Leather, at, yaw, wide, 1.08f, tall, 0.12f); k.Box(w.Head, at + q * V(0, 1.03f * tall, -0.325f), V(wide * 0.66f, 0.17f, 0.03f), q * Quaternion.Euler(-12, 0, 0), Vector2.one, true, true); foreach (int s in new[] { -1, 1 }) { k.Box(w.Leather, at + q * V(s * (wide / 2 + 0.035f), 0.50f * tall, -0.04f), V(0.085f, 0.24f, 0.46f), q, Vector2.one, true, true); k.Box(w.Cushion, at + q * V(s * (wide / 2 + 0.035f), 0.63f * tall, -0.04f), V(0.095f, 0.022f, 0.47f), q, Vector2.one, true, true); } k.Box(w.Hard, at + q * V(0, 0.16f, 0), V(0.32f, 0.30f, 0.34f), q, Vector2.one, false); k.Box(w.Cushion, at + q * V(0, 0.77f * tall, -0.245f), V(wide * 0.9f, 0.008f, 0.012f), q, Vector2.one, true, true);
            w.C.Seats++; w.C.Spots.Add(new AirCabin.Spot { Kind = "seat", Say = "Sit down", At = at, Look = q * Vector3.forward, Near = 1.65f });
        }

        /// The table between two chairs that face each other, folded out of the wall: wood, gold edge, two glasses.
        void Table(CabinWork w, Vector3 at, float wide, float deep, int side, bool set)
        {
            var k = w.K; k.Box(w.Wood, at + V(0, 0.68f, 0), V(wide, 0.035f, deep), 0, 0.5f, true, true); k.Box(w.Gold, at + V(0, 0.662f, 0), V(wide + 0.012f, 0.010f, deep + 0.012f), 0, 0.5f, true, true); k.Box(w.Shade, at + V(side * (wide / 2 - 0.05f), 0.34f, 0), V(0.07f, 0.66f, deep * 0.4f), 0, 0.5f, false);
            if (!set) return; foreach (int s in new[] { -1, 1 }) { var c = at + V(-side * wide * 0.12f, 0.70f, s * deep * 0.28f); k.Tube(w.Glass, c, c + V(0, 0.06f, 0), 0.004f, 6); k.Tube(w.Glass, c + V(0, 0.06f, 0), c + V(0, 0.15f, 0), 0.020f, 10, true, 0.030f); k.Tube(w.Glass, c, c + V(0, 0.005f, 0), 0.028f, 10); } k.Box(w.White, at + V(side * wide * 0.2f, 0.700f, 0), V(0.21f, 0.004f, 0.29f), 12, 0.5f); k.Box(w.Trim, at + V(side * wide * 0.2f, 0.703f, 0.02f), V(0.16f, 0.004f, 0.10f), 12, 0.5f);
        }

        // ---------- Rooms between ----------

        /// A block between the aisle and the side of the body: faces fore and aft cut to the body, and a face to the aisle.
        void Block(CabinWork w, Material m, float d0, float d1, float x, int s, float doorAt = -1, float doorWide = 0.56f)
        {
            float far = Mathf.Max(InsideAt(d0, w.F + 1), InsideAt(d1, w.F + 1)) + 0.03f, top = w.F + w.Ceil; foreach (float d in new[] { d0, d1 }) Across(w, m, d, s > 0 ? x : -far, s > 0 ? far : -x, -1, -1, 9, 9, 1.95f, 0.03f);
            void Face(float a, float b, float y0) { if (b - a < 0.01f) return; foreach (int e in new[] { -1, 1 }) Pane4(w.K, m, V(s * x + e * 0.015f, y0, S.Z(a)), V(s * x + e * 0.015f, top, S.Z(a)), V(s * x + e * 0.015f, top, S.Z(b)), V(s * x + e * 0.015f, y0, S.Z(b)), V(e, 0, 0)); }
            if (doorAt < 0) Face(d0, d1, w.F); else { Face(d0, doorAt - doorWide / 2, w.F); Face(doorAt + doorWide / 2, d1, w.F); Face(doorAt - doorWide / 2, doorAt + doorWide / 2, w.F + 1.92f); foreach (int e in new[] { -1, 1 }) w.K.Box(w.Metal, V(s * x, w.F + 0.96f, S.Z(doorAt + e * doorWide / 2)), V(0.05f, 1.92f, 0.03f), 0, 0.5f, false); }
        }

        /// A bathroom you can walk into: a door that folds away, the toilet, a sink with a tap, a mirror with lights round it.
        void Bath(CabinWork w, float d0, float d1, float x, int s, Material m = null)
        {
            float mid = (d0 + d1) / 2, F = w.F, wall = InsideAt(mid, F + 0.5f), side = Mathf.Min(wall, InsideAt(mid, F + 1.2f)); Block(w, m ?? w.Wall, d0, d1, x, s, mid); var k = w.K;
            var hinge = new GameObject("Bathroom door").transform; hinge.SetParent(w.T, false); hinge.localPosition = V(s * x, F, S.Z(mid + 0.28f)); var dk = new Kit { Chart = true }; dk.Box(w.Pale, V(0, 0.955f, 0.28f), V(0.03f, 1.90f, 0.54f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { dk.Box(w.Metal, V(e * 0.022f, 0.98f, 0.50f), V(0.014f, 0.12f, 0.03f), 0, 0.5f, true, true); dk.Box(w.Hard, V(e * 0.018f, 0.955f, 0.28f), V(0.004f, 1.88f, 0.01f), 0, 0.5f, true, true); dk.Box(w.Trim, V(e * 0.018f, 1.52f, 0.28f), V(0.004f, 0.10f, 0.10f), 0, 0.5f, true, true); } var o = dk.Build(hinge, "Door", false); foreach (var r in o.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            w.C.Doors.Add(new AirCabin.Door { T = hinge, At = V(s * x, F, S.Z(mid)), Shut = hinge.localPosition, Turn = s * 84 });
            float zb = S.Z(d1) + 0.02f, zf = S.Z(d0) - 0.02f; k.Box(w.Hard, V(s * (x + wall) / 2, F + 0.006f, S.Z(mid)), V(wall - x, 0.012f, d1 - d0 - 0.04f), 0, 0.5f);
            // The toilet stands against the back wall by the side of the plane, the sink and mirror at the front.
            float tx = s * Mathf.Max(x + 0.28f, side - 0.32f); k.Box(w.White, V(tx, F + 0.22f, zb + 0.22f), V(0.42f, 0.44f, 0.44f), 0, 0.5f); k.Box(w.Pale, V(tx, F + 0.46f, zb + 0.24f), V(0.40f, 0.03f, 0.44f), 0, 0.5f); k.Box(w.White, V(tx, F + 0.68f, zb + 0.05f), V(0.40f, 0.42f, 0.04f), Quaternion.Euler(-7, 0, 0), Vector2.one, true, true); k.Box(w.Trim, V(tx + 0.24f * -s, F + 0.86f, zb + 0.015f), V(0.05f, 0.05f, 0.03f), 0, 0.5f, true, true);
            float sx = s * Mathf.Max(x + 0.30f, side - 0.40f), sw = Mathf.Min(0.72f, side - x - 0.04f); k.Box(w.Pale, V(sx, F + 0.41f, zf - 0.16f), V(sw, 0.82f, 0.32f), 0, 0.5f); k.Box(w.Hard, V(sx, F + 0.835f, zf - 0.18f), V(sw + 0.02f, 0.03f, 0.36f), 0, 0.5f, true, true); k.Tube(w.Metal, V(sx, F + 0.850f, zf - 0.19f), V(sx, F + 0.856f, zf - 0.19f), 0.13f, 18); k.Tube(w.Black, V(sx, F + 0.853f, zf - 0.19f), V(sx, F + 0.858f, zf - 0.19f), 0.02f, 10); k.Tube(w.Metal, V(sx, F + 0.85f, zf - 0.05f), V(sx, F + 0.98f, zf - 0.05f), 0.012f, 8); k.Tube(w.Metal, V(sx, F + 0.98f, zf - 0.05f), V(sx, F + 0.965f, zf - 0.17f), 0.011f, 8);
            k.Box(w.Glass, V(sx, F + 1.36f, zf - 0.012f), V(sw * 0.86f, 0.62f, 0.012f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) w.Lit.Box(w.Warm, V(sx + e * sw * 0.46f, F + 1.36f, zf - 0.015f), V(0.03f, 0.62f, 0.02f), 0, 0.5f, true, true); k.Box(w.White, V(sx - s * 0.24f, F + 0.90f, zf - 0.10f), V(0.13f, 0.10f, 0.10f), 0, 0.5f); k.Box(w.Pale, V(sx + s * 0.20f, F + 0.92f, zf - 0.08f), V(0.05f, 0.14f, 0.05f), 0, 0.5f);
            float cy = Mathf.Min(w.Ceil, 2.05f); k.Box(w.Ceiling, V(s * (x + side) / 2, F + cy, S.Z(mid)), V(side - x, 0.02f, d1 - d0 - 0.03f), 0, 0.5f, true, true); w.Lit.Box(w.Glow, V(s * (x + 0.36f), F + cy - 0.016f, S.Z(mid)), V(0.26f, 0.014f, 0.26f), 0, 0.5f, true, true);
            float in0 = s > 0 ? x - 0.32f : -(x + 0.42f), in1 = s > 0 ? x + 0.42f : -(x - 0.32f); Walk(w, in0, in1, mid - 0.13f, mid + 0.13f); w.C.Spots.Add(new AirCabin.Spot { Kind = "bath", Say = "Use the bathroom", At = V(s * (x + 0.36f), F, S.Z(mid)), Near = 0.45f });
        }

        /// A galley: a wall of steel with trolleys under the counter, ovens and coffee makers over it. It faces the aisle, or aft.
        void Galley(CabinWork w, float d0, float d1, float x, int s, bool shell = true)
        {
            var k = w.K; float F = w.F, mid = (d0 + d1) / 2, far = InsideAt(mid, F + 0.9f), L = d1 - d0; if (shell) Block(w, w.Metal, d0, d1, x + 0.30f, s); float xf = s * (x + 0.30f); void B(Material m, float up, float d, float out1, float tall, float wide, float deep) => k.Box(m, V(xf - s * out1, F + up, S.Z(d)), V(deep, tall, wide), 0, 0.5f, true, true);
            foreach (float d in new[] { d0 + 0.015f, d1 - 0.015f }) k.Box(w.Pale, V(s * (x + 0.16f), F + w.Ceil / 2, S.Z(d)), V(0.32f, w.Ceil, 0.03f), 0, 0.5f, false); int n = Mathf.Max(1, Mathf.FloorToInt((L - 0.06f) / 0.33f)); float step = (L - 0.06f) / n;
            for (int i = 0; i < n; i++) { float d = d0 + 0.03f + (i + 0.5f) * step; B(w.Pale, 0.46f, d, 0.10f, 0.86f, step - 0.025f, 0.24f); B(i % 3 == 1 ? w.Trim : w.White, 0.60f, d, 0.225f, 0.42f, step - 0.07f, 0.012f); B(w.Red, 0.855f, d, 0.235f, 0.03f, 0.07f, 0.02f); B(w.Black, 0.035f, d, 0.10f, 0.05f, step - 0.08f, 0.20f); }
            B(w.Metal, 0.935f, mid, 0.12f, 0.035f, L - 0.06f, 0.36f); B(w.Black, 1.16f, mid, 0.01f, 0.42f, L - 0.06f, 0.02f); for (int i = 0; i < n; i++)
            {
                float d = d0 + 0.03f + (i + 0.5f) * step; bool oven = i % 2 == 0; if (oven) { B(w.Metal, 1.14f, d, 0.10f, 0.36f, step - 0.05f, 0.20f); B(w.Black, 1.12f, d, 0.205f, 0.22f, step - 0.12f, 0.008f); w.Lit.Box(w.Green, V(xf - s * 0.212f, F + 1.27f, S.Z(d)), V(0.004f, 0.02f, 0.07f), 0, 0.5f, true, true); B(w.Metal, 1.255f, d, 0.225f, 0.016f, step - 0.12f, 0.02f); }
                else { B(w.Black, 1.23f, d, 0.10f, 0.16f, step - 0.08f, 0.20f); k.Tube(w.Glass, V(xf - s * 0.13f, F + 0.955f, S.Z(d)), V(xf - s * 0.13f, F + 1.08f, S.Z(d)), 0.062f, 14, true, 0.048f); k.Tube(w.Wood, V(xf - s * 0.13f, F + 0.957f, S.Z(d)), V(xf - s * 0.13f, F + 1.03f, S.Z(d)), 0.063f, 14, true, 0.056f); w.Lit.Box(w.Warm, V(xf - s * 0.205f, F + 1.26f, S.Z(d)), V(0.004f, 0.016f, 0.016f), 0, 0.5f, true, true); }
                B(w.Pale, 1.60f, d, 0.12f, 0.44f, step - 0.02f, 0.26f); B(w.Metal, 1.42f, d, 0.255f, 0.02f, 0.10f, 0.02f);
            }
            w.Lit.Box(w.Glow, V(xf - s * 0.16f, F + 1.372f, S.Z(mid)), V(0.04f, 0.012f, L * 0.8f), 0, 0.5f, true, true); for (int i = 0; i < 4; i++) k.Tube(w.White, V(xf - s * 0.235f, F + 0.955f, S.Z(d1 - 0.12f - i * 0.075f)), V(xf - s * 0.235f, F + 1.03f, S.Z(d1 - 0.12f - i * 0.075f)), 0.024f, 10, true, 0.032f);
            w.C.Spots.Add(new AirCabin.Spot { Kind = "galley", Say = "Coffee and a snack", At = V(s * x, F, S.Z(mid)), Near = 0.85f });
        }

        /// The folding seat the crew uses, by a door.
        void Jump(CabinWork w, float d, float x, float faceZ) { var at = V(x, w.F, S.Z(d)); w.K.Box(w.Seat2, at + V(0, 0.78f, 0), V(0.42f, 0.62f, 0.07f), 0, 0.5f, true, true); w.K.Box(w.Seat2, at + V(0, 0.46f, faceZ * 0.06f), V(0.40f, 0.38f, 0.05f), 0, 0.5f, true, true); w.K.Box(w.Head, at + V(0, 1.18f, 0), V(0.30f, 0.16f, 0.09f), 0, 0.5f, true, true); w.K.Box(w.Red, at + V(0.10f, 0.80f, faceZ * 0.04f), V(0.03f, 0.55f, 0.01f), 0, 0.5f, true, true); w.K.Box(w.Red, at + V(-0.10f, 0.80f, faceZ * 0.04f), V(0.03f, 0.55f, 0.01f), 0, 0.5f, true, true); w.K.Tube(w.Black, at + V(0.26f, 1.12f, faceZ * 0.03f), at + V(0.26f, 1.30f, faceZ * 0.03f), 0.022f, 8); }

        // ---------- The airliners ----------

        static readonly string Letters10 = "ABCDEFGHJK";

        /// Rows between d0 and d1, seats side by side as in "3-3" or "2-4-2". Gives back where the aisles are.
        List<float> Rows(CabinWork w, float d0, float d1, string plan, float pitch, bool first, ref int row, bool pods = false, bool screens = true)
        {
            var parts = plan.Split('-'); int seats = 0; foreach (var p in parts) seats += int.Parse(p); float sw = first ? 0.52f : 0.445f, arm = first ? 0.10f : 0.045f, room = InsideAt((d0 + d1) / 2, w.F + 0.62f) * 2 - 0.10f; if (pods) { sw = 1.0f; arm = 0.02f; } float used = 0; foreach (var p in parts) used += int.Parse(p) * (sw + arm) + arm; float aisle = (room - used) / (parts.Length - 1); if (aisle < 0.42f) { sw -= (0.42f - aisle) * (parts.Length - 1) / seats; aisle = 0.42f; } if (aisle > 0.75f && !pods) { sw += Mathf.Min((aisle - 0.75f) * (parts.Length - 1) / seats, 0.06f); used = 0; foreach (var p in parts) used += int.Parse(p) * (sw + arm) + arm; aisle = (room - used) / (parts.Length - 1); }
            var aisles = new List<float>(); bool boxes = Airline.Freight(S); if (S.Fit != null && !S.Fit.Has(AirFit.Screens)) screens = false; int n = Mathf.Max(1, Mathf.FloorToInt((d1 - d0 - 0.02f) / pitch)); pitch = (d1 - d0) / n; if (boxes) n = 1;
            for (int r = 0; r < n; r++)
            {
                float d = d0 + (r + 0.5f) * pitch + (pods ? 0.18f : 0.12f), x = -room / 2; int letter = 0; row++; if (row == 13) row++; for (int g = 0; g < parts.Length; g++)
                {
                    int m = int.Parse(parts[g]); if (boxes) { float x0 = x, x1 = x + m * (sw + arm) + arm; Freight(w, g == 0 ? -room / 2 : x0, g == parts.Length - 1 ? room / 2 : x1, d0, d1); x = x1; if (g < parts.Length - 1) aisles.Add(x + aisle / 2); x += aisle; continue; } x += arm; for (int i = 0; i < m; i++)
                    {
                        x += sw / 2; string name = row + Letters10.Substring(Mathf.Min(letter, 9), 1); letter++; float look = g == 0 ? -1 : g == parts.Length - 1 ? 1 : 0; bool fits = InsideAt(d, w.F + 0.6f) > Mathf.Abs(x) + sw * 0.42f; if (fits) { if (pods) Pod(w, V(x, w.F, S.Z(d)), sw, x < -0.3f ? -1 : x > 0.3f ? 1 : i == 0 ? -1 : 1, name); else RowSeat(w, V(x, w.F, S.Z(d)), sw, first, i == 0, true, screens, name, look); } x += sw / 2 + arm;
                    }
                    if (r == 0 && g < parts.Length - 1) aisles.Add(x + aisle / 2); x += aisle;
                }
                // Lockers over the middle seats where there are two aisles.
            }
            if (parts.Length == 3 && !boxes) MiddleLockers(w, d0, d1, (aisles[1] - aisles[0]) / 2 - 0.36f); foreach (float a in aisles) Walk(w, a - 0.09f, a + 0.09f, d0 - 0.05f, d1 + 0.05f);
            // The aisle may lie a little to one side of the one before: you cross over in front of the first row.
            for (int i = 0; i < aisles.Count && w.Last.Count > 0; i++) { float from = w.Last[Mathf.Min(i, w.Last.Count - 1)]; Walk(w, Mathf.Min(from, aisles[i]) - 0.09f, Mathf.Max(from, aisles[i]) + 0.09f, d0 - 0.15f, d0 + 0.18f); } w.Last = aisles; return aisles;
        }

        /// Pallets down the length of her with nets over them, on a floor of rollers. x0..x1 is one lane.
        void Freight(CabinWork w, float x0, float x1, float d0, float d1)
        {
            var k = w.K; float F = w.F, wide = x1 - x0 - 0.06f, mid = (x0 + x1) / 2, high = Mathf.Min(w.Ceil - 0.45f, 1.95f); Material M(string hex) => Shapes.Mat(Shapes.Hex(hex), 0.2f); var card = new[] { M("#B98A5A"), M("#A67747"), M("#C79C6C"), M("#2D5F8A"), M("#7A8288"), M("#3E7A57") }; var net = M("#E8742A"); var steel = w.Metal;
            k.Box(steel, V(mid, F + 0.008f, S.Z((d0 + d1) / 2)), V(wide, 0.016f, d1 - d0), 0, 0.5f); foreach (float o in new[] { -0.36f, 0.36f }) { float x = mid + o * wide; k.Box(w.Hard, V(x, F + 0.022f, S.Z((d0 + d1) / 2)), V(0.10f, 0.03f, d1 - d0 - 0.1f), 0, 0.5f, true, true); for (float d = d0 + 0.2f; d < d1 - 0.1f; d += 0.42f) k.Tube(w.Pale, V(x - 0.045f, F + 0.04f, S.Z(d)), V(x + 0.045f, F + 0.04f, S.Z(d)), 0.018f, 6); }
            int n = Mathf.Max(1, Mathf.FloorToInt((d1 - d0) / 2.3f)); float step = (d1 - d0) / n; for (int i = 0; i < n; i++)
            {
                float d = d0 + (i + 0.5f) * step, L = Mathf.Min(step - 0.18f, 2.2f), z = S.Z(d); if (w.R.Next(9) == 0) continue; k.Box(steel, V(mid, F + 0.075f, z), V(wide, 0.05f, L), 0, 0.5f, true, true); float y = F + 0.10f, top = F + high * (0.62f + w.R.Next(5) * 0.09f);
                while (y < top - 0.2f) { float h = Mathf.Min(0.34f + w.R.Next(3) * 0.12f, top - y), a = -L / 2; while (a < L / 2 - 0.12f) { float l = Mathf.Min(0.42f + w.R.Next(4) * 0.16f, L / 2 - a); if (L / 2 - a - l < 0.2f) l = L / 2 - a; int split = wide > 1.1f ? 2 : 1; for (int s = 0; s < split; s++) k.Box(card[w.R.Next(20) < 14 ? w.R.Next(3) : 3 + w.R.Next(3)], V(x0 + 0.03f + wide * (s + 0.5f) / split, y + h / 2, z + a + l / 2), V(wide / split - 0.015f, h - 0.012f, l - 0.015f), 0, 0.5f); a += l; } y += h; }
                foreach (float o in new[] { -0.3f, 0.3f }) { float zz = z + o * L; k.Tube(net, V(x0 + 0.025f, F + 0.1f, zz), V(x0 + 0.025f, y + 0.015f, zz), 0.012f, 5, false); k.Tube(net, V(x1 - 0.025f, F + 0.1f, zz), V(x1 - 0.025f, y + 0.015f, zz), 0.012f, 5, false); k.Tube(net, V(x0 + 0.025f, y + 0.015f, zz), V(x1 - 0.025f, y + 0.015f, zz), 0.012f, 5, false); }
                foreach (float u in new[] { 0.35f, 0.7f }) foreach (float x in new[] { x0 + 0.02f, x1 - 0.02f }) k.Tube(net, V(x, Mathf.Lerp(F, y, u), z - L / 2), V(x, Mathf.Lerp(F, y, u), z + L / 2), 0.012f, 5, false);
            }
        }

        void MiddleLockers(CabinWork w, float d0, float d1, float half)
        {
            half = Mathf.Clamp(half, 0.45f, 0.95f); float C = w.F + w.Ceil, y0 = C - 0.50f; foreach (int s in new[] { -1, 1 }) { var side = new[] { new Vector2(0, y0 - 0.02f), new Vector2(half * 0.86f, y0), new Vector2(half * 0.98f, y0 + 0.06f), new Vector2(half, y0 + 0.18f), new Vector2(half * 0.94f, y0 + 0.36f), new Vector2(half * 0.82f, C) }; var g = new Vector3[2, side.Length]; for (int i = 0; i < 2; i++) for (int j = 0; j < side.Length; j++) g[i, j] = V(s * side[j].x, side[j].y, S.Z(i == 0 ? d0 : d1)); Soft(w.K, g, V(s, -0.3f, 0), (i, j) => w.Bin); for (float d = d0 + 1; d < d1 - 0.2f; d += 1.05f) for (int j = 1; j < 5; j++) w.K.Tube(w.Shade, V(s * side[j].x, side[j].y, S.Z(d)), V(s * side[j + 1].x, side[j + 1].y, S.Z(d)), 0.003f, 4, false); }
            foreach (float d in new[] { d0, d1 }) { float z = S.Z(d); int e = d == d0 ? 1 : -1; Pane4(w.K, w.Bin, V(-half * 0.92f, y0, z), V(-half * 0.92f, C, z), V(half * 0.92f, C, z), V(half * 0.92f, y0, z), V(0, 0, e)); }
        }

        /// A place where the doors are: the way across, exit signs, and room to stand.
        void Cross(CabinWork w, float d, bool out1)
        {
            Way(w, d, -1, out1); Way(w, d, 1, false); float x = InsideAt(d, w.F + 0.9f) - 0.42f; Walk(w, -x, x, d - 0.26f, d + 0.26f);
        }

        void Liner(CabinWork w)
        {
            string first, eco; float p1 = 0.95f, p2 = 0.80f; int rows1; bool wide = S.Half > 2.4f; switch (S.Id == "767f" ? "767" : S.Id) { case "atr72": case "cv440": case "dash8": first = null; eco = "2-2"; rows1 = 0; break; case "dc3": first = null; eco = "1-2"; p2 = 0.98f; rows1 = 0; break; case "conc": first = null; eco = "2-2"; p2 = 0.96f; rows1 = 0; break; case "crj7": first = "1-2"; eco = "2-2"; rows1 = 3; break; case "a220": first = "2-2"; eco = "2-3"; rows1 = 3; break; case "767": first = "1-2-1"; eco = "2-3-2"; rows1 = 0; break; case "a330": first = "1-2-1"; eco = "2-4-2"; rows1 = 0; break; case "777": first = "1-2-1"; eco = "3-3-3"; rows1 = 0; break; case "e175": first = "1-2"; eco = "2-2"; rows1 = 4; break; case "787": first = "1-2-1"; eco = "3-3-3"; rows1 = 0; break; default: first = "2-2"; eco = "3-3"; rows1 = 4; break; }
            int plan1 = S.Fit?.plan ?? 0; bool drinks = S.Fit == null || S.Fit.Has(AirFit.Bar), dear = false; if (plan1 == 1) { rows1 = 0; p2 = 0.70f; if (wide) first = eco; } else if (plan1 == 2) { if (rows1 > 0) rows1 = S.Id is "e175" or "crj7" or "a220" ? 6 : 8; else if (!wide) p2 = 0.92f; if (wide) dear = true; } else if (plan1 == 3) { if (wide) dear = true; else if (S.Id is "737" or "a320" or "max8" or "a321" or "757") { first = "1-1"; rows1 = 5; p1 = 1.95f; eco = "2-2"; p2 = 0.96f; } else if (rows1 > 0) { rows1 = 10; p1 = 1.05f; } else { eco = "1-2"; p2 = 1.0f; } }
            float back = BackD, F = w.F; int row = 0; w.K.Box(w.Hard, V(0, F - 0.02f, S.Z(back)), V(0.7f, 0.03f, 0.10f), 0, 0.5f);
            // From the flight deck to the front door.
            float d0 = S.Doors[0], end = S.Doors[S.Doors.Length - 1]; bool rear = S.Doors.Length == 1; if (rear) d0 = back + 0.05f; Across(w, w.Wall, back + 0.03f, -S.Half, S.Half, -1, -1, -0.33f, 0.33f, Mathf.Min(1.9f, w.Ceil - 0.1f)); Pit(w, back, 0, F);
            float at; if (rear) { Shell(w, back + 0.02f, back + 1.39f, false, false); Walk(w, -0.12f, 0.12f, back + 0.15f, back + 1.4f); foreach (int s in new[] { -1, 1 }) { Block(w, w.Wall, back + 0.08f, back + 1.3f, 0.36f, s); for (int i = 0; i < 3; i++) w.K.Box(i == 1 ? w.Trim : w.Hard, V(s * 0.34f, F + 0.45f + i * 0.48f, S.Z(back + 0.68f)), V(0.012f, 0.03f, 0.9f), 0, 0.5f, true, true); } at = back + 1.38f; }
            else
            {
                float a = d0 + DoorHalf + 0.10f, len = wide ? 1.5f : 1.08f; Shell(w, back + 0.02f, a + len, false, false); Cross(w, d0, true); Walk(w, -0.14f, 0.14f, back + 0.12f, a + 0.1f); Jump(w, back + 0.09f, 0.62f, -1);
                float ax = wide ? 0.95f : 0.36f; if (wide) { Bath(w, a, a + len, 1.62f, -1); Galley(w, a, a + len, 1.55f, 1); foreach (int s in new[] { -1, 1 }) Walk(w, s * 1.18f - 0.18f, s * 1.18f + 0.18f, a - 0.4f, a + len + 0.2f); w.Last = new List<float> { -1.18f, 1.18f }; if (drinks) Bar(w, a + 0.02f, a + len - 0.02f, 0.72f); else Core(w, a + 0.02f, a + len - 0.02f, 0.72f); } else { Bath(w, a, a + len, ax, -1); Galley(w, a, a + len, ax, 1); Walk(w, -0.13f, 0.13f, a - 0.4f, a + len + 0.1f); w.Last = new List<float> { 0 }; if (S.Fit != null && S.Fit.Has(AirFit.Bar)) Shelf(w, a, a + len, ax); } at = a + len;
            }
            // Row upon row, broken by the doors further back.
            for (int i = rear ? 0 : 1; i < S.Doors.Length; i++)
            {
                bool lastDoor = i == S.Doors.Length - 1; float stop = S.Doors[i] - DoorHalf - 0.12f, bath = lastDoor && !rear ? 1.0f : rear ? 0 : 1.05f; float to = stop - bath; string plan = eco; float pitch = p2; bool pods = false, top = false; if (wide && i == 1) { plan = first; pitch = plan1 == 1 ? 0.76f : 1.95f; pods = plan1 != 1; } else if (dear && i == 2) { plan = "2-3-2"; pitch = 0.98f; top = true; if (plan1 == 3) { plan = first; pitch = 1.95f; pods = true; top = false; } }
                if (rows1 > 0 && i == 1) { float cut = at + 0.10f + rows1 * p1; Shell(w, at, cut, true); float mid = Rows(w, at + 0.06f, cut, first, p1, true, ref row, first == "1-1")[0]; foreach (int s in new[] { -1, 1 }) Across(w, w.Shade, cut + 0.03f, s > 0 ? mid + 0.34f : -S.Half, s > 0 ? S.Half : mid - 0.34f, -1, -1, 9, 9, 1.95f, 0.04f); w.K.Box(w.Trim, V(mid, F + w.Ceil - 0.16f, S.Z(cut + 0.03f)), V(0.72f, 0.16f, 0.03f), 0, 0.5f, true, true); Walk(w, mid - 0.12f, mid + 0.12f, cut - 0.2f, cut + 0.3f); at = cut + 0.06f; row = 6; }
                Shell(w, at, to, true); var aisles = Rows(w, at + 0.04f, to, plan, pitch, top, ref row, pods); if (pods) row = 9; if (rear && Mathf.Abs(aisles[0]) > 0.1f) foreach (float d in new[] { at, to }) Walk(w, Mathf.Min(aisles[0], 0) - 0.09f, Mathf.Max(aisles[0], 0) + 0.09f, d - 0.06f, d + 0.12f);
                float far = lastDoor && !rear ? Mathf.Min(S.Doors[i] + DoorHalf + 1.15f, S.Length - S.TailLen * 0.42f) : S.Doors[i] + DoorHalf + 0.12f; if (rear) far = S.Doors[i] + DoorHalf + 1.25f; Shell(w, to, far, false, false); Cross(w, S.Doors[i], rear);
                if (bath > 0) { if (wide) { foreach (int s in new[] { -1, 1 }) { Bath(w, to, stop, Mathf.Abs(aisles[0]) + 0.34f, s); Walk(w, aisles[s < 0 ? 0 : 1] - 0.12f, aisles[s < 0 ? 0 : 1] + 0.12f, to - 0.2f, stop + 0.6f); } Core(w, to + 0.03f, stop - 0.03f, Mathf.Abs(aisles[0]) - 0.36f); } else { foreach (int s in new[] { -1, 1 }) Bath(w, to, stop, 0.36f, s); Walk(w, -0.13f, 0.13f, to - 0.2f, stop + 0.4f); if (Mathf.Abs(aisles[0]) > 0.1f) Walk(w, Mathf.Min(aisles[0], 0) - 0.09f, Mathf.Max(aisles[0], 0) + 0.09f, to - 0.05f, to + 0.12f); } } else Walk(w, -0.12f, 0.12f, to - 0.2f, stop + 0.4f);
                if (lastDoor) { float g0 = S.Doors[i] + DoorHalf + 0.10f; Across(w, w.Wall, far - 0.02f, -S.Half, S.Half); float gx = 0.40f; if (rear) Bath(w, g0, far - 0.05f, gx, 1); else Galley(w, g0, far - 0.05f, gx, 1); Galley(w, g0, far - 0.05f, gx, -1); Walk(w, -0.14f, 0.14f, S.Doors[i], far - 0.28f); if (wide) foreach (int s in new[] { -1, 1 }) Jump(w, far - 0.08f, s * 0.05f, 1); }
                else { at = far; if (!wide) Walk(w, -0.13f, 0.13f, S.Doors[i] - 0.2f, far + 0.2f); else foreach (int s in new[] { -1, 1 }) Walk(w, aisles[s < 0 ? 0 : 1] - 0.12f, aisles[s < 0 ? 0 : 1] + 0.12f, S.Doors[i], far + 0.2f); }
            }
        }

        /// The way up to the pilots' seats: the door in the wall and a step, and what it's for.
        void Pit(CabinWork w, float back, float x, float f)
        {
            float h = Mathf.Min(1.88f, (S.U < 0.55f ? S.Belly + S.Tall - 0.12f - f : w.Ceil - 0.12f)); var hinge = new GameObject("Flight deck door").transform; hinge.SetParent(w.T, false); hinge.localPosition = V(x - 0.32f, f, S.Z(back) + 0.0f); var k = new Kit { Chart = true }; k.Box(w.Pale, V(0.32f, h / 2 + 0.01f, 0), V(0.62f, h, 0.035f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(w.Metal, V(0.56f, h * 0.52f, e * 0.028f), V(0.10f, 0.025f, 0.02f), 0, 0.5f, true, true); k.Tube(w.Black, V(0.32f, h * 0.84f, 0), V(0.32f, h * 0.84f, e * 0.024f), 0.012f, 8); } k.Box(w.Black, V(0.52f, h * 0.64f, -0.024f), V(0.07f, 0.11f, 0.014f), 0, 0.5f, true, true); foreach (var r in k.Build(hinge, "Door", false).GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            w.C.Doors.Add(new AirCabin.Door { T = hinge, At = V(x, f, S.Z(back)), Shut = hinge.localPosition, Turn = -96 }); w.C.Spots.Add(new AirCabin.Spot { Kind = "pit", Say = "Take the controls", At = V(x, f, S.Z(back + 0.2f)), Near = 0.95f });
        }

        /// A bar across the middle by the front door of the big ones.
        void Bar(CabinWork w, float d0, float d1, float half)
        {
            var k = w.K; float F = w.F, mid = (d0 + d1) / 2, L = d1 - d0; k.Box(w.Wood, V(0, F + 0.52f, S.Z(mid)), V(half * 2, 1.04f, L), 0, 0.5f); k.Box(w.White, V(0, F + 1.06f, S.Z(mid)), V(half * 2 + 0.06f, 0.04f, L + 0.06f), 0, 0.5f, true, true); foreach (int s in new[] { -1, 1 }) w.Lit.Box(w.Warm, V(s * (half + 0.005f), F + 1.01f, S.Z(mid)), V(0.012f, 0.02f, L), 0, 0.5f, true, true); k.Box(w.Trim, V(0, F + 0.10f, S.Z(mid)), V(half * 2 + 0.02f, 0.04f, L + 0.02f), 0, 0.5f, true, true);
            string[] hex = { "#3E5B2C", "#7A2E1D", "#B98A3C", "#24405A", "#C9C2B4" }; for (int i = 0; i < 9; i++) { var c = V(-half * 0.7f + i * half * 0.175f, F + 1.08f, S.Z(mid) + (i % 2 == 0 ? 0.08f : -0.06f)); var m = Shapes.Mat(Shapes.Hex(hex[i % 5]), 0.9f); k.Tube(m, c, c + V(0, 0.19f, 0), 0.036f, 12); k.Tube(m, c + V(0, 0.19f, 0), c + V(0, 0.24f, 0), 0.034f, 10, true, 0.013f); k.Tube(m, c + V(0, 0.24f, 0), c + V(0, 0.30f, 0), 0.013f, 8); } for (int i = 0; i < 6; i++) { var c = V(half * 0.8f, F + 1.08f, S.Z(mid) - L * 0.36f + i * L * 0.14f); k.Tube(w.Glass, c, c + V(0, 0.10f, 0), 0.026f, 10, true, 0.034f); }
            foreach (int s in new[] { -1, 1 }) w.C.Spots.Add(new AirCabin.Spot { Kind = "bar", Say = "Have a drink", At = V(s * (half + 0.25f), F, S.Z(mid)), Near = 0.8f });
        }

        /// On a single-aisle one the galley by the door turns into a bar: lit shelves of bottles over a marble top, and glasses out.
        void Shelf(CabinWork w, float d0, float d1, float x)
        {
            var k = w.K; float F = w.F, mid = (d0 + d1) / 2, L = d1 - d0 - 0.10f, f = x + 0.13f; k.Box(w.White, V(f, F + 0.965f, S.Z(mid)), V(0.40f, 0.03f, L), 0, 0.5f, true, true); k.Box(w.Wood, V(x - 0.045f, F + 0.48f, S.Z(mid)), V(0.02f, 0.94f, L), 0, 0.5f, true, true); w.Lit.Box(w.Warm, V(x - 0.058f, F + 0.92f, S.Z(mid)), V(0.008f, 0.02f, L), 0, 0.5f, true, true); string[] hex = { "#3E5B2C", "#7A2E1D", "#B98A3C", "#24405A", "#C9C2B4" };
            for (int row = 0; row < 2; row++) { float y = F + 1.16f + row * 0.36f; k.Box(w.Wood, V(f + 0.06f, y, S.Z(mid)), V(0.18f, 0.02f, L), 0, 0.5f, true, true); w.Lit.Box(w.Warm, V(f + 0.145f, y + 0.02f, S.Z(mid)), V(0.008f, 0.02f, L), 0, 0.5f, true, true); for (int i = 0; i < 7; i++) { var c = V(f + 0.05f, y + 0.01f, S.Z(d0 + 0.12f + (L - 0.14f) * i / 6)); var m = Shapes.Mat(Shapes.Hex(hex[(i + row * 2) % 5]), 0.9f); k.Tube(m, c, c + V(0, 0.17f, 0), 0.034f, 10); k.Tube(m, c + V(0, 0.17f, 0), c + V(0, 0.27f, 0), 0.030f, 8, true, 0.012f); } }
            for (int i = 0; i < 4; i++) { var c = V(f - 0.12f, F + 0.98f, S.Z(d0 + 0.2f + i * 0.16f)); k.Tube(w.Glass, c, c + V(0, 0.10f, 0), 0.026f, 10, true, 0.034f); } w.C.Spots.Add(new AirCabin.Spot { Kind = "bar", Say = "Have a drink", At = V(0, F, S.Z(mid)), Near = 0.7f });
        }

        /// Closets and a crew station filling the middle between two aisles.
        void Core(CabinWork w, float d0, float d1, float half) { var k = w.K; float F = w.F, z = S.Z((d0 + d1) / 2), L = d1 - d0; k.Box(w.Wall, V(0, F + w.Ceil / 2, z), V(half * 2, w.Ceil, L), 0, 0.5f, false); foreach (int s in new[] { -1, 1 }) { k.Box(w.Trim, V(0, F + 1.5f, z + s * (L / 2 + 0.005f)), V(half * 1.2f, 0.5f, 0.012f), 0, 0.5f, true, true); w.Lit.Box(w.Screen, V(0, F + 1.5f, z + s * (L / 2 + 0.013f)), V(half * 1.08f, 0.42f, 0.006f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(w.Pale, V(e * (half + 0.006f), F + 1.0f, z + s * L * 0.24f), V(0.014f, 1.7f, L * 0.44f), 0, 0.5f, true, true); k.Box(w.Metal, V(e * (half + 0.018f), F + 1.05f, z + s * 0.05f), V(0.014f, 0.14f, 0.02f), 0, 0.5f, true, true); } } }

        // ---------- The big one with the stairs ----------

        void Jumbo(CabinWork w)
        {
            float F = w.F, D = S.Doors[0], up = DeckTwo; int row = 0; float nose = 5.6f, back = BackD; w.Ceil = Mathf.Min(w.Ceil, up - F - 0.12f);
            // Down below, ahead of the front door: the quiet cabin in the nose.
            Shell(w, nose, D - 0.56f, false, false); Across(w, w.Wall, nose + 0.03f, -S.Half, S.Half); float rowD = nose + 1.6f; foreach (int s in new[] { -1, 1 }) Pod(w, V(s * 0.95f, F, S.Z(rowD)), 1.0f, s, s < 0 ? "1A" : "1K"); Walk(w, -0.22f, 0.22f, rowD - 0.4f, D); row = 1;
            Shell(w, D - 0.56f, D + 0.60f, false, false); Cross(w, D, true);
            // The stair stands in the middle with a way past on both sides.
            float s0 = D + 0.85f, s1 = s0 + 4.0f, half = 0.52f; Shell(w, D + 0.60f, s0, false); Shell(w, s0, s1, false, true, 0.62f, half + 0.05f); Shell(w, s1, s1 + 0.6f, false);
            // Between the ceiling and the floor above, round the stair.
            { float lo = F + w.Ceil - 0.02f, z0 = S.Z(s0), z1 = S.Z(s1), hx = half + 0.05f; foreach (int s in new[] { -1, 1 }) Pane4(w.K, w.Wood, V(s * hx, lo, z0), V(s * hx, up, z0), V(s * hx, up, z1), V(s * hx, lo, z1), V(-s, 0, 0)); Pane4(w.K, w.Wood, V(-hx, lo, z0), V(-hx, up, z0), V(hx, up, z0), V(hx, lo, z0), V(0, 0, -1)); Pane4(w.K, w.Wood, V(-hx, lo, z1), V(-hx, up, z1), V(hx, up, z1), V(hx, lo, z1), V(0, 0, 1)); }
            Stair(w, s0, s1, half, F, up); foreach (int s in new[] { -1, 1 }) { Walk(w, s * 1.15f - 0.16f, s * 1.15f + 0.16f, D, s1 + 0.7f); } Walk(w, -1.2f, 1.2f, s1 + 0.30f, s1 + 0.5f); Walk(w, -0.24f, 0.24f, D, s0 + 0.2f);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Club(w, V(s * (InsideAt(D + 1.6f, F + 0.5f) - 0.52f), F, S.Z(D + 1.5f + i * 1.15f)), -s * 90, 0.56f, 1, null);
            float at = s1 + 0.6f; w.Last = new List<float> { -1.15f, 1.15f }; string[] plans = { null, "2-3-2", "3-4-3", "3-4-3", "3-4-3" };
            for (int i = 1; i < S.Doors.Length; i++)
            {
                bool last = i == S.Doors.Length - 1; float stop = S.Doors[i] - DoorHalf - 0.12f, to = stop - 1.05f; Shell(w, at, to, true); var a = Rows(w, at + 0.04f, to, plans[i], i == 1 ? 0.98f : 0.80f, i == 1, ref row); if (i == 1) row = 9; float far = last ? S.Doors[i] + DoorHalf + 1.25f : S.Doors[i] + DoorHalf + 0.12f; Shell(w, to, far, false, false); Cross(w, S.Doors[i], false);
                foreach (int s in new[] { -1, 1 }) { float ax = a[s < 0 ? 0 : 1]; Bath(w, to, stop, Mathf.Abs(ax) + 0.34f, s); Walk(w, ax - 0.12f, ax + 0.12f, at - 0.3f, last ? S.Doors[i] + 0.2f : far + 0.3f); } Core(w, to + 0.03f, stop - 0.03f, Mathf.Abs(a[0]) - 0.36f);
                if (last) { float g0 = S.Doors[i] + DoorHalf + 0.10f; Across(w, w.Wall, far - 0.02f, -S.Half, S.Half); foreach (int s in new[] { -1, 1 }) Galley(w, g0, far - 0.05f, 0.42f, s); Walk(w, -0.16f, 0.16f, S.Doors[i], far - 0.28f); } at = far;
            }
            Upstairs(w, up, back, s0, s1, half);
        }

        void Stair(CabinWork w, float d0, float d1, float half, float y0, float y1)
        {
            var k = w.K; int n = 13; float run = (d1 - d0) / n, rise = (y1 - y0) / n; for (int i = 0; i < n; i++) { float d = d0 + (i + 0.5f) * run, y = y0 + (i + 1) * rise; k.Box(w.Floor, V(0, y - 0.03f, S.Z(d)), V(half * 2, 0.06f, run + 0.03f), 0, 0.5f, true, true); k.Box(w.Hard, V(0, y - rise / 2 - 0.02f, S.Z(d - run / 2)), V(half * 2, rise, 0.02f), 0, 0.5f); w.Lit.Box(w.Warm, V(0, y - 0.012f, S.Z(d - run / 2) + 0.018f), V(half * 1.9f, 0.012f, 0.008f), 0, 0.5f, true, true); }
            foreach (int s in new[] { -1, 1 })
            {
                // Its sides down below, and the rail that comes up with you.
                float x = s * (half + 0.03f), top = w.F + w.Ceil; foreach (int e in new[] { -1, 1 }) Pane4(k, e == s ? w.Wood : w.Wall, V(x + e * 0.02f, y0, S.Z(d0)), V(x + e * 0.02f, y0 + 0.95f, S.Z(d0)), V(x + e * 0.02f, top + 0.12f, S.Z(Mathf.Lerp(d0, d1, (top - y0 - 0.85f) / (y1 - y0)))), V(x + e * 0.02f, y0, S.Z(d1)), V(e, 0, 0)); foreach (int e in new[] { -1, 1 }) Pane4(k, e == s ? w.Wood : w.Wall, V(x + e * 0.02f, y0, S.Z(d1)), V(x + e * 0.02f, top + 0.12f, S.Z(Mathf.Lerp(d0, d1, (top - y0 - 0.85f) / (y1 - y0)))), V(x + e * 0.02f, top + 0.12f, S.Z(d1)), V(x + e * 0.02f, y0, S.Z(d1)), V(e, 0, 0));
                k.Tube(w.Gold, V(s * (half - 0.03f), y0 + 0.92f, S.Z(d0)), V(s * (half - 0.03f), y1 + 0.92f, S.Z(d1)), 0.022f, 10);
            }
            k.Box(w.Wall, V(0, (y0 + w.F + w.Ceil) / 2, S.Z(d1) - 0.02f), V(half * 2 + 0.1f, w.Ceil, 0.04f), 0, 0.5f); Walk(w, -0.24f, 0.24f, d0 - 0.05f, d1 + 0.02f, y0, y1);
        }

        /// Upstairs: the flight deck, a bathroom, the bar and sofas, and a few seats that turn into beds.
        void Upstairs(CabinWork w, float f, float back, float s0, float s1, float half)
        {
            var k = w.K; float end = S.UpperTo * 0.80f, F0 = w.F, C0 = w.Ceil; float Top(float d) => TopAt(d) - 0.09f; float Side(float d, float y) => InsideAt(d, y);
            var rows = new List<float>(); int first = Mathf.CeilToInt((back - S.NoseLen) / S.Pitch); rows.Add(back); for (float d = S.NoseLen - S.Pitch * 0.5f; d < end; d += S.Pitch) if (d > back + 0.05f) rows.Add(d); rows.Add(end);
            float wy = S.Belly + S.Tall * UpperRow, wa = 0.20f; foreach (int s in new[] { -1, 1 })
            {
                const int m = 10; var g = new Vector3[rows.Count, m]; for (int i = 0; i < rows.Count; i++) { float top = Top(rows[i]); float[] ys = { f, f + 0.12f, wy - wa, wy + wa, 0, 0, 0, 0, 0, 0 }; for (int j = 4; j < m; j++) ys[j] = Mathf.Lerp(wy + wa, top, Mathf.Sin((j - 3) / 6f * Mathf.PI / 2)); for (int j = 0; j < m; j++) g[i, j] = V(j == m - 1 ? 0 : s * Side(rows[i], ys[j]), ys[j], S.Z(rows[i])); }
                bool Cell(int i) => rows[i + 1] - rows[i] > S.Pitch * 0.97f && rows[i] >= S.NoseLen - S.Pitch * 0.51f && rows[i + 1] < S.UpperTo * 0.80f; Soft(k, g, V(-s, 0.05f, 0), (i, j) => j == 2 && Cell(i) ? null : j == 0 ? w.Shade : j > 5 ? w.Ceiling : w.Wall); float was = beltHigh, was1 = beltLow; for (int i = 0; i + 1 < rows.Count; i++) if (Cell(i)) Window(w, g[i, 2], g[i, 3], g[i + 1, 3], g[i + 1, 2], (rows[i] + rows[i + 1]) / 2, s);
                for (float d = back + 0.1f; d < end - 0.2f; d += 1.2f) { float y = Top(d) - 0.16f, y2 = Top(Mathf.Min(d + 1.15f, end)) - 0.16f, e = Mathf.Min(d + 1.15f, end); w.Lit.Tube(w.Warm, V(s * (Side(d, y) - 0.03f), y, S.Z(d)), V(s * (Side(e, y2) - 0.03f), y2, S.Z(e)), 0.02f, 6, false); }
                // The floor on both sides of the stair, and ahead and behind it.
                for (int i = 0; i + 1 < rows.Count; i++) { float a = rows[i], b = rows[i + 1]; void Slab(float d2, float d3, float x) { if (d3 - d2 < 0.01f) return; float o0 = Side(d2, f) + 0.02f, o1 = Side(d3, f) + 0.02f; Pane4(k, w.Floor, V(s * x, f, S.Z(d2)), V(s * o0, f, S.Z(d2)), V(s * o1, f, S.Z(d3)), V(s * x, f, S.Z(d3)), Vector3.up); } Slab(a, Mathf.Min(b, s0), 0); Slab(Mathf.Max(a, s0), Mathf.Min(b, s1), half + 0.04f); Slab(Mathf.Max(a, s1), b, 0); }
                k.Box(w.Wood, V(s * (half + 0.03f), f + 0.46f, S.Z((s0 + s1) / 2)), V(0.04f, 0.92f, s1 - s0), 0, 0.5f); k.Tube(w.Gold, V(s * (half + 0.03f), f + 0.95f, S.Z(s0)), V(s * (half + 0.03f), f + 0.95f, S.Z(s1)), 0.024f, 10); Walk(w, s * 0.98f - 0.18f, s * 0.98f + 0.18f, back + 0.25f, s1 + 0.6f, f);
            }
            k.Box(w.Wood, V(0, f + 0.46f, S.Z(s0)), V(half * 2 + 0.1f, 0.92f, 0.04f), 0, 0.5f); k.Tube(w.Gold, V(-half - 0.03f, f + 0.95f, S.Z(s0)), V(half + 0.03f, f + 0.95f, S.Z(s0)), 0.024f, 10);
            Across(w, w.Wall, back + 0.03f, -S.Half, S.Half, f, 3, -0.33f, 0.33f, 1.9f); Across(w, w.Wall, end - 0.03f, -S.Half, S.Half, f, 3); Pit(w, back, 0, f); Walk(w, -1.1f, 1.1f, back + 0.12f, s0 - 0.25f, f);
            // Behind the stair.
            float at = s1 + 0.15f; Walk(w, -1.1f, 1.1f, s1 - 0.05f, s1 + 0.62f, f); float keepF = w.F, keepC = w.Ceil; w.F = f; w.Ceil = 2.3f; Bar(w, at + 0.75f, at + 1.75f, 0.42f); Walk(w, -0.98f, 0.98f, at + 1.95f, at + 2.3f, f); foreach (int s in new[] { -1, 1 }) { Walk(w, s * 0.85f - 0.14f, s * 0.85f + 0.14f, at, at + 2.2f, f); float x = Side(at + 1.2f, f + 0.5f) - 0.42f; Sofa(w, V(s * x, f, S.Z(at + 1.25f)), 1.9f, -s * 90); }
            w.Last.Clear(); int row = 80; float p0 = at + 2.35f; if (end - 0.1f - p0 > 1.8f) { var a = Rows(w, p0, end - 0.12f, "1-1", 1.95f, true, ref row, true); foreach (float x in a) Walk(w, x - 0.18f, x + 0.18f, p0 - 0.3f, end - 0.6f, f); } w.F = keepF; w.Ceil = keepC;
        }

        void Sofa(CabinWork w, Vector3 at, float wide, float yaw)
        {
            var k = w.K; int n = Mathf.Max(2, Mathf.RoundToInt(wide / 0.62f)); float each = wide / n; var q = Quaternion.Euler(0, yaw, 0); for (int i = 0; i < n; i++) { var p = at + q * V((i - (n - 1) / 2f) * each, 0, 0); Padded(k, w.Leather, p, yaw, each - 0.008f, 1.1f, 0.86f, 0.10f); w.C.Seats++; w.C.Spots.Add(new AirCabin.Spot { Kind = "seat", Say = "Sit down", At = p, Look = q * Vector3.forward, Near = 1.25f }); } foreach (int s in new[] { -1, 1 }) { k.Box(w.Leather, at + q * V(s * (wide / 2 + 0.05f), 0.36f, -0.04f), V(0.10f, 0.50f, 0.62f), q, Vector2.one, true, true); k.Box(w.Trim, at + q * V(s * (wide / 2 - 0.17f), 0.56f, -0.10f), V(0.30f, 0.30f, 0.10f), q * Quaternion.Euler(-16, 0, s * 9), Vector2.one, true, true); } k.Box(w.Wood, at + V(0, 0.13f, 0) + q * V(0, 0, 0.0f), V(wide, 0.24f, 0.44f), q, Vector2.one, false);
        }

        // ---------- Private jets and small planes ----------

        void LongJet(CabinWork w)
        {
            float F = w.F, back = BackD, D = S.Doors[0]; float g0 = D + DoorHalf + 0.12f, g1 = g0 + 1.35f, end = S.CabinTo > 0 ? S.CabinTo : 17.7f; Across(w, w.Wood, back + 0.03f, -S.Half, S.Half, -1, -1, -0.31f, 0.31f, Mathf.Min(1.82f, w.Ceil - 0.08f)); Pit(w, back, 0, F);
            Shell(w, back + 0.02f, g1, false, false); Way(w, D, -1, true); Walk(w, -0.55f, 0.16f, D - 0.24f, D + 0.24f); Galley(w, g0, g1, 0.34f, 1); Block(w, w.Wood, g0, g1, 0.36f, -1); for (int i = 0; i < 2; i++) { w.K.Box(w.Gold, V(-0.342f, F + 1.0f, S.Z(g0 + 0.60f + i * 0.14f)), V(0.016f, 0.16f, 0.014f), 0, 0.5f, true, true); } w.K.Box(w.Hard, V(-0.343f, F + 0.95f, S.Z((g0 + g1) / 2)), V(0.006f, 1.8f, 0.008f), 0, 0.5f, true, true); Walk(w, -0.13f, 0.13f, back + 0.12f, end - 0.35f);
            float bathAt = end - 1.45f; Shell(w, g1, bathAt, false); Shell(w, bathAt, end, false, false); Across(w, w.Wood, g1 + 0.03f, -S.Half, S.Half, -1, -1, -0.34f, 0.34f, Mathf.Min(1.85f, w.Ceil - 0.06f));
            // Four chairs in two pairs; then a sofa across from a long cabinet with the big screen; then the dining table.
            float X(float d) => InsideAt(d, F + 0.55f) - 0.42f; float a = g1 + 0.62f; foreach (int s in new[] { -1, 1 }) { Club(w, V(s * X(a), F, S.Z(a)), 180, 0.54f, 0.98f, null); Club(w, V(s * X(a + 1.55f), F, S.Z(a + 1.55f)), 0, 0.54f, 0.98f, null); Table(w, V(s * (X(a) + 0.02f), F, S.Z(a + 0.78f)), 0.62f, 0.52f, s, true); Ledge(w, g1 + 0.06f, a + 2.1f, s); }
            float b = a + 3.35f; Sofa(w, V(X(b) + 0.02f, F, S.Z(b)), 1.86f, -90); float cx = InsideAt(b, F + 0.4f) - 0.20f; w.K.Box(w.Wood, V(-cx, F + 0.40f, S.Z(b)), V(0.40f, 0.80f, 2.0f), 0, 0.5f); w.K.Box(w.Gold, V(-cx + 0.01f, F + 0.80f, S.Z(b)), V(0.42f, 0.012f, 2.02f), 0, 0.5f, true, true); w.K.Box(w.Black, V(-cx + 0.05f, F + 1.10f, S.Z(b)), V(0.03f, 0.52f, 0.92f), Quaternion.Euler(0, 0, -6), Vector2.one, true, true); w.Lit.Box(w.Screen, V(-cx + 0.068f, F + 1.10f, S.Z(b)), V(0.006f, 0.48f, 0.88f), Quaternion.Euler(0, 0, -6), Vector2.one, true, true); for (int i = 0; i < 4; i++) w.K.Box(w.Gold, V(-cx + 0.21f, F + 0.60f, S.Z(b - 0.75f + i * 0.5f)), V(0.012f, 0.014f, 0.14f), 0, 0.5f, true, true);
            { var c = V(-cx, F + 0.81f, S.Z(b + 0.78f)); w.K.Tube(w.White, c, c + V(0, 0.16f, 0), 0.05f, 14, true, 0.035f); for (int i = 0; i < 9; i++) { float t = i * 0.7f; var tip = c + V(Mathf.Cos(t) * 0.09f, 0.30f + i % 3 * 0.03f, Mathf.Sin(t) * 0.09f); w.K.Tube(Shapes.Mat(Shapes.Hex("#4C7A3A"), 0.3f), c + V(0, 0.15f, 0), tip, 0.004f, 5, false); w.K.Tube(w.White, tip, tip + V(0, 0.035f, 0), 0.020f, 8, true, 0.032f); } }
            float e = b + 1.62f; if (e + 1.5f > bathAt - 0.3f) { foreach (int s in new[] { -1, 1 }) Ledge(w, b + 1.05f, bathAt, s); } else { Club(w, V(X(e), F, S.Z(e)), 180, 0.52f, 0.98f, null); Club(w, V(X(e + 1.5f), F, S.Z(e + 1.5f)), 0, 0.52f, 0.98f, null); Club(w, V(-X(e), F, S.Z(e)), 180, 0.52f, 0.98f, null); Club(w, V(-X(e + 1.5f), F, S.Z(e + 1.5f)), 0, 0.52f, 0.98f, null); foreach (int s in new[] { -1, 1 }) { Table(w, V(s * (X(e) + 0.02f), F, S.Z(e + 0.75f)), 0.62f, 0.60f, s, s > 0); Ledge(w, e - 0.5f, bathAt, s); } }
            Across(w, w.Wood, bathAt, -S.Half, S.Half, -1, -1, -0.33f, 0.33f, Mathf.Min(1.85f, w.Ceil - 0.06f)); Bath(w, bathAt + 0.03f, end - 0.06f, 0.34f, 1, w.Wood); Block(w, w.Wood, bathAt + 0.03f, end - 0.06f, 0.36f, -1); Across(w, w.Wood, end, -S.Half, S.Half);
        }

        /// The polished shelf along the wall under the windows, with a gold line, cup holders and reading lamps.
        void Ledge(CabinWork w, float d0, float d1, int s)
        {
            float F = w.F, y = F + (S.U < 0.55f ? 0.50f : 0.60f); int n = Mathf.CeilToInt((d1 - d0) / 0.7f); for (int i = 0; i < n; i++) { float a = Mathf.Lerp(d0, d1, i / (float)n), b = Mathf.Lerp(d0, d1, (i + 1f) / n), x0 = InsideAt(a, y), x1 = InsideAt(b, y); const float deep = 0.13f; Pane4(w.K, w.Wood, V(s * x0, y, S.Z(a)), V(s * (x0 - deep), y, S.Z(a)), V(s * (x1 - deep), y, S.Z(b)), V(s * x1, y, S.Z(b)), Vector3.up); Pane4(w.K, w.Wood, V(s * (x0 - deep), y - 0.07f, S.Z(a)), V(s * (x0 - deep), y, S.Z(a)), V(s * (x1 - deep), y, S.Z(b)), V(s * (x1 - deep), y - 0.07f, S.Z(b)), V(-s, 0, 0)); w.K.Tube(w.Gold, V(s * (x0 - deep), y, S.Z(a)), V(s * (x1 - deep), y, S.Z(b)), 0.006f, 5, false); if (i % 2 == 0) { float m = (a + b) / 2, xm = InsideAt(m, y) - 0.065f; w.K.Tube(w.Gold, V(s * xm, y + 0.001f, S.Z(m)), V(s * xm, y + 0.006f, S.Z(m)), 0.040f, 14); w.K.Tube(w.Black, V(s * xm, y + 0.004f, S.Z(m)), V(s * xm, y + 0.008f, S.Z(m)), 0.033f, 14); } }
        }

        /// The Caravan, the King Air and the CJ4: too low to stand up in, so you go through them bent over.
        void SmallCabin(CabinWork w)
        {
            float F = w.F, back = BackD; Collar(w, back - 0.01f); bool work = S.BigDoor > 0; float end = S.CabinTo > 0 ? S.CabinTo : work ? S.BigDoor + 0.95f : S.Id == "kingair" ? 10.15f : S.Doors[0] + (S.Id == "lear" ? 4.9f : 5.4f); Shell(w, back - 0.03f, end, false); Across(w, work ? w.Shade : w.Wood, end, -S.Half, S.Half); float seatTall = work ? 0.86f : 0.88f; w.C.Spots.Add(new AirCabin.Spot { Kind = "pit", Say = "Take the controls", At = V(0, F, S.Z(back + 0.05f)), Near = 0.8f });
            float X(float d, float wide) => InsideAt(d, F + 0.45f) - wide / 2 - 0.09f; Walk(w, -0.08f, 0.08f, back + 0.10f, end - 0.30f);
            if (work)
            {
                // Nine seats, one on the left and two on the right, and the wide door at the back with its steps.
                int row = 0; if (Airline.Freight(S)) { float fx = InsideAt(back + 1.5f, F + 0.5f) - 0.10f; foreach (int s in new[] { -1, 1 }) Freight(w, s < 0 ? -fx : 0.30f, s < 0 ? -0.30f : fx, back + 0.45f, S.BigDoor - 0.55f); } else for (float d = back + 0.62f; d < S.BigDoor - 0.45f; d += 0.84f) { row++; Pads(w, V(-X(d, 0.42f), F, S.Z(d)), 0.42f, seatTall, row + "A", -1); Pads(w, V(X(d, 0.42f), F, S.Z(d)), 0.42f, seatTall, row + "C", 1); }
                float o = S.BigDoor, x = InsideAt(o, F + 0.6f); w.K.Box(w.Red, V(-x + 0.05f, F + 0.62f, S.Z(o) + 0.3f), V(0.03f, 0.03f, 0.16f), 0, 0.5f, true, true); for (int i = 0; i < 3; i++) w.K.Box(w.Hard, V(0.38f, F + 0.17f + i % 2 * 0.02f, S.Z(o + 0.55f - i * 0.36f)), V(0.44f, 0.34f - i * 0.05f, 0.30f), i * 9 - 6, 0.5f); for (int i = 0; i < 5; i++) { float y = F + 0.15f + i * 0.2f; w.K.Tube(w.Trim, V(0.12f, y, S.Z(o - 0.42f)), V(0.62f, y, S.Z(o - 0.42f)), 0.006f, 4, false); } for (int i = 0; i < 4; i++) w.K.Tube(w.Trim, V(0.14f + i * 0.155f, F + 0.05f, S.Z(o - 0.42f)), V(0.14f + i * 0.155f, F + 1.02f, S.Z(o - 0.42f)), 0.006f, 4, false);
                w.C.Spots.Add(new AirCabin.Spot { Kind = "out", Say = "Climb out", At = V(-0.25f, F, S.Z(o)), Near = 0.8f, Yaw = -90 }); w.C.Start = V(0, F, S.Z(o)); w.C.StartYaw = 0; w.K.Box(w.Hard, V(0, F + 0.004f, S.Z(o)), V(0.9f, 0.008f, 1.2f), 0, 0.5f); return;
            }
            bool king = S.Id == "kingair"; float door = S.Doors[0]; Way(w, door, -1, true); w.C.Start = V(0, F, S.Z(door)); w.C.StartYaw = king ? 0 : 180; if (!king) Walk(w, -0.30f, 0.08f, door - 0.12f, door + 0.12f);
            // Chairs in fours round a table, a cabinet with decanters by the front, a curtain and the seat with a lid at the back.
            float d0 = king ? back + 0.95f : door + DoorHalf + 0.35f; int fours = king ? 2 : 1; for (int f4 = 0; f4 < fours; f4++) { float a = d0 + f4 * 1.92f; foreach (int s in new[] { -1, 1 }) { Club(w, V(s * X(a, 0.40f), F, S.Z(a)), 180, 0.40f, seatTall, null); Club(w, V(s * X(a, 0.40f), F, S.Z(a + 1.24f)), 0, 0.40f, seatTall, null); Table(w, V(s * (X(a, 0.40f) + 0.06f), F - 0.12f, S.Z(a + 0.62f)), 0.42f, 0.40f, s, (f4 + s) % 2 != 0); } }
            bool lavs = end - door > 4; if (!king && lavs) foreach (int s in new[] { -1, 1 }) Club(w, V(s * X(d0 + 2.1f, 0.40f), F, S.Z(d0 + 2.1f)), 0, 0.40f, seatTall, null); foreach (int s in new[] { -1, 1 }) Ledge(w, king ? back + 0.3f : door + DoorHalf + 0.1f, king ? door - DoorHalf - 0.05f : end - 0.9f, s);
            float cab = king ? back + 0.34f : door + 0.02f, bx = InsideAt(cab, F + 0.4f) - 0.20f; w.K.Box(w.Wood, V(bx, F + 0.42f, S.Z(cab)), V(0.38f, 0.84f, 0.40f), 0, 0.5f); w.K.Box(w.Gold, V(bx, F + 0.84f, S.Z(cab)), V(0.39f, 0.010f, 0.41f), 0, 0.5f, true, true); for (int i = 0; i < 3; i++) { var c = V(bx - 0.10f + i * 0.09f, F + 0.845f, S.Z(cab)); w.K.Tube(w.Glass, c, c + V(0, 0.12f, 0), 0.034f, 10, true, 0.028f); w.K.Tube(w.Cushion, c + V(0, 0.002f, 0), c + V(0, 0.06f, 0), 0.030f, 10); w.K.Tube(w.Glass, c + V(0, 0.12f, 0), c + V(0, 0.17f, 0), 0.012f, 8, true, 0.018f); } w.C.Spots.Add(new AirCabin.Spot { Kind = "galley", Say = "Pour a drink", At = V(bx - 0.3f, F, S.Z(cab)), Near = 0.55f });
            if (!lavs) return; float lav = end - 0.42f, lx = king ? 0.36f : 0.30f; w.K.Box(w.Wood, V(lx, F + 0.21f, S.Z(lav)), V(0.46f, 0.42f, 0.44f), 0, 0.5f); w.K.Box(w.Leather, V(lx, F + 0.44f, S.Z(lav)), V(0.44f, 0.06f, 0.42f), 0, 0.5f, true, true); for (int i = 0; i < 6; i++) w.K.Tube(w.Shade, V(0.60f - i * 0.035f, F + 0.06f, S.Z(lav - 0.34f) + (i % 2) * 0.03f), V(0.60f - i * 0.035f, F + 1.18f, S.Z(lav - 0.34f) + (i % 2) * 0.03f), 0.022f, 6, false); w.K.Tube(w.Gold, V(-0.1f, F + 1.19f, S.Z(lav - 0.33f)), V(0.62f, F + 1.19f, S.Z(lav - 0.33f)), 0.010f, 6); w.C.Spots.Add(new AirCabin.Spot { Kind = "bath", Say = "Use the bathroom", At = V(0.05f, F, S.Z(lav)), Near = 0.45f });
        }

        /// The frame round the body where the pilots' part meets the cabin.
        void Collar(CabinWork w, float d)
        {
            Section(d, out float top, out float low, out float half); const int N = 28; float mid = (top + low) / 2, a = half, b = (top - low) / 2; foreach (int e in new[] { -1, 1 }) for (int i = 0; i < N; i++) { float t0 = (-125 + 250f * i / N) * Mathf.Deg2Rad, t1 = (-125 + 250f * (i + 1) / N) * Mathf.Deg2Rad; Vector3 At(float t, float inset) => V((a - inset) * Mathf.Sin(t), mid + (b - inset) * Mathf.Cos(t), S.Z(d) + e * 0.018f); Pane4(w.K, w.Shade, At(t0, 0.02f), At(t0, 0.10f), At(t1, 0.10f), At(t1, 0.02f), V(0, 0, e)); }
            float step = Eye.y - 1.22f * Room.y; if (step > w.F) { float x = InsideAt(d, w.F + 0.1f); w.K.Box(w.Shade, V(0, (step + w.F) / 2 - 0.02f, S.Z(d)), V(x * 2, step - w.F + 0.06f, 0.05f), 0, 0.5f); w.K.Box(w.Metal, V(0, step, S.Z(d)), V(x * 1.6f, 0.012f, 0.07f), 0, 0.5f); }
            for (int i = 0; i < N; i++) { float t0 = (-125 + 250f * i / N) * Mathf.Deg2Rad, t1 = (-125 + 250f * (i + 1) / N) * Mathf.Deg2Rad; Vector3 At(float t) => V((a - 0.10f) * Mathf.Sin(t), mid + (b - 0.10f) * Mathf.Cos(t), S.Z(d)); w.K.Tube(w.Shade, At(t0), At(t1), 0.018f, 6, false); }
        }

        /// A simple padded seat with a belt.
        void Pads(CabinWork w, Vector3 at, float wide, float tall, string name, float look)
        {
            Padded(w.K, w.Seat, at, 0, wide, 0.96f, tall, 0.03f); w.K.Box(w.Trim, at + V(0, 0.80f * tall, -0.215f), V(wide * 0.9f, 0.03f, 0.012f), 0, 0.5f, true, true); w.K.Box(w.Black, at + V(0.02f, 0.47f * tall, -0.02f), V(wide * 0.8f, 0.006f, 0.035f), 14, 0.5f); w.K.Box(w.Metal, at + V(0.02f, 0.475f * tall, -0.02f), V(0.05f, 0.012f, 0.04f), 14, 0.5f); foreach (int s in new[] { -1, 1 }) w.K.Box(w.Hard, at + V(s * wide * 0.36f, 0.14f, -0.03f), V(0.025f, 0.28f, 0.36f), 0, 0.5f, false);
            w.C.Seats++; w.C.Spots.Add(new AirCabin.Spot { Kind = "seat", Say = "Sit in " + name, At = at, Look = V(look, 0, 1), Near = 1.2f });
        }

        /// The two little ones: nobody walks in them. You climb over the wing into a seat; the others are behind you.
        void BackSeats(CabinWork w)
        {
            if (S.Bubble) { w.C.Start = V(0, w.F, S.Z(S.EyeD + 0.2f)); w.C.Tall = 0.9f; w.C.Spots.Add(new AirCabin.Spot { Kind = "seat", Say = "Sit down", At = w.C.Start, Look = V(0, 0, 1), Near = 9 }); w.K.Box(w.Hard, V(0, w.F - 0.2f, S.Z(S.EyeD)), V(0.02f, 0.01f, 0.02f)); w.Lit.Box(w.Warm, V(0, w.F - 0.2f, S.Z(S.EyeD)), V(0.01f, 0.01f, 0.01f)); return; } float F = w.F, back = BackD; bool six = S.Id is "baron" or "kestrel", none = S.Id == "a5"; float a = back + (six ? 0.42f : 0.50f), end = none ? back + 0.55f : a + (six ? 1.42f : 0.48f); Shell(w, back - 0.03f, end, false); Collar(w, back - 0.01f); Across(w, w.Shade, end, -S.Half, S.Half); w.C.Tall = 0.95f; float X(float d) => InsideAt(d, F + 0.4f) - 0.215f - 0.05f;
            if (S.Tandem) Pads(w, V(0, F, S.Z(a)), 0.42f, 0.78f, "the back", 0); else if (!none) foreach (int s in new[] { -1, 1 }) { Pads(w, V(s * X(a), F, S.Z(a)), 0.42f, 0.78f, s < 0 ? "the back left" : "the back right", s); if (six) Pads(w, V(s * X(a + 0.95f), F, S.Z(a + 0.95f)), 0.40f, 0.76f, s < 0 ? "the last row" : "the last row", s); } foreach (var s in w.C.Spots) s.Near = 9; w.C.Start = V(0, F, S.Z(a));
            for (int i = 0; i < 2; i++) w.K.Box(i == 0 ? w.Trim : w.Hard, V(-0.16f + i * 0.30f, F + 0.13f, S.Z(end - 0.16f)), V(0.26f, 0.26f, 0.20f), i * 14 - 8, 0.5f);
        }
    }
}
