using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Graphic gunshot effects: blood spray and mist, splatter on the ground, wounds that
    /// drip, pools that spread under a body, bloody screen hits, and physics ragdoll falls.
    /// Everything is built in code (no art packs), and old decals clean themselves up.
    public static class Gore
    {
        static Material particle;
        static Material Particle
        {
            get
            {
                if (particle == null) particle = Resources.Load<Material>("PocketPet/Blood");
                if (particle == null) particle = Resources.Load<Material>("PocketPet/Particle");
                return particle;
            }
        }

        // ---------- Hits ----------

        /// A bullet hitting a person: a red puff where it went in, a spray of droplets out
        /// the far side, and splatter on the ground behind them. Bigger guns spray more.
        public static void Hit(Vector3 at, Vector3 dir, float groundY, float power = 1, bool head = false)
        {
            dir.y = Mathf.Max(dir.y, -0.2f);
            if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
            dir.Normalize();
            float p = Mathf.Clamp(power, 0.5f, 2.5f) * (head ? 1.5f : 1);
            Mist(at, dir, p);
            Spray(at, dir, p);
            // Thrown over the ground behind them, and up whatever's close behind.
            var flat = new Vector3(dir.x, 0, dir.z).normalized;
            if (flat.sqrMagnitude < 0.01f) flat = Vector3.forward;
            var under = new Vector3(at.x, groundY, at.z);
            BloodMarks.Cast(under + flat * Random.Range(0.1f, 0.5f), flat, Random.Range(0.5f, 0.8f) * Mathf.Sqrt(p));
            if (p > 1.1f) BloodMarks.Cast(under + flat * Random.Range(0.6f, 1.1f), flat, Random.Range(0.6f, 0.9f) * Mathf.Sqrt(p));
            if (head) BloodMarks.Blot(under + flat * Random.Range(0.5f, 1.1f), 0.55f);
            BloodMarks.Behind(at, dir, p);
        }

        static void Mist(Vector3 at, Vector3 dir, float p)
        {
            var go = new GameObject("Blood mist");
            go.transform.position = at;
            go.transform.rotation = Quaternion.LookRotation(dir);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.1f; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2.2f * p);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f * p);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.02f, 0.03f, 0.85f), new Color(0.75f, 0.05f, 0.05f, 0.6f));
            main.gravityModifier = 0.15f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, (short)(10 * p)) });
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 35; shape.radius = 0.03f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.6f, 1, 1.6f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            col.color = g;
            Finish(go, ps, 1.2f);
        }

        static void Spray(Vector3 at, Vector3 dir, float p)
        {
            var go = new GameObject("Blood spray");
            go.transform.position = at;
            go.transform.rotation = Quaternion.LookRotation(dir);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.12f; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.5f * p);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.07f);
            main.startColor = new ParticleSystem.MinMaxGradient(Shapes.Hex("#8E0B0E"), Shapes.Hex("#5A0507"));
            main.gravityModifier = 1.4f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, (short)(28 * p)) });
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 22; shape.radius = 0.02f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.03f; r.lengthScale = 1.2f;
            Finish(go, ps, 1.5f);
        }

        static void Finish(GameObject go, ParticleSystem ps, float life)
        {
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Particle;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            Object.Destroy(go, life);
        }

        // ---------- Pools ----------

        /// A pool of blood that slowly spreads out from under a body.
        public static void Pool(Avatar body, float size = 1)
        {
            if (body == null) return;
            var runner = body.gameObject.AddComponent<BloodPool>();
            runner.Size = size;
        }

        // ---------- Wounds ----------

        const int MaxStains = 36;
        static readonly List<GameObject> stains = new List<GameObject>();
        static Material stain;
        static Mesh stainBox;

        static Material Stain
        {
            get
            {
                if (stain != null) return stain;
                stain = new Material(Resources.Load<Shader>("PocketPet/BloodStain")) { name = "Blood stain" };
                stain.SetTexture("_BaseMap", Resources.Load<Texture2D>("PocketPet/Tex/bloodpool"));
                return stain;
            }
        }

        static Mesh StainBox
        {
            get
            {
                if (stainBox != null) return stainBox;
                var v = new Vector3[8]; for (int i = 0; i < 8; i++) v[i] = new Vector3((i & 1) - 0.5f, (i >> 1 & 1) - 0.5f, (i >> 2) - 0.5f);
                stainBox = new Mesh { name = "Stain box", vertices = v, triangles = new[] { 0, 2, 3, 0, 3, 1, 4, 5, 7, 4, 7, 6, 0, 1, 5, 0, 5, 4, 2, 6, 7, 2, 7, 3, 0, 4, 6, 0, 6, 2, 1, 3, 7, 1, 7, 5 } };
                stainBox.RecalculateBounds();
                return stainBox;
            }
        }

        public static Mesh StainShape => StainBox;
        /// Its own paint, since every bruise is a different shade.
        public static Material BruisePaint() => Stain == null ? null : new Material(Stain) { name = "Bruise" };

        /// Blood soaking into whatever they're wearing where the bullet went in, dripping for a few seconds.
        public static void Wound(Avatar body, Vector3 at)
        {
            if (body == null) return;
            var bone = NearestBone(body, at);
            if (bone == null) return;
            int had = 0;
            foreach (Transform c in bone) if (c.name == "Wound") had++;
            if (had >= 3) return;
            stains.RemoveAll(s => s == null);
            if (stains.Count >= MaxStains) { Object.Destroy(stains[0]); stains.RemoveAt(0); }
            // Out from the middle of the limb, so the stain lies on the skin or the shirt.
            var next = bone.childCount > 0 ? bone.GetChild(0).position - bone.position : body.transform.up;
            var outward = Vector3.ProjectOnPlane(at - bone.position, next);
            if (outward.sqrMagnitude < 1e-4f) outward = body.transform.forward;
            var w = new GameObject("Wound"); stains.Add(w);
            w.transform.SetPositionAndRotation(at, Quaternion.LookRotation(outward) * Quaternion.Euler(0, 0, Random.Range(0f, 360f)));
            w.AddComponent<MeshFilter>().sharedMesh = StainBox;
            var paint = w.AddComponent<MeshRenderer>(); paint.sharedMaterial = Stain; paint.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            w.transform.SetParent(bone, true);
            w.AddComponent<BloodSoak>().Wide = Random.Range(0.15f, 0.23f);
            Object.Destroy(w, 120);
            var drip = new GameObject("Drip");
            drip.transform.SetParent(w.transform, false);
            var ps = drip.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 7; main.loop = false;
            main.startLifetime = 0.7f; main.startSpeed = 0.05f; main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.04f);
            main.startColor = Shapes.Hex("#6E0709"); main.gravityModifier = 1;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            var em = ps.emission; em.rateOverTime = 5;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.02f;
            var r = drip.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1.5f;
            r.sharedMaterial = Particle;
            ps.Play();
        }

        static readonly string[] BoneNames = { "Head", "Neck", "Torso", "Abdomen", "Hips", "UpperArm.L", "UpperArm.R", "LowerArm.L", "LowerArm.R", "UpperLeg.L", "UpperLeg.R", "LowerLeg.L", "LowerLeg.R" };

        static Transform NearestBone(Avatar body, Vector3 at)
        {
            Transform best = null; float bd = 1e9f;
            foreach (var t in body.GetComponentsInChildren<Transform>())
            {
                if (System.Array.IndexOf(BoneNames, t.name) < 0) continue;
                float d = (t.position - at).sqrMagnitude;
                if (d < bd) { bd = d; best = t; }
            }
            return best ?? body.transform;
        }

        // ---------- Ragdoll ----------

        /// Drops a person as a physics ragdoll, shoved along the shot. They stay where they fall. Hold is how long their
        /// muscles keep fighting it: nothing after a head shot, a second or so for somebody trying to stay up.
        public static void Ragdoll(Avatar body, Vector3 at, Vector3 dir, float force = 1, float hold = 0.55f, bool tips = false)
        {
            if (body == null || body.Limp) return;
            var rig = body.gameObject.GetComponent<Ragdoll>();
            if (rig == null) rig = body.gameObject.AddComponent<Ragdoll>();
            if (!rig.Build(body)) return;
            rig.Hold = hold; rig.Tip = tips ? new Vector3(dir.x, 0, dir.z).normalized : Vector3.zero;
            rig.Push(at, dir, force);
        }

        /// Puts a fallen person back on their animated feet (your crew getting up).
        public static void GetUp(Avatar body, bool moveRoot = true)
        {
            if (body == null) return;
            foreach (var p in body.GetComponents<BloodPool>()) Object.Destroy(p);   // the pool stays where it was
            var rig = body.GetComponent<Ragdoll>();
            if (rig != null) rig.Restore(moveRoot);
        }

        /// Marks a body to clear itself away after a while, or once you're far off.
        public static void Corpse(Avatar body)
        {
            if (body != null && body.GetComponent<Corpse>() == null) body.gameObject.AddComponent<Corpse>();
        }

        /// Takes the wounds off someone (you, after the clinic patches you up).
        public static void Clean(Avatar body)
        {
            if (body == null) return;
            foreach (var t in body.GetComponentsInChildren<Transform>()) if (t != null && t.name == "Wound") Object.Destroy(t.gameObject);
        }

        // ---------- Your screen ----------

        static Sprite splatSprite;
        static readonly List<Image> screen = new List<Image>();

        /// Blood flecks on the screen when you're hit. They fade on their own.
        public static void ScreenHit(RectTransform root, float amount)
        {
            if (root == null) return;
            if (splatSprite == null) splatSprite = MakeSplatSprite();
            int n = amount > 0.6f ? 2 : 1;
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Screen blood", typeof(RectTransform), typeof(Image), typeof(ScreenBlood));
                var rt = (RectTransform)go.transform;
                rt.SetParent(root, false);
                rt.SetAsFirstSibling();
                var img = go.GetComponent<Image>();
                img.sprite = splatSprite; img.raycastTarget = false;
                img.color = new Color(0.5f, 0.02f, 0.03f, 0.75f);
                // Mostly around the edges, where it won't hide the fight.
                float x = Random.value < 0.5f ? Random.Range(0.02f, 0.14f) : Random.Range(0.86f, 0.98f);
                float y = Random.Range(0.08f, 0.92f);
                rt.anchorMin = rt.anchorMax = new Vector2(x, y);
                float s = Random.Range(130f, 230f) * (0.7f + amount * 0.6f);
                rt.sizeDelta = new Vector2(s, s * Random.Range(0.8f, 1.2f));
                rt.localEulerAngles = new Vector3(0, 0, Random.Range(0f, 360f));
                screen.Add(img);
            }
            screen.RemoveAll(m => m == null);
            while (screen.Count > 6) { if (screen[0] != null) Object.Destroy(screen[0].gameObject); screen.RemoveAt(0); }
        }

        static Sprite MakeSplatSprite()
        {
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var rnd = new System.Random(99);
            var blobs = new List<Vector3> { new Vector3(64, 64, 30) };
            for (int i = 0; i < 14; i++)
            {
                float a = (float)rnd.NextDouble() * 6.28f, d = 26 + (float)rnd.NextDouble() * 34;
                blobs.Add(new Vector3(64 + Mathf.Cos(a) * d, 64 + Mathf.Sin(a) * d, 3 + (float)rnd.NextDouble() * 9));
            }
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float v = 0;
                    foreach (var b in blobs) { float dx = x - b.x, dy = y - b.y; v += b.z * b.z / (dx * dx + dy * dy + 1); }
                    float a = Mathf.Clamp01((v - 0.9f) * 2.2f);
                    float shade = Mathf.Lerp(0.75f, 1f, Mathf.Clamp01(v / 6));
                    px[y * S + x] = new Color(shade, shade, shade, a);
                }
            tex.SetPixels(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f));
        }
    }

    /// A stain spreading through the cloth for a few seconds.
    public class BloodSoak : MonoBehaviour
    {
        public float Wide = 0.2f;
        float age;

        void Start() => Spread();
        void Update() { age += Time.deltaTime; Spread(); if (age > 7) enabled = false; }

        void Spread()
        {
            float k = Mathf.Clamp01(age / 7), w = Wide * Mathf.Lerp(0.45f, 1, 1 - (1 - k) * (1 - k));
            var up = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            float s = Mathf.Max(1e-4f, Mathf.Abs(up.x));
            transform.localScale = new Vector3(w, w, 0.16f) / s;
        }
    }

    /// Fades a screen blood fleck out over a couple of seconds, with a slow drip down.
    public class ScreenBlood : MonoBehaviour
    {
        float age;
        Image img;
        void Awake() => img = GetComponent<Image>();
        void Update()
        {
            age += Time.unscaledDeltaTime;
            var c = img.color; c.a = Mathf.Lerp(0.75f, 0, Mathf.Clamp01((age - 0.8f) / 2.2f)); img.color = c;
            ((RectTransform)transform).anchoredPosition += new Vector2(0, -14 * Time.unscaledDeltaTime);
            if (age > 3.2f) Destroy(gameObject);
        }
    }

    /// A body that clears itself away after three minutes, or when you're far away.
    public class Corpse : MonoBehaviour
    {
        const int Most = 16;
        static readonly List<Corpse> all = new List<Corpse>();
        float age;
        void OnEnable() { all.RemoveAll(c => c == null); all.Add(this); if (all.Count > Most) Destroy(all[0].gameObject); }
        void OnDestroy() => all.Remove(this);
        /// Where the dead are lying near a spot.
        public static void Near(Vector3 p, float reach, List<Vector3> into) { into.Clear(); foreach (var c in all) if (c != null && (c.transform.position - p).sqrMagnitude < reach * reach) into.Add(c.transform.position); }
        public static Corpse Closest(Vector3 p, float reach)
        {
            Corpse best = null; float bd = reach * reach;
            foreach (var c in all)
            {
                if (c == null || c.age < 2.6f || !c.TryGetComponent<Avatar>(out var a) || !a.Limp) continue;
                if (c.middle == null) foreach (var t in c.GetComponentsInChildren<Transform>()) if (t.name == "Torso") { c.middle = t; break; }
                var o = (c.middle != null ? c.middle.position : c.transform.position) - p; o.y = 0;
                if (o.sqrMagnitude < bd) { bd = o.sqrMagnitude; best = c; }
            }
            return best;
        }
        Transform middle;
        /// Somebody's moving it: it isn't going anywhere for a while yet.
        public void Stay() => age = Mathf.Min(age, 60);
        public static void Clear(Vector3 p, float reach) { foreach (var c in all.ToArray()) if (c != null && (c.transform.position - p).sqrMagnitude < reach * reach) Destroy(c.gameObject); }
        void Update()
        {
            age += Time.deltaTime;
            bool far = Avatar.Player != null && (Avatar.Player.position - transform.position).sqrMagnitude > 120 * 120;
            if (age > 200 || (age > 8 && far)) Destroy(gameObject);
        }
    }

    /// A pool of blood creeping out from under a body, in lobes and fingers like it does on a street, dark and wet.
    /// One flat square each; the oldest one goes when there are too many.
    public class BloodPool : MonoBehaviour
    {
        public float Size = 1;
        const int Most = 12;
        static readonly List<GameObject> pools = new List<GameObject>();
        static Material pattern;
        static Mesh square;
        static readonly int Grow = Shader.PropertyToID("_Grow");
        float age, ground;
        Transform hips;
        GameObject pool;
        Material mine;

        void Start()
        {
            ground = transform.position.y < 0.05f ? SandFeet.Ground(transform.position) : transform.position.y;
            foreach (var t in GetComponentsInChildren<Transform>()) if (t.name == "Torso") { hips = t; break; }
            if (hips == null) foreach (var t in GetComponentsInChildren<Transform>()) if (t.name == "Hips") { hips = t; break; }
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age < 0.9f) return;          // wait until they've hit the ground
            if (pool == null)
            {
                if (mine != null || !Lay()) { enabled = false; return; }
            }
            float t = Mathf.Clamp01((age - 0.9f) / 14f);
            mine.SetFloat(Grow, Mathf.Lerp(0.05f, 0.94f, 1 - (1 - t) * (1 - t)));
            if (t >= 1) enabled = false;
        }

        bool Lay()
        {
            if (pattern == null)
            {
                var shader = Resources.Load<Shader>("PocketPet/BloodPool");
                if (shader == null) return false;
                pattern = new Material(shader) { name = "Blood pool" };
                pattern.SetTexture("_BaseMap", Resources.Load<Texture2D>("PocketPet/Tex/bloodpool"));
                square = new Mesh { name = "Blood pool square", vertices = new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(1, 0, 1), new Vector3(-1, 0, 1) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
                square.RecalculateNormals(); square.RecalculateBounds();
            }
            pools.RemoveAll(p => p == null);
            if (pools.Count >= Most) { Destroy(pools[0]); pools.RemoveAt(0); }
            var at = hips != null ? hips.position : transform.position;
            pool = new GameObject("Blood pool"); pools.Add(pool);
            pool.transform.SetPositionAndRotation(new Vector3(at.x, ground + 0.013f + pools.Count * 0.0006f, at.z), Quaternion.Euler(0, Random.Range(0f, 360f), 0));
            pool.transform.localScale = new Vector3(1.15f, 1, 0.95f) * Size;
            pool.AddComponent<MeshFilter>().sharedMesh = square;
            mine = new Material(pattern);
            var r = pool.AddComponent<MeshRenderer>(); r.sharedMaterial = mine; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            BloodMarks.Puddle(at, 0.62f * Size);
            Destroy(pool, 140);
            return true;
        }

        void OnDestroy() { if (mine != null) Destroy(mine, pool != null ? 140 : 0); }
    }

    /// A physics ragdoll for the character pack's skeleton (11 bodies, joints, a floor).
    public class Ragdoll : MonoBehaviour
    {
        readonly List<Rigidbody> bodies = new List<Rigidbody>();
        readonly List<Component> joints = new List<Component>();
        readonly List<Collider> colliders = new List<Collider>();
        readonly List<(Rigidbody a, Rigidbody b, float rest)> links = new List<(Rigidbody, Rigidbody, float)>();
        readonly List<(Rigidbody body, Rigidbody on, Quaternion pose, float grip)> muscles = new List<(Rigidbody, Rigidbody, Quaternion, float)>();
        readonly List<(Rigidbody arm, Transform tip)> arms = new List<(Rigidbody, Transform)>();
        /// Seconds until the body has gone slack.
        public float Hold = 0.55f;
        /// Which way they tip over if they end up sitting there with nothing behind them.
        public Vector3 Tip;
        Avatar avatar;
        GameObject floor;
        float since;
        bool settled;

        struct Part { public string bone, child; public float radius, mass; public int shape; }   // shape 0 capsule, 1 sphere, 2 box
        static readonly Part[] Parts =
        {
            new Part { bone = "Hips", child = "Abdomen", radius = 0.14f, mass = 12, shape = 2 },
            new Part { bone = "Torso", child = "Neck", radius = 0.15f, mass = 16, shape = 2 },
            new Part { bone = "Head", child = "Head_end", radius = 0.12f, mass = 5, shape = 1 },
            new Part { bone = "UpperArm.L", child = "LowerArm.L", radius = 0.05f, mass = 2.5f },
            new Part { bone = "UpperArm.R", child = "LowerArm.R", radius = 0.05f, mass = 2.5f },
            new Part { bone = "LowerArm.L", child = "Fist.L", radius = 0.045f, mass = 2 },
            new Part { bone = "LowerArm.R", child = "Fist.R", radius = 0.045f, mass = 2 },
            new Part { bone = "UpperLeg.L", child = "LowerLeg.L", radius = 0.075f, mass = 8 },
            new Part { bone = "UpperLeg.R", child = "LowerLeg.R", radius = 0.075f, mass = 8 },
            new Part { bone = "LowerLeg.L", child = "Foot.L", radius = 0.06f, mass = 5 },
            new Part { bone = "LowerLeg.R", child = "Foot.R", radius = 0.06f, mass = 5 },
        };

        public bool Build(Avatar a)
        {
            avatar = a;
            var map = new Dictionary<string, Transform>();
            foreach (var t in a.GetComponentsInChildren<Transform>()) if (!map.ContainsKey(t.name)) map[t.name] = t;
            if (!map.ContainsKey("Hips") || !map.ContainsKey("Torso") || !map.ContainsKey("Head")) return false;
            if (a.TryGetComponent<WoundPose>(out var pose)) pose.Keep();
            a.SetLimp(true);
            // Hats and caps sit on the root; move them onto the head so they fall with it.
            var headBone = map["Head"];
            var hats = new List<Transform>();
            foreach (Transform c in a.transform) if (c != a.Body && c.localPosition.y > 1.4f) hats.Add(c);
            foreach (var h in hats) h.SetParent(headBone, true);
            bodies.Clear(); joints.Clear(); colliders.Clear(); links.Clear(); muscles.Clear(); arms.Clear();
            var byBone = new Dictionary<Transform, Rigidbody>();
            foreach (var p in Parts)
            {
                if (!map.TryGetValue(p.bone, out var bone)) continue;
                map.TryGetValue(p.child, out var child);
                float s = Mathf.Max(1e-4f, Mathf.Abs(bone.lossyScale.x));
                Vector3 tip = child != null ? bone.InverseTransformPoint(child.position) : Vector3.up * (0.25f / s);
                float len = tip.magnitude, rad = p.radius / s;
                Collider col;
                if (p.shape == 1)
                {
                    var sc = bone.gameObject.AddComponent<SphereCollider>();
                    sc.radius = rad; sc.center = tip * 0.4f; col = sc;
                }
                else if (p.shape == 2)
                {
                    var bc = bone.gameObject.AddComponent<BoxCollider>();
                    var ax = Axis(tip);
                    var size = Vector3.one * rad * 2; size[ax] = Mathf.Max(len, rad);
                    size[(ax + 1) % 3] *= 1.4f;          // shoulders and hips are wider than deep
                    bc.size = size; bc.center = tip * 0.5f; col = bc;
                }
                else
                {
                    var cc = bone.gameObject.AddComponent<CapsuleCollider>();
                    int ax = Axis(tip);
                    cc.direction = ax; cc.radius = rad; cc.height = len + rad; cc.center = tip * 0.5f; col = cc;
                }
                bone.gameObject.layer = 2;   // Ignore Raycast: taps go straight through bodies
                var rb = bone.gameObject.AddComponent<Rigidbody>();
                rb.mass = p.mass; rb.linearDamping = 0.08f; rb.angularDamping = 0.9f;
                rb.interpolation = RigidbodyInterpolation.None;   // interpolated nested bodies can drift apart
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                rb.maxDepenetrationVelocity = 2.5f;
                rb.maxLinearVelocity = 9; rb.maxAngularVelocity = 18;
                rb.solverIterations = 12;
                colliders.Add(col); bodies.Add(rb);
                byBone[bone] = rb;
            }
            // Limbs don't bump into their own body (overlapping shapes would make it jitter).
            for (int i = 0; i < colliders.Count; i++)
                for (int k = i + 1; k < colliders.Count; k++) Physics.IgnoreCollision(colliders[i], colliders[k]);
            // Joints to the nearest ancestor that has a body.
            foreach (var kv in byBone)
            {
                var bone = kv.Key;
                Rigidbody parent = null;
                for (var t = bone.parent; t != null && t != a.transform; t = t.parent)
                    if (byBone.TryGetValue(t, out parent)) break;
                // The legs hang from the body's root and not from the hips. Without this they had no joint at all, and came away.
                if (parent == null && bone.name.StartsWith("UpperLeg")) byBone.TryGetValue(map["Hips"], out parent);
                if (parent == null) continue;
                var j = bone.gameObject.AddComponent<CharacterJoint>();
                j.connectedBody = parent;
                links.Add((kv.Value, parent, (kv.Value.position - parent.position).magnitude));
                bool leg = bone.name.Contains("Leg"), arm = bone.name.Contains("Arm");
                muscles.Add((kv.Value, parent, Quaternion.Inverse(parent.transform.rotation) * bone.rotation, leg ? 0.35f : arm ? 0.45f : 1));
                if (arm && bone.childCount > 0) arms.Add((kv.Value, bone.GetChild(0)));
                j.enableProjection = true;
                j.projectionDistance = 0.02f; j.projectionAngle = 8;
                j.enablePreprocessing = false;
                bool limb = bone.name.StartsWith("Lower");
                bool head = bone.name == "Head";
                var tip = bone.childCount > 0 ? bone.GetChild(0).localPosition : Vector3.up;
                j.axis = Vector3.right; j.swingAxis = Vector3.forward;
                if (tip.sqrMagnitude > 1e-6f)
                {
                    int ax = Axis(tip);
                    j.axis = ax == 0 ? Vector3.up : Vector3.right;
                    j.swingAxis = ax == 2 ? Vector3.up : Vector3.forward;
                }
                j.lowTwistLimit = new SoftJointLimit { limit = limb ? -70 : head ? -35 : -25 };
                j.highTwistLimit = new SoftJointLimit { limit = limb ? 5 : head ? 35 : 25 };
                j.swing1Limit = new SoftJointLimit { limit = limb ? 12 : head ? 30 : bone.name.StartsWith("UpperArm") ? 75 : 45 };
                j.swing2Limit = new SoftJointLimit { limit = limb ? 12 : head ? 25 : 30 };
                joints.Add(j);
            }
            Ground(transform.position);
            since = 0; settled = false; enabled = true;
            // Keep whatever speed they had (running, diving) so the fall carries on naturally.
            return bodies.Count > 0;
        }

        static int Axis(Vector3 v) { var a = new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); return a.x > a.y && a.x > a.z ? 0 : a.y > a.z ? 1 : 2; }

        public void Push(Vector3 at, Vector3 dir, float force)
        {
            if (bodies.Count == 0) return;
            dir.y = Mathf.Clamp(dir.y, -0.2f, 0.25f);
            dir = dir.normalized;
            Rigidbody best = bodies[0]; float bd = 1e9f;
            foreach (var rb in bodies) { float d = (rb.worldCenterOfMass - at).sqrMagnitude; if (d < bd) { bd = d; best = rb; } }
            // Speeds, not impulses, so a light arm isn't flung off a heavy body.
            float push = Mathf.Clamp(1.1f * force, 0.8f, 2.6f);
            foreach (var rb in bodies) rb.linearVelocity += dir * push;
            best.linearVelocity += dir * Mathf.Min(1.5f, 0.7f * force);
            // The knees go and the upper body twists away from the hit.
            foreach (var rb in bodies) if (rb.name.StartsWith("Lower") && rb.name.Contains("Leg")) rb.linearVelocity -= dir * 1.2f;
            foreach (var rb in bodies) if (rb.name == "Torso") rb.angularVelocity += Random.insideUnitSphere * 2.5f;
        }

        void FixedUpdate()
        {
            if (settled || bodies.Count == 0) return;
            since += Time.fixedDeltaTime;
            Fight();
            if (Tip != Vector3.zero && since > 0.45f) TipOver();
            float v = 0;
            foreach (var rb in bodies) if (rb != null) v = Mathf.Max(v, rb.linearVelocity.sqrMagnitude);
            // Safety net: if a limb ever pulls loose from the body, fall back to the death clip.
            foreach (var l in links)
                if (l.a != null && l.b != null && (l.a.position - l.b.position).magnitude > l.rest * 1.5f + 0.12f) { Abort(); return; }
            // Once they've come to rest, lock the pose so a street full of bodies costs nothing.
            if ((since > 2.5f && v < 0.02f) || since > 7)
            {
                settled = true;
                foreach (var rb in bodies) if (rb != null) { rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None; }
                if (floor != null) Destroy(floor);
            }
        }

        /// A car did this: the whole body flies, and slides until the street stops it. by: that car, which they've already left.
        public void Throw(Vector3 v, Vector3 by)
        {
            if (bodies.Count == 0) return; Hold = 0; Physics.SyncTransforms(); Ground(transform.position, 9, by, new Vector3(v.x, 0, v.z));
            foreach (var rb in bodies) { rb.maxLinearVelocity = 11; rb.linearVelocity = v * Random.Range(0.92f, 1.08f); }
            var roll = Vector3.Cross(Vector3.up, v).normalized; foreach (var rb in bodies) if (rb.name == "Hips" || rb.name == "Torso") rb.angularVelocity += roll * Mathf.Min(7, v.magnitude * 0.8f) + Random.insideUnitSphere * 2;
            since = 0; settled = false;
        }

        void Ground(Vector3 at, float reach = 3.2f, Vector3 not = default, Vector3 way = default)
        {
            if (floor != null) Destroy(floor);
            // An invisible floor right where they stand, so they land on the street or floor.
            floor = new GameObject("Ragdoll floor") { layer = 2 };
            floor.transform.SetParent(transform, false);
            floor.transform.position = at + Vector3.down * 0.1f;
            // Thrown along a hill, the floor goes down with it.
            if (way.sqrMagnitude > 1 && Abroad.Here != null) { var q = at + way.normalized * 4; var along = way.normalized * 4 + Vector3.up * Mathf.Clamp(Abroad.Level(q.x, q.z, at.y + 1) - Abroad.Level(at.x, at.z, at.y + 1), -1.2f, 1.2f); floor.transform.rotation = Quaternion.FromToRotation(way.normalized, along.normalized); floor.transform.position = at - floor.transform.up * 0.1f; }
            else floor.transform.rotation = Quaternion.identity;
            var fc = floor.AddComponent<BoxCollider>();
            fc.size = new Vector3(reach > 4 ? 30 : 10, 0.2f, reach > 4 ? 30 : 10);
            // Walls and cars close by, so they slump over a hood or slide down a shop front instead of falling through it.
            FightMap.Solids(at, reach, (center, size, turn) =>
            {
                if (not != default && new Vector2(center.x - not.x, center.z - not.z).sqrMagnitude < 2.5f * 2.5f) return;
                var side = new GameObject("Solid") { layer = 2 };
                side.transform.SetPositionAndRotation(center, turn); side.transform.SetParent(floor.transform, true);
                side.AddComponent<BoxCollider>().size = size;
            });
        }

        /// Somebody had hold of them and let go: they slump to the ground from however they're lying now.
        public void Loose(Vector3 at, Vector3 tip)
        {
            if (bodies.Count == 0) return;
            Physics.SyncTransforms(); Ground(at); Hold = 0; Tip = tip; since = 0; settled = false; enabled = true;
            foreach (var rb in bodies) if (rb != null) { rb.isKinematic = false; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        }

        /// Lying still from here on, wherever they've got to.
        public void Rest()
        {
            settled = true;
            foreach (var rb in bodies) if (rb != null) { rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None; }
            if (floor != null) Destroy(floor);
        }

        /// A dead body doesn't balance on its backside: the upper half goes on over.
        void TipOver()
        {
            Rigidbody hips = null, chest = null, head = null;
            foreach (var rb in bodies) if (rb != null) { if (rb.name == "Hips") hips = rb; else if (rb.name == "Torso") chest = rb; else if (rb.name == "Head") head = rb; }
            if (hips == null || chest == null || head == null) return;
            var up = head.worldCenterOfMass - hips.worldCenterOfMass; float tall = up.y / Mathf.Max(0.05f, up.magnitude);
            if (tall < 0.3f) return;
            up.y = 0; var way = up.magnitude > 0.12f ? up.normalized : Tip; float v = 7 * tall * Time.fixedDeltaTime;
            chest.linearVelocity += way * v; head.linearVelocity += way * v * 1.5f; hips.linearVelocity -= way * v * 0.4f;
        }

        /// The last of their strength: every limb is pulled back toward how it was, weaker and weaker, and the hands go
        /// out toward the ground coming up at them.
        void Fight()
        {
            float left = Hold > 0.01f ? 1 - since / Hold : 0;
            if (left <= 0) return;
            foreach (var m in muscles)
            {
                if (m.body == null || m.on == null) continue;
                var off = m.on.rotation * m.pose * Quaternion.Inverse(m.body.rotation);
                off.ToAngleAxis(out float deg, out var axis);
                if (deg > 180) deg -= 360;
                if (float.IsInfinity(axis.x) || Mathf.Abs(deg) < 0.5f) continue;
                var want = m.on.angularVelocity + axis * Mathf.Clamp(deg * Mathf.Deg2Rad * 9, -9, 9);
                m.body.angularVelocity = Vector3.Lerp(m.body.angularVelocity, want, 0.45f * left * m.grip);
            }
            if (since < 0.12f || Hold < 0.3f) return;
            foreach (var a in arms)
            {
                if (a.arm == null || a.tip == null) continue;
                var go = a.arm.linearVelocity; go.y = Mathf.Min(go.y, 0);
                if (go.y > -0.5f) continue;                       // not falling (any more)
                var along = (a.tip.position - a.arm.position).normalized; var want = (new Vector3(go.x, 0, go.z).normalized * 0.7f + Vector3.down).normalized;
                a.arm.angularVelocity = Vector3.Lerp(a.arm.angularVelocity, Vector3.Cross(along, want) * 11, 0.5f * left);
            }
        }

        /// Physics went wrong: drop the ragdoll and play the death fall instead.
        void Abort()
        {
            Restore(true, false);
            if (avatar != null) avatar.Play("death", true);
        }

        /// Takes the physics off and lets the clips have the skeleton again, standing
        /// up where the hips ended up.
        public void Restore(bool moveRoot = true, bool stand = true)
        {
            settled = true;
            Transform hips = null;
            foreach (var rb in bodies) if (rb != null && rb.name == "Hips") hips = rb.transform;
            var at = hips != null ? hips.position : transform.position;
            // Joints first, then bodies, then shapes: Unity won't remove a body a joint still needs.
            foreach (var c in joints) if (c != null) DestroyImmediate(c);
            foreach (var rb in bodies) if (rb != null) DestroyImmediate(rb);
            foreach (var c in colliders) if (c != null) DestroyImmediate(c);
            joints.Clear(); bodies.Clear(); colliders.Clear(); muscles.Clear(); arms.Clear();
            if (floor != null) Destroy(floor);
            if (moveRoot) { var p = transform.position; p.x = at.x; p.z = at.z; transform.position = p; }
            if (avatar != null)
            {
                avatar.SetLimp(false);
                if (avatar.TryGetComponent<WoundPose>(out var pose)) { WoundPose.Off(avatar); pose.Stand(); }
                if (stand) avatar.Play("standup", true);
            }
            enabled = false;
        }
    }
}
