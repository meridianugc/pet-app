using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PocketPet
{
    /// A neighbor's dog on a walk with you: trots along at your side on a leash,
    /// sniffs around when you stop, and bounds after you when you run.
    public class Pup : MonoBehaviour
    {
        public string DogName;
        public Transform Owner;
        /// Loose and on its own: trots here.
        public Vector3? Roam;
        public float Side = 1;            // which side of you it walks on
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        readonly Dictionary<string, int> slots = new Dictionary<string, int>();
        string current = "idle";
        static readonly string[] Clips = { "idle", "walk", "gallop", "idle_2_headlow" };
        LineRenderer leash;
        float sniff;

        public static Pup Spawn(Transform parent, string breed, string name, Color tint, Vector3 at, float size = 1)
        {
            var go = new GameObject("Pup " + name);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var p = go.AddComponent<Pup>();
            p.DogName = name;
            var body = new GameObject("Body").transform;
            body.SetParent(go.transform, false);
            var prefab = Resources.Load<GameObject>("Packs/Animals/" + breed);
            if (prefab != null)
            {
                var m = Instantiate(prefab, body);
                Catalog.Fit(body, m.transform, new Vector3(0.5f, 0.7f, 1.05f) * size, true);
                foreach (var r in m.GetComponentsInChildren<Renderer>())
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    var mats = r.materials;
                    foreach (var mat in mats)
                    {
                        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", mat.GetColor("_BaseColor") * tint);
                        else if (mat.HasProperty("_Color")) mat.SetColor("_Color", mat.GetColor("_Color") * tint);
                    }
                    r.materials = mats;
                }
                p.SetUpAnimation(m, breed);
            }
            else Shapes.Ball(body, new Vector3(0, 0.3f, 0), 0.5f, Shapes.Mat(tint), "Stand-in");
            // A bright leash from collar to hand.
            p.leash = go.AddComponent<LineRenderer>();
            p.leash.positionCount = 2;
            p.leash.widthMultiplier = 0.025f;
            p.leash.material = Shapes.Mat(Shapes.Hex("#E0453A"), 0.4f);
            p.leash.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return p;
        }

        void SetUpAnimation(GameObject model, string breed)
        {
            var animator = model.GetComponentInChildren<Animator>() ?? model.AddComponent<Animator>();
            animator.applyRootMotion = false;
            var clips = Resources.LoadAll<AnimationClip>("Packs/Animals/" + breed);
            if (clips.Length == 0) return;
            graph = PlayableGraph.Create("Pup");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "Pup", animator);
            mixer = AnimationMixerPlayable.Create(graph, Clips.Length);
            output.SetSourcePlayable(mixer);
            for (int i = 0; i < Clips.Length; i++)
            {
                AnimationClip found = null;
                foreach (var c in clips) { var n = c.name.ToLowerInvariant(); if (n.EndsWith("|" + Clips[i]) || n == Clips[i]) { found = c; break; } }
                if (found == null && i == 0) { graph.Destroy(); return; }
                var pl = AnimationClipPlayable.Create(graph, found ?? clips[0]);
                graph.Connect(pl, 0, mixer, i);
                slots[Clips[i]] = i;
            }
            mixer.SetInputWeight(0, 1);
            graph.Play();
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }

        public void Play(string clip) { if (slots.ContainsKey(clip)) current = clip; }

        void Update()
        {
            if (Owner != null)
            {
                var o = Owner.position;
                var spot = o - Owner.forward * 0.6f + Owner.right * (1.05f * Side);
                var d = spot - transform.position; d.y = 0;
                float dist = d.magnitude;
                float speed = dist > 2.2f ? 5.5f : dist > 0.6f ? 2.2f : 0;
                if (speed > 0)
                {
                    transform.position += d.normalized * Mathf.Min(dist, speed * Time.deltaTime);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 8);
                    Play(speed > 3 ? "gallop" : "walk");
                    sniff = 0;
                }
                else
                {
                    sniff += Time.deltaTime;
                    Play(sniff > 2.5f ? "idle_2_headlow" : "idle");
                }
                if (dist > 12) transform.position = spot;   // never left behind (after a car ride)
                leash.enabled = true;
                leash.SetPosition(0, transform.position + transform.forward * 0.35f + Vector3.up * 0.5f);
                leash.SetPosition(1, o + Vector3.up * 0.95f + Owner.right * 0.25f * Side);
            }
            else
            {
                if (leash != null) leash.enabled = false;
                if (Roam != null)
                {
                    var d = Roam.Value - transform.position; float dist = new Vector2(d.x, d.z).magnitude;
                    if (dist > 0.25f)
                    {
                        transform.position = Vector3.MoveTowards(transform.position, Roam.Value, 2.1f * Time.deltaTime); d.y = 0;
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 6); Play("walk"); sniff = 0;
                    }
                    else Play((sniff += Time.deltaTime) > 0.8f ? "idle_2_headlow" : "idle");
                }
            }

            if (graph.IsValid())
                foreach (var kv in slots)
                    mixer.SetInputWeight(kv.Value, Mathf.MoveTowards(mixer.GetInputWeight(kv.Value), kv.Key == current ? 1 : 0, Time.deltaTime * 6));
        }
    }
}
