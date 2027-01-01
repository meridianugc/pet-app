using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The prison break: one of your own is doing time in Red Mesa. Blow the yard wall while everybody's out there; come up through the
    /// laundry drain at two in the morning with lock picks; or walk in the front in uniform and sign for them. What they buried before they
    /// went in is yours to split, and they never charge you again. It works from the other side too: call the crew from the prison phone and
    /// be in the yard when the wall goes.
    public partial class Life
    {
        internal const int BreakScore = 8;
        static readonly Vector3 BreakWall = new Vector3(-738, 0, -478), BreakDrain = new Vector3(-690, 0, -362);
        const float YardHoleX = 12; const int CrewPrice = 25000;
        bool penGuest, breakFull, breakBlown, breakDrain, breakSigned, breakUniform, breakArmed, breakOutOnce, breakSelf, selfHole; int breakPalState, breakWas; float breakFuse, breakFight = -1, selfFuse = -1, breakSaid = -99; Hour breakHour; Avatar breakPal, gateCop; GameObject breakProps, breakGrate, breakHoleOut, breakHoleIn, breakCharge;

        bool BreakRun => ScoreOn && sc == BreakScore && !breakSelf;
        bool BreakInside => penGuest && pen != null && ShopIn == pen;
        /// Which of the ten is in there, or -1. The first time it's whoever drove you last; after that, somebody always gets unlucky.
        int InsideNow
        {
            get
            {
                if (Save.heldHand >= 0) return Save.heldHand; var s = Score(BreakScore); if (s.told < 0 || s.bag > 0 || s.times > 0 && Save.day - s.doneDay < 7 && s.doneDay <= Save.day) return -1;
                int who = s.times == 0 ? Mathf.Max(0, Score(BreakScore - 1).driver) : (Save.day * 3 + s.times) % ScoreHand.All.Length; for (int i = 0; i < Save.scores.Count; i++) if (Save.scores[i].planned && (Save.scores[i].driver == who || Save.scores[i].partner == who)) { who = (who + 1) % ScoreHand.All.Length; i = -1; } return Save.heldHand = who;
            }
        }
        /// Everybody who does this job and isn't behind bars.
        int[] FreeHands(ScoreHand.Job j) { int held = InsideNow; return Array.FindAll(ScoreHand.Of(j), i => i != held); }
        /// Somebody you got out works for nothing.
        float CutOf(int hand) => Save.owesYou.Contains(hand) ? 0 : ScoreHand.All[hand].Cut;
        string PalName => ScoreHand.All[Mathf.Max(0, Save.heldHand)].Name;

        ScorePlan BreakPlan() => new ScorePlan
        {
            Place = "Red Mesa Correctional", Job = "the Red Mesa break", From = "A collect call",
            Tip = "You have a collect call from an inmate at Red Mesa. ...Hey. It's me. Block A, cell four. I can't talk long. Before they picked me up I buried something, and I'm the only one who knows where. Come see me. Visiting's nine to five.",
            CaseHint = "Case it first: the yard wall round the south side, the towers, the drain behind the north wall, the truck gate, and go in to visit your friend.", TalkTold = "a hole in a prison",
            Shots = new[] { "The yard wall", "The towers", "The drain", "The truck gate", "Your friend" }, Gear = new[] { 16000, 9000, 12000 }, WayName = new[] { "Yard time", "Laundry night", "Transfer papers" }, WayArt = new[] { "bomb", "crescent-moon", "handshake" },
            GearWhat = new[] { "a charge big enough for a prison wall and two pairs of earplugs", "a crowbar, lock picks and shoes that don't squeak", "two uniforms, a clipboard and a very good signature" },
            With = new[] { ScoreHand.Job.Muscle, ScoreHand.Job.Hacker, ScoreHand.Job.Face }, When = new[] { "between one and half past five, while they're in the yard", "between one and four in the morning", "in visiting hours, nine to five" },
            Opener = new[] { "Round the south side. They're all in the yard. Knock loudly.", "The drain's behind the north wall. I'll loop their cameras.", "Marshals don't smile. Practice not smiling." },
            Time = way => way == 0 ? Save.minute >= 13 * 60 && Save.minute < 17 * 60 + 30 : way == 1 ? Save.minute >= 60 && Save.minute < 4 * 60 : Save.minute >= 9 * 60 && Save.minute < 17 * 60, Front = () => Town.PrisonGate, Wait = () => new Vector3(-790, 0, -430), WaitYaw = 270,
            Start = way => way == 0 ? BreakWall + Vector3.back * 3 : way == 1 ? BreakDrain + Vector3.forward * 2.2f : Town.PrisonGate,
            Snoop = () => BreakInside, Around = () => BreakInside || ShopIn == null && OffWalls(You.transform.position) < 60, Spot = BreakShot, CanSee = BreakSees, Model = BreakModel,
        };

        static float OffWalls(Vector3 p) { var w = Town.PrisonWalls; return new Vector2(PocketPet.Num.Max(w.xMin - p.x, 0, p.x - w.xMax), PocketPet.Num.Max(w.yMin - p.z, 0, p.z - w.yMax)).magnitude; }
        (Vector3 at, float reach) BreakShot(int n) => n == 0 ? (BreakWall + Vector3.up * 3, 42) : n == 1 ? (new Vector3(Town.PrisonWalls.xMin, 11, Town.PrisonWalls.yMin), 70) : n == 2 ? (BreakDrain + Vector3.up * 0.9f, 18) : n == 3 ? (new Vector3(Town.PrisonWalls.xMin, 3.2f, -420), 45) : (breakPal != null ? breakPal.transform.position + Vector3.up * 1.3f : Vector3.zero, 9);
        bool BreakSees(int n, Vector3 eye) { if (n == 4) return BreakInside && breakPal != null; if (ShopIn != null) return false; var w = Town.PrisonWalls; return n == 0 ? eye.z < w.yMin : n == 1 ? eye.x < w.xMin || eye.z < w.yMin : n == 2 ? eye.z > w.yMax : eye.x < w.xMin; }

        // ---------- The building, for people who can leave ----------

        /// Put together a piece at a time while you're near the walls, with everybody in it, and taken down when you've gone.
        void BreakRoomTick()
        {
            bool free = !cuffed && !trying && !InLockup && !InPrison && Save.jail == ""; var me = You.transform.position; bool near = free && Abroad.Here == null && (BreakInside || ShopIn == null && !Underground && OffWalls(InCar ? MePos : me) < 110);
            if (penGuest && !near) { GuestGone(); } if (!near) { if (breakProps != null) { Destroy(breakProps); breakProps = breakGrate = breakHoleOut = null; } return; }
            if (breakProps == null) BreakProps();
            if (pen == null) { penGuest = true; breakFull = false; pen = StartRoom("prison", true); }
            if (!penGuest) return; if (pen.Unfinished) { var clock = System.Diagnostics.Stopwatch.StartNew(); double room = Shooting ? 12 : 2; do pen.BuildSome(); while (pen.Unfinished && clock.Elapsed.TotalMilliseconds < room); return; }
            if (!breakFull) { breakFull = true; breakHour = hourWas = HourOf(Save.minute); FillPrison(); GuestDoors(true); pen.Tunnel(1, breakDrain); gateCop = Avatar.Spawn(pen.transform, "Casual3_Male", 2, 1, 102, 102, "Officer Tully"); gateCop.transform.SetPositionAndRotation(pen.P0(50.6f, 0, 27.45f), Quaternion.Euler(0, 180, 0)); ArmyKit.Hat(gateCop, ArmyKit.Police); gateCop.Play("idle", false, true); }
            NeedPal(); if (!BreakInside) { if (ShopIn == null && !InCar) GuestDoor(me); return; }
            // The day goes on in there whoever's watching.
            float dt = Time.deltaTime; pen.GateTick(dt); var h = HourOf(Save.minute); if (h != breakHour) { breakHour = hourWas = h; Sfx("impactBell_heavy_000", 0.6f); GuestDoors(false); } PenHours(); foreach (var c in cons) ConTick(c, dt); if (!ScoreOn) GuestVisit(me);
        }

        void GuestDoors(bool now) { bool open = breakHour != Hour.Night; for (int i = 0; i < 8; i++) if (i != Workplace.MyCell || breakPalState == 0) pen.SetGate(pen.Gates[i], open && i != Workplace.MyCell, now); pen.SetGate(pen.YardGate, Save.minute >= 8 * 60 && Save.minute < 18 * 60, now); if (now) pen.SetGate(pen.FreeGate, false, true); }

        void GuestGone() { penGuest = breakFull = false; ClearBrawls(); EmptyPrison(); if (gateCop != null) Destroy(gateCop.gameObject); gateCop = null; if (breakPal != null && breakPalState == 0) { Destroy(breakPal.gameObject); breakPal = null; } breakHoleIn = null; if (pen != null) { if (ShopIn == pen) ShopIn = null; TakeDown(ref pen); } }

        void GuestIn(Vector3 at, float yaw) { StepInto(pen, at, yaw); breakArmed = false; jobTrail.Clear(); jobTrail.Add(Flat(at)); }
        void GuestOut(Vector3 at, float yaw) { if (ScoreOn) ClearFoes(); ShopIn = null; if (breakPal != null && breakPalState == 1 && crewRoot != null) breakPal.transform.SetParent(crewRoot.transform, true); StepOutside(at, yaw); Rig.Bounds = Town.CamBounds; breakArmed = false; jobTrail.Clear(); jobTrail.Add(Flat(You.transform.position)); }

        /// From the outside: the visitors' door, and any hole you've made.
        void GuestDoor(Vector3 me)
        {
            bool uniform = BreakRun && jobWay == 2; float door = Flat(me - new Vector3(-766.9f, 0, -411)).magnitude;
            if (door < 1.3f && !cuffed && Save.wanted == 0 && (!ScoreOn || uniform))
            {
                if (Save.minute >= 9 * 60 && Save.minute < 17 * 60) { Sfx("prison_door", 0.5f); GuestIn(pen.P0(50.2f, 0, 25.5f), 270); if (uniform) NpcLine(crewPartner, "Not smiling. Are you smiling?", 2.6f); } else if (Time.time > breakSaid + 9) { breakSaid = Time.time; Hud.Say("Visiting's nine to five.", Hud.Gold, 3); } return;
            }
            if (breakHoleOut != null && Flat(me - BreakWall).magnitude < 1.5f) { GuestIn(pen.P0(YardHoleX, 0, 1.9f), 0); return; }
            if (breakDrain && Flat(me - BreakDrain).magnitude < 1.7f) { Sfx("impactSoft_medium_001", 0.5f); GuestIn(pen.P0(39.9f, 0, 40.4f), 180); }
        }

        /// And from the inside. The door only works once you've stepped away from it.
        void GuestLeaves(Vector3 me)
        {
            var l = me - pen.O; bool gate = l.x > 51.0f && l.z > 22 && l.z < 28, hole = breakHoleIn != null && Mathf.Abs(l.x - YardHoleX) < 1.3f && l.z < 1.1f, drain = breakDrain && Flat(me - pen.TunnelAt).magnitude < 1.0f;
            if (!gate && !hole && !drain) { if (l.x < 50.6f || l.z < 22) breakArmed = true; return; } if (!breakArmed) return; if (gate) { Sfx("prison_door", 0.5f); GuestOut(Town.PrisonGate, Town.PrisonGateYaw); } else if (hole) GuestOut(BreakWall + Vector3.back * 1.9f, 180); else GuestOut(BreakDrain + Vector3.forward * 2.2f, 0);
        }

        void GuestVisit(Vector3 me)
        {
            GuestLeaves(me); if (!BreakInside || breakPal == null || Flat(breakPal.transform.position - me).magnitude > 4.2f || Time.time < breakSaid + 14) return; breakSaid = Time.time; breakPal.LookAt = You.Head; NpcLine(breakPal, new[] { "You came. Next time bring a file. Or a truck.", "Yard's one to six. The south wall's older than it looks.", "Walt dug a drain behind the dryers. He never got to use it.", "The one on the desk signs anything with a stamp on it." }[UnityEngine.Random.Range(0, 4)], 4);
        }

        /// Whoever's inside, where they'd be right now: at the bars for a visit, in the yard, or asleep in A4.
        void NeedPal()
        {
            if (breakPal != null || breakPalState != 0 || InsideNow < 0 || breakSelf || !breakFull) return; var h = ScoreHand.All[Save.heldHand]; breakPal = Avatar.Spawn(pen.transform, h.Body.StartsWith("Suit") ? h.Body.Replace("Suit", "Casual3") : h.Body, h.Skin, h.Hair, 110, 110, h.Name); breakPal.Play("idle", false, true); int way = BreakRun ? jobWay : -1; PalWaits(way);
        }
        void PalWaits(int way)
        {
            var t = breakPal.transform; breakPal.Body.localRotation = Quaternion.identity; if (way == 0) t.SetPositionAndRotation(pen.P0(17.4f, 0, 6.2f), Quaternion.Euler(0, 220, 0)); else if (way == 2) t.SetPositionAndRotation(pen.P0(26, 0, 25.5f), Quaternion.Euler(0, 90, 0));
            else if (way == 1 || breakHour == Hour.Night) { t.SetPositionAndRotation(pen.P0(Workplace.MyCell * 3 + 0.55f, 0.58f, 40.75f), Quaternion.Euler(0, 180, 0)); breakPal.Body.localRotation = Quaternion.Euler(-90, 0, 0); } else { t.SetPositionAndRotation(pen.P0(47.9f, 0, 24.4f), Quaternion.Euler(0, 70, 0)); HandsOf(breakPal).Set(PocketPet.Gesture.Kind.Arms); }
        }

        // ---------- The job ----------

        void BreakJob(float dt, Vector3 me, bool inside)
        {
            if (pen == null || pen.Unfinished || !breakFull) { if (jobT % 12 < dt && Flat(me - Plan.Start(jobWay)).magnitude < 12) Hud.Say("Wait for it.", Hud.Gold, 2); return; }
            if (jobWay == 2 && !breakUniform) { breakUniform = true; You.Look.Rebuild(Save.body, Save.skin, Save.hair, 102, 102, 105, 1, 0); You.Hands?.Restart(); ArmyKit.Hat(You.Look, ArmyKit.Police); if (crewPartner != null) { crewPartner.Rebuild(crewPartner.Model, Hand1.Skin, Hand1.Hair, 102, 102, 105, 1, 0); ArmyKit.Hat(crewPartner, ArmyKit.Police); HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.Clipboard); } }
            if (breakPal != null && breakPalState == 0 && !breakOutOnce) { breakOutOnce = true; PalWaits(jobWay); }
            if (breakFuse > 0) BreakFuseBurns(dt); if (breakFight > 0 && (breakFight -= dt) <= 0) { breakFight = -1; PenFights(); }
            if (breakPalState == 1 && breakPal != null) PalFollows(dt, me);
            if (!inside)
            {
                if (breakPalState == 1 && !JobGot && breakPal != null && Flat(breakPal.transform.position - me).magnitude < 9) { jobBag = 380000 + 40000 * Mathf.Min(4, SC.times); jobTaken++; } if (JobGot) return;
                if (jobWay == 0 && !breakBlown && breakFuse <= 0 && Flat(me - BreakWall).magnitude < 2.6f && HoldFor(dt, 2.2f, "bomb", "lock_pick")) BreakCharge(); else if (jobWay == 1 && !breakDrain && Flat(me - BreakDrain).magnitude < 2.4f && HoldFor(dt, HasShot(2) ? 2.4f : 5, "wrench", "lock_pick")) DrainOpens(); return;
            }
            GuestLeaves(me); if (!BreakInside || breakPal == null) return; float pal = Flat(breakPal.transform.position - me).magnitude;
            if (jobWay == 1 && !jobAlarm) Creep(dt, me);
            if (breakPalState == 1) { if (jobT % 11 < dt) Hud.Say(jobWay == 0 ? "Back through the wall." : jobWay == 1 ? "Back to the laundry. Quietly." : "Out the way we came.", Hud.Mint, 2.6f); return; }
            if (jobWay == 0 || jobWay == 2 && jobAlarm) { if (pal < 7) { NpcLine(breakPal, jobWay == 0 ? "I said come VISIT!" : "That was your plan? THAT was your plan?", 2.8f); PalFree(); } else if (jobT % 8 < dt) Hud.Say(PalName + ". In orange, with their hands over their ears.", Hud.Gold, 2.6f); return; }
            if (jobWay == 2) { SignForThem(me); return; }
            var door = pen.P0(Workplace.MyCell * 3 + 1.5f, 0, 37.2f); if (Flat(me - door).magnitude > 1.7f) { if (jobT % 13 < dt) Hud.Say("Block A, the fourth door along.", Hud.Gold, 3); return; } if (!HoldFor(dt, HasShot(4) ? 3.2f : 6, "key", "lock_pick")) return;
            breakPalState = 1; pen.SetGate(pen.Gates[Workplace.MyCell], true); Sfx("lock_open", 0.8f); Sfx("prison_door", 0.25f); breakPal.Body.localRotation = Quaternion.identity; breakPal.transform.SetPositionAndRotation(pen.P0(Workplace.MyCell * 3 + 1.5f, 0, 39.6f), Quaternion.Euler(0, 180, 0)); NpcLine(breakPal, "I was having the nicest dream. You weren't in it.", 3); PalFree();
        }

        void PalFree() { breakPalState = 1; if (breakPal == null) return; HandsOf(breakPal).Set(PocketPet.Gesture.Kind.None); breakPal.LookAt = null; Sfx("jingle_skill", 0.4f); Buzz(); }

        /// The same way you went, a few steps behind your partner.
        void PalFollows(float dt, Vector3 me)
        {
            var t = breakPal.transform; var p = Flat(t.position); var you = Flat(me); if ((p - you).magnitude > 40) { t.position = new Vector3(you.x, me.y, you.z) - You.transform.forward * 0.8f; return; } if (InCar || (p - you).magnitude < 2.3f) { breakPal.Play("idle", false, true); return; }
            int near = 0; float d = 1e9f; for (int i = 0; i < jobTrail.Count; i++) { float q = (jobTrail[i] - p).sqrMagnitude; if (q <= d) { d = q; near = i; } } var go = jobTrail.Count == 0 ? you : jobTrail[Mathf.Min(jobTrail.Count - 1, near + 1)]; if (BreakInside && d > 1 && jobTrail.Count > 0) go = jobTrail[near];
            var step = go - p; float far = step.magnitude, pace = (p - you).magnitude > 5 ? 4.7f : 2.8f; if (far < 0.05f) { breakPal.Play("idle", false, true); return; } var to = p + step / far * Mathf.Min(far, pace * dt); to.y = ShopIn != null ? me.y : Town.GroundY(to.x, to.z, t.position.y); t.position = to; t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(step), 500 * dt); breakPal.Play(pace > 4 ? "run" : "walk", false, true);
        }

        // ---------- Loud: the wall ----------

        void BreakCharge()
        {
            breakFuse = 4.5f; var k = new Kit(); var wrap = Shapes.Mat(Shapes.Hex("#C8B98E"), 0.2f); for (int i = 0; i < 6; i++) k.Box(wrap, new Vector3((i % 3 - 1) * 0.13f, i / 3 * 0.19f, 0), new Vector3(0.11f, 0.17f, 0.1f), 0, 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#17191C"), 0.4f), new Vector3(0, 0.1f, -0.06f), new Vector3(0.2f, 0.12f, 0.03f), 0, 0.5f, true, true); k.Tube(Shapes.Glow(Shapes.Hex("#FF2E20")), new Vector3(0.05f, 0.12f, -0.07f), new Vector3(0.05f, 0.12f, -0.09f), 0.011f, 8);
            breakCharge = k.Build(breakProps.transform, "Charge", false, true); breakCharge.transform.position = BreakWall + new Vector3(0, 1.0f, -0.4f); NpcLine(crewPartner, "Back! Way back! It's a big one!", 2.6f);
        }

        void BreakFuseBurns(float dt)
        {
            int was = (int)(breakFuse / 0.5f); breakFuse -= dt; if ((int)(breakFuse / 0.5f) != was) Sfx("ui_click_002", 0.6f); if (breakFuse > 0) return; if (breakCharge != null) Destroy(breakCharge); breakCharge = null; WallGoes(); if (Flat(You.transform.position - BreakWall).magnitude < 5) { Hurt(24, BreakWall); Haptics.Hit(1); }
            // Counting the towers told you how long it takes a man to put his coffee down.
            Alarm(100 + (HasShot(3) ? 15 : 0) - 8 * Mathf.Min(4, SC.times)); jobGuardAt = 999; breakFight = HasShot(1) ? 9 : 4; Mask(true); NpcLine(crewPartner, "KNOCK KNOCK!", 2.2f);
        }

        void WallGoes()
        {
            breakBlown = true; var at = BreakWall + Vector3.up * 1.3f; if (ShopIn == null) { Blast(at); Puff(at + Vector3.back * 0.6f); } if (breakProps != null) breakHoleOut = WallHole(breakProps.transform, BreakWall + Vector3.back * 0.29f, 180);
            if (pen != null) { var g = new GameObject("Hole in the yard"); g.transform.SetParent(pen.transform, true); breakHoleIn = g; WallHole(g.transform, pen.P0(YardHoleX, 0, 0.02f), 0); if (ShopIn == pen) { var p = pen.P0(YardHoleX, 1.4f, 0.6f); Blast(p); Puff(p); } foreach (var c in cons) if (!c.Guard && c.Look != null && (c.Look.transform.position - pen.P0(YardHoleX, 0, 0)).magnitude < 26) Scared.Start(c.Look, Scared.Doing.Freeze, pen.P0(YardHoleX, 0, 0), c.Look.transform.position, 7); }
        }

        /// A wall with a bite out of it: broken edges, bent steel, a heap on the ground, and the light from the other side.
        static GameObject WallHole(Transform parent, Vector3 foot, float yaw)
        {
            var g = new GameObject("Hole"); var k = new Kit(); var con = PocketPet.Surf.Get("concrete", "#A79E90") ?? Look.Concrete(0.3f); var raw = PocketPet.Surf.Get("concrete", "#7D766B") ?? con; var bar = Shapes.Mat(Shapes.Hex("#6B4230"), 0.45f); var sky = Shapes.Glow(Shapes.Hex("#B9CBD6")); var ground = Shapes.Glow(Shapes.Hex("#A8906E")); const int n = 18; void Q(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { k.Quad(m, a, b, c, d, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, d, c, b, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            Vector3 E(int i, float grow, float z) { float a = Mathf.PI * i / (n - 1), r = (1.25f + 0.16f * Mathf.Sin(i * 4.7f) + 0.1f * Mathf.Sin(i * 9.1f)) * grow; return new Vector3(Mathf.Cos(a) * r, Mathf.Max(0.02f, Mathf.Sin(a) * r * 1.9f), z); }
            for (int i = 0; i + 1 < n; i++)
            {
                Vector3 a = E(i, 1, 0.012f), b = E(i + 1, 1, 0.012f), c = new Vector3(0, 0.95f, 0.012f), low = new Vector3(a.x, 0.95f, 0.012f), low2 = new Vector3(b.x, 0.95f, 0.012f); if (a.y > 0.95f && b.y > 0.95f) Q(sky, low, low2, b, a);
                Vector3 da = new Vector3(a.x, Mathf.Min(a.y, 0.95f), 0.013f), db = new Vector3(b.x, Mathf.Min(b.y, 0.95f), 0.013f); Q(ground, new Vector3(a.x, 0.02f, 0.013f), new Vector3(b.x, 0.02f, 0.013f), db, da);
                // The rim: lumps of the wall, no two alike.
                float s = 0.16f + 0.09f * Mathf.Abs(Mathf.Sin(i * 3.3f)); k.Box(i % 3 == 0 ? raw : con, (E(i, 1.05f, 0.05f) + E(i + 1, 1.05f, 0.05f)) / 2, new Vector3(s * 1.5f, s, 0.16f), Quaternion.Euler(i * 23 % 40 - 20, i * 31 % 50 - 25, i * 47 % 90), Vector2.one, true, true);
                if (i % 3 == 1) { var p = E(i, 1.02f, 0.04f); var q = p * 0.82f + new Vector3(0, 0, 0.22f + i % 4 * 0.05f); k.Tube(bar, p, q, 0.012f, 6); k.Tube(bar, q, q + new Vector3(0.05f, -0.14f, 0.1f), 0.012f, 6); }
            }
            for (int i = 0; i < 34; i++) { float r = 0.09f + i * 37 % 11 * 0.022f, x = (i * 53 % 100 / 100f - 0.5f) * 3.6f, z = 0.25f + i * 29 % 100 / 100f * 1.5f; if (Mathf.Abs(x) < 0.7f && r > 0.16f) x += x < 0 ? -0.9f : 0.9f; k.Box(i % 2 == 0 ? con : raw, new Vector3(x, r * 0.35f, z), new Vector3(r * 1.4f, r, r * 1.1f), Quaternion.Euler(i * 17 % 60, i * 71 % 360, i * 13 % 50), Vector2.one, true, true); }
            k.Build(g.transform, "Rubble", false, true); g.transform.SetPositionAndRotation(foot, Quaternion.Euler(0, yaw, 0)); g.transform.SetParent(parent, true); return g;
        }

        /// They've put the coffee down. Every guard you were walking past is somebody you're now in a fight with.
        void PenFights()
        {
            if (pen == null || !BreakRun) return; for (int i = cons.Count - 1; i >= 0; i--) { var c = cons[i]; if (!c.Guard || c.Look == null || c.Look.Limp) continue; var at = c.Look.transform.position; at.y = 0; cons.RemoveAt(i); Destroy(c.Look.gameObject); var f = SpawnFoe(0, at, 4, 60, true, 102, 102, c.Name); f.Body.transform.SetParent(pen.transform, true); ArmyKit.Hat(f.Body, ArmyKit.Police); } nearCon = null;
            foreach (var c in cons) if (!c.Guard && c.Look != null && UnityEngine.Random.value < 0.4f) { NpcLine(c.Look, Pick(new[] { "Is that for ME?", "Best yard time EVER!", "Take me with you! I bake!" }), 3); break; }
        }

        // ---------- Quiet: the drain ----------

        void DrainOpens() { breakDrain = true; if (breakGrate != null) breakGrate.SetActive(false); if (pen != null) pen.Tunnel(1, true); Sfx("metal_hit", 0.6f); NpcLine(crewPartner, Hand1.Skill > 0.8f ? "Cameras are watching last Tuesday. Ladies and gentlemen first." : "Cameras are... mostly off. Mostly.", 3.4f); }

        /// A guard who sees you takes a moment to believe it. Low down, they see half as far.
        void Creep(float dt, Vector3 me)
        {
            float far = (crouched ? 4.5f : 8.5f) - 1.5f * Hand1.Skill; var g = Watching(me, far); if (g == null) { jobSeen = Mathf.Max(0, jobSeen - dt * 0.6f); return; } bool first = jobSeen <= 0; jobSeen += dt * (Flat(g.Look.transform.position - me).magnitude < 3 ? 2 : 1); if (first) Hud.Say("Somebody's looking this way.", Hud.Coral, 1.4f);
            if (jobSeen > 1.2f) { NpcLine(g.Look, "Hey! HEY! We've got one OUT!", 2.6f); Alarm(75); jobGuardAt = 999; breakFight = 1.6f; Sfx("prison_door", 0.9f); }
        }

        // ---------- In uniform: sign here ----------

        void SignForThem(Vector3 me)
        {
            if (jobTalking) return; if (breakSigned) { if (breakPal != null && breakPalState == 0) PalWalksUp(); return; } if (gateCop == null) return; if (Flat(me - gateCop.transform.position).magnitude > 2.9f) { if (jobT % 12 < Time.deltaTime) Hud.Say("The desk.", Hud.Gold, 2); return; }
            JobButton("speech-balloon", () => { jobTalking = true; gateCop.LookAt = You.Head; NpcLine(crewPartner, "Prisoner transfer. We've got the paperwork and no time.", 3.4f); StartCoroutine(Ask(0)); }, 0, Hud.Gold);
        }
        static readonly (int photo, string ask, string right, string wrongA, string wrongB)[] BreakQuiz =
        {
            (4, "\"Transfer, huh. Nobody tells the desk. Who am I calling up, and from where?\"", "Block A, cell four", "Block B, cell nine", "The infirmary"),
            (1, "\"You'd have come in past the towers. How many of them have a man in?\"", "All four", "Just the two", "There are towers?"),
            (3, "\"Last one. I have to write down where your vehicle is.\"", "By the truck gate", "In the laundry", "It's more of a bicycle"),
        };
        void TullySigns() { breakSigned = true; Sfx("prison_door", 0.7f); }
        /// Down the yellow line, in no hurry at all, trying not to grin.
        void PalWalksUp()
        {
            var t = breakPal.transform; var to = pen.P0(48.1f, 0, 25.5f); var step = Flat(to - t.position); if (step.magnitude > 0.08f) { t.position += Vector3.ClampMagnitude(step.normalized * 1.7f * Time.deltaTime, step.magnitude); t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(step), Time.deltaTime * 7); breakPal.Play("walk", false, true); return; }
            pen.SetGate(pen.FreeGate, true); Sfx("gate_slide", 0.6f); NpcLine(breakPal, "Officers. I'm very sorry for everything I did.", 3); PalFree();
        }
        /// The wrong answer. Your partner reaches over the desk and leans on the button that opens everything.
        void BreakPanic() { Mask(true); if (pen == null) return; pen.SetGate(pen.FreeGate, true); Sfx("gate_slide", 0.8f); NpcLine(crewPartner, "New plan! Every door's open! RUN, you idiot!", 3); breakFight = 4; if (breakPal != null) { breakPal.transform.position = pen.P0(44, 0, 25.5f); } if (gateCop != null) Scared.Start(gateCop, Scared.Doing.Hide, You.transform.position, gateCop.transform.position, 200); }

        // ---------- Yourself ----------

        /// From the phone in the dayroom: they'll be at the south wall when the yard opens.
        void CallCrew() { selfFuse = 0; Save.dirty -= CrewPrice; Sfx("cash_rustle", 0.4f); Hud.Say("Yard time. South wall. Stand back from it.", Hud.Gold, 5); }
        string CrewBlocked() => selfFuse >= 0 || selfHole ? "They're on their way" : Score(0).times == 0 ? "Nobody you know would do that for you yet" : Save.dirty < CrewPrice ? "They want $" + CrewPrice.ToString("N0") + " up front, and you don't have it put away" : null;

        void SelfBreakTick(Vector3 me, float dt)
        {
            var l = me - pen.O; if (selfHole) { if (Mathf.Abs(l.x - YardHoleX) < 1.3f && l.z < 1.1f && !cuffed) { selfHole = false; StartCoroutine(Escape(false, true)); } return; }
            if (selfFuse < 0 || HourOf(Save.minute) != Hour.Yard || l.z > 21.5f) return; float was = selfFuse; selfFuse += dt; if (was < 6 && selfFuse >= 6) NpcLine(cons.Count > 0 ? cons[0].Look : null, "You hear that? Something's beeping.", 2.6f); if (selfFuse < 11) return; selfFuse = -1; selfHole = true; WallGoes(); breakBlown = false; Sfx("prison_door", 0.9f); if (Mathf.Abs(l.x - YardHoleX) < 3 && l.z < 4) Hurt(15, pen.P0(YardHoleX, 1, 0)); Hud.Say("GO!", Hud.Mint, 2);
        }

        /// You're out, and they've brought the car. From here it's the end of any other score.
        void SelfGetaway()
        {
            breakWas = sc; breakSelf = true; sc = BreakScore; var s = SC; if (s.driver < 0 || s.driver == InsideNow) s.driver = FreeHands(ScoreHand.Job.Driver)[0]; int way = s.approach, with = s.partner; s.approach = 0; s.partner = FreeHands(ScoreHand.Job.Muscle)[0]; DropHands(); SpawnCrew(s); jobWay = 0; jobBag = jobStar = jobTaken = jobMissed = 0; jobT = 0; scoreClock = -1; jobAlarm = true; jobTalking = jobGone = false; partnerAt = null; partnerThere = false; crewCase = null; foreach (var t in crewDriver.GetComponents<Thing>()) Destroy(t); crewDriver.gameObject.SetActive(false); crewPartner.transform.position = You.transform.position + new Vector3(1.4f, 0, -1); jobTrail.Clear(); jobTrail.Add(Flat(You.transform.position)); NeedScoreUi(); if (jobClockText == null) { jobClockText = Lit(scoreUi, "", 84, Color.white, new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(520, 104)); jobClockText.raycastTarget = false; }
            job = JobPhase.Out; s.approach = way; NpcLine(crewPartner, "You look terrible in that. Car's round the west side!", 3.4f); SetWaypoint(Plan.Wait(), Hand0.Name); PoliceComing(3); if (with >= 0) breakKeep = with; else breakKeep = -1;
        }
        int breakKeep = -1;

        // ---------- After ----------

        void BreakReset() { BreakOver(); breakOutOnce = breakSigned = breakBlown = false; breakFuse = 0; breakFight = -1; if (breakPal != null && pen != null) PalWaits(jobWay); }

        /// Out and away with them: what they buried is on the table, and they don't forget it.
        void BreakHome()
        {
            if (breakSelf || jobBag <= 0) return; int who = Save.heldHand; if (who < 0) return; if (!Save.owesYou.Contains(who)) Save.owesYou.Add(who); Save.heldHand = -1; string n = ScoreHand.All[who].Name; Notify("breakpal", n, "It was under the bird bath the whole time. Split it how you like, I don't want any. And whatever you need from now on, I don't want any of that either.", null, null, 9);
        }

        void BreakOver()
        {
            if (breakSelf) { breakSelf = false; Score(BreakScore).partner = breakKeep; sc = breakWas; }
            if (breakUniform) { breakUniform = false; ArmyKit.Clear(You.Look); You.Restyle(Save); } if (breakCharge != null) Destroy(breakCharge); breakCharge = null; breakFuse = 0; breakFight = -1; if (breakPal != null) Destroy(breakPal.gameObject); breakPal = null; breakPalState = 0; breakDrain = false; if (breakGrate != null) breakGrate.SetActive(true); if (breakHoleOut != null) Destroy(breakHoleOut); breakHoleOut = null; if (breakHoleIn != null) Destroy(breakHoleIn); breakHoleIn = null;
            if (penGuest && pen != null && breakFull) { pen.Tunnel(1); if (BreakInside && !cuffed) GuestOut(Town.PrisonGate, Town.PrisonGateYaw); GuestGone(); }
        }

        // ---------- What's outside ----------

        /// The drain in the north wall: a concrete pipe, a rusted grate, and the stain under it.
        void BreakProps()
        {
            breakProps = new GameObject("Prison drain"); breakProps.transform.SetParent(Town.transform, true); var k = new Kit(); var con = PocketPet.Surf.Get("concrete", "#A89E8E") ?? Look.Concrete(0.3f); var dark = Shapes.Mat(Shapes.Hex("#0D0E0F"), 0.05f); var rust = Shapes.Mat(Shapes.Hex("#6E4430"), 0.4f); var wet = Shapes.Mat(Shapes.Hex("#4E4539"), 0.75f); var c = BreakDrain + new Vector3(0, 0.86f, 0);
            for (int i = 0; i < 22; i++) { float a = i * Mathf.PI / 11, b = (i + 1) * Mathf.PI / 11; Vector3 R(float t, float z) => c + new Vector3(Mathf.Cos(t) * 0.82f, Mathf.Sin(t) * 0.82f, z); k.Tube(con, R(a, 0.95f), R(b, 0.95f), 0.1f, 8); k.Quad(con, R(a, 0.2f), R(b, 0.2f), R(b, 0.95f), R(a, 0.95f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(con, R(b, 0.2f), R(a, 0.2f), R(a, 0.95f), R(b, 0.95f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } k.Tube(dark, c + new Vector3(0, 0, 0.3f), c + new Vector3(0, 0, 0.42f), 0.8f, 28);
            k.Box(con, BreakDrain + new Vector3(0, 1.0f, 0.36f), new Vector3(2.6f, 2.0f, 0.1f), 0, 0.5f); foreach (int e in new[] { -1, 1 }) k.Box(con, BreakDrain + new Vector3(e * 1.15f, 0.55f, 0.85f), new Vector3(0.24f, 1.1f, 1.2f), e * 12, 0.5f); for (int i = 0; i < 9; i++) k.Box(wet, BreakDrain + new Vector3(Mathf.Sin(i * 1.3f) * 0.12f, 0.012f + i * 0.0004f, 1.1f + i * 0.42f), new Vector3(0.75f - i * 0.05f, 0.01f, 0.5f), i * 7 % 20 - 10, 0.5f);
            k.Build(breakProps.transform, "Drain", true, true); var g = new Kit(); for (int i = -3; i <= 3; i++) { float h = Mathf.Sqrt(Mathf.Max(0.01f, 0.76f * 0.76f - i * i * 0.0529f)); g.Tube(rust, c + new Vector3(i * 0.23f, -h, 0.86f), c + new Vector3(i * 0.23f, h, 0.86f), 0.02f, 8); } foreach (var y in new[] { -0.35f, 0.35f }) g.Tube(rust, c + new Vector3(-0.66f, y, 0.88f), c + new Vector3(0.66f, y, 0.88f), 0.024f, 8); breakGrate = g.Build(breakProps.transform, "Grate", true, true);
        }

        // ---------- The model ----------

        void BreakModel(ScoreSave s, Transform root)
        {
            var k = new Kit { Chart = true }; Material C(string h, float g = 0.1f) => Shapes.Mat(Shapes.Hex(h), g); var card = C("#D9C7A2"); var cut = C("#BFA97F"); var sand = C("#C9A878"); var wall = C("#B4AA9A"); var cap = C("#8A4A34"); var steel = C("#5A6670", 0.5f); var road = C("#4C4F55"); var orange = C("#D0601E", 0.3f); var white = C("#EFEBDD"); var glass = C("#9FD3E0", 0.6f); void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) { var a = OnTable(x0, y0, z0); var b = OnTable(x1, y1, z1); k.Box(m, (a + b) / 2, b - a, 0, 0.5f, true, true); }
            // Real ground to table: west wall at 5, the south wall nearest you.
            const float S = 0.142f; float X(float x) => 7 + (x + 756) * S; float Z(float z) => 0.6f + (z + 478) * S; const float H = 1.15f, T = 0.12f; float w0 = X(-756), w1 = X(-650), d0 = Z(-478), d1 = Z(-362);
            B(sand, -2, 26, -0.1f, 0.02f, -1.8f, 19); B(road, -2, X(-772), 0.02f, 0.05f, Z(-425), Z(-415)); B(road, X(-806), w0, 0.02f, 0.045f, Z(-444), Z(-396)); for (int i = 0; i < 7; i++) B(white, X(-804 + i * 3.1f) - 0.02f, X(-804 + i * 3.1f) + 0.02f, 0.045f, 0.055f, Z(-443), Z(-438)); B(C("#A88A6A"), X(-722), X(-662), 0.02f, 0.04f, Z(-474), Z(-434));
            void Run(float x0, float x1, float z0, float z1) { B(wall, x0, x1, 0, H, z0, z1); B(cap, x0 - 0.02f, x1 + 0.02f, H * 0.78f, H * 0.86f, z0 - 0.02f, z1 + 0.02f); } Run(w0, w1, d0, d0 + T); Run(w0, w1, d1 - T, d1); Run(w1 - T, w1, d0, d1); Run(w0, w0 + T, d0, Z(-425)); Run(w0, w0 + T, Z(-403), d1); for (int i = 0; i < 9; i++) k.Tube(steel, OnTable(w0, 0, Z(-424 + i)), OnTable(w0, H, Z(-424 + i)), 0.002f, 5); B(cut, X(-766), X(-754), 0, 0.85f, Z(-415), Z(-403)); B(card, X(-766.6f), X(-753.4f), 0.85f, 0.92f, Z(-415.6f), Z(-402.4f));
            foreach (var (x, z) in new[] { (w0, d0), (w1, d0), (w0, d1), (w1, d1) }) { k.Cyl(wall, OnTable(x, 0, z), 0.022f, 0.115f, 8, true, 0.5f, 0.018f); k.Cyl(glass, OnTable(x, 1.8f, z), 0.024f, 0.022f, 8); k.Cyl(cap, OnTable(x, 2.14f, z), 0.034f, 0.014f, 8, true, 0.5f, 0.004f); }
            foreach (var (a, b, l) in new[] { (-735f, -707f, 0), (-697f, -669f, 1) }) { B(card, X(a), X(b), 0, 1.75f, Z(-400), Z(-370)); B(cut, X(a) - 0.03f, X(b) + 0.03f, 1.75f, 1.83f, Z(-400) - 0.03f, Z(-370) + 0.03f); for (int f = 0; f < 3; f++) for (int i = 0; i < 9; i++) B(steel, X(a + 2.4f + i * 2.9f), X(a + 3.4f + i * 2.9f), 0.28f + f * 0.52f, 0.52f + f * 0.52f, Z(-400) - 0.015f, Z(-400) + 0.01f); if (l == 0) B(orange, X(-724.5f), X(-722.5f), 0.26f, 0.54f, Z(-400) - 0.03f, Z(-400)); }
            B(cut, X(-735), X(-669), 0, 0.85f, Z(-419), Z(-405)); B(card, X(-735.5f), X(-668.5f), 0.85f, 0.92f, Z(-419.5f), Z(-404.5f)); k.Tube(steel, OnTable(X(-661), 0, Z(-384)), OnTable(X(-661), 2.6f, Z(-384)), 0.008f, 8); k.Cyl(card, OnTable(X(-661), 2.6f, Z(-384)), 0.036f, 0.055f, 18, true, 0.5f); k.Dome(cap, OnTable(X(-661), 3.45f, Z(-384)), 0.037f, 0.02f, 18, 4);
            for (int i = 0; i < 5; i++) B(steel, X(-717 + i * 7), X(-715 + i * 7), 0.04f, 0.16f, Z(-467), Z(-465.6f)); k.Tube(steel, OnTable(X(-690), 0.14f, d1 - 0.05f), OnTable(X(-690), 0.14f, d1 + 0.16f), 0.011f, 14);
            void Pawn(float x, float z, Material m) { k.Cyl(m, OnTable(x, 0.05f, z), 0.019f, 0.01f, 16); k.Tube(m, OnTable(x, 0.18f, z), OnTable(x, 0.85f, z), 0.012f, 14, true, 0.007f); k.Dome(m, OnTable(x, 0.8f, z), 0.013f, 0.024f, 12, 5); } var ours = C("#B23A34", 0.5f); Pawn(X(-784), Z(-424), ours); Pawn(X(-781), Z(-428), ours); Pawn(X(-716), Z(-455), orange); foreach (var (x, z) in new[] { (-700f, -448f), (-740f, -408f), (-702f, -428f) }) Pawn(X(x), Z(z), C("#22262E", 0.5f)); B(C("#1C1E24", 0.6f), X(-798), X(-783), 0.1f, 0.5f, Z(-434), Z(-427)); B(glass, X(-794), X(-786), 0.5f, 0.78f, Z(-433.4f), Z(-427.6f));
            if (s.approach >= 0)
            {
                var glow = Shapes.Glow(Shapes.Hex(s.approach == 0 ? "#FF5A4A" : s.approach == 1 ? "#5AB8FF" : "#FFC94A")); var gk = new Kit(); var way = s.approach == 0 ? new[] { (-790f, -430f), (-786f, -456f), (-770f, -484f), (-738f, -484f), (-738f, -466f), (-718f, -458f) } : s.approach == 1 ? new[] { (-790f, -430f), (-784f, -380f), (-768f, -354f), (-690f, -354f), (-690f, -368f), (-690f, -402f), (-720f, -402f) } : new[] { (-790f, -430f), (-776f, -411f), (-752f, -411f), (-737f, -411f) };
                for (int i = 0; i + 1 < way.Length; i++) { float y = way[i].Item2 > -403 && way[i].Item2 < -369 && way[i].Item1 > -756 ? 1.95f : 0.22f; float y2 = way[i + 1].Item2 > -403 && way[i + 1].Item2 < -369 && way[i + 1].Item1 > -756 ? 1.95f : 0.22f; var a = OnTable(X(way[i].Item1), y, Z(way[i].Item2)); var b = OnTable(X(way[i + 1].Item1), y2, Z(way[i + 1].Item2)); gk.Tube(glow, a, b, 0.005f, 6); gk.Dome(glow, b - Vector3.up * 0.003f, 0.009f, 0.012f, 8, 3); } ModelOwns(gk.Build(root, "The way", false));
            }
            ModelOwns(k.Build(root, "Model")); PinShots(root, new[] { (X(-738), H, d0), (w0, 2.3f, d0), (X(-690), 0.4f, d1 + 0.1f), (w0, H, Z(-420)), (X(-723.5f), 0.5f, Z(-400)) });
        }
    }
}
