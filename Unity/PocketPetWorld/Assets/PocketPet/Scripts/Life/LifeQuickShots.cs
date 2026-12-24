using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "quick" (shots 1100-1121): the co-op part 2 build. The two new Side hustles pages,
    /// the flea market, the grooming table, a nail client at the kitchen table, a bartending order,
    /// toilet paper on both houses, and a pretend partner to prank: balloon, dial, their parked car
    /// and the joyride.
    public partial class Life
    {
        IEnumerator QuickShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            var log = new StringBuilder();
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.wanted = 0; Save.money = Mathf.Max(Save.money, 20000);
            Rig.Bounds = Town.CamBounds;

            // The hustle pages, set up with a bit of history.
            Save.day = 13; Save.minute = 11 * 60;   // a Saturday
            Save.dashOn = true; Save.dashRuns = 14; Save.dashTips = 96;
            Save.petOn = true; BuildGroomStation(); PetAsks(true);
            Save.nailsOn = true; Save.nailClients = 7; Save.nailStarSum = 31;
            Save.thriftKind.Clear(); Save.thriftPaid.Clear(); Save.thriftWorth.Clear(); Save.thriftListed.Clear();
            foreach (var (k, paid, worth, listed) in new[] { (1, 28, 160, 2), (5, 22, 210, 0), (3, 15, 95, 1), (9, 18, 140, 0) })
            { Save.thriftKind.Add(k); Save.thriftPaid.Add(paid); Save.thriftWorth.Add(worth); Save.thriftListed.Add(listed); }
            Save.thriftFlips = 5; Save.thriftProfit = 312;
            Save.barShifts = 3; Save.barTips = 188;
            hustlePage = QuickPage; OpenHustles();
            yield return snap("1100-quick-cash", 1.4f);
            hustlePage = FlipsPage; OpenHustles();
            yield return snap("1101-flips-shifts", 1.2f);
            Hud.CloseModal();
            ListThrift(1);
            yield return snap("1102-relove-listing", 1.0f);
            Hud.CloseModal();

            // Porchlight: what shops can send you on runs.
            var shops = DashShops();
            log.AppendLine("porchlight pickups: " + shops.Count);
            foreach (var s in shops) log.AppendLine("  " + s.name + " at " + s.at + " step ok " + Town.StepOk(s.at + new Vector3(0, 0, 1), s.at));
            for (int i = 0; i < Clients.Length; i++) log.AppendLine("  drop " + Clients[i].family + " at " + ClientDoor(i));

            // The flea market.
            ThriftTick(0);
            log.AppendLine("flea tables built: " + yardSales.Count);
            foreach (var f in FleaTables) log.AppendLine("  table " + f + " stand ok " + Town.StepOk(f + new Vector3(-1.55f, 0, 0.5f), f + new Vector3(-1.55f, 0, -0.5f)));
            You.Place(FleaTables[0] + new Vector3(-1.7f, 0, 0.3f), 90);
            Cam(FleaTables[0] + new Vector3(-0.5f, 1.0f, -2.6f), 60, 22, 7.5f);
            yield return snap("1103-flea-market", 2.0f);
            Cam(FleaTables[1] + new Vector3(0, 1.0f, 0), 270, 34, 6.5f);
            yield return snap("1104-flea-table", 1.2f);

            // The grooming table with today's dog waiting.
            GroomPupTick();
            log.AppendLine("groom dog waiting: " + (groomPup != null ? groomPup.DogName : "none"));
            You.Place(GroomAt + new Vector3(0, 0, -0.85f), 0);
            Cam(GroomAt + new Vector3(0, 0.8f, 0), 200, 26, 5.5f);
            yield return snap("1105-grooming-table", 1.8f);
            Cam(GroomAt + new Vector3(0, 0.8f, 0), 330, 34, 9f);
            yield return snap("1106-grooming-yard", 1.0f);

            // A nail client at the kitchen table, with the tray out.
            SpawnNailClient();
            var chairs = seats["dinner"];
            nailClient.transform.SetPositionAndRotation(new Vector3(chairs[1].Seat.x, Mathf.Max(0, chairs[1].SeatHeight - 0.05f), chairs[1].Seat.z), Quaternion.Euler(0, chairs[1].SeatYaw, 0));
            nailClient.Freeze("sitdown");
            var tray = NailProps(true);
            PaintProps(tray, Polish[2].hex);
            You.ResetAll();
            You.Enqueue(chairs[0], new Act { Name = "Do nails", Minutes = 600, Pose = Pose.Sit, Anim = "pickup" });
            for (int i = 0; i < 90 && !You.Sitting; i++) yield return null;
            log.AppendLine("nail tech sitting: " + You.Sitting);
            Cam(new Vector3(10, 0.9f, 1.6f), 90, 38, 3.6f);
            yield return snap("1107-nail-client", 1.8f);
            var items = new System.Collections.Generic.List<RadialDial.Item>();
            foreach (var p in Polish) items.Add(new RadialDial.Item { Label = p.name, Swatch = Shapes.Hex(p.hex), Pick = () => { } });
            Hud.OpenDial("Pick the polish", items, new RadialDial.Options { Icon = "nail-polish", Text = nailWho + ": \"Lilac, please! Glossy.\"" });
            yield return snap("1108-polish-dial", 1.0f);
            Hud.CloseModal();
            You.ResetAll();
            Destroy(tray);
            ClearNailClient();

            // Behind the bar at Club Nova.
            Save.minute = 22 * 60;
            if (Club != null)
            {
                EnterClub();
                You.Place(Club.O + new Vector3(1.8f, 0, 10.5f), 90);
                var guest = Avatar.Spawn(transform, Avatar.Bodies[3].model, 2, 3, 4, 1, "Jess");
                guest.transform.SetPositionAndRotation(Club.O + new Vector3(4.35f, 0, 10.5f), Quaternion.Euler(0, 270, 0));
                guest.Play("idle", false, true);
                Cam(Club.O + new Vector3(3.0f, 1.2f, 10.5f), 250, 24, 5f);
                yield return snap("1109-bartending", 2.0f);
                var pours = new System.Collections.Generic.List<RadialDial.Item>();
                foreach (var p in Pours) pours.Add(new RadialDial.Item { Label = p.name, Icon = p.icon, Pick = () => { } });
                pours.Add(new RadialDial.Item { Label = "End shift", Icon = "crescent-moon", Tint = Hud.Coral, Pick = () => { } });
                Hud.OpenDial("Mojito  ·  3 of 8", pours, new RadialDial.Options { Icon = "cup-with-straw", Text = "Jess: \"Mojito, please!\"\nMojito = rum + mint + lemon + soda\nIn the glass: rum" });
                yield return snap("1110-bar-order", 1.0f);
                Hud.CloseModal();
                Destroy(guest.gameObject);
                LeaveClub();
            }

            // A pretend partner, fed the lines their phone would send.
            Save.minute = 21 * 60;
            link = null;
            Heard("H|Jess|Casual2_Female|2|4|3|1|0|0|1|1");
            Hop(new Vector3(-30, 0, -12.1f), 90);
            Heard("S|town|-27.5|0|-12.6|90|0|idle|0|0|1|-1|0|0|0");
            for (int i = 0; i < 20; i++) { MateTick(); yield return null; }
            You.transform.rotation = Quaternion.LookRotation(mate.transform.position - You.transform.position);
            Hud.OpenDial("Prank " + MateName, PrankDialItems(), new RadialDial.Options { Icon = "face-with-tears-of-joy", Text = "Pranks play on both phones. Nothing breaks, nobody gets hurt, and a stolen car always comes back." });
            yield return snap("1111-prank-dial", 1.2f);
            Hud.CloseModal();
            StartCoroutine(BalloonFlight(You.Head + You.transform.forward * 0.3f, mate.transform, true));
            Cam(new Vector3(-28.8f, 1.4f, -12.3f), 0, 14, 5.5f);
            yield return Wait(0.3f);
            yield return snap("1112-water-balloon", 0.05f);

            // Their car, parked on Maple Lane: walk up, hot-wire it, drive off.
            Heard("C|0|-22|-10.4|90");
            log.AppendLine("their parked car: " + (mateParked != null ? mateParked.Spec.Full + " at " + mateParked.transform.position : "none"));
            if (mateParked != null)
            {
                Cam(mateParked.transform.position + Vector3.up, 160, 22, 7f);
                yield return snap("1113-their-car", 1.4f);
                StartJoyride();
                log.AppendLine("joyride: in car " + InCar + ", MyCar is theirs " + (MyCar == mateParked) + ", state line " + StateLine());
                for (int i = 0; i < 40; i++) yield return null;
                yield return snap("1114-joyride", 1.2f);
                ExitCar();
                log.AppendLine("after: in car " + InCar + ", their car cleared " + (mateParked == null) + ", own car back " + (MyCar != null && !riding));
            }

            // What a stolen car looks like from the other side.
            if (MyCar != null)
            {
                PrankHeard(new[] { "R", "stolen" });
                log.AppendLine("my car stolen: hidden " + !MyCar.gameObject.activeSelf);
                yield return snap("1115-car-gone", 1.4f);
                PrankHeard(new[] { "R", "back", "-20", "-10.4", "90", Uri.EscapeDataString("Maple Lane") });
                log.AppendLine("my car back at " + MyCar.transform.position + " active " + MyCar.gameObject.activeSelf);
            }

            // Toilet paper: on their cottage (from you) and on your own house (from them).
            tpTheirs = BuildTp("cottage", 1f); tpTheirsAt = "cottage";
            You.Place(Town.CottageStand + new Vector3(2, 0, -4), 0);
            Cam(new Vector3(-40, 2.2f, 192), 0, 16, 13f);
            yield return snap("1116-tp-cottage", 2.0f);
            PrankHeard(new[] { "R", "tp", "home", "1" });
            DropMate();
            You.Place(Home.FrontDoor + new Vector3(1.5f, 0, -5), 0);
            Cam(new Vector3(6, 1.8f, -1), 0, 18, 12f);
            yield return snap("1117-tp-home", 2.0f);
            Save.tpAt = ""; LoadTp();

            log.AppendLine("pranks pulled " + Save.pranks);
            File.WriteAllText(Path.Combine(folder, "quick-report.txt"), log.ToString());
        }
    }
}
