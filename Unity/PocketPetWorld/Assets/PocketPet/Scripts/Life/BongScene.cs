using System;
using UnityEngine;

namespace PocketPet
{
    /// Smoking the bong, start to finish, by hand: lean over, take it round the neck and the beaker, set it in the lap, tip
    /// ground flower out of the jar into the bowl, pick up the lighter, light it with the mouth on the tube, clear it, hold
    /// it, blow it out, cough, and put it all back. It's one clock: every hand, every object, the smoke, the face and the
    /// view are worked out from the same second, so it can be stopped anywhere. Order 61: after everything else that poses a body.
    [DefaultExecutionOrder(61)]
    public class BongScene : MonoBehaviour
    {
        public const float Long = 18, Inhaled = 13;

        public BongArt.Set Set { get; private set; }
        /// Which second it is, or less than 0 when it's over or called off.
        Func<float> clock; CameraRig rig; Action over;
        public bool On { get; private set; }
        public float At { get; private set; }

        Avatar body; Transform bound, abdomen, torso, neck, head; readonly Transform[] upper = new Transform[2], lower = new Transform[2], fist = new Transform[2];
        float lean, extra, twist, last, ending = -1; Vector3 mouth; Quaternion face; AudioSource sound; bool lit, pulled, blew, coughed;
        ParticleSystem plume, wisp; float keptNear; Vector3 eye, eyeTo; readonly Vector3[] was = new Vector3[3]; readonly Quaternion[] wasTurn = new Quaternion[3];

        public static BongScene For(Avatar a) { var s = a.GetComponent<BongScene>(); if (s == null) { s = a.gameObject.AddComponent<BongScene>(); s.body = a; s.enabled = false; } return s; }

        public void Begin(BongArt.Set set, Func<float> seconds, CameraRig view, Action done)
        {
            Set = set; clock = seconds; rig = view; over = done; On = enabled = true; ending = -1; lean = extra = twist = last = At = 0; lit = pulled = blew = coughed = false; Set.Home(); Bind();
            if (sound == null) { sound = gameObject.AddComponent<AudioSource>(); sound.playOnAwake = false; }
            sound.spatialBlend = view != null ? 0 : 1; sound.maxDistance = 14; sound.rolloffMode = AudioRolloffMode.Linear;
            if (view != null) { keptNear = view.Cam.nearClipPlane; view.Mode = CameraRig.View.Scope; }
        }

        bool Bind()
        {
            if (body == null || body.Body == null) return false; if (body.Body == bound && fist[1] != null) return true; bound = body.Body;
            foreach (var t in bound.GetComponentsInChildren<Transform>())
            {
                int s = t.name.EndsWith(".R") ? 1 : 0;
                switch (t.name)
                {
                    case "Abdomen": abdomen = t; break; case "Torso": torso = t; break; case "Neck": neck = t; break; case "Head": head = t; break;
                    case "UpperArm.L": case "UpperArm.R": upper[s] = t; break; case "LowerArm.L": case "LowerArm.R": lower[s] = t; break; case "Fist.L": case "Fist.R": fist[s] = t; break;
                }
            }
            return abdomen != null && torso != null && neck != null && head != null && fist[0] != null && fist[1] != null;
        }

