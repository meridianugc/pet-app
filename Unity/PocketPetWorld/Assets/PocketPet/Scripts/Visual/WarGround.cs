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
    /// A war zone's ground and buildings, modeled and lit ahead of time (Tools/blender/karsa). One file holds every shape;
    /// one picture holds the light on every wall and road. The phone only has to lay a color over them (War.shader), which
    /// is a small part of what a street that works out its own light costs.
    public class WarGround : MonoBehaviour
    {
        /// What stops you, in the place's own meters.
        public readonly List<Rect> Solids = new List<Rect>();
        public int Triangles { get; private set; }
        /// Under the ground: what the lamps do to somebody standing there. Nothing for a place with a sky.
        public WarLamps Lamps { get; private set; }
        /// Places the shapes were built round, by name: where (in the place's own meters) and which way.
        public readonly List<(string name, Vector3 at, float face)> Spots = new List<(string, Vector3, float)>();
        public Vector3 Spot(string name, int which = 0) { foreach (var s in Spots) if (s.name == name && which-- == 0) return s.at; return Vector3.zero; }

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

        static readonly string[] Names = { "plaster", "concrete", "brick", "road", "dirt", "metal", "wood", "cloth", "salt", "saltfloor", "glow", "timber", "rock" };
        readonly List<UnityEngine.Object> own = new List<UnityEngine.Object>();

        public static WarGround Put(Transform parent, string id, Vector3 origin)
        {
            var go = new GameObject("Ground"); go.transform.SetParent(parent, false); go.transform.position = origin;
            var w = go.AddComponent<WarGround>(); var work = w.Load("PocketPet/War/" + id + "/", origin, null, false); while (work.MoveNext()) { } return w;
        }

        /// The same, but the shapes come in a few at a time: run what's handed back in work, and no frame of it is long. With
        /// stands, the file is a shelf of things (each a band) and every one of them is put wherever stands says, in the plaster it says.
        public static WarGround Later(Transform parent, string id, Vector3 origin, List<(Vector3 by, int paint)>[] stands, out IEnumerator work)
        {
            var go = new GameObject("Ground " + id); go.transform.SetParent(parent, false); go.transform.position = origin;
            var w = go.AddComponent<WarGround>(); work = w.Load("PocketPet/War/" + id + "/", origin, stands, true); return w;
        }

        /// The plasters of a town that was never painted twice the same.
        static readonly Vector3[] Paints = { Vector3.one, new Vector3(1.07f, 1.00f, 0.90f), new Vector3(0.92f, 0.95f, 0.99f), new Vector3(1.05f, 0.90f, 0.77f), new Vector3(0.86f, 0.84f, 0.80f) };
        static readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch();
        const double Slice = 7;         // milliseconds of a frame

        IEnumerator Load(string at, Vector3 origin, List<(Vector3 by, int paint)>[] stands, bool slowly)
        {
            TextAsset file;
            if (slowly)
            {
                // Read in the background, pictures too: they're in memory by the time something asks for them.
                var ask = Resources.LoadAsync<TextAsset>(at + "mesh"); var light = Resources.LoadAsync<Texture2D>(at + "map"); while (!ask.isDone || !light.isDone) yield return null; file = ask.asset as TextAsset;
                foreach (var n in Names) for (int e = 0; e < 2; e++) { bool own_ = n == "rock" || at.EndsWith("/front/") && (n == "dirt" || n == "road" && e == 0); var t = Resources.LoadAsync<Texture2D>((own_ ? at : "PocketPet/War/karsa/") + n + (e == 0 ? "_c" : "_n")); while (!t.isDone) yield return null; }
            }
            else file = Resources.Load<TextAsset>(at + "mesh");
            if (file == null) { Debug.LogError("[PocketPet] No war ground at " + at); yield break; }
            Lamps = WarLamps.Load(at + "people", origin); var shader = Resources.Load<Shader>(Lamps != null ? "PocketPet/WarLamp" : "PocketPet/War"); var map = Resources.Load<Texture2D>(at + "map");
            var mats = new Material[Names.Length * 2 * Paints.Length]; var looks = Looks(at);
            Material Mat(int kind, bool mapped, int paint = 0)
            {
                if (kind != 0) paint = 0; int i = (paint * Names.Length + kind) * 2 + (mapped ? 1 : 0); if (mats[i] != null) return mats[i];
                var m = new Material(shader) { name = "War " + Names[kind] }; var (tile, gain) = looks.TryGetValue(Names[kind], out var l) ? l : (1f, Vector4.one);
                Texture2D Tile(string end) { var t = Resources.Load<Texture2D>(at + Names[kind] + end); if (t != null || Lamps == null && !slowly && !at.EndsWith("/road/") && !at.EndsWith("/saltflat/") && !at.Contains("/ice") && !at.Contains("/aloft")) return t; if (kind >= 8 || at.EndsWith("/climb/")) t = Resources.Load<Texture2D>("PocketPet/War/mine/" + Names[kind] + end); if (t != null) return t; t = Resources.Load<Texture2D>("PocketPet/War/karsa/" + Names[kind] + end); return t != null ? t : Resources.Load<Texture2D>("PocketPet/War/mine/" + Names[kind] + end); }   // common surfaces are kept once
                var c = Names[kind] == "glow" ? null : Tile("_c"); var n = Names[kind] == "glow" ? null : Tile("_n");
                if (c != null) m.SetTexture("_BaseMap", c); else m.SetTexture("_BaseMap", Texture2D.whiteTexture);
                if (n != null) m.SetTexture("_BumpMap", n);
                if (mapped) m.SetTexture("_LightMap", map);
                m.SetVector("_Gain", new Vector4(gain.x * Paints[paint].x, gain.y * Paints[paint].y, gain.z * Paints[paint].z, 1)); m.SetVector("_Tile", new Vector4(1 / tile, n != null ? 1.3f : 0, Lamps != null ? Shine(Names[kind]) : 0, mapped ? 1 : 0)); m.SetVector("_Origin", origin);
                own.Add(m); return mats[i] = m;
            }

            Unity.Collections.NativeArray<byte> data; var raw = file.bytes; Resources.UnloadAsset(file); file = null;
            if (slowly)
            {
                var open = Task.Run(() => WarPack.OpenNative(raw)); while (!open.IsCompleted) yield return null;
                if (this == null) { open.Result.Dispose(); yield break; }
                data = open.Result; shelf = data;
            }
            else data = shelf = WarPack.OpenNative(raw);
            raw = null; int o = 4; clock.Restart();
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
                if (stands == null) Stand(c, 0);
                else if (band < stands.Length && stands[band] != null)
                    foreach (var (by, paint) in stands[band]) { Stand(c + by, paint); if (slowly && clock.Elapsed.TotalMilliseconds > Slice) { yield return null; clock.Restart(); } }
                if (slowly && clock.Elapsed.TotalMilliseconds > Slice) { yield return null; clock.Restart(); }

                void Stand(Vector3 where, int paint)
                {
                    var go = new GameObject(mesh.name); go.transform.SetParent(transform, false); go.transform.localPosition = where; go.transform.localScale = half; Pieces++; Drawn += count / 3;
                    go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Mat(kind, size == 0, paint);
                    r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; if (stands != null && size == 1) go.layer = Reach.Detail;
                    if (Lamps != null) { r.shadowCastingMode = ShadowCastingMode.Off; return; }     // every shadow of its own is in the light already
                    // Walls and floors keep people in the shade; what's small does it in the light picture only.
                    r.shadowCastingMode = size == 0 && Names[kind] != "road" && Names[kind] != "dirt" || size == 1 && Names[kind] == "concrete" ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    if (size == 2) go.layer = Reach.RoomShade;
                }
            }
            for (int i = 0; i < squares; i++) { float x0 = Num(), x1 = Num(), z0 = Num(), z1 = Num(); if (!slowly) Solids.Add(Rect.MinMaxRect(x0, z0, x1, z1)); }
            shelf.Dispose(); shelf = default;       // the meshes have their own copy now
            var spots = Resources.Load<TextAsset>(at + "spots"); float F(string t) => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture);
            if (spots != null) foreach (var line in spots.text.Split('\n')) { var w = line.Trim().Split(' '); if (w.Length >= 4) Spots.Add((w[0], new Vector3(F(w[1]), w.Length > 4 ? F(w[4]) : 0, F(w[2])), 90 - F(w[3]) * Mathf.Rad2Deg)); }
            Debug.Log("[PocketPet] War ground " + at + ": " + pieces + " pieces, " + Triangles + " triangles, " + Solids.Count + " solids");
        }

        /// How much a surface gleams under a lamp; a lamp's own glass says less than nothing.
        static float Shine(string kind) => kind == "glow" ? -1 : kind == "metal" ? 1.6f : kind == "salt" ? 0.35f : kind == "saltfloor" ? 0.15f : 0.1f;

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

        /// How much of it stands there: pieces, and triangles with everything counted as often as it stands.
        public int Pieces { get; private set; }
        public int Drawn { get; private set; }
        Unity.Collections.NativeArray<byte> shelf;

        void OnDestroy() { if (shelf.IsCreated) shelf.Dispose(); foreach (var o in own) if (o != null) Destroy(o); }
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
        /// The front in winter: a pale sun behind thin cloud, snow light from below, cold haze (front.py's own SUNC and sky).
        public static bool Winter;
        static readonly Color SnowSun = new Color(1, 0.84f, 0.66f); public static readonly Color SnowHaze = new Color(0.60f, 0.64f, 0.70f);
        static float flashUntil, near, far; static bool corners; static Color flash;

        /// The same street with the sun gone: a low moon where the sun stood, a few fires, and whatever you carry.
        public static bool Night { get; private set; }
        static readonly Color MoonColor = new Color(0.55f, 0.72f, 1); static readonly Color Dark = new Color(0.010f, 0.014f, 0.024f);
        static readonly int LampAt = Shader.PropertyToID("_WarLamps"), LampColor = Shader.PropertyToID("_WarLampColor"), TorchWay = Shader.PropertyToID("_WarTorchWay");
        static readonly Vector4[] lampAt = new Vector4[4], lampColor = new Vector4[4]; static int lamps;
        /// How bright the moon and the sky are for people, who are lit the ordinary way.
        static Color Dim(Color c) => new Color(c.r * 0.036f, c.g * 0.048f, c.b * 0.078f);

        /// Under the ground there's no sun: the lamps round you light people instead. Where you are is told every frame.
        public static WarLamps Under { get; private set; }
        public static Vector3 You;
        /// The lamps turned down for the night: 1 is all of them.
        public static float Lamps = 1;
        static readonly int GlowId = Shader.PropertyToID("_WarGlow"); static readonly Color Below = new Color(0.030f, 0.024f, 0.019f);
        static Vector3 lampWay = Vector3.up; static Color lampLight; static float lampPull;

        static Vector3 sunWay = Vector3.up; static Color sunLight;
        static Color Rest(Color light, float pull) => light * (1 - 0.6f * pull) + new Color(0.032f, 0.027f, 0.022f);

        /// What the light on your front adds, the way War.shader has it on the walls.
        static Vector4 beamAt, beamWay;
        static void Beam(ref UnityEngine.Rendering.SphericalHarmonicsL2 sh, Vector3 p)
        {
            if (beamWay.w <= 0) return; var t = p + Vector3.up * 1.1f - (Vector3)beamAt; float deep = t.sqrMagnitude * beamAt.w; if (deep >= 1) return; var way = t.normalized; float c = Vector3.Dot(way, beamWay), cone = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.90f, 0.98f, c)) + 0.10f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.72f, 0.95f, c));
            float power = beamWay.w * cone * (1 - deep) * (1 - deep) / (0.35f + deep * 14); if (power > 0.01f) sh.AddDirectionalLight(-way, new Color(1, 0.95f, 0.86f), Mathf.Min(power, 2.2f));
        }

        /// There's one live light, and it's turned the way your own lamp shines. Everybody else gets the light of where they
        /// stand: that light added, and yours taken off again.
        public static UnityEngine.Rendering.SphericalHarmonicsL2 At(Vector3 p)
        {
            var sh = new UnityEngine.Rendering.SphericalHarmonicsL2(); sh.Clear();
            if (Storm) { StormAir(p, out var hi, out var mid, out var lo); sh.AddAmbientLight(Color.Lerp(mid, lo, 0.4f)); sh.AddDirectionalLight(Vector3.up, hi, 0.5f); Beam(ref sh, p); return sh; } if (Under == null) { Color up = RenderSettings.ambientSkyColor.linear, round = RenderSettings.ambientEquatorColor.linear, low = RenderSettings.ambientGroundColor.linear; sh.AddAmbientLight(Color.Lerp(round, low, 0.4f)); sh.AddDirectionalLight(Vector3.up, up - low, 0.4f); Beam(ref sh, p); return sh; } Under.At(p, out var way, out var light, out float pull); light *= Lamps; way.y = Mathf.Max(way.y, 0.35f);
            float top = Mathf.Max(light.maxColorComponent, 0.001f); sh.AddAmbientLight(Rest(light, pull) * 0.9f); Beam(ref sh, p);
            // Right beside you it's the same lamp: taking it off and putting it back would only smear their faces.
            float far = Mathf.InverseLerp(3, 9, Vector3.Distance(p, You)); if (far <= 0) return sh; sh.AddDirectionalLight(way.normalized, light * (1 / top), top * pull * 1.5f * far); if (sunLight.maxColorComponent > 0.001f) sh.AddDirectionalLight(sunWay, sunLight, -far); return sh;
        }

        /// Under the ice: what light there is comes straight down and it's the color of the water, which is thick.
        public static bool Sea; static readonly int SeaId = Shader.PropertyToID("_WarSea");
        static readonly Color Deep = new Color(0.006f, 0.045f, 0.062f);
        static void TickSea(Light sun)
        {
            float k = Mathf.Lerp(1, 0.45f, Mathf.InverseLerp(-4, -34, You.y)); Shader.SetGlobalFloat(SeaId, 1); Shader.SetGlobalVector(SunId, new Vector4(0, 0, 0, White));
            if (sun != null) { sun.transform.rotation = Quaternion.LookRotation(Vector3.down + Vector3.forward * 0.18f); sun.color = new Color(0.55f, 0.92f, 1); sun.intensity = 0.55f * k; sun.shadowStrength = 0.6f; }
            RenderSettings.ambientSkyColor = (new Color(0.10f, 0.26f, 0.31f) * k).gamma; RenderSettings.ambientEquatorColor = (new Color(0.035f, 0.11f, 0.14f) * k).gamma; RenderSettings.ambientGroundColor = (new Color(0.012f, 0.040f, 0.052f) * k).gamma;
            RenderSettings.fogColor = (Deep * Mathf.Lerp(0.7f, 1, k)).gamma; RenderSettings.fogStartDistance = 1.5f; RenderSettings.fogEndDistance = 62; Sky.War(Vector3.up, RenderSettings.fogColor, Color.black, true); FlashTick(0);
        }

        /// Over the weather, at night: a moon, black sky, white hills of cloud under you, and whatever the lamps on board reach.
        public static bool Storm;
        /// How near you are to lamps, and in w how thick the cloud is that you're in: 0 none, 1 you can't see your own hands.
        public static System.Func<Vector3, float> Warm; public static float Cloud, Dawn; static float boltAt = -9, boltPower;
        /// To the moon, as the ship's light was worked out with it (aloft.py's SUN).
        static readonly Vector3 ToMoon = new Vector3(0.52f, 0.76f, 0.40f).normalized; static readonly Color StormMoon = new Color(0.52f, 0.66f, 1);
        public static void Bolt(float power) { boltAt = Time.time; boltPower = power; }
        static float BoltNow { get { float a = Time.time - boltAt; return a > 0.6f ? 0 : boltPower * (Mathf.Exp(-a * 9) + 0.6f * Mathf.Exp(-Mathf.Abs(a - 0.17f) * 34)); } }
        static void StormAir(Vector3 p, out Color up, out Color side, out Color low)
        {
            float k = BoltNow * 0.55f, w = Warm != null ? Warm(p) : 0; var lamp = new Color(0.46f, 0.34f, 0.21f) * w; up = new Color(0.050f, 0.070f, 0.120f) + new Color(0.55f, 0.66f, 0.90f) * k + lamp; side = new Color(0.036f, 0.048f, 0.080f) + new Color(0.40f, 0.50f, 0.72f) * k + lamp * 0.9f; low = new Color(0.046f, 0.058f, 0.090f) + new Color(0.45f, 0.55f, 0.80f) * k + lamp * 0.5f;
            if (Dawn > 0) { up += new Color(0.24f, 0.28f, 0.40f) * Dawn; side += new Color(0.42f, 0.29f, 0.24f) * Dawn; low += new Color(0.34f, 0.24f, 0.23f) * Dawn; }
        }
        static void TickStorm(Light sun)
        {
            float k = BoltNow * (1 - Dawn); var c = Color.Lerp(StormMoon * 0.62f, new Color(1.9f, 1.02f, 0.52f), Dawn) * (1 - 0.8f * Cloud) + new Color(0.70f, 0.84f, 1) * (k * 1.5f); Shader.SetGlobalFloat(SeaId, 1); Shader.SetGlobalVector(SunId, new Vector4(c.r, c.g, c.b, White)); float top = Mathf.Max(c.maxColorComponent, 0.001f);
            if (sun != null) { sun.transform.rotation = Quaternion.LookRotation(-ToMoon); sun.color = new Color(c.r / top, c.g / top, c.b / top).gamma; sun.intensity = top; sun.shadowStrength = 1; }
            StormAir(You, out var up, out var side, out var low); RenderSettings.ambientSkyColor = up.gamma; RenderSettings.ambientEquatorColor = side.gamma; RenderSettings.ambientGroundColor = low.gamma;
            var haze = Color.Lerp(Color.Lerp(new Color(0.014f, 0.020f, 0.038f), new Color(0.030f, 0.036f, 0.052f), Cloud), new Color(0.62f, 0.36f, 0.27f), Dawn) + new Color(0.16f, 0.20f, 0.29f) * (k * (0.35f + Cloud)); RenderSettings.fogColor = haze.gamma; RenderSettings.fogStartDistance = Mathf.Lerp(90, 1, Mathf.Sqrt(Cloud)); RenderSettings.fogEndDistance = Mathf.Lerp(1150, 34, Mathf.Sqrt(Cloud));
            Sky.War(Vector3.Slerp(ToMoon, new Vector3(0.62f, 0.10f, 0.48f).normalized, Dawn), haze.gamma, Color.Lerp(StormMoon, new Color(1, 0.62f, 0.32f), Dawn).gamma, true, false, Dawn); FlashTick(0);
        }

        static void TickUnder(Light sun)
        {
            Under.At(You, out var way, out var light, out float pull); light *= Lamps;
            // Eased, so walking from one lamp to the next turns the light and never makes it jump.
            float e = lampLight.maxColorComponent <= 0 ? 1 : 1 - Mathf.Exp(-Time.unscaledDeltaTime * 5); lampWay = Vector3.Slerp(lampWay, way, e).normalized; lampLight = Color.Lerp(lampLight, light, e); lampPull = Mathf.Lerp(lampPull, pull, e);
            // Low lamps throw shadows as long as the hall: never lower than this.
            var from = lampWay; from.y = Mathf.Max(from.y, 0.55f); from.Normalize();
            float top = Mathf.Max(lampLight.maxColorComponent, 0.001f), power = top * lampPull * 1.5f; var hue = new Color(lampLight.r / top, lampLight.g / top, lampLight.b / top);
            if (sun != null) { sun.transform.rotation = Quaternion.LookRotation(-from); sun.color = hue.gamma; sun.intensity = power; sun.shadowStrength = 1; }
            sunWay = from; sunLight = hue * power; var rest = Rest(lampLight, lampPull);
            RenderSettings.ambientSkyColor = (rest * 1.05f).gamma; RenderSettings.ambientEquatorColor = (rest * 0.85f).gamma; RenderSettings.ambientGroundColor = (rest * 0.60f).gamma;
            RenderSettings.fogColor = Below.gamma; RenderSettings.fogStartDistance = 1; RenderSettings.fogEndDistance = 118; Shader.SetGlobalVector(GlowId, new Vector4(5 * Lamps, Lamps, 0, 0.55f * lampPull));
            Sky.War(from, Below.gamma, (hue * Mathf.Min(power, 1)).gamma, true);
        }

        /// A fire in the street, seen at night only.
        public static void Lamp(Vector3 at, float reach, Color color) { if (lamps >= 4) return; lampAt[lamps] = new Vector4(at.x, at.y, at.z, 1 / (reach * reach)); lampColor[lamps++] = color; }
        /// A lamp that goes along with something. steady: it doesn't flicker.
        public static void MoveLamp(int i, Vector3 at, float reach, Color color, bool steady) { lampAt[i] = new Vector4(at.x, at.y, at.z, 1 / (reach * reach)); lampColor[i] = color; lampStill[i] = steady; lamps = Mathf.Max(lamps, i + 1); }
        /// How bright the moon is: 1 is Karsa's.
        public static float Moon = 1; static readonly int MoonId = Shader.PropertyToID("_WarMoon");
        static readonly bool[] lampStill = new bool[4];
        /// The lights on the front of whatever you're riding in. power 0: off.
        public static void Headlight(Vector3 at, Vector3 way, float reach, float power) { beamAt = new Vector4(at.x, at.y, at.z, 1 / (reach * reach)); beamWay = new Vector4(way.x, way.y, way.z, power); Shader.SetGlobalVector(TorchAt, beamAt); Shader.SetGlobalVector(TorchWay, beamWay); }
        static readonly int TorchAt = Shader.PropertyToID("_WarTorch");

        public static void Begin(bool night = false, WarLamps lampsHere = null)
        {
            if (On) return; On = true; Under = lampsHere; Night = night; lamps = 0; for (int i = 0; i < 4; i++) { lampAt[i] = lampColor[i] = Vector4.zero; lampStill[i] = false; } near = RenderSettings.fogStartDistance; far = RenderSettings.fogEndDistance;
            // The corners are dark in the light picture already.
            corners = OnePass.Corners; OnePass.Corners = false;
        }

        public static void End()
        {
            if (!On) return; On = Night = false; if (Storm) { Storm = false; Warm = null; Cloud = Dawn = 0; Shader.SetGlobalFloat(SeaId, 0); } if (Sea) { Sea = false; Shader.SetGlobalFloat(SeaId, 0); } Under = null; beamWay = Vector4.zero; Lamps = Moon = 1; lampLight = Color.clear; Shader.SetGlobalVector(FlashColor, Vector4.zero); Shader.SetGlobalVector(TorchWay, Vector4.zero); OnePass.Corners = corners; RenderSettings.fogStartDistance = near; RenderSettings.fogEndDistance = far; Shader.SetGlobalVector(FlashId, Vector4.zero);
        }

        /// Every frame, after the sky has set its own.
        public static void Tick(Light sun)
        {
            if (!On) return;
            Shader.SetGlobalFloat(MoonId, Moon); if (Sea) { TickSea(sun); return; } if (Storm) { TickStorm(sun); return; }
            if (Under != null) { TickUnder(sun); FlashTick(1); return; }
            var c = Night ? MoonColor : Winter ? SnowSun : SunColor; float power = Night ? (Winter ? 0.17f : 0.13f) * Moon : Winter ? 1.9f : SunPower;
            Shader.SetGlobalVector(SunId, new Vector4(c.r * power, c.g * power, c.b * power, White));
            if (sun != null) { sun.transform.rotation = Quaternion.LookRotation(-ToSun); sun.color = c.gamma; sun.intensity = power; sun.shadowStrength = 1; }
            Color sky = new Color(0.92f, 0.86f, 0.82f), side = new Color(0.52f, 0.45f, 0.37f), below = new Color(0.20f, 0.16f, 0.12f); if (Winter) { sky = new Color(0.74f, 0.80f, 0.90f); side = new Color(0.60f, 0.64f, 0.70f); below = new Color(0.46f, 0.49f, 0.54f); } if (Night) { sky = Dim(sky) * Moon; side = Dim(side) * Moon; below = Dim(below) * Moon; }
            RenderSettings.ambientSkyColor = sky.gamma; RenderSettings.ambientEquatorColor = side.gamma; RenderSettings.ambientGroundColor = below.gamma;
            var haze = Night ? Dark * (Winter ? 1.6f : 1) : Winter ? SnowHaze : Haze; RenderSettings.fogColor = haze.gamma; RenderSettings.fogStartDistance = 8; RenderSettings.fogEndDistance = Night ? 190 : Winter ? 400 : 330;
            Sky.War(ToSun, haze.gamma, c.gamma, Night, Winter);
            FlashTick(Night ? 1 : 0);
            if (!Night) return;
            // Every fire flickers in its own time.
            for (int i = 0; i < 4; i++) flicker[i] = lampStill[i] ? (Vector4)lampColor[i] : lampColor[i] * (0.8f + 0.35f * Mathf.PerlinNoise(Time.time * 6.5f, i * 9.1f));
            Shader.SetGlobalVectorArray(LampAt, lampAt); Shader.SetGlobalVectorArray(LampColor, flicker);
        }
        static void FlashTick(float dark) { float k = Mathf.Clamp01((flashUntil - Time.time) / 0.07f); var f = flash * k; Shader.SetGlobalVector(FlashColor, new Vector4(f.r, f.g, f.b, dark)); if (k <= 0) Shader.SetGlobalVector(FlashId, Vector4.zero); }
        static readonly Vector4[] flicker = new Vector4[4];

        /// A shot or a blast lights the walls round it for a moment.
        public static void Flash(Vector3 at, float reach, float power, float secs = 0.07f)
        {
            if (!On) return; flashUntil = Time.time + secs; flash = new Color(1, 0.62f, 0.28f) * power; Shader.SetGlobalVector(FlashId, new Vector4(at.x, at.y, at.z, 1 / (reach * reach)));
        }
    }
}
