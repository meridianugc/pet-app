using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "buildhome" (LifeShipShots.cs runs it, because a built house is walked like a ship): buys the lot on Maple Lane from
    /// its sign, draws rooms, walls, doors, windows, stairs and a terrace with a finger on the screen, colors and takes away, undoes,
    /// steps inside, puts up the ready-made house, pays, and walks into every room of it. Report: buildhome-report.txt.
    public partial class Life
    {
        IEnumerator BuildHomeShots(Func<string, float, IEnumerator> snap, Action<string> note, Action<string, bool, string> check, Action<Vessel> built)
        {
            void Check(string what, bool ok, string more = "") => check(what, ok, more); IEnumerator Wait(int n) { for (int i = 0; i < n; i++) yield return null; }
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            buildDriven = true; Save.money = 2000000; Save.dirty = 0; var lot = HomeLots[0]; var h = HomeOn(lot); yield return Wait(5); Check("the lot is there", lot.Root != null && lot.Signs != null);
            // From the sidewalk, through your own eyes. The view follows your body for a moment after you're put somewhere: aim again then.
            void Aim(Vector3 local, Vector3 look) { var to = lot.Root.TransformPoint(look) - lot.Root.TransformPoint(local) - Vector3.up * 1.65f; float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; Rig.ShoulderFrom(yaw); Rig.Yaw = yaw; Rig.ShoulderPitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg; Rig.Snap(); }
            IEnumerator Settled(Vector3 local, Vector3 look) { Stand(local, look); for (float t = 0; t < 1; t += Time.deltaTime) yield return null; Aim(local, look); yield return Wait(2); Aim(local, look); }
            void Stand(Vector3 local, Vector3 look) { Vessel.Here = null; ParkingGarage.FootY = 0; var at = lot.Root.TransformPoint(local); at.y = 0; You.ResetAll(); You.Place(at, 0); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Aim(local, look); }
            yield return Settled(V3(9, 0, -1.4f), V3(11, 1.4f, 1)); yield return snap("2000-lot-sign", 1.5f); yield return Settled(V3(-3, 0, -4), V3(2, 1, 20)); yield return snap("2001-lot", 1);
            var sign = lot.Signs.GetComponentInChildren<Thing>(); Check("the sign can be tapped from the sidewalk", Vessel.Reaches(sign) && CanTouch(sign)); int money = Save.money; sign.Acts[0].OnDone(this); yield return null; Check("the lot's wheel opens", Hud.Dial != null); yield return snap("2002-buy", 1); Hud.Dial?.Find("Buy the lot")?.Pick(); yield return Wait(3); Check("bought", h.owned && Save.money == money - lot.Price, "$" + (money - Save.money)); Check("the building screen is up", Building);
            yield return new WaitForSecondsRealtime(3); yield return snap("2003-start", 1); var pick = Hud.Dial?.Find("Empty lot"); Hud.CloseMenu(); pick?.Pick(); yield return Wait(3);

            Vector2 At(float x, float z, float up = 0) { BuildCamera(); return Rig.Cam.WorldToScreenPoint(lot.Root.TransformPoint(V3(x, HomePlan.FloorY(buildLevel) + up, z))); }
            IEnumerator Draw(Vector2 a, Vector2 b, string name = null) { BuildDown(a); for (int i = 1; i <= 5; i++) { BuildDrag(Vector2.Lerp(a, b, i / 5f)); yield return null; } if (name != null) yield return snap(name, 0.3f); BuildUp(b); yield return Wait(2); }
            IEnumerator Settle() { for (int i = 0; i < 60 && Mathf.Abs(buildUp - HomePlan.FloorY(buildLevel)) > 0.01f; i++) { BuildCamera(); yield return null; } }
            int Gaps() => buildPlan.Gaps.Count; money = Save.money; yield return Settle();
            yield return Draw(At(-6, 8), At(2, 15), "2004-drawing-a-room"); Check("a room", buildPlan.Rooms[0] == 1 && buildBill > 0, buildPlan.Rooms[0] + " rooms, $" + buildBill); yield return Draw(At(2, 9), At(7, 15)); Check("a second room beside it", buildPlan.Rooms[0] == 2, buildPlan.Rooms[0] + " rooms");
            PickTool(BuildTool.Wall); yield return Draw(At(-6, 12), At(2, 12), "2005-drawing-a-wall"); Check("a wall splits it", buildPlan.Rooms[0] == 3, buildPlan.Rooms[0] + " rooms");
            OpenPieceDial(); yield return new WaitForSecondsRealtime(6); yield return snap("2006-wheel", 1); pick = Hud.Dial.Find("Doors"); Hud.CloseMenu(); pick.Pick(); yield return new WaitForSecondsRealtime(4); yield return snap("2007-doors", 1); pick = Hud.Dial.Find("Front door"); Hud.CloseMenu(); pick.Pick(); yield return Wait(2);
            yield return Draw(At(-3, 9.5f), At(-2, 8, 1), "2008-placing-a-door"); Check("a front door", Gaps() == 1); buildGap = 3; yield return Draw(At(-2, 13), At(-2, 12, 1)); Check("an inside door", Gaps() == 2); yield return Draw(At(1, 13), At(2, 13.5f, 1)); Check("a door to the second room", Gaps() == 3);
            GapDial(false); yield return new WaitForSecondsRealtime(4); yield return snap("2009-windows", 1); Hud.CloseMenu(); buildGap = 9; PickTool(BuildTool.Gap); yield return Draw(At(-2, 14), At(-2, 15, 1)); Check("a glass wall", Gaps() == 4); buildGap = 5; yield return Draw(At(-5, 10), At(-6, 10, 1)); Check("a window", Gaps() == 5);
            PickTool(BuildTool.Stairs); yield return Draw(At(4, 11), At(4.5f, 12), "2010-placing-stairs"); Check("stairs, and a story above them", buildPlan.Stairs.Count == 1 && buildPlan.Rooms[1] == 1, buildPlan.Stairs.Count + " stairs, " + buildPlan.Rooms[1] + " rooms up there");
            BuildLevelBy(1); yield return Settle(); PickTool(BuildTool.Floor); buildFloor = 6; yield return Draw(At(2, 9), At(-3, 15), "2011-drawing-a-terrace"); Check("a terrace over the first room", buildPlan.Slab[1, 24, 24] > 0 && !buildPlan.Inside(1, 24, 24)); buildGap = 2; PickTool(BuildTool.Gap); yield return Draw(At(2.5f, 13), At(2, 12.5f, 1)); Check("a slider onto it", Gaps() == 6, Gaps() + " in");
            paintWhat = 0; buildClad = 2; PickTool(BuildTool.Paint); buildYaw = lot.Yaw + 35; BuildCamera(); yield return Draw(At(5.5f, 9, 1.4f), At(5.5f, 9, 1.4f)); Check("cedar on one wall", Enumerable.Range(0, 52).Any(x => buildPlan.EX[1, x, 18].On && buildPlan.EX[1, x, 18].O == 2)); yield return snap("2012-upstairs", 0.5f);
            buildRoof = true; ShowLevels(); yield return snap("2013-with-the-roof-on", 0.5f); buildRoof = false; ShowLevels();
            // Moving, taking away, undoing.
            BuildLevelBy(-1); yield return Settle(); PickTool(BuildTool.Hand); var door = buildPlan.Gaps.Find(g => g.k == 0); float was = door.m; yield return Draw(At(buildPlan.X(door.m * 0.5f), 8, 1), At(buildPlan.X(door.m * 0.5f) - 2, 8, 1), "2014-sliding-the-door"); door = buildPlan.Gaps.Find(g => g.k == 0); Check("the door slid along", door != null && Mathf.Abs(door.m - was) >= 6, was + " to " + door?.m);
            int bill = buildBill, gaps = Gaps(); PickTool(BuildTool.Take); var win = buildPlan.Gaps.Find(g => g.k == 5); var spot = At(-6, win.m * 0.25f, 1.6f); yield return Draw(spot, spot); Check("a tap takes a piece away", Gaps() == gaps - 1, gaps + " to " + Gaps()); BuildUndo(); yield return Wait(2); Check("undo brings it back at the same price", Gaps() == gaps && buildBill == bill, "$" + buildBill + " and $" + bill); Check("nothing is paid yet", Save.money == money);
            yield return Draw(At(-6, 8), At(2, 15)); int left = buildPlan.Rooms[0]; Check("a box takes away a whole room", left == 1, left + " left"); BuildUndo(); yield return Wait(2);
            // Eye level.
            buildFocus = lot.Root.TransformPoint(V3(-2, 0, 10)); StepInsideHome(); yield return Wait(4); Check("step inside puts you in the room", Vessel.Here == lot.Look.V && !Building, Vessel.Here == null ? "outside" : ""); yield return snap("2015-step-inside", 1.5f); var back = buildUi != null ? buildUi.GetComponentInChildren<UnityEngine.UI.Button>() : null; Check("a button to go on building", back != null); back?.onClick.Invoke(); yield return Wait(3); Check("back on the building screen", Building);
            // A drawing you walk away from is still there.
            string draft = h.draft; Check("the drawing is kept", !string.IsNullOrEmpty(draft)); var again = JsonUtility.FromJson<BuiltHome>(draft); var a0 = new HomePlan(lot.NX, lot.NZ).Read(again).Pieces(); var b0 = buildPlan.Pieces(); Check("and reads back the same", a0.Count == b0.Count && a0.Keys.All(b0.ContainsKey), a0.Count + " and " + b0.Count + " pieces"); LeaveBuild(); yield return Wait(2); Check("saved for later: nothing stands, nothing paid", h.Empty && Save.money == money && Vessel.All.IndexOf(lot.Look.V) < 0); StartBuild(lot); yield return Wait(2); Check("and picked up again", buildPlan.Pieces().Count == b0.Count && Hud.Dial == null);
            // The ready-made house.
            Remember(); buildPlan.Starter(); BuildChanged(); buildRoof = true; ShowLevels(); buildFar = 46; buildPitch = 38; buildYaw = lot.Yaw + 32; yield return Settle(); yield return snap("2016-ready-made", 1); buildRoof = false; buildPitch = 60; ShowLevels(); yield return snap("2017-ready-made-open", 0.5f); BuildLevelBy(1); yield return Settle(); yield return snap("2018-ready-made-upstairs", 0.5f); RoofDial(); yield return new WaitForSecondsRealtime(5); yield return snap("2019-roofs", 0.5f); Hud.CloseMenu(); FinishDial(0, false); yield return new WaitForSecondsRealtime(5); yield return snap("2020-outside-walls", 0.5f); Hud.CloseMenu();
            bill = buildBill; Remember(); BuildChanged(false); var clock = System.Diagnostics.Stopwatch.StartNew(); StandHome(lot, buildPlan); note("INFO  the whole house goes up in " + clock.ElapsedMilliseconds + " ms, " + lot.Look.Triangles + " triangles"); AskBuildDone(); yield return snap("2021-done", 1); pick = Hud.Dial.Find("Build it"); Hud.CloseMenu(); pick.Pick(); yield return Wait(3);
            Check("paid for once", Save.money == money - bill, "$" + (money - Save.money) + " for $" + bill); Check("the house stands", !h.Empty && !Building && Vessel.All.Contains(lot.Look.V)); SetSpeed(1); yield return new WaitForSecondsRealtime(1);
            foreach (var (name, from, look) in new[] { ("2022-street", V3(-9, 0, -5), V3(1, 2.6f, 14)), ("2023-front-door", V3(1.5f, 0, 5), V3(-0.3f, 1.7f, 9)), ("2024-corner", V3(11.5f, 0, 1), V3(0, 2.6f, 16)), ("2025-garden", V3(-9, 0, 37), V3(0, 2.4f, 22)) }) { yield return Settled(from, look); yield return snap(name, 1.5f); note($"INFO  {name}: draws {draws.LastValue}, triangles {tris.LastValue}"); Check(name + ": you stand where you should", (lot.Root.InverseTransformPoint(You.transform.position) - from).magnitude < 0.5f); }
            built(lot.Look.V);
        }

        IEnumerator BuiltHomeAfter(Func<string, float, IEnumerator> snap, Action<string> note, Action<string, bool, string> check)
        {
            // The save, written and read again, builds the same house.
            var lot = HomeLots[0]; var copy = JsonUtility.FromJson<LifeSave>(JsonUtility.ToJson(Save)); var h = copy.builtHomes?.Find(b => b.lot == lot.Key); var now = lot.Plan.Pieces(); var then = h == null ? null : new HomePlan(lot.NX, lot.NZ).Read(h).Pieces(); check("the save keeps the house", then != null && h.owned && then.Count == now.Count && then.Keys.All(now.ContainsKey), (then?.Count ?? 0) + " of " + now.Count + " pieces");
            // At night, from the street.
            float minute = Save.minute; Save.minute = 21 * 60 + 30; Vessel.Here = null; ParkingGarage.FootY = 0; var at = lot.Root.TransformPoint(V3(-7, 0, -3)); at.y = 0; You.Place(at, 0); var to = lot.Root.TransformPoint(V3(1, 2.8f, 14)) - at - Vector3.up * 1.65f; Rig.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; Rig.ShoulderFrom(Rig.Yaw); Rig.ShoulderPitch = -6; Rig.Snap(); yield return snap("2030-night", 3);
            var v = lot.Look.V; You.Place(v.Board(new Vector2(-6.8f, 18.2f), 0.2f), 0); to = v.World(4, 1.2f, 24) - You.transform.position - Vector3.up * 1.65f; Rig.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; Rig.ShoulderFrom(Rig.Yaw); Rig.ShoulderPitch = 4; Rig.Snap(); yield return snap("2031-night-living", 2); Save.minute = minute;
            // Changing a finished house: what you take out pays half.
            Vessel.Here = null; ParkingGarage.FootY = 0; You.Place(at, 0); int money = Save.money; StartBuild(lot); yield return null; Remember(); buildPlan.Gaps.RemoveAll(g => g.k == 9); buildPlan.Clean(); BuildChanged(); int bill = buildBill; check("taking out old glass walls pays half", bill < 0, "$" + bill); EndBuild(false); yield return null; check("putting it all back costs nothing", Save.money == money && lot.Plan.Pieces().Count == now.Count, "");
        }
    }
}
