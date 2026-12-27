using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "acejob" (1520-1549): the corridor and count room behind the Golden Ace, casing it, the model, and the job as a
    /// high roller, as the cleaner and down the rope.
    public partial class Life
    {
        IEnumerator AceShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "acejob-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "ok    " : "WRONG ") + what + (more != "" ? ": " + more : "")); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) { bad++; Note("ERROR " + msg + "\n" + trace); } }; Application.logMessageReceived += hook;
            IEnumerator Fast(float secs) { Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < secs * 30; i++) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
            IEnumerator Until(Func<bool> done, float secs) { Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < secs * 30 && !done(); i++) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
            IEnumerator Still(string name) { yield return null; Time.timeScale = 0; yield return snap(name, 0.3f); Time.timeScale = 1; }
            void Cam(Vector3 eye, Vector3 look, float fov = 60) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = look; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.06f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); }
            Workplace w = null; Vector3 B(float x, float y, float z) => w.P0(x, y, z); void At(Vector3 p, float yaw = 0) { You.ResetAll(); You.Place(p, yaw); }

            SetSpeed(1); Save.wanted = 0; Save.day = 40; Save.minute = 19 * 60; Save.money = 500000; Save.gunRoom = true; Save.scores.Clear(); Save.empire.owned.RemoveAll(b => b.id == "casino"); Rig.Bounds = Town.CamBounds; if (InCar) { MyCar.Stop(); ExitCar(); }
            for (int i = 0; i < 2; i++) { var done = Score(i); done.told = 20; done.times = 1; done.doneDay = 30; } var s = Score(2); var site = Town.Site("casino"); At(site.Stand); yield return Fast(1); EnterBiz("casino"); yield return Fast(1); w = AceIn; Check("in the casino", w != null); if (w == null) yield break;
            Cam(B(10.5f, 1.65f, 15.5f), B(12.6f, 1.3f, 20), 66); yield return Still("1520-staff-door"); var doorIn = HouseGrid.ToCell(B(Workplace.AceDoorX, 0, 19.5f)); var doorOut = HouseGrid.ToCell(B(Workplace.AceDoorX, 0, 20.5f)); Check("the staff door keeps you out", w.Grid.HasWall(doorIn, doorOut));
            Cam(B(8.0f, 1.65f, 21.3f), B(18, 1.2f, 21.6f), 74); yield return Still("1521-corridor"); Cam(B(16.6f, 1.65f, 23.4f), B(11.5f, 1.0f, 27), 74); yield return Still("1522-count-room"); Cam(B(8.2f, 1.7f, 28), B(16, 1.0f, 24.5f), 74); yield return Still("1523-count-room-back"); Cam(B(13.2f, 1.6f, 24.3f), B(13.4f, 0.95f, 25.6f), 60); yield return Still("1524-table");
            // Casing.
            At(B(12, 0, 6)); yield return Fast(16); Check("you notice it yourself", s.told >= 0);
            foreach (int n in new[] { 1, 2, 3, 4 }) { var (at, _) = AceShot(n); At(n == 1 ? B(11, 0, 14.5f) : n == 2 ? B(12.6f, 0, 18.2f) : n == 3 ? at + new Vector3(3, -at.y + B(0, 0, 0).y, 1.5f) : B(22, 0, 12)); yield return null; Cam(You.transform.position + Vector3.up * 1.6f, at); yield return null; int seen = ShotInView(2); Check("can photograph " + BigScores[2].Shots[n], seen == n, "sees " + seen); snapBusy = 0; yield return SnapShot(2, n); yield return Fast(2.5f); }
            LeaveBiz(); yield return Fast(0.5f); { var at = AceShot(0).at; var dir = Flat(site.Stand - site.Door).normalized; At(site.Stand + dir * 9); Cam(You.transform.position + Vector3.up * 1.6f, at); yield return null; int seen = ShotInView(2); Check("can photograph the front", seen == 0, "sees " + seen); snapBusy = 0; yield return SnapShot(2, 0); yield return Fast(2.5f); }
            sc = 2; Hideout(true); s.approach = 0; yield return Fast(0.5f); OpenTable(); yield return Fast(0.6f); yield return Still("1525-plan"); PickWay(2); yield return Fast(0.3f); yield return Still("1526-plan-roof"); PlanDone(); Hideout(false);

            for (int way = 0; way < 3; way++)
            {
                string n = way == 0 ? "roller" : way == 1 ? "cleaner" : "roof"; Save.wanted = 0; ClearCruisers(); ClearFoes(); Save.day += 9; Save.minute = way == 0 ? 20 * 60 : way == 1 ? 11 * 60 : 3 * 60; Save.money = 500000; s.photos = 31; s.approach = way; s.driver = 0; s.partner = ScoreHand.Of(PartnerFor(way))[0]; s.planned = s.gear = true; s.bag = 0; DropBiz("casino");
                At(site.Stand); yield return Until(() => crewDriver != null, 8); Check(n + ": they're at the curb", crewDriver != null && Flat(AceCurb() - site.Stand).magnitude < 40, Flat(AceCurb() - site.Stand).magnitude.ToString("0") + " m from the door"); if (crewDriver == null) continue;
                var side = Quaternion.Euler(0, Plan.WaitYaw, 0); Cam(AceCurb() + side * new Vector3(5.5f, 1.8f, -4), AceCurb() + side * new Vector3(0.6f, 0.8f, -0.5f)); yield return Still("153" + way + "a-" + n + "-curb"); StartJob();
                if (way == 2) { At(site.Stand); yield return Fast(0.3f); Check("roof: the rope's offered", jobButtonUp); scorePress?.Invoke(); yield return Until(() => aceClimb > 0.45f, 6); Check("roof: on the rope", aceDown, "height " + (You.transform.position.y - w.RopeAt.y).ToString("0.0")); w = AceIn; if (w != null) { Cam(B(13.5f, 1.6f, 24.6f), B(9.6f, 2.2f, 27.2f), 70); yield return Still("1532b-roof-rope"); } yield return Until(() => !aceDown, 6); }
                else { EnterBiz("casino"); yield return Fast(0.6f); }
                w = AceIn; if (w == null) { Check(n + ": inside", false); continue; } if (way != 2) { At(B(3.5f, 0, 6)); yield return Fast(1); Check(n + ": your partner came in too", crewPartner != null && Flat(crewPartner.transform.position - You.transform.position).magnitude < 5); }
                if (way == 0)
                {
                    At(B(24.8f, 0, 14.4f)); int hands = 0; yield return Until(() => { if (jobButtonUp && !jobTalking && !aceCard) { scorePress(); hands++; } return aceCard; }, 30); Check("roller: she lifted the card", aceCard, hands + " hands, money " + Save.money.ToString("N0")); Cam(B(21, 1.6f, 12), B(25, 1.0f, 16), 60); yield return Still("1530b-roller-table");
                }
                if (way == 1) { Cam(B(6.5f, 1.6f, 8.5f), (crewPartner != null ? crewPartner.transform.position : B(4, 0, 6)) + Vector3.up * 0.8f, 55); yield return Still("1531b-cleaner-cart"); }
                if (way != 2) { At(B(Workplace.AceDoorX, 0, 18.8f)); yield return Fast(1); Check(n + ": the staff door opens", aceSwing > 0.9f && !w.Grid.HasWall(doorIn, doorOut)); At(B(Workplace.AceDoorX, 0, 21.4f)); yield return Fast(0.4f); Cam(B(11.0f, 1.6f, 17.2f), B(12.6f, 1.2f, 21), 62); yield return Still("153" + way + "c-" + n + "-door"); }
                else { Cam(B(17.5f, 1.7f, 23.3f), B(9.5f, 1.0f, 27), 72); yield return Until(() => w.Beams[0].gameObject.activeSelf && w.Beams[1].gameObject.activeSelf, 8); yield return Still("1532c-roof-beams"); }
                int took = 0; foreach (var l in w.Loots)
                {
                    if (l.Gone || jobAlarm && scoreClock < 8) continue; if (way == 2 && l.From.z < B(0, 0, 26.7f).z) { At(l.From + Vector3.back * 0.2f); yield return Until(() => { float z = l.From.z; foreach (var b in w.Beams) if (b.gameObject.activeSelf && Mathf.Abs(b.position.z - z) < 1.0f) return false; return true; }, 10); }
                    At(l.From, Quaternion.LookRotation(Flat(l.At - l.From) + Vector3.forward * 1e-4f).eulerAngles.y); yield return null; bool wait = way == 1 && aceGuard?.Body != null && !jobAlarm; if (wait) yield return Until(() => aceGuard.Body.transform.position.z < B(0, 0, Workplace.AceCount).z || Vector3.Angle(aceGuard.Body.transform.forward, Flat(You.transform.position - aceGuard.Body.transform.position)) > 80, 20);
                    jobHeld = true; yield return Until(() => l.Gone, 4); jobHeld = false; if (l.Gone) took++; yield return null; if (took == 3) { Cam(B(16.6f, 1.65f, 23.4f), B(11.5f, 1.0f, 27), 74); yield return Still("153" + way + "e-" + n + "-half-empty"); }
                }
                Check(n + ": filled the bags", took >= 4, took + " bags, $" + jobBag.ToString("N0") + (jobAlarm ? ", alarm, " + scoreClock.ToString("0") + " s left" : ", nobody noticed"));
                if (way == 2) { At(w.RopeAt); yield return Fast(0.2f); Check("roof: the rope back up", jobButtonUp); scorePress?.Invoke(); yield return Until(() => AceIn == null, 8); } else LeaveBiz();
                yield return Fast(1); Check(n + ": out", job == JobPhase.Out, job + ", wanted " + Save.wanted); At(AceCurb() + side * new Vector3(2.0f, 0, 0)); yield return Fast(0.3f); var mine = MyCar; GetIn(); Check(n + ": in their car", InCar && crewRide, crewBot == null ? "no route" : crewBot.Line.Length.ToString("0") + " m"); yield return Until(() => !ScoreOn, 220); Check(n + ": got away", !ScoreOn && s.bag > 0 && !InCar && MyCar == mine, "bag $" + s.bag.ToString("N0") + ", wanted " + Save.wanted);
            }
            Application.logMessageReceived -= hook; Note(bad == 0 ? "ALL GOOD" : bad + " WRONG");

            void Hideout(bool go) { if (go) { ShopIn = SecretRoom; You.ResetAll(); You.Grid = SecretRoom.Grid; You.Place(SecretRoom.PlanTable.Stand, 0); Rig.EnterRoom(50); } else { ShopIn = null; You.ResetAll(); You.Grid = Home.Grid; At(site.Stand); Rig.Mode = CameraRig.View.Overview; } }
        }
    }
}
