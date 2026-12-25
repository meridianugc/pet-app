using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Willow Heights: the villa on Willow Circle. Tour it for free, buy it through Maple Realty,
    /// then live there: sleep, cook, throw parties, swim, and give Mochi her own room. Your
    /// Maple Lane house stays yours too.
    public partial class Life
    {
        public const int VillaPrice = 95000, VillaBills = 200;
        static readonly Vector3 VillaStand = new Vector3(77, 0, -211.85f);

        /// True unless Mochi came into the villa with you.
        public static bool MochiAway { get; private set; } = true;
        Workplace villaRoom;
        Workplace Villa => villaRoom != null ? villaRoom : BuildVilla();
        bool InVilla => villaRoom != null && ShopIn == villaRoom;
        GameObject forSale;
        bool villaPinned, touring;

        Workplace BuildVilla()
        {
            villaRoom = Ready("villa");
            villaRoom.Exit.Add(new Act { Name = "Go outside", Minutes = 1, OnDone = l => l.LeaveVilla() });
            WireHome(villaRoom, HomeOf("villa"));
            return villaRoom;
        }

        void SetUpWillow()
        {
            // The front door.
            var door = new GameObject("Villa door");
            door.transform.SetParent(Town.transform, false);
            door.transform.position = Town.VillaDoor;
            var t = door.AddComponent<Thing>();
            t.Id = "villa"; t.Title = "Willow Circle villa";
            t.Stand = VillaStand; t.Face = 180;
            var box = door.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.3f, 0.3f); box.size = new Vector3(2.2f, 2.7f, 1.0f);
            t.Add(new Act { Name = "Go inside", Minutes = 1, Blocked = s => s.villa == 0 ? "For sale. Take a tour, or buy it from Maple Realty" : s.wanted > 0 ? "Lose the police first" : null, OnDone = l => l.EnterVilla(false) });
            t.Add(new Act { Name = "Take a tour", Door = true, Minutes = 1, Line = "Let's see inside.", Blocked = s => s.villa > 0 ? "It's already yours" : s.wanted > 0 ? "Lose the police first" : null, OnDone = l => l.EnterVilla(true) });
            t.Add(new Act { Name = "Call Maple Realty", Minutes = 2, Prop = "phone", Line = "Hi, about the villa on Willow Circle...", Blocked = s => s.villa > 0 ? "It's already yours" : null, OnDone = l => l.OpenRealty() });

            // A for-sale sign on the front lawn.
            forSale = new GameObject("For sale");
            forSale.transform.SetParent(Town.transform, false);
            var post = Shapes.Mat(Shapes.Hex("#F4F1EA"), 0.4f);
            Shapes.Box(forSale.transform, new Vector3(73.2f, 0.7f, -211.9f), new Vector3(0.1f, 1.4f, 0.1f), post, "Post");
            Shapes.Box(forSale.transform, new Vector3(73.9f, 1.4f, -211.9f), new Vector3(1.5f, 0.08f, 0.08f), post, "Arm");
            Town.Sign(new Vector3(74.0f, 1.0f, -211.9f), 0, "FOR SALE · $95k", "#C9452F", 1.3f, 0.5f, forSale.transform);

            // The pool out back.
            var pool = new GameObject("Villa pool");
            pool.transform.SetParent(Town.transform, false);
            pool.transform.position = Town.VillaPool;
            var tp = pool.AddComponent<Thing>();
            tp.Id = "villapool"; tp.Title = "Infinity pool";
            tp.Stand = Town.VillaPool + new Vector3(0, 0, 2.6f); tp.Face = 180;
            tp.Seat = Town.VillaPool + new Vector3(0, 0.3f, 0); tp.SeatYaw = 90;
            var pbox = pool.AddComponent<BoxCollider>(); pbox.center = new Vector3(0, 0.3f, 0); pbox.size = new Vector3(10, 0.6f, 4);
            Func<LifeSave, string> mine = s => s.villa == 0 ? "Buy the villa first" : null;
            tp.Add(new Act { Name = "Swim laps", Minutes = 45, Main = Need.Fun, Gain = 10, Also = new[] { (Need.Energy, -8f), (Need.Hygiene, 12f) }, Trains = Skill.Fitness, Xp = 80, Pose = Pose.Lie, Anim = "run", Line = "Ten more laps!", Done = "What a workout.", Blocked = mine });
            tp.Add(new Act { Name = "Float around", Minutes = 40, Main = Need.Fun, Gain = 30, Also = new[] { (Need.Energy, 5f) }, Pose = Pose.Lie, Line = "This is the life.", Done = "So relaxing.", Blocked = mine });
            tp.Add(new Act { Name = "Cannonball!", Minutes = 5, Main = Need.Fun, Gain = 160, Pose = Pose.Lie, Anim = "victory", Loop = false, Line = "CANNONBALL!", Blocked = mine });
        }

        void WillowTick()
        {
            bool owned = Save.villa > 0;
            if (forSale != null && forSale.activeSelf == owned) forSale.SetActive(!owned);
            Town.VillaLights(darkness, owned);
            if (owned != villaPinned)
            {
                villaPinned = owned;
                if (owned) Town.Pins.Add((new Vector2(75, -218), Shapes.Hex("#3DDC97"), "Your villa"));
                else Town.Pins.RemoveAll(p => p.label == "Your villa");
            }
        }

        void EnterVilla(bool tour)
        {
            touring = tour;
            ShopIn = Villa;
            You.ResetAll();
            You.Grid = Villa.Grid;
            You.Place(Villa.Entry, 90);
            // Mochi comes in if she's with you.
            bool withYou = !tour && (Mochi.Riding || (Mochi.transform.position - You.transform.position).magnitude < 14 || (Mochi.transform.position - VillaStand).magnitude < 14);
            if (withYou) Mochi.GoInside(Villa.Grid, Villa.Entry + new Vector3(1.0f, 0, 1.0f));
            MochiAway = !withYou;
            ShopCamera();
            Sfx("ui_open_002", 0.5f);
            if (tour) Toast("Take a look around. Like it? Buy it from Maple Realty in Home upgrades.");
            else if (Save.First("villa")) Toast(withYou ? "Welcome home! Mochi already found her room." : "Welcome home! Bring Mochi next time, her room is ready.");
        }

        void LeaveVilla()
        {
            ShopIn = null;
            You.ResetAll();
            You.Grid = null;
            You.Place(VillaStand, 0);
            if (Mochi.Indoors) Mochi.GoOutside(VillaStand + new Vector3(1.0f, 0, 0.6f));
            MochiAway = true;
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = VillaStand; Rig.Yaw = 0; Rig.Pitch = 42; Rig.Distance = 22;
            Rig.FollowTarget = You.transform;
            Rig.Snap();
            if (touring && Save.villa == 0) Toast("The villa is $" + VillaPrice.ToString("N0") + ". Maple Realty is in Home upgrades on your phone.");
            touring = false;
        }

        public void PetMochiHere()
        {
            Save.dogLove = Mathf.Clamp(Save.dogLove + 25, 0, 100);
            Save.dogFun = Mathf.Clamp(Save.dogFun + 25, 0, 100);
            Mochi.Trick();
        }

        void BuyVilla()
        {
            if (Save.villa > 0 || !CanBuy(Save, VillaPrice)) return;
            if (!Save.billsOff && Save.credit < 600) { Toast("Maple Realty: \"Your credit score is " + Save.credit + ". We need 600 to sell you a home.\" Pay your bills on time.", true); return; }
            Spend(VillaPrice, "Willow Circle villa");
            Save.villa = 1;
            Burst(Town.VillaDoor + Vector3.up * 3f, Hud.Gold);
            Sfx("jingle_skill", 0.6f);
            Toast("The villa on Willow Circle is yours! Pool, spa bathroom, home office, and a room just for Mochi.");
            JustBought("villa");
            ShowVilla();
            if (!Shooting) Save.Write();
        }

        void ShowVilla()
        {
            if (InCar || Inside) return;
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = new Vector3(75, 0, -218); Rig.Yaw = 20; Rig.Pitch = 38; Rig.Distance = 26;
        }

        /// The third card on the Maple Realty page.
        List<(string, bool, Action)> VillaButtons()
        {
            var b = new List<(string, bool, Action)>();
            if (Save.villa > 0) { b.Add(("Show me", true, () => { Hud.CloseModal(); ShowVilla(); })); return b; }
            b.Add((CanBuy(Save, VillaPrice) ? "Buy it · $" + VillaPrice.ToString("N0") : "Needs $" + VillaPrice.ToString("N0"), CanBuy(Save, VillaPrice), () => { Hud.CloseModal(); BuyVilla(); }));
            b.Add(("Show me", true, () => { Hud.CloseModal(); ShowVilla(); }));
            return b;
        }

        // ---------- Screenshot tour ----------

        IEnumerator WillowShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Bounds = Town.CamBounds; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            if (InCar) ExitCar();
            if (ShopIn != null) ShopIn = null;
            You.ResetAll(); You.Grid = null;
            AfterFight();
            Save.day = 4; Save.minute = 15 * 60; Save.wanted = 0; Save.villa = 0;
            Save.money = 120000;
            You.Place(new Vector3(40, 0, -126), 180);
            Cam(new Vector3(40, 2.5f, -121), 180, 18, 17);
            yield return snap("130-willow-gate", 4f);
            Cam(new Vector3(76, 0, -160), 20, 48, 46);
            yield return snap("131-hillcrest", 3f);
            Cam(new Vector3(78, 0, -189), 200, 40, 20);
            yield return snap("132-willow-green", 3f);
            You.Place(VillaStand + new Vector3(-2, 0, 1.5f), 160);
            Cam(new Vector3(75, 2, -216), 200, 24, 26);
            yield return snap("133-villa-for-sale", 3f);
            EnterVilla(true);
            yield return snap("134-villa-tour", 3f);
            LeaveVilla();
            Hud.CloseModal();
            OpenRealty();
            yield return snap("135-realty-villa", 1.2f);
            Hud.CloseModal();
            BuyVilla();
            Mochi.GoOutside(VillaStand + new Vector3(1, 0, 0.6f));
            You.Place(VillaStand, 0);
            EnterVilla(false);
            Rig.Focus = Villa.O + new Vector3(12.5f, 0.5f, 9.6f); Rig.Yaw = 0; Rig.Pitch = 46; Rig.Distance = 8;
            yield return snap("136-mochi-room", 3f);
            Rig.Focus = Villa.Center; Rig.Yaw = 0; Rig.Pitch = 48; Rig.Distance = 17;
            var sofa = Villa.Things.Find(x => x.Id == "sofa");
            if (sofa != null) { You.ResetAll(); You.Place(sofa.Stand, sofa.Face); You.Enqueue(sofa, sofa.Get("Watch TV")); }
            yield return snap("137-villa-home", 4f);
            You.ResetAll();
            LeaveVilla();
            Save.day = 4; Save.minute = 21 * 60 + 30;
            Cam(new Vector3(75, 2, -216), 160, 22, 26);
            yield return snap("138-villa-night", 3f);
            Save.minute = 14 * 60;
            OpenMap();
            yield return snap("139-map-willow", 1.5f);
            Hud.CloseModal();
        }
    }
}
