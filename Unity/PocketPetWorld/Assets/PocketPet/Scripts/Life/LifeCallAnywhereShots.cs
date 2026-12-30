using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour: your rides come wherever you are. The word is "callrides" and a land's id, or "callrideshome":
    /// a grid of spots over the whole place that only asks for a way to you, then the real thing (a car driving
    /// over, a motorcycle, the mountain bike) at the named places. Shots from 1900, callrides-report.txt.
    public partial class Life
    {
        IEnumerator CallAnywhereShots(Func<string, float, IEnumerator> snap, string folder, string id)
        {
            var log = new StringBuilder(); int good = 0, bad = 0, pic = 1900;
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) log.AppendLine("ERROR " + msg + "\n" + trace); };
            Application.logMessageReceived += hook;
            void Save1() => File.WriteAllText(Path.Combine(folder, "callrides-report.txt"), good + " fine, " + bad + " wrong\n" + log);
            void Check(string what, bool ok, string more = "") { if (ok) good++; else bad++; log.AppendLine((ok ? "ok     " : "WRONG  ") + what + (more == "" ? "" : ": " + more)); }
            float GroundOf(Vector3 p, float from) => Town.GroundY(p.x, p.z, from);

            Hud.CloseModal(); You.ResetAll(); if (InCar) { MyCar.Stop(); ExitCar(); }
            SetSpeed(1); Save.wanted = 0; Save.minute = 11 * 60; Save.carClaimed = true; Save.garage = Mathf.Max(Save.garage, 2);
            Save.fleet.Clear(); foreach (var name in new[] { "720S", "Skyline GT-R R34", "Trail" }) Save.fleet.Add(new OwnedCar { model = Array.FindIndex(Car.Lineup, x => x.Name == name) });
            if (Save.motos.Count == 0) Save.motos.Add(new OwnedMoto { model = 0 });
            RefreshFleet(); yield return null;

            Abroad.Land land = null; Rect all;
            var spots = new List<(string name, Vector3 at)>();
            if (id == "" || id == "home")
            {
                all = Town.World; Rig.Bounds = Town.CamBounds;
                foreach (var (n, x, z) in new[] { ("Main Street", 20f, -53.5f), ("your yard", 8f, -6.5f), ("Palm Shores pier", Town.PierX - 40, -630f), ("the dunes", Dunes.Area.center.x, Dunes.Area.center.y), ("the far dunes", Dunes.Area.xMin + 60, Dunes.Area.center.y), ("the mountains", Mtn.East - 60, 0f), ("deep in the mountains", Mtn.East - 420, 500f), ("Silver Bay", Town.LoopE + 260, -100f), ("Maple International", Town.AirportArea.center.x, Town.AirportArea.yMin + 40), ("Northside", 0f, Town.LoopN + 120), ("the far north", 0f, 2300f), ("the far corner", -1600f, 2300f), ("the beach", 300f, -668f) })
                    spots.Add((n, new Vector3(x, 0, z)));
            }
            else
            {
                land = Abroad.Lands.Find(l => l.Id == id); if (land == null) { Check("no land called " + id, false); Save1(); yield break; }
                Rig.Cam.enabled = false; Save.abroad = id;
                if (id == "west") yield return ResumeAbroad(); else yield return BuildLand(land, null);
                Rig.Cam.enabled = true; Abroad.Here = land; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; You.Place(land.Arrive, 0); Rig.Bounds = Town.CamBounds;
                all = land.Area; spots.Add(("arrivals", land.Arrive)); foreach (var s in land.Spots) spots.Add((s.name, s.at));
                if (land.Rental != Vector3.zero) spots.Add(("the car rental", land.Rental + new Vector3(0, 0, 3)));
            }
            bool Stand(Vector3 at, float from)
            {
                // The nearest spot to stand on.
                bool ok = false;
                for (float r = 0; r <= 24 && !ok; r += 2) for (int k = 0; k < (r == 0 ? 1 : 12) && !ok; k++)
                {
                    var q = at + Quaternion.Euler(0, k * 30, 0) * Vector3.forward * r; q.y = 0; float y = GroundOf(q, from); if (land != null) Abroad.Feet = y;
                    if (!Town.Walkable(q) || Town.RoomAt(q, out _, out _) || Town.SeaFloor(q.x, q.z) < -0.12f || ParkingGarage.At(q) != null) continue; at = q; ok = true;
                }
                if (!ok) return false;
                You.ResetAll(); You.Place(at, 0); if (land != null) { Abroad.Feet = GroundOf(at, from); if (id == "west") WestRush(at, 60); else Abroad.Stream(at, true); }
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = 0; Rig.Snap(); return true;
            }

            // Every corner of the place: is there a way for a car?
            int asked = 0, street = 0, open = 0, none = 0; float slow = 0; string slowAt = "";
            for (float x = all.xMin + 60; x < all.xMax; x += 170)
            {
                for (float z = all.yMin + 60; z < all.yMax; z += 170)
                {
                    var at = new Vector3(x, 0, z); float y = GroundOf(at, 60); if (land != null) Abroad.Feet = y;
                    if (!Town.Walkable(at) || Town.RoomAt(at, out _, out _) || Town.SeaFloor(x, z) < -0.12f || ParkingGarage.At(at) != null) continue;
                    You.ResetAll(); You.Place(at, 0); yield return null; asked++;
                    string why = BikeBlocked() ?? CarCallBlocked(); if (why != null) { none++; log.AppendLine("WRONG  at " + at + " (" + Town.District(at) + "): " + why); continue; }
                    float t0 = Time.realtimeSinceStartup; var way = RouteToYou(at, 1.95f, 4.6f, null); float ms = (Time.realtimeSinceStartup - t0) * 1000; if (ms > slow) { slow = ms; slowAt = at + " " + Town.District(at); }
                    if (way == null || way.Count < 4) { none++; log.AppendLine("WRONG  at " + at + " (" + Town.District(at) + "): no way for a car"); continue; }
                    float far = (way[way.Count - 1] - at).magnitude; if (far < 4) open++; else street++;
                    if (far > 100) log.AppendLine("  far   at " + at + " (" + Town.District(at) + "): it stops " + far.ToString("0") + " m away");
                }
                Save1();
            }
            Check("a car finds a way to every spot", none == 0 && asked > 0, asked + " spots, " + street + " by street, " + open + " over open ground, " + none + " with none; slowest search " + slow.ToString("0") + " ms at " + slowAt);

            // The real thing at every named place.
            for (int k = 0; k < spots.Count; k++)
            {
                var (name, at) = spots[k];
                if (InCar) { MyCar.Stop(); ExitCar(); } if (You.Bike != null) You.Bike.Dismount();
                if (!Stand(at, at.y + 0.5f)) { log.AppendLine("  skip  " + name + ": nowhere to stand"); continue; }
                yield return null; yield return null; at = You.transform.position; at.y = SandFeet.Ground(at);
                // A rental first, once: your own car has to come all the same.
                if (land != null && k == 1 && land.Rental != Vector3.zero) { StartRental(land); yield return null; MyCar.Stop(); ExitCar(); Stand(at, at.y); yield return null; Check("a rental is out", renting); }
                string why = CarCallBlocked(); if (why != null) { Check("car to " + name, false, why); continue; }
                int which = k % 4; if (which == 0 || which == 2) CallCar(-1); else if (which == 1) CallCar(k % Save.fleet.Count); else CallPhantom();
                if (coming == null) { Check("car to " + name, false, "nothing came"); continue; }
                var c = coming; float took = 0, jump = 0, last = c.Car.transform.position.y; int inWall = 0; bool shot = false; float end = (c.Path.Count - 1) * PathStep;
                while (coming == c && took < 60)
                {
                    ArriveTick(1 / 30f); took += 1 / 30f; var p = c.Car.transform.position; jump = Mathf.Max(jump, Mathf.Abs(p.y - last)); last = p.y;
                    var q = Flat2(p); if (land != null ? land.Hit(q, p.y) || land.OnWater(q) && !Abroad.OnDeck(q, p.y) : Car.Solids.Exists(s => s.Contains(q))) inWall++;
                    if (shot || c.S < end - 9) continue; shot = true;
                    var t = c.Car.transform; var eye = t.position + t.forward * 8 + t.right * 4; eye.y = Mathf.Max(GroundOf(eye, p.y), p.y) + 2;
                    Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = p; Rig.Cam.fieldOfView = 55; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(p + Vector3.up * 0.7f - eye));
                    Time.timeScale = 0; yield return snap(pic++ + "-car-" + new string(Array.FindAll(name.ToLower().Replace(' ', '-').ToCharArray(), ch => ch == '-' || ch >= 'a' && ch <= 'z')), 0.3f); Time.timeScale = 1;
                }
                var car = c.Car.transform.position; float far = (Flat(car) - Flat(at)).magnitude, off = Mathf.Abs(car.y - GroundOf(car, car.y));
                Check("car to " + name, coming == null && inWall == 0 && jump < 0.8f && off < 0.3f && far < 100, c.Car.Spec.Name + " stopped " + far.ToString("0") + " m away after " + end.ToString("0") + " m and " + took.ToString("0") + " s, " + (car.y - at.y).ToString("0.0") + " m above you, biggest step " + jump.ToString("0.00") + ", in a wall " + inWall + ", off the ground " + off.ToString("0.00"));
                if (land != null && k == 1) Check("your own car came, rental handed back", !renting && MyCar != null && MyCar != rental);
                if (which != 3) { EnterCar(); yield return null; Check("  got in", InCar && MyCar == c.Car); MyCar.Stop(); ExitCar(); Check("  got out", !InCar); }
                Stand(at, at.y); yield return null;
                CallMoto(k % 2 == 0 ? null : Save.motos[0]); yield return null; yield return null;
                Check("  motorcycle", OnMoto || AtHome && moto != null, OnMoto ? "" : BikeBlocked() ?? "not on it");
                if (OnMoto) { if (k % 5 == 0) yield return snap(pic++ + "-moto", 1); MyCar.Stop(); ExitCar(); }
                Stand(at, at.y); yield return null; CallBike(); Check("  mountain bike", You.Bike != null && You.Bike == myBike || AtHome); if (You.Bike != null) You.Bike.Dismount();
                Save1();
            }

            // On to somewhere else without the car: it's back home, and comes when called there too.
            if (land != null)
            {
                if (InCar) { MyCar.Stop(); ExitCar(); } var was = OwnedOne().transform.position;
                land.Root.gameObject.SetActive(false); Abroad.Here = null; Save.abroad = ""; You.ResetAll(); You.Grid = null; You.Place(new Vector3(20, 0, -53.5f), 90); Rig.Snap();
                for (int i = 0; i < 5; i++) yield return null;
                var now = OwnedOne().transform.position; Check("home without your car: it's home too", now.z > -5000, "from " + was + " to " + now);
                CallCar(-1); Check("and comes when called", coming != null);
                for (int i = 0; i < 2000 && coming != null; i++) ArriveTick(1 / 30f); yield return snap(pic++ + "-home-again", 1);
            }
            Application.logMessageReceived -= hook; Save1();
        }
    }
}
