using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "galajob" (1800-1849): the palazzo in Aurelia, the ballroom, the paintings, casing it, the model on the table, and
    /// the job in masks, in the dark and with four forgeries.
    public partial class Life
    {
        IEnumerator GalaShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "galajob-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "ok    " : "WRONG ") + what + (more != "" ? ": " + more : "")); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) { bad++; Note("ERROR " + msg + "\n" + trace); } }; Application.logMessageReceived += hook;
            IEnumerator Fast(float secs) { Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < secs * 30; i++) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
            IEnumerator Until(Func<bool> done, float secs) { Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < secs * 30 && !done(); i++) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
            IEnumerator Still(string name) { yield return null; Time.timeScale = 0; yield return snap(name, 0.3f); Time.timeScale = 1; }
            void Cam(Vector3 eye, Vector3 look, float fov = 60) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = look; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.06f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); }
            Workplace w = null; Vector3 B(float x, float y, float z) => w.P0(x, y, z); void At(Vector3 p, float yaw = 0) { You.ResetAll(); You.Place(p, yaw); }

            SetSpeed(1); Save.wanted = 0; Save.day = 40; Save.minute = 21 * 60; Save.money = 900000; Save.gunRoom = true; Save.career = null; Save.scores.Clear(); Rig.Bounds = Town.CamBounds; if (InCar) { MyCar.Stop(); ExitCar(); }
            for (int i = 0; i < 5; i++) { var done = Score(i); done.told = 20; done.times = 1; done.doneDay = 30; } var s = Score(5); Check("it's the next one you'd hear about", NextTip() == 5, NextTip().ToString());
            // The table first, while you're still at home, then the flight.
            s.told = 40; s.photos = 31; sc = 5; Hideout(true); s.approach = 2; yield return Fast(0.5f); OpenTable(); yield return Fast(0.8f); yield return Still("1800-plan"); PickWay(1); yield return Fast(0.3f); yield return Still("1801-plan-dark"); PlanDone(); Hideout(false); s.photos = 0; s.planned = false;
            yield return Fast(0.4f); WayTo(BigScores[5], GalaDoor, "The Fontana gala"); yield return Fast(0.3f); Check("the way there starts with a flight", (Save.trip ?? "").StartsWith("italy")); Hud.CloseModal(); Save.trip = "";
            var land = LandOf("italy"); if (!land.Built) yield return BuildLand(land, null); Abroad.Here = land; Save.abroad = "italy"; land.Root.gameObject.SetActive(true); Rig.Bounds = Town.CamBounds; var stand = GalaDoor;
            IEnumerator Streets(Vector3 at) { yield return null; Abroad.Stream(at, true); PocketPet.Town.EuroRush = true; for (int i = 0; i < 400; i++) { PocketPet.Town.EuroTick(land, at, false); if (!PocketPet.Town.EuroBusy) break; if (i % 4 == 3) yield return null; } PocketPet.Town.EuroRush = false; }
            At(stand + Vector3.back * 14); yield return Streets(stand); yield return Fast(0.5f); Check("you can stand at the door", Town.Walkable(stand)); Cam(stand + new Vector3(-6, 1.7f, -15), stand + new Vector3(0.6f, 3.4f, 1), 58); yield return Still("1802-palazzo"); Cam(stand + new Vector3(1.6f, 1.65f, -4.6f), stand + new Vector3(-0.2f, 2.6f, 1.4f), 72); yield return Still("1803-porch");
            Save.minute = 12 * 60; Check("shut by day", !GalaHours); Save.minute = 21 * 60; At(stand + Vector3.back * 5); yield return Until(() => galaRoom != null && !galaRoom.Unfinished, 30); Check("the hall is ready before you get to the door", galaRoom != null && !galaRoom.Unfinished);
            { var at = GalaShot(0).at; At(stand + Vector3.back * 12); Cam(You.transform.position + Vector3.up * 1.6f, at); yield return null; int seen = ShotInView(5); Check("can photograph the palazzo", seen == 0, "sees " + seen); snapBusy = 0; yield return SnapShot(5, 0); yield return Fast(2.5f); }
            EnterGala(); yield return Fast(1.2f); w = GalaIn; Check("in the ballroom", w != null); if (w == null) yield break; Check("the trio is playing", galaMusic != null && galaMusic.clip != null);
            Cam(B(1.6f, 1.7f, 2.8f), B(12, 1.6f, 11.5f), 74); yield return Still("1804-ballroom"); Cam(B(3.2f, 1.7f, 9.4f), B(9, 1.0f, 10.4f), 66); yield return Still("1805-waltz"); Cam(B(9.6f, 1.7f, 14.4f), B(9.2f, 1.0f, 18.2f), 66); yield return Still("1806-trio"); Cam(B(13.6f, 1.7f, 4.6f), B(14.6f, 1.1f, 0.8f), 66); yield return Still("1807-bar"); Cam(B(14.2f, 1.7f, 10.2f), B(25, 1.6f, 10), 60); yield return Still("1808-gate"); Cam(B(9, 1.6f, 6.4f), B(9, 5.4f, 11.2f), 78); yield return Still("1809-ceiling");
            Cam(B(22.6f, 1.7f, 10), B(25.8f, 1.75f, 10), 56); yield return Still("1810-la-sognatrice"); Cam(B(19.6f, 1.7f, 12.6f), B(23.6f, 1.5f, 3.2f), 74); yield return Still("1811-gallery"); Cam(B(20.4f, 1.7f, 8.4f), B(23.4f, 1.6f, 18.6f), 74); yield return Still("1812-gallery-north"); Cam(B(21.6f, 1.55f, 6.3f), B(21.6f, 1.22f, 5.4f), 44); yield return Still("1813-egg"); Cam(B(19.9f, 1.6f, 14.8f), B(21.6f, 1.5f, 14.8f), 44); yield return Still("1814-head");
            int k = 0; foreach (var l in w.Loots) if (k < 7) { var out1 = Flat(l.From - l.At).normalized; Cam(l.At + out1 * 1.7f, l.At, 52); yield return Still("1815" + (char)('a' + k++) + "-painting"); }
            Cam(B(1.9f, 1.6f, 15.6f), B(0.2f, 1.5f, 16.5f), 56); yield return Still("1816-fuse-box"); At(B(16.6f, 0, 10), 90); yield return Fast(1.5f); Check("the gate stays shut for guests", galaSwing == 0);
            foreach (int n in new[] { 1, 2, 3, 4 }) { var (at, _) = GalaShot(n); At(n == 1 ? B(16.6f, 0, 10.2f) : n == 2 ? B(13.6f, 0, 9) : n == 3 ? B(2.6f, 0, 15.6f) : at + new Vector3(-0.4f, -1.45f, -2)); yield return null; Cam(You.transform.position + Vector3.up * 1.6f, at); yield return null; int seen = ShotInView(5); Check("can photograph " + BigScores[5].Shots[n], seen == n, "sees " + seen); snapBusy = 0; yield return SnapShot(5, n); yield return Fast(2.5f); }
            LeaveGala(); yield return Fast(0.5f); Check("out on the piazza", GalaIn == null && Flat(You.transform.position - stand).magnitude < 3);

            var date = townies.Count > 0 ? townies[0] : null; if (date != null) { date.B.dating = true; date.B.romance = 40; }
            for (int way = 0; way < 3; way++)
            {
                string n = way == 0 ? "masks" : way == 1 ? "dark" : "swap"; Save.wanted = 0; ClearCruisers(); ClearFoes(); Save.day += 9; Save.minute = 20 * 60 + 30; Save.money = 500000; s.photos = 31; s.approach = way; s.driver = 0; s.partner = ScoreHand.Of(PartnerFor(way))[0]; s.planned = s.gear = true; s.bag = 0; sc = 5;
                At(stand + Vector3.back * 6); yield return Until(() => crewDriver != null, 8); var curbAt = GalaCurb(); float curb = Flat(curbAt - stand).magnitude; Check(n + ": they're at the curb", crewDriver != null && curb < 60 && Town.OnRoad(curbAt), curb.ToString("0") + " m from the door"); if (crewDriver == null) continue;
                if (date != null) Check(n + ": your date came", galaWithTownie && crewPartner.name.Contains(date.P.First) || crewPartner != null && galaWithTownie, crewPartner.name); var side = Quaternion.Euler(0, Plan.WaitYaw, 0); Cam(curbAt + side * new Vector3(5.5f, 1.8f, -4), curbAt + side * new Vector3(0.6f, 0.8f, -0.5f)); yield return Still("182" + way + "a-" + n + "-curb"); StartJob();
                At(stand + Vector3.back * 5, 0); yield return Fast(4); if (way == 0) { Cam(stand + new Vector3(1.4f, 1.6f, -9), You.transform.position + new Vector3(0.3f, 1.1f, 0), 50); yield return Still("1820b-arm-in-arm"); } EnterGala(); yield return Fast(1.5f); w = GalaIn; if (w == null) { Check(n + ": inside", false); continue; }
                if (way == 0)
                {
                    At(B(12.6f, 0, 9.6f), 90); yield return Fast(2); Check("masks: the mask button's there", jobButtonUp); scorePress?.Invoke(); yield return Fast(0.8f); Check("masks: everybody knows", jobAlarm && galaMasks.Count == 2, galaMasks.Count + " masks"); Cam(crewPartner.transform.position + crewPartner.transform.forward * 1.1f + Vector3.up * 1.62f, crewPartner.transform.position + Vector3.up * 1.58f, 42); yield return Still("1820c-mask"); Cam(B(12.2f, 1.7f, 6.4f), B(6, 1.0f, 10.5f), 70); yield return Still("1820d-panic");
                    var cap = w.People["captain"]; At(cap.transform.position + Vector3.left * 1.0f, 90); yield return null; jobHeld = true; yield return Until(() => galaKey, 4); jobHeld = false; Check("masks: the captain's key", galaKey);
                }
                if (way == 1)
                {
                    At(B(2.2f, 0, 15.4f), 270); yield return Fast(1.4f); if (jobButtonUp) scorePress(); yield return Until(() => partnerThere, 8); Check("dark: your date's at the fuse box", partnerThere); Cam(B(3.4f, 1.65f, 14.4f), B(0.8f, 1.2f, 16.5f), 58); yield return Still("1821b-fuse-box"); At(B(15.2f, 0, 10.6f), 90); yield return Fast(0.4f); Check("dark: the switch is offered", jobButtonUp && scoreArt == "light-bulb", scoreArt); scorePress?.Invoke(); yield return Fast(1.2f); Check("dark: out they go", galaDark > 20 && galaGate, galaDark.ToString("0") + " s"); Cam(B(6, 1.7f, 6), B(16, 1.4f, 11), 72); yield return Still("1821c-dark-ballroom"); Cam(B(17.2f, 1.7f, 10), B(22.6f, 1.2f, 11), 74); yield return Still("1821d-dark-gallery");
                }
                if (way == 2)
                {
                    At(B(12.6f, 0, 10), 270); yield return Fast(1); Check("swap: the waltz is offered", jobButtonUp && scoreArt == "mirror-ball", scoreArt); scorePress?.Invoke(); yield return Fast(4); Cam(B(5.4f, 1.7f, 5.4f), You.transform.position + Vector3.up * 1.1f, 46); yield return Still("1822b-your-waltz"); Rig.Cam.transform.position = You.transform.position + Quaternion.Euler(0, You.transform.eulerAngles.y + 80, 0) * new Vector3(0, 1.6f, 1.9f); Cam(Rig.Cam.transform.position, You.transform.position + Vector3.up * 1.15f, 54); yield return Still("1822c-hold"); yield return Until(() => galaDance <= 0, 24); Check("swap: they've got the key", galaKey);
                    var cap = w.People["captain"]; At(cap.transform.position + new Vector3(-1.9f, 0, -0.6f), 60); yield return Fast(0.6f); Check("swap: somebody to talk to", jobButtonUp && scoreArt == "speech-balloon", scoreArt); scorePress?.Invoke(); yield return Until(() => partnerThere, 5); Check("swap: the captain's listening", galaTalk > 60 && partnerThere, galaTalk.ToString("0") + " s"); Cam(B(13.6f, 1.65f, 6.2f), cap.transform.position + Vector3.up * 1.2f, 50); yield return Still("1822d-captain");
                }
                At(B(16.6f, 0, 10), 90); yield return Until(() => galaSwing > 0.95f, 5); Check(n + ": the gate's open", galaSwing > 0.95f); Cam(B(14.4f, 1.65f, 10.4f), B(24, 1.4f, 10), 62); yield return Still("182" + way + "e-" + n + "-gate"); int took = 0;
                foreach (var l in w.Loots)
                {
                    if (l.Gone || bankMay <= 0 || jobAlarm && scoreClock < 8 || way == 1 && galaDark < 6 || way == 2 && galaTalk < 6) continue;
                    if (way > 0 && !jobAlarm) yield return Until(() => { var g = galaGuard?.Body; if (g == null) return true; bool clear = Vector3.Angle(g.transform.forward, Flat(l.From - g.transform.position)) > 60 && Flat(l.From - g.transform.position).magnitude > 1.5f; At(clear ? l.From : B(16.6f, 0, 10)); return clear; }, 12);
                    At(l.From, Quaternion.LookRotation(Flat(l.At - l.From) + Vector3.forward * 1e-4f).eulerAngles.y); yield return null; jobHeld = true; yield return Until(() => l.Gone, 3); jobHeld = false; if (l.Gone) { took++; if (way == 2) Check("swap: a copy hangs in its place", l.Thing.activeSelf); } yield return null; if (took == 1) { Cam(l.From + Flat(l.From - l.At).normalized * 0.6f + Vector3.up * 1.65f, l.At, 58); yield return Still("182" + way + "f-" + n + "-taken"); }
                }
                Check(n + ": the paintings", took >= (way == 1 ? 2 : 3), took + ", $" + jobBag.ToString("N0") + (jobAlarm ? ", alarm, " + scoreClock.ToString("0") + " s left" : ", nobody noticed")); At(B(14.4f, 0, 10), 270);
                if (way == 1 && !jobAlarm) { yield return Until(() => galaDark <= 0, 60); yield return Fast(1); Cam(B(12.4f, 1.7f, 12), B(20, 1.6f, 9.6f), 66); yield return Still("1821g-lights-back"); Check("dark: the lights are back and nobody's shouting", !jobAlarm && galaCheck > 0); }
                LeaveGala(); yield return Fast(1); Check(n + ": out", job == JobPhase.Out, job + ", wanted " + Save.wanted + ", police " + cruisers.Count); At(curbAt + side * new Vector3(2.0f, 0, 0)); yield return Fast(0.3f); var mine = MyCar; GetIn(); Check(n + ": in their car", InCar && crewRide, crewBot == null ? "no route" : crewBot.Line.Length.ToString("0") + " m"); yield return Fast(6); if (InCar) { var c = MyCar.transform; Cam(c.position - c.forward * 7 + Vector3.up * 2.6f, c.position + c.forward * 6 + Vector3.up, 62); yield return Still("182" + way + "h-" + n + "-drive"); }
                float love = date != null ? date.B.romance : 0; yield return Until(() => !ScoreOn, 220); Check(n + ": got away", !ScoreOn && s.bag > 0 && !InCar && MyCar == mine, "bag $" + s.bag.ToString("N0") + ", wanted " + Save.wanted); if (date != null) Check(n + ": they loved it", date.B.romance > love || love >= 100, love + " to " + date.B.romance); Check(n + ": masks are off", galaMasks.Count == 0);
            }
            Application.logMessageReceived -= hook; Note(bad == 0 ? "ALL GOOD" : bad + " WRONG");

            void Hideout(bool go) { if (go) { ShopIn = SecretRoom; You.ResetAll(); You.Grid = SecretRoom.Grid; You.Place(SecretRoom.PlanTable.Stand, 0); Rig.EnterRoom(50); } else { ShopIn = null; You.ResetAll(); You.Grid = Home.Grid; At(PoliceStand); Rig.Mode = CameraRig.View.Overview; } }
        }
    }
}
