using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "score" (1440-1479): Halcyon & Sons by day and night, casing it, the planning table, the gear, the job done
    /// loud, quiet and in disguise, both ways out, the split, and what the place costs a frame.
    public partial class Life
    {
        IEnumerator ScoreShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "score-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "ok    " : "WRONG ") + what + (more != "" ? ": " + more : "")); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) { bad++; Note("ERROR " + msg + "\n" + trace); } }; Application.logMessageReceived += hook;
            IEnumerator Fast(float secs) { Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < secs * 30; i++) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
            IEnumerator Until(Func<bool> done, float secs) { Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < secs * 30 && !done(); i++) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
            IEnumerator Still(string name) { yield return null; Time.timeScale = 0; yield return snap(name, 0.3f); Time.timeScale = 1; }
            void Cam(Vector3 eye, Vector3 look, float fov = 60) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = look; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.06f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); }
            Vector3 J(float x, float y, float z) => Town.Jewel(x, y, z);
            void At(Vector3 p, float yaw = 0) { You.ResetAll(); You.Place(p, yaw); }
            IEnumerator WalkTo(Vector3 p) { Vector3 from = You.transform.position; float d = Flat(p - from).magnitude; Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (float s = 0; s < d; s += 0.12f) { You.Place(Vector3.Lerp(from, p, s / d), Quaternion.LookRotation(Flat(p - from) + Vector3.forward * 1e-4f).eulerAngles.y); yield return null; } You.Place(p, You.transform.eulerAngles.y); Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }

            SetSpeed(1); Save.wanted = 0; Save.day = 30; Save.minute = 12 * 60; Save.money = 500000; Save.gunRoom = true; Save.scores.Clear(); Rig.Bounds = Town.CamBounds; if (InCar) { MyCar.Stop(); ExitCar(); }
            var s0 = Score(0); At(J(-14, 0, -9)); yield return Fast(1); long before = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong(); yield return Until(() => jewelStep >= 26, 10); Note("store stocked, memory +" + ((UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() - before) / 1048576f).ToString("0.0") + " MB");
            Check("cases, people and cameras", cases.Count == 14 && jewelFolk.Count == 6 && jewelCams.Count == 4, cases.Count + " cases, " + jewelFolk.Count + " people, " + jewelCams.Count + " cameras");

            // The place, by day.
            Cam(J(11, 1.7f, -13), J(11, 2.6f, 0)); yield return Still("1440-front"); Cam(J(29, 1.7f, -10), J(12, 3, 2)); yield return Still("1441-corner"); Cam(J(11, 1.65f, 0.9f), J(11, 1.2f, 8), 68); yield return Still("1442-inside"); Cam(J(4.7f, 1.6f, 9.8f), J(14, 1.1f, 2), 66); yield return Still("1443-from-the-counter");
            Cam(J(4.0f, 1.6f, 4.4f), J(2.2f, 1.0f, 5.2f), 50); yield return Still("1444-watches"); Cam(J(5.6f, 1.55f, 6.2f), J(7, 0.98f, 6.2f), 50); yield return Still("1445-necklaces"); Cam(J(11.3f, 1.62f, 3.6f), J(11, 1.35f, 5), 42); yield return Still("1446-the-halcyon"); Cam(J(14.6f, 1.65f, 12.4f), J(17, 1.1f, 15.6f), 72); yield return Still("1447-office"); Cam(J(19, 1.7f, 24), J(19, 1.6f, 16), 62); yield return Still("1448-alley");
            var gp = jewelGuard.Body.transform; Cam(gp.position + gp.forward * 1.9f + Vector3.up * 1.6f, gp.position + Vector3.up * 1.3f, 50); yield return Still("1449-earl");
            { var way0 = gp.position; float most = 0; Vector3 last = way0; int stuck = 0; At(J(3.4f, 0, 0.9f)); for (int i = 0; i < 40; i++) { yield return Fast(1); most = Mathf.Max(most, (gp.position - way0).magnitude); if ((gp.position - last).magnitude < 0.02f) stuck++; last = gp.position; if (!Town.Walkable(gp.position)) Note("      Earl is inside something at " + (gp.position - J(0, 0, 0))); } Check("the guard walks his round", most > 6, most.ToString("0.0") + " m, standing " + stuck + " of 40 s"); }

            // Hearing about it and casing it.
            At(J(11, 0, 3), 0); s0.told = -1; yield return Fast(15.5f); Check("you notice it yourself", s0.told >= 0);
            var spots = new[] { (J(11, 0, -8), 0), (J(11, 0, 1.6f), 1), (J(11, 0, 2.8f), 2), (J(14.6f, 0, 14.6f), 3), (J(19, 0, 22), 4) };
            foreach (var (p, n) in spots)
            {
                At(p); CameraRig.ThirdPerson = false; Rig.Mode = CameraRig.View.Overview; var spot = BigScores[0].Spot(n).at; if (n == 1) { At(jewelGuard.Body.transform.position - jewelGuard.Body.transform.forward * 2.6f); }
                yield return null; Cam(You.transform.position + Vector3.up * 1.6f, BigScores[0].Spot(n).at, 60); yield return null; int seen = ShotInView(0); Check("can photograph " + BigScores[0].Shots[n], seen == n, "sees " + seen); snapBusy = 0; yield return SnapShot(0, n); if (n == 2) { yield return new WaitForSecondsRealtime(0.7f); yield return Still("1450-print"); } yield return Fast(3);
            }
            Check("five pictures saved", Bits(s0.photos) == 5 && File.Exists(ShotFile(0, 2)), Bits(s0.photos).ToString());

            // The table.
            yield return EnterHideout(); s0.approach = 0; yield return Fast(0.5f); OpenTable(); yield return Fast(0.5f); yield return Still("1451-plan-loud"); PickWay(1); yield return Fast(0.3f); yield return Still("1452-plan-quiet"); PickWay(2); FlipHand(0, 1); yield return Fast(0.3f); yield return Still("1453-plan-disguise");
            Cam(OnTable(3, 9, -10), OnTable(11, 0, 7), 50); tableOpen = false; tableUi.gameObject.SetActive(false); yield return Still("1454-model-close"); tableOpen = true; tableUi.gameObject.SetActive(true);
            PickWay(0); PlanDone(); Check("planned", s0.planned && !tableOpen); LeaveHideout(); yield return Fast(0.5f); At(GearSpot + Vector3.back * 2); yield return Fast(1); Check("Sully is there", sully != null, GearSpot.ToString()); if (sully != null) { var sp = sully.transform; Cam(sp.position + sp.forward * 2.8f + Vector3.up * 1.6f, sp.position + Vector3.up * 0.9f, 55); yield return Still("1455-gear"); } TakeGear(BigScores[0].Gear[0]); Check("gear bought", s0.gear);

            // Three ways to do it. Loud ends in their car, quiet on your own feet, disguise in their car.
            for (int way = 0; way < 3; way++)
            {
                string w = way == 0 ? "loud" : way == 1 ? "quiet" : "disguise"; Save.wanted = 0; ClearCruisers(); ClearFoes(); Save.day += 9; Save.minute = way == 1 ? 60 : 12 * 60; s0.photos = 31; s0.approach = way; s0.driver = way == 0 ? 0 : 1; s0.partner = ScoreHand.Of(PartnerFor(way))[0]; s0.planned = s0.gear = true; s0.bag = 0;
                At(J(26, 0, -120)); yield return Fast(1.5f); At(Town.JewelWait + new Vector3(-2, 0, -4)); yield return Until(() => jewelStep >= 26 && crewDriver != null, 12); Check(w + ": they're waiting in the alley", crewDriver != null && jewelStep >= 26); if (crewDriver == null) continue;
                Cam(Town.JewelWait + new Vector3(-5.5f, 1.9f, -5), Town.JewelWait + new Vector3(-0.5f, 0.8f, -0.5f)); yield return Still("146" + way + "a-" + w + "-crew"); StartJob(); Check(w + ": on", ScoreOn);
                if (way == 1)
                {
                    yield return WalkTo(Town.JewelAlley); jobHeld = true; yield return Until(() => scoreBackOpen, 9); jobHeld = false; Check("quiet: the lock opens", scoreBackOpen); Cam(J(16.5f, 1.8f, 21), J(19, 1.2f, 16.4f)); yield return Fast(0.6f); yield return Still("1461b-quiet-alley");
                    yield return WalkTo(J(18.8f, 0, 14.6f)); yield return Fast(1); Cam(J(4.0f, 1.65f, 9.6f), J(13, 1.1f, 3), 68); yield return Still("1461c-quiet-inside");
                    // Up behind him.
                    yield return Until(() => { var b = jewelGuard.Body.transform; You.Place(b.position - b.forward * 1.1f, b.eulerAngles.y); jobHeld = true; return jobTied || jobAlarm; }, 20); jobHeld = false; Check("quiet: the guard is tied up", jobTied && !jobAlarm); var g = jewelGuard.Body.transform; Cam(g.position + new Vector3(1.6f, 1.4f, 1.4f), g.position + Vector3.up * 0.5f); yield return Still("1461d-quiet-tied");
                    foreach (var c in cases) { if (jobBlind < 12 || c.Empty) continue; var st = c.Kind == 4 ? c.At + new Vector3(0, 0, -1.3f) : Stand(c); At(st, Quaternion.LookRotation(Flat(c.At - st)).eulerAngles.y); yield return null; jobHeld = true; yield return Until(() => c.Empty || jobAlarm, 9); jobHeld = false; if (jobAlarm) break; } Check("quiet: no alarm", !jobAlarm); Note("      quiet: " + jobTaken + " cases, $" + jobBag.ToString("N0"));
                    yield return WalkTo(J(14.6f, 0, 8)); yield return WalkTo(J(14.6f, 0, 14)); yield return WalkTo(J(19, 0, 14.4f)); yield return WalkTo(J(19, 0, 18.5f)); yield return Fast(0.5f); Check("quiet: nobody knows", job == JobPhase.Out && Save.wanted == 0, job + ", wanted " + Save.wanted); At(J(11, 0, -230)); yield return Fast(1); Check("quiet: done on foot", !ScoreOn && s0.bag > 0);
                }
                else
                {
                    yield return WalkTo(J(23.5f, 0, 17.5f)); yield return WalkTo(J(23.5f, 0, -1.4f)); yield return WalkTo(Town.JewelFront); yield return WalkTo(J(11, 0, 1.8f)); yield return Fast(1.5f); Check(w + ": inside", job == JobPhase.Inside, job.ToString());
                    if (way == 0)
                    {
                        MasksOn(); yield return Fast(1.6f); Cam(J(11, 1.7f, 0.9f), J(12, 1.1f, 7), 72); yield return Still("1460b-loud-everybody-down"); { var h = crewPartner.transform; Cam(h.position + h.forward * 1.0f + Vector3.up * 1.62f, h.position + Vector3.up * 1.56f, 40); yield return Still("1460c-loud-mask"); }
                        int hits = 0; foreach (var c in cases) { if (scoreClock < 22 || c.Empty) continue; var st = c.Kind == 4 ? c.At + new Vector3(0, 0, -1.3f) : Stand(c); At(st, Quaternion.LookRotation(Flat(c.At - st)).eulerAngles.y); yield return Fast(0.6f); while (!c.Empty && hits++ < 160) { scorePress?.Invoke(); yield return Fast(0.6f); if (hits == 3) { Cam(st + new Vector3(0.9f, 1.75f, -0.9f), c.At + Vector3.up, 60); yield return Still("1460d-loud-smash"); } } }
                        Cam(J(18, 1.7f, 0.9f), J(8, 1, 7), 70); yield return Still("1460e-loud-after"); Note("      loud: " + jobTaken + " cases, $" + jobBag.ToString("N0") + ", star $" + jobStar.ToString("N0") + ", " + scoreClock.ToString("0") + " s left"); Check("loud: got the Halcyon", jobStar > 0);
                    }
                    else
                    {
                        At(jewelBoss.Body.transform.position + new Vector3(-1.2f, 0, -2.2f)); yield return Fast(0.5f); Check("disguise: can talk to him", scorePress != null && scoreBtn.gameObject.activeSelf); scorePress?.Invoke(); yield return Fast(4.2f); yield return new WaitForSecondsRealtime(0.5f); yield return Still("1462b-disguise-question"); Hud.CloseModal(); Answer(0, true); yield return Fast(2); Hud.CloseModal(); Answer(1, true); yield return Fast(2); Hud.CloseModal(); Answer(2, true); yield return Fast(12); Cam(J(4.4f, 1.7f, 1.2f), J(12, 1.1f, 6), 68); yield return Still("1462c-disguise-handover"); yield return Until(() => !jobTalking, 90); Check("disguise: handed over", jobTaken == 6 && !jobAlarm, jobTaken + " cases, $" + jobBag.ToString("N0"));
                    }
                    At(J(11, 0, 1.6f)); yield return Fast(0.3f); yield return WalkTo(Town.JewelFront + Vector3.back * 0.6f); yield return Fast(0.5f); Check(w + ": out the door", job == JobPhase.Out, job + ", wanted " + Save.wanted); yield return WalkTo(J(23.5f, 0, -1.4f)); yield return WalkTo(J(23.5f, 0, 17.5f)); yield return WalkTo(Town.JewelWait + new Vector3(-0.5f, 0, -2.4f)); yield return Fast(0.4f);
                    var mine = MyCar; GetIn(); Check(w + ": in their car", InCar && crewRide, crewBot == null ? "no route" : crewBot.Line.Length.ToString("0") + " m"); float clock = 0; bool shot = false; yield return Until(() => { clock += Time.deltaTime; return crewBot == null || crewBot.S > crewBot.Line.Length * 0.4f; }, 90); if (!shot && InCar) { shot = true; Rig.Snap(); yield return Still("146" + way + "f-" + w + "-getaway"); } yield return Until(() => { clock += Time.deltaTime; return !ScoreOn; }, 200); Check(w + ": got away", !ScoreOn && s0.bag > 0 && !InCar && MyCar == mine && Save.wanted == 0, clock.ToString("0") + " s, bag $" + s0.bag.ToString("N0") + ", in a car " + InCar + ", my car back " + (MyCar == mine) + ", wanted " + Save.wanted);
                }
            }
            // The split.
            yield return EnterHideout(); yield return Fast(0.5f); int d0 = Save.dirty; OpenSplit(); { var c = SecretRoom.PlanTable.transform.position + Vector3.up; Cam(c + new Vector3(0, 1.0f, -1.7f), c, 55); } yield return new WaitForSecondsRealtime(0.5f); yield return Still("1470-split"); Hud.CloseModal(); Split(50000, true); Check("paid", Save.dirty == d0 + 50000 && s0.bag == 0); LeaveHideout();

            // Caught in the act.
            Save.day += 9; Save.minute = 12 * 60; s0.photos = 0; s0.approach = 0; s0.driver = 1; s0.partner = ScoreHand.Of(ScoreHand.Job.Muscle)[1]; s0.planned = s0.gear = true; At(J(26, 0, -120)); yield return Fast(1.5f); At(Town.JewelWait + new Vector3(-2, 0, -4)); yield return Until(() => jewelStep >= 26 && crewDriver != null, 12); StartJob(); At(J(11, 0, 1.6f)); yield return Fast(0.5f); MasksOn(); yield return Fast(9); Check("no pictures: the shutter drops", scoreShut && jewelShut > 0.9f && !Town.Walkable(J(11, 0, 0.4f)), jewelShut.ToString("0.00")); Cam(J(11, 1.7f, 8), J(11, 1.5f, 0), 66); yield return Still("1471-shutter"); yield return Fast(11); Check("no pictures: the guard had a gun", foes.Exists(f => f.Team == 0)); Arrested(); yield return Fast(1); Check("arrested: it's over and your own car is yours", !ScoreOn && !crewRide && s0.bag == 0); Hud.CloseModal();

            // Night, and the bill.
            Save.wanted = 0; ClearCruisers(); ClearFoes(); Save.day += 9; Save.minute = 23 * 60; At(J(26, 0, -160)); yield return Fast(2); At(J(8, 0, -8)); yield return Until(() => jewelStep >= 20, 12); yield return Fast(1); Cam(J(11, 1.7f, -13), J(11, 2.6f, 0)); yield return Still("1472-night"); Save.minute = 12 * 60; yield return Fast(2);
            foreach (bool on in new[] { true, false }) { At(on ? J(11, 0, 1.6f) : J(11, 0, -120)); yield return Until(() => !on || jewelStep >= 26, 12); if (on) Cam(J(11, 1.65f, 0.9f), J(11, 1.2f, 8), 68); else Cam(J(11, 1.65f, -121), J(11, 1.2f, -100), 68); yield return null; float t0 = Time.realtimeSinceStartup; for (int i = 0; i < 6; i++) yield return null; Note((on ? "inside the store" : "120 m away") + ": " + ((Time.realtimeSinceStartup - t0) / 6 * 1000).ToString("0") + " ms a frame"); }
            Application.logMessageReceived -= hook; Note(bad == 0 ? "ALL GOOD" : bad + " WRONG");

            Vector3 Stand(GlassCase c) { OnRing(c.At, out var at); return at; }
            IEnumerator EnterHideout() { ShopIn = SecretRoom; You.ResetAll(); You.Grid = SecretRoom.Grid; You.Place(SecretRoom.PlanTable.Stand, 0); Rig.EnterRoom(50); yield return null; yield return null; }
            void LeaveHideout() { ShopIn = null; You.ResetAll(); You.Grid = Home.Grid; At(J(-14, 0, -9)); Rig.Mode = CameraRig.View.Overview; }
        }
    }
}
