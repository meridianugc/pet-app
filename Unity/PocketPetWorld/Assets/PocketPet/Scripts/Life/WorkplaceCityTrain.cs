using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The city train: a platform under the airport hotel, a platform under Maple Park downtown, and a
    /// kilometer of track between them that you ride in real time.
    public partial class Workplace
    {
        public const float CityW = 40, CityD = 14;
        public CityRide City { get; private set; }
        public Thing CityExit, CitySeat;

        System.Collections.IEnumerator CitySteps()
        {
            Air = new AirStyle(); S = O; entryAt = O + V(3.5f, 0, 3); centerAt = O + V(20, 0, 4);
            Motion = root.gameObject.AddComponent<HallMoves>(); Motion.Set(this);
            City = root.gameObject.AddComponent<CityRide>();
            var g = Group("Street doors", V(0.4f, 0, 3)); var b = g.AddComponent<BoxCollider>(); b.center = V(0, 1.4f, 0); b.size = V(0.8f, 2.8f, 3.4f);
            CityExit = MakeThing(g, "cityexit", "Up to the street", V(1.8f, 0, 3), 270);
            foreach (var _ in City.Build(this)) yield return null;
            var seat = Group("Window seats", V(20, 0.5f, 10.3f)); var sb = seat.AddComponent<BoxCollider>(); sb.center = V(0, 0.3f, 0); sb.size = V(12, 1.0f, 0.8f);
            CitySeat = MakeThing(seat, "cityseat", "Window seat", V(18.5f, 0, 9.4f), 180); CitySeat.Seat = O + V(18.5f, 0.5f, 10.3f); CitySeat.SeatYaw = 180; CitySeat.SeatHeight = 0.5f;
            for (int i = 0; i < 4; i++) Lamp(V(5 + i * 10, 3.8f, 3), 11, 0.9f, "#FFF3E0");
            for (int i = 0; i < 3; i++) Lamp(V(9 + i * 11, 2.3f, 9.1f), 8, 0.7f, "#F3F8FF");
        }
    }

    /// You stand still and the world goes by: the platforms, the tunnels and everything you see from the
    /// viaduct (prairie and mountains, then houses, a river and the towers) slide past the windows.
    public class CityRide : MonoBehaviour
    {
        public const float Line = 960; const float CarX0 = 4, CarX1 = 36, CarZ0 = 7.4f, CarZ1 = 10.8f, Open0 = 200, Open1 = Line - 160, GroundY = -8.5f;
        static readonly float[] DoorX = { 11, 29 };
        static readonly string[] Names = { "AIRPORT", "DOWNTOWN" }, Colors = { "#1C2A44", "#7A3E9D" };

        Workplace w; Transform line, car, scenery, nightLights; readonly Transform[] stops = new Transform[2], tunnels = new Transform[2], next = new Transform[2];
        readonly List<(Transform t, float shut, float open, bool car)> doors = new List<(Transform, float, float, bool)>(); readonly List<(Transform t, float speed, float z)> cars = new List<(Transform, float, float)>();
        float at, run, dwell, open = 1; bool blocked = true, chimed, arrived; Vector3 last;

        public int Station { get; private set; }
        public bool Moving => run > 0;
        public float Along => at;
        public bool Riding(Vector3 p) => p.z - w.O.z > CarZ0;
        /// Told which stop it's pulling into.
        public System.Action<int> Arriving;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Material M(string hex, float s = 0.4f) => Shapes.Mat(Shapes.Hex(hex), s);
        Vector3 P(float x, float y, float z) => w.O + V(x, y, z);
        Transform Holder(string name, Transform parent) { var t = new GameObject(name).transform; t.SetParent(parent, false); return t; }

        public IEnumerable<int> Build(Workplace place)
        {
            w = place; line = Holder("Line", transform); car = Holder("Car", transform);
            for (int s = 0; s < 2; s++) { Stop(s); yield return s; }
            for (int s = 0; s < 2; s++) Tunnel(s);
            yield return 2;
            scenery = Holder("Scenery", line); nightLights = Holder("Lit windows", scenery);
            foreach (var i in Outside()) yield return i;
            Carriage();
            var g = w.Grid; int ox = (int)w.O.x, oz = (int)w.O.z;
            for (int x = 0; x < Workplace.CityW; x++) for (int z = 0; z < Workplace.CityD; z++) if (z == 7 || z == 6 || z == 10 || z > 10 || z > 7 && (x < CarX0 || x >= CarX1)) g.Block(new Vector2Int(ox + x, oz + z));
            foreach (var x in new[] { 8, 16, 17, 22, 23, 33 }) g.Block(new Vector2Int(ox + x, oz));
            g.Block(new Vector2Int(ox, oz + 2)); g.Block(new Vector2Int(ox, oz + 3));
            yield return 9;
            // People riding into town, and a few waiting.
            string[] folk = { "Suit_Female", "Casual_Male", "Casual3_Female", "Casual2_Male", "OldClassy_Female" };
            for (int i = 0; i < 5; i++)
            {
                bool sit = i < 3; var a = Avatar.Spawn(car, folk[i], 1 + i % 4, i * 2 % 6, i * 3 % 8, i % 5, "Rider");
                a.transform.position = sit ? P(new[] { 14.6f, 22.3f, 25.8f }[i], 0.5f + Sim.SitLift, 10.25f) : P(i == 3 ? 6.6f : 32.4f, 0, 8.8f); a.transform.rotation = Quaternion.Euler(0, sit ? 180 : i == 3 ? 100 : 260, 0);
                if (sit) a.Freeze("sitdown"); else a.Play("idle", false, true);
            }
            for (int s = 0; s < 2; s++) for (int i = 0; i < 2; i++) { var a = Avatar.Spawn(stops[s], folk[(s * 2 + i + 1) % 5], 1 + i, 3 - i, 2 + s * 2 + i, i, "Waiting"); a.transform.position = P(s * Line + 15 + i * 9, 0, 2.2f); a.transform.rotation = Quaternion.Euler(0, i * 40 - 20, 0); a.Play("idle", false, true); }
            At(0);
        }

        /// One platform: a long bright vault, the airport's in white and timber, downtown's in tile and brass.
        void Stop(int s)
        {
            var home = Holder(Names[s] + " platform", line); stops[s] = home; float o = s * Line; var k = new Kit(); Vector3 Q(float x, float y, float z) => P(o + x, y, z);
            var floor = Look.Tile(s == 0 ? "#DEDAD0" : "#CFC6B6", s == 0 ? "#C3BDB0" : "#A79C88", 1); var wall = s == 0 ? M("#ECEBE6", 0.45f) : Look.Tile("#EFE9DA", "#D8CFBA", 2); var accent = M(Colors[s], 0.5f); var trim = s == 0 ? Look.Wood("#B98A5E", 1) : M("#C49A4A", 0.85f);
            var glow = Shapes.Glow(Shapes.Hex(s == 0 ? "#FFF6E6" : "#FFE3B0")); var dark = M("#22262D", 0.5f); var steel = M("#C7CCD3", 0.75f); var conc = Look.Concrete(0.5f);
            k.Ground(floor, new Rect(w.O.x + o, w.O.z, 40, 7), 0, 0.5f); k.Box(conc, Q(20, -0.6f, 7.02f), V(44, 1.2f, 0.1f), 0, 0.5f); k.Box(M("#F2C230"), Q(20, 0.01f, 6.3f), V(40, 0.01f, 0.35f), 0, 0.5f);
            k.Box(wall, Q(20, 2.4f, -0.1f), V(40.2f, 4.8f, 0.2f), 0, 0.5f); k.Box(wall, Q(-0.1f, 2.4f, 3.4f), V(0.2f, 4.8f, 7), 0, 0.5f); k.Box(wall, Q(40.1f, 2.4f, 3.4f), V(0.2f, 4.8f, 7), 0, 0.5f); k.Box(wall, Q(20, 2.0f, 12.9f), V(60, 7, 0.2f), 0, 0.5f);
            k.Box(accent, Q(20, 1.9f, 12.75f), V(60, 1.5f, 0.06f), 0, 0.5f); k.Box(accent, Q(20, 1.9f, 0.03f), V(40, 1.1f, 0.05f), 0, 0.5f);
            // An arched ceiling with ribs, lit along the edges.
            const int seg = 8; Vector3 R(float x, float a) => Q(x, 4.7f + Mathf.Sin(a) * 1.7f, 6.4f - Mathf.Cos(a) * 6.5f);
            for (int i = 0; i < seg; i++) { float a = i * Mathf.PI / seg, b = (i + 1) * Mathf.PI / seg; k.Face(s == 0 ? M("#F4F2EC", 0.3f) : wall, R(-10, b), R(-10, a), R(50, a), R(50, b), Vector2.one * 0.5f); for (float x = -8; x <= 50; x += 4) k.Tube(trim, R(x, a), R(x, b), 0.09f, 6, false); }
            foreach (var z in new[] { 0.25f, 12.6f }) k.Box(glow, Q(20, 4.62f, z), V(60, 0.08f, 0.25f), 0, 0.5f, true, true);
            // A mural: the airport's tents and mountains, downtown's skyline.
            var rng = new System.Random(20 + s);
            for (int i = 0; i < 28; i++)
            {
                float x = -8 + i * 2.1f, h = 0.5f + (float)rng.NextDouble() * 0.9f; var m = M(s == 0 ? (i % 3 == 0 ? "#9FB6C9" : "#F6F5F0") : new[] { "#F2C84B", "#E9DCC7", "#C49A4A" }[i % 3], 0.3f);
                if (s == 0) k.Tri(m, Q(x + 1.0f, 1.2f, 12.7f), Q(x - 1.0f, 1.2f, 12.7f), Q(x, 1.25f + h, 12.7f), Vector2.zero, Vector2.up, Vector2.right); else k.Box(m, Q(x, 1.2f + h * 0.6f, 12.69f), V(1.3f, h * 1.2f, 0.03f), 0, 0.5f);
            }
            // Columns, benches, a map case, bins, and the ticket gates by the stairs.
            foreach (var x in new[] { 8f, 20, 33 }) { k.Cyl(s == 0 ? M("#ECEBE6", 0.45f) : trim, Q(x, 0, 5.3f), 0.22f, 4.9f, 14); k.Cyl(accent, Q(x, 0, 5.3f), 0.28f, 0.35f, 14); w.Grid.Block(HouseGrid.ToCell(Q(x - o, 0, 5.3f))); }
            foreach (var x in new[] { 17f, 23 }) { k.Box(Look.Wood("#B98A5E", 1), Q(x, 0.45f, 0.75f), V(3, 0.09f, 0.6f), 0, 0.5f); k.Box(Look.Wood("#B98A5E", 1), Q(x, 0.85f, 0.45f), V(3, 0.5f, 0.07f), 0, 0.5f); foreach (var dx in new[] { -1.2f, 1.2f }) k.Box(dark, Q(x + dx, 0.2f, 0.7f), V(0.08f, 0.4f, 0.5f), 0, 0.5f); }
            k.Box(steel, Q(33.5f, 1.6f, 0.12f), V(3.4f, 1.9f, 0.1f), 0, 0.5f); k.Box(glow, Q(33.5f, 1.6f, 0.18f), V(3.2f, 1.7f, 0.02f), 0, 0.5f); k.Box(accent, Q(33.5f, 1.6f, 0.2f), V(2.6f, 0.1f, 0.02f), 0, 0.5f); foreach (var dx in new[] { -1.3f, 1.3f }) k.Tube(accent, Q(33.5f + dx, 1.6f, 0.19f), Q(33.5f + dx, 1.6f, 0.23f), 0.16f, 14);
            foreach (var x in new[] { 8.5f, 27.5f }) { k.Cyl(steel, Q(x, 0, 0.6f), 0.28f, 0.9f, 14); k.Cyl(dark, Q(x, 0.9f, 0.6f), 0.2f, 0.03f, 14); }
            foreach (var z in new[] { 1.2f, 4.8f }) { k.Block(steel, Q(5.4f, 0, z), V(1.3f, 1.0f, 0.3f), 0, 0.5f); k.Box(Shapes.Glow(Shapes.Hex("#3DDC97")), Q(5.0f, 1.02f, z), V(0.3f, 0.03f, 0.18f), 0, 0.5f); }
            w.Grid.Block(HouseGrid.ToCell(P(5.4f, 0, 1.2f))); w.Grid.Block(HouseGrid.ToCell(P(5.4f, 0, 4.8f)));
            // The stairs up to the street, behind an arch.
            k.Box(dark, Q(0.05f, 1.5f, 3), V(0.1f, 3, 3.4f), 0, 0.5f); for (int i = 0; i < 9; i++) k.Box(conc, Q(0.12f, 0.12f + i * 0.27f, 3), V(0.12f - i * 0.008f, 0.2f, 3.2f), 0, 0.5f); foreach (var z in new[] { 1.2f, 4.8f }) k.Box(trim, Q(0.15f, 1.6f, z), V(0.35f, 3.2f, 0.25f), 0, 0.5f); k.Box(trim, Q(0.15f, 3.25f, 3), V(0.35f, 0.3f, 3.85f), 0, 0.5f); k.Box(glow, Q(0.2f, 2.95f, 3), V(0.12f, 0.1f, 3.2f), 0, 0.5f);
            // A glass rail along the edge, open where the doors stop, with a lit post each side.
            foreach (var (a, b) in new[] { (0.1f, DoorX[0] - 1.15f), (DoorX[0] + 1.15f, DoorX[1] - 1.15f), (DoorX[1] + 1.15f, 39.9f) })
            {
                float l = b - a; k.Box(Town.Fit.HouseGlass, Q((a + b) / 2, 0.6f, 6.1f), V(l, 0.94f, 0.014f)); k.Tube(steel, Q(a, 1.1f, 6.1f), Q(b, 1.1f, 6.1f), 0.03f, 8); int posts = Mathf.Max(2, Mathf.RoundToInt(l / 2)); for (int i = 0; i <= posts; i++) k.Box(steel, Q(Mathf.Lerp(a, b, i / (float)posts), 0.55f, 6.1f), V(0.05f, 1.1f, 0.05f), 0, 0.5f, true, true);
            }
            foreach (var d in DoorX) foreach (var e in new[] { -1.12f, 1.12f }) { k.Box(steel, Q(d + e, 0.62f, 6.1f), V(0.16f, 1.24f, 0.2f), 0, 0.5f, true, true); k.Box(accent, Q(d + e, 0.7f, 5.99f), V(0.08f, 0.8f, 0.02f), 0, 0.5f, true, true); }
            // The rails.
            k.Ground(dark, new Rect(w.O.x + o - 12, w.O.z + 7, 64, 6), -1.1f, 0.5f); foreach (var z in new[] { 8.3f, 9.9f }) k.Box(steel, Q(20, -1.0f, z), V(64, 0.16f, 0.1f), 0, 0.5f);
            k.Build(home, "Platform parts", false, true);
            Town.Sign(Q(24, 3.7f, 0.12f), 0, s == 0 ? "AIRPORT STATION" : "DOWNTOWN STATION", Colors[s], 9, 0.8f, home); Town.Sign(Q(20, 3.6f, 12.7f), 180, Names[s], Colors[s], 9, 1.0f, home);
            Town.Sign(Q(0.35f, 3.75f, 3), 90, s == 0 ? "TERMINAL  ·  HOTEL" : "MAPLE PARK  ·  MAIN STREET", Colors[s], 4.6f, 0.6f, home);
        }

        void Tunnel(int s)
        {
            tunnels[s] = Holder("Tunnel " + s, line); var k = new Kit(); var conc = Look.Concrete(0.5f); var glow = Shapes.Glow(Shapes.Hex("#FFE3B0")); var pipe = M("#5B6573");
            float a = s == 0 ? 40.2f : Open1, b = s == 0 ? Open0 : Line - 0.2f, mid = (a + b) / 2, len = b - a;
            foreach (var (z, f) in new[] { (6.75f, 1f), (12.4f, -1f) }) { k.Box(conc, P(mid, 1.8f, z), V(len, 7, 0.3f), 0, 0.5f); foreach (var y in new[] { 0.3f, 3.6f }) k.Tube(pipe, P(a, y, z + f * 0.25f), P(b, y, z + f * 0.25f), 0.08f, 6, false); }
            for (float x = a + 5; x < b; x += 9) foreach (var (z, f) in new[] { (6.75f, 1f), (12.4f, -1f) }) { k.Box(glow, P(x, 2.5f, z + f * 0.2f), V(1.2f, 0.16f, 0.08f), 0, 0.5f); k.Box(M("#46515C"), P(x + 4.5f, 1.8f, z + f * 0.18f), V(0.5f, 7, 0.1f), 0, 0.5f); }
            k.Box(conc, P(mid, 5.2f, 9.6f), V(len, 0.3f, 6), 0, 0.5f, false, true); k.Ground(M("#22262D"), new Rect(w.O.x + a, w.O.z + 6.6f, len, 6), -1.1f, 0.5f);
            // The mouth of it, in the side of a hill.
            float m0 = s == 0 ? Open0 : Open1; k.Box(conc, P(m0, 3.6f, -2), V(1.2f, 14, 17), 0, 0.5f); k.Box(conc, P(m0, 3.6f, 21.1f), V(1.2f, 14, 17), 0, 0.5f); k.Box(conc, P(m0, 8, 9.6f), V(1.2f, 5.4f, 6.4f), 0, 0.5f);
            k.Build(tunnels[s], "Tunnel parts", false, true);
        }

        IEnumerable<int> Outside()
        {
            var k = new Kit(); var lit = new Kit(); var rng = new System.Random(960); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var conc = Look.Concrete(0.4f); var grass = Look.Lawn(0.3f); var gold = M("#C9B06A", 0.1f); var asphalt = Look.Asphalt(); var white = M("#F2F2EC", 0.3f); var steel = M("#C7CCD3", 0.75f); var dark = M("#3B4149", 0.4f); float len = Open1 - Open0, mid = (Open0 + Open1) / 2; const float gy = GroundY;
            // The viaduct, with a low wall either side and wire overhead.
            k.Box(conc, P(mid, -1.5f, 9.1f), V(len, 0.8f, 6.4f), 0, 0.5f); foreach (var z in new[] { 6.1f, 12.1f }) k.Box(conc, P(mid, -0.7f, z), V(len, 1.0f, 0.25f), 0, 0.5f); foreach (var z in new[] { 8.3f, 9.9f }) k.Box(steel, P(mid, -1.0f, z), V(len, 0.16f, 0.1f), 0, 0.5f);
            for (float x = Open0 + 12; x < Open1; x += 24) { k.Block(conc, P(x, gy, 9.1f), V(1.8f, -gy - 1.8f, 3.2f), 0, 0.5f); foreach (var z in new[] { 5.9f, 12.3f }) k.Box(steel, P(x, 2.0f, z), V(0.14f, 6, 0.14f), 0, 0.5f); k.Box(steel, P(x, 4.9f, 9.1f), V(0.12f, 0.12f, 6.4f), 0, 0.5f); }
            k.Tube(dark, P(Open0, 4.4f, 9.1f), P(Open1, 4.4f, 9.1f), 0.02f, 4, false);
            // The land, a highway alongside, and the mountains behind it.
            k.Ground(grass, new Rect(w.O.x + Open0 - 90, w.O.z - 170, len + 180, 400), gy, 0.12f); k.Ground(gold, new Rect(w.O.x + Open0 - 60, w.O.z + 60, 210, 120), gy + 0.04f, 0.1f); k.Ground(gold, new Rect(w.O.x + Open0 - 60, w.O.z - 150, 250, 100), gy + 0.04f, 0.1f);
            k.Ground(asphalt, new Rect(w.O.x + Open0 - 90, w.O.z + 28, len + 180, 15), gy + 0.05f, 0.25f); for (float x = Open0 - 80; x < Open1 + 80; x += 12) foreach (var z in new[] { 32f, 39f }) k.Box(white, P(x, gy + 0.08f, z), V(4, 0.02f, 0.2f), 0, 0.5f); k.Box(M("#F0C531"), P(mid, gy + 0.08f, 35.5f), V(len + 180, 0.02f, 0.3f), 0, 0.5f);
            for (int i = 0; i < 26; i++)
            {
                float x = Open0 - 80 + i * 29, h = R(26, 46), hw = R(26, 40); var rock = M(i % 2 == 0 ? "#7C8CA0" : "#8B9AAC", 0.1f); var top = P(x, gy + h, 226); var a = P(x - hw, gy, 218); var b = P(x + hw, gy, 218);
                k.Tri(rock, b, a, top, Vector2.zero, Vector2.up, Vector2.right); float t = 0.62f; k.Tri(M("#F4F7FA", 0.2f), Vector3.Lerp(b, top, t) + V(0, 0, -0.4f), Vector3.Lerp(a, top, t) + V(0, 0, -0.4f), top + V(0, 0, -0.4f), Vector2.zero, Vector2.up, Vector2.right);
            }
            yield return 3;
            void Tree(float x, float z, float s) { k.Cyl(M("#6B5138", 0.1f), P(x, gy, z), 0.2f * s, 1.8f * s, 6); k.Dome(M(rng.Next(3) == 0 ? "#5C8C43" : "#4A7A3B", 0.1f), P(x, gy + 1.4f * s, z), 1.7f * s, 3.4f * s, 8, 4); }
            // Prairie: a farm, hay bales, fences, a line of pylons.
            for (int i = 0; i < 26; i++) { bool far = i % 2 == 0; float x = Open0 + R(4, 190), z = far ? R(62, 170) : R(-120, -14); k.Tube(M("#D9BE6E", 0.1f), P(x - 0.8f, gy + 0.9f, z), P(x + 0.8f, gy + 0.9f, z), 0.9f, 12); }
            foreach (var z in new[] { 24f, 47f, -6f }) for (float x = Open0; x < Open0 + 200; x += 4) { k.Box(M("#8A6A48", 0.1f), P(x, gy + 0.6f, z), V(0.14f, 1.2f, 0.14f), 0, 0.5f); if (((int)x / 4) % 1 == 0) k.Box(M("#A5835C", 0.1f), P(x + 2, gy + 0.9f, z), V(4, 0.12f, 0.06f), 0, 0.5f); }
            foreach (var (bx, bz) in new[] { (Open0 + 60, 74f), (Open0 + 110, -46f) }) { Gable(k, P(bx, gy, bz), V(16, 6, 11), M("#A8443A", 0.2f), M("#5B6169", 0.3f)); k.Box(white, P(bx, gy + 2, bz + (bz > 0 ? -5.55f : 5.55f)), V(4, 4, 0.1f), 0, 0.5f); k.Cyl(steel, P(bx + 13, gy, bz), 2.4f, 11, 14); k.Dome(steel, P(bx + 13, gy + 11, bz), 2.4f, 1.8f, 14, 4); }
            for (float x = Open0 + 10; x < Open1; x += 60) { var b = P(x, gy, 56); foreach (var dx in new[] { -1.6f, 1.6f }) k.Tube(steel, b + V(dx, 0, 0), b + V(0, 17, 0), 0.12f, 5, false); foreach (var y in new[] { 12f, 15 }) k.Box(steel, b + V(0, y, 0), V(0.2f, 0.2f, 7), 0, 0.5f); foreach (var z in new[] { -3.2f, 3.2f }) k.Tube(dark, b + V(0, 12, z), b + V(60, 12, z), 0.03f, 3, false); }
            for (int i = 0; i < 34; i++) Tree(Open0 + R(0, 230), i % 2 == 0 ? R(50, 160) : R(-120, -12), R(0.8f, 1.4f));
            yield return 4;
            // Houses in rows with their yards and driveways.
            string[] sides = { "#E9E2D2", "#C9D6DE", "#D8C3A5", "#B7C7B0", "#E6D3C8", "#A9B8C6" }, roofs = { "#6E5B4E", "#4E5866", "#7A4A3C" };
            for (int row = 0; row < 5; row++)
            {
                float z = new[] { 56f, 78, 100, -18, -42 }[row]; k.Ground(asphalt, new Rect(w.O.x + 420, w.O.z + z + (row % 2 == 0 ? 9.5f : -14), 150, 5), gy + 0.05f, 0.25f);
                for (int i = 0; i < 10; i++)
                {
                    float x = 426 + i * 14.5f; var foot = P(x, gy, z); float f = z > 0 ? -1 : 1; Gable(k, foot, V(9.5f, 4.2f + (i + row) % 3 * 1.3f, 8), M(sides[(i * 3 + row) % 6], 0.2f), M(roofs[(i + row) % 3], 0.2f));
                    k.Box(white, foot + V(-1.2f, 1.1f, f * 4.04f), V(1.1f, 2.2f, 0.08f), 0, 0.5f); foreach (var dx in new[] { -3.4f, 1.2f, 3.2f }) { k.Box(white, foot + V(dx, 2.4f, f * 4.03f), V(1.5f, 1.5f, 0.05f), 0, 0.5f); k.Box(M("#4B6276", 0.9f), foot + V(dx, 2.4f, f * 4.06f), V(1.2f, 1.2f, 0.05f), 0, 0.5f); if (rng.Next(3) > 0) lit.Box(Shapes.Glow(Shapes.Hex("#FFD9A0")), foot + V(dx, 2.4f, f * 4.1f), V(1.15f, 1.15f, 0.04f), 0, 0.5f); }
                    if (i % 2 == 0) Tree(x + 6.8f, z + R(-3, 3), R(0.7f, 1.1f));
                }
            }
            yield return 5;
            // The river, with a boat on it.
            k.Ground(M("#3F86A8", 0.92f), new Rect(w.O.x + 580, w.O.z - 170, 34, 400), gy + 0.07f, 0.2f); foreach (var x in new[] { 579f, 615f }) k.Box(conc, P(x, gy + 0.4f, 30), V(1.6f, 1.2f, 400), 0, 0.3f); k.Box(conc, P(597, gy + 0.6f, 35.5f), V(36, 0.8f, 16), 0, 0.5f);
            k.Block(white, P(597, gy + 0.1f, -22), V(3, 1.2f, 9), 8, 0.5f); k.Block(M("#2B5D8A", 0.5f), P(597, gy + 1.3f, -23), V(2.2f, 1.5f, 3.4f), 8, 0.5f);
            // Downtown: towers with their floors marked out, shoulder to shoulder, taller as you go in.
            string[] skins = { "#6F8FA8", "#A58A6F", "#8E9AA6", "#4F6E88", "#B9A48A", "#7C6A78" };
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 9; i++)
                {
                    float z = new[] { 58f, 88, -22, -56 }[row], x = 628 + i * 21, tall = R(14, 26) + i * 3.4f + (row % 2) * 12, wide = R(13, 17), deep = R(14, 20), f = z > 0 ? -1 : 1; if (x > Open1 + 14) continue;
                    var skin = M(skins[(i * 5 + row) % 6], 0.6f); var foot = P(x, gy, z + (z > 0 ? deep / 2 : -deep / 2)); var glass = M(i % 2 == 0 ? "#2F4456" : "#3D5264", 0.92f); float face = f * (deep / 2 + 0.03f);
                    k.Block(skin, foot, V(wide, tall, deep), 0, 0.4f); k.Block(M("#59616B", 0.3f), foot + V(1, tall, 1), V(wide * 0.4f, 2.2f, deep * 0.4f), 0, 0.5f);
                    for (float y = 4.2f; y < tall - 1.5f; y += 3.4f)
                    {
                        k.Box(glass, foot + V(0, y, face), V(wide - 1.4f, 1.9f, 0.06f), 0, 0.5f); foreach (int e in new[] { -1, 1 }) k.Box(glass, foot + V(e * (wide / 2 + 0.03f), y, 0), V(0.06f, 1.9f, deep - 1.6f), 0, 0.5f);
                        for (int q = 0; q < 4; q++) if (rng.Next(5) < 2) lit.Box(Shapes.Glow(Shapes.Hex(rng.Next(2) == 0 ? "#FFD9A0" : "#FFEFD2")), foot + V((q - 1.5f) * (wide - 2) / 4, y, face + f * 0.04f), V((wide - 2) / 4 - 0.4f, 1.6f, 0.04f), 0, 0.5f);
                    }
                    for (float dx = -wide / 2 + 0.7f; dx <= wide / 2 - 0.6f; dx += (wide - 1.4f) / 5) k.Box(skin, foot + V(dx, tall / 2, face + f * 0.06f), V(0.28f, tall - 1, 0.14f), 0, 0.5f);
                    k.Box(M(new[] { "#C8372D", "#1F6B45", "#2B5D8A", "#C49A4A" }[(i + row) % 4], 0.3f), foot + V(0, 2.9f, face + f * 0.5f), V(wide - 1, 0.16f, 1.2f), 0, 0.5f, true, true);
                }
            k.Ground(conc, new Rect(w.O.x + 616, w.O.z - 80, Open1 - 600, 72), gy + 0.05f, 0.3f); k.Ground(conc, new Rect(w.O.x + 616, w.O.z + 46, Open1 - 600, 70), gy + 0.05f, 0.3f);
            yield return 6;
            k.Build(scenery, "Scenery parts", false, true); lit.Build(nightLights, "Windows lit", false, true);
            // Traffic on the highway beside you.
            for (int i = 0; i < 9; i++)
            {
                var c = new Kit(); var paint = M(new[] { "#C8372D", "#F2F2EC", "#2B5D8A", "#22262D", "#8E9AA6", "#F0B429" }[i % 6], 0.8f); bool truck = i % 4 == 3; float l = truck ? 9 : 4.4f;
                c.Block(paint, V(0, 0.35f, 0), V(l, truck ? 2.9f : 0.75f, truck ? 2.4f : 1.8f), 0, 0.5f); if (!truck) { c.Block(M("#22303C", 0.9f), V(-0.2f, 1.1f, 0), V(2.3f, 0.6f, 1.6f), 0, 0.5f); c.Box(paint, V(-0.2f, 1.74f, 0), V(2.1f, 0.08f, 1.6f), 0, 0.5f); }
                foreach (var dx in new[] { -l * 0.32f, l * 0.32f }) foreach (var dz in new[] { -0.85f, 0.85f }) c.Tube(M("#1A1A1C", 0.2f), V(dx, 0.36f, dz - 0.12f), V(dx, 0.36f, dz + 0.12f), 0.36f, 10);
                bool east = i % 2 == 0; foreach (var dz in new[] { -0.6f, 0.6f }) { c.Box(Shapes.Glow(Shapes.Hex("#FFF6DC")), V((east ? 1 : -1) * l / 2, 0.75f, dz), V(0.06f, 0.16f, 0.3f), 0, 0.5f); c.Box(Shapes.Glow(Shapes.Hex("#E0332B")), V((east ? -1 : 1) * l / 2, 0.8f, dz), V(0.06f, 0.14f, 0.3f), 0, 0.5f); }
                var t = c.Build(scenery, "Highway car", false, true).transform; t.localPosition = P(Open0 + i * 66, gy + 0.05f, east ? 30.5f + i % 3 * 1.5f : 38 + i % 3 * 1.2f); cars.Add((t, east ? 27 + i : -25 - i, 0));
            }
        }

        /// A little building with a pitched roof.
        static void Gable(Kit k, Vector3 foot, Vector3 s, Material wall, Material roof)
        {
            k.Block(wall, foot, s, 0, 0.4f, false); float h = s.z * 0.34f, e = 0.5f; var u = Vector3.up; Vector3 C(float x, float y, float z) => foot + new Vector3(x, y, z);
            foreach (int d in new[] { -1, 1 }) { var a = C(-s.x / 2 - e, s.y - 0.15f, d * (s.z / 2 + e)); var b = C(s.x / 2 + e, s.y - 0.15f, d * (s.z / 2 + e)); var c = C(s.x / 2 + e, s.y + h, 0); var g = C(-s.x / 2 - e, s.y + h, 0); if (d < 0) k.Face(roof, a, g, c, b, Vector2.one * 0.3f); else k.Face(roof, b, c, g, a, Vector2.one * 0.3f); }
            foreach (int d in new[] { -1, 1 }) { var a = C(d * s.x / 2, s.y, -s.z / 2); var b = C(d * s.x / 2, s.y, s.z / 2); var t = C(d * s.x / 2, s.y + h, 0); if (d > 0) k.Tri(wall, a, t, b, Vector2.zero, Vector2.up, Vector2.right); else k.Tri(wall, b, t, a, Vector2.zero, Vector2.up, Vector2.right); }
        }

        void Carriage()
        {
            var k = new Kit(); var shell = M("#E4E7EA", 0.6f); var seat = M("#7A3E9D", 0.3f); var pole = M("#F2C230", 0.7f); var glow = Shapes.Glow(Shapes.Hex("#FFF3DC")); var dark = M("#22262D", 0.5f); var stripe = M("#7A3E9D", 0.6f); float mid = (CarX0 + CarX1) / 2, cw = CarX1 - CarX0, cz = (CarZ0 + CarZ1) / 2;
            k.Box(M("#59616B", 0.2f), P(mid, -0.03f, cz), V(cw, 0.06f, CarZ1 - CarZ0), 0, 0.5f, true, true); k.Box(shell, P(mid, 2.85f, cz), V(cw, 0.16f, CarZ1 - CarZ0), 0, 0.5f, true, true); foreach (var z in new[] { cz - 0.8f, cz + 0.8f }) k.Box(glow, P(mid, 2.75f, z), V(cw - 1, 0.05f, 0.16f), 0, 0.5f, true, true);
            void Side(float a, float b, float z) { k.Box(shell, P((a + b) / 2, 0.38f, z), V(b - a, 0.76f, 0.12f), 0, 0.5f); k.Box(stripe, P((a + b) / 2, 0.62f, z), V(b - a, 0.14f, 0.14f), 0, 0.5f); k.Box(shell, P((a + b) / 2, 2.6f, z), V(b - a, 0.42f, 0.12f), 0, 0.5f); for (float x = a; x <= b + 0.01f; x += (b - a) / Mathf.Max(1, Mathf.Round((b - a) / 3.2f))) k.Box(shell, P(x, 1.55f, z), V(0.12f, 1.8f, 0.13f), 0, 0.5f); }
            Side(CarX0, CarX1, CarZ1); Side(CarX0, 10, CarZ0); Side(12, 28, CarZ0); Side(30, CarX1, CarZ0); k.Box(shell, P(mid, -0.5f, CarZ0 + 0.05f), V(cw, 0.9f, 0.1f), 0, 0.5f);
            foreach (var x in new[] { CarX0, CarX1 }) { k.Box(shell, P(x, 1.4f, cz), V(0.14f, 2.9f, CarZ1 - CarZ0), 0, 0.5f); k.Box(dark, P(x + (x < 10 ? 0.09f : -0.09f), 1.35f, cz), V(0.03f, 2.1f, 0.9f), 0, 0.5f); }
            for (float x = 13.4f; x < 27; x += 1.15f) { k.Box(seat, P(x, 0.46f, CarZ1 - 0.45f), V(1.0f, 0.12f, 0.62f), 0, 0.5f); k.Box(seat, P(x, 0.8f, CarZ1 - 0.14f), V(1.0f, 0.5f, 0.1f), 0, 0.5f); k.Box(dark, P(x, 0.2f, CarZ1 - 0.35f), V(0.1f, 0.4f, 0.4f), 0, 0.5f); }
            foreach (var x in new[] { 7f, 14.5f, 20, 25.5f, 33 }) k.Cyl(pole, P(x, 0, cz - 0.5f), 0.03f, 2.8f, 8); foreach (var z in new[] { cz - 1.0f, cz + 0.8f }) k.Tube(pole, P(CarX0 + 1, 2.3f, z), P(CarX1 - 1, 2.3f, z), 0.025f, 6, false);
            // A rack of suitcases at each end: this is the airport train.
            foreach (var x in new[] { 4.7f, 35.3f }) { k.Box(M("#9AA1AB", 0.6f), P(x, 1.0f, 10.2f), V(0.9f, 0.05f, 1.0f), 0, 0.5f); for (int i = 0; i < 3; i++) k.Block(M(new[] { "#7A1F24", "#1F3E6B", "#3B5D3A" }[i], 0.45f), P(x, i == 2 ? 1.03f : 0, 9.9f + i % 2 * 0.4f), V(0.6f, 0.62f, 0.3f), i * 6, 0.5f); }
            k.Build(car, "Car parts", false, true);
            for (int s = 0; s < 2; s++) { next[s] = Holder("Next " + s, car); foreach (var (x, f) in new[] { (CarX0 + 0.25f, 90f), (CarX1 - 0.25f, 270f) }) Town.Sign(P(x, 2.55f, cz), f, "NEXT  ·  " + Names[s], Colors[s], 2.6f, 0.36f, next[s]); }
            foreach (var dx in DoorX)
            {
                for (int i = 0; i < 2; i++) { var d = Shapes.Box(car, Vector3.zero, V(1.0f, 2.7f, 0.06f), M("#B9C4CC", 0.7f), "Door").transform; float shut = w.O.x + dx + (i == 0 ? -0.5f : 0.5f); d.position = V(shut, w.O.y + 1.35f, w.O.z + CarZ0); doors.Add((d, d.localPosition.x, d.localPosition.x + (i == 0 ? -0.95f : 0.95f), true)); }
            }
        }

        public void Night(float dark) { if (nightLights != null) { bool on = dark > 0.3f; if (nightLights.gameObject.activeSelf != on) nightLights.gameObject.SetActive(on); } }

        /// Waiting at this stop with its doors open.
        public void At(int station) { Station = station; run = 0; dwell = 0; open = 1; chimed = false; arrived = false; Place(station * Line); Gates(false); Doors(); }

        void Place(float s)
        {
            at = s; line.localPosition = V(-s, 0, 0); bool On(float a, float b) => s + 48 > a && s - 8 < b;
            void Set(Transform t, bool on) { if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
            Set(stops[0], On(-10, 70)); Set(stops[1], On(Line - 30, Line + 60)); Set(tunnels[0], On(20, Open0 + 60)); Set(tunnels[1], On(Open1 - 60, Line + 20)); Set(scenery, On(Open0 - 30, Open1 + 30));
            for (int i = 0; i < 2; i++) Set(next[i], i != Station);
        }

        void Gates(bool block)
        {
            if (block == blocked) return; blocked = block;
            foreach (var x in DoorX) foreach (var dx in new[] { -1, 0 }) for (int z = 6; z < 8; z++) w.Grid.Block(new Vector2Int((int)(w.O.x + x) + dx, (int)w.O.z + z), block);
        }

        void Doors() { foreach (var (t, a, b, _) in doors) { var p = t.localPosition; p.x = Mathf.Lerp(a, b, Mathf.SmoothStep(0, 1, open)); t.localPosition = p; } }

        void Update()
        {
            if (Hall.In != w || Avatar.Player == null) return;
            float dt = Time.deltaTime; var me = Avatar.Player.position; bool aboard = Riding(me), between = !aboard && me.z - w.O.z > 5.9f;
            if (scenery.gameObject.activeSelf) foreach (var (t, speed, _) in cars) { var p = t.localPosition; p.x += speed * dt; float lo = w.O.x + Open0 - 80, hi = w.O.x + Open1 + 80; if (p.x > hi) p.x = lo; if (p.x < lo) p.x = hi; t.localPosition = p; }
            if (run <= 0)
            {
                // It never leaves on someone who is on their way out, and gives you longer when you've just arrived.
                bool walking = (me - last).sqrMagnitude > dt * dt * 0.09f; last = me; float wait = arrived ? 14 : 4;
                if (!aboard) { dwell = 0; arrived = false; } else if (dwell > wait || !walking) dwell += dt;
                bool go = dwell > wait;
                if (go && !chimed) { chimed = true; AirSounds.Chime(); }
                open = Mathf.MoveTowards(open, go ? 0 : 1, dt * 1.4f); Doors(); AirSounds.Train(0);
                if (go) Gates(true); else if (open > 0.5f) Gates(false);
                if (between) dwell = Mathf.Min(dwell, 1);
                if (go && open <= 0) run = 0.0001f;
                return;
            }
            // Out of one station, along at full speed, and brake into the other: about 40 seconds.
            const float A = 8, Top = 30, T = Line / Top + A; run += dt; float r = Mathf.Min(run, T);
            float s = r < A ? Top * r * r / (2 * A) : r < T - A ? Top * (r - A / 2) : Line - Top * (T - r) * (T - r) / (2 * A), v = r < A ? r / A : r < T - A ? 1 : (T - r) / A;
            Place(Station == 0 ? s : Line - s); AirSounds.Train(v); car.localPosition = V(0, Mathf.Sin(run * 8) * 0.006f * v, 0);
            if (chimed && r > T - 9) { chimed = false; AirSounds.Chime(); Arriving?.Invoke(1 - Station); }
            if (run >= T) { car.localPosition = Vector3.zero; At(1 - Station); open = 0; arrived = true; Gates(true); Doors(); }
        }
    }
}