        /// 0 before a, 1 after b, and no corners in between.
        static float Go(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        static void Turn(Transform b, Vector3 axis, float deg) { if (deg != 0) b.rotation = Quaternion.AngleAxis(deg, axis) * b.rotation; }

        struct Hold { public Vector3 Wrist, Palm, Fingers; }
        static Hold Mix(Hold a, Hold b, float k) => k <= 0 ? a : k >= 1 ? b : new Hold { Wrist = Vector3.Lerp(a.Wrist, b.Wrist, k), Palm = Vector3.Slerp(a.Palm, b.Palm, k), Fingers = Vector3.Slerp(a.Fingers, b.Fingers, k) };
        /// A hand round something upright: side -1 from the left, 1 from the right, its palm against it and the fingers going round
        /// the front. What's held lies across the palm, where the fingers close (measured on the bodies), so the wrist is behind it.
        Hold Round(Vector3 middle, Quaternion turn, float radius, int side, float off = 0, float wrap = 0.28f)
        {
            Vector3 fingers = (turn * new Vector3(-side * wrap, 0.02f, 1)).normalized, palm = turn * new Vector3(-side, 0, 0.25f); palm = (palm - fingers * Vector3.Dot(palm, fingers)).normalized;
            return new Hold { Wrist = middle - fingers * (0.080f * size) - palm * (radius + 0.015f * size + off), Palm = palm, Fingers = fingers };
        }
        float size = 1;     // of their hands: 1 a small one

        void LateUpdate()
        {
            if (!On) { enabled = false; return; }
            float dt = Time.deltaTime, t = ending >= 0 ? last : clock();
            if (ending < 0 && (t < 0 || Set.Bong == null || t >= Long)) { bool early = t >= 0 && t < Long || t < 0 && last < Long - 0.5f; ending = early ? 0 : 1; t = last; if (early && sound != null) sound.Stop(); if (Set.Bong != null) { Keep(0, Set.Bong); Keep(1, Set.Jar); Keep(2, Set.Lighter); } if (rig != null) LetViewGo(); }
            if (ending >= 0) { ending += dt / 0.35f; if (ending >= 1 || Set.Bong == null) { Finish(); return; } }
            last = At = t; if (!Bind()) return;
            float k = ending >= 0 ? 1 - ending : 1; body.Still = true;

            // ---------- The body ----------
            var turn = Quaternion.Euler(0, transform.eulerAngles.y, 0); Vector3 up = Vector3.up, fwd = turn * Vector3.forward, right = turn * Vector3.right; Vector3 W(float x, float y, float z) => transform.position + turn * new Vector3(x, y, z);
            var table = Set.Table.TransformPoint(Set.BongAt); float side = Vector3.Dot(table - transform.position, right) >= 0 ? 1 : -1;
            float reach = Mathf.Max(Go(0, 0.9f, t) - Go(1.5f, 2.7f, t), Mathf.Max(Go(2.8f, 3.4f, t) - Go(3.6f, 4.4f, t), Mathf.Max(Go(5.7f, 6.2f, t) - Go(7.0f, 7.6f, t), Go(14.9f, 15.5f, t) - 0.9f * Go(15.65f, 16.1f, t) + 0.9f * Go(16.45f, 17.0f, t) - Go(17.2f, 17.95f, t))));
            float sip = Go(7.1f, 8.0f, t) - Go(11.6f, 12.3f, t), held = Go(11.4f, 11.9f, t) - Go(12.8f, 13.1f, t), blow = Go(12.9f, 13.3f, t) - Go(15.0f, 15.5f, t);
            float cough = t > 14.5f && t < 15.7f ? Mathf.Abs(Mathf.Sin((t - 14.5f) / 1.2f * Mathf.PI * 3)) * (1 - (t - 14.5f) / 1.2f) : 0;
            float want = 30 * reach + 27 * sip + 8 * (1 - reach) * (1 - sip) * Go(2, 3, t) * (1 - blow) * (1 - held) - 9 * blow - 2 * held;
            twist = Mathf.Lerp(twist, side * 10 * reach, 1 - Mathf.Exp(-dt * 6));
            // The clip slumps over its knees: sit up a little first, then lean as far as this moment takes.
            var spine = neck.position - abdomen.position; float slump = Mathf.Atan2(Vector3.Dot(spine, fwd), Vector3.Dot(spine, up)) * Mathf.Rad2Deg, settle = Go(0, 0.7f, t) * (1 - Go(17.2f, 17.95f, t)) * k; Slump = slump;
            lean = want + extra * reach; float deg = lean * k + (2 - slump) * settle; Turn(abdomen, right, deg + 13 * cough * k); Turn(torso, right, lean * k * 0.18f); Turn(abdomen, up, twist * k); Turn(torso, up, twist * 0.5f * k); Turn(abdomen, fwd, -side * 12 * reach * k);
            float fore = (fist[1].position - lower[1].position).magnitude; size = Mathf.Clamp(fore / 0.217f, 0.9f, 1.35f); var lips = Gesture.Lips(fore);

            // ---------- Where everything is ----------
            Quaternion lapTurn = Quaternion.AngleAxis(6, right) * turn, lipTurn = Quaternion.AngleAxis(-19, right) * turn; Vector3 lap = W(0.01f * side, 0.235f, 0.305f);
            // What the eyes follow: the bong, the jar, the bowl, the lighter, the flame, then nothing at all.
            float back = Go(16.05f, 17.05f, t), lift = Go(1.5f, 2.7f, t) * (1 - back);
            var bongAt = Vector3.Lerp(table, lap, lift) + (up * 0.10f + right * side * 0.07f + fwd * 0.05f) * Mathf.Sin(Mathf.PI * lift); var bongTurn = Quaternion.Slerp(Set.Table.rotation, lapTurn, lift);
            Vector3 jarHome = Set.Table.TransformPoint(Set.JarAt), lighterHome = Set.Table.TransformPoint(Set.LighterAt);
            Vector3 see = bongAt + up * 0.2f; see = Vector3.Lerp(see, jarHome, Go(2.6f, 3.0f, t) - Go(3.7f, 4.3f, t)); see = Vector3.Lerp(see, lighterHome, Go(5.9f, 6.3f, t) - Go(7.0f, 7.5f, t)); see = Vector3.Lerp(see, lighterHome, Go(14.9f, 15.3f, t) - Go(15.7f, 16.1f, t));
            // Where the face should point, and as much more or less than it does now.
            var to = Quaternion.Inverse(turn) * (see - head.position); var now = Quaternion.Inverse(turn) * (body.FaceTurn(head) * Vector3.forward); float yawNow = Mathf.Atan2(now.x, now.z) * Mathf.Rad2Deg, downNow = -Mathf.Asin(Mathf.Clamp(now.y, -1, 1)) * Mathf.Rad2Deg;
            float look = (1 - sip) * (1 - Mathf.Max(held, blow)); float yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -50, 50) * look, down = Mathf.Lerp(4, Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -15, 46), look);
            down = Mathf.Lerp(down, 20, sip); down = Mathf.Lerp(down, -3, held); down = Mathf.Lerp(down, -13, blow) + 20 * cough;
            yaw = Mathf.Clamp(yaw - yawNow, -55, 55) * settle; down = Mathf.Clamp(down - downNow, -50, 42) * settle; Turn(neck, up, yaw * 0.4f); Turn(head, up, yaw * 0.6f); Turn(neck, right, down * 0.4f); Turn(head, right, down * 0.6f);
            face = body.FaceTurn(head); mouth = head.position + face * lips;

