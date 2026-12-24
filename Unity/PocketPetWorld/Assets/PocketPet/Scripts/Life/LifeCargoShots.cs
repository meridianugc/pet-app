using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test drive of the airport's cargo tunnel. OnlyShots "cargo" (944-959): the GPS from Cargo Road
    /// to the yard, the drive in and back out, leaning on both walls, getting out in the tunnel (no)
    /// and in the yard (yes), the trucks' round trip, and the same at night. cargo-report.txt.
    public partial class Life
    {
        IEnumerator CargoShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "cargo-report.txt"), log.ToString()); }
            void Check(string what, bool ok) => Note((ok ? "ok    " : "FAILED ") + what);
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1); Save.minute = 13 * 60;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            var T = Town;
            Rig.Bounds = new Rect(-3000, -3000, 6000, 6000);
            Rig.MaxDistanceOverride = 900; float farWas = Rig.Cam.farClipPlane, fogA = RenderSettings.fogStartDistance, fogB = RenderSettings.fogEndDistance;
            void Far(bool on) { Rig.Cam.farClipPlane = on ? 1600 : farWas; RenderSettings.fogStartDistance = on ? 700 : fogA; RenderSettings.fogEndDistance = on ? 1500 : fogB; }
            Far(true);
            Cam(new Vector3(660, 0, 1130), 200, 50, 300); yield return snap("944-tunnel-from-above", 4f);
            Cam(new Vector3(770, 0, 1240), 195, 22, 60); yield return snap("945-ramp-off-cargo-road", 2f);
            Cam(new Vector3(566, 1, 1015), 40, 24, 62); yield return snap("946-cargo-yard", 2f);
            Cam(new Vector3(819, -1, Town.NorthZ - 4), 0, 14, 70); yield return snap("943-river-goes-under", 2f);
            Far(false); Rig.MaxDistanceOverride = 0;

            // GPS from Cargo Road.
            Put(new Vector3(820, 0.05f, CargoTunnel.RoadZ + 2.3f), 270);
            SetWaypoint(new Vector3(560, 0, 1010), "Sky Cargo");
            yield return snap("947-gps-to-the-yard", 3f);
            int inside = 0; foreach (var p in routeRaw) if (CargoTunnel.Find(p.x, p.z, out float rs, out _) && rs > 20) inside++;
            Check("the GPS goes through the tunnel (" + inside + " corners in it)", inside > 5);

            yield return Drive("in", T.CargoIn, 0, "948-in", true);
            Check("came up into the yard", MyCar.transform.position.y > -0.2f && MyCar.transform.position.x < CargoTunnel.YardX + 4);
            // Into the yard, and out of the car by the docks.
            MyCar.Stop(); Put(new Vector3(556, 0.05f, 1015), 180);
            yield return null; ExitCar(); Check("got out in the yard", !InCar);
            yield return new WaitForSeconds(1.5f);
            Rig.Yaw = 60; Rig.Snap(); yield return snap("951-on-foot-by-the-docks", 2f);
            Check("you can walk in the yard", T.Walkable(new Vector3(556, 0, 1000))); Check("not into the ramp", !T.Walkable(new Vector3(600, 0, 1056))); Check("not out onto the taxiway", !T.Walkable(new Vector3(560, 0, 1075)));
            EnterCar(); yield return new WaitForSeconds(1);
            yield return Drive("out", T.CargoOut, 0, "952-out", false);
            Check("came out on Cargo Road", MyCar.transform.position.y > -0.2f && MyCar.transform.position.z > 1275);

            // Leaning on each wall the whole way.
            yield return Drive("in, along the right wall", T.CargoIn, 2.6f, null, false);
            yield return Drive("in, along the left wall", T.CargoIn, -8, null, false);

            // The trucks, for three minutes, seen from the yard.
            var trucks = new List<Car>(); foreach (var w in T.AirRoot.GetComponents<WayTraffic>()) if (w.Cargo) trucks.AddRange(w.Trucks);
            Check("six trucks", trucks.Count == 6);
            MyCar.Stop(); Put(new Vector3(552, 0.05f, 975), 0);
            if (trucks.Count > 0)
            {
                var from = new Vector3[trucks.Count]; var gone = new float[trucks.Count]; var low = new float[trucks.Count]; var last = new Vector3[trucks.Count]; float jump = 0, clash = 999;
                for (int i = 0; i < trucks.Count; i++) { last[i] = from[i] = trucks[i].transform.position; }
                float end = Time.time + 100; bool shot = false;
                while (Time.time < end)
                {
                    for (int i = 0; i < trucks.Count; i++)
                    {
                        var p = trucks[i].transform.position; float d = (p - last[i]).magnitude; gone[i] += d; jump = Mathf.Max(jump, d - Mathf.Abs(trucks[i].Speed) * Time.deltaTime); last[i] = p; low[i] = Mathf.Min(low[i], p.y);
                        for (int j = 0; j < i; j++) clash = Mathf.Min(clash, (p - trucks[j].transform.position).magnitude);
                        if (!shot && T != null && CargoTunnel.Yard.Contains(new Vector2(p.x, p.z)) && p.x > 560) { shot = true; Rig.Mode = CameraRig.View.Overview; Rig.Focus = p; Rig.Yaw = 40; Rig.Pitch = 16; Rig.Distance = 24; Rig.Snap(); yield return snap("954-truck-at-the-docks", 0.6f); for (int n = 0; n < trucks.Count; n++) last[n] = trucks[n].transform.position; }
                    }
                    yield return null;
                }
                for (int i = 0; i < trucks.Count; i++) Note("  truck " + i + " drove " + gone[i].ToString("0") + " m, lowest " + low[i].ToString("0.0") + ", now at " + last[i]);
                Note("  biggest jump " + jump.ToString("0.0") + " m, closest two trucks " + clash.ToString("0.0") + " m");
                Check("a truck came to the docks", shot);
                // Ride behind one that's down in the tunnel.
                Car deep = null; float give = Time.time + 60; while (deep == null && Time.time < give) { foreach (var c in trucks) if (c.transform.position.y < -6) deep = c; yield return null; }
                Check("a truck in the tunnel", deep != null);
                if (deep != null) { var back = deep.transform.position - deep.transform.forward * 11; Put(back, deep.transform.eulerAngles.y); yield return snap("955-behind-a-truck", 1f); }
            }

            // Night.
            Save.minute = 22 * 60; MyCar.SetLights(true);
            Put(CargoTunnel.At(60, 2.6f), 180); yield return snap("956-ramp-at-night", 4f);
            Put(CargoTunnel.At(170, 2.6f), 180); yield return snap("957-tunnel-at-night", 2f);
            Put(new Vector3(556, 0.05f, 1030), 200); yield return snap("958-yard-at-night", 2f);
            ClearWaypoint(false); ExitCar();
            Note("done");

            void Put(Vector3 at, float yaw)
            {
                if (!InCar) { You.ResetAll(); EnterCar(); }
                Hud.CloseModal(); MyCar.Fuel = 100; MyCar.Stop();
                MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
                Rig.Bounds = Town.CamBounds; Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
            }

            IEnumerator Drive(string name, Way w, float lean, string pics, bool stopInside)
            {
                var d0 = w.Dir(1); Put(w.At(1) + Vector3.up * 0.05f, Quaternion.LookRotation(d0).eulerAngles.y);
                int bumps = 0; float gap = 0, off = 0, clock = 0, still = 0, camOut = 0; int shot = 0; bool stuck = false, tried = !stopInside;
                void Bump(float v) { bumps++; if (bumps < 6) Note("  bump " + v.ToString("0.0") + " at " + MyCar.transform.position); }
                MyCar.Bumped += Bump;
                while (true)
                {
                    var p = MyCar.transform.position; float s = w.Near(p.x, p.z); if (s > w.Len - 9) break;
                    float a = Mathf.Min(s + 9 + Mathf.Abs(MyCar.Speed) * 0.45f, w.Len); var aim = w.At(a) + Way.Right(w.Dir(a)) * (s > 30 && s < w.Len - 60 ? lean : 0);
                    Dash.ShotSteer = GarageTour.Steer(p, MyCar.transform.eulerAngles.y, aim);
                    Dash.ShotGas = MyCar.Speed < (s > w.Len - 60 ? 5 : Mathf.Abs(Dash.ShotSteer) > 0.6f ? 9 : 15) ? 1 : 0;
                    var on = w.At(s); gap = Mathf.Max(gap, Mathf.Abs(on.y - p.y)); if (CargoTunnel.Find(p.x, p.z, out _, out float lat)) off = Mathf.Max(off, Mathf.Abs(lat));
                    var c = Rig.Cam.transform.position; if (CargoTunnel.In(p) && CargoTunnel.Find(c.x, c.z, out float cs, out float cl)) camOut = Mathf.Max(camOut, Mathf.Max(Mathf.Abs(cl) - CargoTunnel.Wall, CargoTunnel.Roofed(cs) ? c.y - CargoTunnel.Floor(cs) - CargoTunnel.Clear : -1));
                    still = Mathf.Abs(MyCar.Speed) < 0.5f ? still + Time.deltaTime : 0; clock += Time.deltaTime;
                    if (still > 8 || clock > 150) { stuck = true; Note("  STUCK at " + p); break; }
                    if (pics != null && shot < 3 && s > new[] { 55f, 170f, 330f }[shot]) { ScreenCapture.CaptureScreenshot(Path.Combine(folder, pics + "-" + (shot + 1) + ".png")); shot++; }
                    if (!tried && s > 200)
                    {
                        tried = true; Dash.ShotGas = 0; Dash.ShotSteer = 0; MyCar.Stop(); yield return null; ExitCar(); Check("no getting out in the tunnel", InCar);
                        yield return snap("949-stopped-under-the-runway", 1f); if (!InCar) EnterCar(); Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; still = 0;
                    }
                    yield return null;
                }
                Dash.ShotGas = 0; Dash.ShotSteer = 0; MyCar.Stop(); float w8 = 0; while (Mathf.Abs(MyCar.Speed) > 0.3f && w8 < 5) { w8 += Time.deltaTime; yield return null; }
                Dash.ShotGas = -1; MyCar.Bumped -= Bump;
                Check(name + ": " + clock.ToString("0") + " s, bumps " + bumps + ", height gap " + gap.ToString("0.00") + ", widest " + off.ToString("0.0") + ", camera past a wall by " + camOut.ToString("0.0"), !stuck && gap < 0.8f && off < CargoTunnel.Half && camOut <= 0.05f && (lean != 0 || bumps == 0));
            }
        }
    }
}
