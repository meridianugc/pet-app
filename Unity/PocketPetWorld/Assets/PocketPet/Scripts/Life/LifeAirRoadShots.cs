using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Screenshots and a test drive of the airport roads (OnlyShots "airroads", 820-849): every loop
    /// is driven for real, and air-report.txt says where the car bumped, got stuck or left its road.
    public partial class Life
    {
        IEnumerator AirRoadShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "air-report.txt"), log.ToString()); }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.minute = 13 * 60; Save.money = Mathf.Max(Save.money, 20000);
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            Rig.Bounds = new Rect(-3000, -3000, 6000, 6000);
            Rig.MaxDistanceOverride = 900;
            float farWas = Rig.Cam.farClipPlane, fogA = RenderSettings.fogStartDistance, fogB = RenderSettings.fogEndDistance;
            void Far(float far, float f0, float f1) { Rig.Cam.farClipPlane = far; RenderSettings.fogStartDistance = f0; RenderSettings.fogEndDistance = f1; }

            You.Place(Town.TerminalStand + new Vector3(0, 0, -6), 0);
            Far(2200, 900, 2000);
            Cam(new Vector3(290, 0, 650), 0, 62, 420);
            yield return snap("820-roads-from-above", 4f);
            Cam(new Vector3(230, 0, 600), 35, 28, 330);
            yield return snap("821-roads-angled", 2.5f);
            Cam(new Vector3(300, 6, 690), 0, 20, 150);
            yield return snap("822-terminal-both-sides", 2.5f);
            Far(700, 300, 650);
            Cam(new Vector3(246, 5, 690), 20, 14, 48);
            yield return snap("823-west-two-levels", 2.5f);
            Cam(new Vector3(354, 5, 690), -20, 14, 48);
            yield return snap("824-east-two-levels", 2.5f);
            Cam(new Vector3(270, 5, 545), 60, 16, 90);
            yield return snap("825-flyover", 2.5f);
            Cam(new Vector3(110, 5, 540), 60, 8, 34);
            yield return snap("826-blue-capybara", 2.5f);
            Cam(new Vector3(200, 6, 665), 330, 24, 80);
            yield return snap("827-west-garage", 2.5f);
            Cam(new Vector3(60, 0, 670), 30, 28, 110);
            yield return snap("828-economy-lot", 2.5f);
            Far(farWas, fogA, fogB);

            // The drives.
            yield return Drive("west-departures", 45, new[] { Town.AirIn, Town.AirWest, Town.AirDepartW }, Town.AirDepartW.Near(Town.DepartWestX, 700));
            Note("  at the departures curb: " + PocketPet.Town.AtDepartures(MyCar.transform.position, out _) + " y " + MyCar.transform.position.y.ToString("0.0"));
            ExitCar();
            yield return snap("831-valet-inside", 3f);
            Note("  valet: inCar " + InCar + " inside " + (airIn != null) + " car at " + MyCar.transform.position);
            LeaveTerminal();
            yield return snap("832-back-at-the-curb", 2.5f);
            Note("  out at " + You.transform.position + ", car " + (MyCar.transform.position - You.transform.position).magnitude.ToString("0.0") + " m away");

            yield return Drive("west-out", 175, new[] { Town.AirDepartW, Town.AirExitW, Town.AirOut, Town.AirReturn, Town.AirIn }, 260);
            yield return Drive("east-departures", 330, new[] { Town.AirIn, Town.AirDepartE, Town.AirOut }, 250);
            yield return Drive("east-arrivals", 60, new[] { Town.AirArriveE, Town.AirOut }, 60);
            yield return Drive("cell-lot", 20, new[] { Town.AirCell, Town.AirArriveE }, 120);
            yield return Drive("garage-exit", 1, new[] { Town.AirGarageE, Town.AirOut }, 60);

            // GPS from town.
            MyCar.Stop();
            MyCar.transform.SetPositionAndRotation(new Vector3(-150, 0, 477), Quaternion.Euler(0, 90, 0));
            SetWaypoint(new Vector3(300, 0, 612), "Airport");
            yield return snap("840-gps", 3f);
            OpenMap();
            yield return snap("841-map", 2.5f);
            Hud.CloseModal();
            Dash.ShotGas = -1;
            ExitCar();

            Save.minute = 21 * 60 + 30;
            Rig.Bounds = new Rect(-3000, -3000, 6000, 6000);
            Far(900, 400, 850);
            Cam(new Vector3(300, 6, 680), 330, 16, 130);
            yield return snap("845-night-terminal", 4f);
            Cam(new Vector3(110, 5, 540), 60, 6, 30);
            yield return snap("846-night-capybara", 2.5f);
            Far(farWas, fogA, fogB);
            Rig.MaxDistanceOverride = 0;

            // Drives the ways one after the other, from 'from' metres along the first to 'to' along the last.
            IEnumerator Drive(string name, float from, Way[] ways, float to)
            {
                if (!InCar) { You.ResetAll(); EnterCar(); }
                Hud.CloseModal();
                var a = ways[0].At(from); var d0 = ways[0].Dir(from);
                MyCar.Stop();
                MyCar.transform.SetPositionAndRotation(a, Quaternion.LookRotation(d0));
                Rig.Bounds = Town.CamBounds;
                Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
                int bumps = 0; float worst = 0, lowGap = 0, clock = 0, nextShot = 0; int shot = 0;
                void Bump(float v) { bumps++; Note("  bump " + v.ToString("0.0") + " at " + MyCar.transform.position); }
                MyCar.Bumped += Bump;
                Note(name);
                bool stuckOut = false;
                for (int i = 0; i < ways.Length && !stuckOut; i++)
                {
                    var w = ways[i]; bool last = i == ways.Length - 1;
                    float still = 0;
                    while (true)
                    {
                        var p = MyCar.transform.position; float s = w.Near(p.x, p.z);
                        if (last ? s >= to - 6 : s >= w.Len - 9 || (i + 1 < ways.Length && s > w.Len * 0.15f && Joined(ways[i + 1], p, w.Dir(s)))) break;
                        var aim = w.At(Mathf.Min(s + 9 + Mathf.Abs(MyCar.Speed) * 0.45f, w.Len));
                        Dash.ShotSteer = GarageTour.Steer(p, MyCar.transform.eulerAngles.y, aim);
                        float top = Mathf.Abs(Dash.ShotSteer) > 0.6f ? 8 : last && to - s < 40 ? 6 : 14;
                        Dash.ShotGas = MyCar.Speed < top ? 1 : 0;
                        var on = w.At(s); float off = new Vector2(on.x - p.x, on.z - p.z).magnitude;
                        if (off > worst) worst = off;
                        lowGap = Mathf.Max(lowGap, Mathf.Abs(on.y - p.y));
                        still = Mathf.Abs(MyCar.Speed) < 0.5f ? still + Time.deltaTime : 0; clock += Time.deltaTime;
                        if (still > 8 || clock > 150) { Note("  STUCK on " + w.Name + " at " + p + " s " + s.ToString("0")); stuckOut = true; break; }
                        if (clock > nextShot && shot < 6)
                        {
                            nextShot = clock + 7; shot++;
                            ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? "shots/830-" + name + "-" + shot + ".png" : Path.Combine(folder, "830-" + name + "-" + shot + ".png"));
                        }
                        yield return null;
                    }
                }
                Dash.ShotGas = 0; Dash.ShotSteer = 0;
                float w8 = 0;
                while (Mathf.Abs(MyCar.Speed) > 0.3f && w8 < 6) { w8 += Time.deltaTime; yield return null; }
                MyCar.Stop();
                MyCar.Bumped -= Bump;
                Note("  done " + !stuckOut + " in " + clock.ToString("0") + " s, bumps " + bumps + ", furthest from the middle " + worst.ToString("0.0") + ", height gap " + lowGap.ToString("0.0") + ", at " + MyCar.transform.position);
            }
            // Side by side with the start of the next way, going the same direction.
            bool Joined(Way n, Vector3 p, Vector3 dir)
            {
                float s = n.Near(p.x, p.z); var q = n.At(s);
                return s > 3 && s < 60 && Mathf.Abs(q.y - p.y) < 0.6f && new Vector2(q.x - p.x, q.z - p.z).magnitude < 6 && Vector3.Dot(n.Dir(s), dir) > 0.9f;
            }
        }
    }
}
