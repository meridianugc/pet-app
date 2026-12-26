using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What the great hall hides: the old stone whose dots open the floor, the bag belt that goes on through
    /// the wall, and the gargoyle somebody left in a suitcase.
    public partial class Workplace
    {
        // ---------- The stone ----------

        Rect StoneHole => Rect.MinMaxRect(O.x + 8.2f, O.z + 59, O.x + 9.8f, O.z + 63);
        Transform[] strips; GameObject stoneWay;
        public Thing Stone { get; private set; }
        public Thing StoneStairs { get; private set; }
        public bool StoneOpen { get; private set; }

        void HallStone(Kit hall, Material tile)
        {
            SpiralTop = P(9, 0, 63.8f); spiral = true;
            var granite = Surf.Get("marble", "#6E6A66", 0.8f); var cut = Surf.Get("marble", "#8D8882", 0.8f); var brass = Shapes.Mat(Shapes.Hex("#B8924A"), 0.8f); var dark = Shapes.Mat(Shapes.Hex("#2B2826"), 0.3f);
            // The capstone: a stepped granite block against the wall, a slanted face with a line of writing and five tiles of raised dots.
            hall.Block(granite, P(9, 0, 65.35f), V(2.6f, 0.34f, 0.9f), 0, 0.5f); hall.Block(granite, P(9, 0.34f, 65.45f), V(2.2f, 0.62f, 0.7f), 0, 0.5f); hall.Block(cut, P(9, 0.96f, 65.6f), V(2.2f, 1.5f, 0.4f), 0, 0.5f);
            var slant = Quaternion.Euler(-32, 0, 0); hall.Box(cut, P(9, 1.04f, 65.3f), V(2.0f, 0.1f, 0.62f), slant, Vector2.one * 0.5f, true, true);
            string shown = StoneTiles;
            for (int i = 0; i < 5; i++)
            {
                var c = P(8.28f + i * 0.36f, 1.095f, 65.27f); hall.Box(granite, c, V(0.29f, 0.05f, 0.4f), slant, Vector2.one * 0.5f, true, true);
                int dots = Braille(shown[i]);
                for (int d = 0; d < 6; d++) if ((dots >> d & 1) != 0) { var at = c + slant * V(d / 3 * 0.1f - 0.05f, 0.028f, 0.1f - d % 3 * 0.1f); hall.Dome(brass, at, 0.026f, 0.02f, 8, 3); }
            }
            Sign(P(9, 2.05f, 65.385f), 180, "LOOK BELOW", "#5A5551", 1.7f, 0.3f); Sign(P(9, 1.62f, 65.385f), 180, "SEALED FOR THE PEOPLE OF 2121", "#5A5551", 1.7f, 0.14f);
            Lizard(hall, dark, P(9.9f, 1.55f, 65.39f), Quaternion.Euler(0, 0, 20), 0.22f);
            for (int x = 7; x < 11; x++) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, 65.4f)));
            foreach (var x in new[] { 7.5f, 10.5f }) { hall.Cyl(brass, P(x, 0, 64.4f), 0.17f, 0.03f, 14); hall.Cyl(brass, P(x, 0, 64.4f), 0.03f, 0.95f, 10); hall.Dome(brass, P(x, 0.95f, 64.4f), 0.06f, 0.05f, 10, 3); }

            // Under the floor: the top of the winding stairs, the same as the shaft they go on into.
            var k = new Kit(); var wall = Surf.Get("ashlar", "#7D7468", 0.8f); var core = Surf.Get("brick", "#6E5748", 1); const float lo = -9, hi = -0.45f; float mid = (lo + hi) / 2, tall = hi - lo;
            k.Box(core, P(6.2f, mid, 61), V(4, tall, 4), 0, 0.5f);
            foreach (var s in new[] { -1, 1 }) { k.Box(wall, P(6.2f + s * 3.75f, mid, 61), V(0.3f, tall, 7.8f), 0, 0.5f); k.Box(wall, P(6.2f, mid, 61 + s * 3.75f), V(7.8f, tall, 0.3f), 0, 0.5f); }
            Flight(k, 0, false, false); Flight(k, 1); Flight(k, 2);
            foreach (var x in new[] { 8.17f, 9.83f }) k.Box(brass, P(x, 0.004f, 61), V(0.06f, 0.012f, 4.1f), 0, 0.5f);
            stoneWay = k.Build(root, "Under the stone", false, true); stoneWay.SetActive(false);
            var lamp = UnderLamp(9, -1.2f, 58.2f, "#FFC774", 7, 2.0f); lamp.transform.SetParent(stoneWay.transform, true);
            // The floor over it: thirteen strips that go down one after another and turn out to be stairs.
            strips = new Transform[FlightSteps]; float run = FlightRun / FlightSteps;
            for (int i = 0; i < FlightSteps; i++)
            {
                var q = new Kit(); q.Box(Surf.Get("slabs", "#8E857A", 1), V(0, -0.31f, 0), V(1.6f, 0.58f, run), 0, 0.5f); float z = 63 - (i + 0.5f) * run;
                Vector2 T(float x, float dz) => new Vector2(O.x + 9 + x, O.z + z + dz) * 0.5f;
                q.Quad(tile, V(-0.8f, 0, -run / 2), V(-0.8f, 0, run / 2), V(0.8f, 0, run / 2), V(0.8f, 0, -run / 2), T(-0.8f, -run / 2), T(-0.8f, run / 2), T(0.8f, run / 2), T(0.8f, -run / 2));
                strips[i] = q.Build(root, "Floor strip", false, true).transform; strips[i].position = P(9, 0, z);
            }
            var g = Group("Old stone", V(9, 0, 65.4f)); var b = g.AddComponent<BoxCollider>(); b.center = V(0, 1.2f, 0); b.size = V(2.6f, 2.4f, 0.9f);
            Stone = MakeThing(g, "stone", "Old stone", V(9, 0, 64.3f), 0);
            var w = Group("Stairs down", V(9, 0, 62.9f)); var wb = w.AddComponent<BoxCollider>(); wb.center = V(0, 0.1f, 0); wb.size = V(1.6f, 0.3f, 0.6f);
            StoneStairs = MakeThing(w, "stonestairs", "Stairs down", V(9, 0, 63.9f), 180); w.SetActive(false);
        }

        /// The five tiles as they sit on the stone. Pressed in the order of BELOW, the floor opens.
        public const string StoneTiles = "WLBOE", StoneWord = "BELOW";
        /// A letter's six dots, down the left side and then the right (bit 0 is dot 1).
        public static int Braille(char c) => c switch { 'B' => 0b000011, 'E' => 0b010001, 'L' => 0b000111, 'O' => 0b010101, 'W' => 0b111010, 'K' => 0b000101, _ => 0 };

        /// t 0: the floor is whole. 1: every strip is down and there are stairs.
        public void OpenStone(float t)
        {
            if (strips == null) return;
            stoneWay.SetActive(t > 0);
            for (int i = 0; i < strips.Length; i++)
            {
                float mine = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t * 2.2f - i / (float)strips.Length * 1.2f)); var p = strips[i].position; p.y = O.y - (i + 1) * (FlightDrop / FlightSteps) * mine; strips[i].position = p;
            }
            bool open = t >= 1; if (open == StoneOpen) return;
            StoneOpen = open; StoneStairs.gameObject.SetActive(open);
            // Nobody walks across the hole.
            for (int x = 8; x < 10; x++) for (int z = 59; z < 63; z++) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, z + 0.5f)), open);
        }

        // ---------- The belt through the wall ----------

        public Thing BeltDown { get; private set; }
        /// Along the belt from the carousel (0) to the flaps (1), at the height you sit.
        public Vector3 MouthAt(float t) => P(Mathf.Lerp(70.6f, 76.3f, t), 0.78f, 39);

        void BagMouth(Kit k, Material steel, Material dark)
        {
            var rubber = Surf.Get("weave", "#1E2023", 1.4f); var yellow = Shapes.Mat(Shapes.Hex("#E9BC2F"), 0.35f); var flap = Shapes.Mat(Shapes.Hex("#2A2D32"), 0.6f); var zinc = Surf.Get("corrugated", "#707780", 1);
            k.Block(steel, P(73, 0, 39), V(6.0f, 0.62f, 1.4f), 0, 0.5f); k.Box(rubber, P(73.4f, 0.72f, 39), V(7.0f, 0.06f, 1.05f), 0, 0.5f); foreach (var s in new[] { -0.62f, 0.62f }) { k.Box(steel, P(73, 0.76f, 39 + s), V(6.0f, 0.24f, 0.12f), 0, 0.5f, true, true); k.Box(yellow, P(73, 0.89f, 39 + s), V(6.0f, 0.02f, 0.13f), 0, 0.5f); }
            // A steel mouth in the glass, a curtain of strips, and a short lit tunnel behind them.
            foreach (var s in new[] { -0.95f, 0.95f }) k.Block(steel, P(75.7f, 0, 39 + s), V(0.7f, 2.5f, 0.4f), 0, 0.5f); k.Box(steel, P(75.7f, 2.35f, 39), V(0.7f, 0.5f, 2.3f), 0, 0.5f, true, true);
            for (int i = 0; i < 8; i++) k.Box(i % 2 == 0 ? yellow : dark, P(75.34f, 2.18f, 38.16f + i * 0.24f), V(0.02f, 0.12f, 0.24f), 0, 0.5f, true, true);
            for (int i = 0; i < 6; i++) k.Box(flap, P(75.5f, 1.42f, 38.375f + i * 0.25f), V(0.015f, 1.36f, 0.235f), i * 5 % 9 - 4, 0.5f, true, true);
            foreach (var s in new[] { -0.8f, 0.8f }) k.Box(zinc, P(77.2f, 1.4f, 39 + s), V(2.6f, 1.9f, 0.08f), 0, 0.5f); k.Box(dark, P(77.2f, 2.3f, 39), V(2.6f, 0.08f, 1.7f), 0, 0.5f, true, true); k.Box(dark, P(78.5f, 1.4f, 39), V(0.08f, 1.9f, 1.7f), 0, 0.5f);
            Sign(P(75.32f, 2.45f, 39), 270, "NO RIDERS", "#C0392B", 1.5f, 0.24f);
            for (int x = 70; x < 76; x++) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, 39.1f))); foreach (var z in new[] { 38.5f, 40.2f }) Grid.Block(HouseGrid.ToCell(P(75.5f, 0, z)));
            Luggage.Lay(k, Luggage.Kind.Soft, 3, P(74.6f, 0.75f, 39.1f), 20); Luggage.Lay(k, Luggage.Kind.Duffel, 5, P(71.4f, 0.75f, 38.95f), 84);
            var g = Group("Belt into the wall", V(73, 0, 39)); var b = g.AddComponent<BoxCollider>(); b.center = V(0, 0.8f, 0); b.size = V(5, 1.4f, 1.6f);
            BeltDown = MakeThing(g, "beltdown", "Belt into the wall", V(73, 0, 40.6f), 180);
        }

        // ---------- The gargoyle ----------

        public Thing Stony { get; private set; }
        Transform stonyHead, stonyJaw, stonyEyes;

        void Gargoyle(Vector3 local, float yaw)
        {
            var g = Group("Gargoyle", local); g.transform.rotation = Quaternion.Euler(0, yaw, 0); var t = g.transform;
            var stone = Shapes.Mat(Shapes.Hex("#8A8880"), 0.12f); var deep = Shapes.Mat(Shapes.Hex("#5E5C56"), 0.1f); var pale = Shapes.Mat(Shapes.Hex("#B5B2A8"), 0.15f); var shell = Shapes.Mat(Shapes.Hex("#5A2B2E"), 0.45f); var lining = Surf.Get("weave", "#C9A978", 1); var brass = Shapes.Mat(Shapes.Hex("#C49A4A"), 0.8f);
            // An old trunk standing open on a trolley, with the head and shoulders of somebody made of stone in it.
            var k = new Kit();
            k.Box(brass, V(0, 0.2f, 0), V(1.0f, 0.05f, 0.66f), 0, 0.5f, true, true); foreach (var x in new[] { -0.42f, 0.42f }) foreach (var z in new[] { -0.25f, 0.25f }) k.Tube(deep, V(x - 0.03f, 0.09f, z), V(x + 0.03f, 0.09f, z), 0.09f, 12);
            foreach (var x in new[] { -0.46f, 0.46f }) k.Box(shell, V(x, 0.44f, 0), V(0.05f, 0.44f, 0.6f), 0, 0.5f, true, true); foreach (var z in new[] { -0.29f, 0.29f }) k.Box(shell, V(0, 0.44f, z), V(0.95f, 0.44f, 0.05f), 0, 0.5f, true, true); k.Box(lining, V(0, 0.3f, 0), V(0.9f, 0.06f, 0.55f), 0, 0.5f);
            k.Box(shell, V(0, 0.9f, -0.42f), V(0.95f, 0.6f, 0.12f), Quaternion.Euler(-14, 0, 0), Vector2.one * 0.5f, true, true); k.Box(lining, V(0, 0.9f, -0.35f), V(0.84f, 0.5f, 0.02f), Quaternion.Euler(-14, 0, 0), Vector2.one * 0.5f, true, true);
            foreach (var x in new[] { -0.3f, 0.3f }) { k.Box(brass, V(x, 0.6f, 0.32f), V(0.1f, 0.1f, 0.03f), 0, 0.5f, true, true); k.Box(brass, V(x, 0.44f, 0.32f), V(0.06f, 0.44f, 0.012f), 0, 0.5f, true, true); }
            // Shoulders, folded wings and one claw over the edge.
            k.Tube(stone, V(0, 0.3f, 0), V(0, 0.8f, 0.02f), 0.24f, 16, true, 0.17f); foreach (var s in new[] { -1, 1 })
            {
                k.Tube(stone, V(s * 0.14f, 0.72f, 0), V(s * 0.33f, 0.62f, 0.06f), 0.1f, 12, true, 0.08f); k.Tube(stone, V(s * 0.33f, 0.62f, 0.06f), V(s * 0.27f, 0.68f, 0.3f), 0.065f, 10, true, 0.05f);
                for (int i = 0; i < 3; i++) { k.Tube(pale, V(s * 0.27f + (i - 1) * 0.045f, 0.7f, 0.3f), V(s * 0.27f + (i - 1) * 0.055f, 0.67f, 0.37f), 0.02f, 7, true, 0.016f); k.Tube(deep, V(s * 0.27f + (i - 1) * 0.055f, 0.67f, 0.37f), V(s * 0.27f + (i - 1) * 0.055f, 0.6f, 0.38f), 0.014f, 6, true, 0.003f); }
                // A wing: a bent finger and three webs.
                var root0 = V(s * 0.13f, 0.7f, -0.1f); var elbow = V(s * 0.4f, 1.12f, -0.2f); k.Tube(deep, root0, elbow, 0.035f, 8, true, 0.025f); var last = root0;
                for (int i = 0; i < 4; i++) { var tip = V(s * (0.62f - i * 0.12f), 0.86f - i * 0.05f, -0.24f + i * 0.02f); k.Tube(deep, elbow, tip, 0.016f, 6, true, 0.005f); if (i > 0) { k.Tri(stone, elbow, last, tip, Vector2.zero, Vector2.up, Vector2.right); k.Tri(stone, elbow, tip, last, Vector2.zero, Vector2.up, Vector2.right); } last = tip; }
            }
            k.Build(t, "Trunk", true, true).transform.localPosition = Vector3.zero;
            // The head turns to look at you.
            stonyHead = new GameObject("Head").transform; stonyHead.SetParent(t, false); stonyHead.localPosition = V(0, 0.96f, 0.05f);
            var h = new Kit(); void Ball(Kit q, Material m, Vector3 at, Vector3 size) { for (int half = 0; half < 2; half++) for (int i = 0; i < 14; i++) for (int j = 0; j < 5; j++) { float a = i * Mathf.PI / 7, b = (i + 1) * Mathf.PI / 7, c = j * Mathf.PI / 10, d = (j + 1) * Mathf.PI / 10, u = half == 0 ? 1 : -1; Vector3 S(float x, float y) => at + new Vector3(Mathf.Cos(x) * Mathf.Cos(y) * size.x, u * Mathf.Sin(y) * size.y, Mathf.Sin(x) * Mathf.Cos(y) * size.z); if (half == 0) q.Quad(m, S(a, c), S(a, d), S(b, d), S(b, c), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else q.Quad(m, S(a, d), S(a, c), S(b, c), S(b, d), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } }
            Ball(h, stone, V(0, 0.06f, -0.01f), V(0.17f, 0.17f, 0.18f)); Ball(h, stone, V(0, -0.02f, 0.13f), V(0.12f, 0.085f, 0.12f)); Ball(h, deep, V(0, 0.03f, 0.245f), V(0.035f, 0.025f, 0.02f));
            foreach (var s in new[] { -1, 1 })
            {
                h.Tube(stone, V(s * 0.03f, 0.135f, 0.15f), V(s * 0.13f, 0.17f, 0.1f), 0.032f, 8); h.Tube(pale, V(s * 0.09f, 0.18f, 0), V(s * 0.16f, 0.3f, -0.04f), 0.035f, 9, true, 0.02f); h.Tube(pale, V(s * 0.16f, 0.3f, -0.04f), V(s * 0.13f, 0.38f, -0.07f), 0.02f, 8, true, 0.003f);
                h.Tri(stone, V(s * 0.14f, 0.12f, 0), V(s * 0.33f, 0.2f, -0.06f), V(s * 0.15f, 0.0f, -0.02f), Vector2.zero, Vector2.up, Vector2.right); h.Tri(stone, V(s * 0.15f, 0.0f, -0.02f), V(s * 0.33f, 0.2f, -0.06f), V(s * 0.14f, 0.12f, 0), Vector2.zero, Vector2.up, Vector2.right);
                h.Tube(pale, V(s * 0.06f, -0.055f, 0.215f), V(s * 0.06f, -0.0f, 0.235f), 0.012f, 6, true, 0.002f); Ball(h, deep, V(s * 0.075f, 0.085f, 0.13f), V(0.042f, 0.036f, 0.03f));
            }
            h.Build(stonyHead, "Face", true, true).transform.localPosition = Vector3.zero;
            stonyEyes = new GameObject("Eyes").transform; stonyEyes.SetParent(stonyHead, false); h = new Kit(); foreach (var s in new[] { -1, 1 }) { Ball(h, Shapes.Glow(Shapes.Hex("#FFB02E")), V(s * 0.075f, 0.085f, 0.148f), V(0.03f, 0.026f, 0.02f)); h.Box(Shapes.Mat(Shapes.Hex("#14100A"), 0.4f), V(s * 0.075f, 0.085f, 0.169f), V(0.008f, 0.034f, 0.004f), 0, 0.5f); } h.Build(stonyEyes, "Eyes", false, true).transform.localPosition = Vector3.zero;
            stonyJaw = new GameObject("Jaw").transform; stonyJaw.SetParent(stonyHead, false); stonyJaw.localPosition = V(0, -0.05f, 0.03f); h = new Kit(); Ball(h, stone, V(0, -0.035f, 0.09f), V(0.1f, 0.05f, 0.115f)); foreach (var s in new[] { -0.045f, 0.045f }) h.Tube(pale, V(s, -0.005f, 0.17f), V(s, 0.04f, 0.18f), 0.01f, 6, true, 0.002f); h.Build(stonyJaw, "Jaw", true, true).transform.localPosition = Vector3.zero;
            var c2 = g.AddComponent<BoxCollider>(); c2.center = V(0, 0.8f, 0); c2.size = V(1.1f, 1.6f, 0.9f); Block(local, yaw, V(1.0f, 1, 0.8f));
            var face = Quaternion.Euler(0, yaw, 0) * Vector3.forward; Stony = MakeThing(g, "gargoyle", "Suitcase nobody claimed", local + face * 1.35f, yaw + 180);
        }

        /// The gargoyle keeps an eye on you. talk 0 to 1 opens the mouth.
        public void StonyLook(Vector3 at, float talk, float dt)
        {
            if (stonyHead == null) return;
            var to = at - stonyHead.position; bool near = to.sqrMagnitude < 81; var home = stonyHead.parent.rotation; var goal = near ? Quaternion.LookRotation(to) : home;
            // A stone neck only turns so far.
            goal = Quaternion.RotateTowards(home, goal, 62); stonyHead.rotation = Quaternion.Slerp(stonyHead.rotation, goal, 1 - Mathf.Exp(-dt * 3));
            stonyJaw.localRotation = Quaternion.Euler(talk * 24, 0, 0); float blink = Mathf.Repeat(Time.time, 4.7f) < 0.14f || !near && Mathf.Repeat(Time.time, 9) < 6 ? 0.08f : 1; stonyEyes.localScale = new Vector3(1, blink, 1); stonyEyes.localPosition = V(0, 0.085f * (1 - blink), 0);
        }
    }
}
