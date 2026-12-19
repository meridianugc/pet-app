using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour for the crew war: the tab, the plan, the pickup, the drive-by and the fight.
    public partial class Life
    {
        IEnumerator RaidShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.day = 12; Save.minute = 21 * 60 + 40; Save.money = 40000; Save.dirty = 6000;
            Save.dealOn = true; Save.dealSales = 40; Save.runners = 3;
            for (int b = 0; b < Save.turf.Length; b++) Save.turf[b] = b < 2 ? 1 : 0;
            Save.guns = new List<int> { 0, 2, 4 }; Save.gun = 4; Save.ammo = new[] { 96, 300, 24, 200 };
            Save.armorKind = 2; Save.armor = 100; Save.hp = 100;
            Save.carClaimed = true;
            Save.car = Mathf.Max(0, Array.FindIndex(Car.Lineup, m => m.Kit == "bl-suv"));
            RebuildCar();
            CrewTick(true);

            // The tab and the plan.
            hustlePage = 7;
            OpenHustles();
            yield return snap("400-crew-war-tab", 1.6f);
            Hud.CloseModal();
            OpenRaidPlan(0);
            yield return snap("401-raid-plan", 1.4f);
            Hud.CloseModal();

            // The crew waits at the corner.
            StartRaid(0, 1);
            var car = MyCar.transform;
            var node = Town.NearestNode(raidMeet);
            var road = node != null ? node.P : raidMeet + new Vector3(0, 0, -5);
            road.y = 0;
            float yaw = Mathf.Abs(raidMeet.z - road.z) > Mathf.Abs(raidMeet.x - road.x) ? 90 : 0;
            EnterCar();
            car.SetPositionAndRotation(road, Quaternion.Euler(0, yaw, 0));
            MyCar.Stop();
            Rig.Snap();
            Cam(raidMeet, yaw + 200, 30, 11);
            yield return snap("402-crew-waiting", 2.4f);
            Rig.Mode = CameraRig.View.Chase; Rig.Walker = car; Rig.Yaw = 0; Rig.LookPitch = 14; Rig.Snap();
            yield return snap("403-pickup-button", 1.6f);
            BoardCrew();
            Cam(car.position + Vector3.up, yaw + 230, 26, 10);
            yield return snap("404-boarding", 0.9f);
            yield return new WaitForSecondsRealtime(2.5f);

            // Rolling up on the Vipers.
            var dir = Quaternion.Euler(0, 90, 0) * Vector3.forward;
            var from = raidAt - dir * 16;
            if (!Town.OnRoad(from)) { dir = Vector3.forward; from = raidAt - dir * 16; }
            car.SetPositionAndRotation(from, Quaternion.LookRotation(dir));
            MyCar.Stop();
            Rig.Snap();
            SpawnRivals();
            Rig.Mode = CameraRig.View.Chase; Rig.Walker = car; Rig.Yaw = 25; Rig.LookPitch = 16; Rig.Snap();
            for (float t = 0; t < 2.4f; t += Time.deltaTime) { DriveBy(Time.deltaTime); yield return null; }
            yield return snap("405-drive-by", 0.1f);

            // Everyone out.
            car.position = raidAt - dir * 8;
            ExitCar();
            Rig.FollowTarget = You.transform; Rig.Yaw = 200; Rig.Pitch = 36; Rig.Distance = 15;
            gunOut = true; firing = true;
            yield return snap("406-crew-fight", 3.2f);
            firing = false;
            var mate = allies.Find(a => a.Active);
            if (mate != null) { Cam(mate.Pos + Vector3.up, 160, 18, 6); yield return snap("407-crew-closeup", 0.8f); }

            // Cleared: the stash.
            foreach (var f in foes.ToArray()) if (f.Raid && f.Active) KnockDown(f);
            RaidTick(0.02f);
            You.Place(raidAt + new Vector3(1.2f, 0, -1.6f), 0);
            Cam(raidAt + Vector3.up, 200, 30, 10);
            yield return snap("408-stash", 1.6f);
            GrabRivalStash();
            yield return snap("409-stash-taken", 1.6f);

            EndRaid(null);
            AfterFight();
            Save.dealOn = false; Save.runners = 0; Save.turf = new int[6]; Save.guns.Clear(); Save.gun = -1; Save.armorKind = 0; Save.armor = 0; Save.hp = 100;
            CrewTick(false);
        }
    }
}
