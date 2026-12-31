using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Furniture and equipment for the rooms you can walk into, made to the same level as the
    /// Main Street shops: drawers with handles, stitched cushions, burners with grates, books that lean.
    /// Every piece stands on its own foot with its front toward local -z and fills the size it is given.
    /// Each kind is made once per size and look, then copied, so a room full of chairs shares one mesh.
    public partial class Town
    {
        /// The colors a room is furnished in.
        public class Decor
        {
            public string Wood = "#8A5E3A", Front = "#33414A", Accent = "#B5532F", Top = "#DCD5C8", Seat = "#5B6B73", Leg = "#25272B";
            public bool Steel;          // working kitchens and workshops: steel tops
            public string[] Stock;      // what's on the shelves, by color
            public int Fill;            // and by kind: 0 boxes, 1 books, 2 bottles and jars, 3 toys, 4 loaves, 5 folded clothes
            public string Key => Wood + Front + Accent + Top + Seat + Leg + Steel + Fill + (Stock != null ? string.Join("", Stock) : "");
        }

        public static partial class Fit
        {
            public static Decor Look = new Decor();
            delegate void Maker(Pen p, float w, float h, float d, int seed);

            static readonly Dictionary<string, Maker> makers = new Dictionary<string, Maker>(System.StringComparer.OrdinalIgnoreCase)
            {
                ["kitchenBar"] = Counter, ["desk"] = Desk, ["deskCorner"] = Desk,
                ["table"] = FarmTable, ["tableRound"] = PedestalTable, ["tableCloth"] = DressedTable, ["tableGlass"] = GlassTable,
                ["tableCoffee"] = CoffeeTable, ["tableCoffeeGlass"] = GlassCoffeeTable, ["sideTable"] = SideTable, ["sideTableDrawers"] = SideTable, ["cabinetBedDrawerTable"] = Dresser, ["cabinetBedDrawer"] = Dresser,
                ["chair"] = WoodChair, ["chairCushion"] = DiningChair, ["chairModernCushion"] = ShellChair, ["chairModernFrameCushion"] = StylingChair, ["chairDesk"] = OfficeChair, ["stoolBar"] = BarStool, ["stoolBarSquare"] = BarStool, ["bench"] = PadBench,
                ["loungeSofa"] = Sofa, ["loungeSofaLong"] = Sofa, ["loungeDesignSofa"] = Sofa, ["loungeSofaCorner"] = Sofa, ["loungeChair"] = Sofa, ["loungeChairRelax"] = Sofa, ["loungeDesignChair"] = ReadingChair,
                ["computerScreen"] = Screen, ["computerKeyboard"] = Keys, ["laptop"] = Laptop, ["televisionModern"] = Television, ["televisionVintage"] = Television, ["cabinetTelevision"] = MediaUnit, ["cabinetTelevisionDoors"] = MediaUnit, ["radio"] = Radio, ["speaker"] = Speaker, ["speakerSmall"] = Speaker,
                ["kitchenCabinet"] = BaseCabinet, ["kitchenCabinetDrawer"] = DrawerCabinet, ["kitchenSink"] = Sink, ["kitchenStove"] = Range, ["kitchenStoveElectric"] = Range, ["kitchenFridge"] = Fridge, ["kitchenFridgeLarge"] = Fridge, ["kitchenFridgeSmall"] = SmallFridge, ["kitchenCoffeeMachine"] = CoffeeMaker, ["hoodLarge"] = Hood, ["hoodModern"] = Hood, ["toaster"] = Toaster, ["kitchenBlender"] = Blender, ["kitchenMicrowave"] = Microwave,
                ["bookcaseOpen"] = Stocked, ["bookcaseOpenLow"] = Books, ["bookcaseClosedDoors"] = Wardrobe, ["bookcaseClosed"] = Wardrobe, ["bookcaseClosedWide"] = Books,
                ["pottedPlant"] = PotPlant, ["plantSmall1"] = PotPlant, ["plantSmall2"] = PotPlant, ["plantSmall3"] = PotPlant,
                ["cardboardBoxClosed"] = Carton, ["bedSingle"] = Bed, ["bedDouble"] = Bed, ["bathtub"] = Tub, ["toilet"] = Toilet, ["toiletSquare"] = Toilet, ["bathroomSink"] = Basin, ["bathroomSinkSquare"] = Basin, ["bathroomMirror"] = Mirror, ["washer"] = WashMachine, ["dryer"] = WashMachine, ["trashcan"] = Bin,
                ["lampRoundTable"] = TableLamp, ["lampSquareTable"] = TableLamp, ["lampRoundFloor"] = FloorLamp, ["lampSquareFloor"] = FloorLamp, ["lampSquareCeiling"] = DrumLamp,
                ["ringLight"] = RingLight, ["softbox"] = Softbox, ["ledPanel"] = LedPanel, ["tripod"] = Tripod, ["photoCam"] = PhotoCam, ["cinemaCam"] = CinemaCam, ["backdrop"] = Backdrop, ["greenScreen"] = GreenScreen, ["streamDesk"] = StreamDesk, ["gearWall"] = GearWall, ["swatchWall"] = SwatchWall, ["fishCase"] = FishCase, ["lobsterTank"] = LobsterTank, ["trophyFish"] = TrophyFish, ["rugRack"] = RugRack, ["clothesRail"] = ClothesRail, ["moodBoard"] = MoodBoard, ["balloonArch"] = BalloonArch, ["lightPost"] = LightPost, ["flowerArch"] = FlowerArch, ["cakeTable"] = CakeTable,
                ["homeRug"] = HomeRug, ["homeUpper"] = HomeUpper, ["homeShower"] = HomeShower, ["homeCoats"] = HomeCoats, ["homeLaundry"] = HomeLaundry,
                ["cup-coffee"] = Mug, ["mug"] = Mug, ["debris-tire"] = Tire, ["wheel-dark"] = Tire,
                ["passShelf"] = PassShelf, ["potRack"] = PotRack, ["knifeStrip"] = KnifeStrip, ["chopBoard"] = ChopBoard, ["plateStack"] = PlateStack, ["brickOven"] = BrickOven, ["pizza-box"] = PizzaBox, ["menuBoard"] = MenuBoard, ["fryer"] = Fryer,
                ["carLift"] = CarLift, ["toolChest"] = ToolChest, ["pegTools"] = PegTools, ["workbench"] = Workbench, ["oilDrum"] = OilDrum, ["floorJack"] = FloorJack, ["drainPan"] = DrainPan, ["compressor"] = Compressor, ["examTable"] = ExamTable,
                ["wardBed"] = WardBed, ["medCart"] = MedCart, ["vitals"] = Vitals, ["dripPole"] = DripPole, ["labKit"] = LabKit, ["eyeChart"] = EyeChart, ["wardCurtain"] = WardCurtain, ["wheelchair"] = Wheelchair, ["caseBoard"] = CaseBoard,
                ["locker"] = Locker, ["punchBag"] = PunchBag, ["filing"] = Filing, ["copier"] = Copier, ["waterCooler"] = WaterCooler, ["flagStand"] = FlagStand, ["whiteboard"] = Whiteboard, ["gondola"] = Gondola, ["pillShelf"] = PillShelf,
                ["pillTray"] = PillTray, ["paperBags"] = PaperBags, ["glassCounter"] = GlassCounter, ["ammoShelf"] = AmmoShelf, ["rangeBooth"] = RangeBooth, ["mannequin"] = Mannequin, ["vaultDoor"] = VaultDoor, ["ropeLine"] = RopeLine, ["mixer"] = Mixer,
                ["micStand"] = MicStand, ["acoustic"] = Acoustic, ["goldRecord"] = GoldRecord, ["guitar"] = Guitar, ["tvCamera"] = TvCamera, ["videoWall"] = VideoWall, ["anchorDesk"] = AnchorDesk, ["brewTank"] = BrewTank, ["tapRow"] = TapRow,
                ["barrel"] = Barrel, ["treadmill"] = Treadmill, ["benchPress"] = BenchPress, ["dumbbells"] = Dumbbells, ["mirrorWall"] = MirrorWall, ["yogaMat"] = YogaMat, ["massageTable"] = MassageTable, ["candles"] = Candles, ["rollDoor"] = RollDoor,
                ["handTruck"] = HandTruck, ["fireplace"] = Fireplace, ["trophy"] = Trophy, ["trophyShelf"] = TrophyShelf, ["golfBag"] = GolfBag, ["helmetRack"] = HelmetRack, ["arcade"] = Arcade, ["clawGame"] = ClawGame, ["shoeWall"] = ShoeWall,
                ["ballReturn"] = BallReturn, ["petBed"] = PetBed, ["toyBasket"] = ToyBasket, ["bowls"] = Bowls, ["easel"] = Easel, ["armyBunk"] = ArmyBunk, ["footlocker"] = Footlocker, ["messTable"] = MessTable, ["barberChair"] = BarberChair, ["simPod"] = SimPod, ["liftDoors"] = LiftDoors, ["serverRack"] = ServerRack, ["turntable"] = Turntable,
                ["backBar"] = BackBar, ["longBar"] = LongBar, ["djDesk"] = DjDesk, ["speakerStack"] = SpeakerStack, ["chandelier"] = Chandelier, ["highTable"] = HighTable, ["bottleService"] = BottleService, ["drape"] = Drape, ["boxTruss"] = BoxTruss,
                ["goKart"] = GoKart, ["column"] = Column, ["planterBox"] = PlanterBox, ["turnstile"] = Turnstile, ["mailWall"] = MailWall, ["cctvWall"] = CctvWall, ["bouquet"] = Bouquet, ["grandPiano"] = GrandPiano, ["cableTower"] = CableTower,
                ["spinBike"] = SpinBike, ["acUnit"] = AcUnit, ["vending"] = Vending, ["binStation"] = BinStation, ["sculpture"] = Sculpture, ["buildStack"] = BuildStack, ["danceTiles"] = DanceTiles, ["hangingPlant"] = HangingPlant, ["trussPost"] = TrussPost, ["carDisc"] = CarDisc, ["hoseReel"] = HoseReel, ["detailCart"] = DetailCart, ["ammoCans"] = AmmoCans, ["armorStand"] = ArmorStand,
                ["washBrush"] = WashBrush, ["washRoller"] = WashRoller, ["washArch"] = WashArch, ["stripCurtain"] = StripCurtain, ["suds"] = Suds, ["washMitter"] = WashMitter, ["washFoam"] = WashFoam, ["washDryer"] = WashDryer, ["washPanel"] = WashPanel, ["coinWasher"] = CoinWasher, ["washLoad"] = WashLoad, ["dryerStack"] = DryerStack, ["laundryCart"] = LaundryCart, ["steamPress"] = SteamPress, ["garmentRail"] = GarmentRail, ["baggedClothes"] = BaggedClothes,
                ["dinerBench"] = DinerBench, ["dinerTable"] = DinerTable, ["dinerStool"] = DinerStool, ["jukebox"] = Jukebox, ["pieCase"] = PieCase, ["checker"] = Checker, ["barberStation"] = BarberStation, ["barberPole"] = BarberPole, ["poleStripe"] = PoleStripe, ["inkBed"] = InkBed, ["inkCart"] = InkCart, ["flashWall"] = FlashWall, ["neonHeart"] = NeonHeart, ["laundryPile"] = LaundryPile, ["sewingMachine"] = SewingMachine, ["dinerPlate"] = DinerPlate, ["milkshake"] = Milkshake, ["barberBottles"] = BarberBottles,
                ["parasol"] = Parasol, ["clothesBasket"] = ClothesBasket, ["parcelShelf"] = ParcelShelf, ["lectern"] = Lectern, ["pergola"] = Pergola, ["firePit"] = FirePit, ["fireBench"] = FireBench, ["stringLights"] = StringLights, ["viewScope"] = ViewScope, ["sunLounger"] = SunLounger, ["poolLadder"] = PoolLadder, ["laneRope"] = LaneRope, ["startBlock"] = StartBlock, ["towelShelf"] = TowelShelf, ["robeHooks"] = RobeHooks, ["saunaBench"] = SaunaBench, ["saunaStove"] = SaunaStove, ["shower"] = Shower, ["hotTub"] = HotTub, ["lifeRing"] = LifeRing, ["poolClock"] = PoolClock,
                ["palmPot"] = PalmPot, ["rower"] = Rower, ["kettlebells"] = Kettlebells, ["spaDesk"] = SpaDesk, ["wallCabinet"] = WallCabinet, ["kitchenSplash"] = KitchenSplash, ["towelRail"] = TowelRail, ["entryBench"] = EntryBench,
            };

            static readonly Dictionary<string, GameObject> made = new Dictionary<string, GameObject>();
            static Transform store;

            public static bool Knows(string name) => makers.ContainsKey(name);

            /// One piece, standing at a place in the parent's own space. Null when there's no such piece.
            /// Gets a piece ready a little at a time, so that Make only has to copy it.
            public static System.Collections.IEnumerator Ready(string name, Vector3 size, int seed)
            {
                if (!makers.TryGetValue(name, out var maker)) yield break;
                if (size.y <= 0) size.y = 1;
                seed = Mathf.Abs(seed) % 4; string key = name + size.ToString("F2") + seed + Look.Key; if (made.TryGetValue(key, out var first) && first != null) yield break;
                var k = new Kit { Chart = true }; maker(new Pen(k, 0, 0), size.x, size.y, size.z, seed + 1); yield return null;
                if (store == null) { store = new GameObject("Fittings").transform; store.gameObject.SetActive(false); }
                for (var b = k.BuildSteps(store, name, true, true); b.MoveNext();) yield return null;
                if (made.TryGetValue(key, out first) && first != null) yield break;      // somebody else wanted one meanwhile
                first = k.Built; foreach (var f in first.GetComponentsInChildren<MeshFilter>(true)) f.sharedMesh.name = SharedMesh;
                first.AddComponent<Fitting>().Key = key; made[key] = first;
            }

            public static GameObject Make(Transform parent, string name, Vector3 at, float yaw, Vector3 size, int seed = 0)
            {
                if (!makers.TryGetValue(name, out var maker)) return null;
                if (size.y <= 0) size.y = 1;
                seed = Mathf.Abs(seed) % 4;
                string key = name + size.ToString("F2") + seed + Look.Key;
                if (!made.TryGetValue(key, out var first) || first == null)
                {
                    var k = new Kit { Chart = true };
                    maker(new Pen(k, 0, 0), size.x, size.y, size.z, seed + 1);
                    if (store == null) { store = new GameObject("Fittings").transform; store.gameObject.SetActive(false); }
                    first = k.Build(store, name, true, true);
                    // Not named like the meshes a room owns: taking one room down mustn't take a chair the next room shares.
                    foreach (var f in first.GetComponentsInChildren<MeshFilter>(true)) f.sharedMesh.name = SharedMesh;
                    first.AddComponent<Fitting>().Key = key;
                    made[key] = first;
                }
                var go = Object.Instantiate(first, parent, false);
                go.name = name;
                go.transform.localPosition = at; go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                return go;
            }

            /// The same piece drawn straight into a shape that's being made, so a hall full of furniture is one shape.
            public static bool Into(Kit k, string name, Vector3 at, float yaw, Vector3 size, int seed = 0)
            {
                if (!makers.TryGetValue(name, out var maker)) return false; if (size.y <= 0) size.y = 1;
                maker(new Pen(k, at.x, at.z, yaw, at.y), size.x, size.y, size.z, Mathf.Abs(seed) % 4 + 1); return true;
            }

            const string SharedMesh = "fitting mesh";

            /// Lets go of every piece no room or shop has a copy of any more. Call it a frame after a room is
            /// taken down, once its copies are really gone. A piece that's wanted again is made again.
            public static void Sweep()
            {
                if (store == null) return;
                var used = new HashSet<string>();
                foreach (var f in Object.FindObjectsByType<Fitting>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (f.transform.parent != store) used.Add(f.Key);
                var gone = new List<string>(); foreach (var kv in made) if (!used.Contains(kv.Key)) gone.Add(kv.Key);
                foreach (var key in gone)
                {
                    var first = made[key]; made.Remove(key); if (first == null) continue;
                    foreach (var f in first.GetComponentsInChildren<MeshFilter>(true)) Object.Destroy(f.sharedMesh);
                    Object.Destroy(first);
                }
            }

            // ---------- Making parts ----------

            static Material roomPane;
            /// The shop glass, a little softer, so the lamps close to it don't burn white spots into it.
            static Material Pane
            {
                get
                {
                    if (roomPane != null) return roomPane;
                    roomPane = new Material(Town.Pane) { name = "Room glass" }; roomPane.SetFloat("_Smoothness", 0.86f); return roomPane;
                }
            }
            /// Clear window glass for a house.
            public static Material HouseGlass => Pane;
            static Material Copper => Surf.Get("brushed", "#C8794A") ?? Pt("#C8794A", 0.7f);
            static Material Dark => Pt("#1E2024", 0.5f);
            static Material White => Pt("#EEF0EE", 0.6f);
            static Material Steel => Surf.Get("brushed", "#BFC4C8") ?? Pt("#BFC4C8", 0.8f);
            static Material Brass => Pt("#B8924A", 0.8f);
            static Material Glow(string hex) => Shapes.Glow(Shapes.Hex(hex));
            static Material Cloth(string hex) => Sf("weave", hex);
            static Material Front => Paintish(Look.Front);
            static Material Paintish(string hex) { Color.RGBToHSV(Shapes.Hex(hex), out float h, out float s, out float v); return h > 0.03f && h < 0.115f && s > 0.3f && v < 0.82f ? Sf("timber", hex) : Pt(hex, 0.42f); }
            static Material Topping => Look.Steel ? Steel : Paintish(Look.Top) is var t && t.name.StartsWith("Surf") ? t : Sf("marble", Look.Top);

            static void Face4(Kit k, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                float u = (d - a).magnitude * 0.5f, v = (b - a).magnitude * 0.5f;
                if (Vector3.Dot(Vector3.Cross(b - a, d - a), outward) >= 0) k.Quad(m, a, b, c, d, Vector2.zero, new Vector2(0, v), new Vector2(u, v), new Vector2(u, 0));
                else k.Quad(m, a, d, c, b, Vector2.zero, new Vector2(u, 0), new Vector2(u, v), new Vector2(0, v));
            }

            /// A box with softened edges: cushions, doors of appliances, molded plastic. (x, y, z) is its middle.
            static void Soft(Pen p, Material m, float x, float y, float z, float sx, float sy, float sz, float r = 0.04f, float tilt = 0)
            {
                r = Mathf.Min(r, Mathf.Min(sx, Mathf.Min(sy, sz)) * 0.49f);
                var c = V(x, y, z); var e = V(sx, sy, sz) / 2; var n = e - Vector3.one * r;
                var rot = Quaternion.Euler(tilt, 0, 0);
                Vector3 W(Vector3 q) { q = c + rot * q; return p.P(q.x, q.y, q.z); }
                Vector3 D(Vector3 q) => p.Turn * (rot * q);
                Vector3 On(int axis, float s, float a, float b) { var q = Vector3.zero; q[axis] = s; q[(axis + 1) % 3] = a; q[(axis + 2) % 3] = b; return q; }
                for (int ax = 0; ax < 3; ax++)
                {
                    int u = (ax + 1) % 3, v = (ax + 2) % 3;
                    foreach (int s in new[] { -1, 1 })
                    {
                        // Up the b direction first, so grain and weave run along the piece.
                        Face4(p.K, m, W(On(ax, s * e[ax], -n[u], -n[v])), W(On(ax, s * e[ax], -n[u], n[v])), W(On(ax, s * e[ax], n[u], n[v])), W(On(ax, s * e[ax], n[u], -n[v])), D(On(ax, s, 0, 0)));
                        // The eased edge between this axis and the next.
                        foreach (int t in new[] { -1, 1 })
                        {
                            Vector3 A(float w) { var q = Vector3.zero; q[ax] = s * e[ax]; q[u] = t * n[u]; q[v] = w; return q; }
                            Vector3 B(float w) { var q = Vector3.zero; q[ax] = s * n[ax]; q[u] = t * e[u]; q[v] = w; return q; }
                            Vector3 M(float w) { var q = Vector3.zero; q[ax] = s * (n[ax] + r * 0.72f); q[u] = t * (n[u] + r * 0.72f); q[v] = w; return q; }
                            var o = Vector3.zero; o[ax] = s; o[u] = t; o = D(o);
                            Face4(p.K, m, W(A(-n[v])), W(A(n[v])), W(M(n[v])), W(M(-n[v])), o);
                            Face4(p.K, m, W(M(-n[v])), W(M(n[v])), W(B(n[v])), W(B(-n[v])), o);
                        }
                    }
                }
                foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) foreach (int l in new[] { -1, 1 })
                        {
                            Vector3 a = W(V(i * e.x, j * n.y, l * n.z)), b = W(V(i * n.x, j * e.y, l * n.z)), g = W(V(i * n.x, j * n.y, l * e.z)), mid = W(V(i, j, l) * (r * 0.58f) + V(i * n.x, j * n.y, l * n.z));
                            void T(Vector3 q0, Vector3 q1) { if (Vector3.Dot(Vector3.Cross(q1 - q0, mid - q0), D(V(i, j, l))) >= 0) p.K.Tri(m, q0, q1, mid, Vector2.zero, Vector2.up * 0.02f, Vector2.right * 0.02f); else p.K.Tri(m, q1, q0, mid, Vector2.zero, Vector2.up * 0.02f, Vector2.right * 0.02f); }
                            var ab = W(V(i * (n.x + r * 0.72f), j * (n.y + r * 0.72f), l * n.z)); var bg = W(V(i * n.x, j * (n.y + r * 0.72f), l * (n.z + r * 0.72f))); var ga = W(V(i * (n.x + r * 0.72f), j * n.y, l * (n.z + r * 0.72f)));
                            T(a, ab); T(ab, b); T(b, bg); T(bg, g); T(g, ga); T(ga, a);
                        }
            }

            /// A rod that narrows toward its far end.
            static void Taper(Pen p, Material m, Vector3 a, Vector3 b, float r, int sides, float rb) => p.K.Tube(m, p.P(a.x, a.y, a.z), p.P(b.x, b.y, b.z), r, sides, true, rb);

            static void Handle(Pen p, float x, float y, float z, float len, bool upright = false, Material m = null)
            {
                m = m ?? Nickel; var a = upright ? V(0, len / 2, 0) : V(len / 2, 0, 0); var c = V(x, y, z - 0.028f);
                p.Tube(m, c - a, c + a, 0.006f, 6);
                foreach (int e in new[] { -1, 1 }) p.Tube(m, c + a * (e * 0.8f), c + a * (e * 0.8f) + V(0, 0, 0.03f), 0.005f, 5);
            }

            /// A door or drawer front with a raised frame, facing -z. z is the cabinet's face.
            static void Panel(Pen p, Material m, float x, float y, float z, float w, float h, float rail = 0.055f)
            {
                p.Box(m, x, y, z - 0.008f, w, h, 0.016f, true);
                if (h < rail * 2.6f || w < rail * 2.6f) return;
                foreach (int e in new[] { -1, 1 }) { p.Box(m, x + e * (w / 2 - rail / 2), y, z - 0.021f, rail, h, 0.01f, true); p.Box(m, x, y + e * (h / 2 - rail / 2), z - 0.0205f, w - rail * 2, rail, 0.009f, true); }
            }

            static Material InkFor(int i) => Pt(Goods[Mathf.Abs(i) % 8], 0.4f);

            // ---------- Counters, desks and tables ----------

            static void Counter(Pen p, float w, float h, float d, int seed)
            {
                var f = Front; var wood = Paintish(Look.Wood);
                p.Box(Dark, 0, 0.05f, 0, w - 0.01f, 0.1f, d - 0.14f);
                // The side the guests see.
                p.Box(f, 0, h / 2 + 0.03f, d / 2 - 0.03f, w, h - 0.14f, 0.04f);
                int n = Mathf.Max(1, Mathf.RoundToInt(w / 0.5f)); float pw = w / n;
                for (int i = 0; i < n; i++)
                {
                    float x = -w / 2 + pw * (i + 0.5f);
                    foreach (int e in new[] { -1, 1 }) { p.Box(f, x + e * (pw / 2 - 0.045f), h / 2 + 0.03f, d / 2 - 0.004f, 0.05f, h - 0.18f, 0.014f); p.Box(f, x, h / 2 + 0.03f + e * (h / 2 - 0.12f), d / 2 - 0.0045f, pw - 0.14f, 0.05f, 0.013f, true); }
                }
                p.Box(Paintish(Look.Accent), 0, h - 0.055f, d / 2 - 0.001f, w, 0.025f, 0.012f, true);
                foreach (int e in new[] { -1, 1 }) p.Box(f, e * (w / 2 - 0.012f), h / 2 + 0.03f, -0.02f, 0.024f, h - 0.14f, d - 0.08f);
                // The side you work on: a shelf of boxes, cups and folded cloths.
                foreach (var y in new[] { 0.11f, 0.52f }) p.Box(wood, 0, y, -0.01f, w - 0.05f, 0.022f, d - 0.12f, true);
                var rng = new System.Random(seed * 71 + 3);
                foreach (var y in new[] { 0.12f, 0.53f })
                    for (float x = -w / 2 + 0.14f; x < w / 2 - 0.08f; x += 0.2f)
                        switch (rng.Next(4))
                        {
                            case 0: p.Box(InkFor(rng.Next(8)), x, y + 0.09f, -0.05f, 0.16f, 0.16f, 0.24f); p.Box(Pt("#F4F1E8", 0.3f), x, y + 0.1f, -0.172f, 0.1f, 0.05f, 0.004f); break;
                            case 1: for (int c = 0; c < 4; c++) p.Cyl(White, x, y + c * 0.045f, -0.14f, 0.032f, 0.075f, 9, 0.042f); break;
                            case 2: for (int c = 0; c < 4; c++) p.Box(Cloth(c % 2 == 0 ? "#E6E1D6" : Look.Accent), x, y + 0.015f + c * 0.026f, -0.12f, 0.17f, 0.024f, 0.2f); break;
                            default: Crate(new Pen(p.K, 0, 0) { At = p.P(x, y, -0.1f), Turn = p.Turn }, 0.17f, 0.13f, 0.26f); break;
                        }
                p.Box(Topping, 0, h - 0.02f, 0, w, 0.04f, d + 0.06f, true);
            }

            static void Desk(Pen p, float w, float h, float d, int seed)
            {
                var top = Paintish(Look.Wood); var f = Front; var leg = Pt(Look.Leg, 0.5f);
                p.Box(top, 0, h - 0.018f, 0, w, 0.036f, d, true);
                p.Box(leg, 0, h - 0.06f, d / 2 - 0.09f, w - 0.12f, 0.05f, 0.03f, true);
                p.Box(f, 0, h * 0.62f, d / 2 - 0.1f, w - 0.14f, h * 0.5f, 0.016f, true);
                // Drawers on one side, a steel frame on the other.
                float dw = Mathf.Min(0.42f, w * 0.3f), dx = w / 2 - dw / 2 - 0.05f;
                p.Box(f, dx, (h - 0.036f) / 2 + 0.03f, -0.01f, dw, h - 0.1f, d - 0.12f);
                float y = 0.1f; float[] tall = { 0.44f, 0.27f, 0.27f };
                foreach (var t in tall) { float dh = (h - 0.17f) * t; p.Box(f, dx, y + dh / 2, -d / 2 + 0.045f, dw - 0.02f, dh - 0.012f, 0.018f, true); Handle(p, dx, y + dh - 0.05f, -d / 2 + 0.036f, dw * 0.4f); y += dh; }
                foreach (int e in new[] { -1, 1 }) p.Box(leg, -w / 2 + 0.07f, h / 2 - 0.02f, e * (d / 2 - 0.08f), 0.04f, h - 0.04f, 0.04f);
                foreach (var ly in new[] { 0.03f, h - 0.06f }) p.Box(leg, -w / 2 + 0.07f, ly, 0, 0.038f, 0.038f, d - 0.12f, true);
                if (w < 1.0f) return;
                // What collects on a desk: a mat, a pen pot, trays of paper, sticky notes, a cable.
                Soft(p, Pt("#2A2D31", 0.25f), 0, h + 0.003f, -d * 0.14f, Mathf.Min(0.8f, w * 0.5f), 0.006f, d * 0.42f, 0.002f);
                float ex = -w / 2 + 0.16f, ez = d / 2 - 0.14f;
                p.Cyl(Pt("#2B2D31", 0.4f), ex - 0.06f, h, ez, 0.035f, 0.1f, 12);
                for (int i = 0; i < 5; i++) p.Tube(InkFor(i * 3 + seed), V(ex - 0.06f + (i % 3 - 1) * 0.012f, h + 0.02f, ez + (i / 3) * 0.012f), V(ex - 0.06f + (i - 2) * 0.018f, h + 0.17f, ez + (i % 2) * 0.03f), 0.0035f, 5);
                for (int t = 0; t < 2; t++) { p.Box(leg, dx, h + 0.012f + t * 0.07f, ez - 0.02f, 0.25f, 0.006f, 0.2f, true); foreach (int e in new[] { -1, 1 }) p.Box(leg, dx + e * 0.124f, h + 0.03f + t * 0.07f, ez - 0.02f, 0.005f, 0.045f, 0.2f); p.Box(Pt("#F2EFE6", 0.15f), dx, h + 0.024f + t * 0.07f, ez - 0.02f, 0.21f, 0.018f, 0.18f); }
                for (int i = 0; i < 2; i++) { var q = new Pen(p.K, 0, 0) { At = p.P(-w * 0.32f + i * 0.05f, h + 0.002f + i * 0.003f, -d * 0.2f), Turn = p.Turn * Quaternion.Euler(0, 9 + i * 13 * (seed % 2 == 0 ? 1 : -1), 0) }; q.Box(Pt(i == 0 ? "#F6F3EA" : "#FFFFFF", 0.1f), 0, 0.002f, 0, 0.19f, 0.003f, 0.27f); for (int l = 0; l < 6; l++) q.Box(Pt("#8C9097", 0.1f), -0.01f, 0.0042f, 0.09f - l * 0.03f, 0.13f - (l % 3) * 0.02f, 0.001f, 0.005f); }
                p.Box(Pt("#F2C94C", 0.1f), dx - 0.24f, h + 0.008f, -d * 0.22f, 0.07f, 0.014f, 0.07f);
            }

            static void FarmTable(Pen p, float w, float h, float d, int seed)
            {
                var m = Paintish(Look.Wood); int n = Mathf.Max(3, Mathf.RoundToInt(d / 0.16f));
                for (int i = 0; i < n; i++) p.Box(m, 0, h - 0.02f, -d / 2 + d * (i + 0.5f) / n, w - 0.12f, 0.04f, d / n - 0.004f, true);
                foreach (int e in new[] { -1, 1 })
                {
                    p.Box(m, e * (w / 2 - 0.03f), h - 0.02f, 0, 0.06f, 0.042f, d, true);
                    p.Box(m, 0, h - 0.085f, e * (d / 2 - 0.1f), w - 0.2f, 0.09f, 0.025f, true); p.Box(m, e * (w / 2 - 0.1f), h - 0.085f, 0, 0.025f, 0.09f, d - 0.2f, true);
                    foreach (int f in new[] { -1, 1 }) { p.Box(m, e * (w / 2 - 0.1f), h - 0.12f, f * (d / 2 - 0.1f), 0.075f, 0.16f, 0.075f, true); p.Cyl(m, e * (w / 2 - 0.1f), 0, f * (d / 2 - 0.1f), 0.022f, h - 0.2f, 12, 0.036f); }
                }
            }

            static void PedestalTable(Pen p, float w, float h, float d, int seed)
            {
                var iron = Pt(Look.Leg, 0.5f); float r = Mathf.Min(w, d) / 2;
                p.Cyl(iron, 0, 0, 0, r * 0.52f, 0.02f, 22); p.Cyl(iron, 0, 0.02f, 0, r * 0.5f, 0.03f, 22, 0.05f); p.Cyl(iron, 0, 0.04f, 0, 0.032f, h - 0.08f, 12);
                for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.78f; p.Tube(iron, V(0, h - 0.09f, 0), V(Mathf.Cos(a) * r * 0.6f, h - 0.045f, Mathf.Sin(a) * r * 0.6f), 0.012f); }
                p.Cyl(Paintish(Look.Wood), 0, h - 0.036f, 0, r - 0.008f, 0.03f, 32, r); p.Cyl(Pt(Look.Leg, 0.5f), 0, h - 0.044f, 0, r - 0.03f, 0.01f, 32);
                Cruets(new Pen(p.K, 0, 0) { At = p.P(0.0f, h - 0.006f, 0.1f), Turn = p.Turn * Quaternion.Euler(0, seed * 50, 0) }, seed);
            }

            /// Salt, pepper, a menu and a little vase.
            static void Cruets(Pen p, int seed)
            {
                foreach (int e in new[] { -1, 1 }) { p.Cyl(Pt("#DCE5E6", 0.8f), e * 0.028f, 0, 0.02f, 0.017f, 0.055f, 9, 0.013f); p.Cyl(Nickel, e * 0.028f, 0.055f, 0.02f, 0.014f, 0.016f, 9); }
                p.Cyl(Pt("#C9D8D6", 0.8f), 0.1f, 0, 0, 0.024f, 0.1f, 10, 0.016f);
                for (int i = 0; i < 3; i++) { p.Tube(Pt("#4C7A3C", 0.2f), V(0.1f, 0.08f, 0), V(0.1f + (i - 1) * 0.035f, 0.17f + i * 0.012f, 0.01f * i), 0.003f, 4); p.Ball(Pt(Petals[(seed + i) % 6], 0.2f), 0.1f + (i - 1) * 0.035f, 0.165f + i * 0.012f, 0.01f * i, 0.019f, 7); }
                p.Box(Pt(Look.Accent, 0.3f), -0.11f, 0.07f, 0, 0.09f, 0.14f, 0.008f);
            }

            static void DressedTable(Pen p, float w, float h, float d, int seed)
            {
                var cloth = Cloth("#EFE9DC"); var over = Cloth(Look.Accent);
                p.Cyl(Pt(Look.Leg, 0.5f), 0, 0, 0, 0.26f, 0.03f, 18); p.Cyl(Pt(Look.Leg, 0.5f), 0, 0.03f, 0, 0.04f, h - 0.06f, 10);
                p.Box(cloth, 0, h - 0.012f, 0, w, 0.024f, d);
                // The cloth hangs in folds all round.
                void Skirt(Vector3 a, Vector3 b, Vector3 o)
                {
                    int n = Mathf.RoundToInt((b - a).magnitude / 0.075f); const float drop = 0.3f;
                    Vector3 Pt2(int i, bool low) { var q = Vector3.Lerp(a, b, i / (float)n); if (low) q += o * (i % 2 == 0 ? 0.035f : 0.008f) + Vector3.down * drop; return p.P(q.x, q.y, q.z); }
                    for (int i = 0; i < n; i++) { Face4(p.K, cloth, Pt2(i, true), Pt2(i, false), Pt2(i + 1, false), Pt2(i + 1, true), p.Turn * o); Face4(p.K, cloth, Pt2(i, true), Pt2(i, false), Pt2(i + 1, false), Pt2(i + 1, true), p.Turn * -o); }
                }
                float y = h - 0.02f, x = w / 2, z = d / 2;
                Skirt(V(-x, y, -z), V(x, y, -z), Vector3.back); Skirt(V(x, y, z), V(-x, y, z), Vector3.forward); Skirt(V(-x, y, z), V(-x, y, -z), Vector3.left); Skirt(V(x, y, -z), V(x, y, z), Vector3.right);
                p.Box(over, 0, h + 0.002f, 0, 0.36f, 0.004f, d + 0.004f);
                // Two places laid: plate, napkin, knife, fork and a glass.
                foreach (int e in new[] { -1, 1 })
                {
                    float px = e * (w / 2 - 0.2f);
                    p.Cyl(White, px, h, 0, 0.09f, 0.012f, 22, 0.13f); p.Cyl(Pt("#DADDD8", 0.6f), px, h + 0.011f, 0, 0.085f, 0.003f, 22);
                    p.Box(over, px, h + 0.02f, 0, 0.07f, 0.012f, 0.13f);
                    foreach (int f in new[] { -1, 1 }) p.Box(Nickel, px, h + 0.004f, f * 0.17f, 0.17f, 0.005f, 0.012f);
                    float gx = e * (w / 2 - 0.4f), gz = e * 0.2f;
                    p.Cyl(Pt("#DCE8EA", 0.85f), gx, h, gz, 0.032f, 0.006f, 12); p.Cyl(Pt("#DCE8EA", 0.85f), gx, h, gz, 0.005f, 0.09f, 6); p.Cyl(seed % 2 == 0 ? Pt("#7A1F2B", 0.8f) : Pt("#DCE8EA", 0.85f), gx, h + 0.085f, gz, 0.018f, 0.075f, 12, 0.034f);
                }
            }

            static void GlassTable(Pen p, float w, float h, float d, int seed)
            {
                var m = Paintish(Look.Wood);
                foreach (int e in new[] { -1, 1 })
                {
                    p.Tube(m, V(e * w * 0.38f, 0, -d * 0.4f), V(e * w * 0.3f, h - 0.03f, d * 0.3f), 0.026f, 10); p.Tube(m, V(e * w * 0.38f, 0, d * 0.4f), V(e * w * 0.3f, h - 0.03f, -d * 0.3f), 0.026f, 10);
                }
                p.Tube(m, V(-w * 0.33f, h * 0.5f, 0), V(w * 0.33f, h * 0.5f, 0), 0.02f, 10);
                p.Box(Pane, 0, h - 0.01f, 0, w, 0.018f, d, true); p.Box(Pt("#9DC4BE", 0.7f), 0, h - 0.01f, -d / 2, w, 0.014f, 0.004f, true); p.Box(Pt("#9DC4BE", 0.7f), 0, h - 0.01f, d / 2, w, 0.014f, 0.004f, true);
                p.Cyl(Pt("#D8CDB8", 0.4f), 0, h, 0, 0.09f, 0.05f, 18, 0.16f); for (int i = 0; i < 6; i++) p.Ball(Pt(i % 3 == 0 ? "#C8322E" : i % 3 == 1 ? "#6E9A3A" : "#E3A53A", 0.5f), Mathf.Cos(i * 1.05f) * 0.08f, h + 0.045f, Mathf.Sin(i * 1.05f) * 0.08f, 0.042f, 9);
            }

            static void Magazines(Pen p, float x, float y, float z, int seed)
            {
                for (int i = 0; i < 4; i++) { var q = new Pen(p.K, 0, 0) { At = p.P(x, y + i * 0.012f, z), Turn = p.Turn * Quaternion.Euler(0, i * 9 + seed * 20, 0) }; q.Box(InkFor(i * 3 + seed), 0, 0.006f, 0, 0.21f, 0.011f, 0.28f); q.Box(Pt("#F4F1E8", 0.3f), 0, 0.0122f, 0.08f, 0.16f, 0.001f, 0.05f); q.Box(InkFor(i + 5), 0, 0.0122f, -0.04f, 0.14f, 0.001f, 0.12f); }
            }

            static void CoffeeTable(Pen p, float w, float h, float d, int seed)
            {
                var m = Paintish(Look.Wood);
                Soft(p, m, 0, h - 0.025f, 0, w, 0.05f, d, 0.012f); p.Box(m, 0, 0.12f, 0, w - 0.14f, 0.022f, d - 0.12f, true);
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Tube(m, V(e * (w / 2 - 0.06f), 0, f * (d / 2 - 0.05f)), V(e * (w / 2 - 0.1f), h - 0.04f, f * (d / 2 - 0.09f)), 0.02f, 8);
                Magazines(p, -w * 0.2f, h, 0, seed); for (int i = 0; i < 3; i++) p.Box(InkFor(i + seed), w * 0.2f, 0.15f + i * 0.035f, 0, 0.24f, 0.034f, 0.17f);
                p.Cyl(Pt("#D9D2C2", 0.4f), w * 0.26f, h, 0, 0.05f, 0.08f, 12, 0.065f); Fern(new Pen(p.K, 0, 0) { At = p.P(w * 0.26f, h + 0.07f, 0), Turn = p.Turn }, 0.38f);
            }

            static void GlassCoffeeTable(Pen p, float w, float h, float d, int seed)
            {
                var m = Pt("#2A2C30", 0.6f);
                foreach (int e in new[] { -1, 1 }) { foreach (int f in new[] { -1, 1 }) p.Box(m, e * (w / 2 - 0.02f), h / 2 - 0.01f, f * (d / 2 - 0.02f), 0.025f, h - 0.02f, 0.025f); foreach (var y in new[] { 0.1f, h - 0.03f }) { p.Box(m, 0, y, e * (d / 2 - 0.02f), w - 0.05f, 0.022f, 0.022f, true); p.Box(m, e * (w / 2 - 0.02f), y, 0, 0.022f, 0.022f, d - 0.05f, true); } }
                p.Box(Paintish(Look.Wood), 0, 0.12f, 0, w - 0.05f, 0.018f, d - 0.05f, true); p.Box(Pane, 0, h - 0.008f, 0, w - 0.01f, 0.014f, d - 0.01f, true);
                Magazines(p, -w * 0.22f, h, 0, seed); for (int i = 0; i < 3; i++) p.Box(Pt(Spines[(i + seed) % 8], 0.3f), w * 0.15f, 0.147f + i * 0.036f, 0, 0.28f, 0.035f, 0.2f);
                p.Cyl(Pt("#EDE6D8", 0.3f), w * 0.25f, h, 0, 0.035f, 0.07f, 14); p.Ball(Glow("#FFCF87"), w * 0.25f, h + 0.07f, 0, 0.01f, 6);
            }

            static void SideTable(Pen p, float w, float h, float d, int seed)
            {
                var m = Paintish(Look.Wood);
                p.Box(m, 0, h - 0.015f, 0, w, 0.03f, d, true); p.Box(m, 0, h - 0.13f, 0.01f, w - 0.05f, 0.2f, d - 0.05f, true);
                Panel(p, m, 0, h - 0.13f, -d / 2 + 0.035f, w - 0.07f, 0.17f, 0.03f); p.Ball(Brass, 0, h - 0.145f, -d / 2 - 0.004f, 0.014f, 8);
                p.Box(m, 0, 0.13f, 0, w - 0.08f, 0.02f, d - 0.08f, true);
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Box(m, e * (w / 2 - 0.045f), h / 2 - 0.02f, f * (d / 2 - 0.045f), 0.035f, h - 0.04f, 0.035f);
                for (int i = 0; i < 3; i++) p.Box(Pt(Spines[(i + seed) % 8], 0.3f), -0.02f, 0.155f + i * 0.03f, 0, 0.2f, 0.028f, 0.15f);
            }

            static void Dresser(Pen p, float w, float h, float d, int seed)
            {
                var m = Paintish(Look.Wood);
                p.Box(m, 0, (h - 0.08f) / 2 + 0.07f, 0.01f, w - 0.02f, h - 0.1f, d - 0.03f); Soft(p, m, 0, h - 0.018f, 0, w + 0.03f, 0.036f, d + 0.02f, 0.01f);
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Cyl(m, e * (w / 2 - 0.06f), 0, f * (d / 2 - 0.06f), 0.016f, 0.09f, 8, 0.028f);
                int rows = Mathf.Max(3, Mathf.RoundToInt(h / 0.28f)); float gap = (h - 0.16f) / rows;
                for (int r = 0; r < rows; r++) foreach (int e in r == rows - 1 || w > 1.3f ? new[] { -1, 1 } : new[] { 0 })
                    { float dw = e == 0 ? w - 0.07f : w / 2 - 0.045f, x = e * w / 4; Panel(p, m, x, 0.1f + gap * (r + 0.5f), -d / 2 + 0.028f, dw, gap - 0.018f, 0.03f); foreach (int s in e == 0 ? new[] { -1, 1 } : new[] { 0 }) p.Ball(Brass, x + s * dw * 0.28f, 0.09f + gap * (r + 0.5f), -d / 2 - 0.012f, 0.015f, 8); }
            }

            // ---------- Seats ----------

            static void WoodChair(Pen p, float w, float h, float d, int seed) { p.Turn = p.Turn * Quaternion.Euler(0, 180, 0); Chair(p, Look.Wood, Pt(Look.Leg, 0.5f)); }

            static void DiningChair(Pen p, float w, float h, float d, int seed)
            {
                var m = Paintish(Look.Wood); var c = Cloth(Look.Seat); float x = w / 2 - 0.05f, z = d / 2 - 0.05f;
                foreach (int e in new[] { -1, 1 })
                {
                    p.Tube(m, V(e * x, 0, -z), V(e * x, 0.42f, -z + 0.02f), 0.02f, 8); p.Tube(m, V(e * x, 0, z + 0.03f), V(e * x, 0.44f, z - 0.01f), 0.02f, 8); p.Tube(m, V(e * x, 0.43f, z - 0.01f), V(e * (x - 0.01f), h - 0.02f, z + 0.05f), 0.019f, 8);
                    p.Box(m, e * x, 0.4f, 0, 0.022f, 0.06f, d - 0.12f, true); p.Tube(m, V(e * x, 0.18f, -z), V(e * x, 0.18f, z), 0.01f, 6);
                }
                p.Box(m, 0, 0.4f, -z + 0.015f, w - 0.1f, 0.06f, 0.022f, true); p.Box(m, 0, 0.4f, z, w - 0.1f, 0.06f, 0.022f, true);
                Soft(p, c, 0, 0.455f, -0.005f, w - 0.06f, 0.075f, d - 0.07f, 0.03f);
                Soft(p, c, 0, h * 0.76f, z + 0.022f, w - 0.13f, h * 0.32f, 0.055f, 0.025f, 6); p.Box(m, 0, h - 0.035f, z + 0.05f, w - 0.1f, 0.05f, 0.026f, true);
            }

            static void ShellChair(Pen p, float w, float h, float d, int seed)
            {
                var c = Cloth(Look.Seat); float x = w / 2 - 0.08f;
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Tube(Nickel, V(e * x, 0, f * (d / 2 - 0.06f)), V(e * x * 0.75f, 0.42f, f * 0.12f), 0.011f, 8);
                foreach (int e in new[] { -1, 1 }) p.Tube(Nickel, V(e * x * 0.75f, 0.41f, -0.13f), V(e * x * 0.75f, 0.41f, 0.13f), 0.011f, 6);
                Soft(p, c, 0, 0.45f, -0.01f, w - 0.05f, 0.08f, d - 0.08f, 0.035f); Soft(p, c, 0, 0.45f + (h - 0.45f) * 0.52f, d / 2 - 0.05f, w - 0.07f, h - 0.5f, 0.065f, 0.03f, 9);
                foreach (int e in new[] { -1, 1 }) Soft(p, c, e * (w / 2 - 0.045f), 0.56f, 0.07f, 0.05f, 0.2f, d * 0.55f, 0.022f, 4);
            }

            static void StylingChair(Pen p, float w, float h, float d, int seed) { p.Turn = p.Turn * Quaternion.Euler(0, 180, 0); SalonChair(p); }

            static void OfficeChair(Pen p, float w, float h, float d, int seed)
            {
                var m = Pt("#222428", 0.4f); var c = Cloth(Look.Seat);
                for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 0.4f + 0.3f; float cx = Mathf.Cos(a) * 0.27f, cz = Mathf.Sin(a) * 0.27f; Taper(p, m, V(0, 0.12f, 0), V(cx, 0.075f, cz), 0.022f, 7, 0.013f); p.Ball(m, cx, 0.028f, cz, 0.027f, 8); p.Cyl(m, cx, 0.0f, cz, 0.024f, 0.045f, 8); }
                p.Cyl(m, 0, 0.09f, 0, 0.034f, 0.16f, 12); p.Cyl(Nickel, 0, 0.24f, 0, 0.018f, 0.16f, 10); p.Box(m, 0, 0.405f, 0, 0.22f, 0.03f, 0.26f, true);
                Soft(p, c, 0, 0.455f, -0.01f, 0.48f, 0.075f, 0.46f, 0.035f);
                p.Tube(m, V(0, 0.42f, 0.16f), V(0, 0.62f, 0.26f), 0.022f, 7);
                Soft(p, m, 0, 0.77f, 0.255f, 0.43f, h - 0.52f, 0.03f, 0.014f, 7); Soft(p, c, 0, 0.77f, 0.232f, 0.41f, h - 0.55f, 0.05f, 0.022f, 7);
                foreach (int e in new[] { -1, 1 }) { p.Tube(m, V(e * 0.2f, 0.41f, 0.04f), V(e * 0.265f, 0.44f, 0.04f), 0.013f); p.Tube(m, V(e * 0.265f, 0.43f, 0.04f), V(e * 0.265f, 0.645f, 0.04f), 0.013f); Soft(p, m, e * 0.265f, 0.655f, 0.0f, 0.06f, 0.028f, 0.24f, 0.012f); }
            }

            static void BarStool(Pen p, float w, float h, float d, int seed)
            {
                var m = Pt(Look.Leg, 0.55f); float sy = h - 0.06f;
                for (int i = 0; i < 4; i++) { float a = (i + 0.5f) * Mathf.PI / 2; p.Tube(m, V(Mathf.Cos(a) * 0.23f, 0, Mathf.Sin(a) * 0.23f), V(Mathf.Cos(a) * 0.13f, sy, Mathf.Sin(a) * 0.13f), 0.013f, 8); }
                p.K.Ring(Brass, p.P(0, 0.27f, 0), 0.205f, 0.022f, 20); p.K.Ring(Brass, p.P(0, 0.27f, 0), 0.198f, 0.022f, 20, 0, 360, true);
                p.Cyl(Paintish(Look.Wood), 0, sy - 0.01f, 0, 0.185f, 0.025f, 22); p.Cyl(Sf("leather", Look.Seat), 0, sy + 0.012f, 0, 0.19f, 0.03f, 22); p.K.Dome(Sf("leather", Look.Seat), p.P(0, sy + 0.042f, 0), 0.19f, 0.022f, 22, 3);
            }

            static void PadBench(Pen p, float w, float h, float d, int seed)
            {
                var m = Paintish(Look.Wood);
                foreach (int e in new[] { -1, 1 }) { p.Box(Pt(Look.Leg, 0.5f), e * (w / 2 - 0.12f), (h - 0.08f) / 2, 0, 0.045f, h - 0.08f, d - 0.08f); p.Box(Pt(Look.Leg, 0.5f), e * (w / 2 - 0.12f), 0.015f, 0, 0.06f, 0.03f, d); }
                p.Tube(Pt(Look.Leg, 0.5f), V(-w / 2 + 0.12f, 0.12f, 0), V(w / 2 - 0.12f, 0.12f, 0), 0.014f, 8);
                for (int i = 0; i < 4; i++) p.Box(m, 0, h - 0.025f, -d / 2 + d * (i + 0.5f) / 4, w, 0.045f, d / 4 - 0.012f, true);
            }

            static void Sofa(Pen p, float w, float h, float d, int seed)
            {
                var c = Cloth(Look.Seat); var m = Paintish(Look.Wood); float arm = 0.17f; int n = Mathf.Max(1, Mathf.RoundToInt((w - 2 * arm) / 0.75f)); float cw = (w - 2 * arm) / n;
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) Taper(p, m, V(e * (w / 2 - 0.09f), 0, f * (d / 2 - 0.08f)), V(e * (w / 2 - 0.11f), 0.13f, f * (d / 2 - 0.1f)), 0.014f, 8, 0.024f);
                Soft(p, c, 0, 0.21f, 0.01f, w - 0.04f, 0.18f, d - 0.04f, 0.03f);
                Soft(p, c, 0, 0.3f + (h - 0.36f) / 2, d / 2 - 0.09f, w - 0.04f, h - 0.3f, 0.16f, 0.06f, 4);
                foreach (int e in new[] { -1, 1 }) { Soft(p, c, e * (w / 2 - arm / 2), 0.36f, -0.01f, arm, 0.46f, d - 0.06f, 0.06f); }
                for (int i = 0; i < n; i++)
                {
                    float x = -w / 2 + arm + cw * (i + 0.5f);
                    Soft(p, c, x, 0.375f, -0.05f, cw - 0.012f, 0.16f, d - 0.26f, 0.05f); Soft(p, c, x, 0.44f + (h - 0.44f) / 2, d / 2 - 0.23f, cw - 0.02f, h - 0.4f, 0.17f, 0.07f, 10);
                }
                foreach (int e in n > 1 ? new[] { -1, 1 } : new[] { 1 })
                {
                    var q = new Pen(p.K, 0, 0) { At = p.P(e * (w / 2 - arm - 0.17f), 0.62f, d / 2 - 0.36f), Turn = p.Turn * Quaternion.Euler(14, e * 18, e * 9) };
                    if (n > 1) Soft(q, Cloth(e < 0 ? Look.Accent : "#E3D8C3"), 0, 0, 0, 0.38f, 0.36f, 0.12f, 0.055f);
                }
            }

            static void ReadingChair(Pen p, float w, float h, float d, int seed)
            {
                var c = Cloth(Look.Seat); var m = Paintish(Look.Wood);
                foreach (int e in new[] { -1, 1 })
                {
                    p.Tube(m, V(e * (w / 2 - 0.08f), 0, -d / 2 + 0.08f), V(e * (w / 2 - 0.08f), 0.55f, -d / 2 + 0.13f), 0.02f, 8); p.Tube(m, V(e * (w / 2 - 0.08f), 0, d / 2 - 0.02f), V(e * (w / 2 - 0.08f), 0.6f, d / 2 - 0.2f), 0.02f, 8);
                    p.Tube(m, V(e * (w / 2 - 0.08f), 0.25f, -d / 2 + 0.1f), V(e * (w / 2 - 0.08f), 0.22f, d / 2 - 0.1f), 0.018f, 8); Soft(p, m, e * (w / 2 - 0.08f), 0.58f, -0.03f, 0.075f, 0.035f, d - 0.24f, 0.014f);
                }
                Soft(p, c, 0, 0.33f, -0.03f, w - 0.22f, 0.16f, d - 0.26f, 0.055f, -4); Soft(p, c, 0, 0.36f + (h - 0.36f) / 2, d / 2 - 0.2f, w - 0.22f, h - 0.36f, 0.15f, 0.06f, 16);
                Soft(p, Cloth("#E3D8C3"), 0, 0.52f, d / 2 - 0.34f, 0.36f, 0.26f, 0.1f, 0.045f, 20);
            }

            // ---------- Screens and sound ----------

            /// A lit picture on a panel facing -z: 0 a spreadsheet, 1 charts, 2 messages, 3 a landscape.
            static void Picture(Pen p, float x, float y, float z, float w, float h, int kind)
            {
                void Q(string hex, float cx, float cy, float sw, float sh, int layer = 1) => p.Box(Glow(hex), x + cx * w, y + cy * h, z - 0.001f * layer, sw * w, sh * h, 0.001f);
                switch (kind % 4)
                {
                    case 0:
                        Q("#EEF2F6", 0, 0, 1, 1); Q("#2B6CB0", 0, 0.45f, 1, 0.1f, 2);
                        for (int r = 0; r < 7; r++) { Q(r % 2 == 0 ? "#DCE5EE" : "#F8FAFC", 0.08f, 0.33f - r * 0.11f, 0.8f, 0.1f, 2); for (int c = 0; c < 4; c++) Q(c == 3 ? "#3C9A66" : "#7C8A99", -0.25f + c * 0.2f, 0.33f - r * 0.11f, 0.08f + ((r * 3 + c) % 3) * 0.03f, 0.03f, 3); }
                        Q("#24384F", -0.44f, -0.05f, 0.12f, 0.9f, 3); break;
                    case 1:
                        Q("#141C2B", 0, 0, 1, 1); Q("#1F2A3E", -0.25f, 0.2f, 0.44f, 0.46f, 2); Q("#1F2A3E", 0.25f, 0.2f, 0.44f, 0.46f, 2); Q("#1F2A3E", 0, -0.28f, 0.94f, 0.34f, 2);
                        for (int i = 0; i < 6; i++) { float bh = 0.1f + ((i * 7) % 5) * 0.06f; Q(i % 2 == 0 ? "#4FC3A1" : "#58A6FF", -0.41f + i * 0.065f, 0.0f + bh / 2, 0.04f, bh, 3); }
                        for (int i = 0; i < 9; i++) Q("#F2B84B", 0.09f + i * 0.04f, 0.1f + Mathf.Sin(i * 0.9f) * 0.07f + i * 0.015f, 0.035f, 0.025f, 3);
                        for (int r = 0; r < 4; r++) Q(r == 0 ? "#E4ECF7" : "#6E7F99", -0.12f - (r % 2) * 0.05f, -0.17f - r * 0.07f, 0.6f - (r % 3) * 0.1f, 0.025f, 3); break;
                    case 2:
                        Q("#F6F4EF", 0, 0, 1, 1); Q("#3A2F52", -0.39f, 0, 0.22f, 1, 2); for (int r = 0; r < 6; r++) Q("#8E82AD", -0.4f, 0.36f - r * 0.12f, 0.13f, 0.03f, 3);
                        for (int r = 0; r < 5; r++) { Q(Goods[(r * 3) % 8], -0.21f, 0.36f - r * 0.18f, 0.05f, 0.08f, 3); Q("#4A4754", 0.02f, 0.39f - r * 0.18f, 0.3f, 0.028f, 3); Q("#A7A3AF", 0.12f, 0.33f - r * 0.18f, 0.5f - (r % 3) * 0.1f, 0.024f, 3); } break;
                    default:
                        Q("#8CC6EE", 0, 0.2f, 1, 0.6f); Q("#F6E3B8", 0, -0.03f, 1, 0.14f, 2); Q("#3E7FA3", 0, -0.2f, 1, 0.26f, 2); Q("#E8D3A0", 0, -0.41f, 1, 0.18f, 2);
                        for (int i = 0; i < 12; i++) Q(i % 2 == 0 ? "#5B7F92" : "#6C8FA0", -0.46f + i * 0.084f, 0.03f + Mathf.Abs(Mathf.Sin(i * 1.3f)) * 0.06f, 0.086f, 0.1f + Mathf.Abs(Mathf.Sin(i * 1.3f)) * 0.12f, 3);
                        Q("#FFF6D8", 0.28f, 0.3f, 0.09f, 0.09f * w / h, 3); for (int i = 0; i < 4; i++) Q("#D8EEF5", -0.3f + i * 0.2f, -0.14f - (i % 3) * 0.05f, 0.14f, 0.008f, 3); break;
                }
            }

            static void Keys(Pen p, float w, float h, float d, int seed)
            {
                Soft(p, Pt("#2A2C31", 0.4f), 0, 0.009f, 0, 0.42f, 0.018f, 0.14f, 0.006f);
                for (int r = 0; r < 4; r++) for (int i = 0; i < 13; i++) p.Box(Pt(i == 12 || r == 0 && i == 0 ? "#6C7078" : "#3C3F46", 0.35f), -0.186f + i * 0.031f, 0.02f, 0.045f - r * 0.031f, 0.026f, 0.006f, 0.026f);
                Soft(p, Pt("#2A2C31", 0.5f), 0.28f, 0.014f, 0, 0.06f, 0.028f, 0.1f, 0.013f);
            }

            static void Screen(Pen p, float w, float h, float d, int seed)
            {
                float sh = h * 0.78f, sy = h - sh / 2;
                Soft(p, Dark, 0, 0.007f, 0.02f, w * 0.42f, 0.014f, 0.17f, 0.005f); p.Box(Dark, 0, h * 0.25f, 0.05f, 0.045f, h * 0.45f, 0.022f);
                Soft(p, Dark, 0, sy, 0.02f, w, sh, 0.03f, 0.01f); Picture(p, 0, sy + 0.004f, 0.0045f, w - 0.026f, sh - 0.034f, seed);
                p.Box(Glow("#7FE0B0"), w * 0.42f, sy - sh / 2 + 0.008f, 0.004f, 0.008f, 0.003f, 0.001f);
                var k = p; k = new Pen(p.K, 0, 0) { At = p.P(-0.03f, 0, -0.2f), Turn = p.Turn }; Keys(k, 0.4f, 0, 0, seed);
            }

            static void Laptop(Pen p, float w, float h, float d, int seed)
            {
                var m = Pt("#B4B8BD", 0.65f); w = Mathf.Max(w, 0.34f);
                Soft(p, m, 0, 0.009f, 0, w, 0.018f, 0.24f, 0.006f); p.Box(Dark, 0, 0.0185f, 0.035f, w - 0.05f, 0.002f, 0.11f); p.Box(Pt("#A2A6AB", 0.6f), 0, 0.0185f, -0.07f, 0.1f, 0.002f, 0.06f);
                for (int r = 0; r < 4; r++) for (int i = 0; i < 11; i++) p.Box(Pt("#45484F", 0.35f), -w / 2 + 0.045f + i * (w - 0.09f) / 10, 0.0205f, 0.075f - r * 0.026f, 0.021f, 0.003f, 0.02f);
                var q = new Pen(p.K, 0, 0) { At = p.P(0, 0.016f, 0.118f), Turn = p.Turn * Quaternion.Euler(14, 0, 0) };
                Soft(q, m, 0, 0.115f, 0.004f, w, 0.23f, 0.01f, 0.004f); Picture(q, 0, 0.117f, -0.0015f, w - 0.02f, 0.2f, seed + 1);
            }

            static void Television(Pen p, float w, float h, float d, int seed)
            {
                float sh = Mathf.Min(h - 0.08f, w * 0.6f), sy = h - sh / 2;
                foreach (int e in new[] { -1, 1 }) { p.Tube(Dark, V(e * w * 0.3f, h - sh + 0.02f, 0.01f), V(e * w * 0.33f, 0.006f, -0.1f), 0.008f); p.Tube(Dark, V(e * w * 0.3f, h - sh + 0.02f, 0.01f), V(e * w * 0.33f, 0.006f, 0.1f), 0.008f); }
                Soft(p, Dark, 0, sy, 0, w, sh, 0.045f, 0.012f); Picture(p, 0, sy + 0.004f, -0.0235f, w - 0.024f, sh - 0.03f, 3); Soft(p, Dark, 0, sy, 0.035f, w * 0.55f, sh * 0.5f, 0.05f, 0.02f);
            }

            static void MediaUnit(Pen p, float w, float h, float d, int seed)
            {
                var m = Paintish(Look.Wood); int n = Mathf.Max(2, Mathf.RoundToInt(w / 0.6f)); float cw = (w - 0.04f) / n;
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) Taper(p, m, V(e * (w / 2 - 0.08f), 0, f * (d / 2 - 0.06f)), V(e * (w / 2 - 0.12f), 0.12f, f * (d / 2 - 0.09f)), 0.013f, 8, 0.02f);
                p.Box(m, 0, 0.125f, 0, w, 0.025f, d, true); p.Box(m, 0, h - 0.0125f, 0, w, 0.025f, d, true); p.Box(m, 0, (h + 0.12f) / 2, d / 2 - 0.008f, w, h - 0.12f, 0.016f);
                for (int i = 0; i <= n; i++) p.Box(m, -w / 2 + 0.012f + i * (w - 0.024f) / n, (h + 0.12f) / 2, 0, 0.024f, h - 0.13f, d - 0.004f);
                for (int i = 0; i < n; i++)
                {
                    float x = -w / 2 + 0.02f + cw * (i + 0.5f);
                    if (i % 2 == 0) { for (int s = 0; s < 14; s++) p.Box(m, x - cw / 2 + 0.03f + s * (cw - 0.06f) / 13, (h + 0.12f) / 2, -d / 2 + 0.014f, 0.012f, h - 0.17f, 0.016f); p.Box(Dark, x, (h + 0.12f) / 2, -d / 2 + 0.03f, cw - 0.04f, h - 0.17f, 0.01f); }
                    else { Soft(p, Dark, x, 0.17f, -0.03f, cw * 0.66f, 0.05f, 0.24f, 0.01f); p.Box(Glow("#6FD0FF"), x + cw * 0.24f, 0.17f, -0.151f, 0.03f, 0.008f, 0.002f); for (int b = 0; b < 7; b++) p.Box(Pt(Spines[(b + seed) % 8], 0.3f), x - cw * 0.3f + b * 0.03f, 0.29f, 0, 0.026f, 0.15f - (b % 3) * 0.015f, 0.14f); }
                }
            }

            static void Radio(Pen p, float w, float h, float d, int seed)
            {
                Soft(p, Pt("#24272C", 0.4f), 0, h / 2, 0, w, h, d, 0.02f); p.Box(Glow("#FFB25A"), 0, h * 0.72f, -d / 2 - 0.001f, w * 0.34f, h * 0.22f, 0.002f); p.Box(Pt("#3B2410"), 0, h * 0.72f, -d / 2 - 0.002f, w * 0.24f, h * 0.05f, 0.002f);
                for (int i = 0; i < 6; i++) p.Box(Pt("#4A4E55", 0.4f), -w * 0.4f + (i % 2) * 0.035f, h * 0.75f - i / 2 * 0.045f, -d / 2 - 0.003f, 0.025f, 0.025f, 0.006f);
                var c = p.P(w * 0.33f, h * 0.55f, -d / 2); p.K.Tube(Nickel, c, c + p.Turn * Vector3.back * 0.02f, h * 0.13f, 16);
                for (int i = 0; i < 5; i++) p.Box(Dark, 0, h * 0.42f - i * h * 0.07f, -d / 2 - 0.001f, w * 0.4f, h * 0.025f, 0.004f);
                p.Tube(Dark, V(-w * 0.42f, h * 0.2f, -d / 2), V(-w * 0.42f, 0.02f, -d / 2 - 0.1f), 0.006f); p.Tube(Dark, V(-w * 0.42f, 0.02f, -d / 2 - 0.1f), V(-w * 0.3f, 0.02f, -d / 2 - 0.13f), 0.02f, 10);
            }

            static void Speaker(Pen p, float w, float h, float d, int seed)
            {
                Soft(p, Sf("timber", "#33231A"), 0, h / 2, 0, w, h, d, 0.012f); p.Box(Pt("#17181B", 0.2f), 0, h / 2, -d / 2 - 0.002f, w - 0.03f, h - 0.03f, 0.008f);
                void Cone(float y, float r) { var c = p.P(0, y, -d / 2 - 0.006f); var o = p.Turn * Vector3.back; p.K.Tube(Nickel, c, c + o * 0.01f, r, 24); p.K.Tube(Pt("#2B2D31", 0.3f), c, c + o * 0.014f, r * 0.9f, 24, true, r * 0.8f); p.K.Tube(Pt("#101113", 0.2f), c, c + o * 0.016f, r * 0.62f, 20, true, r * 0.5f); p.K.Tube(Pt("#53575E", 0.6f), c, c + o * 0.026f, r * 0.24f, 14, true, r * 0.1f); }
                float R = Mathf.Min(w * 0.38f, h * 0.2f); Cone(h * 0.3f, R); if (h > 0.9f) Cone(h * 0.58f, R * 0.85f); Cone(h * 0.84f, R * 0.42f);
            }

            // ---------- Kitchen ----------

            static void Carcass(Pen p, float w, float h, float d)
            {
                p.Box(Dark, 0, 0.05f, 0.03f, w - 0.01f, 0.1f, d - 0.1f); p.Box(Front, 0, h / 2 + 0.03f, 0.015f, w, h - 0.14f, d - 0.05f);
                p.Box(Topping, 0, h - 0.02f, 0, w, 0.04f, d + 0.01f, true);
            }

            static void BaseCabinet(Pen p, float w, float h, float d, int seed)
            {
                Carcass(p, w, h, d); int n = Mathf.Max(1, Mathf.RoundToInt(w / 0.5f)); float cw = w / n, dh = h - 0.34f;
                for (int i = 0; i < n; i++) { float x = -w / 2 + cw * (i + 0.5f); Panel(p, Front, x, 0.11f + dh / 2, -d / 2 + 0.04f, cw - 0.012f, dh - 0.01f); Handle(p, x + (i % 2 == 0 ? 1 : -1) * (cw / 2 - 0.05f), 0.11f + dh - 0.13f, -d / 2 + 0.018f, 0.14f, true); Panel(p, Front, x, h - 0.135f, -d / 2 + 0.04f, cw - 0.012f, 0.15f, 0.035f); Handle(p, x, h - 0.135f, -d / 2 + 0.018f, 0.14f); }
            }

            static void DrawerCabinet(Pen p, float w, float h, float d, int seed)
            {
                Carcass(p, w, h, d); float y = 0.11f; float[] t = { 0.4f, 0.36f, 0.24f }; float all = h - 0.17f;
                foreach (var s in t) { float dh = all * s; Panel(p, Front, 0, y + dh / 2, -d / 2 + 0.04f, w - 0.012f, dh - 0.012f, 0.045f); Handle(p, 0, y + dh * 0.62f, -d / 2 + 0.018f, w * 0.34f); y += dh; }
            }

            static void Sink(Pen p, float w, float h, float d, int seed)
            {
                float bw = w * 0.68f, bd = d * 0.56f, bz = -0.04f;
                p.Box(Dark, 0, 0.05f, 0.03f, w - 0.01f, 0.1f, d - 0.1f); p.Box(Front, 0, h / 2 - 0.08f, 0.015f, w, h - 0.36f, d - 0.05f); p.Box(Front, 0, h - 0.13f, -d / 2 + 0.05f, w, 0.18f, 0.02f);
                foreach (int e in new[] { -1, 1 }) { p.Box(Front, e * (w / 2 - 0.01f), h - 0.13f, 0.015f, 0.02f, 0.18f, d - 0.05f); Panel(p, Front, e * w / 4, 0.11f + (h - 0.34f) / 2, -d / 2 + 0.04f, w / 2 - 0.012f, h - 0.35f); Handle(p, e * 0.05f, h - 0.36f, -d / 2 + 0.018f, 0.14f, true); }
                // The top goes round the bowl.
                p.Box(Topping, 0, h - 0.02f, d / 2 - (d / 2 - bz - bd / 2) / 2, w, 0.04f, d / 2 - bz - bd / 2, true); p.Box(Topping, 0, h - 0.02f, -d / 2 + (bz - bd / 2 + d / 2) / 2, w, 0.04f, bz - bd / 2 + d / 2, true);
                foreach (int e in new[] { -1, 1 }) p.Box(Topping, e * (w / 2 + bw / 2) / 2, h - 0.02f, bz, (w - bw) / 2, 0.04f, bd, true);
                Vector3 Q(float x, float y, float z) => p.P(x * bw / 2, y, bz + z * bd / 2); float t = h - 0.002f, b = h - 0.2f;
                foreach (int e in new[] { -1, 1 }) { Face4(p.K, Steel, Q(e, b, -1), Q(e, t, -1), Q(e, t, 1), Q(e, b, 1), p.Turn * V(-e, 0, 0)); Face4(p.K, Steel, Q(-1, b, e), Q(-1, t, e), Q(1, t, e), Q(1, b, e), p.Turn * V(0, 0, -e)); }
                Face4(p.K, Steel, Q(-1, b, -1), Q(-1, b, 1), Q(1, b, 1), Q(1, b, -1), Vector3.up); p.Cyl(Dark, 0, b, bz, 0.03f, 0.004f, 14);
                float fz = bz + bd / 2 + 0.05f; p.Cyl(Nickel, 0, h, fz, 0.022f, 0.04f, 12); p.Tube(Nickel, V(0, h, fz), V(0, h + 0.24f, fz), 0.011f, 9);
                for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 6, c = (i + 1) * Mathf.PI / 6; p.Tube(Nickel, V(0, h + 0.24f + Mathf.Sin(a) * 0.08f, fz - 0.08f + Mathf.Cos(a) * 0.08f), V(0, h + 0.24f + Mathf.Sin(c) * 0.08f, fz - 0.08f + Mathf.Cos(c) * 0.08f), 0.011f, 9); }
                p.Tube(Nickel, V(0, h + 0.24f, fz - 0.16f), V(0, h + 0.2f, fz - 0.16f), 0.014f, 9); p.Tube(Nickel, V(0.02f, h + 0.03f, fz), V(0.08f, h + 0.07f, fz), 0.007f);
                p.Cyl(Pt("#7FBF6A", 0.7f), w * 0.4f, h, fz - 0.01f, 0.028f, 0.13f, 10, 0.02f); p.Cyl(White, w * 0.4f, h + 0.13f, fz - 0.01f, 0.01f, 0.04f, 7); p.Box(Pt("#E8C84A", 0.1f), w * 0.4f, h + 0.015f, fz - 0.12f, 0.07f, 0.03f, 0.1f);
            }

            static void Range(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Dark, 0, 0.05f, 0.03f, w - 0.02f, 0.1f, d - 0.1f); p.Box(Steel, 0, (h + 0.08f) / 2, 0.01f, w, h - 0.1f, d - 0.04f);
                Soft(p, Steel, 0, 0.11f + (h - 0.34f) / 2, -d / 2 + 0.015f, w - 0.03f, h - 0.36f, 0.035f, 0.01f); p.Box(Pt("#121417", 0.85f), 0, h * 0.4f, -d / 2 - 0.004f, w * 0.68f, h * 0.27f, 0.004f); p.Box(Glow("#5A2E10"), 0, h * 0.34f, -d / 2 - 0.0065f, w * 0.6f, h * 0.02f, 0.002f);
                p.Tube(Nickel, V(-w * 0.4f, h - 0.27f, -d / 2 - 0.045f), V(w * 0.4f, h - 0.27f, -d / 2 - 0.045f), 0.011f, 9); foreach (int e in new[] { -1, 1 }) p.Tube(Nickel, V(e * w * 0.36f, h - 0.27f, -d / 2 - 0.045f), V(e * w * 0.36f, h - 0.27f, -d / 2 + 0.01f), 0.008f);
                p.Box(Steel, 0, h - 0.13f, -d / 2 + 0.01f, w, 0.12f, 0.04f, true);
                for (int i = 0; i < 5; i++) { var c = p.P(-w * 0.38f + i * w * 0.19f, h - 0.13f, -d / 2 - 0.01f); var o = p.Turn * Vector3.back; p.K.Tube(Dark, c, c + o * 0.028f, 0.024f, 14, true, 0.02f); p.K.Tube(Pt(i == 2 ? "#C8322E" : "#D8DBDE", 0.6f), c, c + o * 0.03f, 0.006f, 8); }
                p.Box(Pt("#1B1D20", 0.55f), 0, h - 0.035f, 0, w, 0.05f, d - 0.03f); p.Box(Steel, 0, h + 0.06f, d / 2 - 0.02f, w, 0.16f, 0.03f);
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 })
                    {
                        float x = e * w * 0.24f, z = f * d * 0.21f - 0.015f; p.Cyl(Pt("#3A3D42", 0.5f), x, h - 0.01f, z, 0.055f, 0.012f, 16); p.Cyl(Dark, x, h + 0.002f, z, 0.035f, 0.008f, 14); p.K.Ring(Glow("#4FA8FF"), p.P(x, h, z), 0.057f, 0.007f, 16);
                        var g = Pt("#17181B", 0.3f); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2; p.Box(g, x + Mathf.Cos(a) * 0.075f, h + 0.016f, z + Mathf.Sin(a) * 0.075f, i % 2 == 0 ? 0.1f : 0.012f, 0.012f, i % 2 == 0 ? 0.012f : 0.1f, true); }
                        foreach (int s in new[] { -1, 1 }) { p.Box(g, x + s * w * 0.2f, h + 0.006f, z, 0.012f, 0.026f, d * 0.38f); p.Box(g, x, h + 0.006f, z + s * d * 0.19f, w * 0.41f, 0.026f, 0.012f); }
                    }
                // A pot on the back burner, a pan on the front one.
                float px = -w * 0.24f, pz = d * 0.21f - 0.015f; p.Cyl(Steel, px, h + 0.022f, pz, 0.115f, 0.13f, 22); p.Cyl(Steel, px, h + 0.152f, pz, 0.118f, 0.012f, 22, 0.09f); p.Ball(Dark, px, h + 0.165f, pz, 0.016f, 8); foreach (int e in new[] { -1, 1 }) p.Box(Dark, px + e * 0.135f, h + 0.11f, pz, 0.04f, 0.014f, 0.05f, true);
                if (seed % 2 == 0) { px = w * 0.24f; pz = -d * 0.21f - 0.015f; p.Cyl(Dark, px, h + 0.022f, pz, 0.1f, 0.03f, 22, 0.125f); p.Tube(Dark, V(px, h + 0.045f, pz - 0.12f), V(px + 0.05f, h + 0.075f, pz - 0.3f), 0.012f, 8); for (int i = 0; i < 6; i++) p.Ball(Pt(i % 2 == 0 ? "#C8452F" : "#6E9A3A", 0.4f), px + Mathf.Cos(i) * 0.055f, h + 0.045f, pz + Mathf.Sin(i) * 0.055f, 0.022f, 7); }
            }

            static void Fridge(Pen p, float w, float h, float d, int seed)
            {
                var m = Look.Steel || w > 0.88f ? Steel : Pt("#D9DDD8", 0.6f);
                p.Box(Pt("#3B3F45", 0.4f), 0, h / 2, 0.03f, w - 0.01f, h, d - 0.06f); p.Box(Dark, 0, 0.04f, -d / 2 + 0.03f, w - 0.04f, 0.07f, 0.02f);
                float low = h * 0.36f; Soft(p, m, 0, 0.09f + low / 2, -d / 2 + 0.03f, w - 0.006f, low - 0.01f, 0.06f, 0.012f); Handle(p, 0, low + 0.02f, -d / 2 - 0.004f, w * 0.7f);
                if (w > 0.8f) foreach (int e in new[] { -1, 1 }) { Soft(p, m, e * w / 4, (h + low + 0.09f) / 2, -d / 2 + 0.03f, w / 2 - 0.008f, h - low - 0.11f, 0.06f, 0.012f); Handle(p, e * 0.045f, h * 0.68f, -d / 2 - 0.004f, h * 0.36f, true); }
                else { Soft(p, m, 0, (h + low + 0.09f) / 2, -d / 2 + 0.03f, w - 0.006f, h - low - 0.11f, 0.06f, 0.012f); Handle(p, w / 2 - 0.07f, h * 0.68f, -d / 2 - 0.004f, h * 0.36f, true); }
                if (w > 0.8f) { p.Box(Dark, -w / 4, h * 0.68f, -d / 2 - 0.002f, w * 0.24f, h * 0.17f, 0.006f); p.Box(Glow("#9FD8FF"), -w / 4, h * 0.735f, -d / 2 - 0.006f, w * 0.18f, h * 0.02f, 0.002f); }
                // Notes, a drawing and magnets.
                string[] note = { "#F7E9A0", "#FFFFFF", "#BFE0F0" }; for (int i = 0; i < 3; i++) { float x = w * 0.16f + (i % 2) * 0.13f, y = h * 0.8f - i * 0.12f; p.Box(Pt(note[i], 0.1f), x, y, -d / 2 - 0.002f, 0.09f, 0.1f, 0.002f); p.Ball(InkFor(i * 2), x, y + 0.035f, -d / 2 - 0.004f, 0.012f, 7); for (int l = 0; l < 3; l++) p.Box(Pt("#7A7F88", 0.1f), x, y + 0.01f - l * 0.02f, -d / 2 - 0.0035f, 0.06f, 0.004f, 0.001f); }
            }

            static void SmallFridge(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Pt("#2A2D32", 0.45f), 0, h / 2, 0.02f, w, h, d - 0.04f); p.Box(Glow("#E4F1F8"), 0, h / 2, -d / 2 + 0.035f, w - 0.08f, h - 0.14f, 0.004f);
                for (int r = 0; r < 3; r++) { float y = 0.1f + r * (h - 0.16f) / 3; p.Box(Pt("#C9D0D4", 0.5f), 0, y, -d / 2 + 0.02f, w - 0.08f, 0.01f, 0.03f); for (int i = 0; i < 8; i++) { var c = InkFor(r * 3 + i / 2); float x = -w / 2 + 0.09f + i * (w - 0.18f) / 7; p.Cyl(c, x, y + 0.005f, -d / 2 + 0.015f, 0.028f, 0.13f, 8); p.Cyl(r == 1 ? c : White, x, y + 0.135f, -d / 2 + 0.015f, 0.014f, 0.05f, 6); } }
                p.Box(Pane, 0, h / 2, -d / 2 - 0.014f, w - 0.06f, h - 0.1f, 0.006f); var m = Pt("#1B1D21", 0.5f); foreach (int e in new[] { -1, 1 }) { p.Box(m, e * (w / 2 - 0.02f), h / 2, -d / 2 - 0.012f, 0.04f, h, 0.03f); p.Box(m, 0, h / 2 + e * (h / 2 - 0.025f), -d / 2 - 0.012f, w, 0.05f, 0.03f, true); }
                Handle(p, w / 2 - 0.03f, h * 0.6f, -d / 2 - 0.028f, h * 0.3f, true); for (int i = 0; i < 3; i++) p.Box(InkFor(i + seed), -0.18f + i * 0.17f, h + 0.05f, 0.03f, 0.14f, 0.1f, 0.2f);
            }

            static void CoffeeMaker(Pen p, float w, float h, float d, int seed)
            {
                if (w >= 0.48f) { Espresso(p); return; }
                Soft(p, Dark, 0, 0.025f, 0, w, 0.05f, d, 0.012f); Soft(p, Dark, 0, h / 2, d * 0.3f, w, h, d * 0.4f, 0.02f); Soft(p, Dark, 0, h - 0.06f, -0.02f, w, 0.12f, d - 0.04f, 0.02f); p.Box(Nickel, 0, 0.053f, -d * 0.15f, w * 0.7f, 0.006f, d * 0.45f);
                p.Cyl(Nickel, 0, h - 0.15f, -d * 0.18f, 0.035f, 0.04f, 14); p.Cyl(White, 0, 0.056f, -d * 0.18f, 0.03f, 0.075f, 12, 0.04f); p.Box(Glow("#8FD3FF"), 0, h - 0.055f, -d / 2 + 0.018f, w * 0.4f, 0.04f, 0.002f); foreach (int e in new[] { -1, 1 }) p.Ball(Nickel, e * w * 0.34f, h - 0.065f, -d / 2 + 0.018f, 0.014f, 8);
                p.Cyl(Pt("#6A4A30", 0.7f), w * 0.2f, h, 0.04f, 0.06f, 0.08f, 14, 0.075f); for (int i = 0; i < 4; i++) p.Cyl(White, -w * 0.25f, h + i * 0.02f, 0.03f, 0.03f, 0.06f, 9, 0.038f);
            }

            static void Hood(Pen p, float w, float h, float d, int seed)
            {
                Vector3 Q(float x, float y, float z) => p.P(x, y, z); float t = 0.16f, y1 = h * 0.62f, tw = Mathf.Min(w * 0.32f, 0.7f);
                p.Box(Steel, 0, t / 2, 0, w, t, d, true); p.Box(Pt("#2B2E33", 0.4f), 0, 0.006f, 0, w - 0.08f, 0.02f, d - 0.08f, true);
                Vector3 a = Q(-w / 2, t, -d / 2), b = Q(w / 2, t, -d / 2), c = Q(w / 2, t, d / 2), e = Q(-w / 2, t, d / 2), a2 = Q(-tw / 2, y1, 0), b2 = Q(tw / 2, y1, 0), c2 = Q(tw / 2, y1, d / 2), e2 = Q(-tw / 2, y1, d / 2);
                Face4(p.K, Steel, a, a2, b2, b, p.Turn * V(0, 1, -1)); Face4(p.K, Steel, e, e2, a2, a, p.Turn * V(-1, 1, 0)); Face4(p.K, Steel, b, b2, c2, c, p.Turn * V(1, 1, 0));
                p.Box(Steel, 0, (y1 + 2.0f) / 2, d / 4, tw, 2.0f - y1, d / 2 - 0.01f);
                int n = Mathf.Max(2, Mathf.RoundToInt(w / 0.7f)); for (int i = 0; i < n; i++) { float x = -w / 2 + w * (i + 0.5f) / n; p.Box(Glow("#FFF1D2"), x, -0.006f, -d * 0.2f, 0.16f, 0.006f, 0.07f, true); for (int s = 0; s < 6; s++) p.Box(Nickel, x - 0.2f + s * 0.08f, -0.008f, d * 0.16f, 0.05f, 0.012f, d * 0.36f, true); }
                p.Tube(Nickel, V(-w / 2, 0.05f, -d / 2 - 0.03f), V(w / 2, 0.05f, -d / 2 - 0.03f), 0.009f);
                for (float x = -w / 2 + 0.2f; x < w / 2 - 0.1f; x += 0.24f) { p.Tube(Nickel, V(x, 0.05f, -d / 2 - 0.035f), V(x, -0.16f, -d / 2 - 0.035f), 0.006f); p.Ball(Nickel, x, -0.21f, -d / 2 - 0.035f, 0.036f, 8); }
            }

            static void Toaster(Pen p, float w, float h, float d, int seed)
            {
                Soft(p, Paintish(Look.Accent), 0, h * 0.45f, 0, w, h * 0.8f, d * 0.75f, 0.035f); foreach (int e in new[] { -1, 1 }) { p.Box(Dark, 0, h * 0.85f, e * d * 0.14f, w * 0.7f, 0.006f, 0.03f); p.Box(Pt("#C98F4E", 0.2f), 0, h * 0.9f, e * d * 0.14f, w * 0.55f, h * 0.2f, 0.02f); }
                p.Box(Dark, w / 2 + 0.01f, h * 0.55f, 0, 0.02f, 0.025f, 0.05f, true); p.Ball(Nickel, w / 2, h * 0.25f, 0.04f, 0.014f, 8);
            }

            static void Blender(Pen p, float w, float h, float d, int seed)
            {
                p.Cyl(Dark, 0, 0, 0, w * 0.42f, h * 0.32f, 16, w * 0.32f); p.Ball(Nickel, 0, h * 0.1f, -w * 0.4f, 0.018f, 9); p.Cyl(Pane, 0, h * 0.32f, 0, w * 0.28f, h * 0.56f, 16, w * 0.4f); p.Cyl(Pt("#D9708A", 0.4f), 0, h * 0.33f, 0, w * 0.26f, h * 0.36f, 16, w * 0.33f); p.Cyl(Dark, 0, h * 0.88f, 0, w * 0.41f, h * 0.06f, 16); p.Cyl(Dark, 0, h * 0.94f, 0, w * 0.14f, h * 0.06f, 12);
            }

            static void Microwave(Pen p, float w, float h, float d, int seed)
            {
                Soft(p, Steel, 0, h / 2, 0, w, h, d, 0.012f); p.Box(Pt("#121417", 0.85f), -w * 0.12f, h / 2, -d / 2 - 0.002f, w * 0.68f, h * 0.76f, 0.006f); Handle(p, w * 0.25f, h / 2, -d / 2, h * 0.6f, true); p.Box(Glow("#7FE0B0"), w * 0.39f, h * 0.78f, -d / 2 - 0.004f, w * 0.13f, h * 0.12f, 0.002f); for (int i = 0; i < 9; i++) p.Box(Pt("#5B6067", 0.4f), w * 0.35f + (i % 3) * w * 0.045f, h * 0.55f - i / 3 * h * 0.12f, -d / 2 - 0.004f, w * 0.035f, h * 0.08f, 0.004f);
            }

            // ---------- Storage ----------

            static void Stocked(Pen p, float w, float h, float d, int seed) => Shelf(p, w, h - 0.05f, Look.Stock ?? Goods, seed * 13, Look.Fill, Look.Wood);
            static void Books(Pen p, float w, float h, float d, int seed) => Shelf(p, w, h - 0.05f, Spines, seed * 13, 1, Look.Wood);

            static void Wardrobe(Pen p, float w, float h, float d, int seed)
            {
                var m = Front; p.Box(Dark, 0, 0.04f, 0.02f, w - 0.04f, 0.08f, d - 0.06f); p.Box(m, 0, h / 2 + 0.03f, 0.012f, w, h - 0.1f, d - 0.03f); Soft(p, m, 0, h - 0.025f, 0, w + 0.04f, 0.05f, d + 0.03f, 0.015f);
                int n = Mathf.Max(2, Mathf.RoundToInt(w / 0.55f)); float cw = w / n; for (int i = 0; i < n; i++) { float x = -w / 2 + cw * (i + 0.5f); foreach (int e in new[] { -1, 1 }) Panel(p, m, x, h / 2 + 0.02f + e * (h - 0.16f) / 4, -d / 2 + 0.026f, cw - 0.01f, (h - 0.16f) / 2 - 0.004f, 0.06f); Handle(p, x + (i % 2 == 0 ? 1 : -1) * (cw / 2 - 0.045f), h * 0.52f, -d / 2, 0.2f, true, Brass); }
            }

            static void Carton(Pen p, float w, float h, float d, int seed)
            {
                var m = Sf("concrete", seed % 2 == 0 ? "#B98F5E" : "#C49C6C"); p.Box(m, 0, h / 2, 0, w, h, d); p.Box(Pt("#D9BF8E", 0.5f), 0, h + 0.001f, 0, w + 0.002f, 0.003f, 0.05f); foreach (int e in new[] { -1, 1 }) p.Box(Pt("#D9BF8E", 0.5f), e * (w / 2 + 0.001f), h - h * 0.12f, 0, 0.003f, h * 0.24f, 0.05f);
                p.Box(Pt("#8A6A44", 0.1f), 0, h + 0.0005f, 0, 0.004f, 0.002f, d);
                p.Box(Pt("#F4F1E8", 0.2f), w * 0.18f, h * 0.55f, -d / 2 - 0.001f, w * 0.4f, h * 0.34f, 0.003f); for (int i = 0; i < 7; i++) p.Box(Dark, w * 0.03f + i * w * 0.045f, h * 0.5f, -d / 2 - 0.003f, w * (i % 2 == 0 ? 0.012f : 0.024f), h * 0.12f, 0.001f); p.Box(Pt(Look.Accent, 0.2f), -w * 0.28f, h * 0.55f, -d / 2 - 0.002f, w * 0.18f, h * 0.18f, 0.003f);
            }

            static void Bin(Pen p, float w, float h, float d, int seed)
            {
                float r = Mathf.Min(w, d) / 2; p.Cyl(Steel, 0, 0.02f, 0, r * 0.92f, h * 0.82f, 22); p.Cyl(Dark, 0, 0, 0, r * 0.94f, 0.03f, 22); p.Cyl(Dark, 0, h * 0.82f, 0, r * 0.96f, 0.03f, 22); p.K.Dome(Steel, p.P(0, h * 0.85f, 0), r * 0.93f, h * 0.14f, 22, 4); Soft(p, Dark, 0, 0.04f, -r, 0.12f, 0.02f, 0.08f, 0.008f);
            }

            static void Tire(Pen p, float w, float h, float d, int seed)
            {
                float r = Mathf.Min(w, d) / 2; var rubber = Pt("#1B1C1E", 0.22f); p.K.Ring(rubber, p.P(0, 0.02f, 0), r, h - 0.04f, 28); p.K.Ring(rubber, p.P(0, 0, 0), r * 0.62f, h, 24, 0, 360, true);
                for (int s = 0; s < 28; s++)
                {
                    float a = s * Mathf.PI / 14, b = (s + 1) * Mathf.PI / 14; Vector3 D(float t, float q, float y) => p.P(Mathf.Cos(t) * q, y, Mathf.Sin(t) * q);
                    Face4(p.K, rubber, D(a, r * 0.62f, h), D(b, r * 0.62f, h), D(b, r * 0.94f, h), D(a, r * 0.94f, h), Vector3.up); Face4(p.K, rubber, D(a, r * 0.94f, h), D(b, r * 0.94f, h), D(b, r, h - 0.02f), D(a, r, h - 0.02f), Vector3.up);
                    if (s % 2 == 0) { var c = D((a + b) / 2, r + 0.002f, h / 2); p.K.Box(Pt("#26282B", 0.2f), c, V(0.012f, h * 0.7f, 0.03f), p.Turn * Quaternion.Euler(0, -(a + b) / 2 * Mathf.Rad2Deg, 18), Vector2.one); }
                }
            }

            // ---------- Plants ----------

            static void Leaf(Pen p, Material m, Vector3 from, float yaw, float len, float wide, float rise, float droop)
            {
                var d = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var s = Quaternion.Euler(0, yaw + 90, 0) * Vector3.forward * wide / 2;
                Vector3 a = from, b = from + d * len * 0.4f + Vector3.up * rise, c = from + d * len * 0.78f + Vector3.up * (rise - droop * 0.35f), e = from + d * len + Vector3.up * (rise - droop);
                Vector3 W(Vector3 q) => p.P(q.x, q.y, q.z); var fold = Vector3.up * wide * 0.16f;
                foreach (int side in new[] { -1, 1 }) foreach (int up in new[] { -1, 1 })
                    { Face4(p.K, m, W(a), W(b), W(b + s * side + fold), W(a + s * side * 0.12f), Vector3.up * up); Face4(p.K, m, W(b), W(c), W(c + s * side * 0.8f + fold * 0.7f), W(b + s * side + fold), Vector3.up * up); Face4(p.K, m, W(c), W(e), W(e), W(c + s * side * 0.8f + fold * 0.7f), Vector3.up * up); }
            }

            static void PotPlant(Pen p, float w, float h, float d, int seed)
            {
                float r = Mathf.Min(w, d) * 0.32f, ph = Mathf.Min(h * 0.34f, 0.42f); var pot = seed % 3 == 0 ? Sf("rooftile", "#A8593C", 3) : seed % 3 == 1 ? Pt("#E8E3D8", 0.4f) : Sf("concrete", "#7D7F80");
                p.Cyl(pot, 0, 0, 0, r * 0.74f, ph, 20, r); p.K.Ring(pot, p.P(0, ph - 0.035f, 0), r * 1.06f, 0.04f, 20); p.Cyl(Pt("#3A2A1E", 0.05f), 0, ph - 0.02f, 0, r * 0.96f, 0.004f, 18); p.Cyl(pot, 0, 0, 0, r * 0.95f, 0.015f, 20);
                var g1 = Pt("#3F7038", 0.35f); var g2 = Pt("#5C8F45", 0.35f); var bark = Sf("timber", "#6A5138"); float top = h - ph;
                switch (seed % 4)
                {
                    case 0:   // a fiddle-leaf fig
                        Taper(p, bark, V(0, ph - 0.03f, 0), V(0.02f, ph + top * 0.5f, 0.01f), 0.016f, 8, 0.012f); Taper(p, bark, V(0.02f, ph + top * 0.5f, 0.01f), V(-0.01f, h * 0.93f, 0), 0.012f, 8, 0.006f);
                        for (int i = 0; i < 22; i++) { float t = i / 21f; Leaf(p, i % 3 == 0 ? g2 : g1, V(0, ph + top * (0.3f + t * 0.62f), 0), i * 137.5f, Mathf.Lerp(w * 0.5f, w * 0.27f, t), w * 0.24f, w * 0.12f, w * 0.08f); }
                        break;
                    case 1:   // a kentia palm
                        for (int i = 0; i < 9; i++)
                        {
                            float yaw = i * 137.5f, lean = 0.4f + (i % 3) * 0.16f; var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward; Vector3 At(float t) => V(0, ph, 0) + dir * (w * lean * t * t) + Vector3.up * top * (0.98f - (i % 3) * 0.12f) * (t - t * t * t * 0.16f);
                            for (int s = 0; s < 5; s++) p.Tube(g2, At(s / 5f), At((s + 1) / 5f), 0.006f, 5);
                            for (int s = 0; s < 9; s++) { float t = 0.45f + s * 0.062f; foreach (int e in new[] { -1, 1 }) Leaf(p, (s + i) % 2 == 0 ? g1 : g2, At(t), yaw + e * (62 - s * 3), w * 0.34f * (1 - s * 0.06f), 0.03f, 0.02f, w * 0.12f); }
                        }
                        break;
                    case 2:   // snake plant: tall upright blades
                        for (int i = 0; i < 13; i++) { float a = i * 2.4f, q = r * 0.6f * Mathf.Sqrt(i / 13f), hh = top * (0.95f - (i % 4) * 0.13f); var b = V(Mathf.Cos(a) * q, ph - 0.02f, Mathf.Sin(a) * q); var tip = b + V(Mathf.Cos(a) * q * 0.7f, hh, Mathf.Sin(a) * q * 0.7f); var s = V(-Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.032f; var mid = Vector3.Lerp(b, tip, 0.6f);
                            foreach (int e in new[] { -1, 1 }) { var o = p.Turn * (V(Mathf.Cos(a), 0.1f, Mathf.Sin(a)) * e); Vector3 W(Vector3 v) => p.P(v.x, v.y, v.z); Face4(p.K, g1, W(b - s * 0.7f), W(mid - s), W(mid + s), W(b + s * 0.7f), o); Face4(p.K, g1, W(mid - s), W(tip), W(tip + s * 0.02f), W(mid + s), o); foreach (int f in new[] { -1, 1 }) Face4(p.K, Pt("#C9C56A", 0.35f), W(b + s * f * 0.7f), W(mid + s * f), W(mid + s * f * 1.22f), W(b + s * f * 0.86f), o); } }
                        break;
                    default:  // a full, arching houseplant
                        for (int i = 0; i < 34; i++) { float t = (i % 7) / 6f; Leaf(p, i % 3 == 0 ? g2 : g1, V(0, ph + 0.01f, 0), i * 137.5f, w * (0.36f + t * 0.24f), w * 0.13f, top * (0.95f - t * 0.65f), w * (0.1f + t * 0.3f)); }
                        break;
                }
            }

            // ---------- Bedroom and bath ----------

            static void Bed(Pen p, float w, float h, float d, int seed)
            {
                // The head is at the back (+z); a long bed laid sideways turns itself.
                if (w > d * 1.5f) { p.Turn = p.Turn * Quaternion.Euler(0, 90, 0); (w, d) = (d, w); }
                var m = Paintish(Look.Wood); var sheet = Cloth("#EEE9DF"); var cover = Cloth(Look.Seat); float my = 0.3f, top = 0.55f;
                p.Box(m, 0, 0.24f, 0, w, 0.16f, d - 0.06f, true); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Box(m, e * (w / 2 - 0.05f), 0.09f, f * (d / 2 - 0.08f), 0.07f, 0.18f, 0.07f);
                float hb = Mathf.Max(h, 0.95f); p.Box(m, 0, hb / 2, d / 2 - 0.03f, w + 0.04f, hb, 0.05f); int n = Mathf.Max(2, Mathf.RoundToInt(w / 0.4f)); for (int i = 0; i < n; i++) Soft(p, cover, -w / 2 + w * (i + 0.5f) / n, hb - 0.24f, d / 2 - 0.08f, w / n - 0.012f, 0.4f, 0.07f, 0.03f);
                Soft(p, sheet, 0, (my + top) / 2, -0.02f, w - 0.05f, top - my, d - 0.12f, 0.05f); Soft(p, cover, 0, 0.5f, -d * 0.15f, w + 0.02f, 0.16f, d * 0.66f, 0.045f); Soft(p, sheet, 0, 0.575f, d * 0.17f, w + 0.015f, 0.05f, 0.22f, 0.02f); Soft(p, Cloth(Look.Accent), 0, 0.59f, -d * 0.32f, w + 0.035f, 0.035f, 0.42f, 0.015f);
                int pil = w > 1.4f ? 2 : 1; for (int i = 0; i < pil; i++) { float x = pil == 1 ? 0 : (i - 0.5f) * w * 0.47f; Soft(p, sheet, x, 0.66f, d / 2 - 0.24f, w / pil - 0.14f, 0.17f, 0.36f, 0.08f, -24); if (pil == 2) Soft(p, Cloth(Look.Accent), x, 0.68f, d / 2 - 0.42f, 0.4f, 0.13f, 0.3f, 0.06f, -38); }
            }

            static void Tub(Pen p, float w, float h, float d, int seed)
            {
                var m = Pt("#F2F2EE", 0.75f); Vector3 O(float a, float s, float y) { float c = Mathf.Cos(a), q = Mathf.Sin(a); float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.55f) * w / 2 * s, z = Mathf.Sign(q) * Mathf.Pow(Mathf.Abs(q), 0.75f) * d / 2 * s; return p.P(x, y, z); }
                const int n = 32; float[] s0 = { 0.72f, 0.86f, 0.95f, 1.0f, 1.0f, 0.93f, 0.86f, 0.76f }, y0 = { 0.08f, 0.16f, 0.4f, 0.95f, 1.0f, 1.0f, 0.5f, 0.3f };
                for (int r = 0; r < s0.Length - 1; r++) for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; var mid = O((a + b) / 2, 1, 0) - p.P(0, 0, 0); mid.y = 0; Face4(p.K, m, O(a, s0[r], y0[r] * h), O(a, s0[r + 1], y0[r + 1] * h), O(b, s0[r + 1], y0[r + 1] * h), O(b, s0[r], y0[r] * h), r < 3 ? mid : r < 5 ? Vector3.up : -mid + Vector3.up * 0.1f); }
                var water = Pt("#BFE4E6", 0.8f); for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; p.K.Tri(water, p.P(0, h * 0.68f, 0), O(b, 0.885f, h * 0.68f), O(a, 0.885f, h * 0.68f), Vector2.zero, Vector2.up, Vector2.right); }
                for (int i = 0; i < 26; i++) { float a = i * 2.4f, q = Mathf.Sqrt(i / 26f) * 0.7f; p.K.Dome(White, O(a, q, h * 0.67f), 0.05f + (i % 4) * 0.018f, 0.04f + (i % 3) * 0.016f, 9, 3); }
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { p.Ball(Brass, e * w * 0.32f, 0, f * d * 0.26f, 0.045f, 9); p.Tube(Brass, V(e * w * 0.32f, 0.03f, f * d * 0.26f), V(e * w * 0.29f, h * 0.2f, f * d * 0.24f), 0.022f, 8); }
                p.Tube(Brass, V(w * 0.38f, 0, d / 2 + 0.04f), V(w * 0.38f, h + 0.22f, d / 2 + 0.04f), 0.013f, 8); p.Tube(Brass, V(w * 0.38f, h + 0.22f, d / 2 + 0.04f), V(w * 0.38f, h + 0.2f, d * 0.24f), 0.013f, 8); p.Tube(Brass, V(w * 0.3f, h + 0.1f, d / 2 + 0.04f), V(w * 0.46f, h + 0.1f, d / 2 + 0.04f), 0.011f, 8);
                p.Box(Cloth("#E9E4D8"), -w * 0.3f, h * 0.9f, -d / 2 - 0.012f, 0.34f, h * 0.5f, 0.02f, true); p.Box(Cloth(Look.Accent), -w * 0.3f, h * 0.72f, -d / 2 - 0.0235f, 0.34f, 0.03f, 0.004f);
            }

            static void Toilet(Pen p, float w, float h, float d, int seed)
            {
                var m = Pt("#F2F2EE", 0.75f); float r = w * 0.4f;
                for (int i = 0; i < 24; i++)
                {
                    float a = i * Mathf.PI / 12, b = (i + 1) * Mathf.PI / 12; Vector3 O(float t, float s, float y, float dz) => p.P(Mathf.Cos(t) * r * s, y, -d * 0.16f + dz + Mathf.Sin(t) * r * 1.25f * s); var o = p.Turn * V(Mathf.Cos((a + b) / 2), 0, Mathf.Sin((a + b) / 2));
                    Face4(p.K, m, O(a, 0.62f, 0, 0.06f), O(a, 0.6f, 0.16f, 0.06f), O(b, 0.6f, 0.16f, 0.06f), O(b, 0.62f, 0, 0.06f), o); Face4(p.K, m, O(a, 0.6f, 0.16f, 0.06f), O(a, 1, 0.38f, 0), O(b, 1, 0.38f, 0), O(b, 0.6f, 0.16f, 0.06f), o);
                    Face4(p.K, White, O(a, 1.03f, 0.38f, 0), O(a, 1.03f, 0.41f, 0), O(b, 1.03f, 0.41f, 0), O(b, 1.03f, 0.38f, 0), o); Face4(p.K, White, O(a, 1.03f, 0.41f, 0), O(a, 0.68f, 0.41f, 0), O(b, 0.68f, 0.41f, 0), O(b, 1.03f, 0.41f, 0), Vector3.up); Face4(p.K, m, O(a, 0.68f, 0.41f, 0), O(a, 0.4f, 0.26f, 0), O(b, 0.4f, 0.26f, 0), O(b, 0.68f, 0.41f, 0), -o + Vector3.up); p.K.Tri(Pt("#BFE4E6", 0.8f), p.P(0, 0.27f, -d * 0.16f), O(b, 0.42f, 0.27f, 0), O(a, 0.42f, 0.27f, 0), Vector2.zero, Vector2.up, Vector2.right);
                }
                Soft(p, m, 0, 0.2f, d / 2 - 0.17f, w * 0.5f, 0.4f, 0.24f, 0.04f); Soft(p, White, 0, 0.62f, d / 2 - 0.2f, w * 0.72f, 0.4f, 0.03f, 0.012f, 8); Soft(p, m, 0, h - 0.24f, d / 2 - 0.09f, w * 0.86f, 0.38f, 0.17f, 0.025f); Soft(p, m, 0, h - 0.03f, d / 2 - 0.09f, w * 0.9f, 0.045f, 0.19f, 0.014f); p.Cyl(Nickel, 0, h - 0.008f, d / 2 - 0.09f, 0.022f, 0.01f, 12);
            }

            static void Basin(Pen p, float w, float h, float d, int seed)
            {
                float t = h * 0.88f; p.Box(Paintish(Look.Wood), 0, t / 2 + 0.04f, 0.02f, w - 0.04f, t - 0.16f, d - 0.08f, true); foreach (int e in new[] { -1, 1 }) { Panel(p, Paintish(Look.Wood), e * (w - 0.04f) / 4, t / 2 + 0.04f, -d / 2 + 0.06f, (w - 0.04f) / 2 - 0.008f, t - 0.18f, 0.04f); Handle(p, e * 0.04f, t * 0.68f, -d / 2 + 0.04f, 0.1f, true, Brass); foreach (int f in new[] { -1, 1 }) p.Box(Paintish(Look.Wood), e * (w / 2 - 0.05f), 0.06f, f * (d / 2 - 0.09f) + 0.02f, 0.04f, 0.12f, 0.04f); }
                p.Box(Sf("marble", "#E6E2DA"), 0, t - 0.018f, 0, w, 0.036f, d, true); p.Cyl(White, 0, t, -0.03f, w * 0.17f, 0.1f, 22, w * 0.27f); p.Cyl(Pt("#C9D3D4", 0.7f), 0, t + 0.098f, -0.03f, w * 0.25f, 0.004f, 22);
                p.Tube(Nickel, V(0, t, d / 2 - 0.06f), V(0, t + 0.22f, d / 2 - 0.06f), 0.011f, 8); p.Tube(Nickel, V(0, t + 0.22f, d / 2 - 0.06f), V(0, t + 0.2f, d / 2 - 0.2f), 0.01f, 8); p.Cyl(Paintish(Look.Accent), w * 0.36f, t, 0.08f, 0.028f, 0.09f, 10); p.Tube(InkFor(2), V(w * 0.36f, t + 0.05f, 0.08f), V(w * 0.39f, t + 0.17f, 0.09f), 0.004f); p.Cyl(White, -w * 0.37f, t, 0.08f, 0.026f, 0.12f, 10, 0.02f); p.Cyl(Nickel, -w * 0.37f, t + 0.12f, 0.08f, 0.008f, 0.04f, 7);
            }

            static void Mirror(Pen p, float w, float h, float d, int seed)
            {
                var m = Paintish(Look.Wood); foreach (int e in new[] { -1, 1 }) { p.Box(m, e * (w / 2 - 0.02f), h / 2, 0, 0.04f, h, 0.04f); p.Box(m, 0, h / 2 + e * (h / 2 - 0.02f), 0, w - 0.08f, 0.04f, 0.04f, true); } p.Box(Pt("#CBD8DE", 0.98f), 0, h / 2, 0.005f, w - 0.07f, h - 0.07f, 0.01f);
                p.Box(Glow("#FFF3DA"), 0, h + 0.06f, -0.05f, w * 0.7f, 0.035f, 0.035f, true); p.Box(Nickel, 0, h + 0.06f, -0.012f, w * 0.2f, 0.05f, 0.05f, true);
            }

            static void WashMachine(Pen p, float w, float h, float d, int seed) => Washer(p, seed);

            // ---------- Lamps and small things ----------

            static void Shade(Pen p, float y, float r, float h) { var m = Glow("#FFE3B4"); p.Cyl(m, 0, y, 0, r, h, 20, r * 0.72f); p.K.Ring(Pt("#EADCC0", 0.2f), p.P(0, y - 0.004f, 0), r * 1.01f, 0.014f, 20); p.K.Ring(Pt("#EADCC0", 0.2f), p.P(0, y + h - 0.01f, 0), r * 0.73f, 0.014f, 20); }
            static void TableLamp(Pen p, float w, float h, float d, int seed)
            {
                var m = seed % 2 == 0 ? Brass : Paintish(Look.Accent); p.Cyl(m, 0, 0, 0, w * 0.26f, 0.016f, 18); p.K.Dome(m, p.P(0, 0.016f, 0), w * 0.2f, h * 0.2f, 16, 4); p.Cyl(m, 0, h * 0.15f, 0, w * 0.06f, h * 0.3f, 10, w * 0.04f); p.Cyl(m, 0, h * 0.4f, 0, 0.006f, h * 0.2f, 6); Shade(p, h * 0.55f, w * 0.48f, h * 0.45f);
            }
            static void FloorLamp(Pen p, float w, float h, float d, int seed)
            {
                p.Cyl(Dark, 0, 0, 0, w * 0.36f, 0.022f, 22); p.Tube(Brass, V(0, 0.02f, 0), V(0, h - 0.24f, 0), 0.011f, 9); Shade(p, h - 0.3f, w * 0.5f, 0.3f); p.Tube(Brass, V(0.05f, h - 0.3f, 0), V(0.05f, h - 0.42f, 0), 0.002f, 4);
            }
            static void DrumLamp(Pen p, float w, float h, float d, int seed) { p.Tube(Dark, V(0, h, 0), V(0, h + 0.9f, 0), 0.006f, 6); Shade(p, 0, w * 0.5f, h); }

            static void Mug(Pen p, float w, float h, float d, int seed)
            {
                var m = Pt(seed % 3 == 0 ? Look.Accent : seed % 3 == 1 ? "#F2EDE2" : "#3E5868", 0.6f); float mh = Mathf.Min(h, 0.105f); p.Cyl(m, 0, 0, 0, 0.034f, mh, 14, 0.039f); p.K.Disc(Pt("#3C2413", 0.6f), p.P(0, mh + 0.001f, 0), 0.034f, 14); for (int i = 0; i < 4; i++) { float a = -1.3f + i * 0.65f, b = a + 0.65f; p.Tube(m, V(0.036f + Mathf.Cos(a) * 0.024f, mh / 2 + Mathf.Sin(a) * 0.03f, 0), V(0.036f + Mathf.Cos(b) * 0.024f, mh / 2 + Mathf.Sin(b) * 0.03f, 0), 0.005f, 5); }
            }
        }
    }
}
