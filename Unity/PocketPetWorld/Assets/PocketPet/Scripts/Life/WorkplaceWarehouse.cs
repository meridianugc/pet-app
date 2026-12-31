using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The car warehouse, dug in behind the vault: a black mirror floor under a ceiling of glowing
    /// hexagons, three turning platforms down the middle, a wall of double-stacked cars, slanted track
    /// bays, tilted show ramps, a lounge with a bar, and its own car elevator.
    public partial class Workplace
    {
        public const float WareW = 43, WareD = 27, WareH = 6;
        /// Where the vault's back wall opens onto it, from the vault's own corner.
        public const float WareDoorAt = 10.5f, WareDoorW = 2.0f, WareDoorH = 2.45f;
        const float WareIn = 35.5f;      // the same doorway from in here

        /// One place a car can stand. Section: 1 the hall, 2 the platforms, 4 the double stacks.
        public class WareSpot
        {
            public string Name, Icon; public int Section, Level;
            public Vector3 At; public float Yaw, Pitch;     // from the room's corner
            public Transform Holder;                        // what the car stands on: a turntable, a lift deck, or nothing
            public Vector3[] Way;                           // the way out to the elevator
            public GameObject Mark; public Thing Thing;
            public readonly List<Vector2Int> Floor = new List<Vector2Int>();   // the squares a car takes up on the open floor: only in the way while it stands there
        }
        public static readonly List<WareSpot> WareLayout = MakeWareLayout();
        public readonly List<WareSpot> WareSpots = new List<WareSpot>();
        public Transform WareLift { get; private set; }
        public Vector3 WareLiftSpot => O + V(39.5f, 0, 6);
        public Thing VaultWareDoor { get; private set; }
        public Transform WareDoorLeft, WareDoorRight;       // on the vault's side
        readonly GameObject[] warePart = new GameObject[3], wareLess = new GameObject[3];
        readonly List<Transform> turning = new List<Transform>();
        Material hexGlow, hexSoft; readonly List<Light> hexLamps = new List<Light>();

        void SquaresUnder(WareSpot d, List<Vector2Int> into)
        {
            var at = O + d.At; var back = Quaternion.Inverse(Quaternion.Euler(0, d.Yaw, 0));
            for (int x = Mathf.FloorToInt(at.x - 3); x <= at.x + 3; x++) for (int z = Mathf.FloorToInt(at.z - 3); z <= at.z + 3; z++) { var c = new Vector2Int(x, z); var l = back * (HouseGrid.ToWorld(c) - new Vector3(at.x, 0, at.z)); if (Mathf.Abs(l.x) < 1.1f && Mathf.Abs(l.z) < 2.3f) into.Add(c); }
        }

        bool[] wareFull;
        /// A car stands on this spot, or has just left it.
        public void WareStands(int spot, bool on)
        {
            wareFull ??= new bool[WareSpots.Count]; if (wareFull[spot] == on) return; wareFull[spot] = on;
            foreach (var c in WareSpots[spot].Floor) Grid.Block(c, on);
        }

        static List<WareSpot> MakeWareLayout()
        {
            var l = new List<WareSpot>();
            Vector3 aisle = V(31.3f, 0, 9.3f), turn = V(36.6f, 0, 11.3f), on = V(39.2f, 0, 10.2f);
            void Add(string name, string icon, int section, Vector3 at, float yaw, int level = 0, float pitch = 0, params Vector3[] way) =>
                l.Add(new WareSpot { Name = name, Icon = icon, Section = section, At = at, Yaw = yaw, Level = level, Pitch = pitch, Way = way });
            for (int i = 0; i < 3; i++) Add("Platform " + (i + 1), "glowing-star", 2, V(12 + i * 8, 0.32f, 13.6f), 180, 0, 0, V(12 + i * 8, 0, 9.6f), aisle, turn, on);
            for (int i = 0; i < 2; i++) Add("Show ramp " + (i + 1), "trophy", 1, V(34.3f + i * 4.6f, (RampLo + RampHi) / 2, 16f), 180, 0, Mathf.Atan2(RampHi - RampLo, RampLong) * Mathf.Rad2Deg, i == 0 ? new[] { V(34.3f, 0, 12.2f), V(36.9f, 0, 10.9f), V(39.3f, 0, 9.6f) } : new[] { V(39.3f, 0, 11.0f) });
            for (int i = 0; i < 5; i++) Add("Front row " + (i + 1), "automobile", 1, V(10 + i * 4, 0, 3.9f), 0, 0, 0, V(10.6f + i * 4, 0, 8.4f), aisle, turn, on);
            for (int i = 0; i < 4; i++) Add("Track bay " + (i + 1), "racing-car", 1, V(3.7f, 0, 5.2f + i * 3.7f), 66, 0, 0, V(7.6f, 0, 7.4f + i * 2.6f), V(14, 0, 9.3f), aisle, turn, on);
            for (int i = 0; i < 6; i++) Add("Stack " + (i + 1) + ", floor", "building-construction", 4, V(5 + i * 3.4f, 0, 23.6f), 180, 0, 0, V(5.6f + i * 3.4f, 0, 19f), V(30, 0, 18.4f), V(31.3f, 0, 12.5f), turn, on);
            for (int i = 0; i < 6; i++) Add("Stack " + (i + 1) + ", upper deck", "elevator", 4, V(5 + i * 3.4f, 2.2f, 23.6f), 180, 1, 0, V(5.6f + i * 3.4f, 0, 19f), V(30, 0, 18.4f), V(31.3f, 0, 12.5f), turn, on);
            return l;
        }

        static readonly string[] HexHues = { "#E4F4FF", "#B06CFF", "#FF3B4E", "#FFC45C", "#38E8D0", "#4C8DFF" };
        public static readonly (string name, string hex)[] HexColors = { ("Ice white", HexHues[0]), ("Violet", HexHues[1]), ("Race red", HexHues[2]), ("Gold", HexHues[3]), ("Mint", HexHues[4]), ("Electric blue", HexHues[5]) };

        IEnumerator WarehouseSteps()
        {
            var black = Shapes.Mat(Shapes.Hex("#101216"), 0.6f); var steel = Shapes.Mat(Shapes.Hex("#8D949F"), 0.85f); var graphite = Shapes.Mat(Shapes.Hex("#23262D"), 0.55f);
            var yellow = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f); var red = Shapes.Mat(Shapes.Hex("#C8322B"), 0.5f); var white = Shapes.Mat(Shapes.Hex("#EDEFF3"), 0.4f);
            var slab = Surf.Get("concrete", "#5A5F68", 1); var rib = Surf.Get("brushed", "#3A3F48", 1); var truss = Surf.Get("corrugated", "#2A2E36", 1);
            hexGlow = new Material(Shapes.Glow(Color.white)); hexSoft = new Material(Shapes.Glow(Color.white));
            Town.Fit.Look = Furnish("#3B2C24", "#23272F", "#C8322B", "#C9CED2", "#2A2F3A", "#25272B", true, 1);

            // ----- The shell: four walls that step aside from above, like every other room -----
            var g = new GameObject("Room"); g.transform.SetParent(root, false); g.transform.localPosition = O;
            Skin = g.AddComponent<RoomSkin>(); Skin.W = W; Skin.D = D; Skin.H = WareH;
            inside = new Rect(O.x, O.z, W, D); eyeLevel.RemoveAll(q => q == null); eyeLevel.Add(this);
            entryAt = O + V(WareIn, 0, 1.4f); centerAt = O + V(24, 0, 12);
            for (int side = 0; side < 4; side++)
            {
                Skin.Walls[side] = WareWall(g.transform, side, slab, rib, graphite, black).Build(g.transform, "Warehouse wall", false, true);
                yield return null;
            }
            // ----- The mirror floor: smoked glass over the same hexagons hung upside down -----
            var pit = new Kit(); var deep = Shapes.Mat(Shapes.Hex("#050608"), 0);
            pit.Box(deep, V(W / 2, -WareH - 0.6f, D / 2), V(W, 0.2f, D));
            foreach (int e in new[] { 0, 1 }) { pit.Box(deep, V(e * W + (e * 2 - 1) * 0.1f, -3.4f, D / 2), V(0.2f, 6.7f, D)); pit.Box(deep, V(W / 2, -3.4f, e * D + (e * 2 - 1) * 0.1f), V(W, 6.7f, 0.2f)); }
            pit.Build(g.transform, "Under the floor", false, true);
            var clear = new Material(Shapes.Mat(new Color(0.035f, 0.04f, 0.05f, 0.88f), 0.93f)); clear.color = new Color(0.035f, 0.04f, 0.05f, 0.88f);
            if (clear.HasProperty("_Surface"))
            {
                clear.SetFloat("_Surface", 1); clear.SetOverrideTag("RenderType", "Transparent"); clear.renderQueue = 3000;
                clear.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); clear.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                clear.SetInt("_ZWrite", 0); clear.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            var fk = new Kit(); fk.Ground(clear, new Rect(0, 0, W, D), 0); fk.Build(g.transform, "Mirror floor", false, true);
            yield return null;

            // ----- The hexagons, and dark steel over them -----
            var up = HexCeiling(hexGlow, WareH - 0.42f, 0.085f);
            up.Box(black, V(W / 2, WareH + 0.05f, D / 2), V(W, 0.1f, D), 0, 0.5f, true, true);
            for (float x = 3.6f; x < W; x += 7.2f) { up.Box(truss, V(x, WareH - 0.16f, D / 2), V(0.22f, 0.3f, D), 0, 0.5f, true, true); }
            for (float z = 3; z < D; z += 5.2f) up.Tube(steel, V(0.2f, WareH - 0.2f, z), V(W - 0.2f, WareH - 0.2f, z), 0.05f, 8);
            Skin.Ceiling = up.Build(g.transform, "Hexagon ceiling", false, true);
            yield return null;
            HexCeiling(hexSoft, -WareH + 0.42f, 0.11f).Build(g.transform, "Hexagons in the floor", false, true);
            yield return null;
            for (int i = 0; i < 6; i++)
            {
                var l = new GameObject("Hexagon light").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.position = P(W * (i % 3 + 0.5f) / 3, WareH - 1.3f, D * (i / 3 + 0.5f) / 2);
                l.type = LightType.Point; l.range = 17; l.intensity = 2.5f; l.shadows = LightShadows.None; hexLamps.Add(l);
            }
            HexColor(0);

            // ----- Signs (clear of the ribs and light lines on the walls, which reach 0.34 m in) and stripes -----
            Town.Sign(P(12.8f, 5.05f, D - 0.4f), 180, "THE COLLECTION", "#C8322B", 7.2f, 0.85f, root);
            Town.Sign(P(0.4f, 4.4f, 11), 90, "TRACK", "#1B1E24", 3.4f, 0.7f, root);
            Town.Sign(P(WareIn, 2.95f, 0.4f), 0, "VAULT", "#5CE1E6", 1.8f, 0.36f, root);
            Town.Sign(P(39.5f, 3.4f, 0.4f), 0, "CAR ELEVATOR", "#F2C14E", 2.6f, 0.4f, root);
            var fl = new Kit();
            // Lanes, bay lines and a checkered start line by the track bays.
            foreach (var (z, x0, x1) in new[] { (7.0f, 8.2f, 37.4f), (10.2f, 8.2f, 37.4f) }) fl.Box(white, V((x0 + x1) / 2, 0.005f, z), V(x1 - x0, 0.006f, 0.07f));
            for (float x = 9; x < 37; x += 2.4f) fl.Box(yellow, V(x, 0.005f, 8.6f), V(1.1f, 0.006f, 0.1f));
            for (int i = 0; i <= 5; i++) fl.Box(white, V(8 + i * 4, 0.005f, 3.6f), V(0.09f, 0.006f, 5.2f));
            for (int i = 0; i < 24; i++) for (int j = 0; j < 2; j++) fl.Box((i + j) % 2 == 0 ? white : black, V(7.3f + j * 0.42f, 0.005f, 3.4f + i * 0.66f), V(0.42f, 0.006f, 0.66f));
            for (int i = 0; i < 5; i++) { float z = 3.4f + i * 3.7f; fl.Box(red, V(3.5f, 0.005f, z), V(5.6f, 0.006f, 0.12f), -24); }
            fl.Build(root, "Floor paint", false, true).transform.position = O;
            yield return null;

            // ----- Show ramps: polished wedges with lit edges -----
            for (int i = 0; i < 2; i++) { ShowRamp(V(34.3f + i * 4.6f, 0, 16f), graphite, steel, hexGlow); yield return null; }

            // ----- Turning platforms -----
            warePart[1] = Group("Platforms", V(0, 0, 0));
            for (int i = 0; i < 3; i++)
            {
                var at = V(12 + i * 8, 0, 13.6f);
                var still = new Kit(); still.Cyl(graphite, V(0, 0, 0), 3.15f, 0.2f, 72, true, 0.5f, 3.0f); still.Ring(hexGlow, V(0, 0.08f, 0), 3.13f, 0.06f, 72); still.Cyl(black, V(0, 0.2f, 0), 2.92f, 0.03f, 72);
                still.Build(warePart[1].transform, "Platform base", false, true).transform.position = O + at;
                var spin = new GameObject("Turntable").transform; spin.SetParent(warePart[1].transform, false); spin.position = O + at;
                var top = new Kit(); top.Cyl(steel, V(0, 0.23f, 0), 2.85f, 0.09f, 72); top.Ring(hexGlow, V(0, 0.27f, 0), 2.87f, 0.025f, 72);
                for (int r = 1; r < 5; r++) FlatRing(top, graphite, V(0, 0.322f, 0), r * 0.62f, 0.03f, 48);
                for (int a = 0; a < 24; a++) { float q = a * Mathf.PI / 12; top.Box(graphite, V(Mathf.Sin(q) * 2.6f, 0.322f, Mathf.Cos(q) * 2.6f), V(0.05f, 0.006f, 0.34f), a * 15); }
                top.Build(spin, "Turntable top", false, true); turning.Add(spin);
                yield return null;
            }
            wareLess[1] = Outline("PLATFORMS", V(20, 0, 13.6f), 23, 6, yellow);

            // ----- Double stacks along the back wall -----
            warePart[2] = Group("Double stacks", V(0, 0, 0));
            var decks = new Transform[6];
            for (int i = 0; i < 6; i++) { decks[i] = Stacker(warePart[2].transform, V(5 + i * 3.4f, 0, 23.6f), i, graphite, steel, yellow, red); yield return null; }
            wareLess[2] = Outline("DOUBLE STACKS", V(13.5f, 0, 23.4f), 21, 5.6f, yellow);

            // ----- The car elevator -----
            var lk = new Kit(); var lc = V(39.5f, 0, 6);
            lk.Box(black, lc + V(0, 0.006f, 0), V(3.1f, 0.01f, 5.5f));
            foreach (int e in new[] { -1, 1 }) { lk.Box(yellow, lc + V(e * 1.65f, 0.012f, 0), V(0.16f, 0.012f, 5.7f)); lk.Box(yellow, lc + V(0, 0.012f, e * 2.8f), V(3.4f, 0.012f, 0.16f)); foreach (int f in new[] { -1, 1 }) lk.Box(steel, lc + V(e * 1.62f, WareH / 2, f * 2.72f), V(0.16f, WareH, 0.16f)); lk.Box(steel, lc + V(e * 1.62f, 4.4f, 0), V(0.14f, 0.18f, 5.5f)); lk.Box(steel, lc + V(0, 4.4f, e * 2.72f), V(3.3f, 0.18f, 0.14f)); lk.Box(hexGlow, lc + V(e * 1.52f, 4.4f, 0), V(0.03f, 0.05f, 5.2f)); }
            lk.Build(root, "Elevator frame", true, true).transform.position = O;
            WareLift = Group("Warehouse elevator", lc).transform;
            var pk = new Kit(); pk.Box(steel, V(0, -0.02f, 0), V(2.9f, 0.08f, 5.3f)); for (int i = -6; i <= 6; i++) pk.Box(graphite, V(0, 0.022f, i * 0.4f), V(2.7f, 0.006f, 0.05f)); pk.Build(WareLift, "Plate", false, true);
            yield return null;

            // ----- The lounge, back right -----
            Rug(V(33.6f, 0.012f, 22.4f), V(6.4f, 0.01f, 4.6f), "#2B2F38");
            var sofa = Put(new[] { "loungeSofaLong" }, V(33.4f, 0, 23.4f), 180, V(3.4f, 0.9f, 1.05f)); Tint(sofa, Shapes.Hex("#7A1F22"));
            var ts = MakeThing(sofa, "waresofa", "Lounge sofa", V(33.4f, 0, 22.2f), 0); ts.Seat = P(33.4f, 0, 23.3f); ts.SeatYaw = 180; ts.SeatHeight = 0.45f;
            ts.Add(new Act { Name = "Take in the collection", Minutes = 45, Main = Need.Fun, Gain = 40, Pose = Pose.Sit, Line = "Every one of them. Mine." });
            ts.Add(new Act { Name = "Nap to the hum of the lights", Minutes = 60, Main = Need.Energy, Gain = 14, Pose = Pose.Sit, Asleep = true });
            Put(new[] { "tableCoffeeGlass" }, V(33.4f, 0, 21.2f), 0, V(1.5f, 0.42f, 0.75f));
            foreach (int e in new[] { -1, 1 }) { var c = Put(new[] { "loungeDesignChair" }, V(33.4f + e * 2.7f, 0, 21.4f), e < 0 ? 90 : 270, V(0.95f, 0.95f, 0.95f)); Tint(c, Shapes.Hex("#2A2F3A")); }
            yield return null;
            var bar = Put(new[] { "longBar" }, V(39.2f, 0, 23.2f), 180, V(4.2f, 1.1f, 0.75f));
            Put(new[] { "backBar" }, V(39.2f, 0, 26.5f), 180, V(4.4f, 2.5f, 0.5f)); for (int i = 0; i < 4; i++) Put(new[] { "stoolBar" }, V(37.7f + i, 0, 22.3f), 0, V(0.42f, 0.78f, 0.42f), false);
            var tb = MakeThing(bar, "warebar", "Garage bar", V(39.2f, 0, 21.5f), 0);
            tb.Add(new Act { Name = "Pour an old fashioned", Minutes = 15, Main = Need.Fun, Gain = 45, Also = new[] { (Need.Social, 6f) }, Anim = "pickup", Prop = "mug", Line = "To horsepower." });
            tb.Add(new Act { Name = "Grab a cold soda", Minutes = 5, Main = Need.Hunger, Gain = 60, Also = new[] { (Need.Fun, 8f) }, Anim = "pickup", Loop = false, Line = "Ice cold." });
            tb.Add(new Act { Name = "Host a car meet · $400", Minutes = 150, Cost = 400, Main = Need.Social, Gain = 90, Also = new[] { (Need.Fun, 60f) }, Trains = Skill.Charisma, Xp = 50, Anim = "victory", Line = "Hoods up, everybody." });
            yield return null;
            Put(new[] { "videoWall" }, V(33.4f, 1.6f, D - 0.32f), 180, V(4.4f, 2.4f, 0.12f), false);
            Put(new[] { "arcade" }, V(28.6f, 0, 26.2f), 180, V(0.8f, 1.8f, 0.85f)); Put(new[] { "arcade" }, V(29.6f, 0, 26.2f), 180, V(0.8f, 1.8f, 0.85f));
            var arc = Group("Arcade spot", V(29.1f, 0, 26.2f)); var ta = MakeThing(arc, "warearcade", "Racing cabinets", V(29.1f, 0, 25.0f), 0);
            ta.Add(new Act { Name = "Race the cabinet", Minutes = 30, Main = Need.Fun, Gain = 46, Trains = Skill.Driving, Xp = 20, Anim = "pickup", Move = "Type", Line = "New lap record." });
            yield return null;
            // Tools down the right wall.
            Put(new[] { "toolChest" }, V(W - 0.7f, 0, 11.2f), 270, V(1.7f, 1.45f, 0.65f)); Put(new[] { "workbench" }, V(W - 0.7f, 0, 13.4f), 270, V(2.2f, 0.92f, 0.7f)); Put(new[] { "pegTools" }, V(W - 0.3f, 1.35f, 13.4f), 270, V(2.4f, 1.1f, 0.06f), false);
            Put(new[] { "detailCart" }, V(W - 0.8f, 0, 18.6f), 270, V(1.0f, 0.95f, 0.5f)); Put(new[] { "trophyShelf" }, V(24.6f, 1.3f, D - 0.34f), 180, V(2.6f, 0.9f, 0.32f), false);
            var bench = Group("Bench spot", V(W - 0.8f, 0, 12.4f)); var tw = MakeThing(bench, "warebench", "Tool wall", V(W - 2.0f, 0, 12.4f), 90);
            tw.Add(new Act { Name = "Tune the engine", Minutes = 60, Main = Need.Fun, Gain = 14, Also = new[] { (Need.Hygiene, -8f) }, Trains = Skill.Mechanic, Xp = 60, Anim = "punch", Line = "Let's find a little more power." });
            tw.Add(new Act { Name = "Detail the collection", Minutes = 60, Main = Need.Fun, Gain = 24, Trains = Skill.Mechanic, Xp = 40, Anim = "pickup", Line = "One down. Only a few more to go.", Done = "Every panel is a mirror." });
            foreach (var (x, z) in new[] { (31.0f, 1.0f), (6.6f, 1.0f), (42.2f, 20.6f) }) Put(new[] { "pottedPlant" }, V(x, 0, z), 0, V(0.8f, 1.7f, 0.8f));
            yield return null;

            // ----- The light panel by the door, and the way back to the vault -----
            var panel = Group("Light panel", V(33.4f, 1.35f, 0.32f)); var pn = new Kit(); pn.Box(graphite, V(0, 0, 0), V(0.42f, 0.6f, 0.05f)); for (int i = 0; i < 6; i++) pn.Box(Shapes.Glow(Shapes.Hex(HexHues[i])), V(-0.1f + i % 2 * 0.2f, 0.17f - i / 2 * 0.17f, 0.03f), V(0.13f, 0.11f, 0.012f)); pn.Build(panel.transform, "Panel", false, true);
            MakeThing(panel, "warelights", "Hexagon lights", V(33.4f, 0, 1.4f), 180);
            var exit = Group("Vault doorway", V(WareIn, 0, 0.1f)); var eb = exit.AddComponent<BoxCollider>(); eb.center = V(0, 1.2f, 0); eb.size = V(2, 2.4f, 0.4f);
            Exit = MakeThing(exit, "exit", "Back to the vault", V(WareIn, 0, 1.4f), 180);

            // ----- Every place a car can stand -----
            for (int i = 0; i < WareLayout.Count; i++)
            {
                var d = WareLayout[i]; var s = new WareSpot { Name = d.Name, Icon = d.Icon, Section = d.Section, Level = d.Level, At = d.At, Yaw = d.Yaw, Pitch = d.Pitch, Way = d.Way };
                if (d.Section == 2) s.Holder = turning[i];
                if (d.Level == 1) s.Holder = decks[i - (WareLayout.Count - 6)];
                s.Mark = Group("Spot " + (i + 1), d.At); if (d.Pitch != 0) s.Mark.transform.rotation = Quaternion.Euler(d.Pitch, d.Yaw, 0); if (s.Holder != null) s.Mark.transform.SetParent(s.Holder, true);
                var mk = new Kit(); FlatRing(mk, hexGlow, V(0, 0.012f, 0), 0.62f, 0.06f, 6); mk.Box(hexGlow, V(0, 0.016f, 0), V(0.42f, 0.008f, 0.07f)); mk.Box(hexGlow, V(0, 0.017f, 0), V(0.07f, 0.008f, 0.42f)); mk.Build(s.Mark.transform, "Empty", false, true);
                var box = s.Mark.AddComponent<BoxCollider>(); box.center = V(0, 0.5f, 0); box.size = V(2, 1.0f, 4.2f);
                var fwd = Quaternion.Euler(0, d.Yaw, 0) * Vector3.forward; var stand = d.At + fwd * (d.Section == 2 ? 3.8f : 3.2f); stand.y = 0;
                s.Thing = MakeThing(s.Mark, "ware" + (i + 1), d.Name, stand, d.Yaw + 180);
                if (d.Level == 0) { if (d.Section == 2) Block(d.At, 0, V(5.4f, 1, 5.4f)); else if (d.Section == 1 && d.At.y < 0.1f) SquaresUnder(d, s.Floor); else Block(d.At, d.Yaw, V(2.0f, 1, 4.4f)); }
                WareSpots.Add(s);
                if (i % 6 == 5) yield return null;
            }
            // The rock it's dug out of, seen from above: behind it and to its left (the vault is in front, the tunnel beside that).
            var rock = new Kit(); var earth = Shapes.Mat(Shapes.Hex("#2A2420"), 0.05f); const float Far = 30;
            rock.Box(earth, V(W / 2 - Far / 2, 1.6f, D + 0.3f + Far / 2), V(W + 0.6f + Far, 3.2f, Far)); rock.Box(earth, V(-0.3f - Far / 2, 1.6f, D / 2), V(Far, 3.2f, D + 0.4f)); rock.Box(earth, V(W + 0.3f + Far / 2, 1.6f, D / 2 + Far / 2 + 0.3f), V(Far, 3.2f, D + Far));
            rock.Build(root, "Earth", false, true).transform.position = O;
        }

        /// One wall in the room's own space: dark slabs between brushed ribs, a light line at the foot and head.
        Kit WareWall(Transform g, int side, Material slab, Material rib, Material trim, Material black)
        {
            var k = new Kit { Chart = true }; float len = side < 2 ? W : D; const float T = 0.24f;
            Vector3 At(float a, float y, float inset) => side == 0 ? V(a, y, D - inset) : side == 1 ? V(a, y, inset) : side == 2 ? V(inset, y, a) : V(W - inset, y, a);
            Vector3 Size(float a, float y, float t) => side < 2 ? V(a, y, t) : V(t, y, a);
            void Part(Material m, float a0, float a1, float y0, float y1, float inset, float t) { if (a1 > a0 && y1 > y0) k.Box(m, At((a0 + a1) / 2, (y0 + y1) / 2, inset), Size(a1 - a0, y1 - y0, t), 0, 0.5f, true, true); }
            void Run(Material m, float y0, float y1, float inset, float t)      // leaves the doorway open in the front wall
            {
                if (side != 1 || y0 >= WareDoorH) { Part(m, 0, len, y0, y1, inset, t); return; }
                float a = WareIn - WareDoorW / 2, b = WareIn + WareDoorW / 2;
                Part(m, 0, a, y0, y1, inset, t); Part(m, b, len, y0, y1, inset, t); if (y1 > WareDoorH) Part(m, a, b, WareDoorH, y1, inset, t);
            }
            Run(slab, 0, WareH, T / 2, T);
            Run(trim, 0, 0.42f, T + 0.03f, 0.06f); Run(hexGlow, 0.44f, 0.475f, T + 0.03f, 0.03f); Run(hexGlow, 4.72f, 4.77f, T + 0.03f, 0.04f); Run(trim, 4.78f, 5.0f, T + 0.03f, 0.06f);
            for (float a = 1.2f; a < len; a += 2.4f)
            {
                if (side == 1 && Mathf.Abs(a - WareIn) < WareDoorW / 2 + 0.2f) continue;
                Part(rib, a - 0.09f, a + 0.09f, 0.48f, 4.7f, T + 0.05f, 0.1f);
            }
            if (side == 1) foreach (int e in new[] { -1, 1 }) Part(rib, WareIn + e * (WareDoorW / 2 + 0.08f) - 0.08f, WareIn + e * (WareDoorW / 2 + 0.08f) + 0.08f, 0, WareDoorH + 0.12f, 0.1f, 0.5f);
            return k;
        }

        /// A honeycomb of light tubes: every edge drawn once, with a small joint where three meet.
        Kit HexCeiling(Material m, float y, float thick)
        {
            var k = new Kit(); const float R = 1.72f; float dx = R * 1.5f, dz = R * Mathf.Sqrt(3); var seen = new HashSet<Vector2Int>();
            for (int i = -1; i * dx < W + R; i++)
                for (int j = -1; j * dz < D + R; j++)
                {
                    var c = V(i * dx + 0.9f, 0, j * dz + (i & 1) * dz / 2 + 0.6f); if ((i * 7 + j * 5) % 11 == 3) continue;     // a few cells left dark
                    for (int e = 0; e < 6; e++)
                    {
                        float a = e * Mathf.PI / 3, b = a + Mathf.PI / 3; var p = c + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * R; var q = c + V(Mathf.Cos(b), 0, Mathf.Sin(b)) * R; var mid = (p + q) / 2;
                        if (Mathf.Min(p.x, q.x) < 0.3f || Mathf.Max(p.x, q.x) > W - 0.3f || Mathf.Min(p.z, q.z) < 0.3f || Mathf.Max(p.z, q.z) > D - 0.3f) continue;
                        if (!seen.Add(new Vector2Int(Mathf.RoundToInt(mid.x * 10), Mathf.RoundToInt(mid.z * 10)))) continue;
                        k.Box(m, V(mid.x, y, mid.z), V((q - p).magnitude - 0.16f, thick, thick), -Mathf.Atan2(q.z - p.z, q.x - p.x) * Mathf.Rad2Deg, 0.5f, true, true);
                    }
                }
            return k;
        }

        /// A ring lying flat: a hexagon with 6 sides, a circle with many.
        static void FlatRing(Kit k, Material m, Vector3 c, float r, float w, int sides)
        {
            for (int i = 0; i < sides; i++)
            {
                float a = i * 2 * Mathf.PI / sides, b = (i + 1) * 2 * Mathf.PI / sides; var p = V(Mathf.Cos(a), 0, Mathf.Sin(a)) * r; var q = V(Mathf.Cos(b), 0, Mathf.Sin(b)) * r;
                k.Box(m, c + (p + q) / 2, V((q - p).magnitude + w * 0.5f, 0.006f, w), -Mathf.Atan2(q.z - p.z, q.x - p.x) * Mathf.Rad2Deg);
            }
        }

        /// The wedge a show car stands on. Its spot takes height and tilt from these: nose down toward the aisle, so it can roll straight off.
        public const float RampLo = 0.02f, RampHi = 1.0f, RampLong = 5.0f;
        void ShowRamp(Vector3 at, Material body, Material steel, Material glow)
        {
            var k = new Kit(); const float w = 2.5f, l = RampLong, lo = RampLo, hi = RampHi;
            // A wedge, high end at the back, low end toward the aisle (-z).
            Vector3 a = V(-w / 2, hi, l / 2), b = V(w / 2, hi, l / 2), c = V(w / 2, lo, -l / 2), d = V(-w / 2, lo, -l / 2), z = Vector3.zero; Vector3 F(Vector3 v) => V(v.x, 0, v.z);
            k.Face(steel, d, a, b, c, V(1, 1, 0)); k.Face(body, F(d), d, c, F(c), V(1, 1, 0)); k.Face(body, F(b), b, a, F(a), V(1, 1, 0)); k.Face(body, F(a), a, d, F(d), V(1, 1, 0)); k.Face(body, F(c), c, b, F(b), V(1, 1, 0));
            k.Tube(glow, d, a, 0.022f, 8); k.Tube(glow, c, b, 0.022f, 8); k.Tube(glow, d, c, 0.022f, 8); k.Box(glow, V(0, hi - 0.08f, l / 2 + 0.02f), V(w - 0.2f, 0.05f, 0.03f), 0, 0.5f, true, true);
            k.Build(root, "Show ramp", true, true).transform.position = O + at;
        }

        /// A four-post lift with a deck that slides out over the aisle and sets its car down.
        Transform Stacker(Transform parent, Vector3 at, int i, Material post, Material steel, Material yellow, Material red)
        {
            var k = new Kit(); const float w = 2.9f, l = 5.0f, h = 4.1f;
            foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { k.Box(post, V(e * w / 2, h / 2, f * l / 2), V(0.16f, h, 0.16f)); k.Box(steel, V(e * w / 2, 0.02f, f * l / 2), V(0.34f, 0.04f, 0.34f)); k.Box(yellow, V(e * (w / 2 - 0.09f), 0.55f, f * l / 2), V(0.02f, 0.9f, 0.13f)); }
            foreach (int e in new[] { -1, 1 }) { k.Box(post, V(e * w / 2, 2.02f, 0), V(0.12f, 0.2f, l)); k.Box(hexGlow, V(e * w / 2, 1.89f, 0), V(0.05f, 0.03f, l - 0.3f), 0, 0.5f, true, true); }
            k.Box(post, V(0, 2.02f, l / 2), V(w, 0.2f, 0.12f)); k.Box(red, V(-w / 2, 1.3f, -l / 2 - 0.12f), V(0.2f, 0.34f, 0.1f)); k.Box(hexGlow, V(-w / 2, 1.36f, -l / 2 - 0.175f), V(0.05f, 0.05f, 0.01f));
            k.Build(parent, "Stacker", true, true).transform.position = O + at;
            var deck = new GameObject("Deck").transform; deck.SetParent(parent, false); deck.position = O + at + V(0, 2.12f, 0);
            var dk = new Kit(); foreach (int e in new[] { -1, 1 }) { dk.Box(steel, V(e * 0.8f, 0.04f, 0), V(0.62f, 0.08f, 4.7f), 0, 0.5f, true, true); for (int r = 0; r < 9; r++) dk.Box(post, V(e * 0.8f, 0.083f, -2.1f + r * 0.52f), V(0.56f, 0.006f, 0.05f)); }
            foreach (int f in new[] { -1, 1 }) dk.Box(yellow, V(0, 0.02f, f * 2.3f), V(2.66f, 0.1f, 0.14f), 0, 0.5f, true, true);
            dk.Build(deck, "Deck", true, true);
            return deck;
        }

        /// Paint on the floor where the next upgrade goes.
        GameObject Outline(string words, Vector3 at, float w, float d, Material m)
        {
            var g = Group(words + " outline", at); var k = new Kit();
            for (float x = -w / 2; x < w / 2; x += 0.9f) foreach (int e in new[] { -1, 1 }) k.Box(m, V(x + 0.25f, 0.006f, e * d / 2), V(0.5f, 0.006f, 0.08f));
            for (float z = -d / 2; z < d / 2; z += 0.9f) foreach (int e in new[] { -1, 1 }) k.Box(m, V(e * w / 2, 0.006f, z + 0.25f), V(0.08f, 0.006f, 0.5f));
            k.Build(g.transform, "Dashes", false, true);
            var post = new Kit(); post.Box(Shapes.Mat(Shapes.Hex("#23262D"), 0.5f), V(0, 0.55f, 0), V(0.06f, 1.1f, 0.06f)); post.Cyl(Shapes.Mat(Shapes.Hex("#23262D"), 0.5f), V(0, 0, 0), 0.24f, 0.03f, 20); post.Build(g.transform, "Sign post", true, true);
            Town.Sign(O + at + V(0, 1.35f, -0.04f), 180, words, "#23262D", 1.9f, 0.5f, g.transform); Town.Sign(O + at + V(0, 1.35f, 0.04f), 0, words, "#23262D", 1.9f, 0.5f, g.transform);
            var box = g.AddComponent<BoxCollider>(); box.center = V(0, 0.8f, 0); box.size = V(2, 1.7f, 0.8f);
            MakeThing(g, words == "PLATFORMS" ? "wareplan2" : "wareplan4", words == "PLATFORMS" ? "Space for platforms" : "Space for double stacks", at + V(0, 0, -1.3f), 0);
            return g;
        }

        /// Shows what's been bought: the platforms, the stacks, or the paint that marks where they'd go.
        public void ShowWarehouse(int bits)
        {
            for (int i = 1; i < 3; i++) { bool on = (bits & (1 << i)) != 0; if (warePart[i] != null) warePart[i].SetActive(on); if (wareLess[i] != null) wareLess[i].SetActive(!on); }
            foreach (var s in WareSpots) if (s.Section != 1) { bool on = (bits & s.Section) != 0; s.Mark.SetActive(on); s.Thing.enabled = on; }
        }

        public void HexColor(int i)
        {
            var c = Shapes.Hex(HexHues[Mathf.Clamp(i, 0, HexHues.Length - 1)]);
            Shapes.SetColor(hexGlow, c); Shapes.SetColor(hexSoft, c * 0.85f);
            foreach (var l in hexLamps) l.color = Color.Lerp(Color.white, c, i == 0 ? 0.5f : 0.55f);
        }

        public void TurnPlatforms(float dt) { for (int i = 0; i < turning.Count; i++) if (turning[i] != null) turning[i].Rotate(0, (i == 1 ? -9 : 9) * dt, 0); }

        // ---------- The vault's side ----------

        /// Two steel doors in the vault's back wall that slide apart when the warehouse is yours.
        void WareDoors()
        {
            var steel = Surf.Get("brushed", "#6A7079", 1); var dark = Shapes.Mat(Shapes.Hex("#1B1E24"), 0.5f); var yellow = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f); var glow = Shapes.Glow(Shapes.Hex("#E4F4FF"));
            var g = Group("Warehouse doors", V(WareDoorAt, 0, D)); float hw = WareDoorW / 2;
            var k = new Kit(); foreach (int e in new[] { -1, 1 }) { k.Box(dark, V(e * (hw + 0.09f), WareDoorH / 2, -0.03f), V(0.18f, WareDoorH, 0.3f)); k.Box(glow, V(e * (hw + 0.09f), WareDoorH / 2, -0.19f), V(0.04f, WareDoorH - 0.2f, 0.02f)); }
            k.Box(dark, V(0, WareDoorH + 0.1f, -0.03f), V(WareDoorW + 0.36f, 0.2f, 0.3f), 0, 0.5f, true, true);
            // The passage through the rock to the other room.
            foreach (int e in new[] { -1, 1 }) k.Box(dark, V(e * (hw + 0.1f), WareDoorH / 2, 0.55f), V(0.2f, WareDoorH, 0.9f)); k.Box(dark, V(0, WareDoorH + 0.1f, 0.55f), V(WareDoorW + 0.4f, 0.2f, 0.9f), 0, 0.5f, true, true); k.Box(dark, V(0, -0.05f, 0.5f), V(WareDoorW, 0.1f, 1.1f));
            k.Build(g.transform, "Frame", true, true);
            for (int e = -1; e <= 1; e += 2)
            {
                var leaf = new GameObject("Door leaf").transform; leaf.SetParent(g.transform, false); leaf.localPosition = V(e * hw / 2, 0, 0.1f);
                var d = new Kit(); d.Box(steel, V(0, WareDoorH / 2, 0), V(hw, WareDoorH, 0.08f)); for (int r = 0; r < 4; r++) d.Box(dark, V(0, 0.35f + r * 0.58f, -0.045f), V(hw - 0.16f, 0.03f, 0.02f));
                for (int s = 0; s < 5; s++) d.Box(s % 2 == 0 ? yellow : dark, V(-e * (hw / 2 - 0.06f), 0.3f + s * 0.46f, -0.045f), V(0.1f, 0.46f, 0.02f)); d.Build(leaf, "Leaf", true, true);
                if (e < 0) WareDoorLeft = leaf; else WareDoorRight = leaf;
            }
            Town.Sign(P(WareDoorAt, WareDoorH + 0.42f, D - 0.1f), 180, "CAR WAREHOUSE", "#1B1E24", 2.1f, 0.3f, root);
            var box = g.AddComponent<BoxCollider>(); box.center = V(0, 1.2f, -0.05f); box.size = V(WareDoorW, 2.4f, 0.5f);
            VaultWareDoor = MakeThing(g, "waredoor", "Warehouse doors", V(WareDoorAt, 0, D - 1.3f), 0);
        }

        public float WareDoorOpen { get; private set; }
        public void SetWareDoor(float open)
        {
            WareDoorOpen = open; float x = WareDoorW / 4 + Mathf.SmoothStep(0, 1, open) * (WareDoorW / 2 - 0.05f);
            WareDoorLeft.localPosition = V(-x, 0, 0.1f); WareDoorRight.localPosition = V(x, 0, 0.1f);
        }
    }
}
