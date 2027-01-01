using UnityEngine;

namespace PocketPet
{
    /// Both arms when they're busy with something other than a gun: a knife held low or ready, slashing, stabbing and
    /// blocking, an arm round somebody's neck, a hand over their mouth, throwing a bottle, whistling, or dragging a
    /// body. Whoever starts a move also says how far through it is; this only turns that into arms.
    [DefaultExecutionOrder(56)]
    public class KnifeHands : MonoBehaviour
    {
        public enum Move { None, Slash, Back, Stab, Block, Cut, Ribs, Down, Choke, Struggle, Drag, Throw, Whistle }

        public Move Now;
        public float T;                 // 0..1 through the move
        public bool Ready;              // up in front of you, not hanging at your side
        /// Who the move is done to.
        public Avatar On_;
        /// A shield on the left arm: the hand stays on its grip.
        public Transform Shield;
        /// In a struggle: 0 the point is far off, 1 it's going in.
        public float Push;

        Avatar body;
        Transform bound, abdomen, torso;
        readonly Transform[] upper = new Transform[2], lower = new Transform[2], fist = new Transform[2];
        GameObject knife;
        int kind = -1;
        float ready, busy;
        Move last; float lastK;

        public GameObject Knife => knife;
        public Transform RightWrist => Bind() ? lower[1] : null;
        public Transform RightFist => Bind() ? fist[1] : null;

        public static KnifeHands On(Avatar a)
        {
            var k = a.GetComponent<KnifeHands>();
            if (k == null) { k = a.gameObject.AddComponent<KnifeHands>(); k.body = a; }
            return k;
        }

        /// Which knife is in the hand, -1 for none.
        public void Hold(int which)
        {
            if (which == kind && (which < 0 || knife != null)) return;
            if (knife != null) Destroy(knife);
            knife = null; kind = which;
            if (which >= 0) knife = Knives.Make(transform, which);
            else if (body != null) body.Grip(1, 0);
        }

        /// It leaves the hand and lies where it falls.
        public void Drop()
        {
            if (knife == null) return;
            knife.transform.SetParent(null, true); knife.AddComponent<FallenGun>().Drop(transform.position.y); knife = null; Hold(-1);
        }

        void OnDestroy() { if (knife != null) Destroy(knife); }

        bool Bind()
        {
            if (body == null || body.Body == null) return false;
            if (body.Body == bound) return fist[0] != null && fist[1] != null && abdomen != null && torso != null;
            bound = body.Body; abdomen = torso = null; for (int s = 0; s < 2; s++) upper[s] = lower[s] = fist[s] = null;
            foreach (var t in bound.GetComponentsInChildren<Transform>())
            {
                int s = t.name.EndsWith(".R") ? 1 : 0;
                switch (t.name)
                {
                    case "Abdomen": abdomen = t; break;
                    case "Torso": torso = t; break;
                    case "UpperArm.L": case "UpperArm.R": upper[s] = t; break;
                    case "LowerArm.L": case "LowerArm.R": lower[s] = t; break;
                    case "Fist.L": case "Fist.R": fist[s] = t; break;
                }
            }
            return Bind();
        }

