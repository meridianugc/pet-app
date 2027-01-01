using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Getting arrested, and what comes of it. What you've done goes on a sheet, but only what the police know about.
    /// At the station: a photograph, a phone call to somebody who might help, and bail if you can pay it. Small stuff is a
    /// fine and a night on a bunk. The rest goes in front of a judge the next morning, and the judge can send you away.
    /// Nothing here takes your guns, homes, cars, businesses or savings; bail comes back when you turn up.
    public partial class Life
    {
        public enum Crime { Murder, Officer, Robbery, Burglary, Assault, Drugs, Running }
        static readonly (string icon, string name, float points)[] Crimes = { ("skull", "Murder", 4), ("shield", "Shooting an officer", 5), ("moneybag", "Robbery", 2), ("lockpick", "Burglary", 1.5f), ("fist", "Assault", 0.5f), ("leaf", "Drugs", 1), ("run", "Running", 1) };
        static readonly (string name, string icon, string sub, int fee, float help, float shorter)[] Lawyers = { ("Public defender", "briefcase", "Mr. Pell. Free, tired, and has forty other cases today.", 0, 0.10f, 1.0f), ("Dana Reyes", "necktie", "Good suit, better memory. Takes a third off most sentences.", 1500, 0.32f, 0.7f), ("Saul Vance", "crown", "The shark. Half his clients walk. The rest get out early.", 6000, 0.55f, 0.5f) };

        Workplace lockup, pen; bool cuffed, trying; float whiteAt = -9; Image whiteUi; Text bustedText; RectTransform rapCard; RawImage mugUi; Texture2D mugshot; Transform mark2;
        bool InLockup => lockup != null && ShopIn == lockup; bool InPrison => pen != null && ShopIn == pen && !penGuest; bool Locked => InLockup && Save.jail != "" || InPrison || InMine;
        long AbsMinute => (long)Save.day * 1440 + (long)Save.minute;
        readonly List<(Crime what, float at)> unproven = new List<(Crime, float)>();

        /// You did something. It only counts against you if the police are on to you within a couple of minutes.
        void Rap(Crime c) { unproven.Add((c, Time.time)); }

        void RapTick()
        {
            if (unproven.Count == 0) return; bool known = Save.wanted > 0;
            for (int i = unproven.Count - 1; i >= 0; i--) { var (c, at) = unproven[i]; if (known) { if (Save.wanted > 0 && AbsMinute / 1440 - Save.rapDay > 3) System.Array.Clear(Save.raps, 0, Save.raps.Length); Save.raps[(int)c]++; Save.rapDay = Save.day; unproven.RemoveAt(i); } else if (Time.time > at + 120) unproven.RemoveAt(i); }
        }

        float RapPoints() { float p = 0; for (int i = 0; i < Crimes.Length; i++) p += Crimes[i].points * Mathf.Min(Save.raps[i], i <= 1 ? 6 : 4); return p + (Save.arrests > 3 ? 1 : 0); }
        const float Serious = 4;          // from here on it's a judge
        static int DaysFor(float points, float shorter, bool guilty) => Mathf.Clamp(Mathf.RoundToInt(points / 3f * shorter * (guilty ? 0.65f : 1)), 0, 5);

        void Arrested()
        {
            if (cuffed || InLockup || InPrison || WingsOn || StoryCaught("The police got you")) return; ScoreLost();
            int level = Mathf.Max(1, Save.wanted); RapTick(); unproven.Clear(); if (Save.rapDay < Save.day - 3) System.Array.Clear(Save.raps, 0, Save.raps.Length);
            if (Save.trunkBodies > 0) { Save.raps[(int)Crime.Murder] += Save.trunkBodies; Save.trunkBodies = 0; }
            int held = Stock(); if (held > 0) Save.raps[(int)Crime.Drugs] += held > 25 ? 2 : 1; if (level >= 3) Save.raps[(int)Crime.Running]++;
            int fine = held == 0 ? 120 * level : 250 * level + 100 * Mathf.Min(10, held); Save.fineDue = fine; Save.rapDay = Save.day; Save.wentLate = Save.owedDays > 0;
            bool fired = Save.career == "police"; if (fired) { if (AtWork) LeaveOffice(); Save.career = ""; Save.careerLevel = 0; }
            Save.arrests++; for (int g = 0; g < Save.dealStock.Length; g++) Save.dealStock[g] = Save.stash ? Save.dealStock[g] * 3 / 4 : 0; Save.heat = Mathf.Max(Save.heat, 40);
            foreach (var c in cornered.ToArray()) Uncorner(c, Scared.Doing.Watch, 0); ClearBrawls(); AfterFight(); ArmyKit.Clear(You.Look); if (house != null) house = null; Save.jail = "booked"; StartCoroutine(Booked(fired));
        }

        /// The room is put together while the word is still on the screen, so nobody waits for it.
        IEnumerator GetRoom(string key, System.Action<Workplace> got, float ms = 9)
        {
            var w = StartRoom(key, true); var clock = new System.Diagnostics.Stopwatch(); while (w.Unfinished) { clock.Restart(); do w.BuildSome(); while (w.Unfinished && clock.Elapsed.TotalMilliseconds < ms); yield return null; } got(w);
        }

        void StepInto(Workplace w, Vector3 at, float yaw) { ShopIn = w; You.ResetAll(); You.Grid = w.Grid; You.Place(at, yaw); MochiAway = true; ShopCamera(); Turn(yaw); }
        void Turn(float yaw) { You.transform.rotation = Quaternion.Euler(0, yaw, 0); Rig.EnterRoom(yaw); }

        IEnumerator Booked(bool fired)
        {
            cuffed = true; Hud.CloseModal(); Hud.CloseMenu(); Sfx("keys", 0.8f); Haptics.Hit(0.9f); WoundPose.On(You.Look).Arms = WoundPose.Hands.Up; Busting(true);
            if (lockup == null) { bool ready = false; StartCoroutine(GetRoom("lockup", w => { lockup = w; ready = true; })); float least = Time.unscaledTime + 1.6f; while (!ready || Time.unscaledTime < least) yield return null; } else yield return new WaitForSecondsRealtime(1.6f);
            yield return Curtain(1, 0.25f); Busting(false); WoundPose.Off(You.Look); SetUpLockup(); StepInto(lockup, lockup.ChartAt, 270); foreach (var g in lockup.Gates) lockup.SetGate(g, g != lockup.Gates[1], true); yield return null; yield return Curtain(0, 0.3f);
            var cop = lockup.People["photocop"]; NpcLine(cop, "Look right here. Don't smile.", 1.8f); yield return new WaitForSeconds(1.5f); yield return Mugshot(); yield return new WaitForSeconds(0.5f);
            NpcLine(cop, "Now turn to your left.", 1.6f); for (float t = 0; t < 1; t += Time.deltaTime * 2.2f) { Turn(Mathf.LerpAngle(270, 180, Mathf.SmoothStep(0, 1, t))); yield return null; } yield return new WaitForSeconds(0.5f); White(); yield return new WaitForSeconds(0.6f);
            Turn(270); if (fired) { NpcLine(cop, "And I'll take the badge. You're off the force.", 2.6f); yield return new WaitForSeconds(2.2f); }
            yield return Charged();
        }

        /// The sheet, and what you want to do about it.
        IEnumerator Charged()
        {
            cuffed = true; ShowRaps(true); Sfx("impactWood_light_000", 0.7f); yield return new WaitForSeconds(0.9f); float points = RapPoints(); bool serious = points >= Serious; int pick = -1;
            if (!serious)
            {
                int fine = Save.fineDue; Choose("Maple Police", "police-officer", new List<RadialDial.Item> { new RadialDial.Item { Label = "Pay the fine", Tag = "$" + fine.ToString("N0"), Icon = "dollar-banknote", Sub = Save.money >= fine ? "Pay at the counter and walk out" : "You don't have $" + fine.ToString("N0"), Enabled = Save.money >= fine, Pick = () => pick = 0 }, new RadialDial.Item { Label = "Sleep it off", Icon = "bed", Sub = "A night in cell two. The $" + fine.ToString("N0") + " goes on your bills", Pick = () => pick = 1 } });
                while (pick < 0) yield return null; ShowRaps(false);
                if (pick == 0) { Spend(fine, "Fine"); Save.fineDue = 0; Cleared(); NpcLine(lockup.People["clerkcop"], "You're free to go. Door's behind you.", 3); yield break; }
                Save.billsDue += fine; Save.fineDue = 0; Save.jail = "cell"; Save.jailUntil = NextMorning(8); yield return IntoCell(); yield break;
            }
            var lawyers = new List<RadialDial.Item>(); for (int i = 0; i < Lawyers.Length; i++) { int n = i; var l = Lawyers[i]; lawyers.Add(new RadialDial.Item { Label = l.name, Tag = l.fee == 0 ? "Free" : "$" + l.fee.ToString("N0"), Icon = l.icon, Sub = Save.money >= l.fee ? l.sub : "You don't have $" + l.fee.ToString("N0"), Enabled = Save.money >= l.fee, Pick = () => pick = n }); }
            Choose("One phone call", "telephone-receiver", lawyers); while (pick < 0) yield return null; Save.counsel = pick; if (Lawyers[pick].fee > 0) Spend(Lawyers[pick].fee, Lawyers[pick].name); Sfx("keys", 0.4f); yield return new WaitForSeconds(0.35f);
            int bail = Mathf.RoundToInt(points * 900 / 500) * 500; pick = -1;
            Choose("Bail", "balance-scale", new List<RadialDial.Item> { new RadialDial.Item { Label = "Post bail", Tag = "$" + bail.ToString("N0"), Icon = "money-bag", Sub = Save.money >= bail ? "Go home. You get it back when you turn up for court tomorrow" : "You don't have $" + bail.ToString("N0"), Enabled = Save.money >= bail, Pick = () => pick = 0 }, new RadialDial.Item { Label = "Wait for court", Icon = "locked", Sub = "A bunk tonight, the judge at nine", Pick = () => pick = 1 } });
            while (pick < 0) yield return null; ShowRaps(false);
            if (pick == 0) { Spend(bail, "Bail"); Save.bailPaid = bail; Save.courtDay = Save.day + 1; Save.jail = ""; cuffed = false; NpcLine(lockup.People["clerkcop"], "Court is tomorrow, nine to five. Be here.", 3.5f); Toast("Court tomorrow, 9 to 5, at Maple Police. Miss it and they come for you."); yield break; }
            Save.jail = "court"; Save.jailUntil = NextMorning(9); yield return IntoCell();
        }

        void Choose(string title, string icon, List<RadialDial.Item> items) => Hud.OpenDial(title, items, new RadialDial.Options { Icon = icon, MustPick = true, Confirm = true, Offset = new Vector2(300, 0) });
        long NextMorning(int hour) => ((long)Save.day + (Save.minute >= hour * 60 - 5 ? 1 : 0)) * 1440 + hour * 60;
        void Cleared() { System.Array.Clear(Save.raps, 0, Save.raps.Length); Save.jail = ""; Save.owedDays = 0; Save.bailPaid = 0; Save.courtDay = 0; cuffed = false; }

        IEnumerator IntoCell()
        {
            NpcLine(lockup.People["clerkcop"], "Cell two.", 1.6f); yield return Curtain(1, 0.22f); lockup.SetGate(lockup.Gates[1], true, true); StepInto(lockup, lockup.P0(5.5f, 0, 12.2f), 180); yield return Curtain(0, 0.22f); lockup.SetGate(lockup.Gates[1], false); Sfx("prison_door", 0.9f); Haptics.Hit(0.6f); cuffed = false; Toast("Lie down and it goes faster");
        }

        void SetUpLockup()
        {
            if (lockup.Exit.Acts.Count > 0) return; lockup.Exit.Add(new Act { Name = "Go outside", Minutes = 0, Blocked = s => s.jail != "" ? "Not yet. The door's locked" : null, OnDone = l => l.LeaveLockup() });
            lockup.HoldBunk.Add(new Act { Name = "Sleep", Minutes = 1440, Main = Need.Energy, Gain = 11, Pose = Pose.Lie, Asleep = true, Blocked = s => s.jail == "" ? "You're done here. Go home" : null });
            lockup.WallPhone.Add(new Act { Name = "Call someone", Minutes = 10, Main = Need.Social, Gain = 60, Move = "Call", Line = "Hey. You're not going to believe where I am." });
        }

        void LeaveLockup() { StopTrial(); var w = lockup; lockup = null; ShopIn = null; StepOutside(new Vector3(-35, 0, -66.6f), 0); if (w != null) TakeDown(ref w); Rig.Bounds = Town.CamBounds; }

        /// Every frame: the doors roll, the night passes, and at the hour somebody comes for you.
        void JailTick(float dt)
        {
            RapTick(); if (!resumed && creator == null && Save.created) { resumed = true; if (Save.jail != "" && !InLockup && !InPrison && !cuffed) StartCoroutine(BackInside()); } if (cuffed) You.Cap = 0; if (whiteUi != null) { float w = Mathf.Clamp01(1 - (Time.unscaledTime - whiteAt) / 0.45f); whiteUi.color = new Color(1, 1, 1, w * w); if (whiteUi.enabled != w > 0) whiteUi.enabled = w > 0; }
            if (InMine) { MineTick(dt); return; }
            if (InLockup)
            {
                lockup.GateTick(dt);
                if ((Save.jail == "cell" || Save.jail == "court") && !cuffed && !trying && AbsMinute >= Save.jailUntil && lockup.Gates[1].Open == false)
                {
                    You.ResetAll(); lockup.SetGate(lockup.Gates[1], true); Sfx("prison_door", 0.8f); bool court = Save.jail == "court"; NpcLine(lockup.People["clerkcop"], court ? "On your feet. Court's through there." : "Morning. You're done here. Go home.", 4); if (!court) Cleared(); else MarkStand(true);
                }
                if (Save.jail == "court" && !trying && !cuffed && lockup.Gates[1].Open && Flat(You.transform.position - lockup.DefendAt).sqrMagnitude < 1.6f) StartCoroutine(Trial());
            }
            else if (InPrison) PrisonTick(dt);
            else CourtDateTick();
        }

        // ---------- Out on bail ----------

        float courtToldAt = -99; bool resumed;
        bool CourtOpen => Save.courtDay > 0 && Save.day == Save.courtDay && Save.minute >= 9 * 60 && Save.minute < 17 * 60;
        void CourtDateTick()
        {
            // Out over the wall and still in orange: everybody knows what that means. Any room with a door will do to change.
            if (Save.inOrange && Save.jail == "" && !cuffed) { if (ShopIn != null || AtHome) { InOrange(false); Toast("Out of the orange"); } else if (Save.wanted > 0) lostFor = Mathf.Min(lostFor, LoseTime * 0.6f); }
            if (Save.courtDay <= 0 || Save.jail != "") return;
            if (Save.day == Save.courtDay && Save.minute >= 8 * 60 && Save.minute < 17 * 60 && Time.unscaledTime > courtToldAt + 240) { courtToldAt = Time.unscaledTime; Notify("court" + Save.day, Lawyers[Mathf.Clamp(Save.counsel, 0, 2)].name, "Court is today, before five. Maple Police, the door on Main Street. I'll meet you inside.", "Show me", () => { if (Hud.Busy) return; OpenMap(null, "Maple Police"); }); }
            if (Save.day > Save.courtDay || Save.day == Save.courtDay && Save.minute >= 17 * 60) { Save.courtDay = 0; Save.bailPaid = 0; Save.raps[(int)Crime.Running] += 2; Save.rapDay = Save.day; Save.wanted = Mathf.Max(Save.wanted, 2); lostFor = 0; copClock = 3; Sfx("street_alarm", 0.4f); Toast("You missed court. The bail is gone, and there's a warrant out.", true); }
        }

        /// The police station's front door, on the day: straight through to the courtroom.
        bool GoToCourt() { if (!CourtOpen) return false; Save.jail = "court"; Save.courtDay = 0; Save.jailUntil = 0; StartCoroutine(CourtDay()); return true; }
        IEnumerator CourtDay()
        {
            cuffed = true; yield return Curtain(1, 0.25f); if (lockup == null) yield return GetRoom("lockup", w => lockup = w, 40); SetUpLockup(); foreach (var g in lockup.Gates) lockup.SetGate(g, true, true); StepInto(lockup, lockup.Entry, 90); MarkStand(true); yield return Curtain(0, 0.25f); cuffed = false; NpcLine(lockup.People["clerkcop"], "Court's through there. They're waiting on you.", 3.5f);
        }

        void MarkStand(bool on)
        {
            if (mark2 != null) Destroy(mark2.gameObject); if (!on || lockup == null) return; var g = new GameObject("Where you stand"); mark2 = g.transform; mark2.SetParent(lockup.transform, false); mark2.position = lockup.DefendAt + Vector3.up * 0.02f; var k = new Kit(); var m = Shapes.Glow(Shapes.Hex("#FFC857")); for (int i = 0; i < 32; i++) { float a = i * Mathf.PI / 16, b = (i + 1) * Mathf.PI / 16; k.Tube(m, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.45f, new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * 0.45f, 0.014f, 5, false); } k.Build(mark2, "Ring", false);
        }

        // ---------- Court ----------

        Avatar counsel; bool guiltyPlea; int verdictDays = -1;
        void StopTrial() { trying = false; cuffed = false; MarkStand(false); ShowRaps(false); }

        static readonly string[] CounselOpen = { "Your honor, my client is, um... sorry.", "Your honor, the city's case has more holes than a doughnut shop.", "Your honor, I had lunch with half of these witnesses. None of them saw a thing." };

        IEnumerator Trial()
        {
            trying = true; cuffed = true; MarkStand(false); var r = lockup; You.ResetAll(); You.Place(r.DefendAt, 90); Turn(90); int L = Mathf.Clamp(Save.counsel, 0, 2); float points = RapPoints();
            if (counsel == null) { counsel = Avatar.Spawn(r.transform, L == 1 ? "Casual2_Female" : L == 2 ? "Casual3_Male" : "Casual_Bald", L == 0 ? 1 : 2, L + 1, L == 2 ? 106 : 102, L == 0 ? 104 : 106, Lawyers[L].name); counsel.transform.SetPositionAndRotation(r.DefendAt + new Vector3(0, 0, -0.95f), Quaternion.Euler(0, 90, 0)); counsel.Play("idle", false, true); }
            // If this goes badly the next room is already standing.
            bool ready = pen != null; if (!ready && points >= Serious) StartCoroutine(GetRoom("prison", w => { pen = w; ready = true; }, 3));
            Avatar judge = r.People["judge"], city = r.People["prosecutor"], bailiff = r.People["bailiff"]; NpcLine(bailiff, "All rise. Judge Whitfield presiding.", 2.4f); yield return new WaitForSeconds(2.2f);
            if (Save.bailPaid > 0) { Save.money += Save.bailPaid; Toast("+$" + Save.bailPaid.ToString("N0") + "  Bail back: you turned up"); Sfx("jingle_money", 0.5f); Save.bailPaid = 0; }
            NpcLine(judge, "Let's hear it.", 1.6f); yield return new WaitForSeconds(1.4f); ShowRaps(true, true); NpcLine(city, "The city will show all of this, your honor.", 2.4f); yield return new WaitForSeconds(2.4f); Point(city); NpcLine(counsel, CounselOpen[L], 2.8f); yield return new WaitForSeconds(2.6f); ShowRaps(true);
            int pick = -1; int sure = DaysFor(points, Lawyers[L].shorter, true), risk = Mathf.Max(1, DaysFor(points, Lawyers[L].shorter, false)); float win = Mathf.Clamp(Lawyers[L].help + 0.12f - points * 0.02f, 0.04f, 0.75f);
            Choose("How do you plead?", "balance-scale", new List<RadialDial.Item> { new RadialDial.Item { Label = "Guilty", Tag = sure == 0 ? "A fine" : sure + (sure == 1 ? " day" : " days"), Icon = "white-flag", Sub = sure == 0 ? "Pay $" + Mathf.RoundToInt(points * 400).ToString("N0") + " and go home" : "Take the deal: " + sure + (sure == 1 ? " day" : " days") + " in Red Mesa", Pick = () => pick = 0 }, new RadialDial.Item { Label = "Not guilty", Tag = Mathf.RoundToInt(win * 100) + "% you walk", Icon = "shield", Sub = "Let the jury decide. If they don't buy it, " + risk + (risk == 1 ? " day" : " days"), Pick = () => pick = 1 } });
            while (pick < 0) yield return null; ShowRaps(false); int days = sure; bool free = false;
            if (pick == 1)
            {
                NpcLine(counsel, "Not guilty, your honor.", 1.8f); yield return new WaitForSeconds(1.6f); NpcLine(city, new[] { "Look at that face. Look at those hands.", "We have witnesses. We have footage. We have the shoes.", "Ask yourselves who else it could have been." }[Save.day % 3], 2.8f); Point(city); yield return new WaitForSeconds(2.6f);
                free = (verdictDays >= 0 ? verdictDays == 0 : Random.value < win); foreach (var j in r.Jury) j.LookAt = You.Head; Turn(20); yield return new WaitForSeconds(1.0f); NpcLine(r.Jury[2], "We find the defendant...", 1.6f); yield return new WaitForSeconds(1.8f); NpcLine(r.Jury[2], free ? "not guilty." : "guilty.", 2); yield return new WaitForSeconds(1.3f); Turn(90); days = free ? 0 : risk;
            }
            else { NpcLine(counsel, "My client will take the deal, your honor.", 2.2f); yield return new WaitForSeconds(2); }
            NpcLine(judge, free ? "You're free to go. Don't let me see you again." : days == 0 ? "Pay the clerk. Get out of my courtroom." : (Save.owedDays > 0 ? "And the time you still owe. " : "") + "I sentence you to " + (days + Save.owedDays) + (days + Save.owedDays == 1 ? " day" : " days") + " in Red Mesa.", 3.2f); yield return new WaitForSeconds(1.5f); yield return Gavel(); yield return new WaitForSeconds(0.9f);
            if (days == 0)
            {
                if (!free) Save.billsDue += Mathf.RoundToInt(points * 400); else { Sfx("jingle_skill", 0.6f); Save.heat = Mathf.Max(0, Save.heat - 15); } NpcLine(counsel, free ? "Told you. Walk, don't run." : "Could've been worse. Go home.", 2.6f); Cleared(); trying = false; if (pen != null) { yield return new WaitUntil(() => ready); TakeDown(ref pen); } else if (points >= Serious) StartCoroutine(DropPen()); yield break;
            }
            NpcLine(bailiff, "Hands behind your back.", 2); Sfx("keys", 0.8f); yield return new WaitForSeconds(1.2f); while (!ready) yield return null; int total = Mathf.Min(6, days + Save.owedDays); yield return Curtain(1, 0.3f); Sfx("prison_door", 0.9f); Save.jail = "pen"; Save.jailUntil = ((long)Save.day + total) * 1440 + 8 * 60; Save.sentence = total; Save.owedDays = 0; if (counsel != null) { Destroy(counsel.gameObject); counsel = null; }
            trying = false; ShopIn = null; TakeDown(ref lockup); GoInside(true); yield return new WaitForSecondsRealtime(0.4f); yield return Curtain(0, 0.4f); cuffed = false;
        }
        IEnumerator DropPen() { for (float t = 0; t < 30 && pen == null; t += Time.deltaTime) yield return null; if (pen != null && !InPrison) TakeDown(ref pen); }

        void Point(Avatar a) { if (a.TryGetComponent<PocketPet.Gesture>(out var g) || (g = a.gameObject.AddComponent<PocketPet.Gesture>()) != null) { g.Set(PocketPet.Gesture.Kind.Point, You.transform.position + Vector3.up * 1.3f); StartCoroutine(Relax(g, 2.2f)); } }
        IEnumerator Relax(PocketPet.Gesture g, float after) { yield return new WaitForSeconds(after); if (g != null) g.Clear(); }

        IEnumerator Gavel()
        {
            var g = lockup.transform.Find("Gavel"); for (int hit = 0; hit < 2; hit++) { for (float t = 0; t < 1; t += Time.deltaTime * 5.5f) { if (g != null) g.localRotation = Quaternion.Euler(0, 0, t < 0.65f ? -48 * t / 0.65f : -48 * (1 - (t - 0.65f) / 0.35f)); yield return null; } if (g != null) g.localRotation = Quaternion.identity; Sfx("wood_hit", 1); Haptics.Hit(0.5f); yield return new WaitForSeconds(0.1f); }
        }

        // ---------- On the screen ----------

        void SetUpJail()
        {
            whiteUi = Ui.Panel("White", Hud.Root, new Color(1, 1, 1, 0)); whiteUi.sprite = null; whiteUi.raycastTarget = false; Ui.Stretch(whiteUi.rectTransform, -60, -60, -60, -60); whiteUi.enabled = false;
            bustedText = Ui.Label("Busted", Hud.Root, "BUSTED", 150, Shapes.Hex("#FF4B3E"), true); Ui.Place(bustedText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(1100, 220)); var o = bustedText.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.8f); o.effectDistance = new Vector2(4, -4); bustedText.gameObject.SetActive(false);
            rapCard = Ui.Rect("Charges", Hud.Root); Ui.Place(rapCard, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-430, 0), new Vector2(420, 640)); rapCard.gameObject.SetActive(false); SetUpPrisonHud(); SetUpMineHud();
        }

        void Busting(bool on) { bustedText.gameObject.SetActive(on); if (on) { bustedText.transform.SetAsLastSibling(); Sfx("ui_error_004", 0.8f); StartCoroutine(BustedGrows()); } }
        IEnumerator BustedGrows() { for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 1.5f) { if (bustedText == null) yield break; bustedText.transform.localScale = Vector3.one * Mathf.Lerp(1.5f, 1, 1 - Mathf.Pow(1 - Mathf.Clamp01(t * 3), 3)) * (1 + t * 0.04f); yield return null; } }

        void White() { whiteAt = Time.unscaledTime; whiteUi.transform.SetAsLastSibling(); whiteUi.enabled = true; Sfx("ui_click_002", 0.9f); }

        /// The photograph: a real one, taken by the camera on the tripod, of whoever you look like today.
        IEnumerator Mugshot()
        {
            var stand = Avatar.Spawn(lockup.transform, Save.body, Save.skin, Save.hair, Save.top, Save.bottom, "Photograph"); stand.transform.SetPositionAndRotation(lockup.ChartAt, Quaternion.Euler(0, 270, 0)); stand.Play("idle", true, true); var hide = new List<Renderer>(); foreach (var q in You.Look.GetComponentsInChildren<Renderer>()) if (q.enabled) { hide.Add(q); q.enabled = false; }
            White(); whiteAt += 0.12f; var rt = new RenderTexture(360, 420, 24) { antiAliasing = 4, name = "Mugshot" };
            var go = new GameObject("Station camera"); var cam = go.AddComponent<Camera>(); go.transform.SetPositionAndRotation(lockup.CameraAt + new Vector3(0.6f, 0.12f, 0), Quaternion.Euler(0, 90, 0)); cam.fieldOfView = 26; cam.nearClipPlane = 0.05f; cam.farClipPlane = 12; cam.cullingMask = ~(1 << 5); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Shapes.Hex("#C9C6BC"); cam.depth = -6; cam.targetTexture = rt;
            yield return null; yield return null; yield return null;
            if (mugshot != null) Destroy(mugshot); mugshot = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); var keep = RenderTexture.active; RenderTexture.active = rt; mugshot.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); mugshot.Apply(false, false); RenderTexture.active = keep; cam.targetTexture = null; Destroy(go); rt.Release(); Destroy(rt); Destroy(stand.gameObject); foreach (var q in hide) if (q != null) q.enabled = true;
        }

        /// Your sheet: the photograph over its number, and a picture for everything on it.
        void ShowRaps(bool on, bool center = false)
        {
            if (rapCard == null) return; rapCard.gameObject.SetActive(on); if (!on) return; foreach (Transform c in rapCard) Destroy(c.gameObject); rapCard.anchoredPosition = new Vector2(center ? -560 : -430, 0); rapCard.SetAsLastSibling();
            var paper = Ui.Panel("Paper", rapCard, Shapes.Hex("#EDE6D3")); Ui.Stretch(paper.rectTransform); paper.raycastTarget = false; paper.rectTransform.localRotation = Quaternion.Euler(0, 0, -1.6f);
            var pic = new GameObject("Photo").AddComponent<RawImage>(); pic.transform.SetParent(paper.transform, false); pic.raycastTarget = false; Ui.Place(pic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(240, 280)); pic.texture = mugshot; if (mugshot == null) pic.color = Shapes.Hex("#8E9AA3"); mugUi = pic;
            var plate = Ui.Panel("Plate", paper.transform, Shapes.Hex("#23282D")); plate.raycastTarget = false; Ui.Place(plate.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -284), new Vector2(240, 42)); Ui.Stretch(Ui.Label("No", plate.transform, "MP-" + (40210 + Save.arrests * 137 + Save.day), 24, Color.white, true).rectTransform);
            int n = 0; for (int i = 0; i < Crimes.Length; i++) if (Save.raps[i] > 0) n++; int at = 0; if (n == 0) { Tile("fist", 1, 0, 1, "Trouble"); return; }
            for (int i = 0; i < Crimes.Length; i++) if (Save.raps[i] > 0) Tile(Crimes[i].icon, Save.raps[i], at++, n, Crimes[i].name);
            void Tile(string icon, int count, int k, int all, string name)
            {
                int cols = all <= 3 ? all : (all + 1) / 2, row = all <= 3 ? 0 : k / cols, col = all <= 3 ? k : k % cols; float w = 104; var disc = RoundPart(name, paper.transform, Shapes.Hex(k % 2 == 0 ? "#8E2F27" : "#7A2620"), 84, Vector2.zero); disc.raycastTarget = false; disc.rectTransform.anchorMin = disc.rectTransform.anchorMax = new Vector2(0.5f, 0); disc.rectTransform.anchoredPosition = new Vector2((col - (cols - 1) / 2f) * w, (all <= 3 ? 190 : 232) - row * 126); var img = RoundPart("Icon", disc.transform, Color.white, 54, Vector2.zero); img.sprite = Icons.Get(icon);
                var words = Ui.Label("Name", disc.transform, name, 16, Shapes.Hex("#3A2B22"), true); Ui.Place(words.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(104, 36)); if (count > 1) { var b = RoundPart("Count", disc.transform, Shapes.Hex("#23282D"), 34, new Vector2(32, 32)); Ui.Stretch(Ui.Label("N", b.transform, "" + count, 19, Color.white, true).rectTransform); }
            }
        }
    }
}
