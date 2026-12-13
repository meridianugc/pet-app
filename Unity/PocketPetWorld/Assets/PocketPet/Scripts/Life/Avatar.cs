using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PocketPet
{
    /// A rigged, animated person from the character pack: loads the model, dresses it in
    /// chosen colors and blends its clips (idle, walk, run, sit, pick up, cheer...).
    public class Avatar : MonoBehaviour
    {
        public Transform Body { get; private set; }
        public Transform Hand { get; private set; }
        public float Height = 1.75f;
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
        public static readonly (string model, string label)[] Bodies =
        {
            ("Casual2_Female", "Casual"), ("Casual2_Male", "Casual"), ("Casual3_Female", "Sporty"), ("Casual3_Male", "Sporty"),
            ("Casual_Male", "Laid-back"), ("Suit_Female", "Sharp"), ("Suit_Male", "Sharp"), ("OldClassy_Female", "Classic"),
            ("Worker_Female", "Handy"), ("Casual_Bald", "Bold"), ("Chef_Female", "Foodie"), ("Doctor_Female_Young", "Smart"),
        };

        public static Avatar Spawn(Transform parent, string model, int skin, int hair, int top, int bottom, string name = "Person")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<Avatar>();
            a.Rebuild(model, skin, hair, top, bottom);
            return a;
        }

        public void Rebuild(string model, int skin, int hair, int top, int bottom)
        {
            if (graph.IsValid()) graph.Destroy();
            slots.Clear(); playables.Clear(); current = "";
            if (Body != null) Destroy(Body.gameObject);
            Body = new GameObject("Body").transform;
            Body.SetParent(transform, false);
            var prefab = Resources.Load<GameObject>("Packs/People/" + model);
            if (prefab == null)
            {
                Shapes.Pill(Body, new Vector3(0, 0.9f, 0), new Vector3(0.45f, 0.9f, 0.45f), Shapes.Mat(Shapes.Hex(TopColors[top % TopColors.Length])), "Stand-in");
                Hand = Body;
                return;
            }
            var m = Instantiate(prefab, Body);
            m.name = model;
            Catalog.Fit(Body, m.transform, new Vector3(1.2f, Height, 1.2f), true);
            Dress(m, skin, hair, top, bottom);
            Hand = FindHand(m.transform) ?? Body;
            SetUpAnimation(m, model);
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

        public static void Dress(GameObject model, int skin, int hair, int top, int bottom)
        {
            string s = SkinTones[Mathf.Abs(skin) % SkinTones.Length];
            string h = HairColors[Mathf.Abs(hair) % HairColors.Length];
            string t = TopColors[Mathf.Abs(top) % TopColors.Length];
            string b = BottomColors[Mathf.Abs(bottom) % BottomColors.Length];
            var used = new Dictionary<string, Material>();
            int other = 0;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name.Replace(" (Instance)", "");
                    if (!used.TryGetValue(n, out var mat))
                    {
                        string l = n.ToLowerInvariant();
                        string hex;
                        float smooth = 0.25f;
                        if (l.Contains("skin")) hex = s;
                        else if (l.Contains("hair") || l.Contains("beard") || l.Contains("brow") || l.Contains("mustache")) { hex = h; smooth = 0.4f; }
                        else if (l.Contains("eye") || l.Contains("face") || l.Contains("pupil")) hex = "#241C1A";
                        else if (l.Contains("shoe") || l.Contains("boot") || l.Contains("sole") || l.Contains("dark")) hex = "#2B2A30";
                        else if (l.Contains("pant") || l.Contains("leg") || l.Contains("jean") || l.Contains("skirt") || l.Contains("trouser") || l.Contains("short")) hex = b;
                        else if (l.Contains("white") || l.Contains("light")) hex = "#F2F0EA";
                        else if (l.Contains("gold") || l.Contains("button") || l.Contains("belt")) hex = "#B8935A";
                        else hex = other++ == 0 ? t : b;
                        mat = Shapes.Mat(Shapes.Hex(hex), smooth);
                        used[n] = mat;
                    }
                    mats[i] = mat;
                }
                r.sharedMaterials = mats;
            }
        }

        void SetUpAnimation(GameObject model, string name)
        {
            var animator = model.GetComponentInChildren<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var clips = Resources.LoadAll<AnimationClip>("Packs/People/" + name);
            if (clips.Length == 0) return;
            graph = PlayableGraph.Create("Avatar " + name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "Avatar", animator);
            mixer = AnimationMixerPlayable.Create(graph, Clips.Length);
            output.SetSourcePlayable(mixer);
            for (int i = 0; i < Clips.Length; i++)
            {
                AnimationClip found = null;
                foreach (var c in clips)
                {
                    string n = c.name.ToLowerInvariant();
                    if (n == Clips[i] || n.EndsWith("|" + Clips[i])) { found = c; break; }
                }
                if (found == null && i == 0) { graph.Destroy(); return; }
                var p = AnimationClipPlayable.Create(graph, found ?? clips[0]);
                p.SetApplyFootIK(false);
                graph.Connect(p, 0, mixer, i);
                playables.Add(p);
                slots[Clips[i]] = i;
            }
            mixer.SetInputWeight(0, 1);
            current = "idle";
            graph.Play();
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }

        /// Plays a clip. Once-clips (sit, pick up, cheer) restart if loop is set.
        public void Play(string clip, bool restart = false, bool loop = false)
        {
            if (!graph.IsValid()) return;
            if (!slots.ContainsKey(clip)) clip = "idle";
            if (clip == current && !restart) return;
            current = clip;
            loopOnce = loop;
            var p = playables[slots[clip]];
            p.SetTime(0);
            p.SetSpeed(1);
        }

        public string Current => current;

        /// Speeds the current clip up or down (walk cycles match how fast you move).
        public void SetRate(float rate)
        {
            if (!graph.IsValid() || !slots.TryGetValue(current, out var i)) return;
            var p = playables[i];
            if (p.GetSpeed() != 0) p.SetSpeed(rate);
        }
        public float Fade = 8;

        /// Holds a clip on its last frame (for sitting).
        public void Freeze(string clip)
        {
            if (!graph.IsValid() || !slots.ContainsKey(clip)) return;
            var p = playables[slots[clip]];
            p.SetTime(p.GetAnimationClip().length - 0.02f);
            p.SetSpeed(0);
            current = clip;
        }

        void Update()
        {
            if (!graph.IsValid()) return;
            if (slots.TryGetValue(current, out var idx))
            {
                var p = playables[idx];
                var clip = p.GetAnimationClip();
                if (loopOnce && clip != null && !clip.isLooping && p.GetTime() > clip.length) p.SetTime(0);
            }
            for (int i = 0; i < playables.Count; i++)
            {
                float w = slots.TryGetValue(current, out var c) && c == i ? 1 : 0;
                mixer.SetInputWeight(i, Mathf.MoveTowards(mixer.GetInputWeight(i), w, Time.deltaTime * Fade));
            }
        }
    }
}
