using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test drives for how the car moves: the same runs at 60, 30 and uneven frame rates, written to
    /// drive-report.txt, plus a few pictures of the chase camera.
    public partial class Life
    {
        IEnumerator HandlingShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "drive-report.txt"), log.ToString()); }
            Hud.CloseModal();
            You.ResetAll();
            Save.minute = 14 * 60; Save.money = 60000; Save.day = 9;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            Rig.Bounds = Town.CamBounds;
            You.Place(MyCar.DriverDoor, 0);
            yield return null;
            EnterCar();
            Traffic.Paused = true;
            var was = MyCar.Spec;
            MyCar.Spec = Car.Lineup[13];
            MyCar.Fuel = 100;
            Dash.ShotGas = 0; Dash.ShotSteer = 0;
            float bump = 0; int bumps = 0;
            System.Action<float> onBump = v => { bumps++; bump = Mathf.Max(bump, v); };
            MyCar.Bumped += onBump;
            Car block = Car.Spawn(transform, Car.Lineup[2], new Vector3(0, -50, 0), 0);
            block.Ai = true;
            // A long bare stretch: the drag strip, and a temporary wall across it.
            float x = Town.StripX + Town.StripLane, z0 = Town.StripBoxZ + 20;
            var wall = new Rect(x - 12, z0 + 120, 24, 0.6f); var side = new Rect(x + 3.2f, z0 - 20, 0.6f, 400);

            IEnumerator Run(string name, Vector3 at, float yaw, float speed, float gas, float steer, float seconds, float blockSpeed = -1)
            {
                foreach (var pace in name.StartsWith("I-5 deck") || name.StartsWith("steady") ? new[] { 60, 30, 0 } : new[] { 30 })     // 0: uneven frames
                {
                    if (at.y == 0) at.y = PocketPet.Town.GroundY(at.x, at.z, 99);
                    MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); MyCar.Stop();
                    Dash.ShotGas = gas; Dash.ShotSteer = steer; MyCar.Launch(speed); Rig.Snap();
                    float t = 0, blockZ = at.z + 45; bump = 0; bumps = 0; int air = 0; bool flew = false; int frame = 0;
                    float lo = 999, hi = 0, last = -1, wobble = 0, jerk = 0, lastV = speed;
                    var from = MyCar.transform.position;
                    while (t < seconds)
                    {
                        Time.captureDeltaTime = pace == 60 ? 1 / 60f : pace == 30 ? 1 / 30f : (frame++ % 3 == 0 ? 1 / 24f : 1 / 60f);
                        if (blockSpeed >= 0) { blockZ += blockSpeed * Time.deltaTime; block.Drive(new Vector3(at.x, 0, blockZ), Quaternion.identity, blockSpeed, false); }
                        yield return new WaitForEndOfFrame();
                        t += Time.deltaTime;
                        // How far the car sits from the camera, along the view: this is what you see shimmer.
                        float d = Vector3.Dot(MyCar.transform.position - Rig.Cam.transform.position, Rig.Cam.transform.forward);
                        if (last > 0) { float step = d - last; if (t > 0.25f) wobble = Mathf.Max(wobble, Mathf.Abs(step - jerk)); jerk = step; }
                        last = d; lo = Mathf.Min(lo, d); hi = Mathf.Max(hi, d);
                        if (MyCar.Airborne && !flew) air++; flew = MyCar.Airborne;
                        lastV = MyCar.Speed;
                    }
                    Time.captureDeltaTime = 0;
                    var p = MyCar.transform.position - from;
                    Note(name + " @" + (pace == 0 ? "uneven" : pace.ToString()) + ": moved " + p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0") + "  speed " + lastV.ToString("0.0") + "  yaw " + Mathf.DeltaAngle(yaw, MyCar.transform.eulerAngles.y).ToString("0")
                        + "  bumps " + bumps + " (hardest " + bump.ToString("0.0") + ")  air " + air + "  camera " + lo.ToString("0.00") + "-" + hi.ToString("0.00") + " wobble " + (wobble * 100).ToString("0.0") + " cm");
                }
            }

            var strip = new Vector3(x, 0, z0);
            int mask = Rig.Cam.cullingMask; Rig.Cam.cullingMask = 0;      // the runs are only measured, not drawn
            yield return Run("straight flat out", strip, 0, 0, 1, 0, 5);
            yield return Run("steady 45 m/s", strip, 0, 45, 1, 0, 3);
            Car.Solids.Add(wall);
            yield return Run("wall head on", strip, 0, 35, 1, 0, 4.5f);
            Car.Solids.Remove(wall);
            Car.Solids.Add(side);
            yield return Run("along a wall, steering into it", strip, 0, 30, 1, 0.4f, 4);
            yield return Run("wall at 15 degrees", strip, 15, 30, 1, 0, 4);
            Car.Solids.Remove(side);
            yield return Run("behind a slower car", strip, 0, 35, 1, 0, 4, 18);
            yield return Run("into a parked car", strip, 0, 20, 0, 0, 4, 0);
            block.Drive(new Vector3(0, -50, 0), Quaternion.identity, 0, false);
            // The highways: rails, the center barrier, ramps and hills.
            yield return Run("I-5 deck into the outer rail", new Vector3(420, 0, Town.RingS - 7), 90, 30, 1, 0.25f, 4);
            yield return Run("I-5 deck into the center barrier", new Vector3(420, 0, Town.RingS - 7), 90, 30, 1, -0.25f, 4);
            yield return Run("Loop 1 along the center barrier", new Vector3(520, 0, Town.LoopS - 4), 90, 30, 1, -0.2f, 4);
            yield return Run("Loop 1 hill", new Vector3(-170, 0, Town.LoopS - 4), 90, 25, 1, 0, 6);
            yield return Run("I-5 climb", new Vector3(Town.RingE + 7, 0, Town.LoopN + 12), 0, 15, 1, 0, 7);

            // Weight: how tight each car turns at full stick, how it brakes, leans and climbs.
            // The strip's own walls are taken away for this, so only the tires hold the car.
            var near = Car.Solids.FindAll(r => new Vector2(r.center.x - x, 0).magnitude < 120 && r.yMax > z0 - 60 && r.yMin < z0 + 160);
            Car.Solids.RemoveAll(r => near.Contains(r));
            foreach (int k in new[] { 0, 4, 13, 15, 33 })
            {
                MyCar.Spec = Car.Lineup[k]; MyCar.Fuel = 100;
                foreach (var v in new[] { 9f, 20f, 30f })
                {
                    MyCar.transform.SetPositionAndRotation(strip, Quaternion.identity); MyCar.Stop(); MyCar.Launch(v);
                    Dash.ShotGas = 0.4f; Dash.ShotSteer = -1; bumps = 0;
                    float yaw0 = 0, dist = 0, roll = 0, t = 0; bool started = false; var was0 = strip; float vEnd = v, turned = 0, last = 0;
                    Time.captureDeltaTime = 1 / 60f;
                    while (t < 1.6f)
                    {
                        yield return null; t += Time.deltaTime;
                        float y = MyCar.transform.eulerAngles.y;
                        if (t > 0.5f && !started) { started = true; yaw0 = y; was0 = MyCar.transform.position; last = y; }
                        else if (started) { turned += Mathf.Abs(Mathf.DeltaAngle(last, y)); last = y; dist += (MyCar.transform.position - was0).magnitude; was0 = MyCar.transform.position; }
                        roll = Mathf.Max(roll, Mathf.Abs(MyCar.Sway.y)); vEnd = MyCar.Speed;
                    }
                    Time.captureDeltaTime = 0;
                    Note("corner " + MyCar.Spec.Name + " at " + v + " m/s: radius " + (dist / Mathf.Max(turned * Mathf.Deg2Rad, 0.01f)).ToString("0") + " m, " + (dist / 1.1f * turned * Mathf.Deg2Rad / 1.1f / 9.81f).ToString("0.00") + " g, leaves at " + vEnd.ToString("0.0") + ", leans " + roll.ToString("0.0") + (bumps > 0 ? "  HIT SOMETHING" : ""));
                }
            }
            Car.Solids.AddRange(near);
            MyCar.Spec = Car.Lineup[13];
            yield return Run("coasting up a Loop 1 hill", new Vector3(-170, 0, Town.LoopS - 4), 90, 25, 0, 0, 5);
            // Curved rails: straight on where I-10 bends over the river, both sides.
            foreach (var w in new[] { Town.I10E2, Town.I10X18E, Town.I10X15 })
                foreach (var at in new[] { 0.35f, 0.6f })
                    foreach (var turn in new[] { -0.3f, 0.3f })
                    {
                        var p = w.At(w.Len * at); var d = w.Dir(w.Len * at);
                        yield return Run(w.Name + " #" + w.Id + " at " + at + " steering " + turn, p + Vector3.up * 0.05f, Quaternion.LookRotation(d).eulerAngles.y, 25, 1, turn, 3);
                    }
            Rig.Cam.cullingMask = mask;
            // Pictures.
            MyCar.transform.SetPositionAndRotation(new Vector3(420, PocketPet.Town.GroundY(420, Town.RingS - 7, 99), Town.RingS - 7), Quaternion.Euler(0, 90, 0)); MyCar.Stop(); MyCar.Launch(30); Rig.Snap();
            Dash.ShotGas = 1; Dash.ShotSteer = 0;
            yield return snap("900-highway-camera", 1.5f);
            MyCar.transform.SetPositionAndRotation(strip, Quaternion.identity); MyCar.Stop(); MyCar.Launch(18); Rig.Snap();
            Dash.ShotSteer = 0.35f;
            yield return snap("901-turning", 0.7f);
            Car.Solids.Add(side);
            MyCar.transform.SetPositionAndRotation(strip, Quaternion.identity); MyCar.Stop(); MyCar.Launch(30); Rig.Snap();
            yield return snap("902-along-a-wall", 1f);
            Car.Solids.Remove(side);
            Dash.ShotSteer = 0; Dash.ShotGas = 0; MyCar.Stop();
            MyCar.transform.SetPositionAndRotation(new Vector3(-28, 0, -62 - Town.Lane), Quaternion.Euler(0, 90, 0)); Rig.Snap();
            Traffic.Paused = false;
            DriveLog.Clear();
            Dash.ShowPerf(true);
            Dash.ShotGas = 1;
            yield return snap("903-street-minimap", 3f);
            Note("simulator: " + DriveLog.Summary.Replace("\n", " | "));
            Dash.ShowPerf(false);
            Dash.ShotGas = -1; MyCar.Stop(); MyCar.Bumped -= onBump;
            MyCar.Spec = was;
            Destroy(block.gameObject);
        }
    }
}
