using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// The "trainheron" test tour: you own the Night Heron, find her on track 2 in Rome a wreck, have every car done up
    /// while you stand in it, draw a route, go to bed and wake up in Venice with the guests' money.
    public partial class Life
    {
        IEnumerator EuroHeronShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new System.Text.StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "heron-report.txt"), log.ToString()); }
            void Check(string what, bool ok) { if (!ok) bad++; Note((ok ? "ok    " : "FAIL  ") + what); }
            IEnumerator Until(Func<bool> done, float limit) { float c = 0; while (!done() && c < limit) { c += Time.unscaledDeltaTime; yield return null; } }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.day = 8; Save.minute = 20.5f * 60; Save.money = 60000000; Save.wanted = 0; Save.heron.Clear(); Save.needs[(int)Need.Energy] = 20; CameraRig.ThirdPerson = false; SetFarHome(HeronKey, 1);
            var land = Abroad.Lands.Find(l => l.Id == "italy"); yield return BuildLand(land, null); Abroad.Here = land; Save.abroad = land.Id; land.Root.gameObject.SetActive(true); var line = land.Line; Check("the country has its railway", line != null); if (line == null) yield break;
            void Rush(Vector3 at) { Abroad.Stream(at, true); PocketPet.Town.EuroRush = true; for (int i = 0; i < 400; i++) { PocketPet.Town.EuroTick(land, at, false); if (!PocketPet.Town.EuroBusy) break; } PocketPet.Town.EuroRush = false; }
            float standing = line.Round / 2 + 6; void Hold() => euroTime = standing;      // she's in Rome, with her doors open
            void Be(int car, float x, float z, float yaw, float pitch = 4) { euroCar = car; euroLocal = new Vector3(x, EuroRail.FloorY, z); var t = euroCars[HeronTrack, car].T; euroLast = You.transform.position = t.TransformPoint(euroLocal); You.transform.rotation = Quaternion.Euler(0, t.eulerAngles.y + yaw, 0); Rig.Yaw = t.eulerAngles.y + yaw; Rig.Pitch = pitch; Rig.Snap(); }
            // ----- The trader with the handcart, and what the same thing costs in two countries.
            bool cart = PocketPet.Town.TraderSpot(land, out var cartAt, out float cartYaw); Check("the trader has a place in Rome", cart); if (cart)
            {
                var stand = cartAt + Quaternion.Euler(0, cartYaw, 0) * Vector3.forward * 2; stand.y = 0; You.Place(stand, cartYaw + 180); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = cartYaw + 180; Rig.Snap(); Rush(stand); yield return Until(() => trader != null, 20); Check("and stands at the cart", trader != null); yield return snap("2812-trader", 1); Check("you can stand in front of it", Flat(You.transform.position - stand).magnitude < 0.6f);
                for (int i = 0; i < Wares.Length; i++) TradeBag[i] = 0; int cash = Save.money, oil = GoodPrice(0, "italy"); Check("oil is cheap here and dear in Norway", oil * 2 < GoodPrice(0, "norway")); TradeBuy(0, 5, "italy"); Check("bought five", TradeBag[0] == 5 && Save.money == cash - oil * 5); int worth = TradeWorth(0, 5, "norway"); TradeSell(0, 5, "norway"); Check("sold in Norway for more: $" + worth + " against $" + oil * 5, TradeBag[0] == 0 && Save.money == cash - oil * 5 + worth && worth > oil * 5);
                TradeBuy(8, 3, "russia"); TradeDial("italy"); yield return null; Check("the wheel's up", Hud.Dial != null); yield return snap("2813-trade-wheel", 0.8f); Hud.CloseModal(); if (Hud.Dial != null) Destroy(Hud.Dial.gameObject); yield return null; cash = Save.money; TradeTaken("Customs"); Check("customs takes what has no papers", TradeHot == 0 && Save.money < cash); Save.heat = 0;
            }
            var at0 = line.Stops[0].Places[HeronTrack]; at0.y = 0; You.Place(at0, 90); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = 90; Rig.Snap(); Rush(You.transform.position); yield return Until(() => EuroReady, 180); Check("the trains stand", EuroReady); if (!EuroReady) yield break; Hold(); yield return null; yield return null;
            Check("she's on track 2 in Rome", IsHeron(HeronTrack) && euroDo[HeronTrack].Stop == 0); Check("the other train is the usual one", euroCars[0, 2].Kind == 2); Note($"{PerfLog.UsedGb:0.00} GB with her"); yield return Until(() => { Hold(); return euroOpen[HeronTrack] > 0.9f; }, 12); yield return snap("2796-heron-on-track-2", 1);
            Hold(); yield return null; EuroOn(HeronTrack, 1, new Vector3(Town.TrainAisle, EuroRail.FloorY, 9)); yield return null; Check("aboard", EuroAboard && euroTrain == HeronTrack);
            int blocked = 0; for (int c = 0; c < EuroRail.Cars; c++) for (float z = -12.6f; z <= 12.6f; z += 0.3f) { if (Town.TrainCab(Town.HeronKinds[c]) && z > 12.4f) continue; if (!EuroStep(Vector3.zero, euroCars[HeronTrack, c].T.TransformPoint(new Vector3(Town.TrainAisle, EuroRail.FloorY, z)))) { blocked++; Note($"    no way through car {c} at {z:0.0}"); } } Check("you can walk her from end to end", blocked == 0);
            for (int i = 0; i < 5; i++) { float z = Town.HeronBunkDoor(i); bool open = true; for (float x = 0.4f; x > -0.75f; x -= 0.1f) open &= EuroStep(Vector3.zero, euroCars[HeronTrack, 1].T.TransformPoint(new Vector3(x, EuroRail.FloorY, z))); Check("into sleeping room " + (i + 1), open); }

            // ----- As you found her, then car by car.
            Hold(); Be(1, 0.5f, -9.6f, 0); yield return snap("2797-sleeper-wreck", 0.8f); Hold(); Be(0, 0.3f, -9.4f, 0); yield return snap("2798-salon-wreck", 0.8f); Check("no guests in a wreck", !euroFolk.Exists(f => !f.Bar)); Hold(); HeronDial(0); yield return null; Check("the color wheel's up", Hud.Dial != null); yield return snap("2799-colors", 0.8f); Hud.CloseModal(); if (Hud.Dial != null) Destroy(Hud.Dial.gameObject); yield return null;
            int[] looks = { 1, 2, 1, 3, 1 }; for (int c = 0; c < EuroRail.Cars; c++)
            {
                Hold(); Be(c, 0.3f, 4, 180); yield return null; int had = Save.money, meshes = euroMeshes.Count; HeronDoUp(c, looks[c], HeronCosts[c]); float limit = 0; while (heronWork != null && limit < 90) { limit += Time.unscaledDeltaTime; Hold(); yield return null; } yield return null;
                Check(HeronNames[c] + " done up, still standing in it", heronWork == null && HeronStyleOf(c) == looks[c] && EuroAboard && euroCar == c); Check("and paid for", Save.money == had - HeronCosts[c]);
            }
            Note($"{PerfLog.UsedGb:0.00} GB with all five done, {euroMeshes.Count} shapes"); float wait = 0; while (euroFolk.Count <= HeronSeats.Length && wait < 30) { wait += Time.unscaledDeltaTime; Hold(); yield return null; } Check("guests in every finished car: " + (euroFolk.Count - 1), euroFolk.Count == HeronSeats.Length + 1);
            foreach (var (name, c, x, z, yaw) in new[] { ("2800-salon", 0, 0.3f, -9.4f, 0f), ("2801-salon-piano", 0, 0.5f, 5.2f, -25f), ("2802-sleeper-corridor", 1, 0.5f, -9.6f, 0f), ("2803-sleeping-room", 1, -0.36f, -3.25f, 212f), ("2804-dining", 2, 0.3f, -9.4f, 0f), ("2805-bordeaux-room", 3, -0.36f, 0.77f, 212f), ("2806-own-bed", 4, 0.5f, -6.9f, 205f), ("2807-own-lounge", 4, 0.3f, -4.2f, 0f), ("2808-map-table", 4, 0.5f, 3.6f, -25f) }) { Hold(); Be(c, x, z, yaw); if (name.Contains("room") || name.Contains("bed")) { Rig.Pitch = 27; Rig.Snap(); } yield return snap(name, 0.8f); Check(name + ": aboard", EuroAboard && euroCar == c); }

            // ----- Draw the line, go to bed, wake up there.
            Hold(); Be(4, 0.3f, 5, -60); yield return null; HeronRoute(line); yield return null; Check("the route wheel's up", Hud.Dial != null); yield return snap("2809-route", 0.8f); Hud.CloseModal(); if (Hud.Dial != null) Destroy(Hud.Dial.gameObject); yield return null; for (int k = -4; k < 12; k++) euroPicks[(0, k)] = "Venice";
            Hold(); Be(4, 0.2f, -8.8f, 200); yield return null; yield return null; int bed = EuroFreeSeat(euroCars[HeronTrack, 4]); Check("your bed's free", bed >= 0 && Town.TrainPlans[6].Seats[bed].Bed); if (bed < 0) { Note("FAILED: no bed"); yield break; } HeronSleep(bed); euroTime = standing - 6 + EuroRail.Dwell - 2; yield return snap("2810-in-bed", 0.5f); Check("lying in it", You.Lying && euroSeat == bed); int money = Save.money;
            yield return Until(() => euroDo[HeronTrack].Stop == 1, 60); yield return null; yield return null; Check("woke up in Venice", EuroAboard && euroDo[HeronTrack].Stop == 1); Check("slept well", Save.needs[(int)Need.Energy] > 90); Check("the guests paid $" + (Save.money - money).ToString("N0"), Save.money > money); EuroStand(); yield return null; yield return null; Check("up again", EuroAboard && euroSeat < 0 && !You.Lying); yield return snap("2811-venice", 0.8f);
            Note($"{PerfLog.UsedGb:0.00} GB used at the end"); Note(bad == 0 ? "PASS" : "FAILED: " + bad); Rig.Mode = CameraRig.View.Overview;
        }
    }
}
