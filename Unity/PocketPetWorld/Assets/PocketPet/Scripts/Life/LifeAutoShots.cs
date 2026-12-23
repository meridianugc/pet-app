using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "auto2" (shots 1230-1249): Ironside Auto &amp; Body from the street and inside,
    /// a repair job, the boost dial, the mark parked across town, popping the lock and driving it
    /// to the yard, the chop room and its parts dial, then the Starlite as a motel, an inn and a
    /// hotel (outside and in), and the Hustles page.
    public partial class Life
    {
        IEnumerator AutoShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            var log = new StringBuilder();
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.wanted = 0; Save.heat = 0; Save.money = Mathf.Max(Save.money, 3000000);
            Save.day = 21; Save.minute = 13 * 60;
            Rig.Bounds = Town.CamBounds;

            var site = Town.Site("autobody");
            log.AppendLine("autobody door " + site?.Door + " stand " + site?.Stand + " face " + site?.Face + " chop drop " + Town.ChopDrop);
            if (site != null && site.Door != Vector3.zero)
            {
                You.Place(site.Stand, site.Face);
                Cam(site.Door + new Vector3(0, 4, 0), site.Face + 180, 16, 34);
                yield return snap("1230-ironside-street", 2.6f);
                Cam(Town.ChopDrop + new Vector3(0, 2, 0), site.Face + 140, 30, 26);
                yield return snap("1231-ironside-yard", 1.6f);
                BuyBiz("autobody"); Hud.CloseModal();
                EnterBiz("autobody");
                var room = bizRooms["autobody"];
                log.AppendLine("autobody stations: " + string.Join(", ", room.St.Keys));
                yield return snap("1232-ironside-inside", 2.6f);
                Rig.Mode = CameraRig.View.Overview; Rig.Focus = room.Center; Rig.Yaw = 0; Rig.Pitch = 55; Rig.Distance = 21; Rig.Snap();
                yield return snap("1233-ironside-above", 1.6f);
                Rig.EnterRoom(40);
                if (room.St.TryGetValue("lift", out var lift)) You.Place(lift.Stand, lift.Face);
                RepairDial();
                yield return snap("1234-repair-dial", 4.0f);
                Hud.Dial?.Close();
                int before = Save.repairEarned;
                yield return DoRepair(RepairJobs[2], 520);
                log.AppendLine("repair earned " + (Save.repairEarned - before));

                // The back room and Dez's list.
                EnterChop();
                log.AppendLine("chop stations: " + string.Join(", ", chopRoom.St.Keys));
                yield return snap("1235-chop-room-empty", 2.4f);
                BoostDial();
                yield return snap("1236-boost-dial", 4.5f);
                Hud.Dial?.Close();
                var orders = BoostOrders();
                StartBoost(orders[0]);
                LeaveBiz();
                var mark = boostCar.transform.position;
                log.AppendLine("mark " + Car.Lineup[orders[0].Model].Full + " at " + mark + " dist to yard " + (mark - Town.ChopDrop).magnitude.ToString("0"));
                You.Place(boostThing.Stand, boostThing.Face);
                Cam(mark + Vector3.up * 1.4f, 210, 18, 10);
                yield return snap("1237-the-mark", 2.4f);
                yield return PopLock();
                log.AppendLine("after lock: boosting " + boosting + " in car " + InCar + " heat " + Save.heat.ToString("0"));
                yield return snap("1238-driving-the-mark", 1.6f);
                // Drop it in the yard.
                MyCar.transform.position = Town.ChopDrop + Vector3.up * 0.1f; MyCar.Stop();
                yield return null;
                ExitCar();
                log.AppendLine("dropped: chopCar " + Save.chopCar + " pay " + Save.chopPay + " boosts " + Save.boosts + " my car back " + (MyCar != null && MyCar != boostCar));
                EnterChop();
                yield return snap("1239-chop-car-on-floor", 2.6f);
                ChopDial();
                yield return snap("1240-strip-dial", 4.5f);
                Hud.Dial?.Close();
                int dirty = Save.dirty;
                yield return StripPart(0, 400); yield return StripPart(4, 500);
                Rig.Mode = CameraRig.View.Overview; Rig.Focus = chopRoom.ChopSpot + Vector3.up; Rig.Yaw = 200; Rig.Pitch = 24; Rig.Distance = 8; Rig.Snap();
                yield return snap("1241-chop-stripped", 2.0f);
                for (int k = 1; k < ChopParts.Length; k++) if ((Save.chopParts & ChopParts[k].bit) == 0) yield return StripPart(k, 300);
                log.AppendLine("strip dirty +" + (Save.dirty - dirty) + " chopCar now " + Save.chopCar);
                LeaveBiz();
            }
            else log.AppendLine("autobody: NO DOOR");

            // The Starlite, three ways.
            var st = Town.Site("starlite");
            BuyBiz("starlite"); Hud.CloseModal();
            for (int t = 0; t < 3; t++)
            {
                if (t > 0) UpgradeStarlite(t);
                You.Place(st.Stand, st.Face);
                Cam(new Vector3(258, 3, -170), 200, 14, 30);
                yield return snap("124" + (2 + t * 2) + "-starlite-front-" + t, 2.2f);
                EnterBiz("starlite");
                log.AppendLine("starlite tier " + t + " stations: " + string.Join(", ", bizRooms["starlite"].St.Keys));
                yield return snap("124" + (3 + t * 2) + "-starlite-inside-" + t, 2.4f);
                LeaveBiz();
            }

            hustlePage = AutoPage; OpenHustles();
            yield return snap("1248-hustles-cars", 1.6f);
            Hud.CloseModal();
            File.WriteAllText(Path.Combine(folder, "auto2-report.txt"), log.ToString());
        }
    }
}
