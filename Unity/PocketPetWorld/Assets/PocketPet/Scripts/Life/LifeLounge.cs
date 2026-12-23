using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Gilded Lounge, an upscale gentlemen's club next to Club Nova. Kept non-explicit:
    /// the performers dance fully dressed, nothing more. Open 9 PM to 4 AM with a $30 cover.
    /// Watch the show from the stage seats, tip or make it rain, get a VIP booth and a
    /// private dance, drink at the bar. Vivian sells the place for $120,000; owners book
    /// feature nights, renovate the stage, open a champagne room and collect at 4 AM.
    /// In the after-dark life, high rollers in VIP buy from you, and it cleans dirty cash.
    public partial class Life
    {
        public const int LoungePrice = 120000, LoungeCover = 30;
        Workplace loungeBuilt;
        Workplace LoungeRoom => loungeBuilt != null ? loungeBuilt : BuildLounge();
        Avatar marco;
        Avatar dancingFor;
        int loungeShown = -1;
        float loungeChatter = 8;

        bool InLounge => loungeBuilt != null && ShopIn == loungeBuilt;

        Workplace BuildLounge()
        {
            var r = loungeBuilt = Workplace.Build(transform, "lounge", new Vector3(520, 0, 0));
            loungeShown = -1;
            r.Exit.Add(new Act { Name = "Leave", Minutes = 0, OnDone = l => l.LeaveLounge() });
            r.StageSeat.Add(new Act
            {
                Name = "Watch the show", Minutes = 40, Pose = Pose.Sit, Main = Need.Fun, Gain = 50, Also = new[] { (Need.Social, 15f) }, Line = "Best seat in the house.",
                Blocked = s => !ClubOpenAt(s.minute) ? "The show starts at 9 PM" : null,
            });
            r.StageSeat.Add(new Act { Name = "Tip the dancers · $50", Minutes = 2, Cost = 50, Line = "Here you go.", Blocked = s => !ClubOpenAt(s.minute) ? "Nobody's on stage yet" : null, OnDone = l => l.LoungeTip(false) });
            r.StageSeat.Add(new Act { Name = "Make it rain · $500", Minutes = 3, Cost = 500, Line = "Make it rain!", Blocked = s => !ClubOpenAt(s.minute) ? "Nobody's on stage yet" : null, OnDone = l => l.LoungeTip(true) });
            r.LoungeBar.Add(new Act { Name = "Order a drink · $18", Minutes = 15, Cost = 18, Main = Need.Fun, Gain = 30, Also = new[] { (Need.Social, 15f) }, Prop = "mug", Line = "Old fashioned, please.", OnDone = l => l.Sip(1) });
            r.LoungeBar.Add(new Act { Name = "Champagne for the room · $250", Minutes = 3, Cost = 250, Line = "Champagne for everybody!", Blocked = s => !ClubOpenAt(s.minute) ? "The room's empty" : null, OnDone = l => { l.Save[Need.Social] += 35; l.Save.clubHype = Mathf.Min(1, l.Save.clubHype + 0.3f); l.Toast("The whole room raises a glass to you."); } });
            r.Booth.Add(new Act
            {
                Name = "Book a VIP booth · $400", Minutes = 45, Cost = 400, Pose = Pose.Sit, Main = Need.Social, Gain = 60, Also = new[] { (Need.Fun, 35f) }, Line = "Somewhere private.",
                Blocked = s => s.lounge ? "It's your lounge. Just sit down" : !ClubOpenAt(s.minute) ? "VIP opens at 9 PM" : null,
            });
            r.Booth.Add(new Act { Name = "Sit in your booth", Minutes = 45, Pose = Pose.Sit, Main = Need.Social, Gain = 60, Also = new[] { (Need.Fun, 35f) }, Blocked = s => !s.lounge ? "Book the booth first" : null });
            r.Booth.Add(new Act
            {
                Name = "Private dance · $200", Minutes = 20, Cost = 200, Pose = Pose.Sit, Main = Need.Fun, Gain = 80, Line = "One dance, please.",
                Blocked = s => !ClubOpenAt(s.minute) ? "The dancers start at 9 PM" : null, Done = "She danced one song for you, then went back to the floor.",
            });
            r.Vivian.Add(new Act { Name = "Ask Vivian about the lounge", Minutes = 3, Main = Need.Social, Gain = 40, OnDone = l => l.NpcLine(l.LoungeRoom.Vivian.GetComponent<Avatar>(), l.VivianLine(), 4.5f) });
            r.Vivian.Add(new Act
            {
                Name = "Buy the Gilded Lounge · $" + LoungePrice.ToString("N0"), Minutes = 5, Line = "I'd like to make you an offer.",
                Blocked = s => s.lounge ? "It's already yours" : !CanBuy(s, LoungePrice) ? ShortBy(s, LoungePrice) : null,
                OnDone = l => l.BuyLounge(),
            });
            r.Vivian.Add(new Act { Name = "Talk business", Minutes = 0, Blocked = s => !s.lounge ? "Vivian only talks business with the owner" : null, OnDone = l => l.OpenLoungeOffice() });
            r.LoungeOffice.Add(new Act { Name = "Run the lounge", Minutes = 0, Blocked = s => !s.lounge ? "Private" : null, OnDone = l => l.OpenLoungeOffice() });
            return r;
        }

        void SetUpLounge()
        {
            var door = new GameObject("Gilded Lounge door");
            door.transform.SetParent(Town.transform, false);
            door.transform.position = Town.LoungeDoor;
            var t = door.AddComponent<Thing>();
            t.Id = "lounge"; t.Title = "The Gilded Lounge";
            t.Stand = Town.LoungeStand; t.Face = 180;
            var box = door.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.3f, 0.3f); box.size = new Vector3(2.4f, 2.7f, 1.2f);
            t.Add(new Act { Name = "Go inside", Minutes = 1, Blocked = LoungeBlocked, OnDone = l => l.EnterLounge() });
            t.Add(new Act { Name = "Talk to Marco", Minutes = 3, Main = Need.Social, Gain = 40, OnDone = l => l.NpcLine(l.marco, l.Save.lounge ? "Evening, boss. Full house tonight." : !l.ClubOpen ? "We open at nine. Dress nice." : "ID and $" + LoungeCover + ". Look, don't touch, and we're friends.", 4f) });
            marco = Avatar.Spawn(Town.transform, "Suit_Male", 3, 0, 1, 1, "Marco");
            marco.transform.position = Town.LoungeFront.position + new Vector3(1.6f, 0, 1.0f);
            marco.transform.rotation = Quaternion.Euler(0, 340, 0);
            marco.Play("idle");
        }

        string LoungeBlocked(LifeSave s)
        {
            if (s.wanted > 0) return "Marco: \"Not with the cops on you.\"";
            if (s.loungeBan == NightId) return "Marco: \"Not tonight.\"";
            if (!s.lounge && !ClubOpenAt(s.minute)) return "Open 9 PM to 4 AM";
            if (!s.lounge && !CanBuy(s, LoungeCover)) return "The cover is $" + LoungeCover;
            return null;
        }

        void EnterLounge()
        {
            string why = LoungeBlocked(Save);
            if (why != null) { Toast(why, true); return; }
            if (!Save.lounge) Spend(LoungeCover, "Gilded Lounge cover");
            ShopIn = LoungeRoom;
            You.ResetAll();
            You.Grid = LoungeRoom.Grid;
            You.Place(LoungeRoom.Entry, 90);
            MochiAway = true;
            var b = LoungeRoom.Booth;
            var have = b.Get("Sell to the high rollers");
            if (Save.dealOn && have == null) b.Add(new Act { Name = "Sell to the high rollers", Minutes = 0, Blocked = s => s.wanted > 0 ? "Not with the police after you" : !ClubOpenAt(s.minute) ? "No high rollers yet" : null, OnDone = l => l.OpenClubSales(true) });
            else if (!Save.dealOn && have != null) b.Acts.Remove(have);
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Bounds = LoungeRoom.Bounds;
            Rig.Focus = LoungeRoom.Center; Rig.Yaw = 0; Rig.Pitch = 46; Rig.Distance = 20;
            Rig.Snap();
            Rig.EnterRoom(45);
            Sfx("ui_open_002", 0.5f);
            loungeShown = -1;
            if (Save.First("gildedlounge")) Toast("The Gilded Lounge. Stage in the back, bar on the left, VIP booths on the right. Vivian runs the place.");
        }

        void LeaveLounge()
        {
            ShopIn = null;
            You.ResetAll();
            You.Grid = null;
            You.Place(Town.LoungeStand, 0);
            youGroove.Now = Groove.Mode.Off;
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = Town.LoungeStand; Rig.Yaw = 0; Rig.Pitch = 42; Rig.Distance = 22;
            Rig.FollowTarget = You.transform;
            Rig.Snap();
        }

        void BuyLounge()
        {
            if (Save.lounge || !CanBuy(Save, LoungePrice)) return;
            PayBusiness(LoungePrice, "Gilded Lounge");
            Save.lounge = true;
            Save.loungePaidDay = Save.minute >= 4 * 60 ? Save.day : Save.day - 1;
            Sfx("jingle_skill", 0.7f);
            Burst(You.Head, Shapes.Hex("#C9A227"));
            NpcLine(LoungeRoom.Vivian.GetComponent<Avatar>(), "Congratulations. Treat my girls right and they'll make you rich.", 4.5f);
            Toast("You own the Gilded Lounge! Talk to Vivian or use the office door to run it.");
        }

        void LoungeTip(bool rain)
        {
            Save[Need.Social] += rain ? 40 : 10;
            Save.clubHype = Mathf.Min(1, Save.clubHype + (rain ? 0.4f : 0.1f));
            var p = LoungeRoom.Performers[0];
            if (rain)
            {
                for (int i = 0; i < 4; i++) Burst(p.transform.position + Vector3.up * (1.2f + i * 0.4f) + UnityEngine.Random.insideUnitSphere * 0.6f, Shapes.Hex("#5BAA6E"));
                NpcLine(p, "Okay, big spender!", 3f);
                Toast("Bills everywhere. The whole room cheers.");
            }
            else NpcLine(p, new[] { "Thank you, sweetheart.", "Aw, thanks!", "Appreciate you." }[UnityEngine.Random.Range(0, 3)], 2.5f);
        }

        int LoungeTake(int night, out int guests)
        {
            string dn = DayName(night);
            float weekend = dn == "Friday" || dn == "Saturday" ? 1.4f : 1f;
            float f = 1 + (Save.loungeStage ? 0.25f : 0) + (Save.loungeFeatureNight == night ? 0.5f : 0) + Save.clubHype * 0.2f;
            guests = Mathf.RoundToInt(45 * f * weekend);
            return guests * LoungeCover + guests * 22 + (Save.loungeChamp ? 900 : 0) + 8 * 60 - 600 - (Save.loungeFeatureNight == night ? 1200 : 0);
        }

        void OpenLoungeOffice()
        {
            Hud.OpenModal("The Gilded Lounge", new Vector2(1300, 690), out var body);
            int tonight = NightId;
            int est = LoungeTake(tonight, out int guests);
            var sum = Ui.Label("Sum", body, "Tonight: about " + guests + " guests, about $" + est.ToString("N0") + "  ·  last night $" + Save.loungeLast.ToString("N0") + "  ·  all time $" + Save.loungeTotal.ToString("N0"), 22, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(sum.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1240, 30));
            bool booked = Save.loungeFeatureNight == tonight;
            RoomCard(body, 0, 3, "Tonight", "lights", "#E05A8A",
                "Cover is $" + LoungeCover + ". A feature dancer from out of town pulls +50% (her $1,200 fee comes out of the take). Fridays and Saturdays are busiest.",
                new List<(string, bool, Action)> { (booked ? "Feature night booked ✓" : "Book a feature dancer · $1,200", !booked, () => { Save.loungeFeatureNight = tonight; Hud.CloseModal(); OpenLoungeOffice(); }) });
            var ups = new List<(string, bool, Action)>();
            if (!Save.loungeStage) ups.Add(("Renovate the stage · $15,000", CanBuy(Save, 15000), () => { Spend(15000, "Stage"); Save.loungeStage = true; Hud.CloseModal(); OpenLoungeOffice(); }));
            if (!Save.loungeChamp) ups.Add(("Champagne room · $20,000", CanBuy(Save, 20000), () => { Spend(20000, "Champagne room"); Save.loungeChamp = true; Hud.CloseModal(); OpenLoungeOffice(); }));
            RoomCard(body, 1, 3, "Upgrades", "up", "#C9A227",
                (Save.loungeStage ? "Stage renovated ✓\n" : "Stage: new lights, mirrors and a sound system. +25% guests.\n") + (Save.loungeChamp ? "Champagne room ✓" : "Champagne room: private bottle service. +$900 a night."), ups);
            string books = Save.loungeNights + " nights run. Last night " + Save.loungeLastGuests + " guests made $" + Save.loungeLast.ToString("N0") + ".\nStaff costs $600 a night. The take lands every morning at 4 AM.";
            if (Save.dealOn) books += "\nThe lounge also cleans up to $3,000 of dirty cash a night.";
            RoomCard(body, 2, 3, "The books", "shield", "#E0A32E", books, new List<(string, bool, Action)> { ("Done", true, () => Hud.CloseModal()) });
        }

        string VivianLine() =>
            Save.lounge ? "The feature nights pay for themselves on weekends. And keep the stage looking expensive." :
            "Twelve years I've run this room. Classy, clean, no trouble. The owner's retiring. $" + LoungePrice.ToString("N0") + " and it's yours.";

        void LoungeTick()
        {
            if (marco == null) return;
            bool open = ClubOpen;
            float hour = Save.minute / 60f;
            bool on = open || hour >= 20.5f;
            if (marco.gameObject.activeSelf != on) marco.gameObject.SetActive(on);
            if (Save.lounge && Save.minute >= 4 * 60 && Save.loungePaidDay != Save.day)
            {
                int take = LoungeTake(Save.day - 1, out int guests);
                Save.loungePaidDay = Save.day; Save.loungeNights++; Save.loungeTotal += take; Save.loungeLast = take; Save.loungeLastGuests = guests;
                Save.money += take;
                Toast("Gilded Lounge last night: " + guests + " guests, " + (take >= 0 ? "+$" : "-$") + Mathf.Abs(take).ToString("N0") + ".");
            }
            if (!InLounge)
            {
                if (loungeBuilt != null && loungeBuilt.LoungeCrowd.gameObject.activeSelf) loungeBuilt.LoungeCrowd.gameObject.SetActive(false);
                return;
            }
            Groove.Hype = open ? 0.15f + 0.4f * Save.clubHype : 0;
            Save.clubHype = Mathf.MoveTowards(Save.clubHype, 0, Time.deltaTime * 0.004f);
            if (LoungeRoom.LoungeCrowd.gameObject.activeSelf != open) LoungeRoom.LoungeCrowd.gameObject.SetActive(open);
            int want = open ? 1 : 0;
            if (want != loungeShown)
            {
                loungeShown = want;
                for (int i = 0; i < 3; i++) LoungeRoom.Performers[i].gameObject.SetActive(open);
            }
            float t = Time.time;
            for (int i = 0; i < LoungeRoom.StageLights.Count; i++)
            {
                var l = LoungeRoom.StageLights[i];
                l.enabled = open;
                var aim = LoungeRoom.O + new Vector3(12 + Mathf.Sin(t * 0.4f + i) * 2.5f, 0.6f, 9.5f + Mathf.Cos(t * 0.3f + i * 2) * 3f);
                l.transform.rotation = Quaternion.LookRotation(aim - l.transform.position);
            }
            Shapes.SetColor(LoungeRoom.StageEdge, Color.HSVToRGB((0.93f + Mathf.Sin(t * 0.2f) * 0.05f + 1) % 1f, 0.6f, open ? 0.8f + 0.2f * Mathf.Sin(t * 2) : 0.2f));

            // A private dance: one of the floor performers comes to your booth.
            var j = You.Current;
            bool priv = open && j != null && j.Step == Sim.Job.Phase.Do && j.Act.Name.StartsWith("Private dance");
            var dancer = LoungeRoom.Performers[3];
            if (priv && dancingFor == null)
            {
                dancingFor = dancer;
                var w = dancer.GetComponent<ClubWalker>(); if (w != null) { w.StopAllCoroutines(); w.enabled = false; }
                dancer.transform.position = LoungeRoom.BoothFront;
                var g = dancer.GetComponent<Groove>();
                if (g != null) { g.Restart(); g.Now = Groove.Mode.Dance; g.Style = 3; g.Energy = 0.6f; g.Face = You.transform.position; }
                dancer.transform.rotation = Quaternion.LookRotation(You.transform.position - dancer.transform.position);
                NpcLine(dancer, "Hi there. Just one song, okay?", 3f);
            }
            else if (!priv && dancingFor != null)
            {
                var w = dancingFor.GetComponent<ClubWalker>(); if (w != null) w.enabled = true;
                dancingFor = null;
            }

            loungeChatter -= Time.deltaTime;
            if (open && loungeChatter <= 0)
            {
                loungeChatter = UnityEngine.Random.Range(12f, 22f);
                var p = LoungeRoom.Performers[UnityEngine.Random.Range(0, 3)];
                if (UnityEngine.Random.value < 0.5f) NpcLine(p, new[] { "Hey handsome.", "Having a good night?", "Love this song.", "Don't be shy." }[UnityEngine.Random.Range(0, 4)], 2.6f);
            }
        }

        void LoungeCard(RectTransform body)
        {
            string lines = Save.lounge
                ? "You own it. " + Save.loungeNights + " nights, $" + Save.loungeTotal.ToString("N0") + " all time.\nLast night: " + Save.loungeLastGuests + " guests, $" + Save.loungeLast.ToString("N0") + ".\nThe take lands at 4 AM."
                : "An upscale gentlemen's club next to Club Nova. Open 9 PM to 4 AM, $" + LoungeCover + " cover. Vivian will sell it for $" + LoungePrice.ToString("N0") + ".";
            var buttons = new List<(string, bool, Action)>();
            if (Save.lounge) buttons.Add(("Run the lounge", true, () => { Hud.CloseModal(); OpenLoungeOffice(); }));
            buttons.Add(("Take me there", true, () => { Hud.CloseModal(); SetWaypoint(Town.LoungeStand, "Gilded Lounge"); }));
            HustleCard(body, 1, "Gilded Lounge", "heart", "#C9A227", lines, buttons);
        }

        IEnumerator LoungeShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            if (ShopIn != null) { if (InClub) LeaveClub(); else if (InLounge) LeaveLounge(); }
            You.ResetAll();
            Save.minute = 23 * 60; Save.money = Mathf.Max(Save.money, 150000); Save.lounge = false;
            Rig.Bounds = Town.CamBounds;
            You.Place(Town.LoungeStand + new Vector3(-2, 0, 2.5f), 180);
            Cam(Town.LoungeStand + new Vector3(0, 2, -2), 200, 18, 15);
            yield return snap("195-lounge-outside", 3.0f);
            Cam((Town.ClubStand + Town.LoungeStand) / 2 + new Vector3(0, 3, -3), 180, 26, 42);
            yield return snap("196-nightlife-row", 2.0f);
            EnterLounge();
            yield return snap("197-lounge-inside", 3.5f);
            Cam(LoungeRoom.O + new Vector3(12, 0, 10), 0, 22, 9);
            yield return snap("198-lounge-stage", 2.0f);
            var seat = LoungeRoom.StageSeat;
            You.Place(seat.Stand, seat.Face);
            You.Enqueue(seat, seat.Get("Watch the show"));
            Cam(LoungeRoom.O + new Vector3(10.5f, 0, 8.5f), 60, 22, 6.5f);
            yield return snap("199-lounge-watch", 4.0f);
            You.ResetAll();
            var booth = LoungeRoom.Booth;
            You.Place(booth.Stand, booth.Face);
            You.Enqueue(booth, booth.Get("Private dance · $200"));
            Cam(LoungeRoom.O + new Vector3(21.5f, 0, 8), 90, 26, 7);
            yield return snap("200-lounge-booth", 5.0f);
            You.ResetAll();
            BuyLounge();
            OpenLoungeOffice();
            yield return snap("201-lounge-office", 1.5f);
            Hud.CloseModal();
            hustlePage = 4;
            OpenHustles();
            yield return snap("202-nightlife-tab", 1.2f);
            Hud.CloseModal();
            hustlePage = 0;
            LeaveLounge();
        }
    }
}
