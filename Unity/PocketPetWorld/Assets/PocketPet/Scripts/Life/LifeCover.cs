using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Getting out of the way: crouching, putting your back to a car or a wall and sliding along it, leaning out to
    /// aim, coming up over the top to shoot, climbing over low things and diving between them.
    public partial class Life
    {
        bool crouched, inCover, coverNear, canVault;
        float crouchNow, crouchWant, crouchV, coverV, endFor, peekWant, seeOver, seeClock, coverK, coverTurn = 1, leaveFor, vaultFor, peek, coverClock;
        FightMap.Face cover;
        Vector3 carWas; Quaternion carTurned;
        readonly List<FightMap.Face> faces = new List<FightMap.Face>();

        float rollLeft, vaultAt = -1;
        Vector3 rollDir, vaultFrom, vaultTo; float vaultHigh, vaultTime = 0.7f;
        const float RollTime = 0.72f, RollFar = 3.7f, StandOver = 1.42f;

        bool Peeking => inCover && Aiming;

        void PressCrouch()
        {
            if (!gunOut || Leaping || vaultAt >= 0 || rollLeft > 0 || HandsBusy) return;
            if (CanSlide) { Slide(); return; }
            if (Sliding) return;
            if (WantsRoll) { Roll(); return; }
            if (inCover) { LeaveCover(); crouched = true; return; }
            crouched = !crouched;
        }

        /// Running, or pushing away from your cover, turns the crouch button into a dive. Walking, it just gets you down.
        bool WantsRoll => Hud.Stick != null && Hud.Stick.Value.magnitude > 0.7f && !Aiming && (You.Run || inCover);

        /// Still on the way up from behind something: the shot waits until you can see over it.
        bool ComingUp => (crouched || inCover) && crouchNow > crouchWant + 0.12f || inCover && Mathf.Abs(peek - peekWant) > 0.12f;

        /// Crouched behind something low without taking cover: how far down you can stay and still see over it.
        float SeeOver(float down)
        {
            var dir = Quaternion.Euler(0, Rig.Yaw, 0) * Vector3.forward; var p = You.transform.position; p.y = FightMap.Ground;
            for (float c = down; ; c = Mathf.Max(0, c - 0.19f))
            {
                float high = Rig.Eyes ? 1.5f - 0.5f * c : 1.28f - 0.52f * c;
                // A car's windows are as good as nothing there.
                if (!FightMap.Ray(p + Vector3.up * high, dir, 1.8f, out var h, true, false, null, null) || h.Car != null && h.Part == FightMap.CarPart.Glass) return c;
                if (c <= 0) return down;        // too tall to look over
            }
        }

        void Roll()
        {
            var v = Hud.Stick.Value;
            Roll(Quaternion.Euler(0, Rig.Yaw, 0) * new Vector3(v.x, 0, v.y));
        }

        void Roll(Vector3 dir)
        {
            dir.y = 0;
            if (dir.sqrMagnitude < 0.01f || rollLeft > 0 || vaultAt >= 0) return;
            if (inCover && Vector3.Dot(dir.normalized, cover.Out) < -0.3f) return;       // straight into the wall
            LeaveCover();
            rollDir = dir.normalized; rollLeft = RollTime;
            aimHeld = aimOn = false;
            You.Look.Play("roll", true); You.Look.SetRate(1.05f);
            Sfx("footstep_grass_00" + Random.Range(0, 5), 0.5f);
        }

        // ---------- Into and out of cover ----------

        void PressCover()
        {
            if (!gunOut || Leaping || rollLeft > 0 || vaultAt >= 0 || HandsBusy) return;
            if (inCover) { if (canVault) ClimbOver(); else LeaveCover(); return; }
            if (BestFace(2.8f, out var f, out float k)) TakeCover(f, k);
        }

        bool BestFace(float reach, out FightMap.Face best, out float at)
        {
            best = default; at = 0;
            if (!FightMap.On) return false;
            var me = Flat(You.transform.position); var look = Quaternion.Euler(0, Rig.Yaw, 0) * Vector3.forward;
            FightMap.Faces(me, reach + 0.5f, faces);
            float score = float.MaxValue; bool any = false;
            foreach (var f in faces)
            {
                if (Vector3.Dot(me - f.A, f.Out) < -0.35f) continue;                     // you're on the other side of it
                float k = Mathf.Clamp(Vector3.Dot(me - f.A, f.Along), 0.3f, Mathf.Max(0.3f, f.Length - 0.3f));
                var spot = f.Spot(k); float d = (spot - me).magnitude;
                if (d > reach) continue;
                float s = d + Vector3.Angle(look, -f.Out) / 60;
                if (s >= score || FightMap.Blocked(spot, 0.12f)) continue;
                score = s; best = f; at = k; any = true;
            }
            return any;
        }

        void TakeCover(FightMap.Face f, float k)
        {
            You.ResetAll();
            cover = f; coverK = k; inCover = true; crouched = false; peek = peekWant = coverV = endFor = 0; leaveFor = vaultFor = 0; canVault = false;
            coverTurn = Vector3.Dot(Quaternion.Euler(0, Rig.Yaw, 0) * Vector3.forward, f.Along) >= 0 ? 1 : -1;
            if (f.Car != null) { carWas = f.Car.transform.position; carTurned = f.Car.transform.rotation; }
            Sfx("impactSoft_medium_00" + Random.Range(0, 2), 0.35f);
        }

        void LeaveCover() { if (!inCover) return; inCover = false; canVault = false; peek = peekWant = 0; Rig.Side = 1; }

        void ClimbOver()
        {
            var p = Flat(You.transform.position); float y = You.transform.position.y;
            vaultFrom = You.transform.position; vaultTo = p - cover.Out * (cover.Deep + 0.95f); vaultTo.y = y; vaultHigh = cover.Top; vaultTime = 0.55f + cover.Deep * 0.15f;
            LeaveCover();
            vaultAt = 0; crouched = true;
            You.Look.Play("jump", true); You.Look.SetRate(0.85f / vaultTime);
            Sfx("impactGeneric_light_000", 0.4f);
        }

        bool CanLand => cover.Low && cover.Deep < 2.4f && StandOk(Flat(You.transform.position) - cover.Out * (cover.Deep + 0.95f));
        bool StandOk(Vector3 q) { q.y = You.transform.position.y; return WalkableHere(q) && !FightMap.InCar(q, 0.2f); }

        // ---------- Every frame ----------

        void StanceTick(float dt, bool on)
        {
            if (You.Mover == null) You.Mover = CoverMove;
            LookRoundTick(Hud.Walking && !InCar && !Hud.Busy && !dying && (on || You.Run && You.Moving));
            if (vaultAt < 0 && !Leaping && !OnLadder && You.Look != null) GunPose.On(You.Look).Climb = -1;
            if (!on || !FightMap.On) LeaveCover();
            if (!on && !CanSneak) crouched = false;
            if (rollLeft <= 0 && vaultAt < 0 && You.Run && You.Moving && !inCover && !Aiming) crouched = false;       // you can't sprint crouched
            if (inCover)
            {
                bool gone = cover.Car != null && (!cover.Car.isActiveAndEnabled || (cover.Car.transform.position - carWas).sqrMagnitude > 0.04f || Quaternion.Angle(cover.Car.transform.rotation, carTurned) > 4);
                if (gone || (Flat(You.transform.position) - cover.Spot(coverK)).sqrMagnitude > 9) LeaveCover();
            }
            // How far down you are: all the way behind something low, just high enough to shoot over it when you aim.
<<<<<<< HEAD
            float want = rollLeft > 0 || vaultAt >= 0 || grab != null ? 0 : dragging != null ? 0.4f : inCover && cover.Low ? (Peeking ? Mathf.Clamp((StandOver - cover.Top - 0.16f) / 0.52f, 0, 0.9f) : 1.12f) : crouched ? 0.95f : 0;
            if (crouched && !inCover && on && Aiming && want > 0.9f && FightMap.On)
            {
                if ((seeClock -= dt) <= 0) { seeClock = 0.1f; seeOver = SeeOver(want); }
                want = Mathf.Min(want, seeOver);
            }
            else { seeClock = 0; seeOver = want; }
            crouchWant = want;
            if (dt > 0) crouchNow = Mathf.SmoothDamp(crouchNow, want, ref crouchV, 0.075f, 9, dt);
            if (Mathf.Abs(crouchNow - want) < 0.004f) { crouchNow = want; crouchV = 0; }
            Rig.Down = crouchNow * 0.44f;
            if (You.Look != null) GunPose.On(You.Look).Crouch = crouchNow;
=======
            float want = Sliding ? 1.18f : rollLeft > 0 || vaultAt >= 0 || grab != null ? 0 : dragging != null ? 0.4f : inCover && cover.Low ? (Peeking ? Mathf.Clamp((StandOver - cover.Top - 0.16f) / 0.52f, 0, 0.9f) : 1.12f) : crouched ? 0.95f : 0;
            crouchNow = Mathf.MoveTowards(crouchNow, want, dt * (Sliding || Time.time < slideAgain ? 8 : 4.6f));
            if (You.Look != null) { var pose = GunPose.On(You.Look); pose.Crouch = crouchNow; pose.Slide = Mathf.MoveTowards(pose.Slide, Sliding ? 1 : 0, dt * 8); }
>>>>>>> ca3576a00fc167d633a84e5c26d18aed80ac3cc7
            if (!on) { Rig.Drop = crouchNow * 0.5f; return; }
            Rig.Drop = vaultAt >= 0 ? -0.55f * Mathf.Max(0, GunPose.On(You.Look).Climb) : inCover && !Peeking ? (cover.Low ? 0.12f : 0) : crouchNow * 0.5f;

            coverClock -= dt;
            if (coverClock <= 0)
            {
                coverClock = 0.2f;
                coverNear = inCover || BestFace(2.8f, out _, out _);
                canVault = inCover && !Aiming && CanLand;
            }
        }

        /// Moves you while you're diving, climbing or in cover. False: walk as usual.
        bool CoverMove(Vector3 drive, bool run, float dt)
        {
            var t = You.transform;
            if (grab != null) { GrabMove(dt); return true; }
            if (SlideMove(dt)) return true;
            if (FistMove(drive, dt)) return true;
            if (dumping != null) return true;
            if (rollLeft > 0)
            {
                rollLeft -= dt;
                float k = 1 - Mathf.Clamp01(rollLeft / RollTime);
                t.position += You.Slide(rollDir * (RollFar / RollTime) * 1.35f * Mathf.Clamp01(1.5f - k) * dt);
                t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(rollDir), dt * 18);
                if (rollLeft <= 0)
                {
                    You.Look.Play("idle");
                    // Come up behind something if there's something right there.
                    if (gunOut && BestFace(1.2f, out var f, out float at)) TakeCover(f, at); else crouched = true;
                }
                return true;
            }
            if (vaultAt >= 0)
            {
                vaultAt += dt / vaultTime;
                float k = Mathf.Clamp01(vaultAt), s = Mathf.SmoothStep(0, 1, k);
                t.position = Vector3.Lerp(vaultFrom, vaultTo, s);
                t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(Flat(vaultTo - vaultFrom)), dt * 14);
                GunPose.On(You.Look).Climb = (vaultHigh + 0.04f) * Mathf.Clamp01(5.5f * k * (1 - k));
                if (k >= 1)
                {
                    vaultAt = -1; GunPose.On(You.Look).Climb = -1;
                    if (You.Look.Body != null) You.Look.Body.localPosition = Vector3.zero;
                    You.Look.Play("idle");
                    Sfx("footstep_concrete_00" + Random.Range(0, 5), 0.6f);
                }
                return true;
            }
            if (!inCover) return false;

            float along = Vector3.Dot(drive, cover.Along), away = Vector3.Dot(drive, cover.Out), len = cover.Length;
            // Pull away to leave. Push into something low to go over it.
            leaveFor = away > 0.5f && away > Mathf.Abs(along) ? leaveFor + dt : 0;
            if (leaveFor > 0.16f) { bool low = cover.Low; LeaveCover(); crouched = low; return false; }       // you come out as low as you were
            vaultFor = canVault && away < -0.75f && Mathf.Abs(along) < 0.45f ? vaultFor + dt : 0;
            if (vaultFor > 0.4f) { ClimbOver(); return true; }

            float speed = Mathf.Abs(along) > 0.15f ? along * (cover.Low ? 2.5f : 2.2f) * (Aiming ? 0.65f : run ? 1.3f : 1) : 0;
            coverV = Mathf.Lerp(coverV, speed, 1 - Mathf.Exp(-dt * 14)); if (speed == 0 && Mathf.Abs(coverV) < 0.05f) coverV = 0;
            float was = coverK;
            float next = Mathf.Clamp(coverK + coverV * dt, 0.28f, Mathf.Max(0.28f, len - 0.28f));
            // Keep pushing at the end and you carry on past it, still down.
            endFor = !Aiming && Mathf.Abs(along) > 0.6f && (along > 0 ? coverK > len - 0.3f : coverK < 0.3f) ? endFor + dt : 0;
            if (endFor > 0.3f) { bool low = cover.Low; LeaveCover(); crouched = low; return false; }
            if (!FightMap.Blocked(cover.Spot(next), 0.1f)) coverK = next;
            if (Mathf.Abs(speed) > 0.1f && !Aiming) coverTurn = Mathf.Sign(speed);

            // Leaning out: past the nearer end of something tall.
            float lean = 0;
            var look = Quaternion.Euler(0, Rig.Yaw, 0) * Vector3.forward;
            bool shoot = Aiming || firing;
            if (shoot && !cover.Low && Vector3.Dot(look, cover.Out) < 0.35f)
            {
                float toA = coverK, toB = len - coverK;
                bool a = toA < toB || toA < 1.3f && Vector3.Dot(look, cover.Along) < -0.2f && toA < 1.3f;
                if ((a ? toA : toB) < 1.3f && !FightMap.Blocked(cover.Spot(a ? -0.38f : len + 0.38f), 0.08f)) lean = a ? -0.38f - coverK : len + 0.38f - coverK;
            }
            peekWant = lean; peek = Mathf.MoveTowards(peek, lean, dt * 4.5f);
            // The view goes over the shoulder that's out in the open.
            float side = lean == 0 ? 0 : Mathf.Sign(lean) * Mathf.Sign(Vector3.Dot(cover.Along, Vector3.Cross(Vector3.up, look)));
            Rig.Side = side != 0 ? side : cover.Low ? 1 : Mathf.Sign(Vector3.Dot(cover.Along * coverTurn, Vector3.Cross(Vector3.up, look)) + 1e-4f);

            var spot = cover.Spot(coverK + peek); spot.y = t.position.y;
            t.position = Vector3.MoveTowards(t.position, spot, dt * 4.5f);
            bool sliding = Mathf.Abs(coverK - was) > 1e-4f || (Flat(t.position) - Flat(spot)).sqrMagnitude > 0.01f;
            // Back against it, looking the way you last moved; turned to the target when you lean out.
            var face = Peeking || firing && !cover.Low ? Flat(aimPoint - t.position) : cover.Along * coverTurn + cover.Out * 0.55f;
            if (face.sqrMagnitude > 1e-4f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(face), 1 - Mathf.Exp(-dt * 13));
            if (sliding) { You.Look.Play("walk", false, true); You.Look.SetRate(1.05f); }
            else if (You.Look.Current == "walk" || You.Look.Current == "run") You.Look.Play("idle");
            return true;
        }
    }
}
