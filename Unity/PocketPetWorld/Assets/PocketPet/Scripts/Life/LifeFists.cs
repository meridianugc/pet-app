using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Fist fights. Hands up, a tap jabs and crosses, holding hooks, and there's a block, a shove and a grab that ends in
    /// a throw. Anybody on the street can end up in one, and they all fight differently: some swing wild, some can box,
    /// some put their hands up after the second punch. Nobody dies of it. They go down, and a while later they get up,
    /// holding their jaw, and leave. Fitness is how hard you hit, Fighting is how well.
    public partial class Life
    {
        class Scuffle
        {
            public enum Do { Square, Guard, Swing, Reel, Held, Fly, Floor, Quit, Shove, Talk, Grip }
            public Avatar Who; public Taken Hold; public Townie Friend;
            public float Hp, Full, Skill, Temper, Since, For, NextAt, GuardUntil, Flip, Strafe = 1, UpAt, Mood, LastHit = -9;
            public Do Now; public FistHands.Move Move; public bool Landed, TheyBegan, Beaten, Told, OnlyShoves;     // OnlyShoves: that was all they wanted
            public int Left; public Vector3 Push;
            public Vector3 Pos => Who.transform.position;
            public bool Up => Who != null && !Beaten && Now != Do.Quit;
        }

        readonly List<Scuffle> brawls = new List<Scuffle>();
        bool fistsOn, fistHeld, fistBlock, fistDone, fistTapped, floored;
        float fistDownAt, fistFrom = -9, fistFor, fistWind = 1, reelUntil, fistUpUntil, fistCallAt, tookHoldAt;
        FistHands.Move fistMove, fistNext;
        Vector3 yourPush; Scuffle collar;                 // whose shirt you've got hold of
        readonly List<FistHands.Move> chain = new List<FistHands.Move>(); float chainAt;
        Avatar fistFor_;                                // who the fist button would square up to

        int FightLevel => Skills.Level(Save.skills[(int)Skill.Fighting]);
        int FitLevel => Skills.Level(Save.skills[(int)Skill.Fitness]);
        bool Punching => fistMove != FistHands.Move.None && Time.time < fistFrom + fistFor;
        bool FistFree => !InMine && !InCar && !InTank && !InHeli && !InShip && !InJet && !InPlane && !bullOn && Hud.Walking && creator == null && !Sniping && !garageRide && !onCoaster && !dying && !Deployed && !rangeOn && You.Current == null && !You.Sitting && !You.Lying && You.Bike == null && !(You.Swim != null && You.Swim.Swimming) && !HandsBusy && rollLeft <= 0 && vaultAt < 0 && !Leaping;
        FistHands Mine => FistHands.On(You.Look);

        static readonly string[] Taunts = { "Come on, then!", "You picked the wrong one.", "That all you got?", "Let's go!", "Oh, you want some?" };
        static readonly string[] Shocked = { "What is wrong with you?!", "Hey! Hey!", "Did you just hit me?", "You're crazy!" };
        static readonly string[] Yields = { "Okay! Okay, I'm done!", "Enough! You win.", "Alright, stop! Please.", "I give, I give!" };
        static readonly string[] Winners = { "Stay down.", "Think twice next time.", "That's what I thought." };
        static readonly string[] Gave = { "Yeah, keep walking!", "Not worth it.", "Run along, then." };

        /// The same person is always the same fighter: a few are trouble, most aren't.
        static float Nature(Avatar a, int salt) { unchecked { int h = salt * 7919 + a.GetInstanceID() * 31 + a.Skin * 17 + a.Hair * 131 + a.Top * 1009 + a.Model.Length * 53; h ^= h >> 13; h *= 1274126177; h ^= h >> 16; return (h & 0xffff) / 65535f; } }

        bool GroundOk(Vector3 q)
        {
            if (Deployed || InTower || UnderFight) return WalkableHere(q);
            if (!You.InTown(q)) return You.Grid.Walkable(HouseGrid.ToCell(q));
            return StreetOk(q);
        }

        /// Whether somebody could end up in a fight with you: not your crew, not whoever you're online with, not somebody with a gun.
        bool Fightable(Avatar a) => a != null && a != You.Look && a != mate && a.isActiveAndEnabled && a.Real && !a.Limp && !foes.Exists(f => f.Body == a) && !allies.Exists(m => m.Body == a);
        Scuffle BrawlOf(Avatar a) => brawls.Find(b => b.Who == a);

        /// Puts somebody in a fight with you. The one way in, whoever starts it.
        Scuffle StartBrawl(Avatar who, bool theySwingFirst, bool quietly = false)
        {
            var b = BrawlOf(who); if (b != null) { if (b.Now == Scuffle.Do.Talk || b.Now == Scuffle.Do.Shove) { b.Now = Scuffle.Do.Square; b.NextAt = Time.time + 0.35f; b.TheyBegan |= theySwingFirst; } return b; }
            if (!Fightable(who)) return null;
            float skill = Mathf.Pow(Nature(who, 3), 1.4f), build = Nature(who, 5) * 34 + (who.Female ? 0 : 12);
            b = new Scuffle { Who = who, Hold = Taken.Take(who), Friend = townies.Find(t => t.Is(who)), Skill = skill, Temper = Nature(who, 1), Full = 52 + build + skill * 26, TheyBegan = theySwingFirst, NextAt = Time.time + (theySwingFirst ? 0.25f : Random.Range(0.8f, 1.5f)), Flip = Time.time + 1, Mood = Random.value };
            b.Hp = b.Full; b.Hold.Gone = () => { Loose(b); brawls.Remove(b); };
            brawls.Add(b); Scared.CanStand = StreetOk;
            if (quietly) return b;
            if (theySwingFirst) { if (FistFree && !gunOut) fistsOn = true; fistUpUntil = Time.time + 9; NpcLine(who, Pick(Taunts), 2.4f); }
            Crowd(who.transform.position);
            return b;
        }

        /// People stop to look, a couple of phones come out, and it opens up round the two of you.
        void Crowd(Vector3 at)
        {
            if (Town == null || ShopIn != null || AtWork || InTower || !You.InTown(at)) return;
            GatherStreet(at, 15); int film = 0, watch = 0;
            foreach (var a in street)
            {
                if (Scared.On(a) || a.GetComponent<Stroller>() != null && a.transform.position.z < -4000) continue;
                float roll = Nature(a, 11); if (roll > 0.72f) continue;
                if (roll < 0.3f && film < 2) { film++; Scared.Start(a, Scared.Doing.Film, at, Vector3.zero, 7); } else if (watch < 5) { watch++; Scared.Start(a, Scared.Doing.Watch, at, Vector3.zero, 7); }
            }
        }

        // ---------- Buttons ----------

        void PressFists()
        {
            if (Speed == 0) SetSpeed(1);
            if (fistsOn) { LowerFists(); return; }
            if (!FistFree) return;
            gunOut = false; fistsOn = true; fistUpUntil = Time.time + 9; Sfx("punch_air_c", 0.25f);
        }

        void LowerFists() { fistsOn = false; fistBlock = fistHeld = false; if (collar != null) LetGoCollar(false); }

        void PressPunch(bool down)
        {
            if (down) { fistHeld = true; fistTapped = true; fistDownAt = Time.time; if (Speed == 0) SetSpeed(1); return; }
            fistHeld = false;
        }

        void PressShove() { if (collar != null) { Throw(); return; } Queue(FistHands.Move.Shove); }

        void PressCollar()
        {
            if (collar != null) { Throw(); return; }
            if (Mine.Held != null) { Queue(FistHands.Move.Toss); return; }
            if (Punching || Time.time < reelUntil || dying) return;
            var b = InReach(1.55f, 60, out var a) ?? (a != null ? StartBrawl(a, false) : null);
            if (b == null || !b.Up || b.Now == Scuffle.Do.Fly) { fistMove = FistHands.Move.Shove; fistFrom = Time.time; fistFor = 0.45f; fistDone = true; Sfx("punch_air_b", 0.3f); return; }
            // Somebody fresh who can fight slips it more often than not.
            if (b.Now != Scuffle.Do.Reel && Random.value < b.Skill * 0.75f * Mathf.Clamp01(b.Hp / b.Full + 0.25f) - FightLevel * 0.04f) { b.Now = Scuffle.Do.Shove; b.Since = Time.time; b.For = 0.5f; b.Landed = false; Sfx("punch_block", 0.4f); return; }
            collar = b; b.Now = Scuffle.Do.Held; b.Since = tookHoldAt = Time.time; b.For = 2.1f + FitLevel * 0.12f; Sfx("impactSoft_medium_001", 0.5f); Blame(b, 0.3f);
        }

        void Queue(FistHands.Move m) { if (dying || Time.time < reelUntil) return; if (Punching) { if (Time.time > fistFrom + fistFor * 0.4f) fistNext = m; } else StartPunch(m); }

        static float PunchTime(FistHands.Move m) => m switch { FistHands.Move.Jab => 0.32f, FistHands.Move.Cross => 0.4f, FistHands.Move.HookLeft => 0.48f, FistHands.Move.HookRight => 0.5f, FistHands.Move.Uppercut => 0.52f, FistHands.Move.Body => 0.46f, FistHands.Move.Shove => 0.5f, _ => 0.6f };
        static float PunchDamage(FistHands.Move m) => m switch { FistHands.Move.Jab => 6, FistHands.Move.Cross => 10, FistHands.Move.HookLeft => 14, FistHands.Move.HookRight => 15, FistHands.Move.Uppercut => 19, FistHands.Move.Body => 12, _ => 2 };

        void StartPunch(FistHands.Move m)
        {
            fistMove = m; fistFrom = Time.time; fistDone = false; fistNext = FistHands.Move.None; fistUpUntil = Time.time + 9;
            var arm = Mine.Held; fistFor = arm != null && (m == FistHands.Move.Swing || m == FistHands.Move.SwingBack || m == FistHands.Move.Overhead) ? arm.Kind.Rate : PunchTime(m) * Mathf.Lerp(1.05f, 0.86f, FightLevel / 10f) * Mathf.Lerp(1.35f, 1, fistWind * 1.6f);
            fistWind = Mathf.Max(0, fistWind - (arm != null ? 0.13f : m == FistHands.Move.Jab ? 0.055f : m == FistHands.Move.Cross ? 0.08f : 0.115f) * Mathf.Lerp(1.1f, 0.65f, FitLevel / 10f));
            Sfx("punch_air", 0.4f); if (Time.time > chainAt + 1.1f) chain.Clear();
        }

        // What the gym teaches: a rhythm of taps and holds that ends in something they don't see coming.
        // 1 one, two, hook. 2 to the body, then up the middle. 4 off a block, straight back.
        public const int ComboHook = 1, ComboBody = 2, ComboCounter = 4;
        float caughtAt = -9;

        void TriggerPunch()
        {
            if (!fistsOn || dying || Speed == 0 || collar != null) { fistTapped = false; return; }
            bool hold = fistHeld && Time.time - fistDownAt > 0.2f, tap = fistTapped && !fistHeld;
            if (!hold && !tap) return;
            if (Time.time < reelUntil || fistBlock && !tap) return;
            if (Punching) { if (Time.time < fistFrom + fistFor * 0.62f || fistNext != FistHands.Move.None) { return; } }
            fistTapped = false; if (hold) fistDownAt = Time.time + 0.18f;
            FistHands.Move m; int n = Time.time > chainAt + 1.1f ? 0 : chain.Count;
            FistHands.Move Last(int back) => n >= back ? chain[n - back] : FistHands.Move.None;
            if (Mine.Held != null) m = hold ? FistHands.Move.Overhead : Last(1) == FistHands.Move.Swing ? FistHands.Move.SwingBack : FistHands.Move.Swing;
            else if (hold) m = (Save.combos & ComboBody) != 0 && Last(1) == FistHands.Move.Body ? FistHands.Move.Uppercut : (Save.combos & ComboBody) != 0 && Last(1) == FistHands.Move.HookLeft ? FistHands.Move.Body : Last(1) == FistHands.Move.HookLeft ? FistHands.Move.HookRight : FistHands.Move.HookLeft;
            else m = (Save.combos & ComboCounter) != 0 && Time.time < caughtAt + 0.5f ? FistHands.Move.Cross : Last(1) == FistHands.Move.Jab ? FistHands.Move.Cross : FistHands.Move.Jab;
            if (Punching) fistNext = m; else StartPunch(m);
        }

        // ---------- Landing one ----------

        /// The closest person in front of you: somebody you're already fighting first, then anybody.
        Scuffle InReach(float reach, float wide, out Avatar any)
        {
            any = null; Scuffle best = null; float score = float.MaxValue; var me = YouAt; var way = Quaternion.Euler(0, You.AimYaw ?? You.transform.eulerAngles.y, 0) * Vector3.forward;
            foreach (var b in brawls)
            {
                if (b.Who == null || b.Beaten || b.Now == Scuffle.Do.Fly) continue;
                var to = Flat(b.Pos - me); float d = to.magnitude, off = d > 0.1f ? Vector3.Angle(way, to) : 0; if (d > reach || off > wide || d + off / 60 >= score) continue;
                score = d + off / 60; best = b; any = b.Who;
            }
            if (best != null) return best;
            foreach (var a in Avatar.Live)
            {
                if (a == null) continue; var to = a.transform.position - me; if (Mathf.Abs(to.y) > 1.2f) continue; to.y = 0; float d = to.magnitude;
                if (d > reach || d < 0.05f) continue; float off = Vector3.Angle(way, to); if (off > wide || d + off / 60 >= score || !Fightable(a)) continue;
                score = d + off / 60; any = a;
            }
            return null;
        }

        void PunchLands()
        {
            fistDone = true; if (handOn && Mine.Held == null && HandLands(Quaternion.Euler(0, You.AimYaw ?? You.transform.eulerAngles.y, 0) * Vector3.forward)) return; var arm = Mine.Held; var m = fistMove; var me = YouAt; var way = Quaternion.Euler(0, You.AimYaw ?? You.transform.eulerAngles.y, 0) * Vector3.forward;
            if (m == FistHands.Move.Toss) { TossArm(way); return; }
            float reach = arm != null && m != FistHands.Move.Shove ? arm.Kind.Reach : m == FistHands.Move.Shove ? 1.5f : 1.32f, wide = arm != null ? 62 : 48;
            var b = InReach(reach, wide, out var a);
            // Somebody with a gun in their hand, close enough to hit.
            Foe foe = null; if (b == null) foreach (var f in foes) if (f.Alive && !f.Held_ && Flat(f.Pos - me).magnitude < reach && Vector3.Angle(way, Flat(f.Pos - me)) < wide) { foe = f; break; }
            float strong = (0.78f + FitLevel * 0.075f) * (1 + FightLevel * 0.045f) * Mathf.Lerp(0.55f, 1, fistWind * 2);
            if (foe != null) { HitFoeByHand(foe, (arm != null ? arm.Kind.Damage : PunchDamage(m)) * strong, m, arm); Used(arm, foe.Pos); return; }
            if (b == null && a == null) { if (!HitBag(reach, way, m)) chain.Clear(); return; }
            var friend = b == null ? townies.Find(t => t.Is(a)) : b.Friend;
            if (friend != null && b == null)
            {
                // A friend: you can't really hurt them, but they won't forget it.
                NpcLine(a, "Whoa! What was that for?", 2.6f); friend.B.friend = Mathf.Max(0, friend.B.friend - 6); Remember(a, "hit", 0.6f); Sfx("punch_block", 0.4f); WoundPose.On(a).Jolt(way, 0.4f); return;
            }
            bool sucker = b == null;
            if (b == null) { b = StartBrawl(a, false); if (b == null) return; NpcLine(a, Pick(Shocked), 2.2f); }
            Blame(b, 0.5f);
            var toMe = Flat(me - b.Pos).normalized; bool faces = Vector3.Dot(b.Who.transform.forward, toMe) > 0.3f; bool guard = b.Now == Scuffle.Do.Guard && faces && m != FistHands.Move.Body;
            if (m == FistHands.Move.Shove) { ShoveThem(b, way, guard ? 1.5f : 2.9f); TrainFight(1); return; }
            float dmg = (arm != null ? arm.Kind.Damage * (m == FistHands.Move.Overhead ? 1.25f : 1) : PunchDamage(m)) * strong; bool special = false;
            chain.Add(m); chainAt = Time.time; int n = chain.Count;
            if (arm == null)
            {
                if ((Save.combos & ComboHook) != 0 && n >= 3 && m == FistHands.Move.HookLeft && chain[n - 2] == FistHands.Move.Cross && chain[n - 3] == FistHands.Move.Jab) { dmg *= 1.7f; special = true; }
                if ((Save.combos & ComboBody) != 0 && n >= 2 && m == FistHands.Move.Uppercut && chain[n - 2] == FistHands.Move.Body) { dmg *= 1.6f; special = true; guard = false; }
                if ((Save.combos & ComboCounter) != 0 && Time.time < caughtAt + 0.75f && m == FistHands.Move.Cross) { dmg *= 1.8f; special = true; guard = false; }
            }
            if (sucker) dmg *= 1.35f;
            if (guard) { dmg *= arm != null ? 0.55f : 0.18f; Sfx("punch_block", 0.7f); }
            else Sfx(arm != null ? arm.Kind.Hit : dmg > 15 ? "punch_big" : "punch", 0.85f);
            Struck(b, dmg, m, way, guard, special || arm != null); Used(arm, b.Pos + Vector3.up * 1.5f);
            Rig.KickBy(guard ? 0.15f : 0.35f, m == FistHands.Move.HookLeft ? 0.6f : m == FistHands.Move.HookRight ? -0.6f : Random.Range(-0.2f, 0.2f)); hitShownAt = Time.unscaledTime; hitKill = b.Beaten;
            if (!guard) { TrainFight(1.2f + dmg * 0.12f); Save.skills[(int)Skill.Fitness] += 0.25f; }
            if (special) Flash(b.Who);
        }

        /// It wears out. Glass goes the first time.
        void Used(Makeshift arm, Vector3 at) { if (arm == null || --arm.Left > 0) return; Mine.Lose(); arm.Break(at); }

        void TossArm(Vector3 way)
        {
            var arm = Mine.Held; if (arm == null) return; Mine.Lose(); var from = arm.transform.position; Sfx("punch_air_b", 0.5f);
            var goal = InReach(9, 26, out var a); var to = a != null ? BodyParts.Of(a).Head - Vector3.up * 0.1f : from + way * 10; float time = Mathf.Max(0.16f, Flat(to - from).magnitude / 13);
            arm.Fly(YouAt.y, (to - from) / time - Physics.gravity * time / 2, (p, v) =>
            {
                foreach (var q in Avatar.Live)
                {
                    if (!Fightable(q) || Flat(q.transform.position - p).magnitude > 0.42f || p.y < q.transform.position.y + 0.3f || p.y > q.transform.position.y + 1.9f) continue;
                    if (townies.Exists(t => t.Is(q))) continue;
                    var b = StartBrawl(q, false); if (b == null) continue; Blame(b, 0.6f); Sfx(arm.Kind.Hit, 0.8f); Struck(b, arm.Kind.Damage * 0.9f, FistHands.Move.Overhead, Flat(v).normalized, false, true);
                    if (arm.Kind.Glass) arm.Break(p); return true;
                }
                return false;
            });
        }

        void HitFoeByHand(Foe f, float dmg, FistHands.Move m, Makeshift arm)
        {
            var parts = BodyParts.Of(f.Body); var from = YouAt + Vector3.up * 1.4f; var dir = (parts.Head - from).normalized; lastShotFrom = from; lastShotPower = 0.7f; f.HitAt = parts.Head; f.HitDir = dir; f.HitPower = 0.6f; f.HitPart = BodyParts.Part.Chest; f.HurtAt = f.Engaged = Time.time; f.Place = YouAt;
            bool blind = f.Calm && Vector3.Dot(f.Body.transform.forward, dir) > 0; f.Hp -= dmg * (blind ? 2.2f : 0.8f); Sfx(arm != null ? arm.Kind.Hit : dmg > 14 ? "punch_big" : "punch", 0.85f); WoundPose.On(f.Body).Jolt(dir, 0.9f); Stagger(f.Body, dir, 2);
            f.NextShot = Mathf.Max(f.NextShot, Time.time + (m == FistHands.Move.Shove ? 1.4f : 0.75f)); f.StaggerUntil = Time.time + 0.5f; f.StaggerDir = Flat(dir).normalized; TrainFight(2); Noise(f.Pos, 6); quietShot = true;
            if (f.Team == 1 && Save.wanted < 2) { Save.wanted = 2; Toast("You hit a cop. They won't be gentle now.", true); }
            if (f.Calm) Rouse(f, 0.3f);
            if (f.Hp <= 0) { f.Out = true; Cry(f.Body, "die", 0.6f); KnockDown(f); }
            quietShot = false;
        }

        /// A punch bag, wherever there is one: it's how you get better without anybody getting hurt.
        bool HitBag(float reach, Vector3 way, FistHands.Move m)
        {
            var bag = NearBag(reach + 0.35f); if (bag == null || Vector3.Angle(way, Flat(bag.transform.position - YouAt)) > 60) return false;
            chain.Add(m); chainAt = Time.time; Sfx("bag_hit", 0.8f); Rig.KickBy(0.2f, Random.Range(-0.25f, 0.25f)); TrainFight(1.6f); Save.skills[(int)Skill.Fitness] += 0.4f; Save.needs[(int)Need.Energy] = Mathf.Max(5, Save.needs[(int)Need.Energy] - 0.05f); bag.Hit(way, PunchDamage(m)); return true;
        }

        /// The nearest punch bag that close to you, wherever it hangs.
        BagSway NearBag(float reach)
        {
            BagSway best = null; float near = reach * reach; var me = YouAt;
            foreach (var b in BagSway.Live) { var to = b.transform.position - me; if (Mathf.Abs(to.y) > 2.5f) continue; float d = Flat(to).sqrMagnitude; if (d < near) { near = d; best = b; } }
            return best;
        }

        void TrainFight(float xp)
        {
            int i = (int)Skill.Fighting, before = Skills.Level(Save.skills[i]); Save.skills[i] += xp; int after = Skills.Level(Save.skills[i]);
            if (after > before) { Toast("Fighting skill is now level " + after + "!"); Sfx("jingle_skill", 0.6f); }
        }

        void Flash(Avatar who) { Burst(BodyParts.Of(who).Head, Hud.Gold); }

        /// Whose fault this is, as far as anybody watching can tell.
        void Blame(Scuffle b, float weight)
        {
            if (!b.Told) { b.Told = true; Remember(b.Who, "hit", weight); }
            if (b.TheyBegan || Time.time < fistCallAt) return; if (!InPrison) Rap(Crime.Assault); fistCallAt = Time.time + 20;
            if (Random.value < 0.4f) Witnessed(b.Pos, 7, false);
        }

        // ---------- What it does to them ----------

        void Struck(Scuffle b, float dmg, FistHands.Move m, Vector3 dir, bool guard, bool hard)
        {
            var who = b.Who; b.Hp -= dmg; b.LastHit = Time.time; var pose = WoundPose.On(who); pose.Jolt(m == FistHands.Move.HookLeft ? Quaternion.Euler(0, 55, 0) * dir : m == FistHands.Move.HookRight ? Quaternion.Euler(0, -55, 0) * dir : dir, guard ? 0.3f : Mathf.Clamp(dmg / 12f, 0.5f, 1.5f));
            if (!guard)
            {
                var face = BodyParts.Of(who).Head; if (dmg > 11 && m != FistHands.Move.Body) { Gore.Hit(face - Vector3.up * 0.09f + who.transform.forward * 0.1f, dir, who.transform.position.y, 0.22f); if (Random.value < 0.5f || hard) Bruise.On(who).Hit(); }
                if (Random.value < 0.55f || hard) Cry(who, "hurt", 0.65f);
            }
            if (collar == b) { b.For -= 0.2f; }
            if (b.Hp <= 0) { Drop(b, dir, hard || dmg > 16 ? 0.75f : 0.45f); return; }
            if (guard) { b.GuardUntil = Mathf.Min(b.GuardUntil, Time.time + 0.25f); b.Push = dir * 0.5f; return; }
            if (b.Now != Scuffle.Do.Held) { b.Now = Scuffle.Do.Reel; b.Since = Time.time; b.For = Mathf.Clamp(dmg / 28f, 0.22f, 0.85f) * (hard ? 1.3f : 1); } b.Push = dir * Mathf.Clamp(dmg * 0.09f, 0.5f, 2.4f);
            // Had enough. The hot-headed ones never have.
            if (b.Hp < b.Full * Mathf.Lerp(0.62f, 0.05f, b.Temper) && b.Now != Scuffle.Do.Held) Yield(b);
        }

        void ShoveThem(Scuffle b, Vector3 dir, float power)
        {
            b.Push = dir * power; b.Now = Scuffle.Do.Reel; b.Since = Time.time; b.For = 0.55f; WoundPose.On(b.Who).Jolt(dir, 0.8f); Sfx("impactSoft_medium_001", 0.7f); b.Hp -= 1; b.LastHit = Time.time;
        }

        void Yield(Scuffle b)
        {
            b.Now = Scuffle.Do.Quit; b.Since = Time.time; b.For = 3.4f; b.Beaten = false; NpcLine(b.Who, Pick(Yields), 2.6f); WoundPose.On(b.Who).Arms = WoundPose.Hands.Up; Hands(b).Ready = false; Hands(b).Take(null); Won(b, 6);
        }

        void Won(Scuffle b, float xp) { TrainFight(xp + b.Skill * 14); Save.fightsWon++; if (!brawls.Exists(o => o != b && o.Up)) fistUpUntil = Time.time + 2.2f; }

        static FistHands Hands(Scuffle b) => FistHands.On(b.Who);

        void Drop(Scuffle b, Vector3 dir, float force)
        {
            if (b.Beaten) return; if (collar == b) collar = null; b.Beaten = true; b.Now = Scuffle.Do.Floor; b.Since = Time.time; b.UpAt = Time.time + Random.Range(13f, 22f); b.Hp = 0;
            var h = Hands(b); h.Now = FistHands.Move.None; h.Ready = false; h.Take(null); WoundPose.Off(b.Who); GunPose.On(b.Who).Crouch = 0; GunPose.On(b.Who).Strafe = false; cryAt = -9; Cry(b.Who, "die", 0.7f);
            Gore.Ragdoll(b.Who, BodyParts.Of(b.Who).Head, dir, force, 0.22f, true); StartCoroutine(Thud(b.Who)); Bruise.On(b.Who).Hit();
            Save.knockedOut++; Won(b, 12); Remember(b.Who, "beat", 1); Save.heat = Mathf.Min(100, Save.heat + (b.TheyBegan ? 0 : 1)); if (!b.TheyBegan) Witnessed(b.Pos, 6, false);
        }

        System.Collections.IEnumerator Thud(Avatar a) { yield return new WaitForSeconds(0.5f); if (a != null) Sfx("body_fall", 0.8f * Mathf.Clamp01(1.05f - (a.transform.position - YouAt).magnitude / 25)); }

        /// By the shirt, round, and away.
        void Throw()
        {
            var b = collar; if (b == null || Time.time < tookHoldAt + 0.18f) return; collar = null; fistMove = FistHands.Move.Throw; fistFrom = Time.time; fistFor = 0.62f; fistDone = true; fistUpUntil = Time.time + 9; fistWind = Mathf.Max(0, fistWind - 0.16f);
            StartCoroutine(BeenThrown(b));
        }

        System.Collections.IEnumerator BeenThrown(Scuffle b)
        {
            Sfx("punch_air_b", 0.5f); b.Now = Scuffle.Do.Fly; b.Since = Time.time; b.For = 9; yield return new WaitForSeconds(0.3f);
            if (b.Who == null || !brawls.Contains(b)) yield break;
            var way = (You.transform.forward * 0.75f + You.transform.right * 0.65f).normalized; b.Hp -= 9 + FitLevel * 1.4f; Blame(b, 0.5f); TrainFight(4); b.LastHit = Time.time;
            if (b.Hp <= 0) { Drop(b, way, 1.15f); yield break; }
            // Off their feet, but not out: down for a moment and back up.
            b.Push = Vector3.zero; b.Now = Scuffle.Do.Floor; b.Since = Time.time; b.UpAt = Time.time + Random.Range(2.4f, 3.6f); var h = Hands(b); h.Ready = false; h.Now = FistHands.Move.None; h.Take(null); WoundPose.Off(b.Who); GunPose.On(b.Who).Crouch = 0;
            Cry(b.Who, "hurt", 0.7f); Gore.Ragdoll(b.Who, BodyParts.Of(b.Who).Chest, way, 1.15f, 0.7f, true); StartCoroutine(Thud(b.Who));
        }

        void LetGoCollar(bool broke)
        {
            var b = collar; collar = null; if (b == null || b.Now != Scuffle.Do.Held) return; b.Now = Scuffle.Do.Square; b.NextAt = Time.time + (broke ? 0.1f : 0.6f); if (broke) { b.Now = Scuffle.Do.Shove; b.Since = Time.time; b.For = 0.5f; b.Landed = false; }
        }

        // ---------- What they do to you ----------

        void HitYou(Scuffle b, float dmg, FistHands.Move m, Makeshift arm)
        {
            var dir = Flat(YouAt - b.Pos).normalized; bool faces = Vector3.Dot(You.transform.forward, -dir) > 0.25f; var parts = BodyParts.Of(You.Look); fistUpUntil = Time.time + 9;
            if (m == FistHands.Move.Shove)
            {
                yourPush = dir * (fistBlock && faces ? 1 : 2.8f); reelUntil = Time.time + 0.4f; WoundPose.On(You.Look).Jolt(dir, 0.7f); Rig.KickBy(1.2f, Random.Range(-1f, 1f)); Sfx("impactSoft_medium_001", 0.75f); if (collar == b) LetGoCollar(false); return;
            }
            if (fistBlock && faces && fistWind > 0.04f && !Punching)
            {
                fistWind = Mathf.Max(0, fistWind - dmg * 0.012f); caughtAt = Time.time; Sfx("punch_block", 0.75f); Rig.KickBy(0.3f, Random.Range(-0.3f, 0.3f)); WoundPose.On(You.Look).Jolt(dir, 0.25f); yourPush = dir * 0.5f; dmg *= arm != null ? 0.4f : 0.1f; if (dmg < 1) return;
            }
            else { reelUntil = Time.time + (dmg > 13 ? 0.42f : 0.2f); fistMove = FistHands.Move.None; Sfx(arm != null ? arm.Kind.Hit : dmg > 13 ? "punch_big" : "punch", 0.9f); yourPush = dir * Mathf.Clamp(dmg * 0.08f, 0.4f, 1.8f); if (collar != null) LetGoCollar(true); }
            lastHurtAt = Time.time; Save.hp -= dmg; if (Shooting && !tourDies) Save.hp = Mathf.Max(Save.hp, 35);
            var c = hurt.color; c.a = Mathf.Min(0.3f, c.a + dmg * 0.014f); hurt.color = c; WoundPose.On(You.Look).Jolt(m == FistHands.Move.HookLeft ? Quaternion.Euler(0, 50, 0) * dir : dir, Mathf.Clamp(dmg / 12f, 0.4f, 1.3f)); Rig.KickBy(Random.Range(-1.6f, 0.6f), m == FistHands.Move.HookLeft ? 2.2f : m == FistHands.Move.HookRight ? -2.2f : Random.Range(-1f, 1f)); Cry(You.Look, "hurt", 0.5f);
            if (dmg > 10) { Save.eyeBruise = Mathf.Min(1, Save.eyeBruise + 0.25f); Bruise.On(You.Look).Set(Save.eyeBruise); if (Save.hp < 45) Gore.ScreenHit(Hud.Root, 0.15f); }
            if (Save.hp <= 1) Floored(b, dir);
        }

        /// Out cold on the sidewalk. You wake up where you fell, with a headache and everything still in your pockets.
        void Floored(Scuffle by, Vector3 dir)
        {
            if (dying) return; Save.hp = 1; dying = floored = true; firing = false; fistBlock = fistHeld = false; collar = null; Mine.Take(null); Mine.Ready = false; Mine.Now = FistHands.Move.None; Save.fightsLost++; Save.eyeBruise = 1; Bruise.On(You.Look).Set(1);
            Gore.Ragdoll(You.Look, BodyParts.Of(You.Look).Head, dir, 0.7f, 0.2f, true); StartCoroutine(Thud(You.Look)); if (by != null && by.Who != null) NpcLine(by.Who, Pick(Winners), 2.6f);
            foreach (var b in brawls) if (b.Up) { b.Now = Scuffle.Do.Talk; b.Since = Time.time; b.For = 1.8f; }
            StartCoroutine(WakeUp());
        }

        System.Collections.IEnumerator WakeUp()
        {
            var shade = Ui.Panel("Out cold", Hud.Root, new Color(0, 0, 0, 0)); shade.sprite = null; shade.raycastTarget = false; Ui.Stretch(shade.rectTransform);
            for (float t = 0; t < 2.6f; t += Time.deltaTime) { shade.color = new Color(0, 0, 0, Mathf.Clamp01((t - 1.5f) / 0.9f)); yield return null; }
            var at = YouAt; Gore.GetUp(You.Look, false); You.Place(at, You.transform.eulerAngles.y); if (StoryOn) { dying = floored = false; fistsOn = false; You.Look.Play("idle", true, true); StoryCaught("You got knocked out"); Destroy(shade.gameObject, 0.6f); yield break; } Save.minute += 25; Save.hp = 34; dying = floored = false; fistsOn = false; yourPush = Vector3.zero; You.Look.Play("idle", true, true);
            foreach (var b in brawls.ToArray()) if (!b.Beaten) Release(b, Scared.Doing.Watch, 0);
            for (float t = 0; t < 1.8f; t += Time.deltaTime) { float k = Mathf.Clamp01(t / 1.8f); shade.color = new Color(0, 0, 0, (1 - k) * (0.75f + 0.25f * Mathf.Cos(k * 16))); yield return null; }
            Destroy(shade.gameObject); Hud.Say("Ow. How long was I out?");
        }

        // ---------- Every frame ----------

        void Loose(Scuffle b) { if (collar == b) collar = null; if (b.Who != null && b.Who.TryGetComponent<FistHands>(out var h)) { h.Now = FistHands.Move.None; h.Ready = false; h.Take(null); } }

        /// Done with you. They go back to what they were doing, in whatever state they're in.
        void Release(Scuffle b, Scared.Doing how, float quiet)
        {
            brawls.Remove(b); if (b.Who == null) return; Loose(b); WoundPose.Off(b.Who); GunPose.On(b.Who).Crouch = 0; GunPose.On(b.Who).Strafe = false; b.Who.SetRate(1); if (b.Hold != null) b.Hold.Free(how, YouAt, quiet);
        }

        void ClearBrawls() { foreach (var b in brawls.ToArray()) { if (b.Who != null && b.Who.Limp) Gore.GetUp(b.Who); Release(b, Scared.Doing.Watch, 0); } fistsOn = false; }

        void FistTick(float dt)
        {
            if (You.Look == null) return; float now = Time.time; var mine = Mine;
            bool free = FistFree && !gunOut && !Hud.Busy; if (fistsOn && !free && !dying) { bool was = Hud.Busy; if (!was) LowerFists(); }
            if (fistsOn && now > fistUpUntil && !brawls.Exists(b => b.Up) && !Punching && !fistBlock && NearBag(3) == null) LowerFists();
            fistWind = Mathf.MoveTowards(fistWind, 1, dt * (fistBlock || Punching ? 0.05f : 0.2f + FitLevel * 0.012f));
            TriggerPunch();
            if (Punching) { if (!fistDone && now >= fistFrom + fistFor * 0.44f) PunchLands(); }
            else if (fistMove != FistHands.Move.None) { fistMove = FistHands.Move.None; if (fistNext != FistHands.Move.None && fistsOn) StartPunch(fistNext); }

            if (!dying && !You.Look.Limp)
            {
                bool holding = mine.Held != null; mine.Ready = fistsOn; mine.Tired = Mathf.Clamp01(1 - fistWind * 1.5f); mine.Shake = Mathf.MoveTowards(mine.Shake, 0, dt * 0.02f);
                if (gunOut && holding || InCar && holding) { mine.Take(null); }
                if (Punching) { mine.Now = fistMove; mine.T = (now - fistFrom) / fistFor; } else if (collar != null) { mine.Now = FistHands.Move.Hold; mine.T = 1; mine.On_ = collar.Who; } else if (fistsOn && fistBlock) { mine.Now = FistHands.Move.Block; mine.T = 1; } else if (now < liftFrom + 0.55f) { mine.Now = FistHands.Move.Lift; mine.T = (now - liftFrom) / 0.55f; } else mine.Now = FistHands.Move.None;
            }
            if (fistsOn) FaceThem(dt);
            for (int i = brawls.Count - 1; i >= 0; i--) if (i < brawls.Count) BrawlTick(brawls[i], dt);
            if (Save.eyeBruise > 0) { Save.eyeBruise = Mathf.Max(0, Save.eyeBruise - dt * ClockRates[Speed] / 2880f); if (now > bruiseAt) { bruiseAt = now + 5; Bruise.On(You.Look).Set(Save.eyeBruise); } }
        }

        float bruiseAt, liftFrom = -9;

        /// Hands up, you face whoever you're fighting, and the view leans their way a little.
        void FaceThem(float dt)
        {
            Avatar who = null; float best = 5.5f * 5.5f; var me = YouAt;
            foreach (var b in brawls) if (b.Up && b.Now != Scuffle.Do.Talk) { float d = Flat(b.Pos - me).sqrMagnitude; if (d < best) { best = d; who = b.Who; } }
            Mine.On_ = collar != null ? collar.Who : who ?? fistFor_;
            You.Cap = collar != null ? 0.9f : fistBlock ? 1.5f : Punching ? 2.0f : You.Run ? 99 : 2.7f;
            if (who == null) return; var to = Flat(who.transform.position - me); float yaw = Quaternion.LookRotation(to + Vector3.forward * 1e-4f).eulerAngles.y, off = Mathf.DeltaAngle(Rig.Yaw, yaw);
            if (Rig.LookedAgo > 0.35f && Mathf.Abs(off) < 100) Rig.Yaw += off * (1 - Mathf.Exp(-dt * (Rig.Eyes ? 3.4f : 1.8f)));
            if (!Rig.Eyes && best < 4.2f * 4.2f && !You.Run) { You.AimYaw = yaw; GunPose.On(You.Look).Strafe = true; }
        }

        /// In place of walking: knocked back, or stepping in behind a punch.
        bool FistMove(Vector3 drive, float dt)
        {
            if (yourPush.sqrMagnitude > 0.01f) { You.transform.position += You.Slide(yourPush * dt); yourPush *= Mathf.Exp(-dt * 6.5f); }
            if (Time.time < reelUntil && !Leaping) { if (!dying) You.Look.Play("idle", false, true); return true; }
            if (Punching && !fistDone && fistsOn && Mine.On_ != null)
            {
                var to = Flat(Mine.On_.transform.position - YouAt); float d = to.magnitude;
                float near = Mine.Held != null || fistMove == FistHands.Move.Shove ? 1.0f : 0.8f; if (d > near && d < 2.3f) You.transform.position += You.Slide(to / d * Mathf.Min(d - near, 3.1f * dt));
            }
            return false;
        }

        void Shift(Scuffle b, Vector3 step)
        {
            if (step.sqrMagnitude < 1e-9f) return; var t = b.Who.transform; var q = t.position + step; if (Abroad.Here != null) q.y += Abroad.Level(q.x, q.z, q.y + 0.4f) - Abroad.Level(t.position.x, t.position.z, t.position.y + 0.4f); if (GroundOk(q)) { t.position = q; return; }
            var x = new Vector3(step.x, 0, 0); var z = new Vector3(0, 0, step.z); if (GroundOk(t.position + x)) t.position += x; else if (GroundOk(t.position + z)) t.position += z;
        }

        void BrawlTick(Scuffle b, float dt)
        {
            if (b.Who == null) { brawls.Remove(b); return; }
            float now = Time.time, age = now - b.Since; var who = b.Who; var me = YouAt; var to = Flat(me - b.Pos); float d = to.magnitude; var toward = d > 0.02f ? to / d : who.transform.forward; var h = Hands(b); var pose = WoundPose.On(who);
            if (b.Now == Scuffle.Do.Floor)
            {
                if (now < b.UpAt) return; bool out_ = b.Beaten; if (out_ && d < 5 && now < b.UpAt + 25) return;        // not while you're standing over them
                Gore.GetUp(who); who.Play("standup", true, false); if (out_) { who.StartCoroutine(Hurting(who)); Release(b, Scared.Doing.Run, 5); return; }
                b.Now = Scuffle.Do.Square; b.NextAt = now + 0.9f; b.Since = now; if (b.Temper < 0.5f) Yield(b); return;
            }
            if (who.Limp) return;
            h.On_ = You.Look; h.Tired = 1 - Mathf.Clamp01(b.Hp / b.Full);
            if (b.Push.sqrMagnitude > 0.01f) { Shift(b, b.Push * dt); b.Push *= Mathf.Exp(-dt * 6); }
            Vector3 move = Vector3.zero; float speed = 0; bool face = true, strafe = true; FistHands.Move show = FistHands.Move.None; float st = 1; bool ready = true;
            bool yours = !dying && !InCar && InFightReach(d);
            switch (b.Now)
            {
                case Scuffle.Do.Talk:
                    ready = false; if (age > b.For) { Release(b, Scared.Doing.Watch, 0); return; } break;
                case Scuffle.Do.Quit:
                    ready = false; if (d < 4 && age > 0.6f) { move = -toward; speed = 1.6f; }
                    if (age > b.For) { Release(b, Scared.Doing.Run, 6); return; } break;
                case Scuffle.Do.Grip:
                    // They've got your wrist. A shove or a punch gets you out of it, or they let go to hit you.
                    show = FistHands.Move.Hold; st = 1; if (d > 0.85f) { move = toward; speed = 3.2f; } if (age > 0.25f && !(b.LastHit > b.Since)) reelUntil = Mathf.Min(reelUntil, now); You.Cap = 0.4f;
                    if (b.LastHit > b.Since || age > b.For) { b.Now = b.LastHit > b.Since ? Scuffle.Do.Reel : Scuffle.Do.Square; b.Since = now; b.For = 0.5f; b.NextAt = now + 0.2f; if (b.Temper < 0.3f) { Release(b, Scared.Doing.Call, 9); return; } } break;
                case Scuffle.Do.Reel:
                    if (age > b.For) { b.Now = Random.value < 0.3f + b.Skill * 0.5f ? Scuffle.Do.Guard : Scuffle.Do.Square; b.Since = now; b.GuardUntil = now + Random.Range(0.5f, 1.2f); b.NextAt = Mathf.Max(b.NextAt, now + Mathf.Lerp(0.7f, 0.15f, b.Skill)); } break;
                case Scuffle.Do.Held:
                    if (collar != b) { b.Now = Scuffle.Do.Square; break; }
                    // In your hands: dragged along in front of you, pulling at your wrists.
                    strafe = false; var spot = me + You.transform.forward * 0.72f; Shift(b, Flat(spot - b.Pos) * Mathf.Min(1, dt * 12)); show = FistHands.Move.Block; pose.Arch = Mathf.MoveTowards(pose.Arch, 0.35f, dt * 2);
                    if (age > b.For) { pose.Arch = 0; LetGoCollar(true); Sfx("punch_block", 0.5f); } break;
                case Scuffle.Do.Fly: strafe = false; break;
                case Scuffle.Do.Guard: case Scuffle.Do.Square:
                    if (b.Now == Scuffle.Do.Guard) { show = FistHands.Move.Block; if (now > b.GuardUntil) { b.Now = Scuffle.Do.Square; b.Since = now; } }
                    if (dying) break;
                    if (d > 16 || d > 7 && (now - b.LastHit > Mathf.Lerp(2, 9, b.Temper))) { if (d < 22) NpcLine(who, Pick(Gave), 2.4f); Release(b, Scared.Doing.Watch, 0); return; }
                    if (InCar || gunOut && !b.Beaten && d < 14 && b.Temper < 0.96f) { if (gunOut) { NpcLine(who, "Gun! Gun!", 2); Release(b, Scared.Doing.Run, 14); Alarm(me); } else Release(b, Scared.Doing.Watch, 0); return; }
                    float want = b.NextAt < now + 0.25f ? 0.98f : 1.55f + b.Mood * 0.35f;
                    if (d > want + 0.18f) { move = toward; speed = d > 3.4f ? 3.6f : 1.9f; } else if (d < want - 0.35f) { move = -toward; speed = 1.4f; } else { if (now > b.Flip) { b.Strafe = -b.Strafe; b.Flip = now + Random.Range(0.8f, 2.4f); } move = Vector3.Cross(Vector3.up, toward) * b.Strafe; speed = 0.75f + b.Skill * 0.4f; }
                    // Hands up when they see it coming. The good ones usually do.
                    if (b.Now == Scuffle.Do.Square && Punching && !fistDone && d < 1.8f && Mine.On_ == who && now - fistFrom < 0.12f && Random.value < (0.1f + b.Skill * 0.62f) * dt * 14) { b.Now = Scuffle.Do.Guard; b.Since = now; b.GuardUntil = now + Random.Range(0.4f, 0.9f); }
                    int busy = 0; foreach (var o in brawls) if (o != b && (o.Now == Scuffle.Do.Swing || o.Now == Scuffle.Do.Shove)) busy++;
                    if (yours && d < 1.3f && now > b.NextAt && busy == 0 && collar == null && now > reelUntil + 0.12f) { if (b.Left <= 0) b.Left = Random.value < 0.25f + b.Skill * 0.6f ? Random.Range(2, 4) : 1; NextSwing(b); }
                    break;
                case Scuffle.Do.Shove:
                    show = FistHands.Move.Shove; st = Mathf.Clamp01(age / b.For); if (st < 0.42f && d > 0.9f) { move = toward; speed = 2.6f; }
                    if (!b.Landed && st >= 0.44f) { b.Landed = true; if (d < 1.45f && yours) HitYou(b, 0, FistHands.Move.Shove, null); }
                    if (age > b.For) { if (b.OnlyShoves && b.Hp >= b.Full) { b.Now = Scuffle.Do.Talk; b.For = 2.6f; } else { b.Now = Scuffle.Do.Square; b.NextAt = now + 0.5f; } b.Since = now; }
                    break;
                case Scuffle.Do.Swing:
                    show = b.Move; st = Mathf.Clamp01(age / b.For); if (st < 0.44f && d > (h.Held != null ? 0.98f : 0.8f)) { move = toward; speed = 2.6f; }
                    if (!b.Landed && st >= 0.45f)
                    {
                        b.Landed = true; float reach = h.Held != null ? h.Held.Kind.Reach : 1.35f;
                        if (yours && d < reach && Vector3.Dot(who.transform.forward, toward) > 0.6f) { float dmg = (h.Held != null ? h.Held.Kind.Damage * 0.62f : PunchDamage(b.Move) * 0.72f) * Mathf.Lerp(0.7f, 1.35f, b.Skill) * (0.8f + b.Full / 220f); HitYou(b, dmg, b.Move, h.Held); if (h.Held != null && --h.Held.Left <= 0) { var a = h.Held; h.Lose(); a.Break(BodyParts.Of(You.Look).Head); } if (dying) return; }
                    }
                    if (age > b.For) { b.Since = now; if (--b.Left > 0 && d < 1.7f) NextSwing(b); else { b.Now = Scuffle.Do.Square; b.NextAt = now + Mathf.Lerp(1.9f, 0.75f, b.Skill) * Random.Range(0.7f, 1.4f); b.Mood = Random.value; } }
                    break;
            }
            if (d < 0.74f && b.Now != Scuffle.Do.Held && d > 0.01f) Shift(b, -toward * Mathf.Min(0.74f - d, dt * 2.4f));
            if (speed > 0) Shift(b, move * speed * dt);
            if (face && toward.sqrMagnitude > 0.5f) who.transform.rotation = Quaternion.Slerp(who.transform.rotation, Quaternion.LookRotation(toward), dt * 9);
            who.Play(speed > 2.8f ? "run" : speed > 0.2f ? "walk" : "idle", false, true); who.SetRate(speed > 0.2f && speed < 2.8f ? Mathf.Clamp(speed / 1.4f, 0.6f, 1.4f) : 1);
            var legs = GunPose.On(who); legs.Strafe = strafe; legs.Crouch = Mathf.MoveTowards(legs.Crouch, ready ? 0.12f : 0, dt); h.Ready = ready; h.Now = show; h.T = st;
        }

        static bool InFightReach(float d) => d < 3;

        void NextSwing(Scuffle b)
        {
            bool armed = Hands(b).Held != null; float roll = Random.value; b.Now = Scuffle.Do.Swing; b.Since = Time.time; b.Landed = false;
            b.Move = armed ? roll < 0.45f ? FistHands.Move.Swing : roll < 0.75f ? FistHands.Move.SwingBack : FistHands.Move.Overhead
                : b.Skill > 0.55f ? roll < 0.38f ? FistHands.Move.Jab : roll < 0.62f ? FistHands.Move.Cross : roll < 0.78f ? FistHands.Move.HookLeft : roll < 0.9f ? FistHands.Move.Body : FistHands.Move.Uppercut
                : roll < 0.45f ? FistHands.Move.HookRight : roll < 0.7f ? FistHands.Move.Cross : FistHands.Move.HookLeft;       // no idea, big swings
            b.For = (armed ? Hands(b).Held.Kind.Rate * 1.25f : PunchTime(b.Move)) * Mathf.Lerp(1.75f, 1.2f, b.Skill); Sfx("punch_air", 0.22f);
            if (!armed && b.Hp < b.Full * 0.55f && Random.value < 0.2f) { b.Now = Scuffle.Do.Shove; b.For = 0.55f; }
        }

        /// Back on their feet with a hand to the face.
        System.Collections.IEnumerator Hurting(Avatar a) { yield return null; if (a == null) yield break; var p = WoundPose.On(a); p.Limp = 0.5f; p.Droop = 0.5f; yield return new WaitForSeconds(14); if (a != null) WoundPose.Off(a); }
    }
}
