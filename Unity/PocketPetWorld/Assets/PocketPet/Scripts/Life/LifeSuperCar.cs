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
            Brand = "Solis", Name = "Phantom", Kit = "race", Price = 0,
            TopSpeed = 44, Accel = 16f, Grip = 1.25f, BrakePower = 1.4f, Loud = 1.3f, Paint = "#14161C",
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
            superCar.Bumped += v => { Sfx("ui_error_004", 0.5f); Buzz(); };
            Repaint(superCar.gameObject, SuperSpec.Kit, Shapes.Hex(SuperSpec.Paint));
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
            superLoose = false;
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
            if (liftBusy || superOut || InCar) yield break;
            liftBusy = true;
            // Your own car might be sitting in the garage up top: roll it out to the driveway.
            if (CarInGarage)
            {
                var (at, yaw) = CarHomeSpot(0);
                MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
                MyCar.Stop();
                SaveCar(); PlaceCarThing();
            }
            yield return Curtain(1, 0.4f);
            if (ShopIn == Vault) ExitVault(Home.GaragePanelStand);
            You.gameObject.SetActive(false);
            superOld = MyCar; MyCar = superCar; superOut = true;
            var car = superCar.transform;
            car.SetPositionAndRotation(new Vector3(Home.GarageSpot.x, -ShaftDepth, Home.GarageSpot.z), Quaternion.Euler(0, 180, 0));
            if (Home.GarageLift != null) Home.GarageLift.position = new Vector3(Home.GarageLift.position.x, -ShaftDepth, Home.GarageLift.position.z);
            GarageCam();
            yield return Curtain(0, 0.4f);
            yield return Move(Home.GarageLift, car, -ShaftDepth, 0, 3.0f);
            liftBusy = false;
            You.gameObject.SetActive(true);
            EnterCar();
            if (Save.First("phantom")) Toast("The Solis Phantom is yours to drive any time. When you're done, step out and walk away: it goes back to the vault by itself.");
        }

        /// Left out in the world: hop back in.
        void SuperBackIn()
        {
            if (superOut || InCar) return;
            superLoose = false;
            superOld = MyCar; MyCar = superCar; superOut = true;
            EnterCar();
        }

        /// Called from ExitCar while you're in the Phantom: your own car is yours again,
        /// and the Phantom waits where you left it.
        void AfterExitSuper()
        {
            MyCar = superOld; superOld = null; superOut = false;
            superLoose = true;
            superThing.Stand = superCar.DriverDoor;
            superThing.Face = superCar.transform.eulerAngles.y + 90;
            PlaceCarThing();
        }

        /// In the home garage: down the elevator to Bay 2, and you step out in the vault.
        IEnumerator SuperDown()
        {
            if (liftBusy || !superOut) yield break;
            liftBusy = true;
            superCar.Stop();
            var car = superCar.transform;
            car.SetPositionAndRotation(new Vector3(Home.GarageSpot.x, 0, Home.GarageSpot.z), Quaternion.Euler(0, 180, 0));
            Dash.SetAction("Going down...", null); Rig.Walker = null;
            GarageCam();
            yield return Move(Home.GarageLift, car, 0, -ShaftDepth, 3.2f);
            yield return Curtain(1, 0.4f);
            car.position = new Vector3(car.position.x, 0, car.position.z);
            liftBusy = false;
            ExitCar();   // hands MyCar back to your own car (AfterExitSuper)
            if (Home.GarageLift != null) Home.GarageLift.position = new Vector3(Home.GarageLift.position.x, 0, Home.GarageLift.position.z);
            SuperHome();
            EnterVault(false);
            You.Place(superThing.Stand, 90);
            yield return Curtain(0, 0.4f);
            Toast("The Phantom is back on Bay 2.");
        }

        /// Walk away from it (or head inside somewhere) and it drives itself home.
        void SuperTick()
        {
            if (superCar == null || !superLoose || InCar || liftBusy) return;
            bool away = ShopIn != null && ShopIn != Vault || AtWork
                || (ShopIn == null && (You.transform.position - superCar.transform.position).magnitude > 30);
            if (!away) return;
            SuperHome();
            Toast("The Phantom headed back to the vault.");
        }
    }
}
