using UnityEngine;

namespace PocketPet
{
    /// How a wounded or frightened person holds themselves, on top of whatever clip is playing: limping, down on one
    /// knee, bent over a wound, sitting against something, crawling, kneeling with their hands up, or curled up small.
    /// The body comes first (order 52, before the arms that hold a gun); WoundHands does the hands afterward.
    [DefaultExecutionOrder(52)]
    public class WoundPose : MonoBehaviour
    {
        public enum Shape { None, Knee, Kneel, Sit, Crawl }
        public enum Hands { Free, Clutch, Up, Plead, Head, Brace, Grab }

        public Shape Now;
        public Hands Arms;
        public float Limp;              // 0..1
        public int Bad = 1;             // the hurt leg: 0 left, 1 right
        public float Bend;              // 0..1, folded over a wound
        public float Speed = 4;         // how quickly the shape comes (1 / seconds)
        public float Droop;             // 0..1, the head hanging
        public float Arch;              // 0..1, pulled back off balance, chin up
        /// What both hands hang on to (Hands.Grab): the arm of whoever has them.
        public Transform GrabOn;
        /// Where they were hit, in the space of the bone that was hit. The free hand goes here.
        public Transform WoundOn; public Vector3 WoundAt;
        /// Pinned on this hand's side only (0 left, 1 right, -1 both hands free): the other one holds a gun.
        public int Busy = -1;

        Avatar body;
        Transform bound, root;
        internal Transform hips, abdomen, torso, neck, head;
        internal readonly Transform[] thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2], upper = new Transform[2], lower = new Transform[2], fist = new Transform[2];
        Vector3 wasAt, setAt; Quaternion wasTurn, setTurn;
        bool moved;
        float amount, jolt, gait;
        Vector3 joltDir, last;
        Shape shown;

        public bool Real => body != null && body.Real && !body.Limp;
        /// How far into the shape they are.
        public float Amount => amount;
        /// Whether the hands may do something: the pose has a say in them.
        internal float K => Mathf.SmoothStep(0, 1, amount);
        internal Shape Shown => shown;
        /// Nothing left to hold: they may rest while nobody looks.
        public bool Idle => Now == Shape.None && shown == Shape.None && Arms == Hands.Free && jolt < 0.02f && Limp < 0.01f && Bend < 0.01f && Droop < 0.01f && Arch < 0.01f && !moved;
        internal float Crawled { get; private set; }

        public static WoundPose On(Avatar a)
        {
            var p = a.GetComponent<WoundPose>();
            if (p == null) { p = a.gameObject.AddComponent<WoundPose>(); p.body = a; p.last = a.transform.position; a.gameObject.AddComponent<WoundHands>().Pose = p; BonesBack.On(a.gameObject); }
            a.Rouse(); return p;
        }

        public static void Off(Avatar a)
        {
            if (a == null || !a.TryGetComponent<WoundPose>(out var p)) return;
            p.Now = Shape.None; p.Arms = Hands.Free; p.Limp = p.Bend = p.Droop = p.Arch = 0; p.GrabOn = null; p.Busy = -1; p.WoundOn = null;
        }

        /// A bullet going in: the body jerks away from it and comes back.
        public void Jolt(Vector3 dir, float power) { joltDir = dir; joltDir.y = 0; joltDir.Normalize(); jolt = Mathf.Min(1.5f, jolt + power); }

        bool Bind()
        {
            if (body.Body == null) return false;
            if (body.Body == bound) return root != null;
            bound = body.Body; root = null; moved = false;
            foreach (var t in bound.GetComponentsInChildren<Transform>())
            {
                int s = t.name.EndsWith(".R") ? 1 : 0;
                switch (t.name)
                {
                    case "Hips": hips = t; root = t.parent; break;
                    case "Abdomen": abdomen = t; break;
                    case "Torso": torso = t; break;
                    case "Neck": neck = t; break;
                    case "Head": head = t; break;
                    case "UpperLeg.L": case "UpperLeg.R": thigh[s] = t; break;
                    case "LowerLeg.L": case "LowerLeg.R": shin[s] = t; break;
                    case "Foot.L": case "Foot.R": foot[s] = t; break;
                    case "UpperArm.L": case "UpperArm.R": upper[s] = t; break;
                    case "LowerArm.L": case "LowerArm.R": lower[s] = t; break;
                    case "Fist.L": case "Fist.R": fist[s] = t; break;
                }
            }
            for (int s = 0; s < 2; s++) if (thigh[s] == null || shin[s] == null || foot[s] == null || upper[s] == null || lower[s] == null || fist[s] == null) root = null;
            if (abdomen == null || torso == null || head == null) root = null;
            bones = root == null ? null : new[] { abdomen, torso, neck != null ? neck : torso, head, thigh[0], thigh[1], shin[0], shin[1], foot[0], foot[1], upper[0], upper[1], lower[0], lower[1], fist[0], fist[1] };
            return root != null;
        }

