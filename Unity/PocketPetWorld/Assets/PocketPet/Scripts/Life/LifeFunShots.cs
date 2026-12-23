using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "fun2" (shots 1210-1226): buying Pinline Lanes and its three extras, the
    /// Silver Screen Cinema from the street and inside, the film dial, watching a movie, the
    /// food truck dials, each truck parked at its spot, a rush at the window, and the Hustles page.
    public partial class Life
    {
        IEnumerator FunShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            var log = new StringBuilder();
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.wanted = 0; Save.money = Mathf.Max(Save.money, 3000000);
            Save.day = 19; Save.minute = 12 * 60;
            Rig.Bounds = Town.CamBounds;

            // Pinline Lanes: buy it and add all three extras.
            var bowlSite = Town.Site("pinline");
            log.AppendLine("pinline site door " + bowlSite?.Door + " stand " + bowlSite?.Stand);
            You.Place(Town.BowlStand, 180);
            BuyBiz("pinline");
            yield return snap("1210-pinline-bought", 1.8f);
            Hud.CloseModal();
            EnterBowl();
            BowlUpDial();
            yield return snap("1211-pinline-upgrade-dial", 4.0f);
            Hud.Dial?.Close();
            for (int k = 0; k < BowlUps.Length; k++) if ((Save.bowlUps & (1 << k)) == 0) { PayBusiness(BowlUps[k].Price, BowlUps[k].Name); Save.bowlUps |= 1 << k; PlaceBowlUp(k); }
            Rig.Mode = CameraRig.View.Overview; Rig.Focus = Bowl.Center + new Vector3(6, 0, -2); Rig.Yaw = 0; Rig.Pitch = 50; Rig.Distance = 18; Rig.Snap();
            yield return snap("1212-pinline-extras-above", 2.0f);
            Rig.EnterRoom(80);
            yield return snap("1213-pinline-extras-inside", 2.0f);
            log.AppendLine("pinline lift " + FunLift(E.Get("pinline"), Ceo.Def("pinline")).ToString("0.00"));
            LeaveBowl();

            // The cinema on Pinecrest's Main Street.
            var cin = Town.Site("cinema");
            log.AppendLine("cinema site door " + cin?.Door + " stand " + cin?.Stand + " face " + cin?.Face);
            if (cin != null && cin.Door != Vector3.zero)
            {
                You.Place(cin.Stand, cin.Face);
                Cam(cin.Door + Vector3.up * 4, cin.Face + 180, 14, 22);
                yield return snap("1214-cinema-street", 2.4f);
                EnterBiz("cinema");
                var room = bizRooms["cinema"];
                log.AppendLine("cinema stations: " + string.Join(", ", room.St.Keys));
                yield return snap("1215-cinema-inside", 2.6f);
                Rig.Mode = CameraRig.View.Overview; Rig.Focus = room.Center; Rig.Yaw = 0; Rig.Pitch = 55; Rig.Distance = 21; Rig.Snap();
                yield return snap("1216-cinema-above", 1.6f);
                Rig.EnterRoom(0);
                BuyBiz("cinema"); Hud.CloseModal();
                FilmDial();
                yield return snap("1217-film-dial", 4.0f);
                Hud.Dial?.Close();
                Save.cinemaFilm = 4; Save.cinemaSince = Save.day; TintScreen();
                if (room.St.TryGetValue("seats", out var seats)) { You.Place(seats.Seat, 0); }
                Rig.Mode = CameraRig.View.Overview; Rig.Focus = room.Center + new Vector3(0, 1.6f, 3); Rig.Yaw = 0; Rig.Pitch = 8; Rig.Distance = 9; Rig.Snap();
                yield return snap("1218-watching-a-movie", 3.0f);
                log.AppendLine("cinema lift " + FunLift(E.Get("cinema"), Ceo.Def("cinema")).ToString("0.00"));
                LeaveBiz();
            }
            else log.AppendLine("cinema: NO DOOR");

            // Food trucks.
            OpenTruckBuy();
            yield return snap("1219-truck-spot-dial", 3.5f);
            Hud.Dial?.Close();
            pickSpot = 0; TruckMenuDial(-1, false);
            yield return snap("1220-truck-menu-dial", 3.5f);
            Hud.Dial?.Close();
            pickMenu = 0; TruckWrapDial();
            yield return snap("1221-truck-wrap-dial", 4.5f);
            Hud.Dial?.Close();
            var spots = Spots();
            for (int i = 0; i < spots.Length; i++)
            {
                Save.trucks.Add(i + "," + (i * 2 % TruckMenus.Length) + "," + (i % TruckWraps.Length));
                PlaceTruck(Save.trucks.Count - 1);
                var at = truckStands[Save.trucks.Count - 1];
                log.AppendLine("truck " + i + " " + spots[i].Name + " near " + spots[i].Near + " placed " + at + " dist " + (at - spots[i].Near).magnitude.ToString("0.0"));
                You.Place(at + new Vector3(-0.8f, 0, -1.6f), 0);
                Cam(at + new Vector3(0, 1.5f, 0), 200, 18, 14);
                yield return snap("122" + (2 + i) + "-truck-" + spots[i].Name.Split(' ')[0].ToLowerInvariant(), 2.4f);
            }
            int before = Save.truckEarned;
            var run = StartCoroutine(WorkWindow(0));
            float w = 0; while (windowTruck >= 0 && w < 30) { w += Time.unscaledDeltaTime; miniTapped = w % 1.2f > 0.6f; yield return null; }
            log.AppendLine("window rush earned " + (Save.truckEarned - before));
            TruckNewDay();
            log.AppendLine("trucks day earned total " + Save.truckEarned);
            yield return snap("1226-truck-rush-done", 0.6f);

            hustlePage = FunPage; OpenHustles();
            yield return snap("1227-hustles-fun", 1.6f);
            Hud.CloseModal();
            File.WriteAllText(Path.Combine(folder, "fun2-report.txt"), log.ToString());
        }
    }
}
