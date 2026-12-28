using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "yachtjob" (1560-1599): the Lady Vesper by day and at night, walking every part of her, casing, and the job all three ways.
    public partial class Life
    {
        IEnumerator YachtShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "yachtjob-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "ok    " : "WRONG ") + what + (more != "" ? ": " + more : "")); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) { bad++; Note("ERROR " + msg + "\n" + trace); } }; Application.logMessageReceived += hook;
            IEnumerator Fast(float secs) { Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < secs * 30; i++) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
            IEnumerator Until(Func<bool> done, float secs) { Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < secs * 30 && !done(); i++) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
            IEnumerator Still(string name) { yield return null; Time.timeScale = 0; yield return snap(name, 0.3f); Time.timeScale = 1; }
            void Cam(Vector3 eye, Vector3 look, float fov = 60) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = look; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.06f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); }
            void At(Vector3 p, float yaw = 0) { You.ResetAll(); You.Place(p, yaw); } bool Way(Vector3 a, Vector3 b) { for (int i = 0; i <= 40; i++) if (!Town.Walkable(Vector3.Lerp(a, b, i / 40f))) return false; return true; }

            SetSpeed(1); Weather.Force = 0; Save.wanted = 0; Save.day = 40; Save.minute = 14 * 60; Save.money = 500000; Save.gunRoom = true; Save.scores.Clear(); Rig.Bounds = Town.CamBounds; if (InCar) { MyCar.Stop(); ExitCar(); }
            for (int i = 0; i < 3; i++) { var done = Score(i); done.told = 20; done.times = 1; done.doneDay = 30; } var s = Score(3); At(new Vector3(172, 0, -698)); yield return Fast(4);
            Cam(new Vector3(140, 1.7f, -700), VS(20, 1, 0), 40); yield return Still("1560-from-the-beach"); Cam(VS(-14, 0.6f, 11), VS(12, 1.2f, 0), 60); yield return Still("1561-stern-by-day"); Cam(VS(62, 1.5f, 14), VS(24, 1.5f, 0), 55); yield return Still("1562-bow");
            foreach (var (what, a, b) in new[] { ("up the stern steps", VS(-1.5f, 0, 0), VS(3, 0, 0)), ("along the side deck", VS(9, 0, -3.65f), VS(32, 0, -3.65f)), ("into the cabin", VS(30.5f, 0, -3.65f), VS(30.5f, 0, 1.0f)), ("to the safe", VS(30.5f, 0, 1.0f), VS(31.8f, 0, 2.2f)), ("aft deck into the salon", VS(9, 0, 0.8f), VS(14.6f, 0, 0.8f)), ("salon into the cabin", VS(20, 0, 1.0f), VS(26.5f, 0, 1.0f)), ("to the sea gate", VS(8.5f, 0, -1), VS(8.5f, 0, -3.9f)) }) Check("can walk " + what, Way(a, b)); Check("not through her side", !Way(VS(10, 0, 7), VS(10, 0, 0)));
            Save.minute = 22 * 60; yield return Fast(5); Check("the party's here", vesperFolk.Count == VesperSpots.Length, vesperFolk.Count + " people"); Cam(new Vector3(140, 1.7f, -700), VS(20, 1, 0), 40); yield return Still("1563-night-from-the-beach"); Cam(VS(1.8f, 1.7f, -1.0f), VS(9, 1.2f, 1), 72); yield return Still("1564-aft-deck"); Cam(VS(13.6f, 1.65f, 0.2f), VS(22, 1.1f, 1.4f), 74); yield return Still("1565-salon"); Cam(VS(11, 1.65f, -3.7f), VS(24, 1.3f, -3.6f), 62); yield return Still("1566-side-deck"); Cam(VS(30.6f, 1.65f, -2.2f), VS(26, 1.0f, 2.6f), 74); yield return Still("1567-cabin"); Cam(VS(30.6f, 1.6f, 1.6f), VS(33, 1.45f, 2.2f), 55); yield return Still("1568-the-painting");
            // Swimming up, and being thrown back in.
            At(VS(-10, 0, 2), 90); yield return Fast(1); Check("swimming beside her", You.Swim.Swimming); At(VS(-1.2f, 0, 0), 90); yield return Fast(0.5f); Check("standing on the platform", !You.Swim.Swimming && You.Look.Body != null, "feet at " + You.Look.Body.position.y.ToString("0.00")); At(VS(4, 0, 0)); yield return Until(() => !OnBoard(You.transform.position), 16); Check("strangers go over the side", !OnBoard(You.transform.position)); Check("you noticed the boat", s.told >= 0);
            foreach (int n in new[] { 0, 1, 2, 3, 4 }) { var at = VesperShot(n).at; At(n == 0 ? new Vector3(180, 0, -698) : n == 1 ? VS(-9, 0, 6) : n == 4 ? VS(29, 0, 13) : n == 2 ? new Vector3(at.x, 0, VS(0, 0, -6.2f).z) : VS(-1.5f, 0, -1)); if (n == 2) At(new Vector3(at.x < VS(6, 0, 0).x ? VS(-2, 0, 0).x : VS(3, 0, 0).x, 0, VS(0, 0, -3).z)); yield return null; at = VesperShot(n).at; Cam(You.transform.position + Vector3.up * 1.6f, at); yield return null; int seen = ShotInView(3); Check("can photograph " + BigScores[3].Shots[n], seen == n, "sees " + seen + ", " + (at - You.transform.position).magnitude.ToString("0") + " m"); snapBusy = 0; yield return SnapShot(3, n); yield return Fast(2.2f); }
            sc = 3; Hideout(true); s.approach = 1; yield return Fast(0.5f); OpenTable(); yield return Fast(0.6f); yield return Still("1569-plan"); PickWay(2); yield return Fast(0.3f); yield return Still("1570-plan-guest"); PlanDone(); Hideout(false);

            for (int way = 0; way < 3; way++)
            {
                string n = way == 0 ? "boarding" : way == 1 ? "swim" : "guest"; Save.wanted = 0; ClearCruisers(); ClearFoes(); Save.day += 9; Save.minute = 21 * 60 + 30; s.photos = 31; s.approach = way; s.driver = 0; s.partner = ScoreHand.Of(PartnerFor(way))[0]; s.planned = s.gear = true; s.bag = 0; VesperGone();
                At(new Vector3(168, 0, -690)); yield return Until(() => crewDriver != null && vesperFolk.Count == VesperSpots.Length, 12); Check(n + ": they're at the curb", crewDriver != null, VesperCurb().ToString()); if (crewDriver == null) continue; if (way == 0) { var side = Quaternion.Euler(0, Plan.WaitYaw, 0); Cam(VesperCurb() + side * new Vector3(5.5f, 1.8f, -4), VesperCurb() + side * new Vector3(0.6f, 0.8f, -0.5f)); yield return Still("1575-curb"); }
                StartJob(); yield return Fast(0.3f);
                if (way == 1) { At(VS(-1.5f, 0, -1), 90); yield return Fast(7); }
                else
                {
                    At(VesperBeach); yield return Fast(0.3f); Check(n + ": the tender's offered", jobButtonUp); if (way == 0) { Cam(new Vector3(164, 0.6f, -701), vesperRib.position + Vector3.up * 0.4f, 55); yield return Still("1576-tender"); }
                    scorePress?.Invoke(); yield return Until(() => vesperRide > 0.45f, 9); Check(n + ": riding", vesperRiding && !You.Swim.Swimming); Cam(vesperRib.position + new Vector3(-6, 2.2f, 5), vesperRib.position + Vector3.up * 0.8f, 55); if (way == 0) yield return Still("1577-riding"); yield return Until(() => !vesperRiding, 12); yield return Fast(1); Check(n + ": aboard", OnBoard(You.transform.position), You.transform.position.ToString());
                }
                At(VS(8.4f, 0, 0.2f), 60); yield return Fast(1.2f);
                if (way == 0) { Check("boarding: masks offered", jobButtonUp); scorePress?.Invoke(); yield return Fast(1.5f); Cam(VS(2.2f, 1.75f, -1.4f), VS(9.5f, 1.1f, 0.6f), 72); yield return Still("1580-hands-up"); At(VesperOwner.Body.transform.position + new Vector3(-1.2f, 0, 0.8f)); yield return Fast(0.3f); scorePress?.Invoke(); yield return Fast(0.3f); Check("boarding: he gives the numbers", vesperKnown); }
                if (way == 2) { At(VesperOwner.At + new Vector3(-1.4f, 0, 0.6f)); yield return Until(() => partnerThere, 14); Check("guest: Vale's busy", partnerThere, vesperLimit.ToString("0") + " s"); Cam(VS(6.4f, 1.6f, 0.8f), VesperOwner.At + new Vector3(0.3f, 1.2f, 0.4f), 50); yield return Still("1590-vale-talking"); yield return Until(() => vesperSteward.Body.transform.position.x < VS(15, 0, 0).x, 40); }
                At(VS(31.9f, 0, 2.2f), 90); yield return Until(() => vesperSwing >= 0.99f, 4); Check(n + ": the picture swings out", vesperSwing >= 0.99f); if (way == 1) { Cam(VS(31.5f, 1.62f, 1.9f), VS(32.7f, 1.45f, 2.2f), 60); yield return Still("1585-the-dial"); }
                if (way == 0) { jobHeld = true; yield return Until(() => vesperOpen, 4); jobHeld = false; } else { float t0 = 0; bool pause = false; yield return Until(() => { t0 += Time.deltaTime; if (pause) { pause = false; jobHeld = true; return vesperOpen; } if (jobHeld && Mathf.Abs(vesperSpin - vesperSweet) < 0.02f) { jobHeld = false; pause = true; } else jobHeld = true; return vesperOpen; }, 40); jobHeld = false; Check(n + ": three numbers", vesperOpen, t0.ToString("0") + " s"); }
                yield return Fast(1); Cam(VS(31.6f, 1.62f, 1.9f), VS(33, 1.4f, 2.2f), 58); yield return Still("158" + (way + 6) + "-" + n + "-safe-open"); for (int i = 0; i < 5; i++) { int had = vesperTook; jobHeld = true; yield return Until(() => vesperTook > had, 3); jobHeld = false; yield return null; }
                Check(n + ": emptied it", vesperTook == 5, "$" + jobBag.ToString("N0") + (jobAlarm ? ", alarm, " + scoreClock.ToString("0") + " s left" : ", nobody noticed"));
                At(VS(8.5f, 0, -3.6f), 180); yield return Fast(0.3f); Check(n + ": the jet ski's offered", jobButtonUp && scoreArt == "motor-boat"); scorePress?.Invoke(); yield return Fast(1); Check(n + ": on the water", InCar && boating && Town.BoatWater(MyCar.transform.position), MyCar.transform.position.ToString()); var p = MyCar.transform.position; Cam(p + new Vector3(-7, 2.4f, -5), p + Vector3.up * 0.6f, 60); if (way == 0) yield return Still("1594-jet-ski");
                MyCar.Stop(); MyCar.transform.position = craftHome[vesperSkiAt].at + new Vector3(0, 0, -11); yield return Until(() => !InCar, 3); Check(n + ": back on the dock", !InCar && !boating, You.transform.position.ToString()); At(VesperCurb() + Quaternion.Euler(0, Plan.WaitYaw, 0) * new Vector3(2, 0, 0)); yield return Fast(0.3f); if (way == 0) { Cam(VesperCurb() + Quaternion.Euler(0, Plan.WaitYaw, 0) * new Vector3(5.5f, 1.8f, -4), VesperCurb() + Vector3.up * 0.6f); yield return Still("1595-marina-curb"); }
                var mine = MyCar; GetIn(); Check(n + ": in their car", InCar && crewRide, crewBot == null ? "no route" : crewBot.Line.Length.ToString("0") + " m"); yield return Until(() => !ScoreOn, 220); Check(n + ": got away", !ScoreOn && s.bag > 0 && !InCar && MyCar == mine, "bag $" + s.bag.ToString("N0") + ", wanted " + Save.wanted);
            }
            Application.logMessageReceived -= hook; Note(bad == 0 ? "ALL GOOD" : bad + " WRONG");

            void Hideout(bool go) { if (go) { ShopIn = SecretRoom; You.ResetAll(); You.Grid = SecretRoom.Grid; You.Place(SecretRoom.PlanTable.Stand, 0); Rig.EnterRoom(50); } else { ShopIn = null; You.ResetAll(); You.Grid = Home.Grid; At(new Vector3(172, 0, -698)); Rig.Mode = CameraRig.View.Overview; } }
        }
    }
}
