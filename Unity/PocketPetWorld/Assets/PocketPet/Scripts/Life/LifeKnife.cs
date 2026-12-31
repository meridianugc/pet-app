using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Up close. Behind somebody who hasn't noticed you the knife button lights up: a hand over the mouth and it's done,
    /// a different way from behind, from round a corner and from over the top of low cover. The choke hold does it
    /// without blood. If they turn round first you're both holding the knife, and whoever pushes harder wins. In the
    /// open you slash, stab and block, and some of them pull a knife of their own.
    public partial class Life
    {
        partial class Foe
        {
            public int Blade = -1;               // the knife they pulled, -1 none
            public float BladeAt, LungeAt, LungeFrom = -9;
            public bool Lunged;
        }

        class Grab
        {
            public Foe F; public KnifeHands.Move Kind; public float T, For, Power = 0.45f, Out;
            public Vector3 MyFrom, MyTo, TheirFrom, TheirTo, Dir; public int Cuts; public bool Done, WasDown;
        }

        Grab grab;
        bool knifeOut, blockHeld, tapWas;
        float swingFrom = -9, swingFor, throwFrom = -9, whistleFrom = -9, bottleReady, whistleReady, pressedAt;
        KnifeHands.Move swing; bool swingDone, backNext;
        Foe takeFoe; KnifeHands.Move takeKind;       // who the knife button is lit for, and how it'd go

        bool HandsBusy => grab != null || dragging != null || dumping != null;
        bool Swinging => Time.time < swingFrom + swingFor;
        bool Blocking => blockHeld && knifeOut && gunOut && !Swinging && !HandsBusy;
        Knives.Knife MyKnife => Save.knife >= 0 ? Knives.All[Save.knife] : null;

        // ---------- Buttons ----------

        void PressKnife()
        {
            if (Speed == 0) SetSpeed(1);
            if (grab != null) { if (grab.Kind == KnifeHands.Move.Struggle) grab.Power += 0.085f; return; }
            if (HandsBusy || rangeOn || Deployed && !OnContract || rollLeft > 0 || vaultAt >= 0 || dying) return;
            if (Save.knife < 0) { Toast("Vic sells knives in the back room."); return; }
            if (takeFoe != null && takeKind != KnifeHands.Move.Choke) { StartGrab(takeFoe, takeKind); return; }
            if (!gunOut) { knifeOut = true; DrawGun(); return; }
            if (!knifeOut) { knifeOut = true; aimHeld = aimOn = false; reloadUntil = 0; Sfx("knife_block_b", 0.18f); lastShotAt = Mathf.Max(lastShotAt, Time.time - 4); }
            else if (Save.gun >= 0) { knifeOut = false; blockHeld = false; PlayClip(Arms.Sound("rack"), 0.4f); }
        }

        void PressChoke()
        {
            if (grab != null || HandsBusy || takeFoe == null || takeKind == KnifeHands.Move.Down || dying) return;
            StartGrab(takeFoe, KnifeHands.Move.Choke);
        }

        /// Fire, with a knife in your hand: a tap slashes one way then the other, holding it down stabs.
        void KnifeTrigger(bool show)
        {
            bool tap = firing && !tapWas; tapWas = firing;
            if (grab != null) { if (tap && grab.Kind == KnifeHands.Move.Struggle) grab.Power += 0.085f; return; }
            if (!show || !gunOut || !knifeOut || HandsBusy || Speed == 0 || rollLeft > 0 || vaultAt >= 0 || dying) return;
            if (tap) pressedAt = Time.time;
            if (Swinging) return;
            if (tap || firing && Time.time - pressedAt < 0.28f && Time.time - swingFrom > 1) { backNext = !backNext; Swing(backNext ? KnifeHands.Move.Slash : KnifeHands.Move.Back); }
            else if (firing) Swing(KnifeHands.Move.Stab);
        }

        void Swing(KnifeHands.Move how)
        {
            swing = how; swingFrom = Time.time; swingFor = MyKnife.Rate; swingDone = false; lastShotAt = Time.time;
            Sfx("knife_swing", 0.42f); Noise(You.transform.position, NoiseKnife);
        }

        /// The blade gets there.
        void SwingLands()
        {
            swingDone = true;
            var k = MyKnife; var me = You.transform.position; var way = Quaternion.Euler(0, You.AimYaw ?? You.transform.eulerAngles.y, 0) * Vector3.forward; bool stab = swing == KnifeHands.Move.Stab;
            Foe best = null; float score = float.MaxValue;
            foreach (var f in foes)
            {
                if (!f.Alive || f.Held_) continue;
                var to = Flat(f.Pos - me); float d = to.magnitude, off = d > 0.1f ? Vector3.Angle(way, to) : 0;
                if (d > k.Reach || off > (stab ? 34 : 58) || d + off / 60 >= score) continue;
                score = d + off / 60; best = f;
            }
            lastShotFrom = me + Vector3.up * (1.3f - crouchNow * 0.5f); lastShotPower = k.Weight; quietShot = true;
            if (best != null)
            {
                bool blind = best.Calm && Vector3.Dot(best.Body.transform.forward, Flat(me - best.Pos).normalized) < 0;
                var parts = BodyParts.Of(best.Body); float roll = Random.value;
                var part = stab || roll < 0.55f ? BodyParts.Part.Chest : BodyParts.Part.Arm; hitSide = swing == KnifeHands.Move.Back ? 1 : 0;
                var at = parts.Chest + (lastShotFrom - parts.Chest).normalized * 0.13f + Random.insideUnitSphere * 0.07f;
                if (part == BodyParts.Part.Arm) { var bone = LimbBone(best.Body, part, hitSide, at); if (bone != null) at = bone.position; }
                HitFoe(best, k.Damage * (stab ? 1.35f : 1) * (blind ? 2.4f : 1), at, part);
                Sfx(stab ? "knife_in" : "knife_cut", 0.7f); Bloody(0.05f);
                BloodMarks.Cast(new Vector3(at.x, You.transform.position.y + 0.02f, at.z), (Quaternion.Euler(0, swing == KnifeHands.Move.Back ? 60 : -60, 0) * way + Vector3.up * 0.1f).normalized, 0.7f);
                hitShownAt = Time.unscaledTime; hitKill = !best.Active; Rig.KickBy(0.3f, Random.Range(-0.4f, 0.4f));
                if (!best.Active) { Witnessed(me, NoiseKnife, true); TrainAim(2); }
            }
            else
            {
                GatherStreet(me, 4); Avatar who = null;
                foreach (var a in street) { var to = Flat(a.transform.position - me); if (to.magnitude < k.Reach && Vector3.Angle(way, to) < 50) { who = a; break; } }
                if (who != null) { Sfx("knife_in", 0.7f); Bloody(0.08f); DropPasserby(who, who.transform.position + Vector3.up * 1.2f, way, k.Weight); }
                else if (FightMap.On && FightMap.Ray(lastShotFrom, way, k.Reach * 0.62f, out var wall, true, true, null, null)) { Bullets.Burst(wall.Point, wall.Normal, way, wall.Car != null ? Bullets.Kind.Metal : Bullets.Kind.Stone, 0.3f); Sfx("knife_block", 0.3f); Noise(me, 6); }
            }
            quietShot = false;
        }

        // ---------- Taking somebody down ----------

        /// Who's in reach without knowing it, and which way it would go from here.
        void FindTakedown()
        {
            takeFoe = null; if (HandsBusy || InTheCell || InCar || rollLeft > 0 || vaultAt >= 0 || rangeOn || Deployed && dying) return;
            var me = You.transform.position; var look = Quaternion.Euler(0, Rig.Yaw, 0) * Vector3.forward; float best = float.MaxValue;
            foreach (var f in foes)
            {
                if (!f.Active || f.Held_ || f.Hp <= 0) continue;
                var to = Flat(f.Pos - me); float d = to.magnitude;
                if (d > 2.6f || d < 0.05f || d >= best || Vector3.Angle(look, to) > 80 && Vector3.Angle(You.transform.forward, to) > 80) continue;
                var kind = KnifeHands.Move.None; bool turned = Vector3.Dot(f.Body.transform.forward, -to / d) > 0.35f;
                if (inCover && f.Calm && Vector3.Dot(to, -cover.Out) > 0.25f && cover.Low && cover.Deep < 0.75f && cover.Top < 1.3f && d < cover.Deep + 1.5f) kind = KnifeHands.Move.Down;
                else if (inCover && f.Calm && !cover.Low && d < 2.2f && Mathf.Min(coverK, cover.Length - coverK) < 1.3f) kind = KnifeHands.Move.Ribs;
                else if (d < 1.7f && !turned && (f.Calm || !f.Saw)) kind = KnifeHands.Move.Cut;
                else if (d < 1.5f && !f.Calm && Time.time - f.NoticedAt < 2.2f && knifeOut) kind = KnifeHands.Move.Struggle;
                if (kind == KnifeHands.Move.None) continue;
                best = d; takeFoe = f; takeKind = kind;
            }
        }

        void StartGrab(Foe f, KnifeHands.Move kind)
        {
            if (Leaping) return;
            var me = You.transform.position; var to = Flat(f.Pos - me).normalized;
            bool behind = kind == KnifeHands.Move.Cut || kind == KnifeHands.Move.Choke && !inCover;
            var dir = behind && Vector3.Dot(f.Body.transform.forward, to) > 0.2f ? Flat(f.Body.transform.forward).normalized : to;
            grab = new Grab { F = f, Kind = kind, Dir = dir, MyFrom = me, TheirFrom = f.Pos, WasDown = crouched || inCover };
            grab.For = kind == KnifeHands.Move.Choke ? 3.4f : kind == KnifeHands.Move.Struggle ? 99 : kind == KnifeHands.Move.Cut ? 2.0f : 1.8f;
            if (behind) { grab.TheirTo = f.Pos; grab.MyTo = f.Pos - dir * 0.34f; }
            else if (kind == KnifeHands.Move.Down) { grab.MyTo = me; grab.TheirTo = me + dir * Mathf.Clamp(Flat(f.Pos - me).magnitude, 0.55f, cover.Deep + 0.62f); }
            else if (kind == KnifeHands.Move.Struggle) { grab.TheirTo = f.Pos; grab.MyTo = f.Pos - dir * 0.62f; }
            else { grab.MyTo = me; grab.TheirTo = me + dir * 0.36f; }
            grab.MyTo.y = me.y; grab.TheirTo.y = f.Pos.y;
            f.Held_ = true; f.AlertAt = -1; f.HasHide = f.Rush = false; f.Phase = 0;
            aimHeld = aimOn = false; firing = false; blockHeld = false; reloadUntil = 0;
            if (kind != KnifeHands.Move.Down) LeaveCover();
            crouched = false; You.ResetAll(); lastShotAt = Time.time;
            GunPose.On(f.Body).Strafe = false; f.Body.Play("idle", false, true); f.Body.SetRate(1);
            Sfx("impactSoft_medium_00" + Random.Range(0, 2), 0.3f); Noise(me, NoiseKnife);
        }

        /// Moves both of you while you've got hold of them. Called in place of walking.
        void GrabMove(float dt)
        {
            if (grab == null) return;
            var g = grab; var f = g.F;
            if (f.Body == null || f.Down || !foes.Contains(f)) { LetGoOf(); return; }
            g.T += dt / g.For; float now = Time.time, k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(g.T * g.For / 0.32f));
            lastShotAt = now;
            You.transform.position = Vector3.Lerp(g.MyFrom, g.MyTo, k); f.Body.transform.position = Vector3.Lerp(g.TheirFrom, g.TheirTo, k);
            var facing = Quaternion.LookRotation(g.Dir); var theirs = g.Kind == KnifeHands.Move.Struggle ? Quaternion.LookRotation(-g.Dir) : facing;
            You.transform.rotation = Quaternion.Slerp(You.transform.rotation, facing, dt * 16); f.Body.transform.rotation = Quaternion.Slerp(f.Body.transform.rotation, theirs, dt * 16);
            You.Look.Play("idle", false, true); f.Body.Play("idle", false, true);
            if (f.Held != null && f.Held.TryGetComponent<GunHold>(out var hold)) hold.Raise = 0;

            var mine = KnifeHands.On(You.Look); mine.On_ = f.Body; mine.Now = g.Kind; mine.T = Mathf.Clamp01(g.T); mine.Push = g.Power;
            var pose = WoundPose.On(f.Body); var low = GunPose.On(f.Body); pose.Speed = 5;
            bool blade = g.Kind == KnifeHands.Move.Cut || g.Kind == KnifeHands.Move.Ribs || g.Kind == KnifeHands.Move.Down;
            var hand = g.Kind == KnifeHands.Move.Choke || g.Kind == KnifeHands.Move.Struggle ? mine.RightWrist : LeftHand(You.Look);

            if (g.Kind == KnifeHands.Move.Struggle)
            {
                // It pushes back all the time. Tap faster than they push.
                g.Power -= dt * (0.24f + 0.04f * Mathf.Sin(now * 5)); pose.Arms = WoundPose.Hands.Grab; pose.GrabOn = hand; pose.Arch = Mathf.Clamp01(g.Power * 0.8f); if (f.Held != null && f.Held.activeSelf) f.Held.SetActive(false);      // tucked away: both hands are busy
                if (g.Power >= 1) { Stick(f, BodyParts.Of(f.Body).Chest, g.Dir, 0.3f); Finish(f, true); }
                else if (g.Power <= 0)
                {
                    // They shove you off and cut you doing it.
                    WoundPose.Off(f.Body); lastShotFrom = f.Pos + Vector3.up * 1.3f; lastShotPower = 0.6f; hitPart = BodyParts.Part.Arm; hitSide = 1;
                    f.NextShot = now + 1; f.StaggerUntil = now + 0.5f; f.StaggerDir = g.Dir; f.NoticedAt = -9; f.Held_ = false; if (f.Held != null) f.Held.SetActive(true); EndGrab(); Sfx("knife_cut", 0.7f); Hurt(20, BodyParts.Of(You.Look).Chest);
                }
                return;
            }
            // Whatever they were holding falls the moment you have them.
            if (g.T > 0.07f && f.Held != null) { DropGun(f.Held, f.Pos); f.Held = null; }
            pose.Arms = g.T > 0.1f ? WoundPose.Hands.Grab : WoundPose.Hands.Free; pose.GrabOn = hand;
            if (g.Kind == KnifeHands.Move.Choke)
            {
                // Fighting it, then slower, then not at all.
                float going = Mathf.InverseLerp(0.45f, 0.86f, g.T);
                pose.Arch = Mathf.Min(1, g.T * 6) * (1 - going * 0.4f); pose.Limp = 0; pose.Droop = going; low.Crouch = going * 0.55f + 0.05f * Mathf.Sin(now * 14) * (1 - going);
                if (going > 0.7f) pose.Arms = WoundPose.Hands.Free;
                if (g.Cuts == 0 && g.T > 0.09f) { g.Cuts = 1; Sfx(f.Body.Female ? "muffle_f" : "muffle_m", 0.55f); }
                if (g.Cuts == 1 && g.T > 0.4f) { g.Cuts = 2; Sfx(f.Body.Female ? "muffle_f" : "muffle_m", 0.3f); }
                if (g.T >= 0.93f) Finish(f, false);
                return;
            }
            pose.Arch = Mathf.Clamp01(g.T * 5);
            if (g.Cuts == 0 && g.T > 0.12f) { g.Cuts = 1; Sfx(f.Body.Female ? "muffle_f" : "muffle_m", 0.5f); }
            var part = BodyParts.Of(f.Body); var way = f.Body.transform.forward; var side = f.Body.transform.right; var neck = part.Head - Vector3.up * 0.155f + way * 0.075f;
            float first = g.Kind == KnifeHands.Move.Cut ? 0.47f : g.Kind == KnifeHands.Move.Ribs ? 0.4f : 0.43f, second = g.Kind == KnifeHands.Move.Ribs ? 0.61f : 0.62f;
            if (g.Cuts == 1 && g.T >= first)
            {
                g.Cuts = 2;
                if (g.Kind == KnifeHands.Move.Cut) { Stick(f, neck, (way + side * 0.5f).normalized, 0.9f, true); BloodMarks.Cast(new Vector3(neck.x, f.Pos.y + 0.02f, neck.z), (way * 0.8f + side * 0.6f).normalized, 1); }
                else if (g.Kind == KnifeHands.Move.Ribs) Stick(f, f.Pos + Vector3.up * 1.12f + side * 0.15f, side, 0.6f);
                else Stick(f, neck - way * 0.1f + side * 0.07f, (Vector3.up * 0.6f + way + side * 0.4f).normalized, 0.8f);
            }
            if (g.Cuts == 2 && g.T >= second)
            {
                g.Cuts = 3;
                if (g.Kind == KnifeHands.Move.Ribs) Stick(f, f.Pos + Vector3.up * 1.05f + side * 0.15f, side, 0.6f); else Gore.Hit(neck, (way + Vector3.down * 0.3f).normalized, f.Pos.y, 0.7f);
            }
            float sink = Mathf.InverseLerp(first + 0.08f, 0.86f, g.T); low.Crouch = sink * 0.7f; pose.Droop = sink * 0.8f; if (g.T > first + 0.2f) pose.Arms = WoundPose.Hands.Free;
            if (g.T >= (g.Kind == KnifeHands.Move.Cut ? 0.8f : 0.84f)) Finish(f, true);
        }

        /// Steel going in.
        void Stick(Foe f, Vector3 at, Vector3 spray, float much, bool slice = false)
        {
            Gore.Hit(at, spray, f.Pos.y, much); Gore.Wound(f.Body, at); Sfx(slice ? "knife_cut" : "knife_in", 0.75f); Bloody(0.16f);
        }

        /// They go down in your arms, without a sound to speak of.
        void Finish(Foe f, bool blood)
        {
            var dir = f.Body.transform.forward;
            f.HitAt = f.Pos + Vector3.up * 1.2f; f.HitDir = dir; f.HitPower = 0.3f; f.HitPart = BodyParts.Part.Chest; f.Hp = 0;
            f.Down = f.Fell = true; f.DownAt = Time.time; f.Last = Ending.None; f.Out = !blood;
            if (f.Held != null) { Destroy(f.Held, 0.02f); f.Held = null; }
            f.Helmet = null; Gore.Ragdoll(f.Body, f.HitAt, dir, 0.2f, blood ? 0.2f : 0.05f);
            if (!f.Body.Limp) f.Body.Play("death", true);
            if (blood) Gore.Pool(f.Body, 0.95f);
            Gore.Corpse(f.Body); Beaten(f); f.Held_ = false;
            Sfx("impactGeneric_light_000", 0.25f); Noise(f.Pos, 3);
            var at = f.Pos; EndGrab(); TrainAim(4);
            Witnessed(at, 0, true);
        }

        void EndGrab()
        {
            if (grab == null) return;
            crouched = grab.WasDown; grab = null; takeFoe = null;
            var mine = KnifeHands.On(You.Look); mine.Now = KnifeHands.Move.None; mine.On_ = null;
        }

        /// Everything out of your hands, for getting knocked out, arrested or picked up by the story.
        void LetGoOf()
        {
            if (grab != null) { var f = grab.F; if (f != null) { f.Held_ = false; if (f.Held != null) f.Held.SetActive(true); if (f.Body != null && !f.Down) { WoundPose.Off(f.Body); GunPose.On(f.Body).Crouch = 0; } } }
            EndGrab(); DropBody(); blockHeld = false;
        }

        // ---------- Every frame ----------

        void KnifeTick(float dt, bool show)
        {
            if (You.Look == null) return;
            if (Save.knife >= 0 && !Save.knives.Contains(Save.knife)) Save.knife = Save.knives.Count > 0 ? Save.knives[0] : -1;
            if (Save.knife < 0 && Save.knives.Count > 0) Save.knife = Save.knives[0];
            if (Save.knife < 0) knifeOut = false;
            if (grab != null && (InCar || dying)) LetGoOf();
            FindTakedown(); if (!show || !gunOut && !crouched) takeFoe = null;
            var mine = KnifeHands.On(You.Look); float now = Time.time;
            bool useful = grab != null && grab.Kind != KnifeHands.Move.Choke || grab == null && !HandsBusy && gunOut && knifeOut && show && rollLeft <= 0;
            mine.Hold(useful ? Save.knife : -1);
            mine.Ready = useful && grab == null && (Shooty || InFight || Sneaking || crouched);
            if (grab != null) return;                         // GrabMove has the arms
            if (Swinging)
            {
                mine.Now = swing; mine.T = (now - swingFrom) / swingFor;
                if (!swingDone && mine.T >= 0.45f) SwingLands();
            }
            else if (now < throwFrom + 0.7f) { mine.Now = KnifeHands.Move.Throw; mine.T = (now - throwFrom) / 0.7f; }
            else if (now < whistleFrom + 1.25f) { mine.Now = KnifeHands.Move.Whistle; mine.T = (now - whistleFrom) / 1.25f; }
            else if (dragging != null) { mine.Now = KnifeHands.Move.Drag; mine.T = 1; mine.On_ = dragging; }
            else if (Blocking) { mine.Now = KnifeHands.Move.Block; mine.T = 1; }
            else { mine.Now = KnifeHands.Move.None; mine.On_ = null; }
            ThrowTick();
        }

        // ---------- Their knives ----------

        /// One of them, close enough to use a knife. True when this took care of them for this frame.
        bool KnifeFoe(Foe f, Vector3 me, float d, float dt)
        {
            float now = Time.time;
            if (f.ArmHurt >= 0 || f.LegHurt >= 0 || InCar || dying || grab != null && f.Blade < 0) return f.Blade >= 0 && Sheathe(f);
            if (f.Blade < 0)
            {
                if (d > 2.5f || now < f.BladeAt || f.Held == null) return false;
                f.BladeAt = now + 2.2f;
                if (Random.value > (knifeOut ? 0.6f : 0.28f) || !Clear(f.Pos, me)) return false;
                f.Blade = Random.Range(0, 2); f.Held.SetActive(false); f.LungeAt = now + 0.8f; f.HasHide = f.Rush = false; f.Phase = 0;
                var arm = KnifeHands.On(f.Body); arm.Hold(f.Blade); arm.Ready = true; Sfx("knife_block_b", 0.15f);
                return true;
            }
            if (d > 6 || !Clear(f.Pos, me)) return Sheathe(f);
            f.Engaged = now; f.Saw = true;
            var hands = KnifeHands.On(f.Body); var to = Flat(me - f.Pos); var move = Vector3.zero; float speed = 0; bool may = false;
            const float Lunge = 0.8f;
            if (now < f.LungeFrom + Lunge)
            {
                float t = (now - f.LungeFrom) / Lunge; hands.Now = KnifeHands.Move.Stab; hands.T = t;
                if (t > 0.2f && t < 0.48f && d > 0.95f) { move = to.normalized; speed = 2.4f; }
                if (!f.Lunged && t >= 0.47f)
                {
                    f.Lunged = true;
                    if (d < 1.65f && rollLeft <= 0)
                    {
                        lastShotFrom = f.Pos + Vector3.up * 1.25f; lastShotPower = 0.6f;
                        if (Blocking && Vector3.Angle(You.transform.forward, -to) < 70)
                        {
                            Sfx("knife_block", 0.8f); Bullets.Burst(You.transform.position + Vector3.up * 1.35f + You.transform.forward * 0.4f, -to.normalized, to.normalized, Bullets.Kind.Metal, 0.35f);
                            f.StaggerUntil = now + 1.0f; f.StaggerDir = -to.normalized; f.LungeAt = now + 1.8f; WoundPose.On(f.Body).Jolt(-to.normalized, 0.8f); Rig.KickBy(0.6f, 0); Noise(f.Pos, 8);
                        }
                        else { hitPart = Random.value < 0.4f ? BodyParts.Part.Arm : BodyParts.Part.Chest; hitSide = Random.Range(0, 2); Sfx("knife_in", 0.7f); Hurt(17, BodyParts.Of(You.Look).Chest + (lastShotFrom - BodyParts.Of(You.Look).Chest).normalized * 0.12f); if (dying) return true; }
                    }
                }
            }
            else
            {
                hands.Now = KnifeHands.Move.None;
                if (d > 1.45f) { move = to.normalized; speed = d > 2.6f ? 3.4f : 1.9f; }
                else if (now > f.LungeAt && now > f.StaggerUntil) { f.LungeFrom = now; f.Lunged = false; f.LungeAt = now + Random.Range(1.6f, 2.6f); Sfx("knife_swing", 0.3f); }
                else { if (now > f.StrafeFlip) { f.Strafe = -f.Strafe; f.StrafeFlip = now + Random.Range(0.8f, 1.8f); } move = Vector3.Cross(Vector3.up, to.normalized) * f.Strafe; speed = 1.1f; }
            }
            WoundTick(f, dt, ref speed, ref may);
            if (speed > 0) Step(f, move, speed, dt, false);
            if (to.sqrMagnitude > 0.01f) f.Body.transform.rotation = Quaternion.Slerp(f.Body.transform.rotation, Quaternion.LookRotation(to), dt * 9);
            f.Body.Play(speed > 2.5f ? "run" : speed > 0 ? "walk" : "idle", false, true);
            var pose = GunPose.On(f.Body); pose.Strafe = true; f.CrouchNow = Mathf.MoveTowards(f.CrouchNow, 0.16f, dt); pose.Crouch = f.CrouchNow;
            return true;
        }

        /// Back to the gun.
        bool Sheathe(Foe f)
        {
            f.Blade = -1; f.BladeAt = Time.time + 3; f.LungeFrom = -9;
            if (f.Body.TryGetComponent<KnifeHands>(out var h)) { h.Hold(-1); h.Now = KnifeHands.Move.None; h.Ready = false; }
            if (f.Held != null) f.Held.SetActive(true);
            f.NextShot = Time.time + 0.7f;
            return false;
        }

        /// Whatever they had in their hands besides the gun, when they go down.
        static void DropBlade(Foe f)
        {
            if (f.Body == null || !f.Body.TryGetComponent<KnifeHands>(out var h)) return;
            h.Now = KnifeHands.Move.None; h.Ready = false; h.Drop(); f.Blade = -1;
        }

        // ---------- Buying one ----------

        void OpenKnives()
        {
            Hud.OpenModal("Vic's knives", new Vector2(1320, 720), out var body);
            var area = Ui.Rect("Area", body); Ui.Stretch(area, 0, 0, 72, 0);
            for (int i = 0; i < Knives.All.Length; i++)
            {
                int k = i; var it = Knives.All[i]; var card = ShopCard(area, i, 4, "#5A3A34", "Knife", it.Name, out float w);
                var back = Ui.Panel("Shelf", card, Shapes.Hex("#E6E7EA"), false, 2f); Ui.Place(back.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -78), new Vector2(w - 20, 112));
                Hud.Art(back.transform, GunArt.Icon(it.Key), Vector2.zero, 210);
                Stat(card, w, 0, "Damage", it.Damage / 60f); Stat(card, w, 1, "Speed", 0.3f / it.Rate); Stat(card, w, 2, "Reach", it.Reach / 2);
                var say = Ui.Label("Blurb", card, it.Blurb, 18, Hud.Muted, false, TextAnchor.UpperLeft); Hud.Fit(say, 13);
                Ui.Place(say.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -338), new Vector2(w - 36, 70));
                if (Save.knives.Contains(k)) CardButton(card, w, Save.knife == k ? "On your belt" : "Carry this one", Save.knife != k, () => { Save.knife = k; Sfx("knife_block_b", 0.3f); OpenKnives(); });
                else CardButton(card, w, "Buy · $" + it.Price, Save.money + Save.dirty >= it.Price, () => { PayMixed(it.Price); Save.knives.Add(k); Save.knife = k; Sfx("jingle_money", 0.5f); OpenKnives(); });
            }
            var guns = Hud.Pill(body, "‹  Guns", new Color(1, 1, 1, 0.14f), Color.white, 21, OpenVicArms); Ui.Place((RectTransform)guns.transform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(200, 56));
        }
    }
}
