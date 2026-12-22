using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour of Pinecrest part 3 (shots 610-629): the six mountain businesses, Cabin
    /// Ridge, ski patrol and ranger shifts, the festival, the rink and the hot springs, a
    /// mountain date, and the after-dark side (the mesa airstrip, the grow cabin, the mine lab).
    public partial class Life
    {
        IEnumerator PineLifeShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Vector3 G(Vector3 p, float up) => new Vector3(p.x, SandFeet.Ground(p) + up, p.z);
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.wanted = 0; Save.heat = 0; Save.day = 6; Save.minute = 13 * 60; Save.money = Mathf.Max(Save.money, 4000000);
            Rig.Bounds = new Rect(-3000, -2000, 6000, 6000);
            pineViewLock = true;
            float farWas = Rig.Cam.farClipPlane, fogA = RenderSettings.fogStartDistance, fogB = RenderSettings.fogEndDistance;
            Rig.Cam.farClipPlane = 1600; RenderSettings.fogStartDistance = 400; RenderSettings.fogEndDistance = 1400;
            // The businesses.
            You.Place(Town.Site("skiresort").Stand, 270);
            Cam(Town.Site("skiresort").Door + new Vector3(0, 2, 0), 245, 14, 16);
            yield return snap("610-ski-resort-office", 2.5f);
            You.Place(Town.Site("blackbear").Stand, 180);
            Cam(Town.Site("blackbear").Door + new Vector3(0, 3, 0), 20, 12, 30);
            yield return snap("611-main-street-brewery-outfitters", 2.5f);
            You.Place(Town.Site("ridgeline").Stand, 90);
            Cam(new Vector3(Town.LumberYard.center.x, 2, Town.LumberYard.center.y), 60, 26, 62);
            yield return snap("612-ridgeline-lumber", 3f);
            You.Place(Town.Site("glamp").Stand, 270);
            Cam(new Vector3(Town.GlampArea.center.x, 2, Town.GlampArea.center.y), 120, 24, 60);
            yield return snap("613-glamp-hollow", 3f);
            // Buy the ski resort and run it.
            BuyBiz("skiresort");
            Hud.CloseModal();
            EnterBiz("skiresort");
            yield return snap("614-ski-resort-inside", 2.5f);
            OpenCeo("skiresort", 0);
            yield return snap("615-ski-resort-ceo", 1.5f);
            Hud.CloseModal();
            LeaveBiz();
            // Cabin Ridge and the Realty tab.
            if (Town.CabinStands.Count > 4)
            {
                BuyCabin(4);
                var st = Town.CabinStands[4];
                You.Place(st, Town.CabinFaces[4]);
                Cam(st + new Vector3(4, 3, 4), 200, 18, 22);
                yield return snap("616-cabin-hot-tub", 2.5f);
                BuildSnowman(st, Town.CabinFaces[4]);
                OpenRealtyApp(6);
                yield return snap("617-realty-cabins", 1.5f);
                Hud.CloseModal();
            }
            // Ski patrol and the ranger.
            var taps = StartCoroutine(ShotTaps(0.5f));
            Save.patrolDay = -1; Save.minute = 9 * 60;
            You.Place(Town.PatrolDoor, Town.PatrolYaw);
            StartCoroutine(PatrolShift());
            yield return snap("618-ski-patrol", 2.4f);
            yield return WaitPalm(40);
            Save.rangerDay = -1;
            You.Place(Town.RangerDoor, 180);
            Cam(G(Town.RangerAt, 2), 200, 18, 20);
            yield return snap("619-ranger-station", 2f);
            StartCoroutine(RangerShift());
            yield return snap("620-ranger-call", 2.4f);
            yield return WaitPalm(40);
            // The Winter Festival, the rink, the hot springs and the lumberjack games (Saturday).
            Save.minute = 13 * 60;
            PineLifeTick();
            You.Place(Town.RinkC + new Vector3(0, 0, Town.RinkHZ + 5), 180);
            Cam(Town.RinkC + new Vector3(0, 2, 8), 200, 20, 42);
            yield return snap("621-festival-and-rink", 3f);
            Cam(Town.SpringPools[0] + new Vector3(3, 1, 0), 210, 22, 15);
            yield return snap("622-hot-springs", 3f);
            Save.jackDay = -1;
            StartCoroutine(LumberjackGames());
            yield return snap("623-lumberjack-games", 2.2f);
            yield return WaitPalm(40);
            StopCoroutine(taps);
            // A date on the bench by the rink, after dark.
            Save.minute = 19 * 60 + 30;
            You.Place(Town.RinkBench + new Vector3(-0.55f, 0, 1.4f), 180);
            Cam(Town.RinkBench + new Vector3(0, 1.4f, -3), 20, 16, 12);
            yield return snap("624-rink-at-night", 3f);
            Save.minute = 13 * 60;
            // The after-dark side.
            Save.dealOn = true; Save.stash = true; Save.cartel = true;
            Save.mesaOwned = true; Save.growOwned = true; Save.labOwned = true;
            Cam(new Vector3(Mtn.Mesa.center.x, Mtn.MesaH + 3, Mtn.Mesa.center.y), 330, 24, 110);
            yield return snap("625-mesa-airstrip", 3f); yield return new WaitForSecondsRealtime(1.5f);
            Save.mesaCrate = 6; Save.mesaCrateQty = 1000; MakeMesaCrate();
            You.Place(Town.MesaHangar + new Vector3(2, 0, 6), 90);
            Cam(new Vector3(Town.MesaCrateAt.x - 8, Mtn.MesaH + 2, Town.MesaCrateAt.z), 150, 16, 26);
            yield return snap("626-mesa-drop-crate", 2.5f); yield return new WaitForSecondsRealtime(1.5f);
            UnloadMesa();
            You.Place(Town.GrowDoor, 180);
            Save.minute = 21 * 60;
            Cam(G(Town.GrowCabinAt, 2), 160, 18, 18);
            yield return snap("627-grow-cabin", 2.5f); yield return new WaitForSecondsRealtime(1.5f);
            Save.minute = 13 * 60;
            You.Place(Town.MineDoor, 270);
            Cam(G(Town.MineAt, 2.5f), 255, 14, 20);
            yield return snap("628-silver-queen-mine", 2.5f); yield return new WaitForSecondsRealtime(1.5f);
            taps = StartCoroutine(ShotTaps(0.5f));
            Save.labDay = -1;
            StartCoroutine(Cook(Crystal));
            yield return snap("629-mine-lab-cook", 2.4f);
            yield return WaitPalm(30);
            StopCoroutine(taps);
            Hud.CloseModal();
            Rig.Cam.farClipPlane = farWas; RenderSettings.fogStartDistance = fogA; RenderSettings.fogEndDistance = fogB;
            pineViewLock = false;
            Rig.Bounds = Town.CamBounds;
        }
    }
}
