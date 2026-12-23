using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "harbor2" (shots 1190-1209): the Harbor sheds with their doors, inside Bayside
    /// Yachts and the yacht dial, each yacht in the slip, aboard the saloon, a party on deck at
    /// night, the sportfisher with charter clients out on the grounds, Harbor Fish Co. and
    /// Reel Deal Charters inside, and the Hustles page.
    public partial class Life
    {
        IEnumerator Harbor2Shots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            var log = new StringBuilder();
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.wanted = 0; Save.money = Mathf.Max(Save.money, 4000000);
            Save.day = 17; Save.minute = 11 * 60;
            Rig.Bounds = Town.CamBounds;
            foreach (var kv in Town.ShedDoors) log.AppendLine("shed " + kv.Key + " door " + kv.Value.door + " face " + kv.Value.face);
            foreach (var id in new[] { "yachts", "harborfish", "reeldeal" }) { var s = Town.Site(id); log.AppendLine(id + ": door " + (s != null ? s.Door.ToString() : "none") + " stand " + (s != null ? s.Stand.ToString() : "")); }

            // The sheds from the quay.
            var fishSite = Town.Site("harborfish"); var yachtSite = Town.Site("yachts"); var charterSite = Town.Site("reeldeal");
            You.Place(yachtSite.Stand + new Vector3(1.5f, 0, -1.5f), 20);
            Cam(new Vector3((fishSite.Door.x + yachtSite.Door.x) / 2, 3, fishSite.Door.z), 0, 18, 46);
            yield return snap("1190-harbor-sheds", 2.4f);

            // Bayside Yachts.
            EnterBiz("yachts");
            var showroom = bizRooms["yachts"];
            log.AppendLine("yachts stations: " + string.Join(", ", showroom.St.Keys));
            yield return snap("1191-bayside-inside", 2.6f);
            Rig.Mode = CameraRig.View.Overview; Rig.Focus = showroom.Center; Rig.Yaw = 0; Rig.Pitch = 52; Rig.Distance = 21; Rig.Snap();
            yield return snap("1192-bayside-above", 1.6f);
            Rig.EnterRoom(20);
            if (showroom.St.TryGetValue("yachts", out var desk)) You.Place(desk.Stand, 0);
            OpenYachtDial();
            yield return snap("1193-yacht-dial", 4.5f);
            Hud.Dial?.Close();
            Hud.Dial?.Preview(3);
            LeaveBiz();

            // Buy each yacht in turn and look at it in the slip.
            for (int k = 0; k < Yachts.Length; k++)
            {
                BuyYacht(k);
                Hud.CloseModal();
                var y = Yachts[k];
                var at = yachtCar.transform.position;
                You.Place(craftHome[yachtIndex].stand + new Vector3(0, 0, 3), 180);
                Cam(at + Vector3.up * 2, 230, 16, 8 + y.Len * y.Scale * 0.9f);
                yield return snap("119" + (4 + k) + "-slip-" + y.Name.Split(' ')[0].ToLowerInvariant(), 2.4f);
                log.AppendLine("moored " + y.Name + " at " + at + " length " + yachtCar.Length + " width " + yachtCar.Width);
            }
            // The marina dock from above with the superyacht and the sportfisher.
            BuySport();
            Cam(new Vector3(Town.MarinaDockX, 0, -735), 200, 40, 44);
            yield return snap("1198-marina-dock", 2.4f);

            // Aboard.
            EnterYacht();
            log.AppendLine("cabin stations: " + string.Join(", ", yachtRoom.St.Keys));
            yield return snap("1199-aboard-saloon", 2.6f);
            Rig.Mode = CameraRig.View.Overview; Rig.Focus = yachtRoom.Center; Rig.Yaw = 0; Rig.Pitch = 55; Rig.Distance = 21; Rig.Snap();
            yield return snap("1200-aboard-above", 1.6f);
            LeaveYacht();

            // A party on deck at night.
            Save.minute = 21 * 60 + 30;
            yield return new WaitForSeconds(1.0f);
            StartCoroutine(YachtParty());
            yield return new WaitForSecondsRealtime(2.2f);
            yield return snap("1201-yacht-party", 1.0f);
            yield return new WaitForSecondsRealtime(1.4f);
            yield return snap("1202-party-dial", 0.4f);
            float w = 0; while (partyOn && w < 12) { w += Time.unscaledDeltaTime; yield return null; }

            // A charter: clients aboard, out on the grounds.
            Save.minute = 9 * 60;
            yield return new WaitForSeconds(1.0f);
            StartCharter();
            yield return new WaitForSeconds(0.6f);
            Cam(sportCar.transform.position + Vector3.up * 1.5f, 220, 22, 12);
            yield return snap("1203-charter-aboard", 2.0f);
            sportCar.transform.position = new Vector3(FishingGrounds.x, Town.OceanY, FishingGrounds.z);
            sportCar.Stop();
            StartCoroutine(CharterFish());
            yield return new WaitForSecondsRealtime(1.2f);
            yield return snap("1204-charter-grounds", 0.4f);
            w = 0; while (charterStage == 2 && w < 30) { w += Time.unscaledDeltaTime; miniTapped = w > 1.2f; yield return null; }
            yield return snap("1205-charter-done", 1.0f);
            log.AppendLine("charter: stage " + charterStage + " fish " + charterFishCount + " kg " + charterKg);
            if (InCar) ExitCar();
            log.AppendLine("after landing: trips " + Save.charterTrips + " earned " + Save.charterEarned + " stage " + charterStage);

            // Harbor Fish Co. and Reel Deal inside.
            EnterBiz("harborfish");
            log.AppendLine("fish stations: " + string.Join(", ", bizRooms["harborfish"].St.Keys));
            yield return snap("1206-harbor-fish-inside", 2.6f);
            LeaveBiz();
            EnterBiz("reeldeal");
            log.AppendLine("charter stations: " + string.Join(", ", bizRooms["reeldeal"].St.Keys));
            yield return snap("1207-reel-deal-inside", 2.6f);
            LeaveBiz();

            hustlePage = HarborPage; OpenHustles();
            yield return snap("1208-hustles-harbor", 1.6f);
            Hud.CloseModal();
            File.WriteAllText(Path.Combine(folder, "harbor2-report.txt"), log.ToString());
        }
    }
}
