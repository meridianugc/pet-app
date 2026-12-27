using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The finale: what the Commission kept for itself. Four levels under the airport nine people sit round a table, and the table is the
    /// lid. Interrupt the meeting and make the Chair bang the gavel; come at three in the morning and turn the lizards in the floor; or sit
    /// down in the ninth chair and move that somebody count the money. Then it's sixteen meters straight down, and all the way back up.
    public partial class Life
    {
        internal const int VaultScore = 9;
        const float TableRound = 2.35f;
        Workplace deepRoom, vaultSetFor, vaultLast; bool vaultSinking, vaultSunk, vaultRiding, deepOpen, deepOpening, vaultIdol, vaultLate, vaultCounted, vaultMotion, vaultWoken; float vaultFuse, vaultCount; GameObject vaultCharge; readonly int[] lizardOrder = { 0, 1, 2, 3 }; int lizardsDone; bool lizardBusy; Vector3 vaultSide;

        bool VaultRun => ScoreOn && sc == VaultScore;
        /// Tonight a hood isn't enough: there's no meeting, so nobody in a robe has any business down here.
        bool NoMeeting => VaultRun && jobWay == 1;
        bool OnCommission => under != null && ShopIn == under && under.UnderLevel == 4 && !under.Unfinished;
        bool InDeep => deepRoom != null && ShopIn == deepRoom;
        Avatar VaultChair => under != null && under.UnderLevel == 4 && under.Members.Count > 0 ? under.Members[0] : null;

        ScorePlan VaultPlan() => new ScorePlan
        {
            Place = "The Summit Hotel", Job = "the Commission's vault", From = "Unknown number",
            Tip = "Every bag that ever went missing went somewhere. Every flight they delayed, somebody paid for. It's all in one room, and the door to that room is a table. Nine people sit round it every night with their elbows on the lid. Level 4, under the airport. You've been in worse rooms.",
            CaseHint = "Case it first, on level 4: the round table, the lizards in the floor, the one they call the Chair, the radios on the guards, and the red phone.", TalkTold = "a room under a table",
            Shots = new[] { "The round table", "The lizards in the floor", "The Chair", "The guards' radios", "The red phone" }, Gear = new[] { 26000, 18000, 15000 }, WayName = new[] { "Meeting adjourned", "Three in the morning", "The ninth chair" }, WayArt = new[] { "bell", "crescent-moon", "crown" },
            GearWhat = new[] { "two robes with room underneath, two masks and a charge the size of a sandwich", "soft shoes, a doctor's stethoscope and a sandbag that weighs exactly as much as a lizard", "two robes, two gold pins and a ring with the right key on it" },
            With = new[] { ScoreHand.Job.Muscle, ScoreHand.Job.Hacker, ScoreHand.Job.Face }, When = new[] { "in the evening, after eight, while they're all sitting there", "between one and four in the morning", "in the evening, after eight, while they're all sitting there" },
            Opener = new[] { "Hoods up till we're in the room. Then we interrupt.", "Nobody's sitting there at this hour. Only the guards. Hoods won't help.", "I'm from Silver Bay. You're from Pinecrest. We hate the train." },
            Time = way => way == 1 ? Save.minute >= 60 && Save.minute < 4 * 60 : Save.minute >= 20 * 60, Front = () => Town.HotelStand, Wait = VaultCurb, Start = _ => Town.HotelStand,
            Snoop = () => OnCommission, Around = () => OnCommission, Spot = VaultShot, CanSee = (n, eye) => OnCommission && (n != 2 || !councilGone && VaultChair != null) && (n != 3 || VaultGuard() != null), Model = VaultModel,
        };

        Vector3 VaultCurb() { BigScores[VaultScore].WaitYaw = 0; return new Vector3(Town.ArriveWestX + 2.6f, 0, 612); }
        Foe VaultGuard() { Foe best = null; float near = 1e9f; foreach (var f in foes) { if (f.Guard == null || !f.Active) continue; float d = (f.Pos - You.transform.position).sqrMagnitude; if (d < near) { near = d; best = f; } } return best; }
        (Vector3 at, float reach) VaultShot(int n)
        {
            if (!OnCommission) return (Vector3.zero, 0); var t = under.O + Workplace.TableAt; if (n == 1) { var best = Vector3.zero; float near = 1e9f; for (int i = 0; i < 4; i++) { var p = under.O + Workplace.LizardSpot(i); float d = Vector3.Angle(Rig.Cam.transform.forward, p - Rig.Cam.transform.position); if (d < near) { near = d; best = p; } } return (best, 7); }
            return n == 0 ? (t + Vector3.up * 0.9f, 11) : n == 2 ? (VaultChair != null ? VaultChair.transform.position + Vector3.up * 1.2f : Vector3.zero, 11) : n == 3 ? (VaultGuard() is { } g ? g.Pos + Vector3.up * 1.35f : Vector3.zero, 13) : ((under.St["redphone"].Touch ?? under.St["redphone"].Stand + Vector3.up * 1.1f), 5);
        }

        // ---------- Loading ----------

        /// The vault is put together while you're still up in the chamber, a piece at a time.
        void VaultRoomTick()
        {
            bool want = VaultRun && (OnCommission || InDeep || vaultRiding); if (want && deepRoom == null && OnCommission) deepRoom = Workplace.Build(transform, "undervault", new Vector3(7400, 0, 160), true);
            if (deepRoom != null && deepRoom.Unfinished && want) { var clock = System.Diagnostics.Stopwatch.StartNew(); double room = Shooting ? 12 : 2; do deepRoom.BuildSome(); while (deepRoom.Unfinished && clock.Elapsed.TotalMilliseconds < room); }
            if (deepRoom != null && !want && !vaultRiding && !InDeep) TakeDown(ref deepRoom); if (InDeep) deepRoom.LampTick(You.transform.position, Time.deltaTime);
        }

        /// What's different on level 4 tonight.
        void SetCommission(Workplace w)
        {
            vaultSetFor = w; if (jobWay != 1) return; councilGone = true; foreach (var m in w.Members) if (m != null) m.gameObject.SetActive(false);
            // Somebody has turned the lizards: each one's nose points at the next, and the last one's at the table.
            for (int i = 3; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (lizardOrder[i], lizardOrder[j]) = (lizardOrder[j], lizardOrder[i]); } lizardsDone = 0; for (int i = 0; i < 4; i++) { var a = Workplace.LizardSpot(lizardOrder[i]); var b = i < 3 ? Workplace.LizardSpot(lizardOrder[i + 1]) : Workplace.TableAt; if (w.FloorLizards[lizardOrder[i]] != null) w.FloorLizards[lizardOrder[i]].rotation = Quaternion.LookRotation(Flat(b - a)); }
        }

        // ---------- The job ----------

        bool VaultInside => ShopIn != null || Underground || garageRide;

        void VaultJob(float dt, Vector3 me, bool inside)
        {
            if (!inside) { if (job == JobPhase.Inside && !JobGot && !jobAlarm) job = JobPhase.Go; return; } VaultDress(); if (vaultFuse > 0) VaultFuseBurns(dt);
            if (garageRide || vaultSinking) return; float Near(Vector3 p) => Flat(me - p).magnitude;
            if (ShopIn == summit) { if (JobGot || jobAlarm) return; int zone = summit.SummitZone(me); if (Near(summit.St["lift" + zone].Stand) < 2.2f) JobButton("ladder", () => StartCoroutine(CabRide(summit, zone, 4)), 0, Hud.Gold); else if (jobT % 12 < dt) Hud.Say("The elevator. Four floors further than it goes.", Hud.Gold, 3); return; }
            if (InDeep) { DeepJob(dt, me); return; }
            if (!OnCommission) { if (under != null && ShopIn == under && !under.Unfinished && Near(under.LiftStand) < 1.8f) { int to = JobGot || jobAlarm ? 0 : 4; JobButton("ladder", () => StartCoroutine(CabRide(under, 0, to)), 0, Hud.Gold); } return; }
            var w = under; if (vaultSetFor != w) SetCommission(w); if ((JobGot || jobAlarm) && Near(w.LiftStand) < 1.8f) { JobButton("ladder", () => StartCoroutine(CabRide(w, 0, 0)), 0, Hud.Mint); return; }
            if (jobTalking) return;
            if (vaultSunk) { bool empty = JobGot && !VaultLeft; if (!empty && Near(w.O + Workplace.TableAt) < TableRound && deepRoom != null && !deepRoom.Unfinished) JobButton("ladder", () => StartCoroutine(TableRide(true)), 0, Hud.Gold); else if (jobT % 9 < dt) Hud.Say(JobGot ? "The elevator. Go." : "Stand on the table.", Hud.Gold, 2.6f); return; }
            if (jobWay == 0) Interrupt(dt, me); else if (jobWay == 1) TurnLizards(dt, me); else TakeASeat(me);
        }

        bool VaultLeft => deepRoom != null && bankMay > 0 && deepRoom.Loots.Exists(l => !l.Gone);

        /// Hoods go up in the elevator, where nobody sees you do it.
        void VaultDress() { if (jobWay == 1 || !garageRide || ShopIn != underWay || underWay == null || JobGot || jobAlarm) return; if (!InRobe) PutOnRobe(); if (crewPartner != null && crewPartner.transform.Find("Hooded") == null) { Robe.On(crewPartner); new GameObject("Hooded").transform.SetParent(crewPartner.transform, false); } }

        // ---------- Loud: the meeting is over ----------

        void Interrupt(float dt, Vector3 me)
        {
            var chair = VaultChair; if (!jobAlarm) { if (!InChamber(me)) { if (jobT % 12 < dt) Hud.Say("The big doors, in the middle.", Hud.Gold, 3); return; } if (jobMaskAt == 0) { jobMaskAt = Time.time; NpcLine(crewPartner, "Say when.", 2.5f); } JobButton("detective", () => Adjourn(under), 0, Hud.Coral); return; }
            if (chair == null || chair.Limp) { if (Flat(me - (under.O + Workplace.TableAt)).magnitude < 4.4f && HoldFor(dt, 2.2f, "bell", null)) StartCoroutine(TableSinks(You.Look)); return; }
            if (Flat(me - chair.transform.position).magnitude < 2.4f) { if (HoldFor(dt, 1.3f, "bell", null)) { NpcLine(chair, "Fine. FINE. All in favor.", 2.4f); StartCoroutine(TableSinks(chair)); } } else if (jobT % 7 < dt) Hud.Say("The one with the gavel. Make them use it.", Hud.Gold, 3);
        }

        void Adjourn(Workplace w)
        {
            Mask(true); jobAlarm = true; scoreClock = 240 + (HasShot(3) ? 30 : 0) - 8 * Mathf.Min(4, SC.times); jobGuardAt = 999; Sfx("ui_error_004", 0.5f); Buzz(); NpcLine(crewPartner, "Meeting's adjourned! Everybody out! Not you.", 3.2f); StartCoroutine(CouncilRuns(w, true)); var c = VaultChair; if (c != null) { WoundPose.On(c).Arms = WoundPose.Hands.Up; c.LookAt = You.transform.position + Vector3.up * 1.5f; }
            // You looked at their radios, so you know how long the message takes to go round.
            WakeGuards(HasShot(3) ? 9 : 3); StartCoroutine(Said()); IEnumerator Said() { yield return new WaitForSeconds(3.4f); if (VaultRun) NpcLine(VaultChair, "You can't adjourn. There has to be a motion.", 3.2f); }
        }

        /// The guards stop being polite.
        void WakeGuards(float wait) { int i = 0; foreach (var f in foes) if (f.Guard != null && f.Calm) Rouse(f, wait + i++ * 1.6f); }

        /// Out of time. Down here they don't call the police: they call the other guards.
        bool VaultTooLate() { if (sc != VaultScore) return false; if (!Underground) return false; if (vaultLate) return true; vaultLate = true; AirSounds.Under("radio", 1); Hud.Say("Every guard they have is on the way.", Hud.Coral, 3); if (OnCommission && !garageRide) MoreGuards(); return true; }
        void MoreGuards() { if (vaultWoken || !OnCommission) return; vaultWoken = true; AddGuard(under, 0, 0, 1); AddGuard(under, 2, 2, -1); WakeGuards(1.2f); }

        /// Something went wrong quietly, or during the counting.
        void VaultAlarm(float secs) { if (jobAlarm) return; jobAlarm = true; scoreClock = secs; jobGuardAt = 999; vaultCount = 0; BankNote("", Color.white); AirSounds.Under("breaker", 0.9f); Sfx("ui_error_004", 0.5f); Buzz(); }

        // ---------- Quiet: the lizards ----------

        void TurnLizards(float dt, Vector3 me)
        {
            if (lizardBusy) return; if (!InChamber(me)) { if (jobT % 14 < dt) Hud.Say("Stay behind the guards. The big doors, in the middle.", Hud.Gold, 3); return; }
            for (int i = 0; i < 4; i++)
            {
                if (Array.IndexOf(lizardOrder, i) < lizardsDone || Flat(me - (under.O + Workplace.LizardSpot(i))).magnitude > 1.35f) continue; if (HoldFor(dt, 0.8f, "gear", null)) StartCoroutine(LizardTurns(i)); return;
            }
            if (jobT % 10 < dt) Hud.Say(HasShot(1) ? "Every nose points at the next one. Start with the one nobody points at." : "They're not where they were. They turn.", Hud.Gold, 4);
        }

        IEnumerator LizardTurns(int i)
        {
            lizardBusy = true; var w = under; var t = w.FloorLizards[i]; if (t == null) { lizardBusy = false; yield break; } bool right = lizardOrder[lizardsDone] == i; var was = t.rotation; AirSounds.Under("stone", 0.4f); yield return Over(1.0f, k => { if (t != null) t.rotation = was * Quaternion.Euler(0, 180 * Mathf.SmoothStep(0, 1, k), 0); }); if (!VaultRun || w == null) { lizardBusy = false; yield break; }
            if (right) { lizardsDone++; AirSounds.Under("safe_clunk", 0.8f); Hud.Say(lizardsDone + " of 4", Hud.Mint, 1.4f); if (lizardsDone == 4) StartCoroutine(TableSinks(null)); }
            else
            {
                // It grinds all the way back, and so do the others. They can hear that in the corridor.
                AirSounds.Under("breaker", 0.7f); Hud.Say("Not that one. They heard it.", Hud.Coral, 2.6f); RadioCall(You.transform.position); for (int n = 0; n < lizardsDone; n++) { var o = w.FloorLizards[lizardOrder[n]]; if (o != null) StartCoroutine(Back(o)); } lizardsDone = 0; yield return Back(t);
            }
            lizardBusy = false; IEnumerator Back(Transform o) { var from = o.rotation; yield return Over(0.8f, k => { if (o != null) o.rotation = from * Quaternion.Euler(0, 180 * Mathf.SmoothStep(0, 1, k), 0); }); }
        }

        // ---------- In a robe: any other business ----------

        void TakeASeat(Vector3 me)
        {
            var c = VaultChair; if (c == null || jobAlarm) return; if (Flat(me - c.transform.position).magnitude > 3.1f) { if (jobT % 12 < Time.deltaTime) Hud.Say(InChamber(me) ? "The Chair. The one with the gavel." : "Walk slowly. The big doors, in the middle.", Hud.Gold, 3); return; }
            JobButton("speech-balloon", () => { jobTalking = true; councilAt = Time.time + 90; c.LookAt = You.Head; NpcLine(crewPartner, "Apologies, Chair. Silver Bay chapter. The train was late.", 3.6f); StartCoroutine(Ask(0)); }, 0, Hud.Gold);
        }

        static readonly (int photo, string ask, string right, string wrongA, string wrongB)[] VaultQuiz =
        {
            (0, "\"The train is always late. How many chairs at this table, friend?\"", "Nine, and an empty one", "Seven", "Twelve, like everywhere"),
            (1, "\"And who lies at our feet while we vote?\"", "Four gold lizards", "Two brass owls", "The minutes from Tuesday"),
            (4, "\"There is one telephone we do not answer. What color?\"", "Red", "Green", "The black one by the lift"),
        };

        /// They believed you. Somebody seconds it before they've thought about it.
        IEnumerator Motion()
        {
            jobTalking = true; NpcLine(VaultChair, "Welcome, Silver Bay. Any other business?", 2.8f); yield return new WaitForSeconds(3); if (!VaultRun) yield break; NpcLine(crewPartner, "Motion to count the money.", 2.4f); yield return new WaitForSeconds(2.6f); if (!VaultRun || under == null) yield break;
            if (under.Members.Count > 3) NpcLine(under.Members[3], "Seconded. It's been years.", 2.2f); yield return new WaitForSeconds(2.4f); if (!VaultRun) yield break; NpcLine(VaultChair, "Carried. You have the key. Don't touch the lizard.", 3.2f); vaultMotion = true; jobTalking = false; councilAt = Time.time + 9; yield return TableSinks(VaultChair);
        }

        /// The wrong answer at the wrong table.
        void VaultPanic() { WakeGuards(2.5f); StartCoroutine(CouncilRuns(under, true)); var c = VaultChair; if (c != null) WoundPose.On(c).Arms = WoundPose.Hands.Up; Mask(true); scoreClock = 200; jobWay = 0; }

        // ---------- The table ----------

        IEnumerator TableSinks(Avatar by)
        {
            if (vaultSinking || vaultSunk) yield break; vaultSinking = true; var w = under; if (by != null) { if (by != You.Look) { WoundPose.On(by).Arms = WoundPose.Hands.Free; HandsOf(by).Set(PocketPet.Gesture.Kind.Knock); } AirSounds.Under("gavel", 1); } yield return new WaitForSeconds(0.9f);
            AirSounds.Under("stone", 0.9f); Buzz(); yield return Over(2.6f, t => { if (w != null) w.SetTable(Workplace.TableTop * Mathf.SmoothStep(0, 1, t)); }); vaultSinking = false; if (!VaultRun || w == null) yield break; vaultSunk = true; AirSounds.Under("latch", 0.8f);
            if (by != null && by != You.Look) { HandsOf(by).Set(PocketPet.Gesture.Kind.None); if (jobAlarm) WoundPose.On(by).Arms = WoundPose.Hands.Up; } NpcLine(crewPartner, jobWay == 2 ? "After you, Pinecrest." : "The table. The whole time, it was the TABLE.", 3.2f);
        }

        /// Sixteen meters on a round table. The two shafts look the same, so somewhere in the dark you go from one to the other.
        IEnumerator TableRide(bool down)
        {
            if (garageRide || deepRoom == null || deepRoom.Unfinished || down && !OnCommission) yield break; BeginUnderRide(); vaultRiding = true; Workplace top = under, low = deepRoom; const float hop = 5, far = Workplace.ShaftHop; bool above = down; Vector3 Mid() => above ? top.O + Workplace.TableAt : low.O + Workplace.VaultPit;
            var off = Flat(You.transform.position - Mid()); off = (off.magnitude < 0.3f ? Vector3.back : off.normalized) * 1.65f; vaultSide = off; yield return Walk(Mid() + off, 3); AirSounds.Under("latch", 0.7f); Buzz(); float at = down ? 0 : far, goal = down ? far : 0, v = 0;
            while (Mathf.Abs(at - goal) > 0.002f)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.05f), left = Mathf.Abs(goal - at); v = Mathf.Min(Mathf.MoveTowards(v, 2.6f, dt * 1.3f), Mathf.Sqrt(2 * 1.5f * left) + 0.05f); at = Mathf.MoveTowards(at, goal, v * dt); float feet = above ? -at : far - at; AirSounds.Ride("lift", v / 2.6f);
                if (above != at < hop) { var from = Mid(); above = !above; feet = above ? -at : far - at; Hop(above ? top : low, Mid() + Flat(You.transform.position - from), 0, feet); }
                if (above) top.SetTable(Workplace.TableTop + at); else low.SetTable(Workplace.TableTop + at - far, true); Hall.FootY = ParkingGarage.FootY = feet; yield return null;
            }
            AirSounds.Ride("lift", 0); AirSounds.Under("safe_clunk", 0.8f); if (down) low.SetTable(Workplace.TableTop, true); else top.SetTable(Workplace.TableTop); Hall.FootY = ParkingGarage.FootY = 0; garageRide = vaultRiding = false; vaultLast = ShopIn; jobTrail.Clear(); jobTrail.Add(Flat(You.transform.position)); if (!VaultRun) yield break;
            if (down) { job = JobPhase.Inside; if (jobWay == 2 && !vaultCounted) { vaultCounted = true; vaultCount = 95 + 35 * Hand1.Skill; bankMay = Hand1.Skill > 0.8f ? 7 : 6; } else if (jobWay == 1) { if (jobTaken == 0) bankMay = 9; } else if (jobWay == 0) bankMay = 99; if (!deepOpen) NpcLine(crewPartner, "Well. That's a door.", 2.6f); }
            else if (jobAlarm) { if (vaultLate || jobWay != 0) MoreGuards(); WakeGuards(0.6f); NpcLine(crewPartner, "They're waiting for us. Straight to the elevator!", 3); } else { vaultCount = 0; BankNote("", Color.white); if (jobWay == 2) { NpcLine(VaultChair, "And? How much is it?", 2.6f); StartCoroutine(Told()); } else NpcLine(crewPartner, "Same way out. Quietly.", 2.4f); }
            IEnumerator Told() { yield return new WaitForSeconds(2.9f); if (VaultRun) NpcLine(crewPartner, "Less than you'd think.", 2.6f); }
        }

        // ---------- Down there ----------

        void DeepJob(float dt, Vector3 me)
        {
            var w = deepRoom; float Near(Vector3 p) => Flat(me - p).magnitude; var door = w.O + Workplace.DeepDoorway; var stand = door + new Vector3(0, 0, 1.7f);
            if (vaultCount > 0) { vaultCount -= dt; int left = (int)Mathf.Max(0, vaultCount); BankNote("THEY'RE COUNTING  " + left / 60 + ":" + (left % 60).ToString("00"), vaultCount < 20 ? Hud.Coral : Hud.Gold); if (vaultCount <= 0) { VaultAlarm(60); NpcLine(crewPartner, "They got to the end of the list before we did. Time to go!", 3.2f); } }
            if (!deepOpen)
            {
                if (deepOpening || vaultFuse > 0) return; if (Near(stand) > 2.1f) { if (Near(w.O + Workplace.VaultPit) < TableRound) Ride(); return; }
                if (jobWay == 0) { if (HoldFor(dt, 1.8f, "bomb", "lock_pick")) VaultCharge(); }
                else if (jobWay == 1) { if (!SafePanel.IsOpen) JobButton("key", () => SafePanel.Open(this, () => StartCoroutine(DeepOpens())), 0, Hud.Gold); }
                else if (HoldFor(dt, 1.4f, "key", "lock_pick")) StartCoroutine(DeepOpens()); return;
            }
            // The lizard on its pedestal. It has been waiting for somebody.
            if (!vaultIdol && w.Idol != null && Near(w.O + Workplace.IdolAt) < 2.5f)
            {
                bool swap = jobWay == 1 && !jobAlarm; if (!HoldFor(dt, swap ? 3.4f : 1.2f, "gem-stone", null)) return; vaultIdol = true; w.Idol.SetActive(false); jobBag += 400000; jobTaken++; Sfx("jingle_money", 0.6f); Hud.Say("+$400,000", Hud.Mint, 1.6f);
                if (swap) { w.SwapBag.SetActive(true); if (Hand1.Skill > 0.6f || HasShot(1)) NpcLine(crewPartner, "Same weight. To the gram. Don't breathe on it.", 3); else { VaultAlarm(80); NpcLine(crewPartner, "I may have been off by a little.", 2.6f); } } else if (!jobAlarm) { VaultAlarm(80); NpcLine(crewPartner, "She said not to touch the lizard!", 2.8f); } return;
            }
            LootTick(dt, me, w, true, false); if (jobButtonUp) return; if (Near(w.O + Workplace.VaultPit) < TableRound) { Ride(); return; }
            if (jobT % 10 < dt) Hud.Say(bankMay <= 0 ? "That's all we can carry. Back to the table." : jobTaken == 0 ? "Everything. They kept everything." : "The table takes us back up.", Hud.Gold, 2.8f);
            void Ride() => JobButton("ladder", () => StartCoroutine(TableRide(false)), 0, JobGot ? Hud.Mint : (Color?)null);
        }

        void VaultCharge()
        {
            vaultFuse = 3.6f; var k = new Kit(); k.Box(Shapes.Mat(Shapes.Hex("#D8CDB4"), 0.2f), Vector3.zero, new Vector3(0.24f, 0.16f, 0.08f), 0, 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#17191C"), 0.4f), new Vector3(0, 0.02f, 0.05f), new Vector3(0.12f, 0.08f, 0.02f), 0, 0.5f, true, true); k.Tube(Shapes.Glow(Shapes.Hex("#FF2E20")), new Vector3(0.03f, 0.03f, 0.05f), new Vector3(0.03f, 0.03f, 0.066f), 0.009f, 8); vaultCharge = k.Build(deepRoom.transform, "Charge", false, true); vaultCharge.transform.position = deepRoom.O + Workplace.DeepDoorway + new Vector3(0.3f, 1.25f, 1.02f); NpcLine(crewPartner, "Behind the table! Get behind the TABLE!", 2.4f);
        }

        void VaultFuseBurns(float dt)
        {
            int was = (int)(vaultFuse / 0.5f); vaultFuse -= dt; if ((int)(vaultFuse / 0.5f) != was) Sfx("ui_click_002", 0.6f); if (vaultFuse > 0) return; var at = vaultCharge != null ? vaultCharge.transform.position : deepRoom.O + Workplace.DeepDoorway + new Vector3(0, 1.3f, 1); if (vaultCharge != null) Destroy(vaultCharge); vaultCharge = null; Puff(at); if (Flat(You.transform.position - at).magnitude < 2.8f) { Hurt(18, at); Haptics.Hit(1); } StartCoroutine(DeepOpens());
        }

        IEnumerator DeepOpens()
        {
            if (deepOpening || deepOpen) yield break; deepOpening = true; var w = deepRoom; AirSounds.Under("latch", 1); Buzz(); bool heavy = false; yield return Over(jobWay == 0 ? 3.0f : 4.6f, t => { if (w == null) return; w.OpenDeep(t); if (!heavy && t > 0.3f) { heavy = true; AirSounds.Under("blastdoor", 0.9f); } }); deepOpening = false; deepOpen = true; if (VaultRun) NpcLine(crewPartner, jobWay == 1 ? "...I found my grandmother's suitcase." : "Oh, we should have brought a bigger bag.", 3.2f);
        }

        // ---------- Your partner ----------

        /// In the elevator and on the table they stand next to you. Everywhere else they walk.
        bool VaultPartner(Vector3 me)
        {
            if (crewPartner == null) return false; var t = crewPartner.transform; if (ShopIn != null && t.parent != transform) t.SetParent(transform, true); else if (ShopIn == null && !Underground && crewRoot != null && t.parent != crewRoot.transform) t.SetParent(crewRoot.transform, true);
            float y = ShopIn != null ? Hall.FootY : 0; if (vaultRiding && (InDeep || ShopIn == under)) { var mid = InDeep ? deepRoom.O + Workplace.VaultPit : under.O + Workplace.TableAt; var p = mid + Quaternion.Euler(0, 75, 0) * vaultSide; p.y = y; t.SetPositionAndRotation(p, Quaternion.LookRotation(Flat(-vaultSide) + Vector3.forward * 1e-3f)); crewPartner.Play("idle", false, true); vaultLast = ShopIn; return true; }
            if (garageRide && ShopIn == underWay && underWay != null || ShopIn != vaultLast) { var p = me + You.transform.rotation * new Vector3(0.75f, 0, 0.1f); if (ShopIn != null && ShopIn != underWay && !ShopIn.Grid.Walkable(HouseGrid.ToCell(p))) p = me; p.y = y; t.SetPositionAndRotation(p, You.transform.rotation); crewPartner.Play("idle", false, true); vaultLast = ShopIn; jobTrail.Clear(); jobTrail.Add(Flat(me)); return garageRide; }
            return false;
        }

        /// The hand on the shoulder. It isn't your night: they keep the bag.
        bool VaultCaught(Foe f)
        {
            if (!VaultRun) return false; NpcLine(crewPartner, "I've never seen this person in my life.", 3); GuardSays(f, new[] { "Bag on the floor. Elevator. We never met." }, 3.2f); jobBag = 0; Hud.Say("They keep the bag.", Hud.Coral, 3); EndJobQuietly(); return true;
        }

        void VaultReset() { VaultOver(); vaultSetFor = vaultLast = null; vaultSinking = vaultSunk = deepOpen = deepOpening = vaultIdol = vaultLate = vaultCounted = vaultMotion = vaultWoken = lizardBusy = false; vaultFuse = vaultCount = 0; lizardsDone = 0; }

        void VaultOver()
        {
            if (vaultCharge != null) Destroy(vaultCharge); vaultCharge = null; vaultFuse = vaultCount = 0; if (crewPartner != null && crewRoot != null && crewPartner.transform.parent != crewRoot.transform) crewPartner.transform.SetParent(crewRoot.transform, true); if (!InDeep || under == null) return;
            // Nobody is left down there with no way up.
            var w = under; You.ResetAll(); garageRide = vaultRiding = false; NowIn(w); Hall.FootY = ParkingGarage.FootY = 0; You.Place(Flat(w.LiftStand), 180); Rig.Yaw = 180; Rig.Focus = You.transform.position; Rig.Snap();
        }

        // ---------- The model ----------

        void VaultModel(ScoreSave s, Transform root)
        {
            var k = new Kit { Chart = true }; Material C(string h, float g = 0.1f) => Shapes.Mat(Shapes.Hex(h), g); var card = C("#D9C7A2"); var cut = C("#BFA97F"); var rock = C("#6E6255"); var marble = C("#33463D", 0.5f); var red = C("#5A1720"); var gold = C("#E0B347", 0.8f); var steel = C("#9AA3AC", 0.7f); var brass = C("#C49A4A", 0.7f); var walnut = C("#4A2E1E", 0.3f); var dark = C("#2B2B30", 0.4f); Vector3 At(float x, float y, float z) => OnTable(x, y, z); void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) { var a = At(x0, y0, z0); var b = At(x1, y1, z1); k.Box(m, (a + b) / 2, b - a, 0, 0.5f, true, true); } float U = OnTable(1, 0, 0).x - OnTable(0, 0, 0).x;
            // Below, the vault with its front wall off; above it on four posts, the chamber; between them, the shaft.
            B(rock, 0, 27, 0, 0.2f, 0, 16.4f); B(dark, 1, 16.4f, 0.2f, 0.26f, 2.4f, 14.4f); B(marble, 17, 26, 0.2f, 0.26f, 2.4f, 14.4f); B(card, 1, 16.4f, 0.2f, 3.4f, 14.4f, 14.7f); B(card, 0.7f, 1, 0.2f, 3.4f, 2.4f, 14.7f); B(card, 17, 26.3f, 0.2f, 3.4f, 14.4f, 14.7f); B(card, 26, 26.3f, 0.2f, 3.4f, 2.4f, 14.7f); B(cut, 16.4f, 17, 0.2f, 3.4f, 2.4f, 6.4f); B(cut, 16.4f, 17, 0.2f, 3.4f, 10.4f, 14.7f); B(cut, 16.4f, 17, 3.0f, 3.4f, 6.4f, 10.4f);
            for (int i = 0; i < 24; i++) { float a = i * 15 * Mathf.Deg2Rad, b = (i + 1) * 15 * Mathf.Deg2Rad; k.Tube(steel, At(17.1f, 1.8f + Mathf.Sin(a) * 1.5f, 8.4f + Mathf.Cos(a) * 1.5f), At(17.1f, 1.8f + Mathf.Sin(b) * 1.5f, 8.4f + Mathf.Cos(b) * 1.5f), U * 0.16f, 6); } k.Tube(steel, At(16.7f, 1.8f, 8.4f), At(17.1f, 1.8f, 8.4f), U * 1.4f, 28); k.Tube(brass, At(17.1f, 1.8f, 8.4f), At(17.3f, 1.8f, 8.4f), U * 0.4f, 16);
            foreach (var (x, z) in new[] { (4f, 5f), (4f, 12f), (13f, 5f), (13f, 12f) }) { B(walnut, x - 0.8f, x + 0.8f, 0.26f, 0.4f, z - 0.8f, z + 0.8f); B(gold, x - 0.6f, x + 0.6f, 0.4f, 0.85f, z - 0.6f, z + 0.6f); } k.Cyl(marble, At(8.5f, 0.26f, 8.4f), U * 1.1f, U * 0.25f, 24); k.Cyl(dark, At(8.5f, 0.5f, 8.4f), U * 0.35f, U * 0.8f, 8); k.Dome(gold, At(8.5f, 1.3f, 8.4f), U * 0.4f, U * 0.4f, 14, 5); for (int i = 0; i < 5; i++) B(new[] { C("#7A3B2E"), C("#33506B"), C("#A98457"), C("#3E5A46"), C("#8C2F39") }[i], 2 + i * 2.8f, 4.2f + i * 2.8f, 0.26f, 1.7f, 13.5f, 14.4f);
            const float px = 21.5f, pz = 8.4f; float deck = 7.4f; for (int i = 0; i < 4; i++) { var d = Quaternion.Euler(0, i * 90 + 45, 0) * Vector3.forward * 2.3f; k.Tube(brass, At(px + d.x, 0.26f, pz + d.z), At(px + d.x, deck, pz + d.z), U * 0.09f, 8); } for (int i = 0; i < 6; i++) k.Ring(brass, At(px, 1.2f + i * 1.05f, pz), U * 2.35f, U * 0.1f, 32);
            void Slab(Material m, float y, float h) { const int n = 32; Vector3 c = At(px, y, pz); for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; Vector3 D(float t, float r) => c + new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t)) * r * U; var up = Vector3.up * h * U; k.Quad(m, D(a, 2.4f) + up, D(b, 2.4f) + up, D(b, 5.2f) + up, D(a, 5.2f) + up, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); k.Quad(m, D(a, 2.4f), D(a, 5.2f), D(b, 5.2f), D(b, 2.4f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } k.Ring(cut, c, U * 5.2f, h * U, 32); k.Ring(cut, c, U * 2.4f, h * U, 32, 0, 360, true); }
            Slab(marble, deck, 0.25f); k.Cyl(red, At(px, deck + 0.05f, pz), U * 2.2f, U * 0.75f, 36); k.Cyl(walnut, At(px, deck + 0.8f, pz), U * 2.3f, U * 0.12f, 36); for (int i = 0; i < 9; i++) { var d = Quaternion.Euler(0, i * 40, 0) * Vector3.forward; var p = At(px + d.x * 3.0f, deck + 0.25f, pz + d.z * 3.0f); k.Box(walnut, p + Vector3.up * U * 0.55f, new Vector3(U * 0.7f, U * 1.1f, U * 0.25f), i * 40, 0.5f, true, true); if (s.approach != 1) { k.Cyl(red, p - d * U * 0.35f, U * 0.24f, U * 0.75f, 10, true, 0.5f, U * 0.12f); k.Dome(red, p - d * U * 0.35f + Vector3.up * U * 0.7f, U * 0.15f, U * 0.22f, 10, 4); } }
            for (int i = 0; i < 4; i++) { var d = Quaternion.Euler(0, i * 90 + 20, 0) * Vector3.forward; var p = At(px + d.x * 4.4f, deck + 0.26f, pz + d.z * 4.4f); k.Cyl(gold, p, U * 0.38f, U * 0.06f, 16); }
            if (s.approach >= 0)
            {
                var glow = Shapes.Glow(Shapes.Hex(s.approach == 0 ? "#FF7A3C" : s.approach == 1 ? "#5AB8FF" : "#FFC94A")); var gk = new Kit(); var way = new List<Vector3> { At(px - 5.0f, deck + 0.6f, pz - 1.2f), At(px - 3.4f, deck + 0.6f, pz - 1.6f), At(px, deck + 1.3f, pz), At(px, 0.7f, pz), At(16.8f, 0.7f, pz), At(12, 0.6f, 8.4f), At(10, 0.6f, 8.4f) };
                for (int i = 0; i + 1 < way.Count; i++) { gk.Tube(glow, way[i], way[i + 1], 0.0045f, 6); gk.Dome(glow, way[i + 1] - Vector3.up * 0.004f, 0.008f, 0.011f, 8, 3); } ModelOwns(gk.Build(root, "The way", false));
            }
            ModelOwns(k.Build(root, "Model")); PinShots(root, new[] { (px, deck + 1.6f, pz), (px + 1.5f, deck + 0.8f, pz + 4.1f), (px, deck + 1.7f, pz + 3.1f), (px - 4.6f, deck + 0.8f, pz + 1.2f), (px + 4.4f, deck + 0.8f, pz - 1.8f) });
        }
    }
}
