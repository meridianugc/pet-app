using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Screenshots and test drives of I-25 and I-45 (OnlyShots "diag", 930-955): every ramp and both carriageways are
    /// driven for real, and diag-report.txt lists each road's length, steepest grade and tightest
    /// curve, plus where the car bumped, got stuck or left its road.
    public partial class Life
    {
        IEnumerator DiagShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "diag-report.txt"), log.ToString()); }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.minute = 13 * 60; Save.money = Mathf.Max(Save.money, 20000);
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }

            var T = Town;
            foreach (var w in new[] { T.I25N, T.I25S, T.I45S, T.I45N })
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
            Cam(new Vector3(500, 0, 0), 0, 80, 1500);
            yield return snap("930-diagonals-from-above", 4f);
            Cam(new Vector3(170, 0, -112), 0, 85, 280);
            yield return snap("931-grand-crossing-above", 3f);
            Far(1200, 500, 1100);
            Cam(new Vector3(170, 16, -112), 30, 16, 150);
            yield return snap("932-grand-crossing", 2.5f);
            Cam(new Vector3(170, 16, -112), 200, 10, 120);
            yield return snap("933-grand-crossing-south", 2.5f);
            Cam(new Vector3(170, 2, -112), 120, -8, 40);
            yield return snap("934-crossing-from-below", 2.5f);
            Cam(new Vector3(520, 10, -390), 300, 14, 120);
            yield return snap("935-i45-over-loop-south", 2.5f);
            Cam(new Vector3(820, 10, 250), 220, 18, 220);
            yield return snap("936-i25-over-river", 2.5f);
            Cam(new Vector3(-120, 4, -334), 60, 16, 110);
            yield return snap("937-i25-loop-west-end", 2.5f);
            Cam(new Vector3(-120, 4, 200), 120, 16, 120);
            yield return snap("938-i45-stack-road-end", 2.5f);
            Cam(new Vector3(1780, 4, 380), 300, 16, 130);
            yield return snap("939-i25-eastgate-end", 2.5f);
            Cam(new Vector3(1180, 4, -420), 300, 16, 130);
            yield return snap("940-i45-coast-end", 2.5f);
            Far(farWas, fogA, fogB);

            yield return Drive("i25-north", 2, new[] { T.I25N }, T.I25N.Len);
            yield return Drive("i25-south", 2, new[] { T.I25S }, T.I25S.Len);
            yield return Drive("i45-south", 2, new[] { T.I45S }, T.I45S.Len);
            yield return Drive("i45-north", 2, new[] { T.I45N }, T.I45N.Len);

            // GPS from Loop 1 West to Eastgate.
            MyCar.Stop();
            MyCar.transform.SetPositionAndRotation(new Vector3(-166, 0, -380), Quaternion.Euler(0, 0, 0));
            SetWaypoint(new Vector3(1850, 0, 330), "Eastgate");
            yield return snap("950-gps-eastgate", 3f);
            OpenMap();
            yield return snap("951-map", 2.5f);
            Hud.CloseModal();
            Dash.ShotGas = -1;
            ExitCar();

            Save.minute = 21 * 60 + 30;
            Rig.Bounds = new Rect(-3000, -3000, 6000, 6000);
            Far(1200, 500, 1100);
            Cam(new Vector3(170, 16, -112), 30, 16, 150);
            yield return snap("955-night-crossing", 4f);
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
                            ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? "shots/875-" + name + "-" + shot + ".png" : Path.Combine(folder, "945-" + name + "-" + shot + ".png"));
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
