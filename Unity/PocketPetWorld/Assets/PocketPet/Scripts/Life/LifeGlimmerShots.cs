using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "glimmer" (shots 1130-1149): creator life. Spark Lab from the street and inside,
    /// the gear dial, the camera on the shop's photo set, the review card and the feed, the
    /// Creator studio at home with every piece of gear, a reel, a live stream with a chat ask
    /// and its recap, a golden hour photo on Main Street, and a brand deal call.
    public partial class Life
    {
        IEnumerator GlimmerShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            var log = new StringBuilder();
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.wanted = 0; Save.money = Mathf.Max(Save.money, 30000);
            Save.day = 15; Save.minute = 13 * 60;
            Save.glimOn = true; Save.glimFollowers = 180; Save.glimFit = OutfitKey();
            Rig.Bounds = Town.CamBounds;

            // Spark Lab from the sidewalk.
            You.Place(SparkStand + new Vector3(1.6f, 0, 1.2f), 200);
            Cam(SparkDoor + new Vector3(0, 2.2f, 0), 180, 14, 11);
            yield return snap("1130-spark-lab-street", 2.0f);

            // Inside.
            EnterSpark();
            log.AppendLine("spark lab stations: " + string.Join(", ", sparkLab.St.Keys));
            yield return snap("1131-spark-lab-inside", 2.4f);
            Rig.Mode = CameraRig.View.Overview; Rig.Focus = sparkLab.Center; Rig.Yaw = 0; Rig.Pitch = 50; Rig.Distance = 19; Rig.Snap();
            yield return snap("1132-spark-lab-above", 1.6f);
            Rig.EnterRoom(300);
            You.Place(sparkLab.St["counter"].Stand, 0);
            OpenGearShop();
            yield return snap("1133-gear-dial", 3.0f);
            Hud.CloseModal(); Hud.CloseMenu();

            // The shop's photo set: the viewfinder, then the shot.
            var set = sparkLab.St["set"];
            You.Place(new Vector3(set.Stand.x - 0.7f, 0, set.Stand.z + 0.9f), 270);
            shootFilter = 1;
            log.AppendLine("can shoot: " + (CanShoot() ?? "yes") + " (inCar " + InCar + ", sniping " + Sniping + ", shooting " + shooting + ", live " + live + ", gunfight " + Shooting + ")");
            StartShoot(false);
            log.AppendLine("after StartShoot: shooting " + shooting);
            ApplyPose(3);
            yield return snap("1134-viewfinder-shop", 1.6f);
            OpenPoses();
            yield return snap("1135-pose-dial", 1.6f);
            Hud.CloseMenu(); Hud.CloseModal();
            ApplyPose(2);
            Hud.Dial?.Close();
            float bw = 0; while (Hud.Busy && bw < 3) { bw += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSecondsRealtime(0.6f);
            log.AppendLine("busy before shutter " + Hud.Busy + ", shooting " + shooting);
            Shutter();
            yield return new WaitForSecondsRealtime(2.0f);
            yield return snap("1136-review", 1.0f);
            if (shotTex != null) File.WriteAllBytes(Path.Combine(folder, "1136-photo-taken.jpg"), shotTex.EncodeToJPG(90));
            int before = Save.glimFollowers;
            Hud.CloseModal();
            PostIt(false, PostBonuses(false));
            log.AppendLine("posted: followers " + before + " -> " + Save.glimFollowers + ", feed " + Save.glimFeed.Count + ", saved file " + File.Exists(Path.Combine(GlimDir, (Save.glimPosts - 1) + ".jpg")));
            EndShoot();
            LeaveSpark();

            // Home: a Creator studio with every piece of gear.
            Save.glimGear.Clear(); for (int i = 0; i < Gears.Length; i++) Save.glimGear.Add(i);
            int lot = 2;
            Save.wings[lot] = Home.CreatorKind; Home.SetWing(lot, Home.CreatorKind); Home.RebuildWalls(); HookStudio();
            log.AppendLine("studio set " + (studioSet != null) + ", desk " + (studioDesk != null));
            var c = Home.WingCenter(lot);
            You.Place(studioSet != null ? studioSet.Stand : c, studioSet != null ? studioSet.Face : 0);
            Cam(c + Vector3.up * 0.8f, 150, 52, 9);
            yield return snap("1137-studio-above", 2.2f);
            Cam(c + Vector3.up * 1.1f, 60, 18, 6.5f);
            yield return snap("1138-studio-low", 1.4f);

            // A reel in the studio.
            StartShoot(true);
            ApplyPose(1);
            yield return snap("1139-reel-ready", 1.4f);
            Shutter();
            yield return new WaitForSecondsRealtime(3.0f);
            yield return snap("1140-reel-recording", 0.1f);
            yield return new WaitForSecondsRealtime(5.0f);
            yield return snap("1141-reel-review", 0.8f);
            Hud.CloseModal();
            PostIt(true, PostBonuses(true));
            EndShoot();

            // Going live from the studio desk.
            if (studioDesk != null)
            {
                You.Place(studioDesk.Stand, studioDesk.Face);
                StartLive(studioDesk, true);
                yield return new WaitForSecondsRealtime(4.0f);
                log.AppendLine("live seated " + liveSeated + ", current " + (You.Current != null ? You.Current.Act.Name : "none"));
                yield return snap("1142-live", 1.2f);
                liveRoundT = LiveRoundSeconds;
                yield return new WaitForSecondsRealtime(0.8f);
                yield return snap("1143-live-ask", 1.2f);
                Hud.CloseMenu(); Hud.CloseModal();
                liveT = Mathf.Max(liveT, 20); livePeak = Mathf.Max(livePeak, 40); liveGifts += 35;
                EndLive(true);
                yield return snap("1144-live-recap", 1.4f);
                Hud.CloseModal();
            }

            // Golden hour on Main Street.
            Save.minute = 18 * 60 + 10;
            You.ResetAll();
            You.Place(new Vector3(10, 0, -66.6f), 0);
            Rig.Bounds = Town.CamBounds;
            shootFilter = 1;
            log.AppendLine("can shoot: " + (CanShoot() ?? "yes") + " (inCar " + InCar + ", sniping " + Sniping + ", shooting " + shooting + ", live " + live + ", gunfight " + Shooting + ")");
            StartShoot(false);
            log.AppendLine("after StartShoot: shooting " + shooting);
            ApplyPose(4);
            shootOrbit = 25;
            yield return snap("1145-golden-hour", 2.6f);
            Shutter();
            yield return new WaitForSecondsRealtime(2.0f);
            yield return snap("1146-golden-review", 1.0f);
            Hud.CloseModal();
            PostIt(false, PostBonuses(false));
            EndShoot();

            // A brand deal call, then the app with the feed.
            Save.glimDeal = -1; Save.glimDealsDone.Clear(); Save.glimFollowers = Mathf.Max(Save.glimFollowers, 900);
            OfferDeal();
            yield return snap("1147-deal-call", 1.2f);
            Save.glimDeal = 1; Save.glimDealDue = Save.day + 2;
            OpenGlimmer();
            yield return snap("1148-glimmer-app", 2.0f);
            Hud.CloseModal();
            OpenGearRack();
            yield return snap("1149-gear-rack", 2.6f);
            Hud.CloseMenu(); Hud.CloseModal();

            log.AppendLine("feed: " + string.Join(" / ", Save.glimFeed));
            File.WriteAllText(Path.Combine(folder, "glimmer-report.txt"), log.ToString());
        }

    }
}
