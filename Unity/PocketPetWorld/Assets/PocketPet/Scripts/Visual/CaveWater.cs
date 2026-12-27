using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Water that glows from below: a net of light drifting over it, and the steam that comes off it.
    public static class CaveWater
    {
        static Material water, bath;

        /// One material for every pool, kept for good: painted once, a strip at a time, and used each time you come back.
        public static IEnumerator Paint()
        {
            if (water == null) { var r = Net("Glowing pool", "#084E4E", "#18B0A0", "#AAFFEC", m => water = m); while (r.MoveNext()) yield return null; }
        }

        /// The light on the bottom of a clean blue pool.
        public static IEnumerator PaintBath()
        {
            if (bath == null) { var r = Net("Bath floor", "#1C6F80", "#3A9CAA", "#A9E6E8", m => bath = m); while (r.MoveNext()) yield return null; }
        }

        static IEnumerator Net(string name, string low, string half, string high, System.Action<Material> done)
        {
            const int n = 256; var px = new Color32[n * n]; var wide = Dots(7, 4); var fine = Dots(13, 9); Color deep = Shapes.Hex(low), mid = Shapes.Hex(half), bright = Shapes.Hex(high);
            for (int y = 0; y < n; y++)
            {
                float v = (float)y / n, b = v * Mathf.PI * 2;
                for (int x = 0; x < n; x++)
                {
                    // Bent a little before the lines are drawn, so no two of the bright rings look alike, and still a repeat.
                    float u = (float)x / n, a = u * Mathf.PI * 2, bu = 0.018f * Mathf.Sin(2 * b + Mathf.Sin(a)) + 0.010f * Mathf.Sin(5 * b + 2 * a), bv = 0.018f * Mathf.Sin(2 * a + 1 + Mathf.Sin(b)) + 0.010f * Mathf.Sin(5 * a - 3 * b);
                    float big = Mathf.Clamp01(0.5f + 0.25f * Mathf.Sin(a + Mathf.Sin(2 * b)) + 0.25f * Mathf.Sin(b * 2 - a + 1.3f)), l = 0.30f + 0.22f * big + 0.42f * Line(wide, 7, u + bu, v + bv, 1.9f) * (0.4f + 0.6f * big) + 0.16f * Line(fine, 13, u + bv, v + bu, 1.7f);
                    px[y * n + x] = l < 0.55f ? Color.Lerp(deep, mid, l / 0.55f) : Color.Lerp(mid, bright, Mathf.Pow((l - 0.55f) / 0.45f, 1.3f));
                }
                if (y % 16 == 15) yield return null;
            }
            var net = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 }; net.SetPixels32(px); net.Apply(true, true);
            var made = new Material(Shapes.Glow(Color.white)) { name = name }; made.mainTexture = net; if (made.HasProperty("_BaseMap")) made.SetTexture("_BaseMap", net); done(made);
        }

        public static Material Water => water;
        public static Material Bath => bath;

        static Vector2[] Dots(int g, int seed) { var rng = new System.Random(seed); var d = new Vector2[g * g]; for (int i = 0; i < d.Length; i++) d[i] = new Vector2((float)rng.NextDouble(), (float)rng.NextDouble()); return d; }

        /// How close a spot is to the line halfway between its two nearest dots: light on the bottom of a pool gathers there.
        static float Line(Vector2[] dots, int g, float u, float v, float thin)
        {
            u *= g; v *= g; int iu = Mathf.FloorToInt(u), iv = Mathf.FloorToInt(v); float a = 9, b = 9;
            for (int y = iv - 1; y <= iv + 1; y++) for (int x = iu - 1; x <= iu + 1; x++) { var d = dots[(y + g) % g * g + (x + g) % g]; float p = x + d.x - u, q = y + d.y - v, r = Mathf.Sqrt(p * p + q * q); if (r < a) { b = a; a = r; } else if (r < b) b = r; }
            float l = Mathf.Clamp01(1 - (b - a) * thin); return l * l * l;
        }

        public static void Drift(Material m, float now)
        {
            var o = new Vector2(Mathf.Sin(now * 0.11f) * 0.22f + now * 0.008f, Mathf.Cos(now * 0.09f) * 0.2f); m.mainTextureOffset = o; if (m.HasProperty("_BaseMap")) m.SetTextureOffset("_BaseMap", o);
        }

        public static void Steam(Transform parent, Vector3 at, float r)
        {
            var go = new GameObject("Steam"); go.transform.SetParent(parent, false); go.transform.position = at; go.transform.rotation = Quaternion.Euler(-90, 0, 0); var p = go.AddComponent<ParticleSystem>(); p.Stop();
            var m = p.main; m.startLifetime = new ParticleSystem.MinMaxCurve(4, 7); m.startSpeed = new ParticleSystem.MinMaxCurve(0, 0.05f); m.startSize = new ParticleSystem.MinMaxCurve(0.9f, 2.2f); m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); m.startColor = new Color(0.72f, 0.95f, 0.9f, 0.075f); m.maxParticles = 40; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = p.emission; e.rateOverTime = r * 1.6f; var s = p.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = r; var up = p.velocityOverLifetime; up.enabled = true; up.space = ParticleSystemSimulationSpace.World; up.x = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f); up.y = new ParticleSystem.MinMaxCurve(0.22f, 0.5f); up.z = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);
            var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(0, 1) }); c.color = g; var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.6f, 1, 1.6f));
            var q = go.GetComponent<ParticleSystemRenderer>(); q.sharedMaterial = Resources.Load<Material>("PocketPet/Particle"); q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; p.Play();
        }
    }
}