        // Every bone this turns goes back before the animator looks again. It sometimes takes the shape it finds for how
        // the body is built (switched on again, a new movement), and then a shove bent them for good.
        Transform[] bones; readonly Quaternion[] plain = new Quaternion[16], bent = new Quaternion[16];
        void Unbend(bool keep) { if (bones == null) return; for (int i = 0; i < 16; i++) if (bones[i] != null) { if (keep) bent[i] = bones[i].localRotation; bones[i].localRotation = plain[i]; } }

        void OnDisable()
        {
            if (moved && root != null && body != null && !body.Limp) { Unbend(false); if (TryGetComponent<BonesBack>(out var all)) all.Restore(); root.localPosition = wasAt; root.localRotation = wasTurn; moved = undone = false; }
        }

        /// Clips that don't move the hips would let them creep: put back what was changed last frame.
        void Update()
        {
            if (!moved || root == null || body.Limp) return;
            moved = false; undone = true; Unbend(true);
            if (root.localPosition == setAt) root.localPosition = wasAt;
            if (root.localRotation == setTurn) root.localRotation = wasTurn;
        }

        bool undone;
        /// Going limp right now: the body falls from the shape it's in, not from standing.
        public void Keep() { if (root != null && undone) { root.localPosition = setAt; root.localRotation = setTurn; if (bones != null) for (int i = 0; i < 16; i++) if (bones[i] != null) bones[i].localRotation = bent[i]; moved = true; undone = false; } }
        /// Back on their feet after lying there.
        public void Stand() { if (root != null && moved) { Unbend(false); root.localPosition = wasAt; root.localRotation = wasTurn; } moved = undone = false; amount = 0; shown = Shape.None; }

