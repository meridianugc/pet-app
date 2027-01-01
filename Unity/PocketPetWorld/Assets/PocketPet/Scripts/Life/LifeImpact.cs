using UnityEngine;

namespace PocketPet
{
    /// What bullets do to somebody who's still in the fight. A heavy hit up close puts them on their back, a leg shot at a
    /// run trips them, and either way they get up again. Bullets that only just miss scare them: their aim goes, they
    /// drop to a knee or flat on the ground, and how soon depends on who they are. Near misses jar your own aim too.
    public partial class Life
    {
        partial class Foe
        {
            public int Floor;                       // 0 on their feet, 1 going down, 2 lying there, 3 getting up
            public bool OnBack;                     // knocked down, not lying down by choice
            public float FloorAt, FloorUntil, NextFloor, Fright, Took, TookAt = -9;
        }

        int knocks, trips, dives;                   // the test counts them
        const float KnockTime = 0.9f, GetUpTime = 1.3f, DropTime = 0.55f, RiseTime = 0.75f;

        /// How easily they're rattled: street crews soonest, SWAT hardly at all.
        static float Nerves(Foe f) => f.Shield != null ? 0 : f.Style == Manner.Swat ? 0.3f : f.Style == Manner.Squad ? 0.6f : f.Style == Manner.Cop || f.Style == Manner.Jacks ? 0.8f : f.Style == Manner.Owls ? 1 : 1.35f;
        /// How much it takes to put them on their back.
        static float Footing(Foe f) => f.Style == Manner.Swat ? 1.7f : f.Style == Manner.Squad ? 1.25f : 1;

        /// A bullet of yours went past this close to them.
        void Scare(Foe f, float miss, float power)
        {
            if (f.Calm || miss > 1.7f) return;
            f.Fright = Mathf.Min(1.3f, f.Fright + (1.7f - miss) / 1.7f * 0.34f * Mathf.Clamp(power, 0.7f, 1.6f) * Nerves(f));
        }

        /// A bullet in somebody still standing: does it take them off their feet?
        void Topple(Foe f, BodyParts.Part part, Vector3 dir, float dmg)
        {
            float now = Time.time;
            f.Fright = Mathf.Min(1.3f, f.Fright + 0.4f * Nerves(f));
            f.Took = now - f.TookAt < 0.6f ? f.Took + dmg : dmg; f.TookAt = now;
            if (f.Floor != 0 || now < f.NextFloor || f.Shield != null || f.HasHide && f.Phase == 1) return;
            bool legs = part == BodyParts.Part.Leg && f.Body.Going.magnitude > 2.4f;
            float blow = Mathf.Max(f.HitPower > 1.75f && (f.HitAt - lastShotFrom).magnitude < 14 ? 1.2f : 0, f.Took / 52f);
            if (legs) { trips++; f.OnBack = false; }
            else if (part != BodyParts.Part.Leg && blow >= Footing(f)) { knocks++; f.OnBack = true; var back = Flat(-dir); if (back.sqrMagnitude > 0.01f) f.Body.transform.rotation = Quaternion.LookRotation(back); }
            else return;
            ToFloor(f, now + (f.OnBack ? KnockTime : DropTime) + Random.Range(0.5f, 1.2f)); f.StaggerDir = Flat(dir).normalized;
            Sfx("impactSoft_heavy_000", 0.5f * Mathf.Clamp01(1.2f - Flat(f.Pos - YouAt).magnitude / 35));
        }

        void ToFloor(Foe f, float until)
        {
            f.Floor = 1; f.FloorAt = Time.time; f.FloorUntil = until; f.HasHide = f.Rush = f.OnKnee = f.Dash = false; f.Phase = 0; f.StaggerUntil = f.KneeUntil = f.ClutchUntil = 0; f.Took = 0;
        }

