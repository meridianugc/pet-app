using UnityEngine;

namespace PocketPet
{
    /// Somebody out on the street who just heard shots. They run, get down behind something, freeze, film it or call
    /// the police, and once it has been quiet for a while they walk back to where they were and carry on. Whoever
    /// normally moves them (Traffic, Stroller, the townspeople) leaves them alone meanwhile.
    public class Scared : MonoBehaviour
    {
        public enum Doing { Run, Hide, Freeze, Film, Call, Back, Watch }

        public Doing Now { get; private set; }
        public static System.Func<Vector3, bool> CanStand;

        Avatar look;
        Vector3 home, threat, goal; Quaternion turned;
        float calmAt, turnAt, wait, lift; bool there; int tries;

        public Vector3 Home => home;
        public Quaternion Turned => turned;
        /// Where they go back to, when it isn't where they stood when this began.
        public void Belongs(Vector3 at, Quaternion facing) { home = at; turned = facing; }

        /// Out of their own hands: scared, or taken hold of by somebody (Taken.cs).
        public static bool On(Avatar a) => a != null && (a.TryGetComponent<Scared>(out _) || a.TryGetComponent<Taken>(out _) || a.TryGetComponent<Acting>(out _));

        public static Scared Start(Avatar a, Doing what, Vector3 threat, Vector3 goal, float quiet)
        {
            var s = a.GetComponent<Scared>();
            if (s == null) { Acting.Drop(a, out var home, out var turned); s = a.gameObject.AddComponent<Scared>(); s.look = a; s.home = home; s.turned = turned; s.lift = Abroad.Here != null ? Mathf.Clamp(home.y - Abroad.Level(home.x, home.z, home.y + 0.4f), 0, 0.3f) : 0; }
            s.Now = what; s.threat = threat; s.goal = goal; s.there = false; s.tries = 0; s.calmAt = Time.time + quiet; s.wait = Random.Range(0, 0.35f);
            s.Dress();
            return s;
        }

        /// More shots: they stay scared, and somebody standing around too close makes a run for it.
        public void Again(Vector3 from, float quiet)
        {
            threat = from; calmAt = Time.time + quiet;
            if (Now == Doing.Back) { Now = Doing.Run; Dress(); }
            var d = transform.position - from; d.y = 0;
            if ((Now == Doing.Film || Now == Doing.Call) && d.sqrMagnitude < 12 * 12) { Now = Doing.Run; Dress(); }
        }

        void Dress()
        {
            look.LookAt = null;
            var hands = look.GetComponent<Gesture>(); if (hands == null) hands = look.gameObject.AddComponent<Gesture>();
            if (Now == Doing.Film) hands.Set(Gesture.Kind.Film); else if (Now == Doing.Call) hands.Set(Gesture.Kind.Call); else hands.Clear();
            if (Now == Doing.Hide || Now == Doing.Freeze) { var p = WoundPose.On(look); p.Arms = WoundPose.Hands.Head; }
            else WoundPose.Off(look);
        }

        void Update()
        {
            float dt = Time.deltaTime; if (look == null || dt <= 0) return;
            if (wait > 0) { wait -= dt; return; }
            var p = transform.position; var away = p - threat; away.y = 0; float far = away.magnitude;
            if (Time.time > calmAt && Now != Doing.Back) { Now = Doing.Back; goal = home; tries = 0; Dress(); }
            float crouch = 0;
            switch (Now)
            {
                case Doing.Run:
                    if (far > 45) { look.Play("idle", false, true); Face(-away, dt); break; }
                    if (Time.time > turnAt) { turnAt = Time.time + Random.Range(0.8f, 1.8f); goal = Quaternion.Euler(0, Random.Range(-28f, 28f), 0) * (far > 0.1f ? away / far : transform.forward); }
                    if (!Go(goal, 4.3f, dt)) { goal = Quaternion.Euler(0, Random.value < 0.5f ? 70 : -70, 0) * goal; if (++tries > 40) { Now = Doing.Freeze; Dress(); } }
                    break;
                case Doing.Hide:
                    var to = goal - p; to.y = 0;
                    if (!there && to.sqrMagnitude > 0.09f && tries < 40) { if (!Go(to.normalized, 4, dt)) tries += 2; }
                    else { there = true; look.Play("idle", false, true); Face(-away, dt); crouch = 1.15f; }
                    break;
                case Doing.Freeze: look.Play("idle", false, true); Face(-away, dt); crouch = 1.1f; break;
                case Doing.Film: case Doing.Call: case Doing.Watch:
                    // Nobody stands right next to a fight.
                    if (Now == Doing.Watch && far < 3 && far > 0.05f && Go(away / far, 1.5f, dt)) break;
                    look.Play("idle", false, true); Face(-away, dt); break;
                case Doing.Back:
                    var back = home - p; back.y = 0;
                    if (back.sqrMagnitude < 0.16f || tries > 25 || far > 60 && Unseen(p) && Unseen(home)) { Done(); return; }
                    if (!Go(back.normalized, 1.5f, dt)) tries++;
                    break;
            }
            var pose = GunPose.On(look); pose.Crouch = Mathf.MoveTowards(pose.Crouch, crouch, dt * 4);
        }

        static bool Unseen(Vector3 p)
        {
            var cam = Camera.main; if (cam == null) return true;
            var v = cam.WorldToViewportPoint(p + Vector3.up); return v.z < 0 || v.x < -0.1f || v.x > 1.1f || v.z > 90;
        }

        void Done()
        {
            transform.SetPositionAndRotation(home, turned);
            GunPose.On(look).Crouch = 0; WoundPose.Off(look);
            look.Play("walk", false, true); look.SetRate(1);
            Destroy(this);
        }

        void OnDisable() { if (look != null && gameObject.activeSelf == false) { transform.SetPositionAndRotation(home, turned); GunPose.On(look).Crouch = 0; WoundPose.Off(look); var g = look.GetComponent<Gesture>(); if (g != null) g.Clear(); Destroy(this); } }

        void Face(Vector3 way, float dt) { way.y = 0; if (way.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), dt * 7); }

        bool Go(Vector3 way, float speed, float dt)
        {
            var p = transform.position;
            foreach (float turn in Turns)
            {
                var d = Quaternion.Euler(0, turn, 0) * way; var q = p + d * (speed * dt); if (Abroad.Here != null) q.y = Abroad.Level(q.x, q.z, q.y + 0.4f) + lift; var ahead = p + d * 0.6f;
                if (CanStand != null && !CanStand(ahead) && CanStand(p)) continue;
                transform.position = q; Face(d, dt); look.Play(speed > 2.5f ? "run" : "walk", false, true); return true;
            }
            look.Play("idle", false, true); return false;
        }
        static readonly float[] Turns = { 0, 32, -32, 64, -64 };
    }
}