            var lipAt = mouth - lipTurn * Vector3.up * (BongArt.Tall - 0.004f) + face * Vector3.forward * 0.004f; bongAt = Vector3.Lerp(bongAt, lipAt, sip); bongTurn = Quaternion.Slerp(bongTurn, lipTurn, sip);
            var bowl = bongAt + bongTurn * BongArt.Bowl;
            // The jar: over the bowl, tipped, a couple of taps, back.
            float jarOut = Go(3.6f, 4.5f, t) - Go(5.75f, 6.4f, t), tip = Go(4.4f, 4.85f, t) - Go(5.55f, 5.85f, t), shake = tip > 0.9f ? Mathf.Sin(t * 26) * 5 : 0;
            var jarTurn = Quaternion.AngleAxis(side * (108 * tip + shake), fwd) * turn; var jarRim = bowl + up * Mathf.Lerp(0.16f, 0.045f, tip) + right * side * Mathf.Lerp(0.05f, 0.030f, tip);
            var jarAt = Vector3.Lerp(jarHome, jarRim - jarTurn * Vector3.up * BongArt.JarTall, jarOut) + up * 0.05f * Mathf.Sin(Mathf.PI * jarOut); jarTurn = Quaternion.Slerp(Set.Table.rotation, jarTurn, jarOut);
            // The lighter: its flame over the rim while the mouth is on the tube.
            float fireOut = Go(7.0f, 7.9f, t) - Go(15.0f, 15.7f, t), atBowl = Go(7.0f, 7.9f, t) - Go(10.9f, 11.6f, t);
            var fireTurn = Quaternion.AngleAxis(side * 38 * atBowl, fwd) * turn; var fireSpot = Vector3.Lerp(W(0.25f * side, 0.27f, 0.27f), bowl + right * side * 0.020f + up * 0.012f - fireTurn * Vector3.up * 0.050f, atBowl);
            var fireAt = Vector3.Lerp(lighterHome, fireSpot, fireOut) + up * 0.05f * Mathf.Sin(Mathf.PI * fireOut); fireTurn = Quaternion.Slerp(Set.Table.rotation, fireTurn, fireOut);
            if (ending >= 0)
            {
                // Called off: it all goes back on the table while you get up.
                float e = Mathf.SmoothStep(0, 1, ending); bongAt = Vector3.Lerp(was[0], table, e); bongTurn = Quaternion.Slerp(wasTurn[0], Set.Table.rotation, e); jarAt = Vector3.Lerp(was[1], jarHome, e); jarTurn = Quaternion.Slerp(wasTurn[1], Set.Table.rotation, e); fireAt = Vector3.Lerp(was[2], lighterHome, e); fireTurn = Quaternion.Slerp(wasTurn[2], Set.Table.rotation, e);
            }
            Set.Bong.SetPositionAndRotation(bongAt, bongTurn); Set.Jar.SetPositionAndRotation(jarAt, jarTurn); Set.Lighter.SetPositionAndRotation(fireAt, fireTurn);

