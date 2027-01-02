using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Every car you buy is yours to keep. The one you're using lives in the Save.car* fields as
    /// before; the rest wait in Save.fleet and park in the vault's show bays. "Bring the car up"
    /// and "Switch cars" let you pick any of them.
    public partial class Life
    {
        readonly List<Car> fleetCars = new List<Car>();
        readonly List<Vector2Int> fleetBlocked = new List<Vector2Int>();

        /// Spots in the vault for cars that aren't out: Bay 3, Bay 4, then beside the elevator.
        Vector3 FleetSpot(int i)
        {
            float[] xs = { 13.6f, 16.4f, 7.55f };
            return Vault.O + new Vector3(xs[i], 0, i < 2 ? 6.8f : 6.4f);
        }
        const int FleetShown = 3;

        string CarName(int model) => Car.Lineup[Mathf.Clamp(model, 0, Car.Lineup.Length - 1)].Full;

        OwnedCar PackCurrent() => new OwnedCar
        {
            model = Save.car, paint = Save.carPaint ?? "", glow = Save.carGlow ?? "", spoiler = Save.carSpoiler, stage = Save.carStage,
            rim = Save.carRim, caliper = Save.carCaliper, tint = Save.carTint, kitFinish = Save.kitFinish, nitrous = Save.nitrous,
            parts = (int[])(Save.carParts ?? new int[PerfParts.Length]).Clone(), kit = (int[])(Save.kit ?? new int[10]).Clone(),
            fuel = MyCar != null && !superOut ? MyCar.Fuel : Save.carFuel,
            garage = Save.carGarage, bay = Save.carBay, look = CarLook.Of(Save.carLook),
        };

        void Unpack(OwnedCar c)
        {
            Save.car = c.model; Save.carPaint = c.paint ?? ""; Save.carGlow = c.glow ?? ""; Save.carSpoiler = c.spoiler; Save.carStage = c.stage;
            Save.carRim = c.rim; Save.carCaliper = c.caliper; Save.carTint = c.tint; Save.kitFinish = c.kitFinish; Save.nitrous = c.nitrous;
            Save.carParts = c.parts != null && c.parts.Length == PerfParts.Length ? (int[])c.parts.Clone() : new int[PerfParts.Length];
            Save.kit = c.kit != null && c.kit.Length == 10 ? (int[])c.kit.Clone() : new int[10];
            Save.carFuel = c.fuel;
            Save.carLook = CarLook.Of(c.look);
            Save.carGarage = c.garage; Save.carBay = c.bay;
        }

        /// One time: the cars bought before you could keep more than one come back to the vault.
        void RestoreOldCars()
        {
            if (Save.carsBack) return;
            Save.carsBack = true;
            if (!Save.carClaimed) return;
            var back = new List<string>();
            foreach (var name in new[] { "Mustang Dark Horse", "370Z", "R-Spec GT" })
            {
                int m = Array.FindIndex(Car.Lineup, x => x.Name == name);
                if (m < 0 || m == Save.car || Save.fleet.Exists(f => f.model == m)) continue;
                Save.fleet.Add(new OwnedCar { model = m });
                back.Add(CarName(m));
            }
            if (back.Count > 0) Toast("Back in your vault: " + string.Join(", ", back) + ". Tap the garage door and Bring a car up to drive any of them.");
        }

        /// Your current car stays yours when you buy another: it goes down to the vault.
        void KeepOldCar()
        {
            if (!Save.carClaimed || superOut) return;
            var old = PackCurrent();
            Save.fleet.Add(old);
            Save.carGarage = 0;      // the bay goes with the old car
            Toast("Your " + CarName(Save.car) + " is parked in " + (old.garage > 0 ? ParkedAt(old.garage, old.bay) : Save.garage >= 2 ? "your vault" : "your garage") + ". You keep every car you buy.");
        }

        /// The parked cars in the vault bays, rebuilt from the save.
        void RefreshFleet()
        {
            foreach (var c in fleetCars) if (c != null && !wareCars.Exists(w => w.car == c)) Destroy(c.gameObject);
            fleetCars.Clear();
            if (Vault != null) foreach (var cell in fleetBlocked) Vault.Grid.Block(cell, false);
            fleetBlocked.Clear();
            fleetSlot.Clear();
            if (Save.fleet == null) return;
            PlaceFleet();
            var mine = PackCurrent();
            for (int i = 0; i < Save.fleet.Count; i++)
            {
                int idx = i;
                var o = Save.fleet[i];
                fleetCars.Add(null);         // one entry per car, so the numbers match; not every car stands somewhere
                var garage = CarBays.ById(o.garage);
                if (garage != null && garage.Valid(o.bay))
                {
                    fleetCars[i] = GarageCar(garage, o, idx);
                    continue;
                }
                if (Vault == null || !fleetSlot.TryGetValue(i, out int slot)) continue;
                var at = FleetSpot(slot);
                var car = Car.Spawn(transform, Car.Lineup[Mathf.Clamp(o.model, 0, Car.Lineup.Length - 1)], at, 0);
                car.Running = false; car.Player = false; car.Stop();
                Unpack(o); ApplyMods(car);
                fleetCars[i] = car;
                var t = car.gameObject.AddComponent<Thing>();
                t.Id = "fleetcar"; t.Title = CarName(o.model);
                t.Stand = at + new Vector3(-1.6f, 0, -0.4f); t.Face = 90;
                t.Add(new Act { Name = "Drive this one", Minutes = 0.5f, Anim = "idle", Blocked = s => liftBusy ? "The elevator is moving" : testing ? "Finish the test drive first" : null, OnDone = l => l.StartCoroutine(l.DriveFleetCar(idx)) });
                t.Add(new Act { Name = "Admire it", Minutes = 20, Anim = "idle", Main = Need.Fun, Gain = 26, Line = "Look at that." });
                t.Add(new Act { Name = "Move it to the warehouse", Minutes = 0, Blocked = s => HasWare(WareHall) ? null : "Build the car warehouse first (Home upgrades)", OnDone = l => l.OpenWareMove(idx) });
                for (int x = -1; x <= 1; x++)
                    for (int z = -3; z <= 3; z++)
                    {
                        var c = HouseGrid.ToCell(at + new Vector3(x, 0, z));
                        var w = HouseGrid.ToWorld(c);
                        if (Mathf.Abs(w.x - at.x) < 1.0f && Mathf.Abs(w.z - at.z) < 2.3f && !fleetBlocked.Contains(c)) { Vault.Grid.Block(c); fleetBlocked.Add(c); }
                    }
            }
            Unpack(mine);
            RefreshWarehouse();
        }

        readonly Dictionary<int, int> fleetSlot = new Dictionary<int, int>();   // which vault bay a car stands in

        /// One of your cars waiting in a city garage: tap it to get in and drive off.
        Car GarageCar(IBays g, OwnedCar o, int idx)
        {
            var car = Car.Spawn(transform, Car.Lineup[Mathf.Clamp(o.model, 0, Car.Lineup.Length - 1)], g.BaySpot(o.bay), g.BayYaw(o.bay));
            car.Running = false; car.Player = false; car.Stop();
            Unpack(o); ApplyMods(car);
            var t = car.gameObject.AddComponent<Thing>();
            t.Id = "garagecar"; t.Title = CarName(o.model);
            t.Stand = car.DriverDoor; t.Face = car.transform.eulerAngles.y + 90;
            TowMind(car, o.garage, o.bay);
            t.Add(new Act { Name = "Drive", Minutes = 0.5f, Anim = "idle", OnDone = l => l.TakeFromGarage(idx) });
            t.Add(new Act { Name = "Admire it", Minutes = 20, Anim = "idle", Main = Need.Fun, Gain = 26, Line = "Look at that." });
            return car;
        }

        /// Make fleet car i your current car (the current one takes its place in the fleet).
        /// below: the new car waits on the vault elevator; otherwise it appears at (at, yaw).
        void SwapTo(int i, bool below, Vector3 at, float yaw)
        {
            if (i < 0 || i >= Save.fleet.Count || InCar || superOut || inRide) return;
            SaveCar();
            var cur = PackCurrent();
            var pick = Save.fleet[i];
            Save.fleet[i] = cur;
            // Swapped on the spot in a garage: the new car gets the bay and the old one goes home. Taking
            // a car out of its own bay leaves yours where it's parked.
            var bays = CarBays.ById(cur.garage);
            if (!below && bays != null && (bays.BaySpot(cur.bay) - at).magnitude < 3) { pick.garage = cur.garage; pick.bay = cur.bay; cur.garage = 0; }
            else
            {
                bays = CarBays.ById(pick.garage);
                if (below || bays == null || (bays.BaySpot(pick.bay) - at).magnitude > 3) pick.garage = 0;
            }
            Unpack(pick);
            UnblockCar();
            if (bow != null) Destroy(bow);
            Destroy(MyCar.gameObject);
            Save.carBelow = below;
            Save.carX = at.x; Save.carZ = at.z; Save.carYaw = yaw; Save.parkedOnStreetAt = -1;
            spawnY = at.y;
            SpawnMyCar(!below);
            spawnY = 0;
            RefreshFleet();
        }

        /// In the vault: the car rolls onto the elevator (yours rolls off into its bay), and up you go.
        IEnumerator DriveFleetCar(int i)
        {
            if (liftBusy || i >= Save.fleet.Count || !CanDriveOut()) yield break;
            liftBusy = true;
            You.ResetAll();
            var parked = i < fleetCars.Count ? fleetCars[i] : null;
            var spot = FleetSpot(fleetSlot.TryGetValue(i, out int slot) ? slot : FleetShown - 1);
            bool mineOnPlate = Save.carBelow && MyCar != null;
            Vector3 aFrom = parked != null ? parked.transform.position : spot, bFrom = mineOnPlate ? MyCar.transform.position : Vector3.zero;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 2.2f)
            {
                float k = Mathf.SmoothStep(0, 1, t);
                if (parked != null) parked.transform.position = Vector3.Lerp(aFrom, Vault.VaultSpot, k);
                if (mineOnPlate) MyCar.transform.position = Vector3.Lerp(bFrom, spot, k);
                yield return null;
            }
            liftBusy = false;
            SwapTo(i, true, Vault.VaultSpot, 0);
            if (ShopIn == Vault) yield return LiftUp(true);
            else yield return LiftUp(false);
        }

        /// The list of every car you own. up: bring the chosen one up the elevator to the garage.
        void OpenCarPicker(bool up)
        {
            if (InCar) { Toast("Get out of the car first.", true); return; }
            if (superOut) { Toast("Park the Phantom first.", true); return; }
            var items = new List<RadialDial.Item>();
            // Every car on the dial is a photo of the car itself, with its own paint and parts.
            void Add(OwnedCar o, string sub, bool ok, Action pick, bool current = false) => items.Add(new RadialDial.Item
            {
                Label = CarName(o.model), Sub = sub, Enabled = ok, Pick = pick, Current = current,
                ModelKey = CarKey(o),
                Model = r => CarForPhoto(r, o),
            });
            if (up)
            {
                if (Save.carBelow) Add(PackCurrent(), "On the elevator  ·  bring it up", !liftBusy, () => StartCoroutine(LiftUp(false)), true);
                else Add(PackCurrent(), Save.carGarage > 0 ? ParkedAt(Save.carGarage, Save.carBay) : "Out now  ·  in use", false, null, true);
            }
            else Add(PackCurrent(), "The one you're using", false, null, true);
            for (int i = 0; i < Save.fleet.Count; i++)
            {
                int idx = i;
                bool away = Save.fleet[i].garage > 0;        // out in a city garage: go and get it, or swap to it from where you are
                string where = away ? ParkedAt(Save.fleet[i].garage, Save.fleet[i].bay) : null;
                Add(Save.fleet[i], up ? where ?? (Save.fleet[i].slot > 0 ? "In the warehouse  ·  bring it up" : "In the vault  ·  bring it up") : where ?? "Swap to this one", !liftBusy && !(up && away), () =>
                {
                    if (up)
                    {
                        // Your car goes back down to its bay; the chosen one rides up.
                        SwapTo(idx, true, Vault.VaultSpot, 0);
                        StartCoroutine(LiftUp(false));
                    }
                    else
                    {
                        var p = MyCar.transform.position; float y = MyCar.transform.eulerAngles.y;
                        SwapTo(idx, Save.carBelow, p, y);
                        Burst(MyCar.transform.position + Vector3.up * 1.5f, Hud.Gold);
                        Toast("Your " + CarName(Save.car) + " is here. The other one went home to your " + (Save.garage >= 2 ? "vault" : "garage") + ".");
                    }
                });
            }
            Hud.OpenDial(up ? "Bring a car up" : "Your cars", items, new RadialDial.Options { Icon = up ? "elevator" : "automobile" });
        }

        /// A name for exactly this car's looks, so its photo is only taken once.
        static string CarKey(OwnedCar o) => "car" + JsonUtility.ToJson(new OwnedCar { model = o.model, paint = o.paint, glow = o.glow, spoiler = o.spoiler, stage = o.stage, rim = o.rim, caliper = o.caliper, tint = o.tint, kitFinish = o.kitFinish, kit = o.kit, parts = o.parts, nitrous = o.nitrous, look = CarLook.Of(o.look) });

        GameObject CarForPhoto(Transform parent, OwnedCar o)
        {
            var c = Car.Spawn(parent, Car.Lineup[Mathf.Clamp(o.model, 0, Car.Lineup.Length - 1)], parent.position, 0);
            c.Running = false; c.Player = false; c.Stop();
            var mine = PackCurrent();   // mods are read from the save, so lend it this car's for a moment
            Unpack(o); ApplyMods(c); Unpack(mine);
            c.enabled = false;   // just standing there for its picture
            Car.All.Remove(c);
            return c.gameObject;
        }

        // ---------- Screenshot tour ----------

        IEnumerator FleetShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            if (InCar) ExitCar();
            Save.minute = 11 * 60;
            Save.gunRoom = true; ApplyGunRoom(); VaultWithHideout(); ApplyTunnel();
            Save.carClaimed = true;
            int n = Car.Lineup.Length;
            Save.fleet.Clear();
            Save.fleet.Add(new OwnedCar { model = n - 1, paint = "#C8322B" });
            Save.fleet.Add(new OwnedCar { model = n - 2 });
            Save.fleet.Add(new OwnedCar { model = n - 3, glow = "#2F7BFF" });
            Save.fleet.Add(new OwnedCar { model = 1 });
            RefreshFleet();
            EnterVault(false);
            Rig.FollowTarget = null;
            Rig.Focus = Vault.O + new Vector3(11f, 0.5f, 6.5f); Rig.Yaw = 10; Rig.Pitch = 38; Rig.Distance = 15; Rig.Snap();
            yield return snap("360-vault-fleet", 2.5f);
            OpenCarPicker(true);
            yield return snap("361-pick-a-car", 1.5f);
            Hud.CloseModal();
            StartCoroutine(DriveFleetCar(0));
            yield return snap("362-fleet-rolls-on", 1.4f);
            float wait = 0;
            while ((liftBusy || !InCar) && wait < 30) { wait += Time.unscaledDeltaTime; yield return null; }
            yield return snap("363-fleet-out", 1.0f);
            if (InCar) { MyCar.Stop(); ExitCar(); }
            OpenCarPicker(false);
            yield return snap("364-switch-cars", 1.5f);
            Hud.CloseModal();
        }

        // ---------- Ride test: every car through the vault elevator, with errors written down ----------

        IEnumerator RideTestShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var errors = new System.Text.StringBuilder();
            Application.LogCallback hook = (msg, trace, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    errors.AppendLine(Time.realtimeSinceStartup.ToString("0.0") + " " + type + ": " + msg + "\n" + trace);
            };
            Application.logMessageReceived += hook;
            int Find(string name) => Array.FindIndex(Car.Lineup, x => x.Name == name);
            Hud.CloseModal();
            if (InCar) ExitCar();
            Save.minute = 11 * 60;
            Save.gunRoom = true; ApplyGunRoom(); VaultWithHideout(); ApplyTunnel();
            Save.carClaimed = true;
            // You: the Mustang down on the elevator. The vault: 370Z, R-Spec GT, STI.
            UnblockCar(); Destroy(MyCar.gameObject);
            Save.car = Mathf.Max(0, Find("Mustang Dark Horse")); Save.carBelow = true;
            SpawnMyCar(false);
            Save.fleet.Clear();
            foreach (var n in new[] { "370Z", "R-Spec GT", "WRX STI" }) { int m = Find(n); if (m >= 0) Save.fleet.Add(new OwnedCar { model = m }); }
            RefreshFleet();
            EnterVault(false);
            Rig.FollowTarget = null;
            Rig.Focus = Vault.O + new Vector3(11f, 0.5f, 6.5f); Rig.Yaw = 10; Rig.Pitch = 38; Rig.Distance = 15; Rig.Snap();
            yield return snap("370-ride-test-vault", 2.0f);
            int k = 0;
            for (int car = 0; car < 3; car++)
            {
                errors.AppendLine("--- driving fleet car 0: " + (Save.fleet.Count > 0 ? CarName(Save.fleet[0].model) : "none") + " (current " + CarName(Save.car) + ")");
                if (ShopIn != Vault) EnterVault(false);
                StartCoroutine(DriveFleetCar(0));
                for (int f = 0; f < 6; f++) yield return snap("37" + (k++ % 10) + "-ride-" + car + "-" + f, 1.4f);
                float wait = 0;
                while ((liftBusy || !InCar) && wait < 25) { wait += Time.unscaledDeltaTime; yield return null; }
                errors.AppendLine("after ride: InCar=" + InCar + " liftBusy=" + liftBusy + " car=" + CarName(Save.car) + " pos=" + (MyCar != null ? MyCar.transform.position.ToString() : "null") + " camMode=" + Rig.Mode);
                yield return snap("38" + car + "-ride-out-" + car, 0.8f);
                // Back down through the hatch so the next car can come up.
                if (InCar)
                {
                    MyCar.transform.SetPositionAndRotation(Home.LiftAt + new Vector3(0, 0, -1.5f), Quaternion.Euler(0, 180, 0)); MyCar.Stop();
                    StartCoroutine(HatchDown());
                    wait = 0;
                    while (liftBusy && wait < 25) { wait += Time.unscaledDeltaTime; yield return null; }
                    errors.AppendLine("after down: ShopIn vault=" + (ShopIn == Vault) + " carBelow=" + Save.carBelow + " camMode=" + Rig.Mode);
                }
            }
            // The garage door picker: bring a car up from outside.
            if (ShopIn == Vault) ExitVault(Home.GaragePanelStand);
            errors.AppendLine("--- picker up: " + (Save.fleet.Count > 0 ? CarName(Save.fleet[0].model) : "none"));
            SwapTo(0, true, Vault.VaultSpot, 0);
            StartCoroutine(LiftUp(false));
            yield return snap("385-picker-up", 2.0f);
            float w2 = 0;
            while (liftBusy && w2 < 25) { w2 += Time.unscaledDeltaTime; yield return null; }
            errors.AppendLine("after picker: liftBusy=" + liftBusy + " carBelow=" + Save.carBelow + " camMode=" + Rig.Mode);
            yield return snap("386-picker-done", 1.0f);
            Application.logMessageReceived -= hook;
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "ride-report.txt"), errors.Length > 0 ? errors.ToString() : "no errors");
        }
    }
}
