using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The evidence room at Maple Police: a clerk behind a steel cage, four long racks of taped boxes with numbers on them,
    /// a pallet of money nobody is allowed to count twice, and one box with your name on it. You get here by the card door
    /// at the end of the station (EvidenceDoor), never straight off the street.
    public partial class Workplace
    {
        public const float EvW = 18, EvD = 13, EvCage = 6, EvGateZ = 2.5f;
        static readonly float[] EvRacks = { 8.5f, 11.5f, 14.5f };
        const float RackZ0 = 1.6f, RackZ1 = 9.2f;
        public Transform EvidenceDoor { get; private set; }
        public Transform EvidenceGate { get; private set; }
        public GameObject YourThings { get; private set; }
        public GameObject YourFile { get; private set; }
        public Vector3 EvidenceDoorAt => P(17.9f, 0, 1.7f);
        public Vector3 FirePullAt => P(17.9f, 1.32f, 2.85f);
        public Vector3 YourThingsAt => P(15.35f, 0, 8.2f);
        public Vector3 YourFileAt => P(9.6f, 0, 10.4f);
        public Vector3 GateAt => P(EvCage - 0.6f, 0, EvGateZ);
        bool evGateShut;

        /// In the station: the steel card door at the far right, the reader, and the red fire alarm beside it.
        void EvidenceDoorway()
        {
            var steel = Shapes.Mat(Shapes.Hex("#8F98A3"), 0.6f); var dark = Shapes.Mat(Shapes.Hex("#262B33"), 0.5f); var black = Shapes.Mat(Shapes.Hex("#0C0E11"), 0.2f); var red = Shapes.Mat(Shapes.Hex("#C6281F"), 0.6f); var white = Shapes.Mat(Shapes.Hex("#F2F1EC"), 0.3f); var glass = Shapes.Mat(Shapes.Hex("#9FC4D6"), 0.95f);
            var k = new Kit { Chart = true }; const float x = 17.97f, z = 1.7f;
            k.Box(black, P(x, 1.06f, z), V(0.03f, 2.12f, 1.0f)); foreach (float s in new[] { -0.55f, 0.55f }) k.Box(dark, P(x - 0.04f, 1.09f, z + s), V(0.1f, 2.18f, 0.1f)); k.Box(dark, P(x - 0.04f, 2.18f, z), V(0.1f, 0.1f, 1.2f));
            // The reader, with its red light.
            k.Box(black, P(x - 0.03f, 1.2f, z + 0.76f), V(0.03f, 0.16f, 0.09f)); k.Box(Shapes.Glow(Shapes.Hex("#FF5A3C")), P(x - 0.048f, 1.255f, z + 0.76f), V(0.004f, 0.012f, 0.05f)); k.Box(steel, P(x - 0.048f, 1.17f, z + 0.775f), V(0.006f, 0.09f, 0.008f));
            // The fire alarm: a red box with a white T-bar, and the bell above it.
            var p = FirePullAt; k.Box(red, p, V(0.06f, 0.17f, 0.125f)); k.Box(white, p + V(-0.034f, -0.02f, 0), V(0.012f, 0.026f, 0.09f)); k.Box(white, p + V(-0.034f, 0.0f, 0), V(0.01f, 0.05f, 0.022f)); k.Box(white, p + V(-0.0315f, 0.055f, 0), V(0.002f, 0.022f, 0.08f));
            k.Tube(red, p + V(0.02f, 1.05f, 0), p + V(-0.05f, 1.05f, 0), 0.13f, 28, true, 0.11f); k.Tube(steel, p + V(-0.05f, 1.05f, 0), p + V(-0.065f, 1.05f, 0), 0.02f, 12); k.Build(root, "Card door frame", true, true);
            EvidenceDoor = Group("Card door", V(x - 0.05f, 0, z + 0.49f)).transform; k = new Kit { Chart = true }; k.Box(steel, V(0, 1.05f, -0.49f), V(0.05f, 2.08f, 0.96f)); k.Box(dark, V(-0.028f, 0.2f, -0.49f), V(0.006f, 0.3f, 0.86f)); k.Box(glass, V(-0.027f, 1.55f, -0.49f), V(0.006f, 0.42f, 0.2f)); foreach (float gz in new[] { -0.6f, -0.38f }) k.Box(dark, V(-0.029f, 1.55f, gz), V(0.008f, 0.46f, 0.02f)); k.Box(dark, V(-0.06f, 1.05f, -0.86f), V(0.05f, 0.05f, 0.05f)); k.Tube(dark, V(-0.09f, 1.05f, -0.88f), V(-0.09f, 1.05f, -0.72f), 0.013f, 10); k.Build(EvidenceDoor, "Leaf", true, true);
            Town.Sign(P(x - 0.06f, 2.42f, z), 270, "EVIDENCE", "#26385A", 1.1f, 0.22f, root);
        }

        /// 0 shut, 1 open: the card door swings into the station.
        public void SetEvidenceDoor(float open) { if (EvidenceDoor != null) EvidenceDoor.localRotation = Quaternion.Euler(0, 98 * Mathf.SmoothStep(0, 1, open), 0); }

        IEnumerator EvidenceSteps()
        {
            Shell("concrete", "#9EA2A4", "#8E9294", "#C3C7C8", "#5A6068", "Evidence", "#26385A", 0.1f, false); yield return null;
            float H = Skin.H; var steel = Shapes.Mat(Shapes.Hex("#77818C"), 0.55f); var dark = Shapes.Mat(Shapes.Hex("#2A2F37"), 0.45f); var black = Shapes.Mat(Shapes.Hex("#131519"), 0.45f); var white = Shapes.Mat(Shapes.Hex("#F0EEE6"), 0.15f); var wood = Surf.Get("planks", "#8A6440", 1); var red = Shapes.Mat(Shapes.Hex("#B8322A"), 0.3f); var yellow = Shapes.Mat(Shapes.Hex("#E4B53A"), 0.3f);
            void B(Kit k, Material m, float x0, float x1, float y0, float y1, float z0, float z1) => k.Box(m, P((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(x1 - x0, y1 - y0, z1 - z0));

            // ---- The cage: diamond mesh from floor to ceiling, a gate, and the clerk's window.
            var kit = new Kit { Chart = true };
            for (float z = 0; z <= EvD + 0.01f; z += 1) if (z < 2 || z > 2.9f) B(kit, dark, EvCage - 0.03f, EvCage + 0.03f, 0, H, z - 0.03f, z + 0.03f);
            foreach (var (z0, z1, y0) in new[] { (0f, 2f, 0f), (3f, 5f, 0f), (7f, 13f, 0f), (5f, 7f, 1.9f), (2f, 3f, 2.12f) })
            {
                foreach (float y in new[] { y0 + 0.025f, H - 0.03f }) B(kit, dark, EvCage - 0.025f, EvCage + 0.025f, y - 0.025f, y + 0.025f, z0, z1);
                // Wire both ways, a hand's width apart.
                float w = z1 - z0, h = H - y0; for (float a = -h; a < w; a += 0.16f) { Wire(a, 1); Wire(a, -1); }
                void Wire(float a, int way) { float s = Mathf.Max(0, a), e = Mathf.Min(w, a + h); if (e - s < 0.03f) return; float ya = s - a, yb = e - a; if (way < 0) { ya = h - ya; yb = h - yb; } kit.Tube(steel, P(EvCage, y0 + ya, z0 + s), P(EvCage, y0 + yb, z0 + e), 0.0045f, 4, false); }
            }
            kit.Build(root, "Cage", true, true); yield return null;
            WallZ((int)EvCage, 0, (int)EvD, 2);
            EvidenceGate = Group("Cage gate", V(EvCage, 0, 2.04f)).transform; kit = new Kit { Chart = true }; foreach (float y in new[] { 0.06f, 1.06f, 2.06f }) kit.Box(dark, V(0, y, 0.46f), V(0.045f, 0.045f, 0.92f)); foreach (float z in new[] { 0.0f, 0.92f }) kit.Box(dark, V(0, 1.06f, z), V(0.045f, 2.04f, 0.045f)); for (float y = 0.14f; y < 2.02f; y += 0.11f) kit.Tube(steel, V(0, y, 0), V(0, y, 0.92f), 0.005f, 5, false); for (float z = 0.08f; z < 0.9f; z += 0.11f) kit.Tube(steel, V(0, 0.06f, z), V(0, 2.06f, z), 0.005f, 5, false); kit.Box(yellow, V(0, 1.06f, 0.84f), V(0.09f, 0.16f, 0.09f)); kit.Build(EvidenceGate, "Leaf", true, true); evGateShut = false; SetEvidenceGate(0); yield return null;

            // ---- The clerk's side of the counter: log book, stamp, monitor, a mug and a bell nobody rings.
            kit = new Kit { Chart = true }; B(kit, wood, 5.35f, 6.55f, 1.0f, 1.05f, 5.0f, 7.0f); B(kit, dark, 5.5f, 6.4f, 0, 1.0f, 5.05f, 6.95f);
            kit.Box(Shapes.Mat(Shapes.Hex("#23406E"), 0.3f), P(5.68f, 1.065f, 5.75f), V(0.36f, 0.03f, 0.5f)); kit.Box(white, P(5.68f, 1.083f, 5.75f), V(0.33f, 0.008f, 0.47f)); for (int i = 0; i < 9; i++) kit.Box(dark, P(5.56f + i * 0.03f, 1.0875f, 5.68f + i * 7 % 3 * 0.02f), V(0.004f, 0.001f, 0.17f + i * 5 % 4 * 0.03f)); kit.Tube(black, P(5.8f, 1.095f, 5.55f), P(5.66f, 1.095f, 5.63f), 0.005f, 6);
            kit.Dome(yellow, P(5.6f, 1.055f, 6.4f), 0.045f, 0.035f, 16, 5); kit.Tube(steel, P(5.6f, 1.09f, 6.4f), P(5.6f, 1.105f, 6.4f), 0.008f, 8); kit.Tube(red, P(6.35f, 1.05f, 6.55f), P(6.35f, 1.145f, 6.55f), 0.042f, 18); kit.Tube(wood, P(6.2f, 1.07f, 5.3f), P(6.2f, 1.13f, 5.3f), 0.018f, 10, true, 0.028f); kit.Box(black, P(6.2f, 1.06f, 5.3f), V(0.05f, 0.02f, 0.08f)); kit.Build(root, "Clerk's counter", true, true); BlockRect(5, 5, 7, 7);
            Put(new[] { "computerScreen" }, V(6.3f, 1.05f, 6.05f), 90, V(0.5f, 0.42f, 0.18f), false); Put(new[] { "chairDesk", "chair" }, V(7.45f, 0, 7.4f), 200, V(0.55f, 1.0f, 0.55f), false); Town.Sign(P(5.94f, 2.3f, 6), 270, "SIGN FOR EVERYTHING", "#26385A", 1.7f, 0.2f, root); yield return null;
            // Where you wait: two chairs, a cooler, notices.
            foreach (float z in new[] { 9.2f, 10.0f }) Put(new[] { "chairModernCushion", "chair" }, V(0.6f, 0, z), 90, V(0.55f, 0.9f, 0.55f), false); Put(new[] { "waterCooler" }, V(0.5f, 0, 11.2f), 90, V(0.34f, 1.25f, 0.34f)); Put(new[] { "notice", "pinboard" }, V(0.06f, 1.55f, 6.4f), 90, V(1.6f, 1.0f, 0.05f), false); Put(new[] { "locker" }, V(3.2f, 0, 12.7f), 180, V(1.8f, 1.95f, 0.5f)); yield return null;

            // ---- The racks: a box for everything anybody ever said wasn't theirs.
            var carton = Shapes.Mat(Shapes.Hex("#A9835A"), 0.12f); var pale = Shapes.Mat(Shapes.Hex("#C4A27A"), 0.12f); var lid = Shapes.Mat(Shapes.Hex("#8B6843"), 0.12f); var tape = Shapes.Mat(Shapes.Hex("#C8362C"), 0.35f); var bag = Shapes.Mat(Shapes.Hex("#C9D6DC"), 0.85f); var blue = Shapes.Mat(Shapes.Hex("#2F5C8A"), 0.3f); var rng = new System.Random(44117);
            float R() => (float)rng.NextDouble();
            for (int r = 0; r < EvRacks.Length + 1; r++)
            {
                bool wall = r == EvRacks.Length; float cx = wall ? 17.72f : EvRacks[r], half = wall ? 0.24f : 0.45f; kit = new Kit { Chart = true };
                for (float z = RackZ0; z <= RackZ1 + 0.01f; z += (RackZ1 - RackZ0) / 4) foreach (float s in new[] { -half + 0.02f, half - 0.02f }) B(kit, steel, cx + s - 0.02f, cx + s + 0.02f, 0, 2.5f, z - 0.02f, z + 0.02f);
                foreach (float y in new[] { 0.1f, 0.7f, 1.3f, 1.9f })
                {
                    B(kit, steel, cx - half, cx + half, y, y + 0.03f, RackZ0, RackZ1);
                    foreach (int side in wall ? new[] { -1 } : new[] { -1, 1 })
                        for (float z = RackZ0 + 0.26f; z < RackZ1 - 0.2f; z += 0.47f)
                        {
                            // Room for the box that's yours.
                            if (r == 2 && side == 1 && y > 0.69f && y < 1.31f && z > 7.55f && z < 8.8f) continue; float pick = R(); if (pick < 0.07f) continue; float x = cx + (wall ? 0 : side * 0.225f), h = 0.27f + R() * 0.17f, turn = (R() - 0.5f) * 7, d = wall ? 0.4f : 0.4f; var at = P(x, y + 0.03f, z + (R() - 0.5f) * 0.03f); var q = Quaternion.Euler(0, turn, 0);
                            if (pick < 0.17f) { kit.Dome(bag, at, 0.15f + R() * 0.04f, 0.2f + R() * 0.1f, 12, 5); kit.Box(tape, at + V(side * 0.05f, 0.27f, 0), V(0.05f, 0.03f, 0.09f), turn); continue; }
                            if (pick < 0.21f) { kit.Tube(blue, at + V(0, 0.09f, -0.2f), at + V(0, 0.09f, 0.2f), 0.085f, 16); kit.Tube(white, at + V(0, 0.09f, -0.202f), at + V(0, 0.09f, 0.202f), 0.03f, 12); continue; }
                            var m = R() < 0.6f ? carton : pale; kit.Box(m, at + V(0, h / 2, 0), V(d, h, 0.42f), q, Vector2.one * 0.5f, false, true); kit.Box(lid, at + V(0, h - 0.025f, 0), V(d + 0.012f, 0.06f, 0.432f), q, Vector2.one * 0.5f, false, true);
                            kit.Box(white, at + q * V(side * (d / 2 + 0.002f), h * 0.45f, 0.02f), V(0.003f, 0.12f, 0.2f), q, Vector2.one * 0.5f, false, true); for (int i = 0; i < 3; i++) kit.Box(black, at + q * V(side * (d / 2 + 0.0045f), h * 0.45f + 0.035f - i * 0.03f, 0.02f), V(0.001f, 0.009f, 0.15f - i * 0.03f), q, Vector2.one * 0.5f, false, true); if (R() < 0.55f) kit.Box(tape, at + V(0, h / 2 + 0.004f, 0), V(d + 0.016f, h + 0.012f, 0.05f), q, Vector2.one * 0.5f, false, true);
                        }
                }
                kit.Build(root, "Rack " + "ABCD"[r], true, true); BlockRect(wall ? 17 : (int)cx, 1, wall ? 18 : (int)cx + 1, 9); if (!wall) { Town.Sign(P(cx, 2.36f, RackZ0 - 0.04f), 0, "" + "ABC"[r], "#26385A", 0.5f, 0.3f, root); Town.Sign(P(cx, 2.36f, RackZ1 + 0.04f), 180, "" + "ABC"[r], "#26385A", 0.5f, 0.3f, root); } yield return null;
            }

            // ---- The back: a gun rack, a table, a pallet of money in shrink wrap, and somebody's motorcycle.
            kit = new Kit { Chart = true }; B(kit, dark, 13.0f, 16.6f, 0.9f, 2.1f, 12.86f, 12.93f); for (int i = 0; i < 12; i++) { float x = 13.2f + i * 0.29f; bool shorty = i % 4 == 3; float top = shorty ? 1.75f : 2.02f; kit.Tube(black, P(x, 1.35f, 12.78f), P(x, top, 12.78f), 0.013f, 8); kit.Box(i % 3 == 0 ? wood : black, P(x, 1.12f, 12.78f), V(0.045f, 0.3f, 0.09f), Quaternion.Euler(8, 0, 0), Vector2.one * 0.5f, false, true); kit.Box(black, P(x, 1.36f, 12.77f), V(0.05f, 0.18f, 0.06f)); kit.Box(white, P(x, 1.0f, 12.72f), V(0.05f, 0.07f, 0.003f)); }
            B(kit, wood, 8.7f, 10.5f, 0.78f, 0.82f, 11.0f, 11.8f); foreach (float x in new[] { 8.78f, 10.42f }) foreach (float z in new[] { 11.08f, 11.72f }) B(kit, dark, x - 0.03f, x + 0.03f, 0, 0.78f, z - 0.03f, z + 0.03f); kit.Tube(dark, P(10.2f, 0.82f, 11.6f), P(10.2f, 1.2f, 11.6f), 0.012f, 8); kit.Tube(dark, P(10.2f, 1.2f, 11.6f), P(9.9f, 1.32f, 11.45f), 0.01f, 8); kit.Tube(blue, P(9.9f, 1.33f, 11.45f), P(9.84f, 1.24f, 11.42f), 0.03f, 14, true, 0.075f);
            for (int i = 0; i < 5; i++) B(kit, wood, 11.9f + i * 0.27f, 12.1f + i * 0.27f, 0.1f, 0.13f, 10.7f, 11.9f); foreach (float z in new[] { 10.75f, 11.3f, 11.85f }) B(kit, wood, 11.9f, 13.18f, 0, 0.1f, z - 0.05f, z + 0.05f); kit.Build(root, "Back of the room", true, true); BlockRect(8, 11, 11, 12); BlockRect(11, 10, 14, 12); BlockRect(13, 12, 17, 13); yield return null;
            Town.Sign(P(14.8f, 2.35f, 12.9f), 180, "DO NOT TOUCH. YES, YOU, COLE.", "#8E2A20", 2.8f, 0.24f, root); Put(new[] { "filing" }, V(7.2f, 0, 12.6f), 180, V(0.5f, 1.35f, 0.55f)); Put(new[] { "filing" }, V(7.8f, 0, 12.6f), 180, V(0.5f, 1.35f, 0.55f)); yield return null;

            // ---- What's worth taking: banded money in clear bags, on the pallet, the table and the shelves.
            var note = Shapes.Mat(Shapes.Hex("#8FA889"), 0.1f); var paper = Shapes.Mat(Shapes.Hex("#E2E6D6"), 0.1f); var band = Shapes.Mat(Shapes.Hex("#B0533A"), 0.2f); var pk = new Kit { Chart = true };
            for (int i = 0; i < 24; i++) { var at = V(-0.13f + i % 2 * 0.25f, 0.03f + i / 8 * 0.058f, -0.24f + i / 2 % 4 * 0.16f); float yaw = i * 53 % 9 - 4; pk.Box(paper, at, V(0.235f, 0.052f, 0.14f), yaw); pk.Box(note, at + V(0, 0.0266f, 0), V(0.235f, 0.0012f, 0.14f), yaw); pk.Box(band, at, V(0.035f, 0.055f, 0.143f), yaw); } pk.Box(tape, V(0.0f, 0.18f, 0.3f), V(0.3f, 0.006f, 0.06f)); pk.Box(white, V(-0.05f, 0.181f, 0.0f), V(0.16f, 0.003f, 0.1f)); var pile = pk.Build(root, "Seized money"); bool first = true;
            void Take(Vector3 at, Vector3 from, int worth) { var g = first ? pile : Object.Instantiate(pile, root); first = false; g.transform.position = at; Loots.Add(new Loot { At = at, From = from, Worth = worth, Thing = g }); }
            for (int i = 0; i < 4; i++) Take(P(12.22f + i % 2 * 0.62f, 0.13f, 10.98f + i / 2 * 0.64f), i % 2 == 0 ? P(11.5f, 0, 9.7f) : P(14.4f, 0, 11.2f), 13000 + i * 5 % 4 * 2500); Take(P(9.1f, 0.82f, 11.35f), P(8.6f, 0, 10.4f), 11000); yield return null;
            // Three open cartons on the floor between the racks, on their way to a shelf.
            kit = new Kit { Chart = true }; foreach (var (x, z) in new[] { (9.35f, 4.2f), (12.35f, 6.8f), (15.35f, 3.4f) }) { foreach (float s in new[] { -1f, 1f }) { kit.Box(carton, P(x + s * 0.29f, 0.17f, z), V(0.012f, 0.34f, 0.72f)); kit.Box(carton, P(x, 0.17f, z + s * 0.36f), V(0.58f, 0.34f, 0.012f)); kit.Box(pale, P(x + s * 0.38f, 0.31f, z), V(0.2f, 0.008f, 0.7f), Quaternion.Euler(0, 0, -s * 38), Vector2.one * 0.5f, false, true); } Take(P(x, 0.06f, z), P(x + 0.95f, 0, z), 9000 + (int)(z * 10) % 5 * 1500); } kit.Build(root, "Open cartons", true, true); yield return null;

            // ---- And the box that's yours: everything they ever took, with a tag on it.
            YourThings = Group("Yours", V(14.72f, 0.73f, 8.2f)); kit = new Kit { Chart = true }; foreach (float s in new[] { -1f, 1f }) { kit.Box(pale, V(s * 0.2f, 0.16f, 0), V(0.012f, 0.32f, 0.8f)); kit.Box(pale, V(0, 0.16f, s * 0.4f), V(0.4f, 0.32f, 0.012f)); } kit.Box(pale, V(0, 0.01f, 0), V(0.4f, 0.012f, 0.8f)); string[] hues = { "#5BAA6E", "#C98F5E", "#8E6CDE", "#4FA3FF", "#E9EEF2", "#5FD3E6", "#C2185B", "#F2C94C" }; for (int i = 0; i < 14; i++) { var m = Shapes.Mat(Shapes.Hex(hues[i % hues.Length]), 0.6f); kit.Dome(m, V(-0.11f + i % 3 * 0.11f, 0.2f + i / 9 * 0.05f, -0.32f + i % 7 * 0.075f), 0.055f, 0.1f, 10, 4); }
            for (int i = 0; i < 6; i++) { kit.Box(paper, V(-0.05f + i % 2 * 0.02f, 0.2f + i * 0.026f, 0.27f), V(0.155f, 0.024f, 0.066f), i * 5 % 9); kit.Box(band, V(-0.05f + i % 2 * 0.02f, 0.2f + i * 0.026f, 0.27f), V(0.026f, 0.0255f, 0.068f), i * 5 % 9); } kit.Box(yellow, V(0.208f, 0.17f, 0), V(0.004f, 0.16f, 0.42f)); kit.Build(YourThings.transform, "Box", true, true);
            YourFile = Group("Your file", V(9.75f, 0.82f, 11.3f)); kit = new Kit { Chart = true }; for (int i = 0; i < 7; i++) kit.Box(i % 2 == 0 ? white : paper, V(0.004f * (i % 3), 0.006f + i * 0.007f, 0), V(0.225f, 0.006f, 0.3f), i * 7 % 5 - 2); kit.Box(red, V(0, 0.058f, 0), V(0.25f, 0.006f, 0.33f), 1); kit.Box(white, V(0.0f, 0.062f, 0.05f), V(0.13f, 0.002f, 0.06f), 1); kit.Box(black, V(0, 0.0635f, 0.05f), V(0.1f, 0.001f, 0.012f), 1); kit.Build(YourFile.transform, "File", true, true); yield return null;

            foreach (var at in new[] { V(3, 3.0f, 6), V(10, 3.0f, 5.5f), V(15.5f, 3.0f, 5.5f), V(12, 3.0f, 11) }) { var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.position = O + at; l.type = LightType.Point; l.range = 9; l.intensity = 1.1f; l.color = Shapes.Hex("#EAF2FF"); l.shadows = LightShadows.None; }
            Person("clerk", "Officer Pruitt", "Casual_Bald", 1, 2, 102, 102, V(7.35f, 0, 6.0f), 270, false).gameObject.AddComponent<Gesture>().Set(Gesture.Kind.Write, P(6.4f, 1.06f, 6.0f), true); Person("patrol", "Officer Lowe", "Casual3_Male", 3, 4, 102, 102, V(10.2f, 0, 9.9f), 90, false);
        }

        /// 0 shut, 1 open.
        public void SetEvidenceGate(float open)
        {
            if (EvidenceGate == null) return; EvidenceGate.localRotation = Quaternion.Euler(0, 95 * Mathf.SmoothStep(0, 1, open), 0); bool shut = open < 0.4f; if (shut == evGateShut) return; evGateShut = shut; Grid.SetWall(new Vector2Int((int)O.x + (int)EvCage - 1, (int)O.z + 2), new Vector2Int((int)O.x + (int)EvCage, (int)O.z + 2), shut);
        }

        /// A rack between the two of you.
        public bool BehindRacks(Vector3 a, Vector3 b)
        {
            a -= O; b -= O; for (int i = 1; i < 16; i++) { var q = Vector3.Lerp(a, b, i / 16f); if (q.z < RackZ0 || q.z > RackZ1) continue; foreach (float x in EvRacks) if (Mathf.Abs(q.x - x) < 0.45f) return true; } return false;
        }
    }
}