            // ---------- The hands ----------
            // The hand on the table's side does the work: takes it round the neck, brings it over, then the jar and the lighter. The
            // other one meets it half way, wraps round the tube and keeps hold. Reaching out to the side, a hand comes at things from
            // where the shoulder is.
            int near = side > 0 ? 1 : 0, far = 1 - near, hand = near == 1 ? 1 : -1; Quaternion Out(float k1) => Quaternion.AngleAxis(hand * 40 * k1, up);
            float open = 0.035f * (1 - Go(0.8f, 1.25f, t)) + 0.035f * Go(16.9f, 17.2f, t), openFar = 0.04f * (1 - Go(2.2f, 2.6f, t)) + 0.04f * Go(15.95f, 16.2f, t);
            Hold low = Round(bongAt + bongTurn * new Vector3(0, 0.122f, 0), Out(1 - lift) * bongTurn, 0.034f, hand, open), high = Round(bongAt + bongTurn * new Vector3(0, 0.240f, 0), bongTurn, 0.024f, -hand, openFar);
            Hold jarHold = Round(jarAt + jarTurn * new Vector3(0, 0.034f, 0), jarTurn * Quaternion.AngleAxis(hand * (40 * (1 - jarOut) + 60 * tip), up), 0.0285f, hand), fireHold = Round(fireAt - fireTurn * Vector3.up * 0.006f, fireTurn * Quaternion.AngleAxis(hand * 40 * (1 - fireOut), up), 0.010f, hand, 0, 0.35f);
            Hold free(int s) => new Hold { Wrist = fist[s].position, Palm = s == 0 ? right : -right, Fingers = fwd - up * 0.2f };
            float from = Go(0, 1.0f, t), fromFar = Go(1.65f, 2.5f, t) * (1 - Go(15.95f, 16.7f, t)), till = 1 - Go(17.1f, 17.9f, t); var R = Mix(free(near), low, from);
            R = Mix(R, jarHold, Go(2.8f, 3.45f, t)); R = Mix(R, fireHold, Go(6.45f, 6.95f, t)); R = Mix(R, low, Go(15.7f, 16.05f, t));
            // Going from one thing to the next the hand comes up and over, not through.
            R.Wrist += up * 0.07f * (Mathf.Sin(Mathf.PI * Go(2.8f, 3.45f, t)) + Mathf.Sin(Mathf.PI * Go(6.45f, 6.95f, t)) + Mathf.Sin(Mathf.PI * Go(15.7f, 16.05f, t)));
            float w = k * till, shutFar = Mathf.Min(Go(2.35f, 2.7f, t), 1 - Go(15.9f, 16.15f, t)), on1 = Mathf.Min(Go(0.95f, 1.45f, t), 1 - Go(2.7f, 2.95f, t)), on2 = Mathf.Min(Go(3.35f, 3.6f, t), 1 - Go(6.35f, 6.5f, t)), on3 = Mathf.Min(Go(6.85f, 7.05f, t), 1 - Go(15.6f, 15.75f, t)), on4 = Mathf.Min(Go(16.0f, 16.2f, t), 1 - Go(16.9f, 17.2f, t));
            float shortBy = 0, miss = 0;
            void Arm(int s, Hold h, float shut, float w, float from)
            {
                float arm = (lower[s].position - upper[s].position).magnitude + (fist[s].position - lower[s].position).magnitude; if (w > 0.5f) shortBy = Mathf.Max(shortBy, (h.Wrist - upper[s].position).magnitude - arm * 0.97f);
                Gesture.Exactly(upper[s], lower[s], fist[s], h.Wrist, upper[s].position + right * (s == 0 ? -0.55f : 0.55f) - up * 0.75f - fwd * 0.10f, w); if (w > 0.98f && from > 0.98f) miss = Mathf.Max(miss, (h.Wrist - fist[s].position).magnitude); body.TurnHand(fist[s], h.Palm, h.Fingers, w * from); body.Grip(s, shut * k);
            }
            Arm(far, Mix(free(far), high, fromFar), shutFar * 0.92f, w * Go(0, 0.3f, fromFar), fromFar); Arm(near, R, Mathf.Max(on1 * 0.84f, Mathf.Max(on2 * 0.88f, Mathf.Max(on3, on4 * 0.84f))), w, from);
            // Too far to reach: lean in further, as anybody would. Close enough again: ease back.
            if (shortBy > 0) extra = Mathf.Min(24, extra + Mathf.Min(120, 40 + shortBy * 700) * dt); else if (shortBy < -0.03f) extra = Mathf.MoveTowards(extra, 0, 25 * dt);
            ShortBy = miss;

