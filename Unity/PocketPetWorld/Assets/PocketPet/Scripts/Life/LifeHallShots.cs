using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace PocketPet
{
    /// Screenshots and a walk-through of the new terminal and the Summit Hotel (OnlyShots "hall",
    /// 850-879). hall-report.txt says whether each thing you can do there really worked.
    public partial class Life
    {
        IEnumerator HallShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            void Mine(float yaw, float pitch) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = 5; Rig.Snap(); }
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "hall-report.txt"), log.ToString()); }
            string Mem() => (Profiler.GetTotalAllocatedMemoryLong() / 1048576) + " MB in use, " + (Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576) + " MB graphics";
            void Check(string what, bool ok) => Note((ok ? "ok    " : "FAIL  ") + what);
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.minute = 13 * 60; Save.money = Mathf.Max(Save.money, 20000);
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            float farWas = Rig.Cam.farClipPlane, fogA = RenderSettings.fogStartDistance, fogB = RenderSettings.fogEndDistance;
            void Far(float far, float f0, float f1) { Rig.Cam.farClipPlane = far; RenderSettings.fogStartDistance = f0; RenderSettings.fogEndDistance = f1; }

            // From outside.
            Note("before the terminal is built: " + Mem());
            Rig.Bounds = new Rect(-3000, -3000, 6000, 6000); Rig.MaxDistanceOverride = 900;
            You.Place(Town.TerminalStand + new Vector3(0, 0, -20), 0);
            float slow = 0, clock = 0;
            while ((airHall == null || airHall.Unfinished) && clock < 40) { clock += Time.unscaledDeltaTime; slow = Mathf.Max(slow, Time.unscaledDeltaTime); yield return null; }
            Check("terminal put itself together in " + clock.ToString("0.0") + " s, longest pause " + (slow * 1000).ToString("0") + " ms", airHall != null && !airHall.Unfinished);
            Note("after: " + Mem());
            Far(2200, 900, 2000);
            Cam(new Vector3(300, 10, 690), 25, 26, 230); yield return snap("850-tent-roof", 4f);
            Cam(new Vector3(300, 14, 700), 90, 12, 150); yield return snap("851-tent-roof-side", 2.5f);
            Cam(new Vector3(297, 12, 596), 20, 10, 80); yield return snap("852-hotel-and-peaks", 2.5f);
            Save.minute = 21 * 60; Cam(new Vector3(300, 12, 680), 30, 16, 190); yield return snap("853-tent-at-night", 5f);
            Save.minute = 13 * 60; Far(farWas, fogA, fogB); Rig.MaxDistanceOverride = 0;

            IEnumerator Use(Thing t, int act = 0)
            {
                You.ResetAll(); You.Enqueue(t, t.Acts[act]);
                float w = 0; while (You.Current != null && w < 45) { w += Time.deltaTime; yield return null; }
                if (w >= 45) Note("  never finished: " + t.Title + ", stuck at " + (You.transform.position - (Hall.In != null ? Hall.In.O : Vector3.zero)));
                You.ResetAll();
            }
            IEnumerator Ride(bool up)
            {
                var e = airHome.Escalators.Find(x => x.Up == up);
                You.ResetAll(); You.WalkTo(new Vector3(e.From.x, 0, e.From.z));
                float w = 0; while (!garageRide && w < 45) { w += Time.deltaTime; yield return null; }
                yield return new WaitForSeconds(1.6f); Mine(up ? 0 : 180, 12);
                yield return snap(up ? "857-escalator-up" : "862-escalator-down", 0.6f);
                w = 0; while (garageRide && w < 20) { w += Time.deltaTime; yield return null; }
                Check((up ? "escalator up" : "escalator down") + ", feet at " + Hall.FootY.ToString("0.0"), !garageRide && Mathf.Abs(Hall.FootY - (up ? Workplace.UpY : 0)) < 0.1f);
            }

            // Inside, the way you'd see it.
            terminalOut = null;
            EnterTerminal(airHome, airHome.Entry, 0);
            Mine(0, 4); yield return snap("854-walking-in", 3f);
            You.Place(airHome.O + new Vector3(38, 0, 12), 0); Mine(0, -8); yield return snap("855-great-hall", 2.5f);
            You.Place(airHome.O + new Vector3(38, 0, 40), 0); Mine(0, -12); yield return snap("856-flight-board", 4f);
            You.Place(airHome.O + new Vector3(24, 0, 11), 0);
            yield return Ride(true);
            You.Place(airHome.O + new Vector3(17, 0, 24), 0); Mine(60, 14); yield return snap("858-from-the-balcony", 2.5f);
            yield return Use(airHome.Desks[0]);
            yield return snap("859-check-in-desk", 0.5f); Hud.CloseModal();
            TicketMenu(); yield return snap("860-flip-board-mid-flip", 0.35f); yield return snap("861-flip-board", 2f); Hud.CloseModal();
            BuyTicket("italy", 1); CheckInNow(); Hud.CloseModal();
            Check("ticket bought and checked in, gate A" + (Save.ticketGate + 1), Save.checkedIn);
            You.Place(airHome.O + new Vector3(18, 0, 29), 0);
            yield return Ride(false);
            yield return Use(airHome.HallGarden); Mine(20, 6); yield return snap("863-garden", 1f);
            yield return Use(airHome.HallCafe); Mine(0, 8); yield return snap("864-coffee", 0.5f);
            yield return Use(airHome.BagBelts[1]); Mine(270, 12); yield return snap("865-baggage", 0.5f);
            You.Place(airHome.S + new Vector3(36, 0, 14), 0); Mine(0, 6); yield return snap("866-security", 2.5f);
            Save.cleared = true;
            You.Place(airHome.AirsideIn, 0); Mine(0, 4); yield return snap("867-airside", 2.5f);
            yield return new WaitForSeconds(1);
            Check("past security and still there", (You.transform.position - airHome.AirsideIn).magnitude < 3);

            // The valet, both ways.
            You.Place(airHome.O + new Vector3(24, 0, 11), 0);
            yield return Ride(true);
            MyCar.Stop(); MyCar.transform.SetPositionAndRotation(PocketPet.Town.ValetSpot(-1).at, Quaternion.identity);
            yield return Use(airHome.ValetDoors[0]);
            float s = 0; while (!InCar && s < 8) { s += Time.deltaTime; yield return null; }
            Check("valet brought the car, at " + MyCar.transform.position, InCar && MyCar.transform.position.y > 5);
            yield return snap("868-valet-returns", 1.5f);
            ExitCar(); yield return new WaitForSeconds(1);
            Check("getting out on the deck goes to the Departures level", Hall.In == airHall && Hall.FootY > 6);
            Mine(You.transform.eulerAngles.y, 8); yield return snap("869-in-from-the-deck", 1.5f);
            LeaveTerminal();

            // The hotel.
            EnterSummit(); Mine(0, 8); yield return snap("870-hotel-lobby", 3f);
            int cash = Mathf.RoundToInt(Save.money);
            yield return Use(summit.St["desk"]);
            Check("room booked, paid $" + (cash - Mathf.RoundToInt(Save.money)), SummitGuest);
            SummitDial(summit); yield return snap("871-elevator-dial", 1f); Hud.CloseModal();
            yield return SummitRide(summit, 1);
            Check("elevator to the room", summit.SummitZone(You.transform.position) == 1);
            You.Place(summit.O + new Vector3(24.5f, 0, 9), 180); Mine(180, 6); yield return snap("872-room-over-the-runways", 9f);
            Mine(60, 14); yield return snap("873-room-bed", 1f);
            yield return SummitRide(summit, 2);
            Check("elevator to the pool", summit.SummitZone(You.transform.position) == 2);
            You.Place(summit.O + new Vector3(36, 0, 12), 140); Mine(140, 12); yield return snap("874-rooftop-pool", 2f);
            var pool = summit.St["pool"]; You.ResetAll(); You.Enqueue(pool, pool.Acts[0]); Rig.Yaw = 200;
            yield return snap("875-in-the-pool", 7f); You.ResetAll();
            LeaveSummit(); yield return snap("876-outside-the-hotel", 2f);
            Check("back outside by the hotel door", Hall.In == null && (You.transform.position - PocketPet.Town.HotelStand).magnitude < 3);

            // Gone when you've gone.
            Note("everything loaded: " + Mem());
            You.Place(new Vector3(0, 0, -60), 0);
            clock = 0; while (airHall != null && clock < 40) { clock += Time.deltaTime; yield return null; }
            yield return Resources.UnloadUnusedAssets();
            Check("terminal and hotel cleared away after driving off", airHall == null && summit == null);
            Note("after: " + Mem());
        }
    }
}
