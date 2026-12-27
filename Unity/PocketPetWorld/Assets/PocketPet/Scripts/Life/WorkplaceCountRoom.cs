using UnityEngine;

namespace PocketPet
{
    /// What's behind the back wall of the Golden Ace: a staff door, a plain corridor, and the count room, where the
    /// night's money goes across a glass table under a skylight.
    public partial class Workplace
    {
        public const float AceD = 29, AceWall = 20, AceCount = 22.7f, AceDoorX = 12.5f, AceCountDoorX = 16.5f;
        const float AceX0 = 7, AceX1 = 20;
        public Transform StaffDoor { get; private set; }
        public Transform Skylight { get; private set; }
        public Transform[] Beams { get; private set; }
        public Vector3 StaffDoorAt => P(AceDoorX, 0, AceWall - 0.9f);
        public Vector3 RopeAt => P(9.6f, 0, 27.2f);
        public Vector3 CardAt => P(AceDoorX + 0.85f, 1.25f, AceWall - 0.16f);
        bool staffShut;

        System.Collections.IEnumerator CountRoomSteps(int seed)
        {
            float H = Skin.H; var plaster = Surf.Get("plaster", "#C9CCC8", 1); var velvet = Surf.Get("panel", "#6A412A", 1) ?? plaster; var steel = Shapes.Mat(Shapes.Hex("#A8AEB4"), 0.7f); var dark = Shapes.Mat(Shapes.Hex("#2A2E34"), 0.5f); var tile = Surf.Get("tile", "#8C9196", 1); var line = Shapes.Mat(Shapes.Hex("#E2B93B"), 0.3f); var black = Shapes.Mat(Shapes.Hex("#101216"), 0.5f);
            // Walls: low part and the part over your head, so the room still opens up from above.
            void Wall(Material m, float x0, float x1, float z0, float z1) { var c = P((x0 + x1) / 2, 0, (z0 + z1) / 2); var s = V(x1 - x0, 0, z1 - z0); Shapes.Box(root, c + V(0, 0.55f, 0), V(s.x, 1.1f, s.z), m, "Back wall"); UpperWall(c + V(0, (1.1f + H) / 2, 0), V(s.x, H - 1.1f, s.z), m); }
            void Over(Material m, float x0, float x1, float z0, float z1, float y0) => UpperWall(P((x0 + x1) / 2, (y0 + H) / 2, (z0 + z1) / 2), V(x1 - x0, H - y0, z1 - z0), m);
            const float dh = 0.55f; Wall(velvet, 0, AceDoorX - dh, AceWall, AceWall + 0.2f); Wall(velvet, AceDoorX + dh, W, AceWall, AceWall + 0.2f); Over(velvet, AceDoorX - dh, AceDoorX + dh, AceWall, AceWall + 0.2f, 2.15f);
            Wall(plaster, AceX0, AceCountDoorX - dh, AceCount, AceCount + 0.15f); Wall(plaster, AceCountDoorX + dh, AceX1, AceCount, AceCount + 0.15f); Over(plaster, AceCountDoorX - dh, AceCountDoorX + dh, AceCount, AceCount + 0.15f, 2.15f);
            Wall(plaster, 0, AceX0, AceWall + 0.2f, AceD - 0.05f); Wall(plaster, AceX1, W, AceWall + 0.2f, AceD - 0.05f); yield return null;
            // The gamblers' side is walnut; back here it's painted block, all the way round and overhead.
            Wall(plaster, AceX0, AceDoorX - dh, AceWall + 0.2f, AceWall + 0.215f); Wall(plaster, AceDoorX + dh, AceX1, AceWall + 0.2f, AceWall + 0.215f); Over(plaster, AceDoorX - dh, AceDoorX + dh, AceWall + 0.2f, AceWall + 0.215f, 2.15f); Wall(plaster, AceX0, AceX1, AceD - 0.09f, AceD - 0.05f);
            foreach (var (x0, x1, z0, z1) in new[] { (AceX0, AceX1, AceWall + 0.2f, 26.5f), (AceX0, AceX1, 27.9f, AceD - 0.05f), (AceX0, 8.84f, 26.5f, 27.9f), (10.36f, AceX1, 26.5f, 27.9f) }) UpperWall(P((x0 + x1) / 2, H - 0.05f, (z0 + z1) / 2), V(x1 - x0, 0.03f, z1 - z0), plaster); yield return null;
            WallX((int)AceWall, 0, (int)W, (int)AceDoorX); for (int x = 0; x < (int)W; x++) for (int z = (int)AceWall; z < (int)AceD; z++) if (x < (int)AceX0 || x >= (int)AceX1) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z)); WallX(23, (int)AceX0, (int)AceX1, (int)AceCountDoorX);
            var k = new Kit { Chart = true }; void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => k.Box(m, P((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(x1 - x0, y1 - y0, z1 - z0));
            B(tile, AceX0, AceX1, 0, 0.012f, AceWall + 0.1f, AceD - 0.05f); foreach (float z in new[] { 20.32f, 22.56f }) B(line, AceX0, AceX1, 0.012f, 0.016f, z - 0.03f, z + 0.03f);
            foreach (float z in new[] { 20.215f, 22.685f, 22.865f }) B(dark, AceX0, AceX1, 0.012f, 0.13f, z - 0.012f, z + 0.012f);
            // Pipes, a fire box, lockers' worth of notices, a mop bucket: a corridor nobody was meant to see.
            foreach (float y in new[] { 2.95f, 3.12f }) k.Tube(steel, P(AceX0, y, 22.45f), P(AceX1, y, 22.45f), 0.05f, 10); for (int i = 0; i < 6; i++) k.Box(dark, P(8 + i * 2.2f, 3.04f, 22.5f), V(0.05f, 0.36f, 0.16f)); k.Build(root, "Corridor", true, true); yield return null;
            Put(new[] { "locker" }, V(8.2f, 0, 22.3f), 0, V(1.6f, 1.95f, 0.5f)); Put(new[] { "notice", "pinboard" }, V(11.0f, 1.55f, 22.66f), 0, V(1.4f, 0.9f, 0.05f), false); yield return null;
            Town.Sign(P(AceDoorX, 2.42f, AceWall - 0.03f), 180, "STAFF ONLY", "#1E1A14", 1.3f, 0.26f, root); Town.Sign(P(AceCountDoorX, 2.42f, AceCount - 0.03f), 180, "COUNT ROOM", "#8E2A20", 1.4f, 0.26f, root);
            // The staff door and its card reader.
            StaffDoor = Group("Staff door", V(AceDoorX - dh, 0, AceWall + 0.1f)).transform; k = new Kit { Chart = true }; k.Box(dark, V(dh, 1.06f, 0), V(dh * 2 - 0.02f, 2.12f, 0.055f)); k.Box(steel, V(dh, 0.25f, -0.03f), V(dh * 2 - 0.1f, 0.4f, 0.006f)); k.Box(steel, V(dh * 2 - 0.16f, 1.05f, -0.045f), V(0.05f, 0.24f, 0.03f)); k.Tube(steel, V(dh * 2 - 0.16f, 1.05f, -0.09f), V(dh * 2 - 0.3f, 1.05f, -0.09f), 0.012f, 8); k.Build(StaffDoor, "Leaf");
            k = new Kit { Chart = true }; var card = CardAt; k.Box(black, card, V(0.09f, 0.15f, 0.03f)); k.Box(Shapes.Glow(Shapes.Hex("#FF5A3C")), card + V(0, 0.05f, -0.017f), V(0.05f, 0.012f, 0.004f)); k.Box(steel, card + V(0.035f, -0.02f, -0.017f), V(0.008f, 0.09f, 0.006f)); k.Build(root, "Card reader", false, true); staffShut = false; SetStaffDoor(0); yield return null;

            // The count room: a glass table, machines, trolleys of banded money, shelves of coin bags, and everything on camera.
            k = new Kit { Chart = true }; var top = Shapes.Mat(Shapes.Hex("#BFDDE4"), 0.9f); void Table(float x, float z, float w, float d) { B(top, x - w / 2, x + w / 2, 0.86f, 0.89f, z - d / 2, z + d / 2); foreach (float a in new[] { -1f, 1f }) foreach (float b in new[] { -1f, 1f }) k.Box(steel, P(x + a * (w / 2 - 0.06f), 0.43f, z + b * (d / 2 - 0.06f)), V(0.05f, 0.86f, 0.05f)); B(steel, x - w / 2, x + w / 2, 0.84f, 0.86f, z - d / 2, z - d / 2 + 0.05f); B(steel, x - w / 2, x + w / 2, 0.84f, 0.86f, z + d / 2 - 0.05f, z + d / 2); }
            Table(13.5f, 25.6f, 3.6f, 1.2f); Block(V(13.5f, 0, 25.6f), 0, V(3.6f, 0.9f, 1.2f));
            // Counting machines with a stack in the hopper.
            for (int i = 0; i < 3; i++) { float x = 12.3f + i * 1.2f; k.Box(dark, P(x, 1.0f, 25.75f), V(0.3f, 0.22f, 0.26f)); k.Box(black, P(x, 1.12f, 25.7f), V(0.26f, 0.05f, 0.16f)); k.Box(Shapes.Glow(Shapes.Hex("#54F08A")), P(x + 0.07f, 1.04f, 25.618f), V(0.1f, 0.04f, 0.004f)); k.Box(Shapes.Mat(Shapes.Hex("#8FA889"), 0.1f), P(x, 1.16f, 25.74f), V(0.155f, 0.05f, 0.066f)); }
            for (int i = 0; i < 3; i++) { float x = 10.6f + i * 2.8f; foreach (float y in new[] { 0.3f, 0.95f, 1.6f, 2.05f }) B(steel, x - 1.1f, x + 1.1f, y, y + 0.03f, 28.2f, 28.75f); foreach (float px in new[] { -1.08f, 1.08f }) foreach (float pz in new[] { 28.22f, 28.73f }) k.Box(steel, P(x + px, 1.03f, pz), V(0.05f, 2.06f, 0.05f)); Block(V(x, 0, 28.5f), 0, V(2.2f, 2, 0.5f)); }
            var sack = Shapes.Mat(Shapes.Hex("#C9BFA4"), 0.08f); for (int i = 0; i < 21; i++) { float x = 10.6f + i / 7 * 2.8f - 0.9f + i % 7 * 0.3f; k.Dome(sack, P(x, 0.33f, 28.48f), 0.13f, 0.26f, 12, 5); k.Tube(line, P(x, 0.55f, 28.48f), P(x, 0.58f, 28.48f), 0.045f, 8); }
            // The skylight, with its frame.
            foreach (var (x, z, sx, sz) in new[] { (9.6f, 26.5f, 1.6f, 0.08f), (9.6f, 27.9f, 1.6f, 0.08f), (8.84f, 27.2f, 0.08f, 1.4f), (10.36f, 27.2f, 0.08f, 1.4f) }) k.Box(steel, P(x, H - 0.09f, z), V(sx, 0.14f, sz)); k.Build(root, "Count room", true, true); yield return null;
            var pane = Shapes.Box(root, P(9.6f, H - 0.035f, 27.2f), V(1.45f, 0.02f, 1.35f), Shapes.Mat(Shapes.Hex("#20304A"), 0.95f), "Skylight pane"); Skin.Tall.Add(pane);
            Skylight = Group("Rope", V(9.6f, 0, 27.2f)).transform; k = new Kit(); var rope = Shapes.Mat(Shapes.Hex("#E2DCC8"), 0.1f); for (int i = 0; i < 24; i++) k.Tube(i % 2 == 0 ? rope : dark, V(0, H * i / 24, 0), V(0, H * (i + 1) / 24, 0), 0.016f, 8, false); k.Build(Skylight, "Rope", false); Skylight.gameObject.SetActive(false);
            // Red beams, for after the lights go out.
            Beams = new Transform[3]; var red = Shapes.Glow(Shapes.Hex("#FF2A2A")); for (int i = 0; i < 3; i++) { Beams[i] = Group("Beam", V(AceX0, 0, 24 + i)).transform; Beams[i].gameObject.SetActive(false); var bk = new Kit(); foreach (float y in new[] { 0.35f, 0.95f, 1.5f }) bk.Tube(red, V(0, y, 0), V(AceX1 - AceX0, y, 0), 0.006f, 5, false); bk.Build(Beams[i], "Light", false); }
            foreach (var at in new[] { V(13.5f, 3.6f, 25.6f), V(13, 3.4f, 21.4f) }) { var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.position = O + at; l.type = LightType.Point; l.range = 9; l.intensity = 1.3f; l.color = Shapes.Hex("#EAF2FF"); l.shadows = LightShadows.None; } yield return null;
            Stander("counter1", "Casual2_Male", seed + 21, V(12.4f, 0, 26.7f), 180, Gesture.Kind.Count, P(12.4f, 0.95f, 25.9f)); Stander("counter2", "Casual2_Female", seed + 24, V(14.7f, 0, 26.7f), 180, Gesture.Kind.Count, P(14.7f, 0.95f, 25.9f)); Person("backguard", "Security", "Casual_Bald", 2, 0, 1, 1, V(8.0f, 0, 21.3f), 90, false); yield return null;

            // Everything worth taking.
            var note = Shapes.Mat(Shapes.Hex("#8FA889"), 0.1f); var paper = Shapes.Mat(Shapes.Hex("#E2E6D6"), 0.1f); var band = Shapes.Mat(Shapes.Hex("#B0533A"), 0.2f); var pk = new Kit { Chart = true };
            for (int i = 0; i < 36; i++) { var at = V(-0.62f + i % 6 * 0.25f, 0.03f + i / 12 * 0.058f, i / 6 % 2 * 0.16f - 0.08f); float yaw = i * 53 % 9 - 4; pk.Box(paper, at, V(0.235f, 0.052f, 0.14f), yaw); pk.Box(note, at + V(0, 0.0266f, 0), V(0.235f, 0.0012f, 0.14f), yaw); pk.Box(band, at, V(0.035f, 0.055f, 0.143f), yaw); } var pile = pk.Build(root, "Money"); bool first = true;
            void Take(Vector3 at, Vector3 from, int worth) { var g = first ? pile : Object.Instantiate(pile, root); first = false; g.transform.position = at; Loots.Add(new Loot { At = at, From = from, Worth = worth, Thing = g }); }
            for (int i = 0; i < 3; i++) for (int r = 0; r < 2; r++) Take(P(10.6f + i * 2.8f, r == 0 ? 0.98f : 1.63f, 28.45f), P(10.6f + i * 2.8f, 0, 27.6f), 24000 + (i * 5 + r * 3) % 4 * 3000);
            Take(P(13.5f, 0.89f, 25.3f), P(13.5f, 0, 24.6f), 41000); Take(P(12.2f, 0.89f, 25.3f), P(12.2f, 0, 24.6f), 33000);
        }

        /// 0 shut, 1 open.
        public void SetStaffDoor(float open)
        {
            if (StaffDoor == null) return; StaffDoor.localRotation = Quaternion.Euler(0, -100 * Mathf.SmoothStep(0, 1, open), 0); bool shut = open < 0.4f; if (shut == staffShut) return; staffShut = shut; Grid.SetWall(new Vector2Int((int)O.x + (int)AceDoorX, (int)O.z + (int)AceWall - 1), new Vector2Int((int)O.x + (int)AceDoorX, (int)O.z + (int)AceWall), shut);
        }
    }
}
