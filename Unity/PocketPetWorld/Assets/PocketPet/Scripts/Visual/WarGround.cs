using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// A war zone's ground and buildings, modeled and lit ahead of time (Tools/blender/karsa). One file holds every shape;
    /// one picture holds the light on every wall and road. The phone only has to lay a color over them (War.shader), which
    /// is a small part of what a street that works out its own light costs.
    public class WarGround : MonoBehaviour
    {
        /// What stops you, in the place's own meters.
        public readonly List<Rect> Solids = new List<Rect>();
        public int Triangles { get; private set; }

        [StructLayout(LayoutKind.Sequential)]
        struct Corner { public short X, Y, Z, W; public sbyte Nx, Ny, Nz, Way; public Color32 Tint, Light; }

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.SNorm16, 4),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4),
        };
        static readonly VertexAttributeDescriptor[] LayoutMapped =
        {
            Layout[0], Layout[1], Layout[2], new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm16, 2),
        };

        static readonly string[] Names = { "plaster", "concrete", "brick", "road", "dirt", "metal", "wood", "cloth" };
        readonly List<UnityEngine.Object> own = new List<UnityEngine.Object>();

        public static WarGround Put(Transform parent, string id, Vector3 origin)
        {
            var go = new GameObject("Ground"); go.transform.SetParent(parent, false); go.transform.position = origin;
            var w = go.AddComponent<WarGround>(); w.Load("PocketPet/War/" + id + "/", origin); return w;
        }

        void Load(string at, Vector3 origin)
        {
            var file = Resources.Load<TextAsset>(at + "mesh");
            if (file == null) { Debug.LogError("[PocketPet] No war ground at " + at); return; }
            var shader = Resources.Load<Shader>("PocketPet/War"); var map = Resources.Load<Texture2D>(at + "map");
            var mats = new Material[Names.Length * 2]; var looks = Looks(at);
            Material Mat(int kind, bool mapped)
            {
                int i = kind * 2 + (mapped ? 1 : 0); if (mats[i] != null) return mats[i];
                var m = new Material(shader) { name = "War " + Names[kind] }; var (tile, gain) = looks.TryGetValue(Names[kind], out var l) ? l : (1f, Vector4.one);
                var c = Resources.Load<Texture2D>(at + Names[kind] + "_c"); var n = Resources.Load<Texture2D>(at + Names[kind] + "_n");
                if (c != null) m.SetTexture("_BaseMap", c); else m.SetTexture("_BaseMap", Texture2D.whiteTexture);
                if (n != null) m.SetTexture("_BumpMap", n);
                if (mapped) m.SetTexture("_LightMap", map);
                m.SetVector("_Gain", gain); m.SetVector("_Tile", new Vector4(1 / tile, n != null ? 1.3f : 0, 0, mapped ? 1 : 0)); m.SetVector("_Origin", origin);
                own.Add(m); return mats[i] = m;
            }

            using var data = new Unity.Collections.NativeArray<byte>(WarPack.Open(file.bytes), Unity.Collections.Allocator.Persistent); int o = 4;
            int Int() { int v = data.GetSubArray(o, 4).Reinterpret<int>(1)[0]; o += 4; return v; }
            float Num() { float v = data.GetSubArray(o, 4).Reinterpret<float>(1)[0]; o += 4; return v; }
            int pieces = Int(), squares = Int(); Int();
            const MeshUpdateFlags Trust = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
            for (int i = 0; i < pieces; i++)
            {
                int kind = data[o], band = data[o + 1], size = data[o + 2]; bool wide = data[o + 3] == 1; o += 4;
                var c = new Vector3(Num(), Num(), Num()); var half = new Vector3(Num(), Num(), Num()); int corners = Int(), count = Int(), bytes = count * (wide ? 4 : 2);
                var mesh = new Mesh { name = "War " + Names[kind] + " " + band };
                mesh.SetVertexBufferParams(corners, size == 0 ? LayoutMapped : Layout);
                mesh.SetVertexBufferData(data, o, 0, corners * 20, 0, Trust); o += corners * 20;
                mesh.SetIndexBufferParams(count, wide ? IndexFormat.UInt32 : IndexFormat.UInt16);
                if (wide) mesh.SetIndexBufferData(data.GetSubArray(o, bytes).Reinterpret<uint>(1), 0, 0, count, Trust); else mesh.SetIndexBufferData(data.GetSubArray(o, bytes).Reinterpret<ushort>(1), 0, 0, count, Trust);
                o += bytes; o += (4 - o % 4) % 4;
                mesh.subMeshCount = 1; mesh.SetSubMesh(0, new SubMeshDescriptor(0, count) { bounds = new Bounds(Vector3.zero, Vector3.one * 2), vertexCount = corners }, Trust); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2);
                mesh.UploadMeshData(true); own.Add(mesh); Triangles += count / 3;
                var go = new GameObject(mesh.name); go.transform.SetParent(transform, false); go.transform.localPosition = c; go.transform.localScale = half;
                go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Mat(kind, size == 0);
                r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                // Walls and floors keep people in the shade; what's small does it in the light picture only.
                r.shadowCastingMode = size == 0 && Names[kind] != "road" && Names[kind] != "dirt" || size == 1 && Names[kind] == "concrete" ? ShadowCastingMode.On : ShadowCastingMode.Off;
                if (size == 2) go.layer = Reach.RoomShade;
            }
            for (int i = 0; i < squares; i++) { float x0 = Num(), x1 = Num(), z0 = Num(), z1 = Num(); Solids.Add(Rect.MinMaxRect(x0, z0, x1, z1)); }
            Resources.UnloadAsset(file);
            Debug.Log("[PocketPet] War ground " + at + ": " + pieces + " pieces, " + Triangles + " triangles, " + Solids.Count + " solids");
        }

        /// looks.txt: how many meters one square of each surface covers, and how much to brighten it.
        static Dictionary<string, (float, Vector4)> Looks(string at)
        {
            var d = new Dictionary<string, (float, Vector4)>(); var t = Resources.Load<TextAsset>(at + "looks"); if (t == null) return d;
            foreach (var line in t.text.Split('\n'))
            {
                var w = line.Trim().Split(' '); if (w.Length < 5) continue; float N(int i) => float.Parse(w[i], System.Globalization.CultureInfo.InvariantCulture);
                d[w[0]] = (N(1), new Vector4(N(2), N(3), N(4), 1));
            }
            return d;
        }

        void OnDestroy() { foreach (var o in own) if (o != null) Destroy(o); }
    }

    /// The hour a war zone was lit at: late sun low over the end of the street, dust in the air. It stays that hour there,
    /// so people, guns and the sky match the walls.
    public static class WarLight
    {
        public static bool On { get; private set; }
        static readonly int SunId = Shader.PropertyToID("_WarSun"), FlashId = Shader.PropertyToID("_WarFlash"), FlashColor = Shader.PropertyToID("_WarFlashColor");
        /// To the sun, as the light was worked out (bake.py's SUN, turned the game's way).
        static readonly Vector3 ToSun = new Vector3(0.62f, 0.36f, 0.55f).normalized;
        static readonly Color SunColor = new Color(1, 0.72f, 0.45f);
        const float SunPower = 3.4f, White = 3.2f;
        public static readonly Color Haze = new Color(0.62f, 0.50f, 0.37f);
        static float flashUntil, near, far; static bool corners; static Color flash;

        public static void Begin()
        {
            if (On) return; On = true; near = RenderSettings.fogStartDistance; far = RenderSettings.fogEndDistance;
            // The corners are dark in the light picture already.
            corners = OnePass.Corners; OnePass.Corners = false;
        }

        public static void End()
        {
            if (!On) return; On = false; OnePass.Corners = corners; RenderSettings.fogStartDistance = near; RenderSettings.fogEndDistance = far; Shader.SetGlobalVector(FlashId, Vector4.zero);
        }

        /// Every frame, after the sky has set its own.
        public static void Tick(Light sun)
        {
            if (!On) return;
            Shader.SetGlobalVector(SunId, new Vector4(SunColor.r * SunPower, SunColor.g * SunPower, SunColor.b * SunPower, White));
            if (sun != null) { sun.transform.rotation = Quaternion.LookRotation(-ToSun); sun.color = SunColor.gamma; sun.intensity = SunPower; sun.shadowStrength = 1; }
            RenderSettings.ambientSkyColor = new Color(0.92f, 0.86f, 0.82f).gamma; RenderSettings.ambientEquatorColor = new Color(0.52f, 0.45f, 0.37f).gamma; RenderSettings.ambientGroundColor = new Color(0.20f, 0.16f, 0.12f).gamma;
            RenderSettings.fogColor = Haze.gamma; RenderSettings.fogStartDistance = 8; RenderSettings.fogEndDistance = 330;
            Sky.War(ToSun, Haze.gamma, SunColor.gamma);
            float k = Mathf.Clamp01((flashUntil - Time.time) / 0.07f); Shader.SetGlobalVector(FlashColor, flash * k); if (k <= 0) Shader.SetGlobalVector(FlashId, Vector4.zero);
        }

        /// A shot or a blast lights the walls round it for a moment.
        public static void Flash(Vector3 at, float reach, float power, float secs = 0.07f)
        {
            if (!On) return; flashUntil = Time.time + secs; flash = new Color(1, 0.62f, 0.28f) * power; Shader.SetGlobalVector(FlashId, new Vector4(at.x, at.y, at.z, 1 / (reach * reach)));
        }
    }
}
