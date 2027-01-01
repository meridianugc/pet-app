using UnityEngine;

namespace PocketPet
{
    /// Bare hands up: a guard that breathes, jabs, crosses, hooks, uppercuts and body shots, both hands to block, shove
    /// or take hold of somebody, and swinging whatever was lying around. Whoever starts a move says how far through it
    /// is; this only turns that into shoulders and arms. Fists land on the person they're meant for, whatever their height.
    [DefaultExecutionOrder(58)]
    public class FistHands : MonoBehaviour
    {
        public enum Move { None, Jab, Cross, HookLeft, HookRight, Uppercut, Body, Block, Shove, Hold, Throw, Swing, SwingBack, Overhead, Toss, Lift }

        public Move Now;
        public float T;                     // 0..1 through the move
        public bool Ready;                  // guard up
        public Avatar On_;                  // who it's meant for
        public float Tired;                 // 0..1: the hands sink
        public float Shake;                 // 0..1

        Avatar body;
        Transform bound, abdomen, torso, neck;
        readonly Transform[] upper = new Transform[2], lower = new Transform[2], fist = new Transform[2];
        float ready, busy, seed;
        Move last; float lastT;
        Makeshift held;

        public Makeshift Held => held;
        public Transform Fist(int side) => Bind() ? fist[side] : null;

        public static FistHands On(Avatar a)
        {
            if (!a.TryGetComponent<FistHands>(out var k)) { k = a.gameObject.AddComponent<FistHands>(); k.body = a; k.seed = Random.value * 9; }
            return k;
        }

        /// Something to swing, or null for nothing.
        public void Take(Makeshift s)
        {
            if (held == s) return;
            if (held != null) held.Loose(transform.position.y);
            held = s; if (s != null) s.Taken(transform); else body.Grip(1, 0);
        }

        /// It broke, or it's gone from the hand without falling.
        public void Lose() { held = null; body.Grip(1, 0); }

        void OnDestroy() { if (held != null) Destroy(held.gameObject); }

        bool Bind()
        {
            if (body == null || body.Body == null) return false;
            if (body.Body == bound) return fist[0] != null && fist[1] != null && abdomen != null && torso != null;
            bound = body.Body; abdomen = torso = neck = null; for (int s = 0; s < 2; s++) upper[s] = lower[s] = fist[s] = null;
            foreach (var t in bound.GetComponentsInChildren<Transform>())
            {
                int s = t.name.EndsWith(".R") ? 1 : 0;
                switch (t.name)
                {
                    case "Abdomen": abdomen = t; break;
                    case "Torso": torso = t; break;
                    case "Neck": neck = t; break;
                    case "UpperArm.L": case "UpperArm.R": upper[s] = t; break;
                    case "LowerArm.L": case "LowerArm.R": lower[s] = t; break;
                    case "Fist.L": case "Fist.R": fist[s] = t; break;
                }
            }
            return fist[0] != null && fist[1] != null && abdomen != null && torso != null;
        }

