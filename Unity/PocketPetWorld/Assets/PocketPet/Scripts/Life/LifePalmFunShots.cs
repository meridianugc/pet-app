using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour of Palm Shores part 2 (shots 543-557): swimming, surfing, the pier
    /// rides, fishing and the marina.
    public partial class Life
    {
        /// Taps every mini-game prompt after a beat, while a ride or beach game runs.
        IEnumerator ShotTaps(float every)
        {
            while (true)
            {
                float t = 0;
                while (t < every) { t += Time.unscaledDeltaTime; yield return null; }
                if (miniPanel != null) { miniTapped = true; miniTaps += 3; }
            }
        }

        IEnumerator WaitPalm(float max)
        {
            for (float t = 0; t < max && palmBusy; t += Time.deltaTime) yield return null;
        }

        IEnumerator PalmFunShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.wanted = 0; Save.minute = 15 * 60; Save.money = Mathf.Max(Save.money, 90000);
            Rig.Bounds = new Rect(-2000, -2000, 6000, 6000);
            float farWas = Rig.Cam.farClipPlane;
            Rig.Cam.farClipPlane = 900;
            // Rolling waves and the buoy line.
            Cam(new Vector3(220, 0, Town.SandEdge - 30), 10, 18, 70);
            yield return snap("543-palm-waves", 3f);
            // Swimming out past the break.
            You.Place(new Vector3(200, 0, Town.SandEdge - 30), 180);
            You.WalkTo(new Vector3(200, 0, Town.SandEdge - 45));
            Cam(new Vector3(200, -0.6f, Town.SandEdge - 30), 20, 16, 8);
            yield return snap("544-swimming", 2.5f);
            // Wading in the shallows.
            You.Place(new Vector3(230, 0, Town.SandEdge - 6), 180);
            Cam(new Vector3(230, 0, Town.SandEdge - 6), 200, 14, 9);
            yield return snap("545-wading", 2f);
            // Swell Surf.
            You.Place(Town.SurfShack + new Vector3(2, 0, 2.5f), 160);
            Cam(Town.SurfShack + new Vector3(0, 1.5f, 0), 160, 18, 16);
            yield return snap("546-swell-surf", 2.5f);
            // Surfing.
            var taps = StartCoroutine(ShotTaps(0.55f));
            StartCoroutine(Surf());
            for (float t = 0; t < 12 && surf != null && surf.phase == 0; t += Time.deltaTime) yield return null;
            yield return snap("547-surf-paddle", 0.1f);
            for (float t = 0; t < 8 && surf != null && surf.phase != 1; t += Time.deltaTime) yield return null;
            yield return snap("548-surf-ride", 1.6f);
            yield return WaitPalm(20);
            // The Ferris wheel.
            You.Place(Town.WheelStand, 180);
            StartCoroutine(WheelRide());
            yield return snap("549-ferris-wheel-top", 11f);
            yield return WaitPalm(30);
            // The Pacific Plunge.
            StartCoroutine(CoasterRide());
            yield return snap("550-coaster-lift", 4.5f);
            for (float t = 0; t < 30 && palmBusy && Town.CoasterPath.Count > 0; t += Time.deltaTime) { if (train != null && train[0].forward.y < -0.45f) break; yield return null; }
            yield return snap("551-coaster-drop", 0.15f);
            yield return WaitPalm(40);
            // Fishing off the end of the pier.
            Save.fishRod = true;
            StartCoroutine(FishOnce());
            yield return snap("552-fishing", 2.0f);
            for (float t = 0; t < 20 && palmBusy && You.Look.Current != "victory"; t += Time.deltaTime) yield return null;
            yield return snap("553-fish-caught", 0.4f);
            yield return WaitPalm(20);
            StopCoroutine(taps);
            // The marina.
            You.Place(Town.MarinaDesk + new Vector3(-1, 0, -3), 180);
            Cam(new Vector3(Town.MarinaDockX, 0, -706), 330, 26, 30);
            yield return snap("554-marina", 2.5f);
            // A jet ski and the speedboat out on the water.
            if (crafts.Count > 4)
            {
                StartBoat(0);
                MyCar.transform.SetPositionAndRotation(new Vector3(420, Town.OceanY, Town.SwimOut - 40), Quaternion.Euler(0, 250, 0));
                Rig.Snap();
                Dash.ShotGas = 1; Dash.ShotSteer = 0.2f;
                yield return snap("555-jet-ski", 3.5f);
                Dash.ShotGas = 0; Dash.ShotSteer = 0; MyCar.Stop(); Dash.ShotGas = -1;
                ExitCar();
                Save.boatOwned = true;
                StartBoat(4);
                MyCar.transform.SetPositionAndRotation(new Vector3(520, Town.OceanY, Town.SwimOut - 70), Quaternion.Euler(0, 100, 0));
                Rig.Snap();
                Dash.ShotGas = 1; Dash.ShotSteer = 0;
                yield return snap("556-speedboat", 3.5f);
                Dash.ShotGas = 0; MyCar.Stop(); Dash.ShotGas = -1;
                ExitCar();
            }
            // The pier from the beach, coaster and wheel at the end.
            Cam(new Vector3(Town.PierX - 10, 4, Town.PierEnd - 10), 20, 16, 80);
            yield return snap("557-pier-rides", 3f);
            Rig.Cam.farClipPlane = farWas;
            Rig.Bounds = Town.CamBounds;
        }
    }
}
