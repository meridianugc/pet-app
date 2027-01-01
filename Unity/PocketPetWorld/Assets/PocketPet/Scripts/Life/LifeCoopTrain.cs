using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The two of you on the same train. Both phones run the trains by the same clock and the same cities on the board, and
    /// whoever's aboard tells the other which car they're in and where in it, so nobody slides through a wall at 200 km/h.
    /// Sit across from each other in the dining car and one of you can order for both.
    public partial class Life
    {
        class MateRide { public string Land = "", To = ""; public int Train = -1, Car; public Vector3 At, Now; public float Yaw, Clock, Heard; public bool Seated; }
        MateRide mateRide; float railClock;

        void SendRail(float dt)
        {
            railClock += dt; if (railClock < 0.2f || euroLine == null || euroRoot == null) return; railClock = 0; string picks = ""; if (euroTrip == null) { int n = 0; foreach (var kv in euroPicks) if (n++ < 6) picks += kv.Key.stop + "," + kv.Key.k + "," + Clean(kv.Value) + ";"; }
            string to = !EuroAboard ? "" : euroTrip != null ? euroTrip.To : EuroHeading(euroLine, euroTrain);
            link.Send("Y|" + (euroTrip != null || Abroad.Here == null ? "" : Abroad.Here.Id) + "|" + euroTrain + "|" + euroCar + "|" + F(euroLocal.x) + "|" + F(euroLocal.y) + "|" + F(euroLocal.z) + "|" + F(EuroAboard ? Mathf.DeltaAngle(euroCars[euroTrain, euroCar].T.eulerAngles.y, You.Look.transform.eulerAngles.y) : 0) + "|" + F(euroTime) + "|" + Clean(to) + "|" + picks + "|" + (euroSeat >= 0 ? 1 : 0), false);
        }

        void RailHeard(string[] p)
        {
            var r = mateRide ??= new MateRide(); bool was = r.Train >= 0 && Time.unscaledTime - r.Heard < 2.5f; r.Land = p[1]; r.Train = Pi(p[2]); int car = Mathf.Clamp(Pi(p[3]), 0, EuroRail.Cars - 1); r.At = new Vector3(Pf(p[4]), Pf(p[5]), Pf(p[6])); if (!was || car != r.Car) r.Now = r.At; r.Car = car; r.Yaw = Pf(p[7]); r.Clock = Pf(p[8]); r.To = p[9]; r.Seated = p[11] == "1"; r.Heard = Time.unscaledTime; if (r.Train > 1) r.Train = -1;
            // One clock: whoever's on the platform sets theirs by the one who's aboard; both on the platform, by the host's.
            if (EuroAboard || euroTrip != null || euroLine == null || euroLine.Open || Abroad.Here == null || r.Land == "" || r.Land != Abroad.Here.Id || r.Train < 0 && link != null && link.IsHost) return;
            if (Mathf.Abs(r.Clock - euroTime) > 0.4f) { euroTime = r.Clock; euroBoardAt = 0; } foreach (var s in p[10].Split(';')) { var q = s.Split(','); if (q.Length == 3) euroPicks[(Pi(q[0]), Pi(q[1]))] = q[2]; }
        }

        /// Which of your trains they're in, seen from here: the one you're on if it goes the same way, or the one in front of you.
        int MateTrain()
        {
            var r = mateRide; if (r == null || mate == null || r.Train < 0 || Time.unscaledTime - r.Heard > 2.5f || euroRoot == null || euroLine == null) return -1;
            if (EuroAboard) return r.To != "" && r.To == (euroTrip != null ? euroTrip.To : EuroHeading(euroLine, euroTrain)) ? euroTrain : -1; return Abroad.Here != null && r.Land != "" && r.Land == Abroad.Here.Id ? r.Train : -1;
        }
        bool MateOnMyTrain => EuroAboard && MateTrain() == euroTrain;

        bool MateAcross { get { if (!MateOnMyTrain || euroSeat < 0 || !mateRide.Seated || mateRide.Car != euroCar) return false; var d = mateRide.At - euroLocal; d.y = 0; return d.sqrMagnitude < 2.1f * 2.1f; } }

        /// After the trains have moved: they stand or sit where they are inside their car, whatever that car just did.
        void MateRail(float dt)
        {
            int t = MateTrain(); if (t < 0 || !mateShown) return; var r = mateRide; var car = euroCars[t, r.Car]; if (car == null || car.T == null || !car.T.gameObject.activeSelf) return;
            r.Now = (r.Now - r.At).sqrMagnitude > 9 ? r.At : Vector3.Lerp(r.Now, r.At, 1 - Mathf.Exp(-dt * 10)); mateWant = car.T.TransformPoint(r.Now); mateYaw = car.T.eulerAngles.y + r.Yaw; mate.transform.SetPositionAndRotation(mateWant, Quaternion.Euler(0, mateYaw, 0));
        }

        /// Dinner for two, ordered by one of you. Both tables get it, because it's the same table.
        void MateDinner(bool mine, int dish = 0)
        {
            if (mine) { dish = Save.day % 3; if (!CanBuy(Save, 90)) { Hud.Say("You need $90", Hud.Coral, 2); return; } Spend(90, "Dining car"); link?.Send("Z|" + dish, true); } else if (!EuroAboard || euroSeat < 0) return;
            dateFood = Time.time + 150; PlatesOn(Mathf.Clamp(dish, 0, 2)); Sfx("cloth1", 0.3f); if (You.Hands != null) You.Hands.Set(PocketPet.Gesture.Kind.Sip); StartCoroutine(After(8, () => { if (You.Hands != null) You.Hands.Set(PocketPet.Gesture.Kind.None); })); Save.needs[(int)Need.Hunger] = Mathf.Min(100, Save.needs[(int)Need.Hunger] + 70); Save[Need.Social] = 100; Save[Need.Fun] = Mathf.Min(100, Save[Need.Fun] + 25); Burst(You.Head, Pink);
            Hud.Say(mine ? "Dinner for two" : MateName + " ordered for both of you", Pink, 3);
        }
    }
}
