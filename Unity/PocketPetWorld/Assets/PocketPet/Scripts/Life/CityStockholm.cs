using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Stockholm Centralen, at the top of Vasagatan: the city round it is Norrhamn.cs, the platforms, the tracks and the
    /// tunnel north are those of every city with trains (EuroCityStation.cs), and this is what's its own.
    public class StockholmCentralen : EuroCity
    {
        public override string Id => "sweden";
        public override string Name => "Stockholm Centralen";
        public override string Language => "Swedish";
        public override string Hello => "Hej!";
        public override string Thanks => "Tack!";
        public override Vector2 Origin => new Vector2(0, -21000);
        public override Rect Ground => Rect.MinMaxRect(-100, 760, 300, 1500);
        protected override Rect City => Rect.MinMaxRect(-100, 760, 300, 1070);
        protected override bool StationClock => false; protected override float SX => 100;
        protected override float SZ => 872;
        protected override float HallHigh => 16;
        protected override int ShedKind => 1;
        protected override string Paving => "#7A746E"; protected override string Grass => "#6F9A4E"; protected override string Awning => "#1E3A5F";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.Linden; protected override Town.EuroPlant YardTree => Town.EuroPlant.Birch;
        protected override Material HallWall => EuroTex.Stone("#DDBF87"); protected override Material HallTrim => EuroTex.Stone("#F0E6D0"); protected override string FloorHex => "#D9D3C6";
        protected override string[] Posters => new[] { "GÖTEBORG", "MALMÖ", "KØBENHAVN", "KIRUNA", "OSLO", "HAMBURG", "BERLIN", "PARIS" };
        protected override void Plan() { }
        protected override void Spots() { }

        /// The ground of r that isn't the station's.
        public List<Rect> Round(Rect r) => Without(r, new List<Rect> { Ground });

        /// Ochre walls under a black tin roof: tall round windows, a middle with the king's three crowns and the clock, a pavilion at each end.
        protected override void Front(Kit k, float x0, float x1, float z, float H)
        {
            var tin = Surf.Get("brushed", "#3E444B", 0.5f) ?? M("#3E444B", 0.45f); var copper = Surf.Get("brushed", "#6E9C8A", 0.5f) ?? M("#6E9C8A", 0.35f); var pane = M("#2D3846", 0.88f); var face = Vector3.back * 0.02f; float back = SZ + Hall1;
            foreach (var (y, high, reach) in new[] { (9f, 0.6f, 0.5f), (H - 0.7f, 0.9f, 0.9f) }) Town.EuroLedge(k, HallTrim, P(x0, y, z), P(x1, y, z), high, reach);
            Windows(k, x0 + 14, SX - 14, z, 6, 10.4f, H - 1.3f, 2.4f); Windows(k, SX + 14, x1 - 14, z, 6, 10.4f, H - 1.3f, 2.4f); k.Hip(tin, P(SX, H + 0.9f, (z + back) / 2), x1 - x0, back - z, 6.5f, 0, 0.7f, 0.5f);
            // A pavilion at each end, a floor taller, with its own steep roof and a gilded ball.
            foreach (int e in new[] { -1, 1 })
            {
                float a = e < 0 ? x0 - 0.4f : x1 - 13.6f, b = a + 14, c = (a + b) / 2; B(k, HallWall, a, b, 9.2f, 22, z - 0.7f, z + 13); foreach (float y in new[] { 9.2f, 15.6f, 21.6f }) B(k, HallTrim, a - 0.35f, b + 0.35f, y, y + 0.55f, z - 1.05f, z + 13.35f); foreach (float x in new[] { a + 0.7f, b - 0.7f }) B(k, HallTrim, x - 0.7f, x + 0.7f, 9.7f, 21.6f, z - 0.95f, z - 0.7f);
                Windows(k, a + 1.6f, b - 1.6f, z - 0.7f, 3, 10.7f, 14.9f, 2.1f); Windows(k, a + 1.6f, b - 1.6f, z - 0.7f, 3, 17, 20.6f, 2.1f); k.Hip(tin, P(c, 22.15f, z + 6.15f), 14, 13.7f, 7, 0, 0.6f, 0.5f); k.Cyl(copper, P(c, 28.2f, z + 6.15f), 1.3f, 1.8f, 12, true, 0.5f, 0.7f); k.Dome(gold, P(c, 30.3f, z + 6.15f), 0.45f, 0.5f, 10, 4); k.Dome(gold, P(c, 30.3f, z + 6.15f), 0.45f, -0.5f, 10, 4);
                foreach (float x in new[] { a + 1.2f, b - 1.2f }) { k.Block(brick, P(x, 22, z + 11), new Vector3(1.3f, 5, 1.1f), 0, 0.5f); B(k, HallTrim, x - 0.8f, x + 0.8f, 27, 27.25f, z + 10.3f, z + 11.7f); }
            }
            // The middle: one great arch of glass over the way in, columns, a gable with the arms, the clock.
            float f = z - 1.6f; Vector3 F(float x, float y, float o) => P(SX + x, y, f - o); B(k, HallWall, SX - 13, SX + 13, 9.1f, 23, f, z + 8); B(k, HallTrim, SX - 13.4f, SX + 13.4f, 9.1f, 9.9f, f - 0.4f, z + 8.1f); B(k, HallTrim, SX - 13.4f, SX + 13.4f, 22.2f, 23, f - 0.4f, z + 8.1f);
            Town.EuroArches(k, HallTrim, F(-8.2f, 10, 0.1f), F(8.2f, 10, 0.1f), 11.8f, 1, 0.92f, 4.1f, 1, 0.3f, pane, HallTrim); for (int i = -3; i <= 3; i++) k.Box(HallTrim, F(i * 1.9f, 13.2f + (3 - Mathf.Abs(i)) * 0.55f, 0.24f), new Vector3(0.16f, 6.4f + (3 - Mathf.Abs(i)) * 1.1f, 0.14f)); foreach (float y in new[] { 12.4f, 15.2f }) k.Box(HallTrim, F(0, y, 0.24f), new Vector3(14.6f, 0.18f, 0.14f));
            foreach (int e in new[] { -1, 1 }) foreach (float x in new[] { 9.6f, 11.9f }) { k.Cyl(HallTrim, F(e * x, 9.9f, 0.55f), 0.62f, 0.5f, 14); k.Cyl(HallTrim, F(e * x, 10.4f, 0.55f), 0.48f, 11, 14, false, 0.5f, 0.41f); k.Block(HallTrim, F(e * x, 21.4f, 0.55f), new Vector3(1.2f, 0.8f, 1.2f)); }
            Town.EuroPediment(k, HallTrim, tin, F(-13.6f, 23, 0.3f), F(13.6f, 23, 0.3f), 5, 9); k.Tube(HallTrim, F(0, 25.1f, 0.3f), F(0, 25.1f, 0.85f), 1.7f, 26); k.Tube(white, F(0, 25.1f, 0.5f), F(0, 25.1f, 0.92f), 1.45f, 26); for (int i = 0; i < 12; i++) { float g = i * Mathf.PI / 6; k.Box(dark, F(Mathf.Sin(g) * 1.2f, 25.1f + Mathf.Cos(g) * 1.2f, 0.94f), new Vector3(0.09f, 0.26f, 0.04f), Quaternion.Euler(0, 0, -i * 30), Vector2.one); } k.Box(dark, F(0, 25.5f, 0.96f), new Vector3(0.11f, 0.95f, 0.04f)); k.Box(dark, F(0.32f, 25.1f, 0.96f), new Vector3(0.68f, 0.11f, 0.04f));
            // Three gilded crowns over the glass.
            foreach (var (cx, cy) in new[] { (-1.5f, 20.2f), (1.5f, 20.2f), (0f, 18.7f) }) { k.Box(gold, F(cx, cy, 0.42f), new Vector3(1.1f, 0.24f, 0.16f)); for (int i = -1; i <= 1; i++) { k.Tube(gold, F(cx + i * 0.42f, cy + 0.1f, 0.42f), F(cx + i * 0.52f, cy + 0.72f, 0.42f), 0.12f, 6, true, 0.04f); k.Dome(gold, F(cx + i * 0.52f, cy + 0.72f, 0.42f), 0.1f, 0.12f, 6, 2); } }
            // The canopy over the four arches, hung on rods, with the name along its edge.
            B(k, tin, SX - 24, SX + 24, 8.35f, 8.6f, z - 7.6f, z - 0.2f); B(k, M("#1E3A5F", 0.4f), SX - 24, SX + 24, 8.2f, 8.95f, z - 7.75f, z - 7.6f); B(k, glow, SX - 22, SX + 22, 8.28f, 8.35f, z - 4.2f, z - 3.8f, true); for (int i = 0; i < 9; i++) { float x = SX - 22 + i * 5.5f; if (Mathf.Abs(x - SX) > 13.5f) k.Tube(iron, P(x, 13.4f, z - 0.1f), P(x, 8.7f, z - 7.2f), 0.05f, 5); k.Tube(iron, P(x, 6.2f, z), P(x, 8.3f, z - 2.4f), 0.07f, 5); }
            Letters(P(SX, 8.58f, z - 7.78f), 180, "STOCKHOLM CENTRAL", "#F2F0EA", 13, 0.52f);
            // Two flags on the roof.
            var blue = M("#1F5FA8", 0.15f); var yellow = M("#F2C230", 0.15f); foreach (int e in new[] { -1, 1 })
            {
                var p = P(SX + e * 26, H + 5, z + 9); k.Tube(white, p, p + Vector3.up * 8.5f, 0.08f, 7, true, 0.04f); k.Dome(gold, p + Vector3.up * 8.5f, 0.12f, 0.16f, 7, 2); Vector3 W(float t, float y) => p + new Vector3(t * 3.2f, 6.2f + y, Mathf.Sin(t * 6) * 0.18f * t);
                void Bit(Material m, float t0, float t1, float y0, float y1, float o) { for (int s = 0; s < 4; s++) { float a = Mathf.Lerp(t0, t1, s / 4f), b = Mathf.Lerp(t0, t1, (s + 1) / 4f); foreach (int q in new[] { -1, 1 }) { var d = Vector3.forward * (o * q); if (q < 0) k.Face(m, W(a, y0) + d, W(a, y1) + d, W(b, y1) + d, W(b, y0) + d, Vector2.one); else k.Face(m, W(b, y0) + d, W(b, y1) + d, W(a, y1) + d, W(a, y0) + d, Vector2.one); } } }
                Bit(blue, 0, 1, 0, 2, 0.01f); Bit(yellow, 0.3f, 0.42f, 0, 2, 0.02f); Bit(yellow, 0, 1, 0.85f, 1.15f, 0.021f);
            }
        }

        /// The streets either side: stone houses, passages through to the trains, lindens and lamps. The man who built the railways stands in the square.
        protected override IEnumerator Sights()
        {
            var bronze = M("#4C6B4E", 0.6f); var granite = EuroTex.Stone("#8E8A86"); int n = 0;
            foreach (var (z0, z1) in new[] { (758f, 846f), (854f, 946f), (954f, 1042f) })
            {
                foreach (int e in new[] { 0, 1 })
                {
                    float x0 = e == 0 ? 8 : 164, x1 = x0 + 28; var cut = new[] { z0, z0 + 30, z0 + 57, z1 };
                    for (int i = 0; i < 3; i++) House(x0, cut[i], x1, cut[i + 1], (n + e) % 4 == 1 ? "palace" : "stone town", 4 + (n * 5 + 2) % 3, 4100 + n++ * 37, 12 | (i == 0 ? 1 : 0) | (i == 2 ? 2 : 0));
                    K(x0 + 14, z0 + 44).Ground(slabs, L.R(x0 - 3, z0, x1 + 3, z1), 0.011f, 0.5f);
                }
                yield return null;
            }
            foreach (float z in new[] { 850f, 950f }) foreach (float x in new[] { 5f, 161f }) K(x + 17, z).Ground(slabs, L.R(x, z - 4, x + 34, z + 4), 0.014f, 0.5f);
            foreach (float x in new[] { 6.4f, 193.6f }) { Lamps(x, 772, x, 1036, 10); for (int i = 0; i < 9; i++) Trees(Town.EuroPlant.Linden, 8, x, 786 + i * 29.3f); }
            Benches(42, 830, 42, 900, 3, 90); Benches(158, 830, 158, 900, 3, 270);
            var at = P(SX, SZ - 90); var k = K(SX, SZ - 90); for (int s = 0; s < 3; s++) k.Block(granite, at + Vector3.up * (s * 0.18f), new Vector3(5.4f - s, 0.18f, 5.4f - s)); k.Block(granite, at + Vector3.up * 0.54f, new Vector3(1.9f, 3.2f, 1.9f), 0, 0.5f); k.Box(granite, at + Vector3.up * 3.84f, new Vector3(2.3f, 0.24f, 2.3f), 0, 0.5f, true, true); Town.EuroStatue(k, bronze, at + Vector3.up * 3.96f, 3.2f, 180, 1); Solid(SX - 2.7f, SZ - 92.7f, SX + 2.7f, SZ - 87.3f);
            Letters(at + new Vector3(0, 2.4f, -0.97f), 180, "NILS ERICSON", "#D9B24A", 1.6f, 0.2f); foreach (int e in new[] { -1, 1 }) Trees(Town.EuroPlant.Flowers, 1, SX + e * 4.4f, SZ - 92, SX + e * 4.4f, SZ - 88);
            yield return null;
        }
    }

    public static partial class Norrhamn
    {
        /// The station, and the blocks of the grid it takes.
        public static readonly StockholmCentralen Central = new StockholmCentralen();
        static readonly Rect StationBlocks = Rect.MinMaxRect(8, 758, 192, 1056);
    }
}
