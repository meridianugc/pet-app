using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The people shooting at you use the same cover you do. They run to something solid that's between you and them,
    /// keep their heads down, come up or lean out to shoot, duck when bullets land close, and move when you get round
    /// the side of what they're hiding behind.
    public partial class Life
    {
        const float LeanOut = 0.42f;
        int pickedFrame;
        readonly List<FightMap.Face> foeFaces = new List<FightMap.Face>();

        /// Where somebody goes this frame. False: nothing to hide behind here, so they fight in the open.
        bool FoeCover(Foe f, Vector3 me, float d, Arms.Gun gun, float dt, bool sees, out Vector3 move, out float speed, out Vector3 face, out bool mayFire)
        {
            move = Vector3.zero; speed = 0; mayFire = true; face = Flat(me - f.Pos);
            if (f.Searching) return false;
            if (f.March && FoeMarch(f, d, dt, out move, out speed, ref face, out mayFire)) return true;
            if (!FightMap.Inside(f.Pos)) { f.HasHide = f.Rush = false; f.Phase = 0; return false; }
            float now = Time.time;
            if (f.HasHide)
            {
                var toMe = Flat(me - f.HideAt).normalized;
                bool moved = f.Hide.Car != null && (!f.Hide.Car.isActiveAndEnabled || Mathf.Abs(f.Hide.Car.Speed) > 0.5f);
                if (moved || Vector3.Dot(f.Hide.Out, toMe) > 0.2f) { f.HasHide = false; f.Phase = 0; f.Think = Mathf.Min(f.Think, now + 0.35f); }
            }
            if (!f.HasHide && !f.Rush)
            {
                if (now >= f.Think && pickedFrame != Time.frameCount) { pickedFrame = Time.frameCount; f.Think = now + Random.Range(1.2f, 2.4f); PickHide(f, me, gun); }
                if (!f.HasHide) { f.Phase = 0; return false; }
            }
            if (f.Phase == 0)
            {
                // Running for it.
                while (f.WayAt < f.Way.Count && Flat(f.Way[f.WayAt] - f.Pos).sqrMagnitude < 0.3f * 0.3f) f.WayAt++;
                if (f.WayAt >= f.Way.Count)
                {
                    if (f.Rush) { f.Rush = false; f.Think = now + 1; return false; }
                    f.Phase = 1; f.Until = now + Random.Range(0.4f, 1.3f);
                }
                else
                {
                    move = Flat(f.Way[f.WayAt] - f.Pos).normalized; speed = d < 9 ? 4.1f : 3.6f;
                    if ((f.Pos - f.StuckAt).sqrMagnitude > 0.16f) { f.StuckAt = f.Pos; f.StuckFor = 0; }
                    else if ((f.StuckFor += dt) > 1.1f) { f.StuckFor = 0; f.HasHide = f.Rush = false; f.Think = now + 0.8f; return false; }
                    if (now - f.LastShot > 0.4f) face = move;
                    mayFire = d < 16;
                    return true;
                }
            }
            var goal = f.HideAt;
            if (f.Phase == 1)
            {
                mayFire = false;
                if (now - f.Pinned < 0.5f) f.Until = Mathf.Max(f.Until, now + Random.Range(0.7f, 1.3f));
                if (now > f.Until) { f.Phase = 2; f.Until = now + Random.Range(1.5f, 2.8f); f.NextShot = Mathf.Max(f.NextShot, now + Random.Range(0.35f, 0.7f)); }
            }
            else
            {
                goal = f.PeekAt;
                mayFire = Flat(goal - f.Pos).sqrMagnitude < 0.04f && f.CrouchNow < 0.75f;
                f.NoSight = sees ? 0 : f.NoSight + dt;
                if (now > f.PinUntil && (now > f.Until || now - f.Pinned < 0.15f && now - f.LastShot > 0.2f)) { f.Phase = 1; f.Until = now + Random.Range(0.9f, 2.3f); }
                if (f.NoSight > 2.2f) { f.NoSight = 0; f.HasHide = false; f.Phase = 0; f.Closer = true; f.Think = now; }      // you've moved: so do they
            }
            var left = Flat(goal - f.Pos);
            if (left.sqrMagnitude > 0.004f)
            {
                var p = f.Pos; float y = p.y; p = Vector3.MoveTowards(p, new Vector3(goal.x, y, goal.z), dt * 2.4f);
                f.Body.transform.position = p; OnGround(f); speed = left.magnitude > 0.12f ? 1.4f : 0;
            }
            if (f.Phase == 1 && !f.Hide.Low) face = f.Hide.Along * (f.LeanEnd ? 1 : -1) + f.Hide.Out * 0.6f;
            return true;
        }

        /// Something solid between you and them, close by, with a view of you from its edge or over the top.
        void PickHide(Foe f, Vector3 me, Arms.Gun gun)
        {
            float ideal = f.Closer ? 9 : Mathf.Clamp(gun.Range * 0.6f, 8, 17), best = float.MaxValue;
            var p = Flat(f.Pos); me = Flat(me);
            if (f.Back) { ideal = Mathf.Clamp(Flat(me - p).magnitude + 7, 12, gun.Range * 0.95f); f.Closer = false; }
            var mine = Vector3.up * FightMap.GroundAt(me);
            FightMap.Faces(p, 18, foeFaces);
            FightMap.Face face = default; Vector3 hide = default, peek = default; bool end = false, any = false;
            foreach (var c in foeFaces)
            {
                float len = c.Length;
                for (int s = 0; s < (c.Low ? 3 : 2); s++)
                {
                    float k = c.Low ? len * (0.2f + 0.3f * s) : s == 0 ? 0.32f : len - 0.32f;
                    k = Mathf.Clamp(k, 0.3f, Mathf.Max(0.3f, len - 0.3f));
                    var spot = c.Spot(k); var toMe = me - spot; float dm = toMe.magnitude;
                    if (dm < 5 || dm > gun.Range * 1.05f || Vector3.Dot(c.Out, toMe / dm) > -0.3f) continue;
                    float score = (spot - p).magnitude + Mathf.Abs(dm - ideal) * 0.4f + Random.Range(0f, 1.5f);
                    if (score >= best || (f.Posted && Flat(spot - f.Post).magnitude > 8)) continue;
                    var from = c.Low ? spot : c.Spot(s == 0 ? -LeanOut : len + LeanOut);
                    if (FightMap.Blocked(spot, 0.1f) || !WalkableHere(new Vector3(spot.x, f.Pos.y, spot.z)) || !c.Low && FightMap.Blocked(from, 0.08f)) continue;
                    bool taken = false;
                    foreach (var o in foes) if (o != f && o.HasHide && (o.HideAt - spot).sqrMagnitude < 1.3f * 1.3f) { taken = true; break; }
                    if (taken || !SeesOver(from + Vector3.up * (FightMap.GroundAt(from) + 1.45f), me + mine + Vector3.up * 1.3f, c)) continue;
                    best = score; face = c; hide = spot; peek = from; end = s > 0; any = true;
                }
            }
            if (!any || !FightMap.Way(p, hide, f.Way)) return;
            f.Hide = face; f.HideAt = hide; f.PeekAt = peek; f.LeanEnd = end; f.HasHide = true; f.Closer = false; f.Phase = 0; f.WayAt = 0; f.StuckFor = 0; f.NoSight = 0;
        }

        /// A clear line past everything except the thing they're leaning on.
        static bool SeesOver(Vector3 a, Vector3 b, FightMap.Face c)
        {
            var d = b - a; float len = d.magnitude;
            return !FightMap.Ray(a, d / len, len, out _, true, false, c.Low ? c.Car : null, c.Low ? c.Box : null);
        }

        /// Neither of you can get a shot: they come round to where they can. True if they found a way.
        bool RushIn(Foe f, Vector3 me)
        {
            if (!FightMap.Inside(f.Pos)) return false;
            for (int tries = 0; tries < 12; tries++)
            {
                var spot = Flat(me) + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(8f, 13f);
                if (!FightMap.Inside(spot) || FightMap.Blocked(spot, 0.3f) || !Clear(new Vector3(spot.x, FightMap.GroundAt(spot), spot.z), me) || !FightMap.Way(Flat(f.Pos), spot, f.Way)) continue;
                f.HasHide = false; f.Rush = true; f.Phase = 0; f.WayAt = 0; f.StuckFor = 0;
                return true;
            }
            return false;
        }

        /// How they stand: down behind something, gun up when they're about to shoot, turned to you.
        void PoseFoe(Foe f, Vector3 goal, bool ready, bool moving, float dt)
        {
            float want = f.HasHide && f.Phase == 1 && f.Hide.Low ? 1.12f : f.HasHide && f.Phase == 2 && f.Hide.Low ? Mathf.Clamp((StandOver - f.Hide.Top - 0.12f) / 0.52f, 0, 0.7f) : f.HasHide && f.Phase == 1 && f.Strafe > 0 ? 0.8f : f.OnKnee ? 0.8f : 0;      // behind a tall wall some stand and some wait down on a knee
            f.CrouchNow = Mathf.MoveTowards(f.CrouchNow, want, dt * 4.2f);
            var pose = GunPose.On(f.Body); pose.Crouch = f.CrouchNow; pose.Strafe = true; pose.Kneel = Mathf.MoveTowards(pose.Kneel, f.OnKnee || f.HasHide && f.Phase == 1 && !f.Hide.Low && f.Strafe > 0 ? 1 : 0, dt * 5);
            if (f.Held == null || !f.Held.TryGetComponent<GunHold>(out var hold)) return;
            bool up = ready && !(f.HasHide && f.Phase == 1) && !(moving && Time.time - f.LastShot > 0.6f);
            hold.Raise = up ? 1 : 0;
            var to = goal - (f.Pos + Vector3.up * (1.42f - f.CrouchNow * 0.52f));
            hold.Pitch = up ? Mathf.Clamp(-Mathf.Atan2(to.y, Mathf.Max(1, Flat(to).magnitude)) * Mathf.Rad2Deg, -40, 40) : 0;
        }
    }
}
