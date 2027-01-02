using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Wearing the Saltfire. It stands in the motor court of Cliffside Manor: tap it and you're in it. Push the stick
    /// to walk, hold Up to lift off, push the stick past its rim (or lock it) to lie down flat and go; the suit flies
    /// where you look. Hold Down to come back to the ground, or to dive. It lands on anything it can stand on, roofs
    /// too. Heat is the limit (SuitFlight). Hitting things throws you off and cracks the visor, and that mends.
    /// SuitFlight does the moving, SuitDeck knows the roofs under you, AirMap the walls, Suit is the thing itself,
    /// LifeSuitHud the screen, LifeSuitSplinters the missiles.
    public partial class Life
    {
        Suit suit; readonly SuitFlight suitFly = new SuitFlight(); SuitDeck suitDeck; Thing suitThing; bool suitOn, suitMade;
        static bool suitInside;
        float suitYaw, suitTilt, suitWetAt, suitCrack, suitCamYaw, suitCamBack = 5, suitCamSide = 0.55f, suitCamHigh, suitRumble, suitLitAt = -9, suitStep, suitHurtAt = -9; bool suitWet, suitAfloat, suitOnDeck, suitUpHeld, suitDownHeld; int suitFinger = -99;
        Vector3 suitHome; float suitHomeYaw; AudioSource suitBurn, suitWind, suitBreath;
        /// Test tours fly with this instead of thumbs.
        Func<SuitFlight.Hands> suitHands;

        // ---------- Where it stands ----------

        /// The first clear spot of the motor court, looking out over the drive.
        void FindSuitHome()
        {
            suitMade = true; suitDown = Lab.Yours; SuitIs = suitLent > 0 ? suitLent : Save.suits.built.Contains(Save.suits.worn) && SuitKind.Real(Save.suits.worn) ? Save.suits.worn : 1; if (suitDown) { LabSuitHome(); return; } suitHome = OnGround(Manor.Court);
            bool Clear(Vector3 p) { for (int i = 0; i < 9; i++) { var q = i == 0 ? p : p + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * 1.5f; if (!Manor.In(q) || Manor.Blocked(new Vector2(q.x, q.z)) || Mathf.Abs(Manor.H(q.x, q.z) - Manor.Top) > 0.15f) return false; } return true; }
            for (float r = 9; r < 17; r += 1) for (int a = 0; a < 24; a++)
            {
                var p = Manor.Court + Quaternion.Euler(0, (a % 2 == 0 ? 1 : -1) * (a + 1) / 2 * 15, 0) * Vector3.forward * r; if (!Clear(p)) continue;
                suitHome = OnGround(p); suitHomeYaw = Quaternion.LookRotation(Flat(Manor.Court - p)).eulerAngles.y; return;
            }
        }

        float suitSince, suitGbFirst, suitGbMost, suitFastest, suitGbAt;
        /// For the phone's log: that you're in the suit, what it's doing and how the fight stands.
        string SuitWhere() => $"in the suit, {suitFly.Now.ToString().ToLowerInvariant()} {suitFly.Speed * SuitFlight.ToMph:0} mph, {(suitInside ? "helmet" : "outside")}, heat {suitFly.Heat:0.0}, hull {suitHull:0}{(HoundUp ? ", Hound awake" : "")}, {suitFly.Pos:0}";
        void SuitLogOn() { suitSince = Time.realtimeSinceStartup; suitGbFirst = suitGbMost = PerfLog.UsedGb; suitFastest = 0; suitGbAt = 1; Perf?.Write($"{DateTime.Now:HH:mm:ss} SUIT ON, {suitGbFirst:0.00} GB used"); }
        void SuitLogTick(float dt) { suitFastest = Mathf.Max(suitFastest, suitFly.Speed); if ((suitGbAt -= dt) > 0) return; suitGbAt = 1; suitGbMost = Mathf.Max(suitGbMost, PerfLog.UsedGb); }
        void SuitLogOff() => Perf?.Write($"{DateTime.Now:HH:mm:ss} SUIT OFF after {Time.realtimeSinceStartup - suitSince:0} s, fastest {suitFastest * SuitFlight.ToMph:0} mph, {suitGbFirst:0.00} GB at the start, {suitGbMost:0.00} at most, {PerfLog.UsedGb:0.00} now");

        /// The land past the map's edge is kept a little while after you take it off, in case you put it straight back on.
        bool SuitNear => suitOn || Time.time - suitOffAt < 20; float suitOffAt = -99;

        /// Every frame, on foot or not: it's only there when you're about, and flies itself home when you leave it.
        void SuitSpotTick()
        {
            if (InMine) return; if (!suitOn) HoundTick(Mathf.Min(Time.deltaTime, 0.12f)); if (SuitComes(Mathf.Min(Time.deltaTime, 0.1f))) return; if (suitOn || Town == null || InPlane) return; if (suitKneel > 0 && suit != null) { suitKneel -= Time.deltaTime; suit.Tick(Mathf.Min(Time.deltaTime, 0.1f)); if (suitKneel <= 0) PutSuit(comeTo, comeYaw); return; } if (suitMade && suitDown != Lab.Yours) { SuitAway(); suitMade = false; } if (!suitMade) FindSuitHome();
            var me = MePos;
            if (suit != null) { float far = Flat(me - suit.transform.position).sqrMagnitude; if (far > 130 * 130 || far > 90 * 90 && Flat(suit.transform.position - suitHome).sqrMagnitude > 4) { SuitAway(); return; } return; }
            if (Flat(me - suitHome).sqrMagnitude < 110 * 110 && me.z > -5000) { if (!Suit.Known(SuitIs)) { if (!suitGetting) StartCoroutine(GetSuit(SuitIs)); } else if (!suitGetting) PutSuit(suitHome, suitHomeYaw); }
        }

        void SuitAway() { if (suit != null) Destroy(suit.gameObject); if (suitThing != null) Destroy(suitThing.gameObject); suit = null; suitThing = null; }

        void PutSuit(Vector3 at, float yaw)
        {
            if (suit == null) suit = Suit.Build(transform, at, yaw, SuitIs); suit.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); suit.Inside(false); suit.Damage = SuitStage; suit.Rest();
            if (suitThing != null) Destroy(suitThing.gameObject); if (suitDown && Flat(at - suitHome).sqrMagnitude < 1) { suitThing = LabSuitThing(); return; }
            suitThing = MtnSpot("saltfire", SuitKind.Of(SuitIs).Name, at + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 1.6f, yaw + 180, V3(1.3f, 2.2f, 1.2f));
            suitThing.Add(new Act { Name = "Suit up", Minutes = 0, Blocked = s => InPlane || Deployed || InPrison ? "Not now" : null, OnDone = l => l.WearSuit() });
        }

        public void WearSuit()
        {
            if (suitOn || InPlane || suit == null || Town == null) return; if (handOn) { Toast("There's no cell in it.", true); return; }
            Hud.Dial?.Close(); Hud.CloseModal(); if (InCar) ExitCar();
            var at = suit.transform.position; float yaw = suit.transform.eulerAngles.y; You.ResetAll(); You.gameObject.SetActive(false); if (suitThing != null) suitThing.gameObject.SetActive(false);
            SuitLogOn(); suitKneel = 0; if (suitLent == 0) Save.suits.flown = true; suitOn = InPlane = true; flyer = null; flyCrashed = flyBail = false; flyShake = 0; suitFly.Heat = 0.12f; SuitTuned(); suitFly.Be(SuitNow); suitFly.Stand(at, yaw); suitDeck = new SuitDeck(); suitCrack = 0; suitWet = suitOnDeck = suitUpHeld = suitDownHeld = false; suitFinger = -99;
            if (InMine) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; pineViewLock = true; } else { FlyViewOn(at, yaw); SuitAirFor(at); }
            suitYaw = suitCamYaw = yaw; suitTilt = 0; suitCamBack = 2.2f; suitCamHigh = at.y; suitLitAt = Time.time; flyGround = at.y;
            PerfLog.Did("suit air"); suit.Wear(); BuildSuitHud(); SuitView(suitInside); if (InMine) { RaftsAway(); raftFrom = -1; splinters = SplinterMost; } else { splinters = SplinterMost; raftFrom = -1; StartCoroutine(RaftsLater()); } suitWay = Save.hounds == 0 ? 2 : 1; lanceAt = flareAt = -99;
            AudioSource Loop(string name, string clip) { var a = new GameObject(name).AddComponent<AudioSource>(); a.transform.SetParent(transform, false); a.clip = AirSounds.Clip(clip); a.loop = true; a.spatialBlend = 0; a.volume = 0; a.playOnAwake = false; if (a.clip != null) a.Play(); return a; }
            suitBurn = Loop("Suit jets", "suit_burn"); suitWind = Loop("Wind", "cabin"); suitBreath = Loop("Breathing", "suit_breath");
            PlayClip(AirSounds.Clip("suit_light"), 0.55f); Haptics.Hit(0.7f);
            if (!InMine) Hud.Say("Hold the arrow to lift off. Push the stick past its edge to fly.", Hud.Gold, 5);
        }

        /// The practice targets stand out at sea: there's time for them once you're standing in it.
        IEnumerator RaftsLater() { yield return new WaitForSeconds(0.7f); if (suitOn && !InMine && raftRoot == null && !SuitWestern) { PerfLog.Did("practice targets"); SetUpRafts(); } }

        /// Out of it. Standing somewhere you can walk, it stays right there; anywhere else you come down first.
        void LeaveSuit()
        {
            if (!suitOn || InMine || LabBusy || suitPinned || LabLeave()) return; LeaveSuitNow(suitFly.Pos, suitFly.Yaw);
        }

        void LeaveSuitNow(Vector3 at, float yaw)
        {
            if (InMine) { SuitOffBelow(at, yaw); return; } bool here = suitFly.Now == SuitFlight.Way.Stand && SuitDoorOk();
            SuitLogOff(); SuitFightAway(); suitOn = InPlane = false; suitOffAt = Time.time; suitAiming = false; HideSuitHud(); FlyViewOff(); flyAir?.Close(); flyAir = null; suitDeck = null; GunProbe.Rest(); RaftsAway(); SplintersAway();
            foreach (var a in new[] { suitBurn, suitWind, suitBreath }) if (a != null) Destroy(a.gameObject); suitBurn = suitWind = suitBreath = null;
            var turn = Quaternion.Euler(0, yaw, 0); var spot = here ? at + turn * Vector3.forward * 1.6f : Landing(at, suitAfloat); if (here && Lab.Down) spot = LabBeside(at, yaw); else if (here && !Town.Walkable(spot)) spot = Landing(spot, false);
            if (here) PutSuit(at, yaw); else { SuitAway(); if (Flat(spot - suitHome).sqrMagnitude < 90 * 90) PutSuit(suitHome, suitHomeYaw); }
            You.gameObject.SetActive(true); You.ResetAll(); You.Place(spot, yaw); PlayClip(AirSounds.Clip("suit_light"), 0.25f);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; Rig.Yaw = yaw; Rig.Pitch = 22; Rig.Distance = 12; Rig.Snap(); if (!Shooting) Save.Write();
        }

        /// Is this somewhere you can get out? On the ground, not on a roof or in the water.
        bool SuitDoorOk() => !InMine && suitFly.Now == SuitFlight.Way.Stand && (!suitOnDeck || suitOnRoad) && !suitAfloat && suitFly.Speed < 1 && (SuitWestern || Town.World.Contains(new Vector2(suitFly.Pos.x, suitFly.Pos.z))) && Town.Walkable(suitFly.Pos);

        // ---------- What's under you and in the way ----------

        /// How high you'd stand here. deck: it's a roof or something else up off the ground.
        float SuitFloor(Vector3 p, out bool wet, out bool deck)
        {
            if (InMine) { wet = false; if (OnHold(p, out float hold)) { deck = false; return hold; } float rock = mine.MineFloor(p), on = mine.TopUnder(p, p.y + 0.45f); if (InTruck(new Vector3(p.x, rock + 1, p.z)) != null && p.y > rock + 2) on = Mathf.Max(on, rock + 2.5f); deck = on > rock + 0.3f; return Mathf.Max(rock, on); }
            if (Lab.GroundY(p, out float low)) { wet = deck = false; return low; }
            float g = p.z < -5000 || Town.World.Contains(new Vector2(p.x, p.z)) || Mtn.In(p.x, p.z) ? PocketPet.Town.GroundY(p.x, p.z, p.y + (suitFly.Aloft ? -0.3f : 0.4f)) : Beyond.H(p.x, p.z);
            wet = suitWet && g < 0.5f; deck = g > 1.5f && flyAir.Hit(new Vector3(p.x, g + 0.05f, p.z)); suitOnRoad = deck; if (wet) g = PocketPet.Town.OceanY;      // a road deck fills its block too
            if (suitDeck.Knows(p))
            {
                float d = suitDeck.Floor(p); if (d <= g + 0.03f || d > p.y + 0.55f) return g;
                if (d > g + 0.45f) { deck = true; suitOnRoad = false; } if (d > g + 0.3f) wet = false; return d;
            }
            // Too fast or too high for the picture: the tops of the 2 m blocks.
            float top = flyAir.Top(p.x, p.z); if (top > g + 2 && top <= p.y + 0.4f) { deck = true; suitOnRoad = false; wet = false; return top; }
            return g;
        }

        bool SuitSolid(Vector3 p, float floor, bool deck)
        {
            // What you're standing on fills its block of the map, so just over a roof that block doesn't count.
            if (Lab.Down) return false; if (UnderSea) return !SwimRoom(p); if (InMine) return BodyInRock(p, floor);
            bool At(float up) { var q = p + Vector3.up * up; return !(deck && q.y < floor + 2.02f) && AirHit(q); }
            if (At(1) || At(1.75f) || (deck || SuitNow.Heavy) && At(2.3f) || SuitNow.Heavy && At(3.3f)) return true;
            if (suitFly.Aloft && SuitInManor(p + Vector3.up)) return true; if (suitFly.Aloft && InsideTower(p)) return true;
            foreach (var (r, lo, hi) in fieldTops) if (p.y + 1 > lo && p.y + 1 < hi && r.Contains(new Vector2(p.x, p.z))) return true;
            return Mtn.In(p.x, p.z) && p.y + 1 < Mtn.Grid(p.x, p.z) - 1.5f && !suitOnDeck && p.y > floor + 1.5f;
        }

        /// A tall building is a shell with a few rooms in it. In the air all of it counts as solid, so nobody flies up inside one through its lobby.
        bool InsideTower(Vector3 p)
        {
            if (p.z < -5000) return false; if (suitTowers == null || Flat(p - suitTowersAt).sqrMagnitude > 2500) { suitTowersAt = p; suitTowers ??= new System.Collections.Generic.List<(Rect, float)>(); suitTowers.Clear(); foreach (var (f, top) in Town.Roofs) if (top > 14 && f.width > 8 && f.height > 8 && p.x > f.xMin - 60 && p.x < f.xMax + 60 && p.z > f.yMin - 60 && p.z < f.yMax + 60 && !ParkingGarage.InKeep(new Vector3(f.center.x, 0, f.center.y), 0)) suitTowers.Add((Rect.MinMaxRect(f.xMin + 2.5f, f.yMin + 2.5f, f.xMax - 2.5f, f.yMax - 2.5f), top - 4)); }
            foreach (var (f, top) in suitTowers) if (p.y > 2.5f && p.y < top && f.Contains(new Vector2(p.x, p.z))) return true; return false;
        }
        bool suitOnRoad; System.Collections.Generic.List<(Rect, float)> suitTowers; Vector3 suitTowersAt;

        /// The manor isn't in the map of solid things. Its glass and its roofs stop you in the air; on foot you use the doors.
        static bool SuitInManor(Vector3 p) => p.y > Manor.Top - 1 && p.y < Manor.Top + 6 && Manor.Indoors(p) && p.y < Manor.Top + (Flat(p - Manor.Rotunda).magnitude < 13 ? 5.5f : 4);

        /// Walking: the town's own walls on the ground, the picture from above on a roof.
        bool SuitStep(Vector3 from, Vector3 to, float floor, bool deck)
        {
            if (InMine) return !BodyInRock(to, floor) || BodyInRock(from, floor);
            if (!deck) return Town.StepOk(from, to) || !Town.Walkable(from);
            if (!suitDeck.Knows(to)) return true; var ahead = to + Flat(to - from).normalized * 0.35f;
            return suitDeck.Floor(ahead) < floor + 0.9f && !SuitSolid(to, floor, true);
        }

        // ---------- Every frame ----------

        void SuitTick()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.12f); if (dt <= 0) return; if (suit == null) { LeaveSuit(); return; }
            if (InMine) Rig.Cam.farClipPlane = Tunnels ? 260 : OverStorm ? 1300 : 900; else { RenderSettings.fogStartDistance = 420; RenderSettings.fogEndDistance = FlyView - 150; Rig.Cam.farClipPlane = FlyView; } Rig.Mode = CameraRig.View.Scope;
            SuitLogTick(dt); var f = suitFly; if (LabFlight(dt)) return; SuitLooking(dt); var stick = Hud.Busy ? Vector2.zero : Hud.Stick.Value; bool rim = Hud.Stick.Rim || Hud.Stick.Locked;
            if (Hud.Stick.Locked && stick.y < 0.5f) stick = new Vector2(stick.x, 1);
            var h = suitHands != null ? suitHands() : new SuitFlight.Hands { Stick = stick, Rim = rim, Up = suitUpHeld, Down = suitDownHeld };
            if (suitHands != null) { suitYaw = h.Yaw; suitTilt = h.Pitch; }
            suitUpNow = h.Up; suitLean = h.Stick.y > 0.1f && !h.Down; suitPush = h.Stick.y > 0.35f || h.Up; if (Tunnels && !UnderSea || hefted != null || torchOn || guardHeld && !f.Aloft || suit.Hold) h.Rim = false;      // both hands full
            if (suitPinned) { h.Stick = Vector2.zero; h.Rim = h.Up = h.Down = false; }      // braced against something: it goes where that goes
            // Flat out, the stick leans you into a turn as well.
            if (f.Now == SuitFlight.Way.Cruise) suitYaw += h.Stick.x * (Mathf.Abs(h.Stick.x) > 0.15f ? 62 : 0) * dt;
            f.Swim = UnderSea; suit.Swim = f.Swim; if (InMine) SaltEdge(dt); else SuitEdge(dt); bool inWhite = !InMine && CloudFlight(dt); if (!suitOn) return; h.Yaw = suitYaw; h.Pitch = suitTilt; if (Lab.Down && h.Up) { h.Up = false; LabLaunch(); }

            if ((suitWetAt -= dt) < 0) { suitWetAt = 0.15f; var p0 = f.Pos + f.Vel * 0.1f; p0.y = 0; suitWet = FlySurface(p0) == 1; }
            if (!InMine && new Vector2(f.Vel.x, f.Vel.z).magnitude < 34) suitDeck.Look(f.Pos, f.Vel);
            var was0 = f.Now; float ground = 0; int steps = inWhite ? 0 : Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(dt / 0.02f, f.Speed * dt / 1.2f))); float s = dt / Mathf.Max(1, steps); if (inWhite) ground = FlyFloor(f.Pos);
            for (int i = 0; i < steps; i++)
            {
                var was = f.Pos; ground = SuitFloor(was, out bool wet, out suitOnDeck); suitAfloat = wet; float high = was.y - ground;
                float cool = Mathf.Clamp01(Weather.Rain * 0.4f + Mathf.InverseLerp(250, 800, was.y) * 0.4f + (wet ? Mathf.InverseLerp(7, 2, high) * 0.9f : 0)); if (OverStorm) cool = 0.45f; else if (SuitNow.Snow && InMine) { f.Warm = SuitNow.Warm * (Tunnels ? 1 : 0.6f); if (!Tunnels) cool = 0.3f; } else if (SuitNow.Snow) { bool sand = Dunes.OnSand(was), snow = Mtn.In(was.x, was.z) && Mtn.Snowy(was) || Mtn.In(was.x, was.z) && was.y > 180; f.Warm = SuitNow.Warm * (sand ? 1.7f : snow ? 0.45f : 1); if (!sand) cool = Mathf.Min(1, cool + (snow ? 0.45f : 0.12f)); }
                if (Time.time < suitSlipTill && h.Up && f.Now == SuitFlight.Way.Hover && !f.Locked) { h.Stick = Vector2.zero; h.Rim = false; f.Vel.x = suitSlip.x * 5; f.Vel.z = suitSlip.z * 5; }
                f.Step(s, h, ground, wet, cool);
                if (f.Landed) { f.Landed = false; SuitDown(f.Sink, wet); }
                if (f.Now == SuitFlight.Way.Stand)
                {
                    if (Flat(f.Pos - was).sqrMagnitude < 1e-8f || SuitStep(was, f.Pos, ground, suitOnDeck)) continue;
                    var x = new Vector3(f.Pos.x, f.Pos.y, was.z); var z = new Vector3(was.x, f.Pos.y, f.Pos.z);
                    if (SuitStep(was, x, ground, suitOnDeck)) f.Pos = x; else if (SuitStep(was, z, ground, suitOnDeck)) f.Pos = z; else { f.Pos = new Vector3(was.x, f.Pos.y, was.z); f.Vel = Vector3.zero; }
                    continue;
                }
                if (!InMine && SuitCliff(was)) continue; SuitBump(was, ground);
                if (f.Now == SuitFlight.Way.Cruise && !f.Swim) SuitSkim();
            }
            flyGround = ground; flyAir?.Follow(f.Pos, f.Vel);
            if (f.Lifted) { f.Lifted = false; PlayClip(AirSounds.Clip("suit_light"), 0.8f); Haptics.Hit(0.6f); flyShake = Mathf.Max(flyShake, 0.35f); SuitDust(ground, suitAfloat, 1); }
            if (f.Opened) { f.Opened = false; PlayClip(AirSounds.Clip("suit_light"), 0.5f); Haptics.Hit(0.5f); flyShake = Mathf.Max(flyShake, 0.45f); }
            if (f.TooHot) { f.TooHot = false; Sfx("ui_error_004", 0.7f); Haptics.Hit(1); Hud.Say("Too hot. The jets are locked until the cell cools.", Hud.Coral, 3); }
            if (f.Cooled) { f.Cooled = false; if (f.Aloft) PlayClip(AirSounds.Clip("suit_light"), 0.6f); }

            // The suit itself.
            suit.transform.SetPositionAndRotation(f.Pos, Quaternion.Euler(0, f.Yaw, 0)); var fwd = Quaternion.Euler(0, f.Yaw, 0); float along = Vector3.Dot(f.Vel, fwd * Vector3.forward);
            suit.Now = f.Now == SuitFlight.Way.Stand ? Suit.Pose.Stand : f.Quiet && !f.Locked && f.Speed > 16 ? Suit.Pose.Cruise : f.Locked || f.Quiet ? Suit.Pose.Fall : f.Now == SuitFlight.Way.Cruise ? Suit.Pose.Cruise : Suit.Pose.Hover;
            suit.Heat = f.Quiet ? 0 : f.Heat; suit.Thrust = f.Thrust; suit.Pace = f.Now == SuitFlight.Way.Hover && !f.Quiet ? 0 : f.Speed; suit.Climb = f.Pitch; suit.Side = f.Bank + (f.Stagger > 0 ? Mathf.Sin(Time.time * 26) * 24 * f.Stagger : 0);
            suit.Lean = Mathf.Clamp(along * 1.7f, -22, 40) + (f.Stagger > 0 ? Mathf.Sin(Time.time * 19) * 30 * f.Stagger : 0); suit.Open = f.Now == SuitFlight.Way.Cruise || (f.Locked || f.Quiet) && f.Aloft ? 1 : f.Now == SuitFlight.Way.Hover ? 0.5f : 0; suit.Aim = Mathf.MoveTowards(suit.Aim, suitAiming || Time.time - splinterAt < 0.4f ? 1 : 0, dt * 5);
            suit.Look = Mathf.DeltaAngle(f.Yaw, suitYaw); suit.LookUp = -suitTilt; suit.Dark = FlyDark; suit.Tick(dt);
            if (f.Now == SuitFlight.Way.Stand && f.Speed > 1) { suitStep += f.Speed * dt * 0.67f / SuitNow.Big; if (suitStep > 1) { suitStep = 0; Sfx("impactPlate_light_000", 0.12f + f.Speed * 0.02f); if (SuitNow.Heavy) { PlayClip(CarSound.Any("thud"), 0.32f + f.Speed * 0.03f); flyShake = Mathf.Max(flyShake, 0.12f + f.Speed * 0.012f); Haptics.Hit(0.35f); SuitPuffs(f.Pos, false, 3, 0.7f, 2.2f); } } }
            suit.TorchWay = SuitAhead; SuitFightTick(dt); if (!suitOn || suit == null) return; HoundTick(dt);
            // Low and slow you're somebody people see; high up the town doesn't have to keep up with you.
            if (Save.wanted > 0 || f.Pos.y - ground < 70 && f.Speed < 32) { var y = f.Pos; if (y.z > -5000) You.transform.position = y; }
            if (SuitWestern) { You.transform.position = Flat(f.Pos); Abroad.Feet = Mathf.Max(ground, FlyFloor(f.Pos)); }
            suitCrack = Mathf.MoveTowards(suitCrack, 0, dt * 0.055f); flyShake = Mathf.MoveTowards(flyShake, 0, dt * 1.6f);
            if (InMine) BelowTick(dt); if (trucks.Count > 0) TrucksTick(dt); SuitSpray(dt, ground); SuitCamera(dt); if (!InMine) Sky.Dip = Mathf.Clamp(Rig.Cam.transform.position.y / FlyView, 0.004f, 0.4f); SuitSounds(dt); SplinterTick(dt); SuitHudTick(dt);
        }

        /// A cliff or a steep bank is a wall, not something to be lifted onto.
        bool SuitCliff(Vector3 was)
        {
            var f = suitFly; var p = f.Pos; float g = FlyFloor(p); if (g - p.y < 2.5f || p.y < was.y - 1.5f && FlyFloor(was) > was.y - 3) return false;
            var n = new Vector3(FlyFloor(p + Vector3.left * 2) - FlyFloor(p + Vector3.right * 2), 0, FlyFloor(p + Vector3.back * 2) - FlyFloor(p + Vector3.forward * 2)); if (n.sqrMagnitude < 0.01f) n = -Flat(f.Vel); if (n.sqrMagnitude < 0.01f) return false; n.Normalize();
            SuitKnock(f.Hit(was + n * 0.1f, n), was + Vector3.up * 1.3f - n * 0.6f); return true;
        }

        Vector3 suitSlip; float suitSlipTill;        // on the way out from under a ledge, and until when

        /// Walls: slide along them when slow, get thrown back when fast.
        void SuitBump(Vector3 was, float ground)
        {
            var f = suitFly; var to = f.Pos; bool deck = suitOnDeck; if (!SuitSolid(to, ground, deck)) return;
            // Already inside a block (they're fatter than the wall they stand for): out is always open, further in isn't.
            if (SuitSolid(was, ground, deck)) { if (UnderSea) { f.Pos = Vector3.MoveTowards(was, mine.IceFree(was + Vector3.up, 0.52f) + Vector3.down, 0.1f); f.Vel *= 0.6f; return; } if (InMine) { var free = mine.MineNear(was.x - mine.O.x, was.z - mine.O.z, 0.5f); f.Pos = Vector3.MoveTowards(was, new Vector3(free.x, Mathf.Min(was.y, free.y + 1), free.z), 0.12f); f.Vel *= 0.5f; return; } if (Town.Walkable(to) || !Town.Walkable(was)) return; f.Pos = new Vector3(was.x, Mathf.Max(to.y, was.y), was.z); f.Vel = new Vector3(0, f.Vel.y, 0); return; }
            bool hx = SuitSolid(new Vector3(to.x, was.y, was.z), ground, deck), hy = SuitSolid(new Vector3(was.x, to.y, was.z), ground, deck), hz = SuitSolid(new Vector3(was.x, was.y, to.z), ground, deck);
            // Down on top of something: that's a landing, once the picture of it is in.
            if (hy && !hx && !hz && f.Vel.y < 0) { f.Pos = new Vector3(to.x, was.y, to.z); if (f.Now == SuitFlight.Way.Cruise) { if (f.Vel.y < -10) f.Brake(f.Vel * 0.15f); else SuitKnock(f.Hit(f.Pos, Vector3.up), f.Pos); } else f.Vel.y = Mathf.Max(f.Vel.y, -3); return; }
            // Up against a cornice or the underside of a bridge: going up slides you out from beneath it, if there's open air close by.
            if (hy && f.Vel.y > 0 && suitUpNow && !InMine && f.Now == SuitFlight.Way.Hover && !f.Locked)
                for (float r = 1; r < 6.1f; r++) for (int k = 0; k < 8; k++)
                {
                    var d = Quaternion.Euler(0, k * 45, 0) * Vector3.forward; if (SuitSolid(was + d * r, ground, deck) || SuitSolid(was + d * r + Vector3.up * 2.2f, ground, deck) || SuitSolid(was + d * r * 0.5f, ground, deck)) continue;
                    f.Pos = was + d * 0.1f; if (SuitSolid(f.Pos, ground, deck)) f.Pos = was; f.Vel = new Vector3(d.x * 5, 1, d.z * 5); suitSlip = d; suitSlipTill = Time.time + 0.25f + r * 0.1f; return;
                }
            var n = new Vector3(hx ? -Mathf.Sign(to.x - was.x) : 0, hy ? -Mathf.Sign(to.y - was.y) : 0, hz ? -Mathf.Sign(to.z - was.z) : 0); if (n == Vector3.zero) n = -f.Vel; n.Normalize();
            var back = new Vector3(hx || !hz && !hy ? was.x : to.x, hy ? was.y : to.y, hz || !hx && !hy ? was.z : to.z); if (SuitSolid(back, ground, deck)) back = was;
            SuitKnock(f.Hit(back, n), back + Vector3.up * 1.3f - n * 0.6f);
            // A ledge or a low wall round a roof: pushing on against it takes you up over it.
            if (!InMine && !f.Heavy && !f.Locked && f.Now == SuitFlight.Way.Hover && suitLean && (hx || hz) && f.Speed < 15 && !SuitSolid(back + Vector3.up * 2.6f, ground, false) && !SuitSolid(back + Vector3.up * 2.6f - n * 0.9f, ground, false)) f.Vel.y = Mathf.Max(f.Vel.y, 5);
        }

        void SuitKnock(float hard, Vector3 at)
        {
            if (hard < 7) return; if (hard > 22) SuitBreak(Mathf.Min((hard - 22) * 0.12f, Mathf.Max(0, suitHull - 16))); float k = Mathf.InverseLerp(7, 60, hard); suitCrack = Mathf.Min(1, suitCrack + (hard > 14 ? 0.3f + k : 0)); flyShake = Mathf.Max(flyShake, 0.3f + k * 1.2f); Haptics.Hit(0.4f + k);
            PlayClip(CarSound.Any(hard > 20 ? "crash" : "thud"), 0.35f + k * 0.6f); Bullets.Burst(at, -suitFly.Vel.normalized + Vector3.up * 0.3f, suitFly.Vel, Bullets.Kind.Stone, 1.5f + k * 2);
        }

        /// Flat out and touching the ground: at a shallow angle it skips off, straight in it's a landing nobody forgets.
        void SuitSkim()
        {
            var f = suitFly; float g = SuitFloor(f.Pos, out bool wet, out bool deck); if (f.Pos.y > g + (wet ? 0.5f : 0.7f)) return;
            if (wet) { if (f.Vel.y < 0) { float into = -f.Vel.y; f.Pos.y = g + 0.5f; f.Vel.y = into * 0.12f; if (into > 10) { SuitSplash(f.Pos, Mathf.Clamp(into / 16, 1, 4)); PlayClip(CarSound.Any("thud"), 0.4f); f.Vel *= 0.9f; suitTilt = Mathf.Max(suitTilt, -2); } } return; }
            // No picture of this roof yet: brake just over it and come down properly.
            if (deck && !InMine && !suitDeck.Knows(f.Pos)) { if (f.Vel.y < -10) { f.Pos.y = g; f.Brake(new Vector3(f.Vel.x * 0.15f, -6, f.Vel.z * 0.15f)); return; } }
            Vector3 up = Vector3.up; if (!deck) { float x = FlyFloor(f.Pos + Vector3.right * 1.5f) - FlyFloor(f.Pos + Vector3.left * 1.5f), z = FlyFloor(f.Pos + Vector3.forward * 1.5f) - FlyFloor(f.Pos + Vector3.back * 1.5f); if (Mathf.Abs(x) < 6 && Mathf.Abs(z) < 6) up = new Vector3(-x / 3, 1, -z / 3).normalized; }
            if (f.Skim(g, up)) { if (f.Sink > 4) { SuitKnock(f.Sink, f.Pos); SuitDust(g, false, 0.6f); } suitTilt = Mathf.Max(suitTilt, -3); return; }
            f.Landed = false; SuitDown(f.Sink, false);
        }

        void SuitDown(float sink, bool wet)
        {
            float k = Mathf.Clamp01(sink / 30); PlayClip(CarSound.Any("thud"), 0.25f + k * 0.75f); if (sink > 9) PlayClip(CarSound.Any("crash"), k * 0.6f); Haptics.Hit(0.3f + k); flyShake = Mathf.Max(flyShake, 0.1f + k * 1.2f);
            if (sink > 9) suit.Slam(); SuitDust(suitFly.Pos.y, false, 0.5f + k * 2.5f); if (suitTilt < -12) suitTilt = -6;
        }

        // ---------- Dust, spray ----------

        ParticleSystem suitDust; float suitDustClock;

        void SuitPuffs(Vector3 at, bool wet, int n, float size, float speed)
        {
            if (suitDust == null)
            {
                suitDust = Cloud("Suit dust", Vector3.zero, transform, false, 220); var m = suitDust.main; m.loop = false; m.playOnAwake = false; m.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.7f); m.gravityModifier = -0.02f; var e = suitDust.emission; e.enabled = false;
                var sl = suitDust.limitVelocityOverLifetime; sl.enabled = true; sl.limit = 1.4f; sl.dampen = 0.09f; FadePuff(suitDust, 0.5f, 2.4f, new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (0f, 0f), (1f, 0.08f), (0.5f, 0.5f), (0f, 1f) });
            }
            for (int i = 0; i < n; i++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2; var out_ = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                suitDust.Emit(new ParticleSystem.EmitParams { position = at + out_ * 0.5f + Vector3.up * 0.25f, velocity = out_ * speed * UnityEngine.Random.Range(0.5f, 1.1f) + Vector3.up * speed * 0.12f, startSize = size * UnityEngine.Random.Range(0.7f, 1.3f), startColor = wet ? new Color(0.92f, 0.96f, 1, 0.5f) : new Color(0.62f, 0.57f, 0.49f, 0.42f) }, 1);
            }
        }

        /// A column of white water, and a ring of it running outward.
        void SuitSplash(Vector3 at, float size)
        {
            at.y = InMine ? mine.O.y : PocketPet.Town.OceanY; SuitPuffs(at, true, 14, 1.2f + size * 0.7f, 3 + size * 3);
            for (int i = 0; i < 18; i++) { var o = UnityEngine.Random.insideUnitCircle * size * 0.6f; suitDust.Emit(new ParticleSystem.EmitParams { position = at + new Vector3(o.x, 0.3f, o.y), velocity = new Vector3(o.x, 0, o.y) + Vector3.up * size * UnityEngine.Random.Range(3f, 11f), startSize = (0.9f + size * 0.6f) * UnityEngine.Random.Range(0.6f, 1.3f), startColor = new Color(0.95f, 0.98f, 1, 0.75f), startLifetime = 1.1f + size * 0.35f }, 1); }
        }

        /// A dark thread of smoke from what's broken.
        void SuitSmoke(Vector3 at) { if (suitDust == null) SuitPuffs(at, false, 1, 0.3f, 0.2f); suitDust.Emit(new ParticleSystem.EmitParams { position = at + UnityEngine.Random.insideUnitSphere * 0.08f, velocity = suitFly.Vel * 0.35f + Vector3.up * 0.9f, startSize = UnityEngine.Random.Range(0.25f, 0.45f), startColor = new Color(0.1f, 0.095f, 0.09f, 0.5f) }, 1); }

        void SuitDust(float ground, bool wet, float much) => SuitPuffs(new Vector3(suitFly.Pos.x, ground, suitFly.Pos.z), wet, Mathf.RoundToInt(10 + much * 9), 0.8f + much * 0.4f, 4 + much * 3);

        /// The jets stir up whatever is under them.
        void SuitSpray(float dt, float ground)
        {
            var f = suitFly; float high = f.Pos.y - ground; if (f.Swim || !f.Aloft || f.Thrust < 0.1f || high > 7 || (suitDustClock -= dt) > 0) return; bool wet = suitAfloat;
            suitDustClock = f.Now == SuitFlight.Way.Cruise ? 0.05f : 0.13f; float k = 1 - high / 7; SuitPuffs(new Vector3(f.Pos.x, ground, f.Pos.z) - Flat(f.Vel) * 0.02f, wet, wet ? 3 : 2, Mathf.Lerp(0.5f, 1.1f, k), Mathf.Lerp(2, 5.5f, k));
        }

        // ---------- Looking ----------

        /// A finger on the open screen turns you; the buttons turn you too while you hold them.
        void SuitLooking(float dt)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && t.fingerId != Hud.Stick.Finger && !Hud.OverUi(t.position) && (Thumbs.LeftHanded ? t.position.x < Screen.width * 0.76f : t.position.x > Screen.width * 0.24f)) suitFinger = t.fingerId;
                if (t.fingerId != suitFinger) continue;
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { suitFinger = -99; continue; }
                SuitLookBy(t.deltaPosition);
            }
            // Level flight by itself, once you're close to it and not steering.
            if (suitFinger == -99 && suitFly.Now == SuitFlight.Way.Cruise && Mathf.Abs(suitTilt) < 5) suitTilt = Mathf.MoveTowards(suitTilt, 0, dt * 3);
        }

        void SuitLookBy(Vector2 px) { float k = (suitAiming ? 90 : 140f) / Mathf.Max(Screen.height, 1); suitYaw += px.x * k; suitTilt = Mathf.Clamp(suitTilt + px.y * k, -80, 74); }

        /// Past the last road there are only mountains and sea: you come round by yourself.
        void SuitEdge(float dt)
        {
            if (InClouds) return; var p = suitFly.Pos; bool there = SuitWestern; var w = there ? Abroad.Coast.Area : Town.World; if (there) { const float In = 60; w = Rect.MinMaxRect(w.xMin + 380 + In, w.yMin + 700 + In, w.xMax - 520 - In, w.yMax - 420 - In); } else if (SuitWay(out _, out _, out _) && Trip != null && Trip.Land == "west" && !WingsOn) w.xMin -= 400; float dx = PocketPet.Num.Max(w.xMin - 380 - p.x, p.x - w.xMax - 520, 0), dz = PocketPet.Num.Max(w.yMin - 700 - p.z, p.z - w.yMax - 420, 0); if (dx <= 0 && dz <= 0) return;
            float want = Quaternion.LookRotation(new Vector3(w.center.x - p.x, 0, w.center.y - p.z)).eulerAngles.y, k = Mathf.Clamp01((dx + dz) / 160);
            if (Mathf.Abs(Mathf.DeltaAngle(suitYaw, want)) > 35) suitYaw = Mathf.MoveTowardsAngle(suitYaw, want, dt * Mathf.Lerp(40, 170, k));
            if (suitFly.Now != SuitFlight.Way.Cruise) suitFly.Vel += Quaternion.Euler(0, want, 0) * Vector3.forward * dt * 60 * k;
            if (Time.time > flyToldEdge) { flyToldEdge = Time.time + 25; Hud.Say(there ? "That's as far as the map of the coast goes. Turning back." : p.z < w.yMin ? "Nothing but ocean out here. Turning back." : "That's the edge of the county. Turning back.", Hud.Gold, 3); }
        }

        void SuitView(bool inside) { suitInside = inside; suit?.Inside(inside); suitCamYaw = suitYaw; suitCamHigh = suitFly.Pos.y; if (visorUi != null) visorUi.SetActive(inside); }

        void SuitCamera(float dt)
        {
            var f = suitFly; var cam = Rig.Cam; var c = cam.transform; float quick = Mathf.InverseLerp(15, f.Top, f.Speed), t = Time.time; bool cruise = f.Now == SuitFlight.Way.Cruise;
            float buzz = flyShake * 0.13f + (cruise ? quick * quick * 0.012f : 0) + f.Thrust * 0.003f; var jig = new Vector3(Mathf.PerlinNoise(t * 17, 0) - 0.5f, Mathf.PerlinNoise(0, t * 19) - 0.5f, 0) * buzz * 2;
            flyRoll = Mathf.Lerp(flyRoll, f.Bank * (suitInside ? 0.42f : 0.26f), 1 - Mathf.Exp(-dt * 4)); float zoom = suitAiming ? 0.82f : 1;
            if (suitInside)
            {
                var look = Quaternion.Euler(-suitTilt + jig.y * 50, suitYaw + jig.x * 40, -flyRoll); c.position = suit.HeadAt + look * new Vector3(0, 0, 0.05f) + jig * 0.4f; c.rotation = look; if (UnderSea && !mine.IceRoom(c.position, 0.2f)) c.position = mine.MineCamera(SuitChest, c.position);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Lerp(66, 74, quick) * zoom, 1 - Mathf.Exp(-dt * 6)); cam.nearClipPlane = 0.08f;
            }
            else
            {
                suitCamYaw = Mathf.LerpAngle(suitCamYaw, suitYaw, 1 - Mathf.Exp(-dt * 14)); float back = f.Now == SuitFlight.Way.Stand ? 3.9f : cruise ? Mathf.Lerp(5, 5.8f, quick) : 5; if (suitAiming) back *= 0.8f; float big = SuitNow.Big; back *= Mathf.Lerp(1, big, 0.85f);
                suitCamSide = Mathf.Lerp(suitCamSide, torchOn ? 1.15f : 0.55f, 1 - Mathf.Exp(-dt * 5));   // the Torch has to be seen past your shoulder
                suitCamBack = Mathf.Lerp(suitCamBack, back, 1 - Mathf.Exp(-dt * 3)); suitCamHigh = Mathf.Abs(suitCamHigh - f.Pos.y) > 3 ? f.Pos.y + Mathf.Sign(suitCamHigh - f.Pos.y) * 3 : Mathf.Lerp(suitCamHigh, f.Pos.y, 1 - Mathf.Exp(-dt * (cruise ? 14 : 7)));
                var aim = Quaternion.Euler(-suitTilt + (cruise ? 13 : 7), suitCamYaw, 0); var mid = new Vector3(f.Pos.x, suitCamHigh + (cruise ? 1.5f : 1.75f * big), f.Pos.z) + aim * new Vector3(cruise ? 0 : suitCamSide * big, cruise ? 0.7f : 0.15f, 0);
                // Not through a wall behind you.
                if (Tunnels) { var held = mine.MineCamera(mid - aim * new Vector3(suitCamSide * 0.6f, 0, 0), mid - aim * Vector3.forward * suitCamBack); float got = (held - mid).magnitude; if (got < suitCamBack - 0.6f) suitCamBack = Mathf.Lerp(suitCamBack, Mathf.Max(0.8f, got), 1 - Mathf.Exp(-dt * 8)); c.position = held + aim * jig * 3; c.rotation = Quaternion.Euler(-suitTilt + 2, suitCamYaw, -flyRoll); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 62, 1 - Mathf.Exp(-dt * 6)); cam.nearClipPlane = 0.12f; Rig.Focus = f.Pos; Rig.Yaw = suitYaw; return; }
                if (Lab.Down) { var near = Lab.Fit(mid - aim * new Vector3(suitCamSide * 0.7f, 0, 0), mid - aim * Vector3.forward * suitCamBack); c.position = near + aim * jig * 3; c.rotation = Quaternion.Euler(-suitTilt + 2, suitCamYaw, -flyRoll); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 58, 1 - Mathf.Exp(-dt * 6)); cam.nearClipPlane = 0.12f; Rig.Focus = f.Pos; Rig.Yaw = suitYaw; return; }
                float d = suitCamBack; bool start = AirHit(mid); for (float q = 0.6f; q < d; q += 0.6f) { var at = mid - aim * Vector3.forward * q; bool hit = AirHit(at) && !(suitOnDeck && at.y < flyGround + 2.02f); if (!hit) start = false; else if (!start) { d = Mathf.Max(1, q - 0.5f); break; } }
                var want = mid - aim * Vector3.forward * d; want.y = Mathf.Max(want.y, (suitOnDeck ? flyGround : FlyFloor(want)) + 0.35f); if (d < suitCamBack - 0.6f) suitCamBack = Mathf.Lerp(suitCamBack, d, 1 - Mathf.Exp(-dt * 12));
                c.position = want + aim * jig * 3; c.rotation = Quaternion.Euler(-suitTilt + (cruise ? 5 : 2), suitCamYaw, -flyRoll);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Lerp(56, 66, quick) * zoom, 1 - Mathf.Exp(-dt * 6)); cam.nearClipPlane = 0.25f;
            }
            Rig.Focus = f.Pos; Rig.Yaw = suitYaw;
        }

        void SuitSounds(float dt)
        {
            var f = suitFly; float go = Mathf.InverseLerp(5, f.Top, f.Speed), ease = 1 - Mathf.Exp(-dt * 7), inn = suitInside ? 0.62f : 1;
            if (suitBurn != null) { suitBurn.volume = Mathf.Lerp(suitBurn.volume, f.Thrust * 0.55f * inn, ease); suitBurn.pitch = Mathf.Lerp(suitBurn.pitch, 0.78f + f.Thrust * 0.3f + go * 0.15f, ease); }
            if (suitWind != null) { suitWind.volume = f.Aloft ? go * go * (suitInside ? 0.3f : 0.5f) : 0; suitWind.pitch = 0.9f + go * 0.5f; }
            if (suitBreath != null) { suitBreath.volume = Mathf.Lerp(suitBreath.volume, UnderSea ? suitInside ? 0.6f : 0.35f : suitInside ? 0.2f + f.Heat * 0.25f : 0, ease * 0.5f); suitBreath.pitch = 1 + Mathf.Max(0, f.Heat - 0.4f) * 0.35f + suitCrack * 0.1f; }
            if (f.Now == SuitFlight.Way.Cruise && (suitRumble -= dt) < 0) { suitRumble = 0.25f; if (f.Speed > 70) Haptics.Rumble(0.12f, 10); }
        }

        /// Bullets ring off the plates and warm the cell.
        void SuitHurt(float dmg, Vector3 at)
        {
            if (SuitWound(dmg * 0.11f, at, lastShotFrom)) return; Spark(at, true); if (Time.time - suitHurtAt < 0.12f) return;
            suitHurtAt = Time.time; Sfx("impactPlate_heavy_001", 0.3f); Haptics.Hit(0.25f); suitCrack = Mathf.Min(1, suitCrack + dmg * 0.002f); flyShake = Mathf.Max(flyShake, 0.12f);
        }
    }
}
