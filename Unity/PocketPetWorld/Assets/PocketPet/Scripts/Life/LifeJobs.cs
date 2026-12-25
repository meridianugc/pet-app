using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The four Main Street careers: Hearth Kitchen, Wrench & Co., Maple Clinic and Maple
    /// Police. Each has a door on Main Street, a room built away from town, stations with
    /// real tasks and choices, a boss who tracks your performance, and coworkers to chat with.
    public partial class Life
    {
        readonly Dictionary<string, Workplace> jobRooms = new Dictionary<string, Workplace>();

        /// The room for a job, built when it's first needed and taken down after you leave
        /// (LifeRoomStay.cs). Null for a job without a room of its own.
        Workplace JobRoom(string id)
        {
            if (jobRooms.TryGetValue(id, out var have) && have != null) return have;
            foreach (var c in Careers.All)
            {
                if (c.Id == "business" || c.Id != id) continue;
                var w = jobRooms[id] = Ready("job:" + id);
                Common(w, c);
                switch (id)
                {
                    case "army": ArmyActs(w); break;
                    case "chef": Kitchen(w); break;
                    case "mechanic": Garage(w); break;
                    case "medical": Clinic(w); break;
                    case "police": Precinct(w); break;
                    case "pharmacy": PharmacyJob(w); break;
                }
                RankDuties(w.Boss, w.Crew.Count > 0 ? w.Crew[0] : w.Boss);
                return w;
            }
            return null;
        }

        static Vector3 JobSpot(string id)
        {
            if (id == "army") return new Vector3(4000, 0, 200);
            int spot = 1;
            foreach (var c in Careers.All) { if (c.Id == id) break; if (c.Id != "business" && c.Id != "army") spot++; }
            return new Vector3(400, 0, 30 * spot);
        }
        int carried;   // the score of the dish or part you're carrying to its next stop

        static readonly Dictionary<string, (string[] core, string[] extra, (int level, string id)[] later)> Plans = new Dictionary<string, (string[], string[], (int, string)[])>
        {
            ["chef"] = (new[] { "order1", "order2", "prep1" }, new[] { "dish1", "taste1", "order3", "prep2" }, new[] { (3, "special1"), (4, "train1") }),
            ["mechanic"] = (new[] { "diag1", "oil1", "quote1" }, new[] { "parts1", "tires1", "diag2", "quote2" }, new[] { (3, "mentor1") }),
            ["medical"] = (new[] { "patient1", "patient2", "lab1" }, new[] { "chart1", "supply1", "lab2", "chart2" }, new[] { (2, "rounds1") }),
            ["police"] = (new[] { "call1", "file1", "visitor1" }, new[] { "patrol1", "fitness1", "call2", "file2" }, new[] { (3, "case1"), (5, "patrol2") }),
            ["pharmacy"] = (new[] { "fill1", "fill2", "script1" }, new[] { "counsel1", "stock1", "fill3", "script2" }, new[] { (2, "counsel2") }),
            ["army"] = (new[] { "formation1", "orders1", "train1" }, new[] { "pt1", "range1", "course1", "bunk1", "guard1" }, new[] { (4, "lead1") }),
        };

        void NewJobTasks()
        {
            var plan = Plans[Save.career];
            var list = new List<string>(plan.core);
            var extra = new List<string>(plan.extra);
            for (int i = 0; i < 2; i++) { int k = UnityEngine.Random.Range(0, extra.Count); list.Add(extra[k]); extra.RemoveAt(k); }
            foreach (var (level, id) in plan.later) if (Save.careerLevel >= level && !list.Contains(id)) list.Add(id);
            if (Save.career == "army" && DeployBlocked(Save) == null) list.Add("deploy1");
            Save.tasks = list;
            Save.tasksDone = new List<string>();
            Save.taskDay = Save.day;
        }

        int SkillLevel(Skill s) => Skills.Level(Save.skills[(int)s]);

        // ---------- Building blocks for tasks ----------

        Act Task(string name, string type, float minutes, Skill skill, Func<Careers.Choice> pick, Pose pose = Pose.Stand, string prop = null, string anim = "idle", string none = "Nothing waiting here")
            => new Act { Name = name, Minutes = minutes, Pose = pose, Prop = prop, Anim = anim, Trains = skill, Xp = 32, Blocked = s => Open(type) ? null : none, Ask = pick, OnDone = l => l.Finish(type, l.Asked) };

        Act Chore(string name, string type, float minutes, Skill skill, Func<int> score, Func<int, string> line, string anim = "pickup", string prop = null, string none = "All done here")
            => new Act { Name = name, Minutes = minutes, Anim = anim, Prop = prop, Trains = skill, Xp = 30, Blocked = s => Open(type) ? null : none, OnDone = l => { int sc = score(); l.Finish(type, sc, line(sc)); } };

        Act Review(string name, string type, float minutes, Skill skill, (string doc, string details, bool approve)[] list, Pose pose = Pose.Stand, string none = "Nothing to review")
            => new Act { Name = name, Minutes = minutes, Pose = pose, Trains = skill, Xp = 32, Blocked = s => Open(type) ? null : none, OnDone = l => l.ReviewDoc(list, type) };

        /// Two steps: do the first part here, then carry it to the next station to finish.
        Act Carry(string name, string type, float minutes, Skill skill, Func<Careers.Choice> pick, Thing next, string nextAct, string prop, string anim = "idle", string none = "Nothing waiting here")
            => new Act
            {
                Name = name, Minutes = minutes, Prop = prop, Anim = anim, Trains = skill, Xp = 32, Blocked = s => Open(type) ? null : none,
                Ask = pick,
                OnDone = l =>
                {
                    l.carried = pick == null ? (SkillLevel(skill) >= 2 ? 2 : 1) : l.Asked;
                    l.You.Enqueue(next, next.Get(nextAct), true);
                },
            };

        Act Handoff(string name, string type, float minutes, string prop, Func<int, string> line, string anim = "pickup")
            => new Act { Name = name, Minutes = minutes, Prop = prop, Anim = anim, Loop = false, Hidden = true, OnDone = l => l.Finish(type, l.carried, line(l.carried)) };

        void ReviewDoc((string doc, string details, bool approve)[] list, string type)
        {
            var (doc, details, approve) = list[UnityEngine.Random.Range(0, list.Length)];
            Decide(new Careers.Choice { Title = doc, Text = details, Options = new[] { ("Approve", approve ? 2 : -1), ("Send it back", approve ? -1 : 2) } }, score => Finish(type, score), false);
        }

        string Says(int score, string great, string ok, string bad) => (score >= 2 ? great : score >= 0 ? ok : bad);

        // ---------- Setting up ----------

        void SetUpJobs()
        {
            foreach (var c in Careers.All)
            {
                if (c.Id == "business") continue;
                var d = WorkDoor(c);
                if (c.Id == "army") RecruiterDoor(d);
            }
        }

        Thing WorkDoor(Careers.Career c)
        {
            bool north = c.DoorFace == 0;
            var door = new GameObject(c.Short + " door");
            door.transform.SetParent(Town.transform, false);
            door.transform.position = new Vector3(c.DoorX, 0, north ? -55.62f : -68.38f);
            door.transform.rotation = Quaternion.Euler(0, north ? 0 : 180, 0);
            var glass = Shapes.Mat(Color.Lerp(Shapes.Hex("#2B3A55"), Shapes.Hex(c.Color), 0.25f), 0.9f);
            var frame = Shapes.Mat(Shapes.Hex(c.Color), 0.5f);
            Shapes.Box(door.transform, new Vector3(-0.5f, 1.2f, 0), new Vector3(0.96f, 2.4f, 0.08f), glass, "Door");
            Shapes.Box(door.transform, new Vector3(0.5f, 1.2f, 0), new Vector3(0.96f, 2.4f, 0.08f), glass, "Door");
            Shapes.Box(door.transform, new Vector3(0, 2.46f, 0), new Vector3(2.2f, 0.14f, 0.14f), frame, "Frame");
            foreach (var x in new[] { -1.06f, 1.06f }) Shapes.Box(door.transform, new Vector3(x, 1.2f, 0), new Vector3(0.1f, 2.5f, 0.14f), frame, "Jamb");
            foreach (var x in new[] { -0.07f, 0.07f }) Shapes.Box(door.transform, new Vector3(x, 1.2f, -0.06f), new Vector3(0.04f, 0.45f, 0.04f), Shapes.Mat(Shapes.Hex("#C9CED8"), 0.9f), "Handle");
            Shapes.RoundedBox(door.transform, new Vector3(0, 0.01f, -0.6f), new Vector3(1.8f, 0.02f, 0.9f), Shapes.Mat(Shapes.Hex("#3A3F4C"), 0.1f), "Mat", false, 0.02f);
            var t = door.AddComponent<Thing>();
            t.Id = "door-" + c.Id; t.Title = c.Short;
            t.Stand = new Vector3(c.DoorX, 0, c.DoorZ); t.Face = c.DoorFace;
            var box = door.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.3f, -0.3f); box.size = new Vector3(2.4f, 2.7f, 1.2f);
            string id = c.Id;
            t.Add(new Act { Name = "Go to work", Minutes = 1, Blocked = s => WorkBlockedAt(id, s), OnDone = l => l.EnterOffice() });
            if (id != "army") t.Add(new Act { Name = "Go inside", Minutes = 0, Blocked = s => s.wanted > 0 ? "Lose the police first" : null, OnDone = l => l.VisitWork(id) });
            t.Add(new Act { Name = "Ask about jobs", Minutes = 0, Line = "Are you hiring?", OnDone = l => l.OpenJobs() });
            Town.Pins.Add((new Vector2(c.DoorX, north ? -50.5f : -73.5f), Shapes.Hex(c.Color), c.Id == "army" ? "Army Recruiting" : c.Short));
            return t;
        }

        /// What every workplace has: the boss, coworkers, staff corner and the way out.
        void Common(Workplace w, Careers.Career c)
        {
            w.Boss.Add(new Act { Name = "Ask how I'm doing", Minutes = 8, Main = Need.Social, Gain = 30, Line = "How am I doing?", Blocked = s => s.career != c.Id ? "You don't work here" : null, OnDone = l => l.BossFeedback() });
            if (c.Id != "army") w.Boss.Add(new Act { Name = "Ask about jobs", Minutes = 0, Line = "Are you hiring?", Blocked = s => s.career == c.Id ? "You already work here" : null, OnDone = l => l.OpenJobs() });
            foreach (var mate in w.Crew)
                mate.Add(new Act { Name = "Chat with " + mate.Title, Minutes = 20, Main = Need.Social, Gain = 100, Trains = Skill.Charisma, Xp = 20, Line = "Hey " + mate.Title + ", how's it going?" });
            w.Coffee.Add(new Act { Name = "Make coffee", Minutes = 10, Main = Need.Energy, Gain = 70, Also = new[] { (Need.Bladder, -15f) }, Prop = "mug" });
            w.Snacks.Add(new Act { Name = "Grab a snack", Minutes = 10, Main = Need.Hunger, Gain = 130, Prop = "apple" });
            w.Restroom.Add(new Act { Name = "Use the restroom", Minutes = 8, Main = Need.Bladder, Gain = 600 });
            w.Exit.Add(new Act { Name = "Leave work", Minutes = 1, OnDone = l => { if (l.visitJob != null) l.LeaveVisit(); else l.LeaveWork(); } });
        }

        void Kitchen(Workplace w)
        {
            var s = w.St;
            s["pass"].Add(Handoff("Send it out", "order", 3, "plate", sc => Says(sc, "Chef Lucia: \"Beautiful plate. Table's happy!\"", "Chef Lucia: \"It'll do. Faster next time.\"", "Chef Lucia: \"It came back. Let's fix that.\"")));
            s["stove"].Add(Carry("Cook an order", "order", 30, Skill.Cooking, () => Pick(Careers.Orders), s["pass"], "Send it out", "pan", "idle", "No tickets right now"));
            s["stove"].Add(Task("Taste and fix a dish", "taste", 15, Skill.Cooking, () => Pick(Careers.Tastings), prop: "pan", none: "Everything tastes great"));
            s["stove"].Add(new Act { Name = "Cook a staff meal", Minutes = 25, Main = Need.Hunger, Gain = 160, Trains = Skill.Cooking, Xp = 15, Prop = "pan" });
            s["prep"].Add(Task("Prep the ingredients", "prep", 30, Skill.Cooking, () => Pick(Careers.Preps), anim: "pickup", none: "Prep's all done"));
            s["sink"].Add(Chore("Wash the dishes", "dish", 30, Skill.Cooking, () => 1, _ => "A sparkling stack. Chef Lucia nods.", none: "The sink is empty"));
            s["desk"].Add(Task("Plan tomorrow's special", "special", 30, Skill.Creativity, () => Pick(Careers.Specials), Pose.Sit, none: "The menu is set"));
            var kai = w.Crew.Find(t => t.Id == "kai");
            kai.Add(Task("Train Kai", "train", 30, Skill.Charisma, () => Pick(Careers.Trainees), none: "Kai's doing fine"));
        }

        void Garage(Workplace w)
        {
            var s = w.St;
            s["lift"].Add(Task("Diagnose the car", "diag", 40, Skill.Mechanic, () => Pick(Careers.Diagnoses), anim: "pickup", none: "No cars waiting"));
            s["lift"].Add(Handoff("Fit the part", "parts", 30, "wrench", sc => Says(sc, "Gus: \"Torqued right. Nice work.\"", "Gus: \"Good. Double-check the bolts next time.\"", "Gus: \"That's on backwards.\"")));
            s["parts"].Add(Carry("Grab the new part", "parts", 6, Skill.Mechanic, null, s["lift"], "Fit the part", "wrench", "pickup", "No parts on order"));
            s["bay"].Add(Chore("Change the oil", "oil", 30, Skill.Mechanic, () => SkillLevel(Skill.Mechanic) >= 3 ? 2 : 1, sc => sc >= 2 ? "Clean and quick. Gus is impressed." : "Fresh oil, happy engine.", prop: "wrench", none: "No oil changes booked"));
            s["bay"].Add(Chore("Rotate the tires", "tires", 30, Skill.Mechanic, () => SkillLevel(Skill.Fitness) >= 2 ? 2 : 1, sc => sc >= 2 ? "Done in record time!" : "Tires rotated. Your arms are tired.", prop: "wrench", none: "Tires are all set"));
            s["counter"].Add(Task("Quote a customer", "quote", 20, Skill.Charisma, () => Pick(Careers.Quotes), none: "Nobody's waiting"));
            var rae = w.Crew.Find(t => t.Id == "rae");
            rae.Add(Task("Help Rae", "mentor", 25, Skill.Charisma, () => Pick(Careers.Mentors), none: "Rae's got it"));
        }

        void Clinic(Workplace w)
        {
            var s = w.St;
            s["exam"].Add(Task("Check a patient", "patient", 40, Skill.Charisma, () => Pick(Careers.Patients), none: "No patients waiting"));
            s["exam"].Add(Handoff("Stock the room", "supply", 10, "book", _ => "The exam room is stocked. Dr. Shah says thanks."));
            s["supply"].Add(Carry("Grab supplies", "supply", 6, Skill.Fitness, null, s["exam"], "Stock the room", "book", "pickup", "Shelves are full"));
            s["lab"].Add(Review("Review a lab result", "lab", 25, Skill.Business, Careers.Labs, none: "No results yet"));
            s["station"].Add(Task("Update a chart", "chart", 20, Skill.Business, () => Pick(Careers.Charts), Pose.Sit, none: "Charts are up to date"));
            s["ward"].Add(Task("Do rounds", "rounds", 30, Skill.Charisma, () => Pick(Careers.Rounds), none: "Everyone's resting"));
        }

        void Precinct(Workplace w)
        {
            var s = w.St;
            s["radio"].Add(Task("Answer a call", "call", 30, Skill.Charisma, () => Pick(Careers.Calls), Pose.Sit, none: "The radio is quiet"));
            s["mydesk"].Add(Review("File a report", "file", 25, Skill.Business, Careers.Reports, Pose.Sit, "No reports to file"));
            s["front"].Add(Task("Help a visitor", "visitor", 20, Skill.Charisma, () => Pick(Careers.Visitors), none: "Nobody at the desk"));
            s["cruiser"].Add(Task("Go on patrol", "patrol", 60, Skill.Driving, () => Pick(Careers.Patrols), none: "No patrol scheduled"));
            s["board"].Add(Task("Work the case board", "case", 40, Skill.Creativity, () => Pick(Careers.Cases), none: "No open cases"));
            s["gym"].Add(Chore("Train at the gym", "fitness", 30, Skill.Fitness, () => SkillLevel(Skill.Fitness) >= 3 ? 2 : 1, sc => sc >= 2 ? "Sergeant Diaz: \"Strong work, Officer.\"" : "Good sweat. Keep at it.", "punch", none: "You've trained today"));
            s["gym"].Add(new Act { Name = "Work out", Minutes = 30, Anim = "punch", Main = Need.Fun, Gain = 30, Trains = Skill.Fitness, Xp = 40, Also = new[] { (Need.Energy, -20f), (Need.Hygiene, -25f) } });
        }

        // ---------- Screenshot tour ----------

        IEnumerator JobShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.career = "";
            Save.day = 1; Save.minute = 9 * 60 + 30;
            OpenJobs();
            yield return snap("59-jobs-open", 1.2f);
            Hud.CloseModal();
            var tour = new[] { ("chef", "stove", "Cook an order"), ("mechanic", "lift", "Diagnose the car"), ("medical", "exam", "Check a patient"), ("police", "radio", "Answer a call") };
            int n = 60;
            foreach (var (id, station, act) in tour)
            {
                Hire(Careers.Find(id));
                Hud.CloseModal();
                Save.day = 1; Save.minute = 9 * 60 + 30; Save.endedDay = -1; Save.careerLevel = 3; Save.perf = 72;
                Save.taskDay = -1;
                EnterOffice();
                yield return snap(n++ + "-" + id + "-room", 3f);
                var w = JobRoom(id);
                var t = w.St[station];
                You.Enqueue(t, t.Get(act));
                Rig.Focus = t.Stand + Vector3.up * 0.6f; Rig.Distance = 8; Rig.Pitch = 34; Rig.Yaw = id == "mechanic" ? 300 : id == "medical" ? 60 : 20;
                yield return snap(n++ + "-" + id + "-task", 5f);
                You.ResetAll();
                LeaveOffice();
            }
            // The choice card on the line, and the doors on Main Street.
            Decide(Careers.Orders[0], _ => { });
            yield return snap(n++ + "-chef-choice", 1.2f);
            Hud.CloseModal();
            You.Place(new Vector3(83, 0, -60.5f), 0);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            Rig.Focus = new Vector3(83.5f, 1.5f, -57); Rig.Yaw = 0; Rig.Pitch = 22; Rig.Distance = 17;
            yield return snap(n++ + "-main-street-jobs", 2.5f);
            Save.career = "";
        }
    }
}
