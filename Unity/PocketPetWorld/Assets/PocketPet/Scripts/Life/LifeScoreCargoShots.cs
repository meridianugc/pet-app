using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "cargojob" (1830-1869): Dolores on the apron, her hold, casing it, the model, and the job on the ramp, over the dunes and
    /// in a yellow vest.
    public partial class Life
    {
        IEnumerator DoloresShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "cargojob-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "ok    " : "WRONG ") + what + (more != "" ? ": " + more : "")); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) { bad++; Note("ERROR " + msg + "\n" + trace); } }; Application.logMessageReceived += hook;
            IEnumerator Fast(float secs) { Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < secs * 30; i++) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
            IEnumerator Until(Func<bool> done, float secs) { Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < secs * 30 && !done(); i++) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
            IEnumerator Still(string name) { yield return null; Time.timeScale = 0; yield return snap(name, 0.3f); Time.timeScale = 1; }
            void Cam(Vector3 eye, Vector3 look, float fov = 60) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = look; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.06f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); }
            Workplace w = null; Vector3 B(float x, float y, float z) => w.P0(x, y, z); void At(Vector3 p, float yaw = 0) { You.ResetAll(); You.Place(p, yaw); } var a = Town.FreighterAt; Vector3 A(float x, float y, float z) => a + new Vector3(x, y, z); var foot = Town.FreighterFoot;

            SetSpeed(1); Save.wanted = 0; Save.day = 40; Save.minute = 21 * 60; Save.money = 900000; Save.gunRoom = true; Save.career = null; Save.scores.Clear(); Rig.Bounds = Town.CamBounds; if (InCar) { MyCar.Stop(); ExitCar(); }
            for (int i = 0; i < 6; i++) { var done = Score(i); done.told = 20; done.times = 1; done.doneDay = 30; } var s = Score(6); Check("it's the next one you'd hear about", NextTip() == 6, NextTip().ToString());
            s.told = 40; s.photos = 31; sc = 6; Hideout(true); s.approach = 0; yield return Fast(0.5f); OpenTable(); yield return Fast(0.8f); yield return Still("1830-plan"); PickWay(1); yield return Fast(0.3f); yield return Still("1831-plan-air"); Cam(OnTable(7, 9, -7), OnTable(9, 0, 8.6f), 46); tableOpen = false; tableUi.gameObject.SetActive(false); yield return Still("1832-model"); tableOpen = true; tableUi.gameObject.SetActive(true); PlanDone(); Hideout(false); s.photos = 0; s.planned = false; yield return Fast(0.4f);

            // Her corner of the airport, by day and at night.
            Save.minute = 17 * 60 + 20; At(new Vector3(546, 0, 1040)); yield return Until(() => cargoPlane != null && cargoSteps == null, 30); Check("Dolores is in", cargoPlane != null && cargoPlane.gameObject.activeSelf); if (cargoPlane == null) yield break;
            {
                // Straight on from the gate, or a few steps to either side of whatever stands there.
                bool any = false; Vector3 stuck = Vector3.zero;
                foreach (float x in new[] { 546.2f, 543.4f, 549.2f, 540.8f })
                {
                    bool all = true;
                    foreach (var (p, q) in new[] { (new Vector3(546.2f, 0, 1044), new Vector3(546.2f, 0, 1072)), (new Vector3(546.2f, 0, 1072), new Vector3(x, 0, 1080)), (new Vector3(x, 0, 1080), new Vector3(x, 0, 1108)), (new Vector3(x, 0, 1108), new Vector3(530, 0, 1117)), (new Vector3(530, 0, 1117), foot) })
                        for (int i = 0; i <= 40 && all; i++) { var at = Vector3.Lerp(p, q, i / 40f); if (!Town.Walkable(at)) { all = false; stuck = at; } }
                    any |= all;
                }
                // Or any other way round.
                float close = 0; if (!any)
                {
                    var from = new Vector2Int(1093, 2088); var seen = new HashSet<Vector2Int> { from }; var todo = new Queue<Vector2Int>(); todo.Enqueue(from); close = 1e9f;
                    while (todo.Count > 0 && !any)
                    {
                        var c = todo.Dequeue(); var p = new Vector3(c.x * 0.5f, 0, c.y * 0.5f); float d = Flat(p - foot).magnitude; if (d < close) { close = d; stuck = p; } if (d < 0.8f) { any = true; break; }
                        foreach (var step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) { var n = c + step; if (Mathf.Abs(n.x - from.x) < 140 && Mathf.Abs(n.y - from.y) < 220 && Town.Walkable(new Vector3(n.x * 0.5f, 0, n.y * 0.5f)) && seen.Add(n)) todo.Enqueue(n); }
                    }
                }
                Check("you can walk from the yard to her ramp", any, stuck + ", " + close.ToString("0.0") + " m short");
            }
            Cam(A(26, 1.7f, -17), A(-1, 4, 0), 62); yield return Still("1833-dolores-rear"); Cam(A(-24, 2.2f, 17), A(0, 4, 0), 62); yield return Still("1834-dolores-front"); Cam(A(-19.5f, 1.8f, -7.5f), A(-10, 3.2f, -1), 60); yield return Still("1835-nose"); Cam(A(16.5f, 1.7f, 1.0f), A(4, 2.4f, 0), 58); yield return Still("1836-ramp"); Cam(new Vector3(546.4f, 1.7f, 1043), new Vector3(545.6f, 1.6f, 1064), 66); yield return Still("1837-fence-gap"); Cam(A(-4, 26, -34), A(0, 2, 0), 58); yield return Still("1838-from-above");
            Save.minute = 21 * 60; yield return Fast(0.5f); Cam(A(27, 1.7f, 12), A(0, 3.6f, 0), 62); yield return Still("1839-night");
            { At(A(24, 0, -14)); var at = CargoShot(0).at; Cam(You.transform.position + Vector3.up * 1.6f, at); yield return null; int seen = ShotInView(6); Check("can photograph Dolores", seen == 0, "sees " + seen); snapBusy = 0; yield return SnapShot(6, 0); yield return Fast(2.5f); }

            At(foot + new Vector3(8, 0, 0), 270); yield return Until(() => holdRoom != null && !holdRoom.Unfinished, 30); Check("the hold is ready before you reach the ramp", holdRoom != null && !holdRoom.Unfinished); Rig.Mode = CameraRig.View.Overview; At(foot + new Vector3(3, 0, 0), 270); yield return Fast(0.3f); At(foot + new Vector3(0.6f, 0, 0), 270); yield return Fast(0.6f); w = HoldIn; Check("up the ramp, no tapping", w != null); if (w == null) { EnterHold(); yield return Fast(0.5f); w = HoldIn; }
            Cam(B(4, 1.7f, 2), B(4, 1.3f, 14), 72); yield return Still("1840-hold"); Cam(B(5.6f, 1.7f, 25), B(3.6f, 1.2f, 12), 72); yield return Still("1841-hold-back"); Cam(B(2.7f, 1.65f, 6.6f), B(1.7f, 1.4f, 5.3f), 56); yield return Still("1842-lever"); Cam(B(5.5f, 1.6f, 5.6f), B(6.4f, 1.48f, 5.6f), 44); yield return Still("1843-manifest"); Cam(B(5.6f, 1.7f, 10.4f), B(3.9f, 0.9f, 8.4f), 62); yield return Still("1844-roses"); Cam(B(2.4f, 1.7f, 18.4f), B(4.4f, 0.8f, 16.4f), 62); yield return Still("1845-black-pallet"); Cam(B(4, 1.7f, 21.8f), B(4, 1.3f, 28), 74); yield return Still("1846-seats"); Cam(B(4, 1.65f, 6.5f), B(4, 1.0f, -6), 66); yield return Still("1847-out-the-back"); Cam(B(3.2f, 1.6f, 7.8f), w.People["loadmaster"].transform.position + Vector3.up * 1.3f, 50); yield return Still("1848-gus");
            foreach (int n in new[] { 1, 2, 3, 4 }) { var (at, _) = CargoShot(n); At(n == 1 ? B(5.4f, 0, 5.6f) : n == 2 ? B(4.4f, 0, 4.6f) : n == 3 ? B(2.6f, 0, 6.4f) : B(2.5f, 0, 14.4f)); yield return null; Cam(You.transform.position + Vector3.up * 1.6f, at); yield return null; int seen = ShotInView(6); Check("can photograph " + BigScores[6].Shots[n], seen == n, "sees " + seen); snapBusy = 0; yield return SnapShot(6, n); yield return Fast(2.5f); }
            LeaveHold(); yield return Fast(0.5f); Check("down on the apron", HoldIn == null && Town.Walkable(You.transform.position) && Flat(You.transform.position - foot).magnitude < 4);

            foreach (int way in new[] { 0, 2, 1 })
            {
                string n = way == 0 ? "ramp" : way == 1 ? "air" : "vest"; Save.wanted = 0; ClearCruisers(); ClearFoes(); Save.day += 9; Save.minute = way == 1 ? 23 * 60 + 10 : 20 * 60; Save.money = 500000; s.photos = 31; s.approach = way; s.driver = 0; s.partner = ScoreHand.Of(PartnerFor(way))[0]; s.planned = s.gear = true; s.bag = 0; sc = 6; Rig.Mode = CameraRig.View.Overview;
                At(new Vector3(548, 0, 1036)); yield return Until(() => crewDriver != null && cargoPlane != null && cargoSteps == null, 30); Check(n + ": they're in the yard", crewDriver != null && cargoPlane != null); if (crewDriver == null) continue; var wait = Plan.Wait(); Cam(wait + new Vector3(6.5f, 1.8f, 5), wait + new Vector3(0, 0.8f, -0.5f)); yield return Still("185" + way + "a-" + n + "-crew"); StartJob(); Check(n + ": on", ScoreOn);
                At(foot + new Vector3(9, 0, 0), 270); yield return Until(() => holdRoom != null && !holdRoom.Unfinished && cargoPlane != null && cargoSteps == null, 40); if (holdRoom == null) { Check(n + ": a hold to go into", false); EndJobQuietly(); continue; } At(foot + new Vector3(3, 0, 0), 270); yield return Fast(0.3f); if (HoldIn == null) EnterHold(); yield return Fast(1.2f); w = HoldIn; Check(n + ": inside", w != null && ScoreOn && job == JobPhase.Inside, job.ToString()); if (w == null) continue; int strong = w.StrongIs; float z = Workplace.HoldPallets[strong];
                if (way != 1)
                {
                    if (way == 0) { Check("ramp: the mask button's there", jobButtonUp && scoreArt == "detective", scoreArt); scorePress?.Invoke(); yield return Fast(0.8f); Check("ramp: everybody knows", jobAlarm); Cam(B(5.4f, 1.7f, 2.6f), B(3.4f, 1.2f, 9), 70); yield return Still("1850b-hands-up"); }
                    else
                    {
                        At(B(3.8f, 0, 5), 300); yield return Fast(0.8f); Check("vest: Gus will talk", jobButtonUp && scoreArt == "speech-balloon", scoreArt); scorePress?.Invoke();
                        for (int q = 0; q < 3; q++) { yield return Until(() => Hud.Dial != null, 6); yield return Fast(0.4f); if (q == 0) yield return Still("1852b-gus-asks"); Hud.Dial?.Close(); Hud.CloseModal(); Answer(q, true); }
                        yield return Fast(0.6f); Check("vest: he signs", cargoTalk > 40, cargoTalk.ToString("0") + " s");
                    }
                    At(B(2.5f, 0, z), 90); yield return null; jobHeld = true; yield return Until(() => cargoCut, 4); jobHeld = false; Check(n + ": the wrap comes off", cargoCut); Cam(B(2.35f, 1.7f, z - 1.6f), B(4, 0.8f, z), 62); yield return Still("185" + way + "c-" + n + "-money"); int took = 0;
                    foreach (var l in w.Loots) { if (l.Gone || bankMay <= 0 || way == 2 && cargoTalk < 5 || way == 0 && scoreClock < 25) continue; At(l.From, Quaternion.LookRotation(Flat(l.At - l.From) + Vector3.forward * 1e-4f).eulerAngles.y); yield return null; jobHeld = true; yield return Until(() => l.Gone, 3); jobHeld = false; if (l.Gone) took++; yield return null; }
                    Check(n + ": the money", took >= 5, took + ", $" + jobBag.ToString("N0") + (jobAlarm ? ", " + scoreClock.ToString("0") + " s left" : ", nobody noticed")); LeaveHold(); yield return Fast(1); Check(n + ": out", job == JobPhase.Out, job + ", wanted " + Save.wanted + ", police " + cruisers.Count); At(wait + new Vector3(2.4f, 0, 0)); yield return Fast(0.3f);
                }
                else
                {
                    At(B(5.4f, 0, 23.6f), 0); yield return Until(() => { var g = holdGuard?.Body; return jobButtonUp && (g == null || Vector3.Angle(g.transform.forward, Flat(You.transform.position - g.transform.position)) > 70); }, 30); Check("air: the crate", jobButtonUp && scoreArt == "package", scoreArt); scorePress?.Invoke(); Check("air: the film starts", cargoPhase == CargoStage.Film);
                    yield return Fast(2.2f); yield return Still("1860-ramp-up"); yield return Fast(6); yield return Still("1861-roll"); yield return Fast(2.6f); yield return Still("1862-lift-off"); yield return Until(() => cargoPhase == CargoStage.Aloft, 10); yield return Fast(0.4f); w = HoldIn; Check("air: up", cargoPhase == CargoStage.Aloft && w != null); if (w == null) continue;
                    Cam(B(5.6f, 1.7f, 25), B(3.6f, 1.2f, 12), 72); yield return Still("1863-aloft"); Cam(B(3.6f, 1.6f, 24.6f), w.People["loadmaster"].transform.position + Vector3.up * 0.7f, 56); yield return Still("1863b-gus-asleep");
                    // The guard, from behind.
                    yield return Until(() => { var g = holdGuard?.Body; if (g == null) return true; At(g.transform.position - g.transform.forward * 1.05f, g.transform.eulerAngles.y); jobHeld = true; return jobTied || cargoRough; }, 14); jobHeld = false; Check("air: the guard's buckled in", jobTied && !cargoRough);
                    for (int i = 0; i <= strong; i++) { At(w.Latches[i].position + new Vector3(-0.5f, 0, 0.1f), 90); yield return null; jobHeld = true; yield return Until(() => cargoFree[i], 3); jobHeld = false; yield return null; } Check("air: the latches", cargoFree[strong]); At(B(2.55f, 0, 5.9f), 250); if (cargoZone > 4) cargoZone = 4; yield return Until(() => cargoZone < -1, 8); jobHeld = true; yield return Until(() => cargoOpen, 4); jobHeld = false; Check("air: the ramp's going down", cargoOpen);
                    yield return Fast(1.8f); Cam(B(4.6f, 1.7f, 10.6f), B(4, 0.4f, -3), 70); yield return Still("1864-ramp-opens"); At(B(2.4f, 0, 14), 180); yield return Until(() => cargoRoll[0] < 0 || w.Pallets[0].localPosition.z < 2.2f, 14); Cam(B(2.6f, 1.75f, 11.2f), B(4.4f, 0.2f, -2), 72); yield return Still("1865-they-roll"); yield return Until(() => cargoOut, 60); Check("air: the money's gone out", cargoOut, "strong " + strong + ", rolling " + string.Join(" ", cargoRoll) + ", free " + string.Join(" ", cargoFree) + ", at " + string.Join(" ", System.Linq.Enumerable.Select(w.Pallets, q => q.localPosition.z.ToString("0.0"))) + ", ramp " + cargoRamp.ToString("0.00")); Cam(B(4, 1.65f, 5.4f), B(4, -4, -14), 72); yield return Still("1866-the-edge");
                    At(B(4, 0, 4), 180); yield return Fast(0.4f); Check("air: jump", jobButtonUp && scoreArt == "parachute", scoreArt); scorePress?.Invoke(); yield return Fast(0.7f); Check("air: falling", InPlane && skyJump && chuteMan != null); yield return Still("1867-out"); yield return Fast(4); yield return Still("1867b-falling"); flyStick = () => { var to = Flat(cargoLand - chutePos); float off = Mathf.DeltaAngle(chuteYaw, Quaternion.LookRotation(to + Vector3.forward * 1e-3f).eulerAngles.y); return new Vector2(Mathf.Clamp(off / 40, -1, 1), to.magnitude < 40 ? -0.6f : 0); }; yield return Until(() => chuteOpen && chutePos.y < 70 || !skyJump, 40); yield return Still("1868-canopy"); yield return Until(() => !skyJump, 60); flyStick = null; Check("air: down", !skyJump && You.gameObject.activeSelf && cargoPhase == CargoStage.Down, "wanted " + Save.wanted + ", " + Flat(You.transform.position - cargoLand).magnitude.ToString("0") + " m from the box");
                    yield return Until(() => cargoWing == null, 30); Check("air: the strongbox is down", cargoWing == null && cargoBox != null); if (cargoBox == null) continue; var box = cargoBox.position; Cam(box + new Vector3(4.2f, 1.9f, -4.6f), box + Vector3.up * 0.7f, 60); yield return Still("1869-strongbox"); At(box + new Vector3(2.0f, 0, 0), 270); yield return null; jobHeld = true; yield return Until(() => cargoBoxCut && jobBag > 0, 6); yield return Still("1869b-open"); yield return Until(() => !BoxLeft, 16); jobHeld = false; yield return Fast(0.5f); Check("air: all of it", !BoxLeft && job == JobPhase.Out, "$" + jobBag.ToString("N0") + ", " + job);
                    wait = Plan.Wait(); Check("air: the car's on Dune Road", crewCar != null && Flat(crewCar.transform.position - wait).magnitude < 2 && Town.OnRoad(wait), wait.ToString()); At(wait + Quaternion.Euler(0, Plan.WaitYaw, 0) * new Vector3(2.4f, 0, 0)); yield return Fast(0.4f); var turn = Quaternion.Euler(0, Plan.WaitYaw, 0); Cam(wait + turn * new Vector3(6, 1.9f, -5), wait + Vector3.up * 0.8f, 60); yield return Still("1869c-dune-road");
                }
                var mine = MyCar; GetIn(); Check(n + ": in their car", InCar && crewRide, crewBot == null ? "no route" : crewBot.Line.Length.ToString("0") + " m"); yield return Fast(6); if (InCar) { var c = MyCar.transform; Cam(c.position - c.forward * 7 + Vector3.up * 2.6f, c.position + c.forward * 6 + Vector3.up, 62); yield return Still("185" + way + "h-" + n + "-drive"); }
                yield return Until(() => !ScoreOn, 460); Check(n + ": got away", !ScoreOn && s.bag > 0 && !InCar && MyCar == mine, "bag $" + s.bag.ToString("N0") + ", wanted " + Save.wanted + ", " + cargoPhase); if (ScoreOn) { if (InCar) { MyCar.Stop(); ExitCar(); } EndJobQuietly(); }
            }
            Save.wanted = 0; ClearCruisers(); flyStick = null; Application.logMessageReceived -= hook; Note(bad == 0 ? "ALL GOOD" : bad + " to look at");

            void Hideout(bool go) { if (go) { ShopIn = SecretRoom; You.ResetAll(); You.Grid = SecretRoom.Grid; You.Place(SecretRoom.PlanTable.Stand, 0); Rig.EnterRoom(50); } else { ShopIn = null; You.ResetAll(); You.Grid = null; At(new Vector3(546, 0, 1036)); Rig.Mode = CameraRig.View.Overview; } }
        }
    }
}
