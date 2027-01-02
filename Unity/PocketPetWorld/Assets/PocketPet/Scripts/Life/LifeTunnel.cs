using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The tunnel line. From the station beside your vault a pod runs to every home you've given a stop,
    /// and to small stations around the map, each with its own way up to the street.
    ///
    /// There's one station. The pod really leaves it, runs down the tunnel, and in a dark stretch the name
    /// on the wall and the way it's running change over; then it glides in to where you're going.
    public partial class Life
    {
        class TunnelStop { public string Key, Name, Icon, Hex, Sub; public HomePlace Home; public float X, Z; }

        static readonly TunnelStop[] MapStops =
        {
            new TunnelStop { Key = "park", Name = "Maple Park", Icon = "national-park", Hex = "#2E8B57", Sub = "Main Street and Downtown on foot", X = -80, Z = -40 },
            new TunnelStop { Key = "row", Name = "Auto Row", Icon = "automobile", Hex = "#C8322B", Sub = "Row Motors and the car shops", X = 132, Z = -41 },
            new TunnelStop { Key = "city", Name = "Maple City", Icon = "cityscape", Hex = "#3B5BA5", Sub = "Downtown, the big city", X = 560, Z = -136 },
            new TunnelStop { Key = "air", Name = "Maple International", Icon = "airplane", Hex = "#1F5C73", Sub = "Terminal and long-term parking", X = 300, Z = 612 },
            new TunnelStop { Key = "beach", Name = "The Boardwalk", Icon = "ferris-wheel", Hex = "#E07A3E", Sub = "Palm Shores pier and rides", X = 180, Z = -640 },
            new TunnelStop { Key = "strip", Name = "The Strip", Icon = "night-with-stars", Hex = "#B0418E", Sub = "Palm Shores nightlife", X = 580, Z = -540 },
            new TunnelStop { Key = "harbor", Name = "The Harbor", Icon = "sailboat", Hex = "#1F8FB2", Sub = "Boats, yachts and seafood", X = 670, Z = -690 },
            new TunnelStop { Key = "track", Name = "Silver Bay Circuit", Icon = "racing-car", Hex = "#8D949F", Sub = "Grand Prix racing", X = 1230, Z = 540 },
            new TunnelStop { Key = "field", Name = "Eastgate Field", Icon = "airplane", Hex = "#6B8E4E", Sub = "Private airfield", X = 1700, Z = 650 },
            new TunnelStop { Key = "pine", Name = "Pinecrest", Icon = "snow-capped-mountain", Hex = "#4F6FA8", Sub = "Main Street in the mountains", X = -1270, Z = 300 },
        };

        /// The suit lab has a platform of its own, for whoever may go down there: from any home with a tunnel stop.
        static readonly TunnelStop LabStop = new TunnelStop { Key = "lab", Name = "The suit lab", Icon = "shield", Hex = "#B8622B", Sub = "Under the cliff", X = -146, Z = -725 };
        bool LabAhead => stopNow == LabStop && ShopIn != null && ShopIn == station;
        IEnumerator LabUp()
        {
            if (garageRide) yield break; for (float t = 0; (labRoom == null || !labRoom.Ready) && t < 8; t += Time.unscaledDeltaTime) yield return null; if (!LabAhead || garageRide) yield break;
            var p = Manor.At(4, -74.5f); p.y = 0; ExitVault(p); You.Place(p, 0); Lab.Put(Lab.Level.Below, p); Rig.Yaw = 0; Rig.Snap(); NameStop(StopOf(Under));
        }

        TunnelStop stopNow; Thing kioskHere; GameObject kioskGo; string kioskKey = ""; readonly List<Rect> kioskSolids = new List<Rect>();
        readonly Dictionary<string, (Vector3 at, float yaw)?> kioskSites = new Dictionary<string, (Vector3, float)?>();
        bool tunnelWanted; float kioskLook;
        bool StationIsHome => (stopNow == null || stopNow.Home != null) && HasUp(Under, UpTunnel);

        static TunnelStop StopOf(HomePlace h) => new TunnelStop { Key = "home:" + h.Key, Name = h.Name, Icon = HomeIcon(h), Hex = h.Kind == "maple" ? "#1F5C73" : h.Kind == "beach" ? "#1F8FB2" : h.Kind == "cabin" ? "#5B7A4E" : h.Kind == "italy" ? "#A2452F" : h.Kind == "sweden" ? "#2E5E8C" : h.Kind == "euro" ? "#3D5A80" : h.Kind == "west" ? "#C9743A" : "#6A4FA0", Home = h };
        static string HomeIcon(HomePlace h) => h.Kind == "built" ? "building-construction" : h.Kind == "maple" ? "house-with-garden" : h.Kind == "villa" ? "house" : h.Kind == "cottage" ? "seedling" : h.Kind == "tower" ? "cityscape" : h.Kind == "beach" ? "beach-with-umbrella" : h.Kind == "cabin" ? "snow-capped-mountain" : h.Kind == "italy" ? "grapes" : h.Kind == "euro" ? "cityscape" : h.Kind == "west" ? "person-surfing" : "snowflake";

        void WireStation()
        {
            stationUp = true;
            foreach (var g in Vault.EarthLeft) if (g != null) g.SetActive(false);
            station.PodThing.Add(new Act { Name = "Ride the tunnel", Minutes = 0, OnDone = l => l.OpenTunnelStops() });
            station.Exit.Add(new Act { Name = "Go into the vault", Minutes = 0, Door = true, Blocked = s => StationIsHome ? null : "This one's shut. It only opens at your homes", OnDone = l => l.CrossBack(l.Vault.O + new Vector3(1.6f, 0, Workplace.StationDoorAt), 90) });
            station.StationStairs.Add(new Act { Name = "Take the stairs up", Minutes = 0, OnDone = l => l.TunnelUp() });
            NameStop(stopNow ?? StopOf(Under));
        }

        void NameStop(TunnelStop s) { stopNow = s; if (station != null && !station.Unfinished) station.NameStation(s.Name.ToUpperInvariant(), s.Hex, s.Home != null); }

        void FinishStation()
        {
            if (station == null) station = Workplace.Build(transform, "station", StationAt, true);
            if (station.Unfinished) station.FinishBuilding();
            if (!stationUp) WireStation();
        }

        /// From the vault to the platform.
        void CrossIntoStation()
        {
            if (!stationUp) { tunnelWanted = true; return; }      // as soon as it's there
            NameStop(StopOf(Under));
            CrossTo(station, station.O + new Vector3(station.W - 1.9f, 0, Workplace.StationDoorAt), 270);
            if (Save.First("tunnelline")) Toast("Your own tunnel. Tap the pod to pick a stop: your homes, and places all over the map.");
        }

        void OpenTunnelStops()
        {
            var items = new List<RadialDial.Item>(); string land = Abroad.Here != null ? Abroad.Here.Id : "";
            void Add(TunnelStop s, string sub, bool ok)
            {
                bool here = stopNow != null && stopNow.Key == s.Key;
                items.Add(new RadialDial.Item { Label = s.Name, Icon = s.Icon, Sub = here ? "You're here" : sub, Enabled = ok && !here, Current = here, Tint = Shapes.Hex(s.Hex), Pick = () => StartCoroutine(RidePod(s)) });
            }
            foreach (var h in Homes) if (OwnsHome(h) == 1 && h.Land == land) Add(StopOf(h), HasUp(h, UpTunnel) ? "Straight into the vault and up into the house" : "No stop here yet: add one in Home upgrades", HasUp(h, UpTunnel));
            if (land == "" && Lab.Yours) Add(LabStop, "Straight up into the lab under the cliff", true);
            if (land == "") foreach (var s in MapStops) Add(s, s.Sub, KioskSite(s) != null);
            Hud.OpenDial("Where to?", items, new RadialDial.Options { Icon = "railway-track", Confirm = false });
        }

        // ---------- The ride ----------

        IEnumerator RidePod(TunnelStop to)
        {
            if (garageRide || !stationUp || ShopIn != station) yield break;
            garageRide = true;
            var w = station; var cam = Rig.Cam.transform; bool mochi = Mochi.Indoors;
            Hud.CloseMenu(); You.ResetAll(); You.WalkTo(w.PodStand);
            for (float t = 0; You.Moving && t < 7; t += Time.deltaTime) yield return null;
            You.ResetAll(); You.Place(w.PodStand, 0);
            Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null;
            Vector3 c0 = cam.position; Quaternion r0 = cam.rotation;
            Vector3 podHome = w.PodStop; w.PodCar.position = podHome;
            // From the platform, looking along the glass at the pod.
            void Platform(out Vector3 at, out Quaternion look) { at = w.O + new Vector3(18.6f, 1.85f, 5.3f); look = Quaternion.LookRotation(w.PodCar.position + Vector3.up * 1.0f - at); }
            void Behind(float side, out Vector3 at, out Quaternion look) { at = w.PodCar.position + new Vector3(side * 5.0f, 1.55f, -0.25f); look = Quaternion.LookRotation(w.PodCar.position + Vector3.up * 1.15f - at); }
            void Window(float side, out Vector3 at, out Quaternion look) { at = w.PodCar.position + new Vector3(side * 0.9f, 1.6f, -1.62f); look = Quaternion.LookRotation(w.PodSeat.position + Vector3.up * 0.72f - at); }
            void Sit() { You.transform.SetPositionAndRotation(w.PodSeat.position + Vector3.up * (Sim.SitLift - 0.14f), w.PodSeat.rotation); }
            Sfx("ui_open_002", 0.4f);
            yield return Glide(0.8f, k => { w.PodDoors(k); Platform(out var at, out var look); cam.SetPositionAndRotation(Vector3.Lerp(c0, at, k), Quaternion.Slerp(r0, look, k)); });
            Vector3 step = w.PodStand, seat = w.PodSeat.position;
            You.Look.Play("walk", true, true);
            yield return Glide(1.0f, k => { var p = Vector3.Lerp(step, new Vector3(seat.x, 0.5f, seat.z - 0.5f), k); p.y = 0.5f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.35f, 0.7f, k)); You.transform.position = p; });
            if (mochi) Mochi.Ride(w.PodCar);
            You.Look.Freeze("sitdown"); Sit();
            yield return Glide(0.7f, k => w.PodDoors(1 - k));
            Sfx("ui_close_002", 0.4f);

            // Away: the gate lifts, the pod gathers speed, and the camera follows it down the tunnel.
            const float Away = 35, Secs = 4.4f; Vector3 deep = w.PodDeep; c0 = cam.position; r0 = cam.rotation;
            for (float t = 0; t < Secs; t += Time.unscaledDeltaTime)
            {
                float u = t / Secs; w.StationGate(Mathf.Clamp01(t / 0.9f)); w.PodCar.position = podHome + Vector3.left * Away * u * u; Sit();
                Behind(1, out var at, out var look); float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.05f, 0.62f, u)); Platform(out var pa, out var pl);
                cam.SetPositionAndRotation(Vector3.Lerp(pa, at, k), Quaternion.Slerp(pl, look, k));
                yield return null;
            }
            float speed = 2 * Away / Secs; w.PodCar.position = deep;
            // Rings of light go by; the camera comes round to the window.
            for (float t = 0; t < 3.0f; t += Time.unscaledDeltaTime)
            {
                w.StationGate(1 - Mathf.Clamp01(t / 0.5f)); speed = Mathf.MoveTowards(speed, 34, 9 * Time.unscaledDeltaTime); w.ScrollRings(speed * Time.unscaledDeltaTime); Sit();
                float k = Mathf.SmoothStep(0, 1, t / 1.8f); Behind(1, out var a, out var la); Window(1, out var b, out var lb); var mid = Vector3.Lerp(a, b, k) + new Vector3(0, 0, -0.35f * Mathf.Sin(k * Mathf.PI));
                cam.SetPositionAndRotation(mid, Quaternion.Slerp(la, lb, k)); yield return null;
            }
            // A dark stretch, and then the lights of the next station's end of the tunnel.
            w.TunnelDark(true); if (to.Home != null) Save.underHome = to.Home.Kind == "maple" ? "" : to.Home.Key; NameStop(to);
            for (float t = 0; t < 0.8f; t += Time.unscaledDeltaTime) { Sit(); Window(Mathf.Lerp(1, -1, Mathf.SmoothStep(0, 1, t / 0.8f)), out var b, out var lb); cam.SetPositionAndRotation(b, lb); yield return null; }
            w.TunnelDark(false);
            float slow = 2 * Away / Secs;
            for (float t = 0; t < 2.6f; t += Time.unscaledDeltaTime)
            {
                speed = Mathf.Lerp(34, slow, Mathf.SmoothStep(0, 1, t / 2.6f)); w.ScrollRings(-speed * Time.unscaledDeltaTime); w.StationGate(Mathf.Clamp01((t - 1.7f) / 0.9f)); Sit();
                float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.7f, 2.4f, t)); Window(-1, out var a, out var la); Behind(-1, out var b, out var lb); cam.SetPositionAndRotation(Vector3.Lerp(a, b, k), Quaternion.Slerp(la, lb, k)); yield return null;
            }
            for (float t = 0; t < Secs; t += Time.unscaledDeltaTime)
            {
                float u = 1 - t / Secs; w.PodCar.position = podHome + Vector3.left * Away * u * u; Sit();
                Behind(-1, out var at, out var look); Platform(out var pa, out var pl); float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f, 0.98f, t / Secs));
                cam.SetPositionAndRotation(Vector3.Lerp(at, pa, k), Quaternion.Slerp(look, pl, k)); yield return null;
            }
            w.PodCar.position = podHome; Sit(); Sfx("ui_confirmation_002", 0.4f);
            yield return Glide(0.7f, k => { w.PodDoors(k); w.StationGate(1 - k); });
            You.Look.Play("walk", true, true); You.transform.rotation = Quaternion.Euler(0, 180, 0);
            Vector3 up = new Vector3(seat.x, 0.5f, seat.z - 0.5f);
            yield return Glide(1.0f, k => { var p = Vector3.Lerp(up, step, k); p.y = 0.5f * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.3f, 0.65f, k))); You.transform.position = p; });
            You.Look.Play("idle", true, true);
            garageRide = false;
            CrossTo(w, step, 180, true);
            if (mochi) { Mochi.GoInside(w.Grid, step + new Vector3(1.0f, 0, -0.6f)); MochiAway = false; }
            StartCoroutine(Glide(0.8f, k => { if (station == w && !garageRide) w.PodDoors(1 - k); }));
            Toast(to.Name + ". " + (to.Home != null ? "The door to your vault is on the right, the stairs up to the house on the left." : to == LabStop ? "The stairs on the left go up into the lab." : "The stairs on the left go up to the street."));
        }

        /// Up the stairs: into the house at a home, out of the little station at a stop on the map.
        void TunnelUp()
        {
            var s = stopNow;
            if (s == null || s.Home != null) { SurfaceHome(false); return; }
            if (s == LabStop) { StartCoroutine(LabUp()); return; }
            var site = KioskSite(s); if (site == null) { SurfaceHome(false); return; }
            RaiseKiosk(s);
            StepOutside(kioskHere.Stand, kioskHere.Face + 180);
        }

        // ---------- The little stations on the map ----------

        /// Found by the search below and checked in pictures: searching takes a second or two, so it's written down.
        static readonly Dictionary<string, (float x, float z, float yaw)> KioskSpots = new Dictionary<string, (float, float, float)>
        {
            ["park"] = (-54.0f, -48.5f, 270f), ["row"] = (155.0f, -42.0f, 270f), ["city"] = (560.5f, -153.5f, 0f),
            ["air"] = (312.5f, 582.5f, 0f), ["beach"] = (180.5f, -632.0f, 0f), ["strip"] = (588.0f, -532.0f, 0f),
            ["harbor"] = (670.5f, -647.5f, 180f), ["track"] = (1238.0f, 495.5f, 90f), ["field"] = (1709.5f, 658.0f, 0f),
            ["pine"] = (-1277.0f, 326.0f, 270f),
        };

        (Vector3 at, float yaw)? KioskSite(TunnelStop s)
        {
            if (kioskSites.TryGetValue(s.Key, out var known)) return known;
            if (KioskSpots.TryGetValue(s.Key, out var by)) { (Vector3, float)? set = (new Vector3(by.x, FloorUnder(by.x, by.z, by.yaw, out _), by.z), by.yaw); kioskSites[s.Key] = set; return set; }
            var c = new Vector3(s.X, 0, s.Z); var walls = new List<Rect>(); const float reach = 46; var zone = new Rect(c.x - reach - 12, c.z - reach - 12, reach * 2 + 24, reach * 2 + 24);
            foreach (var list in new[] { Town.Solids, Car.Solids, Town.Parking }) foreach (var r in list) if (r.Overlaps(zone)) walls.Add(r);
            bool Hit(Rect r) { foreach (var w in walls) if (w.Overlaps(r)) return true; return false; }
            walls.AddRange(Upright(zone));
            var stands = new List<Vector2>(); foreach (var t in FindObjectsOfType<Thing>()) { var p = new Vector2(t.Stand.x, t.Stand.z); if (zone.Contains(p)) stands.Add(p); }
            (Vector3, float)? best = null; float score = float.MaxValue;
            for (float x = -reach; x <= reach; x += 1.5f) for (float z = -reach; z <= reach; z += 1.5f) for (int q = 0; q < 4; q++)
                    {
                        float away = Mathf.Sqrt(x * x + z * z), v = away * 0.5f; if (v >= score) continue;
                        float yaw = q * 90; bool side = q % 2 == 1; float w = side ? 2.9f : 2.2f, d = side ? 2.2f : 2.9f, cx = c.x + x, cz = c.z + z; var f = Quaternion.Euler(0, yaw, 0) * Vector3.back;
                        if (Hit(new Rect(cx - w, cz - d, w * 2, d * 2)) || Hit(new Rect(cx + f.x * 4.4f - 1.6f, cz + f.z * 4.4f - 1.6f, 3.2f, 3.2f))) continue;
                        bool ok = true; foreach (var s2 in stands) if ((s2 - new Vector2(cx, cz)).sqrMagnitude < 14) { ok = false; break; }
                        for (int i = -1; i <= 1 && ok; i++) for (int j = -1; j <= 1 && ok; j++) { var p = new Vector3(cx + i * w, 0, cz + j * d); ok = !Town.OnRoad(p) && Town.Walkable(p); }
                        if (!ok || !Town.Walkable(new Vector3(cx, 0, cz) + f * 4.4f)) continue;
                        // Facing a road is best: that's where the sidewalk is.
                        float road = 14; for (float a = 3.5f; a < 14; a += 1) if (Town.OnRoad(new Vector3(cx, 0, cz) + f * a)) { road = a; break; }
                        v += road * 2; if (v >= score) continue;
                        float y = FloorUnder(cx, cz, yaw, out float rough); v += rough * 20; if (rough > 1.2f || v >= score) continue;
                        score = v; best = (new Vector3(cx, y, cz), yaw);
                    }
            kioskSites[s.Key] = best;
            if (best == null) Debug.LogWarning("No tunnel stop spot at " + s.Key);
            return best;
        }

        void RaiseKiosk(TunnelStop s)
        {
            if (kioskGo != null && kioskKey == s.Key) return;
            LowerKiosk();
            var site = KioskSite(s); if (site == null) return;
            var (at, yaw) = site.Value; kioskKey = s.Key;
            var root = new GameObject("Tunnel stop " + s.Name).transform; root.SetParent(Town.transform, false); root.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); kioskGo = root.gameObject;
            KioskLook(root, s, yaw); Meadow.Learn(root);
            void Solid(float x0, float x1, float z0, float z1)
            {
                Vector3 a = root.TransformPoint(new Vector3(x0, 0, z0)), b = root.TransformPoint(new Vector3(x1, 0, z1)); var r = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
                kioskSolids.Add(r); Car.Solids.Add(r); Town.Solids.Add(r);
            }
            Solid(-1.9f, 1.9f, -1.7f, 2.6f);
            var go = new GameObject(s.Name + " tunnel stop"); go.transform.SetParent(root, false); go.transform.localPosition = new Vector3(0, 1.3f, -1.9f); var box = go.AddComponent<BoxCollider>(); box.size = new Vector3(2.6f, 2.6f, 0.8f);
            kioskHere = go.AddComponent<Thing>(); kioskHere.Id = "tunnelstop"; kioskHere.Title = "Tunnel stop  ·  " + s.Name; var st = root.TransformPoint(new Vector3(0, 0, -2.75f)); st.y = 0; kioskHere.Stand = kioskHere.Seat = st; kioskHere.Face = yaw;
            kioskHere.Add(new Act { Name = "Go down to the tunnel", Minutes = 0, Door = true, Blocked = x => x.wanted > 0 ? "Not with the police watching" : null, OnDone = l => l.DownKiosk(s) });
        }

        void LowerKiosk()
        {
            foreach (var r in kioskSolids) { Car.Solids.Remove(r); Town.Solids.Remove(r); }
            kioskSolids.Clear(); kioskKey = ""; kioskHere = null;
            if (kioskGo == null) return;
            foreach (var f in kioskGo.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh);
            Destroy(kioskGo); kioskGo = null;
        }

        void DownKiosk(TunnelStop s)
        {
            if (InCar) return;
            bool mochi = Mochi.Riding || (Mochi.transform.position - You.transform.position).magnitude < 14;
            FinishStation(); NameStop(s);
            if (mochi) Mochi.GoInside(station.Grid, station.StationStairs.Stand + new Vector3(0.8f, 0, 0.4f));
            CrossTo(station, station.StationStairs.Stand, 90, true);
        }

        void TunnelTick()
        {
            if (tunnelWanted && stationUp) { tunnelWanted = false; if (ShopIn == Vault) CrossIntoStation(); }
            if (ShopIn == null && !AtWork) tunnelWanted = false;
            if (!Save.tunnelLine || garageRide) return;
            kioskLook -= Time.unscaledDeltaTime; if (kioskLook > 0) return; kioskLook = 0.8f;
            if (Abroad.Here != null || Inside) return;
            var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position; TunnelStop near = null; float best = 230;
            foreach (var s in MapStops) { float d = Flat(new Vector3(s.X, 0, s.Z) - me).magnitude; if (s.Key == kioskKey) d -= 60; if (d < best) { best = d; near = s; } }
            if (near == null) { if (kioskGo != null) LowerKiosk(); }
            else if (near.Key != kioskKey) RaiseKiosk(near);
        }

        /// A small stone and glass station: a round-shouldered roof, a lit sign, white tile inside and stairs going down.
        void KioskLook(Transform root, TunnelStop s, float yaw)
        {
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            var stone = PocketPet.Surf.Get("ashlar", "#C9C4B8"); var tile = PocketPet.Surf.Get("tile", "#EEF1F2"); var dark = Shapes.Mat(Shapes.Hex("#1B1E24"), 0.5f); var steel = PocketPet.Surf.Get("brushed", "#8D949F"); var line = Shapes.Glow(Shapes.Hex(s.Hex)); var glow = Shapes.Glow(Shapes.Hex("#F2F8FF")); var black = Shapes.Mat(Shapes.Hex("#050608"), 0); var yellow = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f);
            const float w = 1.9f, z0 = -1.8f, z1 = 2.6f, h = 2.7f; var k = new Kit();
            k.Box(stone, V(0, -0.27f, (z0 + z1) / 2 - 0.2f), V(w * 2 + 0.5f, 0.6f, z1 - z0 + 0.9f));                                       // plinth
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(stone, V(e * w, 0.55f, (z0 + z1) / 2), V(0.22f, 1.1f, z1 - z0)); k.Box(tile, V(e * (w - 0.13f), 1.35f, (z0 + z1) / 2), V(0.03f, 2.7f, z1 - z0), 0, 0.5f, true, true); k.Box(stone, V(e * w, 2.45f, (z0 + z1) / 2), V(0.22f, 0.5f, z1 - z0), 0, 0.5f, true, true);
                for (int i = 0; i < 4; i++) k.Box(steel, V(e * w, 1.65f, z0 + 0.12f + i * (z1 - z0 - 0.24f) / 3), V(0.2f, 1.1f, 0.12f));
                k.Box(glow, V(e * (w + 0.02f), 1.65f, (z0 + z1) / 2), V(0.02f, 1.08f, z1 - z0 - 0.3f), 0, 0.5f, true, true); k.Box(stone, V(e * (w - 0.24f), 1.35f, z0), V(0.5f, 2.7f, 0.26f)); k.Tube(steel, V(e * 1.15f, 0.95f, z0 + 0.3f), V(e * 1.15f, 0.4f, z1 - 0.5f), 0.03f, 8);
            }
            k.Box(stone, V(0, 1.35f, z1), V(w * 2 + 0.22f, 2.7f, 0.22f)); k.Box(stone, V(0, h - 0.12f, z0), V(w * 2 + 0.22f, 0.26f, 0.26f), 0, 0.5f, true, true);
            // The way down: treads into the dark, a lit ceiling running down over them.
            for (int i = 0; i < 6; i++) { k.Box(steel, V(0, 0.045f, z0 + 0.7f + i * 0.33f), V(2.3f, 0.02f, 0.29f)); k.Box(yellow, V(0, 0.06f, z0 + 0.58f + i * 0.33f), V(2.3f, 0.006f, 0.04f)); }
            k.Box(black, V(0, 1.15f, z1 - 0.7f), V(2.5f, 2.2f, 0.06f)); foreach (int e in new[] { -1, 1 }) k.Box(tile, V(e * 1.5f, 1.35f, z1 - 0.74f), V(0.5f, 2.7f, 0.06f)); k.Box(tile, V(0, 2.47f, z1 - 0.74f), V(2.5f, 0.46f, 0.06f), 0, 0.5f, true, true);
            for (int i = 0; i < 7; i++) k.Box(Shapes.Mat(Shapes.Hex(i < 2 ? "#6E747E" : i < 4 ? "#454A52" : "#2A2D33"), 0.3f), V(0, 0.72f - i * 0.1f, z1 - 0.74f - 0.001f * i), V(2.2f - i * 0.06f, 0.05f, 0.03f));
            k.Box(glow, V(0, h - 0.27f, 0.2f), V(0.5f, 0.03f, 3.2f), 0, 0.5f, true, true);
            // Roof: a shallow arc of standing-seam metal with a line of light in the stop's color.
            const int N = 10; Vector3 Arc(int i, float z) { float a = Mathf.PI * (0.16f + 0.68f * i / N); return V(-Mathf.Cos(a) * 2.75f, h - 0.95f + Mathf.Sin(a) * 1.35f, z); }
            for (int i = 0; i < N; i++) { Vector3 a = Arc(i, z0 - 0.55f), b = Arc(i + 1, z0 - 0.55f), c = Arc(i + 1, z1 + 0.35f), d = Arc(i, z1 + 0.35f); k.Face(steel, a, d, c, b, new Vector2(0.5f, 0.5f)); k.Face(dark, a, b, c, d, new Vector2(0.5f, 0.5f)); k.Tube(dark, a, b, 0.05f, 6); k.Tube(dark, d, c, 0.05f, 6); k.Tube(line, a + V(0, -0.09f, 0.03f), b + V(0, -0.09f, 0.03f), 0.02f, 5); }
            k.Build(root, "Tunnel stop", true, true);
            Town.Sign(root.TransformPoint(V(0, h - 0.14f, z0 - 0.16f)), yaw, s.Name.ToUpperInvariant(), s.Hex, 2.9f, 0.4f, root);
            // A post with the line's mark, so you can spot it down the street.
            var p = new Kit(); p.Cyl(dark, V(-2.5f, -0.4f, z0 - 0.5f), 0.06f, 3.7f, 12); p.Box(dark, V(-2.5f, 3.3f, z0 - 0.5f), V(0.72f, 0.72f, 0.14f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { p.Box(line, V(-2.5f, 3.3f, z0 - 0.5f + e * 0.08f), V(0.56f, 0.12f, 0.02f), 0, 0.5f, true, true); p.Box(glow, V(-2.5f, 3.3f, z0 - 0.5f + e * 0.076f), V(0.4f, 0.4f, 0.01f), 0, 0.5f, true, true); }
            p.Build(root, "Stop post", true, true);
            var l = new GameObject("Stop light").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.localPosition = V(0, 2.2f, -0.6f); l.type = LightType.Point; l.range = 7; l.intensity = 1.3f; l.color = Shapes.Hex("#EAF4FF"); l.shadows = LightShadows.None;
        }
    }
}
