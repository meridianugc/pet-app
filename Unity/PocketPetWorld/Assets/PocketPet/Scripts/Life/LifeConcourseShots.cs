using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace PocketPet
{
    /// The second half of the airport walk-through (OnlyShots "hall" or "concourse", 877-899): the train
    /// to all three concourses, the moving walkways, the footbridge, the shops, and a real flight to
    /// Italia and home again. concourse-report.txt says what worked.
    public partial class Life
    {
        IEnumerator ConcourseShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Mine(float yaw, float pitch) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = 5; Rig.Snap(); }
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "concourse-report.txt"), log.ToString()); }
            string Mem() => (Profiler.GetTotalAllocatedMemoryLong() / 1048576) + " MB in use, " + (Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576) + " MB graphics";
            void Check(string what, bool ok) => Note((ok ? "ok    " : "FAIL  ") + what);
            IEnumerator Until(Func<bool> done, float limit) { float c = 0; while (!done() && c < limit) { c += Time.deltaTime; yield return null; } }
            IEnumerator Use(Thing t, int act = 0)
            {
                You.ResetAll(); You.Enqueue(t, t.Acts[act]);
                float w = 0; while (You.Current != null && w < 45) { w += Time.deltaTime; yield return null; }
                if (w >= 45) Note("  never finished: " + t.Title);
                You.ResetAll();
            }
            // Walk onto an escalator, by foot, and see where it leaves you.
            IEnumerator Well(bool down)
            {
                var w = Hall.In; var pad = down ? w.Stairs.Down : w.Stairs.Up;
                You.WalkTo(new Vector3(pad.center.x, 0, pad.center.y));
                yield return Until(() => garageRide, 40); bool on = garageRide;
                yield return Until(() => !garageRide, 20);
                Check((down ? "escalator down from " : "escalator up from ") + w.Id + " to " + (Hall.In != null ? Hall.In.Id : "nowhere"), on && Hall.In != w && Mathf.Abs(Hall.FootY) < 0.1f);
            }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            SetSpeed(1); Save.minute = 13 * 60; Save.money = Mathf.Max(Save.money, 20000); Save.needs[(int)Need.Hunger] = 40;
            float farWas = Rig.Cam.farClipPlane, fogA = RenderSettings.fogStartDistance, fogB = RenderSettings.fogEndDistance;

            // From the air: concourses, bridge, jets.
            Rig.Bounds = new Rect(-3000, -3000, 6000, 6000); Rig.MaxDistanceOverride = 900; Rig.FollowTarget = null;
            You.Place(Town.TerminalStand + new Vector3(0, 0, -20), 0); Rig.Cam.farClipPlane = 2200; RenderSettings.fogStartDistance = 900; RenderSettings.fogEndDistance = 2000;
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            Cam(new Vector3(300, 0, 960), 30, 30, 380); yield return snap("877-concourses-from-the-air", 4f);
            Cam(new Vector3(274, 12, 826), 90, 3, 90); yield return snap("878-bridge-over-the-taxiway", 2.5f);
            Cam(new Vector3(300, 2, 915), 60, 20, 95); yield return snap("879-jets-at-the-gates", 2.5f);
            Rig.Cam.farClipPlane = farWas; RenderSettings.fogStartDistance = fogA; RenderSettings.fogEndDistance = fogB; Rig.MaxDistanceOverride = 0;

            // Past security as a visitor, then the train to each concourse.
            Save.ticketTo = ""; Save.checkedIn = false; Save.cleared = false;
            EnterTerminal(airHome, airHome.LandsideIn, 0);
            yield return Use(airHome.Security);
            Check("visitor pass gets you past security", Save.cleared);
            You.Place(airHome.S + new Vector3(36, 0, 25.5f), 0); Mine(0, 6); yield return snap("880-train-escalator", 2f);
            Note("in the terminal: " + Mem());
            yield return Well(true);
            Mine(280, 6); yield return snap("881-train-platform", 1.5f);
            for (int stop = 1; stop <= 3; stop++)
            {
                You.WalkTo(airTrain.O + new Vector3(9.5f, 0, 8));
                yield return Until(() => airTrain.Train.Moving, 40);
                Check("on the train, doors shut and moving", airTrain.Train.Moving && airTrain.Train.Riding(You.transform.position));
                if (stop == 1) { Mine(60, 4); yield return snap("882-train-tunnel", 2.5f); }
                float slow = 0, clock = 0; while (airTrain.Train.Moving && clock < 30) { clock += Time.deltaTime; slow = Mathf.Max(slow, Time.unscaledDeltaTime); yield return null; }
                Check("stopped at " + "TABC"[airTrain.Train.Station] + ", longest pause on the way " + (slow * 1000).ToString("0") + " ms", airTrain.Train.Station == stop);
                yield return new WaitForSeconds(0.8f);
                yield return Well(false);
                var w = Hall.In; if (w == null || !w.IsConcourse) { Note("not in a concourse, stopping here"); yield break; }
                Mine(300, 0); yield return snap((880 + stop * 3) + "-concourse-" + "abc"[stop - 1], 2f);
                You.Place(w.O + new Vector3(30, 0, 12.5f), 0); Mine(200, 4); yield return snap((881 + stop * 3) + "-shops-" + "abc"[stop - 1], 1.5f);
                foreach (var (kind, t) in w.Shops) if (kind == "coffee" || kind == "spa" || kind == "candy" || kind == "burger") { yield return Use(t); break; }
                You.Place(w.O + new Vector3(12, 0, 14.4f), 90); float x0 = You.transform.position.x; You.ResetAll(); Mine(90, 6);
                if (stop < 3) yield return snap((882 + stop * 3) + "-walkway-" + "abc"[stop - 1], 2f); else yield return new WaitForSeconds(2);
                Check("moving walkway carried you " + (You.transform.position.x - x0).ToString("0.0") + " m", You.transform.position.x - x0 > 1);
                Note(w.Id + ": " + Mem());
                if (stop < 3) { You.Place(w.O + new Vector3(58, 0, 14.2f), 90); yield return Well(true); }
            }
            // Back to A on foot over the bridge.
            var a = Concourse(0);
            NowIn(airTrain); PlanConcourse(0); a = Concourse(0); EnterTerminal(a, a.BridgeDoorB.Stand, 90);
            yield return Use(a.BridgeDoorB); yield return Until(() => Hall.In == airBridge, 5);
            Check("out on the footbridge", Hall.In == airBridge);
            You.Place(airBridge.O + new Vector3(6, 0, 38), 270); Mine(270, 14); yield return snap("892-footbridge", 7f); Mine(180, 2); yield return snap("893-footbridge-along", 1f);
            yield return Use(airBridge.BridgeDoorA); yield return Until(() => Hall.In == airHall, 5);
            Check("over the bridge into the terminal", Hall.In == airHall);

            // A real flight there and back.
            foreach (var to in new[] { "italy", "" })
            {
                Save.cleared = false; BuyTicket(to, 1); CheckInNow(); Hud.CloseModal(); Save.cleared = true;
                string gate = MyGate; AtGate(Save.abroad, Save.ticketGate); Mine(You.transform.eulerAngles.y + 180, 4);
                yield return snap(to == "" ? "896-gate-abroad" : "894-your-gate", 2f);
                var here = Hall.In != null && Hall.In.IsConcourse ? pier : airIn;
                yield return Use(here.GatePods[Save.ticketGate % here.GatePods.Count]); yield return Until(() => boarded, 5);
                Check("boarded at " + gate, boarded);
                TakeOff(); Note("taking off: " + Mem());
                float slow = 0, clock = 0; while (flying && clock < 240) { clock += Time.unscaledDeltaTime; slow = Mathf.Max(slow, Time.unscaledDeltaTime); if (Hud.Busy) Hud.CloseModal(); yield return null; }
                Check("landed in " + clock.ToString("0") + " s, longest pause " + (slow * 1000).ToString("0") + " ms, now in " + (airIn != null ? airIn.Id : "nowhere"), !flying && arriving && (to == "" ? airIn == pier : airIn != null));
                Note("landed: " + Mem());
                yield return snap(to == "" ? "897-home-at-the-gate" : "895-landed-in-italia", 2f);
                if (to != "") { yield return Use(airIn.Passport); Check("passport stamped", !arriving); }
            }
            // Home: train back to the terminal and through passport control.
            var pierIn = Hall.In; You.Place(pierIn.O + new Vector3(58, 0, 14.2f), 90); yield return Well(true);
            for (int i = 0; i < 6 && airTrain.Train.Station != 0; i++) { You.WalkTo(airTrain.O + new Vector3(9.5f, 0, 8)); yield return Until(() => airTrain.Train.Moving, 40); yield return Until(() => !airTrain.Train.Moving, 30); yield return new WaitForSeconds(0.5f); }
            Check("rode back to the terminal", airTrain.Train.Station == 0);
            yield return Well(false); yield return snap("898-back-at-the-terminal", 1.5f);
            yield return Use(airHome.Passport); Check("through passport control, by the bags", !arriving && Hall.In == airHall);
            yield return Use(airHome.BagClaim); yield return snap("899-bags", 0.5f);
            LeaveTerminal(); Check("outside again", Hall.In == null);
            Note("done: " + Mem());
        }
    }
}