        // One hand at one moment: where the fist is, which way the knuckles point and which way the palm faces.
        struct Key { public float t; public Vector3 at, knuckles, palm; public Key(float t, Vector3 at, Vector3 knuckles, Vector3 palm) { this.t = t; this.at = at; this.knuckles = knuckles; this.palm = palm; } }
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // Measured from the middle of the shoulders: right, up, ahead. Left foot forward, so the left hand leads.
        static readonly Key GuardL = new Key(0, V(-0.12f, -0.02f, 0.37f), V(0.12f, 0.8f, 0.6f), V(0.9f, 0, -0.3f)), GuardR = new Key(0, V(0.14f, -0.05f, 0.27f), V(-0.12f, 0.85f, 0.5f), V(-0.9f, 0, -0.3f));
        static Key As(Key k, float t) { k.t = t; return k; }
        static readonly Key[] StillL = { GuardL, As(GuardL, 1) }, StillR = { GuardR, As(GuardR, 1) };
        static readonly Key[] JabL = { GuardL, new Key(0.16f, V(-0.15f, -0.06f, 0.29f), V(0, 0.4f, 1), V(1, -0.3f, 0)), new Key(0.44f, V(-0.01f, 0.03f, 0.63f), V(0, 0, 1), V(0.15f, -1, 0)), new Key(0.54f, V(-0.01f, 0.03f, 0.62f), V(0, 0, 1), V(0.15f, -1, 0)), As(GuardL, 1) };
        static readonly Key[] CrossR = { GuardR, new Key(0.2f, V(0.2f, -0.08f, 0.14f), V(0, 0.3f, 1), V(-1, -0.3f, 0)), new Key(0.45f, V(0.02f, 0.02f, 0.65f), V(0, 0, 1), V(-0.15f, -1, 0)), new Key(0.55f, V(0.01f, 0.01f, 0.63f), V(0, 0, 1), V(-0.15f, -1, 0)), As(GuardR, 1) };
        static readonly Key[] HookL = { GuardL, new Key(0.24f, V(-0.38f, -0.06f, 0.14f), V(-0.4f, 0.2f, 1), V(0.6f, -0.8f, 0)), new Key(0.45f, V(-0.06f, 0.03f, 0.5f), V(1, 0, 0.35f), V(0, -1, -0.3f)), new Key(0.62f, V(0.2f, 0.0f, 0.36f), V(0.9f, 0, -0.5f), V(0, -1, -0.2f)), As(GuardL, 1) };
        static readonly Key[] HookR = { GuardR, new Key(0.24f, V(0.4f, -0.06f, 0.08f), V(0.4f, 0.2f, 1), V(-0.6f, -0.8f, 0)), new Key(0.45f, V(0.06f, 0.03f, 0.52f), V(-1, 0, 0.35f), V(0, -1, -0.3f)), new Key(0.62f, V(-0.2f, 0.0f, 0.38f), V(-0.9f, 0, -0.5f), V(0, -1, -0.2f)), As(GuardR, 1) };
        static readonly Key[] UpperR = { GuardR, new Key(0.26f, V(0.2f, -0.44f, 0.12f), V(0, -0.2f, 1), V(-0.2f, 0.9f, 0)), new Key(0.46f, V(0.04f, -0.02f, 0.46f), V(0, 0.95f, 0.35f), V(0, 0.2f, -1)), new Key(0.6f, V(0.02f, 0.2f, 0.38f), V(0, 1, 0.1f), V(0, 0, -1)), As(GuardR, 1) };
        static readonly Key[] BodyL = { GuardL, new Key(0.24f, V(-0.34f, -0.36f, 0.1f), V(0, 0, 1), V(0.4f, -0.9f, 0)), new Key(0.45f, V(-0.04f, -0.33f, 0.54f), V(0.6f, 0.1f, 0.8f), V(0.2f, 0.9f, 0)), new Key(0.58f, V(0.03f, -0.31f, 0.5f), V(0.8f, 0.1f, 0.6f), V(0.2f, 0.9f, 0)), As(GuardL, 1) };
        static readonly Key[] BlockL = { new Key(0, V(-0.085f, 0.1f, 0.27f), V(0.06f, 1, 0.1f), V(0.4f, 0, -1)), new Key(1, V(-0.085f, 0.1f, 0.27f), V(0.06f, 1, 0.1f), V(0.4f, 0, -1)) };
        static readonly Key[] BlockR = { new Key(0, V(0.085f, 0.09f, 0.25f), V(-0.06f, 1, 0.1f), V(-0.4f, 0, -1)), new Key(1, V(0.085f, 0.09f, 0.25f), V(-0.06f, 1, 0.1f), V(-0.4f, 0, -1)) };
        static readonly Key[] ShoveL = { GuardL, new Key(0.25f, V(-0.13f, -0.15f, 0.2f), V(0, 1, 0.2f), V(0, 0, 1)), new Key(0.45f, V(-0.12f, -0.1f, 0.62f), V(0, 1, -0.15f), V(0, 0, 1)), new Key(0.6f, V(-0.12f, -0.1f, 0.6f), V(0, 1, -0.15f), V(0, 0, 1)), As(GuardL, 1) };
        static readonly Key[] ShoveR = { GuardR, new Key(0.25f, V(0.13f, -0.15f, 0.2f), V(0, 1, 0.2f), V(0, 0, 1)), new Key(0.45f, V(0.12f, -0.1f, 0.62f), V(0, 1, -0.15f), V(0, 0, 1)), new Key(0.6f, V(0.12f, -0.1f, 0.6f), V(0, 1, -0.15f), V(0, 0, 1)), As(GuardR, 1) };
        static readonly Key[] ThrowL = { new Key(0, V(-0.12f, -0.12f, 0.5f), V(0.3f, 0.3f, 1), V(1, 0, 0)), new Key(0.35f, V(-0.3f, -0.1f, 0.42f), V(0, 0.3f, 1), V(1, 0, 0)), new Key(0.62f, V(0.34f, -0.24f, 0.5f), V(1, 0, 0.3f), V(0, -1, 0)), As(GuardL, 1) };
        static readonly Key[] ThrowR = { new Key(0, V(0.12f, -0.12f, 0.5f), V(-0.3f, 0.3f, 1), V(-1, 0, 0)), new Key(0.35f, V(0.0f, -0.1f, 0.44f), V(-0.3f, 0.3f, 1), V(-1, 0, 0)), new Key(0.62f, V(0.5f, -0.22f, 0.24f), V(1, 0, -0.2f), V(0, -1, 0)), As(GuardR, 1) };
        static readonly Key[] LiftR = { GuardR, new Key(0.45f, V(0.24f, -0.52f, 0.42f), V(0, -0.8f, 0.6f), V(0, -0.5f, -0.8f)), As(GuardR, 1) };

