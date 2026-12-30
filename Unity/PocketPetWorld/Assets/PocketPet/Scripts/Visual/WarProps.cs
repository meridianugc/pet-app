using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// Loose things in a war zone: doors, the low wall of a window, a charge, the supply crate and its parachute, the drone,
    /// a burning drum (Tools/blender/karsa/props.py). They wear the street's own surfaces, so they sit in its light by day
    /// and by night, but they can turn and move.
    public static class WarProps
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Corner { public Vector3 At; public sbyte Nx, Ny, Nz, Way; public Color32 Tint, Light; }
        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4),
        };
        static readonly string[] Names = { "plaster", "concrete", "brick", "road", "dirt", "metal", "wood", "cloth" };
        static readonly Dictionary<string, List<(int kind, Mesh mesh)>> shapes = new Dictionary<string, List<(int, Mesh)>>();
        static readonly Material[] mats = new Material[8];

        /// One of them, standing at its own zero: a door hangs from its hinge, a crate stands on the ground.
        public static Transform Put(string name, Transform parent)
        {
            if (shapes.Count == 0) Load(); var go = new GameObject(name); go.transform.SetParent(parent, false);
            if (!shapes.TryGetValue(name, out var list)) { Debug.LogWarning("PocketPet: no war thing " + name); return go.transform; }
            foreach (var (kind, mesh) in list)
            {
                var part = new GameObject(Names[kind]); part.transform.SetParent(go.transform, false); part.AddComponent<MeshFilter>().sharedMesh = mesh; var r = part.AddComponent<MeshRenderer>();
                r.sharedMaterial = Mat(kind); r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.shadowCastingMode = name == "charge" ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
            return go.transform;
        }

        /// Going home: none of it stays in memory.
        public static void Free()
        {
            foreach (var l in shapes.Values) foreach (var (_, m) in l) if (m != null) Object.Destroy(m); shapes.Clear();
            for (int i = 0; i < mats.Length; i++) { if (mats[i] != null) Object.Destroy(mats[i]); mats[i] = null; }
        }

        /// A place without surface pictures of its own wears Karsa's: the same sand, brick and sheet metal, only lit differently.
        public static WarGround Dressed(WarGround w)
        {
            const string at = "PocketPet/War/karsa/"; var done = new HashSet<Material>();
            foreach (var r in w.GetComponentsInChildren<MeshRenderer>())
            {
                var m = r.sharedMaterial; if (m == null || !done.Add(m) || !m.name.StartsWith("War ") || m.GetTexture("_BaseMap") != Texture2D.whiteTexture) continue; string kind = m.name.Substring(4);
                var c = Resources.Load<Texture2D>(at + kind + "_c"); var n = Resources.Load<Texture2D>(at + kind + "_n"); if (c != null) m.SetTexture("_BaseMap", c); if (n == null) continue;
                m.SetTexture("_BumpMap", n); var t = m.GetVector("_Tile"); t.y = 1.3f; m.SetVector("_Tile", t);
            }
            return w;
        }

        static Material Mat(int kind)
        {
            if (mats[kind] != null) return mats[kind];
            const string at = "PocketPet/War/karsa/"; var m = new Material(Resources.Load<Shader>("PocketPet/War")) { name = "Loose " + Names[kind] }; float tile = 1; var gain = Vector4.one * 2;
            var looks = Resources.Load<TextAsset>(at + "looks");
            if (looks != null) foreach (var line in looks.text.Split('\n')) { var w = line.Trim().Split(' '); if (w.Length < 5 || w[0] != Names[kind]) continue; float N(int i) => float.Parse(w[i], System.Globalization.CultureInfo.InvariantCulture); tile = N(1); gain = new Vector4(N(2), N(3), N(4), 1); }
            var c = Resources.Load<Texture2D>(at + Names[kind] + "_c"); var n = Resources.Load<Texture2D>(at + Names[kind] + "_n");
            m.SetTexture("_BaseMap", c != null ? c : Texture2D.whiteTexture); if (n != null) m.SetTexture("_BumpMap", n);
            m.SetVector("_Gain", gain); m.SetVector("_Tile", new Vector4(1 / tile, n != null ? 1.1f : 0, 1, 0)); return mats[kind] = m;
        }

        static void Load()
        {
            var file = Resources.Load<TextAsset>("PocketPet/WarProps"); if (file == null) { Debug.LogError("[PocketPet] No war things"); return; }
            var d = file.bytes; int o = 4; int Int() { int v = System.BitConverter.ToInt32(d, o); o += 4; return v; }
            for (int n = Int(); n > 0; n--)
            {
                int len = d[o++]; string name = System.Text.Encoding.ASCII.GetString(d, o, len); o += len; var list = new List<(int, Mesh)>(); bool door = name.StartsWith("door"); float old = name == "doorwood" ? 0.62f : 1;      // a door hangs in the wall, under balconies, and is years old
                for (int k = d[o++]; k > 0; k--)
                {
                    int kind = d[o++], corners = Int(), count = Int(); var v = new Corner[corners]; var lo = Vector3.one * 1e9f; var hi = -lo;
                    for (int i = 0; i < corners; i++, o += 20)
                    {
                        var p = new Vector3(System.BitConverter.ToSingle(d, o), System.BitConverter.ToSingle(d, o + 4), System.BitConverter.ToSingle(d, o + 8)); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                        // Open air on every side: as much sky as the middle of the street gets, a little less from below, and the sun wherever nothing stands in its way.
                        float up = (sbyte)d[o + 13] / 127f; byte low = (byte)Mathf.RoundToInt(Mathf.Lerp(112, 142, up * 0.5f + 0.5f) * (door ? 0.7f : 1));
                        v[i] = new Corner { At = p, Nx = (sbyte)d[o + 12], Ny = (sbyte)d[o + 13], Nz = (sbyte)d[o + 14], Way = (sbyte)d[o + 15], Tint = new Color32((byte)(d[o + 16] * old), (byte)(d[o + 17] * old * 0.96f), (byte)(d[o + 18] * old * 0.9f), 255), Light = new Color32(low, (byte)(low - 4), (byte)(low - 8), 255) };
                    }
                    var ix = new ushort[count]; System.Buffer.BlockCopy(d, o, ix, 0, count * 2); o += count * 2;
                    var mesh = new Mesh { name = "War " + name }; mesh.SetVertexBufferParams(corners, Layout); mesh.SetVertexBufferData(v, 0, 0, corners); mesh.SetIndexBufferParams(count, IndexFormat.UInt16); mesh.SetIndexBufferData(ix, 0, 0, count);
                    mesh.subMeshCount = 1; var b = new Bounds(); b.SetMinMax(lo, hi); mesh.SetSubMesh(0, new SubMeshDescriptor(0, count) { bounds = b, vertexCount = corners }); mesh.bounds = b; mesh.UploadMeshData(true); list.Add((kind, mesh));
                }
                shapes[name] = list;
            }
            Resources.UnloadAsset(file);
        }
    }
}
