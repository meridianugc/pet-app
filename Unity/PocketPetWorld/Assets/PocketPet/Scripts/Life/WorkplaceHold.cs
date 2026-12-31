using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The hold of Sky Cargo's freighter Dolores: thirty meters of ribs, rollers and webbing, four pallets down the middle, an aisle on
    /// each side, and a ramp at the back that opens on the apron, or on two thousand feet of night with a city at the bottom of it.
    public partial class Workplace
    {
        public const float HoldW = 8, HoldD = 30, HoldHinge = 4.2f, HoldFloor = 1.25f;
        /// Middles of the four pallets, from the ramp forward.
        public static readonly float[] HoldPallets = { 8.5f, 12.5f, 16.5f, 20.5f };
        /// Which of the two black pallets the money is on (2 or 3). Set before the room is built.
        public static int HoldStrong = 2;
        public Transform Ramp { get; private set; }
        public readonly Transform[] Pallets = new Transform[4], Latches = new Transform[4];
        public GameObject Wrap { get; private set; }
        public Vector3 LeverAt => P(1.62f, 1.45f, 5.4f);
        public Vector3 ManifestAt => P(6.4f, 1.5f, 5.6f);
        public int StrongIs { get; private set; }
        Transform apronOut, skyOut; Material landBelow; readonly List<Light> holdLights = new List<Light>(); Light holdRed; Transform[] holdClouds; bool rampShut; float rampWas = -1;

        /// The inside of the hull at one height: how far out the wall is, and round over your head.
        static readonly Vector2[] HullLine = { new Vector2(2.36f, 0), new Vector2(2.6f, 0.55f), new Vector2(2.68f, 1.2f), new Vector2(2.6f, 1.9f), new Vector2(2.3f, 2.6f), new Vector2(1.74f, 3.14f), new Vector2(0.95f, 3.46f), new Vector2(0, 3.56f) };

        IEnumerator HoldSteps()
        {
            StrongIs = HoldStrong; var g = new GameObject("Room"); g.transform.SetParent(root, false); g.transform.localPosition = O; Skin = g.AddComponent<RoomSkin>(); Skin.W = W; Skin.D = D; Skin.H = 3.6f; inside = new Rect(O.x, O.z, W, D); eyeLevel.RemoveAll(q => q == null); eyeLevel.Add(this); entryAt = O + V(4, 0, 2.2f); centerAt = O + V(4, 0, 12);
            Town.Fit.Look = Furnish("#6B4A33", "#8E2A20", "#5E3FA8", "#C9CED2", "#2A2F3A", "#25272B", true, 1); Vector3 L(float x, float y, float z) => V(4 + x, y, z);
            var quilt = Surf.Get("weave", "#7D8A7C", 1) ?? Shapes.Mat(Shapes.Hex("#7D8A7C"), 0.1f); var metal = Surf.Get("brushed", "#8F979C", 1) ?? Shapes.Mat(Shapes.Hex("#8F979C"), 0.6f); var rib = Shapes.Mat(Shapes.Hex("#A8B0A2"), 0.35f); var steel = Shapes.Mat(Shapes.Hex("#B4BAC0"), 0.8f); var dark = Shapes.Mat(Shapes.Hex("#24282C"), 0.4f); var yellow = Shapes.Mat(Shapes.Hex("#E9B92C"), 0.35f); var redWeb = Surf.Get("weave", "#A8322B", 1) ?? Shapes.Mat(Shapes.Hex("#A8322B"), 0.1f); var wire = Shapes.Mat(Shapes.Hex("#D8D3C4"), 0.3f); var lamp = Shapes.Glow(Shapes.Hex("#FFF1D6")); var red = Shapes.Glow(Shapes.Hex("#FF3B2E"));

            // ---- The skin: quilted panels between the ribs, both sides and overhead, each side in a piece of its own so it can step aside.
            const float back = 1.5f, front = 28.4f; for (int side = 0; side < 2; side++)
            {
                float e = side == 0 ? -1 : 1; var wall = new Kit { Chart = true }; var top = new Kit { Chart = true };
                for (float z = back; z < front - 0.01f; z += 1.345f) for (int i = 0; i < HullLine.Length - 1; i++)
                    {
                        var k = i < 4 ? wall : top; Vector3 a = L(e * HullLine[i].x, HullLine[i].y, z), b = L(e * HullLine[i + 1].x, HullLine[i + 1].y, z), c = b + V(0, 0, 1.345f), d = a + V(0, 0, 1.345f); var m = i == 0 || i == 3 ? metal : quilt; float v0 = i * 0.36f, v1 = v0 + 0.36f, u0 = z / 2, u1 = u0 + 0.67f; Vector2 T(float u, float v) => new Vector2(u, v);
                        // Seen from inside: on the left wall forward is to the right.
                        if (e < 0) k.Quad(m, a, b, c, d, T(u0, v0), T(u0, v1), T(u1, v1), T(u1, v0)); else k.Quad(m, d, c, b, a, T(u1, v0), T(u1, v1), T(u0, v1), T(u0, v0));
                        // The rib at the start of each bay, standing proud of the quilt.
                        k.Tube(rib, a + V(-e * 0.05f, 0, 0), b + V(-e * 0.05f, i == HullLine.Length - 2 ? -0.05f : 0, 0), 0.045f, 6, false);
                    }
                foreach (var (x, y) in new[] { (2.5f, 1.95f), (2.62f, 1.2f) }) wall.Tube(rib, L(e * (x - 0.02f), y, back), L(e * (x - 0.02f), y, front), 0.022f, 6); foreach (var (x, y, r, m) in new[] { (1.95f, 2.86f, 0.035f, wire), (1.84f, 2.93f, 0.022f, yellow), (1.7f, 3.04f, 0.045f, steel), (1.2f, 3.28f, 0.028f, dark) }) top.Tube(m, L(e * x, y, back + 0.4f), L(e * x, y, front), r, 8);
                Skin.Walls[side == 0 ? 2 : 3] = wall.Build(g.transform, "Hull side", false, true); Skin.Tall.Add(top.Build(g.transform, "Overhead", false, true)); yield return null;
            }

            // ---- The floor: metal plank, two lines of rollers down the middle, a yellow line to walk behind and a ring to tie to every meter.
            var fk = new Kit { Chart = true }; fk.Quad(metal, L(-2.36f, 0, HoldHinge), L(-2.36f, 0, front), L(2.36f, 0, front), L(2.36f, 0, HoldHinge), new Vector2(0, 0), new Vector2(0, 12), new Vector2(2.3f, 12), new Vector2(2.3f, 0));
            foreach (float x in new[] { -1.14f, 1.14f }) fk.Box(yellow, L(x, 0.006f, (HoldHinge + front) / 2), V(0.07f, 0.006f, front - HoldHinge)); foreach (float x in new[] { -0.86f, -0.3f, 0.3f, 0.86f }) fk.Box(dark, L(x, 0.012f, (HoldHinge + 22.4f) / 2), V(0.2f, 0.018f, 22.4f - HoldHinge));
            for (float z = HoldHinge + 0.2f; z < 22.4f; z += 0.34f) foreach (float x in new[] { -0.86f, -0.3f, 0.3f, 0.86f }) fk.Tube(steel, L(x - 0.085f, 0.034f, z), L(x + 0.085f, 0.034f, z), 0.028f, 8);
            for (float z = 5; z < 28; z += 1) foreach (float x in new[] { -1.28f, 1.28f }) { fk.Cyl(dark, L(x, 0.002f, z), 0.07f, 0.006f, 12); fk.Tube(steel, L(x - 0.04f, 0.02f, z), L(x + 0.04f, 0.02f, z), 0.011f, 6); } fk.Build(g.transform, "Floor", false, true); yield return null;

            // ---- The front: a bulkhead, the cockpit steps and its little door, a bunk, coffee that's been on since noon.
            fk = new Kit { Chart = true }; for (int i = 0; i < HullLine.Length - 1; i++) { var p = HullLine[i]; var q = HullLine[i + 1]; fk.Quad(quilt, L(-p.x, p.y, front - 0.02f), L(-q.x, q.y, front - 0.02f), L(q.x, q.y, front - 0.02f), L(p.x, p.y, front - 0.02f), new Vector2(-p.x, p.y), new Vector2(-q.x, q.y), new Vector2(q.x, q.y), new Vector2(p.x, p.y)); }
            fk.Box(metal, L(0.9f, 1.32f, front - 0.06f), V(0.86f, 1.95f, 0.06f)); fk.Box(dark, L(0.9f, 1.9f, front - 0.1f), V(0.3f, 0.3f, 0.01f)); fk.Box(steel, L(1.2f, 1.25f, front - 0.12f), V(0.05f, 0.16f, 0.06f)); for (int i = 0; i < 2; i++) fk.Box(metal, L(0.9f, 0.09f + i * 0.17f, front - 0.62f + i * 0.28f), V(0.9f, 0.05f, 0.3f), 0, 0.5f, true, true); foreach (float x in new[] { 0.42f, 1.38f }) fk.Tube(yellow, L(x, 0.3f, front - 0.08f), L(x, 2.2f, front - 0.08f), 0.02f, 8);
            fk.Box(metal, L(-1.4f, 0.52f, front - 0.35f), V(1.1f, 1.04f, 0.55f), 0, 0.5f); fk.Box(dark, L(-1.62f, 1.22f, front - 0.35f), V(0.34f, 0.36f, 0.3f)); fk.Cyl(steel, L(-1.62f, 1.06f, front - 0.52f), 0.07f, 0.13f, 14); fk.Box(red, L(-1.5f, 1.34f, front - 0.505f), V(0.03f, 0.015f, 0.004f)); for (int i = 0; i < 3; i++) fk.Cyl(Shapes.Mat(Shapes.Hex(i == 1 ? "#5E3FA8" : "#EDE8DC"), 0.4f), L(-1.2f + i * 0.13f, 1.04f, front - 0.3f), 0.038f, 0.09f, 14); fk.Build(g.transform, "Bulkhead", false, true); yield return null;

            // ---- Red webbing seats folded down along both walls, up at the front.
            fk = new Kit { Chart = true }; foreach (float e in new[] { -1f, 1f }) for (int s = 0; s < 6; s++)
                {
                    float z = 22.9f + s * 0.8f; fk.Box(redWeb, L(e * 2.15f, 0.46f, z), V(0.46f, 0.025f, 0.68f), 0, 1, true, true); for (int i = 0; i < 5; i++) fk.Box(redWeb, L(e * 2.44f, 1.02f, z - 0.27f + i * 0.135f), V(0.018f, 1.0f, 0.06f)); for (int i = 0; i < 4; i++) fk.Box(redWeb, L(e * 2.43f, 0.66f + i * 0.22f, z), V(0.02f, 0.05f, 0.64f), 0, 0.5f, true, true);
                    fk.Tube(steel, L(e * 1.92f, 0.46f, z - 0.36f), L(e * 1.92f, 0.46f, z + 0.36f), 0.018f, 8); fk.Tube(steel, L(e * 1.92f, 0.01f, z - 0.34f), L(e * 1.92f, 0.46f, z - 0.34f), 0.014f, 6); fk.Box(dark, L(e * 2.1f, 0.485f, z + 0.06f), V(0.32f, 0.012f, 0.045f), 12 * e);
                }
            // Two parachutes on hooks, a fire bottle, a first aid box, and somebody's jacket nobody came back for.
            foreach (float z in new[] { 6.6f, 7.2f }) { fk.Box(Surf.Get("weave", "#4A5238", 1) ?? dark, L(-2.42f, 1.42f, z), V(0.24f, 0.56f, 0.4f), 0, 0.5f, true, true); foreach (float d in new[] { -0.12f, 0.12f }) fk.Box(dark, L(-2.27f, 1.38f, z + d), V(0.02f, 0.62f, 0.05f)); fk.Tube(red, L(-2.27f, 1.52f, z), L(-2.27f, 1.46f, z), 0.02f, 8); }
            fk.Tube(Shapes.Mat(Shapes.Hex("#C8322B"), 0.6f), L(2.44f, 0.9f, 7.1f), L(2.44f, 1.34f, 7.1f), 0.085f, 16); fk.Tube(dark, L(2.44f, 1.34f, 7.1f), L(2.44f, 1.44f, 7.1f), 0.035f, 10); fk.Box(Shapes.Mat(Shapes.Hex("#F1F1EC"), 0.3f), L(2.52f, 1.75f, 8.0f), V(0.14f, 0.3f, 0.4f)); fk.Box(Shapes.Mat(Shapes.Hex("#C8322B"), 0.3f), L(2.445f, 1.75f, 8.0f), V(0.004f, 0.2f, 0.06f)); fk.Box(Shapes.Mat(Shapes.Hex("#C8322B"), 0.3f), L(2.445f, 1.75f, 8.0f), V(0.004f, 0.06f, 0.2f)); fk.Build(g.transform, "Seats", true, true); yield return null;

            // ---- The ramp box: one big yellow handle, a red light and a green one. And the manifest on its clip.
            fk = new Kit { Chart = true }; var lv = LeverAt; fk.Box(dark, lv + V(-0.13f, 0, 0), V(0.2f, 0.5f, 0.36f)); fk.Box(yellow, lv + V(-0.028f, 0.19f, 0), V(0.006f, 0.05f, 0.32f)); fk.Box(red, lv + V(-0.026f, 0.1f, -0.1f), V(0.01f, 0.035f, 0.035f)); fk.Box(Shapes.Glow(Shapes.Hex("#3DDC97")), lv + V(-0.026f, 0.1f, 0.1f), V(0.01f, 0.035f, 0.035f)); fk.Tube(yellow, lv + V(-0.02f, -0.06f, 0), lv + V(0.09f, 0.04f, 0), 0.016f, 10); fk.Dome(red, lv + V(0.09f, 0.035f, 0), 0.03f, 0.05f, 14, 5); foreach (float z in new[] { -0.12f, 0.12f }) fk.Tube(steel, lv + V(-0.13f, 0.25f, z), lv + V(0.22f, 1.35f, z), 0.014f, 6);
            var ma = ManifestAt; fk.Box(Shapes.Mat(Shapes.Hex("#8A5F38"), 0.3f), ma, V(0.02f, 0.42f, 0.3f)); var paper = Shapes.Mat(Shapes.Hex("#F4F1E6"), 0.1f); fk.Box(paper, ma + V(-0.013f, -0.02f, 0), V(0.004f, 0.35f, 0.25f)); fk.Box(steel, ma + V(-0.02f, 0.185f, 0), V(0.02f, 0.03f, 0.1f)); for (int i = 0; i < 9; i++) fk.Box(dark, ma + V(-0.016f, 0.1f - i * 0.03f, 0.01f + i % 3 * 0.012f), V(0.002f, 0.006f, 0.19f - i % 3 * 0.024f)); fk.Box(Shapes.Mat(Shapes.Hex("#C8322B"), 0.2f), ma + V(-0.017f, 0.1f - 5 * 0.03f, 0), V(0.002f, 0.02f, 0.21f)); fk.Build(root, "Ramp box", false, true);
            Town.Sign(P(1.55f, 2.35f, 9.6f), 90, "STAND CLEAR OF LOAD", "#B3322A", 1.5f, 0.2f, root); Town.Sign(P(6.45f, 2.3f, 10.6f), 270, "SKY CARGO  ·  DOLORES", "#5E3FA8", 1.7f, 0.22f, root); yield return null;

            // ---- The ramp itself, hinged at the end of the floor.
            Ramp = Group("Ramp", V(4, 0, HoldHinge)).transform; fk = new Kit { Chart = true }; const float len = HoldHinge, half = 2.2f; fk.Box(metal, V(0, -0.06f, -len / 2), V(half * 2, 0.12f, len), 0, 0.5f, true, true); foreach (float x in new[] { -0.86f, -0.3f, 0.3f, 0.86f }) { fk.Box(dark, V(x, 0.012f, -len / 2), V(0.2f, 0.018f, len)); for (float z = 0.2f; z < len; z += 0.34f) fk.Tube(steel, V(x - 0.085f, 0.034f, -z), V(x + 0.085f, 0.034f, -z), 0.028f, 8); }
            foreach (float x in new[] { -half, half }) { fk.Box(yellow, V(x, 0.05f, -len / 2), V(0.07f, 0.1f, len), 0, 0.5f); fk.Tube(steel, V(x, 0.06f, -len * 0.72f), V(x * 1.12f, 2.5f, 0.2f), 0.035f, 8); } for (int i = 0; i < 6; i++) fk.Box(i % 2 == 0 ? yellow : dark, V(-half + (i + 0.5f) * half / 3, 0.004f, -len + 0.09f), V(half / 3, 0.012f, 0.16f)); for (int i = 1; i < 6; i++) fk.Box(rib, V(0, -0.16f, -i * len / 6), V(half * 2, 0.1f, 0.06f), 0, 0.5f, true, true); 
            // A handrail along the foot of each side, so you see why you can't step off the edge.
            foreach (float x in new[] { -half, half }) { foreach (float z in new[] { -0.4f, -1.5f, -2.6f }) fk.Tube(yellow, V(x, 0.05f, z - len + 2.8f), V(x, 0.95f, z - len + 2.8f), 0.022f, 8); foreach (float y in new[] { 0.5f, 0.95f }) fk.Tube(yellow, V(x, y, 2.4f - len), V(x, y, 0.2f - len), 0.022f, 8); }
            fk.Build(Ramp, "Plate", true, true); yield return null;

            // ---- Light: white domes while they load, red once they're up.
            fk = new Kit(); for (float z = 5.5f; z < 28; z += 3.4f) fk.Box(lamp, L(0, 3.47f, z), V(0.22f, 0.05f, 0.7f), 0, 0.5f, true, true); fk.Build(g.transform, "Dome lights", false, true); fk = new Kit(); for (float z = 7.2f; z < 28; z += 3.4f) foreach (float e in new[] { -1f, 1f }) fk.Box(red, L(e * 2.2f, 2.66f, z), V(0.09f, 0.09f, 0.14f), 0, 0.5f, true, true); fk.Build(g.transform, "Night lights", false, true);
            foreach (float z in new[] { 6.5f, 13.5f, 21f, 26.5f }) { var l = new GameObject("Dome").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.position = P(4, 3.1f, z); l.type = LightType.Point; l.range = 8.5f; l.intensity = 1.8f; l.color = Shapes.Hex("#FFEFD2"); l.shadows = LightShadows.None; holdLights.Add(l); } yield return null;

            // ---- Four pallets.
            var alu = Shapes.Mat(Shapes.Hex("#C3C8CC"), 0.75f); var net = Shapes.Mat(Shapes.Hex("#E6DFC8"), 0.15f); var wrap = Shapes.Mat(Shapes.Hex("#15171A"), 0.78f); var rng = new System.Random(1140);
            for (int n = 0; n < 4; n++)
            {
                var pt = Pallets[n] = Group("Pallet " + n, V(4, 0.07f, HoldPallets[n])).transform; fk = new Kit { Chart = true }; fk.Box(alu, V(0, 0.03f, 0), V(2.1f, 0.06f, 2.7f), 0, 0.5f, true, true); float h = 1.5f;
                if (n == 0) for (int i = 0; i < 12; i++)
                    {
                        // Roses, for somebody's wedding in Silver Bay.
                        var at = V(-0.68f + i % 3 * 0.68f, 0.06f, -0.98f + i / 3 * 0.65f); foreach (float y in new[] { 0f, 0.62f }) { fk.Box(Shapes.Mat(Shapes.Hex("#D8B988"), 0.1f), at + V(0, y + 0.2f, 0), V(0.62f, 0.38f, 0.58f), 0, 0.5f); for (int f = 0; f < 9; f++) { var q = at + V(-0.2f + f % 3 * 0.2f, y + 0.4f, -0.19f + f / 3 * 0.19f); fk.Dome(Shapes.Mat(Shapes.Hex("#4C7A45"), 0.1f), q, 0.1f, 0.07f, 8, 3); fk.Dome(Shapes.Mat(Shapes.Hex((i + f) % 4 == 0 ? "#F2E9DC" : (i + f) % 4 == 1 ? "#E87C9A" : "#C2203A"), 0.15f), q + V(0, 0.045f, 0), 0.055f, 0.07f, 10, 4); } }
                    }
                else if (n == 1) for (int i = 0; i < 7; i++) { fk.Box(Surf.Get("weave", i % 2 == 0 ? "#F0ECE2" : "#C9D6E2", 1) ?? net, V((float)rng.NextDouble() * 0.06f - 0.03f, 0.17f + i * 0.22f, 0), V(1.9f, 0.2f, 2.1f), rng.Next(-3, 3), 0.5f, true, true); if (i == 6) h = 1.62f; }
                else
                {
                    var wk = new Kit { Chart = true }; wk.Box(wrap, V(0, 0.82f, 0), V(1.94f, 1.5f, 2.5f)); for (int i = 0; i < 5; i++) wk.Box(Shapes.Mat(Shapes.Hex("#1F2227"), 0.6f), V(0, 0.3f + i * 0.28f, 0), V(1.955f, 0.02f, 2.515f), i % 2); foreach (float e in new[] { -1f, 1f }) { wk.Box(paper, V(e * 0.98f, 1.05f, 0.3f), V(0.006f, 0.3f, 0.42f)); for (int i = 0; i < 4; i++) wk.Box(dark, V(e * 0.984f, 1.14f - i * 0.05f, 0.3f), V(0.004f, 0.014f, 0.32f)); wk.Box(yellow, V(e * 0.984f, 0.94f, 0.3f), V(0.004f, 0.03f, 0.36f)); } var skin = wk.Build(pt, "Black wrap", true, true);
                    if (n == StrongIs) { Wrap = skin; fk.Box(dark, V(0, 0.36f, 0), V(1.8f, 0.6f, 2.36f), 0, 0.5f); foreach (float x in new[] { -0.88f, 0.88f }) foreach (float z in new[] { -1.16f, 1.16f }) fk.Box(steel, V(x, 0.8f, z), V(0.06f, 1.46f, 0.06f)); foreach (float x in new[] { -0.88f, 0.88f }) fk.Box(steel, V(x, 1.5f, 0), V(0.06f, 0.06f, 2.36f), 0, 0.5f, true, true); foreach (float z in new[] { -1.16f, 1.16f }) fk.Box(steel, V(0, 1.5f, z), V(1.8f, 0.06f, 0.06f), 0, 0.5f, true, true); } else for (int i = 0; i < 6; i++) fk.Box(Shapes.Mat(Shapes.Hex("#8D6A44"), 0.1f), V(-0.44f + i % 2 * 0.88f, 0.42f, -0.76f + i / 2 * 0.76f), V(0.8f, 0.7f, 0.68f));
                }
                if (n < 2) for (int i = -3; i <= 3; i++) { fk.Tube(net, V(i * 0.32f, h + 0.02f, -1.3f), V(i * 0.32f, h + 0.02f, 1.3f), 0.012f, 5, false); fk.Tube(net, V(-1.0f, h + 0.02f, i * 0.42f), V(1.0f, h + 0.02f, i * 0.42f), 0.012f, 5, false); foreach (float e in new[] { -1f, 1f }) { fk.Tube(net, V(i * 0.32f, h + 0.02f, e * 1.3f), V(i * 0.33f, 0.07f, e * 1.34f), 0.012f, 5, false); fk.Tube(net, V(e * 1.0f, h + 0.02f, i * 0.42f), V(e * 1.04f, 0.07f, i * 0.43f), 0.012f, 5, false); } }
                fk.Build(pt, "Load", true, true);
                // The latch in the floor beside it, on the left.
                var lt = Latches[n] = Group("Latch " + n, V(2.86f, 0.02f, HoldPallets[n] - 0.9f)).transform; fk = new Kit { Chart = true }; fk.Box(dark, V(0, 0.03f, 0), V(0.16f, 0.06f, 0.34f)); fk.Tube(yellow, V(0, 0.05f, -0.1f), V(0, 0.3f, 0.1f), 0.02f, 8); fk.Dome(Shapes.Mat(Shapes.Hex("#C8322B"), 0.4f), V(0, 0.28f, 0.1f), 0.032f, 0.06f, 12, 4); fk.Build(lt, "Handle", false, true); HoldBlock(n, true); yield return null;
            }

            // ---- What's in the cage: new bills on their way from the mint, strapped in bricks. Four stacks down each side.
            var note = Shapes.Mat(Shapes.Hex("#8FA889"), 0.1f); var pale = Shapes.Mat(Shapes.Hex("#E2E6D6"), 0.1f); var band = Shapes.Mat(Shapes.Hex("#3B5E9A"), 0.2f); var pk = new Kit { Chart = true }; for (int i = 0; i < 48; i++) { var at = V(-0.29f + i % 4 * 0.19f, 0.04f + i / 12 * 0.075f, -0.17f + i / 4 % 3 * 0.17f); float yaw = i * 37 % 7 - 3; pk.Box(pale, at, V(0.18f, 0.07f, 0.155f), yaw); pk.Box(note, at + V(0, 0.0355f, 0), V(0.18f, 0.0012f, 0.155f), yaw); pk.Box(band, at, V(0.183f, 0.073f, 0.03f), yaw); }
            var pile = pk.Build(Pallets[StrongIs], "Bricks"); bool first = true; for (int i = 0; i < 8; i++) { float e = i % 2 == 0 ? -1 : 1, z = -0.85f + i / 2 * 0.56f; var t = first ? pile : Object.Instantiate(pile, Pallets[StrongIs]); first = false; t.transform.localPosition = V(e * 0.45f, 0.67f, z); float wz = HoldPallets[StrongIs] + z; Loots.Add(new Loot { At = P(4 + e * 0.6f, 1, wz), From = P(4 + e * 1.55f, 0, wz), Worth = 52000 + i * 5 % 8 * 1500, Thing = t }); } yield return null;

            for (int x = 0; x < (int)W; x++) for (int z = 0; z < (int)D; z++) if (x < 2 || x > 5 || z >= 28) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z));
            // The way out while she's on the ground: down the ramp.
            var foot = Group("Ramp foot", V(4, 0, 0.5f)); Exit = MakeThing(foot, "exit", "Down the ramp", V(4, 0, 1.1f), 180);
            Person("loadmaster", "Gus Hallam", "Worker_Male", 1, 6, 4, 1, V(2.6f, 0, 6.3f), 120, false); Person("guard", "Security", "Casual_Bald", 3, 0, 1, 1, V(5.5f, 0, 14), 0, false); yield return null;

            // ---- Outside, one: the apron at night, a truck bed's height below you.
            apronOut = Group("Apron", Vector3.zero).transform; fk = new Kit { Chart = true }; var slab = Surf.Get("concrete", "#8E8C86", 1) ?? metal; fk.Box(slab, L(0, -HoldFloor - 0.05f, -24), V(90, 0.1f, 52)); foreach (float x in new[] { -9f, 0, 9 }) fk.Box(yellow, L(x, -HoldFloor + 0.006f, -24), V(0.18f, 0.004f, 50)); fk.Box(Surf.Get("corrugated", "#B8BEC4", 1) ?? metal, L(-14, 4, -48), V(44, 12, 1)); fk.Box(Shapes.Mat(Shapes.Hex("#5E3FA8"), 0.4f), L(-14, 8.6f, -47.4f), V(44, 1.4f, 0.2f)); foreach (float x in new[] { -26f, -12, 2 }) { fk.Box(dark, L(x, 1.2f, -47.4f), V(9, 5, 0.2f)); fk.Box(lamp, L(x, 4.4f, -47.1f), V(1.6f, 0.2f, 0.5f), 0, 0.5f, true, true); }
            foreach (float x in new[] { -20f, 13 }) { fk.Cyl(dark, L(x, -HoldFloor, -22), 0.16f, 11, 10); fk.Box(lamp, L(x, 9.6f, -21.7f), V(1.6f, 0.4f, 0.3f), 0, 0.5f, true, true); } for (int i = 0; i < 26; i++) fk.Tube(steel, L(12 + i * 1.2f, -HoldFloor, -30), L(12 + i * 1.2f, 1.6f, -30), 0.03f, 6); foreach (float y in new[] { -0.6f, 0.5f, 1.5f }) fk.Tube(steel, L(12, y, -30), L(42, y, -30), 0.02f, 6); fk.Build(apronOut, "Apron", false, true); yield return null;

            // ---- Outside, two: two thousand feet. The city slides away behind under a little cloud.
            skyOut = Group("Night below", Vector3.zero).transform; landBelow = new Material(Shapes.Glow(Color.white)) { name = "City from above" }; landBelow.mainTexture = NightCity(); landBelow.mainTextureScale = Vector2.one; var sk = new Kit(); const float low = -34, wide = 330, far = 520; sk.Quad(landBelow, L(-wide, low, -far), L(-wide, low, 60), L(wide, low, 60), L(wide, low, -far), new Vector2(0, 0), new Vector2(0, 2.64f), new Vector2(3, 2.64f), new Vector2(3, 0)); sk.Build(skyOut, "Land", false, true);
            holdClouds = new Transform[7]; var puff = new Material(Resources.Load<Material>("PocketPet/Particle")); { var c = Shapes.Hex("#A9B6CC"); c.a = 0.16f; Shapes.SetColor(puff, c); } for (int i = 0; i < 7; i++) { holdClouds[i] = Group("Cloud", V(4, -14, -20)).transform; holdClouds[i].SetParent(skyOut, true); var ck = new Kit(); for (int j = 0; j < 6; j++) { var at = V((float)rng.NextDouble() * 26 - 13, (float)rng.NextDouble() * 2, (float)rng.NextDouble() * 16 - 8); float r = 9 + (float)rng.NextDouble() * 9; ck.Quad(puff, at + V(-r, 0, -r), at + V(-r, 0, r), at + V(r, 0, r), at + V(r, 0, -r), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } ck.Build(holdClouds[i], "Puff", false); }
            skyOut.gameObject.SetActive(false); SetRamp(1); yield return null;
        }

        /// The pallet's part of the floor: in the way while it's there.
        void HoldBlock(int n, bool on) { int z0 = (int)(HoldPallets[n] - 1.5f); for (int x = 3; x <= 4; x++) for (int z = z0; z < z0 + 3; z++) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z), on); }
        public void PalletGone(int n) => HoldBlock(n, false);

        /// 1 is down flat, 0 is shut.
        public void SetRamp(float open)
        {
            if (Ramp == null || open == rampWas) return; rampWas = open; Ramp.localRotation = Quaternion.Euler(Mathf.Lerp(56, 0, Mathf.SmoothStep(0, 1, open)), 0, 0); bool shut = open < 0.9f; if (shut == rampShut) return; rampShut = shut; for (int x = 2; x <= 5; x++) for (int z = 0; z < (int)HoldHinge; z++) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z), shut);
        }

        /// Loading on the apron, or up in the dark with the red lights on.
        public void HoldAloft(bool up)
        {
            apronOut.gameObject.SetActive(!up); skyOut.gameObject.SetActive(up); Exit.gameObject.SetActive(!up); foreach (var l in holdLights) { l.color = Shapes.Hex(up ? "#FF5A40" : "#FFEFD2"); l.intensity = up ? 1.5f : 1.8f; }
        }

        public void HoldFlies(float dt)
        {
            if (landBelow == null) return; var o = landBelow.mainTextureOffset; o.y = Mathf.Repeat(o.y + dt * 0.021f, 1); landBelow.mainTextureOffset = o; for (int i = 0; i < holdClouds.Length; i++) { float t = Mathf.Repeat(Time.time * 0.055f + i / 7f, 1); holdClouds[i].position = P(4 + Mathf.Sin(i * 2.4f) * 52, -11 - i % 3 * 5, 26 - t * 300); }
        }

        static Texture2D nightCity;
        /// A city at night from two thousand feet: blocks, streets of warm lamps, avenues, a highway with headlights on one side and
        /// tail lights on the other, parks and a river left dark. It repeats in both directions.
        static Texture2D NightCity()
        {
            if (nightCity != null) return nightCity; const int S = 1024; var px = new Color32[S * S]; var rng = new System.Random(2000); float R() => (float)rng.NextDouble(); var ground = new Color(0.012f, 0.016f, 0.028f); for (int i = 0; i < px.Length; i++) { float n = Mathf.PerlinNoise(i % S * 0.02f, i / S * 0.02f) * 0.012f; px[i] = new Color(ground.r + n, ground.g + n, ground.b + n, 1); }
            void Dot(float x, float y, float r, Color c, float power) { int n = Mathf.CeilToInt(r * 2.4f); for (int j = -n; j <= n; j++) for (int i = -n; i <= n; i++) { float d2 = (i * i + j * j) / (r * r); float a = power * Mathf.Exp(-d2 * 1.3f); if (a < 0.01f) continue; int at = ((int)y + j + S * 2) % S * S + ((int)x + i + S * 2) % S; Color q = px[at]; q += c * a; q.a = 1; px[at] = q; } }
            const int Block = 64; var warm = new Color(1, 0.72f, 0.38f); var white = new Color(1, 0.95f, 0.85f); var cold = new Color(0.75f, 0.88f, 1); bool Dark(int bx, int by) => (bx * 7 + by * 13) % 11 == 0; float River(float x) => 700 + Mathf.Sin(x / S * Mathf.PI * 2) * 46;
            for (int by = 0; by < S / Block; by++) for (int bx = 0; bx < S / Block; bx++) { if (Dark(bx, by)) { for (int i = 0; i < 6; i++) Dot(bx * Block + R() * Block, by * Block + R() * Block, 1, warm, 0.3f); continue; } bool tall = (bx - 5) * (bx - 5) + (by - 4) * (by - 4) < 9; int many = tall ? 130 : 46; for (int i = 0; i < many; i++) { float x = bx * Block + 7 + R() * (Block - 14), y = by * Block + 7 + R() * (Block - 14); if (Mathf.Abs(y - River(x)) < 26) continue; Dot(x, y, tall ? 0.8f : 0.7f, R() < 0.7f ? warm : R() < 0.5f ? white : cold, (tall ? 0.75f : 0.4f) * (0.3f + R())); } }
            for (int i = 0; i < S / Block; i++) for (int t = 0; t < S; t += i % 4 == 0 ? 9 : 14) { float p = i * Block; bool big = i % 4 == 0; if (Mathf.Abs(t - River(p)) > 24 || big) Dot(p, t, big ? 1.7f : 1.15f, warm, big ? 0.85f : 0.55f); if (Mathf.Abs(p - River(t)) > 24) Dot(t, p, big ? 1.7f : 1.15f, warm, big ? 0.85f : 0.55f); }
            for (int t = 0; t < S; t += 4) { float x = 352 + Mathf.Sin(t / (float)S * Mathf.PI * 2) * 30; if (R() < 0.75f) Dot(x - 3, t, 1.1f, white, 0.9f); if (R() < 0.75f) Dot(x + 4, t, 1.1f, new Color(1, 0.12f, 0.07f), 0.85f); if (t % 24 == 0) { Dot(x - 9, t, 1.6f, warm, 0.7f); Dot(x + 10, t, 1.6f, warm, 0.7f); } }
            for (int i = 0; i < 9; i++) { float x = R() * S, y = R() * S; for (int j = 0; j < 14; j++) Dot(x + (j % 7 - 3) * 3, y + (j / 7 * 2 - 1) * 7, 1.6f, cold, 0.8f); }
            nightCity = new Texture2D(S, S, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8, name = "Night city" }; nightCity.SetPixels32(px); nightCity.Apply(true, false); if (S % 4 == 0) nightCity.Compress(true); nightCity.Apply(false, true); return nightCity;
        }
    }
}
