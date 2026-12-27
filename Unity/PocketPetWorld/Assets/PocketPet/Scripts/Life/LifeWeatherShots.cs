using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Cloud pictures of a shower: noon and night, on foot and at the wheel (OnlyShots "weather").
    public partial class Life
    {
        IEnumerator WeatherShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1);
            Save.day = 10; Save.money = 20000; Rig.Bounds = Town.CamBounds; CameraRig.ThirdPerson = true;
            void At(float hour) { Save.minute = hour * 60; }
            void Hold(Vector3 eye, Vector3 to, float fov = 58) { Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(to - eye)); }
            var main = new Vector3(-20, 0, -57.2f);
            At(14); You.Place(main, 90); Weather.Force = 0; Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Snap(); yield return new WaitForSeconds(1);
            Hold(new Vector3(-40, 1.65f, -60.6f), new Vector3(10, 2.2f, -62));
            yield return snap("530-dry", 4f);
            Weather.Force = 0.6f;
            yield return snap("531-rain-main", 6f);
            Hold(new Vector3(-22, 0.5f, -60), new Vector3(-10, 0.05f, -61), 45);
            yield return snap("532-splashes", 2f);
            // Someone with an umbrella, from the front and the side.
            Avatar walker = null; if (Traffic != null) foreach (var a in Traffic.People) if (a != null && a.isActiveAndEnabled && a.GetComponent<Umbrella>() != null) { walker = a; break; }
            if (walker != null)
            {
                var t = walker.transform;
                IEnumerator Beside(float ahead, float right)      // people keep walking, so the camera walks along
                {
                    while (true) { Hold(t.position + t.forward * ahead + t.right * right + Vector3.up * 1.5f, t.position + Vector3.up * 1.25f, 42); yield return null; }
                }
                var follow = StartCoroutine(Beside(2.6f, 0.7f));
                yield return snap("533-umbrella", 0.1f);
                StopCoroutine(follow);
                follow = StartCoroutine(Beside(0.6f, 2.6f));
                yield return snap("534-umbrella-side", 0.1f);
                StopCoroutine(follow);
            }
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = 90; Rig.Snap();
            yield return snap("535-over-shoulder", 2f);
            Weather.Force = 1;
            Hold(new Vector3(-40, 1.65f, -60.6f), new Vector3(10, 3.2f, -62));
            yield return snap("536-storm", 4f);
            At(21.5f);
            yield return snap("537-storm-night", 7f);
            You.Place(new Vector3(532, 0, 283), 0); Rig.Snap();
            Hold(new Vector3(530, 1.8f, 285), new Vector3(500, 14, 325), 70);
            yield return snap("538-downtown-night", 8f);
            Hold(new Vector3(0, 40, -170), new Vector3(60, 0, -20)); You.Place(main, 90); At(15);
            yield return snap("539-town-high", 6f);
            // At the wheel.
            Weather.Force = 0.7f; Save.carClaimed = true; RebuildCar();
            You.Place(new Vector3(-30, 0, -60), 90); Rig.FollowTarget = You.transform; EnterCar();
            MyCar.transform.SetPositionAndRotation(new Vector3(-60, 0, -62), Quaternion.Euler(0, 90, 0)); MyCar.Stop();
            Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Yaw = 0; Rig.LookPitch = 14; Rig.Snap();
            yield return snap("540-driving", 2.5f);
            ExitCar(); Weather.Force = -1;
        }
    }
}
