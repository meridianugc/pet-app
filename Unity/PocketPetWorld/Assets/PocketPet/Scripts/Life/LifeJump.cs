using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Jumping, standing or on the run, and going over things: a railing, a board fence, a hedge, a parked car, a
    /// bench. While you walk toward something the game looks how tall it is and how deep; if a person could get over
    /// it, the Jump button turns into Climb over. Low things are vaulted, tall ones pulled up on. From an upper floor
    /// of a garage or the edge of a roof you drop to whatever is below. Ladders are in LifeLadder.cs.
    public partial class Life
    {
        /// How tall, how deep and how far down a person can go over.
        const float LeapHigh = 3.0f, LeapDeep = 2.7f, LeapLook = 4.0f;
        /// Taller than this you pull yourself up instead of swinging over.
        const float PullUp = 1.25f;

        /// Something you could go over from here.
        struct Hurdle
        {
            public Vector3 From, Dir;           // where you stood when it was seen, and which way
            public float Near, Far;             // where it starts and ends, in meters from there
            public float Top;                   // how tall it is above your feet
            public float Drop;                  // how far down the other side is
            public Vector3 Land;
            public float LandY; public Rooftops.Deck Deck;      // coming down on a roof or a fire escape, or from one
            public bool FromUp;
            public bool Fly, Grab;              // off a roof, along a curve; and caught by the edge at the end of it (LifeRoofLeap.cs)
            public float Time, Low, Hang;       // how long it takes, how high the landing really is, and how far off you catch the edge
            public Vector3 Edge;
        }

        /// A low thing the game has already looked at, by where you'd meet it and which way you're going.
        readonly Dictionary<Vector3Int, (float top, float at)> tops = new Dictionary<Vector3Int, (float, float)>();
        readonly HashSet<Vector3Int> asking = new HashSet<Vector3Int>();

        Image jumpIcon; Text jumpText; string jumpPic = "up";
        float leapAt = -1, leapTime, leapHeight, leapWanted = -1, leapScan;     // leapAt: how far through it you are, 0 to 1
        bool leapOver, hurdleOn;
        Hurdle hurdle, over;
        Vector3 leapFrom, leapTo, leapLast; float groundFrom, groundTo, leapNear, leapFar;

        Vector3 propFrom, propDir; float propAt = -1;           // a plain jump that's waiting to hear what's ahead of it
        float leapRise, leapCross, leapLift;                    // pulling up on something tall: seconds up, seconds across; and how high you already were

        bool Leaping => leapAt >= 0;

        /// What the Jump button would do right now: the word and the picture for it (read by whoever draws the button).
        public (string word, string icon) JumpOffer { get; private set; } = ("Jump", "up");

        bool jumpAside;
        void SetUpJump()
        {
            // A tap jumps. Holding it gets you down into a crouch, and from there it's how you sneak (LifeControls.cs).
            Hud.PressButton(Hud.Safe, "up", Hud.Glass, Color.white, 120, TapJump, HoldJump, out jumpImg);
            AtCorner(jumpImg, 300, 97, 60);
            Hud.AddCaption(jumpImg.transform, "Jump");
            jumpIcon = jumpImg.transform.Find("Icon").GetComponent<Image>();
            jumpText = jumpImg.transform.Find("Caption").GetComponent<Text>();
            You.Leaper = LeapMove;
        }

        bool CanJump => OnFootFree && !towerRide && !Hud.StickAway && !OnLadder && !HandsBusy && (!gunOut || InKarsaCity && Rooftops.On != null) && !garageRide && !dying && You.Bike == null && !(You.Swim != null && You.Swim.Swimming);

        void Jump()
        {
            if (OnLadder) { LetGo(); return; }
            if (!CanJump) return;
            if (Speed == 0) SetSpeed(1);
            if (You.Current != null) You.ResetAll();
            leapWanted = Time.time;
        }

        /// Every frame, after everything else that poses you.
        void JumpTick(bool show)
        {
            show &= !flyRide && !EuroAboard;
            LadderTick(show || InKarsaCity && OnFootFree && !EuroAboard && !HandsBusy && !dying && !inCover);
            show |= OnLadder && OnFootFree;
            if (show && !OnLadder && !Leaping) KnowTheRoof(You.transform.position);
            ShowRing(show);
            if (jumpImg.gameObject.activeSelf != show) jumpImg.gameObject.SetActive(show);
            // With a gun out, Crouch has its place.
            if (jumpAside != (gunOut && InKarsaCity)) { jumpAside = !jumpAside; if (jumpAside) AtCorner(jumpImg, 505, 450, 50); else AtCorner(jumpImg, 300, 97, 60); }
            if (Leaping)
            {
                if (!OnFootFree || dying || You.Current != null) { EndLeap(false); return; }
                // How high the feet are; GunPose keeps the lower one exactly there whatever the legs do.
                GunPose.On(You.Look).Climb = You.transform.position.y > 0.05f ? LeapUp() : SandFeet.Ground(You.transform.position) + LeapUp();
                return;
            }
            if (OnLadder) { hurdleOn = false; leapWanted = -1; if (ladder != null && ladder.Dip) JumpSays("Climb up", "ladder"); else JumpSays("Let go", "up"); return; }
            if (!show) { hurdleOn = false; leapWanted = -1; return; }
            GunProbe.WarmUp();
            leapScan -= Time.deltaTime;
            bool wanted = leapWanted >= 0;
            bool waiting = false;
            if (leapScan <= 0 && (You.Moving || Rooftops.On != null) || wanted) { leapScan = 0.15f; hurdleOn = FindHurdle(out hurdle, out waiting); }
            // A wall that's too tall to go over: climb it by hand.
            bool wall = false, wallWaiting = false;
            if (!hurdleOn && !waiting && ladderNear == null) wall = WallAhead(Flat(You.transform.position), You.Heading, out wallWaiting);
            jumpImg.color = crouched ? HudOn : Hud.Glass;
            if (crouched) JumpSays("Stand up", "crouch"); else if (ladderNear != null) JumpSays(ladderNear.Into != null ? "Get in" : ladderUp ? "Climb" : "Climb down", "ladder"); else if (hurdleOn) JumpSays(!hurdle.Fly ? "Climb over" : hurdle.Deck == null ? "Drop down" : hurdle.Grab ? "Jump and grab" : "Leap", "vault"); else if (wall) JumpSays("Climb", "ladder"); else JumpSays("Jump", "up");
            if (!wanted) return;
            if (ladderNear != null) { leapWanted = -1; GetOn(ladderNear, ladderUp); return; }
            if (wall && !hurdleOn) { GetOnWall(); return; }
            if (wallWaiting && Time.time - leapWanted < 0.35f) return;
            // Right in front of something nobody has looked at yet: give the look a moment to come back, then go by its shape.
            if (waiting && Time.time - leapWanted < 0.3f) return;
            if (waiting) hurdleOn = FindHurdle(out hurdle, out _, true);
            leapWanted = -1;
            StartLeap();
            NoteJump();
            if (!leapOver && You.Moving) LookForProp();
        }

        int jumpsNoted;
        /// The first jumps of a session go into perf.txt: what was ahead, and whether the height check works on this phone.
        void NoteJump()
        {
            if (jumpsNoted++ >= 25 || Perf == null) return;
            Perf.Write("JUMP: " + (leapOver ? "over " + over.Top.ToString("0.0") + " m tall, " + (over.Far - over.Near).ToString("0.0") + " m deep, drop " + over.Drop.ToString("0.0") : "nothing to go over") + ", height check " + GunProbe.State + ", first person " + Rig.Eyes);
        }

        void JumpSays(string word, string icon)
        {
            JumpOffer = (word, icon);
            if (icon == jumpPic && jumpText.text == word) return;
            jumpPic = icon; jumpIcon.sprite = Icons.Get(icon); jumpText.text = word;
        }

        // ---------- What's in the way ----------

        float LeapReach => Mathf.Lerp(1.1f, 2.8f, Mathf.InverseLerp(1.5f, 6f, You.Pace));

        /// Can your feet go from here to there, a hand's width away? Out in town, at home, or in a room.
        /// never: a house wall, which nobody climbs whatever the look says.
        bool FeetOk(Vector3 from, Vector3 to, out bool never)
        {
            never = false;
            if (Rooftops.On != null) return Rooftops.On.Open(to);
            bool a = You.InTown(from), b = You.InTown(to);
            if (a && b) return Town.I == null || Town.I.StepOk(from, to);
            var c0 = HouseGrid.ToCell(from); var c1 = HouseGrid.ToCell(to); var g = You.Grid;
            if (c0 != c1 && !(a || b) && g.HasWall(c0, c1)) { never = !(g == Home.Grid && Home.IsFence(c0, c1)); return false; }
            return b ? Town.I == null || Town.I.StepOk(to, to) : g.Walkable(c1);
        }

        /// Is there something to go over in front of you? waiting: it's being looked at. guess: go by its shape instead.
        bool FindHurdle(out Hurdle h, out bool waiting, bool guess = false)
        {
            h = default; waiting = false;
            if (Town.I == null || Deployed && !(InKarsaCity && Rooftops.On != null) || InTower) return false;
            var me = Flat(You.transform.position); var dir = You.Heading;
            if (Rooftops.On != null) return Rooftops.On.Mapped ? FindLanding(me, dir, out h) : FindEdge(me, dir, out h);
            if (AirHouse.At(me) != null) return false;      // its rails and counters keep you where the floor is
            const float S = 0.1f;
            float reach = LeapReach, near = -1, far = -1; bool fence = false;
            var at = me;
            for (float d = S; d < reach + LeapDeep + 0.6f; d += S)
            {
                var next = me + dir * d;
                bool ok = FeetOk(at, next, out bool never);
                if (never) return near < 0 && CarAhead(me, dir, reach, out h);
                if (near < 0)
                {
                    if (!ok) { near = d; fence = !You.InTown(next); }
                    else if (d > reach) return CarAhead(me, dir, reach, out h);
                }
                else if (ok) { far = d; break; }
                else if (d - near > LeapDeep) return false;
                at = next;
            }
            if (near < 0 || far < 0) return false;
            // A car this side of it comes first.
            if (CarAhead(me, dir, near, out h)) return true;
            // Room to stand on the other side.
            var garage = ParkingGarage.At(me);
            bool outside = garage != null && ParkingGarage.At(me + dir * far) == null;
            float feet = SandFeet.Ground(me);
            float past = outside && feet > 1 ? 1.5f : 0.4f;
            var land = me + dir * (far + past); if (AirHouse.At(land) != null) return false;
            if (!FeetOk(me + dir * far, land, out _)) return false;
            h = new Hurdle { From = me, Dir = dir, Near = near, Far = far, Land = land };
            h.Drop = feet - SandFeet.Ground(land);
            if (h.Drop < -1f || h.Drop > 1.3f && !outside) return false;

            // The railing round a garage is always the same; anything else gets looked at.
            if (garage != null && garage.Rail(me + dir * near, me + dir * far)) { h.Top = ParkingGarage.RailTop; return true; }
            if (garage == null && ParkingGarage.At(me + dir * (far + 0.3f)) is ParkingGarage other && other.Rail(me + dir * far, me + dir * (near - S))) { h.Top = ParkingGarage.RailTop; return true; }
            // In or out of a building is through its door, not over its wall.
            foreach (var (foot, top) in Town.Roofs) if (top > LeapHigh && foot.Contains(new Vector2(me.x, me.z)) != foot.Contains(new Vector2(land.x, land.z))) return false;
            var hit = me + dir * near; float thick = far - near;
            var key = new Vector3Int(Mathf.RoundToInt(hit.x * 2), Mathf.RoundToInt(feet) * 16 + Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 360) / 30) % 12, Mathf.RoundToInt(hit.z * 2));
            // Too tall is looked at again after a while: it may have been somebody walking past.
            if (tops.TryGetValue(key, out var seen) && (seen.top <= LeapHigh || Time.time - seen.at < 2))
            {
                h.Top = seen.top;
                // Wires and thin pickets slip through the picture: something thin that stops you isn't flat.
                if (seen.top < 0.3f && thick < 0.8f) h.Top = Guess(me, dir, near, far, fence);
                return h.Top >= 0 && h.Top <= LeapHigh;
            }
            if (!GunProbe.Works || guess) { h.Top = Guess(me, dir, near, far, fence); return h.Top >= 0; }
            waiting = true;
            if (asking.Contains(key)) return false;
            // Look back at it from the other side (so you're not in the picture), at a patch as tall as you can climb:
            // which heights are open all the way across?
            float deep = thick + 0.4f;
            var eye = me + dir * (far + 0.4f) + Vector3.up * (feet + LeapLook / 2 + 0.06f);
            if (GunProbe.Ask(eye, -dir, 0, LeapLook / 2, 0, look =>
            {
                asking.Remove(key);
                if (tops.Count > 400) tops.Clear();
                tops[key] = (TopOf(look, deep), Time.time);
            })) asking.Add(key);
            return false;
        }

        /// How tall something is, going by its shape alone. Below zero: nothing you'd climb (a building, a pond).
        float Guess(Vector3 me, Vector3 dir, float near, float far, bool atHome)
        {
            float thick = far - near;
            var mid = me + dir * (near + thick / 2); var q = new Vector2(mid.x, mid.z);
            if (atHome) return thick < 2.4f && You.Grid == Home.Grid ? 1.1f : -1;
            foreach (var (foot, top) in Town.Roofs) if (top > LeapHigh && foot.Contains(q) && !foot.Contains(new Vector2(me.x, me.z))) return -1;
            return thick < 0.7f ? 1.6f : thick < 1.6f ? 1.1f : -1;
        }

        /// The top of whatever starts at the ground, in meters: the lowest height with a meter of open air above it.
        static float TopOf(GunProbe.Look look, float deep)
        {
            int n = look.Size, x0 = n * 6 / 16, x1 = n - 1 - x0, room = Mathf.CeilToInt(1f / LeapLook * n);
            bool Shut(int y)
            {
                for (int x = x0; x <= x1; x++) { float d = look.Far[y * n + x]; if (d >= 0 && d < deep) return true; }
                return false;
            }
            int top = 0, open = 0;
            for (int y = 0; y < n; y++)
            {
                if (Shut(y)) { top = y + 1; open = 0; }
                else if (++open >= room) break;
            }
            return top == 0 ? 0 : 0.06f + (top - 0.4f) / n * LeapLook;
        }

        /// A parked car, which nothing else in town stops you walking through.
        bool CarAhead(Vector3 me, Vector3 dir, float reach, out Hurdle h)
        {
            h = default;
            if (Inside || Basement.Here != null || Lab.Down || Vessel.Here != null) return false;
            float best = reach; bool any = false;
            foreach (var c in FightMap.CarsNear(new Vector3(me.x, SandFeet.Ground(me), me.z), reach + 1))
            {
                if (Mathf.Abs(c.Speed) > 0.4f || Mathf.Abs(c.transform.position.y - SandFeet.Ground(me)) > 1.5f) continue;
                var o = c.transform.InverseTransformPoint(new Vector3(me.x, c.transform.position.y, me.z)); var v = c.transform.InverseTransformDirection(dir);
                float from = 0, to = 99, w = c.Width / 2 + 0.05f, l = c.Length / 2 + 0.05f; bool miss = false;
                foreach (var (p, q, half) in new[] { (o.x, v.x, w), (o.z, v.z, l) })
                {
                    if (Mathf.Abs(q) < 1e-4f) { miss |= Mathf.Abs(p) > half; continue; }
                    float a = (-half - p) / q, b = (half - p) / q;
                    from = Mathf.Max(from, Mathf.Min(a, b)); to = Mathf.Min(to, Mathf.Max(a, b));
                }
                float top = FightMap.HeightOf(c);
                if (miss || from >= to || from <= 0.02f || from > best || to - from > (top < 1.7f ? 5.4f : LeapDeep) || top > LeapHigh) continue;
                var land = me + dir * (to + 0.4f);
                if (!FeetOk(land, land, out _)) continue;
                best = from; any = true;
                h = new Hurdle { From = me, Dir = dir, Near = Mathf.Max(from, 0.1f), Far = to, Top = top, Land = land, Drop = SandFeet.Ground(me) - SandFeet.Ground(land) };
                if (Mathf.Abs(h.Drop) > 1) { any = false; best = reach; }
            }
            return any;
        }

        /// The edge of a roof or a fire escape: over its wall, to the next roof if it's close enough, or down.
        bool FindEdge(Vector3 me, Vector3 dir, out Hurdle h)
        {
            h = default;
            var on = Rooftops.On; float reach = LeapReach, near = -1;
            for (float d = 0.1f; d < reach && near < 0; d += 0.1f)
            {
                var p = me + dir * d;
                if (on.Open(p)) continue;
                if (on.Area.Contains(new Vector2(p.x, p.z))) return false;      // a machine on the roof, not its edge
                near = d;
            }
            if (near < 0) return false;
            float leap = near + (You.Pace > 4 ? 5.2f : 2.4f), ground = -1; Rooftops.Deck to = null; float at = 0;
            for (float d = near + 0.3f; d < leap; d += 0.15f)
            {
                var p = me + dir * d;
                bool shut = false;
                foreach (var (foot, top) in Town.Roofs) if (top > on.Y + 1.4f && foot.Contains(new Vector2(p.x, p.z))) shut = true;
                if (shut) break;
                var deck = Rooftops.Under(p, on.Y + 1.2f);
                if (deck != null && deck != on && (d < near + 2.4f || deck.Y > on.Y - 5)) { to = deck; at = d + 0.15f; break; }
                if (ground < 0 && d > near + 0.8f && deck == null && Town.I.Walkable(p)) ground = d;
            }
            if (to == null && ground < 0) return false;
            if (to == null) at = ground;
            var land = me + dir * at;
            if (to != null && !to.Open(land)) land = me + dir * (at - 0.15f);
            float y = to != null ? to.Y : 0;
            h = new Hurdle { From = me, Dir = dir, Near = near, Far = near + 0.7f, Top = on.Wall, Land = land, LandY = y, Deck = to, FromUp = true, Drop = on.Y - (to != null ? y : SandFeet.Ground(land)) };
            return true;
        }

        // ---------- Things that don't stop you ----------

        /// Benches, planters and signs let you walk through them, so nothing says they're there. The moment you jump,
        /// a look straight down ahead of you finds them, and the jump goes over instead of through.
        void LookForProp()
        {
            propFrom = Flat(You.transform.position); propDir = You.Heading; propAt = Time.time;
            float feet = Rooftops.On != null ? Rooftops.On.Y : SandFeet.Ground(propFrom), when = propAt;
            const float half = 1.6f, mid = 1.9f;
            GunProbe.AskDown(propFrom + propDir * mid + Vector3.up * (feet + 2.6f), propDir, half, look =>
            {
                if (!Leaping || leapOver || propAt != when || Time.time - when > 0.45f) return;
                int n = look.Size; float near = -1, far = -1, top = 0, moved = Vector3.Dot(Flat(You.transform.position) - propFrom, propDir);
                // You were already on your way when it was drawn: the first bit of the picture is you.
                float skip = Mathf.Max(0.5f, Vector3.Dot(Flat(look.Walker) - propFrom, propDir) + 0.6f);
                for (int y = 0; y < n; y++)
                {
                    float d = mid + ((y + 0.5f) / n * 2 - 1) * half, high = 0;
                    for (int x = n / 2 - 1; x <= n / 2; x++) { float t = look.Far[y * n + x]; if (t >= 0) high = Mathf.Max(high, 2.6f - t - (Rooftops.On != null ? 0 : SandFeet.Ground(propFrom + propDir * d) - feet)); }
                    if (d - half / n < skip) continue;
                    if (high > 0.3f) { if (near < 0) near = d - half / n; far = d + half / n; top = Mathf.Max(top, high); }
                    else if (near >= 0) break;
                }
                // Nothing there, something overhead, or too far off for this jump.
                if (near < 0 || top > 1.6f || far > mid + half - 0.1f || near - moved > LeapReach + 0.3f || near - moved < 0.05f) return;
                var land = propFrom + propDir * (far + 0.4f);
                if (!FeetOk(land, land, out _)) return;
                float up = LeapUp(), base0 = You.transform.position.y;
                hurdle = new Hurdle { From = Flat(You.transform.position), Dir = propDir, Near = near - moved, Far = far - moved, Top = top, Land = land, LandY = base0, Deck = Rooftops.On, FromUp = Rooftops.On != null };
                hurdleOn = true; StartLeap(); leapLift = up;
            });
        }

        // ---------- Off the ground ----------

        void StartLeap()
        {
            leapAt = 0; leapOver = hurdleOn; leapLift = 0; propAt = -1;
            You.Look.Play("jump", true);
            if (leapOver)
            {
                over = hurdle; hurdleOn = false;
                leapFrom = leapLast = You.transform.position; leapTo = over.Land; if (over.Fly) { groundFrom = leapFrom.y; leapTime = over.Time; goto up; }
                groundFrom = over.FromUp ? leapFrom.y : SandFeet.Ground(leapFrom); groundTo = over.Deck != null ? over.LandY : SandFeet.Ground(Flat(leapTo));
                float far = Flat(leapTo - leapFrom).magnitude, speed = Mathf.Clamp(You.Pace, 3.0f, 5.4f);
                leapNear = Mathf.Clamp01((over.Near - 0.1f) / far); leapFar = Mathf.Clamp(over.Far / far, leapNear + 0.05f, 0.95f);
                leapHeight = over.Top + 0.05f;
                leapTime = Mathf.Clamp(far / speed, 0.55f, 1.15f);
                if (LeapFalls) leapTime = Mathf.Max(0.6f, leapTime * 0.7f) + Mathf.Sqrt(2 * over.Drop / 9.8f);
                else if (LeapPulls)
                {
                    // Up to it and hands on top, up, across, and down the other side.
                    leapNear = Mathf.Clamp01((over.Near - 0.32f) / far); leapFar = Mathf.Clamp((over.Far + 0.15f) / far, leapNear + 0.05f, 0.97f);
                    leapRise = 0.32f + leapHeight * 0.24f + leapNear * far / speed; leapCross = 0.16f + (leapFar - leapNear) * far / 3.4f;
                    leapTime = leapRise + leapCross + Mathf.Sqrt(2 * leapHeight / 11f);
                }
                up: Sfx("impactGeneric_light_000", 0.4f);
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
            ParkingGarage.OffTheSide = LeapFalls && !over.FromUp;
        }

        /// Off an upper floor: you really come down, and the view comes with you.
        bool LeapFalls => leapOver && !over.Fly && over.Drop > 1.3f;
        /// Too tall to swing over: hands on top and up.
        bool LeapPulls => leapOver && !over.Fly && !LeapFalls && over.Top > PullUp;
        /// When you let go of the railing and start to fall, from 0 to 1.
        float LetGoAt => 1 - Mathf.Sqrt(2 * over.Drop / 9.8f) / leapTime;

        /// How high the feet are above the ground (above the falling line, going down).
        float LeapUp()
        {
            float k = Mathf.Clamp01(leapAt);
            if (!leapOver) return leapHeight * 4 * k * (1 - k);
            if (over.Fly) return 0.02f;
            if (LeapFalls) { float u = Mathf.Clamp01(k / LetGoAt); return leapHeight * Mathf.Clamp01(3.2f * u) * (k < LetGoAt ? 1 : Mathf.Clamp01(1 - (k - LetGoAt) / (1 - LetGoAt))); }
            if (LeapPulls)
            {
                float t = k * leapTime, fall = leapTime - leapRise - leapCross, reach = Mathf.Min(0.6f, (leapRise - 0.3f) / leapRise * 0.5f);
                if (t < leapRise) return Mathf.Max(leapLift * (1 - t / leapRise), leapHeight * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(reach, 1, t / leapRise)));
                float d = Mathf.Clamp01((t - leapRise - leapCross) / fall);
                return leapHeight * (1 - d * d);
            }
            // Up by the time you reach it, level across it, down past it.
            float up = Mathf.SmoothStep(0, 1, Mathf.Clamp01(k / Mathf.Max(0.04f, leapNear))), down = Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - k) / Mathf.Max(0.04f, 1 - leapFar)));
            return Mathf.Min(Mathf.Lerp(leapLift, leapHeight, up), leapHeight * down);
        }

        /// Moves you while you're going over something. False: walk as usual (a plain jump keeps your run and your steering).
        bool LeapMove(float dt)
        {
            if (OnLadder) { LadderMove(dt); return true; }
            if (!Leaping) return false;
            leapAt += dt / leapTime;
            if (!leapOver) { if (leapAt >= 1) EndLeap(true); return false; }
            if (over.Fly) { FlyMove(dt); if (leapAt >= 1) EndLeap(true); return true; }
            float k = Mathf.Clamp01(leapAt), along = LeapFalls ? Across(k) : LeapPulls ? PullAcross(k) : k;
            var p = Vector3.Lerp(leapFrom, leapTo, along);
            float y = over.FromUp ? Mathf.Lerp(groundFrom, over.LandY, Mathf.InverseLerp(leapNear, 1, along)) : 0;
            if (LeapFalls)
            {
                float t = Mathf.Max(0, k - LetGoAt) * leapTime;
                y = Mathf.Max(groundTo, groundFrom - 4.9f * t * t);
            }
            You.transform.position = leapLast = new Vector3(p.x, y, p.z);
            You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Rig.Eyes ? Quaternion.Euler(0, Rig.Yaw, 0) : Quaternion.LookRotation(over.Dir), dt * 14);
            // Hands on top of a tall one while the rest of you comes up.
            if (LeapPulls)
            {
                var pose = ClimbPose.On(You.Look); float t = k * leapTime;
                var edge = Flat(leapFrom) + over.Dir * (over.Near + 0.06f); edge.y = groundFrom + over.Top + 0.02f; var side = Vector3.Cross(Vector3.up, over.Dir) * 0.24f;
                pose.Hang(edge - side, edge + side, over.Dir, t < leapRise + leapCross * 0.4f);
                // Low over the top with your knees up, not standing on it, and legs down again for the landing.
                float after = Mathf.InverseLerp(leapRise + leapCross, Mathf.Lerp(leapRise + leapCross, leapTime, 0.7f), t);
                pose.Tuck = 0.5f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(leapRise * 0.55f, leapRise * 0.95f, t)) * (1 - Mathf.SmoothStep(0, 1, after));
                Rig.Raise = LeapUp() * 0.7f;
            }
            You.Carry = over.Dir * Mathf.Min(You.Pace, 7);
            if (leapAt >= 1) EndLeap(true);
            return true;
        }

        float PullAcross(float k)
        {
            float t = k * leapTime;
            if (t < leapRise) return leapNear * Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / leapRise * 2));
            if (t < leapRise + leapCross) return Mathf.Lerp(leapNear, leapFar, (t - leapRise) / leapCross);
            return Mathf.Lerp(leapFar, 1, (t - leapRise - leapCross) / (leapTime - leapRise - leapCross));
        }

        /// Over the railing first, then out and down.
        float Across(float k) => k < LetGoAt ? Mathf.Lerp(0, Mathf.Lerp(leapFar, 1, 0.3f), k / LetGoAt) : Mathf.Lerp(Mathf.Lerp(leapFar, 1, 0.3f), 1, (k - LetGoAt) / (1 - LetGoAt));

        void EndLeap(bool landed)
        {
            bool fell = LeapFalls || leapOver && over.Fly && over.Drop > 3, grab = leapOver && landed && over.Grab; float drop = over.Drop;
            // Cut short (a door, a call, a menu): back on your feet on the nearer side, unless something already moved you.
            if (grab) Rooftops.On = Rooftops.Found;
            else if (leapOver && over.Fly && !landed) { Rooftops.On = null; var p = You.transform.position; if (over.Deck != null) { p = over.Land; p.y = over.LandY; } else p = over.Land; You.transform.position = p; Rooftops.On = over.Deck; if (over.Deck != null) over.Deck.Y = over.LandY; }
            else if (leapOver && (landed || (You.transform.position - leapLast).sqrMagnitude < 0.01f)) { bool there = landed || leapAt * 2 >= leapNear + leapFar; var p = there ? leapTo : leapFrom; p.y = there ? over.LandY : over.FromUp ? groundFrom : 0; if (there && over.FromUp) { Rooftops.On = over.Deck; if (over.Deck != null && over.Deck.Mapped) over.Deck.Y = over.LandY; } You.transform.position = upLast = p; }
            leapAt = -1; leapOver = false; leapScan = 0; Rig.Raise = 0;
            You.InAir = ParkingGarage.OffTheSide = false;
            GunPose.On(You.Look).Climb = -1;
            if (You.Look.Body != null) You.Look.Body.localPosition = Vector3.zero;
            if (You.Look.Current == "jump") You.Look.Play("idle");
            ClimbPose.On(You.Look).Rest();
            if (!landed) return;
            if (grab) { var land = over.Land; land.y = over.LandY; StartMantle(over.Edge, over.Dir, land); return; }
            Sfx("footstep_concrete_00" + Random.Range(0, 5), fell ? 1 : 0.6f);
            if (!fell || drop < 5) return;
            // One floor down is fine. From higher it hurts, but it never kills you.
            Sfx("impactSoft_medium_000", 0.8f);
            Save.hp = Mathf.Max(Mathf.Min(Save.hp, 10), Save.hp - (drop - 3) * 6);
            var c = hurt.color; c.a = 0.4f; hurt.color = c;
        }
    }
}
