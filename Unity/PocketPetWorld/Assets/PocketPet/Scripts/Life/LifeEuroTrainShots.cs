using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// The "train" test tour: the railway from Rome to Venice from outside, both stations, and one whole trip on foot,
    /// from the platform in Rome into a seat and out onto the platform in Venice. Pictures 1400 and up, PASS or FAIL in
    /// the report, and the country's map file drawn again (train-map.txt).
    public partial class Life
    {
        static readonly (string name, float hour, Vector3 eye, Vector3 target, float fov)[] TrainViews =
        {
            ("1400-termini-front", 13, V3(900, 1.7f, -560), V3(900, 9, -640), 74), ("1401-termini-hall", 13, V3(900, 1.7f, -612), V3(900, 7, -650), 78), ("1402-termini-hall-side", 13, V3(866, 1.7f, -630), V3(930, 5, -636), 76),
            ("1403-termini-platform", 13, V3(840, 1.7f, -658.4f), V3(900, 3, -668), 74), ("1404-termini-yard", 13, V3(1072, 7, -640), V3(960, 2, -685), 66), ("1405-termini-air", 16.5f, V3(1080, 62, -520), V3(900, 4, -670), 58),
            ("1406-gates", 13, V3(1066, 1.8f, -668), V3(1110, 3, -677), 70), ("1407-viaduct-road", 13, V3(1312, 2, -330), V3(1352, 7, -270), 74), ("1408-viaduct-under", 13, V3(1330, 1.8f, 40), V3(1350, 8, 90), 74),
            ("1409-viaduct-hills", 16.8f, V3(1230, 34, 560), V3(1430, 20, 860), 60), ("1410-viaduct-top", 13, V3(1345, 16, 300), V3(1345, 11, 420), 66), ("1411-lagoon-crossing", 17.4f, V3(1600, 14, -470), V3(1690, 6, -560), 64),
            ("1412-lucia-front", 13, V3(1766, 1.8f, -796), V3(1738, 6, -824), 76), ("1418-lucia-hall", 13, V3(1778, 1.8f, -829), V3(1720, 4, -842), 76), ("1419-termini-bar", 13, V3(930, 1.8f, -615), V3(960, 3, -632), 76), ("1413-lucia-platform", 13, V3(1680, 1.8f, -790), V3(1682, 3, -700), 74), ("1414-lucia-square", 13, V3(1786, 1.8f, -800), V3(1715, 7, -790), 74),
            ("1415-lucia-air", 17.4f, V3(1800, 54, -900), V3(1690, 4, -740), 60), ("1416-termini-night", 21.5f, V3(900, 1.7f, -560), V3(900, 9, -640), 74), ("1417-platform-night", 21.5f, V3(840, 1.7f, -658.4f), V3(900, 3, -668), 74),
        };

        IEnumerator EuroTrainShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new System.Text.StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "train-report.txt"), log.ToString()); }
            void Check(string what, bool ok) { if (!ok) bad++; Note((ok ? "ok    " : "FAIL  ") + what); }
            IEnumerator Until(Func<bool> done, float limit) { float c = 0; while (!done() && c < limit) { c += Time.unscaledDeltaTime; yield return null; } }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.day = 8; Save.minute = 13 * 60; Save.money = Mathf.Max(Save.money, 5000); Save.wanted = 0; CameraRig.ThirdPerson = true;
            var land = Abroad.Lands.Find(l => l.Id == "italy"); float began = Time.realtimeSinceStartup; yield return BuildLand(land, null);
            Abroad.Here = land; Save.abroad = land.Id; land.Root.gameObject.SetActive(true); Note($"{land.Name} built in {Time.realtimeSinceStartup - began:0} s, {PerfLog.UsedGb:0.00} GB used, {Abroad.MemMB} MB reserved"); DoorChecks(land, log);
            File.WriteAllText(Path.Combine(folder, "train-map.txt"), JsonUtility.ToJson(ReadLand(land, Aurelia.Doors)));
            var line = land.Line; Check("the country has its railway", line != null); if (line == null) yield break;
            void Rush(Vector3 at) { Abroad.Stream(at, true); PocketPet.Town.EuroRush = true; for (int i = 0; i < 400; i++) { PocketPet.Town.EuroTick(land, at, false); if (!PocketPet.Town.EuroBusy) break; } PocketPet.Town.EuroRush = false; }
            void Stand(Vector3 at, float yaw) { at.y = 0; You.ResetAll(); You.Place(at, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = yaw; Rig.Snap(); }
            // Be there: a country you're far away from is packed up again.
            Stand(line.Stops[0].Front, 180); Rush(You.transform.position); yield return Until(() => EuroReady, 120); Check("both trains stand", EuroReady); Note($"line {line.Length:0} m, ride {line.Ride:0.0} s, a round {line.Round:0.0} s, {PerfLog.UsedGb:0.00} GB with the trains");
            foreach (var s in line.Stops) { Check("you can stand at the front of " + s.Name, Town.Walkable(s.Front)); Check("you can stand at the tracks of " + s.Name, Town.Walkable(s.Track)); for (int t = 0; t < 2; t++) Check($"you can stand on platform {t + 1} of {s.Name}", Town.Walkable(s.Places[t])); }

            // ----- From outside. A train stands in Rome for the pictures of the platforms.
            foreach (var v in TrainViews)
            {
                Vector3 W(Vector3 p) => land.W(p.x, Abroad.H(land.Origin.x + p.x, land.Origin.y + p.z) + p.y, p.z);
                Vector3 eye = W(v.eye), target = land.W(v.target.x, v.target.y, v.target.z); if (v.name.Contains("1410") || v.name.Contains("air") || v.name.Contains("1409") || v.name.Contains("1411")) eye = land.W(v.eye.x, v.eye.y, v.eye.z);
                Save.minute = v.hour * 60; var back = eye - (target - eye).normalized * 3; You.ResetAll(); You.Grid = null; You.Place(new Vector3(back.x, Abroad.H(back.x, back.z), back.z), 0);
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = target; Rig.Cam.fieldOfView = v.fov; Rig.Cam.nearClipPlane = 0.6f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye)); yield return null; Rush(back);
                euroTime = v.name.Contains("viaduct-hills") || v.name.Contains("lagoon") || v.name.Contains("viaduct-top") ? TrainAt(line, target) : v.name.Contains("lucia") ? line.Ride + EuroRail.Dwell + 12 : 12;
                yield return snap(v.name, 2f);
            }
            Rig.Cam.fieldOfView = 60; Save.minute = 13 * 60; Hud.Root.gameObject.SetActive(true);

            // ----- One trip, on foot.
            euroTime = 4; Stand(line.Stops[0].Places[0], 90); Rush(You.transform.position); yield return null; yield return null; int first = euroDo[0].Stop == 0 ? 0 : 1; for (int k = -4; k < 12; k++) euroPicks[(0, k)] = "Venice"; Check("a train stands in Rome", euroDo[first].Stop == 0);
            if (euroDo[first].Stop != 0) { Note("FAILED: no train to ride"); yield break; }
            yield return Until(() => euroOpen[first] > 0.9f, 8); Check("its doors open", euroOpen[first] > 0.9f);
            int side = line.Stops[0].Side[first] * (Town.TrainTurned(1) ? -1 : 1); var car = euroCars[first, 1].T; var outside = car.TransformPoint(new Vector3(side * 2.6f, EuroRail.FloorY, Town.TrainDoorZ)); var inside = car.TransformPoint(new Vector3(side * 1.1f, EuroRail.FloorY, Town.TrainDoorZ));
            Check("you can stand at its door", Town.Walkable(outside)); var way = Flat(inside - outside); Stand(outside, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg); yield return snap("1420-at-the-door", 1f); euroTime = 9 + first * line.Round / 2;
            float walked = 0; while (!EuroAboard && walked < 3) { walked += 0.06f; You.transform.position += way.normalized * 0.06f; yield return null; }
            Check("walked on through the door", EuroAboard); if (!EuroAboard) { Note("FAILED: never got aboard"); yield break; }
            // The aisle from end to end, by your own steps.
            int blocked = 0; for (int c = 0; c < EuroRail.Cars; c++) for (float z = -12.6f; z <= 12.6f; z += 0.3f) { if (Town.TrainKind(c) == 0 && z > 12.4f) continue; bool clear = false; for (float x = -1.1f; x <= 1.1f && !clear; x += 0.1f) clear = EuroStep(Vector3.zero, euroCars[first, c].T.TransformPoint(new Vector3(x, EuroRail.FloorY, z))); if (!clear) { blocked++; Note($"    no way through car {c} at {z:0.0}"); } }
            Check("the aisle is open from one end to the other", blocked == 0);
            euroLocal = new Vector3(Town.TrainAisle, EuroRail.FloorY, 3); euroCar = 1; euroLast = You.transform.position = car.TransformPoint(euroLocal); Rig.Yaw = car.eulerAngles.y; Rig.Snap(); yield return snap("1421-in-the-aisle", 0.6f);
            int money = Save.money; float minute = Save.minute; int day = Save.day; euroTime = EuroRail.Dwell - 1 + first * line.Round / 2; int seat = EuroFreeSeat(euroCars[first, 1]); Check("there's a free seat beside you", seat >= 0); if (seat >= 0) EuroSit(seat);
            yield return Until(() => euroDo[first].V > 5, 30); Check("it leaves", euroDo[first].Way > 0); Check("the fare is taken", Save.money == money - line.Fare); Check("you're still aboard, in your seat", EuroAboard && euroSeat == seat);
            CameraRig.ThirdPerson = false; Rig.Snap();
            foreach (var (name, k) in new[] { ("1422-window-rome", 0.12f), ("1423-window-viaduct", 0.35f), ("1424-window-hills", 0.55f), ("1425-window-lagoon", 0.85f) })
            {
                euroTime = first * line.Round / 2 + EuroRail.Dwell + line.Ride * k; yield return null; Rush(You.transform.position); var t = euroCars[first, 1].T; Rig.Yaw = t.eulerAngles.y + (euroLocal.x > 0 ? 62 : -62); Rig.Pitch = 2; Rig.Snap(); yield return snap(name, 0.5f); Check(name + ": aboard", EuroAboard);
            }
            // ----- Everybody who can sit down across from you, one after another.
            for (int kind = 0; kind < 5; kind++)
            {
                void Hold() => euroTime = first * line.Round / 2 + EuroRail.Dwell + line.Ride * 0.4f; Hold(); EuroOddGone(); euroOddForce = kind; euroOddIn = 0; yield return null; yield return null; string who = ((OddKind)kind).ToString().ToLowerInvariant(); Check(who + ": comes down the aisle", euroOdd != null); if (euroOdd == null) continue;
                if (kind == 0) { euroOdd.Walk = 5; yield return null; Rig.Yaw = euroOdd.At.z > 0 == euroOdd.Yaw < 90 ? Rig.Yaw : Rig.Yaw + 30; yield return snap("2782-stranger-comes", 0.2f); Hold(); } euroOdd.Walk = 99; yield return null; yield return null; Check(who + ": sits across from you", euroOdd != null && euroOdd.Sat); if (euroOdd == null) continue;
                var to = euroOdd.A.transform.position - You.transform.position; Rig.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; Rig.Pitch = 4; Rig.Snap(); yield return snap("278" + (3 + kind) + "-stranger-" + who, 0.6f); Hold(); var odd = euroOdd; if (odd == null) continue;
                if (kind == 0) SharkDial(odd); else if (kind == 1) { odd.Helped = true; CoatDial(odd); } else if (kind == 4) FriendDial(odd); else BriefcaseDial(odd); yield return null; if (kind != 2) yield return snap((2788 + kind) + "-stranger-" + who + "-dial", 0.8f); Hold(); Check(who + ": the wheel opens", Hud.Dial != null); Hud.CloseModal(); yield return null;
                if (kind == 0) { int had = Save.money; SharkCut(odd, 50); Check("the first cut is yours", Save.money == had + 50); } if (kind == 4) { string there = Nation(EuroLandAhead()); EuroMeet(there, odd.Name); Check("you know somebody there now", Save.knows.Contains(there)); Save.knows.Remove(there); }
            }
            EuroOddGone(); euroOddIn = 999;
            // ----- The seat at the front: power, brake, and a stop at the yellow board.
            {
                euroTime = first * line.Round / 2 + EuroRail.Dwell + line.Ride * 0.45f; yield return null; EuroStand(); euroCar = EuroWayNext() < 0 != euroFlip[first] ? 0 : EuroRail.Cars - 1; euroLocal = new Vector3(0, EuroRail.FloorY, 12); euroLast = You.transform.position = euroCars[first, euroCar].T.TransformPoint(euroLocal); yield return null; Check("you're at the cab door", EuroAtCab(line)); EuroCabIn(); yield return null; yield return null; Check("your hand's on the lever", euroCab != null && euroCab.On);
                if (euroCab != null)
                {
                    Rush(You.transform.position); yield return snap("2793-the-cab", 0.3f); float v = euroCab.V; Time.captureDeltaTime = 0.05f; Hud.Stick.ShotPush = new Vector2(0, -1); for (int i = 0; i < 30; i++) yield return null; Check($"it brakes ({v:0.0} to {euroCab.V:0.0} m/s)", euroCab.V < v - 1);
                    euroCab.S = euroCab.Mark - euroCab.Way * 420; euroCab.V = 24; yield return null; Time.captureDeltaTime = 0; Rush(You.transform.position); yield return snap("2794-coming-in", 0.1f); Time.captureDeltaTime = 0.05f; bool shot = false;
                    for (int i = 0; i < 3000 && euroCab != null && !euroCab.Easing; i++) { float gap = (euroCab.Mark - euroCab.S) * euroCab.Way, need = euroCab.V * euroCab.V / (2 * Mathf.Max(0.3f, gap)); Hud.Stick.ShotPush = new Vector2(0, euroCab.V < 1.2f && gap > 1 ? 0.3f : Mathf.Clamp(-need / 3.1f / 1.15f * (need > 0.9f ? 1.1f : 0.6f), -1, 0)); if (!shot && gap < 9) { shot = true; Time.captureDeltaTime = 0; yield return snap("2795-at-the-board", 0.1f); Time.captureDeltaTime = 0.05f; } yield return null; }
                    Hud.Stick.ShotPush = Vector2.zero; Check("stopped at the board, " + Save.railStop + " cm off", Save.railStop >= 0 && Save.railStop < 1200); for (int i = 0; i < 300 && euroCab != null; i++) yield return null; Time.captureDeltaTime = 0; Check("the seat's given back at the platform", euroCab == null && EuroAboard && euroDo[first].Stop >= 0);
                }
                euroTime = first * line.Round / 2 + EuroRail.Dwell + line.Ride * 0.4f; yield return null; euroSeat = -1;
            }
            if (euroSeat >= 0) EuroStand(); yield return null; Check("stood up in the aisle", EuroAboard && euroSeat < 0);
            euroCar = 2; euroLocal = new Vector3(0.45f, EuroRail.FloorY, 1.5f); euroLast = You.transform.position = euroCars[first, 2].T.TransformPoint(euroLocal); yield return null; Rig.Yaw = euroCars[first, 2].T.eulerAngles.y + 200; Rig.Snap(); yield return snap("1426-bar-car", 1.2f);
            Check("still aboard in the bar car", EuroAboard && euroCar == 2); CameraRig.ThirdPerson = true;

            // Skip the rest: the clock goes on, and there's Venice.
            skipFlight = true; yield return null; yield return null; yield return Until(() => euroDo[first].Stop == 1, 20); Check("skipped to Venice", euroDo[first].Stop == 1 && EuroAboard); Rush(You.transform.position);
            float gone = (Save.day - day) * 1440 + Save.minute - minute; Note($"clock moved {gone:0} minutes (part of the ride was jumped over by the test)"); Check("the clock moved on", gone > 10 && gone < 480);
            yield return Until(() => euroOpen[first] > 0.9f, 10); int out2 = line.Stops[1].Side[first] * (Town.TrainTurned(1) ? -1 : 1); car = euroCars[first, 1].T; euroCar = 1; euroLocal = new Vector3(out2 * 1.1f, EuroRail.FloorY, Town.TrainDoorZ); euroLast = You.transform.position = car.TransformPoint(euroLocal);
            var leave = Flat(car.TransformDirection(new Vector3(out2, 0, 0))); walked = 0; while (EuroAboard && walked < 3) { walked += 0.06f; You.transform.position += leave.normalized * 0.06f; yield return null; }
            Check("stepped off", !EuroAboard); Check("onto the platform in Venice", Town.Walkable(You.transform.position) && (Flat(You.transform.position - line.Stops[1].Track)).magnitude < 190); Rig.Yaw = Mathf.Atan2(leave.x, leave.z) * Mathf.Rad2Deg; Rig.Snap(); yield return snap("1427-stepped-off-in-venice", 1.2f);
            Check("solid ground under you", Mathf.Abs(You.transform.position.y) < 0.05f || Mathf.Abs(You.transform.position.y - Abroad.H(You.transform.position.x, You.transform.position.z)) < 0.05f);

            // ----- On foot from the street to the platforms, both stations, by the game's own way finding.
            for (int s = 0; s < 2; s++)
            {
                var stop = line.Stops[s]; for (int t = 0; t < 2; t++) { Stand(stop.Front, stop.FrontYaw); yield return null; var to = stop.Places[t]; You.WalkTo(to); float best = 1e9f, time = 0; while (time < 60) { time += Time.deltaTime; best = Mathf.Min(best, Flat(You.transform.position - to).magnitude); if (best < 1.5f) break; yield return null; } if (best >= 1.5f) Note($"    got to {You.transform.position.x - land.Origin.x:0.0},{You.transform.position.z - land.Origin.y:0.0}"); Check($"walked from the street to platform {t + 1} of {stop.Name}", best < 1.5f); }
            }
            Stand(line.Stops[0].Front, 180); yield return null; OpenTravelApp(); yield return snap("1428-travel-app", 1.5f); Hud.CloseModal(); OpenMap(); yield return snap("1429-map", 1.5f); Hud.CloseModal();

            // The gates: shut for you, open for a train.
            foreach (var on in new[] { false, true }) { euroTime = on ? EuroRail.Dwell + 6 : EuroRail.Dwell + line.Ride / 2; for (int i = 0; i < 4; i++) yield return null; yield return new WaitForSeconds(2.2f); float turned = Mathf.Abs(Mathf.DeltaAngle(euroGates[0].eulerAngles.y, line.Gates[0].yaw)); Note($"gate 1 turned {turned:0} degrees with the train {(on ? "leaving" : "far away")}"); if (on) Check("gate opens for the train", turned > 60); }
            Note($"{PerfLog.UsedGb:0.00} GB used, {Abroad.MemMB} MB reserved at the end"); Note(bad == 0 ? "PASS" : "FAILED: " + bad); Rig.Mode = CameraRig.View.Overview;
        }

        /// The time at which a train is at the spot of the line nearest to p.
        static float TrainAt(EuroRail line, Vector3 p)
        {
            line.Off(new Vector2(p.x, p.z), out float want); float best = 1e9f, at = 0; for (float t = EuroRail.Dwell; t < EuroRail.Dwell + line.Ride; t += 0.1f) { float d = Mathf.Abs(line.Train(0, t).S - want); if (d < best) { best = d; at = t; } } return at;
        }
    }
}
