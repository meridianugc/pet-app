using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour for the walk-in skyscrapers: the towers from the street, the lobby,
    /// each kind of floor, the back rooms, the fire stairs and a window scope.
    public partial class Life
    {
        IEnumerator HighriseShots(Func<string, float, IEnumerator> snap)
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
            Save.day = 9; Save.minute = 14 * 60; Save.money = 30000; Save.dirty = 20000; Save.wanted = 0; Save.heat = 10;
            Save.dealOn = true;
            Save.guns = new List<int> { 0, Arms.Hawkeye }; Save.gun = 0;
            Save.ammo = new[] { 48, 0, 0, 80 };
            Save.scope = 2; Save.scopesOwned |= 4 | 2;

            // 320-321 The three new towers from the street.
            for (int k = 2; k <= 4; k++)
            {
                var h = Town.HighRises[k];
                if (h == null) { Debug.Log("[shots] no tower " + k); continue; }
                if (k == 2) { You.Place(h.Stand, 0); Cam(new Vector3(h.Foot.center.x, 30, h.Foot.yMin), 200, 12, 120); yield return snap("320-towers-skyline", 3f); }
                if (k == 3) { You.Place(h.Stand, 0); Cam(h.Stand + Vector3.up * 3, 180, 18, 30); yield return snap("321-kestrel-entrance", 2.5f); }
            }

            // 322-327 Aurora Financial Center inside.
            Floor(2, 1);
            You.Place(Tower.O + new Vector3(14, 0, 3.2f), 0);
            yield return snap("322-aurora-lobby", 2.5f);
            Floor(2, 2);
            yield return snap("323-open-office", 2f);
            Floor(2, 3);
            yield return snap("324-call-center", 2f);
            Floor(2, 4);
            yield return snap("325-private-offices", 2f);
            Floor(2, 5);
            yield return snap("326-fit-out", 2f);
            // The back rooms up close: closet, restrooms, break room.
            Floor(2, 2);
            Cam(Tower.O + new Vector3(5.5f, 0.8f, 14.8f), 0, 58, 11);
            yield return snap("327-back-rooms", 2f);
            Cam(Tower.O + new Vector3(23.5f, 0.8f, 14.8f), 0, 58, 11);
            yield return snap("328-copy-meeting", 2f);

            // 329-331 The fire stairs.
            var stairs = TT("stairs");
            if (stairs != null)
            {
                You.Place(stairs.Stand, 0);
                Cam(stairs.Stand + Vector3.up, 180, 30, 7);
                yield return snap("329-stair-door", 2f);
                OpenStairPicker();
                yield return snap("330-stair-picker", 1.2f);
                Hud.CloseModal();
                StartCoroutine(ClimbTo(4));
                yield return snap("331-climbing", 2.2f);
                for (float w = 0; w < 20 && climbing; w += 0.25f) yield return new WaitForSecondsRealtime(0.25f);
            }
            else Debug.Log("[shots] no stairs thing");

            // 332-334 Scope out of a 12th-floor window, then the roof.
            Floor(2, 12);
            var win = TT("window_f1");
            if (win != null)
            {
                You.Place(win.Stand, win.Face);
                Cam(win.Stand + Vector3.up, 0, 34, 8);
                yield return snap("332-window-spot", 2f);
                WindowNest(2, 12, "window_f1", win);
                wind = Vector3.zero;
                yield return new WaitForSecondsRealtime(2f);
                yield return snap("333-window-wide", 1.5f);
                var w = StillTarget(40, 200);
                scoped = true; zoomIx = 1;
                if (w != null) AimAt(w.Pos + Vector3.up * 1.2f); else Debug.Log("[shots] no window target, lanes " + lanes.Count);
                holding = true;
                yield return snap("334-window-scope", 1.5f);
                holding = false;
                contractCool = 0;
                scoped = false; zoomIx = 0;
                TakeContract();
                yield return snap("335-window-contract", 1.5f);
                LeaveNest(false);
                yield return snap("336-back-inside", 1.5f);
            }
            else Debug.Log("[shots] no window");
            Floor(2, 25);
            yield return snap("337-roof", 2f);
            var edge = TT("window_e1");
            if (edge != null)
            {
                WindowNest(2, 25, "window_e1", edge);
                yield return new WaitForSecondsRealtime(2f);
                yield return snap("338-roof-edge-wide", 1.5f);
                LeaveNest(false);
            }

            // 339-341 The other two towers.
            Floor(3, 1);
            You.Place(Tower.O + new Vector3(14, 0, 3.2f), 0);
            yield return snap("339-kestrel-lobby", 2f);
            Floor(3, 7);
            yield return snap("340-kestrel-floor", 2f);
            Floor(4, 9);
            yield return snap("341-northgate-floor", 2f);
            Floor(0, 1);
            yield return snap("342-halden-lobby-stairs", 2f);
            LeaveTower();
        }
    }
}
