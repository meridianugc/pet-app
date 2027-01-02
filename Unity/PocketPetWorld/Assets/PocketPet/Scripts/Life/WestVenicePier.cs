using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Venice Fishing Pier: the long thin concrete pier at the end of Washington Boulevard, with the round head where everyone fishes.
    public static partial class West
    {
        public const float FishX = WashX, FishHalf = 3.4f, FishY = 4.4f, FishFoot = -46, FishMouth = -14.5f, FishR = 13, FishZ = -322, FishNeck = FishZ + 12.4f;

        /// The rails as short straight runs: along both sides, then round the head.
        public static List<(Vector2 a, Vector2 b)> FishRails()
        {
            var l = new List<(Vector2, Vector2)>(); float lat = FishHalf - 0.15f, r = FishR - 0.2f; foreach (int e in new[] { -1, 1 }) l.Add((new Vector2(FishX + e * lat, FishFoot), new Vector2(FishX + e * lat, FishZ + Mathf.Sqrt(r * r - lat * lat))));
            // Round from one side of the neck to the other, by way of the sea.
            float open = Mathf.Asin(lat / r), from = Mathf.PI / 2 + open, to = Mathf.PI * 2.5f - open; const int N = 40; Vector2 C(int i) { float a = Mathf.Lerp(from, to, i / (float)N); return new Vector2(FishX + Mathf.Cos(a) * r, FishZ + Mathf.Sin(a) * r); }
            for (int i = 0; i < N; i++) l.Add((C(i), C(i + 1))); return l;
        }

        static void PlanFishPier(Abroad.Land l)
        {
            const float X = FishX, Y = FishY; l.Decks.Add(Deck("Venice Fishing Pier", FishHalf, 0, new[] { new Vector3(X, 0, FishMouth), new Vector3(X, 0.3f, FishMouth - 3), new Vector3(X, Y, FishFoot) })); l.Decks.Add(Deck("Venice Fishing Pier", FishHalf, 0, new[] { new Vector3(X, Y, FishFoot + 0.4f), new Vector3(X, Y, FishZ) }));
            for (float z = FishR - 0.5f; z > -FishR; z -= 2) { float near = Mathf.Min(Mathf.Abs(z), Mathf.Abs(z - 2)); if (z > 0 && z < 2) near = 0; float half = Mathf.Sqrt(Mathf.Max(1, FishR * FishR - near * near)); l.Decks.Add(Deck("Venice Fishing Pier", half, 0, new[] { new Vector3(X, Y, FishZ + z + 0.2f), new Vector3(X, Y, FishZ + Mathf.Max(z - 2, -FishR)) })); }
            foreach (var (p, q) in FishRails()) { int n = Mathf.Abs(p.x - q.x) < 0.01f ? 1 : 5; for (int i = 0; i < n; i++) { Vector2 a = Vector2.Lerp(p, q, i / (float)n), b = Vector2.Lerp(p, q, (i + 1f) / n); l.Solid(W(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 0.1f, Mathf.Min(a.y, b.y) - 0.1f, Mathf.Max(a.x, b.x) + 0.1f, Mathf.Max(a.y, b.y) + 0.1f)), Y - 1.2f, 30); } }
            // Under the ramp it's closed where you can't stand up, and the ramp has its own low walls.
            for (float z = FishMouth - 3; z > FishFoot; z -= 2) { float y = Mathf.Lerp(0.3f, Y, (FishMouth - 3 - z) / (FishMouth - 3 - FishFoot)); if (y > 1.1f && y < 3) l.Solid(W(Rect.MinMaxRect(X - FishHalf, z - 2, X + FishHalf, z)), -2, y - 0.75f); if (z > FishFoot + 0.1f) foreach (int e in new[] { -1, 1 }) l.Solid(W(Rect.MinMaxRect(X + e * (FishHalf - 0.15f) - 0.12f, Mathf.Max(z - 2, FishFoot), X + e * (FishHalf - 0.15f) + 0.12f, z)), y - 0.7f, 30); }
        }
        static void PlanFishMap(System.Action<string, int, float, float, float, float> M)
        {
            M("#CFC8BA", 4, FishX - FishHalf, FishZ, FishX + FishHalf, FishMouth); for (float z = -12; z < 12; z += 4) { float h = Mathf.Sqrt(FishR * FishR - (z + 2) * (z + 2)); M("#CFC8BA", 4, FishX - h, FishZ + z, FishX + h, FishZ + z + 4); }
        }
        /// Kept clear on Ocean Front Walk, in front of the way up.
        public static bool FishWay(float x) => Mathf.Abs(x - FishX) < FishHalf + 1.6f;
    }

    public partial class Town
    {
        IEnumerator FishPierSteps()
        {
            const float X = West.FishX, Y = West.FishY, H = West.FishHalf, Z = West.FishZ, R = West.FishR, M = West.FishMouth; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(X - R, Z - R, X + R, M)); fronts.Pick = WestPick;
            var deck = Sf("concrete", "#D3CCBE"); var slab = Sf("concrete", "#BDB5A6"); var pile = Sf("concrete", "#A49C8E"); var joint = Pt("#8F887B", 0.2f); var steel = Pt("#7E98A0", 0.6f); var wood = Sf("timber", "#9A7B58"); Vector2 U(float x, float z) => new Vector2(x, z) / 3;
            void Floor(float z0, float y0, float z1, float y1) => k.Quad(deck, V(X - H, y0, z1), V(X - H, y1, z0), V(X + H, y1, z0), V(X + H, y0, z1), U(X - H, z1), U(X - H, z0), U(X + H, z0), U(X + H, z1));
            // The way up from the walk, its two walls, then the long deck in spans on single round columns.
            k.Quad(deck, V(X - H, 0.3f, M - 3), V(X - H, 0.035f, M), V(X + H, 0.035f, M), V(X + H, 0.3f, M - 3), U(0, 0), U(0, 3), U(7, 3), U(7, 0)); k.Quad(deck, V(X - H, Y, West.FishFoot), V(X - H, 0.3f, M - 3), V(X + H, 0.3f, M - 3), V(X + H, Y, West.FishFoot), U(0, 0), U(0, 29), U(7, 29), U(7, 0));
            float Ramp(float z) => z > M - 3 ? 0.3f : Mathf.Lerp(0.3f, Y, (M - 3 - z) / (M - 3 - West.FishFoot));
            const int N = 14; for (int i = 0; i < N; i++) { float z0 = Mathf.Lerp(M - 3, West.FishFoot, i / (float)N), z1 = Mathf.Lerp(M - 3, West.FishFoot, (i + 1f) / N), y0 = Ramp(z0), y1 = Ramp(z1), low = y1 < 3 ? -0.5f : y0 - 0.55f; foreach (int e in new[] { -1, 1 }) { k.Block(slab, V(X + e * (H - 0.1f), low, (z0 + z1) / 2), V(0.24f, y0 - low - 0.02f, z0 - z1 + 0.01f)); Rail(V(X + e * (H - 0.15f), y0, z0), V(X + e * (H - 0.15f), y1, z1)); } }
            // Its underside, and a wall across where there's no more headroom.
            k.Quad(slab, V(X + H, Y - 0.4f, West.FishFoot), V(X + H, -0.1f, M - 3), V(X - H, -0.1f, M - 3), V(X - H, Y - 0.4f, West.FishFoot), U(0, 0), U(0, 29), U(7, 29), U(7, 0)); { float z = M - 3; while (Ramp(z) < 3) z -= 0.25f; k.Block(slab, V(X, -0.5f, z + 0.1f), V(H * 2, Ramp(z) + 0.1f, 0.25f)); }
            yield return null;
            void Rail(Vector3 a, Vector3 b) { foreach (float y in new[] { 0.16f, 0.36f, 0.56f, 0.76f }) k.Tube(steel, a + Vector3.up * y, b + Vector3.up * y, 0.018f, 5, false); k.Tube(steel, a + Vector3.up * 1.06f, b + Vector3.up * 1.06f, 0.045f, 7, false); int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 2.4f)); for (int i = 0; i <= n; i++) k.Block(steel, Vector3.Lerp(a, b, i / (float)n), V(0.07f, 1.06f, 0.07f)); }
            float end = West.FishNeck; int span = 0; for (float z = West.FishFoot; z > end + 0.1f; z -= 15, span++)
            {
                float z1 = Mathf.Max(z - 15, end), c = (z + z1) / 2, bed = West.Ground(X, z1) - 1; Floor(z, Y, z1, Y); k.Box(slab, V(X, Y - 0.24f, c), V(H * 2, 0.44f, z - z1), 0, 0.5f, false, true); foreach (int e in new[] { -1, 1 }) k.Box(slab, V(X + e * 1.9f, Y - 0.75f, c), V(0.5f, 0.6f, z - z1), 0, 0.5f, true, true); k.Box(joint, V(X, Y + 0.004f, z), V(H * 2 - 0.4f, 0.012f, 0.06f), 0, 0.5f, true, true);
                if (z1 > end + 1) { k.Box(pile, V(X, Y - 1.3f, z1), V(H * 2 - 0.9f, 0.7f, 1.5f), 0, 0.5f, true, true); k.Cyl(pile, V(X, bed, z1), 0.75f, Y - 1.6f - bed, 18); k.Cyl(Pt("#4C5347", 0.15f), V(X, -1.6f, z1), 0.79f, 1.5f, 18); } yield return null;
            }
            // The head: a round slab on a ring of columns.
            k.Cyl(slab, V(X, Y - 0.6f, Z), R, 0.59f, 48); { const int S = 48; Vector3 E(int i) { float a = i * Mathf.PI * 2 / S; return V(X + Mathf.Cos(a) * (R - 0.02f), Y, Z + Mathf.Sin(a) * (R - 0.02f)); } var o = V(X, Y, Z); for (int i = 0; i < S; i++) { Vector3 a = E(i), b = E(i + 1); k.Quad(deck, o, b, a, o, U(o.x, o.z), U(b.x, b.z), U(a.x, a.z), U(o.x, o.z)); } }
            for (int i = 0; i < 8; i++) { float a = (i + 0.5f) * Mathf.PI / 4; var p = V(X + Mathf.Cos(a) * 9, 0, Z + Mathf.Sin(a) * 9); float bed = West.Ground(p.x, p.z) - 1; k.Cyl(pile, V(p.x, bed, p.z), 0.6f, Y - 0.6f - bed, 14); k.Cyl(Pt("#4C5347", 0.15f), V(p.x, -1.6f, p.z), 0.64f, 1.5f, 14); } yield return null;
            // A compass rose let into its middle, the rails.
            k.Ring(Pt("#2E6F86", 0.4f), V(X, Y + 0.008f, Z), 3.2f, 0.07f, 40); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4, w = 0.24f, len = i % 2 == 0 ? 3 : 1.9f; Vector3 D(float t, float q) => V(X + Mathf.Sin(t) * q, Y + 0.012f, Z + Mathf.Cos(t) * q); k.Quad(Pt(i % 2 == 0 ? "#2E6F86" : "#D08A3A", 0.4f), D(0, 0), D(a - w, len * 0.32f), D(a, len), D(a + w, len * 0.32f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            int run = 0; foreach (var (a, b) in West.FishRails()) { if ((b - a).magnitude > 20) for (float t = 0; t < 1; t += 0.1f) Rail(P(Vector2.Lerp(a, b, t)), P(Vector2.Lerp(a, b, t + 0.1f))); else Rail(P(a), P(b)); if (++run % 10 == 0) yield return null; } Vector3 P(Vector2 p) => V(p.x, Y, p.y);
            // The name at the foot, lamps all the way out.
            foreach (int e in new[] { -1, 1 }) { k.Block(slab, V(X + e * (H + 0.45f), 0, M - 0.6f), V(0.7f, 2.6f, 0.7f)); k.Block(Pt("#2E6F86", 0.4f), V(X + e * (H + 0.45f), 2.6f, M - 0.6f), V(0.9f, 0.16f, 0.9f)); Spot(V(X + e * (H + 0.45f), 0, M - 0.6f), 0.42f); k.Tube(steel, V(X + e * (H + 0.45f), 2.7f, M - 0.6f), V(X + e * (H + 0.45f), 4.5f, M - 0.6f), 0.07f, 8); } k.Box(Pt("#2E6F86", 0.4f), V(X, 4.5f, M - 0.6f), V(H * 2 + 1.4f, 1, 0.16f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) Sign(V(X, 4.5f, M - 0.6f + e * 0.1f), e > 0 ? 0 : 180, "VENICE FISHING PIER", "#F7F5EF", 6.6f, 0.62f, root);
            for (float z = -62; z > end; z -= 24) { int e = (int)(-z / 24) % 2 == 0 ? 1 : -1; GlobeLamp(k, V(X + e * (H - 0.5f), Y, z), 4.4f); } foreach (float a in new[] { 0.3f, 1.9f, 3.4f, 4.5f, 5.5f }) GlobeLamp(k, V(X + Mathf.Cos(a) * 7.5f, Y, Z + Mathf.Sin(a) * 7.5f), 4.4f); yield return null;
            // Tables with a tap for cleaning fish.
            foreach (var (x, z) in new[] { (X + 2.5f, -130f), (X - 2.5f, -215f), (X - 6.5f, Z - 6) }) { var c = V(x, Y, z); k.Box(steel, c + V(0, 0.92f, 0), V(0.75f, 0.06f, 1.7f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Block(slab, c + V(0, 0, e * 0.55f), V(0.5f, 0.9f, 0.16f)); k.Tube(steel, c + V(0, 0.95f, 0), c + V(0, 1.3f, 0), 0.02f, 6); k.Tube(steel, c + V(0, 1.3f, 0), c + V(0.16f, 1.24f, 0), 0.02f, 6); Solids.Add(new Rect(x - 0.4f, z - 0.88f, 0.8f, 1.76f)); }
            // People along the rail with their rods out over the water.
            var spots = new List<(Vector3 at, float yaw)>(); for (int i = 0; i < 8; i++) { int e = i % 2 == 0 ? 1 : -1; spots.Add((V(X + e * (H - 0.75f), Y, -148 - i * 19.5f), e * 90)); } for (int i = 0; i < 9; i++) { float a = Mathf.PI + 0.1f + i * 0.37f; spots.Add((V(X + Mathf.Cos(a) * (R - 0.85f), Y, Z + Mathf.Sin(a) * (R - 0.85f)), 90 - a * Mathf.Rad2Deg)); }
            for (int i = 0; i < spots.Count; i++) { if (i % 5 == 3) continue; SeatAt(spots[i].at, spots[i].yaw, Rest.Stand); }
            fronts.Details.Add(d =>
            {
                string[] pail = { "#F4F1E8", "#F0B03C", "#2F6FA8", "#C8382C" }; for (int i = 0; i < spots.Count; i++) { var (at, yaw) = spots[i]; var q = Quaternion.Euler(0, yaw, 0); var a = at + q * V(0.55f, 0.05f, 0.1f); var tip = at + q * V(0.75f, 2.7f, 2.6f); d.Tube(Pt("#2B2E33", 0.6f), a, tip, 0.018f, 5, true, 0.005f); d.Tube(Pt("#E8ECEE", 0.5f), tip, V(tip.x, -0.8f, tip.z) + q * V(0, 0, 1.5f), 0.004f, 3, false); d.Cyl(Pt(pail[i % 4], 0.4f), at + q * V(-0.6f, 0, -0.1f), 0.14f, 0.32f, 12, true, 0.5f, 0.17f); if (i % 3 == 0) { var c = at + q * V(1.1f, 0, -0.1f); d.Box(Pt(i % 2 == 0 ? "#C8202F" : "#2F6FA8", 0.4f), c + V(0, 0.18f, 0), V(0.5f, 0.34f, 0.32f), yaw, 0.5f, true, true); d.Box(Pt("#F7F5EF", 0.4f), c + V(0, 0.38f, 0), V(0.52f, 0.06f, 0.34f), yaw, 0.5f, true, true); } }
                var p = PenAt(d, V(0, Y, 0)); for (float z = -75; z > end + 12; z -= 32) { Bench(p, X - H + 0.75f, z, 90); Bench(p, X + H - 0.75f, z - 15, 270); Bin(d, V(X - H + 0.6f, Y, z - 2)); } foreach (int e in new[] { -1, 1 }) Bench(p, X + e * 4.6f, Z, e * 90);
            });
            var close = CloseFrontsSteps(fronts, k, lit, "Venice Fishing Pier"); while (close.MoveNext()) yield return null;
        }
    }
}