        void LateUpdate()
        {
            undone = false;
            float dt = Time.deltaTime;
            var step = transform.position - last; step.y = 0; last = transform.position;
            float speed = dt > 1e-4f ? Mathf.Min(step.magnitude / dt, 6) : 0;
            // From one shape to another goes through standing only when there's no closer way.
            if (Now != shown) { if (shown == Shape.None || amount <= 0.02f) { shown = Now; amount = 0; } else amount = Mathf.MoveTowards(amount, 0, dt * Speed * 2); }
            else amount = Mathf.MoveTowards(amount, shown == Shape.None ? 0 : 1, dt * Speed);
            jolt *= Mathf.Exp(-dt * 7);
            Crawled = Mathf.Repeat(Crawled + (shown == Shape.Crawl ? speed * dt / 0.62f : 0), 1);
            if (!Real || body.Asleep || !Bind() || body.Body.localRotation != Quaternion.identity) return;
            if (amount <= 0.001f && Limp < 0.01f && Bend < 0.01f && jolt < 0.02f && Droop < 0.01f && Arch < 0.01f) return;

            var fwd = transform.forward; var right = transform.right; var up = Vector3.up; float ground = transform.position.y;
            wasAt = root.localPosition; wasTurn = root.localRotation; for (int i = 0; i < 16; i++) if (bones[i] != null) plain[i] = bones[i].localRotation;
            float k = K;

            if (Limp > 0.01f && shown == Shape.None)
            {
                // The hurt leg takes the weight for as short as it can: the body dips and tips over it, then hops off.
                int good = 1 - Bad;
                float bearing = Mathf.Clamp01((foot[good].position.y - foot[Bad].position.y) * 11);
                float idle = speed < 0.2f ? 0.35f : 0;
                gait = Mathf.Lerp(gait, Mathf.Max(bearing, idle), 1 - Mathf.Exp(-dt * 14));
                var a = foot[0].position; var b = foot[1].position; Quaternion ra = foot[0].rotation, rb = foot[1].rotation;
                root.position += (Vector3.down * 0.085f * gait + right * (Bad == 1 ? -1 : 1) * 0.045f * gait) * Limp;
                // It swings stiff and short.
                var bad = Bad == 0 ? a : b; float ahead = Vector3.Dot(bad - transform.position, fwd); bad -= fwd * ahead * 0.35f * Limp;
                if (Bad == 0) a = bad; else b = bad;
                GunHold.Reach(thigh[0], shin[0], foot[0], a, fwd - right * 0.15f); GunHold.Reach(thigh[1], shin[1], foot[1], b, fwd + right * 0.15f);
                foot[0].rotation = ra; foot[1].rotation = rb;
                Turn(abdomen, fwd, (Bad == 1 ? 1 : -1) * 9 * gait * Limp); Turn(abdomen, right, 11 * Limp);
                if (neck != null) Turn(neck, right, -8 * Limp);
            }

            switch (shown)
            {
                case Shape.Knee:
                case Shape.Kneel:
                {
                    // The hips come down until the knees are on the ground.
                    bool both = shown == Shape.Kneel;
                    float high = (thigh[0].position - shin[0].position).magnitude + 0.07f;
                    root.position += Vector3.down * Mathf.Max(0, hips.position.y - ground - high - (both ? 0 : 0.02f)) * k;
                    for (int s = 0; s < 2; s++)
                    {
                        float side = s == 0 ? -1 : 1; bool down = both || s == Bad;
                        var goal = down ? thigh[s].position - fwd * 0.36f + right * side * 0.02f : thigh[s].position + fwd * 0.36f + right * side * 0.06f; goal.y = ground + (down ? 0.07f : 0.09f);
                        var turn = foot[s].rotation;
                        GunHold.Reach(thigh[s], shin[s], foot[s], Vector3.Lerp(foot[s].position, goal, k), down ? fwd * 0.4f + Vector3.down : fwd + up * 0.4f);
                        foot[s].rotation = down ? Quaternion.AngleAxis(62 * k, right) * turn : turn;
                    }
                    Turn(abdomen, right, (both ? 4 : 14) * k);
                    break;
                }
                case Shape.Sit:
                {
                    // On the ground, back against something, one leg out and the other half bent.
                    root.position += (Vector3.down * Mathf.Max(0, hips.position.y - ground - 0.13f) + fwd * 0.10f) * k;
                    for (int s = 0; s < 2; s++)
                    {
                        float side = s == 0 ? -1 : 1; bool bent = s != Bad;
                        var goal = hips.position + fwd * (bent ? 0.50f : 0.80f) + right * side * (bent ? 0.17f : 0.21f); goal.y = ground + 0.08f;
                        var turn = foot[s].rotation;
                        GunHold.Reach(thigh[s], shin[s], foot[s], Vector3.Lerp(foot[s].position, goal, k), up + right * side * (bent ? 0.35f : 0.9f));
                        foot[s].rotation = Quaternion.AngleAxis((bent ? -8 : -62) * k, right) * Quaternion.AngleAxis(side * (bent ? 6 : 24) * k, up) * turn;
                    }
                    Turn(abdomen, right, -17 * k); if (neck != null) Turn(neck, right, 13 * k);
                    break;
                }
                case Shape.Crawl:
                {
                    // Flat out, up on the elbows, dragging the bad leg.
                    var pivot = hips.position; float yaw = Mathf.Sin(Crawled * Mathf.PI * 2);
                    root.RotateAround(pivot, right, 83 * k); root.RotateAround(pivot, up, 7 * yaw * k);
                    root.position += (Vector3.down * Mathf.Max(0, hips.position.y - ground - 0.15f)) * k;
                    Turn(abdomen, right, -13 * k); Turn(torso, right, -13 * k); if (neck != null) Turn(neck, right, -30 * k); Turn(head, right, -14 * k);
                    for (int s = 0; s < 2; s++)
                    {
                        float side = s == 0 ? -1 : 1, push = s == Bad ? 0 : Mathf.Max(0, Mathf.Sin(Crawled * Mathf.PI * 2 + 0.6f));
                        var goal = thigh[s].position - fwd * Mathf.Lerp(0.80f, 0.40f, push) + right * side * (0.06f + 0.12f * push); goal.y = ground + 0.08f;
                        GunHold.Reach(thigh[s], shin[s], foot[s], Vector3.Lerp(foot[s].position, goal, k), right * side + up * 0.1f);
                    }
                    break;
                }
            }
            if (Bend > 0.01f) { Turn(abdomen, right, 30 * Bend); Turn(torso, right, 9 * Bend); if (neck != null) Turn(neck, right, -12 * Bend); }
            if (jolt > 0.02f)
            {
                var axis = Vector3.Cross(up, joltDir);
                Turn(abdomen, axis, 13 * jolt); Turn(torso, axis, 9 * jolt); Turn(torso, up, (Vector3.Dot(joltDir, right) > 0 ? 14 : -14) * jolt); if (neck != null) Turn(neck, axis, -12 * jolt);
            }
            if (Arch > 0.01f) { Turn(abdomen, right, -13 * Arch); Turn(torso, right, -9 * Arch); if (neck != null) Turn(neck, right, -17 * Arch); }
            if (Droop > 0.01f && neck != null) { Turn(neck, right, 30 * Droop); Turn(head, right, 18 * Droop); Turn(head, fwd, 12 * Droop); }
            setAt = root.localPosition; setTurn = root.localRotation; moved = true;
        }

