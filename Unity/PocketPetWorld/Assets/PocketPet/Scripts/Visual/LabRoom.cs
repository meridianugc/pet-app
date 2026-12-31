using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// The lab's shapes and light, made ahead of time (Tools/blender/lab: lab.py, bake.py, cubes.py, walk.py). It's put
    /// together a little each frame while you're still on your way to the house, and taken down when you've gone.
    public class LabRoom : MonoBehaviour
    {
        public bool Ready { get; private set; }
        public int Triangles { get; private set; }
        public static LabRoom I { get; private set; }

        /// A place the shapes were built round: where in the world, and which way it looks.
        public Vector3 Spot(string name, int which, out float face)
        {
            face = 0; foreach (var s in spots) if (s.name == name && which-- == 0) { face = s.face; return s.at; }
            return Vector3.zero;
        }
        public int Count(string name) { int n = 0; foreach (var s in spots) if (s.name == name) n++; return n; }
        /// The parts that move by themselves, by name: arm0.1, ghost3, tableghost.
        public Transform Piece(string name) => pieces.TryGetValue(name, out var t) ? t : null;

        readonly List<(string name, Vector3 at, float face)> spots = new List<(string, Vector3, float)>(); readonly Dictionary<string, Transform> pieces = new Dictionary<string, Transform>(); readonly List<UnityEngine.Object> own = new List<UnityEngine.Object>(); readonly Transform[] byNumber = new Transform[128]; readonly int[] zoneOf = new int[128];

        [StructLayout(LayoutKind.Sequential)]
        struct Corner { public short X, Y, Z, W; public sbyte Nx, Ny, Nz, Way; public Color32 Tint, Light; }
        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.SNorm16, 4), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4),
        };
        static readonly VertexAttributeDescriptor[] LayoutMapped = { Layout[0], Layout[1], Layout[2], new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm16, 2) };

        static readonly string[] Names = { "rock", "concrete", "floor", "steel", "paint", "gloss", "copper", "timber", "glow", "rubber", "glass", "holo" };
        /// What each is made of: the surface laid over it and how many meters one square covers, its average color, bumps, how rough, how much it mirrors head on, how much of a metal.
        static readonly (string surf, float size, Vector3 mean, float bump, float rough, float mirror, float metal)[] Made =
        {
            ("rock", 7, new Vector3(0.166f, 0.151f, 0.133f), 1.1f, 0.9f, 0.01f, 0), ("concrete", 4, new Vector3(0.346f, 0.328f, 0.294f), 0.8f, 0.75f, 0.03f, 0), ("concrete", 4, new Vector3(0.346f, 0.328f, 0.294f), 0.06f, 0.16f, 0.055f, 0),
            ("brushed", 1, new Vector3(0.510f, 0.515f, 0.527f), 0.35f, 0.42f, 0.04f, 0.65f), (null, 1, Vector3.one, 0, 0.42f, 0.04f, 0), (null, 1, Vector3.one, 0, 0.10f, 0.05f, 0), ("brushed", 1, new Vector3(0.510f, 0.515f, 0.527f), 0.25f, 0.28f, 0.04f, 0.9f),
            ("timber", 1, new Vector3(0.396f, 0.266f, 0.152f), 0.5f, 0.5f, 0.04f, 0), (null, 1, Vector3.one, 0, 1, 0, 0), ("leather", 0.25f, new Vector3(0.445f, 0.421f, 0.390f), 0.5f, 0.6f, 0.035f, 0),
        };
        // The zones, in the order of bake.py: the deck, the hall, the cars, the tunnel. From where each one's picture was taken, and its walls.
        static readonly Vector3[] Eye = { Manor.At(4, -92.5f, 8.7f), Manor.At(4, -66.2f, 5.3f), Manor.At(29.8f, -67.5f, 5.0f), Manor.At(-28, -69, 4.9f) };
        static readonly Vector3[] Low = { Manor.At(-12.8f, -110, 7), Manor.At(-12.5f, -82, 3), Manor.At(21.6f, -75, 3), Manor.At(-46, -71.55f, 3) }, High = { Manor.At(20.8f, -82, 11.4f), Manor.At(20.5f, -52.5f, 10.4f), Manor.At(38, -60, 7.4f), Manor.At(-12, -66.45f, 7.5f) };
        const string At = "PocketPet/War/lab/";
        readonly Cubemap[] look = new Cubemap[4]; readonly ReflectionProbe[] probes = new ReflectionProbe[4]; Material[] mats;
        byte[] people; int pw, pd, px, py;

        public static LabRoom Put(Transform parent)
        {
            var go = new GameObject("Suit lab"); go.transform.SetParent(parent, false); go.transform.position = Manor.At(0, 0); var r = go.AddComponent<LabRoom>(); I = r; r.StartCoroutine(r.Build()); return r;
        }

        static float F(string t) => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture);

        IEnumerator Build()
        {
            var ask = Resources.LoadAsync<TextAsset>(At + "mesh"); yield return ask; var file = ask.asset as TextAsset; if (file == null) { Debug.LogError("[PocketPet] The lab's shapes are missing."); yield break; }
            var askMap = Resources.LoadAsync<Texture2D>(At + "map"); yield return askMap; var map = askMap.asset as Texture2D;
            var list = Resources.Load<TextAsset>(At + "spots").text.Split('\n');
            foreach (var line in list)
            {
                var w = line.Trim().Split(' '); if (w.Length < 4) continue; var at = Manor.At(F(w[1]), F(w[2]), F(w[3]));
                if (!w[0].StartsWith("piece:")) { spots.Add((w[0], at, w.Length > 4 ? 90 - F(w[4]) * Mathf.Rad2Deg : 0)); continue; }
                var q = w[0].Split(':'); int n = int.Parse(q[1]); var t = new GameObject(q[2]).transform; t.SetParent(transform, false); t.position = at; pieces[q[2]] = t; byNumber[n] = t; zoneOf[n] = Array.IndexOf(new[] { "deck", "hall", "cars", "tunnel" }, q[3]);
            }
            // Each arm's booms hang from one another.
            for (int a = 0; a < 4; a++) for (int j = 3; j > 0; j--) if (pieces.TryGetValue($"arm{a}.{j}", out var c) && pieces.TryGetValue($"arm{a}.{j - 1}", out var on)) c.SetParent(on, true);
            var crowd = Resources.Load<TextAsset>(At + "people"); if (crowd != null) { people = crowd.bytes; pw = BitConverter.ToInt32(people, 0); pd = BitConverter.ToInt32(people, 4); px = BitConverter.ToInt32(people, 8); py = BitConverter.ToInt32(people, 12); Resources.UnloadAsset(crowd); }
            yield return null;
            for (int z = 0; z < 4; z++) { yield return Mirror(z); }

            var packed = file.bytes; var work = Task.Run(() => WarPack.Open(packed)); while (!work.IsCompleted) yield return null; Resources.UnloadAsset(file); if (work.IsFaulted) { Debug.LogException(work.Exception); yield break; }
            mats = new Material[Names.Length * 8]; var solid = Resources.Load<Shader>("PocketPet/Lab"); var glass = Resources.Load<Shader>("PocketPet/LabGlass");
            Material Mat(int kind, int zone, bool mapped, string piece)
            {
                int i = (kind * 2 + (mapped ? 1 : 0)) * 4 + zone; bool holo = kind == 11; if (!holo && mats[i] != null) return mats[i];
                var m = new Material(kind >= 10 ? glass : solid) { name = "Lab " + Names[kind] }; own.Add(m); if (look[zone] != null) m.SetTexture("_Look", look[zone]); m.SetVector("_Eye", Eye[zone]); m.SetVector("_Low", Low[zone]); m.SetVector("_High", High[zone]);
                if (holo) { m.SetVector("_Holo", new Vector4(1, 1.6f, 1, byPiece(piece).y)); m.SetFloat("_Dst", (float)BlendMode.One); m.renderQueue = 3010; return m; }
                if (kind == 10) return mats[i] = m;
                var made = Made[kind]; if (made.surf != null) { m.SetTexture("_BaseMap", Resources.Load<Texture2D>("PocketPet/Surf/" + made.surf + "_c")); m.SetTexture("_BumpMap", Resources.Load<Texture2D>("PocketPet/Surf/" + made.surf + "_n")); }
                if (mapped) m.SetTexture("_LightMap", map); m.SetVector("_Gain", new Vector4(1 / made.mean.x, 1 / made.mean.y, 1 / made.mean.z, 1)); m.SetVector("_Tile", new Vector4(1 / made.size, made.surf != null ? made.bump : 0, mapped ? 1 : 0, kind == 8 ? 1 : 0)); m.SetVector("_Shine", new Vector4(made.rough, made.mirror, made.metal, 0)); m.SetVector("_Origin", transform.position);
                return mats[i] = m;
            }
            Vector3 byPiece(string n) => pieces.TryGetValue(n, out var t) ? t.position : Vector3.zero;

            using var data = new NativeArray<byte>(work.Result, Allocator.Persistent); int o = 4;
            int Int() { int v = data.GetSubArray(o, 4).Reinterpret<int>(1)[0]; o += 4; return v; }
            float Num() { float v = data.GetSubArray(o, 4).Reinterpret<float>(1)[0]; o += 4; return v; }
            int count = Int(); Int(); Int(); const MeshUpdateFlags Trust = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
            float started = Time.realtimeSinceStartup;
            for (int i = 0; i < count; i++)
            {
                if (Time.realtimeSinceStartup - started > 0.002f) { yield return null; started = Time.realtimeSinceStartup; }
                int kind = data[o], band = data[o + 1], size = data[o + 2]; bool wide = data[o + 3] == 1; o += 4; int piece = band - 100, zone = piece >= 0 ? zoneOf[piece] : band / 8;
                var c = new Vector3(Num(), Num(), Num()); var half = new Vector3(Num(), Num(), Num()); int corners = Int(), n = Int(), bytes = n * (wide ? 4 : 2);
                var mesh = new Mesh { name = "Lab " + Names[kind] + " " + band }; mesh.SetVertexBufferParams(corners, size == 0 ? LayoutMapped : Layout); mesh.SetVertexBufferData(data, o, 0, corners * 20, 0, Trust); o += corners * 20;
                mesh.SetIndexBufferParams(n, wide ? IndexFormat.UInt32 : IndexFormat.UInt16); if (wide) mesh.SetIndexBufferData(data.GetSubArray(o, bytes).Reinterpret<uint>(1), 0, 0, n, Trust); else mesh.SetIndexBufferData(data.GetSubArray(o, bytes).Reinterpret<ushort>(1), 0, 0, n, Trust); o += bytes; o += (4 - o % 4) % 4;
                mesh.subMeshCount = 1; mesh.SetSubMesh(0, new SubMeshDescriptor(0, n) { bounds = new Bounds(Vector3.zero, Vector3.one * 2), vertexCount = corners }, Trust); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2); mesh.UploadMeshData(true); own.Add(mesh); Triangles += n / 3;
                var go = new GameObject(mesh.name); go.transform.SetParent(transform, false); go.transform.localPosition = c; go.transform.localScale = half; if (piece >= 0) go.transform.SetParent(byNumber[piece], true);
                go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Mat(kind, zone, size == 0, piece >= 0 ? byNumber[piece].name : ""); r.shadowCastingMode = ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.receiveShadows = kind < 10;
            }
            Show(shownNow); Ready = true; Debug.Log("[PocketPet] The lab is up: " + count + " pieces, " + Triangles + " triangles");
        }

        static float Held(float v) => v / (1 + v / 1.2f) / 1.2f;
        /// The room as shiny things see it, and the same for whatever comes in here with a shine of its own.
        IEnumerator Mirror(int z)
        {
            var t = Resources.Load<TextAsset>(At + "look" + z); if (t == null) yield break; var pic = new Texture2D(2, 2, TextureFormat.RGB24, false); pic.LoadImage(t.bytes); Resources.UnloadAsset(t); yield return null;
            int s = pic.height / 2, w = pic.width; var px = pic.GetPixels32(); Destroy(pic); var cube = new Cubemap(s, TextureFormat.RGBA32, true) { name = "Lab look " + z, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; var face = new Color32[s * s]; int h = s / 4; var soft = new Color32[h * h]; var gentle = new Cubemap(h, TextureFormat.RGBA32, true) { name = "Lab shine " + z, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; own.Add(gentle); yield return null;
            for (int f = 0; f < 6; f++)
            {
                // The picture's rows count up from its foot; a face's count down from its top. The lamps are the upper half, the day the lower.
                for (int y = 0; y < s; y++) { int up = (s * 2 - 1 - y) * w + f * s, low = (s - 1 - y) * w + f * s; for (int x = 0; x < s; x++) { var c = px[up + x]; c.a = (byte)(Mathf.GammaToLinearSpace(px[low + x].g / 255f) * 255); face[y * s + x] = c; } }
                cube.SetPixelData(face, 0, (CubemapFace)f);
                // For whatever comes in here with a shine of its own: smaller, softer, and the lamps held back so nobody looks dipped in chrome.
                for (int y = 0; y < h; y++) for (int x = 0; x < h; x++)
                {
                    var c = Color.black; for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++) c += ((Color)face[(y * 4 + j) * s + x * 4 + i]).linear; c *= 1 / 16f; soft[y * h + x] = new Color(Held(c.r * 8.6f), Held(c.g * 10), Held(c.b * 12.2f)).gamma;
                }
                gentle.SetPixelData(soft, 0, (CubemapFace)f);
                yield return null;
            }
            cube.Apply(true, true); gentle.Apply(true, true); look[z] = cube; own.Add(cube);
            var g = new GameObject("Lab mirror " + z); g.transform.SetParent(transform, false); g.transform.position = Eye[z]; var p = probes[z] = g.AddComponent<ReflectionProbe>(); p.mode = ReflectionProbeMode.Custom; p.customBakedTexture = gentle; p.boxProjection = true; p.intensity = 1.2f; p.importance = 5; var mid = (Low[z] + High[z]) / 2; p.center = mid - Eye[z]; p.size = High[z] - Low[z] + Vector3.one * 0.5f; p.blendDistance = 0.4f; yield return null;
        }

        bool shownNow = true;
        /// Drawn at all: not while the rock hides every bit of it.
        public void Show(bool on) { if (Ready && on == shownNow) return; shownNow = on; foreach (var r in GetComponentsInChildren<MeshRenderer>(true)) if (r.name.StartsWith("Lab ")) r.enabled = on; }

        static readonly int DayId = Shader.PropertyToID("_LabDay"), FeetId = Shader.PropertyToID("_LabFeet");
        readonly Vector4[] feet = new Vector4[6]; int standing;
        /// Somebody or something stands here this frame: the floor under it is shaded.
        public void Under(Vector3 at, float wide) { if (standing < 6) feet[standing++] = new Vector4(at.x, at.y, at.z, wide); }
        Color day;

        /// Once a frame, after the sky has set its own: what comes in from outside. inside: you're down here, so the lamps light you too.
        public void Light(Vector3 you, bool inside)
        {
            day = RenderSettings.ambientSkyColor.linear * 1.15f; Shader.SetGlobalVector(DayId, new Vector4(day.r, day.g, day.b, 5)); while (standing < 6) feet[standing++] = Vector4.zero; Shader.SetGlobalVectorArray(FeetId, feet); standing = 0;
            if (!inside || people == null) return; Around(you, out var up, out var side, out var low); float e = seen ? 1 - Mathf.Exp(-Time.unscaledDeltaTime * 6) : 1; seen = true; for (int i = 0; i < 3; i++) shown[i] = Color.Lerp(shown[i], i == 0 ? up : i == 1 ? side : low, e);
            RenderSettings.ambientSkyColor = shown[0].gamma; RenderSettings.ambientEquatorColor = shown[1].gamma; RenderSettings.ambientGroundColor = shown[2].gamma;
        }
        bool seen; readonly Color[] shown = new Color[3];
        public void Left() => seen = false;

        /// The light on somebody standing here: from above, from all round, from below.
        void Around(Vector3 p, out Color up, out Color side, out Color low)
        {
            up = side = low = Color.clear; float x = p.x + 150 - px - 0.5f, y = p.z + 650 - py - 0.5f, sum = 0; int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            for (int i = 0; i < 4; i++)
            {
                int cx = x0 + (i & 1), cy = y0 + (i >> 1); if (cx < 0 || cy < 0 || cx >= pw || cy >= pd) continue; int o = 16 + (cy * pw + cx) * 25; if (people[o] == 0) continue; float k = (1 - Mathf.Abs(x - cx)) * (1 - Mathf.Abs(y - cy)) + 0.001f; sum += k;
                Color Side(int n) { int q = o + 1 + n * 4; var c = new Color(people[q] / 255f, people[q + 1] / 255f, people[q + 2] / 255f).linear * new Color(6.4f, 7.5f, 9.2f); float d = Mathf.GammaToLinearSpace(people[q + 3] / 255f); return new Color(c.r + day.r * d, c.g + day.g * d, c.b + day.b * d); }
                up += Side(2) * k; low += Side(5) * k; side += (Side(0) + Side(1) + Side(3) + Side(4)) * (k / 4);
            }
            if (sum <= 0) { up = side = low = new Color(0.2f, 0.16f, 0.12f); return; }
            up *= 1 / sum; side *= 1 / sum; low *= 1 / sum;
        }

        /// How bright a drawing in light is, and how much of it is there (0 to 1).
        public void Ghost(string name, float bright, float much)
        {
            var t = Piece(name); if (t == null) return; bool on = bright > 0.01f && much > 0; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (!on) return;
            foreach (Transform c in t) if (c.TryGetComponent<MeshRenderer>(out var r)) r.sharedMaterial.SetVector("_Holo", new Vector4(1, 1.6f * bright, much, t.position.y));
        }

        void OnDestroy() { foreach (var o in own) if (o != null) Destroy(o); if (I == this) I = null; }
    }
}
