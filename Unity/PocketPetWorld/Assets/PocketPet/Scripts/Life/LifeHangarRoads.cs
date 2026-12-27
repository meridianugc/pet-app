using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The other two ways into Hangar Zero, once you've been there: a steel shutter in the truck tunnel that rises when your car
    /// slows down beside it, and the tank by the airfield fence with a stone lift in it.
    public partial class Life
    {
        /// The car you brought down, standing on the hangar's floor.
        Car truckCar; float shutterOpen, tankOpen, shutterTold; Thing tank;
        const float TruckMid = -5.35f;      // the middle of the lift's floor, from its door

        void HangarWaysTick()
        {
            JetHoldTick(); if (truckCar != null && !garageRide && (under == null || under.UnderLevel != 7)) LeaveCarBelow();
            TankTick(); if (garageRide || PocketPet.Town.TruckShutter == null) return;
            var at = PocketPet.Town.ShutterAt; bool mine = InCar && MyCar != null && BeenTo(7) && CargoTunnel.In(MyCar.transform.position); float far = mine ? (MyCar.transform.position - at).magnitude : 99;
            string no = !mine || far > 26 ? "" : Save.wanted > 0 ? "The shutter stays down with the police behind you." : !MyCar.Spec.Bike && MyCar.Length > 5.3f ? "Too long for the lift's turntable. Come back in something shorter." : MyCar.Spec.Bike || superOut || boating || renting || boosting || truckCar != null ? "Your own car only, says the sign." : null;
            if (!string.IsNullOrEmpty(no) && far < 14 && Time.time > shutterTold) { shutterTold = Time.time + 20; Hud.Say(no, Hud.Gold, 3.5f); }
            float want = no == null ? 1 : 0; if (shutterOpen != want) { if (shutterOpen == 0 || shutterOpen == 1) AirSounds.Under("shutter", 0.7f); shutterOpen = Mathf.MoveTowards(shutterOpen, want, Time.deltaTime / 1.7f); Workplace.ShutterOpen(PocketPet.Town.TruckShutter, shutterOpen); }
            if (no != null || shutterOpen < 0.95f || !CargoTunnel.Find(MyCar.transform.position.x, MyCar.transform.position.z, out float s, out float lat)) return;
            if (Mathf.Abs(s - PocketPet.Town.ShutterS) < 8 && lat > 1.4f && MyCar.transform.forward.x < -0.3f && Mathf.Abs(MyCar.Speed) < 14) StartCoroutine(TruckDown());
        }

        /// A camera up in the back corner of the lift, watching the car.
        void TruckFrame(Vector3 foot, float yaw, Vector3 car) { var q = Quaternion.Euler(0, yaw, 0); var at = foot + q * new Vector3(2.35f, 3.5f, -9.7f); var to = car + Vector3.up * 0.7f; var c = Rig.Cam.transform; c.SetPositionAndRotation(at, Quaternion.LookRotation(to - at)); Rig.Cam.fieldOfView = 72; Rig.Cam.nearClipPlane = 0.1f; Rig.Focus = car; }

        /// The wheel out of your hands, without getting out.
        void HandOver(Car car)
        {
            InCar = false; WindowIn(); ducked = false; car.Player = false; car.Throttle = car.Brake = car.Steer = 0; car.Reverse = reverseGear = false; car.Stop(); car.Running = true; car.SetLights(true); Rig.Walker = null; Rig.FollowTarget = null; Rig.Mode = CameraRig.View.Scope; Hud.SetDriving(false); Dash.Show(false); Dash.SetAction(null, null); You.gameObject.SetActive(false);
        }

        IEnumerator Roll(Car car, List<Vector3> way, float speed, bool back, System.Action each)
        {
            float all = 0; for (int i = 1; i < way.Count; i++) all += (way[i] - way[i - 1]).magnitude; float d = 0, v = Mathf.Min(Mathf.Abs(car.Speed), speed); int at = 0; float gone = 0; var t = car.transform;
            while (d < all - 0.02f) { float dt = Mathf.Min(Time.deltaTime, 0.1f); v = Mathf.MoveTowards(v, Mathf.Min(speed, Mathf.Sqrt(2 * 2.4f * Mathf.Max(0, all - d)) + 0.2f), dt * 4); d += v * dt; while (at < way.Count - 2 && gone + (way[at + 1] - way[at]).magnitude < d) { gone += (way[at + 1] - way[at]).magnitude; at++; } var seg = way[at + 1] - way[at]; float len = seg.magnitude; t.position = way[at] + seg * Mathf.Clamp01((d - gone) / Mathf.Max(len, 0.001f)); var dir = back ? -seg : seg; dir.y = 0; if (dir.sqrMagnitude > 0.0001f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(dir), 1 - Mathf.Exp(-dt * 7)); You.transform.position = t.position; each?.Invoke(); yield return null; }
            t.position = way[way.Count - 1]; car.Stop();
        }

        IEnumerator TruckDown()
        {
            if (garageRide || MyCar == null) yield break;
            garageRide = true; Hud.CloseModal(); SaveCar(); Hall.FootY = ParkingGarage.FootY = 0; var car = MyCar; StartCoroutine(BuildWay("undertruck")); float speed = car.Speed; HandOver(car); var foot = PocketPet.Town.ShutterAt; var t = car.transform; float yaw = 90;
            Vector3 In(Vector3 f, float y, float x, float up, float z) => f + Quaternion.Euler(0, y, 0) * new Vector3(x, up, z);
            var way = new List<Vector3> { t.position }; var end = In(foot, 90, 0, 0, TruckMid); var p = t.position; Bend(way, p, p + t.forward * 3.5f, In(foot, 90, 0, 0, 3.5f), end); yield return Roll(car, way, Mathf.Clamp(speed, 4, 7), false, () => TruckFrame(foot, 90, t.position)); t.rotation = Quaternion.Euler(0, 270, 0);
            AirSounds.Under("shutter", 0.7f); yield return Over(1.7f, u => { Workplace.ShutterOpen(PocketPet.Town.TruckShutter, 1 - u); TruckFrame(foot, yaw, t.position); }); shutterOpen = 0; while (underWay == null || underWay.Unfinished) { TruckFrame(foot, yaw, t.position); yield return null; }
            // The same room, with walls that move. The floor turns the car round on the way.
            var mid = underWay.O + new Vector3(8, 0, 12.2f); NowIn(underWay); MochiAway = true; Underground = true; PlanUnder(7); yaw = 0; float v = 0, gone = 0, spin = 0; bool stop = false; t.SetPositionAndRotation(In(mid, 0, 0, 0, TruckMid), Quaternion.Euler(0, 180, 0)); TruckFrame(mid, 0, t.position); Hud.Say("Snow plows only.", Hud.Gold, 2.5f);
            while (!stop || v > 0.02f)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); gone += Time.deltaTime; stop = gone > UnderRideLeast + 0.5f && UnderReady; v = Mathf.MoveTowards(v, stop ? 0 : 3, dt * (stop ? 3 : 1.6f)); underWay.SlideShaft(v * dt); AirSounds.Ride("jetlift", v / 3.4f);
                spin = Mathf.Clamp01((gone - 1) / 4); t.SetPositionAndRotation(In(mid, 0, 0, 0, TruckMid), Quaternion.Euler(0, 180 + 180 * Mathf.SmoothStep(0, 1, spin), 0)); You.transform.position = t.position; TruckFrame(mid, 0, t.position); yield return null;
            }
            AirSounds.Ride("jetlift", 0); var w = under; foot = w.TruckMouth; NowIn(w); t.SetPositionAndRotation(In(foot, 0, 0, 0, TruckMid), Quaternion.identity); truckCar = car; car.SetLights(true);
            AirSounds.Under("shutter", 0.7f); yield return Over(1.6f, u => { w.TruckOpen(u); TruckFrame(foot, 0, t.position); }); var cam = Rig.Cam.transform; way = new List<Vector3> { t.position, foot + Vector3.forward * 10 };
            yield return Roll(car, way, 5, false, () => { w.LampTick(t.position, Time.deltaTime); var at = foot + new Vector3(-4.6f, 2.3f, 12); if (t.position.z < foot.z - 1.5f) TruckFrame(foot, 0, t.position); else { cam.SetPositionAndRotation(at, Quaternion.LookRotation(t.position + Vector3.up * 0.8f - at)); Rig.Cam.fieldOfView = 62; } });
            car.Running = false; car.SetLights(false); Save.carX = 548; Save.carZ = 1010; Save.carYaw = 0; HangarCar(w, car, true); You.gameObject.SetActive(true); UnderStand(w, t.position + new Vector3(-1.9f, 0, 0.4f), 270); garageRide = false; Arrived(7); StartCoroutine(Over(1.6f, u => { if (w != null) w.TruckOpen(1 - u); })); TakeDown(ref underWay); if (Save.First("truckdown")) Toast("Your car stays here with you. The steel shutter takes you both back up.");
        }

        /// It takes up floor like anything else.
        void HangarCar(Workplace w, Car car, bool on) { var m = car.transform.position; for (float z = -2.5f; z <= 2.6f; z += 1) for (float x = -0.5f; x <= 0.6f; x += 1) w.Grid.Block(HouseGrid.ToCell(m + new Vector3(x, 0, z)), on); }

        IEnumerator TruckUp()
        {
            var w = under; var car = truckCar; if (garageRide || car == null || w == null) yield break;
            BeginUnderRide(); StartCoroutine(BuildWay("undertruck")); var t = car.transform; yield return Walk(t.position + new Vector3(-1.9f, 0, 0.4f), 5); Sfx("car_door", 0.7f); HangarCar(w, car, false); HandOver(car); var foot = w.TruckMouth; var cam = Rig.Cam.transform; AirSounds.Under("shutter", 0.7f);
            void Watch() { w.LampTick(t.position, Time.deltaTime); if (t.position.z > foot.z + 1) { var at = foot + new Vector3(-4.6f, 2.3f, 12); cam.SetPositionAndRotation(at, Quaternion.LookRotation(t.position + Vector3.up * 0.8f - at)); Rig.Cam.fieldOfView = 62; } else TruckFrame(foot, 0, t.position); }
            yield return Over(1.6f, u => { w.TruckOpen(u); Watch(); }); var end = foot + new Vector3(0, 0, TruckMid); yield return Roll(car, new List<Vector3> { t.position, end }, 4, true, Watch); t.rotation = Quaternion.identity;
            AirSounds.Under("shutter", 0.7f); yield return Over(1.6f, u => { w.TruckOpen(1 - u); TruckFrame(foot, 0, t.position); }); while (underWay == null || underWay.Unfinished) yield return null;
            var mid = underWay.O + new Vector3(8, 0, 12.2f); NowIn(underWay); truckCar = null; Underground = false; TakeDown(ref under); float v = 0, gone = 0; bool stop = false; t.position = mid + new Vector3(0, 0, TruckMid);
            while (!stop || v > 0.02f) { float dt = Mathf.Min(Time.deltaTime, 0.1f); gone += Time.deltaTime; stop = gone > UnderRideLeast + 0.5f; v = Mathf.MoveTowards(v, stop ? 0 : 3, dt * (stop ? 3 : 1.6f)); underWay.SlideShaft(-v * dt); AirSounds.Ride("jetlift", v / 3.4f); You.transform.position = t.position; TruckFrame(mid, 0, t.position); yield return null; }
            AirSounds.Ride("jetlift", 0); foot = PocketPet.Town.ShutterAt; ShopIn = airIn = null; Hall.In = null; Hall.FootY = ParkingGarage.FootY = 0; You.Grid = null; MochiAway = false; Rig.Bounds = Town.CamBounds; t.SetPositionAndRotation(foot + Vector3.right * TruckMid, Quaternion.Euler(0, 90, 0)); You.transform.position = t.position; TakeDown(ref underWay);
            AirSounds.Under("shutter", 0.7f); yield return Over(1.7f, u => { Workplace.ShutterOpen(PocketPet.Town.TruckShutter, u); TruckFrame(foot, 90, t.position); }); shutterOpen = 1;
            // Out to the right, into the lane for the cargo yard, once nothing's coming.
            var lane = CargoTunnel.At(PocketPet.Town.ShutterS + 12, 2.6f); for (float wait = 0; wait < 8 && Car.All.Exists(c => c != null && c != car && c.gameObject.activeInHierarchy && (c.transform.position - lane).sqrMagnitude < 15 * 15); wait += Time.deltaTime) yield return null;
            var way = new List<Vector3> { t.position }; Bend(way, t.position, foot + Vector3.right * 1.2f, CargoTunnel.At(PocketPet.Town.ShutterS + 2, 2.6f), lane); yield return Roll(car, way, 5, false, () => TruckFrame(foot, 90, t.position)); t.rotation = Quaternion.LookRotation(CargoTunnel.Dir(PocketPet.Town.ShutterS + 12));
            shutterTold = Time.time + 10; You.gameObject.SetActive(true); garageRide = false; EnterCar(); SaveCar(); LeftUnder();
        }

        /// You went up some other way: the crew brings the car out at the cargo yard.
        void LeaveCarBelow()
        {
            if (truckCar == null) return; var car = truckCar; truckCar = null; car.Stop(); car.Running = false; car.SetLights(false); car.transform.SetPositionAndRotation(new Vector3(548, 0, 1010), Quaternion.identity); if (car == MyCar) { SaveCar(); PlaceCarThing(); }
            StartCoroutine(After(4, () => { if (!InPlane || !jetRide) Toast("Your car's been brought up to the Sky Cargo yard."); }));
        }

        // ---------- The tank by the fence ----------

        void SetUpTank()
        {
            var g = new GameObject("Under the tank"); g.transform.SetParent(Town.transform, false); g.transform.position = PocketPet.Town.TankAt + new Vector3(0, 0, -1.9f); tank = g.AddComponent<Thing>(); tank.Id = "tank0"; tank.Title = "Tank 0"; tank.Stand = PocketPet.Town.TankAt + new Vector3(0, 0, -3.4f); tank.Face = 0;
            var b = g.AddComponent<BoxCollider>(); b.center = new Vector3(0, 1.4f, 0); b.size = new Vector3(1.6f, 2.8f, 0.6f); tank.Add(new Act { Name = "Step inside the tank", Door = true, Dial = true, Minutes = 0, Blocked = s => s.wanted > 0 ? "Lose the police first" : BeenTo(7) ? null : "It says EMPTY. It hums like it isn't.", OnDone = l => l.StartCoroutine(l.TankDown()) });
        }

        void OpenTank(float t) { tankOpen = t; PocketPet.Town.TankDoor.localPosition = PocketPet.Town.TankDoorHome + Vector3.down * 2.62f * Mathf.SmoothStep(0, 1, t); }

        void TankTick()
        {
            if (PocketPet.Town.TankDoor == null) return; if (tank == null) SetUpTank(); if (garageRide || !BeenTo(7)) return;
            bool want = !Inside && !InCar && (Flat(You.transform.position) - Flat(tank.Stand)).sqrMagnitude < 36; if (!want && tankOpen <= 0 || want && tankOpen >= 1) return;
            if (want && tankOpen <= 0) AirSounds.Under("stone", 0.5f); OpenTank(Mathf.MoveTowards(tankOpen, want ? 1 : 0, Time.deltaTime * 0.8f));
        }

        IEnumerator TankDown()
        {
            if (garageRide || InCar || PocketPet.Town.TankInner == null) yield break;
            BeginUnderRide(); var at = PocketPet.Town.TankAt; var inner = PocketPet.Town.TankInner; float was = tankOpen; if (was < 1) AirSounds.Under("stone", 0.5f); yield return Over(Mathf.Max(0.05f, (1 - was) * 0.9f), t => OpenTank(Mathf.Lerp(was, 1, t))); yield return Over(0.9f, t => SinkDoor(inner, at, t));
            StartCoroutine(BuildWay("underplate")); yield return Walk(at, 6); AirSounds.Under("stone", 0.5f); yield return Over(1.3f, t => { SinkDoor(inner, at, 1 - t); OpenTank(1 - t); UnderTurn(180); }); while (underWay == null || underWay.Unfinished) yield return null;
            Hop(underWay, underWay.Entry, 0, 0); Underground = true; PlanUnder(7); yield return Drum(1, () => UnderReady); var spot = under.PlateSpot; Hop(under, spot, 0, 0); AirSounds.Under("stone", 0.6f); yield return Over(1.4f, t => SinkDoor(under.PlateSlab, spot, t)); Arrived(7); yield return Walk(under.St["plate"].Stand + Vector3.back * 0.6f, 6);
            AirSounds.Under("stone", 0.4f); yield return Over(1.2f, t => SinkDoor(under.PlateSlab, spot, 1 - t)); garageRide = false; TakeDown(ref underWay);
        }

        IEnumerator TankUp()
        {
            if (garageRide || tank == null) yield break;
            BeginUnderRide(); var from = under; var spot = from.PlateSpot; StartCoroutine(BuildWay("underplate")); AirSounds.Under("stone", 0.6f); yield return Over(1.2f, t => SinkDoor(from.PlateSlab, spot, t)); yield return Walk(spot, 6);
            AirSounds.Under("stone", 0.5f); yield return Over(1.3f, t => { SinkDoor(from.PlateSlab, spot, 1 - t); UnderTurn(180); }); while (underWay == null || underWay.Unfinished) yield return null;
            Hop(underWay, underWay.Entry, 0, 0); LeaveCarBelow(); Underground = false; TakeDown(ref under); yield return Drum(-1, () => true); var at = PocketPet.Town.TankAt; var inner = PocketPet.Town.TankInner;
            ShopIn = airIn = null; Hall.In = null; Hall.FootY = ParkingGarage.FootY = 0; You.Grid = null; MochiAway = false; OpenTank(1); You.Place(at, You.transform.eulerAngles.y); Rig.Bounds = Town.CamBounds; Rig.Focus = at; Rig.FollowTarget = You.transform; Rig.Snap();
            AirSounds.Under("stone", 0.6f); yield return Over(1.3f, t => SinkDoor(inner, at, t)); yield return Walk(tank.Stand + Vector3.back * 0.8f, 7); yield return Over(1.2f, t => SinkDoor(inner, at, 1 - t)); garageRide = false; doorArmed.Remove(tank); LeftUnder();
        }
    }
}
