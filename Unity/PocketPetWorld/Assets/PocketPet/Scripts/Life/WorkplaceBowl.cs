using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Inside Pinline Lanes, 26 by 20 meters: four glossy maple lanes down the middle with
    /// glowing masking panels over the pins, ball returns and curved settees at the front;
    /// the shoe counter and snack bar on the left; arcade cabinets and a claw machine on
    /// the right. Blacklight-ish teal and coral lighting with warm spots over the lanes.
    public partial class Workplace
    {
        public const float BowlW = 26, BowlD = 20;
        public const float FoulZ = 6.2f, HeadPinZ = 17.2f;
        public static readonly float[] LaneXs = { 8.2f, 11.2f, 14.8f, 17.8f };

        public class Lane
        {
            public Thing Spot;
            public Vector3 Foul;                  // world point at the middle of the foul line
            public readonly Transform[] Pins = new Transform[10];
            public readonly Vector3[] PinHome = new Vector3[10];
            public Transform Ball;
            public Material Screen;
        }
        public readonly List<Lane> Lanes = new List<Lane>();
        public Thing ShoeDesk, SnackBar, Arcade, Claw;

        /// Pin spots from the head pin, in meters: four rows, 1-2-3-4.
        public static Vector2 PinSpot(int i)
        {
            int row = i < 1 ? 0 : i < 3 ? 1 : i < 6 ? 2 : 3;
            int first = row == 0 ? 0 : row == 1 ? 1 : row == 2 ? 3 : 6;
            int k = i - first;
            return new Vector2((-row / 2f + k) * 0.305f, row * 0.264f);
        }

        /// A parent for parts placed in world space (with P), at the world origin.
        GameObject Holder(string name)
        {
            var g = new GameObject(name);
            g.transform.SetParent(root, false);
            return g;
        }

        /// Blocks the squares something stands on. One it only reaches a hand's width into stays free: you'd stop in thin air.
        void BlockRect(float x0, float z0, float x1, float z1)
        {
            Squares(O.x + x0, O.x + x1, out int ax, out int bx); Squares(O.z + z0, O.z + z1, out int az, out int bz);
            for (int x = ax; x <= bx; x++) for (int z = az; z <= bz; z++) Grid.Block(new Vector2Int(x, z));

            static void Squares(float from, float to, out int a, out int b)
            {
                a = Mathf.FloorToInt(from + 0.25f); b = Mathf.CeilToInt(to - 0.25f) - 1;
                if (a > b) a = b = Mathf.FloorToInt((from + to) / 2);
            }
        }

        IEnumerator BowlingSteps()
        {
            Shell("carpet", "#2A2440", "#2A2440", "#1C2E3A", "#1F8A8A", null, "#FF6F61", 0.6f, false);
            yield return null;
            Exit.Title = "Front doors";
            var maple = Look.Wood("#D8B07A", 4);
            yield return null;
            var gutter = Shapes.Mat(Shapes.Hex("#2E3340"), 0.85f);
            var chrome = Shapes.Mat(Shapes.Hex("#C9CED8"), 0.95f);
            var teal = Shapes.Mat(Shapes.Hex("#1F8A8A"), 0.4f);
            var coral = Shapes.Mat(Shapes.Hex("#FF6F61"), 0.4f);
            var white = Shapes.Mat(Shapes.Hex("#FAFAF7"), 0.55f);
            var red = Shapes.Mat(Shapes.Hex("#D9473B"), 0.4f);
            var dark = Shapes.Mat(Shapes.Hex("#15121C"), 0.3f);

            // Carpet pattern: confetti dots under the settees and arcade.
            var rng = new System.Random(77);
            for (int i = 0; i < 160; i++)
            {
                yield return null;
                float x = (float)rng.NextDouble() * W, z = (float)rng.NextDouble() * 5.6f;
                if (x > 6.4f && x < 19.6f && z > 3.2f) continue;
                Shapes.Cylinder(root, P(x, 0.006f, z), V(0.16f, 0.002f, 0.16f), Shapes.Glow(Shapes.Hex(i % 3 == 0 ? "#FF6F61" : i % 3 == 1 ? "#3FD0C9" : "#FFD23F")), "Confetti");
            }

            yield return null;
            // ----- The lanes -----
            Look.Ground(root, new Rect(O.x + 6.4f, O.z + 3.4f, 13.2f, 2.8f), 0.01f, Look.Wood("#C99A64", 3), "Approach");
            yield return null;
            foreach (float px in LaneXs) BlockRect(px - 0.5f, HeadPinZ - 0.1f, px + 0.5f, BowlD);      // the pins; the lanes themselves are open
            yield return null;
            for (int li = 0; li < 4; li++)
            {
                yield return null;
                float x = LaneXs[li];
                var lane = new Lane();
                Shapes.Box(root, P(x, 0.02f, (FoulZ + 18.6f) / 2), V(1.06f, 0.04f, 18.6f - FoulZ), maple, "Lane");
                for (int s = 0; s < 7; s++) Shapes.Box(root, P(x - 0.39f + s * 0.13f, 0.045f, FoulZ + 4.4f + (s == 3 ? -0.3f : Mathf.Abs(s - 3) * 0.12f)), V(0.03f, 0.005f, 0.16f), Shapes.Mat(Shapes.Hex("#5C3A1E"), 0.5f), "Arrow");
                Shapes.Box(root, P(x, 0.046f, FoulZ), V(1.06f, 0.006f, 0.05f), red, "Foul line");
                foreach (var sx in new[] { -0.65f, 0.65f }) Shapes.Box(root, P(x + sx, 0.0f, (FoulZ + 18.6f) / 2), V(0.24f, 0.05f, 18.6f - FoulZ), gutter, "Gutter");
                Shapes.Box(root, P(x, 0.0f, 19.3f), V(1.6f, 0.05f, 1.4f), dark, "Pit");
                // The cushion that catches the ball at the back of the pit, with its padded ribs.
                Shapes.Box(root, P(x, 0.55f, 19.62f), V(1.6f, 1.1f, 0.16f), dark, "Pit cushion");
                for (int r = 0; r < 5; r++) Shapes.Box(root, P(x - 0.64f + r * 0.32f, 0.55f, 19.52f), V(0.28f, 1.0f, 0.06f), red, "Pit cushion rib");
                // Masking unit over the pins.
                Shapes.Box(root, P(x, 2.0f, 18.6f), V(1.7f, 1.0f, 0.3f), dark, "Masking unit");
                lane.Screen = new Material(Shapes.Glow(Shapes.Hex(li % 2 == 0 ? "#3FD0C9" : "#FF6F61")));
                Shapes.Box(root, P(x, 2.0f, 18.44f), V(1.5f, 0.8f, 0.02f), lane.Screen, "Masking glow");
                var spot = new GameObject("Lane light").AddComponent<Light>();
                spot.transform.SetParent(root, false); spot.transform.position = P(x, 1.6f, 17.2f);
                spot.type = LightType.Point; spot.range = 4; spot.intensity = 1.4f; spot.color = Shapes.Hex("#FFF2D8"); spot.shadows = LightShadows.None;
                // Pins.
                var head = P(x, 0.05f, HeadPinZ);
                for (int i = 0; i < 10; i++)
                {
                    var ps = PinSpot(i);
                    var pin = new GameObject("Pin " + (i + 1)).transform;
                    pin.SetParent(root, false);
                    pin.position = head + new Vector3(ps.x, 0, ps.y);
                    Shapes.Cylinder(pin, V(0, 0.09f, 0), V(0.085f, 0.09f, 0.085f), white, "Pin base");
                    Shapes.Ball(pin, V(0, 0.15f, 0), 0.12f, white, "Pin belly");
                    Shapes.Cylinder(pin, V(0, 0.27f, 0), V(0.05f, 0.05f, 0.05f), white, "Pin neck");
                    Shapes.Cylinder(pin, V(0, 0.26f, 0), V(0.055f, 0.008f, 0.055f), red, "Stripe");
                    Shapes.Cylinder(pin, V(0, 0.285f, 0), V(0.055f, 0.008f, 0.055f), red, "Stripe");
                    Shapes.Ball(pin, V(0, 0.34f, 0), 0.075f, white, "Pin head");
                    lane.Pins[i] = pin; lane.PinHome[i] = pin.position;
                }
                lane.Ball = Shapes.Ball(root, P(x, 0.11f, FoulZ - 0.6f), 0.22f, Shapes.Mat(Shapes.Hex(new[] { "#7C5CFF", "#FF6F61", "#1F8A8A", "#F2C94C" }[li]), 0.95f), "Ball").transform;
                lane.Ball.gameObject.SetActive(false);
                lane.Foul = P(x, 0, FoulZ);
                // Console and lane number over the approach.
                var num = Holder("Lane " + (li + 1));
                Shapes.Cylinder(num.transform, P(x, 0.5f, 3.2f), V(0.08f, 0.5f, 0.08f), chrome, "Console post");
                Shapes.Box(num.transform, P(x, 1.05f, 3.2f), V(0.5f, 0.32f, 0.06f), Shapes.Glow(Shapes.Hex("#203A55")), "Console screen");
                Town.Sign(P(x, 2.7f, FoulZ + 0.2f), 180, "LANE " + (li + 1), li % 2 == 0 ? "#1F8A8A" : "#FF6F61", 1.0f, 0.3f, root);
                lane.Spot = MakeThing(num, "lane" + li, "Lane " + (li + 1), V(x, 0, FoulZ - 1.3f), 0);
                Lanes.Add(lane);
            }
            yield return null;
            // Ball returns between lane pairs and racks of house balls.
            foreach (var x in new[] { 9.7f, 16.3f })
            {
                yield return null;
                Put(new[] { "ballReturn" }, V(x, 0, 4.6f), 180, V(0.9f, 0.75f, 1.9f), false);
                BlockRect(x - 0.4f, 3.6f, x + 0.4f, 5.6f);
            }
            yield return null;
            // Curved settees behind each pair.
            foreach (var x in new[] { 9.7f, 16.3f })
            {
                yield return null;
                for (int s = -2; s <= 2; s++)
                {
                    var at = V(x + s * 0.62f, 0, 1.5f + Mathf.Abs(s) * 0.18f);
                    Tint(Put(new[] { "loungeSofaCorner", "loungeSofa" }, at, s * 10, V(0.66f, 0.85f, 0.85f), false), s % 2 == 0 ? Shapes.Hex("#D9604F") : Shapes.Hex("#1F7A7A"));
                }
                Put(new[] { "tableRound" }, V(x, 0, 2.6f), 0, V(0.8f, 0.55f, 0.8f), false);
                BlockRect(x - 1.6f, 1.0f, x + 1.6f, 2.2f);
            }

            yield return null;
            // ----- Shoe counter and snack bar (left) -----
            for (int i = 0; i < 4; i++) Put(new[] { "kitchenBar" }, V(1.7f + i, 0, 8.5f), 0, V(1.0f, 1.12f, 0.75f), false);
            yield return null;
            Put(new[] { "shoeWall" }, V(3.2f, 0, 10.6f), 180, V(4.2f, 2.2f, 0.36f), false);
            yield return null;
            Put(new[] { "computerScreen" }, V(2.2f, 1.12f, 8.5f), 0, V(0.42f, 0.38f, 0.18f), false);
            yield return null;
            BlockRect(1.0f, 8.0f, 5.4f, 11.0f);
            yield return null;
            Town.Sign(P(3.2f, 2.6f, 10.6f), 180, "SHOES", "#FF6F61", 1.6f, 0.4f, root);
            yield return null;
            var shoeDesk = Group("Shoe desk", V(3.2f, 0, 8.5f));
            var sbx = shoeDesk.AddComponent<BoxCollider>(); sbx.center = V(0, 0.6f, 0); sbx.size = V(4.2f, 1.2f, 0.9f);
            ShoeDesk = MakeThing(shoeDesk, "shoes", "Shoe counter", V(3.2f, 0, 7.4f), 0);
            Person("deskclerk", "Dot", "Casual2_Female", 2, 4, 2, 1, V(3.2f, 0, 9.3f), 180, false);
            yield return null;
            // Snack bar with a pizza oven glow.
            for (int i = 0; i < 5; i++) Put(new[] { "kitchenBar" }, V(1.2f + i, 0, 15.2f), 0, V(1.0f, 1.12f, 0.75f), false);
            yield return null;
            Put(new[] { "brickOven" }, V(3.2f, 0, 17.6f), 180, V(2.0f, 2.3f, 1.1f), false);
            yield return null;
            Put(new[] { "fryer" }, V(5.0f, 0, 17.8f), 180, V(0.8f, 1.05f, 0.7f), false);
            yield return null;
            Put(new[] { "kitchenFridge" }, V(1.3f, 0, 17.8f), 180, V(0.8f, 1.9f, 0.7f), false);
            yield return null;
            for (int i = 0; i < 3; i++) Put(new[] { "pizza-box" }, V(4.9f, 1.12f + i * 0.05f, 15.2f), i * 5, V(0.42f, 0.05f, 0.42f), false);
            yield return null;
            Put(new[] { "tapRow" }, V(2.0f, 1.12f, 15.35f), 0, V(0.9f, 0.5f, 0.3f), false);
            yield return null;
            Town.Sign(P(3.2f, 2.7f, 18.0f), 180, "PIN PIZZA", "#1F8A8A", 2.2f, 0.45f, root);
            yield return null;
            for (int i = 0; i < 3; i++) Put(new[] { "stoolBar", "stoolBarSquare" }, V(1.8f + i * 1.4f, 0, 14.4f), 0, V(0.45f, 0.75f, 0.45f));
            yield return null;
            BlockRect(0.8f, 14.8f, 5.6f, 15.6f); BlockRect(0.8f, 17.1f, 5.6f, 18.4f);      // the bar and the kitchen; you can walk between them
            yield return null;
            var snack = Group("Snack bar", V(3.2f, 0, 15.2f));
            var nbx = snack.AddComponent<BoxCollider>(); nbx.center = V(0, 0.6f, 0); nbx.size = V(4.8f, 1.2f, 0.9f);
            SnackBar = MakeThing(snack, "snackbar", "Pin Pizza", V(3.2f, 0, 13.6f), 0);
            Person("cook", "Benny", "Casual_Male", 1, 2, 3, 0, V(3.2f, 0, 16.2f), 180, false);
            yield return null;
            for (int i = 0; i < 2; i++)
            {
                yield return null;
                Put(new[] { "tableRound" }, V(2.0f + i * 2.4f, 0, 12.0f), 0, V(0.9f, 0.76f, 0.9f), false);
                BlockRect(1.5f + i * 2.4f, 11.5f, 2.5f + i * 2.4f, 12.5f);
            }

            yield return null;
            // ----- Arcade (right) -----
            var cabColors = new[] { "#7C5CFF", "#FF6F61", "#3FD0C9", "#FFD23F", "#2D6CDF" };
            for (int i = 0; i < 5; i++)
            {
                yield return null;
                float z = 8.0f + i * 1.6f;
                var cab = Holder("Arcade " + i);
                Town.Fit.Make(cab.transform, "arcade", P(24.95f, 0, z), 90, V(0.8f, 1.95f, 0.95f), i);
                if (i == 2) Arcade = MakeThing(cab, "arcade", "Arcade games", V(23.8f, 0, z), 90);
            }
            yield return null;
            BlockRect(24.4f, 7.4f, 26f, 15.4f);
            yield return null;
            var claw = Holder("Claw machine");
            Town.Fit.Make(claw.transform, "clawGame", P(22.6f, 0, 17.6f), 0, V(1.2f, 2.2f, 1.2f), 3);
            yield return null;
            BlockRect(21.9f, 16.9f, 23.3f, 18.3f);
            yield return null;
            Claw = MakeThing(claw, "claw", "Claw machine", V(22.6f, 0, 16.4f), 0);

            // Big warm lights for the extra room.
            foreach (var p in new[] { V(13, 3.1f, 2.5f), V(3, 3.1f, 13), V(23, 3.1f, 12), V(13, 3.1f, 10), V(20, 3.1f, 4) })
            {
                yield return null;
                var l = new GameObject("Light").AddComponent<Light>();
                l.transform.SetParent(root, false); l.transform.position = O + p;
                l.type = LightType.Point; l.range = 12; l.intensity = 0.9f; l.color = Shapes.Hex("#FFE6C8"); l.shadows = LightShadows.None;
            }
            yield return null;
            // Neon strips along the side walls.
            foreach (var x in new[] { 0.05f, W - 0.05f })
            {
                yield return null;
                Shapes.Box(root, P(x, 2.9f, BowlD / 2), V(0.04f, 0.06f, BowlD), Shapes.Glow(Shapes.Hex("#3FD0C9")), "Neon");
                Shapes.Box(root, P(x, 2.75f, BowlD / 2), V(0.04f, 0.04f, BowlD), Shapes.Glow(Shapes.Hex("#FF6F61")), "Neon");
            }
        }

        /// Owner upgrades you can see: 0 = two racing sim pods by the front, 1 = a dance-game
        /// floor beside the arcade, 2 = cosmic bowling (black-light neon over the lanes).
        public Thing BowlExtra(int k)
        {
            switch (k)
            {
                case 0:
                {
                    var g = Holder("Sim pods");
                    for (int i = 0; i < 2; i++) Town.Fit.Make(g.transform, "simPod", P(24.3f, 0, 2.4f + i * 2.1f), 90, V(1.6f, 1.95f, 1.5f), i + 5);
                    BlockRect(23.4f, 1.5f, 26f, 5.4f);
                    return MakeThing(g, "simpods", "Racing sims", V(22.8f, 0, 3.4f), 90);
                }
                case 1:
                {
                    var g = Holder("Dance floor game");
                    Town.Fit.Make(g.transform, "danceTiles", P(21.8f, 0.01f, 10.6f), 0, V(1.8f, 0.03f, 2.6f), 2);
                    var screen = Shapes.Box(g.transform, P(21.8f, 1.6f, 12.05f), V(1.6f, 1.0f, 0.08f), Shapes.Glow(Shapes.Hex("#E040FB")), "Dance screen");
                    Shapes.Box(g.transform, P(21.8f, 0.55f, 12.1f), V(1.7f, 1.1f, 0.3f), Shapes.Mat(Shapes.Hex("#15121C"), 0.4f), "Dance cabinet");
                    BlockRect(21.0f, 11.9f, 22.6f, 12.3f);
                    return MakeThing(g, "dance", "Dance game", V(21.8f, 0, 10.4f), 0);
                }
                default:
                {
                    var g = Holder("Cosmic bowling");
                    var purple = Shapes.Glow(Shapes.Hex("#7C3AED")); var pink = Shapes.Glow(Shapes.Hex("#FF4FD8")); var lime = Shapes.Glow(Shapes.Hex("#B6FF3B"));
                    for (int i = 0; i < 6; i++) Shapes.Box(g.transform, P(13, 3.05f, 6.5f + i * 2.3f), V(13.0f, 0.05f, 0.08f), i % 2 == 0 ? purple : pink, "Black light");
                    var rng = new System.Random(5);
                    for (int i = 0; i < 40; i++) Shapes.Ball(g.transform, P(6.6f + (float)rng.NextDouble() * 12.8f, 3.1f, 6f + (float)rng.NextDouble() * 13f), 0.06f, i % 3 == 0 ? lime : i % 3 == 1 ? pink : purple, "Glow star");
                    return null;
                }
            }
        }
    }
}
