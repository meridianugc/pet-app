using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The plane going up: a rolling fireball that burns out into black smoke, burning bits thrown clear, and the
    /// wreck on fire where it comes to rest. Soft puffs in three clouds, no solid shapes.
    public partial class Life
    {
        static Material fireGlow, fireSmoke;

        /// One puff: a lumpy ball with ragged edges, thick enough in the middle to hide what's behind it.
        static Texture2D Puff(float seed, float ragged)
        {
            const int S = 128; var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "Puff", wrapMode = TextureWrapMode.Clamp }; var px = new Color32[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (x + 0.5f) / S * 2 - 1, v = (y + 0.5f) / S * 2 - 1, r = Mathf.Sqrt(u * u + v * v), n = 0, w = 1;
                for (int o = 0; o < 4; o++) { n += (Mathf.PerlinNoise(u * 1.7f / w + seed, v * 1.7f / w + seed * 2) - 0.5f) * w; w *= 0.52f; }
                float a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.94f, 0.30f, r - n * ragged)) * Mathf.InverseLerp(1, 0.86f, r), light = Mathf.Clamp01(0.74f + n * 0.7f + v * 0.16f);
                px[y * S + x] = new Color(light, light, light, a);
            }
            tex.SetPixels32(px); tex.Apply(true, true); return tex;
        }

        static Material PuffLook(string from, Texture2D tex, UnityEngine.Rendering.BlendMode over)
        {
            var m = new Material(Resources.Load<Material>("PocketPet/" + from)) { name = "Puff", mainTexture = tex }; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)over); m.SetFloat("_ZWrite", 0); return m;
        }

        static ParticleSystem Cloud(string name, Vector3 at, Transform on, bool glows, int most)
        {
            if (fireGlow == null) { fireGlow = PuffLook("Particle", Puff(7.3f, 0.9f), UnityEngine.Rendering.BlendMode.One); fireSmoke = PuffLook("Blood", Puff(21.7f, 0.6f), UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); }
            var go = new GameObject(name); go.transform.SetParent(on, false); if (on != null) go.transform.localPosition = at; else go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = most; main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            var turn = ps.rotationOverLifetime; turn.enabled = true; turn.z = new ParticleSystem.MinMaxCurve(-0.7f, 0.7f);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = glows ? fireGlow : fireSmoke; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.maxParticleSize = 2; r.sortingFudge = glows ? -4 : 4;
            return ps;
        }

        static void FadePuff(ParticleSystem ps, float from, float to, (Color c, float at)[] colors, (float a, float at)[] alphas)
        {
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, from, 1, to));
            var g = new Gradient(); var c = new GradientColorKey[colors.Length]; for (int i = 0; i < c.Length; i++) c[i] = new GradientColorKey(colors[i].c, colors[i].at);
            var a = new GradientAlphaKey[alphas.Length]; for (int i = 0; i < a.Length; i++) a[i] = new GradientAlphaKey(alphas[i].a, alphas[i].at);
            g.SetKeys(c, a); var over = ps.colorOverLifetime; over.enabled = true; over.color = g;
        }

        static readonly (Color, float)[] fireColors = { (new Color(1, 0.93f, 0.68f), 0), (new Color(1, 0.62f, 0.18f), 0.22f), (new Color(0.9f, 0.26f, 0.05f), 0.6f), (new Color(0.25f, 0.05f, 0.02f), 1) };

        void PlaneBlast(Vector3 at, Vector3 v)
        {
            var drift = v * 0.18f;
            // The fireball.
            var ball = Cloud("Fireball", at, null, true, 70); var m = ball.main; m.duration = 0.35f; m.loop = false; m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 1.5f); m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 13); m.startSize = new ParticleSystem.MinMaxCurve(2.4f, 6); m.gravityModifier = -0.22f;
            var e = ball.emission; e.rateOverTime = 60; e.SetBursts(new[] { new ParticleSystem.Burst(0, 42) }); var sh = ball.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 1.4f;
            var slow = ball.limitVelocityOverLifetime; slow.enabled = true; slow.limit = 2.4f; slow.dampen = 0.14f; Push(ball, drift);
            FadePuff(ball, 0.55f, 1.7f, fireColors, new[] { (0f, 0f), (0.68f, 0.05f), (0.5f, 0.5f), (0f, 1f) }); ball.Play(); Destroy(ball.gameObject, 3);
            // Black smoke rolling up out of it.
            var smoke = Cloud("Fire smoke", at + Vector3.up, null, false, 60); m = smoke.main; m.duration = 0.8f; m.loop = false; m.startDelay = 0.12f; m.startLifetime = new ParticleSystem.MinMaxCurve(3, 6.5f); m.startSpeed = new ParticleSystem.MinMaxCurve(1, 7); m.startSize = new ParticleSystem.MinMaxCurve(3.2f, 6.5f); m.gravityModifier = -0.09f;
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.07f, 0.068f, 0.068f, 0.95f), new Color(0.22f, 0.205f, 0.19f, 0.85f));
            e = smoke.emission; e.rateOverTime = 14; e.SetBursts(new[] { new ParticleSystem.Burst(0.05f, 26) }); sh = smoke.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 2;
            slow = smoke.limitVelocityOverLifetime; slow.enabled = true; slow.limit = 1.6f; slow.dampen = 0.1f; Push(smoke, drift * 0.6f);
            FadePuff(smoke, 0.5f, 2.3f, new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (0f, 0f), (1f, 0.04f), (0.7f, 0.5f), (0f, 1f) }); smoke.Play(); Destroy(smoke.gameObject, 9);
            // Burning bits.
            var bits = Cloud("Burning bits", at, null, true, 70); m = bits.main; m.duration = 0.1f; m.loop = false; m.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 2.2f); m.startSpeed = new ParticleSystem.MinMaxCurve(6, 26); m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.2f); m.gravityModifier = 1.1f; m.startColor = new Color(1, 0.72f, 0.3f);
            e = bits.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0, 60) }); sh = bits.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.8f; Push(bits, drift);
            var look = bits.GetComponent<ParticleSystemRenderer>(); look.renderMode = ParticleSystemRenderMode.Stretch; look.velocityScale = 0.045f; look.lengthScale = 1; bits.Play(); Destroy(bits.gameObject, 3);

            // The wreck burns, and trails smoke while it slides.
            if (fieldPlane != null)
            {
                var burn = Cloud("Wreck flames", new Vector3(0, 0.9f, 0.6f), fieldPlane, true, 60); m = burn.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.95f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.6f); m.startSize = new ParticleSystem.MinMaxCurve(1.1f, 2.8f); m.gravityModifier = -0.55f;
                e = burn.emission; e.rateOverTime = 46; sh = burn.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(1.6f, 0.5f, 3.4f); FadePuff(burn, 1, 0.25f, fireColors, new[] { (0f, 0f), (0.75f, 0.12f), (0.45f, 0.6f), (0f, 1f) }); burn.Play();
                var trail = Cloud("Wreck smoke", new Vector3(0, 1.6f, 0.4f), fieldPlane, false, 70); m = trail.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f); m.startSize = new ParticleSystem.MinMaxCurve(1.4f, 2.8f); m.gravityModifier = -0.14f; m.startColor = new Color(0.1f, 0.098f, 0.096f, 0.9f);
                e = trail.emission; e.rateOverTime = 13; sh = trail.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.8f; FadePuff(trail, 0.6f, 3, new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (0f, 0f), (1f, 0.05f), (0.6f, 0.5f), (0f, 1f) }); trail.Play();
            }
            StartCoroutine(FireLight(at));
            for (int i = 0; i < 3; i++) PlayClip(Arms.Sound(i == 0 ? "sniper" : "shotgun"), 1f);
        }

        /// Everything in it keeps some of the speed the plane had.
        static void Push(ParticleSystem ps, Vector3 v)
        {
            var o = ps.velocityOverLifetime; o.enabled = true; o.space = ParticleSystemSimulationSpace.World;
            o.x = new ParticleSystem.MinMaxCurve(v.x, AnimationCurve.EaseInOut(0, 1, 1, 0)); o.y = new ParticleSystem.MinMaxCurve(v.y, AnimationCurve.EaseInOut(0, 1, 1, 0)); o.z = new ParticleSystem.MinMaxCurve(v.z, AnimationCurve.EaseInOut(0, 1, 1, 0));
        }

        /// The flash on everything around, then the flicker of the burning wreck.
        IEnumerator FireLight(Vector3 at)
        {
            var l = new GameObject("Fire light").AddComponent<Light>(); l.type = LightType.Point; l.color = Shapes.Hex("#FF9A4A"); l.shadows = LightShadows.None; l.range = 46; l.transform.position = at;
            float t = 0;
            while (InPlane && t < 6)
            {
                t += Time.deltaTime; float flick = 0.75f + 0.5f * Mathf.PerlinNoise(Time.time * 11, 2.2f);
                l.intensity = Mathf.Lerp(26, 0, t / 0.8f) + Mathf.Clamp01(t / 0.6f) * 3.2f * flick; if (t > 0.8f) l.range = 16;
                if (fieldPlane != null && t > 0.3f) l.transform.position = fieldPlane.position + Vector3.up * 2.2f;
                yield return null;
            }
            Destroy(l.gameObject);
        }
    }
}
