using UnityEngine;

namespace PocketPet
{
    /// The rest of life at the airport: the city train between the hotel and Maple Park, the visit up the
    /// control tower, and what you hear while you're there.
    public partial class Life
    {
        const int CityFare = 10, TowerFee = 15;
        Workplace cityTrain, towerCab; float cabFar, cabFog0, cabFog1; bool cabView;

        void SetUpCityTrain()
        {
            void Door(string id, string title, Vector3 at, Vector3 stand, float face, int stop)
            {
                var g = new GameObject(title); g.transform.SetParent(Town.transform, false); g.transform.position = at;
                var t = g.AddComponent<Thing>(); t.Id = id; t.Title = title; t.Stand = stand; t.Face = face;
                var b = g.AddComponent<BoxCollider>(); b.center = new Vector3(0, 1.5f, 0); b.size = new Vector3(1.2f, 3, 4);
                t.Add(new Act { Name = "Train to " + (stop == 0 ? "downtown" : "the airport") + " · $" + CityFare, Door = true, Minutes = 0, Cost = CityFare, Blocked = s => s.wanted > 0 ? "Lose the police first" : null, OnDone = l => l.EnterStation(stop) });
            }
            Door("cityair", "Airport Station", PocketPet.Town.AirStationDoor, PocketPet.Town.AirStationStand, 90, 0);
            Door("citydown", "Downtown Station", PocketPet.Town.DownStationDoor, PocketPet.Town.DownStationStand, 270, 1);
        }

        Workplace CityTrain
        {
            get
            {
                if (cityTrain != null) return cityTrain;
                cityTrain = Workplace.Build(transform, "citytrain", new Vector3(7200, 0, 30)); cityTrain.FinishBuilding();
                cityTrain.City.Arriving = stop => Toast(stop == 0 ? "Next stop: the airport." : "Next stop: downtown Maple City.");
                cityTrain.CityExit.Add(new Act { Name = "Up to the street", Door = true, Minutes = 0, Blocked = s => cityTrain.City.Moving ? "Not while it's moving" : null, OnDone = l => l.LeaveStation() });
                cityTrain.CitySeat.Add(new Act { Name = "Look out of the window", Minutes = 12, Main = Need.Fun, Gain = 120, Also = new[] { (Need.Energy, 40f) }, Pose = Pose.Sit, Line = "Look at that view." });
                return cityTrain;
            }
        }

        void EnterStation(int stop)
        {
            if (InCar) ExitCar();
            var w = CityTrain; w.City.At(stop);
            EnterTerminal(w, w.Entry, 90); airIn = null;
            if (Save.First("citytrain")) Toast("The train's here. Step on, and it leaves by itself.");
        }

        void LeaveStation()
        {
            bool down = cityTrain.City.Station == 1; var p = down ? PocketPet.Town.DownStationStand : PocketPet.Town.AirStationStand; float yaw = down ? 90 : 270;
            AirSounds.Train(0);
            ShopIn = null; airIn = null; Hall.In = null; Hall.FootY = ParkingGarage.FootY = 0;
            You.ResetAll(); You.Grid = null; You.Place(p, yaw);
            Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; Rig.Focus = p; Rig.Yaw = yaw; Rig.Pitch = 10; Rig.Distance = 7; Rig.FollowTarget = You.transform; Rig.Snap();
            Sfx("ui_open_002", 0.4f);
            TakeDown(ref cityTrain);
        }

        // ---------- Up the control tower ----------

        void EnterCab()
        {
            if (towerCab == null)
            {
                towerCab = Workplace.Build(transform, "towercab", Workplace.CabOrigin);
                towerCab.CabLift.Add(new Act { Name = "Back down to Concourse C", Door = true, Minutes = 0, OnDone = l => l.LeaveCab() });
                towerCab.CabGlass.Add(new Act { Name = "Watch the jets", Minutes = 15, Main = Need.Fun, Gain = 200, Line = "Here comes one." });
                towerCab.CabDesk.Add(new Act { Name = "Work the tower", Minutes = 0, Dial = true, OnDone = l => l.AtcDial(false) });
                towerCab.CabDesk.Add(new Act { Name = "Ask what's coming in", Minutes = 1, OnDone = l => { int s = Town.Jets != null ? Mathf.CeilToInt(Town.Jets.NextTouchdown()) : 60; l.Toast("\"Next one touches down in " + s + " seconds. Watch the west runway.\""); } });
                towerCab.CabDesk.Add(new Act { Name = "Say something on the radio", Minutes = 2, Main = Need.Fun, Gain = 300, Also = new[] { (Need.Social, 200f) }, Move = "Call", Line = "Maple Tower, good afternoon. You're looking great up there.", Done = "The pilot laughs and waves a wing." });
            }
            WalkInto(towerCab, towerCab.CabLift); You.Place(Flat(towerCab.S + new Vector3(8, 0, 5)), 180);
            Hall.FootY = ParkingGarage.FootY = Workplace.CabY; Rig.Yaw = 180; Rig.Pitch = 6; Rig.Distance = 4; Rig.Snap();
            if (!cabView) { cabView = true; cabFar = Rig.Cam.farClipPlane; cabFog0 = RenderSettings.fogStartDistance; cabFog1 = RenderSettings.fogEndDistance; }
            Rig.Cam.farClipPlane = 1300; RenderSettings.fogStartDistance = 500; RenderSettings.fogEndDistance = 1300;
            if (Save.First("tower")) Toast("Top of Maple Tower. Every jet down there is real traffic.");
        }

        void CabViewOff()
        {
            if (!cabView) return;
            cabView = false; Rig.Cam.farClipPlane = cabFar; RenderSettings.fogStartDistance = cabFog0; RenderSettings.fogEndDistance = cabFog1;
        }

        void LeaveCab()
        {
            var w = Concourse(2);
            CabViewOff(); WalkInto(w, w.TowerDoor);
            TakeDown(ref towerCab);
        }

        /// Every frame: the sounds of wherever you are, and the lights in the windows after dark.
        void AirLifeTick()
        {
            AirSounds.Tick(flying ? null : Hall.In != null ? Hall.In : ShopIn != null && ShopIn == airIn ? ShopIn : null);
            if (cityTrain != null && Hall.In == cityTrain) cityTrain.City.Night(darkness);
            if (cabView && Hall.In != towerCab) CabViewOff(); AtcTick();
        }
    }
}
