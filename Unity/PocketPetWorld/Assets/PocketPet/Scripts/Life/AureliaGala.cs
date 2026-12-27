using UnityEngine;

namespace PocketPet
{
    /// The way in to the Palazzo Fontana on gala night, beside the great fountain: a marble porch with a broken pediment, the family's
    /// arms in gold, a red carpet between brass posts, two fire bowls and a banner down each side.
    public static partial class Aurelia
    {
        public const float GalaX = -219, GalaZ = 455;
        static void GalaPorch()
        {
            var k = K(GalaX, 454); var gold = Shapes.Mat(Shapes.Hex("#C99B3F"), 0.8f); var red = Surf.Get("weave", "#8E1C28", 1) ?? Shapes.Mat(Shapes.Hex("#8E1C28"), 0.1f); var oak = Surf.Get("planks", "#4A2C1A", 1) ?? Shapes.Mat(Shapes.Hex("#4A2C1A"), 0.4f); var glow = Shapes.Glow(Shapes.Hex("#FFD089")); var fire = Shapes.Glow(Shapes.Hex("#FF9A3C")); var iron = Shapes.Mat(Shapes.Hex("#26262A"), 0.5f);
            Vector3 A(float x, float y, float o) => P(GalaX + x, y, GalaZ - o);
            // Two steps, piers, columns, an entablature and a broken pediment.
            k.Block(marble, A(0, 0, 0.9f), new Vector3(5.6f, 0.02f, 1.8f)); foreach (int e in new[] { -1, 1 })
            {
                k.Block(travertine, A(e * 1.75f, 0, 0.35f), new Vector3(0.9f, 4.3f, 0.7f)); k.Block(marble, A(e * 1.75f, 0, 0.95f), new Vector3(0.78f, 0.7f, 0.78f)); Town.EuroColumn(k, marble, A(e * 1.75f, 0.7f, 0.95f), 0.25f, 3.5f, true, 20); k.Block(marble, A(e * 1.75f, 4.2f, 0.95f), new Vector3(0.72f, 0.18f, 0.72f));
                k.Box(travertine, A(e * 1.05f, 5.62f, 0.62f), new Vector3(1.9f, 0.24f, 1.3f), Quaternion.Euler(0, 0, -e * 24), Vector2.one * 0.5f, true, true); k.Box(marble, A(e * 1.05f, 5.78f, 0.62f), new Vector3(2.0f, 0.1f, 1.42f), Quaternion.Euler(0, 0, -e * 24), Vector2.one * 0.5f, true, true);
                // Fire bowls on tall iron stands.
                var b = A(e * 3.0f, 0, 1.5f); for (int i = 0; i < 3; i++) { float a = i * Mathf.PI * 2 / 3; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Tube(iron, b + o * 0.28f, b + o * 0.1f + Vector3.up * 1.25f, 0.018f, 6); } k.Cyl(iron, b + Vector3.up * 1.2f, 0.12f, 0.24f, 18, true, 0.5f, 0.3f); for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = i * 0.022f; k.Tube(i % 3 == 0 ? glow : fire, b + new Vector3(Mathf.Cos(a) * r, 1.4f, Mathf.Sin(a) * r), b + new Vector3(Mathf.Cos(a + 0.5f) * r * 0.5f, 1.68f + (9 - i) * 0.032f, Mathf.Sin(a + 0.5f) * r * 0.5f), 0.055f, 7, true, 0.006f); }
                Solid(GalaX + e * 1.75f - 0.45f, GalaZ - 1.35f, GalaX + e * 1.75f + 0.45f, GalaZ + 0.1f); Solid(GalaX + e * 3.0f - 0.25f, GalaZ - 1.75f, GalaX + e * 3.0f + 0.25f, GalaZ - 1.25f);
                // Banners: red, fringed in gold, with a painted star.
                float bx = e * 3.05f; k.Tube(gold, A(bx - 0.65f, 6.6f, 0.34f), A(bx + 0.65f, 6.6f, 0.34f), 0.03f, 10); k.Box(red, A(bx, 4.65f, 0.3f), new Vector3(1.1f, 3.8f, 0.03f)); foreach (int s in new[] { -1, 1 }) k.Box(gold, A(bx + s * 0.5f, 4.65f, 0.32f), new Vector3(0.035f, 3.8f, 0.01f)); for (int i = 0; i < 16; i++) k.Tube(gold, A(bx - 0.52f + i * 0.0693f, 2.75f, 0.3f), A(bx - 0.52f + i * 0.0693f, 2.58f, 0.3f), 0.011f, 5); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4, r = i % 2 == 0 ? 0.36f : 0.2f; Vector3 S(float t, float q) => A(bx + Mathf.Sin(t) * q, 5.2f + Mathf.Cos(t) * q, 0.325f); k.Tri(gold, A(bx, 5.2f, 0.33f), S(a - 0.39f, 0.09f), S(a, r), Vector2.zero, Vector2.up, Vector2.one); k.Tri(gold, A(bx, 5.2f, 0.33f), S(a, r), S(a + 0.39f, 0.09f), Vector2.zero, Vector2.up, Vector2.one); }
            }
            k.Block(travertine, A(0, 4.38f, 0.65f), new Vector3(4.4f, 0.62f, 1.3f)); k.Box(marble, A(0, 5.04f, 0.68f), new Vector3(4.7f, 0.12f, 1.5f), Quaternion.identity, Vector2.one * 0.5f, true, true); k.Box(gold, A(0, 4.45f, 1.31f), new Vector3(4.3f, 0.03f, 0.02f)); k.Box(gold, A(0, 4.93f, 1.31f), new Vector3(4.3f, 0.03f, 0.02f));
            // The arms in the gap: a shield with a fountain on it, and a crown.
            k.Tube(gold, A(0, 5.95f, 0.62f), A(0, 5.95f, 0.78f), 0.42f, 28); k.Tube(red, A(0, 5.95f, 0.78f), A(0, 5.95f, 0.8f), 0.36f, 28); foreach (float x in new[] { -0.16f, 0f, 0.16f }) k.Tube(gold, A(x * 0.4f, 5.75f, 0.82f), A(x, 6.1f - Mathf.Abs(x) * 0.6f, 0.82f), 0.022f, 8, true, 0.012f); k.Box(gold, A(0, 5.73f, 0.82f), new Vector3(0.42f, 0.05f, 0.04f)); for (int i = 0; i < 5; i++) { k.Tube(gold, A(-0.24f + i * 0.12f, 6.36f, 0.7f), A(-0.28f + i * 0.14f, 6.58f, 0.7f), 0.026f, 6, true, 0.01f); k.Dome(gold, A(-0.28f + i * 0.14f, 6.58f, 0.7f), 0.03f, 0.04f, 8, 3); }
            // Oak doors, five panels each, with rings you could moor a boat to.
            k.Block(iron, A(0, 0, 0.06f), new Vector3(2.62f, 4.3f, 0.06f)); foreach (int e in new[] { -1, 1 }) { k.Box(oak, A(e * 0.64f, 1.72f, 0.14f), new Vector3(1.24f, 3.4f, 0.09f)); for (int i = 0; i < 5; i++) { float y = 0.42f + i * 0.65f; k.Box(oak, A(e * 0.64f, y, 0.2f), new Vector3(0.96f, 0.5f, 0.04f)); foreach (int s in new[] { -1, 1 }) { k.Box(gold, A(e * 0.64f, y + s * 0.27f, 0.2f), new Vector3(1.0f, 0.02f, 0.025f)); k.Box(gold, A(e * 0.64f + s * 0.5f, y, 0.2f), new Vector3(0.02f, 0.56f, 0.025f)); } } for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7, c = a + Mathf.PI / 7; k.Tube(gold, A(e * 0.2f + Mathf.Cos(a) * 0.09f, 1.32f + Mathf.Sin(a) * 0.09f, 0.26f), A(e * 0.2f + Mathf.Cos(c) * 0.09f, 1.32f + Mathf.Sin(c) * 0.09f, 0.26f), 0.012f, 6, false); } }
            k.Box(glow, A(0, 3.86f, 0.16f), new Vector3(2.4f, 0.7f, 0.04f)); for (int i = 0; i < 7; i++) { float a = Mathf.PI * i / 6; k.Tube(iron, A(0, 3.52f, 0.2f), A(Mathf.Cos(a) * 1.2f, 3.52f + Mathf.Sin(a) * 0.68f, 0.2f), 0.014f, 6); }
            // The carpet, and brass posts with red rope down both sides of it.
            k.Box(red, A(0, 0.035f, 4.9f), new Vector3(2.0f, 0.02f, 7.4f)); foreach (int e in new[] { -1, 1 }) { k.Box(gold, A(e * 0.95f, 0.037f, 4.9f), new Vector3(0.05f, 0.02f, 7.4f)); for (int i = 0; i < 4; i++) { var o = A(e * 1.3f, 0, 2.2f + i * 1.9f); k.Cyl(gold, o, 0.17f, 0.05f, 18, true, 0.5f, 0.13f); k.Tube(gold, o + Vector3.up * 0.04f, o + Vector3.up * 0.98f, 0.026f, 10); k.Dome(gold, o + Vector3.up * 0.98f, 0.05f, 0.07f, 12, 4); if (i == 3) continue; var n = A(e * 1.3f, 0, 4.1f + i * 1.9f); for (int j = 0; j < 8; j++) { Vector3 R(float t) => Vector3.Lerp(o, n, t) + Vector3.up * (0.88f - 0.9f * t * (1 - t)); k.Tube(red, R(j / 8f), R((j + 1) / 8f), 0.022f, 7, false); } } Solid(GalaX + e * 1.3f - 0.08f, GalaZ - 8.0f, GalaX + e * 1.3f + 0.08f, GalaZ - 2.1f); }
            var sign = new GameObject("Gala sign").transform; sign.SetParent(L.Tile(A(0, 0, 1)), false); sign.position = A(0, 4.69f, 1.32f); Jet.Letters(sign, Vector3.zero, 180, "PALAZZO FONTANA", "#8A6520", 3.9f, 0.4f);
        }
        /// Where you stand to go in, and the porch itself.
        public static Vector3 GalaStand(Abroad.Land l) => l.W(GalaX, 0, GalaZ - 1.75f);
    }
}
