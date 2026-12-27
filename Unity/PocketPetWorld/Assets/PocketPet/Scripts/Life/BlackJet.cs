using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The black jet from Hangar Zero, the Nightjar: seventeen meters of flat plates that no radar likes, two engines
    /// that breathe through the roof and out of a slot, and a cockpit with a glass sight. It's made here, in code: the
    /// hangar stands one up, and Skylark flies the same one. The origin is on the ground between the main wheels, nose +z.
    public static class BlackJet
    {
        /// What touches the world: nose, belly, tail, wing tips, fins.
        public static readonly Vector3[] Edges =
        {
            new Vector3(0, 1.62f, 8.9f), new Vector3(0, 1.2f, 3), new Vector3(0, 1.1f, -3), new Vector3(0, 1.8f, -7.6f), new Vector3(-6.7f, 1.7f, -6), new Vector3(6.7f, 1.7f, -6),
            new Vector3(-3.4f, 1.6f, -0.4f), new Vector3(3.4f, 1.6f, -0.4f), new Vector3(-2.7f, 3.8f, -7.2f), new Vector3(2.7f, 3.8f, -7.2f),
        };
        /// The pilot's eyes.
        public static readonly Vector3 Eye = new Vector3(0, 2.86f, 3.3f);

        /// One slice across it: how high the spine is, where the shoulder and the edge of the wing are, how low the belly is.
        struct Rib { public float Z, Top, ShX, ShY, EdX, EdY, KeX, KeY; }
        static Rib R(float z, float top, float shx, float shy, float edx, float edy, float kex, float key) => new Rib { Z = z, Top = top, ShX = shx, ShY = shy, EdX = edx, EdY = edy, KeX = kex, KeY = key };
        static readonly Rib[] Ribs =
        {
            R(9.0f, 1.64f, 0.04f, 1.63f, 0.07f, 1.62f, 0.04f, 1.6f), R(6.2f, 2.12f, 0.52f, 1.96f, 1.05f, 1.6f, 0.5f, 1.24f), R(4.5f, 2.36f, 0.72f, 2.14f, 1.55f, 1.6f, 0.75f, 1.12f), R(1.7f, 2.52f, 0.98f, 2.3f, 2.4f, 1.6f, 1.05f, 1.02f),
            R(-0.6f, 2.72f, 1.45f, 2.36f, 3.5f, 1.62f, 1.3f, 1.0f), R(-3.4f, 2.58f, 1.6f, 2.22f, 5.0f, 1.66f, 1.4f, 1.02f), R(-5.6f, 2.34f, 1.6f, 2.02f, 6.75f, 1.7f, 1.4f, 1.16f), R(-7.1f, 2.1f, 1.5f, 1.86f, 5.9f, 1.7f, 1.35f, 1.42f),
        };

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// A flat plate that faces away from the point inside it, whichever way round its corners came.
        static void Plate(Kit k, Material m, Vector3 inside, params Vector3[] p)
        {
            var mid = Vector3.zero; foreach (var q in p) mid += q; mid /= p.Length;
            if (Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), mid - inside) < 0) System.Array.Reverse(p);
            Vector2 U(Vector3 v) => new Vector2(v.x, v.z) * 0.4f;
            for (int i = 1; i + 1 < p.Length; i++) k.Tri(m, p[0], p[i], p[i + 1], U(p[0]), U(p[i]), U(p[i + 1]));
        }

        /// The whole aircraft under on. parts gets everything that moves, by the names the other planes use.
        public static Transform Make(Transform on, Dictionary<string, Transform> parts)
        {
            var root = new GameObject("Model").transform; root.SetParent(on, false);
            var skin = Shapes.Mat(Shapes.Hex("#1B1E23"), 0.42f); var pale = Shapes.Mat(Shapes.Hex("#282C33"), 0.34f); var seam = Shapes.Mat(Shapes.Hex("#0A0B0D"), 0.2f); var gold = Shapes.Mat(Shapes.Hex("#6E5A26"), 0.95f); var steel = Shapes.Mat(Shapes.Hex("#8E959C"), 0.8f); var tire = Shapes.Mat(Shapes.Hex("#141416"), 0.2f);
            var burn = Shapes.Glow(new Color(0.55f, 0.75f, 2.4f)); var red = Shapes.Glow(Shapes.Hex("#FF3B30")); var mark = Shapes.Mat(Shapes.Hex("#3A3F47"), 0.3f); var k = new Kit();
            Transform Part(string name, Vector3 at, Kit kit, bool shadow = true) { var g = kit.Build(root, name, shadow).transform; g.localPosition = at; if (parts != null) parts[name] = g; return g; }

            // The body: four plates a side between each pair of ribs, darker and lighter by turns so the facets read at night.
            for (int i = 0; i + 1 < Ribs.Length; i++)
            {
                var a = Ribs[i]; var b = Ribs[i + 1]; var inside = V(0, 1.65f, (a.Z + b.Z) / 2); bool pit = i == 1 || i == 2;
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 Sh(Rib r) => V(s * r.ShX, r.ShY, r.Z); Vector3 Ed(Rib r) => V(s * r.EdX, r.EdY, r.Z); Vector3 Ke(Rib r) => V(s * r.KeX, r.KeY, r.Z); Vector3 Up(Rib r) => V(0, r.Top, r.Z); Vector3 Dn(Rib r) => V(0, r.KeY, r.Z);
                    if (!pit) { Plate(k, skin, inside, Up(a), Up(b), Sh(b)); Plate(k, pale, inside, Up(a), Sh(b), Sh(a)); }
                    Plate(k, i % 2 == 0 ? skin : pale, inside, Sh(a), Sh(b), Ed(b)); Plate(k, i % 2 == 0 ? pale : skin, inside, Sh(a), Ed(b), Ed(a));
                    Plate(k, skin, inside, Ke(a), Ke(b), Ed(b)); Plate(k, pale, inside, Ke(a), Ed(b), Ed(a)); Plate(k, seam, inside, Dn(a), Dn(b), Ke(b)); Plate(k, seam, inside, Dn(a), Ke(b), Ke(a));
                    // Fine seams where the plates meet.
                    k.Tube(seam, Sh(a) + V(0, 0.004f, 0), Sh(b) + V(0, 0.004f, 0), 0.012f, 4, false); k.Tube(seam, Ed(a), Ed(b), 0.016f, 4, false);
                }
            }
            // A sawtooth tail, and the slot the engines burn through.
            { var a = Ribs[Ribs.Length - 1]; foreach (int s in new[] { -1, 1 })
                {
                    Vector3 e = V(s * a.EdX, a.EdY, a.Z), sh = V(s * a.ShX, a.ShY, a.Z), ke = V(s * a.KeX, a.KeY, a.Z), t = V(s * 3.3f, 1.7f, -8.3f), c = V(0, 1.72f, -7.9f); var ins = V(s * 2, 1.7f, -6.8f);
                    Plate(k, skin, ins, sh, e, t); Plate(k, pale, ins, ke, e, t); Plate(k, pale, ins, sh, t, c + V(0, 0.1f, 0)); Plate(k, skin, ins, ke, t, c - V(0, 0.18f, 0)); Plate(k, skin, ins, sh, V(0, a.Top, a.Z), c + V(0, 0.1f, 0)); Plate(k, seam, ins, ke, V(0, a.KeY, a.Z), c - V(0, 0.18f, 0));
                    k.Box(seam, V(s * 0.95f, 1.8f, -8.0f), V(1.5f, 0.32f, 0.3f), 0, 0.5f, true, true);
                } }
            foreach (int s in new[] { -1, 1 })
            {
                // Air goes in on top, behind the cockpit, through a grid.
                Vector3 I(float x, float y, float z) => V(s * x, y, z); var inn = V(s * 1.0f, 2.1f, -1.0f);
                Plate(k, skin, inn, I(0.45f, 2.6f, 0.9f), I(0.5f, 3.02f, -0.7f), I(1.45f, 2.86f, -0.7f), I(1.3f, 2.44f, 0.9f)); Plate(k, pale, inn, I(0.5f, 3.02f, -0.7f), I(0.6f, 2.5f, -4.2f), I(1.4f, 2.3f, -4.2f), I(1.45f, 2.86f, -0.7f)); Plate(k, skin, inn, I(1.3f, 2.3f, 0.9f), I(1.45f, 2.86f, -0.7f), I(1.4f, 2.3f, -4.2f)); Plate(k, pale, inn, I(0.45f, 2.6f, 0.9f), I(0.5f, 3.02f, -0.7f), I(0.6f, 2.5f, -4.2f));
                k.Box(seam, I(0.9f, 2.66f, 0.68f), V(0.82f, 0.34f, 0.1f), Quaternion.Euler(-14, 0, -s * 10), Vector2.one, true, true); for (int i = 0; i < 6; i++) k.Box(steel, I(0.56f + i * 0.135f, 2.71f - i * 0.024f, 0.745f), V(0.014f, 0.3f, 0.02f), Quaternion.Euler(-14, 0, -s * 10), Vector2.one, true, true);
                // Panel lines, a door outline, a tiny pale mark: a bird with its mouth open.
                k.Tube(seam, I(2.0f, 2.13f, -3.2f), I(4.4f, 1.83f, -4.4f), 0.01f, 4, false); k.Tube(seam, I(1.9f, 2.12f, -5.1f), I(5.9f, 1.77f, -5.4f), 0.01f, 4, false);
                k.Tri(mark, I(3.6f, 1.985f, -4.6f), I(4.5f, 1.89f, -4.9f), I(3.7f, 1.97f, -5.0f), Vector2.zero, Vector2.up, Vector2.one); k.Tri(mark, I(3.7f, 1.97f, -5.0f), I(4.5f, 1.89f, -4.9f), I(3.6f, 1.985f, -4.6f), Vector2.zero, Vector2.up, Vector2.one);
                // Low lamps on the wing tips.
                k.Box(s < 0 ? red : Shapes.Glow(Shapes.Hex("#35E07C")), I(6.72f, 1.71f, -5.62f), V(0.1f, 0.05f, 0.2f), 0, 0.5f, true, true);
            }
            var body = k.Build(root, "Body"); if (parts != null) parts["Body"] = body.transform;

            // The fins lean out and turn as one piece; so do the flaps on the back edge.
            foreach (int s in new[] { -1, 1 })
            {
                string tag = s < 0 ? "L" : "R"; k = new Kit(); Vector3 a = V(0, 0, 0.9f), b = V(0, 0, -1.0f), c = V(s * 1.05f, 1.9f, -1.35f), d = V(s * 0.95f, 1.75f, -0.45f), o = V(0.07f, 0.02f, 0);
                Plate(k, skin, V(-s * 9, 0, 0), a + o * s, b + o * s, c, d); Plate(k, pale, V(s * 9, 0, 0), a - o * s, b - o * s, c, d); Part("Fin" + tag, V(s * 1.55f, 2.0f, -5.9f), k);
                k = new Kit(); Vector3 f0 = V(s * 0.1f, 0.02f, 0), f1 = V(s * 2.5f, 0.0f, 0.0f), f2 = V(s * 2.0f, 0, -1.0f), f3 = V(s * 0.1f, 0, -0.85f); Plate(k, pale, V(0, -9, 0), f0, f1, f2, f3); Plate(k, skin, V(0, 9, 0), f0, f1, f2, f3); Part("Aileron" + tag, V(s * 3.3f, 1.71f, -7.1f), k);
                k = new Kit(); k.Box(burn, V(0, 0, 0), V(1.34f, 0.2f, 0.06f), 0, 0.5f, true, true); Part("Burn" + tag, V(s * 0.95f, 1.8f, -8.17f), k, false);
            }

            // Gold glass over the cockpit, framed like a cut stone. From inside there's nothing in the way but the frame.
            k = new Kit(); Vector3 n0 = V(0, 2.14f, 6.15f), t0 = V(0, 3.1f, 4.0f), t1 = V(0, 3.18f, 2.5f), e0 = V(0, 2.54f, 1.55f); var frame = new Kit();
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 b0 = V(s * 0.6f, 2.06f, 5.4f), b1 = V(s * 0.8f, 2.2f, 3.6f), b2 = V(s * 0.92f, 2.27f, 2.1f), m0 = V(s * 0.4f, 2.98f, 3.9f), m1 = V(s * 0.44f, 3.06f, 2.5f); var ins = V(0, 2.4f, 3.4f);
                Plate(k, gold, ins, n0, b0, m0); Plate(k, gold, ins, n0, m0, t0); Plate(k, gold, ins, b0, b1, m0); Plate(k, gold, ins, b1, b2, m1); Plate(k, gold, ins, b1, m1, m0); Plate(k, gold, ins, m0, m1, t1, t0); Plate(k, skin, ins, t1, m1, e0); Plate(k, skin, ins, m1, b2, e0);
                foreach (var (p, q) in new[] { (n0, m0), (b0, m0), (b1, m0), (b1, m1), (b2, m1), (m0, m1), (n0, b0), (b0, b1), (b1, b2) }) frame.Tube(skin, p, q, 0.028f, 6);
                // The sill the glass sits on.
                Plate(frame, skin, V(s * 0.5f, 0, 4), V(s * 0.52f, 1.96f, 6.2f), b0, V(s * 0.72f, 2.14f, 4.5f)); Plate(frame, pale, V(s * 0.5f, 0, 3), V(s * 0.72f, 2.14f, 4.5f), b0, b1, V(s * 0.98f, 2.3f, 1.7f)); Plate(frame, skin, V(s * 0.5f, 0, 3), b1, b2, V(s * 0.98f, 2.3f, 1.7f));
            }
            foreach (int s in new[] { -1, 1 })
            {
                // The corners before and behind it, closed up.
                var ins = V(s * 0.4f, 0, 4); Plate(frame, pale, ins, V(0, 2.12f, 6.2f), V(s * 0.52f, 1.96f, 6.2f), V(s * 0.6f, 2.06f, 5.4f), n0); Plate(frame, pale, ins, V(s * 0.92f, 2.27f, 2.1f), V(s * 0.98f, 2.3f, 1.7f), V(0, 2.52f, 1.7f), e0);
            }
            frame.Tube(skin, n0, t0, 0.02f, 6); frame.Tube(skin, V(-0.4f, 2.98f, 3.9f), V(0.4f, 2.98f, 3.9f), 0.03f, 6); Part("Glass", Vector3.zero, k, false); Part("Frame", Vector3.zero, frame);

            Gear(root, parts, steel, tire, seam);
            return root;
        }

        static void Gear(Transform root, Dictionary<string, Transform> parts, Material steel, Material tire, Material seam)
        {
            var k = new Kit();
            foreach (var (x, z, top) in new[] { (-1.95f, -1.6f, 1.5f), (1.95f, -1.6f, 1.5f), (0f, 5.2f, 1.35f) })
            {
                k.Tube(steel, V(x, 0.36f, z), V(x, top, z), 0.07f, 10); k.Tube(steel, V(x, 0.9f, z), V(x, top, z - 0.7f), 0.035f, 8); if (x != 0) k.Tube(steel, V(x, 1.0f, z), V(x * 0.5f, 1.15f, z), 0.04f, 8);
                k.Box(seam, V(x + (x == 0 ? 0.3f : Mathf.Sign(x) * 0.34f), 0.98f, z - 0.1f), V(0.03f, 0.7f, 1.1f), 0, 0.5f, true, true);
            }
            var legs = k.Build(root, "Legs").transform; if (parts != null) parts["Legs"] = legs;
            foreach (var (name, x, z) in new[] { ("WheelL", -1.95f, -1.6f), ("WheelR", 1.95f, -1.6f), ("WheelN", 0f, 5.2f) })
            {
                k = new Kit(); foreach (float o in x == 0 ? new[] { -0.13f, 0.13f } : new[] { 0f }) { float w = x == 0 ? 0.075f : 0.13f; k.Tube(tire, V(o - w, 0, 0), V(o + w, 0, 0), 0.34f, 20); k.Tube(steel, V(o - w - 0.01f, 0, 0), V(o + w + 0.01f, 0, 0), 0.18f, 14); }
                var g = k.Build(root, name).transform; g.localPosition = V(x, 0.34f, z); if (parts != null) parts[name] = g;
            }
        }

        /// What you see from the seat: a black shelf, two screens, the glass sight, your stick and throttle.
        public static (Transform cabin, Renderer map, Transform sight) Cockpit(Transform on)
        {
            var cab = new GameObject("Cockpit").transform; cab.SetParent(on, false); var k = new Kit(); var shelf = Shapes.Mat(Shapes.Hex("#101114"), 0.12f); var side = Shapes.Mat(Shapes.Hex("#1B1D21"), 0.2f); var rim = Shapes.Mat(Shapes.Hex("#30343A"), 0.4f); var green = Shapes.Glow(Shapes.Hex("#3DE08A")); var amber = Shapes.Glow(Shapes.Hex("#FFB02E")); var red = Shapes.Glow(Shapes.Hex("#FF4A3D")); var seat = Shapes.Mat(Shapes.Hex("#2B2A26"), 0.15f);
            k.Box(shelf, V(0, 2.5f, 4.35f), V(1.2f, 0.05f, 0.75f), Quaternion.Euler(9, 0, 0), Vector2.one, true, true); k.Box(side, V(0, 2.26f, 4.08f), V(1.14f, 0.46f, 0.06f), Quaternion.Euler(-14, 0, 0), Vector2.one, true, true); k.Box(side, V(0, 1.8f, 3.4f), V(1.3f, 0.06f, 2.6f), 0, 0.5f);
            foreach (int s in new[] { -1, 1 })
            {
                k.Box(side, V(s * 0.6f, 2.14f, 3.3f), V(0.3f, 0.36f, 1.7f), 0, 0.5f); for (int i = 0; i < 9; i++) { k.Box(i % 4 == 1 ? amber : i % 4 == 3 ? green : rim, V(s * (0.52f + i % 2 * 0.1f), 2.327f, 2.7f + i * 0.13f), V(0.05f, 0.015f, 0.05f), 0, 0.5f); }
                k.Box(rim, V(s * 0.3f, 2.27f, 4.035f), V(0.44f, 0.36f, 0.02f), Quaternion.Euler(-14, 0, 0), Vector2.one, true, true);
            }
            // Right screen: the engines, two bars and a row of lights.
            for (int i = 0; i < 2; i++) k.Box(green, V(0.2f + i * 0.09f, 2.24f, 4.02f), V(0.045f, 0.2f, 0.004f), Quaternion.Euler(-14, 0, 0), Vector2.one, true, true); for (int i = 0; i < 6; i++) k.Box(i == 4 ? amber : green, V(0.43f, 2.16f + i * 0.045f, 4.0f + i * 0.0112f), V(0.08f, 0.016f, 0.004f), Quaternion.Euler(-14, 0, 0), Vector2.one, true, true); k.Box(red, V(0, 2.43f, 4.03f), V(0.07f, 0.04f, 0.03f), 0, 0.5f, true, true);
            k.Tube(rim, V(0.5f, 2.3f, 3.6f), V(0.5f, 2.46f, 3.62f), 0.02f, 8); k.Box(shelf, V(0.5f, 2.5f, 3.63f), V(0.06f, 0.12f, 0.07f), 0, 0.5f, true, true); k.Box(shelf, V(-0.5f, 2.38f, 3.65f), V(0.1f, 0.08f, 0.16f), 0, 0.5f, true, true);
            k.Box(seat, V(0, 2.2f, 2.72f), V(0.56f, 1.2f, 0.14f), Quaternion.Euler(-10, 0, 0), Vector2.one, true, true);
            // The sight: a slanted pane in a thin frame.
            foreach (int s in new[] { -1, 1 }) k.Tube(rim, V(s * 0.17f, 2.53f, 4.1f), V(s * 0.15f, 2.86f, 4.02f), 0.008f, 6); k.Tube(rim, V(-0.15f, 2.86f, 4.02f), V(0.15f, 2.86f, 4.02f), 0.006f, 6); k.Build(cab, "Seat", false);
            var sight = new GameObject("Sight").transform; sight.SetParent(cab, false); sight.localPosition = V(0, 2.71f, 4.05f); k = new Kit(); foreach (int s in new[] { -1, 1 }) { k.Box(green, V(s * 0.06f, 0, 0), V(0.05f, 0.0035f, 0.001f), 0, 0.5f, true, true); foreach (int j in new[] { -2, -1, 1, 2 }) k.Box(green, V(s * 0.045f, j * 0.045f, 0), V(0.03f, 0.0025f, 0.001f), 0, 0.5f, true, true); } k.Box(green, V(0, 0, 0), V(0.008f, 0.008f, 0.001f), 0, 0.5f, true, true); k.Build(sight, "Lines", false);
            // Left screen: the county from above. A look of its own: Kit paints shared glows from one chart, without their pictures.
            k = new Kit(); var q = Quaternion.Euler(-14, 0, 0); Vector3 c = V(-0.3f, 2.27f, 4.022f), x = V(0.2f, 0, 0), y = q * V(0, 0.16f, 0); k.Quad(new Material(Shapes.Glow(Color.white)) { name = "Jet screen" }, c - x - y, c - x + y, c + x + y, c + x - y, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            var map = k.Build(cab, "Map", false).GetComponentInChildren<Renderer>(); return (cab, map, sight);
        }
    }
}
