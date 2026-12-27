using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Behind the front desk at Maple Police: the booking room with its height chart and three holding cells, and through
    /// a door the courtroom, with a bench, a jury and people who came to watch. Bars, sliding cell doors and the walls
    /// between rooms are shared with the prison.
    public partial class Workplace
    {
        public const float LockW = 32, LockD = 16;

        /// A sliding door made of bars. It stands in the way until it's open.
        public class BarGate { public Transform Leaf; public Vector3 Shut, Slide; public Vector2Int A, B; public bool Open; public float At; }
        public readonly List<BarGate> Gates = new List<BarGate>();
        public readonly List<Thing> Bunks = new List<Thing>();
        public Vector3 ChartAt, CameraAt, DefendAt, JudgeAt; public Thing WallPhone, HoldBunk;
        public readonly List<Avatar> Jury = new List<Avatar>();

        static Material BarSteel => Shapes.Mat(Shapes.Hex("#3E464D"), 0.62f);

        /// A run of bars from a to b (both on the floor), between two heights, with flat rails across.
        void Bars(Kit k, Vector3 a, Vector3 b, float y0, float y1, Material m)
        {
            var d = b - a; float len = d.magnitude; if (len < 0.05f) return; int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.125f)); float yaw = Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg;
            for (int i = 0; i <= n; i++) { var p = a + d * (i / (float)n); k.Tube(m, p + Vector3.up * y0, p + Vector3.up * y1, 0.0125f, 6, false); }
            foreach (var y in new[] { y0 + 0.05f, y0 + (y1 - y0) * 0.38f, y0 + (y1 - y0) * 0.72f, y1 - 0.05f }) k.Box(m, (a + b) / 2 + Vector3.up * y, V(len, 0.055f, 0.022f), yaw, 0.5f, true, true);
        }

        /// A sliding door of bars, 1.0 wide, in a wall that runs along x at z. It slides by its own width.
        BarGate BarDoor(float x, float z, bool open, float slide = 1.02f)
        {
            var g = Group("Cell door", V(x + 0.5f, 0, z)); var k = new Kit(); var m = BarSteel; Bars(k, V(-0.5f, 0, 0), V(0.5f, 0, 0), 0.04f, 2.2f, m); foreach (int e in new[] { -1, 1 }) k.Box(m, V(e * 0.49f, 1.12f, 0), V(0.05f, 2.2f, 0.045f), 0, 0.5f, true, true);
            k.Box(Shapes.Mat(Shapes.Hex("#596169"), 0.7f), V(-0.4f, 1.05f, 0), V(0.16f, 0.24f, 0.09f), 0, 0.5f, true, true); k.Tube(Shapes.Mat(Shapes.Hex("#1D2125"), 0.3f), V(-0.4f, 1.07f, -0.047f), V(-0.4f, 1.07f, 0.047f), 0.016f, 10); k.Build(g.transform, "Bars", true, true);
            var c = new Vector2Int((int)O.x + Mathf.FloorToInt(x + 0.01f), (int)O.z + Mathf.RoundToInt(z)); var gate = new BarGate { Leaf = g.transform, Shut = g.transform.position, Slide = V(slide, 0, 0), A = c - Vector2Int.up, B = c }; Gates.Add(gate); SetGate(gate, open, true); return gate;
        }

        public void SetGate(BarGate g, bool open, bool now = false)
        {
            if (g == null) return; g.Open = open; Grid.SetWall(g.A, g.B, !open); if (now) { g.At = open ? 1 : 0; g.Leaf.position = g.Shut + g.Slide * g.At; }
        }

        /// The doors roll the rest of the way. Called every frame while you're in here.
        public void GateTick(float dt)
        {
            foreach (var g in Gates) { float to = g.Open ? 1 : 0; if (Mathf.Abs(g.At - to) < 0.001f) continue; g.At = Mathf.MoveTowards(g.At, to, dt * 1.5f); g.Leaf.position = g.Shut + g.Slide * Mathf.SmoothStep(0, 1, g.At); }
        }

        /// A steel shelf of a bed with a thin mattress, a gray blanket and a flat pillow. Its head is at -z.
        void CellBunk(Kit k, Vector3 at, float yaw, bool made, string blanket = "#6E757B")
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => at + q * V(x, y, z); var steel = Shapes.Mat(Shapes.Hex("#6B737A"), 0.6f);
            k.Box(steel, A(0, 0.4f, 0), V(0.82f, 0.05f, 2.0f), yaw, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Box(steel, A(e * 0.36f, 0.19f, f * 0.93f), V(0.05f, 0.39f, 0.05f), yaw);
            k.Box(Shapes.Mat(Shapes.Hex("#8FA0A8"), 0.15f), A(0, 0.49f, 0), V(0.76f, 0.13f, 1.92f), yaw, 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#E4E3DC"), 0.15f), A(0, 0.59f, -0.74f), V(0.52f, 0.09f, 0.32f), yaw + 3, 0.5f, true, true);
            var wool = PocketPet.Surf.Get("weave", blanket) ?? Shapes.Mat(Shapes.Hex(blanket), 0.1f); if (made) { k.Box(wool, A(0, 0.565f, 0.24f), V(0.8f, 0.035f, 1.42f), yaw, 0.5f, true, true); k.Box(wool, A(0.4f, 0.47f, 0.24f), V(0.02f, 0.2f, 1.42f), yaw, 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#D8D7D0"), 0.15f), A(0, 0.585f, -0.42f), V(0.8f, 0.02f, 0.16f), yaw, 0.5f, true, true); }
            else for (int i = 0; i < 4; i++) k.Box(wool, A(0.05f - i * 0.05f, 0.6f + i % 2 * 0.035f, 0.35f + i * 0.17f), V(0.66f, 0.07f, 0.3f), yaw + 14 - i * 11, 0.5f, true, true);
        }

        /// The one-piece steel toilet and sink every cell has. Its back is at -z.
        void CellSink(Kit k, Vector3 at, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => at + q * V(x, y, z); var steel = PocketPet.Surf.Get("brushed", "#B9C0C4") ?? Shapes.Mat(Shapes.Hex("#B9C0C4"), 0.75f); var dark = Shapes.Mat(Shapes.Hex("#2A3036"), 0.6f);
            k.Box(steel, A(0, 0.52f, 0.12f), V(0.5f, 1.04f, 0.24f), yaw, 0.5f, true, true); k.Box(dark, A(0, 1.045f, 0.13f), V(0.34f, 0.012f, 0.16f), yaw, 0.5f, true, true); k.Tube(steel, A(0, 1.04f, 0.05f), A(0, 1.14f, 0.08f), 0.014f, 8); k.Tube(steel, A(0, 1.14f, 0.08f), A(0, 1.12f, 0.15f), 0.012f, 8);
            k.Cyl(steel, A(0, 0, 0.44f), 0.15f, 0.38f, 16, true, 0.5f, 0.21f); k.Cyl(steel, A(0, 0.38f, 0.44f), 0.22f, 0.035f, 18); k.Cyl(dark, A(0, 0.416f, 0.44f), 0.15f, 0.004f, 16); k.Box(Shapes.Mat(Shapes.Hex("#8C949A"), 0.8f), A(0, 1.5f, 0.02f), V(0.34f, 0.44f, 0.02f), yaw, 0.5f, true, true);
        }

        /// A pay phone on the wall: steel plate, hooks, a handset on its armored cord. It faces +z at yaw 0.
        GameObject PayPhone(Vector3 local, float yaw)
        {
            var g = Group("Wall phone", local); g.transform.rotation = Quaternion.Euler(0, yaw, 0); var k = new Kit(); var steel = PocketPet.Surf.Get("brushed", "#9AA2A8") ?? Shapes.Mat(Shapes.Hex("#9AA2A8"), 0.7f); var black = Shapes.Mat(Shapes.Hex("#17191C"), 0.5f);
            k.Box(steel, V(0, 1.42f, 0.03f), V(0.34f, 0.56f, 0.06f), 0, 0.5f, true, true); k.Box(black, V(0.05f, 1.36f, 0.066f), V(0.15f, 0.19f, 0.012f), 0, 0.5f, true, true);
            for (int r = 0; r < 4; r++) for (int c = 0; c < 3; c++) k.Box(Shapes.Mat(Shapes.Hex("#C9CED2"), 0.7f), V(0.005f + c * 0.045f, 1.43f - r * 0.045f, 0.075f), V(0.032f, 0.032f, 0.01f), 0, 0.5f, true, true);
            k.Box(Shapes.Mat(Shapes.Hex("#E8C547"), 0.4f), V(0.05f, 1.6f, 0.064f), V(0.2f, 0.09f, 0.006f), 0, 0.5f, true, true); k.Box(black, V(-0.115f, 1.43f, 0.095f), V(0.05f, 0.2f, 0.035f), 0, 0.5f, true, true); foreach (var y in new[] { 1.53f, 1.33f }) k.Tube(black, V(-0.115f, y, 0.075f), V(-0.115f, y, 0.115f), 0.032f, 12);
            Vector3 last = V(-0.115f, 1.31f, 0.1f); for (int i = 1; i <= 12; i++) { float t = i / 12f; var next = V(-0.115f + t * 0.1f, 1.31f - Mathf.Sin(t * Mathf.PI) * 0.42f - t * 0.12f, 0.1f - t * 0.05f); k.Tube(steel, last, next, 0.009f, 6, false); last = next; }
            k.Build(g.transform, "Phone", false, true); return g;
        }

        IEnumerator LockupSteps()
        {
            // ----- Booking and the holding cells: one long room, painted block and terrazzo -----
            var look = new Town.RoomLook { Floor = "terrazzo", FloorHex = "#A9AEB0", Wall = "brick", WallHex = "#D9DAD3", Dado = "paint", DadoHex = "#4F6B78", DadoH = 1.25f, Trim = "#3B4A54", Frame = "#22303C", Ceil = "grid", CeilHex = "#E9EAE6", H = 3.3f, Lamp = "panel", Glow = "#EEF4FF", Light = "#E6EEFF", Power = 2.0f, View = null, Decor = Furnish("#6E5A44", "#33475A", "#2D6CDF", "#C9CDD0", "#30465C", steel: true) };
            Chamber(look, 0, 0, 12, 16, Doorway(2, 2.2f), Doorway(3, 2.5f, 1.1f, 2.3f)); yield return null;
            var door = Group("Exit door", V(0.1f, 0, 2.2f)); Town.Fit.Door(door.transform, Vector3.zero, 270, "#33475A", true, "EXIT", "#1F9D5C"); Exit = MakeThing(door, "exit", "Way out", V(1.1f, 0, 2.2f), 270); EntryYaw = 70; yield return null;

            // The counter, a computer, the fingerprint glass, and a clerk who has seen it all.
            for (int i = 0; i < 3; i++) Put(new[] { "kitchenBar" }, V(5.0f + i, 0, 4.0f), 0, V(1.0f, 1.08f, 0.7f)); yield return null;
            Put(new[] { "computerScreen" }, V(5.0f, 1.08f, 3.9f), 0, V(0.52f, 0.42f, 0.18f), false); Put(new[] { "computerKeyboard" }, V(5.0f, 1.08f, 3.62f), 0, V(0.42f, 0.03f, 0.15f), false); Put(new[] { "mug" }, V(5.55f, 1.08f, 3.75f), 40, V(0.09f, 0.1f, 0.09f), false);
            { var k = new Kit(); var black = Shapes.Mat(Shapes.Hex("#1E2226"), 0.5f); k.Box(black, P(6.6f, 1.11f, 4.08f), V(0.3f, 0.07f, 0.24f), 0, 0.5f, true, true); k.Box(Shapes.Glow(Shapes.Hex("#3FBF7A")), P(6.6f, 1.148f, 4.08f), V(0.2f, 0.006f, 0.15f), 0, 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#8A6A45"), 0.3f), P(7.2f, 1.12f, 3.98f), V(0.42f, 0.09f, 0.3f), 8, 0.5f, true, true); k.Build(root, "Counter things", false, true); }
            Put(new[] { "filing" }, V(4.2f, 0, 0.5f), 0, V(0.5f, 1.35f, 0.6f)); Put(new[] { "filing" }, V(4.75f, 0, 0.5f), 0, V(0.5f, 1.35f, 0.6f)); Put(new[] { "waterCooler" }, V(9.6f, 0, 0.5f), 0, V(0.36f, 1.35f, 0.36f)); Put(new[] { "caseBoard" }, V(7.2f, 0.95f, 0.14f), 0, V(2.2f, 1.25f, 0.06f), false); yield return null;
            Person("clerkcop", "Officer Cole", "Casual2_Male", 1, 2, 102, 102, V(6.2f, 0, 2.7f), 0, false); ArmyKit.Hat(People["clerkcop"], ArmyKit.Police); yield return null;

            // The height chart, the camera, and two lamps on stands.
            {
                var k = new Kit(); var white = Shapes.Mat(Shapes.Hex("#F0EFE8"), 0.25f); var ink = Shapes.Mat(Shapes.Hex("#23272B"), 0.2f); k.Box(white, P(11.86f, 1.45f, 7.6f), V(0.03f, 1.8f, 2.1f), 0, 0.5f, true, true);
                for (int i = 0; i <= 16; i++) k.Box(ink, P(11.842f, 0.7f + i * 0.1f, 7.6f), V(0.006f, i % 5 == 0 ? 0.018f : 0.007f, i % 5 == 0 ? 2.1f : 2.1f), 0, 0.5f, true, true); k.Build(root, "Height chart", false, true);
                foreach (var (y, t) in new[] { (0.75f, "80"), (1.25f, "130"), (1.75f, "180"), (2.25f, "230") }) foreach (var z in new[] { 6.72f, 8.48f }) Town.Sign(P(11.82f, y, z), 270, t, "#F0EFE8", 0.3f, 0.13f, root);
                ChartAt = P(11.3f, 0, 7.6f); CameraAt = P(8.7f, 1.45f, 7.6f); Put(new[] { "photoCam", "tripod" }, V(8.6f, 0, 7.6f), 90, V(0.6f, 1.5f, 0.6f)); foreach (var z in new[] { 6.1f, 9.1f }) Put(new[] { "softbox" }, V(8.9f, 0, z), z < 7 ? 60 : 120, V(0.6f, 1.95f, 0.6f)); yield return null;
                Person("photocop", "Officer Reyes", "Casual3_Female", 3, 4, 102, 102, V(7.7f, 0, 7.6f), 90, false); yield return null;
            }
            { var g = PayPhone(V(0.11f, 0, 6.4f), 90); var c = g.AddComponent<BoxCollider>(); c.center = V(0, 1.3f, 0.1f); c.size = V(0.6f, 1.2f, 0.4f); WallPhone = MakeThing(g, "wallphone", "Your one call", V(0.9f, 0, 6.4f), 270); }
            Put(new[] { "bench" }, V(0.5f, 0, 9.0f), 90, V(1.8f, 0.46f, 0.42f)); Town.Sign(P(3.2f, 2.65f, 0.13f), 0, "BOOKING", "#33475A", 1.7f, 0.34f, root); yield return null;

            // ----- The cells -----
            {
                var k = new Kit { Chart = true }; var m = BarSteel; var block = PocketPet.Surf.Get("brick", "#C9CCC4") ?? Look.Paint("#C9CCC4"); var paint = Look.Paint("#4F6B78");
                foreach (var x in new[] { 4f, 8f }) { k.Box(block, P(x, 1.65f, 13.45f), V(0.16f, 3.3f, 4.9f), 0, 0.5f, true, true); k.Box(paint, P(x, 0.62f, 13.45f), V(0.175f, 1.25f, 4.88f), 0, 0.5f, true, true); }
                WallX(11, 0, 12); WallZ(4, 11, 16); WallZ(8, 11, 16); yield return null;
                for (int c = 0; c < 3; c++) { float x0 = c * 4 + 0.1f; Bars(k, P(x0, 0, 11), P(c * 4 + 1, 0, 11), 0.02f, 3.28f, m); Bars(k, P(c * 4 + 2, 0, 11), P(c * 4 + 3.9f, 0, 11), 0.02f, 3.28f, m); Bars(k, P(c * 4 + 1, 0, 11), P(c * 4 + 2, 0, 11), 2.26f, 3.28f, m); CellBunk(k, P(c * 4 + 3.3f, 0, 14.4f), 180, c != 1, "#5E6E78"); CellSink(k, P(c * 4 + 0.7f, 0, 15.88f), 180); Block(V(c * 4 + 3.3f, 0, 14.4f), 0, V(0.8f, 1, 2.0f)); Block(V(c * 4 + 0.7f, 0, 15.6f), 0, V(0.5f, 1, 0.6f)); BarDoor(c * 4 + 1, 11.06f, c != 1); AddRoom(c * 4, 11, 4, 5, 3.3f); }
                var steps2 = k.BuildSteps(root, "Cells", true, true); while (steps2.MoveNext()) yield return null;
            }
            { var g = Group("Bunk", V(7.3f, 0, 14.4f)); var c = g.AddComponent<BoxCollider>(); c.center = V(0, 0.45f, 0); c.size = V(0.9f, 0.7f, 2.0f); HoldBunk = MakeThing(g, "holdbunk", "Bunk", V(6.4f, 0, 14.3f), 90); HoldBunk.Seat = P(7.3f, 0, 14.5f); HoldBunk.SeatYaw = 180; HoldBunk.SeatHeight = 0.58f; }
            // Somebody sleeping it off next door.
            var drunk = Avatar.Spawn(root, "Casual2_Male", 2, 5, 4, 3, "Sleeping it off"); drunk.transform.SetPositionAndRotation(P(11.3f, 0.58f, 14.0f), Quaternion.Euler(0, 180, 0)); drunk.Play("idle", false, true); drunk.Body.localRotation = Quaternion.Euler(-90, 0, 0); People["drunk"] = drunk; yield return null;

            // ----- The courtroom -----
            var oak = new Town.RoomLook { Floor = "planks", FloorHex = "#7A5536", Wall = "plaster", WallHex = "#E9E0CB", Dado = "panel", DadoHex = "#5E3E27", DadoH = 1.5f, Trim = "#5E3E27", Frame = "#3B2718", Ceil = "beams", CeilHex = "#F1EADB", H = 4.8f, Lamp = "globe", Glow = "#FFE9C4", Light = "#FFE2B4", Power = 2.6f, View = null, Decor = Furnish("#5E3E27", "#6B4730", "#7A2A22", "#4A2F1E", "#6E2B24") };
            Chamber(oak, 12, 0, 20, 16, Doorway(2, 2.5f, 1.1f, 2.3f)); WallZ(12, 0, 16, 2); yield return null;
            {
                var k = new Kit { Chart = true }; var wood = PocketPet.Surf.Get("timber", "#6B4429") ?? Look.Paint("#6B4429"); var dark = PocketPet.Surf.Get("timber", "#4A2E1B") ?? Look.Paint("#4A2E1B"); var red = PocketPet.Surf.Get("carpet", "#6E2B24") ?? Look.Paint("#6E2B24"); var gold = Shapes.Mat(Shapes.Hex("#C9A24A"), 0.8f);
                k.Box(red, P(17.2f, 0.006f, 8), V(9.8f, 0.012f, 1.7f), 0, 0.5f); k.Box(red, P(25.2f, 0.006f, 8), V(5.0f, 0.012f, 7.4f), 0, 0.5f);
                // The bench, up two steps, with the clerk's desk and the witness box beside it.
                k.Box(dark, P(29.9f, 0.3f, 8), V(4.0f, 0.6f, 6.2f), 0, 0.5f, true, true); k.Box(dark, P(28.6f, 0.15f, 11.5f), V(1.4f, 0.3f, 0.8f), 0, 0.5f, true, true); k.Box(wood, P(28.3f, 0.98f, 8), V(0.12f, 1.55f, 4.2f), 0, 0.5f, true, true); k.Box(dark, P(28.45f, 1.77f, 8), V(0.72f, 0.07f, 4.4f), 0, 0.5f, true, true);
                foreach (int e in new[] { -1, 1 }) { k.Box(wood, P(28.8f, 0.98f, 8 + e * 2.05f), V(1.1f, 1.55f, 0.12f), 0, 0.5f, true, true); k.Box(gold, P(28.225f, 1.6f, 8 + e * 1.0f), V(0.015f, 0.03f, 1.8f), 0, 0.5f, true, true); }
                for (int i = 0; i < 4; i++) { float z = 6.5f + i; k.Box(dark, P(28.228f, 0.95f, z), V(0.02f, 1.0f, 0.78f), 0, 0.5f, true, true); k.Box(wood, P(28.215f, 0.95f, z), V(0.02f, 0.84f, 0.62f), 0, 0.5f, true, true); }
                // A seal over the judge, columns, and paneling up to the ceiling.
                k.Box(dark, P(31.84f, 2.6f, 8), V(0.08f, 3.4f, 5.6f), 0, 0.5f, true, true); k.Tube(gold, P(31.8f, 3.3f, 8), P(31.74f, 3.3f, 8), 0.62f, 40); k.Tube(Shapes.Mat(Shapes.Hex("#26385A"), 0.4f), P(31.74f, 3.3f, 8), P(31.72f, 3.3f, 8), 0.53f, 40); k.Tube(gold, P(31.72f, 3.3f, 8), P(31.7f, 3.3f, 8), 0.05f, 10); k.Box(gold, P(31.71f, 3.45f, 8), V(0.02f, 0.03f, 0.62f), 0, 0.5f, true, true); k.Tube(gold, P(31.71f, 3.0f, 8), P(31.71f, 3.5f, 8), 0.018f, 8);
                foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 2; i++) k.Tube(gold, P(31.71f, 3.45f, 8 + e * 0.3f), P(31.71f, 3.2f, 8 + e * (0.18f + i * 0.24f)), 0.008f, 6); k.Box(gold, P(31.71f, 3.19f, 8 + e * 0.3f), V(0.02f, 0.03f, 0.28f), 0, 0.5f, true, true); }
                foreach (var z in new[] { 4.9f, 11.1f }) { k.Cyl(PocketPet.Surf.Get("marble", "#E6DECE") ?? Look.Paint("#E6DECE"), P(31.6f, 0, z), 0.24f, 4.5f, 20, true, 0.5f, 0.2f); k.Box(gold, P(31.6f, 4.5f, z), V(0.6f, 0.12f, 0.6f), 0, 0.5f, true, true); k.Box(dark, P(31.6f, 0.1f, z), V(0.6f, 0.2f, 0.6f), 0, 0.5f, true, true); }
                // The witness box, the rail the public stays behind, and the jury box.
                k.Box(dark, P(28.9f, 0.15f, 3.6f), V(1.7f, 0.3f, 1.7f), 0, 0.5f, true, true); foreach (var (x, z, w, d) in new[] { (28.05f, 3.6f, 0.08f, 1.7f), (28.9f, 4.42f, 1.7f, 0.08f) }) { k.Box(wood, P(x, 0.72f, z), V(w, 0.85f, d), 0, 0.5f, true, true); k.Box(dark, P(x, 1.17f, z), V(w + 0.1f, 0.05f, d + 0.1f), 0, 0.5f, true, true); }
                foreach (var (z0, z1) in new[] { (0.1f, 7.2f), (8.8f, 15.9f) }) { k.Box(dark, P(20.6f, 0.95f, (z0 + z1) / 2), V(0.14f, 0.08f, z1 - z0), 0, 0.5f, true, true); k.Box(dark, P(20.6f, 0.08f, (z0 + z1) / 2), V(0.12f, 0.12f, z1 - z0), 0, 0.5f, true, true); for (float z = z0 + 0.16f; z < z1; z += 0.17f) k.Cyl(wood, P(20.6f, 0.12f, z), 0.024f, 0.8f, 8, false, 0.5f, 0.018f); k.Box(dark, P(20.6f, 0.55f, z0 < 1 ? z1 : z0), V(0.18f, 1.1f, 0.18f), 0, 0.5f, true, true); }
                k.Box(dark, P(25, 0.1f, 14.95f), V(6.2f, 0.2f, 1.9f), 0, 0.5f, true, true); k.Box(wood, P(25, 0.62f, 13.85f), V(6.4f, 0.95f, 0.1f), 0, 0.5f, true, true); k.Box(dark, P(25, 1.12f, 13.85f), V(6.5f, 0.06f, 0.2f), 0, 0.5f, true, true); foreach (var x in new[] { 21.85f, 28.15f }) k.Box(wood, P(x, 0.62f, 14.9f), V(0.1f, 0.95f, 2.0f), 0, 0.5f, true, true);
                // Pews for whoever came to watch.
                foreach (var x in new[] { 14.6f, 16.3f, 18.0f }) foreach (var (z0, z1) in new[] { (3.6f, 7.0f), (9.0f, 14.6f) }) { float cz = (z0 + z1) / 2, len = z1 - z0; if (x < 15 && z0 < 5) { cz += 0.6f; len -= 1.2f; } k.Box(wood, P(x, 0.44f, cz), V(0.46f, 0.05f, len), 0, 0.5f, true, true); k.Box(wood, P(x - 0.26f, 0.72f, cz), V(0.06f, 0.62f, len), 0, 0.5f, true, true); k.Box(dark, P(x - 0.26f, 1.04f, cz), V(0.1f, 0.05f, len), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(dark, P(x - 0.05f, 0.5f, cz + e * len / 2), V(0.54f, 1.0f, 0.07f), 0, 0.5f, true, true); BlockRect(x - 0.4f, cz - len / 2, x + 0.3f, cz + len / 2); }
                var made = k.BuildSteps(root, "Court", true, true); while (made.MoveNext()) yield return null;
                BlockRect(28, 4.9f, 32, 11.1f); BlockRect(28, 2.7f, 30, 4.5f); BlockRect(21.8f, 13.8f, 28.2f, 16); WallZ(21, 0, 16, 7, 8);
            }
            foreach (var z in new[] { 4.6f, 11.4f }) { Put(new[] { "desk", "table" }, V(24.0f, 0, z), 270, V(1.9f, 0.78f, 0.85f)); foreach (int e in new[] { -1, 1 }) Put(new[] { "chairModernCushion", "chair" }, V(23.0f, 0, z + e * 0.5f), 90, V(0.52f, 0.92f, 0.52f), false); Put(new[] { "books" }, V(24.1f, 0.78f, z + 0.5f), 30, V(0.3f, 0.1f, 0.22f), false); yield return null; }
            foreach (var z in new[] { 5.6f, 10.4f }) Put(new[] { "flagStand" }, V(31.1f, 0.6f, z), 270, V(0.5f, 2.3f, 0.3f), false); yield return null;
            { var k = new Kit(); var wood = Shapes.Mat(Shapes.Hex("#5A3620"), 0.55f); k.Cyl(wood, P(28.5f, 1.8f, 8.75f), 0.08f, 0.025f, 18); var gavel = Group("Gavel", V(28.5f, 1.87f, 8.75f)); var gk = new Kit(); gk.Tube(wood, V(-0.07f, 0, 0), V(0.07f, 0, 0), 0.032f, 14); gk.Tube(wood, V(0, 0, 0), V(0.2f, 0.03f, -0.12f), 0.01f, 8); gk.Build(gavel.transform, "Gavel", false, true); k.Box(Shapes.Mat(Shapes.Hex("#1D2F4A"), 0.4f), P(28.42f, 1.86f, 8), V(0.02f, 0.12f, 0.7f), 0, 0.5f, true, true); k.Build(root, "Bench things", false, true); }

            Tint(Put(new[] { "chairDesk" }, V(29.75f, 0.6f, 8), 270, V(0.7f, 1.35f, 0.7f), false), Shapes.Hex("#4A1F1A")); yield return null;
            JudgeAt = P(29.5f, 0.6f, 8); DefendAt = P(22.4f, 0, 5.0f);
            Avatar Who(string id, string name, string model, int skin, int hair, int top, int bottom, Vector3 at, float yaw, bool sits, float seat = 0.48f) { var a = Person(id, name, model, skin, hair, top, bottom, at, yaw, sits, seat); return a; }
            Who("judge", "Judge Whitfield", "Casual3_Female", 3, 1, 106, 106, V(29.45f, 1.05f, 8), 270, true, 0.1f); yield return null; Who("prosecutor", "Ms. Kerr", "Casual2_Female", 0, 2, 5, 106, V(22.6f, 0, 10.6f), 90, false); yield return null; Who("bailiff", "Bailiff", "Casual_Bald", 4, 0, 102, 102, V(27.2f, 0, 12.6f), 225, false); yield return null;
            string[] body = { "Casual2_Male", "Casual3_Female", "Casual_Bald", "Casual2_Female", "Casual3_Male", "Casual2_Male" }; for (int i = 0; i < 6; i++) { Put(new[] { "chairModernCushion", "chair" }, V(22.6f + i * 0.97f, 0.2f, 15.1f), 180, V(0.5f, 0.92f, 0.5f), false); var a = Who("juror" + i, "Juror", body[i], (i * 2 + 1) % 5, i % 5, (i * 3 + 1) % 8, (i * 2) % 6, V(22.6f + i * 0.97f, 0.2f, 15.05f), 180, true); Jury.Add(a); yield return null; }
            for (int i = 0; i < 3; i++) { Who("public" + i, "In the gallery", body[(i * 2 + 1) % 6], (i + 2) % 5, (i + 3) % 5, (i * 5 + 2) % 8, i, V(16.32f + (i == 2 ? 1.7f : 0), 0, i == 0 ? 5.4f : 9.9f + i * 1.3f), 90, true, 0.46f); yield return null; }
            entryAt = P(1.4f, 0, 2.2f); centerAt = P(6, 0, 6);
        }
    }
}
