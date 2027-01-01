using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// The "traindate" test tour: somebody you asked finds your seat between Rome and Florence, dinner, off together, the
    /// picture, the kiss, home. Then a pretend second player in the same car.
    public partial class Life
    {
        IEnumerator EuroDateShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new System.Text.StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "date-report.txt"), log.ToString()); }
            void Check(string what, bool ok) { if (!ok) bad++; Note((ok ? "ok    " : "FAIL  ") + what); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.day = 8; Save.minute = 11 * 60; Save.money = 50000; Save.wanted = 0; Save.heat = 0; CameraRig.ThirdPerson = false; copForce = 0; var t = townies.Count > 0 ? townies[0] : null; Check("somebody to ask", t != null); if (t == null) yield break;
            t.B.met = true; t.B.friend = 60; t.B.romance = 60; t.B.dating = true; L.who = t.P.Id; L.night = -1; L.tripWho = ""; int dates = t.B.dates; PlanTrip(t); Check(t.P.First + " says yes", TripLove == t && Save.money == 49700); BigDates(t); yield return null; yield return snap("2821-where-to", 0.6f); if (Hud.Dial != null) Destroy(Hud.Dial.gameObject); yield return null;
            Save.abroad = "italy"; var land = LandOf("italy"); yield return BuildLand(land, null); Abroad.Here = land; land.Root.gameObject.SetActive(true); Hud.Root.gameObject.SetActive(true); var line = land.Line; You.Place(line.Stops[0].Track, 0); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Snap(); Abroad.Stream(You.transform.position, true); yield return Until2(() => EuroReady, 120); Check("trains stand", EuroReady); if (!EuroReady) yield break;
            for (int k = -4; k < 40; k++) euroPicks[(0, k)] = "Florence"; for (int i = 0; i < 400 && !(euroDo[0].Stop == 0 && EuroHeading(line, 0) == "Florence"); i++) { euroTime += 1; yield return null; } euroTime += Mathf.Max(0, euroDo[0].Left - 6); yield return null; EuroOn(0, 2, new Vector3(Town.TrainAisle, EuroRail.FloorY, 5.4f)); yield return null; Check("aboard", EuroAboard); if (!EuroAboard) yield break;
            yield return Until2(() => euroDo[0].V > 3, 30); skipFlight = true; yield return null; yield return null; for (int i = 0; i < 600 && euroTrip == null; i++) yield return null; Check("out in the country", euroTrip != null); if (euroTrip == null) yield break; euroTrip.Skip = false; euroTrip.Whole = 64 * 500;

            // ----- Across from you.
            yield return Until2(() => euroFolk.Count > 8, 40); int seat = -1; for (int i = 0; i < Town.TrainPlans[2].Seats.Count; i++) { euroSeat = i; if (!euroFolk.Exists(f => f.Car == 2 && f.Seat == i) && EuroAcross() >= 0) { seat = i; break; } } euroSeat = -1; Check("two free seats across from each other", seat >= 0); if (seat < 0) yield break; EuroSit(seat); void Face() { Rig.Yaw = You.transform.eulerAngles.y; Rig.Pitch = 12; Rig.Snap(); } Face();
            yield return Until2(() => dateRide != null && dateRide.Walk > 2.5f, 30); Check("coming down the aisle", dateRide != null && t.Out); yield return snap("2822-there-you-are", 0.1f); yield return Until2(() => dateRide != null && dateRide.Sat, 60); Check("sat down across from you", dateRide != null && dateRide.Sat && Mathf.Abs(t.Look.transform.position.y - You.transform.position.y) < 0.2f && (t.Look.transform.position - You.transform.position).magnitude < 2.2f); Face(); yield return snap("2823-across-from-you", 0.3f); Check("no stranger in their seat", euroOdd == null);
            RideDial(t, dateRide); yield return null; yield return snap("2824-on-the-way", 0.4f); if (Hud.Dial != null) Destroy(Hud.Dial.gameObject); yield return null; float love = t.B.romance; StartCoroutine(RailDinner(t, 0)); yield return null; yield return null; Rig.Yaw = You.transform.eulerAngles.y; Rig.Pitch = 28; Rig.Snap(); Check("dinner's on the table", datePlates != null); yield return snap("2825-dinner", 0.5f); yield return Until2(() => !dateDining, 120); Check("a good dinner", dateDined && t.B.romance > love);

            // ----- Florence.
            if (euroTrip != null) euroTrip.Skip = true; yield return Until2(() => euroTrip == null && EuroAboard && euroDo[euroTrain].Stop >= 0, 240); yield return null; yield return null; Check("in Florence", Abroad.Here != null && Abroad.Here.Id == "florence"); Check("plans for the city", L.tripCity == "Florence" && DateSpots()); if (!DateSpots()) { Note("FAILED: no sights"); yield break; } foreach (var s in dateSpots) Note("    " + s.name + " at " + s.at.ToString("0"));
            EuroOff(); yield return null; yield return null; Check("they stepped off too", t.Out && !EuroAboard && Flat(t.Look.transform.position - You.transform.position).magnitude < 3);
            for (int stage = 1; stage <= 2; stage++)
            {
                var spot = dateSpots[Mathf.Min(stage - 1, dateSpots.Count - 1)]; yield return GoSee(spot.at); You.ResetAll(); You.Place(new Vector3(spot.at.x, 0, spot.at.z), spot.yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = spot.yaw; Rig.Pitch = 6; Rig.Snap(); yield return null; yield return null; var a = t.Look; Check("with you at " + spot.name, t.Out && Flat(a.transform.position - You.transform.position).magnitude < 4); Check("feet on the ground", Mathf.Abs(a.transform.position.y - DateFloor(a.transform.position)) < 0.15f); yield return Until2(() => jobButtonUp, 20); Check("the button's there", jobButtonUp); if (stage == 1) { Rig.Yaw = Quaternion.LookRotation(Flat(a.transform.position - You.transform.position) + Vector3.forward * 1e-4f).eulerAngles.y; Rig.Snap(); yield return snap("2826-beside-you", 0.3f); }
                StartCoroutine(stage == 1 ? DatePicture(t, spot.yaw) : DateKiss(t)); yield return new WaitForSeconds(stage == 1 ? 1.6f : 2.6f); yield return snap(stage == 1 ? "2827-the-picture" : "2828-the-kiss", 0.05f); yield return Until2(() => !dateScene, 60); Check(stage == 1 ? "picture taken" : "kissed", L.tripStage == stage + 1);
            }
            Check("a date that counts", t.B.dates == dates + 1 && L.tripDone.Contains("Florence")); Check("the camera's yours again", Rig.Mode == CameraRig.View.Overview);

            // ----- Two players.
            line = Abroad.Here.Line; link = null; Heard("H|Jess|Casual2_Female|2|4|3|1|0|0|1"); yield return GoSee(line.Stops[0].Track); yield return Until2(() => EuroReady, 120); for (int i = 0; i < 400 && euroDo[0].Stop != 0; i++) { euroTime += 1; yield return null; } L.tripWho = ""; EuroOn(0, 2, new Vector3(Town.TrainAisle, EuroRail.FloorY, 5.4f)); yield return null; var plan = Town.TrainPlans[2].Seats; seat = -1; int over = -1; yield return Until2(() => euroFolk.Count > 8, 40); for (int i = 0; i < plan.Count; i++) { euroSeat = i; if (!euroFolk.Exists(f => f.Car == 2 && f.Seat == i) && (over = EuroAcross()) >= 0) { seat = i; break; } } euroSeat = -1; if (seat < 0) { Check("seats for two", false); yield break; } EuroSit(seat); var q = plan[over].At + Vector3.up * Sim.SitLift;
            void Mate() { Heard("S|town|0|-500|0|0|1|sitdown|0|0|0|-1|0|0|0"); Heard("Y|" + Abroad.Here.Id + "|0|2|" + F(q.x) + "|" + F(q.y) + "|" + F(q.z) + "|" + F(plan[over].Yaw) + "|" + F(euroTime) + "|" + EuroHeading(line, 0) + "||1"); } for (int i = 0; i < 12; i++) { Mate(); yield return null; } Check("the other player sits across from you", MateAcross && (mate.transform.position - You.transform.position).magnitude < 2.2f); Face(); MateDinner(false, 2); Mate(); yield return snap("2829-two-players", 0.2f); euroTime += 6; for (int i = 0; i < 4; i++) { Mate(); yield return null; } Check("and stays there when the train moves", MateAcross && (mate.transform.position - You.transform.position).magnitude < 2.2f); DropMate();
            EuroOff(); L.tripWho = t.P.Id; L.tripStage = 3; Save.abroad = ""; var was = Abroad.Here; DateTick(0.1f); Check("home again", TripLove == null && t.Mode != 8); Save.abroad = was.Id; Note($"{PerfLog.UsedGb:0.00} GB used"); Note(bad == 0 ? "PASS" : "FAILED: " + bad);
        }
    }
}
