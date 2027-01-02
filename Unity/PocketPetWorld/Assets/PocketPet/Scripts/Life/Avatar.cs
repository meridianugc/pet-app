using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PocketPet
{
    /// A rigged, animated person from the character pack: loads the model, dresses it in
    /// chosen colors and blends its clips (idle, walk, run, sit, pick up, cheer...).
    public partial class Avatar : MonoBehaviour
    {
        public Transform Body { get; private set; }
        public Transform Hand { get; private set; }
        public float Height = 1.75f;
        public string Model = "";
        /// Shown on your partner's phone in co-op (buyers, cops, rivals around you).
        public bool Mirror;
        public int Skin, Hair, Top, Bottom, Under = -1, Socks = -1, Shoes = -1;
        public static readonly List<Avatar> Live = new List<Avatar>();
        void OnEnable() { if (!Live.Contains(this)) Live.Add(this); }
        void OnDisable() { Live.Remove(this); }
        public bool Female => Model.Contains("Female");
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        readonly Dictionary<string, int> slots = new Dictionary<string, int>();
        readonly List<AnimationClipPlayable> playables = new List<AnimationClipPlayable>();
        string current = "";
        bool loopOnce;

        public static readonly string[] Clips = { "idle", "walk", "run", "sitdown", "standup", "pickup", "victory", "punch", "walk_carry", "defeat", "jump", "death", "recievehit", "shoot_onehanded", "roll" };

        public static readonly string[] SkinTones = { "#F7D7BC", "#EBC09A", "#CF9A6E", "#A8714B", "#7A4E33", "#5A3826" };
        public static readonly string[] HairColors = { "#1F1A17", "#4A2F1F", "#8A5A2E", "#D9B472", "#B54A2C", "#9C9C9C", "#E8E1D5", "#3D3F7A" };
        public static readonly string[] TopColors = { "#E8E4DC", "#2F3542", "#4F7CC7", "#D9534F", "#5BAA6E", "#F2C14E", "#8E6CDE", "#F28AB2", "#3FA8A0", "#C98F5E", "#1E5F74", "#B5B9C2" };
        public static readonly string[] BottomColors = { "#2D3A52", "#3B3B3F", "#6B5B4B", "#4E6E9E", "#C9B79C", "#7A2E3A", "#2F4F3A", "#E8E4DC" };
        /// Uniform colors, picked with indexes of 100 and up so the creator's swatches stay as they are:
        /// 100 olive drab, 101 desert tan, 102 navy blue, 103 dress green, 104 drill sergeant khaki.
        public static readonly string[] Uniforms = { "#56663F", "#B49A6C", "#22304A", "#3E4A33", "#8A7A55", "#D6D9D4", "#1C1E22", "#C9D42E", "#4A1620", "#8CA6C2", "#D0601E", "#85724E", "#525739", "#55585C" };   // ...105 winter white, 106 SWAT black, 107 the airport crew's vest, 108 a council robe, 109 the mail, 110 prison orange, 111 to 113 printed camouflage: desert, woodland, city
        /// A top in any color at all: uniforms in your airline's.
        public static int Dyed(string hex) => Any + (System.Convert.ToInt32(hex.Substring(1, 6), 16)); const int Any = 1 << 25;
        static string TopHex(int i) => i >= Any ? "#" + (i - Any).ToString("X6") : i >= 100 ? Uniforms[(i - 100) % Uniforms.Length] : TopColors[Mathf.Abs(i) % TopColors.Length];
        static string BottomHex(int i) => i >= 100 ? Uniforms[(i - 100) % Uniforms.Length] : BottomColors[Mathf.Abs(i) % BottomColors.Length];

        public static readonly (string model, string label)[] Bodies =
        {
            ("Casual2_Female", "Casual"), ("Casual2_Male", "Casual"), ("Casual3_Female", "Sporty"), ("Casual3_Male", "Sporty"),
            ("Casual_Male", "Laid-back"), ("Suit_Female", "Sharp"), ("Suit_Male", "Sharp"), ("OldClassy_Female", "Classic"),
            ("Worker_Female", "Handy"), ("Casual_Bald", "Bold"), ("Chef_Female", "Foodie"), ("Doctor_Female_Young", "Smart"),
        };

        public static Avatar Spawn(Transform parent, string model, int skin, int hair, int top, int bottom, string name = "Person", int under = -1, int socks = -1, int shoes = -1)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<Avatar>();
            a.Rebuild(model, skin, hair, top, bottom, under, socks, shoes);
            return a;
        }

        /// Bodies rooms ask for that were never made: who comes instead (or a plain pill would stand there).
        static readonly Dictionary<string, string> NoBody = new Dictionary<string, string> { ["Worker_Male"] = "Casual_Male", ["OldClassy_Male"] = "Suit_Male", ["Casual_Female"] = "Casual2_Female" };

        public void Rebuild(string model, int skin, int hair, int top, int bottom, int under = -1, int socks = -1, int shoes = -1)
        {
            if (graph.IsValid()) graph.Destroy();
            slots.Clear(); playables.Clear(); goal.Clear(); shown.Clear(); skins = null; act = null; own = null; Wake(); current = "";
            if (NoBody.TryGetValue(model, out var other)) model = other;
            Model = model; Skin = skin; Hair = hair; Top = top; Bottom = bottom; Under = under; Socks = socks; Shoes = shoes;
            if (Body != null) Destroy(Body.gameObject);
            Body = new GameObject("Body").transform;
            Body.SetParent(transform, false);
            var prefab = Resources.Load<GameObject>("Packs/People/" + model);
            if (prefab == null)
            {
                Shapes.Pill(Body, new Vector3(0, 0.9f, 0), new Vector3(0.45f, 0.9f, 0.45f), Shapes.Mat(Shapes.Hex(TopHex(top))), "Stand-in");
                Hand = Body;
                return;
            }
            var m = Instantiate(prefab, Body);
            m.name = model;
            Real = IsReal(m);
            // The real-proportion people stand in a T-pose as wide as they are tall, so fit them by height.
            if (Real) Catalog.Fit(Body, m.transform, new Vector3(4f, RealHeight, 4f), true);
            else Catalog.Fit(Body, m.transform, new Vector3(1.2f, Height, 1.2f), true);
            if (Real) { DressReal(m, model, skin, hair, top, bottom, under, socks, shoes); ShowInk(m); }
            else Dress(m, skin, hair, top, bottom, under, socks, shoes);
            Hand = FindHand(m.transform) ?? Body;
            figure = m.transform; figureAt = figure.localPosition;
            FindFace(m);
            SetUpAnimation(m, model);
        }

        /// True for the real-proportion people (MakeHuman bodies, Blender-built clothes and hair).
        public bool Real { get; private set; }
        /// How tall the real-proportion people stand, in meters.
        public static float RealHeight = 1.72f;

        static bool IsReal(GameObject m)
        {
            foreach (var r in m.GetComponentsInChildren<Renderer>())
                foreach (var mat in r.sharedMaterials)
                    if (mat != null && mat.name.StartsWith("Eyes")) return true;
            return false;
        }

        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        static Texture2D Tex(string name)
        {
            if (!texCache.TryGetValue(name, out var t)) { t = Resources.Load<Texture2D>("Packs/People/Tex/" + name); texCache[name] = t; }
            return t;
        }
        static readonly Dictionary<string, Material> realMats = new Dictionary<string, Material>();

        /// One surface of a person (Shaders/Person.shader): a photo of skin, cloth or hair, tinted by a color.
        static Material RealMat(string kind, string tex, Color tint, float gain, float smooth, float bump = 1, float fineTile = 0, float fine = 0)
        {
            string key = kind + tex + ColorUtility.ToHtmlStringRGB(tint) + smooth.ToString("0.00");
            if (realMats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Resources.Load<Material>("PocketPet/Person" + kind)) { name = "Real " + tex };
            var t = Tex(tex); if (t != null) m.SetTexture("_BaseMap", t);
            if (bump > 0) { var n = Tex(tex + "_n"); if (n != null) m.SetTexture("_BumpMap", n); }
            m.SetColor("_BaseColor", tint); m.SetFloat("_Gain", gain); m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Bump", bump); m.SetFloat("_FineTile", fineTile); m.SetFloat("_FineBump", fine);
            realMats[key] = m;
            return m;
        }

        static readonly string[] EyeColors = { "eye_brown", "eye_brownlight", "eye_blue", "eye_green", "eye_grey" };

        /// Dresses a real-proportion person: every material is named for what it is (Skin, Eyes, Lashes,
        /// HairCards_hair_long01, Top_male_casualsuit01, Under_..., Pants_..., Shoes_shoes05), and gets its
        /// pictures plus the color picked for it.
        public static void DressReal(GameObject model, string modelName, int skin, int hair, int top, int bottom, int under = -1, int socks = -1, int shoes = -1)
        {
            int tone = Mathf.Abs(skin) % SkinTones.Length;
            Color skinC = Shapes.Hex(SkinTones[tone]);
            Color hairC = Shapes.Hex(HairColors[Mathf.Abs(hair) % HairColors.Length]);
            Color topC = Shapes.Hex(TopHex(top));
            Color underC = under >= 0 ? Shapes.Hex(TopHex(under)) : Shapes.Hex("#F2F0EA");
            Color pantsC = Shapes.Hex(BottomHex(bottom));
            Color shoeC = Shapes.Hex(shoes >= 0 ? ShoeColors[shoes % ShoeColors.Length] : ShoeColors[(Mathf.Abs(top) + Mathf.Abs(bottom)) % 3]);
            // Dark skin comes from its own photos, not a tinted light one. Darker eyes go with it.
            string face = "skin_" + (modelName.StartsWith("Old") ? "old" : modelName.Contains("Female") ? "female" : "male") + (tone >= 3 ? "_dark" : "");
            string iris = EyeColors[tone >= 3 ? 0 : (tone * 7 + Mathf.Abs(hair) * 3 + Mathf.Abs(top)) % EyeColors.Length];
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name.Replace(" (Instance)", "");
                    int cut = n.IndexOf('_');
                    string zone = cut > 0 ? n.Substring(0, cut) : n;
                    string tex = cut > 0 ? n.Substring(cut + 1) : "";
                    int dot = tex.IndexOf('.'); if (dot >= 0) tex = tex.Substring(0, dot);
                    switch (zone)
                    {
                        case "Skin": mats[i] = RealMat("Skin", face, skinC, skin >= 3 ? 1.45f : 1.12f, 0.42f, 1, 60, 0.5f); if (top >= 111 && top <= 113) mats[i] = GearMat(mats[i], top, topC); break;
                        case "Eyes": mats[i] = RealMat("Eye", iris, Color.white, 1, 0.93f, 0); break;
                        case "Teeth": mats[i] = RealMat("Eye", "teeth", Color.white, 0.8f, 0.7f, 0); break;
                        case "Lashes": mats[i] = RealMat("Lash", "lashes", Color.Lerp(hairC, Color.black, 0.65f), 1.2f, 0.1f, 0); break;
                        case "HairCards": mats[i] = RealMat("Hair", tex, Color.Lerp(hairC, Color.white, 0.04f), 2f, 0.3f, 0); break;
                        case "Top": mats[i] = UniformMat(tex, top, topC, 0.16f, 42, 0.8f); break;
                        case "Under": mats[i] = RealMat("Cloth", tex, underC, 1.35f, 0.2f, 1, 42, 0.5f); break;
                        case "Pants": mats[i] = Behind(modelName, UniformMat(tex, bottom, pantsC, 0.15f, 36, 1), bottom); break;
                        case "Shoes": mats[i] = RealMat("Cloth", tex, shoeC, 1.7f, tex == "shoes05" ? 0.3f : 0.55f, 1, 20, 0.3f); break;
                    }
                }
                r.sharedMaterials = mats;
                if (r is SkinnedMeshRenderer s) FromBody(s);
            }
            Levels(model);
        }

        /// What the importer hung people on before FromBody, for the test report.
        public static string HungOn = "";

        /// Hangs a person on the Body bone, in the middle of the hips, whatever the importer picked: the shader measures from there.
        static void FromBody(SkinnedMeshRenderer s)
        {
            if (s.rootBone != null && s.rootBone.name == "Body") { HungOn = "Body"; return; }
            Transform body = null; foreach (var b in s.bones) if (b != null && b.name == "Hips") { body = b.parent; break; }
            if (body == null || body.name != "Body") { HungOn = "no Body"; return; }
            var was = s.rootBone != null ? s.rootBone : s.transform; HungOn = was.name; var box = s.localBounds; var inBody = new Bounds(body.InverseTransformPoint(was.TransformPoint(box.center)), Vector3.zero);
            for (int i = 0; i < 8; i++) inBody.Encapsulate(body.InverseTransformPoint(was.TransformPoint(box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)))));
            s.rootBone = body; s.localBounds = inBody;
        }

        /// Trousers drawn a little behind the top over them (Person.shader), or they show through its hem when the body bends.
        /// Not the overalls, whose shirt is tucked in, nor the old lady's suit, which has skin right under its trousers.
        static Material Behind(string modelName, Material cloth, int pick)
        {
            if (modelName.StartsWith("Worker") || modelName.StartsWith("Old")) return cloth;
            string key = "behind" + pick + cloth.name + cloth.GetColor("_BaseColor"); if (realMats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(cloth) { name = cloth.name }; m.SetFloat("_Behind", 0.04f); return realMats[key] = m;
        }

        static readonly string[][] Camos = { new[] { "#A08C66", "#5C4C32", "#463A25" }, new[] { "#746D49", "#363A24", "#25241A" }, new[] { "#767A7D", "#36393D", "#222427" } };

        /// A uniform's top or trousers: a photo of cloth in its color, printed with camouflage for 111 to 113.
        static Material UniformMat(string tex, int pick, Color tint, float smooth, float fineTile, float fine)
        {
            var m = RealMat("Cloth", tex, tint, 1.6f, smooth, 1, fineTile, fine);
            if (pick < 111 || pick > 113 || m.GetFloat("_CamoTile") > 0) return m;
            var c = Camos[pick - 111]; m.SetTexture("_Camo", Tex("camo")); m.SetFloat("_CamoTile", 2);
            m.SetColor("_Camo1", Shapes.Hex(c[0])); m.SetColor("_Camo2", Shapes.Hex(c[1])); m.SetColor("_Camo3", Shapes.Hex(c[2]));
            return m;
        }

        /// Gloves, and sleeves in the uniform's print down to them, on arms the shirt leaves bare.
        static Material GearMat(Material skin, int pick, Color tint)
        {
            string key = "gear" + pick + skin.name + skin.GetColor("_BaseColor");
            if (realMats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(skin) { name = skin.name };
            var c = Camos[pick - 111]; m.SetTexture("_Camo", Tex("camo")); m.SetFloat("_Gear", pick); m.SetColor("_Sleeve", tint);
            m.SetColor("_Camo1", Shapes.Hex(c[0])); m.SetColor("_Camo2", Shapes.Hex(c[1])); m.SetColor("_Camo3", Shapes.Hex(c[2]));
            return realMats[key] = m;
        }

        /// Tattoos on the forearm, the back of the hand and the neck: 0 for bare skin, or a design (1-8) from the
        /// flash sheet at Iron & Ink. Takes effect at the next Rebuild.
        public int[] Ink;
        public static Texture2D FlashSheet => flashSheet != null ? flashSheet : flashSheet = Resources.Load<Texture2D>("PocketPet/flash");
        static Texture2D flashSheet;

        void ShowInk(GameObject model)
        {
            if (Ink == null || Ink.Length < 3 || Ink[0] + Ink[1] + Ink[2] == 0) return;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials; bool any = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].name.StartsWith("Real skin_")) continue;
                    string key = "ink" + Ink[0] + "," + Ink[1] + "," + Ink[2] + mats[i].name + mats[i].GetColor("_BaseColor") + mats[i].GetFloat("_Gear");
                    if (!realMats.TryGetValue(key, out var m) || m == null)
                    {
                        m = new Material(mats[i]) { name = mats[i].name };
                        m.SetTexture("_Ink", FlashSheet); m.SetVector("_InkPick", new Vector4(Ink[0], Ink[1], Ink[2], 0));
                        realMats[key] = m;
                    }
                    mats[i] = m; any = true;
                }
                if (any) r.sharedMaterials = mats;
            }
        }

        /// Full detail face to face, a third of it across the street, a tenth down the block (Person_LOD0-2).
        static void Levels(GameObject model)
        {
            var group = model.GetComponentInChildren<LODGroup>();
            if (group == null) group = model.AddComponent<LODGroup>();
            var lods = new List<LOD>(); float[] until = { 0.30f, 0.085f, 0.006f };
            for (int i = 0; i < until.Length; i++)
                foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                    if (r.name.EndsWith("_LOD" + i)) { lods.Add(new LOD(until[i], new Renderer[] { r })); break; }
            if (lods.Count == until.Length) { group.SetLODs(lods.ToArray()); group.RecalculateBounds(); }
        }

        // ---------- Faces: blinking, talking, a smile for the player ----------

        SkinnedMeshRenderer faceSkin;
        int blinkAt = -1, talkAt = -1, smileAt = -1, gripLAt = -1, gripRAt = -1, fistLAt = -1, fistRAt = -1;
        float blinkClock, blinkT = 1, mouth, smile;
        /// Heavy eyelids, a grin and an open mouth, 0..1, on top of the face's own life (drink, weed, smoking).
        [System.NonSerialized] public float Lids, Grin, Gape;
        /// No glancing about: somebody else has the head.
        [System.NonSerialized] public bool Still;
        Gesture hands;

        void FindFace(GameObject model)
        {
            rest.Clear(); faceSkin = null; blinkAt = talkAt = smileAt = gripLAt = gripRAt = fistLAt = fistRAt = -1; hands = null;
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = r.sharedMesh; if (mesh == null || mesh.blendShapeCount == 0) continue;
                faceSkin = r;
                for (int i = 0; i < mesh.blendShapeCount; i++)
                {
                    string n = mesh.GetBlendShapeName(i);
                    if (n.EndsWith("Blink")) blinkAt = i; else if (n.EndsWith("Talk")) talkAt = i; else if (n.EndsWith("Smile")) smileAt = i; else if (n.EndsWith("GripL")) gripLAt = i; else if (n.EndsWith("GripR")) gripRAt = i; else if (n.EndsWith("FistL")) fistLAt = i; else if (n.EndsWith("FistR")) fistRAt = i;
                }
                break;
            }
            blinkClock = UnityEngine.Random.Range(0.3f, 4f);
        }

        /// Fingers closed round something: 0 open, 1 shut. Side 0 is the left hand.
        public void Grip(int side, float shut)
        {
            int i = side == 0 ? gripLAt : gripRAt, f = side == 0 ? fistLAt : fistRAt; if (faceSkin == null) return;
            if (i >= 0) faceSkin.SetBlendShapeWeight(i, Mathf.Clamp01(shut) * 100); if (f >= 0) faceSkin.SetBlendShapeWeight(f, 0);
        }

        /// Shuts a hand on nothing, the thumb over the fingers: a fist, tighter than a hand round a handle.
        public void Fist(int side, float shut)
        {
            int i = side == 0 ? gripLAt : gripRAt, f = side == 0 ? fistLAt : fistRAt; if (faceSkin == null) return; if (f < 0) { Grip(side, shut); return; }
            faceSkin.SetBlendShapeWeight(f, Mathf.Clamp01(shut) * 100); if (i >= 0) faceSkin.SetBlendShapeWeight(i, 0);
        }

        /// Turns a hand so the palm and the fingers point where they're told (1 all the way, 0 leave it to the clip).
        public void TurnHand(Transform hand, Vector3 palm, Vector3 fingers, float k)
        {
            if (hand == null || faceSkin == null || k <= 0) return;
            if (!rest.TryGetValue(hand, out var r))
            {
                // Which way they point in the hand's own space, from the pose the body was made in: arms straight out, palms down.
                r = Quaternion.identity; var bones = faceSkin.bones; var binds = faceSkin.sharedMesh.bindposes; int at = System.Array.IndexOf(bones, hand), arm = System.Array.IndexOf(bones, hand.parent), top = -1, low = -1;
                for (int i = 0; i < bones.Length; i++) if (bones[i] != null) { if (bones[i].name == "Head") top = i; else if (bones[i].name == "Hips") low = i; }
                if (at >= 0 && arm >= 0 && top >= 0 && low >= 0)
                {
                    Vector3 P(int i) => binds[i].inverse.MultiplyPoint3x4(Vector3.zero);
                    var out_ = binds[at].MultiplyVector(P(at) - P(arm)).normalized; var down = binds[at].MultiplyVector((P(low) - P(top)) * PalmDown).normalized;
                    r = Quaternion.Inverse(Quaternion.LookRotation(out_, down));
                }
                rest[hand] = r;
            }
            if (r == Quaternion.identity || fingers.sqrMagnitude < 1e-5f) return;
            hand.rotation = Quaternion.Slerp(hand.rotation, Quaternion.LookRotation(fingers, palm) * r, k);
        }
        readonly Dictionary<Transform, Quaternion> rest = new Dictionary<Transform, Quaternion>();

        /// Which way the face is turned right now: forward is out through the nose, up is the crown. From the pose the body was made in.
        public Quaternion FaceTurn(Transform top)
        {
            if (top == null || faceSkin == null) return transform.rotation;
            if (!rest.TryGetValue(top, out var r))
            {
                r = Quaternion.identity; var bones = faceSkin.bones; var binds = faceSkin.sharedMesh.bindposes; int at = System.Array.IndexOf(bones, top), low = -1, l = -1, rt = -1;
                for (int i = 0; i < bones.Length; i++) if (bones[i] != null) { if (bones[i].name == "Hips") low = i; else if (bones[i].name == "UpperArm.L") l = i; else if (bones[i].name == "UpperArm.R") rt = i; }
                if (at >= 0 && low >= 0 && l >= 0 && rt >= 0)
                {
                    Vector3 P(int i) => binds[i].inverse.MultiplyPoint3x4(Vector3.zero); var over = (P(rt) - P(l)).normalized; var crown = P(at) - P(low); crown = (crown - over * Vector3.Dot(crown, over)).normalized; var ahead = Vector3.Cross(over, crown);
                    r = Quaternion.LookRotation(binds[at].MultiplyVector(ahead), binds[at].MultiplyVector(crown));
                }
                rest[top] = r;
            }
            return r == Quaternion.identity ? transform.rotation : top.rotation * r;
        }
        const float PalmDown = -1;      // the way these bodies are made, the palms face up

        void Face(float dt)
        {
            if (faceSkin == null || !faceSkin.isVisible) return;
            blinkClock -= dt;
            if (blinkClock <= 0) { blinkT = 0; blinkClock = UnityEngine.Random.value < 0.15f ? 0.35f : UnityEngine.Random.Range(1.8f, 5.5f); }
            blinkT += dt / 0.17f;
            float lids = Limp ? 1 : blinkT < 1 ? Mathf.Sin(blinkT * Mathf.PI) : 0;
            if (hands == null) hands = GetComponent<Gesture>();
            var doing = hands != null ? hands.Now : Gesture.Kind.None;
            bool talking = !Limp && (LookAt != null || doing == Gesture.Kind.Talk || doing == Gesture.Kind.Call);
            float open = 0;
            if (talking)
            {
                // Two people facing each other take turns: whole phrases, then listening.
                float t = Time.time + Mathf.Abs(GetInstanceID() % 97) * 0.37f;
                if (Mathf.PerlinNoise(t * 0.32f, 3.1f) > 0.45f) open = Mathf.Clamp01(Mathf.PerlinNoise(t * 7.5f, 0.7f) * 1.7f - 0.45f);
            }
            mouth = Mathf.Lerp(mouth, open, 1 - Mathf.Exp(-dt * 22));
            bool glad = !Limp && (current == "victory" || talking && Mathf.PerlinNoise(Time.time * 0.15f, GetInstanceID() % 53) > 0.5f);
            smile = Mathf.MoveTowards(smile, glad ? 0.8f : 0.12f, dt * 1.6f);
            if (blinkAt >= 0) faceSkin.SetBlendShapeWeight(blinkAt, Mathf.Max(lids, Lids) * 100);
            if (talkAt >= 0) faceSkin.SetBlendShapeWeight(talkAt, Mathf.Max(mouth * 55, Gape * 100));
            if (smileAt >= 0) faceSkin.SetBlendShapeWeight(smileAt, Mathf.Max(smile, Grin) * 100);
        }

        static Transform FindHand(Transform root)
        {
            Transform best = null;
            foreach (var t in root.GetComponentsInChildren<Transform>())
            {
                string n = t.name.ToLowerInvariant();
                bool right = n.EndsWith(".r") || n.EndsWith("_r") || n.Contains("right");
                if ((n.Contains("hand") || n.Contains("palm") || n.Contains("wrist") || n.StartsWith("fist")) && right && !n.Contains("thumb") && !n.Contains("index") && !n.Contains("finger"))
                {
                    if (best == null || n.StartsWith("fist") || n.StartsWith("hand")) best = t;
                }
            }
            return best;
        }

        public static readonly string[] ShoeColors = { "#2B2A30", "#F2F0EA", "#7A4E33", "#C9B79C", "#D9534F", "#4F7CC7", "#5BAA6E", "#8E6CDE", "#F2C14E", "#F28AB2" };
        public static readonly string[] SockColors = { "#F2F0EA", "#2B2A30", "#B5B9C2", "#D9534F", "#F2C14E", "#4F7CC7", "#5BAA6E", "#F28AB2", "#8E6CDE", "#3FA8A0" };

        /// The parts of an outfit the player can color on their own.
        enum Zone { Skin, Hair, Face, Top, Under, Pants, Socks, Shoes, Accent, Light }

        // Each model's meshes, re-cut so every outfit piece is its own submesh. Built once per model.
        static readonly Dictionary<string, List<(Mesh mesh, Zone[] zones)>> cuts = new Dictionary<string, List<(Mesh, Zone[])>>();

        public static void Dress(GameObject model, int skin, int hair, int top, int bottom, int under = -1, int socks = -1, int shoes = -1)
        {
            var colors = new Dictionary<Zone, (string hex, float smooth)>
            {
                [Zone.Skin] = (SkinTones[Mathf.Abs(skin) % SkinTones.Length], 0.25f),
                [Zone.Hair] = (HairColors[Mathf.Abs(hair) % HairColors.Length], 0.4f),
                [Zone.Face] = ("#241C1A", 0.25f),
                [Zone.Top] = (TopHex(top), 0.2f),
                [Zone.Under] = (under >= 0 ? TopHex(under) : "#F2F0EA", 0.2f),
                [Zone.Pants] = (BottomHex(bottom), 0.2f),
                [Zone.Socks] = (socks >= 0 ? SockColors[socks % SockColors.Length] : "#F2F0EA", 0.15f),
                [Zone.Shoes] = (shoes >= 0 ? ShoeColors[shoes % ShoeColors.Length] : ShoeColors[(Mathf.Abs(top) + Mathf.Abs(bottom)) % 3], 0.35f),
                [Zone.Accent] = ("#5A3E2B", 0.3f),
                [Zone.Light] = ("#F2F0EA", 0.25f),
            };
            var mats = new Dictionary<Zone, Material>();
            Material Get(Zone z)
            {
                if (!mats.TryGetValue(z, out var m)) { var c = colors[z]; m = Shapes.Mat(Shapes.Hex(c.hex), c.smooth); mats[z] = m; }
                return m;
            }
            var renderers = Parts(model);
            var cut = Cut(model.name, renderers);
            for (int i = 0; i < renderers.Count; i++)
            {
                var r = renderers[i].r;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                if (cut == null || i >= cut.Count || cut[i].mesh == null) { DressByName(r, colors, Get); continue; }
                if (r is SkinnedMeshRenderer smr) smr.sharedMesh = cut[i].mesh;
                else r.GetComponent<MeshFilter>().sharedMesh = cut[i].mesh;
                var list = new Material[cut[i].zones.Length];
                for (int k = 0; k < list.Length; k++) list[k] = Get(cut[i].zones[k]);
                r.sharedMaterials = list;
            }
        }

        static List<(Renderer r, Mesh mesh)> Parts(GameObject model)
        {
            var list = new List<(Renderer, Mesh)>();
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                Mesh m = r is SkinnedMeshRenderer smr ? smr.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                list.Add((r, m));
            }
            return list;
        }

        static Zone NameZone(string n, out bool cloth)
        {
            string l = n.Replace(" (Instance)", "").ToLowerInvariant();
            cloth = false;
            if (l.Contains("skin")) return Zone.Skin;
            if (l.Contains("hair") || l.Contains("beard") || l.Contains("brow") || l.Contains("mustache")) return Zone.Hair;
            if (l.Contains("eye") || l.Contains("face") || l.Contains("pupil")) return Zone.Face;
            if (l.Contains("belt") || l.Contains("gold") || l.Contains("button") || l.Contains("band") || l.Contains("detail") || l.Contains("hat") || l.Contains("brown")) return Zone.Accent;
            cloth = true;
            if (l.Contains("pant") || l.Contains("jean") || l.Contains("skirt") || l.Contains("trouser") || l.Contains("short") || l.Contains("leg")) return Zone.Pants;
            if (l.Contains("vest") || l.Contains("jacket") || l.Contains("coat") || l.Contains("sweater") || l.Contains("hoodie")) return Zone.Top;
            if (l.Contains("shirt")) return Zone.Under;   // a shirt: the top itself unless something is worn over it
            return Zone.Light;                            // unnamed cloth ("Main", "Clothes", "Black"): decided by height
        }

        /// Cuts a model's meshes into outfit pieces by where each triangle sits on the body:
        /// shoes at the feet, a band of sock above them, pants up to the hips, the top above,
        /// and the shirt showing at the collar and cuffs (or under a vest or jacket).
        static List<(Mesh mesh, Zone[] zones)> Cut(string name, List<(Renderer r, Mesh mesh)> parts)
        {
            if (cuts.TryGetValue(name, out var done)) return done;
            List<(Mesh, Zone[])> result = null;
            try
            {
                // Every vertex in world space, at the rest pose the model loads in.
                var world = new List<Vector3[]>();
                float minY = float.MaxValue, maxY = float.MinValue;
                Vector3 sum = Vector3.zero; int count = 0;
                bool hasOuter = false;
                foreach (var (r, mesh) in parts)
                {
                    if (mesh == null || !KitLater.Readable(mesh)) { world.Add(null); continue; }
                    Vector3[] v;
                    if (r is SkinnedMeshRenderer smr)
                    {
                        var baked = new Mesh();
                        smr.BakeMesh(baked, true);
                        v = baked.vertices;
                        Object.Destroy(baked);
                        var m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                        for (int i = 0; i < v.Length; i++) v[i] = m.MultiplyPoint3x4(v[i]);
                    }
                    else
                    {
                        v = mesh.vertices;
                        var m = r.transform.localToWorldMatrix;
                        for (int i = 0; i < v.Length; i++) v[i] = m.MultiplyPoint3x4(v[i]);
                    }
                    world.Add(v);
                    foreach (var p in v) { minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); sum += p; count++; }
                    foreach (var mat in r.sharedMaterials) if (mat != null) { var l = mat.name.ToLowerInvariant(); if (l.Contains("vest") || l.Contains("jacket") || l.Contains("coat") || l.Contains("sweater") || l.Contains("hoodie")) hasOuter = true; }
                }
                if (count == 0) { cuts[name] = null; return null; }
                float H = Mathf.Max(0.01f, maxY - minY);
                Vector3 center = sum / count;
                const float ShoeTop = 0.045f, SockTop = 0.072f, Hip = 0.45f;

                result = new List<(Mesh, Zone[])>();
                for (int ri = 0; ri < parts.Count; ri++)
                {
                    var (r, mesh) = parts[ri];
                    var v = world[ri];
                    if (v == null) { result.Add((null, null)); continue; }
                    var mats = r.sharedMaterials;
                    var tris = new Dictionary<Zone, List<int>>();
                    void Put(Zone z, int a, int b, int c) { if (!tris.TryGetValue(z, out var t)) tris[z] = t = new List<int>(); t.Add(a); t.Add(b); t.Add(c); }
                    for (int sm = 0; sm < mesh.subMeshCount; sm++)
                    {
                        string mn = sm < mats.Length && mats[sm] != null ? mats[sm].name : "";
                        var baseZone = NameZone(mn, out bool cloth);
                        var t = mesh.GetTriangles(sm);
                        // How high and how far out this piece's upper-body triangles reach (for collar and cuffs).
                        float topH = 0, reach = 0;
                        if (cloth)
                            for (int i = 0; i < t.Length; i += 3)
                            {
                                var c = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3;
                                float h = (c.y - minY) / H;
                                if (h < Hip) continue;
                                topH = Mathf.Max(topH, h);
                                reach = Mathf.Max(reach, new Vector2(c.x - center.x, c.z - center.z).magnitude);
                            }
                        for (int i = 0; i < t.Length; i += 3)
                        {
                            var c = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3;
                            float h = (c.y - minY) / H;
                            Zone z = baseZone;
                            if (baseZone == Zone.Skin && h < ShoeTop) z = Zone.Shoes;     // bare feet get shoes
                            else if (baseZone == Zone.Skin && h < SockTop) z = Zone.Socks;
                            else if (baseZone == Zone.Skin || baseZone == Zone.Hair || baseZone == Zone.Face) z = baseZone;
                            else if (h < ShoeTop) z = Zone.Shoes;
                            else if (baseZone == Zone.Accent) z = h < SockTop ? Zone.Socks : Zone.Accent;
                            else if (h < SockTop) z = Zone.Socks;
                            else if (baseZone == Zone.Pants) z = Zone.Pants;
                            else if (baseZone == Zone.Light && h < Hip) z = Zone.Pants;
                            else if (h < Hip && baseZone != Zone.Under && baseZone != Zone.Top) z = Zone.Pants;
                            else if (baseZone == Zone.Under && hasOuter) z = Zone.Under;
                            else
                            {
                                float out_ = new Vector2(c.x - center.x, c.z - center.z).magnitude;
                                bool collar = h > topH - 0.022f;
                                bool cuff = reach > 0.2f * H && out_ > reach - 0.035f * H;
                                z = collar || cuff ? Zone.Under : Zone.Top;
                            }
                            Put(z, t[i], t[i + 1], t[i + 2]);
                        }
                    }
                    var cut = Object.Instantiate(mesh);
                    cut.name = mesh.name + " (outfit)";
                    var zones = new List<Zone>(tris.Keys);
                    zones.Sort();
                    cut.subMeshCount = zones.Count;
                    for (int k = 0; k < zones.Count; k++) cut.SetTriangles(tris[zones[k]], k, true);
                    cut.UploadMeshData(false);
                    result.Add((cut, zones.ToArray()));
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Outfit cut failed for " + name + ": " + e.Message);
                result = null;
            }
            cuts[name] = result;
            return result;
        }

        /// Fallback when a mesh can't be read: color each material by its name.
        static void DressByName(Renderer r, Dictionary<Zone, (string hex, float smooth)> colors, System.Func<Zone, Material> get)
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                var z = NameZone(mats[i].name, out bool cloth);
                if (z == Zone.Under || z == Zone.Light) z = Zone.Top;
                mats[i] = get(z);
            }
            r.sharedMaterials = mats;
        }

        void SetUpAnimation(GameObject model, string name)
        {
            var animator = model.GetComponentInChildren<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            anim = animator; Limp = false;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var clips = Resources.LoadAll<AnimationClip>("Packs/People/" + name);
            if (clips.Length == 0) return;
            graph = PlayableGraph.Create("Avatar " + name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "Avatar", animator);
            mixer = AnimationMixerPlayable.Create(graph, 1);
            output.SetSourcePlayable(mixer);
            own = clips; Learn(model);
            if (Slot("idle") < 0) { graph.Destroy(); return; }
            mixer.SetInputWeight(0, 1); shown[0] = 1;
            current = "idle";
            head = neck = hipBone = null;
            foreach (var b in model.GetComponentsInChildren<Transform>())
            {
                if (b.name == "Head") head = b;
                else if (b.name == "Neck") neck = b;
                else if (b.name == "Hips") hipBone = b;
            }
            personalRate = UnityEngine.Random.Range(0.9f, 1.1f);
            var first = playables[0];
            first.SetTime(UnityEngine.Random.value * Mathf.Max(0.1f, first.GetAnimationClip().length));
            first.SetSpeed(personalRate);
            lastPos = transform.position;
            graph.Play();
        }

        void OnDestroy() { if (asleep) Sleeping--; if (graph.IsValid()) graph.Destroy(); }

        Animator anim;
        /// True while physics owns the bones (a ragdoll after a gunshot): no clips, no head turns.
        public bool Limp { get; private set; }

        /// Physics pulls the bones a little out of place, and the clips only turn most of them: without this somebody
        /// getting up stays folded and stretched. Every bone goes back to where the model has it.
        internal void BonesBack()
        {
            var prefab = Resources.Load<GameObject>("Packs/People/" + Model);
            if (prefab == null || figure == null) return;
            var at = new Dictionary<string, Transform>();
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true)) if (t != prefab.transform) at[t.name] = t;
            foreach (var t in figure.GetComponentsInChildren<Transform>(true))
                if (t != figure && at.TryGetValue(t.name, out var from)) { t.localPosition = from.localPosition; t.localRotation = from.localRotation; t.localScale = from.localScale; }
        }

        /// Hands the skeleton to physics (true) or back to the clips (false).
        public void SetLimp(bool on)
        {
            if (Limp == on) return;
            Wake(); Limp = on; act = null;
            if (!on) BonesBack();
            if (anim != null) anim.enabled = !on;
            if (graph.IsValid()) { if (on) graph.Stop(); else graph.Play(); }
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>()) smr.updateWhenOffscreen = on;
        }

        /// Plays a clip. Once-clips (sit, pick up, cheer) restart if loop is set.
        public void Play(string clip, bool restart = false, bool loop = false)
        {
            if (!graph.IsValid()) return;
            if (Slot(clip) < 0) clip = "idle";
            if (clip == current && !restart) return;
            current = clip;
            loopOnce = loop;
            var p = playables[slots[clip]];
            if (clip == "idle")
            {
                // Everyone idles on their own beat, so a crowd never breathes in sync.
                p.SetTime(UnityEngine.Random.value * Mathf.Max(0.1f, p.GetAnimationClip().length));
                p.SetSpeed(personalRate);
            }
            else { p.SetTime(0); p.SetSpeed(1); }
        }

        public string Current => current;

        /// Speeds the current clip up or down (walk cycles match how fast you move).
        public void SetRate(float rate)
        {
            if (Backward) rate = -rate;
            if (!graph.IsValid() || !slots.TryGetValue(current, out var i) || i < 0) return;
            var p = playables[i];
            if (p.GetSpeed() != 0) p.SetSpeed(rate);
            rateFrame = Time.frameCount;
        }
        public float Fade = 8;
        /// How much of the standing pose goes into the walk (0: the plain clip).
        public float Ease;
        /// Stepping backwards: the walk plays the other way round.
        public bool Backward;

        /// Holds a clip on its last frame (for sitting).
        public void Freeze(string clip)
        {
            if (!graph.IsValid() || Slot(clip) < 0) return;
            var p = playables[slots[clip]];
            p.SetTime(p.GetAnimationClip().length - 0.02f);
            p.SetSpeed(0);
            current = clip;
        }

        void Update()
        {
            using var part = FrameParts.In("people");
            if (!graph.IsValid()) return;
            bool rests = Rest(Time.deltaTime);
            if (slots.TryGetValue(current, out var idx))
            {
                var p = playables[idx];
                var clip = p.GetAnimationClip();
                if (loopOnce && clip != null && !clip.isLooping && p.GetTime() > clip.length) p.SetTime(0);
                if (clip != null && p.GetSpeed() < 0 && p.GetTime() < 0.02) p.SetTime(p.GetTime() + clip.length);
            }
            for (int i = 0; i < goal.Count; i++) goal[i] = 0;
            bool stance = !rests && Stance(Time.deltaTime);
            if (!stance)
            {
                // An easy walk: some of the standing pose mixed in, for shorter steps and knees that don't lift so high.
                float mild = current == "walk" ? Ease : 0; Put("idle", mild); Put(current, 1 - mild);
            }
            float ease = !stance && current == "walk" && Ease > 0 ? Ease : 0;
            if (!rests) Blend(Time.deltaTime, stance);
            // Measure how fast this person really moves, and match the stride to it, so feet
            // never slide or moonwalk (unless the owner already set the rate this frame).
            float dt = Time.deltaTime;
            if (dt > 0)
            {
                var d = transform.position - lastPos; d.y = 0;
                float v = d.magnitude / dt;
                if (v > 12) v = measured;   // a teleport, not a step
                measured = Mathf.Lerp(measured, v, 1 - Mathf.Exp(-dt * 10));
            }
            lastPos = transform.position;
            if (rateFrame < Time.frameCount - 1 && !stance && (current == "walk" || current == "walk_carry" || current == "run") && slots.TryGetValue(current, out var mi))
            {
                var mp = playables[mi];
                float rate = current == "run" ? Mathf.Clamp(measured / 3.6f, 0.75f, 1.25f) : Mathf.Clamp(measured / (1.7f * (1 - ease * 0.85f)), 0.62f, 1.4f);
                if (measured < 0.05f) rate = 0.8f;
                if (mp.GetSpeed() != 0) mp.SetSpeed(Backward ? -rate : rate);
            }
        }

        // ---------- Natural motion: eyes and head ----------

        /// The player, so people nearby turn their heads to look at you.
        public static Transform Player;
        /// Someone to look at on purpose (talking, a deal). Overrides the glances.
        public Vector3? LookAt;
        public bool AutoLook = true;
        public bool Moving => measured > 0.3f;
        Transform head, neck;
        Vector3 lastPos;
        float measured, personalRate = 1, glanceClock, glanceYaw, glancePitch;
        int rateFrame = -10;
        Quaternion lookOffset = Quaternion.identity;

        Transform figure, hipBone;
        Vector3 figureAt;

        /// The sitting clip keeps the feet at the root and leans the hips back behind it. Everything in the
        /// game places a sitter by the seat, so slide the figure until the hips rest where the root is.
        void SettleOnSeat()
        {
            if (figure == null) return;
            float w = !Limp && graph.IsValid() && slots.TryGetValue("sitdown", out var i) && i >= 0 ? mixer.GetInputWeight(i) : 0;
            figure.localPosition = figureAt;
            if (w <= 0 || hipBone == null) return;
            var hips = Body.InverseTransformPoint(hipBone.position);
            figure.localPosition = figureAt + (new Vector3(0, HipsOverSeat, 0) - hips) * w;
        }
        /// From the root of a seated person (0.05 under the cushion) up to the hip bone.
        const float HipsOverSeat = 0.16f;

        void LateUpdate()
        {
            using var part = FrameParts.In("people late");
            if (asleep) return;
            SettleOnSeat();
            Face(Time.deltaTime);
            if (head == null || Body == null || Limp) return;
            float dt = Time.deltaTime;
            bool upright = Body.localRotation == Quaternion.identity;
            bool calm = current == "idle" || current == "walk" || current == "walk_carry" || current == "run" || current == "sitdown" || current == "pickup";
            Vector3? target = LookAt;
            if (target == null && AutoLook && Player != null && Player.gameObject.activeInHierarchy && !transform.IsChildOf(Player) && !Player.IsChildOf(transform))
            {
                var d = Player.position - transform.position; d.y = 0;
                if (d.magnitude < 4.5f && Vector3.Angle(transform.forward, d) < 100) target = Player.position + Vector3.up * 1.5f;
            }
            float yaw = 0, pitch = 0, w = 0;
            if (target.HasValue)
            {
                var local = Quaternion.Inverse(transform.rotation) * (target.Value - head.position);
                yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                pitch = -Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
                w = Mathf.Abs(yaw) > 115 ? 0 : 1;
            }
            else
            {
                // Idle glances: look around now and then, like a person waiting.
                glanceClock -= dt;
                if (glanceClock <= 0)
                {
                    glanceClock = UnityEngine.Random.Range(2.2f, 6.5f);
                    bool look = UnityEngine.Random.value < 0.55f;
                    glanceYaw = look ? UnityEngine.Random.Range(-50f, 50f) : 0;
                    glancePitch = look ? UnityEngine.Random.Range(-8f, 14f) : 0;
                }
                yaw = glanceYaw; pitch = glancePitch;
                w = Moving ? 0.45f : 0.85f;
            }
            if (!calm || !upright || Still) w = 0;
            yaw = Mathf.Clamp(yaw, -70, 70); pitch = Mathf.Clamp(pitch, -25, 28);
            var want = Quaternion.Euler(pitch * w, yaw * w, 0);
            lookOffset = Quaternion.Slerp(lookOffset, want, 1 - Mathf.Exp(-dt * 4.5f));
            var world = transform.rotation * lookOffset * Quaternion.Inverse(transform.rotation);
            if (neck != null) neck.rotation = Quaternion.Slerp(Quaternion.identity, world, 0.4f) * neck.rotation;
            head.rotation = Quaternion.Slerp(Quaternion.identity, world, neck != null ? 0.6f : 1f) * head.rotation;
        }
    }
}
