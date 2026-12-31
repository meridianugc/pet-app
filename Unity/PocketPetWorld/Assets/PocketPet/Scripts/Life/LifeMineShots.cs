using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "mine" (shots 2500-2599): the salt mine empty, then its missions played from waking up to the suit standing, on
    /// foot the whole way, and home again. mine-report.txt has PASS or FAIL for each part.
    public partial class Life
    {
        IEnumerator MineShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int failed = 0, pic = 2500; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "mine-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string got = "") { if (!ok) failed++; Note((ok ? "PASS " : "FAIL ") + what + (got == "" ? "" : ": " + got)); }
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"); string Drawn() => $"draws {draws.LastValue}, triangles {tris.LastValue / 1000}k";
            var errors = new List<string>(); Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); }; Application.logMessageReceived += hook;
            string Slug(string s) { var b = new StringBuilder(); foreach (char c in s.ToLowerInvariant()) if (char.IsLetterOrDigit(c)) b.Append(c); else if (b.Length > 0 && b[b.Length - 1] != '-') b.Append('-'); var t = b.ToString().Trim('-'); return t.Substring(0, Mathf.Min(34, t.Length)); }
            int drawn = Rig.Cam.cullingMask; bool blind = false; IEnumerator Still(string name) { Time.timeScale = 0; Rig.Cam.cullingMask = drawn; yield return null; yield return null; yield return snap(pic++ + "-" + name, 0); if (blind) Rig.Cam.cullingMask = 0; Time.timeScale = 1; }

            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.day = 23; Save.minute = 14 * 60; Save.mine = new MineSave { next = 1 }; CameraRig.ThirdPerson = true; for (int i = 0; i < Save.needs.Length; i++) Save.needs[i] = 31 + i;
            { var gone = new List<string>(); foreach (string a in "man-standing wrench shopping-cart fork-and-knife-with-plate hammer eyes bed fire ice test-tube locked light-bulb shield door handshake puzzle-piece boxing-glove house clapper-board check-mark-button".Split(' ')) if (ActIcons.Art(a) == null) gone.Add(a); Check("every picture is there", gone.Count == 0, string.Join(", ", gone)); }
            { var gone = new List<string>(); foreach (string a in "under_drip under_alarm under_breaker under_hiss under_works suit_light".Split(' ')) if (AirSounds.Clip(a) == null) gone.Add(a); Check("every sound is there", gone.Count == 0, string.Join(", ", gone)); }

            // In, and a look at every room before anything happens.
            float money = Save.money, minute = Save.minute; var needs = (float[])Save.needs.Clone(); var from = You.transform.position; GoToMine(); float wait = Time.realtimeSinceStartup; while ((!InMine || mineBusy) && Time.realtimeSinceStartup - wait < 60) yield return null;
            Check("you're down there", InMine && !mineBusy, $"{Time.realtimeSinceStartup - wait:0.0} s"); if (!InMine) { Note("1 FAILED"); yield break; }
            Check("the first suit is there to build", mule != null && mule.Count == 23, mule == null ? "" : mule.Count + " parts"); Check("nobody stands in a wall", diggers.TrueForAll(d => mine.Grid.Stand(d.Look.transform.position)), diggers.Count + " people"); var guardsAt = diggers.FindAll(d => d.Guard).ConvertAll(d => d.Look.transform.position);
            mineRun.Clear(); yield return Curtain(0, 0.1f); You.Look.gameObject.SetActive(false); mine.MineGate(true, true); mine.MineDoorFalls(1); foreach (var p in MuleSuit.PieceNames) mule.ShowPiece(p, true); MuleHeat(1);
            foreach (var (name, x, y, z, tx, ty, tz) in new[] { ("hall", 40f, 1.7f, 47f, 62f, 2.6f, 60f), ("hall-far", 80f, 1.7f, 62f, 50f, 2f, 52f), ("bunks", 28f, 1.7f, 41.5f, 29f, 1.2f, 30f), ("mess", 9f, 1.7f, 29f, 14f, 1f, 20f), ("furnace", 57f, 1.7f, 77f, 50.6f, 1.6f, 82f), ("loop", 92.4f, 1.7f, 38f, 93.5f, 1.2f, 26f), ("steel-door", 61.5f, 1.7f, 78.4f, 66.6f, 1.2f, 79f), ("workshop", 70f, 1.7f, 78f, 84f, 1.3f, 78f), ("the-mule", 82.6f, 1.6f, 74.4f, 83.5f, 1.25f, 78f) })
            {
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; var at = mine.O + new Vector3(x, y, z); Rig.Cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(mine.O + new Vector3(tx, ty, tz) - at)); Rig.Cam.fieldOfView = 62; WarLight.You = at; yield return null; yield return null; yield return Still(name); Note("  " + name + ": " + Drawn());
            }
            for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 15 && !diggers.Exists(d => d.Guard && !guardsAt.Exists(g => Flat(g - d.Look.transform.position).magnitude < 0.5f));) yield return null;   // they stand and look around first
            Check("the guards walk their rounds", diggers.FindAll(d => d.Guard).Exists(d => !guardsAt.Exists(g => Flat(g - d.Look.transform.position).magnitude < 0.5f)) || diggers.FindAll(d => d.Guard).TrueForAll(d => d.Path != null)); You.Look.gameObject.SetActive(true); mine.MineDoorFalls(0); ShowMule(); You.Look.transform.localRotation = Quaternion.identity;

            // From the top, by somebody who walks to the ring and presses the button.
            StepInto(mine, Dig(28.4f, 34), 0); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Snap(); StopAllMine(); StartPit(); Time.captureDeltaTime = 1 / 30f; blind = true; Rig.Cam.cullingMask = 0;      // nothing is drawn between pictures: the walk takes minutes instead of an hour
            ThumbWatch = true; string goal = ""; float goalSince = 0, stepAt = -9, sayAt = 0, dialAt = 0, began = Time.time, walked = 0, stuck = 0, out_ = 0; int caught = 0, caughtHere = 0, talks = 0, was = Pit.next; bool inCaught = false; var seen = new HashSet<string>(); int pieces = 0; float hidSince = 0; var last = You.transform.position;
            bool Ahead() { var at = You.transform.position; float got = 0; var way = mine.Grid.FindPath(HouseGrid.ToCell(at), HouseGrid.ToCell(goalAt.Value)); if (way == null) return false; for (int i = 1; i < way.Count && got < 4.5f; i++) { var p = HouseGrid.ToWorld(way[i]); got += Flat(p - at).magnitude; at = p; if (MineSees(at) != null) return true; } return false; }
            while (Pit.next < 4 && Time.time - began < 2400)
            {
                yield return null; if (!InMine) { Check("still in the mine", false); break; } float now = Time.time; var me = You.transform.position; float step = Flat(me - last).magnitude; if (step < 1) walked += step; last = me; if (!mine.Grid.Stand(me, -0.08f)) { if (out_ == 0) Note($"  in a wall at {me - mine.O:0.0}"); out_ += Time.deltaTime; }
                if (Pit.next != was) { Note($"---- mission {was + 1} done at {now - began:0} s"); was = Pit.next; }
                if (mineCaught && !inCaught) { caught++; caughtHere++; Note($"  caught with {mineLoadName} at {me - mine.O:0}"); if (caught == 1) { yield return PitWait(0.4f); yield return Still("caught"); } } inCaught = mineCaught;
                // Lines and choices.
                if (Hud.Dial != null && !Hud.Dial.Closing && chose < 0) { if (dialAt == 0) dialAt = now; if (now - dialAt > 0.9f) { yield return Still("choice"); Hud.CloseModal(); chose = Pit.next == 3 ? 0 : 1; dialAt = 0; } continue; } dialAt = 0;
                if (now - sayAt > 2.2f) { sayAt = now; if (!workOn && goalAt == null && ++talks % 7 == 1 && talks < 60) yield return Still("talk"); skip = true; }
                string g = chip.gameObject.activeSelf ? chipText.text : ""; if (g != goal) { goal = g; goalSince = now; if (g != "" && seen.Add(g)) { yield return PitWait(0.9f); yield return Still(Slug(g)); Note("  goal: " + g); } if (Pit.built.Count != pieces) { pieces = Pit.built.Count; caughtHere = 0; } continue; }
                if (goalAt == null || cuffed || g == "") { goalSince = now; continue; }
                float far = Flat(goalAt.Value - me).magnitude; crouched = mineWatch && MineSpotter() == null && diggers.Exists(d => d.Guard && Flat(d.Look.transform.position - me).magnitude < 18);
                if (caughtHere >= 5 && mineWatch) { mineWatch = false; Note("  (nobody looks this time)"); }
                if (workOn && far < workReach * 0.9f) { if (now > workedAt + 0.45f) { if (workDone == 2 && seen.Add("doing " + g)) yield return Still(Slug(workWord + " " + g)); if (!mineUi.gameObject.activeSelf && !Hud.Busy) stuck += Time.deltaTime; if (workWord == "Cut" && workDone >= 5 && seen.Add("eyes " + g)) { float yaw = Quaternion.LookRotation(Flat(cutting.T.position - me)).eulerAngles.y; You.ResetAll(); Rig.ShoulderFrom(yaw); Rig.Snap(); yield return PitWait(0.3f); ThumbWork(); yield return PitWait(0.1f); yield return Still("over-the-shoulder"); CameraRig.Touring = false; Rig.SetFirstPerson(true); CameraRig.ThirdPerson = false; Rig.Mode = CameraRig.View.Overview; You.Place(me, yaw); Rig.ShoulderFrom(yaw); Rig.Snap(); yield return PitWait(0.5f); int had = workDone; Tap(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)); Check("a tap on the wreck cuts", workDone > had, $"{had} to {workDone}"); yield return PitWait(0.1f); Check("through your own eyes", Rig.Eyes); yield return Still("in-your-hands"); Rig.SetFirstPerson(false); CameraRig.Touring = true; CameraRig.ThirdPerson = true; Rig.Snap(); } else ThumbWork(); } }
                // Somebody would see the next few steps: wait for him to turn round, but not for ever.
                else if (mineWatch && mineSeen <= 0.2f && now - hidSince < 40 && Ahead()) { if (You.Moving) You.ResetAll(); stepAt = -9; goalSince = Mathf.Max(goalSince, now - 60); }
                else if (now - stepAt > 1.6f) { stepAt = now; You.Run = !mineWatch; You.WalkTo(goalAt.Value); if (!Ahead()) hidSince = now; }
                if (now - goalSince > 110) { Check("you can get to \"" + g + "\"", false, $"{far:0.0} m away at {me - mine.O:0.0}"); goalSince = now; You.ResetAll(); You.Place(Dig(goalAt.Value.x - mine.O.x, goalAt.Value.z - mine.O.z), 0); }
            }
            ThumbWatch = false; blind = false; Rig.Cam.cullingMask = drawn; Time.captureDeltaTime = 0; Check("all three missions finished", Pit.next >= 4, $"at {Pit.next}, {Time.time - began:0} s of the game"); Check("walked it", walked > 400, $"{walked:0} m, caught {caught}"); Check("never inside a wall", out_ < 1, $"{out_:0.0} s"); Check("the button shows where it should", stuck < 0.5f, $"{stuck:0.0} s"); Check("every piece is on the stand", mule != null && new List<string>(MuleSuit.PieceNames).TrueForAll(p => mule.Shows(p)), string.Join(" ", Pit.built)); Note("  picks: " + string.Join(", ", Pit.picks));
            // The last cards, then the suit on its stand by day.
            mineRun.Clear(); cuffed = false; workOn = false; yield return Curtain(0, 0.2f); You.Place(Dig(82.2f, 74.6f), 25); Rig.Snap(); yield return PitWait(0.6f); yield return Still("it-stands"); PitDial(); yield return new WaitForSecondsRealtime(0.8f); yield return Still("dial"); Hud.CloseModal(); yield return new WaitForSecondsRealtime(0.4f);
            CameraRig.Touring = false; Rig.SetFirstPerson(true); CameraRig.ThirdPerson = false; Rig.Mode = CameraRig.View.Overview; You.Place(Dig(44, 48), 60); Rig.Snap(); yield return PitWait(0.8f); yield return Still("through-your-eyes"); Rig.SetFirstPerson(false); CameraRig.Touring = true; CameraRig.ThirdPerson = true;
            // Home, with everything as it was.
            Check("town put away in the mine", ShapeShelf.Held < 60 << 20, (ShapeShelf.Held >> 20) + " MB of town shapes");
            float mem = Memory_(); LeaveMine(); wait = Time.realtimeSinceStartup; while ((InMine || mineBusy) && Time.realtimeSinceStartup - wait < 30) yield return null; Check("town back when the curtain opens", ShapeShelf.Settled && ShapeShelf.Held > 60 << 20, (ShapeShelf.Held >> 20) + " MB of town shapes"); yield return new WaitForSecondsRealtime(1.5f); Check("home again", !InMine && ShopIn == null && Flat(You.transform.position - from).magnitude < 1.5f, You.transform.position.ToString("0.0")); Check("nothing at home moved on", Mathf.Abs(Save.minute - minute) < 12 && Save.money == money, $"{Save.minute - minute:0.0} min, {Save.money - money:0}");
            bool same = true; for (int i = 0; i < needs.Length; i++) same &= Mathf.Abs(Save.needs[i] - needs[i]) < 3 || i == 0 && Save.needs[i] > needs[i];      // hungry as before: by now you may have had a snack
             Check("you're as hungry as you were", same, string.Join(" ", System.Array.ConvertAll(Save.needs, n => n.ToString("0"))) + " from " + string.Join(" ", System.Array.ConvertAll(needs, n => n.ToString("0")))); Check("the light's back", !WarLight.On && CameraRig.Cave == null); yield return Still("home"); Note($"memory {mem:0.00} GB in the mine, {Memory_():0.00} GB after"); Rig.Cam.cullingMask = drawn;
            Application.logMessageReceived -= hook; Check("no errors", errors.Count == 0, errors.Count == 0 ? "" : errors.Count + "\n" + string.Join("\n", errors)); Note(failed == 0 ? "ALL PASSED" : failed + " FAILED");
        }

        static float Memory_() => UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1e9f;
    }
}
