using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The airline's three pages. The map: drag from a home field to anywhere to open a route, and watch your planes move. The
    /// route: a ticket dial with the cabin filling beside it, and your planes to swipe through. The plane: her day as a wheel you
    /// drop flights on. No lists anywhere.
    public partial class Life
    {
        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f); static readonly Vector2 AirPage2 = new Vector2(1700, 800); const float AirW = 1632, AirH = 680;
        static readonly Color SeaTop = Shapes.Hex("#0C1E38"), SeaLow = Shapes.Hex("#0F2A4A"), LandC = Shapes.Hex("#2C4F6E"), LandHi = Shapes.Hex("#39637F"), Coast = Shapes.Hex("#6FA3C4"), RouteBad = Shapes.Hex("#FF5A4D"), RouteIdle = new Color(1, 1, 1, 0.75f);
        /// Each route keeps one color everywhere: its arc, its flights on the wheel, its bar.
        static readonly string[] RouteHex = { "#FFD166", "#3DDC97", "#5BC8FF", "#FF9F5A", "#C792FF", "#FF7FA8", "#9BE564", "#FFE6A0", "#6AE0D6", "#8FA8FF" };
        static Color RouteColor(AirRoute r) => Shapes.Hex(RouteHex[r.id % RouteHex.Length]);

        /// What everything at the airline opens. The first time, your planes have no name on the door yet.
        public void OpenAirline() { if (!OwnField) { OpenBizAbout("eastgate"); return; } OpenAirMap(); }

        static Text AirText(Transform on, string text, int size, Color c, Vector2 at, Vector2 box, TextAnchor anchor = TextAnchor.MiddleCenter, bool bold = true) { var t = Ui.Label("Text", on, text, size, c, bold, anchor); Ui.Place(t.rectTransform, Vector2.zero, Mid, at, box); return t; }
        static Image AirPanel(Transform on, Color c, Vector2 at, Vector2 size, float round = 1.6f) { var p = Ui.Panel("Panel", on, c, false, round); p.raycastTarget = false; Ui.Place(p.rectTransform, Vector2.zero, Mid, at, size); return p; }
        static Image AirIcon(Transform on, string icon, Vector2 at, float size) { var i = Hud.Art(on, ActIcons.Art(icon), Vector2.zero, size); Ui.Place(i.rectTransform, Vector2.zero, Mid, at, Vector2.one * size); return i; }
        static string Dollars(float n) => (n < 0 ? "-$" : "$") + Mathf.Abs(Mathf.RoundToInt(n)).ToString("N0");

        GameObject PlanePhoto(Transform r, OwnedPlane p) { var t = Airframe.Parked(r, "Plane", Vector3.zero, 0, p.Spec, p.Paint); return t.gameObject; }
        static string PaintKey(OwnedPlane p) => "air" + p.id + p.body + p.fin + p.stripe + p.engine + p.name + Mathf.Min(p.dents, 7);

        /// Along the top of every page: how people rate you, what's in the airline's purse and what time it is up there.
        static void AirBody(RectTransform body) { body.pivot = Vector2.zero; Ui.Stretch(body, 34, 34, 90, 30); }     // spots on a page are counted from its lower left
        void AirTop(RectTransform card, RectTransform body)
        {
            AirBody(body);             var top = Ui.Rect("Top", card); Ui.Place(top, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-96, -14), new Vector2(980, 66)); var a = Save.airline; Text purse = null, clock = null, stars = null; Image sun = null, moon = null; float shown = -1;
            var sheet = AirSheet.Make("Stars", top, s => { for (int i = 0; i < 5; i++) { var c = new Vector2(24 + i * 34, 33); for (int pass = 0; pass < 2; pass++) { float full = pass == 0 ? 1 : Mathf.Clamp01(a.stars - i); if (full <= 0) continue; var col = pass == 0 ? new Color(1, 1, 1, 0.16f) : Hud.Gold; float cut = -14 + 28 * full; for (int k = 0; k < 5; k++) { Vector2 T(float d, float r) { float g = d * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(g), Mathf.Cos(g)) * r; } Vector2 Cl(Vector2 v) => c + new Vector2(Mathf.Min(v.x, cut), v.y); s.Quad(Cl(Vector2.zero), Cl(T(k * 72 - 36, 6.4f)), Cl(T(k * 72, 15)), Cl(T(k * 72 + 36, 6.4f)), col, col, col, col); } } } });
            stars = AirText(top, "", 26, Hud.Gold, new Vector2(220, 33), new Vector2(90, 40)); AirIcon(top, "money-bag", new Vector2(296, 33), 44); purse = AirText(top, "", 26, Color.white, new Vector2(396, 33), new Vector2(150, 40), TextAnchor.MiddleLeft); sun = AirIcon(top, "sun", new Vector2(494, 33), 44); moon = AirIcon(top, "crescent-moon", new Vector2(494, 33), 44); clock = AirText(top, "", 26, Color.white, new Vector2(596, 33), new Vector2(150, 40), TextAnchor.MiddleLeft);
            var crew = Hud.Pill(top, "Crew", new Color(1, 1, 1, 0.16f), Color.white, 26, () => { Hud.Back = OpenAirMap; OpenAirCrew(); }); Ui.Place(((Image)crew.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(890, 33), new Vector2(150, 60)); int asks = airAsks.Count; if (asks > 0) { var ask = Hud.Pill(top, asks + (asks == 1 ? " question" : " questions"), Hud.Gold, Hud.Ink, 24, () => { foreach (var k in airAsks.Keys) { AirAnswer(k); break; } }); Ui.Place(((Image)ask.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(894, 33), new Vector2(166, 60)); ((RectTransform)crew.transform).anchoredPosition = new Vector2(728, 33); }
            void Tick() { stars.text = a.stars.ToString("0.0"); purse.text = Dollars(a.purse); int m = Air.Minute; clock.text = Clock(m / 5 * 5); bool day = m > 360 && m < 1140; sun.enabled = day; moon.enabled = !day; if (Mathf.Abs(shown - a.stars) > 0.04f) { shown = a.stars; sheet.SetVerticesDirty(); } }
            Tick(); top.gameObject.AddComponent<AirEach>().Tick = Tick;
        }

        // ---------- The map ----------

        /// Where each name tag sits next to its dot, so a thumb never has to choose between Paris and London.
        static Vector2 TagOff(string code) => code switch
        {
            "LAS" => new Vector2(-92, 40), "LAX" => new Vector2(-96, -22), "DFW" => new Vector2(66, 6), "CUN" => new Vector2(66, -10), "JFK" => new Vector2(82, 12), "GIG" => new Vector2(56, -6), "LHR" => new Vector2(-88, 22), "CDG" => new Vector2(-76, -34), "BER" => new Vector2(78, 22), "FCO" => new Vector2(62, -32), "ARN" => new Vector2(88, 26),
            "DXB" => new Vector2(58, -28), "HND" => new Vector2(66, 20), "BKK" => new Vector2(-76, -12), "SYD" => new Vector2(-20, 36), _ => new Vector2(0, 34)
        };
        const float MapS = AirW / 360f, MapLow = -64; static readonly Vector2 LensAt = new Vector2(176, 176); const float LensR = 168;
        static bool InLens(AirWorld.Port p) => p.Home || p.Near || p.Code == "SBS";
        static Vector2 OnMap(Vector2 flat) => new Vector2((flat.x + 180) * MapS, (flat.y - MapLow) * MapS);
        static Vector2 InLensAt(AirWorld.Port p) => LensAt + p.Code switch { "EAS" => new Vector2(62, -4), "MPL" => new Vector2(-58, 26), "MSA" => new Vector2(-92, -66), "PBC" => new Vector2(8, -112), "SBS" => new Vector2(56, 104), _ => new Vector2((p.Lon + 108) * 40, (p.Lat - 38.6f) * 40) };
        string airFrom = "EAS";

        /// The way a route goes on the map: great circles over the world, or a small bow inside the lens.
        static List<Vector2> RouteWay(AirWorld.Port a, AirWorld.Port b, int n = 36)
        {
            var l = new List<Vector2>(); if (InLens(a) && InLens(b)) { Vector2 p = InLensAt(a), q = InLensAt(b); var up = new Vector2(-(q - p).y, (q - p).x) * 0.16f; if (up.x < 0) up = -up; for (int i = 0; i <= n; i++) { float t = i / (float)n; l.Add(Vector2.Lerp(p, q, t) + up * 4 * t * (1 - t)); } return l; }
            Vector2 last = default; for (int i = 0; i <= n; i++) { var p = AirWorld.Along(a, b, i / (float)n); if (i > 0) { while (p.x - last.x > 180) p.x -= 360; while (p.x - last.x < -180) p.x += 360; } last = p; l.Add(OnMap(p)); } return l;
        }
        /// Two pieces when it goes over the edge of the map: once as it is, once a world further over.
        static void DrawWay(AirSheet s, List<Vector2> way, float half, Color c)
        {
            foreach (float off in new[] { 0f, AirW, -AirW }) { List<Vector2> part = null; foreach (var p in way) { var q = p + new Vector2(off, 0); bool on = q.x > -8 && q.x < AirW + 8; if (on) (part ??= new List<Vector2>()).Add(q); else if (part != null) { s.Line(part, half, c); part = null; } } if (part != null) s.Line(part, half, c); }
        }
        /// The same line, a little to one side: somebody else's planes on your route.
        static List<Vector2> SideWay(List<Vector2> way, float off) { var l = new List<Vector2>(way.Count); for (int i = 0; i < way.Count; i++) { var d = (way[Mathf.Min(i + 1, way.Count - 1)] - way[Mathf.Max(i - 1, 0)]).normalized; l.Add(way[i] + new Vector2(-d.y, d.x) * off * Mathf.Clamp01(Mathf.Min(i, way.Count - 1 - i) / 3f)); } return l; }
        static Vector2 WayAt(List<Vector2> way, float u, out Vector2 dir) { float f = Mathf.Clamp01(u) * (way.Count - 1); int i = Mathf.Min((int)f, way.Count - 2); dir = way[i + 1] - way[i]; var p = Vector2.Lerp(way[i], way[i + 1], f - i); if (p.x < 0) p.x += AirW; if (p.x > AirW) p.x -= AirW; return p; }
        float RouteHalf(AirRoute r) => Mathf.Lerp(1.4f, 6.5f, Mathf.Sqrt(Mathf.Clamp01(Air.Want(r) * Airline.Mood(r.price) / 1500)));
        /// How far along the line she is: out, standing there, or on the way back.
        float TripAt(AirTrip t, out bool back) { float m = (float)(Air.A.clock - t.left); back = m > t.go + t.turn * 0.5f; return m <= 0 ? 0 : m < t.go ? m / Mathf.Max(1, t.go) : m < t.go + t.turn ? 1 : 1 - Mathf.Clamp01((m - t.go - t.turn) / Mathf.Max(1, t.back)); }

        RectTransform airUnder;      // what's at the bottom of the map: your fleet, or the route you're about to open
        public void OpenAirMap()
        {
            var air = Air; AirWorld.Load(); var card = Hud.OpenModal("", AirPage2, out var body); AirTop(card, body); body.gameObject.AddComponent<RectMask2D>();
            var name = Hud.Pill(card, AirName, new Color(1, 1, 1, 0), Color.white, 34, () => AskWords("NAME YOUR AIRLINE", AirName, 18, v => { Save.airline.name = v.Trim().ToUpperInvariant(); OpenAirMap(); if (!Shooting) Save.Write(); })); var nr = ((Image)name.targetGraphic).rectTransform; Ui.Place(nr, new Vector2(0, 1), new Vector2(0, 1), new Vector2(Hud.Back != null ? 80 : 24, -14), new Vector2(430, 66)); name.GetComponent<Shadow>().enabled = false; var nt = name.GetComponentInChildren<Text>(); nt.alignment = TextAnchor.MiddleLeft; Hud.Fit(nt, 20);

            // The sea, the land, the borders and the coast. Drawn once.
            var ground = AirSheet.Make("World", body, s =>
            {
                s.Quad(Vector2.zero, new Vector2(0, AirH), new Vector2(AirW, AirH), new Vector2(AirW, 0), SeaLow, SeaTop, SeaTop, SeaLow); for (int i = 1; i < 12; i++) s.Line(new Vector2(i * AirW / 12, 0), new Vector2(i * AirW / 12, AirH), 0.5f, new Color(1, 1, 1, 0.035f)); for (int i = 1; i < 5; i++) s.Line(new Vector2(0, i * AirH / 5), new Vector2(AirW, i * AirH / 5), 0.5f, new Color(1, 1, 1, 0.035f)); if (AirWorld.Land == null) return;
                s.Mesh(AirWorld.Land, AirWorld.LandTris, OnMap, p => Color.Lerp(LandC, LandHi, Mathf.Clamp01(0.5f + p.y / 140))); s.Mesh(AirWorld.Lakes, AirWorld.LakeTris, OnMap, p => SeaLow);
            }); ground.color = Color.white;
            var pts = new List<Vector2>(); void Lines(AirSheet s, List<Vector2[]> all, float half, Color c) { if (all == null) return; foreach (var l in all) { pts.Clear(); foreach (var p in l) pts.Add(OnMap(p)); s.Line(pts, half, c); } }
            AirSheet.Make("Borders", body, s => { Lines(s, AirWorld.Borders, 0.3f, new Color(Coast.r, Coast.g, Coast.b, 0.28f)); }); AirSheet.Make("Coast", body, s => { Lines(s, AirWorld.Coasts, 0.5f, new Color(Coast.r, Coast.g, Coast.b, 0.8f)); });
            // Night, creeping west.
            var night = AirSheet.Make("Night", body, s =>
            {
                const int nx = 48, ny = 14; float dec = -23.4f * Mathf.Cos((air.Month() - 0.65f) / 12 * Mathf.PI * 2) * Mathf.Deg2Rad, hour = air.Minute / 60f; var c = new Color32[(nx + 1) * (ny + 1)]; for (int j = 0; j <= ny; j++) for (int i = 0; i <= nx; i++) { float lon = -180 + 360f * i / nx, y = MapLow + (AirH / MapS) * j / ny, lat = 2.5f * (Mathf.Atan(Mathf.Exp(0.8f * y * Mathf.Deg2Rad)) - Mathf.PI / 4), up = Mathf.Sin(lat) * Mathf.Sin(dec) + Mathf.Cos(lat) * Mathf.Cos(dec) * AirWorld.Sun(lon, hour); c[j * (nx + 1) + i] = new Color(0.01f, 0.02f, 0.07f, 0.62f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.10f, -0.22f, up))); }
                for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) { Vector2 P(int a, int b) => new Vector2(AirW * a / nx, AirH * b / ny); int k = j * (nx + 1) + i; s.Quad(P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j), c[k], c[k + nx + 1], c[k + nx + 2], c[k + 1]); }
            });

            // Your routes. How thick says how many want to go; white and thin means no plane flies it yet.
            var ways = new Dictionary<int, List<Vector2>>(); foreach (var r in air.A.routes) ways[r.id] = RouteWay(r.A, r.B); var pin = new Vector2(OnMap(AirWorld.Of("MPL").At).x + 4, OnMap(AirWorld.Of("MPL").At).y);
            void DrawRoutes(AirSheet s, bool lens) { foreach (var r in air.A.routes) { if (InLens(r.B) != lens) continue; bool on = air.Daily(r.id) > 0; var c = on ? RouteColor(r) : RouteIdle; float half = RouteHalf(r); DrawWay(s, ways[r.id], half + 4, new Color(c.r, c.g, c.b, 0.16f)); DrawWay(s, ways[r.id], on ? half : 1.2f, c); var foe = air.Foe(r.id); if (foe != null) { var fc = Shapes.Hex(Airline.FoeHex[foe.who]); var by = SideWay(ways[r.id], half + 6); DrawWay(s, by, 1.8f, fc); s.Plane(WayAt(by, 0.5f + 0.4f * Mathf.Sin(r.id * 2.1f), out var fd), fd, 15, fc, fc); } } }
            AirSheet.Make("Routes", body, s => { DrawRoutes(s, false); s.Disc(pin, 7, Color.white); s.Disc(pin, 4.5f, Hud.Mint); s.Line(pin, LensAt + (pin - LensAt).normalized * LensR, 0.8f, new Color(1, 1, 1, 0.4f)); });

            // The valley round home, under a glass.
            AirSheet.Make("Glass", body, s => { s.Disc(LensAt, LensR + 5, new Color(1, 1, 1, 0.85f)); s.Disc(LensAt, LensR, Shapes.Hex("#29506B"), Shapes.Hex("#173349")); for (int i = 0; i < 7; i++) { float x = -120 + i * 40; s.Line(new[] { LensAt + new Vector2(x - 22, -70 + i % 3 * 30), LensAt + new Vector2(x, -34 + i % 3 * 30), LensAt + new Vector2(x + 22, -70 + i % 3 * 30) }, 0.8f, new Color(1, 1, 1, 0.10f)); } DrawRoutes(s, true); });
            var planes = AirSheet.Make("Planes", body, s =>
            {
                foreach (var p in Save.planes) { if (p.trip == null || p.trip.route <= 0 || !ways.TryGetValue(p.trip.route, out var way)) continue; float u = TripAt(p.trip, out bool back); var at = WayAt(way, u, out var dir); if (back) dir = -dir; bool wait = Air.A.clock < p.trip.left; s.Plane(at, wait ? Vector2.up : dir, Airline.Small(p.Spec) ? 17 : 23, p.trip.late > 0 && wait ? Hud.Gold : Color.white, Shapes.Hex(p.fin)); }
            });

            // The places. Ones where something's going on pulse.
            var spots = new List<(AirWorld.Port p, Vector2 tag, Vector2 dot, Image pill, Text word)>(); string pick = null, start = null; Vector2 thumb = default;
            var dots = AirSheet.Make("Places", body, s =>
            {
                foreach (var x in spots) { bool mine = air.A.routes.Exists(r => r.to == x.p.Code || r.from == x.p.Code); var b = air.BuzzAt(x.p.Code); if (!InLens(x.p)) s.Line(x.dot, x.tag, 0.7f, new Color(1, 1, 1, 0.35f)); if (b != null) { float w = Mathf.Repeat(Time.unscaledTime * 0.8f, 1); s.Disc(x.dot, 7 + w * 22, new Color(1, 1, 1, 0), b.much > 1 ? new Color(1, 0.82f, 0.4f, 0.6f * (1 - w)) : new Color(1, 0.35f, 0.3f, 0.6f * (1 - w))); } s.Disc(x.dot, x.p.Home ? 15 : 6, Color.white); s.Disc(x.dot, x.p.Home ? 12 : 4, x.p.Home ? Hud.Mint : mine ? Hud.Gold : Shapes.Hex("#5BC8FF")); }
            });
            foreach (var p in AirWorld.Ports)
            {
                bool lens = InLens(p); var dot = lens ? InLensAt(p) : OnMap(p.At); var tag = lens ? dot + new Vector2(0, p.Home ? 34 : 26) : dot + TagOff(p.Code); var b = air.BuzzAt(p.Code); var pill = AirPanel(body, new Color(0.05f, 0.10f, 0.19f, lens ? 0 : 0.88f), tag, new Vector2(p.Name.Length * 11 + 30, 36), 2.6f); var word = AirText(pill.transform, p.Home ? (p.Code == "EAS" ? "Eastgate" : "Maple") : p.Name, lens ? 19 : 20, b == null ? Color.white : b.much > 1 ? Hud.Gold : RouteBad, new Vector2(pill.rectTransform.sizeDelta.x / 2, 18), new Vector2(200, 34)); spots.Add((p, tag, dot, pill, word)); var load = air.A.loads.Find(x => x.port == p.Code); if (load != null) AirIcon(body, load.icon, tag + new Vector2(pill.rectTransform.sizeDelta.x / 2 + 15, 0), 28);
            }

            // The arc you're drawing, right under your thumb.
            var draft = AirSheet.Make("Draft", body, s =>
            {
                if (start == null) return; var a = AirWorld.Of(start); if (pick != null && pick != start) { var b = AirWorld.Of(pick); bool no = air.NoRoute(a, b) != null; var way = RouteWay(a, b); if (!InLens(b)) way.Insert(0, InLensAt(a)); var c = no ? RouteBad : Hud.Mint; if (!InLens(b)) way.RemoveAt(0); DrawWay(s, way, 9, new Color(c.r, c.g, c.b, 0.25f)); DrawWay(s, way, 3.2f, c); foreach (var x in spots) if (x.p.Code == pick) s.Disc(x.dot, 11, c); }
                if (thumb != default) { var from = InLensAt(a); s.Line(from, thumb, 1.6f, new Color(1, 1, 1, 0.55f)); s.Disc(thumb, 9, new Color(1, 1, 1, 0.7f)); }
            });
            string Near(Vector2 v, float reach, bool home) { string best = null; foreach (var x in spots) { if (home && !x.p.Home) continue; float d = Mathf.Min((v - x.tag).magnitude, (v - x.dot).magnitude); if (d < reach) { reach = d; best = x.p.Code; } } return best; }
            var touch = AirSheet.Make("Touch", body, s => { s.Quad(Vector2.zero, new Vector2(0, AirH), new Vector2(AirW, AirH), new Vector2(AirW, 0), new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), new Color(0, 0, 0, 0)); }, true); var grab = touch.gameObject.AddComponent<AirGrab>(); Vector2 went = default; bool drew = false;
            void Redraw() { draft.SetVerticesDirty(); foreach (var x in spots) x.pill.transform.localScale = Vector3.one * (x.p.Code == pick && start != null ? 1.22f : 1); }
            grab.Down = v => { went = v; drew = false; start = Near(v, 62, true); if (start == null && (v - pin).magnitude < 46) start = airFrom; if (start != null) airFrom = start; pick = null; thumb = default; Redraw(); };
            grab.Move = v => { if (start == null) return; if (!drew && (v - went).magnitude < 14) return; drew = true; thumb = v; var was = pick; pick = Near(v, 74, false); if (pick == start) pick = null; if (pick != was && pick != null) { Sfx("ui_click_002", 0.4f); Buzz(1); } Redraw(); };
            grab.Up = v =>
            {
                thumb = default; if (drew) { if (pick != null) AirOffer(start, pick, () => { start = pick = null; Redraw(); }); else start = null; Redraw(); return; }
                // A tap: a plane, a route, or a place.
                start = pick = null; Redraw(); OwnedPlane hit = null; float low = 40; foreach (var p in Save.planes) if (p.trip != null && p.trip.route > 0 && ways.TryGetValue(p.trip.route, out var way)) { float d = (WayAt(way, TripAt(p.trip, out _), out _) - v).magnitude; if (d < low) { low = d; hit = p; } } if (hit != null) { OpenAirPlane(hit); return; }
                var port = Near(v, 40, false); var mine = air.A.routes.FindAll(r => r.to == port || r.from == port); if (port != null && mine.Count == 1) { OpenAirRoute(mine[0]); return; } if (port != null && !AirWorld.Of(port).Home) { start = mine.Count > 0 ? mine[0].from : airFrom; pick = port; if (mine.Count == 0) AirOffer(start, port, () => { start = pick = null; Redraw(); }); else OpenAirRoute(mine[0]); Redraw(); return; }
                AirRoute near = null; low = 26; foreach (var r in air.A.routes) foreach (var q in ways[r.id]) { float d = (new Vector2(Mathf.Repeat(q.x, AirW), q.y) - v).magnitude; if (d < low) { low = d; near = r; } } if (near != null) OpenAirRoute(near);
            };
            airUnder = Ui.Rect("Under", body); Ui.Place(airUnder, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(AirW - 360, 116)); AirFleet();
            if (air.A.routes.Count == 0) { var hint = AirPanel(body, new Color(0.03f, 0.06f, 0.12f, 0.9f), new Vector2(AirW / 2 + 130, 610), new Vector2(780, 74)); AirText(hint.transform, "Put your thumb on Eastgate, drag to a city, let go.", 28, Color.white, new Vector2(390, 37), new Vector2(760, 60)); }
            float nextNight = 0; body.gameObject.AddComponent<AirEach>().Tick = () => { planes.SetVerticesDirty(); if (air.A.buzz.Count > 0) dots.SetVerticesDirty(); if (Time.unscaledTime > nextNight) { nextNight = Time.unscaledTime + 4; night.SetVerticesDirty(); } };
        }
        static void Buzz(int kind) { }

        /// Your planes along the bottom: her picture, and what she's doing.
        void AirFleet()
        {
            foreach (Transform c in airUnder) Destroy(c.gameObject); float x = 0; var strip = AirStrip(airUnder, new Vector2(AirW - 360, 116), out var row); var bars = new List<(OwnedPlane p, Image fill, Text word)>();
            foreach (var p in Save.planes)
            {
                var plane = p; var b = Hud.Pill(row, "", new Color(0.05f, 0.10f, 0.19f, 0.94f), Color.white, 20, () => OpenAirPlane(plane)); Ui.Place(((Image)b.targetGraphic).rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(236, 108)); var on = b.transform; Photo.Into(on, new Vector2(0, 0.5f), new Vector2(6, 12), new Vector2(104, 72), PaintKey(p), new Color(0.10f, 0.17f, 0.28f), r => PlanePhoto(r, plane), 62, 9);
                var t = AirText(on, p.Spec.Name, 19, Color.white, new Vector2(172, 82), new Vector2(118, 28), TextAnchor.MiddleLeft); Hud.Fit(t, 12); var w = AirText(on, "", 17, Hud.Muted, new Vector2(172, 50), new Vector2(118, 44), TextAnchor.MiddleLeft, false); var bg = AirPanel(on, new Color(1, 1, 1, 0.12f), new Vector2(118, 12), new Vector2(212, 7), 6); var f = AirPanel(bg.transform, Hud.Mint, Vector2.zero, new Vector2(10, 7), 6); f.rectTransform.pivot = Vector2.zero; bars.Add((p, f, w)); x += 246;
            }
            if (FieldTier >= 3) { var b = Hud.Pill(row, "", Shapes.Hex(Save.airline.hex), Color.white, 22, OpenTerminal); Ui.Place(((Image)b.targetGraphic).rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(200, 108)); AirIcon(b.transform, "office-building", new Vector2(100, 70), 60); int rent = Save.airline.term.due; AirText(b.transform, rent > 0 ? "Rent: " + Dollars(rent) : "Your terminal", 20, rent > 0 ? Hud.Gold : Color.white, new Vector2(100, 22), new Vector2(190, 28)); x += 210; }
            if (FieldTier >= 3) { bool hot = Air.War.mole != ""; foreach (var o in Air.War.bosses) hot |= o.war > Air.A.day || o.owns > 40; var b = Hud.Pill(row, "", hot ? new Color(0.55f, 0.16f, 0.18f, 0.95f) : new Color(0.05f, 0.10f, 0.19f, 0.94f), Color.white, 22, OpenWar); Ui.Place(((Image)b.targetGraphic).rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(200, 108)); AirIcon(b.transform, "crossed-swords", new Vector2(100, 70), 60); AirText(b.transform, "The other three", 20, Color.white, new Vector2(100, 22), new Vector2(190, 28)); x += 210; }
            { var b = Hud.Pill(row, "Get a plane", new Color(0.24f, 0.86f, 0.59f, 0.9f), Hud.Ink, 24, () => { Hud.CloseModal(); SetWaypoint(new Vector3(1551, 0, 1652), "Summit Aircraft"); }); Ui.Place(((Image)b.targetGraphic).rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(190, 108)); x += 200; } row.sizeDelta = new Vector2(x, 0);
            void Tick() { foreach (var (p, fill, word) in bars) { bool up = p.trip != null && p.trip.route > 0; string say; float full = 0; if (up) { var r = Air.Route(p.trip.route); float u = TripAt(p.trip, out bool back); bool wait = Air.A.clock < p.trip.left; full = wait ? 0.02f : back ? 0.5f + (1 - u) * 0.5f : u * 0.5f; say = r == null ? "On her way" : wait ? "Late for " + r.B.Name : u >= 1 ? "At " + r.B.Name : (back ? "Back from " : "To ") + r.B.Name; } else { string no = Air.Grounded(p); var next = AirNext(p); say = no ?? (next == null ? "" : next.Value.r.B.Name + " at " + Clock(next.Value.at)); word.color = no == null ? Color.white : Hud.Gold; } word.text = say; fill.rectTransform.sizeDelta = new Vector2(212 * Mathf.Clamp01(full), 7); fill.enabled = full > 0; } }
            Tick(); float due = 0; row.gameObject.AddComponent<AirEach>().Tick = () => { if (Time.unscaledTime < due) return; due = Time.unscaledTime + 0.5f; Tick(); };
        }
        (AirRoute r, int at)? AirNext(OwnedPlane p) { (AirRoute, int)? best = null; int low = 9999; foreach (var s in p.slots) { int w = (s.at - Air.Minute + 1440) % 1440; var r = Air.Route(s.route); if (r != null && w < low) { low = w; best = (r, s.at); } } return best; }

        /// A row you can swipe sideways.
        static ScrollRect AirStrip(RectTransform on, Vector2 size, out RectTransform row)
        {
            var view = Ui.Rect("Strip", on); Ui.Place(view, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, size); view.gameObject.AddComponent<RectMask2D>(); var hit = view.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0); row = Ui.Rect("Row", view); row.anchorMin = new Vector2(0, 0); row.anchorMax = new Vector2(0, 1); row.pivot = new Vector2(0, 0.5f); row.anchoredPosition = Vector2.zero; row.sizeDelta = new Vector2(size.x, 0);
            var s = view.gameObject.AddComponent<ScrollRect>(); s.content = row; s.viewport = view; s.vertical = false; s.horizontal = true; s.scrollSensitivity = 20; return s;
        }

        static bool AirRights(AirlineSave a, AirWorld.Port p) => p.Rights == 0 || a.rights.Contains(p.Code);

        /// You let go over a city: what it would be like, and the button that makes it yours.
        void AirOffer(string from, string to, Action undo)
        {
            foreach (Transform c in airUnder) Destroy(c.gameObject); var a = AirWorld.Of(from); var b = AirWorld.Of(to); var try1 = new AirRoute { from = from, to = to }; string no = Air.NoRoute(a, b); int cost = AirRights(Save.airline, b) ? 0 : b.Rights; if (no == null && Funds < cost) no = "Landing rights cost " + Dollars(cost) + ". You're " + Dollars(cost - Funds) + " short.";
            var bg = AirPanel(airUnder, new Color(0.03f, 0.06f, 0.12f, 0.95f), new Vector2((AirW - 360) / 2, 56), new Vector2(AirW - 372, 108)); var on = bg.transform; int miles = Mathf.RoundToInt(try1.Km * 0.621f), want = Mathf.RoundToInt(Air.Want(try1) / 10) * 10; var t = AirText(on, a.Name.Replace(" International", "") + " to " + b.Name, 32, Color.white, new Vector2(230, 74), new Vector2(420, 44), TextAnchor.MiddleLeft); Hud.Fit(t, 18); AirText(on, miles.ToString("N0") + " miles", 22, Hud.Muted, new Vector2(230, 32), new Vector2(420, 32), TextAnchor.MiddleLeft, false);
            // People who'd go, as people.
            int full = Mathf.Clamp(Mathf.RoundToInt(want / 75f), 1, 14); var heads = AirSheet.Make("People", on, s => { for (int i = 0; i < 14; i++) { var c = i < full ? Hud.Gold : new Color(1, 1, 1, 0.14f); var p = new Vector2(456 + i * 24, 66); s.Disc(p + new Vector2(0, 14), 6, c); s.Slice(p + new Vector2(0, -8), 0, 11, -90, 180, c); } }); AirText(on, want.ToString("N0") + " people a day want to go", 20, Color.white, new Vector2(612, 28), new Vector2(360, 30), TextAnchor.MiddleLeft, false);
            if (no != null) { var bad = AirText(on, no, 22, RouteBad, new Vector2(960, 54), new Vector2(300, 90)); Hud.Fit(bad, 14); }
            else { var go = Hud.Pill(on, cost > 0 ? "Open it\n" + Dollars(cost) : "Open it", Hud.Mint, Hud.Ink, 26, () => { if (cost > 0) { Spend(cost, "Landing rights, " + b.Name); Save.airline.rights.Add(to); } var r = Air.Open(a, b, Save.day); Burst(You.Head, Hud.Gold); Sfx("jingle_money", 0.6f); GainXp(Skill.Business, 40); if (!Shooting) Save.Write(); Hud.Back = OpenAirMap; OpenAirRoute(r); }); Ui.Place(((Image)go.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(960, 54), new Vector2(260, 86)); }
            Hud.RoundButton(on, "close", new Color(1, 1, 1, 0.16f), Color.white, 64, () => { undo(); AirFleet(); }, out var x); Ui.Place(x.rectTransform, Vector2.zero, Mid, new Vector2(1190, 54), new Vector2(64, 64));
        }

        // ---------- One route: the ticket, and who flies it ----------

        void OpenAirRoute(AirRoute r)
        {
            Hud.Back = OpenAirMap; var card = Hud.OpenModal("", AirPage2, out var body); AirTop(card, body); var a = r.A; var b = r.B; var color = RouteColor(r); int look = 0; var list = new List<OwnedPlane>(Save.planes); list.Sort((p, q) => (AirNo(p, r) == null ? 0 : 1).CompareTo(AirNo(q, r) == null ? 0 : 1)); { int on = list.FindIndex(p => p.slots.Exists(s => s.route == r.id)); if (on > 0) look = on; }
            // Her line across the top: from, the arc with the plane in the middle, to.
            AirText(body, a.Name.Replace(" International", ""), 40, Color.white, new Vector2(190, 640), new Vector2(360, 56), TextAnchor.MiddleLeft); AirText(body, b.Name, 40, Color.white, new Vector2(850, 640), new Vector2(330, 56), TextAnchor.MiddleLeft); var arc = AirSheet.Make("Arc", body, s => { var p = list.Count > 0 ? list[look] : null; bool bad = p != null && AirNo(p, r) != null; var c = bad ? RouteBad : color; var l = new List<Vector2>(); for (int i = 0; i <= 24; i++) { float t = i / 24f; l.Add(new Vector2(Mathf.Lerp(330, 660, t), 618 + 46 * 4 * t * (1 - t))); } float half = RouteHalf(r); s.Line(l, half + 5, new Color(c.r, c.g, c.b, 0.2f)); s.Line(l, half, c); s.Disc(l[0], 9, Color.white); s.Disc(l[24], 9, Color.white); s.Plane(new Vector2(495, 664), Vector2.right, 44, Color.white, c); });
            var sub = AirText(body, "", 22, Hud.Muted, new Vector2(520, 584), new Vector2(1000, 30), TextAnchor.MiddleLeft, false); Ui.Place(sub.rectTransform, Vector2.zero, Mid, new Vector2(510, 584), new Vector2(1000, 30));

            // The dial: turn it and the seats fill or empty.
            var hub = new Vector2(190, 330); float turned = 0; Text price = null, wordy = null, seats = null, take = null; AirSheet dial = null, cabin = null; const float Low = 0.4f, High = 2.2f; float Deg() => Mathf.Lerp(-140, 140, Mathf.InverseLerp(Low, High, r.price));
            OwnedPlane P() => list.Count > 0 ? list[Mathf.Clamp(look, 0, list.Count - 1)] : null; AirSpec Sp() => P()?.Spec ?? AirSpec.Of("caravan");
            dial = AirSheet.Make("Dial", body, s => { float d = Deg(); for (int i = 0; i < 56; i++) { float g = -140 + i * 5; bool on = g < d; var c = Color.Lerp(Hud.Mint, RouteBad, Mathf.InverseLerp(-60, 120, g)); s.Slice(hub, 150, 172, g + 0.8f, 3.4f, on ? c : new Color(1, 1, 1, 0.12f)); } s.Disc(hub, 138, Shapes.Hex("#26304F"), Shapes.Hex("#151C31")); s.Disc(hub, 104, Shapes.Hex("#1A2340")); for (int i = 0; i < 40; i++) s.Slice(hub, 126, 137, i * 9 + d, 3, new Color(1, 1, 1, 0.10f)); float a1 = d * Mathf.Deg2Rad; s.Disc(hub + new Vector2(Mathf.Sin(a1), Mathf.Cos(a1)) * 118, 9, Color.white); });
            AirText(body, "TICKET", 18, Hud.Muted, hub + new Vector2(0, 46), new Vector2(180, 24)); price = AirText(body, "", 50, Color.white, hub, new Vector2(200, 64)); wordy = AirText(body, "", 19, Hud.Muted, hub + new Vector2(0, -44), new Vector2(190, 28), TextAnchor.MiddleCenter, false);
            var knob = Ui.Panel("Knob", body, new Color(0, 0, 0, 0), true); knob.type = Image.Type.Simple; Ui.Place(knob.rectTransform, Vector2.zero, Mid, hub, Vector2.one * 380); var grab = knob.gameObject.AddComponent<AirGrab>(); Vector2 last = default; int click = 0;
            // The cabin from above, nose to the right.
            cabin = AirSheet.Make("Cabin", body, s =>
            {
                var sp = Sp(); int n = Airline.Seats(sp), wide = n > 250 ? 10 : n > 120 ? 6 : n > 40 ? 4 : n > 8 ? 3 : 2, rows = Mathf.CeilToInt(n / (float)wide); float most = wide > 6 ? 17 : 26, dx = Mathf.Min(44, (520 - (wide + 1) * most) / rows), dy = Mathf.Min(dx * 0.96f, most), sz = Mathf.Min(dx, dy) * 0.40f, tall = (wide + 1) * dy + 18, len = rows * dx + 30, cx = 668, y0 = 350, w2 = tall / 2; var skin = Shapes.Hex(P()?.body ?? "#F4F5F7"); var wing = Shapes.Hex(P()?.fin ?? "#12315E");
                foreach (int e in new[] { -1, 1 }) { Vector2 W(float x, float y) => new Vector2(cx + x, y0 + e * (w2 + y)); s.Quad(W(70, -6), W(-34, 118), W(-66, 118), W(-24, -6), skin * 0.75f, skin * 0.62f, skin * 0.62f, skin * 0.75f); s.Quad(W(-len / 2 - w2 * 0.2f, -w2 * 0.5f), W(-len / 2 - w2 * 0.8f, 34), W(-len / 2 - w2 * 0.8f - 14, 34), W(-len / 2 - w2 * 0.8f, -w2 * 0.6f), wing, wing, wing, wing); }
                s.Slice(new Vector2(cx + len / 2, y0), 0, w2, 0, 180, skin * 0.9f); s.Slice(new Vector2(cx - len / 2, y0), 0, w2, 180, 180, skin * 0.85f); s.Box(new Vector2(cx, y0), new Vector2(len, tall), 0, skin * 0.88f); s.Box(new Vector2(cx, y0), new Vector2(len, tall - 12), 0, Shapes.Hex("#2A3350"));
                float fill = Air.Fill(sp, r, AirHour(P(), r), Mathf.Max(1, Air.Daily(r.id))) / Mathf.Max(1, n); int full = Mathf.RoundToInt(fill * n); for (int i = 0; i < n; i++) { int row = i / wide, k = i % wide; float y = y0 + (k - (wide - 1) / 2f) * dy + (k >= wide / 2 ? dy * 0.4f : -dy * 0.4f); bool sat = (i * 7919 + 13) % n < full; s.Box(new Vector2(cx - len / 2 + 15 + (row + 0.5f) * dx, y), Vector2.one * sz * 2, 0, sat ? color : new Color(1, 1, 1, 0.13f)); if (sat && sz > 5) s.Disc(new Vector2(cx - len / 2 + 15 + (row + 0.5f) * dx, y), sz * 0.6f, new Color(1, 1, 1, 0.9f)); }
            });
            seats = AirText(body, "", 26, Color.white, new Vector2(668, 158), new Vector2(520, 36)); take = AirText(body, "", 26, Hud.Mint, new Vector2(668, 120), new Vector2(520, 36));
            // Somebody else flies it too: who, what they ask, and how much of the crowd is still yours. Freight that wants to go, under the seats.
            var foe = Air.Foe(r.id); Text foeSay = null; if (foe != null) { var fc = Shapes.Hex(Airline.FoeHex[foe.who]); var fp = AirPanel(body, new Color(fc.r * 0.35f, fc.g * 0.35f, fc.b * 0.35f, 0.95f), new Vector2(190, 104), new Vector2(350, 46), 2.2f); foeSay = AirText(fp.transform, "", 21, Color.white, new Vector2(175, 23), new Vector2(334, 40)); Hud.Fit(foeSay, 14); }
            var load = Air.A.loads.Find(x => x.port == r.to); if (load != null) { AirIcon(body, load.icon, new Vector2(430, 76), 40); var lt = AirText(body, load.tons + " t of " + load.what + " for " + load.who + "  ·  " + Dollars(load.pay) + "  ·  " + Mathf.Max(1, Mathf.CeilToInt((float)(load.due - Air.A.clock) / 60)) + " h left" + (load.heavy ? "  ·  needs a big door" : ""), 20, Hud.Gold, new Vector2(700, 76), new Vector2(480, 32), TextAnchor.MiddleLeft, false); Hud.Fit(lt, 13); }
            void Show()
            {
                var sp = Sp(); if (foeSay != null) { foeSay.text = Airline.Rivals[foe.who] + "  $" + Air.FoeTicket(sp, r).ToString("N0") + "  ·  " + Mathf.RoundToInt(Air.Share(r) * 100) + "% still yours"; } int each = Airline.Ticket(sp, r), n = Airline.Seats(sp), f = Mathf.Max(1, Air.Daily(r.id)), at = AirHour(P(), r); float fill = Air.Fill(sp, r, at, f); int per = Air.Guess(sp, r, at, f); price.text = "$" + each.ToString("N0"); wordy.text = r.price < 0.8f ? "a steal" : r.price < 1.15f ? "a fair price" : r.price < 1.5f ? "a little steep" : "they'll complain"; seats.text = Mathf.RoundToInt(fill) + " of " + n + (Airline.Freight(sp) ? " tons" : " seats"); take.text = (per >= 0 ? "about " + Dollars(per) + " a trip" : "loses " + Dollars(-per) + " a trip"); take.color = per >= 0 ? Hud.Mint : RouteBad;
                sub.text = Mathf.RoundToInt(r.Km * 0.621f).ToString("N0") + " miles  ·  " + Air2(sp, r) + " in the air  ·  " + (Mathf.RoundToInt(Air.Want(r) / 10) * 10).ToString("N0") + " people a day want to go" + (r.flown > 0 ? "  ·  made " + Dollars(r.earned) + " so far" : ""); dial.SetVerticesDirty(); cabin.SetVerticesDirty(); arc.SetVerticesDirty();
            }
            grab.On = body; float Ang(Vector2 v) { v -= hub; return Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg; } grab.Down = v => { last = v; turned = r.price; }; grab.Move = v => { turned = Mathf.Clamp(turned + Mathf.DeltaAngle(Ang(last), Ang(v)) / 280 * (High - Low), Low, High); last = v; float to = Mathf.Round(turned * 40) / 40; if (Mathf.Approximately(to, r.price)) return; r.price = to; if (++click % 2 == 0) Sfx("ui_click_002", 0.2f); Show(); }; grab.Up = v => { if (!Shooting) Save.Write(); };

            // Your planes, big and turning past.
            var side = Ui.Rect("Planes", body); Ui.Place(side, Vector2.zero, Vector2.zero, new Vector2(944, 0), new Vector2(688, 610)); side.gameObject.AddComponent<RectMask2D>();
            if (list.Count == 0) { AirIcon(side, "airplane", new Vector2(344, 400), 150); AirText(side, "You need a plane for this.", 28, Color.white, new Vector2(344, 290), new Vector2(560, 40)); var buy = Hud.Pill(side, "Go to Summit Aircraft", Hud.Mint, Hud.Ink, 26, () => { Hud.CloseModal(); SetWaypoint(new Vector3(1551, 0, 1652), "Summit Aircraft"); }); Ui.Place(((Image)buy.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(344, 200), new Vector2(380, 76)); }
            else
            {
                var why = AirText(side, "", 23, Color.white, new Vector2(344, 500), new Vector2(560, 90)); Hud.Fit(why, 15); PartCarousel cards = null; bool On(OwnedPlane p) => p.slots.Exists(s => s.route == r.id);
                List<PartCarousel.Card> Make() { var l = new List<PartCarousel.Card>(); foreach (var p in list) { var own = p; string no = AirNo(p, r); l.Add(new PartCarousel.Card { Title = p.nick != "" ? p.nick : p.Spec.Name, Sub = p.tail + "  ·  " + Airline.Seats(p.Spec) + (Airline.Freight(p.Spec) ? " tons" : " seats"), Price = On(p) ? p.slots.FindAll(s => s.route == r.id).Count + " a day" : no != null ? "Can't" : Air.Best(p, r) < 0 ? "Her day is full" : "Free", Tag = On(p) ? "ON IT" : null, Shot = PaintKey(p), Model = t => PlanePhoto(t, own), Turn = 62, Tip = 9, Dim = no != null && !On(p) }); } return l; }
                void Say() { var p = P(); string no = AirNo(p, r); why.text = no ?? (On(p) ? "She flies this. Tap to see her day." : "She'd leave at " + Clock(Mathf.Max(0, Air.Best(p, r))) + " and be back in " + Span(Airline.Block(p.Spec, r)) + "."); why.color = no != null ? RouteBad : Color.white; }
                cards = PartCarousel.Open(side, "", Make(), look, i => { look = i; Show(); Say(); }, i => { var p = list[i]; if (On(p)) return ("See her day", Hud.Gold, true); if (AirNo(p, r) != null) return ("She can't fly this", Hud.Mint, false); return Air.Best(p, r) < 0 ? ("Her day is full", Hud.Mint, false) : ("Put her on it", Hud.Mint, true); }, i =>
                {
                    var p = list[i]; if (On(p)) { OpenAirPlane(p, r); return; } AirMove(p, r); string no = Air.Add(p, r); if (no != null) { Toast(no); return; } Air.Staff(p); Sfx("jingle_money", 0.4f); Burst(You.Head, Hud.Mint); if (!Shooting) Save.Write(); OpenAirPlane(p, r);
                }); Say();
            }
            var close = Hud.Pill(body, "Close this route", new Color(1, 1, 1, 0.12f), RouteBad, 20, () => Hud.OpenDial("Close " + b.Name + "?", new List<RadialDial.Item> { new RadialDial.Item { Label = "Close it", Sub = "Her flights come off the wheel. You keep the landing rights.", Icon = "cross-mark", Pick = () => { Air.Close(r); OpenAirMap(); if (!Shooting) Save.Write(); } }, new RadialDial.Item { Label = "Keep it", Icon = "check-mark-button", Pick = () => { } } }, new RadialDial.Options { Icon = "airplane" })); Ui.Place(((Image)close.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(118, 40), new Vector2(230, 58)); Show();
        }
        /// The hour the dial thinks about: her first flight on it, or the best free one.
        int AirHour(OwnedPlane p, AirRoute r) { if (p == null) return 8 * 60; foreach (var s in p.slots) if (s.route == r.id) return s.at; int b = AirNo(p, r) == null ? Air.Best(p, r) : -1; return b < 0 ? 8 * 60 : b; }
        static string Span(int m) => m >= 60 ? m / 60 + " h" + (m % 60 >= 5 ? " " + m % 60 / 5 * 5 : "") : m + " min";
        static string Air2(AirSpec s, AirRoute r) => Span(Airline.Air(s, r.Km));

        // ---------- One plane: her day ----------

        void OpenAirPlane(OwnedPlane p, AirRoute from = null)
        {
            Hud.Back = from != null ? () => OpenAirRoute(from) : (Action)OpenAirMap; var card = Hud.OpenModal("", AirPage2, out var body); AirTop(card, body); var s = p.Spec; var hub = new Vector2(360, 330); const float R0 = 150, R1 = 232, Rim = 262; AirSlot held = null; int heldAt = 0; bool heldOff = false, heldNew = false; AirRoute heldRoute = null; var words = new List<Text>(); Text sum = null, note = null;
            var title = AirText(body, (p.nick != "" ? p.nick : s.Name) + "  ·  " + p.tail, 34, Color.white, new Vector2(1000, 640), new Vector2(560, 50), TextAnchor.MiddleLeft); Hud.Fit(title, 20);
            float Deg(int m) => m / 4f; Color Flight(AirRoute r) => RouteColor(r); int At(Vector2 v) { v -= hub; float d = Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg; return (Mathf.RoundToInt((d + 360) % 360 * 4 / 15) * 15 + 1440) % 1440; }
            var wheel = AirSheet.Make("Wheel", body, k =>
            {
                k.Disc(hub, Rim + 30, new Color(1, 1, 1, 0.05f)); for (int i = 0; i < 48; i++) { float h = i / 2f; bool dark = h < 6 || h >= 19.5f; k.Slice(hub, R0, R1, i * 7.5f, 7.5f, dark ? Shapes.Hex("#121A33") : Shapes.Hex("#25406A")); float w = Airline.Hour(i * 30); k.Slice(hub, R1 + 8, R1 + 8 + 26 * Mathf.InverseLerp(0.34f, 1.06f, w) + 3, i * 7.5f + 0.7f, 6.1f, Color.Lerp(new Color(1, 1, 1, 0.2f), Hud.Gold, Mathf.InverseLerp(0.4f, 1, w))); }
                for (int i = 0; i < 24; i++) k.Slice(hub, R0, i % 6 == 0 ? R1 : R0 + 9, i * 15 - 0.25f, 0.5f, new Color(1, 1, 1, i % 6 == 0 ? 0.3f : 0.4f));
                void One(AirRoute r, int at, float glow, bool bad) { var c = bad ? RouteBad : Flight(r); int air = Airline.Air(s, r.Km), turn = Airline.Turn(s); float a = Deg(at); if (glow > 0) k.Slice(hub, R0 - 4, R1 + 6, a - 1, Deg(air * 2 + turn * 2) + 2, new Color(c.r, c.g, c.b, 0.35f)); k.Slice(hub, R0 + 3, R1 - 3, a, Deg(air), c); k.Slice(hub, R0 + 3, R1 - 3, a + Deg(air), Deg(turn), new Color(c.r, c.g, c.b, 0.35f)); k.Slice(hub, R0 + 3, R1 - 3, a + Deg(air + turn), Deg(air), Color.Lerp(c, Color.black, 0.16f)); k.Slice(hub, R0 + 3, R1 - 3, a + Deg(air * 2 + turn), Deg(turn), new Color(1, 1, 1, 0.12f)); float m1 = (a + Deg(air) / 2) * Mathf.Deg2Rad, m2 = (a + Deg(air + turn) + Deg(air) / 2) * Mathf.Deg2Rad; Vector2 D(float g) => new Vector2(Mathf.Sin(g), Mathf.Cos(g)); if (air > 40) { k.Plane(hub + D(m1) * 191, new Vector2(Mathf.Cos(m1), -Mathf.Sin(m1)), 24, Color.white, new Color(0, 0, 0, 0.3f)); k.Plane(hub + D(m2) * 191, new Vector2(Mathf.Cos(m2), -Mathf.Sin(m2)), 24, Color.white, new Color(0, 0, 0, 0.3f)); } }
                foreach (var f in p.slots) { if (f == held) continue; var r = Air.Route(f.route); if (r != null) One(r, f.at, 0, false); } if (heldRoute != null && !heldOff) One(heldRoute, heldAt, 1, !Air.Free(p, heldRoute, heldAt, held));
                k.Disc(hub, R0 - 6, Shapes.Hex("#141C33")); float n = Air.Minute / 4f * Mathf.Deg2Rad; var nd = new Vector2(Mathf.Sin(n), Mathf.Cos(n)); k.Line(hub + nd * (R0 - 4), hub + nd * (Rim + 6), 2.2f, Color.white); k.Disc(hub + nd * (Rim + 8), 7, Color.white);
            });
            foreach (var (h, word) in new[] { (0, "12 AM"), (6, "6 AM"), (12, "NOON"), (18, "6 PM") }) { float a = h * 15 * Mathf.Deg2Rad; AirText(body, word, 19, Hud.Muted, hub + new Vector2(Mathf.Sin(a) * 322, Mathf.Cos(a) * 308), new Vector2(90, 26)); }
            Photo.Into(body, Vector2.zero, hub + new Vector2(-107, -36), new Vector2(214, 124), PaintKey(p), Shapes.Hex("#141C33"), r => PlanePhoto(r, p), 62, 9); sum = AirText(body, "", 22, Hud.Mint, hub + new Vector2(0, -52), new Vector2(230, 30)); note = AirText(body, "", 17, Hud.Muted, hub + new Vector2(0, -88), new Vector2(200, 44), TextAnchor.MiddleCenter, false);

            // The routes she could take, as tokens to drop on the wheel.
            var side = Ui.Rect("Side", body); Ui.Place(side, Vector2.zero, Vector2.zero, new Vector2(720, 0), new Vector2(912, 610)); var pages = new List<GameObject>(); AirText(side, "Drag a flight onto the wheel. Pull one off to drop it.", 21, Hud.Muted, new Vector2(456, 588), new Vector2(900, 30), TextAnchor.MiddleLeft, false); RectTransform tokens = null, people = null;
            var ghost = AirSheet.Make("Ghost", body, k => { if (heldRoute == null) return; var c = Flight(heldRoute); k.Disc(ghostAt, 34, heldOff ? RouteBad : c); k.Plane(ghostAt, Vector2.up, 40, Color.white, new Color(0, 0, 0, 0.35f)); });
            void Sum() { int day = 0; foreach (var f in p.slots) { var r = Air.Route(f.route); if (r != null) day += Air.Guess(s, r, f.at, Air.Daily(r.id)); } int work = Air.Worked(p); sum.text = p.slots.Count == 0 ? "Nothing to do" : Dollars(day) + " a day"; sum.color = day >= 0 ? Hud.Mint : RouteBad; string no = Air.Grounded(p); note.text = p.slots.Count == 0 ? "" : no ?? (work > 1200 ? "No time left for the mechanics" : Span(work) + " working"); note.color = no != null || work > 1200 ? Hud.Gold : Hud.Muted; wheel.SetVerticesDirty(); }
            void Take(AirRoute r, AirSlot slot, Vector2 v) { held = slot; heldRoute = r; heldNew = slot == null; ghostAt = v; Move(v); }
            void Move(Vector2 v) { ghostAt = v; float d = (v - hub).magnitude; bool off = d > Rim + 46 || d < 60; int at = At(v); if (at != heldAt && !off) Sfx("ui_click_002", 0.15f); heldAt = at; heldOff = off; wheel.SetVerticesDirty(); ghost.SetVerticesDirty(); }
            void Drop() { if (heldRoute == null) return; bool ok = false; if (heldOff) { if (held != null) { p.slots.Remove(held); ok = true; Sfx("ui_close_002", 0.4f); } } else if (Air.Free(p, heldRoute, heldAt, held)) { if (held != null) { held.at = heldAt; ok = true; } else { AirMove(p, heldRoute); Air.Add(p, heldRoute, heldAt); Air.Staff(p); ok = true; } Sfx("ui_maximize_003", 0.4f); } else { Toast("There's no room there."); Sfx("ui_error_004", 0.4f); } p.slots.Sort((x, y) => x.at.CompareTo(y.at)); held = null; heldRoute = null; ghost.SetVerticesDirty(); Sum(); if (ok) { Tokens(); People(); if (!Shooting) Save.Write(); } }
            var pad = Ui.Panel("Pad", body, new Color(0, 0, 0, 0), true); pad.type = Image.Type.Simple; Ui.Place(pad.rectTransform, Vector2.zero, Mid, hub, Vector2.one * (Rim * 2 + 60)); var g1 = pad.gameObject.AddComponent<AirGrab>(); g1.On = body;
            g1.Down = v => { float d = (v - hub).magnitude; if (d < R0 - 20 || d > Rim + 10) return; float deg = Mathf.Atan2(v.x - hub.x, v.y - hub.y) * Mathf.Rad2Deg; int m = Mathf.RoundToInt((deg + 360) % 360 * 4); foreach (var f in p.slots) { var r = Air.Route(f.route); if (r != null && (m - f.at + 1440) % 1440 < Airline.Block(s, r)) { Take(r, f, v); heldAt = f.at; return; } } }; g1.Move = v => { if (heldRoute != null) Move(v); }; g1.Up = v => Drop(); ghost.transform.SetAsLastSibling();

            void Tokens()
            {
                if (tokens != null) Destroy(tokens.gameObject); tokens = Ui.Rect("Tokens", side); Ui.Place(tokens, Vector2.zero, Vector2.zero, new Vector2(0, 300), new Vector2(912, 264)); int i = 0; foreach (var r0 in Air.A.routes)
                {
                    var r = r0; if (i >= 8) break; string no = AirNo(p, r); var cell = AirPanel(tokens, new Color(1, 1, 1, no == null ? 0.10f : 0.04f), new Vector2(112 + i % 4 * 226, 200 - i / 4 * 132), new Vector2(216, 122)); var c = Flight(r); if (no != null) c.a = 0.3f; AirSheet.Make("Mark", cell.transform, k => { k.Disc(new Vector2(46, 72), 32, c); k.Plane(new Vector2(46, 72), new Vector2(1, 0.6f), 40, Color.white, new Color(0, 0, 0, 0.3f)); }); var t = AirText(cell.transform, r.B.Name, 23, no == null ? Color.white : Hud.Muted, new Vector2(150, 88), new Vector2(126, 32), TextAnchor.MiddleLeft); Hud.Fit(t, 14); AirText(cell.transform, Span(Airline.Block(s, r)), 19, Hud.Muted, new Vector2(150, 58), new Vector2(126, 28), TextAnchor.MiddleLeft, false); var u = AirText(cell.transform, no ?? "$" + Airline.Ticket(s, r).ToString("N0") + " a seat", 16, no == null ? Hud.Mint : RouteBad, new Vector2(108, 20), new Vector2(204, 34)); Hud.Fit(u, 10); i++;
                    if (no != null) continue; cell.raycastTarget = true; var g = cell.gameObject.AddComponent<AirGrab>(); g.On = body; Vector2 first = default; bool went = false; g.Down = v => { first = v; went = false; }; g.Move = v => { if (!went && (v - first).magnitude < 16) return; if (!went) { went = true; Take(r, null, v); } Move(v); }; g.Up = v => { if (went) { Drop(); return; } int at = Air.Best(p, r); if (at < 0) { Toast("Her day is full."); return; } heldRoute = r; held = null; heldAt = at; heldOff = false; Drop(); };
                }
                if (i == 0) { AirIcon(tokens, "world-map", new Vector2(110, 140), 110); var b = Hud.Pill(tokens, "Open your first route", Hud.Mint, Hud.Ink, 26, OpenAirMap); Ui.Place(((Image)b.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(400, 140), new Vector2(380, 76)); }
            }
            void People()
            {
                if (people != null) Destroy(people.gameObject); people = Ui.Rect("People", side); Ui.Place(people, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(912, 280)); AirText(people, "HER CREW", 19, Hud.Muted, new Vector2(110, 262), new Vector2(220, 26), TextAnchor.MiddleLeft); int teams = Mathf.Max(1, Air.Teams(p)), n = 0; foreach (int role in Air.NeedsCabin(s) ? new[] { 0, 1 } : new[] { 0 })
                {
                    var on = Air.Crew(p, role); int want = Mathf.Max(teams, on.Count); for (int i = 0; i < want && n < 5; i++, n++) { var at = new Vector2(88 + n * 182, 150); if (i < on.Count) { var h = on[i]; HandCard(people, at, h, () => HandDial(h, () => { People(); Sum(); })); } else { int need = role; var b = Hud.Pill(people, "", new Color(1, 1, 1, 0.08f), Color.white, 24, () => HireDial(need, p, () => { People(); Sum(); })); Ui.Place(((Image)b.targetGraphic).rectTransform, Vector2.zero, Mid, at, new Vector2(170, 196)); AirText(b.transform, "+", 80, Color.white, new Vector2(85, 118), new Vector2(120, 100)); AirText(b.transform, Airline.Roles[role], 19, Hud.Gold, new Vector2(85, 34), new Vector2(160, 30)); } }
                }
                bool busy = AirAway(p); string fly = busy ? "She's out on a trip" : null; var go = Hud.Pill(people, "Fly her yourself", fly == null ? Hud.Gold : new Color(1, 1, 1, 0.12f), fly == null ? Hud.Ink : Hud.Muted, 24, () => { if (AirAway(p)) { Toast("She's out on a trip."); return; } Hud.CloseModal(); SetWaypoint(p.At, p.Spec.Name + " " + p.tail); Hud.Say("She's on your map. Sit down up front and pick a flight.", Hud.Mint, 4); }); Ui.Place(((Image)go.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(790, 28), new Vector2(240, 56));
            }
            Tokens(); People(); Sum(); float due = 0; body.gameObject.AddComponent<AirEach>().Tick = () => { if (Time.unscaledTime < due || heldRoute != null) return; due = Time.unscaledTime + 1; wheel.SetVerticesDirty(); };
        }
        Vector2 ghostAt;

        // ---------- The people ----------

        static readonly string[] RoleHex = { "#2D6CDF", "#C2477F", "#E8742A", "#2A9D8F" };
        /// A face with a ring that says how they're feeling, bars for how good they are, and a yawn when they're worn out.
        void HandCard(Transform on, Vector2 at, AirHand h, Action tap)
        {
            var b = Hud.Pill(on, "", new Color(1, 1, 1, 0.10f), Color.white, 20, tap); Ui.Place(((Image)b.targetGraphic).rectTransform, Vector2.zero, Mid, at, new Vector2(170, 196)); var c = b.transform; var mood = Color.Lerp(RouteBad, Hud.Mint, Mathf.InverseLerp(25, 75, h.mood)); AirSheet.Make("Ring", c, k => { k.Slice(new Vector2(85, 126), 52, 59, 0, 360, new Color(1, 1, 1, 0.12f)); k.Slice(new Vector2(85, 126), 52, 59, 0, 360 * h.mood / 100, mood); for (int i = 0; i < 10; i++) k.Box(new Vector2(31 + i * 12, 16), new Vector2(9, 9), 0, i < Mathf.RoundToInt(h.skill) ? Hud.Gold : new Color(1, 1, 1, 0.14f)); });
            NameFace(c, new Vector2(37, -22), 96, h.name, h.look, RoleHex[h.role]); var t = AirText(c, h.First, 21, Color.white, new Vector2(85, 50), new Vector2(160, 28)); Hud.Fit(t, 12); AirText(c, h.course > 0 ? "In the simulator" : h.off > Air.A.clock ? "Day off" : Airline.Roles[h.role], 15, Hud.Muted, new Vector2(85, 31), new Vector2(160, 20), TextAnchor.MiddleCenter, false); if (h.tired > 60) AirIcon(c, "sleeping-face", new Vector2(138, 166), 40);
        }

        void HandDial(AirHand h, Action done)
        {
            var items = new List<RadialDial.Item>(); int cost = Air.CourseCost(h); double days = Math.Max(1, Math.Ceiling((h.off - Air.A.clock) / 1440.0)); bool off = h.off > Air.A.clock;
            items.Add(new RadialDial.Item { Label = h.role == 0 ? "Simulator" : "A class", Sub = off ? "They're away right now." : h.role == 0 ? "Hours of everything going wrong, safely. They come back better." : "They come back better at it, and happier.", Icon = "graduation-cap", Tag = Dollars(cost), Enabled = !off && Funds >= cost && h.skill < 9.8f, Pick = () => { Spend(cost, h.First + "'s training"); Air.Train(h); done(); } });
            int more = Mathf.RoundToInt(Mathf.Max(h.wage * 1.1f, h.ask) / 10) * 10; items.Add(new RadialDial.Item { Label = "A raise", Sub = "From " + Dollars(h.wage) + " to " + Dollars(more) + " a day.", Icon = "money-bag", Pick = () => { h.wage = more; h.mood = Mathf.Min(100, h.mood + 14); done(); } });
            items.Add(new RadialDial.Item { Label = "A day off", Sub = h.tired > 60 ? "They need it." : "Paid. Somebody else has to cover.", Icon = "bed", Enabled = !off, Pick = () => { h.off = Air.A.clock + 1440; h.tired = 0; h.mood = Mathf.Min(100, h.mood + 12); done(); } });
            if (h.role <= 1 && Save.planes.Count > 1) items.Add(new RadialDial.Item { Label = "Another plane", Sub = "Move them to a different crew.", Icon = "airplane", Pick = () => { var l = new List<RadialDial.Item>(); foreach (var p in Save.planes) { var own = p; if (l.Count < 8 && own.tail != h.plane && (h.role == 0 || Air.NeedsCabin(p.Spec))) l.Add(new RadialDial.Item { Label = p.nick != "" ? p.nick : p.Spec.Name, Sub = p.tail, Icon = "airplane", Pick = () => { h.plane = own.tail; done(); } }); } if (l.Count > 0) Hud.OpenDial("Where to?", l, new RadialDial.Options { Icon = "airplane" }); } });
            items.Add(new RadialDial.Item { Label = "Let them go", Sub = h.friend != "" ? h.friend.Split(' ')[0] + " won't like it." : "They'll have another job by Friday.", Icon = "waving-hand", Pick = () => { Air.Drop(h); done(); } });
            var plane = Save.planes.Find(p => p.tail == h.plane); string about = Airline.Quirks[h.quirk] + "." + (h.friend != "" ? " Good friends with " + h.friend.Split(' ')[0] + "." : "") + (h.foe != "" ? " Can't stand " + h.foe.Split(' ')[0] + "." : "") + " " + h.flights + (h.flights == 1 ? " flight" : " flights") + ". " + Dollars(h.wage) + " a day." + (plane != null ? " Flies on " + plane.tail + "." : ""); Hud.OpenDial(h.name, items, new RadialDial.Options { Icon = h.role == 0 ? "airplane" : h.role == 1 ? "cup-with-straw" : h.role == 2 ? "wrench" : "admission-tickets", Text = about, Confirm = true });
        }

        /// Who'd like the job. Idle hands you already have come first.
        void HireDial(int role, OwnedPlane p, Action done)
        {
            Air.Applicants(true); var items = new List<RadialDial.Item>(); void Add(AirHand h, bool mine) { if (items.Count >= 7) return; items.Add(new RadialDial.Item { Label = h.name, Sub = Airline.Quirks[h.quirk] + ". " + (h.skill < 4 ? "New to it." : h.skill < 6.5f ? "Knows the job." : h.skill < 8.5f ? "Very good." : "One of the best there is."), Tag = Dollars(h.wage) + " a day", Model = t => { var a = Avatar.Spawn(t, h.look % 2 == 0 ? "Suit_Male" : "Suit_Female", h.look % 5, h.look / 7 % 6, 1, 0, h.name); return a.gameObject; }, ModelKey = "airhire" + h.look % 70, Pick = () => { Air.Hire(h, p); Sfx("ui_maximize_003", 0.4f); if (!Shooting) Save.Write(); done(); } }); }
            if (p != null) foreach (var c in Air.A.crew) if (c.role == role && c.plane == "") Add(c, true); foreach (var h in Air.A.asking) if (h.role == role) Add(h, false); if (items.Count == 0) { Toast("Nobody's asking right now. Try tomorrow."); return; } Hud.OpenDial("Hire: " + Airline.Roles[role].ToLower(), items, new RadialDial.Options { Icon = "handshake", Confirm = true });
        }

        void OpenAirCrew()
        {
            var card = Hud.OpenModal("Your crew", AirPage2, out var body); AirBody(body); int wages = 0; foreach (var c in Air.A.crew) wages += c.wage; var pay = AirText(card, wages == 0 ? "" : Dollars(wages) + " a day in pay", 24, Hud.Muted, new Vector2(1250, 752), new Vector2(500, 40), TextAnchor.MiddleRight, false);
            for (int half = 0; half < 2; half++) for (int side = 0; side < 2; side++)
            {
                int role = half * 2 + side; var box = Ui.Rect("Role", body); Ui.Place(box, Vector2.zero, Vector2.zero, new Vector2(side * 824, 350 - half * 345), new Vector2(808, 330)); var bg = AirPanel(box, new Color(1, 1, 1, 0.05f), new Vector2(404, 165), new Vector2(808, 330)); AirText(box, new[] { "Pilots", "Cabin crew", "Mechanics", "Gate staff" }[role], 27, Color.white, new Vector2(180, 294), new Vector2(320, 40), TextAnchor.MiddleLeft); AirText(box, new[] { "They fly your planes", "The smile in the back", "Cheaper flights, fewer delays", "Shorter lines, on-time doors" }[role], 19, Hud.Muted, new Vector2(560, 294), new Vector2(460, 30), TextAnchor.MiddleRight, false);
                var hold = Ui.Rect("Hold", box); Ui.Place(hold, Vector2.zero, Vector2.zero, new Vector2(12, 14), new Vector2(784, 240)); AirStrip(hold, new Vector2(784, 240), out var row); float x = 92; { int need = role; var b = Hud.Pill(row, "", new Color(0.24f, 0.86f, 0.59f, 0.22f), Color.white, 24, () => HireDial(need, null, OpenAirCrew)); Ui.Place(((Image)b.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(x, 120), new Vector2(170, 196)); AirText(b.transform, "+", 86, Hud.Mint, new Vector2(85, 118), new Vector2(120, 100)); AirText(b.transform, "Hire", 24, Hud.Mint, new Vector2(85, 40), new Vector2(160, 32)); x += 182; }
                foreach (var h0 in Air.A.crew) { var h = h0; if (h.role != role) continue; HandCard(row, new Vector2(x, 120), h, () => HandDial(h, () => { Hud.Back = OpenAirMap; OpenAirCrew(); })); x += 182; } row.sizeDelta = new Vector2(x, 0);
            }
        }

        // ---------- The wall in the operations room ----------

        Transform airWall; Mesh airWallRoutes; string airWallFor; readonly List<(OwnedPlane p, Transform t)> airWallPlanes = new List<(OwnedPlane, Transform)>(); float airWallDue;
        /// Fills the big screen upstairs with the same map: land, your routes, and a light for every plane that's up.
        void AirWallTick()
        {
            var on = AirYard.Wall; if (on == null) { airWall = null; return; } const float W = 13.6f, H = 3.6f, S = W / 360, Low = -30; Vector3 At(Vector2 f, float l) => new Vector3(-(f.x * S), Mathf.Clamp((f.y - Low) * S - H / 2, -H / 2, H / 2), l);
            if (airWall != on)
            {
                airWall = on; airWallFor = null; airWallPlanes.Clear(); if (!AirWorld.Load()) return; var m = new Mesh { name = Kit.KitMesh, indexFormat = UnityEngine.Rendering.IndexFormat.UInt16 }; var v = new Vector3[AirWorld.Land.Length]; for (int i = 0; i < v.Length; i++) v[i] = At(AirWorld.Land[i], 0.076f); m.vertices = v; var tris = (int[])AirWorld.LandTris.Clone(); for (int i = 0; i + 2 < tris.Length; i += 3) { var a = v[tris[i]]; var b = v[tris[i + 1]]; var c = v[tris[i + 2]]; if (Vector3.Cross(b - a, c - a).z < 0) (tris[i + 1], tris[i + 2]) = (tris[i + 2], tris[i + 1]); } m.triangles = tris; m.RecalculateNormals(); m.RecalculateBounds(); m.UploadMeshData(true); Lay("Land", m, "#2F6E9E");
            }
            if (Time.unscaledTime > airWallDue)
            {
                airWallDue = Time.unscaledTime + 1; string key = ""; foreach (var r in Air.A.routes) key += r.id + (Air.Daily(r.id) > 0 ? "+" : "-"); foreach (var p in Save.planes) key += p.tail; if (key != airWallFor)
                {
                    airWallFor = key; for (int i = on.childCount - 1; i >= 0; i--) { var c = on.GetChild(i); if (c.name == "Land") continue; foreach (var f in c.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(c.gameObject); } airWallPlanes.Clear(); var k = new Kit();
                    foreach (var r in Air.A.routes) { var c = G(Air.Daily(r.id) > 0 ? RouteHex[r.id % RouteHex.Length] : "#8FA8BF"); Vector3 last = default; for (int i = 0; i <= 28; i++) { var p = At(AirWorld.Along(r.A, r.B, i / 28f), 0.09f); if (i > 0 && Mathf.Abs(p.x - last.x) < W / 2) k.Tube(c, last, p, 0.014f, 4, false); last = p; } } foreach (var p in AirWorld.Ports) k.Box(G(p.Home ? "#3DDC97" : "#FF7A2A"), At(p.At, 0.092f), V3(0.07f, 0.07f, 0.012f), Quaternion.Euler(0, 0, 45), Vector2.one * 0.5f, true, true); k.Build(on, "Routes", false, true);
                    foreach (var p in Save.planes) { var g = new GameObject("Up there").transform; g.SetParent(on, false); var d = new Kit(); d.Box(G("#FFFFFF"), Vector3.zero, V3(0.15f, 0.045f, 0.02f)); d.Box(G("#FFFFFF"), V3(0.01f, 0, 0), V3(0.04f, 0.16f, 0.02f)); d.Box(G("#FFFFFF"), V3(0.065f, 0, 0), V3(0.025f, 0.075f, 0.02f)); d.Build(g, "Plane", false, true); g.gameObject.SetActive(false); airWallPlanes.Add((p, g)); }
                }
            }
            foreach (var (p, t) in airWallPlanes) { bool up = p.trip != null && p.trip.route > 0; var r = up ? Air.Route(p.trip.route) : null; if (t.gameObject.activeSelf != (r != null)) t.gameObject.SetActive(r != null); if (r == null) continue; float u = TripAt(p.trip, out bool back); var a = At(AirWorld.Along(r.A, r.B, u), 0.1f); var b = At(AirWorld.Along(r.A, r.B, Mathf.Min(1, u + 0.02f)), 0.1f); var d = u > 0.97f ? a - At(AirWorld.Along(r.A, r.B, u - 0.02f), 0.1f) : b - a; if (back) d = -d; t.localPosition = a; if (d.sqrMagnitude > 1e-9f) t.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 180); }
            void Lay(string name, Mesh mesh, string hex) { var g = new GameObject(name); g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = G(hex); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        }
    }
}
