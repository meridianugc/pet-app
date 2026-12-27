using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Something moving the street market for a few days.
    [Serializable]
    public class MktEvent
    {
        public int kind, district = -1, good = -1, start, until;
        public float mult = 1;
    }

    /// A buyer who saved your number, or one of the big-money VIPs.
    [Serializable]
    public class Client
    {
        public string name;
        public int fav, deals, lastDay = -1, seed, vip = -1, misses;
        public float loyalty = 20;
        public bool gone;
    }

    /// Dealer game, part 1: the market. Street prices move every day in every district (and
    /// every city), events shove them around, your product has a quality rating and your own
    /// brand, and buyers become regulars, plus four VIPs who order big. All in-game fiction.
    public partial class Life
    {
        // ---------- Prices ----------

        /// The nearest buyer district to a spot (the same places bulk orders come from).
        int District(Vector3 at)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < Markets.Count; i++) { float d = Flat(Markets[i].At - at).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            return best;
        }

        /// How a district's price for a product sits against normal on a given day.
        float DayMult(int g, int d, int day)
        {
            float p1 = (g * 1.7f + d * 2.9f) % 6.283f, p2 = (g * 3.1f + d * 0.7f) % 6.283f;
            float m = 1 + 0.12f * Mathf.Sin(day * 0.9f + p1) + 0.07f * Mathf.Sin(day * 2.3f + p2);
            foreach (var e in Save.mktEvents)
                if (day >= e.start && day <= e.until && (e.district < 0 || e.district == d) && (e.good < 0 || e.good == g)) m *= e.mult;
            return Mathf.Clamp(m, 0.55f, 1.8f);
        }

        float Stars(int g) => Save.quality == null || g >= Save.quality.Length || Save.quality[g] <= 0 ? 2 : Save.quality[g];
        float QualMult(int g) => 0.8f + 0.1f * Stars(g);
        /// Up to 25% more on every sale at full reputation, for you and everyone who sells for you.
        float BrandMult => string.IsNullOrEmpty(Save.brandName) ? 1 : 1 + Save.brandRep / 400f;
        int BrandPct => Mathf.RoundToInt((BrandMult - 1) * 100);

        /// What a bag goes for on the street right here, today, at your product's quality.
        int StreetPrice(int g, Vector3 at) => Mathf.RoundToInt(Goods[g].sell * DayMult(g, District(at), Save.day) * QualMult(g) * BrandMult);

        /// New stock mixes into the stash: its stars average with what's already there.
        void AddQuality(int g, int qty, float stars)
        {
            if (Save.quality == null || Save.quality.Length < Goods.Length) { var q = new float[Goods.Length]; if (Save.quality != null) Array.Copy(Save.quality, q, Save.quality.Length); Save.quality = q; }
            int had = Mathf.Max(0, Save.dealStock[g] - qty);
            Save.quality[g] = had + qty <= 0 ? stars : (Stars(g) * had + stars * qty) / (had + qty);
        }

        static readonly string[] EventNames = { "Crackdown", "Flooded", "Dry spell", "Party weekend", "Big game night", "Knock-offs" };

        void MarketNewDay()
        {
            if (!Save.dealOn) return;
            Save.mktEvents.RemoveAll(e => e.until < Save.day - 8);
            Save.brandRep = Mathf.Max(0, Save.brandRep - 1.5f);   // the street forgets you if nothing's moving
            if (UnityEngine.Random.value < 0.6f) NewMarketEvent();
            ClientsNewDay();
        }

        void NewMarketEvent()
        {
            int kind = UnityEngine.Random.Range(0, string.IsNullOrEmpty(Save.brandName) || Save.brandRep < 10 ? 5 : 6);
            int d = UnityEngine.Random.Range(0, Markets.Count), g = UnityEngine.Random.Range(0, Goods.Length);
            var e = new MktEvent { kind = kind, start = Save.day, until = Save.day + UnityEngine.Random.Range(1, 4) };
            string text;
            switch (kind)
            {
                case 0: e.district = d; e.mult = 1.3f; text = "Police crackdown around " + Markets[d].Place + ". Prices there are up 30%, and so are the odds of a bust."; break;
                case 1: e.good = g; e.mult = 0.75f; text = "A rival crew is flooding the city with cheap " + Goods[g].name.ToLower() + ". Prices dropped 25% everywhere."; break;
                case 2: e.good = g; e.mult = 1.4f; text = "Nobody can get " + Goods[g].name.ToLower() + " right now. It sells for 40% more everywhere."; break;
                case 3: e.district = d; e.good = 2; e.mult = 1.3f; text = "Party weekend at " + Markets[d].Place + ". Molly sells for 30% more there."; break;
                case 4: e.district = d; e.good = 4; e.mult = 1.35f; text = "Big game night near " + Markets[d].Place + ". Cocaine sells for 35% more there."; break;
                default: e.mult = 1; text = "Someone's selling fake " + Save.brandName + " bags. Your brand took a hit."; Save.brandRep = Mathf.Max(0, Save.brandRep - 10); break;
            }
            Save.mktEvents.Add(e);
            if (!Shooting) Notify("mkt" + Save.day, "Street news", text, "Market", () => OpenMarket(0), 6);
        }

        bool Crackdown(Vector3 at)
        {
            int d = District(at);
            foreach (var e in Save.mktEvents) if (e.kind == 0 && e.district == d && Save.day >= e.start && Save.day <= e.until) return true;
            return false;
        }

        /// After any sale, yours or your crew's, bulk or bags: your brand's name gets around.
        /// 3-star product builds it, 4 and 5 stars build it fast, 2-star (Vic's) knocks it down.
        /// Selling hand to hand counts most (weight 4); crew and bulk bags count a little each.
        void BrandSold(int g, int qty, float weight = 1f)
        {
            if (string.IsNullOrEmpty(Save.brandName) || qty <= 0) return;
            float before = Save.brandRep;
            Save.brandRep = Mathf.Clamp(Save.brandRep + Mathf.Min(6f, qty * 0.01f * weight * (Stars(g) - 2.2f)), 0, 100);
            int step = Mathf.FloorToInt(Save.brandRep / 10f);
            if (step > Mathf.FloorToInt(before / 10f) && !Shooting)
                Toast(Save.brandName + " is getting known: reputation " + step * 10 + "%. Every sale now pays " + BrandPct + "% more.");
        }

        // ---------- Regulars and VIPs ----------

        static readonly (string name, string title, string model, int fav, string perk)[] Vips =
        {
            ("Marcus Reign", "Pro linebacker", "Suit_Male", 4, "Talks you up: your brand's name spreads every day."),
            ("Celia Voss", "Private banker", "Suit_Female", 7, "Cleans $2,000 of your dirty cash a day."),
            ("Dante Royce", "Club owner", "OldClassy_Male", 2, "Lets you lie low in his back room: heat drops faster."),
            ("Noor Kassim", "Tech founder", "Casual3_Female", 8, "Pays 60% over the street, not 40%."),
        };
        const int MaxClients = 10;
        int buyerClient = -1;

        int PickClient()
        {
            if (Save.clients.Count == 0 || UnityEngine.Random.value > 0.5f) return -1;
            var live = new List<int>();
            for (int i = 0; i < Save.clients.Count; i++) if (!Save.clients[i].gone && Save.clients[i].vip < 0) live.Add(i);
            return live.Count == 0 ? -1 : live[UnityEngine.Random.Range(0, live.Count)];
        }

        float ClientTip(int c) => c < 0 ? 1 : 1 + Save.clients[c].loyalty / 400f;

        void AfterStreetDeal(int g, int qty, string who)
        {
            BrandSold(g, qty, 4f);
            if (buyerClient >= 0 && buyerClient < Save.clients.Count)
            {
                var c = Save.clients[buyerClient];
                c.loyalty = Mathf.Min(100, c.loyalty + 8); c.deals++; c.lastDay = Save.day; c.misses = 0;
                if (c.loyalty >= 100 && c.deals == 10) Toast(c.name + " is your best customer now. Bigger tips.");
            }
            else if (!string.IsNullOrEmpty(who) && Save.clients.FindAll(x => !x.gone && x.vip < 0).Count < MaxClients && !Save.clients.Exists(x => x.name == who) && UnityEngine.Random.value < 0.4f)
            {
                Save.clients.Add(new Client { name = who, fav = g, deals = 1, lastDay = Save.day, seed = UnityEngine.Random.Range(0, 9999) });
                Toast(who + " saved your number. They'll be back for more " + Goods[g].name.ToLower() + ".");
            }
            buyerClient = -1;
        }

        void ClientSnubbed()
        {
            if (buyerClient < 0 || buyerClient >= Save.clients.Count) return;
            var c = Save.clients[buyerClient];
            c.loyalty -= 12; c.misses++;
            if (c.loyalty <= 0 || c.misses >= 3) { c.gone = true; Notify("gone" + c.name, c.name, "\"Found someone who actually shows up.\" " + c.name + " deleted your number.", null, null, 5); }
            buyerClient = -1;
        }

        void ClientsNewDay()
        {
            foreach (var c in Save.clients)
            {
                if (c.gone) continue;
                if (c.vip >= 0 && c.loyalty >= 60)
                {
                    if (c.vip == 0) Save.brandRep = Mathf.Min(100, Save.brandRep + 1);
                    if (c.vip == 1 && Save.dirty > 0) { int n = Mathf.Min(2000, Save.dirty); Save.dirty -= n; Save.money += n; }
                    if (c.vip == 2) Save.heat = Mathf.Max(0, Save.heat - 3);
                }
                if (c.vip < 0 && c.lastDay >= 0 && Save.day - c.lastDay > 5) c.loyalty = Mathf.Max(1, c.loyalty - 3);
            }
            // VIPs find you once you hold a block.
            if (DealRank >= 2)
                for (int v = 0; v < Vips.Length; v++)
                    if (!Save.clients.Exists(c => c.vip == v) && UnityEngine.Random.value < 0.25f)
                    {
                        Save.clients.Add(new Client { name = Vips[v].name, fav = Vips[v].fav, vip = v, seed = 7000 + v, loyalty = 30 });
                        if (!Shooting) Notify("vipnew" + v, Vips[v].name, "\"A friend gave me your number. I pay well and I like it quiet.\" " + Vips[v].title + ", a VIP client.", "Clients", () => OpenMarket(1), 6);
                        break;
                    }
            vipAsked = false;
        }

        bool vipAsked;
        float vipClock;
        Avatar vipBody;
        Thing vipThing;
        int vipNow = -1, vipGood, vipQty, vipPay;
        float vipUntil;

        /// Runs every frame: now and then a VIP texts for a big, quiet order.
        void ClientsTick()
        {
            if (!Save.dealOn || PartnerAround || Shooting) return;
            if (vipBody != null && Time.time > vipUntil)
            {
                var c = Save.clients.Find(x => x.vip == vipNow);
                if (c != null) { c.misses++; c.loyalty -= 15; if (c.misses >= 2) { c.gone = true; Notify("vipgone" + vipNow, c.name, "\"I don't wait twice.\" " + c.name + " found someone else.", null, null, 5); } }
                ClearVip();
                return;
            }
            if (vipBody != null || vipAsked) return;
            vipClock += Time.deltaTime;
            if (vipClock < 240) return;
            vipClock = 0;
            var vips = Save.clients.FindAll(x => x.vip >= 0 && !x.gone);
            if (vips.Count == 0) return;
            var who = vips[UnityEngine.Random.Range(0, vips.Count)];
            int g = who.fav;
            if (GoodLocked(g)) for (g = 4; g >= 0 && GoodLocked(g); g--) { }
            if (g < 0 || Save.dealStock[g] < 10) return;
            vipAsked = true;
            SpawnVip(who, g, Mathf.Min(Save.dealStock[g], UnityEngine.Random.Range(1, 5) * 10));
        }

        void SpawnVip(Client c, int g, int qty)
        {
            var v = Vips[c.vip];
            var m = Markets[c.vip == 1 ? 2 : c.vip == 3 ? 4 : Mathf.Min(Markets.Count - 1, 3)];
            vipNow = c.vip; vipGood = g; vipQty = qty;
            vipPay = Mathf.RoundToInt(qty * StreetPrice(g, m.At) * (c.vip == 3 && c.loyalty >= 60 ? 1.6f : 1.4f));
            vipUntil = Time.time + 480;
            var at = m.At;
            vipBody = Avatar.Spawn(Town.transform, v.model, c.vip % 6, c.vip * 2 % 8, 1, 0, c.name);
            vipBody.transform.position = at;
            vipBody.Play("idle", false, true);
            var col = vipBody.gameObject.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.4f;
            vipThing = vipBody.gameObject.AddComponent<Thing>();
            vipThing.Id = "vip"; vipThing.Title = c.name;
            vipThing.Stand = at + new Vector3(1.1f, 0, 0); vipThing.Face = 270;
            vipBody.transform.rotation = Quaternion.Euler(0, 90, 0);
            vipThing.Add(new Act { Name = "Hand over " + qty + " " + Goods[g].name.ToLower() + " · $" + vipPay.ToString("N0"), Minutes = 8, Anim = "pickup", Loop = false, Line = "Discreet, like you asked.", Blocked = s => s.wanted > 0 ? "Not with the police after you" : null, OnDone = l => l.VipDeal() });
            Notify("vip" + Save.day + c.vip, c.name, "\"" + qty + " " + Goods[g].name.ToLower() + ". " + m.Place + ". Don't keep me waiting.\"  $" + vipPay.ToString("N0"), "Take me there", () => SetWaypoint(at, c.name), 8, () => vipBody != null);
        }

        void VipDeal()
        {
            var c = Save.clients.Find(x => x.vip == vipNow);
            if (Save.dealStock[vipGood] < vipQty) { Toast("You're short. " + (c?.name ?? "They") + " is not impressed.", true); if (c != null) c.loyalty -= 10; ClearVip(); return; }
            Save.dealStock[vipGood] -= vipQty;
            DirtyEarn(vipPay);
            Save.dealSales += vipQty;
            Save.heat = Mathf.Min(100, Save.heat + 3);
            BrandSold(vipGood, vipQty, 4f);
            if (c != null)
            {
                c.loyalty = Mathf.Min(100, c.loyalty + 12); c.deals++; c.lastDay = Save.day; c.misses = 0;
                if (c.loyalty >= 60 && c.loyalty - 12 < 60) Toast(c.name + " trusts you now. Perk: " + Vips[c.vip].perk);
            }
            if (vipBody != null) NpcLine(vipBody, "Pleasure. I'll be in touch.");
            Sfx("jingle_money", 0.6f);
            Toast("VIP deal done. +$" + vipPay.ToString("N0") + " dirty.");
            var b = vipBody; vipBody = null; vipThing = null; vipNow = -1;
            if (b != null) Destroy(b.gameObject, 2.5f);
            if (!Shooting) Save.Write();
        }

        void ClearVip()
        {
            if (vipBody != null) Destroy(vipBody.gameObject);
            vipBody = null; vipThing = null; vipNow = -1;
        }

        // ---------- The Market app ----------

        int marketTab;

        void OpenMarket(int tab)
        {
            marketTab = tab;
            if (tab == 4) { OpenKingpin(); return; }
            Hud.OpenModal("Market", new Vector2(1400, 750), out var all);
            string[] tabs = { "Prices", "Clients", "Brand", "Case", "Kingpin" };
            string[] icons = { "chart-increasing", "busts-in-silhouette", "label", "detective", "crown" };
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                bool cur = tab == i;
                var c = Hud.Card(tabs[i], all, cur ? new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, 0.3f) : new Color(1, 1, 1, 0.07f));
                Ui.Place(c.rectTransform, TopLeft, TopLeft, new Vector2(0, -i * 127), new Vector2(150, 118));
                Hud.Art(c.transform, ActIcons.Art(icons[i]), new Vector2(0, 14), 64);
                var t = Ui.Label("Tab", c.transform, tabs[i], 21, cur ? Color.white : Hud.Muted, true);
                Hud.Fit(t, 12);
                Ui.Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(142, 28));
                if (!cur) c.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.5f); Hud.CloseModal(); OpenMarket(k); });
            }
            // What you picked, to the right of the tabs. Brand and Case are drawn for a narrower page, so they sit in the middle.
            float wide = tab < 2 ? 1162 : 652; var body = Ui.Rect("Page", all); Ui.Place(body, TopLeft, TopLeft, new Vector2(170 + (1162 - wide) / 2, 94), new Vector2(wide, 724));
            if (tab == 0) PricesTab(body);
            else if (tab == 1) ClientsTab(body);
            else if (tab == 2) BrandTab(body);
            else CaseTab(body);
        }

        void PricesTab(RectTransform body)
        {
            var me = You.transform.position;
            int d = District(me);
            var head = Ui.Label("Here", body, "Prices near " + Markets[d].Place + (Crackdown(me) ? "  ·  crackdown!" : ""), 20, Crackdown(me) ? Hud.Coral : Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(head.rectTransform, TopLeft, TopLeft, new Vector2(0, -94), new Vector2(640, 28));
            const float cw = 379, ch = 150;
            for (int g = 0; g < Goods.Length; g++)
            {
                int k = g;
                bool locked = GoodLocked(g);
                float x = g % 3 * (cw + 12), y = 126 + g / 3 * (ch + 10);
                int now = StreetPrice(g, me);
                float today = DayMult(g, d, Save.day), yday = DayMult(g, d, Save.day - 1);
                int pct = Mathf.RoundToInt((today / yday - 1) * 100);
                var c = Hud.Card(Goods[g].name, body, new Color(1, 1, 1, locked ? 0.03f : 0.08f));
                Ui.Place(c.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(cw, ch));
                Hud.Art(c.transform, ActIcons.Card(Goods[g].name, "stash"), new Vector2(-cw / 2 + 36, ch / 2 - 36), 54).color = new Color(1, 1, 1, locked ? 0.3f : 1);
                var n = Ui.Label("Name", c.transform, Goods[g].name, 18, locked ? Hud.Muted : Color.white, true, TextAnchor.UpperLeft);
                Ui.Place(n.rectTransform, TopLeft, TopLeft, new Vector2(72, -10), new Vector2(cw - 78, 24));
                var p = Ui.Label("Price", c.transform, locked ? "Locked" : "$" + now.ToString("N0"), 24, locked ? Hud.Muted : Hud.Gold, true, TextAnchor.UpperLeft);
                Hud.Fit(p, 14);
                Ui.Place(p.rectTransform, TopLeft, TopLeft, new Vector2(72, -34), new Vector2(cw - 78, 30));
                if (!locked)
                {
                    var a = Ui.Label("Move", c.transform, (pct >= 0 ? "▲ " : "▼ ") + Mathf.Abs(pct) + "%", 17, pct >= 0 ? Hud.Mint : Hud.Coral, true, TextAnchor.UpperLeft);
                    Ui.Place(a.rectTransform, TopLeft, TopLeft, new Vector2(72, -64), new Vector2(cw - 78, 22));
                    // A week of prices as little bars.
                    for (int i = 0; i < 7; i++)
                    {
                        float m = DayMult(g, d, Save.day - 6 + i);
                        float h = Mathf.Clamp((m - 0.7f) / 0.6f, 0.12f, 1) * 46;
                        var bar = Ui.Panel("Day", c.transform, i == 6 ? Hud.Gold : new Color(1, 1, 1, 0.35f), false, 0f);
                        bar.raycastTarget = false;
                        Ui.Place(bar.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14 + i * 38, 12), new Vector2(28, h));
                    }
                    var stars = Ui.Label("Stars", c.transform, new string('★', Mathf.RoundToInt(Stars(g))), 15, Hud.Gold, true, TextAnchor.UpperRight);
                    Ui.Place(stars.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-10, 10), new Vector2(80, 20));
                    c.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_select_003", 0.5f); WhereToSell(k); });
                }
            }
            float ey = 126 + 3 * (ch + 10) + 4;
            int shown = 0;
            foreach (var e in Save.mktEvents)
            {
                if (Save.day < e.start || Save.day > e.until || e.kind == 5 || shown >= 3) continue;
                string icon = e.kind == 0 ? "police-car-light" : e.kind == 1 ? "chart-decreasing" : e.kind == 2 ? "desert" : e.kind == 3 ? "party-popper" : "stadium";
                string what = EventNames[e.kind] + ": " + (e.good >= 0 ? Goods[e.good].name : "everything") + (e.district >= 0 ? " at " + Markets[e.district].Place : " everywhere") + " " + (e.mult >= 1 ? "+" : "") + Mathf.RoundToInt((e.mult - 1) * 100) + "%";
                PicLine(body, new Vector2(0, -ey - shown * 34), 640, ActIcons.Art(icon) != null ? icon : "newspaper", what, 17, e.mult >= 1 ? Hud.Mint : Hud.Coral);
                shown++;
            }
            if (shown == 0) PicLine(body, new Vector2(0, -ey), 640, "newspaper", "Quiet day on the street. Tap a product to see where it sells best.", 17, Hud.Muted);
        }

        /// Every district's price for one product, best first, on the dial. Pick one to drive there.
        void WhereToSell(int g)
        {
            var rows = new List<(int d, int price)>();
            for (int d = 0; d < Markets.Count; d++) rows.Add((d, StreetPrice(g, Markets[d].At)));
            rows.Sort((a, b) => b.price.CompareTo(a.price));
            var items = new List<RadialDial.Item>();
            foreach (var (d, price) in rows)
            {
                var m = Markets[d];
                int dd = d;
                items.Add(new RadialDial.Item
                {
                    Label = m.Place, Tag = "$" + price.ToString("N0"), Icon = m.FarCity ? "airplane" : Crackdown(m.At) ? "police-car-light" : "round-pushpin",
                    Sub = m.Crew + (m.FarCity ? " in " + m.City : "") + (CornerOf(m) != null ? ". Your corner" + (CornerOf(m).dealer != "" ? ", " + CornerOf(m).dealer + " working it" : "") : ". Buyers hang out here") + (Crackdown(m.At) ? ". Crackdown: high prices, more busts" : ""),
                    Pick = () => { Hud.CloseModal(); SetWaypoint(Markets[dd].At, m.Place); }
                });
            }
            Hud.OpenDial(Goods[g].name + " · where it sells best", items, new RadialDial.Options { Text = "Today's street price for " + Goods[g].name.ToLower() + " in every district, best first. Pick one to set a waypoint: buyers hang out at every spot, and you can claim it as your corner." });
        }

        void ClientsTab(RectTransform body)
        {
            var list = Save.clients.FindAll(c => !c.gone);
            list.Sort((a, b) => (b.vip >= 0 ? 1000 : 0) + (int)b.loyalty - ((a.vip >= 0 ? 1000 : 0) + (int)a.loyalty));
            if (list.Count == 0)
            {
                PicLine(body, new Vector2(0, -110), 640, "busts-in-silhouette", "No regulars yet. Buyers you treat well save your number.", 18, Hud.Muted);
                if (DealRank < 2) PicLine(body, new Vector2(0, -150), 640, "crown", "VIPs find you once you own a block.", 18, Hud.Muted);
                return;
            }
            const float cw = 379, ch = 136;
            for (int i = 0; i < list.Count && i < 12; i++)
            {
                var c = list[i];
                float x = i % 3 * (cw + 12), y = 100 + i / 3 * (ch + 12);
                var card = Hud.Card(c.name, body, c.vip >= 0 ? new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, 0.18f) : new Color(1, 1, 1, 0.08f));
                Ui.Place(card.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(cw, ch));
                var dot = Ui.Panel("Face", card.transform, Shapes.Hex(c.vip >= 0 ? "#C9962E" : "#3D5A80"), true);
                dot.raycastTarget = false;
                Ui.Place(dot.rectTransform, TopLeft, TopLeft, new Vector2(12, -18), new Vector2(100, 100));
                FacePhoto(dot, ClientPerson(c), 100);
                var n = Ui.Label("Name", card.transform, c.name, 23, Color.white, true, TextAnchor.UpperLeft);
                Hud.Fit(n, 12);
                Ui.Place(n.rectTransform, TopLeft, TopLeft, new Vector2(126, -14), new Vector2(172, 30));
                var t = Ui.Label("Title", card.transform, c.vip >= 0 ? Vips[c.vip].title : c.deals + " deals", 15, c.vip >= 0 ? Hud.Gold : Hud.Muted, true, TextAnchor.UpperLeft);
                Ui.Place(t.rectTransform, TopLeft, TopLeft, new Vector2(126, -46), new Vector2(172, 24));
                MiniBar(card.transform, 126, 82, 172, c.loyalty >= 60 && c.vip >= 0 ? "Trusts you" : "Loyalty", c.loyalty / 100f);
                Hud.Art(card.transform, ActIcons.Card(Goods[c.fav].name, "stash"), new Vector2(cw / 2 - 34, 10), 50);
                var cc = c;
                card.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_select_003", 0.5f); ClientDial(cc); });
            }
        }

        People.Person ClientPerson(Client c)
        {
            int s = Mathf.Abs(c.seed);
            bool her = c.vip >= 0 ? Vips[c.vip].model.Contains("Female") : s % 2 == 0;
            string[] looks = her ? new[] { "Casual2_Female", "Casual3_Female" } : new[] { "Casual2_Male", "Casual3_Male", "Casual_Male" };
            return new People.Person
            {
                Id = "client" + s, Name = c.name, Color = c.vip >= 0 ? "#C9962E" : "#3D5A80", Model = c.vip >= 0 ? Vips[c.vip].model : looks[s % looks.Length],
                Skin = s / 3 % Avatar.SkinTones.Length, Hair = s / 7 % Avatar.HairColors.Length, Top = s / 11 % Avatar.TopColors.Length, Bottom = s / 13 % Avatar.BottomColors.Length,
            };
        }

        void ClientDial(Client c)
        {
            var items = new List<RadialDial.Item>();
            bool can = buyer == null && c.vip < 0 && Save.dealStock[c.fav] > 0 && !BulkOnly(c.fav);
            if (c.vip < 0)
                items.Add(new RadialDial.Item { Label = "Text: come buy", Icon = "mobile-phone", Sub = can ? "They'll meet you for some " + Goods[c.fav].name.ToLower() + " right away" : buyer != null ? "You're already meeting someone" : "You're out of " + Goods[c.fav].name.ToLower(), Enabled = can, Pick = () => { Hud.CloseModal(); CallClient(c); } });
            else
            {
                int vg = c.fav;
                if (GoodLocked(vg)) for (vg = 4; vg >= 0 && GoodLocked(vg); vg--) { }
                bool vcan = vg >= 0 && vipBody == null && Save.dealStock[vg] >= 10;
                var cc0 = c; int vgg = vg;
                items.Add(new RadialDial.Item { Label = "Offer a deal", Icon = "mobile-phone", Sub = vipBody != null ? "You already have a VIP deal waiting" : vcan ? "They pick a spot and wait for you. Bring " + Goods[vg].name.ToLower() : "Need at least 10 " + (vg >= 0 ? Goods[vg].name.ToLower() : "product") + " in your stash", Enabled = vcan, Pick = () => { Hud.CloseModal(); vipAsked = true; SpawnVip(cc0, vgg, Mathf.Min(Save.dealStock[vgg], UnityEngine.Random.Range(1, 5) * 10)); } });
                items.Add(new RadialDial.Item { Label = "Their perk", Icon = "crown", Sub = Vips[c.vip].perk + (c.loyalty >= 60 ? " (on)" : " Unlocks at 60% trust."), Enabled = false });
            }
            items.Add(new RadialDial.Item { Label = "Cut them off", Icon = "cross-mark", Sub = "Delete " + c.name + "'s number", Pick = () => { c.gone = true; Toast("You deleted " + c.name + "'s number."); Hud.CloseModal(); OpenMarket(1); } });
            Hud.OpenDial(c.name, items, new RadialDial.Options { Text = (c.vip >= 0 ? Vips[c.vip].title + ". " : "") + "Loves " + Goods[c.fav].name.ToLower() + ". " + c.deals + " deals, loyalty " + Mathf.RoundToInt(c.loyalty) + "%." });
        }

        void CallClient(Client c)
        {
            int i = Save.clients.IndexOf(c);
            if (i < 0) return;
            forcedClient = i;
            NewBuyer();
            forcedClient = -1;
        }

        int forcedClient = -1;

        // ---------- Your brand ----------

        static readonly string[] BrandIdeas = { "Blue Comet", "Gold Crown", "Night Owl", "Red Scorpion", "Silver Fox", "Black Lotus", "Thunder", "Royal Flush", "Ghost", "Diamond Dog", "Neon Tiger", "Velvet Hammer" };
        static readonly string[] BrandColors = { "#2D6CDF", "#C9A227", "#E5484D", "#3DDC97", "#8E6CDE", "#FF8A3D", "#E9E4DA", "#1B1B22" };

        void BrandTab(RectTransform body)
        {
            bool has = !string.IsNullOrEmpty(Save.brandName);
            var stamp = Ui.Panel("Stamp", body, Shapes.Hex(BrandColors[Mathf.Clamp(Save.brandColor, 0, BrandColors.Length - 1)]), false, 3f);
            Ui.Place(stamp.rectTransform, TopLeft, TopLeft, new Vector2(150, -104), new Vector2(340, 150));
            Hud.Art(stamp.transform, ActIcons.Art("label"), new Vector2(0, 26), 64);
            var bn = Ui.Label("Brand", stamp.transform, has ? Save.brandName.ToUpperInvariant() : "NO BRAND YET", 30, Save.brandColor == 6 ? Hud.Ink : Color.white, true);
            Hud.Fit(bn, 16);
            Ui.Place(bn.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(320, 44));
            MiniBar(body, 150, 270, 340, "Street reputation " + Mathf.RoundToInt(Save.brandRep) + "%  ·  +" + BrandPct + "% on every sale, crew and bulk too", Save.brandRep / 100f);
            // Quality of each product in your stash.
            for (int g = 0; g < Goods.Length; g++)
            {
                float x = g % 3 * 216, y = 318 + g / 3 * 62;
                var row = Ui.Panel("Quality", body, new Color(1, 1, 1, GoodLocked(g) ? 0.03f : 0.07f), false, 2f);
                row.raycastTarget = false;
                Ui.Place(row.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(204, 54));
                Hud.Art(row.transform, ActIcons.Card(Goods[g].name, "stash"), new Vector2(-76, 0), 42);
                var s = Ui.Label("Stars", row.transform, new string('★', Mathf.RoundToInt(Stars(g))) + new string('☆', 5 - Mathf.RoundToInt(Stars(g))), 20, Hud.Gold, true, TextAnchor.MiddleLeft);
                Ui.Place(s.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(52, 0), new Vector2(150, 30));
            }
            PicLine(body, new Vector2(0, -514), 640, "star", has ? "Every bag sold at 3 stars or better builds reputation, 2-star (Vic's) hurts it, and it fades a little each day nothing moves. Planes bring 3 stars, 4 once Los Halcones trust you; cook up to 5." : "Name your brand to start building reputation. Every sale at 3 stars or better grows it, up to 25% more on every sale.", 16, Hud.Muted);
            var name = Hud.Pill(body, has ? "Rename" : "Name your brand", Hud.Mint, Hud.Ink, 22, OpenBrandName);
            Ui.Place((RectTransform)name.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(316, 66));
            var color = Hud.Pill(body, "Stamp color", new Color(1, 1, 1, 0.14f), Color.white, 22, BrandColorDial);
            Ui.Place((RectTransform)color.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(316, 66));
        }

        void OpenBrandName()
        {
            var card = Hud.OpenModal("Name your brand", new Vector2(700, 520), out var body);
            card.GetComponent<Image>().color = PhoneBg;
            var field = Ui.Panel("Field", body, new Color(1, 1, 1, 0.1f), false, 2f);
            Ui.Place(field.rectTransform, TopLeft, TopLeft, new Vector2(0, 0), new Vector2(440, 70));
            var text = Ui.Label("Text", field.transform, "", 32, Color.white, true, TextAnchor.MiddleLeft);
            text.raycastTarget = true;
            Ui.Stretch(text.rectTransform, 20, 20, 4, 4);
            var hint = Ui.Label("Hint", field.transform, "Type a name", 28, new Color(1, 1, 1, 0.35f), false, TextAnchor.MiddleLeft);
            Ui.Stretch(hint.rectTransform, 20, 20, 4, 4);
            var input = field.gameObject.AddComponent<InputField>();
            input.textComponent = text; input.placeholder = hint; input.characterLimit = 18;
            input.text = Save.brandName ?? "";
            var save = Hud.Pill(body, "Stamp it", Hud.Mint, Hud.Ink, 24, () => SetBrand(input.text));
            Ui.Place((RectTransform)save.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(190, 70));
            var or = Ui.Label("Or", body, "Or pick one:", 19, Hud.Muted, true, TextAnchor.UpperLeft);
            Ui.Place(or.rectTransform, TopLeft, TopLeft, new Vector2(0, -88), new Vector2(400, 26));
            for (int i = 0; i < BrandIdeas.Length; i++)
            {
                string idea = BrandIdeas[i];
                var b = Hud.Pill(body, idea, new Color(1, 1, 1, 0.12f), Color.white, 19, () => SetBrand(idea));
                Ui.Place((RectTransform)b.transform, TopLeft, TopLeft, new Vector2(i % 3 * 214, -122 - i / 3 * 66), new Vector2(204, 56));
            }
        }

        void SetBrand(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length < 2) { Sfx("ui_error_004", 0.4f); Toast("Give it a name first.", true); return; }
            Save.brandName = name;
            Sfx("jingle_skill", 0.6f);
            Toast("Every bag you sell is stamped \"" + name + "\" now. Good product makes the name worth more.");
            if (!Shooting) Save.Write();
            Hud.CloseModal(); OpenMarket(2);
        }

        void BrandColorDial()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < BrandColors.Length; i++)
            {
                int k = i;
                items.Add(new RadialDial.Item { Label = "Stamp", Swatch = Shapes.Hex(BrandColors[i]), Current = Save.brandColor == i, Pick = () => { Save.brandColor = k; Hud.CloseModal(); OpenMarket(2); } });
            }
            Hud.OpenDial("Stamp color", items);
        }

        // ---------- Screenshot tour ----------

        IEnumerator MarketShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            Save.day = 14; Save.minute = 21 * 60;
            Save.money = 60000; Save.dirty = 250000; Save.dealOn = true; Save.dealSales = 900; Save.stash = true; Save.cartel = true;
            Save.turf = new[] { 1, 1, 1, 1, 1, 1 };
            Save.dealStock = new[] { 30, 10, 40, 15, 40, 25, 60, 20, 5 };
            Save.quality = new float[] { 2, 2, 3, 2, 3, 2, 4.6f, 3, 3 };
            Save.mktEvents.Clear();
            Save.mktEvents.Add(new MktEvent { kind = 0, district = 0, mult = 1.3f, start = 14, until = 15 });
            Save.mktEvents.Add(new MktEvent { kind = 2, good = 6, mult = 1.4f, start = 13, until = 15 });
            Save.mktEvents.Add(new MktEvent { kind = 3, district = 5, good = 2, mult = 1.3f, start = 14, until = 16 });
            Save.brandName = "Blue Comet"; Save.brandColor = 0; Save.brandRep = 42;
            Save.clients.Clear();
            Save.clients.Add(new Client { name = "Jax", fav = 2, deals = 11, loyalty = 88, seed = 12 });
            Save.clients.Add(new Client { name = "Mags", fav = 0, deals = 4, loyalty = 46, seed = 31 });
            Save.clients.Add(new Client { name = "Celia Voss", fav = 7, deals = 3, loyalty = 64, seed = 7001, vip = 1 });
            Save.clients.Add(new Client { name = "Marcus Reign", fav = 4, deals = 1, loyalty = 30, seed = 7000, vip = 0 });
            OpenPhone();
            yield return snap("699-phone-market-app", 1.2f);
            Hud.CloseModal();
            OpenMarket(0);
            yield return snap("700-market-prices", 1.5f);
            Hud.CloseModal();
            WhereToSell(6);
            yield return snap("701-where-to-sell", 1.5f);
            Hud.CloseModal();
            OpenMarket(1);
            yield return snap("702-clients", 2.5f);
            Hud.CloseModal();
            OpenMarket(2);
            yield return snap("703-brand", 1.5f);
            Hud.CloseModal();
            OpenBrandName();
            yield return snap("704-brand-name", 1.2f);
            Hud.CloseModal();
            var c = Save.clients[2];
            SpawnVip(c, 7, 30);
            You.Place(vipThing.Stand + new Vector3(1.4f, 0, 0), 270);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = vipBody.transform.position + Vector3.up; Rig.Yaw = 200; Rig.Pitch = 16; Rig.Distance = 6;
            yield return snap("705-vip", 2.5f);
            ClearVip();
            Save.clients.Clear(); Save.mktEvents.Clear(); Save.brandName = ""; Save.brandRep = 0;
            Save.dealOn = false; Save.stash = false; Save.cartel = false; Save.dealStock = new int[9]; Save.dirty = 0; Save.turf = new int[6];
        }
    }
}
