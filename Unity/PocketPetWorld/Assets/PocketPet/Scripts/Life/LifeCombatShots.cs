using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour for Maple Outfitters, the range, a Viper shootout and the police.
    public partial class Life
    {
        IEnumerator CombatShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.day = 9; Save.minute = 13 * 60; Save.money = 20000;
            Save.dealOn = false;
            You.Place(OutfittersStand + new Vector3(1.2f, 0, 1.4f), 200);
            Cam(OutfittersDoor + new Vector3(0, 1.8f, 0.5f), 180, 12, 11);
            yield return snap("115-outfitters-locked", 3f);

            // Inside the store.
            Save.dealOn = true; Save.dealSales = 30; Save.dirty = 3000;
            OutfittersTick();
            EnterShop();
            yield return snap("116-outfitters", 3f);
            Cam(Outfitters.O + new Vector3(6.4f, 1.6f, 10.4f), 0, 10, 7.2f);
            yield return snap("117-gun-wall", 2.5f);
            Save.permit = true;
            Save.guns = new List<int> { 0 }; Save.gun = 0;
            OpenOutfitters(0);
            yield return snap("118-shop-guns", 1.4f);
            Save.armorKind = 1; Save.armor = 28;
            OpenOutfitters(1);
            yield return snap("119-shop-armor", 1.2f);
            Hud.CloseModal();

            // The range.
            Save.guns = new List<int> { 0, 2, 4 }; Save.gun = 2;
            Save.ammo = new[] { 96, 300, 24, 160 };
            Save.medkits = 2; Save.armorKind = 2; Save.armor = 100; Save.hp = 100;
            StartRange();
            firing = true;
            yield return snap("120-range", 5f);
            firing = false;
            rangeLeft = 0.05f;
            yield return snap("121-range-results", 1.4f);
            Hud.CloseModal();
            LeaveShop();

            // A turf shootout with the Vipers at night.
            Save.minute = 21 * 60 + 30;
            for (int b = 0; b < Save.turf.Length; b++) Save.turf[b] = 1;
            Save.turfHit = 1; Save.turfHitDay = Save.day;
            CrewTick(true);
            var at = BlockAt(1);
            You.Place(at + new Vector3(0, 0, -3f), 0);
            ViperShootout();
            Rig.FollowTarget = You.transform; Rig.Yaw = 20; Rig.Pitch = 38; Rig.Distance = 13;
            firing = true;
            yield return snap("122-shootout", 3f);
            var down = foes.Find(f => f.Active);
            if (down != null)
            {
                KnockDown(down);
                firing = false;
                Cam(down.Pos + Vector3.up * 0.6f, 30, 30, 6.5f);
                yield return snap("123-knockdown", 2.2f);
            }

            // The police show up.
            ClearFoes();
            fightBlock = -1;
            Save.wanted = 3;
            for (int i = 0; i < 3; i++)
            {
                var spot = You.transform.position + Quaternion.Euler(0, 150 + i * 30, 0) * Vector3.forward * (9 + i * 2);
                SpawnFoe(1, Town.Walkable(spot) ? spot : You.transform.position + new Vector3(i * 2, 0, 8), 0, 80, false);
            }
            gunOut = true;
            Rig.FollowTarget = You.transform; Rig.Yaw = 340; Rig.Pitch = 40; Rig.Distance = 15;
            yield return snap("124-wanted", 2.5f);

            // A cruiser chase on Main Street.
            ClearFoes();
            EnterCar();
            MyCar.transform.SetPositionAndRotation(new Vector3(-10, 0, -62 + Town.Lane), Quaternion.Euler(0, 270, 0));
            MyCar.Stop();
            Rig.Snap();
            SpawnCruiser(new Vector3(8, 0, -62 + Town.Lane), 270);
            SpawnCruiser(new Vector3(14, 0, -62 - Town.Lane), 270);
            yield return snap("125-cruisers", 1.6f);
            ClearCruisers();
            ExitCar();
            Arrested();
            yield return snap("126-arrested", 0.9f);
            yield return OutOfTheStation();
            Save.hp = 0.5f;
            KnockedOut();
            yield return snap("127-clinic", 1.4f);
            Hud.CloseModal();
            Save.minute = 22 * 60;
            NightTick(0);
            OpenVicArms();
            yield return snap("128-vic-guns", 1.4f);
            Hud.CloseModal();

            // A crew job: hit the Viper stash.
            Save.runners = 2; Save.guns = new List<int> { 4 }; Save.gun = 4; Save.ammo[3] = 200;
            jobDay = -1;
            OfferJob(true);
            jobKind = 1;
            var jobAt = RideSpots[jobSpot].at;
            You.Place(jobAt + new Vector3(0, 0, -9), 0);
            JobTick(0.1f);
            Rig.FollowTarget = You.transform; Rig.Yaw = 0; Rig.Pitch = 40; Rig.Distance = 14;
            firing = true;
            yield return snap("129-crew-job", 3f);
            firing = false;

            AfterFight();
            Save.turfHit = -1;
            if (rival != null) { Destroy(rival.gameObject); rival = null; rivalThing = null; }
            Save.dealOn = false; Save.turf = new int[6]; Save.guns.Clear(); Save.gun = -1; Save.armorKind = 0; Save.armor = 0; Save.hp = 100; Save.billsDue = 0;
            CrewTick(false);
        }
    }
}
