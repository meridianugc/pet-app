using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot check for the graphic shooting: blood spray, ragdoll falls, pools, and your screen.
    public partial class Life
    {
        IEnumerator GoreShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.day = 9; Save.minute = 16 * 60; Save.money = 20000;
            Save.dealOn = true; Save.dealSales = 30;
            Save.guns = new List<int> { 0, 3, 4 }; Save.gun = 4; Save.ammo = new[] { 96, 300, 24, 200 };
            Save.armorKind = 0; Save.armor = 0; Save.hp = 100;
            var at = BlockAt(1);
            You.Place(at + new Vector3(0, 0, -3f), 0);
            gunOut = true;
            var me = You.transform.position;
            var list = new List<Foe>();
            for (int i = 0; i < 3; i++)
            {
                var spot = me + Quaternion.Euler(0, -30 + i * 30, 0) * Vector3.forward * (6 + i);
                list.Add(SpawnFoe(i == 2 ? 1 : 0, Town.Walkable(spot) ? spot : me + new Vector3(i * 2 - 2, 0, 6), 0, 60, false));
            }
            foreach (var f in list) f.NextShot = Time.time + 60;
            yield return new WaitForSecondsRealtime(1f);

            // 1: the hit itself, spray mid-air.
            var a = list[0];
            var gun = Arms.Guns[4];
            var from = me + Vector3.up * 1.3f;
            var hitAt = a.Pos + Vector3.up * 1.35f;
            Shot(from, hitAt, gun, true);
            HitFoe(a, 20, hitAt);
            Cam(a.Pos + Vector3.up * 1.1f, 80, 8, 4.5f);
            yield return snap("500-blood-hit", 0.08f);

            // 2: the kill shot and the ragdoll fall.
            Shot(from, hitAt, gun, true);
            HitFoe(a, 200, hitAt);
            yield return snap("501-ragdoll-fall", 0.25f);
            yield return snap("502-down", 1.5f);

            // 3: a shotgun blast on the second one, a cop with the rifle.
            var b = list[1];
            var bAt = b.Pos + Vector3.up * 1.2f;
            Shot(from, bAt, Arms.Guns[3], true);
            HitFoe(b, 300, bAt);
            var c = list[2];
            var cAt = c.Pos + Vector3.up * 1.6f;
            Shot(from, cAt, gun, true);
            HitFoe(c, 300, cAt);
            Cam(b.Pos + Vector3.up * 0.4f, 30, 34, 7);
            yield return snap("503-shotgun", 0.5f);

            // 4: pools have spread.
            Cam((a.Pos + b.Pos + c.Pos) / 3 + Vector3.up * 0.3f, 200, 42, 10);
            yield return snap("504-pools", 9f);
            Cam(c.Pos + Vector3.up * 0.3f, 120, 30, 3.5f);
            yield return snap("505-closeup", 0.5f);

            // 5: you get hit: screen blood.
            Rig.FollowTarget = You.transform; Rig.Mode = CameraRig.View.Overview; Rig.Yaw = 20; Rig.Pitch = 34; Rig.Distance = 9;
            lastShotFrom = me + new Vector3(4, 1.3f, 6);
            Hurt(18, You.transform.position + Vector3.up * 1.2f);
            Hurt(18, You.transform.position + Vector3.up * 1.1f);
            yield return snap("506-you-hit", 0.2f);

            // 6: crew member down and back up.
            gunOut = false;
            ClearFoes();
            Save.hp = 100;
            yield return new WaitForSecondsRealtime(0.5f);
            Save.dealOn = false; Save.guns.Clear(); Save.gun = -1;
        }
    }
}
