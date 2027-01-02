using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Everything you can own, in every country: where it is, its photo and price, whether it's yours, and the
    /// way there. "Take me there" is one trip however far it is: the airport, the flight, a taxi, the door.
    public partial class Life
    {
        class OwnPlace
        {
            public string Key, Name, What, Land = "", Group;    // Group: Homes, Business, Offices, Boats
            public int Price;
            public HomePlace Home; public BizDef Biz; public EuroBiz Far; public int Shop = -1;
            public int Boat = -1;               // which of Yachts, or Yachts.Length for the sportfisher
        }

        List<OwnPlace> everyPlace;
        List<OwnPlace> EveryPlace
        {
            get
            {
                if (everyPlace != null) return everyPlace;
                everyPlace = new List<OwnPlace>();
                foreach (var h in Homes)
                {
                    var p = new OwnPlace { Key = h.Key, Name = h.Name, Land = h.Land, Group = "Homes", Home = h };
                    switch (h.Kind)
                    {
                        case "maple": p.What = "Family house"; break;
                        case "villa": p.What = "Villa with a pool"; p.Price = VillaPrice; break;
                        case "cottage": p.What = "Cottage and garden"; break;
                        case "tower": p.Name = "The Vantage"; p.What = "Apartments and the penthouse"; p.Price = AptsPrice; p.Group = "Offices"; break;
                        case "beach": p.What = h.Manor ? "Cliffside mansion" : "Beach house"; p.Price = BeachHomePrice[h.K]; break;
                        case "cabin": p.What = h.K < 4 ? "A-frame cabin" : "Mountain lodge"; p.Price = CabinPrice[h.K]; break;
                        case "italy": p.What = new[] { "Rooftop flat", "Town house", "Sea cliff villa", "Tower house", "Vineyard farm", "Palace on the canal", "Palace rooms by the river", "Rooftop penthouse", "House over the bay", "Farmhouse on the volcano", "Farmhouse with a vinegar attic" }.ElementAtOrDefault(h.K) ?? "House in Italy"; p.Price = Aurelia.HomePrice[h.K]; break;
                        case "euro": p.What = EuroHome.Of(h.Key).What; p.Price = EuroHome.Of(h.Key).Price; break;
                        case "west": var wh = WestEstate.Home(h.K); p.What = wh?.What ?? "Cliff house over the sea"; p.Price = wh?.Price ?? 0; break;
                        default: p.What = new[] { "Old town flat", "Loft", "Seaside villa", "Lake cabin", "Island villa", "Mountain cabin", "Old wooden town house", "Apartment by the sound", "Gable house on the canal" }.ElementAtOrDefault(h.K) ?? "House in Scandinavia"; p.Price = Norrhamn.HomePrice[h.K]; break;
                    }
                    everyPlace.Add(p);
                }
                for (int i = 0; i <= Yachts.Length; i++) { var y = BoatSpec(i); everyPlace.Add(new OwnPlace { Key = BoatKey(i), Name = y.Name, What = y.Kind == 0 ? "Sailing yacht" : y.Kind == 2 ? "Fishing boat" : y.Scale >= 2 ? "Superyacht" : "Motor yacht", Group = "Boats", Price = y.Price, Boat = i }); }
                everyPlace.Add(new OwnPlace { Key = "halden", Name = "Halden Tower", What = "Office tower", Group = "Offices", Price = OfficePrice });
                for (int i = 0; i < Shops.Length; i++) everyPlace.Add(new OwnPlace { Key = Shops[i].id, Name = Shops[i].name, What = Shops[i].kind, Group = "Business", Price = Shops[i].price, Shop = i });
                foreach (var d in Ceo.Defs)
                    everyPlace.Add(new OwnPlace { Key = d.Id, Name = d.Name, What = d.Kind, Group = "Business", Price = d.Price, Biz = d, Land = Array.IndexOf(ItalyBiz, d.Id) >= 0 ? "italy" : Array.IndexOf(SwedenBiz, d.Id) >= 0 ? "sweden" : WestBiz(d.Id) ? "west" : "" });
                foreach (var b in EuroBiz.All) everyPlace.Add(new OwnPlace { Key = b.Key, Name = b.Name, What = b.What, Group = "Business", Price = b.Price, Far = b, Land = b.Land });
                return everyPlace;
            }
        }
        OwnPlace PlaceOf(string key) => EveryPlace.Find(p => p.Key == key);
        bool Owns(OwnPlace p) => p.Boat >= 0 ? OwnsBoat(p.Boat) : p.Far != null ? FarHome(p.Key) > 0 : p.Home != null ? OwnsHome(p.Home) > 0 : p.Biz != null ? E.Get(p.Key) != null : p.Shop >= 0 ? OwnsShop(p.Key) : R.office;

        static string LandName(string land) => land == "" ? "Home" : Nations.In(land)?.Name ?? "The West";
        /// The state or country a spot is in: the West holds three states.
        static string StateAt(string land, Vector2 at) => land != "west" ? LandName(land) : at.x < 10700 ? "California" : at.y < -12000 ? "Texas" : "Colorado";
        /// The country a land lies in: the far north is Sweden too, just its own piece of map.
        static string Nation(string land) => Nations.Id(land);
        /// The land a country's map opens on.
        static string MainLand(string nation) => Nations.Of(nation)?.Main ?? nation;
        /// Home and every country, in the order you'd come across them.
        static List<string> NationIds { get { var l = new List<string> { "" }; foreach (var n in Nations.All) l.Add(n.Id); return l; } }

        static readonly string[] FarColors = { "#1F6F8E", "#8E3A5A", "#2F6B4A", "#B8622E", "#5A4A9A", "#A8323A", "#2E4A7A", "#8A6A1E" };
        Sprite PhotoOf(OwnPlace p) => PlacePhoto(p.Key);
        static Sprite ArtOf(OwnPlace p) => p.Boat >= 0 ? ActIcons.Art(BoatIcon(p)) : p.Far != null ? ActIcons.Art(p.Far.Pic) : p.Biz != null ? BizArt(p.Biz) : p.Shop >= 0 ? PlaceArt(p.Name, "Shops") : p.Home != null && p.Group == "Homes" ? ActIcons.Art(HomeIcon(p.Home)) : ActIcons.Art(p.Key == "halden" ? "office-building" : "cityscape");
        static Color ColorOf(OwnPlace p) => p.Boat >= 0 ? Shapes.Hex("#1F6FB2") : p.Far != null ? Shapes.Hex(FarColors[(p.Name.Length * 7 + p.Name[0]) % FarColors.Length]) : p.Biz != null ? Shapes.Hex(PocketPet.Town.Site(p.Key)?.Color ?? "#FFD166") : p.Shop >= 0 ? Shapes.Hex(Shops[p.Shop].color) : Shapes.Hex(p.Group == "Homes" ? "#D97757" : "#3D6DA8");

        /// The front door, in any country, built or not.
        bool DoorOf(OwnPlace p, out Vector3 stand, out float face)
        {
            face = 0; stand = Vector3.zero;
            if (p.Boat >= 0) { (stand, face) = BoatStand(p.Boat); return true; }
            if (p.Land != "")
            {
                if (p.Home != null && HomeDoor(p.Home, out stand, out face)) return true;
                if (WestEstate.Biz(p.Key) is WestEstate.Front w) { stand = w.Stand; face = w.Face; return true; }
                var d = LandMap.Of(p.Land)?.DoorOf(p.Home != null ? DoorKey(p.Home) : p.Key);
                if (d == null) return false;
                stand = d.Stand; face = d.face; return true;
            }
            if (p.Home != null) return HomeDoor(p.Home, out stand, out face);
            if (p.Shop >= 0) { stand = Town.ShopStand(p.Key); return true; }
            if (p.Biz != null) { var s = PocketPet.Town.Site(p.Key); if (s == null || s.Stand == Vector3.zero) return false; stand = s.Stand; face = s.Face; return true; }
            stand = Town.HaldenStand; return true;
        }

        /// The part of town it's in, and the city and country when it's abroad.
        string WhereOf(OwnPlace p)
        {
            if (p.Boat >= 0) return "Marina dock, Palm Shores";
            if (p.Home != null && p.Home.Kind == "sweden") return Norrhamn.HomeWhere[p.Home.K] + ", " + LandName(p.Land);
            if (p.Land == "west") return WestCity(p) + ", " + RegionName(RegionOf(p));
            if (!DoorOf(p, out var at, out _)) return p.Land == "" ? "Maple City" : CityOf(p.Land) + ", " + LandName(p.Land);
            if (p.Land == "") return Town.District(at);
            string part = LandMap.Of(p.Land)?.DistrictAt(at);
            return (part == null || part == CityOf(p.Land) ? "" : part + ", ") + CityOf(p.Land) + ", " + LandName(p.Land);
        }

        static string ShortCash(int price) => price <= 0 ? "Free" : price >= 1000000 ? "$" + (price / 1e6f).ToString("0.##") + "M" : "$" + Mathf.RoundToInt(price / 1000f) + "k";

        /// The place on the phone's front page: the last one you bought.
        OwnPlace LatestPlace
        {
            get
            {
                var p = PlaceOf(Save.lastPlace);
                if (p != null && Owns(p)) return p;
                BizState last = null; foreach (var b in E.owned) if (last == null || b.bought >= last.bought) last = b;
                if (last != null && PlaceOf(last.id) != null) return PlaceOf(last.id);
                return EveryPlace.FindLast(x => x.Group == "Homes" && Owns(x)) ?? EveryPlace[0];
            }
        }

        // ---------- My Places ----------

        string placesLand = "all", placesGroup = "All"; string placesPick;

        void OpenMyPlaces()
        {
            var body = PhonePage("My Places", "key");
            var mine = EveryPlace.FindAll(Owns);
            // Countries on the left, kinds on the right.
            float x = 0;
            foreach (var land in new List<string>(NationIds) { "west" })
            {
                var l = land; int n = mine.FindAll(p => Nation(p.Land) == l).Count; if (n == 0 && l != "" && l != Nation(Save.abroad)) continue;
                x += LandChip(body, x, 0, l, LandName(l), n, placesLand == l, () => { placesLand = placesLand == l ? "all" : l; placesPick = null; OpenMyPlaces(); });
            }
            bool boats = mine.Exists(p => p.Boat >= 0); if (!boats && placesGroup == "Boats") placesGroup = "All";
            float r = PhoneW - 226; Badge(IconButton(body, r - 84 * (boats ? 5 : 4) - 214, 0, 200, 62, "chart-increasing", "Businesses", Panel2, Color.white, () => OpenBusinesses(), 21), EmpireBadge(), -6, -6); IconButton(body, r, 0, 226, 62, "world-map", "See on map", Panel2, Color.white, () => OpenMap(placesLand == "all" ? null : MainLand(placesLand), null, "Mine"), 22);
            foreach (var (g, icon) in new[] { ("Boats", "motor-boat"), ("Cars", "automobile"), ("Business", "briefcase"), ("Homes", "house-with-garden"), ("All", "key") })
            {
                if (g == "Boats" && !boats) continue;
                string k = g; r -= 84; var b = Box(body, r, 0, 72, 62, placesGroup == k ? Hud.Mint : Panel1, () => { if (k == "Cars") { OpenRidesApp(); return; } placesGroup = k; placesPick = null; OpenMyPlaces(); });
                Pic(b.transform, icon, 14, 9, 44);
            }
            var list = mine.FindAll(p => (placesLand == "all" || Nation(p.Land) == placesLand) && (placesGroup == "All" || (placesGroup == "Business" ? p.Group != "Homes" && p.Group != "Boats" : p.Group == placesGroup)));
            const float top = 80; float h = PhoneH - top;
            if (list.Count == 0)
            {
                var none = PhotoCard(body, 0, top, PhoneW, h, PlacePhoto("app-sale"), null, Panel1, false, OpenForSale);
                CardWords(none, "Nothing here yet", "See what's for sale", 40, 110);
                IconButton(none, 16, h - 100, 330, 80, "house-with-garden", "For Sale", Hud.Mint, Hud.Ink, OpenForSale);
                return;
            }
            // The last one you bought leads, then what's in this country.
            var latest = LatestPlace;
            list.Sort((a, b) => a == b ? 0 : a == latest ? -1 : b == latest ? 1 : (a.Land == Save.abroad) != (b.Land == Save.abroad) ? (a.Land == Save.abroad ? -1 : 1) : EveryPlace.IndexOf(a).CompareTo(EveryPlace.IndexOf(b)));
            var pick = list.Find(p => p.Key == placesPick) ?? list[0];
            var big = PhotoCard(body, 0, top, 530, h, PhotoOf(pick), ArtOf(pick), ColorOf(pick), true, () => OpenPlace(pick, OpenMyPlaces));
            FlagTag(big, pick.Land, LandName(pick.Land), 20, 20);
            CardWords(big, pick.Name, WhereOf(pick), 36, 104);
            IconButton(big, 20, h - 104, 490, 84, "compass", "Take me there", Hud.Mint, Hud.Ink, () => TakeMeThere(pick), 28);
            const float cw = 335, ch = 272, gap = 14; var rest = list.FindAll(p => p != pick);
            var grid = Drag(body, 548, top, PhoneW - 548, h, new Vector2(PhoneW - 548, Mathf.Max(h, (rest.Count + 2) / 3 * (ch + gap) - gap)), "myplaces");
            for (int i = 0; i < rest.Count; i++)
            {
                var p = rest[i];
                var c = PhotoCard(grid, i % 3 * (cw + gap), i / 3 * (ch + gap), cw, ch, PhotoOf(p), ArtOf(p), ColorOf(p), false, () => { placesPick = p.Key; if (p.Biz != null && NeedsYou(E.Get(p.Key))) OpenBusinesses(p.Key); else OpenPlace(p, OpenMyPlaces); });
                Flag(c, p.Land, 14, 14, 48); CardWords(c, p.Name, WhereOf(p));
                // What it has: car garage, vault, a problem to look at.
                float fx = cw - 14;
                void Has(string icon, Color bg) { fx -= 48; var b = Ui.Panel("Has", c, bg, false, 2f); b.raycastTarget = false; At(b.rectTransform, fx, 14, 44, 44); Pic(b.transform, icon, 6, 6, 32); }
                var biz = p.Biz != null ? E.Get(p.Key) : null; var dark = new Color(0.06f, 0.08f, 0.14f, 0.88f);
                if (biz != null && (biz.evt >= 0 || biz.report >= 0)) Has("bell", Hud.Coral);
                if (p.Boat >= 0 && AtDock(p.Boat)) Has("anchor", dark);
                if (p.Home != null) { if (HasUp(p.Home, UpVault)) Has("locked", dark); if (HasUp(p.Home, UpGarage)) Has("automobile", dark); if (OwnsHome(p.Home) == 2) Has("luggage", Hud.Gold); }
            }
        }

        // ---------- One place ----------

        void OpenPlace(OwnPlace p, Action back = null)
        {
            var body = PhonePage(p.Name, "round-pushpin", back ?? OpenPhone);
            bool own = Owns(p);
            var big = PhotoCard(body, 0, 0, 520, PhoneH, PhotoOf(p), ArtOf(p), ColorOf(p), false, null);
            FlagTag(big, RegionOf(p), p.Land == "" ? "Home" : p.Land == "west" ? RegionName(RegionOf(p)) : CityOf(p.Land) + ", " + LandName(p.Land), 20, 20);
            Words(big, WhereOf(p), 24, PhoneH - 104, 470, 80, 28, Color.white, TextAnchor.LowerLeft);
            const float x0 = 540, w = PhoneW - x0, third = (w - 28) / 3;
            void Stat(int k, string icon, string value, string label)
            {
                var b = Box(body, x0 + k * (third + 14), 0, third, 112, Panel1); Pic(b.transform, icon, 22, 28, 56);
                Words(b.transform, value, 96, 20, third - 108, 42, 29, Color.white); Words(b.transform, label, 96, 60, third - 108, 30, 20, Hud.Muted);
            }
            var biz = p.Biz != null ? E.Get(p.Key) : null;
            Stat(0, "money-bag", p.Price > 0 ? "$" + p.Price.ToString("N0") : "Free", own ? p.Price > 0 ? "It cost" : "All yours" : Save.dealOn && p.Price > 0 ? "Dirty cash +25%" : "Price");
            Stat(1, p.Group == "Homes" ? "house" : p.Boat >= 0 ? BoatIcon(p) : p.Far != null ? p.Far.Pic : "briefcase", p.What, own ? p.Home != null && OwnsHome(p.Home) == 2 ? "Rented to vacationers" : "It's yours" : "For sale");
            if (p.Boat >= 0) Stat(2, "anchor", AtDock(p.Boat) ? "At the dock" : own ? "Dry stack" : "At Bayside", AtDock(p.Boat) ? "Ready to go" : own ? "In the water when you arrive" : "Bayside Yachts");
            else if (biz != null) Stat(2, "busts-in-silhouette", biz.staff.Count + " staff", Money(biz.lastProfit) + " yesterday");
            else if (p.Far != null) { int n = FarHome(p.Key); Stat(2, "sun", "$" + p.Far.Morning(Mathf.Max(1, n)).ToString("N0"), n > 0 ? "Every morning, level " + n + " of " + EuroBiz.Top : "Every morning"); }
            else if (p.Biz != null) Stat(2, "soap", "$" + p.Biz.Clean.ToString("N0"), "Cleans a day");
            else if (p.Shop >= 0) Stat(2, "soap", "$" + Shops[p.Shop].clean.ToString("N0"), "Cleans a night");
            else if (p.Home != null) { int n = 0; foreach (int bit in new[] { UpGarage, UpVault, UpBook, UpTunnel }) if (own && HasUp(p.Home, bit)) n++; Stat(2, "building-construction", n + " of 4", "Upgrades built"); }
            else Stat(2, "office-building", R.leases.Count + " leased", OfficeFloors.Length + " floors");

            // The trip, step by step.
            Words(body, "Your trip from here", x0 + 4, 134, 500, 40, 26, Color.white);
            var strip = Box(body, x0, 182, w, 236, Panel1);
            var steps = TripSteps(p); float sw = w / steps.Count;
            for (int i = 0; i + 1 < steps.Count; i++)
                for (float d = sw * (i + 0.5f) + 66; d < sw * (i + 1.5f) - 66; d += 22) { var dash = Ui.Panel("Dash", strip.transform, new Color(0.45f, 0.55f, 0.8f, 0.8f), false, 8f); dash.raycastTarget = false; At(dash.rectTransform, d, 78, 12, 5); }
            for (int i = 0; i < steps.Count; i++)
            {
                var (icon, name, sub) = steps[i]; float cx = sw * (i + 0.5f);
                var disc = Ui.Panel("Step", strip.transform, i == 0 ? Hud.Mint : new Color(0.2f, 0.27f, 0.43f), true); disc.type = Image.Type.Simple; disc.raycastTarget = false; At(disc.rectTransform, cx - 52, 28, 104, 104);
                Pic(disc.transform, icon, 24, 24, 56);
                Words(strip.transform, name, cx - sw / 2 + 4, 142, sw - 8, 36, 24, Color.white, TextAnchor.MiddleCenter); Words(strip.transform, sub, cx - sw / 2 + 4, 176, sw - 8, 32, 20, Hud.Muted, TextAnchor.MiddleCenter);
            }

            const float by = 438; float bh = (PhoneH - by - 14) / 2;
            var go = IconButton(body, x0, by, own ? w : w * 0.55f, bh, "compass", "Take me there", own ? Hud.Mint : Panel2, own ? Hud.Ink : Color.white, () => TakeMeThere(p), 32);
            if (!own)
            {
                bool can = CanBuy(Save, p.Price);
                IconButton(body, x0 + w * 0.55f + 14, by, w * 0.45f - 14, bh, "key", p.Price > 0 ? "Buy · " + ShortCash(p.Price) : "Get it", can ? Hud.Mint : Panel1, can ? Hud.Ink : Hud.Muted, () => BuyPlace(p), 30);
                IconButton(body, x0, by + bh + 14, w, bh, "world-map", "On the map", Panel2, Color.white, () => OpenMap(p.Land, MapKey(p)), 26);
                return;
            }
            var acts = new List<(string icon, string text, Action go)> { ("world-map", "On the map", () => OpenMap(p.Land, MapKey(p))) };
            Action self = () => OpenPlace(p, back);
            if (p.Biz != null) { acts.Add(("briefcase", "Run it", () => OpenFrom(self, () => OpenCeo(p.Key, 0)))); acts.Add(("busts-in-silhouette", "Staff", () => OpenFrom(self, () => OpenCeo(p.Key, 1)))); }
            else if (p.Far != null) { int n = FarHome(p.Key); if (n < EuroBiz.Top) acts.Add(("chart-increasing", p.Far.Grow + " · " + ShortCash(p.Far.GrowPrice(n)), () => { if (!CanBuy(Save, p.Far.GrowPrice(n))) { Toast(ShortBy(Save, p.Far.GrowPrice(n)), true); return; } GrowEuroBiz(p.Far); OpenPlace(p, back); })); }
            else if (p.Shop >= 0 || p.Group == "Offices") acts.Add(("briefcase", "Run it", () => OpenFrom(self, () => OpenRealtyApp(p.Shop >= 0 ? 2 : 0))));
            if (p.Home != null)
            {
                acts.Add(("building-construction", "Upgrades", () => OpenFrom(self, () => OpenHomeUps(p.Home))));
                int tab = p.Home.Kind == "beach" ? 3 : p.Home.Kind == "italy" ? 4 : p.Home.Kind == "sweden" ? 5 : p.Home.Kind == "cabin" ? 6 : -1;
                if (p.Home.Kind == "euro" && Owns(p)) acts.Add(("luggage", OwnsHome(p.Home) == 2 ? "Move back in" : "Rent it out", () => { LetFarHome(EuroHome.Of(p.Key)); OpenPlace(p, back); }));
                if (tab > 0) acts.Add(("luggage", OwnsHome(p.Home) == 2 ? "Move back in" : "Rent it out", () => OpenFrom(self, () => OpenRealtyApp(tab))));
                if (WestEstate.Home(p.Key) != null) acts.Add(("luggage", OwnsHome(p.Home) == 2 ? "Move back in" : "Rent it out", () => { LetWestHome(p.Home.K, OwnsHome(p.Home) == 1); self(); }));
                if (p.Key == "maple") acts.Add(("couch-and-lamp", "Rooms", () => OpenFrom(self, OpenUpgrades)));
            }
            float aw = (w - 14 * (acts.Count - 1)) / acts.Count;
            for (int i = 0; i < acts.Count; i++) IconButton(body, x0 + i * (aw + 14), by + bh + 14, aw, bh, acts[i].icon, acts[i].text, Panel2, Color.white, acts[i].go, 25);
        }

        /// What's between you and its front door.
        List<(string icon, string name, string sub)> TripSteps(OwnPlace p)
        {
            var steps = new List<(string, string, string)>(); string here = Save.abroad; int guard = 0;
            string Far(Vector3 a, Vector3 b) { float m = Flat(a - b).magnitude; return m < 1000 ? Mathf.RoundToInt(m / 10) * 10 + " m" : (m / 1000).ToString("0.0") + " km"; }
            bool door = DoorOf(p, out var at, out _); string own = p.Group == "Homes" ? "house-with-garden" : p.Boat >= 0 ? BoatIcon(p) : p.Far != null ? p.Far.Pic : p.Biz != null && BizPics.TryGetValue(p.Key, out var pic) ? pic : "office-building";
            if (here == p.Land) steps.Add((InCar ? "automobile" : here == "" ? "automobile" : "taxi", here == "" || InCar ? "Drive" : "Taxi", door ? Far(MapMe, at) : ""));
            while (here != p.Land && guard++ < 8)
            {
                string hop = NextHop(here, p.Land); bool rail = ByRail(here, hop);
                if (ByRoad(here, hop)) { steps.Add(("motorway", "Drive", "I-10 West tunnel")); here = hop; continue; }
                var gate = GateOf(here, rail);
                if (steps.Count == 0) steps.Add(("automobile", "Drive", Far(MapMe, gate)));
                steps.Add(rail ? ("luggage", CityOf(here), "Station") : ("passport-control", here == "" ? "Maple" : CityOf(here), "Airport"));
                steps.Add(rail ? ("locomotive", "Train to " + CityOf(hop), "$" + EuroNet.Direct(here, hop).Fare) : ("airplane", "Fly to " + (hop == "" ? "Maple City" : LandName(hop)), "from $" + Fare(here, hop, 0).ToString("N0")));
                here = hop;
                if (here == p.Land && here != "" && here != "norrland") { var land = LandMap.Of(here); if (land != null && door) steps.Add(("taxi", "Taxi", "$" + (12 + Mathf.RoundToInt(Flat(new Vector3(land.airX, 0, land.airZ) - at).magnitude / 1000 * 6)))); }
            }
            steps.Add((own, p.Group == "Homes" ? "Your place" : p.What, p.Boat >= 0 ? "End of the marina dock" : "Front door"));
            if (!Owns(p) && p.Group == "Homes") steps[steps.Count - 1] = (own, "The house", "Front door");
            return steps;
        }

        // ---------- Buying ----------

        void BuyPlace(OwnPlace p)
        {
            if (Owns(p)) return;
            if (!CanBuy(Save, p.Price)) { Toast(ShortBy(Save, p.Price), true); return; }
            if (p.Key == "tower" || p.Key == "halden") { OpenFrom(() => OpenPlace(p), () => OpenRealtyApp(0)); return; }   // pay in full, or with the bank
            if (p.Key == "cottage") { TakeMeThere(p); return; }
            if (p.Far != null) { BuyEuroBiz(p.Far); return; }
            if (p.Boat >= 0) { if (p.Boat < Yachts.Length) BuyYacht(p.Boat); else BuySport(); return; }
            if (p.Biz != null) { BuyBiz(p.Key); return; }
            if (p.Shop >= 0) { BuyShop(p.Key); return; }
            switch (p.Home.Kind)
            {
                case "villa": BuyVilla(); break;
                case "beach": BuyBeachHome(p.Home.K); break;
                case "cabin": BuyCabin(p.Home.K); break;
                case "italy": BuyItalyHome(p.Home.K); break;
                case "sweden": BuySwedenHome(p.Home.K); break;
                case "euro": BuyFarHome(EuroHome.Of(p.Key)); break;
                case "west": BuyWestHome(p.Home.K); break;
            }
        }

        /// Called wherever a home or business is bought: says what it is, which country it's in and the way there.
        void JustBought(string key)
        {
            var p = PlaceOf(key);
            if (p == null) return;
            Save.lastPlace = key;
            Dash.PinsChanged();
            if (!Shooting || OnlyShots == "phone" || OnlyShots == "yachts") bought = key;      // shown a moment later, over whatever screen sold it to you
        }

        string bought;

        void ShowBought(string key)
        {
            var p = PlaceOf(key);
            var layer = Hud.OpenOverlay("It's yours");
            var bg = Ui.Panel("Back", layer, Shapes.Hex("#0D1424")); bg.sprite = null; Ui.Stretch(bg.rectTransform, -200, -200, -100, -100);
            var photo = PhotoOf(p);
            if (photo != null)
            {
                var img = Ui.Rect("Photo", layer).gameObject.AddComponent<Image>(); img.sprite = photo; img.raycastTarget = false;
                Ui.Place(img.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(120, 0), new Vector2(1500, 1500 * photo.rect.height / photo.rect.width));
                var side = Ui.Rect("Side", layer).gameObject.AddComponent<Image>(); side.sprite = Fade; side.raycastTarget = false; side.color = new Color(1, 1, 1, 1);
                Ui.Place(side.rectTransform, new Vector2(1, 0.5f), Center, new Vector2(-630, 0), new Vector2(1500, 1500)); side.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
                Instantiate(side.gameObject, layer).name = "Side 2";      // twice, so the photo's edge melts all the way into the dark
                var veil = Ui.Panel("Veil", layer, new Color(0.05f, 0.08f, 0.14f, 0.45f)); veil.sprite = null; veil.raycastTarget = false; Ui.Stretch(veil.rectTransform, -200, -200, -100, -100);
            }
            var box = Ui.Rect("Words", layer); Ui.Place(box, Center, Center, Vector2.zero, new Vector2(PageW, PageH));
            Pic(box, "party-popper", 60, 56, 86); Words(box, "It's yours", 166, 62, 500, 74, 40, Hud.Gold);
            Words(box, p.Name, 60, 158, 900, 100, 82, Color.white);
            Flag(box, RegionOf(p), 60, 282, 74); Words(box, p.Land == "west" || p.Land == Save.abroad && p.Land == "" ? "It's in " + WhereOf(p) : "It's in " + CityOf(p.Land) + ", " + LandName(p.Land), 154, 276, 800, 62, 40, Color.white);
            bool far = p.Land != Save.abroad;
            Words(box, far ? "You're in " + (Save.abroad == "" ? "Maple City" : LandName(Save.abroad)) + " right now. We'll get you there step by step." : p.Boat >= 0 ? "The keys are in her. Take her out any time." : p.Biz != null ? p.Biz.Boss + " left the keys at the front desk." : "The keys are under the mat.", 60, 346, 880, 50, 26, Hud.Muted, TextAnchor.MiddleLeft, false);
            IconButton(box, 60, 540, 450, 130, "compass", "Take me there", Hud.Mint, Hud.Ink, () => TakeMeThere(p), 36);
            IconButton(box, 530, 540, 330, 130, "world-map", "See on map", new Color(0.16f, 0.21f, 0.34f), Color.white, () => OpenMap(p.Land, MapKey(p)), 28);
            if (DoorOf(p, out var at, out _))
            {
                var frame = PhotoCard(box, 1010, 110, 590, 560, null, null, Color.white, false, () => OpenMap(p.Land, MapKey(p))); frame.GetComponent<Image>().color = Color.white;
                var inner = (RectTransform)frame.Find("Frame"); Ui.Stretch(inner, 8, 8, 8, 8);
                MapInto(frame, p.Land, Flat2(at), 1.1f, 574, 544); Destroy(inner.Find("Fade").gameObject);
                MapPhotoPin(frame, p, 295, 264, 96);
            }
            Hud.RoundButton(layer, "close", new Color(0, 0, 0, 0.5f), Color.white, 72, Hud.CloseModal, out var x);
            Ui.Place(x.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -30), new Vector2(72, 72));
        }

        /// A round photo on a map with a ring (green for a home, gold for a business) and its name under it.
        void MapPhotoPin(Transform p, OwnPlace m, float x, float y, float size)
        {
            var ring = Ui.Panel("Ring", p, m.Group == "Homes" ? Hud.Mint : Hud.Gold, true); ring.type = Image.Type.Simple; ring.raycastTarget = false; At(ring.rectTransform, x - size / 2, y - size / 2, size, size);
            RoundPhoto(ring.transform, m, size - 12, 6);
            Words(p, m.Name, x - 160, y + size / 2 + 4, 320, 36, 22, Hud.Ink, TextAnchor.MiddleCenter);
        }

        static void RoundPhoto(Transform ring, OwnPlace m, float size, float inset)
        {
            var disc = Ui.Panel("Disc", ring, ColorOf(m), true); disc.type = Image.Type.Simple; disc.raycastTarget = false; Ui.Stretch(disc.rectTransform, inset, inset, inset, inset);
            disc.gameObject.AddComponent<Mask>(); var photo = PlacePhoto(m.Key);
            if (photo == null) { var a = Hud.Art(disc.transform, ArtOf(m), Vector2.zero, size * 0.7f); a.rectTransform.anchorMin = new Vector2(0.14f, 0.14f); a.rectTransform.anchorMax = new Vector2(0.86f, 0.86f); a.rectTransform.offsetMin = a.rectTransform.offsetMax = Vector2.zero; return; }
            var img = Ui.Rect("Photo", disc.transform).gameObject.AddComponent<Image>(); img.raycastTarget = false; ShowPhoto(img, photo, new Vector2(size, size), ArtOf(m));
        }

        // ---------- Take me there ----------

        class TripTo { public string Name, Land; public Vector3 At; public float Face; }

        string tripLand; float tripClock; bool tripAsk;

        TripTo Trip
        {
            get
            {
                var f = (Save.trip ?? "").Split('|'); if (f.Length < 6) return null;
                float N(int i) => float.TryParse(f[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0;
                return new TripTo { Land = f[0], At = new Vector3(N(1), N(2), N(3)), Face = N(4), Name = f[5] };
            }
        }

        void TakeMeThere(OwnPlace p)
        {
            if (!DoorOf(p, out var at, out float face)) { Toast("There's no road to " + p.Name + " yet.", true); return; }
            // The yacht you're heading for has to be in the water when you get there.
            if (p.Boat >= 0 && Owns(p) && !AtDock(p.Boat) && !ToSlip(p.Boat)) return;
            TakeMeThere(p.Name, p.Land, at, face);
        }

        void TakeMeThere(string name, string land, Vector3 at, float face)
        {
            Hud.CloseModal(); mapPad = null;
            string S(float v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            Save.trip = land + "|" + S(at.x) + "|" + S(at.y) + "|" + S(at.z) + "|" + S(face) + "|" + name.Replace('|', ' ');
            tripAsk = true; TripNext();
        }

        /// Where you go next on the way there: by rail between cities on the same tracks, else by way of the nearest airport.
        static string NextHop(string here, string to)
        {
            // The West is a drive from home; everywhere else goes by way of home.
            if (here == "west") return ""; if (to == "west") { if (here == "") return "west"; to = ""; }
            // By train when the whole way takes a third of a day at most, or when no plane gets you any closer.
            string from = EuroNet.Hub(here), goal = EuroNet.Hub(to); var way = EuroNet.Way(here, to, out float minutes);
            if (way != null && (minutes <= 480 || from == goal)) return way[0];
            if (here == from) return goal;
            return EuroNet.Way(here, from, out _)?[0] ?? from;
        }

        /// California is a drive away: the freeway goes under the mountains, no plane and no ticket.
        static bool ByRoad(string a, string b) => a == "west" && b == "" || a == "" && b == "west";
        static Vector3 RoadGate(string here) => here == "west" ? West.W(West.TubeX, 0, West.PortalZ - 20) : WestDive.Mouth + new Vector3(-6, 0, 0);

        static bool ByRail(string a, string b) => EuroNet.Direct(a, b) != null && (EuroNet.RailOnly(a) || EuroNet.RailOnly(b) || EuroNet.Direct(a, b).Minutes <= 480);

        /// Where you leave a country from: the airport doors, or the station.
        Vector3 GateOf(string land, bool train)
        {
            if (land == "") return PocketPet.Town.TerminalStand;
            if (train && EuroNet.On(land) != null) { var l = LandOf(land); return l.Built && l.Line != null ? l.Line.Stops[0].Front : l.DoorStand; }
            var m = LandMap.Of(land); return m != null ? new Vector3(m.airX, m.airY, m.airZ) : LandOf(land).DoorStand;
        }

        /// The next leg of your trip, from wherever you are now.
        void TripNext()
        {
            var t = Trip; if (t == null) return;
            string here = Save.abroad; tripLand = here;
            if (here == t.Land)
            {
                if (airIn != null || Inside && here != "") { tripAsk = true; tripLand = null; Toast(airIn != null ? "Head out of the airport. The way to " + t.Name + " starts outside." : "Head outside. The way to " + t.Name + " starts there."); return; }
                if (tripAsk && LandHere != null && !InCar && !suitOn && Flat(t.At - MePos).magnitude > 150) { tripAsk = false; TripRideDial(t); return; }
                tripAsk = false; WayToDoor(t); return;
            }
            string hop = NextHop(here, t.Land); bool rail = ByRail(here, hop); string goal = hop == "" ? "home" : LandName(hop);
            if (ByRoad(here, hop)) { tripAsk = false; var gate0 = RoadGate(here); gate0.y = 0; SetWaypoint(gate0, (suitOn ? "" : "The freeway tunnel, then ") + t.Name, () => { }); return; }
            if (!rail && !(Save.ticketTo == hop && Save.ticketFrom == here && HasTicket))
            {
                if (tripAsk) { tripAsk = false; PickFare(hop); }      // BuyTicket carries on from here
                return;
            }
            tripAsk = false;
            if (rail) { RailTo(EuroNet.On(hop).City); return; }
            if (airIn != null) { Toast(Save.checkedIn ? "Your flight to " + CityOf(hop) + " leaves from Gate " + MyGate + "." : "Check in at a desk for your flight to " + CityOf(hop) + "."); return; }
            SetWaypoint(GateOf(here, rail), AirportName(here) + ", then fly " + (hop == "" ? "home" : "to " + goal), () => Toast("Go in and check in for your flight to " + CityOf(hop) + "."));
        }

        void WayToDoor(TripTo t) => SetWaypoint(t.At, t.Name, () => Save.trip = "");

        /// In the right country but not at the door: how do you want to go?
        void TripRideDial(TripTo t)
        {
            float km = Flat(t.At - MePos).magnitude / 1000; int fare = 12 + Mathf.RoundToInt(km * 6); var land = LandHere;
            var items = new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Taxi", Icon = "taxi", Tag = "$" + fare, Sub = "Right to the front door", Tint = Hud.Mint, Enabled = CanBuy(Save, fare), Pick = () => { Save.trip = ""; TaxiTo(land, new AwayPlace { Name = t.Name, Go = t.At, Face = t.Face }, fare); } },
                new RadialDial.Item { Label = "Walk", Icon = "man-running", Tag = km.ToString("0.0") + " km", Sub = "Follow the blue arrow", Pick = () => WayToDoor(t) },
            };
            if (renting && MyCar != null) items.Add(new RadialDial.Item { Label = "Your rental", Icon = "automobile", Sub = "It's parked where you left it. The way shows once you drive", Pick = () => WayToDoor(t) });
            else if (land.Id != "norrland" && land.Id != "west") items.Add(new RadialDial.Item { Label = "Rent a car", Icon = "automobile", Tag = "$90", Sub = "From the desk by the airport", Pick = () => SetWaypoint(land.Rental + new Vector3(0, 0, 1.4f), "Car rental, then " + t.Name, () => WayToDoor(t)) });
            Hud.OpenDial("To " + t.Name, items, new RadialDial.Options { Icon = "compass", Closed = () => WayToDoor(t) });
        }

        /// Carries the trip on by itself once you're off the plane or the train and outside.
        void TripTick()
        {
            PhotosTick();
            if (bought != null && !InCar && !flying) { var key = bought; bought = null; ShowBought(key); }
            tripClock -= Time.unscaledDeltaTime; if (tripClock > 0) return; tripClock = 0.5f; if (InClouds) return;
            if (string.IsNullOrEmpty(Save.trip) || flying || boarded || Hud.Busy || airIn != null || Inside && Save.abroad != "") return;
            if (tripLand == Save.abroad || Save.abroad != "" && LandHere == null) return;
            bool resumed = tripLand == null && !tripAsk; tripAsk = !resumed; TripNext();
        }
    }
}
