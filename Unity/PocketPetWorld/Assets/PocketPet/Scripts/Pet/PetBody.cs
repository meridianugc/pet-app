using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PocketPet
{
    /// The pet's look and animation. Uses an animated character from the art packs
    /// when one is available (blending its clips: idle, walk, eat, sit, sleep, jump),
    /// otherwise a soft stand-in creature with procedural motion.
    public class PetBody : MonoBehaviour
    {
        public Transform Model { get; private set; }
        public float Height { get; private set; } = 0.8f;
        public bool IsModel { get; private set; }
        public Transform HeadAnchor { get; private set; }
        GameObject worn;

        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        readonly Dictionary<string, int> slots = new Dictionary<string, int>();
        float[] weights;
        int target = -1;
        bool animated;

        // Stand-in parts.
        Transform standInBody, earL, earR, tail;
        float squash;
        PetPose pose;
        bool moving;

        static readonly string[][] ClipNames =
        {
            new[] { "idle" },
            new[] { "walk" },
            new[] { "run", "gallop" },
            new[] { "eat", "eating" },
            new[] { "sit", "idle_2", "idle2" },
            new[] { "sleep", "lay", "rest", "death" },
            new[] { "jump", "jump_toidle", "jump_start" },
            new[] { "headlow", "idle_headlow", "sniff" },
        };

        static readonly string[] Slots = { "idle", "walk", "run", "eat", "sit", "sleep", "jump", "sniff" };

        public static PetBody Build(Transform parent, string[] modelNames, float height, string furHex = null, string bellyHex = null, int layer = Layers.Pet)
        {
            var go = new GameObject("PetBody");
            go.transform.SetParent(parent, false);
            var body = go.AddComponent<PetBody>();
            body.Height = height;
            body.furHex = furHex ?? "#F2B57A";
            body.bellyHex = bellyHex ?? "#FFE9D2";
            body.layer = layer;
            body.Construct(modelNames);
            return body;
        }

        string furHex = "#F2B57A", bellyHex = "#FFE9D2";
        int layer = Layers.Pet;

        void Construct(string[] modelNames)
        {
            var prefab = Catalog.Find(modelNames);
            if (prefab != null)
            {
                var holder = Catalog.Spawn(transform, modelNames, Vector3.zero, 0, new Vector3(Height * 2.2f, Height, Height * 2.2f), true, "Character");
                Model = holder.transform;
                foreach (var r in holder.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                SetUpAnimation(holder, prefab.name);
                var b = Catalog.LocalBounds(holder.transform, holder.transform);
                HeadAnchor = new GameObject("HeadAnchor").transform;
                HeadAnchor.SetParent(holder.transform, false);
                HeadAnchor.localPosition = new Vector3(0, b.max.y * 0.9f, b.center.z + b.extents.z * 0.55f);
                HeadAnchor.localScale = Vector3.one * (Height / 0.85f);
            }
            else
            {
                BuildStandIn();
            }
            foreach (var t in GetComponentsInChildren<Transform>()) t.gameObject.layer = layer;
            IsModel = prefab != null;
            var collider = gameObject.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0, Height * 0.5f, 0);
            collider.height = Height;
            collider.radius = Height * 0.45f;
        }

        void SetUpAnimation(GameObject holder, string modelName)
        {
            var animator = holder.GetComponentInChildren<Animator>();
            if (animator == null)
            {
                var root = holder.transform.childCount > 0 ? holder.transform.GetChild(0).gameObject : holder;
                animator = root.AddComponent<Animator>();
            }
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Clips come from the same model file; the build script copies them into Resources.
            // Clips that ship inside this model's own file come first.
            var clips = new List<AnimationClip>();
            foreach (var folder in new[] { "Packs/Animals/", "Packs/" })
            {
                clips.AddRange(Resources.LoadAll<AnimationClip>(folder + modelName));
                if (clips.Count > 0) break;
            }
            if (clips.Count == 0) clips.AddRange(Resources.LoadAll<AnimationClip>("Packs"));
            var chosen = new AnimationClip[Slots.Length];
            for (int s = 0; s < Slots.Length; s++)
            {
                foreach (var wanted in ClipNames[s])
                {
                    foreach (var clip in clips)
                    {
                        string name = clip.name.ToLowerInvariant();
                        bool sameModel = clip.name.Contains(modelName) || clip.name.Contains("|") || clips.Count < 40;
                        if (!sameModel) continue;
                        if (name.EndsWith(wanted) || name.Contains("|" + wanted) || name.Contains("_" + wanted) || name == wanted)
                        {
                            chosen[s] = clip;
                            break;
                        }
                    }
                    if (chosen[s] != null) break;
                }
            }
            if (chosen[0] == null)
            {
                Debug.LogWarning("[PocketPet] No idle clip found; using procedural motion.");
                return;
            }
            graph = PlayableGraph.Create("Pet");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "Pet", animator);
            mixer = AnimationMixerPlayable.Create(graph, Slots.Length);
            output.SetSourcePlayable(mixer);
            weights = new float[Slots.Length];
            for (int s = 0; s < Slots.Length; s++)
            {
                var clip = chosen[s] ?? chosen[0];
                var playable = AnimationClipPlayable.Create(graph, clip);
                playable.SetApplyFootIK(false);
                graph.Connect(playable, 0, mixer, s);
                slots[Slots[s]] = s;
                if (chosen[s] != null) Debug.Log($"[PocketPet] Pet clip {Slots[s]} = {clip.name}");
            }
            mixer.SetInputWeight(0, 1);
            weights[0] = 1;
            target = 0;
            graph.Play();
            animated = true;
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }

        public void Show(PetPose newPose, bool isMoving, bool running = false)
        {
            pose = newPose;
            moving = isMoving;
            if (!animated) return;
            string slot = isMoving ? (running ? "run" : "walk") :
                newPose == PetPose.Eat ? "eat" :
                newPose == PetPose.Sleep ? "sleep" :
                newPose == PetPose.Sit || newPose == PetPose.Read ? "sit" :
                newPose == PetPose.Play || newPose == PetPose.Dance ? "jump" :
                newPose == PetPose.Bathe ? "sniff" : "idle";
            target = slots.TryGetValue(slot, out var index) ? index : 0;
        }

        public void Bounce() => squash = 1;

        /// Puts an outfit on (or takes it off with null).
        public void Wear(Wardrobe.Outfit outfit)
        {
            if (worn != null) Destroy(worn);
            worn = null;
            if (outfit == null || HeadAnchor == null) return;
            worn = new GameObject("Outfit");
            worn.transform.SetParent(HeadAnchor, false);
            outfit.Build(worn.transform);
            foreach (var r in worn.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            foreach (var t in worn.GetComponentsInChildren<Transform>()) t.gameObject.layer = Layers.Pet;
        }

        void Update()
        {
            squash = Mathf.MoveTowards(squash, 0, Time.deltaTime * 3);
            float sq = Mathf.Sin(squash * Mathf.PI) * 0.12f;
            if (animated)
            {
                for (int i = 0; i < weights.Length; i++)
                {
                    weights[i] = Mathf.MoveTowards(weights[i], i == target ? 1 : 0, Time.deltaTime * 5);
                    mixer.SetInputWeight(i, weights[i]);
                }
                // Dancing is a hop on top of the jump loop.
                float hop = pose == PetPose.Dance && !moving ? Mathf.Abs(Mathf.Sin(Time.time * 6)) * 0.05f : 0;
                Model.localPosition = new Vector3(0, hop, 0);
                Model.localScale = new Vector3(1 + sq, 1 - sq, 1 + sq);
                return;
            }
            AnimateStandIn(sq);
        }

        // ---------- Stand-in creature ----------

        void BuildStandIn()
        {
            var fur = Shapes.Mat(Shapes.Hex(furHex), 0.35f);
            var belly = Shapes.Mat(Shapes.Hex(bellyHex), 0.3f);
            var dark = Shapes.Mat(Shapes.Hex("#3A2A3E"), 0.9f);
            var pink = Shapes.Mat(Shapes.Hex("#FF9DB5"), 0.4f);
            var root = new GameObject("StandIn").transform;
            root.SetParent(transform, false);
            Model = root;
            standInBody = new GameObject("Body").transform;
            standInBody.SetParent(root, false);
            var torso = Shapes.Ball(standInBody, new Vector3(0, 0.3f, 0), 0.55f, fur, "Torso").transform;
            torso.localScale = new Vector3(0.5f, 0.45f, 0.62f);
            Shapes.Ball(standInBody, new Vector3(0, 0.27f, 0.12f), 0.4f, belly, "Belly").transform.localScale = new Vector3(0.38f, 0.34f, 0.4f);
            var head = new GameObject("Head").transform;
            head.SetParent(standInBody, false);
            head.localPosition = new Vector3(0, 0.6f, 0.2f);
            Shapes.Ball(head, Vector3.zero, 0.46f, fur, "Skull");
            HeadAnchor = new GameObject("HeadAnchor").transform;
            HeadAnchor.SetParent(head, false);
            HeadAnchor.localPosition = new Vector3(0, 0.2f, 0);
            Shapes.Ball(head, new Vector3(0, -0.06f, 0.18f), 0.22f, belly, "Muzzle").transform.localScale = new Vector3(0.26f, 0.18f, 0.18f);
            Shapes.Ball(head, new Vector3(0, -0.01f, 0.27f), 0.07f, dark, "Nose");
            Shapes.Ball(head, new Vector3(-0.1f, 0.06f, 0.19f), 0.08f, dark, "EyeL");
            Shapes.Ball(head, new Vector3(0.1f, 0.06f, 0.19f), 0.08f, dark, "EyeR");
            Shapes.Ball(head, new Vector3(-0.08f, 0.08f, 0.225f), 0.025f, Shapes.Glow(Color.white), "Glint");
            Shapes.Ball(head, new Vector3(0.12f, 0.08f, 0.225f), 0.025f, Shapes.Glow(Color.white), "Glint");
            Shapes.Ball(head, new Vector3(-0.15f, -0.04f, 0.17f), 0.07f, pink, "Cheek").transform.localScale = new Vector3(0.08f, 0.04f, 0.03f);
            Shapes.Ball(head, new Vector3(0.15f, -0.04f, 0.17f), 0.07f, pink, "Cheek").transform.localScale = new Vector3(0.08f, 0.04f, 0.03f);
            earL = Shapes.Ball(head, new Vector3(-0.16f, 0.22f, -0.02f), 0.2f, fur, "EarL").transform;
            earL.localScale = new Vector3(0.12f, 0.24f, 0.08f);
            earR = Shapes.Ball(head, new Vector3(0.16f, 0.22f, -0.02f), 0.2f, fur, "EarR").transform;
            earR.localScale = new Vector3(0.12f, 0.24f, 0.08f);
            tail = Shapes.Ball(standInBody, new Vector3(0, 0.38f, -0.32f), 0.18f, belly, "Tail").transform;
            foreach (var p in new[] { new Vector3(-0.13f, 0.07f, 0.15f), new Vector3(0.13f, 0.07f, 0.15f), new Vector3(-0.13f, 0.07f, -0.15f), new Vector3(0.13f, 0.07f, -0.15f) })
                Shapes.Ball(standInBody, p, 0.15f, fur, "Paw");
            root.localScale = Vector3.one * (Height / 0.85f);
        }

        void AnimateStandIn(float sq)
        {
            float t = Time.time;
            float bob = moving ? Mathf.Abs(Mathf.Sin(t * 10)) * 0.05f : Mathf.Sin(t * 2) * 0.008f;
            float lie = pose == PetPose.Sleep ? 1 : 0;
            standInBody.localPosition = new Vector3(0, bob - lie * 0.12f, 0);
            standInBody.localScale = new Vector3(1 + sq + lie * 0.08f, 1 - sq - lie * 0.12f, 1 + sq);
            standInBody.localRotation = Quaternion.Euler(0, 0, pose == PetPose.Dance ? Mathf.Sin(t * 8) * 12 : 0);
            float wag = Mathf.Sin(t * (pose == PetPose.Play || pose == PetPose.Dance ? 18 : 6)) * 25;
            tail.localRotation = Quaternion.Euler(0, wag, 0);
            earL.localRotation = Quaternion.Euler(0, 0, 10 + Mathf.Sin(t * 3) * 6);
            earR.localRotation = Quaternion.Euler(0, 0, -10 - Mathf.Sin(t * 3.3f) * 6);
        }
    }
}
