using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// Cloud screenshots for the light, surfaces and Main Street (OnlyShots "detail").
    public partial class Life
    {
        IEnumerator DetailShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new System.Text.StringBuilder();
            void Hold(Vector3 eye, Vector3 target, float fov = 55)
            {
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = target; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.08f;
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            }
            void At(float hour) { Save.minute = hour * 60; }
            IEnumerator Shot(string name, float wait = 2f)
            {
                yield return snap(name, wait);
                log.AppendLine($"{name}: {(Perf != null ? Perf.Fps : 0):0} fps, {PerfLog.UsedGb:0.00} GB");
            }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.day = 10; At(13); Save.money = 20000;
            Rig.Bounds = Town.CamBounds;
            CameraRig.ThirdPerson = true;
            // Main Street at eye level through the day.
            You.Place(new Vector3(-30, 0, -56.7f), 90);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = 90; Rig.Snap();
            yield return Shot("900-main-noon", 5f);
            Hold(new Vector3(-40, 1.65f, -56.6f), new Vector3(10, 2.6f, -60));
            yield return Shot("901-main-eye");
            At(18.6f);
            yield return Shot("902-main-golden", 7f);
            Hold(new Vector3(24, 1.65f, -56.6f), new Vector3(-30, 3f, -62));
            yield return Shot("903-main-into-sun");
            At(22);
            yield return Shot("904-main-night", 7f);
            Hold(new Vector3(-20, 1.6f, -58), new Vector3(-20, 14, 40));
            yield return Shot("905-night-sky");
            At(11);
            // Up close: road, curb, sidewalk, wall.
            Hold(new Vector3(-8, 1.1f, -58.6f), new Vector3(-6.2f, 0, -57.2f));
            yield return Shot("906-curb-close", 7f);
            Hold(new Vector3(-8, 1.6f, -57.4f), new Vector3(-6, 1.6f, -53));
            yield return Shot("907-wall-close");
            // Home, inside and out.
            Hold(new Vector3(-3, 2.2f, -12), new Vector3(6, 1.2f, 0));
            yield return Shot("908-home-front");
            You.Place(new Vector3(4.5f, 0, 1.8f), 180);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Bounds = new Rect(-10, -20, 46, 38); Rig.Focus = Home.Center; Rig.Yaw = 28; Rig.Pitch = 50; Rig.Distance = 16; Rig.Snap();
            yield return Shot("909-home-inside", 3f);
            Hold(new Vector3(1.2f, 1.55f, 0.8f), new Vector3(6, 0.9f, 4));
            yield return Shot("910-living-eye");
            Rig.Bounds = Town.CamBounds;
            // Paint, glass and chrome.
            Hold(new Vector3(117.5f, 1.5f, -47), new Vector3(125, 0.7f, -41));
            yield return Shot("911-car-lot");
            // Water.
            Hold(new Vector3(PocketPet.Town.PierX - 34, 2f, -716), new Vector3(PocketPet.Town.PierX, 1, -800));
            yield return Shot("912-beach");
            Hold(new Vector3(-80, 1.8f, -47), new Vector3(-80, 0, -66));
            yield return Shot("913-pond");
            At(18.4f);
            Hold(new Vector3(PocketPet.Town.PierX - 60, 14f, -690), new Vector3(PocketPet.Town.PierX + 40, 0, -830));
            yield return Shot("914-sea-golden", 7f);
            // The whole town, to see how far the view carries.
            At(15);
            Hold(new Vector3(-20, 46, -170), new Vector3(60, 0, -20));
            yield return Shot("915-town-high", 7f);
            // The highway from a car's height.
            Hold(new Vector3(200, 2.2f, -60), new Vector3(200, 3, 60));
            yield return Shot("916-highway");
            PocketPet.Surf.Wet = 1;
            Hold(new Vector3(-40, 1.65f, -60.6f), new Vector3(10, 2.2f, -62));
            yield return Shot("917-wet-road");
            PocketPet.Surf.Wet = 0;
            Rig.Mode = CameraRig.View.Overview;
            File.WriteAllText(Path.Combine(folder, "detail-report.txt"), log.ToString());
        }
    }
}