            // ---------- Flower, fire, water, smoke ----------
            float pour = Mathf.InverseLerp(4.75f, 5.6f, t); Set.Pack(Go(4.9f, 5.7f, t) * (1 - 0.55f * Go(8.4f, 11.5f, t))); Set.Char(Go(8.3f, 11, t));
            for (int i = 0; i < Set.Crumbs.Count; i++)
            {
                float u = (pour * 3 + i / (float)Set.Crumbs.Count) % 1; var c = Set.Crumbs[i]; bool show = pour > 0 && pour < 1 && tip > 0.7f; if (c.gameObject.activeSelf != show) c.gameObject.SetActive(show); if (!show) continue;
                var start = jarAt + jarTurn * new Vector3(-0.012f + 0.006f * (i % 5), BongArt.JarTall, -0.010f + 0.007f * (i % 4)); var end = bowl + new Vector3(0.008f * Mathf.Sin(i * 2.4f), -0.004f, 0.008f * Mathf.Cos(i * 2.4f)); var at = Vector3.Lerp(start, end, u); at.y = Mathf.Lerp(start.y, end.y, u * u); c.position = at;
            }
            bool flame = t > 7.98f && t < 10.9f && ending < 0; if (Set.Flame.gameObject.activeSelf != flame) { Set.Flame.gameObject.SetActive(flame); Set.Glow.enabled = flame; }
            float pull = Go(8.3f, 8.9f, t) - Go(11.5f, 11.8f, t);
            if (flame) { float f = 0.9f + 0.1f * Mathf.Sin(t * 41) + 0.07f * Mathf.Sin(t * 67); var toBowl = Vector3.Slerp(up, (bowl - Set.Flame.position).normalized, 0.65f * pull); Set.Flame.rotation = Quaternion.FromToRotation(Vector3.up, toBowl); Set.Flame.localScale = new Vector3(1.1f, f * Mathf.Min(1, (t - 7.98f) * 9), 1.1f); Set.Glow.intensity = 0.03f * f; }
            Set.Burn(Mathf.Clamp01(Go(8.35f, 9.0f, t) * (0.55f + 0.45f * pull) * (0.88f + 0.12f * Mathf.Sin(t * 23)) - 0.9f * Go(11.6f, 14.5f, t)));
            Set.Smoke(ending >= 0 ? 0 : Go(8.6f, 10.5f, t) * (1 - 0.97f * Go(10.95f, 11.65f, t)));
            for (int i = 0; i < Set.Bubbles.Count; i++)
            {
                var b = Set.Bubbles[i]; bool show = pull > 0.15f; if (b.gameObject.activeSelf != show) b.gameObject.SetActive(show); if (!show) continue;
                float u = (t * (2.1f + 0.23f * (i % 4)) + i * 0.37f) % 1, a = i * 2.4f + Mathf.Floor(t * 2.1f + i * 0.37f) * 1.7f, r = 0.010f + 0.030f * u * ((i % 3 + 1) / 3f); b.localPosition = new Vector3(Mathf.Cos(a) * r, 0.022f + 0.036f * u, 0.010f + Mathf.Sin(a) * r);
            }
            Smoke(t, pull, blow); Face(t, sip, held, blow, cough, k); Sounds(t);
            if (rig != null && ending < 0) View(t, W);
        }

