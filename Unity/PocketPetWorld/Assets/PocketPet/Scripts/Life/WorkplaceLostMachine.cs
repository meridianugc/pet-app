using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Level 2, the Lost Machine: the automatic bag system that never worked, left where it stopped. A dark
    /// hall 14 meters high with a cart track winding through dead sorters, arms and hills of old luggage.
    /// Throw the main switch and it wakes up a piece at a time; then a cart will take you all the way round.
    public partial class Workplace
    {
        static readonly Vector3[] RailPoints =
        {
            // Out of the station and up the lift hill along the east wall.
            new Vector3(20, 0.42f, 45), new Vector3(27, 0.42f, 45), new Vector3(34, 0.42f, 45), new Vector3(41, 0.42f, 45), new Vector3(48, 0.42f, 45), new Vector3(56, 0.7f, 44.6f), new Vector3(63, 1.6f, 42.5f), new Vector3(68, 3.2f, 38),
            new Vector3(70.6f, 5, 31.5f), new Vector3(71, 6.9f, 24.5f), new Vector3(71, 8.8f, 17.5f), new Vector3(70, 10.4f, 10.5f), new Vector3(65, 11.4f, 5.6f), new Vector3(57.5f, 11.4f, 4.4f),
            // The drop, a hill, and round the west side by the hill of suitcases.
            new Vector3(50, 9.6f, 5), new Vector3(43.5f, 6, 7), new Vector3(38, 3.4f, 11), new Vector3(34.5f, 2.9f, 17), new Vector3(33, 4.4f, 23.5f), new Vector3(31.5f, 6.8f, 29.5f), new Vector3(28, 8.2f, 34.5f), new Vector3(21.5f, 8.2f, 37), new Vector3(14.5f, 7, 35.5f),
            new Vector3(9.5f, 5.6f, 30.5f), new Vector3(8, 4.1f, 24), new Vector3(8.6f, 2.9f, 17), new Vector3(11.5f, 2.3f, 10.5f), new Vector3(17.5f, 2.2f, 6.5f), new Vector3(25, 2.6f, 4.6f), new Vector3(33, 2.9f, 3.4f), new Vector3(41, 3, 3.2f), new Vector3(49, 3.2f, 4),
            // Twice round the big sorter, and home the long way.
            new Vector3(56.5f, 4, 7.4f), new Vector3(61.5f, 5.2f, 13), new Vector3(62.5f, 6.2f, 20), new Vector3(59.5f, 6.8f, 26.5f), new Vector3(53, 6.8f, 30), new Vector3(46, 6.2f, 28.5f), new Vector3(42.5f, 5.4f, 23), new Vector3(43.5f, 4.6f, 17), new Vector3(49, 4, 13.6f), new Vector3(55, 3.5f, 16),
            new Vector3(57.6f, 3.2f, 22), new Vector3(56.6f, 3.1f, 29), new Vector3(53, 3.2f, 35), new Vector3(46.5f, 3.3f, 38.4f), new Vector3(39, 3.2f, 38), new Vector3(31, 2.9f, 36.6f), new Vector3(23.5f, 2.3f, 34.6f), new Vector3(16, 1.6f, 33.2f), new Vector3(9, 1, 34), new Vector3(5, 0.6f, 37.6f), new Vector3(5, 0.42f, 41.8f), new Vector3(8.4f, 0.42f, 44.6f), new Vector3(14, 0.42f, 45),
        };
        public RailCurve Rails { get; private set; }
        /// The carts: the first one is yours, the rest carry bags.
        public Transform[] RideCarts { get; private set; }
        public Vector3 RideGate => P(33, 0, 47.4f);
        /// Where the stone lift from the statue comes in, and its door.
        public Vector3 PlateSpot => UnderLevel == 7 ? P(TankSpotX, 0, TankSpotZ) : P(60, 0, 53.7f);
        public Transform PlateSlab { get; private set; }
        /// The lost suitcases you can open: their lids, in order.
        public readonly List<Transform> Lids = new List<Transform>();
        public static readonly (float x, float z, float yaw)[] LostBags = { (15.5f, 49.5f, 20), (50.5f, 48.6f, 160), (25.5f, 27.5f, 75), (13.6f, 21, 210), (38.8f, 25, 300), (51, 18, 10), (66, 13.5f, 250), (28.5f, 10, 130) };

        readonly List<(Light light, float power, float at)> lostLights = new List<(Light, float, float)>();
        readonly List<(Material m, Color on, Color off, float at)> lostGlow = new List<(Material, Color, Color, float)>();
        Transform breaker;

        /// How awake the machine is, 0 to 1. Things come on one after another on the way up.
        public void Wake(float t)
        {
            if (Works != null) Works.Power = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.35f, 1, t));
            foreach (var (l, p, at) in lostLights) { float on = Mathf.InverseLerp(at, at + 0.06f, t); if (on > 0 && on < 1) on *= Mathf.PerlinNoise(t * 90, at * 7) > 0.4f ? 1 : 0.2f; l.enabled = on > 0.01f; l.intensity = p * on; }
            foreach (var (m, on, off, at) in lostGlow) Shapes.SetColor(m, Color.Lerp(off, on, Mathf.InverseLerp(at, at + 0.04f, t)));
            if (breaker != null) breaker.localRotation = Quaternion.Euler(Mathf.Lerp(-58, 58, Mathf.Clamp01(t * 14)), 0, 0);
        }

        /// A light of its own that starts dark and comes on part way through waking.
        Material Bulb(string on, float at)
        {
            var c = Shapes.Hex(on); var off = Color.Lerp(c, Color.black, 0.86f); var m = new Material(Shapes.Glow(c)) { name = "Bulb" }; Shapes.SetColor(m, off); lostGlow.Add((m, c, off, at)); return m;
        }

        /// Shapes made by hand that go when the level goes.
        readonly List<Mesh> spareMeshes = new List<Mesh>();
        void OnDestroy() { foreach (var g in lostGlow) Destroy(g.m); foreach (var m in spareMeshes) Destroy(m); }

        Rect LostRoom(float x, float z)
        {
            Rect R(float x0, float z0, float x1, float z1) => Rect.MinMaxRect(O.x + x0, O.z + z0, O.x + x1, O.z + z1);
            if (z > 54.9f && x < 50) return R(38.8f, 54.9f, 41.2f, 57.2f);
            if (z > 52 && x < 50) return R(36, 49, 44, 55);
            if (z > 52.2f) return R(58.4f, 52.1f, 61.6f, 55.3f);
            return R(0, 0, LostW, 52);
        }

        IEnumerator LostMachineSteps()
        {
            entryAt = P(40, 0, 53); centerAt = P(40, 0, 30);
            Motion = root.gameObject.AddComponent<HallMoves>(); Motion.Set(this);
            Works = root.gameObject.AddComponent<UnderMoves>(); Works.Set(this); Works.Power = 0;
            var path = new Vector3[RailPoints.Length]; for (int i = 0; i < path.Length; i++) path[i] = O + RailPoints[i];
            Rails = new RailCurve(path, P(33, 0.42f, 45), 5, 50, 1);
            yield return null;
            var floor = Surf.Get("concrete", "#4B4D4F", 0.5f); var wall = Surf.Get("concrete", "#5A5B58", 0.4f); var beam = Surf.Get("brushed", "#3F454C", 1); var rust = Surf.Get("brushed", "#7A4B31", 1); var dark = Shapes.Mat(Shapes.Hex("#17191C"), 0.4f); var deck = Surf.Get("corrugated", "#3A3E44", 1);
            var orange = Shapes.Mat(Shapes.Hex("#C8641F"), 0.4f); var cream = Shapes.Mat(Shapes.Hex("#CFC7AF"), 0.35f); var teal = Shapes.Mat(Shapes.Hex("#2E6F73"), 0.45f); var steel = Shapes.Mat(Shapes.Hex("#8A9098"), 0.65f); var yellow = Shapes.Mat(Shapes.Hex("#D9A925"), 0.35f);
            Look.Ground(root, new Rect(O.x, O.z, LostW, 56), 0, floor, "Floor");
            yield return null;

            // ----- The hall: raw concrete, buttresses, roof trusses lost in the dark.
            var k = new Kit();
            k.Box(wall, P(40, LostH / 2, -0.15f), V(LostW, LostH, 0.3f), 0, 0.5f); foreach (var x in new[] { -0.15f, LostW + 0.15f }) k.Box(wall, P(x, LostH / 2, 26), V(0.3f, LostH, 52.6f), 0, 0.5f);
            foreach (var (x0, x1) in new[] { (0f, 36f), (44f, 59.4f), (60.6f, 80f) }) k.Box(wall, P((x0 + x1) / 2, LostH / 2, 52.15f), V(x1 - x0, LostH, 0.3f), 0, 0.5f);
            k.Box(wall, P(40, 3.6f + (LostH - 3.6f) / 2, 52.15f), V(8, LostH - 3.6f, 0.3f), 0, 0.5f, true, true); k.Box(wall, P(60, 3 + (LostH - 3) / 2, 52.15f), V(1.2f, LostH - 3, 0.3f), 0, 0.5f, true, true);
            k.Box(deck, P(40, LostH + 0.1f, 26), V(LostW + 0.6f, 0.2f, 52.6f), 0, 0.5f, true, true);
            for (float z = 6; z < 52; z += 10) { k.Box(beam, P(40, LostH - 0.35f, z), V(LostW, 0.4f, 0.3f), 0, 0.5f, true, true); k.Box(beam, P(40, LostH - 2.1f, z), V(LostW, 0.25f, 0.25f), 0, 0.5f, true, true); for (int i = 0; i < 20; i++) k.Tube(beam, P(i * 4, i % 2 == 0 ? LostH - 0.4f : LostH - 2.1f, z), P(i * 4 + 4, i % 2 == 0 ? LostH - 2.1f : LostH - 0.4f, z), 0.07f, 6, false); }
            yield return null;
            for (float x = 8; x < LostW; x += 16) k.Block(wall, P(x, 0, 0.35f), V(1.2f, LostH, 0.8f), 0, 0.5f); for (float z = 10; z < 50; z += 13) foreach (var x in new[] { 0.35f, LostW - 0.35f }) k.Block(wall, P(x, 0, z), V(0.8f, LostH, 1.2f), 0, 0.5f);
            for (int i = 0; i < 3; i++) { k.Tube(i == 1 ? rust : teal, P(0, 9.4f + i * 0.5f, 51.4f), P(LostW, 9.4f + i * 0.5f, 51.4f), 0.18f - i * 0.03f, 10, false); k.Tube(rust, P(1.2f + i * 0.4f, 0, 51.5f), P(1.2f + i * 0.4f, LostH, 51.5f), 0.12f, 10, false); }
            WallX(52, 0, 80, 36, 37, 38, 39, 40, 41, 42, 43); for (int x = 0; x < 80; x++) if (x < 36 || x > 43) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, 52.5f)));
            WallZ(36, 52, 56); WallZ(44, 52, 56);
            var hallBuild = k.BuildSteps(root, "Hall", true, true); while (hallBuild.MoveNext()) yield return null;

            // ----- The track, on posts, with a crossing you can walk over by the station.
            k = new Kit(); var tie = Shapes.Mat(Shapes.Hex("#33383E"), 0.4f); Vector3 a0 = default, f0 = default, u0 = default; float s0 = 0; bool first = true; int n = 0;
            foreach (var (s, p, f, u) in Rails.Every(1f))
            {
                var side = Vector3.Cross(u, f).normalized;
                if (!first) Rail(k, a0, f0, u0, p, f, u, orange, steel);
                k.Box(tie, p - u * 0.12f, V(1.1f, 0.08f, 0.18f), Quaternion.LookRotation(f, u), Vector2.one * 0.5f, true, true);
                float y = p.y - O.y;
                for (float e = -0.5f; e <= 0.51f; e += 0.25f) { var c = p + side * e; if (y < 2.2f && !(c.x - O.x > 44 && c.x - O.x < 47)) Grid.Block(HouseGrid.ToCell(c)); }
                if (n % 6 == 0 && y > 0.8f && !Rails.TrackBelow(p, s, 1.8f)) Post(k, p, side, u, beam, orange, y);
                (a0, f0, u0, s0, first) = (p, f, u, s, false); if (++n % 40 == 0) yield return null;
            }
            Rails.Pose(0, out var p1, out var f1, out var u1); Rail(k, a0, f0, u0, p1, f1, u1, orange, steel); _ = s0;
            k.Box(Surf.Get("planks", "#6B5B47", 1), P(45.5f, 0.3f, 45), V(3, 0.06f, 3.6f), 0, 0.5f, true, true); foreach (var z in new[] { 42.9f, 47.1f }) k.Box(Surf.Get("planks", "#6B5B47", 1), P(45.5f, 0.15f, z), V(3, 0.05f, 0.75f), Quaternion.Euler(z > 45 ? 22 : -22, 0, 0), Vector2.one * 0.5f, true, true);
            for (int i = 0; i < 10; i++) foreach (var x in new[] { 43.9f, 47.1f }) k.Box(i % 2 == 0 ? yellow : dark, P(x, 0.34f, 43.4f + i * 0.35f), V(0.14f, 0.05f, 0.35f), 0, 0.5f);
            var track = k.BuildSteps(root, "Track", true, true); while (track.MoveNext()) yield return null;

            // ----- The station: a platform with a rail, a gate, a sign that's been dark for thirty years.
            k = new Kit(); var plat = Surf.Get("slabs", "#6F6B62", 1);
            for (int i = 0; i < 28; i++) k.Box(i % 2 == 0 ? yellow : dark, P(24.25f + i * 0.5f, 0.012f, 46.4f), V(0.5f, 0.012f, 0.3f), 0, 0.5f); k.Box(plat, P(31, 0.006f, 48.2f), V(14, 0.01f, 3.4f), 0, 0.5f);
            foreach (var (x0, x1) in new[] { (24f, 32.2f), (33.8f, 38f) }) { foreach (var y in new[] { 0.55f, 1.0f }) k.Tube(orange, P(x0, y, 46.3f), P(x1, y, 46.3f), 0.03f, 8); for (float x = x0; x <= x1 + 0.01f; x += (x1 - x0) / 4) k.Tube(orange, P(x, 0, 46.3f), P(x, 1.0f, 46.3f), 0.035f, 8); }
            for (int x = 24; x < 38; x++) if (x != 32 && x != 33) Grid.SetWall(new Vector2Int((int)O.x + x, (int)O.z + 45), new Vector2Int((int)O.x + x, (int)O.z + 46), true);
            foreach (var x in new[] { 26f, 36f }) { k.Block(beam, P(x, 0, 49.6f), V(0.24f, 4.4f, 0.24f), 0, 0.5f); Grid.Block(HouseGrid.ToCell(P(x, 0, 49.6f))); k.Box(beam, P(x, 4.3f, 47.6f), V(0.2f, 0.2f, 4.2f), 0, 0.5f, true, true); }
            var bulb = Bulb("#FFC24A", 0.3f); k.Box(dark, P(31, 4.1f, 45.7f), V(9.4f, 1.3f, 0.2f), 0, 0.5f, true, true); for (int i = 0; i < 24; i++) { k.Box(bulb, P(26.5f + i * 0.39f, 4.68f, 45.83f), V(0.1f, 0.1f, 0.05f), 0, 0.5f, true, true); k.Box(bulb, P(26.5f + i * 0.39f, 3.52f, 45.83f), V(0.1f, 0.1f, 0.05f), 0, 0.5f, true, true); }
            Sign(P(31, 4.1f, 45.84f), 0, "BAGGAGE OF THE FUTURE", "#2E6F73", 8.8f, 0.8f);
            var gate = Group("Cart ride", V(33, 0.6f, 45)); var gb = gate.AddComponent<BoxCollider>(); gb.center = V(0, 0.4f, 0); gb.size = V(2.6f, 1.2f, 1.6f);
            Station(gate, "ride", "Bag cart", V(33, 0, 47.4f), 180);
            yield return null;
            RideCarts = new Transform[4];
            for (int i = 0; i < 4; i++) { RideCarts[i] = RailCart(i); yield return null; }
            PlaceCarts(0);

            // ----- The control desk and the main switch, right where you come in.
            k.Block(cream, P(50, 0, 50.9f), V(5, 0.95f, 1.0f), 0, 0.5f); k.Box(teal, P(50, 1.08f, 51.0f), V(5, 0.3f, 0.7f), Quaternion.Euler(-24, 0, 0), Vector2.one * 0.5f, true, true); k.Block(cream, P(50, 1.1f, 51.6f), V(5, 1.4f, 0.5f), 0, 0.5f); Block(V(50, 0, 51.1f), 0, V(5, 2, 1.2f));
            var led = Bulb("#6FE3A1", 0.12f); var ledR = Shapes.Glow(Shapes.Hex("#A32A1E")); for (int i = 0; i < 26; i++) k.Box(i % 7 == 3 ? ledR : led, P(47.8f + i % 13 * 0.36f, 1.1f + i / 13 * 0.13f, 50.72f + i / 13 * 0.05f), V(0.07f, 0.05f, 0.05f), 0, 0.5f, true, true);
            for (int i = 0; i < 4; i++) { k.Box(dark, P(48.3f + i * 1.15f, 1.98f, 51.33f), V(0.95f, 0.72f, 0.06f), 0, 0.5f); k.Box(Bulb("#1F8F6A", 0.1f + i * 0.04f), P(48.3f + i * 1.15f, 1.98f, 51.29f), V(0.82f, 0.6f, 0.02f), 0, 0.5f); }
            k.Box(Surf.Get("brushed", "#6A6F75", 1), P(46, 1.5f, 51.9f), V(1.0f, 1.5f, 0.24f), 0, 0.5f, true, true); k.Box(yellow, P(46, 2.1f, 51.77f), V(0.8f, 0.14f, 0.02f), 0, 0.5f); k.Box(dark, P(46, 1.45f, 51.77f), V(0.24f, 0.8f, 0.03f), 0, 0.5f); k.Tube(rust, P(46, 2.2f, 51.9f), P(46, 9.2f, 51.9f), 0.07f, 8, false);
            k.Box(Shapes.Glow(Shapes.Hex("#E5482E")), P(46.36f, 1.95f, 51.77f), V(0.08f, 0.08f, 0.03f), 0, 0.5f);
            breaker = new GameObject("Lever").transform; breaker.SetParent(root, false); breaker.position = P(46, 1.45f, 51.75f); var lk = new Kit(); foreach (var x in new[] { -0.1f, 0.1f }) lk.Tube(steel, V(x, 0, 0), V(x, 0, -0.46f), 0.02f, 8); lk.Tube(Shapes.Mat(Shapes.Hex("#B3261E"), 0.5f), V(-0.17f, 0, -0.48f), V(0.17f, 0, -0.48f), 0.04f, 12); var lever = lk.Build(breaker, "Handle", false); lever.transform.localPosition = Vector3.zero;
            var bg = Group("Main switch", V(46, 0, 51.8f)); var bb = bg.AddComponent<BoxCollider>(); bb.center = V(0, 1.45f, 0); bb.size = V(1.1f, 1.7f, 0.5f); Station(bg, "breaker", "Main switch", V(46, 0, 50.7f), 0);
            yield return null;
            var bits = k.BuildSteps(root, "Station", true, true); while (bits.MoveNext()) yield return null;

            // ----- The machine itself.
            k = new Kit(); VentMouth(k, V(0, 0, LostVentZ), 90, Shapes.Mat(Shapes.Hex("#8A9098"), 0.65f)); Station(BoxAt("Loose vent", V(0.3f, 0.6f, LostVentZ), V(0.7f, 1.3f, 1.4f)), "vent", "A loose vent", V(1.5f, 0, LostVentZ), 270); HidePhoto(2, V(54.4f, 1.5f, 51.97f), 180, V(54.4f, 0, 51.0f), 0);
            BigSorter(k, 51, 22, cream, teal, dark, steel, rust); yield return null;
            var more = LostParts(k, cream, teal, dark, steel, rust, beam, yellow); while (more.MoveNext()) yield return null;
            var machine = k.BuildSteps(root, "Machine", true, true); while (machine.MoveNext()) yield return null;

            // ----- Hills of luggage nobody came back for, and eight bags still worth opening.
            k = new Kit(); BagHill(k, 20.5f, 20, 4.6f, 3.4f, 3); yield return null; BagHill(k, 73.5f, 44, 4.2f, 3.0f, 9); yield return null; BagHill(k, 63.5f, 36.5f, 2.4f, 1.6f, 21); yield return null; BagHill(k, 5, 5, 3.4f, 2.4f, 33); yield return null; BagHill(k, 38, 17.5f, 1.7f, 1.1f, 40);
            var hills = k.BuildSteps(root, "Luggage", true, true); while (hills.MoveNext()) yield return null;
            for (int i = 0; i < LostBags.Length; i++) { LostBag(i); yield return null; }

            // ----- The elevator, and the round stone room behind the wall.
            k = new Kit(); LevelLift(k, 40, 55, "2", "#7A4B31"); var lob = Look.Paint("#8C887C"); foreach (var x in new[] { 35.97f, 44.03f }) k.Box(lob, P(x, 1.8f, 53.5f), V(0.1f, 3.6f, 3), 0, 0.5f); foreach (var x in new[] { 36.9f, 43.1f }) k.Box(lob, P(x, 1.8f, 55.05f), V(1.9f, 3.6f, 0.1f), 0, 0.5f); k.Box(lob, P(40, 3.25f, 55.05f), V(8, 0.7f, 0.1f), 0, 0.5f, true, true); k.Box(lob, P(40, 3.65f, 53.5f), V(8.2f, 0.1f, 3.2f), 0, 0.5f, true, true);
            WallX(55, 36, 39); WallX(55, 41, 44);
            Lizard(k, Shapes.Mat(Shapes.Hex("#49B36B"), 0.2f), P(43.95f, 1.8f, 53.5f), Quaternion.Euler(0, 90, 10), 1.3f); Lizard(k, Shapes.Mat(Shapes.Hex("#3C8F58"), 0.2f), P(30, 6, 51.97f), Quaternion.Euler(0, 0, 16), 5);
            yield return null;
            PlateWall(k, PlateSpot, 3, true, 180); Plate(k, PlateSpot); k.Disc(wall, PlateSpot + Vector3.up * 3, PlateR + 0.1f, 24); foreach (var s in new[] { -0.7f, 0.7f }) k.Box(Surf.Get("ashlar", "#8C8172", 0.9f), P(60 + s, 1.5f, 52.05f), V(0.3f, 3, 0.7f), 0, 0.5f); k.Box(Surf.Get("ashlar", "#8C8172", 0.9f), P(60, 2.9f, 52.05f), V(1.7f, 0.4f, 0.7f), 0, 0.5f, true, true);
            PlateSlab = PlateDoor(root, 180).transform; PlateSlab.position = PlateSpot;
            var pg = Group("Stone room", V(60, 0, 52)); var pb = pg.AddComponent<BoxCollider>(); pb.center = V(0, 1.4f, 0); pb.size = V(1.4f, 2.8f, 0.6f); Station(pg, "plate", "Stone door", V(60, 0, 50.9f), 0);
            yield return null;
            var last = k.BuildSteps(root, "Lobby", true, true); while (last.MoveNext()) yield return null;

            // ----- Light: a couple of red lamps that never went out, and the rest asleep.
            UnderLamp(40, 3.1f, 53.4f, "#FFDDB0", 8, 1.4f); UnderLamp(46, 3.4f, 50.2f, "#FF5A3C", 9, 1.3f); UnderLamp(60, 2.5f, 53.6f, "#6F9CFF", 4, 1.2f); UnderLamp(16, 4, 26, "#FF4A30", 14, 0.8f); UnderLamp(64, 5, 8, "#FF4A30", 14, 0.7f);
            foreach (var (x, y, z, hex, range, power, at) in new[] { (31f, 5.2f, 47f, "#FFD694", 18f, 9f, 0.28f), (51f, 11.5f, 22f, "#BFE4FF", 26f, 17f, 0.4f), (20f, 11f, 22f, "#FFC98A", 26f, 16f, 0.52f), (68f, 11.5f, 24f, "#BFE4FF", 24f, 16f, 0.62f), (38f, 11f, 6f, "#FFC98A", 24f, 15f, 0.72f), (12f, 8f, 42f, "#A8F0D0", 20f, 11f, 0.82f) }) { var l = UnderLamp(x, y, z, hex, range, 0); l.enabled = false; lostLights.Add((l, power, at)); }
        }

        void Rail(Kit k, Vector3 a, Vector3 fa, Vector3 ua, Vector3 b, Vector3 fb, Vector3 ub, Material spine, Material rail)
        {
            var sa = Vector3.Cross(ua, fa).normalized; var sb = Vector3.Cross(ub, fb).normalized;
            foreach (var e in new[] { -0.48f, 0.48f }) k.Tube(rail, a + sa * e, b + sb * e, 0.045f, 6, false);
            k.Tube(spine, a - ua * 0.26f, b - ub * 0.26f, 0.13f, 8, false);
        }

        void Post(Kit k, Vector3 p, Vector3 side, Vector3 up, Material beam, Material paint, float y)
        {
            var foot = new Vector3(p.x, O.y, p.z); k.Tube(beam, foot, p - up * 0.3f, 0.13f, 10, false); k.Cyl(paint, foot, 0.34f, 0.12f, 12); Grid.Block(HouseGrid.ToCell(foot));
            foreach (var e in new[] { -0.45f, 0.45f }) k.Tube(beam, p + side * e - up * 0.12f, p - up * Mathf.Min(1.1f, y * 0.4f), 0.05f, 6, false);
        }

        /// A tub on the rails, just big enough for one very large suitcase. Yours is empty.
        Transform RailCart(int n)
        {
            var t = new GameObject("Rail cart " + n).transform; t.SetParent(root, false); var k = new Kit(); var tub = Shapes.Mat(Shapes.Hex(n == 0 ? "#D9A925" : "#C8641F"), 0.45f); var dark = Shapes.Mat(Shapes.Hex("#1B1E22"), 0.4f); var steel = Shapes.Mat(Shapes.Hex("#9BA1A9"), 0.7f);
            k.Box(dark, V(0, 0.12f, 0), V(0.9f, 0.12f, 1.7f), 0, 0.5f, true, true); k.Box(tub, V(0, 0.24f, 0), V(1.06f, 0.1f, 1.8f), 0, 0.5f, true, true);
            foreach (var s in new[] { -1, 1 }) { k.Box(tub, V(s * 0.53f, 0.48f, 0), V(0.07f, 0.5f, 1.8f), Quaternion.Euler(0, 0, -s * 9), Vector2.one * 0.5f, true, true); k.Tube(steel, V(s * 0.58f, 0.74f, -0.88f), V(s * 0.58f, 0.74f, 0.88f), 0.03f, 8); foreach (var z in new[] { -0.6f, 0.6f }) { k.Tube(dark, V(s * 0.42f, 0.06f, z), V(s * 0.54f, 0.06f, z), 0.13f, 14); k.Tube(steel, V(s * 0.54f, 0.06f, z), V(s * 0.555f, 0.06f, z), 0.06f, 10); } }
            foreach (var s in new[] { -1, 1 }) k.Box(tub, V(0, s > 0 ? 0.44f : 0.56f, s * 0.9f), V(1.08f, s > 0 ? 0.42f : 0.66f, 0.07f), Quaternion.Euler(s * 9, 0, 0), Vector2.one * 0.5f, true, true);
            if (n == 0) { k.Tube(steel, V(-0.5f, 0.86f, 0.42f), V(0.5f, 0.86f, 0.42f), 0.028f, 10); foreach (var s in new[] { -0.5f, 0.5f }) k.Tube(steel, V(s, 0.5f, 0.5f), V(s, 0.86f, 0.42f), 0.025f, 8); foreach (var s in new[] { -0.3f, 0.3f }) { k.Tube(dark, V(s, 0.45f, 0.93f), V(s, 0.45f, 1.0f), 0.1f, 12); k.Tube(Shapes.Glow(Shapes.Hex("#FFF1C4")), V(s, 0.45f, 1.0f), V(s, 0.45f, 1.012f), 0.08f, 12); } k.Box(Surf.Get("leather", "#3A2A22", 1), V(0, 0.34f, -0.35f), V(0.8f, 0.12f, 0.8f), 0, 0.5f, true, true); }
            else for (int i = 0; i < 3; i++) Luggage.Lay(k, Luggage.Pick(n * 7 + i * 5, false), n * 4 + i, V(0, 0.3f + i / 2 * 0.28f, (i % 2 - 0.5f) * 0.8f), 88 + i * 7);
            var g = k.Build(t, "Tub", true); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; return t;
        }

        /// The carts, s meters round from the station.
        public void PlaceCarts(float s)
        {
            for (int i = 0; i < RideCarts.Length; i++) { Rails.Pose(s - i * 2.15f, out var p, out var f, out var u); RideCarts[i].SetPositionAndRotation(p + u * 0.1f, Quaternion.LookRotation(f, u)); }
        }

        /// The great drum everything was meant to pass through: tiers of tilted trays round a column, scanners, ladders.
        void BigSorter(Kit k, float x, float z, Material cream, Material teal, Material dark, Material steel, Material rust)
        {
            k.Cyl(cream, P(x, 0, z), 2.6f, 1.2f, 28); k.Cyl(teal, P(x, 1.2f, z), 1.5f, 9.6f, 24); k.Cyl(dark, P(x, 10.8f, z), 2.1f, 0.5f, 24); k.Cyl(steel, P(x, 11.3f, z), 0.7f, 2.7f, 16);
            for (int i = 0; i < 18; i++) { float a = i * Mathf.PI / 9; k.Box(rust, P(x + Mathf.Cos(a) * 2.62f, 0.6f, z + Mathf.Sin(a) * 2.62f), V(0.08f, 1.1f, 0.14f), -a * Mathf.Rad2Deg, 0.5f); }
            foreach (var y in new[] { 1.5f, 3.6f, 5.7f, 7.8f, 9.9f }) { k.Ring(rust, P(x, y, z), 1.56f, 0.18f, 24); k.Ring(Bulb("#5FD0FF", 0.38f + y * 0.012f), P(x, y + 0.22f, z), 1.53f, 0.07f, 24); }
            for (int gx = -3; gx < 3; gx++) for (int gz = -3; gz < 3; gz++) if (new Vector2(gx + 0.5f, gz + 0.5f).magnitude < 3.1f) Grid.Block(HouseGrid.ToCell(P(x + gx + 0.5f, 0, z + gz + 0.5f)));
            // Three rings of trays that turn, each the other way from the last.
            for (int r = 0; r < 3; r++)
            {
                var t = new GameObject("Trays " + r).transform; t.SetParent(root, false); t.position = P(x, 2.6f + r * 2.9f, z); var q = new Kit(); int m = 10;
                for (int i = 0; i < m; i++)
                {
                    float a = i * 360f / m; var rot = Quaternion.Euler(0, a, 0); q.Box(steel, rot * V(0, 0, 2.0f), V(0.1f, 0.1f, 1.1f), a, 0.5f, true, true); q.Box(r == 1 ? teal : cream, rot * V(0, 0.1f, 2.9f), V(0.95f, 0.06f, 0.95f), rot * Quaternion.Euler(14, 0, 0), Vector2.one * 0.5f, true, true); q.Box(dark, rot * V(0, 0.0f, 3.38f), V(0.95f, 0.18f, 0.05f), a, 0.5f, true, true);
                    if ((i * 7 + r) % 3 != 0) Luggage.Lay(q, Luggage.Pick(i * 5 + r, false), i + r * 4, rot * V(0, 0.16f, 2.85f), a + 80 + i * 9);
                }
                q.Ring(steel, Vector3.zero, 1.62f, 0.22f, 24); var g = q.Build(t, "Tier", false); g.transform.localPosition = Vector3.zero; Works.Turn(t, Vector3.up, r % 2 == 0 ? 22 : -17);
            }
            foreach (var s in new[] { -0.22f, 0.22f }) k.Tube(steel, P(x + s, 0, z - 2.75f), P(x + s, 10.8f, z - 1.75f), 0.03f, 6, false); for (int i = 1; i < 28; i++) k.Tube(steel, P(x - 0.22f, i * 0.385f, z - 2.75f + i * 0.0357f), P(x + 0.22f, i * 0.385f, z - 2.75f + i * 0.0357f), 0.016f, 5, false);
        }

        IEnumerator LostParts(Kit k, Material cream, Material teal, Material dark, Material steel, Material rust, Material beam, Material yellow)
        {
            // Arms on the floor, each still holding the last thing it was asked to move.
            int n = 0;
            foreach (var (x, z, yaw) in new[] { (28f, 21f, 120f), (43.5f, 34f, 200f), (66.5f, 28f, 270f), (24f, 41f, 30f), (18.5f, 11.5f, 60f) })
            {
                k.Cyl(yellow, P(x, 0, z), 0.75f, 0.35f, 18); k.Cyl(dark, P(x, 0.35f, z), 0.5f, 0.3f, 16); Block(V(x, 0, z), 0, V(1.4f, 1, 1.4f));
                var turn = new GameObject("Arm " + n).transform; turn.SetParent(root, false); turn.SetPositionAndRotation(P(x, 0.65f, z), Quaternion.Euler(0, yaw, 0)); var q = new Kit(); var elbow = V(0, 2.1f, 0.7f); var wrist = V(0, 2.3f + n % 2 * 0.5f, 2.5f);
                q.Cyl(yellow, Vector3.zero, 0.42f, 0.55f, 16); q.Tube(dark, V(-0.4f, 0.55f, 0), V(0.4f, 0.55f, 0), 0.26f, 14); q.Tube(yellow, V(0, 0.55f, 0), elbow, 0.19f, 12, true, 0.14f); q.Tube(dark, elbow - V(0.26f, 0, 0), elbow + V(0.26f, 0, 0), 0.2f, 14); q.Tube(yellow, elbow, wrist, 0.14f, 12, true, 0.09f); q.Tube(steel, elbow + V(0.17f, 0.12f, 0), wrist + V(0.1f, 0.1f, 0), 0.03f, 6);
                q.Tube(dark, wrist, wrist - V(0, 0.4f, 0), 0.08f, 10); foreach (var s in new[] { -0.24f, 0.24f }) { q.Tube(steel, wrist - V(0, 0.4f, 0), wrist + V(s, -0.5f, 0), 0.035f, 6); q.Box(steel, wrist + V(s, -0.72f, 0), V(0.04f, 0.46f, 0.24f), 0, 0.5f, true, true); } Luggage.Lay(q, Luggage.Kind.Shell, n * 3 + 1, wrist + V(0, -0.98f, 0), 0);
                var g = q.Build(turn, "Arm", true); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; Works.Turn(turn, Vector3.up, 38 + n * 7, 55, n * 70); n++; yield return null;
            }
            // Wheels as tall as a house on the south wall, meshed badly.
            foreach (var (x, y, r, sp) in new[] { (14f, 8.2f, 2.6f, 14f), (18.6f, 10.2f, 1.9f, -19f), (10f, 11.4f, 1.6f, -23f), (30f, 9.4f, 2.2f, 17f) })
            {
                var t = new GameObject("Gear").transform; t.SetParent(root, false); t.position = P(x, y, 0.75f); var q = new Kit(); int teeth = Mathf.RoundToInt(r * 9);
                q.Tube(rust, V(0, 0, -0.14f), V(0, 0, 0.14f), r * 0.24f, 18); for (int i = 0; i < teeth; i++) { float a = i * 360f / teeth; var rot = Quaternion.Euler(0, 0, a); q.Box(rust, rot * V(0, r, 0), V(r * 0.36f, 0.3f, 0.24f), rot, Vector2.one * 0.5f, true, true); q.Box(rust, rot * V(0, r - 0.26f, 0), V(r * 0.74f, 0.28f, 0.18f), rot, Vector2.one * 0.5f, true, true); }
                for (int i = 0; i < 6; i++) { var rot = Quaternion.Euler(0, 0, i * 60); q.Box(rust, rot * V(0, r * 0.52f, 0), V(0.26f, r * 0.9f, 0.14f), rot, Vector2.one * 0.5f, true, true); }
                var g = q.Build(t, "Gear", true); g.transform.localPosition = Vector3.zero; Works.Turn(t, Vector3.forward, sp); k.Tube(steel, P(x, y, 0), P(x, y, 1.1f), 0.1f, 10); yield return null;
            }
            // Gates the track runs through: a scanner, a brush tunnel, a set of jaws.
            foreach (var (s, m) in new[] { (Rails.Lift + 62f, cream), (Rails.Lift + 118f, teal), (Rails.Lift + 205f, cream) })
            {
                Rails.Pose(s, out var p, out var f, out var u); var rot = Quaternion.LookRotation(f, Vector3.up); var glow = Bulb("#FF5FA8", 0.55f); foreach (var e in new[] { -1.35f, 1.35f }) { k.Box(m, p + rot * V(e, 0.7f, 0), V(0.4f, 3.0f, 2.2f), rot, Vector2.one * 0.5f, true, true); k.Box(glow, p + rot * V(e * 0.84f, 0.8f, 0), V(0.02f, 0.12f, 2.0f), rot, Vector2.one * 0.5f, true, true); }
                k.Box(m, p + rot * V(0, 2.35f, 0), V(3.1f, 0.4f, 2.2f), rot, Vector2.one * 0.5f, true, true); foreach (var z in new[] { -1.12f, 1.12f }) for (int i = 0; i < 8; i++) k.Box(i % 2 == 0 ? yellow : dark, p + rot * V(-1.3f + i * 0.37f, 2.35f, z), V(0.37f, 0.3f, 0.04f), rot, Vector2.one * 0.5f, true, true);
                float y = p.y - O.y; foreach (var e in new[] { -1.35f, 1.35f }) if (y > 2) { var c = p + rot * V(e, 0, 0); k.Box(beam, new Vector3(c.x, O.y + (y - 0.8f) / 2, c.z), V(0.24f, y - 0.8f, 0.24f), rot, Vector2.one * 0.5f); Grid.Block(HouseGrid.ToCell(new Vector3(c.x, 0, c.z))); }
                yield return null;
            }
            // Dead belts up in the air, sagging where a hanger let go.
            foreach (var (a, b) in new[] { (V(2, 7.6f, 14), V(27, 6.2f, 14)), (V(37, 8.6f, 30), V(37, 7.0f, 51)), (V(64, 9.6f, 33), V(79, 9.6f, 33)), (V(24, 10.4f, 1), V(24, 9.0f, 30)) }) { Chute(k, a, b, steel, dark); foreach (var t in new[] { 0.15f, 0.5f, 0.85f }) { var h = Vector3.Lerp(a, b, t); k.Tube(beam, P(h.x, h.y, h.z), P(h.x, LostH, h.z), 0.04f, 6, false); } yield return null; }
            // Banks of old computers, and a line of machines with their covers off.
            foreach (var (x, z, yaw) in new[] { (3f, 47.8f, 90f), (3f, 49.6f, 90f), (76.8f, 24f, 270f), (76.8f, 21.6f, 270f), (8f, 51.2f, 180f), (10.2f, 51.2f, 180f), (20f, 51.2f, 180f) })
            {
                var rot = Quaternion.Euler(0, yaw, 0); k.Block(cream, P(x, 0, z), V(1.9f, 2.1f, 0.85f), yaw, 0.5f); Block(V(x, 0, z), yaw, V(1.9f, 2, 0.85f)); k.Box(dark, P(x, 1.45f, z) + rot * V(0, 0, 0.43f), V(1.7f, 0.9f, 0.02f), yaw, 0.5f);
                foreach (var e in new[] { -0.42f, 0.42f }) { var c = P(x, 1.52f, z) + rot * V(e, 0, 0.44f); k.Tube(steel, c, c + rot * V(0, 0, 0.05f), 0.3f, 18); k.Tube(dark, c, c + rot * V(0, 0, 0.07f), 0.1f, 12); } for (int i = 0; i < 12; i++) k.Box(i % 5 == 2 ? Bulb("#FFB347", 0.2f + i * 0.01f) : dark, P(x, 0.82f, z) + rot * V(-0.75f + i * 0.136f, 0, 0.43f), V(0.07f, 0.07f, 0.03f), yaw, 0.5f, true, true); yield return null;
            }
        }

        /// A heap of cases: plain ones inside where nobody can tell, real ones over the top.
        void BagHill(Kit k, float x, float z, float r, float h, int seed)
        {
            var rng = new System.Random(seed); string[] cols = { "#3A2F2A", "#4B3A2C", "#2C3440", "#5B2E2A", "#3B4634", "#6A5A42", "#2A2A2E" };
            float High(float d) => h * Mathf.Clamp01(1 - d / r) * (1.25f - 0.25f * d / r);
            for (float gx = -r; gx <= r; gx += 0.72f) for (float gz = -r; gz <= r; gz += 0.6f)
            {
                float d = Mathf.Sqrt(gx * gx + gz * gz); if (d > r) continue; float top = High(d);
                for (float y = Mathf.Max(0, top - 0.75f); y < top - 0.12f; y += 0.3f) k.Box(Shapes.Mat(Shapes.Hex(cols[rng.Next(cols.Length)]), 0.3f), P(x + gx, y + 0.15f, z + gz), V(0.8f, 0.3f, 0.64f), Quaternion.Euler(rng.Next(-9, 10), rng.Next(-30, 31), rng.Next(-9, 10)), Vector2.one * 0.5f, true, true);
                if (rng.Next(3) == 0) Luggage.Add(k, Luggage.Pick(rng.Next(90), false), rng.Next(60), P(x + gx, top, z + gz), Quaternion.Euler(90 + rng.Next(-22, 23), rng.Next(360), 0));
            }
            for (int gx = Mathf.FloorToInt(x - r); gx <= x + r; gx++) for (int gz = Mathf.FloorToInt(z - r); gz <= z + r; gz++) if (gx >= 0 && gz >= 0 && gx < LostW && gz < 52 && new Vector2(gx + 0.5f - x, gz + 0.5f - z).magnitude < r - 0.2f) Grid.Block(HouseGrid.ToCell(P(gx + 0.5f, 0, gz + 0.5f)));
        }

        /// One old case lying flat that you can open: the lid is its own piece, hinged at the back.
        void LostBag(int i)
        {
            var (x, z, yaw) = LostBags[i]; string[] cols = { "#8A4B2A", "#2F4F6B", "#6B2A35", "#4D5B32", "#A3803F", "#3C3560", "#7A6A55", "#1F5A54" }; var g = Group("Lost bag", V(x, 0, z)); g.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var skin = Surf.Get("leather", cols[i], 1); var brass = Shapes.Mat(Shapes.Hex("#C9A54A"), 0.8f); var lining = Surf.Get("weave", "#A88C6A", 2); var strap = Surf.Get("leather", "#3A2A1E", 1);
            var k = new Kit(); k.Box(skin, V(0, 0.04f, 0), V(0.86f, 0.05f, 0.56f), 0, 0.5f, true, true); foreach (var s in new[] { -1, 1 }) { k.Box(skin, V(s * 0.415f, 0.12f, 0), V(0.03f, 0.2f, 0.56f), 0, 0.5f, true, true); k.Box(skin, V(0, 0.12f, s * 0.265f), V(0.86f, 0.2f, 0.03f), 0, 0.5f, true, true); foreach (var e in new[] { -1, 1 }) k.Box(brass, V(s * 0.41f, 0.05f, e * 0.26f), V(0.07f, 0.07f, 0.07f), 0, 0.5f, true, true); }
            k.Box(lining, V(0, 0.075f, 0), V(0.8f, 0.02f, 0.5f), 0, 0.5f); var fold = new[] { "#D8CDB4", "#7A3B4A", "#4A6A86" }; for (int j = 0; j < 3; j++) k.Box(Surf.Get("weave", fold[(i + j) % 3], 1.5f), V(-0.24f + j * 0.24f, 0.12f, (j % 2 - 0.5f) * 0.1f), V(0.22f, 0.08f, 0.34f), j * 9 - 8, 0.5f);
            k.Tube(strap, V(-0.1f, 0.13f, -0.29f), V(-0.1f, 0.13f, -0.34f), 0.014f, 6); k.Tube(strap, V(0.1f, 0.13f, -0.29f), V(0.1f, 0.13f, -0.34f), 0.014f, 6); k.Tube(strap, V(-0.1f, 0.13f, -0.34f), V(0.1f, 0.13f, -0.34f), 0.018f, 8);
            var b = k.Build(g.transform, "Case", true); b.transform.localPosition = Vector3.zero; b.transform.localRotation = Quaternion.identity;
            var lid = new GameObject("Lid").transform; lid.SetParent(g.transform, false); lid.localPosition = V(0, 0.225f, 0.28f); k = new Kit(); k.Box(skin, V(0, 0.05f, -0.28f), V(0.87f, 0.1f, 0.57f), 0, 0.5f); k.Box(lining, V(0, -0.002f, -0.28f), V(0.8f, 0.004f, 0.5f), 0, 0.5f, false, true); foreach (var s in new[] { -0.24f, 0.24f }) { k.Box(strap, V(s, 0.102f, -0.28f), V(0.05f, 0.008f, 0.575f), 0, 0.5f); k.Box(brass, V(s, 0.02f, -0.57f), V(0.07f, 0.06f, 0.015f), 0, 0.5f, true, true); } k.Box(Shapes.Mat(Shapes.Hex("#E9E2CC"), 0.2f), V(0.1f, 0.104f, -0.2f), V(0.16f, 0.006f, 0.1f), 14, 0.5f);
            var l = k.Build(lid, "Lid", true); l.transform.localPosition = Vector3.zero; l.transform.localRotation = Quaternion.identity; Lids.Add(lid);
            var box = g.AddComponent<BoxCollider>(); box.center = V(0, 0.3f, 0); box.size = V(1.1f, 0.7f, 0.9f); Grid.Block(HouseGrid.ToCell(P(x, 0, z)));
            var stand = Quaternion.Euler(0, yaw, 0) * V(0, 0, -1.1f); Station(g, "lost" + i, "Lost suitcase", V(x + stand.x, 0, z + stand.z), yaw);
        }
    }
}
