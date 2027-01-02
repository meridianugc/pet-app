using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The after-dark arc, part 2: kingpin, then going legit.
    /// Buy out Vic to run your own stash house and wholesale to other dealers while a police
    /// probe builds. Then enroll at Maple Community College, pass the licensing exam and work
    /// at Willow Pharmacy, where the back door is its own risky menu with audits and inspectors.
    /// Everything here is in-game fiction: made-up money, risk and story.
    public partial class Life
    {
        const int BuyoutPrice = 10000, LawyerPrice = 3000, TuitionPrice = 2500, ExamPrice = 300, ClassesNeeded = 8;
        static readonly Vector3 CollegeDoor = new Vector3(51, 0, -68.38f);

        GameObject stashLook;
        Avatar inspector;
        bool probeWarned50, probeWarned80;

        void SetUpEmpire()
        {
            // Vic's shed can become your stash house; wholesale orders ship from there.
            vicThing.Add(new Act
            {
                Name = "Ship the wholesale order", Minutes = 15, Anim = "pickup", Loop = false, Line = "Load it up.",
                Blocked = s => !s.stash ? "Only from your stash house" : s.wholesaleGood < 0 ? "No orders right now" : s.dealStock[s.wholesaleGood] < s.wholesaleQty ? "Not enough " + Goods[s.wholesaleGood].name.ToLower() + " in stock" : null,
                OnDone = l => l.ShipWholesale()
            });
            shedThing.Add(vicThing.Acts[vicThing.Acts.Count - 1]);
            if (Save.stash) StashLook();
            CollegeDoorway();
        }

        // ---------- Kingpin ----------

        void BuyOutVic()
        {
            if (Save.stash || Save.money + Save.dirty < BuyoutPrice) return;
            PayMixed(BuyoutPrice);
            Save.stash = true;
            StashLook();
            Burst(VicAt + Vector3.up * 3, CrewColor);
            Sfx("jingle_skill", 0.7f);
            Hud.OpenStory("house", "The stash house is yours", new Vector2(900, 470), out var body);
            var text = Ui.Label("Text", body, "Vic hands you the keys to the old shed. \"You run this town now. I'll still pack the orders, you call the shots.\"\n\nStock costs 30% less, busts only take what you carry, and other crews will text you wholesale orders. The police are paying more attention, though.", 25, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 90);
            var ok = Hud.Pill(body, "Let's go", Hud.Mint, Hud.Ink, 26, Hud.CloseModal);
            Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(240, 74));
            if (!Shooting) Save.Write();
        }

        void StashLook()
        {
            if (stashLook != null) return;
            stashLook = new GameObject("Stash house");
            stashLook.transform.SetParent(vicSpot.transform, false);
            var crate = Shapes.Mat(Shapes.Hex("#8A6A45"), 0.2f);
            foreach (var (x, y, z) in new[] { (-1.9f, 0.3f, -0.6f), (-1.3f, 0.3f, -0.7f), (-1.6f, 0.9f, -0.65f) })
                Shapes.RoundedBox(stashLook.transform, new Vector3(x, y, z), new Vector3(0.55f, 0.55f, 0.55f), crate, "Crate", false, 0.03f);
            Shapes.RoundedBox(stashLook.transform, new Vector3(0, 2.45f, -0.95f), new Vector3(2.2f, 0.06f, 0.06f), Shapes.Glow(CrewColor), "Neon strip", false, 0.02f);
            var cam = Shapes.RoundedBox(stashLook.transform, new Vector3(-2.3f, 2.6f, -1.0f), new Vector3(0.22f, 0.14f, 0.3f), Shapes.Mat(Shapes.Hex("#2C2F36"), 0.4f), "Camera", false, 0.02f);
            Shapes.Ball(cam.transform, new Vector3(0, 0, -0.6f), 0.4f, Shapes.Glow(Shapes.Hex("#E2463A")), "Rec light");
            var l = new GameObject("Glow").AddComponent<Light>();
            l.transform.SetParent(stashLook.transform, false);
            l.transform.localPosition = new Vector3(0, 2.2f, -0.4f);
            l.type = LightType.Point; l.range = 6; l.intensity = 1.1f; l.color = CrewColor; l.shadows = LightShadows.None;
        }

        void ShipWholesale()
        {
            int g = Save.wholesaleGood;
            if (g < 0 || Save.dealStock[g] < Save.wholesaleQty) return;
            Save.dealStock[g] -= Save.wholesaleQty;
            DirtyEarn(Save.wholesalePay);
            Save.dealSales += Save.wholesaleQty;
            Save.lastDealDay = Save.day;
            Save.heat = Mathf.Min(100, Save.heat + 5);
            Save.probe = Mathf.Min(100, Save.probe + 3);
            Toast("Wholesale order shipped: " + Save.wholesaleQty + " " + Goods[g].name.ToLower() + ". +$" + Save.wholesalePay.ToString("N0") + " dirty cash.");
            Burst(You.Head, CrewColor);
            Save.wholesaleGood = -1;
        }

        void Raid()
        {
            if (CaptainKillsRaid()) return;
            Save.raids++;
            if (Save.lawyer)
            {
                Save.lawyer = false;
                Save.probe = 45;
                Hud.OpenStory("balance-scale", "Your lawyer stepped in", new Vector2(900, 440), out var lb);
                var lt = Ui.Label("Text", lb, "Maple Police were about to raid the stash house. Your lawyer found a problem with the warrant and the whole thing fell apart.\n\nThe retainer is used up. The probe has cooled off, but it isn't gone.", 25, Color.white, false, TextAnchor.UpperLeft);
                Ui.Stretch(lt.rectTransform, 0, 0, 0, 90);
                var lok = Hud.Pill(lb, "Close one", Hud.Mint, Hud.Ink, 26, Hud.CloseModal);
                Ui.Place((RectTransform)lok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(240, 74));
                return;
            }
            int fine = 5000;
            int seized = Seize(0).cash;
            Save.runners = 0;
            for (int b = 0; b < Save.turf.Length; b++) Save.turf[b] = 0;
            Save.turfHit = -1;
            for (int b = 0; b < flags.Length; b++) MakeFlag(b);
            if (!Save.stashHome) { Save.stash = false; if (stashLook != null) { Destroy(stashLook); stashLook = null; } }
            Save.billsDue += fine;
            Save.heat = 50; Save.probe = 20;
            Save.wholesaleGood = -1;
            Sfx("ui_error_004", 0.9f);
            Hud.OpenStory("police-car-light", "Raid!", new Vector2(940, 520), out var body);
            var text = Ui.Label("Text", body, "Sirens everywhere. Maple Police hit " + (Save.stashHome ? RaidHome.Name : "the stash house") + " and every corner at once.\n\nThey seized your stock and $" + seized.ToString("N0") + " of dirty cash, your runners scattered, and every block is gone. A $" + fine.ToString("N0") + " fine was added to your bills." + (SavedLine != "" ? "\n\n" + SavedLine.Trim() : "\n\nYou're back to square one. Maybe it's time to go legit?"), 24, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 90);
            var ok = Hud.Pill(body, "Ouch", Hud.Coral, Color.white, 26, Hud.CloseModal);
            Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(220, 74));
        }

        // ---------- Maple Community College ----------

        void CollegeDoorway()
        {
            var door = new GameObject("College door");
            door.transform.SetParent(Town.transform, false);
            door.transform.position = CollegeDoor;
            door.transform.rotation = Quaternion.Euler(0, 180, 0);
            var glass = Shapes.Mat(Color.Lerp(Shapes.Hex("#2B3A55"), Shapes.Hex("#7A3B5C"), 0.25f), 0.9f);
            var frame = Shapes.Mat(Shapes.Hex("#7A3B5C"), 0.5f);
            Shapes.Box(door.transform, new Vector3(-0.5f, 1.2f, 0), new Vector3(0.96f, 2.4f, 0.08f), glass, "Door");
            Shapes.Box(door.transform, new Vector3(0.5f, 1.2f, 0), new Vector3(0.96f, 2.4f, 0.08f), glass, "Door");
            Shapes.Box(door.transform, new Vector3(0, 2.46f, 0), new Vector3(2.2f, 0.14f, 0.14f), frame, "Frame");
            foreach (var x in new[] { -1.06f, 1.06f }) Shapes.Box(door.transform, new Vector3(x, 1.2f, 0), new Vector3(0.1f, 2.5f, 0.14f), frame, "Jamb");
            Shapes.RoundedBox(door.transform, new Vector3(0, 0.01f, -0.6f), new Vector3(1.8f, 0.02f, 0.9f), Shapes.Mat(Shapes.Hex("#3A3F4C"), 0.1f), "Mat", false, 0.02f);
            Shapes.Ball(door.transform, new Vector3(-1.5f, 2.2f, -0.3f), 0.2f, Shapes.Glow(Shapes.Hex("#FFE2A8")), "Lamp");
            var t = door.AddComponent<Thing>();
            t.Id = "college"; t.Title = "Maple Community College";
            t.Stand = new Vector3(51, 0, -67.3f); t.Face = 180;
            var box = door.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.3f, -0.3f); box.size = new Vector3(2.4f, 2.7f, 1.2f);
            t.Add(new Act { Name = "Enroll in pharmacy school", Minutes = 20, Cost = TuitionPrice, School = true, Line = "I'd like to sign up for the pharmacy program.", Blocked = s => s.enrolled || s.license ? "You're already enrolled" : null, OnDone = l => l.Enroll() });
            t.Add(new Act { Name = "Attend a night class", Minutes = 5, Line = "Off to class.", Blocked = ClassBlocked, OnDone = l => l.AttendClass() });
            t.Add(new Act { Name = "Take the licensing exam · $" + ExamPrice, Minutes = 10, Cost = ExamPrice, School = true, Line = "Here goes nothing.", Blocked = s => s.license ? "You're licensed" : !s.enrolled ? "Enroll first" : s.classes < ClassesNeeded ? "Finish all " + ClassesNeeded + " classes first" : s.examDay == s.day ? "You can retake it tomorrow" : null, OnDone = l => l.TakeExam() });
            t.Add(new Act { Name = "Study in the library", Minutes = 60, Also = new[] { (Need.Fun, -4f) }, Trains = Skill.Business, Xp = 50, Line = "Quiet in here." });
            Town.Pins.Add((new Vector2(CollegeDoor.x, -73.5f), Shapes.Hex("#7A3B5C"), "College"));
        }

        static string ClassBlocked(LifeSave s)
        {
            if (s.license) return "You already have your license";
            if (!s.enrolled) return "Enroll first";
            if (s.classes >= ClassesNeeded) return "All classes done. Take the exam!";
            if (s.classDay == s.day) return "One class a night";
            if (s.minute < 18 * 60 || s.minute >= 21 * 60) return "Night classes start between 6 and 9 PM";
            return null;
        }

        void Enroll()
        {
            Save.enrolled = true;
            Save.classes = Mathf.Min(Save.classes, ClassesNeeded);
            Burst(You.Head, Shapes.Hex("#7A3B5C"));
            Sfx("jingle_skill", 0.6f);
            Toast("You're enrolled! Night classes run 6 to 9 PM. " + ClassesNeeded + " classes, then the licensing exam.");
        }

        static readonly string[] ClassNames = { "Pharmacology 101", "Chemistry for Pharmacists", "Dosing Math", "Patient Care", "Drug Interactions", "Pharmacy Law", "Compounding Lab", "Exam Review" };

        void AttendClass()
        {
            string name = ClassNames[Mathf.Clamp(Save.classes, 0, ClassNames.Length - 1)];
            Save.classes++;
            Save.classDay = Save.day;
            Save.minute = Mathf.Min(Save.minute + 120, 23 * 60 + 50);
            Save.needs[(int)Need.Energy] = Mathf.Max(0, Save.needs[(int)Need.Energy] - 12);
            Save.needs[(int)Need.Fun] = Mathf.Max(0, Save.needs[(int)Need.Fun] - 8);
            Save.needs[(int)Need.Social] = Mathf.Min(100, Save.needs[(int)Need.Social] + 12);
            Save.skills[(int)Skill.Business] += 70;
            Save.probe = Mathf.Max(0, Save.probe - 3);
            Sfx("ui_confirmation_002", 0.5f);
            Toast("Two hours of " + name + " later... Class " + Save.classes + " of " + ClassesNeeded + " done." + (Save.classes >= ClassesNeeded ? " Time for the licensing exam!" : ""));
        }

        void TakeExam()
        {
            Save.examDay = Save.day;
            var pool = new List<Careers.Choice>(Careers.Exam);
            var picks = new List<Careers.Choice>();
            for (int i = 0; i < 5 && pool.Count > 0; i++) { int k = UnityEngine.Random.Range(0, pool.Count); picks.Add(pool[k]); pool.RemoveAt(k); }
            int right = 0;
            void Ask(int i)
            {
                if (i >= picks.Count) { ExamResult(right, picks.Count); return; }
                Decide(picks[i], score => { if (score >= 2) right++; Ask(i + 1); });
            }
            Ask(0);
        }

        void ExamResult(int right, int total)
        {
            bool pass = right >= total - 1;
            Hud.OpenStory(pass ? "graduation-cap" : "open-book", pass ? "You passed!" : "Not this time", new Vector2(900, 460), out var body);
            var text = Ui.Label("Text", body, pass
                ? "You got " + right + " of " + total + " right. You're a licensed pharmacist!\n\nWillow Pharmacy on Main Street is hiring. Apply in the Jobs app. The pay is the best in town, and nobody needs to know about the back door."
                : "You got " + right + " of " + total + ". You need " + (total - 1) + " to pass.\n\nStudy in the college library, then retake the exam tomorrow.", 25, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 90);
            var ok = Hud.Pill(body, pass ? "Let's go" : "I'll study", pass ? Hud.Mint : Hud.Coral, pass ? Hud.Ink : Color.white, 26, Hud.CloseModal);
            Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(240, 74));
            if (pass)
            {
                Save.license = true;
                Save.probe = Mathf.Max(0, Save.probe - 15);
                Burst(You.Head, Hud.Gold);
                Sfx("jingle_skill", 0.8f);
            }
            else Sfx("ui_error_004", 0.6f);
        }

        // ---------- Willow Pharmacy ----------

        void PharmacyJob(Workplace w)
        {
            var s = w.St;
            s["counter"].Add(Handoff("Hand it over", "fill", 3, "book", sc => Says(sc, "Customer: \"Thank you so much!\"", "Customer: \"Okay, thanks.\"", "Customer: \"Wait, this isn't right...\"")));
            s["fill"].Add(Carry("Fill a prescription", "fill", 30, Skill.Business, () => Pick(Careers.Fills), s["counter"], "Hand it over", "book", "pickup", "No scripts waiting"));
            s["fill"].Add(Review("Check a prescription", "script", 20, Skill.Business, Careers.Scripts, Pose.Stand, "No new scripts"));
            s["consult"].Add(Task("Counsel a customer", "counsel", 20, Skill.Charisma, () => Pick(Careers.Counsels), none: "Nobody needs advice"));
            s["stock"].Add(Chore("Restock the shelves", "stock", 30, Skill.Fitness, () => 1, _ => "Shelves look sharp. Mr. Okafor nods.", none: "Shelves are full"));
            var back = s["backdoor"];
            back.Add(new Act
            {
                Name = "Move pills out the back", Minutes = 15, Anim = "pickup", Loop = false, Line = "Nobody saw a thing.",
                Blocked = sv => sv.backDay == sv.day ? "Already moved some today" : null,
                OnDone = l => l.BackDoorSale()
            });
            back.Add(new Act
            {
                Name = "Skim pills for your crew", Minutes = 10, Anim = "pickup", Loop = false, Line = "A few won't be missed.",
                Blocked = sv => !sv.dealOn ? "You're out of that game" : sv.skimDay == sv.day ? "Already skimmed today" : null,
                OnDone = l => { l.Save.dealStock[3] += 8; l.Save.skimDay = l.Save.day; l.Save.audit = Mathf.Min(100, l.Save.audit + 9); l.Toast("8 pills slipped into your bag for the crew.  Audit risk " + Mathf.RoundToInt(l.Save.audit) + "/100", l.Save.audit >= 60); }
            });
            back.Add(new Act
            {
                Name = "Fix the count log", Minutes = 30, Trains = Skill.Business, Xp = 30, Pose = Pose.Stand, Anim = "idle", Line = "Carry the one...",
                Blocked = sv => sv.audit < 5 ? "The books look clean" : null,
                OnDone = l => { l.Save.audit = Mathf.Max(0, l.Save.audit - (8 + l.SkillLevel(Skill.Business) * 2)); l.Toast("The count log looks right again.  Audit risk " + Mathf.RoundToInt(l.Save.audit) + "/100"); }
            });
        }

        void BackDoorSale()
        {
            int pay = 450 + Save.careerLevel * 120 + (DealRank >= 2 ? 200 : 0);
            DirtyEarn(pay);
            Save.backDay = Save.day;
            Save.backSold++;
            Save.audit = Mathf.Min(100, Save.audit + 12);
            Burst(You.Head, CrewColor);
            Sfx("jingle_money", 0.5f);
            Toast("Back-door sale: +$" + pay.ToString("N0") + " dirty cash.  Audit risk " + Mathf.RoundToInt(Save.audit) + "/100", Save.audit >= 60);
            if (Save.audit >= 60) Hud.Say("The numbers are getting hard to hide...", Hud.Coral, 4);
        }

        void EmpireTick()
        {
            bool want = Save.inspectDay == Save.day && AtWork && Save.career == "pharmacy";
            if (want && inspector == null)
            {
                var w = JobRoom("pharmacy");
                inspector = Avatar.Spawn(w.transform, "Suit_Female", 2, 3, 2, 0, "Inspector");
                var at = w.O + new Vector3(10.6f, 0, 6.2f);
                inspector.transform.position = at;
                inspector.transform.rotation = Quaternion.Euler(0, 90, 0);
                inspector.Play("idle", false, true);
                var col = inspector.gameObject.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.4f;
                var t = inspector.gameObject.AddComponent<Thing>();
                t.Id = "inspector"; t.Title = "State inspector";
                t.Stand = at + new Vector3(1.1f, 0, 0); t.Face = 270;
                t.Add(new Act { Name = "Show the inspector the books", Minutes = 20, Line = "Of course. Right this way.", OnDone = l => l.Inspection() });
                w.Things.Add(t);
                Toast("A state inspector just walked in. Talk to them before 5 PM.", true);
            }
            if (!want && inspector != null)
            {
                if (jobRooms.TryGetValue("pharmacy", out var w2) && w2 != null) w2.Things.RemoveAll(t => t != null && t.Id == "inspector");
                Destroy(inspector.gameObject); inspector = null;
            }
        }

        void Inspection()
        {
            int biz = SkillLevel(Skill.Business), cha = SkillLevel(Skill.Charisma);
            var c = new Careers.Choice
            {
                Title = "Surprise inspection",
                Text = "\"Your count log for controlled medicines is off by " + (40 + Mathf.RoundToInt(Save.audit) * 3) + " pills. Explain.\"",
                Options = new[]
                {
                    ("Blame a shipping error and show the invoices", biz >= 3 ? 2 : 0),
                    ("Charm them and walk through the log you fixed", Save.audit < 70 && cha >= 2 ? 2 : -1),
                    ("Come clean and pay the fine", 1),
                }
            };
            Decide(c, score =>
            {
                Save.inspectDay = -1;
                string title, line;
                if (score >= 2) { Save.audit = Mathf.Max(0, Save.audit - 30); title = "Signed off"; line = "The inspector closes the binder. \"Everything checks out. Have a nice day.\"\n\nThat was close."; }
                else if (score == 1) { Save.audit = 10; Save.billsDue += 3000; Save.perf = Mathf.Max(0, Save.perf - 15); title = "A hefty fine"; line = "A $3,000 fine was added to your bills and Mr. Okafor is not happy. But you kept your license."; }
                else if (score == 0) { Save.audit = Mathf.Max(0, Save.audit - 10); Save.billsDue += 1500; title = "A warning"; line = "\"I'll let it go with a $1,500 fine. I'll be back.\"\n\nThe fine was added to your bills."; }
                else
                {
                    Save.license = false; Save.classes = ClassesNeeded - 2; Save.audit = 0; Save.billsDue += 5000;
                    if (AtWork) LeaveOffice();
                    Save.career = ""; Save.careerLevel = 0;
                    title = "License suspended";
                    line = "The inspector saw right through it. Your license is suspended, you're out at Willow Pharmacy, and a $5,000 fine was added to your bills.\n\nTake 2 refresher classes at the college and pass the exam again to get it back.";
                }
                Hud.OpenStory(score >= 2 ? "clipboard" : "warning", title, new Vector2(900, 470), out var body);
                var text = Ui.Label("Text", body, line, 25, Color.white, false, TextAnchor.UpperLeft);
                Ui.Stretch(text.rectTransform, 0, 0, 0, 90);
                var ok = Hud.Pill(body, "Okay", score >= 2 ? Hud.Mint : Hud.Coral, score >= 2 ? Hud.Ink : Color.white, 26, Hud.CloseModal);
                Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(220, 74));
                Sfx(score >= 2 ? "jingle_skill" : "ui_error_004", 0.6f);
            }, false);
        }

        // ---------- Every morning ----------

        void EmpireNewDay()
        {
            Save.audit = Mathf.Max(0, Save.audit - 4);
            if (Save.inspectDay >= 0 && Save.inspectDay < Save.day)
            {
                Save.inspectDay = -1;
                Save.billsDue += 1500;
                Toast("You dodged the state inspector. That's a $1,500 fine.", true);
            }
            if (Save.career == "pharmacy" && Careers.IsWorkday(Save.day) && Save.audit >= 45 && UnityEngine.Random.value < (Save.audit - 35) / 90f)
            {
                Save.inspectDay = Save.day;
                Toast("Bea texts: \"Heads up, a state inspector is coming in today.\"", true);
            }

            // Wholesale orders when you run the stash house.
            if (Save.stash && Save.dealOn)
            {
                if (Save.wholesaleGood >= 0 && Save.wholesaleDay < Save.day - 2) { Save.wholesaleGood = -1; Notify("wholegone" + Save.day, "Wholesale", "The crew across town waited three days and bought from someone else. Watch Messages for the next order.", null, null, 5); }
                if (Save.wholesaleGood < 0 && UnityEngine.Random.value < 0.6f)
                {
                    Save.wholesaleGood = UnityEngine.Random.Range(0, Crystal);
                    // Bigger crews want bigger orders once you have dealers of your own.
                    Save.wholesaleQty = Mathf.Min(500, UnityEngine.Random.Range(10, 21) * (Save.dealerNames.Count > 0 ? 10 : 1) + Save.dealerNames.Count * 50);
                    Save.wholesalePay = Mathf.RoundToInt(Save.wholesaleQty * Goods[Save.wholesaleGood].sell * 0.8f);
                    Save.wholesaleDay = Save.day;
                    Notify("whole" + Save.day, "Wholesale", "A crew across town wants " + Save.wholesaleQty + " " + Goods[Save.wholesaleGood].name.ToLower() + " for $" + Save.wholesalePay.ToString("N0") + ". Ship it from the stash house within three days.", "Take me there", () => SetWaypoint(VicAt, "Stash house"), 8, () => Save.wholesaleGood >= 0, () => { Save.wholesaleGood = -1; Toast("You passed on the order."); });
                }
            }

            // The police probe builds while you run turf, and cools when you lie low or go legit.
            if (Save.dealOn && DealRank >= 2)
                Save.probe += (Save.heat * 0.06f + TurfCount * 1.0f + (Save.stash ? 1.5f : 0) + Save.dealerNames.Count * 0.8f) * (Save.cops >= 2 ? 0.5f : 1f);
            if (Save.lastDealDay < Save.day - 2) Save.probe -= 5;
            if (Save.enrolled || Save.license) Save.probe -= 2;
            Save.probe -= VaultUp.CaseNight[VaultLevel(VaultUp.Records)];      // the records room feeds the fire every night
            Save.probe = Mathf.Clamp(Save.probe, 0, 100);
            if (Save.probe >= 50 && !probeWarned50) { probeWarned50 = true; Toast("Vic: \"Word is Maple Police opened a case on you.\"", true); }
            if (Save.probe >= 80 && !probeWarned80) { probeWarned80 = true; Toast("Vic: \"They're close. Lie low or get a lawyer.\"", true); }
            if (Save.probe < 45) { probeWarned50 = false; probeWarned80 = false; }
            if (Save.probe >= 100) { if (Save.stash && !Save.lawyer && Save.cops < 3) RaidWarning(); else Raid(); }
        }

        // ---------- Phone cards ----------

        void KingpinCard(RectTransform body)
        {
            var buttons = new List<(string, bool, Action)>();
            string lines;
            string probe = "Police probe " + Mathf.RoundToInt(Save.probe) + "/100" + (Save.lawyer ? "  ·  lawyer on retainer" : "");
            if (!Save.dealOn) lines = "Get Vic's number on the After dark page to start.";
            else if (DealRank < 3) lines = "Own all " + Blocks.Length + " blocks to become the kingpin (" + TurfCount + " of " + Blocks.Length + ").\n" + (DealRank >= 2 ? probe : "");
            else if (!Save.stash)
            {
                lines = "Every block is yours. Buy out Vic and his shed becomes your stash house: stock 30% cheaper, safer busts, wholesale orders.\n" + probe;
                bool ok = Save.money + Save.dirty >= BuyoutPrice;
                buttons.Add(("Buy out Vic · $" + BuyoutPrice.ToString("N0"), ok, () => { Hud.CloseModal(); BuyOutVic(); }));
            }
            else
            {
                lines = (Save.wholesaleGood >= 0 ? "Order: " + Save.wholesaleQty + " " + Goods[Save.wholesaleGood].name.ToLower() + " for $" + Save.wholesalePay.ToString("N0") + "." : "No wholesale order right now.") + "\n" + probe;
                buttons.Add(("Go to the stash house", true, () => { Hud.CloseModal(); SetWaypoint(VicAt, "Stash house"); }));
            }
            if (Save.dealOn && DealRank >= 2 && !Save.lawyer)
                buttons.Add(("Lawyer on retainer · $" + LawyerPrice.ToString("N0"), CanBuy(Save, LawyerPrice), () => { Spend(LawyerPrice, "Lawyer"); Save.lawyer = true; Hud.CloseModal(); OpenHustles(); Toast("Your lawyer will handle it if the police ever raid you. Once."); }));
            HustleCard(body, 0, "Kingpin", "lights", "#5E4B8B", lines, buttons);
        }

        void SchoolCard(RectTransform body)
        {
            var buttons = new List<(string, bool, Action)>();
            string lines;
            if (Save.license) lines = "Licensed pharmacist. You passed the exam at Maple Community College.";
            else if (!Save.enrolled) lines = "Go legit. The pharmacy program at Maple Community College on Main Street: " + ClassesNeeded + " night classes (6 to 9 PM), then the licensing exam. " + (Save.vetTier >= 1 ? "Tuition is free for you: veterans' college benefits." : "Tuition $" + TuitionPrice.ToString("N0") + ".");
            else lines = "Class " + Mathf.Min(Save.classes, ClassesNeeded) + " of " + ClassesNeeded + " done. " + (Save.classes >= ClassesNeeded ? "Take the licensing exam at the college." : "One class a night, 6 to 9 PM.") + "\nGoing to school cools off the police probe.";
            if (!Save.license) buttons.Add(("Mark the college", true, () => { Hud.CloseModal(); SetWaypoint(new Vector3(51, 0, -67.3f), "College"); }));
            HustleCard(body, 1, "College", "mail", "#7A3B5C", lines, buttons);
        }

        void PharmacyCard(RectTransform body)
        {
            var buttons = new List<(string, bool, Action)>();
            string lines;
            if (!Save.license) lines = "Willow Pharmacy only hires licensed pharmacists. The pay is the best in town, and the back door has its own menu.";
            else if (Save.career != "pharmacy")
            {
                lines = "You're licensed! Willow Pharmacy on Main Street is hiring at $" + Careers.Find("pharmacy").Pay[0] + " an hour.";
                buttons.Add(("Apply at Willow Pharmacy", true, () => { Hud.CloseModal(); Hire(Careers.Find("pharmacy")); }));
            }
            else lines = Careers.Find("pharmacy").Titles[Mathf.Clamp(Save.careerLevel, 0, 5)] + " at Willow Pharmacy.\n" + Save.backSold + " back-door sales.  Audit risk " + Mathf.RoundToInt(Save.audit) + "/100" + (Save.inspectDay == Save.day ? "\nInspector in the store today!" : "") + "\nFix the count log at the back door to lower it.";
            HustleCard(body, 2, "Pharmacy", "heart", "#2FA36B", lines, buttons);
        }

        // ---------- Screenshot tour ----------

        IEnumerator EmpireShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.day = 5; Save.minute = 19 * 60;
            Save.money = 40000; Save.dealOn = true; Save.dealSales = 60; Save.dirty = 12000; Save.heat = 30; Save.runners = 3;
            Save.dealStock = new[] { 10, 8, 6, 24, 6, 4, 0, 0, 0 };
            for (int b = 0; b < Save.turf.Length; b++) Save.turf[b] = 1;
            BuyOutVic();
            Hud.CloseModal();
            Save.wholesaleGood = 3; Save.wholesaleQty = 15; Save.wholesalePay = 2040; Save.wholesaleDay = Save.day;
            Save.probe = 62;
            hustlePage = 3;
            OpenHustles();
            yield return snap("105-empire", 1.4f);
            Hud.CloseModal();
            Save.minute = 22 * 60;
            NightTick(0);
            You.Place(vicThing.Stand, 0);
            Cam(VicAt + new Vector3(-0.5f, 1, -1), 200, 22, 8.5f);
            yield return snap("106-stash-house", 3f);
            // College.
            Save.minute = 18 * 60 + 30;
            You.Place(new Vector3(51, 0, -66.6f), 180);
            Cam(new Vector3(51, 1.6f, -68), 180, 16, 10f);
            Save.enrolled = true;
            yield return snap("107-college", 3f);
            Save.classes = ClassesNeeded;
            Decide(Careers.Exam[0], _ => { });
            yield return snap("108-exam", 1.2f);
            Hud.CloseModal();
            ExamResult(5, 5);
            yield return snap("109-licensed", 1.2f);
            Hud.CloseModal();
            // A day at Willow Pharmacy.
            Hire(Careers.Find("pharmacy"));
            Hud.CloseModal();
            Save.day = 8; Save.minute = 9 * 60 + 30; Save.endedDay = -1; Save.perf = 70; Save.taskDay = -1;
            EnterOffice();
            yield return snap("110-pharmacy", 3f);
            var w = JobRoom("pharmacy");
            var fill = w.St["fill"];
            You.Enqueue(fill, fill.Get("Fill a prescription"));
            Rig.Focus = fill.Stand + Vector3.up * 0.6f; Rig.Distance = 8; Rig.Pitch = 34; Rig.Yaw = 20;
            yield return snap("111-pharmacy-fill", 4f);
            Hud.CloseModal();
            You.ResetAll();
            var back = w.St["backdoor"];
            You.Place(back.Stand, back.Face);
            You.Enqueue(back, back.Get("Move pills out the back"));
            Rig.Focus = back.Stand + Vector3.up * 0.6f; Rig.Distance = 6; Rig.Pitch = 36; Rig.Yaw = 90;
            yield return snap("112-back-door", 3f);
            Save.audit = 72; Save.inspectDay = Save.day;
            EmpireTick();
            Inspection();
            yield return snap("113-inspector", 1.4f);
            Hud.CloseModal();
            Save.inspectDay = -1;
            EmpireTick();
            You.ResetAll();
            LeaveOffice();
            Save.probe = 100; Save.lawyer = false;
            Raid();
            yield return snap("114-raid", 1.2f);
            Hud.CloseModal();
            hustlePage = 0;
            Save.dealOn = false; Save.career = ""; Save.license = false; Save.enrolled = false; Save.classes = 0; Save.audit = 0; Save.probe = 0; Save.dirty = 0;
            CrewTick(false);
        }
    }
}
