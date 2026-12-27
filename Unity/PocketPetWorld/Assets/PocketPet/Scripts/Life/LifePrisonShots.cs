using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours "prison" (pictures 1560-1599) and "eyesprison" (1600-1639, through your own eyes): an arrest for small
    /// things and one for big ones, the photograph, the lawyer, bail and missing court, the trial both ways, and a day in Red
    /// Mesa: meals, laundry, the yard, a fight, the hole, the truck, and walking out of the gate. Report: prison-report.txt.
    public partial class Life
    {
        /// Pays the fine and walks out, for tours that only want to be arrested.
        IEnumerator OutOfTheStation()
        {
            Save.money = Mathf.Max(Save.money, 20000); System.Array.Clear(Save.raps, 0, Save.raps.Length); float end = Time.unscaledTime + 90;
            while (InLockup == false || cuffed) { if (Hud.Dial != null && !Hud.Dial.Closing) { var it = Hud.Dial.Find("Pay the fine") ?? Hud.Dial.Find("Dana") ?? Hud.Dial.Find("Post bail"); if (it != null) { Hud.Dial.Close(); it.Pick(); } } if (Time.unscaledTime > end) break; yield return null; }
            Save.courtDay = 0; Save.jail = ""; if (InLockup) LeaveLockup(); Hud.CloseMenu(); Hud.CloseModal(); yield return null;
        }

        IEnumerator PrisonShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0; bool eyes = OnlyShots == "eyesprison"; int n0 = eyes ? 1600 : 1560;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "prison-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); }
            var errors = new List<string>(); Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception || type == LogType.Error) if (errors.Count < 40) errors.Add(type + ": " + msg + "\n" + stack); }; Application.logMessageReceived += hook;
            int drawn = Rig.Cam.cullingMask; Rig.Cam.cullingMask = 0;      // the town is only drawn for the pictures: many times faster on the test machine
            IEnumerator Play(float seconds) { float end = Time.time + seconds; while (Time.time < end) yield return null; }
            IEnumerator Until(Func<bool> done, float seconds) { float end = Time.time + seconds; while (Time.time < end && !done()) yield return null; }
            IEnumerator Still(string name) { Time.timeScale = 0; Rig.Cam.cullingMask = drawn; yield return null; yield return null; yield return snap(n0 + name, 0); Rig.Cam.cullingMask = 0; Time.timeScale = 1; }
            void Look(Workplace w, float x, float z, float tx, float tz, float ty = 1.1f, float fov = 66, float y = 1.62f) { Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f; var e = w.P0(x, y, z); Rig.Cam.transform.SetPositionAndRotation(e, Quaternion.LookRotation(w.P0(tx, ty, tz) - e)); }
            void Back() { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(You.transform.eulerAngles.y); Rig.Snap(); }
            void Stand(Workplace w, float x, float z, float yaw) { You.ResetAll(); You.Place(w.P0(x, 0, z), yaw); Back(); }
            IEnumerator Dial(string name, Action look = null) { yield return Until(() => Hud.Dial != null && !Hud.Dial.Closing && Hud.Dial.Find(name) != null, 14); var it = Hud.Dial != null ? Hud.Dial.Find(name) : null; Check("the dial offers \"" + name + "\"", it != null && it.Enabled, Hud.Dial == null ? "no dial" : Hud.Dial.Title); look?.Invoke(); if (it == null) yield break; pickNow = it; }
            void Take() { if (pickNow == null) return; Hud.Dial.Close(); pickNow.Pick(); pickNow = null; }
            void Clean() { Save.wanted = 0; ClearFoes(); ClearCruisers(); Array.Clear(Save.raps, 0, Save.raps.Length); unproven.Clear(); Save.jail = ""; Save.owedDays = 0; Save.hp = 100; Save.money = 50000; Save.minute = 14 * 60; for (int i = 0; i < Save.dealStock.Length; i++) Save.dealStock[i] = 0; for (int i = 0; i < 6; i++) Save.needs[i] = 70; }
            Time.captureDeltaTime = 1 / 30f; Hud.CloseModal(); Hud.CloseMenu(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); CameraRig.ThirdPerson = !eyes; Save.day = 10; Save.guns = new List<int> { 0 }; Save.gun = 0; Save.arrests = 0; Save.career = ""; Clean(); You.Place(new Vector3(-10, 0, -57), 90); Back(); yield return Play(1);

            // Something small: a photograph and a fine.
            Save.raps[(int)Crime.Assault] = 1; Save.rapDay = Save.day; Save.wanted = 1; Arrested(); yield return Until(() => bustedText.gameObject.activeSelf, 1); yield return Play(0.6f); yield return Still("-busted"); yield return Until(() => InLockup, 60); Check("at the station", InLockup); yield return Play(1); yield return Still("-photograph");
            yield return Dial("Pay the fine"); yield return Play(0.5f); float bright = 0; if (mugshot != null) { foreach (var q in mugshot.GetPixels32()) bright += (q.r + q.g + q.b) / 765f; bright /= mugshot.width * mugshot.height; } Check("there is a photograph of you", bright > 0.12f, bright.ToString("0.00")); yield return Still("-charges"); int before = Save.money; Take(); yield return Play(1); Check("paid, and free to go", Save.jail == "" && !cuffed && Save.money < before, "$" + (before - Save.money)); Check("guns stay yours", Save.guns.Count == 1);
            if (!eyes) { Look(lockup, 11.3f, 1.0f, 3, 11, 1.0f, 74); yield return Still("a-booking"); Look(lockup, 1.0f, 5.0f, 9.5f, 9.5f, 1.0f, 74); yield return Still("a-booking-desk"); Look(lockup, 13.0f, 1.0f, 28, 8, 1.2f, 76, 2.2f); yield return Still("a-court"); Look(lockup, 29.0f, 8.0f, 16, 8, 1.1f, 74, 1.9f); yield return Still("a-court-from-the-bench"); }
            LeaveLockup(); yield return Play(1); Check("back on Main Street", ShopIn == null && You.transform.position.z > -100, You.transform.position.ToString("0"));

            // Something big: the shark, bail, and the next day in front of the jury.
            Clean(); Save.raps[(int)Crime.Murder] = 1; Save.raps[(int)Crime.Robbery] = 2; Save.raps[(int)Crime.Burglary] = 1; Save.rapDay = Save.day; Save.wanted = 2; Arrested(); yield return Dial("Saul Vance"); yield return Play(0.4f); yield return Still("b-lawyers"); Take(); yield return Dial("Post bail"); yield return Play(0.4f); yield return Still("b-bail"); int had = Save.money; Take(); yield return Play(1); int bail = Save.bailPaid; Check("out on bail", bail > 0 && Save.courtDay == Save.day + 1 && Save.jail == "", "$" + bail); LeaveLockup(); yield return Play(1);
            Save.day++; Save.minute = 10 * 60; Check("court is open", CourtOpen); Check("the station's door leads to court", GoToCourt()); yield return Until(() => InLockup && !cuffed, 60); yield return Play(0.6f); yield return Still("c-to-court"); verdictDays = 0; You.Place(lockup.DefendAt + new Vector3(-1, 0, 0), 90); yield return Until(() => trying, 3); Check("the trial begins", trying); yield return Play(4.4f); yield return Still("c-trial"); had = Save.money;
            yield return Dial("Not guilty"); yield return Play(0.4f); yield return Still("c-plea"); Take(); yield return Play(3.9f); yield return Still("c-prosecutor"); yield return Until(() => !trying, 20); Check("not guilty, and home", Save.jail == "" && InLockup, "money " + had + " -> " + Save.money); yield return Play(1); LeaveLockup(); yield return Play(1);

            // Missing court.
            Clean(); Save.courtDay = Save.day; Save.bailPaid = 5000; Save.minute = 17 * 60 + 1; yield return Play(0.5f); Check("missing court puts them on you", Save.wanted >= 2 && Save.bailPaid == 0, Save.wanted + " stars"); 

            // No bail this time: the bunk, the judge, and guilty.
            Clean(); Save.raps[(int)Crime.Murder] = 2; Save.raps[(int)Crime.Officer] = 1; Save.raps[(int)Crime.Drugs] = 1; Save.rapDay = Save.day; Save.wanted = 3; Arrested(); yield return Dial("Public"); Take(); yield return Dial("Wait for court"); Take(); yield return Until(() => Save.jail == "court" && !cuffed, 10); yield return Play(1); Check("in cell two", InLockup && !lockup.Gates[1].Open); yield return Still("d-cell");
            { var act = lockup.HoldBunk.Get("Sleep"); You.Enqueue(lockup.HoldBunk, act); yield return Until(() => AbsMinute >= Save.jailUntil, 40); yield return Play(0.7f); Check("they come for you at nine", lockup.Gates[1].Open, Save.minute.ToString("0")); }
            verdictDays = 1; You.ResetAll(); You.Place(lockup.DefendAt + new Vector3(-1, 0, 0), 90); yield return Dial("Not guilty"); Take(); yield return Until(() => InPrison && !cuffed, 90); Check("sent to Red Mesa", InPrison && Save.jail == "pen", Save.sentence + " days"); Check("in orange", Save.inOrange); Check("the station is gone", lockup == null); if (!InPrison) { Note("ERROR stuck before prison"); foreach (var e in errors) Note("ERROR  " + e); yield break; }
            yield return Play(1); yield return Still("e-arriving"); Save.minute = 9 * 60; yield return Play(9);

            // Every room of it.
            if (!eyes)
            {
                Look(pen, 23.2f, 23.0f, 6, 36, 2.2f, 78, 1.7f); yield return Still("f-cell-block"); Look(pen, 1.0f, 23.0f, 18, 38, 2.4f, 78, 4.2f); yield return Still("f-cell-block-high"); Look(pen, 10.3f, 38.3f, 11, 41.6f, 0.7f, 80); yield return Still("f-your-cell"); Look(pen, 25, 25.5f, 50, 25.5f, 1.3f, 60); yield return Still("f-corridor"); Look(pen, 25, 28.8f, 34, 39, 1.0f, 78); yield return Still("f-canteen"); Look(pen, 39, 28.8f, 48, 40, 0.9f, 78); yield return Still("f-laundry"); Look(pen, 44, 34, 51, 40.5f, 0.6f, 70); yield return Still("f-laundry-corner"); Look(pen, 50, 20.5f, 20, 4, 1.4f, 74, 3.4f); yield return Still("f-yard"); Look(pen, 20, 18, 40, 5, 1.2f, 66); yield return Still("f-yard-weights");
            }
            int walking = cons.FindAll(c => !c.There && !c.Guard).Count, stuck = cons.FindAll(c => c.Stuck > 3).Count; Check("nobody is stuck", stuck == 0, walking + " walking, " + stuck + " stuck"); foreach (var c in cons) Note("  " + c.Name + " at " + (c.Look.transform.position - pen.O).ToString("0.0") + " " + c.What + (c.There ? "" : " (on the way)")); Stand(pen, 30, 12, 200); yield return Play(1); yield return Still("g-yard-you");

            // Meals.
            Save.minute = 11 * 60 + 25; yield return Play(38); if (Save.minute < 12 * 60) Save.minute = 12 * 60; yield return Until(() => cons.FindAll(c => c.There && c.What == Con.Do.Sit).Count >= 7, 20); int sat = cons.FindAll(c => c.There && c.What == Con.Do.Sit).Count; Check("everybody sits down to eat", sat >= 6, sat.ToString()); if (!eyes) { Look(pen, 25, 41, 34, 31, 0.8f, 74); yield return Still("h-lunch"); } Stand(pen, 29.5f, 36.8f, 0); Save.needs[(int)Need.Hunger] = 30; yield return Play(0.4f); yield return Still("h-serving"); You.Enqueue(pen.Counter, pen.Counter.Get("Get a tray")); yield return Play(6); Check("a tray fills you up", Save[Need.Hunger] > 31, Save[Need.Hunger].ToString("0")); You.ResetAll();

            // Work.
            Save.minute = 9 * 60; yield return Play(1); long until = Save.jailUntil; Save.washLoads = 0; Save.washDay = Save.day; Stand(pen, 0, 0, 0); You.transform.position = pen.PileAt; You.Place(pen.PileAt, 90); yield return Play(0.4f); Check("a bundle to pick up", prisonNear == "wash", prisonNear); for (int i = 0; i < 3; i++) { You.Place(pen.PileAt, 90); yield return Play(0.3f); PrisonPress(); yield return Play(0.4f); if (i == 0) { yield return Still("i-sheets"); } You.Place(pen.Washers[i].Stand, 0); yield return Play(0.3f); if (i == 0) { Back(); yield return Still("i-washer"); } Check("the washer takes it", prisonNear == "load", prisonNear); PrisonPress(); yield return Play(0.2f); } Check("a shift takes four hours off", Save.jailUntil == until - ShiftOff, (until - Save.jailUntil).ToString());

            // Benny and Walt.
            var benny = cons.Find(c => c.Role == "trader"); Save.minute = 14 * 60; yield return Play(3); { var p = benny.Look.transform.position + new Vector3(0, 0, -1.3f); You.Place(p, 0); Back(); yield return Play(0.5f); Check("somebody to talk to", prisonNear == "talk", prisonNear); TalkTo(benny); yield return Dial("Spoon"); yield return Play(0.4f); yield return Still("j-benny"); Take(); Check("a spoon", Save.spoon); }
            Save.noodles = 1; TalkTo(cons.Find(c => c.Role == "walt")); yield return Dial("Give him noodles"); Take(); Check("Walt tells you", Save.tunnelKnown); yield return Play(0.6f);

            // Duke.
            dukeTried = false; Save.prisonPal = false; { var duke = cons[0]; Stand(pen, 38, 9, 120); duke.Look.transform.position = pen.P0(40, 0, 7.6f); yield return Play(3); yield return Still("k-duke"); var b = StartBrawl(duke.Look, false); Check("Duke fights", b != null); if (b != null) { yield return Play(1.2f); yield return Still("k-duke-fight"); breakAt = -1; Drop(b, Vector3.forward, 0.5f); yield return Play(0.3f); Check("beating him makes you somebody", Save.prisonPal); yield return Play(2); } }

            // A fight a guard sees.
            until = Save.jailUntil; var other = cons.Find(c => c.Name == "Marcus"); { var dunn = cons.Find(c => c.Name == "Officer Dunn"); Stand(pen, 30, 14, 90); dunn.Look.transform.position = pen.P0(24, 0, 14); dunn.Look.transform.rotation = Quaternion.Euler(0, 90, 0); other.Look.transform.position = pen.P0(31.2f, 0, 14); StartBrawl(other.Look, false); yield return Play(1.5f); yield return Still("l-break-it-up"); yield return Until(() => InCell && !cuffed, 14); Check("back to the cell for it", InCell && Save.jailUntil == until + FightCost, "+" + (Save.jailUntil - until)); Check("and locked in", Held && !pen.Gates[Workplace.MyCell].Open); yield return Play(0.6f); yield return Still("l-locked-in"); }

            // A night.
            Save.minute = 20 * 60 + 25; yield return Play(38); if (Save.minute < 21 * 60) Save.minute = 21 * 60; yield return Play(3); int lying = cons.FindAll(c => c.There && !c.Guard).Count; Check("everybody is in their cell", lying >= 7, lying.ToString()); if (!eyes) { Look(pen, 20, 30, 4, 40, 1.4f, 74); yield return Still("m-night"); } You.Enqueue(pen.HoldBunk, pen.HoldBunk.Get("Sleep")); yield return Until(() => Save.minute < 20 * 60 && Save.minute >= 7 * 60, 30); yield return Play(1); Check("the bell wakes you at seven", You.Current == null && Save.minute < 8 * 60, Save.minute.ToString("0"));

            // Digging, seen and unseen.
            Save.minute = 14 * 60; Save.holdTill = 0; Save.tunnelKnown = true; Save.spoon = true; Save.tunnel = 0.6f; var banks = cons.Find(c => c.Name == "Officer Banks"); IEnumerator Away() { banks = cons.Find(c => c.Name == "Officer Banks"); banks.Look.transform.position = pen.P0(18, 0, 26); Assign(banks); yield return null; }
            You.Place(pen.TunnelAt + new Vector3(-0.9f, 0, 0), 90); Back(); yield return Away(); yield return Play(0.3f); Check("the vent is loose", prisonNear == "vent", prisonNear); PrisonPress(); yield return Play(0.3f); for (int i = 0; i < 4; i++) { PrisonPress(); yield return Play(0.5f); } Check("it gets deeper", Save.tunnel > 0.65f, Save.tunnel.ToString("0.00")); yield return Still("n-digging"); until = Save.jailUntil;
            banks.Look.transform.position = pen.TunnelAt + new Vector3(3, 0, -3); banks.Look.transform.rotation = Quaternion.Euler(0, 315, 0); banks.There = true; banks.Yaw = 315; banks.NextAt = Time.time + 20; banks.Goal = banks.Look.transform.position; yield return Until(() => cuffed, 4); Check("caught in the act", cuffed && !Save.spoon); yield return Until(() => !cuffed, 6); Check("a day on top", Save.jailUntil == until + CaughtCost, "+" + (Save.jailUntil - until));

            // The game closed and opened again.
            { var w = pen; EmptyPrison(); pen = null; ShopIn = null; TakeDown(ref w); yield return null; StartCoroutine(BackInside()); yield return Until(() => InPrison && !cuffed, 60); Check("back inside after closing the game", InPrison && cons.Count == Inmates.Length + 3, cons.Count.ToString()); }

            // Over the wall, and out in the truck.
            Save.holdTill = 0; Save.tunnel = 1; Save.minute = 19 * 60 + 30; You.Place(pen.TunnelAt + new Vector3(-0.9f, 0, 0), 90); yield return Away(); yield return Play(0.3f); PrisonPress(); yield return Play(0.2f); Check("ready to crawl", prisonNear == "crawl", prisonNear); PrisonPress(); yield return Until(() => ShopIn == null && !cuffed, 10); Check("outside the wall", ShopIn == null && pen == null && Save.jail == "" && Save.owedDays > 0, Save.owedDays + " days owed"); yield return Play(1); Back(); yield return Still("o-outside"); InOrange(false);

            // What you drive up to, and what it looks like from the mesa and at night.
            void Out(Vector3 eye, Vector3 at, float fov) { Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); }
            if (!eyes)
            {
                Save.minute = 10 * 60; You.Place(new Vector3(-790, 0, -414), 90); for (int i = 0; i < 400 && Town.Places.Find(q => q.Id == "Red Mesa Correctional")?.Up != true; i++) yield return null; Check("the prison stands on the map", Town.Places.Find(q => q.Id == "Red Mesa Correctional")?.Up == true); Out(new Vector3(-800, 1.7f, -416), new Vector3(-758, 4, -414), 64); yield return Still("q-road"); Out(new Vector3(-782, 1.7f, -404), new Vector3(-764, 2.6f, -411), 60); yield return Still("q-gatehouse"); Out(new Vector3(-782, 34, -500), new Vector3(-700, 2, -410), 62); yield return Still("q-above"); Out(new Vector3(-772, 1.7f, -372), new Vector3(-756, 8, -362), 62); yield return Still("q-tower"); Out(new Vector3(-776, 1.7f, -432), new Vector3(-760, 2, -441), 62); yield return Still("q-bus"); Save.minute = 22 * 60; yield return Play(2); Out(new Vector3(-800, 1.7f, -412), new Vector3(-740, 8, -400), 66); yield return Still("q-night");
            }

            // Doing the time to the end.
            Clean(); Save.jail = "pen"; Save.sentence = 1; Save.jailUntil = AbsMinute + 60; Save.minute = 9 * 60; Save.jailUntil = AbsMinute + 5; yield return GetRoom("prison", w => pen = w, 40); GoInside(true); yield return Play(8); Check("the gate opens at the end", pen.FreeGate.Open); Stand(pen, 46, 25.5f, 90); yield return Play(0.4f); yield return Still("p-free"); ServedTime(); yield return Play(1); Check("out of the front gate", ShopIn == null && Save.jail == "" && !Save.inOrange, You.transform.position.ToString("0")); Back(); yield return Still("p-gate");

            Application.logMessageReceived -= hook; Rig.Cam.cullingMask = drawn; Time.captureDeltaTime = 0; foreach (var e in errors) Note("ERROR  " + e); Check("no errors", errors.Count == 0, errors.Count.ToString()); Note(bad == 0 ? "ALL GOOD" : bad + " FAILED");
        }
        RadialDial.Item pickNow;
    }
}
