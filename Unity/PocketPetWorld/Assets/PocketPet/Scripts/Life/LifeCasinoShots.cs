using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "casino" (shots 1250-1264): the Golden Ace from the street and at night, the
    /// floor inside and from above, the slots, a blackjack hand, the roulette bet dial and the
    /// wheel, the cage, the high-roller dial, and the Hustles page with all sixteen tabs.
    public partial class Life
    {
        IEnumerator CasinoShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            var log = new StringBuilder();
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.wanted = 0; Save.heat = 0; Save.money = Mathf.Max(Save.money, 6000000); Save.dirty = Mathf.Max(Save.dirty, 80000);
            Save.day = 22; Save.minute = 15 * 60;
            Rig.Bounds = Town.CamBounds;
            var s = Town.Site("casino");
            log.AppendLine("casino door " + s?.Door + " stand " + s?.Stand + " face " + s?.Face);
            if (s == null || s.Door == Vector3.zero) { log.AppendLine("casino: NO DOOR"); File.WriteAllText(Path.Combine(folder, "casino-report.txt"), log.ToString()); yield break; }
            You.Place(s.Stand, s.Face);
            Cam(s.Door + new Vector3(0, 8, 0), s.Face + 180, 14, 64);
            yield return snap("1250-golden-ace-street", 3.0f);
            Cam(s.Door + new Vector3(0, 3, 0), s.Face + 160, 10, 26);
            yield return snap("1251-golden-ace-entrance", 1.8f);
            Save.minute = 21 * 60 + 30;
            Cam(s.Door + new Vector3(0, 14, 0), s.Face + 200, 12, 80);
            yield return snap("1252-golden-ace-night", 3.0f);
            Save.minute = 15 * 60;

            EnterBiz("casino");
            var room = bizRooms["casino"];
            log.AppendLine("casino stations: " + string.Join(", ", room.St.Keys) + " size " + room.W + "x" + room.D);
            yield return snap("1253-casino-floor", 2.8f);
            Rig.Mode = CameraRig.View.Overview; Rig.Focus = room.Center; Rig.Yaw = 0; Rig.Pitch = 58; Rig.Distance = 30; Rig.Snap();
            yield return snap("1254-casino-above", 1.6f);
            Rig.EnterRoom(40);

            if (room.St.TryGetValue("slots", out var sl)) You.Place(sl.Stand, sl.Face);
            OpenSlots();
            yield return snap("1255-slots", 1.4f);
            long before = Save.casinoWon;
            yield return SpinSlots();
            yield return snap("1256-slots-jackpot", 0.8f);
            Hud.CloseModal();
            log.AppendLine("slots won " + (Save.casinoWon - before));

            if (room.St.TryGetValue("blackjack", out var bj)) You.Place(bj.Stand, bj.Face);
            OpenBlackjack(false);
            yield return snap("1257-blackjack-table", 1.2f);
            BjDeal();
            yield return snap("1258-blackjack-hand", 1.2f);
            Hud.CloseModal();
            bjInHand = false;

            if (room.St.TryGetValue("roulette", out var rou)) You.Place(rou.Stand, rou.Face);
            RouletteDial();
            yield return snap("1259-roulette-dial", 3.5f);
            Hud.Dial?.Close();
            var spin = StartCoroutine(SpinRoulette(5, 100));
            yield return snap("1260-roulette-wheel", 2.0f);
            float w = 0; while (rouletteSpinning && w < 10) { w += Time.unscaledDeltaTime; yield return null; }
            log.AppendLine("roulette won so far " + Save.casinoWon);

            if (room.St.TryGetValue("cashier", out var cage)) You.Place(cage.Stand, cage.Face);
            WashDial();
            yield return snap("1261-cage-dial", 3.5f);
            Hud.Dial?.Close();
            int dirty = Save.dirty, money = Save.money;
            Save.dirty -= 20000; Save.casinoWashed += 20000; Earn(17000, "Casino winnings");
            log.AppendLine("wash: dirty " + dirty + " -> " + Save.dirty + ", money " + money + " -> " + Save.money);

            BuyBiz("casino"); Hud.CloseModal();
            if (room.St.TryGetValue("vip", out var vip)) You.Place(vip.Stand, vip.Face);
            WhaleDial();
            yield return snap("1262-high-roller-dial", 3.5f);
            Hud.Dial?.Close();
            int m0 = Save.money;
            yield return WhaleNight();
            log.AppendLine("whale net " + (Save.money - m0));
            LeaveBiz();

            hustlePage = CasinoPage; OpenHustles();
            yield return snap("1263-hustles-casino", 1.6f);
            Hud.CloseModal();
            File.WriteAllText(Path.Combine(folder, "casino-report.txt"), log.ToString());
        }
    }
}
