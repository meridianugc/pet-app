using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot check for the hit contract search zone: the red circle in the wide view, the
    /// arrow when you're looking the other way, and the circle through the scope.
    public partial class Life
    {
        IEnumerator HitZoneShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            if (InCar) ExitCar();
            You.ResetAll();
            SetSpeed(1);
            Save.day = 9; Save.minute = 14 * 60; Save.money = 30000; Save.wanted = 0; Save.heat = 10; Save.hp = 100;
            Save.dealOn = true;
            Save.guns = new List<int> { 0, Arms.Hawkeye }; Save.gun = 0;
            Save.ammo = new[] { 48, 0, 0, 80 };
            Save.scope = 2;
            for (int pass = 0; pass < 2 && pass < perches.Count; pass++)
            {
                var p = perches[pass == 0 ? Mathf.Min(1, perches.Count - 1) : perches.Count - 1];
                EnterNest(p);
                zoomIx = 0;
                yield return new WaitForSecondsRealtime(2f);
                contractCool = 0;
                TakeContract();
                if (contract == null) { LeaveNest(false); continue; }
                AimAt(zoneAt);
                aimPitch = Mathf.Max(aimPitch, p.Pitch * 0.7f);
                yield return snap("36" + (pass * 3) + "-zone-wide", 1.5f);
                aimYaw += 150;
                yield return snap("36" + (pass * 3 + 1) + "-zone-arrow", 1.5f);
                scoped = true; zoomIx = 1;
                AimAt(zoneAt);
                yield return snap("36" + (pass * 3 + 2) + "-zone-scope", 1.5f);
                scoped = false;
                LeaveNest(false);
            }
        }
    }
}