        struct Key { public float t; public Vector3 at, blade, edge; public Key(float t, Vector3 at, Vector3 blade, Vector3 edge) { this.t = t; this.at = at; this.blade = blade; this.edge = edge; } }
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // Measured from the middle of the shoulders: right, up, ahead.
        static readonly Key Guard = new Key(0, V(0.17f, -0.21f, 0.36f), V(-0.22f, 0.42f, 1), V(0, -1, 0.4f));
        static readonly Key[] SlashKeys = { Guard, new Key(0.26f, V(0.41f, 0.03f, 0.15f), V(0.7f, 0.5f, 0.4f), V(-0.4f, -0.2f, 0.8f)), new Key(0.46f, V(0.08f, -0.03f, 0.55f), V(0.25f, 0.1f, 1), V(-1, 0, 0.1f)), new Key(0.66f, V(-0.27f, -0.17f, 0.36f), V(-0.8f, 0, 0.6f), V(-0.6f, 0, -0.8f)), new Key(1, Guard.at, Guard.blade, Guard.edge) };
        static readonly Key[] BackKeys = { Guard, new Key(0.26f, V(-0.27f, 0.04f, 0.27f), V(-0.8f, 0.35f, 0.5f), V(0.5f, 0, 0.8f)), new Key(0.46f, V(0.06f, -0.05f, 0.55f), V(-0.2f, 0.05f, 1), V(1, 0, 0.1f)), new Key(0.66f, V(0.42f, -0.12f, 0.24f), V(0.8f, 0, 0.6f), V(0.6f, 0, -0.8f)), new Key(1, Guard.at, Guard.blade, Guard.edge) };
        static readonly Key[] StabKeys = { Guard, new Key(0.3f, V(0.25f, -0.24f, 0.03f), V(-0.1f, 0.12f, 1), V(0, -1, 0.1f)), new Key(0.48f, V(0.05f, -0.06f, 0.58f), V(-0.05f, 0.05f, 1), V(0, -1, 0)), new Key(0.62f, V(0.05f, -0.08f, 0.55f), V(-0.05f, 0.05f, 1), V(0, -1, 0)), new Key(1, Guard.at, Guard.blade, Guard.edge) };

