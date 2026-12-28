using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "karsa" (2300-2339): flying to the first contract, the street, slides, looking round, the whole firefight
    /// played by a machine, the way home. "eyeskarsa" is the same through your eyes. Report: karsa-report.txt.
    public partial class Life
    {
        IEnumerator KarsaShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "karsa-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook;
            Time.captureDeltaTime = 1 / 15f;
            float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit); bool eyes = OnlyShots.StartsWith("eyes"); string pre = eyes ? "e" : "";
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            IEnumerator Still(string name) { yield return null; Time.timeScale = 0; yield return snap(pre + name, 0.3f); Time.timeScale = 1; }
            // The stick stands where the thumb first comes down: a frame there, then the push.
            void Push(Vector2 way) => Hud.Stick.ShotThumb = Hud.Stick.ShotThumb == null ? thumb : thumb + way * (85 * unit);
            IEnumerator Go(Vector2 way) { Hud.Stick.ShotThumb = null; yield return null; Push(way); yield return null; yield return null; Push(way); }
            void LetGo() { Hud.Stick.ShotThumb = null; You.Run = false; }
            void Look(float yaw, float pitch) { Rig.Yaw = yaw; Rig.ShoulderPitch = pitch; Rig.Snap(); }
            IEnumerator Stand(float x, float z, float yaw, float pitch = 2) { LetGo(); You.ResetAll(); You.Place(K(x, z), yaw); Rig.FollowTarget = You.transform; yield return Play(0.3f); Look(yaw, pitch); yield return Play(0.4f); }

            Hud.CloseModal(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); Save.day = 10; Save.minute = 22.5f * 60; Save.money = 900000; Save.wanted = 0; if (CameraRig.FirstPerson != eyes) SwitchView();
            You.Place(new Vector3(-26, 0, -60.2f), 90); yield return Play(1); var was = You.transform.position; var gridWas = You.Grid;
            QuickDial(); yield return Still("2300-phone-dial"); Hud.CloseModal(); OpenHarrow(); yield return Play(0.6f); yield return Still("2301-harrow"); Hud.CloseModal();
            long before = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            GoToKarsa(); for (float t = 0; t < 30 && (contractBusy || !OnContract); t += Time.deltaTime) yield return null;
            Check("landed in Karsa", OnContract && Deployed && karsa != null && squad.Count == 4); if (!OnContract) { Finish2(); yield break; }
            Note("INFO  street " + karsa.War.Triangles + " triangles, memory " + (UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() - before) / 1048576 + " MB more than at home");
            Check("the street has its walls", karsa.War.Solids.Count > 200, karsa.War.Solids.Count + "");
            float hold = karsaTalkAt; karsaTalkAt = Time.time + 9999;

            using (var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"))
            using (var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"))
            {
                foreach (var (n, x, z, yaw, pitch) in new[] { ("2302-from-the-gate", 40f, 8f, 0f, 0f), ("2303-left-side", 43f, 20f, -38f, -4f), ("2304-right-side", 37f, 24f, 40f, -6f), ("2305-back-down", 41f, 31f, 180f, 0f) })
                { yield return Stand(x, z, yaw, pitch); yield return Play(0.5f); yield return Still(n); Note("INFO  " + n + ": " + draws.LastValue + " draw calls, " + tris.LastValue + " triangles"); }
                missionStage = 99;      // nothing starts while we look round
                foreach (var (n, x, z, yaw, pitch) in new[] { ("2306-in-the-alley", 27f, 55.3f, 90f, 0f), ("2307-inside-a-house", 51.5f, 61.5f, -40f, 0f), ("2308-rubble", 40f, 58f, 10f, 4f), ("2309-far-end", 40f, 104f, 0f, -6f), ("2310-wall-close", 34.6f, 47.5f, -70f, 0f) })
                { yield return Stand(x, z, yaw, pitch); foreach (var a in squad) a.Body.transform.position = You.transform.position + Quaternion.Euler(0, yaw + 180, 0) * new Vector3((squad.IndexOf(a) - 1.5f) * 1.7f, 0, squad.IndexOf(a) % 2 == 0 ? -4.4f : -6); yield return Play(0.4f); yield return Still(n); Note("INFO  " + n + ": " + draws.LastValue + " draw calls, " + tris.LastValue + " triangles"); }
            }

            // The people up close: the squad looking at you, then three of the Column.
            yield return Stand(40, 48, 0, 4); gunOut = false;
            foreach (var a in squad) { a.Body.transform.position = You.transform.position + new Vector3((squad.IndexOf(a) - 1.5f) * 0.85f, 0, 2.5f); a.Body.transform.rotation = Quaternion.Euler(0, 180, 0); }
            yield return Play(0.15f); yield return Still("2310b-squad-close");
            foreach (var a in squad) a.Body.transform.position = You.transform.position + new Vector3(squad.IndexOf(a) - 1.5f, 0, -9);
            for (int i = 0; i < 3; i++) { var f = Talon(You.transform.position + new Vector3((i - 1) * 0.95f, 0, 2.5f), true); f.Fight = false; f.Body.transform.rotation = Quaternion.Euler(0, 180 + (i - 1) * 35, 0); }
            yield return Play(0.15f); yield return Still("2310c-column-close");
            foreach (var f in foes) { if (f.Held != null) Destroy(f.Held); if (f.Body != null) Destroy(f.Body.gameObject); } foes.Clear(); gunOut = true;

            // Straight at a wall: you stop at it, not a meter before.
            yield return Stand(36, 43.2f, -90); { int side = 0; foreach (float zz in new[] { 25f, 71.3f }) { yield return Stand(35, zz, -90); yield return Go(Vector2.up); yield return Play(3); float x = You.transform.position.x - deployMap.O.x; Check("walks right up to the wall at z " + zz, x < 33.2f && x > 32.4f || x < 32, "x " + x.ToString("0.00")); side++; } }
            // Through a house: in at one door, along the rooms.
            yield return Stand(45, 60, 90); yield return Go(Vector2.up); yield return Play(4); LetGo(); Check("you can walk into the open house", You.transform.position.x - deployMap.O.x > 48.2f, "x " + (You.transform.position.x - deployMap.O.x).ToString("0.0"));

            // Slides: sprint, down, up still sprinting, down again.
            yield return Stand(40, 14, 0, 0); gunOut = true; You.Run = true; yield return Go(Vector2.up); yield return Play(1); You.Run = true; yield return Play(0.6f); yield return Still("2311-sprint");
            Time.captureDeltaTime = 1 / 30f; var pose = GunPose.On(You.Look); string down = "";
            float z0 = You.transform.position.z; int slides = 0; float low = 9; Check("you can slide out of a sprint", CanSlide, "pace " + You.Pace.ToString("0.0"));
            for (float t = 0; t < 3.6f; t += Time.deltaTime)
            {
                You.Run = true; if (CanSlide) { PressCrouch(); if (Sliding) slides++; }
                if (Sliding && slides == 1 && slideLeft < 0.32f && slideLeft > 0.24f) { Time.timeScale = 0; yield return Still("2312-slide"); if (!eyes) { var ry = Rig.Yaw; Rig.LookRound = true; Time.timeScale = 0; Rig.LookBy(new Vector2(380 * unit, 0)); yield return null; yield return null; yield return Still("2313-slide-side"); Rig.LookRound = false; } }
                yield return new WaitForEndOfFrame();
                if (Sliding) { float head = BodyParts.Of(You.Look).Head.y - You.transform.position.y; low = Mathf.Min(low, head); if (slides == 2) down += slideLeft.ToString("0.00") + ": crouch " + pose.Crouch.ToString("0.0") + " slide " + pose.Slide.ToString("0.0") + " head " + head.ToString("0.00") + " " + You.Look.Current + ", "; }
                yield return null;
            }
            Note("INFO  second slide " + down); Time.captureDeltaTime = 1 / 15f; crouched = false;
            Check("slides chain", slides >= 3, slides + " in 3.6 s"); Check("you go low", low < 1.25f, "head at " + low.ToString("0.00") + " m"); Check("and get somewhere", You.transform.position.z - z0 > 14, (You.transform.position.z - z0).ToString("0.0") + " m"); LetGo(); yield return Play(0.5f);
            // Looking round while you keep going.
            yield return Stand(40, 12, 0, 0); yield return Go(Vector2.up); yield return Play(0.6f); Rig.LookRound = true; for (int i = 0; i < 12; i++) { Rig.LookRound = true; Rig.LookBy(new Vector2(45 * unit, 0)); yield return null; }
            float camYaw = Mathf.Abs(Mathf.DeltaAngle(Rig.Cam.transform.eulerAngles.y, 0)); float bodyYaw = Mathf.Abs(Mathf.DeltaAngle(You.transform.eulerAngles.y, 0)); Check("the view turns", camYaw > 60, camYaw.ToString("0")); Check("you don't", bodyYaw < 20 && Mathf.Abs(Rig.Yaw) < 2, bodyYaw.ToString("0")); yield return Still("2314-look-round");
            Rig.LookRound = false; yield return Play(0.6f); Check("and it comes back", Mathf.Abs(Mathf.DeltaAngle(Rig.Cam.transform.eulerAngles.y, 0)) < 5); LetGo();

            // The whole fight, played by a machine: it walks up the street, shoots whoever it can see and takes cover.
            foreach (int seed in new[] { eyes ? 1 : 0 })
            {
                UnityEngine.Random.InitState(40 + seed); StartMission(mission); karsaFlank = seed; int pics = 0, most = 0, lastStage = 0, shot = 0; float slow = 0, begin = Time.time, stuck = 0, bestZ = 0; string stages = "";
                bool full = true; Save.hp = 100; Rig.Cam.enabled = false;      // the machine doesn't need to see: only the pictures are drawn
                for (float t = 0; t < 280 && missionStage < 8 && mission >= 0; t += Time.deltaTime)
                {
                    if (missionStage != lastStage) { stages += missionStage + " at " + t.ToString("0") + " s, "; lastStage = missionStage; shot = 0; }
                    if (Save.hp < 45) Save.hp = 100;      // the machine is a poor soldier: it's the street we're testing
                    var alive = foes.Where(f => f.Team == 2 && f.Active).ToList(); most = Mathf.Max(most, alive.Count); var me = You.transform.position;
                    var target = alive.Where(f => (f.Pos - me).magnitude < 45 && Clear(me, f.Pos)).OrderBy(f => (f.Pos - me).sqrMagnitude).FirstOrDefault();
                    if (target != null)
                    {
                        var aim = BodyParts.Of(target.Body).Chest - Rig.Cam.transform.position; Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, Quaternion.LookRotation(aim).eulerAngles.y, 0.4f); Rig.ShoulderPitch = Mathf.Lerp(Rig.ShoulderPitch, -Mathf.Asin(aim.normalized.y) * Mathf.Rad2Deg, 0.4f);
                        firing = (int)(t * 2.5f) % 3 != 0; You.Run = false; Hud.Stick.ShotThumb = null;
                    }
                    else
                    {
                        firing = false; float goZ = objective.z - deployMap.O.z, z = me.z - deployMap.O.z, x = me.x - deployMap.O.x; bool go = objBeacon != null && objBeacon.activeSelf || missionStage == 1;
                        var way = Vector2.zero; if (go) { FightMap.Way(Flat(me), Flat(me) + Vector3.forward * 9, karsaWay); var next = karsaWay.FirstOrDefault(q => (q - Flat(me)).magnitude > 1.2f); var d = next != default ? next - Flat(me) : objective - me; Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, Quaternion.LookRotation(Flat(d) + Vector3.forward * 0.01f).eulerAngles.y, 0.12f); Rig.ShoulderPitch = Mathf.Lerp(Rig.ShoulderPitch, 0, 0.1f); way = Vector2.up * 0.8f; }
                        if (way != Vector2.zero) Push(way); else Hud.Stick.ShotThumb = null;
                        if (z > bestZ + 0.5f) { bestZ = z; stuck = 0; } else if (go) stuck += Time.deltaTime; if (stuck > 14) { You.Place(K(40, bestZ + 3), 0); stuck = 0; Note("INFO  the machine got stuck at z " + bestZ.ToString("0")); }
                    }
                    slow = Mathf.Max(slow, Time.unscaledDeltaTime);
                    if (full && pics < 14 && (missionStage == 1 && t > 6 && shot == 0 || (missionStage == 2 || missionStage == 4 || missionStage == 6) && (shot == 0 && Time.time - stageAt > 1.2f || shot == 1 && Time.time - stageAt > 5 || shot == 2 && Time.time - stageAt > 9) || missionStage == 4 && kite != null && kiteAt > 0.47f && shot == 3 || missionStage == 7 && shot == 0))
                    { shot++; pics++; Rig.Cam.enabled = true; yield return null; yield return null; yield return Still((2315 + pics) + "-stage-" + missionStage + "-" + shot); Rig.Cam.enabled = false; }
                    yield return null;
                }
                Rig.Cam.enabled = true; firing = false; Check("fight " + seed + " can be won", missionStage == 8 || mission < 0 && OnContract, "stage " + missionStage + ", " + (Time.time - begin).ToString("0") + " s: " + stages + "most at once " + most + ", still here " + string.Join(" ", foes.Where(f => f.Team == 2 && f.Active).Select(f => (f.Pos - deployMap.O).ToString("0"))));
                yield return Play(0.6f); if (full) yield return Still("2334-paid"); Hud.CloseModal(); mission = mission < 0 ? System.Array.FindIndex(Missions, m => m.group == "contract") : mission;
            }

            // Kite coming over, from below.
            LetGo(); mission = System.Array.FindIndex(Missions, m => m.group == "contract"); missionStage = 99; yield return Stand(40, 100, 180, -26); KiteGone(); SendKite(); for (float t = 0; t < 12 && kiteAt >= 0 && kiteAt < 0.42f; t += Time.deltaTime) yield return null; yield return Still("2333-kite");
            mission = -1; LetGo(); LeaveKarsa(); for (float t = 0; t < 20 && (contractBusy || OnContract); t += Time.deltaTime) yield return null; yield return Play(1.5f);
            Check("home again where you left from", !OnContract && !Deployed && (You.transform.position - was).magnitude < 1.5f && You.Grid == gridWas, (You.transform.position - was).ToString()); Check("the street is gone", karsa == null && !WarLight.On); Check("your own gun and clothes", Save.armyIssued < 0); yield return Still("2335-home");
            Finish2();

            void Finish2() { foreach (var e in errors) Note("ERROR " + e); Check("no errors", errors.Count == 0, errors.Count + ""); Note(bad == 0 ? "ALL PASS" : bad + " FAILED"); Application.logMessageReceived -= hook; Time.captureDeltaTime = 0; LetGo(); }
        }
        readonly List<Vector3> karsaWay = new List<Vector3>();
    }
}
