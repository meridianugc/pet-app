using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The ten planes somebody lost: what they are, where they lie, whose they were, and what stands and grows round them.
    /// Finding, hauling and restoring them is LifeLost.cs's; what the years did to the plane itself is AirWreck.cs's.
    public class LostPlane
    {
        public string Id, Nick, Tail, Dirt, Found, Tale, Clue; public Vector3 At; public float Yaw, Pitch, Roll, Sunk; public bool Wheels; public Jet.Livery Paint; public int Quirk;
        public AirSpec Spec => AirSpec.Of(Id);

        static Jet.Livery P(string name, string body, string tail, string stripe, string engine, string text = null) => new Jet.Livery { Name = name, Body = body, Tail = tail, Stripe = stripe, Engine = engine, Text = text ?? tail };
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static readonly LostPlane[] All =
        {
            new LostPlane { Id = "baron", Nick = "Dusty", Tail = "N417RB", At = V(-1512, 0, 940), Yaw = 24, Roll = 1.5f, Wheels = true, Dirt = "#8C7A5A", Paint = P("", "#F2E6C8", "#6E1423", "#C9A227", "#F2E6C8"), Quirk = 1,
                Found = "There's a plane under this roof.", Clue = "My uncle ran cattle on Prairie Ranch. Swears there's a plane in one of the old sheds out there, roof fell in on it in '98.",
                Tale = "Ray and Betty Rusk flew her to every rodeo in four states. When Ray's knees went he rolled her into the shed, threw a tarp over the door and told everybody he'd get back to her. The roof came down before he did." },
            new LostPlane { Id = "sr22", Nick = "Feather", Tail = "N22CP", At = V(-1400, 0, -150), Yaw = 300, Pitch = -7, Roll = 9, Wheels = true, Dirt = "#56603C", Paint = P("", "#F4F5F7", "#E8742A", "#2A2F35", "#F4F5F7"), Quirk = 2,
                Found = "A parachute, in the trees. And a plane on the end of it.", Clue = "A hiker told the ski patrol about an orange parachute in the woods below Pinecrest. Big one. Way too big for a person.",
                Tale = "Her engine quit in a snowstorm over the pass, and the pilot pulled the big parachute. The whole plane came down under it, gently, into the pines. He walked out with a sprained wrist, and never flew again. Nobody ever came back for her." },
            new LostPlane { Id = "caravan", Nick = "Contraband", Tail = "N8SNG", At = V(1230, 0, -669), Yaw = 68, Pitch = 4, Roll = -5, Sunk = 0.35f, Wheels = true, Dirt = "#C9B68C", Paint = P("", "#2A2F35", "#15171A", "#7CC4F0", "#2A2F35", "#C9CED4"), Quirk = 3,
                Found = "Somebody landed on the beach, and didn't get off it again.", Clue = "Guy who fishes the east beach says there's a gray plane sunk in the sand past the last houses. No number he could read, and crates all round it.",
                Tale = "She came in low, at night, with no lights, eleven trips running. On the twelfth the tide had moved the sand. The crew left on foot with what they could carry, and the coast guard has been looking for a boat ever since." },
            new LostPlane { Id = "kingair", Nick = "Mirage", Tail = "N350DS", At = V(-400, 0, -250), Yaw = 205, Pitch = 6, Roll = 7, Sunk = 0.55f, Dirt = "#CDB07A", Paint = P("", "#F4F5F7", "#0F6E66", "#C9A227", "#0F6E66"), Quirk = 4,
                Found = "There's a tail sticking out of that dune.", Clue = "The dune buggy kids say a tail fin comes out of the sand after a windy night, and a day later it's gone again. They call it the Mirage.",
                Tale = "A film crew hired her to fly low over the dunes. The camera ate sand, then the engines did. The insurance paid out, the picture flopped, and the desert kept the plane." },
            new LostPlane { Id = "dhc6", Nick = "Old Yeti", Tail = "N606YT", At = V(-1666, 0, 93), Yaw = 152, Pitch = 2, Roll = -6, Sunk = 0.4f, Wheels = true, Dirt = "#C8D2DA", Paint = P("SUMMIT RESCUE", "#F2C230", "#C8372D", "#C8372D", "#F2C230", "#15171A"), Quirk = 5,
                Found = "Yellow, under the snow. That's no rock.", Clue = "One of the snowcat drivers saw something yellow up on the west side of the mountains, under the snow. Swears it has a wing.",
                Tale = "The old mountain rescue plane. She put down on the snow in a blizzard to pick up nine lost skiers, and every one of them got home, on skis, behind her crew. She was too deep in to dig out. Nobody makes them like her anymore, and nobody sells one." },
            new LostPlane { Id = "lear", Nick = "Red Letter", Tail = "N25JX", At = V(-900, 0, -540), Yaw = 96, Pitch = 1, Roll = -8, Sunk = 0.1f, Dirt = "#A65B3A", Paint = P("", "#F4F5F7", "#C8372D", "#C8372D", "#F4F5F7"), Quirk = 6,
                Found = "A jet, out here? With no road?", Clue = "There's a story they tell at Red Mesa about a rich fella who flew off in 1979 to get out of a wedding. Look south of the rocks, they say, where nobody goes.",
                Tale = "1979. A record producer left his own wedding by the kitchen door and took off in his Learjet with one suitcase. He ran her out of fuel over the desert, slid half a mile on her belly and hitched a ride to Mexico. The suitcase is still in the back. It's full of love letters, all to somebody else." },
            new LostPlane { Id = "cv440", Nick = "Encore", Tail = "N440MJ", At = V(-1518, 0, 817), Yaw = 118, Pitch = 1, Roll = 3, Sunk = 0.25f, Wheels = true, Dirt = "#98885E", Paint = P("THE MIDNIGHT JACKS", "#1C2A44", "#C9A227", "#C9A227", "#1C2A44", "#F2E6C8"), Quirk = 7,
                Found = "A propliner, in the middle of the prairie. There's a guitar case under the wing.", Clue = "You know the Midnight Jacks? The band? Their tour plane vanished in 1966 and the band never said a word about it. My dad says it's sitting on the prairie west of town.",
                Tale = "The Midnight Jacks' own plane, bar in the back and a piano bolted to the floor. They landed on the prairie for a dare after a show in '66, and the drummer lost the keys. The band broke up over it by breakfast. The piano's gone. The bar isn't." },
            new LostPlane { Id = "737", Nick = "Smokey", Tail = "N737FT", At = V(1215, 0, 2235), Yaw = 78, Roll = 2, Dirt = "#3A3632", Paint = P("MAPLE AIR", "#F4F5F7", "#C8372D", "#C8372D", "#C8372D", "#1C2A44"), Quirk = 8,
                Found = "The fire crews have been burning this one for years. She's still in one piece.", Clue = "Out past Exit 72 there's a 737 the airport fire crews used to practice on. They set her alight every Tuesday for eleven years. She's still there, and the city wants the lot back.",
                Tale = "Maple Air's very first 737. After 71,000 flights they gave her to the fire school, who set her on fire every Tuesday and put her out again. Four hundred firefighters learned the job inside her. The frame never bent." },
            new LostPlane { Id = "cj4", Nick = "Heartbreaker", Tail = "N4EVR", At = V(1620, 0, 20), Yaw = 248, Pitch = 1, Roll = 4, Dirt = "#6E7A52", Paint = P("", "#F06EA9", "#15171A", "#15171A", "#F06EA9", "#15171A"), Quirk = 9,
                Found = "Pink. And a long way from any runway.", Clue = "Somebody in The Hills has had a pink jet on their back lawn since the divorce. The neighbors have stopped asking.",
                Tale = "He gave her a pink jet for their anniversary. She had it lifted onto his lawn by crane on the day the divorce came through, and the judge said it was a gift, so it stays where she put it. He moved. The jet didn't." },
            new LostPlane { Id = "g650", Nick = "The Witness", Tail = "N650SZ", At = V(1396, 0, -500), Yaw = 14, Roll = -1, Wheels = true, Dirt = "#7B7A72", Paint = P("", "#15171A", "#15171A", "#C9A227", "#15171A", "#C9A227"), Quirk = 10,
                Found = "Yellow tape, a padlock, and thirty million dollars going to moss.", Clue = "The marshals seized a black Gulfstream in the southeast years ago and then lost the paperwork. Nobody has moved it since. An auction nobody goes to, if you ask me.",
                Tale = "Seized from a man whose name is still blacked out in the file. The marshals parked her, taped her off and lost the key, then the paperwork, then interest. She was the only witness to eleven meetings that never happened." },
        };

        /// What hauling her home costs, and each of the five parts: metal, engines, glass, cabin, paint. About a third of what one would cost at Summit.
        public int Haul => Round(Spec.Card.price * 0.012f + 1500);
        static readonly float[] Share = { 0.10f, 0.12f, 0.025f, 0.065f, 0.03f };
        public int Cost(int part) => Round(Spec.Card.price * Share[part]);
        static int Round(float v) => v > 100000 ? Mathf.RoundToInt(v / 10000) * 10000 : Mathf.RoundToInt(v / 100) * 100;

        /// Where she stands while she's being put right, and lives after that: the yard west of Summit's apron.
        public static readonly (Vector3 at, float yaw)[] Yard =
        {
            (V(1160, 0, 1666 - 3.4f), 0), (V(1147.4f, 0, 1666 - 2.7f), 0), (V(1203.4f, 0, 1666 - 4.4f), 0), (V(1221.4f, 0, 1666 - 6.0f), 0), (V(1120.6f, 0, 1712 + 5.6f), 180),
            (V(1172.4f, 0, 1666 - 8), 0), (V(1148.6f, 0, 1712 + 11.4f), 180), (V(1216, 0, 1712 + 19.6f), 180), (V(1186.6f, 0, 1666 - 8.3f), 0), (V(1181.5f, 0, 1712 + 17.4f), 180),
        };

        /// How she lies on the ground out there.
        public (Vector3 at, Quaternion turn) Rest(Func<float, float, float> h)
        {
            var s = Spec; var q = Quaternion.Euler(0, Yaw, 0); var f = q * Vector3.forward; var r = q * Vector3.right; float a = Mathf.Max(2, s.NoseGear * 0.8f), b = Mathf.Min(s.Span * 0.35f, 6), back = Mathf.Min(s.Length - s.NoseD, a) * 0.8f; float G(Vector3 o) => h(At.x + o.x, At.z + o.z);
            float front = G(f * a), rear = G(-f * back), right = G(r * b), left = G(-r * b), mid = G(Vector3.zero); float y = PocketPet.Num.Max(mid, (front * back + rear * a) / (a + back), (right + left) / 2);
            float pitch = Mathf.Atan2(front - rear, a + back) * Mathf.Rad2Deg + Pitch, roll = Mathf.Atan2(right - left, 2 * b) * Mathf.Rad2Deg + Roll; return (V(At.x, y - (Wheels ? 0 : s.Belly * 0.93f) - Sunk, At.z), Quaternion.Euler(-pitch, Yaw, roll));
        }

        // ---------- What's round her ----------

        /// Everything lying, leaning and growing there. k is built at the world's corner; solid gets what stops you, as a middle and a size.
        public void Round(Kit k, int which, Func<float, float, float> h, Action<Vector3, float, float> solid)
        {
            var rng = new System.Random(which * 131 + 7); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); Material M(string hex, float shine = 0.1f) => Shapes.Mat(Shapes.Hex(hex), shine); var s = Spec; var turn = Quaternion.Euler(0, Yaw, 0);
            Vector3 G(float x, float z, float up = 0) { var p = At + turn * V(x, 0, z); p.y = h(p.x, p.z) + up; return p; } float tail = s.NoseD - s.Length;
            // A low mound of what the wind brought: sand, snow or earth.
            void Mound(Material m, float x, float z, float wide, float high) { var c = G(x, z, -0.12f); k.Dome(m, c, wide, high, 12, 3); }
            void Tuft(Material m, float x, float z, float tall) { for (int i = 0; i < 5; i++) { var a = G(x + R(-0.25f, 0.25f), z + R(-0.25f, 0.25f)); var t = a + V(R(-0.18f, 0.18f), tall * R(0.7f, 1.1f), R(-0.18f, 0.18f)); var w = Quaternion.Euler(0, R(0, 180), 0) * V(0.05f, 0, 0); k.Tri(m, a - w, t, a + w, Vector2.zero, Vector2.up, Vector2.right); k.Tri(m, a + w, t, a - w, Vector2.zero, Vector2.up, Vector2.right); } }
            void Crate(float x, float z, float size, string hex, float yaw, float up = 0) { var c = G(x, z, up); k.Block(M(hex), c - V(0, 0.05f, 0), V(size, size * 0.8f, size), Yaw + yaw); foreach (float e in new[] { 0.12f, 0.6f }) k.Box(M("#6E4F2E"), c + V(0, size * e, 0), V(size * 1.03f, 0.07f, size * 1.03f), Yaw + yaw); if (up < 0.1f) solid(c, size, size); }
            var grass = M("#8E9A4E"); var dry = M("#B7A565"); var wood = M("#7A6248"); var gray = M("#8C8478");
            switch (which)
            {
                case 0:
                {
                    // The shed: posts still up on one side, and the tin roof down across her tail.
                    var tin = M("#8A8F92", 0.45f); var red = M("#7A4433", 0.2f); foreach (var (x, z, t, lean) in new[] { (-7f, 3.6f, 3.3f, 2f), (-7f, -1f, 3.1f, -3f), (-7f, -6f, 2.9f, 5f), (7f, 3.6f, 3.2f, -3f), (7f, -6.6f, 0.9f, 14f) }) { var a = G(x, z, -0.1f); k.Tube(wood, a, a + turn * V(Mathf.Sin(lean * Mathf.Deg2Rad) * t, t, 0), 0.11f, 6); solid(a, 0.24f, 0.24f); }
                    var hi0 = G(-7, 3.9f, 3.25f); var hi1 = G(7, 3.9f, 3.1f); k.Tube(wood, hi0, hi1, 0.10f, 6); k.Tube(wood, G(-7, -1, 3.05f), G(2.2f, -2.2f, 2.9f), 0.09f, 6); k.Tube(wood, G(1.8f, -3.2f, 2.6f), G(7.2f, -6.6f, 0.2f), 0.09f, 6);
                    for (int i = 0; i < 14; i++) { float x0 = -7.2f + i * 1.03f, x1 = x0 + 0.98f; if (i == 4 || i == 9) continue; float sag = i > 8 ? (i - 8) * 0.34f : 0, end = i > 8 ? -7.4f : -5.6f - R(0, 1); var a = G(x0, 4.1f, 3.38f - sag * 0.2f); var b = G(x1, 4.1f, 3.38f - sag * 0.2f); var c = G(x1, end, 3.02f - sag * 1.25f); var d = G(x0, end, 3.02f - sag * 1.25f); var m = i % 3 == 1 ? red : tin; k.Quad(m, a, b, c, d, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); k.Quad(m, d, c, b, a, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); }
                    for (int i = 0; i < 5; i++) { float x = -8.6f - (i % 2) * 0.3f, z = 2.5f - i * 1.5f; var c = G(x, z, 0.52f); var o = turn * V(0, 0, 0.62f); k.Tube(dry, c - o, c + o, 0.58f, 12); solid(c, 1.25f, 1.25f); }
                    k.Tube(wood, G(3, 5.6f, 0.08f), G(6.4f, 6.1f, 0.1f), 0.1f, 6); for (int i = 0; i < 16; i++) Tuft(i % 2 == 0 ? grass : dry, R(-6, 6), R(-7, 5), R(0.4f, 0.8f)); break;
                }
                case 1:
                {
                    // The big parachute, lying where it fell, and its lines back to her roof.
                    var or = M("#E8742A", 0.2f); var wh = M("#F1EEE6", 0.2f); var c = G(-1.5f, -9.5f); const int N = 18; Vector3 On(float q, int i) { float a = i * Mathf.PI * 2 / N, r = 5.4f * q; var p = c + V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r * 0.72f); p.y = h(p.x, p.z) + 0.06f + 0.75f * (1 - q * q) * (0.6f + 0.4f * Mathf.Sin(i * 2.1f)) + (i % 2 == 0 ? 0.10f : 0.02f) * q; return p; }
                    float[] ring = { 0.08f, 0.4f, 0.72f, 1f }; for (int j = 0; j < 3; j++) for (int i = 0; i < N; i++) k.Quad((i / 2 + j) % 2 == 0 ? or : wh, On(ring[j], i), On(ring[j], i + 1), On(ring[j + 1], i + 1), On(ring[j + 1], i), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    var roof = G(0, -0.9f, 2.05f); for (int i = 0; i < N; i += 2) k.Tube(wh, On(1, i), roof, 0.013f, 3, false);
                    foreach (var (x, z, l, y) in new[] { (3.6f, 1.2f, 5.2f, 70f), (-4.4f, 2.4f, 4.4f, 20f), (2.2f, -5.6f, 3.4f, 118f) }) { var a = G(x, z, 0.16f); var d = Quaternion.Euler(0, y, 0) * V(0, 0, l); var b = a + d; b.y = h(b.x, b.z) + 0.14f; k.Tube(M("#5B4634"), a, b, 0.17f, 7, true, 0.09f); for (float u = 0.15f; u < 1; u += 0.17f) k.Tube(M("#48592E"), Vector3.Lerp(a, b, u), Vector3.Lerp(a, b, u) + Quaternion.Euler(0, y + 70, 0) * V(0, 0.35f, 0.9f), 0.05f, 4, false, 0.01f); }
                    for (int i = 0; i < 12; i++) Tuft(M("#5C7A3A"), R(-6, 6), R(-6, 5), R(0.35f, 0.6f)); break;
                }
                case 2:
                {
                    var sand = M("#DCC79B"); foreach (var (x, z, w, t) in new[] { (-1.9f, 0.4f, 1.9f, 0.55f), (2.3f, -0.6f, 2.2f, 0.5f), (0.2f, -5.4f, 2.6f, 0.7f), (0.3f, 3.9f, 1.7f, 0.5f), (-4.6f, -3.6f, 1.6f, 0.3f) }) Mound(sand, x, z, w, t);
                    Crate(-3.4f, -3.0f, 1.0f, "#A77E4B", 12); Crate(-3.5f, -3.1f, 0.7f, "#B98F5A", 40, 0.8f); Crate(-4.9f, -1.2f, 0.9f, "#A77E4B", 63); Crate(-6.2f, 2.2f, 0.8f, "#8E6B42", 28); Crate(3.9f, 3.6f, 0.9f, "#A77E4B", 75);
                    var blue = M("#2E6EA8", 0.3f); foreach (var (x, z) in new[] { (-5.4f, -3.6f), (5.1f, 1.4f) }) { var c = G(x, z, 0.28f); k.Tube(blue, c - V(0.42f, 0, 0), c + V(0.42f, 0.03f, 0.1f), 0.29f, 12); solid(c, 0.9f, 0.6f); }
                    var palm = M("#6F7B3A"); for (int i = 0; i < 6; i++) { var a = G(R(-3, 3), R(-8, 4), 0.06f); var d = Quaternion.Euler(0, R(0, 360), 0) * V(0, 0, 1.5f); k.Quad(palm, a, a + d * 0.5f + V(0, 0.18f, 0) + Vector3.Cross(d, Vector3.up) * 0.16f, a + d, a + d * 0.5f + V(0, 0.18f, 0) - Vector3.Cross(d, Vector3.up) * 0.16f, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); } break;
                }
                case 3:
                {
                    var sand = M(Dirt == null ? "#D9BE86" : "#DDC28C"); foreach (var (x, z, w, t) in new[] { (0.4f, -5.6f, 3.6f, 1.2f), (3.4f, -1.6f, 3.4f, 1.0f), (6.9f, -1.4f, 2.6f, 0.9f), (-2.2f, -3.2f, 2.4f, 0.7f), (0.9f, 2.6f, 2.0f, 0.75f), (-6.2f, -1.6f, 2.2f, 0.35f) }) Mound(sand, x, z, w, t);
                    // What the film crew left: a camera on its legs, a folding chair, two silver boxes.
                    var black = M("#1E2024", 0.4f); var cam = G(-5.2f, 4.6f); foreach (float a in new[] { 20f, 140f, 260f }) k.Tube(gray, cam + Quaternion.Euler(0, a, 0) * V(0, 0, 0.55f), cam + V(0, 1.3f, 0), 0.025f, 5); k.Box(black, cam + V(0, 1.45f, 0), V(0.24f, 0.28f, 0.5f), Yaw + 130); k.Tube(black, cam + V(0, 1.45f, 0), cam + V(0, 1.45f, 0) + Quaternion.Euler(0, Yaw + 130, 0) * V(0, 0, 0.42f), 0.07f, 8); solid(cam, 0.9f, 0.9f);
                    var ch = G(-6.6f, 5.4f); foreach (int e in new[] { -1, 1 }) { k.Tube(wood, ch + V(e * 0.28f, 0, -0.2f), ch + V(e * 0.28f, 0.6f, 0.22f), 0.022f, 4); k.Tube(wood, ch + V(e * 0.28f, 0, 0.2f), ch + V(e * 0.28f, 1.0f, -0.24f), 0.022f, 4); } k.Box(M("#C8372D"), ch + V(0, 0.5f, 0), V(0.56f, 0.03f, 0.42f), 0, 0.5f, true, true); k.Box(M("#C8372D"), ch + V(0, 0.86f, -0.2f), V(0.56f, 0.22f, 0.03f), 0, 0.5f, true, true); solid(ch, 0.7f, 0.7f);
                    foreach (var (x, z, y) in new[] { (-4.0f, 6.2f, 20f), (-3.2f, 5.7f, 65f) }) { var c = G(x, z); k.Block(M("#AEB4BB", 0.6f), c, V(0.8f, 0.4f, 0.5f), y); solid(c, 0.8f, 0.8f); } break;
                }
                case 4:
                {
                    var snow = M("#F1F6FA", 0.25f); foreach (var (x, z, w, t) in new[] { (2.0f, 1.6f, 2.8f, 0.9f), (-2.3f, -1.2f, 2.4f, 0.75f), (0.4f, -6.0f, 3.0f, 0.9f), (0.3f, 5.0f, 2.2f, 0.75f), (7.4f, 0.4f, 2.4f, 0.5f), (-8f, -1, 2.4f, 0.5f) }) Mound(snow, x, z, w, t);
                    // Snow lying along the wing, and nine pairs of skis stood up beside the door.
                    var rest = Rest(h); for (float x = -s.Span + 0.5f; x < s.Span - 1; x += 1.25f) if (Mathf.Abs(x) > 0.9f) { var c = rest.at + rest.turn * V(x + 0.6f, s.WingY + Mathf.Abs(x) * Mathf.Tan(s.Rise * Mathf.Deg2Rad) + 0.20f, s.Z(s.WingD + s.Root * 0.45f)); k.Box(snow, c, V(1.27f, 0.16f + 0.05f * Mathf.Sin(x * 2), s.Root * 0.72f), rest.turn, new Vector2(0.5f, 0.5f), true, true); }
                    string[] hue = { "#C8372D", "#2D6CDF", "#F2C230", "#0F6E66", "#5E3FA8", "#E8742A", "#15171A", "#F06EA9", "#2E7D4F" }; for (int i = 0; i < 9; i++) { var a = G(-5.0f - i * 0.42f, -4.6f + (i % 2) * 0.15f, -0.2f); foreach (float e in new[] { -0.06f, 0.06f }) k.Box(M(hue[i], 0.5f), a + V(e, 1.0f, 0), V(0.08f, 2.0f, 0.03f), Yaw + R(-10, 10), 0.5f, true, true); } solid(G(-6.7f, -4.5f), 3.4f, 0.5f); break;
                }
                case 5:
                {
                    // The long scar she cut, stones pushed up along it, the suitcase and what was in it.
                    var earth = M("#7E3F27"); var rock = M("#A5573A"); for (float z = -9; z > -42; z -= 3) { float w = 0.75f + 0.12f * Mathf.Sin(z); k.Hill(earth, G(-w, z, 0.045f), G(w, z, 0.045f), G(w, z - 3.1f, 0.045f), G(-w, z - 3.1f, 0.045f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up); foreach (int e in new[] { -1, 1 }) Mound(rock, e * (w + 0.35f), z - R(0, 2), R(0.45f, 0.9f), R(0.14f, 0.32f)); }
                    Mound(rock, 0.6f, 5.9f, 2.0f, 0.8f); Mound(rock, -1.4f, 5.4f, 1.3f, 0.5f); var tan = M("#8C5A34", 0.3f); var c = G(-3.4f, 1.6f); k.Block(tan, c, V(0.75f, 0.2f, 0.5f), Yaw + 25); k.Box(tan, c + turn * V(0, 0.42f, -0.36f), V(0.75f, 0.5f, 0.06f), Quaternion.Euler(-18, Yaw + 25, 0), new Vector2(0.5f, 0.5f), true, true); solid(c, 0.9f, 0.9f); for (int i = 0; i < 14; i++) k.Box(M(i % 4 == 0 ? "#E9C7D0" : "#F3EBDC"), G(-3.4f + R(-1.8f, 1.6f), 1.6f + R(-1.8f, 1.8f), 0.03f), V(0.22f, 0.008f, 0.15f), R(0, 180));
                    foreach (var (x, z, t) in new[] { (6.5f, 4.5f, 2.6f), (-7.4f, -3.2f, 1.9f), (8.2f, -6f, 1.5f) }) { var g = M("#5E7F45"); var a = G(x, z, -0.05f); k.Tube(g, a, a + V(0, t, 0), 0.20f, 9); k.Dome(g, a + V(0, t, 0), 0.20f, 0.16f, 9, 2); foreach (int e in new[] { -1, 1 }) { var j = a + V(0, t * (0.45f + e * 0.08f), 0); k.Tube(g, j, j + V(e * 0.5f, 0.05f, 0), 0.12f, 7); k.Tube(g, j + V(e * 0.5f, 0, 0), j + V(e * 0.5f, t * 0.35f, 0), 0.12f, 7); } solid(a, 0.5f, 0.5f); } break;
                }
                case 6:
                {
                    // What the band left: amplifiers, a drum, a guitar case, a circle of stones with the ash still in it.
                    var black = M("#17181A", 0.25f); var cloth = M("#6B6255"); foreach (var (x, z, y, w) in new[] { (-6.2f, 4.2f, 30f, 0.8f), (-7.2f, 3.4f, 48f, 0.7f) }) { var c = G(x, z); k.Block(black, c, V(w, 0.9f, 0.4f), Yaw + y); k.Box(cloth, c + Quaternion.Euler(0, Yaw + y, 0) * V(0, 0.42f, 0.2f), V(w * 0.86f, 0.64f, 0.03f), Yaw + y); solid(c, 0.8f, 0.8f); }
                    var d = G(-8.6f, 5.2f, 0.42f); var o = turn * V(0.2f, 0, 0.1f); k.Tube(M("#B3261E", 0.5f), d - o, d + o, 0.42f, 18); k.Tube(M("#F2E6C8"), d + o, d + o * 1.04f, 0.40f, 18); solid(d, 0.9f, 0.9f);
                    var g = G(3.2f, -3.2f, 0.07f); k.Box(black, g, V(0.42f, 0.14f, 1.1f), Yaw + 20); k.Box(M("#C9A227", 0.6f), g + V(0, 0.075f, 0), V(0.10f, 0.012f, 0.9f), Yaw + 20);
                    var fire = G(-10.6f, 1.6f); for (int i = 0; i < 9; i++) k.Dome(gray, fire + Quaternion.Euler(0, i * 40, 0) * V(0, -0.05f, 0.75f), 0.2f, 0.2f, 7, 2); k.Disc(M("#2B2826"), fire + V(0, 0.04f, 0), 0.6f, 12); for (int i = 0; i < 3; i++) k.Tube(M("#3A2E26"), fire + Quaternion.Euler(0, i * 60, 0) * V(0, 0.08f, -0.5f), fire + Quaternion.Euler(0, i * 60, 0) * V(0, 0.16f, 0.5f), 0.06f, 5); solid(fire, 1.7f, 1.7f);
                    for (int i = 0; i < 46; i++) Tuft(i % 3 == 0 ? grass : dry, R(-13, 13), R(tail - 1, s.NoseD + 2), R(0.5f, 1.0f)); break;
                }
                case 7:
                {
                    // The fire school's ground: a scorched pan of gravel, drums, a rack of helmets, hoses, cones.
                    var pan = M("#4A4642"); var c0 = G(0, -1); for (int i = 0; i < 20; i++) { float a = i * 18 * Mathf.Deg2Rad, b = a + 18 * Mathf.Deg2Rad; Vector3 E(float t, float q) => G(Mathf.Cos(t) * 13 * q, -1 + Mathf.Sin(t) * 24 * q, 0.05f); k.Tri(pan, E(b, 1), E(a, 1), c0 + V(0, 0.05f, 0), Vector2.zero, Vector2.right, Vector2.up); k.Tri(pan, c0 + V(0, 0.05f, 0), E(a, 1), E(b, 1), Vector2.zero, Vector2.right, Vector2.up); }
                    var red = M("#C8372D", 0.4f); foreach (var (x, z) in new[] { (-10f, 9f), (-10.9f, 8.6f), (-10.3f, 7.8f), (9.6f, -12f), (10.4f, -11.4f) }) { var c = G(x, z); k.Cyl(x < 0 ? M("#2E6EA8", 0.3f) : red, c, 0.3f, 0.88f, 14); solid(c, 0.62f, 0.62f); }
                    var or = M("#F0641E", 0.3f); foreach (var (x, z) in new[] { (-6f, 20f), (-2f, 21.5f), (3f, 21f), (7f, 18f), (12f, 6f), (-12.5f, -4f) }) { var c = G(x, z); k.Box(or, c + V(0, 0.03f, 0), V(0.42f, 0.05f, 0.42f)); k.Cyl(or, c, 0.16f, 0.72f, 10, true, 0.5f, 0.03f); k.Cyl(M("#F5F3EC"), c + V(0, 0.32f, 0), 0.102f, 0.16f, 10, false, 0.5f, 0.075f); }
                    var hose = M("#D8C25A"); Vector3 was = G(-9.6f, 6.5f, 0.07f); for (int i = 1; i < 22; i++) { var p = G(-9.6f + i * 0.28f + Mathf.Sin(i * 0.8f) * 0.8f, 6.5f - i * 0.35f, 0.07f); k.Tube(hose, was, p, 0.05f, 5, false); was = p; }
                    var rack = G(-13f, 3f); foreach (float e in new[] { -1.4f, 1.4f }) k.Tube(gray, rack + turn * V(0, 0, e), rack + turn * V(0, 1.5f, e), 0.05f, 6); k.Tube(gray, rack + turn * V(0, 1.45f, -1.4f), rack + turn * V(0, 1.45f, 1.4f), 0.05f, 6); for (int i = 0; i < 5; i++) { var c = rack + turn * V(0, 1.5f, -1.1f + i * 0.55f); k.Dome(i == 3 ? M("#F2C230", 0.5f) : red, c, 0.16f, 0.17f, 10, 3); k.Disc(red, c + V(0, 0.005f, 0), 0.21f, 12); } solid(rack, 0.5f, 3.0f); break;
                }
                case 8:
                {
                    // The lawn gave up: long grass, roses gone wild round the nose, a stone cupid, a bench facing the other way.
                    var stone = M("#C9C5BA", 0.2f); var leaf = M("#3E6B35"); var rose = M("#D23B68"); for (int i = 0; i < 9; i++) { float x = R(-2.6f, 2.6f), z = s.NoseD + R(-0.8f, 1.0f); var c = G(x, z, -0.1f); float w = R(0.45f, 0.8f); k.Dome(leaf, c, w, w * 1.1f, 8, 3); for (int j = 0; j < 5; j++) k.Dome(rose, c + Quaternion.Euler(0, R(0, 360), 0) * V(0, w * R(0.6f, 1.0f), w * R(0.2f, 0.7f)), 0.09f, 0.09f, 6, 2); }
                    var b = G(-5.6f, 4.6f); var qb = Quaternion.Euler(0, Yaw - 70, 0); k.Box(stone, b + V(0, 0.45f, 0), V(1.7f, 0.1f, 0.5f), Yaw - 70); foreach (int e in new[] { -1, 1 }) k.Box(stone, b + qb * V(e * 0.65f, 0.2f, 0), V(0.14f, 0.42f, 0.44f), Yaw - 70); solid(b, 1.5f, 1.5f);
                    var u = G(-6.4f, -2.6f); k.Block(stone, u, V(0.7f, 0.9f, 0.7f), Yaw); k.Cyl(stone, u + V(0, 0.9f, 0), 0.16f, 0.55f, 10, true, 0.5f, 0.12f); k.Dome(stone, u + V(0, 1.42f, 0), 0.14f, 0.26f, 10, 4); foreach (int e in new[] { -1, 1 }) k.Tri(stone, u + V(0, 1.2f, 0), u + turn * V(e * 0.45f, 1.75f, -0.2f), u + turn * V(e * 0.12f, 1.05f, -0.15f), Vector2.zero, Vector2.up, Vector2.right); foreach (int e in new[] { -1, 1 }) k.Tri(stone, u + turn * V(e * 0.12f, 1.05f, -0.15f), u + turn * V(e * 0.45f, 1.75f, -0.2f), u + V(0, 1.2f, 0), Vector2.zero, Vector2.up, Vector2.right); solid(u, 0.75f, 0.75f);
                    for (int i = 0; i < 34; i++) Tuft(i % 3 == 0 ? dry : grass, R(-6, 6), R(tail, s.NoseD), R(0.4f, 0.8f)); break;
                }
                default:
                {
                    // Posts with yellow tape strung between them, a board from the marshals, moss, wheels gone flat.
                    var tape = M("#F2C230", 0.3f); var ink = M("#15171A"); float a = s.Span + 1.6f, z0 = tail - 1.5f, z1 = s.NoseD + 1.8f; var ring = new[] { V(-a, 0, z1), V(-a * 0.33f, 0, z1), V(a * 0.33f, 0, z1), V(a, 0, z1), V(a, 0, (z0 + z1) / 2), V(a, 0, z0), V(a * 0.33f, 0, z0), V(-a * 0.33f, 0, z0), V(-a, 0, z0), V(-a, 0, (z0 + z1) / 2) };
                    for (int i = 0; i < ring.Length; i++)
                    {
                        var p = G(ring[i].x, ring[i].z); k.Cyl(or2, p, 0.05f, 1.15f, 6); solid(p, 0.16f, 0.16f); var n = ring[(i + 1) % ring.Length]; if (i == 0 || i == 8) continue; var to = G(n.x, n.z); bool down = i == 4; int bits = 6; Vector3 At2(float t) { var q = Vector3.Lerp(p, to, t); q.y = h(q.x, q.z) + (down ? Mathf.Lerp(1.02f, 0.05f, t * 2) : 1.02f - 0.30f * Mathf.Sin(t * Mathf.PI)); if (q.y < h(q.x, q.z) + 0.05f) q.y = h(q.x, q.z) + 0.05f; return q; }
                        for (int j = 0; j < bits; j++) { var q0 = At2(j / (float)bits); var q1 = At2((j + 1f) / bits); var up = V(0, 0.09f, 0); var m = j % 2 == 0 ? tape : ink; k.Quad(m, q0, q0 + up, q1 + up, q1, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, q1, q1 + up, q0 + up, q0, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                    }
                    var sign = G(-a * 0.66f, z1 + 0.4f); foreach (float e in new[] { -0.5f, 0.5f }) k.Tube(gray, sign + turn * V(e, -0.1f, 0), sign + turn * V(e, 1.5f, 0), 0.04f, 6); k.Box(M("#F4F5F7"), sign + V(0, 1.2f, 0), V(1.3f, 0.8f, 0.04f), Yaw, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(M("#B3261E"), sign + turn * V(0, 1.42f, e * 0.025f), V(1.16f, 0.2f, 0.01f), Yaw, 0.5f, true, true); for (int i = 0; i < 3; i++) k.Box(ink, sign + turn * V(-0.08f * i * 0.5f, 1.2f - i * 0.12f, e * 0.025f), V(1.0f - i * 0.16f, 0.045f, 0.01f), Yaw, 0.5f, true, true); } solid(sign, 1.2f, 0.3f);
                    for (int i = 0; i < 40; i++) Tuft(i % 3 == 0 ? dry : grass, R(-a, a), R(z0, z1), R(0.35f, 0.8f)); break;
                }
            }
        }
        static Material or2 => Shapes.Mat(Shapes.Hex("#F0641E"), 0.2f);

        /// What came out of her while the crew works: behind her tail in the yard. Each pile goes when its part is done.
        public void Works(Kit k, int done, Action<Vector3, float, float> solid, Vector3 at, float yaw)
        {
            var s = Spec; var q = Quaternion.Euler(0, yaw, 0); Material M(string hex, float shine = 0.3f) => Shapes.Mat(Shapes.Hex(hex), shine); float b = s.Z(s.Length) - 2.2f; Vector3 G(float x, float z, float up = 0) => at + q * V(x, up, b + z); var steel = M("#5A6068", 0.5f); var U = Mathf.Clamp(s.U, 0.45f, 1);
            if ((done & Mend.Power) == 0)
            {
                // Her engine on a stand, with its pipes bare.
                var c = G(-2.6f, -0.6f, 0.95f); var o = q * V(0, 0, 0.75f); k.Tube(M("#8E8478", 0.6f), c - o, c + o * 0.5f, 0.34f, 14); k.Tube(M("#A9AFB6", 0.7f), c + o * 0.5f, c + o, 0.42f, 14, true, 0.30f); for (int i = 0; i < 6; i++) { var a = Quaternion.AngleAxis(i * 60, q * Vector3.forward) * (q * V(0.36f, 0, 0)); k.Tube(M(i % 2 == 0 ? "#B87333" : "#2A2F35", 0.6f), c + a - o * 0.9f, c + a * 1.05f + o * 0.4f, 0.03f, 5); }
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Tube(M("#E8742A"), G(-2.6f + e * 0.5f, -0.6f + f * 0.6f), G(-2.6f + e * 0.25f, -0.6f + f * 0.5f, 0.72f), 0.045f, 5); solid(G(-2.6f, -0.6f), 1.2f, 1.7f);
            }
            if ((done & Mend.Cabin) == 0)
            {
                foreach (int i in new[] { 0, 1, 2 }) { var c = G(-0.7f + i * 0.72f, -0.4f); var m = M(i == 1 ? "#7A4A33" : "#8E5A3E"); k.Block(m, c + V(0, 0.18f, 0), V(0.56f, 0.28f, 0.56f), yaw + 180); k.Box(m, c + q * V(0, 0.75f, 0.26f), V(0.54f, 0.72f, 0.14f), yaw); foreach (int e in new[] { -1, 1 }) k.Box(steel, c + q * V(e * 0.2f, 0.09f, 0), V(0.05f, 0.2f, 0.5f), yaw); } solid(G(0.02f, -0.35f), 2.1f, 0.75f);
            }
            if ((done & Mend.Glass) == 0)
            {
                var a = G(2.2f, -0.6f); foreach (int e in new[] { -1, 1 }) { k.Tube(M("#B98F5A"), a + q * V(e * 0.6f, 0, -0.3f), a + q * V(e * 0.6f, 1.2f, 0.12f), 0.04f, 4); k.Tube(M("#B98F5A"), a + q * V(e * 0.6f, 0, 0.45f), a + q * V(e * 0.6f, 1.2f, 0.12f), 0.04f, 4); } for (int i = 0; i < 3; i++) k.Box(M("#A9CBE0", 0.95f), a + q * V(-0.32f + i * 0.32f, 0.62f, -0.12f - i * 0.02f), V(0.5f, 0.8f, 0.02f), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(18, 0, 0), new Vector2(0.5f, 0.5f), true, true); solid(a, 1.4f, 0.8f);
            }
            if ((done & Mend.Coat) == 0) { string[] hue = { Paint.Body, Paint.Tail, Paint.Stripe }; for (int i = 0; i < 3; i++) { var c = G(-2.4f + i * 0.4f, -2.4f); k.Cyl(M("#C3C8CE", 0.7f), c, 0.15f, 0.34f, 12); k.Disc(M(hue[i], 0.8f), c + V(0, 0.345f, 0), 0.13f, 12); } solid(G(-2.0f, -2.4f), 1.2f, 0.35f); }
            if ((done & Mend.Metal) == 0) { var c = G(0.7f, -2.4f); foreach (int e in new[] { -1, 1 }) { k.Box(M("#B98F5A"), c + q * V(e * 0.6f, 0.76f, 0), V(0.1f, 0.1f, 0.95f), yaw); foreach (int f in new[] { -1, 1 }) foreach (int g in new[] { -1, 1 }) k.Tube(M("#B98F5A"), c + q * V(e * 0.6f + g * 0.2f, 0, f * 0.38f), c + q * V(e * 0.6f, 0.76f, f * 0.36f), 0.035f, 4); } for (int i = 0; i < 4; i++) k.Box(M(i == 2 ? "#9BA56F" : "#B7BCC1", 0.6f), c + V(0, 0.83f + i * 0.04f, 0), V(1.7f - i * 0.1f, 0.03f, 1.0f), yaw + i * 4); solid(c, 1.75f, 1.1f); }
            // The red box on wheels stays till the last bolt.
            var t = G(2.6f, -2.3f); k.Block(M("#C8372D", 0.6f), t + V(0, 0.1f, 0), V(0.8f, 0.85f, 0.45f), yaw); for (int i = 0; i < 4; i++) k.Box(steel, t + q * V(0, 0.28f + i * 0.18f, -0.23f), V(0.7f, 0.02f, 0.02f), yaw, 0.5f, true, true); solid(t, 0.8f, 0.5f);
        }
    }
}