        // Whatever is in the right hand: where the grip is, which way it points, which way its edge leads.
        static readonly Key Carry = new Key(0, V(0.24f, -0.12f, 0.24f), V(0.15f, 1, 0.12f), V(0, 0.1f, 1));
        static readonly Key[] SwingR = { Carry, new Key(0.28f, V(0.4f, 0.05f, 0.0f), V(0.6f, 0.75f, -0.6f), V(-0.5f, 0, 0.8f)), new Key(0.46f, V(0.12f, 0.0f, 0.46f), V(0.25f, 0.25f, 1), V(-1, 0, 0.2f)), new Key(0.64f, V(-0.26f, -0.12f, 0.34f), V(-1, -0.1f, 0.3f), V(-0.3f, 0, -1)), As(Carry, 1) };
        static readonly Key[] SwingL = { Carry, new Key(0.28f, V(-0.22f, 0.04f, 0.26f), V(-0.8f, 0.6f, -0.2f), V(0.5f, 0, 0.8f)), new Key(0.46f, V(0.08f, 0.0f, 0.46f), V(-0.2f, 0.2f, 1), V(1, 0, 0.2f)), new Key(0.64f, V(0.42f, -0.12f, 0.22f), V(1, -0.1f, 0.3f), V(0.3f, 0, -1)), As(Carry, 1) };
        static readonly Key[] OverR = { Carry, new Key(0.32f, V(0.2f, 0.34f, 0.02f), V(0, 0.5f, -1), V(0, 1, 0.4f)), new Key(0.47f, V(0.08f, 0.05f, 0.46f), V(0, 0.4f, 1), V(0, -1, 0.4f)), new Key(0.62f, V(0.04f, -0.3f, 0.4f), V(0, -0.5f, 1), V(0, -1, -0.4f)), As(Carry, 1) };
        static readonly Key[] TossR = { Carry, new Key(0.36f, V(0.38f, 0.28f, -0.08f), V(0.2f, 0.9f, -0.5f), V(0, 0.2f, 1)), new Key(0.52f, V(0.06f, 0.14f, 0.56f), V(0, 0.4f, 1), V(0, -1, 0.3f)), new Key(0.75f, V(-0.05f, -0.2f, 0.4f), V(0, -0.3f, 1), V(0, -1, 0)), As(GuardR, 1) };

