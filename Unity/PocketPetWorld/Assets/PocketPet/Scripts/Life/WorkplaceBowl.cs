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

        void BlockRect(float x0, float z0, float x1, float z1)
        {
            for (int x = Mathf.FloorToInt(O.x + x0); x < O.x + x1; x++)
                for (int z = Mathf.FloorToInt(O.z + z0); z < O.z + z1; z++) Grid.Block(new Vector2Int(x, z));
        }

        void Bowling()
        {
            Shell("carpet", "#2A2440", "#2A2440", "#1C2E3A", "#1F8A8A", null, "#FF6F61", 0.6f, false);
            Exit.Title = "Front doors";
            var maple = Look.Wood("#D8B07A", 4);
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
                float x = (float)rng.NextDouble() * W, z = (float)rng.NextDouble() * 5.6f;
                if (x > 6.4f && x < 19.6f && z > 3.2f) continue;
                Shapes.Cylinder(root, P(x, 0.006f, z), V(0.16f, 0.002f, 0.16f), Shapes.Glow(Shapes.Hex(i % 3 == 0 ? "#FF6F61" : i % 3 == 1 ? "#3FD0C9" : "#FFD23F")), "Confetti");
            }

            // ----- The lanes -----
            Look.Ground(root, new Rect(O.x + 6.4f, O.z + 3.4f, 13.2f, 2.8f), 0.01f, Look.Wood("#C99A64", 3), "Approach");
            BlockRect(6.4f, FoulZ, 19.6f, BowlD);
            for (int li = 0; li < 4; li++)
            {
                float x = LaneXs[li];
                var lane = new Lane();
                Shapes.Box(root, P(x, 0.02f, (FoulZ + 18.6f) / 2), V(1.06f, 0.04f, 18.6f - FoulZ), maple, "Lane");
                for (int s = 0; s < 7; s++) Shapes.Box(root, P(x - 0.39f + s * 0.13f, 0.045f, FoulZ + 4.4f + (s == 3 ? -0.3f : Mathf.Abs(s - 3) * 0.12f)), V(0.03f, 0.005f, 0.16f), Shapes.Mat(Shapes.Hex("#5C3A1E"), 0.5f), "Arrow");
                Shapes.Box(root, P(x, 0.046f, FoulZ), V(1.06f, 0.006f, 0.05f), red, "Foul line");
                foreach (var sx in new[] { -0.65f, 0.65f }) Shapes.Box(root, P(x + sx, 0.0f, (FoulZ + 18.6f) / 2), V(0.24f, 0.05f, 18.6f - FoulZ), gutter, "Gutter");
                Shapes.Box(root, P(x, 0.0f, 19.3f), V(1.6f, 0.05f, 1.4f), dark, "Pit");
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
            // Ball returns between lane pairs and racks of house balls.
            foreach (var x in new[] { 9.7f, 16.3f })
            {
                Shapes.Box(root, P(x, 0.35f, 4.6f), V(0.7f, 0.7f, 1.8f), teal, "Ball return");
                Shapes.Box(root, P(x, 0.72f, 4.6f), V(0.5f, 0.06f, 1.6f), chrome, "Return rails");
                for (int b = 0; b < 3; b++) Shapes.Ball(root, P(x, 0.86f, 4.0f + b * 0.5f), 0.22f, Shapes.Mat(Shapes.Hex(new[] { "#7C5CFF", "#FF6F61", "#3FD0C9" }[b]), 0.95f), "Ball");
                BlockRect(x - 0.4f, 3.6f, x + 0.4f, 5.6f);
            }
            // Curved settees behind each pair.
            foreach (var x in new[] { 9.7f, 16.3f })
            {
                for (int s = -2; s <= 2; s++)
                {
                    var seg = Shapes.Box(root, P(x + s * 0.62f, 0.24f, 1.6f + Mathf.Abs(s) * 0.18f), V(0.62f, 0.48f, 0.7f), coral, "Settee");
                    seg.transform.rotation = Quaternion.Euler(0, s * 10, 0);
                    var back = Shapes.Box(root, P(x + s * 0.62f, 0.6f, 1.25f + Mathf.Abs(s) * 0.18f), V(0.62f, 0.7f, 0.16f), teal, "Settee back");
                    back.transform.rotation = Quaternion.Euler(0, s * 10, 0);
                }
                Shapes.Cylinder(root, P(x, 0.25f, 2.6f), V(0.7f, 0.25f, 0.7f), chrome, "Table");
                BlockRect(x - 1.6f, 1.0f, x + 1.6f, 2.2f);
            }

            // ----- Shoe counter and snack bar (left) -----
            Shapes.Box(root, P(3.2f, 0.55f, 8.5f), V(4.0f, 1.1f, 0.7f), teal, "Shoe counter");
            Shapes.Box(root, P(3.2f, 1.12f, 8.5f), V(4.2f, 0.06f, 0.85f), chrome, "Counter top");
            for (int r = 0; r < 4; r++) for (int c = 0; c < 8; c++)
                    Shapes.Box(root, P(1.4f + c * 0.48f, 0.4f + r * 0.5f, 10.5f), V(0.36f, 0.14f, 0.3f), Shapes.Mat(Shapes.Hex((r + c) % 3 == 0 ? "#D9473B" : (r + c) % 3 == 1 ? "#2B2B33" : "#E8E2D0"), 0.4f), "Bowling shoes");
            Shapes.Box(root, P(3.2f, 1.1f, 10.75f), V(4.2f, 2.2f, 0.1f), dark, "Shoe shelf back");
            BlockRect(1.0f, 8.0f, 5.4f, 11.0f);
            Town.Sign(P(3.2f, 2.6f, 10.6f), 180, "SHOES", "#FF6F61", 1.6f, 0.4f, root);
            var shoeDesk = Group("Shoe desk", V(3.2f, 0, 8.5f));
            var sbx = shoeDesk.AddComponent<BoxCollider>(); sbx.center = V(0, 0.6f, 0); sbx.size = V(4.2f, 1.2f, 0.9f);
            ShoeDesk = MakeThing(shoeDesk, "shoes", "Shoe counter", V(3.2f, 0, 7.4f), 0);
            Person("deskclerk", "Dot", "Casual2_Female", 2, 4, 2, 1, V(3.2f, 0, 9.3f), 180, false);
            // Snack bar with a pizza oven glow.
            Shapes.Box(root, P(3.2f, 0.55f, 15.2f), V(4.6f, 1.1f, 0.7f), coral, "Snack bar");
            Shapes.Box(root, P(3.2f, 1.12f, 15.2f), V(4.8f, 0.06f, 0.85f), chrome, "Bar top");
            Shapes.Box(root, P(3.2f, 1.6f, 17.6f), V(1.6f, 1.2f, 0.9f), Shapes.Mat(Shapes.Hex("#7A3B2A"), 0.2f), "Pizza oven");
            Shapes.Box(root, P(3.2f, 1.45f, 17.13f), V(0.8f, 0.4f, 0.04f), Shapes.Glow(Shapes.Hex("#FF8A3C")), "Oven fire");
            Town.Sign(P(3.2f, 2.7f, 18.0f), 180, "PIN PIZZA", "#1F8A8A", 2.2f, 0.45f, root);
            for (int i = 0; i < 3; i++) Put(new[] { "stoolBar", "stoolBarSquare" }, V(1.8f + i * 1.4f, 0, 14.4f), 0, V(0.45f, 0.75f, 0.45f));
            BlockRect(0.8f, 14.8f, 5.6f, 18.4f);
            var snack = Group("Snack bar", V(3.2f, 0, 15.2f));
            var nbx = snack.AddComponent<BoxCollider>(); nbx.center = V(0, 0.6f, 0); nbx.size = V(4.8f, 1.2f, 0.9f);
            SnackBar = MakeThing(snack, "snackbar", "Pin Pizza", V(3.2f, 0, 13.6f), 0);
            Person("cook", "Benny", "Casual_Male", 1, 2, 3, 0, V(3.2f, 0, 16.2f), 180, false);
            for (int i = 0; i < 2; i++)
            {
                Shapes.Cylinder(root, P(2.0f + i * 2.4f, 0.37f, 12.0f), V(0.7f, 0.37f, 0.7f), chrome, "Cafe table");
                Shapes.Cylinder(root, P(2.0f + i * 2.4f, 0.75f, 12.0f), V(0.9f, 0.02f, 0.9f), Shapes.Mat(Shapes.Hex("#FFD23F"), 0.4f), "Table top");
                BlockRect(1.5f + i * 2.4f, 11.5f, 2.5f + i * 2.4f, 12.5f);
            }

            // ----- Arcade (right) -----
            var cabColors = new[] { "#7C5CFF", "#FF6F61", "#3FD0C9", "#FFD23F", "#2D6CDF" };
            for (int i = 0; i < 5; i++)
            {
                float z = 8.0f + i * 1.6f;
                var cab = Holder("Arcade " + i);
                Shapes.Box(cab.transform, P(24.9f, 0.9f, z), V(0.9f, 1.8f, 0.9f), Shapes.Mat(Shapes.Hex(cabColors[i]), 0.4f), "Cabinet");
                var scr = Shapes.Box(cab.transform, P(24.44f, 1.3f, z), V(0.04f, 0.5f, 0.6f), Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#9AF0FF" : "#FFB0E0")), "Screen");
                Shapes.Box(cab.transform, P(24.4f, 0.95f, z), V(0.2f, 0.08f, 0.7f), dark, "Controls");
                Shapes.Box(cab.transform, P(24.9f, 1.88f, z), V(0.92f, 0.2f, 0.92f), Shapes.Glow(Shapes.Hex(cabColors[(i + 2) % 5])), "Marquee");
                if (i == 2) Arcade = MakeThing(cab, "arcade", "Arcade games", V(23.8f, 0, z), 90);
            }
            BlockRect(24.4f, 7.4f, 26f, 15.4f);
            var claw = Holder("Claw machine");
            Shapes.Box(claw.transform, P(22.6f, 0.45f, 17.6f), V(1.2f, 0.9f, 1.2f), coral, "Claw base");
            Shapes.Box(claw.transform, P(22.6f, 1.45f, 17.6f), V(1.15f, 1.1f, 1.15f), Shapes.Mat(Shapes.Hex("#DDF2FF"), 0.95f), "Claw glass");
            for (int i = 0; i < 9; i++) Shapes.Ball(claw.transform, P(22.25f + (i % 3) * 0.35f, 1.05f, 17.25f + (i / 3) * 0.35f), 0.3f, Shapes.Mat(Shapes.Hex(cabColors[i % 5]), 0.1f), "Plush");
            Shapes.Box(claw.transform, P(22.6f, 2.1f, 17.6f), V(1.2f, 0.2f, 1.2f), Shapes.Glow(Shapes.Hex("#FFD23F")), "Claw top");
            BlockRect(21.9f, 16.9f, 23.3f, 18.3f);
            Claw = MakeThing(claw, "claw", "Claw machine", V(22.6f, 0, 16.4f), 0);

            // Big warm lights for the extra room.
            foreach (var p in new[] { V(13, 3.1f, 2.5f), V(3, 3.1f, 13), V(23, 3.1f, 12), V(13, 3.1f, 10), V(20, 3.1f, 4) })
            {
                var l = new GameObject("Light").AddComponent<Light>();
                l.transform.SetParent(root, false); l.transform.position = O + p;
                l.type = LightType.Point; l.range = 12; l.intensity = 0.9f; l.color = Shapes.Hex("#FFE6C8"); l.shadows = LightShadows.None;
            }
            // Neon strips along the side walls.
            foreach (var x in new[] { 0.05f, W - 0.05f })
            {
                Shapes.Box(root, P(x, 2.9f, BowlD / 2), V(0.04f, 0.06f, BowlD), Shapes.Glow(Shapes.Hex("#3FD0C9")), "Neon");
                Shapes.Box(root, P(x, 2.75f, BowlD / 2), V(0.04f, 0.04f, BowlD), Shapes.Glow(Shapes.Hex("#FF6F61")), "Neon");
            }
        }
    }
}
