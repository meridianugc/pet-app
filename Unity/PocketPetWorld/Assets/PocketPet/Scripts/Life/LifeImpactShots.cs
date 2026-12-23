using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test drives for hitting things: how cars get shoved, whether drivers find their lane again,
    /// how much longer it takes to stop in the wet, and tire marks. Writes impact-report.txt.
    public partial class Life
    {
        IEnumerator ImpactShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "impact-report.txt"), log.ToString()); }
            Hud.CloseModal(); You.ResetAll();
            Save.minute = 14 * 60; Save.money = 60000; Save.day = 9;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            Rig.Bounds = Town.CamBounds;
            You.Place(MyCar.DriverDoor, 0);
            yield return null;
            EnterCar();
            var was = MyCar.Spec; MyCar.Spec = Car.Lineup[13]; MyCar.Fuel = 100;
            Traffic.Paused = true;
            Dash.ShotGas = 0; Dash.ShotSteer = 0;
            float bump = 0; int bumps = 0;
            System.Action<float> onBump = v => { bumps++; bump = Mathf.Max(bump, v); };
            MyCar.Bumped += onBump;
            float x = Town.StripX + Town.StripLane, z0 = Town.StripBoxZ + 20;
            var near = Car.Solids.FindAll(r => Mathf.Abs(r.center.x - x) < 120 && r.yMax > z0 - 60 && r.yMin < z0 + 200);
            Car.Solids.RemoveAll(r => near.Contains(r));
            int mask = Rig.Cam.cullingMask;

            // Your car at 'speed' into another at 'at', facing 'yaw', rolling at 'its'.
            IEnumerator Hit(string name, string kit, Vector3 at, float yaw, float its, float speed, float gas = 0, string shot = null)
            {
                Rig.Cam.cullingMask = 0; Time.captureDeltaTime = 1 / 60f;
                var o = Car.Spawn(transform, new Car.Model { Brand = "", Name = kit, Kit = kit, TopSpeed = 14, Paint = "#D9443A" }, new Vector3(x, 0, z0) + at, yaw, kit);
                o.Ai = o.Shovable = true;
                MyCar.transform.SetPositionAndRotation(new Vector3(x, 0, z0), Quaternion.identity); MyCar.Stop(); MyCar.Launch(speed); Rig.Snap();
                Dash.ShotGas = gas; bump = 0; bumps = 0;
                float t = 0, after = -1, mine = -1, most = 0, hitAt = -1, stop = -1; Vector3 from = o.transform.position; float yaw0 = yaw, spun = 0, lastYaw = yaw;
                while (t < 7)
                {
                    if (hitAt < 0 && !o.Upset) o.Drive(o.transform.position + o.transform.forward * its * Time.deltaTime, o.transform.rotation, its, false);
                    yield return null; t += Time.deltaTime;
                    if (o.Upset && hitAt < 0) { hitAt = t; from = o.transform.position; }
                    if (hitAt < 0) continue;
                    if (t > hitAt + 0.12f && after < 0) { after = o.Vel.magnitude; mine = MyCar.Speed; }
                    most = Mathf.Max(most, o.Vel.magnitude);
                    float y = o.transform.eulerAngles.y; spun += Mathf.DeltaAngle(lastYaw, y); lastYaw = y;
                    if (!o.Loose && stop < 0) stop = t - hitAt;
                    if (shot != null && t > hitAt + 0.35f)
                    {
                        Rig.Cam.cullingMask = mask; Dash.ShotGas = 0;
                        yield return snap(shot, 0.1f); Time.captureDeltaTime = 1 / 60f; shot = null; Rig.Cam.cullingMask = 0;
                    }
                }
                Time.captureDeltaTime = 0; Rig.Cam.cullingMask = mask;
                var moved = o.transform.position - from; moved.y = 0;
                Note(name + ": you " + speed + " -> " + mine.ToString("0.0") + " m/s, it " + its + " -> " + after.ToString("0.0") + " (most " + most.ToString("0.0") + "), pushed " + moved.magnitude.ToString("0.0") + " m, turned " + spun.ToString("0") + ", stopped after " + stop.ToString("0.0") + " s, bumps " + bumps + " (hardest " + bump.ToString("0.0") + "), ends y " + o.transform.position.y.ToString("0.00"));
                Destroy(o.gameObject);
                yield return null;
            }
            yield return Hit("rear end, parked wagon", "bl-wagon", new Vector3(0, 0, 25), 0, 0, 20, 0, "940-rear-end");
            yield return Hit("rear end, off to one side", "bl-wagon", new Vector3(1.1f, 0, 25), 0, 0, 20);
            yield return Hit("side of a wagon, square", "bl-wagon", new Vector3(0, 0, 25), 90, 0, 20);
            yield return Hit("side of a wagon, on its tail", "bl-wagon", new Vector3(1.6f, 0, 25), 90, 0, 20, 0, "941-spun");
            yield return Hit("head on, both 15", "bl-wagon", new Vector3(0, 0, 45), 180, 15, 15);
            yield return Hit("delivery truck", "delivery", new Vector3(0, 0, 25), 0, 0, 20);
            yield return Hit("highway, 35 into 20", "bl-suv", new Vector3(0, 0, 15), 0, 20, 35);
            yield return Hit("a nudge at 3", "bl-hatch", new Vector3(0, 0, 8), 0, 0, 3);
            yield return Hit("pushing with the gas on", "bl-hatch", new Vector3(0, 0, 8), 0, 0, 3, 1);
            var wall = new Rect(x - 12, z0 + 34, 24, 0.8f); Car.Solids.Add(wall);
            yield return Hit("into a wall behind it", "bl-wagon", new Vector3(0, 0, 25), 0, 0, 25);
            Car.Solids.Remove(wall);

            // Wet and dry: stopping from 25 m/s, and how tight a turn at 20.
            foreach (float wet in new[] { 0f, 1f })
            {
                PocketPet.Surf.Wet = wet; Rig.Cam.cullingMask = 0; Time.captureDeltaTime = 1 / 60f;
                MyCar.transform.SetPositionAndRotation(new Vector3(x, 0, z0), Quaternion.identity); MyCar.Stop(); MyCar.Launch(25);
                Dash.ShotGas = 0; Dash.ShotBrake = true; float t = 0;
                while (MyCar.Speed > 0.5f && t < 9) { yield return null; t += Time.deltaTime; }
                float stop = MyCar.transform.position.z - z0; Dash.ShotBrake = false;
                MyCar.transform.SetPositionAndRotation(new Vector3(x, 0, z0), Quaternion.identity); MyCar.Stop(); MyCar.Launch(20);
                Dash.ShotSteer = -1; Dash.ShotGas = 1; t = 0; float turned = 0, dist = 0, last = 0; var p0 = MyCar.transform.position;
                while (t < 2)
                {
                    yield return null; t += Time.deltaTime;
                    float y = MyCar.transform.eulerAngles.y; if (t > 0.5f) { turned += Mathf.Abs(Mathf.DeltaAngle(last, y)); dist += (MyCar.transform.position - p0).magnitude; }
                    last = y; p0 = MyCar.transform.position;
                }
                Dash.ShotSteer = 0; Dash.ShotGas = 0; Time.captureDeltaTime = 0; Rig.Cam.cullingMask = mask;
                Note((wet > 0 ? "wet" : "dry") + ": stops from 25 m/s in " + stop.ToString("0.0") + " m, turns in " + (dist / Mathf.Max(turned * Mathf.Deg2Rad, 0.01f)).ToString("0") + " m at 20 m/s");
            }
            PocketPet.Surf.Wet = 0;

            // Marks: a hard stop out of a turn, seen from the side.
            MyCar.transform.SetPositionAndRotation(new Vector3(420, PocketPet.Town.GroundY(420, Town.RingS - 7, 99), Town.RingS - 7), Quaternion.Euler(0, 90, 0)); MyCar.Stop(); MyCar.Launch(28); Rig.Snap();
            Time.captureDeltaTime = 1 / 30f; Dash.ShotSteer = -0.2f; Dash.ShotBrake = true;
            for (float t = 0; t < 2.4f; t += Time.deltaTime) yield return null;
            Dash.ShotSteer = 0; Dash.ShotBrake = false; Time.captureDeltaTime = 0; MyCar.Stop();
            Rig.Yaw = 150; Rig.LookPitch = 24;
            yield return snap("942-tire-marks", 0.1f);
            Car.Solids.AddRange(near);

            // Real traffic: hit a driver in the street and on the highway, get out of the way, and watch them carry on.
            foreach (bool highway in new[] { false, true, false, true })
            {
                Traffic.Paused = false; Time.captureDeltaTime = 1 / 30f; Rig.Cam.cullingMask = 0;
                Car c = null;
                for (float t = 0; t < 60 && c == null; t += Time.deltaTime) { yield return null; c = Traffic.TestCar(highway); }
                if (c == null) { Note("no " + (highway ? "highway" : "street") + " car to hit"); continue; }
                var f = c.transform.forward; bool side = c.GetInstanceID() % 2 == 0; float speed = c.Speed + 14;
                MyCar.transform.SetPositionAndRotation(c.transform.position - f * 14 + c.transform.right * 0.7f, c.transform.rotation); MyCar.Stop(); MyCar.Launch(speed); Rig.Snap();
                Dash.ShotGas = 0; float wait = 0;
                while (!c.Upset && wait < 4) { yield return null; wait += Time.deltaTime; }
                var hitAt = c.transform.position; float loose = 0, back = 0, far = 0;
                bool did = c.Upset;
                for (float t = 0; t < 0.5f; t += Time.deltaTime) yield return null;
                Rig.Cam.cullingMask = mask;
                yield return snap(highway ? "944-highway-hit" : "943-street-hit", 0.1f);
                Rig.Cam.cullingMask = 0; Time.captureDeltaTime = 1 / 30f;
                MyCar.Stop(); MyCar.transform.position = new Vector3(x, 0, z0);
                while (c.Upset && back < 60) { yield return null; back += Time.deltaTime; if (c.Loose) loose += Time.deltaTime; far = Mathf.Max(far, Traffic.OffLane(c)); }
                float off = Traffic.OffLane(c); var p1 = c.transform.position;
                for (float t = 0; t < 4; t += Time.deltaTime) yield return null;
                Note((highway ? "highway" : "street") + " car hit at " + speed.ToString("0") + ": hit " + did + ", slid " + loose.ToString("0.0") + " s, knocked " + far.ToString("0.0") + " m off its lane, back after " + back.ToString("0.0") + " s (" + off.ToString("0.00") + " m off), then drove " + (c.transform.position - p1).magnitude.ToString("0") + " m in 4 s, y " + c.transform.position.y.ToString("0.0") + " from " + hitAt);
            }
            // Cut in front of one: does it brake for you?
            {
                Car c = null;
                for (float t = 0; t < 60 && c == null; t += Time.deltaTime) { yield return null; c = Traffic.TestCar(false); }
                if (c != null)
                {
                    float v0 = c.Speed, low = 99; bump = 0;
                    var f = c.transform.forward; var r = c.transform.right;
                    MyCar.transform.SetPositionAndRotation(c.transform.position + f * 16 - r * 12, Quaternion.LookRotation(r)); MyCar.Stop(); MyCar.Launch(9);
                    for (float t = 0; t < 1.6f; t += Time.deltaTime) { yield return null; low = Mathf.Min(low, c.Speed); }
                    Note("crossing in front: it went from " + v0.ToString("0.0") + " to " + low.ToString("0.0") + " m/s, hit " + bump.ToString("0.0"));
                }
            }
            Time.captureDeltaTime = 0; Rig.Cam.cullingMask = mask;
            Dash.ShotGas = -1; MyCar.Stop(); MyCar.Bumped -= onBump; MyCar.Spec = was;
        }
    }
}
