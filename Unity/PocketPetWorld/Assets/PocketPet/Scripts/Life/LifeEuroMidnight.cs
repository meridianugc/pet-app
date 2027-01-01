using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The last trip. Once there's a stamp from every country in your passport, a letter comes: take any train after eleven.
    /// Every passenger on it is somebody you met on the way, the lights of the north are up, the whole continent goes by once
    /// more before dawn, and the conductor comes down the aisle for your ticket and gives you one instead.
    public partial class Life
    {
        /// Every country with a page in the passport. Yours doesn't need a stamp.
        static List<string> PassportPages { get { var l = NationIds; l.Remove(""); l.Add("norrland"); return l; } }
        int PassportLeft { get { int n = 0; foreach (var p in PassportPages) if (!Save.stamps.Contains(p)) n++; return n; } }
        bool midnightFull; float midnightLook; internal bool midnightForce; internal float midnightLong = 230; readonly List<(int car, int seat)> midnightSeats = new List<(int car, int seat)>();

        bool MidnightHour => Save.minute >= 23 * 60 || Save.minute < 4 * 60;
        /// The next train you board tonight is that one.
        bool MidnightDue => Save.midnight < 2 && (midnightForce || midnightFull) && MidnightHour;
        bool MidnightOn => midnightRide != null && euroTrip == midnightRide;
        EuroTrip midnightRide; Avatar conductor; float conductorZ, conductorNext; int conductorStep; Aurora midnightSky, midnightSky2;

        static readonly string[] MidnightLooks = { "coast", "hills", "peaks", "woods", "fells" };

        static readonly (string name, string model, string line)[] MidnightCast =
        {
            ("Lucky Renzo", "Suit_Male", "I let you win once. Once! You'll never know which one."), ("Mila", "Casual2_Female", "No gray coats tonight. I checked every car. Twice."), ("The man in the gray coat", "Suit_Male", "I'm off duty. I retired, actually. She's a very good runner."), ("A man with a briefcase", "Casual_Male", "It was sandwiches. It was always sandwiches."),
            ("Margaux", "OldClassy_Female", "I painted you, you know. By the window. It isn't for sale."), ("Anselm", "Suit_Male", "Finally, a train where nobody wants to tell me anything. Sit. Tell me something."), ("Ilse", "Suit_Female", "I read my brother's letters. You were right to carry them."), ("Teodor", "Casual_Bald", "Forty years in the customs shed and I never once got on the train. Look at it. Look at it!"),
            ("Renske", "Casual3_Female", "This is the part where the light comes."), ("Viktor", "Casual2_Male", "The blue case is empty. I only liked that somebody offered."), ("A man with a briefcase", "Casual2_Male", "Still no names. But it's good to see you."),
        };

        void MidnightTick(float dt)
        {
            if ((midnightLook -= dt) < 0) { midnightLook = 5; midnightFull = Save.midnight < 2 && PassportLeft == 0; if (midnightFull && Save.midnight == 0 && !Hud.Busy && !InFight) { Save.midnight = 1; Notify("midnight", "No sender", "Every page is full. We noticed. Take any train after eleven at night. You won't need a ticket.", null, null, 9); Save.Write(); } }
            var p = midnightRide; if (p == null) return; if (euroTrip != p) { MidnightOver(); return; }
            if (midnightSky != null) midnightSky.Strength = Mathf.MoveTowards(midnightSky.Strength, p.Way.Dark(p.Gone) ? 0 : 1, dt * 0.35f); if (midnightSky2 != null && midnightSky != null) midnightSky2.Strength = midnightSky.Strength;
            // The conductor: in at the end of your car, as far as you, and on through the next.
            float share = p.Gone / Mathf.Max(1, p.Whole); if (conductorStep == 0) { if (share < 0.45f && !p.Skip || Hud.Busy) return; conductorStep = 1; conductorZ = euroLocal.z > 0 ? -9.6f : 9.6f; conductor = Avatar.Spawn(euroCars[euroTrain, euroCar].T, "OldClassy_Male", 2, 0, 1, 1, "The conductor"); conductor.Play("walk"); }
            if (conductor == null) return; if (conductor.transform.parent != euroCars[euroTrain, euroCar].T) { if (conductorStep > 1) { Destroy(conductor.gameObject); conductor = null; return; } conductor.transform.SetParent(euroCars[euroTrain, euroCar].T, false); conductorZ = euroLocal.z > 0 ? -9.6f : 9.6f; }
            float from = conductorZ, stand = euroLocal.z + (from < euroLocal.z ? -0.7f : 0.7f); var tr = conductor.transform;
            if (conductorStep == 1) { conductorZ = Mathf.MoveTowards(from, stand, dt * 1.1f); tr.localPosition = new Vector3(Town.TrainAisle, EuroRail.FloorY, conductorZ); tr.localRotation = Quaternion.Euler(0, stand > from ? 0 : 180, 0); if (Mathf.Abs(conductorZ - stand) < 0.05f) { conductorStep = 2; conductorNext = Time.time + 4.4f; conductor.Play("idle"); conductor.LookAt = You.Head; tr.localRotation = Quaternion.LookRotation(Flat(euroLocal - tr.localPosition) + Vector3.forward * 1e-3f); NpcLine(conductor, "Tickets, please. ...No. Put that away. I know who you are.", 4); } return; }
            if (Time.time < conductorNext) return;
            if (conductorStep == 2) { conductorStep = 3; conductorNext = Time.time + 5; NpcLine(conductor, "Every border there is, and you looked out of the window at all of them. Here. It doesn't run out.", 4.8f); HandsOf(conductor).Set(PocketPet.Gesture.Kind.Shake); MidnightGift(); return; }
            if (conductorStep == 3) { conductorStep = 4; HandsOf(conductor).Set(PocketPet.Gesture.Kind.None); conductor.LookAt = null; conductor.Play("walk"); conductorNext = Time.time; return; }
            float way = Mathf.Abs(Mathf.DeltaAngle(tr.localEulerAngles.y, 0)) < 90 ? 1 : -1; if (conductorNext > 0) { way = conductorZ < euroLocal.z ? 1 : -1; conductorNext = 0; tr.localRotation = Quaternion.Euler(0, way > 0 ? 0 : 180, 0); } conductorZ += way * dt * 1.1f; tr.localPosition = new Vector3(Town.TrainAisle, EuroRail.FloorY, conductorZ); if (Mathf.Abs(conductorZ) > 9.6f) { Destroy(conductor.gameObject); conductor = null; }
        }

        void MidnightGift()
        {
            if (Save.midnight >= 2) return; Save.midnight = 2; midnightFull = false; Earn(250000, "What Renzo says he owes you"); Haptics.Hit(0.5f); Sfx("jingle_achievement_00", 0.6f); Hud.Say("The golden ticket", Hud.Gold, 5); Toast("Every train, everywhere, for life. And nobody opens your bags again."); Save.Write();
        }

        /// You've left the station on it: the long way round, and it'll be morning when you get there.
        void MidnightLeaves()
        {
            var p = euroTrip; midnightRide = p; conductorStep = 0; float now = Save.minute >= 23 * 60 ? Save.minute - 24 * 60 : Save.minute; euroLeft = 6 * 60 + 25 - now; Hud.Say("You know everybody on this train", Hud.Gold, 5);
            { foreach (var f in euroFolk) if (f.A != null) Destroy(f.A.gameObject); euroFolk.Clear(); }      // it's dark in the tunnel: when it's light again they're all in your car, nearest you first
            midnightSeats.Clear(); if (!IsHeron(euroTrain) && euroCar >= 0) { var seats = Town.TrainPlans[euroCars[euroTrain, euroCar].Kind].Seats; var by = new List<int>(); for (int i = 0; i < seats.Count; i++) if (i != euroSeat && (euroOdd == null || euroOdd.Car != euroCar || euroOdd.Seat != i)) by.Add(i); by.Sort((a, b) => Flat(seats[a].At - euroLocal).sqrMagnitude.CompareTo(Flat(seats[b].At - euroLocal).sqrMagnitude)); for (int i = 0; i < by.Count && midnightSeats.Count < MidnightCast.Length; i++) midnightSeats.Add((euroCar, by[i])); if (midnightSeats.Count < MidnightCast.Length / 2) midnightSeats.Clear(); }
            // Low enough to see from a seat, on both sides of the train.
            for (int i = 0; i < 2; i++) { var sky = new GameObject("Northern lights"); sky.transform.SetParent(p.Way.Road.Root, false); var a = sky.AddComponent<Aurora>(); a.Build(new Vector3(0, -150, EuroCross.MidZ)); sky.transform.rotation = Quaternion.Euler(0, i * 180, 0); a.Strength = 0; if (i == 0) midnightSky = a; else midnightSky2 = a; }
        }

        void MidnightOver()
        {
            midnightRide = null; midnightSky = midnightSky2 = null; if (conductor != null) Destroy(conductor.gameObject); conductor = null; if (Save.midnight < 2 && EuroAboard) MidnightGift(); foreach (var f in euroFolk) f.Say = null;
        }
    }
}
