using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    public partial class Life
    {
        /// Tour "halfcorners": the same views with the corner shading at full and at half size (OnePass.HalfCorners), and with none, at the
        /// size a warm phone draws. The report says how far apart the pictures are, next to how much the shading does at all.
        IEnumerator HalfCornersShots(Func<string, float, IEnumerator> snap, string folder)
        {
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            Save.day = 10; Save.minute = 14 * 60; Weather.Force = 0; MochiAway = true; if (Traffic != null) Traffic.gameObject.SetActive(false);
            Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Cam.fieldOfView = 60; Rig.Cam.nearClipPlane = 0.08f; sharpPin = 0.65f;
            bool shadows = OnlyShots == "smallshadows"; string report = "At launch: " + OnePass.Found + "\n"; int shot = 1780; Color32[] full = null;
            foreach (var (view, you, eye, look) in new[]
            {
                ("street", new Vector3(20, 0, -62), new Vector3(15.5f, 2.1f, -62.8f), new Vector3(60, 3, -58)),
                ("walls", new Vector3(20, 0, -62), new Vector3(24, 1.7f, -58), new Vector3(27, 1.2f, -48)),
                ("home", new Vector3(5, 0, 2), new Vector3(5, 1.6f, 2), new Vector3(9, 0.9f, 6)),
                ("home-back", new Vector3(5, 0, 2), new Vector3(5, 1.6f, 2), new Vector3(0, 0.8f, -2)),
                ("shore", new Vector3(150, 0, -684), new Vector3(146, 1.8f, -686), new Vector3(200, 0, -705)),
                ("trees", new Vector3(20, 0, -62), new Vector3(2, 4.5f, -70), new Vector3(20, 0, -50)),
            })
            {
                You.Place(you, 90); Rig.Focus = you; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                Time.timeScale = 1; yield return new WaitForSecondsRealtime(10); Time.timeScale = 0; OnePass.Now = OnePass.Way.Together;
                foreach (string how in shadows ? new[] { "full", "full-again", "small", "quarter" } : new[] { "full", "full-again", "half", "none" })
                {
                    if (shadows) { Lighting.SmallDots = how == "small" ? 3072 : how == "quarter" ? 2048 : 4096; for (int i = 0; i < 4; i++) yield return null; }
                    else { OnePass.HalfCorners = how == "half"; OnePass.Corners = how != "none"; }
                    yield return snap(shot + "-" + view + "-" + how, 1);
                    yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); var now = t.GetPixels32(); Destroy(t); if (how == "full") { full = now; continue; }
                    double sum = 0; int far = 0; for (int i = 0; i < now.Length; i++) { int d = Mathf.Abs(now[i].r - full[i].r) + Mathf.Abs(now[i].g - full[i].g) + Mathf.Abs(now[i].b - full[i].b); sum += d / 3.0; if (d > 24) far++; }
                    report += $"{view} {how}: {sum / now.Length:0.00} of 255 from full, {far * 100.0 / now.Length:0.00}% of dots over 8 off\n";
                }
                shot++;
            }
            OnePass.HalfCorners = OnePass.Corners = true; Lighting.SmallDots = 3072; sharpPin = 0; Time.timeScale = 1; System.IO.File.WriteAllText(System.IO.Path.Combine(folder, OnlyShots + "-report.txt"), report);
        }
    }
}
