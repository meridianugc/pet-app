using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "selection" (2600-2659): all ten days at Dry Lake played by a machine, the pictures of each, the score and the
    /// rate at the end. "eyesselection" is the same through your eyes. Report: selection-report.txt.
    public partial class Life
    {
        IEnumerator SelectionShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "selection-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            var errors = new List<string>(); Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); }; Application.logMessageReceived += hook;
            Time.captureDeltaTime = 1 / 15f; float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit); bool eyes = OnlyShots.StartsWith("eyes"); string pre = eyes ? "e" : "";
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            IEnumerator Still(string name) { bool on = Rig.Cam.enabled; Rig.Cam.enabled = true; yield return null; yield return null; Time.timeScale = 0; yield return snap(pre + name, 0.3f); Time.timeScale = 1; Rig.Cam.enabled = on; }
            void Push(Vector2 way) => Hud.Stick.ShotThumb = Hud.Stick.ShotThumb == null ? thumb : thumb + Vector2.ClampMagnitude(way, 1) * (85 * unit);
            void LetGo() { Hud.Stick.ShotThumb = null; You.Run = false; firing = false; scoreHeld = false; }
            void Turn(Vector3 to, float k) { var aim = to - Rig.Cam.transform.position; if (aim.sqrMagnitude < 0.01f) return; Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, Quaternion.LookRotation(aim).eulerAngles.y, k); Rig.ShoulderPitch = Mathf.Lerp(Rig.ShoulderPitch, -Mathf.Asin(aim.normalized.y) * Mathf.Rad2Deg, k); }
            var way = new List<Vector3>();
            var lastAt = Vector3.zero; float held = 0, sideFor = 0, sideWay = 1;
            void WalkTo(Vector3 goal, bool run = false) { var me = Flat(You.transform.position); FightMap.Way(me, Flat(goal), way); var next = way.FirstOrDefault(q => (q - me).magnitude > 0.9f); var d = next != default ? next - me : Flat(goal) - me; Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, Quaternion.LookRotation(d + Vector3.forward * 1e-3f).eulerAngles.y, 0.4f); Rig.ShoulderPitch = Mathf.Lerp(Rig.ShoulderPitch, 0, 0.2f); You.Run = run; if ((me - lastAt).magnitude > 0.5f) { lastAt = me; held = 0; } else if ((held += Time.deltaTime) > 4) { held = 0; sideFor = 1.6f; sideWay = -sideWay; } if ((sideFor -= Time.deltaTime) > 0) Push(new Vector2(sideWay, sideFor > 0.8f ? -0.5f : 0.7f)); else Push(Vector2.up); }
            IEnumerator Settle(int day) { for (float t = 0; t < 30 && (contractBusy || !lakeOn || lakeDay != day); t += Time.deltaTime) yield return null; yield return Play(0.6f); }
            IEnumerator Ends(int day, string shot) { LetGo(); Rig.Cam.enabled = true; for (float t = 0; t < 5 && !Hud.Busy; t += Time.deltaTime) yield return null; yield return Play(0.4f); Check(LakeDays[day].name + " can be finished", Save.lakeDay > day, "score " + Save.lakeScores[day] + ", " + lakeClock.ToString("0") + " s"); if (shot != null) yield return Still(shot); }

            Hud.CloseModal(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); Save.day = 10; Save.minute = 14 * 60; Save.money = 90000; Save.wanted = 0; Save.lakeDay = 0; Save.lakeScores = new int[9]; Save.dayRate = 0; Save.role = Save.role2 = -1; Save.vetTier = 0; if (CameraRig.FirstPerson != eyes) SwitchView();
            You.Place(new Vector3(-26, 0, -60.2f), 90); yield return Play(1); var was = You.transform.position; OpenHarrow(); yield return Play(0.6f); yield return Still("2600-harrow-first"); Hud.CloseModal(); UnityEngine.Random.InitState(7);
            long before = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong(); GoToLake(); yield return Settle(0); Check("at Dry Lake", lakeOn && karsa != null && squad.Count == 4); if (!lakeOn) { Finish(); yield break; }
            Note("INFO  camp " + karsa.War.Triangles + " triangles, " + karsa.War.Solids.Count + " solids, memory " + (UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() - before) / 1048576 + " MB more than at home");

            // Round the camp first, with nothing going on.
            using (var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"))
            using (var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"))
            {
                lakeBusy = true; lakeNoGun = true; foreach (var (n, x, z, yaw) in new[] { ("2601-gate", 60f, 10f, 0f), ("2602-tents", 40f, 22f, 235f), ("2603-shoot-house", 38f, 36f, 40f), ("2604-road", 96f, 40f, 0f), ("2605-compound", 56f, 103f, 0f), ("2606-trail", 6f, 60f, 0f) }) { You.Place(K(x, z), yaw); Rig.ShoulderFrom(yaw); Rig.ShoulderPitch = 0; Rig.Snap(); yield return Play(0.6f); yield return Still(n); Note("INFO  " + n + ": " + draws.LastValue + " draw calls, " + tris.LastValue + " triangles"); }
            }

            // Day 1.
            LakeGo(0); yield return Play(1); yield return Settle(0); yield return Play(3); yield return Still("2607-range"); int pics = 0; float shotAt = 0;
            for (float t = 0; t < 130 && !lakeBusy; t += Time.deltaTime)
            {
                var p = pops.Where(q => q.Want && !q.Host && q.Up > 0.8f).OrderBy(q => (q.Root.position - You.transform.position).sqrMagnitude).FirstOrDefault(); if (p != null) { var goal = p.Board.TransformPoint(new Vector3(0, 1.2f, 0)); Turn(goal, 0.5f); aimHeld = aimOn = true; bool on = Vector3.Angle(Rig.Cam.transform.forward, goal - Rig.Cam.transform.position) < 0.7f; firing = on && t > shotAt; if (firing) shotAt = t + 0.3f; if (pics < 3 && on && rangeWave > pics * 5) { pics++; yield return Still("2608-target-" + pics); } } else firing = false;
                yield return null;
            }
            aimHeld = aimOn = false; Note("INFO  range: " + lakeHits + " hits, " + lakeShots + " shots, " + lakeHosts + " hostages"); yield return Ends(0, "2609-range-score"); Check("you hit most of them", Save.lakeScores[0] > 55);

            // Day 2.
            LakeGo(1); yield return Settle(1); yield return Play(3.6f); yield return Still("2610-march-start"); pics = 0; Rig.Cam.enabled = false; float stuck = 0, bestM = 0;
            for (float t = 0; t < 260 && !lakeBusy && lakeDay == 1; t += Time.deltaTime) { WalkTo(TrailAt(Mathf.Min(marchLong, marchMe + 7), out _), marchBreath > 0.3f && !marchTired); if (marchMe > bestM + 0.5f) { bestM = marchMe; stuck = 0; } else if ((stuck += Time.deltaTime) > 8) { Note("INFO  stuck on the trail at " + bestM.ToString("0") + " m, " + (You.transform.position - karsa.O).ToString("0.0")); You.Place(TrailAt(marchMe + 5, out _), Rig.Yaw); stuck = 0; } if (pics < 3 && marchMe > marchLong * (0.2f + pics * 0.3f)) { pics++; yield return Still("2611-march-" + pics); } yield return null; }
            Note("INFO  march " + marchLong.ToString("0") + " m, you " + marchMe.ToString("0") + ", Dalton " + marchDalton.ToString("0")); yield return Ends(1, null);

            // Day 3.
            LakeGo(2); yield return Settle(2); yield return Still("2613-shoot-house"); pics = 0; Rig.Cam.enabled = false; stuck = 0;
            for (float t = 0; t < 170 && !(lakeBusy && lakeHosts == 0) && lakeDay == 2; t += Time.deltaTime)
            {
                if (lakeBusy || contractBusy) { firing = false; yield return null; continue; } var me = You.transform.position; var p = pops.Where(q => q.Want && !q.Host && Clear(me, q.At)).OrderBy(q => (q.At - me).sqrMagnitude).FirstOrDefault();
                if (p != null) { Hud.Stick.ShotThumb = null; var goal = p.Board.TransformPoint(new Vector3(0, 1.2f, 0)); Turn(goal, 0.6f); bool on = Vector3.Angle(Rig.Cam.transform.forward, goal - Rig.Cam.transform.position) < 1.2f; firing = on; if (pics < 4 && on && t > pics * 4) { pics++; yield return Still("2614-room-" + pics); } }
                else { firing = false; var next = pops.Where(q => !q.Host && !q.Done).OrderBy(q => q.Room).FirstOrDefault(); WalkTo(next != null ? next.At : K(48.5f, 71)); }
                stuck += Time.deltaTime; if (lakeHits > bestM) { bestM = lakeHits; stuck = 0; } if (stuck > 25) { stuck = 0; Note("INFO  shoot house slow at " + (me - karsa.O).ToString("0.0") + ", " + lakeHits + " of " + houseFoes); var next = pops.FirstOrDefault(q => !q.Host && !q.Done); if (next != null) You.Place(next.At + Vector3.back * 1.6f, 0); } yield return null;
            }
            Note("INFO  shoot house " + lakeClock.ToString("0.0") + " s, " + lakeTook + " hits on you"); yield return Ends(2, "2618-house-score");

            // Day 4.
            LakeGo(3); yield return Settle(3); yield return Still("2619-truck"); pics = 0; int lastStep = -1; float stepAt = 0;
            for (float t = 0; t < 150 && !lakeBusy && lakeDay == 3; t += Time.deltaTime)
            {
                if (truck == null) { yield return null; continue; } if (lakeStep != lastStep) { lastStep = lakeStep; stepAt = t; Note("INFO  truck step " + lakeStep + " at " + t.ToString("0") + " s, " + (truck.Pos - karsa.O).ToString("0")); }
                float tx = truck.Pos.x - karsa.O.x, tz = truck.Pos.z - karsa.O.z; void Steer(float x, float z) { var to = K(x, z) - truck.Pos; float off = Mathf.DeltaAngle(truck.Yaw, Quaternion.LookRotation(Flat(to)).eulerAngles.y); Push(new Vector2(Mathf.Clamp(off / 25, -0.7f, 0.7f), Mathf.Abs(off) > 60 ? 0.5f : 0.75f)); }
                if (lakeStep == 0) Steer(96, tz + 12); else if (lakeStep == 1) Steer(96.4f, tz + 12); else if (lakeStep == 2) Push(Vector2.down); else if (lakeStep == 3) { if (tz > 90 && tx < 97.5f) Push(new Vector2(0, -1)); else Steer(tx + 9, 92); }
                else if (lakeStep == 4) { var hub = WheelAt(); if (Flat(You.transform.position - hub).magnitude > 1.6f) WalkTo(hub); else { LetGo(); Turn(hub + Vector3.up * 0.6f, 0.4f); scoreHeld = true; } } else if (lakeStep == 5) { scoreHeld = false; if (lakeRide) Steer(122, tx < 117 ? 90 : tz - 12); } else if (lakeStep == 6) { if (tz > 44) Steer(121, tz - 12); else Steer(100, 35); }
                if (lakeStep == 0 && pics == 0 && looseCars.Exists(c => c.Hit) || lakeStep == 2 && pics == 1 && t - stepAt > 1.4f || lakeStep == 4 && pics == 2 && t - stepAt > 2.5f || lakeStep == 5 && pics == 3 && lakeRide && t - stepAt > 4) { pics++; yield return Still("2620-truck-" + pics); }
                if (t - stepAt > 40) { Note("INFO  truck stuck in step " + lakeStep + " at " + (truck.Pos - karsa.O).ToString("0.0") + " yaw " + truck.Yaw.ToString("0")); stepAt = t; truck.Root.position = lakeStep <= 1 ? K(96, tz + 10) : lakeStep == 3 ? K(108, 92) : K(122, 60); } yield return null;
            }
            Note("INFO  truck: " + truckScrapes + " scrapes, " + truckKill.ToString("0.0") + " s in the ambush"); yield return Ends(3, null);

            // Day 5.
            LakeGo(4); yield return Settle(4); yield return Play(3); yield return Still("2625-medic"); pics = 0;
            for (float t = 0; t < 170 && !lakeBusy && lakeDay == 4; t += Time.deltaTime)
            {
                if (lakeStep == 0) { var h = hurting.Where(q => q.Done < 2 && q.Blood > 0).OrderBy(q => q.Blood / q.Rate).FirstOrDefault(); if (h != null) { var at = LiesAt(h); if (Flat(at - You.transform.position).magnitude > 1.5f) { scoreHeld = false; WalkTo(at, true); } else { Hud.Stick.ShotThumb = null; Turn(at + Vector3.up * 0.3f, 0.3f); scoreHeld = true; if (pics < 2 && evNap > 0.8f) { pics++; yield return Still("2626-wounded-" + pics); } } } }
                else if (lakeStep == 1) { scoreHeld = false; if (dragging == null) { var at = LiesAt(medicLast); if (Flat(at - You.transform.position).magnitude > 1.6f) WalkTo(at, true); else { Hud.Stick.ShotThumb = null; yield return Play(0.4f); if (scorePress != null) scorePress(); yield return Play(0.8f); } } else { WalkTo(KitePad + new Vector3(-2.4f, 0, 0)); if (pics < 3 && LakeSince > 7) { pics++; yield return Still("2628-drag"); } } }
                else if (pics < 4 && LakeSince > 2.2f) { LetGo(); pics++; Turn(kite.position, 1); yield return Still("2629-kite-leaves"); } yield return null;
            }
            foreach (var h in hurting) Note("INFO  " + h.Name + ": blood " + h.Blood.ToString("0.00") + ", done " + h.Done); yield return Ends(4, "2630-medic-score");

            // Day 6 and 7.
            foreach (int day in new[] { 5, 6 })
            {
                LakeGo(day); yield return Settle(day); int n0 = day == 5 ? 2631 : 2640; yield return Play(1.5f); yield return Still(n0 + "-in-the-plane"); bool pulled = false; pics = 0; var phase = Dive.Aboard; float offAt = 0;
                for (float t = 0; t < 140 && !lakeBusy; t += Time.deltaTime)
                {
                    if (drop != phase) { phase = drop; offAt = t; Note("INFO  jump " + phase + " at " + t.ToString("0") + " s, " + (dropAt - karsa.O).ToString("0")); }
                    if (drop == Dive.Aboard) { if (dropGreen) { Push(Vector2.up); if (pics == 0) { pics++; yield return Still((n0 + 1) + "-green-light"); } if (pics == 1 && dropInside.z < 0.4f) { pics++; yield return Still((n0 + 2) + "-on-the-ramp"); } } else Hud.Stick.ShotThumb = null; }
                    else if (drop == Dive.Falling) { var to = Flat(dropGoal - dropAt); float off = Mathf.DeltaAngle(dropYaw, Quaternion.LookRotation(to).eulerAngles.y); Push(new Vector2(Mathf.Clamp(off / 40, -0.7f, 0.7f), to.magnitude > 260 ? 0.9f : 0.1f)); if (pics == 2 && t - offAt > 2) { pics++; yield return Still((n0 + 3) + "-falling"); } if (pics == 3 && t - offAt > 7) { pics++; yield return Still((n0 + 4) + "-falling-low"); } if (!pulled && dropAt.y < 190) { pulled = true; OpenChute(); } }
                    else if (drop == Dive.Canopy) { var to = Flat(dropGoal - dropAt); float off = Mathf.DeltaAngle(dropYaw, Quaternion.LookRotation(to).eulerAngles.y), high = dropAt.y - 3.5f, glide = to.magnitude / Mathf.Max(1, high); Push(new Vector2(Mathf.Clamp(off / 35, -0.8f, 0.8f), high < 9 ? -1 : glide < 1.2f ? -0.5f : glide > 2 ? 0.2f : 0)); if (pics == 4 && t - offAt > 4) { pics++; yield return Still((n0 + 5) + "-canopy"); } if (pics == 5 && high < 26) { pics++; yield return Still((n0 + 6) + "-almost-down"); } }
                    yield return null;
                }
                LetGo(); Note("INFO  jump " + day + " landed " + Flat(dropAt - dropGoal).magnitude.ToString("0.0") + " m off, hard " + dropHard); if (day == 5) yield return Still("2638-landed"); yield return Ends(day, null);
            }

            // Day 8.
            LakeGo(LakeRole); yield return Settle(LakeRole); yield return Play(1); yield return Still("2647-briefing"); for (float t = 0; t < 9 && !Hud.Busy; t += Time.deltaTime) yield return null; yield return Play(0.5f); yield return Still("2648-roles"); Hud.CloseModal(); Save.role = Marksman; Save.lakeDay = Mathf.Max(Save.lakeDay, LakeRole + 1);

            // Day 9 and 10.
            LakeGo(LakeRaid); yield return Settle(LakeRaid); yield return Play(1); yield return Still("2649-raid"); pics = 0; Rig.Cam.enabled = false; stuck = 0; int most = 0; lastStep = -1;
            for (float t = 0; t < 260 && !(lakeBusy && Save.lakeDay > LakeRaid) && lakeDay == LakeRaid; t += Time.deltaTime)
            {
                if (lakeBusy || contractBusy) { firing = false; yield return null; continue; } paintHits = Mathf.Min(paintHits, 3); if (lakeStep != lastStep) { lastStep = lakeStep; stuck = 0; Note("INFO  raid step " + lakeStep + " at " + t.ToString("0") + " s"); }
                var me = You.transform.position; var alive = foes.Where(f => f.Team == 2 && f.Active).ToList(); most = Mathf.Max(most, alive.Count); var f0 = alive.Where(f => (f.Pos - me).magnitude < 40 && Clear(me, f.Pos)).OrderBy(f => (f.Pos - me).sqrMagnitude).FirstOrDefault(); scoreHeld = false;
                if (f0 != null) { Hud.Stick.ShotThumb = null; Turn(BodyParts.Of(f0.Body).Chest, 0.5f); firing = (int)(t * 2.5f) % 3 != 0; if (pics < 4 && t > pics * 9) { pics++; yield return Still("2650-raid-" + pics); } }
                else { firing = false; if (lakeStep == 2 && Near(raidMan.transform.position, 1.7f)) { LetGo(); Turn(raidMan.transform.position + Vector3.up, 0.4f); scoreHeld = true; if (pics < 5 && evNap > 0.5f) { pics = 5; yield return Still("2655-the-man"); } } else WalkTo(objective); stuck += Time.deltaTime; }
                if (stuck > 45) { stuck = 0; Note("INFO  raid stuck at " + (me - karsa.O).ToString("0.0") + " step " + lakeStep); You.Place(objective + (lakeStep == 2 ? Vector3.left * 1.2f : Vector3.zero), 0); } yield return null;
            }
            scoreHeld = false; Note("INFO  raid " + lakeClock.ToString("0") + " s, " + paintHits + " paint on you, most at once " + most); yield return Ends(LakeRaid, "2656-the-offer"); Check("you have a day rate", Save.dayRate >= 450 && Save.dayRate <= 800, "$" + Save.dayRate + ", Karsa pays $" + ContractPay); Hud.CloseModal();

            LeaveKarsa(); for (float t = 0; t < 20 && (contractBusy || OnContract); t += Time.deltaTime) yield return null; yield return Play(1.5f);
            Check("home again where you left from", !OnContract && !lakeOn && !lakeRide && !armyScript && (You.transform.position - was).magnitude < 1.5f, (You.transform.position - was).ToString()); Check("the camp is gone", karsa == null && !WarLight.On && truck == null && drop == Dive.None && Rig.Cam.farClipPlane < 3000, "view " + Rig.Cam.farClipPlane); yield return Still("2657-home"); OpenHarrow(); yield return Play(0.6f); yield return Still("2658-harrow-after"); Hud.CloseModal(); Finish();

            void Finish() { foreach (var e in errors) Note("ERROR " + e); Check("no errors", errors.Count == 0, errors.Count + ""); Note(bad == 0 ? "ALL PASS" : bad + " FAILED"); Application.logMessageReceived -= hook; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; LetGo(); }
        }
    }
}
