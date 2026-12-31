using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Past security at Maple International: Concourses A, B and C (one long hall each, 132 by 30
    /// meters, with its own look), the train under the apron that joins them, and the glass footbridge to
    /// A that jets roll beneath. Only the one you're in is ever loaded.
    public partial class Workplace
    {
        public const float ConW = 132, ConD = 30, BridgeW = 12, BridgeD = 76, TrainW = 46, TrainD = 11;
        public const float WellRun = 9, WellDrop = 4.6f;
        public const int ConGates = 8;

        /// Places you look at from over your shoulder, with a real ceiling.
        public bool EyeLevel => Id == "greathall" || Id == "airport" || Id == "airhotel" || Id == "airbridge" || Id == "airtrain" || Id == "citytrain" || Id == "towercab" || IsConcourse || IsUnder;
        public bool IsConcourse => Id.StartsWith("concourse");
        public int Letter => IsConcourse ? Id[Id.Length - 1] - '0' : -1;

        /// An escalator between here and the train. Top is where you step on up here; it runs along Dir.
        public class Well { public Vector3 Top, Dir, Side; public float High, Low; public Rect Down, Up; }
        public Well Stairs;
        /// Moving walkways: stand on one and it carries you.
        public readonly List<(Rect r, Vector3 dir)> Movers = new List<(Rect, Vector3)>();
        public readonly List<(string kind, Thing thing)> Shops = new List<(string, Thing)>();
        public Thing BridgeDoorA, BridgeDoorB;
        public TrainRide Train { get; private set; }
        readonly List<(Vector3 at, float yaw)> conStands = new List<(Vector3, float)>();

        /// Where you stand coming off the plane at gate i, and which way you face.
        public (Vector3 at, float yaw) GateStand(int i) => IsConcourse ? conStands[i % ConGates] : (GateDoor(i) + V(1.9f, 0, -2.6f), 196);

        static readonly string[] ConName = { "CONCOURSE A", "CONCOURSE B", "CONCOURSE C" };
        static readonly string[] ConMain = { "#B4573A", "#2B5D8A", "#3F6B4A" }, ConSoft = { "#E0B48E", "#A9C9DC", "#A9C49A" }, ConFloor = { "#D8C9B4", "#CDD3D6", "#CFCFBE" };

        // ---------- Pieces they share ----------

        /// A floor with a hole in it (for the escalators down to the train).
        void FloorWithHole(Rect area, Rect hole, Material top, Material side)
        {
            foreach (var r in new[] { Rect.MinMaxRect(area.xMin, area.yMin, area.xMax, hole.yMin), Rect.MinMaxRect(area.xMin, hole.yMax, area.xMax, area.yMax), Rect.MinMaxRect(area.xMin, hole.yMin, hole.xMin, hole.yMax), Rect.MinMaxRect(hole.xMax, hole.yMin, area.xMax, hole.yMax) })
            {
                if (r.width < 0.01f || r.height < 0.01f) continue;
                Look.Ground(root, r, 0, top, "Floor");
                Shapes.Box(root, V(r.center.x, -0.26f, r.center.y), V(r.width, 0.5f, r.height), side, "Slab");
            }
        }

        static Rect WellHole(Vector3 top, Vector3 dir)
        {
            var end = top + dir * WellRun; var s = Way.Right(dir) * 1.75f;
            return Rect.MinMaxRect(Mathf.Min(top.x, end.x) - Mathf.Abs(s.x), Mathf.Min(top.z, end.z) - Mathf.Abs(s.z), Mathf.Max(top.x, end.x) + Mathf.Abs(s.x), Mathf.Max(top.z, end.z) + Mathf.Abs(s.z));
        }

        /// A pair of escalators going down through the floor from 'top' (world) along dir: down on the right, up on the left.
        void StairWell(Kit k, Vector3 top, Vector3 dir, string sign, string color, float high = 0, bool rails = true)
        {
            var steel = Shapes.Mat(Shapes.Hex("#C7CCD3"), 0.75f); var dark = Shapes.Mat(Shapes.Hex("#2B313A"), 0.5f); var glass = Shapes.Mat(Shapes.Hex("#A9CBDD"), 0.95f);
            var tile = Look.Tile("#D9D5CB", "#BFB9AC", 1); var glow = Shapes.Glow(Shapes.Hex("#FFF3DC"));
            var side = Way.Right(dir); float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, low = high - WellDrop; var face = Quaternion.Euler(0, yaw, 0);
            Vector3 Q(float s, float y, float d) => top + side * s + dir * d + Vector3.up * y;
            var tilt = face * Quaternion.Euler(Mathf.Atan2(WellDrop, WellRun) * Mathf.Rad2Deg, 0, 0); float len = Mathf.Sqrt(WellRun * WellRun + WellDrop * WellDrop), midY = (high + low) / 2;
            foreach (var s in new[] { -1.85f, 1.85f })
            {
                k.Box(tile, Q(s, midY - 0.3f, WellRun / 2), V(0.2f, WellDrop + 0.6f, WellRun), yaw, 0.5f);
                k.Box(glow, Q(s * 0.94f, midY + 1.6f, WellRun / 2), V(0.05f, 0.1f, len * 0.9f), tilt, Vector2.one, true, true);
            }
            k.Box(dark, Q(0, low - 0.05f, WellRun + 0.4f), V(3.8f, 0.1f, 2.4f), yaw, 0.5f);
            k.Box(dark, Q(0, midY - 0.5f, WellRun / 2), V(3.6f, 0.12f, len), tilt, Vector2.one * 0.5f, true, true);
            if (rails)
            {
                // Looking down you see the platform's tiled wall and its lights.
                k.Box(tile, Q(0, low + 1.4f, WellRun + 1.7f), V(3.8f, 3.4f, 0.2f), yaw, 0.5f); k.Box(Shapes.Mat(Shapes.Hex(color), 0.4f), Q(0, low + 1.5f, WellRun + 1.57f), V(3.7f, 0.9f, 0.05f), yaw, 0.5f);
                k.Box(glow, Q(0, low + 2.7f, WellRun + 1.55f), V(3.4f, 0.12f, 0.05f), yaw, 0.5f); k.Box(dark, Q(0, high - 0.6f, WellRun + 0.9f), V(3.8f, 0.2f, 1.8f), yaw, 0.5f, true, true);
                foreach (var s in new[] { -1.85f, 1.85f }) k.Box(tile, Q(s, low + 1.6f, WellRun + 0.9f), V(0.2f, 3.6f, 1.8f), yaw, 0.5f);
            }
            else k.Box(tile, Q(0, high + 1.2f, -0.8f), V(4, 3, 0.2f), yaw, 0.5f);
            foreach (var s in new[] { -1.62f, 0, 1.62f })
            {
                k.Box(steel, Q(s, midY - 0.1f, WellRun / 2), V(0.16f, 0.9f, len), tilt, Vector2.one * 0.5f, true, true);
                k.Box(dark, Q(s, midY + 0.95f, WellRun / 2), V(0.15f, 0.08f, len + 0.4f), tilt, Vector2.one * 0.5f, true, true);
                k.Box(glass, Q(s, midY + 0.55f, WellRun / 2), V(0.05f, 0.75f, len), tilt, Vector2.one * 0.5f, true, true);
            }
            if (rails)
            {
                foreach (var s in new[] { -2.0f, 2.0f }) { k.Box(glass, Q(s, high + 0.55f, WellRun / 2), V(0.05f, 1.0f, WellRun), yaw, 0.5f); k.Box(steel, Q(s, high + 1.1f, WellRun / 2), V(0.12f, 0.07f, WellRun + 0.2f), yaw, 0.5f); }
                k.Box(glass, Q(0, high + 0.55f, WellRun + 0.1f), V(4, 1.0f, 0.05f), yaw, 0.5f); k.Box(steel, Q(0, high + 1.1f, WellRun + 0.1f), V(4.1f, 0.07f, 0.12f), yaw, 0.5f);
                foreach (var s in new[] { -2.1f, 2.1f }) k.Box(dark, Q(s, high + 1.75f, -0.2f), V(0.22f, 3.5f, 0.22f), yaw, 0.5f);
                Sign(Q(0, high + 3.1f, -0.35f), yaw + 180, sign, color, 4.6f, 0.8f);
            }
            Motion.Steps(Q(0.81f, high, 0), WellRun, -WellDrop, true, yaw);           // down: the steps slide forward
            Motion.Steps(Q(-0.81f, high, 0), WellRun, -WellDrop, false, yaw);         // up: they slide back at you
            Rect Pad(float s) { var c = Q(s, 0, 0.3f); return new Rect(c.x - 0.75f, c.z - 0.75f, 1.5f, 1.5f); }
            Rect PadLow(float s) { var c = Q(s, 0, WellRun - 0.3f); return new Rect(c.x - 0.75f, c.z - 0.75f, 1.5f, 1.5f); }
            Stairs = new Well { Top = V(top.x, 0, top.z), Dir = dir, Side = side, High = high, Low = low, Down = Pad(0.81f), Up = PadLow(-0.81f) };
            if (rails)
            {
                // The hole itself is off limits, apart from the first step.
                var h = WellHole(top, dir);
                for (int x = Mathf.FloorToInt(h.xMin); x < Mathf.CeilToInt(h.xMax); x++)
                    for (int z = Mathf.FloorToInt(h.yMin); z < Mathf.CeilToInt(h.yMax); z++)
                        if (Vector3.Dot(V(x + 0.5f, 0, z + 0.5f) - V(top.x, 0, top.z), dir) > 1) Grid.Block(new Vector2Int(x, z));
                var g = new GameObject("Train escalator"); g.transform.SetParent(root, false); g.transform.position = Q(0, high, 1.2f);
                var b = g.AddComponent<BoxCollider>(); b.center = V(0, 0.9f, 0); b.size = V(3.8f, 2.4f, 3.8f);
                var at = Q(0.81f, 0, -0.3f) - O; at.y = 0;
                MakeThing(g, "trainstairs", "Escalator to the train", at, yaw).Add(new Act { Name = "Ride down to the train", Minutes = 0 });
            }
        }

        /// A moving walkway from a to b (local), 1.6 m wide, with glass sides.
        void Walkway(Kit k, Vector3 a, Vector3 b)
        {
            var steel = Shapes.Mat(Shapes.Hex("#C7CCD3"), 0.75f); var dark = Shapes.Mat(Shapes.Hex("#2B313A"), 0.5f); var glass = Shapes.Mat(Shapes.Hex("#A9CBDD"), 0.95f); var glow = Shapes.Glow(Shapes.Hex("#8FE3C0"));
            var d = b - a; float len = d.magnitude; d /= len; var s = Way.Right(d); float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; var mid = O + (a + b) / 2;
            foreach (var e in new[] { -0.86f, 0.86f })
            {
                k.Box(steel, mid + s * e + V(0, 0.1f, 0), V(0.18f, 0.2f, len), yaw, 0.5f); k.Box(glass, mid + s * e + V(0, 0.55f, 0), V(0.05f, 0.8f, len - 0.6f), yaw, 0.5f);
                k.Box(dark, mid + s * e + V(0, 0.98f, 0), V(0.14f, 0.09f, len), yaw, 0.5f); k.Box(glow, mid + s * e * 0.88f + V(0, 0.22f, 0), V(0.03f, 0.03f, len - 0.4f), yaw, 0.5f);
            }
            foreach (var end in new[] { a, b }) k.Box(steel, O + end + V(0, 0.015f, 0), V(1.6f, 0.03f, 1.2f), yaw, 0.5f);
            Motion.Steps(O + a, len, 0, true, yaw);
            var c0 = O + a - s * 0.8f; var c1 = O + b + s * 0.8f;
            Movers.Add((Rect.MinMaxRect(Mathf.Min(c0.x, c1.x), Mathf.Min(c0.z, c1.z), Mathf.Max(c0.x, c1.x), Mathf.Max(c0.z, c1.z)), d));
            // You get on and off at the ends, not over the sides.
            for (float t = 0.5f; t < len; t += 1)
                foreach (var e in new[] { -1f, 1f })
                {
                    var inC = HouseGrid.ToCell(O + a + d * t + s * e * 0.45f); var outC = HouseGrid.ToCell(O + a + d * t + s * e * 1.3f);
                    if (inC != outC && Mathf.Abs(inC.x - outC.x) + Mathf.Abs(inC.y - outC.y) == 1) Grid.SetWall(inC, outC, true);
                }
        }

        void Downlights(Kit k, float x0, float x1, float z0, float z1, float y, float every)
        {
            var glow = Shapes.Glow(Shapes.Hex("#FFF3DC"));
            for (float x = x0 + every / 2; x < x1; x += every) for (float z = z0 + every / 2; z < z1; z += every) k.Cyl(glow, P(x, y, z), 0.11f, 0.04f, 8);
        }

        // ---------- The shops ----------

        static readonly Dictionary<string, (string name, string color, string back)> ShopStyle = new Dictionary<string, (string, string, string)>
        {
            ["books"] = ("PAGE & PROP", "#5B3A29", "#6B4A35"), ["coffee"] = ("DAILY GRIND", "#7A4E33", "#3F5B4C"), ["burger"] = ("GATE GRILL", "#C8372D", "#E9E2D2"), ["noodle"] = ("NOODLE RUNWAY", "#B5322B", "#2B2B33"),
            ["taco"] = ("TACO TARMAC", "#D9822B", "#2F8F8A"), ["donut"] = ("HOLE IN ONE DONUTS", "#D95F8C", "#F3D7E0"), ["candy"] = ("SUGAR RUSH", "#7C3AED", "#F4E9F7"), ["maple"] = ("MAPLE MADE", "#8E2F24", "#C79B6D"),
            ["toys"] = ("TINY WINGS", "#2B6CB0", "#F2C84B"), ["duty"] = ("DUTY FREE", "#1C2A44", "#E8E4DC"), ["spa"] = ("CLOUD NINE SPA", "#3F7E77", "#CFE0DA"), ["bar"] = ("RUNWAY BAR", "#1F3A3A", "#26433F"), ["lounge"] = ("MAPLE CLUB", "#5B2333", "#3A2A24"),
        };

        /// A walk-up shop, open at the front: x0..x1 wide and 7 deep, its front at local z 'front', going back along dir (+1 north, -1 south).
        void Shop(Kit k, string kind, float x0, float x1, float front, int dir)
        {
            var (name, color, backHex) = Id == "airport" ? AwayShop(kind) : ShopStyle[kind];
            float w = x1 - x0, mid = (x0 + x1) / 2, face = dir > 0 ? 180 : 0; const float d = 7, h = 3.5f;
            Vector3 Q(float x, float y, float v) => P(x0 + x, y, front + dir * v);
            Material M(string hex, float s = 0.4f) => Shapes.Mat(Shapes.Hex(hex), s);
            var trim = M(color); var back = Look.Paint(backHex); var wood = Look.Wood("#A9774B", 1); var steel = M("#C7CCD3", 0.75f); var dark = M("#22262D", 0.5f); var cream = M("#F2EDE2", 0.3f); var glow = Shapes.Glow(Shapes.Hex("#FFE9C4"));
            var rng = new System.Random(kind.GetHashCode2() + (int)x0 * 7 + (int)O.x);
            string Any(params string[] c) => c[rng.Next(c.Length)];
            Look.Ground(root, Rect.MinMaxRect(O.x + x0, O.z + Mathf.Min(front, front + dir * d), O.x + x1, O.z + Mathf.Max(front, front + dir * d)), 0.006f, kind == "books" || kind == "lounge" || kind == "maple" ? Look.Wood("#9B7048", 1) : kind == "spa" ? Look.Carpet("#9FB8B0") : Look.Tile(kind == "noodle" || kind == "bar" ? "#4A4D52" : "#E8E3D8", kind == "burger" ? "#C8372D" : "#B9B3A6", 1), name + " floor");
            k.Box(back, Q(w / 2, h / 2, d - 0.1f), V(w, h, 0.2f), 0, 0.5f);
            foreach (var x in new[] { 0.1f, w - 0.1f }) k.Box(back, Q(x, h / 2, d / 2), V(0.2f, h, d), 0, 0.5f);
            k.Box(cream, Q(w / 2, h + 0.05f, d / 2), V(w, 0.1f, d), 0, 0.5f, true, true);
            k.Box(trim, Q(w / 2, h + 0.35f, 0.1f), V(w, 0.9f, 0.3f), 0, 0.5f, true, true); k.Box(glow, Q(w / 2, h - 0.12f, 0.12f), V(w - 0.6f, 0.05f, 0.1f), 0, 0.5f, true, true);
            Sign(Q(w / 2, h + 0.36f, -0.12f), face, name, color, Mathf.Min(w - 1, name.Length * 0.62f + 0.8f), 0.72f);
            for (float x = 1.4f; x < w; x += 2.2f) foreach (var v in new[] { 1.6f, 4.2f }) k.Cyl(glow, Q(x, h - 0.03f, v), 0.1f, 0.03f, 8);
            foreach (var x in new[] { 0.15f, w - 0.15f }) k.Box(trim, Q(x, h / 2, 0.1f), V(0.3f, h, 0.3f), 0, 0.5f);
            // The side walls: timber fins and lit posters facing the gates, framed pictures and a rail inside.
            foreach (int e in new[] { 0, 1 })
            {
                float wall = e == 0 ? 0 : w, o = e == 0 ? -1 : 1;
                bool shared = IsConcourse && Mathf.Abs(x0 + wall - 66) < 0.1f;      // two shops back to back
                for (int i = 0; i < 22 && !shared; i++) k.Box(Look.Wood("#B98A5E", 1), Q(wall + o * 0.05f, h / 2, 0.35f + i * 0.3f), V(0.1f, h - 0.1f, 0.12f), 0, 0.5f);
                for (int i = 0; i < 2; i++)
                {
                    float v = 1.9f + i * 3; string a = Any("#C8573A", "#2B5D8A", "#3F6B4A", "#D9A441", "#5E4B8B"); 
                    if (!shared)
                    {
                        k.Box(dark, Q(wall + o * 0.14f, 1.75f, v), V(0.1f, 2.5f, 1.7f), 0, 0.5f); k.Box(Shapes.Glow(Shapes.Hex(a)), Q(wall + o * 0.2f, 1.75f, v), V(0.02f, 2.3f, 1.5f), 0, 0.5f);
                        k.Box(Shapes.Glow(Shapes.Hex("#F6F1E4")), Q(wall + o * 0.215f, 0.95f, v), V(0.02f, 0.6f, 1.5f), 0, 0.5f); k.Box(Shapes.Glow(Shapes.Hex("#F2D9A0")), Q(wall + o * 0.215f, 2.3f, v + 0.2f), V(0.02f, 0.45f, 0.45f), 45, 0.5f); for (int r = 0; r < 3; r++) k.Box(dark, Q(wall + o * 0.23f, 1.1f - r * 0.13f, v), V(0.01f, 0.05f, 1.1f - r * 0.25f), 0, 0.5f);
                    }
                    if (kind != "lounge") { k.Box(wood, Q(wall - o * 0.23f, 2.0f, 1.8f + i * 2.4f), V(0.06f, 1.1f, 1.5f), 0, 0.5f); k.Box(M(Any("#F2EDE2", "#D9C7A0", "#BFD3D9")), Q(wall - o * 0.27f, 2.0f, 1.8f + i * 2.4f), V(0.02f, 0.95f, 1.35f), 0, 0.5f); k.Box(trim, Q(wall - o * 0.285f, 1.85f, 1.8f + i * 2.4f), V(0.02f, 0.4f, 0.8f), 0, 0.5f); }
                }
                k.Box(wood, Q(wall - o * 0.23f, 1.05f, d / 2), V(0.06f, 0.1f, d - 0.3f), 0, 0.5f); k.Box(trim, Q(wall - o * 0.22f, 0.5f, d / 2), V(0.04f, 1.0f, d - 0.3f), 0, 0.5f);
            }

            void Block2(float xa, float xb, float va, float vb) { for (float x = xa; x < xb; x += 0.5f) for (float v = va; v < vb; v += 0.5f) { var c = HouseGrid.ToCell(Q(Mathf.Min(x + 0.25f, xb - 0.05f), 0, Mathf.Min(v + 0.25f, vb - 0.05f))); if (Grid.Walkable(c)) Grid.Block(c); } }
            // A counter with a top, an apron panel and a till, someone behind it.
            void Counter(float xa, float xb, float v, Material body, Material top, string clerk)
            {
                k.Block(body, Q((xa + xb) / 2, 0, v), V(xb - xa, 1.02f, 0.7f), 0, 0.5f); k.Box(top, Q((xa + xb) / 2, 1.06f, v), V(xb - xa + 0.2f, 0.08f, 0.9f), 0, 0.5f); k.Box(dark, Q((xa + xb) / 2, 0.06f, v - 0.36f), V(xb - xa, 0.12f, 0.03f), 0, 0.5f);
                k.Box(dark, Q(xb - 0.7f, 1.25f, v), V(0.4f, 0.3f, 0.08f), 12, 0.5f); k.Box(Shapes.Glow(Shapes.Hex("#BFE3F5")), Q(xb - 0.7f, 1.26f, v + 0.05f), V(0.34f, 0.24f, 0.02f), 12, 0.5f);
                Block2(xa, xb, v - 0.5f, v + 0.5f);
                if (clerk != null) Person("shop" + kind + x0, "Clerk", clerk, 1 + rng.Next(4), rng.Next(6), rng.Next(8), rng.Next(4), Q((xa + xb) / 2 - 0.4f, 0, v + 1.1f) - O, face, false);
            }
            // Lit menu boards over the back.
            void Menus(int n, string hex) { for (int i = 0; i < n; i++) { float x = w / 2 + (i - (n - 1) / 2f) * 2.1f; k.Box(dark, Q(x, 2.75f, d - 0.35f), V(1.95f, 0.95f, 0.08f), 0, 0.5f); k.Box(Shapes.Glow(Shapes.Hex(hex)), Q(x, 2.75f, d - 0.41f), V(1.8f, 0.8f, 0.02f), 0, 0.5f); for (int r = 0; r < 4; r++) { k.Box(cream, Q(x - 0.3f, 3.0f - r * 0.17f, d - 0.43f), V(0.8f, 0.05f, 0.01f), 0, 0.5f); k.Box(trim, Q(x + 0.6f, 3.0f - r * 0.17f, d - 0.43f), V(0.25f, 0.05f, 0.01f), 0, 0.5f); } } }
            // A wall shelf run; 'item' fills each slot.
            void Shelves(int rows, float y0, float gap, float step, System.Action<Vector3> item)
            {
                for (int r = 0; r < rows; r++) { k.Box(wood, Q(w / 2, y0 + r * gap - 0.03f, d - 0.42f), V(w - 0.6f, 0.05f, 0.42f), 0, 0.5f); for (float x = 0.5f; x < w - 0.5f; x += step) item(Q(x, y0 + r * gap, d - 0.42f)); }
                for (float x = 0.3f; x <= w - 0.2f; x += (w - 0.6f) / 4) k.Box(wood, Q(x, (y0 + rows * gap) / 2, d - 0.42f), V(0.05f, y0 + rows * gap, 0.42f), 0, 0.5f);
                Block2(0.2f, w - 0.2f, d - 0.7f, d);
            }
            void Stool(float x, float v) { k.Cyl(steel, Q(x, 0, v), 0.05f, 0.68f, 8); k.Cyl(trim, Q(x, 0.68f, v), 0.21f, 0.08f, 12); }
            void Pendant(float x, float v, string hex) { k.Box(dark, Q(x, h - 0.45f, v), V(0.02f, 0.9f, 0.02f), 0, 0.5f); k.Cyl(M(hex), Q(x, h - 1.15f, v), 0.26f, 0.26f, 12, true, 0.5f, 0.08f); k.Cyl(glow, Q(x, h - 1.17f, v), 0.12f, 0.03f, 8); }

            switch (kind)
            {
                case "books":
                    Shelves(5, 0.5f, 0.52f, 0.13f, p => { float t = 0.28f + (float)rng.NextDouble() * 0.14f; k.Box(M(Any("#8A3B2A", "#26394F", "#3E6B4F", "#C49A4A", "#E9E1D3", "#5E4B8B", "#2F3542"), 0.25f), p + V(0, t / 2, 0), V(0.05f + (float)rng.NextDouble() * 0.05f, t, 0.24f), 0, 0.5f); });
                    for (int i = 0; i < 2; i++) { float x = w * (0.28f + i * 0.44f); k.Block(wood, Q(x, 0, 2.6f), V(2.2f, 0.75f, 1.1f), 0, 0.5f); for (int b = 0; b < 15; b++) k.Box(M(Any("#D9534F", "#F2C84B", "#4F7CC7", "#F4F1EA", "#3F8F7A")), Q(x - 0.85f + (b % 5) * 0.42f, 0.79f + (b / 5) * 0.01f, 2.3f + (b / 5) * 0.32f), V(0.3f, 0.07f + rng.Next(3) * 0.05f, 0.24f), rng.Next(-8, 8), 0.5f); Block2(x - 1.1f, x + 1.1f, 2.0f, 3.2f); }
                    Counter(w - 3.4f, w - 0.8f, 4.6f, wood, cream, "Casual3_Female"); break;
                case "coffee":
                    Menus(3, "#2A211B"); Counter(1.2f, w - 1.2f, 3.2f, wood, M("#3A3F45", 0.6f), "Worker_Female");
                    k.Block(steel, Q(w / 2 + 1.6f, 1.1f, 3.3f), V(1.1f, 0.55f, 0.55f), 0, 0.5f); foreach (var dx in new[] { -0.3f, 0.3f }) k.Tube(dark, Q(w / 2 + 1.6f + dx, 1.4f, 3.0f), Q(w / 2 + 1.6f + dx, 1.4f, 2.8f), 0.05f, 8); k.Cyl(M("#5A3A24"), Q(w / 2 + 0.6f, 1.1f, 3.3f), 0.17f, 0.5f, 12, true, 0.5f, 0.24f);
                    for (int i = 0; i < 12; i++) k.Cyl(cream, Q(w / 2 + 1.2f + (i % 6) * 0.15f, 1.65f + i / 6 * 0.13f, 3.3f), 0.06f, 0.12f, 8);
                    k.Box(M("#BFD8E0", 0.95f), Q(2.6f, 1.36f, 3.2f), V(2.0f, 0.06f, 0.7f), 0, 0.5f); for (int i = 0; i < 14; i++) k.Dome(M(Any("#C98F4E", "#8A5A2E", "#E2B777")), Q(1.8f + (i % 7) * 0.27f, 1.1f, 3.05f + i / 7 * 0.28f), 0.11f, 0.09f, 8, 3);
                    foreach (var x in new[] { 0.28f, 0.5f, 0.72f }) Pendant(w * x, 2.9f, "#3F5B4C"); for (int i = 0; i < 6; i++) Stool(1.6f + i * (w - 3.2f) / 5, 2.2f); break;
                case "burger":
                case "taco":
                    Menus(4, kind == "taco" ? "#1F4F4C" : "#3A1512"); Counter(1.0f, w - 1.0f, 3.0f, kind == "taco" ? M("#F0E3C8") : trim, steel, kind == "taco" ? "Casual2_Male" : "Worker_Male");
                    k.Block(steel, Q(w / 2, 0, d - 0.9f), V(w - 2, 0.95f, 0.9f), 0, 0.5f); k.Box(dark, Q(w * 0.35f, 0.98f, d - 0.9f), V(2.2f, 0.05f, 0.7f), 0, 0.5f); k.Box(steel, Q(w * 0.35f, 2.0f, d - 0.8f), V(2.8f, 0.45f, 0.9f), 0, 0.5f, true, true); k.Box(steel, Q(w * 0.35f, 2.85f, d - 0.6f), V(0.7f, 1.3f, 0.5f), 0, 0.5f);
                    for (int i = 0; i < 8; i++) { var p = Q(w * 0.35f - 0.8f + (i % 4) * 0.5f, 1.02f, d - 1.05f + i / 4 * 0.3f); if (kind == "taco") k.Tube(M("#E8C06A"), p, p + V(0.2f, 0, 0), 0.07f, 8); else { k.Cyl(M("#5A3320"), p, 0.12f, 0.04f, 12); k.Dome(M("#D9A050"), p + V(0, 0.05f, 0), 0.12f, 0.08f, 10, 3); } }
                    for (int i = 0; i < 5; i++) { float x = 1.8f + i * (w - 4.4f) / 4; k.Box(M(kind == "taco" ? "#D9822B" : "#C8372D"), Q(x, 1.12f, 2.9f), V(0.5f, 0.03f, 0.36f), 0, 0.5f); k.Cyl(cream, Q(x + 0.14f, 1.13f, 2.9f), 0.06f, 0.2f, 8, true, 0.5f, 0.075f); k.Box(M("#F2C84B"), Q(x - 0.1f, 1.19f, 2.9f), V(0.14f, 0.12f, 0.1f), 0, 0.5f); }
                    for (int i = 0; i < 9; i++) k.Box(i % 2 == 0 ? trim : cream, Q(0.6f + i * (w - 1.2f) / 8, h - 0.35f, 1.0f), V((w - 1.2f) / 8, 0.05f, 1.4f), Quaternion.Euler(dir * -18, 0, 0), Vector2.one, true, true); break;
                case "noodle":
                    Menus(3, "#5A1613"); Counter(1.0f, w - 1.0f, 2.8f, Look.Wood("#3A2A20", 1), Look.Wood("#8A5A38", 1), "Suit_Male"); k.Block(steel, Q(w / 2, 0, d - 0.9f), V(w - 2, 0.95f, 0.8f), 0, 0.5f);
                    for (int i = 0; i < 4; i++) { var p = Q(w * 0.25f + i * 1.0f, 0.95f, d - 0.9f); k.Cyl(steel, p, 0.32f, 0.42f, 14); k.Disc(M("#C98F4E", 0.8f), p + V(0, 0.43f, 0), 0.29f, 14); }
                    for (int i = 0; i < 6; i++) { var p = Q(1.9f + i * (w - 4.6f) / 5, 1.1f, 2.7f); k.Cyl(M("#B5322B", 0.7f), p, 0.1f, 0.12f, 12, true, 0.5f, 0.19f); k.Disc(M("#E2B777"), p + V(0, 0.125f, 0), 0.17f, 12); k.Tube(wood, p + V(-0.12f, 0.15f, 0.05f), p + V(0.2f, 0.2f, 0.1f), 0.012f, 5); Stool(1.9f + i * (w - 4.6f) / 5, 1.8f); }
                    for (int i = 0; i < 6; i++) { var p = Q(1.2f + i * (w - 2.4f) / 5, h - 0.95f, 1.2f); k.Cyl(Shapes.Glow(Shapes.Hex("#F0563F")), p, 0.2f, 0.34f, 12, true, 0.5f, 0.2f); k.Cyl(dark, p + V(0, 0.34f, 0), 0.12f, 0.06f, 10); k.Cyl(dark, p - V(0, 0.05f, 0), 0.12f, 0.05f, 10); k.Box(dark, p + V(0, 0.65f, 0), V(0.02f, 0.55f, 0.02f), 0, 0.5f); } break;
                case "donut":
                    Menus(2, "#8C2F55"); Counter(1.0f, w - 1.0f, 3.0f, M("#F7F3EC"), trim, "Casual2_Female");
                    Shelves(4, 0.9f, 0.45f, 0.34f, p => { var c = M(Any("#E58BAE", "#7A4526", "#F2D9A0", "#F7F3EC", "#8FD0C8")); for (int s = 0; s < 8; s++) { float a = s * Mathf.PI / 4, b = (s + 1) * Mathf.PI / 4; k.Tube(c, p + V(Mathf.Cos(a) * 0.08f, 0.14f + Mathf.Sin(a) * 0.08f, -dir * 0.12f), p + V(Mathf.Cos(b) * 0.08f, 0.14f + Mathf.Sin(b) * 0.08f, -dir * 0.12f), 0.045f, 5, false); } });
                    foreach (var x in new[] { 0.3f, 0.5f, 0.7f }) Pendant(w * x, 2.6f, "#D95F8C"); break;
                case "candy":
                    Shelves(5, 0.4f, 0.55f, 0.36f, p => { var c = M(Any("#E5484D", "#F2C94C", "#3DDC97", "#4F9BE8", "#B05CC8", "#F28C3B"), 0.8f); k.Cyl(c, p, 0.13f, 0.3f, 10); k.Cyl(steel, p + V(0, 0.3f, 0), 0.12f, 0.05f, 10); });
                    for (int i = 0; i < 3; i++) { var p = Q(w * (0.2f + i * 0.24f), 0, 2.4f); k.Cyl(M(Any("#E5484D", "#7C3AED", "#F2C94C")), p, 0.55f, 0.7f, 16); k.Cyl(cream, p + V(0, 0.7f, 0), 0.6f, 0.05f, 16); for (int c = 0; c < 9; c++) { float a = c * 0.7f; var q = p + V(Mathf.Cos(a) * 0.34f, 0.75f, Mathf.Sin(a) * 0.34f); k.Box(cream, q + V(0, 0.18f, 0), V(0.015f, 0.36f, 0.015f), 0, 0.5f); k.Tube(M(Any("#E5484D", "#F2C94C", "#4F9BE8", "#B05CC8")), q + V(0, 0.42f, -0.02f), q + V(0, 0.42f, 0.02f), 0.11f, 12); } Block2(w * (0.2f + i * 0.24f) - 0.6f, w * (0.2f + i * 0.24f) + 0.6f, 1.8f, 3.0f); }
                    Counter(w - 3.2f, w - 0.8f, 4.4f, trim, cream, "Casual_Male"); break;
                case "maple":
                    Shelves(3, 0.5f, 0.6f, 0.5f, p => { var c = M(Any("#8E2F24", "#26394F", "#3E6B4F", "#E9E1D3", "#C49A4A"), 0.1f); for (int s = 0; s < 4; s++) k.Box(c, p + V(0, 0.05f + s * 0.09f, 0), V(0.4f, 0.08f, 0.32f), 0, 0.5f); });
                    for (int r = 0; r < 2; r++) { float x = w * (0.26f + r * 0.36f); k.Tube(steel, Q(x - 1.1f, 1.55f, 2.7f), Q(x + 1.1f, 1.55f, 2.7f), 0.03f, 8); foreach (var dx in new[] { -1.1f, 1.1f }) k.Box(steel, Q(x + dx, 0.78f, 2.7f), V(0.05f, 1.55f, 0.5f), 0, 0.5f); for (int t = 0; t < 16; t++) { var c = M(Any("#8E2F24", "#26394F", "#3E6B4F", "#E9E1D3", "#7A7F88", "#C49A4A"), 0.1f); k.Box(c, Q(x - 0.98f + t * 0.13f, 1.12f, 2.7f), V(0.05f, 0.72f, 0.46f), rng.Next(-6, 6), 0.5f); k.Box(c, Q(x - 0.98f + t * 0.13f, 1.36f, 2.7f), V(0.05f, 0.18f, 0.72f), rng.Next(-6, 6), 0.5f); } Block2(x - 1.2f, x + 1.2f, 2.3f, 3.1f); }
                    Counter(w - 3.0f, w - 0.8f, 4.6f, wood, cream, "Casual3_Female"); break;
                case "toys":
                    Shelves(4, 0.5f, 0.62f, 0.62f, p => { var c = M(Any("#C8372D", "#2B6CB0", "#F2C84B", "#F4F4F2", "#3F8F7A"), 0.6f); if (rng.Next(3) > 0) { k.Tube(c, p + V(-0.2f, 0.18f, 0), p + V(0.2f, 0.18f, 0), 0.055f, 8); k.Box(c, p + V(0.02f, 0.17f, 0), V(0.1f, 0.02f, 0.4f), 0, 0.5f); k.Box(c, p + V(-0.18f, 0.27f, 0), V(0.07f, 0.13f, 0.02f), 0, 0.5f); k.Box(dark, p + V(0, 0.07f, 0), V(0.03f, 0.14f, 0.03f), 0, 0.5f); } else { var fur = M("#A9774B", 0.1f); k.Dome(fur, p, 0.17f, 0.22f, 10, 4); k.Dome(fur, p + V(0.12f, 0.12f, -dir * 0.05f), 0.1f, 0.13f, 8, 3); k.Box(dark, p + V(0.2f, 0.16f, -dir * 0.1f), V(0.04f, 0.03f, 0.04f), 0, 0.5f); } });
                    { var c = Q(w * 0.32f, 2.3f, 2.6f); k.Tube(M("#C8372D", 0.6f), c - V(1.3f, 0, 0), c + V(1.3f, 0, 0), 0.24f, 12, true, 0.12f); k.Box(M("#F4F4F2"), c + V(0.1f, 0.28f, 0), V(0.5f, 0.06f, 3.0f), 0, 0.5f, true, true); k.Box(M("#F4F4F2"), c + V(0.1f, -0.28f, 0), V(0.5f, 0.06f, 2.6f), 0, 0.5f, true, true); foreach (var dz in new[] { -1.1f, 1.1f }) k.Box(dark, c + V(0.1f, 0, dz), V(0.04f, 0.56f, 0.04f), 0, 0.5f); k.Box(M("#C8372D"), c + V(1.2f, 0.25f, 0), V(0.3f, 0.45f, 0.04f), 0, 0.5f); k.Box(dark, c + V(0, 0.75f, 0), V(0.015f, 0.9f, 0.015f), 0, 0.5f); }
                    Counter(w - 3.2f, w - 0.8f, 4.2f, trim, M("#F2C84B"), "Casual_Male"); break;
                case "duty":
                    Shelves(4, 0.6f, 0.58f, 0.3f, p => { var c = M(Any("#C49A4A", "#8FB9D2", "#D9A5B5", "#B7D0B0", "#2F3542"), 0.9f); if (rng.Next(2) == 0) { k.Box(c, p + V(0, 0.11f, 0), V(0.15f, 0.22f, 0.1f), 0, 0.5f); k.Box(dark, p + V(0, 0.26f, 0), V(0.06f, 0.08f, 0.06f), 0, 0.5f); } else { k.Cyl(c, p, 0.055f, 0.26f, 8); k.Cyl(M("#C49A4A", 0.8f), p + V(0, 0.26f, 0), 0.025f, 0.12f, 6); } });
                    for (int i = 0; i < 3; i++) { var p = Q(w * (0.2f + i * 0.24f), 0, 2.5f); k.Block(M("#F4F1EA", 0.7f), p, V(1.5f, 0.9f, 0.9f), 0, 0.5f); k.Box(glow, p + V(0, 0.92f, 0), V(1.4f, 0.03f, 0.8f), 0, 0.5f); for (int b = 0; b < 8; b++) { var q = p + V(-0.55f + (b % 4) * 0.36f, 0.94f, -0.2f + b / 4 * 0.4f); k.Box(M(Any("#C49A4A", "#8FB9D2", "#D9A5B5", "#5E4B8B"), 0.9f), q + V(0, 0.1f, 0), V(0.14f, 0.2f, 0.1f), 0, 0.5f); k.Cyl(dark, q + V(0, 0.2f, 0), 0.03f, 0.07f, 6); } Block2(w * (0.2f + i * 0.24f) - 0.8f, w * (0.2f + i * 0.24f) + 0.8f, 2.0f, 3.0f); }
                    Counter(w - 3.2f, w - 0.8f, 4.6f, M("#1C2A44"), M("#C49A4A", 0.8f), "Suit_Female"); break;
                case "spa":
                    for (int i = 0; i < 5; i++) { float x = 1.5f + i * (w - 3) / 4; var l = M("#5A4036", 0.35f); k.Box(l, Q(x, 0.42f, 4.6f), V(0.7f, 0.18f, 0.8f), 0, 0.5f); k.Box(l, Q(x, 0.95f, 5.15f), V(0.7f, 1.1f, 0.2f), Quaternion.Euler(dir * 20, 0, 0), Vector2.one, true, true); k.Box(l, Q(x, 0.3f, 3.95f), V(0.6f, 0.16f, 0.7f), Quaternion.Euler(dir * -25, 0, 0), Vector2.one, true, true); foreach (var dx in new[] { -0.42f, 0.42f }) k.Block(l, Q(x + dx, 0, 4.7f), V(0.16f, 0.65f, 0.9f), 0, 0.5f); Block2(x - 0.5f, x + 0.5f, 3.6f, 5.4f); }
                    for (int i = 0; i < 24; i++) k.Box(Look.Wood("#C8A678", 1), Q(0.6f + i * (w - 1.2f) / 23, 2.1f, d - 0.25f), V(0.12f, 2.7f, 0.08f), 0, 0.5f); Counter(w - 2.8f, w - 0.8f, 1.6f, cream, wood, "Suit_Female"); break;
                case "bar":
                    Counter(1.4f, w - 1.4f, 3.0f, Look.Wood("#4A3226", 1), M("#C49A4A", 0.8f), "Suit_Male"); Shelves(3, 1.1f, 0.6f, 0.2f, p => { float t = 0.28f + (float)rng.NextDouble() * 0.1f; var c = M(Any("#8A3B2A", "#C49A4A", "#3E6B4F", "#E9E1D3", "#4F6F94"), 0.9f); k.Cyl(c, p, 0.05f, t, 8); k.Cyl(c, p + V(0, t, 0), 0.02f, 0.1f, 6); });
                    for (int i = 0; i < 7; i++) { Stool(2 + i * (w - 4) / 6, 2.0f); if (i % 2 == 0) Pendant(2 + i * (w - 4) / 6, 3.0f, "#C49A4A"); } break;
                case "lounge":
                    k.Box(M("#A9CBDD", 0.95f), Q(w * 0.32f, 0.55f, 0.15f), V(w * 0.6f, 1.1f, 0.06f), 0, 0.5f); k.Box(M("#C49A4A", 0.8f), Q(w * 0.32f, 1.13f, 0.15f), V(w * 0.6f, 0.06f, 0.1f), 0, 0.5f);
                    for (int i = 0; i < 6; i++) { float x = 1.4f + (i % 3) * 3.0f, v = i < 3 ? 2.0f : 5.0f; var l = M(i % 2 == 0 ? "#7A4A32" : "#5B2333", 0.3f); k.Box(l, Q(x, 0.35f, v), V(0.85f, 0.35f, 0.8f), 0, 0.5f); k.Box(l, Q(x, 0.75f, v + 0.36f), V(0.85f, 0.7f, 0.18f), 0, 0.5f); foreach (var dx in new[] { -0.46f, 0.46f }) k.Box(l, Q(x + dx, 0.48f, v), V(0.14f, 0.6f, 0.86f), 0, 0.5f); k.Cyl(M("#C49A4A", 0.8f), Q(x + 1.1f, 0, v), 0.04f, 0.5f, 8); k.Cyl(M("#F2EDE2", 0.7f), Q(x + 1.1f, 0.5f, v), 0.3f, 0.04f, 14); Block2(x - 0.6f, x + 1.4f, v - 0.5f, v + 0.5f); }
                    Counter(w - 3.2f, w - 0.9f, 2.4f, Look.Wood("#4A3226", 1), M("#C49A4A", 0.8f), "Suit_Female"); for (int i = 0; i < 3; i++) Pendant(2.4f + i * 3, 3.4f, "#C49A4A"); break;
            }
            var g = Group(name, Q(w / 2, 0, 3.2f) - O); var bx = g.AddComponent<BoxCollider>(); bx.center = V(0, 1.4f, 0); bx.size = V(w - 0.8f, 2.8f, 5);
            var thing = MakeThing(g, "airshop" + kind + (int)x0, Nice(name), Q(kind == "spa" ? w / 2 : Mathf.Max(w / 2, w - 2), 0, kind == "books" || kind == "candy" || kind == "maple" || kind == "toys" || kind == "duty" ? 0.6f : kind == "spa" ? 2.6f : kind == "lounge" ? 1.2f : 1.2f) - O, dir > 0 ? 0 : 180);
            if (kind == "spa") { thing.Seat = Q(w / 2, 0, 4.55f); thing.SeatYaw = face; thing.SeatHeight = 0.5f; }
            if (kind == "lounge") { thing.Seat = Q(1.4f + 3, 0, 1.95f); thing.SeatYaw = face; thing.SeatHeight = 0.5f; }
            Shops.Add((kind, thing));
        }

        static string Nice(string caps) { var s = ""; bool up = true; foreach (char c in caps) { s += up ? c : char.ToLower(c); up = c == ' '; } return s; }

        // ---------- A concourse ----------

        float VaultY(float z) { float t = Mathf.Clamp(z / ConD * 2 - 1, -1, 1); return 6 + 5.2f * Mathf.Sqrt(1 - t * t * 0.96f) - 0.9f; }

        System.Collections.IEnumerator ConcourseSteps()
        {
            int n = Letter;
            Air = new AirStyle { Name = "MAPLE INTERNATIONAL", Code = "MPL", Accent = ConMain[n], Accent2 = ConMain[n] };
            S = O; entryAt = O + V(66, 0, 20); centerAt = O + V(66, 0, 15);
            Motion = root.gameObject.AddComponent<HallMoves>(); Motion.Set(this);
            Upper = null;
            Material M(string hex, float s = 0.4f) => Shapes.Mat(Shapes.Hex(hex), s);
            var main = M(ConMain[n]); var soft = M(ConSoft[n], 0.2f); var white = M("#ECEBE6", 0.45f); var steel = M("#C7CCD3", 0.75f); var dark = M("#2B313A", 0.5f); var wood = Look.Wood(n == 1 ? "#C9B79A" : "#B98A5E", 1); var glow = Shapes.Glow(Shapes.Hex("#FFF6E6")); var skyGlow = Shapes.Glow(Shapes.Hex("#DDEBF2"));
            var k = new Kit();
            var top = O + V(61.2f, 0, 15);
            FloorWithHole(new Rect(O.x, O.z, W, D), WellHole(top, Vector3.right), Look.Tile(ConFloor[n], "#B7B0A2", 0.35f), dark);
            // Bands of the concourse's color underfoot, a river of it down each side.
            for (int i = 0; i < 66; i++) { float x = 1 + i * 2, o = Mathf.Sin(i * 0.42f + n) * 0.7f; k.Box(i % 5 == 0 ? main : soft, P(x, 0.008f, 10.4f + o), V(2.02f, 0.008f, 0.7f), Mathf.Cos(i * 0.42f + n) * -9, 0.5f); k.Box(i % 5 == 2 ? main : soft, P(x, 0.008f, 19.6f - o), V(2.02f, 0.008f, 0.7f), Mathf.Cos(i * 0.42f + n) * 9, 0.5f); }
            foreach (var (z0, z1) in new[] { (0.4f, 9f), (21f, 29.6f) }) foreach (var (x0, x1) in new[] { (1f, 20f), (34f, 52f), (80f, 98f), (112f, 131f) }) Look.Ground(root, Rect.MinMaxRect(O.x + x0, O.z + z0, O.x + x1, O.z + z1), 0.005f, Look.Carpet(new[] { "#6E4A3C", "#34495E", "#475C4A" }[n]), "Gate carpet");

            // ----- The vault: a barrel of light with timber slats, white ribs every 6 m, clear glass down both sides.
            const int seg = 14;
            for (int s = 0; s < seg; s++)
            {
                float za = ConD * s / seg, zb = ConD * (s + 1) / seg, ya = VaultY(za), yb = VaultY(zb);
                bool lit = s == 4 || s == 9 || s == 6 || s == 7;
                k.Face(lit ? skyGlow : wood, P(0, yb, zb), P(0, ya, za), P(W, ya, za), P(W, yb, zb), Vector2.one * 0.5f);
                for (float x = 0; x <= W; x += 6) k.Tube(white, P(x, ya - 0.1f, za), P(x, yb - 0.1f, zb), 0.13f, 6, false);
                if (!lit) for (int q = 0; q < 2; q++) { float t = 0.3f + q * 0.4f; k.Box(M(ConSoft[n], 0.1f), P(W / 2, Mathf.Lerp(ya, yb, t) - 0.12f, Mathf.Lerp(za, zb, t)), V(W, 0.12f, 0.06f), 0, 0.5f, true, true); }
            }
            foreach (var z in new[] { -0.1f, ConD + 0.1f })
            {
                k.Box(white, P(W / 2, 0.35f, z), V(W, 0.7f, 0.25f), 0, 0.5f); k.Box(white, P(W / 2, 5.6f, z), V(W, 0.5f, 0.3f), 0, 0.5f); k.Box(steel, P(W / 2, 3.2f, z), V(W, 0.07f, 0.12f), 0, 0.5f);
                for (float x = 0; x <= W; x += 3) k.Box(x % 6 < 1 ? white : steel, P(x, 3, z), V(x % 6 < 1 ? 0.24f : 0.08f, 5.4f, 0.2f), 0, 0.5f);
            }
            foreach (var x in new[] { -0.15f, W + 0.15f }) { k.Box(M(ConSoft[n], 0.1f), P(x, 5.5f, D / 2), V(0.3f, 11, D), 0, 0.5f); float f = x < 0 ? 0.06f : -0.06f; for (int i = 0; i < 9; i++) { float a = i * 0.7f; k.Box(i % 2 == 0 ? main : wood, P(x + f * 3, 3 + Mathf.Sin(a) * 1.4f, 3 + i * 3), V(0.12f, 3.6f + Mathf.Cos(a), 2.4f), 0, 0.5f); } }

            // ----- Outside: the apron a floor below, jets nosed in, the next concourse and the mountains beyond.
            Look.Ground(root, new Rect(O.x - 180, O.z - 260, W + 360, 260 - 0.4f), -4.6f, M("#B9B6AE", 0.15f), "Apron"); Look.Ground(root, new Rect(O.x - 180, O.z + D + 0.4f, W + 360, 260), -4.6f, M("#B9B6AE", 0.15f), "Apron");
            var far = M("#8FB0C4", 0.9f); var roofC = M("#E7E6E1", 0.2f); var rock = M("#7E8FA3", 0.05f); var snow = M("#EEF2F5", 0.1f); var yellow = M("#F0C531", 0.3f);
            foreach (int s in new[] { -1, 1 })
            {
                float z = s < 0 ? -106 : D + 106;
                k.Block(far, P(W / 2, -4.6f, z), V(230, 9, 22), 0, 0.2f); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 6, b = (i + 1) * Mathf.PI / 6; k.Face(roofC, P(W / 2 - 116, 4.4f + Mathf.Sin(a) * 4, z - Mathf.Cos(a) * 12), P(W / 2 - 116, 4.4f + Mathf.Sin(b) * 4, z - Mathf.Cos(b) * 12), P(W / 2 + 116, 4.4f + Mathf.Sin(b) * 4, z - Mathf.Cos(b) * 12), P(W / 2 + 116, 4.4f + Mathf.Sin(a) * 4, z - Mathf.Cos(a) * 12), Vector2.one * 0.2f); }
                k.Box(yellow, P(W / 2, -4.57f, s < 0 ? -62 : D + 62), V(330, 0.02f, 0.4f), 0, 0.5f);
                var rm = new System.Random(40 + s); for (int i = 0; i < 12; i++) { float x = -170 + i * 40 + rm.Next(20), h = 34 + rm.Next(34), zz = s < 0 ? -250 : D + 250; k.Cyl(rock, P(x, -6, zz), 46, h, 7, false, 0.1f, 9); k.Cyl(snow, P(x, -6 + h * 0.62f, zz), 46 - 37 * 0.62f + 0.4f, h * 0.38f, 7, true, 0.1f, 9.3f); }
            }
            foreach (int s in new[] { -1, 1 }) root.gameObject.AddComponent<BridgeTraffic>().Set(this, -4.6f, s < 0 ? -62 : D + 62, W / 2, n + (s < 0 ? 0 : 1));
            root.gameObject.AddComponent<ApronCrew>().Set(this);
            yield return null;
            // ----- Eight gates: seats, a podium with its screen, and the door to the jet bridge.
            conStands.Clear();
            float[] gx = { 10.5f, 43, 89, 121.5f };
            var liveries = new[] { Jet.MapleAir, Jet.Skyline, Jet.AureliaAir, Jet.Nordvind };
            for (int g = 0; g < ConGates; g++)
            {
                bool north = g % 2 == 1; float x = gx[g / 2], dir = north ? 1 : -1, wallZ = north ? D : 0, face = north ? 180 : 0; string gate = "ABC"[n].ToString() + (g + 1);
                Vector3 G(float dx, float y, float dz) => P(x + dx, y, wallZ - dir * dz);
                int skip = n == 0 && g == 0 ? 2 : 0;      // fewer seats at A1, so there's room to walk through the bridge doors
                for (int row = 0; row < 3; row++)
                {
                    k.Box(dark, G(-3.4f + skip * 0.64f, 0.4f, 2.6f + row * 1.9f), V(7.4f - skip * 1.28f, 0.06f, 0.12f), 0, 0.5f);
                    for (int s = skip; s < 6; s++) { var p = G(-6.6f + s * 1.28f, 0, 2.6f + row * 1.9f); k.Box(s % 6 == 5 ? wood : main, p + V(0, 0.45f, 0), V(1.0f, 0.09f, 0.62f), 0, 0.5f); if (s % 6 != 5) k.Box(main, p + V(0, 0.82f, -dir * 0.3f), V(1.0f, 0.68f, 0.08f), Quaternion.Euler(-dir * 8, 0, 0), Vector2.one, true, true); foreach (var dx in new[] { -0.42f, 0.42f }) k.Box(steel, p + V(dx, 0.2f, 0), V(0.05f, 0.4f, 0.5f), 0, 0.5f); }
                    for (int q = Mathf.FloorToInt(x - 7.1f + skip * 1.28f + 0.25f); q <= Mathf.FloorToInt(x + 0.05f); q++) Grid.Block(HouseGrid.ToCell(G(q + 0.5f - x, 0, 2.6f + row * 1.9f)));
                }
                // The door out to the bridge, in a lit portal.
                k.Box(main, G(6.2f, 1.7f, 0.25f), V(3.6f, 3.4f, 0.5f), 0, 0.5f); k.Box(dark, G(6.2f, 1.3f, 0.52f), V(2.2f, 2.6f, 0.08f), 0, 0.5f); k.Box(steel, G(6.2f, 1.3f, 0.57f), V(0.06f, 2.6f, 0.05f), 0, 0.5f); k.Box(glow, G(6.2f, 2.75f, 0.53f), V(2.4f, 0.1f, 0.06f), 0, 0.5f);
                Sign(G(6.2f, 4.1f, 0.7f), face, gate, ConMain[n], 2.2f, 1.2f);
                var pod = Group("Gate " + gate, G(3.4f, 0, 2.6f) - O); var pb = pod.AddComponent<BoxCollider>(); pb.center = V(1.4f, 1.3f, -dir * -1.0f); pb.size = V(5.6f, 2.6f, 2.6f);
                k.Block(wood, G(3.4f, 0, 2.6f), V(1.8f, 1.08f, 0.7f), 0, 0.5f); k.Box(white, G(3.4f, 1.12f, 2.6f), V(2.0f, 0.07f, 0.9f), 0, 0.5f); k.Box(dark, G(3.4f, 2.6f, 2.2f), V(2.6f, 1.2f, 0.1f), 0, 0.5f); k.Box(Shapes.Glow(Shapes.Hex("#12304A")), G(3.4f, 2.6f, 2.26f), V(2.45f, 1.05f, 0.02f), 0, 0.5f); foreach (var dx in new[] { -1.2f, 1.2f }) k.Box(steel, G(3.4f + dx, 1.3f, 2.2f), V(0.06f, 2.6f, 0.06f), 0, 0.5f);
                for (int r = 0; r < 4; r++) k.Box(Shapes.Glow(Shapes.Hex(r == 0 ? "#F2C230" : "#E8F1FF")), G(3.4f - 0.35f, 2.95f - r * 0.22f, 2.28f), V(1.5f - r * 0.2f, 0.09f, 0.01f), 0, 0.5f);
                Grid.Block(HouseGrid.ToCell(G(2.6f, 0, 2.6f))); Grid.Block(HouseGrid.ToCell(G(3.6f, 0, 2.6f)));
                GatePods.Add(MakeThing(pod, "gate" + g, "Gate " + gate, G(3.4f, 0, 4.1f) - O, north ? 0 : 180));
                Person("agent" + g, "Gate agent", g % 3 == 0 ? "Suit_Male" : "Suit_Female", 1 + g % 4, (g * 5) % 6, 1, 1, G(3.0f, 0, 1.7f) - O, face, false);
                conStands.Add((G(6.2f, 0, 2.2f), face));
                for (int s = 0; s < 2; s++) Person("wait" + g + s, "Traveler", new[] { "Casual2_Female", "Casual_Male", "Casual3_Female", "OldClassy_Female", "Casual2_Male", "Suit_Male" }[(g + s * 2) % 6], 1 + (g + s) % 4, (g * 2 + s) % 6, (g + s * 3) % 8, s % 4, G(-6.6f + Mathf.Max(skip, (g * 2 + s * 3) % 5) * 1.28f, 0, 2.6f + (s * 2 - 0) * 1.9f) - O, face, true, 0.5f);
                // The bridge arm, and a jet on most stands.
                k.Box(white, G(8.6f, -0.2f, -6), V(2.8f, 2.8f, 12), 0, 0.5f); k.Box(far, G(8.6f, 0.2f, -6), V(2.86f, 0.9f, 11), 0, 0.5f); k.Block(dark, V(O.x + x + 8.6f, -4.6f, O.z + wallZ + dir * 9), V(0.5f, 3.2f, 0.5f), 0, 0.5f);
                if (g != 3 && g != 4) Jet.Build(root, liveries[(g + n) % 4], V(O.x + x + 2.2f, -4.6f, O.z + wallZ + dir * 27), north ? 180 : 0);
                if (g % 3 == 0) yield return null;
            }
            yield return null;
            // ----- Shops: small ones between the gates, big ones round the middle.
            string[][] plan = { new[] { "books", "coffee", "maple", "candy", "burger", "noodle", "duty", "lounge" }, new[] { "coffee", "toys", "taco", "spa", "noodle", "donut", "bar", "lounge" }, new[] { "candy", "maple", "coffee", "books", "taco", "burger", "toys", "lounge" } };
            var slots = new[] { (20.5f, 33.5f, 7f, -1), (98.5f, 111.5f, 7f, -1), (20.5f, 33.5f, 23f, 1), (98.5f, 111.5f, 23f, 1), (52.5f, 66f, 7f, -1), (66f, 79.5f, 7f, -1), (52.5f, 66f, 23f, 1), (66f, 79.5f, 23f, 1) };
            for (int i = 0; i < slots.Length; i++) { var (a, b, z, d) = slots[i]; Shop(k, plan[n][i], a, b, z, d); if (i % 2 == 1) yield return null; }
            // ----- The middle: escalators down to the train, tables, and a piece of art hung over it all.
            StairWell(k, top, Vector3.right, "TRAIN  ·  TERMINAL  ·  A  B  C", ConMain[n]);
            foreach (var (x, z) in new[] { (54.5f, 9.3f), (57.5f, 9.3f), (73.5f, 9.3f), (76.5f, 9.3f), (54.5f, 20.8f), (76.5f, 20.8f) })
            {
                k.Cyl(steel, P(x, 0, z), 0.05f, 0.72f, 8); k.Cyl(white, P(x, 0.72f, z), 0.48f, 0.04f, 18);
                foreach (var dx in new[] { -0.8f, 0.8f }) { k.Cyl(steel, P(x + dx, 0, z), 0.04f, 0.44f, 6); k.Cyl(main, P(x + dx, 0.44f, z), 0.24f, 0.06f, 12); }
                Grid.Block(HouseGrid.ToCell(P(x, 0, z)));
            }
            Hanging(k, n, P(66, 0, 15), main, soft, steel);
            // ----- Moving walkways down the spine, planters at their ends.
            foreach (var (a, b) in new[] { (9f, 50f), (82f, 123f) }) { Walkway(k, V(a, 0, 14), V(b, 0, 14)); Walkway(k, V(b, 0, 16), V(a, 0, 16)); foreach (var x in new[] { a - 3, b + 3 }) { Planter(k, P(x, 0, 15), 1.0f); Grid.Block(HouseGrid.ToCell(P(x, 0, 14.9f))); Grid.Block(HouseGrid.ToCell(P(x - 0.6f, 0, 14.9f))); } }
            for (int i = 0; i < 4; i++) { float x = new[] { 27f, 48f, 84f, 105f }[i]; k.Box(steel, P(x, 5.2f, 15), V(0.06f, 2.6f, 0.06f), 0, 0.5f); Sign(P(x + 0.2f, 4.2f, 15), 90, i < 2 ? "TRAIN  ·  GATES " + "ABC"[n] + "5 - 8" : "GATES " + "ABC"[n] + "5 - 8", ConMain[n], 7, 0.8f); Sign(P(x - 0.2f, 4.2f, 15), 270, i < 2 ? "GATES " + "ABC"[n] + "1 - 4" : "TRAIN  ·  GATES " + "ABC"[n] + "1 - 4", ConMain[n], 7, 0.8f); }
            Sign(P(0.3f, 7.2f, 15), 90, ConName[n], ConMain[n], 13, 1.8f); Sign(P(W - 0.3f, 7.2f, 15), 270, ConName[n], ConMain[n], 13, 1.8f);
            if (n == 0)
            {
                // The footbridge back to the terminal comes in at the south side, beside gate A1.
                k.Box(main, P(0.1f, 1.8f, 4.5f), V(0.5f, 3.6f, 4.4f), 0, 0.5f); k.Box(dark, P(0.38f, 1.4f, 4.5f), V(0.08f, 2.8f, 3.4f), 0, 0.5f); k.Box(glow, P(0.4f, 2.95f, 4.5f), V(0.06f, 0.1f, 3.6f), 0, 0.5f); k.Box(steel, P(0.43f, 1.4f, 4.5f), V(0.05f, 2.8f, 0.06f), 0, 0.5f);
                Sign(P(0.5f, 4.0f, 4.5f), 90, "WALK TO TERMINAL", "#1F6B45", 4.4f, 0.8f);
                var g = Group("Bridge doors", V(0.3f, 0, 4.5f)); var b = g.AddComponent<BoxCollider>(); b.center = V(0, 1.4f, 0); b.size = V(0.8f, 2.8f, 3.6f);
                BridgeDoorB = MakeThing(g, "airbridgeB", "Bridge to the terminal", V(1.7f, 0, 4.5f), 270);
            }
            if (n == 2)
            {
                // The elevator up the control tower, at the east end.
                TowerLift = HomeLift.Booth(root, P(129.85f, 0, 15), 0, main, 3.7f, 2.08f); Grid.Block(HouseGrid.ToCell(P(130.5f, 0, 14.5f))); Grid.Block(HouseGrid.ToCell(P(130.5f, 0, 15.5f))); Grid.Block(HouseGrid.ToCell(P(131.5f, 0, 14.5f))); Grid.Block(HouseGrid.ToCell(P(131.5f, 0, 15.5f)));
                Sign(P(129.8f, 3.25f, 15), 270, "CONTROL TOWER", "#1C2A44", 1.9f, 0.45f);
                var tg = Group("Tower elevator", V(129.9f, 0, 15)); var tb = tg.AddComponent<BoxCollider>(); tb.center = V(0, 1.3f, 0); tb.size = V(0.4f, 2.6f, 2.0f);
                TowerDoor = MakeThing(tg, "towerlift", "Control tower elevator", V(128.6f, 0, 15), 90);
            }
            string[] folk = { "Casual2_Female", "Suit_Male", "Casual_Male", "Casual3_Female", "Suit_Female", "Casual2_Male" };
            var lanes = new[] { (V(6, 0, 12), V(56, 0, 12)), (V(58, 0, 18), V(8, 0, 18)), (V(76, 0, 12), V(126, 0, 12)), (V(126, 0, 18), V(76, 0, 18)), (V(12, 0, 14), V(48, 0, 14)), (V(120, 0, 16), V(86, 0, 16)), (V(60, 0, 19.3f), V(74, 0, 19.3f)) };
            for (int i = 0; i < lanes.Length; i++) Motion.Walker(O + lanes[i].Item1, O + lanes[i].Item2, folk[(i + n) % folk.Length], i * 7 + n * 3 + 1, (i * 0.31f) % 1, i % 3 != 2);
            yield return null;
            // One flight is boarding: a line at the podium. And more people at the seats and tables.
            int busy = n == 0 ? 2 : n == 1 ? 5 : 6; bool up = busy % 2 == 1; float bx = gx[busy / 2] + 5.4f, bd = up ? -1 : 1, bz = up ? D : 0;
            for (int i = 0; i < 6; i++) Motion.Stay(P(bx + Mathf.Sin(i * 1.7f) * 0.12f, 0, bz + bd * (3.2f + i * 0.95f)), (up ? 0 : 180) + i * 23 % 30 - 15, folk[(i + n) % 6], i + n * 7);
            for (int g = 0; g < ConGates; g++) for (int s = 0; s < 2; s++) { bool north = g % 2 == 1; float dir = north ? 1 : -1; int seat = (g + s * 2 + n) % 5; if (seat == (g * 2 + 3) % 5 || seat == g * 2 % 5) continue; Motion.Stay(P(gx[g / 2] - 6.6f + seat * 1.28f, 0, (north ? D : 0) - dir * (2.6f + 1.9f)), north ? 180 : 0, folk[(g * 3 + s + n) % 6], g * 2 + s, true); }
            yield return null;
            k.Build(root, "Concourse", true, true);
            for (int i = 0; i < 6; i++) foreach (var z in new[] { 6f, 24f }) Lamp(V(11 + i * 22, 4.8f, z), 19, 0.9f, "#FFF6E6");
        }

        void Lamp(Vector3 at, float range, float power, string hex)
        {
            var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.position = O + at;
            l.type = LightType.Point; l.range = range; l.intensity = power; l.color = Shapes.Hex(hex); l.shadows = LightShadows.None;
        }

        /// Each concourse's own sculpture: A a canyon of copper ribbons, B a sky of little gliders, C hanging gardens.
        static void Hanging(Kit k, int n, Vector3 at, Material main, Material soft, Material steel)
        {
            var rng = new System.Random(70 + n);
            for (int i = 0; i < (n == 0 ? 26 : 34); i++)
            {
                float a = i * 0.55f, x = -9 + i * (n == 0 ? 0.72f : 0.55f), z = Mathf.Sin(a) * 4, y = 7.4f + Mathf.Cos(a * 1.3f) * 1.3f; var p = at + V(x, y, z);
                k.Box(steel, V(p.x, at.y + 9.6f, p.z), V(0.012f, Mathf.Max(0.2f, (9.6f - y) * 2), 0.012f), 0, 0.5f);
                if (n == 0) k.Box(i % 3 == 0 ? main : i % 3 == 1 ? Shapes.Mat(Shapes.Hex("#C98A4B"), 0.8f) : soft, p, V(0.5f, 2.2f + Mathf.Sin(a * 2) * 0.8f, 0.05f), Quaternion.Euler(0, i * 17, 8), Vector2.one, true, true);
                else if (n == 1)
                {
                    var f = Quaternion.Euler(0, -Mathf.Cos(a) * 40 + 90, 0) * Vector3.forward; var s = Way.Right(f); var m = i % 4 == 0 ? main : i % 4 == 2 ? Shapes.Mat(Shapes.Hex("#F2C84B"), 0.4f) : Shapes.Mat(Shapes.Hex("#F6F6F2"), 0.4f);
                    k.Tube(m, p - f * 0.7f, p + f * 0.6f, 0.07f, 6, true, 0.05f); foreach (int e in new[] { -1, 1 }) { var t = p + s * e * 1.1f - f * 0.1f + Vector3.up * 0.12f; k.Tri(m, p + f * 0.25f, t, p - f * 0.15f, Vector2.zero, Vector2.up, Vector2.right); k.Tri(m, p + f * 0.25f, p - f * 0.15f, t, Vector2.zero, Vector2.up, Vector2.right); }
                    k.Box(m, p - f * 0.62f + Vector3.up * 0.16f, V(0.03f, 0.3f, 0.22f), Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, 0.5f);
                }
                else
                {
                    k.Cyl(Shapes.Mat(Shapes.Hex("#B98A5E"), 0.2f), p, 0.26f, 0.26f, 10, true, 0.5f, 0.34f);
                    for (int v = 0; v < 7; v++) { float b = v * 0.9f; var d = V(Mathf.Cos(b), 0, Mathf.Sin(b)); var q = p + V(0, 0.28f, 0) + d * 0.3f; float drop = 0.7f + (float)rng.NextDouble() * 1.5f; var leaf = Shapes.Mat(Shapes.Hex(v % 3 == 0 ? "#6B9C55" : v % 3 == 1 ? "#4B7F46" : "#8DB56A"), 0.1f); for (int j = 0; j < 5; j++) k.Box(leaf, q + d * 0.12f - V(0, drop * j / 5, 0), V(0.16f, 0.2f, 0.05f), Quaternion.Euler(j * 40, b * 57 + j * 30, 0), Vector2.one, true, true); }
                }
            }
        }

        // ---------- The footbridge ----------

        System.Collections.IEnumerator BridgeSteps()
        {
            Air = new AirStyle(); S = O; entryAt = O + V(6, 0, 3); centerAt = O + V(6, 0, 38);
            Motion = root.gameObject.AddComponent<HallMoves>(); Motion.Set(this);
            Material M(string hex, float s = 0.4f) => Shapes.Mat(Shapes.Hex(hex), s);
            var white = M("#ECEBE6", 0.45f); var steel = M("#C7CCD3", 0.75f); var dark = M("#2B313A", 0.5f); var glow = Shapes.Glow(Shapes.Hex("#FFF3DC")); var wood = Look.Wood("#B98A5E", 1); var k = new Kit();
            Look.Ground(root, new Rect(O.x, O.z, W, D), 0, Look.Tile("#D5D0C6", "#BDB6A8", 0.5f), "Floor"); Shapes.Box(root, P(W / 2, -0.6f, D / 2), V(W + 0.6f, 1.1f, D), white, "Deck");
            for (int i = 0; i < 19; i++) k.Box(i % 2 == 0 ? M("#4C6A85", 0.5f) : M("#8FA9BA", 0.5f), P(6, 0.01f, 2 + i * 4), V(1.6f, 0.01f, 0.35f), 45, 0.5f);
            // White hoops all the way over, floor-to-ceiling openings between them, a timber spine down the roof.
            for (float z = 0; z <= D + 0.1f; z += 4)
                for (int s = 0; s < 10; s++) { float a = s * Mathf.PI / 10, b = (s + 1) * Mathf.PI / 10; Vector3 H(float t) => P(W / 2 - Mathf.Cos(t) * (W / 2 + 0.2f), Mathf.Sin(t) * 5.4f, z); k.Tube(white, H(a), H(b), 0.17f, 7, false); }
            foreach (var (x, y) in new[] { (-0.1f, 0.5f), (W + 0.1f, 0.5f), (0.35f, 2.4f), (W - 0.35f, 2.4f) }) k.Box(steel, P(x, y, D / 2), V(0.08f, 0.08f, D), 0, 0.5f);
            foreach (var x in new[] { 0f, W }) { k.Box(white, P(x, 0.2f, D / 2), V(0.35f, 0.4f, D), 0, 0.5f); k.Box(steel, P(x, 1.1f, D / 2), V(0.1f, 0.08f, D), 0, 0.5f); }
            k.Box(wood, P(W / 2, 5.3f, D / 2), V(3.4f, 0.14f, D), 0, 0.5f, true, true); foreach (var dx in new[] { -1.9f, 1.9f }) k.Box(glow, P(W / 2 + dx, 5.12f, D / 2), V(0.16f, 0.06f, D - 1), 0, 0.5f, true, true);
            Walkway(k, V(2, 0, 6), V(2, 0, D - 6)); Walkway(k, V(W - 2, 0, D - 6), V(W - 2, 0, 6));
            // Doors at both ends.
            foreach (var (z, face, title, sign, id) in new[] { (0.1f, 0f, "Doors to the terminal", "TERMINAL  ·  BAGGAGE CLAIM", "bridgeS"), (D - 0.1f, 180f, "Doors to Concourse A", "CONCOURSE A  ·  TRAIN TO B AND C", "bridgeN") })
            {
                k.Box(white, P(W / 2, 2.7f, z), V(W, 5.4f, 0.3f), 0, 0.5f); float f = face == 0 ? 0.2f : -0.2f; k.Box(dark, P(W / 2, 1.4f, z + f), V(4.4f, 2.8f, 0.1f), 0, 0.5f); k.Box(steel, P(W / 2, 1.4f, z + f * 1.4f), V(0.08f, 2.8f, 0.08f), 0, 0.5f); k.Box(glow, P(W / 2, 2.9f, z + f), V(4.6f, 0.1f, 0.12f), 0, 0.5f);
                Sign(P(W / 2, 3.7f, z + f * 1.6f), face, sign, id == "bridgeN" ? ConMain[0] : "#1C2A44", 7, 0.9f);
                var g = Group(title, V(W / 2, 0, z)); var b = g.AddComponent<BoxCollider>(); b.center = V(0, 1.4f, 0); b.size = V(4.6f, 2.8f, 1);
                var t = MakeThing(g, id, title, V(W / 2, 0, face == 0 ? 1.6f : D - 1.6f), face == 0 ? 180 : 0); if (id == "bridgeN") BridgeDoorB = t; else BridgeDoorA = t;
            }
            yield return null;
            // ----- What you see: the taxiway 15 m below, the tent roof behind you, Concourse A ahead, the mountains.
            const float G = -15.5f; var con = M("#B9B6AE", 0.15f); var tar = Look.Asphalt(); var yellow = M("#F0C531", 0.3f); var glass = M("#7FA6C0", 0.95f); var grass = M("#A9AE78", 0.05f);
            Look.Ground(root, new Rect(O.x - 300, O.z - 100, 612, 300), G, con, "Apron"); k.Ground(tar, new Rect(O.x - 300, O.z + 26, 612, 24), G + 0.03f, 0.25f); k.Box(yellow, P(6, G + 0.06f, 38), V(612, 0.02f, 0.4f), 0, 0.5f);
            for (float x = -290; x < 300; x += 20) foreach (var z in new[] { 25.4f, 50.6f }) k.Box(Shapes.Glow(Shapes.Hex("#3D7BFF")), P(x, G + 0.2f, z), V(0.3f, 0.4f, 0.3f), 0, 0.5f);
            foreach (var x in new[] { 6f }) foreach (var z in new[] { 14f, 62f }) { k.Cyl(white, P(x, G, z), 1.1f, -G - 0.8f, 14, false); k.Cyl(white, P(x, -3.4f, z), 1.1f, 2.6f, 14, false, 0.5f, 5); }
            k.Box(glass, P(6, G + 5.5f, D + 14), V(420, 11, 26), 0, 0.1f); for (float x = -200; x <= 212; x += 6) k.Box(white, P(x, G + 5.5f, D + 0.9f), V(0.3f, 11, 0.3f), 0, 0.5f);
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 6, b = (i + 1) * Mathf.PI / 6; k.Face(white, P(-205, G + 11 + Mathf.Sin(a) * 4, D + 14 - Mathf.Cos(a) * 14), P(-205, G + 11 + Mathf.Sin(b) * 4, D + 14 - Mathf.Cos(b) * 14), P(217, G + 11 + Mathf.Sin(b) * 4, D + 14 - Mathf.Cos(b) * 14), P(217, G + 11 + Mathf.Sin(a) * 4, D + 14 - Mathf.Cos(a) * 14), Vector2.one * 0.2f); }
            foreach (var (x, y) in new[] { (-70f, 0f), (-130f, 0f), (80f, 180f), (140f, 180f) }) Jet.Build(root, x < 0 ? Jet.MapleAir : x < 100 ? Jet.AureliaAir : Jet.Skyline, P(x, G, D - 26), 0);
            k.Box(glass, P(6, G + 8, -40), V(76, 16, 78), 0, 0.1f); var tent = new Rect(O.x - 34, O.z - 82, 80, 84); TentRoof.Cloth(root, "Peaks", tent, TentRoof.Rows(tent, new[] { O.x - 14, O.x + 26 }, 4, 20, 16), 1.5f, 17, 2.4f, true, false);
            foreach (var (x, z, w, d) in new[] { (-150f, -70f, 220f, 60f), (170f, -70f, 240f, 60f) }) k.Ground(grass, new Rect(O.x + x - w / 2, O.z + z - d / 2, w, d), G + 0.04f, 0.2f);
            var rock = M("#7E8FA3", 0.05f); var snow = M("#EEF2F5", 0.1f); var rm = new System.Random(5);
            for (int i = 0; i < 18; i++) { float a = i * 20 * Mathf.Deg2Rad, h = 40 + rm.Next(40); var p = P(6 + Mathf.Cos(a) * 420, G - 4, 38 + Mathf.Sin(a) * 420); k.Cyl(rock, p, 70, h, 7, false, 0.1f, 12); k.Cyl(snow, p + V(0, h * 0.62f, 0), 70 - 58 * 0.62f + 0.5f, h * 0.38f, 7, true, 0.1f, 12.3f); }
            root.gameObject.AddComponent<BridgeTraffic>().Set(this, G);
            string[] folk = { "Casual2_Female", "Suit_Male", "Casual3_Female", "Casual2_Male" };
            for (int i = 0; i < 4; i++) { float x = i < 2 ? 5 + i * 2 : i == 2 ? 2 : W - 2; Motion.Walker(O + V(x, 0, i == 3 ? D - 8 : 8), O + V(x, 0, i == 3 ? 8 : D - 8), folk[i], i * 5 + 3, i * 0.24f, i != 1); }
            yield return null;
            k.Build(root, "Bridge", true, true);
            for (int i = 0; i < 4; i++) Lamp(V(6, 4.4f, 10 + i * 19), 16, 0.8f, "#FFF6E6");
        }

        // ---------- The train ----------

        System.Collections.IEnumerator TrainSteps()
        {
            Air = new AirStyle(); S = O; entryAt = O + V(33, 0, 3); centerAt = O + V(20, 0, 4);
            Motion = root.gameObject.AddComponent<HallMoves>(); Motion.Set(this);
            Train = root.gameObject.AddComponent<TrainRide>(); Train.Build(this);
            for (int i = 0; i < 3; i++) Lamp(V(8 + i * 12, 3.6f, 3), 11, 0.9f, "#FFF3E0"); for (int i = 0; i < 2; i++) Lamp(V(11 + i * 18, 2.2f, 8.6f), 8, 0.8f, "#F3F8FF");
            yield return null;
        }

        /// The platform's end: escalators up to the station.
        internal void PlatformStairs(Kit k) => StairWell(k, O + V(33.5f + WellRun, 0, 3), Vector3.left, "", "#1C2A44", WellDrop, false);
    }

    public static class HashExt
    {
        /// The same number for the same word every run (the built-in one isn't).
        public static int GetHashCode2(this string s) { int h = 17; foreach (char c in s) h = h * 31 + c & 0xFFFFFF; return h; }
    }

    /// Jets taxiing past the windows (or under the footbridge), one after another.
    public class BridgeTraffic : MonoBehaviour
    {
        Workplace w; float ground, z, mid, x = -90; Transform jet; int n;
        public void Set(Workplace place, float g, float lane = 38, float middle = 6, int first = 0) { w = place; ground = g; z = lane; mid = middle; n = first; x = -90 - first * 60; }
        void Update()
        {
            if (Hall.In != w || w.Unfinished) return;
            int way = n % 2 == 0 ? 1 : -1;
            if (jet == null)
            {
                var k = new Kit(); Town.FarJet(k, Vector3.zero, 0, new[] { Jet.MapleAir, Jet.Nordvind, Jet.Skyline, Jet.AureliaAir }[n % 4]);
                k.Box(Shapes.Glow(Shapes.Hex("#FF3B30")), new Vector3(0, 6.1f, 0), new Vector3(0.25f, 0.25f, 0.25f), 0, 0.5f); foreach (var dx in new[] { -1.4f, 1.4f }) k.Box(Shapes.Glow(Shapes.Hex("#FFFBE8")), new Vector3(dx, 3.0f, 5.4f), new Vector3(0.35f, 0.3f, 0.1f), 0, 0.5f);
                jet = k.Build(transform, "Taxiing jet", false).transform;
            }
            x += Time.deltaTime * 11;
            jet.SetPositionAndRotation(w.O + new Vector3(mid + way * x, ground, z), Quaternion.Euler(0, 90 * way, 0));
            if (x > 260) { Destroy(jet.GetComponent<MeshFilter>()?.sharedMesh); Destroy(jet.gameObject); jet = null; x = -260; n++; }
        }
    }

    /// The people and carts working under the gate windows: marshallers with lit wands, loaders by the
    /// belts, and baggage tugs running up and down.
    public class ApronCrew : MonoBehaviour
    {
        Workplace w; readonly List<(Transform t, float z, float x0, float len, float d0)> tugs = new List<(Transform, float, float, float, float)>(); readonly List<(Transform a, Transform b, float phase)> wands = new List<(Transform, Transform, float)>();

        public void Set(Workplace place)
        {
            w = place; float[] gx = { 10.5f, 43, 89, 121.5f }; var vest = Shapes.Mat(Shapes.Hex("#E9F03A"), 0.2f); var wand = Shapes.Glow(Shapes.Hex("#FF7A2A")); var belt = Shapes.Mat(Shapes.Hex("#2B313A"), 0.4f); var yellow = Shapes.Mat(Shapes.Hex("#F0C531"), 0.4f);
            for (int g = 0; g < 8; g++)
            {
                int s = g % 2 == 1 ? 1 : -1; float x = gx[g / 2], wall = s > 0 ? Workplace.ConD : 0;
                Avatar Crew(float dx, float dz, float yaw)
                {
                    var a = Avatar.Spawn(transform, g % 3 == 1 ? "Worker_Female" : "Worker_Male", 1 + g % 4, g % 6, 3, 1, "Ground crew"); a.transform.SetPositionAndRotation(w.O + new Vector3(x + dx, -4.6f, wall + s * dz), Quaternion.Euler(0, yaw, 0));
                    var v = new GameObject("Vest").transform; v.SetParent(a.transform, false); var k = new Kit(); k.Cyl(vest, new Vector3(0, 0.95f, 0), 0.23f, 0.5f, 10, false, 0.5f, 0.21f); k.Build(v, "Vest", false); return a;
                }
                if (g % 2 == 0)
                {
                    // In front of the nose, wands going.
                    var a = Crew(1.6f, 5.2f, s > 0 ? 0 : 180); Transform Wand(float dx) { var t = new GameObject("Wand").transform; t.SetParent(a.transform, false); t.localPosition = new Vector3(dx, 1.35f, 0.18f); var k = new Kit(); k.Box(wand, new Vector3(0, 0.3f, 0), new Vector3(0.06f, 0.55f, 0.06f), 0, 0.5f); k.Build(t, "Wand", false); return t; }
                    wands.Add((Wand(-0.34f), Wand(0.34f), g));
                }
                else
                {
                    // A belt loader up to the hold, and someone feeding it.
                    var k = new Kit(); var at = w.O + new Vector3(x + 6.2f, -4.6f, wall + s * 30); k.Block(yellow, at, new Vector3(2.0f, 0.9f, 5), 0, 0.5f); k.Box(belt, at + new Vector3(-0.6f, 1.7f, 0), new Vector3(0.9f, 0.12f, 6.4f), Quaternion.Euler(s * 16, 0, 0), Vector2.one, true, true);
                    foreach (var dx in new[] { -0.9f, 0.9f }) foreach (var dz in new[] { -1.6f, 1.6f }) k.Tube(belt, at + new Vector3(dx - 0.12f, 0.4f, dz), at + new Vector3(dx + 0.12f, 0.4f, dz), 0.4f, 10);
                    k.Build(transform, "Belt loader", false); Crew(8.2f, 28.5f, 270);
                }
            }
            for (int i = 0; i < 4; i++) { var k = new Kit(); Town.Train(k, i + 9); tugs.Add((k.Build(transform, "Baggage tug", false).transform, i % 2 == 0 ? -50 - i : Workplace.ConD + 48 + i, -70 + i * 10, 250, i * 130)); }
        }

        void Update()
        {
            if (w == null || Hall.In != w) return;
            foreach (var (t, z, x0, len, d0) in tugs) { float d = Mathf.Repeat(Time.time * 6 + d0, len * 2); bool back = d > len; t.SetPositionAndRotation(w.O + new Vector3(x0 + (back ? len * 2 - d : d), -4.6f, z + (back ? 3.5f : 0)), Quaternion.Euler(0, back ? 270 : 90, 0)); }
            foreach (var (a, b, p) in wands) { float s = Mathf.Sin(Time.time * 2.6f + p) * 32; a.localRotation = Quaternion.Euler(0, 0, 40 + s); b.localRotation = Quaternion.Euler(0, 0, -40 - s); }
        }
    }

    /// The airport train. You stand still and the world goes by: the platform slides off, the tunnel runs
    /// past with its lights and rows of spinning silver pinwheels, and the next station slides in. It goes
    /// Terminal, A, B, C and back, for as long as you stay on.
    public class TrainRide : MonoBehaviour
    {
        static readonly string[] Names = { "TERMINAL", "CONCOURSE A", "CONCOURSE B", "CONCOURSE C" };
        static readonly string[] Colors = { "#1C2A44", "#B4573A", "#2B5D8A", "#3F6B4A" };
        const float CarX0 = 3, CarX1 = 31, CarZ0 = 7, CarZ1 = 10.3f, Bay = 12, Stop = 260;
        static readonly float[] DoorX = { 9, 25 };

        Workplace w; Transform platform, tunnel, car;
        readonly Transform[] looks = new Transform[4], next = new Transform[4];
        readonly List<(Transform t, float shut, float open)> doors = new List<(Transform, float, float)>();
        readonly List<Transform> wheels = new List<Transform>();
        public int Station { get; private set; }
        public bool Moving => run > 0;
        public bool Riding(Vector3 p) => p.z - w.O.z > CarZ0;
        /// Called as it pulls out, with where it's going.
        public System.Action<int> Leaving;
        int to, dir = 1; float dwell, open, run; bool blocked = true, arrived; Vector3 last;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Material M(string hex, float s = 0.4f) => Shapes.Mat(Shapes.Hex(hex), s);

        Transform Holder(string name, Transform parent) { var t = new GameObject(name).transform; t.SetParent(parent, false); return t; }

        public void Build(Workplace place)
        {
            w = place; var O = w.O; Vector3 P(float x, float y, float z) => O + V(x, y, z);
            var tile = Look.Tile("#DEDAD0", "#C3BDB0", 1); var white = M("#ECEBE6", 0.45f); var steel = M("#C7CCD3", 0.75f); var dark = M("#22262D", 0.5f); var glow = Shapes.Glow(Shapes.Hex("#FFF3DC")); var glass = M("#A9CBDD", 0.95f);
            // ----- The platform, all under one holder so it can slide away.
            platform = Holder("Platform", transform); var k = new Kit();
            k.Ground(tile, new Rect(O.x, O.z, 34, 6.4f), 0, 0.5f); k.Box(M("#F2C230"), P(17, 0.01f, 6.0f), V(34, 0.01f, 0.3f), 0, 0.5f);
            k.Box(white, P(17, 2.3f, -0.1f), V(34, 4.6f, 0.2f), 0, 0.5f); k.Box(white, P(-0.1f, 2.3f, 3.2f), V(0.2f, 4.6f, 6.6f), 0, 0.5f); k.Box(white, P(23, 4.65f, 3.2f), V(46, 0.1f, 6.6f), 0, 0.5f, true, true);
            for (int i = 0; i < 9; i++) k.Box(glow, P(2 + i * 3.8f, 4.55f, 3), V(0.3f, 0.06f, 4.6f), i % 2 == 0 ? 14 : -14, 0.5f, true, true);
            foreach (var (z, y) in new[] { (0.4f, 2.3f), (5.6f, 2.3f) }) k.Box(white, P(34.1f, y, z), V(0.3f, 4.6f, 0.9f), 0, 0.5f);
            // The glass screen along the edge, with doors that line up with the train's.
            foreach (var (a, b) in new[] { (0f, 8f), (10f, 24f), (26f, 34f) }) { k.Box(glass, P((a + b) / 2, 0.55f, 6.5f), V(b - a, 1.1f, 0.08f), 0, 0.5f); k.Box(steel, P((a + b) / 2, 1.14f, 6.5f), V(b - a, 0.08f, 0.14f), 0, 0.5f); for (float x = a; x <= b; x += 2) k.Box(steel, P(x, 1.4f, 6.5f), V(0.1f, 2.8f, 0.14f), 0, 0.5f); }
            k.Box(steel, P(17, 2.85f, 6.5f), V(34, 0.3f, 0.3f), 0, 0.5f, true, true); k.Box(white, P(17, 3.8f, 6.5f), V(34, 1.6f, 0.2f), 0, 0.5f);
            foreach (var x in new[] { 5f, 17f, 29f }) { k.Box(Look.Wood("#B98A5E", 1), P(x, 0.45f, 0.7f), V(3, 0.1f, 0.6f), 0, 0.5f); foreach (var dx in new[] { -1.2f, 1.2f }) k.Box(dark, P(x + dx, 0.2f, 0.7f), V(0.1f, 0.4f, 0.5f), 0, 0.5f); }
            // Ceiling baffles, a tiled band, and the line map over the doors: four stops, lit.
            for (int i = 0; i < 34; i++) k.Box(Look.Wood("#B98A5E", 1), P(0.5f + i, 4.42f, 3.1f), V(0.12f, 0.24f, 6), 0, 0.5f, true, true);
            for (int i = 0; i < 17; i++) k.Box(i % 2 == 0 ? steel : dark, P(1 + i * 2, 1.12f, 0.03f), V(1.96f, 0.1f, 0.05f), 0, 0.5f);
            foreach (var x in new[] { 9f, 25f }) { k.Box(dark, P(x, 3.55f, 6.37f), V(6, 0.7f, 0.05f), 0, 0.5f); k.Box(glow, P(x, 3.55f, 6.33f), V(4.8f, 0.05f, 0.02f), 0, 0.5f); for (int s = 0; s < 4; s++) k.Cyl(Shapes.Glow(Shapes.Hex(new[] { "#8FB4E8", "#E88B6A", "#6FB4E8", "#7FC792" }[s])), P(x - 2.4f + s * 1.6f, 3.47f, 6.3f), 0.12f, 0.16f, 12); }
            k.Build(platform, "Platform parts", false, true);
            for (int s = 0; s < 4; s++)
            {
                looks[s] = Holder(Names[s], platform); var c = M(Colors[s]); var kk = new Kit();
                k = kk;
                kk.Box(c, P(17, 2.0f, 0.03f), V(33.6f, 1.6f, 0.05f), 0, 0.5f);
                // A mural in the station's color: the terminal's tents, A's canyon, B's sky, C's forest.
                var rng = new System.Random(s + 3);
                for (int i = 0; i < 15; i++)
                {
                    float x = 1.6f + i * 2.2f, h = 0.7f + (float)rng.NextDouble() * 0.9f; var m = M(new[] { "#F6F5F0", "#E0B48E", "#F6F5F0", "#A9C49A" }[s], 0.2f);
                    if (s == 2) kk.Box(m, P(x, 1.6f + h * 0.6f, 0.08f), V(1.4f, 0.06f, 0.03f), Quaternion.Euler(0, 0, 12 + rng.Next(18)), Vector2.one);
                    else if (s == 1) kk.Box(i % 2 == 0 ? m : M("#8A3B2A"), P(x, 1.2f + h / 2, 0.08f), V(2.0f, h, 0.03f), 0, 0.5f);
                    else kk.Tri(m, P(x + 0.95f, 1.22f, 0.09f), P(x, 1.3f + h, 0.09f), P(x - 0.95f, 1.22f, 0.09f), Vector2.zero, Vector2.up, Vector2.right);
                }
                kk.Build(looks[s], "Mural", false, true);
                Town.Sign(P(17, 3.4f, 0.2f), 0, Names[s], Colors[s], 8, 0.9f, looks[s]);
                Town.Sign(P(33.8f, 3.3f, 3), 270, s == 0 ? "UP  ·  TERMINAL" : "UP  ·  GATES " + "ABC"[s - 1] + "1 - 8", Colors[s], 4.2f, 0.8f, looks[s]);
                looks[s].gameObject.SetActive(false);
            }
            var st = new Kit(); w.PlatformStairs(st); st.Build(platform, "Escalators", false, true);

            // ----- The tunnel: two bays of it, wrapped round and round.
            tunnel = Holder("Tunnel", transform); k = new Kit(); var conc = Look.Concrete(0.5f); var pipe = M("#5B6573");
            for (int i = -6; i < 9; i++)
            {
                float x = i * Bay;
                k.Box(conc, P(x + Bay / 2, 2.2f, 11.6f), V(Bay, 5.6f, 0.3f), 0, 0.5f); k.Box(M(i % 2 == 0 ? "#3C4650" : "#46515C"), P(x + Bay / 2, 2.4f, 11.42f), V(Bay * 0.44f, 2.2f, 0.06f), 0, 0.5f);
                k.Box(glow, P(x, 2.2f, 11.4f), V(0.16f, 4.4f, 0.08f), 0, 0.5f); k.Tube(pipe, P(x, 0.5f, 11.3f), P(x + Bay, 0.5f, 11.3f), 0.1f, 6, false); k.Tube(pipe, P(x, 4.2f, 11.3f), P(x + Bay, 4.2f, 11.3f), 0.14f, 6, false);
                k.Box(conc, P(x + Bay / 2, 2.2f, 6.0f), V(0.1f, 5.6f, 0.4f), 0, 0.5f);
                for (int q = 0; q < 2; q++)
                {
                    // Silver pinwheels that spin in the train's wind.
                    var h = Holder("Pinwheel", tunnel); h.position = P(x + 3.4f + q * 5.2f, 2.5f, 11.3f); var pk = new Kit();
                    for (int b = 0; b < 8; b++) { var r = Quaternion.Euler(0, 0, b * 45); pk.Tri(b % 2 == 0 ? steel : M(b % 4 == 1 ? "#E0A32E" : "#8FB9D2", 0.8f), Vector3.zero, r * V(0.24f, 0.72f, -0.05f), r * V(-0.12f, 0.8f, -0.01f), Vector2.zero, Vector2.up, Vector2.one); }
                    pk.Build(h, "Blades", false); wheels.Add(h);
                }
            }
            k.Build(tunnel, "Tunnel parts", false, true);
            var floor = new Kit(); floor.Ground(dark, new Rect(O.x - 80, O.z + 6.4f, 200, 5.4f), -0.9f, 0.5f); foreach (var z in new[] { 7.6f, 9.7f }) floor.Box(steel, P(20, -0.75f, z), V(200, 0.2f, 0.12f), 0, 0.5f); floor.Box(conc, P(20, 5.0f, 9.1f), V(200, 0.2f, 5.6f), 0, 0.5f, false, true); floor.Build(transform, "Track", false, true);

            // ----- The car.
            car = Holder("Car", transform); k = new Kit(); var seat = M("#2B5D8A"); var shell = M("#E4E7EA", 0.6f); float mid = (CarX0 + CarX1) / 2, cw = CarX1 - CarX0, cz = (CarZ0 + CarZ1) / 2;
            k.Box(M("#6E7681", 0.2f), P(mid, -0.03f, cz), V(cw, 0.06f, CarZ1 - CarZ0), 0, 0.5f, true, true); k.Box(shell, P(mid, 2.75f, cz), V(cw, 0.16f, CarZ1 - CarZ0), 0, 0.5f, true, true); foreach (var z in new[] { cz - 0.7f, cz + 0.7f }) k.Box(glow, P(mid, 2.65f, z), V(cw - 1, 0.05f, 0.16f), 0, 0.5f, true, true);
            k.Box(shell, P(mid, -0.5f, CarZ0 + 0.05f), V(cw, 0.9f, 0.1f), 0, 0.5f);
            void Side(float a, float b, float z) { k.Box(shell, P((a + b) / 2, 0.45f, z), V(b - a, 0.9f, 0.12f), 0, 0.5f); k.Box(shell, P((a + b) / 2, 2.45f, z), V(b - a, 0.5f, 0.12f), 0, 0.5f); for (float x = a; x <= b + 0.01f; x += (b - a) / Mathf.Max(1, Mathf.Round((b - a) / 2.4f))) k.Box(shell, P(x, 1.5f, z), V(0.16f, 1.5f, 0.13f), 0, 0.5f); }
            Side(CarX0, CarX1, CarZ1); Side(CarX0, 8, CarZ0); Side(10, 24, CarZ0); Side(26, CarX1, CarZ0);
            foreach (var x in new[] { CarX0, CarX1 }) { k.Box(shell, P(x, 1.35f, cz), V(0.14f, 2.8f, CarZ1 - CarZ0), 0, 0.5f); k.Box(dark, P(x + (x < 10 ? 0.09f : -0.09f), 1.75f, cz), V(0.03f, 0.9f, 2.2f), 0, 0.5f); }
            for (float x = 11; x < 24; x += 1.1f) { k.Box(seat, P(x, 0.45f, CarZ1 - 0.45f), V(0.95f, 0.1f, 0.6f), 0, 0.5f); k.Box(seat, P(x, 0.85f, CarZ1 - 0.15f), V(0.95f, 0.65f, 0.08f), 0, 0.5f); }
            foreach (var x in new[] { 6f, 12.5f, 17f, 21.5f, 28f }) { k.Cyl(M("#F2C230", 0.7f), P(x, 0, cz - 0.4f), 0.03f, 2.7f, 8); }
            foreach (var z in new[] { cz - 0.9f, cz + 0.7f }) k.Tube(M("#F2C230", 0.7f), P(CarX0 + 1, 2.2f, z), P(CarX1 - 1, 2.2f, z), 0.025f, 6, false);
            k.Build(car, "Car parts", false, true);
            for (int s = 0; s < 4; s++) { next[s] = Holder("Next " + s, car); foreach (var (x, f) in new[] { (CarX0 + 0.35f, 90f), (CarX1 - 0.35f, 270f) }) Town.Sign(P(x, 2.35f, cz), f, "NEXT  ·  " + Names[s], Colors[s], 2.8f, 0.4f, next[s]); Town.Sign(P(17, 2.35f, CarZ1 - 0.2f), 180, "NEXT  ·  " + Names[s], Colors[s], 5, 0.42f, next[s]); next[s].gameObject.SetActive(false); }
            foreach (var dx in DoorX)
                foreach (var (z, par) in new[] { (6.5f, platform), (CarZ0, car) })
                    for (int s = 0; s < 2; s++)
                    {
                        var d = Shapes.Box(par, Vector3.zero, V(1.0f, 2.6f, 0.06f), z < 6.9f ? glass : M("#B9C4CC", 0.7f), "Door").transform; float shut = O.x + dx + (s == 0 ? -0.5f : 0.5f);
                        d.position = V(shut, O.y + 1.3f, O.z + z); doors.Add((d, d.localPosition.x, d.localPosition.x + (s == 0 ? -0.95f : 0.95f)));
                    }
            // Off limits: the track, and the edge except at the doors.
            var gr = w.Grid; int ox = (int)O.x, oz = (int)O.z;
            for (int x = 0; x < Workplace.TrainW; x++) for (int z = 0; z < Workplace.TrainD; z++) if (z == 6 || z == 10 || z > 6 && (x < CarX0 || x >= CarX1) || z < 6 && x >= 34) gr.Block(new Vector2Int(ox + x, oz + z));
            for (int x = 11; x < 24; x++) gr.Block(new Vector2Int(ox + x, oz + 9));
            foreach (var x in new[] { 4, 5, 16, 17, 28, 29 }) gr.Block(new Vector2Int(ox + x, oz));
            string[] folk = { "Suit_Male", "Casual2_Female", "Casual_Male" }; for (int i = 0; i < 3; i++) { var a = Avatar.Spawn(car, folk[i], 1 + i, i * 2 % 6, i * 3 % 8, i, "Rider"); a.transform.position = P(new[] { 13.3f, 18.8f, 22.1f }[i], 0, 8.2f); a.transform.rotation = Quaternion.Euler(0, new[] { 160f, 200f, 90f }[i], 0); }
            At(0);
        }

        /// Come down the escalator at this station: the train is waiting with its doors open.
        public void At(int station)
        {
            Station = station; to = -1; run = 0; dwell = 0; open = 1; if (station == 0) dir = 1; if (station == 3) dir = -1;
            platform.localPosition = Vector3.zero; tunnel.localPosition = Vector3.zero; Show(); Gates(false); Doors();
        }

        void Show() { for (int s = 0; s < 4; s++) { looks[s].gameObject.SetActive(s == Station); next[s].gameObject.SetActive(s == Next); } }
        int Next => Mathf.Clamp(Station + dir, 0, 3);

        void Gates(bool block)
        {
            if (block == blocked) return; blocked = block;
            foreach (var x in DoorX) foreach (var dx in new[] { -1, 0 }) w.Grid.Block(new Vector2Int((int)(w.O.x + x) + dx, (int)w.O.z + 6), block);
        }

        void Doors() { foreach (var (t, a, b) in doors) { var p = t.localPosition; p.x = Mathf.Lerp(a, b, Mathf.SmoothStep(0, 1, open)); t.localPosition = p; } }

        void Update()
        {
            if (Hall.In != w || Avatar.Player == null) return;
            float dt = Time.deltaTime; var me = Avatar.Player.position; bool aboard = Riding(me), between = !aboard && me.z - w.O.z > 5.8f;
            if (run <= 0)
            {
                AirSounds.Train(0);
                // It never leaves on someone who is on their way out, and gives you longer when you've just arrived.
                bool walking = (me - last).sqrMagnitude > dt * dt * 0.09f; last = me; float wait = arrived ? 9 : 3.2f;
                if (!aboard) { dwell = 0; arrived = false; } else if (dwell > wait || !walking) dwell += dt;
                bool go = dwell > wait;
                open = Mathf.MoveTowards(open, go ? 0 : 1, dt * 1.6f); Doors();
                if (go) Gates(true); else if (open > 0.5f) Gates(false);
                if (between) dwell = Mathf.Min(dwell, 1);
                if (go && open <= 0) { AirSounds.Chime(); to = Next; run = 0.0001f; Leaving?.Invoke(to); }
                return;
            }
            // One trip: gather speed, run, and brake into the next station (about 11 seconds).
            const float T = 11, A = 3.5f; run += dt; float t = Mathf.Min(run, T), top = Stop / (T - A);
            float s = t < A ? top * t * t / (2 * A) : t < T - A ? top * (t - A / 2) : Stop - top * (T - t) * (T - t) / (2 * A), v = t < A ? top * t / A : t < T - A ? top : top * (T - t) / A;
            if (s > Stop / 2 && Station != to) { Station = to; if (Station == 0) dir = 1; if (Station == 3) dir = -1; Show(); }
            platform.localPosition = V(s < Stop / 2 ? -s : Stop - s, 0, 0); tunnel.localPosition = V(-(s % (Bay * 2)), 0, 0);
            foreach (var h in wheels) h.Rotate(0, 0, v * dt * 40);
            AirSounds.Train(v / top); if (run - dt < T - 4 && run >= T - 4) AirSounds.Chime();
            car.localPosition = V(0, Mathf.Sin(run * 9) * 0.006f * v / top, 0);
            if (run >= T) { platform.localPosition = Vector3.zero; run = 0; dwell = 0; to = -1; arrived = true; }
        }
    }
}
