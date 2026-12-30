using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The town map: open it from the Map button (on foot) or by tapping the minimap
    /// (driving). Pinch or use + / − to zoom, drag to pan, double-tap to zoom in. Tap a place
    /// (or anywhere) to see it, then "Set waypoint". Filter by Home, Work, Shops, Fun, Hustle,
    /// Towers and Now (your car, buyers, turf hits). Your road route shows on the map, a blue
    /// beam marks the spot in the world, an arrow points the way and it clears when you arrive.
    public partial class Life
    {
        Vector3? waypoint;
        string waypointName;
        float wayReach = 3.5f, wayReachCar = 9f;
        GameObject wayBeam;
        RectTransform navPill, navArrow;
        Text navText;
        Vector3 lastOutside;
        bool waySetInside;

        void SetUpMap()
        {
            Dash.MapPressed += () => { if (!Hud.Covered && !OnContract) OpenMap(); };

            // A tall see-through beam with a bobbing pin, so the spot shows from far away.
            wayBeam = new GameObject("Waypoint beam");
            wayBeam.transform.SetParent(transform, false);
            var glow = Shapes.Glow(DriveHud.WayColor);
            var beam = Shapes.Cylinder(wayBeam.transform, new Vector3(0, 6, 0), new Vector3(0.5f, 6, 0.5f), glow, "Beam");
            var r = beam.GetComponent<Renderer>();
            var m = new Material(r.sharedMaterial);
            var c = DriveHud.WayColor; c.a = 0.35f;
            m.color = c;
            if (m.HasProperty("_Surface")) { m.SetFloat("_Surface", 1); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); }
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Shapes.Cylinder(wayBeam.transform, new Vector3(0, 0.03f, 0), new Vector3(2.2f, 0.02f, 2.2f), glow, "Ring").GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var pin = Shapes.Ball(wayBeam.transform, new Vector3(0, 3, 0), 0.9f, glow, "Pin");
            pin.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            wayBeam.SetActive(false);

            // The guide pill at the top: an arrow that points the way and the distance left.
            var pill = Hud.Card("Nav", Hud.Root, Hud.Glass);
            navPill = pill.rectTransform;
            Ui.Place(navPill, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(560, 62));
            var disc = Ui.Panel("Disc", pill.transform, DriveHud.WayColor, true);
            disc.type = Image.Type.Simple; disc.raycastTarget = false;
            Ui.Place(disc.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(46, 46));
            var arrow = new GameObject("Arrow", typeof(RectTransform)).AddComponent<Image>();
            arrow.transform.SetParent(disc.transform, false);
            arrow.sprite = Icons.Get("play1"); arrow.raycastTarget = false;
            Ui.Place(arrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
            navArrow = arrow.rectTransform;
            navText = Ui.Label("Text", pill.transform, "", 24, Color.white, true, TextAnchor.MiddleLeft);
            Ui.Stretch(navText.rectTransform, 68, 56, 4, 4);
            Hud.Fit(navText, 14);
            var x = Hud.Pill(pill.transform, "×", new Color(1, 1, 1, 0.12f), Color.white, 26, () => { Save.trip = ""; ClearWaypoint(false); });
            x.GetComponent<Shadow>().enabled = false;
            Ui.Place((RectTransform)x.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(44, 44));
            navPill.gameObject.SetActive(false);
        }

        /// In a building, a tower floor, a stairwell or the vault: the street map doesn't apply.
        bool OffMap { get { if (Inside) return true; var p = MePos; if (LandHere != null) return false; return p.y < -20 || !Town.World.Contains(new Vector2(p.x, p.z)); } }

        /// The country you're out and about in, or null at home (and inside, up in the air or on a train).
        Abroad.Land LandHere { get { var l = Abroad.Here; return l != null && l.Built && !Inside && l.Area.Contains(Flat2(MePos)) ? l : null; } }

        Vector3 MePos => InCar && MyCar != null ? MyCar.transform.position : YouAt;
        /// Where you stand, with your feet on the ground there: abroad your place on the map is kept flat and only your body is lifted.
        Vector3 YouAt { get { var p = You.transform.position; if (p.z < -5000 && p.y < 0.05f && p.y > -0.05f && !Inside && Basement.Here == null) p.y = Abroad.Feet; return p; } }

        Action wayArrive; bool wayQuiet;      // the story's own waypoints come and go without a word

        public void SetWaypoint(Vector3 at, string name, Action arrive = null)
        {
            wayArrive = arrive;
            at.y = 0;
            waypoint = at;
            waypointName = name;
            waySetInside = OffMap;
            // How close counts as "there": a spot inside a building or off the road is reached at its edge.
            wayReach = 3.5f;
            var p2 = new Vector2(at.x, at.z);
            foreach (var s in LandHere != null ? LandHere.Solids : Town.Solids) if (s.Contains(p2)) wayReach = Mathf.Max(wayReach, EdgeDist(s, p2) + 3f);
            foreach (var (foot, _) in Town.Roofs) if (foot.Contains(p2)) wayReach = Mathf.Max(wayReach, EdgeDist(foot, p2) + 3f);
            wayReach = Mathf.Min(wayReach, 30f);
            wayReachCar = 9f + Mathf.Min(OffRoad(at), 30f);
            wayBeam.transform.position = new Vector3(at.x, Town.GroundY(at.x, at.z, 0), at.z);
            wayBeam.SetActive(true);
            Dash.SetWaypoint(at);
            navPill.gameObject.SetActive(true);
            navPill.localScale = Vector3.one * 1.12f;
            navAngle = float.NaN;
            Sfx("ui_select_003", 0.5f);
            routeClock = 0; routeRaw.Clear();
            if (wayQuiet) { wayQuiet = false; return; }
            Toast("Waypoint set: " + name + (InCar ? ". Follow the blue line." : ". Follow the blue arrow."));
        }

        static float EdgeDist(Rect r, Vector2 p) => Mathf.Min(Mathf.Min(p.x - r.xMin, r.xMax - p.x), Mathf.Min(p.y - r.yMin, r.yMax - p.y));

        void ClearWaypoint(bool arrived, bool quiet = false)
        {
            if (waypoint == null) return;
            if (wayQuiet) { wayQuiet = false; quiet = true; }
            if (arrived && !quiet) { Toast("You made it to " + waypointName + "!"); Sfx("jingle_skill", 0.5f); Burst(wayBeam.transform.position + Vector3.up * 1.5f, DriveHud.WayColor); }
            var then = arrived && !quiet ? wayArrive : null;
            wayArrive = null;
            waypoint = null;
            wayBeam.SetActive(false);
            Dash.SetWaypoint(null);
            navPill.gameObject.SetActive(false);
            routeRaw.Clear();
            then?.Invoke();
        }

        float navAngle = float.NaN;

        void MapTick()
        {
            ExitSignTick();
            bool away = OffMap;
            RouteTick(waypoint != null && InCar && !away);
            if (!away) lastOutside = MePos;
            if (waypoint == null) return;
            if (away)
            {
                navPill.gameObject.SetActive(false);
                // Walked in to the place yourself: that counts (unless the waypoint was set from in here).
                var d0 = waypoint.Value - lastOutside; d0.y = 0;
                if (!waySetInside && d0.magnitude < wayReach + 12f) ClearWaypoint(true, true);
                return;
            }
            waySetInside = false;
            var me = MePos;
            navPill.gameObject.SetActive(true);
            var d = waypoint.Value - me; d.y = 0;
            float dist = d.magnitude;
            if (dist < (InCar ? wayReachCar : wayReach)) { ClearWaypoint(true); return; }
            // Point the arrow the way to go, relative to where the camera looks. Eased, so it never snaps around.
            var fwd = Rig.Cam.transform.forward; fwd.y = 0;
            float ang = Vector3.SignedAngle(fwd.sqrMagnitude > 0.001f ? fwd : Vector3.forward, d, Vector3.up);
            navAngle = float.IsNaN(navAngle) ? ang : Mathf.LerpAngle(navAngle, ang, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 12));
            navArrow.localRotation = Quaternion.Euler(0, 0, 90 - navAngle);
            navArrow.gameObject.SetActive(!InCar);   // driving: the blue line on the road shows the way
            // Driving shows the distance left on the road route.
            float left = InCar && routeRaw.Count > 1 ? PathLength(routeRaw) + (routeRaw[0] - Flat(me)).magnitude : dist;
            string far = left >= 1000 ? (left / 1000f).ToString("0.0") + " km" : left >= 100 ? (Mathf.Round(left / 10) * 10).ToString("0") + " m" : Mathf.RoundToInt(left) + " m";
            navText.text = waypointName + "  ·  " + far;
            navPill.localScale = Vector3.Lerp(navPill.localScale, Vector3.one, Time.unscaledDeltaTime * 6);
            wayBeam.transform.GetChild(2).localPosition = new Vector3(0, 3 + Mathf.Sin(Time.time * 2.5f) * 0.35f, 0);
            float s = Mathf.Lerp(1f, 2.4f, Mathf.InverseLerp(20, 150, dist));   // bigger from far away
            wayBeam.transform.localScale = new Vector3(s, 1, s);
        }

        // ---------- What's on the map ----------

        class MapPlace
        {
            public Vector2 At;
            public Vector3 Go;
            public Color Color;
            public string Name, Cat;
            public int Prio;
            public string Pic0;   // its picture, when the name alone doesn't tell
            public bool Mine;     // a home or business of yours
            public OwnPlace Own;   // something you can own (LifePlaces): its photo, price and page
            public bool Biz => Own != null && Own.Group != "Homes";
            public bool ForSale => Own != null && !Mine && Own.Price > 0;
            public RectTransform Dot, Label, Ring;
            public GameObject Pic;
            public Vector2 LabelSize;
        }

        static readonly string[] MapCats = { "All", "Mine", "Home", "Work", "Shops", "Fun", "Hustle", "Towers", "Now" };
        static readonly HashSet<string> Districts = new HashSet<string> { "Willow Heights", "Maple City", "Skyline Downtown", "The Flats" };
        static readonly HashSet<string> RoadPins = new HashSet<string> { "I-5", "Route 9", "Loop 1" };
        static readonly HashSet<string> WorkPlaces = new HashSet<string> { "Brightside Co.", "Hearth Kitchen", "Wrench & Co.", "Maple Clinic", "Maple Police", "Willow Pharmacy", "Army Recruiting", "Camp Ironwood", "College", "Police HQ", "City Hall" };
        static readonly HashSet<string> FunPlaces = new HashSet<string> { "Maple Park", "Pinline Lanes", "Club Nova", "Gilded Lounge", "Sandline Dunes", "Skyline Arena", "Redline Dragway", "Sidewinder Drift Park" };
        static readonly HashSet<string> HustlePlaces = new HashSet<string> { "Old shed", "Your turf", "Sniper nest", "Vipers", "The drop" };

        static string MapCat(string n)
        {
            if (n == "Home" || n == "Cedar Cottage" || (n.StartsWith("Your ") && n != "Your turf") || n == "Your car") return n == "Your car" ? "Now" : "Home";
            if (WorkPlaces.Contains(n)) return "Work";
            if (FunPlaces.Contains(n)) return "Fun";
            if (HustlePlaces.Contains(n)) return "Hustle";
            if (n.Contains("Tower") || n.Contains("Building") || n.Contains("Center") || n == "The Vantage") return "Towers";
            return "Shops";
        }

        static int CatPrio(string cat) => cat switch { "Now" => 0, "Home" => 1, "Work" => 2, "Fun" => 3, "Shops" => 4, "Towers" => 4, "Hustle" => 5, _ => 6 };

        List<MapPlace> MapPlaces(out List<(string name, Vector2 at)> districts)
        {
            var list = new List<MapPlace>();
            if (mapView != "") return ViewPlaces(out districts);
            districts = new List<(string, Vector2)>();
            var T = Town;
            foreach (var (at, color, label) in T.Pins)
            {
                if (Districts.Contains(label)) { districts.Add((label, at)); continue; }
                if (RoadPins.Contains(label) || label == "Service Row") continue;
                if (list.Exists(p => p.Name == label && (p.At - at).sqrMagnitude < 25)) continue;
                list.Add(new MapPlace { At = at, Go = new Vector3(at.x, 0, at.y), Color = color, Name = label });
            }
            // Walk-up spots for the big places, so the waypoint lands at the door, not inside the building.
            void Door(string name, Vector3 stand) { foreach (var p in list) if (p.Name == name) p.Go = stand; }
            Door("Halden Tower", T.HaldenStand); Door("Your tower", T.HaldenStand);
            Door("The Vantage", T.VantageStand); Door("Your apartments", T.VantageStand);
            Door("Club Nova", T.ClubStand);
            Door("Cedar Cottage", Town.CottageStand); Door("Your cottage", Town.CottageStand);
            if (T.HighRises != null) foreach (var h in T.HighRises) if (h != null) Door(h.Name, h.Stand);
            // Every Service Row shop on its own.
            foreach (var s in Shops)
            {
                var st = T.ShopStand(s.id);
                list.Add(new MapPlace { At = new Vector2(st.x, st.z), Go = st, Color = Shapes.Hex(s.color), Name = s.name });
            }
            // Live things: your parked car, a buyer waiting, a turf hit.
            if (!InCar && MyCar != null)
            {
                var c = MyCar.transform.position;
                list.Add(new MapPlace { At = new Vector2(c.x, c.z), Go = MyCar.DriverDoor, Color = Color.white, Name = "Your car" });
            }
            if (buyerThing != null)
            {
                var b = buyerThing.Stand;
                list.Add(new MapPlace { At = new Vector2(b.x, b.z), Go = b, Color = Hud.Gold, Name = "Buyer · " + buyerThing.Title, Cat = "Now" });
            }
            if (Save.turfHit >= 0)
            {
                var v = BlockAt(Save.turfHit);
                list.Add(new MapPlace { At = new Vector2(v.x, v.z), Go = v, Color = Hud.Coral, Name = "Vipers on your turf", Cat = "Now" });
            }
            if (StoryPin(out var sp, out var sn)) list.Add(new MapPlace { At = new Vector2(sp.x, sp.z), Go = sp, Color = Hud.Gold, Name = sn, Cat = "Now" });
            foreach (var p in list)
            {
                if (p.Cat == null) p.Cat = MapCat(p.Name);
                p.Prio = CatPrio(p.Cat);
            }
            AddOwnable(list);
            return list;
        }

        // ---------- The big map ----------

        MapPad mapPad;
        RectTransform mapOverlay, mapRouteLayer, mapYou, mapYouHalo, mapWayPin, mapDropPin, mapSelRing, mapScaleBar, mapList, mapCard;
        Text mapScaleText;
        Rect mapWorld;
        float mapBase;
        List<MapPlace> mapPlaces;
        readonly List<(Text t, RectTransform r, Vector2 world, bool vertical, bool highway, Vector2 size)> mapRoads = new List<(Text, RectTransform, Vector2, bool, bool, Vector2)>();
        readonly List<(Text t, Vector2 world)> mapDistricts = new List<(Text, Vector2)>();
        readonly List<RectTransform> mapRouteSegs = new List<RectTransform>();
        List<Vector3> mapRoute;
        string mapFilter = "All";
        MapPlace mapSel;
        Vector3? mapDrop;
        readonly List<Image> mapChips = new List<Image>();
        readonly List<Rect> labelBoxes = new List<Rect>();

        GameObject mapUp;
        bool MapUp => mapUp != null;

        /// The map opens anywhere, on any country: `view` is the country to look at (null = the one you're in),
        /// `pick` a home or business to open on, `filter` which kind of place to show.
        public void OpenMap(string view = null, string pick = null, string filter = null)
        {
            view = view ?? Save.abroad;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            void Took(string part) { if (clock.ElapsedMilliseconds >= 40) PerfLog.Did("map " + part + " " + clock.ElapsedMilliseconds + " ms"); clock.Restart(); }
            var file = LandMap.Of(view); var built = LandHere != null && LandHere.Id == view ? LandHere : null;
            if (view != "" && file == null && built == null) { Toast("There's no map of " + LandName(view) + " yet."); return; }
            mapView = view; if (filter != null) mapFilter = filter; else if (pick != null) mapFilter = "All";
            var card = Hud.OpenModal("", new Vector2(1740, 796), out var body);
            Hud.Back = null;
            mapUp = card.gameObject;
            Freeze(true);
            bool away = view != "";
            mapWorld = !away ? Town.World : built != null ? built.Area : file.area.R;
            mapSel = null; mapDrop = null;
            mapRoads.Clear(); mapDistricts.Clear(); mapRouteSegs.Clear(); mapChips.Clear();
            Took("window");
            mapPlaces = MapPlaces(out var districts); Took("places");
            MapHeader(card); Took("header");

            // The map viewport.
            float vw = 1180, vh = body.rect.height > 10 ? body.rect.height : 676;
            var frame = Ui.Panel("Map", body, Shapes.Hex(!away ? "#7FAF72" : "#8FB9D2"), false, 2f);
            Ui.Place(frame.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(vw, vh));
            frame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var pane = Ui.Rect("View", frame.transform);
            Ui.Place(pane, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(vw, vh));
            var hit = pane.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            mapBase = Mathf.Min(vw / mapWorld.width, vh / mapWorld.height);
            var content = Ui.Rect("Content", pane);
            Ui.Place(content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, mapWorld.size * mapBase);
            if (built != null && !(view == "west" && file != null)) MapArt.Lay(built, content, mapWorld.center, mapBase); else if (away) LayBits(file.Bits, content, mapWorld.center, mapBase, mapWorld.size * mapBase); else DrawMapBase(content);
            Took("ground");

            mapOverlay = Ui.Rect("Overlay", pane);
            Ui.Place(mapOverlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(vw, vh));
            BuildWestRegions(frame.transform);
            foreach (var (name, at) in districts)
            {
                var t = Ui.Label("District", mapOverlay, name.ToUpperInvariant(), 26, new Color(1, 1, 1, 0.85f), true);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                Ui.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 34));
                var sh = t.gameObject.AddComponent<Outline>(); sh.effectColor = new Color(0.05f, 0.08f, 0.12f, 0.55f); sh.effectDistance = new Vector2(1.5f, -1.5f);
                mapDistricts.Add((t, at));
            }
            BuildRoadLabels(); Took("street names");
            mapRouteLayer = Ui.Rect("Route", mapOverlay);
            Ui.Stretch(mapRouteLayer);
            foreach (var p in mapPlaces) MakeMark(p);
            Took("pins");

            mapSelRing = Ring(mapOverlay, Color.white, 40);
            mapSelRing.gameObject.SetActive(false);
            mapDropPin = PinIcon(mapOverlay, Hud.Coral);
            mapDropPin.gameObject.SetActive(false);
            mapWayPin = PinIcon(mapOverlay, DriveHud.WayColor);
            mapWayPin.gameObject.SetActive(false);
            var halo = Ui.Panel("Halo", mapOverlay, new Color(0.31f, 0.64f, 1f, 0.28f), true);
            halo.type = Image.Type.Simple; halo.raycastTarget = false;
            mapYouHalo = halo.rectTransform;
            Ui.Place(mapYouHalo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56, 56));
            var youDisc = Ui.Panel("You", mapOverlay, Color.white, true);
            youDisc.type = Image.Type.Simple; youDisc.raycastTarget = false;
            mapYou = youDisc.rectTransform;
            Ui.Place(mapYou, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34, 34));
            Ui.Shadow(youDisc, 0.35f, 3);
            var youFill = Ui.Panel("Fill", mapYou, DriveHud.WayColor, true);
            youFill.type = Image.Type.Simple; youFill.raycastTarget = false;
            Ui.Stretch(youFill.rectTransform, 4, 4, 4, 4);
            var youArrow = new GameObject("Arrow", typeof(RectTransform)).AddComponent<Image>();
            youArrow.transform.SetParent(mapYou, false);
            youArrow.sprite = Icons.Get("play1"); youArrow.color = Color.white; youArrow.raycastTarget = false;
            Ui.Place(youArrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18, 18));

            // Zoom buttons and recenter, bottom right of the map.
            var tools = Ui.Rect("Tools", frame.transform);
            Ui.Place(tools, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-16, 16), new Vector2(64, 4 * 72));
            string[] ti = { "plus", "minus", "find", "map" };
            for (int i = 0; i < ti.Length; i++)
            {
                int k = i;
                Hud.RoundButton(tools, ti[i], new Color(0.1f, 0.12f, 0.2f, 0.9f), Color.white, 64, () =>
                {
                    if (k == 0) mapPad.ZoomBy(1.8f, Vector2.zero);
                    else if (k == 1) mapPad.ZoomBy(1 / 1.8f, Vector2.zero);
                    else if (k == 2) { if (!MeOnMap(mapView)) OpenMap(); else FlyTo(Flat2(MapMe), Mathf.Max(mapPad.TargetZoom, mapView == "west" ? 4 * WestClose : away ? 6.4f : 3.2f)); }
                    else mapPad.FlyTo(Vector2.zero, 1);
                }, out var img);
                Ui.Place(img.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -i * 72), new Vector2(60, 60));
            }
            // Scale bar, bottom left.
            var bar = Ui.Panel("Scale", frame.transform, new Color(0.1f, 0.12f, 0.2f, 0.78f), false, 2f);
            Ui.Place(bar.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 14), new Vector2(170, 40));
            var line = Ui.Panel("Line", bar.transform, Color.white, false, 8f);
            line.type = Image.Type.Simple; line.sprite = null;
            mapScaleBar = line.rectTransform;
            Ui.Place(mapScaleBar, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, -6), new Vector2(80, 4));
            mapScaleText = Ui.Label("Text", bar.transform, "", 16, Color.white, true, TextAnchor.MiddleLeft);
            Ui.Place(mapScaleText.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 7), new Vector2(150, 20));

            mapPad = pane.gameObject.AddComponent<MapPad>();
            mapPad.Init(pane, content, new Vector2(vw, vh), mapWorld.size * mapBase);
            // A country is twice as wide as home: let the map come just as close to the street.
            float close = view == "west" ? WestClose : away ? 2 : 1;
            mapPad.MaxZoom *= close;
            mapPad.Tapped += MapTapped;
            mapPad.Moved += MapRefresh;

            // The side panel: what you picked, then the list.
            float px = vw + 22, pw = body.rect.width > 10 ? body.rect.width - px : 1672 - px;
            mapCard = Hud.Card("Picked", body, new Color(1, 1, 1, 0.06f)).rectTransform;
            Ui.Place(mapCard, new Vector2(0, 1), new Vector2(0, 1), new Vector2(px, 0), new Vector2(pw, PickH));
            var listView = Ui.Rect("List", body);
            Ui.Place(listView, new Vector2(0, 1), new Vector2(0, 1), new Vector2(px, -PickH - 14), new Vector2(pw, vh - PickH - 14));
            listView.gameObject.AddComponent<RectMask2D>();
            var lhit = listView.gameObject.AddComponent<Image>(); lhit.color = new Color(0, 0, 0, 0);
            mapList = Ui.Rect("Content", listView);
            mapList.anchorMin = new Vector2(0, 1); mapList.anchorMax = new Vector2(1, 1); mapList.pivot = new Vector2(0.5f, 1);
            mapList.anchoredPosition = Vector2.zero; mapList.sizeDelta = Vector2.zero;
            var scroll = listView.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.viewport = listView; scroll.content = mapList; scroll.scrollSensitivity = 30;

            bool here = MeOnMap(view); bool way = waypoint != null && mapWorld.Contains(Flat2(waypoint.Value));
            mapRoute = way && here && !OffMap ? RoadRoute(MePos, waypoint.Value) : null;
            BuildRouteSegs(); Took("route");
            PaintChips();
            FillMapList(); Took("list");
            var want = pick != null ? mapPlaces.Find(p => p.Own != null && p.Own.Key == pick) : way ? mapPlaces.Find(p => p.Name == waypointName) : null;
            ShowPicked(want);

            // Open on you (and your waypoint, if there is one), easing in a little.
            var me2 = Flat2(MapMe);
            if (want != null && pick != null)
            {
                mapPad.Jump(-(want.At - mapWorld.center) * mapBase * 2.4f * close, 2.4f * close);
                FlyTo(want.At, 4.4f * close);
            }
            else if (!here || filter == "Mine")
            {
                // Another country, or everything you own: the whole map at a glance.
                mapPad.Jump(Vector2.zero, 1); mapPad.FlyTo(Vector2.zero, 1);
            }
            else if (way)
            {
                var w2 = Flat2(waypoint.Value);
                var span = new Vector2(Mathf.Abs(w2.x - me2.x), Mathf.Abs(w2.y - me2.y)) * mapBase;
                float z = Mathf.Clamp(Mathf.Min((vw - 220) / Mathf.Max(span.x, 1), (vh - 200) / Mathf.Max(span.y, 1)), 1, 3.4f * close);
                mapPad.Jump(-((me2 + w2) / 2 - mapWorld.center) * mapBase * z * 0.92f, z * 0.92f);
                FlyTo((me2 + w2) / 2, z);
            }
            else
            {
                mapPad.Jump(-(me2 - mapWorld.center) * mapBase * 2.6f * close, 2.6f * close);
                FlyTo(me2, 3.2f * close);
            }
            MapRefresh();
        }

        static Vector2 Flat2(Vector3 p) => new Vector2(p.x, p.z);

        void DrawMapBase(RectTransform content)
        {
            Vector2 C(Vector2 w) => (w - mapWorld.center) * mapBase;
            var shapes = new List<(Rect area, Color color, int layer)>(Town.Map);
            shapes.Sort((a, b) => a.layer.CompareTo(b.layer));
            var roadColor = Shapes.Hex("#E9ECF2");
            bool roadsDrawn = false;
            foreach (var (area, color, layer) in shapes)
            {
                if (layer == 0) continue;
                if (layer >= 3 && !roadsDrawn) { DrawRoads(content); roadsDrawn = true; }
                if (Town.IsWayMapMark(area, color, layer)) continue;   // curved roads are drawn as lines (DrawWayLines)
                if (layer == 2 && Mathf.Abs(color.r - roadColor.r) < 0.01f && Mathf.Abs(color.g - roadColor.g) < 0.01f && Mathf.Abs(color.b - roadColor.b) < 0.01f) continue;   // roads are drawn on their own
                var img = Ui.Panel("Shape", content, color, false, 6f);
                if (layer >= 2) img.sprite = null;
                img.raycastTarget = false;
                Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), C(area.center), area.size * mapBase);
            }
            if (!roadsDrawn) DrawRoads(content);
        }

        /// Roads like a phone map: a soft edge, white streets, golden highways.
        void DrawRoads(RectTransform content)
        {
            Vector2 C(Vector2 w) => (w - mapWorld.center) * mapBase;
            var edge = Shapes.Hex("#AEB6C4");
            foreach (var r in Town.Roads)
            {
                var a = r.Area;
                var img = Ui.Panel("Edge", content, edge, false, 6f); img.sprite = null; img.raycastTarget = false;
                Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), C(a.center), a.size * mapBase + Vector2.one * 1.2f);
            }
            foreach (var r in Town.Roads)
            {
                var a = r.Area;
                var img = Ui.Panel("Road", content, r.Highway ? Shapes.Hex("#F6C964") : r.City ? Shapes.Hex("#F4F5F8") : Shapes.Hex("#FFFFFF"), false, 6f);
                img.sprite = null; img.raycastTarget = false;
                Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), C(a.center), a.size * mapBase);
            }
            DrawWayLines(content);
        }

        /// The curved roads (Town.Ways): an edge and a fill along each one. Interstates in red, so
        /// I-10 stands out from Loop 1's gold; other raised ways gold, ground ones white.
        /// Each interstate's own color on the map: I-10 red, I-35 blue, I-25 orange, I-45 teal.
        static string Interstate(string name, bool dark) =>
            name.StartsWith("I-35") ? (dark ? "#1E3F86" : "#3D7BE0") : name.StartsWith("I-25") ? (dark ? "#8A4A10" : "#F08A24") : name.StartsWith("I-45") ? (dark ? "#0E5A55" : "#1FA39A") : name.StartsWith("I-410") || name.StartsWith("Exit 75") ? (dark ? "#4A2A80" : "#8E5CE0") : (dark ? "#8E2A22" : "#E2513F");

        void DrawWayLines(RectTransform content)
        {
            Vector2 C(Vector2 w) => (w - mapWorld.center) * mapBase;
            foreach (bool edge in new[] { true, false })
                foreach (var w in Town.Ways)
                {
                    bool inter = w.Name.StartsWith("I-");
                    var col = edge ? (inter ? Shapes.Hex(Interstate(w.Name, true)) : Shapes.Hex("#AEB6C4")) : inter ? Shapes.Hex(Interstate(w.Name, false)) : w.Raised ? Shapes.Hex("#F6C964") : Shapes.Hex("#FFFFFF");
                    float width = (inter ? Mathf.Max(w.Half * 2, 14) : w.Half * 2) * mapBase + (edge ? 2.4f : 0);
                    int step = Mathf.Max(1, Mathf.RoundToInt(12 / 3f));
                    for (int i = 0; i + step < w.P.Count; i += step)
                    {
                        int j = Mathf.Min(i + step, w.P.Count - 1);
                        var a = C(new Vector2(w.P[i].x, w.P[i].z)); var b = C(new Vector2(w.P[j].x, w.P[j].z));
                        float len = (b - a).magnitude;
                        if (len < 0.01f) continue;
                        var img = Ui.Panel("Way", content, col, false, 6f); img.sprite = null; img.raycastTarget = false;
                        Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), (a + b) / 2, new Vector2(len + width * 0.5f, width));
                        img.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
                    }
                }
        }

        void BuildRoadLabels()
        {
            if (mapView != "") { if (LandHere != null && LandHere.Id == mapView) AwayRoadLabels(LandHere); else FileRoadLabels(LandMap.Of(mapView)); return; }
            foreach (var r in Town.Roads)
            {
                float len = r.To - r.From;
                int n = Mathf.Max(1, Mathf.RoundToInt(len / 240f));
                for (int i = 0; i < n; i++)
                {
                    float s = r.From + len * (i + 0.5f) / n;
                    var w = r.Horizontal ? new Vector2(s, r.At) : new Vector2(r.At, s);
                    var t = Ui.Label("Road", mapOverlay, r.Name, r.Highway ? 15 : 14, r.Highway ? Shapes.Hex("#5A4300") : Shapes.Hex("#4A5263"), true);
                    t.horizontalOverflow = HorizontalWrapMode.Overflow;
                    float tw = t.preferredWidth + 14;
                    var bg = Ui.Panel("Tag", mapOverlay, r.Highway ? Shapes.Hex("#F6C964") : new Color(1, 1, 1, 0.92f), false, 3f);
                    bg.raycastTarget = false;
                    Ui.Place(bg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(tw, 22));
                    t.transform.SetParent(bg.transform, false);
                    Ui.Stretch(t.rectTransform);
                    if (!r.Horizontal) bg.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
                    mapRoads.Add((t, bg.rectTransform, w, !r.Horizontal, r.Highway, new Vector2(tw, 22)));
                }
            }
            // Interstate shields along the curved highways (I-10).
            foreach (var (name, at) in Town.WayShields)
            {
                var t = Ui.Label("Road", mapOverlay, name, 16, Color.white, true);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                float tw = t.preferredWidth + 16;
                var bg = Ui.Panel("Tag", mapOverlay, Shapes.Hex(Interstate(name, true)), false, 4f);
                bg.raycastTarget = false;
                Ui.Place(bg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(tw, 24));
                t.transform.SetParent(bg.transform, false);
                Ui.Stretch(t.rectTransform);
                mapRoads.Add((t, bg.rectTransform, at, false, true, new Vector2(tw, 24)));
            }
        }

        RectTransform Ring(Transform parent, Color color, float size)
        {
            var img = new GameObject("Ring", typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(parent, false);
            img.sprite = Icons.Ring(0.14f); img.color = color; img.raycastTarget = false;
            Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            return img.rectTransform;
        }

        RectTransform PinIcon(Transform parent, Color color)
        {
            var wp = new GameObject("Pin", typeof(RectTransform)).AddComponent<Image>();
            wp.transform.SetParent(parent, false);
            wp.sprite = Icons.Get("pin"); wp.color = color; wp.raycastTarget = false;
            Ui.Place(wp.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(48, 48));
            var sh = wp.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.45f); sh.effectDistance = new Vector2(0, -2);
            return wp.rectTransform;
        }

        static Sprite PlaceArt(MapPlace p) => p.Own != null ? ArtOf(p.Own) : p.Pic0 != null ? ActIcons.Art(p.Pic0) : AwayPics.TryGetValue(p.Name, out var n) ? ActIcons.Art(n) : PlaceArt(p.Name, p.Cat);

        void MakeMark(MapPlace p)
        {
            var dot = Ui.Panel("Pin", mapOverlay, Color.white, true);
            dot.type = Image.Type.Simple; dot.raycastTarget = false;
            Ui.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24, 24));
            Ui.Shadow(dot, 0.3f, 2);
            var fill = Ui.Panel("Fill", dot.transform, p.Color, true);
            fill.type = Image.Type.Simple; fill.raycastTarget = false;
            Ui.Stretch(fill.rectTransform, 3, 3, 3, 3);
            if (p.Name == "Your car") fill.color = DriveHud.WayColor;
            if (p.Mine && p.Own != null)
            {
                // Yours: a round photo of it, ringed green for a home and gold for a business.
                dot.color = p.Own.Group == "Homes" ? Hud.Mint : Hud.Gold; Ui.Stretch(fill.rectTransform, 1, 1, 1, 1); fill.color = Color.clear;
                RoundPhoto(fill.transform, p.Own, 40, 4); p.Pic = fill.gameObject;
            }
            else
            {
                var pic = Hud.Art(fill.transform, PlaceArt(p), Vector2.zero, 10);
                Ui.Stretch(pic.rectTransform, 3, 3, 3, 3);
                p.Pic = pic.gameObject;
            }
            p.Dot = dot.rectTransform;
            var tag = Ui.Panel("Tag", mapOverlay, new Color(0.08f, 0.1f, 0.17f, 0.86f), false, 2.6f);
            tag.raycastTarget = false;
            var t = Ui.Label("Text", tag.transform, p.ForSale ? p.Name + "  " + ShortCash(p.Own.Price) : p.Name, 17, p.ForSale ? Hud.Gold : Color.white, true);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            p.LabelSize = new Vector2(t.preferredWidth + 20, 28);
            Ui.Place(tag.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, p.LabelSize);
            Ui.Stretch(t.rectTransform);
            p.Label = tag.rectTransform;
        }

        void BuildRouteSegs()
        {
            foreach (var s in mapRouteSegs) if (s != null) Destroy(s.gameObject);
            mapRouteSegs.Clear();
            if (mapRoute == null) return;
            for (int i = 0; i + 1 < mapRoute.Count; i++)
            {
                var seg = Ui.Panel("Seg", mapRouteLayer, DriveHud.WayColor, false, 8f);
                seg.raycastTarget = false;
                Ui.Place(seg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 8));
                mapRouteSegs.Add(seg.rectTransform);
            }
        }

        Vector2 W2V(Vector2 w) => mapPad.Pan + (w - mapWorld.center) * mapBase * mapPad.Zoom;
        Vector2 V2W(Vector2 v) => mapWorld.center + (v - mapPad.Pan) / (mapBase * mapPad.Zoom);

        void FlyTo(Vector2 world, float zoom) => mapPad.FlyTo(-(world - mapWorld.center) * mapBase * zoom, zoom);

        bool Shown(MapPlace p) => p == mapSel || (mapFilter == "Mine" ? p.Mine : mapFilter == "All" ? !p.ForSale || p.Biz || mapBase * mapPad.Zoom > 1.4f : p.Cat == mapFilter);

        /// Moves every marker and label to the current pan and zoom; labels never pile up.
        void MapRefresh()
        {
            if (mapPad == null || mapOverlay == null) { mapPad = null; return; }
            var half = mapPad.ViewSize / 2 + new Vector2(30, 30);
            bool In(Vector2 v) => Mathf.Abs(v.x) < half.x && Mathf.Abs(v.y) < half.y;
            float ppm = mapBase * mapPad.Zoom;   // screen points per meter


            // Route.
            if (mapRoute != null)
                for (int i = 0; i < mapRouteSegs.Count; i++)
                {
                    var a = W2V(Flat2(mapRoute[i])); var b = W2V(Flat2(mapRoute[i + 1]));
                    if (i == 0) a = W2V(Flat2(MapMe));
                    var d = b - a;
                    var seg = mapRouteSegs[i];
                    seg.anchoredPosition = (a + b) / 2;
                    seg.sizeDelta = new Vector2(d.magnitude + 8, 8);
                    seg.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                }

            // Pins, then labels by priority with no overlaps.
            labelBoxes.Clear();
            float dot = Mathf.Lerp(mapView == "west" && ppm < 0.3f ? 12 : 18, 48, Mathf.InverseLerp(0.8f, 2.6f, ppm));   // colored dots from far away, pictures up close
            var order = new List<MapPlace>();
            foreach (var p in mapPlaces)
            {
                var v = W2V(p.At);
                bool on = Shown(p) && In(v);
                p.Dot.gameObject.SetActive(on);
                p.Label.gameObject.SetActive(false);
                if (!on) continue;
                p.Dot.anchoredPosition = v;
                float own = p == mapSel ? Mathf.Max(dot, 44) : p.Mine && p.Own != null ? Mathf.Max(dot * 1.3f, 40) : dot;
                p.Dot.sizeDelta = new Vector2(own, own);
                p.Pic.SetActive(dot > 25 || p == mapSel || p.Mine);
                p.Dot.localScale = Vector3.one * (p == mapSel ? 1.25f : 1f);
                labelBoxes.Add(new Rect(v - Vector2.one * dot / 2, Vector2.one * dot));
                order.Add(p);
            }
            bool whole = WestRegionLabels(ppm, In);   // the whole West at a glance: its regions, not a hundred street corners
            // Districts fade out as you zoom in, and slide aside so they never cover a pin.
            float da = whole ? 0 : Mathf.InverseLerp(2.4f, 1.3f, ppm);
            foreach (var (t, w) in mapDistricts)
            {
                var v = W2V(w);
                bool on = da > 0.02f && In(v);
                if (on)
                {
                    var sz = new Vector2(t.preferredWidth + 8, 32);
                    on = false;
                    foreach (var off in new[] { Vector2.zero, new Vector2(0, -36), new Vector2(0, 36), new Vector2(0, -72), new Vector2(0, 72) })
                    {
                        var r = new Rect(v + off - sz / 2, sz);
                        if (labelBoxes.Exists(o => o.Overlaps(r))) continue;
                        labelBoxes.Add(r); v += off; on = true; break;
                    }
                }
                t.gameObject.SetActive(on);
                t.rectTransform.anchoredPosition = v;
                var c = t.color; c.a = 0.9f * da; t.color = c;
            }
            order.Sort((a, b) => a == b ? 0 : a == mapSel ? -1 : b == mapSel ? 1 : a.Prio != b.Prio ? a.Prio.CompareTo(b.Prio) : (a.At - Flat2(MapMe)).sqrMagnitude.CompareTo((b.At - Flat2(MapMe)).sqrMagnitude));
            // Only the important names when zoomed far out; everything once you're close.
            int maxPrio = whole ? 1 : ppm < 1.1f ? 2 : ppm < 1.8f ? 4 : 9;
            foreach (var p in order)
            {
                if (p.Prio > maxPrio && p != mapSel && mapFilter == "All") continue;
                var v = W2V(p.At);
                var sz = p.LabelSize;
                float gap = dot / 2 + 4;
                foreach (var off in new[] { new Vector2(0, gap + sz.y / 2), new Vector2(0, -gap - sz.y / 2), new Vector2(gap + sz.x / 2, 0), new Vector2(-gap - sz.x / 2, 0) })
                {
                    var r = new Rect(v + off - sz / 2, sz);
                    if (labelBoxes.Exists(o => o.Overlaps(r))) continue;
                    labelBoxes.Add(r);
                    p.Label.gameObject.SetActive(true);
                    p.Label.anchoredPosition = v + off;
                    break;
                }
            }
            // Street names once you're close enough to read them; highways a bit sooner.
            foreach (var (t, r, w, vertical, highway, size) in mapRoads)
            {
                var v = W2V(w);
                bool want = In(v) && (highway ? ppm > 1.2f : ppm > (mapView == "west" ? 1.3f : 2.6f));
                if (want)
                {
                    var sz = vertical ? new Vector2(size.y, size.x) : size;
                    var box = new Rect(v - sz / 2, sz);
                    if (labelBoxes.Exists(o => o.Overlaps(box))) want = false;
                    else labelBoxes.Add(box);
                }
                r.gameObject.SetActive(want);
                if (want) r.anchoredPosition = v;
            }

            // Selection ring, dropped pin, waypoint, you.
            mapSelRing.gameObject.SetActive(mapSel != null && mapSel.Dot.gameObject.activeSelf);
            if (mapSel != null) { mapSelRing.anchoredPosition = W2V(mapSel.At); mapSelRing.sizeDelta = Vector2.one * (dot + 22 + Mathf.Sin(Time.unscaledTime * 4) * 3); }
            mapDropPin.gameObject.SetActive(mapDrop != null);
            if (mapDrop != null) mapDropPin.anchoredPosition = W2V(Flat2(mapDrop.Value));
            mapWayPin.gameObject.SetActive(waypoint != null && mapWorld.Contains(Flat2(waypoint.Value)));
            if (waypoint != null) mapWayPin.anchoredPosition = W2V(Flat2(waypoint.Value));
            var me = MapMe; bool youOn = MeOnMap(mapView);
            mapYou.gameObject.SetActive(youOn); mapYouHalo.gameObject.SetActive(youOn);
            var mv = W2V(Flat2(me));
            mapYou.anchoredPosition = mv; mapYouHalo.anchoredPosition = mv;
            mapYouHalo.localScale = Vector3.one * (1 + 0.12f * Mathf.Sin(Time.unscaledTime * 3));
            float heading = InCar && MyCar != null ? MyCar.transform.eulerAngles.y : You.transform.eulerAngles.y;
            mapYou.localRotation = Quaternion.Euler(0, 0, 90 - heading);
            mapYou.SetAsLastSibling();

            // Scale bar: a round distance about 110 points long.
            float meters = 110 / ppm;
            float[] nice = { 5, 10, 20, 25, 50, 100, 200, 250, 500, 1000, 2000 };
            float pick = nice[nice.Length - 1];
            foreach (var n in nice) if (n >= meters * 0.6f) { pick = n; break; }
            mapScaleBar.sizeDelta = new Vector2(pick * ppm, 4);
            mapScaleText.text = pick >= 1000 ? (pick / 1000) + " km" : pick + " m";
        }

        void MapTapped(Vector2 v)
        {
            // A pin under your finger?
            MapPlace best = null; float bd = 34;
            foreach (var p in mapPlaces)
            {
                if (!p.Dot.gameObject.activeSelf) continue;
                float d = (W2V(p.At) - v).magnitude;
                if (d < bd) { bd = d; best = p; }
            }
            if (best == null)
                foreach (var p in mapPlaces)
                    if (p.Label.gameObject.activeSelf && new Rect(p.Label.anchoredPosition - p.LabelSize / 2, p.LabelSize).Contains(v)) { best = p; break; }
            if (best != null) { Sfx("ui_click_002", 0.4f); mapDrop = null; ShowPicked(best); return; }
            // Anywhere else: drop a pin there.
            var w = V2W(v);
            w.x = Mathf.Clamp(w.x, mapWorld.xMin + 3, mapWorld.xMax - 3); w.y = Mathf.Clamp(w.y, mapWorld.yMin + 3, mapWorld.yMax - 3);
            Sfx("ui_select_003", 0.35f);
            mapDrop = new Vector3(w.x, 0, w.y);
            ShowPicked(null);
        }

        void PaintChips()
        {
            for (int i = 0; i < mapChips.Count; i++)
            {
                bool on = MapCats[i] == mapFilter;
                mapChips[i].color = on ? Hud.Mint : new Color(1, 1, 1, 0.08f);
                mapChips[i].transform.localScale = Vector3.one * (on ? 1.08f : 1);
            }
        }

        static string Dist(Vector2 d)
        {
            float m = d.magnitude;
            return m < 1000 ? Mathf.RoundToInt(m) + " m away" : (m / 1000).ToString("0.0") + " km away";
        }

        void FillMapList()
        {
            for (int i = mapList.childCount - 1; i >= 0; i--) Destroy(mapList.GetChild(i).gameObject);
            var me2 = Flat2(MapMe); bool here = MeOnMap(mapView);
            var rows = mapPlaces.FindAll(p => mapFilter == "All" || (mapFilter == "Mine" ? p.Mine : p.Cat == mapFilter));
            rows.Sort((a, b) =>
            {
                int ra = a.Cat == "Now" ? 0 : a.Mine ? 1 : a.ForSale ? 3 : 2, rb = b.Cat == "Now" ? 0 : b.Mine ? 1 : b.ForSale ? 3 : 2;
                if (ra != rb) return ra.CompareTo(rb);
                return (a.At - me2).sqrMagnitude.CompareTo((b.At - me2).sqrMagnitude);
            });
            float w = mapList.rect.width > 10 ? mapList.rect.width : 470;
            float y = 0;
            if (rows.Count == 0)
            {
                var none = Ui.Label("None", mapList, mapFilter == "Now" ? "Nothing going on right now." : mapFilter == "Mine" ? "You don't own anything here yet." : "Nothing here yet.", 20, Hud.Muted, false, TextAnchor.MiddleLeft);
                Ui.Place(none.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, 0), new Vector2(w, 40));
                y = 40;
            }
            // A wall of pictures, nearest first: tap one to see it on the map.
            const int cols = 3;
            float cw = (w - 10 * (cols - 1)) / cols, ch = 146;
            for (int i = 0; i < rows.Count; i++)
            {
                var place = rows[i];
                float dist = (place.At - me2).magnitude; string far = !here ? "" : dist < 1000 ? Mathf.RoundToInt(dist) + " m" : (dist / 1000).ToString("0.0") + " km";
                if (place.Own != null)
                {
                    var card = PhotoCard(mapList, i % cols * (cw + 10), i / cols * (ch + 10), cw, ch, PhotoOf(place.Own), ArtOf(place.Own), ColorOf(place.Own), false, () => { mapDrop = null; ShowPicked(place); FlyTo(place.At, Mathf.Max(mapPad.TargetZoom, mapView == "west" ? 4 * WestClose : mapView != "" ? 9f : 4f)); });
                    CardWords(card, place.Name, place.ForSale ? ShortCash(place.Own.Price) : far, 17);
                    if (place.Mine) Pic(card, "key", cw - 40, 8, 30);
                    y = (i / cols + 1) * (ch + 10);
                    continue;
                }
                var tile = Hud.Card("Place", mapList, new Color(place.Color.r, place.Color.g, place.Color.b, 0.32f));
                Ui.Place(tile.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(i % cols * (cw + 10), -(i / cols) * (ch + 10)), new Vector2(cw, ch));
                Hud.Art(tile.transform, PlaceArt(place), new Vector2(0, 28), 72);
                var n = Ui.Label("Name", tile.transform, place.Name, 16, Color.white, true);
                Hud.Fit(n, 11);
                Ui.Place(n.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 23), new Vector2(cw - 12, 38));
                var dl = Ui.Label("Dist", tile.transform, far, 14, Hud.Gold, true);
                Ui.Place(dl.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 5), new Vector2(cw - 12, 18));
                var b = tile.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { Sfx("ui_click_002", 0.4f); mapDrop = null; ShowPicked(place); FlyTo(place.At, Mathf.Max(mapPad.TargetZoom, mapView == "west" ? 4 * WestClose : mapView != "" ? 9f : 4f)); });
                y = (i / cols + 1) * (ch + 10);
            }
            mapList.sizeDelta = new Vector2(0, y);
            mapList.anchoredPosition = Vector2.zero;
        }

        /// A friendly name for a dropped pin: the nearest place, or the district.
        string NearPlace(Vector3 at)
        {
            var p = new Vector2(at.x, at.z);
            string best = null; float bestD = 14;
            if (mapView != "" && (LandHere == null || LandHere.Id != mapView))
            {
                var file = LandMap.Of(mapView);
                foreach (var a in file.places) { float d = (a.At - p).magnitude; if (d < bestD) { bestD = d; best = a.name; } }
                return best ?? file.DistrictAt(at) ?? CityOf(mapView);
            }
            if (LandHere != null)
            {
                foreach (var a in AwayPlaces(LandHere)) { float d = (Flat2(a.At) - p).magnitude; if (d < bestD) { bestD = d; best = a.Name; } }
                return best ?? LandHere.NearWay(p, 12)?.Name ?? Town.District(at);
            }
            foreach (var (pin, _, label) in Town.Pins) { float d = (pin - p).magnitude; if (d < bestD) { bestD = d; best = label; } }
            return best ?? Town.District(at);
        }

        IEnumerator MapShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.minute = 10 * 60;
            You.Place(new Vector3(5.5f, 0, -8.5f), 180);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = 0; Rig.Pitch = 48; Rig.Distance = 13;
            OpenMap();
            yield return snap("89-map", 1.5f);
            // Zoomed all the way out, Towers filter.
            mapPad.FlyTo(Vector2.zero, 1);
            mapFilter = "Towers"; PaintChips(); FillMapList();
            yield return snap("89b-map-towers", 1.5f);
            // Zoomed in close on Main Street with a place picked.
            mapFilter = "All"; PaintChips(); FillMapList();
            var pick = mapPlaces.Find(p => p.Name == "Hearth Kitchen") ?? mapPlaces[0];
            ShowPicked(pick); FlyTo(pick.At, 7f);
            yield return snap("89c-map-zoom", 1.5f);
            Hud.CloseModal(); mapPad = null;
            SetWaypoint(new Vector3(-24, 0, -50.5f), "Fresh Basket");
            You.Place(new Vector3(-4, 0, -16.6f), 250);
            Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; Rig.Yaw = 250; Rig.Pitch = 40; Rig.Distance = 14;
            Rig.Snap();
            yield return snap("90-waypoint-walk", 2.5f);
            EnterCar();
            yield return snap("91-waypoint-drive", 2.5f);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = (MePos + waypoint.Value) / 2; Rig.Yaw = 0; Rig.Pitch = 72; Rig.Distance = 70;
            yield return snap("91b-route-line", 2.0f);
            // A long drive across town, with the route on the map.
            ClearWaypoint(false);
            var far = mapPlaces.Find(p => p.Name == "Aurora Financial Center") ?? mapPlaces.Find(p => p.Cat == "Towers");
            if (far != null)
            {
                SetWaypoint(far.Go, far.Name);
                OpenMap();
                yield return snap("91c-map-route", 2.0f);
                Hud.CloseModal(); mapPad = null;
            }
            ExitCar();
            ClearWaypoint(false);
        }
    }

    /// Pan and zoom for the map: one finger drags (with a little glide when you let go), two
    /// fingers pinch around the spot between them, double-tap zooms in, the mouse wheel zooms
    /// in the editor. Everything eases, so it always feels smooth.
    public class MapPad : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IScrollHandler
    {
        RectTransform view, content;
        public Vector2 ViewSize { get; private set; }
        Vector2 baseSize;
        public float Zoom { get; private set; } = 1;
        public Vector2 Pan { get; private set; }
        public float TargetZoom => zoomT;
        float zoomT = 1;
        Vector2 panT, vel;
        public float MinZoom = 1, MaxZoom = 11;
        public event Action<Vector2> Tapped;
        public event Action Moved;

        bool active, moved, direct;
        float downTime, lastTap = -9;
        Vector2 downPos, lastPos, lastTapPos;
        int lastCount;
        float pinchDist;
        Vector2 pinchMid;

        public void Init(RectTransform view, RectTransform content, Vector2 viewSize, Vector2 baseSize)
        {
            this.view = view; this.content = content; ViewSize = viewSize; this.baseSize = baseSize;
            Apply();
        }

        public void Jump(Vector2 pan, float zoom) { zoomT = Zoom = Mathf.Clamp(zoom, MinZoom, MaxZoom); panT = Pan = Clamp(pan, Zoom); vel = Vector2.zero; Apply(); }
        public void FlyTo(Vector2 pan, float zoom) { zoomT = Mathf.Clamp(zoom, MinZoom, MaxZoom); panT = Clamp(pan * (zoomT / Mathf.Max(zoom, 0.001f)), zoomT); vel = Vector2.zero; direct = false; }

        /// Zoom by a factor, keeping the point under `at` (view space) still.
        public void ZoomBy(float f, Vector2 at)
        {
            float nz = Mathf.Clamp(zoomT * f, MinZoom, MaxZoom);
            panT = at - (at - panT) * (nz / zoomT);
            zoomT = nz;
            panT = Clamp(panT, zoomT);
            vel = Vector2.zero; direct = false;
        }

        Vector2 Clamp(Vector2 p, float z)
        {
            var lim = new Vector2(Mathf.Max(0, baseSize.x * z / 2 - ViewSize.x / 2 + 90), Mathf.Max(0, baseSize.y * z / 2 - ViewSize.y / 2 + 90));
            return new Vector2(Mathf.Clamp(p.x, -lim.x, lim.x), Mathf.Clamp(p.y, -lim.y, lim.y));
        }

        Vector2 Local(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(view, screen, null, out var l);
            return l;
        }

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e)
        {
            if (active) return;
            active = true; moved = false; direct = true;
            downTime = Time.unscaledTime;
            downPos = lastPos = Local(e.position);
            lastCount = 0; vel = Vector2.zero;
        }

        public void OnScroll(UnityEngine.EventSystems.PointerEventData e)
        {
            ZoomBy(Mathf.Pow(1.15f, e.scrollDelta.y), Local(e.position));
        }

        void Update()
        {
            using var part = FrameParts.In("map");
            float dt = Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
            if (active)
            {
                int count = Input.touchCount;
                var pts = new List<Vector2>();
                for (int i = 0; i < count; i++) { var t = Input.GetTouch(i); if (t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled) pts.Add(Local(t.position)); }
                if (count == 0 && Input.GetMouseButton(0)) pts.Add(Local(Input.mousePosition));
                if (pts.Count >= 2)
                {
                    var mid = (pts[0] + pts[1]) / 2; float dist = (pts[0] - pts[1]).magnitude;
                    if (lastCount == 2 && pinchDist > 1)
                    {
                        float nz = Mathf.Clamp(zoomT * dist / pinchDist, MinZoom * 0.85f, MaxZoom * 1.15f);
                        panT = mid - (pinchMid - panT) * (nz / zoomT);
                        zoomT = nz;
                    }
                    pinchDist = dist; pinchMid = mid;
                    moved = true; vel = Vector2.zero;
                    lastCount = 2;
                }
                else if (pts.Count == 1)
                {
                    var p = pts[0];
                    if (lastCount == 1)
                    {
                        var d = p - lastPos;
                        panT += d;
                        vel = Vector2.Lerp(vel, d / dt, 0.5f);
                    }
                    if ((p - downPos).magnitude > 14) moved = true;
                    lastPos = p;
                    lastCount = 1;
                }
                else
                {
                    // Let go.
                    active = false;
                    zoomT = Mathf.Clamp(zoomT, MinZoom, MaxZoom);   // spring back from an over-pinch
                    if (!moved && Time.unscaledTime - downTime < 0.4f)
                    {
                        if (Time.unscaledTime - lastTap < 0.32f && (downPos - lastTapPos).magnitude < 50) { ZoomBy(2.2f, downPos); lastTap = -9; }
                        else { lastTap = Time.unscaledTime; lastTapPos = downPos; Tapped?.Invoke(downPos); }
                        vel = Vector2.zero;
                    }
                    if (lastCount == 2) vel = Vector2.zero;
                    direct = false;
                }
                if (active) { Zoom = zoomT; Pan = panT; }
            }
            else
            {
                // Glide after a flick, then ease toward the target.
                if (vel.sqrMagnitude > 1)
                {
                    panT += vel * dt;
                    vel *= Mathf.Exp(-dt * 5.5f);
                }
                else vel = Vector2.zero;
                panT = Clamp(panT, zoomT);
                float k = 1 - Mathf.Exp(-dt * 14);
                Zoom = Mathf.Lerp(Zoom, zoomT, k);
                Pan = Vector2.Lerp(Pan, panT, k);
                if (Mathf.Abs(Zoom - zoomT) < 0.001f) Zoom = zoomT;
            }
            if (active) { var c = Clamp(panT, zoomT); panT = Vector2.Lerp(panT, c, 0.35f); Pan = panT; }
            Apply();
            Moved?.Invoke();
        }

        void Apply()
        {
            if (content == null) return;
            content.anchoredPosition = Pan;
            content.localScale = new Vector3(Zoom, Zoom, 1);
        }
    }
}
