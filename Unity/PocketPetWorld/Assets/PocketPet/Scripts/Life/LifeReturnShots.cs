using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    public partial class Life
    {
        /// Tour "comeback": leaves the game in several places, starts over at home with the save written there, and looks where that puts you.
        IEnumerator ComeBackShots(Func<string, float, IEnumerator> snap, string folder)
        {
            string report = ""; int bad = 0, shot = 1810; void Check(string what, bool ok, string how = "") { if (!ok) bad++; report += (ok ? "PASS  " : "FAIL  ") + what + (how != "" ? "  (" + how + ")" : "") + "\n"; System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "comeback-report.txt"), report); }
            Hud.CloseModal(); if (InCar) ExitCar(); You.ResetAll(); Save.created = Save.carClaimed = true; Save.jail = ""; Save.wanted = 0; Save.day = 12; Save.minute = 14 * 60; Weather.Force = 0; You.Grid = null;
            // What closing and opening the game does: only what's in the save's file is left, you're at home, and the car's in the driveway.
            IEnumerator Again(string name, bool expect, Vector3 want, bool car)
            {
                LeavingNow(); var words = JsonUtility.ToJson(Save); var was = JsonUtility.FromJson<LifeSave>(words); bool kept = was.leftAt > 0;
                if (InCar) { MyCar.Stop(); ExitCar(); } You.ResetAll(); You.Grid = null; You.Place(new Vector3(4.5f, 0, 1.8f), 0); var (spot, yaw) = CarHomeSpot(0); PutOwnCar(spot, yaw); yield return new WaitForSecondsRealtime(1.5f);
                foreach (var f in typeof(LifeSave).GetFields()) if (f.Name.StartsWith("left")) f.SetValue(Save, f.GetValue(was));
                cameBackAt = null; AskComeBack(); string how = comeBack ? ComeBack() : "stays at home"; yield return new WaitForSecondsRealtime(3);
                float off = Flat(MePos - want).magnitude, up = Mathf.Abs(MePos.y - want.y);
                Check(name, expect ? kept && off < 1.5f && up < 0.6f && InCar == car : !kept || !InCar && Flat(MePos - new Vector3(4.5f, 0, 1.8f)).magnitude < 4, how + $", {off:0.0} m off, {up:0.00} m up or down"); yield return snap(shot++ + "-" + name.Replace(' ', '-'), 1);
            }
            Vector3 Street(float x, float z) => new Vector3(x, 0, z);
            void Foot(Vector3 at, float yaw) { if (InCar) { MyCar.Stop(); ExitCar(); } You.ResetAll(); You.Grid = null; You.Place(at, yaw); Rig.Snap(); }
            float walk = -53.5f; while (walk > -58 && !Town.Walkable(Street(20, walk))) walk -= 0.5f; Foot(Street(20, walk), 90); PutOwnCar(Street(30, -57), 90); yield return null; var walked = MePos; var parked = MyCar.transform.position;
            yield return Again("on foot on Main Street", true, walked, false); Check("your car is where you parked it", Flat(MyCar.transform.position - parked).magnitude < 0.5f);
            leftOff = null; KeepSpot(); LeavingNow(); Check("leaving again without a step means home next time", Save.leftAt == 0); cameBackAt = null;
            // In a wall: beside it.
            Vector3 wall = Street(20, walk); while (wall.z < -40 && Town.Walkable(wall)) wall.z += 0.5f; wall.z += 0.5f; Save.leftAt = UnixNow; Save.leftLand = ""; Save.leftCar = Save.leftParked = false; Save.leftX = wall.x; Save.leftY = 0; Save.leftZ = wall.z; comeBack = true;
            string beside = ComeBack(); Check("in a wall you stand beside it", Town.Walkable(MePos) && Flat(MePos - wall).magnitude < 4.5f, beside); cameBackAt = null; Save.leftAt = 0;
            PutOwnCar(Street(60, -61), 90); EnterCar(); yield return new WaitForSecondsRealtime(1); yield return Again("driving on Main Street", true, MePos, true);
            var road = new Vector3(-1100, 0.05f, PocketPet.Town.I10WEndZ + PocketPet.Town.DiagOff); road.y = PocketPet.Town.GroundY(road.x, road.z, 99); if (!InCar) EnterCar(); MyCar.Stop(); MyCar.transform.SetPositionAndRotation(road, Quaternion.Euler(0, 270, 0)); yield return new WaitForSecondsRealtime(1); yield return Again("driving on I-10", true, MePos, true);
            Foot(Street(20, -53.5f), 90); cameBackAt = null; leftOff = null; KeepSpot(); Check("outside is kept", leftOff != null); var door = MePos; var room = Save.jail; Save.jail = "x"; You.Place(Street(300, 0), 0); KeepSpot(); Save.jail = room; Check("somewhere it can't start, the last good place counts", Flat(leftOff.At - door).magnitude < 0.5f, leftOff.At.ToString("0"));
            Save.leftAt = UnixNow - 3 * 3600; AskComeBack(); Check("after three hours it starts at home", !comeBack); comeBack = false;
            // The Vipers on a block of yours, at two in the afternoon: three of them, standing where you can get to.
            for (int b = 0; b < 6; b++)
            {
                Save.dealOn = true; Save.turf[b] = 1; Save.turfHit = b; Save.turfHitDay = Save.day; Foot(BlockAt(b) + new Vector3(0, 0, -6), 0); CrewTick(false); yield return new WaitForSecondsRealtime(2);
                bool open = rival != null && Town.Walkable(rival.transform.position); Check("the Vipers wait by day on " + BlockName(b), rival != null && rivalThing != null && rivalGang.Count == 2 && open, rival == null ? "nobody" : open ? "" : "in a wall"); if (b < 3) yield return snap(1820 + b + "-vipers-" + b, 1);
                Save.turf[b] = 0; Save.turfHit = -1; CrewTick(false); Check("and are gone once it's settled", rival == null && rivalGang.Count == 0);
            }
            Save.dealOn = false; CrewTick(false);
            // The West: the land is put up the way a launch does it.
            foreach (bool car in new[] { false, true })
            {
                var land = Abroad.Coast; Save.abroad = "west"; Save.leftAt = 0; comeBack = false; if (InCar) { MyCar.Stop(); ExitCar(); } var e = ResumeAbroad(); while (e.MoveNext()) yield return e.Current; yield return new WaitForSecondsRealtime(2);
                var at = West.W(-120, West.TownY, 214); if (car) { at = West.W(-200, West.TownY, 64); Abroad.Feet = West.TownY; EnterCar(); MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, West.Yaw, 0)); MyCar.Stop(); } else { You.Place(at, 0); Abroad.Feet = West.TownY; Rig.Snap(); }
                yield return new WaitForSecondsRealtime(3); cameBackAt = null; var want = MePos; LeavingNow(); Check("the West is kept", Save.leftAt > 0 && Save.leftLand == "west");
                if (InCar) { MyCar.Stop(); ExitCar(); } var left = Save.leftAt; land.Root.gameObject.SetActive(false); Abroad.Here = null; You.Place(new Vector3(4.5f, 0, 1.8f), 0); Save.abroad = "west"; AskComeBack(); float t = Time.realtimeSinceStartup;
                e = ResumeAbroad(); while (e.MoveNext()) yield return e.Current; t = Time.realtimeSinceStartup - t; yield return new WaitForSecondsRealtime(3); float off = Flat(MePos - want).magnitude, up = Mathf.Abs(MePos.y - want.y);
                string name = car ? "driving in Santa Monica" : "on foot in Santa Monica"; Check(name, off < 1.5f && up < 0.6f && InCar == car, $"{off:0.0} m off, {up:0.00} m up or down, {t:0.0} s"); yield return snap(shot++ + "-" + name.Replace(' ', '-'), 1);
            }
            report += bad == 0 ? "ALL PASS\n" : bad + " FAILED\n"; System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "comeback-report.txt"), report);
        }
    }
}
