using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot check for the tower fixes: window rings, walking on the roof, the police coming
    /// in after you, the stair climb camera, and a tower from the street.
    public partial class Life
    {
        IEnumerator HighriseShots2(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            void Floor(int kind, int f)
            {
                if (!InTower || towerIn != kind) { if (InTower) LeaveTower(); EnterTower(kind, f); }
                else BuildFloor(kind, f);
                You.ResetAll();
                You.Grid = Tower.Grid;
                You.Place(Tower.CabOutside, 180);
                TowerCamera(true);
            }
            Hud.CloseModal();
            if (InCar) ExitCar();
            You.ResetAll();
            SetSpeed(1);
            Save.day = 9; Save.minute = 14 * 60; Save.money = 30000; Save.wanted = 0; Save.heat = 10; Save.hp = 100;
            Save.dealOn = true;
            Save.guns = new List<int> { 0, Arms.Hawkeye }; Save.gun = 0;
            Save.ammo = new[] { 48, 0, 0, 80 };

            // 343 Northgate from the street, with you at the door.
            var h = Town.HighRises[4];
            if (h != null) { You.Place(h.Stand, 0); Rig.FollowTarget = You.transform; Rig.Bounds = Town.CamBounds; Cam(h.Stand, 0, 30, 34); Rig.FollowTarget = You.transform; yield return snap("343-northgate-street", 3f); }

            // 344 The window rings.
            Floor(3, 8);
            yield return snap("344-window-rings", 2f);

            // 345 Walking on the roof.
            Floor(2, 25);
            var start = You.transform.position;
            You.WalkTo(Tower.O + new Vector3(6, 0, 3));
            yield return new WaitForSecondsRealtime(5f);
            Debug.Log("[shots] roof walk from " + start + " to " + You.transform.position + " moving " + You.Moving);
            yield return snap("345-roof-walk", 1f);

            // 346-347 Police come in after you.
            Floor(2, 9);
            gunOut = true;
            Save.wanted = 3;
            raidNext = -1;
            yield return new WaitForSecondsRealtime(11f);
            Debug.Log("[shots] raid cops " + foes.FindAll(f => f.Team == 1 && f.Active).Count);
            yield return snap("346-raid", 1f);
            yield return snap("347-raid-later", 4f);
            Save.wanted = 0; ClearFoes(); gunOut = false;

            // 348 The stair climb.
            var stairs = TT("stairs");
            if (stairs != null)
            {
                You.Place(stairs.Stand, 0);
                StartCoroutine(ClimbTo(12));
                yield return snap("348-climbing", 2.5f);
                yield return snap("349-climbing-later", 3f);
                for (float w = 0; w < 25 && climbing; w += 0.25f) yield return new WaitForSecondsRealtime(0.25f);
            }
            LeaveTower();
        }
    }
}
