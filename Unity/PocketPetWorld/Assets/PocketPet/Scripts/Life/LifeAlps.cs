using UnityEngine;

namespace PocketPet
{
    /// The Alps: the cable car (it works like the tower's lifts in LifeParis.cs, on a slope) and the two gates at the top.
    /// Walk through one and you're skiing (LifePinecrestSki.cs). Without skis of your own you get a pair for the day.
    public partial class Life
    {
        TowerLift alpsLift; bool alpsArmed;

        void AlpsTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "chamonix" || !land.Built || land.Root == null) { if (alpsLift != null) { Rooftops.Decks.Remove(alpsLift.Floor); alpsLift = null; } return; }
            if (alpsLift == null || alpsLift.Cab == null)
            {
                if (alpsLift != null) Rooftops.Decks.Remove(alpsLift.Floor); var go = new GameObject("Cable car"); go.transform.SetParent(land.Root, false); Chamonix.Cabin(go.transform);
                alpsLift = new TowerLift { Which = 2, Cab = go.transform, Low = 0, High = Chamonix.TopY, At = Chamonix.CabinAt, Gate = Chamonix.CabinDoor, HighOn = Chamonix.Platform, Pace = 11 }; alpsLift.Floor = Rooftops.Add(new Rect(-99999, -99999, 1, 1), -9000, 1); Place(alpsLift);
            }
            float dt = Time.deltaTime; if (ski != null) { if (ski.index >= AlpsRun) SkiTick(dt); return; }
            if (InCar || palmBusy) return; LiftTick(alpsLift, dt);
            // The skiers' gates.
            var me = You.transform.position; if (Rooftops.On != Chamonix.Platform || alpsLift.Glide >= 0) { alpsArmed = false; return; } float near = 99; int at = 0; for (int i = 0; i < 2; i++) { float d = Flat(me - Chamonix.Gates[i]).magnitude; if (d < near) { near = d; at = i; } }
            if (near > 2.6f) { alpsArmed = true; return; } if (!alpsArmed || near > 1.1f || !You.Moving || Speed == 0) return; alpsArmed = false; AlpsSki(at);
        }

        const int AlpsRun = 10;
        void AlpsSki(int which)
        {
            if (!HasGear(Save)) { if (!CanBuy(Save, GearPrice)) { Toast(ShortBy(Save, GearPrice), true); return; } Spend(GearPrice, "Ski rental"); Save.skiGearDay = Save.day; Toast("Skis, boots and a helmet for the day, $" + GearPrice + "."); }
            Rooftops.On = null; Rooftops.Aloft = false; StartCoroutine(SkiDown(AlpsRun + which));
        }
    }
}
