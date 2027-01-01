using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Phase 6, part 1: a proper car dealer (test drives, haggling, loans) and a service bay
    /// at Row Motors that paints, lights up and tunes your car.
    public partial class Life
    {
        static readonly Vector3 BayAt = new Vector3(121.5f, 0, -25.3f);
        static readonly (string name, string hex)[] Paints =
        {
            ("Cherry red", "#E0453A"), ("Ocean blue", "#3F7FE0"), ("Mint", "#5FD3A6"), ("Sunflower", "#F4C542"),
            ("Midnight", "#3A3F55"), ("Pearl white", "#F4F1EA"), ("Grape", "#8E6CDE"), ("Bubblegum", "#F28AB2"),
            // Famous colors from the real cars (Dec 22). Add at the end.
            ("Bayside Blue", "#1B4FC4"), ("Midnight Purple", "#3A1D5C"), ("Championship White", "#F3EFDD"), ("Imola Yellow", "#F6C915"), ("Rosso Corsa", "#C8101A"), ("Giallo Modena", "#F9C80E"),
            ("Verde Mantis", "#7DBE1E"), ("Arancio Borealis", "#F26A12"), ("Miami Blue", "#1FA8D8"), ("Python Green", "#4FA83D"), ("Guards Red", "#D3131B"), ("Nardo Grey", "#7E8386"),
            ("Plum Crazy", "#6B2FA8"), ("Hemi Orange", "#E8491D"), ("Sublime", "#9AD22E"), ("B5 Blue", "#1C6FC9"), ("Go Mango", "#F07A1E"), ("Grabber Blue", "#2387D9"), ("Le Mans Blue", "#1C3F94"),
            ("World Rally Blue", "#1F4FA8"), ("Laguna Seca Blue", "#3E8FD0"), ("Estoril Blue", "#1D3C8C"), ("Phoenix Yellow", "#E9C413"), ("British Racing Green", "#0F3D2A"), ("Oxblood", "#4E0F16"),
            ("Titanium Silver", "#A9AEB5"), ("Gunmetal", "#44484F"), ("Jet black", "#0D0E10"), ("Champagne Gold", "#C2A36B"), ("Copper", "#B0612F"), ("Tiffany", "#6FD0C6"), ("Hot pink", "#F2379A"),
        };
        static readonly (string name, string hex)[] Glows = { ("Ice blue", "#5CC8FF"), ("Hot pink", "#FF4FA3"), ("Lime", "#8CFF4F"), ("Violet", "#A66BFF") };
        static readonly int[] StageCost = { 1200, 3000, 6500 };
        static readonly string[] StageName = { "Street tune", "Sport tune", "Track tune" };

        Car testOld; bool testing; long testUntil; bool testWarned; int testIndex = -1;
        int haggleOff, haggleTries, haggleCar = -1; bool haggleDone;
        Thing bayThing;

        // ---------- Your car, as modded ----------

        /// Your car's numbers with engine upgrades on top (never changes the showroom model).
        Car.Model MySpec()
        {
            var b = superOut ? SuperSpec : Car.Lineup[Mathf.Clamp(Save.car, 0, Car.Lineup.Length - 1)];
            int st = Save.carStage;
            var (top, accel, grip, brake, loud) = PerfGains();
            var pm = PerfMults();   // realistic horsepower: boost is the big gain, bolt-ons a few percent
            float baseAccel = b.Real ? b.SlideAccel : b.Accel, baseTop = b.Real ? 0 : b.TopSpeed;
            SwapNumbers(ref baseAccel, ref baseTop);
            var m = b.Copy();
            m.Grip = b.Grip + st * 0.06f + grip; m.BrakePower = b.BrakePower + brake; m.Loud = b.Loud + loud;
            m.GripX = m.Grip / Mathf.Max(b.Grip, 0.1f); m.WingPlus = !superOut && Save.kit != null && Save.kit.Length > 4 && Save.kit[4] > 0 ? 0.04f + 0.02f * Mathf.Min(Save.kit[4], 3) : 0;
            if (b.Real) Tune(m);                    // before the swap changes its engine's name
            m.Engine = SwapEngine(b); m.Chassis = pm.chassis; m.SlideAccel = baseAccel * pm.accel; m.TopSpeed = baseTop * pm.top;
            return m;
        }

        /// Which column of the car kit's color atlas each body uses (row 2 is the paint, row 3 its shade).
        static readonly Dictionary<string, int> PaintColumn = new Dictionary<string, int>
        {
            { "sedan", 6 }, { "hatchback-sports", 3 }, { "suv", 3 }, { "suv-luxury", 4 }, { "truck", 3 }, { "race", 4 }, { "van", 7 }, { "sedan-sports", 6 }, { "taxi", 4 }, { "delivery", 3 },
        };
        static readonly Dictionary<string, Texture2D> paintCache = new Dictionary<string, Texture2D>();

        /// Real paint: a copy of the kit's color atlas with the body color swapped out.
        public static void Repaint(GameObject car, string kit, Color paint)
        {
            if (BlenderCar.Is(kit)) { BlenderCar.SetPaint(car, paint); return; }
            if (!PaintColumn.TryGetValue(kit, out int col)) col = 6;
            foreach (var r in car.GetComponentsInChildren<Renderer>())
            {
                var mats = r.materials;
                foreach (var m in mats)
                {
                    if (!m.HasProperty("_BaseMap")) continue;
                    var src = m.GetTexture("_BaseMap") as Texture2D;
                    if (src == null) continue;
                    string key = kit + ColorUtility.ToHtmlStringRGB(paint) + src.GetInstanceID();
                    if (!paintCache.TryGetValue(key, out var tex) || tex == null)
                    {
                        int w = src.width, h = src.height;
                        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                        Graphics.Blit(src, rt);
                        var prev = RenderTexture.active;
                        RenderTexture.active = rt;
                        tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                        RenderTexture.active = prev;
                        RenderTexture.ReleaseTemporary(rt);
                        int cell = w / 8;
                        var shade = paint * 0.8f; shade.a = 1;
                        for (int row = 2; row <= 3; row++)
                        {
                            var c = row == 2 ? paint : shade;
                            var block = new Color[cell * cell];
                            for (int i = 0; i < block.Length; i++) block[i] = c;
                            tex.SetPixels(col * cell, h - (row + 1) * cell, cell, cell, block);
                        }
                        tex.filterMode = src.filterMode;
                        tex.Apply(false, true);
                        paintCache[key] = tex;
                    }
                    m.SetTexture("_BaseMap", tex);
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                }
                r.materials = mats;
            }
        }

        void ApplyMods(Car c)
        {
            if (!string.IsNullOrEmpty(Save.carPaint)) Repaint(c.Body.gameObject, c.Spec.Kit, Shapes.Hex(Save.carPaint));
            var old = c.transform.Find("Glow"); if (old != null) Destroy(old.gameObject);
            var oldS = c.transform.Find("Spoiler"); if (oldS != null) Destroy(oldS.gameObject);
            var oldL = c.transform.Find("Glow light"); if (oldL != null) Destroy(oldL.gameObject);
            freshGlow = null;
            if (!string.IsNullOrEmpty(Save.carGlow))
            {
                var col = Shapes.Hex(Save.carGlow);
                if (!BlenderCar.Is(c.Spec.Kit))   // Blender cars light their own modeled neon tubes
                {
                    var g = Shapes.Box(c.transform, new Vector3(0, 0.06f, 0), new Vector3(c.Width * 0.82f, 0.02f, c.Length * 0.8f), Shapes.Glow(col), "Glow");
                    g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                var l = new GameObject("Glow light").AddComponent<Light>();
                l.transform.SetParent(c.transform, false);
                l.transform.localPosition = new Vector3(0, 0.25f, 0);
                l.type = LightType.Point; l.range = 4.5f; l.intensity = 2.4f; l.color = col;
                freshGlow = l;
            }
            ApplyLookShape(c);
            BuildKit(c);
            ApplyStyle(c);
            ApplyLookPaint(c);      // an engine swap comes before the turbo sounds go on it
            ApplyEngineMods(c);
            BuildVisibleMods(c);
        }

        // ---------- The dealer ----------

        void SetUpCars()
        {
            for (int i = 0; i < Car.Lineup.Length; i++)
            {
                var t = Town.transform.GetComponentsInChildren<Thing>(true);
                var dealer = Array.Find(t, x => x.Id == "dealer" + i);
                if (dealer == null) continue;
                int index = i;
                dealer.Acts.RemoveAll(a => a.Name == "Buy it");
                dealer.Add(new Act { Name = "Test drive", Minutes = 3, Anim = "idle", Line = "Mind if I take it for a spin?", Blocked = s => testing ? "Already test driving" : null, OnDone = l => l.StartTestDrive(index) });
                dealer.Add(new Act { Name = "Make a deal", Minutes = 0, Line = "Let's talk numbers.", Blocked = s => s.car == index && s.carClaimed ? "You already drive one" : null, OnDone = l => l.OpenDeal(index) });
            }
            BuildBay();
        }

        void StartTestDrive(int index)
        {
            if (InCar || testing) return;
            lotTest = lotNow; testOld = MyCar;
            testIndex = index;
            var spec = Car.Lineup[index];
            var car = Car.Spawn(transform, spec, LotExit(index), LotYaw(index));
            car.Fuel = 100;
            car.SetUpSound();
            car.Running = false;
            car.Bumped += v => { Sfx("ui_error_004", 0.5f); Buzz(); };
            MyCar = car;
            testing = true; testWarned = false;
            testUntil = Now + 20;
            EnterCar();
            Toast("Test drive! You have 20 minutes. Bring the " + spec.Name + " back to " + LotName(index) + ".");
        }

        void CarsTick()
        {
            if (testing && InCar && !testWarned && Now >= testUntil)
            {
                testWarned = true;
                Toast("Time's up! Bring the car back to " + LotName(testIndex) + ".", true);
            }
        }

        /// Called when you step out of a car.
        void AfterExitCar()
        {
            if (!testing) return;
            var test = MyCar;
            string lot = LotName(testIndex); bool back = LotOf(testIndex).Contains(new Vector2(test.transform.position.x, test.transform.position.z));
            testing = false; lotTest = null;
            MyCar = testOld; testOld = null;
            Destroy(test.gameObject);
            Save.parkedOnStreetAt = -1;
            SaveCar();
            PlaceCarThing();
            if (!back) { Spend(50, "Car pickup"); Toast(lot + " had to fetch the car. That's a $50 pickup fee.", true); }
            else Toast("Thanks for bringing it back! Tap the car and pick \"Make a deal\" when you're ready.");
        }

        int Sticker(int index) => Car.Lineup[index].Price;
        int Discount(int index) => haggleCar == index ? haggleOff : 0;
        int Total(int index) => Mathf.Max(0, Sticker(index) - Discount(index) - TradeIn());

        void OpenDeal(int index)
        {
            if (haggleCar != index) { haggleCar = index; haggleOff = 0; haggleTries = 3; haggleDone = false; }
            var spec = Car.Lineup[index];
            Hud.OpenModal(spec.Full, new Vector2(1000, 640), out var body);
            int total = Total(index);
            // The car itself, what Rory wants for it, and three ways to answer.
            var show = Hud.Card("Car", body, new Color(1, 1, 1, 0.1f));
            Ui.Place(show.rectTransform, TopLeft, TopLeft, Vector2.zero, new Vector2(400, 220));
            Photo.Into(show.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(388, 208), "deal" + index + (IsLegend(index) || IsBrand(index) || lotNow != null ? legendWant : ""), Shapes.Hex("#2B3350"), r => CarForPhoto(r, new OwnedCar { model = index, paint = (IsLegend(index) || IsBrand(index) || lotNow != null) && legendWant != null ? legendWant : "" }));
            PicStat(body, new Vector2(412, 0), new Vector2(160, 168), "automobile", "$" + Sticker(index).ToString("N0"), "Sticker price");
            PicStat(body, new Vector2(584, 0), new Vector2(160, 168), "handshake", Discount(index) > 0 ? "-$" + Discount(index).ToString("N0") : "$0", "Haggled off", Discount(index) > 0 ? Hud.Mint : (Color?)null);
            PicStat(body, new Vector2(756, 0), new Vector2(160, 168), "money-bag", "$" + total.ToString("N0"), TradeIn() > 0 ? "You pay, trade-in off" : "You pay", Hud.Gold);
            var note = Ui.Label("Note", body, SellerName(index) + ": \"" + (haggleDone ? "That's my best price, friend." : haggleOff > 0 ? "You drive a hard bargain." : "Great choice. What do you think?") + "\"", 20, Hud.Muted, false, TextAnchor.UpperLeft);
            Hud.Fit(note, 13);
            Ui.Place(note.rectTransform, TopLeft, TopLeft, new Vector2(416, -182), new Vector2(500, 34));

            int down = Mathf.CeilToInt(total * 0.2f / 10f) * 10;
            int weekly = Mathf.CeilToInt((total - down) * LoanRate / 10f / 10f) * 10;
            bool owned = Save.car == index && Save.carClaimed, loan = Save.loanLeft > 0;
            PicCard(body, 0, 234, 298, 282, ActIcons.Art("dollar-banknote"), "Pay cash", "All yours today", "$" + total.ToString("N0"), !owned && CanBuy(Save, total), false, () => { Hud.CloseModal(); BuyCarFor(index, total, 0, 0); });
            PicCard(body, 309, 234, 298, 282, ActIcons.Art("credit-card"), "Finance", loan ? "Finish your loan first, $" + Save.loanLeft.ToString("N0") + " left" : "then $" + weekly.ToString("N0") + " a week for 10 weeks", "$" + down.ToString("N0") + " down", !owned && CanBuy(Save, down) && !loan, false, () => { Hud.CloseModal(); BuyCarFor(index, down, weekly, weekly * 10); });
            bool talk = !haggleDone && haggleTries > 0;
            PicCard(body, 618, 234, 298, 282, ActIcons.Art("speech-balloon"), "Haggle", talk ? "Talk the price down" : SellerName(index) + " won't go lower", talk ? haggleTries + (haggleTries == 1 ? " try left" : " tries left") : "Done", talk, false, () => Haggle(index));
        }

        void Haggle(int index)
        {
            haggleTries--;
            int charisma = Skills.Level(Save.skills[(int)Skill.Charisma]), business = Skills.Level(Save.skills[(int)Skill.Business]);
            float chance = 0.35f + charisma * 0.05f + business * 0.04f;
            int cap = Mathf.RoundToInt(Sticker(index) * 0.15f);
            if (UnityEngine.Random.value < chance && haggleOff < cap)
            {
                int off = Mathf.RoundToInt(Sticker(index) * UnityEngine.Random.Range(0.03f, 0.06f) / 50f) * 50;
                haggleOff = Mathf.Min(cap, haggleOff + Mathf.Max(50, off));
                GainXp(Skill.Charisma, 25);
                Sfx("jingle_money", 0.5f);
            }
            else
            {
                haggleDone = true;
                Sfx("ui_error_004", 0.4f);
            }
            OpenDeal(index);
        }

        void BuyCarFor(int index, int payNow, int weekly, int owed)
        {
            if (superOut) { Toast("Park the Phantom first.", true); return; }
            if (renting) ReturnRental();                   // the rental goes back, your own car joins the others at home
            int trade = TradeIn();
            PayBusiness(payNow, "Car");   // dirty cash works (25% extra under the table)
            UnblockCar();
            if (bow != null) Destroy(bow);
            Destroy(MyCar.gameObject);
            KeepOldCar();
            Save.car = index;
            Save.carClaimed = true;
            Save.carFuel = 100;
            Save.carPaint = ""; Save.carGlow = ""; Save.carSpoiler = false; Save.carStage = 0; Save.carParts = new int[PerfParts.Length]; Save.carRim = Save.carCaliper = Save.carTint = 0; Save.kit = new int[10]; Save.kitFinish = 0; Save.nitrous = 0; Save.carLook = new CarLook();
            Save.carX = LotExit(index).x; Save.carZ = LotExit(index).z; Save.carYaw = LotYaw(index);
            if ((IsLegend(index) || IsBrand(index) || lotNow != null) && !string.IsNullOrEmpty(legendWant)) Save.carPaint = legendWant;   // the color you left it in
            legendWant = null;
            Save.parkedOnStreetAt = -1;
            Save.loanWeekly = weekly; Save.loanLeft = owed;
            haggleCar = -1;
            if (lotNow != null && Abroad.Here != null) { carSpot = null; Save.carGarage = 0; spawnY = lotNow.O.y; }      // drive it over there; once you fly home it stands in your driveway
            SpawnMyCar(true); spawnY = 0;   // the new car waits on the lot, ready to drive off
            RefreshFleet();
            Sfx("jingle_money", 0.7f);
            Burst(MyCar.transform.position + Vector3.up * 2, Hud.Gold);
            Toast("You bought the " + MyCar.Spec.Full + "!" + (trade > 0 ? " Trade-in: $" + trade.ToString("N0") + "." : "") + (weekly > 0 ? " $" + weekly + " a week goes on your bills." : "") + (Abroad.Here != null && Abroad.Here != Abroad.Coast && lotNow != null ? " Drive it here as long as you like. They ship it home for you when you leave." : ""));
        }

        void CarsNewDay()
        {
            if (Save.day % 7 == 0 && Save.loanLeft > 0)
            {
                int pay = Mathf.Min(Save.loanWeekly, Save.loanLeft);
                Save.billsDue += pay;
                Save.loanLeft -= pay;
                Toast(Save.loanLeft > 0 ? "Car payment: $" + pay + " added to your bills ($" + Save.loanLeft.ToString("N0") + " to go)." : "Last car payment added to your bills. The car is all yours!");
            }
        }

        // ---------- The service bay ----------

        // The service garage: an enclosed shop with a roll-up door facing Auto Row. Drive up and the
        // door rolls up; pull in and stop, and the Customize menu opens for the car you're in.
        Transform bayDoor;
        float bayDoorOpen;
        bool bayPopped, bayFromOutside;   // the menu pops only after you drive in from outside
        static readonly Rect BayInside = new Rect(118.2f, -28.4f, 6.6f, 6.2f);   // world x/z inside the walls
        static readonly Vector3 BayDoorAt = new Vector3(117.9f, 0, -25.3f);

        void BuildBay()
        {
            var g = new GameObject("Row Motors Service").transform;
            g.SetParent(Town.transform, false);
            g.position = BayAt;
            var wall = Shapes.Mat(Shapes.Hex("#E8EBF0"), 0.35f);
            var steel = Shapes.Mat(Shapes.Hex("#3B4A63"), 0.5f);
            var roof = Shapes.Mat(Shapes.Hex("#2D6CDF"), 0.45f);
            var dark = Shapes.Mat(Shapes.Hex("#1E1F26"), 0.3f);
            Look.Ground(g, new Rect(-3.6f, -3.5f, 7.2f, 7.0f), 0.025f, Shapes.Mat(Shapes.Hex("#5E6470"), 0.55f), "Bay floor");
            // Walls: back (east), both sides, and the front around the door opening.
            Shapes.Box(g, new Vector3(3.6f, 1.8f, 0), new Vector3(0.2f, 3.6f, 7.2f), wall, "Back wall");
            foreach (var z in new[] { -3.5f, 3.5f }) Shapes.Box(g, new Vector3(0, 1.8f, z), new Vector3(7.4f, 3.6f, 0.2f), wall, "Side wall");
            foreach (var z in new[] { -3.05f, 3.05f }) Shapes.Box(g, new Vector3(-3.6f, 1.8f, z), new Vector3(0.24f, 3.6f, 0.9f), steel, "Door post");
            Shapes.Box(g, new Vector3(-3.6f, 3.3f, 0), new Vector3(0.24f, 0.6f, 5.2f), steel, "Door header");
            Shapes.RoundedBox(g, new Vector3(0, 3.7f, 0), new Vector3(7.8f, 0.22f, 7.6f), roof, "Roof", false, 0.05f);
            Shapes.Box(g, new Vector3(-3.78f, 3.18f, 0), new Vector3(0.32f, 0.36f, 5.3f), dark, "Door drum");
            // The roll-up door: slats on a panel that shrinks up into the drum.
            var door = new GameObject("Bay door").transform;
            door.SetParent(g, false);
            door.localPosition = new Vector3(-3.6f, 3.0f, 0);
            var panel = new GameObject("Panel").transform;
            panel.SetParent(door, false);
            panel.localPosition = new Vector3(0, -1.5f, 0);
            Shapes.Box(panel, Vector3.zero, new Vector3(0.08f, 3.0f, 5.2f), Shapes.Mat(Shapes.Hex("#C9CED6"), 0.6f), "Door");
            for (int i = 0; i < 10; i++) Shapes.Box(panel, new Vector3(-0.05f, -1.35f + i * 0.3f, 0), new Vector3(0.03f, 0.04f, 5.15f), Shapes.Mat(Shapes.Hex("#8E95A1"), 0.5f), "Slat");
            Shapes.Box(panel, new Vector3(-0.07f, -1.2f, 0), new Vector3(0.04f, 0.08f, 0.6f), dark, "Handle");
            bayDoor = door;
            // Inside: light strips, a lift, the tool cabinet and a tire stack.
            foreach (var z in new[] { -1.6f, 1.6f }) Shapes.Box(g, new Vector3(0, 3.55f, z), new Vector3(5.6f, 0.05f, 0.25f), Shapes.Glow(Shapes.Hex("#EAF3FF")), "Light");
            var lamp = new GameObject("Bay light").AddComponent<Light>();
            lamp.transform.SetParent(g, false); lamp.transform.localPosition = new Vector3(0, 3.2f, 0);
            lamp.type = LightType.Point; lamp.range = 9f; lamp.intensity = 1.6f; lamp.color = new Color(0.92f, 0.96f, 1f);
            foreach (var z in new[] { -1.25f, 1.25f }) Shapes.Box(g, new Vector3(0.2f, 0.05f, z), new Vector3(3.6f, 0.06f, 0.5f), Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f), "Lift arm");
            for (int i = 0; i < 7; i++) Shapes.Box(g, new Vector3(-3.3f, 0.04f, -2.6f + i * 0.87f), new Vector3(0.18f, 0.012f, 0.45f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#F2C14E" : "#1E1F26"), 0.3f), "Stripe");
            var cab = new GameObject("Service desk").transform;
            cab.SetParent(g, false);
            cab.position = BayAt + new Vector3(2.75f, 0, 2.85f);
            cab.rotation = Quaternion.Euler(0, 90, 0);
            Shapes.RoundedBox(cab, new Vector3(0, 0.55f, 0), new Vector3(0.7f, 1.1f, 1.4f), Shapes.Mat(Shapes.Hex("#D9443A"), 0.5f), "Cabinet", false, 0.04f);
            for (int i = 0; i < 4; i++) Shapes.Box(cab, new Vector3(0.36f, 0.25f + i * 0.24f, 0), new Vector3(0.02f, 0.03f, 1.0f), Shapes.Mat(Shapes.Hex("#C8CDD6"), 0.8f), "Handle");
            for (int i = 0; i < 3; i++) Shapes.Cylinder(g, new Vector3(3.0f, 0.14f + i * 0.26f, -2.9f), new Vector3(0.7f, 0.12f, 0.7f), dark, "Tire");
            Town.Sign(BayAt + new Vector3(-3.85f, 4.25f, 0), 270, "Row Motors Service", "#2D6CDF", 4.4f, 0.7f, g);
            // Walls you bump into on foot and in a car (the door is open whenever a car is close).
            var walls = new[]
            {
                new Rect(BayAt.x + 3.5f, BayAt.z - 3.6f, 0.3f, 7.2f),
                new Rect(BayAt.x - 3.7f, BayAt.z - 3.65f, 7.4f, 0.3f),
                new Rect(BayAt.x - 3.7f, BayAt.z + 3.35f, 7.4f, 0.3f),
                new Rect(BayAt.x - 3.75f, BayAt.z - 3.55f, 0.3f, 0.95f),
                new Rect(BayAt.x - 3.75f, BayAt.z + 2.6f, 0.3f, 0.95f),
            };
            foreach (var r in walls) { Town.Solids.Add(r); Car.Solids.Add(r); }
            var box = cab.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.6f, 0); box.size = new Vector3(1.0f, 1.3f, 1.6f);
            bayThing = cab.gameObject.AddComponent<Thing>();
            bayThing.Id = "bay";
            bayThing.Title = "Row Motors Service & Performance";
            bayThing.Stand = cab.position + new Vector3(0, 0, -0.95f); bayThing.Face = 0;
            bayThing.Add(new Act { Name = "Customize your car", Minutes = 0, Anim = "idle", Line = "What can you do for my ride?", OnDone = l => l.OpenBay() });
            bayThing.Add(new Act { Name = "Learn from the mechanics", Minutes = 60, Anim = "punch", Trains = Skill.Mechanic, Xp = 40, Also = new[] { (Need.Hygiene, -8f), (Need.Fun, 6f) }, Line = "Show me how that works?" });
        }

        bool CarInBay => MyCar != null && BayInside.Contains(new Vector2(MyCar.transform.position.x, MyCar.transform.position.z));

        /// Rolls the door up as you come near (on foot or driving), and pops the Customize menu
        /// when you pull in and stop.
        void BayTick()
        {
            if (bayDoor == null) return;
            bool carNear = InCar && MyCar != null && ((MyCar.transform.position - BayDoorAt).magnitude < 13 || CarInBay);
            bool footNear = !InCar && You != null && ((You.transform.position - BayDoorAt).magnitude < 4.5f
                || BayInside.Contains(new Vector2(You.transform.position.x, You.transform.position.z)));
            bool want = carNear || footNear || testing;
            float before = bayDoorOpen;
            bayDoorOpen = Mathf.MoveTowards(bayDoorOpen, want ? 1 : 0, Time.unscaledDeltaTime / (want ? 1.3f : 1.8f));
            if (before != bayDoorOpen)
            {
                if ((before == 0 || before == 1) && Time.timeSinceLevelLoad > 2 && (carNear || footNear)) Sfx("ui_open_002", 0.3f);
                float k = 1 - 0.94f * Mathf.SmoothStep(0, 1, bayDoorOpen);
                bayDoor.localScale = new Vector3(1, k, 1);   // the panel hangs from the drum, so it rolls up into it
            }
            // Pulled in and stopped: open Customize for this car, once per visit.
            if (InCar && !CarInBay) bayFromOutside = true;
            if (InCar && CarInBay && !testing)
            {
                if (!bayPopped && bayFromOutside && Mathf.Abs(MyCar.Speed) < 1.2f && bayDoorOpen > 0.9f)
                {
                    bayPopped = true; bayFromOutside = false;
                    MyCar.Stop();
                    Toast("Welcome to Row Motors Service! What are we doing to the " + MyCar.Spec.Name + " today?");
                    OpenBay();
                }
            }
            else if (!CarInBay) bayPopped = false;
        }

        bool CarAtBay => MyCar != null && (InCar ? (CarInBay || (MyCar.transform.position - BayAt).magnitude < 16) : (MyCar.transform.position - BayAt).magnitude < 16);
        int Shop(int cost) => Mathf.RoundToInt(cost * (1 - Skills.Level(Save.skills[(int)Skill.Mechanic]) * 0.04f) / 10f) * 10;

        /// Customize: the graphic shop screen (LifeGarageShop).
        void OpenBay() => OpenGarage();

        /// The old list version, kept for the earlier screenshot tours.
        void OpenBayMenu()
        {
            var items = new List<(string, string, bool, Action)>();
            string far = CarAtBay ? null : "Drive your car here first";
            int paint = Shop(600), glow = Shop(450), spoiler = Shop(380);
            items.Add(("New paint", far ?? "$" + paint + "  ·  8 colors", far == null && CanBuy(Save, paint), () => PickPaint(paint)));
            items.Add(("Underglow lights", far ?? "$" + glow + "  ·  4 colors", far == null && CanBuy(Save, glow), () => PickGlow(glow)));
            items.Add(("Body kit", far ?? "Bumpers, skirts, flares, wings, exhaust, lights, stripes", far == null, OpenBodyKit));
            int st = Save.carStage;
            string engine = st >= 3 ? "Fully tuned" : StageName[st] + "  ·  $" + Shop(StageCost[st]).ToString("N0");
            items.Add(("Engine upgrade", far ?? engine, far == null && st < 3 && CanBuy(Save, Shop(StageCost[Mathf.Min(st, 2)])), () =>
            {
                Spend(Shop(StageCost[st]), "Engine");
                Save.carStage++;
                MyCar.Spec = MySpec();
                Burst(MyCar.transform.position + Vector3.up * 1.5f, Hud.Gold);
                Sfx("jingle_skill", 0.6f);
                Toast(StageName[st] + " done! Top speed now about " + Mathf.RoundToInt(MyCar.Spec.TopSpeed * 2.237f) + " mph.");
            }));
            int nosCost = Shop(Save.nitrous == 0 ? 4500 : 7500);
            items.Add(("Nitrous", far ?? (Save.nitrous >= 2 ? "Dual bottles installed" : (Save.nitrous == 0 ? "Single bottle · 4 s boost" : "Dual bottles · 7 s boost") + "  ·  $" + nosCost.ToString("N0")), far == null && Save.nitrous < 2 && CanBuy(Save, nosCost), () =>
            {
                PayBusiness(nosCost, "Nitrous");
                Save.nitrous++;
                MyCar.NitroLeft = Save.nitrous == 2 ? 7f : 4f;
                Burst(MyCar.transform.position + Vector3.up * 1.5f, Shapes.Hex("#5AB8FF"));
                Sfx("jingle_skill", 0.6f);
                Toast("Nitrous installed. Hold NOS while you're on the gas. It refills on its own.");
            }));
            items.Add(("Performance shop", far ?? "Real brands: turbo and twin-turbo kits, superchargers, cams, exhaust, tunes and more", far == null, OpenPerf));
            items.Add(("Wheels, brakes & tint", far ?? "BBS, Volk, HRE, Vossen wheels · Brembo calipers · LLumar tint", far == null, OpenStyle));
            Tiles("Customize your " + MyCar.Spec.Name, items, 2);
        }

        void PickPaint(int cost)
        {
            var items = new List<(string, string, bool, Action)>();
            foreach (var (name, hex) in Paints)
            {
                var h = hex; var n = name;
                items.Add((n, Save.carPaint == h ? "Current color" : "$" + cost, Save.carPaint != h, () =>
                {
                    Spend(cost, "Paint");
                    Save.carPaint = h;
                    RebuildCar();
                    Toast("Fresh " + n.ToLower() + " paint!");
                }));
            }
            Tiles("Pick a paint color", items, 4);
        }

        void PickGlow(int cost)
        {
            var items = new List<(string, string, bool, Action)>();
            foreach (var (name, hex) in Glows)
            {
                var h = hex; var n = name;
                items.Add((n, Save.carGlow == h ? "Installed" : "$" + cost, Save.carGlow != h, () => { Spend(cost, "Underglow"); Save.carGlow = h; ApplyMods(MyCar); Toast(n + " underglow installed. It really pops at night!"); }));
            }
            if (!string.IsNullOrEmpty(Save.carGlow)) items.Add(("Remove it", "Free", true, () => { Save.carGlow = ""; ApplyMods(MyCar); }));
            Tiles("Underglow color", items, 3);
        }

        /// Respawns your car so paint starts from the factory colors.
        void RebuildCar()
        {
            if (MyCar != null && BlenderCar.Is(MyCar.Spec.Kit) && (superOut || MyCar.Spec.Kit == Car.Lineup[Mathf.Clamp(Save.car, 0, Car.Lineup.Length - 1)].Kit) && (bow == null || !Save.carClaimed))
            {
                // Blender cars repaint in place, so nothing respawns (you may be sitting in it).
                ShopApplyLook();
                MyCar.Spec = MySpec();
                Burst(MyCar.transform.position + Vector3.up * 1.5f, Hud.Gold);
                Sfx("jingle_money", 0.5f);
                return;
            }
            if (superOut)
            {
                Repaint(superCar.gameObject, SuperSpec.Kit, Shapes.Hex(SuperSpec.Paint));
                ApplyMods(superCar);
                superCar.Spec = MySpec();
                Burst(superCar.transform.position + Vector3.up * 1.5f, Hud.Gold);
                Sfx("jingle_money", 0.5f);
                return;
            }
            SaveCar();
            UnblockCar();
            bool below = Save.carBelow;
            Destroy(MyCar.gameObject);
            SpawnMyCar(!below);   // stays where it is (the bay), not sent home
            Burst(MyCar.transform.position + Vector3.up * 1.5f, Hud.Gold);
            Sfx("jingle_money", 0.5f);
        }

        // ---------- Screenshot tour ----------

        IEnumerator CarShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            Save.day = 4; Save.minute = 13 * 60;
            Save.money = 30000;
            Save.carClaimed = true;
            // The deal sheet after a good haggle.
            haggleCar = 2; haggleOff = 1100; haggleTries = 1; haggleDone = false;
            OpenDeal(2);
            yield return snap("54-car-deal", 1.2f);
            Hud.CloseModal();
            // Your car in the service bay, painted with underglow and a spoiler.
            SaveCar();
            UnblockCar();
            MyCar.transform.SetPositionAndRotation(BayAt, Quaternion.Euler(0, 180, 0));
            MyCar.Stop();
            Save.carPaint = Paints[1].hex; Save.carGlow = Glows[1].hex; Save.carSpoiler = true;
            RebuildCar();
            MyCar.transform.SetPositionAndRotation(BayAt, Quaternion.Euler(0, 180, 0));
            You.Place(bayThing.Stand, 270);
            Cam(BayAt + new Vector3(-1, 0.5f, 0), 150, 22, 9f);
            yield return snap("55-service-bay", 2f);
            You.Place(bayThing.Stand, 270);
            OpenBayMenu();
            yield return snap("56-customize", 1.2f);
            Hud.CloseModal();
            PickPaint(600);
            yield return snap("57-paint-colors", 1.2f);
            Hud.CloseModal();
            // Underglow at night.
            Save.minute = 22 * 60;
            Cam(BayAt + new Vector3(0, 0.4f, 0), 210, 16, 8f);
            yield return snap("58-underglow-night", 2.5f);
            Save.minute = 13 * 60;
        }
    }
}
