using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Screenshots and test drives of I-35 (OnlyShots "i35", 900-925): every ramp and both carriageways are
    /// driven for real, and i35-report.txt lists each road's length, steepest grade and tightest
    /// curve, plus where the car bumped, got stuck or left its road.
    public partial class Life
    {
        IEnumerator I35Shots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "i35-report.txt"), log.ToString()); }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.minute = 13 * 60; Save.money = Mathf.Max(Save.money, 20000);
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }

            var T = Town;
            foreach (var w in new[] { T.I35N, T.I35S })
            {
                float grade = 0, gAt = 0, turn = 9999, tAt = 0;
                for (int i = 1; i < w.P.Count; i++)
                {
                    var a = w.P[i - 1]; var b = w.P[i]; float run = new Vector2(b.x - a.x, b.z - a.z).magnitude;
                    if (run > 0.5f && Mathf.Abs(b.y - a.y) / run > grade) { grade = Mathf.Abs(b.y - a.y) / run; gAt = w.S[i]; }
                    if (i + 1 < w.P.Count)
                    {
                        var c = w.P[i + 1]; var d1 = b - a; var d2 = c - b; d1.y = d2.y = 0;
                        float ang = Vector3.Angle(d1, d2) * Mathf.Deg2Rad;
                        if (ang > 0.002f) { float r = (d1.magnitude + d2.magnitude) / 2 / ang; if (r < turn) { turn = r; tAt = w.S[i]; } }
                    }
                }
                Note(w.Name + " #" + w.Id + ": " + w.Len.ToString("0") + " m from " + w.P[0] + " to " + w.P[w.P.Count - 1] + ", steepest " + (grade * 100).ToString("0.0") + "% at " + gAt.ToString("0") + ", tightest " + turn.ToString("0") + " m at " + tAt.ToString("0"));
            }

            Rig.Bounds = new Rect(-3000, -3000, 6000, 6000);
            Rig.MaxDistanceOverride = 1400;
            float farWas = Rig.Cam.farClipPlane, fogA = RenderSettings.fogStartDistance, fogB = RenderSettings.fogEndDistance;
            void Far(float far, float f0, float f1) { Rig.Cam.farClipPlane = far; RenderSettings.fogStartDistance = f0; RenderSettings.fogEndDistance = f1; }
            You.Place(new Vector3(20, 0, -60), 0);
            Far(3200, 1400, 3000);
            Cam(new Vector3(60, 0, 50), 0, 80, 1100);
            yield return snap("900-i35-from-above", 4f);
            Cam(new Vector3(170, 0, -112), 0, 85, 260);
            yield return snap("901-grand-crossing-above", 3f);
            Cam(new Vector3(140, 0, 380), 0, 85, 330);
            yield return snap("902-north-end-above", 3f);
            Cam(new Vector3(240, 0, -280), 0, 85, 280);
            yield return snap("903-south-end-above", 3f);
            Far(1200, 500, 1100);
            Cam(new Vector3(170, 14, -112), 45, 14, 110);
            yield return snap("904-grand-crossing", 2.5f);
            Cam(new Vector3(170, 14, -112), 250, 6, 70);
            yield return snap("905-grand-crossing-low", 2.5f);
            Cam(new Vector3(232, 12, 290), 230, 16, 150);
            yield return snap("906-over-stack-arms", 2.5f);
            Cam(new Vector3(-60, 6, 450), 150, 18, 130);
            yield return snap("907-airport-end", 2.5f);
            Cam(new Vector3(270, 6, -330), 30, 18, 140);
            yield return snap("908-loop1-end", 2.5f);
            Cam(new Vector3(170, 8, -40), 200, 12, 90);
            yield return snap("909-over-route9", 2.5f);
            Far(farWas, fogA, fogB);

            // Down on Route 9 under the deck.
            You.Place(new Vector3(160.5f, 0, -60), 0);
            Rig.Bounds = Town.CamBounds;
            Rig.Mode = CameraRig.View.Chase; Rig.Walker = You.transform; Rig.FollowTarget = null; Rig.Snap();
            yield return snap("910-route9-under", 3f);

            yield return Drive("north", 2, new[] { T.I35N }, T.I35N.Len);
            yield return Drive("south", 2, new[] { T.I35S }, T.I35S.Len);

            // GPS from Palm Shores to the airport.
            MyCar.Stop();
            MyCar.transform.SetPositionAndRotation(new Vector3(296, 0, -455), Quaternion.Euler(0, 0, 0));
            SetWaypoint(new Vector3(-118, 0, 520), "Airport");
            yield return snap("920-gps-north", 3f);
            OpenMap();
            yield return snap("921-map", 2.5f);
            Hud.CloseModal();
            Dash.ShotGas = -1;
            ExitCar();

            Save.minute = 21 * 60 + 30;
            Rig.Bounds = new Rect(-3000, -3000, 6000, 6000);
            Far(1200, 500, 1100);
            Cam(new Vector3(170, 14, -112), 45, 14, 110);
            yield return snap("925-night-crossing", 4f);
            Far(farWas, fogA, fogB);
            Rig.MaxDistanceOverride = 0;

            IEnumerator Drive(string name, float from, Way[] ways, float to)
            {
                if (!InCar) { You.ResetAll(); EnterCar(); }
                Hud.CloseModal();
                var a = ways[0].At(from); var d0 = ways[0].Dir(from);
                MyCar.Fuel = 100;
                MyCar.Stop();
                MyCar.transform.SetPositionAndRotation(a + Vector3.up * 0.05f, Quaternion.LookRotation(d0));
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
                        if (last ? s >= to - 6 : s >= w.Len - 9 || (i + 1 < ways.Length && s > 3 && Joined(ways[i + 1], p, w.Dir(s)))) break;
                        var aim = w.At(Mathf.Min(s + 9 + Mathf.Abs(MyCar.Speed) * 0.45f, w.Len));
                        Dash.ShotSteer = GarageTour.Steer(p, MyCar.transform.eulerAngles.y, aim);
                        float top = Mathf.Abs(Dash.ShotSteer) > 0.6f ? 9 : last && to - s < 40 ? 7 : 22;
                        Dash.ShotGas = MyCar.Speed < top ? 1 : 0;
                        var on = w.At(s); float off = new Vector2(on.x - p.x, on.z - p.z).magnitude;
                        if (off > worst) worst = off;
                        lowGap = Mathf.Max(lowGap, Mathf.Abs(on.y - p.y));
                        still = Mathf.Abs(MyCar.Speed) < 0.5f ? still + Time.deltaTime : 0; clock += Time.deltaTime;
                        if (still > 8 || clock > 200) { Note("  STUCK on " + w.Name + " at " + p + " s " + s.ToString("0")); stuckOut = true; break; }
                        if (clock > nextShot && shot < 4)
                        {
                            nextShot = clock + 9; shot++;
                            ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? "shots/875-" + name + "-" + shot + ".png" : Path.Combine(folder, "915-" + name + "-" + shot + ".png"));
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
            bool Joined(Way n, Vector3 p, Vector3 dir)
            {
                float s = n.Near(p.x, p.z); var q = n.At(s);
                return s > 3 && s < 60 && Mathf.Abs(q.y - p.y) < 0.6f && new Vector2(q.x - p.x, q.z - p.z).magnitude < 6 && Vector3.Dot(n.Dir(s), dir) > 0.9f;
            }
        }
    }
}
