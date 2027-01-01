using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Fills open squares and yards: whatever a place has room for between what already stands there, with ways left clear
    /// through it, so no square is a bare floor.
    public partial class Town
    {
        enum Fill { Plaza, Garden, Yard, Apron }

        /// Where trees went up since the piece began: nothing else goes on their trunks.
        static readonly List<Vector2> trunks = new List<Vector2>();

        /// Goes over r in steps of grid metres and puts something down wherever there's room. keep: metres left clear round what stands.
        IEnumerator Dress(Kit k, Kit lit, CityFronts fronts, Rect r, Fill how, int seed, string cloth = "#C8322E", float grid = 9, float keep = 2.4f, System.Func<Vector3, bool> no = null)
        {
            var rng = new System.Random(seed * 71 + 5); float R() => (float)rng.NextDouble(); int n = Mathf.Max(1, Mathf.FloorToInt(r.width / grid)), m = Mathf.Max(1, Mathf.FloorToInt(r.height / grid)); float u = r.width / n, v = r.height / m; const float y = 0.03f;
            bool Free(Vector3 at, float half)
            {
                if (at.x - half < r.xMin || at.x + half > r.xMax || at.z - half < r.yMin || at.z + half > r.yMax || no != null && no(at) || West.AtGas(at.x, at.z, half + 1.5f)) return false; var q = new Rect(at.x - half - keep, at.z - half - keep, 2 * (half + keep), 2 * (half + keep)); foreach (var s in Solids) if (s.Overlaps(q)) return false;
                foreach (var t in trunks) if (Mathf.Abs(t.x - at.x) < half + 1 && Mathf.Abs(t.y - at.z) < half + 1) return false; if (seating != null) foreach (var s in seating) if (Mathf.Abs(s.At.x - at.x) < half + 1.1f && Mathf.Abs(s.At.z - at.z) < half + 1.1f) return false; return true;
            }
            // Bands of darker stone from side to side, a square of it where they cross.
            if (how == Fill.Plaza || how == Fill.Garden)
            {
                var band = Sf("slabs", "#A89880"); for (int i = 1; i < n; i++) k.Ground(band, new Rect(r.xMin + i * u - 0.3f, r.yMin, 0.6f, r.height), 0.029f); for (int j = 1; j < m; j++) k.Ground(band, new Rect(r.xMin, r.yMin + j * v - 0.3f, r.width, 0.6f), 0.031f); var spot = Sf("ashlar", "#8E7A66"); for (int i = 1; i < n; i++) for (int j = 1; j < m; j++) { if (Pace.Long) yield return null; float x = r.xMin + i * u, z = r.yMin + j * v, s = 1.1f; k.Quad(spot, V(x - s, 0.034f, z), V(x, 0.034f, z + s), V(x + s, 0.034f, z), V(x, 0.034f, z - s), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            }
            int c = seed; for (int i = 0; i < n; i++) for (int j = 0; j < m; j++)
            {
                if (Pace.Long) yield return null; var at = V(r.xMin + (i + 0.5f) * u + (R() - 0.5f) * (u - 6), 0, r.yMin + (j + 0.5f) * v + (R() - 0.5f) * (v - 6)); int s = rng.Next(999); float yaw = R() * 360; c++;
                bool big = Free(at, 2.2f); if (!big && !Free(at, 1)) continue;
                if (how == Fill.Apron) { ApronThing(k, fronts, at, s, c, yaw); continue; }
                if (how == Fill.Yard) { if (big) YardThing(k, fronts, at, s, c, yaw); continue; }
                if (!big) { if (c % 2 == 0) Pots(fronts, at, s); else Talkers(at + Vector3.up * y, s, yaw); continue; }
                int kind = c % (how == Fill.Garden ? 5 : 9);
                if (how == Fill.Garden && kind < 3) { GardenBed(k, fronts, at, s); continue; } if (how == Fill.Garden) kind += 2;
                switch (kind)
                {
                    case 0: case 5: TreeBox(k, fronts, at, s); break;
                    case 1: case 7: { int q = s; string a = cloth, b = new[] { "#2F6B46", "#F2A23A", "#1F4E79", "#F4F1E6" }[s % 4]; fronts.Details.Add(d => { BayTable(d, at + V(-1.5f, y, -0.7f), q % 90, a, "#2B2E33"); BayTable(d, at + V(1.5f, y, 1.1f), q % 70 + 30, b, "#2B2E33"); }); Spot(at + V(-1.5f, 0, -0.7f), 0.5f); Spot(at + V(1.5f, 0, 1.1f), 0.5f); break; }
                    case 2: case 6: FlowerRound(k, fronts, at, 1.5f, s); SeatAt(at + V(2.4f, y, 0.4f), 270, Rest.Stand); break;
                    case 3: { GlobeLamp(k, at, 4.2f); Spot(at, 0.2f); fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); Bench(p, at.x, at.z + 1.1f, 0); Bench(p, at.x, at.z - 1.1f, 180); }); foreach (int e in new[] { -1, 1 }) Solids.Add(new Rect(at.x - 0.8f, at.z + e * 1.1f - 0.3f, 1.6f, 0.6f)); break; }
                    case 4: if (s % 3 == 0) StreetCart(k, fronts, at, s % 2 * 180, s / 3 % 4); else Talkers(at + Vector3.up * y, s, yaw); break;
                    default: Talkers(at + Vector3.up * y, s, yaw); Pots(fronts, at + V(1.9f, 0, 1.2f), s); break;
                }
            }
        }

        /// Two or three people who met here, facing each other.
        static void Talkers(Vector3 at, int seed, float yaw)
        {
            int n = 2 + seed % 2; for (int i = 0; i < n; i++) { float a = yaw + i * 360f / n; SeatAt(at + Quaternion.Euler(0, a, 0) * V(0, 0, 0.62f), a + 180 + seed % 20 - 10, Rest.Stand); }
        }

        /// A tree in a square box of stone at sitting height, flowers round its foot.
        void TreeBox(Kit k, CityFronts fronts, Vector3 at, int seed)
        {
            var stone = Sf("ashlar", "#CFC3AC"); foreach (int e in new[] { -1, 1 }) { k.Block(stone, at + V(e * 1.35f, 0, 0), V(0.4f, 0.48f, 3.1f)); k.Block(stone, at + V(0, 0, e * 1.35f), V(2.3f, 0.48f, 0.4f)); } k.Ground(Sf("soil", "#4A3828"), new Rect(at.x - 1.15f, at.z - 1.15f, 2.3f, 2.3f), 0.38f); Spot(at, 1.55f); if (seed % 4 == 0) Palm(at, 9 + seed % 3); else StreetTree(at, seed);
            fronts.Details.Add(d => { var p = PenAt(d, at); string[] hue = { "#C8302A", "#F0B03C", "#D85A9A", "#F4EFE2", "#7A5AB0" }; for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; Shrub(p, Mathf.Cos(a) * 0.85f, Mathf.Sin(a) * 0.85f, 0.27f, "5B8B45", i % 2 == 0 ? hue[seed % 5] : null, seed + i, 0.36f); } });
            SeatAt(at + V(1.35f, 0.48f, 0.5f), 90, Rest.Chair); if (seed % 2 == 0) SeatAt(at + V(-0.5f, 0.48f, -1.35f), 180, Rest.Chair);
        }

        /// Clay pots with something in flower.
        void Pots(CityFronts fronts, Vector3 at, int seed)
        {
            Spot(at, 0.62f); fronts.Details.Add(d => { var p = PenAt(d, at); string[] hue = { "#D85A9A", "#F0B03C", "#E8452F", "#F4EFE2" }; for (int i = 0; i < 3; i++) { float a = i * 2.1f + seed, x = Mathf.Cos(a) * 0.42f, z = Mathf.Sin(a) * 0.42f, h = 0.42f + (i + seed) % 3 * 0.14f; d.Cyl(Pt(seed % 2 == 0 ? "#B8623E" : "#3E6E8E", 0.35f), at + V(x, 0.03f, z), 0.19f, h, 12, true, 0.5f, 0.28f); if ((i + seed) % 3 == 0) Agave(p, x, z, 0.5f, seed + i, h); else Shrub(p, x, z, 0.34f, "5B8B45", hue[(seed + i) % 4], seed + i, h); } });
        }

        /// Clipped hedges round a bed of grass and flowers, a cypress at each corner.
        void GardenBed(Kit k, CityFronts fronts, Vector3 at, int seed)
        {
            var hedge = LeafMat("4E7A3C"); var tall = LeafMat("3F5F36"); const float w = 2.9f; k.Ground(Sf("grass", "#6F9B46"), new Rect(at.x - w, at.z - w, 2 * w, 2 * w), 0.06f); foreach (int e in new[] { -1, 1 }) { k.Block(hedge, at + V(e * w, 0, 0), V(0.55f, 0.75f, 2 * w + 0.55f)); k.Block(hedge, at + V(0, 0, e * w), V(2 * w - 0.55f, 0.75f, 0.55f)); foreach (int f in new[] { -1, 1 }) { k.Cyl(tall, at + V(e * w, 0, f * w), 0.5f, 1.2f, 9, false, 0.5f, 0.62f); k.Dome(tall, at + V(e * w, 1.2f, f * w), 0.62f, 3.8f + (seed + e + f * 2) % 3 * 0.5f, 9, 5); } } Spot(at, w + 0.3f);
            if (seed % 3 == 0) StreetTree(at, seed); else if (seed % 3 == 1) Palm(at, 11 + seed % 4); else { k.Cyl(Sf("ashlar", "#DCD3C2"), at, 0.5f, 0.9f, 14, true, 0.5f, 0.32f); k.Cyl(Sf("ashlar", "#DCD3C2"), at + Vector3.up * 0.9f, 0.3f, 0.55f, 16, true, 0.5f, 0.85f); k.Dome(hedge, at + Vector3.up * 1.4f, 0.75f, 0.6f, 11, 4); }
            fronts.Details.Add(d => { var p = PenAt(d, at); string[] hue = { "#C8302A", "#F4EFE2", "#D85A9A", "#F0B03C" }; for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; Shrub(p, Mathf.Cos(a) * 1.75f, Mathf.Sin(a) * 1.75f, 0.27f, "5B8B45", hue[(seed + i % 2) % 4], seed + i, 0.06f); } });
        }

        /// What stands about in a works yard: pallets, barrels, reels, a parked truck, people on their break.
        void YardThing(Kit k, CityFronts fronts, Vector3 at, int seed, int n, float yaw)
        {
            var wood = Sf("timber", "#A8845A"); switch (n % 6)
            {
                case 0: for (int i = 0; i < 2; i++) { var c = at + V(i * 1.7f - 0.85f, 0, 0); int high = 1 + (seed + i) % 3; for (int j = 0; j < high; j++) { k.Block(wood, c + Vector3.up * j * 1.02f, V(1.25f, 0.14f, 1.25f)); k.Block(Pt(new[] { "#C9A45C", "#8FA6B4", "#B8563A", "#D9D2C2" }[(seed + i + j) % 4], 0.25f), c + Vector3.up * (0.14f + j * 1.02f), V(1.15f, 0.86f, 1.15f)); } } Solids.Add(new Rect(at.x - 1.5f, at.z - 0.65f, 3, 1.3f)); break;
                case 1: for (int i = 0; i < 7; i++) { var c = at + V(i % 3 * 0.66f - 0.66f, 0, i / 3 * 0.66f - 0.66f); k.Cyl(Pt(new[] { "#1F4E79", "#B8321E", "#D9A22E" }[(seed + i / 3) % 3], 0.45f), c, 0.29f, 0.88f, 14); } Spot(at, 1); break;
                case 2: case 5: { string kind = new[] { "bl-delivery", "bl-hauler", "bl-van" }[seed % 3]; ParkedCars.Put(kind, at + Vector3.up * 0.03f, 0, new[] { "#E9E8E4", "#2F5E9A", "#F2C23A", "#8E1F24" }[seed % 4]); Solids.Add(new Rect(at.x - 1.1f, at.z - 2.7f, 2.2f, 5.4f)); break; }
                case 3: foreach (int e in new[] { -1, 1 }) { k.Tube(wood, at + V(e * 0.5f, 0.8f, 0), at + V(e * 0.58f, 0.8f, 0), 0.8f, 20); } k.Tube(Pt("#2B2E33", 0.3f), at + V(-0.5f, 0.8f, 0), at + V(0.5f, 0.8f, 0), 0.5f, 16); Solids.Add(new Rect(at.x - 0.6f, at.z - 0.8f, 1.2f, 1.6f)); SeatAt(at + V(1.5f, 0.02f, 0.4f), 270, Rest.Stand); break;
                default: Talkers(at + Vector3.up * 0.02f, seed, yaw); fronts.Details.Add(d => { for (int i = 0; i < 4; i++) d.Cyl(Pt("#E8762E", 0.3f), at + V(2 + i * 0.7f, 0.02f, 1.4f), 0.16f, 0.62f, 9, true, 0.5f, 0.03f); }); break;
            }
        }

        /// What stands about by parked planes: chocks, cones, a fire bottle on wheels, steps, crates, ground crew.
        void ApronThing(Kit k, CityFronts fronts, Vector3 at, int seed, int n, float yaw)
        {
            var steel = Pt("#C9CDD0", 0.6f); var yellow = Pt("#F2B92E", 0.4f); var tyre = Pt("#1F2226", 0.3f); switch (n % 7)
            {
                case 0: fronts.Details.Add(d => { for (int i = 0; i < 5; i++) d.Cyl(Pt("#E8762E", 0.3f), at + V(i * 1.1f - 2.2f, 0.03f, 0), 0.16f, 0.62f, 9, true, 0.5f, 0.03f); foreach (int e in new[] { -1, 1 }) d.Block(yellow, at + V(e * 0.4f, 0.03f, 1.4f), V(0.16f, 0.17f, 0.5f)); }); break;
                case 1: { k.Tube(Pt("#C8322E", 0.5f), at + V(-0.6f, 0.62f, 0), at + V(0.6f, 0.62f, 0), 0.3f, 14); foreach (int e in new[] { -1, 1 }) k.Tube(tyre, at + V(-0.2f, 0.32f, e * 0.36f), at + V(-0.2f, 0.32f, e * 0.44f), 0.32f, 14); k.Tube(steel, at + V(0.6f, 0.7f, 0), at + V(1.1f, 1, 0), 0.03f, 6); Spot(at, 0.7f); break; }
                case 2: { for (int i = 0; i < 6; i++) k.Block(steel, at + V(0, 0, i * 0.4f - 1), V(1.2f, 0.25f + i * 0.25f, 0.4f)); foreach (int e in new[] { -1, 1 }) k.Tube(yellow, at + V(e * 0.6f, 1.2f, -1), at + V(e * 0.6f, 2.5f, 1.1f), 0.035f, 6); Solids.Add(new Rect(at.x - 0.65f, at.z - 1.2f, 1.3f, 2.4f)); break; }
                case 3: { k.Box(Pt("#1F4E79", 0.4f), at + V(0, 0.5f, 0), V(1.5f, 0.14f, 3), 0, 0.5f, true, true); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(tyre, at + V(a * 0.62f, 0.22f, b * 1.1f), at + V(a * 0.74f, 0.22f, b * 1.1f), 0.22f, 12); for (int i = 0; i < 5; i++) k.Block(Pt(CarPaints[(seed + i) % CarPaints.Length], 0.3f), at + V(i % 2 * 0.64f - 0.32f, 0.57f, i / 2 * 0.85f - 0.9f), V(0.55f, 0.5f + i % 3 * 0.12f, 0.7f)); Solids.Add(new Rect(at.x - 0.8f, at.z - 1.55f, 1.6f, 3.1f)); SeatAt(at + V(1.4f, 0.03f, 0.5f), 270, Rest.Stand); break; }
                case 5: { k.Block(Pt("#F2B92E", 0.45f), at + Vector3.up * 0.25f, V(1.3f, 0.95f, 2)); k.Box(Pt("#26282B", 0.3f), at + V(0, 0.85f, 1.01f), V(1, 0.5f, 0.04f), 0, 0.5f, true, true); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(tyre, at + V(a * 0.55f, 0.24f, b * 0.7f), at + V(a * 0.68f, 0.24f, b * 0.7f), 0.24f, 12); Solids.Add(new Rect(at.x - 0.7f, at.z - 1, 1.4f, 2)); break; }
                default: if (n % 2 == 0) Talkers(at + Vector3.up * 0.03f, seed, yaw); break;
            }
        }

        static readonly string[] folkShirt = { "#F2F0E8", "#2F5E9A", "#C8322E", "#E3B62E", "#2B2E33", "#5A9A6A" }, folkSkin = { "#E0B48E", "#A8744E", "#6E4A32" }, folkHair = { "#2A211C", "#5E4028", "#C9A45C" };
        /// Somebody in a crowd, sitting, drawn so lightly that hundreds fit. at: the seat; yaw: the way they look.
        static void Folk(Kit k, Vector3 at, float yaw, int seed)
        {
            var q = Quaternion.Euler(0, yaw, 0); var shirt = Pt(folkShirt[(seed * 7 + 3) % 6], 0.15f); var skin = Pt(folkSkin[seed * 5 % 7 % 3], 0.25f); float s = 0.92f + seed % 5 * 0.035f; k.Cyl(shirt, at + q * V(0, 0, 0.02f), 0.17f, 0.52f * s, 6, false, 0.5f, 0.19f); k.Dome(shirt, at + q * V(0, 0.52f * s, 0.02f), 0.19f, 0.1f, 6, 1);
            k.Box(Pt(seed % 2 == 0 ? "#33415A" : "#4A4540", 0.15f), at + q * V(0, 0.07f, 0.24f), V(0.34f, 0.15f, 0.44f), yaw); k.Box(Pt(seed % 2 == 0 ? "#33415A" : "#4A4540", 0.15f), at + q * V(0, -0.17f, 0.42f), V(0.3f, 0.36f, 0.13f), yaw); var h = at + q * V(0, 0.73f * s, 0.05f); k.Dome(skin, h, 0.1f, 0.13f, 7, 2); k.Dome(skin, h, 0.1f, -0.13f, 7, 2); k.Dome(Pt(folkHair[seed * 3 % 5 % 3], 0.2f), h + q * V(0, 0.015f, -0.025f), 0.115f, 0.14f, 7, 2); foreach (int e in new[] { -1, 1 }) k.Tube(seed % 3 == 0 ? shirt : skin, at + q * V(e * 0.2f, 0.45f * s, 0.03f), at + q * V(e * 0.15f, 0.17f, 0.32f), 0.045f, 4, false);
        }
    }
}
