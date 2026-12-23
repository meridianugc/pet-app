using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// One piece of the police case against you, pinned to their evidence board.
    [Serializable]
    public class Evidence
    {
        public int kind, day;
        public string who = "";
        public float weight;
    }

    /// Dealer game, part 2: the law fights back. Some buyers are undercover cops (with tells you
    /// can learn to read), the police case is an evidence board you can see and fight piece by
    /// piece, and sometimes someone on your crew is talking. All in-game fiction.
    public partial class Life
    {
        // ---------- Undercover stings ----------

        bool buyerSting;
        int buyerTells;            // bit flags: 1 formal text, 2 earpiece, 4 too big an order, 8 cop shoes
        static readonly string[] TellNames = { "Texts like a police report", "Earpiece", "Wants way too much", "Brand-new boots, no scuffs" };

        float StingChance => Mathf.Clamp(0.03f + Save.probe / 500f + Save.heat / 700f + (Save.ratName != "" ? 0.06f : 0), 0.02f, 0.28f);

        /// Called from NewBuyer before the text goes out. Undercover cops show two tells; a real
        /// buyer sometimes shows one by accident, so one tell isn't proof (medium difficulty).
        void RollSting()
        {
            buyerSting = buyerClient < 0 && !Shooting && UnityEngine.Random.value < StingChance;
            buyerTells = 0;
            if (buyerSting)
            {
                int a = UnityEngine.Random.Range(0, 4), b = (a + UnityEngine.Random.Range(1, 4)) % 4;
                buyerTells = (1 << a) | (1 << b);
            }
            else if (UnityEngine.Random.value < 0.22f) buyerTells = 1 << UnityEngine.Random.Range(0, 4);
            if ((buyerTells & 4) != 0) buyerQty = Mathf.Min(Save.dealStock[buyerGood], UnityEngine.Random.Range(8, 13));
        }

        string BuyerText(string place)
        {
            string g = Goods[buyerGood].name.ToLower();
            if ((buyerTells & 1) != 0)
                return "\"Hello. I am looking to purchase " + buyerQty + " units of " + g + ". Please confirm the meeting location of " + place + ".\"";
            return "\"" + buyerQty + " " + g + "? Meet me at " + place + ".\"";
        }

        /// What you can see on them once they're standing there.
        void DressSting(Avatar who)
        {
            if (who == null) return;
            Transform head = null;
            var anim = who.GetComponentInChildren<Animator>();
            if (anim != null && anim.isHuman) head = anim.GetBoneTransform(HumanBodyBones.Head);
            if ((buyerTells & 2) != 0)
            {
                var ear = Shapes.Ball(head != null ? head : who.transform, Vector3.zero, 0.05f, Shapes.Mat(Shapes.Hex("#15171C"), 0.7f), "Earpiece");
                if (head != null) { ear.transform.localPosition = new Vector3(-0.085f, 0.02f, 0.0f); ear.transform.localScale = Vector3.one * 0.045f / Mathf.Max(0.01f, head.lossyScale.x); }
                else ear.transform.localPosition = new Vector3(-0.09f, 1.6f, 0);
                var cord = Shapes.Box(ear.transform, new Vector3(0, -1.6f, 0.1f), new Vector3(0.12f, 3f, 0.12f), Shapes.Mat(Shapes.Hex("#C9CDD4"), 0.2f), "Cord");
                cord.transform.localRotation = Quaternion.Euler(10, 0, 0);
            }
            if ((buyerTells & 8) != 0)
                foreach (var x in new[] { -0.11f, 0.11f })
                    Shapes.RoundedBox(who.transform, new Vector3(x, 0.06f, 0.03f), new Vector3(0.13f, 0.12f, 0.3f), Shapes.Mat(Shapes.Hex("#2A1C12"), 0.85f), "Shiny boot", false, 0.03f);
        }

        /// The "Size them up" act: a quick look tells you one thing about them.
        void SizeUp()
        {
            if (buyer == null) return;
            var seen = new List<string>();
            for (int i = 0; i < 4; i++) if ((buyerTells & (1 << i)) != 0) seen.Add(TellNames[i]);
            string line = seen.Count == 0 ? "They look like every other buyer: nervous, broke, in a hurry."
                : seen.Count == 1 ? "One thing's off: " + seen[0].ToLower() + ". Could be nothing."
                : "Two things are off: " + seen[0].ToLower() + ", and " + seen[1].ToLower() + ".";
            Hud.Say(line, seen.Count >= 2 ? Hud.Coral : Hud.Gold, 4);
        }

        /// Selling to a cop: they flash a badge and backup comes running.
        void StingBust()
        {
            Save.stings++;
            AddEvidence(0, buyerWho, 12);
            Save.heat = Mathf.Min(100, Save.heat + 15);
            if (buyer != null) NpcLine(buyer, "Maple Police! Hands where I can see them!");
            Hud.Say("It was a setup.", Hud.Coral, 3);
            ClearBuyer();
            Busted();
        }

        void StingDodged()
        {
            Save.stingsDodged++;
            Toast("An unmarked sedan pulls away from the curb. That was a cop. Good eye.");
        }

        // ---------- The case file ----------

        static readonly (string name, string icon, string fix, int cost)[] EvidenceKinds =
        {
            ("Undercover photos", "camera-with-flash", "Detective Moreno can lose them", 3000),
            ("Wiretap", "telephone-receiver", "Switch to burner phones", 1500),
            ("Cash trail", "money-with-wings", "Launder it and pay an accountant", 4000),
            ("Informant", "detective", "Find the rat on your crew", 0),
            ("Stash house camera", "video-camera", "Sweep the block for cameras", 2500),
            ("Buyer statement", "page-facing-up", "Have your lawyer bury it", 3500),
        };

        void AddEvidence(int kind, string who, float weight)
        {
            if (Save.evidence.Count >= 8) Save.evidence.RemoveAt(0);
            Save.evidence.Add(new Evidence { kind = kind, day = Save.day, who = who ?? "", weight = weight });
            Save.probe = Mathf.Min(100, Save.probe + weight);
            if (!Shooting) Notify("ev" + Save.day + kind, "Police scanner", "Maple Police added " + EvidenceKinds[kind].name.ToLower() + " to the case on you. Case " + Mathf.RoundToInt(Save.probe) + "/100.", "Case file", () => OpenMarket(3), 5);
        }

        string EvidenceBlock(int kind) => kind switch
        {
            0 => Save.cops < 1 ? "Needs Detective Moreno on your payroll" : null,
            3 => "Only catching the rat gets rid of this",
            5 => Save.lawyer ? null : "Needs a lawyer on retainer",
            _ => null,
        };

        void Shred(Evidence e)
        {
            var k = EvidenceKinds[e.kind];
            if (EvidenceBlock(e.kind) != null) { Sfx("ui_error_004", 0.4f); Toast(EvidenceBlock(e.kind), true); return; }
            if (Save.money + Save.dirty < k.cost) { Sfx("ui_error_004", 0.4f); Toast(ShortBy(Save, k.cost), true); return; }
            PayMixed(k.cost);
            Save.evidence.Remove(e);
            Save.probe = Mathf.Max(0, Save.probe - e.weight);
            if (e.kind == 1) { Save.burnerUntil = Save.day + 5; Save.evidence.RemoveAll(x => x.kind == 1); }
            if (e.kind == 2) { int clean = Mathf.Min(Save.dirty, 20000); Save.dirty -= clean; Save.money += Mathf.RoundToInt(clean * 0.85f); }
            Sfx("jingle_money", 0.5f);
            Toast(k.name + " is off the board. Case " + Mathf.RoundToInt(Save.probe) + "/100.");
            if (!Shooting) Save.Write();
            Hud.CloseModal(); OpenMarket(3);
        }

        /// Once a day: the case grows from what you leave lying around, and the rat does damage.
        void CaseNewDay()
        {
            if (!Save.dealOn || DealRank < 1) return;
            if (Save.dirty > 150000 && UnityEngine.Random.value < 0.3f && !Save.evidence.Exists(e => e.kind == 2)) AddEvidence(2, "", 8);
            if (Save.day > Save.burnerUntil && Save.dealSales > 40 && UnityEngine.Random.value < 0.18f) AddEvidence(1, "", 6);
            if (Save.stash && Save.heat > 50 && UnityEngine.Random.value < 0.2f && !Save.evidence.Exists(e => e.kind == 4)) AddEvidence(4, "", 7);
            if (Save.busts > 0 && UnityEngine.Random.value < 0.08f) AddEvidence(5, "", 6);
            RatNewDay();
        }

        // ---------- The rat ----------

        /// Everyone on your crew, runners and dealers.
        List<string> CrewNames()
        {
            var l = new List<string>();
            for (int i = 0; i < Save.runners; i++) l.Add(RunnerName(i));
            l.AddRange(Save.dealerNames);
            return l;
        }

        static readonly string[] Hangouts = { "the Route 9 motel", "Rosie's Diner", "the car wash", "the Flats laundromat", "the bus depot" };

        void RatNewDay()
        {
            var crew = CrewNames();
            if (Save.ratName != "" && !crew.Contains(Save.ratName)) { Save.ratName = ""; Save.ratClues.Clear(); }
            if (Save.ratName == "")
            {
                if (crew.Count >= 3 && Save.probe >= 25 && UnityEngine.Random.value < 0.12f)
                {
                    Save.ratName = crew[UnityEngine.Random.Range(0, crew.Count)];
                    Save.ratDay = Save.day; Save.ratClues.Clear();
                    if (!Shooting) Notify("ratstart" + Save.day, "Vic", "\"The cops knew things only your crew knows. Somebody's talking. Watch your people.\"", "Case file", () => OpenMarket(3), 7);
                }
                return;
            }
            Save.probe = Mathf.Min(100, Save.probe + 2);
            if ((Save.day - Save.ratDay) % 2 == 1) AddEvidence(3, Save.ratName, 5);
            NewRatClue(crew);
        }

        /// A clue clears someone or narrows it down. Clues never lie, so they add up to one name.
        void NewRatClue(List<string> crew)
        {
            var innocent = crew.FindAll(n => n != Save.ratName && !Save.ratClues.Exists(c => c.StartsWith(n + "|")));
            if (innocent.Count == 0) return;
            string who = innocent[UnityEngine.Random.Range(0, innocent.Count)];
            int kind = UnityEngine.Random.Range(0, 3);
            string text = kind switch
            {
                0 => who + " was with you at the drop the night the cops showed up. It can't be " + who + ".",
                1 => who + " got picked up last month and kept their mouth shut. " + who + " is solid.",
                _ => "Someone saw a crew member's car outside " + Hangouts[UnityEngine.Random.Range(0, Hangouts.Length)] + " with an unmarked cruiser. " + who + " was across town.",
            };
            Save.ratClues.Add(who + "|" + text);
            if (!Shooting) Notify("ratclue" + Save.day, "Street talk", text, "Case file", () => OpenMarket(3), 6);
        }

        void Accuse(string name)
        {
            if (name == Save.ratName)
            {
                Save.evidence.RemoveAll(e => e.kind == 3);
                Save.probe = Mathf.Max(0, Save.probe - 20);
                CutFromCrew(name);
                Save.ratName = ""; Save.ratClues.Clear(); Save.ratsCaught++;
                Sfx("jingle_skill", 0.6f);
                Hud.CloseModal();
                RatResult(name + " was the rat", "You found the wire taped under the seat of " + name + "'s car. They're gone, the informant statements are worthless now, and the case dropped 20 points.", "Good riddance", "check-mark-button");
            }
            else
            {
                CutFromCrew(name);
                Save.heat = Mathf.Min(100, Save.heat + 5);
                Sfx("ui_error_004", 0.5f);
                Hud.CloseModal();
                RatResult("Wrong person", name + " swore on everything and walked out for good. The cops still know too much. The rat is still on your crew.", "Keep looking", "detective");
            }
            if (!Shooting) Save.Write();
        }

        void RatResult(string title, string text, string ok, string icon)
        {
            Hud.OpenDial(title, new List<RadialDial.Item> { new RadialDial.Item { Label = ok, Icon = icon, Pick = () => OpenMarket(3) } }, new RadialDial.Options { Text = text, MustPick = true });
        }

        void CutFromCrew(string name)
        {
            if (Save.dealerNames.Remove(name)) return;
            if (!Save.burnedNames.Contains(name)) Save.burnedNames.Add(name);
            Save.runners = Mathf.Max(0, Save.runners - 1);
        }

        void AccuseDial()
        {
            var items = new List<RadialDial.Item>();
            foreach (var n in CrewNames())
            {
                string name = n;
                bool cleared = Save.ratClues.Exists(c => c.StartsWith(name + "|"));
                items.Add(new RadialDial.Item
                {
                    Label = name, Icon = cleared ? "check-mark-button" : "detective",
                    Sub = cleared ? "A clue clears them" : Save.dealerNames.Contains(name) ? "Dealer" : "Runner",
                    Pick = () => Accuse(name),
                });
            }
            Hud.OpenDial("Who's the rat?", items, new RadialDial.Options { Text = "Pick who to confront. Get it wrong and a loyal member walks out.", Confirm = true });
        }

        void CaseTab(RectTransform body)
        {
            // The case meter, like the bar on the wall at Maple PD.
            MiniBar(body, 0, 100, 640, "Case against you " + Mathf.RoundToInt(Save.probe) + "/100  ·  at 100 they raid the stash house" + (Save.lawyer ? " (lawyer on retainer)" : ""), Save.probe / 100f);
            // The cork board.
            var board = Ui.Panel("Board", body, Shapes.Hex("#8A6A45"), false, 2f);
            Ui.Place(board.rectTransform, TopLeft, TopLeft, new Vector2(0, -150), new Vector2(640, 380));
            const float cw = 148, ch = 176;
            var spots = new List<Vector2>();
            for (int i = 0; i < Save.evidence.Count && i < 8; i++)
            {
                var e = Save.evidence[i];
                var k = EvidenceKinds[e.kind];
                float x = 10 + i % 4 * (cw + 10), y = 12 + i / 4 * (ch + 12);
                var c = Ui.Panel("Card", board.transform, Shapes.Hex("#F4EFE6"), false, 1f);
                Ui.Place(c.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(cw, ch));
                c.rectTransform.localRotation = Quaternion.Euler(0, 0, (i * 37 % 7 - 3) * 0.9f);
                spots.Add(new Vector2(x + cw / 2, -y - 10));
                Hud.Art(c.transform, ActIcons.Art(k.icon) ?? ActIcons.Art("page-facing-up"), new Vector2(0, 30), 74);
                var t = Ui.Label("Name", c.transform, k.name, 16, Hud.Ink, true);
                Hud.Fit(t, 11);
                Ui.Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(cw - 10, 22));
                var s = Ui.Label("Who", c.transform, e.kind == 3 ? "\"one of your crew\"" : e.who != "" ? e.who : "Day " + e.day, 13, Hud.Coral, false);
                Hud.Fit(s, 10);
                Ui.Place(s.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(cw - 10, 20));
                var pin = Ui.Panel("Pin", c.transform, Shapes.Hex("#D63B3B"), true);
                pin.raycastTarget = false;
                Ui.Place(pin.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(16, 16));
                var ee = e;
                c.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_select_003", 0.5f); EvidenceDial(ee); });
            }
            // Red string between the pins.
            for (int i = 1; i < spots.Count; i++)
            {
                var a = spots[i - 1]; var b = spots[i];
                var str = Ui.Panel("String", board.transform, new Color(0.85f, 0.15f, 0.15f, 0.8f), false, 0f);
                str.raycastTarget = false;
                var mid = (a + b) / 2; float len = (b - a).magnitude;
                Ui.Place(str.rectTransform, TopLeft, TopLeft, Vector2.zero, new Vector2(len, 3));
                str.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                str.rectTransform.anchoredPosition = mid;
                str.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
                str.transform.SetAsFirstSibling();
            }
            if (Save.evidence.Count == 0)
            {
                var none = Ui.Label("Empty", board.transform, "Nothing pinned up yet.\nKeep it that way.", 24, Color.white, true);
                Ui.Stretch(none.rectTransform, 20, 20, 20, 20);
            }
            // The rat.
            float ry = 544;
            if (Save.ratName != "")
            {
                var crew = CrewNames();
                for (int i = 0; i < crew.Count && i < 6; i++)
                {
                    bool cleared = Save.ratClues.Exists(c => c.StartsWith(crew[i] + "|"));
                    NameFace(body, new Vector2(30 + i * 74, -ry - 30), 58, crew[i], crew[i].Length * 13 + crew[i][0], cleared ? "#2E8C5A" : "#7A3B5C");
                    var n = Ui.Label("Who", body, cleared ? "✓ " + crew[i] : crew[i], 13, cleared ? Hud.Mint : Color.white, true);
                    Hud.Fit(n, 10);
                    Ui.Place(n.rectTransform, TopLeft, TopLeft, new Vector2(i * 74, -ry - 62), new Vector2(70, 18));
                }
                var who = Hud.Pill(body, "Confront the rat", Hud.Coral, Color.white, 20, AccuseDial);
                Ui.Place((RectTransform)who.transform, TopLeft, TopLeft, new Vector2(456, -ry - 6), new Vector2(184, 60));
                string last = Save.ratClues.Count > 0 ? Save.ratClues[Save.ratClues.Count - 1].Split('|')[1] : "Someone on your crew is talking to the police. Clues come in each day.";
                PicLine(body, new Vector2(0, -ry - 92), 640, "detective", last, 15, Hud.Muted);
            }
            else PicLine(body, new Vector2(0, -ry - 10), 640, "detective", "Your crew is tight. Nobody's talking. " + (Save.stingsDodged > 0 ? "You've spotted " + Save.stingsDodged + " undercover cop" + (Save.stingsDodged == 1 ? "" : "s") + "." : "Some buyers are cops: size them up first."), 16, Hud.Muted);
        }

        void EvidenceDial(Evidence e)
        {
            var k = EvidenceKinds[e.kind];
            string block = EvidenceBlock(e.kind);
            var items = new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = k.fix, Icon = k.icon, Tag = k.cost > 0 ? "$" + k.cost.ToString("N0") : null, Sub = block ?? "Takes " + Mathf.RoundToInt(e.weight) + " points off the case", Enabled = block == null, Pick = () => Shred(e) },
            };
            if (e.kind == 3 && Save.ratName != "") items.Add(new RadialDial.Item { Label = "Confront the rat", Icon = "detective", Sub = "Pick who on your crew is talking", Pick = AccuseDial });
            Hud.OpenDial(k.name, items, new RadialDial.Options { Text = k.name + (e.who != "" && e.kind != 3 ? " (" + e.who + ")" : "") + ", pinned on day " + e.day + ". Worth " + Mathf.RoundToInt(e.weight) + " points to the case." });
        }

        // ---------- Screenshot tour ----------

        IEnumerator CaseShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            Save.day = 20; Save.minute = 22 * 60;
            Save.money = 40000; Save.dirty = 180000; Save.dealOn = true; Save.dealSales = 1200; Save.stash = true; Save.cops = 1; Save.lawyer = false;
            Save.turf = new[] { 1, 1, 1, 0, 1, 1 };
            Save.runners = 3; Save.dealerNames.Clear(); Save.dealerNames.Add("Nova"); Save.dealerNames.Add("Ramon");
            Save.dealStock = new[] { 30, 10, 40, 15, 40, 25, 60, 20, 5 };
            Save.probe = 64;
            Save.evidence.Clear();
            Save.evidence.Add(new Evidence { kind = 0, day = 17, who = "Corner of 3rd", weight = 12 });
            Save.evidence.Add(new Evidence { kind = 1, day = 18, weight = 6 });
            Save.evidence.Add(new Evidence { kind = 2, day = 18, weight = 8 });
            Save.evidence.Add(new Evidence { kind = 3, day = 19, who = "Lex", weight = 5 });
            Save.evidence.Add(new Evidence { kind = 4, day = 19, weight = 7 });
            Save.ratName = "Lex"; Save.ratDay = 17; Save.ratClues.Clear();
            Save.ratClues.Add("Tiny|Tiny was with you at the drop the night the cops showed up. It can't be Tiny.");
            Save.ratClues.Add("Nova|Nova got picked up last month and kept their mouth shut. Nova is solid.");
            OpenMarket(3);
            yield return snap("710-case-board", 2.5f);
            Hud.CloseModal();
            EvidenceDial(Save.evidence[1]);
            yield return snap("711-evidence-dial", 1.2f);
            Hud.CloseModal();
            AccuseDial();
            yield return snap("712-accuse-rat", 1.2f);
            Hud.CloseModal();
            // A sting buyer on the corner, with an earpiece and shiny boots.
            buyerClient = -1;
            NewBuyer();
            if (buyer != null)
            {
                buyerSting = true; buyerTells = 2 | 8;
                DressSting(buyer);
                You.Place(buyerThing.Stand + new Vector3(0.6f, 0, 0.4f), 270);
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = buyer.transform.position + Vector3.up * 1.2f; Rig.Yaw = 270; Rig.Pitch = 8; Rig.Distance = 4.5f; beacon.SetActive(false);
                yield return snap("713-sting-buyer", 2.5f);
                SizeUp();
                yield return snap("714-size-up", 1.0f);
                ClearBuyer();
            }
            Save.evidence.Clear(); Save.ratName = ""; Save.ratClues.Clear(); Save.probe = 0;
            Save.dealOn = false; Save.stash = false; Save.cops = 0; Save.runners = 0; Save.dealerNames.Clear(); Save.dealStock = new int[9]; Save.dirty = 0; Save.turf = new int[6];
        }
    }
}
