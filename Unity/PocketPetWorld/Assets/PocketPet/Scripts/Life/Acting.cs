using UnityEngine;

namespace PocketPet
{
    /// Somebody on the street doing something because of what just happened, or because of who they met: talking, arguing,
    /// shouting at you, walking up to you, jumping out of a car's way, lying on the ground. Whoever normally moves them
    /// leaves them alone meanwhile (Scared.On), and afterwards they walk back to where they were. LifeMinds.cs decides.
    public class Acting : MonoBehaviour
    {
        public enum Doing { Chat, Argue, Yell, March, Leap, Down, Avoid, Stare, Film, Call, HandsUp, Help, Wave, Rant, Dance, Sway, Smoke, Gaze, Lie, Bolt, Greet, Back }

        public Doing Now { get; private set; }
        public Acting With { get; private set; }
        /// They reached you (March) or whoever is lying there (Help).
        public System.Action<Avatar> Reached;
        public float Since => Time.time - began;
        public Vector3 Home => home;
        public Quaternion Turned => turned;

        const float Fall = 0.9f, Rise = 1.3f;
        Avatar look; Transform eye; Vector3 home, spot, push; Quaternion turned; Gesture hands; Groove groove; GameObject joint; ParticleSystem puff; float puffAt;
        float began, until, lift, wait, gestureAt; int tries; bool reached, leaving;

        public static bool On(Avatar a) => a != null && a.TryGetComponent<Acting>(out _);
        public static Acting Of(Avatar a) => a != null && a.TryGetComponent<Acting>(out var x) ? x : null;

        /// what, for how long, and about whom or what. Afterwards they go back to where they stood when it began.
        public static Acting Start(Avatar a, Doing what, float seconds, Transform about, Vector3 from = default)
        {
            if (a == null || a.Limp || a.TryGetComponent<Scared>(out _) || Taken.On(a)) return null;
            if (!a.TryGetComponent<Acting>(out var s))
            {
                s = a.gameObject.AddComponent<Acting>(); s.look = a; s.home = a.transform.position; s.turned = a.transform.rotation;
                s.lift = Abroad.Here != null ? Mathf.Clamp(s.home.y - Abroad.Level(s.home.x, s.home.z, s.home.y + 0.4f), 0, 0.3f) : 0;
                if (!a.TryGetComponent(out s.hands)) s.hands = a.gameObject.AddComponent<Gesture>();
            }
            else if (s.Now == Doing.Down || s.leaving) return null;
            s.Part(); s.Now = what; s.eye = about; s.spot = about != null ? about.position : from; s.began = Time.time; s.until = Time.time + seconds; s.reached = false; s.tries = 0; s.gestureAt = 0; s.wait = 0; s.push = Vector3.zero; s.Reached = null;
            s.Dress(); return s;
        }

        /// Two people stop for each other.
        public static bool Pair(Avatar a, Avatar b, bool argue, float seconds)
        {
            var what = argue ? Doing.Argue : Doing.Chat; var x = Start(a, what, seconds, b.transform); if (x == null) return false;
            var y = Start(b, what, seconds, a.transform); if (y == null) { x.Over(); return false; }
            x.With = y; y.With = x; return true;
        }

        /// Out of the way, sideways.
        public void To(Vector3 at) { spot = at; }
        public void Late(float seconds) { wait = seconds; }
        public void Pushed(Vector3 v) { push = v; push.y = 0; }

        /// Somebody else has them now (shots, a fight): no walking back first.
        public static void Drop(Avatar a, out Vector3 home, out Quaternion turned)
        {
            home = a.transform.position; turned = a.transform.rotation; if (!a.TryGetComponent<Acting>(out var s) || s.leaving) return;
            home = s.home; turned = s.turned; s.leaving = true; s.Part(); s.Undress(); Destroy(s);
        }

        public void Over() { if (Now != Doing.Back) { Part(); Now = Doing.Back; tries = 0; Dress(); } }

        void Part() { var w = With; With = null; if (w != null && w.With == this) { w.With = null; w.until = Mathf.Min(w.until, Time.time + 0.6f); } }

        void Undress() { Props(); hands.Clear(); WoundPose.Off(look); GunPose.On(look).Crouch = 0; look.OnFloor(null, 0); look.LookAt = null; look.SetRate(1); }