        static Key At(Key[] keys, float t)
        {
            int i = 0; while (i < keys.Length - 2 && t > keys[i + 1].t) i++;
            var a = keys[i]; var b = keys[i + 1]; float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.t, b.t, t));
            return new Key(t, Vector3.Lerp(a.at, b.at, k), Vector3.Slerp(a.knuckles.normalized, b.knuckles.normalized, k), Vector3.Slerp(a.palm.normalized, b.palm.normalized, k));
        }

        static float Ease(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        /// Loads one way, whips through the other, and settles.
        static float Whip(float from, float to, float t) => Mathf.Lerp(from, to, Ease(0.2f, 0.48f, t)) * Ease(0, 0.18f, t) * (1 - Ease(0.6f, 1, t));

        void LateUpdate()
        {
            if (!Bind() || !body.Real || body.Limp || body.Body.localRotation != Quaternion.identity && Now == Move.None) { if (held != null) held.Show(body != null && !body.Limp); return; }
            float dt = Time.deltaTime;
            bool away = body.Current == "roll" || (body.Current == "jump" || body.Current == "climb") && Now == Move.None;
            ready = Mathf.MoveTowards(ready, Ready && !away ? 1 : 0, dt * 5);
            busy = Mathf.MoveTowards(busy, Now != Move.None ? 1 : 0, dt * 9);
            if (Now != Move.None) { last = Now; lastT = T; }
            if (ready <= 0.001f && busy <= 0.001f && held == null) return;
            var yaw = Quaternion.Euler(0, transform.eulerAngles.y, 0);
            var fwd = yaw * Vector3.forward; var right = yaw * Vector3.right; var up = Vector3.up;
            var doing = busy > 0.001f ? last : Move.None; float t = Now != Move.None ? T : lastT, b = Mathf.SmoothStep(0, 1, busy), r = Mathf.SmoothStep(0, 1, ready);

            // A punch comes from the hips: the trunk turns into it.
            float twist = doing switch
            {
                Move.Jab => Whip(-6, 16, t), Move.Cross => Whip(14, -30, t), Move.HookLeft => Whip(-26, 32, t), Move.HookRight => Whip(28, -34, t), Move.Uppercut => Whip(20, -24, t),
                Move.Body => Whip(-22, 26, t), Move.Throw => Whip(-24, 52, t), Move.Swing => Whip(34, -40, t), Move.SwingBack => Whip(-34, 38, t), Move.Toss => Whip(28, -26, t), _ => 0
            };
            float lean = doing switch { Move.Uppercut => Whip(20, -8, t), Move.Body => 20 * Mathf.Sin(Mathf.Clamp01(t * 1.2f) * Mathf.PI), Move.Block => 8, Move.Shove => Whip(-6, 18, t), Move.Overhead => Whip(-14, 22, t), Move.Throw => 16 * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI), Move.Lift => 34 * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI), Move.None => 0, _ => 7 * Mathf.Sin(Mathf.Clamp01(t * 1.3f) * Mathf.PI) };
            // Side on, chin down.
            Turn(abdomen, up, 14 * r + twist * 0.55f * b); Turn(torso, up, twist * 0.45f * b);
            Turn(abdomen, right, 5 * r + lean * b);
            if (neck != null) { Turn(neck, up, -14 * r - twist * 0.75f * b); Turn(neck, right, -lean * 0.4f * b + 4 * r); }

            var mid = (upper[0].position + upper[1].position) / 2;
            // Through your own eyes the hands work in front of the view, wherever you look.
            var eye = body.transform == Avatar.Player ? CameraRig.EyeCam : null; float low = 0;
            if (eye != null) { yaw = eye.rotation; mid = eye.position + yaw * V(0, -0.06f, 0.02f); fwd = yaw * Vector3.forward; right = yaw * Vector3.right; up = yaw * Vector3.up; low = -0.075f; }
            Vector3 P(Vector3 v) => mid + yaw * v;

            float beat = Time.time * 2.6f + seed, sag = Tired * 0.13f, shake = Shake > 0.01f ? Shake * 0.006f : 0;
            Vector3 breathe = V(Mathf.Sin(beat * 0.5f) * 0.007f, Mathf.Sin(beat) * 0.012f - sag, Mathf.Cos(beat * 0.7f) * 0.008f);
            bool armed = held != null;

            Key l = GuardL, h = armed ? Carry : GuardR; Key[] kl = null, kr = null; bool aimed = false; float contact = 0;
            switch (doing)
            {
                case Move.Jab: kl = JabL; aimed = true; break;
                case Move.Cross: kr = CrossR; aimed = true; break;
                case Move.HookLeft: kl = HookL; aimed = true; break;
                case Move.HookRight: kr = HookR; aimed = true; break;
                case Move.Uppercut: kr = UpperR; aimed = true; break;
                case Move.Body: kl = BodyL; aimed = true; break;
                case Move.Block: kl = BlockL; if (!armed) kr = BlockR; break;
                case Move.Shove: kl = ShoveL; if (!armed) kr = ShoveR; aimed = true; break;
                case Move.Throw: kl = ThrowL; if (!armed) kr = ThrowR; break;
                case Move.Swing: kr = SwingR; aimed = true; break;
                case Move.SwingBack: kr = SwingL; aimed = true; break;
                case Move.Overhead: kr = OverR; aimed = true; break;
                case Move.Toss: kr = TossR; break;
                case Move.Lift: if (!armed) kr = LiftR; break;
            }
            if (aimed) contact = Ease(0.24f, 0.44f, t) * (1 - Ease(0.56f, 0.74f, t));
            if (kl != null) { var k = At(kl, t); l = new Key(t, Vector3.Lerp(l.at, k.at, b), Vector3.Slerp(l.knuckles.normalized, k.knuckles, b), Vector3.Slerp(l.palm.normalized, k.palm, b)); }
            if (kr != null) { var k = At(kr, t); h = new Key(t, Vector3.Lerp(h.at, k.at, b), Vector3.Slerp(h.knuckles.normalized, k.knuckles, b), Vector3.Slerp(h.palm.normalized, k.palm, b)); }

            Vector3 left = P(l.at + breathe + V(0, low, 0)), hand = P(h.at + V(-breathe.x, breathe.y, breathe.z) + V(0, low, 0));
            Vector3 lk = yaw * l.knuckles, lp = yaw * l.palm, rk = yaw * h.knuckles, rp = yaw * h.palm;
            // The fist goes where the person is, not to a spot in the air: up to a tall chin, down to a short one.
            if (contact > 0.01f && On_ != null && !On_.Limp)
            {
                var parts = BodyParts.Of(On_); var goal = doing == Move.Body ? parts.Chest - Vector3.up * 0.24f : doing == Move.Shove ? parts.Chest : parts.Head - Vector3.up * (doing == Move.Uppercut ? 0.15f : 0.09f);
                var off = goal - mid; if (off.magnitude < 1.05f)
                {
                    float skin = doing == Move.Shove || doing == Move.Body ? 0.17f : 0.13f; var to = goal - off.normalized * (skin + (armed && kr != null ? held.Kind.Long * 0.6f : 0));
                    if (kl != null) left = Vector3.Lerp(left, to + (doing == Move.Shove ? -right * 0.13f : Vector3.zero), contact * 0.85f * b);
                    if (kr != null) hand = Vector3.Lerp(hand, to + (doing == Move.Shove ? right * 0.13f : Vector3.zero), contact * 0.85f * b);
                }
            }
            if (doing == Move.Hold && On_ != null && !On_.Limp)
            {
                // Two fists in the front of their shirt.
                var parts = BodyParts.Of(On_); var chest = parts.Chest + Vector3.up * 0.13f; var into = (chest - mid).normalized; float strain = Mathf.Sin(Time.time * 17) * 0.006f;
                left = Vector3.Lerp(left, chest - into * 0.15f - right * 0.08f + up * strain, b); hand = Vector3.Lerp(hand, chest - into * 0.15f + right * 0.08f - up * strain, b);
                lk = Vector3.Slerp(lk, into + up * 0.2f, b); lp = Vector3.Slerp(lp, right, b); if (!armed) { rk = Vector3.Slerp(rk, into + up * 0.2f, b); rp = Vector3.Slerp(rp, -right, b); }
            }
            if (shake > 0) { left += Random.insideUnitSphere * shake; hand += Random.insideUnitSphere * shake; }

            float reachL = Mathf.Max(r, b), reachR = reachL;
            if (reachL > 0.01f)
            {
                GunHold.Reach(upper[0], lower[0], fist[0], Vector3.Lerp(fist[0].position, left, reachL), -right * (doing == Move.HookLeft ? 1.6f : 0.6f) - up * (doing == Move.HookLeft ? 0.2f : 1));
                GunHold.Reach(upper[1], lower[1], fist[1], Vector3.Lerp(fist[1].position, hand, reachR), right * (doing == Move.HookRight ? 1.6f : 0.6f) - up * (doing == Move.HookRight ? 0.2f : 1));
            }
            bool open = doing == Move.Shove; float shut = open ? 1 - b * 0.9f : 1;
            if (reachL > 0.01f) { body.TurnHand(fist[0], Vector3.ProjectOnPlane(lp, lk).normalized, lk.normalized, reachL); body.Fist(0, shut * reachL); }
            if (!armed)
            {
                if (reachR > 0.01f) { body.TurnHand(fist[1], Vector3.ProjectOnPlane(rp, rk).normalized, rk.normalized, reachR); body.Fist(1, shut * reachR); }
                return;
            }
            // Holding something: rk is the way it points, rp the way its edge leads.
            if (reachR < 0.5f) { rk = Vector3.Slerp(yaw * V(0.1f, -0.75f, 0.7f), rk, reachR * 2); rp = Vector3.Slerp(yaw * V(0, 0.7f, 0.7f), rp, reachR * 2); }
            var blade = rk.normalized; var edge = Vector3.ProjectOnPlane(rp, blade).normalized; var palm = Vector3.Cross(edge, blade);
            body.TurnHand(fist[1], palm, edge, 1); body.Grip(1, 1);
            held.Show(true); held.transform.SetPositionAndRotation(fist[1].position + edge * 0.075f + palm * 0.026f, Quaternion.LookRotation(blade, -edge));
        }

        static void Turn(Transform t, Vector3 axis, float deg) { if (Mathf.Abs(deg) > 0.05f) t.rotation = Quaternion.AngleAxis(deg, axis) * t.rotation; }
    }
}
