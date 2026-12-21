using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot check for moving and shooting on tower roofs: the gun, Jump and Prone buttons,
    /// going prone anywhere (roof, mid-floor, the street), and a hop.
    public partial class Life
    {
        IEnumerator ProneShots(Func<string, float, IEnumerator> snap)
        {
            void Floor(int kind, int f, Vector3 local)
            {
                if (!InTower || towerIn != kind) { if (InTower) LeaveTower(); EnterTower(kind, f); }
                else BuildFloor(kind, f);
                You.ResetAll();
                You.Grid = Tower.Grid;
                You.Place(Tower.O + local, 200);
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

            // 350 The roof HUD: Fire, Jump and Prone are all there.
            Floor(2, 25, new Vector3(12, 0, 9));
            yield return snap("350-roof-hud", 2.5f);
            Debug.Log("[shots] roof hud fire " + combatUi.gameObject.activeSelf + " jump " + jumpImg.gameObject.activeSelf + " prone " + proneImg.gameObject.activeSelf);

            // 351 Prone from the middle of the roof: you end up at the parapet, scope view.
            GoProne();
            yield return snap("351-roof-prone", 2.5f);
            LeaveNest(false);
            yield return snap("352-roof-after", 1.5f);

            // 353 Prone from the middle of floor 14, near the east glass.
            Floor(3, 14, new Vector3(22, 0, 9));
            GoProne();
            yield return snap("353-floor-prone", 2.5f);
            LeaveNest(false);
            LeaveTower();

            // 354-355 On the street: a hop, then prone on the pavement.
            var h = Town.HighRises[0];
            if (h != null)
            {
                You.ResetAll();
                You.Place(h.Stand, 180);
                Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; Rig.FollowTarget = You.transform; Rig.Focus = h.Stand; Rig.Yaw = 0; Rig.Pitch = 22; Rig.Distance = 9;
                yield return new WaitForSecondsRealtime(1.5f);
                Jump();
                yield return snap("354-jump", 0.28f);
                yield return new WaitForSecondsRealtime(1f);
                Rig.Yaw = 180;
                GoProne();
                yield return snap("355-street-prone", 2.5f);
                LeaveNest(false);
            }
        }
    }
}