        void Dress()
        {
            Props(); look.LookAt = null; look.OnFloor(null, 0); GunPose.On(look).Crouch = 0;
            if (Now == Doing.HandsUp) WoundPose.On(look).Arms = WoundPose.Hands.Up; else WoundPose.Off(look);
            if (Now == Doing.Film) hands.Set(Gesture.Kind.Film); else if (Now == Doing.Call) hands.Set(Gesture.Kind.Call); else if (Now == Doing.Wave) hands.Set(Gesture.Kind.Wave); else if (Now == Doing.Yell) hands.Set(Gesture.Kind.Point); else if (Now == Doing.Rant) hands.Set(Gesture.Kind.Preach); else if (Now == Doing.Smoke) hands.Set(Gesture.Kind.Sip, null, false); else hands.Clear();
            if (Now == Doing.Dance || Now == Doing.Sway) { if (groove == null && !TryGetComponent(out groove)) groove = gameObject.AddComponent<Groove>(); groove.Restart(); groove.Now = Groove.Mode.Dance; groove.Style = Random.Range(0, 6); groove.Energy = Now == Doing.Dance ? 1.15f : 0.35f; groove.enabled = true; }
        }

        void Props() { if (groove != null) { groove.Now = Groove.Mode.Off; groove.enabled = false; } if (joint != null) Destroy(joint); joint = null; if (puff != null) { puff.Stop(true, ParticleSystemStopBehavior.StopEmitting); Destroy(puff.gameObject, 2.5f); puff = null; } }

        void Update()
        {
            float dt = Time.deltaTime; if (look == null || dt <= 0 || leaving) return; if (look.Limp) { leaving = true; Destroy(this); return; }
            if (wait > 0) { wait -= dt; return; }
            float now = Time.time, t = now - began; var p = transform.position; if (eye != null) spot = Now == Doing.Leap ? spot : eye.position; var to = spot - p; to.y = 0; float far = to.magnitude;
            if (Now == Doing.Down) { Lie(t, dt); return; }
            if (now > until && Now != Doing.Back) { Over(); return; }
            switch (Now)
            {
                case Doing.Chat: case Doing.Argue:
                    if (With == null && t > 1) { Over(); return; }
                    if (far > (Now == Doing.Argue ? 1.15f : 1.4f) && far < 6) { Go(to / far, 1.2f, dt); break; }
                    Stand(to, dt); Talk(now); break;
                case Doing.March:
                    if (far > 17) { Over(); return; }
                    if (far > 1.35f) { if (!Go(to / far, far > 6 ? 2.4f : 1.9f, dt) && ++tries > 50) { Over(); return; } break; }
                    Stand(to, dt); if (!reached) { reached = true; hands.Set(Gesture.Kind.Point); var tell = Reached; Reached = null; tell?.Invoke(look); } break;
                case Doing.Help:
                    if (far > 1.3f && !reached) { if (!Go(to / far, 2.6f, dt) && ++tries > 50) Over(); break; }
                    if (!reached) { reached = true; var tell = Reached; Reached = null; tell?.Invoke(look); }
                    Stand(to, dt); var low = GunPose.On(look); low.Crouch = Mathf.MoveTowards(low.Crouch, 1, dt * 3); break;
                case Doing.Leap:
                    if (far > 0.12f && t < 0.85f) { Go(to / far, 5.2f, dt); break; }
                    Over(); return;
                case Doing.Avoid:
                    if (far > 20) { Over(); return; }
                    if (now > gestureAt) { gestureAt = now + Random.Range(1f, 2.2f); push = Quaternion.Euler(0, Random.Range(-35f, 35f), 0) * (far > 0.1f ? -to / far : transform.forward); }
                    if (!Go(push, 2.1f, dt)) gestureAt = 0; break;
                case Doing.Bolt: if (!Go(transform.forward, 4.6f, dt)) { Over(); return; } break;
                case Doing.Greet:
                    if (far > 14) { Over(); return; } if (far > 1.9f && !reached) { if (!Go(to / far, 1.2f, dt) && ++tries > 50) Over(); break; }
                    Stand(to, dt); if (!reached) { reached = true; hands.Set(Gesture.Kind.Wave); until = Mathf.Min(until, now + 4); var tell = Reached; Reached = null; tell?.Invoke(look); } break;
                case Doing.Smoke:
                    Stand(to, dt); if (puff == null || joint == null) Life.Joint(look, this, ref joint, ref puff); if (now > puffAt) { puffAt = now + Random.Range(3f, 5.5f); puff.transform.position = BodyParts.Of(look).Head + transform.forward * 0.14f - Vector3.up * 0.05f; puff.Emit(7); } break;
                case Doing.Lie:
                    float down = 1.7f, up = 2.2f, end = until - began; look.Play("idle", false, true); if (t < down) look.OnFloor("drop", t / down); else if (t < end - up) look.OnFloor("knockback", 1); else look.OnFloor("getup", 1 - (until - now) / up); break;
                case Doing.Gaze: look.LookAt = BodyParts.Of(look).Head + to.normalized * 10 + Vector3.up * 4; Stand(to, dt); break;
                case Doing.Dance: case Doing.Sway: look.Play("idle", false, true); break;
                case Doing.Back:
                    var back = home - p; back.y = 0; if (back.sqrMagnitude < 0.12f || tries > 25) { Done(); return; }
                    if (!Go(back.normalized, 1.35f, dt)) tries++; break;
                default: Stand(to, dt); break;
            }
        }

