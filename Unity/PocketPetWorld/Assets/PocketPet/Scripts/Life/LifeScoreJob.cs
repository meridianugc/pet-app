using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The Halcyon job itself. Loud: masks on, everybody down, hammers, and ninety seconds before anybody rolls. Quiet: pick
    /// the alley door after midnight, blind the cameras, stay out of the guard's flashlight and cut the glass. Disguise: talk
    /// Mr. Halcyon into handing it over. Then the car, the split, and whoever can't keep their mouth shut.
    public partial class Life
    {
        enum JobPhase { Off, Go, Inside, Out, Ride }
        JobPhase job; int jobWay, jobBag, jobStar, jobTaken, jobMissed; float scoreClock, jobT, jobMaskAt, jobHold, jobTie, jobPartnerBusy, jobPick, jobBlind, jobSeen, jobGuardAt; bool jobAlarm, jobPolice, jobTied, jobShot, jobTalking, jobHeld, jobGone;
        Vector3? partnerAt; bool partnerThere; float partnerYaw; GameObject crewRoot; Car crewCar, crewOld; Avatar crewDriver, crewPartner; RaceDriver crewBot; bool crewRide, crewLeaving; Transform yourMask; readonly List<Vector3> jobTrail = new List<Vector3>(); GlassCase crewCase, jobCutting; Text jobClockText; AudioSource jobBell;
        bool scoreShut, scoreBackOpen, jobButtonUp; float scoreEyes;

        internal bool ScoreOn => job != JobPhase.Off;
        ScoreHand Hand0 => ScoreHand.All[Mathf.Max(0, SC.driver)]; ScoreHand Hand1 => ScoreHand.All[Mathf.Max(0, SC.partner)];
        static readonly string[] ScoreNews = { "score", "bank score", "ace score", "yacht score", "evidence score", "gala score", "cargo score", "train score", "break score", "vault score" };
        bool JobTime(int way) => Plan.Time(way);

        // ---------- The car in the alley ----------

        void JobReady(ScoreSave s)
        {
            bool near = PlanHere && !Inside && !InCar && JobTime(s.approach) && Save.wanted == 0 && Flat(Plan.Wait() - MePos).magnitude < 75;
            if (!PlanHere) { if (crewRoot != null) DropHands(); return; } if (InCar && Flat(Plan.Wait() - MePos).magnitude < 75 && crewRoot != null) near = JobTime(s.approach);
            if (!near) { if (crewRoot != null && Flat(Plan.Wait() - MePos).magnitude > 90) DropHands(); return; }
            if (crewRoot != null) return; SpawnCrew(s);
            MeetThing(crewDriver, Hand0.Name, new Act { Name = "Let's go", Minutes = 0, Anim = "idle", Blocked = sv => Save.wanted > 0 ? "Not with the police on you" : JobTime(SC.approach) ? null : "Come back " + Plan.When[SC.approach], OnDone = l => l.StartJob() });
        }

        void SpawnCrew(ScoreSave s)
        {
            crewRoot = new GameObject("Score crew"); crewRoot.transform.SetParent(LandHere != null ? LandHere.Root : Town.transform, true); var at = Plan.Wait(); float turn = Plan.WaitYaw; var q = Quaternion.Euler(0, turn - 90, 0);
            crewCar = Car.Spawn(crewRoot.transform, Car.Lineup[sc == 7 && s.approach == 0 ? 4 : 1], at, turn); crewCar.Ai = true; crewCar.SetUpSound(); crewCar.Running = true;
            crewDriver = SpawnHand(Hand0, crewRoot.transform); crewDriver.transform.SetPositionAndRotation(at + q * new Vector3(-0.6f, 0, -1.75f), Quaternion.Euler(0, turn + 110, 0)); HandsOf(crewDriver).Set(PocketPet.Gesture.Kind.Arms);
            crewPartner = sc == 5 ? SpawnDate(crewRoot.transform) : sc == 2 && s.approach == 1 ? Avatar.Spawn(crewRoot.transform, Hand1.Body.Contains("Female") ? "Worker_Female" : "Worker_Male", Hand1.Skin, Hand1.Hair, 4, 4, Hand1.Name) : SpawnHand(Hand1, crewRoot.transform); crewPartner.Play("idle", false, true); crewPartner.transform.SetPositionAndRotation(at + q * new Vector3(-2.1f, 0, -1.9f), Quaternion.Euler(0, turn + 60, 0)); HandsOf(crewPartner).Set(sc == 5 ? PocketPet.Gesture.Kind.None : s.approach == 2 ? PocketPet.Gesture.Kind.Clipboard : PocketPet.Gesture.Kind.Arms);
        }

        void DropHands() { if (crewRoot != null) Destroy(crewRoot); crewRoot = null; crewCar = null; crewDriver = crewPartner = null; crewLeaving = false; }

        void StartJob()
        {
            if (ScoreOn || StoryOn || crewRoot == null || Save.wanted > 0) return; var s = SC; jobWay = s.approach; job = JobPhase.Go; jobBag = jobStar = jobTaken = jobMissed = 0; jobT = jobMaskAt = jobHold = jobTie = jobPick = jobBlind = jobSeen = jobPartnerBusy = 0; scoreClock = -1; jobAlarm = jobPolice = jobTied = jobShot = jobTalking = jobGone = false; crewCase = jobCutting = null; partnerAt = null; partnerThere = false; bankSet = null; bankOpen = false; aceSet = null; aceDown = aceLift = aceDoor = false; vesperBegun = vesperAway = false; EvidenceReset(); GalaReset(); CargoReset(); TrainReset(); VaultReset(); BreakReset(); scoreEyes = 0; scoreShut = jobWay == 1; scoreBackOpen = false; crewLeaving = false; jobTrail.Clear(); jobTrail.Add(crewPartner.transform.position);
            HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.None); foreach (var t in crewDriver.GetComponents<Thing>()) Destroy(t);
            // The driver gets back behind the wheel.
            crewDriver.gameObject.SetActive(false); Sfx("car_door", 0.6f);
            NpcLine(crewPartner, Plan.Opener[jobWay], 4);
            SetWaypoint(Plan.Start(jobWay), Plan.Place); NeedScoreUi();
            if (jobClockText == null) { jobClockText = Lit(scoreUi, "", 84, Color.white, new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(520, 104)); jobClockText.raycastTarget = false; }
            jobClockText.text = "";
        }

        // ---------- Every frame of it ----------

        void JobButton(string art, Action press, float ring = 0, Color? tint = null) { jobButtonUp = true; ShowScoreButton(art, press, ring, tint); }

        void JobTick()
        {
            if (crewLeaving) CrewLeaves();
            if (job == JobPhase.Off) { if (scoreBackOpen && Flat(Town.JewelAlley - MePos).magnitude > 30) scoreBackOpen = false; return; }
            float dt = Time.deltaTime; jobT += dt; jobButtonUp = false; var me = InCar ? MePos : You.transform.position; bool inside = !InCar && (sc == 0 ? InJewel(me) : sc == 1 ? BankIn != null : sc == 2 ? AceIn != null : sc == 3 ? OnBoard(me) : sc == 4 ? InStation != null || EvIn != null : sc == 5 ? GalaIn != null : sc == 7 ? TrainInside(me) : sc == VaultScore ? VaultInside : sc == BreakScore ? BreakInside : HoldIn != null || cargoPhase == CargoStage.Film || cargoPhase == CargoStage.Falling || cargoPhase == CargoStage.Down && (jobBag == 0 || AtBox(me)));
            if (job == JobPhase.Ride) { GetawayTick(dt); if (!jobButtonUp) ShowScoreButton(null); return; }
            if (crewPartner != null && !(sc == 5 && !InCar && ArmInArm(dt, me)) && !(sc == 7 && TrainPartner()) && !(sc == VaultScore && VaultPartner(me))) PartnerTick(dt, me, inside);
            if (sc == 0 && jobBlind > 0) { jobBlind -= dt; scoreEyes = jobBlind; if (jobBlind <= 0) { scoreEyes = 0; if (inside && !jobAlarm) NpcLine(crewPartner, "Cameras are coming back. Stay out of their way.", 3); } }
            // Doors you can always push open from the inside.
            if (sc == 0 && inside && !scoreBackOpen && Flat(me - Town.Jewel(Town.JewelBackX, 0, Town.JewelD)).magnitude < 1.7f) { scoreBackOpen = true; Sfx("lock_open", 0.7f); }
            if (jobAlarm) AlarmTick(dt, inside);
            if (sc == 1) BankTick(dt, me, inside); else if (sc == 2) AceTick(dt, me, inside); else if (sc == 3) VesperJob(dt, me, inside); else if (sc == 4) EvidenceJob(dt, me, inside); else if (sc == 5) GalaJob(dt, me, inside); else if (sc == 6) CargoJob(dt, me, inside); else if (sc == 7) { TrainJob(dt, me, inside); if (job == JobPhase.Off) return; } else if (sc == VaultScore) { VaultJob(dt, me, inside); if (job == JobPhase.Off) return; } else if (sc == BreakScore) { if (!breakSelf) BreakJob(dt, me, inside); if (job == JobPhase.Off) return; } else if (jobWay == 0) LoudTick(me, inside); else if (jobWay == 1) QuietTick(dt, me, inside); else TalkInTick(me, inside);
            if (inside && job == JobPhase.Go) { job = JobPhase.Inside; jobTrail.Clear(); jobTrail.Add(Flat(me)); }
            if (!inside && job == JobPhase.Inside && (JobGot || jobAlarm)) StepOut();
            if (inside && job == JobPhase.Out) job = JobPhase.Inside;
            if (job == JobPhase.Out) OutTick(me);
            // Walked away from it before anything happened.
            else if (job == JobPhase.Go && Flat(Plan.Wait() - me).magnitude > (sc == BreakScore ? 200 : 120)) { NpcLine(crewPartner, "Another day, then.", 2); EndJobQuietly(); return; }
            if (!jobButtonUp) ShowScoreButton(null);
        }

        void EndJobQuietly() { VesperOver(); CargoOver(); TrainOver(); VaultOver(); BreakOver(); if (sc == 5) { jobBag = 0; GalaOver(false); } job = JobPhase.Off; if (bankText != null) bankText.text = ""; jobClockText.text = ""; StopBell(); Unmask(); DropHands(); jobButtonUp = false; ShowScoreButton(null); scoreShut = false; scoreEyes = 0; }

        void Mask(bool you)
        {
            void On(Avatar a, ref Transform keep) { if (a == null) return; Transform head = null; foreach (var t in a.GetComponentsInChildren<Transform>()) if (t.name == "Head") { head = t; break; } if (head == null) return; var m = Town.KnitMask(a.transform); m.SetPositionAndRotation(head.position + a.transform.rotation * new Vector3(0, 0.085f, 0.012f), a.transform.rotation); m.SetParent(head, true); keep = m; }
            if (you && yourMask == null) On(You.Look, ref yourMask); Transform other = null; if (crewPartner != null && crewPartner.transform.Find("Masked") == null) { On(crewPartner, ref other); new GameObject("Masked").transform.SetParent(crewPartner.transform, false); }
        }
        void Unmask() { if (yourMask != null) Destroy(yourMask.gameObject); yourMask = null; }

        // ---------- Loud ----------

        void LoudTick(Vector3 me, bool inside)
        {
            if (!inside || jobTalking) return;
            if (!jobAlarm) { if (jobMaskAt == 0) { jobMaskAt = Time.time; NpcLine(crewPartner, "Say when.", 2.5f); } JobButton("detective", MasksOn, 0, Hud.Coral); return; }
            Smash(me);
        }

        void MasksOn() { Mask(true); Alarm(90 - 5 * Mathf.Min(4, SC.times)); }

        /// Hammer in hand: one swing for a case, four for the glass bell.
        void Smash(Vector3 me)
        {
            var c = CaseNear(me); if (c == null) return; if (c.Broken && c.Empty) return;
            float ready = Mathf.Clamp01((Time.time - jobPick) / 0.55f); JobButton(c.Broken ? "money-bag" : "hammer", () =>
            {
                if (Time.time - jobPick < 0.55f) return; jobPick = Time.time; You.Look.Play(c.Broken ? "pickup" : "punch", true);
                if (c.Broken) Bag(c); else if (HitCase(c)) { if (c.Kind == 4) Hud.Say("The Halcyon.", Hud.Gold, 2); }
            }, ready >= 1 ? 0 : ready, c.Broken ? Hud.Mint : (Color?)null);
        }

        void Bag(GlassCase c)
        {
            int got = EmptyCase(c); if (got <= 0) return; jobBag += got; jobTaken++; if (c.Kind == 4) jobStar = got; Hud.Say("+$" + got.ToString("N0"), Hud.Mint, 1.2f);
        }

        void Alarm(float secs)
        {
            if (jobAlarm) return; jobAlarm = true; scoreClock = secs; jobGuardAt = HasShot(1) || Hand1.Does == ScoreHand.Job.Muscle && Hand1.Skill > 0.8f ? 999 : 18; Sfx("ui_error_004", 0.5f); Buzz();
            var clip = Resources.Load<AudioClip>("PocketPet/Audio/street_alarm"); if (clip != null) { jobBell = new GameObject("Shop alarm").AddComponent<AudioSource>(); jobBell.transform.position = sc == 0 ? Town.Jewel(11, 3.6f, 6) : You.transform.position + Vector3.up * 3; jobBell.clip = clip; jobBell.loop = true; jobBell.volume = 0.5f; jobBell.spatialBlend = 0.8f; jobBell.minDistance = 7; jobBell.maxDistance = 120; jobBell.Play(); }
            if (sc > 0) return;
            if (jobWay != 1)
            {
                NpcLine(crewPartner, jobWay == 0 ? "Everybody down! Hands where I can see them!" : "That's us. Run.", 3); Vector3 me = You.transform.position;
                foreach (var p in jewelFolk) { if (p.Body == null) continue; p.Body.LookAt = null; HandsOf(p.Body).Set(PocketPet.Gesture.Kind.None); if (p == jewelGuard || p == jewelBoss) { WoundPose.On(p.Body).Arms = WoundPose.Hands.Up; p.Body.Play("idle", false, true); } else Scared.Start(p.Body, p.Role == "customer" && UnityEngine.Random.value < 0.6f ? Scared.Doing.Hide : Scared.Doing.Freeze, me, p.Body.transform.position, 400); }
                if (Hand1.Bad == ScoreHand.Flaw.Trigger && jobWay == 0) StartCoroutine(Ceiling());
            }
            else if (crewPartner != null) NpcLine(crewPartner, "That's the alarm. Grab what you can and go!", 3);
            if (!HasShot(3)) StartCoroutine(Drop());
            IEnumerator Drop() { yield return new WaitForSeconds(6); if (!ScoreOn) yield break; scoreShut = true; Sfx("ui_close_002", 0.8f); NpcLine(crewPartner, "Shutter's coming down! We go out the back!", 3.5f); }
            IEnumerator Ceiling() { yield return new WaitForSeconds(5); if (!ScoreOn || crewPartner == null || jobShot) yield break; jobShot = true; scoreClock -= 15; PlayClip(Arms.Sound(Arms.ShotSound(4)), 0.8f); Bullets.Burst(crewPartner.transform.position + Vector3.up * 3.2f, Vector3.down, Vector3.up, Bullets.Kind.Glass, 1, Color.white); NpcLine(crewPartner, "I said DOWN!", 2); Hud.Say("Somebody heard that. Fifteen seconds gone.", Hud.Coral, 2.5f); }
        }

        void StopBell() { if (jobBell != null) Destroy(jobBell.gameObject); jobBell = null; }

        void AlarmTick(float dt, bool inside)
        {
            float was = scoreClock; scoreClock -= dt; int left = Mathf.CeilToInt(Mathf.Max(0, scoreClock)); jobClockText.text = scoreClock > 0 ? left / 60 + ":" + (left % 60).ToString("00") : ""; jobClockText.color = left <= 15 ? Color.Lerp(Hud.Coral, Color.white, Mathf.PingPong(Time.time * 3, 1) * 0.6f) : Color.white;
            if (was > 30 && scoreClock <= 30 && inside) NpcLine(crewPartner, "Thirty seconds!", 2);
            if (was > 10 && scoreClock <= 10) { if (Hand0.Bad == ScoreHand.Flaw.Shaky && job != JobPhase.Ride && !jobGone) CrewFlees("I can hear sirens. I'm sorry. I'm gone."); else if (inside) NpcLine(crewPartner, "Ten! Out, out, out!", 2); }
            if (sc == 0 && jobGuardAt < 900 && jobWay != 1 && (jobGuardAt -= dt) <= 0) { jobGuardAt = 999; GuardDraws(); }
            if (scoreClock <= 0 && !jobPolice && !VaultTooLate()) PoliceComing(3);
        }

        /// You never looked at the man on the door, so you didn't know about the second gun.
        void GuardDraws()
        {
            var g = jewelGuard; if (g?.Body == null || g.Body.Limp) return; var at = g.Body.transform.position; NpcLine(crewPartner, "He's got a gun on his ankle!", 2.5f); jewelFolk.Remove(g); Destroy(g.Body.gameObject); jewelGuard = null; SpawnFoe(0, at, 4, 60, true, 1, 1, "Earl");
        }

        void PoliceComing(int stars)
        {
            jobPolice = true; Save.wanted = Mathf.Max(Save.wanted, stars); int sent = 0; var me = MePos; foreach (var n in StreetNodes()) if (sent < 2 && Flat(n - me).magnitude is > 70 and < 260) { SpawnCruiser(n, Quaternion.LookRotation(Flat(me - n) + Vector3.forward * 1e-4f).eulerAngles.y); sent++; }
            RadioHears(ScoreNews[sc], null);
        }

        // ---------- Quiet ----------

        void QuietTick(float dt, Vector3 me, bool inside)
        {
            if (!inside)
            {
                if (job == JobPhase.Out || scoreBackOpen) return; if (Flat(me - Town.JewelAlley).magnitude > 1.6f) { jobHold = 0; return; }
                // The lock. Knowing which one it is makes it twice as quick.
                float need = HasShot(4) ? 3.5f : 7; JobButton("key", null, jobHold / need); if (scoreHeld || jobHeld) { if (jobHold == 0 || (int)(jobHold / 1.3f) != (int)((jobHold + dt) / 1.3f)) Sfx(UnityEngine.Random.value < 0.5f ? "lock_pick" : "lock_pick_b", 0.7f); jobHold += dt; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.Repair); } else HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None);
                if (jobHold < need) return; jobHold = 0; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); scoreBackOpen = true; Sfx("lock_open", 0.9f); Mask(true); jobBlind = (HasShot(3) ? 75 : 30) + 90 * Hand1.Skill; NpcLine(crewPartner, "Cameras are asleep. You've got about " + Mathf.RoundToInt(jobBlind / 10) * 10 + " seconds.", 4); return;
            }
            var g = jewelGuard; if (!jobAlarm && g?.Body != null && !jobTied) { GuardWalk(dt, GuardNight, 1.25f); if (GuardSees(me, dt) || CameraSees(me)) { Alarm(60); if (g.Body != null) { NpcLine(g.Body, "Hey! HEY!", 2); g.Body.LookAt = me + Vector3.up * 1.5f; } } }
            // From behind, he goes to sleep on the floor with his hands tied.
            if (!jobTied && g?.Body != null)
            {
                var to = Flat(me - g.Body.transform.position); if (to.magnitude < 1.5f && (jobAlarm || Vector3.Angle(g.Body.transform.forward, to) > 95)) { JobButton("handshake", null, jobTie / 1.4f, Hud.Coral); if (scoreHeld || jobHeld) { g.Pause = 1; jobTie += dt; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.Tie); if (jobTie > 1.4f) TieGuard(); } else { jobTie = 0; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); } return; }
            }
            if (jobAlarm) { Smash(me); return; }
            var c = CaseNear(me); if (c == null) { jobHold = 0; jobCutting = null; return; } if (c != jobCutting) { jobCutting = c; jobHold = 0; }
            float cut = c.Broken ? 0.7f : c.Kind == 4 ? 6 : 2.8f; JobButton(c.Broken ? "money-bag" : "gem-stone", null, jobHold / cut, c.Broken ? Hud.Mint : (Color?)null);
            if (!(scoreHeld || jobHeld)) { jobHold = Mathf.Max(0, jobHold - dt * 2); HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); return; }
            if (jobHold == 0) Sfx("impactGlass_light_001", 0.25f); jobHold += dt; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.Wipe); if (jobHold < cut) return; jobHold = 0; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None);
            if (c.Broken) Bag(c); else { c.Broken = true; if (c.Pane != null) Destroy(c.Pane); Sfx("ui_click_002", 0.4f); }
        }

        void TieGuard()
        {
            jobTied = true; jobTie = 0; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); var b = jewelGuard.Body; WoundPose.On(b).Arms = WoundPose.Hands.Head; b.Play("sitdown", false, true); b.LookAt = null; if (guardTorch != null) guardTorch.enabled = false; Sfx("impactSoft_medium_000", 0.6f); Hud.Say("Tied up.", Hud.Gold, 1.6f);
        }

        /// In his flashlight, with nothing between you. It takes him a moment to believe it.
        bool GuardSees(Vector3 me, float dt)
        {
            var t = jewelGuard.Body.transform; var to = Flat(me - t.position); float d = to.magnitude; bool room = me.z < Town.JewelZ + Town.JewelShop == t.position.z < Town.JewelZ + Town.JewelShop;
            bool sees = room && (d < 9.5f && Vector3.Angle(t.forward, to) < 30 || d < 1.1f); jobSeen = Mathf.Max(0, jobSeen + (sees ? dt * (d < 4 ? 2.2f : 1) : -dt * 0.6f)); if (sees && jobSeen < dt * 3) Hud.Say("He's looking your way.", Hud.Coral, 1); return jobSeen > 1.1f;
        }

        bool CameraSees(Vector3 me)
        {
            if (scoreEyes > 0) return false; var p = me + Vector3.up * 1.2f; for (int i = 0; i < jewelCams.Count; i++) { if (jewelCams[i] == null) continue; var to = p - jewelCams[i].position; bool room = me.z < Town.JewelZ + Town.JewelShop == jewelCams[i].position.z < Town.JewelZ + Town.JewelShop; if (room && to.magnitude < 11 && Vector3.Angle(jewelCams[i].forward, to) < 22) return true; }
            return false;
        }

        // ---------- In disguise ----------

        static readonly (int photo, string ask, string right, string wrongA, string wrongB)[] Quiz =
        {
            (2, "\"If you're from the insurance, you'll know what the Halcyon sits under.\"", "A glass bell", "Steel bars", "Nothing at all"),
            (1, "\"And the man on my door. Your office cleared him. His name?\"", "Earl", "Vince", "Raymond"),
            (3, "\"One more. Where did your people put the alarm panel?\"", "In the back office", "Under the counter", "By the front door"),
        };

        void TalkInTick(Vector3 me, bool inside)
        {
            if (jobAlarm) { if (inside) Smash(me); return; }
            if (!inside || jobTalking || jobTaken > 0 || jewelBoss?.Body == null) return; if (Flat(me - jewelBoss.Body.transform.position).magnitude > 3.1f) return;
            JobButton("speech-balloon", () => { jobTalking = true; HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.Clipboard); NpcLine(crewPartner, "Good afternoon. Annual review. We'll need the big one and the high shelf.", 4); StartCoroutine(Ask(0)); }, 0, Hud.Gold);
        }

        Avatar QuizBoss => sc == 0 ? jewelBoss?.Body : sc == 4 ? EvClerk : sc == 6 ? HoldIn?.People["loadmaster"] : sc == 7 ? trainBoss : sc == VaultScore ? VaultChair : sc == BreakScore ? gateCop : BankPerson("boss");
        IEnumerator Ask(int n)
        {
            yield return new WaitForSeconds(n == 0 ? 3.6f : 1.6f); if (!ScoreOn || QuizBoss == null) yield break; var q = sc == 0 ? Quiz[n] : sc == 4 ? EvidenceQuiz[n] : sc == 6 ? CargoQuiz[n] : sc == 7 ? TrainQuiz[n] : sc == VaultScore ? VaultQuiz[n] : sc == BreakScore ? BreakQuiz[n] : BankQuiz[n]; bool know = HasShot(q.photo);
            string[] say = { q.right, q.wrongA, q.wrongB }; var items = new List<RadialDial.Item>(); int turn = (Save.day + n * 2) % 3;
            for (int i = 0; i < 3; i++) { int k = (i + turn) % 3; items.Add(new RadialDial.Item { Label = say[k], Sub = know && k == 0 ? "You have a picture of it" : know ? "" : "You never got a picture", Art = ActIcons.Art(know && k == 0 ? "camera-with-flash" : "speech-balloon"), Tint = know && k == 0 ? Hud.Mint : Hud.Glass, Pick = () => Answer(n, k == 0) }); }
            Hud.OpenDial(sc == 0 ? "Mr. Halcyon" : sc == 4 ? "Officer Pruitt" : sc == 6 ? "Gus Hallam" : sc == 7 ? "Mr. Abernathy" : sc == VaultScore ? "The Chair" : sc == BreakScore ? "Officer Tully" : "Eleanor Vance", items, new RadialDial.Options { Icon = "user", Text = q.ask, MustPick = true });
        }

        void Answer(int n, bool right)
        {
            if (!ScoreOn) return; if (!right) { jobMissed++; if (jobMissed == 1 && Hand1.Skill > 0.8f) NpcLine(crewPartner, "My colleague is new. You'll have to forgive them.", 3); }
            if (jobMissed > (Hand1.Skill > 0.8f ? 1 : 0)) { jobTalking = false; NpcLine(QuizBoss, sc == BreakScore ? "Marshals come Thursdays. What's today? Hey. HEY!" : sc == VaultScore ? "There is no Silver Bay chapter. There never was. Guards!" : sc == 0 ? "I'm going to call your office. Earl? The door, please." : sc == 4 ? "Uh-huh. Sarge? Sarge! Got two funny ones back here." : sc == 7 ? "I have worked this line for thirty-one years, and that is nonsense. Dutch!" : sc == 6 ? "Huh. That ain't right. That ain't right at all. Hey, Security!" : "That isn't right. Stay where you are, please.", 3); StartCoroutine(Blown()); return; }
            if (right) NpcLine(QuizBoss, sc == BreakScore ? n == 2 ? "Sign here, and here. Banks! Bring up A4." : n == 1 ? "All four. One of them's even awake." : "Oh, take that one. Please. The singing." : sc == VaultScore ? n == 2 ? "Correct. He only ever calls when he's hungry." : n == 1 ? "They do. Mind the tails." : "And nobody sits in it. Good." : sc == 7 ? n == 2 ? "Very well. Open her up, and be quick. I have a schedule." : n == 1 ? "Dutch. Of course it was Dutch." : "Hm. So somebody down there does read my letters." : sc == 6 ? n == 2 ? "Sign here. You got till the fuel truck's done, then I'm shutting her up." : n == 1 ? "Damn right. Took me nine years to get that handle to stick there." : "Knew it. My knees knew it." : sc == 4 ? n == 2 ? "Fine. Sign here, here and here. Gate's open." : "Mm. Seven letters, 'nervous'. Go on." : sc == 1 ? n == 2 ? "That's all in order. I'll open her up for you." : "Mm-hm. Go on." : n == 2 ? "Very good. You can't be too careful. Nadia, open the cases for them." : "Mm. Quite right.", 2.6f); if (n < 2) StartCoroutine(Ask(n + 1)); else if (sc == 1) { jobTalking = false; BankTrusts(); } else if (sc == 4) { jobTalking = false; ClerkSigns(); } else if (sc == 6) { jobTalking = false; GusSigns(); } else if (sc == 7) { jobTalking = false; TrainSigns(); } else if (sc == VaultScore) StartCoroutine(Motion()); else if (sc == BreakScore) { jobTalking = false; TullySigns(); } else StartCoroutine(HandOver());
            IEnumerator Blown() { yield return new WaitForSeconds(2.2f); if (ScoreOn) { if (sc == 1) BankLoud(false); else if (sc == VaultScore) { VaultAlarm(200); VaultPanic(); } else { Alarm(60); if (sc == 6 && HoldIn != null) HoldPanic(HoldIn); if (sc == 7) TrainPanic(); if (sc == BreakScore) BreakPanic(); } } }
        }

        /// Your partner goes round with the clipboard and the cases are opened for them, one at a time.
        IEnumerator HandOver()
        {
            yield return new WaitForSeconds(1.5f); var take = new List<GlassCase>(cases.FindAll(c => c.Kind == 4)); var rest = cases.FindAll(c => c.Kind < 4 && !c.Empty); rest.Sort((a, b) => b.Worth.CompareTo(a.Worth)); take.AddRange(rest.GetRange(0, Mathf.Min(5, rest.Count)));
            foreach (var c in take) { if (!ScoreOn || jobAlarm) yield break; crewCase = c; float wait = 14; while (ScoreOn && wait > 0 && crewPartner != null && Flat(crewPartner.transform.position - c.At).magnitude > 2) { wait -= Time.deltaTime; yield return null; } if (!ScoreOn || jobAlarm || crewPartner == null) yield break; HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.Write); yield return new WaitForSeconds(1.4f); if (!ScoreOn) yield break; c.Broken = true; Bag(c); HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.Clipboard); }
            crewCase = null; jobTalking = false; if (ScoreOn) { NpcLine(jewelBoss?.Body, "You'll have it back by Friday, of course.", 3); yield return new WaitForSeconds(2.5f); if (crewPartner != null) NpcLine(crewPartner, "Walk. Don't run.", 2.5f); }
        }

        // ---------- Your partner ----------

        /// Where along the ring of aisles something is, in metres from the front door.
        static float OnRing(Vector3 p, out Vector3 at)
        {
            float best = 1e9f, where = 0, sum = 0; at = GuardDay[0]; for (int i = 0; i < GuardDay.Length; i++) { Vector3 a = GuardDay[i], b = GuardDay[(i + 1) % GuardDay.Length], ab = b - a; float len = ab.magnitude, k = Mathf.Clamp01(Vector3.Dot(Flat(p - a), ab) / (len * len)); var q = a + ab * k; float d = Flat(p - q).sqrMagnitude; if (d < best) { best = d; where = sum + len * k; at = q; } sum += len; }
            return where;
        }
        static float RingLength { get { float s = 0; for (int i = 0; i < GuardDay.Length; i++) s += (GuardDay[(i + 1) % GuardDay.Length] - GuardDay[i]).magnitude; return s; } }
        static Vector3 RingAt(float s) { float all = RingLength; s = Mathf.Repeat(s, all); for (int i = 0; i < GuardDay.Length; i++) { Vector3 a = GuardDay[i], b = GuardDay[(i + 1) % GuardDay.Length]; float len = (b - a).magnitude; if (s <= len) return a + (b - a) * (s / len); s -= len; } return GuardDay[0]; }

        void PartnerTick(float dt, Vector3 me, bool inside)
        {
            var t = crewPartner.transform; var p = Flat(t.position); var you = Flat(me); if ((jobTrail.Count == 0 || (jobTrail[jobTrail.Count - 1] - you).magnitude > 0.35f) && !InCar) { jobTrail.Add(you); if (jobTrail.Count > 400) jobTrail.RemoveAt(0); }
            bool theirs = sc == 0 && InJewel(t.position); Vector3 go = p; float pace = 1.5f; bool work = jobAlarm && jobWay == 0 && scoreClock > 12 && theirs;
            // Cases of their own to empty while the clock runs.
            if (work && crewCase == null) { float best = 1e9f; foreach (var c in cases) { if (c.Empty || c.Kind == 4 || Flat(c.At - you).magnitude < 1.8f) continue; float d = Flat(c.At - p).magnitude; if (d < best) { best = d; crewCase = c; } } }
            if (!work && jobWay == 0) crewCase = null;
            if (partnerAt != null && (partnerThere || (you - Flat(partnerAt.Value)).magnitude < 3.2f)) { go = Flat(partnerAt.Value); partnerThere = (go - p).magnitude < 0.12f; if (partnerThere) { t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.Euler(0, partnerYaw, 0), 300 * dt); crewPartner.Play("idle", false, true); return; } }
            else if (crewCase != null && theirs)
            {
                float here = OnRing(p, out var onRing), there = OnRing(crewCase.At, out var stand); if ((p - Flat(stand)).magnitude < 0.25f)
                {
                    t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(Flat(crewCase.At - t.position) + Vector3.forward * 1e-4f), 400 * dt); crewPartner.Play(jobPartnerBusy > 0.2f && jobWay == 0 ? "punch" : "idle", false, true);
                    if (jobWay == 0) { if (crewCase.Empty) { crewCase = null; jobPartnerBusy = 0; return; } jobPartnerBusy += dt; float need = (Hand1.Bad == ScoreHand.Flaw.Slow ? 9.5f : 7.5f) - 2.5f * Hand1.Skill; if (!crewCase.Broken && jobPartnerBusy > 0.8f) HitCase(crewCase, 0.6f); if (jobPartnerBusy > need) { int got = EmptyCase(crewCase); jobBag += got; if (got > 0) jobTaken++; crewCase = null; jobPartnerBusy = 0; } }
                    return;
                }
                float all = RingLength, way = Mathf.DeltaAngle(here / all * 360, there / all * 360) / 360 * all; go = Flat((p - Flat(onRing)).magnitude > 0.3f ? onRing : RingAt(here + Mathf.Clamp(way, -0.6f, 0.6f))); pace = jobWay == 0 ? 2.6f : 1.3f;
            }
            else
            {
                // Otherwise they come along behind you, exactly the way you went.
                int near = 0; float d = 1e9f; for (int i = 0; i < jobTrail.Count; i++) { float q = (jobTrail[i] - p).sqrMagnitude; if (q <= d) { d = q; near = i; } } float gap = 0; for (int i = near; i + 1 < jobTrail.Count; i++) gap += (jobTrail[i + 1] - jobTrail[i]).magnitude;
                if (gap > 1.7f) go = jobTrail[Mathf.Min(jobTrail.Count - 1, near + 1)]; pace = gap > 5 ? 4.6f : gap > 3 ? 2.9f : 1.7f; if (gap > 30) { var hop = jobTrail[Mathf.Max(0, jobTrail.Count - 6)]; if ((hop - you).magnitude > 30) hop = you; hop.y = you.y == 0 ? You.transform.position.y : you.y; t.position = hop; return; }
            }
            var step = go - p; float far = step.magnitude; if (far < 0.05f) { crewPartner.Play("idle", false, true); return; }
            var to = p + step / far * Mathf.Min(far, pace * dt); to.y = ShopIn != null ? You.transform.position.y : sc == 3 && Town.OnVesper(to.x, to.z) ? Town.VesperFloor(to.x) : Town.GroundY(to.x, to.z, t.position.y); t.position = to; t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(step), 420 * dt); crewPartner.Play(pace > 2.4f ? "run" : "walk", false, true);
        }

        // ---------- Out the door ----------

        void StepOut()
        {
            job = JobPhase.Out; jobTalking = false; crewCase = null; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None);
            if (jobAlarm && !jobPolice) { int stars = scoreClock > 30 ? 1 : 2; PoliceComing(stars); }
            if (evFire > 0) { evFire = 0; BankNote("", Color.white); StopBell(); } Hud.Say(sc == BreakScore ? JobGot || breakPalState == 1 ? PalName + " is out. To the car." : "Without them?" : "$" + jobBag.ToString("N0") + " in the bag", Hud.Gold, 3); if (!jobGone) SetWaypoint(Plan.Wait(), Hand0.Name); else NpcLine(crewPartner, "The car's gone! Split up. I'll find you at the hideout.", 3.5f);
        }

        void OutTick(Vector3 me)
        {
            if (!jobGone && crewCar != null && !InCar && Flat(me - crewCar.transform.position).magnitude < 3.4f) JobButton("key", GetIn, 0, Hud.Mint);
            // On your own wheels or your own feet: it's over when nobody is looking for you any more.
            float far = Flat(me - (cargoAway ? Plan.Wait() : Plan.Front())).magnitude; if (Save.wanted == 0 && far > 200 && (sc != 3 || Flat(me - Plan.Wait()).magnitude > 200 && !boating)) JobDone();
        }

        /// They've had enough. Whoever is still inside walks.
        void CrewFlees(string line) { if (jobGone || crewCar == null) return; jobGone = true; Hud.Say(Hand0.Name + ": " + line, Hud.Coral, 3.5f); crewBot = AwayRoute(false) is { } r ? new RaceDriver(crewCar, r, 7, 24, 0.9f, RaceLine.Side) : null; crewLeaving = true; }

        void CrewLeaves()
        {
            if (crewCar == null || crewBot == null) { crewLeaving = false; return; } crewBot.Step(Time.deltaTime, true); if (!crewBot.Done && Flat(crewCar.transform.position - MePos).magnitude < 220) return;
            crewLeaving = false; crewBot = null; if (job == JobPhase.Off) DropHands(); else { Destroy(crewCar.gameObject); crewCar = null; }
        }

        /// Every street corner where you are that goes somewhere, at home or abroad.
        IEnumerable<Vector3> StreetNodes()
        {
            if (LandHere == null) { foreach (var n in Town.Nodes) if (n.Links.Count > 1) yield return n.P; yield break; } EnsureRoadGraph(); foreach (var n in rNodes) if (n.Adj.Count > 1) yield return n.P;
        }

        /// A way out of the alley: to near where you left your own car if that's a decent drive, otherwise somewhere quiet about a kilometre off.
        RaceLine AwayRoute(bool toYourCar)
        {
            Vector3 from = crewCar.transform.position; Vector3? to = null; if (toYourCar && crewOld != null && Flat(crewOld.transform.position - from).magnitude is > 350 and < 1700) to = crewOld.transform.position; float best = 1e9f;
            if (to == null) foreach (var n in StreetNodes()) { float d = Flat(n - from).magnitude; if (d < 600 || d > 1300) continue; float off = Mathf.Abs(d - 900) + Mathf.PerlinNoise(n.x * 0.013f + Save.day, n.z * 0.013f) * 300; if (off < best) { best = off; to = n; } }
            // Right at the end of a road there may be nothing at that distance: then as far down it as it goes.
            if (to == null) { best = 250; foreach (var n in StreetNodes()) { float d = Flat(n - from).magnitude; if (d > best && d < 2600) { best = d; to = n; } } }
            if (to == null) return null; if (OffTheRoad(from)) { var gate = new Vector3(792, 0, 1290); var on = RoadRoute(gate, to.Value, null, Vector3.right); if (on.Count < 2) return null; on.Insert(0, new Vector3(from.x, 0, 1292.4f)); return RaceLine.Of(on, 0); } var pts = RoadRoute(from, to.Value, null, crewCar.transform.forward); return pts.Count < 2 ? null : RaceLine.Of(pts, Town.GroundY(from.x, from.z, from.y));
        }

        void GetIn()
        {
            if (InCar || crewCar == null || jobGone) return; crewOld = MyCar; var line = AwayRoute(true); if (line == null || line.P.Count < 20) { crewOld = null; NpcLine(crewPartner, "Street's blocked. Take your own car!", 3); jobGone = true; return; }
            jobButtonUp = false; Unmask(); StopBell(); job = JobPhase.Ride; crewRide = true; MyCar = crewCar; crewCar.transform.SetParent(transform, true); crewCar.Ai = false; EnterCar(); crewCar.Ai = true; if (crewPartner != null) crewPartner.gameObject.SetActive(false); if (breakPal != null && breakPalState == 1) breakPal.gameObject.SetActive(false);
            crewBot = new RaceDriver(crewCar, line, Mathf.Lerp(7, 11, Hand0.Skill), Mathf.Lerp(27, 42, Hand0.Skill), Mathf.Lerp(0.75f, 1.2f, Hand0.Skill), RaceLine.Side); if (sc == 7) crewBot.Facing(crewCar.transform.eulerAngles.y); jobPick = 0; Hud.Say(Hand0.Name + ": " + (Save.wanted > 0 ? "Hold on to something." : "Nice and easy."), Hud.Gold, 3); if (Save.wanted == 0) crewBot.Top = line.Length > 1500 ? 24 : 15;
        }

        void GetawayTick(float dt)
        {
            if (!InCar || crewCar == null || crewBot == null) { if (!InCar) GetawayOver(); return; }
            scoreClock = -1; jobClockText.text = ""; crewBot.Step(dt, true);
            // A good driver loses them a star at a time.
            if (Save.wanted > 0 && (jobPick += dt) > Mathf.Lerp(16, 7, Hand0.Skill)) { jobPick = 0; Save.wanted--; Hud.Say(Save.wanted == 0 ? Hand0.Name + ": They're gone." : Hand0.Name + ": That's one less.", Hud.Gold, 2); if (Save.wanted == 0) ClearCruisers(); }
            if (!crewBot.Done) return; if (Save.wanted > 0) { Save.wanted = 0; ClearCruisers(); } crewCar.Stop(); ExitCar(); if (!InCar) GetawayOver();
        }

        /// Stepping out of their car: they pull away, and yours is where you left it.
        void GetawayOver()
        {
            if (!crewRide) return; crewRide = false; MyCar = crewOld; crewOld = null; PlaceCarThing(); if (crewCar != null) { crewCar.transform.SetParent(crewRoot != null ? crewRoot.transform : transform, true); crewCar.Ai = true; crewCar.Running = true; if (AwayRoute(false) is { } r) { crewBot = new RaceDriver(crewCar, r, 6, 17, 0.8f, RaceLine.Side); crewLeaving = true; } else { crewBot = null; DropHands(); } }
            if (ScoreOn) JobDone();
        }

        void JobDone()
        {
            if (sc == 4) EvidenceHome(); if (sc == 5) GalaOver(!jobAlarm); if (sc == BreakScore) { if (breakSelf) { BreakOver(); job = JobPhase.Off; jobClockText.text = ""; StopBell(); Unmask(); jobButtonUp = false; ShowScoreButton(null); if (!crewLeaving) DropHands(); Toast("You're out, and you owe them a drink."); return; } BreakHome(); }
            var s = SC; s.bag = jobBag; s.star = jobStar; s.times++; bool clean = !jobAlarm; FinishScore(s); if (!crewLeaving) DropHands(); if (jobBag <= 0) { Toast(sc == BreakScore ? "You came home without them." : "Empty hands. They'll be sweeping up glass for a week."); return; }
            GainXp(Skill.Charisma, jobWay == 2 ? 120 : 30); Sfx("jingle_skill", 0.6f); Notify("scoresplit", Hand0.Name, (clean ? "Nobody even knows yet. " : "They're looking for two people in masks. ") + "Come split it on the table in the hideout: $" + jobBag.ToString("N0") + ".", null, null, 8); if (clean) RadioHears("clean " + ScoreNews[sc], null); if (sc == 1) BankInsured(clean);
        }

        void FinishScore(ScoreSave s) { VesperOver(); CargoOver(); TrainOver(); VaultOver(); BreakOver(); job = JobPhase.Off; if (bankText != null) bankText.text = ""; s.doneDay = Save.day; s.planned = s.gear = false; s.photos = 0; jobClockText.text = ""; StopBell(); Unmask(); scoreEyes = 0; scoreShut = false; jobButtonUp = false; ShowScoreButton(null); Save.Write(); }

        /// Caught, or knocked cold: the bag goes with whoever has it.
        void ScoreLost()
        {
            if (!ScoreOn) return; if (breakSelf) { bool sat = crewRide; EndJobQuietlyRide(sat); return; } bool rode = crewRide; var s = SC; s.times++; if (sc == 5) { int lost = jobBag; jobBag = 0; GalaOver(false); jobBag = lost; } FinishScore(s); if (rode && InCar) { crewCar.Stop(); ExitCar(); } if (crewRide) { crewRide = false; MyCar = crewOld; crewOld = null; PlaceCarThing(); } crewBot = null; if (crewCar != null) Destroy(crewCar.gameObject); DropHands(); Hud.Say(jobBag > 0 ? "The bag's gone. $" + jobBag.ToString("N0") + "." : "It's over.", Hud.Coral, 4);
        }

        /// Caught again on the way out: no score to lose, only the ride.
        void EndJobQuietlyRide(bool rode)
        {
            if (rode && InCar) { crewCar.Stop(); ExitCar(); } if (crewRide) { crewRide = false; MyCar = crewOld; crewOld = null; PlaceCarThing(); } crewBot = null; if (crewCar != null) Destroy(crewCar.gameObject); EndJobQuietly();
        }

        // ---------- The split ----------

        void OpenSplit()
        {
            var s = SC; if (s.bag <= 0) return; ScoreHand a = Hand0, b = Hand1; float ca = CutOf(s.driver), cb = CutOf(s.partner); int cutA = Mathf.RoundToInt(s.bag * ca), cutB = Mathf.RoundToInt(s.bag * cb), you = s.bag - cutA - cutB; var greedy = a.Bad == ScoreHand.Flaw.Greedy && ca > 0 ? a : b.Bad == ScoreHand.Flaw.Greedy && cb > 0 ? b : null; int more = greedy == null ? 0 : Mathf.RoundToInt(s.bag * 0.08f); ShowPiles(new[] { cutA, you, cutB });
            var items = new List<RadialDial.Item> { new RadialDial.Item { Label = greedy == null ? "Split it" : "Same as we said", Tag = "$" + you.ToString("N0"), Sub = greedy == null ? "Yours, in cash that needs washing" : greedy.Name + " won't like it, and people who don't like it talk", Art = ActIcons.Art("handshake"), Tint = Hud.Mint, Pick = () => Split(you, false) } };
            if (greedy != null) items.Add(new RadialDial.Item { Label = "Give them more", Tag = "$" + (you - more).ToString("N0"), Sub = "Everybody goes home happy and quiet", Art = ActIcons.Art("money-with-wings"), Tint = Hud.Gold, Pick = () => Split(you - more, true) });
            items.Add(new RadialDial.Item { Label = "Count it again", Sub = "Leave it on the table for now", Icon = "cross-mark", Pick = ClearPiles });
            Hud.OpenDial("$" + s.bag.ToString("N0") + " on the table", items, new RadialDial.Options { Icon = "money", Confirm = true, Text = a.Name + " takes " + Mathf.RoundToInt(ca * 100) + "%. " + b.Name + " takes " + Mathf.RoundToInt(cb * 100) + "%." + (greedy != null ? "\n\n" + greedy.Name + ": \"I took the risk. I want eight more points.\"" : ""), Closed = ClearPiles });
        }

        GameObject piles;
        /// Banded stacks on the table, as many as the money is worth.
        void ShowPiles(int[] sums)
        {
            ClearPiles(); piles = new GameObject("The take"); piles.transform.SetParent(SecretRoom.transform, false); var c = SecretRoom.PlanTable.transform.position + Vector3.up * 1.0f; var k = new Kit { Chart = true }; var paper = Shapes.Mat(Shapes.Hex("#8FA889"), 0.1f); var edge = Shapes.Mat(Shapes.Hex("#DDE3D2"), 0.1f); var band = Shapes.Mat(Shapes.Hex("#D9B65A"), 0.2f);
            for (int p = 0; p < sums.Length; p++) { int n = Mathf.Clamp(sums[p] / 1000, 1, 120); for (int i = 0; i < n; i++) { int col = i % 6, row = i / 6; var at = c + new Vector3((p - 1) * 0.62f + (col % 3 - 1) * 0.165f, 0.012f + row * 0.023f, -0.42f + (col / 3) * 0.085f); float yaw = ((i * 37 + p * 11) % 9) - 4; k.Box(edge, at, new Vector3(0.152f, 0.02f, 0.064f), yaw); k.Box(paper, at + Vector3.up * 0.0102f, new Vector3(0.152f, 0.0012f, 0.064f), yaw); k.Box(band, at, new Vector3(0.026f, 0.0225f, 0.0655f), yaw); } } k.Build(piles.transform, "Money");
        }
        void ClearPiles() { if (piles != null) Destroy(piles); piles = null; }

        void Split(int you, bool happy)
        {
            var s = SC; if (s.bag <= 0) return; ScoreHand a = Hand0, b = Hand1; Save.dirty += you; s.bag = 0; s.star = 0; Sfx("jingle_money", 0.8f); Hud.Say("+$" + you.ToString("N0"), Hud.Mint, 3); ClearPiles();
            // Somebody with a loose mouth, or somebody you short-changed.
            int who = a.Bad == ScoreHand.Flaw.Talks || !happy && a.Bad == ScoreHand.Flaw.Greedy && CutOf(s.driver) > 0 ? s.driver : b.Bad == ScoreHand.Flaw.Talks || !happy && b.Bad == ScoreHand.Flaw.Greedy && CutOf(s.partner) > 0 ? s.partner : -1; bool will = who >= 0 && (ScoreHand.All[who].Bad == ScoreHand.Flaw.Talks || UnityEngine.Random.value < 0.6f); s.talker = will ? who : -1; s.talkDay = will ? Save.day + UnityEngine.Random.Range(2, 5) : -1; Toast("Lie low for a few days."); Save.Write();
        }

        void TalkTick(int which, ScoreSave s)
        {
            if (s.talker < 0 || s.talkDay < 0 || Save.day < s.talkDay || Save.minute < 9 * 60 || Hud.Busy || InFight || InCar) return; var h = ScoreHand.All[s.talker]; s.talkDay = -1;
            Notify("scoretalk", "A friend", h.Name + " has been buying drinks and telling a story about " + BigScores[which].TalkTold + ". You should do something about that.", "Deal with it", () => Hud.OpenDial(h.Name + " is talking", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Pay them", Tag = "$6,000", Sub = "It stops tonight", Art = ActIcons.Art("money-with-wings"), Tint = Hud.Gold, Enabled = CanBuy(Save, 6000), Pick = () => { Spend(6000, "Keeping " + h.Name + " quiet"); s.talker = -1; Toast(h.Name + " has forgotten the whole thing."); } },
                new RadialDial.Item { Label = "Scare them", Sub = "Free, and it usually works", Art = ActIcons.Art("warning"), Tint = Hud.Coral, Pick = () => { s.talker = -1; if (UnityEngine.Random.value < 0.65f) Toast(h.Name + " left town for a while."); else Heard(h, 20); } },
                new RadialDial.Item { Label = "Let it go", Sub = "The police read the same bars", Art = ActIcons.Art("speech-balloon"), Pick = () => { s.talker = -1; Heard(h, 35); } },
            }, new RadialDial.Options { Icon = "user", Confirm = true, MustPick = true, Text = "Whatever " + h.Name + " says next, the police will hear by morning." }), 12);
            void Heard(ScoreHand who, int heat) { Save.heat = Mathf.Min(100, Save.heat + heat); Toast("The police heard " + who.Name + "'s story. They're watching you now.", true); }
        }
    }
}
