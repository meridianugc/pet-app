using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// A work shift: a short mini-game that fills the screen. Each career has its own.
    /// When time runs out it hands the score back and shows the paycheck.
    public class ShiftGame : MonoBehaviour
    {
        Careers.Career career;
        Func<int, string> finish;
        Action closed;
        RectTransform panel, area, intro;
        Text timerText, scoreText, flashText;
        float timeLeft, flashUntil;
        int score;
        bool running, over;
        System.Random rng = new System.Random();

        public static ShiftGame Open(Transform parent, Careers.Career career, string title, Func<int, string> finish, Action closed)
        {
            var dim = Ui.Panel("Shift", parent, new Color(0.12f, 0.08f, 0.2f, 0.55f));
            Ui.Stretch(dim.rectTransform, -40, -40, -80, -80);
            var game = dim.gameObject.AddComponent<ShiftGame>();
            game.career = career;
            game.finish = finish;
            game.closed = closed;
            game.Build(title);
            return game;
        }

        static Color C(string hex) => Shapes.Hex(hex);

        void Build(string title)
        {
            var card = Ui.Panel("Card", transform, C("#FFF8EF"));
            Ui.Shadow(card, 0.25f, 10);
            panel = card.rectTransform;
            Ui.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(366, 600));
            // Landscape screens are short: shrink the card to fit the height.
            var parentRect = (RectTransform)transform.parent;
            float room = parentRect != null && parentRect.rect.height > 1 ? parentRect.rect.height - 12 : 370;
            if (room < 600) panel.localScale = Vector3.one * (room / 600f);

            var head = Ui.Label("Title", panel, career.Header ?? career.Name + " shift", 22, Ui.Ink, true, TextAnchor.MiddleLeft);
            Ui.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -12), new Vector2(240, 30));
            var sub = Ui.Label("Job", panel, title + " at the " + career.Place.ToLowerInvariant(), 13, Ui.InkSoft, false, TextAnchor.MiddleLeft);
            Ui.Place(sub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -40), new Vector2(260, 20));

            var timerChip = Ui.Panel("Timer", panel, C("#2E2440"));
            Ui.Place(timerChip.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -14), new Vector2(70, 30));
            timerText = Ui.Label("Text", timerChip.transform, "", 15, Color.white, true);
            Ui.Stretch(timerText.rectTransform);
            var scoreChip = Ui.Panel("Score", panel, C("#FFD45C"));
            Ui.Place(scoreChip.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -48), new Vector2(70, 26));
            scoreText = Ui.Label("Text", scoreChip.transform, "0", 14, Ui.Ink, true);
            Ui.Stretch(scoreText.rectTransform);

            var board = Ui.Panel("Board", panel, GameColor());
            area = board.rectTransform;
            Ui.Place(area, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(338, 500));

            flashText = Ui.Label("Flash", panel, "", 20, Ui.Ink, true);
            Ui.Place(flashText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(300, 30));
            flashText.transform.SetAsLastSibling();

            timeLeft = career.Game == "potions" ? 35 : 25;
            UpdateChips();

            var introCard = Ui.Panel("Intro", area, Color.white);
            intro = introCard.rectTransform;
            Ui.Place(intro, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(290, 220));
            var how = Ui.Label("How", intro, career.How, 17, Ui.Ink, true);
            Ui.Place(how.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(250, 110));
            var go = Ui.Button("Start", intro, "Start shift", Ui.Accent, Color.white, 16, Begin);
            Ui.Place((RectTransform)go.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(180, 48));
        }

        Color GameColor()
        {
            switch (career.Game)
            {
                case "orders": return C("#FCE3D2");
                case "rhythm": return C("#2C2350");
                case "potions": return C("#DDF1EF");
                case "cleanup": return C("#CFEBC0");
                default: return C("#E9E4F2");
            }
        }

        public void Begin()
        {
            if (running || over) return;
            Destroy(intro.gameObject);
            running = true;
            switch (career.Game)
            {
                case "orders": StartOrders(); break;
                case "rhythm": StartRhythm(); break;
                case "potions": StartPotions(); break;
                case "cleanup": break;
                default: StartDecisions(); break;
            }
        }

        void Update()
        {
            if (flashText.text.Length > 0 && Time.unscaledTime > flashUntil) flashText.text = "";
            if (!running) return;
            timeLeft -= Time.deltaTime;
            switch (career.Game)
            {
                case "rhythm": TickRhythm(); break;
                case "potions": TickPotions(); break;
                case "cleanup": TickCleanup(); break;
            }
            if (timeLeft <= 0) End();
            UpdateChips();
        }

        void UpdateChips()
        {
            timerText.text = Mathf.CeilToInt(Mathf.Max(0, timeLeft)) + "s";
            scoreText.text = score.ToString();
        }

        void Flash(string text, Color color)
        {
            flashText.text = text;
            flashText.color = color;
            flashUntil = Time.unscaledTime + 0.7f;
        }

        void Add(int points, string text = null)
        {
            score = Mathf.Max(0, score + points);
            if (text != null) Flash(text, points >= 0 ? C("#3FA35B") : C("#E0584F"));
            UpdateChips();
        }

        void End()
        {
            running = false;
            over = true;
            for (int i = area.childCount - 1; i >= 0; i--) Destroy(area.GetChild(i).gameObject);
            string summary = finish?.Invoke(score) ?? "";
            var done = Ui.Panel("Done", area, Color.white);
            Ui.Place(done.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 300));
            var big = Ui.Label("Score", done.transform, "Score " + score, 26, Ui.Ink, true);
            Ui.Place(big.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(260, 36));
            var text = Ui.Label("Summary", done.transform, summary, 15, Ui.Ink, false);
            Ui.Place(text.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(260, 150));
            var close = Ui.Button("Close", done.transform, "Head home", Ui.Accent, Color.white, 16, Close);
            Ui.Place((RectTransform)close.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(170, 46));
        }

        public void Close()
        {
            Destroy(gameObject);
            closed?.Invoke();
        }

        RectTransform Box(string name, Color color, Vector2 pos, Vector2 size, bool circle = false)
        {
            var img = Ui.Panel(name, area, color, circle);
            Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            return img.rectTransform;
        }

        Button Tap(string name, string label, Color color, Color ink, Vector2 pos, Vector2 size, Action onTap, int font = 14)
        {
            var b = Ui.Button(name, area, label, color, ink, font, onTap);
            Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            return b;
        }

        // ---------- Chef: build the order ----------

        static readonly string[] foods = { "Bread", "Egg", "Cheese", "Tomato", "Lettuce", "Bacon" };
        static readonly string[] foodColors = { "#E8B872", "#FFF3C4", "#FFD34D", "#F0604D", "#7ACB5A", "#D9776A" };
        readonly List<int> order = new List<int>();
        int orderStep;
        readonly List<Text> ticket = new List<Text>();

        void StartOrders()
        {
            var paper = Box("Ticket", Color.white, new Vector2(0, 150), new Vector2(280, 150));
            var hdr = Ui.Label("Head", paper, "ORDER UP", 14, Ui.InkSoft, true);
            Ui.Place(hdr.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(200, 22));
            for (int i = 0; i < 3; i++)
            {
                var line = Ui.Label("Line" + i, paper, "", 18, Ui.Ink, true);
                Ui.Place(line.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40 - i * 32), new Vector2(240, 28));
                ticket.Add(line);
            }
            Box("Plate", C("#FFFFFF"), new Vector2(0, 10), new Vector2(120, 60), true);
            for (int i = 0; i < foods.Length; i++)
            {
                int index = i;
                var pos = new Vector2(-105 + (i % 3) * 105, -110 - (i / 3) * 95);
                Tap(foods[i], foods[i], C(foodColors[i]), Ui.Ink, pos, new Vector2(94, 80), () => PickFood(index), 15);
            }
            NewOrder();
        }

        void NewOrder()
        {
            order.Clear();
            orderStep = 0;
            int count = 2 + Mathf.Min(score / 6, 1);   // orders get bigger once you warm up
            while (order.Count < 3) order.Add(rng.Next(foods.Length));
            if (count == 2) order[2] = -1;
            ShowTicket();
        }

        void ShowTicket()
        {
            for (int i = 0; i < 3; i++)
            {
                if (order[i] < 0) { ticket[i].text = ""; continue; }
                ticket[i].text = (i < orderStep ? "done  " : (i + 1) + ".  ") + foods[order[i]];
                ticket[i].color = i < orderStep ? C("#3FA35B") : Ui.Ink;
            }
        }

        void PickFood(int food)
        {
            if (!running) return;
            if (order[orderStep] == food)
            {
                orderStep++;
                if (orderStep >= 3 || order[orderStep] < 0) { Add(3, "Order up!"); NewOrder(); }
                else ShowTicket();
            }
            else Flash("Oops, not that one", C("#E0584F"));
        }

        // ---------- Musician: hit the notes ----------

        class Note { public RectTransform Rect; public int Lane; }
        readonly List<Note> notes = new List<Note>();
        float nextNote;
        const float LineY = -150, TopY = 240;
        static readonly string[] laneColors = { "#FF7FA6", "#FFD45C", "#6FD3FF" };

        void StartRhythm()
        {
            Box("Line", C("#FFFFFF"), new Vector2(0, LineY), new Vector2(320, 4));
            for (int i = 0; i < 3; i++)
            {
                int lane = i;
                Box("Lane" + i, new Color(1, 1, 1, 0.07f), new Vector2(-105 + i * 105, 40), new Vector2(90, 400));
                Tap("Pad" + i, "", C(laneColors[i]), Ui.Ink, new Vector2(-105 + i * 105, -210), new Vector2(90, 64), () => HitLane(lane));
            }
            nextNote = 0.6f;
        }

        void TickRhythm()
        {
            nextNote -= Time.deltaTime;
            if (nextNote <= 0)
            {
                nextNote = 0.45f + (float)rng.NextDouble() * 0.4f;
                int lane = rng.Next(3);
                var r = Box("Note", C(laneColors[lane]), new Vector2(-105 + lane * 105, TopY), new Vector2(60, 26));
                r.GetComponent<Image>().raycastTarget = false;
                notes.Add(new Note { Rect = r, Lane = lane });
            }
            float speed = 230 + score * 3;
            for (int i = notes.Count - 1; i >= 0; i--)
            {
                var n = notes[i];
                n.Rect.anchoredPosition += Vector2.down * speed * Time.deltaTime;
                if (n.Rect.anchoredPosition.y < LineY - 45) { Destroy(n.Rect.gameObject); notes.RemoveAt(i); }
            }
        }

        void HitLane(int lane)
        {
            if (!running) return;
            Note best = null;
            float bestGap = 999;
            foreach (var n in notes)
            {
                if (n.Lane != lane) continue;
                float gap = Mathf.Abs(n.Rect.anchoredPosition.y - LineY);
                if (gap < bestGap) { best = n; bestGap = gap; }
            }
            if (best != null && bestGap < 42)
            {
                Add(1, bestGap < 16 ? "Perfect!" : "Nice!");
                Destroy(best.Rect.gameObject);
                notes.Remove(best);
            }
            else Flash("Missed", C("#E0584F"));
        }

        // ---------- Scientist: repeat the flask order ----------

        static readonly string[] flaskColors = { "#FF6B8A", "#5CC8FF", "#FFD45C", "#8BE07A" };
        readonly List<Image> flasks = new List<Image>();
        readonly List<int> sequence = new List<int>();
        int seqInput, seqShow = -1;
        float seqClock;

        void StartPotions()
        {
            var hint = Ui.Label("Hint", area, "Watch, then repeat", 16, Ui.InkSoft, true);
            Ui.Place(hint.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(260, 24));
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                var pos = new Vector2(-75 + (i % 2) * 150, 60 - (i / 2) * 170);
                var b = Tap("Flask" + i, "", C(flaskColors[i]), Ui.Ink, pos, new Vector2(120, 140), () => PickFlask(index));
                var img = b.GetComponent<Image>();
                img.color = Color.Lerp(C(flaskColors[i]), Color.white, 0.55f);
                flasks.Add(img);
                var neck = Ui.Panel("Neck", b.transform, new Color(1, 1, 1, 0.7f));
                Ui.Place(neck.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(34, 30));
            }
            NewSequence(2);
        }

        void NewSequence(int length)
        {
            sequence.Clear();
            for (int i = 0; i < length; i++) sequence.Add(rng.Next(4));
            seqInput = 0;
            seqShow = 0;
            seqClock = 0.6f;
        }

        void Light(int index, bool on)
        {
            for (int i = 0; i < flasks.Count; i++)
                flasks[i].color = on && i == index ? C(flaskColors[i]) : Color.Lerp(C(flaskColors[i]), Color.white, 0.55f);
        }

        void TickPotions()
        {
            if (seqShow < 0) return;
            seqClock -= Time.deltaTime;
            if (seqClock > 0) return;
            int step = seqShow / 2;
            if (step >= sequence.Count) { Light(-1, false); seqShow = -1; return; }
            Light(sequence[step], seqShow % 2 == 0);
            seqClock = seqShow % 2 == 0 ? 0.45f : 0.15f;
            seqShow++;
        }

        void PickFlask(int index)
        {
            if (!running || seqShow >= 0) return;
            Light(index, true);
            if (sequence[seqInput] == index)
            {
                seqInput++;
                if (seqInput >= sequence.Count)
                {
                    Add(sequence.Count, "Discovery!");
                    NewSequence(Mathf.Min(sequence.Count + 1, 7));
                }
            }
            else
            {
                Flash("Fizzle! Watch again", C("#E0584F"));
                NewSequence(Mathf.Max(2, sequence.Count - 1));
            }
        }

        // ---------- Ranger: pick up litter, leave the flowers ----------

        class Litter { public RectTransform Rect; public float Until; public bool Flower; }
        readonly List<Litter> litter = new List<Litter>();
        float nextLitter;
        static readonly string[] trash = { "Can", "Bag", "Paper", "Bottle" };

        void TickCleanup()
        {
            nextLitter -= Time.deltaTime;
            if (nextLitter <= 0)
            {
                nextLitter = 0.45f + (float)rng.NextDouble() * 0.35f;
                bool flower = rng.NextDouble() < 0.25;
                var pos = new Vector2(rng.Next(-130, 131), rng.Next(-200, 201));
                var item = new Litter { Until = Time.time + 1.9f, Flower = flower };
                Button b = flower
                    ? Tap("Flower", "Flower", C("#FF9EC0"), Color.white, pos, new Vector2(66, 66), null, 12)
                    : Tap("Litter", trash[rng.Next(trash.Length)], C("#9C8F80"), Color.white, pos, new Vector2(70, 50), null, 13);
                if (flower) b.GetComponent<Image>().sprite = Ui.Circle;
                b.onClick.AddListener(() => PickLitter(item));
                item.Rect = (RectTransform)b.transform;
                litter.Add(item);
            }
            for (int i = litter.Count - 1; i >= 0; i--)
                if (Time.time > litter[i].Until) { Destroy(litter[i].Rect.gameObject); litter.RemoveAt(i); }
        }

        void PickLitter(Litter item)
        {
            if (!running || !litter.Contains(item)) return;
            if (item.Flower) Add(-2, "Leave the flowers!");
            else Add(1, "Clean!");
            Destroy(item.Rect.gameObject);
            litter.Remove(item);
        }

        // ---------- Boss: sort the memos ----------

        static readonly string[] memos =
        {
            "Printer is on fire", "Plan the team picnic", "Big client is waiting", "Order more coffee",
            "Sign the new deal", "Pick a new logo color", "The server is down", "Water the office plants",
            "Meeting starts now", "Write the yearly report", "A puppy is in the lobby", "Clean the break room",
            "Payday checks", "Brainstorm hat day", "Fix the leaky roof", "Update the calendar",
        };
        Text memoText;
        Image stamp;
        bool memoUrgent;

        void StartDecisions()
        {
            var paper = Box("Memo", Color.white, new Vector2(0, 80), new Vector2(280, 220));
            var hdr = Ui.Label("Head", paper, "MEMO", 14, Ui.InkSoft, true);
            Ui.Place(hdr.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(200, 20));
            memoText = Ui.Label("Text", paper, "", 20, Ui.Ink, true);
            Ui.Place(memoText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(240, 90));
            stamp = Ui.Panel("Stamp", paper, Color.red, true);
            Ui.Place(stamp.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-16, 14), new Vector2(48, 48));
            Tap("Now", "Do now", C("#E0584F"), Color.white, new Vector2(-78, -150), new Vector2(140, 72), () => Decide(true), 17);
            Tap("Later", "Later", C("#4B8BF4"), Color.white, new Vector2(78, -150), new Vector2(140, 72), () => Decide(false), 17);
            NextMemo();
        }

        void NextMemo()
        {
            memoUrgent = rng.NextDouble() < 0.5;
            memoText.text = memos[rng.Next(memos.Length)];
            stamp.color = memoUrgent ? C("#E0584F") : C("#4B8BF4");
        }

        void Decide(bool now)
        {
            if (!running) return;
            if (now == memoUrgent) Add(1, now ? "On it!" : "Filed!");
            else Add(-1, "Wrong pile");
            NextMemo();
        }
    }
}
