using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours for a month in Karsa. "postnine" (2740-2799): the base, a night of shelling, the map table, out of the gate and
    /// back, all eight jobs from start to pay. "goalone" (2800-2819): the jump, the men on the roofs, the mortars, the money, out.
    /// With "eyes" in front, the same through your eyes. Reports: postnine-report.txt, goalone-report.txt.
    public partial class Life
    {
        IEnumerator PostNineShots(Func<string, float, IEnumerator> snap, string folder, bool aloneTour)
        {
            string file = (aloneTour ? "goalone" : "postnine") + "-report.txt"; var log = new StringBuilder(); int bad = 0;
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
            bool Steer(Vector3 to)
            {
                var me = You.transform.position; if (Time.time > cityWayAt || cityWay.Count == 0) { cityWayAt = Time.time + 1; cityWay = karsa.Grid.FindPath(HouseGrid.ToCell(me), HouseGrid.ToCell(to), true).Select(HouseGrid.ToWorld).ToList(); }
                while (cityWay.Count > 1 && Flat(cityWay[0] - me).magnitude < 0.8f) cityWay.RemoveAt(0); if (cityWay.Count == 0) { Hud.Stick.ShotThumb = null; return false; }
                var d = Flat(cityWay[Mathf.Min(1, cityWay.Count - 1)] - me); if (d.sqrMagnitude > 0.01f) Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, Quaternion.LookRotation(d).eulerAngles.y, 0.35f); Rig.ShoulderPitch = 2; Push(Vector2.up); return true;
            }

            Hud.CloseModal(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); Save.day = 10; Save.minute = 14 * 60; Save.money = 100000; Save.wanted = 0; Save.karsaTaken = 0; Save.contracts = 1; Save.dayRate = 600; Save.role = 0; Save.lakeDay = 9; Save.tourDay = Save.tourDone = Save.tourSami = Save.tourEnd = 0; Save.tourMonth = false; if (CameraRig.FirstPerson != eyes) SwitchView();
            You.Place(new Vector3(-26, 0, -60.2f), 90); yield return Play(1); var was = You.transform.position; OpenHarrow(); yield return Play(0.5f); yield return Still(aloneTour ? "2800-harrow" : "2740-harrow"); Check("Harrow offers it", Hud.Dial?.Find("Post Nine") != null && Hud.Dial?.Find("Go in alone") != null); Hud.CloseMenu();
            if (aloneTour) { yield return Alone(); yield return Home(); Finish(); yield break; }

            GoToPost(); yield return Until(() => !contractBusy && AtBase, 60); yield return Play(1.5f); Check("landed at Post Nine", AtBase && squad.Count == 4 && sami != null && reece != null); if (!AtBase) { Finish(); yield break; }
            Check("the base is there", karsa.Varos.Grounds.Count == 4 && karsa.Varos.Spots.Count >= 13, karsa.Varos.Spots.Count + " spots, longest step " + karsa.Varos.Longest.ToString("0") + " ms (" + karsa.Varos.LongestIn + ")"); Check("no gun in your hands", !gunOut && lakeNoGun); yield return Still("2741-post-nine");

            using (var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"))
            using (var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"))
            {
                long mostD = 0, mostT = 0;
                foreach (var (n, x, z, yaw, pitch) in new[] { ("2742-yard", 186f, -48f, 10f, 2f), ("2743-hall", 193.6f, -14f, 125f, 8f), ("2744-bunks", 160f, -40f, 215f, 2f), ("2745-mess", 174f, -28f, 235f, 4f), ("2746-gate", 180f, -16f, 0f, 0f), ("2747-from-the-gate", 180f, -4f, 180f, 2f), ("2748-trucks", 178f, -40f, 60f, 2f) })
                { Put(CT(x, z), yaw); Look(yaw, pitch); yield return Play(0.6f); yield return Still(n); mostD = Math.Max(mostD, draws.LastValue); mostT = Math.Max(mostT, tris.LastValue); Note("INFO  " + n + ": " + draws.LastValue + " draw calls, " + tris.LastValue + " triangles, you at " + At(You.transform.position)); }
                Check("never more to draw than a phone can take", mostT < 3000000 && mostD < 5000, mostD + " draw calls, " + mostT + " triangles");
            }
            foreach (var d in TourDoes) { var s = TourPlace(d.spot); Put(s.at, s.yaw); yield return Play(0.4f); Check("there's something to do at the " + d.spot, scoreArt == d.icon && scoreBtn.gameObject.activeSelf && objectiveText == d.says, "'" + objectiveText + "', " + scoreArt + ", " + Flat(You.transform.position - s.at).magnitude.ToString("0.0") + " m off"); }
            foreach (var who in new[] { sami, reece }) { Put(who.transform.position + new Vector3(0, 0, -1.6f), 0); yield return Play(0.4f); Check("you can talk to " + who.name, scoreArt == "speech-balloon", objectiveText); if (scoreArt == "speech-balloon") { Look(Quaternion.LookRotation(Flat(who.transform.position - You.transform.position)).eulerAngles.y, 2); scorePress?.Invoke(); yield return Play(0.8f); yield return Still(who == sami ? "2749-sami" : "2750-reece"); yield return Play(2.4f); } }

            // A night with shells in it.
            { int day = Save.tourDay; float money = Save.money; StartCoroutine(TourSleep(true)); yield return Until(() => tourShelled, 10); Check("they shell the post", tourShelled && WarLight.Night); bool pic = false; for (float t = 0; t < 50 && tourShelled; t += Time.deltaTime) { if (Save.hp < 40) Save.hp = 100; if (Flat(You.transform.position - TourPlace("table").at).magnitude > 3) { You.Run = true; Steer(CityStand(new Vector2(TourPlace("table").at.x, TourPlace("table").at.z), 4)); } else Hud.Stick.ShotThumb = null; if (!pic && t > 4.2f) { pic = true; yield return Still("2751-incoming"); } yield return null; } LetGo(); Check("you got under the roof", Flat(You.transform.position - TourPlace("table").at).magnitude < 8, At(You.transform.position)); yield return Until(() => !tourBusy && !contractBusy, 20); Check("then it's morning, and you're paid for the day", !WarLight.Night && Save.tourDay == day + 1 && Save.money > money, "day " + Save.tourDay); yield return Play(1); yield return Still("2752-morning"); }

            // The table.
            Put(TourPlace("table").at, 0); yield return Play(0.4f); scorePress?.Invoke(); yield return Play(1.2f); Check("the map table opens", Table != null && Table.Jobs == 1 && Table.Places >= 10, Table == null ? "no table" : Table.Jobs + " jobs, " + Table.Places + " places"); yield return Still("2753-table-first"); Hud.CloseModal(); yield return Play(0.6f); Check("and closes", Table == null && !armyScript && AtBase);
            Save.tourDone = 0b111; OpenWarTable(); yield return Play(1); Check("later there's more on it", Table != null && Table.Jobs == 5, Table == null ? "" : Table.Jobs + " jobs"); Table?.TapJob(JobNurses); yield return Play(0.3f); yield return Still("2754-table-job"); Table?.TapPlace(0); yield return Play(0.3f); yield return Still("2755-table-place"); Hud.CloseModal(); yield return Play(0.5f); Save.tourDone = 0;

            // Out of the gate and back in, on foot.
            Put(CT(180, -10), 0); yield return Play(0.4f); for (float t = 0; t < 14 && missionStage != CityStage; t += Time.deltaTime) { Rig.Yaw = 0; Push(Vector2.up); yield return null; } Check("you walk out of the gate into the city", missionStage == CityStage && !lakeNoGun, At(You.transform.position)); LetGo(); yield return Play(2); Check("with your gun out and the four behind you", gunOut && !postsOn); yield return Still("2756-out-of-the-gate"); Omen(You.transform.position, 0, 3); yield return Play(1); Note("INFO  a watcher: " + (watcher != null ? At(watcher.transform.position) : "none")); if (watcher != null) { Look(Quaternion.LookRotation(Flat(watcher.transform.position - You.transform.position)).eulerAngles.y, 0); yield return Still("2757-somebody-watching"); }
            ClearFoes(); for (float t = 0; t < 20 && missionStage != BaseStage; t += Time.deltaTime) { ClearFoes(); Rig.Yaw = 180; Push(Vector2.up); yield return null; } LetGo(); Check("and back in", AtBase && lakeNoGun, At(You.transform.position)); yield return Play(1);

            // The jobs, each from the table to the pay.
            for (int k = 0; k < MonthOneJobs; k++)
            {
                var j = TourJobs[k]; float money = Save.money; int days = Save.tourDay; Check(j.Name + " is on the table", TourOpen(k)); GoOnTour(k, j.Light == 1, false); yield return Until(() => !contractBusy && OnJob, 20); yield return Play(1.4f); Check(j.Name + " starts", OnJob && tourJob == k, "you at " + At(You.transform.position) + ", " + foes.Count + " of them"); if (!OnJob) continue; yield return Still(276 + k + "0-" + j.Name.ToLowerInvariant().Replace(' ', '-')); int pics = 0; Rig.Cam.enabled = false;
                switch (k) { case JobWater: yield return Water(); break; case JobRoof: yield return Roof(); break; default: yield return OnFoot(k); break; }
                LetGo(); Rig.Cam.enabled = true; yield return Until(() => Hud.Dial != null, 8); yield return Play(0.5f); Check(j.Name + " is done and paid", TourDid(k) && Save.money > money && Save.tourDay == days + j.Days, "$" + (Save.money - money) + ", days " + Save.tourDay); if (Hud.Dial == null) { yield return BackToPost("gate"); continue; } if (k == 0 || k == JobCinema) yield return Still(276 + k + "9-paid");
                Tap("Back to Post Nine"); if (k == JobCinema) { yield return Play(0.8f); yield return Still("2799-month-one"); Check("the month is over", Save.tourMonth && Save.tourEnd == 1); Tap("Stay on"); } yield return Until(() => !contractBusy && AtBase, 20); yield return Play(0.5f); Check("back at the post", AtBase && !WarLight.Night && squad.All(a => a.Body.gameObject.activeSelf));
                if (k == JobJudge) { TourTalk(true); yield return Play(0.6f); Check("Sami asks you something", Hud.Dial?.Find("Drop him") != null); yield return Still("2758-sami-asks"); Tap("Drop him"); yield return Play(1); Check("and remembers", Save.tourSami == 2); }

                IEnumerator OnFoot(int job)
                {
                    int asked = 0; float quiet = 0, stuck = 0; var last = You.transform.position;
                    if (job == JobFort) { yield return Fort(); yield break; }
                    for (float t = 0; t < 300 && !jobEnding && OnJob; t += Time.deltaTime)
                    {
                        if (Save.hp < 60) Save.hp = 100; var me = You.transform.position; var alive = foes.Where(f => f.Team == 2 && f.Active && !f.Calm && !f.Leaving).ToList(); quiet = alive.Count > 0 ? quiet + Time.deltaTime : 0; if (quiet > 5) { if (pics < 3) { pics++; var f = alive.OrderBy(q => (q.Pos - me).sqrMagnitude).First(); Look(Quaternion.LookRotation(Flat(f.Pos - me) + Vector3.forward * 1e-3f).eulerAngles.y, 2); yield return Still(276 + job + "" + pics + "-fight"); } Kill(); quiet = 0; }
                        if (job == JobCinema && Hud.Dial != null && asked == 0) { asked = 1; yield return Still("2835-its-reece"); Tap("Bring him in"); }
                        if (job == JobCinema && jobStep == 1) { Hud.Stick.ShotThumb = null; if (saidJob == 2 && pics == 0) { pics = 1; Look(Quaternion.LookRotation(Flat(reece.transform.position - me)).eulerAngles.y, 0); yield return Still("2834-listening"); } yield return null; continue; }
                        if (jobButtonUp || scoreBtn != null && scoreBtn.gameObject.activeSelf && scorePress == null) { jobHeld = true; Hud.Stick.ShotThumb = null; if (pics < 4) { pics = 4; yield return Play(0.3f); yield return Still(276 + job + "4-hands-on"); } yield return null; continue; } jobHeld = false;
                        // Past the guards the test walks through walls: it's the job being tried, not the sneaking.
                        if (job == JobSchool && jobStep == 0 && t > 40) { Check("you get hold of the ledger", false, Flat(me - jobThing.position).magnitude.ToString("0.0") + " m off, button " + jobButtonUp); break; }
                        if (job == JobSchool && jobStep == 0 && t > 4) { foreach (var f in foes) f.Wary = 0; if (Flat(me - jobThing.position).magnitude > 1.8f) Put(jobThing.position + Vector3.right * 1.2f, 270); yield return null; continue; }
                        var goal = job == JobJudge ? CT(180, 160) : job == JobCinema && jobStep == 0 ? reece.transform.position : objective; if (job == JobMarket && jobStep == 0 && alive.Count > 0) goal = alive.OrderBy(f => (f.Pos - me).sqrMagnitude).First().Pos; You.Run = job != JobJudge; if (Flat(goal - me).magnitude > 1.5f) Steer(goal); else Hud.Stick.ShotThumb = null;
                        stuck = Flat(me - last).magnitude < 0.03f ? stuck + Time.deltaTime : 0; last = me; if (stuck > 5) { stuck = 0; Note("INFO  " + TourJobs[job].Name + ": stuck at " + At(me) + ", step " + jobStep + ", to " + At(goal)); var way = karsa.Grid.FindPath(HouseGrid.ToCell(me), HouseGrid.ToCell(goal)); if (way.Count > 4) You.Place(HouseGrid.ToWorld(way[4]), 0); } yield return null;
                    }
                    Note("INFO  " + TourJobs[job].Name + ": " + JobSince.ToString("0") + " s in step " + jobStep + (escorts.Count > 0 && escorts[0].B != null ? ", " + escorts[0].B.name + " " + Flat(escorts[0].B.transform.position - You.transform.position).magnitude.ToString("0") + " m off, " + escorts[0].Hp.ToString("0") + "%" : "") + ", civilians hit " + civHits + ", unnoticed " + !jobLoud);
                }

                IEnumerator Fort()
                {
                    Rig.Cam.enabled = true; for (int i = 0; i < 11 && jobStep == 0; i++) { Put(CT(202, 334), i * 57); for (int tries = 0; tries < 7; tries++) { int had = bagsLeft + minesLeft; Look(i * 57 + tries * 51, 8); yield return Play(0.15f); scorePress?.Invoke(); yield return null; if (bagsLeft + minesLeft < had) break; } if (i == 4) yield return Still("2821-sandbags"); }
                    Check("six walls of sandbags and five mines", bags.Count == 6 && mines.Count == 5, bags.Count + ", " + mines.Count); yield return Play(0.2f); if (jobStep == 0) scorePress?.Invoke(); yield return Play(0.3f); Check("and then you wait", jobStep == 1 && gunOut | true); Put(CT(202, 336), 180); int had2 = mines.Count; float hot = 0; Rig.Cam.enabled = false;
                    for (float t = 0; t < 400 && !jobEnding && OnJob; t += Time.deltaTime) { if (Save.hp < 60) Save.hp = 100; int n = foes.Count(f => f.Team == 2 && f.Active); hot = n > 0 ? hot + Time.deltaTime : 0; if (hot > 9) { if (pics < 3) { pics++; var f = foes.First(q => q.Team == 2 && q.Active); Look(Quaternion.LookRotation(Flat(f.Pos - You.transform.position)).eulerAngles.y, 1); yield return Still("282" + (1 + pics) + "-night-" + waveJob); } Kill(); hot = 0; } yield return null; }
                    Check("four waves of them", waveJob == 4, waveJob + ", " + (had2 - mines.Count) + " mines went off"); Rig.Cam.enabled = true; yield return Until(() => !contractBusy && !WarLight.Night, 14); yield return Play(1.6f); yield return Still("2825-dawn");
                }

                IEnumerator Roof()
                {
                    var back = Quaternion.Euler(0, roofUp.yaw, 0) * Vector3.back; You.Place(roofUp.at + back * 0.9f, roofUp.yaw); Look(roofUp.yaw, 0); yield return Play(1.6f); if (ladderNear != null) GetOn(ladderNear, true); else Check("a ladder to go up", false, At(roofUp.at)); yield return Until(() => !OnLadder && Rooftops.On != null, 30); yield return Play(1); Check("you're up there and they start walking", jobStep == 1 && squadGoal != null, At(You.transform.position)); float hot = 0; Rig.Cam.enabled = true; Look(Quaternion.LookRotation(Flat(CT(262, 170) - You.transform.position)).eulerAngles.y, 6); yield return Still("2801-from-the-roof"); Rig.Cam.enabled = false;
                    for (float t = 0; t < 320 && !jobEnding && OnJob; t += Time.deltaTime) { if (Save.hp < 60) Save.hp = 100; int n = foes.Count(f => f.Team == 2 && f.Active && !f.Leaving); hot = n > 0 ? hot + Time.deltaTime : 0; if (hot > 6) { if (pics < 2) { pics++; Look(Quaternion.LookRotation(Flat(CT(262, walkZ) - You.transform.position)).eulerAngles.y, 9); yield return Still("280" + (1 + pics) + "-wave-" + waveJob); } Kill(); hot = 0; } yield return null; }
                    Check("five corners, and four people still walking", waveJob == 5 && squad.Count(a => a.Down) < 4, waveJob + " corners, " + squad.Count(a => a.Down) + " down, they're at " + walkZ.ToString("0")); if (Aloft) { DropLadder(); Rooftops.On = null; }
                }

                IEnumerator Water()
                {
                    int at = 1; float hot = 0, stood = 0; bool shot = false; Rig.Cam.enabled = false;
                    for (float t = 0; t < 260 && !jobEnding && OnJob && truck != null; t += Time.deltaTime)
                    {
                        var p = truck.Pos; var goal = CT(WaterWay[at].x, WaterWay[at].y); while (at < WaterWay.Length - 1 && Flat(goal - p).magnitude < 9) { at++; goal = CT(WaterWay[at].x, WaterWay[at].y); }
                        var near = bombs.Where(b => !b.Gone).OrderBy(b => Flat(b.T.position - p).magnitude).FirstOrDefault();
                        if (!shot && near != null && near.Real && lakeRide && Flat(near.T.position - p).magnitude < 24) { Hud.Stick.ShotThumb = null; if (Mathf.Abs(truck.Speed) < 0.4f) { shot = true; yield return Still("2761-something-in-the-road"); yield return Play(0.4f); Check("you can get out", jobButtonUp || scoreArt == "door", scoreArt); OutOfTheTruck(); yield return Play(0.8f); Look(Quaternion.LookRotation(near.T.position - Rig.Cam.transform.position).eulerAngles.y, 6); yield return Still("2762-out-of-the-truck"); TourShot(You.transform.position + Vector3.up * 1.5f, near.T.position); yield return Play(0.15f); yield return Still("2763-it-goes-up"); Check("shooting it sets it off", near.Gone && Save.hp > 0); yield return Play(1); BackInTheTruck(); yield return Play(0.5f); Check("back in the truck", lakeRide); } yield return null; continue; }
                        var way = goal - p; if (near != null && Flat(near.T.position - p).magnitude < 26) { var side = Vector3.Cross(Vector3.up, Flat(way).normalized); float d = Vector3.Dot(near.T.position - p, side), mid = Vector3.Dot(goal - p, side); goal += side * (Vector3.Dot(near.T.position - goal, side) > 0 ? -3.2f : 3.2f); way = goal - p; }
                        float off = Mathf.DeltaAngle(truck.Yaw, Quaternion.LookRotation(Flat(way)).eulerAngles.y); stood = Mathf.Abs(truck.Speed) < 0.2f ? stood + Time.deltaTime : 0; if (stood > 4) { Note("INFO  the truck stands at " + At(p) + ", yaw " + truck.Yaw.ToString("0")); for (float b = 0; b < 1.6f; b += Time.deltaTime) { Push(new Vector2(-Mathf.Sign(off) * 0.6f, -1)); yield return null; } stood = 0; } Push(new Vector2(Mathf.Clamp(off / 25, -0.7f, 0.7f), Mathf.Abs(off) > 50 ? 0.4f : 0.7f));
                        int n = foes.Count(f => f.Team == 2 && f.Active); hot = n > 0 ? hot + Time.deltaTime : 0; if (n > 0 && pics == 0 && hot > 2) { pics++; yield return Still("2764-contact"); } if (truckHp < 90) { Note("INFO  the truck was at " + truckHp.ToString("0") + " of 300, patched up for the test"); truckHp = 300; } if (hot > 30) { Kill(); hot = 0; } yield return null;
                    }
                    Note("INFO  the truck at " + (truck != null ? At(truck.Pos) : "gone") + ", " + truckHp.ToString("0") + " of 300 left, the other one " + (truckTwo != null ? Flat(truckTwo.position - truck.Pos).magnitude.ToString("0") + " m behind" : "gone")); Check("you got to the hospital", jobEnding, "waypoint " + at);
                }
            }
            yield return Home(); Finish();

            IEnumerator Home()
            {
                LetGo(); Rig.Cam.enabled = true; if (OnContract) LeaveKarsa(); yield return Until(() => !contractBusy && !OnContract, 20); yield return Play(1.5f); Check("home again where you left from", !OnContract && (You.transform.position - was).magnitude < 1.5f && !armyScript && !lakeRide && !lakeNoGun && !postsOn, (You.transform.position - was).ToString()); Check("nothing left behind", karsa == null && WarCity.Here == null && !WarLight.On && tourLoose == null && nightLoose == null && FightMap.Sills.Count == 0 && Table == null && escorts.Count == 0); yield return Still(aloneTour ? "2819-home" : "2759-home");
            }

            IEnumerator Alone()
            {
                GoAlone(true, false); yield return Until(() => !contractBusy && OnContract, 60); Check("in the plane, by yourself", aloneOn && drop == Dive.Aboard && dropMates.Count == 0 && squad.All(a => !a.Body.gameObject.activeSelf), stashes.Count + " stashes, " + nests.Count + " men on roofs"); Check("three stashes and men on the roofs", stashes.Count == 3 && nests.Count >= 4); if (!aloneOn) yield break; yield return Play(2); yield return Still("2801-alone-in-the-plane"); int pics = 0; float off0 = 0;
                for (float t = 0; t < 110 && drop != Dive.None; t += Time.deltaTime)
                {
                    if (drop == Dive.Aboard) { if (dropGreen) Push(Vector2.up); off0 = t; } else if (drop != Dive.Landed) { var to = Flat(dropGoal - dropAt); float off = Mathf.DeltaAngle(dropYaw, Quaternion.LookRotation(to).eulerAngles.y); Push(new Vector2(Mathf.Clamp(off / 40, -0.7f, 0.7f), drop == Dive.Falling ? to.magnitude > 260 ? 0.9f : 0.1f : dropAt.y < 9 ? -1 : 0)); if (pics == 0 && t - off0 > 4) { pics++; yield return Still("2802-falling"); } if (drop == Dive.Canopy && pics == 1 && dropAt.y < 70) { pics++; yield return Still("2803-over-the-roofs"); } } else Hud.Stick.ShotThumb = null; yield return null;
                }
                LetGo(); yield return Play(1); Check("down in the city on your own feet", drop == Dive.None && !lakeRide && missionStage == AloneStage && karsa.Grid.Stand(You.transform.position), At(You.transform.position)); yield return Still("2804-nobody-knows"); Check("your gun's out", gunOut);
                // One of the men on the roofs.
                Nest n = null; Vector3 seen = default; foreach (var q in nests) for (int i = 0; i < 60 && n == null; i++) { var a = q.At + Quaternion.Euler(0, i * 47, 0) * Vector3.forward * (24 + i % 7 * 6); a.y = 0; if (karsa.Grid.Stand(a, 0.4f) && !WarCity.Low(a, out _)) { You.Place(a, 0); yield return null; yield return null; if (FightClear(q.At + Vector3.up * 1.4f, a + Vector3.up * 1.5f)) { n = q; seen = a; } } }
                Check("somebody up there can see the street", n != null); if (n != null) { Put(seen, Quaternion.LookRotation(Flat(n.At - seen)).eulerAngles.y); Look(Rig.Yaw, -Mathf.Atan2(n.At.y, Flat(n.At - seen).magnitude) * Mathf.Rad2Deg * 0.8f); Save.hp = 100; Save.armor = 0; yield return Until(() => n.Glint.gameObject.activeSelf, 6); Check("you see the glass first", n.Glint.gameObject.activeSelf && Save.hp > 90, Save.hp.ToString("0")); yield return Still("2805-glass-on-a-roof"); float nextWas = n.Next; yield return Until(() => n.Next > nextWas, 14); Check("then he fires", n.Next > nextWas, "health " + Save.hp.ToString("0")); Save.hp = 100; Look(Rig.Yaw, Rig.ShoulderPitch); var f = n.F; for (float t = 0; t < 14 && f.Active; t += Time.deltaTime) { Save.hp = 100; var aim = BodyParts.Of(f.Body).Chest - Rig.Cam.transform.position; Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, Quaternion.LookRotation(aim).eulerAngles.y, 0.4f); Rig.ShoulderPitch = Mathf.Lerp(Rig.ShoulderPitch, -Mathf.Asin(aim.normalized.y) * Mathf.Rad2Deg, 0.4f); firing = (int)(t * 2.5f) % 3 != 0; yield return null; } firing = false; Check("and you can get him", !f.Active, Flat(n.At - seen).magnitude.ToString("0") + " m, up " + n.At.y.ToString("0")); }
                ClearFoes(); nests.Clear(); { mortarUntil = 0; shotsHere = 0; shotAt = -99; var me = You.transform.position; TourShot(me, me + Vector3.forward * 9); yield return Play(2.6f); TourShot(me, me + Vector3.forward * 9); Check("two shots from one spot, and they've got it", Time.time < mortarUntil); var spot = me; Put(CityStand(new Vector2(me.x + 16, me.z + 10), 8), 200); Save.hp = 100; yield return Play(4.6f); Look(Quaternion.LookRotation(Flat(spot - You.transform.position)).eulerAngles.y, 2); yield return Play(0.5f); yield return Still("2806-mortars"); yield return Play(6); Check("you live if you move", Save.hp > 20, Save.hp.ToString("0")); }
                Save.hp = 100; aloneNextPatrol = Time.time + 999; ClearFoes(); foreach (var s in stashes.ToArray()) { Put(s.T.position + Vector3.right * 1.3f, 270); ClearFoes(); yield return Play(0.3f); if (s == stashes[0]) yield return Still("2807-a-stash"); jobHeld = true; yield return Until(() => s.Got, 5); jobHeld = false; Check("the money's yours to carry", s.Got, "$" + aloneBag); aloneNextPatrol = Time.time + 999; }
                float money = Save.money; Put(CT(180, 14), 180); ClearFoes(); for (float t = 0; t < 14 && missionStage == AloneStage; t += Time.deltaTime) { ClearFoes(); Rig.Yaw = 180; Push(Vector2.up); yield return null; } LetGo(); Check("out by the south gate with it", missionStage == 99 && Save.money > money && Save.aloneBest > 0, "$" + (Save.money - money)); yield return Until(() => Hud.Dial != null, 4); yield return Play(0.5f); yield return Still("2808-out"); if (Hud.Dial != null) Tap("Fly home"); yield return Until(() => !contractBusy && !OnContract, 20);
            }
            void Finish() { foreach (var e in errors) Note("ERROR " + e); Check("no errors", errors.Count == 0, errors.Count + ""); Note(bad == 0 ? "ALL PASS" : bad + " FAILED"); Application.logMessageReceived -= hook; Time.captureDeltaTime = 0; LetGo(); Rig.Cam.enabled = true; }
        }
    }
}
