using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Your own night train, the Night Heron (TownEuroHeron.cs). Buy her at the office by Vienna's station and from then on
    /// she's the train on track 2, in every country with rails. Each of her five cars is a wreck until you have it done up,
    /// in the colors you choose. People with money ride in the cars that are finished and pay when you arrive; the last
    /// car is yours, with a bed, a bath, and a table where you draw the line she takes.
    public partial class Life
    {
        const string HeronKey = "biz-heron"; const int HeronTrack = 1, HeronTripsADay = 3, HeronAgain = 350000;
        static readonly string[] HeronNames = { "The Salon", "Sleeper One", "The Dining Car", "Sleeper Two", "Your Own Car" };
        static readonly int[] HeronCosts = { 2600000, 1900000, 2900000, 1900000, 3800000 }, HeronPays = { 14000, 21000, 18000, 21000, 0 };
        static readonly (string name, string hex, string say)[] HeronLooks = { ("Midnight", "#1E2F66", "Blue velvet and brass, like the night outside."), ("Emerald", "#14503C", "Green as a billiard table, and twice as quiet."), ("Bordeaux", "#5E1526", "The color of the good bottle.") };
        static readonly (int car, int seat)[] HeronSeats = { (0, 1), (0, 5), (0, 9), (0, 11), (2, 3), (2, 10), (2, 15), (2, 20), (1, 3), (1, 7), (3, 1), (3, 5) };
        static readonly string[] HeronFolk = { "Suit_Female", "OldClassy_Male", "OldClassy_Female", "Suit_Male" };
        static readonly string[] HeronSmall =
        {
            "I sold the jet. One doesn't sleep on a jet, one waits.", "My grandmother met my grandfather on this train. Neither of them was supposed to be on it.", "Is it true you found her in a field?", "I've told the office I'm unreachable. It's the truth. It's wonderful.", "The soup arrived without a ripple. My compliments to the driver.",
            "I don't ask who else is aboard. It's why we all come.", "Wake me for the mountains. Not for the border.", "I'd buy her from you. No? No. I wouldn't sell either.", "We're nine minutes late and nobody has noticed. That's luxury.", "They tried to copy the lamps. You can't copy the lamps.",
        };

        bool heronUp; IEnumerator heronWork; float heronNap = -1; string heronLeft = "";

        bool HeronMine => FarHome(HeronKey) > 0;
        /// This track's train is her.
        bool IsHeron(int train) => heronUp && train == HeronTrack;
        int HeronStyleOf(int car) => Save.heron != null && car < Save.heron.Count ? Save.heron[car] : 0;
        int HeronDone { get { int n = 0; for (int c = 0; c < EuroRail.Cars; c++) if (HeronStyleOf(c) > 0) n++; return n; } }

        /// A car of hers is made in steps, and other trains may be made in between: the flag is only up while she's worked on.
        static IEnumerator HeronMake(IEnumerator make, int style)
        {
            while (true) { bool more; Town.Heron = true; Town.HeronStyle = style; try { more = make.MoveNext(); } finally { Town.Heron = false; } if (!more) yield break; yield return null; }
        }

        EuroCar HeronCar(Transform t, int car) { var c = new EuroCar { Kind = Town.HeronKinds[car], T = t }; t.name = "Night Heron car " + car; t.GetComponentsInChildren(true, c.Signs); return c; }

        /// All five, when the trains are made. Two sleepers in the same colors share one shape.
        IEnumerator HeronBuild(Transform shed)
        {
            Town.Heron = true; var leaf = Town.EuroTrainDoor(shed); Town.Heron = false; yield return null; var first = new Transform[EuroRail.Cars];
            for (int c = 0; c < EuroRail.Cars; c++)
            {
                if (c == 3 && HeronStyleOf(1) == HeronStyleOf(3)) first[c] = first[1]; else { first[c] = new GameObject("Heron " + c).transform; first[c].SetParent(shed, false); var s = HeronMake(Town.EuroTrainCar(first[c], Town.HeronKinds[c], new List<Text>()), HeronStyleOf(c)); while (s.MoveNext()) yield return null; }
                var car = HeronCar(Instantiate(first[c], euroRoot), c); foreach (int e in new[] { -1, 1 }) foreach (int x in new[] { -1, 1 }) car.Doors.Add((Instantiate(leaf, car.T).transform, e, x)); car.T.gameObject.SetActive(false); euroCars[HeronTrack, c] = car; yield return null;
            }
        }

        void HeronTick(EuroRail line, float dt)
        {
            if (!heronUp) return; if (heronWork != null) { var clock = System.Diagnostics.Stopwatch.StartNew(); while (heronWork != null && clock.Elapsed.TotalMilliseconds < 4) if (!heronWork.MoveNext()) heronWork = null; }
            if (heronNap < 0) return; if (!EuroAboard || euroSeat < 0) { heronNap = -1; return; }
            // Asleep. The country goes by without you.
            var d = euroDo[euroTrain]; if (d.Stop < 0 || euroTrip != null) { heronNap += dt; if (heronNap > 3.2f && heronNap < 90) { heronNap = 99; Save.needs[(int)Need.Energy] = 100; skipFlight = true; } }
        }

        // ---------- Doing a car up ----------

        void HeronDial(int car)
        {
            int was = HeronStyleOf(car), cost = was == 0 ? HeronCosts[car] : HeronAgain; var items = new List<RadialDial.Item>();
            for (int i = 0; i < HeronLooks.Length; i++) { int style = i + 1; var (name, hex, say) = HeronLooks[i]; items.Add(new RadialDial.Item { Label = name, Sub = style == was ? "That's how she looks now" : !CanBuy(Save, cost) ? ShortBy(Save, cost) : say, Tag = style == was ? null : ShortCash(cost), Swatch = Shapes.Hex(hex), Current = style == was, Enabled = style != was && CanBuy(Save, cost), Pick = () => HeronDoUp(car, style, cost) }); }
            Hud.OpenDial(HeronNames[car], items, new RadialDial.Options { Icon = "hammer", Text = was == 0 ? "Forty years in a field did this. The bones are good. Pick her colors." : null, Confirm = true });
        }

        void HeronDoUp(int car, int style, int cost)
        {
            if (heronWork != null || !CanBuy(Save, cost)) return; PayBusiness(cost, "Night Heron, " + HeronNames[car]); if (Save.heron == null) Save.heron = new List<int>(); while (Save.heron.Count < EuroRail.Cars) Save.heron.Add(0); Save.heron[car] = style; Sfx("impactWood_medium_000", 0.6f); heronWork = HeronSwap(car, style); if (!Shooting) Save.Write();
        }

        /// Makes the car anew out of sight and puts it where the old one is, with you still standing in it.
        IEnumerator HeronSwap(int car, int style)
        {
            var shed = new GameObject("Workshop").transform; shed.SetParent(euroRoot, false); shed.gameObject.SetActive(false); var fresh = new GameObject("Heron").transform; fresh.SetParent(shed, false); var s = HeronMake(Town.EuroTrainCar(fresh, Town.HeronKinds[car], new List<Text>()), style); while (s.MoveNext()) yield return null;
            var old = euroCars[HeronTrack, car]; if (old == null || euroRoot == null) yield break; if (euroOdd != null && euroOdd.Train == HeronTrack) EuroOddGone(); HeronEmpty(HeronTrack); bool on = old.T.gameObject.activeSelf; var now = HeronCar(fresh, car); fresh.SetParent(euroRoot, false); fresh.SetPositionAndRotation(old.T.position, old.T.rotation); fresh.gameObject.SetActive(on);
            foreach (var (d, e, x) in old.Doors) { d.SetParent(fresh, false); now.Doors.Add((d, e, x)); } euroCars[HeronTrack, car] = now; old.T.SetParent(shed, false); euroSign = "";
            // The old shape goes, unless the other sleeper still wears it.
            var worn = new HashSet<Mesh>(); foreach (var f in euroRoot.GetComponentsInChildren<MeshFilter>(true)) { if (f.sharedMesh == null || f.sharedMesh.name != Kit.KitMesh || f.transform.IsChildOf(shed)) continue; worn.Add(f.sharedMesh); euroMeshes.Add(f.sharedMesh); } foreach (var f in shed.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && !worn.Contains(f.sharedMesh) && euroMeshes.Remove(f.sharedMesh)) Destroy(f.sharedMesh); Destroy(shed.gameObject);
            Sfx("jingle_skill", 0.7f); Haptics.Hit(0.5f); if (EuroAboard && euroTrain == HeronTrack) Burst(You.Head, Shapes.Hex("#E0B330")); int done = HeronDone; Toast(done == EuroRail.Cars ? "All five cars. She hasn't looked like this since 1929." : HeronNames[car] + " is finished. " + (EuroRail.Cars - done) + " to go.");
        }

        void HeronEmpty(int train) { if (euroFolk.Count == 0 || euroFolk[0].Train != train) return; foreach (var f in euroFolk) if (f.A != null) Destroy(f.A.gameObject); euroFolk.Clear(); euroFolkAt = 0.4f; }

        // ---------- Guests ----------

        /// Who sits where on this train: nobody buys a ticket for a car that's still a wreck.
        List<(int car, int seat)> EuroSeatsOf(int train)
        {
            euroSeatsNow.Clear(); if (MidnightOn && midnightSeats.Count > 0 && train == euroTrain) { euroSeatsNow.AddRange(midnightSeats); return euroSeatsNow; } if (!IsHeron(train)) { euroSeatsNow.AddRange(EuroSeats); return euroSeatsNow; } foreach (var s in HeronSeats) if (HeronStyleOf(s.car) > 0) euroSeatsNow.Add(s); return euroSeatsNow;
        }
        readonly List<(int car, int seat)> euroSeatsNow = new List<(int car, int seat)>();

        void HeronLeaves() { heronLeft = euroFrom; Hud.Say(HeronDone == 0 ? "No guests yet. Nobody sleeps in a wreck." : "The steward salutes. All aboard.", Hud.Gold, 3.4f); }

        /// You've pulled in somewhere else: the guests settle up.
        void HeronArrives(string city)
        {
            if (heronNap > 90) { heronNap = -1; Hud.Say("You slept like a stone. " + city + ".", Hud.Mint, 3.4f); } if (heronLeft == "" || heronLeft == city) return; heronLeft = ""; int pay = 0, same = 0; for (int c = 0; c < EuroRail.Cars; c++) { int s = HeronStyleOf(c); if (s == 0) continue; pay += HeronPays[c]; if (s == HeronStyleOf(0)) same++; } if (pay == 0) return;
            if (same == EuroRail.Cars) pay += pay / 4; if (Save.heronDay != Save.day) { Save.heronDay = Save.day; Save.heronTrips = 0; } if (Save.heronTrips++ >= HeronTripsADay) { Toast("No new guests tonight. She's had three full houses today."); return; }
            Earn(pay, "Night Heron guests"); Toast("The guests step off in " + city + " and leave $" + pay.ToString("N0") + (same == EuroRail.Cars ? ". They love that she matches." : ".")); Sfx("jingle_skill", 0.5f);
        }

        // ---------- Buttons ----------

        bool HeronButton(EuroRail line)
        {
            if (!IsHeron(euroTrain) || euroSeat >= 0) return false; var q = euroLocal; int car = euroCar, kind = euroCars[euroTrain, car].Kind, style = HeronStyleOf(car);
            if (heronWork == null && (style == 0 || Mathf.Abs(q.z) > Town.TrainSaloonEnd)) { JobButton("hammer", () => HeronDial(car), 0, Hud.Gold); return true; }
            if (kind == 6 && q.z > 3.4f && q.z < 7) { JobButton("world-map", () => HeronRoute(line), 0, Hud.Gold); return true; }
            int bed = EuroFreeSeat(euroCars[euroTrain, car]); if (bed >= 0 && Town.TrainPlans[kind].Seats[bed].Bed) { JobButton("bed", () => { if (EuroAboard && euroSeat < 0) HeronSleep(bed); }, 0, Hud.Mint); return true; }
            return false;
        }

        /// The table with every line in Europe under glass.
        void HeronRoute(EuroRail line)
        {
            int stop = euroDo[HeronTrack].Stop; if (stop < 0 || euroTrip != null) { Hud.Say("She's on her way to " + (euroTrip != null ? euroTrip.To : EuroHeading(line, HeronTrack)) + ". Draw the next one at the platform.", Hud.Gold, 3.4f); return; }
            int k = EuroTurn(line, HeronTrack, stop); string from = line.Stops[stop].City, now = EuroCityFor(line, stop, k); var items = new List<RadialDial.Item>(); foreach (string city in line.Goes[stop]) { if (items.Exists(i => i.Label == city)) continue; string to = city; var hop = EuroNet.Between(from, to); items.Add(new RadialDial.Item { Label = to, Icon = "railway-track", Sub = hop == null ? "The next line on the table" : hop.Minutes / 60 + " h " + hop.Minutes % 60 + " min through the night", Current = to == now, Pick = () => { euroPicks[(stop, k)] = to; euroBoardAt = 0; Sfx("click_001", 0.5f); Hud.Say("Next stop " + to, Hud.Gold, 3); } }); }
            if (items.Count > 0) Hud.OpenDial("Where to tonight?", items, new RadialDial.Options { Icon = "world-map" });
        }

        void HeronSleep(int seat)
        {
            EuroSit(seat); You.Sitting = false; You.Lying = true; You.Look.Play("idle"); You.Look.Body.localRotation = Quaternion.Euler(-90, 0, 0); var s = Town.TrainPlans[euroCars[euroTrain, euroCar].Kind].Seats[seat]; euroLocal = s.At + new Vector3(0, 0.1f, 0.85f); var t = euroCars[euroTrain, euroCar].T; You.transform.SetPositionAndRotation(t.TransformPoint(euroLocal), t.rotation); euroLast = You.transform.position; heronNap = 0; Hud.Say(euroDo[euroTrain].Stop >= 0 && euroTrip == null ? "Lights out. You won't even feel her leave." : "Clean sheets, and the wheels underneath.", Hud.Mint, 3.2f);
        }
    }
}
