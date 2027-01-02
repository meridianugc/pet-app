using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The evidence room at Maple Police. A fire drill: pull the red handle, and everybody with a badge goes and stands in the
    /// street. At night: past Officer Cole, through the card door and between the racks while the patrol walks them. In a good
    /// suit: two detectives, one clerk, three questions and a form for five boxes. Somewhere in there is a box with your name
    /// on it, and everything they ever took from you is in it.
    public partial class Life
    {
        Workplace evRoom, evSet, evFresh; bool evOpen, evGate, evMine, evFile, evCalled, evArmed; float evSwing, evGateSwing, evFire, evLeft, evLimit, evNap, evOut; JewelPerson evCole, evLowe; readonly List<(Avatar a, List<Vector3> way)> evRunners = new List<(Avatar, List<Vector3>)>();
        Workplace InStation => ShopIn != null && visitJob == "police" && ShopIn != evRoom ? ShopIn : AtWork && Save.career == "police" && jobRooms.TryGetValue("police", out var w) ? w : null;
        Workplace EvIn => evRoom != null && ShopIn == evRoom ? evRoom : null;
        bool JobGot => jobBag > 0 || evMine || evFile;
        static readonly Vector3 PoliceStand = new Vector3(-35, 0, -66.4f);

        ScorePlan EvidencePlan() => new ScorePlan
        {
            Place = "Maple Police", Job = "the evidence job", From = "Badge with no name",
            Tip = "You know everything we ever took off you? It's all in one room, in boxes, with your name spelled wrong. One card door, one clerk who does the crossword, and four racks. I never said this. I mean that more than usual.",
            CaseHint = "Case it first. Walk in like anybody can: the front, the case board, the card door at the far end, Sergeant Diaz, and the fire alarm.", TalkTold = "a police station",
            Shots = new[] { "The front", "The case board", "The card door", "Sergeant Diaz", "The fire alarm" }, Gear = new[] { 5000, 12000, 8500 }, WayName = new[] { "Fire drill", "Night shift", "Detectives" }, WayArt = new[] { "bell", "crescent-moon", "necktie" },
            GearWhat = new[] { "two orange vests, a clipboard and a bag that folds small", "a card copier, soft shoes and lock picks", "two gray suits, two gold shields and a form in triplicate" },
            With = new[] { ScoreHand.Job.Muscle, ScoreHand.Job.Hacker, ScoreHand.Job.Face }, When = new[] { "between eight in the morning and eight at night", "after midnight, before five", "while the clerk's in, nine to five" },
            Opener = new[] { "The red handle's at the far end, by the card door. After you.", "Cole walks the front room all night. Wait till he turns his back.", "You're Detective Marsh. I'm Detective Marsh. No relation." },
            Time = way => way == 0 ? Save.minute >= 8 * 60 && Save.minute < 20 * 60 : way == 1 ? Save.minute < 5 * 60 : Save.minute >= 9 * 60 && Save.minute < 16 * 60 + 40, Front = () => PoliceStand, Wait = EvidenceCurb, Start = _ => PoliceStand,
            Snoop = () => InStation != null, Around = () => InStation != null || Flat(You.transform.position - PoliceStand).magnitude < 50 && ShopIn == null, Spot = EvidenceShot, CanSee = (n, eye) => n == 0 == (InStation == null), Model = EvidenceModel,
        };

        static readonly (int photo, string ask, string right, string wrongA, string wrongB)[] EvidenceQuiz =
        {
            (1, "\"Which case? The one on the board?\"", "The one with the red string", "The one with the harbor map", "Something about a boat"),
            (3, "\"Who signed off on it?\"", "Sergeant Diaz", "Sergeant Cole", "The mayor"),
            (2, "\"And how'd you two get back here?\"", "The card door, end of the room", "The back gate", "Through the garage"),
        };

        Vector3? evCurb; float evYaw; Vector3 EvidenceCurb() { if (evCurb == null) evCurb = CurbBy(PoliceStand, out evYaw); BigScores[4].WaitYaw = evYaw; return evCurb.Value; }

        (Vector3 at, float reach) EvidenceShot(int n)
        {
            var w = InStation; if (n == 0) return (new Vector3(-35, 4, -68), 36); if (w == null) return (Vector3.zero, 0);
            return n == 1 ? (w.P0(8, 1.6f, 11.8f), 10) : n == 2 ? (w.EvidenceDoorAt + Vector3.up * 1.3f, 10) : n == 3 ? ((w.People.TryGetValue("boss", out var b) ? b.transform.position : w.P0(11.6f, 0, 8.8f)) + Vector3.up * 1.4f, 8) : (w.FirePullAt, 5);
        }

        // ---------- What they take from you ----------

        int[] evHad; int evDirty, evArrests = -1, evRaids; bool evStash;
        /// Arrested or raided: whatever is suddenly missing went into a box downtown.
        void SeizedTick()
        {
            if (!Save.evSeen) { Save.evSeen = true; Save.evCash += Save.arrests * 2500 + Save.raids * 9000; int n = Mathf.Min(60, Save.arrests * 5 + Save.raids * 15); for (int g = 0; g < Save.evStock.Length && g < 3; g++) Save.evStock[g] += n / 3; }
            if (evHad == null || evHad.Length != Save.dealStock.Length) { evHad = (int[])Save.dealStock.Clone(); evArrests = Save.arrests; evRaids = Save.raids; }
            if (evArrests != Save.arrests || evRaids != Save.raids || evStash && !Save.stash) { for (int g = 0; g < evHad.Length; g++) if (evHad[g] > Save.dealStock[g]) Save.evStock[g] += evHad[g] - Save.dealStock[g]; if (evDirty > Save.dirty) Save.evCash += evDirty - Save.dirty; }
            evArrests = Save.arrests; evRaids = Save.raids; evDirty = Save.dirty; evStash = Save.stash; for (int g = 0; g < evHad.Length; g++) evHad[g] = Save.dealStock[g];
        }

        /// What's in your box, said out loud.
        string YourBox() { int bags = 0; foreach (int n in Save.evStock) bags += n; return (bags > 0 ? bags + " bags" : "") + (bags > 0 && Save.evCash > 0 ? " and " : "") + (Save.evCash > 0 ? "$" + Save.evCash.ToString("N0") : ""); }

        void EvidenceHome()
        {
            if (evMine) { string had = YourBox(); for (int g = 0; g < Save.evStock.Length; g++) { Save.dealStock[g] += Save.evStock[g]; Save.evStock[g] = 0; } Save.dirty += Save.evCash; Save.evCash = 0; if (had != "") Notify("evback", "You", "All of it, back where it belongs: " + had + ". That part's yours. Nobody gets a cut of it.", null, null, 8); }
            if (evFile) { Save.heat = 0; Save.probe = 0; Toast("No file, no case. The police have nothing on you."); } evMine = evFile = false;
        }

        // ---------- Through the card door ----------

        void EvidenceTick()
        {
            SeizedTick(); var me = You.transform.position; float dt = Time.deltaTime; var st = InStation; var ev = EvIn; bool on = ScoreOn && sc == 4, badge = Save.career == "police";
            if (ev == null) { if (evRoom != null) Stale(ref evRoom, ref evLeft); } else evLeft = 0;
            if (st == null && ev == null) { evSwing = 0; evFresh = null; if (!on) evOpen = evGate = false; return; }
            if (st != null)
            {
                // Put together while you're still in the front room, a little each frame.
                if ((on || badge) && evRoom == null) evRoom = Workplace.Build(transform, "evidence", new Vector3(820, 0, 150), true); if (evRoom != null && evRoom.Unfinished) { var clock = System.Diagnostics.Stopwatch.StartNew(); do evRoom.BuildSome(); while (evRoom.Unfinished && clock.Elapsed.TotalMilliseconds < 3); }
                if (st.EvidenceDoor == null) return; float away = Flat(me - st.EvidenceDoorAt).magnitude; bool may = on ? evOpen : badge; float was = evSwing; evSwing = Mathf.MoveTowards(evSwing, may && away < 2.1f ? 1 : 0, dt * 3); if (was == 0 && evSwing > 0) Sfx("ui_confirmation_002", 0.3f); if (was != evSwing) st.SetEvidenceDoor(evSwing);
                if (away > 1.5f) evArmed = true; if (ShopIn == st && evArmed && evSwing > 0.8f && away < 1.0f) { evArmed = false; StepOver(evRoom ??= Workplace.Build(transform, "evidence", new Vector3(820, 0, 150)), 1.5f, 2.2f, 90); }
                return;
            }
            // Back out the way you came.
            var o = ev.P0(0, 0, 0); if (evFresh != ev) { evFresh = ev; EvidenceFull(ev, on); } if (!on && badge) evGate = true;
            float gate = evGateSwing; evGateSwing = Mathf.MoveTowards(evGateSwing, evGate && (on || Flat(me - ev.GateAt).magnitude < 2) ? 1 : 0, dt * 2.4f); if (gate != evGateSwing) ev.SetEvidenceGate(evGateSwing); if (gate == 0 && evGateSwing > 0) Sfx("lock_open", 0.7f);
            if (me.x > o.x + 1.35f) evArmed = true; if (evArmed && me.x < o.x + 0.95f && Mathf.Abs(me.z - o.z - 2.2f) < 0.8f) { evArmed = false; evSwing = 1; var back = JobRoom("police"); StepOver(back, 16.6f, 1.7f, 270); back.SetEvidenceDoor(1); }
        }

        /// From one room straight into the next, facing the way you were walking.
        void StepOver(Workplace room, float x, float z, float yaw)
        {
            room.FinishBuilding(); ShopIn = room; You.ResetAll(); You.Grid = room.Grid; You.Place(room.P0(x, 0, z), yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Bounds = room.Bounds; Rig.Focus = room.Center; Rig.Yaw = 0; Rig.Pitch = 48; Rig.Distance = 18; Rig.Snap(); Rig.EnterRoom(50); Sfx("ui_open_002", 0.4f);
        }

        /// What was taken stays gone for a week, and your box is only there when there's something in it.
        void EvidenceFull(Workplace w, bool on)
        {
            bool full = Save.day - Score(4).doneDay >= 7 || Score(4).doneDay > Save.day; foreach (var l in w.Loots) { l.Gone = !full; if (l.Thing != null) l.Thing.SetActive(full); }
            w.YourThings.SetActive(YourBox() != "" && !evMine); w.YourFile.SetActive((Save.heat > 0 || Save.probe > 0 || Save.arrests > 0) && !evFile); evGateSwing = 0; w.SetEvidenceGate(0);
        }

        // ---------- The job ----------

        void EvidenceJob(float dt, Vector3 me, bool inside)
        {
            Runners(dt); if (evFire > 0) { evFire -= dt; BankNote("FIRE CREW IN  " + (int)evFire / 60 + ":" + ((int)evFire % 60).ToString("00"), evFire < 15 ? Hud.Coral : Hud.Gold); if (evFire <= 0) { BankNote("", Color.white); if (inside) { NpcLine(crewPartner, "Boots on the stairs. They know there's no fire!", 3); StopBell(); Alarm(25); } else StopBell(); } }
            if (!inside) { if (job != JobPhase.Out && !JobGot) evSet = null; return; }
            var st = InStation; var ev = EvIn; var room = st ?? ev; if (evSet != room) SetTheStation(room, st != null); if (evOut > 0) evOut -= dt;
            if (st != null)
            {
                if (jobAlarm) return; if (evCole?.Body != null && jobWay == 1) { GuardWalk(dt, ColeRound(st), 1.05f, evCole); if (Sees(evCole.Body, me, dt * (evOpen && evSwing > 0.5f ? 0.4f : 1), true, 6.2f)) { NpcLine(evCole.Body, "Hey! We're closed! Stay right there!", 3); Alarm(45); return; } }
                if (jobWay == 0 && !evCalled && Flat(me - st.FirePullAt).magnitude < 1.7f) JobButton("bell", () => PullTheHandle(st), 0, Hud.Coral);
                else if (!evOpen && jobWay == 1 && Flat(me - st.EvidenceDoorAt).magnitude < 1.7f) { if (HoldFor(dt, (HasShot(2) ? 4.5f : 9) - 2.5f * Hand1.Skill, "credit-card", "lock_pick")) { evOpen = true; Sfx("lock_open", 0.8f); NpcLine(crewPartner, "Copied. After you, Officer.", 2.5f); } }
                return;
            }
            if (ev == null) return;
            if (jobWay == 1 && !jobAlarm && evLowe?.Body != null) { GuardWalk(dt, LoweRound(ev), 1.0f, evLowe); if (Sees(evLowe.Body, me, dt, !ev.BehindRacks(me, evLowe.Body.transform.position) && me.x > ev.P0(Workplace.EvCage, 0, 0).x == evLowe.Body.transform.position.x > ev.P0(Workplace.EvCage, 0, 0).x)) { NpcLine(evLowe.Body, "Freeze! Hands off the boxes!", 3); Alarm(50); } }
            if (jobWay == 1 && !evGate && Flat(me - ev.GateAt).magnitude < 1.5f && HoldFor(dt, 5.5f - 2 * Hand1.Skill, "key", "lock_pick")) evGate = true;
            if (jobWay == 2 && !jobAlarm)
            {
                if (!evGate && !jobTalking && EvClerk != null && Flat(me - EvClerk.transform.position).magnitude < 3.6f) JobButton("speech-balloon", () => { jobTalking = true; NpcLine(crewPartner, "Marsh and Marsh, Robbery. We need to sign some boxes out.", 3.6f); StartCoroutine(Ask(0)); }, 0, Hud.Gold);
                if (evLimit > 0) { evLimit -= dt; BankNote(bankMay > 0 ? bankMay + (bankMay == 1 ? " box" : " boxes") + " on the form" : "That's the form. Walk out.", evLimit < 15 ? Hud.Coral : Hud.Gold); if (evLimit <= 0) { NpcLine(EvClerk, "Hang on. There's only one Marsh on the roster. And he's retired.", 3.5f); Alarm(45); } }
            }
            if (evGateSwing < 0.5f || jobButtonUp) return;
            // Your own box and your own file first, then everybody else's money.
            if (ev.YourThings.activeSelf && Flat(me - ev.YourThingsAt).magnitude < 1.2f && bankMay > 0) { if (HoldFor(dt, 1.8f, "package", null)) { evMine = true; if (jobWay == 2) bankMay--; ev.YourThings.SetActive(false); Sfx("jingle_money", 0.6f); Hud.Say("Yours. " + YourBox() + ".", Hud.Gold, 3.5f); } return; }
            if (ev.YourFile.activeSelf && Flat(me - ev.YourFileAt).magnitude < 1.0f) { if (HoldFor(dt, 1.0f, "page-facing-up", null)) { evFile = true; ev.YourFile.SetActive(false); Sfx("ui_click_002", 0.8f); Hud.Say("The file with your name on it.", Hud.Gold, 3); } return; }
            LootTick(dt, me, ev, true, false);
        }

        Avatar EvClerk => evRoom != null && evRoom.People.TryGetValue("clerk", out var c) && c != null && c.gameObject.activeSelf ? c : null;

        /// Hold the button until it's done.
        bool HoldFor(float dt, float need, string art, string sound)
        {
            JobButton(art, null, evNap / need, Hud.Gold); if (!(scoreHeld || jobHeld)) { if (evNap > 0) HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); evNap = 0; return false; }
            if (sound != null && (evNap == 0 || (int)(evNap / 1.3f) != (int)((evNap + dt) / 1.3f))) Sfx(UnityEngine.Random.value < 0.5f ? sound : sound + "_b", 0.6f); evNap += dt; HandsOf(You.Look).Set(sound != null || art == "wrench" ? PocketPet.Gesture.Kind.Repair : OnContract ? PocketPet.Gesture.Kind.Wipe : PocketPet.Gesture.Kind.Box); if (evNap < need) return false; evNap = 0; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); return true;
        }

        void SetTheStation(Workplace w, bool front)
        {
            bool fresh = evSet == null; evSet = w; evNap = 0; jobSeen = 0; if (fresh) { bankMay = 99; evLimit = 0; }
            if (front)
            {
                if (jobWay == 2 && !evOpen) { evOpen = true; HandsOf(crewPartner).Set(PocketPet.Gesture.Kind.Clipboard); NpcLine(crewPartner, "Badges on the reader. Don't slow down, don't smile.", 3); }
                if (jobWay == 1) { foreach (var kv in w.People) if (kv.Value != null && kv.Key != "cole") kv.Value.gameObject.SetActive(false); if (evCole?.Body == null && w.People.TryGetValue("cole", out var c) && c != null) { c.gameObject.SetActive(true); c.AutoLook = false; evCole = new JewelPerson { Body = c, Role = "guard", Pause = 1, Leg = 1, Yaw = 90 }; } }
                if (evCalled && evOut <= 0) foreach (var kv in w.People) if (kv.Value != null) kv.Value.gameObject.SetActive(false);
                return;
            }
            // The clerk works days, the patrol works nights, and nobody works through a fire alarm.
            foreach (var kv in w.People) { if (kv.Value == null) continue; bool here = kv.Key == "clerk" ? jobWay == 2 : jobWay == 1; kv.Value.gameObject.SetActive(here); if (kv.Key == "patrol") evLowe = here ? new JewelPerson { Body = kv.Value, Role = "guard", Pause = 3, Leg = 1, Yaw = 90 } : null; }
            if (jobWay == 0) { evGate = true; NpcLine(crewPartner, "Fire code. Every lock lets go. I love fire code.", 3); }
        }

        static Vector3[] ColeRound(Workplace w) => new[] { w.P0(3.2f, 0, 5.3f), w.P0(11.8f, 0, 5.3f), w.P0(11.8f, 0, 10.2f), w.P0(7.2f, 0, 10.0f), w.P0(11.8f, 0, 10.2f), w.P0(11.8f, 0, 5.3f) };
        static Vector3[] LoweRound(Workplace w) => new[] { w.P0(10, 0, 10.0f), w.P0(10, 0, 0.8f), w.P0(13, 0, 0.8f), w.P0(13, 0, 9.8f), w.P0(16, 0, 9.8f), w.P0(16, 0, 0.8f), w.P0(7.2f, 0, 0.8f), w.P0(7.2f, 0, 10.0f) };

        /// The bell, the lights, and a whole police station walking briskly toward the door.
        void PullTheHandle(Workplace w)
        {
            if (evCalled) return; evCalled = evOpen = true; evOut = 9; evFire = 70 + (HasShot(4) ? 25 : 0) + 25 * Hand1.Skill - 6 * Mathf.Min(4, SC.times); You.Look.Play("punch", true); Buzz(); Sfx("ui_click_002", 1);
            var clip = Resources.Load<AudioClip>("PocketPet/AirAudio/under_alarm"); if (clip == null) clip = Resources.Load<AudioClip>("PocketPet/Audio/street_alarm"); if (clip != null) { jobBell = new GameObject("Fire bell").AddComponent<AudioSource>(); jobBell.transform.position = w.FirePullAt + Vector3.up; jobBell.clip = clip; jobBell.loop = true; jobBell.volume = 0.45f; jobBell.spatialBlend = 0; jobBell.Play(); }
            evRunners.Clear(); int k = 0; foreach (var kv in w.People)
            {
                var p = kv.Value; if (p == null || !p.gameObject.activeSelf) continue; if (p.TryGetComponent<PocketPet.Gesture>(out var g)) g.Clear(); p.LookAt = null; var from = w.Grid.NearestWalkable(HouseGrid.ToCell(p.transform.position), HouseGrid.ToCell(w.Entry)); var path = w.Grid.FindPath(from, HouseGrid.ToCell(w.Entry)); var way = new List<Vector3>(); if (path != null) foreach (var c in path) way.Add(HouseGrid.ToWorld(c)); way.Add(w.P0(0.3f, 0, 2.2f)); evRunners.Add((p, way)); if (k++ == 0) NpcLine(p, "That's the bell! Everybody out, let's go!", 2.6f); else if (kv.Key == "boss") NpcLine(p, "Leave the donuts, Cole!", 2.6f);
            }
            NpcLine(crewPartner, "Fire wardens, coming through! Card door's open.", 3);
        }

        void Runners(float dt)
        {
            for (int i = evRunners.Count - 1; i >= 0; i--)
            {
                var (a, way) = evRunners[i]; if (a == null || way.Count == 0) { if (a != null) a.gameObject.SetActive(false); evRunners.RemoveAt(i); continue; }
                var t = a.transform; var to = Flat(way[0] - t.position); float d = to.magnitude; if (d < 0.15f) { way.RemoveAt(0); continue; } t.position += to / d * Mathf.Min(d, 2.5f * dt); t.position = new Vector3(t.position.x, way[0].y, t.position.z); t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(to), 500 * dt); a.Play("run", false, true);
            }
        }

        /// He believed you: the gate, and a form for as many boxes as your partner's face is worth.
        void ClerkSigns() { evGate = true; bankMay = Hand1.Skill > 0.8f ? 6 : 5; evLimit = 95 + 25 * Hand1.Skill; NpcLine(crewPartner, "Smile. Carry. Don't run.", 2.5f); }

        void EvidenceReset() { evSet = null; evOpen = evGate = evMine = evFile = evCalled = false; evFire = evLimit = evNap = evOut = 0; evCole = evLowe = null; evRunners.Clear(); evFresh = null; if (jobRooms.TryGetValue("police", out var w) && w != null && w != ShopIn && !AtWork) { jobRooms.Remove("police"); TakeDown(ref w); } }

        // ---------- The model ----------

        void EvidenceModel(ScoreSave s, Transform root)
        {
            var k = new Kit { Chart = true }; Material C(string h, float g = 0.1f) => Shapes.Mat(Shapes.Hex(h), g); var card = C("#D9C7A2"); var cut = C("#BFA97F"); var wire = C("#6B7580", 0.5f); var box = C("#A9835A"); var navy = C("#26385A", 0.3f); var red = C("#C6281F", 0.5f); const float q = 0.545f;
            Vector3 At(float x, float y, float z) => OnTable(x * q + 3, y, z * q + 5); void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) { var a = At(x0, y0, z0); var b = At(x1, y1, z1); k.Box(m, (a + b) / 2, b - a, 0, 0.5f, true, true); }
            const float H = 1.5f, T = 0.4f, E = 18.6f; B(C("#E9E2D0"), -2, 39, -0.1f, 0, -4, 15); foreach (var (x0, x1, d) in new[] { (0f, 18f, 12f), (E, E + 18, 13f) }) { B(card, x0, x1, 0, H, 0, T); B(card, x0, x1, 0, H, d - T, d); if (x0 > 1) { B(card, x0, x0 + T, 0, H, T, 1.3f); B(card, x0, x0 + T, 0, H, 3, d - T); } else B(card, x0, x0 + T, 0, H, 3, d - T); B(card, x1 - T, x1, 0, H, x0 < 1 ? 2.4f : T, d - T); }
            // The front room: desk, your desk, dispatch, the cruiser, the board, the handle.
            B(cut, 4.1f, 6.3f, 0, 0.9f, 2.2f, 3); B(cut, 4.1f, 5.9f, 0, 0.7f, 6.6f, 7.5f); B(cut, 8.1f, 9.9f, 0, 0.7f, 6.6f, 7.5f); B(navy, 14.3f, 16.3f, 0.25f, 0.9f, 4.3f, 8.5f); B(C("#E9EEF2"), 14.5f, 16.1f, 0.9f, 1.4f, 5.4f, 7.6f); B(C("#B98A5E"), 6.7f, 9.3f, 0.6f, 1.3f, 11.4f, 11.6f); B(red, 17.4f, 17.6f, 0.9f, 1.25f, 2.6f, 3.0f);
            // The racks behind the wire.
            for (float z = 0.5f; z < 13; z += 0.7f) if (z < 2 || z > 3) k.Tube(wire, At(E + 6, 0, z), At(E + 6, 1.4f, z), 0.0022f, 5); k.Tube(wire, At(E + 6, 1.4f, 0.4f), At(E + 6, 1.4f, 12.6f), 0.0026f, 5); B(cut, E + 5.4f, E + 6.6f, 0, 0.8f, 5, 7); foreach (float x in new[] { 8.5f, 11.5f, 14.5f, 17.4f }) for (int i = 0; i < 9; i++) for (int y = 0; y < 2; y++) B((i + y) % 3 == 0 ? cut : box, E + x - 0.42f, E + x + 0.42f, 0.05f + y * 0.62f, 0.55f + y * 0.62f, 1.7f + i * 0.84f, 2.4f + i * 0.84f); B(C("#8FA889"), E + 11.9f, E + 13.2f, 0, 0.6f, 10.7f, 11.9f); B(C("#F2C94C", 0.5f), E + 15.0f, E + 15.35f, 0.5f, 1.0f, 7.8f, 8.6f);
            void Pawn(float x, float z, string hex) { var m = C(hex, 0.5f); k.Cyl(m, At(x, 0.05f, z), 0.017f, 0.009f, 16); k.Tube(m, At(x, 0.2f, z), At(x, 1.0f, z), 0.011f, 14, true, 0.007f); k.Dome(m, At(x, 0.95f, z), 0.011f, 0.02f, 12, 5); } if (s.approach != 1) { Pawn(11.6f, 8.8f, "#26385A"); Pawn(E + 7.4f, 6, "#26385A"); } else { Pawn(11.8f, 5.3f, "#26385A"); Pawn(E + 13, 5, "#26385A"); } Pawn(1.5f, -1.8f, "#B23A34"); Pawn(3.4f, -2.0f, "#B23A34");
            if (s.approach >= 0)
            {
                var glow = Shapes.Glow(Shapes.Hex(s.approach == 0 ? "#FF7A3C" : s.approach == 1 ? "#5AB8FF" : "#FFC94A")); var gk = new Kit(); var way = new[] { (-1.2f, 2.2f), (2.5f, 2.2f), (2.5f, 1.2f), (13, 1.2f), (17.2f, 1.7f), (E + 1.5f, 2.2f), s.approach == 2 ? (E + 4.6f, 6) : (E + 4, 2.5f), (E + 5.4f, 2.5f), (E + 7.2f, 2.5f), (E + 7.2f, 0.9f), (E + 16, 0.9f), (E + 16, 8.2f), (E + 14.2f, 10.2f), (E + 9.6f, 10.2f) };
                for (int i = 0; i + 1 < way.Length; i++) { gk.Tube(glow, At(way[i].Item1, 0.25f, way[i].Item2), At(way[i + 1].Item1, 0.25f, way[i + 1].Item2), 0.005f, 6); gk.Dome(glow, At(way[i + 1].Item1, 0.2f, way[i + 1].Item2), 0.009f, 0.012f, 8, 3); } ModelOwns(gk.Build(root, "The way", false));
            }
            ModelOwns(k.Build(root, "Model")); (float, float, float) M(float x, float y, float z) => (x * q + 3, y, z * q + 5); PinShots(root, new[] { M(6, 1.5f, 0.2f), M(8, 1.3f, 11.5f), M(17.8f, 1.2f, 1.7f), M(11.6f, 1.0f, 8.8f), M(17.5f, 1.25f, 2.8f) });
        }
    }
}
