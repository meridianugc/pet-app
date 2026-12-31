using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Proof that every home does what Maple Lane does (OnlyShots "homesites", "homerooms", "warehouse",
    /// "homeride", "homeabroad"; pictures 1500-1599). Each writes homes-report.txt with a PASS or FAIL a line.
    public partial class Life
    {
        IEnumerator HomesShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0; string word = OnlyShots;
            void Write() => File.WriteAllText(Path.Combine(folder, "homes-report.txt"), (bad == 0 ? "ALL PASS\n" : bad + " FAILED\n") + log);
            void Note(string s) { log.AppendLine(s); Write(); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            void Heard(string text, string stack, LogType type) { if (type == LogType.Exception || type == LogType.Error) { bad++; Note("ERROR " + text.Split('\n')[0] + "  @ " + (stack ?? "").Split('\n')[0]); } }
            IEnumerator Play(float s) { float end = Time.unscaledTime + s; while (Time.unscaledTime < end) yield return null; for (int i = 0; i < 5; i++) yield return null; }
            IEnumerator Until(Func<bool> done, float most) { float end = Time.unscaledTime + most; while (!done() && Time.unscaledTime < end) yield return null; }
            void Look(Vector3 eye, Vector3 at, float fov = 62) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = at; Rig.Cam.fieldOfView = fov; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); }
            void Stand(Vector3 p) { p.y = 0; if (ShopIn != null) ExitVault(p); You.ResetAll(); You.Grid = null; You.Place(p, 0); }

            Application.logMessageReceived += Heard;
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            SetSpeed(1); CameraRig.ThirdPerson = true;
            Save.day = 8; Save.minute = 12.5f * 60; Save.money = 9000000; Save.wanted = 0; Save.dealOn = true; Save.permit = true;
            Save.gunRoom = true; Save.garage = 2; Save.villa = 1; Save.cottage = Mathf.Max(1, Save.cottage); R.apts = true;
            for (int i = 0; i < Save.beachHomes.Length; i++) Save.beachHomes[i] = 1;
            for (int i = 0; i < Save.pineCabins.Length; i++) Save.pineCabins[i] = 1;
            for (int i = 0; i < Save.italyHomes.Length; i++) Save.italyHomes[i] = 1;
            for (int i = 0; i < Save.swedenHomes.Length; i++) Save.swedenHomes[i] = 1;
            Save.guns = new List<int> { 0, 1 }; Save.gun = 0; Save.carClaimed = true;
            ApplyGarage(); ApplyGunRoom(); VaultWithHideout(); ApplyTunnel();
            int have = Homes.Count; Check("28 homes or more on the list", have >= 28, have + "");

            if (word == "homesites")
            {
                Note("Garage and tunnel stop spots, for the tables in the code:");
                foreach (var h in Homes)
                {
                    if (h.Kind == "maple" || h.Land != "") continue;
                    float t0 = Time.realtimeSinceStartup; var site = GarageSite(h); float ms = (Time.realtimeSinceStartup - t0) * 1000;
                    Check("garage at " + h.Name, site != null, site == null ? "nowhere to put it" : $"[\"{h.Key}\"] = ({site.Value.at.x:0.0}f, {site.Value.at.z:0.0}f, {site.Value.yaw:0}f), height {site.Value.at.y:0.00}, search {ms:0} ms");
                    if (site == null) continue;
                    GiveUp(h, UpGarage | UpVault | UpBook | UpTunnel); homeGaragesDirty = true;
                    var (at, yaw) = site.Value; var f = Quaternion.Euler(0, yaw, 0);
                    Stand(at + f * new Vector3(0, 0, -7)); RaiseGarage(h);
                    yield return Play(2.2f);
                    var eye = at + f * new Vector3(9, 0, -17); eye.y = Mathf.Max(GroundAt(eye.x, eye.z), at.y) + 5;
                    Look(eye, at + Vector3.up * 1.4f); yield return snap("15-" + h.Key, 1.2f);
                    Check("  room to stand at its door", Town.Walkable(homeGarages[h.Key].DoorThing.Stand));
                }
                Save.tunnelLine = true;
                foreach (var s in MapStops)
                {
                    float t0 = Time.realtimeSinceStartup; var site = KioskSite(s); float ms = (Time.realtimeSinceStartup - t0) * 1000;
                    Check("tunnel stop " + s.Name, site != null, site == null ? "nowhere to put it" : $"[\"{s.Key}\"] = ({site.Value.at.x:0.0}f, {site.Value.at.z:0.0}f, {site.Value.yaw:0}f), height {site.Value.at.y:0.00}, search {ms:0} ms");
                    if (site == null) continue;
                    var (at, yaw) = site.Value; var f = Quaternion.Euler(0, yaw, 0);
                    Stand(at + f * new Vector3(0, 0, -4.5f)); RaiseKiosk(s); yield return Play(2);
                    var eye = at + f * new Vector3(4.5f, 0, -9); eye.y = Mathf.Max(GroundAt(eye.x, eye.z), at.y) + 2.4f;
                    Look(eye, at + Vector3.up * 1.5f); yield return snap("16-stop-" + s.Key, 1.2f);
                }
            }
            else if (word == "homerooms")
            {
                Save.tunnelLine = true; foreach (var h in Homes) if (h.Kind != "maple") GiveUp(h, UpGarage | UpVault | UpBook | UpTunnel);
                Save.warehouse = 1; OpenHomeUps(Homes[1]); yield return snap("1500-upgrades", 1.5f); Hud.CloseModal();
                int maple = 0; foreach (var t in Home.Things) maple += t.Acts.Count; Note("Maple Lane has " + maple + " things to do");
                foreach (var key in new[] { "beach0", "beach3", "cabin0", "cabin4", "villa", "cottage", "tower", "beach5" })
                {
                    var h = HomeOf(key); if (!HomeDoor(h, out var door, out float face)) { Check(key + " door", false); continue; }
                    Stand(door); yield return Play(2);
                    if (h.Manor) Stand(ManorStairs);
                    else if (key == "villa") EnterVilla(false); else if (key == "cottage") EnterCottage(false); else if (key == "tower") EnterTower(1, 24); else EnterResidence(h);
                    yield return Play(2);
                    if (h.Manor)
                    {
                        Look(Polar(212, 28) + Vector3.up * 14.3f, Polar(212, 20.7f) + Vector3.up * 13.2f, 70); yield return snap("1501-manor-stairs", 1);
                        Look(Polar(313, 26.5f) + Vector3.up * 14.0f, Polar(328, 21) + Vector3.up * 12.8f, 74); yield return snap("1501-manor-bedroom", 1);
                        Look(Polar(316, 25.5f) + Vector3.up * 14.0f, Polar(330, 26.2f) + Vector3.up * 12.9f, 74); yield return snap("1501-manor-bath", 1);
                        foreach (var id in new[] { "basement", "hidebook", "computer", "manorbed", "manorsofa", "manordresser", "manorshower", "manortoilet" }) { Thing t = null; foreach (var x in FindObjectsOfType<Thing>()) if (x.Id == id && Manor.In(x.Stand)) t = x; Check("manor " + id, t != null && !Manor.Blocked(new Vector2(t.Stand.x, t.Stand.z)), t == null ? "missing" : t.Acts.Count + " acts"); }
                    }
                    else
                    {
                        yield return snap("1502-" + key + "-eyes", 1);
                        var w = ShopIn; if (w == null) { Check(key + " inside", false); continue; }
                        Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = w.Center; Rig.Pitch = 58; Rig.Yaw = 0; Rig.Distance = 22; Rig.Snap(); yield return snap("1502-" + key + "-above", 1);
                        var down = w.Things.Find(t => t.Id == "basement"); var book = w.Things.Find(t => t.Id == "hidebook");
                        Check(key + " stairs and bookcase", down != null && book != null && w.Grid.Walkable(HouseGrid.ToCell(down.Stand)) && w.Grid.Walkable(HouseGrid.ToCell(book.Stand)));
                        if (down != null) { var fwd = Quaternion.Euler(0, down.Face, 0) * Vector3.forward; Look(down.Stand - fwd * 2.2f + Vector3.up * 1.7f, down.Stand + fwd * 1.5f + Vector3.up * 1.2f, 70); yield return snap("1502-" + key + "-stairs", 1); }
                        if (book != null) { var fwd = Quaternion.Euler(0, book.Face, 0) * Vector3.forward; Look(book.Stand - fwd * 1.6f + Vector3.up * 1.7f, book.Stand + fwd * 1.3f + Vector3.up * 1.1f, 70); yield return snap("1502-" + key + "-bookcase", 1); }
                        foreach (var id in new[] { "mail", "bowl" }) { var t = w.Things.Find(x => x.Id == id); if (t == null) { Check(key + " " + id, id == "bowl" && key == "tower"); continue; } Check(key + " " + id, t.Acts.Count > 0 && w.Grid.Walkable(HouseGrid.ToCell(t.Stand))); var to = t.transform.position + Vector3.up * (id == "mail" ? 1.3f : 0.1f); Look(t.Stand + (t.Stand - t.transform.position).normalized * 0.7f + Vector3.up * 1.7f, new Vector3(to.x, to.y, to.z), 60); yield return snap("1502-" + key + "-" + id, 1); }
                        if (key == "tower") { Look(w.O + new Vector3(20.6f, 1.8f, 6.5f), w.O + new Vector3(26.5f, 0.7f, 6.3f), 78); yield return snap("1502-tower-bath", 1); Look(w.O + new Vector3(8.4f, 1.9f, 8.2f), w.O + new Vector3(4.6f, 0.6f, 2.6f), 74); yield return snap("1502-tower-living", 1); foreach (var id in new[] { "armchair", "radio", "mat", "shower", "tub", "toilet", "bsink" }) { var t = w.Things.Find(x => x.Id == id); Check("tower " + id, t != null && t.Acts.Count > 0 && w.Grid.Walkable(HouseGrid.ToCell(t.Stand))); } }
                        var names = new HashSet<string>(); foreach (var t in homeGarages.Values) if (t.Root != null) foreach (var x in t.Root.GetComponentsInChildren<Thing>()) foreach (var a in x.Acts) names.Add(a.Name); foreach (var t in Mochi.Spot.Acts) names.Add(t.Name); foreach (var t in w.Things) foreach (var a in t.Acts) names.Add(a.Name);
                        var missing = new List<string>(); foreach (var t in Home.Things) foreach (var a in t.Acts) if (!a.Hidden && !names.Contains(a.Name) && a.Name != "Bring a car up" && a.Name != "Send the car down") missing.Add(t.Id + ": " + a.Name);
                        Note($"      {key}: {names.Count} things to do, not here: {(missing.Count == 0 ? "nothing" : string.Join(", ", missing))}");
                    }
                    Check(key + " down is open", DownBlocked(h) == null, DownBlocked(h) ?? "");
                    DownFrom(h); yield return Play(1.5f); Check(key + " to the vault", ShopIn == Vault && Under == h);
                    SurfaceHome(false); yield return Play(1.5f);
                    bool there = h.Manor ? ShopIn == null && Manor.In(You.transform.position) : ShopIn != null && ShopIn.Things.Exists(t => t.Id == "basement"); Check(key + " back up the stairs", there);
                    yield return snap("1503-" + key + "-back-up", 0.6f);
                    BookFrom(h); yield return Play(1); Check(key + " to the hideout", ShopIn == SecretRoom); SurfaceHome(true); yield return Play(1);
                    Check(key + " back from the hideout", h.Manor ? ShopIn == null : ShopIn != null && ShopIn != SecretRoom);
                    if (InTower) LeaveTower(); if (ShopIn != null) { if (InVilla) LeaveVilla(); else if (InCottage) LeaveCottage(); else LeaveResidence(); }
                    yield return Play(1);
                }
            }
            else if (word == "warehouse")
            {
                Save.tunnelLine = true; Save.warehouse = 7; Save.fleet.Clear();
                var rnd = new System.Random(4); string[] paints = { "#B3202A", "#1F3E7A", "#E8E6E0", "#15171C", "#D98A1E", "#2F6B46", "#8D949F", "#5B2E7A" };
                for (int i = 0; i < 3 + Workplace.WareLayout.Count; i++) { int m = 3 + i * 7 % (Car.Lineup.Length - 3); Save.fleet.Add(new OwnedCar { model = m, paint = i % 3 == 0 ? Car.Lineup[m].Paint : paints[rnd.Next(paints.Length)], slot = i < 3 ? 0 : i - 2 }); }
                RefreshFleet(); Stand(Home.GaragePanelStand); yield return Play(1); DownFrom(Homes[0]);
                yield return snap("1510-vault", 2);
                // Between the sofa and the coffee table: open to walk, both pieces solid.
                {
                    var g = Vault.Grid; bool At(float x, float z) => g.Walkable(HouseGrid.ToCell(Vault.O + new Vector3(x, 0, z))); bool open = true; for (float x = 12.2f; x < 16.8f; x += 0.3f) open &= At(x, 1.5f);
                    Check("vault: gap by the sofa is open", open); Check("vault: sofa and table are solid", !At(14.2f, 0.6f) && !At(14.2f, 2.6f));
                    Look(Vault.O + new Vector3(12.0f, 2.6f, 5.0f), Vault.O + new Vector3(14.4f, 0.3f, 1.2f), 70); yield return snap("1510-vault-sofa", 1);
                    Look(Vault.O + new Vector3(13.2f, 1.8f, 5.2f), Vault.O + new Vector3(13.2f, 2.0f, Vault.D), 84); yield return snap("1510-vault-bays", 1);
                }
                yield return Until(() => warehouseUp && stationUp, 90); Check("warehouse and station up", warehouseUp && stationUp); if (!warehouseUp) { Write(); yield break; }
                Note($"longest single piece: warehouse {warehouse.LongestPiece:0} ms, station {(station != null ? station.LongestPiece : 0):0} ms");
                You.Place(Vault.O + new Vector3(Workplace.WareDoorAt, 0, Vault.D - 2.4f), 0); yield return Until(() => Vault.WareDoorOpen >= 1, 6); yield return snap("1511-vault-doors-open", 0.5f);
                CrossIntoWarehouse(); yield return Until(() => warePending.Count == 0, 90); Check("every car stands", wareCars.Count == Workplace.WareLayout.Count, wareCars.Count + " of " + Workplace.WareLayout.Count);
                yield return snap("1512-walk-in", 1.5f);
                // Every car stands on its wheels, on the floor and on the ramps.
                foreach (var c in wareCars)
                {
                    var s = warehouse.WareSpots[c.spot]; bool ramp = s.Pitch != 0; var ground = s.Holder != null && s.Level == 0 ? s.Holder.position + Vector3.up * 0.32f : s.Holder != null ? s.Holder.position + Vector3.up * 0.08f : warehouse.O + s.At; float over = c.car.WheelsOver() + Vector3.Dot(c.car.transform.position - ground, c.car.transform.up);
                    if (ramp) { var slope = Quaternion.Euler(0, s.Yaw, 0) * new Vector3(0, Workplace.RampLo - Workplace.RampHi, Workplace.RampLong); float off = Vector3.Angle(c.car.transform.forward, slope); Check(s.Name + " tilt", off < 0.5f, $"{off:0.0} degrees off the slope"); }
                    if (Mathf.Abs(over) > 0.03f || ramp) Check(s.Name + " wheels", Mathf.Abs(over) <= 0.03f, $"{CarName(c.own.model)}: {over * 100:0.0} cm over the ground");
                }
                for (int m = 0; m < Car.Lineup.Length; m++)
                {
                    if (Car.Lineup[m].Bike) continue; var c = Car.Spawn(warehouse.transform, Car.Lineup[m], warehouse.O + new Vector3(20, 0, 8.6f), 0); float over = c.WheelsOver();
                    if (c.Raised > 0 || Mathf.Abs(over) > 0.03f) Note($"      {CarName(m)}: wheels hung {c.Raised * 100:0.0} cm up, now {over * 100:0.0} cm"); if (over > 0.03f) Check(CarName(m) + " on its wheels", false);
                    Car.All.Remove(c); Destroy(c.gameObject); if (m % 4 == 0) yield return null;
                }
                {
                    var o = warehouse.O; Look(o + new Vector3(30.2f, 1.5f, 13.2f), o + new Vector3(35, 0.9f, 16), 66); yield return snap("1512-ramp-1", 1.2f); Look(o + new Vector3(42.4f, 1.5f, 19.4f), o + new Vector3(38, 0.8f, 16), 70); yield return snap("1512-ramp-2", 1.2f);
                    Look(o + new Vector3(8.8f, 0.9f, 7.0f), o + new Vector3(3.7f, 0.5f, 9.0f), 74); yield return snap("1512-track-bays", 1.2f);
                }
                var W = warehouse; Vector3 O = W.O; float w = W.W, d = W.D;
                (string, Vector3, Vector3, float)[] views = { ("1513-hall", new Vector3(3, 3.2f, 2), new Vector3(w * 0.6f, 1.5f, d * 0.7f), 72), ("1514-from-far-end", new Vector3(w - 3, 4.4f, d - 3), new Vector3(w * 0.3f, 1, d * 0.3f), 74), ("1515-stacks", new Vector3(w * 0.45f, 1.7f, d * 0.42f), new Vector3(w * 0.45f, 2.2f, d), 74), ("1516-platforms", new Vector3(w * 0.5f, 2.0f, d * 0.2f), new Vector3(w * 0.5f, 0.8f, d * 0.55f), 70), ("1517-ceiling", new Vector3(w * 0.3f, 1.6f, d * 0.4f), new Vector3(w * 0.62f, 6, d * 0.6f), 78), ("1518-elevator", new Vector3(w * 0.62f, 2.2f, d * 0.5f), W.WareLiftSpot - O + Vector3.up, 66) };
                foreach (var v in views) { Look(O + v.Item2, O + v.Item3, v.Item4); yield return snap(v.Item1, 1.2f); }
                foreach (int c in new[] { 1, 2, 3 }) { if (c >= Workplace.HexColors.Length) break; W.HexColor(c); Look(O + views[0].Item2, O + views[0].Item3, 72); yield return snap("1519-lights-" + c, 1); } W.HexColor(0);
                OpenWarePicker(0); yield return snap("1520-pick-a-car", 3); Hud.CloseMenu(); Hud.CloseModal();
                foreach (var s in W.WareSpots) if (s.Level == 0 && !W.Grid.Walkable(HouseGrid.ToCell(s.Thing.Stand))) Check("stand at " + s.Name, false);
                // One off the top deck, out to Maple Lane; then one off a platform.
                foreach (int section in new[] { 4, 2, 1 })
                {
                    int car = -1; foreach (var kv in fleetSpot) { var l = Workplace.WareLayout[kv.Value]; if (l.Section == section && (section != 4 || l.Level == 1)) { car = kv.Key; break; } }
                    if (car < 0) { Check("a car in section " + section, false); continue; }
                    if (ShopIn == null) { Stand(Home.GaragePanelStand); DownFrom(Homes[0]); yield return Until(() => warehouseUp, 60); CrossIntoWarehouse(); yield return Until(() => warePending.Count == 0, 60); }
                    int model = Save.fleet[car].model; var leaving = fleetCars[car].transform; StartCoroutine(DriveWareCar(car));
                    if (section == 1)      // down the ramp: both axles stay on the slope, then on the floor
                    {
                        var ramp0 = Workplace.WareLayout[fleetSpot[car]].At; float worst = 0, low = 9; int seen = 0; bool shot = false;
                        float Top(Vector3 p) { float z = p.z - warehouse.O.z - ramp0.z; return z < -Workplace.RampLong / 2 ? 0 : Mathf.Lerp(Workplace.RampLo, Workplace.RampHi, z / Workplace.RampLong + 0.5f); }
                        for (float t = 0; t < 8 && leaving != null && warehouse != null && leaving.position.z - warehouse.O.z > ramp0.z - 4.6f; t += Time.unscaledDeltaTime)
                        {
                            foreach (int e in new[] { -1, 1 }) { var a = leaving.position + leaving.forward * 1.35f * e; float off = a.y - warehouse.O.y - Top(a); worst = Mathf.Max(worst, Mathf.Abs(off)); } low = Mathf.Min(low, leaving.position.y - warehouse.O.y); seen++;
                            if (!shot && leaving.position.z - warehouse.O.z < ramp0.z - 1.9f) { shot = true; yield return snap("1531-off-the-ramp", 0); }
                            yield return null;
                        }
                        Check("rolls down the ramp", seen > 3 && worst < 0.08f && low < 0.05f, $"{worst * 100:0.0} cm off the slope at worst, {seen} looks");
                    }
                    for (int i = 0; i < 6; i++) yield return snap($"153{section}-drive-out-{i}", i < 3 ? 0.8f : 1.6f);
                    yield return Until(() => !liftBusy && InCar, 60); yield return Play(1);
                    Check("drove out of section " + section, InCar && ShopIn == null && Save.car == model, "at " + MyCar.transform.position); yield return snap($"153{section}-outside", 1);
                    if (InCar) ExitCar(); yield return Play(1);
                }
            }
            else if (word == "homeride")
            {
                Save.tunnelLine = true; Save.warehouse = 1; foreach (var h in Homes) if (h.Kind != "maple") GiveUp(h, UpGarage | UpVault | UpBook | UpTunnel);
                foreach (var key in new[] { "beach0", "cabin0" })
                {
                    var h = HomeOf(key); if (GarageSite(h) == null) { Check(key + " garage", false); continue; }
                    if (InCar) ExitCar(); HomeDoor(h, out var door, out _); Stand(door); yield return Play(1); var g = RaiseGarage(h); yield return Play(2);
                    MyCar.transform.SetPositionAndRotation(g.At(0, 0, -11), Quaternion.Euler(0, g.Yaw, 0)); MyCar.Stop(); EnterCar(); yield return Play(2); yield return snap("1540-" + key + "-arriving", 1);
                    MyCar.transform.position = g.At(0, 0.03f, -1); MyCar.Stop(); yield return Play(1);
                    Check(key + " offers the elevator", HomeGarageAction(out var text, out var act) && act != null, text ?? "no button"); if (act == null) continue;
                    act(); for (int i = 0; i < 6; i++) yield return snap($"1541-{key}-down-{i}", 0.9f);
                    yield return Until(() => !liftBusy && ShopIn == Vault, 60); Check(key + " car went down", ShopIn == Vault && Save.carBelow && Under == h); yield return snap("1542-" + key + "-vault", 1);
                    StartCoroutine(LiftUp(true)); for (int i = 0; i < 7; i++) yield return snap($"1543-{key}-up-{i}", 0.9f);
                    yield return Until(() => !liftBusy && InCar, 60); yield return Play(1); Check(key + " car came up", InCar && ShopIn == null && (MyCar.transform.position - g.Root.position).magnitude < 24, "at " + MyCar.transform.position); yield return snap("1544-" + key + "-out", 1);
                    if (InCar) ExitCar(); yield return Play(1);
                }
                // The tunnel: home to a stop on the map, up to the street, back down, and on to the beach house.
                Stand(Home.GaragePanelStand); DownFrom(Homes[0]); yield return Until(() => stationUp, 90); Check("station up", stationUp); if (!stationUp) yield break;
                You.Place(Vault.O + new Vector3(2.6f, 0, Workplace.StationDoorAt), 270); yield return Until(() => Vault.StationDoorOpen >= 1, 5); yield return snap("1550-station-door", 0.5f);
                CrossIntoStation(); yield return snap("1551-platform", 1.5f);
                Look(station.O + new Vector3(3, 3.2f, 1.2f), station.O + new Vector3(16, 1.2f, 6), 74); yield return snap("1552-station", 1);
                Rig.EnterRoom(270); OpenTunnelStops(); yield return snap("1553-where-to", 2); Hud.CloseMenu(); Hud.CloseModal();
                IEnumerator Go(TunnelStop s, string n)
                {
                    StartCoroutine(RidePod(s)); yield return Play(0.2f); for (int i = 0; i < 12 && garageRide; i++) yield return snap($"{n}-{i:00}", 0.7f);
                    yield return Until(() => !garageRide, 60); Check("rode to " + s.Name, ShopIn == station && stopNow.Key == s.Key); yield return snap(n + "-there", 1);
                }
                yield return Go(MapStops[2], "1554-to-city"); Check("vault door is shut at a map stop", !StationIsHome);
                TunnelUp(); yield return Play(3); Check("up at " + MapStops[2].Name, ShopIn == null && Flat(You.transform.position - new Vector3(MapStops[2].X, 0, MapStops[2].Z)).magnitude < 80, "at " + You.transform.position); yield return snap("1555-street", 1);
                yield return Play(3); DownKiosk(MapStops[2]); yield return Play(2); Check("back down the stairs", ShopIn == station);
                yield return Go(StopOf(HomeOf("beach0")), "1556-to-beach"); Check("under the beach house", Under == HomeOf("beach0") && StationIsHome);
                TunnelUp(); yield return Play(2); Check("up in the beach house", ShopIn != null && ShopIn == homeRoom && homeRoomOf == HomeOf("beach0")); yield return snap("1557-beach-house", 1);
            }
            else
            {
                Save.tunnelLine = true;
                foreach (var id in new[] { "italy", "sweden", "norrland" })
                {
                    if (Abroad.Here != null) { var old = Abroad.Here; old.Root.gameObject.SetActive(false); Abroad.Here = null; Abroad.Unload(old); }
                    var land = Abroad.Lands.Find(l => l.Id == id); yield return BuildLand(land, null); Save.abroad = id; land.Root.gameObject.SetActive(true); yield return null; bool first = true; You.ResetAll(); You.Grid = null; You.Place(land.Arrive, 0); Abroad.Here = land; Save.abroad = id;
                    foreach (var h in Homes)
                    {
                        if (h.Land != id) continue;
                        if (!HomeDoor(h, out var door, out float face)) { Check(h.Name + " door", false); continue; }
                        GiveUp(h, UpGarage | UpVault | UpBook | UpTunnel); Stand(door); Abroad.Stream(door, true); yield return Play(1);
                        float t0 = Time.realtimeSinceStartup; var site = GarageSite(h); float ms = (Time.realtimeSinceStartup - t0) * 1000;
                        Check("garage at " + h.Name, site != null, site == null ? "nowhere to put it" : $"[\"{h.Key}\"] = ({site.Value.at.x:0.0}f, {site.Value.at.z:0.0}f, {site.Value.yaw:0}f), height {site.Value.at.y:0.00}, search {ms:0} ms");
                        if (site != null)
                        {
                            var (at, yaw) = site.Value; var f = Quaternion.Euler(0, yaw, 0); Stand(at + f * new Vector3(0, 0, -7)); Abroad.Stream(at, true); RaiseGarage(h); yield return Play(2);
                            var eye = at + f * new Vector3(9, 0, -17); eye.y = Mathf.Max(GroundAt(eye.x, eye.z), at.y) + 5; Look(eye, at + Vector3.up * 1.4f); yield return snap("17-" + h.Key, 1.2f);
                        }
                        if (!first) continue; first = false;
                        EnterResidence(h); yield return Play(2); yield return snap("1560-" + id + "-room", 1); Check(id + " room", ShopIn == homeRoom);
                        DownFrom(h); yield return Play(1); Check(id + " to the vault", ShopIn == Vault && Under == h); SurfaceHome(false); yield return Play(1.5f); Check(id + " back up", ShopIn == homeRoom && homeRoomOf == h);
                        LeaveResidence(); yield return Play(2); Check(id + " outside again", ShopIn == null && Flat(You.transform.position - door).magnitude < 4, "at " + You.transform.position); yield return snap("1561-" + id + "-outside", 1);
                    }
                }
            }
            Application.logMessageReceived -= Heard; Note("done"); Rig.Mode = CameraRig.View.Overview;
        }
    }
}
