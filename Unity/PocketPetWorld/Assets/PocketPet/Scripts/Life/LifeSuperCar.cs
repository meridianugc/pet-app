using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The vault supercar: a Solis Phantom that lives on Bay 2 in the underground vault.
    /// Tap it and Drive: it rides the elevator up and you take it out. When you step out
    /// and walk off (or go inside anywhere, or come back to the game later) it goes back to
    /// its bay on its own. Drive it into the home garage and take the elevator down to park
    /// it yourself. Your everyday car stays where it is the whole time.
    public partial class Life
    {
        public static readonly Car.Model SuperSpec = new Car.Model
        {
            Brand = "Solis", Name = "Phantom", Kit = "bl-phantom", Price = 0,
            TopSpeed = 44, Accel = 16f, Grip = 1.25f, BrakePower = 1.4f, Loud = 1.3f, Paint = "#14161C",
            Hp = 1160, Torque = 940, Weight = 3130, TopMph = 249, Sixty = 2.5f, Drive = "rwd", CdA = 0.72f,
        };

        Car superCar, superOld;
        Thing superThing;
        bool superOut;      // you're driving it (it's MyCar right now)
        bool superLoose;    // parked out in the world, waiting to go home
        Vector3 SuperBay => Vault.O + new Vector3(10.8f, 0, 6.8f);

        void SetUpSuperCar()
        {
            superCar = Car.Spawn(transform, SuperSpec, SuperBay, 0);
            superCar.Fuel = 100;
            superCar.SetUpSound();
            superCar.Running = false;
            superCar.Bumped += v => Crash(superCar, v);
            Repaint(superCar.gameObject, SuperSpec.Kit, Shapes.Hex(SuperSpec.Paint));
            PhantomDress();
            superThing = superCar.gameObject.AddComponent<Thing>();
            superThing.Id = "supercar"; superThing.Title = SuperSpec.Full;
            superThing.Add(new Act
            {
                Name = "Drive the Phantom", Minutes = 0.5f, Anim = "idle",
                Blocked = s => liftBusy ? "The elevator is moving" : testing ? "Finish the test drive first" : null,
                OnDone = l => { if (l.superLoose) l.SuperBackIn(); else l.StartCoroutine(l.SuperUp()); },
            });
            superThing.Add(new Act { Name = "Admire it", Minutes = 20, Anim = "idle", Main = Need.Fun, Gain = 30, Line = "Look at the lines on this thing." });
            superThing.Add(new Act { Name = "Detail it", Minutes = 45, Anim = "pickup", Main = Need.Fun, Gain = 18, Trains = Skill.Mechanic, Xp = 30, Done = "Not a speck on it." });
            // Walk around the bay, not through the car.
            for (int x = -1; x <= 1; x++)
                for (int z = -3; z <= 3; z++)
                {
                    var c = HouseGrid.ToCell(SuperBay + new Vector3(x, 0, z));
                    var w = HouseGrid.ToWorld(c);
                    if (Mathf.Abs(w.x - SuperBay.x) < 1.0f && Mathf.Abs(w.z - SuperBay.z) < 2.3f) Vault.Grid.Block(c);
                }
            SuperHome();
        }

        /// Back on Bay 2, parked and quiet.
        void SuperHome()
        {
            superLoose = superCalled = false;
            superCar.Player = false; superCar.Running = false; superCar.Stop();
            superCar.SetLights(false);
            superCar.transform.SetPositionAndRotation(SuperBay, Quaternion.identity);
            superCar.Fuel = 100;
            superThing.Stand = SuperBay + new Vector3(-1.6f, 0, -0.4f);
            superThing.Face = 90;
        }

        /// From the vault: up the elevator and out you go.
        IEnumerator SuperUp()
        {
            if (liftBusy || superOut || InCar || !CanDriveOut()) yield break;
            liftBusy = true;
            // Your own car might be sitting in the garage up top: roll it out to the driveway.
            if (CarInGarage)
            {
                var (at, yaw) = CarHomeSpot(0);
                MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
                MyCar.Stop();
                SaveCar(); PlaceCarThing();
            }
            // Your own car might be sitting on the vault elevator: it goes up to the garage first.
            if (Save.carBelow && MyCar != null)
            {
                var (at, yaw) = CarHomeSpot(0);
                MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
                MyCar.Stop();
                Save.carBelow = false;
                SaveCar(); PlaceCarThing();
            }
            superOld = MyCar; MyCar = superCar; superOut = true; PhantomLookIn();
            superThing.Stand = SuperBay + new Vector3(-1.6f, 0, -0.4f);
            // The Phantom rolls off Bay 2 onto the elevator plate, then up we go.
            var car = superCar.transform;
            Vector3 from = car.position, to = Vault.VaultSpot;
            You.ResetAll();
            You.gameObject.SetActive(false);
            superCar.Running = true; superCar.SetLights(true);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 2.2f)
            {
                car.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            yield return RideUp(superCar);
            liftBusy = false;
            You.gameObject.SetActive(true);
            EnterCar();
            if (Save.First("phantom")) Toast("The Solis Phantom is yours to drive any time. When you're done, step out and walk away: it goes back to the vault by itself.");
        }

        /// Left out in the world: hop back in.
        void SuperBackIn()
        {
            if (superOut || InCar) return;
            CutArrival(superCar);
            superLoose = superCalled = false;
            superOld = MyCar; MyCar = superCar; superOut = true; PhantomLookIn();
            EnterCar();
        }

        /// Called from ExitCar while you're in the Phantom: your own car is yours again,
        /// and the Phantom waits where you left it.
        void AfterExitSuper()
        {
            PhantomLookOut();
            MyCar = superOld; superOld = null; superOut = false;
            superLoose = true;
            superThing.Stand = superCar.DriverDoor;
            superThing.Face = superCar.transform.eulerAngles.y + 90;
            PlaceCarThing();
        }

        /// On the lawn hatch: down the elevator to Bay 2, and you step out in the vault.
        IEnumerator SuperDown()
        {
            if (liftBusy || !superOut) yield break;
            liftBusy = true;
            superCar.Stop();
            var car = superCar.transform;
            yield return RideDown(superCar);
            liftBusy = false;
            ExitCar();   // hands MyCar back to your own car (AfterExitSuper)
            liftBusy = true;
            EnterVault(true);
            You.Place(Vault.VaultSpot + new Vector3(-1.9f, 0, -0.6f), 90);
            // It rolls itself back across to Bay 2.
            Vector3 from = car.position, to = SuperBay;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 2.2f)
            {
                car.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            superLoose = false;
            SuperHome();
            liftBusy = false;
            Toast("The Phantom is back on Bay 2.");
        }

        /// Walk away from it (or head inside somewhere) and it drives itself home.
        void SuperTick()
        {
            if (superCar == null || !superLoose || InCar || liftBusy) return;
            bool away = ShopIn != null && ShopIn != Vault || AtWork
                || (ShopIn == null && (You.transform.position - superCar.transform.position).magnitude > (superCalled ? 260 : 30));
            if (!away || Arriving(superCar)) return;
            SuperHome();
            Toast("The Phantom headed back to the vault.");
        }

        // ---------- The Phantom's own mods ----------
        // While you drive the Phantom, the Save.car* fields hold ITS paint, parts and kit (so every
        // shop menu works on it as is); your own car's are kept in Save.phantomStash until you step out.

        void PhantomLookIn()
        {
            if (Save.phantomSwapped) return;
            var mine = PackCurrent();
            if (superOld != null) mine.fuel = superOld.Fuel;
            Unpack(Save.phantom ?? new OwnedCar());
            Save.car = mine.model; Save.carFuel = mine.fuel;
            Save.phantomStash = mine;
            Save.phantomSwapped = true;
            if (superCar != null) superCar.Spec = MySpec();
        }

        void PhantomLookOut()
        {
            if (!Save.phantomSwapped) return;
            var p = PackCurrent();
            p.model = 0;
            Save.phantom = p;
            Unpack(Save.phantomStash ?? new OwnedCar());
            Save.phantomSwapped = false;
        }

        /// Puts the Phantom's saved mods on it (paint, kit, wheels, engine parts).
        void PhantomDress()
        {
            if (superCar == null || Save.phantom == null) return;
            if (Save.phantomSwapped) { if (superOut) return; PhantomLookOut(); }
            var mine = PackCurrent();
            bool was = superOut; superOut = true;
            Unpack(Save.phantom);
            ApplyMods(superCar);
            superCar.Spec = MySpec();
            superOut = was;
            Unpack(mine);
        }
    }
}
