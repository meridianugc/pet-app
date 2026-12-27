using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// What you're holding, at a glance: a Stash strip under the dirty cash, a Stash app on
    /// the phone, and buyers who come to your front door (which heats up your home).
    public partial class Life
    {
        RectTransform stashStrip;
        Image stashGlow;
        readonly List<(GameObject chip, Text label)> stashChips = new List<(GameObject, Text)>();
        Text stashEmpty, stashHeat;
        int[] stashShown;

        Avatar doorBuyer;
        Thing doorThing;
        int doorGood, doorQty, doorPay;
        bool doorInvited;
        long doorUntil;
        float doorArrive = -1;
        float doorClock, doorNext = 150;
        string doorWho, inviteWho, doorKey = "door";
        static readonly Vector3 DoorStep = new Vector3(5.5f, 0, -2.0f);

        string StockLine()
        {
            var parts = new List<string>();
            for (int g = 0; g < Goods.Length; g++) if (Save.dealStock[g] > 0) parts.Add(Save.dealStock[g] + " " + Goods[g].name.ToLower());
            return parts.Count == 0 ? "no stock" : string.Join(", ", parts);
        }

        // ---------- The strip under the clock ----------

        void BuildStashStrip()
        {
            var card = Hud.Card("Stash", Hud.Safe, new Color(0.08f, 0.1f, 0.16f, 0.88f));
            stashStrip = card.rectTransform;
            Ui.Place(stashStrip, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-22, -84), new Vector2(300, 46));
            stashGlow = Ui.Panel("Low", card.transform, new Color(0.95f, 0.42f, 0.38f, 0), false, 2f);
            Ui.Stretch(stashGlow.rectTransform, -3, -3, -3, -3);
            stashGlow.transform.SetAsFirstSibling();
            stashGlow.raycastTarget = false;
            for (int g = 0; g < Goods.Length; g++)
            {
                var chip = Ui.Panel("Chip " + Goods[g].name, card.transform, Shapes.Hex(Goods[g].color), false, 2f);
                var label = Ui.Label("Count", chip.transform, "", 16, Color.white, true);
                label.resizeTextForBestFit = true; label.resizeTextMinSize = 11; label.resizeTextMaxSize = 16;
                Ui.Stretch(label.rectTransform, 4, 4, 0, 0);
                stashChips.Add((chip.gameObject, label));
            }
            stashEmpty = Ui.Label("Empty", card.transform, "Stash empty. Vic is at the old shed.", 17, Hud.Muted, false);
            Ui.Place(stashEmpty.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -6), new Vector2(280, 34));
            stashHeat = Ui.Label("Heat", card.transform, "", 16, Color.white, true, TextAnchor.MiddleLeft);
            stashHeat.supportRichText = true;
            stashHeat.resizeTextForBestFit = true; stashHeat.resizeTextMinSize = 12; stashHeat.resizeTextMaxSize = 16;
            coolBar = Ui.Panel("Cool bar", card.transform, new Color(0.45f, 0.8f, 1f, 0.9f), false, 1f);
            coolBar.raycastTarget = false;
            Ui.Place(coolBar.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(10, 2), new Vector2(280, 3));
            Ui.Place(stashHeat.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(10, 2), new Vector2(284, 30));
            var btn = card.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { Sfx("ui_select_003", 0.4f); OpenStash(); });
            stashStrip.gameObject.SetActive(false);
        }

        void StashTick()
        {
            if (stashStrip == null) BuildStashStrip();
            if (!Save.reload243 && Save.dealOn)
            {
                // A one-time restock, a gift in the update.
                Save.reload243 = true;
                for (int g = 0; g < Goods.Length; g++) if (!GoodLocked(g)) Save.dealStock[g] = Mathf.Max(Save.dealStock[g], 20);
                Toast("Restocked: 20 of everything you've unlocked is in your stash.");
            }
            // While the police are after you, tapping yourself offers to ditch what you carry.
            var ditch = phone.Get("Ditch the stash");
            if (ditch == null)
            {
                ditch = new Act { Name = "Ditch the stash", Minutes = 0, Line = "Gotta lose this...", OnDone = l => l.DitchStash() };
                phone.Acts.Insert(0, ditch);
            }
            ditch.Hidden = Save.wanted == 0 || Stock() == 0;
            HeatCool();
            bool show = Save.dealOn && !Hud.Busy && !InCar;
            if (stashStrip.gameObject.activeSelf != show) stashStrip.gameObject.SetActive(show);
            if (!show) return;
            const float y = -84;      // right under the time and money
            var held = new List<int>();
            for (int g = 0; g < Goods.Length; g++) if (Save.dealStock[g] > 0) held.Add(g);
            int rows = Mathf.Max(1, (held.Count + 2) / 3);
            float h = 6 + rows * 40 + 28;
            if (stashStrip.anchoredPosition.y != y || stashStrip.sizeDelta.y != h) { stashStrip.anchoredPosition = new Vector2(-22, y); stashStrip.sizeDelta = new Vector2(300, h); }
            bool changed = stashShown == null;
            if (!changed) for (int g = 0; g < Goods.Length; g++) if (stashShown[g] != Save.dealStock[g]) changed = true;
            if (changed)
            {
                stashShown = (int[])Save.dealStock.Clone();
                for (int g = 0; g < stashChips.Count; g++) stashChips[g].chip.SetActive(false);
                for (int i = 0; i < held.Count; i++)
                {
                    int g = held[i];
                    var (chip, label) = stashChips[g];
                    chip.SetActive(true);
                    var rt = (RectTransform)chip.transform;
                    Ui.Place(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(6 + (i % 3) * 96, -6 - (i / 3) * 40), new Vector2(92, 34));
                    label.text = Goods[g].name + "\u00A0" + Save.dealStock[g];
                }
                stashEmpty.gameObject.SetActive(held.Count == 0);
            }
            // Heat and the odds of a bust, so you can decide before you deal.
            int risk = Mathf.RoundToInt(BustRisk() * 100);
            string rc = risk >= 25 ? "#FF7A6E" : risk >= 10 ? "#FFC857" : "#3DDC97";
            string cool = Save.heat < 0.5f ? "" : Save.wanted > 0 ? " <color=#FF7A6E>hot</color>" : coolWait > 0 ? " <color=#9FB3C8>cools in " + Mathf.CeilToInt(coolWait) + "s</color>" : " <color=#7FD4FF>cooling</color>";
            stashHeat.text = "Heat " + Mathf.RoundToInt(Save.heat) + cool + "   Bust <color=" + rc + ">" + risk + "%</color>" + (Grace ? " (safe tonight)" : "") + (Save.homeHeat >= 1 ? "   Home " + Mathf.RoundToInt(Save.homeHeat) : "");
            // The blue line fills back up while you lie low; full means the heat is falling.
            float fill = Save.heat < 0.5f || Save.wanted > 0 ? 0 : 1 - Mathf.Clamp01(coolWait / CoolDelay);
            coolBar.rectTransform.sizeDelta = new Vector2(280 * fill, 3);
            coolBar.color = coolWait > 0 ? new Color(0.62f, 0.7f, 0.78f, 0.8f) : new Color(0.45f, 0.8f, 1f, 0.6f + Mathf.Sin(Time.unscaledTime * 3) * 0.3f);
            // Running low: a soft coral pulse around the strip.
            int total = Stock();
            float a = total <= 3 ? 0.35f + Mathf.Sin(Time.unscaledTime * 4) * 0.3f : 0;
            stashGlow.color = Save.openShop && a <= 0 ? new Color(0.95f, 0.75f, 0.25f, 0.55f) : new Color(0.95f, 0.42f, 0.38f, Mathf.Max(0, a));
        }

        // ---------- Cooling off ----------
        // Heat used to stay put all night. Now it starts falling once you've gone
        // CoolDelay seconds without drawing more, and falls twice as fast indoors.
        const float CoolDelay = 40f;
        float coolWait, lastHeat = -1;
        UnityEngine.UI.Image coolBar;

        void HeatCool()
        {
            if (lastHeat < 0) lastHeat = Save.heat;
            if (Save.heat > lastHeat + 0.01f) coolWait = CoolDelay;     // a deal, a shot, a chase: the clock restarts
            if (Save.wanted > 0) coolWait = Mathf.Max(coolWait, CoolDelay * 0.5f);
            float dt = Time.deltaTime;   // follows fast-forward, so skipping time lets things cool
            if (coolWait > 0) coolWait = Mathf.Max(0, coolWait - dt);
            else if (Save.heat > 0)
            {
                float rate = 0.22f * (Indoors() ? 2f : 1f);   // about 13 a minute outside, 26 inside
                Save.heat = Mathf.Max(0, Save.heat - rate * dt);
            }
            if (Save.homeHeat > 0 && coolWait <= 0) Save.homeHeat = Mathf.Max(0, Save.homeHeat - 0.06f * dt);
            lastHeat = Save.heat;
        }

        bool Indoors() => Inside || (You != null && !You.InTown(You.transform.position));

        void DitchStash()
        {
            int n = Stock();
            if (n == 0) return;
            for (int g = 0; g < Save.dealStock.Length; g++) Save.dealStock[g] = 0;
            You.Look.Play("pickup", true);
            Toast("You toss " + n + " bags into the bushes. If they catch you now, you're clean.");
        }

        // ---------- The Stash app ----------

        void OpenStash()
        {
            Hud.OpenModal("Stash", new Vector2(1400, 740), out var body);
            for (int g = 0; g < Goods.Length; g++)
            {
                var (name, buy, sell, color) = Goods[g];
                bool locked = GoodLocked(g);
                const float cw = 286, ch = 194;
                var shelf = Ui.Panel("Shelf", body, locked ? new Color(1, 1, 1, 0.04f) : new Color(Shapes.Hex(color).r, Shapes.Hex(color).g, Shapes.Hex(color).b, 0.34f), false, 1.8f);
                Ui.Place(shelf.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(g % 3 * (cw + 14), -(g / 3) * (ch + 14)), new Vector2(cw, ch));
                Hud.Art(shelf.transform, ActIcons.Card(name, "stash"), new Vector2(0, 26), 118).color = new Color(1, 1, 1, locked ? 0.25f : Save.dealStock[g] > 0 ? 1 : 0.55f);
                var n = Ui.Label("Name", shelf.transform, name, 23, locked ? Hud.Muted : Color.white, true);
                Ui.Place(n.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 32), new Vector2(cw, 30));
                var info = Ui.Label("Info", shelf.transform, "$" + sell.ToString("N0"), 21, Hud.Gold, true);
                Ui.Place(info.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(cw, 28));
                if (locked) Hud.Art(shelf.transform, ActIcons.Art("locked"), new Vector2(0, 26), 62);
                else
                {
                    int k = g;
                    shelf.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_select_003", 0.5f); OrderDial(k); });   // tap a shelf to restock it
                    var chip = Ui.Panel("Count", shelf.transform, Save.dealStock[g] > 0 ? Hud.Gold : new Color(0, 0, 0, 0.35f), false, 2.4f);
                    Ui.Place(chip.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-6, -6), new Vector2(Save.dealStock[g] > 999 ? 72 : 52, 32));
                    var count = Ui.Label("N", chip.transform, Save.dealStock[g].ToString("N0"), 20, Save.dealStock[g] > 0 ? Hud.Ink : Hud.Muted, true);
                    Ui.Stretch(count.rectTransform);
                }
            }
            // Beside the shelves: three gauges, who is out selling, and the two things you do here.
            const float px = 922, pw = 410;
            var gauges = new[] { ("fire", "Heat", Save.heat / 100f), ("police-car-light", "Bust risk", BustRisk()), ("house", "Home heat", Save.homeHeat / 100f) };
            for (int i = 0; i < 3; i++)
            {
                var (icon, what, much) = gauges[i]; float x = px + i * 140; var color = much >= 0.6f ? Hud.Coral : much >= 0.3f ? Hud.Gold : Hud.Mint;
                var disc = RoundPart("Gauge", body, new Color(1, 1, 1, 0.08f), 112, Vector2.zero); Ui.Place(disc.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x + 8, 0), new Vector2(112, 112));
                RingPart("Fill", disc.transform, color, 112, 0.09f).fillAmount = Mathf.Clamp01(much); Hud.Art(disc.transform, ActIcons.Art(icon), Vector2.zero, 54);
                var l = Ui.Label("Say", body, what + "\n" + Mathf.RoundToInt(much * 100) + "%", 20, Color.white, true, TextAnchor.UpperCenter); Ui.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x - 6, -118), new Vector2(140, 56));
            }
            if (RunnerTonight != "") PicLine(body, new Vector2(px, -186), pw, "man-running", RunnerTonight + "  ·  " + Save.runners + (Save.runners == 1 ? " runner" : " runners") + " out", 21, Hud.Mint);
            var tip = Ui.Label("Tip", body, Save.openShop ? "Shop's open: buyers text all night, but every deal draws more heat." : Save.homeHeat >= 60 ? "Too many buyers at your door. Maple Police may come knocking." : "Open shop for a busy stretch: way more buyers, more heat.", 20, Save.openShop ? Hud.Gold : Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(tip.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(px, -232), new Vector2(pw, 84));
            var open = Hud.Pill(body, Save.openShop ? "Close shop" : "Open shop", Save.openShop ? new Color(1, 1, 1, 0.14f) : Hud.Gold, Save.openShop ? Color.white : Hud.Ink, 22, () =>
            {
                if (Save.kingpinMode) { Sfx("ui_error_004", 0.4f); Toast("Kingpin mode is on: you only move big packs now. Turn it off in Kingpin on your phone.", true); return; }
                Save.openShop = !Save.openShop;
                if (Save.openShop) { textClock = textNext; Toast("You put the word out. Your phone's about to blow up."); }
                Hud.CloseModal(); OpenStash();
            });
            Ui.Place((RectTransform)open.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(px, 194), new Vector2(pw, 84));
            var vic = Hud.Pill(body, "Order stock", Hud.Mint, Hud.Ink, 30, OrderStock);
            Ui.Place((RectTransform)vic.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(px, 88), new Vector2(pw, 96));
            var back = Hud.Pill(body, "Home screen", new Color(1, 1, 1, 0.12f), Color.white, 22, OpenPhone);
            Ui.Place((RectTransform)back.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(px, 0), new Vector2(pw, 76));
        }

        // ---------- Ordering stock from the phone ----------

        /// Restock from anywhere: Vic's runner brings it over right away (his price plus 15%),
        /// and once you fly with Los Halcones their express courier brings bulk loads, Halo
        /// included, at a bit over plane price. It lands in your stash the moment you pay.
        void OrderStock()
        {
            var items = new List<RadialDial.Item>();
            for (int g = 0; g < Goods.Length; g++)
            {
                int k = g;
                string why = LockWhy(g);
                items.Add(new RadialDial.Item
                {
                    Label = Goods[g].name, Art = ActIcons.Card(Goods[g].name, "stash"), Tint = Shapes.Hex(Goods[g].color),
                    Tag = why == null ? "$" + StreetPrice(g, You.transform.position).ToString("N0") : null,
                    Sub = why ?? ("You have " + Save.dealStock[g].ToString("N0") + "  ·  sells ~$" + StreetPrice(g, You.transform.position).ToString("N0")),
                    Enabled = why == null, Pick = () => OrderDial(k)
                });
            }
            Hud.OpenDial("Order stock  ·  delivered now", items, new RadialDial.Options { Icon = "package", Text = "Pick what to restock. It's in your stash the second you pay, wherever you are.\nDirty cash $" + Save.dirty.ToString("N0") + "  ·  cash $" + Save.money.ToString("N0") });
        }

        int CourierPrice(int g, int qty) => Mathf.RoundToInt(Goods[g].buy * (Save.stash ? 0.7f : 1f) * 1.15f * qty);
        int ExpressPrice(int g, int qty) => Mathf.RoundToInt(Goods[g].buy * 0.45f * 1.3f * TrustPrice * qty);

        void OrderDial(int g)
        {
            if (GoodLocked(g)) return;
            var items = new List<RadialDial.Item>();
            var name = Goods[g].name;
            if (!PlaneOnly(g) && !Save.kingpinMode)
                foreach (var q in Save.stash ? new[] { 50, 250, 500 } : new[] { 10, 25, 50 })
                    items.Add(OrderItem(g, q, false));
            if (Save.cartel)
                foreach (var q in Save.kingpinMode ? new[] { 500, 1000, 2500, 5000 } : new[] { 250, 500, 1000 })
                    items.Add(OrderItem(g, q, true));
            if (items.Count == 0) { Toast("Kingpin mode: you buy from Los Halcones now. Make the connection in Kingpin on your phone.", true); return; }
            string text = (PlaneOnly(g) ? "Only Los Halcones carry " + name.ToLower() + "." : Save.kingpinMode ? "Kingpin mode: Los Halcones' express courier only." : "Vic's runner: his price plus 15%." + (Save.cartel ? "\nLos Halcones express: bulk, a little over plane price." : ""))
                + "\nYou have " + Save.dealStock[g].ToString("N0") + ".  Dirty cash $" + Save.dirty.ToString("N0");
            Hud.OpenDial("Restock " + name.ToLower(), items, new RadialDial.Options { Text = text, Confirm = true });
        }

        RadialDial.Item OrderItem(int g, int qty, bool express)
        {
            int cost = express ? ExpressPrice(g, qty) : CourierPrice(g, qty);
            bool ok = Save.money + Save.dirty >= cost;
            return new RadialDial.Item
            {
                Label = qty.ToString("N0") + " " + (express ? "by plane crew" : "from Vic"), Art = ActIcons.Card(Goods[g].name, "stash"),
                Tint = express ? Shapes.Hex("#C9822B") : Shapes.Hex("#5E4B8B"),
                Tag = "$" + (cost >= 10000 ? (cost / 1000f).ToString("0.#") + "k" : cost.ToString("N0")),
                Sub = ok ? (express ? "Los Halcones express" : "Vic's runner") + ": " + qty.ToString("N0") + " " + Goods[g].name.ToLower() + " for $" + cost.ToString("N0") + ", in your stash now" : "Not enough cash: $" + cost.ToString("N0"),
                Enabled = ok,
                Pick = () =>
                {
                    PayMixed(cost);
                    Save.dealStock[g] += qty;
                    AddQuality(g, qty, express ? 3 : 2);
                    Save.heat = Mathf.Min(100, Save.heat + (express ? 1.5f : 0.5f));
                    Sfx("jingle_money", 0.5f);
                    Toast((express ? "Los Halcones' courier" : "Vic's runner") + " dropped " + qty.ToString("N0") + " " + Goods[g].name.ToLower() + " in your stash. You have " + Save.dealStock[g].ToString("N0") + ".");
                    if (!Shooting) Save.Write();
                    OrderDial(g);   // reopen on the same drug to buy more
                }
            };
        }

        IEnumerator StockShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            Save.money = 60000; Save.dirty = 300000; Save.dealOn = true; Save.dealSales = 900; Save.stash = true; Save.cartel = true;
            Save.turf = new[] { 1, 1, 1, 1, 1, 1 };
            Save.dealStock = new[] { 30, 10, 20, 15, 40, 25, 60, 20, 5 };
            OpenStash();
            yield return snap("690-stash-app", 1.2f);
            Hud.CloseModal();
            OrderStock();
            yield return snap("691-order-stock", 1.5f);
            Hud.CloseModal();
            OrderDial(Crystal);
            yield return snap("692-restock-crystal", 1.5f);
            Hud.CloseModal();
            Save.kingpinMode = true;
            OrderDial(Halo);
            yield return snap("693-restock-halo-kingpin", 1.5f);
            Hud.CloseModal();
            Save.kingpinMode = false; Save.dealOn = false; Save.stash = false; Save.cartel = false; Save.dealStock = new int[9]; Save.dirty = 0; Save.turf = new int[6];
        }

        // ---------- Buyers at your door ----------

        bool AtHomeNow => !InCar && !Inside && Home.IsInside(You.transform.position);

        void DoorTick(float minutes, bool night)
        {
            if (PartnerAround) { if (doorBuyer != null) ClearDoorBuyer(); doorArrive = -1; return; }   // never while your partner's around
            if (doorBuyer != null)
            {
                if (Now > doorUntil || !night)
                {
                    Toast(doorWho + " gave up and left your porch.");
                    ClearDoorBuyer();
                }
                return;
            }
            if (!Save.dealOn || !night) { doorArrive = -1; return; }
            if (doorArrive >= 0)
            {
                if (Time.time >= doorArrive) { doorArrive = -1; SpawnDoorBuyer(inviteWho, true); }
                return;
            }
            if (!AtHomeNow || Stock() == 0 || buyer != null || Save.kingpinMode) return;
            doorClock += Time.deltaTime;
            if (doorClock < doorNext) return;
            doorClock = 0;
            doorNext = UnityEngine.Random.Range(150f, 300f) * (Save.homeHeat >= 50 ? 0.7f : 1f) * (Save.openShop ? 0.4f : 1f);
            if (Save.homeHeat >= 70 && UnityEngine.Random.value < 0.45f) { PoliceKnock(); return; }
            SpawnDoorBuyer(BuyerNames[UnityEngine.Random.Range(0, BuyerNames.Length)], false);
        }

        /// A texted buyer agrees to come to your house instead. Quick, but neighbors notice.
        void InviteBuyer(string who)
        {
            int good = buyerGood, qty = buyerQty, pay = buyerPay;
            ClearBuyer();
            buyerGood = good; buyerQty = qty; buyerPay = pay;
            inviteWho = who;
            doorArrive = Time.time + 20;   // about 20 seconds at normal speed
            Toast(who + ": \"Bet. Be there in a bit.\"");
            SetWaypoint(Home.FrontDoor, "Home");
        }

        void SpawnDoorBuyer(string who, bool invited)
        {
            if (Stock() == 0) return;
            doorInvited = invited;
            doorWho = who;
            if (invited && Save.dealStock[buyerGood] >= buyerQty) { doorGood = buyerGood; doorQty = buyerQty; doorPay = buyerPay; }
            else
            {
                var have = new List<int>();
                for (int g = 0; g < Goods.Length; g++) if (Save.dealStock[g] > 0 && !BulkOnly(g)) have.Add(g);
                if (have.Count == 0) return;
                doorGood = have[UnityEngine.Random.Range(0, have.Count)];
                doorQty = Mathf.Min(Save.dealStock[doorGood], UnityEngine.Random.Range(1, 3));
                // People who come to you pay a little extra for the convenience.
                doorPay = doorQty * Mathf.RoundToInt(StreetPrice(doorGood, You.transform.position) * UnityEngine.Random.Range(1.05f, 1.25f));
            }
            doorBuyer = Avatar.Spawn(Town.transform, Avatar.Bodies[UnityEngine.Random.Range(0, Avatar.Bodies.Length)].model, UnityEngine.Random.Range(0, 6), UnityEngine.Random.Range(0, 8), UnityEngine.Random.Range(0, 12), UnityEngine.Random.Range(0, 8), who);
            doorBuyer.Mirror = true;
            doorBuyer.transform.position = DoorStep + new Vector3(UnityEngine.Random.Range(-0.3f, 0.3f), 0, 0);
            doorBuyer.transform.rotation = Quaternion.Euler(0, UnityEngine.Random.Range(-15f, 15f), 0);   // facing the door
            doorBuyer.Play("idle", false, true);
            var col = doorBuyer.gameObject.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.4f;
            doorThing = doorBuyer.gameObject.AddComponent<Thing>();
            doorThing.Id = "doorbuyer"; doorThing.Title = who;
            doorThing.Stand = DoorStep + new Vector3(0, 0, 0.95f); doorThing.Face = 180;
            doorThing.Add(new Act { Name = "Sell at the door · $" + doorPay, Minutes = 3, Anim = "pickup", Loop = false, Line = "Make it quick.", Blocked = s => s.wanted > 0 ? "Not with the police after you" : null, OnDone = l => l.DoorDeal() });
            doorThing.Add(new Act { Name = "Send them away", Minutes = 1, Line = "Not here. Beat it.", OnDone = l => { l.Toast(l.doorWho + ": \"Fine, fine.\""); l.ClearDoorBuyer(); } });
            doorUntil = Now + 120;
            Buzz();
            Sfx("ui_click_005", 0.9f);
            string text = invited ? "\"I'm outside.\"  " + doorQty + " " + Goods[doorGood].name.ToLower() + ", $" + doorPay : "*knock knock*  \"Heard you're holding. " + doorQty + " " + Goods[doorGood].name.ToLower() + "?\"  $" + doorPay;
            doorKey = "door" + (++textCount);
            var me = doorBuyer;
            Notify(doorKey, who + " · front door", text, "Answer the door", () => { if (doorThing != null) GoTo(doorThing, doorThing.Acts[0].Name); }, 5, () => doorBuyer != null && doorBuyer == me, ClearDoorBuyer);
            if (AtHomeNow) Hud.Say("Someone's at the door...", Hud.Gold, 3);
        }

        void DoorDeal()
        {
            if (Save.dealStock[doorGood] < doorQty) { Toast("You don't have enough left.", true); ClearDoorBuyer(); return; }
            Save.dealStock[doorGood] -= doorQty;
            Save.heat = Mathf.Min(100, Save.heat + 3 + doorGood * 2);
            Save.homeHeat = Mathf.Min(100, Save.homeHeat + (doorInvited ? 15 : 11) + doorGood * 2);
            Save.dealSales += doorQty;
            Save.lastDealDay = Save.day;
            DirtyEarn(doorPay);
            NpcLine(doorBuyer, Lines.BuyerThanks());
            Toast("Sold at the door. +$" + doorPay + " dirty cash   Home heat " + Mathf.RoundToInt(Save.homeHeat) + "/100", Save.homeHeat >= 60);
            if (Save.homeHeat >= 60) Hud.Say("The neighbors are starting to notice...", Hud.Coral, 4);
            ClearDoorBuyer();
        }

        void ClearDoorBuyer()
        {
            if (doorBuyer != null) Destroy(doorBuyer.gameObject);
            doorBuyer = null; doorThing = null;
            HideNotice(doorKey);
        }

        /// Too much traffic at your house: Maple Police knock.
        void PoliceKnock()
        {
            Sfx("ui_error_004", 0.7f);
            Buzz();
            Hud.OpenModal("Maple Police at your door", new Vector2(900, 470), out var body);
            var text = Ui.Label("Text", body, "Three loud knocks. \"Maple Police. We've had complaints about traffic at this address.\"\n\nYou've got a few seconds to decide.", 25, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 100);
            var flush = Hud.Pill(body, "Flush half the stash", Hud.Gold, Hud.Ink, 23, () =>
            {
                for (int g = 0; g < Save.dealStock.Length; g++) Save.dealStock[g] -= (Save.dealStock[g] + 1) / 2;
                Save.homeHeat = Mathf.Max(0, Save.homeHeat - 45);
                Hud.CloseModal();
                Toast("You flushed half your stash. The officers look around, find nothing, and leave.");
            });
            Ui.Place((RectTransform)flush.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(400, 74));
            var quiet = Hud.Pill(body, "Stay quiet", new Color(1, 1, 1, 0.14f), Color.white, 23, () =>
            {
                Hud.CloseModal();
                if (UnityEngine.Random.value < 0.5f) { Save.homeHeat = Mathf.Max(0, Save.homeHeat - 25); Toast("They knock again... then walk back to the cruiser. That was close."); }
                else
                {
                    for (int g = 0; g < Save.dealStock.Length; g++) Save.dealStock[g] = Save.stash ? Save.dealStock[g] * 2 / 3 : 0;
                    Save.billsDue += 800;
                    Save.homeHeat = 20;
                    Save.heat = Mathf.Min(100, Save.heat + 15);
                    Toast("They came back with a warrant. Your home stash is gone and an $800 fine is on your bills.", true);
                }
            });
            Ui.Place((RectTransform)quiet.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(300, 74));
        }

        // ---------- Screenshot tour ----------

        IEnumerator StashShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.day = 4; Save.minute = 22 * 60;
            Save.money = 30000; Save.dirty = 2400; Save.dealOn = true; Save.heat = 30; Save.homeHeat = 40;
            Save.dealSales = 40;
            Save.dealStock = new[] { 6, 3, 2, 5, 2, 1, 0, 0, 0 };
            NightTick(0);
            You.Place(vicThing.Stand, 180);
            OpenVic();
            yield return snap("160-vic-six", 1.2f);
            Hud.CloseModal();
            You.Place(Home.FrontDoor + new Vector3(0, 0, 1.4f), 180);
            Cam(DoorStep + new Vector3(0, 1, 0), 15, 30, 8f);
            StashTick();
            yield return snap("161-stash-strip", 1.5f);
            OpenStash();
            yield return snap("162-stash-app", 1.0f);
            Hud.CloseModal();
            SpawnDoorBuyer("Remy", false);
            You.Place(doorThing.Stand, 180);
            yield return snap("163-door-buyer", 2.5f);
            ClearDoorBuyer();
            NewBuyer();
            OpenMessages();
            yield return snap("164-come-over", 1.0f);
            Hud.CloseModal();
            ClearBuyer();
            Save.homeHeat = 80;
            PoliceKnock();
            yield return snap("165-police-knock", 1.0f);
            Hud.CloseModal();
            Save.dealOn = false; Save.heat = 0; Save.homeHeat = 0; Save.dirty = 0; Save.dealSales = 0;
            Save.dealStock = new int[9];
            NightTick(0);
        }
    }
}
