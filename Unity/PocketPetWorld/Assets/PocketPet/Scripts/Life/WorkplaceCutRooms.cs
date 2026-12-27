using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Rooms cut out of solid rock: a floor plan made of rectangles with a meter of wall between them. You name the
    /// rooms and the doorways, and every wall, header, door frame, ceiling and blocked square follows from that.
    public partial class Workplace
    {
        /// How a cut room is finished.
        class CutLook { public Material Floor, Wall, Dado, Trim, Ceiling; public float DadoH = 1; public bool Panels; }

        class CutRoom { public Rect At; public float H; public CutLook F; }

        readonly List<CutRoom> cutRooms = new List<CutRoom>();

        /// Solid wall here: closed floor that isn't in any of the rooms (furniture is closed floor too, but it's in one).
        public bool InRock(Vector3 p)
        {
            if (cutRooms.Count == 0 || Grid.Walkable(HouseGrid.ToCell(p))) return false; var at = new Vector2(p.x - O.x, p.z - O.z);
            foreach (var r in cutRooms) if (r.At.Contains(at)) return false; return true;
        }

        public bool RockBetween(Vector3 a, Vector3 b)
        {
            if (cutRooms.Count == 0) return false; var d = b - a; d.y = 0; int n = Mathf.CeilToInt(d.magnitude / 0.2f);
            for (int i = 1; i < n; i++) if (InRock(a + d * ((float)i / n))) return true; return false;
        }
        readonly List<(Rect r, float h)> cutZones = new List<(Rect, float)>();
        readonly List<(bool alongX, float edge, float a, float b, float h)> cutGaps = new List<(bool, float, float, float, float)>();
        readonly List<(bool alongX, float cell, float a, float b, float h, bool frame)> cutDoors = new List<(bool, float, float, float, float, bool)>();
        bool[,] cut;

        void CutCells(float x0, float z0, float x1, float z1)
        {
            if (cut == null) cut = new bool[(int)W, (int)D];
            for (int x = (int)x0; x < x1; x++) for (int z = (int)z0; z < z1; z++) cut[x, z] = true;
        }

        CutRoom Cut(float x0, float z0, float x1, float z1, float h, CutLook f)
        {
            var r = new CutRoom { At = Rect.MinMaxRect(x0, z0, x1, z1), H = h, F = f };
            CutCells(x0, z0, x1, z1); cutRooms.Add(r); cutZones.Add((r.At, h)); return r;
        }

        /// Two rooms that run into each other along this edge, with no wall between.
        void CutGap(bool alongX, float edge, float a, float b, float h) => cutGaps.Add((alongX, edge, a, b, h));

        /// A doorway through the wall that fills row (or column) cell, open from a to b.
        void CutDoor(bool alongX, int cell, float a, float b, float h = 2.3f, bool frame = true)
        {
            CutGap(alongX, cell, a, b, h); CutGap(alongX, cell + 1, a, b, h); cutDoors.Add((alongX, cell, a, b, h, frame));
            var r = alongX ? Rect.MinMaxRect(a, cell - 0.9f, b, cell + 1.9f) : Rect.MinMaxRect(cell - 0.9f, a, cell + 1.9f, b); cutZones.Add((r, h));
            if (alongX) CutCells(a, cell, b, cell + 1); else CutCells(cell, a, cell + 1, b);
        }

        /// Everything that isn't a room or a doorway is rock.
        void CutTheRest() { for (int x = 0; x < (int)W; x++) for (int z = 0; z < (int)D; z++) if (!cut[x, z]) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z)); }

        Rect CutAt(float x, float z)
        {
            foreach (var (r, _) in cutZones) if (r.Contains(new Vector2(x, z))) return Rect.MinMaxRect(O.x + r.xMin, O.z + r.yMin, O.x + r.xMax, O.z + r.yMax);
            return Rect.MinMaxRect(O.x + x - 1, O.z + z - 1, O.x + x + 1, O.z + z + 1);
        }

        float CutCeiling(float x, float z) { foreach (var (r, h) in cutZones) if (r.Contains(new Vector2(x, z))) return h - 0.12f; return 2.2f; }

        /// The walls, floors and ceilings: all of them, or only rooms r0 to r1 and doorways d0 to d1 for one building.
        System.Collections.IEnumerator CutWalls(Kit k, int r0 = 0, int r1 = -1, int d0 = 0, int d1 = -1)
        {
            if (r1 < 0) r1 = cutRooms.Count; if (d1 < 0) d1 = cutDoors.Count;
            for (int n = r0; n < r1; n++)
            {
                var r = cutRooms[n]; var a = r.At; if (r.F.Floor != null) Look.Ground(root, new Rect(O.x + a.xMin, O.z + a.yMin, a.width, a.height), 0, r.F.Floor, "Floor " + n);
                CutSide(k, r, true, a.yMin, a.xMin, a.xMax, 1); CutSide(k, r, true, a.yMax, a.xMin, a.xMax, -1); CutSide(k, r, false, a.xMin, a.yMin, a.yMax, 1); CutSide(k, r, false, a.xMax, a.yMin, a.yMax, -1);
                if (r.F.Ceiling != null) k.Box(r.F.Ceiling, P(a.center.x, r.H + 0.05f, a.center.y), V(a.width + 0.2f, 0.1f, a.height + 0.2f), 0, 0.5f, false, true);
                yield return null;
            }
            for (int i = d0; i < d1; i++) { var (alongX, cell, a, b, h, frame) = cutDoors[i]; CutPassage(k, alongX, cell, a, b, h, frame, cutRooms[r0].F); }
            yield return null;
        }

        /// One side of a room, seen from inside it. way: which way into the room (+1 toward larger x or z).
        void CutSide(Kit k, CutRoom r, bool alongX, float edge, float from, float to, int way)
        {
            var f = r.F;
            Vector3 At(float u, float y, float off) => alongX ? P(u, y, edge + way * off) : P(edge + way * off, y, u);
            Vector3 S(float len, float h, float t) => alongX ? V(len, h, t) : V(t, h, len);
            var open = new List<(float a, float b, float h)>();
            foreach (var g in cutGaps) if (g.alongX == alongX && Mathf.Abs(g.edge - edge) < 0.01f && g.b > from + 0.01f && g.a < to - 0.01f) open.Add((Mathf.Max(g.a, from), Mathf.Min(g.b, to), g.h));
            open.Sort((p, q) => p.a.CompareTo(q.a));
            void Solid(float a, float b)
            {
                float len = b - a, mid = (a + b) / 2; if (len < 0.02f) return;
                k.Box(f.Wall, At(mid, r.H / 2, -0.05f), S(len, r.H, 0.1f), 0, 0.5f);
                if (f.Dado != null)
                {
                    k.Box(f.Dado, At(mid, f.DadoH / 2, 0.012f), S(len, f.DadoH, 0.05f), 0, 0.5f);
                    if (f.Panels)
                    {
                        // Raised panels, as many as fit.
                        int c = Mathf.Max(1, Mathf.RoundToInt(len / 1.25f)); float w = len / c; if (w > 0.35f)
                            for (int i = 0; i < c; i++) { float u = a + (i + 0.5f) * w, ph = f.DadoH - 0.42f; k.Box(f.Trim, At(u, 0.16f + f.DadoH / 2 - 0.08f, 0.04f), S(w - 0.2f, ph, 0.014f), 0, 0.5f, true, true); k.Box(f.Dado, At(u, 0.16f + f.DadoH / 2 - 0.08f, 0.05f), S(w - 0.3f, ph - 0.1f, 0.018f), 0, 0.5f, true, true); }
                    }
                    k.Box(f.Trim, At(mid, f.DadoH, 0.04f), S(len, 0.06f, 0.08f), 0, 0.5f, true, true);
                }
                if (f.Trim != null) { k.Box(f.Trim, At(mid, 0.07f, 0.045f), S(len, 0.14f, 0.05f), 0, 0.5f); }
            }
            float at = from;
            foreach (var (a, b, h) in open)
            {
                if (a > at) Solid(at, a);
                if (h < r.H - 0.02f) k.Box(f.Wall, At((a + b) / 2, (h + r.H) / 2, -0.05f), S(b - a, r.H - h, 0.1f), 0, 0.5f, true, true);
                at = Mathf.Max(at, b);
            }
            Solid(at, to);
            if (f.Trim != null) k.Box(f.Trim, At((from + to) / 2, r.H - 0.08f, 0.05f), S(to - from, 0.14f, 0.1f), 0, 0.5f, true, true);
        }

        /// The meter of wall you walk through, lined, with a frame on both faces.
        void CutPassage(Kit k, bool alongX, float cell, float a, float b, float h, bool frame, CutLook f)
        {
            Vector3 At(float u, float y, float t) => alongX ? P(u, y, cell + t) : P(cell + t, y, u);
            Vector3 S(float len, float hh, float t) => alongX ? V(len, hh, t) : V(t, hh, len);
            var r = alongX ? new Rect(O.x + a, O.z + cell, b - a, 1) : new Rect(O.x + cell, O.z + a, 1, b - a); Look.Ground(root, r, 0.001f, f.Floor ?? f.Dado, "Sill");
            foreach (var (u, s) in new[] { (a, -1), (b, 1) }) k.Box(f.Trim, At(u + s * 0.05f, h / 2, 0.5f), S(0.1f, h, 1.0f), 0, 0.5f);
            k.Box(f.Trim, At((a + b) / 2, h + 0.05f, 0.5f), S(b - a + 0.2f, 0.1f, 1.0f), 0, 0.5f, true, true);
            if (!frame) return;
            foreach (var t in new[] { -0.04f, 1.04f })
            {
                foreach (var (u, s) in new[] { (a, -1), (b, 1) }) k.Box(f.Trim, At(u + s * 0.07f, (h + 0.14f) / 2, t), S(0.16f, h + 0.14f, 0.12f), 0, 0.5f, true, true);
                k.Box(f.Trim, At((a + b) / 2, h + 0.1f, t), S(b - a + 0.46f, 0.2f, 0.16f), 0, 0.5f, true, true);
            }
        }

        /// A flat ring facing down (the steps of a round ceiling).
        void RingBelow(Kit k, Material m, Vector3 c, float r0, float r1, int sides)
        {
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides, b = (i + 1) * Mathf.PI * 2 / sides; Vector3 D(float t) => new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t));
                Vector3 p = c + D(a) * r0, q = c + D(b) * r0, s = c + D(b) * r1, t2 = c + D(a) * r1;
                k.Quad(m, p, t2, s, q, new Vector2(p.x, p.z) * 0.5f, new Vector2(t2.x, t2.z) * 0.5f, new Vector2(s.x, s.z) * 0.5f, new Vector2(q.x, q.z) * 0.5f);
                k.Quad(m, q, s, t2, p, new Vector2(q.x, q.z) * 0.5f, new Vector2(s.x, s.z) * 0.5f, new Vector2(t2.x, t2.z) * 0.5f, new Vector2(p.x, p.z) * 0.5f);
            }
        }

        // ---------- The photos ----------

        /// The snapshot somebody hid on this level: a print with a white border, taped up. yaw is the way it faces.
        public Transform PhotoPrint { get; private set; }

        public static Material PhotoInk(int level) => Look.Tex("underphoto" + level, () => Resources.Load<Texture2D>("PocketPet/UnderPhotos/level" + level), 1, 0.35f);

        /// A print, facing local +z, standing on nothing: hang it where you like. w is how wide the paper is.
        public static GameObject Print(Transform parent, int level, float w)
        {
            var k = new Kit(); var paper = Shapes.Mat(Shapes.Hex("#F3EFE4"), 0.35f); float h = w * 0.86f, iw = w * 0.88f, ih = iw * 0.72f, y = w * 0.05f;
            k.Box(paper, Vector3.zero, new Vector3(w, h, 0.004f), 0, 0.5f, true, true);
            Vector3 a = new Vector3(iw / 2, y - ih / 2, 0.0035f), b = new Vector3(iw / 2, y + ih / 2, 0.0035f), c = new Vector3(-iw / 2, y + ih / 2, 0.0035f), d = new Vector3(-iw / 2, y - ih / 2, 0.0035f);
            k.Quad(PhotoInk(level), a, b, c, d, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            return k.Build(parent, "Print " + level, false);
        }

        void HidePhoto(int level, Vector3 at, float yaw, Vector3 stand, float face)
        {
            var g = Group("Photo", at); g.transform.rotation = Quaternion.Euler(0, yaw, 0); PhotoPrint = g.transform;
            var p = Print(g.transform, level, 0.3f); p.transform.localPosition = Vector3.zero; p.transform.localRotation = Quaternion.Euler(0, 0, 7);
            var k = new Kit(); k.Box(Shapes.Mat(Shapes.Hex("#D8C98A"), 0.3f), V(0.01f, 0.125f, 0.006f), V(0.09f, 0.035f, 0.002f), Quaternion.Euler(0, 0, -12), Vector2.one, true, true); var t = k.Build(g.transform, "Tape", false); t.transform.localPosition = Vector3.zero; t.transform.localRotation = Quaternion.identity;
            var b = g.AddComponent<BoxCollider>(); b.size = V(0.6f, 0.6f, 0.3f); var s = Station(g, "photo", "Somebody's photo", stand, face); s.Touch = O + at;
        }
    }
}
