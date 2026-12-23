using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace PocketPet
{
    /// The third part of the airport walk-through (OnlyShots "airlife", 930-949): the city train both ways,
    /// the control tower, the security line, the sounds, and the airfield after dark. airlife-report.txt
    /// says what worked.
    public partial class Life
    {
        IEnumerator AirLifeShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Mine(float yaw, float pitch) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = 5; Rig.Snap(); }
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "airlife-report.txt"), log.ToString()); }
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
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            SetSpeed(1); Save.minute = 14 * 60; Save.money = Mathf.Max(Save.money, 20000);
            foreach (var c in new[] { "pa_final", "pa_luggage", "pa_french", "chime", "takeoff", "cabin" }) Check("sound " + c + " is in the game", AirSounds.Clip(c) != null);

            // Downtown to the airport by train.
            float cash = Save.money;
            You.Place(PocketPet.Town.DownStationStand, 270); Cam(PocketPet.Town.DownStationStand + new Vector3(0, 2, 0), 250, 8, 16); yield return snap("930-downtown-station", 3f);
            EnterStation(1); Check("down on the downtown platform", Hall.In == cityTrain && cityTrain.City.Station == 1);
            Mine(60, 5); yield return snap("931-downtown-platform", 2f);
            var ride = cityTrain.City;
            for (int leg = 0; leg < 2; leg++)
            {
                int to = ride.Station == 0 ? 1 : 0;
                You.WalkTo(cityTrain.O + new Vector3(20, 0, 9));
                yield return Until(() => ride.Moving, 40); Check("on board and moving", ride.Moving && ride.Riding(You.transform.position));
                yield return Until(() => ride.Along > 420 && ride.Along < 540, 40);
                Mine(leg == 0 ? 0 : 60, 4); yield return snap(leg == 0 ? "932-train-window" : "937-train-night", 0.2f);
                float slow = 0, clock = 0; while (ride.Moving && clock < 90) { clock += Time.deltaTime; slow = Mathf.Max(slow, Time.unscaledDeltaTime); yield return null; }
                Check("stopped at " + (ride.Station == 0 ? "the airport" : "downtown") + ", longest pause " + (slow * 1000).ToString("0") + " ms", !ride.Moving && ride.Station == to);
                Note("train: " + Mem());
                yield return new WaitForSeconds(1);
                yield return Use(cityTrain.CityExit); yield return Until(() => Hall.In == null, 5);
                var stand = to == 0 ? PocketPet.Town.AirStationStand : PocketPet.Town.DownStationStand;
                Check("out on the street by the " + (to == 0 ? "airport" : "downtown") + " station", Hall.In == null && (You.transform.position - stand).magnitude < 3);
                if (leg == 1) break;
                yield return snap("933-airport-station-door", 1.5f);

                // The security line and the loudspeaker.
                Save.ticketTo = ""; Save.checkedIn = false; Save.cleared = false;
                yield return Until(() => airHome != null && !airHome.Unfinished, 40);
                EnterTerminal(airHome, airHome.LandsideIn, 0);
                AirSounds.Announce(); yield return new WaitForSeconds(1.5f);
                Check("the hall hums", AirSounds.Busy); Check("the loudspeaker talks", AirSounds.Speaking);
                yield return Use(airHome.Security); Mine(200, 12); yield return snap("934-security-line", 2f);

                // Up the tower from Concourse C.
                PlanConcourse(2); var c = Concourse(2); EnterTerminal(c, c.TowerDoor.Stand, 90);
                Mine(90, 4); yield return snap("935-tower-door", 1.5f);
                yield return Use(c.TowerDoor); yield return Until(() => Hall.In == towerCab && towerCab != null, 5);
                Check("up in the tower", towerCab != null && Hall.In == towerCab && Mathf.Abs(Hall.FootY - Workplace.CabY) < 0.1f);
                if (towerCab != null)
                {
                    Rig.Yaw = 190; Rig.Pitch = 10; Rig.Snap(); yield return snap("936-tower-day", 3f);
                    Note("tower: " + Mem() + ", next touchdown in " + (Town.Jets != null ? Town.Jets.NextTouchdown().ToString("0") : "?") + " s");
                    yield return Use(towerCab.CabGlass); Save.minute = 22 * 60;
                    Rig.Yaw = 200; Rig.Pitch = 10; Rig.Snap(); yield return snap("938-tower-night", 4f);
                    Rig.Yaw = 20; Rig.Snap(); yield return snap("939-tower-night-north", 1f);
                    yield return Use(towerCab.CabLift); yield return Until(() => towerCab == null, 5);
                    Check("back down in Concourse C", Hall.In != null && Hall.In.IsConcourse && Mathf.Abs(Hall.FootY) < 0.1f);
                }
                Save.minute = 22 * 60; LeaveTerminal();

                // The airfield after dark.
                float farWas = Rig.Cam.farClipPlane, fogA = RenderSettings.fogStartDistance, fogB = RenderSettings.fogEndDistance;
                Rig.Bounds = new Rect(-3000, -3000, 6000, 6000); Rig.MaxDistanceOverride = 900; Rig.Cam.farClipPlane = 2200; RenderSettings.fogStartDistance = 900; RenderSettings.fogEndDistance = 2000;
                Cam(new Vector3(300, 0, 1000), 30, 24, 380); yield return snap("940-airfield-night", 4f);
                Cam(new Vector3(300, 10, 690), 25, 18, 200); yield return snap("941-tent-roof-night", 2.5f);
                Cam(new Vector3(300, 2, 915), 60, 20, 95); yield return snap("942-gates-night", 2.5f);
                Rig.Cam.farClipPlane = farWas; RenderSettings.fogStartDistance = fogA; RenderSettings.fogEndDistance = fogB; Rig.MaxDistanceOverride = 0;
                You.Place(PocketPet.Town.AirStationStand, 270);
                EnterStation(0); ride = cityTrain.City; Check("back on the airport platform", Hall.In == cityTrain && ride.Station == 0);
            }
            Note("spent on fares and the tower: $" + (cash - Save.money));
            yield return snap("943-downtown-night", 2f);
            Note("done: " + Mem());
        }
    }
}
