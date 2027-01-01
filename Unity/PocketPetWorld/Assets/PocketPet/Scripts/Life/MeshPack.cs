using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// Shapes built in code store the direction every point faces, and the direction its surface runs, in
    /// full 32-bit numbers. 16 bits are exact to a few thousandths of a degree and take a quarter off the shape.
    /// The town's own building pieces (Kit) are flat walls and straight edges: a byte for each part of a direction
    /// is exact for those, and takes another quarter off.
    /// Point numbers go from 32 to 16 bits where a shape has few enough points.
    public static class MeshPack
    {
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

        /// Packs the shape and drops the copy the processor keeps, so only the graphics copy stays.
        public static void Finish(Mesh m) 
        {
            if (MeshDiet.Off) return;     // the wall check reads every shape
            long t = Launch.Now; Pack(m); if (KitLater.Check) KitLater.Compare(m); Launch.Job("packing", t);
            t = Launch.Now; ShapeShelf.Take(m); Launch.Job("saving shapes", t);
            t = Launch.Now; m.UploadMeshData(true); Launch.Job("to the graphics chip", t);
        }

        /// Finish, for a shape made while the world is being built, right after it's made. Dropping the copies
        /// all at once at the end leaves the game as big as it was: the space they took stays set aside for it.
        /// Giant shapes keep theirs until the invisible-wall check has read them (MeshDiet.Release takes them then).
        public static void Early(Mesh m)
        {
            if (MeshDiet.Off || Keep || Live.Contains(m)) return;
            var s = m.bounds.size;
            if (s.x > 140 && s.z > 140) return;
            Finish(m);
        }

        /// On while something is built whose shape gets read afterwards (a car made in code).
        public static bool Keep;

        /// Shapes that change while you play (the far pines step aside for full ones), so they have to stay open.
        public static readonly HashSet<Mesh> Live = new HashSet<Mesh>();

        /// A shape that stays open, so it's held twice: which way its points face in a byte for each part, and where they are on
        /// the picture in two. Two thirds the size, or half with the point numbers.
        public static void Plain(Mesh m, List<Vector3> at, List<Vector3> facing, List<Vector2> picture, List<int> corners)
        {
            m.SetVertexBufferParams(at.Count, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2));
            var to = new NativeArray<Dot>(at.Count, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            for (int i = 0; i < at.Count; i++) { var n = facing[i]; to[i] = new Dot { At = at[i], Way = Four(n.x, n.y, n.z, 0), Spot = (uint)(Mathf.FloatToHalf(picture[i].x) | Mathf.FloatToHalf(picture[i].y) << 16) }; }
            m.SetVertexBufferData(to, 0, 0, at.Count, 0, Quiet); to.Dispose();
            m.indexFormat = at.Count <= 65000 ? IndexFormat.UInt16 : IndexFormat.UInt32; m.SetTriangles(corners, 0);
        }
        /// A copy of a model to change: only its full version, because the lighter ones for far off would still show the old shape.
        public static Mesh Copy(Mesh model)
        {
            var m = Object.Instantiate(model); if (m.lodCount <= 1) return m;
            var all = new List<int[]>(); for (int s = 0; s < model.subMeshCount; s++) all.Add(model.GetTriangles(s));
            m.lodCount = 1; for (int s = 0; s < all.Count; s++) m.SetTriangles(all[s], s, false);
            return m;
        }

        static readonly List<VertexAttributeDescriptor> had = new List<VertexAttributeDescriptor>(), want = new List<VertexAttributeDescriptor>();

        struct Dot { public Vector3 At; public uint Way, Spot; }

        public static void Pack(Mesh m)
        {
            if (m == null || !m.isReadable || m.vertexCount == 0 || m.vertexBufferCount != 1 || m.blendShapeCount > 0) return;
            Step = "reading"; var lods = MeshThin.Of(m); var box = m.bounds; bool tight = ShapeShelf.Taking && m.name == Kit.KitMesh;
            m.GetVertexAttributes(had); want.Clear();
            int normal = -1, tangent = -1, stride = m.GetVertexBufferStride(0) / 4, count = m.vertexCount;
            foreach (var a in had)
            {
                if (a.attribute == VertexAttribute.BlendIndices || a.attribute == VertexAttribute.BlendWeight) return;   // people and other bending shapes
                bool pack = a.format == VertexAttributeFormat.Float32;
                if (pack && a.attribute == VertexAttribute.Normal && a.dimension == 3) normal = m.GetVertexAttributeOffset(a.attribute) / 4;
                else if (pack && a.attribute == VertexAttribute.Tangent && a.dimension == 4) tangent = m.GetVertexAttributeOffset(a.attribute) / 4;
                else { want.Add(a); continue; }
                want.Add(new VertexAttributeDescriptor(a.attribute, tight ? VertexAttributeFormat.SNorm8 : VertexAttributeFormat.SNorm16, 4));
            }
            if (m.GetVertexBufferStride(0) % 4 != 0) return;
            bool wide = m.indexFormat == IndexFormat.UInt32, narrow = wide && count <= 65000;
            var subs = new SubMeshDescriptor[m.subMeshCount];
            for (int i = 0; i < subs.Length; i++) { subs[i] = m.GetSubMesh(i); if (subs[i].baseVertex != 0) return; }
            if (normal < 0 && tangent < 0 && !narrow) return;

            int slim = stride - (normal >= 0 ? tight ? 2 : 1 : 0) - (tangent >= 0 ? tight ? 3 : 2 : 0);
            var to = new NativeArray<uint>(slim * count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            NativeArray<ushort> small = default; NativeArray<uint> big = default;
            using (var data = Mesh.AcquireReadOnlyMeshData(m))
            {
                var bits = data[0].GetVertexData<uint>(0); var from = bits.Reinterpret<float>();
                int w = 0;
                for (int i = 0, at = 0; i < count; i++, at += stride)
                    for (int k = 0; k < stride;)
                    {
                        if (tight && k == normal) { to[w++] = Four(from[at + k], from[at + k + 1], from[at + k + 2], 0); k += 3; }
                        else if (tight && k == tangent) { to[w++] = Four(from[at + k], from[at + k + 1], from[at + k + 2], from[at + k + 3]); k += 4; }
                        else if (k == normal) { to[w++] = Two(from[at + k], from[at + k + 1]); to[w++] = Two(from[at + k + 2], 0); k += 3; }
                        else if (k == tangent) { to[w++] = Two(from[at + k], from[at + k + 1]); to[w++] = Two(from[at + k + 2], from[at + k + 3]); k += 4; }
                        else to[w++] = bits[at + k++];
                    }
                if (narrow)
                {
                    var wideOnes = data[0].GetIndexData<uint>();
                    small = new NativeArray<ushort>(wideOnes.Length, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                    for (int i = 0; i < small.Length; i++) small[i] = (ushort)wideOnes[i];
                }
                else if (wide) big = new NativeArray<uint>(data[0].GetIndexData<uint>(), Allocator.Persistent);
                else small = new NativeArray<ushort>(data[0].GetIndexData<ushort>(), Allocator.Persistent);
            }
            // Emptied first: the engine can't turn the old numbers into the new ones itself, and says so for every shape.
            if (!Sound(box)) box = Mended(m, box);
            for (int i = 0; i < subs.Length; i++) if (!Sound(subs[i].bounds)) { if (told++ < 8) Debug.Log("SHAPE SIZE: part " + i + " of " + subs.Length + " of " + m.name + " has " + subs[i].bounds + ", the shape " + box + ", " + count + " points, " + subs[i].indexCount + " corners"); subs[i].bounds = box; }
            Step = "emptying"; m.Clear();
            Step = "points"; m.SetVertexBufferParams(count, want.ToArray());
            m.SetVertexBufferData(to, 0, 0, to.Length, 0, Quiet);
            to.Dispose();
            Step = "corners"; if (big.IsCreated) { m.SetIndexBufferParams(big.Length, IndexFormat.UInt32); m.SetIndexBufferData(big, 0, 0, big.Length, Quiet); big.Dispose(); }
            else { m.SetIndexBufferParams(small.Length, IndexFormat.UInt16); m.SetIndexBufferData(small, 0, 0, small.Length, Quiet); small.Dispose(); }
            Step = "parts"; m.subMeshCount = subs.Length;
            for (int i = 0; i < subs.Length; i++) m.SetSubMesh(i, subs[i], Quiet);
            Step = "size"; m.bounds = box; Step = "lighter versions"; MeshThin.Put(m, lods);     // its size first: the engine checks it when lighter versions go in
            Step = "size again"; m.bounds = box; Step = "";
        }

        static int told;

        /// How far packing has come, for the tour that looks for what upsets the engine.
        public static string Step = "";

        static bool Sound(Bounds b) { float x = b.center.sqrMagnitude + b.extents.sqrMagnitude; return !float.IsNaN(x) && !float.IsInfinity(x); }

        /// A point that isn't a number spoils the size of the whole shape, and then the engine can't tell when it's in view.
        static Bounds Mended(Mesh m, Bounds was)
        {
            var points = new List<Vector3>(); m.GetVertices(points); var b = new Bounds(); int good = 0;
            foreach (var p in points) { if (!Sound(new Bounds(p, Vector3.zero))) continue; if (good++ == 0) b = new Bounds(p, Vector3.zero); else b.Encapsulate(p); }
            if (told++ < 8) Debug.Log("SHAPE SIZE: " + m.name + " had " + was + ", " + (points.Count - good) + " of " + points.Count + " points aren't numbers, now " + b);
            return b;
        }

        internal static uint Four(float a, float b, float c, float d) => Byte(a) | Byte(b) << 8 | Byte(c) << 16 | Byte(d) << 24;
        static uint Byte(float f) => (byte)(sbyte)(f >= 1 ? 127 : f <= -1 ? -127 : f == f ? (int)(f * 127 + (f < 0 ? -0.5f : 0.5f)) : 0);
        internal static uint Two(float a, float b) => Short(a) | Short(b) << 16;
        static uint Short(float f) => (ushort)(short)(f >= 1 ? 32767 : f <= -1 ? -32767 : f == f ? (int)(f * 32767 + (f < 0 ? -0.5f : 0.5f)) : 0);
    }
}
