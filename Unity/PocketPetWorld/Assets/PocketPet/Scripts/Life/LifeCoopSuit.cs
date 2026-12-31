using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Two suits in one sky. Your friend sees yours the way you fly it, and you see theirs; you can lend them one if they
    /// haven't got their own; and a call, a Hound or a race you go to is one they can come to as well.
    public partial class Life
    {
        const int SuitSky = 500; Suit mateSuit; int mateSuitIs; Vector3 mateSuitAt, mateSuitV; float mateSuitYaw, mateSuitPitch, mateSuitBank, mateSuitHot, mateSuitHeard; int mateSuitWay; bool mateJoined; int suitLent;
        bool houndGuest => afterJoined && wingOn == AfterHound && Linked && Time.unscaledTime - houndHeard < 5; float houndHeard = -99, houndSendAt; Vector3 houndWants, houndWantsV; float houndWantsYaw; bool houndOnMate, houndOnMe; int afterDown;

        // ---------- What goes out ----------

        /// In place of a car or a plane: which suit, where, and how it hangs in the air.
        string SuitState()
        {
            if (!suitOn || suit == null || InMine) return null; var f = suitFly; int way = f.Now == SuitFlight.Way.Stand ? 0 : f.Now == SuitFlight.Way.Hover ? f.Locked ? 3 : 1 : 2;
            return "|" + (SuitSky + SuitIs) + "|" + F(f.Pos.x) + "|" + F(f.Pos.z) + "|" + F(f.Yaw) + "|" + F(f.Pos.y) + "|" + F(f.Pitch) + "|" + F(f.Bank) + "|" + F(f.Heat) + "|" + way;
        }

        /// Ten times a second, unreliably: the Hound you're both fighting. It thinks on the phone of whoever took the call.
        void SendHound()
        {
            if (!mateJoined || wingOn != AfterHound || hound == null || houndGuest) return; link.Send("J|hound|" + (int)houndNow + "|" + F(houndAt.x) + "|" + F(houndAt.y) + "|" + F(houndAt.z) + "|" + F(houndYaw) + "|" + F(houndVel.x) + "|" + F(houndVel.z) + "|" + F(houndHp / HoundFull) + "|" + (houndOnMate ? 1 : 0) + "|" + (hound.Air ? 1 : 0), false);
        }

        void SoulSay(Soul s, int by, Vector3 at) { if (Linked && (mateJoined || afterJoined)) link.Send("J|soul|" + souls.IndexOf(s) + "|" + by + "|" + F(at.x) + "|" + F(at.y) + "|" + F(at.z), true); }

        /// Would they like to come?
        void AskMate(int m) { if (Linked) link.Send("J|call|" + m + "|" + afterSeed + "|" + Mathf.Max(0, Save.hounds - 6), true); }

        // ---------- What comes in ----------

        void SuitTalk(string[] p)
        {
            if (p.Length < 2) return; switch (p[1])
            {
                case "call": if (p.Length >= 5) { int m = Pi(p[2]), seed = Pi(p[3]), down = Pi(p[4]); if (m == AfterPlane || !(m >= AfterFirst && m <= AfterLast || m >= RaceFirst && m < RaceFirst + Courses.Length)) break; int until = Mathf.RoundToInt(Time.unscaledTime) + 45; Notify("matecall" + seed, MateName, m >= RaceFirst ? "Race you. " + AfterOf(m).Name + "." : m == AfterHound ? "There's a Hound loose. Come and help!" : AfterOf(m).Sub + ". Come with me!", "Fly", () => ComeAlong(m, seed, down), 12, () => !WingsOn && Linked && Time.unscaledTime < until); } break;
                case "yes": mateJoined = true; if (WingsOn && wingOn >= RaceFirst) { raceMate = 0; if (raceUnder) link?.Send("J|here|0", true); } Hud.Say(MateName + " is coming.", Hud.Mint, 2.6f); break;
                case "off": mateJoined = false; raceMate = -1; foreach (var s in souls) if (s.By == 2) SoulBack(s); break;
                case "here": raceGo = 1; break;
                case "ring": break;
                case "time": if (p.Length >= 3) { raceMateTime = Pf(p[2]); if (WingsOn && wingOn >= RaceFirst) Hud.Say(MateName + ": " + Clock_(raceMateTime), Hud.Coral, 3); } break;
                case "lend": if (p.Length >= 3) { int k = Mathf.Clamp(Pi(p[2]), 1, 7); Notify("lend" + k, MateName, "I'm sending you a suit. Put it on and come up here.", "Send it", () => Borrow(k), 12, () => Linked && !suitOn); } break;
                case "soul": if (p.Length >= 7) SoulHeard(Pi(p[2]), Pi(p[3]), new Vector3(Pf(p[4]), Pf(p[5]), Pf(p[6]))); break;
                case "hit": if (p.Length >= 7 && hound != null && !houndGuest && wingOn == AfterHound) HoundHit(new Vector3(Pf(p[3]), Pf(p[4]), Pf(p[5])), Mathf.Clamp(Pf(p[2]), 0, 200), (HurtBy)Mathf.Clamp(Pi(p[6]), 0, 4)); break;
                case "hound": if (p.Length >= 12) HoundTold(p); break;
            }
        }

        void ComeAlong(int m, int seed, int down)
        {
            if (WingsOn || !Linked) return; if (!SuitCallable) Borrow(1); afterDown = down; StartAfter(m, seed, true); if (WingsOn) link.Send("J|yes|" + m, true); else afterJoined = false;
        }

        /// Somebody else's suit, until one of you goes home.
        void Borrow(int kind) { if (suitOn) return; SuitAway(); suitLent = kind; SuitIs = kind; suitMade = false; CallSuit(); }

        void Lend()
        {
            if (!Linked || mate == null) return; if (Save.suits.built.Count < 2) { link.Send("J|lend|" + SuitIs, true); Hud.Say("The Saltfire's twin is on its way to them.", Hud.Gold, 3); return; } var items = new List<RadialDial.Item>();
            foreach (int i in Save.suits.built) { int k = i; if (k != 5 && k != 6 && Built(k)) items.Add(new RadialDial.Item { Label = SuitKind.Of(k).Name, Icon = "airplane-arrival", Pick = () => { link?.Send("J|lend|" + k, true); Hud.Say(SuitKind.Of(k).Name + " is on its way to them.", Hud.Gold, 3); } }); } Hud.OpenDial("Lend " + MateName, items, new RadialDial.Options { Icon = "shield" });
        }

        void SoulHeard(int i, int by, Vector3 at)
        {
            if (i < 0 || i >= souls.Count || !WingsOn) return; var s = souls[i]; if (s.By == 3 || s.By == 1 && by == 1 && !afterJoined) return; if (s.By == 1 && wingHeld == s.A) wingHeld = null; if (s.A == null) s.A = Passerby(s.Look, s.At, s.Face);
            if (by == 1) { s.By = 2; s.Since = Time.time; if (mateSuit != null) { s.A.transform.SetParent(mateSuit.Grip, false); s.A.transform.localPosition = new Vector3(0, -0.92f, 0.47f); s.A.transform.localRotation = Quaternion.Euler(0, 180, 0); s.A.Play("idle", true, true); } return; }
            s.By = by == 3 ? 3 : 0; if (by == 3) s.At = at; SoulBack_(s, by == 3);
        }
        void SoulBack_(Soul s, bool safe) { int by = s.By; SoulBack(s); s.By = by; if (safe) { s.A.Play("victory", true, true); Sfx("jingle_skill", 0.2f); } }

        // ---------- The Hound, on the other phone ----------

        void HoundTold(string[] p)
        {
            if (!afterJoined || wingOn != AfterHound) return; houndHeard = Time.unscaledTime; var now = (HoundIs)Mathf.Clamp(Pi(p[2]), 0, (int)HoundIs.Dead); houndWants = new Vector3(Pf(p[3]), Pf(p[4]), Pf(p[5])); houndWantsYaw = Pf(p[6]); houndWantsV = new Vector3(Pf(p[7]), 0, Pf(p[8])); houndOnMe = p[10] == "1"; if (hound == null) return;
            if (now == HoundIs.Dead) { if (houndNow != HoundIs.Dead) HoundDies(hound.Middle); return; } if (houndNow == HoundIs.Dead) return; houndHp = Mathf.Max(1, Pf(p[9]) * HoundFull); if (now != houndNow) { if (now == HoundIs.Burst) houndRounds = 14; if (houndNow == HoundIs.Sleep && now != HoundIs.Sleep) HoundWakesUp(); HoundGo(now); } bool air = p[11] == "1"; if (hound.Air && !air) hound.Plant(); hound.Air = air;
        }

        /// It goes where the other phone says, and only what it does to you is worked out here.
        void HoundFollows(float dt, Vector3 me)
        {
            houndFor += dt; float k = 1 - Mathf.Exp(-dt * 9); houndAt = (houndAt - houndWants).sqrMagnitude > 400 ? houndWants : Vector3.Lerp(houndAt + houndWantsV * dt, houndWants, k); houndVel = houndWantsV; houndYaw = Mathf.LerpAngle(houndYaw, houndWantsYaw, k); var chest = me + Vector3.up * 1.2f; hound.Eye = hound.Gun = houndOnMe ? chest : mateSuit != null ? mateSuit.Middle : chest; float angry = 1 - houndHp / HoundFull; hound.Heat = Mathf.Lerp(0.35f, 1, angry);
            bool up = houndNow != HoundIs.Sleep; hound.Rest = Mathf.MoveTowards(hound.Rest, up ? 0 : 1, dt * 1.8f); hound.Low = Mathf.MoveTowards(hound.Low, up ? houndNow == HoundIs.Reel ? 0.75f : 0 : 1, dt * 3); hound.Jaw = Mathf.MoveTowards(hound.Jaw, houndNow == HoundIs.Leap || houndNow == HoundIs.Wake ? 1 : 0, dt * 4);
            if (houndNow == HoundIs.Burst && houndOnMe && houndRounds > 0) HoundFires(dt, chest, HoundSees(chest)); if (houndNow == HoundIs.Leap && hound.Air && !houndTouched && suitOn && (hound.Middle - chest).magnitude < 3) { houndTouched = true; var push = Flat(chest - houndAt).normalized; if (!SuitWound(22, SuitChest, houndAt - push * 3)) SuitThrow(push * 15 + Vector3.up * 7, 1); }
        }

        /// Whichever of you is closer.
        Vector3 HoundPrey(Vector3 me) { houndOnMate = mateJoined && wingOn == AfterHound && mateSuit != null && houndNow != HoundIs.Sleep && houndNow != HoundIs.Leap && (mateSuitAt - houndAt).sqrMagnitude < (me - houndAt).sqrMagnitude * 0.7f; return houndOnMate ? mateSuit.transform.position : me; }

        // ---------- Their suit ----------

        void MateSuitHeard(string[] p, int kind)
        {
            kind = Mathf.Clamp(kind, 1, 8); var at = new Vector3(Pf(p[12]), Pf(p[15]), Pf(p[13])); float since = Mathf.Clamp(Time.unscaledTime - mateSuitHeard, 0.05f, 1); if (mateSuit == null || mateSuitIs != kind) { MateSuitGone(); mateSuitIs = kind; mateSuit = Suit.Build(transform, at, Pf(p[14]), kind); mateSuit.Wear(); mateSuitV = Vector3.zero; PlayClip(AirSounds.Clip("suit_light"), Mathf.Clamp01(1 - (at - Rig.Cam.transform.position).magnitude / 200)); }
            else if ((at - mateSuitAt).sqrMagnitude < 100 * 100) mateSuitV = Vector3.Lerp(mateSuitV, (at - mateSuitAt) / since, 0.5f); else mateSuitV = Vector3.zero;
            mateSuitAt = at; mateSuitYaw = Pf(p[14]); mateSuitPitch = Pf(p[16]); mateSuitBank = Pf(p[17]); mateSuitHot = Pf(p[18]); mateSuitWay = p.Length > 19 ? Pi(p[19]) : 1; mateSuitHeard = Time.unscaledTime;
        }
        void MateSuitGone() { if (mateSuit == null) return; foreach (var s in souls) if (s.By == 2) { if (s.A != null) s.A.transform.SetParent(WingRoot, true); SoulBack(s); } Destroy(mateSuit.gameObject); mateSuit = null; }

        void MateSuitTick(float dt)
        {
            if (suitLent > 0 && !suitOn && !Linked) { suitLent = 0; SuitAway(); suitMade = false; } if (mateSuit == null) return; if (Time.unscaledTime - mateSuitHeard > 12) { MateSuitGone(); return; }
            var t = mateSuit.transform; var want = mateSuitAt + mateSuitV * Mathf.Min(Time.unscaledTime - mateSuitHeard, 0.4f); float k = 1 - Mathf.Exp(-dt * 8), v = mateSuitV.magnitude; t.position = (t.position - want).sqrMagnitude > 60 * 60 ? want : Vector3.Lerp(t.position + mateSuitV * dt, want, k); t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, mateSuitYaw, 0), k);
            var s = mateSuit; s.Now = mateSuitWay == 0 ? Suit.Pose.Stand : mateSuitWay == 2 ? Suit.Pose.Cruise : mateSuitWay == 3 ? Suit.Pose.Fall : Suit.Pose.Hover; s.Heat = mateSuitHot; s.Pace = mateSuitWay == 1 ? 0 : v; s.Climb = Mathf.Lerp(s.Climb, mateSuitPitch, k); s.Side = Mathf.Lerp(s.Side, mateSuitBank, k); s.Lean = mateSuitWay == 1 ? Mathf.Clamp(Vector3.Dot(mateSuitV, t.forward) * 1.7f, -22, 40) : 0; s.Thrust = Mathf.MoveTowards(s.Thrust, mateSuitWay == 2 ? 0.9f : mateSuitWay == 1 ? 0.55f : 0, dt * 3); s.Open = Mathf.MoveTowards(s.Open, mateSuitWay >= 2 ? 1 : mateSuitWay == 1 ? 0.5f : 0, dt * 3); s.Carry = souls.Exists(q => q.By == 2) ? 1 : 0; s.Dark = FlyDark; s.Tick(dt);
        }
    }
}
