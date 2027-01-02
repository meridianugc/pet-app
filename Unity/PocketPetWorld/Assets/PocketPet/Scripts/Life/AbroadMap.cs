using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Draws a map as one flat picture of colored strips, sharp at any zoom. The big map shows
    /// all of them; the minimap keeps only what's near the car and redraws as you move.
    [RequireComponent(typeof(CanvasRenderer))]
    public class MapArt : MaskableGraphic
    {
        /// Round: how far in from the ends the corners are cut round, in metres (0 = square).
        public struct Bit { public Vector2 A, B; public float Half, Round; public Color32 C; }

        const int Turns = 6;
        List<Bit> bits; int from, to;
        Vector2 center; float scale, reach = float.MaxValue; Vector2 near;

        /// The strips from..to of a list, drawn with world point `middle` at our centre and `perMeter` points to a metre.
        public void Show(List<Bit> list, int from, int to, Vector2 middle, float perMeter)
        {
            bits = list; this.from = from; this.to = to; center = middle; scale = perMeter; SetVerticesDirty();
        }

        /// Draw only what comes within r metres of a point.
        public void Near(Vector2 at, float r) { near = at; reach = r; SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (bits == null) return;
            int n = 0;
            for (int i = from; i < to && i < bits.Count && n < 64000; i++)
            {
                var b = bits[i];
                if (reach < 1e6f && (Mathf.Max(b.A.x, b.B.x) + b.Half < near.x - reach || Mathf.Min(b.A.x, b.B.x) - b.Half > near.x + reach || Mathf.Max(b.A.y, b.B.y) + b.Half < near.y - reach || Mathf.Min(b.A.y, b.B.y) - b.Half > near.y + reach)) continue;
                var d = b.B - b.A; var side = d.sqrMagnitude > 1e-6f ? new Vector2(d.y, -d.x).normalized * b.Half : new Vector2(b.Half, 0);
                void V(Vector2 p) => vh.AddVert((p - center) * scale, b.C, Vector2.zero);
                if (b.Round > 0 && d.sqrMagnitude > 1e-6f)
                {
                    // A block with round corners: a fan around its middle.
                    float r = PocketPet.Num.Min(b.Round, b.Half, d.magnitude / 2); Vector2 along = d.normalized, up = side.normalized, mid = (b.A + b.B) / 2; float far = d.magnitude / 2 - r, high = b.Half - r;
                    V(mid); int around = 4 * (Turns + 1);
                    for (int q = 0; q < 4; q++)
                        for (int k = 0; k <= Turns; k++)
                        {
                            float a = (q + k / (float)Turns) * Mathf.PI / 2; int sx = q == 0 || q == 3 ? 1 : -1, sy = q < 2 ? 1 : -1;
                            V(mid + along * (sx * far + Mathf.Cos(a) * r) + up * (sy * high + Mathf.Sin(a) * r));
                        }
                    for (int k = 0; k < around; k++) vh.AddTriangle(n, n + 1 + k, n + 1 + (k + 1) % around);
                    n += around + 1; continue;
                }
                V(b.A - side); V(b.B - side); V(b.B + side); V(b.A + side);
                vh.AddTriangle(n, n + 1, n + 2); vh.AddTriangle(n, n + 2, n + 3); n += 4;
            }
        }

        // ---------- What a country looks like from above ----------

        static Abroad.Land drawn; static int drawnWays;
        static readonly List<Bit> country = new List<Bit>();

        /// The strips of a country's map, bottom first: water, land, parks and squares, buildings, roads.
        public static List<Bit> Of(Abroad.Land l)
        {
            if (drawn == l && drawnWays == l.Ways.Count && country.Count > 0) return country;
            country.Clear(); drawn = l; drawnWays = l.Ways.Count;
            bool snow = l.Id == "norrland" || l.Id == "chamonix" || l.Id == "zermatt";
            Color32 H(string hex) => Shapes.Hex(hex);
            void Area(Rect r, Color32 c) => country.Add(new Bit { A = new Vector2(r.xMin, r.center.y), B = new Vector2(r.xMax, r.center.y), Half = r.height / 2, C = c });
            bool west = l.Id == "west"; Color32 land = H(snow ? "#E6EDF2" : Nations.Id(l.Id) == "italy" ? "#B9CE8E" : west ? "#C9CFA8" : "#9DC58A"), sea = H(snow ? "#A9CBE0" : west ? "#6FA8BC" : "#7DB9DC");
            Area(l.Area, land);
            foreach (var r in l.Water) Area(r, sea);
            foreach (var r in l.Dry) Area(r, land);
            foreach (var r in l.Canals) Area(r, sea);
            // In the order they were laid within a layer (List.Sort shuffles equal ones, and the sea ended up under the grass).
            foreach (var s in System.Linq.Enumerable.OrderBy(l.Map, m => m.layer)) Area(s.area, s.color);
            foreach (var r in l.Parking) Area(r, H("#CBD0D8"));
            // Buildings: the walls you can't walk through, big enough to be a house.
            Color32 house = H(snow ? "#C9B7A6" : "#D9C7AE"), hall = H("#C3AE92");
            foreach (var r in l.Solids)
                if (r.width >= 4.5f && r.height >= 4.5f && r.width < 330 && r.height < 170) Area(r, r.width * r.height > 2200 ? hall : house);
            if (l.RunwayA != l.RunwayB)
            {
                Vector2 a = new Vector2(l.RunwayA.x, l.RunwayA.z), b = new Vector2(l.RunwayB.x, l.RunwayB.z);
                country.Add(new Bit { A = a, B = b, Half = 22, C = H("#6E7684") }); country.Add(new Bit { A = a, B = b, Half = 1.2f, C = H("#FFFFFF") });
            }
            // Roads: a soft edge under all of them first, then the fill, the main ones last and wider.
            foreach (int pass in new[] { 0, 1, 2 })
                foreach (var w in l.Ways)
                {
                    if (pass == 1 && w.Main || pass == 2 && !w.Main) continue;
                    float half = Mathf.Max(w.Width / 2, w.Main ? 5.5f : 3) + (pass == 0 ? 1.4f : 0);
                    Color32 c = pass == 0 ? H("#9AA4B4") : w.Main ? H("#FBE3A4") : w.Kind == Town.WayGravel ? H("#EFE3CC") : H("#FFFFFF");
                    for (int i = 0; i + 1 < w.P.Count; )
                    {
                        // One strip for as long as the road runs straight.
                        int j = i + 1; var d = (w.P[j] - w.P[i]).normalized;
                        while (j + 1 < w.P.Count && Vector2.Dot((w.P[j + 1] - w.P[j]).normalized, d) > 0.9999f) j++;
                        country.Add(new Bit { A = w.P[i] - d * half * 0.3f, B = w.P[j] + d * half * 0.3f, Half = half, C = c });
                        i = j;
                    }
                }
            if (l.Line != null) Railway(l.Line, country, H("#4A5160"), H("#FFFFFF"));
            return country;
        }

        /// A railway the way maps draw them: a dark line with white dashes, and its two stations.
        static void Railway(EuroRail line, List<Bit> on, Color32 dark, Color32 light)
        {
            Vector2 F(float s) { var p = line.Mid(s, out _); return new Vector2(p.x, p.z); }
            const float dash = 24; int n = Mathf.CeilToInt(line.Length / dash);
            for (int i = 0; i < n; i++) on.Add(new Bit { A = F(i * dash - 1), B = F(Mathf.Min(line.Length, (i + 1) * dash + 1)), Half = 4.2f, C = dark });
            for (int i = 0; i < n; i += 2) on.Add(new Bit { A = F(i * dash), B = F(Mathf.Min(line.Length, (i + 1) * dash)), Half = 2.2f, C = light });
            for (int i = 0; i < line.Count; i++) { var s = line.Stops[i]; var a = F(s.Middle - 40); var b = F(s.Middle + 40); on.Add(new Bit { A = a, B = b, Half = 15, C = dark }); on.Add(new Bit { A = a, B = b, Half = 11, C = light }); }
        }

        /// Lays the whole country out under `parent`, in as many pictures as one mesh each can hold.
        public static List<MapArt> Lay(Abroad.Land l, Transform parent, Vector2 middle, float perMeter)
        {
            var made = new List<MapArt>(); var all = Of(l);
            for (int i = 0; i < all.Count; i += 15000)
            {
                var go = new GameObject("Country " + i, typeof(RectTransform)); go.transform.SetParent(parent, false);
                var art = go.AddComponent<MapArt>(); art.raycastTarget = false;
                Ui.Place(art.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, l.Area.size * perMeter);
                art.Show(all, i, Mathf.Min(i + 15000, all.Count), middle, perMeter); made.Add(art);
            }
            return made;
        }
    }

    /// The places of a country on the map, on the minimap and in the taxi.
    public partial class Life
    {
        /// A place abroad: where it is, where you stand at it, what it's called and whether it's yours.
        class AwayPlace { public string Name, Cat, Pic; public Vector3 At, Go; public float Face; public bool Mine; public Color Color; }

        static readonly Dictionary<string, string> AwayPics = new Dictionary<string, string>
        {
            { "Rome International", "airplane" }, { "The Arena", "stadium" }, { "Foro Aurelio", "classical-building" }, { "La Rotonda", "classical-building" }, { "Piazza Lunga", "amphora" }, { "Fontana dei Sogni", "coin" },
            { "The Scalinata", "rose" }, { "San Aurelio", "classical-building" }, { "Villa Borghi", "national-park" }, { "Roma Termini", "locomotive" }, { "Venezia Santa Lucia", "locomotive" }, { "Positina", "umbrella-with-rain-drops" }, { "Costa Limone beach", "beach-with-umbrella" },
            { "Montecielo", "house" }, { "Val d'Oro vineyards", "grapes" }, { "Piazza del Leone", "crown" }, { "Venice: the Arch Bridge", "canoe" }, { "Lemon terraces", "lemon" }, { "Arena tours", "camera" }, { "Vineyard harvest", "grapes" },
            { "Trattoria da Nonna Rosa", "spaghetti" }, { "Gelateria del Ponte", "ice-cream" }, { "Moda Aurelia", "dress" }, { "Hotel Fontana", "hotel" }, { "Cantina Val d'Oro", "wine-glass" }, { "Bar Centrale", "hot-beverage" }, { "Pizza al Taglio", "pizza" },
            { "Spritz & Co.", "cocktail-glass" }, { "Gelato by the steps", "ice-cream" }, { "Caffè del Leone", "hot-beverage" }, { "Limoncello", "lemon" }, { "Gondola dock", "canoe" }, { "Taxi", "taxi" }, { "Car rental", "automobile" }, { "Your rental car", "automobile" },
            { "Stockholm Airport", "airplane" }, { "Stortorget, Gamla Öya", "house" }, { "Slottet", "crown" }, { "Stadshuset", "classical-building" }, { "Nordiska Varuhuset", "shopping-bags" }, { "Stockholm Centralen", "locomotive" }, { "Kungsparken", "national-park" }, { "Torget", "tulip" }, { "Djurö: Gamlegård", "barn" },
            { "Tivoli Lyckan", "roller-coaster" }, { "Utsikten, Söder", "camera" }, { "Södra Arenan", "ice-hockey" }, { "Sjöskogen lake sauna", "hot-springs" }, { "Archipelago ferry", "ferry" }, { "Forestry yard", "evergreen-tree" }, { "Lake sauna", "hot-springs" },
            { "Kaffestugan", "hot-beverage" }, { "Konditori Ljung", "shortcake" }, { "Korvkiosken", "hot-dog" }, { "Glass", "ice-cream" }, { "Räkmackan", "shrimp" }, { "Kiruna station", "locomotive" }, { "Kiruna church", "bell" }, { "Ishotellet", "ice" },
            { "The frozen lake", "ice-skate" }, { "Husky kennel", "dog-face" }, { "Reindeer meadow", "deer" }, { "Kaffe & Bulle", "croissant" },
        };

        static readonly string[] ItalyCounters = { "Bar Centrale", "Pizza al Taglio", "Spritz & Co.", "Gelato by the steps", "Caffè del Leone", "Limoncello" };
        static readonly string[] SwedenCounters = { "Kaffestugan", "Konditori Ljung", "Korvkiosken", "Glass", "Räkmackan", "Lanthandeln Ekby" };

        /// Everything worth finding in a country: sights, stations, shops, work, and first of all what you own.
        List<AwayPlace> AwayPlaces(Abroad.Land l)
        {
            var list = new List<AwayPlace>();
            void Add(string name, string cat, Vector3 at, Vector3 go, float face, bool mine = false, string pic = null)
            {
                if (list.Exists(p => p.Name == name)) return;
                var c = mine ? "#3DDC97" : cat == "Home" ? "#E8B04A" : cat == "Shops" ? "#4FA3FF" : cat == "Work" ? "#8E7BE8" : cat == "Now" ? "#FFFFFF" : "#F08A4B";
                list.Add(new AwayPlace { Name = name, Cat = cat, At = at, Go = go, Face = face, Mine = mine, Pic = pic, Color = Shapes.Hex(c) });
            }
            void Spot(string name, string cat, Aurelia.DoorSpot d, bool mine = false, string pic = null) { if (d.Ok) Add(name, cat, d.Door, d.Stand, d.Face, mine, pic); }
            if (l.Id == "west") { foreach (var h in Homes) if (h.Kind == "west" && (h.K > 0 || OwnsHome(h) > 0) && HomeDoor(h, out var door, out float into)) Add(h.Name, "Home", door, door, into, OwnsHome(h) > 0, OwnsHome(h) > 0 ? "house-with-garden" : "house"); foreach (var w in WestEstate.Fronts) { bool ours = E.Get(w.Id) != null; Add(Ceo.Def(w.Id).Name, ours ? "Home" : "Shops", w.Door, w.Stand, w.Face, ours); } foreach (var (name, at, yaw) in l.Spots) Add(name, "Fun", at, at, yaw); return list; }
            var city = EuroCity.Of(l.Id); bool italy = l.Id == "italy", sweden = l.Id == "sweden", italian = Nation(l.Id) == "italy";
            var doors = DoorsOf(l.Id);
            // Homes and businesses: yours first.
            foreach (var id in italy ? ItalyBiz : sweden ? SwedenBiz : new string[0])
            {
                var site = Town.Site(id); var def = Ceo.Def(id);
                if (site == null || def == null || !doors.TryGetValue(id, out var d) || !d.Ok) continue;
                bool mine = E.Get(id) != null; Add(def.Name, mine ? "Home" : "Shops", d.Door, d.Stand, d.Face, mine);
            }
            var names = italian ? Aurelia.HomeNames : Norrhamn.HomeNames; var owned = italian ? Save.italyHomes : Save.swedenHomes;
            for (int i = 0; i < names.Length; i++)
                if (doors.TryGetValue("home" + i, out var d)) { bool mine = owned != null && i < owned.Length && owned[i] > 0; Spot(names[i], "Home", d, mine, mine ? "house-with-garden" : "house"); }
            foreach (var e in EuroBiz.All) if (e.Land == l.Id && doors.TryGetValue(e.Key, out var shop)) Spot(e.Name, FarHome(e.Key) > 0 ? "Home" : "Shops", shop, FarHome(e.Key) > 0);
            foreach (var e in EuroHome.All) if (e.Land == l.Id && doors.TryGetValue(e.Key, out var far)) { bool mine = FarHome(e.Key) > 0; Spot(e.Name, "Home", far, mine, mine ? "house-with-garden" : "house"); }
            foreach (var (name, at, yaw) in l.Spots) Add(name, "Fun", at, at, yaw);
            var counters = italy ? Aurelia.Counters : sweden ? Norrhamn.Counters : null; var titles = italy ? ItalyCounters : SwedenCounters;
            if (counters != null) for (int i = 0; i < counters.Count && i < titles.Length; i++) Spot(titles[i], "Shops", counters[i].at);
            if (city != null) foreach (var (_, d, name) in city.Counters) Spot(name, "Shops", d);
            if (city == null && !italy && !sweden && doors.TryGetValue("cafe", out var cafe)) Spot("Kaffe & Bulle", "Shops", cafe);
            if (italy) foreach (var (id, name) in new[] { ("harvest", "Vineyard harvest"), ("lemons", "Lemon terraces"), ("guide", "Arena tours") }) if (Aurelia.Jobs.TryGetValue(id, out var j)) Spot(name, "Work", j);
            if (sweden) foreach (var (id, name) in new[] { ("ferry", "Archipelago ferry"), ("forest", "Forestry yard") }) if (Norrhamn.Jobs.TryGetValue(id, out var j)) Spot(name, "Work", j);
            if (italy && Aurelia.GondolaDock != Vector3.zero) Add("Gondola dock", "Fun", Aurelia.GondolaDock, Aurelia.GondolaDock, 180);
            if (Town.TraderSpot(l, out var cart, out float cartYaw)) Add("Trader with a handcart", "Shops", cart, cart + Quaternion.Euler(0, cartYaw, 0) * Vector3.forward * 1.9f, cartYaw + 180, false, "balance-scale");
            if (l.Id != "norrland") Add("Car rental", "Now", l.Rental, l.Rental + new Vector3(0, 0, 1.4f), 180);
            Add("Taxi", "Now", l.Taxi, l.Taxi + new Vector3(0, 0, -2.2f), 0);
            return list;
        }

        /// The country's places as pins for the big map.
        List<MapPlace> AwayMapPlaces(Abroad.Land l, out List<(string name, Vector2 at)> districts)
        {
            districts = new List<(string, Vector2)>();
            foreach (var (r, name) in l.Districts) if (r.width < l.Area.width * 0.9f && name != l.Airport) districts.Add((name, r.center));
            var list = new List<MapPlace>();
            foreach (var p in AwayPlaces(l))
                list.Add(new MapPlace { At = Flat2(p.At), Go = p.Go, Color = p.Color, Name = p.Name, Cat = p.Cat, Pic0 = p.Pic, Mine = p.Mine, Prio = p.Mine ? 0 : p.Cat == "Fun" ? 2 : p.Cat == "Now" ? 5 : 4 });
            if (!InCar && MyCar != null && renting) { var c = MyCar.transform.position; list.Add(new MapPlace { At = Flat2(c), Go = MyCar.DriverDoor, Color = Color.white, Name = "Your rental car", Cat = "Now", Prio = 0 }); }
            else if (!InCar && MyCar != null && l.Area.Contains(Flat2(MyCar.transform.position))) list.Add(new MapPlace { At = Flat2(MyCar.transform.position), Go = MyCar.DriverDoor, Color = Color.white, Name = "Your " + MyCar.Spec.Name, Cat = "Now", Prio = 0 });
            return list;
        }

        /// Street names along the country's roads, for the big map.
        System.Collections.IEnumerator AwayRoadLabels(Abroad.Land l, RectTransform names)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            foreach (var w in l.Ways)
            {
                if (string.IsNullOrEmpty(w.Name)) continue;
                int n = Mathf.Max(1, Mathf.RoundToInt(w.Len / (w.Main ? 520 : 420)));
                for (int i = 0; i < n; i++)
                {
                    var at = w.At(w.Len * (i + 0.5f) / n, out var d); float tilt = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    if (tilt > 90) tilt -= 180; else if (tilt < -89) tilt += 180;
                    if (clock.ElapsedMilliseconds >= 3) { yield return null; if (names == null) yield break; clock.Restart(); }
                    var t = Ui.Label("Road", names, w.Name, 14, w.Main ? Shapes.Hex("#5A4300") : Shapes.Hex("#4A5263"), true);
                    t.horizontalOverflow = HorizontalWrapMode.Overflow; float tw = t.preferredWidth + 14;
                    var bg = Ui.Panel("Tag", names, w.Main ? Shapes.Hex("#FBE3A4") : new Color(1, 1, 1, 0.92f), false, 3f); bg.raycastTarget = false;
                    Ui.Place(bg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(tw, 22));
                    t.transform.SetParent(bg.transform, false); Ui.Stretch(t.rectTransform); bg.rectTransform.localRotation = Quaternion.Euler(0, 0, tilt);
                    bg.gameObject.SetActive(false);
                    mapRoads.Add((t, bg.rectTransform, at, Mathf.Abs(tilt) > 45, w.Main, new Vector2(tw, 22)));
                }
            }
            if (mapPad != null) MapRefresh();
        }

        /// The taxi: a dial of pictures. What you own comes first, then the sights by how near they are.
        void TaxiMenu(Abroad.Land land) => TaxiMenu(land, 0);

        void TaxiMenu(Abroad.Land land, int page)
        {
            var me = You.transform.position; const int per = 9;
            var all = AwayPlaces(land).FindAll(p => (p.Mine || p.Cat != "Now" && p.Cat != "Work") && Vector3.Distance(me, p.Go) > 150);
            // Homes you could buy aren't somewhere a tourist asks for.
            all.RemoveAll(p => p.Cat == "Home" && !p.Mine);
            all.Sort((a, b) => a.Mine != b.Mine ? (a.Mine ? -1 : 1) : a.Cat != b.Cat ? (a.Cat == "Fun" ? -1 : 1) : (a.Go - me).sqrMagnitude.CompareTo((b.Go - me).sqrMagnitude));
            var list = new List<RadialDial.Item>(); int pages = Mathf.Max(1, Mathf.CeilToInt(all.Count / (float)per));
            foreach (var p in all.GetRange(page * per, Mathf.Min(per, all.Count - page * per)))
            {
                float km = Vector3.Distance(me, p.Go) / 1000; int fare = 12 + Mathf.RoundToInt(km * 6);
                list.Add(new RadialDial.Item
                {
                    Label = p.Name, Sub = (p.Mine ? "Yours · " : "") + km.ToString("0.0") + " km", Tag = "$" + fare, Enabled = CanBuy(Save, fare), Tint = p.Mine ? Hud.Mint : (Color?)null, Icon = AwayPic(p.Name, p.Pic, p.Cat),
                    Pick = () => TaxiTo(land, p, fare),
                });
            }
            if (pages > 1) list.Add(new RadialDial.Item { Label = "More places", Sub = (page + 1) + " of " + pages, Enabled = true, Icon = "right-arrow", Pick = () => TaxiMenu(land, (page + 1) % pages) });
            Hud.OpenDial("Where to?", list, new RadialDial.Options { Confirm = true, Icon = "taxi" });
        }

        static string AwayPic(string name, string pic, string cat) => pic ?? (AwayPics.TryGetValue(name, out var n) ? n : ActIcons.Name(name) ?? CatPic(cat));

        void TaxiTo(Abroad.Land land, AwayPlace p, int fare)
        {
            Spend(fare, "Taxi");
            You.ResetAll();
            You.Place(p.Go, p.Face);
            Abroad.Stream(p.Go, true);
            Rig.Yaw = p.Face; Rig.Focus = p.Go; Rig.FollowTarget = You.transform; Rig.Snap();
            Toast("The taxi dropped you at " + p.Name + ". " + land.Thanks);
        }
    }
}
