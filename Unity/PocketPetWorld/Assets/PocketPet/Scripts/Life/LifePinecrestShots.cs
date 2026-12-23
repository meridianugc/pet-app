using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour of Pinecrest, part 1 (shots 540-594).
    public partial class Life
    {
        IEnumerator PineShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.minute = 14 * 60;
            Rig.Bounds = new Rect(-3000, -2000, 6000, 6000);
            pineViewLock = true;
            float farWas = Rig.Cam.farClipPlane, fogA = RenderSettings.fogStartDistance, fogB = RenderSettings.fogEndDistance;
            Rig.Cam.farClipPlane = 1800; RenderSettings.fogStartDistance = 900; RenderSettings.fogEndDistance = 1700;
            // Close up first, from where you'd stand: these are the ones to judge the detail by.
            Rig.Cam.farClipPlane = 1400; RenderSettings.fogStartDistance = 250; RenderSettings.fogEndDistance = 1100;
            var close = new (string name, Vector3 at, float yaw, float pitch, float dist)[]
            {
                ("540-main-street-west", new Vector3(-1190, 2.6f, 299), 270, 4, 12),
                ("541-main-street-east", new Vector3(-1230, 2.6f, 299), 90, 4, 12),
                ("542-north-shops", new Vector3(-1200, 2.6f, 308), 330, 4, 12),
                ("543-south-shops", new Vector3(-1200, 2.6f, 291), 210, 4, 12),
                ("544-town-square", new Vector3(-1134, 3.4f, 280), 160, 6, 22),
                ("545-pines", new Vector3(-1466, 2.5f, 392), 300, 3, 14),
                ("546-lodge-road", new Vector3(-1440, 3, 330), 270, 5, 22),
                ("547-lake-dock", new Vector3(-1360, 1, 108), 200, 9, 18),
                ("548-rink", new Vector3(-1185, 1, -4), 180, 10, 18),
                ("549-hot-springs", new Vector3(-1224, 1, -12), 200, 14, 15),
                ("550-glamp-dome", new Vector3(-1196, 1.6f, 46), 0, 6, 13),
                ("551-sawmill", new Vector3(-1300, 2, -72), 200, 8, 24),
                ("552-lift-station", new Vector3(-1493, 3, 300), 250, 5, 18),
                ("553-snowcat", new Vector3(-1474, 1.4f, 380), 330, 8, 11),
                ("554-mine", new Vector3(-1495, 2, -122), 262, 6, 9),
                ("555-lodge-deck", new Vector3(-1475, 1.2f, 344), 70, 8, 17),
                ("556-campground", new Vector3(-1422, 0.8f, -56), 20, 10, 16),
                ("557-lookout", Town.LookoutTop, 250, 2, 24),
                ("558-falls", Vector3.Lerp(Town.FallsView + Vector3.up * 2, Town.FallsTop - Vector3.up * 6, 0.7f), Town.FallsWater.eulerAngles.y + 200, 24, 30),
                ("561-side-walls", new Vector3(-1162, 4, 284), 290, 4, 16),
                ("559-mesa", new Vector3(Mtn.Mesa.xMin + 30, Mtn.MesaH + 1.5f, Mtn.Mesa.center.y + 7), 300, 8, 18),
            };
            foreach (var c in close) { Cam(c.at, c.yaw, c.pitch, c.dist); yield return snap(c.name, 3f); }
            if (Town.PineFestival != null) { int day = Save.day; while (!FestivalOn(Save)) Save.day++; yield return null; Cam(Town.RinkC + new Vector3(0, 2, Town.RinkHZ + 9), 0, 6, 17); yield return snap("560-festival-ice", 2.5f); Save.day = day; }
            Save.minute = 20 * 60;
            foreach (int i in new[] { 0, 4, 8, 10 }) { var c = close[i]; Cam(c.at, c.yaw, c.pitch, c.dist); yield return snap(c.name.Replace("54", "57").Replace("55", "58") + "-night", 3f); }
            Save.minute = 14 * 60;
            Rig.Cam.farClipPlane = 1800; RenderSettings.fogStartDistance = 900; RenderSettings.fogEndDistance = 1700;
            // From the air: the whole valley, then the switchbacks.
            Cam(new Vector3(-1050, 20, 160), 70, 30, 760);
            yield return snap("580-pinecrest-aerial", 4f);
            Cam(new Vector3(-720, 25, 300), 200, 36, 420);
            yield return snap("581-pass-switchbacks", 3f);
            Cam(new Vector3(-420, 0, 400), 270, 16, 150);
            yield return snap("582-leaving-the-city", 3f);
            RenderSettings.fogStartDistance = 300; RenderSettings.fogEndDistance = 1200;
            Cam(new Vector3(-850, Mtn.H(-850, 430) + 3, 430), 20, 22, 60);
            yield return snap("583-summit-snow-shed", 2.5f);
            Cam(new Vector3(-630, Mtn.H(-630, 210) + 2, 210), 20, 16, 55);
            yield return snap("584-hairpin-lookout", 2.5f);
            Cam(new Vector3(-940, Mtn.H(-940, 357) + 2, 357), 250, 14, 40);
            yield return snap("585-pinecrest-overlook", 2.5f);
            Cam(new Vector3(-915, Mtn.H(-915, 40) + 2, 40), 30, 18, 70);
            yield return snap("586-truck-ramp", 2.5f);
            Cam(new Vector3(-820, Mtn.H(-820, -160) + 2, -160), 300, 22, 90);
            yield return snap("587-old-logging-road", 2.5f);
            // Driving up the pass.
            if (MyCar != null)
            {
                if (!InCar) EnterCar();
                var at = new Vector3(-640 + 4.3f, 0, 330); at.y = Town.GroundY(at.x, at.z, 99);
                MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 180, 0));
                Rig.Snap();
                Dash.ShotGas = 0.8f; Dash.ShotSteer = 0;
                yield return snap("588-driving-the-pass", 3f);
                Dash.ShotGas = 0; MyCar.Stop(); Dash.ShotGas = -1;
                ExitCar();
            }
            // In town.
            Rig.Cam.farClipPlane = 1400; RenderSettings.fogStartDistance = 250; RenderSettings.fogEndDistance = 1100;
            Cam(new Vector3(-1180, 3, Town.PineMainZ), 270, 12, 70);
            yield return snap("589-main-street", 3f);
            Cam(new Vector3(-1330, 1, 95), 20, 20, 110);
            yield return snap("590-crystal-lake", 2.5f);
            You.Place(Town.PineDinerDoor, Town.PineDinerYaw);
            Cam(Town.PineDinerDoor + Vector3.up, Town.PineDinerYaw, 5, 8);
            yield return snap("591-pine-cone-diner", 3f);
            if (plow != null)
            {
                plowUp = true; plowS = 520;
                yield return null;
                Cam(plow.transform.position + Vector3.up * 2, 150, 18, 26);
                Rig.FollowTarget = plow.transform;
                yield return snap("592-snowplow", 2f);
            }
            Rig.FollowTarget = null;
            Save.minute = 20 * 60 + 30;
            Cam(new Vector3(-1180, 3, Town.PineMainZ), 270, 10, 60);
            yield return snap("593-main-street-night", 3.5f);
            Save.minute = 14 * 60;
            Rig.Cam.farClipPlane = farWas; RenderSettings.fogStartDistance = fogA; RenderSettings.fogEndDistance = fogB;
            pineViewLock = false;
            Rig.Bounds = Town.CamBounds;
            OpenMap();
            yield return snap("594-map", 1.5f);
            Hud.CloseModal();
        }
    }
}
