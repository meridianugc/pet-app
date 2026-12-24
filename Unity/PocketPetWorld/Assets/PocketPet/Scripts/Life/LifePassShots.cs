using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test drives over Pinecrest Pass, both ways in both lanes, written to pass-report.txt: how often
    /// the car left the ground and the sharpest jolt. Then pictures at the hairpins (shots 1000-1004).
    public partial class Life
    {
        IEnumerator PassShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "pass-report.txt"), log.ToString()); }
            Hud.CloseModal();
            You.ResetAll();
            Save.minute = 14 * 60; Save.day = 9;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            Rig.Bounds = Town.CamBounds;
            You.Place(MyCar.DriverDoor, 0);
            yield return null;
            EnterCar();
            Traffic.Paused = true;
            var was = MyCar.Spec; MyCar.Spec = Car.Lineup[13];
            Dash.ShotGas = 0; Dash.ShotSteer = 0;
            var back = (Vector2[])Mtn.Pass.P.Clone(); Array.Reverse(back);
            int seen = Rig.Cam.cullingMask;

            void Start(System.Collections.Generic.List<Vector2> lane, float s, float speed)
            {
                var p = LaneAt(lane, s, out var d);
                MyCar.transform.SetPositionAndRotation(new Vector3(p.x, PocketPet.Town.GroundY(p.x, p.y, 99), p.y), Quaternion.LookRotation(new Vector3(d.x, 0, d.y)));
                MyCar.Stop(); MyCar.Launch(speed); MyCar.Fuel = 100; Rig.Snap();
            }
            // Steer for a point down the lane, and hold the speed.
            float Follow(System.Collections.Generic.List<Vector2> lane, float s, float speed)
            {
                var c = new Vector2(MyCar.transform.position.x, MyCar.transform.position.z);
                float best = 1e9f, at = s;
                for (float k = s; k < s + 12; k += 0.5f) { float d = (LaneAt(lane, k, out _) - c).magnitude; if (d < best) { best = d; at = k; } }
                var aim = LaneAt(lane, at + 5 + Mathf.Abs(MyCar.Speed) * 0.8f, out _) - c;
                float turn = Mathf.DeltaAngle(MyCar.transform.eulerAngles.y, Mathf.Atan2(aim.x, aim.y) * Mathf.Rad2Deg);
                Dash.ShotSteer = Mathf.Clamp(turn / 22f, -1, 1);
                float top = Mathf.Min(speed, BendSpeed(lane, at));
                Dash.ShotGas = MyCar.Speed < top ? 1 : 0; Dash.ShotBrake = MyCar.Speed > top + 0.5f;
                return at;
            }
            // How fast to be going now to make every bend in the next 70 m, braking for it like a person would
            // and staying slow until the bend is behind the car. Tires hold about half as much on snow.
            float BendSpeed(System.Collections.Generic.List<Vector2> lane, float s)
            {
                float best = 99;
                for (float a = Mathf.Max(0, s - 12); a < s + 70; a += 3)
                {
                    var spot = LaneAt(lane, a, out var d0); LaneAt(lane, a + 10, out var d1);
                    float bend = Vector2.Angle(d0, d1) * Mathf.Deg2Rad / 10;
                    if (bend < 0.004f) continue;
                    float v = Car.CornerSpeed(MyCar.Spec, 1 / bend) * 0.8f;
                    if (Mtn.Snowy(new Vector3(spot.x, 0, spot.y))) v *= Mathf.Sqrt(MyCar.Spec.OffRoad ? 0.8f : 0.55f);
                    best = Mathf.Min(best, Mathf.Sqrt(v * v + 2 * 4 * Mathf.Max(0, a - s - 4)));
                }
                return best;
            }

            // Tours pass1 to pass4 each take two of the eight drives, side by side; plain "pass" does them all.
            int part = OnlyShots.Length > 4 ? OnlyShots[4] - '1' : -1, run = 0;
            foreach (var up in new[] { true, false })
                foreach (var off in new[] { 4.3f, 1.8f })
                    foreach (var speed in new[] { 14f, 20f })
                    {
                        if (part >= 0 && run++ / 2 != part) continue;
                        var lane = Lane(up ? Mtn.Pass.P : back, 0, off);
                        float total = LaneLength(lane) - 12, s = 300, t = 0, jolt = 0, lastVy = 0, last = 0, wide = 0;
                        if (!up) s = 5;
                        float stop = up ? total : total - 295;
                        int air = 0; bool flew = false; string where = "", worst = "";
                        Start(lane, s, speed);
                        last = MyCar.transform.position.y;
                        Rig.Cam.cullingMask = 0;            // nothing to draw: the drive runs quicker
                        Time.captureDeltaTime = 1 / 30f;
                        while (s < stop && t < 240)
                        {
                            s = Follow(lane, s, speed);
                            yield return null;
                            t += Time.deltaTime;
                            var p = MyCar.transform.position;
                            float vy = (p.y - last) / Mathf.Max(Time.deltaTime, 1e-4f); last = p.y;
                            string here = " (" + p.x.ToString("0") + ", " + p.z.ToString("0") + ")";
                            if (t > 0.2f && Mathf.Abs(vy - lastVy) > jolt) { jolt = Mathf.Abs(vy - lastVy); worst = here; }
                            lastVy = vy;
                            if (MyCar.Airborne && !flew) { air++; where += here; }
                            flew = MyCar.Airborne;
                            wide = Mathf.Max(wide, (LaneAt(lane, s, out _) - new Vector2(p.x, p.z)).magnitude);
                        }
                        Time.captureDeltaTime = 0; Rig.Cam.cullingMask = seen;
                        Note((up ? "up and over" : "back to the city") + ", lane " + off.ToString("0.0") + ", " + (speed * 2.237f).ToString("0") + " mph: " + (s >= stop ? "finished" : "STUCK at " + s.ToString("0")) + " in " + t.ToString("0") + " s, left the ground " + air + " times" + where
                            + ", sharpest change " + jolt.ToString("0.00") + " m/s in a frame at" + worst + ", up to " + wide.ToString("0.0") + " m off the lane");
                    }

            // Pictures: into each hairpin, and past the overlook.
            var right = Lane(Mtn.Pass.P, 0, 4.3f);
            var shots = new[] { ("1000-first-hairpin", 470f), ("1001-second-hairpin", 640f), ("1002-third-hairpin", 780f), ("1003-overlook", 1175f), ("1004-into-the-valley", 1600f) };
            if (part <= 0) foreach (var (name, at) in shots)
            {
                Start(right, at, 0); Dash.ShotGas = 0; Dash.ShotSteer = 0; Dash.ShotBrake = false;
                yield return snap(name, 2f);
            }
            Dash.ShotGas = -1; Dash.ShotBrake = false; MyCar.Stop(); MyCar.Spec = was; Traffic.Paused = false;
        }
    }
}
