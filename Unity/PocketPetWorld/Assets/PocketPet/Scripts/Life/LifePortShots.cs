using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours for month three. "port" (3200-3239): Port Selka on the table and for real, what it costs to draw, up onto the ship,
    /// the goodbye, the front door and the shelf in the gun room. "monththree" (3100-3189): the nine jobs from the table to the pay.
    /// With "eyes" in front, through your eyes. Reports: port-report.txt, monththree-report.txt.
    public partial class Life
    {
        IEnumerator PortShots(Func<string, float, IEnumerator> snap, string folder, bool jobs)
        {
            string file = (jobs ? "monththree" : "port") + "-report.txt"; var log = new StringBuilder(); int bad = 0;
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
                var d = Flat(NextOn(cityWay, me) - me); if (d.sqrMagnitude > 0.01f) Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, Quaternion.LookRotation(d).eulerAngles.y, 0.35f); Rig.ShoulderPitch = 2; Push(Vector2.up); return true;
            }

            void KillAll() { foreach (var f in foes.ToArray()) if (f.Active && f.Team == 2) { f.Hp = 1; lastShotFrom = f.Pos + Vector3.forward * 5; lastShotPower = 1; HitFoe(f, 999, f.Pos + Vector3.up * 1.2f); } }
            void Face(Vector3 to, float pitch) => Look(Quaternion.LookRotation(Flat(to - You.transform.position) + Vector3.forward * 1e-3f).eulerAngles.y, pitch);

            // Straight at it, for up on a deck where there's no map to find the way with.
            void Toward(Vector3 to) { Rig.Yaw = Quaternion.LookRotation(Flat(to - You.transform.position) + Vector3.forward * 1e-3f).eulerAngles.y; Rig.ShoulderPitch = 2; Push(Vector2.up); }
            IEnumerator UpTheLadder(Vector3 foot, float most = 20) { for (float t = 0; t < most && Flat(You.transform.position - foot).magnitude > 0.35f; t += Time.deltaTime) { Steer(foot); yield return null; } LetGo(); yield return Until(() => ladderNear != null, 3); if (ladderNear == null) yield break; GetOn(ladderNear, ladderUp); yield return Until(() => !OnLadder && !Leaping, 25); yield return Play(0.4f); }

            Hud.CloseModal(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); Save.day = 10; Save.minute = 14 * 60; Save.money = 200000; Save.wanted = 0; Save.karsaTaken = 0xFFF; Save.contracts = 9; Save.dayRate = 600; Save.role = 0; Save.lakeDay = 9; Save.tourDay = 55; Save.tourDone = 0xFFFF; Save.tourSami = 2; Save.tourEnd = 3; Save.tourMonth = Save.passMonth = true; Save.tourTwo = 24; Save.passEnd = 1; Save.baseUp = 0b111111; Save.baseHeld = 1; Save.corvusSaid = 2; Save.tourThree = Save.portTried = Save.portEnd = Save.haleEnd = Save.homeComing = 0; Save.portMonth = Save.cityFell = false; Save.hands.Clear(); if (CameraRig.FirstPerson != eyes) SwitchView();
            You.Place(new Vector3(-26, 0, -60.2f), 90); yield return Play(1); var was = You.transform.position; GoToPost(); yield return Until(() => !contractBusy && AtBase, 60); yield return Play(1.5f); Check("back at Post Nine, and it's month three", AtBase && MonthNow == 3 && TourToday == 1, "day " + TourToday + ", " + TourRate + " a day"); if (!AtBase) { Finish(); yield break; }
            if (jobs) yield return Jobs(); else yield return Place();
            yield return Home_(); Finish();

            IEnumerator Home_()
            {
                LetGo(); Rig.Cam.enabled = true; Hud.CloseModal(); if (OnContract) LeaveKarsa(); yield return Until(() => !contractBusy && !OnContract, 25); yield return Play(1.5f); Check("home again", !OnContract && !armyScript && !lakeRide && !lakeNoGun && !postsOn); Check("nothing left behind", karsa == null && WarCity.Here == null && !WarLight.On && tourLoose == null && upsRoot == null && FightMap.Sills.Count == 0 && ridgeMen.Count == 0 && drones.Count == 0 && ourTank == null && theirTank == null && corvusPart == 0);
            }

            IEnumerator Place()
            {
                Put(TourPlace("table").at, 0); yield return Play(0.4f); scorePress?.Invoke(); yield return Play(1.3f); Check("the port is on the table", Table != null && TableZone == 2 && Table.Jobs == 1 && Table.Places == 0, Table == null ? "no table" : "zone " + TableZone + ", " + Table.Jobs + " jobs"); yield return Still("3200-table-port"); Table?.TapJob(JobPics); yield return Play(0.4f); yield return Still("3201-table-three-pictures"); Table?.Turn(); yield return Play(0.5f); Check("the city next", TableZone == 0); Table?.Turn(); yield return Play(0.5f); Check("then the mountains", TableZone == 1); Hud.CloseModal(); yield return Play(0.6f);
                yield return Curtain(1, 0.2f); var watch = System.Diagnostics.Stopwatch.StartNew(); yield return ZoneTo(2); mission = -1; Note("INFO  the port came in in " + watch.ElapsedMilliseconds + " ms, longest step " + karsa.Varos.Longest.ToString("0") + " ms (" + karsa.Varos.LongestIn + ")"); yield return Curtain(0, 0.2f); Check("you're in Port Selka", OnPort && karsa.Varos.Ridges.Count > 40 && karsa.Varos.Road.Count > 6 && karsa.Varos.Ladders.Count > 10);
                using (var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"))
                using (var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"))
                {
                    long mostD = 0, mostT = 0; foreach (var (n, x, z, yaw, pitch) in new[] { ("3202-south-gate", 200f, 10f, 0f, 0f), ("3203-customs", 176f, 40f, 250f, 0f), ("3204-quay", 114f, 92f, 350f, -4f), ("3205-under-the-ship", 103f, 140f, 300f, -12f), ("3206-in-the-yard", 181f, 150f, 20f, -4f), ("3207-yard-road", 236f, 100f, 0f, 0f), ("3208-black-boxes", 116f, 252f, 340f, 0f), ("3209-shed", 157f, 246f, 90f, 0f), ("3210-refinery-gate", 248f, 179f, 90f, -6f), ("3211-valve", 262f, 188f, 100f, -8f), ("3212-control-room", 306f, 152f, 60f, 0f), ("3213-tanks", 282f, 286f, 60f, -4f), ("3214-the-wall", 94f, 311f, 270f, 0f), ("3215-the-light", 54f, 311f, 270f, -4f), ("3216-back-from-the-light", 42f, 311f, 110f, 0f), ("3217-missile", 152f, 284f, 330f, 0f) })
                    { Put(CT(x, z), yaw); Look(yaw, pitch); yield return Play(0.6f); yield return Still(n); mostD = Math.Max(mostD, draws.LastValue); mostT = Math.Max(mostT, tris.LastValue); Note("INFO  " + n + ": " + draws.LastValue + " draw calls, " + tris.LastValue + " triangles, you at " + At(You.transform.position)); }
                    Check("never more to draw than a phone can take", mostT < 3000000 && mostD < 5000, mostD + " draw calls, " + mostT + " triangles");
                }
                foreach (var (a, b) in new[] { ("south", "yard"), ("south", "quay"), ("quay", "quay2"), ("quay2", "sheda"), ("yardin", "refgate"), ("refgate", "control"), ("refgate", "valve0"), ("refgate", "valve1"), ("refgate", "valve2"), ("quay2", "mole"), ("mole", "light"), ("quay2", "missile"), ("refgate", "tanks"), ("south", "north") }) { var w = karsa.Dry.FindPath(HouseGrid.ToCell(CityStand(new Vector2(PassAt(a).x, PassAt(a).z), 4)), HouseGrid.ToCell(CityStand(new Vector2(PassAt(b).x, PassAt(b).z), 4))); float d = w.Count == 0 ? 999 : Flat(HouseGrid.ToWorld(w[w.Count - 1]) - PassAt(b)).magnitude; Check("a way from " + a + " to " + b, w.Count > 3 && d < 6, w.Count + " steps, ends " + d.ToString("0.0") + " m off"); }
                Put(CT(104, 113), 270); yield return Play(0.5f); yield return UpTheLadder(CT(100.5f, 113.5f)); Check("up the ladder onto the ship", You.transform.position.y > 3.5f && OnTheShip(You.transform.position), At(You.transform.position)); if (You.transform.position.y > 3)
                {
                    var to = CT(96.2f, 150); for (float t = 0; t < 16 && Flat(You.transform.position - to).magnitude > 1; t += Time.deltaTime) { Toward(to); yield return null; } LetGo(); Check("and along her deck", You.transform.position.y > 3.5f && Flat(You.transform.position - to).magnitude < 3, At(You.transform.position)); Look(350, 0); yield return Play(0.3f); yield return Still("3218-on-her-deck"); Look(100, 6); yield return Play(0.3f); yield return Still("3219-the-port-from-her-deck");
                }
                corvusPart = 1; Rooftops.On = null; Rooftops.Aloft = false; Put(CT(114, 200), 180); var gray = new List<Foe>(); for (int i = 0; i < 3; i++) { var f = Talon(CityStandAt(111 + i * 2.6f, 194), true, 60); f.Fight = false; f.Story = true; f.Body.transform.rotation = Quaternion.Euler(0, 0, 0); gray.Add(f); } yield return Play(0.4f); yield return Still("3220-corvus"); foreach (var f in gray) { Remove(f); foes.Remove(f); } corvusPart = 0;
                yield return Curtain(1, 0.2f); yield return ZoneTo(0); AtPost("gate"); yield return Curtain(0, 0.2f); Check("and back in the city", !OnPort && AtBase); yield return Goodbye_();
            }

            IEnumerator Goodbye_()
            {
                foreach (var h in Save.hands) h.trust = Mathf.Max(h.trust, 70); if (!AtBase || !Save.portMonth) { Save.portMonth = true; StartCoroutine(Farewell()); yield return Play(1); } yield return Until(() => !contractBusy && AtBase, 30); var pad = TourPlace("helipad").at; Put(pad + new Vector3(0, 0, -1), 20); yield return Until(() => squad.Count(a => a.Active && Flat(a.Pos - pad).magnitude < 7.5f) >= Mathf.Min(3, squad.Count), 25); yield return Play(1.5f); Face(pad + Quaternion.Euler(0, 50, 0) * Vector3.forward * 5, 0); yield return Play(0.3f); yield return Still("3230-the-goodbye"); Check("they came to say it", squad.Count(a => a.Active && Flat(a.Pos - pad).magnitude < 9) >= 2, squad.Count + " of them");
                homeTest = true; LeaveKarsa(); yield return Until(() => !contractBusy && !OnContract, 30); homeTest = false; yield return Play(0.8f); Check("at your own front door", Flat(You.transform.position - Home.FrontDoor).magnitude < 14 && homeScene, You.transform.position.ToString("0.0")); yield return Still("3231-the-front-door"); yield return Play(2.6f); yield return Still("3232-mochi"); Check("Mochi got to you first", Flat(Mochi.transform.position - You.transform.position).magnitude < 3);
                if (homeLove != null) { for (float t = 0; t < 12 && homeLove != null && Flat(You.transform.position - homeLove.transform.position).magnitude > 2.2f; t += Time.deltaTime) { Toward(homeLove.transform.position); yield return null; } LetGo(); if (homeLove != null) Face(homeLove.transform.position, 0); yield return Play(1); yield return Still("3233-the-porch-light"); } yield return Until(() => Save.homeComing == 2, 40); Check("home", Save.homeComing == 2 && !homeScene);
                Save.gunRoom = true; yield return EnterSecretRoom(); yield return Play(0.6f); if (SecretRoom != null && trophyShelf != null) { var p = SecretRoom.TrophyWall.position; You.Place(new Vector3(p.x - 1.7f, 0, p.z), 90); Look(90, 8); yield return Play(0.5f); yield return Still("3234-the-shelf"); } Check("a shelf in the gun room", trophyShelf != null && trophyShelf.childCount > 0); yield return LeaveSecretRoom(); yield return Play(0.5f);
            }

            IEnumerator Jobs()
            {
                for (int k = MonthTwoJobs; k < JobBread; k++)
                {
                    // "eyesmonththreefew" leaves out the first; "...a" and "...b" are the rest in two halves, side by side.
                    if (OnlyShots.Length > 14 && (k == JobPics || OnlyShots.EndsWith("a") && k > JobStroud || OnlyShots.EndsWith("b") && k <= JobStroud)) { Save.tourDone |= 1 << k; continue; }
                    var j = TourJobs[k]; float money = Save.money; int days = Save.tourDay, pics_ = 0, num = 3100 + (k - MonthTwoJobs) * 10; Check(j.Name + " is on the table", TourOpen(k)); GoOnTour(k, j.Light == 1, false); yield return Until(() => !contractBusy && OnJob, 60); yield return Play(1.2f); Check(j.Name + " starts", OnJob && tourJob == k && karsa.Varos.Zone == j.Zone, "you at " + At(You.transform.position) + ", " + foes.Count + " of them"); if (!OnJob) continue; yield return Still(num + "-" + j.Name.ToLowerInvariant().Replace(' ', '-')); Rig.Cam.enabled = false;
                    IEnumerator Pic(string n) { if (pics_ < 8) { pics_++; yield return Still((num + pics_) + "-" + n); } }
                    float hot = 0, stuck = 0, stood = 0, held = 0; var last = You.transform.position; var done = new HashSet<string>(); int moved = 0;
                    for (float t = 0; t < 420 && !jobEnding && OnJob; t += Time.deltaTime)
                    {
                        if (Save.hp < 60) Save.hp = 100; var me = You.transform.position; if (contractBusy) { LetGo(); yield return null; continue; } if (!jobLoud) foreach (var f in foes) if (f.Calm) f.Wary = 0; foreach (var e in escorts) if (e.Hp > 0 && e.Hp < 50) e.Hp = 60; if (ourTank != null && ourTank.Hp < 40) ourTank.Hp = 60;
                        var alive = foes.Where(f => f.Team == 2 && f.Active && !f.Calm && !f.Leaving).ToList(); hot = alive.Count > 0 ? hot + Time.deltaTime : 0; if (hot > 6 && done.Add("fight")) { Face(alive.OrderBy(q => (q.Pos - me).sqrMagnitude).First().Pos, 0); yield return Pic("fight"); } if (hot > 13) { KillAll(); hot = 0; }
                        if (Hud.Dial != null) { yield return Pic(k == JobMole ? "ms-hale" : "the-question"); Tap(k == JobMole ? "Bring her in" : k == JobLast ? "Take both of them" : "Stand with"); yield return null; continue; }
                        if (OnLadder || Leaping) { yield return null; continue; }
                        if (t % 60 < Time.deltaTime) Note("INFO    " + t.ToString("0") + " s, step " + jobStep + ", you at " + At(me) + ", " + alive.Count + " of them" + string.Join("", escorts.Where(e => e.B != null && !e.Down).Select(e => " | " + At(e.B.transform.position))));
                        if (drones.Count > 0 && DronesLeft > 0 && t % 3 < Time.deltaTime) { var d = drones.First(q => !q.Falling); DroneShot(Rig.Cam.transform.position, d.T.position); }
                        // At the wheel.
                        if (lakeRide && truck != null)
                        {
                            if (truckHp < 150) truckHp = 330; if (jobStep == 1) { Hud.Stick.ShotThumb = null; if (Mathf.Abs(truck.Speed) < 1.3f) { if (done.Add("across")) { Rig.Cam.enabled = true; yield return Pic("across-the-road"); Rig.Cam.enabled = false; } scorePress?.Invoke(); } yield return null; continue; }
                            var goal2 = RoadAt(RoadFar(truck.Pos) - 9).at; float off = Mathf.DeltaAngle(truck.Yaw, Quaternion.LookRotation(Flat(goal2 - truck.Pos)).eulerAngles.y); stood = Mathf.Abs(truck.Speed) < 0.2f ? stood + Time.deltaTime : 0; if (stood > 5) { Note("INFO  the truck stands at " + At(truck.Pos) + ", yaw " + truck.Yaw.ToString("0")); for (float b = 0; b < 1.6f; b += Time.deltaTime) { Push(new Vector2(-Mathf.Sign(off) * 0.6f, -1)); yield return null; } stood = 0; }
                            Push(new Vector2(Mathf.Clamp(off / 25, -0.7f, 0.7f), Mathf.Abs(off) > 50 ? 0.4f : 0.7f)); if (t > 6 && done.Add("road")) { Rig.Cam.enabled = true; yield return Pic("the-tanker"); Rig.Cam.enabled = false; } yield return null; continue;
                        }
                        if (k == JobPics && jobStep == 0) { var p = pics.Where(q => !q.Got).OrderBy(q => Flat(q.At - me).magnitude).FirstOrDefault(); if (p != null && Flat(p.At - me).magnitude < 27 && FightClear(You.Head, You.Head + (p.At - You.Head).normalized * Mathf.Max(0.5f, (p.At - You.Head).magnitude - p.Into - 0.4f))) { LetGo(); var v = p.At - You.Head; Face(p.At, -Mathf.Atan2(v.y, Flat(v).magnitude) * Mathf.Rad2Deg); yield return Play(0.3f); if (jobButtonUp && scoreArt == "camera") { yield return Pic("picture"); scorePress?.Invoke(); yield return Play(0.3f); continue; } } }
                        if (jobButtonUp && scorePress != null && scoreArt != "door" && scoreArt != "camera") { LetGo(); if (done.Add("press" + scoreArt)) yield return Pic("press"); scorePress?.Invoke(); yield return Play(0.6f); if (k == JobShip && done.Add("boom")) { Face(CT(92, 120), -4); yield return Pic("she-goes"); } continue; }
                        if (jobButtonUp && scorePress == null) { jobHeld = true; Hud.Stick.ShotThumb = null; held += Time.deltaTime; if (done.Add("hands" + scoreArt + jobStep)) { yield return Play(0.3f); yield return Pic("hands-on"); } if (held < 9) { yield return null; continue; } } else held = 0; jobHeld = false;
                        // Up and down the side of the ship.
                        if (k == JobShip) { bool aboard = me.y > 3; if (jobStep == 0 && !aboard) { if (Flat(me - CT(101.4f, 113)).magnitude < 1.4f) { yield return UpTheLadder(CT(100.5f, 113.5f)); if (You.transform.position.y < 3) { Note("INFO  the ladder didn't take, you at " + At(You.transform.position)); yield return Play(1); } else yield return Pic("aboard"); continue; } Steer(CT(101.4f, 113)); yield return null; continue; } if (jobStep == 0) { Toward(CT(95.9f, ShipBoxes[Mathf.Min(passSaid, 2)])); if (Flat(me - last).magnitude < 0.03f) stuck += Time.deltaTime; else stuck = 0; last = me; if (stuck > 4) { stuck = 0; Note("INFO  stuck on deck at " + At(me)); You.transform.position += Vector3.forward * 1.5f; } yield return null; continue; } if (jobStep == 1 && aboard) { Rooftops.On = null; Rooftops.Aloft = false; Put(CT(103, 104), 180); continue; } }
                        var goal = objective; if (k == JobPics && jobStep == 0) { var p = pics.Where(q => !q.Got).OrderBy(q => Flat(q.At - me).magnitude).FirstOrDefault(); if (p != null) goal = Flat(p.At); } else if (k == JobFuel) goal = jobStep == 1 ? fuelBlock.T.position + fuelBlock.T.right * 3 : truck.Pos + Quaternion.Euler(0, truck.Yaw, 0) * Vector3.left * 2.8f; else if (k == JobStroud && jobStep == 0 && strouds.Count > 0) goal = strouds[0].B.transform.position + Quaternion.Euler(0, 200, 0) * Vector3.forward * 2.5f; else if (k == JobStroud && jobStep < 3 || k == JobLast && (jobStep == 1 || jobStep == 2) || k == JobPumps && jobStep == 1 || k == JobGate && jobStep == 3) goal = me; else if (k == JobGate && jobStep == 0) goal = ourTank.R.Pos + ourTank.R.Root.right * 4.2f; else if (k == JobGate && jobStep == 1) goal = theirTank.R.Pos + theirTank.R.Root.right * (theirTank.V > 0.1f ? 14 : 3.4f);
                        if (k == JobGate && theirTank != null && jobStep == 1 && Flat(me - theirTank.R.Pos).magnitude < 34 && done.Add("theirs")) { Face(theirTank.R.Pos, 0); yield return Pic("their-tank"); } if (k == JobGate && jobStep == 3 && done.Add("tankgone")) { Face(theirTank.R.Pos, 0); yield return Pic("it-burns"); } if (k == JobStroud && jobStep == 0 && t > 9 && done.Add("stroud")) { Face(strouds[0].B.transform.position, 0); yield return Pic("walking-with-corvus"); } if (k == JobLast && jobStep == 2 && done.Add("kite")) { Face(kite.position, -3); yield return Pic("two-at-a-time"); } if (k == JobMole && jobStep == 1 && me.x - CT(0, 0).x < 74 && done.Add("light")) { Face(hale.B.transform.position, 0); yield return Pic("under-the-light"); } if (k == JobPumps && jobStep == 1 && passClock > 0.1f && done.Add("osman")) { Face(escorts[0].B.transform.position, 0); yield return Pic("osman"); }
                        You.Run = true; if (Flat(goal - me).magnitude > 1.1f) Steer(goal); else Hud.Stick.ShotThumb = null; bool meant = Flat(goal - me).magnitude <= 2.4f; stuck = !meant && Flat(me - last).magnitude < 0.03f ? stuck + Time.deltaTime : 0; last = me; if (stuck > 5) { stuck = 0; moved++; Note("INFO  " + j.Name + ": stuck at " + At(me) + ", step " + jobStep + ", to " + At(goal)); var way = karsa.Dry.FindPath(HouseGrid.ToCell(me), HouseGrid.ToCell(goal)); if (way.Count > 4) You.Place(HouseGrid.ToWorld(way[4]), 0); else if (way.Count > 0) You.Place(CityStand(new Vector2(goal.x, goal.z), 4), 0); } yield return null;
                    }
                    Note("INFO  " + j.Name + ": step " + jobStep + ", waves " + waveJob + ", up high " + RidgeLeft + ", unnoticed " + !jobLoud + ", clock " + portClock.ToString("0") + ", moved by hand " + moved + (ourTank != null ? ", tank " + ourTank.Hp.ToString("0") + "%" : "") + (escorts.Count > 0 && escorts[0].B != null ? ", " + escorts[0].B.name + " " + escorts[0].Hp.ToString("0") + "%" : "")); LetGo(); Rig.Cam.enabled = true;
                    yield return Until(() => Hud.Dial != null, 8); yield return Play(0.5f); Check(j.Name + " is done and paid", TourDid(k) && Save.money > money && Save.tourDay == days + j.Days, "$" + (Save.money - money) + ", days " + (Save.tourDay - days)); if (Hud.Dial == null) { yield return BackToPost("gate"); Save.tourDone |= 1 << k; if (k >= JobGate) Save.portTried |= 1 << k - JobGate; continue; } if (k == JobStroud || k == JobMole) yield return Pic("paid"); Save.tourDone |= 1 << k; if (k == JobLast) Check("half of Karsa is gone", Save.cityFell && Save.karsaTaken != 0xFFF && Save.karsaTaken != 0, Convert.ToString(Save.karsaTaken, 2)); foreach (var h in Save.hands) { h.back = 0; h.lost = h.left = false; }
                    Tap("Back to Post Nine"); if (k == JobMole) { yield return Play(0.8f); yield return Still("3189-three-months"); Check("the port is ours", Save.portMonth && Save.portEnd == 1 && Save.haleEnd == 1, "won " + PortWon + ", Ms. Hale " + Save.haleEnd); Tap("Stay on"); } yield return Until(() => !contractBusy && AtBase, 60); yield return Play(0.5f); Check("back at the post", AtBase && !OnPort && !WarLight.Night);
                }
            }

            void Finish() { foreach (var e in errors) Note("ERROR " + e); Check("no errors", errors.Count == 0, errors.Count + ""); Note(bad == 0 ? "ALL PASS" : bad + " FAILED"); Application.logMessageReceived -= hook; Time.captureDeltaTime = 0; LetGo(); Rig.Cam.enabled = true; }
        }
    }
}
