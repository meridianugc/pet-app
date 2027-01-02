using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Where a person's head, chest and limbs are right now, so a bullet hits what it looks like it hits.
    public class BodyParts : MonoBehaviour
    {
        public enum Part { Chest, Head, Arm, Leg }

        Avatar body;
        Transform bound, head, torso, hips;
        readonly Transform[] knee = new Transform[2], foot = new Transform[2], upperArm = new Transform[2], elbow = new Transform[2], fist = new Transform[2];

        public static BodyParts Of(Avatar a)
        {
            var p = a.GetComponent<BodyParts>();
            if (p == null) { p = a.gameObject.AddComponent<BodyParts>(); p.body = a; }
            p.Bind();
            return p;
        }

        void Bind()
        {
            if (body.Body == bound && head != null) return;
            bound = body.Body; head = torso = hips = null;
            if (bound == null) return;
            foreach (var t in bound.GetComponentsInChildren<Transform>())
            {
                int s = t.name.EndsWith(".R") ? 1 : 0;
                switch (t.name)
                {
                    case "Head": head = t; break;
                    case "Torso": torso = t; break;
                    case "Hips": hips = t; break;
                    case "LowerLeg.L": case "LowerLeg.R": knee[s] = t; break;
                    case "Foot.L": case "Foot.R": foot[s] = t; break;
                    case "UpperArm.L": case "UpperArm.R": upperArm[s] = t; break;
                    case "LowerArm.L": case "LowerArm.R": elbow[s] = t; break;
                    case "Fist.L": case "Fist.R": fist[s] = t; break;
                }
            }
        }

        bool Whole => head != null && torso != null && hips != null;
        public Vector3 Head => Whole ? head.position + (head.position - torso.position).normalized * 0.09f : transform.position + Vector3.up * 1.62f;
        /// How far over the back is, in degrees: a few when standing or walking.
        public float Tilt => Whole ? Vector3.Angle(head.position - hips.position, Vector3.up) : 0;
        public Vector3 Chest => Whole ? torso.position + (head.position - torso.position) * 0.3f : transform.position + Vector3.up * 1.25f;

        /// Which side the last limb hit was on (0 left, 1 right).
        public static int Side { get; private set; }

        /// Does a line starting at p and going along d hit them within max meters?
        public bool Ray(Vector3 p, Vector3 d, float max, out float at, out Part part)
        {
            at = max; part = Part.Chest;
            bool any = false;
            var mid = transform.position + Vector3.up; var to = mid - p; float along = Vector3.Dot(to, d);
            if (along < -1.5f || along > max + 1.5f || (to - d * along).sqrMagnitude > 1.6f * 1.6f) return false;
            void Try(Vector3 a, Vector3 b, float r, Part what, ref float best, ref Part which)
            {
                if (!Capsule(p, d, a, b, r, out float t) || t >= best) return;
                best = t; which = what; any = true;
            }
            if (!Whole) { Try(transform.position + Vector3.up * 0.2f, transform.position + Vector3.up * 1.4f, 0.24f, Part.Chest, ref at, ref part); Try(Head, Head, 0.14f, Part.Head, ref at, ref part); return any; }
            Try(Head, Head, 0.135f, Part.Head, ref at, ref part);
            Try(hips.position, torso.position + (head.position - torso.position) * 0.55f, 0.19f, Part.Chest, ref at, ref part);
            for (int s = 0; s < 2; s++)
            {
                float before = at;
                if (knee[s] != null && foot[s] != null) { Try(hips.position, knee[s].position, 0.1f, Part.Leg, ref at, ref part); Try(knee[s].position, foot[s].position, 0.075f, Part.Leg, ref at, ref part); }
                if (upperArm[s] != null && elbow[s] != null && fist[s] != null) { Try(upperArm[s].position, elbow[s].position, 0.06f, Part.Arm, ref at, ref part); Try(elbow[s].position, fist[s].position, 0.055f, Part.Arm, ref at, ref part); }
                if (at < before) Side = s;
            }
            return any;
        }

        /// The first point along a line that comes within r of the segment a-b.
        static bool Capsule(Vector3 p, Vector3 d, Vector3 a, Vector3 b, float r, out float t)
        {
            var u = b - a; var w = p - a; float uu = Vector3.Dot(u, u), ud = Vector3.Dot(u, d), wd = Vector3.Dot(w, d), wu = Vector3.Dot(w, u);
            float den = uu - ud * ud, s = 0;
            if (uu > 1e-6f) { s = den > 1e-6f ? (wu - wd * ud) / den : 0; s = Mathf.Clamp01(s); }
            var c = a + u * s;
            t = Vector3.Dot(c - p, d);
            float miss = (p + d * t - c).sqrMagnitude;
            if (t < 0 || miss > r * r) return false;
            t = Mathf.Max(0, t - Mathf.Sqrt(r * r - miss));
            return true;
        }
    }

    /// Crouching, leaning and sidestepping on top of whatever clip somebody is playing: the hips come down and the
    /// legs bend to keep the feet where the clip put them.
    [DefaultExecutionOrder(50)]
    public class GunPose : MonoBehaviour
    {
        public float Crouch;            // 0 standing, 1 down behind a planter
        public float Kneel;             // 1 down on one knee when they stop
        public float Slide;             // 1 going along the ground on one hip, a leg out ahead
        public float Lean;              // degrees to the right
        /// Lets the legs point the way they're walking while the chest keeps facing the aim.
        public bool Strafe;
        /// Going over something: how high the lower foot is off the ground right now. Below zero: not climbing.
        public float Climb = -1;

        Avatar body;
        Transform bound, root, abdomen, neck;
        readonly Transform[] thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2];
        Vector3 last, going, set, was;
        bool moved;
        float legYaw, still, bindAgain;

        public static GunPose On(Avatar a)
        {
            var p = a.GetComponent<GunPose>();
            if (p == null) { p = a.gameObject.AddComponent<GunPose>(); p.body = a; p.last = a.transform.position; }
            return p;
        }

        bool Bind()
        {
            if (body.Body == null) return false;
            // The bones can go away under us (a change of clothes): look again now and then instead of standing stiff for good.
            if (body.Body == bound && (root != null || Time.time < bindAgain)) return root != null;
            bindAgain = Time.time + 0.5f;
            bound = body.Body; root = null; moved = false;
            foreach (var t in bound.GetComponentsInChildren<Transform>())
            {
                int s = t.name.EndsWith(".R") ? 1 : 0;
                switch (t.name)
                {
                    case "Hips": root = t.parent; break;
                    case "Abdomen": abdomen = t; break;
                    case "Neck": neck = t; break;
                    case "UpperLeg.L": case "UpperLeg.R": thigh[s] = t; break;
                    case "LowerLeg.L": case "LowerLeg.R": shin[s] = t; break;
                    case "Foot.L": case "Foot.R": foot[s] = t; break;
                }
            }
            if (abdomen == null || thigh[0] == null || thigh[1] == null || shin[0] == null || shin[1] == null || foot[0] == null || foot[1] == null) root = null;
            return root != null;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            var v = dt > 1e-4f ? (transform.position - last) / dt : Vector3.zero; v.y = 0; last = transform.position;
            if (v.sqrMagnitude > 144) v = Vector3.zero;
            going = Vector3.Lerp(going, v, 1 - Mathf.Exp(-dt * 10));
            bool walking = going.sqrMagnitude > 0.16f;
            still = Mathf.MoveTowards(still, walking ? 0 : 1, dt * 5);
            body.Low = Crouch; body.Knee = Kneel; body.Skid = Slide; body.Ready = Strafe; body.Going = going;
            if (body.Asleep || !Bind()) return;
            // A clip that doesn't move the hips would let them sink a little more every frame.
            if (moved && root.localPosition == set) root.localPosition = was;
            moved = false;
            if (Climb >= 0)
            {
                // Whatever the clip does with the legs, the feet just clear it.
                float low = Mathf.Min(foot[0].position.y, foot[1].position.y) - 0.1f;
                body.Body.position += Vector3.up * (transform.position.y + Climb - low);
                return;
            }
            var fwd = transform.forward; var right = transform.right;

            float want = 0; bool back = false;
            if (Strafe && walking)
            {
                want = Vector3.SignedAngle(fwd, going, Vector3.up);
                if (Mathf.Abs(want) > 100) { back = true; want -= 180 * Mathf.Sign(want); }
                want = Mathf.Clamp(want, -75, 75);
                // The movements know how to step sideways; only a run still turns at the hips.
                if (body.Stanced) want *= body.RunShown;
            }
            body.Backward = back;
            legYaw = Mathf.MoveTowards(legYaw, want, dt * 420);
            if (body.Limp || !body.Real || body.Current == "roll" || body.Current == "jump" || body.Current == "climb" || body.Body.localRotation != Quaternion.identity) return;
            // What the movements don't show yet: the last bit behind something low, or all of it while the hands do something else.
            float deep = Mathf.Max(0, this.Crouch - body.LowShown), skid = body.Stanced ? 0 : this.Slide;
            if (deep < 0.01f && Mathf.Abs(legYaw) < 1 && Mathf.Abs(Lean) < 0.5f) return;

            was = root.localPosition;
            if (Mathf.Abs(legYaw) >= 1)
            {
                root.rotation = Quaternion.AngleAxis(legYaw, Vector3.up) * root.rotation;
                abdomen.rotation = Quaternion.AngleAxis(-legYaw, Vector3.up) * abdomen.rotation;
            }
            if (deep >= 0.01f)
            {
                Vector3 a = foot[0].position, b = foot[1].position; Quaternion ra = foot[0].rotation, rb = foot[1].rotation;
                // Standing still, one foot goes ahead of the other, like someone ready to move.
                float split = body.Stanced ? 0 : deep * still;
                split *= 1 - skid; a += (fwd * 0.17f - right * 0.05f) * split; b += (-fwd * 0.2f + right * 0.05f) * split;
                if (skid > 0.01f)
                {
                    var under = new Vector3(root.position.x, transform.position.y + 0.09f, root.position.z);
                    a = Vector3.Lerp(a, under + fwd * 0.72f - right * 0.1f, skid); b = Vector3.Lerp(b, under + fwd * 0.1f + right * 0.2f, skid);
                }
                root.position += Vector3.down * (0.44f * deep + 0.16f * skid) - fwd * 0.07f * deep;
                var knees = Quaternion.AngleAxis(legYaw, Vector3.up) * fwd;
                GunHold.Reach(thigh[0], shin[0], foot[0], a, knees - right * 0.22f);
                GunHold.Reach(thigh[1], shin[1], foot[1], b, knees + right * 0.22f);
                foot[0].rotation = ra; foot[1].rotation = split > 0.01f ? Quaternion.AngleAxis(28 * split, right) * rb : rb;
                abdomen.rotation = Quaternion.AngleAxis(Mathf.Lerp((body.Stanced ? 12 : 26) * deep, -16, skid), right) * abdomen.rotation;
                if (neck != null) neck.rotation = Quaternion.AngleAxis(Mathf.Lerp((body.Stanced ? -9 : -20) * deep, 14, skid), right) * neck.rotation;
            }
            if (Mathf.Abs(Lean) >= 0.5f) abdomen.rotation = Quaternion.AngleAxis(-Lean, fwd) * abdomen.rotation;
            set = root.localPosition; moved = true;
        }

        void OnDisable() { if (body != null) { body.Backward = body.Ready = false; body.Low = body.Knee = body.Skid = 0; } }
    }
}
