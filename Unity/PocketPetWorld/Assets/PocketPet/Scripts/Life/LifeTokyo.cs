using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What moves in Tokyo: the lift up the orange tower and the pictures on the big screens.
    public partial class Life
    {
        TowerLift tokyoLift; readonly List<GameObject[]> tokyoAds = new List<GameObject[]>(); int tokyoAd = -1;

        static Vector3 TokyoLiftGate(bool up) => Tokyo.TowerFoot + new Vector3(0, up ? Tokyo.TowerDeck : 0, up ? -4 : -3.6f);

        void TokyoTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "tokyo" || !land.Built || land.Root == null) { if (tokyoNight != null || tokyoCrowd.Count > 0) TokyoNightEnd(); if (tokyoLift != null) { Rooftops.Decks.Remove(tokyoLift.Floor); tokyoLift = null; tokyoAds.Clear(); } return; }
            if (tokyoLift == null || tokyoLift.Cab == null)
            {
                if (tokyoLift != null) Rooftops.Decks.Remove(tokyoLift.Floor); var go = new GameObject("Tower lift"); go.transform.SetParent(land.Root, false); London.LiftCab(go.transform); go.transform.rotation = Quaternion.identity;
                tokyoLift = new TowerLift { Which = 4, Cab = go.transform, Low = 0, High = Tokyo.TowerDeck, At = y => Tokyo.TowerFoot + Vector3.up * y, Gate = TokyoLiftGate, HighOn = Tokyo.TowerTop, Pace = 10 }; tokyoLift.Floor = Rooftops.Add(new Rect(-99999, -99999, 1, 1), -9000, 1); Place(tokyoLift);
                tokyoAd = -1; tokyoAds.Clear(); for (int i = 0; i < Tokyo.Screens.Count; i++) tokyoAds.Add(London.Ads(land.Root, Tokyo.Screens[i], Tokyo.Shown));
            }
            if (!InCar) LiftTick(tokyoLift, Time.deltaTime); TokyoNightTick(land);
            int ad = Mathf.FloorToInt(Time.time / 6); if (ad == tokyoAd) return; tokyoAd = ad; for (int i = 0; i < tokyoAds.Count; i++) for (int j = 0; j < tokyoAds[i].Length; j++) if (tokyoAds[i][j] != null) tokyoAds[i][j].SetActive(j == (ad + i * 2) % tokyoAds[i].Length);
        }
    }

    public partial class Tokyo
    {
        public static readonly (string back, string ink, string big, string small, string shape)[] Shown = { ("#E8101C", "#FFFFFF", "ソーダ!", "きーんと冷えてる", "bottle"), ("#12102E", "#7FF0FF", "PICO 9", "世界が見える", "phone"), ("#F2C230", "#1B1C20", "歌舞伎", "本日の舞台", "mask"), ("#0E5A3A", "#FFFFFF", "東京 対 大阪", "土曜 午後七時", "ball"), ("#F05A9A", "#FFFFFF", "はとバス", "桜めぐり", "bus") };
    }
}
