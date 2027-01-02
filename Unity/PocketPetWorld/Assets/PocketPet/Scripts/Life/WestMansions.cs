using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Beverly Hills, Bel Air and Hancock Park: which homes are mansions, what stops you there, and their gardens. In the flats the lawns lie open
    /// to the street, as they do there; in Bel Air, and at every third house, tall hedges and iron gates stand in front. The houses are in Mansions.cs.
    public partial class Town
    {
        static bool InBeverly(float x, float z) => z > 1572 && z < 1872 && x < -660 && x > -1050;
        static bool Mansion(West.Home h)
        {
            float x = h.At.x, z = h.At.z; if (h.Hill || !h.City || WestEstate.ForSale(h.At) != null || WestEstate.CourtAt(h.At) != null) return false;
            return InBeverly(x, z) || x < -1050 && x > -1090 && z > 1035 && z < 1900 || x > -650 && x < -538 && z > 1940 && z < 2495;
        }
        public static int MansionKindOf(West.Home h) => Mansion(h) ? MansionKind(h) : -1;
        /// No two alike side by side, nor face to face.
        static int MansionKind(West.Home h) { int a = Mathf.RoundToInt((h.At.x + h.At.z * 1.02f) / 23.6f); return ((a + (Mathf.Abs(h.Turn) < 1 ? 3 : 0)) % Mansions.Kinds + Mansions.Kinds) % Mansions.Kinds; }
        static float MansionFlip(West.Home h) => h.N / 3 % 2 == 0 ? 1 : -1;
        static bool MansionGates(West.Home h) => h.At.x < -1050 || h.N % 3 == 0;
        static Vector3 MansionDoor(West.Home h) => V(MansionFlip(h) * Mansions.Mid, 0, Mansions.DoorZ[MansionKind(h)] + 0.3f);

        IEnumerator MansionSteps(West.Home h)
        {
            int n = h.N, kind = MansionKind(h); float m = MansionFlip(h), mid = Mansions.Mid; HillHousePaints(); var dusk = HillHouses.Dusk; HillHouses.Dusk = null; var k = new Kit { Chart = true }; var lit = new Kit(); foreach (var _ in Mansions.Build(k, lit, dusk, kind, n, m)) yield return null;
            void Stop(float x0, float x1, float z0, float z1, float top) { var r = Rect.MinMaxRect(Mathf.Min(m * x0, m * x1), z0, Mathf.Max(m * x0, m * x1), z1); Solids.Add(r); if (top > 3) { Roofs.Add((r, top)); Map.Add((r, Shapes.Hex("#EFE9DD"), 3)); } } void Post(float x, float z, float r) => Spot(V(m * x, 0, z), r);
            float H = Mansions.High[kind] + 2; switch (kind)
            {
                case 0: Stop(-10.5f, 4.1f, -13.6f, -1.8f, H); Stop(4.1f, 10.6f, -12.4f, -2.4f, 5); foreach (float x in new[] { -2.9f, -1.35f, 1.35f, 2.9f }) Post(mid + x, 0.3f, 0.3f); break;
                case 1: Stop(-10.5f, 4.1f, -13.6f, -1.7f, H); Stop(4.1f, 10.6f, -12.4f, -2.5f, 5); Stop(mid - 1.75f, mid + 1.75f, -1.7f, -1.2f, 0); foreach (float e in new[] { -2.3f, 2.3f }) Post(mid + e, -0.5f, 0.4f); break;
                case 2: Stop(-10.5f, 4.1f, -13.6f, -3.3f, H); Stop(-10.5f, mid - 3.9f, -3.3f, -1.5f, H); Stop(mid + 3.9f, 4.1f, -3.3f, -1.5f, H); Stop(4.1f, 10.6f, -12.2f, -2.5f, 5); foreach (float x in new[] { -3.75f, -1.25f, 1.25f, 3.75f }) Post(mid + x, -1.7f, 0.22f); foreach (float e in new[] { -3f, 3 }) Post(mid + e, -0.6f, 0.36f); break;
                case 3: Stop(-10.5f, 4.1f, -13.6f, -1.9f, H); Stop(4.1f, 10.6f, -12.2f, -2.5f, 5); Stop(-10.05f, -4.55f, -1.9f, -0.9f, 0); Stop(-1.45f, 2.85f, -1.9f, -1.45f, 0); Stop(mid - 1.5f, mid - 0.85f, -1.9f, -1, 0); Stop(mid + 0.85f, mid + 1.5f, -1.9f, -1, 0); Stop(-11.1f, -10.5f, -9.5f, -8.5f, 0); break;
                case 4: Stop(-10.5f, 10.6f, -13.6f, -2.1f, H); Stop(-10.5f, -10, -14.2f, -0.9f, 0); Stop(mid + 1.7f, mid + 2.3f, -2.1f, -0.5f, 0); Stop(-10.03f, -4.67f, -0.68f, 0.68f, 0); break;
                default: Stop(-10.5f, 4.1f, -13.6f, -1.7f, H); Stop(4.1f, 10.6f, -12.4f, -2.4f, 5); Stop(mid - 1.55f, mid + 1.55f, -1.7f, -1.15f, 0); foreach (float e in new[] { -1.28f, 1.28f }) Post(mid + e, -0.9f, 0.14f); foreach (float e in new[] { -2.1f, 2.1f }) Post(mid + e, -0.25f, 0.4f); break;
            }
            lit.Build(root, "House lights", false, true); LitAfterDark(dusk, root, "Windows after dark"); var up = Steps(k, root, "Mansion"); while (up.MoveNext()) yield return null;
        }

        /// Clipped green: a box of leaves, a cone, a ball on a stem.
        static Material MansionLeaf(int n) => LeafMat(n % 3 == 0 ? "3F6E36" : n % 3 == 1 ? "47703A" : "38602F");
        static void Topiary(Kit k, Vector3 at, int seed, float s)
        {
            k.Cyl(Sf("ashlar", "#D9D2C2"), at, 0.26f * s, 0.42f * s, 12, true, 0.5f, 0.32f * s); var leaf = MansionLeaf(seed); var p = at + Vector3.up * 0.4f * s; if (seed % 2 == 0) { for (int i = 0; i < 4; i++) k.Cyl(leaf, p + Vector3.up * i * 0.42f * s, (0.36f - i * 0.075f) * s, 0.46f * s, 10, true, 0.5f, (0.27f - i * 0.08f) * s); }
            else { k.Cyl(Pt("#5A4232", 0.1f), p, 0.035f * s, 1.5f * s, 6); foreach (var (y, r) in new[] { (0.15f, 0.34f), (0.9f, 0.26f), (1.45f, 0.19f) }) { k.Dome(leaf, p + Vector3.up * y * s, r * s, r * s, 11, 4); k.Cyl(leaf, p + Vector3.up * (y - r * 0.7f) * s, r * 0.55f * s, r * 0.7f * s, 11, false, 0.5f, r * s); } }
        }
        static void BoxHedge(Kit k, float x0, float x1, float z0, float z1, float high, int n) => k.Block(MansionLeaf(n), V((x0 + x1) / 2, -0.05f, (z0 + z1) / 2), V(Mathf.Abs(x1 - x0), high + 0.05f, Mathf.Abs(z1 - z0)));

        IEnumerator MansionGardenSteps(West.Home h)
        {
            int n = h.N, kind = MansionKind(h); float m = MansionFlip(h), gap = h.Gap, mid = Mansions.Mid, zf = Mansions.DoorZ[kind]; bool gates = MansionGates(h); var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(-11.4f, -2, 11.4f, gap)); fronts.Pick = WestPick; var stone = Sf("ashlar", "#D9D2C2"); var iron = Pt("#1E2124", 0.45f); var glow = Shapes.Glow(Shapes.Hex("#FFE0A8"));
            Rect R(float a, float b, float z0, float z1) => Rect.MinMaxRect(Mathf.Min(m * a, m * b), z0, Mathf.Max(m * a, m * b), z1); void Bar(float a, float b, float z0, float z1) => Solids.Add(R(a, b, z0, z1));
            // Lawn to the sidewalk, a drive in stone or brick, a path to the door with low box along it.
            var lawn = Sf("grass", n % 2 == 0 ? "#6FA045" : "#79A84C"); var drive = kind == 4 ? Sf("slabs", "#DAD5CA") : kind == 3 ? Sf("brick", "#A9644C", 1) : Sf("cobble", "#CBBCA2") ?? Sf("slabs", "#CBBCA2"); k.Ground(lawn, Rect.MinMaxRect(-11.5f, -27, 11.5f, gap - 0.03f), 0.03f); k.Ground(drive, R(4.35f, 10.6f, -2.6f, gap + 0.3f), 0.05f); foreach (float x in new[] { 4.25f, 10.7f }) k.Block(stone, V(m * x, 0, (gap - 2.6f) / 2), V(0.18f, 0.1f, gap + 2.5f)); k.Ground(kind == 3 ? drive : Sf("slabs", "#DDD5C4"), R(mid - 1.05f, mid + 1.05f, zf, gap + 0.3f), 0.055f); k.Ground(kind == 3 ? drive : Sf("slabs", "#DDD5C4"), R(mid + 1, 4.3f, 1.1f, 2.2f), 0.054f); k.Ground(Sf("slabs", "#DDD5C4"), Rect.MinMaxRect(-10.6f, -16.6f, 10.6f, -13.5f), 0.05f); yield return null;
            float s0 = kind == 0 ? 1.35f : kind == 4 ? 1.4f : 0.9f, zs = gap - (gates ? 1.3f : 0.35f); foreach (int e in new[] { -1, 1 }) { if (e < 0) { BoxHedge(k, m * (mid - 1.45f), m * (mid - 1.1f), s0, zs, 0.5f, n); Bar(mid - 1.45f, mid - 1.1f, s0, zs); } else { BoxHedge(k, m * (mid + 1.1f), m * (mid + 1.45f), 2.35f, zs, 0.5f, n); Bar(mid + 1.1f, mid + 1.45f, 2.35f, zs); } }
            // Gates and a tall hedge, or an open lawn behind a knee-high one.
            float z = gap - 0.4f; if (gates)
            {
                foreach (var (a, b) in new[] { (-11.2f, mid - 1.35f), (mid + 1.35f, 4.1f) }) { BoxHedge(k, m * a, m * b, z - 0.5f, z + 0.35f, 2.9f, n); for (float x = a + 0.5f; x < b - 0.2f; x += 1.05f) k.Dome(MansionLeaf(n + (int)(x * 3 + 50)), V(m * x, 2.78f, z - 0.07f), 0.6f, 0.24f, 8, 2); Bar(a, b, z - 0.5f, z + 0.35f); }
                foreach (float x in new[] { mid - 1.15f, mid + 1.15f, 4.3f, 10.75f }) { k.Block(stone, V(m * x, -0.2f, z), V(0.52f, 2.7f, 0.52f)); k.Block(stone, V(m * x, 2.5f, z), V(0.7f, 0.14f, 0.7f)); k.Cyl(iron, V(m * x, 2.64f, z), 0.07f, 0.12f, 8); lit.Box(glow, V(m * x, 2.96f, z), V(0.24f, 0.4f, 0.24f), 0, 0.5f, true, true); k.Cyl(iron, V(m * x, 3.16f, z), 0.22f, 0.16f, 4, true, 0.5f, 0.03f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(iron, V(m * x + a * 0.13f, 2.74f, z + b * 0.13f), V(m * x + a * 0.13f, 3.18f, z + b * 0.13f), 0.014f, 4, false); Spot(V(m * x, 0, z), 0.27f); }
                // Both leaves stand open along the drive, with scrolls and gilt points.
                foreach (float x in new[] { 4.62f, 10.43f }) { Vector3 a = V(m * x, 0, z - 0.35f), b = V(m * x, 0, z - 3); HillGate(k, a, b, 2.1f); for (int i = 0; i < 9; i++) k.Cyl(Pt("#C9A24A", 0.85f), Vector3.Lerp(a, b, (i + 0.5f) / 9) + Vector3.up * 2.12f, 0.035f, 0.16f, 5, true, 0.5f, 0.005f); k.Ring(Pt("#C9A24A", 0.85f), Vector3.Lerp(a, b, 0.5f) + Vector3.up * 1.05f, 0.02f, 0.02f, 6); Bar(x - 0.06f, x + 0.06f, z - 3, z - 0.3f); }
                { var a = V(m * (mid - 0.88f), 0, z - 0.3f); HillGate(k, a, a + V(0, 0, -1.1f), 1.9f); Bar(mid - 0.94f, mid - 0.82f, z - 1.4f, z - 0.3f); }
            }
            else foreach (var (a, b) in new[] { (-11.2f, mid - 1.5f), (mid + 1.5f, 4) }) { BoxHedge(k, m * a, m * b, z - 0.1f, z + 0.3f, 0.55f, n); Bar(a, b, z - 0.1f, z + 0.3f); }
            yield return null;
            // Clipped shapes by the door, lamps, a car on the drive, something in the middle of the lawn.
            float td = kind == 0 ? 1.1f : kind == 4 ? 0.9f : 0.45f; if (kind != 1 && kind != 5 && kind != 2) foreach (int e in new[] { -1, 1 }) { var p = V(m * (mid + e * (kind == 0 ? 3.1f : 1.75f)), 0, td); Topiary(k, p, n, 1.05f); Spot(p, 0.34f); } foreach (float x in new[] { mid - 1.75f, mid + 1.75f }) { var p = V(m * x, 0, 3); k.Cyl(iron, p, 0.09f, 0.16f, 8); k.Cyl(iron, p, 0.035f, 2, 8); k.Box(iron, p + Vector3.up * 2.42f, V(0.3f, 0.05f, 0.3f), 0, 0.5f, true, true); lit.Box(glow, p + Vector3.up * 2.2f, V(0.19f, 0.36f, 0.19f), 0, 0.5f, true, true); Spot(p, 0.06f); }
            if (n % 4 != 1) { string[] paint = { "#17191C", "#F1F0EC", "#2F4A3C", "#7A1B1F", "#8C8F92", "#23426B" }; float x = m * (n % 2 == 0 ? 6.1f : 8.9f); ParkedCars.Put(ParkedCars.Any(n * 3 + kind), V(x, 0.06f, 0.35f), n % 3 == 0 ? 180 : 0, paint[n % 6]); Solids.Add(new Rect(x - 0.95f, -1.95f, 1.9f, 4.6f)); }
            { var c = V(m * -8, 0, 2); if (kind == 3) StreetTree(V(m * -9.4f, 0, 2.1f), n); else if (kind == 4) { foreach (float x in new[] { -9.8f, -7.2f }) Palm(V(m * x, 0, 2.4f), 8 + n % 3 + (x < -8 ? 1.5f : 0)); } else if (n % 2 == 0) { k.Cyl(stone, c, 1.05f, 0.42f, 20); k.Cyl(stone, c + Vector3.up * 0.42f, 1.15f, 0.07f, 20); k.Cyl(WestPool, c + Vector3.up * 0.49f, 0.92f, 0.012f, 20); k.Cyl(stone, c + Vector3.up * 0.4f, 0.13f, 0.75f, 10, false); k.Cyl(stone, c + Vector3.up * 1.1f, 0.12f, 0.16f, 16, true, 0.5f, 0.52f); k.Cyl(WestPool, c + Vector3.up * 1.262f, 0.45f, 0.01f, 16); k.Cyl(stone, c + Vector3.up * 1.2f, 0.07f, 0.34f, 8, false); k.Dome(stone, c + Vector3.up * 1.5f, 0.13f, 0.17f, 9, 4); SolidRound(new Vector2(c.x, c.z), 1.1f, 1.1f); }
              else { foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { BoxHedge(k, c.x + a * 0.35f, c.x + a * 1.5f, c.z + b * 1.05f, c.z + b * 1.25f, 0.34f, n); BoxHedge(k, c.x + a * 1.3f, c.x + a * 1.5f, c.z + b * 0.3f, c.z + b * 1.05f, 0.34f, n); } Topiary(k, c, n + 1, 1.25f); Spot(c, 0.4f); } }
            // A bed of roses under the windows.
            float zb = kind == 3 ? -0.45f : -0.95f; if (kind != 4) { BoxHedge(k, m * -10.3f, m * -6.9f, zb + 0.4f, zb + 0.66f, 0.36f, n + 1); k.Ground(Sf("dirt", "#5A4634"), R(-10.4f, -6.8f, zb - 0.55f, zb + 0.5f), 0.045f); if (kind != 3) { BoxHedge(k, m * 0.6f, m * 3.9f, zb + 0.4f, zb + 0.66f, 0.36f, n + 1); k.Ground(Sf("dirt", "#5A4634"), R(0.5f, 4, zb - 0.55f, zb + 0.5f), 0.045f); } }
            // Behind: hedges on three sides, a pool with a stone edge, loungers, a pergola or a pool house.
            foreach (int e in new[] { -1, 1 }) { BoxHedge(k, e * 11.1f, e * 11.6f, -27, gates ? z - 0.5f : -1, gates ? 2.7f : 2.3f, n); Solids.Add(Rect.MinMaxRect(Mathf.Min(e * 11.1f, e * 11.6f), -27, Mathf.Max(e * 11.1f, e * 11.6f), gates ? z - 0.5f : -1)); } BoxHedge(k, -11.1f, 11.1f, -27, -26.4f, 2.6f, n + 1); Solids.Add(Rect.MinMaxRect(-11.1f, -27, 11.1f, -26.4f)); yield return null;
            k.Ground(stone, R(-8.4f, 2.4f, -25, -17.3f), 0.06f); k.Ground(WestPool, R(-7.6f, 1.6f, -24.2f, -18.1f), 0.1f); foreach (float q in new[] { -24.3f, -18 }) k.Block(stone, V(m * -3, 0, q), V(9.6f, 0.14f, 0.28f)); foreach (float x in new[] { -7.7f, 1.7f }) k.Block(stone, V(m * x, 0, -21.15f), V(0.28f, 0.14f, 6.2f)); var cloth = Pt(new[] { "#F4F1E8", "#2F5A8C", "#4E7A5E" }[n % 3], 0.1f); foreach (float x in new[] { -6f, -4.4f, -1.6f, 0 }) { k.Box(cloth, V(m * x, 0.34f, -16.5f), V(0.68f, 0.12f, 1.9f), 0, 0.5f, true, true); k.Box(cloth, V(m * x, 0.58f, -15.7f), V(0.68f, 0.56f, 0.1f), 0, 0.5f, true, true); k.Box(Pt("#8A6A48", 0.2f), V(m * x, 0.2f, -16.4f), V(0.72f, 0.1f, 2), 0, 0.5f, true, true); }
            if (n % 2 == 0) { var w = Sf("timber", "#F1ECE0"); foreach (float x in new[] { 4.6f, 9.6f }) foreach (float q in new[] { -24.8f, -20.4f }) { k.Block(w, V(m * x, 0, q), V(0.2f, 2.5f, 0.2f)); Spot(V(m * x, 0, q), 0.13f); } for (int i = 0; i < 9; i++) k.Box(w, V(m * 7.1f, 2.62f, -25.1f + i * 0.62f), V(6, 0.14f, 0.09f), 0, 0.5f, true, true); foreach (float x in new[] { 4.6f, 9.6f }) k.Box(w, V(m * x, 2.5f, -22.6f), V(0.14f, 0.18f, 5.4f), 0, 0.5f, true, true); BayTable(k, V(m * 7.1f, 0, -22.6f), 20, null); Spot(V(m * 7.1f, 0, -22.6f), 0.55f); }
            else { k.Block(Sf("stucco", "#F1ECE0"), V(m * 7.2f, 0, -23.8f), V(5.2f, 2.8f, 3.6f)); k.Hip(Sf(kind == 2 ? "rooftile" : "shingle", kind == 2 ? "#B8633F" : "#4B4F55"), V(m * 7.2f, 2.8f, -23.8f), 5.2f, 3.6f, 1.3f, 0); for (int i = 0; i < 3; i++) { k.Box(Pt("#F5F3EC", 0.3f), V(m * 7.2f + (i - 1) * 1.55f, 1.15f, -21.98f), V(1.3f, 2.3f, 0.06f), 0, 0.5f, true, true); k.Box(Pt("#2C3A45", 0.9f), V(m * 7.2f + (i - 1) * 1.55f, 1.2f, -21.94f), V(1.1f, 2, 0.05f), 0, 0.5f, true, true); } Solids.Add(new Rect(m * 7.2f - 2.6f, -25.6f, 5.2f, 3.6f)); }
            if (n % 2 == 1) Palm(V(m * 9.9f, 0, -18.6f), 11 + n % 3); StreetTree(V(m * -10, 0, -16.2f), n + 2); yield return null;
            fronts.Details.Add(d =>
            {
                var p = PenAt(d, Vector3.zero); string[] bloom = { "#F4F1E8", "#E07FA0", "#C2347A", "#F4F1E8", "#D9472F" }; Mailbox(p, m * 3.75f, gap - 0.02f, new[] { "#1E2124", "#F1ECE0", "#2F4A3C" }[n % 3]); if (kind != 4) for (int i = 0; i < 5; i++) { Shrub(p, m * (-10 + i * 0.72f), zb - 0.05f, 0.34f, "4C7D3A", bloom[n % 5], n + i, 0.04f); if (kind != 3) Shrub(p, m * (0.9f + i * 0.68f), zb - 0.05f, 0.34f, "4C7D3A", bloom[n % 5], n + i + 7, 0.04f); }
                if (kind == 1 || kind == 5 || kind == 2) foreach (int e in new[] { -1, 1 }) { float x = mid + e * (kind == 1 ? 2.3f : kind == 2 ? 3 : 2.1f), q = kind == 1 ? -0.5f : kind == 2 ? -0.6f : -0.25f; Shrub(p, m * x, q, 0.4f, "3F6E36", bloom[(n + 1) % 5], n, kind == 2 ? 0.78f : 0.9f); } for (int i = 0; i < 6; i++) Shrub(p, m * (-9.6f + i * 3.6f), -25.8f, 0.5f, "5B8B45", bloom[(n + i) % 5], n + i, 0.03f); if (kind == 4) for (int i = 0; i < 6; i++) Agave(p, m * (-10 + i * 0.85f), 1.35f, 0.55f, n + i, 0.03f);
                d.Box(Sf("weave", "#4A4038"), V(m * mid, 0.16f, zf + 0.75f), V(1.3f, 0.03f, 0.7f), 0, 0.5f, true, true);
            });
            if (n % 4 == 1) SeatAt(V(m * -6.2f, 0, gates ? 1.6f : 2.9f), 180, Rest.Stand); var close = CloseFrontsSteps(fronts, k, lit, "Mansion garden"); while (close.MoveNext()) yield return null;
        }

        static void FarMansion(Kit k, West.Home h)
        {
            float m = MansionFlip(h); var turn = Quaternion.Euler(0, h.Turn, 0); bool side = Mathf.Abs(Mathf.Sin(h.Turn * Mathf.Deg2Rad)) > 0.5f; float up = h.At.y - West.TownY; Mansions.Far(MansionKind(h), h.N, (hex, shine, x0, x1, y0, y1, z0, z1) => { var c = h.At + turn * V(m * (x0 + x1) / 2, 0, (z0 + z1) / 2); float w = x1 - x0, d = z1 - z0; k.Block(Pt(hex, shine), V(c.x, up + y0, c.z), V(side ? d : w, y1 - y0, side ? w : d), 0, 0.5f, true); });
        }
    }
}
