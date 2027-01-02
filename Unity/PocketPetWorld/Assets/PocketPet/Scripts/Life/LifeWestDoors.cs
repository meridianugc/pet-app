using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The front doors of the homes out west: the beach houses, the Palisades, the canyon, the village and Los Angeles. Somebody lives
    /// behind every one of them, and you get in the way you do anywhere else (LifeBurglar.cs): watch the place, then the lock or your boot.
    public partial class Town
    {
        /// How far the front door is from the middle of the house, as the models were built (Tools/blender/malibu/houses.py).
        static readonly Dictionary<string, float> WestDoorX = new Dictionary<string, float>
        {
            { "bluff", -1.35f }, { "seaglass", -1.1f }, { "sunset", -0.65f }, { "overlook", -0.05f }, { "casa", -0.9f }, { "barn", 0 }, { "mid", 0.4f }, { "cottage", -0.45f }, { "pacific", -0.8f },
        };

        /// Every one of those doors: where it is and the way out of it, both in the world.
        public static IEnumerable<(int id, Vector3 at, Vector3 away)> WestDoors()
        {
            for (int i = 0; i < West.Homes.Count; i++)
            {
                var h = West.Homes[i]; if (West.InMountains(h.At.x, h.At.z) || WestEstate.ForSale(h.At) != null || WestEstate.CourtAt(h.At) != null) continue; if (Bungalow(h)) { var low = Quaternion.Euler(0, h.Turn, 0); yield return (1000 + i, West.W(h.At + low * V(h.N % 2 == 0 ? -2.4f : 2.4f, 0, -1.7f)), Quaternion.Euler(0, West.Yaw, 0) * low * Vector3.forward); continue; } if (Mansion(h)) { var big = Quaternion.Euler(0, h.Turn, 0); yield return (1000 + i, West.W(h.At + big * MansionDoor(h)), Quaternion.Euler(0, West.Yaw, 0) * big * Vector3.forward); continue; } if (Hillside(h)) { var hill = Quaternion.Euler(0, h.Turn, 0); yield return (1000 + i, West.W(h.At + hill * HillDoor(h.N)), Quaternion.Euler(0, West.Yaw, 0) * hill * Vector3.forward); continue; } var lot = HillLot(h.N); if (!WestDoorX.TryGetValue(lot.Model, out float x)) continue; var turn = Quaternion.Euler(0, h.Turn, 0);
                yield return (1000 + i, West.W(h.At + turn * V(lot.Flip ? -x : x, 0, 0)), Quaternion.Euler(0, West.Yaw, 0) * turn * Vector3.forward);
            }
            for (int i = 0; i < WestHomes; i++)
            {
                float hx = HomeX(i), hz = HomeZ(i) - 17; if (Mathf.Abs(hx + 300) < 12 || WestEstate.ForSale(new Vector3(hx, 0, hz)) != null || WestEstate.CourtAt(new Vector3(hx, 0, hz)) != null) continue; var lot = ShoreLot(i); if (!WestDoorX.TryGetValue(lot.Model, out float x)) continue; hx += lot.Flip ? -x : x;
                yield return (9000 + i, West.W(new Vector3(hx, West.Ground(hx, hz + 1), hz)), Quaternion.Euler(0, West.Yaw, 0) * Vector3.forward);
            }
        }
    }

    public partial class Life
    {
        List<Local> westLocals;

        /// Whose doors are round here: the neighbors at home, or whoever lives out west.
        List<Local> DoorFolk()
        {
            if (Abroad.Here == null || Abroad.Here.Id != "west") return Locals.All; if (westLocals != null) return westLocals; westLocals = new List<Local>();
            foreach (var (id, at, away) in Town.WestDoors()) westLocals.Add(Locals.Stranger(id, new WalkNet.Place { K = WalkNet.Kind.Home, Name = "Home", Trade = "house", Door = at, Into = -away, Step = at + away * 1.3f, Ok = true }, () => Save.minute));
            return westLocals;
        }

        /// For the tests: up to one of each kind of house's front door, in and out again.
        System.Collections.IEnumerator WestDoorCheck(System.Func<string, float, System.Collections.IEnumerator> snap, System.Action<string> note)
        {
            if (InCar) { MyCar.Stop(); ExitCar(); } Save.minute = 13 * 60; var folk = DoorFolk(); note($"INFO  {folk.Count} front doors out west"); int bad = 0, pic = 0; string where = "";
            for (int n = 0; n < folk.Count; n += n < 9 || n >= folk.Count - 6 ? 1 : 23)
            {
                var l = folk[n]; var away = Flat(-l.Home.Into).normalized; var at = l.Home.Door + away * 1.1f; WestRush(at, 120); Rig.Bounds = Town.CamBounds; You.ResetAll(); You.Place(at, Quaternion.LookRotation(-away).eulerAngles.y); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(You.transform.eulerAngles.y); Rig.Snap(); doorLooked = -9; for (int i = 0; i < 20; i++) yield return null;
                bool shut = Abroad.Here.Hit(new Vector2(at.x, at.z), at.y); if (doorLocal != l || shut) { bad++; var s = West.S(at.x, at.z); where += $" {l.Id} at {s.x:0},{s.y:0}{(shut ? " (blocked)" : "")}"; }
                if (n < 9 || n >= folk.Count - 6) yield return snap($"1799-door-{pic++:00}", 1);
            }
            note($"{(bad == 0 ? "PASS" : "FAIL")}  you can walk up to every front door tried: {bad} not{where}");
            var one = folk[0]; var from = one.Home.Door - Flat(one.Home.Into).normalized * 1.1f; You.Place(from, 0); WestRush(from, 120); EnterHouse(one, false); for (int i = 0; i < 40; i++) yield return null; bool inside = InHouse; yield return snap("1799-inside", 1); LeaveHouse(); for (int i = 0; i < 40; i++) yield return null;
            note($"{(inside && !InHouse && (MePos - from).magnitude < 4 ? "PASS" : "FAIL")}  in and out of a house: inside {inside}, {(MePos - from).magnitude:0.0} m from the door afterwards"); Save.wanted = 0;
        }

        Local FolkAt(int index) => Locals.All.Find(x => x.Index == index) ?? westLocals?.Find(x => x.Index == index);
    }
}
