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
        GameObject manorMine; Thing manorDesk; bool manorWired;
        readonly System.Collections.Generic.List<Thing> manorUse = new System.Collections.Generic.List<Thing>();

        /// A glass shower: a stone tray, a tiled back, three panes of glass and a brass rain head. It opens toward +z.
        internal static Kit ShowerKit()
        {
            var sk = new Kit(); var tile = PocketPet.Surf.Get("tile", "#DCE3E2"); var brass = Shapes.Mat(Shapes.Hex("#B8935A"), 0.85f); var pane = PocketPet.Town.SeeThrough(new Color(0.81f, 0.9f, 0.92f, 0.22f));
            Vector3 L(float x, float y, float z) => new Vector3(x, y, z);
            sk.Box(tile, L(0, 0.04f, 0), L(1.1f, 0.08f, 1.1f)); sk.Box(tile, L(0, 1.1f, -0.52f), L(1.1f, 2.2f, 0.08f));
            foreach (int e in new[] { -1, 1 }) { sk.Box(pane, L(e * 0.53f, 1.1f, 0), L(0.02f, 2.04f, 1.0f)); sk.Box(brass, L(e * 0.53f, 1.1f, 0.52f), L(0.03f, 2.1f, 0.03f)); }
            sk.Box(pane, L(-0.27f, 1.1f, 0.52f), L(0.5f, 2.04f, 0.02f)); sk.Box(brass, L(0, 2.14f, 0.52f), L(1.09f, 0.03f, 0.03f));
            sk.Tube(brass, L(0, 1.0f, -0.46f), L(0, 2.05f, -0.46f), 0.014f, 8); sk.Tube(brass, L(0, 2.05f, -0.46f), L(0, 2.05f, -0.1f), 0.014f, 8); sk.Cyl(brass, L(0, 2.0f, -0.1f), 0.13f, 0.03f, 18);
            return sk;
        }

        void SetUpManor()
        {
            Func<LifeSave, string> mine = s => BeachHomeUse(s, ManorHome);
            var use = manorUse;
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
            Piece("cabinetBedDrawer", Polar(329.5f, 24.2f), 30.5f, new Vector3(1.3f, 0.86f, 0.5f));
            Spot("manordresser", "Dresser", Polar(329.5f, 24.2f), new Vector3(1.4f, 1.6f, 1.2f), Polar(325.6f, 24.2f));
            var stall = Polar(329.4f, 28.3f); stall.y = Manor.Top; ShowerKit().Build(manorMine.transform, "Shower", true, true).transform.SetPositionAndRotation(stall, Quaternion.Euler(0, 210.5f, 0)); Manor.Extra.Add(new Rect(stall.x - 0.55f, stall.z - 0.55f, 1.1f, 1.1f));
            Spot("manorshower", "Glass shower", Polar(329.4f, 28.3f), new Vector3(1.2f, 2.1f, 1.2f), Polar(325.9f, 28.3f));
            // Mail by the stairs, and a bowl for Mochi.
            var rackAt = Polar(219.4f, 20.8f); rackAt.y = Manor.Top; Workplace.MailRack(manorMine.transform, rackAt, Out(219.4f), false);
            Spot("mail", "Mail", rackAt, new Vector3(0.7f, 1.9f, 0.7f), Polar(219.4f, 22.2f));
            var bowls = Piece("bowls", Polar(204.6f, 21.2f), Out(204.6f), new Vector3(0.72f, 0.16f, 0.36f), false);
            BowlHere(Spot("bowl", "Mochi's bowl", bowls.transform.position, new Vector3(0.9f, 0.5f, 0.6f), Polar(205, 22.4f)));
            Piece("toilet", Polar(329.8f, 26.4f), 30.5f, new Vector3(0.5f, 0.8f, 0.7f));
            Spot("manortoilet", "Toilet", Polar(329.8f, 26.4f), new Vector3(0.7f, 1, 0.9f), Polar(326.2f, 26.4f));
        }

        /// Copied from Maple Lane once everything there has its acts, and only for whoever owns this place.
        void WireManor()
        {
            manorWired = true; Func<LifeSave, string> mine = s => BeachHomeUse(s, ManorHome); var own = new System.Collections.Generic.HashSet<Act>();
            foreach (var t in manorUse) foreach (var a in t.Acts) own.Add(a);
            SameAsMaple(manorUse);
            foreach (var t in manorUse) foreach (var a in t.Acts) { if (own.Contains(a)) continue; var before = a.Blocked; a.Blocked = s => mine(s) ?? before?.Invoke(s); }
        }

        void ManorTick()
        {
            if (Town == null) return; LabTick(); SuitSpotTick(); WingsTick(); FreedTick(Mathf.Min(Time.deltaTime, 0.1f)); MochiTick();
            if (!manorWired && Save.beachHomes[ManorHome] > 0) WireManor();
            if (manorMine != null && manorMine.activeSelf != (Save.beachHomes[ManorHome] > 0)) manorMine.SetActive(Save.beachHomes[ManorHome] > 0);
            var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position;
            Town.ManorTick(me, Save.beachHomes[ManorHome] > 0, darkness);
            if (!InCar && Manor.Indoors(me) && Save.First("manor")) Toast("Welcome home. The living room, kitchen, pool terrace and car gallery are all yours to use.");
        }
    }
}
