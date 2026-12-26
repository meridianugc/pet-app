using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "evidencejob" (1750-1789): the card door at the police station, the room behind it, casing it, the model, and the
    /// job as a fire drill, at night and as two detectives.
    public partial class Life
    {
        IEnumerator EvidenceShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "evidencejob-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "ok    " : "WRONG ") + what + (more != "" ? ": " + more : "")); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) { bad++; Note("ERROR " + msg + "\n" + trace); } }; Application.logMessageReceived += hook;
            IEnumerator Fast(float secs) { Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < secs * 30; i++) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
            IEnumerator Until(Func<bool> done, float secs) { Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < secs * 30 && !done(); i++) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
            IEnumerator Still(string name) { yield return null; Time.timeScale = 0; yield return snap(name, 0.3f); Time.timeScale = 1; }
            void Cam(Vector3 eye, Vector3 look, float fov = 60) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = look; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.06f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); }
            Workplace w = null; Vector3 B(float x, float y, float z) => w.P0(x, y, z); void At(Vector3 p, float yaw = 0) { You.ResetAll(); You.Place(p, yaw); }

            SetSpeed(1); Save.wanted = 0; Save.day = 40; Save.minute = 11 * 60; Save.money = 500000; Save.gunRoom = true; Save.career = null; Save.scores.Clear(); Rig.Bounds = Town.CamBounds; if (InCar) { MyCar.Stop(); ExitCar(); }
            for (int i = 0; i < 4; i++) { var done = Score(i); done.told = 20; done.times = 1; done.doneDay = 30; } var s = Score(4);
            // What they take ends up in the box: an arrest that costs ten bags and three thousand dollars.
            Save.dealStock[0] = 14; Save.dirty = 9000; yield return Fast(0.3f); int bags = Save.evStock[0], cash = Save.evCash; Save.arrests++; Save.dealStock[0] = 4; Save.dirty = 6000; yield return Fast(0.3f); Check("what they took is in the box", Save.evStock[0] == bags + 10 && Save.evCash == cash + 3000, YourBox());
            At(PoliceStand); yield return Fast(1); VisitWork("police"); yield return Fast(1); w = InStation; Check("in the police station", w != null); if (w == null) yield break;
            Cam(B(12.6f, 1.65f, 3.4f), B(18, 1.3f, 1.9f), 66); yield return Still("1750-card-door"); Cam(B(2.2f, 1.65f, 4.4f), B(17, 1.0f, 5), 72); yield return Still("1751-station"); At(w.EvidenceDoorAt + Vector3.left * 0.8f, 90); yield return Fast(1.5f); Check("the card door keeps you out", InStation != null && evSwing == 0);
            At(B(6, 0, 5)); yield return Fast(16); Check("you notice it yourself", s.told >= 0);
            foreach (int n in new[] { 1, 2, 3, 4 }) { var (at, _) = EvidenceShot(n); At(n == 1 ? B(8, 0, 8.6f) : n == 2 ? B(12.5f, 0, 2) : n == 3 ? B(9, 0, 5.4f) : B(14.4f, 0, 2.4f)); yield return null; Cam(You.transform.position + Vector3.up * 1.6f, at); yield return null; int seen = ShotInView(4); Check("can photograph " + BigScores[4].Shots[n], seen == n, "sees " + seen); snapBusy = 0; yield return SnapShot(4, n); yield return Fast(2.5f); }
            LeaveVisit(); yield return Fast(0.5f); { var at = EvidenceShot(0).at; At(PoliceStand + Vector3.forward * 9); Cam(You.transform.position + Vector3.up * 1.6f, at); yield return null; int seen = ShotInView(4); Check("can photograph the front", seen == 0, "sees " + seen); yield return Still("1752-front"); snapBusy = 0; yield return SnapShot(4, 0); yield return Fast(2.5f); }
            sc = 4; Hideout(true); s.approach = 0; yield return Fast(0.5f); OpenTable(); yield return Fast(0.6f); yield return Still("1753-plan"); PickWay(1); yield return Fast(0.3f); yield return Still("1754-plan-night"); PlanDone(); Hideout(false);

            for (int way = 0; way < 3; way++)
            {
                string n = way == 0 ? "drill" : way == 1 ? "night" : "suits"; Save.wanted = 0; ClearCruisers(); ClearFoes(); Save.day += 9; Save.minute = way == 0 ? 11 * 60 : way == 1 ? 2 * 60 : 13 * 60; Save.money = 500000; s.photos = 31; s.approach = way; s.driver = 0; s.partner = ScoreHand.Of(PartnerFor(way))[0]; s.planned = s.gear = true; s.bag = 0; Save.heat = 40; Save.evStock[0] = 10; Save.evCash = 3000;
                At(PoliceStand); yield return Until(() => crewDriver != null, 8); float curb = Flat(EvidenceCurb() - PoliceStand).magnitude; Check(n + ": they're at the curb", crewDriver != null && curb < 45, curb.ToString("0") + " m from the door"); if (crewDriver == null) continue;
                var side = Quaternion.Euler(0, Plan.WaitYaw, 0); Cam(EvidenceCurb() + side * new Vector3(5.5f, 1.8f, -4), EvidenceCurb() + side * new Vector3(0.6f, 0.8f, -0.5f)); yield return Still("176" + way + "a-" + n + "-curb"); if (ScoreOn) EndJobQuietly(); StartJob(); VisitWork("police"); yield return Fast(0.6f); w = InStation; if (w == null) { Check(n + ": inside", false); continue; }
                if (way == 0)
                {
                    At(w.FirePullAt + new Vector3(-1.0f, -w.FirePullAt.y + B(0, 0, 0).y, 0), 90); yield return Fast(0.3f); Check("drill: the red handle's offered", jobButtonUp); scorePress?.Invoke(); yield return Fast(1.6f); Cam(B(14.5f, 1.65f, 2.0f), B(5, 1.0f, 5), 72); yield return Still("1760b-drill-running"); yield return Until(() => evRunners.Count == 0, 20); int left = 0; foreach (var kv in w.People) if (kv.Value != null && kv.Value.gameObject.activeSelf) left++; Check("drill: everybody's out", left == 0 && evFire > 30, left + " left, fire crew in " + evFire.ToString("0") + " s");
                }
                if (way == 1)
                {
                    At(B(16.6f, 0, 0.9f), 90); Cam(B(16.4f, 1.6f, 1.6f), (evCole?.Body != null ? evCole.Body.transform.position : B(8, 0, 5)) + Vector3.up, 60); yield return Still("1761b-night-cole"); yield return Until(() => { bool clear = evCole?.Body == null || Vector3.Angle(evCole.Body.transform.forward, Flat(You.transform.position - evCole.Body.transform.position)) > 80; jobHeld = clear; if (!clear) At(B(17.1f, 0, 0.8f), 90); else At(w.EvidenceDoorAt + Vector3.left * 1.2f, 90); return evOpen || jobAlarm; }, 90); jobHeld = false; Check("night: the card door's open", evOpen, jobAlarm ? "caught" : "nobody saw");
                }
                At(w.EvidenceDoorAt + Vector3.left * 1.65f, 90); yield return Fast(0.8f); Check(n + ": the door swings open", evSwing > 0.9f); Cam(B(14.6f, 1.6f, 3.0f), B(18.2f, 1.2f, 1.7f), 62); yield return Still("176" + way + "c-" + n + "-door"); At(w.EvidenceDoorAt + Vector3.left * 0.6f, 90); yield return Fast(0.6f); w = EvIn; Check(n + ": in the evidence room", w != null); if (w == null) continue;
                if (way == 0) { Cam(B(1.4f, 1.65f, 5.2f), B(9, 1.0f, 3.5f), 74); yield return Still("1755-counter"); Cam(B(7.0f, 1.65f, 10.8f), B(15.5f, 1.0f, 2.5f), 74); yield return Still("1756-racks"); Cam(B(10, 1.6f, 1.0f), B(10, 1.0f, 9), 66); yield return Still("1757-aisle"); Cam(w.YourThingsAt + new Vector3(0, 1.62f - w.YourThingsAt.y + B(0, 0, 0).y, 0), Flat(w.YourThings.transform.position) + Vector3.up * 1.0f, 60); yield return Still("1758-your-box"); }
                if (way == 1) { At(B(4.4f, 0, 0.8f)); jobHeld = false; At(w.GateAt + Vector3.left * 0.9f, 90); yield return Until(() => { jobHeld = true; return evGate || jobAlarm; }, 20); jobHeld = false; }
                if (way == 2) { Check("suits: your partner came along", crewPartner != null && Flat(crewPartner.transform.position - You.transform.position).magnitude < 5); At(B(4.6f, 0, 6), 90); yield return Fast(0.4f); Cam(B(3.4f, 1.65f, 6.4f), B(7.4f, 1.3f, 6), 58); yield return Still("1762b-suits-clerk"); if (jobButtonUp) scorePress(); yield return Fast(4.2f); yield return new WaitForSecondsRealtime(0.4f); yield return Still("1762d-suits-question"); for (int q = 0; q < 3; q++) { Hud.CloseModal(); Answer(q, true); yield return Fast(2); yield return new WaitForSecondsRealtime(0.3f); } }
                yield return Until(() => evGate, 8); yield return Fast(1); Check(n + ": the gate's open", evGate && evGateSwing > 0.9f, jobAlarm ? "alarm" : ""); int took = 0;
                At(w.YourThingsAt, 90); yield return null; jobHeld = true; yield return Until(() => evMine, 5); jobHeld = false; Check(n + ": your own box", evMine); At(w.YourFileAt); yield return null; jobHeld = true; yield return Until(() => evFile, 4); jobHeld = false; Check(n + ": your own file", evFile);
                foreach (var l in w.Loots)
                {
                    if (l.Gone || jobAlarm && scoreClock < 8 || bankMay <= 0) continue; At(l.From, Quaternion.LookRotation(Flat(l.At - l.From) + Vector3.forward * 1e-4f).eulerAngles.y); yield return null;
                    if (way == 1 && !jobAlarm) yield return Until(() => { var g = evLowe?.Body; if (g == null) return true; if (w.BehindRacks(l.From, g.transform.position) || Vector3.Angle(g.transform.forward, Flat(l.From - g.transform.position)) > 80) { At(l.From); return true; } At(B(17, 0, 11.5f)); return false; }, 20);
                    jobHeld = true; yield return Until(() => l.Gone, 4); jobHeld = false; if (l.Gone) took++; yield return null; if (took == 3) { Cam(B(7.0f, 1.65f, 10.8f), B(15.5f, 1.0f, 2.5f), 74); yield return Still("176" + way + "e-" + n + "-half-empty"); }
                }
                Check(n + ": filled the bags", took >= 3, took + " boxes, $" + jobBag.ToString("N0") + (jobAlarm ? ", alarm, " + scoreClock.ToString("0") + " s left" : ", nobody noticed"));
                At(B(1.7f, 0, 2.2f), 270); yield return Fast(0.3f); At(B(0.8f, 0, 2.2f), 270); yield return Fast(0.4f); Check(n + ": back in the front room", InStation != null); LeaveVisit(); yield return Fast(1); Check(n + ": out", job == JobPhase.Out, job + ", wanted " + Save.wanted); int had = Save.dealStock[0], dirty = Save.dirty;
                At(EvidenceCurb() + side * new Vector3(2.0f, 0, 0)); yield return Fast(0.3f); var mine = MyCar; GetIn(); Check(n + ": in their car", InCar && crewRide, crewBot == null ? "no route" : crewBot.Line.Length.ToString("0") + " m"); yield return Until(() => !ScoreOn, 220); Check(n + ": got away", !ScoreOn && s.bag > 0 && !InCar && MyCar == mine, "bag $" + s.bag.ToString("N0") + ", wanted " + Save.wanted);
                Check(n + ": your things are yours again", Save.dealStock[0] == had + 10 && Save.dirty >= dirty + 3000 && Save.evCash == 0, "bags " + had + " to " + Save.dealStock[0] + ", dirty " + dirty + " to " + Save.dirty + ", heat " + Save.heat);
            }
            Application.logMessageReceived -= hook; Note(bad == 0 ? "ALL GOOD" : bad + " WRONG");

            void Hideout(bool go) { if (go) { ShopIn = SecretRoom; You.ResetAll(); You.Grid = SecretRoom.Grid; You.Place(SecretRoom.PlanTable.Stand, 0); Rig.EnterRoom(50); } else { ShopIn = null; You.ResetAll(); You.Grid = Home.Grid; At(PoliceStand); Rig.Mode = CameraRig.View.Overview; } }
        }
    }
}
