using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot check of the rebuilt Cliffside coast and Cliffside Manor (shots 650-679).
    public partial class Life
    {
        IEnumerator MalibuShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            IEnumerator Shot(string name, Vector3 focus, float yaw, float pitch, float dist)
            {
                Cam(focus, yaw, pitch, dist);
                yield return snap(name, 2.2f);
                yield return new WaitForSecondsRealtime(1.2f);
            }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.minute = 14 * 60;
            Rig.Bounds = new Rect(-3000, -2000, 6000, 6000);
            Rig.MaxDistanceOverride = 400;
            Save.beachHomes[ManorHome] = 1;
            You.Place(new Vector3(-300, 0, -647), 180);
            yield return Shot("650-malibu-coast", new Vector3(-320, 4, -660), 0, 14, 120);
            yield return Shot("651-beach-row", new Vector3(-400, 4, -664), 40, 9, 55);
            yield return Shot("652-street-west", new Vector3(-400, 4, -648), 250, 8, 34);
            yield return Shot("653-street-bluff", new Vector3(-300, 7, -625), 320, 4, 48);
            for (int i = 0; i < 5; i++) yield return Shot("65" + (4 + i) + "-home-" + (i + 1), new Vector3(Town.BeachHomeX[i], 4.5f, -653), 160, 5, 27);
            yield return Shot("659-ocean-homes", new Vector3(-318, 4, -676), 5, 5, 34);
            yield return Shot("660-manor-ocean", new Vector3(-146, 12, -738), 30, 12, 85);
            yield return Shot("661-manor-ocean-west", new Vector3(-146, 12, -738), 60, 4, 75);
            yield return Shot("662-manor-air", new Vector3(-146, 10, -725), 200, 38, 100);
            yield return Shot("663-manor-street", new Vector3(-146, 9, -690), 180, 3, 62);
            yield return Shot("664-manor-court", new Vector3(-147, 14.5f, -728), 185, 8, 34);
            yield return Shot("665-palisades-street", new Vector3(-300, 3, -540), 80, 10, 60);
            // Walking in: what you really see over the shoulder.
            Rig.MaxDistanceOverride = 0;
            Rig.FollowTarget = You.transform;
            IEnumerator Walk(string name, Vector3 at, float yaw)
            {
                at.y = 0;
                You.Place(at, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = yaw; Rig.ShoulderPitch = 6; Rig.Snap();
                yield return snap(name, 2.6f);
                yield return new WaitForSecondsRealtime(1.2f);
            }
            yield return Walk("666-walk-gate", Manor.At(36, 4), 180);
            yield return Walk("667-walk-court", Manor.At(2, -66), 180);
            yield return Walk("668-walk-doors", Manor.At(4, -77.6f), 180);
            yield return Walk("669-walk-hall", Manor.At(4, -83), 180);
            yield return Walk("670-walk-living", Manor.At(-2, -88), 160);
            yield return Walk("671-walk-kitchen", Manor.At(-14, -84), 320);
            yield return Walk("672-walk-terrace", Manor.At(4, -108), 40);
            yield return Walk("673-walk-pool", Manor.At(22, -98), 60);
            yield return Walk("674-walk-garage", Manor.At(-23, -72), 130);
            yield return Walk("675-walk-beach", new Vector3(-377, 0, -684), 60);
            Save.minute = 20 * 60 + 40;
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Walk("676-night-court", Manor.At(2, -64), 180);
            Rig.MaxDistanceOverride = 400;
            yield return Shot("677-night-manor", new Vector3(-146, 12, -738), 30, 10, 80);
            yield return Shot("678-night-row", new Vector3(-330, 4, -664), 30, 8, 55);
            Save.minute = 14 * 60;
            // Driving up.
            if (MyCar != null)
            {
                Rig.MaxDistanceOverride = 0;
                var at = Manor.At(-12, -31); at.y = Town.GroundY(at.x, at.z, 99);
                MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 270, 0)); MyCar.Stop();
                yield return Shot("679-car-driveway", at + Vector3.up, 300, 14, 14);
            }
            OpenRealtyApp(3);
            yield return snap("680-realty-homes", 2f);
            Hud.CloseModal();
            Rig.MaxDistanceOverride = 0;
            Rig.Bounds = Town.CamBounds;
        }
    }
}
