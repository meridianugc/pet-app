using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour of Silver Bay and the CEO businesses (shots 500-519).
    public partial class Life
    {
        IEnumerator BayShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.minute = 11 * 60; Save.money = 3000000; Save.dealOn = true; Save.dirty = 40000;
            Rig.Bounds = new Rect(-2000, -2000, 6000, 6000);

            // The city from the air, the bridge, the tunnel.
            float farWas = Rig.Cam.farClipPlane, fogA = RenderSettings.fogStartDistance, fogB = RenderSettings.fogEndDistance;
            Rig.Cam.farClipPlane = 1400; RenderSettings.fogStartDistance = 900; RenderSettings.fogEndDistance = 1400;
            Cam(new Vector3(1200, 0, -40), 250, 40, 620);
            yield return snap("500-silver-bay-aerial", 4f);
            Cam(new Vector3(820, 20, Town.BridgeZ), 300, 16, 140);
            yield return snap("501-bay-bridge", 3f);
            Cam(new Vector3(830, 4, Town.BridgeZ), 90, 6, 40);
            yield return snap("502-bridge-deck", 2f);
            Cam(new Vector3(820, 6, Town.TunnelZ), 250, 20, 90);
            yield return snap("503-tunnel-road", 2f);
            Cam(new Vector3(1180, 0, -170), 200, 42, 420);
            yield return snap("504-financial-district", 3f);
            Cam(new Vector3(1000, 0, -300), 160, 30, 200);
            yield return snap("505-the-port", 2f);
            Cam(new Vector3(1350, 0, 390), 200, 34, 220);
            yield return snap("506-golf-course", 2f);
            Cam(new Vector3(1440, 0, -140), 220, 30, 160);
            yield return snap("507-arena-district", 2f);

            Rig.Cam.farClipPlane = farWas; RenderSettings.fogStartDistance = fogA; RenderSettings.fogEndDistance = fogB;

            // Buildings up close.
            var bolt = Town.Site("bolt");
            Rig.Bounds = Town.CamBounds;
            You.Place(bolt.Stand, bolt.Face + 180);
            Cam(bolt.Stand, 0, 48, 34);
            yield return snap("508-bolt-burger-front", 2.5f);
            var hawks = Town.Site("hawks");
            Cam(hawks.Stand, 0, 40, 120);
            yield return snap("509-hawks-arena", 2f);
            var bank = Town.Site("bank");
            You.Place(bank.Stand, bank.Face + 180);
            Cam(bank.Stand, 0, 45, 90);
            yield return snap("510-maple-trust", 2f);

            // Buy Bolt Burger, go inside, run it.
            You.Place(bolt.Stand, bolt.Face + 180);
            Cam(bolt.Stand, bolt.Face + 160, 20, 14);
            OpenBizAbout("bolt");
            yield return snap("511-bolt-about", 1.4f);
            Hud.CloseModal();
            BuyBiz("bolt");
            yield return snap("512-bought", 1.4f);
            Hud.CloseModal();
            EnterBiz("bolt");
            yield return snap("513-bolt-inside", 3.5f);
            var r = bizRooms["bolt"];
            if (r.St.TryGetValue("work", out var work)) { You.Place(work.Stand, work.Face); You.Enqueue(work, work.Get(Ceo.Def("bolt").Shift)); }
            Cam(r.Center + new Vector3(0, 0, 2), 20, 30, 12);
            yield return snap("514-bolt-shift", 4f);
            You.ResetAll();
            for (int i = 0; i < 6; i++) { E.paidDay = -1; Save.day++; CeoNewDay(); }
            OpenCeo("bolt", 0);
            yield return snap("515-ceo-overview", 1.4f);
            OpenCeo("bolt", 1);
            yield return snap("516-ceo-staff", 1.2f);
            OpenCeo("bolt", 2);
            yield return snap("517-ceo-prices", 1.2f);
            OpenCeo("bolt", 4);
            yield return snap("518-ceo-rival", 1.2f);
            Hud.CloseModal();
            LeaveBiz();

            // The big ones.
            foreach (var id in new[] { "bank", "logistics", "lumen", "hawks", "keystone" }) BuyBiz(id);
            Hud.CloseModal();
            OpenCeo("bank", 6);
            yield return snap("519-bank-loans", 1.2f);
            OpenCeo("hawks", 6);
            yield return snap("520-hawks-season", 1.2f);
            OpenCeo("lumen", 6);
            yield return snap("521-lumen-product", 1.2f);
            OpenCeo("keystone", 6);
            yield return snap("522-keystone-bids", 1.2f);
            Hud.CloseModal();
            EnterBiz("hawks");
            yield return snap("523-hawks-inside", 3f);
            LeaveBiz();
            EnterBiz("bank");
            yield return snap("524-bank-inside", 3f);
            LeaveBiz();
            EnterBiz("golf");
            yield return snap("525-club-inside", 3f);
            LeaveBiz();
            OpenBusinesses();
            yield return snap("526-empire-app", 1.4f);
            Hud.CloseModal();
        }
    }
}
