using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Jumping, standing or on the run, and going over low things: a railing, a garden wall, a planter, a parked car
    /// in a garage. While you walk toward something solid the game looks how tall it is and how deep; if a person
    /// could get over it, the Jump button turns into Climb over. From an upper floor of a garage you drop to the street.
    public partial class Life
    {
        /// How tall, how deep and how far down a person can go over.
        const float LeapHigh = 1.62f, LeapDeep = 2.7f, LeapLook = 2.0f;

        /// Something you could go over from here.
        struct Hurdle
        {
            public Vector3 From, Dir;           // where you stood when it was seen, and which way
            public float Near, Far;             // where it starts and ends, in meters from there
            public float Top;                   // how tall it is above your feet
            public float Drop;                  // how far down the other side is
            public Vector3 Land;
        }

        /// A low thing the game has already looked at, by where you'd meet it and which way you're going.
        readonly Dictionary<Vector3Int, (float top, float at)> tops = new Dictionary<Vector3Int, (float, float)>();
        readonly HashSet<Vector3Int> asking = new HashSet<Vector3Int>();

        Image jumpIcon; Text jumpText; string jumpPic = "up";
        float leapAt = -1, leapTime, leapHeight, leapWanted = -1, leapScan;     // leapAt: how far through it you are, 0 to 1
        bool leapOver, hurdleOn;
        Hurdle hurdle, over;
        Vector3 leapFrom, leapTo, leapLast; float groundFrom, groundTo, leapNear, leapFar;

        bool Leaping => leapAt >= 0;

        void SetUpJump()
        {
            Hud.RoundButton(Hud.Safe, "up", Hud.Glass, Color.white, 96, null, out jumpImg);
            Ui.Place(jumpImg.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-250, 136), new Vector2(96, 96));
            Hud.AddCaption(jumpImg.transform, "Jump");
            jumpIcon = jumpImg.transform.Find("Icon").GetComponent<Image>();
            jumpText = jumpImg.transform.Find("Caption").GetComponent<Text>();
            // The moment your thumb comes down, not when it lifts.
            jumpImg.gameObject.AddComponent<HoldButton>().Changed = down => { if (down) Jump(); };
            You.Leaper = LeapMove;
        }

        bool CanJump => OnFootFree && !HandsBusy && !gunOut && !garageRide && !dying && You.Bike == null && !(You.Swim != null && You.Swim.Swimming);

        void Jump()
        {
            if (!CanJump) return;
            if (Speed == 0) SetSpeed(1);
            if (You.Current != null) You.ResetAll();
            leapWanted = Time.time;
        }

        /// Every frame, after everything else that poses you.
        void JumpTick(bool show)
        {
            show &= !flyRide;
            if (jumpImg.gameObject.activeSelf != show) jumpImg.gameObject.SetActive(show);
            if (Leaping)
            {
                if (!OnFootFree || dying || You.Current != null) { EndLeap(false); return; }
                // How high the feet are; GunPose keeps the lower one exactly there whatever the legs do.
                GunPose.On(You.Look).Climb = You.transform.position.y > 0.05f ? LeapUp() : SandFeet.Ground(You.transform.position) + LeapUp();
                return;
            }
            if (!show) { hurdleOn = false; leapWanted = -1; return; }
            GunProbe.WarmUp();
            leapScan -= Time.deltaTime;
            bool wanted = leapWanted >= 0;
            bool waiting = false;
            if (leapScan <= 0 && You.Moving || wanted) { leapScan = 0.15f; hurdleOn = FindHurdle(out hurdle, out waiting); }
            string pic = hurdleOn ? "vault" : "up";
            if (pic != jumpPic) { jumpPic = pic; jumpIcon.sprite = Icons.Get(pic); jumpText.text = hurdleOn ? "Climb over" : "Jump"; }
            if (!wanted) return;
            // Right in front of something nobody has looked at yet: give the look a moment to come back.
            if (waiting && Time.time - leapWanted < 0.3f) return;
            leapWanted = -1;
            StartLeap();
        }

        // ---------- What's in the way ----------

        float LeapReach => Mathf.Lerp(1.1f, 2.8f, Mathf.InverseLerp(1.5f, 6f, You.Pace));

        bool FindHurdle(out Hurdle h, out bool waiting)
        {
            h = default; waiting = false;
            if (Town.I == null || Deployed || InTower || ShopIn != null) return false;
            var me = Flat(You.transform.position); var dir = You.Heading;
            if (!You.InTown(me)) return false;
            const float S = 0.1f;
            float reach = LeapReach, near = -1, far = -1;
            var at = me;
            for (float d = S; d < reach + LeapDeep + 0.6f; d += S)
            {
                var next = me + dir * d;
                bool ok = You.InTown(next) && Town.I.StepOk(at, next);
                if (near < 0)
                {
                    if (!ok) near = d;
                    else if (d > reach) return false;
                }
                else if (ok) { far = d; break; }
                else if (d - near > LeapDeep) return false;
                at = next;
            }
            if (near < 0 || far < 0) return false;
            // Room to stand on the other side.
            var garage = ParkingGarage.At(me);
            bool outside = garage != null && ParkingGarage.At(me + dir * far) == null;
            float feet = SandFeet.Ground(me);
            float past = outside && feet > 1 ? 1.5f : 0.4f;
            var land = me + dir * (far + past);
            if (!You.InTown(land) || !Town.I.StepOk(me + dir * far, land)) return false;
            h = new Hurdle { From = me, Dir = dir, Near = near, Far = far, Land = land };
            h.Drop = feet - SandFeet.Ground(land);
            if (h.Drop < -1f || h.Drop > 1.3f && !outside) return false;

            // The railing round a garage is always the same; anything else gets looked at.
            if (garage != null && garage.Rail(me + dir * near, me + dir * far)) { h.Top = ParkingGarage.RailTop; return true; }
            if (garage == null && ParkingGarage.At(me + dir * (far + 0.3f)) is ParkingGarage other && other.Rail(me + dir * far, me + dir * (near - S))) { h.Top = ParkingGarage.RailTop; return true; }
            var hit = me + dir * near;
            var key = new Vector3Int(Mathf.RoundToInt(hit.x * 2), Mathf.RoundToInt(feet) * 16 + Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 360) / 30) % 12, Mathf.RoundToInt(hit.z * 2));
            // Too tall is looked at again after a while: it may have been somebody walking past.
            if (tops.TryGetValue(key, out var seen) && (seen.top <= LeapHigh || Time.time - seen.at < 2)) { h.Top = seen.top; return seen.top <= LeapHigh; }
            waiting = GunProbe.Works;
            if (!waiting || asking.Contains(key)) return false;
            // Look back at it from the other side (so you're not in the picture), at a patch as tall as you: which
            // heights are open all the way across?
            float deep = far - near + 0.4f;
            var eye = me + dir * (far + 0.4f) + Vector3.up * (feet + LeapLook / 2 + 0.06f);
            if (GunProbe.Ask(eye, -dir, 0, LeapLook / 2, 0, look =>
            {
                asking.Remove(key);
                if (tops.Count > 400) tops.Clear();
                tops[key] = (TopOf(look, deep), Time.time);
            })) asking.Add(key);
            return false;
        }

        /// The highest thing in the picture nearer than deep, in meters off the ground.
        static float TopOf(GunProbe.Look look, float deep)
        {
            int n = look.Size, x0 = n * 5 / 16, x1 = n - 1 - x0;
            for (int y = n - 1; y >= 0; y--)
                for (int x = x0; x <= x1; x++)
                {
                    float d = look.Far[y * n + x];
                    if (d >= 0 && d < deep) return 0.06f + (y + 1f) / n * LeapLook;
                }
            return 0;
        }

        // ---------- Off the ground ----------

        void StartLeap()
        {
            leapAt = 0; leapOver = hurdleOn;
            You.Look.Play("jump", true);
            if (leapOver)
            {
                over = hurdle; hurdleOn = false;
                leapFrom = leapLast = You.transform.position; leapTo = over.Land;
                groundFrom = SandFeet.Ground(leapFrom); groundTo = SandFeet.Ground(leapTo);
                float far = Flat(leapTo - leapFrom).magnitude, speed = Mathf.Clamp(You.Pace, 3.0f, 5.4f);
                leapNear = Mathf.Clamp01((over.Near - 0.1f) / far); leapFar = Mathf.Clamp(over.Far / far, leapNear + 0.05f, 0.95f);
                leapHeight = over.Top + 0.05f;
                leapTime = Mathf.Clamp(far / speed, 0.55f, 1.15f);
                if (LeapFalls) leapTime = Mathf.Max(0.6f, leapTime * 0.7f) + Mathf.Sqrt(2 * over.Drop / 9.8f);
                Sfx("impactGeneric_light_000", 0.4f);
            }
            else
            {
                groundFrom = groundTo = 0;
                leapHeight = Mathf.Lerp(0.55f, 0.75f, Mathf.InverseLerp(1.5f, 6, You.Pace));
                leapTime = Mathf.Sqrt(8 * leapHeight / 11f);
                Sfx("footstep_grass_00" + Random.Range(0, 5), 0.4f);
            }
            You.Look.SetRate(0.85f / Mathf.Min(leapTime, 1.1f));
            You.InAir = true;
            ParkingGarage.OffTheSide = LeapFalls;
        }

        /// Off an upper floor: you really come down, and the view comes with you.
        bool LeapFalls => leapOver && over.Drop > 1.3f;
        /// When you let go of the railing and start to fall, from 0 to 1.
        float LetGoAt => 1 - Mathf.Sqrt(2 * over.Drop / 9.8f) / leapTime;

        /// How high the feet are above the ground (above the falling line, going down).
        float LeapUp()
        {
            float k = Mathf.Clamp01(leapAt);
            if (!leapOver) return leapHeight * 4 * k * (1 - k);
            if (LeapFalls) { float u = Mathf.Clamp01(k / LetGoAt); return leapHeight * Mathf.Clamp01(3.2f * u) * (k < LetGoAt ? 1 : Mathf.Clamp01(1 - (k - LetGoAt) / (1 - LetGoAt))); }
            // Up by the time you reach it, level across it, down past it.
            float up = Mathf.SmoothStep(0, 1, Mathf.Clamp01(k / Mathf.Max(0.04f, leapNear))), down = Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - k) / Mathf.Max(0.04f, 1 - leapFar)));
            return leapHeight * Mathf.Min(up, down);
        }

        /// Moves you while you're going over something. False: walk as usual (a plain jump keeps your run and your steering).
        bool LeapMove(float dt)
        {
            if (!Leaping) return false;
            leapAt += dt / leapTime;
            if (!leapOver) { if (leapAt >= 1) EndLeap(true); return false; }
            float k = Mathf.Clamp01(leapAt);
            var p = Vector3.Lerp(leapFrom, leapTo, LeapFalls ? Across(k) : k);
            float y = 0;
            if (LeapFalls)
            {
                float t = Mathf.Max(0, k - LetGoAt) * leapTime;
                y = Mathf.Max(groundTo, groundFrom - 4.9f * t * t);
            }
            You.transform.position = leapLast = new Vector3(p.x, y, p.z);
            You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Rig.Eyes ? Quaternion.Euler(0, Rig.Yaw, 0) : Quaternion.LookRotation(over.Dir), dt * 14);
            You.Carry = over.Dir * Mathf.Min(You.Pace, 5.4f);
            if (leapAt >= 1) EndLeap(true);
            return true;
        }

        /// Over the railing first, then out and down.
        float Across(float k) => k < LetGoAt ? Mathf.Lerp(0, Mathf.Lerp(leapFar, 1, 0.3f), k / LetGoAt) : Mathf.Lerp(Mathf.Lerp(leapFar, 1, 0.3f), 1, (k - LetGoAt) / (1 - LetGoAt));

        void EndLeap(bool landed)
        {
            bool fell = LeapFalls; float drop = over.Drop;
            // Cut short (a door, a call, a menu): back on your feet on the nearer side, unless something already moved you.
            if (leapOver && (landed || (You.transform.position - leapLast).sqrMagnitude < 0.01f)) { var p = landed ? leapTo : leapAt * 2 < leapNear + leapFar ? leapFrom : leapTo; p.y = 0; You.transform.position = p; }
            leapAt = -1; leapOver = false; leapScan = 0;
            You.InAir = ParkingGarage.OffTheSide = false;
            GunPose.On(You.Look).Climb = -1;
            if (You.Look.Body != null) You.Look.Body.localPosition = Vector3.zero;
            if (You.Look.Current == "jump") You.Look.Play("idle");
            if (!landed) return;
            Sfx("footstep_concrete_00" + Random.Range(0, 5), fell ? 1 : 0.6f);
            if (!fell || drop < 5) return;
            // One floor down is fine. From higher it hurts, but it never kills you.
            Sfx("impactSoft_medium_000", 0.8f);
            Save.hp = Mathf.Max(Mathf.Min(Save.hp, 10), Save.hp - (drop - 3) * 6);
            var c = hurt.color; c.a = 0.4f; hurt.color = c;
        }
    }
}
