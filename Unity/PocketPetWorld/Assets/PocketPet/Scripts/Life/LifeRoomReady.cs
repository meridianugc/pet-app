using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace PocketPet
{
    /// Rooms are put together while you walk up to the door, a few thousandths of a second at a time, so
    /// going in doesn't stop the game. One room at a time: the one whose door is nearest. If you're
    /// quicker than the room, or get there some other way, the rest is built on the spot.
    public partial class Life
    {
        const float WarmFrom = 13, WarmUntil = 30;
        Workplace warm;
        string warmKey;

        /// The finished room for this key: the one waiting behind the door, or a new one.
        Workplace Ready(string key)
        {
            if (warm != null && warmKey == key)
            {
                var w = warm; warm = null; warmKey = null;
                w.FinishBuilding();
                return w;
            }
            return StartRoom(key, false);
        }

        Workplace StartRoom(string key, bool slowly)
        {
            if (key.StartsWith("biz:"))
            {
                int i = Array.FindIndex(Ceo.Defs, x => x.Id == key.Substring(4)); var d = Ceo.Defs[i];
                Workplace.NextBizId = d.Id; Workplace.NextBizRoom = d.Room; Workplace.NextBizName = d.Name; Workplace.NextBizColor = Town.Site(d.Id).Color;
                return Workplace.Build(transform, "biz", new Vector3(3000 + i * 40, 0, 30), slowly);
            }
            if (key.StartsWith("shop:"))
            {
                int i = Array.FindIndex(Shops, x => x.id == key.Substring(5)); var s = Shops[i];
                Workplace.NextBizId = s.id; Workplace.NextBizRoom = "row" + s.id; Workplace.NextBizName = s.name; Workplace.NextBizColor = s.color;
                return Workplace.Build(transform, "biz", new Vector3(3000 + i * 40, 0, 130), slowly);
            }
            if (key.StartsWith("job:")) return Workplace.Build(transform, key.Substring(4), JobSpot(key.Substring(4)), slowly);
            if (key.StartsWith("home:")) { Workplace.NextHome = HomeOf(key.Substring(5)); return Workplace.Build(transform, "residence", HomeRoomAt, slowly); }
            if (key.StartsWith("house:")) { int i = int.Parse(key.Substring(6)); var l = Locals.All.Find(x => x.Index == i); Workplace.NextHouse = Mathf.FloorToInt(Roll(i, 20) * 11.99f); Workplace.NextWealth = JobAt(l).Wealth; Workplace.NextDark = false; return Workplace.Build(transform, "house", HouseAt, slowly); }
            switch (key)
            {
                case "lockup": return Workplace.Build(transform, "lockup", new Vector3(700, 0, 90), slowly);
                case "prison": return Workplace.Build(transform, "prison", new Vector3(760, 0, 90), slowly);
                case "club": return Workplace.Build(transform, "club", new Vector3(700, 0, 30), slowly);
                case "lounge": return Workplace.Build(transform, "lounge", new Vector3(520, 0, 0), slowly);
                case "bowl": return Workplace.Build(transform, "bowl", new Vector3(860, 0, 30), slowly);
                case "cottage": return Workplace.Build(transform, "cottage", CottageAt, slowly);
                case "villa": return Workplace.Build(transform, "villa", new Vector3(520, 0, 30), slowly);
                case "guns": return Workplace.Build(transform, "guns", new Vector3(460, 0, 30), slowly);
                case "summit": return Workplace.Build(transform, "airhotel", new Vector3(5290, 0, 30), slowly);
            }
            throw new ArgumentException("No such room: " + key);
        }

        /// The nearest door that has a room behind it which isn't there yet.
        (string key, float away) NearestDoor(Vector3 me)
        {
            string key = null; float best = float.MaxValue;
            void Door(string k, bool there, Vector3 stand)
            {
                float d = Flat(stand - me).magnitude;
                if (!there && d < best) { best = d; key = k; }
            }
            Door("club", clubRoom != null, Town.ClubStand);
            Door("lounge", loungeBuilt != null, Town.LoungeStand);
            Door("bowl", bowlRoom != null, Town.BowlStand);
            Door("cottage", cottageRoom != null, Town.CottageStand);
            Door("villa", villaRoom != null || Save.villa == 0, VillaStand);
            Door("guns", gunShop != null || !Save.dealOn, OutfittersStand);
            Door("summit", summit != null, Town.HotelStand);
            if (homeRoom == null) foreach (var h in Homes) if (h.Residence && OwnsHome(h) == 1 && HomeHere(h) && HomeDoor(h, out var front, out _)) Door("home:" + h.Key, false, front);
            foreach (var job in Careers.All)
                if (job.Id != "business" && job.Id != "army") Door("job:" + job.Id, jobRooms.TryGetValue(job.Id, out var w) && w != null, new Vector3(job.DoorX, 0, job.DoorZ));
            foreach (var s in Shops) Door("shop:" + s.id, bizRooms.ContainsKey(RowKey + s.id), Town.ShopStand(s.id));
            foreach (var d in Ceo.Defs)
            {
                var site = Town.Site(d.Id);
                if (site != null) Door("biz:" + d.Id, bizRooms.ContainsKey(d.Id), site.Stand);
            }
            if (houseWanted >= 0 && houseBuilt != houseWanted) { key = "house:" + houseWanted; best = 1; }      // the one you're picking the lock of
            return (key, best);
        }

        void WarmTick()
        {
            if (You == null || garageRide) return;
            if (Time.frameCount % 20 == 0)
            {
                bool outside = ShopIn == null && !AtWork && !Deployed && !flying;
                var (key, away) = outside ? NearestDoor(You.transform.position) : (null, float.MaxValue);
                // Too far now, or another door is closer: let this one go.
                if (warm != null && (away > WarmUntil || key != warmKey && away < WarmFrom)) { TakeDown(ref warm); warmKey = null; }
                if (warm == null && away < WarmFrom && !(InCar && MyCar != null && Mathf.Abs(MyCar.Speed) > 6)) { warmKey = key; warm = StartRoom(key, true); return; }
            }
            if (warm == null || !warm.Unfinished) return;
            var clock = Stopwatch.StartNew(); double room = Time.unscaledDeltaTime > 0.019f ? 2 : 4;
            do warm.BuildSome(); while (warm.Unfinished && clock.Elapsed.TotalMilliseconds < room);
        }
    }
}
