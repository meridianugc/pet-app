using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// Shapes built in code store the direction every point faces, and the direction its surface runs, in
    /// full 32-bit numbers. 16 bits are exact to a few thousandths of a degree and take a quarter off the shape.
    /// Point numbers go from 32 to 16 bits where a shape has few enough points.
    public static class MeshPack
    {
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

        /// Packs the shape and drops the copy the processor keeps, so only the graphics copy stays.
        public static void Finish(Mesh m) { Pack(m); m.UploadMeshData(true); }

        /// Finish, for a shape made while the world is being built, right after it's made. Dropping the copies
        /// all at once at the end leaves the game as big as it was: the space they took stays set aside for it.
        /// Giant shapes keep theirs until the invisible-wall check has read them (MeshDiet.Release takes them then).
        public static void Early(Mesh m)
        {
            if (MeshDiet.Off || Keep) return;
            var s = m.bounds.size;
            if (s.x > 140 && s.z > 140) return;
            Finish(m);
        }

        /// On while something is built whose shape gets read afterwards (a car made in code).
        public static bool Keep;

        public static void Pack(Mesh m)
        {
            if (m == null || !m.isReadable || m.vertexCount == 0 || m.vertexBufferCount != 1 || m.blendShapeCount > 0) return;
            var box = m.bounds;
            Points(m);
            Numbers(m);
            m.bounds = box;
        }

        static void Points(Mesh m)
        {
            var had = m.GetVertexAttributes(); var want = new List<VertexAttributeDescriptor>(had.Length);
            int normal = -1, tangent = -1, stride = m.GetVertexBufferStride(0) / 4, count = m.vertexCount;
            foreach (var a in had)
            {
                if (a.attribute == VertexAttribute.BlendIndices || a.attribute == VertexAttribute.BlendWeight) return;   // people and other bending shapes
                bool pack = a.format == VertexAttributeFormat.Float32;
                if (pack && a.attribute == VertexAttribute.Normal && a.dimension == 3) normal = m.GetVertexAttributeOffset(a.attribute) / 4;
                else if (pack && a.attribute == VertexAttribute.Tangent && a.dimension == 4) tangent = m.GetVertexAttributeOffset(a.attribute) / 4;
                else { want.Add(a); continue; }
                want.Add(new VertexAttributeDescriptor(a.attribute, VertexAttributeFormat.SNorm16, 4));
            }
            if ((normal < 0 && tangent < 0) || m.GetVertexBufferStride(0) % 4 != 0) return;
            int slim = stride - (normal >= 0 ? 1 : 0) - (tangent >= 0 ? 2 : 0);
            var to = new NativeArray<uint>(slim * count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            using (var data = Mesh.AcquireReadOnlyMeshData(m))
            {
                var bits = data[0].GetVertexData<uint>(0); var from = bits.Reinterpret<float>();
                int w = 0;
                for (int i = 0, at = 0; i < count; i++, at += stride)
                    for (int k = 0; k < stride;)
                    {
                        if (k == normal) { to[w++] = Two(from[at + k], from[at + k + 1]); to[w++] = Two(from[at + k + 2], 0); k += 3; }
                        else if (k == tangent) { to[w++] = Two(from[at + k], from[at + k + 1]); to[w++] = Two(from[at + k + 2], from[at + k + 3]); k += 4; }
                        else to[w++] = bits[at + k++];
                    }
            }
            m.SetVertexBufferParams(count, want.ToArray());
            m.SetVertexBufferData(to, 0, 0, to.Length, 0, Quiet);
            to.Dispose();
        }

        static uint Two(float a, float b) => Short(a) | Short(b) << 16;
        static uint Short(float f) => (ushort)(short)(f >= 1 ? 32767 : f <= -1 ? -32767 : f == f ? (int)(f * 32767 + (f < 0 ? -0.5f : 0.5f)) : 0);

        static void Numbers(Mesh m)
        {
            if (m.indexFormat != IndexFormat.UInt32 || m.vertexCount > 65000) return;
            var subs = new SubMeshDescriptor[m.subMeshCount];
            for (int i = 0; i < subs.Length; i++) { subs[i] = m.GetSubMesh(i); if (subs[i].baseVertex != 0) return; }
            NativeArray<ushort> to;
            using (var data = Mesh.AcquireReadOnlyMeshData(m))
            {
                var from = data[0].GetIndexData<uint>();
                to = new NativeArray<ushort>(from.Length, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                for (int i = 0; i < to.Length; i++) to[i] = (ushort)from[i];
            }
            m.SetIndexBufferParams(to.Length, IndexFormat.UInt16);
            m.SetIndexBufferData(to, 0, 0, to.Length, Quiet);
            m.subMeshCount = subs.Length;
            for (int i = 0; i < subs.Length; i++) m.SetSubMesh(i, subs[i], Quiet);
            to.Dispose();
        }
    }
}
