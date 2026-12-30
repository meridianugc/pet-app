using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The six Summit Street shops from the inside (rooms in WorkplaceRow.cs): walking in and out, what a
    /// customer can do there, and the owner's desk. Your own car goes through the wash, hair color changes in
    /// the barber's chair, and tattoos stay on your skin (Avatar.Ink).
    public partial class Life
    {
        const string RowKey = "row:";
        public bool InRow => bizIn != null && bizIn.StartsWith(RowKey);

        static readonly Dictionary<string, (string boss, string hello, string shift, string move)> RowStaff = new Dictionary<string, (string, string, string, string)>
        {
            ["carwash"] = ("Dez Whitlock", "Best seat on the street. Watch them come out shiny.", "Work the counter for an hour", "Type"),
            ["laundromat"] = ("Mrs. Pell", "Washer five is free, hon. The third dryer runs hot.", "Work the counter for an hour", "Type"),
            ["drycleaners"] = ("Vera Lindqvist", "In by nine, out by five. Mind the steam.", "Work the counter for an hour", "Type"),
            ["diner"] = ("Ruby Castellano", "Sit anywhere you like. The cherry pie just came out.", "Work the till for an hour", "Type"),
            ["barber"] = ("Terrence Boone", "Third chair's open if you want to get cleaned up.", "Work the counter for an hour", "Type"),
            ["tattoo"] = ("Knox Delgado", "Have a look at the flash. Take your time, it's forever.", "Work the counter for an hour", "Type"),
        };

        /// Which way you face as you walk in from the street.
        float RowFace(string id) { var d = Flat(Town.ShopDoor(id) - Town.ShopStand(id)); return d.sqrMagnitude < 0.01f ? 0 : Quaternion.LookRotation(d).eulerAngles.y; }

        /// One picture of the room from its middle, taken over a few frames as you walk in, for its mirrors and metal to reflect.
        static void RowReflect(Workplace room)
        {
            if (room.GetComponentInChildren<ReflectionProbe>(true) != null) return;
            var g = new GameObject("Reflections"); g.transform.SetParent(room.transform, false); g.transform.position = room.P0(9, 1.6f, 6);
            QualitySettings.realtimeReflectionProbes = true;
            var p = g.AddComponent<ReflectionProbe>(); p.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime; p.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting; p.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces;
            p.resolution = 256; p.hdr = false; p.boxProjection = true; p.size = new Vector3(18.6f, 7, 12.6f); p.center = new Vector3(0, 1.4f, 0); p.nearClipPlane = 0.1f; p.farClipPlane = 40; p.shadowDistance = 0; p.importance = 5; p.RenderProbe();
        }

        void EnterRow(string id)
        {
            string key = RowKey + id;
            if (!bizRooms.TryGetValue(key, out var room) || room == null) { room = Ready("shop:" + id); bizRooms[key] = room; DressRow(room, id); }
            Hud.CloseModal();
            bizIn = key; ShopIn = room;
            You.ResetAll(); You.Grid = room.Grid; You.Place(room.Entry, 90); MochiAway = true;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Bounds = room.Bounds;
            Rig.Focus = room.Center; Rig.Yaw = 0; Rig.Pitch = 46; Rig.Distance = 20; Rig.Snap(); Rig.EnterRoom(50);
            RowReflect(room);
            Sfx("ui_open_002", 0.5f);
            if (Save.First("row-" + id)) NpcLine(room.People["boss"], RowStaff[id].hello, 5);
        }

        void LeaveRow()
        {
            string id = bizIn.Substring(RowKey.Length);
            bizIn = null; ShopIn = null;
            You.ResetAll(); You.Grid = null;
            var at = Town.ShopStand(id); You.Place(at, RowFace(id) + 180);
            Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; Rig.Focus = at; Rig.Yaw = 0; Rig.Pitch = 42; Rig.Distance = 22; Rig.FollowTarget = You.transform; Rig.Snap();
        }

        void DressRow(Workplace r, string id)
        {
            var s = Array.Find(Shops, x => x.id == id); var who = RowStaff[id];
            WireShopLift(r, "shop:" + id);
            Func<LifeSave, string> mine = sv => sv.realty.biz.Contains(id) ? null : "Only the owner does that";
            Act Buy() => new Act { Name = "Buy " + s.name + " · $" + s.price.ToString("N0"), Minutes = 2, Line = "I'd like to buy this place.", Blocked = sv => sv.realty.biz.Contains(id) ? "It's already yours" : !CanBuy(sv, s.price) ? ShortBy(sv, s.price) : null, OnDone = l => l.BuyShop(id) };
            r.Exit?.Add(new Act { Name = "Leave", Minutes = 0, OnDone = l => l.LeaveRow() });
            if (r.St.TryGetValue("ceo", out var desk))
            {
                desk.Add(new Act { Name = "Check on the business", Minutes = 15, Move = "Clipboard", Trains = Skill.Business, Xp = 20, Line = "How are we doing today?", Blocked = mine, OnDone = l => l.CheckShop(id) });
                desk.Add(new Act { Name = "Run cash through the register", Minutes = 10, Move = "Count", Blocked = sv => mine(sv) ?? (!sv.dealOn || sv.dirty <= 0 ? "No dirty cash to clean" : sv.realty.tapDay == sv.day * 10 + ShopIndex(id) ? "Already ran it today" : null), OnDone = l => l.ShopWash(id) });
                desk.Add(new Act { Name = "Go over the books", Minutes = 30, Move = "Type", Trains = Skill.Business, Xp = 60, Line = "Let's see where the money goes.", Blocked = mine, Done = "The books balance. You found a few savings." });
                desk.Add(Buy());
            }
            if (r.St.TryGetValue("work", out var work)) work.Add(new Act { Name = who.shift, Minutes = 60, Move = who.move, Trains = Skill.Business, Xp = 40, Also = new[] { (Need.Energy, -6f) }, Line = "Who's next?", Blocked = mine, OnDone = l => l.RowShift(id) });
            if (r.Boss != null)
            {
                r.Boss.Title = who.boss;
                r.Boss.Add(new Act { Name = "Talk to " + who.boss.Replace("Mrs. ", "Mrs.\u00a0").Split(' ')[0], Minutes = 3, Main = Need.Social, Gain = 30, OnDone = l => l.NpcLine(r.People["boss"], l.OwnsShop(id) ? "Good to see you, boss. About $" + s.daily + " a day, steady." : who.hello, 4.5f) });
                r.Boss.Add(Buy());
            }
            void At(string spot, params Act[] acts) { if (r.St.TryGetValue(spot, out var t)) foreach (var a in acts) t.Add(a); }
            At("arcade", new Act { Name = "Play a game · $1", Minutes = 15, Cost = 1, Main = Need.Fun, Gain = 90, Move = "Type", Line = "One more try." });
            switch (id)
            {
                case "carwash": DressCarWash(r, mine, At); break;
                case "laundromat":
                    At("wash", new Act { Name = "Wash a load · $4", Minutes = 30, Cost = 4, Main = Need.Hygiene, Gain = 70, Move = "Repair", Line = "Darks first.", Done = "Clean clothes. You smell like lavender." });
                    At("dry", new Act { Name = "Dry and fold · $3", Minutes = 25, Cost = 3, Main = Need.Hygiene, Gain = 45, Also = new[] { (Need.Fun, 10f) }, Move = "Repair", Done = "Warm towels. Nothing better." });
                    At("buy", new Act { Name = "Drop off your laundry · $18", Minutes = 5, Cost = 18, Main = Need.Hygiene, Gain = 420, Line = "Wash and fold, please.", Done = "Washed, folded and bagged." });
                    At("seat", new Act { Name = "Sit and read a magazine", Minutes = 30, Main = Need.Fun, Gain = 30, Also = new[] { (Need.Energy, 10f) }, Pose = Pose.Sit, Prop = "book" });
                    break;
                case "drycleaners":
                    At("buy", new Act { Name = "Have your clothes pressed · $22", Minutes = 10, Cost = 22, Main = Need.Hygiene, Gain = 200, Also = new[] { (Need.Fun, 30f) }, Line = "Light starch, please.", Done = "Not a crease on you." });
                    At("mirror", new Act { Name = "Try on other clothes", Minutes = 0, OnDone = l => l.OpenWardrobe() });
                    At("press", new Act { Name = "Press the morning's shirts", Minutes = 45, Move = "Wipe", Trains = Skill.Business, Xp = 30, Also = new[] { (Need.Energy, -8f) }, Blocked = mine, OnDone = l => l.RowShift(id) });
                    At("seat", new Act { Name = "Take a seat", Minutes = 20, Main = Need.Energy, Gain = 20, Pose = Pose.Sit, Prop = "phone" });
                    break;
                case "diner":
                    Act Meal(string name, int cost, Need need, float gain, string prop, string line) => new Act { Name = name + " · $" + cost, Minutes = 25, Cost = cost, Main = need, Gain = gain, Also = new[] { (Need.Fun, 20f) }, Pose = Pose.Sit, Prop = prop, Line = line };
                    At("booth", Meal("Burger, fries and a shake", 14, Need.Hunger, 170, "plate", "The usual, please."), Meal("Pancakes", 9, Need.Hunger, 120, "plate", "Extra syrup."), Meal("Coffee and cherry pie", 7, Need.Energy, 60, "mug", "And a slice of the cherry."));
                    At("stool", Meal("Eggs and hash browns", 10, Need.Hunger, 130, "plate", "Over easy."), Meal("Cup of coffee", 3, Need.Energy, 50, "mug", "Black, thanks."), Meal("Slice of pie", 5, Need.Hunger, 70, "plate", "What's good today?"));
                    At("jukebox", new Act { Name = "Play a song · $1", Minutes = 5, Cost = 1, Main = Need.Fun, Gain = 240, Move = "Type", OnDone = l => l.PlayJukebox() });
                    break;
                case "barber":
                    At("hair", new Act { Name = "Fresh cut · $30", Minutes = 30, Cost = 30, Main = Need.Hygiene, Gain = 60, Also = new[] { (Need.Fun, 40f) }, Pose = Pose.Sit, Line = "Clean up the sides, please.", Done = "Sharp. That's a good cut." },
                        new Act { Name = "Hot towel shave · $25", Minutes = 25, Cost = 25, Main = Need.Energy, Gain = 60, Also = new[] { (Need.Hygiene, 50f), (Need.Fun, 30f) }, Pose = Pose.Sit, Line = "That towel is perfect.", Done = "Smooth." },
                        new Act { Name = "Change your hair color · $60", Minutes = 0, App = true, OnDone = l => l.OpenHairDial(r.St["hair"]) });
                    At("cut", new Act { Name = "Cut a customer's hair", Minutes = 40, Move = "Repair", Trains = Skill.Creativity, Xp = 40, Also = new[] { (Need.Energy, -6f), (Need.Social, 20f) }, Line = "Just a trim?", Blocked = mine, OnDone = l => l.RowShift(id) });
                    At("buy", new Act { Name = "Buy pomade · $16", Minutes = 3, Cost = 16, Main = Need.Hygiene, Gain = 300, Done = "Your hair is behaving." });
                    At("seat", new Act { Name = "Wait your turn", Minutes = 20, Main = Need.Social, Gain = 50, Also = new[] { (Need.Energy, 10f) }, Pose = Pose.Sit, Prop = "phone" });
                    break;
                case "tattoo":
                    At("tattoo", new Act { Name = "Get a tattoo · $120", Minutes = 0, App = true, OnDone = l => l.OpenInkDial(r.St["tattoo"]) }, new Act { Name = "Laser one off · $90", Minutes = 0, App = true, Blocked = sv => sv.ink[0] + sv.ink[1] + sv.ink[2] == 0 ? "You don't have a tattoo" : null, OnDone = l => l.OpenInkOff(r.St["tattoo"]) });
                    At("flash", new Act { Name = "Look over the designs", Minutes = 10, Main = Need.Fun, Gain = 100, Trains = Skill.Creativity, Xp = 40, Move = "Point", Line = "That swallow is something." });
                    At("buy", new Act { Name = "Buy a silver ring · $35", Minutes = 3, Cost = 35, Main = Need.Fun, Gain = 400, Done = "Looks good on you." }, new Act { Name = "Buy aftercare balm · $12", Minutes = 3, Cost = 12, Main = Need.Hygiene, Gain = 200 });
                    At("seat", new Act { Name = "Sit on the sofa", Minutes = 20, Main = Need.Energy, Gain = 25, Also = new[] { (Need.Fun, 15f) }, Pose = Pose.Sit, Prop = "phone" });
                    break;
            }
        }

        /// An hour on the floor of a shop you own.
        void RowShift(string id)
        {
            var s = Array.Find(Shops, x => x.id == id);
            Earn(Mathf.RoundToInt(s.daily * (0.12f + SkillLevel(Skill.Business) * 0.015f)), "Shift at " + s.name);
        }

        // ---------- The car wash ----------

        void DressCarWash(Workplace r, Func<LifeSave, string> mine, Action<string, Act[]> at)
        {
            string NoCar(LifeSave sv) => r.Turning != null && r.Turning.YourWay >= 0 ? "Your car's in there now" : InCarNow() ? "Get out of the car first" : null;
            bool InCarNow() => InCar;
            at("buy", new[]
            {
                new Act { Name = "Full wash for your car · $18", Minutes = 2, Cost = 18, Main = Need.Fun, Gain = 300, Line = "The works, please.", Blocked = NoCar, OnDone = l => l.WashMyCar(r) },
                new Act { Name = "Buy a pine air freshener · $4", Minutes = 1, Cost = 4, Main = Need.Fun, Gain = 200, Done = "The car's going to smell like a forest." },
            });
            at("seat", new[] { new Act { Name = "Sit and watch the wash", Minutes = 20, Main = Need.Fun, Gain = 60, Also = new[] { (Need.Energy, 20f) }, Pose = Pose.Sit, Line = "I could watch this all day." } });
            at("panel", new[] { new Act { Name = "Run the wash yourself", Minutes = 30, Move = "Type", Trains = Skill.Business, Xp = 30, Also = new[] { (Need.Fun, 20f) }, Line = "More soap.", Blocked = mine, OnDone = l => l.RowShift("carwash") } });
        }

        /// Your own car, with everything you've fitted to it, rolls through the tunnel next.
        void WashMyCar(Workplace r)
        {
            if (r == null || r.Turning == null) return;
            var holder = new GameObject("Wash car").transform; holder.SetParent(r.transform, false);
            var car = CarForPhoto(holder, PackCurrent());
            r.Turning.WashYours(car, () => { if (ShopIn == r) { Burst(r.P0(16.5f, 1.4f, 7.4f), Hud.Gold); Sfx("ui_confirmation_002", 0.6f); Toast("Your " + CarName(Save.car) + " came out gleaming."); } });
            Destroy(holder.gameObject);
            Toast("They're bringing your car round. Watch the tunnel.");
        }

        // ---------- The barber's chair ----------

        static readonly string[] HairNames = { "Black", "Dark brown", "Chestnut", "Blond", "Copper", "Silver", "Platinum", "Midnight blue" };

        void OpenHairDial(Thing chair)
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < Avatar.HairColors.Length; i++)
            {
                int k = i; bool now = k == Mathf.Abs(Save.hair) % Avatar.HairColors.Length;
                items.Add(new RadialDial.Item
                {
                    Label = HairNames[k], Swatch = Shapes.Hex(Avatar.HairColors[k]), Current = now, Enabled = !now && CanBuy(Save, 60), Sub = now ? "That's your color now" : CanBuy(Save, 60) ? "$60 · about an hour" : ShortBy(Save, 60),
                    Pick = () => You.Enqueue(chair, new Act { Name = "Color your hair", Minutes = 50, Cost = 60, Pose = Pose.Sit, Main = Need.Fun, Gain = 50, Line = HairNames[k] + ". Let's do it.", OnDone = l => { l.Save.hair = k; l.You.Restyle(l.Save); Burst(l.You.Head, Shapes.Hex(Avatar.HairColors[k])); l.Toast(HairNames[k] + " suits you."); if (!l.Shooting) l.Save.Write(); } }),
                });
            }
            Hud.OpenDial("Hair color", items, new RadialDial.Options { Confirm = true });
        }

        // ---------- The tattoo chair ----------

        public static readonly string[] InkNames = { "Swallow", "Rose", "Anchor", "Skull", "Dagger", "Wave", "Compass", "Paw print" };
        static readonly string[] InkPlaces = { "Forearm", "Hand", "Neck" };
        static readonly Sprite[] inkArt = new Sprite[8];

        /// One drawing off the flash sheet, for the wheel.
        static Sprite InkArt(int i)
        {
            var t = Avatar.FlashSheet; if (t == null) return null; float w = t.width / 4f, h = t.height / 2f;
            return inkArt[i] != null ? inkArt[i] : inkArt[i] = Sprite.Create(t, new Rect(i % 4 * w, (1 - i / 4) * h, w, h), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
        }

        /// Only the T-shirt bodies have bare forearms.
        string InkShows(int place) => place == 0 && !Save.body.StartsWith("Casual2") ? "Your sleeves cover this one" : place == 0 ? "Inside of the arm, below the elbow" : place == 1 ? "Across the back of the hand" : "On the side, above the collar";

        void OpenInkDial(Thing chair)
        {
            var items = new List<RadialDial.Item>();
            for (int p = 0; p < 3; p++)
            {
                int place = p, now = Save.ink[p];
                items.Add(new RadialDial.Item { Label = InkPlaces[p], Art = now > 0 ? InkArt(now - 1) : null, Icon = now > 0 ? null : new[] { "ink-arm", "ink-hand", "ink-neck" }[p], Current = now > 0, Sub = InkShows(p) + (now > 0 ? ". Covers your " + InkNames[now - 1].ToLowerInvariant() : ""), Pick = () => OpenInkDesigns(chair, place) });
            }
            Hud.OpenDial("Where's it going?", items, new RadialDial.Options { Confirm = true });
        }

        void OpenInkDesigns(Thing chair, int place)
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < InkNames.Length; i++)
            {
                int k = i; bool now = Save.ink[place] == k + 1, can = CanBuy(Save, 120);
                items.Add(new RadialDial.Item { Label = InkNames[k], Art = InkArt(k), Tag = "$120", Current = now, Enabled = !now && can, Sub = now ? "You have this one there" : can ? InkPlaces[place] + " · black ink" : ShortBy(Save, 120), Pick = () => You.Enqueue(chair, new Act { Name = "Get inked", Minutes = 60, Cost = 120, Pose = Pose.Sit, Main = Need.Fun, Gain = 60, Also = new[] { (Need.Energy, -8f) }, Line = "Okay. I'm ready.", OnDone = l => l.SetInk(place, k + 1) }) });
            }
            Hud.OpenDial(InkPlaces[place], items, new RadialDial.Options { Confirm = true });
        }

        void OpenInkOff(Thing chair)
        {
            var items = new List<RadialDial.Item>();
            for (int p = 0; p < 3; p++)
            {
                int place = p, now = Save.ink[p]; if (now == 0) continue; bool can = CanBuy(Save, 90);
                items.Add(new RadialDial.Item { Label = InkNames[now - 1], Art = InkArt(now - 1), Tag = "$90", Enabled = can, Sub = can ? "Take it off your " + InkPlaces[p].ToLowerInvariant() : ShortBy(Save, 90), Pick = () => You.Enqueue(chair, new Act { Name = "Laser removal", Minutes = 40, Cost = 90, Pose = Pose.Sit, Line = "It was a phase.", OnDone = l => l.SetInk(place, 0) }) });
            }
            Hud.OpenDial("Which one goes?", items, new RadialDial.Options { Confirm = true });
        }

        void SetInk(int place, int design)
        {
            int was = Save.ink[place]; Save.ink[place] = design; You.Restyle(Save);
            Burst(You.Head, Hud.Gold); Sfx("ui_confirmation_002", 0.6f);
            Toast(design > 0 ? InkNames[design - 1] + " on your " + InkPlaces[place].ToLowerInvariant() + ". It's yours for life." : "The " + InkNames[Mathf.Max(0, was - 1)].ToLowerInvariant() + " is gone.");
            if (!Shooting) Save.Write();
        }

        // ---------- The jukebox ----------

        void PlayJukebox()
        {
            var r = ShopIn; if (r == null || !r.St.TryGetValue("jukebox", out var box)) return;
            var from = box.GetComponent<AudioSource>(); if (from == null) { from = box.gameObject.AddComponent<AudioSource>(); from.spatialBlend = 0.6f; from.minDistance = 4; from.maxDistance = 30; from.volume = 0.55f; from.playOnAwake = false; }
            jukeAt = (jukeAt + 1) % JukeSongs.Length; var (file, title) = JukeSongs[jukeAt];
            if (from.clip != null) { from.Stop(); Resources.UnloadAsset(from.clip); }
            from.clip = Resources.Load<AudioClip>("PocketPet/Jukebox/" + file); if (from.clip != null) from.Play();
            Toast("Now playing: " + title);
        }
        int jukeAt = -1;
        /// Songs anyone may use (Resources/PocketPet/Jukebox/CREDITS.txt).
        static readonly (string file, string title)[] JukeSongs = { ("ragtime", "Ragtime! Jazz, Tarush Singhal"), ("jazzy", "Jazzy Blues, LushoGames"), ("swing", "Catchy Swing, Doge"), ("blues", "Blues, Pro Sensory") };
    }
}
