using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PocketPet
{
    /// Mochi, your Shiba: trots after you, naps, sniffs around the yard, runs for the ball,
    /// eats from the bowl and learns tricks. Has her own hunger, fun and love.
    public class Dog : MonoBehaviour
    {
        public Thing Spot { get; private set; }
        Home home;
        Sim owner;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        readonly Dictionary<string, int> slots = new Dictionary<string, int>();
        readonly List<AnimationClipPlayable> playables = new List<AnimationClipPlayable>();
        string current = "idle";
        static readonly string[] Clips = { "idle", "walk", "gallop", "eating", "idle_2", "jump_toidle", "idle_2_headlow" };

        List<Vector3> path = new List<Vector3>();
        float think;
        public bool Busy;                 // held still for an interaction
        float busyLeft;
        Vector3? fetchTo;
        bool fetchBack;
        public GameObject Ball;
        AudioSource voice;

        public static Dog Spawn(Transform parent, Home home, Sim owner, Vector3 at)
        {
            var go = new GameObject("Mochi");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var d = go.AddComponent<Dog>();
            d.home = home;
            d.owner = owner;
            var body = new GameObject("Body").transform;
            body.SetParent(go.transform, false);
            var prefab = Resources.Load<GameObject>("Packs/Animals/ShibaInu");
            if (prefab != null)
            {
                var m = Instantiate(prefab, body);
                Catalog.Fit(body, m.transform, new Vector3(0.45f, 0.62f, 0.95f), true);
                foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                m.name = "ShibaInu";
                Fur.Grow(m, 0.026f, zone => Shapes.Hex(zone == "Main" ? "#C98A4B" : "#F1E6D3"), CoatLength);
                d.SetUpAnimation(m);
            }
            else Shapes.Ball(body, new Vector3(0, 0.3f, 0), 0.5f, Shapes.Mat(Shapes.Hex("#E0A060")), "Stand-in");
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.35f, 0); col.size = new Vector3(0.6f, 0.7f, 1.1f);
            d.Spot = go.AddComponent<Thing>();
            d.Spot.Id = "mochi";
            d.Spot.Title = "Mochi";
            d.Spot.Dynamic = true;
            d.Spot.Follow = go.transform;
            d.Spot.Refresh();
            d.voice = go.AddComponent<AudioSource>();
            d.voice.playOnAwake = false;
            d.Ball = Shapes.Ball(parent, Vector3.zero, 0.16f, Shapes.Mat(Shapes.Hex("#C8E04A"), 0.2f), "Tennis ball");
            d.Ball.SetActive(false);
            return d;
        }

        /// A Shiba's coat: a thick ruff and tail, short on the legs, velvet on the ears.
        static float CoatLength(string bone)
        {
            if (bone.StartsWith("Ear")) return 0.28f;
            if (bone.StartsWith("Tail")) return 1.9f;
            if (bone.StartsWith("Neck") || bone == "Torso3") return 1.35f;
            if (bone.StartsWith("Head")) return 0.75f;
            if (bone.StartsWith("FF") || bone.StartsWith("IK") || bone.Contains("LowerLeg")) return 0.35f;
            if (bone.Contains("UpperLeg")) return 0.7f;
            return 1;
        }

        void SetUpAnimation(GameObject model)
        {
            var animator = model.GetComponentInChildren<Animator>() ?? model.AddComponent<Animator>();
            animator.applyRootMotion = false;
            var clips = Resources.LoadAll<AnimationClip>("Packs/Animals/ShibaInu");
            if (clips.Length == 0) return;
            graph = PlayableGraph.Create("Mochi");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "Mochi", animator);
            mixer = AnimationMixerPlayable.Create(graph, Clips.Length);
            output.SetSourcePlayable(mixer);
            for (int i = 0; i < Clips.Length; i++)
            {
                AnimationClip found = null;
                foreach (var c in clips) { var n = c.name.ToLowerInvariant(); if (n.EndsWith("|" + Clips[i]) || n == Clips[i]) { found = c; break; } }
                if (found == null && i == 0) { graph.Destroy(); return; }
                var p = AnimationClipPlayable.Create(graph, found ?? clips[0]);
                graph.Connect(p, 0, mixer, i);
                playables.Add(p);
                slots[Clips[i]] = i;
            }
            mixer.SetInputWeight(0, 1);
            graph.Play();
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }

        void Play(string clip, bool restart = false)
        {
            if (!slots.ContainsKey(clip) || (clip == current && !restart)) return;
            current = clip;
            if (restart) playables[slots[clip]].SetTime(0);
        }

        // ---------- Riding along in the passenger seat ----------

        Transform rideOn, ridePerch;
        Transform bodyT;
        void ShowBody(bool on)
        {
            if (bodyT == null) bodyT = transform.Find("Body");
            if (bodyT != null && bodyT.gameObject.activeSelf != on) bodyT.gameObject.SetActive(on);
            var col = GetComponent<Collider>();
            if (col != null && col.enabled != on) col.enabled = on;
        }
        float rideY, hop = 1;
        Vector3 hopFrom, landAt;
        bool landing;
        public bool Riding => rideOn != null;

        HouseGrid indoor;                 // a grid other than home's (the villa) while Mochi is in there
        HouseGrid G => indoor ?? home.Grid;
        public bool Indoors => indoor != null;

        /// Comes inside another house with you.
        public void GoInside(HouseGrid grid, Vector3 at)
        {
            rideOn = null; landing = false; hop = 1;
            ShowBody(true);
            indoor = grid;
            path.Clear(); fetchTo = null; eatAt = null; Busy = false;
            if (Ball != null) Ball.SetActive(false);
            transform.position = new Vector3(at.x, 0, at.z);
            think = 0.6f;
            Play("idle");
        }

        /// Leaves that house with you.
        public void GoOutside(Vector3 at)
        {
            indoor = null;
            path.Clear(); fetchTo = null; eatAt = null; Busy = false;
            transform.position = new Vector3(at.x, 0, at.z);
            think = 0.6f;
        }

        /// Hops in through the passenger door and rides along inside the car, out of sight
        /// (he used to ride on the roof, which looked like a glitch).
        /// On a dirt bike there is no inside: perch is the back of the seat, and he sits there in plain sight.
        public void Ride(Transform car, Transform perch = null)
        {
            rideOn = car; ridePerch = perch;
            rideY = 0.45f;
            hopFrom = transform.position;
            hop = 0;
            landing = false;
            ShowBody(true);
            path.Clear();
            fetchTo = null; eatAt = null; Busy = false;
            if (Ball != null) Ball.SetActive(false);
            Play("jump_toidle", true);
            Bark();
        }

        /// Called once the bike under him has moved and leaned this frame.
        public void HoldOn()
        {
            if (rideOn == null || ridePerch == null || hop < 1) return;
            transform.SetPositionAndRotation(ridePerch.position, ridePerch.rotation);
        }

        /// Hops out of the passenger side and trots over next to you.
        public void HopDown(Vector3 at)
        {
            if (rideOn == null) return;
            var car = rideOn;
            rideOn = null;
            hopFrom = car.position + car.right * 1.2f;
            hopFrom.y = 0;
            transform.position = hopFrom;
            transform.rotation = Quaternion.LookRotation(car.right);
            ShowBody(true);
            landAt = new Vector3(at.x, 0, at.z);
            hop = 0;
            landing = true;
            Play("jump_toidle", true);
        }

        bool RideTick()
        {
            if (rideOn == null && !landing) { ShowBody(true); return false; }   // also covers a car that vanished under him
            hop = Mathf.Min(1, hop + Time.deltaTime * 2.2f);
            float arc = Mathf.Sin(hop * Mathf.PI) * 0.6f;
            if (rideOn != null)
            {
                // First half: hop to the passenger door. Then he is inside, so hide him and keep him on the seat.
                var door = rideOn.position + rideOn.right * 1.2f; door.y = 0;
                var seat = rideOn.position + rideOn.rotation * new Vector3(0.4f, rideY, 0.1f);
                if (ridePerch != null)
                {
                    // Up onto the seat behind you, then he holds on back there.
                    bool up = hop >= 1;
                    transform.position = up ? ridePerch.position : Vector3.Lerp(hopFrom, ridePerch.position, hop) + Vector3.up * arc;
                    transform.rotation = Quaternion.Slerp(transform.rotation, ridePerch.rotation, up ? 1 : hop);
                    if (up) Play("idle");
                    return true;
                }
                if (hop < 1)
                {
                    transform.position = Vector3.Lerp(hopFrom, door, hop) + Vector3.up * arc;
                    var d = door - hopFrom; d.y = 0;
                    if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
                    return true;
                }
                ShowBody(false);
                transform.position = seat;
                transform.rotation = rideOn.rotation;
                return true;
            }
            transform.position = Vector3.Lerp(hopFrom, landAt, hop) + Vector3.up * arc;
            if (hop >= 1) { landing = false; transform.position = landAt; think = 0.5f; Play("idle"); }
            return true;
        }

        /// You're on a bike: Mochi gallops along beside the back wheel.
        bool RunAlong()
        {
            if (owner == null || owner.Bike == null || indoor != null) return false;
            path.Clear(); fetchTo = null; eatAt = null; Busy = false;
            var o = owner.transform;
            var to = o.position - o.right * 1.1f - o.forward * 0.9f; to.y = 0;
            if (Town.I != null && !Town.I.Walkable(to)) { to = o.position - o.forward * 1.6f; to.y = 0; }
            var d = to - transform.position; d.y = 0;
            float far = d.magnitude;
            if (far > 30) { transform.position = to; return true; }
            float pace = Mathf.Min(far * 3f, 16);
            if (far > 0.15f)
            {
                transform.position += d.normalized * Mathf.Min(far, pace * Time.deltaTime);
                var face = far > 1.5f ? d : o.forward;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(face), Time.deltaTime * 8);
            }
            Play(owner.Bike.Speed > 2.4f || pace > 3 ? "gallop" : owner.Bike.Speed > 0.3f || pace > 0.5f ? "walk" : "idle");
            return true;
        }

        // ---------- Orders from interactions ----------

        public void HoldStill(float seconds, Vector3 face)
        {
            Busy = true;
            busyLeft = seconds;
            path.Clear();
            var d = face - transform.position; d.y = 0;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
        }

        /// Running at somebody he hasn't seen for three months.
        public void Gallop() { Play("gallop"); }

        public void Release() { Busy = false; busyLeft = 0; }

        public void Trick() { Play("jump_toidle", true); Bark(); }

        public void Fetch(Vector3 throwFrom)
        {
            var target = throwFrom + owner.transform.forward * 6f;
            var c = G.NearestWalkable(HouseGrid.ToCell(target), HouseGrid.ToCell(throwFrom));
            fetchTo = HouseGrid.ToWorld(c);
            fetchBack = false;
            Ball.SetActive(true);
            Ball.transform.position = fetchTo.Value + Vector3.up * 0.08f;
            Busy = false;
            PathTo(fetchTo.Value);
            Bark();
        }

        public void EatFromBowl(Vector3 bowl)
        {
            Busy = false;
            PathTo(bowl + new Vector3(0, 0, 0.55f));
            eatAt = bowl;
        }

        Vector3? eatAt;
        float eating;

        public void Bark()
        {
            var clip = Resources.Load<AudioClip>("PocketPet/Places/bark_" + "abcdef"[Random.Range(0, 6)]);
            if (clip == null) return;
            voice.pitch = Random.Range(1.08f, 1.2f);   // a small dog
            voice.PlayOneShot(clip, 0.45f);
        }

        void PathTo(Vector3 target)
        {
            path.Clear();
            var cells = G.FindPath(HouseGrid.ToCell(transform.position), HouseGrid.ToCell(target));
            for (int i = 1; i < cells.Count; i++) path.Add(HouseGrid.ToWorld(cells[i]) + new Vector3(Random.Range(-0.2f, 0.2f), 0, Random.Range(-0.2f, 0.2f)));
            if (path.Count > 0) path[path.Count - 1] = target;
        }

        void Update()
        {
            if (graph.IsValid())
                for (int i = 0; i < playables.Count; i++)
                {
                    float w = slots.TryGetValue(current, out var c) && c == i ? 1 : 0;
                    mixer.SetInputWeight(i, Mathf.MoveTowards(mixer.GetInputWeight(i), w, Time.deltaTime * 6));
                }
            Spot.Refresh();
            if (RideTick()) return;
            if (RunAlong()) return;

            if (Busy)
            {
                busyLeft -= Time.deltaTime;
                if (busyLeft <= 0) Busy = false;
                if (current == "walk" || current == "gallop") Play("idle");
                return;
            }

            if (eatAt.HasValue && path.Count == 0)
            {
                Play("eating");
                var d = eatAt.Value - transform.position; d.y = 0;
                if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 6);
                eating += Time.deltaTime;
                if (eating > 6) { eatAt = null; eating = 0; }
                return;
            }

            if (fetchTo.HasValue && path.Count == 0)
            {
                if (!fetchBack) { fetchBack = true; Ball.SetActive(false); PathTo(owner.transform.position + owner.transform.forward * 0.9f); }
                else { fetchTo = null; Play("jump_toidle", true); Bark(); }
            }

            think -= Time.deltaTime;
            if (path.Count == 0 && think <= 0 && !fetchTo.HasValue)
            {
                think = Random.Range(2.5f, 6f);
                float far = (owner.transform.position - transform.position).magnitude;
                if (far > 4.5f || (owner.Moving && far > 2.5f))
                {
                    var side = Quaternion.Euler(0, Random.Range(-60, 60), 0) * -owner.transform.forward;
                    PathTo(owner.transform.position + side * 1.3f);
                    think = 1f;
                }
                else if (Random.value < 0.45f)
                {
                    var c = HouseGrid.ToCell(transform.position) + new Vector2Int(Random.Range(-3, 4), Random.Range(-3, 4));
                    if (G.Walkable(c)) PathTo(HouseGrid.ToWorld(c));
                }
                else Play(Random.value < 0.5f ? "idle_2" : "idle_2_headlow");
            }

            if (path.Count > 0)
            {
                var target = path[0];
                var d = target - transform.position; d.y = 0;
                bool hurry = fetchTo.HasValue || (owner.transform.position - transform.position).magnitude > 5;
                float speed = hurry ? 4.2f : 1.6f;
                float move = speed * Time.deltaTime;
                if (d.magnitude <= move) { transform.position = new Vector3(target.x, 0, target.z); path.RemoveAt(0); }
                else transform.position += d.normalized * move;
                if (d.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 8);
                Play(hurry ? "gallop" : "walk");
                if (fetchBack && fetchTo.HasValue) Ball.SetActive(false);
            }
            else
            {
                if (current == "walk" || current == "gallop") Play("idle");
                // Keep an eye on you: turn toward you now and then while you're close.
                var toOwner = owner.transform.position - transform.position; toOwner.y = 0;
                if (toOwner.magnitude < 4.5f && toOwner.magnitude > 0.6f && (current == "idle" || current == "idle_2"))
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toOwner), Time.deltaTime * 2.2f);
            }
        }
    }
}
