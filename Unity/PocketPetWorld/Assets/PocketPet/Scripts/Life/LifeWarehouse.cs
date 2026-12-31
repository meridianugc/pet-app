using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace PocketPet
{
    /// The rooms that open off the vault: the car warehouse behind it and the tunnel station beside it.
    /// They're put together while you're down there and taken down a little while after you leave. The
    /// doors between them slide open as you walk up, and you just walk through.
    ///
    /// In the warehouse every spot is yours to fill: tap an empty one to pick a car for it, tap a car to
    /// drive it out or move it. A car on an upper deck slides out over the aisle and comes down first.
    public partial class Life
    {
        public const int WareHall = 1, WarePlatforms = 2, WareStacks = 4;
        public static int WarePrice(int bit) => bit == WareHall ? 60000 : bit == WarePlatforms ? 35000 : 45000;
        public static string WareTitle(int bit) => bit == WareHall ? "Car warehouse" : bit == WarePlatforms ? "Turning platforms" : "Double stacks";
        static readonly Vector3 WareAt = new Vector3(935, 0, 43), StationAt = new Vector3(930, 0, 30);

        Workplace warehouse, station;
        bool warehouseUp, stationUp;        // finished and wired
        float undergroundLeft;
        bool HasWare(int bit) => (Save.warehouse & bit) != 0;

        public string WareBlocked(int bit) => Save.garage < 2 ? "Vault first" : bit != WareHall && !HasWare(WareHall) ? "Warehouse first" : null;

        public bool BuyWare(int bit)
        {
            if (HasWare(bit)) return false;
            string no = WareBlocked(bit); int price = WarePrice(bit);
            if (no != null) { Toast(no + ".", true); return false; }
            if (!CanBuy(Save, price)) { Toast(ShortBy(Save, price), true); return false; }
            Spend(price, "Oakline Builders");
            Save.warehouse |= bit;
            UndergroundChanged();
            Sfx("jingle_skill", 0.7f);
            Toast(bit == WareHall ? "Your car warehouse is dug out. Walk through the big steel doors at the back of the vault." : bit == WarePlatforms ? "Three turning platforms, lit from below. Tap one to put a car on it." : "Six double stacks along the back wall: twelve more spots.");
            Save.Write();
            return true;
        }

        /// Something was bought: show it right away if the rooms are standing.
        void UndergroundChanged()
        {
            if (warehouseUp && warehouse != null) { warehouse.ShowWarehouse(Save.warehouse); RefreshFleet(); }
        }

        bool NearKiosk => ShopIn == null && !AtWork && !InCar && kioskHere != null && Flat(kioskHere.Stand - You.transform.position).magnitude < 16;

        void UndergroundTick()
        {
            bool down = Below || inRide || liftBusy && Under != null && ShopIn == Vault;
            bool want = down || NearKiosk || garageRide && ShopIn == station;
            if (!want)
            {
                if (warehouse == null && station == null) { undergroundLeft = 0; return; }
                undergroundLeft += Time.unscaledDeltaTime;
                if (undergroundLeft > RoomStays) DropUnderground();
                return;
            }
            undergroundLeft = 0;
            if (Vault == null) return;
            if (warehouse == null && down && Save.garage >= 2 && HasWare(WareHall)) { warehouse = Workplace.Build(transform, "warehouse", WareAt, true); return; }
            if (warehouse != null && !warehouseUp) { if (PutTogether(warehouse)) WireWarehouse(); return; }     // one at a time
            if (station == null && Save.tunnelLine && (Save.garage >= 2 || NearKiosk)) { station = Workplace.Build(transform, "station", StationAt, true); return; }
            if (station != null && !stationUp) { if (PutTogether(station)) WireStation(); return; }
            UndergroundDoors();
            if (warehouseUp) WarehouseTick();
        }

        /// A few thousandths of a second of building. True when it's all there.
        bool PutTogether(Workplace w)
        {
            if (!w.Unfinished) return true;
            var clock = Stopwatch.StartNew(); double room = Time.unscaledDeltaTime > 0.019f ? 2 : 4;
            do w.BuildSome(); while (w.Unfinished && clock.Elapsed.TotalMilliseconds < room);
            return false;
        }

        void DropUnderground()
        {
            undergroundLeft = 0;
            bool cars = warehouse != null;
            foreach (var w in wareCars) if (w.car != null) Destroy(w.car.gameObject);
            wareCars.Clear(); warePending.Clear();
            warehouseUp = stationUp = false;
            TakeDown(ref warehouse); TakeDown(ref station);
            if (Vault != null)
            {
                Vault.SetWareDoor(0); Vault.SetStationDoor(0);
                foreach (var g in Vault.EarthBehind) if (g != null) g.SetActive(true);
                foreach (var g in Vault.EarthLeft) if (g != null) g.SetActive(true);
            }
            if (cars) RefreshFleet();
        }

        // ---------- Doors and walking through ----------

        void UndergroundDoors()
        {
            var me = You.transform.position;
            bool Near(Vector3 door) => (ShopIn == Vault || ShopIn == warehouse || ShopIn == station) && Flat(door - me).magnitude < 3.4f;
            Vector3 wareDoor = Vault.O + new Vector3(Workplace.WareDoorAt, 0, Vault.D + 0.5f), stationDoor = Vault.O + new Vector3(-0.5f, 0, Workplace.StationDoorAt);
            float a = Mathf.MoveTowards(Vault.WareDoorOpen, warehouseUp && Near(wareDoor) ? 1 : 0, Time.unscaledDeltaTime / 0.7f);
            if (a != Vault.WareDoorOpen) { if (Vault.WareDoorOpen == 0 || Vault.WareDoorOpen == 1) Sfx("ui_open_002", 0.35f); Vault.SetWareDoor(a); }
            float b = Mathf.MoveTowards(Vault.StationDoorOpen, stationUp && StationIsHome && Near(stationDoor) ? 1 : 0, Time.unscaledDeltaTime / 0.6f);
            if (b != Vault.StationDoorOpen) { if (Vault.StationDoorOpen == 0 || Vault.StationDoorOpen == 1) Sfx("ui_open_002", 0.35f); Vault.SetStationDoor(b); }

            if (tunnelBusy || liftBusy || garageRide || Hud.Busy || You.Current != null) return;
            if (ShopIn == Vault && a > 0.6f && me.z > Vault.O.z + Vault.D - 1.05f && Mathf.Abs(me.x - wareDoor.x) < 1.0f) CrossIntoWarehouse();
            else if (ShopIn == warehouse && warehouseUp && me.z < warehouse.O.z + 1.05f && Mathf.Abs(me.x - wareDoor.x) < 1.1f) CrossBack(wareDoor + new Vector3(0, 0, -1.9f), 180);
            else if (ShopIn == Vault && b > 0.6f && me.x < Vault.O.x + 1.05f && Mathf.Abs(me.z - stationDoor.z) < 0.9f) CrossIntoStation();
            else if (ShopIn == station && stationUp && StationIsHome && me.x > station.O.x + station.W - 1.05f && Mathf.Abs(me.z - stationDoor.z) < 0.9f) CrossBack(stationDoor + new Vector3(1.9f, 0, 0), 90);
        }

        /// The next room along: same walk, same camera, no break in between.
        void CrossTo(Workplace room, Vector3 at, float yaw, bool turnCamera = false)
        {
            ShopIn = room;
            You.ResetAll();
            You.Grid = room.Grid;
            You.Place(at, yaw);
            if (Mochi.Indoors) Mochi.GoInside(room.Grid, at - Quaternion.Euler(0, yaw, 0) * new Vector3(0.6f, 0, -0.9f));
            MochiAway = !Mochi.Indoors;
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = room.Bounds;
            Rig.FollowTarget = You.transform;
            if (turnCamera) { Rig.EnterRoom(yaw); Rig.Snap(); }
        }

        void CrossIntoWarehouse()
        {
            if (!warehouseUp) return;
            CrossTo(warehouse, warehouse.Entry, 0);
            if (Save.First("warehouse")) Toast("The Collection. Tap a glowing spot to put a car on it, or a car to drive it out. The panel by the door changes the lights.");
        }

        void CrossBack(Vector3 at, float yaw) => CrossTo(Vault, at, yaw);

        // ---------- The warehouse ----------

        class WareCar { public OwnedCar own; public Car car; public string key; public int spot; }
        readonly List<WareCar> wareCars = new List<WareCar>();
        readonly Queue<int> warePending = new Queue<int>();
        float wareNext;

        void WireWarehouse()
        {
            warehouseUp = true;
            warehouse.ShowWarehouse(Save.warehouse);
            warehouse.HexColor(Save.hexLight);
            foreach (var g in Vault.EarthBehind) if (g != null) g.SetActive(false);
            Thing T(string id) => warehouse.Things.Find(t => t.Id == id);
            T("exit").Add(new Act { Name = "Go back to the vault", Minutes = 0, Door = true, OnDone = l => l.CrossBack(l.Vault.O + new Vector3(Workplace.WareDoorAt, 0, l.Vault.D - 1.4f), 180) });
            T("warelights").Add(new Act { Name = "Change the light color", Minutes = 0, OnDone = l => l.OpenHexLights() });
            foreach (int bit in new[] { WarePlatforms, WareStacks })
            {
                int b = bit;
                T("wareplan" + b).Add(new Act { Name = "Build them", Minutes = 0, Blocked = s => WareBlocked(b) ?? (CanBuy(s, WarePrice(b)) ? null : ShortBy(s, WarePrice(b))), OnDone = l => l.OpenHomeUps(l.Under) });
            }
            for (int i = 0; i < warehouse.WareSpots.Count; i++)
            {
                int k = i;
                warehouse.WareSpots[i].Thing.Add(new Act { Name = "Park a car here", Minutes = 0, Blocked = s => s.fleet.Count == 0 ? "Buy another car first: this is for the ones you're not driving" : null, OnDone = l => l.OpenWarePicker(k) });
            }
            RefreshFleet();
        }

        void WarehouseTick()
        {
            if (ShopIn == warehouse && !turningOut) warehouse.TurnPlatforms(Time.deltaTime);
            if (warePending.Count > 0 && Time.unscaledTime > wareNext)
            {
                wareNext = Time.unscaledTime + 0.12f;       // one car at a time, so nothing stops while they arrive
                int i = warePending.Dequeue();
                if (i < Save.fleet.Count && fleetSpot.TryGetValue(i, out int spot)) StandCar(i, spot);
            }
        }

        bool SpotOpen(int spot) => spot >= 0 && spot < Workplace.WareLayout.Count && HasWare(Workplace.WareLayout[spot].Section) && HasWare(WareHall);
        readonly Dictionary<int, int> fleetSpot = new Dictionary<int, int>();   // which warehouse spot a car stands on

        /// Says where every waiting car goes: the spot you chose for it, else a vault bay, else the next free
        /// spot in the warehouse.
        void PlaceFleet()
        {
            fleetSlot.Clear(); fleetSpot.Clear();
            var taken = new HashSet<int>(); int bay = 0;
            bool Away(OwnedCar o) { var g = CarBays.ById(o.garage); return g != null && g.Valid(o.bay); }
            for (int i = 0; i < Save.fleet.Count; i++)
            {
                var o = Save.fleet[i];
                if (Away(o)) continue;
                o.garage = 0;
                if (o.slot > 0 && SpotOpen(o.slot - 1) && taken.Add(o.slot - 1)) fleetSpot[i] = o.slot - 1; else o.slot = 0;
            }
            for (int i = 0; i < Save.fleet.Count; i++)
            {
                var o = Save.fleet[i];
                if (Away(o) || fleetSpot.ContainsKey(i)) continue;
                if (bay < FleetShown) { fleetSlot[i] = bay++; continue; }
                for (int s = 0; s < Workplace.WareLayout.Count; s++)
                    if (SpotOpen(s) && taken.Add(s)) { fleetSpot[i] = s; o.slot = s + 1; break; }
            }
        }

        /// The cars on the warehouse floor, matched to the save. Ones that haven't changed stay as they are.
        void RefreshWarehouse()
        {
            warePending.Clear();
            if (!warehouseUp) return;
            var keep = new List<WareCar>();
            foreach (var kv in fleetSpot)
            {
                var o = Save.fleet[kv.Key]; string key = CarKey(o);
                var have = wareCars.Find(w => w.car != null && w.key == key && w.spot == kv.Value && !keep.Contains(w));
                if (have != null) { have.own = o; keep.Add(have); fleetCars[kv.Key] = have.car; WireWareCar(have.car, kv.Key, kv.Value); }
                else warePending.Enqueue(kv.Key);
            }
            foreach (var w in wareCars) if (!keep.Contains(w) && w.car != null) Destroy(w.car.gameObject);
            wareCars.Clear(); wareCars.AddRange(keep);
            for (int s = 0; s < warehouse.WareSpots.Count; s++) { bool full = fleetSpot.ContainsValue(s); var spot = warehouse.WareSpots[s]; spot.Mark.SetActive(!full && SpotOpen(s)); warehouse.WareStands(s, full); }
        }

        void StandCar(int i, int spotAt)
        {
            var o = Save.fleet[i]; var s = warehouse.WareSpots[spotAt];
            var car = Car.Spawn(warehouse.transform, Car.Lineup[Mathf.Clamp(o.model, 0, Car.Lineup.Length - 1)], warehouse.O + s.At, s.Yaw);
            car.Running = false; car.Player = false; car.Stop();
            var mine = PackCurrent(); Unpack(o); ApplyMods(car); Unpack(mine);
            car.enabled = false; Car.All.Remove(car);        // on show: it only moves when something moves it
            car.transform.SetPositionAndRotation(warehouse.O + s.At, Quaternion.Euler(s.Pitch, s.Yaw, 0));
            if (!car.Spec.Bike) { float over = car.WheelsOver(); if (Mathf.Abs(over) < 0.15f) car.transform.position -= car.transform.up * over; }      // tires on the floor, not in it
            if (s.Holder != null)
            {
                if (s.Level == 0) car.transform.rotation = s.Holder.rotation * Quaternion.Euler(0, s.Yaw, 0);
                car.transform.SetParent(s.Holder, true);
            }
            fleetCars[i] = car;
            wareCars.Add(new WareCar { own = o, car = car, key = CarKey(o), spot = spotAt });
            WireWareCar(car, i, spotAt);
        }

        void WireWareCar(Car car, int i, int spotAt)
        {
            var s = warehouse.WareSpots[spotAt];
            var t = car.GetComponent<Thing>(); if (t == null) t = car.gameObject.AddComponent<Thing>();
            t.Id = "fleetcar"; t.Title = CarName(Save.fleet[i].model); t.Stand = s.Thing.Stand; t.Face = s.Thing.Face;
            t.Acts.Clear();
            t.Add(new Act { Name = "Drive this one", Minutes = 0.5f, Anim = "idle", Blocked = _ => liftBusy ? "The elevator is moving" : testing ? "Finish the test drive first" : null, OnDone = l => l.StartCoroutine(l.DriveWareCar(i)) });
            t.Add(new Act { Name = "Admire it", Minutes = 20, Anim = "idle", Main = Need.Fun, Gain = 26, Line = "Look at that." });
            t.Add(new Act { Name = "Move it to another spot", Minutes = 0, OnDone = l => l.OpenWareMove(i) });
            t.Add(new Act { Name = "Swap in another car", Minutes = 0, Blocked = _ => Save.fleet.Count < 2 ? "No other car to swap in" : null, OnDone = l => l.OpenWarePicker(spotAt) });
        }

        /// Which car goes here? Photos of your own cars.
        void OpenWarePicker(int spot)
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < Save.fleet.Count; i++)
            {
                var o = Save.fleet[i]; bool away = o.garage > 0; bool here = fleetSpot.TryGetValue(i, out int at) && at == spot;
                items.Add(new RadialDial.Item
                {
                    Label = CarName(o.model), Enabled = !away && !here, Current = here, ModelKey = CarKey(o), Model = r => CarForPhoto(r, o),
                    Sub = away ? ParkedAt(o.garage, o.bay) : here ? "It's here now" : fleetSpot.TryGetValue(i, out int w) ? "On " + Workplace.WareLayout[w].Name.ToLower() : "In the vault",
                    Pick = () => MoveCar(o, spot),
                });
            }
            Hud.OpenDial(Workplace.WareLayout[spot].Name, items, new RadialDial.Options { Icon = Workplace.WareLayout[spot].Icon });
        }

        /// Where should this one go?
        void OpenWareMove(int i)
        {
            if (i >= Save.fleet.Count) return;
            var o = Save.fleet[i]; var items = new List<RadialDial.Item>();
            for (int s = 0; s < Workplace.WareLayout.Count; s++)
            {
                if (!SpotOpen(s)) continue;
                int k = s; var l = Workplace.WareLayout[s]; int who = -1;
                foreach (var kv in fleetSpot) if (kv.Value == s) who = kv.Key;
                items.Add(new RadialDial.Item { Label = l.Name, Icon = l.Icon, Sub = who == i ? "It's here now" : who >= 0 ? "Trade places with the " + CarName(Save.fleet[who].model) : "Empty", Enabled = who != i, Current = who == i, Tint = who >= 0 ? Hud.Gold : Hud.Mint, Pick = () => MoveCar(o, k) });
            }
            Hud.OpenDial("Move the " + CarName(o.model), items, new RadialDial.Options { Icon = "automobile" });
        }

        void MoveCar(OwnedCar o, int spot)
        {
            var there = Save.fleet.Find(x => x != o && x.slot == spot + 1 && x.garage == 0);
            if (there != null) there.slot = o.slot;      // they trade places
            o.slot = spot + 1;
            RefreshFleet();
            Sfx("car_door", 0.5f);
            Save.Write();
        }

        void OpenHexLights()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < Workplace.HexColors.Length; i++)
            {
                int k = i; var (name, hex) = Workplace.HexColors[i];
                items.Add(new RadialDial.Item { Label = name, Swatch = Shapes.Hex(hex), Current = i == Save.hexLight, Pick = () => { Save.hexLight = k; if (warehouse != null) warehouse.HexColor(k); Sfx("ui_click_003", 0.4f); } });
            }
            Hud.OpenDial("Hexagon lights", items, new RadialDial.Options { Icon = "light-bulb" });
        }

        // ---------- Driving one out ----------

        /// The car leaves its spot, rolls down the aisle to the warehouse's own elevator, and up you go.
        IEnumerator DriveWareCar(int i)
        {
            if (liftBusy || i >= Save.fleet.Count || !fleetSpot.TryGetValue(i, out int at) || fleetCars[i] == null || !CanDriveOut()) yield break;
            liftBusy = true;
            var s = warehouse.WareSpots[at]; var ride = fleetCars[i]; var car = ride.transform; var own = Save.fleet[i];
            You.ResetAll(); You.gameObject.SetActive(false);
            Mochi.Ride(car);
            Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null;
            var cam = Rig.Cam.transform; Sfx("car_door", 0.7f);
            ride.SetLights(true);
            // The platform turns it to face the way out; an upper deck slides forward over the aisle and sets it down.
            if (s.Level == 1)
            {
                Vector3 deck0 = s.Holder.position, over = deck0 + new Vector3(0, 0, -5.4f), down = over + new Vector3(0, -2.08f, 0);
                yield return Glide(2.0f, k => { s.Holder.position = Vector3.Lerp(deck0, over, k); WatchCar(cam, car, 1.2f, 7.5f, 24); });
                yield return Glide(2.0f, k => { s.Holder.position = Vector3.Lerp(over, down, k); WatchCar(cam, car, 1.2f, 7.5f, 24); });
                car.SetParent(warehouse.transform, true);
            }
            else if (s.Holder != null)
            {
                var from = s.Holder.rotation; float left = Mathf.DeltaAngle(car.eulerAngles.y, s.Yaw); var to = Quaternion.Euler(0, from.eulerAngles.y + left, 0);
                turningOut = true;
                yield return Glide(Mathf.Clamp(Mathf.Abs(left) / 80f, 0.4f, 2.2f), k => { s.Holder.rotation = Quaternion.Slerp(from, to, k); WatchCar(cam, car, 1.2f, 7.5f, 24); });
                turningOut = false;
                car.SetParent(warehouse.transform, true);
            }
            else yield return Glide(0.7f, k => WatchCar(cam, car, 1.2f, 7.5f, 24));

            var path = new List<Vector3> { car.position, car.position + Flat(car.forward).normalized * 2.4f };
            foreach (var w in s.Way) if (Flat(warehouse.O + w - path[0]).magnitude > 3.2f) path.Add(warehouse.O + w);
            path.Add(warehouse.WareLiftSpot + new Vector3(0, 0, 1.2f)); path.Add(warehouse.WareLiftSpot);
            yield return FollowPath(car, path, 6.5f, () => WatchCar(cam, car, 1.1f, 7.0f, 20));

            // It's yours to drive now; the one you had takes its spot.
            if (s.Level == 1) s.Holder.position = warehouse.O + s.At + new Vector3(0, -0.08f, 0);      // the empty deck is back up, behind the camera
            own.slot = 0;
            SwapTo(i, true, Vault.VaultSpot, 0);
            if (i < Save.fleet.Count && Save.fleet[i].garage == 0) { Save.fleet[i].slot = at + 1; RefreshFleet(); }
            rideBay = true;
            MyCar.transform.SetPositionAndRotation(BaseAt, Quaternion.Euler(0, BaseYaw, 0)); MyCar.Stop();
            liftBusy = false;
            yield return LiftUp(true);
        }
        bool turningOut;

        IEnumerator Glide(float seconds, Action<float> step)
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / seconds) { step(Mathf.SmoothStep(0, 1, t)); yield return null; }
            step(1);
        }

        /// The camera eases round behind the car and keeps up with it.
        void WatchCar(Transform cam, Transform car, float up, float back, float pitch)
        {
            var rot = Quaternion.Euler(pitch, car.eulerAngles.y, 0); var want = car.position + Vector3.up * up - rot * Vector3.forward * back;
            float k = 1 - Mathf.Exp(-Time.unscaledDeltaTime * 3.2f);
            var p = Vector3.Lerp(cam.position, want, k); var look = Quaternion.LookRotation(car.position + Vector3.up * 0.8f - p);
            cam.SetPositionAndRotation(p, Quaternion.Slerp(cam.rotation, look, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 5f)));
        }

        /// Along a smooth line through these points, nose first, easing off the mark and up to the end.
        IEnumerator FollowPath(Transform car, List<Vector3> p, float speed, Action each)
        {
            var line = new List<Vector3>();
            for (int i = 0; i < p.Count - 1; i++)
            {
                Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Count - 1, i + 2)];
                int n = Mathf.Max(2, Mathf.CeilToInt((c - b).magnitude / 0.25f));
                for (int j = 0; j < n; j++) { float t = j / (float)n, t2 = t * t, t3 = t2 * t; line.Add(0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (3 * b - a - 3 * c + d) * t3)); }
            }
            line.Add(p[p.Count - 1]);
            float len = 0; for (int i = 1; i < line.Count; i++) len += Flat(line[i] - line[i - 1]).magnitude;
            float at = 0, run = 0; int k = 0; Quaternion tilt = car.rotation; float grade = Mathf.Tan(Mathf.DeltaAngle(0, car.eulerAngles.x) * Mathf.Deg2Rad), secs = Mathf.Max(1.2f, len / speed);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / secs)
            {
                run = len * Mathf.SmoothStep(0, 1, t);
                while (k < line.Count - 2 && at + Flat(line[k + 1] - line[k]).magnitude < run) { at += Flat(line[k + 1] - line[k]).magnitude; k++; }
                float seg = Mathf.Max(0.001f, Flat(line[k + 1] - line[k]).magnitude); var pos = Vector3.Lerp(line[k], line[k + 1], (run - at) / seg);
                pos.y = Mathf.Lerp(p[0].y, p[p.Count - 1].y, Mathf.Clamp01(run / 5.5f)); float nose = 0;
                if (grade > 0.02f)      // off a show ramp: each axle follows the slope down to the floor
                {
                    const float Axle = 1.35f; float end0 = p[p.Count - 1].y; float Under(float r) => Mathf.Max(end0, p[0].y - grade * r); float front = Under(run + Axle), rear = Under(run - Axle);
                    pos.y = (front + rear) / 2; nose = Mathf.Atan2(rear - front, 2 * Axle) * Mathf.Rad2Deg;
                }
                var dir = Flat(line[Mathf.Min(line.Count - 1, k + 4)] - line[Mathf.Max(0, k - 2)]);
                var face = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir) * Quaternion.Euler(nose, 0, 0) : car.rotation;
                tilt = Quaternion.RotateTowards(tilt, face, 140 * Time.unscaledDeltaTime);
                car.SetPositionAndRotation(pos, tilt);
                each?.Invoke();
                yield return null;
            }
            var end = Flat(p[p.Count - 1] - p[p.Count - 2]);
            car.SetPositionAndRotation(p[p.Count - 1], end.sqrMagnitude > 0.001f ? Quaternion.LookRotation(end) : car.rotation);
        }
    }
}
