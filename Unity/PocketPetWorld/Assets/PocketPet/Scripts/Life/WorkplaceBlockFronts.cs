using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The five fronts of the Buried Block, seen from the street: each wall is a meter thick, with real windows into the
    /// ground floor and rooms nobody can reach above. Their tops run up into the rock.
    public partial class Workplace
    {
        /// The bank clock's hands: they go the wrong way.
        public Transform ClockBig { get; private set; }
        public Transform ClockSmall { get; private set; }
        /// The bulbs round the picture house's sign, in three sets that take turns.
        readonly GameObject[] chase = new GameObject[3];
        float chaseAt, clockAt;

        /// Things on the fronts that move: the bulbs and the clock.
        public void FrontTick(float dt)
        {
            chaseAt += dt * 5; int on = (int)chaseAt % 3; for (int i = 0; i < 3; i++) if (chase[i] != null && chase[i].activeSelf != (i != on)) chase[i].SetActive(i != on);
            if (ClockBig == null) return; clockAt += dt * 6; ClockBig.localRotation = Quaternion.Euler(0, 0, clockAt); ClockSmall.localRotation = Quaternion.Euler(0, 0, clockAt / 12 + 70);
        }

        static Vector4 Hole(float a, float b, float y0, float y1) => new Vector4(a, b, y0, y1);

        /// The wall you pass through: thick outside, and the room's own finish on the inner face.
        void HouseWall(Kit k, BlockHouse h, Material m, float y1, List<Vector4> holes, Material inner, Material trim, float inH)
        {
            FrontBand(k, m, h.F, h.F.X0, h.F.X1, 0, y1, 0.9f, holes); FrontBand(k, inner, h.F, h.F.X0, h.F.X1, 0, inH, 0.1f, holes, -0.9f);
            foreach (var q in holes) { if (q.z < 0.1f) continue; FB(k, trim, h.F, (q.x + q.y) / 2, q.z + 0.02f, -0.99f, q.y - q.x + 0.2f, 0.05f, 0.24f); }
        }

        /// A big ground floor window: frame, bars and clear glass you can see the room through.
        void ShopWindow(Kit k, BlockSide f, Material frame, float a, float b, float y0, float y1, int across, float o = -0.3f)
        {
            float m = (a + b) / 2, c = (y0 + y1) / 2; foreach (var u in new[] { a + 0.04f, b - 0.04f }) FB(k, frame, f, u, c, o, 0.08f, y1 - y0, 0.12f); foreach (var y in new[] { y0 + 0.05f, y1 - 0.04f }) FB(k, frame, f, m, y, o, b - a, 0.1f, 0.12f);
            for (int i = 1; i < across; i++) FB(k, frame, f, Mathf.Lerp(a, b, i / (float)across), c, o, 0.05f, y1 - y0, 0.08f); FB(k, Town.Fit.HouseGlass, f, m, c, o, b - a - 0.1f, y1 - y0 - 0.1f, 0.012f);
        }

        /// A window upstairs. look: 0 dark, 1 lit behind a curtain, 2 boarded, 3 full of rock.
        void UpWindow(Kit k, BlockSide f, Material frame, Material sill, float u, float y, float w, float h, int look)
        {
            var dark = Shapes.Mat(Shapes.Hex("#12161B"), 0.85f); var glow = Shapes.Glow(Shapes.Hex("#E7B565")); var cloth = Shapes.Mat(Shapes.Hex("#A8793F"), 0.1f); var board = Surf.Get("planks", "#7B6248", 1);
            float c = y + h / 2; FB(k, look == 1 ? glow : dark, f, u, c, -0.2f, w, h, 0.02f);
            if (look == 1) foreach (var s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) FB(k, cloth, f, u + s * (w / 2 - 0.06f - i * 0.1f), c, -0.17f + i % 2 * 0.02f, 0.1f, h, 0.03f);
            if (look == 2) for (int i = 0; i < 4; i++) k.Box(board, F(f, u, y + (i + 0.5f) * h / 4, 0.03f), V(w + 0.24f, 0.17f, 0.04f), Quaternion.Euler(0, 0, (i * 37 % 9 - 4) * 2), Vector2.one, true, true);
            if (look == 3) for (int i = 0; i < 5; i++) Rock(k, Surf.Get("dirt", "#6E5A44", 1), F(f, u + (i % 3 - 1) * w * 0.28f, y + 0.14f + i * h * 0.17f, -0.12f), 0.24f, i * 7 + (int)u);
            foreach (var s in new[] { -1, 1 }) FB(k, frame, f, u + s * (w / 2 - 0.03f), c, -0.12f, 0.07f, h, 0.1f); foreach (var q in new[] { y + 0.03f, c, y + h - 0.03f }) FB(k, frame, f, u, q, -0.12f, w, 0.06f, 0.1f); if (look < 2) FB(k, frame, f, u, c, -0.13f, 0.035f, h, 0.05f);
            FB(k, sill, f, u, y - 0.06f, 0.06f, w + 0.24f, 0.12f, 0.24f); FB(k, sill, f, u, y + h + 0.1f, 0.03f, w + 0.24f, 0.2f, 0.14f);
        }

        /// The two leaves of a front door, on their hinges, and the frame round them. They open by themselves.
        void HouseDoors(Kit k, BlockHouse h, Material frame, Material pull, float top, float solid)
        {
            var f = h.F; const float o = -0.45f; foreach (var s in new[] { -1, 1 }) FB(k, frame, f, h.DoorX + s * 1.03f, top / 2, o, 0.08f, top, 0.24f); FB(k, frame, f, h.DoorX, top - 0.06f, o, 2, 0.12f, 0.24f);
            foreach (var s in new[] { -1, 1 })
            {
                var d = new Kit(); float hh = top - 0.14f; void B(Material m, float x, float y, float w, float hy, float t) => d.Box(m, V(-s * x, y, 0), V(w, hy, t), 0, 0.5f, true, true);
                B(frame, 0.05f, hh / 2, 0.1f, hh, 0.05f); B(frame, 0.93f, hh / 2, 0.1f, hh, 0.05f); B(frame, 0.49f, hh - 0.06f, 0.8f, 0.12f, 0.05f); B(frame, 0.49f, solid / 2, 0.8f, solid, 0.05f); B(Town.Fit.HouseGlass, 0.49f, (solid + hh - 0.1f) / 2, 0.8f, hh - 0.1f - solid, 0.012f); foreach (var z in new[] { -0.06f, 0.06f }) { d.Tube(pull, V(-s * 0.86f, 0.85f, z), V(-s * 0.86f, 1.35f, z), 0.016f, 8); foreach (var y in new[] { 0.9f, 1.3f }) d.Tube(pull, V(-s * 0.86f, y, 0), V(-s * 0.86f, y, z), 0.012f, 6); }
                var t2 = new GameObject(s < 0 ? "Door left" : "Door right").transform; t2.SetParent(root, false); t2.position = F(f, h.DoorX + s * 0.98f, 0, o); var g = d.Build(t2, "Leaf", false); g.transform.localPosition = Vector3.zero; if (s < 0) h.Left = t2; else h.Right = t2;
            }
        }

        /// Blinds behind the ground floor windows: down until there's something to see.
        void HouseBlinds(BlockHouse h, Material m, float top, float bottom, params (float a, float b)[] windows)
        {
            var k = new Kit(); foreach (var (a, b) in windows) { int n = Mathf.RoundToInt((top - bottom) / 0.12f); for (int i = 0; i < n; i++) k.Box(m, V((a + b) / 2 - h.DoorX, -(i + 0.5f) * (top - bottom) / n, 0), V(b - a, (top - bottom) / n * 1.02f, 0.02f), Quaternion.Euler(12, 0, 0), Vector2.one * 0.5f, true, true); }
            h.Blind = new GameObject("Blinds").transform; h.Blind.SetParent(root, false); h.Blind.position = F(h.F, h.DoorX, top, -0.62f); var g = k.Build(h.Blind, "Slats", false); g.transform.localPosition = Vector3.zero;
        }

        /// The rough bit of rock and old brick between two buildings.
        void Between(Kit k, bool north, float a, float b)
        {
            var f = new BlockSide { X0 = a, X1 = b, Z = north ? StreetN : StreetS, S = north ? -1 : 1 }; var rock = Surf.Get("dirt", "#6E6254", 0.35f); FB(k, rock, f, (a + b) / 2, 6.5f, -0.35f, b - a, 13, 0.5f); for (int i = 0; i < (b - a) * 3; i++) Rock(k, i % 3 == 0 ? Surf.Get("dirt", "#6E5A44", 1) : rock, F(f, a + 0.3f + (i * 0.618f % 1) * (b - a - 0.6f), 0.15f + i % 4 * 0.9f, -0.16f), 0.34f, i * 13 + (int)a);
        }

        IEnumerator Built(Kit k, string name) { var b = k.BuildSteps(root, name, true, true); while (b.MoveNext()) yield return null; }

        // ---------- The Hollow Hotel ----------

        IEnumerator HotelFront()
        {
            var h = House("hotel"); var f = h.F; var stone = Surf.Get("ashlar", "#B7A88C", 1); var brick = Surf.Get("brick", "#A9805A", 1); var trim = Surf.Get("stucco", "#CDBF9F", 1); var wood = Look.Wood("#3E261A", 1); var brass = Shapes.Mat(Shapes.Hex("#C49A4A"), 0.85f); var maroon = Shapes.Mat(Shapes.Hex("#6B1F2A"), 0.25f); var bulb = Shapes.Glow(Shapes.Hex("#FFE2A6")); var k = new Kit();
            var holes = new List<Vector4> { Hole(6.2f, 9.6f, 0.7f, 3.1f), Hole(10.6f, 14, 0.7f, 3.1f), Hole(16, 18, 0, 2.6f), Hole(20, 23.4f, 0.7f, 3.1f), Hole(24.4f, 27.8f, 0.7f, 3.1f) };
            HouseWall(k, h, stone, 4.4f, holes, Look.Paint("#C7A67C"), wood, 4.4f); FB(k, brick, f, 17, 8.8f, -0.55f, 24, 8.8f, 0.3f); yield return null;
            for (int i = 0; i < 9; i++) { float u = 5 + i * 3; if (i > 0 && i < 8) FB(k, brick, f, u, 8.8f, -0.2f, 1.46f, 8.8f, 0.4f); else FB(k, brick, f, i == 0 ? 5.37f : 28.63f, 8.8f, -0.2f, 0.74f, 8.8f, 0.4f); }
            foreach (var y in new[] { 4.55f, 7.5f, 10.8f }) FB(k, brick, f, 17, y, -0.2f, 24, y > 10 ? 1.6f : y > 5 ? 0.9f : 0.5f, 0.38f); yield return null;
            int[] look = { 1, 0, 1, 2, 0, 1, 0, 0, 1, 0, 3, 1, 0, 2, 3, 3 }; for (int r = 0; r < 2; r++) for (int i = 0; i < 8; i++) UpWindow(k, f, trim, trim, 6.5f + i * 3, 4.95f + r * 3.1f, 1.5f, 1.95f, look[(r * 8 + i) % 16]); yield return null;
            foreach (var q in holes) if (q.z > 0.1f) { ShopWindow(k, f, wood, q.x, q.y, q.z, q.w, 3); FB(k, trim, f, (q.x + q.y) / 2, q.z - 0.08f, 0.06f, 3.7f, 0.16f, 0.24f); FB(k, trim, f, (q.x + q.y) / 2, 3.32f, 0.02f, 0.4f, 0.44f, 0.12f); }
            FB(k, trim, f, 17, 4.28f, 0.12f, 24.2f, 0.3f, 0.34f); FB(k, trim, f, 17, 4.06f, 0.05f, 24.1f, 0.14f, 0.2f); for (int i = 0; i < 9; i++) { float u = 5.35f + i * 2.92f; if (Mathf.Abs(u - 17) > 1.3f) FB(k, trim, f, u, 2.0f, 0.05f, 0.5f, 4, 0.12f); }
            // The canopy, with a carpet under it that never saw rain.
            FB(k, maroon, f, 17, 3.35f, 1.15f, 4.6f, 0.5f, 2.3f); foreach (var y in new[] { 3.6f, 3.1f }) FB(k, brass, f, 17, y, 1.15f, 4.7f, 0.05f, 2.4f); for (int i = 0; i < 6; i++) for (int j = 0; j < 3; j++) { k.Cyl(brass, F(f, 15.2f + i * 0.72f, 3.06f, 0.45f + j * 0.75f), 0.06f, 0.03f, 10); k.Dome(bulb, F(f, 15.2f + i * 0.72f, 3.06f, 0.45f + j * 0.75f), 0.045f, -0.07f, 10, 4); }
            foreach (var u in new[] { 14.9f, 19.1f }) { k.Tube(brass, F(f, u, 3.6f, 2.1f), F(f, u, 5.2f, 0), 0.025f, 6); FB(k, Surf.Get("carpet", "#7A1F2A", 1), f, 17, 0.02f, 1.2f, 2.2f, 0.016f, 2.4f); }
            Sign(F(f, 17, 3.35f, 2.33f), f.Yaw, "THE HOLLOW HOTEL", "#6B1F2A", 4.2f, 0.4f); yield return null;
            HouseDoors(k, h, wood, brass, 2.6f, 0.75f); HouseBlinds(h, Shapes.Mat(Shapes.Hex("#B9A27A"), 0.2f), 3.1f, 0.7f, (6.2f, 9.6f), (10.6f, 14), (20, 23.4f), (24.4f, 27.8f));
            // The blade sign, neon on both faces.
            float bx = 21.95f; k.Box(maroon, F(f, bx, 6.9f, 0.75f), V(0.22f, 4.4f, 0.96f), 0, 0.5f, true, true); foreach (var y in new[] { 4.68f, 9.12f }) k.Box(brass, F(f, bx, y, 0.75f), V(0.28f, 0.08f, 1.04f), 0, 0.5f, true, true); foreach (var y in new[] { 5.2f, 8.6f }) k.Tube(brass, F(f, bx, y, 0), F(f, bx, y, 0.3f), 0.04f, 8);
            var pink = Shapes.Glow(Shapes.Hex("#FF6A5A")); for (int i = 0; i < 5; i++) { string c = "HOTEL"[i].ToString(); float y = 8.28f - i * 0.84f; Neon(k, pink, F(f, bx - 0.14f, y, 0.5f), Vector3.forward * f.S, Vector3.up, c, 0.66f, 0.022f); Neon(k, pink, F(f, bx + 0.14f, y, 1.0f), Vector3.back * f.S, Vector3.up, c, 0.66f, 0.022f); }
            Between(k, true, 0, 5); Between(k, true, 29, 31); var b = Built(k, "Hotel front"); while (b.MoveNext()) yield return null;
            UnderLamp(17, 2.75f, 38.7f, "#FFDDA0", 7, 4); UnderLamp(21.9f, 6.6f, 37.6f, "#FF7A66", 8, 4.5f);
        }

        // ---------- The Lantern ----------

        IEnumerator MovieFront()
        {
            var h = House("movie"); var f = h.F; var cream = Surf.Get("stucco", "#D8BE93", 1); var teal = Look.Tile("#1F6A6C", "#123F41", 0.6f); var gold = Shapes.Mat(Shapes.Hex("#CDA24B"), 0.8f); var dark = Shapes.Mat(Shapes.Hex("#26191A"), 0.4f); var red = Shapes.Mat(Shapes.Hex("#8E2A2A"), 0.35f); var white = Shapes.Glow(Shapes.Hex("#F4ECD6")); var k = new Kit();
            var holes = new List<Vector4> { Hole(33.4f, 36.6f, 0.9f, 2.7f), Hole(39, 41, 0, 2.5f), Hole(43.4f, 46.6f, 0.9f, 2.7f) };
            HouseWall(k, h, teal, 3.8f, holes, Look.Paint("#A8503C"), gold, 3.8f); FB(k, cream, f, 40, 8.4f, -0.45f, 18, 9.2f, 0.9f); foreach (var q in holes) if (q.z > 0.1f) ShopWindow(k, f, gold, q.x, q.y, q.z, q.w, 2); yield return null;
            // Fluted piers going up, stepped toward the middle.
            for (int i = 0; i < 13; i++) { float u = 32.2f + i * 1.3f, d = Mathf.Abs(i - 6); if (d < 1) continue; float r = 0.42f - d * 0.03f; FB(k, cream, f, u, 8.6f, r / 2, 0.62f, 7.4f, r); for (int j = -1; j <= 1; j++) FB(k, gold, f, u + j * 0.17f, 8.6f, r + 0.01f, 0.04f, 7.2f, 0.03f); }
            // Glass cases with posters for pictures nobody has heard of.
            foreach (var (u, t, c) in new[] { (32.2f, "THE SKY", "#3F6E8C"), (37.7f, "UP THERE", "#B5452F"), (42.3f, "SUNRISE", "#D9A441"), (47.8f, "RAIN", "#5C7A4B") })
            {
                FB(k, gold, f, u, 1.75f, 0.03f, 1.16f, 1.72f, 0.07f); FB(k, Shapes.Mat(Shapes.Hex(c), 0.3f), f, u, 1.75f, 0.075f, 1.02f, 1.56f, 0.03f); var pale = Shapes.Mat(Shapes.Hex("#EFE3C4"), 0.3f); k.Tube(pale, F(f, u, 1.95f, 0.088f), F(f, u, 1.95f, 0.096f), 0.28f, 24); FB(k, Shapes.Mat(Shapes.Hex("#20262B"), 0.3f), f, u, 1.55f, 0.095f, 1.02f, 0.34f, 0.012f); for (int j = 0; j < 5; j++) FB(k, Shapes.Mat(Shapes.Hex("#20262B"), 0.3f), f, u - 0.4f + j * 0.2f, 1.74f + (j * 7 % 3) * 0.05f, 0.095f, 0.14f, 0.2f + (j * 5 % 4) * 0.07f, 0.012f); Sign(F(f, u, 1.16f, 0.112f), f.Yaw, t, c, 0.9f, 0.2f);
            }
            yield return null;
            // The marquee: a wedge over the sidewalk, bulbs all round the edge.
            FB(k, red, f, 40, 4.35f, 1.1f, 9.4f, 1.3f, 2.2f); foreach (var y in new[] { 3.66f, 5.04f }) FB(k, gold, f, 40, y, 1.12f, 9.6f, 0.1f, 2.36f); FB(k, white, f, 40, 4.35f, 2.215f, 8.6f, 0.86f, 0.03f); Neon(k, dark, F(f, 38.35f, 4.36f, 2.235f), Along(f), Vector3.up, "THE SKY", 0.34f, 0.022f, 0.74f); Neon(k, dark, F(f, 37.25f, 3.99f, 2.235f), Along(f), Vector3.up, "ONE DAY ONLY SINCE 1995", 0.22f, 0.013f, 0.72f);
            for (int i = 0; i < 12; i++) for (int j = 0; j < 3; j++) k.Dome(Shapes.Glow(Shapes.Hex("#FFE2A6")), F(f, 35.9f + i * 0.745f, 3.61f, 0.4f + j * 0.72f), 0.05f, -0.07f, 8, 3);
            for (int s = 0; s < 3; s++)
            {
                var c = new Kit(); var bulb = Shapes.Glow(Shapes.Hex("#FFD27A")); int n = 0; void At(Vector3 p, float o) { if (n++ % 3 != s) return; c.Dome(bulb, p, 0.05f, o, 8, 3); }
                for (float u = 35.3f; u < 44.75f; u += 0.24f) At(F(f, u, 5.09f, 2.24f), 0.09f); for (float u = 44.7f; u > 35.25f; u -= 0.24f) At(F(f, u, 3.61f, 2.24f), -0.08f); chase[s] = c.Build(root, "Bulbs " + s, false);
            }
            // LANTERN, one letter over another, up a fin that goes into the rock.
            FB(k, red, f, 40, 8.0f, 0.5f, 1.3f, 5.8f, 1.0f); foreach (var u in new[] { 39.32f, 40.68f }) FB(k, gold, f, u, 8.0f, 0.5f, 0.07f, 5.8f, 1.06f); var neon = Shapes.Glow(Shapes.Hex("#FFC24A")); for (int i = 0; i < 7; i++) Neon(k, neon, F(f, 39.84f, 9.95f - i * 0.72f, 1.04f), Along(f), Vector3.up, "LANTERN"[i].ToString(), 0.58f, 0.024f); yield return null;
            HouseDoors(k, h, gold, dark, 2.5f, 0.5f); HouseBlinds(h, Shapes.Mat(Shapes.Hex("#7A2A2A"), 0.2f), 2.7f, 0.9f, (33.4f, 36.6f), (43.4f, 46.6f)); Between(k, true, 49, 50); var b = Built(k, "Picture house front"); while (b.MoveNext()) yield return null;
            UnderLamp(37.5f, 3.2f, 38.6f, "#FFE0A0", 7, 4); UnderLamp(42.5f, 3.2f, 38.6f, "#FFE0A0", 7, 4); UnderLamp(40, 7.6f, 36.6f, "#FFB347", 9, 6);
        }

        // ---------- First Underground Bank ----------

        IEnumerator BankFront()
        {
            var h = House("bank"); var f = h.F; var lime = Surf.Get("ashlar", "#CBC1AA", 1); var smooth = Surf.Get("stucco", "#D6CCB4", 1); var green = Shapes.Mat(Shapes.Hex("#2C4A40"), 0.5f); var brass = Shapes.Mat(Shapes.Hex("#B08D45"), 0.8f); var ink = Shapes.Mat(Shapes.Hex("#22262A"), 0.4f); var face = Shapes.Glow(Shapes.Hex("#EFE6CC")); var k = new Kit();
            var holes = new List<Vector4> { Hole(63.6f, 66, 1.1f, 4.2f), Hole(68.2f, 70.6f, 1.1f, 4.2f), Hole(73, 75, 0, 2.7f), Hole(77.4f, 79.8f, 1.1f, 4.2f), Hole(82, 84.4f, 1.1f, 4.2f) };
            HouseWall(k, h, lime, 5.6f, holes, Surf.Get("ashlar", "#C9BFA9", 1), brass, 5.4f); foreach (var q in holes) if (q.z > 0.1f) { ShopWindow(k, f, green, q.x, q.y, q.z, q.w, 2); FB(k, green, f, (q.x + q.y) / 2, 3.2f, -0.3f, 2.3f, 0.06f, 0.09f); FB(k, smooth, f, (q.x + q.y) / 2, 1.0f, 0.06f, 2.7f, 0.18f, 0.24f); FB(k, smooth, f, (q.x + q.y) / 2, 4.36f, 0.05f, 2.8f, 0.26f, 0.2f); } yield return null;
            // Six columns holding up a gable that holds up nothing.
            foreach (var u in new[] { 62.2f, 67.1f, 71.8f, 76.2f, 80.9f, 85.6f })
            {
                k.Box(smooth, F(f, u, 0.12f, 0.75f), V(0.98f, 0.24f, 0.98f), 0, 0.5f); k.Cyl(smooth, F(f, u, 0.24f, 0.75f), 0.44f, 0.12f, 20); k.Cyl(smooth, F(f, u, 0.36f, 0.75f), 0.35f, 4.7f, 20, false, 0.5f, 0.3f); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Tube(smooth, F(f, u, 0.4f, 0.75f) + d * 0.35f, F(f, u, 5.0f, 0.75f) + d * 0.3f, 0.045f, 5, false, 0.038f); }
                k.Cyl(smooth, F(f, u, 5.0f, 0.75f), 0.32f, 0.16f, 20, true, 0.5f, 0.44f); foreach (var s in new[] { -0.4f, 0.4f }) k.Tube(smooth, F(f, u + s, 5.1f, 0.36f), F(f, u + s, 5.1f, 1.14f), 0.13f, 14); k.Box(smooth, F(f, u, 5.26f, 0.75f), V(1.0f, 0.12f, 1.0f), 0, 0.5f, true, true); Grid.Block(HouseGrid.ToCell(F(f, u, 0, 0.75f)));
            }
            yield return null; FB(k, smooth, f, 73.5f, 5.82f, 0.4f, 27, 1.0f, 1.72f); foreach (var y in new[] { 5.42f, 6.36f }) FB(k, smooth, f, 73.5f, y, 0.45f, 27.2f, 0.12f, 1.9f); Neon(k, ink, F(f, 73.5f - 5.6f, 5.6f, 1.265f), Along(f), Vector3.up, "FIRST UNDERGROUND BANK", 0.5f, 0.035f, 1.02f); for (int i = 0; i < 62; i++) FB(k, smooth, f, 60.4f + i * 0.43f, 6.5f, 1.28f, 0.2f, 0.16f, 0.16f);
            // The gable, with the clock in it.
            Vector3 L = F(f, 60, 6.6f, 1.0f), R = F(f, 87, 6.6f, 1.0f), T = F(f, 73.5f, 9.6f, 1.0f); k.Tri(lime, L, T, R, Vector2.zero, V(13.5f, 3, 0) * 0.5f, V(27, 0, 0) * 0.5f); k.Tri(lime, L, R, T, Vector2.zero, V(27, 0, 0) * 0.5f, V(13.5f, 3, 0) * 0.5f);
            foreach (var e in new[] { L, R }) { var d = T - e; k.Box(smooth, (e + T) / 2 + V(0, 0.12f, f.S * 0.1f), V(d.magnitude, 0.3f, 0.6f), Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), Vector2.one * 0.5f, true, true); } FB(k, lime, f, 73.5f, 9.4f, -0.45f, 27, 7.6f, 0.9f);
            var c = F(f, 73.5f, 7.72f, 1.02f); k.Tube(brass, c, c + V(0, 0, f.S * 0.12f), 0.86f, 32); k.Tube(face, c, c + V(0, 0, f.S * 0.135f), 0.77f, 32); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; k.Box(ink, c + V(Mathf.Sin(a) * 0.65f, Mathf.Cos(a) * 0.65f, f.S * 0.14f), V(i % 3 == 0 ? 0.07f : 0.035f, 0.15f, 0.012f), Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg), Vector2.one, true, true); }
            Transform Hand(string n, float len, float w, float o) { var t = new GameObject(n).transform; t.SetParent(root, false); t.position = c + V(0, 0, f.S * o); var q = new Kit(); q.Box(ink, V(0, len / 2 - 0.08f, 0), V(w, len, 0.012f), 0, 0.5f, true, true); q.Build(t, n, false).transform.localPosition = Vector3.zero; return t; }
            ClockBig = Hand("Minute hand", 0.68f, 0.045f, 0.165f); ClockSmall = Hand("Hour hand", 0.46f, 0.07f, 0.15f); yield return null;
            HouseDoors(k, h, green, brass, 2.7f, 0.9f); HouseBlinds(h, Shapes.Mat(Shapes.Hex("#C8BC98"), 0.2f), 4.2f, 1.1f, (63.6f, 66), (68.2f, 70.6f), (77.4f, 79.8f), (82, 84.4f)); Between(k, true, 59.5f, 60); Between(k, true, 87, 92);
            foreach (var u in new[] { 72.45f, 75.55f }) { FB(k, green, f, u, 2.2f, 0.12f, 0.1f, 0.34f, 0.24f); k.Dome(Shapes.Glow(Shapes.Hex("#FFE7BE")), F(f, u, 2.4f, 0.24f), 0.13f, 0.2f, 14, 5); k.Dome(Shapes.Glow(Shapes.Hex("#FFE7BE")), F(f, u, 2.4f, 0.24f), 0.13f, -0.1f, 14, 4); }
            var b = Built(k, "Bank front"); while (b.MoveNext()) yield return null; UnderLamp(74, 3.3f, 38.7f, "#FFE7BE", 8, 5); UnderLamp(73.5f, 8.2f, 36.6f, "#FFEBCB", 9, 6);
        }

        // ---------- The diner ----------

        IEnumerator DinerFront()
        {
            var h = House("diner"); var f = h.F; var steel = Surf.Get("brushed", "#B9C0C5", 1); var chrome = Shapes.Mat(Shapes.Hex("#CBD0D4"), 0.9f); var red = Shapes.Mat(Shapes.Hex("#B3332E"), 0.6f); var cream = Shapes.Mat(Shapes.Hex("#EDE3C8"), 0.5f); var brick = Surf.Get("brick", "#6A4C3E", 1); var k = new Kit();
            var holes = new List<Vector4> { Hole(6.8f, 10.8f, 1.0f, 2.7f), Hole(11.2f, 15.2f, 1.0f, 2.7f), Hole(16, 18, 0, 2.5f), Hole(18.8f, 22.8f, 1.0f, 2.7f), Hole(23.2f, 27.2f, 1.0f, 2.7f) };
            HouseWall(k, h, steel, 4.0f, holes, Look.Paint("#E9DDBE"), chrome, 3.3f); foreach (var q in holes) if (q.z > 0.1f) ShopWindow(k, f, chrome, q.x, q.y, q.z, q.w, 3, -0.2f); yield return null;
            // Ribs along the bottom, a red band and three bright lines over the windows, round corners.
            foreach (var (a, b) in new[] { (6f, 15.9f), (18.1f, 28f) }) for (int i = 0; i < 7; i++) k.Tube(i % 3 == 1 ? chrome : steel, F(f, a, 0.12f + i * 0.125f, 0.01f), F(f, b, 0.12f + i * 0.125f, 0.01f), 0.055f, 8);
            FB(k, red, f, 17, 3.02f, 0.05f, 22, 0.42f, 0.12f); FB(k, cream, f, 17, 3.62f, 0.05f, 22, 0.6f, 0.12f); foreach (var y in new[] { 2.79f, 3.27f, 3.95f }) k.Tube(chrome, F(f, 6, y, 0.1f), F(f, 28, y, 0.1f), 0.045f, 8); foreach (var u in new[] { 6.0f, 28f }) { k.Cyl(steel, F(f, u, 0, -0.1f), 0.3f, 4.0f, 16); k.Dome(chrome, F(f, u, 4.0f, -0.1f), 0.31f, 0.16f, 16, 5); }
            FB(k, steel, f, 17, 4.05f, -0.3f, 22.4f, 0.12f, 1.4f); FB(k, brick, f, 17, 8.6f, -0.95f, 22, 9.2f, 0.4f); Sign(F(f, 11, 3.62f, 0.125f), f.Yaw, "EAT  ·  DRINK  ·  FORGET", "#8E2A2A", 5.6f, 0.4f); Sign(F(f, 23, 3.62f, 0.125f), f.Yaw, "DOT'S  ·  OPEN SINCE THE LID WENT ON", "#8E2A2A", 6.6f, 0.36f); yield return null;
            // The big sign. Somebody hung it from the wrong side.
            var tube = Shapes.Glow(Shapes.Hex("#FF4F5E")); var blue = Shapes.Glow(Shapes.Hex("#59C8E8")); var frame = Shapes.Mat(Shapes.Hex("#2A2E33"), 0.4f); FB(k, frame, f, 17, 5.55f, -0.05f, 6.2f, 1.9f, 0.16f); Neon(k, tube, F(f, 19.35f, 4.98f, 0.07f), Along(f), Vector3.up, "RENID", 1.2f, 0.04f, 0.82f); foreach (var y in new[] { 4.74f, 6.36f }) k.Tube(blue, F(f, 14.1f, y, 0.07f), F(f, 19.9f, y, 0.07f), 0.026f, 6); foreach (var u in new[] { 14.1f, 19.9f }) k.Tube(blue, F(f, u, 4.74f, 0.07f), F(f, u, 6.36f, 0.07f), 0.026f, 6); foreach (var u in new[] { 14.6f, 19.4f }) k.Tube(frame, F(f, u, 4.05f, -0.1f), F(f, u, 4.7f, -0.1f), 0.05f, 8);
            foreach (var y in new[] { 0f, 1f }) foreach (var u in new[] { 8.8f, 13.2f, 20.8f, 25.2f }) if (y == 0) k.Tube(blue, F(f, u - 1.7f, 2.72f, -0.05f), F(f, u + 1.7f, 2.72f, -0.05f), 0.016f, 6);
            HouseDoors(k, h, chrome, red, 2.5f, 0.35f); HouseBlinds(h, Shapes.Mat(Shapes.Hex("#D9D2BE"), 0.3f), 2.7f, 1.0f, (6.8f, 10.8f), (11.2f, 15.2f), (18.8f, 22.8f), (23.2f, 27.2f)); Between(k, false, 0, 5.8f); Between(k, false, 28.2f, 30);
            var bs = Built(k, "Diner front"); while (bs.MoveNext()) yield return null; UnderLamp(17, 5.4f, 29.4f, "#FF6B6E", 9, 6); UnderLamp(17, 2.9f, 29.0f, "#DDF1FF", 6, 3);
        }

        // ---------- Strata House ----------

        IEnumerator OfficeFront()
        {
            var h = House("office"); var f = h.F; var conc = Surf.Get("concrete", "#A39C8C", 1); var dark = Surf.Get("concrete", "#7F796C", 1); var frame = Shapes.Mat(Shapes.Hex("#6B5A3C"), 0.6f); var glass = Shapes.Mat(Shapes.Hex("#16201F"), 0.9f); var lit = Shapes.Glow(Shapes.Hex("#D9DDB8")); var steel = Shapes.Mat(Shapes.Hex("#9BA0A3"), 0.8f); var k = new Kit();
            var holes = new List<Vector4> { Hole(53, 59, 0.9f, 2.6f), Hole(60, 66, 0.9f, 2.6f), Hole(67, 69, 0, 2.5f), Hole(70, 76, 0.9f, 2.6f), Hole(77, 83, 0.9f, 2.6f) };
            HouseWall(k, h, conc, 3.2f, holes, Look.Paint("#C9BFA2"), frame, 3.0f); foreach (var q in holes) if (q.z > 0.1f) ShopWindow(k, f, frame, q.x, q.y, q.z, q.w, 4); yield return null;
            // Three more floors of the same, some lights on, one of them flickering since before you were born.
            FB(k, dark, f, 68, 8.2f, -0.6f, 32, 10, 0.4f); for (int r = 0; r < 3; r++)
            {
                float y = 3.95f + r * 2.7f; FB(k, conc, f, 68, y - 0.35f, -0.15f, 32, 1.0f, 0.5f); FB(k, conc, f, 68, y + 0.2f, 0.12f, 32.1f, 0.1f, 0.12f);
                for (int i = 0; i < 20; i++) { float u = 52.8f + i * 1.6f; bool on = (i * 7 + r * 5) % 9 < 3; FB(k, on ? lit : glass, f, u, y + 1.05f, -0.36f, 1.56f, 1.7f, 0.03f); FB(k, frame, f, u - 0.8f, y + 1.05f, -0.3f, 0.07f, 1.7f, 0.12f); if (on) for (int j = 0; j < 5; j++) FB(k, dark, f, u, y + 1.8f - j * 0.12f, -0.335f, 1.45f, 0.03f, 0.02f); }
                yield return null;
            }
            for (int i = 0; i < 6; i++) FB(k, conc, f, 52.35f + i * 6.26f, 8, 0.0f, 0.7f, 9.6f, 0.7f); FB(k, conc, f, 68, 3.0f, 1.0f, 6, 0.26f, 2.0f); foreach (var u in new[] { 65.3f, 70.7f }) k.Tube(steel, F(f, u, 3.1f, 1.8f), F(f, u, 4.4f, 0.1f), 0.02f, 6); Sign(F(f, 68, 3.0f, 2.02f), f.Yaw, "STRATA HOUSE", "#3A3428", 3.4f, 0.24f); Sign(F(f, 66.5f, 1.7f, 0.02f), f.Yaw, "PLANS  ·  PERMITS", "#3A3428", 0.86f, 0.2f); Sign(F(f, 69.5f, 1.7f, 0.02f), f.Yaw, "NO SKYLIGHTS", "#3A3428", 0.86f, 0.2f);
            for (int i = 0; i < 4; i++) { k.Cyl(steel, F(f, 66.4f + i * 1.06f, 2.86f, 1.0f), 0.09f, 0.02f, 12); k.Dome(Shapes.Glow(Shapes.Hex("#F2F0D8")), F(f, 66.4f + i * 1.06f, 2.865f, 1.0f), 0.07f, -0.02f, 12, 3); }
            HouseDoors(k, h, frame, steel, 2.5f, 0.2f); HouseBlinds(h, Shapes.Mat(Shapes.Hex("#BDB694"), 0.3f), 2.6f, 0.9f, (53, 59), (60, 66), (70, 76), (77, 83)); Between(k, false, 50, 52); Between(k, false, 84, 92); var b = Built(k, "Offices front"); while (b.MoveNext()) yield return null; UnderLamp(68, 2.7f, 29.2f, "#F2F0D8", 7, 4);
        }
    }
}