        /// How far the clip leans over by itself, and how far the scene leans them, in degrees.
        public float Slump { get; private set; }
        public float Leaning => lean;
        public Quaternion FaceTurn => face;
        /// How far a hand is from what it should be holding, in meters: the tests read it.
        public float ShortBy { get; private set; }
        public Vector3 Mouth => mouth;
        public Vector3 Wrist(int s) => fist[s] != null ? fist[s].position : Vector3.zero;

        void Keep(int i, Transform t) { was[i] = t.position; wasTurn[i] = t.rotation; }

        void Face(float t, float sip, float held, float blow, float cough, float k)
        {
            float squint = 0.38f * sip + 0.25f * held + 0.5f * blow + 0.7f * cough;
            body.Lids = Mathf.Max(body.Lids, squint * k); body.Gape = Mathf.Max(0.42f * sip, Mathf.Max(0.55f * (Go(12.95f, 13.1f, t) - Go(14.6f, 14.9f, t)), 0.9f * cough)) * k; body.Grin = t > 15.6f ? Mathf.Max(body.Grin, 0.9f * Go(15.6f, 16.2f, t) * k) : sip + held + blow > 0.2f ? 0 : body.Grin;
        }

        void Sounds(float t)
        {
            if (ending >= 0) return;
            if (!lit && t > 7.86f) { lit = true; Play("bong_light", 0.9f); }
            if (!pulled && t > 8.4f) { pulled = true; Play("bong_rip", 0.95f); }
            if (!blew && t > 12.95f) { blew = true; Play("smoke_out", 0.55f); }
            if (!coughed && t > 14.5f) { coughed = true; Play("smoke_cough", 0.5f); }
        }
        void Play(string name, float loud) { var c = Resources.Load<AudioClip>("PocketPet/Audio/" + name); if (c != null) sound.PlayOneShot(c, loud); }

