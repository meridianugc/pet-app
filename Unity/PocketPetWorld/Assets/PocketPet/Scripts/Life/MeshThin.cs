using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// Fewer triangles for what's far off, with nothing missing that you could see. A kit's boxes, bars and tubes go in
    /// its shape from the thickest to the thinnest, so "everything thicker than this" is simply the first so many
    /// triangles, and takes no memory of its own. From where a bar is under four tenths of a dot of the screen, the engine
    /// stops at the ones thicker than that.
    public static class MeshThin
    {
        public const float Dot = 0.000919f;            // how big a dot of the screen is a meter away (driving lens, 1206 rows)
        const float Unseen = 0.4f, UnseenShade = 0.7f, Step = 1.7f;
        const int Levels = 5, Least = 600;      // corners, so 200 triangles

        public static bool Off;
        /// The lists one shape is sorted in. Whoever stops halfway, or sorts beside the game, has its own.
        public class Sorter
        {
            internal readonly List<(int from, int to, float size)> pieces = new List<(int, int, float)>(); internal readonly List<int> sorted = new List<int>(); internal readonly List<Vector3> joined = new List<Vector3>();
            public void Clear() { pieces.Clear(); sorted.Clear(); joined.Clear(); }
        }
        static readonly Sorter own = new Sorter();
        static readonly System.Comparison<(int from, int to, float size)> Thickest = (a, b) => a.size != b.size ? b.size.CompareTo(a.size) : a.from.CompareTo(b.from);

        /// Puts a list of triangles in order, thickest piece first. Faces that touch the ones just before them are one piece.
        public static void Order(List<int> t, List<Vector3> v, Sorter with = null)
        {
            var pieces = (with ?? own).pieces; var sorted = (with ?? own).sorted; var joined = (with ?? own).joined; pieces.Clear(); if (Off || t.Count < Least) return;
            int start = 0; Vector3 lo = Vector3.one * 1e9f, hi = -lo; joined.Clear();
            for (int i = 0; i < t.Count;)
            {
                // One face: triangles that share corners. Pieces are added one after another, so all-new corners start the next.
                int from = i, top = -1; Vector3 flo = Vector3.one * 1e9f, fhi = -flo; bool touches = false;
                while (i < t.Count)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2];
                    if (top >= 0 && a > top && b > top && c > top) break;
                    int was = top; top = Mathf.Max(top, Mathf.Max(a, Mathf.Max(b, c)));
                    for (int q = 0; q < 3; q++)
                    {
                        if (t[i + q] <= was) continue;
                        var at = v[t[i + q]]; flo = Vector3.Min(flo, at); fhi = Vector3.Max(fhi, at);
                        if (!touches) for (int k = joined.Count - 1, end = Mathf.Max(0, joined.Count - 24); k >= end; k--) if ((joined[k] - at).sqrMagnitude < 1e-8f) { touches = true; break; }
                    }
                    i += 3;
                }
                if (from > 0 && !touches) { pieces.Add((start, from, Size(hi - lo))); start = from; lo = flo; hi = fhi; joined.Clear(); }
                else { lo = Vector3.Min(lo, flo); hi = Vector3.Max(hi, fhi); }
                for (int q = from; q < i; q++) joined.Add(v[t[q]]);
                if (joined.Count > 4000) joined.RemoveRange(0, joined.Count - 24);
            }
            pieces.Add((start, t.Count, Size(hi - lo)));
            pieces.Sort(Thickest);
            sorted.Clear(); int n = 0;
            for (int p = 0; p < pieces.Count; p++)
            {
                var (from, to, size) = pieces[p]; for (int q = from; q < to; q++) sorted.Add(t[q]);
                pieces[p] = (n, n + to - from, size); n += to - from;
            }
            for (int q = 0; q < sorted.Count; q++) t[q] = sorted[q];
        }

        /// How thick: the middle one of its three sides. A long bar still shows as a faint line where a knob that thick is
        /// gone (the red bands of a hotel across town), so it counts as up to two and a half times thicker.
        public static float Size(Vector3 s)
        {
            float longest = Mathf.Max(s.x, Mathf.Max(s.y, s.z)), middle = s.x + s.y + s.z - longest - Mathf.Min(s.x, Mathf.Min(s.y, s.z));
            return middle * Mathf.Clamp(Mathf.Sqrt(longest / Mathf.Max(middle, 0.0001f)) * 0.5f, 1, 2.5f);
        }

        /// The first corners of the ordered list that belong to pieces at least this thick.
        static int Upto(List<(int from, int to, float size)> pieces, float size)
        {
            int lo = 0, hi = pieces.Count;
            while (lo < hi) { int mid = (lo + hi) / 2; if (pieces[mid].size >= size) lo = mid + 1; else hi = mid; }
            return lo == 0 ? 0 : pieces[lo - 1].to;
        }

        /// The lists a big thing was sorted in go back to a small size.
        public static void Slim() { var pieces = own.pieces; var sorted = own.sorted; var joined = own.joined; sorted.Clear(); if (sorted.Capacity > 8000) sorted.Capacity = 8000; joined.Clear(); if (joined.Capacity > 4200) joined.Capacity = 4200; pieces.Clear(); if (pieces.Capacity > 4000) pieces.Capacity = 4000; }

        static readonly List<MeshLodRange> ranges = new List<MeshLodRange>();

        /// Tells the engine where to stop, for a shape made of the ordered list from "start" on.
        /// (The engine must work the size out when SetLods is called: told not to, it leaves the parts without any.)
        public static void Mark(Mesh m, int start, int count, bool shade = false, Sorter with = null) { var box = m.bounds; var v = Versions(with ?? own, box, start, count, shade); if (v != null) Put(m, v, box); }

        /// How many corners each lighter version has. Nothing of the engine in it, so it can be worked out on another core.
        public static int[] Versions(Sorter with, Bounds box, int start, int count, bool shade)
        {
            var pieces = with.pieces; if (Off || pieces.Count == 0 || count < Least) return null;
            float r = box.extents.magnitude, first = Mathf.Max(50, 1.8f * r), d = first; var counts = new int[Levels + 1]; counts[0] = count; int left = count;
            for (int i = 0; i < Levels; i++, d *= Step)
            {
                // Measured from its nearest edge, though the engine goes by its middle.
                left = Mathf.Clamp(Upto(pieces, (shade ? UnseenShade : Unseen) * Dot * (d - r)) - start, 3, left);
                counts[i + 1] = left;
            }
            return left > count * 0.85f ? null : counts;
        }

        public static void Put(Mesh m, int[] counts, Bounds box)
        {
            float r = box.extents.magnitude, first = Mathf.Max(50, 1.8f * r); ranges.Clear(); foreach (int c in counts) ranges.Add(new MeshLodRange(0, (uint)c));
            var before = m.GetSubMesh(0).bounds.extents; m.lodCount = ranges.Count; var between = m.GetSubMesh(0).bounds.extents; m.SetLods(ranges, 0, MeshUpdateFlags.DontValidateIndices);
            float slope = 1 / Mathf.Log(Step, 2);
            m.lodSelectionCurve = new Mesh.LodSelectionCurve(slope, 1 - slope * Mathf.Log(first * Dot / (2 * r), 2));
            if (told < 6 && float.IsInfinity(m.GetSubMesh(0).bounds.extents.x)) { told++; Debug.Log("SHAPE SIZE: lost while marking " + m.name + ", before " + before + ", with room for " + ranges.Count + " versions " + between + ", corners " + string.Join(" ", ranges.ConvertAll(x => x.indexCount.ToString()))); }
            m.bounds = box;      // the engine sometimes works the size out again, and wrongly
        }

        /// The first so many corners of a shape from "first" meters on, the next count from "step" times as far, and so on.
        public static void Steps(Mesh m, float first, float step, float r, params int[] counts)
        {
            if (Off || r <= 0) return; var box = m.bounds;
            ranges.Clear(); foreach (int c in counts) ranges.Add(new MeshLodRange(0, (uint)c));
            m.lodCount = ranges.Count; m.SetLods(ranges, 0, MeshUpdateFlags.DontValidateIndices);
            float slope = 1 / Mathf.Log(step, 2);
            m.lodSelectionCurve = new Mesh.LodSelectionCurve(slope, 1 - slope * Mathf.Log(first * Dot / (2 * r), 2));
            m.bounds = box;
        }

        // ---------- Kept through packing and the shapes' file ----------

        static int told;

        public class Lods { public MeshLodRange[][] Of; public Mesh.LodSelectionCurve Curve; }

        public static Lods Of(Mesh m)
        {
            if (m.lodCount <= 1) return null;
            var l = new Lods { Of = new MeshLodRange[m.subMeshCount][], Curve = m.lodSelectionCurve }; for (int s = 0; s < l.Of.Length; s++) l.Of[s] = m.GetLods(s);
            return l;
        }

        public static void Put(Mesh m, Lods l)
        {
            if (l == null) return;
            m.lodCount = l.Of[0].Length; for (int s = 0; s < l.Of.Length; s++) m.SetLods(l.Of[s], s, MeshUpdateFlags.DontValidateIndices); m.lodSelectionCurve = l.Curve;
        }
    }
}
