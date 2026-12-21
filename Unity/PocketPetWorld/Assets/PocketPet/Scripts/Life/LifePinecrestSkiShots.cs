using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour of Pinecrest, part 2: the ski hill, sleds, the trail, camping (595-609).
    public partial class Life
    {
        IEnumerator PineSkiShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            IEnumerator Until(Func<bool> done, float max) { for (float t = 0; t < max && !done(); t += Time.deltaTime) yield return null; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.minute = 13 * 60;
            Save.money = Mathf.Max(Save.money, 20000);
            Rig.Bounds = new Rect(-3000, -2000, 6000, 6000);
            pineViewLock = true;
            float farWas = Rig.Cam.farClipPlane, fogA = RenderSettings.fogStartDistance, fogB = RenderSettings.fogEndDistance;
            Rig.Cam.farClipPlane = 1600; RenderSettings.fogStartDistance = 500; RenderSettings.fogEndDistance = 1500;
            // The whole hill from across the valley, then the base.
            Cam(new Vector3(-1590, 45, 315), 270, 16, 330);
            yield return snap("595-summit-ski-resort", 4f);
            You.Place(Town.LiftLoad + new Vector3(6, 0, -4), 270);
            Cam(new Vector3(-1478, 3, 300), 250, 18, 60);
            yield return snap("596-ski-base", 3f);
            // Up the Summit Express.
            BuySkiDay(true);
            StartCoroutine(LiftRide(false));
            yield return Wait(6.5f);
            yield return snap("597-chairlift-ride", 0.2f);
            yield return Until(() => !palmBusy, 20);
            Hud.CloseMenu();
            Cam(new Vector3(-1690, Mtn.Top + 2, 305), 70, 22, 26);
            yield return snap("598-summit", 2f);
            // Down the runs.
            StartCoroutine(SkiDown(0));
            yield return Wait(5f);
            yield return snap("599-skiing-cub-run", 0.2f);
            // (The simulator is slow, so skip ahead instead of skiing every run to the bottom.)
            if (ski != null) ski.done = true;
            yield return Until(() => ski == null, 10);
            Save.boardOn = true;
            StartCoroutine(SkiDown(1));
            yield return null;
            if (ski != null) { ski.s = Town.ParkFeatures[0].s - 40; ski.nextGate = ski.gates.Count; ski.v = 10; }
            yield return Until(() => ski == null || ski.s > Town.ParkFeatures[0].s - 22, 20);
            yield return snap("600-snowboard-timberline", 0.2f);
            yield return Until(() => ski == null || ski.airT > 0.4f, 25);
            yield return snap("601-terrain-park-jump", 0.05f);
            if (ski != null) ski.done = true;
            yield return Until(() => ski == null, 10);
            Save.boardOn = false;
            StartCoroutine(SkiDown(2));
            yield return null;
            if (ski != null) { ski.s = 90; ski.v = 15; }
            yield return Wait(2.5f);
            yield return snap("602-widowmaker", 0.2f);
            if (ski != null) ski.done = true;
            yield return Until(() => ski == null, 10);
            // Snowmobiles.
            Cam(Town.SledSpots[1].at + Vector3.up, 120, 20, 16);
            yield return snap("603-ridge-run-sleds", 2.5f);
            if (sleds.Count > 0)
            {
                StartSled(0);
                var at = Mtn.PointAt(Mtn.Sled, 30, out var d);
                MyCar.transform.SetPositionAndRotation(new Vector3(at.x, Mtn.Grid(at.x, at.y), at.y), Quaternion.LookRotation(new Vector3(d.x, 0, d.y)));
                Rig.Snap();
                Dash.ShotGas = 0.9f; Dash.ShotSteer = 0;
                yield return snap("604-snowmobile", 2.5f);
                Dash.ShotGas = 0; MyCar.Stop(); Dash.ShotGas = -1;
                ExitCar();
            }
            // The hike.
            You.Place(Town.Trailhead + new Vector3(4, 0, 2), 0);
            StartCoroutine(Hike(true));
            yield return Wait(4f);
            yield return snap("605-hiking-trail", 0.2f);
            shieldTapped = true;
            yield return Until(() => (You.transform.position - Town.FallsView).sqrMagnitude < 4 || !palmBusy, 40);
            yield return snap("606-bridal-veil-falls", 1.5f);
            yield return Until(() => (You.transform.position - Town.LookoutTop).sqrMagnitude < 4 || !palmBusy, 40);
            yield return snap("607-fire-lookout", 2.5f);
            shieldTapped = true;
            yield return Until(() => !palmBusy, 30);
            Hud.CloseModal();
            // Wildlife.
            if (critters.Count > 0)
            {
                var deer = critters[0];
                Cam(deer.t.position + Vector3.up * 0.9f, deer.t.eulerAngles.y + 90, 10, 5.5f);
                yield return snap("608-deer", 2f);
            }
            // A night at the campground.
            Save.minute = 21 * 60;
            You.Place(Town.CampSite + new Vector3(2.6f, 0, -2.6f), 315);
            PitchTent();
            LightFire();
            Cam(Town.CampSite + new Vector3(2, 1, -1), 150, 18, 13);
            yield return snap("609-campground-night", 3f);
            Save.minute = 13 * 60;
            campFireLit = false; if (Town.CampFire != null) Town.CampFire.SetActive(false);
            Rig.Cam.farClipPlane = farWas; RenderSettings.fogStartDistance = fogA; RenderSettings.fogEndDistance = fogB;
            pineViewLock = false;
            Rig.Bounds = Town.CamBounds;
            Hud.CloseModal();
        }
    }
}
