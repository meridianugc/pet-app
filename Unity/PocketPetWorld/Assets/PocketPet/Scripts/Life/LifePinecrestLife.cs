using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Pinecrest part 3, mountain life: the six mountain businesses (mountain demand and
    /// blizzard and avalanche calls on the CEO Desk), Cabin Ridge's cabins in Realty (live in
    /// them or rent them to skiers), ski patrol and park ranger shifts, the Winter Festival
    /// (ice sculptures and a carving contest), the Sunday giant slalom, the Saturday
    /// lumberjack games, the ice rink, the hot springs and three mountain dates.
    public partial class Life
    {
        public static readonly string[] PineBiz = { "skiresort", "timber", "outfit", "blackbear", "ridgeline", "glamp" };
        public static readonly string[] CabinNames = { "Snowberry A-frame", "Fir Hollow A-frame", "Aspen Ridge A-frame", "Lookout A-frame", "Bear Creek Lodge", "Elk Ridge Lodge" };
        public static readonly int[] CabinPrice = { 180000, 230000, 290000, 360000, 520000, 750000 };
        static int CabinNightly(int i) => CabinPrice[i] / 160;
        public const int PatrolPay = 180, PatrolPerCall = 70, RangerPay = 150, RangerPerCall = 60;
        public const int RaceEntry = 40, JackEntry = 25, JackPrize = 500, CarveEntry = 20, CarvePrize = 300, SpringsPrice = 12, SkatePrice = 8;
        readonly List<ParticleSystem> pineSteamFx = new List<ParticleSystem>();
        readonly List<GameObject> snowmen = new List<GameObject>();
        bool skiRacing;

        static bool Weekend(LifeSave s) { var d = DayName(s.day); return d == "Friday" || d == "Saturday" || d == "Sunday"; }
        static bool FestivalOn(LifeSave s) => Weekend(s);

        /// A tappable spot on the mountain: the collider sits on the ground there.
        Thing MtnSpot(string id, string title, Vector3 stand, float face, Vector3 size)
        {
            stand.y = 0;
            var fwd = Quaternion.Euler(0, face, 0) * Vector3.forward;
            var at = stand + fwd * 1.6f;
            var go = new GameObject(title);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(at.x, SandFeet.Ground(at), at.z);
            go.transform.rotation = Quaternion.Euler(0, face, 0);
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, size.y / 2, 0); box.size = size;
            var t = go.AddComponent<Thing>();
            t.Id = id; t.Title = title; t.Stand = stand; t.Face = face;
            return t;
        }

        static Vector3 OnGround(Vector3 p) => new Vector3(p.x, SandFeet.Ground(p), p.z);

        void SetUpPineLife()
        {
            if (Town == null) return;

            // ---------- Cabin Ridge ----------
            for (int i = 0; i < Town.CabinStands.Count && i < CabinNames.Length; i++)
            {
                int k = i;
                var t = MtnSpot("cabin" + i, CabinNames[i], Town.CabinStands[i], Town.CabinFaces[i], new Vector3(2.4f, 2.6f, 0.8f));
                t.Add(new Act { Name = "About this cabin", Minutes = 0, OnDone = l => l.Toast(l.CabinAbout(k)) });
                t.Add(new Act { Name = "Buy " + CabinNames[i] + " · $" + CabinPrice[i].ToString("N0"), Minutes = 5, Line = "We'll take it.", Blocked = s => s.pineCabins[k] > 0 ? "It's yours" : !CanBuy(s, CabinPrice[k]) ? ShortBy(s, CabinPrice[k]) : null, OnDone = l => l.BuyCabin(k) });
                t.Add(new Act { Name = "Rent it to skiers", Minutes = 1, Blocked = s => s.pineCabins[k] == 0 ? "You don't own it" : s.pineCabins[k] == 2 ? "Already rented out" : null, OnDone = l => { l.Save.pineCabins[k] = 2; l.Toast(CabinNames[k] + " is listed: about $" + CabinNightly(k).ToString("N0") + " a night, more on ski weekends."); } });
                t.Add(new Act { Name = "Take it off the rental site", Minutes = 1, Blocked = s => s.pineCabins[k] != 2 ? "It isn't rented out" : null, OnDone = l => { l.Save.pineCabins[k] = 1; l.Toast(CabinNames[k] + " is all yours again."); } });
                t.Add(new Act { Name = "Soak in the hot tub", Minutes = 45, Main = Need.Fun, Gain = 40, Also = new[] { (Need.Hygiene, 20f), (Need.Energy, 15f) }, Anim = "idle", Line = "Snow falling, hot water. Perfect.", Blocked = s => CabinUse(s, k) });
                t.Add(new Act { Name = "Curl up by the fireplace", Minutes = 60, Main = Need.Energy, Gain = 35, Also = new[] { (Need.Fun, 25f) }, Pose = Pose.Sit, Prop = "mug", Line = "Cocoa and a crackling fire.", Blocked = s => CabinUse(s, k) });
                t.Add(new Act { Name = "Build a snowman", Minutes = 30, Main = Need.Fun, Gain = 35, Anim = "pickup", Line = "Needs a carrot nose.", Blocked = s => CabinUse(s, k), OnDone = l => l.BuildSnowman(Town.CabinStands[k], Town.CabinFaces[k]) });
                t.Add(new Act { Name = "Snowball fight with the neighbors", Minutes = 1, Anim = "idle", Blocked = s => PalmBlocked() ?? CabinUse(s, k), OnDone = l => l.StartCoroutine(l.SnowballFight(Town.CabinStands[k], Town.CabinFaces[k])) });
                HomeDoorActs(t, "cabin" + k);
            }

            // ---------- Ski patrol ----------
            {
                var t = MtnSpot("skipatrol", "Ski patrol hut", Town.PatrolDoor, Town.PatrolYaw, new Vector3(2.2f, 2.4f, 1.0f));
                t.Add(new Act { Name = "Work a ski patrol shift · $" + PatrolPay + " + calls", Minutes = 240, Main = Need.Fun, Gain = 10, Also = new[] { (Need.Energy, -20f) }, Trains = Skill.Fitness, Xp = 90, Anim = "idle", Line = "Radio's on. Let's sweep the hill.",
                    Blocked = s => PalmBlocked() ?? (s.minute < 8 * 60 || s.minute > 14 * 60 ? "Shifts start between 8 AM and 2 PM" : s.patrolDay == s.day ? "One shift a day" : null), OnDone = l => l.StartCoroutine(l.PatrolShift()) });
                t.Add(new Act { Name = "Ask about ski patrol", Minutes = 2, Anim = "idle", Line = "Are you hiring?", OnDone = l => l.Toast("\"Four-hour shifts from 8 to 2: injured skiers, avalanche control, lost kids. $" + PatrolPay + " plus $" + PatrolPerCall + " a call.\"" + (l.Save.patrolCalls > 0 ? "  Your calls so far: " + l.Save.patrolCalls + "." : "")) });
            }
            // ---------- Park ranger ----------
            {
                var t = MtnSpot("ranger", "Pinecrest Ranger Station", Town.RangerDoor, 180, new Vector3(2.2f, 2.4f, 1.0f));
                t.Add(new Act { Name = "Work a ranger shift · $" + RangerPay + " + calls", Minutes = 240, Main = Need.Fun, Gain = 15, Also = new[] { (Need.Energy, -18f) }, Trains = Skill.Fitness, Xp = 80, Anim = "idle", Line = "Hat on. Let's walk the woods.",
                    Blocked = s => PalmBlocked() ?? (s.minute < 7 * 60 || s.minute > 15 * 60 ? "Shifts start between 7 AM and 3 PM" : s.rangerDay == s.day ? "One shift a day" : null), OnDone = l => l.StartCoroutine(l.RangerShift()) });
                t.Add(new Act { Name = "Ask about rangering", Minutes = 2, Anim = "idle", Line = "Need another ranger?", OnDone = l => l.Toast("\"Illegal campfires, bears in the campground, lost hikers at the falls. Shifts from 7 to 3, $" + RangerPay + " plus $" + RangerPerCall + " a call.\"" + (l.Save.rangerCalls > 0 ? "  Your calls so far: " + l.Save.rangerCalls + "." : "")) });
                t.Add(new Act { Name = "Read the trail report", Minutes = 3, Main = Need.Fun, Gain = 10, Line = "Fresh tracks by the falls.", Done = "Trail to Bridal Veil Falls: packed snow. Eagle Peak: icy at the top. Bear seen near the campground." });
            }

            // ---------- The Winter Festival, the race, the lumberjack games ----------
            {
                var at = Town.RinkC + new Vector3(0, 0, Town.RinkHZ + 6.5f);
                var t = Spot2("festival", "Winter Festival ice sculptures", at, new Vector3(6, 2.4f, 1), at + new Vector3(0, 0, -1.6f), 0);
                t.Add(new Act { Name = "Admire the ice sculptures", Minutes = 20, Main = Need.Fun, Gain = 40, Anim = "idle", Line = "They carved a whole castle.", Blocked = s => !FestivalOn(s) ? "The festival runs Friday to Sunday" : null });
                t.Add(new Act { Name = "Enter the ice carving contest · $" + CarveEntry, Minutes = 1, Anim = "idle", Blocked = s => PalmBlocked() ?? (!FestivalOn(s) ? "The festival runs Friday to Sunday" : s.minute < 10 * 60 || s.minute > 16 * 60 ? "Carving is from 10 AM to 4 PM" : s.carveDay == s.day ? "You carved today" : !CanBuy(s, CarveEntry) ? "Needs $" + CarveEntry : null), OnDone = l => l.StartCoroutine(l.IceCarving()) });
            }
            {
                var at = Town.SkiLodgeDoor + new Vector3(2, 0, -16);
                var t = Spot2("skirace", "Sunday Giant Slalom", at, new Vector3(2.4f, 2.4f, 2.4f), at + new Vector3(1.8f, 0, 0), 270);
                t.Add(new Act { Name = "Enter the giant slalom · $" + RaceEntry + " (lift and gear included)", Minutes = 1, Anim = "idle", Blocked = s => PalmBlocked() ?? (DayName(s.day) != "Sunday" ? "Race day is Sunday" : s.minute < 9 * 60 || s.minute > 15 * 60 ? "Racing runs 9 AM to 3 PM" : s.raceDay == s.day ? "One race a day" : !CanBuy(s, RaceEntry) ? "Needs $" + RaceEntry : null), OnDone = l => l.EnterRace() });
                t.Add(new Act { Name = "Check the race board", Minutes = 1, Anim = "idle", OnDone = l => l.Toast("Sunday Giant Slalom on Timberline, 9 AM to 3 PM. Prizes: $1,000, $500 and $250. Two seconds added for every missed gate." + (l.Save.raceWins > 0 ? " You've won it " + l.Save.raceWins + (l.Save.raceWins == 1 ? " time." : " times.") : "")) });
                BuildRaceTent(at);
            }
            {
                var at = Town.LumberjackAt;
                var t = Spot2("lumberjack", "Lumberjack games", at + new Vector3(0, 0, 0), new Vector3(8, 1.4f, 1.4f), at + new Vector3(0, 0, 2.2f), 180);
                t.Add(new Act { Name = "Enter the lumberjack games · $" + JackEntry, Minutes = 1, Anim = "idle", Blocked = s => PalmBlocked() ?? (DayName(s.day) != "Saturday" ? "The games are on Saturdays" : s.minute < 10 * 60 || s.minute > 16 * 60 ? "The games run 10 AM to 4 PM" : s.jackDay == s.day ? "You competed today" : !CanBuy(s, JackEntry) ? "Needs $" + JackEntry : null), OnDone = l => l.StartCoroutine(l.LumberjackGames()) });
                t.Add(new Act { Name = "Chop firewood", Minutes = 30, Main = Need.Fun, Gain = 20, Also = new[] { (Need.Energy, -10f) }, Trains = Skill.Fitness, Xp = 40, Anim = "punch", Line = "Timber!" });
            }

            // ---------- The rink and the hot springs ----------
            {
                var t = Spot2("rink", "Pinecrest Ice Rink", Town.RinkBench + new Vector3(4, 0, -1.6f), new Vector3(3, 1.2f, 0.4f), Town.RinkBench + new Vector3(4, 0, 0), 180);
                t.Add(new Act { Name = "Rent skates and skate · $" + SkatePrice, Minutes = 40, Cost = SkatePrice, Main = Need.Fun, Gain = 50, Also = new[] { (Need.Energy, -8f) }, Trains = Skill.Fitness, Xp = 40, Anim = "run", Line = "Don't fall, don't fall..." });
                t.Add(new Act { Name = "Pickup hockey game", Minutes = 1, Anim = "idle", Blocked = s => PalmBlocked(), OnDone = l => l.StartCoroutine(l.Hockey()) });
            }
            {
                var p = Town.SpringPools[1];
                var t = Spot2("springs", "Hot springs", p, new Vector3(5, 1.2f, 5), p + new Vector3(4.2f, 0, 0), 270);
                t.Add(new Act { Name = "Soak in the hot springs · $" + SpringsPrice, Minutes = 45, Cost = SpringsPrice, Main = Need.Energy, Gain = 40, Also = new[] { (Need.Fun, 35f), (Need.Hygiene, 25f) }, Anim = "idle", Line = "Steam and snowflakes.", OnDone = l => l.Toast("You soak until your fingers wrinkle. The snow melts before it hits the water.") });
            }

            // Steam over the springs and the hot tubs.
            foreach (var s in Town.PineSteam) pineSteamFx.Add(Steam(s));
            // Wood smoke from the chimneys nearest you.
            foreach (var s in Town.PineSmoke()) pineSteamFx.Add(Steam(s, true));

            BuildMountainDates();
            SetUpPineDeal();
        }

        Thing Spot2(string id, string title, Vector3 at, Vector3 size, Vector3 stand, float face)
        {
            var go = new GameObject(title);
            go.transform.SetParent(transform, false);
            go.transform.position = OnGround(at);
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, size.y / 2, 0); box.size = size;
            var t = go.AddComponent<Thing>();
            t.Id = id; t.Title = title; t.Stand = new Vector3(stand.x, 0, stand.z); t.Face = face;
            return t;
        }

        ParticleSystem Steam(Transform at, bool smoke = false)
        {
            var go = new GameObject("Steam fx");
            go.transform.SetParent(at, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = 3.2f; m.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.8f); m.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            m.startColor = new Color(1, 1, 1, 0.28f); m.maxParticles = 160; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 14;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.6f; sh.rotation = new Vector3(-90, 0, 0);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); vel.y = new ParticleSystem.MinMaxCurve(0.4f, 0.9f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            if (smoke)
            {
                // A thin gray thread that widens as it drifts off.
                m.startLifetime = 6; m.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.8f); m.startColor = new Color(0.82f, 0.83f, 0.86f, 0.24f); em.rateOverTime = 7; sh.radius = 0.12f;
                vel.x = new ParticleSystem.MinMaxCurve(0.35f, 0.6f); vel.y = new ParticleSystem.MinMaxCurve(0.7f, 1.1f); vel.z = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
                var grow = ps.sizeOverLifetime; grow.enabled = true; grow.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.7f, 1, 3.4f));
            }
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, alphaKeys = new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.25f), new GradientAlphaKey(0, 1) } });
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            ps.Play();
            return ps;
        }

        void BuildRaceTent(Vector3 at)
        {
            var g = new GameObject("Race tent").transform; g.SetParent(transform, false);
            var red = PM("#C8372D", 0.3f);
            foreach (var dx in new[] { -1.4f, 1.4f }) foreach (var dz in new[] { -1.4f, 1.4f }) Shapes.Cylinder(g, at + new Vector3(dx, 1.2f, dz), new Vector3(0.1f, 1.2f, 0.1f), PM("#C9CDD2", 0.6f), "Tent pole");
            Shapes.Box(g, at + new Vector3(0, 2.5f, 0), new Vector3(3.2f, 0.25f, 3.2f), red, "Tent top");
            var peak = new GameObject("Peak").transform; peak.SetParent(g, false);
            Shapes.Box(g, at + new Vector3(0, 0.5f, 0), new Vector3(2.2f, 1.0f, 0.7f), PM("#F4F1EA", 0.3f), "Sign-up table");
            Town.Sign(at + new Vector3(1.65f, 2.0f, 0), 90, "GIANT SLALOM  ·  SUNDAYS", "#C8372D", 2.8f, 0.5f, g);
        }

        // ---------- Cabins ----------

        string CabinUse(LifeSave s, int k) => s.pineCabins[k] == 0 ? "You don't own it" : s.pineCabins[k] == 2 ? "Skiers are staying here (take it off the rental site first)" : null;

        string CabinAbout(int k)
        {
            int st = Save.pineCabins[k];
            string kind = k < 4 ? "A snug A-frame on Cabin Ridge with a wall of glass, a loft and a hot tub on the deck." : "A big log lodge on North Road with a stone fireplace and a hot tub out back.";
            return CabinNames[k] + ": " + kind + " "
                + (st == 0 ? "$" + CabinPrice[k].ToString("N0") + ". Live in it, or rent it to skiers for about $" + CabinNightly(k).ToString("N0") + " a night."
                : st == 1 ? "Yours. Rent it out for about $" + CabinNightly(k).ToString("N0") + " a night."
                : "Yours, rented to skiers: about $" + CabinNightly(k).ToString("N0") + " a night.");
        }

        void BuyCabin(int k)
        {
            if (Save.pineCabins[k] > 0 || !CanBuy(Save, CabinPrice[k])) return;
            PayBusiness(CabinPrice[k], CabinNames[k]);
            Save.pineCabins[k] = 1;
            JustBought("cabin" + k);
            Sfx("jingle_skill", 0.7f);
            Burst(You.Head, Shapes.Hex("#8C5E3C"));
            Toast(CabinNames[k] + " is yours! Soak in the hot tub, build a snowman, or rent it to skiers from the Realty app.");
        }

        /// Every morning at 9: rent from the cabins you've listed. Ski weekends book up.
        void CabinsPayout()
        {
            Save.pineCabinPaidDay = Save.day;
            int total = 0, nights = 0;
            bool weekend = Weekend(Save);
            for (int i = 0; i < Save.pineCabins.Length; i++)
            {
                if (Save.pineCabins[i] != 2) continue;
                if (UnityEngine.Random.value > (weekend ? 0.96f : 0.7f)) continue;
                total += Mathf.RoundToInt(CabinNightly(i) * (weekend ? 1.35f : 1f)); nights++;
            }
            if (total <= 0) return;
            Save.money += total;
            Save.pineCabinTotal += total;
            Toast("Cabin rentals: " + nights + (nights == 1 ? " cabin" : " cabins") + " booked last night, +$" + total.ToString("N0") + ".");
        }

        /// The Realty app's Cabins tab.
        void PineCabinsTab(RectTransform body)
        {
            for (int i = 0; i < CabinNames.Length; i++)
            {
                int k = i, col = i % 3, row = i / 3;
                int st = Save.pineCabins[i];
                var card = Hud.Card("Cabin", body, new Color(1, 1, 1, 0.07f));
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(col * 418, -40 - row * 262), new Vector2(406, 250));
                var band = Ui.Panel("Band", card.transform, Shapes.Hex("#6F8FA8"), false, 1.6f);
                Ui.Place(band.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -12), new Vector2(382, 56));
                var hill = Ui.Panel("Snow", band.transform, Shapes.Hex("#F3F6FA"), false, 1f);
                Ui.Place(hill.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(382, 12));
                if (k < 4)
                {
                    var a = Ui.Panel("A-frame", band.transform, Shapes.Hex("#3C434E"), false, 1f);
                    Ui.Place(a.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(170, 10), new Vector2(40, 40));
                    a.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                }
                else
                {
                    var h = Ui.Panel("Lodge", band.transform, Shapes.Hex("#7A5236"), false, 1f);
                    Ui.Place(h.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(140, 10), new Vector2(110, 30));
                    var r = Ui.Panel("Roof", band.transform, Shapes.Hex("#2F4F3E"), false, 1f);
                    Ui.Place(r.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(134, 40), new Vector2(122, 8));
                }
                var n = Ui.Label("Name", card.transform, CabinNames[i], 23, Color.white, true, TextAnchor.UpperLeft);
                Ui.Place(n.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -76), new Vector2(380, 30));
                string info = (k < 4 ? "Cabin Ridge, Pinecrest" : "North Road, Pinecrest") + "\n" + (st == 0 ? "$" + CabinPrice[i].ToString("N0") : st == 1 ? "Yours  ·  hot tub on the deck" : "Yours  ·  rented to skiers")
                    + "\nAbout $" + CabinNightly(i).ToString("N0") + " a night, more on ski weekends";
                var d = Ui.Label("Info", card.transform, info, 17, Hud.Muted, false, TextAnchor.UpperLeft);
                Ui.Place(d.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -108), new Vector2(380, 72));
                string label = st == 0 ? "Buy" : st == 1 ? "Rent it out" : "Stop renting";
                bool ok = st > 0 || CanBuy(Save, CabinPrice[i]);
                var b = Hud.Pill(card.transform, label, ok ? Hud.Mint : new Color(1, 1, 1, 0.1f), ok ? Hud.Ink : Hud.Muted, 19, () =>
                {
                    if (Save.pineCabins[k] == 0) { if (CanBuy(Save, CabinPrice[k])) BuyCabin(k); else { Toast(ShortBy(Save, CabinPrice[k]), true); return; } }
                    else Save.pineCabins[k] = Save.pineCabins[k] == 1 ? 2 : 1;
                    OpenRealtyApp(6);
                });
                Ui.Place((RectTransform)b.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 12), new Vector2(186, 50));
                var go = Hud.Pill(card.transform, "Go there", new Color(1, 1, 1, 0.12f), Color.white, 19, () =>
                {
                    Hud.CloseModal();
                    if (Abroad.Here != null) { Toast("It's in Pinecrest, back home. Fly home first.", false); return; }
                    if (k < Town.CabinStands.Count) SetWaypoint(Town.CabinStands[k], CabinNames[k]);
                });
                Ui.Place((RectTransform)go.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(206, 12), new Vector2(186, 50));
            }
        }

        void BuildSnowman(Vector3 stand, float face)
        {
            var fwd = Quaternion.Euler(0, face, 0) * Vector3.forward;
            var right = Quaternion.Euler(0, face + 90, 0) * Vector3.forward;
            var at = stand - fwd * 2.6f + right * 3.2f;
            foreach (var old in snowmen) if (old != null && (old.transform.position - at).sqrMagnitude < 4) { Destroy(old); }
            var g = new GameObject("Snowman"); g.transform.SetParent(transform, false); g.transform.position = OnGround(at);
            var snow = PM("#F7F9FC", 0.3f);
            Shapes.Ball(g.transform, new Vector3(0, 0.45f, 0), 1.0f, snow, "Base");
            Shapes.Ball(g.transform, new Vector3(0, 1.18f, 0), 0.72f, snow, "Middle");
            Shapes.Ball(g.transform, new Vector3(0, 1.75f, 0), 0.5f, snow, "Head");
            var nose = Shapes.Pill(g.transform, new Vector3(0, 1.75f, 0.3f), new Vector3(0.07f, 0.12f, 0.07f), PM("#F28C28", 0.3f), "Carrot");
            nose.transform.localRotation = Quaternion.Euler(90, 0, 0);
            foreach (int s in new[] { -1, 1 }) Shapes.Ball(g.transform, new Vector3(s * 0.1f, 1.84f, 0.22f), 0.07f, PM("#1C1D22", 0.3f), "Eye");
            Shapes.Cylinder(g.transform, new Vector3(0, 2.05f, 0), new Vector3(0.36f, 0.14f, 0.36f), PM("#1C1D22", 0.3f), "Hat");
            Shapes.Cylinder(g.transform, new Vector3(0, 1.93f, 0), new Vector3(0.55f, 0.02f, 0.55f), PM("#1C1D22", 0.3f), "Brim");
            var scarf = Shapes.Cylinder(g.transform, new Vector3(0, 1.48f, 0), new Vector3(0.62f, 0.06f, 0.62f), PM("#C8372D", 0.2f), "Scarf");
            foreach (int s in new[] { -1, 1 })
            {
                var arm = Shapes.Pill(g.transform, new Vector3(s * 0.55f, 1.3f, 0), new Vector3(0.05f, 0.35f, 0.05f), PM("#5A3E2B", 0.2f), "Stick arm");
                arm.transform.localRotation = Quaternion.Euler(0, 0, s * -55);
            }
            g.transform.rotation = Quaternion.LookRotation(fwd);
            snowmen.Add(g);
            Burst(g.transform.position + Vector3.up, Color.white);
            if (Save.First("snowman")) Toast("A snowman! He'll keep an eye on the place.");
        }

        IEnumerator SnowballFight(Vector3 stand, float face)
        {
            BeginPalmGame();
            var fwd = Quaternion.Euler(0, face, 0) * Vector3.forward;
            var spot = stand - fwd * 5;
            You.Place(spot, face + 180);
            var kids = new List<Transform>();
            for (int i = 0; i < 3; i++) kids.Add(Dummy("#" + new[] { "2D6CDF", "3DDC97", "E86A9A" }[i], spot - fwd * (9 + i * 1.5f) + Quaternion.Euler(0, face + 90, 0) * Vector3.forward * (i - 1) * 3, face, false));
            PalmCam(OnGround(spot - fwd * 5) + Vector3.up * 1.2f, face + 200, 22, 15);
            int hits = 0;
            for (int r = 0; r < 4; r++)
            {
                float q = 0;
                yield return MiniMeter("Snowball " + (r + 1) + " of 4", "Tap when the marker's on target", 3.0f + r * 0.3f, 0.26f, p => q = MeterScore(p, 0.26f));
                You.Look.Play("punch", true);
                var tgt = kids[r % kids.Count];
                yield return ThrowBall(You.transform.position + Vector3.up * (SandFeet.Ground(You.transform.position) + 1.6f), tgt.position + Vector3.up * (q > 0.55f ? 1.3f : 2.6f) + (q > 0.55f ? Vector3.zero : Vector3.right * 1.6f));
                if (q > 0.55f) { hits++; Hud.Say("Direct hit!", Hud.Mint, 0.9f); Burst(tgt.position + Vector3.up * 1.3f, Color.white); }
                else Hud.Say("Missed! Incoming!", Hud.Coral, 0.9f);
                yield return Wait(0.4f);
            }
            foreach (var k in kids) Destroy(k.gameObject);
            Save[Need.Fun] += 30 + hits * 6; Save[Need.Social] += 20;
            Toast(hits >= 3 ? "You won the snowball fight, " + hits + " hits to " + (4 - hits) + "!" : "Snowball fight: " + hits + " hits. The neighbor kids got you good.");
            EndPalmGame(stand, face);
        }

        IEnumerator ThrowBall(Vector3 from, Vector3 to)
        {
            var b = Shapes.Ball(transform, from, 0.28f, PM("#F7F9FC", 0.3f), "Snowball");
            for (float t = 0; t < 0.45f; t += Time.deltaTime)
            {
                float k = t / 0.45f;
                b.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.4f;
                yield return null;
            }
            Destroy(b);
        }

        /// A quick stand-in person (a skier, a hiker, a kid): pill body, head, a bright jacket.
        Transform Dummy(string jacket, Vector3 at, float yaw, bool lying)
        {
            var g = new GameObject("Person").transform; g.SetParent(transform, false);
            g.position = OnGround(at); g.rotation = Quaternion.Euler(0, yaw, 0);
            var body = new GameObject("Body").transform; body.SetParent(g, false);
            Shapes.Pill(body, new Vector3(0, 0.95f, 0), new Vector3(0.5f, 0.5f, 0.38f), PM(jacket, 0.3f), "Jacket");
            Shapes.Pill(body, new Vector3(-0.13f, 0.35f, 0), new Vector3(0.2f, 0.35f, 0.2f), PM("#2A2D33", 0.3f), "Leg");
            Shapes.Pill(body, new Vector3(0.13f, 0.35f, 0), new Vector3(0.2f, 0.35f, 0.2f), PM("#2A2D33", 0.3f), "Leg");
            Shapes.Ball(body, new Vector3(0, 1.62f, 0), 0.34f, PM("#C99A7A", 0.3f), "Head");
            Shapes.Ball(body, new Vector3(0, 1.75f, -0.02f), 0.33f, PM(jacket, 0.2f), "Beanie").transform.localScale = new Vector3(0.36f, 0.22f, 0.36f);
            if (lying) { body.localRotation = Quaternion.Euler(-90, 0, 0); body.localPosition = new Vector3(0, 0.25f, 0); }
            return g;
        }

        // ---------- Ski patrol ----------

        IEnumerator PatrolShift()
        {
            BeginPalmGame();
            Save.patrolDay = Save.day;
            var order = new List<int> { 0, 1, 2 };
            for (int i = 0; i < order.Count; i++) { int j = UnityEngine.Random.Range(i, order.Count); (order[i], order[j]) = (order[j], order[i]); }
            int done = 0;
            Hud.Say("Patrol radio: \"All units, the hill is open.\"", Hud.Gold, 1.8f);
            yield return Wait(0.8f);
            foreach (var call in order)
            {
                if (call == 0)
                {
                    // An injured skier on Cub Run or Timberline.
                    int ri = UnityEngine.Random.Range(0, 2);
                    var r = Mtn.Runs[ri];
                    var c = Mtn.PointAt(r, r.Total * UnityEngine.Random.Range(0.35f, 0.7f), out var d);
                    var at = new Vector3(c.x, 0, c.y);
                    var hurt = Dummy("#4F9BD9", at, 0, true);
                    You.Place(at + new Vector3(1.4f, 0, 0.6f), 270);
                    PalmCam(OnGround(at) + Vector3.up, 140, 26, 10);
                    Hud.Say("Skier down on " + r.Name + "!", Hud.Coral, 1.6f);
                    Buzz();
                    yield return Wait(0.6f);
                    float splint = 0, sled = 0;
                    yield return MiniMeter("Splint the leg", "Tap when the marker's in the green", 2.8f, 0.3f, p => splint = MeterScore(p, 0.3f));
                    if (splint > 0.35f) yield return MiniMash("Toboggan them down", "Tap fast to steer the sled", 3.5f, 18, p => sled = p);
                    if (splint > 0.35f && sled >= 0.6f) { done++; Hud.Say("Down safe at the clinic.", Hud.Mint, 1.4f); }
                    else Hud.Say("The second team took over.", Hud.Gold, 1.4f);
                    Destroy(hurt.gameObject);
                }
                else if (call == 1)
                {
                    // Avalanche control above the Widowmaker.
                    var r = Mtn.Runs[2];
                    var c = Mtn.PointAt(r, r.Total * 0.18f, out var d);
                    var at = new Vector3(c.x, 0, c.y);
                    You.Place(at + new Vector3(8, 0, 6), 250);
                    PalmCam(OnGround(at) + Vector3.up * 2, 60, 22, 34);
                    Hud.Say("Cornice loading on the Widowmaker. Bring it down.", Hud.Gold, 1.8f);
                    yield return Wait(0.6f);
                    float throwP = 0;
                    yield return MiniPower("Throw the charge", "Tap at the top of the bar", 1.3f, p => throwP = p);
                    You.Look.Play("punch", true);
                    yield return Wait(0.5f);
                    var boomAt = OnGround(at + new Vector3(-6, 0, 0)) + Vector3.up;
                    Burst(boomAt, Color.white);
                    Sfx("impactBell_heavy_000", 0.5f);
                    yield return SnowSlide(boomAt, new Vector3(d.x, -0.5f, d.y));
                    if (throwP > 0.6f) { done++; Hud.Say("Slide released. Slope's safe.", Hud.Mint, 1.4f); }
                    else Hud.Say("Short throw. Only part of it came down.", Hud.Gold, 1.4f);
                }
                else
                {
                    // A lost kid at the edge of the trees.
                    var r = Mtn.Runs[0];
                    var c = Mtn.PointAt(r, r.Total * UnityEngine.Random.Range(0.4f, 0.8f), out var d);
                    var side = new Vector2(d.y, -d.x) * (r.Half + 4);
                    var at = new Vector3(c.x + side.x, 0, c.y + side.y);
                    var kid = Dummy("#F2B705", at, 0, false);
                    kid.localScale = Vector3.one * 0.65f;
                    You.Place(new Vector3(c.x, 0, c.y), 0);
                    PalmCam(OnGround(at) + Vector3.up, 200, 24, 16);
                    Hud.Say("Lost kid near the trees off Cub Run.", Hud.Coral, 1.6f);
                    yield return Wait(0.5f);
                    float spot = 0;
                    yield return MiniMeter("Spot the kid", "Tap when the marker's on the yellow jacket", 3.2f, 0.26f, p => spot = MeterScore(p, 0.26f));
                    if (spot > 0.4f) { done++; Hud.Say("Found! Back to Mom at the lodge.", Hud.Mint, 1.4f); }
                    else Hud.Say("Another patroller found them first.", Hud.Gold, 1.4f);
                    Destroy(kid.gameObject);
                }
                yield return Wait(0.8f);
            }
            int pay = PatrolPay + done * PatrolPerCall;
            Save.money += pay;
            Save.patrolShifts++; Save.patrolCalls += done;
            Sfx("jingle_money", 0.5f);
            Toast("Ski patrol shift done: " + done + " of 3 calls handled, +$" + pay + ".");
            EndPalmGame(Town.PatrolDoor, Town.PatrolYaw);
        }

        /// A sheet of snow pouring down the slope.
        IEnumerator SnowSlide(Vector3 at, Vector3 dir)
        {
            var go = new GameObject("Snow slide");
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.duration = 1.6f; m.loop = false; m.startLifetime = 2.2f; m.startSpeed = new ParticleSystem.MinMaxCurve(5, 9); m.startSize = new ParticleSystem.MinMaxCurve(1.2f, 3f);
            m.startColor = new Color(1, 1, 1, 0.85f); m.gravityModifier = 0.4f; m.maxParticles = 500;
            var em = ps.emission; em.rateOverTime = 220;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 30; sh.radius = 3;
            go.transform.rotation = Quaternion.LookRotation(dir.normalized);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            ps.Play();
            yield return Wait(1.8f);
            Destroy(go, 3);
        }

        // ---------- Park ranger ----------

        IEnumerator RangerShift()
        {
            BeginPalmGame();
            Save.rangerDay = Save.day;
            var order = new List<int> { 0, 1, 2, 3 };
            for (int i = 0; i < order.Count; i++) { int j = UnityEngine.Random.Range(i, order.Count); (order[i], order[j]) = (order[j], order[i]); }
            order.RemoveAt(3);
            int done = 0;
            foreach (var call in order)
            {
                if (call == 0)
                {
                    // An illegal campfire outside the rings.
                    var at = new Vector3(Town.Campground.xMin + 14, 0, Town.Campground.yMin + 8);
                    var fire = new GameObject("Illegal campfire"); fire.transform.SetParent(transform, false); fire.transform.position = OnGround(at);
                    Shapes.Ball(fire.transform, new Vector3(0, 0.45f, 0), 0.9f, Shapes.Glow(Shapes.Hex("#FF8A2A")), "Flame").transform.localScale = new Vector3(0.9f, 1.3f, 0.9f);
                    Shapes.Ball(fire.transform, new Vector3(0, 0.75f, 0), 0.5f, Shapes.Glow(Shapes.Hex("#FFD36A")), "Flame core");
                    You.Place(at + new Vector3(1.6f, 0, 1.2f), 230);
                    PalmCam(OnGround(at) + Vector3.up, 150, 26, 9);
                    Hud.Say("Campfire outside the rings. Fire danger's up.", Hud.Coral, 1.6f);
                    yield return Wait(0.5f);
                    float p = 0;
                    yield return MiniMash("Douse it", "Tap fast to shovel snow on it", 3.5f, 18, v => p = v);
                    if (p >= 0.6f) { done++; Hud.Say("Out cold. Warning issued.", Hud.Mint, 1.4f); }
                    else Hud.Say("The fire crew had to finish it.", Hud.Gold, 1.4f);
                    Destroy(fire);
                }
                else if (call == 1)
                {
                    // A bear in the campground.
                    var at = new Vector3(Town.Campground.center.x, 0, Town.Campground.center.y);
                    var bear = critters.Find(c => c.kind == "bear");
                    Vector3 home = bear != null ? bear.t.position : Vector3.zero;
                    if (bear != null) { bear.t.position = new Vector3(at.x - 4, 0, at.z); bear.t.rotation = Quaternion.Euler(0, 90, 0); bear.wait = 6; }
                    You.Place(at + new Vector3(6, 0, 2), 260);
                    PalmCam(OnGround(at) + Vector3.up, 160, 24, 13);
                    Hud.Say("Black bear in the campground, into the coolers.", Hud.Coral, 1.6f);
                    yield return Wait(0.6f);
                    float q = 0;
                    yield return MiniMeter("Bang the pots", "Tap in the green to make a racket", 3.0f, 0.28f, v => q = MeterScore(v, 0.28f));
                    You.Look.Play("punch", true);
                    Sfx("impactTin_medium_001", 0.7f);
                    if (q > 0.45f)
                    {
                        done++;
                        Hud.Say("It lumbers off into the woods.", Hud.Mint, 1.4f);
                        if (bear != null) for (float t = 0; t < 1.2f; t += Time.deltaTime) { bear.t.position += new Vector3(-4, 0, -3) * Time.deltaTime; yield return null; }
                    }
                    else Hud.Say("It finished the hot dogs first. Then it left.", Hud.Gold, 1.4f);
                    if (bear != null) bear.t.position = home;
                }
                else if (call == 2)
                {
                    // A lost hiker near the falls.
                    var at = Town.FallsView + new Vector3(6, 0, -4);
                    var hiker = Dummy("#E86A9A", at, 0, false);
                    You.Place(Town.FallsView, 180);
                    PalmCam(OnGround(at) + Vector3.up, 200, 24, 20);
                    Hud.Say("Overdue hiker on the falls trail.", Hud.Coral, 1.6f);
                    yield return Wait(0.5f);
                    float q = 0;
                    yield return MiniMeter("Spot the hiker", "Tap when the marker's on the pink jacket", 3.2f, 0.26f, v => q = MeterScore(v, 0.26f));
                    if (q > 0.4f) { done++; Hud.Say("Cold and hungry, but fine. Walked them out.", Hud.Mint, 1.6f); }
                    else Hud.Say("Search and rescue found them first.", Hud.Gold, 1.4f);
                    Destroy(hiker.gameObject);
                }
                else
                {
                    // Trash on the trail.
                    var at = Town.Trailhead + new Vector3(2, 0, -14);
                    You.Place(at, 180);
                    PalmCam(OnGround(at) + Vector3.up, 200, 30, 10);
                    var bits = new List<GameObject>();
                    for (int i = 0; i < 6; i++) bits.Add(Shapes.Box(transform, OnGround(at + new Vector3(UnityEngine.Random.Range(-4f, 4f), 0, UnityEngine.Random.Range(-4f, 4f))) + Vector3.up * 0.1f, new Vector3(0.3f, 0.2f, 0.2f), PM(i % 2 == 0 ? "#C8372D" : "#E9E4DA", 0.4f), "Litter"));
                    Hud.Say("Somebody left their lunch all over the trail.", Hud.Gold, 1.6f);
                    float p = 0;
                    yield return MiniMash("Pick it up", "Tap fast", 3.5f, 16, v => p = v);
                    foreach (var b in bits) Destroy(b);
                    if (p >= 0.6f) { done++; Hud.Say("Trail's clean.", Hud.Mint, 1.2f); } else Hud.Say("Got most of it.", Hud.Gold, 1.2f);
                }
                yield return Wait(0.8f);
            }
            int pay = RangerPay + done * RangerPerCall;
            Save.money += pay;
            Save.rangerShifts++; Save.rangerCalls += done;
            Sfx("jingle_money", 0.5f);
            Toast("Ranger shift done: " + done + " of 3 calls handled, +$" + pay + "." + (Save.rangerShifts == 1 ? " (Rangers don't look too hard at what goes on in the old mine...)" : ""));
            EndPalmGame(Town.RangerDoor, 180);
        }

        // ---------- The Winter Festival: ice carving ----------

        IEnumerator IceCarving()
        {
            BeginPalmGame();
            Spend(CarveEntry, "Ice carving contest");
            Save.carveDay = Save.day;
            var at = Town.RinkC + new Vector3(-20, 0, Town.RinkHZ + 6);
            var block = Shapes.Box(transform, OnGround(at) + Vector3.up * 0.9f, new Vector3(1.2f, 1.8f, 1.0f), PM("#CFE6F2", 0.95f), "Ice block");
            You.Place(at + new Vector3(1.4f, 0, 0), 270);
            PalmCam(OnGround(at) + Vector3.up * 1.2f, 150, 18, 6);
            float total = 0;
            string[] steps = { "Rough out the shape", "Carve the details", "Polish it with the torch" };
            for (int i = 0; i < 3; i++)
            {
                float q = 0;
                yield return MiniMeter(steps[i], "Tap in the green", 2.6f + i * 0.4f, 0.26f, p => q = MeterScore(p, 0.26f));
                You.Look.Play("pickup", true);
                total += q;
                block.transform.localScale = new Vector3(1 - i * 0.18f, 1, 1 - i * 0.12f);
                Burst(block.transform.position, Shapes.Hex("#CFE6F2"));
                yield return Wait(0.3f);
            }
            total /= 3;
            Save[Need.Fun] += 30; Save.skills[(int)Skill.Creativity] += 8;
            if (total > 0.75f) { Save.money += CarvePrize; Save.carveWins++; Sfx("jingle_money", 0.6f); Burst(You.Head, Hud.Gold); Toast("Blue ribbon! The judges loved your ice eagle. +$" + CarvePrize + "."); }
            else Toast(total > 0.5f ? "Honorable mention. Your ice bear has a lot of character." : "It melted a little early. Next weekend!");
            yield return Wait(0.4f);
            Destroy(block);
            EndPalmGame(at + new Vector3(1.4f, 0, 0), 270);
        }

        // ---------- The Sunday giant slalom ----------

        void EnterRace()
        {
            Spend(RaceEntry, "Giant slalom");
            Save.raceDay = Save.day;
            Save.skiDay = Save.day;
            if (!Save.ownSkis && !Save.ownBoard) { Save.skiGearDay = Save.day; }
            skiRacing = true;
            Toast("Bib 17. Timberline, gates every 36 metres, two seconds for every gate you miss. Go!");
            StartCoroutine(SkiDown(1));
        }

        /// Called from SkiDown when a race run ends.
        void SkiRaceDone(int ri, float time, int hit, int total)
        {
            skiRacing = false;
            float yours = time + (total - hit) * 2;
            var r = Mtn.Runs[ri];
            var rng = new System.Random(Save.day * 31 + 7);
            float par = r.Total / 13.6f;
            int place = 1;
            for (int i = 0; i < 11; i++) if (par * (0.92f + (float)rng.NextDouble() * 0.3f) < yours) place++;
            int prize = place == 1 ? 1000 : place == 2 ? 500 : place == 3 ? 250 : 0;
            if (prize > 0) { Save.money += prize; Sfx("jingle_money", 0.6f); Burst(You.Head, Hud.Gold); }
            if (place == 1) Save.raceWins++;
            Toast("Giant slalom: " + yours.ToString("0.0") + " s with penalties, " + Ordinal(place) + " of 12." + (prize > 0 ? " Prize +$" + prize.ToString("N0") + "!" : " Next Sunday!"));
        }

        static string Ordinal(int n) => n + (n % 100 >= 11 && n % 100 <= 13 ? "th" : n % 10 == 1 ? "st" : n % 10 == 2 ? "nd" : n % 10 == 3 ? "rd" : "th");

        // ---------- The Saturday lumberjack games ----------

        IEnumerator LumberjackGames()
        {
            BeginPalmGame();
            Spend(JackEntry, "Lumberjack games");
            Save.jackDay = Save.day;
            var lj = Town.LumberjackAt;
            You.Place(lj + new Vector3(0, 0, 2.4f), 180);
            PalmCam(lj + Vector3.up * 1.4f, 200, 18, 11);
            float score = 0;
            // Axe throw: three throws at the target.
            for (int i = 0; i < 3; i++)
            {
                float q = 0;
                yield return MiniMeter("Axe throw " + (i + 1) + " of 3", "Tap when the marker's on the bullseye", 3.0f + i * 0.3f, 0.24f, p => q = MeterScore(p, 0.24f));
                You.Look.Play("punch", true);
                var axe = Shapes.Box(transform, lj + new Vector3(0, 1.6f, 1.6f), new Vector3(0.1f, 0.12f, 0.7f), PM("#7A5236", 0.3f), "Axe");
                for (float t = 0; t < 0.4f; t += Time.deltaTime) { axe.transform.position = Vector3.Lerp(lj + new Vector3(0, 1.6f, 1.6f), lj + new Vector3((1 - q) * 1.4f, 1.6f + (1 - q) * 0.6f, -6.8f), t / 0.4f); axe.transform.Rotate(720 * Time.deltaTime, 0, 0); yield return null; }
                Sfx("impactWood_light_000", 0.7f);
                Hud.Say(q > 0.85f ? "Bullseye!" : q > 0.5f ? "On the board" : "Bounced off", q > 0.5f ? Hud.Mint : Hud.Coral, 0.9f);
                score += q;
                yield return Wait(0.5f);
                Destroy(axe);
            }
            // The crosscut saw, then the standing block chop.
            PalmCam(lj + Vector3.up * 1.0f, 160, 22, 7);
            float saw = 0, chop = 0;
            yield return MiniMash("Crosscut saw", "Tap fast to saw through the log", 4f, 26, p => saw = p);
            yield return MiniMash("Block chop", "Tap fast to chop the block", 3.5f, 22, p => chop = p);
            Burst(lj + Vector3.up, Shapes.Hex("#D9B48A"));
            score = score / 3 * 0.5f + saw * 0.25f + chop * 0.25f;
            Save[Need.Fun] += 30; Save[Need.Energy] -= 12; Save.skills[(int)Skill.Fitness] += 8;
            int place = score > 0.85f ? 1 : score > 0.7f ? 2 : score > 0.55f ? 3 : 4 + Mathf.RoundToInt((0.55f - score) * 10);
            int prize = place == 1 ? JackPrize : place == 2 ? 200 : 0;
            if (prize > 0) { Save.money += prize; Sfx("jingle_money", 0.6f); Burst(You.Head, Hud.Gold); }
            if (place == 1) Save.jackWins++;
            Toast("Lumberjack games: " + Ordinal(place) + " place." + (prize > 0 ? " +$" + prize + "!" : "") + (place == 1 ? " Earl Hatch shakes your hand: \"You ever want a job at the mill...\"" : ""));
            EndPalmGame(lj + new Vector3(0, 0, 2.4f), 180);
        }

        // ---------- Pickup hockey ----------

        IEnumerator Hockey()
        {
            BeginPalmGame();
            var c = Town.RinkC;
            You.Place(c + new Vector3(-6, 0, 0), 90);
            PalmCam(c + Vector3.up, 180, 34, 24);
            var players = new List<Transform>();
            for (int i = 0; i < 3; i++) players.Add(Dummy(i == 0 ? "#2D6CDF" : "#C8372D", c + new Vector3(2 + i * 3, 0, (i - 1) * 3), 270, false));
            int goals = 0;
            for (int s = 0; s < 3; s++)
            {
                float q = 0;
                yield return MiniMeter("Shot " + (s + 1) + " of 3", "Tap in the green to pick the corner", 3.2f, 0.24f, p => q = MeterScore(p, 0.24f));
                You.Look.Play("punch", true);
                if (q > 0.6f) { goals++; Hud.Say("Top shelf! Goal!", Hud.Mint, 1.0f); Burst(c + new Vector3(Town.RinkHX - 1, 0.6f, 0), Hud.Gold); }
                else Hud.Say("Saved.", Hud.Coral, 1.0f);
                yield return Wait(0.5f);
            }
            foreach (var p in players) Destroy(p.gameObject);
            Save[Need.Fun] += 25 + goals * 8; Save[Need.Social] += 15; Save.skills[(int)Skill.Fitness] += 5;
            Toast(goals >= 2 ? "Hat trick territory: " + goals + " goals!" : goals == 1 ? "One goal. Not bad for a pickup game." : "Shut out by a goalie in a bear costume.");
            EndPalmGame(Town.RinkBench + new Vector3(4, 0, 0), 180);
        }

        // ---------- Mountain dates ----------

        void BuildMountainDates()
        {
            var spots = new[]
            {
                (Town.SpringsBench, "Soak together", "The stars are so bright up here.", 40f, 0f, (string)null),
                (Town.RinkBench, "Lace up and skate together", "Hold my hand. Don't let go!", 45f, 0f, (string)null),
                (Town.LodgeFire, "Have the date", "Two cocoas, extra whipped cream.", 35f, 25f, "mug"),
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var (bench, act, line, fun, hunger, prop) = spots[i];
                int spot = 5 + i;
                var seat = bench + new Vector3(-0.55f, 0, 0);
                var go = new GameObject("Mountain date " + spot); go.transform.SetParent(transform, false); go.transform.position = seat;
                var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, 0.5f, 0); box.size = new Vector3(1.2f, 1.0f, 1.0f);
                var t = go.AddComponent<Thing>();
                t.Id = "pinedate" + spot; t.Title = DateNames[spot];
                t.Stand = bench + new Vector3(-0.55f, 0, 1.4f); t.Face = 180; t.Seat = seat; t.SeatYaw = 180; t.SeatHeight = 0.45f;
                var also = hunger > 0 ? new[] { (Need.Fun, fun), (Need.Hunger, hunger) } : new[] { (Need.Fun, fun) };
                t.Add(new Act { Name = act, Minutes = 60, Cost = DateCost[spot], Main = Need.Social, Gain = 75, Also = also, Trains = Skill.Charisma, Xp = 30, Pose = Pose.Sit, Prop = prop, Line = line,
                    Blocked = s => dateWith == null || dateSpot != spot ? "No date planned here" : null, OnDone = l => l.RunDate() });
                if (spot == 7) t.Add(new Act { Name = "Hot cocoa by the fire pit · $5", Minutes = 20, Cost = 5, Main = Need.Fun, Gain = 30, Pose = Pose.Sit, Prop = "mug", Line = "Toasty." });
                dateThings[spot] = t;
            }
        }

        /// Where your date sits at a mountain date spot (next to you on the bench).
        static Vector3 PineDateSeat(int spot) => (spot == 5 ? Town.SpringsBench : spot == 6 ? Town.RinkBench : Town.LodgeFire) + new Vector3(0.55f, 0, 0);

        static string PineDatePlace(int spot) => spot == 5 ? "at the hot springs" : spot == 6 ? "at the ice rink" : "by the fire pit on the ski lodge deck";

        // ---------- The businesses ----------

        /// Mountain demand on the CEO Desk: ski weekends, powder days, and Keystone buying Ridgeline's lumber.
        float PineLift(BizState b, BizDef d)
        {
            if (Array.IndexOf(PineBiz, d.Id) < 0) return 1;
            float k = 1;
            if (Has(b, 0)) k *= 1.15f;
            if (Has(b, 1)) k *= 1.15f;
            bool weekend = Save.day % 7 == 0 || Save.day % 7 == 6 || Save.day % 7 == 5;
            if (weekend && d.Id != "ridgeline") k *= d.Id == "skiresort" || d.Id == "glamp" ? 1.2f : 1.1f;
            bool powder = (Save.day * 7 + 3) % 4 == 0;
            if (powder && (d.Id == "skiresort" || d.Id == "outfit" || d.Id == "timber")) k *= 1.12f;
            if (d.Id == "ridgeline" && E.Get("keystone") != null) k *= 1.25f;
            return k;
        }

        static bool PineStar(BizState b, BizDef d) => Array.IndexOf(PineBiz, d.Id) >= 0 && Has(b, 2);

        /// Two of the ten event cards are mountain ones for the Pinecrest businesses.
        BizEvent PineEvent(BizState b, BizDef d, int k)
        {
            if (k == 8) return new BizEvent
            {
                Title = "Blizzard coming over the pass", Text = "The weather service says two feet overnight at " + d.Name + ". The plows can't keep up and the pass is chains only.",
                Options = new (string, int, Action<Life, BizState, bool>)[]
                {
                    ("Close early and send everyone home", 95, (l, x, ok) => { l.BizBoost(x, -15, 1); l.BizMorale(x, 6); l.BizNote(x, 0.05f, 0, "Everyone got home safe. The crew appreciated it."); }),
                    ("Stay open for the powder crowd · $1,500 extra staff", 65, (l, x, ok) => { l.Save.money -= 1500; if (ok) { l.BizBoost(x, 35, 3); l.BizNote(x, 0.2f, 4, "Powder day! Lines out the door."); } else { l.Save.money -= 3000; l.BizNote(x, -0.3f, -6, "A car slid into the lot. $3,000 in damages and a bad review."); } }),
                    ("Run the snowcats all night · $4,000", 85, (l, x, ok) => { l.Save.money -= 4000; l.BizBoost(x, ok ? 25 : 10, 3); l.BizNote(x, ok ? 0.15f : 0, 0, ok ? "Perfect corduroy by morning." : "The cats did their best."); }),
                },
            };
            if (d.Id == "skiresort") return new BizEvent
            {
                Title = "Avalanche risk on the Widowmaker", Text = "Patrol says the cornice above the Widowmaker is loaded after the storm. Skiers are already lining up at the top.",
                Options = new (string, int, Action<Life, BizState, bool>)[]
                {
                    ("Close it and blast it at dawn · $2,000", 92, (l, x, ok) => { l.Save.money -= 2000; l.BizBoost(x, -5, 1); l.BizNote(x, ok ? 0.15f : 0, 3, ok ? "Textbook avalanche control. Open by ten." : "Took all morning, but it's safe."); }),
                    ("Keep it open", 45, (l, x, ok) => { if (ok) { l.BizBoost(x, 20, 2); l.BizNote(x, 0.05f, 0, "Nothing came down. Lucky."); } else { l.Save.money -= 25000; l.BizNote(x, -0.8f, -10, "A slide caught two skiers. Everyone lived, but the lawsuit cost $25,000."); } }),
                    ("Double the patrol and rope the top · $3,000", 82, (l, x, ok) => { l.Save.money -= 3000; l.BizNote(x, ok ? 0.1f : -0.1f, 2, ok ? "Roped off and patrolled. Smooth day." : "People ducked the rope. Close call."); }),
                },
            };
            return new BizEvent
            {
                Title = "Supply truck stuck on the pass", Text = "The truck bringing " + d.Name + "'s supplies jackknifed at the snow shed. You're running low.",
                Options = new (string, int, Action<Life, BizState, bool>)[]
                {
                    ("Pay for a rush delivery over the logging road · $1,200", 85, (l, x, ok) => { l.Save.money -= 1200; l.BizNote(x, ok ? 0.05f : -0.1f, 0, ok ? "The back road came through." : "Late, but it got here."); }),
                    ("Buy from the general store at retail · $800", 95, (l, x, ok) => { l.Save.money -= 800; l.BizNote(x, 0, 0, "It'll do for a day."); }),
                    ("Run short and hope", 50, (l, x, ok) => { if (ok) l.BizNote(x, 0, 0, "The truck made it by lunch."); else { l.BizBoost(x, -25, 2); l.BizNote(x, -0.3f, -4, "Out of everything by noon."); } }),
                },
            };
        }

        // ---------- Every frame ----------

        void PineLifeTick()
        {
            if (Town == null) return;
            if (Town.PineFestival != null && Town.PineFestival.activeSelf != FestivalOn(Save)) Town.PineFestival.SetActive(FestivalOn(Save));
            if (Save.pineCabins != null && Save.minute >= 9 * 60 + 4 && Save.pineCabinPaidDay != Save.day) CabinsPayout();
            PineDealTick();
        }
    }
}
