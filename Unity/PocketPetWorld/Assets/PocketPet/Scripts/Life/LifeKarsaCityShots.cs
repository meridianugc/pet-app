using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "karsacity" (2700-2739): the whole of Karsa. How long it takes to come in, what every landmark looks like and
    /// costs, a walk right across it, the riverbed, up a ladder and shooting from the roof, one place taken back, home again.
    /// "eyeskarsacity" is the same through your eyes. Report: karsacity-report.txt.
    public partial class Life
    {
        IEnumerator KarsaCityShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "karsacity-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); };
            Application.logMessageReceived += hook; Time.captureDeltaTime = 1 / 15f;
            float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit); bool eyes = OnlyShots.StartsWith("eyes"); string pre = eyes ? "e" : "";
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            IEnumerator Still(string name) { yield return null; Time.timeScale = 0; yield return snap(pre + name, 0.3f); Time.timeScale = 1; }
            void Push(Vector2 way) => Hud.Stick.ShotThumb = Hud.Stick.ShotThumb == null ? thumb : thumb + way * (85 * unit);
            void LetGo() { Hud.Stick.ShotThumb = null; You.Run = false; firing = false; }
            void Look(float yaw, float pitch) { Rig.Yaw = yaw; Rig.ShoulderPitch = pitch; Rig.Snap(); }
            Vector3 C(float x, float z) => K(x - WarCity.StreetX, z);
            string At(Vector3 p) => (p.x - C(0, 0).x).ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + (p.z - C(0, 0).z).ToString("0.0");
            void Bring() { foreach (var a in squad) if (a.Body != null) a.Body.transform.position = CityStand(new Vector2(You.transform.position.x, You.transform.position.z) - new Vector2(Mathf.Sin(You.transform.eulerAngles.y * Mathf.Deg2Rad), Mathf.Cos(You.transform.eulerAngles.y * Mathf.Deg2Rad)) * (3 + squad.IndexOf(a)), 6); }
            IEnumerator Stand(float x, float z, float yaw, float pitch = 0) { LetGo(); You.ResetAll(); var at = CityStand(new Vector2(C(x, z).x, C(x, z).z), 6); if ((at - C(x, z)).magnitude > 2) Note("INFO  stood at " + At(at) + " instead of " + x + ", " + z); You.Place(at, yaw); Rig.FollowTarget = You.transform; yield return Play(0.2f); Bring(); Look(yaw, pitch); yield return Play(0.3f); }

            Hud.CloseModal(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); Save.day = 10; Save.minute = 14 * 60; Save.money = 900000; Save.wanted = 0; Save.karsaTaken = 0; if (CameraRig.FirstPerson != eyes) SwitchView();
            You.Place(new Vector3(-26, 0, -60.2f), 90); yield return Play(1); var was = You.transform.position; var gridWas = You.Grid;
            long before = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong(), chip = UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver(); float asked = Time.realtimeSinceStartup;
            GoToKarsa(); for (float t = 0; t < 60 && (contractBusy || !OnContract); t += Time.deltaTime) yield return null;
            Check("landed in the city", OnContract && karsa != null && karsa.Varos != null && squad.Count == 4); if (!OnContract || karsa?.Varos == null) { Finish(); yield break; }
            var city = karsa.Varos; Note("INFO  came in within " + (Time.realtimeSinceStartup - asked).ToString("0.0") + " s, longest step " + city.Longest.ToString("0") + " ms (" + city.LongestIn + "), " + city.Houses + " houses, " + city.Solids.Count + " walls, " + city.Ladders.Count + " ladders, " + (karsa.War.Pieces + city.Grounds.Sum(g => g.Pieces)) + " pieces, " + (karsa.War.Drawn + city.Grounds.Sum(g => g.Drawn)) + " triangles in all");
            Note("INFO  memory " + (UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() - before) / 1048576 + " MB more than at home, graphics " + (UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() - chip) / 1048576 + " MB more");
            Check("everything of it is there", city.Grounds.Count == 4 && city.Grounds.All(g => g.Pieces > 0) && city.Houses > 400 && city.Places.Count >= 12, city.Grounds.Count + " parts, " + city.Places.Count + " places");
            karsaTalkAt = Time.time + 9999; missionStage = 99;

            using (var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"))
            using (var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"))
            {
                long mostD = 0, mostT = 0; void Cost(string n) { mostD = Math.Max(mostD, draws.LastValue); mostT = Math.Max(mostT, tris.LastValue); Note("INFO  " + n + ": " + draws.LastValue + " draw calls, " + tris.LastValue + " triangles"); }
                foreach (var (n, x, z, yaw, pitch) in new[]
                {
                    ("2700-first-street", 180f, 20f, 0f, 0f), ("2701-square", 180f, 150f, 0f, -12f), ("2702-square-west", 198f, 176f, -80f, -4f), ("2703-hospital", 98f, 174f, 38f, -8f), ("2704-school", 28f, 174f, 40f, -4f),
                    ("2705-bridge", 180f, 262f, -70f, 6f), ("2706-riverbed", 150f, 253f, 80f, -3f), ("2707-market", 74f, 335f, 90f, -2f), ("2708-mast", 24f, 316f, 45f, -20f), ("2709-fort", 184f, 314f, 40f, -8f),
                    ("2710-bus-yard", 262f, 282f, 50f, 0f), ("2711-water-tower", 332f, 198f, -28f, -18f), ("2712-hotel", 262f, 98f, -45f, -22f), ("2713-power", 286f, 99f, 135f, -8f), ("2714-embassy", 262f, 14f, 55f, -4f),
                    ("2715-cinema", 97f, 58f, 45f, -6f), ("2716-football", 28f, 60f, 80f, 0f), ("2717-lane", 236f, 60f, 0f, 0f), ("2718-long-street", 262f, 350f, 180f, 0f), ("2719-city-edge", 10f, 172f, -90f, -4f),
                }) { yield return Stand(x, z, yaw, pitch); yield return Play(0.4f); yield return Still(n); Cost(n); }

                // Up the hotel, and what the whole city costs from its roof.
                var hotel = city.Ladders.OrderByDescending(l => l.top).First(); yield return Climb(hotel, "the hotel");
                if (Rooftops.On != null)
                {
                    foreach (var (n, yaw) in new[] { ("2720-roof-north", 0f), ("2721-roof-west", -90f), ("2722-roof-south", 180f), ("2723-roof-east", 90f) }) { Look(yaw, 14); yield return Play(0.4f); yield return Still(n); Cost(n); }
                }
                Check("never more to draw than a phone can take", mostT < 3000000 && mostD < 5000, mostD + " draw calls, " + mostT + " triangles");
            }

            // Down again, then a house: up, shoot somebody in the street from the roof.
            if (Rooftops.On != null)
            {
                Check("there's a way down where you came up", ladderNear != null && !ladderUp); if (ladderNear != null) { GetOn(ladderNear, false); for (float t = 0; t < 40 && OnLadder; t += Time.deltaTime) yield return null; }
                Check("and it brings you to the ground", !OnLadder && You.transform.position.y < 0.2f, At(You.transform.position));
            }
            {
                var house = city.Ladders.Where(l => l.top > 6 && l.top < 11).OrderBy(l => (l.at - C(262, 150)).sqrMagnitude).First(); yield return Climb(house, "a house");
                if (Rooftops.On != null)
                {
                    float y = You.transform.position.y; var into = Quaternion.Euler(0, house.yaw, 0) * Vector3.forward; gunOut = true; yield return Play(0.5f); Check("you can take your gun out up there", gunOut);
                    Look(house.yaw, 6); Hud.Stick.ShotThumb = null; yield return null; Push(Vector2.up); for (float t = 0; t < 3; t += Time.deltaTime) { Push(Vector2.up); yield return null; } LetGo();
                    Check("you walk about on the roof and stay on it", Rooftops.On != null && Mathf.Abs(You.transform.position.y - y) < 1.5f, "from " + y.ToString("0.0") + " to " + At(You.transform.position) + ", " + Flat(You.transform.position - house.at).magnitude.ToString("0.0") + " m from the ladder"); { var me = You.transform.position; string ahead = ""; for (float d = -0.4f; d < 2; d += 0.2f) ahead += " " + RoofMap.At(me + into * d).ToString("0.0"); string near = ""; foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.enabled && !r.transform.IsChildOf(karsa.transform) && !r.transform.IsChildOf(You.transform) && Flat(r.bounds.center - me).magnitude < 1.5f && r.bounds.size.magnitude < 6 && Mathf.Abs(r.bounds.center.y - me.y - 1) < 3) near += " " + r.name + "/" + (r.transform.parent != null ? r.transform.parent.name : "-"); Note("INFO  on the roof at " + (Rooftops.On != null ? Rooftops.On.Y.ToString("0.00") : "-") + ", ahead" + ahead + ", stick " + Hud.Stick.Value + ", pace " + You.Pace.ToString("0.0") + " cap " + You.Cap.ToString("0.0") + " cover " + inCover + " car " + FightMap.InCar(me + into * 0.3f, 0.2f) + ", beside you:" + near); }
                    Check("you get somewhere on it", Flat(You.transform.position - house.at).magnitude > 3); yield return Still("2724-on-a-roof");
                    int hit = 0, tried = 0; var marks = Enumerable.Range(0, 200).Select(i => CityStand(new Vector2(You.transform.position.x, You.transform.position.z) + new Vector2(into.x, into.z) * (10 + i % 10 * 3) + new Vector2(into.z, -into.x) * ((i / 10 - 10) * 2.5f), 1)).Where(p => karsa.Grid.Stand(p, 0.4f) && (p - You.transform.position).magnitude > 12 && Clear(You.transform.position, p)).ToList();
                    Note("INFO  " + marks.Count + " spots on the ground in sight from up there");
                    foreach (var p in marks.OrderBy(q => Mathf.Abs((q - You.transform.position).magnitude - 24)).Take(3))
                    {
                        tried++; var f = Talon(p, true); f.Fight = false; f.Body.transform.rotation = Quaternion.LookRotation(Flat(You.transform.position - p)); yield return Play(0.3f);
                        for (float t = 0; t < 14 && f.Active; t += Time.deltaTime) { Aim(BodyParts.Of(f.Body).Chest); firing = (int)(t * 2.5f) % 3 != 0; if (tried == 1 && t > 0.8f && t - Time.deltaTime <= 0.8f) yield return Still("2725-shooting-down"); yield return null; }
                        firing = false; if (!f.Active) hit++;
                    }
                    Check("you hit people in the street from the roof", hit > 0 && hit == tried, hit + " of " + tried);
                }
                if (Aloft) { DropLadder(); Rooftops.On = null; }
            }

            // Down the bank, along the riverbed and out again, on foot.
            ClearFoes(); Rig.Cam.enabled = false;
            yield return Walk(180, 160, 180, 230, 40, "over the square and up to the bridge"); yield return Walk(180, 230, 98, 335, 90, "over the bridge to the market"); yield return Walk(262, 200, 40, 60, 160, "from one end of the city to the football field");
            {
                yield return Stand(150, 253, 90); float low = SandFeet.Ground(You.transform.position); Check("you stand down in the riverbed", low < -0.8f, low.ToString("0.0") + " m"); Hud.Stick.ShotThumb = null; float x0 = You.transform.position.x;
                for (float t = 0; t < 6; t += Time.deltaTime) { Rig.Yaw = 82; Push(Vector2.up); yield return null; } LetGo(); Check("and walk along it", You.transform.position.x - x0 > 8 && SandFeet.Ground(You.transform.position) < -0.5f, At(You.transform.position)); Rig.Cam.enabled = true; yield return Still("2726-under-the-bridge");
            }

            // One of the twelve taken back.
            Rig.Cam.enabled = true; yield return Stand(180, 150, 0); OpenCity(System.Array.FindIndex(Missions, m => m.group == "contract")); int field = System.Array.FindIndex(CityPlaces, p => p.name == "Football field"); yield return Play(1.5f); yield return Still("2727-the-city-is-open");
            Check("the city is open", missionStage == CityStage && CityLeft == 12 && cityAt >= 0, cityAt >= 0 ? CityPlaces[cityAt].name : "nowhere"); if (eyes) { yield return Still("2728-marks"); }
            {
                var r = CityPlace(field).R; float money = Save.money; yield return Stand(28, 60, 80); float begin = Time.time; int most = 0; bool pic = false; float slow = 0;
                for (float t = 0; t < 200 && CityHeld(field); t += Time.deltaTime)
                {
                    if (Save.hp < 45) Save.hp = 100; var me = You.transform.position; var alive = foes.Where(f => f.Team == 2 && f.Active).ToList(); most = Mathf.Max(most, alive.Count);
                    var target = alive.Where(f => (f.Pos - me).magnitude < 50 && Clear(me, f.Pos)).OrderBy(f => (f.Pos - me).sqrMagnitude).FirstOrDefault();
                    if (target != null) { Hud.Stick.ShotThumb = null; Aim(BodyParts.Of(target.Body).Chest); firing = (int)(t * 2.5f) % 3 != 0; if (!pic && t > 2) { pic = true; Rig.Cam.enabled = true; yield return Still("2729-taking-the-field"); } }
                    else { firing = false; var next = alive.OrderBy(f => (f.Pos - me).sqrMagnitude).FirstOrDefault(); if (next != null) Steer(next.Pos); else Hud.Stick.ShotThumb = null; }
                    slow = Mathf.Max(slow, Time.unscaledDeltaTime); yield return null;
                }
                LetGo(); Rig.Cam.enabled = true; Check("a place can be taken back", !CityHeld(field) && CityLeft == 11, most + " of them, " + (Time.time - begin).ToString("0") + " s"); Check("and it pays", Save.money >= money + HeldPay, "$" + (Save.money - money)); yield return Play(0.5f); yield return Still("2730-taken");
                Check("your squad kept up", squad.All(a => a.Down || a.Body == null || Flat(a.Body.transform.position - You.transform.position).magnitude < 40), string.Join(", ", squad.Select(a => a.Body == null ? "gone" : Flat(a.Body.transform.position - You.transform.position).magnitude.ToString("0"))));
            }
            ClearFoes(); for (int k = 0; k < 6; k++) { CityPatrol(You.transform.position); if (foes.Count > 0) break; } Check("a patrol comes from somewhere", foes.Count(f => f.Team == 2 && f.Active) >= 2, string.Join(", ", foes.Select(f => (f.Pos - You.transform.position).magnitude.ToString("0") + " m"))); yield return Play(6); ClearFoes();
            LetGo(); LeaveKarsa(); for (float t = 0; t < 20 && (contractBusy || OnContract); t += Time.deltaTime) yield return null; yield return Play(1.5f);
            Check("home again where you left from", !OnContract && (You.transform.position - was).magnitude < 1.5f && You.Grid == gridWas, (You.transform.position - was).ToString()); Check("the city is gone", karsa == null && WarCity.Here == null && !WarLight.On && cityLadders.Count == 0 && FightMap.Exact == null);
            yield return Resources.UnloadUnusedAssets(); Note("INFO  back home: " + (UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() - before) / 1048576 + " MB more than before the trip"); yield return Still("2731-home"); Finish();

            void Aim(Vector3 at) { var aim = at - Rig.Cam.transform.position; Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, Quaternion.LookRotation(aim).eulerAngles.y, 0.4f); Rig.ShoulderPitch = Mathf.Lerp(Rig.ShoulderPitch, -Mathf.Asin(aim.normalized.y) * Mathf.Rad2Deg, 0.4f); }
            // Along the way there is, the stick pushed forward and the view turned to where it goes next.
            bool Steer(Vector3 to)
            {
                var me = You.transform.position; if (Time.time > cityWayAt || cityWay.Count == 0) { cityWayAt = Time.time + 1; cityWay = karsa.Grid.FindPath(HouseGrid.ToCell(me), HouseGrid.ToCell(to)).Select(HouseGrid.ToWorld).ToList(); }
                bool Free(Vector3 at) { for (int k = 1; k <= 12; k++) if (!karsa.Grid.Stand(Vector3.Lerp(me, at, k / 12f), 0.25f)) return false; return true; }
                while (cityWay.Count > 1 && Flat(cityWay[0] - me).magnitude < (Free(cityWay[1]) ? 0.8f : 0.15f)) cityWay.RemoveAt(0); if (cityWay.Count == 0) { Hud.Stick.ShotThumb = null; return false; }
                var d = Flat(cityWay[cityWay.Count > 1 && Free(cityWay[1]) ? 1 : 0] - me); if (d.sqrMagnitude > 0.01f) Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, Quaternion.LookRotation(d).eulerAngles.y, 0.35f); Rig.ShoulderPitch = 2; You.Run = true; Push(Vector2.up); return true;
            }
            IEnumerator Walk(float x0, float z0, float x1, float z1, float most, string what)
            {
                yield return Stand(x0, z0, 0); var goal = CityStand(new Vector2(C(x1, z1).x, C(x1, z1).z), 6); cityWay.Clear(); float t = 0, far = 0, still = 0; int stuck = 0; var last = You.transform.position; bool any = true;
                for (; t < most && Flat(You.transform.position - goal).magnitude > 2.5f && any; t += Time.deltaTime) { any = Steer(goal); yield return null; float d = Flat(You.transform.position - last).magnitude; far += d; last = You.transform.position; still = d < 0.02f ? still + Time.deltaTime : 0; if (still > 3) { stuck++; still = 0; Note("INFO  caught at " + At(last) + ", helped on"); if (cityWay.Count > 1) { You.transform.position = last = cityWay[1]; } cityWay.Clear(); } }
                LetGo(); Check("you can walk " + what, Flat(You.transform.position - goal).magnitude <= 3 && stuck < 3, "helped " + stuck + " times, " + far.ToString("0") + " m in " + t.ToString("0") + " s, " + (any ? "" : "no way there, ") + "ended at " + At(You.transform.position)); Note("INFO  squad then at " + string.Join(", ", squad.Select(a => Flat(a.Body.transform.position - You.transform.position).magnitude.ToString("0"))) + " m");
            }
            IEnumerator Climb((Rect foot, Vector3 at, float yaw, float top) l, string what)
            {
                var back = Quaternion.Euler(0, l.yaw, 0) * Vector3.back; LetGo(); You.ResetAll(); gunOut = true; You.Place(l.at + back * 0.9f, l.yaw); Rig.FollowTarget = You.transform; Look(l.yaw, 0); yield return Play(1.6f); bool button = ladderNear != null && ladderImg != null && ladderImg.gameObject.activeSelf; Check("a button at the ladder up " + what, button, "ladder " + (ladderNear != null) + " at " + At(l.at) + " top " + l.top.ToString("0.0"));
                if (what == "a house") yield return Still("2723b-ladder"); Hud.Stick.ShotThumb = null; yield return null; for (float t = 0; t < 3 && !OnLadder; t += Time.deltaTime) { Rig.Yaw = l.yaw; Push(Vector2.up); yield return null; }
                Check("walking into it gets you on", OnLadder); LetGo(); if (!OnLadder && ladderNear != null) GetOn(ladderNear, true); for (float t = 0; t < l.top + 12 && OnLadder; t += Time.deltaTime) yield return null; yield return Play(0.6f);
                Check("you come up on the roof of " + what, Rooftops.On != null && Mathf.Abs(You.transform.position.y - l.top) < 1.8f, At(You.transform.position)); if (Rooftops.On == null && OnLadder) DropLadder();
            }
            void Finish() { foreach (var e in errors) Note("ERROR " + e); Check("no errors", errors.Count == 0, errors.Count + ""); Note(bad == 0 ? "ALL PASS" : bad + " FAILED"); Application.logMessageReceived -= hook; Time.captureDeltaTime = 0; LetGo(); Rig.Cam.enabled = true; }
        }
        List<Vector3> cityWay = new List<Vector3>(); float cityWayAt;
    }
}
