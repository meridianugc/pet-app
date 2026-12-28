using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "bankjob" (1480-1519): the bank with its vault, casing it, the model, and the job loud, quiet and in disguise.
    public partial class Life
    {
        IEnumerator BankShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "bankjob-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "ok    " : "WRONG ") + what + (more != "" ? ": " + more : "")); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) { bad++; Note("ERROR " + msg + "\n" + trace); } }; Application.logMessageReceived += hook;
            IEnumerator Fast(float secs) { Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < secs * 30; i++) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
            IEnumerator Until(Func<bool> done, float secs) { Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < secs * 30 && !done(); i++) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
            IEnumerator Still(string name) { yield return null; Time.timeScale = 0; yield return snap(name, 0.3f); Time.timeScale = 1; }
            void Cam(Vector3 eye, Vector3 look, float fov = 60) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = look; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.06f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); }
            Workplace w = null; Vector3 B(float x, float y, float z) => w.P0(x, y, z); void At(Vector3 p, float yaw = 0) { You.ResetAll(); You.Place(p, yaw); }

            SetSpeed(1); Save.wanted = 0; Save.day = 40; Save.minute = 12 * 60; Save.money = 500000; Save.gunRoom = true; Save.scores.Clear(); Save.empire.owned.RemoveAll(b => b.id == "bank"); Rig.Bounds = Town.CamBounds; if (InCar) { MyCar.Stop(); ExitCar(); }
            var first = Score(0); first.told = 20; first.times = 1; first.doneDay = 30; var s = Score(1); var site = Town.Site("bank"); At(site.Stand); yield return Fast(1); EnterBiz("bank"); yield return Fast(1); w = BankIn; Check("in the bank", w != null); if (w == null) yield break;
            Cam(B(4, 1.7f, 1.2f), B(11, 1.3f, 9), 68); yield return Still("1480-lobby"); Cam(B(9.5f, 1.65f, 9.0f), B(9.5f, 1.2f, 12), 66); yield return Still("1481-vault-door"); Cam(B(12.6f, 1.6f, 10.2f), B(11.6f, 1.5f, 12), 50); yield return Still("1482-time-lock"); Cam(B(8.8f, 1.0f, 8.6f), w.ButtonAt, 40); yield return Still("1483-button");
            Check("the vault is shut", !w.Grid.Walkable(HouseGrid.ToCell(B(9.5f, 0, 13))) || w.Grid.HasWall(HouseGrid.ToCell(B(9.5f, 0, 11.5f)), HouseGrid.ToCell(B(9.5f, 0, 12.5f)))); w.SetVault(1); Check("and opens", !w.Grid.HasWall(HouseGrid.ToCell(B(9.5f, 0, 11.5f)), HouseGrid.ToCell(B(9.5f, 0, 12.5f))));
            Cam(B(9.9f, 1.65f, 9.2f), B(9.4f, 1.2f, 14), 68); yield return Still("1484-vault-open"); Cam(B(9.5f, 1.65f, 12.8f), B(9.0f, 1.1f, 18), 74); yield return Still("1485-in-the-vault"); Cam(B(12.6f, 1.6f, 17), B(5, 1.1f, 14), 70); yield return Still("1486-boxes"); w.SetVault(0);
            // Casing.
            At(B(9, 0, 3)); yield return Fast(16); Check("you notice it yourself", s.told >= 0); foreach (int n in new[] { 1, 2, 3, 4 }) { var (at, _) = BankShot(n); At(n == 3 ? B(8.4f, 0, 9.2f) : n == 4 ? at + new Vector3(-0.5f, -1.4f, -3) : B(10, 0, 9)); yield return null; Cam(You.transform.position + Vector3.up * 1.6f, at); yield return null; int seen = ShotInView(1); Check("can photograph " + BigScores[1].Shots[n], seen == n, "sees " + seen); snapBusy = 0; yield return SnapShot(1, n); yield return Fast(2.5f); }
            LeaveBiz(); yield return Fast(0.5f); { var at = BankShot(0).at; var dir = Flat(site.Stand - site.Door).normalized; At(site.Stand + dir * 9); Cam(You.transform.position + Vector3.up * 1.6f, at); yield return null; int seen = ShotInView(1); Check("can photograph the front steps", seen == 0, "sees " + seen); snapBusy = 0; yield return SnapShot(1, 0); yield return Fast(2.5f); }
            sc = 1; Hideout(true); s.approach = 0; yield return Fast(0.5f); OpenTable(); yield return Fast(0.6f); yield return Still("1487-plan"); PickWay(1); yield return Fast(0.3f); yield return Still("1488-plan-quiet"); PlanDone(); Hideout(false);

            for (int way = 0; way < 3; way++)
            {
                string n = way == 0 ? "loud" : way == 1 ? "quiet" : "disguise"; Save.wanted = 0; ClearCruisers(); ClearFoes(); Save.day += 9; Save.minute = way == 1 ? 60 : 12 * 60; s.photos = 31; s.approach = way; s.driver = 0; s.partner = ScoreHand.Of(PartnerFor(way))[0]; s.planned = s.gear = true; s.bag = 0; DropBiz("bank");
                At(site.Stand); yield return Until(() => crewDriver != null, 8); Check(n + ": they're at the curb", crewDriver != null && Flat(BankCurb() - site.Stand).magnitude < 30, BankCurb() + ", " + Flat(BankCurb() - site.Stand).magnitude.ToString("0") + " m from the door"); if (crewDriver == null) continue;
                var side = Quaternion.Euler(0, Plan.WaitYaw, 0); Cam(BankCurb() + side * new Vector3(5.5f, 1.8f, -4), BankCurb() + side * new Vector3(0.6f, 0.8f, -0.5f)); yield return Still("149" + way + "a-" + n + "-curb"); StartJob();
                if (way == 1) { At(site.Stand); EnterBiz("bank"); Check("quiet: the door is locked", BankIn == null); jobHeld = true; yield return Until(() => BankIn != null, 9); jobHeld = false; Check("quiet: picked it", BankIn != null); } else EnterBiz("bank");
                yield return Fast(0.6f); w = BankIn; if (w == null) continue; At(B(3.5f, 0, 6)); yield return Fast(1); Check(n + ": your partner came in too", crewPartner != null && Flat(crewPartner.transform.position - You.transform.position).magnitude < 5);
                if (way == 0)
                {
                    BankLoud(true); Mask(true); yield return Fast(1.5f); Cam(B(3.2f, 1.7f, 1.2f), B(9, 1.0f, 7.5f), 70); yield return Still("1490b-loud-floor"); At(B(4.5f, 0, 8.5f)); int phones = 0; float sum = 0; yield return Until(() => { sum += Time.deltaTime; if (bankReacher != null) { You.Place(B(4.5f, 0, 8.5f), Quaternion.LookRotation(Flat(bankReacher.transform.position - B(4.5f, 0, 8.5f))).eulerAngles.y); if (jobButtonUp && scoreArt == "warning") { scorePress(); phones++; } } return bankWait; }, 100); Check("loud: the time lock ran out", bankWait, sum.ToString("0") + " s, " + phones + " phones stopped, " + scoreClock.ToString("0") + " s left"); yield return Fast(3);
                }
                else if (way == 1)
                {
                    At(B(9, 0, 10.2f), 0); yield return Until(() => partnerThere, 12); Check("quiet: the drill's running", partnerThere); yield return Fast(4); Cam(B(7.6f, 1.6f, 9.2f), B(9.9f, 1.15f, 11.8f), 58); yield return Still("1491b-quiet-drill"); float t0 = 0; bool beam = false; yield return Until(() => { t0 += Time.deltaTime; jobHeld = bankHeat > 0.55f || jobHeld && bankHeat > 0.1f; return bankLook > 0 && bankLook < 3.2f || bankWait; }, 60); if (bankLook > 0) { beam = true; Cam(B(3, 1.6f, 9.4f), B(9, 1.1f, 2), 72); yield return Still("1491c-quiet-flashlight"); }
                    yield return Until(() => { t0 += Time.deltaTime; jobHeld = bankHeat > 0.55f || jobHeld && bankHeat > 0.1f; return bankWait || jobAlarm; }, 160); jobHeld = false; Check("quiet: through the door", bankWait && !jobAlarm, t0.ToString("0") + " s of drilling, flashlight " + beam); bankPatrol = 200; yield return Fast(3);
                }
                else
                {
                    At(BankPerson("boss").transform.position + new Vector3(-1.4f, 0, -1.6f)); yield return Fast(0.4f); Check("disguise: can talk to her", jobButtonUp); scorePress?.Invoke(); yield return Fast(4.2f); yield return new WaitForSecondsRealtime(0.4f); yield return Still("1492b-disguise-question"); for (int q = 0; q < 3; q++) { Hud.CloseModal(); Answer(q, true); yield return Fast(2); } Hud.CloseModal(); Check("disguise: she opens it", bankWait); yield return Fast(3);
                }
                Cam(B(9.7f, 1.65f, 8.9f), B(9.4f, 1.1f, 14), 70); yield return Still("149" + way + "d-" + n + "-open"); int took = 0; foreach (var l in w.Loots) { if (l.Gone || l.Drawer || jobAlarm && scoreClock < 12) continue; At(l.From, Quaternion.LookRotation(Flat(l.At - l.From) + Vector3.forward * 1e-4f).eulerAngles.y); yield return null; jobHeld = true; yield return Until(() => l.Gone, 4); jobHeld = false; if (l.Gone) took++; yield return null; if (took == 3) { Cam(B(9.5f, 1.65f, 12.8f), B(9.0f, 1.1f, 18), 74); yield return Still("149" + way + "e-" + n + "-half-empty"); } }
                Check(n + ": filled the bags", way == 2 ? took == 5 : took >= 4, took + " bags, $" + jobBag.ToString("N0") + ", " + scoreClock.ToString("0") + " s left"); LeaveBiz(); yield return Fast(1); Check(n + ": out the door", job == JobPhase.Out, job + ", wanted " + Save.wanted); At(BankCurb() + side * new Vector3(2.0f, 0, 0)); yield return Fast(0.3f); var mine = MyCar; GetIn(); Check(n + ": in their car", InCar && crewRide, crewBot == null ? "no route" : crewBot.Line.Length.ToString("0") + " m"); yield return Until(() => !ScoreOn, 220); Check(n + ": got away", !ScoreOn && s.bag > 0 && !InCar && MyCar == mine, "bag $" + s.bag.ToString("N0") + ", wanted " + Save.wanted);
            }
            EnterBiz("bank"); yield return Fast(1); w = BankIn; Check("the shelves stay empty", w.Loots.TrueForAll(l => l.Gone)); LeaveBiz(); Application.logMessageReceived -= hook; Note(bad == 0 ? "ALL GOOD" : bad + " WRONG");

            void Hideout(bool go) { if (go) { ShopIn = SecretRoom; You.ResetAll(); You.Grid = SecretRoom.Grid; You.Place(SecretRoom.PlanTable.Stand, 0); Rig.EnterRoom(50); } else { ShopIn = null; You.ResetAll(); You.Grid = Home.Grid; At(site.Stand); Rig.Mode = CameraRig.View.Overview; } }
        }
    }
}
