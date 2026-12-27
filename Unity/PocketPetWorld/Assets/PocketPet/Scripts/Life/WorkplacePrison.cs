using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Red Mesa, the state prison, from the inside: two tiers of cells round a dayroom, the canteen, the laundry with the
    /// panel somebody already loosened, the corridor that joins them, and a yard under the open sky with walls too high
    /// to see over.
    public partial class Workplace
    {
        public const float PenW = 52, PenD = 42;
        public const int MyCell = 3;      // the fourth door along
        public Thing Counter, TunnelSpot, CartSpot, YardBench, YardBag, Hoop, Toilet, Freedom; public readonly List<Thing> Washers = new List<Thing>();
        public Vector3 PileAt, TunnelAt; public BarGate YardGate, FreeGate; Transform tunnelHole;
        public readonly List<Avatar> TowerMen = new List<Avatar>();

        static Town.RoomLook PenLook(string dado, float high, string lamp, float power, string wall = "#D8D8CE") => new Town.RoomLook { Floor = "concrete", FloorHex = "#A3A5A1", Wall = "brick", WallHex = wall, Dado = "paint", DadoHex = dado, DadoH = 1.3f, Trim = "#40484E", Frame = "#2B3136", Ceil = "truss", CeilHex = "#BFC3C2", H = high, Lamp = lamp, LampHex = "#30363B", Glow = "#F1F5FF", Light = "#E9EFFA", Power = power, View = null, Decor = Furnish("#6B7075", "#59636B", "#C9762B", "#B9BEC2", "#6F7880", steel: true) };

        IEnumerator PrisonSteps()
        {
            var steel = BarSteel; var gray = Shapes.Mat(Shapes.Hex("#6B737A"), 0.55f); var block = PocketPet.Surf.Get("brick", "#CDCEC5") ?? Look.Paint("#CDCEC5"); var paint = Look.Paint("#6E8579"); var slab = PocketPet.Surf.Get("concrete", "#9A9C98") ?? Look.Concrete(0.3f);

            // ----- The cell block: x 0-24, z 22-42, seven meters high -----
            Town.Gap High(float at) => new Town.Gap { Side = 2, At = at, W = 1.6f, Y0 = 4.4f, Y1 = 6.0f, Window = true };
            var main = PenLook("#6E8579", 7.2f, "bay", 2.7f); Chamber(main, 0, 22, 24, 20, Doorway(3, 3.5f, 1.1f, 2.3f), High(3), High(7), High(11)); yield return null;
            {
                var k = new Kit { Chart = true };
                // Walls between the cells, the walkway over them, and the second row of cells.
                for (int i = 1; i < 8; i++) { float x = i * 3; k.Box(block, P(x, 1.6f, 39.95f), V(0.16f, 3.2f, 3.9f), 0, 0.5f, true, true); k.Box(paint, P(x, 0.65f, 39.95f), V(0.175f, 1.3f, 3.88f), 0, 0.5f, true, true); k.Box(block, P(x, 4.9f, 39.95f), V(0.16f, 3.1f, 3.9f), 0, 0.5f, true, true); WallZ(i * 3, 38, 42); }
                WallX(38, 0, 24); k.Box(slab, P(12, 3.27f, 39.2f), V(23.8f, 0.2f, 5.4f), 0, 0.25f, true, true); k.Box(slab, P(12, 6.55f, 39.95f), V(23.8f, 0.2f, 3.9f), 0, 0.25f, true, true); k.Box(gray, P(12, 3.27f, 36.48f), V(23.8f, 0.24f, 0.06f), 0, 0.5f, true, true); yield return null;
                for (int t = 0; t < 2; t++) for (int i = 0; i < 8; i++)
                    {
                        float x = i * 3, y = t * 3.38f, a = x + (i == 0 ? 0.1f : 0), b = x + (i == 7 ? 2.9f : 3), top = y + (t == 0 ? 3.17f : 3.07f); Bars(k, P(a, 0, 38), P(x + 1, 0, 38), y + 0.02f, top, steel); Bars(k, P(x + 2, 0, 38), P(b, 0, 38), y + 0.02f, top, steel); Bars(k, P(x + 1, 0, 38), P(x + 2, 0, 38), y + (t == 0 ? 2.26f : 0.02f), top, steel);
                        CellBunk(k, P(x + 0.55f, y, 40.75f), 180, (i * 7 + t * 3) % 4 != 0, i % 2 == 0 ? "#6E757B" : "#7C6A50"); CellSink(k, P(x + 2.45f, y, 41.86f), 180);
                        // A slot of a window, a shelf, and what people stick on their walls.
                        k.Box(Shapes.Glow(Shapes.Hex("#CFE2EE")), P(x + 1.45f, y + 2.3f, 41.87f), V(0.22f, 0.75f, 0.02f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Tube(steel, P(x + 1.45f + e * 0.045f, y + 1.92f, 41.83f), P(x + 1.45f + e * 0.045f, y + 2.68f, 41.83f), 0.011f, 6); k.Box(gray, P(x + 1.45f, y + 1.45f, 41.78f), V(0.7f, 0.03f, 0.2f), 0, 0.5f, true, true);
                        string[] art = { "#B5532F", "#D9B24A", "#4F7D8A", "#E4DCCB", "#7A8F5A", "#C98A9A" }; for (int q = 0; q < 1 + (i * 5 + t) % 4; q++) k.Box(Shapes.Mat(Shapes.Hex(art[(i * 3 + q * 2 + t) % 6]), 0.2f), P(x + 0.092f, y + 1.5f + (q * 37 % 5) * 0.09f, 40.0f + q * 0.42f), V(0.008f, 0.26f + q % 2 * 0.1f, 0.2f), 0, 0.5f, true, true);
                        if (t == 0) { Block(V(x + 0.55f, 0, 40.8f), 0, V(0.7f, 1, 1.9f)); Block(V(x + 2.45f, 0, 41.6f), 0, V(0.5f, 1, 0.6f)); BarDoor(x + 1, 38.06f, true, i == 7 ? -1.02f : 0.98f); AddRoom(x, 38, 3, 4, 3.15f); }
                        if (i % 3 == 2) yield return null;
                    }
                for (int i = 0; i < 8; i++) { k.Box(Shapes.Mat(Shapes.Hex("#E4E4DC"), 0.3f), P(i * 3 + 1.5f, 2.72f, 37.96f), V(0.42f, 0.24f, 0.02f), 0, 0.5f, true, true); }
                // The railing upstairs, with a net below it, and the stairs behind their gate.
                foreach (var y in new[] { 3.85f, 4.35f }) k.Tube(steel, P(0.1f, y, 36.55f), P(22, y, 36.55f), 0.022f, 8); for (float x = 0.3f; x <= 22; x += 1.45f) k.Tube(steel, P(x, 3.37f, 36.55f), P(x, 4.37f, 36.55f), 0.018f, 8);
                for (int i = 0; i < 17; i++) { float y = 3.37f * (i + 1) / 17, z = 30.6f + i * 0.35f; k.Box(gray, P(23, y - 0.02f, z), V(1.7f, 0.04f, 0.36f), 0, 0.5f, true, true); k.Box(gray, P(23, y - 0.1f, z + 0.17f), V(1.7f, 0.18f, 0.02f), 0, 0.5f, true, true); }
                foreach (var x in new[] { 22.1f, 23.86f }) { k.Tube(gray, P(x, 0.1f, 30.4f), P(x, 3.35f, 36.3f), 0.07f, 8); k.Tube(steel, P(x, 1.05f, 30.4f), P(x, 4.35f, 36.4f), 0.02f, 8); for (int i = 0; i < 6; i++) k.Tube(steel, P(x, 0.15f + i * 0.56f, 30.5f + i * 1.0f), P(x, 1.1f + i * 0.56f, 30.5f + i * 1.0f), 0.014f, 6); }
                Bars(k, P(22.1f, 0, 30.35f), P(23.9f, 0, 30.35f), 0.04f, 1.9f, steel); BlockRect(22, 30, 24, 37); Bars(k, P(22.1f, 0, 34.2f), P(22.1f, 0, 36.9f), 0.04f, 2.3f, steel); Bars(k, P(22.1f, 0, 36.9f), P(23.9f, 0, 36.9f), 0.04f, 2.3f, steel);
                var made = k.BuildSteps(root, "Tiers", true, true); while (made.MoveNext()) yield return null;
            }
            for (int i = 0; i < 8; i++) Town.Sign(P(i * 3 + 1.5f, 2.72f, 37.94f), 180, "A" + (i + 1), "#E4E4DC", 0.4f, 0.22f, root); yield return null;
            // Tables bolted to the floor, the officer's desk, phones, the television nobody agrees about.
            foreach (var (x, z) in new[] { (6f, 28.5f), (12f, 28.5f), (6f, 33f), (12f, 33f) }) { SteelTable(V(x, 0, z)); yield return null; } Put(new[] { "checker" }, V(12, 0.76f, 28.5f), 10, V(0.42f, 0.06f, 0.42f), false);
            Put(new[] { "kitchenBar" }, V(2.0f, 0, 24.4f), 0, V(1.0f, 1.1f, 0.7f)); Put(new[] { "kitchenBar" }, V(3.0f, 0, 24.4f), 0, V(1.0f, 1.1f, 0.7f)); Put(new[] { "computerScreen" }, V(2.2f, 1.1f, 24.3f), 0, V(0.5f, 0.4f, 0.18f), false); Put(new[] { "cctvWall" }, V(2.5f, 1.4f, 22.2f), 0, V(2.0f, 1.0f, 0.2f), false); yield return null;
            foreach (var x in new[] { 9.0f, 10.2f, 11.4f }) { var g = PayPhone(V(x, 0, 22.13f), 0); if (x > 10 && x < 11) { var c = g.AddComponent<BoxCollider>(); c.center = V(0, 1.3f, 0.1f); c.size = V(0.7f, 1.2f, 0.4f); WallPhone = MakeThing(g, "wallphone", "Phone", V(x, 0, 23.0f), 180); } }
            Put(new[] { "televisionModern" }, V(18, 2.3f, 22.25f), 0, V(1.5f, 0.9f, 0.12f), false); for (int i = 0; i < 2; i++) Put(new[] { "bench" }, V(18, 0, 25.4f + i * 1.3f), 0, V(2.6f, 0.46f, 0.42f)); Put(new[] { "vending" }, V(14.6f, 0, 22.6f), 0, V(1.0f, 1.9f, 0.8f)); yield return null;
            { var g = Group("Your bunk", V(MyCell * 3 + 0.55f, 0, 40.75f)); var c = g.AddComponent<BoxCollider>(); c.center = V(0, 0.45f, 0); c.size = V(0.9f, 0.7f, 2.0f); HoldBunk = MakeThing(g, "mybunk", "Your bunk", V(MyCell * 3 + 1.5f, 0, 40.5f), 270); HoldBunk.Seat = P(MyCell * 3 + 0.55f, 0, 40.85f); HoldBunk.SeatYaw = 180; HoldBunk.SeatHeight = 0.58f; }
            { var g = Group("Steel toilet", V(MyCell * 3 + 2.45f, 0, 41.5f)); var c = g.AddComponent<BoxCollider>(); c.center = V(0, 0.6f, 0); c.size = V(0.7f, 1.2f, 0.8f); Toilet = MakeThing(g, "steeltoilet", "Toilet and sink", V(MyCell * 3 + 2.3f, 0, 40.5f), 0); }

            // ----- The corridor: x 24-52, z 22-28 -----
            Chamber(PenLook("#7D8791", 3.3f, "panel", 1.9f), 24, 22, 28, 6, Doorway(2, 3.5f, 1.1f, 2.3f), Doorway(1, 13.5f, 1.1f, 2.3f), Doorway(0, 6.5f, 1.1f, 2.3f), Doorway(0, 20.5f, 1.1f, 2.3f), Doorway(3, 3.5f, 1.1f, 2.3f)); yield return null;
            WallZ(24, 22, 42, 25); WallX(22, 0, 52, 37); WallX(28, 24, 52, 30, 44); WallZ(38, 28, 42);
            YardGate = BarDoor(37, 22.0f, true);
            {
                // The way out, behind its own bars. A yellow line on the floor leads to it.
                var k = new Kit { Chart = true }; Bars(k, P(49, 0, 22.1f), P(49, 0, 25), 0.02f, 3.28f, steel); Bars(k, P(49, 0, 26), P(49, 0, 27.9f), 0.02f, 3.28f, steel); Bars(k, P(49, 0, 25), P(49, 0, 26), 2.26f, 3.28f, steel); WallZ(49, 22, 28);
                k.Box(Shapes.Mat(Shapes.Hex("#D9B23A"), 0.3f), P(38, 0.006f, 25.5f), V(27.6f, 0.01f, 0.12f), 0, 0.5f); k.Box(Shapes.Mat(Shapes.Hex("#B5443A"), 0.3f), P(48.6f, 0.007f, 25), V(0.12f, 0.01f, 5.7f), 0, 0.5f); k.Build(root, "Way out bars", true, true);
                var g = Group("Release gate", V(49, 0, 25.5f)); var gk = new Kit(); Bars(gk, V(0, 0, -0.5f), V(0, 0, 0.5f), 0.04f, 2.2f, steel); foreach (int e in new[] { -1, 1 }) gk.Box(steel, V(0, 1.12f, e * 0.49f), V(0.045f, 2.2f, 0.05f), 0, 0.5f, true, true); gk.Build(g.transform, "Bars", true, true);
                var c = new Vector2Int((int)O.x + 49, (int)O.z + 25); FreeGate = new BarGate { Leaf = g.transform, Shut = g.transform.position, Slide = V(0, 0, 1.0f), A = c - Vector2Int.right, B = c }; Gates.Add(FreeGate); SetGate(FreeGate, false, true);
                var door = Group("Exit door", V(51.9f, 0, 25.5f)); Town.Fit.Door(door.transform, Vector3.zero, 90, "#4A555E", true, "EXIT", "#1F9D5C"); Freedom = Exit = MakeThing(door, "exit", "Way out", V(50.9f, 0, 25.5f), 90); yield return null;
            }
            Put(new[] { "kitchenBar" }, V(50.6f, 0, 26.85f), 180, V(1.7f, 1.05f, 0.55f)); Put(new[] { "computerScreen" }, V(51.1f, 1.05f, 26.9f), 0, V(0.5f, 0.4f, 0.18f), false);      // the visitors' desk
            Put(new[] { "bench" }, V(33.6f, 0, 27.55f), 180, V(2.2f, 0.46f, 0.42f)); Put(new[] { "caseBoard" }, V(40.5f, 1.0f, 22.16f), 0, V(2.0f, 1.1f, 0.06f), false); foreach (var (x, t) in new[] { (30.5f, "CANTEEN"), (44.5f, "LAUNDRY") }) Town.Sign(P(x, 2.72f, 27.86f), 180, t, "#4A555E", 1.7f, 0.32f, root); Town.Sign(P(37.5f, 2.72f, 22.14f), 0, "YARD", "#4A555E", 1.2f, 0.32f, root); Town.Sign(P(24.14f, 2.72f, 25.5f), 90, "BLOCK A", "#4A555E", 1.5f, 0.32f, root); yield return null;

            // ----- The canteen: x 24-38, z 28-42 -----
            Chamber(PenLook("#B08A52", 3.8f, "panel", 1.9f), 24, 28, 14, 14, Doorway(1, 6.5f, 1.1f, 2.3f)); yield return null;
            for (int i = 0; i < 6; i++) { if (i != 5) Put(new[] { "kitchenBar" }, V(26.5f + i * 1.5f, 0, 39.2f), 0, V(1.5f, 1.02f, 0.75f)); if (i % 3 == 2) yield return null; }
            {
                var k = new Kit(); var tin = PocketPet.Surf.Get("brushed", "#C5CACD") ?? Shapes.Mat(Shapes.Hex("#C5CACD"), 0.75f); string[] food = { "#C98A3A", "#E3D7A8", "#6E9A4A", "#A5512E", "#E8E4DA" };
                for (int i = 0; i < 5; i++) { float x = 26.5f + i * 1.5f; k.Box(tin, P(x, 1.04f, 39.2f), V(1.3f, 0.04f, 0.6f), 0, 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex(food[i]), 0.35f), P(x, 1.07f, 39.2f), V(1.12f, 0.035f, 0.46f), 0, 0.5f, true, true); for (int q = 0; q < 14; q++) Ball(k, Shapes.Mat(Shapes.Hex(food[i]) * (0.85f + q % 4 * 0.08f), 0.3f), P(x - 0.5f + q % 7 * 0.165f, 1.09f, 39.06f + q / 7 * 0.24f), 0.045f, 8); }
                k.Box(Shapes.Mat(Shapes.Hex("#BFD3D8"), 0.9f), P(29.5f, 1.52f, 38.88f), V(7.4f, 0.42f, 0.012f), 0, 0.5f, true, true); for (int i = 0; i <= 5; i++) k.Tube(tin, P(25.8f + i * 1.48f, 1.04f, 38.88f), P(25.8f + i * 1.48f, 1.75f, 38.88f), 0.012f, 8); k.Box(tin, P(29.5f, 0.86f, 38.6f), V(7.6f, 0.04f, 0.32f), 0, 0.5f, true, true);
                for (int i = 0; i < 9; i++) k.Box(Shapes.Mat(Shapes.Hex("#8A5A3A"), 0.3f), P(25.6f, 0.9f + i * 0.022f, 38.6f), V(0.42f, 0.014f, 0.3f), 0, 0.5f, true, true); k.Build(root, "Serving line", false, true);
            }
            Put(new[] { "kitchenStove" }, V(27.4f, 0, 41.5f), 180, V(1.0f, 0.95f, 0.75f)); Put(new[] { "kitchenStove" }, V(28.4f, 0, 41.5f), 180, V(1.0f, 0.95f, 0.75f)); Put(new[] { "hoodLarge" }, V(27.9f, 1.9f, 41.55f), 180, V(2.1f, 0.7f, 0.7f), false); Put(new[] { "kitchenFridgeLarge" }, V(31.4f, 0, 41.45f), 180, V(1.1f, 2.0f, 0.8f)); Put(new[] { "potRack" }, V(29.9f, 1.7f, 41.8f), 180, V(1.4f, 0.7f, 0.3f), false); yield return null;
            { var g = Group("Serving line", V(29.5f, 0, 39.2f)); var c = g.AddComponent<BoxCollider>(); c.center = V(0, 0.8f, 0); c.size = V(7.4f, 1.6f, 0.9f); Counter = MakeThing(g, "tray", "Serving line", V(29.5f, 0, 37.5f), 0); }
            foreach (var (x, z) in new[] { (26.8f, 31f), (30.9f, 31.6f), (35f, 31f), (26.8f, 35f), (30.9f, 35.6f), (35f, 35f) }) { SteelTable(V(x, 0, z)); yield return null; }
            WallX(39, 24, 34); Person("cook", "Cook", "Casual_Bald", 2, 0, 105, 105, V(29.5f, 0, 40.3f), 180, false); yield return null;

            // ----- The laundry: x 38-52, z 28-42 -----
            Chamber(PenLook("#5E7F92", 3.8f, "panel", 1.9f), 38, 28, 14, 14, Doorway(1, 6.5f, 1.1f, 2.3f)); yield return null;
            for (int i = 0; i < 5; i++) { var w = Put(new[] { "coinWasher" }, V(42.6f + i * 1.25f, 0, 41.45f), 180, V(1.1f, 1.35f, 0.9f)); Washers.Add(MakeThing(w, "washer" + i, "Washer", V(42.6f + i * 1.25f, 0, 40.3f), 0)); yield return null; }
            for (int i = 0; i < 4; i++) { Put(new[] { "dryerStack" }, V(38.6f, 0, 31.4f + i * 1.15f), 90, V(1.1f, 2.05f, 0.9f)); yield return null; }
            Put(new[] { "table" }, V(45, 0, 35.2f), 0, V(3.0f, 0.88f, 1.2f)); { var k = new Kit(); string[] c = { "#D0601E", "#E4E3DC", "#D0601E", "#8FA0A8" }; for (int i = 0; i < 7; i++) for (int q = 0; q < 3 + i * 5 % 4; q++) k.Box(Shapes.Mat(Shapes.Hex(c[(i + q / 3) % 4]), 0.15f), P(43.8f + i * 0.4f, 0.91f + q * 0.045f, 35.2f + (i % 2) * 0.22f - 0.1f), V(0.32f, 0.042f, 0.26f), (q * 13 % 5) - 2, 0.5f, true, true); k.Build(root, "Folded", false, true); }
            foreach (var (x, z, y) in new[] { (41.4f, 36.4f, 20f), (48.6f, 37.2f, 75f) }) Put(new[] { "laundryCart" }, V(x, 0, z), y, V(0.95f, 1.75f, 0.65f)); PileAt = P(50.6f, 0, 35.8f); Put(new[] { "laundryPile" }, V(50.9f, 0, 36.4f), 270, V(1.3f, 0.7f, 1.1f)); yield return null;
            Put(new[] { "rollDoor" }, V(51.86f, 0, 31.4f), 270, V(2.8f, 2.8f, 0.1f), false); Town.Sign(P(51.82f, 3.15f, 31.4f), 270, "LOADING", "#4A555E", 1.6f, 0.3f, root);
            {
                // The big canvas cart that goes out on the truck, full of sheets.
                var g = Group("Canvas cart", V(50.4f, 0, 31.4f)); var k = new Kit(); var canvas = PocketPet.Surf.Get("weave", "#C9BE9E") ?? Look.Paint("#C9BE9E"); var pipe = Shapes.Mat(Shapes.Hex("#7C858C"), 0.7f); foreach (int e in new[] { -1, 1 }) { k.Box(canvas, V(0, 0.68f, e * 0.76f), V(1.1f, 0.85f, 0.03f), 0, 0.5f, true, true); k.Box(canvas, V(e * 0.55f, 0.68f, 0), V(0.03f, 0.85f, 1.52f), 0, 0.5f, true, true); foreach (int f in new[] { -1, 1 }) { k.Tube(pipe, V(e * 0.56f, 0.12f, f * 0.77f), V(e * 0.56f, 1.13f, f * 0.77f), 0.02f, 8); k.Tube(Shapes.Mat(Shapes.Hex("#1D2023"), 0.3f), V(e * 0.5f - 0.02f, 0.07f, f * 0.7f), V(e * 0.5f + 0.02f, 0.07f, f * 0.7f), 0.07f, 12); } k.Tube(pipe, V(-0.56f, 1.13f, e * 0.77f), V(0.56f, 1.13f, e * 0.77f), 0.02f, 8); k.Tube(pipe, V(e * 0.56f, 1.13f, -0.77f), V(e * 0.56f, 1.13f, 0.77f), 0.02f, 8); }
                k.Box(pipe, V(0, 0.2f, 0), V(1.1f, 0.05f, 1.5f), 0, 0.5f, true, true); var sheet = Shapes.Mat(Shapes.Hex("#E6E4DA"), 0.12f); for (int i = 0; i < 12; i++) Ball(k, i % 4 == 0 ? Shapes.Mat(Shapes.Hex("#D0601E"), 0.12f) : sheet, V(-0.34f + i % 3 * 0.34f, 0.92f + i * 7 % 3 * 0.04f, -0.54f + i / 3 * 0.36f), 0.2f, 10); k.Build(g.transform, "Cart", true, true); Block(V(50.4f, 0, 31.4f), 0, V(1.1f, 1, 1.5f)); CartSpot = MakeThing(g, "cart", "Sheets for the truck", V(49.0f, 0, 31.4f), 90);
            }
            {
                // Low on the wall behind the last dryer: a vent cover that doesn't quite sit right.
                TunnelAt = P(39.6f, 0, 41.8f); var g = Group("Vent cover", V(39.6f, 0, 41.86f)); var c = g.AddComponent<BoxCollider>(); c.center = V(0, 0.45f, -0.1f); c.size = V(1.2f, 1.0f, 0.5f); TunnelSpot = MakeThing(g, "tunnel", "Loose vent", V(39.6f, 0, 40.7f), 0); tunnelHole = Group("Hole", V(39.6f, 0, 41.88f)).transform; Tunnel(0); yield return null;
            }

            // ----- The yard: x 0-52, z 0-22, open to the sky -----
            {
                AddRoom(0, 0, 52, 22, 60); var k = new Kit { Chart = true }; var wall = PocketPet.Surf.Get("concrete", "#B7B2A5") ?? Look.Concrete(0.3f); var stain = PocketPet.Surf.Get("concrete", "#8D8980") ?? wall; var white = Shapes.Mat(Shapes.Hex("#E5E2D8"), 0.2f); const float high = 5.6f;
                Look.Ground(root, new Rect(O.x, O.z, 52, 22), -0.004f, PocketPet.Surf.Get("concrete", "#A29D92") ?? Look.Concrete(0.3f), "Yard"); Look.Ground(root, new Rect(O.x + 30, O.z + 1.2f, 20.6f, 11), 0.004f, Look.Dirt(0.6f), "Worn ground"); Look.Ground(root, new Rect(O.x + 1.2f, O.z + 6, 15.5f, 13), 0.006f, Look.Asphalt(), "Court"); yield return null;
                // The walls, in poured panels, with a coping and the coil along the top.
                void Side(Vector3 a, Vector3 b, Vector3 into)
                {
                    var d = b - a; float len = d.magnitude; var dir = d / len; float yaw = Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg; k.Box(wall, (a + b) / 2 + V(0, high / 2, 0) - into * 0.2f, V(len + 0.8f, high, 0.4f), yaw, 0.25f, true, true); k.Box(stain, (a + b) / 2 + V(0, 0.3f, 0) + into * 0.01f, V(len, 0.6f, 0.04f), yaw, 0.25f); k.Box(stain, (a + b) / 2 + V(0, high + 0.08f, 0) - into * 0.2f, V(len + 0.9f, 0.16f, 0.56f), yaw, 0.25f, true, true);
                    for (float s = 4; s < len; s += 4) k.Box(stain, a + dir * s + V(0, high / 2, 0) + into * 0.004f, V(0.05f, high, 0.02f), yaw, 0.5f); int turns = Mathf.RoundToInt(len / 0.42f); Vector3 Coil(float t) => a + dir * (t * len) - into * (0.2f + 0.3f * Mathf.Cos(t * turns * Mathf.PI * 2)) + V(0, high + 0.5f + 0.3f * Mathf.Sin(t * turns * Mathf.PI * 2), 0);
                    int n = turns * 8; for (int i = 0; i < n; i++) k.Tube(steel, Coil(i / (float)n), Coil((i + 1) / (float)n), 0.009f, 3, false); for (float s = 1; s < len; s += 3) k.Tube(steel, a + dir * s + V(0, high, 0) - into * 0.2f, a + dir * s + V(0, high + 0.85f, 0) - into * 0.2f, 0.02f, 6);
                }
                Side(P(0, 0, 0), P(52, 0, 0), Vector3.forward); yield return null; Side(P(0, 0, 0), P(0, 0, 22), Vector3.right); Side(P(52, 0, 0), P(52, 0, 22), Vector3.left); yield return null;
                // The building behind you: the tall block, the low wing, slit windows, a drainpipe, the door.
                foreach (var (x0, x1, h) in new[] { (0f, 24f, 8.2f), (24f, 37f, 4.4f), (38f, 52f, 4.4f) }) k.Box(wall, P((x0 + x1) / 2, h / 2, 21.93f), V(x1 - x0, h, 0.14f), 0, 0.25f, true, true); k.Box(wall, P(37.5f, 3.35f, 21.93f), V(1.02f, 2.1f, 0.14f), 0, 0.25f, true, true);
                foreach (var (x0, x1, h) in new[] { (0f, 24f, 8.2f), (24f, 52f, 4.4f) }) { k.Box(stain, P((x0 + x1) / 2, h + 0.08f, 21.95f), V(x1 - x0, 0.18f, 0.34f), 0, 0.25f, true, true); if (h < 5) k.Box(wall, P((x0 + x1) / 2, h + 0.02f, 32), V(x1 - x0, 0.1f, 20), 0, 0.25f, true, true); } k.Box(wall, P(23.95f, 6.2f, 32), V(0.14f, 4.0f, 20), 0, 0.25f, true, true);
                for (float x = 1.6f; x < 23; x += 2.6f) foreach (var y in new[] { 2.6f, 5.6f }) { k.Box(Shapes.Mat(Shapes.Hex("#1F2A33"), 0.85f), P(x, y, 21.85f), V(0.4f, 1.3f, 0.02f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 0, 1 }) k.Tube(steel, P(x + e * 0.11f, y - 0.65f, 21.82f), P(x + e * 0.11f, y + 0.65f, 21.82f), 0.012f, 6); k.Box(stain, P(x, y - 0.72f, 21.82f), V(0.56f, 0.09f, 0.12f), 0, 0.5f, true, true); }
                for (float x = 26; x < 51; x += 3.1f) if (Mathf.Abs(x - 37.5f) > 1.2f) { k.Box(Shapes.Mat(Shapes.Hex("#1F2A33"), 0.85f), P(x, 2.5f, 21.85f), V(1.1f, 0.6f, 0.02f), 0, 0.5f, true, true); for (int e = -2; e < 3; e++) k.Tube(steel, P(x + e * 0.2f, 2.2f, 21.82f), P(x + e * 0.2f, 2.8f, 21.82f), 0.012f, 6); }
                foreach (var x in new[] { 24.4f, 51.2f }) k.Tube(gray, P(x, 0, 21.78f), P(x, 4.4f, 21.78f), 0.05f, 10); foreach (int e in new[] { -1, 1 }) k.Box(gray, P(37.5f + e * 0.57f, 1.18f, 21.85f), V(0.14f, 2.36f, 0.2f), 0, 0.5f, true, true); k.Box(gray, P(37.5f, 2.4f, 21.85f), V(1.28f, 0.14f, 0.2f), 0, 0.5f, true, true); yield return null;
                // Court lines, the backboard on its pole, a chain net.
                void Line(float x0, float z0, float x1, float z1) => k.Box(white, P((x0 + x1) / 2, 0.012f, (z0 + z1) / 2), V(Mathf.Abs(x1 - x0) + 0.06f, 0.006f, Mathf.Abs(z1 - z0) + 0.06f), 0, 0.5f); Line(2, 6.5f, 16, 6.5f); Line(2, 18.5f, 16, 18.5f); Line(2, 6.5f, 2, 18.5f); Line(16, 6.5f, 16, 18.5f); Line(2, 10.6f, 7.4f, 10.6f); Line(2, 14.4f, 7.4f, 14.4f); Line(7.4f, 10.6f, 7.4f, 14.4f);
                for (int i = 0; i < 24; i++) { float a = (-90 + i * 7.5f) * Mathf.Deg2Rad, b = (-90 + (i + 1) * 7.5f) * Mathf.Deg2Rad; k.Tube(white, P(7.4f + Mathf.Cos(a) * 1.8f, 0.012f, 12.5f + Mathf.Sin(a) * 1.8f), P(7.4f + Mathf.Cos(b) * 1.8f, 0.012f, 12.5f + Mathf.Sin(b) * 1.8f), 0.03f, 4); }
                k.Tube(gray, P(1.2f, 0, 12.5f), P(1.2f, 3.4f, 12.5f), 0.09f, 14); k.Tube(gray, P(1.2f, 3.3f, 12.5f), P(2.5f, 3.3f, 12.5f), 0.06f, 10); k.Box(white, P(2.55f, 3.4f, 12.5f), V(0.05f, 1.07f, 1.8f), 0, 0.5f, true, true); var orange = Shapes.Mat(Shapes.Hex("#D0541E"), 0.4f); foreach (var y in new[] { 3.12f, 3.58f }) k.Box(orange, P(2.58f, y, 12.5f), V(0.02f, 0.05f, 0.6f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(orange, P(2.58f, 3.35f, 12.5f + e * 0.3f), V(0.02f, 0.46f, 0.05f), 0, 0.5f, true, true);
                for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10, b = (i + 1) * Mathf.PI / 10; Vector3 R(float t, float r, float y) => P(2.95f + Mathf.Cos(t) * r, y, 12.5f + Mathf.Sin(t) * r); k.Tube(orange, R(a, 0.23f, 3.05f), R(b, 0.23f, 3.05f), 0.011f, 6); if (i % 2 == 0) { k.Tube(steel, R(a, 0.23f, 3.05f), R(b, 0.16f, 2.82f), 0.004f, 3); k.Tube(steel, R(b, 0.16f, 2.82f), R(a, 0.13f, 2.6f), 0.004f, 3); } }
                // Bleachers along the wall, and the frame the bag hangs from.
                for (int i = 0; i < 4; i++) { k.Box(gray, P(24, 0.22f + i * 0.3f, 2.9f - i * 0.65f), V(9, 0.06f, 0.36f), 0, 0.5f, true, true); for (int q = 0; q < 5; q++) k.Box(steel, P(20 + q * 2, 0.1f + i * 0.15f, 2.9f - i * 0.65f), V(0.06f, 0.2f + i * 0.3f, 0.06f), 0, 0.5f, true, true); }
                BlockRect(19.4f, 0.4f, 28.6f, 3.2f); foreach (int e in new[] { -1, 1 }) { k.Tube(gray, P(34 + e * 1.2f, 0, 4), P(34 + e * 1.2f, 3.3f, 4), 0.06f, 12); k.Tube(gray, P(34 + e * 1.2f, 0.03f, 3.2f), P(34 + e * 1.2f, 0.03f, 4.8f), 0.05f, 10); } k.Tube(gray, P(32.7f, 3.28f, 4), P(35.3f, 3.28f, 4), 0.06f, 12);
                // Two towers on the corners, with the light and the man in each.
                foreach (var x in new[] { -1.4f, 53.4f })
                {
                    k.Box(wall, P(x, 4, -1.4f), V(2.2f, 8, 2.2f), 0, 0.25f); k.Box(stain, P(x, 8.1f, -1.4f), V(3.6f, 0.24f, 3.6f), 0, 0.25f, true, true); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Box(gray, P(x + e * 1.6f, 9.4f, -1.4f + f * 1.6f), V(0.12f, 2.5f, 0.12f), 0, 0.5f); k.Box(stain, P(x, 10.7f, -1.4f), V(4.2f, 0.18f, 4.2f), 0, 0.25f, true, true);
                    foreach (var (dx, dz, w, d) in new[] { (0f, 1.7f, 3.4f, 0.08f), (0f, -1.7f, 3.4f, 0.08f), (1.7f, 0f, 0.08f, 3.4f), (-1.7f, 0f, 0.08f, 3.4f) }) k.Box(wall, P(x + dx, 8.7f, -1.4f + dz), V(w, 1.0f, d), 0, 0.25f, true, true);
                    float lx = x < 0 ? x + 1.4f : x - 1.4f; k.Tube(gray, P(lx, 10.8f, 0), P(lx, 11.2f, 0), 0.05f, 8); k.Tube(steel, P(lx, 11.3f, -0.2f), P(lx + (x < 0 ? 0.3f : -0.3f), 11.15f, 0.35f), 0.26f, 16); k.Tube(Shapes.Glow(Shapes.Hex("#FFF4D2")), P(lx + (x < 0 ? 0.3f : -0.3f), 11.15f, 0.35f), P(lx + (x < 0 ? 0.31f : -0.31f), 11.145f, 0.37f), 0.23f, 16);
                }
                var made = k.BuildSteps(root, "Yard walls", true, true); while (made.MoveNext()) yield return null;
            }
            foreach (var x in new[] { -1.0f, 53.0f }) { var a = Avatar.Spawn(root, x < 0 ? "Casual3_Male" : "Casual2_Male", 1, 2, 102, 102, "Tower guard"); a.transform.SetPositionAndRotation(P(x, 8.22f, -0.4f), Quaternion.Euler(0, x < 0 ? 40 : 320, 0)); a.Play("idle", false, true); ArmyKit.Hat(a, ArmyKit.Police); TowerMen.Add(a); yield return null; }
            for (int i = 0; i < 2; i++) { var b = Put(new[] { "benchPress" }, V(38.2f + i * 3.2f, 0, 3.4f), 180, V(1.5f, 1.3f, 1.9f)); if (i == 0) { YardBench = MakeThing(b, "yardbench", "Bench press", V(38.2f, 0, 5.4f), 180); YardBench.Seat = P(38.2f, 0, 3.7f); } } Put(new[] { "dumbbells" }, V(44.8f, 0, 1.2f), 0, V(1.6f, 0.8f, 0.5f)); Put(new[] { "kettlebells" }, V(47.0f, 0, 1.2f), 0, V(1.4f, 0.6f, 0.45f)); yield return null;
            { var b = Put(new[] { "punchBag" }, V(34, 0, 4), 180, V(0.42f, 3.25f, 0.42f), false); YardBag = MakeThing(b, "yardbag", "Heavy bag", V(34, 0, 5.1f), 180); }
            { var g = Group("Hoop", V(2.4f, 0, 12.5f)); var c = g.AddComponent<BoxCollider>(); c.center = V(0, 2.4f, 0); c.size = V(1.6f, 2.8f, 2.0f); Hoop = MakeThing(g, "hoop", "Shoot hoops", V(7.4f, 0, 12.5f), 270); }
            foreach (var (x, z) in new[] { (24f, 13f), (45f, 14f) }) { SteelTable(V(x, 0, z)); yield return null; } foreach (var x in new[] { 18.6f, 29.6f }) Put(new[] { "binStation", "trashcan" }, V(x, 0, 1.0f), 0, V(0.6f, 0.95f, 0.5f));
            // Lights for the yard at night: floods off the building.
            foreach (var x in new[] { 8f, 26f, 44f }) { var l = new GameObject("Flood light").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.position = P(x, x < 24 ? 7.4f : 4.2f, 19); l.type = LightType.Point; l.range = 24; l.intensity = 2.4f; l.color = Shapes.Hex("#FFF0D0"); l.shadows = LightShadows.None; l.enabled = false; floods.Add(l); }
            entryAt = P(47.5f, 0, 25.5f); centerAt = P(12, 0, 30); EntryYaw = 270;
        }

        readonly List<Light> floods = new List<Light>();
        void PrisonDaylight(float dark) { bool on = dark > 0.35f; foreach (var l in floods) if (l != null && l.enabled != on) l.enabled = on; }

        /// A steel table on one leg with four round stools growing out of it, bolted down.
        void SteelTable(Vector3 at)
        {
            var g = Group("Steel table", at); var k = new Kit(); var steel = PocketPet.Surf.Get("brushed", "#AEB5B9") ?? Shapes.Mat(Shapes.Hex("#AEB5B9"), 0.7f); var dark = Shapes.Mat(Shapes.Hex("#4A5157"), 0.5f); k.Box(steel, V(0, 0.74f, 0), V(1.15f, 0.045f, 1.15f), 0, 0.5f, true, true); k.Cyl(dark, V(0, 0, 0), 0.07f, 0.72f, 12); k.Cyl(dark, V(0, 0, 0), 0.24f, 0.02f, 18);
            for (int i = 0; i < 4; i++) { var d = Quaternion.Euler(0, i * 90, 0) * Vector3.forward; k.Tube(dark, d * 0.05f + Vector3.up * 0.22f, d * 0.92f + Vector3.up * 0.22f, 0.03f, 8); k.Cyl(dark, d * 0.92f + Vector3.up * 0.2f, 0.035f, 0.24f, 10); k.Cyl(steel, d * 0.92f + Vector3.up * 0.44f, 0.18f, 0.035f, 20); }
            k.Build(g.transform, "Table", true, true); Block(at, 0, V(0.9f, 1, 0.9f));
            foreach (var d in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left }) Stools.Add((O + at + d * 0.92f, Quaternion.LookRotation(-d).eulerAngles.y));
        }
        /// Every stool in the place and which way you face on it.
        public readonly List<(Vector3 at, float yaw)> Stools = new List<(Vector3, float)>();

        /// The hole behind the vent: how far somebody has got with it, 0 to 1.
        public void Tunnel(float done, bool open = false)
        {
            if (tunnelHole == null) return; foreach (Transform c in tunnelHole) Destroy(c.gameObject); var k = new Kit(); var steel = Shapes.Mat(Shapes.Hex("#7C858B"), 0.55f); var dark = Shapes.Mat(Shapes.Hex("#0C0D0E"), 0.05f); var dirt = PocketPet.Surf.Get("dirt", "#6E5236") ?? Shapes.Mat(Shapes.Hex("#6E5236"), 0.1f);
            if (open)
            {
                float r = 0.2f + 0.24f * done; for (int i = 0; i < 18; i++) { float a = i * Mathf.PI / 9, b = (i + 1) * Mathf.PI / 9; float ra = r * (1 + 0.12f * Mathf.Sin(i * 5.3f)), rb = r * (1 + 0.12f * Mathf.Sin((i + 1) % 18 * 5.3f)); Vector3 E(float t, float q, float z) => V(Mathf.Cos(t) * q * 1.15f, 0.46f + Mathf.Sin(t) * q, z); k.Tri(dark, E(0, 0, -0.012f), E(a, ra, -0.012f), E(b, rb, -0.012f), Vector2.zero, Vector2.up, Vector2.one); k.Tri(dark, E(0, 0, -0.012f), E(b, rb, -0.012f), E(a, ra, -0.012f), Vector2.zero, Vector2.up, Vector2.one); k.Tube(dirt, E(a, ra, -0.02f), E(b, rb, -0.02f), 0.035f, 6); }
                int heap = 2 + Mathf.RoundToInt(done * 9); for (int i = 0; i < heap; i++) Ball(k, dirt, V(-0.62f - i * 37 % 5 * 0.1f, 0.03f + i % 3 * 0.03f, -0.22f - i * 23 % 4 * 0.12f), 0.07f + i % 3 * 0.025f, 7);
            }
            var turn = Quaternion.Euler(open ? 0 : -3, 0, open ? 0 : 4); Vector3 A(float x, float y) => open ? V(0.86f + x * 0.35f, 0.42f + y, -0.12f - x * 0.1f) : V(0, 0.46f, -0.03f) + turn * V(x, y, 0);
            foreach (int e in new[] { -1, 1 }) { k.Tube(steel, A(e * 0.44f, -0.38f), A(e * 0.44f, 0.38f), 0.025f, 6); k.Tube(steel, A(-0.44f, e * 0.38f), A(0.44f, e * 0.38f), 0.025f, 6); } for (int i = 0; i < 9; i++) k.Tube(steel, A(-0.42f, -0.32f + i * 0.08f), A(0.42f, -0.32f + i * 0.08f), 0.014f, 5);
            if (!open) { k.Box(dark, V(0, 0.46f, -0.006f), V(0.84f, 0.74f, 0.004f), 0, 0.5f, true, true); foreach (var p in new[] { V(-0.42f, 0.09f, -0.05f), V(0.44f, 0.83f, -0.05f) }) k.Tube(dirt, p, p + V(0, 0, -0.03f), 0.016f, 8); }
            k.Build(tunnelHole, "Vent", false, false);
        }
    }
}
