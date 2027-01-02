using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Garage upgrades from Oakline Builders: a garage over the driveway ($8k), then an
    /// underground vault with a car elevator ($40k). Stop in the garage and tap "Take the
    /// elevator down": the floor sinks with your car, and you come up in the vault beside it.
    /// Tap Drive down there and the elevator brings you back up, ready to pull out.
    public partial class Life
    {
        public static readonly int[] GaragePrice = { 0, 8000, 40000 };
        const float ShaftDepth = 3.4f;
        Workplace Vault;
        const float VaultX = 960;
        bool liftBusy;
        float garageDoorOpen;
        Image curtain;

        void SetUpGarage()
        {
            // Out past the east edge of the world, clear of downtown (it used to sit under the
            // Skyline Arena's streets). The hideout's tunnel starts at its east wall.
            Vault = Workplace.Build(transform, "vault", new Vector3(VaultX, 0, 30));
            if (Save.carBelow && MyCar != null) { MyCar.transform.SetPositionAndRotation(Vault.VaultSpot, Quaternion.identity); MyCar.Stop(); }
            Vault.Exit.Add(new Act { Name = "Take the stairs up", Minutes = 1, OnDone = l => l.LeaveVault() });
            Vault.Exit.Add(new Act { Name = "Take the elevator", Minutes = 0, Blocked = _ => Basement.For(Under.Key) == null && !BuiltLiftAt(Under) || Under.Kind == "tower" ? "No garage elevator at " + Under.Name : null, OnDone = l => l.OpenHomePad(Basement.For(l.Under.Key), l.Under, HomeStop.Vault) });
            if (Save.garage > 0) ApplyGarage();
        }

        bool garageHeldOpen;
        Thing garageDoorThing;

        void ApplyGarage()
        {
            GarageDoorThing();
            Home.SetGarage(Mathf.Min(Save.garage, 2));
            foreach (var r in Home.GarageSolids) if (!Car.Solids.Contains(r)) Car.Solids.Add(r);
            var p = Home.GaragePanel;
            ApplyTunnel();
            if (p != null && p.Get("Home upgrades") == null) p.Add(new Act { Name = "Home upgrades", Minutes = 0, OnDone = l => l.OpenHomeUps(l.Homes[0]) });
            if (Save.garage >= 2 && p != null && p.Get("Bring a car up") == null)
            {
                p.Add(new Act { Name = "Go down to the vault", Minutes = 1, Line = "Going down.", OnDone = l => l.StartCoroutine(l.WalkDown()) });
                p.Add(new Act { Name = "Ride the tunnel", Minutes = 0, Blocked = s => DownBlocked(Homes[0]) ?? (s.tunnelLine ? null : "Add the tunnel in Home upgrades"), OnDone = l => { l.DownFrom(l.Homes[0]); l.CrossIntoStation(); } });
                p.Add(new Act { Name = "Bring a car up", Minutes = 0, Blocked = s => liftBusy ? "The elevator is moving" : !s.carBelow && s.fleet.Count == 0 ? "No cars down there" : null, OnDone = l => { l.garageUpTo = null; l.OpenCarPicker(true); } });
                p.Add(new Act { Name = "Send the car down", Minutes = 1, Anim = "pickup", Loop = false, Blocked = s => s.carBelow ? "It's already in the vault" : !CarInGarage ? "Park your car in the garage first" : liftBusy ? "The elevator is moving" : null, OnDone = l => l.StartCoroutine(l.LiftDown(false)) });
            }
        }

        bool CarInGarage => MyCar != null && !Save.carBelow && Home.GarageInside.Contains(new Vector2(MyCar.transform.position.x, MyCar.transform.position.z));

        /// The roll-up door, the beacon and the backup camera, every frame.
        void GarageTick()
        {
            RearCamTick();
            if (Home.GarageDoor == null) return;
            bool want = liftBusy || garageHeldOpen || rollingOut
                || (InCar && MyCar != null && (MyCar.transform.position - Home.GarageSpot).magnitude < 12)
                || (!InCar && ShopIn == null && !AtWork && (You.transform.position - Home.GarageSpot).magnitude < 4.6f);
            float before = garageDoorOpen;
            garageDoorOpen = Mathf.MoveTowards(garageDoorOpen, want ? 1 : 0, Time.unscaledDeltaTime / 1.4f);
            if (before != garageDoorOpen)
            {
                if ((before == 0 || before == 1) && Time.timeSinceLevelLoad > 2) Sfx("ui_open_002", 0.25f);
                float h = 2.4f * (1 - 0.88f * Mathf.SmoothStep(0, 1, garageDoorOpen));
                Home.GarageDoor.position = new Vector3(16.9f, 2.4f - h / 2, -6.02f);
                Home.GarageDoor.localScale = new Vector3(1, h / 2.4f, 1);
            }
            Home.GarageBeacon(liftBusy);
            // If the car got moved some other way (a new car from Row Motors), it isn't in the vault anymore.
            if (Save.carBelow && MyCar != null && !liftBusy && !superOut && (MyCar.transform.position - Vault.VaultSpot).magnitude > 8 && !inRide) Save.carBelow = false;
        }

        // ---------- Buying ----------

        public void OpenGarageShop()
        {
            Hud.OpenModal("Garage upgrades", new Vector2(1300, 690), out var body);
            var sum = Ui.Label("Sum", body, "Oakline Builders  ·  built today", 22, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(sum.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(800, 30));
            var back = Hud.Pill(body, "‹  Back", new Color(1, 1, 1, 0.14f), Color.white, 20, () => { Hud.CloseModal(); OpenUpgrades(); });
            Ui.Place((RectTransform)back.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, 6), new Vector2(160, 46));

            var one = new List<(string, bool, Action)>();
            if (Save.garage >= 1) one.Add(("Go to the garage", true, () => { Hud.CloseModal(); ShowGarage(); }));
            else one.Add((CanBuy(Save, GaragePrice[1]) ? "Build it · $" + GaragePrice[1].ToString("N0") : "Needs $" + GaragePrice[1].ToString("N0"), CanBuy(Save, GaragePrice[1]), () => { Hud.CloseModal(); BuyGarage(1); }));
            RoomCard(body, 0, 2, Save.garage >= 1 ? "Garage ✓" : "Garage", "car", "#4F7CC7",
                "A garage over your driveway. The roll-up door opens as you pull in, with shelves, a workbench and a bright light inside. Back in with the rear camera!", one);

            var two = new List<(string, bool, Action)>();
            if (Save.garage >= 2) two.Add(("Go down to the vault", true, () => { Hud.CloseModal(); StartCoroutine(WalkDown()); }));
            else if (Save.garage < 1) two.Add(("Build the garage first", false, null));
            else two.Add((CanBuy(Save, GaragePrice[2]) ? "Build it · $" + GaragePrice[2].ToString("N0") : "Needs $" + GaragePrice[2].ToString("N0"), CanBuy(Save, GaragePrice[2]), () => { Hud.CloseModal(); BuyGarage(2); }));
            RoomCard(body, 1, 2, Save.garage >= 2 ? "Underground vault ✓" : "Underground vault", "car", "#2E3340",
                "The garage floor becomes a car elevator. Ride it down to your own vault under the house: glowing walls, a detailing station, a tool chest, show bays and a lounge with a drinks fridge.", two);
        }

        void BuyGarage(int level)
        {
            if (!CanBuy(Save, GaragePrice[level])) { Toast(ShortBy(Save, GaragePrice[level]), true); return; }
            Spend(GaragePrice[level], "Oakline Builders");
            Save.garage = level;
            ApplyGarage();
            Sfx("jingle_skill", 0.7f);
            Toast(level == 1 ? "Your garage is built! Pull in and the door opens for you." : "The vault is done! Stop in the garage and take the elevator down.");
            ShowGarage();
        }

        void ShowGarage()
        {
            if (ShopIn != null || AtWork) return;
            if (InCar) ExitCar();
            You.ResetAll();
            You.Grid = null;
            You.Place(new Vector3(17.6f, 0, -7.6f), 0);
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = You.transform;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = Home.GarageSpot; Rig.Yaw = 15; Rig.Pitch = 30; Rig.Distance = 12;
            Rig.Snap();
        }

        // ---------- The elevator ----------

        IEnumerator Curtain(float to, float seconds)
        {
            if (curtain == null)
            {
                curtain = Ui.Panel("Curtain", Hud.Root, new Color(0, 0, 0, 0));
                curtain.type = Image.Type.Simple;
                curtain.sprite = null;
                Ui.Stretch(curtain.rectTransform, -40, -40, -40, -40);
            }
            curtain.transform.SetAsLastSibling();
            curtain.gameObject.SetActive(true);
            float from = curtain.color.a;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / seconds)
            {
                curtain.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t));
                yield return null;
            }
            curtain.color = new Color(0, 0, 0, to);
            if (to <= 0) curtain.gameObject.SetActive(false);
        }

        IEnumerator Move(Transform lift, Transform car, float from, float to, float seconds)
        {
            Sfx("ui_open_002", 0.4f);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / seconds)
            {
                float y = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t));
                if (lift != null) { var p = lift.position; p.y = y; lift.position = p; }
                if (car != null) { var c = car.position; c.y = y; car.position = c; }
                yield return null;
            }
            if (lift != null) { var p = lift.position; p.y = to; lift.position = p; }
            if (car != null) { var c = car.position; c.y = to; car.position = c; }
            Sfx("ui_confirmation_002", 0.4f);
        }

        void GarageCam()
        {
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = Home.GarageSpot + Vector3.up * 0.4f; Rig.Yaw = 15; Rig.Pitch = 52; Rig.Distance = 11;
            Rig.Snap();
        }

        /// Down with the car. If you're driving, you ride along and step out in the vault.
        IEnumerator LiftDown(bool driving)
        {
            if (liftBusy || MyCar == null) yield break;
            liftBusy = true;
            MyCar.Stop();
            var car = MyCar.transform;
            car.SetPositionAndRotation(new Vector3(Home.GarageSpot.x, 0, Home.GarageSpot.z), Quaternion.Euler(0, 180, 0));
            if (driving) { Dash.SetAction("Going down...", null); Rig.Walker = null; }
            GarageCam();
            yield return Move(Home.GarageLift, car, 0, -ShaftDepth, 3.2f);
            if (driving)
            {
                yield return Curtain(1, 0.4f);
                car.position = new Vector3(car.position.x, 0, car.position.z);
                liftBusy = false;
                ExitCar();
                liftBusy = true;
            }
            car.SetPositionAndRotation(Vault.VaultSpot, Quaternion.identity);
            Save.carBelow = true;
            SaveCar();
            PlaceCarThing();
            if (Home.GarageLift != null) Home.GarageLift.position = new Vector3(Home.GarageLift.position.x, 0, Home.GarageLift.position.z);
            if (driving)
            {
                EnterVault(true);
                Vault.VaultLift.position = new Vector3(Vault.VaultLift.position.x, -ShaftDepth, Vault.VaultLift.position.z);
                car.position = new Vector3(car.position.x, -ShaftDepth, car.position.z);
                yield return Curtain(0, 0.4f);
                yield return Move(Vault.VaultLift, car, -ShaftDepth, 0, 2.6f);
                if (Save.First("vault")) Toast("Welcome to the vault! Tap your car and Drive to ride the elevator back up.");
            }
            else
            {
                Toast("Your car is parked in the vault.");
                Rig.FollowTarget = You.transform;
            }
            liftBusy = false;
        }

        /// Up with the car. From the vault you ride along and drive off; from the panel it just parks.
        IEnumerator LiftUp(bool drive)
        {
            if (liftBusy || MyCar == null || !Save.carBelow) yield break;
            bool below = Below;
            if (!below && garageUpTo != null) { var to = garageUpTo; garageUpTo = null; yield return CarUpTo(to); yield break; }
            if (below && !CanDriveOut()) yield break;
            liftBusy = true;
            var car = MyCar.transform;
            if (below && drive)
            {
                // One continuous ride: up the shaft, out through the lawn flaps, off to the street.
                yield return RideUp(MyCar);
                Save.carBelow = false;
                liftBusy = false;
                You.gameObject.SetActive(true);
                EnterCar();
                SaveCar();
                PlaceCarThing();
                yield break;
            }
            if (below)
            {
                ExitVault(Home.GaragePanelStand);
                You.gameObject.SetActive(!drive);
            }
            car.SetPositionAndRotation(new Vector3(Home.GarageSpot.x, -ShaftDepth, Home.GarageSpot.z), Quaternion.Euler(0, 180, 0));
            if (Home.GarageLift != null) Home.GarageLift.position = new Vector3(Home.GarageLift.position.x, -ShaftDepth, Home.GarageLift.position.z);
            RiseCam();
            garageDoorOpen = 1; SetGarageDoor();
            yield return Move(Home.GarageLift, car, -ShaftDepth, 0, 3.0f);
            Save.carBelow = false;
            liftBusy = false;
            You.gameObject.SetActive(true);
            if (drive) { yield return RollOut(); EnterCar(); }
            else Rig.FollowTarget = You.transform;
            SaveCar();
            PlaceCarThing();
        }

        /// Looking in through the open garage door from the driveway, so you see the floor
        /// (and the car on it) rise up out of the shaft.
        void RiseCam()
        {
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = Home.GarageSpot + new Vector3(0, 0.2f, -0.6f); Rig.Yaw = 8; Rig.Pitch = 24; Rig.Distance = 12;
            Rig.Snap();
        }

        bool rollingOut;

        /// The car pulls out of the garage and down the driveway to the street by itself,
        /// easing in and out, with the camera following, then hands you the wheel.
        IEnumerator RollOut()
        {
            if (MyCar == null) yield break;
            rollingOut = true;
            var car = MyCar.transform;
            var from = new Vector3(Home.GarageSpot.x, 0, Home.GarageSpot.z);
            var to = new Vector3(Home.GarageSpot.x, 0, Home.GarageSpot.z - 9.5f);
            car.SetPositionAndRotation(from, Quaternion.Euler(0, 180, 0));
            MyCar.Running = true;
            MyCar.SetLights(darkness > 0.3f);
            Rig.FollowTarget = car;
            const float Secs = 3.2f;
            for (float t = 0; t < Secs; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / Secs);
                car.position = Vector3.Lerp(from, to, k);
                Rig.Yaw = Mathf.LerpAngle(8, 180, Mathf.SmoothStep(0, 1, t / Secs));
                Rig.Distance = Mathf.Lerp(12, 9, k);
                yield return null;
            }
            car.position = to;
            MyCar.Stop();
            rollingOut = false;
        }

        void SetGarageDoor()
        {
            if (Home.GarageDoor == null) return;
            float h = 2.4f * (1 - 0.88f * Mathf.SmoothStep(0, 1, garageDoorOpen));
            Home.GarageDoor.position = new Vector3(16.9f, 2.4f - h / 2, -6.02f);
            Home.GarageDoor.localScale = new Vector3(1, h / 2.4f, 1);
        }

        /// Tap the roll-up door itself: open or close it, head down to the vault, or call the car up.
        void GarageDoorThing()
        {
            if (garageDoorThing != null || Home.GarageDoor == null) return;
            var go = Home.GarageDoor.gameObject;
            var box = go.GetComponent<BoxCollider>() ?? go.AddComponent<BoxCollider>();
            box.size = new Vector3(4.2f, 2.4f, 0.4f);
            garageDoorThing = go.AddComponent<Thing>();
            garageDoorThing.Id = "garagedoor"; garageDoorThing.Title = "Garage door";
            garageDoorThing.Stand = new Vector3(16.9f, 0, -7.4f); garageDoorThing.Face = 0;
            garageDoorThing.Add(new Act { Name = "Open the garage door", Minutes = 0, Blocked = s => garageHeldOpen ? "It's already open" : null, OnDone = l => { l.garageHeldOpen = true; Sfx("ui_open_002", 0.4f); } });
            garageDoorThing.Add(new Act { Name = "Close the garage door", Minutes = 0, Blocked = s => !garageHeldOpen ? "It's already closed" : null, OnDone = l => { l.garageHeldOpen = false; } });
            garageDoorThing.Add(new Act { Name = "Go down to the vault", Minutes = 0, Blocked = s => s.garage < 2 ? "Build the underground vault first (Upgrades)" : liftBusy ? "The elevator is moving" : null, OnDone = l => { l.garageHeldOpen = true; l.StartCoroutine(l.WalkDown()); } });
            garageDoorThing.Add(new Act { Name = "Bring a car up", Minutes = 0, Blocked = s => s.garage < 2 ? "Build the underground vault first (Upgrades)" : liftBusy ? "The elevator is moving" : !s.carBelow && s.fleet.Count == 0 ? "No cars down in the vault" : null, OnDone = l => { l.garageUpTo = null; l.OpenCarPicker(true); } });
        }

        IEnumerator WalkDown()
        {
            if (!liftBusy) DownFrom(Homes[0]);
            yield break;
        }

        void EnterVault(bool byCar)
        {
            ShopIn = Vault;
            You.ResetAll();
            You.Grid = Vault.Grid;
            var at = byCar ? Vault.VaultSpot + new Vector3(-1.9f, 0, -0.6f) : Vault.Entry;
            You.Place(at, byCar ? 180 : 90);
            bool withYou = Mochi.Riding || (Mochi.transform.position - Home.GarageSpot).magnitude < 14;
            if (withYou) Mochi.GoInside(Vault.Grid, at + new Vector3(0.6f, 0, -0.8f));
            MochiAway = !withYou;
            ShopCamera();
            Sfx("ui_open_002", 0.5f);
        }

        void ExitVault(Vector3 at)
        {
            ShopIn = null;
            You.ResetAll();
            You.Grid = null;
            You.Place(at, 90);
            if (Mochi.Indoors) Mochi.GoOutside(at + new Vector3(-0.8f, 0, -0.6f));
            MochiAway = true;
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = at; Rig.Yaw = 0; Rig.Pitch = 42; Rig.Distance = 16;
            Rig.FollowTarget = You.transform;
            Rig.Snap();
        }

        void LeaveVault() => SurfaceHome(false);

        // ---------- Screenshot tour ----------

        IEnumerator GarageShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            if (ShopIn != null) { if (ShopIn == Vault) ExitVault(Home.GaragePanelStand); else if (InVilla) LeaveVilla(); }
            if (InCar) ExitCar();
            Save.minute = 11 * 60;
            Save.garage = 2; ApplyGarage();
            Save.carBelow = false;
            MyCar.transform.SetPositionAndRotation(new Vector3(16.6f, 0, -11.5f), Quaternion.Euler(0, 180, 0));
            MyCar.Stop();
            PlaceCarThing();
            // Backing in with the rear camera.
            EnterCar();
            reverseGear = true;
            yield return snap("150-rear-camera", 2.5f);
            reverseGear = false;
            MyCar.transform.SetPositionAndRotation(new Vector3(Home.GarageSpot.x, 0, Home.GarageSpot.z), Quaternion.Euler(0, 180, 0));
            MyCar.Stop();
            ExitCar();
            You.Place(new Vector3(17.4f, 0, -8.4f), 0);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            Rig.Focus = Home.GarageSpot + Vector3.up * 0.8f; Rig.Yaw = 12; Rig.Pitch = 22; Rig.Distance = 12;
            yield return snap("151-garage", 2.5f);
            You.Place(Home.GaragePanelStand, 90);
            StartCoroutine(LiftDown(false));
            yield return snap("152-car-elevator", 1.8f);
            float wait = 0;
            while (liftBusy && wait < 20) { wait += Time.unscaledDeltaTime; yield return null; }
            EnterVault(false);
            yield return snap("153-vault", 2.5f);
            Rig.Focus = Vault.VaultSpot + Vector3.up * 0.6f; Rig.Yaw = 30; Rig.Pitch = 30; Rig.Distance = 9;
            yield return snap("154-vault-car", 1.5f);
            // Back up and out again, so later shots find the car on the driveway.
            ExitVault(Home.GaragePanelStand);
            StartCoroutine(LiftUp(false));
            wait = 0;
            while (liftBusy && wait < 20) { wait += Time.unscaledDeltaTime; yield return null; }
            if (curtain != null) curtain.gameObject.SetActive(false);
        }
    }
}
