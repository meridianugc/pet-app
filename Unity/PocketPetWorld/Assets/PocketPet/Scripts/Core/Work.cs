using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// A role-play workday at the office or the lab. Mochi clocks in at the front
    /// desk, gets a clipboard of tasks, and walks around the building doing them:
    /// printing papers, reading and signing or sending them back, filing them,
    /// drafting and signing contracts with clients, answering the inbox, running the
    /// team meeting and making coffee; or fetching samples, checking them under the
    /// microscope, mixing formulas, writing up findings and applying for grants.
    /// Every decision is scored, and the day pays like a shift (with promotions).
    public class Work : MonoBehaviour
    {
        public static Work Instance;

        class Task
        {
            public string Id, Text;
            public bool Done;
            public int Max;       // best possible points, for scoring
        }

        class Option
        {
            public string Label, Reply;
            public int Points;
            public Option(string label, int points, string reply) { Label = label; Points = points; Reply = reply; }
        }

        Pet pet;
        GameHud hud;
        Func<Careers.Career, int, string> payday;

        Workplace place;
        Careers.Career job;
        readonly List<Task> tasks = new List<Task>();
        readonly List<string> carrying = new List<string>();
        int points, maxPoints;
        string client;
        int contractPay;
        readonly System.Random rng = new System.Random();

        RectTransform clipboard, card;
        GameObject prop, marker;
        string propShown = "";

        public bool Active => place != null;

        public static Work Build(Transform parent, Pet pet, GameHud hud, Func<Careers.Career, int, string> payday)
        {
            var go = new GameObject("Work");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<Work>();
            Instance = w;
            w.pet = pet; w.hud = hud; w.payday = payday;
            return w;
        }

        static PetAction Act(string label, string line, float seconds = 2.5f)
            => new PetAction { Label = label, Need = NeedKind.Social, Gain = 0.04f, Seconds = seconds, Pose = PetPose.Stand, Line = line, Xp = 3, MinStage = LifeStage.Teen };

        static readonly HashSet<string> Labels = new HashSet<string>
        {
            "Start the workday", "Clock out", "Print today's papers", "Sign the papers", "File the signed papers",
            "Draft a contract with a client", "Sign the contract", "Answer the inbox", "Lead the team meeting",
            "Make coffee for the team", "Hand out the coffee", "Take out today's samples", "Examine the samples",
            "Mix the formula", "Write up the findings", "Write a grant proposal", "Check the safety log",
        };

        // ---------- Actions at each station ----------

        /// Adds this moment's work actions to a station before its ring opens.
        public void Prepare(Interactable item)
        {
            var w = Workplace.Of(item);
            if (w == null) return;
            item.Actions.RemoveAll(a => Labels.Contains(a.Label));
            string station = w.StationId(item);
            var current = Careers.Current(pet.Progress);

            if (station == "front")
            {
                bool works = current != null && current.Place == w.Name;
                if (works) item.Actions.RemoveAll(Careers.IsShift);
                if (place == null && works)
                    item.Actions.Insert(0, Act("Start the workday", "Good morning, team!", 2f));
                if (place == w)
                {
                    if (tasks.TrueForAll(t => t.Done)) item.Actions.Insert(0, Act("Clock out", "What a day!", 2f));
                    if (Need("grant")) item.Actions.Insert(0, Act("Write a grant proposal", "Science needs funding!", 3f));
                }
                return;
            }
            if (place != w) return;

            void Add(string label, string line) => item.Actions.Insert(0, Act(label, line));
            switch (station)
            {
                case "printer": if (Need("papers") && !Has("papers") && !Has("signed")) Add("Print today's papers", "Brrr-brrr-brrr!"); break;
                case "desk":
                    if (Has("papers")) Add("Sign the papers", "Let me read these carefully.");
                    if (Has("contract")) Add("Sign the contract", "Time for my best signature.");
                    if (Need("inbox")) Add("Answer the inbox", "Let's see who wrote in.");
                    break;
                case "filing": if (Has("signed")) Add("File the signed papers", "A for apples, B for budget..."); break;
                case "meeting":
                    if (Need("contract") && !Has("contract")) Add("Draft a contract with a client", "Let's make a deal!");
                    if (Need("meeting")) Add("Lead the team meeting", "Okay team, gather round!");
                    if (Has("coffee")) Add("Hand out the coffee", "Coffee's here!");
                    break;
                case "coffee": if (Need("coffee") && !Has("coffee")) Add("Make coffee for the team", "Three coffees, coming up."); break;
                case "fridge":
                    if (Need("samples") && !Has("samples")) Add("Take out today's samples", "Brr, it's chilly in there.");
                    if (Need("safety")) Add("Check the safety log", "Safety first!");
                    break;
                case "microscope": if (Has("samples")) Add("Examine the samples", "Let's zoom in."); break;
                case "mixing": if (Need("formula")) Add("Mix the formula", "Goggles on!"); break;
                case "whiteboard": if (Need("findings")) Add("Write up the findings", "Time to explain it all."); break;
            }
        }

        bool Need(string id) => place != null && tasks.Exists(t => t.Id == id && !t.Done);
        bool Has(string thing) => carrying.Contains(thing);

        /// Handles a finished work action. Returns true if it was one.
        public bool Finish(Interactable item, PetAction action)
        {
            if (item == null || !Labels.Contains(action.Label)) return false;
            switch (action.Label)
            {
                case "Start the workday": StartDay(Workplace.Of(item)); break;
                case "Clock out": ClockOut(); break;
                case "Print today's papers":
                    Carry("papers");
                    Juice.Play("pop");
                    hud.ShowToast("Papers printed! Take them to the boss desk to read and sign.");
                    break;
                case "Sign the papers": SignPapers(); break;
                case "File the signed papers":
                    carrying.Remove("signed");
                    Done("papers", "All filed away. So tidy!");
                    break;
                case "Draft a contract with a client": DraftContract(); break;
                case "Sign the contract": SignContract(); break;
                case "Answer the inbox": Ask(item.Title, "Inbox", Pick(Emails), () => Done("inbox", null)); break;
                case "Lead the team meeting": Ask(item.Title, "Team meeting", Pick(Meetings), () => Done("meeting", null)); break;
                case "Make coffee for the team":
                    Carry("coffee");
                    Juice.Play("pop");
                    hud.ShowToast("Three hot coffees. Bring them to the meeting table.");
                    break;
                case "Hand out the coffee":
                    carrying.Remove("coffee");
                    points += 3;
                    Done("coffee", place.Coworkers.Count > 0 ? place.Coworkers[rng.Next(place.Coworkers.Count)].name + ": \"You're the best boss ever!\"" : "Everyone perked up!");
                    foreach (var c in place.Coworkers) c.body.Bounce();
                    break;
                case "Take out today's samples":
                    Carry("samples");
                    hud.ShowToast("Samples out! Bring them to the microscope.");
                    break;
                case "Examine the samples": ExamineSamples(); break;
                case "Mix the formula": MixFormula(2); break;
                case "Write up the findings": Ask(item.Title, "Findings", Pick(Findings), () => Done("findings", null)); break;
                case "Write a grant proposal": GrantProposal(); break;
                case "Check the safety log": Ask(item.Title, "Safety log", Pick(Safety), () => Done("safety", null)); break;
            }
            RefreshUi();
            return true;
        }

        public void Refresh() => RefreshUi();

        public void CloseCard() { if (card != null) { Destroy(card.gameObject); card = null; } RefreshUi(); }

        /// For the cloud screenshot run: start a day and open a job's card.
        public void Demo(Workplace w, string what)
        {
            if (card != null) { Destroy(card.gameObject); card = null; }
            if (place != w) { place = null; StartDay(w); }
            if (what == "papers") { Carry("papers"); SignPapers(); }
            if (what == "formula") MixFormula(2);
            RefreshUi();
        }

        // ---------- The day ----------

        void StartDay(Workplace w)
        {
            if (w == null || place != null) return;
            if (Careers.ShiftsLeftToday(pet.Progress) == 0) { hud.ShowToast(pet.Name + " worked hard today. Come back tomorrow!"); return; }
            job = Careers.Current(pet.Progress);
            place = w;
            tasks.Clear(); carrying.Clear(); points = 0; maxPoints = 0;
            var pool = new List<Task>();
            if (w == Workplace.Office)
            {
                tasks.Add(new Task { Id = "papers", Text = "Print, sign and file today's papers", Max = 9 });
                tasks.Add(new Task { Id = "contract", Text = "Make a deal with a client", Max = 13 });
                pool.Add(new Task { Id = "inbox", Text = "Answer the inbox", Max = 4 });
                pool.Add(new Task { Id = "meeting", Text = "Lead the team meeting", Max = 4 });
                pool.Add(new Task { Id = "coffee", Text = "Make coffee for the team", Max = 3 });
            }
            else
            {
                tasks.Add(new Task { Id = "samples", Text = "Check today's samples under the microscope", Max = 9 });
                tasks.Add(new Task { Id = "formula", Text = "Mix the formula", Max = 8 });
                pool.Add(new Task { Id = "findings", Text = "Write up the findings", Max = 4 });
                pool.Add(new Task { Id = "grant", Text = "Write a grant proposal", Max = 8 });
                pool.Add(new Task { Id = "safety", Text = "Check the safety log", Max = 4 });
            }
            while (pool.Count > 1) pool.RemoveAt(rng.Next(pool.Count));
            tasks.AddRange(pool);
            pool.Clear();
            foreach (var t in tasks) maxPoints += t.Max;
            if (!hud.Walking) hud.SetWalking(true);
            hud.ShowToast("Clocked in as " + Careers.Title(pet.Progress) + "! Your tasks are on the clipboard. Walk to the glowing spot and tap it.");
            Juice.Play("wish");
            RefreshUi();
        }

        void ClockOut()
        {
            if (place == null) return;
            int score = Mathf.RoundToInt(22f * points / Mathf.Max(1, maxPoints));
            var j = job ?? Careers.Current(pet.Progress);
            string text = j != null ? payday(j, score) : "";
            if (contractPay > 0) { pet.AddBricks(contractPay); text += "\n\nContract bonus: +" + contractPay + " bricks"; }
            string title = place.Name == "Office" ? "Workday done!" : "Lab day done!";
            place = null; job = null; contractPay = 0;
            tasks.Clear(); carrying.Clear();
            RefreshUi();
            Juice.Burst(pet.transform.position + Vector3.up, Shapes.Hex("#FFD45C"), 40);
            Juice.Play("fanfare");
            ShowCard(title, "Good calls: " + points + " of " + maxPoints + " points\n\n" + text, new List<Option> { new Option("Yay!", 0, null) }, null);
        }

        void Done(string id, string note)
        {
            var t = tasks.Find(x => x.Id == id);
            if (t == null || t.Done) return;
            t.Done = true;
            Juice.Burst(pet.transform.position + Vector3.up * 0.9f, Shapes.Hex("#7ED07A"), 24);
            Juice.Play("coin");
            pet.Body.Bounce();
            bool all = tasks.TrueForAll(x => x.Done);
            hud.ShowToast((note != null ? note + "  " : "") + (all ? "Every task done! Clock out at the front desk." : "Task done: " + t.Text.ToLowerInvariant() + "."));
            RefreshUi();
        }

        void Carry(string thing)
        {
            if (!carrying.Contains(thing)) carrying.Add(thing);
            RefreshUi();
        }

        // ---------- Office jobs ----------

        static readonly (string text, bool sign)[] Papers =
        {
            ("Order 200 sticky notes.\nBudget: 50 bricks. Cost: 30 bricks.", true),
            ("Order 900 rubber ducks for the bath line.\nThe budget only covers 200.", false),
            ("Otto's vacation: 3 days next week.\nMabel will cover for him.", true),
            ("Paint the whole office neon orange.\nTeam vote: 1 yes, 9 no.", false),
            ("Pay the electricity bill: 40 bricks.\nDue today.", true),
            ("Client contract, but the client never signed it.", false),
            ("A new chair for Mabel.\nHer old one squeaks and wobbles.", true),
            ("Buy a giant 300-brick trophy for ourselves.", false),
            ("Recycling pickup every Tuesday. Free.", true),
            ("A bill for 99 bricks of glitter we never ordered.", false),
        };

        void SignPapers()
        {
            var picks = new List<int>();
            while (picks.Count < 3) { int i = rng.Next(Papers.Length); if (!picks.Contains(i)) picks.Add(i); }
            int n = 0;
            void Next()
            {
                if (n >= picks.Count)
                {
                    carrying.Remove("papers");
                    Carry("signed");
                    hud.ShowToast("All read! Now file them in the filing cabinet.");
                    RefreshUi();
                    return;
                }
                var p = Papers[picks[n]];
                n++;
                var options = new List<Option>
                {
                    new Option("Sign it", p.sign ? 3 : 0, p.sign ? "Signed! That one was a good idea." : "Hmm, that one should have gone back..."),
                    new Option("Send it back", p.sign ? 0 : 3, p.sign ? "Oops, that one was fine. Now it's late." : "Good catch! Sent back to fix."),
                };
                ShowCard("Paper " + n + " of 3", p.text, options, picked =>
                {
                    if (picked.Label == "Sign it") Juice.Play("build"); else Juice.Play("pop");
                    Next();
                });
            }
            Next();
        }

        static readonly string[] Clients = { "Sunny Market", "Tumble Toys", "Bean & Bloom" };
        static readonly string[] ClientWants = { "500 flyers for their big sale", "a brand-new toy box design", "cozy chalkboard menu signs" };

        void DraftContract()
        {
            int c = rng.Next(Clients.Length);
            client = Clients[c];
            ShowCard("New client!", client + " wants " + ClientWants[c] + ".\n\nWhat price do we offer?", new List<Option>
            {
                new Option("A fair price", 5, "They smiled and nodded."),
                new Option("A really high price", 1, "They raised an eyebrow..."),
                new Option("Super cheap", 2, "They said yes fast, but the team will be underpaid."),
            }, price =>
            {
                ShowCard(client, "When can we deliver?", new List<Option>
                {
                    new Option("In two weeks", 4, "Plenty of time to do it right."),
                    new Option("Tomorrow!", 1, "The team gulped. That's a rush."),
                    new Option("In six months", 1, "The client looked worried."),
                }, when =>
                {
                    bool deal = price.Points + when.Points >= 5 || rng.Next(3) == 0;
                    contractPay = deal ? (price.Label == "A really high price" ? 60 : price.Label == "Super cheap" ? 20 : 40) : 0;
                    if (deal)
                    {
                        Carry("contract");
                        ShowCard("Deal!", client + " said yes! Take the contract to your desk and sign it.\n\nIt's worth +" + contractPay + " bricks when you clock out.",
                            new List<Option> { new Option("On it!", 0, null) }, null);
                    }
                    else
                    {
                        ShowCard("No deal", client + " said no thanks. Try drafting it again with better terms.",
                            new List<Option> { new Option("Okay", 0, null) }, null);
                    }
                });
            });
        }

        void SignContract()
        {
            ShowCard("Contract", "Brightside Co. and " + client + " agree to work together.\n\nSign here: ________", new List<Option>
            {
                new Option("Sign with a fancy swirl", 2, "Done! A beautiful signature."),
                new Option("Read it once more first", 2, "Everything checks out. Signed!"),
            }, _ =>
            {
                carrying.Remove("contract");
                Juice.Play("build");
                Done("contract", client + " is now a client!");
            });
        }

        static readonly (string text, Option[] options)[] Emails =
        {
            ("A customer writes: \"My order arrived squished!\"", new[] {
                new Option("Send a new one and say sorry", 4, "They loved it and ordered again!"),
                new Option("Blame the mail carrier", 1, "They were still a little grumpy."),
                new Option("Ignore it", 0, "Uh oh. They left a one-star review.") }),
            ("The team asks to work from the park on Friday.", new[] {
                new Option("Sure, if the work gets done", 4, "Work done, team happy. Smart!"),
                new Option("Yes, no rules!", 2, "Fun, but half the work got forgotten."),
                new Option("No way", 1, "The team is a little gloomy now.") }),
            ("A supplier offers cheaper paper, but it rips easily.", new[] {
                new Option("Ask for a sample first", 4, "The sample ripped. Good thing you checked!"),
                new Option("Switch right away", 1, "The printer jammed all day..."),
                new Option("Keep our good paper", 3, "Steady and reliable.") }),
            ("Mabel asks to lead a project for the first time.", new[] {
                new Option("Give her the chance", 4, "She nailed it!"),
                new Option("Pair her with Otto", 3, "They made a great team."),
                new Option("Not yet", 1, "She looks a bit disappointed.") }),
        };

        static readonly (string text, Option[] options)[] Meetings =
        {
            ("Otto and Mabel both want the desk by the window.", new[] {
                new Option("Take turns each week", 4, "Fair and square. Everyone's happy."),
                new Option("Whoever got here first", 2, "Otto grumbled a little."),
                new Option("Take it yourself", 0, "Hmm. Nobody liked that.") }),
            ("The big project is running late.", new[] {
                new Option("Ask the team what's in the way", 4, "Turns out the printer was broken. Fixed!"),
                new Option("Tell the client the truth and a new date", 3, "The client appreciated the honesty."),
                new Option("Everyone stays late all week", 1, "Done, but everyone is so tired.") }),
            ("What should the team party be?", new[] {
                new Option("Picnic in the park", 4, "Sunshine and sandwiches. Perfect!"),
                new Option("Pizza at the office", 3, "Cheesy and cozy."),
                new Option("No party, more work", 0, "Boo! The team was sad.") }),
        };

        // ---------- Lab jobs ----------

        static readonly (string text, bool healthy)[] Samples =
        {
            ("Leaf cells: bright green and plump.", true),
            ("Pond water with wiggly glowing dots!", false),
            ("Bread with fuzzy mold that grew overnight.", false),
            ("Clean water. Nothing moving at all.", true),
            ("Flower pollen: neat little yellow balls.", true),
            ("A mystery goo that changed color twice.", false),
            ("Healthy skin cells in tidy rows.", true),
        };

        void ExamineSamples()
        {
            var picks = new List<int>();
            while (picks.Count < 3) { int i = rng.Next(Samples.Length); if (!picks.Contains(i)) picks.Add(i); }
            int n = 0;
            void Next()
            {
                if (n >= picks.Count)
                {
                    carrying.Remove("samples");
                    Done("samples", "Results logged!");
                    return;
                }
                var s = Samples[picks[n]];
                n++;
                ShowCard("Sample " + n + " of 3", "Under the microscope:\n" + s.text, new List<Option>
                {
                    new Option("Looks healthy", s.healthy ? 3 : 0, s.healthy ? "Correct! All normal." : "Hmm, Dr. Fizz thinks that one needed a closer look."),
                    new Option("Needs a closer look", s.healthy ? 0 : 3, s.healthy ? "It was fine, but better safe than sorry." : "Great eye! Flagged for more tests."),
                }, _ => { Juice.Play("tap"); Next(); });
            }
            Next();
        }

        static readonly (string goal, string color, string answer)[] Formulas =
        {
            ("glowing GREEN", "#7ED07A", "Blue + Yellow"),
            ("royal PURPLE", "#9B6BFF", "Red + Blue"),
            ("sunset ORANGE", "#FF9A4D", "Red + Yellow"),
        };

        void MixFormula(int rounds)
        {
            int round = 0;
            void Next()
            {
                if (round >= rounds) { Done("formula", "Dr. Fizz: \"Brilliant mixing!\""); return; }
                var f = Formulas[rng.Next(Formulas.Length)];
                round++;
                var options = new List<Option>();
                foreach (var mix in new[] { "Blue + Yellow", "Red + Blue", "Red + Yellow" })
                    options.Add(new Option(mix, mix == f.answer ? 4 : 0, mix == f.answer ? "Fizz! It glows " + f.goal.ToLowerInvariant() + "!" : "Bloop. Wrong color. Dr. Fizz shows you the right mix: " + f.answer + "."));
                ShowCard("Formula " + round + " of " + rounds, "Make a " + f.goal + " formula.\nWhich two flasks go in?", options, picked =>
                {
                    if (picked.Points > 0)
                    {
                        Juice.Burst(pet.transform.position + pet.transform.forward * 0.8f + Vector3.up * 1.1f, Shapes.Hex(f.color), 30);
                        Juice.Play("wish");
                    }
                    Next();
                });
            }
            Next();
        }

        static readonly (string text, Option[] options)[] Findings =
        {
            ("Plants by the window grew twice as tall as plants in the closet.", new[] {
                new Option("Sunlight helps plants grow", 4, "Clear and correct. Great write-up!"),
                new Option("The window is magic", 0, "Dr. Fizz chuckles. Not quite!"),
                new Option("Closets make plants shy", 1, "A fun idea, but the evidence says sunlight.") }),
            ("Mice ran the maze faster while soft music played.", new[] {
                new Option("Music might help. Let's test more", 4, "That's real science: test it again!"),
                new Option("Music makes mice geniuses forever", 1, "That's a bit too big a claim."),
                new Option("Mice hate quiet", 1, "Hmm, we can't tell that yet.") }),
        };

        static readonly (string text, Option[] options)[] Safety =
        {
            ("The log says the sample fridge got warm last night.", new[] {
                new Option("Move the samples and call for repair", 4, "Samples saved. Fridge fixed by lunch."),
                new Option("Throw everything away", 2, "Safe, but we lost a week of work."),
                new Option("It's probably fine", 0, "Eek! Some samples spoiled.") }),
            ("Someone left a flask open on the mixing bench.", new[] {
                new Option("Cap it and remind the team kindly", 4, "Safe and friendly. Nice!"),
                new Option("Put up a big angry sign", 2, "It worked, but the team felt scolded."),
                new Option("Leave it", 0, "Whoa, it fizzed everywhere!") }),
        };

        void GrantProposal()
        {
            ShowCard("Grant proposal", "Which project should we ask money for?", new List<Option>
            {
                new Option("Cleaner pond water", 2, "The town would love that."),
                new Option("Glow-in-the-dark flowers", 2, "Ooh, sparkly!"),
                new Option("Self-warming mittens", 2, "Perfect for winter."),
            }, project =>
            {
                ShowCard("Grant proposal", "How much should we ask for?", new List<Option>
                {
                    new Option("Exactly what we need", 6, "Approved! The town loves a careful plan."),
                    new Option("Double, just in case", 1, "Denied. Too much!"),
                    new Option("Nothing at all", 1, "Hmm, we can't do the project for free."),
                }, ask =>
                {
                    if (ask.Points >= 6) { contractPay += 40; }
                    Done("grant", ask.Points >= 6 ? "Grant for " + project.Label.ToLowerInvariant() + " approved! +40 bricks at clock-out." : "Maybe next time.");
                });
            });
        }

        static (string text, Option[] options) Pick((string text, Option[] options)[] list) => list[UnityEngine.Random.Range(0, list.Length)];

        void Ask(string title, string header, (string text, Option[] options) q, Action after)
            => ShowCard(header, q.text, new List<Option>(q.options), _ => after());

        // ---------- Cards ----------

        void ShowCard(string title, string body, List<Option> options, Action<Option> picked)
        {
            if (card != null) Destroy(card.gameObject);
            var bg = Ui.Panel("Work card", hud.Safe, Ui.Card);
            Ui.Shadow(bg, 0.22f, 8);
            card = bg.rectTransform;
            if (clipboard != null) { Destroy(clipboard.gameObject); clipboard = null; }
            float room = hud.Safe.rect.height > 1 ? hud.Safe.rect.height - 16 : 360;
            float h = Mathf.Min(room, 150 + options.Count * 52);
            Ui.Place(card, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(366, h));
            var head = Ui.Panel("Head", card, place != null && place.Name == "Lab" ? Shapes.Hex("#3FA8A0") : Shapes.Hex("#6C63A8"));
            Ui.Place(head.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(366, 40));
            var t = Ui.Label("Title", head.transform, title, 16, Color.white, true, TextAnchor.MiddleLeft);
            Ui.Place(t.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(330, 34));
            var text = Ui.Label("Body", card, body, 14, Ui.Ink, false, TextAnchor.UpperLeft);
            Ui.Place(text.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(330, h - 60 - options.Count * 52));
            for (int i = 0; i < options.Count; i++)
            {
                var o = options[i];
                var b = Ui.Button(o.Label, card, o.Label, i == 0 ? Shapes.Hex("#F1EEFF") : Color.white, Ui.Ink, 14, () =>
                {
                    points += o.Points;
                    var mine = card;
                    card = null;
                    Destroy(mine.gameObject);
                    if (!string.IsNullOrEmpty(o.Reply)) hud.ShowToast(o.Reply + (o.Points >= 3 ? "  +" + o.Points : ""));
                    picked?.Invoke(o);
                    RefreshUi();
                });
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10 + (options.Count - 1 - i) * 52), new Vector2(336, 44));
            }
        }

        // ---------- Clipboard, guide light and things to carry ----------

        (string station, string hint) NextStep()
        {
            if (place == null) return (null, null);
            foreach (var t in tasks)
            {
                if (t.Done) continue;
                switch (t.Id)
                {
                    case "papers": return Has("signed") ? ("filing", "File the papers in the cabinet") : Has("papers") ? ("desk", "Read and sign the papers at your desk") : ("printer", "Print today's papers");
                    case "contract": return Has("contract") ? ("desk", "Sign the contract at your desk") : ("meeting", "Draft a contract at the meeting table");
                    case "inbox": return ("desk", "Answer the inbox at your desk");
                    case "meeting": return ("meeting", "Lead the meeting at the table");
                    case "coffee": return Has("coffee") ? ("meeting", "Hand out the coffee") : ("coffee", "Make coffee");
                    case "samples": return Has("samples") ? ("microscope", "Examine the samples") : ("fridge", "Get samples from the fridge");
                    case "formula": return ("mixing", "Mix the formula at the bench");
                    case "findings": return ("whiteboard", "Write up findings on the whiteboard");
                    case "grant": return ("front", "Write a grant proposal at the front desk");
                    case "safety": return ("fridge", "Check the safety log by the fridge");
                }
            }
            return ("front", "Clock out at the front desk");
        }

        void RefreshUi()
        {
            if (clipboard != null) { Destroy(clipboard.gameObject); clipboard = null; }
            if (place != null && card == null && !(Townsfolk.Instance != null && Townsfolk.Instance.CardOpen))
            {
                var bg = Ui.Panel("Clipboard", hud.Safe, new Color(1f, 0.99f, 0.95f, 0.96f));
                Ui.Shadow(bg, 0.18f, 6);
                clipboard = bg.rectTransform;
                float h = 54 + tasks.Count * 22 + 24;
                Ui.Place(clipboard, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-40, -56), new Vector2(330, h));
                var clip = Ui.Panel("Clip", clipboard, Shapes.Hex("#8E96A6"));
                Ui.Place(clip.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 12));
                var title = Ui.Label("Title", clipboard, (place.Name == "Office" ? "Today at Brightside Co." : "Today at Spark Lab") + "  ·  " + Careers.Title(pet.Progress), 13, Ui.Ink, true, TextAnchor.MiddleLeft);
                Ui.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -10), new Vector2(310, 22));
                for (int i = 0; i < tasks.Count; i++)
                {
                    var t = tasks[i];
                    var dot = Ui.Panel("Dot", clipboard, t.Done ? Shapes.Hex("#5FAE5A") : Shapes.Hex("#D4D0DE"), true);
                    Ui.Place(dot.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -38 - i * 22), new Vector2(12, 12));
                    var line = Ui.Label("Task", clipboard, t.Text, 12, t.Done ? Ui.InkSoft : Ui.Ink, false, TextAnchor.MiddleLeft);
                    Ui.Place(line.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -33 - i * 22), new Vector2(285, 20));
                }
                var next = NextStep();
                var hint = Ui.Label("Next", clipboard, "Next: " + next.hint, 12, Shapes.Hex("#6C63A8"), true, TextAnchor.MiddleLeft);
                Ui.Place(hint.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -36 - tasks.Count * 22), new Vector2(310, 20));
            }
            ShowProp();
        }

        void ShowProp()
        {
            string want = carrying.Count > 0 ? carrying[carrying.Count - 1] : "";
            if (want == propShown) return;
            propShown = want;
            if (prop != null) Destroy(prop);
            prop = null;
            if (want == "") return;
            var root = new GameObject("Work prop").transform;
            root.SetParent(pet.Body.transform, false);
            float s = pet.Body.Height / 0.8f;
            root.localPosition = new Vector3(0, 0.32f * s, 0.34f * s);
            root.localScale = Vector3.one * s;
            var paper = Shapes.Mat(Color.white, 0.2f);
            switch (want)
            {
                case "papers":
                case "signed":
                    for (int i = 0; i < 4; i++)
                        Shapes.RoundedBox(root, new Vector3(0.005f * i, 0.012f * i, 0), new Vector3(0.22f, 0.01f, 0.28f), paper, "Sheet", false, 0.003f);
                    if (want == "signed") Shapes.RoundedBox(root, new Vector3(0.05f, 0.05f, -0.06f), new Vector3(0.07f, 0.004f, 0.05f), Shapes.Mat(Shapes.Hex("#E74C3C"), 0.3f), "Stamp", false, 0.002f);
                    break;
                case "contract":
                    Shapes.RoundedBox(root, Vector3.zero, new Vector3(0.24f, 0.025f, 0.3f), Shapes.Mat(Shapes.Hex("#3D6FD8"), 0.4f), "Folder", false, 0.006f);
                    Shapes.RoundedBox(root, new Vector3(0, 0.016f, 0.02f), new Vector3(0.2f, 0.006f, 0.24f), paper, "Page", false, 0.002f);
                    break;
                case "coffee":
                    Shapes.RoundedBox(root, Vector3.zero, new Vector3(0.3f, 0.02f, 0.2f), Shapes.Mat(Shapes.Hex("#8A6142"), 0.3f), "Tray", false, 0.005f);
                    for (int i = 0; i < 3; i++)
                        Shapes.Cylinder(root, new Vector3(-0.09f + i * 0.09f, 0.05f, 0), new Vector3(0.035f, 0.04f, 0.035f), Shapes.Mat(Shapes.Hex(i == 1 ? "#FFFFFF" : "#F2E6D8"), 0.3f), "Cup");
                    break;
                case "samples":
                    Shapes.RoundedBox(root, Vector3.zero, new Vector3(0.28f, 0.03f, 0.16f), Shapes.Mat(Shapes.Hex("#3FA8A0"), 0.4f), "Rack", false, 0.006f);
                    for (int i = 0; i < 4; i++)
                        Shapes.Cylinder(root, new Vector3(-0.1f + i * 0.066f, 0.07f, 0), new Vector3(0.02f, 0.06f, 0.02f), Shapes.Glow(Color.HSVToRGB(i * 0.22f, 0.5f, 1f)), "Vial");
                    break;
            }
            prop = root.gameObject;
        }

        void Update()
        {
            // A soft glowing marker bobs over the next station.
            var next = NextStep();
            Interactable target = null;
            if (place != null && next.station != null)
                target = next.station == "front" ? place.FrontDesk : place.Stations.TryGetValue(next.station, out var st) ? st : null;
            if (target == null || card != null)
            {
                if (marker != null) marker.SetActive(false);
                return;
            }
            if (marker == null)
            {
                marker = Shapes.Ball(null, Vector3.zero, 0.22f, Shapes.Glow(Shapes.Hex("#FFD45C")), "Work marker");
                foreach (var c in marker.GetComponentsInChildren<Collider>()) Destroy(c);
            }
            marker.SetActive(true);
            marker.transform.position = target.transform.position + Vector3.up * (1.9f + Mathf.Sin(Time.time * 3f) * 0.12f);
            float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.1f;
            marker.transform.localScale = Vector3.one * 0.22f * pulse;
            ShowProp();
        }
    }
}
