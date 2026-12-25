using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Can you get into the airport on foot? OnlyShots "airwalk" (1000-1011): walks it the way a player
    /// would, with the stick, from a parked car on every level of both garages down to the terminal doors,
    /// then from the economy lots, the garage's front, and between the curbs, front doors, hotel and
    /// station. Then it stands on a crossing to see the traffic wait. airwalk-report.txt.
    /// OnlyShots "airin" (1012-1013) is the short one: out of each garage and on through the terminal door.
    public partial class Life
    {
        IEnumerator AirWalkShots(Func<string, float, IEnumerator> snap, string folder, bool inOnly = false)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "airwalk-report.txt"), log.ToString()); }
            void Check(string what, bool ok) { if (!ok) bad++; Note((ok ? "ok    " : "FAILED ") + what); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            SetSpeed(1); Save.wanted = 0; Save.minute = 11 * 60;

            void Look(float yaw, float pitch = 8, float dist = 5) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Bounds = Town.CamBounds; Rig.Focus = You.transform.position; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            // Pushes the stick toward each spot in turn. Says how long it took, or where it got stuck.
            float took = 0; string stuck = null;
            // Steps of a thirtieth of a second with nothing drawn: a test computer without a graphics chip shows a frame a second.
            int seen = Rig.Cam.cullingMask;
            void Quick(bool on) { Time.captureDeltaTime = on ? 1 / 30f : 0; Rig.Cam.cullingMask = on ? 0 : seen; }
            IEnumerator Walk(params Vector3[] way)
            {
                took = 0; stuck = null; Quick(true);
                foreach (var to in way)
                {
                    float best = float.MaxValue, still = 0;
                    while (true)
                    {
                        var d = to - You.transform.position; d.y = 0; float m = d.magnitude;
                        if (m < 0.5f) break;
                        if (m < best - 0.05f) { best = m; still = 0; } else still += Time.deltaTime;
                        if (still > 4) { You.Drive(Vector3.zero); Quick(false); stuck = "stuck at " + You.transform.position.ToString("0.0") + " on the way to " + to.ToString("0.0"); yield break; }
                        You.Drive(d.normalized); took += Time.deltaTime; yield return null;
                    }
                }
                You.Drive(Vector3.zero); yield return null; Quick(false);
            }

            if (inOnly)
            {
                float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit);
                foreach (int id in new[] { 3, 4 })
                {
                    var g = ParkingGarage.ById(id); int s = g.Side; float W = ParkingGarage.W, lane = s > 0 ? W - 4.4f : 4.4f, door = (ParkingGarage.SideDoor.x + ParkingGarage.SideDoor.y) / 2;
                    if (Inside) { LeaveTerminal(); yield return null; }
                    You.ResetAll(); You.Place(g.World(lane, 0, 6.75f), 0); ParkingGarage.FootY = 0; yield return null; yield return null;
                    yield return Walk(g.World(lane, 0, door), g.World(s > 0 ? W + 3 : -3, 0, door), new Vector3(300 - s * 47, 0, Town.GarageWalkZ));
                    if (stuck != null) { Check(g.Name + ": " + stuck, false); continue; }
                    // The last few steps with the real stick, held up, the way your thumb does it.
                    Look(90 * s); Quick(true); Hud.Stick.ShotThumb = thumb; yield return null; Hud.Stick.ShotThumb = thumb + Vector2.up * (85 * unit);
                    float t = 0; while (!Inside && t < 12) { t += Time.deltaTime; yield return null; }
                    float more = 0; while (more < 1) { more += Time.deltaTime; yield return null; }
                    Hud.Stick.ShotThumb = null; Quick(false); yield return null;
                    Check("out of " + g.Name + " and into the terminal without a tap" + (Inside ? ", " + t.ToString("0.0") + " s from the crossing" : ", stopped at " + You.transform.position.ToString("0.0")), Inside && Hall.In == airHome);
                    yield return snap(id == 3 ? "1012-in-through-door-400" : "1013-in-through-door-401", 1.5f);
                }
                Note(bad == 0 ? "all good" : bad + " problems"); Note("done"); yield break;
            }

            foreach (int id in new[] { 3, 4 })
            {
                var g = ParkingGarage.ById(id); int s = g.Side; float W = ParkingGarage.W, lane = s > 0 ? W - 4.4f : 4.4f, line = 6.75f, door = (ParkingGarage.SideDoor.x + ParkingGarage.SideDoor.y) / 2;
                var goal = new Vector3(300 - s * 39.6f, 0, Town.GarageWalkZ);
                for (int l = 0; l < g.Levels; l++)
                {
                    // An open bay in the row nearest the front aisle, as far from the elevator as they come.
                    int bay = -1; foreach (int i in new[] { 6, 14, 7, 13, 8, 12 }) if (g.Valid(l * ParkingGarage.PerLevel + i)) { bay = l * ParkingGarage.PerLevel + i; break; }
                    var c = ParkingGarage.Spot(bay % ParkingGarage.PerLevel);
                    You.ResetAll(); You.Place(g.World(c.x, 0, 10.5f), 180); ParkingGarage.FootY = l * ParkingGarage.H; yield return null; yield return null;
                    string from = g.Name + ", " + g.LevelName(l);
                    if (id == 3 && l == 2) { Look(90); yield return snap("1000-level-3-blue-line", 1.2f); }
                    float t = 0;
                    if (l > 0)
                    {
                        yield return Walk(g.World(c.x, 0, line), g.World(22, 0, line), g.LiftStand);
                        t += took; if (stuck != null) { Check(from + ": to the elevator, " + stuck, false); continue; }
                        if (id == 3 && l == 2) { Look(180); yield return snap("1001-elevator-sign", 1.2f); OpenGarageDial(g); yield return snap("1002-elevator-wheel", 1.2f); Hud.CloseMenu(); Hud.CloseModal(); }
                        Quick(true); yield return GarageRide(g, 0); Quick(false);
                        if (id == 3 && l == 1) { Look(0); yield return snap("1003-out-of-the-elevator", 1.2f); }
                        yield return Walk(g.World(22, 0, line));
                        t += took;
                    }
                    if (stuck == null) yield return Walk(g.World(lane, 0, line), g.World(lane, 0, door));
                    t += took;
                    if (stuck == null && l == 0) { Look(90 * s); yield return snap(id == 3 ? "1004-west-doorway" : "1008-east-doorway", 1.2f); }
                    if (stuck == null) yield return Walk(g.World(s > 0 ? W + 3 : -3, 0, door));
                    t += took;
                    if (stuck == null && l == 0) { Look(90 * s); yield return snap(id == 3 ? "1005-west-walkway" : "1009-east-walkway", 1.2f); }
                    if (stuck == null) yield return Walk(goal);
                    t += took;
                    Check(from + ", " + g.BayName(bay) + " to the terminal door" + (stuck != null ? ": " + stuck : ", " + t.ToString("0") + " s walking"), stuck == null);
                    if (stuck == null && l == 0) { Look(90 * s); yield return snap(id == 3 ? "1006-door-400" : "1010-door-401", 1.2f); }
                }
                // And back to the car, the way you came.
                You.Place(goal, 270); yield return null;
                yield return Walk(g.World(s > 0 ? W + 3 : -3, 0, door), g.World(lane, 0, door), g.World(lane, 0, line), g.World(22, 0, line), g.LiftStand);
                Check("back from the terminal to the elevator of " + g.Name + (stuck != null ? ": " + stuck : ", " + took.ToString("0") + " s"), stuck == null);
                // Out of the front by the elevator, round by the path.
                You.Place(g.World(s > 0 ? 25 : 19, 0, 4.2f), 180); ParkingGarage.FootY = 0; yield return null;
                yield return Walk(g.World(s > 0 ? 25 : 19, 0, -3), new Vector3(300 - s * 72, 0, 645), new Vector3(300 - s * 72, 0, Town.GarageWalkZ), goal);
                Check("out of the front of " + g.Name + " and round to the doors" + (stuck != null ? ": " + stuck : ", " + took.ToString("0") + " s"), stuck == null);
                // The economy lot on this side.
                var lot = new Vector3(s > 0 ? 113 : 479, 0, Town.EconomyWalkZ); You.Place(lot, 90 * s); yield return null;
                if (id == 3) { Look(90); yield return snap("1007-economy-walk", 1.2f); }
                yield return Walk(new Vector3(300 - s * 39.6f, 0, Town.EconomyWalkZ));
                Check("economy lot to " + (s > 0 ? "door 404" : "door 405") + (stuck != null ? ": " + stuck : ", " + took.ToString("0") + " s"), stuck == null);
            }

            // Round the terminal on foot: the last door on one side, the front, the hotel, the station, the other side.
            You.Place(new Vector3(259.4f, 0, 746), 180); yield return null;
            yield return Walk(new Vector3(259.4f, 0, 617), Town.TerminalStand); Check("west curb to the front doors" + (stuck != null ? ": " + stuck : ""), stuck == null);
            yield return Walk(new Vector3(280, 0, 612), new Vector3(280, 0, 597), PocketPet.Town.HotelStand); Check("front doors to the Summit Hotel" + (stuck != null ? ": " + stuck : ""), stuck == null);
            yield return Walk(new Vector3(300, 0, 597), PocketPet.Town.AirStationStand); Check("hotel to the station" + (stuck != null ? ": " + stuck : ""), stuck == null);
            yield return Walk(new Vector3(316, 0, 610), new Vector3(316, 0, 617), new Vector3(340.6f, 0, 617), new Vector3(340.6f, 0, 746)); Check("station to the east curb" + (stuck != null ? ": " + stuck : ""), stuck == null);

            // Stand on the crossing: does anyone drive through you?
            var spot = new Vector3(253, 0, Town.GarageWalkZ); You.ResetAll(); You.Place(spot, 90); Look(200, 14, 9);
            float near = 99, watch = 0; int waiting = 0; Quick(true);
            while (watch < 60)
            {
                watch += Time.deltaTime; int now = 0;
                foreach (var car in Car.All)
                {
                    if (car == null || car.Player || !car.isActiveAndEnabled || car.transform.position.y > 2) continue;
                    var rel = car.transform.position - spot; if (Mathf.Abs(rel.x) > 5) continue;
                    near = Mathf.Min(near, Mathf.Abs(rel.z) - car.Length / 2); if (rel.z < 0 && rel.z > -14 && car.Speed < 0.3f) now++;
                }
                if (now > waiting) { waiting = now; if (now == 1) { Quick(false); yield return snap("1011-traffic-waits", 0.2f); Quick(true); } }
                yield return null;
            }
            Quick(false);
            Check("on the crossing for 60 s: closest car " + near.ToString("0.0") + " m, most waiting " + waiting, near > 0.8f);
            Note(bad == 0 ? "all good" : bad + " problems"); Note("done");
        }
    }
}
