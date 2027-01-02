using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// The "suitwest" tour: the suit up close, then from Cliffside Manor to a house in Pacific Palisades with the way in the helmet,
    /// through the clouds, down on the street, out, back in, and home again. Pictures 4100 and up, suitwest-report.txt.
    public partial class Life
    {
        IEnumerator SuitWestShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int failed = 0, pic = 4100; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "suitwest-report.txt"), log.ToString()); } void Check(string what, bool ok, string got = "") { if (!ok) failed++; Note((ok ? "PASS " : "FAIL ") + what + (got == "" ? "" : ": " + got)); }
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            var errors = new List<string>(); Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); }; Application.logMessageReceived += hook;
            int drawn = Rig.Cam.cullingMask; bool blind = false; void Blind(bool on) { blind = on; Rig.Cam.cullingMask = on ? 0 : drawn; }
            IEnumerator Still(string name) { Time.timeScale = 0; Rig.Cam.cullingMask = drawn; yield return null; yield return null; yield return snap(pic++ + "-" + name, 0); Note($"    picture {pic - 1} {name}: draws {draws.LastValue}, triangles {tris.LastValue / 1000}k, {PerfLog.UsedGb:0.00} GB"); if (blind) Rig.Cam.cullingMask = 0; Time.timeScale = 1; }
            IEnumerator Go(float s, Func<bool> until = null) { while (s > 0 && (until == null || !until())) { s -= Time.deltaTime; yield return null; } }

            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.day = 31; Save.minute = 11 * 60; Save.hounds = 12; Save.beachHomes[ManorHome] = 0; Save.suits = new SuitSave { next = 15, flown = true }; suitMade = false; SuitAway(); for (int i = 0; i < Save.needs.Length; i++) Save.needs[i] = 60; Rig.SetFirstPerson(false); CameraRig.ThirdPerson = true; Time.captureDeltaTime = 1 / 30f;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Bounds = Town.CamBounds; var court = OnGround(Manor.Court); You.Place(court, 0); Rig.Snap(); yield return Go(2); CallSuit(); yield return Go(9, () => suitThing != null && suitComing < 0); Check("the suit came", suit != null && suitThing != null); if (suit == null) yield break; yield return Go(1.5f);

            // The suit itself, from close by, in the sun.
            You.gameObject.SetActive(false); var face = suit.transform; Hud.SetFight(true); Rig.Mode = CameraRig.View.Scope; foreach (var (name, turn, high, far, look, fov) in new[] { ("front", 20f, 1.2f, 3.4f, 1.0f, 40f), ("bust", -28f, 1.75f, 1.25f, 1.62f, 40f), ("back", 160f, 1.5f, 3.2f, 1.1f, 40f), ("side", 78f, 1.3f, 1.9f, 1.25f, 40f), ("hand", 40f, 0.95f, 0.95f, 0.95f, 40f) })
            {
                var at = face.position + Quaternion.Euler(0, face.eulerAngles.y + turn, 0) * Vector3.forward * far + Vector3.up * high; var p = face.position + Vector3.up * look + (name == "hand" ? face.right * 0.3f : Vector3.zero); Rig.Cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(p - at)); Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f; yield return Still("suit-" + name);
            }
            You.gameObject.SetActive(true); Hud.SetFight(false); Rig.Mode = CameraRig.View.Overview; Rig.Snap();

            // Pick the house in the Palisades on the map, and put the suit on.
            var casa = EveryPlace.FirstOrDefault(p => p.Name == "Casa Albright"); Check("the house is on the list", casa != null); if (casa == null) yield break; TakeMeThere(casa); yield return Go(1); Check("a way is set", waypoint != null, waypointName); yield return Still("on-foot-the-light");
            WearSuit(); Check("in the suit", suitOn); SuitView(false); var hand = new SuitFlight.Hands(); suitHands = () => hand; Note($"the gate is {Flat(CloudGate(false) - suitFly.Pos).magnitude:0} m off");
            hand = new SuitFlight.Hands { Up = true, Yaw = suitYaw }; yield return Go(4, () => suitFly.Pos.y > FlyFloor(suitFly.Pos) + 45); hand.Up = false; hand.Yaw = Yaw(suitFly.Pos, CloudGate(false)); yield return Go(1.5f); yield return Still("outside-the-way"); SuitView(true); yield return Go(0.5f); yield return Still("helmet-the-way"); hand.Yaw += 75; yield return Go(1); yield return Still("helmet-off-to-the-side");

            // A pilot: up over what's in the way, flat out, and down on the spot.
            Vector3 stuckAt = default; float stuck = 0, rise = 0; void Fly(Vector3 to, float over)
            {
                var f = suitFly; var gap = to - f.Pos; float flat = Flat(gap).magnitude; hand = new SuitFlight.Hands { Yaw = flat > 1.5f ? Yaw(f.Pos, to) : suitYaw }; if (f.Now == SuitFlight.Way.Stand && flat > 7) { hand.Up = true; return; }
                if (flat > 60) { if ((f.Pos - stuckAt).magnitude > 8) { stuckAt = f.Pos; stuck = 0; } else if ((stuck += Time.deltaTime) > 2.5f) { stuck = 0; rise = Time.time + 3; } if (Time.time < rise) { hand.Up = true; return; } float high = PocketPet.Num.Max(FlyFloor(f.Pos + Flat(f.Vel) * 2) + over, FlyFloor(to) + over * 0.6f, 60); hand.Rim = f.Heat < 0.93f; hand.Stick = Vector2.up; hand.Pitch = Mathf.Clamp((high - f.Pos.y) * 1.2f, -35, 50); return; }
                if (f.Now == SuitFlight.Way.Cruise) return; hand.Stick = new Vector2(0, flat > 1 ? Mathf.Clamp(flat / 12, 0.14f, 1) : 0); hand.Down = flat < 5;
            }
            void Went(string what) => Note($"  {what}: {suitFly.Pos:0}, {suitFly.Speed * SuitFlight.ToMph:0} mph, {PerfLog.UsedGb:0.00} GB");
            float gb = PerfLog.UsedGb, top = gb; SuitView(false); Blind(true); yield return Go(2, null); float from = Time.time; bool shown = false; while (!InClouds && Time.time - from < 90) { top = Mathf.Max(top, PerfLog.UsedGb); Fly(CloudGate(false), 110); yield return null; if (!shown && suitFly.Now == SuitFlight.Way.Cruise && suitFly.Speed > 55) { shown = true; SuitView(true); yield return Go(0.3f); yield return Still("helmet-flat-out"); SuitView(false); yield return Go(1.2f); yield return Still("outside-flat-out"); } }
            Check("into the clouds", InClouds, $"{Time.time - from:0} s"); Went("clouds"); if (!InClouds) { foreach (string e in errors) Note(e); yield break; } hand = new SuitFlight.Hands { Yaw = suitYaw, Rim = true, Stick = Vector2.up };
            yield return Go(5, () => cloudK > 0.5f); yield return Still("clouds-closing"); yield return Go(5, () => cloudStep == 2); yield return Go(0.4f); yield return Still("in-the-white"); float real = Time.realtimeSinceStartup; while (cloudStep == 2 && Time.realtimeSinceStartup - real < 60) { top = Mathf.Max(top, PerfLog.UsedGb); yield return null; }
            Check("over the West", SuitWestern && Abroad.Here == Abroad.Coast, $"{CloudTook:0.0} s in the white, land whole {westWhole}"); Went("out"); Check("the way goes on to the house", waypoint != null && waypointName == "Casa Albright", waypointName + " " + waypoint); yield return Go(1); yield return Still("clouds-opening"); yield return Go(3, () => !InClouds); yield return Still("over-santa-monica"); SuitView(true); yield return Go(0.4f); yield return Still("helmet-santa-monica"); SuitView(false);
            from = Time.time; var door = waypoint ?? suitFly.Pos; bool near = false; while (waypoint != null && Time.time - from < 120) { top = Mathf.Max(top, PerfLog.UsedGb); Fly(door, 70); yield return null; if (!near && Flat(door - suitFly.Pos).magnitude < 420) { near = true; yield return Still("coming-up-on-it"); SuitView(true); yield return Go(0.3f); yield return Still("helmet-coming-up-on-it"); SuitView(false); } }
            hand = new SuitFlight.Hands { Yaw = suitYaw }; Check("down at the house", waypoint == null && suitFly.Now == SuitFlight.Way.Stand, $"{Flat(door - suitFly.Pos).magnitude:0.0} m from the door, {Time.time - from:0} s, {suitFly.Now}"); Went("down"); yield return Go(1.5f); yield return Still("at-the-house"); Check("you can get out here", SuitDoorOk());

            // Out on your feet, a few steps, and the suit called over.
            LeaveSuit(); yield return Go(1.5f); Blind(false); Check("out of it", !suitOn && !InPlane && Town.Walkable(You.transform.position), $"{You.transform.position:0.0}, feet {Abroad.Feet:0.0}"); yield return Still("out-on-the-street"); SuitAway(); CallSuit(); yield return Go(9, () => suitThing != null && suitComing < 0); Check("it comes when you call it", suitThing != null && suit != null, suit != null ? $"{Flat(suit.transform.position - You.transform.position).magnitude:0.0} m off at {suit.transform.position.y:0.0}" : "no suit"); yield return Still("called-out-west");

            // And home.
            TakeMeThere("Cliffside Manor", "", Manor.Court, 0); yield return Go(1); Check("a way home", waypoint != null, waypointName); WearSuit(); SuitView(false); Blind(true); from = Time.time; while (suitOn && !InClouds && Time.time - from < 120) { Fly(CloudGate(true), 90); yield return null; } Check("into the clouds again", InClouds, $"{Time.time - from:0} s"); Went("clouds"); real = Time.realtimeSinceStartup; while (InClouds && cloudStep < 3 && Time.realtimeSinceStartup - real < 60) { top = Mathf.Max(top, PerfLog.UsedGb); yield return null; } Check("home", Abroad.Here == null && suitFly.Pos.z > -5000, $"{CloudTook:0.0} s in the white"); yield return Go(4, () => !InClouds); yield return Still("home-again");
            from = Time.time; door = waypoint ?? suitFly.Pos; while (waypoint != null && Time.time - from < 90) { top = Mathf.Max(top, PerfLog.UsedGb); Fly(door, 70); yield return null; } hand = new SuitFlight.Hands { Yaw = suitYaw }; Check("down at the manor", waypoint == null, $"{Flat(door - suitFly.Pos).magnitude:0.0} m, {suitFly.Now}"); Went("down"); yield return Go(3); yield return Still("at-the-manor"); LeaveSuit(); yield return Go(1); Blind(false); Check("out at home", !suitOn && Abroad.Here == null && Town.Walkable(You.transform.position)); suitHands = null;
            Application.logMessageReceived -= hook; Note($"memory {gb:0.00} GB before, {top:0.00} at most, {PerfLog.UsedGb:0.00} now"); Check("no errors", errors.Count == 0, string.Join("\n", errors)); Note(failed == 0 ? "ALL PASSED" : failed + " FAILED");
        }
    }
}
