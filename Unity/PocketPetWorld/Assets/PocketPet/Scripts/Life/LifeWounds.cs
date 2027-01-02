using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What a bullet does to the person it hits. A head shot drops them on the spot (a helmet stops one weak round).
    /// A hit in the arm makes them drop the gun and pull another with the good hand. A hit in the leg takes them down on
    /// a knee, then they limp. A hit in the body makes them stagger and hold the wound. They fall in different ways,
    /// depending on where they were hit and what's behind them, and some don't die right away: they crawl off, reach
    /// for a gun, beg or give up. What happens then is up to you.
    public partial class Life
    {
        enum Ending { None, Crawl, Reach, Beg, GiveUp }
        enum Falling { Limp, Slide, Stagger, Knees }

        partial class Foe
        {
            public int ArmHurt = -1, LegHurt = -1;          // which side: 0 left, 1 right
            public float SwapAt, StaggerUntil, KneeUntil, ClutchUntil;
            public Vector3 StaggerDir, DripAt;
            public GameObject Helmet, Ground;               // what they wear, and the gun they dropped
            public BodyParts.Part HitPart;
            public Ending Last;
            public float LastAt, LastUntil, LastMove, SayAt;
            public int LastShots;
            public bool Counted, Bleeding, HasGun;
            public Falling Fall; public bool Fell; public float FallTime; public Vector3 WallAt, WallOut; public Car WallCar; public float WallHigh = 1.25f;
        }

        BodyParts.Part hitPart;       // where the bullet that just hit you went in
        int hitSide;                  // and on which side
        bool yourShot;
        float cryAt;

        /// Somebody hurt or dying, out loud. Kind is hurt, die or scream.
        void Cry(Avatar who, string kind, float loud = 0.8f)
        {
            if (who == null || Time.time - cryAt < 0.22f) return;
            float near = Mathf.Clamp01(1.05f - (who.transform.position - YouAt).magnitude / 38);
            if (near <= 0.03f) return;
            cryAt = Time.time;
            Sfx(kind + (who.Female ? "_f" : "_m"), loud * near);
        }

        static Transform LimbBone(Avatar a, BodyParts.Part part, int side, Vector3 at)
        {
            Transform best = null; float bd = float.MaxValue;
            foreach (var t in a.Body.GetComponentsInChildren<Transform>())
            {
                bool ok = part == BodyParts.Part.Arm ? t.name == (side == 0 ? "UpperArm.L" : "UpperArm.R") || t.name == (side == 0 ? "LowerArm.L" : "LowerArm.R")
                    : part == BodyParts.Part.Leg ? t.name == (side == 0 ? "UpperLeg.L" : "UpperLeg.R") || t.name == (side == 0 ? "LowerLeg.L" : "LowerLeg.R") : t.name == "Torso" || t.name == "Abdomen";
                float d = ok ? (t.position - at).sqrMagnitude : float.MaxValue;
                if (d < bd) { bd = d; best = t; }
            }
            return best;
        }

        static void HoldWound(WoundPose pose, Avatar a, BodyParts.Part part, int side, Vector3 at)
        {
            pose.WoundOn = LimbBone(a, part, side, at);
            if (pose.WoundOn != null) pose.WoundAt = pose.WoundOn.InverseTransformPoint(at);
        }

        // ---------- Hit, and still up ----------

        /// A helmet takes one weak round and flies off. Rifles go straight through.
        bool KnocksOffHelmet(Foe f, Vector3 at, Vector3 dir)
        {
            if (f.Helmet == null || lastShotPower > 1.25f) return false;
            var h = f.Helmet; f.Helmet = null;
            if (h.TryGetComponent<CapFollow>(out var follow)) Destroy(follow);
            h.transform.SetParent(null, true);
            h.AddComponent<FallenGun>().Drop(f.Pos.y, dir * 2.2f + Vector3.up * 2.6f);
            Spark(at, true); Sfx("impactPlate_light_000", 0.6f);
            f.HurtAt = f.Engaged = Time.time; f.StaggerUntil = Time.time + 0.5f; f.StaggerDir = Flat(dir).normalized;
            WoundPose.On(f.Body).Jolt(dir, 1.2f);
            return true;
        }

        /// They're hit and still in it: what that does to them.
        void Wounded(Foe f, BodyParts.Part part, Vector3 at, Vector3 dir, bool vest)
        {
            var pose = WoundPose.On(f.Body); float now = Time.time;
            pose.Jolt(dir, Mathf.Clamp(lastShotPower * 0.7f, 0.5f, 1.4f));
            Struck(f.Body, part, at); Topple(f, part, dir, hitFor);
            if (vest) { Sfx("impactPlate_light_000", 0.35f); return; }
            f.Bleeding = true; BloodFeet.On(f.Body);
            Cry(f.Body, "hurt");
            f.NextShot = Mathf.Max(f.NextShot, now + 0.55f);
            HoldWound(pose, f.Body, part, hitSide, at);
            if (part == BodyParts.Part.Arm && f.ArmHurt < 0)
            {
                f.ArmHurt = hitSide;
                // It falls out of the hand. A moment later the other hand comes up with a pistol.
                if (f.Held != null) { f.HasGun = false; f.Ground = f.Held; DropGun(f.Held, f.Pos); f.Held = null; }
                f.SwapAt = now + Random.Range(1.3f, 2.4f); f.ClutchUntil = f.SwapAt;
            }
            else if (part == BodyParts.Part.Leg)
            {
                bool again = f.LegHurt >= 0; f.LegHurt = hitSide; pose.Bad = hitSide;
                f.KneeUntil = now + (again ? 2.6f : 1.7f); f.ClutchUntil = now + 1.1f;
                f.HasHide = f.Rush = false; f.Phase = 0; f.Think = f.KneeUntil;
            }
            else
            {
                f.StaggerUntil = now + Random.Range(0.55f, 0.95f); f.StaggerDir = Flat(dir).normalized; f.ClutchUntil = now + Random.Range(2.2f, 4);
                if (f.Phase == 2) { f.Phase = 1; f.Until = now + Random.Range(1.4f, 2.6f); }        // back down behind it
            }
        }

        /// The body goes with the bullet: back from one in the chest, round from one in the shoulder, down on a bad leg.
        void Struck(Avatar who, BodyParts.Part part, Vector3 at)
        {
            float side = who.transform.InverseTransformPoint(at).x; float rate = Random.Range(0.9f, 1.15f);
            string how = part == BodyParts.Part.Leg ? "hitleg" : part == BodyParts.Part.Head ? "hithead" : part == BodyParts.Part.Arm || Mathf.Abs(side) > 0.09f ? side > 0 ? "hitright" : "hitleft" : "hitchest";
            who.React(how, 0.9f, rate);
        }

        /// Every frame, for somebody still fighting with a hole in them.
        void WoundTick(Foe f, float dt, ref float speed, ref bool mayFire)
        {
            if (!f.Bleeding && Time.time > f.StaggerUntil) return;
            float now = Time.time; var pose = WoundPose.On(f.Body);
            if (now < f.StaggerUntil)
            {
                // Knocked back on their heels, still facing you.
                float left = f.StaggerUntil - now; speed = 0; mayFire = false;
                if (f.Phase == 0) { Step(f, f.StaggerDir, 1.5f * Mathf.Clamp01(left * 2), dt, false); f.Body.Play("walk", false, true); }
            }
            bool knee = now < f.KneeUntil;
            if (knee) speed = 0;
            pose.Now = knee ? WoundPose.Shape.Knee : WoundPose.Shape.None; pose.Speed = 5;
            pose.Limp = f.LegHurt >= 0 && !knee ? 1 : 0;
            if (f.LegHurt >= 0) speed = Mathf.Min(speed, 1.35f);
            bool holding = now < f.ClutchUntil;
            pose.Arms = holding ? WoundPose.Hands.Clutch : WoundPose.Hands.Free;
            pose.Bend = Mathf.MoveTowards(pose.Bend, holding && f.LegHurt < 0 ? 0.55f : f.Hp < 25 ? 0.25f : 0, dt * 2.5f);
            // One hand stays on the gun.
            int gunHand = f.Held == null ? -1 : f.ArmHurt == 1 ? 0 : 1; pose.Busy = gunHand;
            if (f.Held != null && f.Held.TryGetComponent<GunHold>(out var hold)) hold.Solo = f.ArmHurt >= 0 || holding && !Arms.Guns[f.Gun].Long;
            if (f.ArmHurt >= 0 && f.Held == null && !f.HasGun)
            {
                mayFire = false;
                if (now > f.SwapAt)
                {
                    f.HasGun = true; f.Gun = f.Team == 0 ? 5 : 0; f.NextShot = now + 0.8f; f.Burst = 0;
                    f.Held = Arms.Make(Town.transform, f.Gun);
                    var h = f.Held.AddComponent<GunHold>(); h.Hand = f.ArmHurt == 1 ? LeftHand(f.Body) : f.Body.Hand; h.Owner = f.Body.transform; h.Solo = true;
                    PlayClip(Arms.Sound("rack"), 0.3f * Mathf.Clamp01(1.1f - Flat(f.Pos - YouAt).magnitude / 30));
                }
            }
            Bleed(f);
        }

        static Transform LeftHand(Avatar a)
        {
            foreach (var t in a.Body.GetComponentsInChildren<Transform>()) if (t.name == "Fist.L") return t;
            return a.Hand;
        }

        /// Drips behind somebody wounded, wherever they go.
        void Bleed(Foe f)
        {
            if (!f.Bleeding || f.Body == null) return;
            var d = Flat(f.Pos - f.DripAt); float far = d.magnitude;
            if (far > 3) { f.DripAt = f.Pos; return; }
            if (far < 0.55f) return;
            BloodMarks.Drip(f.Pos + Random.insideUnitSphere * 0.08f, d, Random.Range(0.34f, 0.62f)); f.DripAt = f.Pos;
        }

        // ---------- Falling ----------

        /// How they go down: straight down after a head shot, off their feet after a shotgun, down the wall behind them,
        /// back a few steps holding it, or to their knees first.
        Falling? fallAs; bool tourSure;      // the test tours pick

        void StartFall(Foe f)
        {
            var body = f.Body; var pose = WoundPose.On(body); GunPose.On(body).Crouch *= 0.5f;
            var dir = Flat(f.HitDir).normalized; if (dir.sqrMagnitude < 0.01f) dir = -body.transform.forward;
            bool wasDown = f.Last != Ending.None; f.Last = Ending.None; f.Fell = false;
            bool head = f.HitPart == BodyParts.Part.Head;
            Cry(body, "die", head ? 0 : 0.9f);
            Sfx("impactGeneric_light_000", 0.5f);
            pose.Busy = -1; pose.Limp = 0;
            if (fallAs is Falling how)
            {
                fallAs = null; HoldWound(pose, body, f.HitPart, hitSide, f.HitAt);
                if (how == Falling.Limp) { LetGo(f, 0.8f, 1.15f); return; }
                if (how != Falling.Slide) { f.Fall = how; f.FallTime = 0.95f; f.StaggerDir = dir; pose.Arms = WoundPose.Hands.Clutch; if (how == Falling.Knees) { pose.Now = WoundPose.Shape.Kneel; pose.Speed = 3.2f; } return; }
            }
            if (f.Floor != 0) { f.Floor = 0; f.Body.OnFloor(null, 0); LetGo(f, 0.05f, 0.3f); return; }
            if (wasDown || head) { LetGo(f, 0.05f, head ? 0.75f : 0.35f); return; }
            if (f.HitPower > 1.75f) { LetGo(f, 0.8f, 1.15f); return; }
            // Something tall right behind them.
            if (FightMap.On && (FightMap.Ray(f.Pos + Vector3.up * 1.2f, dir, 1.5f, out var wall, true, false) || FightMap.Ray(f.Pos + Vector3.up * 0.7f, dir, 1.5f, out wall, true, false)) && (wall.Car != null || Mathf.Abs(wall.Normal.y) < 0.3f) && (tourSure || Random.value < 0.8f))
            {
                bool tall = wall.Car == null || wall.Point.y - f.Pos.y > 1; f.WallCar = wall.Car; f.WallHigh = wall.Car != null ? 1.05f : 1.25f;
                if (tall) { f.Fall = Falling.Slide; f.FallTime = 1.5f; f.WallAt = new Vector3(wall.Point.x, f.Pos.y, wall.Point.z); f.WallOut = Flat(wall.Normal).normalized; if (wall.Car != null) { f.WallAt = DoorAt(wall.Car, f.Pos, out f.WallOut); f.WallAt.y = f.Pos.y; } pose.Now = WoundPose.Shape.Sit; pose.Speed = 0.85f; HoldWound(pose, body, BodyParts.Part.Chest, 0, f.HitAt); pose.Arms = WoundPose.Hands.Clutch; return; }
                LetGo(f, 1.1f, 1); return;                     // over the hood
            }
            HoldWound(pose, body, f.HitPart, hitSide, f.HitAt);
            if (f.HitPart == BodyParts.Part.Leg || Random.value < 0.4f)
            {
                f.Fall = Falling.Knees; f.FallTime = Random.Range(0.75f, 1.35f); pose.Now = WoundPose.Shape.Kneel; pose.Speed = 3.2f; pose.Arms = WoundPose.Hands.Clutch;
            }
            else if (Random.value < 0.75f) { f.Fall = Falling.Stagger; f.FallTime = Random.Range(0.45f, 1.0f); f.StaggerDir = dir; pose.Arms = WoundPose.Hands.Clutch; }
            else LetGo(f, 0.7f);
        }

        /// The muscles go. Hold is how long they still fight it.
        void LetGo(Foe f, float hold, float push = 0.8f)
        {
            f.Fell = true;
            if (f.Body == null || f.Body.Limp) return;
            var lost = f.Body.transform;
            if (f.Helmet != null) f.Helmet = null;
            Gore.Ragdoll(f.Body, f.HitAt, f.HitDir, f.HitPower * push, hold, f.Fall != Falling.Slide);
            if (!f.Body.Limp) f.Body.Play("death", true);
            Gore.Pool(f.Body, f.HitPower > 1.8f ? 1.25f : 1);
            Gore.Corpse(f.Body);
        }

        /// The side of a car next to somebody, and which way it faces.
        static Vector3 DoorAt(Car c, Vector3 p, out Vector3 n)
        {
            var t = c.transform; var q = t.InverseTransformPoint(p); float w = c.Width / 2, l = c.Length / 2;
            if (Mathf.Abs(q.x) / w >= Mathf.Abs(q.z) / l) { n = t.right * Mathf.Sign(q.x); return t.TransformPoint(new Vector3(Mathf.Sign(q.x) * w, 0, Mathf.Clamp(q.z, -l * 0.6f, l * 0.35f))); }
            n = t.forward * Mathf.Sign(q.z); return t.TransformPoint(new Vector3(Mathf.Clamp(q.x, -w * 0.6f, w * 0.6f), 0, Mathf.Sign(q.z) * l));
        }

        void FallTick(Foe f, float dt)
        {
            float age = Time.time - f.DownAt;
            if (f.Fell || f.Body == null)
            {
                if (!f.Frozen && age > 3) { f.Frozen = true; if (f.Body != null && !f.Body.Limp) f.Body.Freeze("death"); }
                return;
            }
            var pose = WoundPose.On(f.Body); var t = f.Body.transform; float k = Mathf.Clamp01(age / f.FallTime);
            switch (f.Fall)
            {
                case Falling.Slide:
                {
                    // Back against it, then down, leaving a streak.
                    var spot = f.WallAt + f.WallOut * 0.20f; spot.y = t.position.y;
                    t.position = Vector3.MoveTowards(t.position, spot, dt * 2.6f); t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(f.WallOut), dt * 9);
                    f.Body.Play("idle", false, true); pose.Droop = Mathf.Max(0, k * 1.6f - 0.6f);
                    if (k > 0.25f && f.LastShots++ < 3)
                    {
                        float high = Mathf.Lerp(f.WallHigh, 0.55f, (f.LastShots - 1) / 2f);
                        if (f.WallCar != null) BloodMarks.OnDoor(f.WallAt + Vector3.up * high, f.WallOut, f.LastShots == 1 ? 0.8f : 0.55f, f.WallCar, f.LastShots == 1 ? 1 : 2);
                        else BloodMarks.Splash(f.WallAt + Vector3.up * high + f.WallOut * 0.01f, f.WallOut, 0.62f, null, 2, 0);
                    }
                    break;
                }
                case Falling.Stagger:
                    Step(f, f.StaggerDir, Mathf.Lerp(1.9f, 0.7f, k), dt, false); f.Body.Play("walk", false, true);
                    pose.Bend = Mathf.MoveTowards(pose.Bend, 0.9f, dt * 2); break;
                case Falling.Knees:
                    f.Body.Play("idle", false, true); pose.Bend = Mathf.MoveTowards(pose.Bend, 0.6f, dt * 0.9f); pose.Droop = k; break;
            }
            Bleed(f);
            if (k < 1) return;
            // From here on it's gravity: forward off the knees, or wherever they were already going.
            f.HitAt = f.Pos + Vector3.up * 1.1f;
            f.HitDir = f.Fall == Falling.Slide ? Vector3.Cross(Vector3.up, f.WallOut) * (Random.value < 0.5f ? 1 : -1) : f.Fall == Falling.Knees ? t.forward * (Random.value < 0.8f ? 1 : -1) : f.StaggerDir;
            f.HitPower = 0.5f;
            LetGo(f, f.Fall == Falling.Slide ? 1.2f : 0.7f, f.Fall == Falling.Slide ? 0.25f : 0.7f);
        }

        // ---------- The last moments ----------

        const int MostLingering = 3;

        /// Not dead yet, but out of the fight. True if that's how this one goes.
        bool Lingers(Foe f, BodyParts.Part part, Vector3 at)
        {
            if (part == BodyParts.Part.Head || lastShotPower > 1.9f || InCar || Sniping || InTank || InHeli || InShip || InJet) return false;
            if (fallAs != null || foes.FindAll(o => o.Last != Ending.None).Count >= MostLingering || Random.value > 0.42f) return false;
            float roll = Random.value;
            // Only street crews beg or give up. Police and soldiers crawl for cover or go for a gun.
            var how = f.Team == 0 ? roll < 0.28f ? Ending.Crawl : roll < 0.5f ? Ending.Reach : roll < 0.78f ? Ending.Beg : Ending.GiveUp : roll < 0.6f ? Ending.Crawl : Ending.Reach;
            if (f.Floor != 0) { f.Floor = 0; f.Body.OnFloor(null, 0); }
            Linger(f, how, part, at);
            return true;
        }

        void Linger(Foe f, Ending how, BodyParts.Part part, Vector3 at)
        {
            float now = Time.time; var pose = WoundPose.On(f.Body);
            f.Last = how; f.LastAt = now; f.Leaving = f.Fled = false; f.RunAt = -1; f.Hp = 12; f.Bleeding = true; f.SayAt = now + Random.Range(0.8f, 1.6f); f.LastShots = 0;
            f.HasHide = f.Rush = false; f.Phase = 0; f.CrouchNow = 0; f.LastMove = 0;
            var gp = GunPose.On(f.Body); gp.Crouch = 0; gp.Lean = 0; gp.Strafe = false;
            if (part == BodyParts.Part.Leg) { f.LegHurt = hitSide; pose.Bad = hitSide; }
            HoldWound(pose, f.Body, part, hitSide, at);
            pose.Limp = 0; pose.Busy = -1; pose.Speed = 2.6f; pose.Bend = 0;
            if (f.Held != null) { f.Ground = f.Held; DropGun(f.Held, f.Pos); f.Held = null; }
            if (how == Ending.Reach)
            {
                // It slid just out of reach.
                var spot = f.Pos;
                for (int i = 0; i < 10; i++) { var q = f.Pos + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(1.7f, 2.6f); if (WalkableHere(q) && !FightMap.InCar(q, 0.4f)) { spot = q; break; } }
                if (f.Ground == null || spot == f.Pos) how = f.Last = Ending.Crawl;
                else f.Ground.GetComponent<FallenGun>().Drop(f.Pos.y, (spot - f.Ground.transform.position) / 0.55f + Vector3.up * 1.4f, 0.55f, spot);
            }
            pose.Now = how == Ending.GiveUp ? WoundPose.Shape.Kneel : how == Ending.Beg ? WoundPose.Shape.Sit : WoundPose.Shape.Crawl;
            pose.Arms = how == Ending.GiveUp ? WoundPose.Hands.Up : how == Ending.Beg ? WoundPose.Hands.Plead : WoundPose.Hands.Free;
            f.LastUntil = now + (how == Ending.Crawl ? Random.Range(16f, 30f) : how == Ending.Reach ? 22 : how == Ending.Beg ? Random.Range(45f, 70f) : Random.Range(35f, 50f));
            f.Body.Play("idle", true, true);
            Cry(f.Body, "die", 0.8f);
            Beaten(f);
        }

        static readonly string[] BegLines = { "Please... please, man. Don't.", "I got a kid. Please.", "I'm done! I'm done, okay?", "Call somebody... please..." };
        static readonly string[] QuitLines = { "Don't shoot! I quit!", "Okay! Okay! You win!", "I'm out! I never saw you!", "Hands are up! Look! They're up!" };

        void LastTick(Foe f, float dt)
        {
            float now = Time.time; var pose = WoundPose.On(f.Body); var t = f.Body.transform; var p = f.Pos;
            var to = Flat(YouAt - p); float d = to.magnitude;
            f.Body.Play("idle", false, true);
            if (d > 90) { Remove(f); foes.Remove(f); return; }
            void Face(Vector3 way, float quick) { if (way.sqrMagnitude > 0.01f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(way), dt * quick); }
            // Along the ground, a pull at a time, with a smear behind.
            void Drag(Vector3 way, float speed)
            {
                float pull = 0.35f + 1.1f * Mathf.Max(0, Mathf.Sin((now - f.LastAt) * 3.3f));
                Step(f, way, speed * pull, dt, false);
                var gone = Flat(f.Pos - f.DripAt);
                if (gone.magnitude > 3) f.DripAt = f.Pos;
                else if (gone.magnitude > 0.42f) { BloodMarks.Smear((f.Pos + f.DripAt) / 2 + Flat(-t.forward) * (f.Last == Ending.Beg ? 0 : 0.35f), gone, 0.42f, 0.62f); f.DripAt = f.Pos; }
            }
            if (now > f.SayAt && f.SayAt > 0 && d < 16)
            {
                f.SayAt = f.Last == Ending.Beg ? now + Random.Range(9f, 15f) : -1;
                if (f.Team == 0 && f.Last == Ending.Beg) NpcLine(f.Body, BegLines[Random.Range(0, BegLines.Length)], 2.6f);
                else if (f.Team == 0 && f.Last == Ending.GiveUp) NpcLine(f.Body, QuitLines[Random.Range(0, QuitLines.Length)], 2.6f);
                else Cry(f.Body, "hurt", 0.6f);
            }
            switch (f.Last)
            {
                case Ending.Crawl:
                    var off = d > 0.1f ? -to / d : t.forward;
                    if (f.LastMove <= 0) { f.LastMove = 1; f.StaggerDir = Quaternion.Euler(0, Random.Range(-35f, 35f), 0) * off; }
                    Face(f.StaggerDir, 1.6f);
                    if (pose.Amount > 0.9f) Drag(t.forward, 0.42f * Mathf.Clamp01((f.LastUntil - now) / 6));
                    break;
                case Ending.Beg:
                    Face(to, 3);
                    if (d < 4 && pose.Amount > 0.95f) Drag(-to.normalized, 0.4f);          // pushing back from you with one leg
                    pose.Arms = d < 14 ? WoundPose.Hands.Plead : WoundPose.Hands.Clutch;
                    break;
                case Ending.GiveUp:
                    Face(to, 3);
                    // Left alone, they get up and limp away.
                    if (now > f.LastUntil || d > 24 && now - f.LastAt > 6)
                    {
                        WoundPose.Off(f.Body); pose.Limp = f.LegHurt >= 0 ? 1 : 0; f.Leaving = f.GaveUp = true; f.DownAt = now - 0.4f;
                        return;
                    }
                    break;
                case Ending.Reach:
                    if (f.Held == null)
                    {
                        if (f.Ground == null) { f.Last = Ending.Crawl; break; }
                        var way = Flat(f.Ground.transform.position - p);
                        Face(way, 3);
                        if (way.magnitude > 0.62f) { if (pose.Amount > 0.85f) Drag(way.normalized, 0.55f); break; }
                        // Got it. Over onto the back, and up it comes.
                        Destroy(f.Ground); f.Ground = null; f.Gun = Arms.Guns[f.Gun].Long ? f.Team == 0 ? 5 : 0 : f.Gun;
                        f.Held = Arms.Make(Town.transform, f.Gun);
                        var h = f.Held.AddComponent<GunHold>(); h.Hand = f.ArmHurt == 1 ? LeftHand(f.Body) : f.Body.Hand; h.Owner = t; h.Solo = true; h.Raise = 0;
                        pose.Now = WoundPose.Shape.Sit; pose.Busy = f.ArmHurt == 1 ? 0 : 1; pose.Arms = WoundPose.Hands.Clutch; f.NextShot = now + 1.5f;
                        break;
                    }
                    Face(to, 5); f.CrouchNow = 1.3f;
                    if (f.Held.TryGetComponent<GunHold>(out var gun) && pose.Amount > 0.8f && pose.Now == pose.Shown) gun.Raise = 1;
                    if (now > f.NextShot && pose.Amount > 0.9f && d < 30 && !InCar && !dying)
                    {
                        if (f.LastShots >= 5) { f.LastUntil = 0; break; }
                        f.NextShot = now + Random.Range(0.8f, 1.5f); f.LastShots++;
                        if (Clear(p, YouAt)) { FoeShot(f, Arms.Guns[f.Gun], null, d); if (dying) return; }
                    }
                    break;
            }
            if (now > f.LastUntil && f.Last != Ending.None)
            {
                // Bled out.
                f.HitAt = f.Pos + Vector3.up * 0.4f; f.HitDir = t.forward; f.HitPower = 0.4f; f.HitPart = BodyParts.Part.Chest;
                KnockDown(f);
            }
        }

        // ---------- The last one, in slow motion ----------

        static bool SlowEnds { get => PlayerPrefs.GetInt("slowends", 1) == 1; set => PlayerPrefs.SetInt("slowends", value ? 1 : 0); }
        const float SlowBy = 0.25f, SlowFor = 1.15f;
        float slowUntil = -1, stepWas = 0.02f;
        int fightSize;

        /// The last person standing against you falls slowly, if you're the one who shot them.
        void SlowFinish(Foe f)
        {
            if (!SlowEnds || !yourShot || Linked || slowUntil > 0 || Speed == 0 || fightSize < 2 || Save.wanted > 0 && f.Team != 0) return;
            if (foes.Exists(o => o != f && o.Active && o.Team != 1) || (f.Pos - YouAt).sqrMagnitude > 45 * 45) return;
            slowUntil = Time.unscaledTime + SlowFor; stepWas = Time.fixedDeltaTime;
            Time.timeScale = SlowBy; Time.fixedDeltaTime = stepWas * SlowBy;
            if (sfx != null) sfx.pitch = 0.55f;
        }

        void SlowTick()
        {
            int n = 0; foreach (var f in foes) if (f.Active && f.Team != 1) n++;
            if (n > fightSize) fightSize = n;
            if (slowUntil < 0) { if (n == 0) fightSize = 0; return; }
            if (Time.unscaledTime < slowUntil && Speed > 0 && Time.timeScale > 0) return;
            slowUntil = -1; Time.fixedDeltaTime = stepWas;
            if (sfx != null) sfx.pitch = 1;
            if (Time.timeScale > 0 && Speed > 0) SetSpeed(Speed);
        }

        void NextSlowEnds() { SlowEnds = !SlowEnds; Hud.Say(SlowEnds ? "Slow-motion finish on" : "Slow-motion finish off", Hud.Mint, 1.4f); }

        // ---------- You ----------

        float yourLimp;               // seconds of limping left
        Vector3 yourDrip;
        float healMinute = -1;

        /// Getting hit: you jerk, and a bullet in the leg slows you down for a while.
        void YouHit(Vector3 dir, float dmg, Vector3 at)
        {
            var pose = WoundPose.On(You.Look);
            pose.Jolt(dir, Mathf.Clamp(dmg / 16f, 0.35f, 1.1f));
            Rig.KickBy(Random.Range(-0.9f, 0.5f), Random.Range(-1.3f, 1.3f));
            BloodFeet.On(You.Look);
            if (hitPart == BodyParts.Part.Leg) { yourLimp = 8; pose.Bad = hitSide; }
            Cry(You.Look, "hurt", 0.55f);
            hitPart = BodyParts.Part.Chest;
        }

        void YourWoundsTick(float dt)
        {
            yourLimp = Mathf.Max(0, yourLimp - dt);
            if (You.Look == null) return;
            if (yourLimp > 0 || You.Look.TryGetComponent<WoundPose>(out _))
            {
                var pose = WoundPose.On(You.Look);
                bool free = !InCar && !inCover && rollLeft <= 0 && vaultAt < 0 && You.Current == null && !dying;
                pose.Limp = free ? Mathf.Clamp01(yourLimp / 2) : 0;
                pose.Bend = Mathf.MoveTowards(pose.Bend, free && Save.hp < 28 && gunOut ? 0.18f : 0, dt);
            }
            // Badly hurt, you leave a trail too.
            if (!InCar && Save.hp < 40 && Time.time - lastHurtAt < 30)
            {
                var d = Flat(YouAt - yourDrip);
                if (d.magnitude > 3) yourDrip = YouAt;
                else if (d.magnitude > 0.9f) { BloodMarks.Drip(YouAt, d, Random.Range(0.28f, 0.5f)); yourDrip = YouAt; }
            }
            // You get your breath back quickly, but only partway. The rest takes hours, or a med kit.
            float minutes = healMinute < 0 || Save.minute < healMinute ? 0 : Save.minute - healMinute; healMinute = Save.minute;
            if (InFight || Time.time - lastHurtAt <= 6 || Save.hp >= 100) return;
            Save.hp = Save.hp < 60 ? Mathf.Min(60, Save.hp + dt * 3) : Mathf.Min(100, Save.hp + minutes * 10 / 60f);
        }
    }

    /// Something knocked loose in a fight: it drops, tumbles once and lies there for a few minutes.
    public class FallenGun : MonoBehaviour
    {
        Vector3 speed, spin, goal; float floor, age, land; bool aimed;

        public void Drop(float ground) => Drop(ground, new Vector3(Random.Range(-0.9f, 0.9f), 0.8f, Random.Range(-0.9f, 0.9f)));

        public void Drop(float ground, Vector3 v, float seconds = 0, Vector3 to = default)
        {
            floor = ground + 0.035f; speed = v; spin = Random.insideUnitSphere * 420; age = 0; enabled = true; aimed = seconds > 0; land = seconds; goal = to;
            Destroy(gameObject, 200);
        }

        void Update()
        {
            float dt = Time.deltaTime; age += dt;
            speed += Physics.gravity * dt;
            var p = transform.position + speed * dt;
            transform.rotation = Quaternion.Euler(spin * dt) * transform.rotation;
            if (aimed ? age >= land : p.y <= floor || age > 3)
            {
                if (aimed) p = goal;
                p.y = floor; transform.position = p; transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 90);
                if (Avatar.Player != null) Life.Sfx("impactPlate_light_000", 0.35f * Mathf.Clamp01(1 - (Avatar.Player.position - p).magnitude / 20));
                enabled = false; return;
            }
            transform.position = p;
        }
    }
}
