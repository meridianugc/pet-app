using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Screenshots and test drives of I-10 (OnlyShots "i10", 860-889): every ramp and both decks are
    /// driven for real, and i10-report.txt lists each road's length, steepest grade and tightest
    /// curve, plus where the car bumped, got stuck or left its road.
    public partial class Life
    {
        IEnumerator I10Shots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "i10-report.txt"), log.ToString()); }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.minute = 13 * 60; Save.money = Mathf.Max(Save.money, 20000);
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }

            var T = Town;
            foreach (var w in new[] { T.I10E1, T.I10E2, T.I10E3, T.I10W1, T.I10W2, T.I10W3, T.I10X15, T.I10X18E, T.I10X18W })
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
            Cam(new Vector3(840, 0, -130), 0, 80, 1250);
            yield return snap("860-i10-from-above", 4f);
            Cam(new Vector3(-100, 0, -120), 0, 85, 330);
            yield return snap("861-west-end-from-above", 3f);
            Cam(new Vector3(820, 0, -150), 0, 85, 300);
            yield return snap("862-river-from-above", 3f);
            Cam(new Vector3(1700, 0, -140), 0, 85, 330);
            yield return snap("863-east-end-from-above", 3f);
            Far(1200, 500, 1100);
            Cam(new Vector3(-90, 8, -112), 60, 22, 170);
            yield return snap("864-west-unzip", 2.5f);
            Cam(new Vector3(300, 8, -112), 110, 14, 120);
            yield return snap("865-over-downtown", 2.5f);
            Cam(new Vector3(20, 4, -112), 80, 8, 60);
            yield return snap("866-main-st-towers", 2.5f);
            Cam(new Vector3(800, 8, -130), 210, 18, 230);
            yield return snap("867-river-s-curve", 2.5f);
            Cam(new Vector3(940, 6, -110), 140, 24, 120);
            yield return snap("868-exit-18-west", 2.5f);
            Cam(new Vector3(1200, 8, -140), 70, 16, 110);
            yield return snap("869-over-foundry", 2.5f);
            Cam(new Vector3(1650, 6, -140), 300, 18, 170);
            yield return snap("870-eastgate", 2.5f);
            Far(farWas, fogA, fogB);

            // Down in the street under the decks.
            You.Place(new Vector3(470, 0, -106.5f), 90);
            Rig.Bounds = Town.CamBounds;
            Rig.Mode = CameraRig.View.Chase; Rig.Walker = You.transform; Rig.FollowTarget = null; Rig.Snap();
            yield return snap("871-street-under", 3f);

            // The drives.
            yield return Drive("e-start-to-exit18", 2, new[] { T.I10E1, T.I10E2, T.I10X18E }, T.I10X18E.Len);
            yield return Drive("e-to-eastgate", T.I10E2.Near(1200, -140), new[] { T.I10E2, T.I10E3 }, T.I10E3.Len);
            yield return Drive("w-eastgate-to-exit18", 2, new[] { T.I10W1, T.I10W2, T.I10X18W }, T.I10X18W.Len);
            yield return Drive("w-to-exit15", T.I10W2.Near(1000, -140), new[] { T.I10W2, T.I10X15 }, T.I10X15.Len);
            yield return Drive("w-to-loop1", T.I10W2.Near(300, -112), new[] { T.I10W2, T.I10W3 }, T.I10W3.Len);

            // GPS from Main Street to Silver Bay and back.
            MyCar.Stop();
            MyCar.transform.SetPositionAndRotation(new Vector3(-160, 0, -330), Quaternion.Euler(0, 0, 0));
            SetWaypoint(new Vector3(1700, 0, 230), "Eastgate");
            yield return snap("880-gps-east", 3f);
            OpenMap();
            yield return snap("881-map", 2.5f);
            Hud.CloseModal();
            Dash.ShotGas = -1;
            ExitCar();

            Save.minute = 21 * 60 + 30;
            Rig.Bounds = new Rect(-3000, -3000, 6000, 6000);
            Far(1200, 500, 1100);
            Cam(new Vector3(300, 8, -112), 110, 14, 120);
            yield return snap("885-night-downtown", 4f);
            Cam(new Vector3(800, 8, -130), 210, 18, 230);
            yield return snap("886-night-river", 2.5f);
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
                // An even 30 frames a second however slow this machine draws, and it only draws the frames we keep.
                int mask = Rig.Cam.cullingMask; Rig.Cam.cullingMask = 0; Time.captureDeltaTime = 1 / 30f;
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
                        top = Mathf.Min(top, BendSpeed(w, s));
                        if (!last) { var n0 = ways[i + 1].At(0); float gap = w.Near(n0.x, n0.z) - s; if (gap > -20 && gap < 70) top = Mathf.Min(top, BendSpeed(ways[i + 1], -gap)); }
                        Dash.ShotGas = MyCar.Speed < top ? 1 : 0; Dash.ShotBrake = MyCar.Speed > top + 1.5f;
                        var on = w.At(s); float off = new Vector2(on.x - p.x, on.z - p.z).magnitude;
                        if (off > worst) worst = off;
                        lowGap = Mathf.Max(lowGap, Mathf.Abs(on.y - p.y));
                        still = Mathf.Abs(MyCar.Speed) < 0.5f ? still + Time.deltaTime : 0; clock += Time.deltaTime;
                        if (still > 8 || clock > 200) { Note("  STUCK on " + w.Name + " at " + p + " s " + s.ToString("0")); stuckOut = true; break; }
                        if (clock > nextShot && shot < 4)
                        {
                            nextShot = clock + 9; shot++;
                            Rig.Cam.cullingMask = mask; yield return null; yield return null;
                            ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? "shots/875-" + name + "-" + shot + ".png" : Path.Combine(folder, "875-" + name + "-" + shot + ".png"));
                            yield return null; yield return null; Rig.Cam.cullingMask = 0;
                        }
                        yield return null;
                    }
                }
                Dash.ShotGas = 0; Dash.ShotSteer = 0; Dash.ShotBrake = false;
                float w8 = 0;
                while (Mathf.Abs(MyCar.Speed) > 0.3f && w8 < 6) { w8 += Time.deltaTime; yield return null; }
                Rig.Cam.cullingMask = mask; Time.captureDeltaTime = 0;
                MyCar.Stop();
                MyCar.Bumped -= Bump;
                Note("  done " + !stuckOut + " in " + clock.ToString("0") + " s, bumps " + bumps + ", furthest from the middle " + worst.ToString("0.0") + ", height gap " + lowGap.ToString("0.0") + ", at " + MyCar.transform.position);
            }
            // How fast to be going now to make every bend in the next 70 m, braking gently for it like a person would.
            float BendSpeed(Way w, float s)
            {
                float best = 99;
                for (float a = Mathf.Max(s, 0); a < Mathf.Min(s + 70, w.Len - 6); a += 3)
                {
                    float bend = Vector3.Angle(w.Dir(a), w.Dir(a + 6)) * Mathf.Deg2Rad / 6;
                    if (bend < 0.004f) continue;
                    float v = Car.CornerSpeed(MyCar.Spec, 1 / bend) * 0.8f;
                    best = Mathf.Min(best, Mathf.Sqrt(v * v + 2 * 6 * (a - s)));
                }
                return best;
            }
            bool Joined(Way n, Vector3 p, Vector3 dir)
            {
                float s = n.Near(p.x, p.z); var q = n.At(s);
                return s > 3 && s < 60 && Mathf.Abs(q.y - p.y) < 0.6f && new Vector2(q.x - p.x, q.z - p.z).magnitude < 6 && Vector3.Dot(n.Dir(s), dir) > 0.9f;
            }
        }
    }
}
