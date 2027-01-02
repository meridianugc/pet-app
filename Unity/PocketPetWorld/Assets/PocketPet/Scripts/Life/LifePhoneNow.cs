using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The phone is six buttons that never move: Now, Go, Business, Street, People and Me, on the left of every page.
    /// Each opens its own pages, side by side as tabs along the top, so nothing ever goes back through a home screen.
    /// Now answers what's waiting and has six shortcuts that fill with what gets used most.
    public partial class Life
    {
        // ---------- The six buttons ----------

        int phoneSec; string phoneTitle = "";

        class PhoneTab { public string Name, Icon, Page; public int Badge; public Action Open; }

        /// The main pages and the button each belongs to. Anything deeper stays under the button it was opened from.
        static readonly Dictionary<string, int> PageSec = new Dictionary<string, int>
        {
            { "Now", 0 }, { "My Places", 1 }, { "For Sale", 1 }, { "Travel", 1 }, { "Rides", 1 }, { "Map", 1 }, { "My Businesses", 2 }, { "Agents", 2 }, { "Work", 2 }, { "Money", 2 },
            { "Street", 3 }, { "Stash", 3 }, { "Crew", 3 }, { "Kingpin", 3 }, { "People", 4 }, { "Messages", 4 }, { "Me", 5 }, { "Untouchable", 5 },
        };

        int MoneyBadge => (Save.billsDue > 0 && !Save.billsOff ? 1 : 0) + (R.missed > 0 ? 1 : 0);
        int CrewBadge => Save.turfHit >= 0 ? 1 : 0;
        bool HasStory => Tale.copied || StoryOn || Tale.next > 0 || StoryReady;

        List<PhoneTab> TabsOf(int sec)
        {
            PhoneTab T(string name, string icon, string page, Action open, int badge = 0) => new PhoneTab { Name = name, Icon = icon, Page = page, Open = open, Badge = badge };
            switch (sec)
            {
                case 1: return new List<PhoneTab> { T("Mine", "key", "My Places", OpenMyPlaces), T("For sale", "label", "For Sale", OpenForSale), T("Trips", "airplane", "Travel", OpenTravelApp, HasTicket ? 1 : 0), T("Rides", "automobile", "Rides", OpenRidesApp), T("Map", "world-map", "Map", () => OpenMap()) };
                case 2: return new List<PhoneTab> { T("Businesses", "chart-increasing", "My Businesses", () => OpenBusinesses(), EmpireBadge()), T("Agents", "necktie", "Agents", OpenAgents, E.owned.Count > 0 || HasProperty ? OpenSectors().Count : 0), T("My job", "briefcase", "Work", OpenWorkApp, Save.glimDeal >= 0 ? 1 : 0), T("Money", "money-bag", "Money", OpenMoneyApp, MoneyBadge) };
                case 3: return new List<PhoneTab> { T("Corners", "triangular-flag", "Street", () => OpenRunners()), T("Stash", "herb", "Stash", OpenStreetApp, Stock() <= 3 ? 1 : 0), T("Crew", "smiling-face-with-sunglasses", "Crew", OpenCrewApp, CrewBadge), T("Kingpin", "crown", "Kingpin", OpenKingpin) };
                case 4: return new List<PhoneTab> { T("People", "red-heart", "People", OpenPeopleApp), T("Texts", "envelope", "Messages", OpenMessages, Unread), T("Two players", "handshake", "Together", () => OpenFrom(OpenPeopleApp, OpenTogether)) };
                case 5: var me = new List<PhoneTab> { T("Me", "t-shirt", "Me", OpenMeApp), T("Skills", "person-lifting-weights", "Skills", () => OpenFrom(OpenMeApp, Hud.ShowSkills)) }; if (HasStory) me.Add(T("Story", "clapper-board", "Untouchable", OpenStoryApp, !StoryOn && StoryReady ? 1 : 0)); return me;
            }
            return new List<PhoneTab>();
        }

        /// The six buttons themselves, drawn by Hud beside every page while the phone is up.
        void PhoneRail(RectTransform rail)
        {
            bool deals = Save.dealOn;
            var six = new (string name, string icon, int badge, Action open)[]
            {
                ("Now", "bell", EmpireBadge(), OpenPhone), ("Go", "compass", HasTicket ? 1 : 0, OpenMyPlaces), ("Business", "chart-increasing", MoneyBadge, () => OpenBusinesses()),
                deals ? ("Street", "herb", CrewBadge, () => OpenRunners()) : ("Together", "red-heart", 0, (Action)(() => { phoneSec = 3; OpenFrom(OpenPeopleApp, OpenTogether); })),
                ("People", "speech-balloon", Unread, () => OpenPeopleApp()), ("Me", "t-shirt", !StoryOn && StoryReady ? 1 : 0, OpenMeApp),
            };
            const float gap = 10, edge = 12; float h = (rail.sizeDelta.y - edge * 2 - gap * 5) / 6, w = Hud.RailW;
            for (int i = 0; i < 6; i++)
            {
                var s = six[i]; bool on = phoneSec == i; var b = Box(rail, 0, edge + i * (h + gap), w, h, on ? Hud.Mint : Dim, s.open); b.name = "Phone " + s.name;
                Pic(b.transform, s.icon, (w - 62) / 2, h / 2 - 50, 62); Words(b.transform, s.name, 4, h / 2 + 16, w - 8, 36, 25, on ? Hud.Ink : Color.white, TextAnchor.MiddleCenter); Badge(b.transform, s.badge, 8, 8);
            }
        }

        // ---------- A page ----------

        /// The page's card with its header: tabs on a main page, an arrow and a name on a deeper one, cash on the right.
        RectTransform PhoneCard(string title, string icon, Action back)
        {
            bool main = back == null && PageSec.ContainsKey(title);
            if (main) phoneSec = PageSec[title]; else if (!Hud.Rail) phoneSec = icon == "round-pushpin" ? 1 : 2;
            phoneTitle = title; openTogether = false; Hud.RailFill = PhoneRail; Hud.Back = null; Hud.Rail = true;
            var card = Hud.OpenModal("", new Vector2(PageW, PageH), out var old); old.gameObject.SetActive(false); card.GetComponent<Image>().color = PhoneBg;
            // Clean and dirty cash.
            float r = PageW - 102;
            void Cash(string text, Color bg, Color ink)
            {
                var t = Ui.Label("Text", card, text, 24, ink, true); t.raycastTarget = false; float w = t.preferredWidth + 36; r -= w;
                var b = Ui.Panel("Cash", card, bg, false, 1.5f); b.raycastTarget = false; At(b.rectTransform, r, 15, w, 54); r -= 12;
                t.transform.SetParent(b.transform, false); Ui.Stretch(t.rectTransform);
            }
            if (Save.dirty > 0 || Save.dealOn) Cash("$" + Save.dirty.ToString("N0"), Purple, Color.white);
            Cash("$" + Save.money.ToString("N0"), Hud.Gold, Hud.Ink);
            if (title == "Now")
            {
                var b = Box(card, 0, 2, r - 20, 80, Dim, () => OpenMap()); b.name = "Where I am"; Flag(b.transform, Save.abroad, 20, 23, 51);
                Words(b.transform, WhereAmI(), 90, 0, r - 400, 80, 27, Color.white); Words(b.transform, ClockText + "  " + DayName(Save.day), r - 300, 0, 260, 80, 25, Hud.Muted, TextAnchor.MiddleRight);
            }
            else if (main)
            {
                var tabs = TabsOf(phoneSec); var wide = new float[tabs.Count]; float all = 0; for (int i = 0; i < tabs.Count; i++) { var t = Ui.Label("Wide", card, tabs[i].Name, 25, Color.white, true); wide[i] = t.preferredWidth + 94; all += wide[i] + 10; Destroy(t.gameObject); }
                float room = Mathf.Min(1, (r - 8) / all), x = 0;
                for (int i = 0; i < tabs.Count; i++)
                {
                    var t = tabs[i]; bool on = t.Page == title; float w = wide[i] * room; var b = Box(card, x, 2, w, 80, on ? Hud.Mint : Panel1, () => { if (!on) t.Open(); }); b.name = "Tab " + t.Name;
                    Pic(b.transform, t.Icon, 16, 18, 44); Words(b.transform, t.Name, 70, 0, w - 76, 80, 25, on ? Hud.Ink : Color.white); Badge(b.transform, t.Badge, -6, -4); x += w + 10 * room;
                }
            }
            else
            {
                if (back != null) { var a = Box(card, 0, 2, 80, 80, Panel2, back); a.name = "Back"; Pic(a.transform, "left-arrow", 18, 18, 44); }
                float x = back != null ? 98 : 0; if (icon != null) { Pic(card, icon, x, 14, 56); x += 70; } Words(card, title, x, 2, r - x - 10, 80, 36, Color.white);
            }
            return card;
        }

        /// One page of the phone, ready to fill.
        RectTransform PhonePage(string title, string icon, Action back = null) { var body = Ui.Rect("Page", PhoneCard(title, icon, back)); At(body, 0, HeadH, PhoneW, PhoneH); return body; }

        // ---------- What gets used most ----------

        void PhoneUsed(string key)
        {
            foreach (var u in Save.phoneUse) u.n *= 0.97f;
            var mine = Save.phoneUse.Find(u => u.key == key); if (mine == null) Save.phoneUse.Add(mine = new PhoneUse { key = key }); mine.n++;
            Save.phoneUse.RemoveAll(u => u.n < 0.05f);
        }

        float Uses(string key) => Save.phoneUse.Find(u => u.key == key)?.n ?? 0;

        /// The home you'd mean by "take me home": one in the country you're in, and the one you go to most.
        OwnPlace HomeNow
        {
            get
            {
                var homes = EveryPlace.FindAll(p => p.Group == "Homes" && p.Home != null && Owns(p) && OwnsHome(p.Home) == 1); var near = homes.FindAll(p => p.Land == Save.abroad); if (near.Count > 0) homes = near;
                OwnPlace best = null; foreach (var p in homes) if (best == null || Uses("go:" + p.Key) > Uses("go:" + best.Key) + 0.5f) best = p;
                return best ?? EveryPlace[0];
            }
        }

        /// Your car as it is now, turning on its card.
        void CarOn(RectTransform card, float w, float h)
        {
            var mine = PackCurrent(); Photo.Into(card.Find("Frame"), Center, new Vector2(0, h * 0.08f), new Vector2(w, h * 0.9f), CarKey(mine), Shapes.Hex("#53688F"), r => CarForPhoto(r, mine), 145, 10).transform.SetAsFirstSibling();
        }

        string MyCarWhy => !Save.carClaimed ? "You don't have a car yet" : carStolen ? MateName + " has it right now" : Save.repo ? "Pay your bills to get it back" : CarCallBlocked() ?? (Arriving(MyCar) ? "Already on its way" : null);

        // ---------- Now ----------

        void OpenPhone()
        {
            if (Locked && !(InPrison && Save.cellPhone)) { Toast(InMine ? "They took your phone up on the road" : "They took your phone. There's one on the wall"); return; }
            var body = PhonePage("Now", "bell"); PhoneBadge(); const float lw = 640, gap = 16;

            // What's waiting, answered right here. Otherwise where you are.
            var wait = Waiting();
            if (wait.Count > 0)
            {
                DecideCard(body, 0, 0, lw, PhoneH, wait[0], true, OpenPhone);
                int left = EmpireBadge(); if (left > 1) { var more = Ui.Panel("More", body, Hud.Coral, false, 2f); more.raycastTarget = false; At(more.rectTransform, lw - 186, 14, 172, 46); Ui.Stretch(Ui.Label("N", more.transform, left + " waiting", 21, Color.white, true).rectTransform); }
            }
            else
            {
                string land = Save.abroad; var here = PhotoCard(body, 0, 0, lw, PhoneH, null, null, new Color(0.1f, 0.13f, 0.2f), false, () => OpenMap()); here.name = "Map here";
                if (MeOnMap(land)) { MapInto(here, land, Flat2(MapMe), 0.6f, lw, PhoneH); YouDot(here, lw / 2, PhoneH / 2); } ShadeBottom(here);
                Pic(here, "check-mark-button", 24, PhoneH - 108, 84); Words(here, "All caught up", 126, PhoneH - 112, lw - 140, 52, 36, Color.white); Words(here, Unread > 0 ? Unread + (Unread == 1 ? " text to read" : " texts to read") : "Nothing needs a decision", 126, PhoneH - 62, lw - 140, 36, 23, Hud.Mint);
                if (Unread > 0) IconButton(here, lw - 216, 20, 196, 84, "envelope", "Texts", Hud.Mint, Hud.Ink, OpenMessages, 26);
            }

            // Six shortcuts: home and the car always in the same spot, then whatever gets used most.
            const float x0 = lw + 18; float w = (PhoneW - x0 - gap * 2) / 3, h = (PhoneH - gap) / 2; int k = 0;
            RectTransform Tile(string name, string sub, string icon, Sprite photo, Sprite art, Color tint, Action go, bool dim = false)
            {
                var c = PhotoCard(body, x0 + k % 3 * (w + gap), k / 3 * (h + gap), w, h, photo, art, tint, false, go); c.name = "Shortcut " + k; k++;
                Pic(c, icon, 16, 16, 68); CardWords(c, name, sub, 29); if (dim) { var veil = Ui.Panel("Dim", c, new Color(0.05f, 0.07f, 0.13f, 0.45f), false, 1.6f); veil.raycastTarget = false; Ui.Stretch(veil.rectTransform); } return c;
            }
            RectTransform PlaceTile(OwnPlace p, string name) => Tile(name ?? p.Name, name != null ? p.Name : p.Land == Save.abroad ? "Take me there" : "Take me there, " + CityOf(p.Land), p.Boat >= 0 ? BoatIcon(p) : p.Land == Save.abroad || p.Land == "west" ? "compass" : "airplane", PhotoOf(p), ArtOf(p), ColorOf(p), () => TakeMeThere(p));
            var home = HomeNow; PlaceTile(home, "Take me home");
            string why = MyCarWhy; var car = Tile("Bring my car", why ?? "To your curb", "automobile", null, Save.carClaimed ? null : ActIcons.Art("automobile"), Shapes.Hex("#3A4A6B"), () => { if (MyCarWhy is string no) { OpenRidesApp(); Toast(no + ".", true); return; } Hud.CloseModal(); CallCar(-1); }, why != null); if (Save.carClaimed) CarOn(car, w, h);

            var more_ = new List<(float score, Action draw)>(); var last = LatestPlace;
            if (HasTicket) more_.Add((99, () => Tile("Your flight", airIn != null ? "To " + CityOf(Save.ticketTo) : "To the airport", "luggage", PlacePhoto("app-travel"), null, Shapes.Hex("#2D6CDF"), () => { if (airIn != null) { OpenTravelApp(); return; } string from = Save.abroad; Hud.CloseModal(); SetWaypoint(GateOf(from, false), AirportName(from)); })));
            if (!StoryOn && StoryReady) more_.Add((50, () => Tile("Story", "Somebody has a job for you", "clapper-board", null, ActIcons.Art("handshake"), Shapes.Hex("#B0303F"), OpenStoryApp)));
            foreach (var q in EveryPlace) { if (q == home || !Owns(q)) continue; var p = q; float used = Uses("go:" + p.Key); more_.Add((used + (p == last ? 3 : 0) + (p.Boat >= 0 ? AtDock(p.Boat) ? 2.2f : 0.6f : p.Biz != null ? 0.8f : 0.7f) + (p.Land == Save.abroad ? 0.1f : 0), () => PlaceTile(p, null))); }
            if (Save.dealOn) more_.Add((2.5f + Uses("stock"), () => Tile("Restock", Stock() + " bags left", "package", PlacePhoto("app-street"), null, Shapes.Hex("#5E4B8B"), () => OpenFrom(OpenPhone, OrderStock))));
            if (Save.abroad == "") more_.Add((2 + Uses("food") + (Save.needs[0] < 40 ? 1.5f : 0), () => Tile("Order food", "You're at " + Mathf.RoundToInt(Save.needs[0]) + "%", "pizza", PlacePhoto("me-food"), null, Shapes.Hex("#E5484D"), () => PhoneDo("Order pizza"))));
            more_.Add((0.5f, () => Tile(MyCareer != null ? "Your job" : "Find a job", MyCareer != null ? MyCareer.Short : Careers.All.Length + " careers", "briefcase", PlacePhoto("app-work"), null, Shapes.Hex("#8E6CDE"), OpenWorkApp)));
            more_.Add((0.4f, () => Tile("For sale", "Homes and businesses", "label", PlacePhoto("app-sale"), null, Shapes.Hex("#C9A227"), OpenForSale)));
            more_.Add((0.3f, () => Tile("Style", "Hair, clothes, face", "dress", PlacePhoto("app-me"), null, Shapes.Hex("#B05CC8"), EditCharacter)));
            foreach (var t in more_.OrderByDescending(m => m.score).Take(4)) t.draw();
        }

        // ---------- Go: everything you own ----------

        void OpenMyPlaces()
        {
            var body = PhonePage("My Places", "key"); var mine = EveryPlace.FindAll(Owns); float x = 0;
            // Countries on the left, kinds on the right.
            var lands = new List<string>(NationIds) { "west" }.FindAll(l => l == "" || l == Nation(Save.abroad) || mine.Exists(p => Nation(p.Land) == l)); string Says(string l) => lands.Count < 5 || placesLand == l ? LandName(l) : "";
            bool boats = mine.Exists(p => p.Boat >= 0); if (!boats && placesGroup == "Boats") placesGroup = "All"; if (!lands.Contains(placesLand)) placesLand = "all";
            float kinds = boats ? 4 * 94 : 3 * 94, room = PhoneW - kinds - 10, wide = 0; foreach (var l in lands) wide += LandChipWide(Says(l), 1); var strip = wide > room ? Drag(body, 0, 0, room, 70, new Vector2(wide, 70), "placelands") : body;
            foreach (var land in lands) { var l = land; int n = mine.FindAll(p => Nation(p.Land) == l).Count; x += LandChip(strip, x, 2, l, Says(l), n, placesLand == l, () => { placesLand = placesLand == l ? "all" : l; placesPick = null; OpenMyPlaces(); }); }
            float r = PhoneW;
            foreach (var (g, icon) in new[] { ("Boats", "motor-boat"), ("Business", "briefcase"), ("Homes", "house-with-garden"), ("All", "key") })
            {
                if (g == "Boats" && !boats) continue; string kind = g; r -= 84; var b = Box(body, r, 0, 84, 66, placesGroup == kind ? Hud.Mint : Panel1, () => { placesGroup = kind; placesPick = null; OpenMyPlaces(); }); b.name = "Kind " + g; Pic(b.transform, icon, 19, 10, 46); r -= 10;
            }
            var list = mine.FindAll(p => (placesLand == "all" || Nation(p.Land) == placesLand) && (placesGroup == "All" || (placesGroup == "Business" ? p.Group != "Homes" && p.Group != "Boats" : p.Group == placesGroup)));
            const float top = 80, mw = 800, gap = 14; float h = PhoneH - top;
            if (list.Count == 0)
            {
                var none = PhotoCard(body, 0, top, PhoneW, h, PlacePhoto("app-sale"), null, Panel1, false, OpenForSale); CardWords(none, "Nothing here yet", "See what's for sale", 40, 110);
                IconButton(none, 16, h - 100, 330, 80, "house-with-garden", "See it", Hud.Mint, Hud.Ink, OpenForSale); return;
            }
            // What's in this country first, the newest one leading.
            var latest = LatestPlace; list.Sort((a, b) => a == b ? 0 : (a.Land == Save.abroad) != (b.Land == Save.abroad) ? (a.Land == Save.abroad ? -1 : 1) : a == latest ? -1 : b == latest ? 1 : EveryPlace.IndexOf(a).CompareTo(EveryPlace.IndexOf(b)));
            var pick = list.Find(p => p.Key == placesPick) ?? list[0]; string shown = pick.Land;

            // The map, with a photo where each one is.
            var spots = new List<(OwnPlace p, Vector2 at)>(); Vector2 lo = new Vector2(1e9f, 1e9f), hi = -lo;
            foreach (var p in list) if (p.Land == shown && !(p.Boat >= 0 && !AtDock(p.Boat)) && DoorOf(p, out var at, out _)) { var v = Flat2(at); spots.Add((p, v)); lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); }
            bool me = MeOnMap(shown) && shown == Save.abroad; var map = PhotoCard(body, 0, top, mw, h, null, null, Panel1, false, () => OpenMap(shown, null, "Mine")); map.name = "My map";
            if (spots.Count > 0)
            {
                if (me) { lo = Vector2.Min(lo, Flat2(MapMe)); hi = Vector2.Max(hi, Flat2(MapMe)); }
                var mid = (lo + hi) / 2; float scale = Mathf.Min(0.9f, Mathf.Min((mw - 170) / Mathf.Max(1, hi.x - lo.x), (h - 300) / Mathf.Max(1, hi.y - lo.y))); mid.y -= 80 / scale; MapInto(map, shown, mid, scale, mw, h);
                Vector2 On(Vector2 at) { var v = (at - mid) * scale; return new Vector2(mw / 2 + v.x, h / 2 - v.y); }
                if (me) { var v = On(Flat2(MapMe)); YouDot(map, v.x, v.y); }
                // The picked one is biggest and on top. Where two would cover each other, the lesser one is a dot that can still be tapped.
                spots.Sort((a, b) => a.p == b.p ? 0 : a.p == pick ? -1 : b.p == pick ? 1 : list.IndexOf(a.p).CompareTo(list.IndexOf(b.p))); var taken = new List<Vector2>(); Transform front = null;
                foreach (var (p, at) in spots)
                {
                    var v = On(at); bool on = p == pick; float s = on ? 112 : 84; if (taken.Exists(o => (o - v).magnitude < 76)) s = 26; else taken.Add(v);
                    var ring = Ui.Panel("Pin " + p.Key, map, on ? Hud.Mint : Color.white, true); ring.type = Image.Type.Simple; At(ring.rectTransform, v.x - s / 2, v.y - s / 2, s, s); Ui.Shadow(ring, 0.4f, 4);
                    ring.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.5f); if (on) OpenPlace(p, OpenMyPlaces); else { placesPick = p.Key; OpenMyPlaces(); } });
                    if (s > 30) RoundPhoto(ring.transform, p, s - 12, 6); else ring.transform.SetSiblingIndex(1);
                    if (on) front = ring.transform;
                }
                if (front != null)
                {
                    front.SetAsLastSibling(); var v = On(spots[0].at); var t = Ui.Label("Name", map, pick.Name, 23, Color.white, true); t.raycastTarget = false; float tw = t.preferredWidth + 30;
                    var tag = Ui.Panel("Tag", map, new Color(0.06f, 0.08f, 0.14f, 0.9f), false, 2.2f); tag.raycastTarget = false; At(tag.rectTransform, Mathf.Clamp(v.x - tw / 2, 8, mw - tw - 8), v.y + 62, tw, 42); t.transform.SetParent(tag.transform, false); Ui.Stretch(t.rectTransform);
                }
            }
            // What gets you moving, right on the map.
            string carWhy = MyCarWhy; IconButton(map, 16, h - 104, 250, 88, "automobile", "My car", carWhy == null ? Panel1 : Dim, carWhy == null ? Color.white : Hud.Muted, () => { if (MyCarWhy is string no) { Toast(no + ".", true); return; } Hud.CloseModal(); CallCar(-1); }, 27);
            string bikeWhy = BikeBlocked(); IconButton(map, 282, h - 104, 220, 88, "bicycle", "Bike", bikeWhy == null ? Panel1 : Dim, bikeWhy == null ? Color.white : Hud.Muted, () => { if (BikeBlocked() is string no) { Toast(no + ".", true); return; } Hud.CloseModal(); CallBike(); }, 27);

            // The photos: tap one for its page, or its green button to go right now.
            const float gx = mw + 16; float cw = (PhoneW - gx - gap) / 2, ch = (h - gap * 2) / 3; var cards = new List<OwnPlace> { pick }; cards.AddRange(list.FindAll(p => p != pick));
            var grid = Drag(body, gx, top, PhoneW - gx, h, new Vector2(PhoneW - gx, Mathf.Max(h, (cards.Count + 2) / 2 * (ch + gap) - gap)), "myplaces");
            { int i = cards.Count; var buy = PhotoCard(grid, i % 2 * (cw + gap), i / 2 * (ch + gap), cw, ch, PlacePhoto("app-sale"), null, Panel1, false, OpenForSale); Pic(buy, "label", 16, 16, 60); CardWords(buy, "Buy another", "See what's for sale", 25); }
            for (int i = 0; i < cards.Count; i++)
            {
                var p = cards[i]; var c = PhotoCard(grid, i % 2 * (cw + gap), i / 2 * (ch + gap), cw, ch, PhotoOf(p), ArtOf(p), ColorOf(p), p == pick, () => OpenPlace(p, OpenMyPlaces)); c.name = "Place " + p.Key;
                Words(c, p.Name, 16, ch - 76, cw - 130, 38, 25, Color.white); Words(c, WhereOf(p), 16, ch - 42, cw - 130, 28, 17, new Color(0.8f, 0.85f, 0.94f), TextAnchor.MiddleLeft, false); if (p.Land != Save.abroad) Flag(c, p.Land, 14, 14, 48);
                var go = Box(c, cw - 104, ch - 98, 90, 84, Hud.Mint, () => TakeMeThere(p)); go.name = "Go " + p.Key; Pic(go.transform, "compass", 19, 16, 52);
                var biz = p.Biz != null ? E.Get(p.Key) : null; if (biz != null && NeedsYou(biz)) { var bell = Box(c, cw - 70, 12, 56, 52, Hud.Coral, () => OpenBusinesses(p.Key)); Pic(bell.transform, "bell", 10, 8, 36); }
                else if (p.Boat >= 0 && AtDock(p.Boat)) Pic(Box(c, cw - 66, 12, 52, 48, new Color(0.06f, 0.08f, 0.14f, 0.88f)).transform, "anchor", 9, 7, 34);
            }
        }

        // ---------- Business: what you own, and the one you picked ----------

        string bossPick;

        /// Every business by photo, and the one you picked beside them: its decision, or how it's doing, and its parts. With an id, that one is picked.
        public void OpenBusinesses(string first = null)
        {
            var body = PhonePage("My Businesses", "briefcase"); PhoneBadge(); const float top = 80, lw = 764, gap = 14; float h = PhoneH - top, x = 0;
            var far = SideBizes.FindAll(s => s.Owned(this)); int made = R.lastOffice + R.lastApts + R.lastBiz; foreach (var b in E.owned) made += b.lastProfit; foreach (var s in far) made += s.Made(this);
            if (E.owned.Count == 0 && far.Count == 0 && R.biz.Count == 0 && !R.office && !R.apts)
            {
                Action shop = () => { saleGroup = "Business"; OpenForSale(); }; var none = PhotoCard(body, 0, 0, PhoneW, PhoneH, PlacePhoto("app-sale"), null, Panel1, false, shop); CardWords(none, "Buy your first business", "It earns every day while you play", 40, 110);
                IconButton(none, 16, PhoneH - 100, 360, 80, "briefcase", "See what's for sale", Hud.Mint, Hud.Ink, shop); return;
            }
            var cards = new List<(OwnPlace p, BizState b, int profit, Action run)>(); Action here = () => OpenBusinesses();
            foreach (var o in E.owned) { var b = o; cards.Add((PlaceOf(b.id), b, b.lastProfit, () => OpenFrom(here, () => OpenCeo(b.id, 0)))); }
            if (R.office) cards.Add((PlaceOf("halden"), null, R.lastOffice, () => OpenFrom(here, () => OpenRealtyApp(0))));
            if (R.apts) cards.Add((PlaceOf("tower"), null, R.lastApts, () => OpenFrom(here, () => OpenRealtyApp(0))));
            foreach (var id in R.biz) { var s = Array.Find(Shops, q => q.id == id); if (PlaceOf(id) != null) cards.Add((PlaceOf(id), null, s.daily, () => OpenFrom(here, () => OpenRealtyApp(2)))); }
            foreach (var s in far) { var p = AgentPlace(s.Key); cards.Add((p, null, s.Made(this), () => OpenPlaceFrom(p, null, here))); }

            // Countries you own something in, and what it all made.
            var lands = new List<string>(NationIds) { "west" }.FindAll(l => cards.Exists(c => Nation(c.p.Land) == l)); if (!lands.Contains(bossLand)) bossLand = "all";
            string Says(string l) => lands.Count < 4 || bossLand == l ? LandName(l) : ""; float wide = 0; foreach (var l in lands) wide += LandChipWide(Says(l), 1); var strip = wide > 900 ? Drag(body, 0, 0, 900, 70, new Vector2(wide, 70), "bosslands") : body;
            if (lands.Count > 1) foreach (var land in lands) { var l = land; x += LandChip(strip, x, 2, l, Says(l), cards.FindAll(c => Nation(c.p.Land) == l).Count, bossLand == l, () => { bossLand = bossLand == l ? "all" : l; OpenBusinesses(); }); }
            Words(body, Money(made) + " yesterday", PhoneW - 660, 0, 380, 66, 29, made >= 0 ? Hud.Mint : Hud.Coral, TextAnchor.MiddleRight); Words(body, "Empire bonus +" + Mathf.RoundToInt((EmpireBonus(Save) - 1) * 100) + "%", PhoneW - 260, 0, 260, 66, 23, Hud.Gold, TextAnchor.MiddleRight);

            cards.RemoveAll(c => bossLand != "all" && Nation(c.p.Land) != bossLand);
            cards.Sort((a, b) => { bool na = a.b != null && NeedsYou(a.b), nb = b.b != null && NeedsYou(b.b); return na != nb ? (na ? -1 : 1) : a.profit != b.profit ? b.profit.CompareTo(a.profit) : string.CompareOrdinal(a.p.Key, b.p.Key); });
            // The one asked for, or else the next that needs a decision, or else the one you looked at last.
            if (first != null) bossPick = first; else if (!cards.Exists(c => c.p.Key == bossPick)) bossPick = null; bossPick = bossPick ?? cards[0].p.Key;
            int at = Mathf.Max(0, cards.FindIndex(c => c.p.Key == bossPick)); var pick = cards[at];
            float cw = (lw - gap) / 2, ch = (h - gap * 2) / 3; int rows = (cards.Count + 2) / 2; var grid = Drag(body, 0, top, lw, h, new Vector2(lw, Mathf.Max(h, rows * (ch + gap) - gap)), "businesses");
            for (int i = 0; i <= cards.Count; i++)
            {
                float cx = i % 2 * (cw + gap), cy = i / 2 * (ch + gap);
                if (i == cards.Count) { var buy = PhotoCard(grid, cx, cy, cw, ch, PlacePhoto("app-sale"), null, Panel1, false, () => { saleGroup = "Business"; OpenForSale(); }); Pic(buy, "label", 16, 16, 60); CardWords(buy, "Buy another", "See what's for sale", 25); break; }
                var k = cards[i]; var c = PhotoCard(grid, cx, cy, cw, ch, PhotoOf(k.p), AgentArt(k.p), ColorOf(k.p), i == at, () => OpenBusinesses(k.p.Key)); c.name = "Business " + k.p.Key;
                Words(c, k.p.Name, 16, ch - 84, cw - 28, 38, 26, Color.white); var gain = Box(c, 12, ch - 46, 214, 36, new Color(0.06f, 0.08f, 0.14f, 0.9f)); Words(gain.transform, Money(k.profit) + " yesterday", 10, 0, 196, 36, 20, k.profit >= 0 ? Hud.Mint : Hud.Coral, TextAnchor.MiddleCenter); if (k.p.Land != "") Flag(c, k.p.Land, 14, 14, 48);
                if (k.b != null) Badge(c, (k.b.evt >= 0 ? 1 : 0) + (k.b.report >= 0 ? 1 : 0), 12, 12);
                var runs = k.b != null ? AgentOf(k.b) : AgentFor(far.Find(s => s.Key == k.p.Key)?.Sector ?? "property"); if (runs != null && (k.b == null || !NeedsYou(k.b))) AgentFace(c, cw - 70, 12, 58, runs);
            }

            // The one you picked.
            const float px = lw + 18; float w = PhoneW - px; var side = Box(body, px, top, w, h, Panel1); side.name = "Picked"; var st = pick.b;
            Words(side.transform, pick.p.Name, 24, 12, w - 320, 76, 38, Color.white); IconButton(side.transform, w - 290, 14, 274, 76, "compass", "Take me there", Hud.Mint, Hud.Ink, () => TakeMeThere(pick.p), 24);
            if (st == null)
            {
                var big = PhotoCard(side.transform, 16, 104, w - 32, h - 222, PhotoOf(pick.p), AgentArt(pick.p), ColorOf(pick.p), false, pick.run); CardWords(big, Money(pick.profit) + " yesterday", pick.p.What, 34);
                IconButton(side.transform, 16, h - 104, w - 32, 88, "briefcase", "Run it", Panel2, Color.white, pick.run, 30); return;
            }
            var d = DefOf(st); const float partH = 138; float mid = h - 104 - partH - 30;
            if (NeedsYou(st)) DecideCard(side.transform, 0, 96, w, mid + 4, st, false, () => { var next = Waiting(); if (next.Count > 0 && !NeedsYou(st)) { bossLand = "all"; OpenBusinesses(next[0].id); } else OpenBusinesses(st.id); });
            else
            {
                float sw = (w - 32 - gap * 3) / 4; void Stat(int i, string icon, string value, string label, Color? c = null) => PicStat(side.transform, new Vector2(16 + i * (sw + gap), -104), new Vector2(sw, 158), icon, value, label, c);
                Stat(0, "money-bag", Money(st.weekRev), "This week"); Stat(1, "beaming-face-with-smiling-eyes", st.lastCustomers.ToString("N0"), st.lastLost > 0 ? st.lastLost + " turned away" : "Customers", st.lastLost > 0 ? Hud.Coral : (Color?)null); Stat(2, "glowing-star", st.stars.ToString("0.0"), "Stars", Hud.Gold); Stat(3, "man-cook", st.staff.Count.ToString(), "Level " + TeamLevel(st) + " team");
                var chart = Box(side.transform, 16, 276, w - 32, mid - 172, Dim, () => pick.run()); chart.name = "Today"; float max = 1, ch2 = mid - 172; foreach (var p in st.history) max = Mathf.Max(max, Mathf.Abs(p)); float step = (w - 72) / 14;
                Words(chart.transform, st.history.Count == 0 ? "Profit shows up here tomorrow" : "Last " + st.history.Count + " days", 18, 6, 500, 30, 19, Hud.Muted);
                for (int i = 0; i < st.history.Count && i < 14; i++) { float v = st.history[i], bh = Mathf.Max(5, Mathf.Abs(v) / max * (ch2 - 70) * 0.66f), zero = 40 + (ch2 - 56) * 0.68f; var bar = Ui.Panel("Bar", chart.transform, v >= 0 ? Hud.Mint : Hud.Coral, false, 3f); bar.raycastTarget = false; bh = v >= 0 ? bh : Mathf.Min(bh, ch2 - zero - 8); At(bar.rectTransform, 20 + i * step, v >= 0 ? zero - bh : zero + 2, step - 10, bh); }
            }
            // Its parts, one tap each.
            int parts = CeoTabs.Length + (d.Special != null ? 1 : 0); const float g = 10; float tw = (w - 32 - g * (parts - 1)) / parts;
            for (int i = 0; i < parts; i++)
            {
                int tab = i; bool special = i >= CeoTabs.Length; var t = Box(side.transform, 16 + i * (tw + g), h - partH - 16, tw, partH, Panel2, () => OpenFrom(() => OpenBusinesses(st.id), () => OpenCeo(st.id, tab))); t.name = "Part " + (special ? "Special" : CeoTabs[i]);
                Pic(t.transform, special ? BizArt(d) : ActIcons.Art(CeoPics[i]), tw / 2 - 34, 18, 68); Words(t.transform, special ? d.Special : CeoTabs[i], 4, 92, tw - 8, 36, 22, Color.white, TextAnchor.MiddleCenter);
            }
        }

        // ---------- Street: the corners, and what you have to sell ----------

        string runnerCity;

        void OpenRunners(string city = null)
        {
            if (city != null) runnerCity = city; if (runnerCity == null) runnerCity = Markets[0].City;
            var body = PhonePage("Street", "herb"); var cities = new List<string>(); foreach (var m in Markets) if (!cities.Contains(m.City)) cities.Add(m.City);
            const float gap = 12, mw = 890, top = 78; float h = PhoneH - top, all = 0; var wide = new List<float>(); foreach (var c in cities) { float w0 = 92 + c.Length * 14; wide.Add(w0); all += w0 + gap; }
            var strip = all > mw + gap ? Drag(body, 0, 0, mw, 66, new Vector2(all, 66), "cities") : body; float x = 0; int bags = 0, pay = 0; foreach (var c in Save.corners) if (CornerWorkers(c) > 0) { bags += c.today; pay += c.todayPay; }
            for (int i = 0; i < cities.Count; i++)
            {
                string k = cities[i]; int n = 0; foreach (var m in Markets) if (m.City == k && CornerOf(m) != null) n += CornerWorkers(CornerOf(m)); bool on = k == runnerCity; float cw = wide[i];
                var chip = Box(strip, x, 0, cw, 66, on ? Hud.Mint : Panel1, () => OpenRunners(k)); Words(chip.transform, k, 18, 0, cw - 72, 66, 24, on ? Hud.Ink : Color.white);
                var dot = Ui.Panel("N", chip.transform, on ? Hud.Ink : n > 0 ? Hud.Mint : new Color(1, 1, 1, 0.15f), true); dot.type = Image.Type.Simple; dot.raycastTarget = false; At(dot.rectTransform, cw - 52, 13, 40, 40); Ui.Stretch(Ui.Label("N", dot.transform, n.ToString(), 20, on || n == 0 ? Color.white : Hud.Ink, true).rectTransform); x += cw + gap;
            }
            // The map: tap a spot to send somebody.
            var here = Markets.FindAll(m => m.City == runnerCity); Vector2 lo = new Vector2(1e9f, 1e9f), hi = -lo; foreach (var m in here) { lo = Vector2.Min(lo, Flat2(m.At)); hi = Vector2.Max(hi, Flat2(m.At)); }
            string land = EuroCity.All.Find(c => new Rect(c.Origin.x + c.Ground.xMin, c.Origin.y + c.Ground.yMin, c.Ground.width, c.Ground.height).Contains(Flat2(here[0].At)))?.Id ?? (here[0].At.z < -24000 ? "norrland" : here[0].At.z < -15000 ? "sweden" : here[0].At.z < -5000 && here[0].At.x > 3500 ? "west" : here[0].At.z < -5000 ? "italy" : "");
            var mid = (lo + hi) / 2; float scale = Mathf.Min(1.4f, Mathf.Min((mw - 260) / Mathf.Max(1, hi.x - lo.x), (h - 220) / Mathf.Max(1, hi.y - lo.y)));
            var map = PhotoCard(body, 0, top, mw, h, null, null, Panel1, false, null); MapInto(map, land, mid, scale, mw, h); var fadeOut = map.Find("Frame/Fade"); if (fadeOut != null) fadeOut.gameObject.SetActive(false);
            const float d = 100; var named = new List<Rect>(); var spot = here.ConvertAll(m => { var v = (Flat2(m.At) - mid) * scale; return new Vector2(mw / 2 + v.x, h / 2 - v.y); });
            // Spots close together move apart until a thumb can tell them from each other.
            for (int turn = 0; turn < 40; turn++) for (int i = 0; i < spot.Count; i++) for (int j = i + 1; j < spot.Count; j++) { var off = spot[j] - spot[i]; float far = off.magnitude; if (far >= d + 14) continue; var push = (far > 1 ? off / far : Vector2.right) * (d + 15 - far) / 2; spot[i] -= push; spot[j] += push; }
            for (int i = 0; i < spot.Count; i++) { spot[i] = new Vector2(Mathf.Clamp(spot[i].x, d / 2 + 8, mw - d / 2 - 8), Mathf.Clamp(spot[i].y, d / 2 + 8, h - d / 2 - 8)); named.Add(new Rect(spot[i].x - d / 2, spot[i].y - d / 2, d, d)); }
            foreach (var m in here)
            {
                var mm = m; var c = CornerOf(m); int n = c == null ? 0 : CornerWorkers(c); float px = spot[here.IndexOf(m)].x, py = spot[here.IndexOf(m)].y;
                var ring = Ui.Panel("Spot " + SpotName(m), map, n > 0 ? Hud.Mint : Hud.Glass, true); ring.type = Image.Type.Simple; At(ring.rectTransform, px - d / 2, py - d / 2, d, d); Ui.Shadow(ring, 0.4f, 4); ring.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.5f); CornerDial(mm, true); });
                Pic(ring.transform, n > 0 ? "man-running" : "triangular-flag", 20, 16, 62); if (n > 0) Badge(ring.transform, n, -6, -6);
                // The name and what it made go under the spot, over it, or beside it: wherever nothing else is.
                float tw = 214, th = n > 0 ? 62 : 38; var where = new Rect(px - tw / 2, py + d / 2 + 6, tw, th); foreach (var (ox, oy) in new[] { (-tw / 2, d / 2 + 6), (-tw / 2, -d / 2 - 6 - th), (d / 2 + 6, -th / 2), (-d / 2 - 6 - tw, -th / 2) }) { var r = new Rect(px + ox, py + oy, tw, th); if (r.xMin < 4 || r.xMax > mw - 4 || r.yMin < 4 || r.yMax > h - 4 || named.Exists(o => o.Overlaps(r))) continue; where = r; break; }
                named.Add(where); var tag = Ui.Panel("Tag", map, new Color(0.06f, 0.08f, 0.14f, 0.9f), false, 2.2f); tag.raycastTarget = false; At(tag.rectTransform, where.x, where.y, tw, th); Words(tag.transform, SpotName(m), 6, 0, tw - 12, 38, 20, Color.white, TextAnchor.MiddleCenter);
                if (n > 0) Words(tag.transform, "+$" + c.todayPay.ToString("N0") + " · " + c.today + " bags", 6, 32, tw - 12, 28, 17, Hud.Gold, TextAnchor.MiddleCenter);
            }

            // What's on the shelf: tap one to restock it.
            const float gx = mw + 16; float w = PhoneW - gx, gw = (w - gap * 2) / 3; const float gh = 122; int shelf = (Goods.Length + 2) / 3; float y = shelf * (gh + gap);
            for (int g = 0; g < Goods.Length; g++)
            {
                int i = g; bool locked = GoodLocked(g); var tint = Shapes.Hex(Goods[g].color); var c = Box(body, gx + g % 3 * (gw + gap), g / 3 * (gh + gap), gw, gh, locked ? Dim : Color.Lerp(Dim, tint, 0.55f), () => { if (locked) { Toast(LockWhy(i) + ".", true); return; } OpenFrom(() => OpenRunners(), () => OrderDial(i)); }); c.name = "Good " + Goods[g].name;
                Pic(c.transform, ActIcons.Card(Goods[g].name, "stash"), 12, 22, 78).color = new Color(1, 1, 1, locked ? 0.25f : 1); if (locked) Pic(c.transform, "locked", 30, 40, 42);
                Words(c.transform, Goods[g].name, 98, 22, gw - 104, 40, 24, locked ? Hud.Muted : Color.white); Words(c.transform, locked ? "Locked" : Save.dealStock[g].ToString("N0"), 98, 62, gw - 104, 38, 25, locked ? Hud.Muted : Save.dealStock[g] > 0 ? Hud.Gold : Hud.Coral);
            }
            float half = (w - gap) / 2, left = PhoneH - y, bh = (left - gap * 2) * 0.36f;
            IconButton(body, gx, y, half, bh, "handshake", "Sell", Hud.Mint, Hud.Ink, () => OpenFrom(() => OpenRunners(), () => OpenMarket(0)), 32); IconButton(body, gx + half + gap, y, half, bh, "package", "Restock", Hud.Gold, Hud.Ink, () => OpenFrom(() => OpenRunners(), OrderStock), 32); y += bh + gap;
            float rest = PhoneH - y, heat = Mathf.Clamp(Save.heat, 0, 100); var hot = heat >= 60 ? Hud.Coral : heat >= 30 ? Hud.Gold : Hud.Mint;
            var sold = Box(body, gx, y, half, rest, Panel1, OpenCrewApp); sold.name = "Sold today"; Pic(sold.transform, "money-with-wings", 20, rest / 2 - 40, 80); Words(sold.transform, "+$" + pay.ToString("N0"), 114, rest / 2 - 44, half - 126, 50, 34, Hud.Gold); Words(sold.transform, bags + " bags today", 114, rest / 2 + 4, half - 126, 34, 20, Hud.Muted);
            var law = Box(body, gx + half + gap, y, half, rest, Panel1, () => OpenFrom(() => OpenRunners(), () => OpenMarket(3))); law.name = "Heat"; Pic(law.transform, "detective", 20, rest / 2 - 40, 80); Words(law.transform, "Heat " + Mathf.RoundToInt(heat), 114, rest / 2 - 44, half - 126, 50, 34, hot); Words(law.transform, heat >= 60 ? "They're watching" : heat >= 30 ? "Getting warm" : "Nice and quiet", 114, rest / 2 + 4, half - 126, 34, 20, Hud.Muted);
        }
    }
}
