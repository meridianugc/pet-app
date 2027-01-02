using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Build 7, life in Sverige: six Swedish businesses (walk in, or buy and run them from home
    /// in the Empire app), six homes (Realty app, Sverige tab) with the hidden stair down to your
    /// one shared vault, fika counters, a korv stand, the archipelago boat, the lake sauna, and
    /// up north dog sleds, snowmobiles, reindeer, the ice hotel and northern-lights photos.
    public partial class Life
    {
        public static readonly string[] SwedenBiz = { "fika", "krogen", "skargard", "nordstjarna", "norrsken", "bryggeri" };
        static int SwedenNightly(int i) => Norrhamn.HomePrice[i] / 170;
        Car skBoat, skBoatOld;
        Thing skBoatThing;

        Thing SpotThing(Transform parent, string id, string title, Aurelia.DoorSpot d, Vector3 size)
        {
            var go = new GameObject(title);
            go.transform.SetParent(parent, false);
            go.transform.position = d.Door;
            go.transform.rotation = Quaternion.Euler(0, d.Face + 180, 0);
            var t = go.AddComponent<Thing>();
            t.Id = id; t.Title = title; t.Stand = d.Stand; t.Face = d.Face;
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, size.y / 2, 0.3f); box.size = size;
            return t;
        }

        /// Hooks up Norrhamn's doors, counters, jobs and the boat once the city is built.
        void WireSweden(Abroad.Land land)
        {
            foreach (var id in SwedenBiz)
            {
                var site = Town.Site(id);
                if (site == null || !Norrhamn.Doors.TryGetValue(id, out var d) || !d.Ok) continue;
                site.Door = d.Door; site.Stand = d.Stand; site.Face = d.Face;
                MakeBizDoor(site, land.Root);
            }
            for (int i = 0; i < 5; i++)
                if (Norrhamn.Doors.TryGetValue("home" + i, out var d) && d.Ok) SwedenHomeDoor(land, i, d);

            foreach (var (kind, d) in Norrhamn.Counters)
            {
                if (!d.Ok) continue;
                var t = SpotThing(land.Root, "counter" + kind + d.Door.x, SwedenCounterTitle(kind), d, new Vector3(2.2f, 2.4f, 1.2f));
                foreach (var a in SwedenCounterActs(kind)) t.Add(a);
            }

            if (Norrhamn.Jobs.TryGetValue("ferry", out var fj))
            {
                var t = SpotThing(land.Root, "ferryjob", "Archipelago ferry", fj, new Vector3(2.4f, 2, 1.2f));
                t.Add(new Act { Name = "Work a shift as a deckhand · $150 + tips", Minutes = 240, Main = Need.Fun, Gain = 15, Also = new[] { (Need.Energy, -20f) }, Trains = Skill.Fitness, Xp = 80, Anim = "pickup", Line = "Lines off! Next stop the islands.",
                    Blocked = s => s.minute < 8 * 60 || s.minute > 18 * 60 ? "Ferries leave between 8 AM and 6 PM" : s.guideDay == s.day ? "One shift a day" : null,
                    OnDone = l => { l.Save.guideDay = l.Save.day; int tips = 15 + Mathf.RoundToInt(UnityEngine.Random.value * 50); l.Earn(150 + tips, "Ferry shift"); l.Toast("Four runs out to the islands and back. $150 plus $" + tips + " in tips. Tack så mycket!"); } });
                t.Add(new Act { Name = "Ride the ferry around the islands · $12", Minutes = 90, Cost = 12, Main = Need.Fun, Gain = 30, Also = new[] { (Need.Social, 10f) }, Pose = Pose.Sit, Line = "Look at all those little red houses." });
            }
            if (Norrhamn.Jobs.TryGetValue("forest", out var fo))
            {
                var t = SpotThing(land.Root, "forestjob", "Forestry yard", fo, new Vector3(2.4f, 2, 1.2f));
                t.Add(new Act { Name = "Plant spruce saplings · $160", Minutes = 240, Main = Need.Fun, Gain = 10, Also = new[] { (Need.Energy, -25f), (Need.Hygiene, -20f) }, Trains = Skill.Fitness, Xp = 80, Anim = "pickup", Line = "Five hundred trees before lunch.",
                    Blocked = s => s.minute < 7 * 60 || s.minute > 15 * 60 ? "The crew heads out between 7 AM and 3 PM" : s.harvestDay == s.day ? "One outdoor shift a day" : null,
                    OnDone = l => { l.Save.harvestDay = l.Save.day; l.Earn(160, "Tree planting"); l.Toast("Muddy boots and a forest that'll outlive you. +$160."); } });
                t.Add(new Act { Name = "Pick lingonberries in the woods", Minutes = 60, Main = Need.Fun, Gain = 25, Also = new[] { (Need.Hunger, 10f) }, Anim = "pickup", Line = "A whole bucket of red." });
            }
            if (Norrhamn.Jobs.TryGetValue("sauna", out var sa))
            {
                var t = SpotThing(land.Root, "lakesauna", "Lake sauna", sa, new Vector3(2, 2.4f, 1.2f));
                t.Add(new Act { Name = "Sauna, then jump in the lake", Minutes = 45, Main = Need.Hygiene, Gain = 80, Also = new[] { (Need.Energy, 30f), (Need.Fun, 40f) }, Anim = "idle", Line = "Ninety degrees in here... and into the lake!", Done = "You've never felt this awake." });
            }

            // The boat rental beside the archipelago office.
            if (Norrhamn.Doors.TryGetValue("skargard", out var sk) && sk.Ok)
            {
                var spot = new Aurelia.DoorSpot { Door = sk.Door + new Vector3(3.4f, 0, 0), Stand = sk.Stand + new Vector3(3.4f, 0, 0), Face = sk.Face, Ok = true };
                var t = SpotThing(land.Root, "skboat", "Boat rental", spot, new Vector3(1.6f, 2, 1));
                t.Add(new Act { Name = "Rent a motorboat · $90", Minutes = 1, Cost = 90, Line = "Out to the archipelago!", Blocked = s => boating ? "You're already out on the water" : null, OnDone = l => l.StartSkBoat(true) });
            }
        }

        /// Gothenburg, Malmö and Copenhagen: the home with its door, and the cafés.
        void WireNorthCity(Abroad.Land land, EuroCity city)
        {
            for (int i = 0; i < Norrhamn.HomeNames.Length; i++) if (Norrhamn.HomeLand(i) == land.Id && city.Doors.TryGetValue("home" + i, out var h) && h.Ok) SwedenHomeDoor(land, i, h);
            foreach (var (kind, d, name) in city.Counters) { if (!d.Ok) continue; var t = SpotThing(land.Root, "counter" + kind + d.Door.x, name, d, new Vector3(2.2f, 2.4f, 1.2f)); foreach (var a in SwedenCounterActs(kind)) t.Add(a); }
        }

        /// Kiruvik: the fell cabin, the café, the kennel, snowmobiles, reindeer, the ice hotel,
        /// the church and a lookout for the northern lights.
        void WireNorrlandLife(Abroad.Land land)
        {
            WireRally(land);
            var root = land.Root;
            if (Norrland.Doors.TryGetValue("home5", out var h5) && h5.Ok) SwedenHomeDoor(land, 5, h5);
            if (Norrland.Doors.TryGetValue("cafe", out var cf) && cf.Ok)
            {
                var t = SpotThing(root, "northcafe", "Kaffe & Bulle", cf, new Vector3(2.2f, 2.4f, 1.2f));
                foreach (var a in SwedenCounterActs("fika")) t.Add(a);
                t.Add(new Act { Name = "Hot lingonberry drink · $4", Minutes = 10, Cost = 4, Main = Need.Energy, Gain = 10, Also = new[] { (Need.Fun, 8f) }, Anim = "idle", Line = "Warms you right down to your boots." });
            }
            Aurelia.DoorSpot At(Vector3 p, float face) => new Aurelia.DoorSpot { Door = p, Stand = p, Face = face, Ok = true };

            var ken = SpotThing(root, "kennel", "Husky kennel", At(Norrland.Kennel + new Vector3(0, 0, -3), 0), new Vector3(2.4f, 2, 1.2f));
            ken.Add(new Act { Name = "Dog sled ride over the lake · $180", Minutes = 90, Cost = 180, Main = Need.Fun, Gain = 70, Also = new[] { (Need.Social, 15f) }, Pose = Pose.Sit, Line = "Hike! Hike!", Done = "Twelve huskies, a frozen lake and nothing but the sound of the runners." });
            ken.Add(new Act { Name = "Run the dogs for the kennel · $170", Minutes = 180, Main = Need.Fun, Gain = 40, Also = new[] { (Need.Energy, -20f) }, Trains = Skill.Fitness, Xp = 80, Anim = "idle", Line = "Easy, Loki. Easy...",
                Blocked = s => s.minute < 8 * 60 || s.minute > 17 * 60 ? "The mushers go out between 8 AM and 5 PM" : s.northDay == s.day ? "One job up here a day" : null,
                OnDone = l => { l.Save.northDay = l.Save.day; l.Earn(170, "Kennel job"); l.Toast("Two teams run and fed. Sara pays you $170 and the puppies say goodbye."); } });
            ken.Add(new Act { Name = "Cuddle the husky puppies", Minutes = 20, Main = Need.Fun, Gain = 45, Also = new[] { (Need.Social, 20f) }, Anim = "pickup", Line = "Look at their blue eyes!" });

            var hut = SpotThing(root, "snowmo", "Snowmobile hut", At(Norrland.SnowmobileHut + new Vector3(0, 0, -3), 0), new Vector3(2.4f, 2, 1.2f));
            hut.Add(new Act { Name = "Rent a snowmobile · $120", Minutes = 1, Cost = 120, Line = "Full throttle up the fell.", Blocked = s => renting ? "You already have one" : null, OnDone = l => l.StartSnowmobile(land) });

            var pen = SpotThing(root, "reindeer", "Reindeer meadow", At(Norrland.ReindeerPen + new Vector3(0, 0, -14), 0), new Vector3(2.4f, 2, 1.2f));
            pen.Add(new Act { Name = "Feed the reindeer · $15", Minutes = 20, Cost = 15, Main = Need.Fun, Gain = 30, Anim = "pickup", Line = "Lichen, your favorite." });
            pen.Add(new Act { Name = "Help the herders · $130", Minutes = 180, Main = Need.Fun, Gain = 25, Also = new[] { (Need.Energy, -18f) }, Trains = Skill.Fitness, Xp = 60, Anim = "idle", Line = "Round them up slow and quiet.",
                Blocked = s => s.minute < 8 * 60 || s.minute > 16 * 60 ? "Herding starts between 8 AM and 4 PM" : s.northDay == s.day ? "One job up here a day" : null,
                OnDone = l => { l.Save.northDay = l.Save.day; l.Earn(130, "Reindeer herding"); l.Toast("Four hundred reindeer moved to the winter grazing. +$130 and a cup of boiled coffee by the fire."); } });

            var ice = SpotThing(root, "icehotel", "Ishotellet", At(Norrland.IceHotel + new Vector3(0, 0, 1.4f), 180), new Vector3(4, 2.6f, 1.2f));
            ice.Add(new Act { Name = "Sleep in the ice hotel · $450", Minutes = 480, Cost = 450, Main = Need.Energy, Gain = 14, UntilFull = true, Pose = Pose.Lie, Asleep = true, Line = "Minus five in here. Reindeer skins and a good sleeping bag.", Done = "You slept in a room made of ice. Hot lingonberry juice at the door." });
            ice.Add(new Act { Name = "A drink at the ice bar · $14", Minutes = 20, Cost = 14, Main = Need.Fun, Gain = 25, Also = new[] { (Need.Social, 15f) }, Anim = "idle", Line = "Even the glass is made of ice." });
            ice.Add(new Act { Name = "Carve ice for the new suites · $180", Minutes = 240, Main = Need.Fun, Gain = 20, Also = new[] { (Need.Energy, -20f) }, Trains = Skill.Creativity, Xp = 90, Anim = "pickup", Line = "Chisel, chisel... a reindeer!",
                Blocked = s => s.minute < 8 * 60 || s.minute > 16 * 60 ? "The carvers work 8 AM to 4 PM" : s.northDay == s.day ? "One job up here a day" : null,
                OnDone = l => { l.Save.northDay = l.Save.day; l.Earn(180, "Ice carving"); l.Toast("Your ice reindeer guards suite 12 now. +$180."); } });

            var church = SpotThing(root, "northchurch", "Kiruna church", At(Norrland.ChurchDoor, 0), new Vector3(2.4f, 2.6f, 1));
            church.Add(new Act { Name = "Light a candle", Minutes = 10, Main = Need.Fun, Gain = 10, Also = new[] { (Need.Social, 5f) }, Anim = "idle", Line = "So quiet in here." });

            var look = SpotThing(root, "auroralook", "Northern lights lookout", At(land.W(-580, 0, -100), 180), new Vector3(2, 2, 1.2f));
            look.Add(new Act { Name = "Watch the northern lights", Minutes = 30, Main = Need.Fun, Gain = 60, Also = new[] { (Need.Social, 5f) }, Pose = Pose.Sit, Line = "Look, it's moving!",
                Blocked = s => Norrland.Sky == null || Norrland.Sky.Strength < 0.3f ? "Come back after dark (about 8 PM to 4 AM)" : null });
            look.Add(new Act { Name = "Photograph the northern lights", Minutes = 20, Trains = Skill.Creativity, Xp = 50, Anim = "idle", Line = "Long exposure... hold still...",
                Blocked = s => Norrland.Sky == null || Norrland.Sky.Strength < 0.3f ? "Come back after dark (about 8 PM to 4 AM)" : s.auroraDay == s.day ? "You got tonight's shot" : null,
                OnDone = l => { l.Save.auroraDay = l.Save.day; l.Save.auroraPhotos++; int pay = l.Save.auroraPhotos == 1 ? 600 : 250; l.Earn(pay, "Aurora photo"); l.Toast("Green ribbons over the frozen lake. A travel magazine buys it for $" + pay + "."); } });
        }

        void SwedenHomeDoor(Abroad.Land land, int i, Aurelia.DoorSpot d)
        {
            int k = i;
            string name = Norrhamn.HomeNames[i];
            var t = SpotThing(land.Root, "swedenhome" + i, name, d, new Vector3(2.2f, 2.6f, 1.2f));
            t.Add(new Act { Name = "About this home", Minutes = 0, OnDone = l => l.Toast(l.SwedenHomeAbout(k)) });
            t.Add(new Act { Name = "Buy " + name + " · $" + Norrhamn.HomePrice[i].ToString("N0"), Minutes = 5, Line = "Vi tar det! We'll take it.", Blocked = s => s.swedenHomes[k] > 0 ? "It's yours" : !CanBuy(s, Norrhamn.HomePrice[k]) ? ShortBy(s, Norrhamn.HomePrice[k]) : null, OnDone = l => l.BuySwedenHome(k) });
            t.Add(new Act { Name = "Sleep here tonight", Minutes = 480, Main = Need.Energy, Gain = 14, UntilFull = true, Pose = Pose.Lie, Asleep = true, Line = "God natt...", Done = "God morgon! Coffee and a cardamom bun.", Blocked = s => SwedenHomeUse(s, k) });
            t.Add(new Act { Name = "Cook a Swedish dinner", Minutes = 60, Main = Need.Hunger, Gain = 60, Also = new[] { (Need.Fun, 15f) }, Trains = Skill.Cooking, Xp = 50, Anim = "pickup", Line = "Meatballs, mash and lingonberries.", Blocked = s => SwedenHomeUse(s, k) });
            t.Add(new Act { Name = "Have friends over for fika · $60", Minutes = 90, Cost = 60, Main = Need.Social, Gain = 75, Also = new[] { (Need.Fun, 40f), (Need.Hunger, 25f) }, Trains = Skill.Charisma, Xp = 40, Anim = "victory", Line = "Coffee's on. Who wants a bun?", Blocked = s => SwedenHomeUse(s, k) });
            t.Add(new Act { Name = "Shower and freshen up", Minutes = 20, Main = Need.Hygiene, Gain = 70, Also = new[] { (Need.Bladder, 60f) }, Anim = "idle", Line = "Much better.", Blocked = s => SwedenHomeUse(s, k) });
            t.Add(new Act { Name = "Rent it to vacationers", Minutes = 1, Blocked = s => s.swedenHomes[k] == 0 ? "You don't own it" : s.swedenHomes[k] == 2 ? "Already rented out" : null, OnDone = l => { l.Save.swedenHomes[k] = 2; l.Toast(name + " is listed: about $" + SwedenNightly(k).ToString("N0") + " a night, paid every morning."); } });
            t.Add(new Act { Name = "Take it off the rental site", Minutes = 1, Blocked = s => s.swedenHomes[k] != 2 ? "It isn't rented out" : null, OnDone = l => { l.Save.swedenHomes[k] = 1; l.Toast(name + " is all yours again."); } });
            HomeDoorActs(t, "sweden" + k);
        }

        static string SwedenCounterTitle(string kind) => kind == "fika" ? "Café" : kind == "korv" ? "Korv stand" : kind == "glass" ? "Ice cream kiosk" : "Sandwich counter";

        static IEnumerable<Act> SwedenCounterActs(string kind)
        {
            switch (kind)
            {
                case "fika":
                    yield return new Act { Name = "Fika: coffee and a cinnamon bun · $6", Minutes = 20, Cost = 6, Main = Need.Hunger, Gain = 20, Also = new[] { (Need.Energy, 10f), (Need.Social, 8f) }, Pose = Pose.Sit, Line = "Time for fika.", Done = "The best part of a Swedish day." };
                    yield return new Act { Name = "Slice of princess cake · $8", Minutes = 10, Cost = 8, Main = Need.Fun, Gain = 18, Also = new[] { (Need.Hunger, 12f) }, Pose = Pose.Sit, Line = "So green. So much cream." };
                    break;
                case "korv":
                    yield return new Act { Name = "Hot dog with shrimp salad · $5", Minutes = 5, Cost = 5, Main = Need.Hunger, Gain = 28, Anim = "idle", Line = "Yes, shrimp on a hot dog. Trust them.", Done = "Weirdly perfect." };
                    yield return new Act { Name = "Hot dog in a bun · $3", Minutes = 5, Cost = 3, Main = Need.Hunger, Gain = 22, Anim = "idle", Line = "Mustard and crispy onions." };
                    break;
                case "meatballs":
                    yield return new Act { Name = "Meatballs, mash and lingonberries · $16", Minutes = 25, Cost = 16, Main = Need.Hunger, Gain = 55, Also = new[] { (Need.Fun, 8f) }, Pose = Pose.Sit, Line = "Better than the furniture store's." };
                    yield return new Act { Name = "Fish of the day · $22", Minutes = 30, Cost = 22, Main = Need.Hunger, Gain = 60, Also = new[] { (Need.Fun, 12f) }, Pose = Pose.Sit, Line = "It was swimming this morning." };
                    break;
                case "smorrebrod":
                    yield return new Act { Name = "Smørrebrød with roast beef and crispy onions · $14", Minutes = 20, Cost = 14, Main = Need.Hunger, Gain = 45, Also = new[] { (Need.Fun, 10f) }, Pose = Pose.Sit, Line = "Knife and fork. It's the law here." };
                    yield return new Act { Name = "Three kinds of herring · $12", Minutes = 20, Cost = 12, Main = Need.Hunger, Gain = 38, Pose = Pose.Sit, Line = "Skål!" };
                    break;
                case "glass":
                    yield return new Act { Name = "Soft-serve with sprinkles · $4", Minutes = 5, Cost = 4, Main = Need.Fun, Gain = 15, Also = new[] { (Need.Hunger, 8f) }, Anim = "idle", Line = "Even when it's cold out." };
                    break;
                default:
                    yield return new Act { Name = "Open shrimp sandwich · $12", Minutes = 15, Cost = 12, Main = Need.Hunger, Gain = 40, Also = new[] { (Need.Fun, 6f) }, Pose = Pose.Sit, Line = "A mountain of shrimp, egg and dill." };
                    yield return new Act { Name = "Pickled herring plate · $9", Minutes = 15, Cost = 9, Main = Need.Hunger, Gain = 32, Pose = Pose.Sit, Line = "When in Sverige..." };
                    break;
            }
        }

        string SwedenHomeUse(LifeSave s, int k) => s.swedenHomes[k] == 0 ? "You don't own it" : s.swedenHomes[k] == 2 ? "Vacationers are staying here (take it off the rental site first)" : null;

        string SwedenHomeAbout(int k)
        {
            int st = Save.swedenHomes[k];
            return Norrhamn.HomeNames[k] + ": " + Norrhamn.HomeAbout[k] + " "
                + (st == 0 ? "$" + Norrhamn.HomePrice[k].ToString("N0") + ". Live in it, or rent it out for about $" + SwedenNightly(k).ToString("N0") + " a night."
                : st == 1 ? "Yours. A hidden stair goes down to your vault."
                : "Yours, rented to vacationers: about $" + SwedenNightly(k).ToString("N0") + " a night.");
        }

        void BuySwedenHome(int k)
        {
            if (Save.swedenHomes[k] > 0 || !CanBuy(Save, Norrhamn.HomePrice[k])) return;
            PayBusiness(Norrhamn.HomePrice[k], Norrhamn.HomeNames[k]);
            Save.swedenHomes[k] = 1;
            JustBought("sweden" + k);
            Dash.PinsChanged();
            Sfx("jingle_skill", 0.7f);
            if (You != null) Burst(You.Head, Shapes.Hex("#E0B330"));
            Toast(Norrhamn.HomeNames[k] + " is yours! Sleep, cook and have friends over, or rent it to vacationers. There's a hidden stair down to your vault.");
        }

        /// Every morning at 9: rent from the Swedish homes you've listed.
        void SwedenHomesPayout()
        {
            Save.swedenPaidDay = Save.day;
            int total = 0, nights = 0;
            for (int i = 0; i < Save.swedenHomes.Length; i++)
            {
                if (Save.swedenHomes[i] != 2) continue;
                bool weekend = Save.day % 7 == 0 || Save.day % 7 >= 5;
                if (UnityEngine.Random.value > (weekend ? 0.95f : 0.7f)) continue;
                total += Mathf.RoundToInt(SwedenNightly(i) * (weekend ? 1.3f : 1f)); nights++;
            }
            if (total <= 0) return;
            Save.money += total;
            Save.swedenTotal += total;
            Toast("Swedish vacation rentals: " + nights + (nights == 1 ? " home" : " homes") + " booked last night, +$" + total.ToString("N0") + ".");
        }

        void SwedenTick()
        {
            CityDealerTick(); FarHomesTick(); ParisTick(); RallyTick(); CityLiftTick(); LapTick(); ForestTick(); TougeTick(); HakoneTick(); AlpsTick(); ZermattTick(); LondonTick(); TokyoTick(); AlbionTick(); HighlandTick(); ScotlandTick(); VaultTick(); ViennaTick(); SalzburgTick(); PragueTick(); BudapestTick(); WarsawTick(); KrakowTick(); NewYorkTick(); DubaiTick(); BarcelonaTick(); MadridTick(); SevilleTick(); IbizaTick(); LisbonTick(); PortoTick(); OsloTick(); BergenTick(); HelsinkiTick(); ReykjavikTick(); AthensTick(); SantoriniTick(); DubrovnikTick(); BelgradeTick(); BucharestTick(); IstanbulTick(); VesuviusTick(); ModenaTick(); CapitalTick(); KyivTick(); RioTick(); VegasTick(); CancunTick(); BangkokTick(); SydneyTick();
            if (Save.swedenHomes != null && Save.minute >= 9 * 60 + 2 && Save.swedenPaidDay != Save.day) SwedenHomesPayout();
            WestHomesTick();
        }

        // ---------- Boats and snowmobiles ----------

        static readonly Car.Model SkBoatModel = new Car.Model { Brand = "Skärgård", Name = "Motorboat", Kit = "built", Price = 90, TopSpeed = 18, Accel = 5f, Grip = 1f, Paint = "#F2F0EA", Boat = true, Build = c => BuildSpeedboat(c) };

        void StartSkBoat(bool fromDock)
        {
            if (InCar || boating) return;
            if (skBoat == null)
            {
                skBoat = Car.Spawn(transform, SkBoatModel, Norrhamn.BoatAt, Norrhamn.BoatYaw);
                skBoat.SetUpSound();
            }
            if (fromDock) { skBoat.transform.SetPositionAndRotation(Norrhamn.BoatAt, Quaternion.Euler(0, Norrhamn.BoatYaw, 0)); skBoat.Stop(); }
            if (skBoatThing != null) skBoatThing.gameObject.SetActive(false);
            boatOld = MyCar;
            MyCar = skBoat;
            boating = true;
            skBoat.Fuel = 100;
            EnterCar();
            if (fromDock) Toast("Head east past Djurö to the archipelago. Pull up to any islet or jetty and step off; the boat waits for you.");
        }

        /// Where you step off the motorboat: the nearest dry ground you can stand on.
        Vector3 ShoreNear(Vector3 p)
        {
            for (float r = 2; r < 40; r += 2)
                for (int a = 0; a < 16; a++)
                {
                    float ang = a * Mathf.PI / 8;
                    var q = new Vector2(p.x + Mathf.Cos(ang) * r, p.z + Mathf.Sin(ang) * r);
                    if (Abroad.Walkable(q)) return new Vector3(q.x, Abroad.H(q.x, q.y), q.y);
                }
            return p.x > 3500 ? Shore(West.S(p.x, p.z).x, West.C(West.S(p.x, p.z).x) - 60) : Norrhamn.BoatAt + new Vector3(0, 0, 18);
        }

        /// After stepping off the motorboat: a tap spot on the shore to take it back out.
        void ParkSkBoat(Vector3 landing)
        {
            if (skBoatThing == null)
            {
                var go = new GameObject("Your motorboat");
                go.transform.SetParent(Abroad.Sweden.Root, false);
                skBoatThing = go.AddComponent<Thing>();
                skBoatThing.Id = "skboatback"; skBoatThing.Title = "Your motorboat";
                var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, 0.8f, 0); box.size = new Vector3(1.6f, 1.6f, 1.6f);
                skBoatThing.Add(new Act { Name = "Take the boat back out", Minutes = 0, Blocked = s => boating ? "You're already on the water" : null, OnDone = l => l.StartSkBoat(false) });
            }
            skBoatThing.gameObject.SetActive(true);
            skBoatThing.transform.position = landing;
            var to = skBoat != null ? skBoat.transform.position - landing : Vector3.forward; to.y = 0;
            skBoatThing.Stand = landing; skBoatThing.Face = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        }

        void StartSnowmobile(Abroad.Land land)
        {
            if (InCar || renting) return;
            var spec = SledModels[UnityEngine.Random.Range(0, SledModels.Length)];
            rentHome = MyCar;
            rental = Car.Spawn(transform, spec, Norrland.SnowmobileHut + new Vector3(6, 0, -8), 90);
            rental.Fuel = 100;
            rental.SetUpSound();
            rental.Running = false;
            rental.Bumped += v => { Sfx("ui_error_004", 0.5f); Buzz(); };
            MyCar = rental;
            renting = true;
            EnterCar();
            Toast("A " + spec.Name + " for the day. Ride the frozen lake and up the fells; it goes back when you take the train.");
        }

        // ---------- Realty: the Sverige tab ----------

        void SwedenHomesTab(RectTransform body)
        {
            for (int i = 0; i < Norrhamn.HomeNames.Length; i++)
            {
                int k = i, col = i % 3, row = i / 3;
                int st = Save.swedenHomes[i];
                var card = Hud.Card("Home", body, new Color(1, 1, 1, 0.07f));
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(col * 418, -40 - row * 262), new Vector2(406, 250));
                var band = Ui.Panel("Band", card.transform, Shapes.Hex(k == 4 ? "#3F6E8E" : k == 5 ? "#2A3A5A" : k == 3 ? "#4E7A4A" : "#6E9CB8"), false, 1.6f);
                Ui.Place(band.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -12), new Vector2(382, 56));
                var house = Ui.Panel("House", band.transform, Shapes.Hex(k == 2 ? "#E6C566" : k == 3 || k == 4 ? "#8E2A20" : k == 5 ? "#8A6A4A" : "#D9B27A"), false, 1f);
                Ui.Place(house.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(150, 8), new Vector2(k == 1 ? 60 : 100, k == 1 ? 44 : 32));
                var top = Ui.Panel("Roof", band.transform, Shapes.Hex(k == 0 || k == 1 ? "#6E9C8A" : "#2B2B2E"), false, 1f);
                Ui.Place(top.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(146, k == 1 ? 52 : 40), new Vector2(k == 1 ? 68 : 108, 8));
                var n = Ui.Label("Name", card.transform, Norrhamn.HomeNames[i], 23, Color.white, true, TextAnchor.UpperLeft);
                Ui.Place(n.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -76), new Vector2(380, 30));
                string info = Norrhamn.HomeWhere[i] + "\n" + (st == 0 ? "$" + Norrhamn.HomePrice[i].ToString("N0") : st == 1 ? "Yours  ·  vault stair inside" : "Yours  ·  rented to vacationers")
                    + "\nAbout $" + SwedenNightly(i).ToString("N0") + " a night as a vacation rental";
                var d = Ui.Label("Info", card.transform, info, 17, Hud.Muted, false, TextAnchor.UpperLeft);
                Ui.Place(d.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -108), new Vector2(380, 72));
                string label = st == 0 ? "Buy" : st == 1 ? "Rent it out" : "Stop renting";
                bool ok = st > 0 || CanBuy(Save, Norrhamn.HomePrice[i]);
                var b = Hud.Pill(card.transform, label, ok ? Hud.Mint : new Color(1, 1, 1, 0.1f), ok ? Hud.Ink : Hud.Muted, 19, () =>
                {
                    if (Save.swedenHomes[k] == 0) { if (CanBuy(Save, Norrhamn.HomePrice[k])) BuySwedenHome(k); else { Toast(ShortBy(Save, Norrhamn.HomePrice[k]), true); return; } }
                    else Save.swedenHomes[k] = Save.swedenHomes[k] == 1 ? 2 : 1;
                    OpenRealtyApp(5);
                });
                Ui.Place((RectTransform)b.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 12), new Vector2(186, 50));
                var go = Hud.Pill(card.transform, "Go there", new Color(1, 1, 1, 0.12f), Color.white, 19, () =>
                {
                    Hud.CloseModal();
                    string need = Norrhamn.HomeLand(k), town = CityOf(need);
                    if (Abroad.Here == null || Abroad.Here.Id != need)
                    {
                        Toast(need == "sweden" ? "It's in Stockholm. Fly there from Maple International (Travel app)." : "It's in " + town + ". Take the train from Stockholm Centralen (Travel app).", false);
                        return;
                    }
                    var doors = DoorsOf(need);
                    if (doors.TryGetValue("home" + k, out var dd) && dd.Ok) SetWaypoint(dd.Stand, Norrhamn.HomeNames[k]);
                });
                Ui.Place((RectTransform)go.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(206, 12), new Vector2(186, 50));
            }
        }
    }
}
