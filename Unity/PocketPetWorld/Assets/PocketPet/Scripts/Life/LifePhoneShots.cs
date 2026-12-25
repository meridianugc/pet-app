using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "phone": every page of the phone, the maps, and a whole "Take me there" trip to a hotel in Italy.
    public partial class Life
    {
        IEnumerator PhoneShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "phone-report.txt"), log.ToString()); }
            void Check(string what, bool ok) => Note((ok ? "ok    " : "WRONG ") + what);
            IEnumerator Page(string name, Action open)
            {
                Hud.CloseModal(); mapPad = null;
                bool fine = true;
                try { open(); } catch (Exception e) { fine = false; Note("WRONG " + name + ": " + e); }
                if (fine) { Check(name + " opens", Hud.Busy); yield return snap(name, name.Contains("rides") || name.Contains("people") ? 9f : 2.2f); }
            }

            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            Save.minute = 15 * 60; Save.money = 48250; Save.dirty = 21400;
            foreach (var p in EveryPlace) if (!DoorOf(p, out _, out _)) Note("WRONG no door on the map: " + p.Key + " " + p.Name);
            foreach (var p in EveryPlace) if (PhotoOf(p) == null) Note("no photo: " + p.Key);
            // A new game first: the phone has to look right when you own almost nothing.
            yield return Page("1100-phone-new", OpenPhone);
            yield return Page("1101-places-new", OpenMyPlaces);
            yield return Page("1102-money-new", OpenMoneyApp);

            Save.money = 5000000; Save.italyHomes[0] = 1; Save.swedenHomes[1] = 1; Save.beachHomes[0] = 1; Save.pineCabins[0] = 1;
            Save.carClaimed = true; Save.garage = 2; Save.stamps.Add("italy");
            foreach (var m in new[] { "370Z", "R-Spec GT" }) { int i = Array.FindIndex(Car.Lineup, x => x.Name == m); if (i >= 0) Save.fleet.Add(new OwnedCar { model = i }); }
            int nth = 0;
            foreach (var id in new[] { "hotelf", SwedenBiz[0], PocketPet.Town.BaySites[0].Id }) { BuyBiz(id); var b = E.Get(id); if (b != null) b.lastProfit = 5200 - 2100 * nth++; Check("bought " + id, b != null); }
            for (int i = 0; i < townies.Count && i < 6; i++) { townies[i].B.met = true; townies[i].B.friend = 85 - i * 14; }
            townies[1].B.dating = true; Save.heat = 62; for (int i = 0; i < 6; i++) Save.dealStock[i] = 4 + i * 7;
            Save.billsDue = 640;
            foreach (var (i, n) in new[] { (0, 2), (1, 1) }) Save.corners.Add(new CityCorner { crew = Markets[i].Crew, runners = n, today = 14 * n, todayPay = 1900 * n, day = Save.day });
            yield return null; yield return null;
            yield return snap("1103-just-bought", 2.2f);

            yield return Page("1104-phone", OpenPhone);
            yield return Page("1105-places", OpenMyPlaces);
            yield return Page("1106-place-hotel", () => OpenPlace(PlaceOf("hotelf"), OpenMyPlaces));
            yield return Page("1107-place-home", () => OpenPlace(EveryPlace[0], OpenMyPlaces));
            foreach (var (land, group) in new[] { ("", "Homes"), ("", "Business"), ("", "Offices"), ("italy", "Homes"), ("sweden", "Business") })
                yield return Page("1108-sale-" + (land == "" ? "home" : land) + "-" + group.ToLower(), () => { saleLand = land; saleGroup = group; salePick = null; OpenForSale(); });
            yield return Page("1110-travel", OpenTravelApp);
            yield return Page("1111-rides", OpenRidesApp);
            yield return Page("1112-work", OpenWorkApp);
            yield return Page("1113-people", OpenPeopleApp);
            yield return Page("1114-money", OpenMoneyApp);
            yield return Page("1115-me", OpenMeApp);
            yield return Page("1116-street", OpenStreetApp);
            yield return Page("1117-runners", () => OpenRunners());
            yield return Page("1118-older-screen", () => OpenFrom(OpenMoneyApp, OpenBank));
            yield return Page("1120-map-home", () => OpenMap(""));
            yield return Page("1121-map-home-mine", () => OpenMap("", null, "Mine"));
            yield return Page("1122-map-italy", () => OpenMap("italy"));
            yield return Page("1123-map-italy-hotel", () => OpenMap("italy", "hotelf"));
            yield return Page("1124-map-sweden", () => OpenMap("sweden"));
            yield return Page("1125-map-north", () => OpenMap("norrland"));
            yield return Page("1126-world", OpenWorldMap);
            yield return Page("1127-place-dial", () => PlaceDial(PlaceOf("hotelf"), "italy"));
            Hud.CloseModal(); mapPad = null;

            // The trip: hotel in Italy, from the front yard at home.
            var hotel = PlaceOf("hotelf"); DoorOf(hotel, out var door, out _);
            TakeMeThere(hotel); yield return null;
            Check("no ticket yet: it asks which seat", Hud.Busy); yield return snap("1130-trip-seat", 1.5f);
            BuyTicket("italy", 0); yield return null; yield return null;
            Check("ticket bought", HasTicket && Save.ticketTo == "italy");
            Check("waypoint is at the home airport", waypoint != null && Flat(waypoint.Value - GateOf("", false)).magnitude < 5);
            yield return snap("1131-trip-way", 1.5f);
            var landIt = Abroad.Lands.Find(l => l.Id == "italy");
            yield return BuildLand(landIt, null);
            Abroad.Here = landIt; Save.abroad = "italy"; landIt.Root.gameObject.SetActive(true); Save.ticketTo = Save.ticketFrom = ""; airIn = null; ClearWaypoint(false);
            var gate = GateOf("italy", false); You.ResetAll(); You.Grid = null; You.Place(gate, 180); Abroad.Stream(gate, true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = gate; Rig.Snap();
            for (float t = 0; t < 3 && Hud.Dial == null; t += Time.unscaledDeltaTime) yield return null;
            Check("landed: the ride wheel came up by itself", Hud.Dial != null); yield return snap("1132-trip-ride", 1.5f);
            Check("still on the way to the hotel", Trip != null && Trip.Name == hotel.Name);
            Hud.CloseModal(); var to = Trip; if (to != null) { Save.trip = ""; TaxiTo(landIt, new AwayPlace { Name = to.Name, Go = to.At, Face = to.Face }, 20); }
            yield return snap("1133-trip-there", 2.5f);
            Check("standing at the hotel door, off by " + Flat(MePos - door).magnitude.ToString("0.0") + " m", Flat(MePos - door).magnitude < 4);
            yield return Page("1134-phone-in-italy", OpenPhone);
            yield return Page("1135-travel-in-italy", OpenTravelApp);
            yield return Page("1136-map-in-italy", () => OpenMap());
            yield return Page("1137-work-in-italy", OpenWorkApp);
            Hud.CloseModal(); Note("done");
        }
    }
}
