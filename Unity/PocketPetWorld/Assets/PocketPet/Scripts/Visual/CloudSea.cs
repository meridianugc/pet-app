using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The top of a storm, from over it: hills of cloud with the moon on them (CloudSea.shader), and lightning inside.
    public class CloudSea : MonoBehaviour
    {
        const int Round = 96, Rings = 74; const float Wide = 1250;
        static readonly int AtId = Shader.PropertyToID("_StormAt"), ColorId = Shader.PropertyToID("_StormColor"), DriftId = Shader.PropertyToID("_Drift"), HomeId = Shader.PropertyToID("_Home");
        Material mat; Mesh sheet; Texture2D hills; LineRenderer bolt; Material hot; float struckAt = -9, power; Vector2 drift; Vector4 where; static readonly Color Blue = new Color(0.62f, 0.76f, 1);
        /// The level the hills stand on, in the world.
        public float Level { get; private set; }
        /// Which way it blows, and how fast.
        public Vector2 Wind = new Vector2(3, -9);

        /// home: they stay low round here, so whatever hangs there can be seen.
        public static CloudSea Put(Transform parent, Vector3 home, float low)
        {
            var go = new GameObject("Cloud sea"); go.transform.SetParent(parent, false); var c = go.AddComponent<CloudSea>(); c.Level = home.y; go.transform.position = home; c.Make(); c.mat.SetVector(HomeId, new Vector4(home.x, home.y, home.z, low)); return c;
        }

        void Make()
        {
            const int S = 256; var h = new float[S * S]; float most = 0, least = 9;
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float v = 0, a = 0.5f; for (int o = 0; o < 5; o++) { int n = 4 << o; v += a * (1 - Mathf.Abs(2 * Lump(x / (float)S * n, y / (float)S * n, n, o) - 1)); a *= 0.5f; } h[y * S + x] = v; most = Mathf.Max(most, v); least = Mathf.Min(least, v);
            }
            var px = new Color32[S * S]; float At(int x, int y) => (h[(y & (S - 1)) * S + (x & (S - 1))] - least) / (most - least);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) px[y * S + x] = new Color(At(x, y), Mathf.Clamp01(0.5f + (At(x - 1, y) - At(x + 1, y)) * 4), Mathf.Clamp01(0.5f + (At(x, y - 1) - At(x, y + 1)) * 4), 1);
            hills = new Texture2D(S, S, TextureFormat.RGBA32, true, true) { name = "Cloud hills", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 }; hills.SetPixels32(px); hills.Apply(true, true);

            // Rings, wider and wider apart: small squares under you and big ones out where the haze is.
            var v3 = new Vector3[Round * Rings + 1]; var tris = new List<int>(Round * Rings * 6); for (int r = 0; r < Rings; r++) { float t = (r + 1f) / Rings, far = Wide * (0.10f * t + 0.90f * t * t * t); for (int i = 0; i < Round; i++) { float a = (i + (r & 1) * 0.5f) * Mathf.PI * 2 / Round; v3[r * Round + i] = new Vector3(Mathf.Cos(a) * far, 0, Mathf.Sin(a) * far); } }
            int mid = Round * Rings; for (int i = 0; i < Round; i++) { int j = (i + 1) % Round; tris.Add(mid); tris.Add(j); tris.Add(i); for (int r = 0; r + 1 < Rings; r++) { int a = r * Round + i, b = r * Round + j, c = a + Round, d = b + Round; tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(d); tris.Add(c); } }
            sheet = new Mesh { name = "Cloud sea" }; sheet.vertices = v3; sheet.SetTriangles(tris, 0); sheet.bounds = new Bounds(Vector3.zero, new Vector3(Wide * 2, 500, Wide * 2)); sheet.UploadMeshData(true);
            mat = new Material(Resources.Load<Shader>("PocketPet/CloudSea")) { name = "Cloud sea" }; mat.SetTexture("_BaseMap", hills);
            gameObject.AddComponent<MeshFilter>().sharedMesh = sheet; var show = gameObject.AddComponent<MeshRenderer>(); show.sharedMaterial = mat; show.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; show.receiveShadows = false; show.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            hot = new Material(Shapes.Glow(new Color(5, 6.2f, 9))); bolt = new GameObject("Bolt").AddComponent<LineRenderer>(); bolt.transform.SetParent(transform, false); bolt.sharedMaterial = hot; bolt.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; bolt.useWorldSpace = true; bolt.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.8f, 0.7f), new Keyframe(1, 0.1f)); bolt.enabled = false;
        }

        static float Lump(float x, float y, int n, int seed)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
            float R(int a, int b) { a = (a % n + n) % n; b = (b % n + n) % n; uint k = (uint)(a * 374761393 + b * 668265263 + seed * 1274126177); k = (k ^ (k >> 13)) * 1274126177u; return ((k ^ (k >> 16)) & 0xffff) / 65535f; }
            return Mathf.Lerp(Mathf.Lerp(R(i, j), R(i + 1, j), u), Mathf.Lerp(R(i, j + 1), R(i + 1, j + 1), u), v);
        }

        /// Lightning in here somewhere, or down onto something. power 1 is close by.
        public void Strike(Vector3 at, float much, Vector3? from = null)
        {
            struckAt = Time.time; power = much; where = new Vector4(at.x, at.y, at.z, 1 / (420f * 420)); WarLight.Bolt(much);
            if (from == null) { bolt.enabled = false; return; }
            var a = from.Value; int n = 22; float len = (at - a).magnitude; bolt.positionCount = n; bolt.widthMultiplier = Mathf.Clamp(len * 0.004f, 0.25f, 2.2f); var off = Vector3.zero; for (int i = 0; i < n; i++) { float t = i / (n - 1f); off = off * 0.8f + Random.insideUnitSphere * len * 0.045f; bolt.SetPosition(i, Vector3.Lerp(a, at, t) + off * Mathf.Sin(t * Mathf.PI)); } bolt.enabled = true;
        }

        void LateUpdate()
        {
            var cam = Camera.main; if (cam == null || mat == null) return; var c = cam.transform.position; transform.position = new Vector3(Mathf.Round(c.x / 6) * 6, Level, Mathf.Round(c.z / 6) * 6); drift += Wind * Time.deltaTime; mat.SetVector(DriftId, new Vector4(drift.x, drift.y, 0, 0));
            // It strikes two or three times down the same road, quicker than you can count.
            float age = Time.time - struckAt, k = age > 0.6f ? 0 : Mathf.Exp(-age * 9) + 0.7f * Mathf.Exp(-Mathf.Abs(age - 0.17f) * 34) + 0.4f * Mathf.Exp(-Mathf.Abs(age - 0.33f) * 30); if (bolt.enabled) { if (age > 0.42f) bolt.enabled = false; else Shapes.SetColor(hot, new Color(5, 6.2f, 9) * Mathf.Clamp01(k)); }
            Shader.SetGlobalVector(AtId, where); Shader.SetGlobalVector(ColorId, Blue * (k * power * 1.6f));
        }

        void OnDestroy() { Shader.SetGlobalVector(ColorId, Vector4.zero); foreach (var o in new Object[] { mat, sheet, hills, hot }) if (o != null) Destroy(o); }
    }
}
