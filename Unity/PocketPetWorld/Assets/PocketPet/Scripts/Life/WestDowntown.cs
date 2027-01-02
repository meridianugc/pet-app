using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Downtown Santa Monica behind Ocean Avenue: the blocks from there to 5th Street, the Third Street Promenade with its
    /// topiary dinosaurs, carts and cafe tables, and Santa Monica Place, the open-air mall at its foot. Where a street
    /// ends is West.PlanEdges' business; how the streets run is West.cs'.
    public static partial class West
    {
        public const float ThirdZ = 214;
        /// The mall: the court between its two halves, the terrace over the shops on the far side, two escalators up to it.
        public const float CourtX = -50, CourtHalf = 17, TerraceZ0 = 224, TerraceZ1 = 232, TerraceUp = 4.6f, StairZ = 211.5f, StairHalf = 1.1f;
        public static readonly float[] StairX = { -60, -40 };

        /// What you can walk up on in the mall, and its rails. The piece that draws them is WestPlaceSteps.
        static void PlanPlace(Abroad.Land l)
        {
            float mid = (TerraceZ0 + TerraceZ1) / 2, y = TownY + TerraceUp; Vector3 V(float x, float h, float z) => new Vector3(x, h, z);
            l.Decks.Add(Deck("Santa Monica Place terrace", (TerraceZ1 - TerraceZ0) / 2, 0, new[] { V(CourtX - CourtHalf, y, mid), V(CourtX + CourtHalf, y, mid) }));
            float from = CourtX - CourtHalf;
            foreach (float x in StairX)
            {
                l.Decks.Add(Deck("Escalator", StairHalf, 0, new[] { V(x, TownY, StairZ), V(x, y, TerraceZ0 + 0.3f) }));
                foreach (int e in new[] { -1, 1 }) l.Solid(W(Rect.MinMaxRect(x + e * 1.27f - 0.13f, StairZ + 0.1f, x + e * 1.27f + 0.13f, TerraceZ0)), TownY - 1, y + 3);
                // Nobody walks in under the steps.
                l.Solid(W(Rect.MinMaxRect(x - 1.4f, TerraceZ0 - 1.3f, x + 1.4f, TerraceZ0 - 0.9f)), TownY - 1, TownY + 2.6f);
                Rail(from, x - 1.27f); from = x + 1.27f;
            }
            Rail(from, CourtX + CourtHalf);
            void Rail(float a, float b) => l.Solid(W(Rect.MinMaxRect(a, TerraceZ0 - 0.12f, b, TerraceZ0 + 0.12f)), y - 0.8f, y + 3);
        }
    }

    public partial class Town
    {
        /// The rows of a block, from the park inland: Ocean Ave to 2nd, to 3rd, to 4th, to 5th, and the fronts on 5th's far side.
        static readonly (float z0, float z1)[] WestRowZ = { (76, 130), (147, 204), (224.5f, 281), (303, 360), (380, 397) };

        /// (shape, look, floors, sides on a street, sides joined, seed) of every building in a block, for the real one and its far twin.
        /// Where the land falls away under a building's edge (the canyon's rim) its foundation goes on down into it.
        static void WestFooting(Kit k, Rect r, float floor)
        {
            float low = floor; for (int i = 0; i <= 4; i++) for (int j = 0; j <= 4; j++) low = Mathf.Min(low, West.Ground(Mathf.Lerp(r.xMin, r.xMax, i / 4f), Mathf.Lerp(r.yMin, r.yMax, j / 4f))); if (low > floor - 0.06f) return;
            k.Block(Sf("concrete", "#A9A296"), V(r.center.x, low - floor - 0.5f, r.center.y), V(r.width + 0.06f, floor - low + 0.52f, r.height + 0.06f));
        }

        static List<(Rect foot, int look, int floors, int streets, int joined, int seed)> WestBlock(int i, int row)
        {
            var l = new List<(Rect, int, int, int, int, int)>(); float x0 = West.StreetX(i + 1) + 11, x1 = West.StreetX(i) - 11, wide = x1 - x0;
            if (i == 0 && (row == 1 || row == 2)) { Mall(row == 1); return l; }
            if (i < 0) i = 8; int k = i * 7 + row * 28 + 3;
            switch (row)
            {
                case 0:
                {
                    // Hotels and apartments over the park, a row of shops on 2nd Street behind them.
                    int n = 2 + i % 2; float gap = 4, u = (wide - gap * (n - 1)) / n;
                    for (int j = 0; j < n; j++) { int seed = k + j * 5, look = WestTall[(i * 2 + j) % WestTall.Length]; l.Add((new Rect(x0 + j * (u + gap), 78.5f, u, 21), look, 5 + (i * 5 + j * 4) % 9, 1 | (j == 0 ? 4 : 0) | (j == n - 1 ? 8 : 0), 0, seed)); }
                    Row(114.5f, 13, 2, 6 + i % 2, 4, k); break;
                }
                // Two and three floors along the Promenade, as low as the real one, and its big stores two shops wide.
                case 1: Row(149.5f, 14, 1, 6 + i % 2, 4, k); Row(188.5f, 14, 2, 4 + i % 2, 3, k + 11); break;
                case 2: Row(225.5f, 14, 1, 5 - i % 2, 3, k + 5); if (i % 2 == 0) Towers(259.5f, 2, 5); else Row(265.5f, 14, 2, 5, 4, k + 17); break;
                case 3: if (i % 2 == 1) Towers(304.5f, 1, 6); else Row(304.5f, 14, 1, 5, 4, k); Row(344.5f, 14, 2, 6 - i % 2, 4, k + 9); break;
                default: Row(381.5f, 13.5f, 1, 5 + i % 2, 3, k); break;
            }
            return l;

            void Row(float z, float deep, int street, int n, int most, int s)
            {
                float u = wide / n; for (int j = 0; j < n; j++) l.Add((new Rect(x0 + j * u, z, u, deep), WestLow[(s + j * 2) % WestLow.Length], 1 + (s * 3 + j * 5) % most, street | (j == 0 ? 4 : 0) | (j == n - 1 ? 8 : 0), (j == 0 ? 0 : 4) | (j == n - 1 ? 0 : 8), s + j * 3 + 20));
            }
            void Towers(float z, int street, int least)
            {
                float u = (wide - 5) / 2; for (int j = 0; j < 2; j++) l.Add((new Rect(x0 + j * (u + 5), z, u, 20), WestTall[(i * 3 + j + row) % WestTall.Length], least + (i * 3 + j * 5) % 7, street | (j == 0 ? 4 : 8), 0, k + j + 60));
            }
            // Three houses round each side of the court; the middle one stands back to make room for it.
            void Mall(bool near)
            {
                float a = near ? 149.5f : 222, b = near ? 206 : 279.5f, m = West.CourtHalf, c = West.CourtX, z0 = near ? a : West.TerraceZ1, z1 = near ? 196 : b;
                l.Add((Rect.MinMaxRect(-89, a, c - m, b), 8, 2, 7, 8, near ? 401 : 404)); l.Add((Rect.MinMaxRect(c - m, z0, c + m, z1), 4, 2, 3, 12, near ? 402 : 405)); l.Add((Rect.MinMaxRect(c + m, a, -11, b), 8, 2, 11, 4, near ? 403 : 406));
            }
        }

        void PlanWestDowntown()
        {
            for (int i = 1; i < 4; i++) { int n = i; float x1 = West.StreetX(i) + 6, x0 = West.StreetX(i + 1) + 10; Put("Promenade " + n, x0, 203, x1, 225, 340, West.TownY, t => t.WestPromenadeSteps(n)); }
            Put("Santa Monica Place", -91, 195, -9, 233, 380, West.TownY, t => t.WestPlaceSteps());
        }

        // ---------- The blocks ----------

        IEnumerator WestBlockSteps(int i, int row)
        {
            var list = WestBlock(i, row); float x0 = West.StreetX(i + 1) + 10, x1 = West.StreetX(i) - 10; var (rz0, rz1) = WestRowZ[row]; bool mall = i == 0 && (row == 1 || row == 2), strip = i >= 1 && i <= 3;
            var kit = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(x0, rz0, x1, rz1)); fronts.Pick = mall || strip && (row == 1 || row == 2) ? WestPromenade : WestPick; int cinema = i == 2 && row == 2 ? 1 : -1, at = 0; yield return null;
            foreach (var (foot, look, floors, streets, joined, seed) in list)
            {
                // The first blocks on the park have the old deco hotels; everywhere else tall fronts and shop rows.
                if (row == 0 && i >= 0 && i < 2 && foot.y < 90 && foot.width < 40) DecoHotel(kit, fronts, lit, foot, DecoHouses[(i * 3 + seed) % DecoHouses.Length], Mathf.Min(floors, 7), streets, 0, seed, -1);
                else if (at == cinema) { CityBuilding(kit, fronts, foot, 11, 3, streets, joined, seed, lobby: "The Crescendo", shops: false); WestMarquee(kit, lit, fronts, V(foot.center.x, 0, foot.yMin)); }
                else CityBuilding(kit, fronts, foot, look, floors, streets, joined, seed);
                if (Pace.Long) yield return null; ShadeFoot(kit, foot); WestFooting(kit, foot, West.TownY); at++; yield return null;
            }
            ShopsPutOut(fronts); BlockMural(kit, list, i + row); if (Pace.Long) yield return null; DowntownLife(kit, list, i, row); yield return null;
            // Behind the fronts: their parking and a service lane.
            (float a, float b) lot = row == 0 ? (101, 113.5f) : row == 1 ? (166, 186) : row == 2 ? i % 2 == 0 ? (241.5f, 257.5f) : (242, 263) : i % 2 == 1 ? (326.5f, 342.5f) : (321, 342);
            if (!mall && row < 4) { PalmLot(kit, lit, fronts, Rect.MinMaxRect(x0 + 2, lot.a, x1 - 2, lot.b)); yield return null; }
            // Street trees, lamps, benches and bins on both sides. The Promenade has its own.
            float zs = new[] { 74.2f, 146.2f, 222.2f, 301.2f, 378.2f }[row], zn = new[] { 130.3f, 205.8f, 282.8f, 361.8f, 0 }[row]; bool south = row != 2 || !(strip || mall), north = row < 4 && !(row == 1 && (strip || mall));
            for (float x = x0 + 6; x < x1; x += 15) { if (south) { Palm(V(x, 0, zs), 10 + (int)Mathf.Abs(x) % 3); CityLamp(kit, V(x + 7.5f, 0, zs), 4.6f, true, (int)(x / 15)); } if (north) StreetTree(V(x + 5, 0, zn), (int)x); }
            fronts.Details.Add(d =>
            {
                var p = PenAt(d, Vector3.zero);
                for (float x = x0 + 9; x < x1 - 4; x += 22)
                {
                    if (south) { Bench(p, x, zs + 0.6f, 0); Bin(d, V(x + 2, 0, zs + 0.6f)); }
                    if (north && row > 0) { Bench(p, x + 6, zn - 0.6f, 180); Bin(d, V(x + 8, 0, zn - 0.6f)); }
                }
                float south0 = new[] { 72f, 144, 220, 299, 376 }[row], north0 = new[] { 132f, 208, 285, 364, 0 }[row]; if (south) CurbKit(d, fronts, x0, x1, south0, 1, i + row + 4, row == 0 || row == 3); if (north) CurbKit(d, fronts, x0, x1, north0, -1, i + row * 2 + 7, false);
                if (north && row > 0) { Hydrant(d, V(x0 + 3, 0.13f, zn + 0.4f), 1); Bike(d, V(x1 - 5, 0.13f, zn - 0.4f), 90, i % 2 == 0 ? "#2F7F86" : "#C8452F"); Bike(d, V(x1 - 7.2f, 0.13f, zn - 0.4f), 90, "#E8C36A"); }
            });
            yield return null; var close = CloseFrontsSteps(fronts, kit, lit, "Block"); while (close.MoveNext()) yield return null;
        }

        static void Bin(Kit d, Vector3 at) { d.Cyl(Pt("#2F7F86", 0.4f), at, 0.28f, 0.9f, 12); d.Cyl(Pt("#22303A", 0.5f), at + Vector3.up * 0.9f, 0.3f, 0.06f, 12); }

        /// The old picture house on the Promenade: a lit canopy over the doors and its name up the front.
        void WestMarquee(Kit k, Kit lit, CityFronts fronts, Vector3 at, string name = "CRESCENDO")
        {
            var red = Pt("#8C1F2C", 0.5f); var gold = Pt("#D9B24A", 0.75f); var cream = Shapes.Glow(Shapes.Hex("#F7EBCB")); const float w = 11, y = 5.3f;
            k.Box(red, at + V(0, y, -1.3f), V(w, 1.15f, 2.6f), 0, 0.5f, true, true); k.Box(cream, at + V(0, y, -2.62f), V(w - 0.7f, 0.85f, 0.04f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(cream, at + V(e * (w / 2 + 0.01f), y, -1.3f), V(0.04f, 0.85f, 2), 0, 0.5f, true, true);
            foreach (float h in new[] { y - 0.6f, y + 0.6f }) k.Box(gold, at + V(0, h, -1.3f), V(w + 0.14f, 0.08f, 2.74f), 0, 0.5f, true, true);
            k.Box(red, at + V(0, y + 5, -0.85f), V(0.5f, 8, 1.5f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(gold, at + V(e * 0.26f, y + 5, -0.85f), V(0.03f, 8.1f, 1.6f), 0, 0.5f, true, true); k.Cyl(gold, at + V(0, y + 9, -0.85f), 0.5f, 1.1f, 5, true, 0.5f, 0.02f);
            for (int i = 0; i < 14; i++) foreach (int e in new[] { -1, 1 }) lit.Box(cream, at + V(e * 0.29f, y + 1.4f + i * 0.56f, -1.52f), V(0.04f, 0.12f, 0.12f), 0, 0.5f, true, true);
            fronts.Details.Add(d =>
            {
                var t = new GameObject("Marquee letters").transform; t.SetParent(fronts.Near.transform, false); t.localPosition = at;
                Letters(t, V(0, y, -2.66f), "UNTOUCHABLE  ·  7:30\nTHE LAST WAVE  ·  9:45", Shapes.Hex("#7A1F2B"), w - 1.2f, 0.76f); foreach (int e in new[] { -1, 1 }) Letters(t, V(e * 0.3f, y + 4.8f, -0.75f), string.Join("\n", name.ToCharArray()), Shapes.Hex("#FFE9B8"), 0.9f, 7, e > 0 ? -90 : 90);
                for (float x = -w / 2 + 0.1f; x < w / 2; x += 0.3f) foreach (float h in new[] { y - 0.6f, y + 0.6f }) d.Dome(cream, at + V(x, h - 0.02f, -2.7f), 0.04f, 0.05f, 6, 2);
                for (float x = -w / 2 + 0.6f; x < w / 2; x += 0.9f) for (int z = 0; z < 3; z++) d.Dome(cream, at + V(x, y - 0.68f, -0.6f - z * 0.8f), 0.07f, 0.03f, 8, 2);
                // The box office and the posters either side of the doors.
                foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 2; i++) { var c = at + V(e * (5.6f + i * 1.5f), 1.75f, -0.16f); d.Box(gold, c, V(1.2f, 1.8f, 0.06f), 0, 0.5f, true, true); d.Box(Pt(new[] { "#1D3A5C", "#C8452F", "#E8A23A", "#3C6B52" }[(e + 1) + i], 0.6f), c + V(0, 0, -0.035f), V(1.06f, 1.64f, 0.02f)); d.Dome(Pt("#F4E6C6", 0.4f), c + V(0, -0.3f, -0.05f), 0.24f, 0.5f, 10, 3); d.Box(Pt("#FBF8F0", 0.4f), c + V(0, 0.55f, -0.05f), V(0.8f, 0.14f, 0.01f)); }
            });
        }

        // ---------- The Promenade ----------

        static Material westPool; static Material WestPool => westPool != null ? westPool : westPool = Surf.Water("#2C7C96", 0.7f);

        /// One block of the Third Street Promenade: paving, trees and lamps, a topiary dinosaur in its pool, carts and cafe tables.
        IEnumerator WestPromenadeSteps(int i)
        {
            float x1 = West.StreetX(i) - 10, x0 = West.StreetX(i + 1) + 10, mid = (x0 + x1) / 2; const float Z = West.ThirdZ; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(x0, 203, x1, 225)); fronts.Pick = WestPromenade;
            var warm = Sf("brick", "#B98668", 1); var pale = Sf("slabs", "#D8CDBB"); var dark = Sf("slabs", "#8E8272"); void Floor(Material m, float a, float b, float c, float d, float y) => k.Ground(m, Rect.MinMaxRect(a, b, c, d), y);
            Floor(pale, x0, 202.6f, x1, 208.4f, 0.02f); Floor(warm, x0, 208.4f, x1, 219.6f, 0.02f); Floor(pale, x0, 219.6f, x1, 225.4f, 0.02f); foreach (float z in new[] { 208.4f, 219.6f }) Floor(dark, x0, z - 0.2f, x1, z + 0.2f, 0.028f);
            for (float x = x0 + 5; x < x1; x += 10) Floor(dark, x - 0.2f, 202.6f, x + 0.2f, 225.4f, 0.032f);
            // The way over the cross street at its upper end.
            float s0 = West.StreetX(i), half = i == 2 ? 7 : 6; var white = Pt("#F1EFE8", 0.2f); for (float x = s0 - half + 0.6f; x < s0 + half - 0.4f; x += 1.2f) Floor(white, x, Z - 4, x + 0.56f, Z + 4, 0.05f);
            yield return null;
            WestDino(k, lit, V(mid, 0, Z), i); yield return null;
            // Two rows of trees with lamps between them, strings of bulbs across.
            for (int j = 0; j < 5; j++)
            {
                float x = x0 + 8 + j * 16; foreach (int e in new[] { -1, 1 }) { var at = V(x, 0, Z + e * 5.4f); if ((j + (e > 0 ? 1 : 0)) % 2 == 0) StreetTree(at, i * 10 + j * 2 + e); else Palm(at, 9 + (i + j) % 3); k.Ring(Pt("#3A3F42", 0.5f), at + Vector3.up * 0.02f, 0.72f, 0.05f, 20); k.Disc(Sf("gravel", "#8A7A62"), at + Vector3.up * 0.045f, 0.7f, 18); }
                if (j < 4) foreach (int e in new[] { -1, 1 }) CityLamp(k, V(x + 8, 0, Z + e * 5.4f), 4.2f, true, j + e + 4);
            }
            // Carts in the middle, one to each half, and low planters where the cross streets come.
            string[] cloth = { "#C8452F", "#2F7F86", "#E3A13C", "#5B5FC7", "#4C8B3B", "#C2567E" }; string[] sells = { "SUNGLASSES", "HOT PRETZELS", "BEACH HATS", "FRESH LEMONADE", "SILVER & SHELL", "KETTLE CORN" };
            for (int e = 0; e < 2; e++) WestStand(k, fronts, V(e == 0 ? mid - 19 : mid + 19, 0, Z), cloth[(i * 2 + e) % 6], sells[(i * 2 + e) % 6], i * 2 + e);
            foreach (float x in new[] { x0 + 1.6f, x1 - 1.6f }) foreach (float z in new[] { Z - 6.6f, Z + 6.6f }) { k.Block(Sf("concrete", "#C9C1B1"), V(x, 0, z), V(1.1f, 0.62f, 2.6f)); k.Block(Sf("dirt", "#5A4634"), V(x, 0.6f, z), V(0.9f, 0.04f, 2.4f)); Solids.Add(new Rect(x - 0.55f, z - 1.3f, 1.1f, 2.6f)); }
            yield return null;
            // The name over the way in, at the Broadway and the Wilshire end.
            if (i != 2)
            {
                float x = i == 1 ? x1 - 0.8f : x0 + 0.8f; var iron = Pt("#2F4A52", 0.5f); foreach (int e in new[] { -1, 1 }) { k.Cyl(Sf("concrete", "#C9C1B1"), V(x, 0, Z + e * 9.4f), 0.36f, 0.8f, 12); k.Cyl(iron, V(x, 0.8f, Z + e * 9.4f), 0.15f, 6.2f, 10, true, 0.5f, 0.11f); k.Dome(iron, V(x, 7, Z + e * 9.4f), 0.2f, 0.3f, 10, 3); }
                for (int j = 0; j < 12; j++) { float a = -9.4f + j * 18.8f / 12, b = a + 18.8f / 12; float H(float q) => 6.4f + 1.5f * (1 - q * q / 88.4f); k.Tube(iron, V(x, H(a), Z + a), V(x, H(b), Z + b), 0.08f, 8, false); k.Tube(iron, V(x, H(a) - 1.1f, Z + a), V(x, H(b) - 1.1f, Z + b), 0.06f, 8, false); k.Tube(iron, V(x, H(a) - 1.1f, Z + a), V(x, H(a), Z + a), 0.035f, 6, false); }
                foreach (int e in new[] { -1, 1 }) Sign(V(x + e * 0.12f, 7.15f, Z), e > 0 ? 90 : 270, "THIRD STREET PROMENADE", "#1F5B66", 9.6f, 0.95f, root);
            }
            fronts.Details.Add(d =>
            {
                var p = PenAt(d, Vector3.zero); string[] shade = { "#C8452F", "#2F7F86", "#E3A13C" };
                for (int j = 0; j < 5; j++)
                {
                    float x = x0 + 12 + j * 16; if (x > x1 - 3) continue;
                    // Cafe tables on one side, benches back to back on the other, changing over as you go.
                    foreach (int e in new[] { -1, 1 })
                    {
                        float z = Z + e * 5.3f; if ((j + (e > 0 ? 1 : 0)) % 2 == 0) { BayTable(d, V(x - 1.6f, 0.03f, z), 10 + j * 17, shade[(i + j) % 3], "#30363B"); BayTable(d, V(x + 1.5f, 0.03f, z + e * 0.2f), 40 + j * 23, shade[(i + j) % 3], "#30363B"); }
                        else { Bench(p, x - 1.2f, z + 0.35f, 0); Bench(p, x - 1.2f, z - 0.5f, 180); Bin(d, V(x + 0.6f, 0.02f, z)); }
                    }
                }
                foreach (float x in new[] { x0 + 1.6f, x1 - 1.6f }) foreach (float z in new[] { Z - 6.6f, Z + 6.6f }) { Agave(p, x, z, 0.8f, (int)x, 0.62f); Shrub(p, x + 0.1f, z - 0.85f, 0.4f, "5B8B45", "#F0B03C", (int)z, 0.6f); Shrub(p, x - 0.1f, z + 0.85f, 0.4f, "6F8F4A", "#E07FA0", (int)z + 3, 0.6f); }
                // Bulbs from lamp to lamp, over your head.
                for (int j = 0; j < 4; j++) { float x = x0 + 16 + j * 16; BulbString(d, V(x, 4.1f, Z - 5.4f), V(x, 4.1f, Z + 5.4f), 0.5f, 0.8f); if (j < 3) foreach (int e in new[] { -1, 1 }) BulbString(d, V(x, 4.1f, Z + e * 5.4f), V(x + 16, 4.1f, Z - e * 5.4f), 0.7f, 1f); }
                // The street plan on its post.
                float mx = x0 + 5; d.Cyl(Pt("#2F4A52", 0.5f), V(mx, 0, Z + 2.4f), 0.07f, 2.3f, 10); d.Box(Pt("#2F4A52", 0.5f), V(mx, 1.55f, Z + 2.4f), V(0.12f, 1.3f, 1.0f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { d.Box(Pt("#EFE8D6", 0.6f), V(mx + e * 0.065f, 1.55f, Z + 2.4f), V(0.01f, 1.16f, 0.86f)); for (int j = 0; j < 5; j++) d.Box(Pt(j % 2 == 0 ? "#C98A4B" : "#4FB3BF", 0.4f), V(mx + e * 0.072f, 1.15f + j * 0.19f, Z + 2.4f), V(0.005f, 0.1f, 0.7f - j * 0.07f)); }
            });
            PromenadeLife(k, fronts, i, x0, x1); yield return null;
            var close = CloseFrontsSteps(fronts, k, lit, "Promenade"); while (close.MoveNext()) yield return null;
        }

        /// A dinosaur grown from ivy over a frame, standing in a round pool and spouting water. Three kinds.
        void WestDino(Kit k, Kit lit, Vector3 at, int kind)
        {
            const float R = 2.35f; const int n = 28; var up = Vector3.up; var stone = Sf("ashlar", "#CBBFA8"); var cap = Sf("concrete", "#E2D9C6"); var leaf = LeafMat("4C7D3A"); var deep = LeafMat("3E6A34"); var foam = Shapes.Mat(Shapes.Hex("#E6F1F4"), 0.8f);
            k.Ring(stone, at, R, 0.5f, n); k.Ring(stone, at, R - 0.36f, 0.5f, n, 0, 360, true); k.Ring(cap, at + up * 0.46f, R + 0.05f, 0.1f, n); k.Disc(WestPool, at + up * 0.38f, R - 0.35f, n);
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; Vector3 O(float q, float r) => at + V(Mathf.Cos(q) * r, 0.56f, Mathf.Sin(q) * r); k.Quad(cap, O(a, R + 0.05f), O(a, R - 0.4f), O(b, R - 0.4f), O(b, R + 0.05f), Vector2.zero, Vector2.up * 0.24f, new Vector2(0.3f, 0.24f), new Vector2(0.3f, 0)); }
            foreach (var (w, d) in new[] { (R, 0.95f), (R * 0.75f, R * 0.66f), (0.95f, R) }) Solids.Add(new Rect(at.x - w, at.z - d, w * 2, d * 2));
            // It stands on an island of flowers. Its back is a chain of rounds from the tail to the nose.
            k.Dome(deep, at + up * 0.3f, 1.35f, 0.4f, 18, 4); for (int i = 0; i < 16; i++) { float a = i * 0.3927f; k.Dome(Pt(i % 3 == 0 ? "#E07FA0" : i % 3 == 1 ? "#F0B03C" : "#F4F1E8", 0.2f), at + V(Mathf.Cos(a) * 1.18f, 0.46f, Mathf.Sin(a) * 1.18f), 0.1f, 0.12f, 6, 2); }
            void Spine(params (float x, float y, float r)[] s) { for (int i = 0; i + 1 < s.Length; i++) { Vector3 a = at + V(s[i].x, s[i].y, 0), b = at + V(s[i + 1].x, s[i + 1].y, 0); k.Tube(i % 2 == 0 ? leaf : deep, a, b, s[i].r, 14, i == 0 || i + 2 == s.Length, s[i + 1].r); k.Dome(leaf, b, s[i + 1].r, s[i + 1].r, 12, 4); } }
            void Leg(float x, float z, float top, float r) { k.Tube(leaf, at + V(x, top, z), at + V(x + 0.06f, 0.5f, z * 1.15f), r, 10, true, r * 0.8f); }
            void Eye(float x, float y, float z) { foreach (int e in new[] { -1, 1 }) k.Dome(Pt("#17181A", 0.8f), at + V(x, y, e * z), 0.05f, 0.05f, 8, 3); }
            void Spout(Vector3 a, float reach) { for (int j = 0; j < 7; j++) { Vector3 J(float t) => a + V(reach * t, 0.5f * t - (a.y - 0.4f + 0.5f) * t * t, 0); k.Tube(foam, J(j / 7f), J((j + 1) / 7f), 0.035f - j * 0.002f, 6, false); } }
            if (kind == 1)
            {
                // The long neck.
                Spine((-2.1f, 0.95f, 0.05f), (-1.5f, 1.15f, 0.16f), (-0.95f, 1.4f, 0.36f), (-0.4f, 1.6f, 0.58f), (0.2f, 1.65f, 0.6f), (0.65f, 1.85f, 0.4f), (0.95f, 2.4f, 0.26f), (1.15f, 3.05f, 0.21f), (1.4f, 3.55f, 0.2f), (1.8f, 3.6f, 0.14f));
                foreach (int e in new[] { -1, 1 }) { Leg(-0.55f, e * 0.34f, 1.4f, 0.2f); Leg(0.35f, e * 0.34f, 1.4f, 0.19f); } Eye(1.45f, 3.62f, 0.17f); Spout(at + V(1.9f, 3.58f, 0), 0.25f);
            }
            else if (kind == 2)
            {
                // Three horns and a frill.
                Spine((-1.95f, 0.85f, 0.06f), (-1.3f, 1.1f, 0.24f), (-0.7f, 1.35f, 0.52f), (0, 1.45f, 0.66f), (0.6f, 1.4f, 0.5f), (1.1f, 1.4f, 0.34f), (1.6f, 1.2f, 0.2f)); k.Tube(deep, at + V(0.72f, 1.7f, 0), at + V(0.9f, 1.66f, 0), 0.82f, 20, true, 0.7f);
                foreach (int e in new[] { -1, 1 }) { Leg(-0.75f, e * 0.42f, 1.2f, 0.22f); Leg(0.42f, e * 0.42f, 1.2f, 0.2f); k.Tube(Pt("#E9E0C8", 0.4f), at + V(1.15f, 1.68f, e * 0.2f), at + V(1.75f, 2.1f, e * 0.27f), 0.075f, 8, true, 0.012f); } k.Tube(Pt("#E9E0C8", 0.4f), at + V(1.6f, 1.36f, 0), at + V(1.86f, 1.66f, 0), 0.06f, 8, true, 0.012f); Eye(1.28f, 1.52f, 0.28f); Spout(at + V(1.78f, 1.15f, 0), 0.28f);
            }
            else
            {
                // The one on two legs, its jaws open.
                Spine((-2.05f, 1.5f, 0.05f), (-1.4f, 1.6f, 0.18f), (-0.8f, 1.75f, 0.36f), (-0.2f, 1.95f, 0.54f), (0.35f, 2.35f, 0.5f), (0.7f, 2.85f, 0.34f), (0.98f, 3.15f, 0.33f)); k.Tube(leaf, at + V(0.95f, 3.24f, 0), at + V(1.7f, 3.22f, 0), 0.27f, 12, true, 0.16f); k.Tube(deep, at + V(0.95f, 3, 0), at + V(1.55f, 2.78f, 0), 0.17f, 10, true, 0.1f);
                for (int i = 0; i < 6; i++) foreach (int e in new[] { -1, 1 }) k.Cyl(Pt("#F1EFE8", 0.5f), at + V(1.15f + i * 0.09f, 3.02f, e * 0.13f), 0.004f, 0.09f, 5, false, 0.5f, 0.025f);
                foreach (int e in new[] { -1, 1 }) { k.Tube(leaf, at + V(-0.2f, 1.75f, e * 0.36f), at + V(0.1f, 1.1f, e * 0.42f), 0.3f, 10, true, 0.18f); k.Tube(leaf, at + V(0.1f, 1.15f, e * 0.42f), at + V(-0.1f, 0.5f, e * 0.42f), 0.18f, 10, true, 0.14f); k.Tube(leaf, at + V(-0.1f, 0.62f, e * 0.42f), at + V(0.35f, 0.58f, e * 0.44f), 0.13f, 8, true, 0.08f); k.Tube(deep, at + V(0.6f, 2.3f, e * 0.36f), at + V(0.95f, 2.1f, e * 0.34f), 0.08f, 8, true, 0.04f); } Eye(1.08f, 3.38f, 0.23f); Spout(at + V(1.6f, 3.02f, 0), 0.4f);
            }
        }

        /// A seller's cart on the Promenade: a painted counter on wheels under a striped canvas roof, its goods laid out.
        void WestStand(Kit k, CityFronts fronts, Vector3 at, string hex, string name, int seed)
        {
            var paint = Pt(hex, 0.45f); var wood = Sf("timber", "#8E6A46"); var cream = Sf("weave", "#F4ECDB"); var cloth = Sf("weave", hex); var brass = Pt("#C9A45C", 0.7f); const float w = 1.35f, d = 0.75f;
            k.Block(paint, at + V(0, 0.34f, 0), V(w * 2, 0.72f, d * 2)); k.Block(wood, at + V(0, 1.06f, 0), V(w * 2 + 0.2f, 0.06f, d * 2 + 0.2f)); foreach (int e in new[] { -1, 1 }) for (int j = 0; j < 4; j++) k.Box(brass, at + V(-w + 0.34f + j * 0.67f, 0.7f, e * (d + 0.01f)), V(0.56f, 0.5f, 0.02f), 0, 0.5f, true, true);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { k.Cyl(wood, at + V(a * w, 1.1f, b * d), 0.035f, 1.4f, 8); k.Tube(Pt("#3A2E24", 0.4f), at + V(a * 0.85f, 0.32f, b * (d + 0.03f)), at + V(a * 0.85f, 0.32f, b * (d + 0.1f)), 0.32f, 18); k.Tube(brass, at + V(a * 0.85f, 0.32f, b * (d + 0.1f)), at + V(a * 0.85f, 0.32f, b * (d + 0.14f)), 0.07f, 10); }
            const int n = 10; for (int j = 0; j < n; j++) { float a = -w - 0.3f + j * (w * 2 + 0.6f) / n, b = a + (w * 2 + 0.6f) / n; var m = j % 2 == 0 ? cloth : cream; foreach (int e in new[] { -1, 1 }) { Vector3 r0 = at + V(a, 3.05f, 0), r1 = at + V(b, 3.05f, 0), e0 = at + V(a, 2.45f, e * (d + 0.4f)), e1 = at + V(b, 2.45f, e * (d + 0.4f)), dn = V(0, -0.24f, 0); void Both(Vector3 p, Vector3 q, Vector3 r, Vector3 s) { k.Quad(m, p, q, r, s, Vector2.zero, Vector2.up * 0.6f, new Vector2(0.17f, 0.6f), Vector2.right * 0.17f); k.Quad(m, s, r, q, p, Vector2.zero, Vector2.up * 0.6f, new Vector2(0.17f, 0.6f), Vector2.right * 0.17f); } Both(e0, r0, r1, e1); Both(e0 + dn, e0, e1, e1 + dn); } }
            Solids.Add(new Rect(at.x - w - 0.1f, at.z - d - 0.1f, w * 2 + 0.2f, d * 2 + 0.2f)); foreach (int e in new[] { -1, 1 }) Sign(at + V(0, 2.3f, e * (d + 0.44f)), e > 0 ? 0 : 180, name, hex, 2.2f, 0.34f, root);
            fronts.Details.Add(g =>
            {
                string[] goods = { "#E8C36A", "#C8452F", "#4FB3BF", "#F4F1E8", "#5B5FC7", "#4C8B3B" };
                for (int j = 0; j < 9; j++) for (int e = -1; e <= 1; e++) { var c = at + V(-1.12f + j * 0.28f, 1.12f, e * 0.46f); var m = Pt(goods[(j + e + seed + 6) % 6], 0.5f); if ((seed + j) % 3 == 0) g.Dome(m, c, 0.1f, 0.11f, 9, 3); else if ((seed + j) % 3 == 1) g.Cyl(m, c, 0.07f, 0.17f, 9); else g.Block(m, c, V(0.2f, 0.12f, 0.26f), j * 13); }
                g.Tube(brass, at + V(-w, 2.1f, 0), at + V(w, 2.1f, 0), 0.015f, 6); for (int j = 0; j < 8; j++) { var c = at + V(-1.1f + j * 0.31f, 2.08f, 0); g.Tube(brass, c, c - V(0, 0.12f, 0), 0.006f, 4, false); g.Block(Pt(goods[(j * 2 + seed) % 6], 0.4f), c - V(0, 0.42f, 0), V(0.16f, 0.3f, 0.08f), j * 21); }
            });
        }

        // ---------- Santa Monica Place ----------

        /// The court of the mall: its floor, its pool, the terrace with its rails and the escalators that take you up.
        IEnumerator WestPlaceSteps()
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(-90, 196, -10, 232)); fronts.Pick = WestPromenade; float x0 = West.CourtX - West.CourtHalf, x1 = West.CourtX + West.CourtHalf, Up = West.TerraceUp, z0 = West.TerraceZ0, z1 = West.TerraceZ1;
            var pale = Sf("slabs", "#E0D8CA"); var warm = Sf("slabs", "#C4A988"); var dark = Sf("slabs", "#7F776B"); var white = Pt("#F1F1EC", 0.4f); var steel = Pt("#AEB6BB", 0.65f); var rail = Pt("#9FB6BE", 0.75f); var bar = Pt("#4A5056", 0.5f); var step = Pt("#3C4146", 0.5f);
            k.Ground(pale, Rect.MinMaxRect(-90, 206, -10, 222), 0.02f); k.Ground(pale, Rect.MinMaxRect(x0, 196, x1, 206), 0.02f); k.Ground(pale, Rect.MinMaxRect(x0, 222, x1, 232), 0.02f);
            for (float x = -84; x < -10; x += 8) if (x < x0 - 1 || x > x1 + 1) k.Ground(warm, Rect.MinMaxRect(x - 1.2f, 206, x + 1.2f, 222), 0.028f);
            // Rings in the floor round the pool.
            var c0 = V(West.CourtX, 0, 203); foreach (var (r, m, y) in new[] { (6.6f, warm, 0.028f), (5.4f, pale, 0.034f), (4.4f, dark, 0.04f), (4.1f, warm, 0.046f) }) k.Disc(m, c0 + Vector3.up * y, r, 40);
            WestFountain(k, c0); yield return null;
            // The terrace: a slab on slim columns, glass along its edge.
            k.Box(white, V(West.CourtX, Up - 0.16f, (z0 + z1) / 2), V(x1 - x0, 0.3f, z1 - z0), 0, 0.5f, true, true); k.Ground(Sf("timber", "#A8794C"), Rect.MinMaxRect(x0, z0 + 0.1f, x1, z1), Up + 0.005f);
            foreach (float x in new[] { x0 + 1.2f, -53.5f, -46.5f, x1 - 1.2f }) k.Cyl(white, V(x, 0, z0 + 0.5f), 0.2f, Up - 0.3f, 14);
            float from = x0; foreach (float x in West.StairX) { Glass(from, x - 1.27f); from = x + 1.27f; } Glass(from, x1);
            void Glass(float a, float b) { int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / 1.6f)); for (int i = 0; i < n; i++) { float u = Mathf.Lerp(a, b, i / (float)n), v = Mathf.Lerp(a, b, (i + 1f) / n); k.Box(rail, V((u + v) / 2, Up + 0.55f, z0), V(v - u - 0.06f, 0.95f, 0.03f), 0, 0.5f, true, true); k.Box(bar, V(u, Up + 0.5f, z0), V(0.05f, 1.1f, 0.05f)); } k.Box(bar, V((a + b) / 2, Up + 1.07f, z0), V(b - a, 0.06f, 0.09f), 0, 0.5f, true, true); }
            yield return null;
            // The escalators: steel sides, glass, a black handrail and the steps between.
            foreach (float x in West.StairX)
            {
                float s0 = West.StairZ, s1 = z0 + 0.3f, slope = Mathf.Atan2(Up, s1 - s0) * Mathf.Rad2Deg, len = Mathf.Sqrt(Up * Up + (s1 - s0) * (s1 - s0)); var turn = Quaternion.Euler(-slope, 0, 0); const int n = 24;
                for (int i = 0; i < n; i++) { float a = s0 + (s1 - s0) * i / n, b = s0 + (s1 - s0) * (i + 1) / n, y = Up * (i + 0.5f) / n; k.Box(step, V(x, y - 0.12f, (a + b) / 2), V(2.2f, 0.24f, b - a + 0.01f), 0, 0.5f, true, true); k.Box(Pt("#F2B92E", 0.3f), V(x, y + 0.003f, a + 0.03f), V(2.16f, 0.006f, 0.05f)); }
                foreach (int e in new[] { -1, 1 })
                {
                    float sx = x + e * 1.27f; k.Box(steel, V(sx, Up / 2 - 0.12f, (s0 + s1) / 2), V(0.24f, 0.62f, len), turn, Vector2.one * 0.5f, true, true); k.Box(rail, V(sx, Up / 2 + 0.55f, (s0 + s1) / 2), V(0.03f, 0.75f, len), turn, Vector2.one * 0.5f, true, true);
                    k.Tube(Pt("#17181A", 0.5f), V(sx, 0.96f, s0), V(sx, Up + 0.96f, s1), 0.05f, 8); k.Tube(Pt("#17181A", 0.5f), V(sx, 0.96f, s0), V(sx, 0.2f, s0 - 0.12f), 0.05f, 8);
                }
                // Closed in at the sides and underneath, so nobody walks in where it's too low to stand.
                foreach (int e in new[] { -1, 1 }) Sheet(k, steel, V(x + e * 1.27f, 0, s0 + 0.1f), V(x + e * 1.27f, 0, z0), V(x + e * 1.27f, Up - 0.3f, z0), V(x + e * 1.27f, 0.05f, s0 + 0.1f));
                k.Box(steel, V(x, (Up - 0.6f) / 2, z0 - 1.1f), V(2.8f, Up - 0.6f, 0.4f), 0, 0.5f, true, true);
            }
            yield return null;
            // White steel ribs over the court, and the name over both ways in.
            for (int j = 0; j < 5; j++) { float z = 198 + j * 7.5f; Vector3 P(int i) { float a = i * Mathf.PI / 12; return V(West.CourtX - Mathf.Cos(a) * West.CourtHalf, 12.6f + Mathf.Sin(a) * 4.6f, z); } for (int i = 0; i < 12; i++) k.Tube(white, P(i), P(i + 1), 0.13f, 8, false); if (j < 4) for (int i = 2; i <= 10; i += 2) k.Tube(white, P(i), P(i) + V(0, 0, 7.5f), 0.07f, 6, false); }
            foreach (int e in new[] { -1, 1 }) { float x = e < 0 ? -89.6f : -10.4f; k.Box(white, V(x, 6.2f, West.ThirdZ), V(0.7f, 1.5f, 16), 0, 0.5f, true, true); k.Box(steel, V(x, 5.4f, West.ThirdZ), V(0.9f, 0.12f, 16), 0, 0.5f, true, true); Sign(V(x + e * 0.38f, 6.22f, West.ThirdZ), e > 0 ? 90 : 270, "SANTA MONICA PLACE", "#C4562F", 10.4f, 1.1f, root); }
            // The four walls that look onto the court: slats of warm wood, a hanging garden and a tall lit picture on each.
            for (int n = 0; n < 4; n++)
            {
                int e = n % 2 == 0 ? -1 : 1; float wx = e < 0 ? x0 : x1, za = n < 2 ? 196.4f : 222.4f, zb = za + 9.2f, inward = -e, zm = (za + zb) / 2; var slat = Sf("timber", "#A8794C"); var back = Pt("#3B3129", 0.25f);
                void On(Material m, float z, float y, float o, float wide, float high, float thick) => k.Box(m, V(wx + inward * o, y, z), V(thick, high, wide), 0, 0.5f, true, true);
                On(back, zm, 5.6f, 0.03f, zb - za, 10, 0.06f); for (float z = za + 0.12f; z < zb; z += 0.3f) On(slat, z, 5.6f, 0.1f, 0.15f, 10, 0.1f); foreach (float y in new[] { 0.55f, 10.65f }) On(white, zm, y, 0.12f, zb - za + 0.2f, 0.14f, 0.2f);
                float g0 = n % 3 == 0 ? za + 0.7f : zb - 4.1f, p0 = n % 3 == 0 ? zb - 2.4f : za + 2.4f; On(Pt("#2F3A2A", 0.1f), g0 + 1.7f, 5.4f, 0.18f, 3.4f, 7.4f, 0.1f); string[] greens = { "4C7D3A", "5B8B45", "7E9A56" }, blooms = { "#E07FA0", "#F0B03C", "#F4F1E8" };
                for (int i = 0; i < 6; i++) for (int j = 0; j < 12; j++) { float z = g0 + 0.3f + i * 0.56f + j % 2 * 0.2f, y = 2.0f + j * 0.6f, r = 0.3f + (i * 7 + j * 3 + n) % 5 * 0.03f; k.Dome(LeafMat(greens[(i + j * 2 + n) % 3]), V(wx + inward * 0.2f, y, Mathf.Min(z, g0 + 3.2f)), r, r * 1.1f, 8, 3); if ((i * 5 + j * 3 + n) % 7 == 0) k.Dome(Pt(blooms[(i + j) % 3], 0.2f), V(wx + inward * (0.2f + r * 0.8f), y + 0.12f, Mathf.Min(z, g0 + 3.2f)), 0.09f, 0.1f, 6, 2); }
                On(Pt("#22272C", 0.5f), p0, 5.6f, 0.2f, 3.1f, 6.3f, 0.12f); lit.Box(Shapes.Glow(Shapes.Hex(new[] { "#F2C46B", "#6FC1C9", "#F09A7A", "#9BC58A" }[n])), V(wx + inward * 0.27f, 5.6f, p0), V(0.03f, 6, 2.8f), 0, 0.5f, true, true);
                Sign(V(wx + inward * 0.3f, 7.4f, p0), inward > 0 ? 90 : 270, new[] { "SUMMER", "OCEAN", "SUNSET", "GOOD" }[n], new[] { "#C4562F", "#1F6E78", "#A8432F", "#3F7040" }[n], 2.5f, 0.75f, root); Sign(V(wx + inward * 0.3f, 6.4f, p0), inward > 0 ? 90 : 270, new[] { "STARTS HERE", "AIR SALE", "ON THE ROOF", "MORNING" }[n], new[] { "#C4562F", "#1F6E78", "#A8432F", "#3F7040" }[n], 2.5f, 0.5f, root);
                yield return null;
            }
            // Palms and planters down the ways in.
            foreach (float x in new[] { -80f, -72, -28, -20 }) { var at = V(x, 0, 217.5f); k.Block(Sf("concrete", "#D8D0C0"), at, V(1.9f, 0.5f, 1.9f)); k.Block(Sf("dirt", "#5A4634"), at + Vector3.up * 0.48f, V(1.7f, 0.04f, 1.7f)); Solids.Add(new Rect(at.x - 0.95f, at.z - 0.95f, 1.9f, 1.9f)); Palm(at + Vector3.up * 0.4f, 8 + (int)-x % 3); }
            foreach (float x in new[] { -84f, -76, -24, -16 }) GlobeLamp(k, V(x, 0, 217.5f), 4.2f);
            fronts.Details.Add(d =>
            {
                var p = PenAt(d, Vector3.zero); foreach (float x in new[] { -80f, -72, -28, -20 }) { Agave(p, x + 0.5f, 217.1f, 0.6f, (int)x, 0.5f); Shrub(p, x - 0.5f, 218, 0.36f, "5B8B45", "#E07FA0", (int)x, 0.48f); }
                // Tables upstairs with the view down the court, and benches round the pool.
                for (int i = 0; i < 7; i++) { float x = x0 + 3 + i * 4.7f; BayTable(d, V(x, Up + 0.01f, i % 2 == 0 ? z0 + 2.4f : z0 + 4.4f), i * 29, i % 2 == 0 ? "#2F7F86" : "#E3A13C", "#F1EFE8"); }
                foreach (float x in new[] { x0 + 1, x1 - 1 }) for (int i = 0; i < 3; i++) Shrub(p, x, z0 + 1.4f + i * 1.1f, 0.42f, "5B8B45", i % 2 == 0 ? "#F0B03C" : "#D9472F", i + (int)x, Up);
                for (int i = 0; i < 4; i++) { float a = (i * 60 + 0) * Mathf.Deg2Rad + Mathf.PI; Bench(p, c0.x + Mathf.Cos(a) * 5.7f, c0.z + Mathf.Sin(a) * 5.4f, i == 0 ? 270 : i == 3 ? 90 : 180); }
                foreach (int e in new[] { -1, 1 }) BulbString(d, V(x0 + 0.3f, 7, 210 + e * 6), V(x1 - 0.3f, 7, 210 - e * 6), 1.2f, 0.9f);
            });
            var close = CloseFrontsSteps(fronts, k, lit, "Mall court"); while (close.MoveNext()) yield return null;
        }

        /// A low round pool with a ring of jets.
        void WestFountain(Kit k, Vector3 at)
        {
            const float R = 2.7f; const int n = 32; var up = Vector3.up; var stone = Sf("marble", "#DCD5C8"); var foam = Shapes.Mat(Shapes.Hex("#E6F1F4"), 0.8f);
            k.Ring(stone, at, R, 0.46f, n); k.Ring(stone, at, R - 0.45f, 0.46f, n, 0, 360, true); k.Disc(WestPool, at + up * 0.34f, R - 0.44f, n);
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; Vector3 O(float q, float r) => at + V(Mathf.Cos(q) * r, 0.46f, Mathf.Sin(q) * r); k.Quad(stone, O(a, R), O(a, R - 0.45f), O(b, R - 0.45f), O(b, R), Vector2.zero, Vector2.up * 0.24f, new Vector2(0.3f, 0.24f), new Vector2(0.3f, 0)); }
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; Vector3 o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); Vector3 J(float t) => at + o * Mathf.Lerp(R - 0.6f, 0.3f, t) + up * (0.36f + 7.2f * t * (1 - t)); for (int j = 0; j < 7; j++) k.Tube(foam, J(j / 7f), J((j + 1) / 7f), 0.026f, 5, false); }
            foreach (var (w, d) in new[] { (R, 1.05f), (R * 0.74f, R * 0.68f), (1.05f, R) }) Solids.Add(new Rect(at.x - w, at.z - d, w * 2, d * 2));
        }
    }
}
