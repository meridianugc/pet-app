using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The show grounds on the grass north of Eastgate's ramp: grandstands facing the runway, a lane of food stalls, a balloon on a
    /// rope, flags, planes from out of town, and the race pylons. Put up for the day and taken down again (LifeAirShow.cs).
    public partial class Town
    {
        public static readonly Rect ShowArea = Rect.MinMaxRect(1582, 1896, 1684, 2186);
        public static readonly Vector3 ShowIn = new Vector3(1623, 0, 1972), ShowPeg = new Vector3(1650.6f, 0, 1981), ShowPodium = new Vector3(1662, 0, 1962), ShowDesk = new Vector3(1660, 0, 2146);
        /// What each stall sells: the sign, what's on the counter, what it costs and what they say.
        public static readonly (string sign, string hex, string icon, int cost, float food, string line)[] ShowStalls =
        {
            ("HOT DOGS", "#C8372D", "hot-dog", 7, 260, "Mustard's on the left. Look up while you eat it."), ("LEMONADE", "#E0A81E", "lemon", 5, 60, "Squeezed this morning. By me. Six hundred of them."), ("ICE CREAM", "#5FA8D8", "ice-cream", 6, 140, "It's melting faster than I can sell it. Go, go."),
            ("SMOKED RIBS", "#6A2A1F", "cut-of-meat", 16, 460, "Been in there since yesterday."), ("POPCORN", "#D9443A", "popcorn", 6, 120, "Extra butter's free. The napkins aren't."), ("PIZZA BY THE SLICE", "#2F7D4F", "pizza", 8, 300, "Careful. It's as hot as an exhaust."),
        };
        public static Vector3 ShowStallAt(int i) => new Vector3(i % 2 == 0 ? 1611.5f : 1634.5f, 0, 2004 + i / 2 * 17); public static float ShowStallYaw(int i) => i % 2 == 0 ? 90 : 270;

        public static void ShowPylon(Transform on, Vector2 at, List<Rect> solid)
        {
            var k = new Kit(); var a = Pt("#E5342B", 0.3f); var b = Pt("#F4F5F7", 0.3f); var p = V(at.x, 0, at.y); for (int i = 0; i < 8; i++) { float r0 = Mathf.Lerp(2.2f, 0.7f, i / 8f), r1 = Mathf.Lerp(2.2f, 0.7f, (i + 1) / 8f); k.Cyl(i % 2 == 0 ? a : b, p + V(0, i * 2.75f, 0), r0, 2.75f, 14, i == 7, 0.5f, r1); }
            k.Block(Pt("#3A3F47"), p, V(5, 0.35f, 5)); k.Build(on, "Pylon", true, true); solid.Add(new Rect(at.x - 2.5f, at.y - 2.5f, 5, 5));
        }

        /// size: 0 a local afternoon, 1 a big one, 2 the whole state came.
        public List<Rect> ShowGrounds(Transform on, int size)
        {
            var solid = new List<Rect>(); var rng = new System.Random(41 + size); float R(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo); void Solid(float x, float z, float w, float d) => solid.Add(new Rect(x - w / 2, z - d / 2, w, d));
            foreach (var p in PylonLine.Pylons) ShowPylon(on, p, solid);
            // ----- Grandstands, their backs to the stalls.
            int stands = size + 1, rows = 5 + size; float len = 40; for (int i = 0; i < stands; i++) { var k = new Kit { Chart = true }; float z = 2058 + (i - (stands - 1) / 2f) * (len + 5), deep = rows * 0.95f; Stand(k, V(1665, 0, z), 270, len, rows, 91 + i); k.Build(on, "Grandstand", true, true); Solid(1665 - deep / 2 - 0.3f, z, deep + 0.8f, len); }
            // ----- The rope along the front, and the people who'd rather stand.
            {
                var k = new Kit { Chart = true }; var post = Pt("#F4F5F7", 0.4f); var rope = Pt("#D42B2B", 0.3f); float z0 = 1978, z1 = 2140; for (float z = z0; z <= z1; z += 4) { k.Cyl(post, V(1681, 0, z), 0.05f, 1.05f, 7); if (z < z1) { k.Tube(rope, V(1681, 1.0f, z), V(1681, 0.86f, z + 2), 0.02f, 5, false); k.Tube(rope, V(1681, 0.86f, z + 2), V(1681, 1.0f, z + 4), 0.02f, 5, false); } } Solid(1681, (z0 + z1) / 2, 0.3f, z1 - z0);
                var shirts = new List<Material>(); foreach (var h in new[] { "#D9443A", "#2D6CDF", "#F2C14E", "#F4F3EF", "#22242B", "#1FA35B", "#F07A1F", "#8E5CC4" }) shirts.Add(Pt(h, 0.1f)); var legs = new[] { Pt("#2B3A55", 0.1f), Pt("#4A4038", 0.1f), Pt("#8A7A60", 0.1f) }; var skins = new List<Material>(); foreach (var h in new[] { "#F0C9A6", "#C68E63", "#8A5A3A", "#5C3B28" }) skins.Add(Pt(h, 0.2f)); var hair = new[] { Pt("#2A1D14"), Pt("#6B4A2B"), Pt("#C9A25E"), Pt("#8C8C8C") };
                void Body(Vector3 p, float tall, float face)
                {
                    var q = Quaternion.Euler(0, face, 0); var leg = legs[rng.Next(legs.Length)]; var top = shirts[rng.Next(shirts.Count)]; var skin = skins[rng.Next(skins.Count)]; foreach (int e in new[] { -1, 1 }) k.Tube(leg, p + q * V(e * 0.09f * tall, 0.02f, 0), p + q * V(e * 0.08f * tall, 0.84f * tall, 0), 0.07f * tall, 6, false, 0.09f * tall);
                    k.Cyl(top, p + V(0, 0.82f * tall, 0), 0.17f * tall, 0.56f * tall, 8, true, 0.5f, 0.21f * tall); k.Tube(skin, p + V(0, 1.38f * tall, 0), p + V(0, 1.48f * tall, 0), 0.055f * tall, 6, false); k.Dome(skin, p + V(0, 1.44f * tall, 0) + q * V(0, 0, 0.01f), 0.105f * tall, 0.26f * tall, 8, 4); k.Dome(hair[rng.Next(4)], p + V(0, 1.53f * tall, 0) - q * V(0, 0, 0.02f), 0.115f * tall, 0.19f * tall, 8, 3);
                    // One arm shading the eyes or pointing up, the other hanging.
                    bool points = rng.NextDouble() < 0.4; foreach (int e in new[] { -1, 1 }) { var s = p + q * V(e * 0.22f * tall, 1.33f * tall, 0); var elbow = e > 0 ? points ? s + q * V(0.06f, 0.16f, 0.24f) * tall : s + q * V(0.12f, -0.02f, 0.2f) * tall : s + V(0, -0.3f * tall, 0) + q * V(e * 0.04f, 0, 0); var hand = e > 0 ? points ? elbow + q * V(0, 0.2f, 0.18f) * tall : p + q * V(0.07f, 1.62f, 0.14f) * tall : elbow + V(0, -0.26f * tall, 0) + q * V(0, 0, 0.05f); k.Tube(top, s, elbow, 0.05f * tall, 6, false); k.Tube(skin, elbow, hand, 0.04f * tall, 6); }
                }
                int groups = 8 + size * 7; for (int g = 0; g < groups; g++) { float z = Mathf.Lerp(z0 + 4, z1 - 4, (g + 0.5f) / groups) + R(-0.8f, 0.8f); int n = 2 + rng.Next(3); for (int i = 0; i < n; i++) Body(V(1679.9f - R(0, 0.5f), 0, z + (i - (n - 1) / 2f) * 0.72f), rng.NextDouble() < 0.25 ? R(0.62f, 0.76f) : R(0.95f, 1.1f), 90 + R(-28, 28)); Solid(1679.7f, z, 1.0f, n * 0.72f); }
                k.Build(on, "Crowd line", true, true);
            }
            // ----- The way in: an arch over the lane, bunting all the way down it.
            {
                var k = new Kit { Chart = true }; var pole = Pt("#F4F5F7", 0.4f); var blue = Pt("#1F4FA3", 0.4f); foreach (int e in new[] { -1, 1 }) { var p = ShowIn + V(e * 6, 0, 0); k.Block(blue, p, V(1.1f, 5.6f, 1.1f)); k.Block(pole, p + V(0, 5.6f, 0), V(1.4f, 0.25f, 1.4f)); k.Dome(Pt("#F2C14E", 0.5f), p + V(0, 5.85f, 0), 0.4f, 0.7f, 12, 5); Solid(p.x, p.z, 1.2f, 1.2f); } k.Box(blue, ShowIn + V(0, 5.0f, 0), V(12, 1.5f, 0.5f)); k.Build(on, "Show gate", true, true);
                Sign(ShowIn + V(0, 5.0f, -0.32f), 180, "EASTGATE AIR SHOW", "#1F4FA3", 10.4f, 1.15f, on); Sign(ShowIn + V(0, 5.0f, 0.32f), 0, "THANKS FOR COMING", "#1F4FA3", 10.4f, 1.15f, on);
                var f = new Kit { Chart = true }; var flags = new[] { Pt("#D42B2B"), Pt("#F4F5F7"), Pt("#2D6CDF"), Pt("#F2C14E") }; int hue = 0; float last = 1984; for (float z = 1984; z <= 2064; z += 16) { foreach (float x in new[] { 1616f, 1630f }) { f.Cyl(pole, V(x, 0, z), 0.06f, 4.6f, 7); Solid(x, z, 0.3f, 0.3f); } Line(V(1616, 4.5f, z), V(1630, 4.5f, z)); if (z > last) { Line(V(1616, 4.5f, last), V(1630, 4.5f, z)); Line(V(1630, 4.5f, last), V(1616, 4.5f, z)); } last = z; }
                void Line(Vector3 a, Vector3 b) { float d = (b - a).magnitude; int n = Mathf.RoundToInt(d / 0.75f); var side = (b - a).normalized; Vector3 P(float t) => Vector3.Lerp(a, b, t) + Vector3.down * (0.7f * 4 * t * (1 - t)); for (int i = 0; i < n; i++) { var p = P((i + 0.5f) / n); var m = flags[hue++ % 4]; f.Tri(m, p - side * 0.2f, p + side * 0.2f, p + Vector3.down * 0.42f, Vector2.zero, Vector2.right, Vector2.up); f.Tri(m, p + side * 0.2f, p - side * 0.2f, p + Vector3.down * 0.42f, Vector2.zero, Vector2.right, Vector2.up); if (i % 3 == 0) f.Tube(pole, P(i / (float)n), P(Mathf.Min(1, (i + 3f) / n)), 0.012f, 4, false); } }
                f.Build(on, "Bunting", false, true);
            }
            // ----- Stalls either side of the lane.
            int many = size == 0 ? 4 : 6; for (int i = 0; i < many; i++)
            {
                var st = ShowStalls[i]; var k = new Kit { Chart = true }; var at = ShowStallAt(i); float yaw = ShowStallYaw(i); var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z); var main = Pt(st.hex, 0.25f); var white = Pt("#F7F4EC", 0.25f); var wood = Look.Wood("#B98A5E", 1); var steel = Pt("#C7CCD3", 0.7f);
                foreach (var (x, z) in new[] { (-2.4f, 0f), (2.4f, 0f), (-2.4f, -2.8f), (2.4f, -2.8f) }) k.Block(white, P(x, 0, z), V(0.1f, z == 0 ? 2.5f : 2.9f, 0.1f), yaw); k.Block(main, P(0, 0, -0.1f), V(4.7f, 0.98f, 0.55f), yaw); k.Box(wood, P(0, 1.02f, -0.08f), V(5.0f, 0.07f, 0.8f), yaw, 0.5f, true, true); for (int s = 0; s < 5; s++) k.Box(white, P(-1.9f + s * 0.95f, 0.5f, 0.185f), V(0.42f, 0.8f, 0.02f), yaw); k.Box(main, P(0, 1.35f, -2.8f), V(4.8f, 2.7f, 0.06f), yaw); foreach (int e in new[] { -1, 1 }) k.Box(white, P(e * 2.4f, 0.55f, -1.45f), V(0.05f, 1.1f, 2.7f), yaw);
                // A striped awning, with a scalloped edge.
                for (int s = 0; s < 12; s++) { float x0 = -2.7f + s * 0.45f, x1 = x0 + 0.45f; var m = s % 2 == 0 ? main : white; var a = P(x0, 2.52f, 0.75f); var b = P(x1, 2.52f, 0.75f); var c = P(x1, 3.05f, -2.95f); var d = P(x0, 3.05f, -2.95f); k.Face(m, a, b, c, d, Vector2.one); k.Face(m, b, a, d, c, Vector2.one); k.Tri(m, a, P((x0 + x1) / 2, 2.2f, 0.75f), b, Vector2.zero, Vector2.up, Vector2.right); k.Tri(m, b, P((x0 + x1) / 2, 2.2f, 0.75f), a, Vector2.zero, Vector2.up, Vector2.right); }
                k.Block(steel, P(-1.3f, 0, -2.3f), V(1.5f, 0.92f, 0.7f), yaw); k.Block(white, P(1.2f, 0, -2.35f), V(0.8f, 1.7f, 0.6f), yaw); ShowGoods(k, i, P, yaw, main, white); k.Build(on, "Stall", true, true); Sign(P(0, 3.35f, -0.2f), yaw, st.sign, st.hex, 4.2f, 0.72f, on);
                Solid(P(0, 0, -1.35f).x, P(0, 0, -1.35f).z, 3.1f, 5.1f);
            }
            // ----- Somewhere to eat it: tables with umbrellas between the stalls and the stands, bins and hay bales.
            {
                var k = new Kit { Chart = true }; var wood = Look.Wood("#A9794F", 1); var hay = Pt("#D8B35A", 0.05f); var band = Pt("#8A5A2A"); var bin = Pt("#2F5D46", 0.3f); var pole = Pt("#D7DBE1", 0.5f); var hues = new[] { Pt("#D42B2B"), Pt("#2D6CDF"), Pt("#F2C14E") }; var pale = Pt("#F7F4EC");
                for (int i = 0; i < 5 + size * 2; i++)
                {
                    var p = V(1646.5f, 0, 2000 + i * 10.5f); k.Box(wood, p + V(0, 0.75f, 0), V(0.85f, 0.06f, 1.9f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(wood, p + V(e * 0.75f, 0.45f, 0), V(0.3f, 0.05f, 1.9f), 0, 0.5f, true, true); k.Box(wood, p + V(0, 0.38f, e * 0.6f), V(1.6f, 0.08f, 0.08f), 0, 0.5f, true, true); k.Tube(wood, p + V(-0.35f, 0.02f, e * 0.6f), p + V(-0.2f, 0.74f, e * 0.6f), 0.04f, 5); k.Tube(wood, p + V(0.35f, 0.02f, e * 0.6f), p + V(0.2f, 0.74f, e * 0.6f), 0.04f, 5); }
                    k.Cyl(pole, p, 0.03f, 2.6f, 7); var hue = hues[i % 3]; for (int s = 0; s < 8; s++) { float a0 = s * Mathf.PI / 4, a1 = (s + 1) * Mathf.PI / 4; var m = s % 2 == 0 ? hue : pale; var tip = p + V(0, 2.7f, 0); var a = p + V(Mathf.Sin(a0) * 1.5f, 2.15f, Mathf.Cos(a0) * 1.5f); var b = p + V(Mathf.Sin(a1) * 1.5f, 2.15f, Mathf.Cos(a1) * 1.5f); k.Tri(m, tip, b, a, Vector2.zero, Vector2.up, Vector2.right); k.Tri(m, tip, a, b, Vector2.zero, Vector2.up, Vector2.right); } Solid(p.x, p.z, 1.8f, 1.9f);
                    if (i % 2 == 0) { var c = p + V(-3.2f, 0, 4.2f); k.Cyl(bin, c, 0.3f, 0.95f, 12, true, 0.5f, 0.34f); k.Cyl(pole, c + V(0, 0.95f, 0), 0.36f, 0.06f, 12); Solid(c.x, c.z, 0.7f, 0.7f); } else { var c = p + V(-3.4f, 0, 5); for (int b = 0; b < 3; b++) { var h = c + (b < 2 ? V(0, 0, b * 1.15f) : V(0, 0.5f, 0.55f)); k.Block(hay, h, V(0.55f, 0.5f, 1.1f)); foreach (float z in new[] { -0.3f, 0.3f }) k.Block(band, h + V(0, 0.002f, z), V(0.56f, 0.505f, 0.02f)); } Solid(c.x, c.z + 0.55f, 0.6f, 2.3f); }
                }
                k.Build(on, "Tables and hay", true, true);
            }
            // ----- Peg's tent by the gate, where you sign up, with the prizes on the table.
            {
                var k = new Kit { Chart = true }; var white = Pt("#F7F4EC", 0.25f); var blue = Pt("#1F4FA3", 0.3f); var pole = Pt("#D7DBE1", 0.5f); var gold = Pt("#E8B83A", 0.8f); var wood = Look.Wood("#7A5236", 1); var c = V(1650.5f, 0, 1984.6f); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) { k.Cyl(pole, c + V(x * 3, 0, z * 2.6f), 0.05f, 2.6f, 7); Solid(c.x + x * 3, c.z + z * 2.6f, 0.25f, 0.25f); }
                var tip = c + V(0, 4.3f, 0); Vector3 K(int i) => c + V(i == 0 || i == 3 ? -3.15f : 3.15f, 2.6f, i < 2 ? -2.75f : 2.75f); for (int i = 0; i < 4; i++) { var a = K(i); var b = K((i + 1) % 4); var m = i % 2 == 0 ? blue : white; k.Tri(m, a, tip, b, Vector2.zero, Vector2.up, Vector2.right); k.Tri(m, b, tip, a, Vector2.zero, Vector2.up, Vector2.right); k.Face(m, a, b, b + V(0, -0.35f, 0), a + V(0, -0.35f, 0), Vector2.one); k.Face(m, b, a, a + V(0, -0.35f, 0), b + V(0, -0.35f, 0), Vector2.one); }
                k.Box(blue, c + V(0, 1.3f, 2.65f), V(6, 2.6f, 0.05f)); k.Block(white, c + V(0, 0, -1.4f), V(3.4f, 0.78f, 0.8f)); k.Box(wood, c + V(0, 0.8f, -1.4f), V(3.6f, 0.05f, 0.95f)); Solid(c.x, c.z - 1.4f, 3.6f, 0.95f); Solid(c.x, c.z + 2.65f, 6, 0.3f);
                for (int i = 0; i < 3; i++) { var p = c + V(-1.1f + i * 0.75f, 0.83f, -1.35f); float s = i == 1 ? 1.35f : 1; k.Block(wood, p, V(0.18f, 0.08f, 0.18f) * s); k.Cyl(gold, p + V(0, 0.08f * s, 0), 0.03f * s, 0.12f * s, 8); k.Cyl(gold, p + V(0, 0.2f * s, 0), 0.05f * s, 0.2f * s, 12, true, 0.5f, 0.11f * s); foreach (int e in new[] { -1, 1 }) { k.Tube(gold, p + V(e * 0.09f * s, 0.36f * s, 0), p + V(e * 0.16f * s, 0.32f * s, 0), 0.012f * s, 5); k.Tube(gold, p + V(e * 0.16f * s, 0.32f * s, 0), p + V(e * 0.06f * s, 0.22f * s, 0), 0.012f * s, 5); } }
                k.Block(white, c + V(1.2f, 0.83f, -1.5f), V(0.3f, 0.03f, 0.42f)); k.Build(on, "Sign-up tent", true, true); Sign(c + V(0, 2.95f, -2.95f), 180, "PILOTS SIGN IN HERE", "#1F4FA3", 4.6f, 0.6f, on);
            }
            // ----- The podium, and the announcer's scaffold at the far end with its horns.
            {
                var k = new Kit { Chart = true }; var white = Pt("#F4F5F7", 0.35f); var gold = Pt("#E8B83A", 0.6f); var p = ShowPodium; foreach (var (z, h) in new[] { (0f, 0.9f), (-1.7f, 0.6f), (1.7f, 0.4f) }) { k.Block(white, p + V(0, 0, z), V(1.7f, h, 1.66f)); k.Box(gold, p + V(-0.86f, h - 0.08f, z), V(0.03f, 0.14f, 1.66f)); } Solid(p.x, p.z, 1.8f, 5.2f); k.Build(on, "Podium", true, true); Sign(p + V(-0.9f, 0.45f, 0), 270, "1", "#1F4FA3", 0.5f, 0.5f, on); Sign(p + V(-0.9f, 0.28f, -1.7f), 270, "2", "#1F4FA3", 0.4f, 0.4f, on); Sign(p + V(-0.9f, 0.2f, 1.7f), 270, "3", "#1F4FA3", 0.32f, 0.32f, on);
                var s = new Kit { Chart = true }; var pipe = Pt("#8E9396", 0.6f); var deck = Look.Wood("#B98A5E", 1); var d = ShowDesk; foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) s.Cyl(pipe, d + V(x * 1.9f, 0, z * 1.9f), 0.05f, 6.2f, 7); foreach (float y in new[] { 1.6f, 4.4f, 6.2f }) foreach (int e in new[] { -1, 1 }) { s.Tube(pipe, d + V(-1.9f, y, e * 1.9f), d + V(1.9f, y, e * 1.9f), 0.04f, 6, false); s.Tube(pipe, d + V(e * 1.9f, y, -1.9f), d + V(e * 1.9f, y, 1.9f), 0.04f, 6, false); }
                foreach (int e in new[] { -1, 1 }) { s.Tube(pipe, d + V(-1.9f, 0.1f, e * 1.9f), d + V(1.9f, 3.2f, e * 1.9f), 0.03f, 6, false); s.Tube(pipe, d + V(e * 1.9f, 0.1f, 1.9f), d + V(e * 1.9f, 3.2f, -1.9f), 0.03f, 6, false); } s.Box(deck, d + V(0, 3.3f, 0), V(4.2f, 0.12f, 4.2f), 0, 0.5f, true, true); s.Box(Pt("#1F4FA3"), d + V(0, 3.85f, 1.9f), V(3.8f, 1, 0.05f)); s.Box(Pt("#1F4FA3"), d + V(1.9f, 3.85f, 0), V(0.05f, 1, 3.8f)); s.Box(white, d + V(0, 6.3f, 0), V(4.6f, 0.1f, 4.6f), 0, 0.5f, true, true); s.Box(deck, d + V(1.2f, 4.2f, 0), V(0.7f, 0.05f, 2.6f), 0, 0.5f, true, true);
                foreach (var (x, z, yaw) in new[] { (1.9f, -1.9f, 135f), (-1.9f, -1.9f, 225f), (1.9f, 1.9f, 45f) }) { var h = d + V(x, 5.4f, z); var way = Quaternion.Euler(0, yaw, 0) * Vector3.forward; s.Tube(Pt("#5A6068", 0.4f), h, h + way * 0.7f, 0.08f, 12, true, 0.36f); } s.Build(on, "Announcer", true, true); Solid(d.x, d.z, 4, 4); Sign(d + V(1.96f, 3.85f, 0), 90, "RADIO MAPLE", "#1F4FA3", 3.2f, 0.7f, on);
                // Blue cabins in a row, well out of the way.
                var l = new Kit { Chart = true }; var blue = Pt("#2F6DB5", 0.3f); var roof = Pt("#E9ECF2", 0.3f); for (int i = 0; i < 4 + size * 2; i++) { var b = V(1590, 0, 2100 + i * 1.5f); l.Block(blue, b, V(1.15f, 2.2f, 1.15f)); l.Dome(roof, b + V(0, 2.2f, 0), 0.62f, 0.25f, 8, 3); l.Box(roof, b + V(0.59f, 1.1f, 0), V(0.02f, 1.85f, 0.8f)); l.Box(blue, b + V(0.605f, 1.1f, 0), V(0.01f, 1.75f, 0.7f)); l.Box(Pt("#2B313A"), b + V(0.62f, 1.1f, 0.26f), V(0.03f, 0.12f, 0.04f)); } l.Build(on, "Cabins", true, true); float all = (4 + size * 2) * 1.5f; Solid(1590, 2100 + all / 2 - 0.75f, 1.2f, all);
            }
            // ----- A balloon tugging at its ropes.
            if (size > 0)
            {
                var k = new Kit { Chart = true }; var c = V(1601, 0, 2152); var hues = new[] { Pt("#D42B2B", 0.2f), Pt("#F2C14E", 0.2f), Pt("#2D6CDF", 0.2f), Pt("#F4F5F7", 0.2f) }; const int S = 24, Q = 14; float H(int j) => 19 + 17 * j / (float)Q; float W(int j) { float t = j / (float)Q; return 7.4f * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Lerp(0.13f, 1, t), 0.86f)) + (t < 0.03f ? 0.4f : 0); }
                for (int j = 0; j < Q; j++) for (int s = 0; s < S; s++) { float a0 = s * 2 * Mathf.PI / S, a1 = (s + 1) * 2 * Mathf.PI / S; Vector3 B(int jj, float a) => c + V(Mathf.Sin(a) * W(jj), H(jj) - 5, Mathf.Cos(a) * W(jj)); var m = hues[(s / 3 + (j > 4 && j < 8 ? 1 : 0)) % 4]; k.Face(m, B(j, a1), B(j, a0), B(j + 1, a0), B(j + 1, a1), Vector2.one); }
                var basket = Look.Wood("#8A5A38", 1); k.Block(basket, c + V(0, 9.2f, 0), V(1.7f, 1.15f, 1.7f)); k.Box(Pt("#5B3A22"), c + V(0, 10.35f, 0), V(1.85f, 0.12f, 1.85f), 0, 0.5f, true, true); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) { k.Tube(Pt("#5B3A22"), c + V(x * 0.8f, 10.4f, z * 0.8f), c + V(x * 2.0f, 14.3f, z * 2.0f), 0.025f, 5, false); k.Tube(Pt("#C9B896"), c + V(x * 0.8f, 9.3f, z * 0.8f), c + V(x * 5, 0.2f, z * 5), 0.03f, 5, false); k.Cyl(Pt("#5A6068"), c + V(x * 5, 0, z * 5), 0.18f, 0.35f, 8); Solid(c.x + x * 5, c.z + z * 5, 0.45f, 0.45f); } k.Build(on, "Balloon", true, true);
            }
            return solid;
        }

        /// What stands on each counter, so you know what it is before you read the sign.
        static void ShowGoods(Kit k, int i, System.Func<float, float, float, Vector3> P, float yaw, Material main, Material white)
        {
            var steel = Pt("#C7CCD3", 0.7f); var dark = Pt("#2B313A", 0.4f); switch (i)
            {
                case 0: k.Block(steel, P(-1.3f, 0.92f, -2.3f), V(1.2f, 0.12f, 0.5f), yaw); for (int j = 0; j < 7; j++) { k.Tube(Pt("#A8482C", 0.4f), P(-1.75f + j * 0.15f, 1.08f, -2.45f), P(-1.75f + j * 0.15f, 1.08f, -2.15f), 0.03f, 6); } for (int j = 0; j < 4; j++) { var p = P(-0.4f + j * 0.32f, 1.09f, 0); k.Tube(Pt("#E0B06A"), p + V(0, 0, 0) - P(0, 0, 0.1f) + P(0, 0, 0), p + P(0, 0, 0.1f) - P(0, 0, 0), 0.045f, 7); k.Tube(Pt("#A8482C", 0.4f), p + V(0, 0.035f, 0) - P(0, 0, 0.12f) + P(0, 0, 0), p + V(0, 0.035f, 0) + P(0, 0, 0.12f) - P(0, 0, 0), 0.026f, 6); } foreach (var (x, h) in new[] { (-1.7f, "#E0A81E"), (-1.55f, "#C8372D") }) { k.Cyl(Pt(h), P(x, 1.06f, 0.05f), 0.04f, 0.16f, 8); k.Cyl(Pt(h), P(x, 1.22f, 0.05f), 0.03f, 0.08f, 8, true, 0.5f, 0.005f); } break;
                case 1: foreach (float x in new[] { -1.4f, -0.8f }) { k.Cyl(Pt("#F0D65A", 0.8f), P(x, 1.12f, -0.05f), 0.17f, 0.36f, 14); k.Cyl(steel, P(x, 1.05f, -0.05f), 0.19f, 0.07f, 14); k.Cyl(steel, P(x, 1.48f, -0.05f), 0.18f, 0.05f, 14); } for (int j = 0; j < 14; j++) k.Dome(Pt("#F2D32E", 0.4f), P(0.5f + j % 5 * 0.14f, 1.06f + j / 5 * 0.09f, -0.15f + j / 5 * 0.04f), 0.065f, 0.12f, 7, 4); for (int j = 0; j < 5; j++) k.Cyl(white, P(1.5f + j % 3 * 0.14f, 1.06f, -0.1f + j / 3 * 0.15f), 0.035f, 0.13f, 8, true, 0.5f, 0.05f); break;
                case 2: k.Block(steel, P(-1.0f, 1.06f, -0.12f), V(1.8f, 0.3f, 0.5f), yaw); for (int j = 0; j < 5; j++) k.Cyl(Pt(new[] { "#F5B8C8", "#7A4A32", "#F7F0DC", "#A9D8B0", "#F2C14E" }[j]), P(-1.68f + j * 0.34f, 1.33f, -0.12f), 0.13f, 0.05f, 10); for (int j = 0; j < 3; j++) { var p = P(0.6f + j * 0.3f, 1.06f, 0); k.Cyl(Pt("#D9A75A"), p, 0.012f, 0.18f, 9, true, 0.5f, 0.055f); k.Dome(Pt(new[] { "#F5B8C8", "#F7F0DC", "#7A4A32" }[j]), p + V(0, 0.17f, 0), 0.065f, 0.12f, 9, 4); } break;
                case 3: k.Cyl(dark, P(-1.3f, 0.92f, -2.3f), 0.3f, 0.5f, 14); k.Cyl(dark, P(-1.0f, 1.3f, -2.4f), 0.07f, 1.4f, 8); for (int j = 0; j < 3; j++) { var p = P(-0.5f + j * 0.75f, 1.06f, 0); k.Block(white, p, V(0.5f, 0.02f, 0.3f), yaw); for (int r = 0; r < 5; r++) k.Block(Pt("#6E2C18", 0.5f), p + P(-0.18f + r * 0.09f, 0.02f, 0) - P(0, 0, 0), V(0.07f, 0.06f, 0.24f), yaw); } break;
                case 4: k.Block(main, P(-1.1f, 1.06f, -0.15f), V(0.8f, 0.25f, 0.5f), yaw); k.Block(Pt("#F5E3A8"), P(-1.1f, 1.31f, -0.15f), V(0.7f, 0.35f, 0.42f), yaw); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) k.Block(steel, P(-1.1f + x * 0.38f, 1.31f, -0.15f + z * 0.23f), V(0.03f, 0.6f, 0.03f), yaw); k.Block(main, P(-1.1f, 1.91f, -0.15f), V(0.86f, 0.1f, 0.56f), yaw); for (int j = 0; j < 5; j++) { var p = P(0.2f + j * 0.34f, 1.06f, 0); k.Cyl(j % 2 == 0 ? main : white, p, 0.06f, 0.2f, 8, true, 0.5f, 0.09f); k.Dome(Pt("#F5E3A8"), p + V(0, 0.19f, 0), 0.09f, 0.09f, 8, 3); } break;
                default: k.Block(Pt("#9A5B45"), P(-1.3f, 0.92f, -2.3f), V(1.4f, 0.75f, 0.7f), yaw); k.Block(dark, P(-1.3f, 1.05f, -1.94f), V(0.7f, 0.35f, 0.03f), yaw); for (int j = 0; j < 3; j++) { var p = P(-1.1f + j * 0.95f, 1.06f, 0); k.Cyl(Pt("#D9A75A"), p, 0.28f, 0.03f, 18); k.Cyl(Pt("#C8372D"), p + V(0, 0.03f, 0), 0.25f, 0.008f, 18); k.Cyl(Pt("#F5E3A8"), p + V(0, 0.035f, 0), 0.23f, 0.008f, 18); for (int s = 0; s < 6; s++) k.Cyl(Pt("#A32A1E"), p + V(Mathf.Sin(s) * 0.14f, 0.044f, Mathf.Cos(s) * 0.14f), 0.035f, 0.006f, 8); } break;
            }
        }
    }
}
