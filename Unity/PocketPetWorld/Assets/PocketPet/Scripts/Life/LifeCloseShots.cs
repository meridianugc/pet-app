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
                foreach (float scale in new[] { 1, 0.9f, 0.8f, 0.7f, 0.6f }) { sharpPin = scale; Lighting.DrawAt(scale); yield return snap(shot + "-" + view + "-" + Mathf.RoundToInt(scale * 100), 1); }
                shot++;
            }
            sharpPin = 0; Time.timeScale = 1;
        }
        float sharpPin;
    }
}
