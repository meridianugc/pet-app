using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Bigger house, part 2: Maple Realty sells you the lots on either side of your house,
    /// and Oakline Builders turn your place into an estate (pool first, then garage and pool house).
    public partial class Life
    {
        static readonly int[] EstatePrice = { 0, 25000, 45000 };
        static readonly int[] EstateBills = { 0, 60, 120 };   // extra on the weekly bill (upkeep and property tax)

        int WeeklyBills => 140 + EstateBills[Mathf.Clamp(Save.estate, 0, 2)] + (Save.villa > 0 ? VillaBills : 0);

        void SetUpEstate()
        {
            if (Save.estate > 0) Home.SetEstate(Mathf.Min(Save.estate, 2));
        }

        public void OpenRealty()
        {
            Hud.OpenModal("Maple Realty", new Vector2(1300, 690), out var body);
            string sub = Save.estate == 0 ? "Your neighbors on both sides are selling. Buy their lots and your place grows into an estate."
                : Save.estate == 1 ? "The pool is in! The lot on the west side is still for sale."
                : "You own the whole stretch of Maple Lane. Willow Heights, south of downtown, has a villa for sale.";
            var sum = Ui.Label("Sum", body, sub, 22, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(sum.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1060, 30));
            var back = Hud.Pill(body, "‹  Rooms", new Color(1, 1, 1, 0.14f), Color.white, 20, () => { Hud.CloseModal(); OpenUpgrades(); });
            Ui.Place((RectTransform)back.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, 6), new Vector2(160, 46));

            // East lot: the pool.
            var east = new List<(string, bool, Action)>();
            if (Save.estate >= 1)
            {
                east.Add(("Go to the pool", true, () => { Hud.CloseModal(); ShowEstate(1); }));
            }
            else east.Add((Save.money >= EstatePrice[1] ? "Buy it · $" + EstatePrice[1].ToString("N0") : "Needs $" + EstatePrice[1].ToString("N0"), Save.money >= EstatePrice[1], () => { Hud.CloseModal(); BuyEstate(1); }));
            RoomCard(body, 0, 3, Save.estate >= 1 ? "Pool yard (yours)" : "The lot to the east",
                "home", "#2E8C9A",
                "The house next door comes down and your backyard doubles. Oakline Builders add a pool with a deck, two loungers, a hot tub, a fire pit and string lights.\nUpkeep +$" + EstateBills[1] + " a week.", east);

            // West lot: garage and pool house.
            var west = new List<(string, bool, Action)>();
            if (Save.estate >= 2) west.Add(("Go to the garage", true, () => { Hud.CloseModal(); ShowEstate(2); }));
            else if (Save.estate < 1) west.Add(("Buy the east lot first", false, () => { }));
            else west.Add((Save.money >= EstatePrice[2] ? "Buy it · $" + EstatePrice[2].ToString("N0") : "Needs $" + EstatePrice[2].ToString("N0"), Save.money >= EstatePrice[2], () => { Hud.CloseModal(); BuyEstate(2); }));
            RoomCard(body, 1, 3, Save.estate >= 2 ? "Garage and pool house (yours)" : "The lot to the west",
                "car", "#E59A3A",
                "A second driveway and a garage with a workshop (tinker, build birdhouses, fix bikes), a pool house with a bar and a day bed, a hammock and lamp posts out front.\nUpkeep +$" + (EstateBills[2] - EstateBills[1]) + " a week more.", west);

            // A new neighborhood comes later.
            RoomCard(body, 2, 3, Save.villa > 0 ? "Willow Circle villa (yours)" : "Villa in Willow Heights", "map", "#6A5ACD",
                "A modern two-story villa past the Downtown gateway: open kitchen, spa bath, home office and gym, an infinity pool, and Mochi's own room. Your Maple Lane place stays yours.\nUpkeep +$" + VillaBills + " a week.", VillaButtons());
        }

        void BuyEstate(int level)
        {
            if (level != Save.estate + 1 || Save.money < EstatePrice[level]) return;
            Spend(EstatePrice[level], level == 1 ? "East lot" : "West lot");
            Save.estate = level;
            Home.SetEstate(level);
            You.ResetAll();
            var at = level == 1 ? Home.PoolCenter : Home.PoolHouseCenter;
            Burst(at + Vector3.up * 2.4f, Hud.Gold);
            Sfx("jingle_skill", 0.6f);
            ShowEstate(level);
            Toast(level == 1 ? "The lot next door is yours! Oakline Builders put in a pool, a hot tub and a fire pit." : "The west lot is yours! Check out the garage workshop and the pool house.");
            if (!Shooting) Save.Write();
        }

        void ShowEstate(int level)
        {
            if (InCar) return;
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Focus = level == 1 ? Home.PoolCenter + new Vector3(1, 0, 0) : new Vector3(-6f, 0, 8f);
            Rig.Distance = level == 1 ? 16 : 22;
        }

        // ---------- Screenshot tour ----------

        IEnumerator EstateShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            void Use(string id, string act)
            {
                var t = Home.Things.Find(x => x.Id == id);
                var a = t?.Get(act);
                if (a == null) return;
                You.ResetAll();
                You.Place(t.Stand, t.Face);
                You.Enqueue(t, a);
            }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.day = 3; Save.minute = 14 * 60;
            Save.money = 90000;
            OpenRealty();
            yield return snap("92-realty", 1.2f);
            Hud.CloseModal();
            BuyEstate(1);
            Hud.CloseModal();
            You.Place(new Vector3(12.5f, 0, 11.2f), 90);
            Cam(Home.PoolCenter + new Vector3(1.5f, 0, 0.5f), 0, 52, 17f);
            yield return snap("93-pool-yard", 3f);
            Use("pool", "Swim laps");
            Cam(Home.PoolCenter, 340, 42, 8f);
            yield return snap("94-swim", 3f);
            Use("hottub", "Soak in the hot tub");
            Cam(new Vector3(23.4f, 0.5f, 15.6f), 20, 40, 7f);
            yield return snap("95-hot-tub", 3f);
            BuyEstate(2);
            Hud.CloseModal();
            You.ResetAll();
            You.Place(new Vector3(-3.5f, 0, 12.5f), 0);
            Cam(new Vector3(-5f, 0, 8f), 300, 58, 24f);
            yield return snap("96-estate-west", 3f);
            Use("bar", "Blend a smoothie");
            Cam(Home.PoolHouseCenter + new Vector3(0, 0.6f, 0), 270, 32, 8f);
            yield return snap("97-pool-house", 3f);
            Use("workbench", "Tinker in the workshop");
            Cam(Home.GarageCenter + new Vector3(0, 0.6f, 0), 0, 30, 8.5f);
            yield return snap("98-garage", 3f);
            // Evening glow over the whole place.
            Save.minute = 21 * 60;
            You.ResetAll();
            You.Place(new Vector3(23.3f, 0, 13.0f), 180);
            Cam(new Vector3(8f, 0, 10f), 0, 55, 34f);
            yield return snap("99-estate-night", 3.5f);
            Save.minute = 14 * 60;
        }
    }
}
