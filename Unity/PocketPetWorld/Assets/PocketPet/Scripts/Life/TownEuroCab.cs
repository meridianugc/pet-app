using UnityEngine;

namespace PocketPet
{
    /// The driver's cab of the fast train: the desk under the windscreen, two round dials, the big lever and a red
    /// button nobody has ever pressed. It's there while you drive (LifeEuroCab.cs). Same space as the car it stands in.
    public partial class Town
    {
        public static readonly Vector3 CabEye = new Vector3(0, 2.16f, 13.55f);

        /// needles: speed, then how far to the mark. lever: turns round its own foot.
        public static GameObject EuroCab(Transform on, out Transform[] needles, out Transform lever)
        {
            var k = new Kit { Chart = true }; var shell = Pt("#3A4048", 0.3f); var top = Pt("#23272D", 0.25f); var trim = Pt("#C4C9CD", 0.8f); var face = Shapes.Glow(Shapes.Hex("#10202E")); var mark = Shapes.Glow(Shapes.Hex("#DDF3FF")); var red = Shapes.Glow(Shapes.Hex("#FF4A3D")); var green = Shapes.Glow(Shapes.Hex("#45E08A")); var amber = Shapes.Glow(Shapes.Hex("#FFB52E")); var one = Vector2.one * 0.5f;
            void B(Material m, Vector3 c, Vector3 size, Quaternion q) => k.Box(m, c, size, q, one, true, true); void Flat(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => B(m, V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(x1 - x0, y1 - y0, z1 - z0), Quaternion.identity);
            // The desk, and the hood over the dials.
            Flat(shell, -1.3f, 1.3f, TrainF, 1.46f, 14.35f, 14.95f); Flat(top, -1.3f, 1.3f, 1.46f, 1.5f, 14.12f, 14.95f); var tilt = Quaternion.Euler(32, 0, 0); Flat(top, -1.25f, 1.25f, 1.5f, 1.75f, 14.9f, 14.95f); B(top, V(0, 1.6f, 14.62f), V(1.5f, 0.3f, 0.1f), tilt); Flat(top, -0.8f, 0.8f, 1.765f, 1.79f, 14.52f, 14.86f);
            // The windscreen's frame, the roof and the side walls.
            foreach (int e in new[] { -1, 1 }) { B(shell, V(e * 1.24f, 2.25f, 14.75f), V(0.13f, 1.7f, 0.16f), Quaternion.Euler(-24, 0, e * 5)); Flat(shell, e < 0 ? -1.42f : 1.3f, e < 0 ? -1.3f : 1.42f, TrainF, 1.62f, 13.1f, 14.95f); } Flat(shell, -1.4f, 1.4f, 2.86f, 2.96f, 13.1f, 14.55f); Flat(top, -1.25f, 1.25f, 2.74f, 2.86f, 14.42f, 14.56f);
            // Dials.
            needles = new Transform[2]; var spots = new[] { V(-0.27f, 1.63f, 14.54f), V(0.27f, 1.63f, 14.54f) }; var into = tilt * Vector3.forward; var right = Vector3.right; var up = tilt * Vector3.up;
            foreach (var c in spots)
            {
                for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10, b = (i + 1) * Mathf.PI / 10; Vector3 R(float r, float t) => c + right * (Mathf.Sin(t) * r) + up * (Mathf.Cos(t) * r); k.Tri(face, c - into * 0.002f, R(0.125f, a) - into * 0.002f, R(0.125f, b) - into * 0.002f, one, one, one); k.Quad(trim, R(0.125f, a) - into * 0.006f, R(0.138f, a) - into * 0.006f, R(0.138f, b) - into * 0.006f, R(0.125f, b) - into * 0.006f, one, one, one, one); }
                for (int i = 0; i <= 10; i++) { float t = (-130 + i * 26) * Mathf.Deg2Rad; var q = tilt * Quaternion.Euler(0, 0, 130 - i * 26); B(i >= 9 ? red : mark, c + right * (Mathf.Sin(t) * 0.105f) + up * (Mathf.Cos(t) * 0.105f) - into * 0.006f, V(0.006f, i % 5 == 0 ? 0.03f : 0.018f, 0.004f), q); }
            }
            // Little lamps and keys along the desk, and the button.
            for (int i = 0; i < 9; i++) Flat(i % 4 == 0 ? green : i % 4 == 1 ? amber : i % 4 == 2 ? mark : top, -0.66f + i * 0.052f, -0.625f + i * 0.052f, 1.5f, 1.515f, 14.2f, 14.235f); Flat(trim, 0.98f, 1.12f, 1.5f, 1.515f, 14.25f, 14.39f); k.Cyl(red, V(1.05f, 1.515f, 14.32f), 0.045f, 0.03f, 14);
            Flat(trim, 0.52f, 0.7f, 1.5f, 1.508f, 14.14f, 14.44f); var go = k.Build(on, "Driver's cab", false, true);
            for (int i = 0; i < 2; i++) { var n = new Kit { Chart = true }; n.Box(i == 0 ? red : amber, V(0, 0.042f, -0.014f), V(0.008f, 0.1f, 0.004f), Quaternion.identity, one); n.Box(trim, V(0, 0, -0.014f), V(0.022f, 0.022f, 0.01f), Quaternion.identity, one); var t = n.Build(go.transform, "Needle", false, true).transform; t.localPosition = spots[i]; t.localRotation = tilt; needles[i] = t; }
            var h = new Kit { Chart = true }; h.Box(trim, V(0, 0.09f, 0), V(0.03f, 0.18f, 0.03f), Quaternion.identity, one, true, true); h.Box(top, V(0, 0.2f, 0), V(0.14f, 0.05f, 0.06f), Quaternion.identity, one, true, true); lever = h.Build(go.transform, "Lever", false, true).transform; lever.localPosition = V(0.61f, 1.5f, 14.29f); return go;
        }

        /// The board beside the track a driver stops at: yellow, with a black bar, where the nose ought to be.
        public static GameObject EuroStopBoard(Transform on)
        {
            var k = new Kit(); var post = Pt("#3A3D42", 0.4f); var yellow = Shapes.Glow(Shapes.Hex("#FFD21F")); var black = Pt("#15171A", 0.3f); var one = Vector2.one;
            k.Box(post, V(0, 1.1f, 0), V(0.08f, 2.2f, 0.08f), Quaternion.identity, one); k.Box(black, V(0, 2.5f, 0), V(0.86f, 0.86f, 0.05f), Quaternion.Euler(0, 0, 45), one, true, true); k.Box(yellow, V(0, 2.5f, 0), V(0.74f, 0.74f, 0.07f), Quaternion.Euler(0, 0, 45), one, true, true); k.Box(black, V(0, 2.5f, 0), V(0.62f, 0.16f, 0.1f), Quaternion.identity, one, true, true);
            return k.Build(on, "Stop board", false, true);
        }
    }
}
