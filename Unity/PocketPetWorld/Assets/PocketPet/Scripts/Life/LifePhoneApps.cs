using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The phone's apps: For Sale, Travel, Rides, Work, People, Money, Me and Street. Each is one page of
    /// photos and pictures; anything deeper opens the older screen for it, with an arrow back.
    public partial class Life
    {
        // ---------- For Sale ----------

        string saleLand, saleGroup = "Homes", salePick;

        void OpenForSale()
        {
            if (saleLand == null || saleLand == "west") saleLand = RegionHere;
            var body = PhonePage("For Sale", "house-with-garden");
            List<OwnPlace> Open(string land, string group) => EveryPlace.FindAll(p => RegionOf(p) == land && p.Key != "west0" && p.Boat < 0 && (group == null || p.Group == group) && !Owns(p));
            float x = 0;
            // Only the one you are looking at says its name: the others are flags.
            string Says(string l) => saleLand == l ? RegionName(l) : ""; float chips = PhoneW - (saleLand == "" ? 606 : 404) - 10; var regions = new List<string>(NationIds); regions.InsertRange(1, new[] { WestEstate.CA, WestEstate.TX, WestEstate.CO }); var offers = regions.FindAll(l => l == "" || l == saleLand || Open(l, null).Count > 0); float all = 0; foreach (var l in offers) all += LandChipWide(Says(l), 1); var strip = all > chips ? Drag(body, 0, 0, chips, 66, new Vector2(all, 66), "salelands") : body;
            foreach (var land in offers) { var l = land; x += LandChip(strip, x, 0, l, Says(l), Open(l, null).Count, saleLand == l, () => { saleLand = l; salePick = null; OpenForSale(); }); }
            if (saleLand != "" && saleGroup == "Offices") saleGroup = "Homes";
            x = PhoneW;
            foreach (var (g, icon) in new[] { ("Offices", "office-building"), ("Business", "briefcase"), ("Homes", "house-with-garden") })
            {
                if (g == "Offices" && saleLand != "") continue;
                string k = g; float w = 190; x -= w; bool on = saleGroup == k; IconButton(body, x, 0, w, 62, icon, k, on ? Hud.Mint : Panel1, on ? Hud.Ink : Color.white, () => { saleGroup = k; salePick = null; OpenForSale(); }, 23); x -= 12;
            }
            var list = Open(saleLand, saleGroup); list.Sort((a, b) => a.Price.CompareTo(b.Price));
            const float top = 80, mw = 730; float h = PhoneH - top;
            if (list.Count == 0) { CardWords(PhotoCard(body, 0, top, PhoneW, h, PlacePhoto("app-places"), null, Panel1, false, OpenMyPlaces), "It's all yours", "Nothing left to buy here", 40); return; }
            var pick = list.Find(p => p.Key == salePick) ?? list[0]; 
            // The map: every price where it is. The far north has its own piece of map.
            string shown = pick.Land; var spots = new List<(OwnPlace p, Vector2 at)>(); Vector2 lo = new Vector2(1e9f, 1e9f), hi = -lo;
            foreach (var p in list) if (p.Land == shown && DoorOf(p, out var at, out _)) { var v = Flat2(at); spots.Add((p, v)); lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); }
            var map = PhotoCard(body, 0, top, mw, h, null, null, Panel1, false, () => OpenMap(shown, pick.Key));
            if (spots.Count > 0)
            {
                var mid = (lo + hi) / 2; float scale = Mathf.Min(1.2f, Mathf.Min((mw - 170) / Mathf.Max(1, hi.x - lo.x), (h - 220) / Mathf.Max(1, hi.y - lo.y))); mid.y -= 40 / scale;
                MapInto(map, shown, mid, scale, mw, h); ShadeBottom(map);
                // The picked one first, then as many price tags as fit; the rest are dots you can still tap.
                spots.Sort((a, b) => (b.p == pick).CompareTo(a.p == pick)); var taken = new List<Rect>(); Transform picked = null;
                foreach (var (p, at) in spots)
                {
                    var v = (at - mid) * scale; bool on = p == pick; float px = mw / 2 + v.x, py = h / 2 - v.y;
                    var room = new Rect(px - (on ? 60 : 46), py - (on ? 26 : 20), on ? 120 : 92, on ? 52 : 40);
                    if (taken.Exists(r => r.Overlaps(room)))
                    {
                        var dot = Ui.Panel("Dot", map, Color.white, true); dot.type = Image.Type.Simple; At(dot.rectTransform, px - 11, py - 11, 22, 22); Ui.Shadow(dot, 0.35f, 2); dot.transform.SetSiblingIndex(1);
                        dot.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.5f); salePick = p.Key; OpenForSale(); });
                        continue;
                    }
                    taken.Add(room);
                    var tag = Box(map, px - (on ? 58 : 44), py - (on ? 24 : 18), on ? 116 : 88, on ? 48 : 36, on ? Hud.Gold : Color.white, () => { salePick = p.Key; OpenForSale(); });
                    Ui.Shadow(tag, 0.35f, 3); Ui.Stretch(Ui.Label("Price", tag.transform, ShortCash(p.Price), on ? 23 : 17, Hud.Ink, true).rectTransform); if (on) picked = tag.transform;
                }
                if (picked != null) picked.SetAsLastSibling();
            }
            Pic(map, "round-pushpin", 16, h - 66, 44); Words(map, pick.Name + " is in " + WhereOf(pick), 70, h - 72, mw - 90, 56, 24, Color.white);
            // The photos.
            const float cw = 420, gap = 14; float ch = (h - gap) / 2 - 24, gx = mw + 16;
            var grid = Drag(body, gx, top, PhoneW - gx, h - 98, new Vector2(PhoneW - gx, Mathf.Max(h - 98, (list.Count + 1) / 2 * (ch + gap) - gap)), "forsale");
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                var c = PhotoCard(grid, i % 2 * (cw + gap), i / 2 * (ch + gap), cw, ch, PhotoOf(p), ArtOf(p), ColorOf(p), p == pick, () => { if (p == pick) OpenPlace(p, OpenForSale); else { salePick = p.Key; OpenForSale(); } });
                PriceTag(c, p.Price > 0 ? "$" + p.Price.ToString("N0") : "Free", 14, 14); CardWords(c, p.Name, p.What);
            }
            bool can = CanBuy(Save, pick.Price); float bw = (PhoneW - gx - gap) / 2;
            IconButton(body, gx, PhoneH - 84, bw, 84, "camera", "Look closer", Panel2, Color.white, () => OpenPlace(pick, OpenForSale), 27);
            IconButton(body, gx + bw + gap, PhoneH - 84, bw, 84, "key", pick.Price > 0 ? "Buy it · " + ShortCash(pick.Price) : "Go get it", can ? Hud.Mint : Panel1, can ? Hud.Ink : Hud.Muted, () => BuyPlace(pick), 28);
        }

        // ---------- Travel ----------

        void OpenTravelApp()
        {
            var body = PhonePage("Travel", "airplane"); string here = Save.abroad;
            var goes = new List<(string land, string name, string sub, string photo, string price, bool train)>();
            string Mine(string land) { var p = EveryPlace.FindAll(q => q.Land == land && Owns(q)); return p.Count == 0 ? null : p.Count == 1 ? "You own " + p[0].Name + " here" : "You own " + p.Count + " places here"; }
            if (here != "west" && !EuroNet.RailOnly(here))
                foreach (var land in Nations.FlightsFrom(here))
                    goes.Add((land, land == "" || Nations.In(land).Main == land ? LandName(land) : CityOf(land), Mine(land) ?? AirportName(land), land == "" ? "travel-home" : "travel-" + (Nations.In(land).Main == land ? Nation(land) : land), "from $" + Fare(here, land, 0).ToString("N0"), false));
            var rail = Abroad.Here != null && Abroad.Here.Id == here && Abroad.Here.Built && !EuroAboard ? Abroad.Here.Line : null; int cards = goes.Count + (rail != null ? 1 : 0);
            // Up to three cards fill the page; with more places to go the pictures slide sideways and the rail map stays put.
            const float gap = 18; bool slide = cards > 3; float h = PhoneH - 146, railW = slide ? 640 : 0, w = slide ? 430 : (PhoneW - gap * (cards - 1)) / Mathf.Max(1, cards);
            if (rail != null) RailCard(body, slide ? PhoneW - railW : goes.Count * (w + gap), 0, slide ? railW : w, h, rail);
            float show = PhoneW - (slide && rail != null ? railW + gap : 0); var row = slide ? Drag(body, 0, 0, show, h, new Vector2(goes.Count * (w + gap) - gap, h), "travel") : body;
            for (int i = 0; i < goes.Count; i++)
            {
                var (land, name, sub, photo, price, train) = goes[i]; bool booked = HasTicket && !train && Save.ticketTo == land && Save.ticketFrom == here;
                var c = PhotoCard(row, i * (w + gap), 0, w, h, PlacePhoto(photo), ActIcons.Art(train ? "locomotive" : "airplane"), Shapes.Hex("#2D6CDF"), booked, () => Book(land, train));
                PriceTag(c, booked ? "Booked" : price, 20, 20);
                var disc = Ui.Panel("Stamp", c, new Color(0.08f, 0.12f, 0.22f, 0.9f), true); disc.type = Image.Type.Simple; disc.raycastTarget = false; At(disc.rectTransform, w - 118, 20, 98, 98); Pic(disc.transform, train ? "locomotive" : "airplane", 21, 21, 56);
                Flag(c, land, 24, h - 106, 66); Words(c, name, 106, h - 116, w - 120, 62, 46, Color.white); Words(c, sub, 26, h - 54, w - 44, 36, 23, new Color(0.85f, 0.9f, 1), TextAnchor.MiddleLeft, false);
            }
            // The passport: a stamp from every country you've landed in.
            float py = PhoneH - 128; var pass = Box(body, 0, py, 1040, 128, Panel1); Pic(pass.transform, "passport-control", 22, 30, 68); Words(pass.transform, "Passport", 108, 34, 160, 60, 28, Color.white);
            var pages = NationIds; pages.Add("norrland"); float sx = 0; var book = Drag(pass.transform, 280, 0, 748, 128, new Vector2(Mathf.Max(748, pages.Count * 186), 128), "passport");
            foreach (var land in pages)
            {
                bool got = land == "" || Save.stamps.Contains(land) || land != "norrland" && Nation(here) == land || here == land;
                var s = Box(book, sx, 24, 172, 80, got ? new Color(1, 1, 1, 0.12f) : new Color(1, 1, 1, 0.03f)); s.rectTransform.pivot = Center; s.rectTransform.anchoredPosition = new Vector2(sx + 86, -64); s.rectTransform.localRotation = Quaternion.Euler(0, 0, got ? (land.Length % 3 - 1) * 3 : 0);
                if (got) { Flag(s.transform, land, 14, 23, 50); Words(s.transform, land == "norrland" ? "Kiruna" : LandName(land), 74, 0, 92, 80, 22, Color.white); } else Pic(s.transform, "locked", 64, 18, 44).color = new Color(1, 1, 1, 0.4f);
                sx += 186;
            }
            if (HasTicket) IconButton(body, 1058, py, PhoneW - 1058, 128, "luggage", airIn != null ? Save.checkedIn ? "Gate " + MyGate : "Check in now" : "To the airport", Hud.Mint, Hud.Ink, () =>
            {
                Hud.CloseModal();
                if (airIn != null) Toast(Save.checkedIn ? "Seat " + MySeat + ", Gate " + MyGate + "." : "Check in at a desk or a machine here in the hall."); else SetWaypoint(GateOf(here, false), AirportName(here), () => Toast("Go in and check in for your flight to " + CityOf(Save.ticketTo) + "."));
            }, 32);
            else IconButton(body, 1058, py, PhoneW - 1058, 128, "spiral-calendar", "Departures board", Panel2, Color.white, () => TicketMenu(), 30);
        }

        /// Every city the trains go to from here, on glowing lines, just as they lie on the map. Tap one: the next train goes there and the way to its track is on your map.
        void RailCard(Transform body, float x, float y, float w, float h, EuroRail line)
        {
            var me = MePos; int from = 0; for (int i = 1; i < line.Count; i++) if ((line.Stops[i].Front - me).sqrMagnitude < (line.Stops[from].Front - me).sqrMagnitude) from = i; var stop = line.Stops[from]; var here = EuroNet.Of(stop.City);
            var c = PhotoCard(body, x, y, w, h, null, null, Shapes.Hex("#101A2E"), false, null); var near = EuroNet.From(stop.City).ConvertAll(EuroNet.Of); near.Add(here);
            Vector2 lo = here.Map, hi = here.Map; foreach (var p in near) { lo = Vector2.Min(lo, p.Map); hi = Vector2.Max(hi, p.Map); } float top = 84, foot = 96, per = Mathf.Max((hi.x - lo.x) / Mathf.Max(60, w - 210), (hi.y - lo.y) / (h - top - foot - 90)); var middle = (lo + hi) / 2; var at = new Vector2(w / 2, -(top + (h - top - foot) / 2) + 14);
            Vector2 Spot(Vector2 where) => at + (where - middle) / per; var bits = new List<MapArt.Bit>();
            // Cities close together move apart until every name can be read.
            var km = new Dictionary<EuroNet.Place, Vector2>(); foreach (var p in near) km[p] = p.Map;
            for (int turn = 0; turn < 24; turn++) for (int i = 0; i < near.Count; i++) for (int j = i + 1; j < near.Count; j++) { var d = (km[near[j]] - km[near[i]]) / per; if (Mathf.Abs(d.x) > 200 || Mathf.Abs(d.y) >= 62) continue; var push = new Vector2(0, (62 - Mathf.Abs(d.y)) / 2 * (d.y < 0 ? -1 : 1) * per); km[near[i]] -= push; km[near[j]] += push; }
            float highest = top + 26, lowest = h - foot - 20; foreach (var p in near) { var q = -(at.y + (km[p].y - middle.y) / per); q = Mathf.Clamp(q, highest, lowest); km[p] = new Vector2(km[p].x, middle.y + (-q - at.y) * per); }
            // Lines bow a little, like the real ones; those from here glow brightest.
            void Track(Vector2 a, Vector2 b, bool mine) { var side = new Vector2(b.y - a.y, a.x - b.x) * 0.09f; Vector2 On(float t) => Vector2.Lerp(a, b, t) + side * (4 * t * (1 - t)); foreach (var (half, tint) in mine ? new[] { (11f, new Color(0.35f, 0.75f, 1, 0.16f)), (6.5f, new Color(0.35f, 0.75f, 1, 0.3f)), (2.6f, new Color(0.8f, 0.95f, 1, 1)) } : new[] { (1.8f, new Color(0.35f, 0.6f, 0.9f, 0.45f)) }) for (int i = 0; i < 16; i++) bits.Add(new MapArt.Bit { A = On(i / 16f), B = On((i + 1.05f) / 16f), Half = half * per, C = tint }); }
            for (int i = 0; i < near.Count; i++) for (int j = i + 1; j < near.Count; j++) if (near[i] != here && near[j] != here && EuroNet.Between(near[i].City, near[j].City) != null) Track(km[near[i]], km[near[j]], false); foreach (var p in near) if (p != here) Track(km[here], km[p], true);
            var art = new GameObject("Line", typeof(RectTransform)).AddComponent<MapArt>(); art.transform.SetParent(c, false); art.raycastTarget = false; Ui.Place(art.rectTransform, new Vector2(0, 1), Center, at, new Vector2(w, h)); art.Show(bits, 0, bits.Count, middle, 1 / per);
            foreach (var p in near)
            {
                var q = Spot(km[p]); bool mine = p == here; var hop = mine ? null : EuroNet.Between(stop.City, p.City); string city = p.City; bool right = q.x < w - 190; float dir = right ? 1 : -1;
                var dot = Ui.Panel("Station", c, mine ? Hud.Mint : Color.white, true); dot.type = Image.Type.Simple; dot.raycastTarget = false; Ui.Place(dot.rectTransform, new Vector2(0, 1), Center, q, Vector2.one * (mine ? 36 : 28));
                var name = Ui.Label("City", c, city, 31, mine ? Hud.Mint : Color.white, true, right ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight); Ui.Place(name.rectTransform, new Vector2(0, 1), new Vector2(right ? 0 : 1, 0.5f), q + new Vector2(dir * 26, hop != null ? 12 : 0), new Vector2(170, 40)); if (hop == null) continue;
                int m = Mathf.RoundToInt(hop.Minutes); var info = Ui.Label("Fare", c, "$" + hop.Fare + "  ·  " + (m >= 60 ? m / 60 + " h " : "") + m % 60 + " min", 21, new Color(0.7f, 0.86f, 1), false, right ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight); Ui.Place(info.rectTransform, new Vector2(0, 1), new Vector2(right ? 0 : 1, 0.5f), q + new Vector2(dir * 26, -19), new Vector2(190, 28)); info.horizontalOverflow = HorizontalWrapMode.Overflow;
                var tap = Ui.Panel("Go to " + city, c, new Color(1, 1, 1, 0.001f)); Ui.Place(tap.rectTransform, new Vector2(0, 1), Center, q + new Vector2(dir * 78, 0), new Vector2(230, 92)); var go = tap.gameObject.AddComponent<Button>(); go.transition = Selectable.Transition.None; go.onClick.AddListener(() => { Hud.CloseModal(); RailTo(city); });
            }
            Pic(c, "railway-track", 22, 20, 54); Words(c, stop.Name, 90, 22, w - 110, 52, 27, Color.white);
            // The next two trains and where they go.
            var rows = new Text[2]; for (int i = 0; i < 2; i++) { Pic(c, "locomotive", 24 + i * (w - 30) / 2, h - 70, 40); rows[i] = Words(c, "", 74 + i * (w - 30) / 2, h - 74, (w - 30) / 2 - 60, 48, 23, new Color(0.85f, 0.9f, 1)); }
            c.gameObject.AddComponent<Ticker>().Tick = () => { int first = line.LeavesIn(0, from, euroTime) < line.LeavesIn(1, from, euroTime) ? 0 : 1; for (int i = 0; i < 2; i++) { int t = (first + i) % 2, s = Mathf.CeilToInt(line.LeavesIn(t, from, euroTime)); string text = EuroCityFor(line, from, EuroTurn(line, t, from)) + "  " + s / 60 + ":" + (s % 60).ToString("00"); if (rows[i].text != text) rows[i].text = text; } };
        }

        /// Keeps a picture on the phone moving while it's open.
        class Ticker : MonoBehaviour { public Action Tick; void Update() => Tick?.Invoke(); }

        void Book(string land, bool train)
        {
            if (!train) { if (HasTicket && Save.ticketTo == land && Save.ticketFrom == Save.abroad) { Toast("You have a ticket to " + CityOf(land) + ". Check in at " + AirportName(Save.abroad) + "."); return; } PickFare(land); return; }
            Hud.CloseModal(); RailTo(CityOf(land));
        }

        // ---------- Rides ----------

        string ridesPick;

        void OpenRidesApp()
        {
            var body = PhonePage("Rides", "automobile");
            var all = new List<(string key, string name, string where, string why, string land, Func<Transform, GameObject> model, Action call)>();
            string bikes = BikeBlocked(), cars = CarCallBlocked();
            string Kept(int garage) { if (CarBays.ById(garage) is Trailer on) return "With " + on.Name; var g = garage > 0 ? ParkingGarage.All.Find(x => x.Id == garage) : null; return g != null ? g.Name : Save.garage >= 2 ? "Your car vault" : "At home"; }
            if (renting && rental != null) all.Add(("rental", rental.Spec.Full, "Your rental in " + LandName(Save.abroad), "It's parked where you left it", Save.abroad, r => { var o = Car.Spawn(r, rental.Spec, r.position, 0); o.Running = false; o.enabled = false; Car.All.Remove(o); return o.gameObject; }, () => { }));
            var mine = PackCurrent(); var real = OwnedOne(); bool here = real != null && LandHere != null && LandHere.Area.Contains(Flat2(real.transform.position));
            if (Save.carClaimed) all.Add((CarKey(mine), CarName(Save.car), carStolen ? MateName + " has it" : Save.repo ? "Repossessed" : InCar && !riding ? "You're in it" : real != null && (here || Save.abroad == "" && !riding && Save.carGarage == 0) ? Town.District(real.transform.position) : Kept(Save.carGarage),
                cars ?? (carStolen ? MateName + " has it right now" : Save.repo ? "Pay your bills to get it back" : Arriving(MyCar) ? "Already on its way" : null), here ? Save.abroad : "", r => CarForPhoto(r, mine), () => CallCar(-1)));
            if (superCar != null && Save.garage >= 2) { var ph = Save.phantom ?? new OwnedCar(); all.Add(("ride-phantom" + CarKey(ph), SuperSpec.Full, "Your car vault", cars ?? (Arriving(superCar) ? "Already on its way" : null), "", PhantomPhoto, CallPhantom)); }
            for (int i = 0; i < Save.fleet.Count; i++) { int idx = i; var o = Save.fleet[i]; all.Add((CarKey(o) + "#" + i, CarName(o.model), Kept(o.garage), cars, "", r => CarForPhoto(r, o), () => CallCar(idx))); }
            all.Insert(Mathf.Min(1, all.Count), ("ride-trail", "Mountain bike", "Ready anywhere", bikes, Save.abroad, BikePhoto, CallBike));
            all.Insert(Mathf.Min(2, all.Count), ("ride-moto", "Dirt bike", "Ready anywhere", bikes, Save.abroad, MotoPhoto, CallMoto));
            for (int i = 0; i < Save.motos.Count; i++) { var o = Save.motos[i]; all.Insert(Mathf.Min(2 + i, all.Count), (MotoKey(o) + "#m" + i, Motorcycles.All[o.model].Full, "Ready anywhere", bikes, Save.abroad, r => MotoPhotoOf(r, o), () => CallMoto(o))); }

            if (MyCar != null && !riding && !boating) all.Insert(Mathf.Min(1, all.Count), ("help-fuel", "Roadside fuel-up", "Comes to your car  ·  $" + HelpCost, RoadsideBlocked(), "", r => HelpPhoto(r, FuelTruck, c => DressFuelTruck(c)), CallFuel));

            int at = Mathf.Max(0, all.FindIndex(r => r.key == ridesPick)); var pick = all[at];
            RectTransform Model(Transform p, float x, float y, float w, float h, int i, bool on, Action click)
            {
                var r = all[i]; var c = PhotoCard(p, x, y, w, h, null, null, Shapes.Hex("#3A4A6B"), on, click); var frame = c.Find("Frame"); int cut = r.key.LastIndexOf('#');
                var raw = Photo.Into(frame, Center, new Vector2(0, h * 0.06f), new Vector2(w, h * 0.9f), cut > 0 ? r.key.Substring(0, cut) : r.key, Shapes.Hex("#53688F"), r.model, 145, 10); raw.transform.SetAsFirstSibling();
                Flag(c, r.land, 16, 16, 48); return c;
            }
            var big = Model(body, 0, 0, 560, PhoneH, at, true, null); CardWords(big, pick.name, pick.why ?? pick.where, 34, 108);
            IconButton(big, 20, PhoneH - 108, 520, 88, pick.key.StartsWith("ride-trail") ? "bicycle" : pick.key == "help-fuel" ? "fuel-pump" : "automobile", pick.key == "rental" ? "Show me where" : pick.key == "ride-trail" || pick.key.StartsWith("ride-moto") ? "Hop on" : pick.key == "help-fuel" ? "Fill me up here" : "Bring it to me", pick.why == null || pick.key == "rental" ? Hud.Mint : Panel2, pick.why == null || pick.key == "rental" ? Hud.Ink : Hud.Muted, () =>
            {
                if (pick.key == "rental") { Hud.CloseModal(); if (rental != null) SetWaypoint(rental.DriverDoor, "Your rental car"); return; }
                if (pick.why != null) { Toast(pick.why + ".", true); return; }
                Hud.CloseModal(); pick.call();
            }, 30);
            const float cw = 332, gap = 14; float ch = (PhoneH - gap) / 2; int k = 0, n = all.Count - 1;
            var grid = Drag(body, 578, 0, PhoneW - 578, PhoneH, new Vector2(PhoneW - 578, Mathf.Max(PhoneH, (n + 2) / 3 * (ch + gap) - gap)), "rides");
            for (int i = 0; i < all.Count; i++)
            {
                if (i == at) continue; string key = all[i].key;
                CardWords(Model(grid, k % 3 * (cw + gap), k / 3 * (ch + gap), cw, ch, i, false, () => { ridesPick = key; OpenRidesApp(); }), all[i].name, all[i].where, 23); k++;
            }
        }

        // ---------- Work ----------

        void OpenWorkApp()
        {
            var body = PhonePage("Work", "briefcase"); const float gap = 18; float w = (PhoneW - gap * 3) / 4; const float h = 400;
            void Tile4(int i, string icon, string name, string sub, string photo, string color, Action open, int badge = 0)
            {
                var c = PhotoCard(body, i * (w + gap), 0, w, h, PlacePhoto(photo), null, Shapes.Hex(color), false, () => OpenFrom(OpenWorkApp, open));
                Pic(c, icon, 18, h - 186, 84); CardWords(c, name, sub, 32); Badge(c, badge, 14, 14);
            }
            Tile4(0, "briefcase", MyCareer != null ? "Your job" : "Find a job", MyCareer != null ? JobTitle + " at " + MyCareer.Short : Careers.All.Length + " careers", "app-work", "#8E6CDE", OpenJobs);
            Tile4(1, "laptop", "Side hustles", "$" + (Save.hustleDay == Save.day ? Save.hustleToday : 0).ToString("N0") + " today", "work-hustle", "#E0A32E", OpenHustles);
            Tile4(2, "video-camera", "Glimmer", Save.glimDeal >= 0 ? "A sponsor is waiting" : "Post, go live, get paid", "app-me", "#E05A8A", OpenGlimmer, Save.glimDeal >= 0 ? 1 : 0);
            Tile4(3, "chart-increasing", "Skills", "What you're good at", "app-money", "#4F7CC7", Hud.ShowSkills);
            // Who's hiring near you.
            var strip = Box(body, 0, h + gap, PhoneW, PhoneH - h - gap, Panel1); Words(strip.transform, Save.abroad == "" ? "Hiring close by" : "Work around here", 24, 14, 500, 38, 24, Hud.Muted);
            var near = new List<(string name, string sub, string icon, Vector3 at, float d)>(); var me = MapMe;
            if (Save.abroad == "") foreach (var c in Careers.All) { if (c == MyCareer) continue; var at = new Vector3(c.DoorX, 0, c.DoorZ); near.Add((c.Short, c.Titles[0] + " · $" + c.Pay[0] + " an hour", null, at, Flat(at - me).magnitude)); }
            else { var m = LandMap.Of(Save.abroad); if (m != null) foreach (var p in m.places) if (p.cat == "Work") near.Add((p.name, "Work a shift", p.pic, p.Stand, Flat(p.Stand - me).magnitude)); }
            near.Sort((a, b) => a.d.CompareTo(b.d)); int n = Mathf.Min(4, near.Count);
            if (n == 0) { Words(strip.transform, "Nobody's hiring up here. Side hustles work from anywhere.", 24, 80, 1200, 60, 27, Color.white); return; }
            float cw = (PhoneW - 48 - 16 * (n - 1)) / n;
            for (int i = 0; i < n; i++)
            {
                var (name, sub, icon, at, d) = near[i]; var c = Box(strip.transform, 24 + i * (cw + 16), 62, cw, 134, new Color(0.24f, 0.32f, 0.52f, 0.75f), () => TakeMeThere(name, Save.abroad, at, 0));
                Pic(c.transform, icon != null ? ActIcons.Art(icon) : PlaceArt(name, "Work"), 18, 30, 74); Words(c.transform, name, 106, 16, cw - 120, 42, 25, Color.white); Words(c.transform, sub, 106, 56, cw - 120, 32, 19, Hud.Muted); Words(c.transform, d < 1000 ? Mathf.RoundToInt(d) + " m away" : (d / 1000).ToString("0.0") + " km away", 106, 88, cw - 120, 30, 19, Hud.Mint);
            }
        }

        // ---------- People ----------

        int personPick = -1, personPage;

        void OpenPeopleApp()
        {
            var body = PhonePage("People", "red-heart");
            var list = new List<Townie>(townies); int Texts(Townie t) => inbox.FindAll(m => !m.Read && (m.From == t.P.Name || m.From == t.P.First)).Count;
            list.Sort((a, b) => a.B.met != b.B.met ? b.B.met.CompareTo(a.B.met) : a.B.friend != b.B.friend ? b.B.friend.CompareTo(a.B.friend) : a.Index.CompareTo(b.Index));
            int pages = (list.Count + 8) / 9; personPage = Mathf.Clamp(personPage, 0, pages - 1);
            var pick = townies.Find(t => t.Index == personPick) ?? list[0];
            const float cw = 250, gap = 14; float ch = (PhoneH - gap * 2) / 3;
            void Face(Transform frame, Townie t, float w, float h)
            {
                var p = t.P; float s = Mathf.Max(w, h);
                Photo.Into(frame, Center, Vector2.zero, new Vector2(s, s), "face" + p.Id, Shapes.Hex(p.Color), r => { var a = Avatar.Spawn(r, p.Model, p.Skin, p.Hair, p.Top, p.Bottom, p.Name); a.Play("idle", true, true); return a.gameObject; }, 170, 2, true).transform.SetAsFirstSibling();
            }
            void Hearts(Transform p, Bond b, float x, float y, float s) { for (int i = 0; i < 5; i++) { var d = Ui.Panel("Heart", p, b.friend > i * 20 ? b.dating || b.partner ? Pink : Hud.Coral : new Color(1, 1, 1, 0.22f), true); d.type = Image.Type.Simple; d.raycastTarget = false; At(d.rectTransform, x + i * (s + 6), y, s, s); } }
            for (int i = 0; i < 9 && personPage * 9 + i < list.Count; i++)
            {
                var t = list[personPage * 9 + i]; var c = PhotoCard(body, i % 3 * (cw + gap), i / 3 * (ch + gap), cw, ch, null, t.B.met ? null : ActIcons.Art("busts-in-silhouette"), Shapes.Hex(t.P.Color), t == pick, () => { personPick = t.Index; OpenPeopleApp(); });
                if (t.B.met) { Face(c.Find("Frame"), t, cw, ch); Hearts(c, t.B, 16, ch - 30, 16); }
                Words(c, t.B.met ? t.P.First : "Someone new", 16, ch - 68, cw - 28, 34, 24, Color.white); Badge(c, Texts(t), 10, 10);
            }
            // More faces to either side.
            foreach (int s in new[] { -1, 1 })
            {
                int to = personPage + s; if (to < 0 || to >= pages) continue;
                var more = Hud.RoundButton(body, "up", new Color(0, 0, 0, 0.6f), Color.white, 72, () => { personPage = to; OpenPeopleApp(); }, out _); var mr = (RectTransform)more.transform; At(mr, s < 0 ? -30 : 3 * (cw + gap) - 50, PhoneH / 2 - 36, 72, 72); mr.pivot = new Vector2(0.5f, 0.5f); mr.anchoredPosition += new Vector2(36, -36); mr.localRotation = Quaternion.Euler(0, 0, s < 0 ? 90 : -90);
            }
            // The one you picked: what they last said, and a wheel of what you can do.
            float x0 = 3 * (cw + gap) + 4, w = PhoneW - x0; var side = Box(body, x0, 0, w, PhoneH - 104, Panel1); var b0 = pick.B; float cx = w - 236, cy = 270;
            Words(side.transform, b0.met ? pick.P.Name : "Someone new", 26, 16, 420, 52, 34, Color.white); Words(side.transform, b0.met ? People.Tier(b0) : "Say hi when you see them", 26, 64, 400, 34, 22, b0.partner || b0.dating ? Pink : Hud.Mint);
            string where = pick.Mode == 1 ? "At your place" : pick.Mode == 2 ? "On a date with you" : !pick.Out && !pick.Far ? "At home" : pick.SpotIndex >= 0 ? People.Spots[pick.SpotIndex].place : "Out and about";
            PicLine(side.transform, new Vector2(26, -108), 330, "round-pushpin", where, 20);
            float my = 160; var said = inbox.FindAll(m => m.From == pick.P.Name || m.From == pick.P.First);
            for (int i = 0; i < Mathf.Min(3, said.Count); i++) { var m = said[i]; var bub = Box(side.transform, 26, my, 320, 104, i == 0 ? new Color(0.24f, 0.32f, 0.52f) : new Color(0.2f, 0.26f, 0.42f), () => OpenFrom(OpenPeopleApp, OpenMessages)); Words(bub.transform, m.Text, 16, 6, 290, 92, 19, Color.white, TextAnchor.MiddleLeft, false); my += 116; }
            if (said.Count == 0)
            {
                var likes = new List<string>(); for (int i = 0; i < People.Topics.Length; i++) if ((b0.likes & (1 << i)) != 0) likes.Add(People.Topics[i].ToLower());
                Words(side.transform, b0.met ? likes.Count > 0 ? "Loves " + string.Join(", ", likes) : "Talk to find out what they love" : "Often around " + People.Spots[pick.P.Spots[0]].place + " in the morning", 26, my, 330, 110, 23, Hud.Muted, TextAnchor.UpperLeft, false);
            }
            var plate = Ui.Panel("Wheel", side.transform, new Color(0.06f, 0.08f, 0.14f, 0.8f), true); plate.type = Image.Type.Simple; plate.raycastTarget = false; At(plate.rectTransform, cx - 225, cy - 225, 450, 450);
            var ring = Ui.Panel("Ring", side.transform, Hud.Gold, true); ring.type = Image.Type.Simple; ring.raycastTarget = false; At(ring.rectTransform, cx - 70, cy - 70, 140, 140);
            var face = Ui.Panel("Face", ring.transform, Shapes.Hex(pick.P.Color), true); face.raycastTarget = false; Ui.Stretch(face.rectTransform, 6, 6, 6, 6);
            if (b0.met) FacePhoto(face, pick.P, 128); else Hud.Art(face.transform, ActIcons.Art("busts-in-silhouette"), Vector2.zero, 80);
            bool host = b0.friend >= 25 && guest == null && Save.minute >= 8 * 60 && Save.minute < 20 * 60 && pick.Mode != 2 && Save.abroad == "";
            void Wedge(float dx, float dy, string icon, string name, bool on, Action go)
            {
                var btn = Ui.Panel(name, side.transform, on ? new Color(0.24f, 0.32f, 0.52f) : new Color(0.16f, 0.2f, 0.3f), true); btn.type = Image.Type.Simple; At(btn.rectTransform, cx + dx - 62, cy + dy - 62, 124, 124);
                btn.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx(on ? "ui_click_002" : "ui_error_004", 0.5f); go(); });
                Pic(btn.transform, icon, 34, 16, 56).color = new Color(1, 1, 1, on ? 1 : 0.35f); Words(btn.transform, name, 8, 76, 108, 30, 20, on ? Color.white : Hud.Muted, TextAnchor.MiddleCenter);
            }
            Wedge(0, -146, "telephone-receiver", "Call", b0.met, () => { if (!b0.met) { Toast("Meet them first."); return; } Hud.CloseModal(); CallPerson(pick); });
            Wedge(146, 0, "speech-balloon", "Texts", true, () => OpenFrom(OpenPeopleApp, OpenMessages));
            Wedge(0, 146, "compass", "Find", pick.Out && Save.abroad == "", () => { if (!pick.Out || Save.abroad != "") { Toast(Save.abroad != "" ? pick.P.First + " is back home." : "They're home for the night."); return; } Hud.CloseModal(); SetWaypoint(pick.Look.transform.position, b0.met ? pick.P.First : "Someone new"); });
            Wedge(-146, 0, "party-popper", "Invite", host, () => { if (!host) { Toast(Save.abroad != "" ? "They'd need a plane ticket." : b0.friend < 25 ? "Get a little closer first." : "Invite people over between 8 AM and 8 PM.", true); return; } Hud.CloseModal(); Invite(pick); });
            float fw = (w - 28) / 3, fy = PhoneH - 90;
            var texts = IconButton(body, x0, fy, fw, 90, "envelope", "All texts", Panel2, Color.white, () => OpenFrom(OpenPeopleApp, OpenMessages)); Badge(texts, Unread, 8, 8);
            IconButton(body, x0 + fw + 14, fy, fw, 90, "speech-balloon", "Text a friend", Panel2, Color.white, () => PhoneDo("Text a friend"));
            IconButton(body, x0 + (fw + 14) * 2, fy, fw, 90, "handshake", "Two players", Panel2, Color.white, () => OpenFrom(OpenPeopleApp, OpenTogether));
        }

        // ---------- Money ----------

        void OpenMoneyApp()
        {
            var body = PhonePage("Money", "money-bag"); const float lw = 520, gap = 18; float half = (PhoneH - gap) / 2;
            void Big(float y, Color bg, Color ink, string icon, int amount, string name)
            {
                var c = Box(body, 0, y, lw, half, bg); Pic(c.transform, icon, 30, 40, 92); Words(c.transform, "$" + amount.ToString("N0"), 30, half - 140, lw - 50, 74, 56, ink); Words(c.transform, name, 32, half - 66, lw - 50, 40, 26, ink);
            }
            Big(0, Hud.Gold, Hud.Ink, "credit-card", Save.money, "Clean cash"); Big(half + gap, Purple, Color.white, "money-with-wings", Save.dirty, "Dirty cash");
            // What everything you own made yesterday, tallest first.
            float x0 = lw + gap, w = PhoneW - x0; var chart = Box(body, x0, 0, w, 460, Panel1); Words(chart.transform, "What you made", 28, 16, 400, 46, 28, Color.white);
            var made = new List<(int v, OwnPlace p, string icon, string name)>();
            foreach (var b in E.owned) { var p = PlaceOf(b.id); if (p != null) made.Add((b.lastProfit, p, null, p.Name)); }
            if (R.office) made.Add((R.lastOffice, PlaceOf("halden"), null, "Halden Tower")); if (R.apts) made.Add((R.lastApts, PlaceOf("tower"), null, "The Vantage")); if (R.biz.Count > 0) made.Add((R.lastBiz, PlaceOf(R.biz[0]), null, "Your shops"));
            if (Save.hustleDay == Save.day && Save.hustleToday > 0) made.Add((Save.hustleToday, null, "laptop", "Hustles"));
            int sum = 0; foreach (var m in made) sum += m.v; Words(chart.transform, Money(sum) + " a day", w - 428, 16, 400, 46, 28, sum >= 0 ? Hud.Mint : Hud.Coral, TextAnchor.MiddleRight);
            made.Sort((a, b) => b.v.CompareTo(a.v)); int n = Mathf.Min(7, made.Count); float max = 1; for (int i = 0; i < n; i++) max = Mathf.Max(max, Mathf.Abs(made[i].v));
            if (n == 0) { Pic(chart.transform, "chart-increasing", w / 2 - 60, 120, 120); Words(chart.transform, "Buy a business and it earns while you play", 100, 260, w - 200, 50, 26, Hud.Muted, TextAnchor.MiddleCenter); IconButton(chart.transform, w / 2 - 170, 330, 340, 84, "house-with-garden", "For Sale", Hud.Mint, Hud.Ink, () => { saleGroup = "Business"; OpenForSale(); }); }
            for (int i = 0; i < n; i++)
            {
                var m = made[i]; const float bw = 122; float step = (w - 40) / Mathf.Max(5, n), x = 20 + step * i + (step - bw) / 2, bh = 14 + 160 * Mathf.Abs(m.v) / max; const float floor = 322;
                var bar = Ui.Panel("Bar", chart.transform, m.v >= 0 ? Hud.Mint : Hud.Coral, false, 2.2f); bar.raycastTarget = false; At(bar.rectTransform, x, floor - bh, bw, bh + 20);
                Words(chart.transform, Money(m.v), x - 14, floor - bh - 38, bw + 28, 34, 21, Color.white, TextAnchor.MiddleCenter);
                var c = PhotoCard(chart.transform, x, floor - 4, bw, 92, m.p != null ? PhotoOf(m.p) : null, m.p != null ? ArtOf(m.p) : ActIcons.Art(m.icon), m.p != null ? ColorOf(m.p) : Shapes.Hex("#E0A32E"), false, m.p != null ? () => OpenPlace(m.p, OpenMoneyApp) : (Action)(() => OpenFrom(OpenMoneyApp, OpenHustles)));
                if (m.p != null) Flag(c, m.p.Land, 6, 6, 30); Words(chart.transform, m.name, x - 14, floor + 92, bw + 28, 32, 17, Hud.Muted, TextAnchor.MiddleCenter);
            }
            bool late = !Save.billsOff && (Overdue >= 7 || Save.powerOff); float tw = (w - gap * 2) / 3;
            void Small(int i, string icon, string name, string sub, Color c, Action go) { var b = Box(body, x0 + i * (tw + gap), 460 + gap, tw, PhoneH - 460 - gap, Panel1, go); Pic(b.transform, icon, 24, 42, 78); Words(b.transform, name, 118, 34, tw - 130, 46, 29, Color.white); Words(b.transform, sub, 118, 80, tw - 130, 40, 21, c); }
            Small(0, "bell", "Bills", Save.powerOff ? "Power is off!" : Save.billsOff ? "Turned off" : Save.billsDue > 0 ? "$" + Save.billsDue.ToString("N0") + (late ? " late" : " due") : "All paid", late ? Hud.Coral : Save.billsDue > 0 ? Hud.Gold : Hud.Mint, () => { if (Save.billsDue > 0 && !Save.billsOff && CanBuy(Save, Save.billsDue)) PhoneDo("Pay bills online"); else OpenFrom(OpenMoneyApp, OpenBank); });
            Small(1, "bank", "Bank", "Credit " + Save.credit + (Save.loanLeft > 0 ? " · loan $" + Save.loanLeft.ToString("N0") : ""), Hud.Muted, () => OpenFrom(OpenMoneyApp, OpenBank));
            int wash = RealtyCleanPerNight; foreach (var b in E.owned) wash += b.lastWashed; Small(2, "soap", "Clean it", wash > 0 ? "$" + wash.ToString("N0") + " a night" : E.owned.Count > 0 || R.biz.Count > 0 ? "Nothing washed yet" : "Own a business to clean cash", wash > 0 ? Hud.Mint : Hud.Muted, () => { if (E.owned.Count > 0) OpenBusinesses(); else { saleGroup = "Business"; OpenForSale(); } });
        }

        // ---------- Me ----------

        static readonly string[] NeedArt = { "hamburger", "sleeping-face", "shower", "toilet", "party-popper", "red-heart" }, NeedWord = { "Food", "Energy", "Clean", "Bathroom", "Fun", "Friends" };

        void OpenMeApp()
        {
            var body = PhonePage("Me", "t-shirt"); const float lw = 470, gap = 18;
            var me = PhotoCard(body, 0, 0, lw, PhoneH, null, null, Shapes.Hex("#3A4A6B"), false, EditCharacter);
            Photo.Into(me.Find("Frame"), Center, new Vector2(0, 30), new Vector2(lw, PhoneH), "me" + Save.body + Save.skin + "." + Save.hair + "." + Save.top + "." + Save.bottom + "." + Save.under + "." + Save.shoes, Shapes.Hex("#5A7098"), r => { var a = Avatar.Spawn(r, Save.body, Save.skin, Save.hair, Save.top, Save.bottom, "You", Save.under, Save.socks, Save.shoes); a.Play("idle", true, true); return a.gameObject; }, 165, 3).transform.SetAsFirstSibling();
            float mood = Needs.Mood(Save); Words(me, Save.name, 26, PhoneH - 124, lw - 50, 60, 44, Color.white); Words(me, mood > 40 ? "Happy" : mood > 0 ? "Doing fine" : mood > -40 ? "A bit rough" : "Struggling", 28, PhoneH - 64, lw - 50, 40, 28, Needs.MoodColor(mood));
            float x0 = lw + gap, w = PhoneW - x0; var needs = Box(body, x0, 0, w, 300, Panel1); float step = w / 6;
            for (int i = 0; i < 6; i++)
            {
                float v = Mathf.Clamp01(Save.needs[i] / 100), cx = step * (i + 0.5f); const float d = 136; var c = v > 0.55f ? Hud.Mint : v > 0.3f ? Hud.Gold : Hud.Coral;
                foreach (bool full in new[] { true, false })
                {
                    var r = Ui.Rect("Ring", needs.transform).gameObject.AddComponent<Image>(); r.sprite = Icons.Ring(0.12f); r.raycastTarget = false; r.color = full ? new Color(1, 1, 1, 0.13f) : c; At(r.rectTransform, cx - d / 2, 44, d, d);
                    if (!full) { r.type = Image.Type.Filled; r.fillMethod = Image.FillMethod.Radial360; r.fillOrigin = 2; r.fillClockwise = true; r.fillAmount = Mathf.Max(0.03f, v); }
                }
                Pic(needs.transform, NeedArt[i], cx - 34, 78, 68); Words(needs.transform, NeedWord[i], cx - step / 2, 192, step, 38, 24, Color.white, TextAnchor.MiddleCenter); Words(needs.transform, Mathf.RoundToInt(v * 100) + "%", cx - step / 2, 228, step, 32, 20, c, TextAnchor.MiddleCenter);
            }
            float tw = (w - gap * 3) / 4, th = PhoneH - 300 - gap;
            void Card3(int i, string icon, string name, string sub, string photo, string color, Action go) { var c = PhotoCard(body, x0 + i * (tw + gap), 300 + gap, tw, th, PlacePhoto(photo), null, Shapes.Hex(color), false, go); Pic(c, icon, 18, th - 176, 80); CardWords(c, name, sub, 30); }
            Card3(0, "dress", "Style", "Hair, clothes, face", "app-me", "#B05CC8", EditCharacter);
            Card3(1, "pizza", "Food", "Order it to you", "me-food", "#E5484D", () => { if (Save.abroad != "") Toast("Pizza delivery doesn't cross the ocean. Find a place to eat on the map.", true); else PhoneDo("Order pizza"); });
            Card3(3, "joystick", "Buttons", "Move them, flip sides", "app-play", "#2F8F6B", OpenButtons);
            Card3(2, "person-lifting-weights", "Skills", "Cook, drive, charm", "app-work", "#4F7CC7", () => OpenFrom(OpenMeApp, Hud.ShowSkills));
        }

        // ---------- Street ----------

        void OpenStreetApp()
        {
            var body = PhonePage("Stash", "herb"); StreetTabs(body, 0); const float lw = 440, gap = 16; float heat = Mathf.Clamp(Save.heat, 0, 100); var hot = heat >= 60 ? Hud.Coral : heat >= 30 ? Hud.Gold : Hud.Mint;
            var side = PhotoCard(body, 0, 0, lw, PhoneH, PlacePhoto("app-street"), null, Color.Lerp(Shapes.Hex("#241A38"), Hud.Coral, heat / 300), false, () => OpenFrom(OpenStreetApp, () => OpenMarket(3)));
            foreach (bool full in new[] { true, false })
            {
                // Three quarters of a ring, open at the bottom, like a gauge.
                var r = Ui.Rect("Gauge", side).gameObject.AddComponent<Image>(); r.sprite = Icons.Ring(0.1f); r.raycastTarget = false; r.color = full ? new Color(0, 0, 0, 0.5f) : hot; Ui.Place(r.rectTransform, TopLeft, Center, new Vector2(lw / 2, -200), new Vector2(290, 290));
                r.type = Image.Type.Filled; r.fillMethod = Image.FillMethod.Radial360; r.fillOrigin = 0; r.fillClockwise = true; r.fillAmount = 0.75f * (full ? 1 : Mathf.Max(0.02f, heat / 100)); r.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);
            }
            Words(side, Mathf.RoundToInt(heat).ToString(), lw / 2 - 90, 146, 180, 100, 78, Color.white, TextAnchor.MiddleCenter); Words(side, "Heat", lw / 2 - 90, 236, 180, 40, 26, Hud.Muted, TextAnchor.MiddleCenter);
            Pic(side, "detective", 22, PhoneH - 116, 82); Words(side, heat >= 90 ? "Heat is maxed" : heat >= 60 ? "They're watching" : heat >= 30 ? "Getting warm" : "Nice and quiet", 118, PhoneH - 122, lw - 134, 46, 30, hot); Words(side, Mathf.RoundToInt(BustRisk() * 100) + "% chance of a bust", 118, PhoneH - 78, lw - 134, 36, 21, Color.white);
            // The shelf: tap one to restock it.
            float x0 = lw + gap, w = PhoneW - x0, cw = (w - gap * 4) / 5, ch = 238; int k = 0;
            for (int g = 0; g < Goods.Length; g++)
            {
                int i = g; bool locked = GoodLocked(g); var tint = Shapes.Hex(Goods[g].color); var c = Box(body, x0 + k % 5 * (cw + gap), k / 5 * (ch + gap), cw, ch, locked ? new Color(1, 1, 1, 0.04f) : new Color(tint.r, tint.g, tint.b, 0.3f), () => { if (locked) { Toast(LockWhy(i) + ".", true); return; } OpenFrom(OpenStreetApp, () => OrderDial(i)); });
                Pic(c.transform, ActIcons.Card(Goods[g].name, "stash"), cw / 2 - 54, 18, 108).color = new Color(1, 1, 1, locked ? 0.25f : 1); if (locked) Pic(c.transform, "locked", cw / 2 - 28, 44, 56);
                Words(c.transform, Goods[g].name, 6, 132, cw - 12, 38, 25, locked ? Hud.Muted : Color.white, TextAnchor.MiddleCenter);
                var chip = Ui.Panel("Count", c.transform, new Color(0, 0, 0, 0.4f), false, 2f); chip.raycastTarget = false; At(chip.rectTransform, cw / 2 - 56, 178, 112, 42); Ui.Stretch(Ui.Label("N", chip.transform, locked ? "Locked" : Save.dealStock[g].ToString("N0"), 23, locked ? Hud.Muted : Save.dealStock[g] > 0 ? Hud.Gold : Hud.Coral, true).rectTransform); k++;
            }
            IconButton(body, x0 + k % 5 * (cw + gap), k / 5 * (ch + gap), cw, ch, "package", "Restock", Hud.Gold, Hud.Ink, () => OpenFrom(OpenStreetApp, OrderStock));
            float by = (ch + gap) * 2, bh = PhoneH - by, bw = (w - gap * 4) / 5;
            void Do(int i, string icon, string name, Color bg, Color ink, Action go) => IconButton(body, x0 + i * (bw + gap), by, bw, bh, icon, name, bg, ink, go, 24);
            Do(0, "handshake", "Sell", Hud.Mint, Hud.Ink, () => OpenFrom(OpenStreetApp, () => OpenMarket(0))); Do(1, "smiling-face-with-sunglasses", "Clients", Panel2, Color.white, () => OpenFrom(OpenStreetApp, () => OpenMarket(1)));
            Do(2, "label", "Brand", Panel2, Color.white, () => OpenFrom(OpenStreetApp, () => OpenMarket(2))); Do(3, Save.openShop ? "locked" : "door", Save.openShop ? "Close shop" : "Open shop", Save.openShop ? Hud.Gold : Panel2, Save.openShop ? Hud.Ink : Color.white, () =>
            {
                if (Save.kingpinMode) { Toast("Kingpin mode is on: you only move big packs now. Turn it off in Kingpin.", true); return; }
                Save.openShop = !Save.openShop; if (Save.openShop) { textClock = textNext; Toast("You put the word out. Your phone's about to blow up."); } OpenStreetApp();
            });
            Do(4, "locked", "Hide it", Purple, Color.white, () =>
            {
                if (!Save.gunRoom) { Toast("Build the hideout first: it has a safe the police can't find. It's in Upgrades at any home.", true); OpenFrom(OpenStreetApp, () => OpenHomeUps()); return; }
                var home = EveryPlace.Find(p => p.Home != null && p.Land == Save.abroad && OwnsHome(p.Home) == 1 && HasUp(p.Home, UpBook)) ?? EveryPlace[0];
                TakeMeThere(home); Toast("Put it in the safe in the hideout, behind the bookcase.");
            });
        }

        // ---------- Runners ----------

        string runnerCity;

        void OpenRunners(string city = null)
        {
            if (city != null) runnerCity = city; if (runnerCity == null) runnerCity = Markets[0].City;
            var body = PhonePage("Runners", "man-running"); StreetTabs(body, 2); var cities = new List<string>(); foreach (var m in Markets) if (!cities.Contains(m.City)) cities.Add(m.City);
            const float gap = 12; float cw = Mathf.Min(250, (PhoneW - 340 - gap * cities.Count) / cities.Count), x = 0; int bags = 0, pay = 0;
            foreach (var c in Save.corners) if (CornerWorkers(c) > 0) { bags += c.today; pay += c.todayPay; }
            foreach (var c in cities)
            {
                string k = c; int n = 0; foreach (var m in Markets) if (m.City == c && CornerOf(m) != null) n += CornerWorkers(CornerOf(m)); bool on = c == runnerCity;
                var chip = Box(body, x, 0, cw, 66, on ? Hud.Mint : Panel1, () => OpenRunners(k)); Words(chip.transform, c, 18, 0, cw - 76, 66, 23, on ? Hud.Ink : Color.white);
                var dot = Ui.Panel("N", chip.transform, on ? Hud.Ink : n > 0 ? Hud.Mint : new Color(1, 1, 1, 0.15f), true); dot.type = Image.Type.Simple; dot.raycastTarget = false; At(dot.rectTransform, cw - 54, 13, 40, 40); Ui.Stretch(Ui.Label("N", dot.transform, n.ToString(), 20, on || n == 0 ? Color.white : Hud.Ink, true).rectTransform); x += cw + gap;
            }
            Words(body, bags + " bags · +$" + pay.ToString("N0") + " today", PhoneW - 330, 0, 330, 66, 27, Hud.Mint, TextAnchor.MiddleRight);
            var here = Markets.FindAll(m => m.City == runnerCity); const float top = 84, mw = 980; float h = PhoneH - top; Vector2 lo = new Vector2(1e9f, 1e9f), hi = -lo;
            foreach (var m in here) { lo = Vector2.Min(lo, Flat2(m.At)); hi = Vector2.Max(hi, Flat2(m.At)); }
            string land = EuroCity.All.Find(c => new Rect(c.Origin.x + c.Ground.xMin, c.Origin.y + c.Ground.yMin, c.Ground.width, c.Ground.height).Contains(Flat2(here[0].At)))?.Id ?? (here[0].At.z < -24000 ? "norrland" : here[0].At.z < -15000 ? "sweden" : here[0].At.z < -5000 && here[0].At.x > 3500 ? "west" : here[0].At.z < -5000 ? "italy" : "");
            var mid = (lo + hi) / 2; float scale = Mathf.Min(1.4f, Mathf.Min((mw - 260) / Mathf.Max(1, hi.x - lo.x), (h - 200) / Mathf.Max(1, hi.y - lo.y)));
            var map = PhotoCard(body, 0, top, mw, h, null, null, Panel1, false, null); MapInto(map, land, mid, scale, mw, h);
            var fadeOut = map.Find("Frame/Fade"); if (fadeOut != null) fadeOut.gameObject.SetActive(false);
            var named = new List<Rect>(); foreach (var m in here) { var v = (Flat2(m.At) - mid) * scale; named.Add(new Rect(mw / 2 + v.x - 42, h / 2 - v.y - 42, 84, 84)); }
            foreach (var m in here)
            {
                var mm = m; var c = CornerOf(m); int n = c == null ? 0 : CornerWorkers(c); var v = (Flat2(m.At) - mid) * scale; float px = mw / 2 + v.x, py = h / 2 - v.y;
                var ring = Ui.Panel("Spot", map, n > 0 ? Hud.Mint : Hud.Glass, true); ring.type = Image.Type.Simple; At(ring.rectTransform, px - 42, py - 42, 84, 84); Ui.Shadow(ring, 0.4f, 4); ring.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.5f); CornerDial(mm, true); });
                Pic(ring.transform, n > 0 ? "man-running" : "triangular-flag", 16, 12, 52); if (n > 0) Badge(ring.transform, n, -8, -8);
                // The name goes under the spot, over it, or beside it: wherever nothing else is.
                var where = new Rect(px - 105, py + 46, 210, 34); foreach (var at in new[] { (-105f, 46f), (-105f, -82f), (48f, -17f), (-258f, -17f) }) { var r = new Rect(px + at.Item1, py + at.Item2, 210, 34); if (r.xMin < 4 || r.xMax > mw - 4 || r.yMin < 4 || r.yMax > h - 4 || named.Exists(o => o.Overlaps(r))) continue; where = r; break; }
                named.Add(where); var tag = Ui.Panel("Tag", map, new Color(0.06f, 0.08f, 0.14f, 0.9f), false, 2.2f); tag.raycastTarget = false; At(tag.rectTransform, where.x, where.y, 210, 34); Words(tag.transform, SpotName(m), 6, 0, 198, 34, 18, Color.white, TextAnchor.MiddleCenter);
            }
            // The same spots as cards: who's there and what they sold today.
            float gx = mw + 16, gw = PhoneW - gx; const float ch = 132; var list = Drag(body, gx, top, gw, h, new Vector2(gw, Mathf.Max(h, here.Count * (ch + gap) - gap)), "runners");
            for (int i = 0; i < here.Count; i++)
            {
                var m = here[i]; var c = CornerOf(m); int n = c == null ? 0 : CornerWorkers(c); var b = Box(list, 0, i * (ch + gap), gw, ch, n > 0 ? new Color(0.24f, 0.86f, 0.59f, 0.2f) : Panel1, () => CornerDial(m, true));
                Pic(b.transform, n > 0 ? "man-running" : "triangular-flag", 20, 28, 76); Words(b.transform, SpotName(m), 114, 14, gw - 270, 42, 25, Color.white); Words(b.transform, n > 0 ? n + (n == 1 ? " runner" : " runners") : "Nobody here yet", 114, 54, gw - 270, 32, 20, n > 0 ? Hud.Mint : Hud.Muted);
                Words(b.transform, n > 0 ? c.today + " bags today" : "Tap to send one", 114, 84, gw - 270, 32, 19, Hud.Muted); if (n > 0) Words(b.transform, "+$" + c.todayPay.ToString("N0"), gw - 160, 0, 144, ch, 26, Hud.Gold, TextAnchor.MiddleRight);
            }
        }

        static string SpotName(Market m) => m.Place.StartsWith("the ") ? char.ToUpper(m.Place[4]) + m.Place.Substring(5) : m.Place;
    }
}
