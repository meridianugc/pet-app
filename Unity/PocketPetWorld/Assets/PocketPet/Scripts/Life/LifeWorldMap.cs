using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The map beyond the block you're on: a switch between Home, Italy and Sweden, the world with every
    /// country on it, and everything you own or could buy as photos on the map.
    public partial class Life
    {
        const float PickH = 330;
        string mapView = "";

        /// Where you are on the map: inside a building it's the door you came in by.
        Vector3 MapMe => airIn != null ? GateOf(Save.abroad, false) : OffMap && lastOutside != Vector3.zero ? lastOutside : MePos;
        bool MeOnMap(string land) => land == Save.abroad && (land == "" ? Town.World : LandMap.Of(land)?.area.R ?? LandHere?.Area ?? new Rect()).Contains(Flat2(MapMe));

        // ---------- Drawing ----------

        static List<MapArt.Bit> homeBits; static int homeBitsOf;

        /// Home drawn the same light way as the other countries. The big map used to be thousands of separate little pictures,
        /// which held the phone up for 2.3 seconds every time it opened (TestFlight 454).
        List<MapArt.Bit> HomeBits
        {
            get
            {
                if (homeBits != null && homeBitsOf == Town.Map.Count + Town.Roads.Count + Town.Ways.Count) return homeBits;
                homeBitsOf = Town.Map.Count + Town.Roads.Count + Town.Ways.Count;
                float point = 1 / Mathf.Min(1180 / Town.World.width, 676 / Town.World.height);   // metres to a point on the big map
                homeBits = new List<MapArt.Bit>();
                void Area(Rect r, Color c, float grow = 0, float round = 0) => homeBits.Add(new MapArt.Bit { A = new Vector2(r.xMin - grow, r.center.y), B = new Vector2(r.xMax + grow, r.center.y), Half = r.height / 2 + grow, Round = round, C = c });
                Area(Town.World, Shapes.Hex("#7FAF72"));
                var shapes = new List<(Rect area, Color color, int layer)>(Town.Map); shapes.Sort((a, b) => a.layer.CompareTo(b.layer));
                var road = Shapes.Hex("#E9ECF2"); bool drawn = false;
                void Roads()
                {
                    drawn = true;
                    foreach (var r in Town.Roads) Area(r.Area, Shapes.Hex("#AEB6C4"), 0.6f * point);
                    foreach (var r in Town.Roads) Area(r.Area, Shapes.Hex(r.Highway ? "#F6C964" : "#FFFFFF"));
                    foreach (bool edge in new[] { true, false })
                        foreach (var w in Town.Ways)
                        {
                            bool inter = w.Name.StartsWith("I-"); float half = (inter ? Mathf.Max(w.Half, 7) : w.Half) + (edge ? 1.2f * point : 0);
                            var col = edge ? inter ? Shapes.Hex(Interstate(w.Name, true)) : Shapes.Hex("#AEB6C4") : inter ? Shapes.Hex(Interstate(w.Name, false)) : Shapes.Hex(w.Raised ? "#F6C964" : "#FFFFFF");
                            for (int i = 0; i + 4 < w.P.Count; i += 4)
                            {
                                int j = i + 8 < w.P.Count ? i + 4 : w.P.Count - 1; Vector2 a = Flat2(w.P[i]), b = Flat2(w.P[j]), d = (b - a).normalized * half * 0.5f;
                                homeBits.Add(new MapArt.Bit { A = a - d, B = b + d, Half = half, C = col });
                            }
                        }
                }
                foreach (var (area, color, layer) in shapes)
                {
                    if (layer == 0) continue;
                    if (layer >= 3 && !drawn) Roads();
                    if (Town.IsWayMapMark(area, color, layer)) continue;
                    if (layer == 2 && Mathf.Abs(color.r - road.r) < 0.01f && Mathf.Abs(color.g - road.g) < 0.01f && Mathf.Abs(color.b - road.b) < 0.01f) continue;
                    Area(area, color, 0, layer < 2 ? 40 / 6f * point : 0);
                }
                if (!drawn) Roads();
                return homeBits;
            }
        }

        List<MapArt.Bit> BitsOf(string land) => land == "" ? HomeBits : LandMap.Of(land)?.Bits ?? (LandHere != null && LandHere.Id == land ? MapArt.Of(LandHere) : null);

        const int Sheet = 12000;   // strips to a picture: one shape holds 65,000 corners
        static void LayBits(List<MapArt.Bit> bits, Transform parent, Vector2 middle, float perMeter, Vector2 size, float reach = 0)
        {
            for (int i = 0; i < bits.Count; i += Sheet)
            {
                var go = new GameObject("Country " + i, typeof(RectTransform)); go.transform.SetParent(parent, false);
                var art = go.AddComponent<MapArt>(); art.raycastTarget = false; Ui.Place(art.rectTransform, Center, Center, Vector2.zero, size);
                if (reach > 0) art.Near(middle, reach);
                art.Show(bits, i, Mathf.Min(i + Sheet, bits.Count), middle, perMeter);
            }
        }

        /// Draws the map around a point inside a photo card, `perMeter` points to a meter.
        void MapInto(RectTransform card, string land, Vector2 middle, float perMeter, float w, float h)
        {
            var bits = BitsOf(land); var frame = card.Find("Frame"); if (bits == null || frame == null) return;
            frame.GetComponent<Image>().color = Shapes.Hex(land == "" ? "#7FAF72" : "#8FB9D2");
            LayBits(bits, frame, middle, perMeter, new Vector2(w, h), new Vector2(w, h).magnitude / 2 / perMeter);
            var dark = frame.Find("Fade"); if (dark != null) dark.SetAsFirstSibling();
        }

        void YouDot(Transform p, float x, float y)
        {
            var d = Ui.Panel("You", p, Color.white, true); d.type = Image.Type.Simple; d.raycastTarget = false; At(d.rectTransform, x - 21, y - 21, 42, 42);
            var f = Ui.Panel("Fill", d.transform, DriveHud.WayColor, true); f.type = Image.Type.Simple; f.raycastTarget = false; Ui.Stretch(f.rectTransform, 5, 5, 5, 5);
            var a = Ui.Rect("Arrow", d.transform).gameObject.AddComponent<Image>(); a.sprite = Icons.Get("play1"); a.raycastTarget = false; Ui.Place(a.rectTransform, Center, Center, Vector2.zero, new Vector2(20, 20));
            d.rectTransform.pivot = Center; d.rectTransform.anchoredPosition = new Vector2(x, -y); d.rectTransform.localRotation = Quaternion.Euler(0, 0, 90 - (InCar && MyCar != null ? MyCar.transform.eulerAngles.y : You.transform.eulerAngles.y));
        }

        System.Collections.IEnumerator FileRoadLabels(LandMap m, RectTransform names)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            foreach (var w in m.streets)
            {
                if (clock.ElapsedMilliseconds >= 3) { yield return null; if (names == null) yield break; clock.Restart(); }
                var bg = Ui.Panel("Tag", names, w.main ? Shapes.Hex("#FBE3A4") : new Color(1, 1, 1, 0.92f), false, 3f); bg.raycastTarget = false;
                var t = Ui.Label("Road", bg.transform, w.name, 14, Shapes.Hex(w.main ? "#5A4300" : "#4A5263"), true); t.horizontalOverflow = HorizontalWrapMode.Overflow; float tw = t.preferredWidth + 14;
                Ui.Place(bg.rectTransform, Center, Center, Vector2.zero, new Vector2(tw, 22)); Ui.Stretch(t.rectTransform); bg.rectTransform.localRotation = Quaternion.Euler(0, 0, w.tilt);
                bg.gameObject.SetActive(false);
                mapRoads.Add((t, bg.rectTransform, new Vector2(w.x, w.z), Mathf.Abs(w.tilt) > 45, w.main, new Vector2(tw, 22)));
            }
            if (mapPad != null) MapRefresh();
        }

        // ---------- What's on it ----------

        /// The places of the country you're looking at, from its map file, or from the country itself when you're there.
        List<MapPlace> ViewPlaces(out List<(string name, Vector2 at)> districts)
        {
            var file = LandMap.Of(mapView); var there = LandHere != null && LandHere.Id == mapView ? LandHere : null;
            if (there != null)
            {
                var live = AwayMapPlaces(there, out districts);
                foreach (var p in live) { p.Own = EveryPlace.Find(x => x.Land == mapView && x.Name == p.Name); if (p.Own != null) { p.Mine = Owns(p.Own); p.Cat = p.Own.Group == "Homes" ? "Home" : "Shops"; p.Prio = p.Mine ? 0 : 6; } }
                return live;
            }
            districts = new List<(string, Vector2)>();
            foreach (var d in file.districts) if (d.w < file.area.w * 0.9f && d.name != AirportName(mapView)) districts.Add((d.name, d.R.center));
            var list = new List<MapPlace>();
            foreach (var p in file.places)
            {
                var own = string.IsNullOrEmpty(p.id) ? null : PlaceOf(p.id); bool mine = own != null && Owns(own);
                list.Add(new MapPlace
                {
                    At = p.At, Go = p.Stand, Name = p.name, Cat = p.cat, Pic0 = string.IsNullOrEmpty(p.pic) ? null : p.pic, Own = own, Mine = mine,
                    Color = Shapes.Hex(mine ? "#3DDC97" : p.cat == "Home" ? "#E8B04A" : p.cat == "Shops" ? "#4FA3FF" : p.cat == "Work" ? "#8E7BE8" : p.cat == "Now" ? "#FFFFFF" : "#F08A4B"),
                    Prio = mine ? 0 : own != null ? 6 : p.cat == "Fun" ? 2 : p.cat == "Now" ? 5 : 4,
                });
            }
            // What you own there without a pin in the file (the cliff house).
            foreach (var own in EveryPlace)
                if (own.Land == mapView && Owns(own) && !list.Exists(p => p.Own == own) && DoorOf(own, out var at, out _)) list.Add(new MapPlace { At = Flat2(at), Go = at, Name = own.Name, Cat = own.Group == "Homes" ? "Home" : "Shops", Own = own, Mine = true, Color = Hud.Mint });
            return list;
        }

        static readonly Dictionary<string, string> PinOf = new Dictionary<string, string> { { "Home", "maple" }, { "Cedar Cottage", "cottage" }, { "Your cottage", "cottage" }, { "Your villa", "villa" }, { "Halden Tower", "halden" }, { "Your tower", "halden" }, { "The Vantage", "tower" }, { "Your apartments", "tower" } };

        /// Home's own homes and businesses: pins that stand for one get its photo, and the rest are added.
        void AddOwnable(List<MapPlace> list)
        {
            list.RemoveAll(p => p.Name == "Your shops");
            foreach (var m in EveryPlace)
            {
                if (m.Land != "" || m.Boat >= 0 && !AtDock(m.Boat) || !DoorOf(m, out var at, out _)) continue;
                bool mine = Owns(m);
                var same = list.FindAll(p => p.Name == m.Name || PinOf.TryGetValue(p.Name, out var k) && k == m.Key);
                var pin = same.Count > 0 ? same[0] : null;
                for (int i = 1; i < same.Count; i++) list.Remove(same[i]);
                if (pin == null) list.Add(pin = new MapPlace { At = Flat2(at), Name = m.Name, Color = ColorOf(m) });
                pin.Own = m; pin.Mine = mine; pin.Go = at; pin.Cat = m.Group == "Homes" ? "Home" : m.Boat >= 0 ? "Fun" : m.Group == "Offices" ? "Towers" : "Shops"; pin.Prio = mine ? 1 : m.Group == "Offices" ? 4 : 6;
                if (mine) { pin.Color = Hud.Mint; pin.Name = m.Name; }
            }
        }

        // ---------- The row of flags and pictures over the map ----------

        void MapHeader(RectTransform card)
        {
            var phone = Box(card, 30, 18, 62, 62, Panel2, OpenPhone);
            for (int i = 0; i < 4; i++) { var d = Ui.Panel("Dot", phone.transform, Color.white, false, 6f); d.raycastTarget = false; At(d.rectTransform, 16 + i % 2 * 17, 16 + i / 2 * 17, 13, 13); }
            Pic(Box(card, 106, 18, 72, 62, Panel1, OpenWorldMap).transform, "world-map", 13, 8, 46);
            float x = 192;
            // Home, the country you're looking at, the one you're in, those where you own something, the West, then the rest as far as they fit. Only the one you look at says its name.
            float end = 1740 - 100 - 74 * MapCats.Length - 20; var lands = new List<string> { "" }; void Want(string id) { if (!lands.Contains(id)) lands.Add(id); }
            Want(Nation(mapView)); Want(Nation(Save.abroad)); foreach (var p in EveryPlace) if (Owns(p)) Want(Nation(p.Land)); Want("west"); foreach (var id in NationIds) Want(id);
            foreach (var land in lands)
            {
                var l = land; int n = EveryPlace.FindAll(p => Nation(p.Land) == l && Owns(p)).Count; if (x + LandChipWide(Nation(mapView) == l ? LandName(l) : "", n) > end) break;
                x += LandChip(card, x, 18, l, Nation(mapView) == l ? LandName(l) : "", n, Nation(mapView) == l, () => OpenMap(MainLand(l)));
            }
            if (Nation(mapView) == "sweden" && x + 170 < end) LandChip(card, x, 18, "norrland", "North", -1, mapView == "norrland", () => OpenMap(mapView == "norrland" ? "sweden" : "norrland"));
            // Pictures that pick what the map shows.
            float r = 1740 - 100;
            for (int i = MapCats.Length - 1; i >= 0; i--) { r -= 74; MapFilterButton(card, r, i); }
            mapChips.Reverse(); PaintChips();
        }

        void MapFilterButton(RectTransform card, float x, int i)
        {
            string cat = MapCats[i];
            var chip = Box(card, x, 18, 64, 62, Panel1, () => { mapFilter = cat; PaintChips(); FillMapList(); if (cat == "Mine") mapPad.FlyTo(Vector2.zero, 1); MapRefresh(); });
            chip.rectTransform.pivot = Center; chip.rectTransform.anchoredPosition = new Vector2(x + 32, -49);
            Pic(chip.transform, cat == "Mine" ? "key" : cat == "All" ? "round-pushpin" : CatPic(cat), 11, 10, 42);
            mapChips.Add(chip);
        }

        // ---------- The place you picked ----------

        void ShowPicked(MapPlace p)
        {
            mapSel = p;
            for (int i = mapCard.childCount - 1; i >= 0; i--) Destroy(mapCard.GetChild(i).gameObject);
            float w = mapCard.rect.width > 10 ? mapCard.rect.width : 470; bool here = MeOnMap(mapView); var me = Flat2(MapMe); string land = mapView;
            string Far(Vector2 at) => here ? "  ·  " + Dist(at - me) : "";
            string Area(Vector2 at) => land == "" ? Town.District(new Vector3(at.x, 0, at.y)) : (LandMap.Of(land)?.DistrictAt(new Vector3(at.x, 0, at.y)) ?? CityOf(land)) + ", " + StateAt(land, at);
            if (p == null && mapDrop == null)
            {
                if (waypoint != null && mapWorld.Contains(Flat2(waypoint.Value)))
                {
                    var c = PhotoCard(mapCard, 0, 0, w, PickH, null, ActIcons.Art("round-pushpin"), DriveHud.WayColor, false, null);
                    CardWords(c, waypointName, "Your waypoint" + Far(Flat2(waypoint.Value)), 27, 84);
                    IconButton(c, 14, PickH - 86, w - 28, 72, "cross-mark", "Clear waypoint", Panel2, Color.white, () => { Save.trip = ""; ClearWaypoint(false); Hud.CloseModal(); mapPad = null; });
                    return;
                }
                // Nothing picked: the newest place you own in this country, or a way in.
                var mine = mapPlaces.FindAll(x => x.Mine && x.Own != null); var last = LatestPlace; var show = mine.Find(x => x.Own == last) ?? (mine.Count > 0 ? mine[mine.Count - 1] : null);
                if (show != null) { p = show; }
                else
                {
                    var c = PhotoCard(mapCard, 0, 0, w, PickH, PlacePhoto("app-sale"), ActIcons.Art("house-with-garden"), Panel1, false, () => { saleLand = Nation(land); OpenForSale(); });
                    FlagTag(c, land, LandName(land), 14, 14); CardWords(c, "Nothing of yours here yet", "Tap to see what's for sale", 26);
                    return;
                }
            }
            RectTransform card; Vector3 go; string name;
            if (p == null)
            {
                go = mapDrop.Value; name = NearPlace(go);
                card = PhotoCard(mapCard, 0, 0, w, PickH, null, ActIcons.Art("round-pushpin"), Hud.Coral, false, null);
                CardWords(card, "Dropped pin", "Near " + name + Far(Flat2(go)), 27, 84);
            }
            else
            {
                go = p.Go; name = p.Name; var own = p.Own;
                card = PhotoCard(mapCard, 0, 0, w, PickH, own != null ? PhotoOf(own) : null, PlaceArt(p), p.Color, p.Mine, own != null ? () => OpenPlace(own, () => OpenMap(land, own.Key)) : (Action)null);
                FlagTag(card, land, p.Mine ? "Yours" : own != null ? "For sale" : p.Cat == "Now" ? "Right now" : p.Cat, 14, 14);
                if (p.ForSale) PriceTag(card, "$" + own.Price.ToString("N0"), 14, 68);
                CardWords(card, name, (p.Own != null && p.Own.Boat >= 0 ? WhereOf(p.Own) : Area(p.At)) + Far(p.At), 27, 84);
            }
            bool more = p != null && p.Own != null, isWay = waypoint != null && (Flat2(waypoint.Value) - Flat2(go)).sqrMagnitude < 4; float bw = more ? w - 28 - 96 : w - 28;
            if (isWay) IconButton(card, 14, PickH - 86, bw, 72, "cross-mark", "Clear waypoint", new Color(0.2f, 0.25f, 0.38f), Color.white, () => { Save.trip = ""; ClearWaypoint(false); Hud.CloseModal(); mapPad = null; });
            else IconButton(card, 14, PickH - 86, bw, 72, "compass", "Take me there", Hud.Mint, Hud.Ink, () =>
            {
                if (more) { TakeMeThere(p.Own); return; }
                if (land == Save.abroad && (land == "" || p == null)) { Hud.CloseModal(); mapPad = null; Save.trip = ""; SetWaypoint(go, name); }
                else TakeMeThere(name, land, go, 0);
            });
            if (more) { var own = p.Own; Pic(Box(card, w - 14 - 84, PickH - 86, 84, 72, new Color(0.2f, 0.25f, 0.38f), () => PlaceDial(own, land)).transform, p.Mine ? "gear" : "key", 18, 12, 48); }
        }

        /// What you can do with one of your places, as a dial over the map.
        void PlaceDial(OwnPlace p, string land)
        {
            if (!Owns(p)) { OpenPlace(p, () => OpenMap(land, p.Key)); return; }
            Action back = () => OpenMap(land, p.Key);
            var items = new List<RadialDial.Item> { new RadialDial.Item { Label = "Take me there", Icon = "compass", Tint = Hud.Mint, Sub = p.Land == Save.abroad ? "All the way to the door" : "Drive, fly and a taxi to the door", Pick = () => TakeMeThere(p) } };
            if (p.Biz != null)
            {
                items.Add(new RadialDial.Item { Label = "Run it", Icon = "briefcase", Sub = "Your desk", Pick = () => OpenFrom(back, () => OpenCeo(p.Key, 0)) });
                items.Add(new RadialDial.Item { Label = "Staff", Icon = "busts-in-silhouette", Sub = E.Get(p.Key).staff.Count + " working there", Pick = () => OpenFrom(back, () => OpenCeo(p.Key, 1)) });
                items.Add(new RadialDial.Item { Label = "Grow it", Icon = "chart-increasing", Sub = "Upgrades and more locations", Pick = () => OpenFrom(back, () => OpenCeo(p.Key, 5)) });
            }
            else if (p.Far != null) { int n = FarHome(p.Key); if (n < EuroBiz.Top) items.Add(new RadialDial.Item { Label = "Grow it", Icon = "chart-increasing", Sub = p.Far.Grow + ", $" + p.Far.GrowPrice(n).ToString("N0"), Pick = () => { if (!CanBuy(Save, p.Far.GrowPrice(n))) Toast(ShortBy(Save, p.Far.GrowPrice(n)), true); else GrowEuroBiz(p.Far); back(); } }); }
            else if (p.Shop >= 0 || p.Group == "Offices") items.Add(new RadialDial.Item { Label = "Run it", Icon = "briefcase", Sub = "Rent, tenants and what it makes", Pick = () => OpenFrom(back, () => OpenRealtyApp(p.Shop >= 0 ? 2 : 0)) });
            if (p.Home != null) items.Add(new RadialDial.Item { Label = "Upgrades", Icon = "building-construction", Sub = "Garage, vault, hideout and tunnel", Pick = () => OpenFrom(back, () => OpenHomeUps(p.Home)) });
            items.Add(new RadialDial.Item { Label = "Look at it", Icon = "camera", Sub = "Its photo and the trip there", Pick = () => OpenPlace(p, back) });
            Hud.OpenDial(p.Name, items, new RadialDial.Options { Icon = "key" });
        }

        // ---------- The world ----------

        void OpenWorldMap()
        {
            var body = PhonePage("The world", "world-map", () => OpenMap());
            var sea = Box(body, 0, 0, PhoneW, PhoneH, Shapes.Hex("#2A5F8C")); sea.gameObject.AddComponent<Mask>();
            // Soft rings of shallower water, so it reads as an ocean.
            foreach (var (x, y, d) in new[] { (260f, 330f, 760f), (1000f, 160f, 620f), (1130f, 480f, 720f) }) { var ring = Ui.Panel("Shallow", sea.transform, new Color(0.45f, 0.75f, 0.92f, 0.16f), true); ring.type = Image.Type.Simple; ring.raycastTarget = false; At(ring.rectTransform, x - d / 2, y - d / 2, d, d); }
            string trip = Trip?.Land; const float ex = 560; RailMap(sea.transform, ex, 16, PhoneW - ex - 16, PhoneH - 32, trip);
            void Island(string land, float x, float y, float w, float h)
            {
                var mine = EveryPlace.FindAll(p => Nation(p.Land) == land && Owns(p)); bool here = Nation(Save.abroad) == land;
                var world = land == "" ? Town.World : LandMap.Of(land)?.area.R ?? new Rect(0, 0, 1, 1); float scale = Mathf.Max(w / world.width, h / world.height);
                var c = PhotoCard(sea.transform, x, y, w, h, null, null, Color.white, here, () => OpenMap(land)); MapInto(c, land, world.center, scale, w, h); ShadeBottom(c);
                foreach (var p in mine)
                {
                    if (p.Land != land || p.Boat >= 0 && !AtDock(p.Boat) || !DoorOf(p, out var at, out _)) continue;
                    var v = (Flat2(at) - world.center) * scale; float px = Mathf.Clamp(w / 2 + v.x, 30, w - 30), py = Mathf.Clamp(h / 2 - v.y, 30, h - 90);
                    var ring = Ui.Panel("Ring", c, p.Group == "Homes" ? Hud.Mint : Hud.Gold, true); ring.type = Image.Type.Simple; ring.raycastTarget = false; At(ring.rectTransform, px - 23, py - 23, 46, 46); RoundPhoto(ring.transform, p, 38, 4);
                }
                Flag(c, land, 18, h - 60, 57); Words(c, LandName(land), 90, h - 64, w - 200, 46, 34, Color.white);
                var tag = Box(c, w - 156, h - 64, 140, 46, here ? Hud.Mint : new Color(0.06f, 0.08f, 0.14f, 0.88f)); Words(tag.transform, here ? "You're here" : mine.Count + " yours", 8, 0, 124, 46, 20, here ? Hud.Ink : Color.white, TextAnchor.MiddleCenter);
            }
            float half = (PhoneH - 76) / 2; Island("", 24, 24, 500, half); Island("west", 24, 52 + half, 500, half); WestRoadLink(sea.transform, trip == "west", 274 - 17, 24 + half - 6);
        }

        /// Europe as it lies: every city with a station or an airport in its true place, the railways between them, and
        /// what's yours. Tap a city to open its map.
        void RailMap(Transform on, float x, float y, float w, float h, string trip)
        {
            var c = PhotoCard(on, x, y, w, h, null, null, Shapes.Hex("#101A2E"), Save.abroad != "" && Save.abroad != "west", null); var home = EuroNet.On(Save.abroad); bool europe = home == null || EuroNet.InEurope(home) || EuroNet.From(home.City).Count == 0; var near = EuroNet.Places.FindAll(p => EuroNet.InEurope(p) == europe && EuroNet.From(p.City).Count > 0); Words(c, europe ? "Europe" : Nations.In(Save.abroad).Name, 24, 14, 300, 50, 32, Color.white);
            Vector2 lo = Vector2.one * 1e6f, hi = -lo; foreach (var p in near) { lo = Vector2.Min(lo, p.Map); hi = Vector2.Max(hi, p.Map); }
            float per = PocketPet.Num.Max(0.3f, (hi.x - lo.x) / (w - 260), (hi.y - lo.y) / (h - 150)); var middle = (lo + hi) / 2; var at = new Vector2(w / 2 - 40, -h / 2 - 14); var bits = new List<MapArt.Bit>(); Vector2 Spot(Vector2 km) => at + (km - middle) / per;
            // The way there by rail, if you're on a trip.
            var way = trip != null ? EuroNet.Way(Save.abroad, trip, out _) : null; if (way != null) way.Insert(0, Save.abroad);
            foreach (var hop in EuroNet.Runs)
            {
                var from = EuroNet.Of(hop.A); var to = EuroNet.Of(hop.B); if (EuroNet.InEurope(from) != europe) continue; bool mine = false; if (way != null) for (int i = 0; i + 1 < way.Count; i++) mine |= way[i] == from.Land && way[i + 1] == to.Land || way[i] == to.Land && way[i + 1] == from.Land;
                Vector2 a = from.Map, b = to.Map, side = new Vector2(b.y - a.y, a.x - b.x) * 0.07f; Vector2 On(float t) => Vector2.Lerp(a, b, t) + side * (4 * t * (1 - t));
                foreach (var (half, tint) in mine ? new[] { (8f, new Color(0.3f, 0.95f, 0.65f, 0.22f)), (3f, new Color(0.6f, 1, 0.8f, 1)) } : new[] { (5f, new Color(0.35f, 0.75f, 1, 0.14f)), (1.8f, new Color(0.6f, 0.85f, 1, 0.85f)) }) for (int i = 0; i < 12; i++) bits.Add(new MapArt.Bit { A = On(i / 12f), B = On((i + 1.05f) / 12f), Half = half * per, C = tint });
            }
            var art = new GameObject("Lines", typeof(RectTransform)).AddComponent<MapArt>(); art.transform.SetParent(c, false); art.raycastTarget = false; Ui.Place(art.rectTransform, new Vector2(0, 1), Center, at, new Vector2(w, h)); art.Show(bits, 0, bits.Count, middle, 1 / per);
            // Names go where there's room: the big cities first, small towns only as dots when it's crowded.
            var named = new List<Rect>(); var places = new List<EuroNet.Place>(near); places.Sort((a, b) => Weight(b).CompareTo(Weight(a)));
            int Weight(EuroNet.Place p) => (p.Land == Save.abroad ? 8 : 0) + (p.Land == trip ? 8 : 0) + (Nations.In(p.Land)?.Main == p.Land ? 4 : 0) + (Nations.PortOf(p.Land) != null ? 2 : 0);
            foreach (var p in places) named.Add(new Rect(Spot(p.Map) - Vector2.one * 9, Vector2.one * 18));
            foreach (var p in places)
            {
                var q = Spot(p.Map); string land = p.Land; bool here = land == Save.abroad; int own = EveryPlace.FindAll(o => o.Land == land && Owns(o)).Count; float r = here ? 30 : Nations.PortOf(land) != null ? 24 : 17;
                var dot = Ui.Panel("Station", c, here ? Hud.Mint : own > 0 ? Hud.Gold : Color.white, true); dot.type = Image.Type.Simple; dot.raycastTarget = false; Ui.Place(dot.rectTransform, new Vector2(0, 1), Center, q, Vector2.one * r);
                float wide = p.City.Length * 12.5f + 8; foreach (int e in new[] { 1, -1, 2, -2 })
                {
                    // To the right, to the left, above, below: wherever it covers no other city.
                    bool level = e is 1 or -1; var box = level ? new Rect(e > 0 ? q.x + 16 : q.x - 16 - wide, q.y - 13, wide, 26) : new Rect(q.x - wide / 2, e > 0 ? q.y + 12 : q.y - 38, wide, 26); if (box.xMin < 4 || box.xMax > w - 4 || named.Exists(n => n.Overlaps(box))) continue; named.Add(box);
                    var name = Ui.Label("City", c, p.City, 23, here ? Hud.Mint : Color.white, true, level ? e > 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight : TextAnchor.MiddleCenter); name.raycastTarget = false; Ui.Place(name.rectTransform, new Vector2(0, 1), new Vector2(level ? e > 0 ? 0 : 1 : 0.5f, 0.5f), level ? new Vector2(q.x + e * 18, q.y) : new Vector2(q.x, q.y + (e > 0 ? 25 : -25)), new Vector2(wide + 30, 30)); break;
                }
                var tap = Ui.Panel("Open " + p.City, c, new Color(1, 1, 1, 0.001f)); Ui.Place(tap.rectTransform, new Vector2(0, 1), Center, q, new Vector2(74, 56)); var go = tap.gameObject.AddComponent<Button>(); go.transition = Selectable.Transition.None; go.onClick.AddListener(() => OpenMap(land));
            }
        }
    }
}
