using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "design" (shots 1160-1185): Nest & Nook and Thread & Hem from Main Street and
    /// inside, a design client's brief, each dial of the job, the finished room picture, the
    /// portfolio, the Hustles page, an event brief and its dials, the set-up venues in Maple Park
    /// and on the beach, a problem dial during the party and the recap.
    public partial class Life
    {
        IEnumerator DesignShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            var log = new StringBuilder();
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.wanted = 0; Save.money = Mathf.Max(Save.money, 30000);
            Save.day = 16; Save.minute = 11 * 60;
            Rig.Bounds = Town.CamBounds;

            // The two shop fronts.
            var nest = Town.Site("nestnook"); var thread = Town.Site("threadhem");
            log.AppendLine("nest door " + nest.Door + " stand " + nest.Stand + ", thread door " + thread.Door + " stand " + thread.Stand);
            You.Place(nest.Stand + new Vector3(1.4f, 0, -1.0f), 20);
            Cam(nest.Door + new Vector3(0, 2.6f, 0), 0, 12, 12);
            yield return snap("1160-nest-nook-street", 2.0f);
            Cam(nest.Door + new Vector3(0, 1.6f, 0.8f), 0, 6, 4.5f);
            yield return snap("1161-nest-nook-window", 1.4f);

            // Inside Nest & Nook.
            EnterBiz("nestnook");
            var room = bizRooms["nestnook"];
            log.AppendLine("nest stations: " + string.Join(", ", room.St.Keys));
            yield return snap("1162-nest-nook-inside", 2.4f);
            Rig.Mode = CameraRig.View.Overview; Rig.Focus = room.Center; Rig.Yaw = 0; Rig.Pitch = 52; Rig.Distance = 21; Rig.Snap();
            yield return snap("1163-nest-nook-above", 1.6f);
            Rig.EnterRoom(330);
            yield return snap("1164-nest-nook-vignettes", 1.6f);

            // Join and take a client at the desk.
            Save.designOn = true;
            if (room.St.TryGetValue("design", out var desk)) You.Place(desk.Stand, 180);
            OfferGig(false);
            yield return snap("1165-client-brief", 3.0f);
            Hud.CloseModal();
            var g = MakeGig(false);
            dzPlan = new DzPlan { Gig = g };
            DzStyleDial();
            yield return snap("1166-style-dial", 1.6f);
            Hud.Dial?.Close();
            dzPlan.Style = g.Wish;
            DzPaintDial();
            yield return snap("1167-paint-dial", 1.6f);
            Hud.Dial?.Close();
            dzPlan.Paint = Mathf.Max(0, Array.FindIndex(DzPaints, x => x.hex == DzStyles[g.Wish].Paints[0])); dzPlan.Spent += 180;
            DzPieceDial();
            yield return snap("1168-piece-dial", 3.2f);
            Hud.Dial?.Close();
            dzPlan.Piece = 0; dzPlan.Spent += DzRooms[g.Room].Pieces[0].Price;
            DzRugDial();
            yield return snap("1169-rug-dial", 1.4f);
            Hud.Dial?.Close();
            dzPlan.Rug = 1; dzPlan.Spent += 300;
            DzAccentDial();
            yield return snap("1170-accent-dial", 3.2f);
            Hud.Dial?.Close();
            dzPlan.Accent = 0; dzPlan.Spent += DzAccents[0].Price;
            DzLightDial();
            yield return snap("1171-light-dial", 1.4f);
            Hud.Dial?.Close();
            dzPlan.Light = 0; dzPlan.Spent += 220;
            int earned = Save.designEarned;
            yield return DzReveal();
            yield return snap("1172-finished-room", 3.4f);
            log.AppendLine("job 1: room " + DzRooms[g.Room].Name + " wish " + DzStyles[g.Wish].Name + " paid $" + (Save.designEarned - earned) + ", stars x2 " + Save.designStarsX2);
            Hud.CloseModal();
            // Two more rooms of other kinds so the portfolio fills.
            for (int k = 0; k < 4; k++)
            {
                var g2 = MakeGig(true); g2.Room = (g.Room + 1 + k) % DzRooms.Length;
                dzPlan = new DzPlan { Gig = g2, Style = (g2.Wish + k) % DzStyles.Length, Paint = k * 3 % DzPaints.Length, Piece = k % 4, Rug = k % DzRugs.Length, Accent = (k + 3) % DzAccents.Length, Light = k % DzLights.Length, Spent = 2000 };
                yield return DzReveal();
                if (k == 1) yield return snap("1173-finished-room-2", 3.4f);
                if (k == 3) yield return snap("1174-finished-room-3", 3.4f);
                Hud.CloseModal();
            }
            OpenPortfolio();
            yield return snap("1175-portfolio", 4.0f);
            Hud.CloseModal();
            hustlePage = DesignPage; OpenHustles();
            yield return snap("1176-hustles-design", 1.6f);
            Hud.CloseModal();

            // Event brief and its dials.
            OfferEvent();
            yield return snap("1177-event-brief", 3.0f);
            Hud.CloseModal();
            Save.designEventFee = 2400;
            EventVenueDial(2);
            yield return snap("1178-venue-dial", 1.4f);
            Hud.Dial?.Close();
            EventDecorDial(2, 0, 1);
            yield return snap("1179-decor-dial", 3.2f);
            Hud.Dial?.Close();
            LeaveBiz();

            // Thread & Hem.
            You.Place(thread.Stand + new Vector3(-1.4f, 0, 1.0f), 200);
            Cam(thread.Door + new Vector3(0, 2.6f, 0), 180, 12, 12);
            yield return snap("1180-thread-hem-street", 1.8f);
            EnterBiz("threadhem");
            var bout = bizRooms["threadhem"];
            log.AppendLine("thread stations: " + string.Join(", ", bout.St.Keys));
            yield return snap("1181-thread-hem-inside", 2.4f);
            Rig.Mode = CameraRig.View.Overview; Rig.Focus = bout.Center; Rig.Yaw = 0; Rig.Pitch = 52; Rig.Distance = 21; Rig.Snap();
            yield return snap("1182-thread-hem-above", 1.6f);
            LeaveBiz();

            // The beach venue set up (a wedding), from above.
            Save.designJobs = Mathf.Max(Save.designJobs, 10);
            Save.designEvent = 3; Save.designEventVenue = 1; Save.designEventTheme = 1; Save.designEventDecor = 1; Save.designEventFood = 0; Save.designEventMusic = 1; Save.designEventWish = 1; Save.designEventFee = 4800;
            Save.designEventDay = Save.day; Save.minute = 16 * 60 + 40;
            BuildEvent();
            var bv = DzVenues[1];
            You.Place(bv.At + Quaternion.Euler(0, bv.Yaw, 0) * new Vector3(0, 0, -7.4f), bv.Yaw);
            Cam(bv.At + Vector3.up, bv.Yaw + 25, 30, 22);
            yield return snap("1183-beach-wedding", 3.0f);
            ClearEvent();

            // Maple Park: a company party with a DJ and string lights, run start to finish.
            Save.designEvent = 2; Save.designEventVenue = 0; Save.designEventTheme = 5; Save.designEventDecor = 2; Save.designEventFood = 1; Save.designEventMusic = 0; Save.designEventWish = 5; Save.designEventFee = 2400;
            BuildEvent();
            var pv = DzVenues[0];
            You.Place(pv.At + new Vector3(0, 0, -7.4f), 0);
            Cam(pv.At + Vector3.up, 25, 30, 22);
            yield return snap("1184-park-party", 3.0f);
            int evEarned = Save.designEventEarned;
            StartCoroutine(RunEvent());
            yield return new WaitForSecondsRealtime(3.6f);
            yield return snap("1185-party-problem", 0.4f);
            float wait = 0;
            while (dzEventRunning && wait < 25) { wait += Time.unscaledDeltaTime; if (wait > 9) miniTapped = true; yield return null; }
            yield return snap("1186-party-recap", 1.4f);
            log.AppendLine("party paid $" + (Save.designEventEarned - evEarned) + ", events " + Save.designEvents + ", still running " + dzEventRunning);
            Hud.CloseModal();
            ClearEvent();

            File.WriteAllText(Path.Combine(folder, "design-report.txt"), log.ToString());
        }
    }
}
