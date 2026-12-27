using UnityEngine;

namespace PocketPet
{
    /// Water that glows from below: a net of light drifting over it, and the steam that comes off it.
    public static class CaveWater
    {
        static Texture2D net; static Material water;

        /// One material for every pool, kept for good: it's built once and used each time you come back.
        public static Material Make(string hex)
        {
            if (water != null) return water;
            const int n = 128; if (net == null)
            {
                // The bright lines are where two cells of a repeating pattern of dots are the same distance away.
                net = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Cave water", wrapMode = TextureWrapMode.Repeat }; var dots = new Vector2[22]; var rng = new System.Random(4); for (int i = 0; i < dots.Length; i++) dots[i] = new Vector2((float)rng.NextDouble(), (float)rng.NextDouble()); var px = new Color32[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float a = 9, b = 9; var p = new Vector2(x, y) / n; foreach (var d in dots) { float u = Mathf.Abs(p.x - d.x), v = Mathf.Abs(p.y - d.y); if (u > 0.5f) u = 1 - u; if (v > 0.5f) v = 1 - v; float r = Mathf.Sqrt(u * u + v * v); if (r < a) { b = a; a = r; } else if (r < b) b = r; }
                    float line = Mathf.Pow(Mathf.Clamp01(1 - (b - a) * 11), 2.2f), l = 0.34f + 0.66f * line; px[y * n + x] = new Color(l * Mathf.Lerp(0.75f, 1.0f, line), l, l, 1);
                }
                net.SetPixels32(px); net.Apply(true, true);
            }
            water = new Material(Shapes.Glow(Shapes.Hex(hex))) { name = "Glowing pool" }; water.mainTexture = net; if (water.HasProperty("_BaseMap")) water.SetTexture("_BaseMap", net); return water;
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
