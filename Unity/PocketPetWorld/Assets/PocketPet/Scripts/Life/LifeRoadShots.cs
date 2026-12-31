using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "road" (shots 2550-2589): the ride to the mine at night, the blast, the fight that's lost, the bag, and waking
    /// up in the bunk. road-report.txt has PASS or FAIL for each part.
    public partial class Life
    {
        IEnumerator RoadShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int failed = 0, pic = 2550; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "road-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string got = "") { if (!ok) failed++; Note((ok ? "PASS " : "FAIL ") + what + (got == "" ? "" : ": " + got)); }
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            var errors = new List<string>(); Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); }; Application.logMessageReceived += hook;
            int drawn = Rig.Cam.cullingMask; bool blind = false; IEnumerator Still(string name) { Time.timeScale = 0; Rig.Cam.cullingMask = drawn; yield return null; yield return null; yield return snap(pic++ + "-" + name, 0); Note($"  {pic - 1} {name}: draws {draws.LastValue}, triangles {tris.LastValue / 1000}k"); if (blind) Rig.Cam.cullingMask = 0; Time.timeScale = 1; }

            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.day = 23; Save.minute = 14 * 60; Save.mine = new MineSave(); CameraRig.ThirdPerson = true; for (int i = 0; i < Save.needs.Length; i++) Save.needs[i] = 80; Save.hp = 100;
            float money = Save.money, minute = Save.minute, mem0 = Memory_(); int guns = Save.guns.Count, bill = Save.billsDue; var home = You.transform.position; float real = Time.realtimeSinceStartup; GoToMine(); while (!(sceneOn && OnConvoy) && Time.realtimeSinceStartup - real < 90) yield return null;
            Check("on the road", OnConvoy && sceneOn, $"{Time.realtimeSinceStartup - real:0.0} s, {road?.War?.Triangles / 1000}k triangles"); if (!OnConvoy) { Note("1 FAILED"); yield break; } Note($"memory {mem0:0.00} GB before, {Memory_():0.00} GB on the road");
            Time.captureDeltaTime = 1 / 30f; blind = true; Rig.Cam.cullingMask = 0; float began = Time.time; int next = 0; float[] when = { 2.2f, 7, 12, 17, 22, 30, 38 }; string[] what = { "pulling-out", "bram-talks", "looking-at-him", "white-stones", "behind-you", "out-of-your-window", "the-road-ahead" }; string line = "", said = ""; float worst = 0;
            while (OnConvoy && sceneOn && !roadFight && Time.time - began < 150)
            {
                yield return null; float now = Time.time - began; if (subText != null && subText.text != "" && subText.text != line) { line = subText.text; said += "\n    " + line; if (line.StartsWith("That's wrong") || line.StartsWith("CONTACT") || line.StartsWith("Out.")) { yield return PitWait(line.StartsWith("CONTACT") ? 0.25f : 0.5f); yield return Still(line.StartsWith("That's") ? "no-fire" : line.StartsWith("CONTACT") ? "the-blast" : "dark"); if (line.StartsWith("CONTACT")) { yield return PitWait(0.9f); yield return Still("braking"); } } }
                if (next < when.Length && now > when[next]) { roadLookAt = next == 2 ? new Vector2(-62, 8) : next == 3 ? new Vector2(22, 9) : next == 4 ? new Vector2(-148, 10) : next == 5 ? new Vector2(88, 4) : next == 6 ? new Vector2(2, 3) : (Vector2?)null; yield return null; yield return null; yield return Still(what[next++]); }
            }
            Check("the ride ends in the fight", roadFight, $"{Time.time - began:0} s"); Note("  said:" + said); if (roadFight)
            {
                yield return PitWait(1.6f); yield return Still("beside-the-truck"); Check("you stand on the road", road.Grid.Stand(You.transform.position), (You.transform.position - road.RoadO).ToString("0.0")); Check("with a rifle", gunOut && Save.gun == GunKey("m4a1")); float fight = Time.time; int most = 0, shots = 0; float snapAt = Time.time + 4, inWall = 0; bool ok = true;
                while (roadFight && Time.time - fight < 110)
                {
                    yield return null; most = Mathf.Max(most, foes.FindAll(f => f.Active).Count); if (!road.Grid.Stand(You.transform.position)) inWall += Time.deltaTime; foreach (var f in foes) if (f.Active && !road.Grid.Stand(f.Pos)) worst += Time.deltaTime; var near = foes.Find(f => f.Active); if (near != null) { Rig.Yaw = Quaternion.LookRotation(Flat(near.Pos - You.transform.position) + Vector3.forward * 0.001f).eulerAngles.y; Rig.Pitch = 6; }
                    firing = near != null && Mathf.Repeat(Time.time, 2.4f) < 0.7f; if (Time.time > snapAt && shots < 4) { shots++; snapAt = Time.time + 9; yield return Still("fight-" + shots); if (shots == 2) { CameraRig.ThirdPerson = false; Rig.SetFirstPerson(true); } if (shots == 3) { Rig.SetFirstPerson(false); CameraRig.ThirdPerson = true; } } ok &= Deployed;
                }
                firing = false; Check("it's a fight", most >= 2 && ok, $"{most} at once, {Time.time - fight:0} s"); Check("nobody in the rock", inWall < 0.3f && worst < 3, $"you {inWall:0.0} s, them {worst:0.0} s");
                float down = Time.time; while (!sceneOn && Time.time - down < 10) yield return null; int cut = 0; while (OnConvoy && Time.time - down < 60) { yield return null; float n = Time.time - down; if (cut == 0 && n > 3.2f || cut == 1 && n > 6.5f || cut == 2 && subText != null && subText.text.StartsWith("Mister") || cut == 3 && subText != null && subText.text.StartsWith("I counted")) { if (cut == 3) yield return PitWait(0.4f); yield return Still(new[] { "on-the-ground", "boots", "over-you", "the-bag" }[cut++]); } } Check("the bag goes on", cut == 4, cut + " of 4 pictures");
            }
            real = Time.realtimeSinceStartup; while ((!InMine || mineBusy) && Time.realtimeSinceStartup - real < 90) yield return null; Check("you're in the mine", InMine && !OnConvoy && !Deployed); Check("the road's done", Pit.next == 1); Check("the rifle's gone again", Save.guns.Count == guns && Save.armyIssued < 0); Check("no bill, no money gone", Save.billsDue == bill && Save.money == money); Check("time at home stood still", Mathf.Abs(Save.minute - minute) < 12, $"{Save.minute - minute:0.0} min");
            yield return PitWait(4); Check("the mine has its own light", WarLight.On && WarLight.Under != null && !WarLight.Night); Check("you can be seen", You.Look.gameObject.activeSelf); yield return Still("number-41"); blind = false; Rig.Cam.cullingMask = drawn; Time.captureDeltaTime = 0; Note($"memory {Memory_():0.00} GB in the mine");
            LeaveMine(); real = Time.realtimeSinceStartup; while ((InMine || mineBusy) && Time.realtimeSinceStartup - real < 40) yield return null; yield return new WaitForSecondsRealtime(1.5f); Check("home again, where you left", !InMine && Flat(You.transform.position - home).magnitude < 1.5f, You.transform.position.ToString("0.0")); Check("the light's back", !WarLight.On && CameraRig.Cave == null && FightMap.Exact == null); yield return Still("home"); Note($"memory {Memory_():0.00} GB after");
            Application.logMessageReceived -= hook; Check("no errors", errors.Count == 0, errors.Count == 0 ? "" : errors.Count + "\n" + string.Join("\n", errors)); Note(failed == 0 ? "ALL PASSED" : failed + " FAILED");
        }
        /// For the tour: turns your head.
        Vector2? roadLookAt;
    }
}
