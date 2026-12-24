using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "routeline": drives to waypoints across town (a street hop, I-10's double deck, the
    /// beltway, I-10 West to Pinecrest, the airport curves) following the blue line itself, and checks
    /// the line every quarter second: no steps up or down along it, it sits on your own level near the
    /// car, it never starts out backwards, and it doesn't keep re-routing. Report: routeline-report.txt.
    public partial class Life
    {
        int routeSets;   // how many times the line was rebuilt (counted for this tour)

        IEnumerator RouteLineShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "routeline-report.txt"), log.ToString()); }
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.day = 8; Save.minute = 13 * 60; Save.money = 50000; Save.wanted = 0;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            CameraRig.ThirdPerson = true;
            yield return new WaitForSecondsRealtime(3f);
            EnterCar(); Hud.CloseModal();
            Time.captureDeltaTime = 1 / 30f;
            Vector3 Pin(string has, Vector3 fallback) => Town.Pins.Where(p => p.label.Contains(has)).Select(p => new Vector3(p.at.x, 0, p.at.y)).DefaultIfEmpty(fallback).First();

            var trips = new List<(string name, Vector3 from, float yaw, Vector3 to, float secs)>
            {
                ("street: home to Fresh Basket", new Vector3(20, 0, -12.1f - 1.9f), 270, new Vector3(-24, 0, -50.5f), 30),
                ("Maple City to Silver Bay (I-10 decks)", new Vector3(470, 0, -106.5f), 90, new Vector3(1200, 0, -140), 80),
                ("home to the airport (I-35 curve, terminal loops)", new Vector3(40, 0, -60), 0, Pin("Airport", new Vector3(300, 0, 612)), 80),
                ("Silver Bay to Palm Shores (beltway)", new Vector3(1200, 0, -140), 180, Pin("Pier", new Vector3(900, 0, 700)), 80),
                ("Maple City to Pinecrest (I-10 West, tunnel)", new Vector3(400, 0, -112), 270, new Vector3(Mtn.East - 700, 0, -112), 90),
                ("Eastgate to home (stack)", new Vector3(1700, 0, 230), 180, new Vector3(7, 0, 5), 90),
            };
            int shot = 0, mask = Rig.Cam.cullingMask, frame = 0;
            foreach (var (name, from, yaw, to, secs) in trips)
            {
                MyCar.Stop();
                var start = from; start.y = Town.GroundY(start.x, start.z, 0) + 0.05f;
                MyCar.transform.SetPositionAndRotation(start, Quaternion.Euler(0, yaw, 0));
                Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
                yield return new WaitForSecondsRealtime(0.5f);
                routeSets = 0;
                SetWaypoint(to, name);
                yield return null; yield return null;
                Note("---- " + name + $": {PathLength(routeRaw):0} m, {routeRaw.Count} corners");
                int steps = 0, back = 0, offLevel = 0, samples = 0, snaps = 0; float worstStep = 0, worstLevel = 0, clock = 0, still = 0, best = 1e9f;
                string worstAt = "";
                while (waypoint != null && clock < secs)
                {
                    var p = MyCar.transform.position;
                    // Drive along the line itself.
                    if (routeRaw.Count >= 2)
                    {
                        int k = 1;
                        float ahead = 14 + Mathf.Abs(MyCar.Speed) * 0.3f, acc = 0;
                        var aim = routeRaw[routeRaw.Count - 1];
                        var cur = Flat(p);
                        for (k = 1; k < routeRaw.Count; k++)
                        {
                            float l = (routeRaw[k] - cur).magnitude;
                            if (acc + l >= ahead) { aim = Vector3.Lerp(cur, routeRaw[k], (ahead - acc) / Mathf.Max(l, 0.01f)); break; }
                            acc += l; cur = routeRaw[k];
                        }
                        aim.y = p.y;
                        Dash.ShotSteer = GarageTour.Steer(p, MyCar.transform.eulerAngles.y, aim);
                        float top = Mathf.Abs(Dash.ShotSteer) > 0.5f ? 9 : 24;
                        Dash.ShotGas = MyCar.Speed < top ? 1 : 0; Dash.ShotBrake = MyCar.Speed > top + 2;
                    }
                    MyCar.Fuel = 100; Save.wanted = 0;
                    // Drawing is slow on the test machine: one frame in 20 keeps the world loading around us.
                    Rig.Cam.cullingMask = frame++ % 20 == 0 ? mask : 0;
                    float dt = Time.deltaTime; clock += dt;
                    float left = (Flat(waypoint.Value) - Flat(p)).magnitude;
                    if (left < best - 2) { best = left; still = 0; } else still += dt;
                    if (still > 6 && routeRaw.Count >= 2)
                    {
                        // Stuck: hop a bit along the line, as if driven there.
                        still = 0; best = 1e9f;
                        var a = routeRaw[0]; var b = routeRaw[Mathf.Min(2, routeRaw.Count - 1)];
                        var put = Vector3.MoveTowards(a, b, 20);
                        float ry = routeY.Count > 2 && !float.IsNaN(routeY[1]) ? routeY[1] : p.y;   // onto the line's own level
                        put.y = Town.GroundY(put.x, put.z, ry + 0.3f) + 0.05f;
                        var d = b - a; d.y = 0;
                        MyCar.Stop(); MyCar.transform.SetPositionAndRotation(put, Quaternion.LookRotation(d.sqrMagnitude > 0.01f ? d : MyCar.transform.forward)); Rig.Snap();
                        Note($"  hop at ({p.x:0},{p.y:0},{p.z:0})");
                    }
                    // Check the line four times a second.
                    if (Mathf.FloorToInt(clock * 4) != Mathf.FloorToInt((clock - dt) * 4) && routePts.Count > 2)
                    {
                        samples++;
                        for (int i = 1; i + 1 < routePts.Count; i++)
                        {
                            float dy = Mathf.Abs(routePts[i + 1].y - routePts[i].y), dl = (Flat(routePts[i + 1]) - Flat(routePts[i])).magnitude;
                            if (dy > 1.2f && dy > dl * 0.35f) { steps++; if (dy > worstStep) { worstStep = dy; worstAt = $"({routePts[i].x:0},{routePts[i].y:0.0},{routePts[i].z:0}) -> {routePts[i + 1].y:0.0}"; } break; }
                        }
                        float lv = 0;
                        for (int i = 1; i < routePts.Count && (Flat(routePts[i]) - Flat(p)).magnitude < 20; i++) lv = Mathf.Max(lv, Mathf.Abs(routePts[i].y - p.y));
                        if (lv > 2.5f) { offLevel++; worstLevel = Mathf.Max(worstLevel, lv); }
                        if (MyCar.Speed > 4 && routePts.Count > 3)
                        {
                            var d = routePts[Mathf.Min(4, routePts.Count - 1)] - routePts[0]; d.y = 0;
                            if (d.magnitude > 4 && Vector3.Dot(d.normalized, Flat(MyCar.transform.forward).normalized) < -0.3f) back++;
                        }
                    }
                    // A few pictures from above the car.
                    if (snaps < 5 && clock > secs * (snaps + 1) / 6f)
                    {
                        snaps++;
                        var mode = Rig.Mode;
                        Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = p + MyCar.transform.forward * 18; Rig.Yaw = MyCar.transform.eulerAngles.y; Rig.Pitch = 50; Rig.Distance = 46; Rig.Snap();
                        Dash.ShotGas = 0; MyCar.Stop(); Rig.Cam.cullingMask = mask;
                        yield return snap($"rl-{++shot:00}", 1.0f);
                        Rig.Mode = mode; Rig.Walker = MyCar.transform; Rig.Snap();
                    }
                    yield return null;
                }
                Dash.ShotGas = 0; Dash.ShotSteer = 0; Dash.ShotBrake = false; MyCar.Stop(); Rig.Cam.cullingMask = mask;
                Note($"  {(waypoint == null ? "ARRIVED" : "not there yet")} after {clock:0} s; checks {samples}: steps in the line {steps} (worst {worstStep:0.0} m {worstAt}), line on another level near the car {offLevel} (worst {worstLevel:0.0} m), line starting backwards {back}, rebuilt {routeSets} times");
                ClearWaypoint(false);
            }
            ExitCar();
            Note("done");
        }
    }
}
