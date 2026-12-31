using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours for month two. "narrows" (2980-2999 and 3000-3019): what you can build at the post, the visitor, the mountains on
    /// the table, the night they come for the gate, and the pass itself with what it costs to draw. "monthtwo" (2900-2979): the eight
    /// jobs up there from the table to the pay. With "eyes" in front, through your eyes. Reports: narrows-report.txt, monthtwo-report.txt.
    public partial class Life
    {
        IEnumerator NarrowsShots(Func<string, float, IEnumerator> snap, string folder, bool jobs)
        {
            string file = (jobs ? "monthtwo" : "narrows") + "-report.txt"; var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, file), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            var errors = new List<string>(); Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); }; Application.logMessageReceived += hook; Time.captureDeltaTime = 1 / 15f;
            float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit); bool eyes = OnlyShots.StartsWith("eyes"); string pre = eyes ? "e" : "";
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            IEnumerator Until(Func<bool> done, float most) { for (float t = 0; t < most && !done(); t += Time.deltaTime) yield return null; }
            IEnumerator Still(string name) { bool on = Rig.Cam.enabled; Rig.Cam.enabled = true; yield return null; Time.timeScale = 0; yield return snap(pre + name, 0.3f); Time.timeScale = 1; Rig.Cam.enabled = on; }
            void Push(Vector2 way) => Hud.Stick.ShotThumb = Hud.Stick.ShotThumb == null ? thumb : thumb + way * (85 * unit);
            void LetGo() { Hud.Stick.ShotThumb = null; You.Run = false; firing = false; jobHeld = false; }
            void Look(float yaw, float pitch) { Rig.Yaw = yaw; Rig.ShoulderPitch = pitch; Rig.Snap(); }
            string At(Vector3 p) => (p.x - CT(0, 0).x).ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + (p.z - CT(0, 0).z).ToString("0.0");
            void Put(Vector3 at, float yaw) { LetGo(); You.ResetAll(); You.Place(CityStand(new Vector2(at.x, at.z), 6), yaw); Rig.FollowTarget = You.transform; Look(yaw, 0); cityWay.Clear(); }
            void Kill() { foreach (var f in foes.ToArray()) if (f.Active && f.Team == 2 && (f.Fight || f.Calm)) { f.Hp = 1; lastShotFrom = f.Pos + Vector3.forward * 5; lastShotPower = 1; HitFoe(f, 999, f.Pos + Vector3.up * 1.2f); } }
            void Tap(string label) { var it = Hud.Dial?.Find(label); if (it == null) { Check("the dial has " + label, false, Hud.Dial == null ? "no dial" : ""); return; } Hud.CloseMenu(); it.Pick(); }
            var steerFrom = Vector3.zero; float steerSince = 0;
            bool Steer(Vector3 to)
            {
                // Four seconds in one place: caught on a corner the map is too coarse to show. On a roof by mistake: back down.
                if (Aloft && !OnLadder && to.y < 2) { Rooftops.On = null; Rooftops.Aloft = false; Put(You.transform.position, Rig.Yaw); }
                if (Flat(You.transform.position - steerFrom).magnitude > 1.3f || Time.time > steerSince + 7) { steerFrom = You.transform.position; steerSince = Time.time; }
                else if (Time.time > steerSince + 4) { steerSince = Time.time; Note("INFO    caught at " + At(You.transform.position) + ", moved on"); if (cityWay.Count > 3) { You.Place(cityWay[3], Rig.Yaw); cityWay.Clear(); } }
                var me = You.transform.position; if (Time.time > cityWayAt || cityWay.Count == 0) { cityWayAt = Time.time + 1; cityWay = (karsa.Dry ?? karsa.Grid).FindPath(HouseGrid.ToCell(me), HouseGrid.ToCell(to), true).Select(HouseGrid.ToWorld).ToList(); }
                while (cityWay.Count > 1 && Flat(cityWay[0] - me).magnitude < 0.8f) cityWay.RemoveAt(0); if (cityWay.Count == 0) { Hud.Stick.ShotThumb = null; return false; }
                var d = Flat(cityWay[Mathf.Min(1, cityWay.Count - 1)] - me); if (d.sqrMagnitude > 0.01f) Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, Quaternion.LookRotation(d).eulerAngles.y, 0.35f); Rig.ShoulderPitch = 2; Push(Vector2.up); return true;
            }

            void KillAll() { foreach (var f in foes.ToArray()) if (f.Active && f.Team == 2) { f.Hp = 1; lastShotFrom = f.Pos + Vector3.forward * 5; lastShotPower = 1; HitFoe(f, 999, f.Pos + Vector3.up * 1.2f); } }
            void Face(Vector3 to, float pitch) => Look(Quaternion.LookRotation(Flat(to - You.transform.position) + Vector3.forward * 1e-3f).eulerAngles.y, pitch);

            Hud.CloseModal(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); Save.day = 10; Save.minute = 14 * 60; Save.money = 200000; Save.wanted = 0; Save.karsaTaken = 0; Save.contracts = 9; Save.dayRate = 600; Save.role = 0; Save.lakeDay = 9; Save.tourDay = 22; Save.tourDone = 0xFF; Save.tourSami = 2; Save.tourEnd = 3; Save.tourMonth = true; Save.tourTwo = Save.passEnd = Save.baseUp = Save.baseHeld = Save.corvusSaid = 0; Save.passMonth = false; Save.hands.Clear(); if (CameraRig.FirstPerson != eyes) SwitchView();
            You.Place(new Vector3(-26, 0, -60.2f), 90); yield return Play(1); var was = You.transform.position; GoToPost(); yield return Until(() => !contractBusy && AtBase, 60); yield return Play(1.5f); Check("back at Post Nine, and it's month two", AtBase && MonthNow == 2 && TourToday == 1, "day " + TourToday + ", " + TourRate + " a day"); if (!AtBase) { Finish(); yield break; }
            if (jobs) yield return Jobs(); else yield return Base();
            yield return Home(); Finish();

            IEnumerator Home()
            {
                LetGo(); Rig.Cam.enabled = true; Hud.CloseModal(); if (OnContract) LeaveKarsa(); yield return Until(() => !contractBusy && !OnContract, 25); yield return Play(1.5f); Check("home again", !OnContract && (You.transform.position - was).magnitude < 1.5f && !armyScript && !lakeRide && !lakeNoGun && !postsOn); Check("nothing left behind", karsa == null && WarCity.Here == null && !WarLight.On && tourLoose == null && upsRoot == null && FightMap.Sills.Count == 0 && ridgeMen.Count == 0 && drones.Count == 0 && leaner == null);
            }

            IEnumerator Base()
            {
                yield return Play(0.5f); for (int k = 0; k < PostUps.Length; k++)
                {
                    var u = PostUps[k]; Put(CT(u.Sign.x, u.Sign.y - 1.4f), 0); yield return Play(0.4f); if (k == 0) { Face(CT(u.Sign.x, u.Sign.y), 6); yield return Still("2980-a-board"); } Check("a board for the " + u.Name, scoreArt == "hammer" && objectiveText == "Build: " + u.Name, "'" + objectiveText + "', you at " + At(You.transform.position)); if (scoreArt != "hammer") { Save.baseUp |= 1 << k; UpsStand(); continue; }
                    scorePress?.Invoke(); yield return Play(0.5f); if (k == 1) yield return Still("2981-build-it"); float money = Save.money; Tap("Build it"); yield return Until(() => !contractBusy && HasUp(k), 12); yield return Play(0.5f); Check(u.Name + " stands, and it's paid for", HasUp(k) && Mathf.Abs(money - Save.money - u.Cost) < 1);
                }
                foreach (var (n, x, z, tx, tz, pitch) in new[] { ("2982-gym", 191f, -37f, 198f, -32.5f, 2f), ("2983-armory", 205.6f, -20f, 211.5f, -17f, 2f), ("2984-hospital", 171f, -25f, 171f, -14f, 2f), ("2985-tower", 202f, -14f, 210.8f, -5.2f, -14f), ("2986-helipad", 188f, -44f, 200f, -54f, 3f), ("2987-bar", 204.5f, -29f, 211.5f, -27f, 2f), ("2988-yard", 180f, -8f, 185f, -50f, 1f) }) { Put(CT(x, z), 0); Face(CT(tx, tz), pitch); yield return Play(0.5f); yield return Still(n); }
                Put(CT(171, -14.5f), 0); yield return Play(0.6f); Check("you can walk into the hospital", Flat(You.transform.position - CT(171, -14.5f)).magnitude < 2.5f && scoreArt == "syringe", At(You.transform.position) + ", " + scoreArt);

                Save.tourDone |= 0b11111 << MonthOneJobs; AtPost("fire"); yield return Play(0.6f); var hale = atPost.Find(p => p.Who == -2); Check("somebody from Corvus is waiting", hale != null); if (hale != null) { Put(hale.B.transform.position + new Vector3(-1.2f, 0, 1.4f), 0); Face(hale.B.transform.position, 0); yield return Play(0.6f); yield return Still("2989-ms-hale"); scorePress?.Invoke(); yield return Play(0.5f); yield return Still("2990-corvus"); Tap("Walk her"); yield return Play(0.6f); Check("she remembers what you said", Save.corvusSaid == 2); }
                Save.tourDone = 0xFF; Put(TourPlace("table").at, 0); yield return Play(0.4f); scorePress?.Invoke(); yield return Play(1.3f); Check("the mountains are on the table", Table != null && TableZone == 1 && Table.Jobs == 1 && Table.Places == 0, Table == null ? "no table" : Table.Jobs + " jobs, " + Table.Places + " places"); yield return Still("2991-table-mountains"); Table?.TapJob(JobRoad); yield return Play(0.4f); yield return Still("2992-table-the-road-up"); Table?.Turn(); yield return Play(0.6f); Check("and the city, if you turn it", Table != null && TableZone == 0 && Table.Places > 4); yield return Still("2993-table-city"); Hud.CloseModal(); yield return Play(0.6f);

                // The night they come.
                { int held = Save.baseHeld; float money = Save.money; StartCoroutine(TourSleep(null, true)); yield return Until(() => missionStage == AttackStage && !contractBusy, 14); Check("they come at night", missionStage == AttackStage && WarLight.Night); Put(CT(176, -22), 0); yield return Play(1); yield return Still("2994-the-night-they-come"); bool one = false, two = false, three = false; float hot = 0;
                  for (float t = 0; t < 260 && missionStage == AttackStage && !gateHeld && !gateLost; t += Time.deltaTime) { if (Save.hp < 60) Save.hp = 100; int n = foes.Count(f => f.Team == 2 && f.Active); hot = n > 0 ? hot + Time.deltaTime : 0; if (!one && hot > 6) { one = true; var f = foes.First(q => q.Team == 2 && q.Active); Face(f.Pos, 1); yield return Still("2995-at-the-gate"); } if (!two && bombTruck != null && !bombTruck.Gone && bombTruck.T.position.z - karsa.O.z < 46) { two = true; Face(bombTruck.T.position, 0); yield return Still("2996-it-isnt-stopping"); } if (two && !three && bombTruck != null && !bombTruck.Gone && bombTruck.T.position.z - karsa.O.z < 22) { for (int i = 0; i < 14 && !bombTruck.Gone; i++) { TruckShot(Rig.Cam.transform.position, bombTruck.T.position + Vector3.up * 1.2f); BombTruckTick(0.001f, You.transform.position); } three = true; yield return Play(0.2f); yield return Still("2997-it-stops"); Check("shot often enough, it goes up outside", bombTruck == null || bombTruck.Gone); } if (hot > 15) { Kill(); hot = 0; } yield return null; }
                  Check("the gate held through four waves", gateHeld && gateWave == 4 && two, gateWave + " waves"); yield return Until(() => !contractBusy && AtBase && !tourBusy, 25); yield return Play(1); Check("and in the morning it's still yours", AtBase && !WarLight.Night && Save.baseHeld == held + 1 && Save.money > money, "$" + (Save.money - money)); yield return Still("2998-morning"); }

                // The pass itself, and what it costs.
                Hud.CloseModal(); yield return Curtain(1, 0.2f); var watch = System.Diagnostics.Stopwatch.StartNew(); yield return ZoneTo(1); mission = -1; Note("INFO  the pass came in in " + watch.ElapsedMilliseconds + " ms, longest step " + karsa.Varos.Longest.ToString("0") + " ms (" + karsa.Varos.LongestIn + ")"); yield return Curtain(0, 0.2f); Check("you're in the Narrows", OnPass && karsa.Varos.Ridges.Count > 30 && karsa.Varos.Road.Count > 40);
                using (var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"))
                using (var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"))
                {
                    long mostD = 0, mostT = 0; foreach (var (n, spot, yaw, pitch) in new[] { ("3000-roadblock", "south", 20f, 0f), ("3001-the-first-bend", "pass1", 30f, -6f), ("3002-village", "bend", 65f, 0f), ("3003-well", "well", 200f, 2f), ("3004-farm", "farmdoor", 200f, 2f), ("3005-camp", "camp", 350f, 0f), ("3006-cave", "mouth0", 346f, 0f), ("3007-in-the-cave", "cave0", 166f, 0f), ("3008-bridge", "bridge", 60f, 4f), ("3009-bowl", "bowl", 60f, -2f), ("3010-north", "north", 150f, 0f) })
                    { Put(PassAt(spot), yaw); Look(yaw, pitch); yield return Play(0.6f); yield return Still(n); mostD = Math.Max(mostD, draws.LastValue); mostT = Math.Max(mostT, tris.LastValue); Note("INFO  " + n + ": " + draws.LastValue + " draw calls, " + tris.LastValue + " triangles, you at " + At(You.transform.position) + ", " + Flat(You.transform.position - PassAt(spot)).magnitude.ToString("0.0") + " m off"); }
                    Check("never more to draw than a phone can take", mostT < 3000000 && mostD < 5000, mostD + " draw calls, " + mostT + " triangles");
                }
                foreach (var (a, b) in new[] { ("south", "town"), ("town", "bowl"), ("bowl", "cave3"), ("town", "north"), ("town", "cave0"), ("town", "cave1"), ("south", "cave4"), ("town", "farm"), ("farm", "farmdoor"), ("town", "bridge") }) { var w = karsa.Dry.FindPath(HouseGrid.ToCell(CityStand(new Vector2(PassAt(a).x, PassAt(a).z), 4)), HouseGrid.ToCell(CityStand(new Vector2(PassAt(b).x, PassAt(b).z), 4))); float d = w.Count == 0 ? 999 : Flat(HouseGrid.ToWorld(w[w.Count - 1]) - PassAt(b)).magnitude; Check("a way from " + a + " to " + b, w.Count > 3 && d < 6, w.Count + " steps, ends " + d.ToString("0.0") + " m off"); }
                var sees = new List<string>(); foreach (var spot in new[] { "well", "crash", "bend", "farm" }) sees.Add(spot + " " + karsa.Varos.Ridges.Count(r => { float d = Flat(r - PassAt(spot)).magnitude; return d > 24 && d < 96 && OverTheRocks(r + Vector3.up * 1.6f, PassAt(spot) + Vector3.up * 1.2f); })); Note("INFO  ledges that look down on it: " + string.Join(", ", sees));
                yield return Curtain(1, 0.2f); yield return ZoneTo(0); AtPost("gate"); yield return Curtain(0, 0.2f); Check("and back in the city", !OnPass && AtBase && upsRoot != null);
            }

            IEnumerator Jobs()
            {
                for (int k = MonthOneJobs; k < MonthTwoJobs; k++)
                {
                    if (OnlyShots.EndsWith("few") && k != JobRoad && k != JobWalk) { Save.tourDone |= 1 << k; continue; }
                    var j = TourJobs[k]; float money = Save.money; int days = Save.tourDay, pics = 0, num = 2900 + (k - MonthOneJobs) * 10; Check(j.Name + " is on the table", TourOpen(k)); GoOnTour(k, j.Light == 1, false); yield return Until(() => !contractBusy && OnJob, 60); yield return Play(1.2f); Check(j.Name + " starts", OnJob && tourJob == k && OnPass, "you at " + At(You.transform.position) + ", " + foes.Count + " of them"); if (!OnJob) continue; yield return Still(num + "-" + j.Name.ToLowerInvariant().Replace(' ', '-')); Rig.Cam.enabled = false;
                    IEnumerator Pic(string n) { if (pics < 8) { pics++; yield return Still((num + pics) + "-" + n); } }
                    int backs = 0; float hot = 0, stuck = 0, stood = 0, held = 0; var last = You.transform.position; var done = new HashSet<string>(); int shots = 0; float nextShotAt = 0;
                    for (float t = 0; t < (k == JobWalk ? 700 : 420) && !jobEnding && OnJob; t += Time.deltaTime)
                    {
                        if (t % 60 < Time.deltaTime) Note("INFO    " + t.ToString("0") + " s, step " + jobStep + ", you at " + At(You.transform.position));
                        if (Save.hp < 60) Save.hp = 100; var me = You.transform.position; if (contractBusy) { LetGo(); yield return null; continue; } if (jobStep == 0 || k == JobWalk) foreach (var f in foes) if (f.Calm) f.Wary = 0;
                        var alive = foes.Where(f => f.Team == 2 && f.Active && !f.Calm && !f.Leaving).ToList(); hot = alive.Count > 0 ? hot + Time.deltaTime : 0; if (hot > 7 && done.Add("fight")) { Face(alive.OrderBy(q => (q.Pos - me).sqrMagnitude).First().Pos, 0); yield return Pic("fight"); } if (hot > 13) { KillAll(); hot = 0; }
                        if (Hud.Dial != null && k == JobVarga && jobStep == 2) { yield return Pic("the-card"); Tap("Bring him in"); yield return null; continue; }
                        // At the wheel.
                        if (lakeRide && truck != null)
                        {
                            if (truckHp < 120) truckHp = 420; if (jobStep == 1) { Hud.Stick.ShotThumb = null; if (Mathf.Abs(truck.Speed) < 1.3f) { if (done.Add("blown")) { Rig.Cam.enabled = true; yield return Pic("hit"); Rig.Cam.enabled = false; } scorePress?.Invoke(); } yield return null; continue; }
                            var goal2 = RoadAt(RoadFar(truck.Pos) + 9).at; float off = Mathf.DeltaAngle(truck.Yaw, Quaternion.LookRotation(Flat(goal2 - truck.Pos)).eulerAngles.y); stood = Mathf.Abs(truck.Speed) < 0.2f ? stood + Time.deltaTime : 0; if (stood > 5) { Note("INFO  the truck stands at " + At(truck.Pos) + ", yaw " + truck.Yaw.ToString("0")); for (float b = 0; b < 1.6f; b += Time.deltaTime) { Push(new Vector2(backs % 2 == 0 ? 0.6f : -0.6f, -1)); yield return null; } for (float b = 0; b < 1.4f; b += Time.deltaTime) { Push(new Vector2(backs % 2 == 0 ? -0.5f : 0.5f, 0.7f)); yield return null; } backs++; stood = 0; }
                            float gap = lead != null && !lead.Dead ? lead.S - RoadFar(truck.Pos) : 99; Push(gap < 12 ? new Vector2(0, -0.2f) : new Vector2(Mathf.Clamp(off / 25, -0.7f, 0.7f), Mathf.Abs(off) > 50 ? 0.4f : 0.7f)); if (jobStep == 0 && lead != null && lead.S > blowS * 0.5f && done.Add("road")) yield return Pic("following"); yield return null; continue;
                        }
                        if (k == JobDrones && jobStep == 1 && DronesLeft > 0) { Hud.Stick.ShotThumb = null; var d = drones.First(q => !q.Falling); if ((d.T.position - me).magnitude < 26 && done.Add("drone")) { var v = d.T.position - Rig.Cam.transform.position; Face(d.T.position, -Mathf.Atan2(v.y, Flat(v).magnitude) * Mathf.Rad2Deg); yield return Pic("up-there"); } if (Time.time > nextShotAt && t > 20) { nextShotAt = Time.time + 1.1f; shots++; DroneShot(Rig.Cam.transform.position, d.T.position); } yield return null; continue; }
                        if (k == JobBridge && jobStep == 1) { int on = passTrucks.Count(q => !q.Stopped && Mathf.Abs(q.S - RoadFar(PassAt("bridge"))) < 9.5f); if (on >= 2 && Flat(me - PassAt("bridge")).magnitude > 13) { Face(PassAt("bridge"), 0); yield return Pic("on-the-bridge"); BridgeGoes(); yield return Play(0.35f); yield return Pic("gone"); yield return Play(3); yield return Pic("the-gap"); continue; } }
                        if (jobButtonUp && scorePress != null) { if (scoreArt == "helicopter" && done.Add("kite")) { Face(kite.position, -3); yield return Pic("kite"); } if (scoreArt != "handgun" && scoreArt != "bomb") { LetGo(); scorePress?.Invoke(); yield return Play(0.3f); continue; } }
                        if (jobButtonUp && scorePress == null) { jobHeld = true; Hud.Stick.ShotThumb = null; held += Time.deltaTime; if (done.Add("hands" + scoreArt)) { yield return Play(0.3f); yield return Pic("hands-on"); } if (held < 9) { yield return null; continue; } } else held = 0; jobHeld = false;
                        if (leaner != null && done.Add("lean")) { yield return Play(0.6f); yield return Pic("carrying"); }
                        if (k == JobWalk && walkDay) { Hud.Stick.ShotThumb = null; if (passClock < 20 && done.Add("hide")) { Face(PassAt("mouth3"), 0); yield return Pic("they-walk-past"); } yield return null; continue; }
                        var goal = objective; if (k == JobRoad && jobStep == 1 && leaner == null) { var e = escorts.FirstOrDefault(q => q.B != sami && !q.Down && q.Hp > 0); if (e != null) goal = e.B.transform.position; } else if (k == JobRoad && jobStep >= 1) goal = truck.Pos + Quaternion.Euler(0, truck.Yaw, 0) * Vector3.left * 2.8f; else if (k == JobBridge && jobStep == 0 && bridgeSpots.Count == 3) goal = bridgeSpots[Mathf.Min(passSaid, 2)]; else if (k == JobWalk) goal = leaner == null ? escorts[0].B.transform.position : PassAt(WalkStops[Mathf.Min(jobStep, 3)]); else if ((k == JobKite || k == JobCaves) && jobStep == 0) goal = escorts[0].B.transform.position; else if (k == JobElder && jobStep > 0 && jobStep < 4) goal = me;
                        You.Run = leaner == null; if (Flat(goal - me).magnitude > 1.1f) Steer(goal); else Hud.Stick.ShotThumb = null; bool meant = Flat(goal - me).magnitude <= 1.8f; stuck = !meant && Flat(me - last).magnitude < 0.03f ? stuck + Time.deltaTime : 0; last = me; if (stuck > 5) { stuck = 0; Note("INFO  " + j.Name + ": stuck at " + At(me) + ", step " + jobStep + ", to " + At(goal)); var way = karsa.Dry.FindPath(HouseGrid.ToCell(me), HouseGrid.ToCell(goal)); if (way.Count > 4) You.Place(HouseGrid.ToWorld(way[4]), 0); else if (way.Count > 0) You.Place(CityStand(new Vector2(goal.x, goal.z), 4), 0); } yield return null;
                    }
                    Note("INFO  " + j.Name + ": step " + jobStep + ", waves " + waveJob + ", ridge " + RidgeLeft + ", unnoticed " + !jobLoud + (escorts.Count > 0 && escorts[0].B != null ? ", " + escorts[0].B.name + " " + escorts[0].Hp.ToString("0") + "%" : "") + (k == JobDrones ? ", " + shots + " shots at drones" : "") + (k == JobWalk ? ", blood " + leanBlood.ToString("0.00") : "")); LetGo(); Rig.Cam.enabled = true;
                    yield return Until(() => Hud.Dial != null, 8); yield return Play(0.5f); Check(j.Name + " is done and paid", TourDid(k) && Save.money > money && Save.tourDay == days + j.Days, "$" + (Save.money - money) + ", days " + (Save.tourDay - days)); if (Hud.Dial == null) { yield return BackToPost("gate"); Save.tourDone |= 1 << k; continue; } if (k == JobRoad || k == JobKite) yield return Pic("paid"); bool won = TourDid(k); Save.tourDone |= 1 << k; foreach (var h in Save.hands) { h.back = 0; h.lost = h.left = false; }
                    Tap("Back to Post Nine"); if (k == JobVarga && won) { yield return Play(0.8f); yield return Still("2979-month-two"); Check("month two is over", Save.passMonth && Save.passEnd == 1); Tap("Stay on"); } yield return Until(() => !contractBusy && AtBase, 60); yield return Play(0.5f); Check("back at the post", AtBase && !OnPass && !WarLight.Night);
                }
            }

            void Finish() { foreach (var e in errors) Note("ERROR " + e); Check("no errors", errors.Count == 0, errors.Count + ""); Note(bad == 0 ? "ALL PASS" : bad + " FAILED"); Application.logMessageReceived -= hook; Time.captureDeltaTime = 0; LetGo(); Rig.Cam.enabled = true; }
        }
    }
}
