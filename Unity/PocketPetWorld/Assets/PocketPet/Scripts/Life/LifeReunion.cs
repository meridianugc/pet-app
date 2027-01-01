using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Riding up Reunion Tower: step into the glass elevator and it goes, step out at the top and walk round the ball (WestReunion.cs).
    public partial class Life
    {
        Transform ballCab, ballLeft, ballRight; float ballOpen = 1, ballIn, ballRide = -1; bool ballUp, ballArmed = true, ballHold;
        const float BallRideTime = 22, BallDoors = 0.7f;
        static float BallLow => West.TownY + 0.05f;
        static float BallHigh => West.TownY + West.BallFloor;

        /// How far along the way, 0 to 1, for a cab that gathers speed for three seconds and loses it again in three.
        static float BallEase(float t) { const float a = 3 / BallRideTime; float v = 1 / (1 - a); return t < a ? v * t * t / (2 * a) : t > 1 - a ? 1 - v * (1 - t) * (1 - t) / (2 * a) : v * (t - a / 2); }

        void BallTick(bool there, Vector3 me)
        {
            var q = there ? West.S(me.x, me.z) : Vector2.one * 1e6f; float away = (q - new Vector2(West.BallX, West.BallZ)).magnitude;
            if (!there || away > 260 || West.BallLift == null) { if (ballCab != null) { Destroy(ballCab.gameObject); ballCab = null; } ballRide = -1; ballArmed = true; if (West.BallLift != null) BallAt(BallLow); return; }
            if (ballCab == null) ballCab = PocketPet.Town.BallCab(transform, out ballLeft, out ballRight); float dt = ballHold ? 0 : Mathf.Min(Time.deltaTime, 0.05f), dx = q.x - West.LiftX, dz = q.y - West.LiftZ; bool walking = !InCar && !Inside && You.gameObject.activeInHierarchy, inCab = walking && Mathf.Abs(dx) < 1.2f && Mathf.Abs(dz) < 1.2f;
            if (ballRide < 0)
            {
                // It waits wherever you are, so nobody ever walks into an empty shaft.
                ballUp = Abroad.Feet > West.TownY + 60; float y = ballUp ? BallHigh : BallLow; BallAt(y); bool near = Mathf.Abs(dx) < 7 && dz > -9 && dz < 2;
                if (!inCab) { ballIn = 0; ballArmed = true; } else if (ballArmed && Mathf.Abs(Abroad.Feet - y) < 1) { ballIn += dt; if (ballIn > 0.6f) { ballRide = 0; ballArmed = false; AirSounds.Under("door", 0.6f); if (Mochi != null && !Mochi.Riding && !MochiAway && (Mochi.transform.position - me).magnitude < 14) { var m = West.W(West.LiftX - 0.8f, 0, West.LiftZ + 0.8f); Mochi.transform.position = new Vector3(m.x, Mochi.transform.position.y, m.z); } } }
                ballOpen = Mathf.MoveTowards(ballOpen, near ? 1 : 0, dt / BallDoors);
            }
            else
            {
                float was = ballRide; ballRide += dt; float from = ballUp ? BallHigh : BallLow, to = ballUp ? BallLow : BallHigh, t = Mathf.Clamp01((ballRide - BallDoors) / BallRideTime), y = Mathf.Lerp(from, to, BallEase(t)); BallAt(y); Abroad.Feet = y; float end = BallDoors + BallRideTime;
                // You can look and walk about in it, but not through its doors.
                float cx = Mathf.Clamp(dx, -1.05f, 1.05f), cz = Mathf.Clamp(dz, -1.05f, 1.05f); if (walking && (cx != dx || cz != dz)) { var p = West.W(West.LiftX + cx, 0, West.LiftZ + cz); You.transform.position = new Vector3(p.x, You.transform.position.y, p.z); }
                if (was < end && ballRide >= end) AirSounds.Under("door", 0.6f); ballOpen = ballRide < BallDoors ? 1 - ballRide / BallDoors : ballRide < end ? 0 : Mathf.Clamp01((ballRide - end) / BallDoors); if (ballRide > end + BallDoors) { ballRide = -1; ballIn = 0; }
            }
            if (ballCab != null) foreach (var (leaf, e) in new[] { (ballLeft, -1), (ballRight, 1) }) { var p = leaf.localPosition; p.x = e * (0.43f + 0.84f * Mathf.SmoothStep(0, 1, ballOpen)); leaf.localPosition = p; }
        }

        void BallAt(float y)
        {
            var d = West.BallLift; for (int i = 0; i < d.P.Count; i++) { var p = d.P[i]; p.y = y; d.P[i] = p; } if (ballCab != null) ballCab.position = West.W(West.LiftX, y, West.LiftZ);
        }

        /// Tour "westreunion": in off the street, up, all the way round, down and out again.
        IEnumerator ReunionTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { } Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; if (InCar) { MyCar.Stop(); ExitCar(); } Save.minute = 13 * 60; Hud.CloseModal();
            const float T = West.TownY; var here = new Vector2(-24, West.BallZ + 0.95f); int pic = 2470; void Put(Vector2 s) { var w = West.W(s.x, 0, s.y); You.transform.position = new Vector3(w.x, 0, w.z); here = s; }
            var start = West.W(here.x, T, here.y); Abroad.Feet = T; You.Place(start, 0); Rig.Bounds = Town.CamBounds; WestRush(start, 200); Town.FrontsNow(start); for (int i = 0; i < 40; i++) yield return null; foreach (var r in You.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
            IEnumerator Look(string name, Vector2 at, float eye, Vector3 target, float fov = 74)
            {
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; var e = West.W(at.x, eye, at.y); var to = West.W(target); Rig.Focus = to; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.3f; Rig.Cam.transform.SetPositionAndRotation(e, Quaternion.LookRotation(to - e)); for (int i = 0; i < 20; i++) yield return null;
                yield return snap(pic++ + "-" + name, 1); note($"{name}: draws {draws.LastValue}, triangles {tris.LastValue}"); if (draws.LastValue > 4200 || tris.LastValue > 2850000) yield return WestWeigh(note, draws, tris);
            }
            bool Step(Vector2 to, out bool there) { var d = to - here; there = d.magnitude < 0.13f; var n = there ? to : here + d.normalized * 0.12f; Vector3 a = West.W(here.x, 0, here.y), b = West.W(n.x, 0, n.y); a.y = b.y = 0; if (!Town.Walkable(b) || !Abroad.StepsTo(a, b, Abroad.Feet)) return false; Put(n); return true; }
            IEnumerator Go(string what, params Vector2[] way) { foreach (var to in way) { bool there = false; for (int i = 0; i < 2000 && !there; i++) { if (!Step(to, out there)) { note($"FAIL  {what}: blocked at {here.x:0.0},{here.y:0.0} height {Abroad.Feet:0.0}"); yield break; } yield return null; } } note($"PASS  {what}"); }
            IEnumerator Ride(string what, float want, string shot) { int mask = Rig.Cam.cullingMask; float t = 0; bool seen = false; while (t < 40 && (ballRide >= 0 || t < 2)) { t += Mathf.Min(Time.deltaTime, 0.05f); if (!seen && ballRide > 11) { seen = true; var at = West.S(You.transform.position.x, You.transform.position.z); float h = Abroad.Feet; ballHold = true; yield return Look(shot, at, h + 1.65f, new Vector3(at.x + 40, h - 14, at.y + 60)); ballHold = false; } yield return null; } note($"{(Mathf.Abs(Abroad.Feet - want) < 0.3f ? "PASS" : "FAIL")}  {what}: feet at {Abroad.Feet:0.00}, wanted {want:0.00}, {t:0.0} s"); Rig.Cam.cullingMask = mask; }
            if (OnlyShots == "westinside")
            {
                Rect Cell(string n) { foreach (var c in West.Cells) if (c.Name == n) return c.R; return West.TxPlace(n); } IEnumerator At(float x, float z) { here = new Vector2(x, z); var w = West.W(x, T, z); Abroad.Feet = T; You.Place(w, 0); WestRush(w, 200); Town.FrontsNow(w); for (int i = 0; i < 30; i++) yield return null; WestRush(w, 200); Town.FrontsNow(w); for (int i = 0; i < 60; i++) yield return null; } pic = 2490; const float E = T + 1.65f;
                { var r = Cell("Big Buck's Honky-Tonk"); float x = r.xMax - 24, z = r.center.y; yield return At(x + 9, z + 4.9f); yield return Look("big-bucks-doors", new Vector2(x + 13, z - 1), E, new Vector3(x, T + 4, z), 84); yield return Go("into Big Buck's", new Vector2(x - 4, z + 4.9f), new Vector2(x - 9.5f, z), new Vector2(x - 22, z), new Vector2(x - 33, z + 3)); yield return Look("big-bucks-floor", new Vector2(x - 3, z + 1), E + 0.3f, new Vector3(x - 30, T + 2.6f, z - 1), 84); yield return Look("big-bucks-bar", new Vector2(x - 9, z - 25), E, new Vector3(x - 26, T + 1.6f, z - 34)); yield return Look("big-bucks-pool", new Vector2(x - 3.5f, z + 17), E, new Vector3(x - 22, T + 1.2f, z + 27)); yield return Look("big-bucks-bull", new Vector2(x - 29, z + 19), E, new Vector3(x - 37, T + 1.1f, z + 25)); yield return Go("out of Big Buck's", new Vector2(x - 22, z), new Vector2(x - 9.5f, z), new Vector2(x - 4, z - 4.9f), new Vector2(x + 9, z - 4.9f)); }
                { var r = Cell("Cowtown Coliseum"); float x = r.xMax - 12, z = r.center.y; yield return At(x + 7, z + 0.9f); yield return Look("coliseum-doors", new Vector2(x + 11, z - 4), E, new Vector3(x, T + 4, z + 2), 84); yield return Go("into the coliseum", new Vector2(x - 4, z + 0.9f), new Vector2(x - 14, z), new Vector2(x - 40, z)); yield return Look("coliseum-lobby", new Vector2(x - 1.6f, z - 9), E, new Vector3(x - 9, T + 1.8f, z + 8), 84); yield return Look("coliseum-ring", new Vector2(x - 13, z + 3), E + 0.3f, new Vector3(x - 50, T + 2, z - 3), 84); yield return Look("coliseum-crowd", new Vector2(x - 50, z - 9), E, new Vector3(x - 56, T + 2.4f, z + 20), 84); yield return Go("out of the coliseum", new Vector2(x - 14, z), new Vector2(x - 4, z - 0.9f), new Vector2(x + 7, z - 0.9f)); }
                { var m = Cell("Courthouse").center; yield return At(m.x + 34, m.y); yield return Look("courthouse-steps", new Vector2(m.x + 42, m.y - 9), E, new Vector3(m.x + 17, T + 7, m.y), 84); yield return Go("up the courthouse steps", new Vector2(m.x + 21.5f, m.y), new Vector2(m.x + 18.6f, m.y + 0.9f), new Vector2(m.x + 12, m.y + 0.9f), new Vector2(m.x + 5, m.y), new Vector2(m.x - 5, m.y)); note($"{(Mathf.Abs(Abroad.Feet - T - West.CourtFloor) < 0.1f ? "PASS" : "FAIL")}  feet on the courthouse floor: {Abroad.Feet - T:0.00}"); float f = E + West.CourtFloor; yield return Look("courthouse-hall", new Vector2(m.x + 14, m.y + 3), f, new Vector3(m.x - 10, T + 7, m.y - 1), 84); yield return Look("courtroom", new Vector2(m.x - 4, m.y - 1), f, new Vector3(m.x - 15, T + 6.4f, m.y + 1.5f), 80); yield return Look("courthouse-star", new Vector2(m.x + 5, m.y), f, new Vector3(m.x - 1, T + 17, m.y), 84); yield return Go("down the courthouse steps", new Vector2(m.x + 5, m.y), new Vector2(m.x + 12, m.y + 0.9f), new Vector2(m.x + 18.6f, m.y + 0.9f), new Vector2(m.x + 21.5f, m.y), new Vector2(m.x + 34, m.y)); note($"{(Mathf.Abs(Abroad.Feet - T) < 0.3f ? "PASS" : "FAIL")}  feet back on the ground: {Abroad.Feet - T:0.00}"); }
                foreach (var (n, half, tag) in new[] { ("Emerald Tower", 21f, "emerald"), ("Prism Tower", 11, "prism") }) { var m = Cell(n).center; if (tag == "prism") m.x -= 6; yield return At(m.x + half + 8, m.y + 0.9f); yield return Look(tag + "-doors", new Vector2(m.x + half + 12, m.y - 6), E, new Vector3(m.x + half, T + 4, m.y + 1), 84); yield return Go("through the " + n, new Vector2(m.x + half - 2.6f, m.y + 0.9f), new Vector2(m.x + half - 2.6f, m.y + half * 0.36f), new Vector2(m.x + half - 2.6f, m.y + 0.9f), new Vector2(m.x + half + 8, m.y + 0.9f)); yield return Look(tag + "-lobby", new Vector2(m.x + half - 1.8f, m.y - 2.4f), E, new Vector3(m.x + half * 0.2f, T + 2, m.y - half * 0.75f), 84); yield return Look(tag + "-sofas", new Vector2(m.x + half * 0.72f, m.y + half * 0.5f), E, new Vector3(m.x - half * 0.3f, T + 1.4f, m.y + half * 0.72f), 84); }
                { var m = Cell("Lone Star Stadium").center; yield return At(m.x + 100, m.y); yield return Look("stadium-gate", new Vector2(m.x + 108, m.y - 9), E, new Vector3(m.x + 88, T + 6, m.y), 84); yield return Go("into the stadium", new Vector2(m.x + 60, m.y), new Vector2(m.x + 38, m.y), new Vector2(m.x + 2, m.y)); yield return Look("stadium-tunnel", new Vector2(m.x + 86, m.y + 1), E, new Vector3(m.x + 50, T + 2.5f, m.y - 1), 80); yield return Look("stadium-from-the-tunnel", new Vector2(m.x + 46, m.y + 2), E, new Vector3(m.x - 30, T + 14, m.y - 14), 88); yield return Look("stadium-midfield", new Vector2(m.x + 6, m.y - 6), E, new Vector3(m.x - 20, T + 20, m.y + 60), 88); yield return Look("stadium-end-zone", new Vector2(m.x, m.y - 58), E + 1, new Vector3(m.x + 4, T + 12, m.y + 20), 88); yield return Look("stadium-from-above", new Vector2(m.x + 150, m.y - 130), T + 110, new Vector3(m.x, T + 10, m.y), 60); yield return Go("out of the stadium", new Vector2(m.x + 38, m.y), new Vector2(m.x + 60, m.y), new Vector2(m.x + 100, m.y)); }
                Rig.Mode = CameraRig.View.Overview; yield break;
            }
            yield return Look("from-the-street", new Vector2(-22, 7918), T + 1.7f, new Vector3(-62, T + 42, 7936), 88); yield return Look("front-doors", new Vector2(-38, 7939), T + 1.7f, new Vector3(-58, T + 2.2f, 7937));
            yield return Go("in through the front doors", new Vector2(-51.5f, here.y), new Vector2(-54, 7939.5f)); yield return Look("lobby", new Vector2(-52.5f, 7934.3f), T + 1.7f, new Vector3(-60, T + 2, 7944)); yield return Look("lobby-desk", new Vector2(-56, 7940), T + 1.7f, new Vector3(-55, T + 1.3f, 7928));
            yield return Go("into the elevator", new Vector2(West.LiftX, 7940.6f), new Vector2(West.LiftX, West.LiftZ + 0.3f)); yield return Ride("up to the ball", BallHigh, "riding-up"); yield return Go("out onto the deck", new Vector2(West.LiftX, 7941.2f)); var eyeY = BallHigh + 1.65f;
            yield return Look("deck-from-the-elevator", here, eyeY, new Vector3(-54, BallHigh + 1, 7930)); foreach (var (name, a, down) in new[] { ("over-downtown", 97f, 30f), ("over-uptown", 138, 30), ("over-the-range", 185, 26), ("over-fort-worth", 254, 22), ("over-the-river", 320, 30) }) { float r = a * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(r), Mathf.Sin(r)); yield return Look(name, new Vector2(West.BallX, West.BallZ) + d * 14.2f, eyeY, new Vector3(West.BallX + d.x * 130, eyeY - down, West.BallZ + d.y * 130)); }
            yield return Look("deck-along-the-rail", new Vector2(West.BallX - 1, West.BallZ + 12.6f), eyeY, new Vector3(West.BallX - 13, BallHigh + 1.2f, West.BallZ + 5)); yield return Look("sky-bar", new Vector2(West.BallX - 11.6f, West.BallZ + 2.4f), eyeY, new Vector3(West.BallX - 5, BallHigh + 1.3f, West.BallZ - 0.4f));
            Save.minute = 21.3f * 60; yield return Look("night-downtown", new Vector2(West.BallX - 2, West.BallZ + 14.2f), eyeY, new Vector3(West.BallX - 30, eyeY - 30, West.BallZ + 130)); Save.minute = 13 * 60;
            // All the way round between the benches and the telescopes, then straight at the glass from everywhere.
            var round = new System.Collections.Generic.List<Vector2>(); for (int a = 300; a > -60; a -= 6) { float r = a * Mathf.Deg2Rad, far = a > 38 && a < 82 ? 7.1f : a > 28 && a < 92 ? 9 : 12.7f; round.Add(new Vector2(West.BallX + Mathf.Cos(r) * far, West.BallZ + Mathf.Sin(r) * far)); } yield return Go("to the rail", new Vector2(West.BallX + 8, West.BallZ + 3.4f), new Vector2(West.BallX + 8, West.BallZ - 3), new Vector2(West.BallX + 11, West.BallZ - 6.3f), round[0]); yield return Go("right round the ball", round.ToArray());
            int shut = 0; for (int i = 0; i < 72; i++) { float r = i * 5 * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(r), Mathf.Sin(r)); bool stop = false; for (float s = 13.4f; s < 17.5f && !stop; s += 0.1f) { var w = West.W(West.BallX + d.x * s, 0, West.BallZ + d.y * s); w.y = 0; stop = !Town.Walkable(w); } if (stop) shut++; } note($"{(shut == 72 ? "PASS" : "FAIL")}  nobody walks out through the glass: {shut} of 72 ways shut");
            yield return Go("back to the elevator", new Vector2(West.BallX + 11, West.BallZ - 6.3f), new Vector2(West.BallX + 8, West.BallZ - 3), new Vector2(West.BallX + 8, West.BallZ + 3.4f), new Vector2(West.LiftX, 7941.2f), new Vector2(West.LiftX, West.LiftZ + 0.3f)); yield return Ride("down to the street", BallLow, "riding-down"); yield return Go("out of the front doors", new Vector2(West.LiftX, 7940.6f), new Vector2(-54, 7939.5f), new Vector2(-51.5f, 7936.95f), new Vector2(-24, 7936.95f));
            note($"feet on the sidewalk at {Abroad.Feet:0.00}"); Rig.Mode = CameraRig.View.Overview;
        }
    }
}