        void Talk(float now)
        {
            if (now < gestureAt) return; gestureAt = now + Random.Range(1.6f, 4); bool mine = With != null && With.hands != null && (With.hands.Now == Gesture.Kind.None || Now == Doing.Argue);
            if (!mine) { hands.Clear(); return; } float r = Random.value;
            hands.Set(Now == Doing.Argue ? r < 0.5f ? Gesture.Kind.Point : r < 0.8f ? Gesture.Kind.Talk : Gesture.Kind.Arms : r < 0.75f ? Gesture.Kind.Talk : Gesture.Kind.None);
        }

        /// Knocked down: over backwards, a moment on the ground, and up again.
        void Lie(float t, float dt)
        {
            float rest = until - began; look.Play("idle", false, true);
            if (t < Fall) { look.OnFloor("knockback", t / Fall); if (push.sqrMagnitude > 0.01f) { Shift(transform.position + push * (dt * Mathf.Clamp01(1 - t / Fall))); } }
            else if (t < Fall + rest) look.OnFloor("knockback", 1);
            else if (t < Fall + rest + Rise) look.OnFloor("getup", (t - Fall - rest) / Rise);
            else { look.OnFloor(null, 0); began = Time.time; var tell = Reached; Reached = null; Now = Doing.Stare; until = Time.time + 1; tell?.Invoke(look); }
        }

        void Stand(Vector3 to, float dt) { look.Play("idle", false, true); if (to.sqrMagnitude > 0.02f) Face(to, dt, 7); }
        void Face(Vector3 way, float dt, float quick) { way.y = 0; if (way.sqrMagnitude > 0.001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), dt * quick); }
        void Shift(Vector3 q) { if (Scared.CanStand != null && !Scared.CanStand(q) && Scared.CanStand(transform.position)) return; if (Abroad.Here != null) q.y = Abroad.Level(q.x, q.z, q.y + 0.4f) + lift; transform.position = q; }

        static readonly float[] Turns = { 0, 32, -32, 64, -64 };
        bool Go(Vector3 way, float speed, float dt)
        {
            var p = transform.position; way.y = 0;
            foreach (float turn in Turns)
            {
                var d = Quaternion.Euler(0, turn, 0) * way; var ahead = p + d * 0.6f; if (Scared.CanStand != null && !Scared.CanStand(ahead) && Scared.CanStand(p)) continue;
                Shift(p + d * (speed * dt)); Face(d, dt, 9); look.Play(speed > 2.5f ? "run" : "walk", false, true); look.SetRate(speed > 2.5f ? 1 : Mathf.Clamp(speed / 1.35f, 0.8f, 1.5f)); return true;
            }
            look.Play("idle", false, true); return false;
        }

        void Done() { leaving = true; Undress(); transform.SetPositionAndRotation(home, turned); look.Play("walk", false, true); Destroy(this); }

        void OnDisable() { if (look == null || leaving || gameObject.activeSelf) return; leaving = true; Part(); Undress(); transform.SetPositionAndRotation(home, turned); Destroy(this); }
    }
}