        /// Every frame for everybody in the fight. True while they're on the ground: nothing else moves them then.
        bool ImpactTick(Foe f, Vector3 goal, float d, bool sees, float dt)
        {
            float now = Time.time; f.Fright = Mathf.Max(0, f.Fright - dt * 0.4f);
            if (f.Floor == 0)
            {
                // Bullets all round them and nothing to hide behind: a knee first, then flat out.
                if (f.Fright < 0.55f || f.HasHide || f.Rush || f.Team == 1 && Save.wanted < 2 || f.Held == null || now < f.NextFloor) return false;
                f.Dash = false; if (d > 8 && f.LegHurt < 0) { f.OnKnee = true; f.StrafeFlip = Mathf.Max(f.StrafeFlip, now + 0.8f); }
                f.Think = Mathf.Min(f.Think, now + 0.3f);
                if (f.Fright < 0.95f || d < 9) return false;
                dives++; f.OnBack = false; ToFloor(f, now + Random.Range(2.2f, 4));
            }
            float t = now - f.FloorAt;
            if (f.Floor == 1)
            {
                float whole = f.OnBack ? KnockTime : DropTime; f.Body.OnFloor(f.OnBack ? "knockback" : "drop", t / whole);
                if (f.StaggerDir.sqrMagnitude > 0.1f && t < 0.45f) { var q = f.Pos + f.StaggerDir * (f.OnBack ? 2.1f : 1.3f) * (1 - t / 0.45f) * dt; if (WalkableHere(q)) { f.Body.transform.position = q; OnGround(f); } }
                if (t > whole) { f.Floor = 2; f.FloorAt = now; f.StaggerDir = Vector3.zero; }
            }
            else if (f.Floor == 2)
            {
                if (f.OnBack) f.Body.OnFloor("knockback", 1); else f.Body.OnFloor("prone", Mathf.Repeat(t / 2, 1));
                if (!f.OnBack && f.Fright > 0.6f) f.FloorUntil = Mathf.Max(f.FloorUntil, now + 0.5f);
                // Somebody right on top of them: no lying there.
                if (now > f.FloorUntil || !f.OnBack && d < 6) { f.Floor = 3; f.FloorAt = now; }
            }
            else
            {
                float whole = f.OnBack ? GetUpTime : RiseTime; f.Body.OnFloor(f.OnBack ? "getup" : "rise", t / whole);
                if (t > whole) { f.Floor = 0; f.Body.OnFloor(null, 0); f.NextFloor = now + Random.Range(4f, 7); f.NextShot = Mathf.Max(f.NextShot, now + 0.5f); f.Think = now; f.Fright = Mathf.Min(f.Fright, 0.4f); return false; }
            }
            var pose = GunPose.On(f.Body); pose.Crouch = pose.Kneel = f.CrouchNow = 0; pose.Strafe = true;
            var hurt = WoundPose.On(f.Body); hurt.Now = WoundPose.Shape.None; hurt.Arms = WoundPose.Hands.Free; hurt.Bend = hurt.Limp = 0;
            bool aims = f.Floor == 2 && !f.OnBack; var to = Flat(goal - f.Pos);
            if (aims && to.sqrMagnitude > 0.1f) f.Body.transform.rotation = Quaternion.Slerp(f.Body.transform.rotation, Quaternion.LookRotation(to), dt * 4);
            f.Body.Play("idle", false, true);
            if (f.Held != null && f.Held.TryGetComponent<GunHold>(out var hold)) { hold.Raise = aims ? 1 : 0; hold.Pitch = 0; }
            Bleed(f);
            // Flat on the ground they still shoot, now and then.
            if (aims && sees && !InCar && f.Held != null && f.Fright < 0.9f && now >= f.NextShot && d <= Arms.Guns[f.Gun].Range * 1.1f) { f.NextShot = now + Random.Range(0.8f, 1.6f); f.LastShot = now; FoeShot(f, Arms.Guns[f.Gun], null, d); }
            return true;
        }

        /// One went right past your ear: your own aim jumps a little.
        void Whizzed(float miss, Vector3 by)
        {
            if (Time.time - suppressedAt < 0.12f) return;
            float near = Mathf.Clamp01(1.3f - miss); bloom = Mathf.Min(3.2f, bloom + near * 0.35f); Rig.KickBy(near * Random.Range(-0.12f, 0.2f), near * Random.Range(-0.22f, 0.22f)); Haptics.Hit(0.15f * near);
        }

        /// What you get back from a hit: the marks jump out and settle, gold for a head, and you feel a kill.
        float HitPop => 1 + 0.7f * Mathf.Clamp01(1 - (Time.unscaledTime - hitShownAt) / 0.1f) * (hitKill ? 1.5f : 1);
        Color HitTint(float a) => hitKill ? new Color(1, 0.22f, 0.16f, a) : hitHead ? new Color(1, 0.8f, 0.25f, a) : new Color(1, 1, 1, a);
        bool hitHead;
        void Landed(bool kill, bool head)
        {
            hitHead = head; Haptics.Hit(kill ? 0.55f : 0.2f);
            if (kill) Sfx("impactSoft_heavy_000", head ? 0.8f : 0.6f); else if (head) Sfx("impactPlate_light_000", 0.4f);
        }
    }
}
