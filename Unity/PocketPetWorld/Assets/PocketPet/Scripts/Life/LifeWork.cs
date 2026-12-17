using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Your main job: find one on your phone, get to Brightside Co. by 9, work through
    /// the day's tasks with real choices, get paid at 5, and climb from Intern to CEO.
    public partial class Life
    {
        public Office Office { get; private set; }
        public bool AtWork { get; private set; }
        static readonly Vector3 TowerStand = new Vector3(2, 0, -106.8f);

        RectTransform workCard;
        Text workTitle, workSub, perfLabel;
        Image perfFill;
        readonly List<(Image dot, Image check, Text label)> taskRows = new List<(Image, Image, Text)>();

        static readonly Dictionary<string, string> TaskNames = new Dictionary<string, string>
        {
            ["order"] = "Cook an order", ["taste"] = "Taste and fix a dish", ["prep"] = "Prep the ingredients", ["dish"] = "Wash the dishes", ["special"] = "Plan tomorrow's special", ["train"] = "Train Kai",
            ["diag"] = "Diagnose a car", ["oil"] = "Change the oil", ["parts"] = "Fit a new part", ["quote"] = "Quote a customer", ["tires"] = "Rotate the tires", ["mentor"] = "Help Rae",
            ["patient"] = "Check a patient", ["lab"] = "Review a lab result", ["chart"] = "Update a chart", ["supply"] = "Restock the exam room", ["rounds"] = "Do rounds",
            ["call"] = "Answer a call", ["file"] = "File a report", ["patrol"] = "Go on patrol", ["visitor"] = "Help a visitor", ["case"] = "Work the case board", ["fitness"] = "Train at the gym",
            ["email"] = "Answer an email",
            ["paper"] = "Review a paper",
            ["meeting"] = "Meet with a client",
            ["fill"] = "Fill a prescription", ["script"] = "Check a prescription", ["counsel"] = "Counsel a customer", ["stock"] = "Restock the shelves",
            ["report"] = "Print the report for Morgan",
            ["coffee"] = "Bring Morgan a coffee",
            ["standup"] = "Run the team stand-up",
            ["review"] = "Review Leo's work",
            ["formation"] = "Fall in for formation", ["orders"] = "Get today's orders", ["train"] = "Train for your route", ["pt"] = "Do PT",
            ["range"] = "Qualify on the range", ["course"] = "Run the obstacle course", ["bunk"] = "Square away your bunk", ["guard"] = "Stand guard duty", ["lead"] = "Call the drill",
        };

        Careers.Career MyCareer => Careers.Find(Save.career);
        string JobTitle => MyCareer == null ? "" : MyCareer.Titles[Mathf.Clamp(Save.careerLevel, 0, MyCareer.Titles.Length - 1)];
        int PayRate => MyCareer == null ? 0 : MyCareer.Pay[Mathf.Clamp(Save.careerLevel, 0, MyCareer.Pay.Length - 1)];
        bool Biz => Save.career == "business";
        Workplace Job => Jobs.TryGetValue(Save.career, out var w) ? w : null;
        List<Thing> WorkThings => Biz || Job == null ? Office.Things : Job.Things;
        string BossName => MyCareer?.BossFirst ?? "Your boss";
        string WorkName => MyCareer?.Short ?? "work";
        Vector3 DoorStand => MyCareer == null ? TowerStand : new Vector3(MyCareer.DoorX, 0, MyCareer.DoorZ);

        void SetUpWork()
        {
            Office = Office.Build(transform);
            // The tower's front doors.
            var door = new GameObject("Brightside doors");
            door.transform.SetParent(Town.transform, false);
            door.transform.position = new Vector3(2, 0, -105.45f);
            var glass = Shapes.Mat(Shapes.Hex("#2B3A55"), 0.9f);
            var frame = Shapes.Mat(Shapes.Hex("#1B2133"), 0.5f);
            Shapes.Box(door.transform, new Vector3(-0.62f, 1.3f, 0), new Vector3(1.2f, 2.6f, 0.08f), glass, "Door");
            Shapes.Box(door.transform, new Vector3(0.62f, 1.3f, 0), new Vector3(1.2f, 2.6f, 0.08f), glass, "Door");
            Shapes.Box(door.transform, new Vector3(0, 2.68f, 0), new Vector3(2.7f, 0.16f, 0.14f), frame, "Frame");
            Shapes.RoundedBox(door.transform, new Vector3(0, 3.05f, -0.7f), new Vector3(3.6f, 0.14f, 1.6f), frame, "Canopy", false, 0.04f);
            foreach (var x in new[] { -0.08f, 0.08f }) Shapes.Box(door.transform, new Vector3(x, 1.3f, -0.06f), new Vector3(0.04f, 0.5f, 0.04f), Shapes.Mat(Shapes.Hex("#C9CED8"), 0.9f), "Handle");
            var t = door.AddComponent<Thing>();
            t.Id = "brightside"; t.Title = "Brightside Co.";
            t.Stand = TowerStand; t.Face = 0;
            var box = door.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.4f, -0.4f); box.size = new Vector3(3.6f, 3f, 1.6f);
            t.Add(new Act { Name = "Go to work", Minutes = 1, Blocked = s => WorkBlockedAt("business", s), OnDone = l => l.EnterOffice() });
            t.Add(new Act { Name = "Ask about jobs", Minutes = 0, Line = "Are you hiring?", OnDone = l => l.OpenJobs() });

            phone.Add(new Act { App = true, Name = "Jobs and work", Minutes = 2, Prop = "phone", OnDone = l => l.OpenJobs() });

            // At the office.
            var o = Office;
            o.MyDesk.Add(new Act { Name = "Answer an email", Minutes = 18, Pose = Pose.Sit, Trains = Skill.Charisma, Xp = 30, Also = new[] { (Need.Fun, -4f) }, Blocked = s => Open("email") ? null : "Inbox zero!", Ask = () => Pick(Careers.Emails), OnDone = l => l.Finish("email", l.Asked) });
            o.MyDesk.Add(new Act { Name = "Review a paper", Minutes = 30, Pose = Pose.Sit, Trains = Skill.Business, Xp = 35, Blocked = s => Open("paper") ? null : "Nothing to review", OnDone = l => l.ReviewPaper() });
            o.MyDesk.Add(new Act { Name = "Browse the web", Minutes = 30, Pose = Pose.Sit, Main = Need.Fun, Gain = 35 });
            o.Meeting.Add(new Act { Name = "Meet with a client", Minutes = 60, Pose = Pose.Sit, Trains = Skill.Charisma, Xp = 35, Also = new[] { (Need.Social, 12f) }, Blocked = s => Open("meeting") ? null : "No meetings booked", OnDone = l => l.Pitch() });
            o.Meeting.Add(new Act { Name = "Run the team stand-up", Minutes = 30, Pose = Pose.Sit, Trains = Skill.Charisma, Xp = 30, Blocked = s => Open("standup") ? null : "Not today", Ask = () => Pick(Careers.Standups), OnDone = l => l.Finish("standup", l.Asked) });
            o.Printer.Add(new Act { Name = "Print the report", Minutes = 15, Anim = "pickup", Loop = false, Trains = Skill.Business, Xp = 15, Blocked = s => Open("report") ? null : "Nothing to print", OnDone = l => l.You.Enqueue(l.Office.Boss, l.Office.Boss.Get("Hand in the report"), true) });
            o.Coffee.Add(new Act { Name = "Make coffee", Minutes = 10, Main = Need.Energy, Gain = 70, Also = new[] { (Need.Bladder, -15f) }, Prop = "mug" });
            o.Coffee.Add(new Act { Name = "Make coffee for Morgan", Minutes = 8, Prop = "mug", Blocked = s => Open("coffee") ? null : "Morgan's set", OnDone = l => l.You.Enqueue(l.Office.Boss, l.Office.Boss.Get("Hand Morgan the coffee"), true) });
            o.Boss.Add(new Act { Name = "Hand in the report", Minutes = 5, Prop = "book", Hidden = true, Line = "Here's the report.", OnDone = l => l.Finish("report", 2, "Morgan: \"Clear and on time. Thanks.\"") });
            o.Boss.Add(new Act { Name = "Hand Morgan the coffee", Minutes = 3, Prop = "mug", Hidden = true, Line = "Coffee, just how you like it.", OnDone = l => l.Finish("coffee", 1, "Morgan: \"You read my mind.\"") });
            o.Boss.Add(new Act { Name = "Ask how I'm doing", Minutes = 8, Main = Need.Social, Gain = 30, Line = "How am I doing?", OnDone = l => l.BossFeedback() });
            foreach (var kv in o.Coworkers)
            {
                string who = Office.Name(kv.Key);
                kv.Value.Add(new Act { Name = "Chat with " + who, Minutes = 20, Main = Need.Social, Gain = 100, Trains = Skill.Charisma, Xp = 20, Line = "Hey " + who + ", how's it going?" });
                if (kv.Key == "leo") kv.Value.Add(new Act { Name = "Review Leo's work", Minutes = 30, Trains = Skill.Business, Xp = 30, Blocked = s => Open("review") ? null : "Leo's all good", Ask = () => Careers.Reviews[0], OnDone = l => l.Finish("review", l.Asked) });
            }
            o.Snacks.Add(new Act { Name = "Grab a snack", Minutes = 10, Main = Need.Hunger, Gain = 130, Prop = "apple" });
            o.Sofa.Add(new Act { Name = "Take a break", Minutes = 30, Pose = Pose.Sit, Main = Need.Fun, Gain = 45, Also = new[] { (Need.Energy, 12f) } });
            o.Restroom.Add(new Act { Name = "Use the restroom", Minutes = 8, Main = Need.Bladder, Gain = 600 });
            o.Elevator.Add(new Act { Name = "Leave work", Minutes = 1, OnDone = l => l.LeaveWork() });

            SetUpJobs();
            SetUpRanks();
            BuildWorkCard();
        }

        // ---------- Tasks ----------

        static Careers.Choice Pick(Careers.Choice[] list) => list[UnityEngine.Random.Range(0, list.Length)];

        bool Open(string type) => AtWork && Save.tasks.Exists(t => t.StartsWith(type) && !Save.tasksDone.Contains(t));

        void NewTasks()
        {
            if (!Biz) { NewJobTasks(); AddRankTasks(); return; }
            var list = new List<string> { "email1", "paper1", "meeting1" };
            var extra = new List<string> { "email2", "paper2", "report1", "coffee1" };
            for (int i = 0; i < 2; i++) { int k = UnityEngine.Random.Range(0, extra.Count); list.Add(extra[k]); extra.RemoveAt(k); }
            if (Save.careerLevel >= 4) list.Add("standup1");
            if (Save.careerLevel >= 5) list.Add("review1");
            Save.tasks = list;
            Save.tasksDone = new List<string>();
            Save.taskDay = Save.day;
            AddRankTasks();
        }

        /// Marks the next open task of this kind done and scores the choice made.
        void Finish(string type, int score, string line = null)
        {
            var id = Save.tasks.Find(t => t.StartsWith(type) && !Save.tasksDone.Contains(t));
            if (id == null) return;
            Save.tasksDone.Add(id);
            float delta = score >= 2 ? 4 : score == 1 ? 2 : score == 0 ? 0.5f : -3;
            Save.perf = Mathf.Clamp(Save.perf + delta, 0, 100);
            string verdict = score >= 2 ? "Great call!" : score == 1 ? "Good." : score == 0 ? "That works, sort of." : "Hmm, not the best move.";
            Toast((line ?? verdict) + "   Performance " + (delta >= 0 ? "+" : "") + delta.ToString("0.#"), score < 0);
            Sfx(score >= 1 ? "ui_confirmation_002" : "ui_error_004", 0.5f);
            if (score >= 2) Burst(You.Head, Hud.Mint);
            if (Save.tasksDone.Count == Save.tasks.Count) Hud.Say("All done for today!", Hud.Mint, 4);
        }

        void ReviewPaper()
        {
            var (doc, details, approve) = Careers.Papers[UnityEngine.Random.Range(0, Careers.Papers.Length)];
            Decide(new Careers.Choice { Title = doc, Text = details, Options = new[] { ("Approve", approve ? 2 : -1), ("Reject", approve ? -1 : 2) } }, score => Finish("paper", score), false);
        }

        void Pitch()
        {
            var c = Pick(Careers.Pitches);
            Decide(c, score =>
            {
                int charisma = Skills.Level(Save.skills[(int)Skill.Charisma]);
                float chance = score >= 2 ? 0.7f + charisma * 0.03f : 0.15f;
                bool won = UnityEngine.Random.value < chance;
                string client = c.Title.Replace("Client: ", "");
                Finish("meeting", won ? 2 : score >= 2 ? 1 : -1, won ? "Deal closed with " + client + "!" : client + " will \"think about it.\"");
                if (won) Earn(25 + 15 * Save.careerLevel, "Deal bonus");
            });
        }

        void BossFeedback()
        {
            string how = Save.perf >= 80 ? "You're on track for a promotion. Keep it up." : Save.perf >= 60 ? "Solid work. A few more great days and we'll talk promotion." : Save.perf >= 40 ? "You're doing okay. Finish your tasks and be on time." : "We need to see more from you.";
            Toast(BossName + ": \"" + how + "\"  (" + Mathf.RoundToInt(Save.perf) + "/100)");
        }

        /// A choice card: the situation and two or three answers.
        /// The answer to the question asked when the current task started.
        public int Asked;
        int decisionSpeed = -1;

        void ResumeAfterDecision()
        {
            if (decisionSpeed < 0) return;
            SetSpeed(decisionSpeed > 0 ? decisionSpeed : 1);
            decisionSpeed = -1;
        }

        /// A question card. The game pauses until you pick an answer, and tapping outside doesn't close it.
        void Decide(Careers.Choice c, Action<int> done, bool shuffle = true)
        {
            if (decisionSpeed < 0) decisionSpeed = Speed;
            SetSpeed(0);
            var card = Hud.OpenModal(c.Title, new Vector2(1000, 150 + 80 + c.Options.Length * 92), out var body, false);
            card.parent.GetComponent<Button>()?.onClick.RemoveAllListeners();
            foreach (var btn in card.GetComponentsInChildren<Button>()) if (btn.transform != card) btn.gameObject.SetActive(false);
            var text = Ui.Label("Text", body, c.Text, 27, Hud.Ink, false, TextAnchor.UpperLeft);
            Ui.Place(text.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(930, 76));
            var order = new List<int>();
            for (int i = 0; i < c.Options.Length; i++) order.Add(i);
            if (shuffle) for (int i = order.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); }
            for (int k = 0; k < order.Count; k++)
            {
                var (option, score) = c.Options[order[k]];
                var b = Hud.Pill(body, option, new Color(0.92f, 0.94f, 0.98f, 1), Hud.Ink, 25, () => { Hud.CloseModal(); ResumeAfterDecision(); done(score); });
                Ui.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -92 - k * 90), new Vector2(930, 76));
            }
        }

        // ---------- Getting to work ----------

        string WorkBlockedAt(string id, LifeSave s) => s.career != id ? (id == "army" ? "Talk to the recruiter to enlist" : "You don't work here yet") : id == "army" && s.army < 2 ? "Boot camp comes first" : WorkBlocked(s);

        string WorkBlocked(LifeSave s)
        {
            if (s.career == "") return "You don't have a job yet";
            if (!Careers.IsWorkday(s.day)) return "Closed today. You work Monday to Friday";
            if (s.minute < 7 * 60) return "The doors open at 7 AM";
            if (s.minute >= Careers.End || s.endedDay == s.day) return "Done for today. See you tomorrow";
            return null;
        }

        public void EnterOffice()
        {
            if (Soldier && Save.army < 2) { Toast("Boot camp comes first. Talk to the recruiter.", true); return; }
            if (WorkBlocked(Save) != null) { Toast(WorkBlocked(Save), true); return; }
            AtWork = true;
            You.ResetAll();
            var job = Biz ? null : Job;
            You.Grid = job != null ? job.Grid : Office.Grid;
            You.Place(job != null ? job.Entry : Office.Entry, 90);
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Bounds = job != null ? job.Bounds : Office.Bounds;
            Rig.Focus = job != null ? job.Center : Office.Center; Rig.Yaw = 0; Rig.Pitch = 50; Rig.Distance = job != null ? 17 : 21;
            Rig.Snap();
            Sfx("ui_open_002", 0.5f);
            if (Save.taskDay != Save.day) NewTasks();
            if (Save.lastWorkedDay != Save.day)
            {
                Save.lastWorkedDay = Save.day;
                Save.workMinutes = 0;
                if (Save.minute > Careers.Start + 20) { Save.perf = Mathf.Clamp(Save.perf - 4, 0, 100); Toast(BossName + ": \"Cutting it close today.\"  Performance -4", true); }
                else Toast(Save.minute < Careers.Start ? "Early bird! Work starts at 9." : "Good morning! Today's tasks are on the left.");
                ArrivalPerks();
            }
            workCard.gameObject.SetActive(true);
            RefreshWorkCard();
            if (Soldier) ArmyArrive();
        }

        void LeaveWork()
        {
            bool during = Save.minute < Careers.End && Save.lastWorkedDay == Save.day && Save.endedDay != Save.day;
            if (during) EndWorkday(true);
            else LeaveOffice();
        }

        void LeaveOffice()
        {
            if (Soldier && AtWork) ArmyDepart();
            AtWork = false;
            You.ResetAll();
            You.Grid = null;
            float face = MyCareer != null ? MyCareer.DoorFace + 180 : 180;
            You.Place(DoorStand, face);
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = DoorStand; Rig.Yaw = 0; Rig.Pitch = 42; Rig.Distance = 22;
            Rig.FollowTarget = You.transform;
            Rig.Snap();
            workCard.gameObject.SetActive(false);
            Office.People["client"].gameObject.SetActive(false);
        }

        public void RideToWork()
        {
            bool free = Tier == 3;
            if (!free && !CanBuy(Save, 12)) { Toast("A ride costs $12.", true); return; }
            Hud.CloseModal();
            if (!free) Spend(12, "Ride");
            if (InCar) ExitCar();
            You.Place(DoorStand, MyCareer.DoorFace);
            Toast("Your ride dropped you at " + WorkName + ".");
            EnterOffice();
        }

        void EndWorkday(bool early)
        {
            Save.endedDay = Save.day;
            float hours = Save.workMinutes / 60f;
            int pay = Mathf.RoundToInt(hours * PayRate);
            int done = Save.tasksDone.Count, total = Mathf.Max(1, Save.tasks.Count);
            float delta = done / (float)total * 6 - 3 + (early && Tier < 2 ? -4 : 0);
            int bonus = done * 2 >= total ? DailyBonus : 0;   // leadership bonus for pulling your weight
            int tierBefore = Tier;
            Save.perf = Mathf.Clamp(Save.perf + delta, 0, 100);
            Save.daysAtLevel++;
            bool promoted = Save.perf >= 80 && Save.daysAtLevel >= 2 && Save.careerLevel < MyCareer.Titles.Length - 1;
            string oldTitle = JobTitle;
            if (promoted) { Save.careerLevel++; Save.daysAtLevel = 0; Save.perf = 60; }
            LeaveOffice();
            if (pay > 0) Save.money += pay;   // the summary shows the pay, so no toast on top of it
            Save.money += bonus;
            DaySummary(hours, pay, done, total, delta, promoted, oldTitle, early, bonus, Tier > tierBefore);
        }

        void DaySummary(float hours, int pay, int done, int total, float delta, bool promoted, string oldTitle, bool early, int bonus, bool newTier)
        {
            Hud.OpenModal(promoted ? "You got promoted!" : early ? "You left early" : "Workday done", new Vector2(900, promoted ? (newTier ? 640 : 560) : bonus > 0 ? 520 : 470), out var body);
            var lines = new List<string>
            {
                hours.ToString("0.#") + " hours  ·  $" + pay + " pay",
                "Tasks done: " + done + " of " + total,
                promoted ? "New role, fresh start: performance is 60/100" : "Performance: " + Mathf.RoundToInt(Save.perf) + "/100  (" + (delta >= 0 ? "+" : "") + delta.ToString("0.#") + " today)",
            };
            if (bonus > 0) lines.Insert(1, (Tier == 3 ? "Top job bonus" : "Leadership bonus") + ": +$" + bonus);
            if (promoted) lines.Insert(0, oldTitle + "  →  " + JobTitle + ", now $" + PayRate + " an hour");
            if (newTier) lines.Add(TierNames[Tier] + " perks unlocked: bigger duties, " + (Tier == 1 ? "free morning coffee." : Tier == 2 ? "a daily bonus and flexible hours." : "free lunch, free rides and a bigger bonus."));
            else lines.Add(Save.perf >= 80 ? "One more strong day and you're up for promotion." : "Keep performance above 80 for 2 days to get promoted.");
            var text = Ui.Label("Summary", body, string.Join("\n\n", lines), 28, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 90);
            var ok = Hud.Pill(body, promoted ? "Celebrate" : "Head out", Hud.Mint, Hud.Ink, 26, () => { Hud.CloseModal(); if (promoted) You.Look.Play("victory", true); });
            Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(260, 74));
            if (promoted)
            {
                Sfx("jingle_skill", 0.8f);
                Burst(You.Head, Hud.Gold); Burst(You.Head + Vector3.up * 0.5f, Hud.Mint);
            }
        }

        void WorkTick(float minutes, float before)
        {
            if (AtWork)
            {
                if (Biz || Job == null) Office.Daylight(darkness); else Job.Daylight(darkness);
                if (Save.minute >= Careers.Start && Save.minute < Careers.End) Save.workMinutes += minutes;
                if (Save.minute >= Careers.End && Save.endedDay != Save.day) { You.ResetAll(); EndWorkday(false); return; }
                RefreshWorkCard();
                return;
            }
            if (Save.career != "" && Careers.IsWorkday(Save.day) && before < 8 * 60 && Save.minute >= 8 * 60)
                Toast("Work starts at 9 AM at " + MyCareer.Place + ".");
        }

        void WorkNewDay()
        {
            int prev = Save.day - 1;
            if (Save.career != "" && Careers.IsWorkday(prev) && Save.lastWorkedDay != prev && Save.hiredDay < prev)
            {
                Save.perf = Mathf.Clamp(Save.perf - 8, 0, 100);
                Toast("You missed work yesterday. " + BossName + " noticed.  Performance -8", true);
            }
        }

        // ---------- Today's tasks card ----------

        void BuildWorkCard()
        {
            var card = Hud.Card("Work", Hud.Safe, Hud.Glass);
            workCard = card.rectTransform;
            Ui.Place(workCard, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -150), new Vector2(430, 120));
            workTitle = Ui.Label("Title", card.transform, "", 24, Color.white, true, TextAnchor.UpperLeft);
            workTitle.resizeTextForBestFit = true; workTitle.resizeTextMinSize = 16; workTitle.resizeTextMaxSize = 24;
            Ui.Place(workTitle.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -14), new Vector2(390, 32));
            workSub = Ui.Label("Sub", card.transform, "", 18, Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(workSub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -46), new Vector2(390, 26));
            for (int i = 0; i < 9; i++)
            {
                var dot = Ui.Panel("Dot", card.transform, new Color(1, 1, 1, 0.14f), true);
                dot.type = Image.Type.Simple;
                Ui.Place(dot.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -84 - i * 30), new Vector2(24, 24));
                var check = new GameObject("Check", typeof(RectTransform)).AddComponent<Image>();
                check.transform.SetParent(dot.transform, false);
                check.sprite = Icons.Get("check"); check.color = Hud.Ink; check.raycastTarget = false;
                Ui.Place(check.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20, 20));
                var label = Ui.Label("Task", card.transform, "", 20, Color.white, true, TextAnchor.MiddleLeft);
                Ui.Place(label.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(58, -82 - i * 30), new Vector2(360, 28));
                taskRows.Add((dot, check, label));
            }
            perfLabel = Ui.Label("Perf", card.transform, "PERFORMANCE", 15, Hud.Muted, true, TextAnchor.MiddleLeft);
            var barBg = Ui.Panel("PerfBar", card.transform, new Color(1, 1, 1, 0.12f), false, 4f);
            perfFill = Ui.Panel("Fill", barBg.transform, Hud.Mint, false, 4f);
            perfFill.rectTransform.anchorMin = Vector2.zero; perfFill.rectTransform.anchorMax = Vector2.one;
            perfFill.rectTransform.pivot = new Vector2(0, 0.5f);
            perfFill.rectTransform.offsetMin = perfFill.rectTransform.offsetMax = Vector2.zero;
            perfBar = barBg.rectTransform;
            workCard.gameObject.SetActive(false);
        }

        RectTransform perfBar;

        void RefreshWorkCard()
        {
            if (workCard == null || !workCard.gameObject.activeSelf) return;
            workTitle.text = JobTitle + " at " + WorkName;
            workSub.text = "9 AM – 5 PM  ·  $" + PayRate + " an hour  ·  " + (Save.workMinutes / 60f).ToString("0.0") + " h so far";
            int n = Save.tasks.Count;
            for (int i = 0; i < taskRows.Count; i++)
            {
                var (dot, check, label) = taskRows[i];
                bool show = i < n;
                dot.gameObject.SetActive(show); label.gameObject.SetActive(show);
                if (!show) continue;
                var id = Save.tasks[i];
                bool done = Save.tasksDone.Contains(id);
                string type = id.TrimEnd('1', '2', '3');
                label.text = TaskNames.TryGetValue(type, out var nm) ? nm : RankTaskNames.TryGetValue(type, out var rn) ? rn : type;
                label.color = done ? Hud.Muted : Color.white;
                dot.color = done ? Hud.Mint : new Color(1, 1, 1, 0.14f);
                check.enabled = done;
            }
            float h = 94 + n * 30;
            Ui.Place(perfLabel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -h + 2), new Vector2(160, 22));
            Ui.Place(perfBar, new Vector2(0, 1), new Vector2(0, 1), new Vector2(168, -h + 6), new Vector2(240, 12));
            perfFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp(Save.perf / 100f, 0.05f, 1), 1);
            perfFill.color = Save.perf >= 80 ? Hud.Gold : Save.perf >= 45 ? Hud.Mint : Hud.Coral;
            workCard.sizeDelta = new Vector2(430, h + 30);
        }

        // ---------- Job board ----------

        public void OpenJobs()
        {
            Hud.OpenModal(Save.career == "" ? "Find a job" : "Your job", new Vector2(1300, 730), out var body);
            float y = 0;
            if (MyCareer != null)
            {
                var me = Hud.Card("Current", body, new Color(1, 1, 1, 0.08f));
                Ui.Place(me.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1232, 296));
                var title = Ui.Label("Title", me.transform, JobTitle + " at " + WorkName, 34, Color.white, true, TextAnchor.UpperLeft);
                Ui.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -22), new Vector2(800, 44));
                var sub = Ui.Label("Sub", me.transform, MyCareer.Name + "  ·  $" + PayRate + " an hour  ·  Monday to Friday, 9 AM to 5 PM  ·  " + MyCareer.Area, 21, Hud.Muted, false, TextAnchor.UpperLeft);
                Ui.Place(sub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -70), new Vector2(1000, 30));
                // The ladder: one dot per level.
                for (int i = 0; i < MyCareer.Titles.Length; i++)
                {
                    var d = Ui.Panel("Step", me.transform, i < Save.careerLevel ? Hud.Mint : i == Save.careerLevel ? Hud.Gold : new Color(1, 1, 1, 0.14f), true);
                    d.type = Image.Type.Simple;
                    Ui.Place(d.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28 + i * 44, -118), new Vector2(26, 26));
                }
                var next = Save.careerLevel < MyCareer.Titles.Length - 1 ? "Next: " + MyCareer.Titles[Save.careerLevel + 1] + " ($" + MyCareer.Pay[Save.careerLevel + 1] + "/hr). Keep performance above 80 for 2 workdays." : "You're the " + MyCareer.Titles[MyCareer.Titles.Length - 1] + "!";
                var nl = Ui.Label("Next", me.transform, next, 20, Color.white, false, TextAnchor.UpperLeft);
                Ui.Place(nl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(480, -116), new Vector2(740, 30));
                var pl = Ui.Label("Perf", me.transform, "PERFORMANCE  " + Mathf.RoundToInt(Save.perf) + "/100", 17, Hud.Muted, true, TextAnchor.UpperLeft);
                Ui.Place(pl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -164), new Vector2(300, 24));
                var bg = Ui.Panel("Bar", me.transform, new Color(1, 1, 1, 0.12f), false, 4f);
                Ui.Place(bg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -196), new Vector2(560, 14));
                var fill = Ui.Panel("Fill", bg.transform, Save.perf >= 80 ? Hud.Gold : Hud.Mint, false, 4f);
                fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp(Save.perf / 100f, 0.05f, 1), 1);
                fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
                string blocked = WorkBlocked(Save);
                bool canRide = blocked == null && !AtWork;
                var ride = Hud.Pill(me.transform, canRide ? (Tier == 3 ? "Get a ride to work  ·  free" : "Get a ride to work  ·  $12") : AtWork ? "You're at work" : blocked, canRide ? Hud.Mint : new Color(1, 1, 1, 0.12f), canRide ? Hud.Ink : Hud.Muted, 23, () => { if (canRide) RideToWork(); });
                Ui.Place((RectTransform)ride.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-28, 24), new Vector2(430, 70));
                var quit = Hud.Pill(me.transform, "Quit", new Color(1, 0.42f, 0.42f, 0.18f), Hud.Coral, 21, QuitJob);
                Ui.Place((RectTransform)quit.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-474, 24), new Vector2(120, 70));
                var perks = Perks(Tier);
                var pk = Ui.Label("Perks", me.transform, TierNames[Tier].ToUpper() + " PERKS" + (perks.Count == 0 ? "\nPerks start at " + MyCareer.Titles[Mathf.Min(2, MyCareer.Titles.Length - 1)] + ": free coffee, then bonuses at the top." : "\n" + string.Join("  ·  ", perks)), 17, Hud.Muted, false, TextAnchor.UpperLeft);
                pk.resizeTextForBestFit = true; pk.resizeTextMinSize = 13; pk.resizeTextMaxSize = 17;
                Ui.Place(pk.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -222), new Vector2(590, 64));
                y = -322;
                var other = Ui.Label("Other", body, "OTHER CAREERS", 17, Hud.Muted, true, TextAnchor.UpperLeft);
                Ui.Place(other.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y), new Vector2(400, 24));
                y -= 34;
            }
            int col = 0;
            foreach (var c in Careers.All)
            {
                if (MyCareer != null && c == MyCareer) continue;
                bool small = MyCareer != null;
                int shown = Careers.All.Length - (MyCareer != null ? 1 : 0);
                float w = (1232 - 16 * (shown - 1)) / (float)shown, h = small ? 220 : 470;
                var card = Hud.Card(c.Name, body, new Color(1, 1, 1, 0.07f));
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(col * (w + 16), y), new Vector2(w, h));
                var band = Ui.Panel("Band", card.transform, Shapes.Hex(c.Color), false, 1.6f);
                Ui.Place(band.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -14), new Vector2(w - 28, small ? 60 : 110));
                var ic = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
                ic.transform.SetParent(band.transform, false);
                ic.sprite = Icons.Get(c.Icon); ic.raycastTarget = false;
                Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (small ? 40 : 64));
                float ty = small ? -86 : -138;
                var name = Ui.Label("Name", card.transform, c.Name, 28, Color.white, true, TextAnchor.UpperLeft);
                Ui.Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, ty), new Vector2(w - 30, 36));
                var place = Ui.Label("Place", card.transform, c.Place, 17, Hud.Gold, true, TextAnchor.UpperLeft);
                Ui.Place(place.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, ty - 38), new Vector2(w - 30, 48));
                if (!small)
                {
                    var blurb = Ui.Label("Blurb", card.transform, c.Blurb + "\n\nStarts at $" + c.Pay[0] + " an hour.", 19, Hud.Muted, false, TextAnchor.UpperLeft);
                    Ui.Place(blurb.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, ty - 96), new Vector2(w - 32, 170));
                }
                var career = c;
                bool needsLicense = c.Id == "pharmacy" && !Save.license;
                bool can = c.Open && !needsLicense;
                var b = Hud.Pill(card.transform, needsLicense ? "Needs a license" : c.Id == "army" ? "Enlist" : c.Open ? (MyCareer != null ? "Switch" : "Apply") : "Coming soon", can ? Hud.Mint : new Color(1, 1, 1, 0.1f), can ? Hud.Ink : Hud.Muted, 22, () => { if (can) Hire(career); else if (needsLicense) Toast("Earn your pharmacist license at Maple Community College on Main Street."); });
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(w - 32, 62));
                col++;
            }
        }

        void Hire(Careers.Career c)
        {
            if (c.Id == "army") { Hud.CloseModal(); OpenEnlist(); return; }
            if (AtWork) LeaveOffice();
            Save.career = c.Id;
            Save.careerLevel = 0; Save.daysAtLevel = 0; Save.perf = 50;
            Save.hiredDay = Save.day;
            Save.taskDay = -1; Save.endedDay = -1;
            Hud.CloseModal();
            Sfx("jingle_skill", 0.7f);
            Burst(You.Head, Hud.Mint);
            Hud.OpenModal("You're hired!", new Vector2(900, 470), out var body);
            string when = Careers.IsWorkday(Save.day) && Save.minute < Careers.Start ? "today" : "on the next weekday";
            var text = Ui.Label("Text", body, "Welcome to " + c.Short + ", " + Save.name + ". You start as " + (("AEIOU".IndexOf(c.Titles[0][0]) >= 0) ? "an " : "a ") + c.Titles[0] + " at $" + c.Pay[0] + " an hour. " + c.BossFirst + " will show you around.\n\nBe at " + (c.Id == "business" ? "the tower on Downtown Avenue" : c.Short + " on Main Street") + " by 9 AM " + when + ". Drive there, or get a ride from the Jobs app on your phone.", 27, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 90);
            var ok = Hud.Pill(body, "Can't wait", Hud.Mint, Hud.Ink, 26, Hud.CloseModal);
            Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(260, 74));
        }

        void QuitJob()
        {
            Hud.CloseModal();
            if (AtWork) LeaveOffice();
            Save.career = "";
            Save.careerLevel = 0;
            Toast("You quit your job. The Jobs app has other openings.");
        }

        // ---------- Screenshot tour ----------

        IEnumerator WorkShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            Save.career = "";
            You.Place(TowerStand, 0);
            OpenJobs();
            yield return snap("27-jobs", 1.5f);
            Hire(Careers.All[0]);
            yield return snap("28-hired", 1.2f);
            Hud.CloseModal();
            Save.day = 1; Save.minute = 8 * 60 + 50;
            EnterOffice();
            yield return snap("29-office", 3f);
            var desk = Office.MyDesk;
            You.Enqueue(desk, desk.Get("Answer an email"));
            Rig.Focus = Office.O + new Vector3(9, 0, 7.5f); Rig.Distance = 9; Rig.Pitch = 42; Rig.Yaw = 200;
            yield return snap("30-at-desk", 6f);
            Decide(Careers.Emails[0], s => Finish("email", s));
            yield return snap("31-email-choice", 1.2f);
            Hud.CloseModal();
            You.ResetAll();
            Office.People["client"].gameObject.SetActive(true);
            You.Place(Office.Meeting.Stand, 0);
            You.Enqueue(Office.Meeting, Office.Meeting.Get("Meet with a client"));
            Rig.Focus = Office.O + new Vector3(20.5f, 0, 3.8f); Rig.Distance = 9; Rig.Pitch = 44; Rig.Yaw = 330;
            yield return snap("32-meeting", 6f);
            Rig.Focus = Office.Center; Rig.Distance = 21; Rig.Pitch = 50; Rig.Yaw = 0;
            yield return snap("33-work-card", 1f);
            You.ResetAll();
            Save.perf = 86; Save.daysAtLevel = 1; Save.workMinutes = 7.5f * 60;
            foreach (var t in Save.tasks) if (!Save.tasksDone.Contains(t)) Save.tasksDone.Add(t);
            EndWorkday(false);
            yield return snap("34-promoted", 2f);
            Hud.CloseModal();
        }
    }
}