        static Key At(Key[] keys, float t)
        {
            int i = 0; while (i < keys.Length - 2 && t > keys[i + 1].t) i++;
            var a = keys[i]; var b = keys[i + 1]; float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.t, b.t, t));
            return new Key(t, Vector3.Lerp(a.at, b.at, k), Vector3.Slerp(a.blade.normalized, b.blade.normalized, k), Vector3.Slerp(a.edge.normalized, b.edge.normalized, k));
        }

        static float Ease(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        void LateUpdate()
        {
            if (!Bind() || !body.Real || body.Limp || body.Body.localRotation != Quaternion.identity && Now == Move.None) { if (knife != null && knife.activeSelf != (body != null && !body.Limp)) knife.SetActive(body != null && !body.Limp); return; }
            float dt = Time.deltaTime;
            bool away = body.Current == "roll" || (body.Current == "jump" || body.Current == "climb") && Now == Move.None;
            ready = Mathf.MoveTowards(ready, Ready && !away ? 1 : 0, dt * 6);
            busy = Mathf.MoveTowards(busy, Now != Move.None ? 1 : 0, dt * 7);
            if (Now != Move.None) { last = Now; lastK = T; }
            if (knife == null && busy <= 0.001f) return;
            var yaw = Quaternion.Euler(0, transform.eulerAngles.y, 0);
            var fwd = yaw * Vector3.forward; var right = yaw * Vector3.right; var up = Vector3.up;

            // The shoulders go with the arm.
            var doing = busy > 0.001f ? last : Move.None; float t = Now != Move.None ? T : lastK, b = Mathf.SmoothStep(0, 1, busy);
            float twist = doing == Move.Slash ? Mathf.Lerp(26, -30, Ease(0.24f, 0.62f, t)) * (1 - Ease(0.7f, 1, t)) * Ease(0, 0.2f, t)
                : doing == Move.Back ? Mathf.Lerp(-26, 28, Ease(0.24f, 0.62f, t)) * (1 - Ease(0.7f, 1, t)) * Ease(0, 0.2f, t)
                : doing == Move.Stab ? Mathf.Lerp(20, -24, Ease(0.26f, 0.5f, t)) * (1 - Ease(0.66f, 1, t)) * Ease(0, 0.2f, t)
                : doing == Move.Throw ? Mathf.Lerp(26, -22, Ease(0.35f, 0.6f, t)) * (1 - Ease(0.75f, 1, t)) * Ease(0, 0.25f, t) : 0;
            if (Mathf.Abs(twist) > 0.1f) { Turn(abdomen, up, twist * 0.5f * b); Turn(torso, up, twist * 0.5f * b); }
            if (doing == Move.Stab || doing == Move.Slash || doing == Move.Back) Turn(abdomen, right, 10 * Mathf.Sin(Mathf.Clamp01(t * 1.3f) * Mathf.PI) * b);

            var mid = (upper[0].position + upper[1].position) / 2;
            // Through your own eyes, the hands work in front of the view, wherever you look.
            var eye = body.transform == Avatar.Player ? CameraRig.EyeCam : null;
            if (eye != null && (doing == Move.None || doing == Move.Slash || doing == Move.Back || doing == Move.Stab || doing == Move.Block || doing == Move.Throw || doing == Move.Whistle))
            {
                yaw = eye.rotation; mid = eye.position + yaw * V(0, 0.02f, 0);
                fwd = yaw * Vector3.forward; right = yaw * Vector3.right; up = yaw * Vector3.up;
            }
            Vector3 P(Vector3 v) => mid + yaw * v;

            // At your side, or up in front of you.
            Vector3 hand = fist[1].position, blade = yaw * V(0, -0.35f, 1), edge = -up, left = fist[0].position;
            float reach = 0, leftReach = 0; bool flip = false; Vector3 palm = Vector3.zero, fingers = Vector3.zero, leftPalm = Vector3.zero, leftFingers = Vector3.zero, elbow = right * 0.8f - up, leftElbow = -right * 0.8f - up;
            float sway = Mathf.Sin(Time.time * 2.1f) * 0.012f;
            if (ready > 0 && knife != null)
            {
                float r = Mathf.SmoothStep(0, 1, ready);
                hand = Vector3.Lerp(hand, P(Guard.at + V(0, sway, 0)), r); blade = Vector3.Slerp(blade, yaw * Guard.blade.normalized, r); edge = Vector3.Slerp(edge, yaw * Guard.edge.normalized, r); reach = r;
                left = Vector3.Lerp(left, P(V(-0.17f, -0.11f - sway, 0.33f)), r); leftReach = r; leftPalm = right * 0.7f + fwd * 0.6f; leftFingers = up + fwd * 0.35f;
            }
            if (busy > 0.001f)
            {
                Vector3 h = hand, bl = blade, ed = edge, l = left; float lk = leftReach; bool two = false;
                Vector3 vf = fwd, vr = right, head = P(V(0, 0.2f, 0.4f));
                if (On_ != null) { vf = On_.transform.forward; vr = On_.transform.right; head = BodyParts.Of(On_).Head; }
                switch (doing)
                {
                    case Move.Slash: case Move.Back: case Move.Stab:
                    {
                        var k = At(doing == Move.Slash ? SlashKeys : doing == Move.Back ? BackKeys : StabKeys, t);
                        h = P(k.at); bl = yaw * k.blade; ed = yaw * k.edge; l = P(V(-0.2f, -0.18f, 0.2f)); lk = 1; two = true; leftPalm = right; leftFingers = fwd + up * 0.6f;
                        break;
                    }
                    case Move.Block:
                        h = P(V(0.12f, 0.06f, 0.36f)); bl = yaw * V(-1, 0.3f, 0.12f); ed = yaw * V(0.1f, 0.1f, 1); l = P(V(-0.12f, 0.0f, 0.33f)); lk = 1; two = true; leftPalm = fwd; leftFingers = up + right * 0.3f;
                        break;
                    case Move.Cut:
                    {
                        // A hand over the mouth, the blade across from left to right, and out.
                        float come = Ease(0.05f, 0.24f, t), cut = Ease(0.42f, 0.56f, t), gone = Ease(0.6f, 0.82f, t);
                        var neck = head - up * 0.155f + vf * 0.085f;
                        h = Vector3.Lerp(P(V(0.34f, 0.05f, 0.25f)), neck + vr * Mathf.Lerp(0.045f, 0.24f, cut) + vf * 0.03f * cut, come);
                        h = Vector3.Lerp(h, P(V(0.36f, -0.3f, 0.2f)), gone);
                        bl = Vector3.Slerp(-vr, (-vr * 0.4f + vf).normalized, Mathf.Max(cut * 0.4f, gone)); ed = Vector3.Slerp(-vf, -up, gone);
                        palm = -vf; fingers = -vr * 0.7f - up * 0.6f; elbow = right + up * 0.25f;
                        two = true; Mouth(); lk *= 1 - Ease(0.72f, 0.9f, t);
                        break;
                    }
                    case Move.Ribs:
                    {
                        // Round the corner and in under the ribs, twice.
                        float come = Ease(0.05f, 0.24f, t), one = Mathf.Sin(Mathf.InverseLerp(0.3f, 0.5f, t) * Mathf.PI), more = Mathf.Sin(Mathf.InverseLerp(0.5f, 0.72f, t) * Mathf.PI), gone = Ease(0.74f, 0.92f, t);
                        var spot = On_ != null ? On_.transform.position + up * (head.y - On_.transform.position.y - 0.56f) + vr * 0.13f - vf * 0.05f : P(V(0.1f, -0.3f, 0.4f)); var into = (vf * 0.35f - vr * 0.8f + up * 0.35f).normalized;
                        h = Vector3.Lerp(P(V(0.36f, -0.3f, 0.12f)), spot - into * Mathf.Lerp(0.36f, 0.1f, Mathf.Max(one, more)), come); h = Vector3.Lerp(h, P(V(0.36f, -0.35f, 0.15f)), gone);
                        bl = into; ed = Vector3.ProjectOnPlane(-up, into).normalized; elbow = right - up * 0.3f - fwd * 0.4f; two = true; Mouth(); lk *= 1 - gone;
                        break;
                    }
                    case Move.Down:
                    {
                        // From above: a fist in the collar, and the knife straight down behind the collarbone.
                        float lift = Ease(0.04f, 0.26f, t), fall = Ease(0.34f, 0.44f, t), outK = Ease(0.6f, 0.74f, t); flip = true;
                        var spot = head - up * 0.17f + vr * 0.075f - vf * 0.03f; var high = P(V(0.26f, 0.42f, 0.28f));
                        h = Vector3.Lerp(P(V(0.32f, 0, 0.3f)), high, lift); h = Vector3.Lerp(h, spot + up * 0.12f, fall); h = Vector3.Lerp(h, high - up * 0.3f, outK);
                        bl = Vector3.Slerp((-up * 0.5f + fwd).normalized, (-up + fwd * 0.12f).normalized, Mathf.Max(lift, fall)); ed = fwd; elbow = right + up * 0.3f; two = true;
                        l = head - up * 0.14f - vf * 0.07f - vr * 0.06f; lk = Ease(0, 0.2f, t) * (1 - Ease(0.8f, 0.95f, t)); leftPalm = -up + fwd * 0.4f; leftFingers = fwd;
                        break;
                    }
                    case Move.Choke:
                    {
                        float come = Ease(0, 0.12f, t), gone = Ease(0.92f, 1, t), shake = Mathf.Sin(Time.time * 19) * 0.006f;
                        h = Vector3.Lerp(P(V(0.3f, 0, 0.3f)), head - up * 0.13f - vr * 0.14f + vf * (0.02f + shake), come * (1 - gone)); palm = -vf; fingers = -vr; elbow = vf + right * 0.5f - up * 0.2f;
                        l = head - vf * 0.115f + up * (0.01f + shake) - vr * 0.02f; lk = come * (1 - gone); leftPalm = vf; leftFingers = up + right * 0.4f; leftElbow = -right - up * 0.5f; two = true;
                        break;
                    }
                    case Move.Struggle:
                    {
                        // Both of you on the same knife.
                        var chest = On_ != null ? BodyParts.Of(On_).Chest : P(V(0, -0.1f, 0.6f)); var into = (chest - mid).normalized; float shake = Mathf.Sin(Time.time * 23) * 0.014f;
                        h = chest - into * Mathf.Lerp(0.42f, 0.15f, Push) + right * (0.03f + shake) + up * shake; bl = into; ed = -up; two = true;
                        l = chest + up * 0.17f - right * 0.17f - into * 0.1f; lk = 1; leftPalm = into; leftFingers = up; elbow = right - up * 0.5f;
                        break;
                    }
                    case Move.Drag:
                    {
                        // Under the arms, walking backward.
                        if (On_ == null) break;
                        Transform a = null, c = null; foreach (var q in On_.Body.GetComponentsInChildren<Transform>()) { if (q.name == "UpperArm.L") a = q; else if (q.name == "UpperArm.R") c = q; }
                        if (a == null || c == null) break;
                        if (Vector3.Dot(a.position - c.position, right) > 0) { var q = a; a = c; c = q; }
                        var ribs = On_.transform.up * -0.08f; h = c.position + ribs; l = a.position + ribs; palm = -right * 0.4f + up; fingers = fwd - up * 0.4f; leftPalm = right * 0.4f + up; leftFingers = fwd - up * 0.4f; lk = 1; two = true; elbow = right - fwd * 0.4f; leftElbow = -right - fwd * 0.4f;
                        break;
                    }
                    case Move.Throw:
                    {
                        float back = Ease(0, 0.35f, t), go = Ease(0.38f, 0.56f, t), done = Ease(0.72f, 1, t);
                        l = Vector3.Lerp(P(V(-0.3f, -0.2f, 0.2f)), P(V(-0.36f, 0.26f, -0.06f)), back); l = Vector3.Lerp(l, P(V(-0.06f, 0.18f, 0.52f)), go); l = Vector3.Lerp(l, P(V(-0.2f, -0.3f, 0.2f)), done);
                        lk = Ease(0, 0.12f, t) * (1 - done); leftPalm = fwd; leftFingers = up; leftElbow = -right + up * 0.2f; two = true;
                        break;
                    }
                    case Move.Whistle:
                    {
                        var mouth = BodyParts.Of(body).Head + fwd * 0.13f - up * 0.17f - right * 0.08f;
                        l = mouth; lk = Ease(0, 0.18f, t) * (1 - Ease(0.8f, 1, t)); leftPalm = -fwd + right * 0.3f; leftFingers = up * 0.6f + right; two = true;
                        break;
                    }
                }
                void Mouth()
                {
                    float on = Ease(0, 0.2f, t);
                    l = head + vf * 0.12f - up * 0.115f - vr * 0.085f; lk = on; leftPalm = -vf; leftFingers = vr + up * 0.25f; leftElbow = -right + up * 0.1f + vf * 0.3f;
                }
                bool oneHand = doing == Move.Throw || doing == Move.Whistle;
                if (!oneHand) { hand = Vector3.Lerp(hand, h, b); blade = Vector3.Slerp(blade, bl, b); edge = Vector3.Slerp(edge, ed, b); reach = Mathf.Max(reach, b); }
                if (two) { left = Vector3.Lerp(left, l, b); leftReach = Mathf.Max(leftReach * (1 - b), lk * b); }
            }

            if (reach > 0.01f) GunHold.Reach(upper[1], lower[1], fist[1], Vector3.Lerp(fist[1].position, hand, reach), elbow);
            if (leftReach > 0.01f)
            {
                GunHold.Reach(upper[0], lower[0], fist[0], Vector3.Lerp(fist[0].position, left, leftReach), leftElbow);
                if (leftPalm != Vector3.zero) body.TurnHand(fist[0], leftPalm.normalized, leftFingers.normalized, leftReach);
                body.Grip(0, doing == Move.Throw && t < 0.5f ? 0.8f : doing == Move.Choke || doing == Move.Cut || doing == Move.Ribs || doing == Move.Drag ? 0.45f * b : doing == Move.Whistle ? 0.5f : 0.15f);
            }
            if (knife == null)
            {
                if (reach > 0.01f && palm != Vector3.zero) { body.TurnHand(fist[1], palm.normalized, fingers.normalized, reach); body.Grip(1, 0.6f * b); }
                return;
            }
            edge = Vector3.ProjectOnPlane(edge, blade).normalized; if (edge.sqrMagnitude < 0.5f) edge = Vector3.ProjectOnPlane(-up, blade).normalized;
            blade.Normalize();
            if (palm == Vector3.zero || busy < 0.5f) { fingers = edge; palm = Vector3.Cross(edge, blade) * (flip ? -1 : 1); }
            body.TurnHand(fist[1], palm.normalized, fingers.normalized, 1); body.Grip(1, 1);
            if (!knife.activeSelf) knife.SetActive(true);
            knife.transform.SetPositionAndRotation(fist[1].position + fingers.normalized * 0.078f + palm.normalized * 0.026f, Quaternion.LookRotation(blade, -edge));
        }

        static void Turn(Transform t, Vector3 axis, float deg) => t.rotation = Quaternion.AngleAxis(deg, axis) * t.rotation;
    }
}
