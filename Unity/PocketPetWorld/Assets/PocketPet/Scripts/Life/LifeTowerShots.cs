using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour for build 261: the Realty app, both towers inside and out, the elevator
    /// ride, every kind of floor, leasing, and the shops on Service Row.
    public partial class Life
    {
        IEnumerator TowerShots(Func<string, float, IEnumerator> snap)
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
            void Do(string thing, string act) { var t = TT(thing); var a = t?.Get(act); if (a != null) { You.ResetAll(); You.Enqueue(t, a); } }

            Hud.CloseModal();
            if (InCar) ExitCar();
            if (ShopIn != null) { if (InClub) LeaveClub(); else if (InLounge) LeaveLounge(); }
            You.ResetAll();
            Save.day = 8; Save.minute = 15 * 60;
            Save.money = 2400000; Save.dealOn = true; Save.dirty = 42000; Save.credit = 720;
            Save.dealStock = new[] { 40, 20, 10, 10, 6, 4, 0, 0, 0 };

            // 270-271 The Realty app.
            OpenRealtyApp(0);
            yield return snap("270-realty-towers", 1.5f);
            OpenRealtyApp(1);
            yield return snap("271-realty-shops", 1.0f);
            Hud.CloseModal();

            // 272-273 Summit Street from outside.
            You.Place(Town.HaldenStand + new Vector3(4, 0, -3), 0);
            Cam(Town.HaldenStand + new Vector3(0, 34, 20), 20, 12, 92);
            yield return snap("272-halden-outside", 3f);
            Cam(Town.RowCenter + new Vector3(0, 2, 4), 0, 22, 44);
            yield return snap("273-service-row", 2f);

            // Buy everything.
            BuyTower(0, true);
            BuyTower(1, false);
            foreach (var s in Shops) BuyShop(s.id);
            Hud.CloseModal();
            OpenRealtyApp(2);
            yield return snap("274-realty-portfolio", 1.2f);
            Hud.CloseModal();

            // 275 The lobby.
            EnterTower(0, 1);
            yield return snap("275-halden-lobby", 2.5f);

            // 276-277 The glass elevator: ride from the lobby to 18.
            You.Place(Tower.CallPanel.Stand, 0);
            StartCoroutine(RideTo(18));
            yield return snap("276-elevator-doors", 1.3f);
            yield return snap("277-elevator-ride", 3.6f);
            for (float w = 0; w < 20 && towerRide; w += 0.25f) yield return new WaitForSecondsRealtime(0.25f);
            yield return snap("278-security-ops", 1.5f);

            // 279-289 Every kind of floor.
            int tenant = R.leases.Count > 0 ? R.leases.Find(l => !l.front)?.floor ?? 3 : 3;
            Floor(0, tenant);
            yield return snap("279-tenant-office", 2.5f);
            int vacant = FirstVacant(R);
            if (vacant > 0) { R.staged |= 1 << vacant; Floor(0, vacant); yield return snap("280-staged-floor", 2f); }
            Floor(0, 8); yield return snap("281-food-court", 2.5f);
            Floor(0, 12); yield return snap("282-gym", 2f);
            Floor(0, 16); yield return snap("283-conference", 2f);
            R.mining = true;
            Floor(0, 21); yield return snap("284-server-room", 2f);
            Floor(0, 22);
            Do("terminal", "Trade stocks");
            yield return snap("285-trading-floor", 2.5f);
            Hud.CloseModal();
            R.tipDay = Save.day; R.tipCo = R.leases.Count > 0 ? Mathf.Max(0, R.leases[0].co) : 2; R.tipUp = true;
            OpenTrading();
            yield return snap("286-trading-terminal", 1.0f);
            Hud.CloseModal();
            R.callers = 5;
            Floor(0, 23);
            Do("phones", "Work the phones");
            yield return snap("287-boiler-room", 4f);
            Floor(0, 24);
            Do("execdesk", "Work on deals");
            yield return snap("288-executive", 4f);
            Floor(0, 25);
            yield return snap("289-helipad", 2.5f);

            // 290-292 Leasing.
            OpenProspects();
            yield return snap("290-prospects", 1.2f);
            var list = Prospects();
            if (list.Count > 0)
            {
                OpenDeal(list[0], -1);
                yield return snap("291-negotiate", 1.0f);
                deal.rent += 400;
                SendOffer();
                yield return snap("292-counter-offer", 1.0f);
            }
            Hud.CloseModal();

            // 293-299 The Vantage.
            LeaveTower();
            EnterTower(1, 1);
            yield return snap("293-vantage-lobby", 2.5f);
            var u = R.units.Find(x => x.floor == 9);
            foreach (var x in R.units) if (x.floor == 9) { x.kind = x.slot == 0 ? 2 : x.slot == 1 ? 5 : x.slot == 2 ? 1 : 0; if (x.kind == 1) x.fix = 1; }
            Floor(1, 9);
            yield return snap("294-unit-floor", 2.5f);
            Floor(1, 2); yield return snap("295-pool-spa", 2f);
            R.partyDay = Save.day; R.paidDay = Save.day;
            Save.minute = 22 * 60;
            Floor(1, 23); yield return snap("296-sky-lounge-night", 2.5f);
            Floor(1, 24); yield return snap("297-penthouse-night", 2f);
            Save.minute = 19 * 60;
            Floor(1, 25); yield return snap("298-roof-pool-dusk", 2.5f);
            You.Place(Tower.CallPanel.Stand, 0);
            StartCoroutine(RideTo(4));
            yield return snap("299-ride-down-dusk", 7.5f);
            for (float w = 0; w < 20 && towerRide; w += 0.25f) yield return new WaitForSecondsRealtime(0.25f);
            LeaveTower();
            Save.minute = 15 * 60;
            OpenPhone();
            yield return snap("300-phone-realty-icon", 1.0f);
            Hud.CloseModal();
        }
    }
}
