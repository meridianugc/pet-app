using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The new land on the phone's map: its flag, its regions one tap away, its place on the world page. The drawing itself is
    /// Resources/PocketPet/Maps/west.json, so all of it can be looked at from home (LandMap.cs).
    public partial class Life
    {
        /// The West is ten times home, so the map must come this many times closer to read a street.
        const float WestClose = 4.6f;

        /// Name, picture and the part of the world to show, in world metres.
        static readonly (string name, string pic, Rect r)[] WestRegions =
        {
            ("Santa Monica", "ferris-wheel", Rect.MinMaxRect(6120, -15725, 7760, -12820)), ("Malibu", "beach-with-umbrella", Rect.MinMaxRect(5400, -12600, 6900, -8500)),
            ("Los Angeles", "clapper-board", Rect.MinMaxRect(7510, -15090, 10340, -13230)), ("Desert", "desert", Rect.MinMaxRect(7360, -11550, 10640, -8350)),
            ("Mountains", "snow-capped-mountain", Rect.MinMaxRect(11610, -11180, 15780, -8720)), ("Texas", "barn", Rect.MinMaxRect(11160, -14830, 16160, -12370)),
        };
        readonly List<Text> mapRegions = new List<Text>();

        void FlyToRegion(int i)
        {
            var r = WestRegions[i].r; var v = mapPad.ViewSize; float z = Mathf.Min(v.x / r.width, (v.y - 90) / r.height) / mapBase;
            FlyTo(r.center + new Vector2(0, 40 / (mapBase * z)), z);
        }

        /// All of a region is in the picture (at the edge of the land the map stops, so it needn't sit in the middle).
        bool AllInView(Rect r) { var h = mapPad.ViewSize / 2 + Vector2.one * 6; foreach (var c in new[] { r.min, r.max }) { var v = W2V(c); if (Mathf.Abs(v.x) > h.x || Mathf.Abs(v.y) > h.y) return false; } return true; }

        /// The row of pictures over the map, one for each region, and their names on it.
        void BuildWestRegions(Transform frame)
        {
            mapRegions.Clear(); if (mapView != "west") return;
            for (int i = 0; i < WestRegions.Length; i++)
            {
                int k = i; var g = WestRegions[i]; IconButton(frame, 12 + i * 193, 12, 185, 58, g.pic, g.name, new Color(0.1f, 0.12f, 0.2f, 0.92f), Color.white, () => FlyToRegion(k), 20);
                var t = Ui.Label("Region", mapOverlay, g.name.ToUpperInvariant(), 34, Color.white, true); t.horizontalOverflow = HorizontalWrapMode.Overflow; t.raycastTarget = false;
                Ui.Place(t.rectTransform, Center, Center, Vector2.zero, new Vector2(400, 44)); var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.05f, 0.08f, 0.12f, 0.7f); o.effectDistance = new Vector2(2, -2); mapRegions.Add(t);
            }
        }

        /// From far off only the regions have names. True while that is so.
        bool WestRegionLabels(float ppm, Func<Vector2, bool> seen)
        {
            if (mapView != "west" || mapRegions.Count == 0) return false;
            bool far = ppm < 0.17f;
            for (int i = 0; i < mapRegions.Count; i++)
            {
                var v = W2V(WestRegions[i].r.center); bool on = far && seen(v); mapRegions[i].gameObject.SetActive(on); if (!on) continue;
                mapRegions[i].rectTransform.anchoredPosition = v; var sz = new Vector2(mapRegions[i].preferredWidth + 8, 40); labelBoxes.Add(new Rect(v - sz / 2, sz));
            }
            return far;
        }

        /// The white flag with the bear: a red star, a red foot, the bear on its patch of grass. `top` counts down from the top edge.
        static Color32 BearFlag(int x, int top, Color32 white, Color32 red, Color32 green)
        {
            if (top >= 33) return red;
            float sx = x - 11, sy = top - 8, a = Mathf.Atan2(sx, -sy), arm = Mathf.Abs(Mathf.Repeat(a * Mathf.Rad2Deg + 36, 72) - 36) / 36, far = Mathf.Sqrt(sx * sx + sy * sy);
            if (far < Mathf.Lerp(6, 2.4f, arm)) return red;
            bool Egg(float cx, float cy, float rx, float ry) { float u = (x - cx) / rx, w = (top - cy) / ry; return u * u + w * w < 1; }
            bool bear = Egg(33, 17, 12, 5.4f) || Egg(26, 15, 6, 5) || Egg(18.5f, 17, 5, 3.6f) || Egg(14.5f, 18.5f, 3, 1.9f) || Egg(20, 13, 1.7f, 1.7f);
            foreach (var (lx, to) in new[] { (24f, 27), (29.5f, 26), (37f, 26), (42f, 27) }) if (Mathf.Abs(x - lx) < 2.1f && top > 17 && top < to) bear = true;
            if (bear) return Shapes.Hex("#6B4327");
            return Egg(33, 27.5f, 19, 2.6f) ? green : white;
        }

        /// On the world page: the interstate that joins home to the West, because you drive there.
        void WestRoadLink(Transform sea, bool mine, float x, float y)
        {
            var road = Ui.Panel("Interstate", sea, Shapes.Hex("#6E7684"), false, 8f); road.raycastTarget = false; At(road.rectTransform, x, y, 34, 40);
            for (int i = 0; i < 2; i++) { var dash = Ui.Panel("Dash", road.transform, mine ? Hud.Mint : Hud.Gold, false, 8f); dash.raycastTarget = false; At(dash.rectTransform, 15, 7 + i * 16, 4, 11); }
            Pic(sea, "automobile", x + 40, y - 2, 42);
        }

        // ---------- The test ----------

        /// Tour "westmap": the whole land on the map from home, every region, a place picked, directions to the tunnel; then the same map from the pier.
        IEnumerator WestMapShots(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            int fails = 0; void Check(string what, bool ok, string more = "") { if (!ok) fails++; note((ok ? "PASS " : "FAIL ") + what + (more == "" ? "" : " (" + more + ")")); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); Save.minute = 10 * 60; Save.trip = ""; ClearWaypoint(false); You.Place(new Vector3(5.5f, 0, -8.5f), 180); yield return null;
            var file = LandMap.Of("west"); Check("the map file is there", file != null); if (file == null) yield break;
            Check("it has streets, buildings and places", file.streets.Count > 400 && file.paint.Length > 9000 && file.places.Count > 60, file.streets.Count + " names, " + file.paint.Length + " strips, " + file.places.Count + " places");
            OpenWorldMap(); yield return snap("w00-world", 1.2f);
            OpenMap(); yield return snap("w01-home-map-with-flags", 1.2f); Check("the map opens at home on home", mapView == "");
            var clock = System.Diagnostics.Stopwatch.StartNew(); OpenMap("west"); long ms = clock.ElapsedMilliseconds; yield return snap("w02-whole-land-from-home", 1.6f);
            Check("the whole land opens from home", mapView == "west" && mapWorld == file.area.R, ms + " ms"); Check("nothing of it is out of the picture at the widest", mapWorld.width * mapBase * mapPad.Zoom <= mapPad.ViewSize.x + 1 && mapWorld.height * mapBase * mapPad.Zoom <= mapPad.ViewSize.y + 1);
            foreach (var p in file.places) if (!mapWorld.Contains(p.At)) Check(p.name + " is on the map", false);
            for (int i = 0; i < WestRegions.Length; i++)
            {
                FlyToRegion(i); yield return snap("w1" + i + "-" + WestRegions[i].name.ToLowerInvariant().Replace(' ', '-'), 1.4f); int pins = mapPlaces.FindAll(p => p.Dot.gameObject.activeSelf).Count;
                Check(WestRegions[i].name + " comes up with one tap", pins >= 3 && AllInView(WestRegions[i].r), pins + " places in view");
            }
            foreach (var (name, file2) in new[] { ("Santa Monica Pier", "w20-pier-close"), ("Third Street Promenade", "w21-promenade-close"), ("Fort Worth Stockyards", "w22-stockyards-close"), ("Breckenridge", "w23-breckenridge-close") })
            {
                var pick = mapPlaces.Find(p => p.Name == name); Check(name + " has a pin", pick != null); if (pick == null) continue;
                ShowPicked(pick); FlyTo(pick.At, 4 * WestClose); yield return snap(file2, 1.4f); int streets = 0; foreach (var r in mapRoads) if (r.r.gameObject.activeSelf) streets++; Check("streets have names at " + name, streets > 0 || mapBase * mapPad.Zoom < 1.2f, streets + " in view");
            }
            FlyTo(new Vector2(6700, -14460), 10 * WestClose); yield return snap("w24-closest-zoom", 1.2f); Check("it zooms to the street", mapBase * mapPad.Zoom > 3, (mapBase * mapPad.Zoom).ToString("0.0") + " points a metre");
            // Directions from home lead to the tunnel.
            var far = file.places.Find(p => p.name == "Breckenridge"); TakeMeThere(far.name, "west", far.Stand, 0); yield return null;
            Check("directions from home lead to the I-10 tunnel", waypoint != null && Flat(waypoint.Value - RoadGate("")).magnitude < 20, waypoint == null ? "none" : waypointName); yield return snap("w30-way-to-the-tunnel", 1.5f);
            OpenMap(); yield return snap("w31-route-on-home-map", 1.4f); Hud.CloseModal(); mapPad = null;
            // And from inside it.
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { }
            Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; You.Place(West.W(0, West.PierY, -60), 270); for (int i = 0; i < 20; i++) yield return null;
            TripNext(); yield return null; Check("once through, they lead to the place itself", waypoint != null && Flat(waypoint.Value - far.Stand).magnitude < 30, waypoint == null ? "none" : waypointName);
            OpenMap(); yield return snap("w40-from-the-pier-with-route", 1.6f); Check("the map opens on you in the West", mapView == "west" && MeOnMap("west"));
            Check("a route is drawn all the way", mapRoute != null && mapRoute.Count > 8, mapRoute == null ? "none" : mapRoute.Count + " points");
            Save.trip = ""; ClearWaypoint(false); OpenMap(); yield return snap("w41-around-you", 1.4f);
            var spots = new HashSet<string>(); foreach (var (n, at, _) in land.Spots) { spots.Add(n); var there = file.places.Find(p => p.name == n); Check("the file has " + n + " in the right place", there != null && (there.At - Flat2(at)).magnitude < 2); }
            Hud.CloseModal(); mapPad = null; note(fails == 0 ? "ALL PASS" : fails + " FAILED");
        }
    }
}
