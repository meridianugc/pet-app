using System;
using UnityEngine;

namespace PocketPet
{
    /// Living at Cliffside Manor: walk in through the front doors and use the rooms.
    public partial class Life
    {
        const int ManorHome = 5;

        Vector3 ManorStairs => Polar(209, 22.6f);
        /// The wings curve round the motor court: a spot in them by angle and distance from its middle.
        static Vector3 Polar(float angle, float r) { float a = angle * Mathf.Deg2Rad; return Manor.At(4 + r * Mathf.Cos(a), -60 + r * Mathf.Sin(a)); }
        GameObject manorMine; Thing manorDesk;

        void SetUpManor()
        {
            Func<LifeSave, string> mine = s => BeachHomeUse(s, ManorHome);
            var use = new System.Collections.Generic.List<Thing>();
            Thing Spot(string id, string title, Vector3 at, Vector3 size, Vector3 stand)
            {
                at.y = Manor.Top; stand.y = 0;
                var d = at - stand; d.y = 0;
                var t = PalmSpot(id, title, at, size, stand, Quaternion.LookRotation(d).eulerAngles.y);
                t.Seat = t.Stand; use.Add(t);
                return t;
            }
            Spot("manorfire", "Fire table", Manor.At(4, -94.5f), new Vector3(2.4f, 1.2f, 2.4f), Manor.At(4, -96.6f))
                .Add(new Act { Name = "Relax by the fire", Minutes = 60, Main = Need.Fun, Gain = 40, Also = new[] { (Need.Energy, 15f) }, Anim = "idle", Line = "The whole Pacific, wall to wall.", Blocked = mine });
            Spot("manorpiano", "Grand piano", Manor.At(12, -88.6f), new Vector3(1.8f, 1.6f, 2.6f), Manor.At(12, -91.0f))
                .Add(new Act { Name = "Play the piano", Minutes = 45, Main = Need.Fun, Gain = 25, Trains = Skill.Creativity, Xp = 50, Anim = "pickup", Line = "It's all about the echo in here.", Blocked = mine });
            var bar = Spot("manorbar", "The bar", Manor.At(-6, -90.6f), new Vector3(1.6f, 1.6f, 5f), Manor.At(-3.6f, -90.6f));
            bar.Add(new Act { Name = "Pour a green smoothie", Minutes = 10, Main = Need.Hunger, Gain = 18, Also = new[] { (Need.Energy, 8f) }, Anim = "pickup", Line = "Tastes like a lawn. A rich lawn.", Blocked = mine });
            bar.Add(new Act { Name = "Throw a party · $600", Minutes = 180, Cost = 600, Main = Need.Social, Gain = 90, Also = new[] { (Need.Fun, 70f) }, Trains = Skill.Charisma, Xp = 60, Anim = "victory", Line = "House rule: nobody touches the lab.", Blocked = mine });
            Spot("manorpool", "Infinity pool", Manor.At(28, -92), new Vector3(9, 1f, 5), Manor.At(28, -97.2f))
                .Add(new Act { Name = "Swim in the infinity pool", Minutes = 45, Main = Need.Fun, Gain = 40, Also = new[] { (Need.Hygiene, 25f), (Need.Energy, -5f) }, Trains = Skill.Fitness, Xp = 40, Anim = "run", Line = "The edge just disappears into the ocean.", Blocked = mine });
            Spot("manorterrace", "Ocean terrace", Manor.At(4, -111.4f), new Vector3(8, 1.2f, 0.4f), Manor.At(4, -110.2f))
                .Add(new Act { Name = "Watch the ocean", Minutes = 30, Main = Need.Fun, Gain = 25, Anim = "idle", Line = "You can hear the waves hit the rocks.", Blocked = mine });
            Spot("manorkitchen", "Kitchen island", Manor.At(-12.6f, -80.6f), new Vector3(3, 1.4f, 3), Manor.At(-14.2f, -83f))
                .Add(new Act { Name = "Cook a gourmet dinner · $30", Minutes = 40, Cost = 30, Main = Need.Hunger, Gain = 70, Trains = Skill.Cooking, Xp = 60, Anim = "pickup", Line = "Seared scallops. Easy.", Blocked = mine });
            Spot("manorcars", "Car gallery", Manor.At(-17.5f, -74), new Vector3(3, 1.6f, 3), Manor.At(-21.4f, -73f))
                .Add(new Act { Name = "Admire the collection", Minutes = 20, Main = Need.Fun, Gain = 25, Trains = Skill.Mechanic, Xp = 15, Anim = "idle", Line = "There's always room for one more.", Blocked = mine });
            // The rest of a home: the bed, the sofa, a desk, a bath corner, and the way down.
            manorMine = new GameObject("Manor things"); manorMine.transform.SetParent(Town.transform, false);
            float Out(float angle) => 90 - angle;          // facing away from the court
            GameObject Piece(string what, Vector3 at, float yaw, Vector3 size, bool solid = true, float up = 0)
            {
                at.y = Manor.Top + up;
                var g = Town.Fit.Make(manorMine.transform, what, at, yaw, size, 5); g.transform.position = at;
                if (solid) { float r = Mathf.Max(size.x, size.z) * 0.42f; Manor.Extra.Add(new Rect(at.x - r, at.z - r, r * 2, r * 2)); }
                return g;
            }
            var down = Polar(209, 20.75f); down.y = Manor.Top;
            var way = new GameObject("Manor stairs"); way.transform.SetParent(manorMine.transform, false); way.transform.position = down;
            Town.Fit.Door(way.transform, Vector3.zero, Out(209) + 180, "#3A3F4C", false, "GARAGE", "#3A3F4C");
            var h = HomeOf("beach" + ManorHome);
            var stairs = Spot("basement", "Stairs to the garage and vault", down, new Vector3(1.4f, 2.4f, 1.4f), ManorStairs);
            stairs.Add(new Act { Name = "Go down to the vault", Minutes = 0, Door = true, Blocked = s => DownBlocked(h), OnDone = l => l.DownFrom(h) });
            stairs.Add(new Act { Name = "Ride the tunnel", Minutes = 0, Blocked = s => DownBlocked(h) ?? (HasUp(h, UpTunnel) ? null : "Add a tunnel stop here in Home upgrades"), OnDone = l => { l.DownFrom(h); l.CrossIntoStation(); } });
            stairs.Add(new Act { Name = "Home upgrades", Minutes = 0, Blocked = mine, OnDone = l => l.OpenHomeUps(h) });
            var shelf = Piece("bookcaseClosedWide", Polar(216, 21.0f), Out(216), new Vector3(1.5f, 2.1f, 0.42f));
            var book = Spot("hidebook", "Bookcase", shelf.transform.position, new Vector3(1.5f, 2.1f, 1.0f), Polar(216, 22.5f));
            book.Add(new Act { Name = "Pull the red book", Minutes = 1, Line = "Let's see...", Blocked = s => BookBlocked(h), OnDone = l => l.BookFrom(h) });
            Piece("desk", Polar(326, 21.3f), Out(326), new Vector3(1.5f, 0.78f, 0.7f));
            Piece("computerScreen", Polar(326, 21.15f), Out(326), new Vector3(0.7f, 0.45f, 0.2f), false, 0.78f);
            manorDesk = Spot("computer", "Desk", Polar(326, 21.3f), new Vector3(1.5f, 1.4f, 1.2f), Polar(326, 22.5f));
            Spot("manorbed", "Bed", Manor.At(22.3f, -74.9f), new Vector3(2.4f, 1.1f, 2.4f), Manor.At(24.2f, -74.4f));
            Spot("manorsofa", "Cinema sofa", Manor.At(16, -83.5f), new Vector3(3, 1.1f, 1.6f), Manor.At(15.4f, -81.8f));
            Spot("manordresser", "Wardrobe", Manor.At(28.6f, -72.6f), new Vector3(2.4f, 2.2f, 1.4f), Manor.At(26.8f, -74.4f));
            Piece("shower", Manor.At(25.4f, -77.4f), 0, new Vector3(1.0f, 2.1f, 1.0f));
            Spot("manorshower", "Glass shower", Manor.At(25.4f, -77.4f), new Vector3(1.2f, 2.1f, 1.2f), Manor.At(24.6f, -76.0f));
            Piece("toilet", Manor.At(27.6f, -77.2f), 0, new Vector3(0.5f, 0.8f, 0.7f));
            Spot("manortoilet", "Toilet", Manor.At(27.6f, -77.2f), new Vector3(0.7f, 1, 0.9f), Manor.At(27.2f, -75.9f));
            SameAsMaple(use);
            // Copied from Maple Lane, but only for whoever owns this place.
            foreach (var t in use) foreach (var a in t.Acts) { if (a.Blocked == mine || t.Id == "basement" || t.Id == "hidebook") continue; var before = a.Blocked; a.Blocked = s => mine(s) ?? before?.Invoke(s); }
        }

        void ManorTick()
        {
            if (Town == null) return;
            if (manorMine != null && manorMine.activeSelf != (Save.beachHomes[ManorHome] > 0)) manorMine.SetActive(Save.beachHomes[ManorHome] > 0);
            var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position;
            Town.ManorTick(me, Save.beachHomes[ManorHome] > 0, darkness);
            if (!InCar && Manor.Indoors(me) && Save.First("manor")) Toast("Welcome home. The living room, kitchen, pool terrace and car gallery are all yours to use.");
        }
    }
}