        /// What they breathe out, and the thread of smoke off the bowl.
        void Smoke(float t, float pull, float blow)
        {
            if (plume == null)
            {
                plume = Flames.Puffs(transform, "Breath of smoke", false, 0, 0.99f, 130);
                { var m = plume.main; m.loop = true; m.startLifetime = Flames.Two(1.7f, 3.4f); m.startSpeed = Flames.Two(0.75f, 1.45f); m.startSize = Flames.Two(0.10f, 0.19f); m.startRotation = Flames.Two(0, 6.28f); m.gravityModifier = -0.012f; m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.90f, 0.91f, 0.92f, 0.34f), new Color(0.82f, 0.84f, 0.86f, 0.46f)); var s = plume.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 9; s.radius = 0.008f; var v = plume.limitVelocityOverLifetime; v.enabled = true; v.limit = 0.14f; v.dampen = 0.055f; }
                Flames.Grows(plume, 0.45f, 4.2f); Flames.Fade(plume, (0, 0, Color.white), (0.06f, 1, Color.white), (0.45f, 0.6f, Color.white), (1, 0, Color.white));
                wisp = Flames.Puffs(transform, "Smoke off the bowl", false, 0, 0.99f, 50);
                { var m = wisp.main; m.loop = true; m.startLifetime = Flames.Two(1.0f, 2.1f); m.startSpeed = Flames.Two(0.10f, 0.18f); m.startSize = Flames.Two(0.018f, 0.032f); m.startRotation = Flames.Two(0, 6.28f); m.gravityModifier = -0.010f; m.startColor = new Color(0.86f, 0.87f, 0.89f, 0.30f); var s = wisp.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 5; s.radius = 0.004f; s.rotation = new Vector3(-90, 0, 0); }
                Flames.Grows(wisp, 0.6f, 4.5f); Flames.Fade(wisp, (0, 0, Color.white), (0.1f, 1, Color.white), (1, 0, Color.white)); plume.Play(); wisp.Play();
            }
            var ahead = face * Vector3.forward; ahead.y = 0; ahead = ahead.normalized; ahead.y = 0.20f;      // out and a little up, whatever the head does
            plume.transform.SetPositionAndRotation(mouth + face * Vector3.forward * 0.012f, Quaternion.LookRotation(ahead)); wisp.transform.SetPositionAndRotation(Set.Bong.TransformPoint(BongArt.Bowl), Quaternion.identity);
            var e = plume.emission; e.rateOverTime = ending >= 0 ? 0 : 46 * Mathf.Clamp01(Go(12.95f, 13.15f, t) - Go(14.3f, 14.55f, t)) + (t > 14.5f && t < 15.5f ? 14 : 0); var f = wisp.emission; f.rateOverTime = ending >= 0 ? 0 : 15 * Mathf.Clamp01(Go(8.5f, 9.2f, t) - Go(14.5f, 16.5f, t)) * (1 - 0.7f * pull);
        }

        /// The pictures: the whole of you reaching, over your hands for the flower, close on the light, back for the smoke, and out.
        void View(float t, Func<float, float, float, Vector3> W)
        {
            Vector3 from, at; float fov; var bowl = Set.Bong.TransformPoint(BongArt.Bowl); float side = Vector3.Dot(Set.Table.position - transform.position, transform.right) >= 0 ? 1 : -1;
            if (t < 2.75f) { float u = t / 2.75f; from = W(side * Mathf.Lerp(-0.55f, -0.35f, u), Mathf.Lerp(0.95f, 0.85f, u), Mathf.Lerp(1.75f, 1.5f, u)); at = W(side * 0.14f, 0.38f, 0.25f); fov = 40; }
            else if (t < 7.2f) { float u = (t - 2.75f) / 4.45f; from = W(-0.55f * side, Mathf.Lerp(0.92f, 0.86f, u), Mathf.Lerp(1.30f, 1.18f, u)); at = Vector3.Lerp(bowl, W(0.08f * side, 0.54f, 0.24f), 0.65f); fov = 42; }
            else if (t < 11.9f) { float u = (t - 7.2f) / 4.7f; from = W(side * Mathf.Lerp(-0.72f, -0.60f, u), Mathf.Lerp(0.62f, 0.66f, u), Mathf.Lerp(0.98f, 0.88f, u)); at = Vector3.Lerp(mouth, bowl, 0.48f); fov = 33; }
            else if (t < 15.5f) { float u = (t - 11.9f) / 3.6f; from = W(side * Mathf.Lerp(-0.95f, -1.05f, u), 0.72f, Mathf.Lerp(1.05f, 1.35f, u)); at = mouth + transform.forward * 0.22f; fov = 40; }
            else { float u = (t - 15.5f) / 2.5f; from = W(side * Mathf.Lerp(-0.95f, -0.85f, u), 0.85f, Mathf.Lerp(1.25f, 1.5f, u)); at = W(side * 0.10f, 0.42f, 0.22f); fov = 40; }
            // Nothing between the view and you: closer if there is.
            var d = from - at; if (Physics.Raycast(at, d.normalized, out var hit, d.magnitude + 0.12f, ~0, QueryTriggerInteraction.Ignore) && hit.distance > 0.35f && !hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(Set.Table)) from = at + d.normalized * (hit.distance - 0.12f);
            rig.Mode = CameraRig.View.Scope; rig.Cam.nearClipPlane = 0.05f; rig.Cam.fieldOfView = fov; rig.Cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
        }

        void LetViewGo()
        {
            var v = rig; rig = null; v.Cam.nearClipPlane = keptNear; if (v.Mode != CameraRig.View.Scope) return;
            v.Mode = CameraRig.View.Overview; v.FollowTarget = transform; v.ShoulderFrom(transform.eulerAngles.y); v.Snap();
        }

        void Finish()
        {
            if (rig != null) LetViewGo(); On = enabled = false; if (Set != null) Set.Home(); if (body != null) { body.Still = false; body.Gape = 0; body.Grip(0, 0); body.Grip(1, 0); }
            if (plume != null) { var e = plume.emission; e.rateOverTime = 0; var f = wisp.emission; f.rateOverTime = 0; }
            var d = over; over = null; d?.Invoke();
        }

        void OnDestroy() { if (rig != null && rig.Cam != null) LetViewGo(); }
    }
}
