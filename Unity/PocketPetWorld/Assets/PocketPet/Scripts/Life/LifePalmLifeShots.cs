using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour of Palm Shores part 3 (shots 560-574): the beach businesses, cliffside
    /// homes, lifeguarding, bonfires and fireworks, volleyball and a beach date.
    public partial class Life
    {
        IEnumerator PalmLifeShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.wanted = 0; Save.minute = 14 * 60; Save.money = Mathf.Max(Save.money, 3000000);
            Rig.Bounds = new Rect(-2000, -2000, 6000, 6000);
            // The new places.
            You.Place(Town.Site("tiki").Stand, 180);
            Cam(Town.TikiAt + new Vector3(0, 1.5f, 0), 160, 16, 18);
            yield return snap("560-tiki-tide", 2.5f);
            You.Place(Town.Site("air").Stand, 90);
            Cam(Town.HeliPad + new Vector3(8, 1, 4), 220, 20, 28);
            yield return snap("561-coastal-air-tours", 2.5f);
            You.Place(Town.Site("rideroll").Stand, 180);
            Cam(Town.RideRollAt + new Vector3(2, 1, 0), 160, 16, 14);
            yield return snap("562-ride-and-roll", 2f);
            You.Place(Town.Site("resort").Stand, 0);
            Cam(Town.Site("resort").Door + new Vector3(0, 6, 0), 180, 14, 40);
            yield return snap("563-shoreline-resort", 2.5f);
            You.Place(Town.Site("pier").Stand, 270);
            Cam(Town.Site("pier").Door + new Vector3(0, 1, 0), 120, 16, 12);
            yield return snap("564-pier-office", 2f);
            // Buy Tiki Tide and run it.
            BuyBiz("tiki");
            yield return snap("565-tiki-bought", 1.5f);
            Hud.CloseModal();
            EnterBiz("tiki");
            yield return snap("566-tiki-inside", 2.5f);
            OpenCeo("tiki", 0);
            yield return snap("567-tiki-ceo", 1.5f);
            Hud.CloseModal();
            LeaveBiz();
            // A cliffside home and the Realty tab.
            BuyBeachHome(3);
            You.Place(Town.BeachHomeStand(3), 180);
            Cam(new Vector3(Town.BeachHomeX[3], 3, Town.BeachHomeZ), 20, 18, 34);
            yield return snap("568-beach-home", 2.5f);
            OpenRealtyApp(3);
            yield return snap("569-realty-beach-homes", 1.5f);
            Hud.CloseModal();
            // Lifeguard rescue.
            var taps = StartCoroutine(ShotTaps(0.5f));
            Save.guardDay = -1;
            StartCoroutine(GuardRescues(1));
            yield return snap("570-lifeguard", 2.2f);
            yield return WaitPalm(25);
            // Volleyball.
            You.Place(new Vector3(108, 0, -673.6f), 180);
            StartCoroutine(Volley(false));
            yield return snap("571-volleyball", 1.6f);
            yield return WaitPalm(20);
            StopCoroutine(taps);
            // Bonfire night and fireworks over the pier.
            Save.day = 5; Save.minute = 21 * 60 + 10;
            You.Place(new Vector3(Town.FirePitX[1], 0, Town.FirePitZ + 2.6f), 180);
            Cam(new Vector3(Town.FirePitX[1], 1, Town.FirePitZ), 200, 12, 12);
            yield return snap("572-bonfire-night", 2.5f);
            Cam(new Vector3(Town.PierX, 20, Town.PierEnd), 10, 8, 140);
            yield return snap("573-pier-fireworks", 3f);
            Save.minute = 17 * 60;
            // A sunset date on the pier bench.
            You.Place(PierBench + new Vector3(-0.55f, 0, 1.4f), 180);
            Cam(PierBench + new Vector3(0, 1, 0), 20, 14, 7);
            yield return snap("574-pier-bench", 2f);
            Rig.Bounds = Town.CamBounds;
        }
    }
}
