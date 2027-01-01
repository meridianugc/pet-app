using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// "westgarage" (homes 1-5), "westgarage2" (6-11) and "westgarage3" (the Valley): the garages on the front of the houses for sale (WestGarage.cs).
    /// Before buying: shut from the street, up when you walk up, in on foot, in by car, out of the car, away, back and out in reverse. After buying the same doors again, and shut while guests are renting.
    public partial class Life
    {
        IEnumerator WestGarageTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            void Check(string what, bool ok, string more = "") => note($"{(ok ? "PASS" : "FAIL")}  {what}{(more == "" ? "" : ": " + more)}");
            IEnumerator For(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { }
            Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; var first = WestEstate.Homes[0]; Abroad.Feet = first.Stand.y; You.Place(new Vector3(first.Stand.x, 0, first.Stand.z), first.Face); yield return null; float held = HeldMB();
            int turn = OnlyShots.EndsWith("4") ? 4 : OnlyShots.EndsWith("2") ? 2 : OnlyShots.EndsWith("3") ? 3 : 1; int mask = Rig.Cam.cullingMask; var clock = new System.Diagnostics.Stopwatch();
            foreach (var w in WestEstate.Homes)
            {
                if (turn == 4 ? w.K != 2 && w.K != 4 && w.K != 8 && w.K != 18 : (w.K < 6 ? 1 : w.K < 14 ? 2 : 3) != turn) continue; if (InCar) { MyCar.Stop(); ExitCar(); } var q = Quaternion.Euler(0, West.Yaw + w.Turn, 0); var front = West.W(w.At); string id = $"{w.K:00}";
                void Stand(Vector3 at, float yaw) { Abroad.Feet = at.y; at.y = 0; You.ResetAll(); You.Grid = null; You.Place(at, yaw); Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.Snap(); }
                MyCar.transform.position = front + q * new Vector3(0, 0, 60); MyCar.Stop(); Stand(front + q * new Vector3(0, 0, 14), w.Face);
                // How long its steps take.
                float worst = 0; int step = 0, slow = 0; foreach (var p in Town.WestParcels) if (Flat(p.At - front).sqrMagnitude < 1 && p.Name.Contains("home")) { if (p.Root != null) Town.ParcelDown(p); bool up = false; while (!up) { clock.Restart(); up = Town.ParcelStep(p); float ms = (float)clock.Elapsed.TotalMilliseconds; step++; if (ms > worst) { worst = ms; slow = step; } } Town.ParcelDown(p); }
                WestRush(front, 300); Town.FrontsNow(front); yield return For(0.6f); var g = FrontGarage.Standing.Find(x => x.Home == w); if (w.State == WestEstate.CO) { Check(w.Key + " has no garage door on its front", g == null); continue; }
                Check($"{w.Key} {w.Name} has its garage", g != null && g.Bays.Count == (w.Look == "spanish" ? 2 : 1), g == null ? "none" : $"{g.Bays.Count} doors, {g.X1 - g.X0:0.0} m wide, longest step {worst:0.0} ms (step {slow} of {step})"); if (g == null) continue;
                bool Shut(FrontGarage.Bay b, float z = -0.1f) { var p = g.World(b.Mid, 0, z); return land.Hit(new Vector2(p.x, p.z), w.At.y); }
                string Way(FrontGarage.Bay b, float half) { string bad = ""; for (float z = 6; z > -5.2f; z -= 0.2f) foreach (float x in new[] { -half, 0, half }) { var p = g.World(b.Mid + x, 0, z); if (land.Hit(new Vector2(p.x, p.z), w.At.y)) { bad += $" {x:0.0},{z:0.0}"; if (bad.Length > 50) return bad; } } return bad; }
                IEnumerator Look(string name, Vector3 eye, Vector3 target, float fov) { var mode = Rig.Mode; var follow = Rig.FollowTarget; float was = Rig.Cam.fieldOfView; Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = target; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.1f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye)); yield return snap(name, 1); note($"{name}: draws {draws.LastValue}, triangles {tris.LastValue}"); Rig.Cam.fieldOfView = was; Rig.Mode = mode; Rig.FollowTarget = follow; Rig.Snap(); }
                float mid = (g.X0 + g.X1) / 2; yield return Look($"{id}-a-shut", g.World(mid * 0.6f, 1.8f, 11.5f), g.World(mid * 0.8f, 1.7f, 0), 62);
                foreach (var b in g.Bays) Check(w.Key + " shut with nobody near", b.Open == 0 && Shut(b), $"open {b.Open:0.0}");
                int n = 0; foreach (var b in g.Bays)
                {
                    string door = w.Key + (g.Bays.Count > 1 ? " door " + (n + 1) : ""); bool pics = n == 0 || w.K == 2; string tag = $"{id}{(n > 0 ? "x" : "")}";
                    // On foot: it goes up, and you walk in.
                    Stand(g.World(b.Mid, 0, 4), w.Face); yield return For(2); Check(door + " goes up as you walk up", b.Open > 0.99f && !Shut(b), $"open {b.Open:0.0}"); string way = Way(b, 1.05f); Check(door + " nothing in the way for a car", way == "", way);
                    if (pics) yield return Look($"{tag}-b-open", g.World(b.Mid, 1.7f, 6.2f), g.World(b.Mid * 0.9f + mid * 0.1f, 1.2f, -2), 62);
                    var into = g.World(b.Mid, 0, -3); into.y = 0; You.WalkTo(into); float t = 0; while (You.Moving && t < 10) { t += Time.deltaTime; yield return null; } var l = g.Local(You.transform.position); Check(door + " walked in", l.z < -2.4f && Mathf.Abs(l.x - b.Mid) < 1, $"{l.x:0.0}, {l.z:0.0}");
                    if (pics) { Rig.ShoulderFrom(w.Face + 25); Rig.Snap(); yield return snap($"{tag}-c-inside", 1); Rig.ShoulderFrom(w.Face + 190); Rig.Snap(); yield return snap($"{tag}-d-looking-out", 1); }
                    Stand(g.World(b.Mid, 0, 12), w.Face); yield return For(2); Check(door + " comes down after you", b.Open == 0 && Shut(b), $"open {b.Open:0.0}");
                    // By car: in from the street, out of it, away and back, and out in reverse.
                    You.ResetAll(); EnterCar(); int bumps = 0; string where = ""; void Bump(float v) { bumps++; if (bumps < 5) { var p = g.Local(MyCar.transform.position); where += $" {p.x:0.0},{p.z:0.0}"; } } MyCar.Bumped += Bump; MyCar.transform.SetPositionAndRotation(g.World(b.Mid, 0, 11.5f), Quaternion.Euler(0, w.Face, 0)); MyCar.Stop(); MyCar.Fuel = 100; Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
                    IEnumerator Drive(bool back, float to, string pic, float at) { Time.captureDeltaTime = 1 / 15f; Rig.Cam.cullingMask = 0; for (float s = 0; s < 14; s += Time.deltaTime) { float z = g.Local(MyCar.transform.position).z; if (back ? z > to : z < to) break; float v = Mathf.Abs(MyCar.Speed); Dash.ShotSteer = back ? 0 : GarageTour.Steer(MyCar.transform.position, MyCar.transform.eulerAngles.y, g.World(b.Mid, 0, z - 4)); Dash.ShotGas = !back && v < 2.8f ? 1 : 0; Dash.ShotBrake = back && v < 2.8f; if (pic != null && (back ? z > at : z < at)) { Dash.ShotGas = 0;  Rig.Cam.cullingMask = mask; yield return null; yield return snap(pic, 0.1f); pic = null; Rig.Cam.cullingMask = 0; } yield return null; } Dash.ShotGas = Dash.ShotSteer = 0; Dash.ShotBrake = false; MyCar.Stop(); Rig.Cam.cullingMask = mask; Time.captureDeltaTime = 0; }
                    yield return Drive(false, -2.9f, pics ? $"{tag}-e-driving-in" : null, 1.2f); var c = g.Local(MyCar.transform.position); Check(door + " drove in", bumps == 0 && c.z < -2.6f, $"{bumps} bumps{where}, at {c.x:0.0}, {c.z:0.0}"); if (pics) yield return snap($"{tag}-f-parked", 1);
                    ExitCar(); yield return For(0.5f); l = g.Local(You.transform.position); var on = You.transform.position; Check(door + " out of the car", !land.Hit(new Vector2(on.x, on.z), w.At.y) && (g.Inside(l) || l.z > 0), $"{l.x:0.0}, {l.z:0.0}");
                    Stand(g.World(b.Mid, 0, 13), w.Face); yield return For(2); Check(door + " shuts on the parked car", b.Open == 0 && g.Inside(g.Local(MyCar.transform.position)), $"open {b.Open:0.0}"); Stand(g.World(b.Mid + b.Half * 0.8f, 0, 3), w.Face); yield return For(2); if (pics) yield return Look($"{tag}-g-car-in-it", g.World(b.Mid, 1.7f, 6.5f), g.World(b.Mid, 1.0f, -2), 62);
                    You.ResetAll(); EnterCar(); bumps = 0; where = ""; Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap(); yield return Drive(true, 7, null, 0); c = g.Local(MyCar.transform.position); Check(door + " backed out", bumps == 0 && c.z > 6, $"{bumps} bumps{where}, at {c.x:0.0}, {c.z:0.0}"); MyCar.Bumped -= Bump; Dash.ShotGas = -1; MyCar.Stop(); ExitCar(); MyCar.transform.position = front + q * new Vector3(0, 0, 60); n++;
                }
                // Yours, and then with guests in it.
                var one = g.Bays[0]; Save.westHomes[w.K] = 0; Save.money = w.Price; BuyWestHome(w.K); Hud.CloseModal(); Stand(g.World(one.Mid, 0, 12), w.Face); yield return For(2); bool down = one.Open == 0; Stand(g.World(one.Mid, 0, 3.5f), w.Face); yield return For(2); Check(w.Key + " works once it's yours", OwnsHome(HomeOf(w.Key)) == 1 && down && one.Open > 0.99f && !Shut(one), $"open {one.Open:0.0}");
                LetWestHome(w.K, true); Hud.CloseModal(); yield return For(2); Check(w.Key + " stays shut while guests have it", one.Open == 0 && Shut(one), $"open {one.Open:0.0}"); Save.westHomes[w.K] = 0; Save.carBelow = false;
            }
            note($"{held:0} MB held to begin with, {HeldMB():0} at the end");
        }
    }
}
