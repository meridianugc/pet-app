using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour of Palm Shores (shots 530-545).
    public partial class Life
    {
        IEnumerator PalmShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.minute = 16 * 60;
            Rig.Bounds = new Rect(-2000, -2000, 6000, 6000);
            float farWas = Rig.Cam.farClipPlane, fogA = RenderSettings.fogStartDistance, fogB = RenderSettings.fogEndDistance;
            Rig.Cam.farClipPlane = 1400; RenderSettings.fogStartDistance = 900; RenderSettings.fogEndDistance = 1400;
            Cam(new Vector3(160, 0, -600), 20, 40, 560);
            yield return snap("530-palm-shores-aerial", 4f);
            Cam(new Vector3(Town.FreewayX, 0, -440), 0, 26, 120);
            yield return snap("531-palm-freeway", 2.5f);
            Cam(new Vector3(Town.PierX, 0, -760), 330, 24, 170);
            yield return snap("532-sunset-pier", 3f);
            Cam(new Vector3(300, 0, -670), 10, 22, 90);
            yield return snap("533-main-beach", 2.5f);
            Cam(new Vector3(-300, 0, -640), 20, 30, 150);
            yield return snap("534-cliffside", 2.5f);
            Cam(new Vector3(100, 0, -560), 340, 34, 120);
            yield return snap("535-surf-town", 2f);
            Cam(new Vector3(650, 0, -700), 330, 28, 150);
            yield return snap("536-harbor", 2f);
            Cam(new Vector3(1000, 0, -560), 320, 22, 140);
            yield return snap("537-coast-highway", 2.5f);
            Cam(new Vector3(820, 0, -560), 300, 18, 110);
            yield return snap("538-coast-bridge", 2f);
            Rig.Cam.farClipPlane = farWas; RenderSettings.fogStartDistance = fogA; RenderSettings.fogEndDistance = fogB;

            // On the ground.
            Rig.Bounds = Town.CamBounds;
            You.Place(new Vector3(200, 0, -650), 180);
            Cam(new Vector3(200, 1, -650), 0, 18, 16);
            yield return snap("539-boardwalk-walk", 3f);
            You.Place(new Vector3(Town.PierX, 0, -700), 180);
            Cam(new Vector3(Town.PierX, 1, -700), 0, 16, 18);
            yield return snap("540-on-the-pier", 3f);
            Save.minute = 22 * 60;
            You.Place(new Vector3(520, 0, -546), 0);
            Cam(new Vector3(520, 1, -546), 180, 20, 26);
            yield return snap("541-the-strip-night", 3.5f);
            Save.minute = 16 * 60;
            OpenMap();
            yield return snap("542-map", 1.5f);
            Hud.CloseModal();
        }
    }
}
