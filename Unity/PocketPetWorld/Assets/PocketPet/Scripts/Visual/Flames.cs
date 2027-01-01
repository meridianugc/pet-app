using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Explosions, flames and thick smoke, all out of one small picture (Tex/fire.png). Three explosions are made once
    /// and used again; a fire burns until its time is up and puts itself out.
    public class Flames : MonoBehaviour
    {
        static Material flameMat, smokeMat, scorchMat;
        static Texture2D sheet;

        static Material Made(bool adds)
        {
            sheet ??= Resources.Load<Texture2D>("PocketPet/Tex/fire");
            var m = new Material(Resources.Load<Material>("PocketPet/Particle")) { name = adds ? "Flame" : "Thick smoke", mainTexture = sheet };
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", sheet);
            if (adds) { if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One); if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); }
            return m;
        }
        static Material Flame => flameMat != null ? flameMat : flameMat = Made(true);
        static Material Smoke => smokeMat != null ? smokeMat : smokeMat = Made(false);

        /// Row 0 of the sheet is smoke, row 1 is fire; from and to pick the pictures along it.
        internal static ParticleSystem Puffs(Transform parent, string name, bool flame, float from, float to, int most)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = false; main.playOnAwake = false; main.maxParticles = most; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0;
            var sheet = ps.textureSheetAnimation; sheet.enabled = true; sheet.numTilesX = 4; sheet.numTilesY = 2; sheet.animation = ParticleSystemAnimationType.SingleRow;
            sheet.rowMode = ParticleSystemAnimationRowMode.Custom; sheet.rowIndex = flame ? 1 : 0; sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0); sheet.startFrame = new ParticleSystem.MinMaxCurve(from, to);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = flame ? Flame : Smoke; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.sortingFudge = flame ? -2 : 2; r.maxParticleSize = 3;
            return ps;
        }

        internal static ParticleSystem.MinMaxCurve Two(float a, float b) => new ParticleSystem.MinMaxCurve(a, b);
        internal static void Fade(ParticleSystem ps, params (float t, float a, Color c)[] keys)
        {
            var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient(); var a = new GradientAlphaKey[keys.Length]; var c = new GradientColorKey[keys.Length];
            for (int i = 0; i < keys.Length; i++) { a[i] = new GradientAlphaKey(keys[i].a, keys[i].t); c[i] = new GradientColorKey(keys[i].c, keys[i].t); }
            g.SetKeys(c, a); col.color = g;
        }
        internal static void Grows(ParticleSystem ps, float from, float to) { var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, from, 0, (to - from) * 2.4f), new Keyframe(1, to, 0, 0))); }

        // ---------- Explosions ----------

        class Boom { public Transform Root; public ParticleSystem Ball, Column, Dust, Sparks; public Light Glow; public float At; }
        static readonly List<Boom> booms = new List<Boom>();
        static int nextBoom;
        static GameObject host;

        static Boom Make()
        {
            if (host == null) { host = new GameObject("Explosions"); host.AddComponent<Flames>(); booms.Clear(); marks.Clear(); }
            var b = new Boom { Root = new GameObject("Explosion").transform }; b.Root.SetParent(host.transform, false);
            b.Ball = Puffs(b.Root, "Fireball", true, 0.5f, 0.99f, 26);
            { var m = b.Ball.main; m.startLifetime = Two(0.28f, 0.62f); m.startSpeed = Two(1.5f, 7.5f); m.startSize = Two(1.4f, 3.1f); m.startRotation = Two(0, 6.28f); m.gravityModifier = -0.15f; var s = b.Ball.shape; s.shapeType = ParticleSystemShapeType.Hemisphere; s.radius = 0.4f; var l = b.Ball.limitVelocityOverLifetime; l.enabled = true; l.dampen = 0.16f; l.limit = 1.2f; }
            Grows(b.Ball, 0.35f, 1.25f); Fade(b.Ball, (0, 1, Color.white), (0.35f, 1, new Color(1, 0.86f, 0.6f)), (1, 0, new Color(0.6f, 0.16f, 0.05f)));
            b.Column = Puffs(b.Root, "Smoke", false, 0, 0.99f, 30);
            { var m = b.Column.main; m.startLifetime = Two(2.4f, 5.2f); m.startSpeed = Two(0.8f, 4.6f); m.startSize = Two(1.8f, 3.8f); m.startRotation = Two(0, 6.28f); m.gravityModifier = -0.045f; m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.09f, 0.085f, 0.08f, 0.9f), new Color(0.26f, 0.24f, 0.22f, 0.8f)); var s = b.Column.shape; s.shapeType = ParticleSystemShapeType.Hemisphere; s.radius = 0.7f; var l = b.Column.limitVelocityOverLifetime; l.enabled = true; l.dampen = 0.09f; l.limit = 0.7f; var spin = b.Column.rotationOverLifetime; spin.enabled = true; spin.z = Two(-0.3f, 0.3f); }
            Grows(b.Column, 0.45f, 1.7f); Fade(b.Column, (0, 0, Color.white), (0.05f, 1, Color.white), (0.5f, 0.7f, Color.white), (1, 0, Color.white));
            b.Dust = Puffs(b.Root, "Dust", false, 0, 0.99f, 20);
            { var m = b.Dust.main; m.startLifetime = Two(0.9f, 2.0f); m.startSpeed = Two(5, 9); m.startSize = Two(0.9f, 1.8f); m.startRotation = Two(0, 6.28f); m.startColor = new Color(0.52f, 0.48f, 0.42f, 0.5f); var s = b.Dust.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = 0.5f; s.rotation = new Vector3(90, 0, 0); var l = b.Dust.limitVelocityOverLifetime; l.enabled = true; l.dampen = 0.13f; l.limit = 0.4f; }
            Grows(b.Dust, 0.6f, 1.9f); Fade(b.Dust, (0, 0.9f, Color.white), (1, 0, Color.white));
            b.Sparks = Puffs(b.Root, "Embers", true, 0.5f, 0.99f, 46);
            { var m = b.Sparks.main; m.startLifetime = Two(0.5f, 1.5f); m.startSpeed = Two(7, 19); m.startSize = Two(0.05f, 0.14f); m.gravityModifier = 1.5f; var s = b.Sparks.shape; s.shapeType = ParticleSystemShapeType.Hemisphere; s.radius = 0.3f; var r = b.Sparks.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.035f; r.lengthScale = 1.4f; }
            foreach (var up in new[] { b.Ball, b.Column, b.Sparks }) { var s = up.shape; s.rotation = new Vector3(-90, 0, 0); }
            b.Glow = new GameObject("Glow").AddComponent<Light>(); b.Glow.transform.SetParent(b.Root, false); b.Glow.transform.localPosition = Vector3.up * 1.4f; b.Glow.type = LightType.Point; b.Glow.range = 26; b.Glow.color = Shapes.Hex("#FFB15C"); b.Glow.shadows = LightShadows.None; b.Glow.enabled = false;
            booms.Add(b); return b;
        }

        /// Size 1 is a grenade, 1.6 a car. Ground: where the floor is, for the scorch mark.
        public static void Blast(Vector3 at, float size, float ground)
        {
            if (host == null) Make();
            var b = booms.Count < 6 ? Make() : booms[nextBoom++ % booms.Count];
            b.Root.position = at; b.Root.localScale = Vector3.one * size; b.At = Time.time;
            void Go(ParticleSystem ps, int n) { ps.Clear(); var m = ps.main; m.startSizeMultiplier = ps == b.Ball ? 3.1f * size : ps == b.Column ? 3.8f * size : ps == b.Dust ? 1.8f * size : 0.14f; ps.Emit(n); }
            Go(b.Ball, 22); Go(b.Column, 24); Go(b.Dust, 18); Go(b.Sparks, 40);
            b.Glow.enabled = true; b.Glow.intensity = 16;
            Scorch(new Vector3(at.x, ground, at.z), 2.6f * size);
        }

        // ---------- A mountain at work ----------

        /// Red-hot stone thrown up out of a crater and falling back, fire under it, and a column of ash above that leans with the wind. Runs until the whole thing is destroyed.
        public static Transform Volcano(Transform parent, Vector3 at)
        {
            var root = new GameObject("Eruption").transform; root.SetParent(parent, false); root.position = at;
            void Run(ParticleSystem ps, float rate, float radius, float angle) { var m = ps.main; m.loop = true; var e = ps.emission; e.rateOverTime = rate; var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = angle; s.radius = radius; s.rotation = new Vector3(-90, 0, 0); ps.Play(); }
            var stones = Puffs(root, "Hot stones", true, 0.5f, 0.99f, 420); { var m = stones.main; m.startLifetime = Two(5, 9); m.startSpeed = Two(38, 74); m.startSize = Two(0.9f, 2.8f); m.gravityModifier = 1.25f; var r = stones.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1.3f; } Fade(stones, (0, 1, Color.white), (0.5f, 1, new Color(1, 0.62f, 0.3f)), (1, 0, new Color(0.6f, 0.12f, 0.04f))); Run(stones, 52, 7, 15);
            var fire = Puffs(root, "Fire", true, 0.5f, 0.99f, 90); { var m = fire.main; m.startLifetime = Two(0.9f, 2); m.startSpeed = Two(16, 40); m.startSize = Two(10, 20); m.startRotation = Two(0, 6.28f); } Grows(fire, 0.4f, 1.2f); Fade(fire, (0, 0.9f, Color.white), (0.4f, 0.8f, new Color(1, 0.7f, 0.35f)), (1, 0, new Color(0.55f, 0.1f, 0.03f))); Run(fire, 34, 6, 8);
            var ash = Puffs(root, "Ash", false, 0, 0.99f, 170); { var m = ash.main; m.startLifetime = Two(14, 22); m.startSpeed = Two(13, 20); m.startSize = Two(30, 52); m.startRotation = Two(0, 6.28f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.07f, 0.06f, 0.06f, 0.85f), new Color(0.2f, 0.17f, 0.16f, 0.75f)); var v = ash.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = Two(3, 7); v.y = Two(0, 0); v.z = Two(-3, -1); var spin = ash.rotationOverLifetime; spin.enabled = true; spin.z = Two(-0.1f, 0.1f); } Grows(ash, 0.5f, 2.2f); Fade(ash, (0, 0, new Color(1, 0.45f, 0.2f)), (0.06f, 1, new Color(1, 0.6f, 0.4f)), (0.25f, 0.9f, Color.white), (1, 0, Color.white)); Run(ash, 8, 9, 9);
            var glow = new GameObject("Glow").AddComponent<Light>(); glow.transform.SetParent(root, false); glow.transform.localPosition = Vector3.up * 70; glow.type = LightType.Point; glow.range = 520; glow.color = Shapes.Hex("#FF7A30"); glow.shadows = LightShadows.None; glow.intensity = 900;
            return root;
        }

        // ---------- What's left on the ground ----------

        static readonly List<Transform> marks = new List<Transform>();
        static int nextMark;

        static void Scorch(Vector3 at, float size)
        {
            if (scorchMat == null) { scorchMat = Made(false); scorchMat.name = "Scorch"; scorchMat.mainTextureScale = new Vector2(0.25f, 0.5f); scorchMat.mainTextureOffset = new Vector2(0.25f, 0.5f); if (scorchMat.HasProperty("_BaseMap")) { scorchMat.SetTextureScale("_BaseMap", new Vector2(0.25f, 0.5f)); scorchMat.SetTextureOffset("_BaseMap", new Vector2(0.25f, 0.5f)); } Shapes.SetColor(scorchMat, new Color(0.03f, 0.028f, 0.025f, 0.85f)); scorchMat.renderQueue = 2460; }
            Transform t;
            if (marks.Count < 8)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.name = "Scorch"; t = q.transform; t.SetParent(host.transform, false);
                var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = scorchMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; marks.Add(t);
            }
            else t = marks[nextMark++ % marks.Count];
            t.position = at + Vector3.up * (0.014f + marks.IndexOf(t) * 0.0006f); t.rotation = Quaternion.Euler(90, Random.Range(0, 360f), 0); t.localScale = Vector3.one * size * 1.5f;
        }

        void Update()
        {
            foreach (var b in booms) if (b.Glow != null && b.Glow.enabled) { float k = (Time.time - b.At) / 0.7f; b.Glow.intensity = 16 * Mathf.Clamp01(1 - k) * Mathf.Clamp01(1 - k); if (k > 1) b.Glow.enabled = false; }
        }

        // ---------- Something burning ----------

        public class Blaze : MonoBehaviour
        {
            public float Radius, Ends; public bool SmokeOnly;
            ParticleSystem fire, smoke; Light glow; AudioSource sound; float seed, strength;
            public bool Out => Time.time > Ends;

            public void Set(float radius, float seconds, bool smokeOnly)
            {
                Radius = radius; Ends = Time.time + seconds; SmokeOnly = smokeOnly; seed = Random.value * 10; float r = Mathf.Max(0.35f, radius);
                smoke = Puffs(transform, "Smoke", false, 0, 0.99f, 34);
                { var m = smoke.main; m.loop = true; m.startLifetime = Two(1.8f, 3.6f); m.startSpeed = Two(0.6f, 1.4f); m.startSize = Two(0.5f * r + 0.2f, 0.9f * r + 0.5f); m.startRotation = Two(0, 6.28f); m.gravityModifier = -0.09f; m.startColor = smokeOnly ? new ParticleSystem.MinMaxGradient(new Color(0.5f, 0.5f, 0.5f, 0.45f), new Color(0.24f, 0.24f, 0.25f, 0.6f)) : new ParticleSystem.MinMaxGradient(new Color(0.07f, 0.065f, 0.06f, 0.75f), new Color(0.2f, 0.18f, 0.17f, 0.6f)); var s = smoke.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 9; s.radius = r * 0.5f; s.rotation = new Vector3(-90, 0, 0); if (!smokeOnly) s.position = Vector3.up * r * 0.7f; var spin = smoke.rotationOverLifetime; spin.enabled = true; spin.z = Two(-0.4f, 0.4f); }
                Grows(smoke, 0.5f, 2.3f); Fade(smoke, (0, 0, Color.white), (0.12f, 1, Color.white), (0.55f, 0.6f, Color.white), (1, 0, Color.white));
                { var em = smoke.emission; em.rateOverTime = smokeOnly ? 6 : 8; } smoke.Play();
                if (smokeOnly) return;
                fire = Puffs(transform, "Flames", true, 0, 0.49f, 44);
                { var m = fire.main; m.loop = true; m.startLifetime = Two(0.35f, 0.8f); m.startSpeed = Two(0.3f, 1.1f); m.startSize = Two(0.5f + r * 0.25f, 0.9f + r * 0.5f); m.startRotation = Two(-0.25f, 0.25f); m.gravityModifier = -0.12f; var s = fire.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = r * 0.85f; s.rotation = new Vector3(-90, 0, 0); s.randomDirectionAmount = 0; s.position = Vector3.up * 0.25f; var v = fire.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = Two(-0.1f, 0.1f); v.z = Two(-0.1f, 0.1f); v.y = Two(0.5f, 1.3f); }
                Grows(fire, 0.7f, 1.1f); Fade(fire, (0, 0, Color.white), (0.15f, 0.95f, Color.white), (0.6f, 0.8f, new Color(1, 0.8f, 0.55f)), (1, 0, new Color(0.7f, 0.25f, 0.1f)));
                { var em = fire.emission; em.rateOverTime = 26 + r * 8; } fire.Play();
                glow = new GameObject("Glow").AddComponent<Light>(); glow.transform.SetParent(transform, false); glow.transform.localPosition = Vector3.up * 0.9f; glow.type = LightType.Point; glow.range = 7 + r * 3; glow.color = Shapes.Hex("#FF9A3D"); glow.shadows = LightShadows.None;
                sound = gameObject.AddComponent<AudioSource>(); sound.clip = Resources.Load<AudioClip>("PocketPet/Audio/fire_loop"); sound.loop = true; sound.spatialBlend = 0; sound.volume = 0; if (sound.clip != null) sound.Play();
            }

            void Update()
            {
                strength = Mathf.MoveTowards(strength, Out ? 0 : 1, Time.deltaTime * (Out ? 0.8f : 2.5f));
                if (glow != null) glow.intensity = strength * (2.6f + Mathf.PerlinNoise(Time.time * 7, seed) * 2.4f);
                if (sound != null && Avatar.Player != null) sound.volume = strength * 0.7f * Mathf.Clamp01(1.1f - (Avatar.Player.position - transform.position).magnitude / 26);
                if (!Out) return;
                foreach (var ps in new[] { fire, smoke }) if (ps != null) { var em = ps.emission; em.enabled = false; }
                if (Time.time > Ends + 4) Destroy(gameObject);
            }
        }

        public static Blaze Burn(Vector3 at, float radius, float seconds, bool smokeOnly = false, Transform on = null)
        {
            var go = new GameObject(smokeOnly ? "Smoking" : "Burning"); if (on != null) go.transform.SetParent(on, false); go.transform.position = at;
            var b = go.AddComponent<Blaze>(); b.Set(radius, seconds, smokeOnly); return b;
        }
    }
}
