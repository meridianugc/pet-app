using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "closeshade" (pictures 1540-1559): you from close by on Main Street, once for every way of drawing the
    /// corner shading and shadow edges. "viewsshade" leaves people out, and hair is where half-size shading shows first.
    public partial class Life
    {
        IEnumerator CloseShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            Save.day = 10; Save.minute = 18.3f * 60; Weather.Force = 0;
            Hud.Safe.gameObject.SetActive(false); MochiAway = true;
            if (Traffic != null) Traffic.gameObject.SetActive(false);
            var at = new Vector3(20, 0, -62);
            You.Place(at, 90);
            Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = at;
            Rig.Cam.fieldOfView = 50; Rig.Cam.nearClipPlane = 0.08f;
            yield return new WaitForSecondsRealtime(6);
            foreach (var a in FindObjectsByType<Avatar>(FindObjectsSortMode.None)) if (a != You.Look) a.gameObject.SetActive(false);
            Time.timeScale = 0;
            int shot = 1540;
            foreach (var (view, back, side, up) in new[] { ("behind", -1.5f, -0.35f, 1.75f), ("beside", 0.2f, 1.6f, 1.6f), ("face", 1.5f, 0.5f, 1.6f), ("street", -4.5f, -0.8f, 2.1f) })
            {
                var p = You.transform.position; var eye = p + You.transform.forward * back + You.transform.right * side + Vector3.up * up;
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(p + Vector3.up * 1.45f - eye));
                for (int way = 0; way < Lighting.Ways.Length; way++)
                {
                    Lighting.ShadeAs(way);
                    yield return snap(shot + "-" + view + "-" + way + "-" + Lighting.Ways[way], 1);
                }
                shot++;
            }
            Lighting.FastShade(true); Time.timeScale = 1;
        }

        /// Test tour "sharp" (pictures 1740-1749), at the phone's own size: the same moment drawn at full size and at each
        /// smaller size FSR brings back up, close by and down the street.
        IEnumerator SharpShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            Save.day = 10; Save.minute = 14 * 60; Weather.Force = 0; MochiAway = true;
            if (Traffic != null) Traffic.gameObject.SetActive(false);
            var at = new Vector3(20, 0, -62);
            You.Place(at, 90);
            Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = at;
            Rig.Cam.fieldOfView = 55; Rig.Cam.nearClipPlane = 0.08f;
            yield return new WaitForSecondsRealtime(6);
            int shot = 1740;
            foreach (var (view, eye, look) in new[] { ("face", new Vector3(21.5f, 1.6f, -61.5f), new Vector3(20, 1.45f, -62)), ("street", new Vector3(14, 2.1f, -62.5f), new Vector3(60, 3, -58)), ("mountains", new Vector3(-60, 9, -62), new Vector3(-400, 30, 20)) })
            {
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                Time.timeScale = 1; yield return new WaitForSecondsRealtime(4); Time.timeScale = 0;
                foreach (float scale in new[] { 1, 0.75f, 0.7f, 0.65f }) foreach (bool one in new[] { false, true })
                    {
                        if (one && scale == 1) continue;
                        // "-one": brought up in one step (OnePass.Up) instead of FSR's three.
                        sharpPin = scale; Lighting.DrawAt(scale); OnePass.OneUp = one; yield return snap(shot + "-" + view + "-" + Mathf.RoundToInt(scale * 100) + (one ? "-one" : ""), 1);
                    }
                shot++;
            }
            OnePass.OneUp = true; sharpPin = 0; Time.timeScale = 1;
        }
        float sharpPin;

        /// Test tour "onepass" (pictures 1750-1769): the same frozen moment with the world drawn in pieces, as it was, and in
        /// one go (OnePass.cs), with the edges smoothed four times as on the phone. Water most of all: it reads the last depth.
        IEnumerator OnePassShots(Func<string, float, IEnumerator> snap, string folder)
        {
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            Save.day = 10; Save.minute = 14 * 60; Weather.Force = 0; MochiAway = true;
            if (Traffic != null) Traffic.gameObject.SetActive(false);
            Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null;
            Rig.Cam.fieldOfView = 60; Rig.Cam.nearClipPlane = 0.08f; sharpPin = 1;
            var asset = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            string report = "At launch: " + OnePass.Found + "\n"; int shot = 1750;
            foreach (var (view, you, eye, look) in new[]
            {
                ("street", new Vector3(20, 0, -62), new Vector3(15.5f, 2.1f, -62.8f), new Vector3(60, 3, -58)),
                ("shore", new Vector3(150, 0, -684), new Vector3(146, 1.8f, -686), new Vector3(200, 0, -705)),
                ("harbor", new Vector3(604, 0, -668), new Vector3(604, 1.9f, -690), new Vector3(630, 0, -712)),
                ("coast", new Vector3(1000, 0, -560), new Vector3(1000, 14, -770), new Vector3(1050, 5, -650)),
                ("above-sea", new Vector3(300, 0, -640), new Vector3(300, 25, -800), new Vector3(260, 8, -600)),
            })
            {
                You.Place(you, 90); Rig.Focus = you;
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                Time.timeScale = 1; yield return new WaitForSecondsRealtime(10); Time.timeScale = 0;
                foreach (int looks in new[] { 1, 4 })
                {
                    asset.msaaSampleCount = looks; OnePass.Keep = System.IO.Path.Combine(folder, shot + "-" + view + "-" + looks + "-looks-check");
                    yield return OnePass.Check(line => report += view + ": " + line + "\n");
                    foreach (var way in new[] { OnePass.Way.Apart, OnePass.Way.Together }) { OnePass.Now = way; yield return snap(shot + "-" + view + "-" + looks + "-looks-" + way, 1); }
                }
                // On the move, 12 m/s sideways: the water's edge has to stay where the shore is.
                Time.timeScale = 1; float until = Time.realtimeSinceStartup + 6; var side = Rig.Cam.transform.right;
                IEnumerator Slide() { while (Time.realtimeSinceStartup < until) { Rig.Cam.transform.position += side * 0.2f; yield return null; } }
                var going = StartCoroutine(Slide()); yield return snap(shot + "-" + view + "-moving", 0.5f); StopCoroutine(going);
                shot++;
            }
            OnePass.Keep = null; asset.msaaSampleCount = 1; sharpPin = 0; Time.timeScale = 1;
            Debug.Log("[PocketPet] ONEPASS\n" + report); System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "onepass-report.txt"), report);
        }
    }
}
