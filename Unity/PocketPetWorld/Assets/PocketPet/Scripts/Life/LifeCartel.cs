using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// A weekly wholesale deal with another city's crews.
    [Serializable]
    public class SupplyDeal
    {
        public string city;
        public int good, qty, price, start, missed;
    }

    /// Dealer game, part 4: true kingpin. Los Halcones ask for favors and remember how you answer
    /// (trust makes their loads cheaper and safer), and you become the wholesaler for the other
    /// cities, with a territory map that fills in as your share grows. All in-game fiction.
    public partial class Life
    {
        // ---------- Trust ----------

        float Trust => Save.cartelTrust < 0 ? 30 : Save.cartelTrust;

        /// Plane and express prices move with trust: 15% dearer when they're cold, 15% cheaper at full trust.
        float TrustPrice => !Save.cartel ? 1f : Trust >= 95 ? 0.85f : Trust >= 50 ? 0.95f : Trust >= 25 ? 1f : 1.15f;

        static readonly (int at, string perk)[] TrustTiers =
        {
            (0, "Cold: their loads cost 15% more."),
            (25, "Standard prices."),
            (50, "Loads 5% cheaper than standard."),
            (75, "Pilots fly safer routes: plane drops get spooked half as often."),
            (95, "Family. Loads 15% cheaper, and a crate of Halo on the house each week."),
        };

        void ChangeTrust(float by, string why)
        {
            if (Save.cartelTrust < 0) Save.cartelTrust = 30;
            float before = Save.cartelTrust;
            Save.cartelTrust = Mathf.Clamp(Save.cartelTrust + by, 0, 100);
            foreach (var t in TrustTiers)
                if (before < t.at && Save.cartelTrust >= t.at) Toast("Los Halcones trust you more. " + t.perk);
            if (why != null) Toast(why + "  Trust " + Mathf.RoundToInt(Save.cartelTrust) + "/100", by < 0);
        }

        // ---------- Favors ----------

        static readonly string[] FavorNames = { "Move our guy", "Scare off a rival", "Hide a plane" };
        static readonly string[] FavorIcons = { "taxi", "crossed-swords", "airplane" };
        int favorStage;             // 0 none, 1 asked, 2 accepted and underway
        Vector3 favorA, favorB;
        Avatar favorGuy;
        readonly List<Foe> favorFoes = new List<Foe>();

        void CartelNewDay()
        {
            if (!Save.dealOn || !Save.cartel) return;
            if (Save.cartelTrust < 0) Save.cartelTrust = 30;
            // A favor left hanging is an insult.
            if (Save.favorKind >= 0 && Save.day > Save.favorDay + 2) { ChangeTrust(-5, "You never answered Los Halcones."); ClearFavor(); }
            if (Save.favorKind < 0 && Save.day >= Save.favorDay + 1 && UnityEngine.Random.value < 0.7f && !Shooting) AskFavor(UnityEngine.Random.Range(0, 3));
            if (Trust >= 95 && Save.day % 7 == 0) { Save.dealStock[Halo] += 20; AddQuality(Halo, 20, 4); Notify("gift" + Save.day, "Los Halcones", "\"For family.\" 20 Halo landed in your stash, on the house.", null, null, 5); }
            SupplyNewDay();
        }

        void AskFavor(int kind)
        {
            Save.favorKind = kind; Save.favorDay = Save.day; favorStage = 1;
            string text = kind switch
            {
                0 => "\"We have a friend who needs a quiet ride across town. Pick him up, drop him off, no questions.\"",
                1 => "\"The " + Rivals[UnityEngine.Random.Range(0, Rivals.Length)].Name + " are talking about our business. Go remind them who we are.\"",
                _ => "\"A plane needs to disappear for a few days.\"" + (Save.mesaOwned ? " Your Mesa Airstrip hangar would do." : " Find somewhere, or pay someone who has a barn."),
            };
            Buzz();
            Notify("favor" + Save.day, "Los Halcones", text, "Answer", OpenFavor, 10, () => Save.favorKind >= 0 && favorStage == 1);
        }

        void OpenFavor()
        {
            int k = Save.favorKind;
            if (k < 0) return;
            var items = new List<RadialDial.Item>();
            if (k == 2)
            {
                if (Save.mesaOwned) items.Add(new RadialDial.Item { Label = "Hide it at the Mesa", Icon = "airplane", Sub = "Free, but the sheriff notices traffic. Heat +8", Pick = () => { Save.heat = Mathf.Min(100, Save.heat + 8); FavorDone(14); } });
                items.Add(new RadialDial.Item { Label = "Pay a farmer", Icon = "barn", Tag = "$15,000", Sub = "He hides it in his barn, no questions", Enabled = Save.money + Save.dirty >= 15000, Pick = () => { PayMixed(15000); FavorDone(10); } });
            }
            else items.Add(new RadialDial.Item { Label = "I'll handle it", Icon = FavorIcons[k], Sub = k == 0 ? "Pick their friend up in your car and drop him off" : "Roll up on the rival spot and win the fight", Pick = () => { Hud.CloseModal(); StartFavor(k); } });
            items.Add(new RadialDial.Item { Label = "Say no", Icon = "cross-mark", Sub = "They won't like it. Trust -10", Pick = () => { Hud.CloseModal(); ChangeTrust(-10, "Los Halcones: \"Noted.\""); ClearFavor(); } });
            Hud.OpenDial(FavorNames[k], items, new RadialDial.Options { Icon = "handshake", Text = "Los Halcones are asking a favor. Trust now " + Mathf.RoundToInt(Trust) + "/100. Doing favors makes their loads cheaper and safer." });
        }

        void StartFavor(int k)
        {
            favorStage = 2;
            if (k == 0)
            {
                favorA = RideSpots[UnityEngine.Random.Range(0, RideSpots.Length)].at;
                var maple = Markets.FindAll(m => m.City == "Maple");
                favorB = maple.Count > 0 ? maple[UnityEngine.Random.Range(0, maple.Count)].At : RideSpots[0].at;
                favorGuy = Avatar.Spawn(Town.transform, "Suit_Male", 2, 1, 2, 0, "Mateo");
                favorGuy.transform.position = favorA;
                favorGuy.Play("idle", false, true);
                SetWaypoint(favorA, "Pick up Mateo");
                Toast("Mateo is waiting. Bring a car.");
            }
            else
            {
                var rv = Rivals[UnityEngine.Random.Range(0, Rivals.Length)];
                var node = Town.NearestNode(rv.Rough);
                favorA = node != null ? node.P : rv.Rough; favorA.y = 0;
                SetWaypoint(favorA, "The " + rv.Name);
                Toast("Go see the " + rv.Name + ". Bring a gun.");
            }
        }

        /// Runs every frame while a favor is underway.
        void FavorTick()
        {
            if (favorStage != 2 || Save.favorKind != 1) return;
            var me = You.transform.position;
            if (favorFoes.Count == 0)
            {
                if ((me - favorA).magnitude > 30) return;
                for (int i = 0; i < 3; i++)
                {
                    var spot = favorA + Quaternion.Euler(0, i * 120, 0) * Vector3.forward * 5;
                    if (!Town.Walkable(spot)) spot = favorA + new Vector3(i * 1.5f, 0, 0);
                    var f = SpawnFoe(0, spot, 5, 60, true); MakeCalm(f, favorA); favorFoes.Add(f);
                }
                Hud.Say("There they are. They haven't seen you.", Hud.Gold, 3);
                return;
            }
            if (favorFoes.Exists(f => f.Active)) return;
            if (favorFoes.TrueForAll(f => f.Down || f.Last != Ending.None)) FavorDone(15);
            else { ChangeTrust(-8, "The rivals walked away laughing."); ClearFavor(); }
        }

        bool FavorAction(out string text, out Action act)
        {
            text = null; act = null;
            if (favorStage != 2 || Save.favorKind != 0 || MyCar == null) return false;
            var p = MyCar.transform.position;
            bool slow = Mathf.Abs(MyCar.Speed) < 1.8f;
            if (favorGuy != null && (p - favorA).magnitude < 16 && slow) { text = "Pick up Mateo"; act = () => { Destroy(favorGuy.gameObject); favorGuy = null; SetWaypoint(favorB, "Drop off Mateo"); Toast("Mateo: \"Drive normal. Don't talk.\""); }; return true; }
            if (favorGuy == null && (p - favorB).magnitude < 16 && slow) { text = "Drop off Mateo"; act = () => FavorDone(12); return true; }
            return false;
        }

        void FavorDone(float trust)
        {
            Hud.CloseModal();
            int pay = 5000 + Mathf.RoundToInt(Trust * 50);
            DirtyEarn(pay);
            Save.favorsDone++;
            ChangeTrust(trust, "Favor done. Los Halcones sent $" + pay.ToString("N0") + ".");
            ClearFavor();
            if (!Shooting) Save.Write();
        }

        void ClearFavor()
        {
            if (favorGuy != null) Destroy(favorGuy.gameObject);
            favorGuy = null;
            foreach (var f in favorFoes) if (f.Active) f.Leaving = true;
            favorFoes.Clear();
            Save.favorKind = -1; favorStage = 0;
        }

        // ---------- Supplying the other cities ----------

        List<string> OtherCities()
        {
            var l = new List<string>();
            foreach (var m in Markets) if (m.City != "Maple" && !l.Contains(m.City)) l.Add(m.City);
            return l;
        }

        float CityPremium(string city)
        {
            float sum = 0; int n = 0;
            foreach (var m in Markets) if (m.City == city) { sum += m.Premium; n++; }
            return n == 0 ? 0.9f : sum / n;
        }

        int Share(string city) { int i = Save.shareCities.IndexOf(city); return i < 0 ? 0 : Save.shareValues[i]; }
        void AddShare(string city, int by)
        {
            int i = Save.shareCities.IndexOf(city);
            if (i < 0) { Save.shareCities.Add(city); Save.shareValues.Add(0); i = Save.shareCities.Count - 1; }
            Save.shareValues[i] = Mathf.Clamp(Save.shareValues[i] + by, 0, 100);
        }

        static readonly string[] PriceNames = { "Cheap", "Fair", "Steep" };
        static readonly float[] PriceMult = { 0.72f, 0.85f, 1.0f };

        void SupplyNewDay()
        {
            foreach (var d in Save.supply.ToArray())
            {
                if (Save.day <= d.start || (Save.day - d.start) % SupplyEvery != 0) continue;
                ShipSupply(d);
            }
        }

        const int SupplyEvery = 2;   // game days between loads (a game day is about 12 real hours)

        /// One load to a city: paid on delivery, or short, or stopped on the highway.
        void ShipSupply(SupplyDeal d)
        {
            {
                int have = Save.dealStock[d.good] + Save.safeStock[d.good];
                if (have <= 0)
                {
                    d.missed++; AddShare(d.city, -10);
                    Notify("sup" + Save.day + d.city, d.city, "No " + Goods[d.good].name.ToLower() + " in your stash or safe for the " + d.city + " load. The crews there are shopping around: share -10%. Order " + d.qty + " " + Goods[d.good].name.ToLower() + " to keep the deal.", "Order", OrderStock, 7);
                    if (d.missed >= 3) { Save.supply.Remove(d); AddShare(d.city, -15); }
                    return;
                }
                // Short? Ship what you have: it pays less and wins less of the city, but it still counts.
                int qty = Mathf.Min(d.qty, have);
                bool shortLoad = qty < d.qty;
                int fromStock = Mathf.Min(qty, Save.dealStock[d.good]);
                Save.dealStock[d.good] -= fromStock; Save.safeStock[d.good] -= qty - fromStock;
                if (UnityEngine.Random.value < 0.04f + Save.probe / 900f)
                {
                    Save.heat = Mathf.Min(100, Save.heat + 10);
                    AddShare(d.city, -5);
                    Notify("sup" + Save.day + d.city, d.city, "Highway patrol stopped the shipment to " + d.city + ". The load is gone.", "Territory", () => OpenMarket(4), 6);
                    return;
                }
                int pay = Mathf.RoundToInt(qty * d.price * BrandMult);
                DirtyEarn(pay);
                Save.dealSales += qty;
                BrandSold(d.good, qty, 0.5f);
                if (Save.cartel) ChangeTrust(0.5f, null);
                d.missed = 0;
                int grow = d.price <= Mathf.RoundToInt(Goods[d.good].sell * CityPremium(d.city) * PriceMult[0]) + 1 ? 10 : d.price <= Mathf.RoundToInt(Goods[d.good].sell * CityPremium(d.city) * PriceMult[1]) + 1 ? 6 : 3;
                AddShare(d.city, shortLoad ? Mathf.Max(1, grow * qty / d.qty) : grow * 2);
                Notify("sup" + Save.day + d.city, d.city, (shortLoad ? "Short load: you only had " + qty + " of " + d.qty + ", so " + d.city + " grew less. Landed: " : "Shipment landed: ") + qty + " " + Goods[d.good].name.ToLower() + ". +$" + pay.ToString("N0") + " dirty. You supply " + Share(d.city) + "% of " + d.city + ".", "Territory", () => OpenMarket(4), 5);
                Toast("Shipment landed in " + d.city + ": +$" + pay.ToString("N0") + " dirty.");
            }
        }

        void CityDial(string city)
        {
            var items = new List<RadialDial.Item>();
            var deal = Save.supply.Find(d => d.city == city);
            int runners = 0, sold = 0;
            foreach (var k in Save.corners) { var mk = Markets.Find(x => x.Crew == k.crew); if (mk != null && mk.City == city) { runners += CornerWorkers(k); sold += k.today; } }
            items.Add(new RadialDial.Item { Label = "Runners", Icon = "man-running", Tag = runners > 0 ? runners.ToString() : null, Sub = runners > 0 ? sold + " bags sold here today. Tap to send more" : "Send your crew to sell in " + city, Current = true, Pick = () => OpenRunners(city) });
            if (deal != null) items.Add(new RadialDial.Item { Label = "Stop supplying", Icon = "cross-mark", Sub = "Now: " + deal.qty + " " + Goods[deal.good].name.ToLower() + " every " + SupplyEvery + " days at $" + deal.price + ". Share falls without you", Pick = () => { Save.supply.Remove(deal); AddShare(city, -10); Hud.CloseModal(); OpenMarket(4); } });
            for (int g = 4; g < Goods.Length; g++)
            {
                int k = g;
                string why = LockWhy(g);
                items.Add(new RadialDial.Item { Label = Goods[g].name, Art = ActIcons.Card(Goods[g].name, "stash"), Tag = "$" + Mathf.RoundToInt(Goods[g].sell * CityPremium(city) * PriceMult[1]), Sub = why ?? "Supply " + city + " every " + SupplyEvery + " days", Enabled = why == null, Pick = () => SupplySizeDial(city, k) });
            }
            Hud.OpenDial(city, items, new RadialDial.Options { Icon = "world-map", Back = OpenKingpin, Text = city + ": send runners to sell there, or become its wholesaler. You supply " + Share(city) + "% of the city." + (deal != null ? " Next load in " + (SupplyEvery - (Save.day - deal.start) % SupplyEvery) + " days." : " The first load ships the moment you make a deal, then every " + SupplyEvery + " days.") });
        }

        void SupplySizeDial(string city, int g)
        {
            var items = new List<RadialDial.Item>();
            foreach (int qty in new[] { 250, 1000 })
                for (int p = 0; p < 3; p++)
                {
                    int q = qty, pp = p, price = Mathf.RoundToInt(Goods[g].sell * CityPremium(city) * PriceMult[p]);
                    items.Add(new RadialDial.Item { Label = q + " a load · " + PriceNames[p], Art = ActIcons.Card(Goods[g].name, "stash"), Tag = q * price >= 1000000 ? "$" + (q * price / 1000000f).ToString("0.##") + "M" : "$" + (q * price / 1000f).ToString("0.#") + "k", Sub = PriceNames[p] + " price $" + price + " a bag. " + (p == 0 ? "Share grows fastest" : p == 1 ? "Steady growth" : "Most money, slow growth"), Pick = () =>
                    {
                        Save.supply.RemoveAll(d => d.city == city);
                        var deal = new SupplyDeal { city = city, good = g, qty = q, price = price, start = Save.day };
                        Save.supply.Add(deal);
                        AddShare(city, 0);
                        Sfx("jingle_skill", 0.5f);
                        // The first load goes out right now, so the deal pays off while you watch.
                        ShipSupply(deal);
                        if (!Shooting) Save.Write();
                        Hud.CloseModal(); OpenMarket(4);
                    } });
                }
            Hud.OpenDial(Goods[g].name + " for " + city, items, new RadialDial.Options { Confirm = true, Back = () => CityDial(city), Text = "How much each load (every " + SupplyEvery + " days), and at what price? Cheaper wins the city faster." });
        }

        // City spots on the stylized map, as a fraction of the map box.
        static Vector2 CitySpot(string city) => city switch
        {
            "Maple" => new Vector2(0.45f, 0.42f),
            "Silver Bay" => new Vector2(0.82f, 0.36f),
            "Palm Shores" => new Vector2(0.5f, 0.82f),
            "Pinecrest" => new Vector2(0.12f, 0.3f),
            _ => new Vector2(0.75f, 0.75f),
        };

        void EmpireTab(RectTransform body)
        {
            // Los Halcones card.
            var card = Hud.Card("Halcones", body, new Color(1, 1, 1, 0.08f));
            Ui.Place(card.rectTransform, TopLeft, TopLeft, new Vector2(0, -96), new Vector2(640, 150));
            Hud.Art(card.transform, ActIcons.Art("handshake"), new Vector2(-260, 20), 80);
            var t = Ui.Label("Title", card.transform, Save.cartel ? "Los Halcones" : "Los Halcones (not yet)", 22, Color.white, true, TextAnchor.UpperLeft);
            Ui.Place(t.rectTransform, TopLeft, TopLeft, new Vector2(116, -12), new Vector2(300, 28));
            MiniBar(card.transform, 116, 48, 300, "Trust " + Mathf.RoundToInt(Trust) + "/100", Trust / 100f);
            string perk = "Get Los Halcones' number through the plane drops first.";
            if (Save.cartel) { perk = "Doing favors earns trust."; foreach (var tier in TrustTiers) if (Trust >= tier.at) perk = tier.perk; perk += " Trust grows: favor +12 to +15, each plane load +1, each wholesale load +0.5."; }
            var pk = Ui.Label("Perk", card.transform, perk, 15, Hud.Muted, false, TextAnchor.UpperLeft);
            Hud.Fit(pk, 11);
            Ui.Place(pk.rectTransform, TopLeft, TopLeft, new Vector2(116, -96), new Vector2(330, 44));
            if (Save.favorKind >= 0 && favorStage == 1)
            {
                var b = Hud.Pill(card.transform, "Favor: " + FavorNames[Save.favorKind], Hud.Gold, Hud.Ink, 17, () => { Hud.CloseModal(); OpenFavor(); });
                Ui.Place((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(180, 64));
            }
            else if (favorStage == 2)
            {
                var b = Ui.Label("Doing", card.transform, "Doing: " + FavorNames[Save.favorKind], 16, Hud.Gold, true, TextAnchor.MiddleRight);
                Ui.Place(b.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(180, 60));
            }
            else if (Save.cartel)
            {
                // Ask for work yourself instead of waiting for them to call: once a game day.
                bool can = Save.day > Save.favorDay;
                var b = Hud.Pill(card.transform, can ? "Ask for a favor" : "Favor done today", can ? Hud.Mint : new Color(1, 1, 1, 0.14f), can ? Hud.Ink : Hud.Muted, 17, () => { if (!can) return; Hud.CloseModal(); AskFavor(UnityEngine.Random.Range(0, 3)); OpenFavor(); });
                Ui.Place((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 10), new Vector2(180, 56));
                var d = Ui.Label("Done", card.transform, Save.favorsDone + " favors done", 14, Hud.Muted, false, TextAnchor.MiddleCenter);
                Ui.Place(d.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, -38), new Vector2(180, 20));
            }

            // The territory map.
            const float mw = 640, mh = 360, my = 262;
            var map = Ui.Panel("Map", body, Shapes.Hex("#1B3A4B"), false, 2f);
            Ui.Place(map.rectTransform, TopLeft, TopLeft, new Vector2(0, -my), new Vector2(mw, mh));
            var land = Ui.Panel("Land", map.transform, Shapes.Hex("#2E4A3A"), false, 3f);
            land.raycastTarget = false;
            Ui.Place(land.rectTransform, TopLeft, TopLeft, new Vector2(12, -12), new Vector2(mw - 120, mh - 70));
            var cities = OtherCities();
            cities.Insert(0, "Maple");
            var home = CitySpot("Maple");
            // Supply routes first, so the city circles and names sit on top of them.
            foreach (var c in cities)
            {
                if (c == "Maple" || !Save.supply.Exists(d => d.city == c)) continue;
                var at = CitySpot(c);
                var pos = new Vector2(at.x * mw, -at.y * mh);
                var a = new Vector2(home.x * mw, -home.y * mh);
                // Stop the line at the edge of each circle.
                var dir = (pos - a).normalized;
                float ra = (64 + (Mathf.RoundToInt(TurfCount * 100f / Mathf.Max(1, Blocks.Length))) * 0.5f) / 2, rb = (64 + Share(c) * 0.5f) / 2;
                var p0 = a + dir * ra; var p1 = pos - dir * rb;
                var line = Ui.Panel("Route", map.transform, Hud.Gold, false, 0f);
                line.raycastTarget = false;
                line.rectTransform.anchorMin = line.rectTransform.anchorMax = new Vector2(0, 1);
                line.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                line.rectTransform.sizeDelta = new Vector2(Mathf.Max(0, (p1 - p0).magnitude), 4);
                line.rectTransform.anchoredPosition = (p0 + p1) / 2;
                line.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(p1.y - p0.y, p1.x - p0.x) * Mathf.Rad2Deg);
            }
            foreach (var c in cities)
            {
                var at = CitySpot(c);
                var pos = new Vector2(at.x * mw, -at.y * mh);
                int share = c == "Maple" ? Mathf.RoundToInt(TurfCount * 100f / Mathf.Max(1, Blocks.Length)) : Share(c);
                float size = 64 + share * 0.5f;
                var dot = Ui.Panel("City", map.transform, Color.Lerp(new Color(1, 1, 1, 0.25f), Shapes.Hex("#B98CFF"), share / 100f), true);
                Ui.Place(dot.rectTransform, TopLeft, TopLeft, pos - new Vector2(size / 2, -size / 2), new Vector2(size, size));
                var pct = Ui.Label("Share", dot.transform, share + "%", 20, Color.white, true);
                Ui.Stretch(pct.rectTransform, 0, 0, 0, 0);
                int held = 0;
                foreach (var k in Save.corners) if (Markets.Exists(mk => mk.Crew == k.crew && mk.City == c)) held += CornerWorkers(k);
                var nmBg = Ui.Panel("NameBg", map.transform, new Color(0.05f, 0.08f, 0.1f, 0.7f), false, 2f);
                nmBg.raycastTarget = false;
                Ui.Place(nmBg.rectTransform, TopLeft, TopLeft, pos + new Vector2(-92, -size / 2 - 3), new Vector2(184, 24));
                var nm = Ui.Label("Name", map.transform, c + (share >= 60 ? "  ★" : "") + (held > 0 ? "  ·  " + held + " runner" + (held == 1 ? "" : "s") : ""), 16, share >= 60 ? Hud.Gold : Color.white, true);
                nm.raycastTarget = false;
                Hud.Fit(nm, 11);
                Ui.Place(nm.rectTransform, TopLeft, TopLeft, pos + new Vector2(-90, -size / 2 - 4), new Vector2(180, 22));
                string cc = c;
                dot.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_select_003", 0.5f); if (cc == "Maple") OpenRunners(cc); else CityDial(cc); });
            }
            int weekly = 0; foreach (var d in Save.supply) weekly += d.qty * d.price;
            PicLine(body, new Vector2(0, -my - mh - 12), 640, "world-map", cities.Count <= 1 ? "Other cities show up here once you've been to them." : weekly > 0 ? "Wholesale: $" + weekly.ToString("N0") + " every " + SupplyEvery + " days. Tap a city to change its deal." : "Tap a city to send runners or supply it.", 16, Hud.Muted);
        }

        // ---------- Screenshot tour ----------

        IEnumerator CartelShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            Save.day = 30; Save.minute = 20 * 60;
            Save.money = 90000; Save.dirty = 400000; Save.dealOn = true; Save.dealSales = 3000; Save.stash = true; Save.cartel = true;
            Save.turf = new[] { 1, 1, 1, 1, 1, 1 };
            Save.dealStock = new[] { 30, 10, 40, 15, 400, 250, 900, 600, 300 };
            Save.cartelTrust = 62;
            Save.supply.Clear(); Save.shareCities.Clear(); Save.shareValues.Clear();
            var others = OtherCities();
            if (others.Count > 0) { Save.supply.Add(new SupplyDeal { city = others[0], good = Crystal, qty = 1000, price = 600, start = 26 }); AddShare(others[0], 64); }
            if (others.Count > 1) { Save.supply.Add(new SupplyDeal { city = others[1], good = Velvet, qty = 250, price = 1100, start = 28 }); AddShare(others[1], 22); }
            AskFavor(0);
            OpenMarket(4);
            yield return snap("730-territory", 2.0f);
            Hud.CloseModal();
            OpenFavor();
            yield return snap("731-favor", 1.2f);
            Hud.CloseModal();
            if (others.Count > 0) { CityDial(others[0]); yield return snap("732-city-dial", 1.2f); Hud.CloseModal(); SupplySizeDial(others[0], Velvet); yield return snap("733-supply-size", 1.2f); Hud.CloseModal(); }
            StartFavor(0);
            if (favorGuy != null)
            {
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = favorGuy.transform.position + Vector3.up; Rig.Yaw = 200; Rig.Pitch = 12; Rig.Distance = 5;
                yield return snap("734-mateo", 2.0f);
            }
            ClearFavor();
            Save.supply.Clear(); Save.shareCities.Clear(); Save.shareValues.Clear(); Save.cartelTrust = -1;
            Save.dealOn = false; Save.stash = false; Save.cartel = false; Save.dealStock = new int[9]; Save.dirty = 0; Save.turf = new int[6];
        }
    }
}
