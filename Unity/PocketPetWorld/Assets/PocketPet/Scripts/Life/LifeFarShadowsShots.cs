using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    public partial class Life
    {
        /// Tour "farshadows": the far shadow slices drawn every picture and by turns (Lighting.FarInTurn), standing still, driving, walking,
        /// turning and after a jump. Every way ends at the very same spot, so the pictures should match but for what moved by itself.
        IEnumerator FarShadowsShots(Func<string, float, IEnumerator> snap, string folder)
        {
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            Save.day = 10; Save.minute = 16 * 60; Weather.Force = 0; MochiAway = true; if (Traffic != null) Traffic.gameObject.SetActive(false);
            Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Cam.fieldOfView = 60; Rig.Cam.nearClipPlane = 0.08f; sharpPin = 0.65f;
            string report = ""; int shot = 1790, bad = 0; Color32[] full = null; float again = 0;
            foreach (var (view, you, eye, look) in new[]
            {
                ("street", new Vector3(20, 0, -62), new Vector3(15.5f, 2.1f, -62.8f), new Vector3(60, 3, -58)),
                ("shore", new Vector3(150, 0, -684), new Vector3(146, 1.8f, -686), new Vector3(200, 0, -705)),
            })
            {
                You.Place(you, 90); Rig.Focus = you; var turned = Quaternion.LookRotation(look - eye); Rig.Cam.transform.SetPositionAndRotation(eye, turned);
                Time.timeScale = 1; yield return new WaitForSecondsRealtime(10); Time.timeScale = 0;
                foreach (var (move, step, turn) in new[] { ("still", 0f, 0f), ("drive", 0.75f, 0f), ("walk-and-look", 0.05f, 0.4f), ("quick-turn", 0f, 4f), ("jump", 60f, 0f) })
                {
                    foreach (string how in new[] { "full", "full-again", "turns" })
                    {
                        Lighting.FarInTurn = how == "turns"; float kept = Lighting.FarKept; float began = Time.realtimeSinceStartup; int steps = move == "jump" ? 1 : 24;
                        for (int i = steps; i >= 0; i--)
                        {
                            var way = turned * Quaternion.Euler(0, turn * i, 0);
                            Rig.Cam.transform.SetPositionAndRotation(eye - (turned * Vector3.forward) * (step * i), way); yield return null;
                        }
                        // The last picture of the way itself, not one drawn after standing still.
                        yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); var now = t.GetPixels32(); Destroy(t);
                        float ms = (Time.realtimeSinceStartup - began) * 1000 / (steps + 1); kept = Lighting.FarKept - kept;
                        if (how == "full") { full = now; report += $"{view} {move} full: {ms:0} ms a picture\n"; }
                        else
                        {
                            double sum = 0; int far = 0; for (int i = 0; i < now.Length; i++) { int d = Mathf.Abs(now[i].r - full[i].r) + Mathf.Abs(now[i].g - full[i].g) + Mathf.Abs(now[i].b - full[i].b); sum += d / 3.0; if (d > 24) far++; }
                            float off = (float)(sum / now.Length); if (how == "full-again") again = off;
                            bool turnsWork = how != "turns" || (move == "quick-turn" || move == "jump" || kept >= steps / 2 - 2), ok = turnsWork && off < again + 0.4f; if (!ok) bad++;
                            report += $"{view} {move} {how}: {off:0.00} of 255 from full, {far * 100.0 / now.Length:0.00}% of dots over 8 off, a slice kept in {kept:0} of {steps + 1}, {ms:0} ms a picture{(how == "turns" ? ok ? " PASS" : " FAIL" : "")}\n";
                        }
                        // All three, so each way starts out just as rested as the one before.
                        yield return snap(shot + "-" + view + "-" + move + "-" + how, 1);
                    }
                    shot++;
                }
            }
            Lighting.FarInTurn = true; sharpPin = 0; Time.timeScale = 1; report += bad == 0 ? "ALL PASS\n" : bad + " FAILED\n";
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "farshadows-report.txt"), report);
        }
    }
}