        static void Turn(Transform t, Vector3 axis, float deg) => t.rotation = Quaternion.AngleAxis(deg, axis) * t.rotation;
    }

    /// The hands of a WoundPose, after the gun and everything else has had its turn.
    [DefaultExecutionOrder(57)]
    public class WoundHands : MonoBehaviour
    {
        public WoundPose Pose;
        WoundPose.Hands shown;
        float amount;

        void LateUpdate()
        {
            var p = Pose; if (p == null || p.hips == null || !p.Real) return;
            float dt = Time.deltaTime;
            if (p.Arms != shown) { amount = Mathf.MoveTowards(amount, 0, dt * 6); if (amount <= 0) shown = p.Arms; }
            else amount = Mathf.MoveTowards(amount, shown == WoundPose.Hands.Free ? 0 : 1, dt * 4.5f);
            float k = Mathf.SmoothStep(0, 1, amount), t = Time.time + (GetInstanceID() & 63);
            var fwd = transform.forward; var right = transform.right; var up = Vector3.up; float ground = transform.position.y;
            if (p.Shown == WoundPose.Shape.Crawl && p.K > 0.01f)
            {
                // One arm reaches and pulls, then the other.
                for (int s = 0; s < 2; s++)
                {
                    float side = s == 0 ? -1 : 1, c = Mathf.Repeat(p.Crawled + s * 0.5f, 1), reach = c < 0.4f ? Mathf.SmoothStep(0, 1, c / 0.4f) : 1 - (c - 0.4f) / 0.6f;
                    var goal = p.upper[s].position + fwd * Mathf.Lerp(0.10f, 0.44f, reach) + right * side * 0.10f; goal.y = ground + 0.045f + (c < 0.4f ? Mathf.Sin(c / 0.4f * Mathf.PI) * 0.09f : 0);
                    if (s == 1 - p.Bad && shown == WoundPose.Hands.Clutch) continue;
                    GunHold.Reach(p.upper[s], p.lower[s], p.fist[s], Vector3.Lerp(p.fist[s].position, goal, p.K), right * side * 0.8f - fwd * 0.2f + up * 0.15f);
                }
            }
            if (k < 0.01f) return;
            for (int s = 0; s < 2; s++)
            {
                if (s == p.Busy) continue;
                float side = s == 0 ? -1 : 1; Vector3 goal, hint = right * side * 0.6f - up;
                switch (shown)
                {
                    case WoundPose.Hands.Clutch:
                        // The hand that can reach it presses on the wound; the other helps if it's in the middle.
                        if (p.WoundOn == null) continue;
                        var hit = p.WoundOn.TransformPoint(p.WoundAt); float off = Vector3.Dot(hit - p.torso.position, right);
                        bool arm = p.WoundOn == p.upper[s] || p.WoundOn == p.lower[s] || p.WoundOn == p.fist[s];
                        bool leg = p.WoundOn == p.thigh[0] || p.WoundOn == p.thigh[1] || p.WoundOn == p.shin[0] || p.WoundOn == p.shin[1];
                        if (arm || p.Busy < 0 && Mathf.Abs(off) > 0.07f && side == Mathf.Sign(off) != leg) continue;
                        goal = hit + (hit - Middle(p, hit)).normalized * 0.035f + right * side * 0.02f + up * Mathf.Sin(t * 3) * 0.006f; break;
                    case WoundPose.Hands.Up:
                        goal = p.head.position + right * side * 0.27f + up * (0.17f + 0.012f * Mathf.Sin(t * 9 + s * 2)) + fwd * 0.10f; hint = right * side + up * -0.4f; break;
                    case WoundPose.Hands.Plead:
                        if (s == p.Bad && p.WoundOn != null) { goal = p.WoundOn.TransformPoint(p.WoundAt) + fwd * 0.03f; break; }
                        goal = p.upper[s].position + fwd * 0.46f + up * (0.10f + 0.02f * Mathf.Sin(t * 5)) - right * side * 0.06f; break;
                    case WoundPose.Hands.Head:
                        goal = p.head.position + right * side * 0.09f + up * 0.13f + fwd * 0.02f; hint = right * side * 0.8f + fwd; break;
                    case WoundPose.Hands.Grab:
                        if (p.GrabOn == null) continue;
                        goal = p.GrabOn.position + right * side * 0.07f - up * 0.13f + up * (0.01f * Mathf.Sin(t * 17 + s * 2)) + fwd * 0.03f; hint = right * side - up * 0.6f; break;
                    case WoundPose.Hands.Brace:
                        goal = p.upper[s].position + fwd * 0.42f - up * 0.32f + right * side * 0.06f; break;
                    default: continue;
                }
                GunHold.Reach(p.upper[s], p.lower[s], p.fist[s], Vector3.Lerp(p.fist[s].position, goal, k), hint);
            }
        }

        static Vector3 Middle(WoundPose p, Vector3 hit) { var a = p.hips.position; var d = p.torso.position - a; return a + d * Mathf.Clamp(Vector3.Dot(hit - a, d) / Mathf.Max(1e-4f, d.sqrMagnitude), 0, 1.6f); }
    }
}
