using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Level 3, the Back Rooms: yellow wallpaper, damp carpet, humming lights, in every direction. The walls are panels
    /// that come and go where nobody's looking; there's always a way through, and somebody scratched it on the walls.
    public partial class Workplace
    {
        public const int MazeX = 17, MazeZ = 14; public const float MazeCell = 3, HallsW = 51, HallsD = 48, HallsH = 2.75f;
        /// The elevator's corner of the maze, the stairs' and the vent's.
        public static readonly Vector2Int LiftCell = new Vector2Int(8, 13), StairCell = new Vector2Int(13, 0), VentCell = new Vector2Int(0, 8);
        public BackHalls Halls { get; private set; }
        public Avatar TallMan { get; private set; }

        static Texture2D Wallpaper()
        {
            const int n = 128; var t = new Texture2D(n, n, TextureFormat.RGBA32, true); var rng = new System.Random(5);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                // Pale stripes, with a faint chevron down every other one.
                int col = x / 16; float s = col % 2 == 0 ? 1 : 0.955f; int cx = Mathf.Abs(x % 16 - 8), cy = (y + cx) % 16; if (col % 2 == 1 && cy < 2) s *= 0.88f; if (x % 16 == 0) s *= 0.94f;
                float dirt = 0.97f + 0.05f * Mathf.PerlinNoise(x * 0.05f, y * 0.05f) + (float)rng.NextDouble() * 0.02f; t.SetPixel(x, y, new Color(0.80f * s * dirt, 0.70f * s * dirt, 0.38f * s * dirt, 1));
            }
            t.wrapMode = TextureWrapMode.Repeat; t.Apply(true, true); return t;
        }

        /// A patch that soaked up through the carpet, with a crooked edge.
        static void Damp(Kit k, Material m, Vector3 c, float size, float seed)
        {
            const int n = 22; Vector3 Edge(int i) { float a = i % n * Mathf.PI * 2 / n, r = size * (1 + 0.24f * Mathf.Sin(a * 2 + seed) + 0.13f * Mathf.Sin(a * 3 + seed * 1.7f) + 0.07f * Mathf.Sin(a * 7 + seed * 3)); return c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r * 0.8f); }
            for (int i = 0; i < n; i++) k.Tri(m, c, Edge(i + 1), Edge(i), Vector2.zero, Vector2.right, Vector2.up);
        }

        IEnumerator BackRoomsSteps()
        {
            entryAt = P(25.5f, 0, 43.4f); centerAt = P(25, 0, 21); var paper = Look.Tex("backpaper", Wallpaper, 1, 0.05f); var carpet = Surf.Get("carpet", "#9C854B", 1); var tile = Look.Tile("#E2DAB0", "#A59B6C", 1); var skirting = Shapes.Mat(Shapes.Hex("#8E7B45"), 0.2f); var tube = Shapes.Glow(Shapes.Hex("#FFF6C8")); var frame = Shapes.Mat(Shapes.Hex("#B8AE84"), 0.3f); var dark = Shapes.Mat(Shapes.Hex("#17191C"), 0.4f); var steel = Surf.Get("brushed", "#8C9299", 1);
            yield return null;
            Look.Ground(root, new Rect(O.x, O.z, HallsW, 45), 0, carpet, "Carpet"); yield return null;
            var k = new Kit(); void Side(float x0, float z0, float x1, float z1) { bool ax = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); float len = ax ? x1 - x0 : z1 - z0; var c = P((x0 + x1) / 2, 0, (z0 + z1) / 2); k.Box(paper, c + Vector3.up * HallsH / 2, ax ? V(len, HallsH, 0.14f) : V(0.14f, HallsH, len), 0, 1); k.Box(skirting, c + Vector3.up * 0.06f, ax ? V(len, 0.12f, 0.18f) : V(0.18f, 0.12f, len), 0, 0.5f); }
            float sx = (StairCell.x + 0.5f) * MazeCell, vz = (VentCell.y + 0.5f) * MazeCell;
            Side(0, -0.07f, sx - 0.65f, -0.07f); Side(sx + 0.65f, -0.07f, HallsW, -0.07f); k.Box(paper, P(sx, 2.5f, -0.07f), V(1.3f, 0.5f, 0.14f), 0, 1, true, true); Side(HallsW + 0.07f, 0, HallsW + 0.07f, 42); Side(-0.07f, 0, -0.07f, 42);
            // The bay in front of the elevator.
            Side(0, 42.07f, 24, 42.07f); Side(27, 42.07f, HallsW, 42.07f); Side(23.93f, 42, 23.93f, 45); Side(27.07f, 42, 27.07f, 45); for (int x = 0; x < (int)HallsW; x++) if (x < 24 || x > 26) for (int z = 42; z < 48; z++) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z));
            WallX(42, 0, (int)HallsW, 24, 25, 26); LevelLift(k, 25.5f, 45, "3", "#8E7B45"); foreach (var s in new[] { -2.0f, 2.0f }) k.Box(paper, P(25.5f + s, 1.4f, 45.02f), V(1.6f, 2.8f, 0.1f), 0, 1); yield return null;
            k.Box(tile, P(HallsW / 2, HallsH + 0.05f, 21), V(HallsW, 0.1f, 42), 0, 0.5f, false, true); k.Box(tile, P(25.5f, HallsH + 0.05f, 43.5f), V(3.2f, 0.1f, 3), 0, 0.5f, false, true);
            var lamps = new List<Vector3>(); for (int x = 0; x < MazeX; x++) { for (int z = 0; z < MazeZ; z++) { if ((x * 7 + z * 11) % 5 == 0) continue; var c = P((x + 0.5f) * MazeCell, HallsH, (z + 0.5f) * MazeCell); k.Box(frame, c - Vector3.up * 0.005f, V(1.34f, 0.03f, 0.72f), 0, 0.5f, false, true); k.Box(tube, c - Vector3.up * 0.02f, V(1.22f, 0.03f, 0.6f), 0, 0.5f, false, true); foreach (var o in new[] { -0.15f, 0.15f }) k.Box(frame, c - Vector3.up * 0.036f + Vector3.forward * o, V(1.2f, 0.006f, 0.02f), 0, 0.5f, false, true); lamps.Add(c); } if (x % 4 == 3) yield return null; }
            k.Box(tube, P(25.5f, HallsH - 0.02f, 43.4f), V(1.2f, 0.03f, 0.6f), 0, 0.5f, false, true); lamps.Add(P(25.5f, HallsH, 43.4f));
            // Damp patches, sockets at the wrong height, and a vent somebody has been using.
            var damp = Shapes.Mat(Shapes.Hex("#6E5C2E"), 0.55f); var rng = new System.Random(9); for (int i = 0; i < 26; i++) Damp(k, damp, P(rng.Next(3, 48), 0.004f + i * 0.0002f, rng.Next(2, 40)), 0.3f + (float)rng.NextDouble() * 0.7f, i * 2.3f);
            VentMouth(k, V(0, 0, vz), 90, Shapes.Mat(Shapes.Hex("#B8AE84"), 0.4f));
            // The door to the stairs is a plain grey door frame with green light coming up it.
            k.Box(dark, P(sx, 1.1f, -1.9f), V(1.3f, 2.4f, 0.05f), 0, 0.5f); foreach (var s in new[] { -0.7f, 0.7f }) k.Box(Surf.Get("concrete", "#6E7468", 1), P(sx + s, 1.15f, -1), V(0.1f, 2.4f, 1.9f), 0, 0.5f); foreach (var s in new[] { -0.7f, 0.7f }) k.Box(steel, P(sx + s, 1.15f, 0.02f), V(0.12f, 2.3f, 0.12f), 0, 0.5f); k.Box(steel, P(sx, 2.3f, 0.02f), V(1.52f, 0.12f, 0.12f), 0, 0.5f, true, true); for (int i = 0; i < 5; i++) k.Box(Surf.Get("slabs", "#59645F", 1), P(sx, -0.1f - i * 0.2f, -0.3f - i * 0.3f), V(1.3f, 0.2f, 0.3f), 0, 0.5f); k.Box(Shapes.Glow(Shapes.Hex("#4FE08A")), P(sx, 2.52f, 0.02f), V(0.6f, 0.2f, 0.05f), 0, 0.5f, true, true);
            // What's left in the rooms: always one thing, always alone.
            void Off(Kit q, int x, int z) => Grid.Block(HouseGrid.ToCell(P(x * MazeCell + 0.5f, 0, z * MazeCell + 0.5f))); foreach (var (x, z) in new[] { (3, 4), (11, 9), (6, 2), (14, 11), (1, 12), (9, 6) }) Off(k, x, z); Phone(k, P(9.6f, 0, 12.6f), 200, "#17181B"); k.Tube(dark, P(9.7f, 0.03f, 12.8f), P(10.1f, 0.03f, 13.1f), 0.016f, 8); HallsPile(k, 44.6f, 33.6f);
            var shell = k.BuildSteps(root, "Halls", false, true); while (shell.MoveNext()) yield return null;
            Put(new[] { "chair" }, V(33.6f, 0, 27.6f), 40, V(0.45f, 0.9f, 0.45f), false); Put(new[] { "filing" }, V(18.55f, 0, 6.5f), 90, V(0.7f, 1.35f, 0.7f), false); yield return null; Put(new[] { "copier" }, V(3.6f, 0, 36.6f), 20, V(0.9f, 1.05f, 0.7f), false); Put(new[] { "waterCooler" }, V(27.5f, 0, 18.5f), 45, V(0.4f, 1.2f, 0.4f), false); yield return null;

            Station(BoxAt("Stairs down", V(sx, 1.1f, -0.2f), V(1.3f, 2.2f, 0.8f)), "stairs", "Stairs down", V(sx, 0, 0.9f), 180); Station(BoxAt("Vent", V(0.2f, 0.6f, vz), V(0.6f, 1.2f, 1.3f)), "vent", "A loose vent", V(1.1f, 0, vz), 270);
            Halls = root.gameObject.AddComponent<BackHalls>(); var set = Halls.Set(this, paper, skirting, lamps); while (set.MoveNext()) yield return null;
            TallMan = Avatar.Spawn(root, "Casual_Bald", 1, 0, 106, 106, "Somebody"); TallMan.transform.position = P(4.5f, 0, 4.5f); TallMan.transform.localScale = new Vector3(1.06f, 1.27f, 1.06f); TallMan.AutoLook = false; TallMan.Play("idle", false, true); Halls.Someone = TallMan; yield return null;
            // The photo's in the far corner from the stairs, where a chair is turned to the wall.
            HidePhoto(3, V(50.98f, 1.5f, 40.4f), 270, V(50.0f, 0, 40.4f), 90);
        }

        void HallsPile(Kit k, float x, float z) { for (int i = 0; i < 7; i++) k.Box(Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#D9CFA8" : "#C9B98E"), 0.1f), P(x + i * 3 % 5 * 0.09f - 0.2f, 0.05f + i * 0.07f, z), V(0.5f, 0.07f, 0.36f), i * 11, 0.5f); }
    }

    /// The walls of the Back Rooms, and what walks between them.
    public class BackHalls : MonoBehaviour
    {
        const int NX = Workplace.MazeX, NZ = Workplace.MazeZ; const float C = Workplace.MazeCell, H = Workplace.HallsH;
        static readonly Vector2Int[] Ways = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
        Workplace w; readonly bool[,] wx = new bool[NX, NZ], wz = new bool[NX, NZ];        // the wall on the far x side, and the far z side, of each square
        readonly GameObject[,] px = new GameObject[NX, NZ], pz = new GameObject[NX, NZ], posts = new GameObject[NX, NZ];
        readonly int[,] far = new int[NX, NZ], trial = new int[NX, NZ]; readonly Queue<Vector2Int> queue = new Queue<Vector2Int>();
        class Mark { public Transform T; public Vector2Int At = new Vector2Int(-1, -1), Way; } readonly List<Mark> marks = new List<Mark>();
        readonly Light[] lights = new Light[6]; List<Vector3> lamps; System.Random rng; float clock; Mesh panelMesh;
        public Avatar Someone; public int Changes { get; private set; }
        /// Somebody has seen you and is coming (1), or is just walking (0). Caught: they've got to you.
        public bool Hunting { get; private set; }
        public bool Caught; float seenAt = -99, stareUntil; Vector3 lastSeen; Vector2Int goal; bool hasGoal;

        Vector3 Mid(Vector2Int c) => w.O + new Vector3((c.x + 0.5f) * C, 0, (c.y + 0.5f) * C);
        Vector2Int CellOf(Vector3 p) => new Vector2Int(Mathf.Clamp(Mathf.FloorToInt((p.x - w.O.x) / C), 0, NX - 1), Mathf.Clamp(Mathf.FloorToInt((p.z - w.O.z) / C), 0, NZ - 1));
        static bool In(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < NX && c.y < NZ;

        bool Wall(Vector2Int a, Vector2Int d)
        {
            var b = a + d; if (!In(b)) return true;
            return d.x > 0 ? wx[a.x, a.y] : d.x < 0 ? wx[b.x, b.y] : d.y > 0 ? wz[a.x, a.y] : wz[b.x, b.y];
        }

        void SetWall(bool alongZ, int x, int z, bool on)
        {
            // alongZ: the panel between (x, z) and (x + 1, z), which runs along z.
            (alongZ ? wx : wz)[x, z] = on; (alongZ ? px : pz)[x, z].SetActive(on); int ox = (int)w.O.x, oz = (int)w.O.z;
            for (int i = 0; i < 3; i++)
                if (alongZ) w.Grid.SetWall(new Vector2Int(ox + x * 3 + 2, oz + z * 3 + i), new Vector2Int(ox + x * 3 + 3, oz + z * 3 + i), on);
                else w.Grid.SetWall(new Vector2Int(ox + x * 3 + i, oz + z * 3 + 2), new Vector2Int(ox + x * 3 + i, oz + z * 3 + 3), on);
            for (int dx = -1; dx <= 0; dx++) for (int dz = -1; dz <= 0; dz++) Post(x + (alongZ ? 0 : dx), z + (alongZ ? dz : 0));
        }

        /// The post where four squares meet stands as long as any wall comes to it.
        void Post(int x, int z) { if (x < 0 || z < 0 || x >= NX - 1 || z >= NZ - 1 || posts[x, z] == null) return; posts[x, z].SetActive(wx[x, z] || wx[x, z + 1] || wz[x, z] || wz[x + 1, z]); }

        public IEnumerator Set(Workplace place, Material paper, Material skirting, List<Vector3> at)
        {
            w = place; lamps = at; rng = new System.Random(System.Environment.TickCount);
            GameObject Make(string name, Vector3 size) { var k = new Kit(); k.Box(paper, new Vector3(0, H / 2, 0), new Vector3(size.x, H, size.z), 0, 1); k.Box(skirting, new Vector3(0, 0.06f, 0), new Vector3(size.x + 0.04f, 0.12f, size.z + 0.04f), 0, 0.5f); var g = k.Build(transform, name, false); return g; }
            var panel = Make("Panel", new Vector3(C - 0.02f, 0, 0.13f)); var post = Make("Post", new Vector3(0.2f, 0, 0.2f)); int n = 0;
            for (int x = 0; x < NX; x++) for (int z = 0; z < NZ; z++)
            {
                if (x < NX - 1) { px[x, z] = Instantiate(panel, transform); px[x, z].transform.SetPositionAndRotation(w.O + new Vector3((x + 1) * C, 0, (z + 0.5f) * C), Quaternion.Euler(0, 90, 0)); }
                if (z < NZ - 1) { pz[x, z] = Instantiate(panel, transform); pz[x, z].transform.SetPositionAndRotation(w.O + new Vector3((x + 0.5f) * C, 0, (z + 1) * C), Quaternion.identity); }
                if (x < NX - 1 && z < NZ - 1) { posts[x, z] = Instantiate(post, transform); posts[x, z].transform.position = w.O + new Vector3((x + 1) * C, 0, (z + 1) * C); }
                if (++n % 24 == 0) yield return null;
            }
            panel.SetActive(false); post.SetActive(false); yield return null;
            // Every wall up, then a way dug to every square, then plenty more knocked out so it's halls and not a hedge.
            for (int x = 0; x < NX; x++) for (int z = 0; z < NZ; z++) { wx[x, z] = x < NX - 1; wz[x, z] = z < NZ - 1; }
            var been = new bool[NX, NZ]; var stack = new Stack<Vector2Int>(); stack.Push(Workplace.LiftCell); been[Workplace.LiftCell.x, Workplace.LiftCell.y] = true;
            void Open(Vector2Int a, Vector2Int d) { if (d.x > 0) wx[a.x, a.y] = false; else if (d.x < 0) wx[a.x - 1, a.y] = false; else if (d.y > 0) wz[a.x, a.y] = false; else wz[a.x, a.y - 1] = false; }
            while (stack.Count > 0) { var c = stack.Peek(); int s = rng.Next(4); bool dug = false; for (int i = 0; i < 4 && !dug; i++) { var d = Ways[(s + i) % 4]; var b = c + d; if (!In(b) || been[b.x, b.y]) continue; Open(c, d); been[b.x, b.y] = true; stack.Push(b); dug = true; } if (!dug) stack.Pop(); }
            for (int x = 0; x < NX; x++) for (int z = 0; z < NZ; z++) { if (x < NX - 1 && rng.Next(100) < 34) wx[x, z] = false; if (z < NZ - 1 && rng.Next(100) < 34) wz[x, z] = false; }
            n = 0; for (int x = 0; x < NX; x++) for (int z = 0; z < NZ; z++) { if (x < NX - 1) SetWall(true, x, z, wx[x, z]); if (z < NZ - 1) SetWall(false, x, z, wz[x, z]); if (++n % 40 == 0) yield return null; }
            Flood(far); yield return null;
            // Scratches: a lizard with its nose the way you should go, and three claw marks.
            var ink = Shapes.Mat(Shapes.Hex("#4A3512"), 0.1f); GameObject first = null;
            for (int i = 0; i < 34; i++)
            {
                if (first == null) { var k = new Kit(); Workplace.Lizard(k, ink, Vector3.zero, Quaternion.identity, 0.42f); for (int j = -1; j <= 1; j++) k.Box(ink, new Vector3(j * 0.05f, 0.34f - Mathf.Abs(j) * 0.03f, 0), new Vector3(0.008f, 0.12f, 0.002f), Quaternion.Euler(0, 0, j * 24), Vector2.one, true, true); first = k.Build(transform, "Scratch", false); marks.Add(new Mark { T = first.transform }); }
                else marks.Add(new Mark { T = Instantiate(first, transform).transform });
            }
            Remark(true);
            for (int i = 0; i < lights.Length; i++) { var l = lights[i] = new GameObject("Tube light").AddComponent<Light>(); l.transform.SetParent(transform, false); l.type = LightType.Point; l.range = 7.5f; l.intensity = 3; l.color = Shapes.Hex("#FFF0B0"); l.shadows = LightShadows.None; }
        }

        /// How many squares from the stairs, everywhere. False if some square can't get there.
        bool Flood(int[,] into)
        {
            for (int x = 0; x < NX; x++) for (int z = 0; z < NZ; z++) into[x, z] = -1; queue.Clear(); queue.Enqueue(Workplace.StairCell); into[Workplace.StairCell.x, Workplace.StairCell.y] = 0; int n = 1;
            while (queue.Count > 0) { var c = queue.Dequeue(); foreach (var d in Ways) { var b = c + d; if (Wall(c, d) || into[b.x, b.y] >= 0) continue; into[b.x, b.y] = into[c.x, c.y] + 1; queue.Enqueue(b); n++; } }
            return n == NX * NZ;
        }

        Vector2Int Next(int[,] map, Vector2Int c) { foreach (var d in Ways) if (!Wall(c, d) && map[c.x + d.x, c.y + d.y] == map[c.x, c.y] - 1) return d; return Vector2Int.zero; }

        /// The way toward a spot, one square at a time.
        Vector2Int Toward(Vector2Int from, Vector2Int to)
        {
            if (from == to) return Vector2Int.zero; var m = trial; for (int x = 0; x < NX; x++) for (int z = 0; z < NZ; z++) m[x, z] = -1; queue.Clear(); queue.Enqueue(to); m[to.x, to.y] = 0;
            while (queue.Count > 0) { var c = queue.Dequeue(); if (c == from) break; foreach (var d in Ways) { var b = c + d; if (Wall(c, d) || m[b.x, b.y] >= 0) continue; m[b.x, b.y] = m[c.x, c.y] + 1; queue.Enqueue(b); } }
            return Next(m, from);
        }

        /// No wall between two spots.
        public bool Clear(Vector3 a, Vector3 b)
        {
            a -= w.O; b -= w.O; a.y = b.y = 0; float len = (b - a).magnitude; int n = Mathf.CeilToInt(len / 0.12f); int cx = Mathf.FloorToInt(a.x / C), cz = Mathf.FloorToInt(a.z / C);
            if (cx < 0 || cz < 0 || cx >= NX) return true;
            for (int i = 1; i <= n; i++)
            {
                var p = Vector3.Lerp(a, b, i / (float)n); int x = Mathf.FloorToInt(p.x / C), z = Mathf.FloorToInt(p.z / C); if (x == cx && z == cz) continue;
                bool bay = cz >= NZ || z >= NZ; if (bay) { if (p.x < 24.1f || p.x > 26.9f || p.z > 45) return false; cx = x; cz = z; continue; }
                if (x < 0 || z < 0 || x >= NX || z >= NZ) return false;
                if (x != cx && Wall(new Vector2Int(cx, cz), new Vector2Int(x > cx ? 1 : -1, 0))) return false; if (z != cz && Wall(new Vector2Int(x, cz), new Vector2Int(0, z > cz ? 1 : -1))) return false; cx = x; cz = z;
            }
            return true;
        }

        /// Whether any of it could be in the picture right now.
        bool Seen(Vector3 mid, Vector3 along, Vector3 eye, Camera cam)
        {
            foreach (var t in new[] { 0f, -1.4f, 1.4f, -0.7f, 0.7f })
            {
                var p = mid + along * t; var v = cam.WorldToViewportPoint(p + Vector3.up * 1.4f); if (v.z < 0.2f || v.x < -0.25f || v.x > 1.25f) continue;
                if (Clear(eye, p + (eye - p).normalized * 0.25f)) return true;
            }
            return false;
        }

        bool SeenMark(Mark m, Vector3 eye, Camera cam) => m.At.x >= 0 && Seen(m.T.position, Vector3.zero, eye, cam);

        void Update()
        {
            if (w == null || w.Unfinished || lights[lights.Length - 1] == null || Avatar.Player == null) return; var cam = Camera.main; if (cam == null) return;
            var me = Avatar.Player.position; bool here = (me - (w.O + new Vector3(25, 0, 22))).sqrMagnitude < 45 * 45; if (!here) return; float dt = Mathf.Min(Time.deltaTime, 0.1f);
            Walkabout(me, dt); Lamps(me);
            if ((clock -= dt) > 0) return; clock = 0.3f; for (int i = 0; i < 4; i++) if (Shift(me, cam)) break;
        }

        /// One wall comes or goes, somewhere near that you can't see.
        bool Shift(Vector3 me, Camera cam)
        {
            bool alongZ = rng.Next(2) == 0; var c = CellOf(me); int x = c.x + rng.Next(-5, 6), z = c.y + rng.Next(-5, 6); if (x < 0 || z < 0 || x >= (alongZ ? NX - 1 : NX) || z >= (alongZ ? NZ : NZ - 1)) return false;
            var mid = w.O + (alongZ ? new Vector3((x + 1) * C, 0, (z + 0.5f) * C) : new Vector3((x + 0.5f) * C, 0, (z + 1) * C)); var along = alongZ ? Vector3.forward : Vector3.right; var eye = cam.transform.position; var flat = mid - me; flat.y = 0;
            if (flat.magnitude < 2.4f || Seen(mid, along, eye, cam) || Someone != null && (Someone.transform.position - mid).sqrMagnitude < 5) return false;
            var map = alongZ ? wx : wz; bool on = !map[x, z]; int up = 0; for (int i = 0; i < NX; i++) for (int j = 0; j < NZ; j++) { if (wx[i, j]) up++; if (wz[i, j]) up++; } if (on && up > 215 || !on && up < 150) return false;
            map[x, z] = on; bool ok = Flood(trial);
            // Nothing you can see scratched on a wall may turn out to be wrong.
            if (ok) foreach (var m in marks) if (SeenMark(m, eye, cam) && (Next(trial, m.At) != m.Way || !HasSide(m))) { ok = false; break; }
            if (!ok) { map[x, z] = !on; return false; }
            SetWall(alongZ, x, z, on); Flood(far); Remark(false); Changes++; return true;
        }

        bool HasSide(Mark m) { var n = (m.T.position - Mid(m.At)); var d = Mathf.Abs(n.x) > Mathf.Abs(n.z) ? new Vector2Int(n.x > 0 ? 1 : -1, 0) : new Vector2Int(0, n.z > 0 ? 1 : -1); return Wall(m.At, d); }

        void Remark(bool all)
        {
            var cam = all ? null : Camera.main; var eye = cam != null ? cam.transform.position : Vector3.zero; int used = 0; var keep = new HashSet<Vector2Int>(); var free = new List<Mark>();
            foreach (var m in marks) if (!all && cam != null && SeenMark(m, eye, cam)) keep.Add(m.At); else { free.Add(m); m.At = new Vector2Int(-1, -1); m.T.gameObject.SetActive(false); }
            for (int x = 0; x < NX && used < free.Count; x++) for (int z = 0; z < NZ && used < free.Count; z++)
            {
                var c = new Vector2Int(x, z); if ((x * 5 + z * 3) % 4 != 0 && c != Workplace.LiftCell || keep.Contains(c) || c == Workplace.StairCell) continue; var d = Next(far, c); if (d == Vector2Int.zero) continue;
                foreach (var s in new[] { new Vector2Int(-d.y, d.x), new Vector2Int(d.y, -d.x) })
                {
                    if (!Wall(c, s)) continue; var n = new Vector3(-s.x, 0, -s.y); var at = Mid(c) - n * (C / 2 - 0.075f) + Vector3.up * 1.38f; if (!all && cam != null && Seen(at, Vector3.zero, eye, cam)) break;
                    var m = free[used++]; m.At = c; m.Way = d; var right = Vector3.Cross(Vector3.up, -n); m.T.SetPositionAndRotation(at, Quaternion.LookRotation(-n) * Quaternion.Euler(0, 0, Vector3.Dot(right, new Vector3(d.x, 0, d.y)) > 0 ? -90 : 90)); m.T.gameObject.SetActive(true); break;
                }
            }
        }

        /// The nearest few tubes are real lights. They stutter when somebody is close.
        void Lamps(Vector3 me)
        {
            float near = Someone != null ? (Someone.transform.position - me).magnitude : 99; float shake = Mathf.InverseLerp(11, 4, near);
            for (int i = 0; i < lights.Length; i++)
            {
                Vector3 best = default; float bd = 1e9f; foreach (var p in lamps) { float d = (p - me).sqrMagnitude; if (d >= bd) continue; bool taken = false; for (int j = 0; j < i; j++) if ((lights[j].transform.position - (p - Vector3.up * 0.4f)).sqrMagnitude < 0.1f) { taken = true; break; } if (!taken) { bd = d; best = p; } }
                lights[i].transform.position = best - Vector3.up * 0.4f; float f = Mathf.PerlinNoise(Time.time * 17, i * 5.3f); lights[i].intensity = 3 * (f < 0.25f + shake * 0.45f ? 0.35f : 1) * Mathf.InverseLerp(260, 60, bd);
            }
        }

        // ---------- Somebody ----------

        public void SendAway(Vector3 me) { Hunting = false; Caught = false; seenAt = -99; var c = CellOf(me); Someone.transform.position = Mid(new Vector2Int(c.x > NX / 2 ? 1 : NX - 2, c.y > NZ / 2 ? 1 : NZ - 2)); hasGoal = false; }

        /// For the test tour: stands them somewhere.
        public void PutSomeone(Vector3 at) { Someone.transform.position = at; hasGoal = false; }
        /// For the test tour and for anyone lost: the next square on the way to the stairs from here.
        public Vector3 WayOut(Vector3 from) { var c = CellOf(from); var d = Next(far, c); return Mid(c + d); }
        public int StepsOut(Vector3 from) { var c = CellOf(from); return far[c.x, c.y]; }

        void Walkabout(Vector3 me, float dt)
        {
            if (Someone == null || Caught) return; var t = Someone.transform; var p = t.position; var to = me - p; to.y = 0; float d = to.magnitude, now = Time.time;
            bool bay = me.z - w.O.z > NZ * C; bool sees = !bay && d < 15 && (d < 2.5f || Vector3.Angle(t.forward, to) < 62 || Hunting) && Clear(p, me);
            if (sees) { if (!Hunting) { Hunting = true; stareUntil = now + 1.3f; Someone.LookAt = me + Vector3.up * 1.6f; } seenAt = now; lastSeen = me; }
            else if (Hunting && now - seenAt > 6) { Hunting = false; hasGoal = false; Someone.LookAt = null; }
            if (Hunting) Someone.LookAt = me + Vector3.up * 1.6f;
            if (d < 1.05f && Hunting && now > stareUntil && !bay) { Caught = true; return; }
            float speed = Hunting ? now < stareUntil ? 0 : 2.5f : 1.15f; var c = CellOf(p); Vector3 aim;
            if (Hunting && sees) aim = me; else
            {
                var want = Hunting ? CellOf(lastSeen) : goal; if (!Hunting && (!hasGoal || c == goal)) { goal = new Vector2Int(rng.Next(NX), rng.Next(NZ)); hasGoal = true; want = goal; }
                var way = Toward(c, want); aim = way == Vector2Int.zero ? Mid(c) : Mid(c + way); var off = p - Mid(c);
                // Round the corner by way of the middle of the square, not through the post.
                if (way.x != 0 && Mathf.Abs(off.z) > 0.35f || way.y != 0 && Mathf.Abs(off.x) > 0.35f) aim = Mid(c);
            }
            var go = aim - p; go.y = 0; if (go.magnitude > 0.08f && speed > 0) { var step = go.normalized * Mathf.Min(speed * dt, go.magnitude); if (Clear(p, p + step + go.normalized * 0.2f) || !Hunting) t.position = p + step; }
            var face = Hunting && now < stareUntil ? to : go; if (face.sqrMagnitude > 0.01f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(face), 1 - Mathf.Exp(-dt * 5)); Someone.Play(speed > 0 ? "walk" : "idle", false, true);
        }
    }
}
