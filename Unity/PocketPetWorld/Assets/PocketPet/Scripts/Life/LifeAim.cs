using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Aiming for yourself. Bullets go where the crosshair points and hit whatever is there: a head, a car door,
    /// a wall. The aim help only slows the view over somebody and leans it gently toward them; it never fires or
    /// picks a target for you. Everybody's bullets fly the same way, theirs too, so cover works because it's solid.
    public partial class Life
    {
        bool aimHeld, aimOn, aimWas;
        float aimPressedAt, bloom, hitShownAt = -9, suppressedAt = -9;
        bool hitKill, aimOnFoe;
        Vector3 aimPoint;
        Foe helpFoe;

        bool Aiming => gunOut && !knifeOut && !HandsBusy && (aimHeld || aimOn || LowShot) && plateUntil <= 0 && rollLeft <= 0 && vaultAt < 0;
        /// Down behind something or crouched, Fire alone brings the gun up to your eye: nobody shoots blind from there.
        bool LowShot => (crouched || inCover) && (firing || shotOwed || Time.time - firedAt < 0.7f) && !rangeOn;
        bool shotOwed; float shotOwedAt;
        bool Shooty => Aiming || firing || Blocking || Swinging || Time.time - lastShotAt < 0.7f;
        int GunNow => rangeOn ? rangeGun : Save.gun;

        /// 0 off, 1 light, 2 strong. Kept between sessions.
        static int AimHelp { get => PlayerPrefs.GetInt("aimhelp", 1); set => PlayerPrefs.SetInt("aimhelp", value); }

        /// A quick tap leaves the gun up until you tap again; holding it down aims only while you hold.
        void PressAim(bool down)
        {
            if (down)
            {
                if (!gunOut) { DrawGun(); if (!gunOut) return; }
                if (knifeOut) { blockHeld = true; return; }
                aimWas = aimOn; aimHeld = true; aimOn = false; aimPressedAt = Time.unscaledTime;
                return;
            }
            blockHeld = false;
            if (!aimHeld) return;
            aimHeld = false;
            aimOn = Time.unscaledTime - aimPressedAt < 0.28f && !aimWas;
        }

        void DrawGun()
        {
            if (Speed == 0) SetSpeed(1);
            if (gunOut || GunNow < 0 && Save.knife < 0) return;
            if (OnTug) return;
            if (You.Bike != null) You.Bike.Dismount();      // off the bike first, then the weapon
            if (GunNow < 0) knifeOut = true;
            You.CancelAll(); if (fistsOn) LowerFists();
            gunOut = true;
            nextShot = Mathf.Max(nextShot, Time.time + 0.3f);
            lastShotAt = Mathf.Max(lastShotAt, Time.time - 4);     // out for a few seconds at least
            if (knifeOut && !rangeOn) Sfx("knife_block_b", 0.18f); else PlayClip(Arms.Sound("rack"), 0.45f);
        }

        // ---------- Every frame ----------

        void AimTick(float dt, bool show)
        {
            bool on = gunOut && show;
            if (!on) { aimHeld = aimOn = false; }
            if (Rig.Gun != on)
            {
                Rig.Gun = on;
                if (on) { GunProbe.WarmUp(); if (Rig.Mode == CameraRig.View.Overview) Rig.FollowTarget = You.transform; }
                else { Rig.Aim = 0; Rig.Drop = 0; Rig.Zoom = 1; Rig.Glass = false; shotOwed = false; Rig.Side = 1; Rig.LookScale = 1; }
            }
            // The map of what's solid is kept only while somebody might shoot.
            bool fight = on || windowOut || !tossGone || foes.Exists(f => f.Active ? f.Team != 1 || Save.wanted >= 2 : f.Down ? Time.time - f.DownAt < 5 : f.Last != Ending.None);
            if (fight && !rangeOn && !Sniping && !InTank && !InHeli && !InShip && !InJet && (!InPlane || muleOn) && !bullOn)
            {
                var c = InCar && MyCar != null ? MyCar.transform.position : YouAt;
                FightMap.Focus = FoesMiddle();
                FightMap.Tick(c, InKarsaCity ? SandFeet.Ground(Flat(c)) : c.y < 0.05f && c.y > -0.05f ? SandFeet.Ground(c) : InCar && c.z > -5000 ? 0 : c.y, !Deployed && !InTower && ShopIn == null && You.InTown(c), WalkableHere);
                Bullets.Floor(FightMap.Ground);
            }
            else FightMap.Stop();

            StanceTick(dt, on); LeanTick(dt);
            SettleTick(dt);
            bloom = Mathf.MoveTowards(bloom, 0, dt * (Aiming ? 5.5f : 4));
            lockFoe = helpFoe = null; lockTarget = -1; aimOnFoe = false;
            You.AimYaw = null; Rig.HoldOn = null;
            You.Cap = !on ? crouched ? 1.9f : 99 : Aiming ? (crouched ? 1.8f : 2.1f) : crouched ? 2.5f : 99;
            if (dragging != null) You.Cap = Mathf.Min(You.Cap, 1.15f);
            if (lakeCap < 99) You.Cap = Mathf.Min(You.Cap, lakeCap);
            if (yourLimp > 0) You.Cap = Mathf.Min(You.Cap, Mathf.Lerp(3.6f, 1.5f, Mathf.Clamp01(yourLimp / 5)));
            var pose = GunPose.On(You.Look);
            pose.Strafe = on && Shooty && !inCover;
            if (!on) return;
            if (Aiming && You.Run && You.Moving) You.Cap = crouched ? 1.8f : 2.1f;

            Rig.Aim = Aiming ? 1 : 0;
            var cam = Rig.Cam.transform;
            var from = cam.position; var dir = Rig.LookRound ? Quaternion.Euler(Rig.ShoulderPitch, Rig.Yaw, 0) * Vector3.forward : cam.forward;
            GlassTick();
            // Start past yourself, so you're never in your own way.
            float past = Mathf.Max(0.3f, Vector3.Dot(YouAt + Vector3.up * 1.2f - from, dir) + 0.35f);
            from += dir * past;
            float far = rangeOn ? 110 : GunNow >= 0 ? Carries(Arms.Guns[GunNow]) - 10 : 110; aimPoint = from + dir * far;
            // What you're hiding behind never counts as what you're aiming at.
            if (!rangeOn && FightMap.Ray(from, dir, far, out var wall, true, true, MyCoverCar, MyCoverBox))
            {
                // Through a car's window you aim at what's behind it, and the bullet goes there too.
                bool pane = wall.Car != null && wall.Part == FightMap.CarPart.Glass;
                if (pane && MyCoverCar == null && !FightMap.Ray(from, dir, far, out wall, true, true, wall.Car, MyCoverBox)) wall.Distance = far;
                far = wall.Distance; aimPoint = from + dir * far;
            }
            foreach (var f in foes)
            {
                if (!f.Alive || !BodyParts.Of(f.Body).Ray(from, dir, far, out float at, out _)) continue;
                far = at; aimPoint = from + dir * at; lockFoe = f; aimOnFoe = true;
            }
            if (rangeOn && ShopIn != null)
            {
                far = 14;
                for (int i = 0; i < ShopIn.Targets.Count; i++) if (TargetRay(i, from, dir, far, out float at)) { far = at; lockTarget = i; aimOnFoe = true; }
                aimPoint = from + dir * far;
            }
            if (pops.Count > 0 && PopRay(from, dir, far, out float atPop, out var popNow, out _)) { aimPoint = from + dir * atPop; aimOnFoe = !popNow.Host; lockFoe = null; }
            if (!rangeOn) Rig.HoldOn = aimPoint;
            Help(cam, dt);
            if (Shooty && !(inCover && !Aiming)) You.AimYaw = Quaternion.LookRotation(Flat(aimPoint - YouAt) + dir * 1e-3f).eulerAngles.y;

            if (heldGun != null)
            {
                var hold = heldGun.GetComponent<GunHold>();
                hold.Mount(rangeOn || OwnGlass(GunNow) && !BareTop ? 1 : GunGlass);
                hold.Raise = Shooty && rollLeft <= 0 && vaultAt < 0 ? 1 : 0;
                hold.Reload = reloadUntil > 0 ? Mathf.Clamp(1 - (reloadUntil - Time.time) / ReloadOf(GunNow), 0.01f, 1) : 0; float slip = Plating ? Mathf.Clamp(1 - (plateUntil - Time.time) / PlateSeconds, 0.01f, 0.99f) : 0; if (slip > 0) { hold.Reload = slip; magOut = true; }
                var g = YouAt + Vector3.up * GunHeight;
                var to = aimPoint - g;
                hold.Pitch = Shooty ? Mathf.Clamp(-Mathf.Atan2(to.y, Mathf.Max(0.5f, Flat(to).magnitude)) * Mathf.Rad2Deg, -45, 40) : 0;
                if (hold.Reload > 0.2f && !magOut) { magOut = true; DropMagazine(hold); }
                if (hold.Reload == 0) magOut = false;
            }
        }

        bool magOut;

        void DropMagazine(GunHold hold)
        {
            var gun = Arms.Guns[GunNow];
            float floor = FightMap.On ? FightMap.GroundAt(YouAt) : YouAt.y;
            if (gun.Type == Arms.Revolver) { for (int i = 0; i < Mathf.Min(6, gun.Mag); i++) Bullets.Case(hold.Port, hold.transform.right * 0.3f - Vector3.up * 0.4f, false); return; }
            if (gun.Type == Arms.Shotgun && gun.Key != "saiga12") return;
            if (gun.Key == "garand" || gun.Key == "win94" || gun.Key == "mosin") return;
            Bullets.Magazine(hold.Well, hold.transform.rotation, Vector3.down * 0.6f + You.transform.right * -0.3f, floor);
        }

        /// How high the gun is, for where a bullet starts.
        float GunHeight => Mathf.Max(0.45f, (Rig.Eyes ? 1.54f : 1.42f) - crouchNow * 0.52f) + (FightMap.On ? FightMap.GroundAt(YouAt) - YouAt.y : 0);

        /// Where your bullets start. Through your own eyes that's the eye itself, so whatever the crosshair can see, you can hit.
        /// The rifle with its own scope taken off at the bench takes a new one like any other.
        bool BareTop => Arms.Guns[GunNow].Key == "m4a1" && GunKit.Of(Save, GunNow) != GunKit.AsItCame(GunNow);
        Vector3 ShotStart => Rig.Eyes ? Rig.Cam.transform.position + Rig.Cam.transform.forward * 0.2f : YouAt + Vector3.up * GunHeight + LeanOff;

        /// Your own cover lets your bullets out: over the top of something low, or past the end of a wall you're leaning round.
        bool OverCover => inCover && (cover.Low || Mathf.Abs(peek) > 0.2f);
        Car MyCoverCar => OverCover ? cover.Car : null;
        FightMap.Box MyCoverBox => OverCover ? cover.Box : null;

        // ---------- The help ----------

        /// Over somebody the view turns a little slower, and close to them it leans their way, only while you're
        /// aiming or shooting. The nearer the crosshair already is, the more it helps; past a few degrees, nothing.
        void Help(Transform cam, float dt)
        {
            Rig.LookScale = 1;
            int help = AimHelp;
            if (help == 0 || !Shooty || rangeOn && ShopIn == null) return;
            float reach = (help == 1 ? 5.5f : 10) / Mathf.Sqrt(Rig.Zoom), best = reach;
            Vector3 at = Vector3.zero, vel = Vector3.zero;
            void Look(Vector3 p, Foe f, Vector3 v)
            {
                float a = Vector3.Angle(cam.forward, p - cam.position);
                if (a >= best) return;
                if (f != null && FightMap.On && !FightMap.Clear(ShotStart, p)) return;
                best = a; at = p; helpFoe = f; vel = v;
            }
            float range = MyGun(Mathf.Max(0, GunNow)).Range * 1.8f;
            if (rangeOn) { for (int i = 0; i < ShopIn.Targets.Count; i++) if (targetUp[i] > 0.8f && targetLeft[i] > 0) Look(ShopIn.Targets[i].TransformPoint(new Vector3(0, 1.15f, 0)), null, Vector3.zero); }
            else foreach (var f in foes)
            {
                if (!f.Active || Flat(f.Pos - YouAt).sqrMagnitude > range * range) continue;
                var b = BodyParts.Of(f.Body);
                Look(b.Chest, f, Vector3.zero);
                if (Aiming) Look(b.Head, f, Vector3.zero);      // aim high and it helps you high
            }
            foreach (var p in pops) if (p.Want && !p.Host && p.Up > 0.75f) Look(p.Board.TransformPoint(new Vector3(0, 1.22f, 0)), null, Vector3.zero);
            if (best >= reach) return;
            float near = 1 - best / reach;
            Rig.LookScale = Mathf.Lerp(1, help == 1 ? 0.6f : 0.42f, near);
            var want = Quaternion.LookRotation(at - cam.position).eulerAngles; var now = cam.eulerAngles;
            float pull = (help == 1 ? 9f : 34f) * (0.35f + near) * dt / Rig.Zoom;
            float dy = Mathf.DeltaAngle(now.y, want.y), dx = Mathf.DeltaAngle(now.x, want.x), len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 0.05f) return;
            float k = Mathf.Min(1, pull / len);
            Rig.Yaw += dy * k; Rig.ShoulderPitch += dx * k * 0.6f;
        }

        void NextAimHelp()
        {
            AimHelp = (AimHelp + 1) % 3;
            Hud.Say(AimHelp == 0 ? "Aim help off" : AimHelp == 1 ? "Light aim help" : "Strong aim help", Hud.Mint, 1.4f);
        }

        // ---------- Your shots ----------

        /// How far a shot can stray right now, in degrees each way.
        float Spread(Arms.Gun gun)
        {
            float loose = 1 - gun.Accuracy, steady = 1 - AimLevel * 0.03f;
            float s = Aiming ? (0.12f + loose * 1.3f) * gun.Aimed : (1.1f + loose * 4.2f) * gun.Hip;
            if (gun.Type == Arms.SniperRifle && !Aiming) s += 3;
            if (You.Moving && !inCover) s += (Aiming ? 0.55f : 1.3f) * (RoleIs(Pointman) ? 0.4f : 1); if (Aiming && RoleIs(Marksman)) s *= 0.6f;
            if (crouched || inCover) s *= 0.7f;
            if (Scoped) s *= 0.5f;                                 // steadied against the glass
            if (Deployed && Save.armyMedals != null && Save.armyMedals.Contains("Silver Star")) s *= 0.8f;
            return s * steady + bloom;
        }

        static (float up, float side, float grow) Kick(Arms.Gun gun)
        {
            float d = gun.Damage;
            switch (gun.Type)
            {
                case Arms.Pistol: return (0.7f + d * 0.03f, 0.35f, 0.5f + d * 0.012f);
                case Arms.Revolver: return (1.2f + d * 0.035f, 0.5f, 1.1f);
                case Arms.Smg: return (0.28f + d * 0.012f, 0.26f, 0.22f);
                case Arms.Shotgun: return (3.6f, 0.8f, 1.6f);
                case Arms.SniperRifle: return (2.2f + d * 0.016f, 0.6f, 2.4f);
                case Arms.Lmg: return (0.42f + d * 0.006f, 0.45f, 0.3f);
                default: return gun.Auto ? (0.4f + d * 0.009f, 0.32f, 0.34f) : (1.1f + d * 0.012f, 0.35f, 0.9f);
            }
        }

        static float FlashSize(Arms.Gun gun) => gun.Type == Arms.Shotgun || gun.Type == Arms.SniperRifle ? 0.62f : gun.Type == Arms.Lmg || gun.Type == Arms.Rifle ? 0.5f : gun.Type == Arms.Revolver ? 0.46f : 0.34f;

        readonly Dictionary<Foe, (float dmg, Vector3 at, BodyParts.Part part, int side)> struck = new Dictionary<Foe, (float, Vector3, BodyParts.Part, int)>();

        void FireShot(Arms.Gun gun, int g)
        {
            var hold = heldGun != null ? heldGun.GetComponent<GunHold>() : null;
            var start = ShotStart;
            var muzzle = Muzzle(heldGun, start + You.transform.forward * 0.4f);
            var line = aimPoint - start;
            if (Vector3.Dot(Flat(line), Quaternion.Euler(0, Rig.Yaw, 0) * Vector3.forward) < 0.2f) line = Rig.Cam.transform.forward;    // something right against the barrel
            line.Normalize();
            float cone = Spread(gun) * (FirstShot(gun) ? 0.45f : 1);
            lastShotFrom = start; lastShotPower = GorePower(gun);
            int pellets = gun.Type == Arms.Shotgun ? 8 : 1;
            struck.Clear(); popStruck.Clear(); shotPasserby = null;
            Vector3 end = start + line * 60; int target = -1;
            for (int i = 0; i < pellets; i++)
            {
                var d = Stray(line, pellets > 1 ? cone * 0.5f + 2.1f : cone);
                var e = Fly(start, d, gun, gun.Damage * (pellets > 1 ? 1.25f / pellets : 1), null, MyCoverCar, MyCoverBox, i < 3, ref target);
                if (i == 0) end = e;
            }
            bool quiet = Silenced(g); quietShot = quiet;
            if (quiet && !rangeOn && !Deployed) GatherStreet(start, 60);
            Shot(muzzle, end, gun, true);
            if (hold != null)
            {
                hold.Fired(Mathf.Clamp(gun.Damage / 40f, 0.35f, 1.3f));
                if (gun.Type != Arms.Revolver) Bullets.Case(hold.Port, hold.transform.right, gun.Type == Arms.Shotgun);
            }
            shotOwed = false;
            var k = Kick(gun);
            float calm = (crouched || inCover ? gun.Legs ? 0.3f : 0.75f : 1) * (1 - AimLevel * 0.03f) * gun.KickBy / Mathf.Sqrt(Rig.Zoom) * (RoleIs(Gunner) && gun.Type == Arms.Lmg ? 0.5f : RoleIs(Marksman) && Aiming ? 0.7f : 1);
            var climb = Climb(g, gun); Rig.KickBy(k.up * calm * climb.up, climb.side * k.side * calm); Kicked(k.up * calm * climb.up, climb.side * k.side * calm);
            bloom = Mathf.Min(3.2f, bloom + k.grow * calm);

            bool any = struck.Count > 0;
            foreach (var kv in struck)
            {
                if (!foes.Contains(kv.Key)) continue;      // the one before ended the fight
                hitSide = kv.Value.side; yourShot = true;
                HitFoe(kv.Key, kv.Value.dmg * (1 + AimLevel * 0.03f), kv.Value.at, kv.Value.part);
                yourShot = false;
                hitShownAt = Time.unscaledTime; hitKill = !kv.Key.Active; Landed(hitKill, kv.Value.part == BodyParts.Part.Head);
            }
            if (HitPasserby(gun)) { any = true; hitShownAt = Time.unscaledTime; hitKill = true; }
            if (PopsHit()) { any = true; hitShownAt = Time.unscaledTime; hitKill = true; }
            if (any) TrainAim(3);
            if (target >= 0) { HitTarget(target, end); hitShownAt = Time.unscaledTime; hitKill = false; }
            quietShot = false;
            if (Deployed) DeployFired(start, end, any);
        }

        static Vector3 Stray(Vector3 d, float degrees)
        {
            // Mostly near the middle, now and then out at the edge.
            float a = Random.Range(0f, Mathf.PI * 2), r = degrees * Mathf.Sqrt(Random.value) * Mathf.Lerp(0.55f, 1, Random.value);
            var right = Vector3.Cross(Vector3.up, d).normalized; var up = Vector3.Cross(d, right);
            return (d + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * Mathf.Tan(r * Mathf.Deg2Rad)).normalized;
        }

        bool TargetRay(int i, Vector3 p, Vector3 d, float max, out float at)
        {
            at = max;
            if (targetUp[i] < 0.8f || targetLeft[i] <= 0) return false;
            var t = ShopIn.Targets[i]; var n = t.forward; float down = Vector3.Dot(n, d);
            if (Mathf.Abs(down) < 1e-3f) return false;
            float k = Vector3.Dot(t.TransformPoint(new Vector3(0, 0, -0.03f)) - p, n) / down;
            if (k < 0 || k > max) return false;
            var q = t.InverseTransformPoint(p + d * k);
            if (!(Mathf.Abs(q.x) < 0.31f && q.y > 0.75f && q.y < 1.55f) && (new Vector2(q.x, q.y - 1.72f)).sqrMagnitude > 0.17f * 0.17f) return false;
            at = k; return true;
        }

        // ---------- Any bullet ----------

        /// How far a bullet of yours goes before it stops counting. It used to be 120 m for everything.
        static float Carries(Arms.Gun gun) => gun.Type == Arms.SniperRifle ? 420 : gun.Type == Arms.Rifle || gun.Type == Arms.Lmg ? 260 : 120;

        static float Fall(Arms.Gun gun, float d)
        {
            if (gun.Type == Arms.Shotgun) return Mathf.Lerp(1, 0.2f, Mathf.InverseLerp(gun.Range * 0.4f, gun.Range * 2, d));
            return Mathf.Lerp(1, 0.4f, Mathf.InverseLerp(gun.Range, gun.Range * 2.5f, d));
        }

        /// Flies one bullet (or one pellet) until something stops it. By is whoever fired it, null for you. What it
        /// does to you or your crew happens here; what it does to them is added up in struck, so a shotgun blast lands
        /// as one hit.
        Vector3 Fly(Vector3 from, Vector3 d, Arms.Gun gun, float dmg, Foe by, Car skip, FightMap.Box skipBox, bool leaves, ref int target)
        {
            float gone = 0, power = GorePower(gun);
            for (int leg = 0; leg < 4; leg++)
            {
                float far = (by == null ? Carries(gun) : 120) - gone;
                bool solid = false; FightMap.Hit wall = default;
                if (rangeOn) far = 13;
                else if (FightMap.On && FightMap.Ray(from, d, far, out wall, true, true, skip, skipBox)) { solid = true; far = wall.Distance; }
                Foe foe = null; Ally ally = null; bool me = false; var part = BodyParts.Part.Chest;
                Foe held = null; bool door = false, doorPane = false; Vector3 doorN = default;
                if (by == null && !rangeOn)
                {
                    if (CarDoor.All.Count > 0 && CarDoor.Ray(from, d, far, out float atDoor, out doorN, out doorPane)) { door = true; far = atDoor; }
                    if (ShieldRay(from, d, far, out float atShield, out held)) { door = false; far = atShield; }
                }
                if (by == null)
                {
                    foreach (var f in foes)
                    {
                        if (!f.Alive) continue;
                        if (BodyParts.Of(f.Body).Ray(from, d, far, out float at, out var p)) { far = at; foe = f; part = p; }
                        else { float miss = Near(from, d, far, f.Pos + Vector3.up * (f.Floor == 2 ? 0.3f : 1)); Scare(f, miss, power); if (f.Phase != 0 && miss < (RoleIs(Gunner) ? 2 : 1.1f)) f.Pinned = Time.time; }      // that was close: heads down
                    }
                    if (pops.Count > 0 && PopRay(from, d, far, out float atPop, out var pop, out var onHead)) { popStruck.Add((pop, from + d * atPop, onHead)); return from + d * atPop; }
                    if (!rangeOn && PasserbyRay(from, d, far, out float at3, out var who)) { far = at3; foe = null; shotPasserby = who; shotPasserbyAt = from + d * far; shotPasserbyDir = d; return shotPasserbyAt; }
                    if (rangeOn && ShopIn != null) for (int i = 0; i < ShopIn.Targets.Count; i++) if (TargetRay(i, from, d, far, out float at)) { far = at; target = i; }
                }
                else
                {
                    if (!InCar && !dying && BodyParts.Of(You.Look).Ray(from, d, far, out float at, out var p)) { far = at; me = true; part = p; }
                    else if (!InCar && !dying) { float miss = Near(from, d, far, YouAt + Vector3.up); if (miss < 1.3f) { Whizzed(miss, d); suppressedAt = Time.time; } }
                    foreach (var a in allies) if (a.Active && BodyParts.Of(a.Body).Ray(from, d, far, out float at2, out var p2)) { far = at2; ally = a; me = false; part = p2; }
                }
                var end = from + d * far; gone += far;
                float hurts = dmg * Fall(gun, gone);
                if (foe != null)
                {
                    float k = part == BodyParts.Part.Head ? 2.6f : part == BodyParts.Part.Leg ? 0.6f : part == BodyParts.Part.Arm ? 0.55f : 1;
                    struck.TryGetValue(foe, out var had);
                    bool first = had.dmg <= 0 || part == BodyParts.Part.Head && had.part != BodyParts.Part.Head;
                    struck[foe] = (had.dmg + hurts * k, first ? end : had.at, first ? part : had.part, first ? BodyParts.Side : had.side);
                    return end;
                }
                if (held != null) { Bullets.Burst(end, held.Shield.transform.forward, d, Bullets.Kind.Metal, 0.8f); Sfx("impactPlate_light_000", 0.5f); held.Shield.Left -= hurts; if (held.Shield.Left <= 0) { held.Shield.Drop(held.Pos.y); held.Shield = null; held.StaggerUntil = Time.time + 1.2f; } return end; }
                if (door)
                {
                    Bullets.Burst(end, doorN, d, doorPane ? Bullets.Kind.Glass : Bullets.Kind.Metal, power); Sfx(doorPane ? "impactGlass_light_001" : "impactTin_medium_001", 0.4f);
                    float goes = doorPane ? 0.9f : gun.Type == Arms.Rifle || gun.Type == Arms.Lmg || gun.Type == Arms.SniperRifle ? 0.65f : Random.value < 0.25f ? 0.45f : 0; if (goes <= 0) return end;
                    dmg *= goes; power *= goes; from = end + d * 0.12f; continue;
                }
                if (me) { hitPart = part; hitSide = BodyParts.Side; Hurt(hurts * (part == BodyParts.Part.Head ? 1.4f : part == BodyParts.Part.Chest ? 1 : 0.6f), end); return end; }
                if (ally != null) { HurtAlly(ally, hurts, end); return end; }
                if (!solid) return end;
                if (leaves) Land(wall, from, d, power);
                if (wall.Car == null) return end;
                CarShot(wall, dmg, by == null);
                // Glass only cracks. Doors stop most pistol rounds; rifles come through weaker. The engine stops nearly everything.
                float through = wall.Part == FightMap.CarPart.Glass ? 0.9f
                    : wall.Part == FightMap.CarPart.Engine || wall.Part == FightMap.CarPart.Wheel ? (gun.Type == Arms.SniperRifle && Random.value < 0.3f ? 0.35f : 0)
                    : gun.Type == Arms.SniperRifle ? 0.8f : gun.Type == Arms.Rifle || gun.Type == Arms.Lmg ? (Random.value < 0.75f ? 0.6f : 0) : Random.value < 0.18f ? 0.4f : 0;
                if (through <= 0) return end;
                dmg *= through; power *= through; from = end + d * 0.03f; skip = wall.Car;
            }
            return from;
        }

        /// How close a bullet's path comes to a spot.
        static float Near(Vector3 p, Vector3 d, float len, Vector3 q) { float t = Mathf.Clamp(Vector3.Dot(q - p, d), 0, len); return (p + d * t - q).magnitude; }

        float landSoundAt;

        /// What a bullet does to what it hits: dust and chips off a wall, sparks and a hole in a car, cracked glass.
        void Land(FightMap.Hit h, Vector3 from, Vector3 d, float power)
        {
            var kind = h.Car == null ? Bullets.Kind.Stone : h.Part == FightMap.CarPart.Glass ? Bullets.Kind.Glass : h.Part == FightMap.CarPart.Wheel ? Bullets.Kind.Soft : Bullets.Kind.Metal;
            var car = h.Car; bool wheel = h.Part == FightMap.CarPart.Wheel;
            if (Time.time - landSoundAt > 0.05f)
            {
                landSoundAt = Time.time;
                float loud = Mathf.Clamp01(1 - (h.Point - YouAt).magnitude / 32) * 0.5f;
                Sfx(kind == Bullets.Kind.Glass ? "impactGlass_light_001" : kind == Bullets.Kind.Metal ? (Random.value < 0.5f ? "impactPlate_light_000" : "impactTin_medium_001") : "impactGeneric_light_002", loud);
            }
            var at = h.Point; var n = h.Normal;
            bool pane = car == null && !h.Ground && FightMap.Pane(from, d, h.Distance + 0.8f, out at, out n);
            if (!pane) { at = h.Point; n = h.Normal; }
            void Crack()
            {
                Bullets.Burst(at, n, d, Bullets.Kind.Glass, power); Bullets.Mark(at + n * 0.004f, n, Bullets.Kind.Glass, power);
                if ((at - YouAt).sqrMagnitude < 30 * 30) Sfx("impactGlass_light_001", 0.35f);
            }
            bool asked = GunProbe.Ask(from, d, h.Distance, 0.12f, car != null ? 1.3f : 0.45f, look =>
            {
                bool there = look.At(0, 0, out var p, out var up);
                // The post between two windows, or the window itself.
                if (pane && (!there || Vector3.Dot(p - at, d) > -0.005f)) { Crack(); return; }
                if (!there) { if (car == null) Bullets.Burst(at, n, d, kind, power * 0.7f); return; }
                Bullets.Burst(p, up, d, kind, power);
                if (!wheel) Bullets.Mark(p + up * 0.004f, up, kind, power, car);
            });
            // No time to look: what flies off still shows, only the hole is left out.
            if (!asked) { if (pane) Crack(); else Bullets.Burst(at, n, d, kind, power * 0.8f); }
        }

        // ---------- Their shots ----------

        /// One shot from somebody else, at you or one of your crew: a real bullet with their aim on it, so a car
        /// door, a planter or a wall in between stops it.
        void FoeShot(Foe f, Arms.Gun gun, Ally ally, float d)
        {
            if (f.Down || f.Body == null) return;
            float hurts = gun.Damage * (f.Team == 1 ? 0.5f : f.Team == 2 ? 0.3f : 0.45f);
            var hold = f.Held != null ? f.Held.GetComponent<GunHold>() : null;
            var start = f.Pos + Vector3.up * ((FightMap.On ? FightMap.GroundAt(f.Pos) - f.Pos.y : 0) + (f.Floor == 2 ? 0.34f : 1.42f - f.CrouchNow * 0.52f));
            var muzzle = Muzzle(f.Held, start);
            if (ally == null && MuleTakesIt(f, gun, start, muzzle, d)) { if (hold != null) { hold.Fired(0.7f); if (d < 18) Bullets.Case(hold.Port, hold.transform.right, false); } return; }
            var b = BodyParts.Of(ally != null ? ally.Body : You.Look);
            var goal = b.Chest;
            if (FightMap.On && !FightMap.Clear(start, goal) && FightMap.Clear(start, b.Head)) goal = b.Head;
            float err = 1.5f + StyleErr(f) + (1 - gun.Accuracy) * 2.2f - AimLevel * 0.05f + (You.Moving && ally == null ? 0.9f : 0) + (f.Phase == 0 ? 1.4f : 0) + (Time.time - f.Seen < 0.5f ? 1.2f : 0) + (d < 6 ? 1.5f : 0) + (f.ArmHurt >= 0 ? 2.4f : 0) + (f.LegHurt >= 0 ? 0.6f : 0) + f.Fright * 2.4f;
            if ((rollLeft > 0 || Sliding) && ally == null) err += 3; if (ally == null) err += NightMiss(d);
            lastShotFrom = start; lastShotPower = GorePower(gun);
            int pellets = gun.Type == Arms.Shotgun ? 4 : 1, none = -1;
            var end = goal;
            for (int i = 0; i < pellets; i++)
            {
                var e = Fly(start, Stray((goal - start).normalized, err), gun, hurts / pellets, f, f.HasHide ? f.Hide.Car : null, f.HasHide ? f.Hide.Box : null, i == 0, ref none);
                if (i == 0) end = e;
                if (dying || !foes.Contains(f)) break;
            }
            Shot(muzzle, end, gun, false);
            if (hold != null) { hold.Fired(0.7f); if (d < 18 && gun.Type != Arms.Revolver) Bullets.Case(hold.Port, hold.transform.right, gun.Type == Arms.Shotgun); }
        }
    }
}
