using UnityEngine;

namespace PocketPet
{
    public partial class Town
    {
        /// A road helmet, round the middle of a head, facing +Z: a full face with a smoked visor for the sport
        /// bike, or an open one with goggles pushed down for the cruisers.
        public static Transform RoadHelmet(Transform parent, string paint, bool open)
        {
            return Piece(parent, "Helmet", Vector3.zero, p =>
            {
                var c = Pt(paint, 0.85f); var white = Pt("#F2F1EC", 0.85f); var dark = Pt("#0B0C0F", 0.95f); var trim = Pt("#17181C", 0.35f); var leather = Pt("#5A3822", 0.35f); var chrome = Pt("#D3D7DB", 0.9f);
                const int round = 30, up = 18;
                Vector3 S(int i, int j, float k = 1)
                {
                    float a = i * Mathf.PI * 2 / round, b = Mathf.Lerp(-0.98f, Mathf.PI / 2, j / (float)up);
                    return V(Mathf.Sin(a) * Mathf.Cos(b) * 0.128f * k, Mathf.Sin(b) * 0.155f * k, Mathf.Cos(a) * Mathf.Cos(b) * 0.158f * k - 0.006f);
                }
                for (int i = 0; i < round; i++)
                    for (int j = 0; j < up; j++)
                    {
                        float a = (i + 0.5f) * 360f / round; a = a > 180 ? 360 - a : a; float h = Mathf.Lerp(-56, 90, (j + 0.5f) / up);
                        bool eyes = open ? a < 72 && h < 26 : a < 74 && h > -14 && h < 28;
                        if (open && eyes) continue;                            // the face shows
                        var m = eyes ? dark : !open && a > 74 && a < 140 && h > -8 && h < 14 ? white : c;
                        float k = eyes ? 0.985f : 1;
                        BikeQuad(p, m, S(i, j, k), S(i + 1, j, k), S(i + 1, j + 1, k), S(i, j + 1, k));
                        if (open) BikeQuad(p, trim, S(i, j + 1, 0.95f), S(i + 1, j + 1, 0.95f), S(i + 1, j, 0.95f), S(i, j, 0.95f));      // the lining
                    }
                Vector3 G(float deg, float y, float r = 1) { float a = deg * Mathf.Deg2Rad; return V(Mathf.Sin(a) * 0.128f * r, y, Mathf.Cos(a) * 0.158f * r - 0.006f); }
                if (!open)
                {
                    // Seal round the visor, its hinges, chin and crown vents, and a small spoiler behind.
                    for (int i = -7; i < 7; i++) { p.Tube(trim, G(i * 10.5f, -0.036f, 0.99f), G((i + 1) * 10.5f, -0.036f, 0.99f), 0.004f, 6); p.Tube(trim, G(i * 10.5f, 0.074f, 0.9f), G((i + 1) * 10.5f, 0.074f, 0.9f), 0.004f, 6); }
                    foreach (int e in new[] { -1, 1 }) { p.Tube(trim, V(e * 0.122f, 0.02f, 0.03f), V(e * 0.134f, 0.02f, 0.03f), 0.02f, 16); p.Tube(chrome, V(e * 0.133f, 0.02f, 0.03f), V(e * 0.136f, 0.02f, 0.03f), 0.007f, 10); p.Box(trim, e * 0.035f, 0.146f, 0.05f, 0.022f, 0.008f, 0.04f, true); }
                    for (int i = -1; i <= 1; i++) p.Box(trim, i * 0.028f, -0.078f, 0.132f, 0.02f, 0.012f, 0.012f, true);
                    BikeSkin(p, trim, new[] { V(0, 0.11f, -0.11f), V(0, 0.105f, -0.15f), V(0, 0.1f, -0.185f) }, new[] { 0.07f, 0.062f, 0.045f }, 0.004f, 0.012f);
                    return;
                }
                // Goggles on a leather strap, a stitched edge, a short peak and the chin strap.
                for (int i = 0; i < 24; i++) p.Tube(leather, G(80 + i * 200f / 24, 0.035f, 1.03f), G(80 + (i + 1) * 200f / 24, 0.035f, 1.03f), 0.009f, 6);
                foreach (int e in new[] { -1, 1 })
                {
                    Vector3 mid = V(e * 0.036f, 0.022f, 0.133f), n = V(e * 0.32f, 0, 1).normalized;
                    p.Tube(leather, mid - n * 0.03f, mid, 0.034f, 20); p.Tube(chrome, mid, mid + n * 0.007f, 0.033f, 20); p.Tube(Pt("#2A1D12", 0.96f), mid + n * 0.007f, mid + n * 0.009f, 0.028f, 20);
                    p.Tube(leather, V(e * 0.066f, 0.024f, 0.115f), G(e * 80, 0.035f, 1.03f), 0.009f, 6); p.Tube(leather, V(e * 0.105f, -0.06f, 0.03f), V(e * 0.03f, -0.125f, 0.075f), 0.006f, 6);
                }
                p.Tube(chrome, V(-0.008f, 0.022f, 0.14f), V(0.008f, 0.022f, 0.14f), 0.005f, 8); p.Tube(leather, V(-0.03f, -0.125f, 0.075f), V(0.03f, -0.125f, 0.075f), 0.006f, 6);
                BikeSkin(p, trim, new[] { V(0, 0.078f, 0.125f), V(0, 0.08f, 0.16f), V(0, 0.07f, 0.195f) }, new[] { 0.09f, 0.085f, 0.06f }, 0.004f, 0.02f);
            });
        }
    }
}
