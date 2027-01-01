using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The Golden Ace. Slots with three picture reels and a lever; blackjack with real cards on
    /// the felt (hit, stand, double); roulette on a dial of bets, then the wheel spins in the room;
    /// a poker game to watch or sit in on; the cashier's cage that turns dirty cash into chips and
    /// chips into clean money (for a cut, and some heat); and once it's yours, high-roller nights
    /// in the back room, where the house usually wins.
    public partial class Life
    {
        bool OwnCasino => E.Get("casino") != null;
        Workplace casinoRoom;

        void DressCasinoRoom(Workplace r, BizDef d)
        {
            if (d.Id != "casino") return;
            casinoRoom = r;
            if (r.St.TryGetValue("slots", out var slots)) slots.Add(new Act { Name = "Play the slots", Minutes = 0, Line = "Feeling lucky.", OnDone = l => l.OpenSlots() });
            if (r.St.TryGetValue("blackjack", out var bj)) bj.Add(new Act { Name = "Play blackjack", Minutes = 0, Line = "Deal me in.", OnDone = l => l.OpenBlackjack(false) });
            if (r.St.TryGetValue("roulette", out var rou)) rou.Add(new Act { Name = "Play roulette", Minutes = 0, Line = "Place your bets.", Blocked = s => rouletteSpinning ? "The wheel's spinning" : null, OnDone = l => l.RouletteDial() });
            if (r.St.TryGetValue("poker", out var poker))
            {
                poker.Add(new Act { Name = "Watch the big game", Minutes = 30, Main = Need.Fun, Gain = 60, Line = "He's bluffing. Definitely bluffing." });
                poker.Add(new Act { Name = "Sit in · $2,000 buy-in", Minutes = 0, Line = "Room for one more?", Blocked = s => !CanBuy(s, 2000) ? ShortBy(s, 2000) : null, OnDone = l => l.StartCoroutine(l.PokerHand()) });
            }
            if (r.St.TryGetValue("bar", out var bar))
            {
                bar.Add(new Act { Name = "Order a martini · $16", Minutes = 15, Cost = 16, Main = Need.Fun, Gain = 40, Also = new[] { (Need.Social, 20f) }, Prop = "mug", Line = "Shaken.", OnDone = l => l.Sip(1) });
                bar.Add(new Act { Name = "Steak at the bar · $48", Minutes = 40, Cost = 48, Main = Need.Hunger, Gain = 200, Prop = "plate", Line = "Medium rare." });
            }
            if (r.St.TryGetValue("cashier", out var cage)) cage.Add(new Act { Name = "Wash dirty cash at the cage", Minutes = 0, Line = "Chips, please. Lots of them.", Blocked = s => s.dirty < 5000 ? "You need at least $5,000 in dirty cash" : null, OnDone = l => l.WashDial() });
            if (r.St.TryGetValue("vip", out var vip))
            {
                vip.Add(new Act { Name = "Play high-limit blackjack", Minutes = 0, Line = "Thousand-dollar hands.", Blocked = s => !CanBuy(s, 25000) ? "High limit needs $25,000 on you" : null, OnDone = l => l.OpenBlackjack(true) });
                vip.Add(new Act { Name = "Host a high roller", Minutes = 0, Blocked = s => !OwnCasino ? "Only the owner hosts the whales" : s.whaleDay == s.day ? "One whale a day. Tomorrow" : null, OnDone = l => l.WhaleDial() });
            }
        }

        void Won(int amount, string why) { Save.casinoWon += amount; Earn(amount, why); }
        void Lost(int amount, string why) { Save.casinoLost += amount; Spend(amount, why); }

        // ---------- Slots ----------

        static readonly (string icon, int pay, int weight)[] SlotSyms =
        {
            ("lemon", 3, 30), ("grapes", 5, 22), ("watermelon", 8, 16), ("bell", 12, 12), ("star", 20, 8), ("gem-stone", 50, 4), ("crown", 150, 2),
        };
        static readonly int[] SlotBets = { 5, 25, 100, 500 };
        int slotBet = 25;
        bool slotSpinning;
        Image[] slotReels;
        Text slotNote;

        int SlotRoll()
        {
            int sum = 0; foreach (var s in SlotSyms) sum += s.weight;
            int r = UnityEngine.Random.Range(0, sum);
            for (int i = 0; i < SlotSyms.Length; i++) { if (r < SlotSyms[i].weight) return i; r -= SlotSyms[i].weight; }
            return 0;
        }

        void OpenSlots()
        {
            Hud.OpenModal("Lucky Crown slots", new Vector2(1000, 660), out var body);
            slotReels = new Image[3];
            var frame = Hud.Card("Machine", body, Shapes.Hex("#2A1E1A"));
            Ui.Place(frame.rectTransform, TopLeft, TopLeft, new Vector2(20, 0), new Vector2(940, 300));
            for (int i = 0; i < 3; i++)
            {
                var reel = Hud.Card("Reel", frame.transform, new Color(0.97f, 0.95f, 0.9f));
                Ui.Place(reel.rectTransform, TopLeft, TopLeft, new Vector2(30 + i * 300, -20), new Vector2(280, 260));
                slotReels[i] = Hud.Art(reel.transform, ActIcons.Art(SlotSyms[(i * 3) % SlotSyms.Length].icon), Vector2.zero, 200);
            }
            // What pays: three of a kind, shown as the picture and its multiplier.
            for (int i = 0; i < SlotSyms.Length; i++)
            {
                var chip = Hud.Card("Pays", body, new Color(1, 1, 1, 0.08f));
                Ui.Place(chip.rectTransform, TopLeft, TopLeft, new Vector2(20 + i * 136, -316), new Vector2(128, 96));
                Hud.Art(chip.transform, ActIcons.Art(SlotSyms[i].icon), new Vector2(0, 12), 52);
                var t = Ui.Label("X", chip.transform, "x" + SlotSyms[i].pay, 20, i == SlotSyms.Length - 1 ? Hud.Gold : Color.white, true, TextAnchor.MiddleCenter);
                Ui.Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(120, 28));
            }
            for (int i = 0; i < SlotBets.Length; i++)
            {
                int bet = SlotBets[i];
                var b = Hud.Pill(body, "$" + bet, slotBet == bet ? Hud.Gold : new Color(1, 1, 1, 0.12f), slotBet == bet ? Color.black : Color.white, 24, () => { slotBet = bet; Hud.CloseModal(); OpenSlots(); });
                Ui.Place((RectTransform)b.transform, TopLeft, TopLeft, new Vector2(20 + i * 130, -430), new Vector2(118, 70));
            }
            var spin = Hud.Pill(body, "PULL", Shapes.Hex("#B3261E"), Color.white, 30, () => { if (!slotSpinning) StartCoroutine(SpinSlots()); });
            Ui.Place((RectTransform)spin.transform, TopLeft, TopLeft, new Vector2(560, -420), new Vector2(400, 90));
            slotNote = Ui.Label("Note", body, "Three of a kind pays. Two crowns or two gems pay double your bet.", 20, Hud.Muted, false, TextAnchor.MiddleLeft);
            Ui.Place(slotNote.rectTransform, TopLeft, TopLeft, new Vector2(20, -520), new Vector2(940, 60));
        }

        IEnumerator SpinSlots()
        {
            if (!CanBuy(Save, slotBet)) { Toast(ShortBy(Save, slotBet), true); yield break; }
            slotSpinning = true;
            Lost(slotBet, "Slots");
            Save.casinoHands++;
            Sfx("ui_select_003", 0.6f);
            var result = new[] { SlotRoll(), SlotRoll(), SlotRoll() };
            if (OnlyShots == "casino") result = new[] { 6, 6, 6 };
            float t = 0;
            for (int stop = 0; stop < 3; stop++)
            {
                float until = 0.6f + stop * 0.45f;
                while (t < until) { t += Time.unscaledDeltaTime; for (int i = stop; i < 3; i++) if (slotReels != null && slotReels[i] != null) slotReels[i].sprite = ActIcons.Art(SlotSyms[UnityEngine.Random.Range(0, SlotSyms.Length)].icon); yield return new WaitForSecondsRealtime(0.06f); t += 0.06f; }
                if (slotReels != null && slotReels[stop] != null) slotReels[stop].sprite = ActIcons.Art(SlotSyms[result[stop]].icon);
                Sfx("impactSoft_medium_000", 0.4f);
            }
            int win = 0;
            if (result[0] == result[1] && result[1] == result[2]) win = slotBet * SlotSyms[result[0]].pay;
            else
            {
                int crowns = 0, gems = 0; foreach (var r in result) { if (r == 6) crowns++; if (r == 5) gems++; }
                if (crowns == 2 || gems == 2) win = slotBet * 2;
            }
            if (win > 0) { Won(win, "Slots"); Sfx("jingle_skill", 0.7f); Hud.Say(win >= slotBet * 50 ? "JACKPOT! +$" + win.ToString("N0") : "Winner! +$" + win.ToString("N0"), Hud.Gold, 2.4f); if (slotNote != null) { slotNote.text = "You won $" + win.ToString("N0") + "!"; slotNote.color = Hud.Gold; } }
            else if (slotNote != null) { slotNote.text = "No luck. Pull again?"; slotNote.color = Hud.Muted; }
            Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + 3);
            slotSpinning = false;
        }

        // ---------- Blackjack ----------

        readonly List<int> bjMine = new List<int>(), bjDealer = new List<int>();
        int bjBet = 25; bool bjHigh, bjInHand, bjDealerShown;
        static readonly string[] Ranks = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
        static readonly string[] Suits = { "♠", "♥", "♦", "♣" };

        static int BjValue(List<int> hand)
        {
            int v = 0, aces = 0;
            foreach (var c in hand) { int r = c % 13; if (r == 0) { aces++; v += 11; } else v += Mathf.Min(10, r + 1); }
            while (v > 21 && aces > 0) { v -= 10; aces--; }
            return v;
        }

        int Draw() => UnityEngine.Random.Range(0, 52);

        void OpenBlackjack(bool high)
        {
            bjHigh = high;
            if (high && bjBet < 1000) bjBet = 1000;
            if (!high && bjBet > 500) bjBet = 25;
            DrawTable();
        }

        void PlayingCard(Transform parent, Vector2 at, int card, bool hidden)
        {
            var c = Hud.Card("Card", parent, hidden ? Shapes.Hex("#9E1E2A") : new Color(0.98f, 0.97f, 0.94f));
            Ui.Place(c.rectTransform, TopLeft, TopLeft, at, new Vector2(110, 156));
            if (hidden)
            {
                var back = Ui.Label("Back", c.transform, "♠", 70, new Color(1, 1, 1, 0.35f), true, TextAnchor.MiddleCenter);
                Ui.Place(back.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 140));
                return;
            }
            int r = card % 13, s = card / 13 % 4;
            var col = s == 1 || s == 2 ? Shapes.Hex("#C8281E") : Shapes.Hex("#14100E");
            var rank = Ui.Label("Rank", c.transform, Ranks[r], 30, col, true, TextAnchor.UpperLeft);
            Ui.Place(rank.rectTransform, TopLeft, TopLeft, new Vector2(10, -6), new Vector2(60, 40));
            var suit = Ui.Label("Suit", c.transform, Suits[s], 64, col, true, TextAnchor.MiddleCenter);
            Ui.Place(suit.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(100, 90));
        }

        void DrawTable(string note = null)
        {
            Hud.OpenModal(bjHigh ? "High-limit blackjack" : "Blackjack", new Vector2(1000, 700), out var body);
            var felt = Hud.Card("Felt", body, Shapes.Hex("#1E6A42"));
            Ui.Place(felt.rectTransform, TopLeft, TopLeft, new Vector2(20, 0), new Vector2(940, 440));
            var dl = Ui.Label("Dealer", felt.transform, "Dealer" + (bjDealer.Count > 0 ? "  ·  " + (bjDealerShown ? BjValue(bjDealer).ToString() : "?") : ""), 22, new Color(1, 1, 1, 0.8f), true, TextAnchor.UpperLeft);
            Ui.Place(dl.rectTransform, TopLeft, TopLeft, new Vector2(24, -12), new Vector2(400, 30));
            for (int i = 0; i < bjDealer.Count; i++) PlayingCard(felt.transform, new Vector2(24 + i * 124, -46), bjDealer[i], i == 1 && !bjDealerShown);
            var yl = Ui.Label("You", felt.transform, "You" + (bjMine.Count > 0 ? "  ·  " + BjValue(bjMine) : ""), 22, Color.white, true, TextAnchor.UpperLeft);
            Ui.Place(yl.rectTransform, TopLeft, TopLeft, new Vector2(24, -222), new Vector2(400, 30));
            for (int i = 0; i < bjMine.Count; i++) PlayingCard(felt.transform, new Vector2(24 + i * 124, -256), bjMine[i], false);
            // The bet as a stack of chips on the felt.
            var chip = Hud.Card("Chip", felt.transform, Shapes.Hex(bjHigh ? "#14100E" : "#2D6CDF"));
            Ui.Place(chip.rectTransform, TopLeft, TopLeft, new Vector2(780, -280), new Vector2(130, 130));
            var ct = Ui.Label("Bet", chip.transform, "$" + bjBet.ToString("N0"), 26, Hud.Gold, true, TextAnchor.MiddleCenter);
            Ui.Place(ct.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(124, 60));
            float y = -456;
            if (!bjInHand)
            {
                int[] bets = bjHigh ? new[] { 1000, 2500, 5000, 10000 } : new[] { 10, 25, 100, 500 };
                for (int i = 0; i < bets.Length; i++)
                {
                    int b = bets[i];
                    var p = Hud.Pill(body, "$" + b.ToString("N0"), bjBet == b ? Hud.Gold : new Color(1, 1, 1, 0.12f), bjBet == b ? Color.black : Color.white, 22, () => { bjBet = b; DrawTable(); });
                    Ui.Place((RectTransform)p.transform, TopLeft, TopLeft, new Vector2(20 + i * 130, y), new Vector2(118, 68));
                }
                var deal = Hud.Pill(body, "DEAL", Shapes.Hex("#B3261E"), Color.white, 28, () => BjDeal());
                Ui.Place((RectTransform)deal.transform, TopLeft, TopLeft, new Vector2(560, y), new Vector2(400, 80));
            }
            else
            {
                var hit = Hud.Pill(body, "HIT", Shapes.Hex("#2D6CDF"), Color.white, 28, () => BjHit());
                Ui.Place((RectTransform)hit.transform, TopLeft, TopLeft, new Vector2(20, y), new Vector2(300, 80));
                var stand = Hud.Pill(body, "STAND", Shapes.Hex("#B3261E"), Color.white, 28, () => StartCoroutine(BjStand()));
                Ui.Place((RectTransform)stand.transform, TopLeft, TopLeft, new Vector2(340, y), new Vector2(300, 80));
                bool canDouble = bjMine.Count == 2 && CanBuy(Save, bjBet);
                var dbl = Hud.Pill(body, "DOUBLE", canDouble ? Hud.Gold : new Color(1, 1, 1, 0.1f), canDouble ? Color.black : Hud.Muted, 28, () => { if (canDouble) BjDouble(); });
                Ui.Place((RectTransform)dbl.transform, TopLeft, TopLeft, new Vector2(660, y), new Vector2(300, 80));
            }
            var n = Ui.Label("Note", body, note ?? (bjInHand ? "Get closer to 21 than the dealer without going over." : "Blackjack pays 3 to 2. Dealer stands on 17."), 22, note != null && note.StartsWith("You win") ? Hud.Gold : Hud.Muted, false, TextAnchor.MiddleLeft);
            Ui.Place(n.rectTransform, TopLeft, TopLeft, new Vector2(20, -560), new Vector2(940, 60));
        }

        void BjDeal()
        {
            if (!CanBuy(Save, bjBet)) { Toast(ShortBy(Save, bjBet), true); return; }
            Lost(bjBet, "Blackjack");
            Save.casinoHands++;
            bjMine.Clear(); bjDealer.Clear(); bjDealerShown = false; bjInHand = true;
            bjMine.Add(Draw()); bjDealer.Add(Draw()); bjMine.Add(Draw()); bjDealer.Add(Draw());
            if (OnlyShots == "casino") { bjMine[0] = 0; bjMine[1] = 12; }
            Sfx("ui_select_003", 0.5f);
            if (BjValue(bjMine) == 21) { bjDealerShown = true; bjInHand = false; int win = bjBet + Mathf.RoundToInt(bjBet * 1.5f); Won(win, "Blackjack"); Sfx("jingle_skill", 0.6f); DrawTable("You win $" + win.ToString("N0") + ". Blackjack!"); return; }
            DrawTable();
        }

        void BjHit()
        {
            bjMine.Add(Draw());
            Sfx("ui_select_003", 0.4f);
            if (BjValue(bjMine) > 21) { bjInHand = false; bjDealerShown = true; DrawTable("Bust. " + BjValue(bjMine) + ". The dealer takes it."); return; }
            DrawTable();
        }

        void BjDouble()
        {
            Lost(bjBet, "Blackjack");
            bjBet *= 2;
            bjMine.Add(Draw());
            if (BjValue(bjMine) > 21) { bjInHand = false; bjDealerShown = true; DrawTable("Bust on the double. Ouch."); bjBet /= 2; return; }
            StartCoroutine(BjStand(true));
        }

        IEnumerator BjStand(bool doubled = false)
        {
            bjDealerShown = true; bjInHand = false;
            DrawTable();
            yield return new WaitForSecondsRealtime(0.5f);
            while (BjValue(bjDealer) < 17) { bjDealer.Add(Draw()); Sfx("ui_select_003", 0.4f); DrawTable(); yield return new WaitForSecondsRealtime(0.45f); }
            int me = BjValue(bjMine), dealer = BjValue(bjDealer);
            string note;
            if (dealer > 21 || me > dealer) { int win = bjBet * 2; Won(win, "Blackjack"); Sfx("jingle_skill", 0.5f); note = "You win $" + win.ToString("N0") + "! " + me + (dealer > 21 ? " against a dealer bust." : " beats " + dealer + "."); }
            else if (me == dealer) { Won(bjBet, "Blackjack push"); note = "Push. " + me + " each, your bet comes back."; }
            else note = "Dealer wins, " + dealer + " to " + me + ".";
            if (doubled) bjBet /= 2;
            Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + 4);
            DrawTable(note);
        }

        // ---------- Roulette ----------

        static readonly int[] RedNumbers = { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 };
        bool rouletteSpinning;

        void RouletteDial()
        {
            var items = new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Red", Sub = "Any red number. Pays even money", Swatch = Shapes.Hex("#C8281E"), Pick = () => RouletteAmount(0) },
                new RadialDial.Item { Label = "Black", Sub = "Any black number. Pays even money", Swatch = Shapes.Hex("#14100E"), Pick = () => RouletteAmount(1) },
                new RadialDial.Item { Label = "Odd", Sub = "1, 3, 5... Pays even money", Icon = "spiral-calendar", Pick = () => RouletteAmount(2) },
                new RadialDial.Item { Label = "Even", Sub = "2, 4, 6... Pays even money", Icon = "spiral-calendar", Pick = () => RouletteAmount(3) },
                new RadialDial.Item { Label = "Green zero", Sub = "Just the 0. Pays 35 to 1", Swatch = Shapes.Hex("#1E6A42"), Pick = () => RouletteAmount(4) },
                new RadialDial.Item { Label = "Lucky 7", Sub = "Just the number 7. Pays 35 to 1", Icon = "star", Pick = () => RouletteAmount(5) },
            };
            Hud.OpenDial("Place your bet", items, new RadialDial.Options { Icon = "bullseye", Text = "Pick where your chips go. Then pick how much." });
        }

        void RouletteAmount(int kind)
        {
            var items = new List<RadialDial.Item>();
            foreach (var amt in new[] { 25, 100, 500, 2500 })
            {
                int a = amt;
                items.Add(new RadialDial.Item { Label = "$" + a.ToString("N0"), Sub = kind >= 4 ? "Win $" + (a * 35).ToString("N0") : "Win $" + a.ToString("N0"), Icon = "coin", Enabled = CanBuy(Save, a), Pick = () => StartCoroutine(SpinRoulette(kind, a)) });
            }
            Hud.OpenDial("How much?", items, new RadialDial.Options { Icon = "coin" });
        }

        IEnumerator SpinRoulette(int kind, int amount)
        {
            bool monaco = Abroad.Here?.Id is "riviera" or "vegas" && monacoWheel != null; if (casinoRoom == null && !monaco || !CanBuy(Save, amount)) yield break;
            rouletteSpinning = true;
            Lost(amount, "Roulette");
            Save.casinoHands++;
            var wheel = monaco ? monacoWheel : casinoRoom.RouletteWheel; var ball = monaco ? monacoBall : casinoRoom.RouletteBall; float wide = monaco ? 1.35f : 1;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = wheel.position; Rig.Yaw = 200; Rig.Pitch = 48; Rig.Distance = 3.2f;
            Hud.Say("No more bets!", Hud.Gold, 1.6f);
            int n = UnityEngine.Random.Range(0, 37);
            if (OnlyShots == "casino") n = 7;
            float t = 0, spin = 0, around = 0;
            while (t < 4.2f)
            {
                float dt = Time.unscaledDeltaTime; t += dt;
                float slow = Mathf.Clamp01(1 - t / 4.2f);
                spin += dt * 420 * slow; around -= dt * 720 * slow * slow;
                wheel.localRotation = Quaternion.Euler(0, spin, 0);
                float r = Mathf.Lerp(0.3f, 0.44f, slow) * wide;
                ball.position = wheel.position + Quaternion.Euler(0, around, 0) * new Vector3(0, 0.05f, r);
                yield return null;
            }
            bool red = Array.IndexOf(RedNumbers, n) >= 0;
            bool win = kind == 0 ? n != 0 && red : kind == 1 ? n != 0 && !red : kind == 2 ? n % 2 == 1 : kind == 3 ? n != 0 && n % 2 == 0 : kind == 4 ? n == 0 : n == 7;
            string col = n == 0 ? "green" : red ? "red" : "black";
            if (win) { int pay = kind >= 4 ? amount * 36 : amount * 2; Won(pay, "Roulette"); Sfx("jingle_skill", 0.6f); Hud.Say(n + " " + col + "! You win $" + pay.ToString("N0"), Hud.Gold, 3f); }
            else Hud.Say(n + " " + col + ". The house takes it.", Hud.Coral, 2.6f);
            Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + 4);
            yield return new WaitForSecondsRealtime(1.2f);
            if (monaco) { rouletteSpinning = false; Rig.FollowTarget = You.transform; Rig.Yaw = 0; Rig.Snap(); yield break; }
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = casinoRoom.Center; Rig.Yaw = 0; Rig.Pitch = 46; Rig.Distance = 22;
            Rig.EnterRoom(30);
            rouletteSpinning = false;
        }

        // ---------- Poker ----------

        IEnumerator PokerHand()
        {
            Lost(2000, "Poker buy-in");
            Save.casinoHands++;
            Hud.Say("You sit down. Pocket kings...", Hud.Gold, 2f);
            float read = 0;
            yield return MiniMeter("Read the table", "Tap when the tell shows in the green", 2.6f, 0.24f, p => read = MeterScore(p, 0.24f));
            if (OnlyShots == "casino") read = 1;
            float luck = UnityEngine.Random.value * 0.6f + read * 0.6f;
            int back = luck > 0.95f ? 7000 : luck > 0.7f ? 4200 : luck > 0.45f ? 2400 : luck > 0.25f ? 900 : 0;
            if (back > 0) Won(back, "Poker");
            Toast(back >= 4200 ? "You bluffed the whale off a pair of aces. Walked away with $" + back.ToString("N0") + "." : back > 2000 ? "Up a little: $" + back.ToString("N0") + " back." : back > 0 ? "Down some. $" + back.ToString("N0") + " left." : "Wiped out. Kings lost to a lucky river.");
            Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + 10);
        }

        // ---------- The cage ----------

        void WashDial()
        {
            if (Save.casinoWashDay != Save.day) { Save.casinoWashDay = Save.day; Save.casinoWashed = 0; }
            int cap = OwnCasino ? 250000 : 50000; float keep = OwnCasino ? 0.95f : 0.85f;
            var items = new List<RadialDial.Item>();
            foreach (var amt in new[] { 5000, 20000, 50000, 150000 })
            {
                int a = amt;
                bool ok = Save.dirty >= a && Save.casinoWashed + a <= cap;
                items.Add(new RadialDial.Item
                {
                    Label = "$" + a.ToString("N0"), Tag = "+$" + Mathf.RoundToInt(a * keep).ToString("N0") + " clean", Icon = "money-with-wings", Enabled = ok,
                    Sub = Save.dirty < a ? "Not that much dirty cash on you" : Save.casinoWashed + a > cap ? "The cage only takes $" + cap.ToString("N0") + " a day from you" : "Buy chips with dirty cash, play a little, cash out clean. The cage keeps " + Mathf.RoundToInt((1 - keep) * 100) + "%.",
                    Pick = () =>
                    {
                        Save.dirty -= a; Save.casinoWashed += a; Save.laundered += a;
                        Earn(Mathf.RoundToInt(a * keep), "Casino winnings");
                        Save.heat = Mathf.Min(100, Save.heat + (OwnCasino ? a / 25000f : a / 8000f));
                        Sfx("jingle_skill", 0.5f);
                        Toast("The cashier counts it out in clean bills: +$" + Mathf.RoundToInt(a * keep).ToString("N0") + ". \"Congratulations on your win.\"");
                    },
                });
            }
            Hud.OpenDial("The cage", items, new RadialDial.Options { Icon = "money-bag", Text = OwnCasino ? "It's your casino. The count room books it as a lucky night." : "Washed today: $" + Save.casinoWashed.ToString("N0") + " of $" + cap.ToString("N0") + ".", Confirm = true });
        }

        // ---------- High rollers ----------

        static readonly (string name, string icon, int cost, float lift)[] Comps =
        {
            ("Penthouse suite", "hotel", 8000, 0.15f), ("Private jet pickup", "airplane", 25000, 0.3f), ("Champagne tower", "bottle-with-popping-cork", 4000, 0.1f), ("Front row at the show", "admission-tickets", 6000, 0.12f),
        };
        int whaleComps;

        void WhaleDial()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < Comps.Length; i++)
            {
                int k = i; var c = Comps[i];
                bool on = (whaleComps & (1 << k)) != 0;
                items.Add(new RadialDial.Item { Label = c.name, Sub = (on ? "Booked. " : "") + "Keeps him happy and betting bigger.", Tag = on ? "On" : "$" + c.cost.ToString("N0"), Icon = c.icon, Current = on, Pick = () => { whaleComps ^= 1 << k; WhaleDial(); } });
            }
            items.Add(new RadialDial.Item { Label = "Bring him in", Sub = "Mr. Takeda flies in tonight. He bets $50,000 a hand.", Icon = "crown", Tint = Hud.Gold, Pick = () => StartCoroutine(WhaleNight()) });
            Hud.OpenDial("A high roller", items, new RadialDial.Options { Icon = "crown", Text = "Comp him what he likes. The happier he is, the longer he plays, and the house edge does the rest." });
        }

        IEnumerator WhaleNight()
        {
            Save.whaleDay = Save.day;
            int cost = 0; float lift = 0;
            for (int i = 0; i < Comps.Length; i++) if ((whaleComps & (1 << i)) != 0) { cost += Comps[i].cost; lift += Comps[i].lift; }
            if (cost > 0) Spend(cost, "Comps");
            Hud.Say("Mr. Takeda sits down at the high-limit table.", Hud.Gold, 2.2f);
            float read = 0;
            yield return MiniMeter("Keep him playing", "Tap when he looks bored", 2.2f, 0.26f, p => read = MeterScore(p, 0.26f));
            if (OnlyShots == "casino") read = 1;
            float edge = UnityEngine.Random.value;
            int hands = Mathf.RoundToInt(20 + 40 * (read * 0.5f + lift));
            int net = Mathf.RoundToInt(hands * 50000 * (edge < 0.18f ? -0.06f : 0.035f + lift * 0.02f) / 100f) * 100;
            if (net > 0) Won(net, "High roller"); else Lost(-net, "High roller");
            whaleComps = 0;
            Toast(net > 0 ? "He played " + hands + " hands and left smiling. The house won $" + net.ToString("N0") + "." : "He got hot. " + hands + " hands and he walked out $" + (-net).ToString("N0") + " up on you. It happens.", net < 0);
        }

        /// The CEO Desk's demand for the Golden Ace.
        float CasinoLift(BizState b, BizDef d)
        {
            if (d.Id != "casino") return 1;
            float k = 1;
            bool weekend = Save.day % 7 == 0 || Save.day % 7 == 6 || Save.day % 7 == 5;
            if (Has(b, 0) && weekend) k *= 1.2f;
            if (Has(b, 2)) k *= 1.15f;
            if (E.Get("hawks") != null && HawksGameTonight(Save)) k *= 1.15f;
            return k;
        }

        // ---------- The Hustles page ----------

        const int CasinoPage = 15;

        void CasinoCards(RectTransform body)
        {
            string a = "Slots, blackjack, roulette and poker at the Golden Ace by Hawks Arena.\nWon $" + Save.casinoWon.ToString("N0") + "  ·  bet $" + Save.casinoLost.ToString("N0") + "  ·  " + Save.casinoHands + " hands";
            HustleCard(body, 0, "Play the tables", "joker", "#9E1E2A", a, new List<(string, bool, Action)>
            {
                ("Go to the Golden Ace", true, () => { Hud.CloseModal(); var s = Town.Site("casino"); if (s != null) SetWaypoint(s.Stand, "Golden Ace Casino"); }),
            });
            string b = "The cage turns dirty cash into clean winnings: up to $50,000 a day for 15%, or $250,000 a day for 5% once the casino is yours.";
            HustleCard(body, 1, "Wash at the cage", "money-with-wings", "#1E6A42", b, new List<(string, bool, Action)>
            {
                ("Go to the cage", true, () => { Hud.CloseModal(); var s = Town.Site("casino"); if (s != null) SetWaypoint(s.Stand, "Golden Ace Casino"); }),
            });
            string c = !OwnCasino ? "The Golden Ace sells for $3,500,000. It washes $60,000 a day and you host the whales." : "The Golden Ace is yours. Host a high roller once a day in the back room.";
            HustleCard(body, 2, "Own the casino", "crown", "#C9A24A", c, new List<(string, bool, Action)>
            {
                ("Run the business", true, () => { Hud.CloseModal(); OpenCeo("casino"); }),
            });
        }
    }
}
