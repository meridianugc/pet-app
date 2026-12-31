using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Runs the tank dry in different places and calls the fuel truck: Main Street, sideways across it, both lanes of a
    /// raised highway, a one-lane ramp, the dunes and a parking garage; then with no money, and driving off before it comes.
    /// OnlyShots "roadside" is Main Street and the money, "roadside2" the other places (roadside-report.txt). "westroadside" does it in Santa Monica.
    public partial class Life
    {
        IEnumerator RoadsideShots(Func<string, float, IEnumerator> snap, string folder, bool away)
        {
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "roadside-report.txt"), log.ToString()); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.money = 50000; Save.wanted = 0; Save.minute = 14 * 60; Rig.Bounds = Town.CamBounds;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            You.Place(MyCar.DriverDoor, 0); yield return null; EnterCar(); Dash.ShotGas = 0; Dash.ShotSteer = 0;

            var spots = new List<(string name, Vector3 at, float yaw, bool truck)> { ("main", new Vector3(30, 0, -64.2f), 90, true), ("sideways", new Vector3(40, 0, -63.4f), 35, true) };
            void OnWay(string name, Way w, float lat) { var p = w.At(w.Len / 2); var d = Flat(w.At(w.Len / 2 + 1) - p).normalized; spots.Add((name, p + Right(d) * lat, Quaternion.LookRotation(d).eulerAngles.y, true)); }
            Way high = null, ramp = null;
            foreach (var w in Town.Ways) { float y = w.At(w.Len / 2).y; if (w.Half > 4.5f && w.Len > 400 && y > 3 && high == null) high = w; if (w.Half < 4 && w.Len > 150 && y > 2 && ramp == null) ramp = w; }
            if (high != null) { Note($"highway {high.Name}, half {high.Half}"); OnWay("highway-right", high, high.Half * 0.5f); OnWay("highway-left", high, -high.Half * 0.5f); }
            if (ramp != null) { Note($"ramp {ramp.Name}, half {ramp.Half}"); OnWay("ramp", ramp, 0); }
            var dune = new Vector3(Dunes.Area.center.x, 0, Dunes.Area.center.y); dune.y = PocketPet.Town.GroundY(dune.x, dune.z, 0); spots.Add(("dunes", dune, 40, true));
            var g = ParkingGarage.All[0]; var bay = g.World(15, ParkingGarage.H, (ParkingGarage.RowA + ParkingGarage.RowB) / 2); spots.Add(("garage", bay, 90, false));

            if (away) { int m = 1430; foreach (var s in spots.GetRange(2, spots.Count - 2)) { Put(s.at, s.yaw); yield return HelpRun(snap, Note, m + "-" + s.name, s.truck); m += 10; } Dash.ShotGas = -1; Note("done"); yield break; }

            Put(spots[0].at, spots[0].yaw); yield return snap("1400-out-of-gas", 2); OpenHelp(); for (float t = 0; t < 30 && Photo.Busy; t += Time.unscaledDeltaTime) yield return null; yield return snap("1401-dial", 1); Hud.CloseModal(); Hud.CloseMenu();
            ridesPick = "help-fuel"; OpenRidesApp(); for (float t = 0; t < 30 && Photo.Busy; t += Time.unscaledDeltaTime) yield return null; yield return snap("1402-rides-app", 1); Hud.CloseModal();
            int n = 1410; foreach (var s in spots.GetRange(0, 2)) { Put(s.at, s.yaw); yield return HelpRun(snap, Note, n + "-" + s.name, s.truck, s.name == "sideways"); n += 10; }

            // No money: it goes on the bills.
            Put(spots[0].at, spots[0].yaw); Save.money = 5; int bills = Save.billsDue; yield return HelpRun(null, Note, "broke", true); Note((Save.billsDue > bills && Save.money == 5 ? "ok    " : "FAILED ") + "no money: bills went from " + bills + " to " + Save.billsDue); Save.money = 50000;

            // You drive off before it gets to you.
            Put(spots[0].at, spots[0].yaw); int had = Save.money; CallFuel(); MyCar.Fuel = 20; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < 60; i++) yield return null;
            MyCar.transform.position += Vector3.right * 9; for (int i = 0; i < 3; i++) yield return null; bool leaving = help == null || help.Leaving; for (int i = 0; i < 900 && help != null; i++) yield return null; Time.captureDeltaTime = 0;
            Note((leaving && help == null && Save.money == had ? "ok    " : "FAILED ") + "drove off: it turned back, gone " + (help == null) + ", paid " + (had - Save.money));

            // The tow still works.
            Put(spots[0].at, spots[0].yaw); Tow(); yield return null; Note((Town.AtPump(Flat2(MyCar.transform.position)) || MyCar.Fuel >= 5 ? "ok    " : "FAILED ") + "towed to " + MyCar.transform.position); yield return snap("1499-towed", 2);
            Dash.ShotGas = -1; Note("done");
        }

        /// The same on the Pacific Coast Highway and in town in Santa Monica, where there are no tow trucks. In the canyon the car stands crooked.
        IEnumerator RoadsideWest(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { }
            Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; Rig.Bounds = Town.CamBounds;
            MyCar.gameObject.SetActive(true); if (!InCar) EnterCar(); Hud.CloseModal(); Dash.ShotGas = 0; Dash.ShotSteer = 0; int n = 1510;
            foreach (var (name, r) in new[] { ("pch", West.Pch), ("ocean-avenue", West.Ocean), ("canyon", West.Canyon) })
            {
                float s = Mathf.Min(r.Len, r.Stop) * 0.5f; var p = r.At(s, out _); var d = r.Dir(s); d.y = 0; d.Normalize();
                Put(West.W(p + Right(d) * r.Half * 0.5f) + Vector3.up * 0.05f, Quaternion.LookRotation(new Vector3(d.z, 0, -d.x)).eulerAngles.y + (name == "canyon" ? 25 : 0)); WestRush(MePos, 200); yield return null; yield return HelpRun(snap, note, n + "-" + name, true); n += 10;
            }
            Put(MyCar.transform.position, MyCar.transform.eulerAngles.y); OpenHelp(); for (float t = 0; t < 30 && Photo.Busy; t += Time.unscaledDeltaTime) yield return null; yield return snap("1599-dial-no-tow", 1); Hud.CloseModal(); Hud.CloseMenu();
        }

        void Put(Vector3 at, float yaw)
        {
            if (help != null) EndHelp(); MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); MyCar.Stop(); MyCar.Fuel = 0; reverseGear = false; Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
        }

        /// One call, start to finish, with a picture of it pulling up, the hose in the car, and it leaving.
        IEnumerator HelpRun(Func<string, float, IEnumerator> snap, Action<string> note, string name, bool truck, bool nudge = false)
        {
            float seen = -1; for (int i = 0; i < 5; i++) yield return null;
            int money = Save.money, bills = Save.billsDue; string why = RoadsideBlocked(); if (why != null) { note("FAILED " + name + ": blocked, " + why); yield break; }
            CallFuel(); var h = help; if (h == null) { note("FAILED " + name + ": nobody came"); yield break; }
            bool came = h.Truck != null; string way = came ? $"way {h.Truck.Path.Count * PathStep:0} m, stop at {h.Stop * PathStep:0}, behind {h.Behind}" : "on foot"; float clock = 0, arrived = -1, full = -1, touch = 99, hop = 0; int shot = 0, mask = Rig.Cam.cullingMask, frame = 0; float lastY = came ? h.Truck.Car.transform.position.y : 0;
            IEnumerator Still(string n, Vector3 from, Vector3 at, bool own)
            {
                if (snap == null) yield break; Rig.Cam.cullingMask = mask; Time.captureDeltaTime = 0; float was = Time.timeScale; Time.timeScale = 0; yield return snap(name + n, 0.4f);
                if (own) { Rig.enabled = false; Rig.Cam.transform.position = from; Rig.Cam.transform.LookAt(at); yield return snap(name + n + "-side", 0.3f); Rig.enabled = true; }
                Time.timeScale = was; Time.captureDeltaTime = 1 / 30f;
            }
            Time.captureDeltaTime = 1 / 30f;
            while (help == h && clock < 150)
            {
                Rig.Cam.cullingMask = frame++ % 10 == 0 ? mask : 0; clock += Time.deltaTime; var t = MyCar.transform;
                if (came && h.Truck.Car != null)
                {
                    // The nearest the two bodies come: corner points of the truck in the car's own box.
                    var tr = h.Truck.Car.transform; float hw = h.Truck.Car.Width / 2, hl = h.Truck.Car.Length / 2;
                    if (Mathf.Abs(tr.position.y - t.position.y) < 2.5f) for (int i = 0; i <= 8; i++) foreach (int e in new[] { -1, 1 }) { var q = t.InverseTransformPoint(tr.TransformPoint(new Vector3(e * hw, 0, Mathf.Lerp(-hl, hl, i / 8f)))); float dx = Mathf.Abs(q.x) - MyCar.Width / 2, dz = Mathf.Abs(q.z) - MyCar.Length / 2; touch = Mathf.Min(touch, Mathf.Max(dx, dz)); }
                    hop = Mathf.Max(hop, Mathf.Abs(tr.position.y - lastY)); lastY = tr.position.y;
                    if (shot == 0 && (tr.position - t.position).magnitude < 13) { shot = 1; yield return Still("-pulling-up", default, default, false); }
                }
                if (nudge && h.Man != null && h.Hose != null) { nudge = false; MyCar.transform.position += MyCar.transform.forward * 1.3f; }      // hit by somebody while the driver is on the way
                if (arrived < 0 && h.Man != null) { arrived = clock; note($"  {name}: {way}, arrived after {clock:0.0} s"); }
                if (shot < 2 && h.Man != null && MyCar.Fuel > 40)
                {
                    shot = 2; seen = MyCar.Fuel; float side = Vector3.Dot(h.Man.transform.position - t.position, t.right) > 0 ? 1 : -1; var mid = t.position + t.forward * (came && !h.Behind ? 2.5f : -1); yield return Still("-filling", mid + t.right * side * 6.5f + t.forward * 1 + Vector3.up * 2.1f, mid + Vector3.up * 0.9f, true);
                    if (came) { var tr = h.Truck.Car.transform; yield return Still("-truck", tr.position + tr.right * side * 4.6f - tr.forward * 6 + Vector3.up * 2.4f, tr.position + Vector3.up * 1.1f, true); }
                }
                if (full < 0 && MyCar.Fuel > 99) full = clock;
                yield return null;
            }
            Rig.Cam.cullingMask = mask; Time.captureDeltaTime = 0; int paid = money - Save.money + Save.billsDue - bills;
            bool ok = help == null && came == truck && MyCar.Fuel > 98 && paid > CallOut && seen < 90 && touch > 0.3f && hop < 0.5f;
            note($"{(ok ? "ok    " : "FAILED ")}{name}: tank {MyCar.Fuel:0}, paid ${paid}, seen filling at {seen:0}, full after {full:0.0} s, gone after {clock:0.0} s, truck {came}, closest {touch:0.00} m, biggest hop {hop:0.00} m");
        }
    }
}
