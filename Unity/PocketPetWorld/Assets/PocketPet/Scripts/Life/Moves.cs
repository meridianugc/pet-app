using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PocketPet
{
    /// How a fighter really moves: gun up and stepping forward, back or sideways without turning, crouched walking the
    /// same four ways, down on a knee, flat on the ground, thrown back by a hit. The movements live in
    /// Resources/Packs/People/Moves_M and Moves_F (Tools/people/moves) and everybody shares them. GunPose says how low
    /// somebody is and where they're going; this turns that into which movements play and how much of each.
    public partial class Avatar
    {
        /// How low (0 standing, 1 crouched), how much on one knee, how far into a slide, and gun up or not.
        public float Low, Knee, Skid;
        public bool Ready;
        /// Which way they're going, in the world, a little smoothed.
        public Vector3 Going;
        /// How much of the crouch the movements already show, and how much of a flat-out run is in there: what's left is up to GunPose.
        public float LowShown { get; private set; }
        public float RunShown { get; private set; } = 1;
        /// Do the new movements have the legs right now?
        public bool Stanced { get; private set; }

        static readonly Dictionary<string, AnimationClip>[] shared = new Dictionary<string, AnimationClip>[2];
        /// Test switch: the old way (one walk, hips let down).
        public static bool OldMoves;

        static Dictionary<string, AnimationClip> Shared(bool female)
        {
            int k = female ? 1 : 0;
            if (shared[k] != null) return shared[k];
            var all = shared[k] = new Dictionary<string, AnimationClip>();
            foreach (var c in Resources.LoadAll<AnimationClip>("Packs/People/Moves_" + (female ? "F" : "M"))) all[Short(c.name)] = c;
            return all;
        }
        static string Short(string n) => n.Substring(n.LastIndexOf('|') + 1).ToLowerInvariant();
        /// How many movements there are for them (the test looks).
        public int MoveCount => Shared(Female).Count;

        /// The input a movement plays on. Only what somebody really does gets a place: most people never need more than three.
        int Slot(string name)
        {
            if (slots.TryGetValue(name, out int at)) return at;
            AnimationClip clip = null;
            if (own != null) foreach (var c in own) if (Short(c.name) == name) { clip = c; break; }
            if (clip == null && Real && !Shared(Female).TryGetValue(name, out clip)) clip = null;
            if (clip == null) return slots[name] = -1;
            var p = AnimationClipPlayable.Create(graph, clip); p.SetApplyFootIK(false);
            at = playables.Count; if (mixer.GetInputCount() <= at) mixer.SetInputCount(at + 1);
            bool running = at > 0 && !Limp && !asleep && anim != null && anim.enabled; if (running) Straight();
            graph.Connect(p, 0, mixer, at); mixer.SetInputWeight(at, 0); if (running) graph.Evaluate(0);
            playables.Add(p); goal.Add(0); shown.Add(0); return slots[name] = at;
        }

        AnimationClip[] own;
        readonly List<float> goal = new List<float>();
        float beat;                       // where in the stride, 0..1: every direction steps in time

        // How far one full stride goes, in meters, for somebody of our height.
        static readonly string[] aimWays = { "aimf", "aimb", "aiml", "aimr" }, lowWays = { "lowf", "lowb", "lowl", "lowr" };
        static readonly float[] aimFar = { 1.26f, 1.11f, 0.83f, 0.83f }, lowFar = { 1.0f, 1.0f, 0.69f, 0.69f };
        readonly float[] ways = new float[4];

        void Put(string name, float w) { if (w <= 0.0005f) return; int i = Slot(name); if (i >= 0) goal[i] += w; }

        /// Fills in how much of each movement they should show. False: nothing special, the plain clip plays.
        bool Stance(float dt)
        {
            Stanced = false;
            if (floor != null && Real && !Limp && !OldMoves)
            {
                int on = Slot(floor);
                if (on >= 0) { goal[on] = 1; var q = playables[on]; q.SetSpeed(0); q.SetTime(floorAt * q.GetAnimationClip().length); return Stanced = true; }
            }
            if (OldMoves || !Real || Limp || !(Ready || Low > 0.01f || Skid > 0.01f)) return false;
            if (current != "idle" && current != "walk" && current != "run" && current != "shoot_onehanded") return false;
            if (Shared(Female).Count == 0) return false;
            var v = Quaternion.Inverse(transform.rotation) * Going; v.y = 0; float speed = v.magnitude;
            float go = Mathf.Clamp01((speed - 0.12f) / 0.45f), low = Mathf.Clamp01(Low), slide = Mathf.Clamp01(Skid), up = (1 - low) * (1 - slide), down = low * (1 - slide);
            // Fast is a run whichever way: nobody sidesteps at four meters a second.
            float fast = Mathf.Clamp01((speed - 2.5f) / 0.6f);
            float all = Mathf.Abs(v.x) + Mathf.Abs(v.z); if (all < 1e-4f) { v = Vector3.forward; all = 1; }
            ways[0] = Mathf.Max(0, v.z) / all; ways[1] = Mathf.Max(0, -v.z) / all; ways[2] = Mathf.Max(0, -v.x) / all; ways[3] = Mathf.Max(0, v.x) / all;
            if (Ready)
            {
                Put("aim", up * (1 - go)); Put("run", up * go * fast);
                for (int i = 0; i < 4; i++) Put(aimWays[i], up * go * (1 - fast) * ways[i]);
            }
            else Put(current, up);
            Put("low", down * (1 - go) * (1 - Knee)); Put("kneel", down * (1 - go) * Knee);
            for (int i = 0; i < 4; i++) Put(lowWays[i], down * go * ways[i]);
            Put("slide", slide);
            // One beat for all of them, as fast as the ground goes by.
            float far = 0; for (int i = 0; i < 4; i++) far += ways[i] * Mathf.Lerp(aimFar[i], lowFar[i], low);
            beat = Mathf.Repeat(beat + dt * Mathf.Clamp(speed / Mathf.Max(0.3f, far), 0.35f, 2.6f), 1);
            InTime(aimWays); InTime(lowWays);
            if (slots.TryGetValue("run", out int r) && r >= 0 && Ready && playables[r].GetSpeed() != 0) playables[r].SetSpeed(Mathf.Clamp(speed / 3.6f, 0.75f, 1.35f) * (Backward ? -1 : 1));
            return Stanced = true;
        }

        string floor; float floorAt;
        /// Going down, lying there, getting up: that movement, this far along (0..1). Null when they're back on their feet.
        public void OnFloor(string name, float along) { floor = name; floorAt = Mathf.Clamp(along, 0, 0.999f); }
        public bool Floored => floor != null;

        void InTime(string[] names)
        {
            foreach (var n in names)
            {
                if (!slots.TryGetValue(n, out int i) || i < 0 || goal[i] <= 0 && mixer.GetInputWeight(i) <= 0) continue;
                var p = playables[i]; p.SetSpeed(0); p.SetTime(beat * p.GetAnimationClip().length);
            }
        }

        // ---------- Hits, throws: over the top of whatever they were doing ----------

        string act; float actAt = -9, actLong, actMost;
        /// Plays once over everything else and lets go again. Weaker when they're down behind something.
        public void React(string name, float most = 0.9f, float rate = 1)
        {
            if (!graph.IsValid() || Limp || OldMoves) return;
            int i = Slot(name); if (i < 0) return;
            var p = playables[i]; p.SetTime(0); p.SetSpeed(rate); act = name; actAt = Time.time; actLong = p.GetAnimationClip().length / rate; actMost = most * (1 - 0.75f * Mathf.Clamp01(Low));
        }
        public bool Reacting => act != null && Time.time - actAt < actLong;

        float ActNow(out int slot)
        {
            slot = -1; if (act == null) return 0;
            float t = Time.time - actAt; if (t >= actLong || !slots.TryGetValue(act, out slot) || slot < 0) { act = null; slot = -1; return 0; }
            return actMost * Mathf.Min(Mathf.Clamp01(t / 0.05f), Mathf.SmoothStep(0, 1, Mathf.Clamp01((actLong - t) / 0.22f)));
        }

        /// Eases every movement toward how much of it should show.
        void Blend(float dt, bool stance)
        {
            float a = ActNow(out int over), sum = 0, step = dt * (stance ? Mathf.Max(Fade, 9) : Fade);
            for (int i = 0; i < playables.Count; i++) { if (i == over) continue; shown[i] = Mathf.MoveTowards(shown[i], goal[i], step); sum += shown[i]; }
            float k = sum > 1e-4f ? (1 - a) / sum : 0, low = 0, run = 0;
            for (int i = 0; i < playables.Count; i++) { float w = i == over ? a : shown[i] * k; if (i == over) shown[i] = 0; if (w != mixer.GetInputWeight(i)) mixer.SetInputWeight(i, w); }
            float Of(string n) => slots.TryGetValue(n, out int i) && i >= 0 && i != over ? shown[i] * k : 0;
            foreach (var n in lowWays) low += Of(n);
            low += Of("low") + Of("kneel") + Of("slide"); run = Of("run") + Of("walk"); LowShown = floor != null ? 1 : low; RunShown = stance ? Mathf.Clamp01(run) : 1;
        }
        readonly List<float> shown = new List<float>();

        // ---------- Nobody's looking ----------

        SkinnedMeshRenderer[] skins; float unseen; bool asleep; GunPose legs;
        /// People no camera saw for a while hold still inside: they keep walking where they go, but nobody works out their knees.
        public bool Asleep => asleep;
        public static bool NeverSleep; public static int Sleeping;

        bool Rest(float dt)
        {
            bool seen = NeverSleep || Limp || Player == transform;
            if (!seen)
            {
                if (skins == null) skins = GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach (var s in skins) { if (s == null) { skins = null; seen = true; break; } if (s.isVisible) { seen = true; break; } }
                if (!seen && legs == null) TryGetComponent(out legs);
                if (!seen && legs != null && (legs.Strafe || legs.Crouch > 0 || legs.Climb >= 0)) seen = true;      // somebody in a fight can be hit from behind a corner
            }
            unseen = seen ? 0 : unseen + dt;
            bool want = unseen > 0.6f && act == null && anim != null && !loopOnceBusy && (asleep || Plain());
            if (want != asleep)
            {
                asleep = want; Sleeping += want ? 1 : -1; if (!want) Straight(); anim.enabled = !want;
                if (want) graph.Stop(); else graph.Play();
            }
            return asleep;
        }
        /// Only people with nothing special done to their bones by somebody else: those turn on top of what the clip does every
        /// frame, and would wind up like a spring without it.
        bool Plain()
        {
            foreach (var m in GetComponents<MonoBehaviour>())
                if (m != null && m.enabled && !(m is Avatar || m is GunPose || m is Gesture || m is BodyParts || m is Stroller || m is Scared || m is BloodFeet || m is Keeper || m is Thing || m is WoundHands || m is WoundPose { Idle: true })) { unseen = 0; return false; }
            return true;
        }
        /// Sitting down, getting up, picking something up: that finishes first, seen or not.
        bool loopOnceBusy => current != "idle" && current != "walk" && current != "run" && current != "walk_carry";
        /// Somebody's about to do something with this body: seen or not, it moves again.
        public void Rouse() { unseen = 0; if (!asleep) return; Straight(); Wake(); if (!Limp && graph.IsValid()) graph.Play(); }

        // The animator takes whatever shape the bones are in when it starts, or when a new movement is added, for how this
        // body is built. Somebody hit or bent at that moment stayed bent for good: so it always starts from straight.
        readonly List<(Transform bone, Vector3 at, Quaternion turn)> built = new List<(Transform, Vector3, Quaternion)>();
        void Learn(GameObject model)
        {
            built.Clear(); var seen = new HashSet<Transform>();
            foreach (var s in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) foreach (var b in s.bones) if (b != null && seen.Add(b)) built.Add((b, b.localPosition, b.localRotation));
            foreach (var t in model.GetComponentsInChildren<Transform>()) if (t.name == "Hips" && t.parent != null && t.parent != model.transform && seen.Add(t.parent)) built.Add((t.parent, t.parent.localPosition, t.parent.localRotation));
        }
        void Straight() { if (Limp) return; foreach (var (b, at, turn) in built) if (b != null) { b.localPosition = at; b.localRotation = turn; } }

        void Wake() { if (!asleep) return; asleep = false; Sleeping--; unseen = 0; if (anim != null) anim.enabled = !Limp; }
    }
}
