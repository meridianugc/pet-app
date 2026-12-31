using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The auto shop's real-brand parts. Every performance part and body kit piece is named after
    /// the companies that really build them for that kind of car (Ford Performance and Roush for the
    /// Mustang, Cobb and Invidia for the STI, Nismo and Stillen for the Z, HKS and Tomei for the
    /// GT, Novitec and Akrapovič for the McLaren...). Plus wheels, brake calipers and window tint.
    /// Turbo and supercharger kits change how the engine sounds (spool, flutter, blow-off, whine).
    public partial class Life
    {
        /// Which parts catalog a car uses.
        static string Platform(string kit)
        {
            switch (kit)
            {
                case "bl-mustang": return "ford";
                case "bl-sti": return "subaru";
                case "bl-370z": return "nissan";
                case "bl-tuner-r": return "jdm";
                case "bl-720s": return "mclaren";
                case "bl-v8": case "bl-v8gt": return "muscle";
                case "bl-comet": case "bl-sprint": case "bl-spyder": case "bl-luxe": case "bl-phantom": case "race": return "euro";
                case "bl-r34": return "jdm";
                case "bl-supra": case "bl-rx7": case "bl-nsx": case "bl-s15": case "bl-evo9": case "bl-s2000": case "bl-ae86": return "tuner";
                case "bl-charger": case "bl-gt500": case "bl-camaro69": case "bl-demon": case "bl-viper": case "bl-c8": case "bl-fordgt": case "bl-cobra": return "muscle";
                case "bl-gt3rs": case "bl-m3": case "bl-300sl": case "bl-quattro": case "bl-f40": case "bl-countach": case "bl-svj": case "bl-chiron": return "euro";
                case "bl-hauler": case "bl-trail": case "bl-suv": return "truck";
                default: return Car.OfKit(kit)?.Shop ?? "generic";
            }
        }

        // Product names for the 12 performance parts (Turbo, Supercharger, Camshaft, Intake, Exhaust,
        // Internals, ECU, Transmission, Suspension, Tires, Brakes, Lightweight), Street / Sport / Race.
        // Turbo: stage 1 is a single turbo, stage 2 a twin-turbo kit, stage 3 bigger twins.
        static readonly Dictionary<string, string[][]> PerfBrands = new Dictionary<string, string[][]>
        {
            { "ford", new[] {
                new[] { "Hellion single-turbo kit", "Hellion twin-turbo kit", "Hellion Sleeper twins (Garrett G35)" },
                new[] { "Ford Performance supercharger (Whipple)", "Roush Phase 2 supercharger", "Whipple 3.0L Stage 3" },
                new[] { "Comp Cams Stage 1", "Brian Tooley Racing Stage 2", "Ford Performance Cobra Jet cams" },
                new[] { "Roush cold air intake", "JLT cold air intake", "Ford Performance Cobra Jet intake" },
                new[] { "Borla ATAK cat-back", "Corsa Xtreme cat-back", "Kooks headers + Ford Performance active exhaust" },
                new[] { "Mahle forged pistons", "Manley H-beam rods", "Ford Performance Aluminator short block" },
                new[] { "Cobb Accessport", "Lund Racing custom tune", "Palm Beach Dyno pro tune" },
                new[] { "Ford Performance short-throw shifter", "Tremec Magnum 6-speed", "Liberty's Gears Pro-Shift" },
                new[] { "Ford Performance handling pack", "Steeda coilovers", "KW Clubsport 3-way" },
                new[] { "Michelin Pilot Sport 4S", "Michelin Pilot Sport Cup 2", "Toyo Proxes R888R" },
                new[] { "Hawk HPS pads", "Brembo GT 6-piston kit", "Brembo GT-R carbon ceramics" },
                new[] { "Anderson Composites carbon hood", "Recaro buckets + carbon trunk", "Ford Performance carbon wheels + full carbon" } } },
            { "subaru", new[] {
                new[] { "Cobb 20G turbo", "Blouch Dominator twin-scroll", "Precision 6266 + Cobb manifold" },
                new[] { "Rotrex supercharger kit", "Sprintex supercharger", "Kraftwerks Rotrex C38" },
                new[] { "Tomei Poncam", "Kelford cams", "GSC Power-Division S2 cams" },
                new[] { "Cobb SF intake", "IAG cold air intake", "Perrin cold air intake" },
                new[] { "Invidia Q300 cat-back", "Tomei Expreme Ti", "Cobb 3-inch turboback" },
                new[] { "IAG Stage 2 short block", "Manley rods + CP pistons", "IAG 1000 closed-deck block" },
                new[] { "Cobb Accessport", "Cobb pro tune", "Cobb flex fuel E85 tune" },
                new[] { "Cobb short-throw shifter", "Kartboy bushings + OS Giken LSD", "PPG sequential gearbox" },
                new[] { "Perrin sway bars", "KW V3 coilovers", "Ohlins Road & Track" },
                new[] { "Michelin Pilot Sport 4S", "Yokohama Advan A052", "Toyo Proxes R888R" },
                new[] { "Hawk HPS pads", "StopTech big brake kit", "AP Racing Radi-CAL" },
                new[] { "Seibon carbon hood", "Bride seats + carbon roof", "Varis full carbon" } } },
            { "nissan", new[] {
                new[] { "Stillen single-turbo kit", "Stillen twin-turbo kit", "GReddy twin-turbo kit" },
                new[] { "Stillen supercharger", "Vortech V-3 supercharger", "Stillen Gen 3 supercharger" },
                new[] { "Tomei Poncam", "JWT cams", "Tomei Procam" },
                new[] { "Injen cold air intake", "Stillen Gen 3 intake", "Nismo intake" },
                new[] { "Invidia Q300 cat-back", "Nismo titanium exhaust", "HKS Hi-Power + Tomei headers" },
                new[] { "JE forged pistons", "Manley rods + JE pistons", "AMS built VQ37 bottom end" },
                new[] { "UpRev Osiris tune", "EcuTek pro tune", "EcuTek flex fuel tune" },
                new[] { "Nismo short shifter", "Exedy twin-disc clutch", "OS Giken LSD + twin-disc" },
                new[] { "Nismo sway bars", "Tein Flex Z coilovers", "KW Clubsport" },
                new[] { "Michelin Pilot Sport 4S", "Bridgestone Potenza RE-71RS", "Toyo Proxes R888R" },
                new[] { "Akebono pads", "Nismo Akebono big brakes", "Brembo GT kit" },
                new[] { "Seibon carbon hood", "Bride seats + carbon hatch", "Varis carbon aero" } } },
            { "jdm", new[] {
                new[] { "HKS GT-SS turbos", "Garrett GTX2867 twins", "HKS T51R big single" },
                new[] { "HKS GT supercharger", "HKS GT2 supercharger", "Rotrex C38-91" },
                new[] { "HKS 264 cams", "Tomei Poncam 272", "HKS 280 step 2 cams" },
                new[] { "HKS Racing Suction", "Apexi Power Intake", "Nismo induction kit" },
                new[] { "HKS Hi-Power", "Tomei Expreme Ti", "Nismo titanium + HKS manifold" },
                new[] { "Tomei 2.8 stroker", "HKS 2.8 step 2", "Nismo R1 engine" },
                new[] { "HKS F-CON", "Apexi Power FC", "Link G4X pro tune" },
                new[] { "Nismo clutch", "OS Giken twin-plate", "Hollinger sequential" },
                new[] { "Tein Flex Z", "HKS Hipermax", "Ohlins DFV" },
                new[] { "Yokohama Advan Neova", "Yokohama Advan A052", "Hoosier R7" },
                new[] { "Endless pads", "Brembo F40 kit", "AP Racing 6-pot" },
                new[] { "Nismo carbon hood", "Bride Zeta + carbon trunk", "Top Secret full carbon" } } },
            { "tuner", new[] {
                new[] { "Garrett G25 single turbo", "GReddy twin-turbo kit", "BorgWarner EFR twins" },
                new[] { "Rotrex C30 supercharger", "HKS GT supercharger", "Kraftwerks Rotrex C38" },
                new[] { "Skunk2 cams", "Tomei Poncam", "Kelford race cams" },
                new[] { "Injen intake", "GReddy Airinx", "Spoon carbon airbox" },
                new[] { "GReddy Supreme SP", "HKS Hi-Power", "Tomei Expreme Ti" },
                new[] { "CP forged pistons", "Manley rods + CP pistons", "HKS built bottom end" },
                new[] { "Hondata / EcuTek tune", "Apexi Power FC", "Haltech Elite pro tune" },
                new[] { "Short-throw shifter", "OS Giken twin-plate", "Quaife sequential" },
                new[] { "Tein springs", "HKS Hipermax coilovers", "Ohlins DFV" },
                new[] { "Yokohama Advan Neova", "Yokohama Advan A052", "Toyo Proxes R888R" },
                new[] { "Project Mu pads", "Spoon calipers", "AP Racing 6-pot" },
                new[] { "Seibon carbon hood", "Bride seats + carbon trunk", "Varis full carbon" } } },
            { "mclaren", new[] {
                new[] { "Pure Turbos Stage 1", "Pure Turbos Stage 2 twins", "Pure Turbos Stage 2+ hybrids" },
                new[] { "Novitec power kit", "Novitec Stage 2 power kit", "Novitec N-Largo power kit" },
                new[] { "Gintani cams", "Gintani Stage 2 cams", "1016 Industries race cams" },
                new[] { "Eventuri carbon intake", "1016 Industries intake", "Novitec intake" },
                new[] { "Akrapovič titanium slip-on", "Capristo valved exhaust", "Novitec Inconel race exhaust" },
                new[] { "Arias forged pistons", "Pankl rods", "Built M840T (Arias + Pankl)" },
                new[] { "Gintani tune", "VR Tuned ECU", "Gintani E85 tune" },
                new[] { "Gintani TCU tune", "Dodson clutch packs", "Dodson Motorsport race box" },
                new[] { "Novitec lowering springs", "KW HAS", "KW Clubsport" },
                new[] { "Pirelli P Zero Corsa", "Pirelli P Zero Trofeo R", "Pirelli race slicks" },
                new[] { "Pagid RSL pads", "McLaren carbon ceramics", "Brembo CCM-R" },
                new[] { "Vorsteiner carbon hood", "1016 Industries carbon aero", "Novitec N-Largo carbon widebody" } } },
            { "muscle", new[] {
                new[] { "On 3 Performance single turbo", "Hellion twin-turbo kit", "Garrett G42 twins" },
                new[] { "Edelbrock E-Force", "ProCharger P-1SC", "Whipple 3.0L" },
                new[] { "Comp Cams", "Texas Speed Stage 2", "Brian Tooley Stage 4" },
                new[] { "K&N cold air intake", "Airaid intake", "Holley Hi-Ram" },
                new[] { "Flowmaster Super 10", "Borla ATAK", "Kooks long tubes + Borla" },
                new[] { "Mahle pistons", "Callies crank + Manley rods", "Dart block (built)" },
                new[] { "HP Tuners", "Holley Terminator X", "Holley Dominator pro tune" },
                new[] { "Hurst short-throw", "Tremec TR-6060", "Tremec T-56 Magnum" },
                new[] { "Eibach springs", "BMR suspension", "Ridetech coilovers" },
                new[] { "Nitto NT555", "Mickey Thompson ET Street", "Hoosier drag radials" },
                new[] { "EBC pads", "Wilwood 6-piston", "Baer Extreme+" },
                new[] { "Anderson Composites hood", "Corbeau seats", "Anderson full carbon" } } },
            { "euro", new[] {
                new[] { "Pure Turbos Stage 1", "Pure Turbos twins", "Garrett GTX twins" },
                new[] { "Vortech supercharger", "ProCharger", "Whipple supercharger" },
                new[] { "Schrick cams", "Cat Cams", "Supertech race cams" },
                new[] { "Eventuri carbon intake", "BMC carbon airbox", "Novitec intake" },
                new[] { "Akrapovič slip-on", "Capristo valved exhaust", "Novitec Inconel" },
                new[] { "Mahle forged pistons", "Pankl rods", "Pankl built bottom end" },
                new[] { "Cobb Accessport", "APR Stage 2", "Litchfield pro tune" },
                new[] { "Gearbox tune", "Quaife LSD", "Holinger sequential" },
                new[] { "Eibach springs", "KW V3", "Ohlins TTX" },
                new[] { "Michelin Pilot Sport 4S", "Pirelli P Zero Trofeo R", "Michelin slicks" },
                new[] { "Pagid pads", "Brembo GT", "Brembo carbon ceramics" },
                new[] { "Vorsteiner carbon hood", "Recaro seats + carbon", "Vorsteiner full carbon" } } },
            { "truck", new[] {
                new[] { "Banks single turbo", "Hellion twin-turbo kit", "BorgWarner S400" },
                new[] { "Whipple supercharger", "ProCharger", "Magnuson TVS2650" },
                new[] { "Comp Cams", "Crane cams", "Brian Tooley cams" },
                new[] { "K&N intake", "S&B cold air intake", "aFe Momentum" },
                new[] { "MagnaFlow", "Borla", "Flowmaster Outlaw" },
                new[] { "Mahle pistons", "Manley rods", "Callies built bottom end" },
                new[] { "SCT tuner", "HP Tuners", "Holley pro tune" },
                new[] { "TCI converter", "Hughes Performance", "Built 10R80" },
                new[] { "Bilstein 5100", "Fox 2.5", "King 3.0 coilovers" },
                new[] { "BFGoodrich KO2", "Nitto Ridge Grappler", "Toyo Open Country M/T" },
                new[] { "Hawk pads", "Wilwood big brakes", "Baer brakes" },
                new[] { "Carbon hood", "Lightweight seats", "Full carbon panels" } } },
            { "generic", new[] {
                new[] { "Garrett GT28 single turbo", "Garrett twin-turbo kit", "Precision 6266" },
                new[] { "Rotrex supercharger", "Vortech V-3", "Whipple supercharger" },
                new[] { "Comp Cams", "Skunk2 cams", "Kelford race cams" },
                new[] { "K&N intake", "Injen intake", "Mishimoto intake" },
                new[] { "MagnaFlow", "Invidia Q300", "HKS Hi-Power" },
                new[] { "JE forged pistons", "Manley rods", "Built bottom end" },
                new[] { "Cobb Accessport", "EcuTek tune", "Pro dyno tune" },
                new[] { "Short-throw shifter", "Exedy clutch", "Quaife LSD" },
                new[] { "Eibach springs", "BC Racing coilovers", "KW V3" },
                new[] { "Michelin Pilot Sport 4S", "Yokohama Advan A052", "Toyo Proxes R888R" },
                new[] { "Hawk pads", "StopTech big brakes", "Brembo GT" },
                new[] { "Seibon carbon hood", "Recaro seats", "Full carbon" } } },
        };

        /// "Hellion twin-turbo kit" for part 0 at stage 2 on a Mustang. Stage 0 is "Stock".
        string PerfProduct(int part, int stage)
        {
            if (stage <= 0) return "Stock";
            string plat = MyCar != null ? Platform(MyCar.Spec.Kit) : "generic";
            if (!PerfBrands.TryGetValue(plat, out var t)) t = PerfBrands["generic"];
            return part < t.Length ? t[part][Mathf.Clamp(stage, 1, 3) - 1] : PerfStage[stage];
        }

        // Body kit makers per platform: aero 1, aero 2, widebody, hood, wing, exhaust, lights, roof.
        static readonly Dictionary<string, string[]> KitBrands = new Dictionary<string, string[]>
        {
            { "ford", new[] { "Ford Performance", "Roush", "Rocket Bunny", "Anderson Composites", "APR", "Borla", "Morimoto", "Roush" } },
            { "subaru", new[] { "STI", "Cobb", "Rocket Bunny", "Seibon", "Voltex", "Invidia", "Morimoto", "STI" } },
            { "nissan", new[] { "Nismo", "Stillen", "Rocket Bunny", "Seibon", "Voltex", "Invidia", "Morimoto", "Nismo" } },
            { "jdm", new[] { "Nismo", "Top Secret", "Liberty Walk", "Seibon", "Voltex", "HKS", "Morimoto", "Top Secret" } },
            { "tuner", new[] { "GReddy", "Varis", "Rocket Bunny", "Seibon", "Voltex", "HKS", "Morimoto", "C-West" } },
            { "mclaren", new[] { "Novitec", "Vorsteiner", "Novitec N-Largo", "Vorsteiner", "1016 Industries", "Akrapovič", "Novitec", "Vorsteiner" } },
            { "muscle", new[] { "APR", "Anderson Composites", "Rocket Bunny", "Anderson Composites", "APR", "Flowmaster", "Morimoto", "APR" } },
            { "euro", new[] { "Vorsteiner", "Novitec", "Liberty Walk", "Vorsteiner", "APR", "Akrapovič", "Morimoto", "Vorsteiner" } },
            { "truck", new[] { "Bushwacker", "Addictive Desert Designs", "Bushwacker", "Anderson Composites", "APR", "MagnaFlow", "Rigid Industries", "Rhino-Rack" } },
            { "generic", new[] { "APR", "Seibon", "Rocket Bunny", "Seibon", "Voltex", "HKS", "Morimoto", "APR" } },
        };

        /// Body kit option name with its maker, e.g. "Roush · Race bumper + canards".
        string KitStyleName(int part, int style)
        {
            string generic = KitParts[part].styles[style];
            if (style == 0) return generic;
            string plat = MyCar != null ? Platform(MyCar.Spec.Kit) : "generic";
            if (!KitBrands.TryGetValue(plat, out var b)) b = KitBrands["generic"];
            string brand;
            switch (part)
            {
                case 0: case 1: case 6: brand = style == 1 ? b[0] : b[1]; break;   // front, skirts, rear
                case 2: brand = style == 1 ? b[1] : b[2]; break;                    // flares, widebody
                case 3: brand = b[3]; break;                                         // hood
                case 4: brand = style == 1 ? b[0] : b[4]; break;                    // ducktail, wings
                case 5: brand = b[5]; break;                                         // exhaust tips
                case 7: brand = b[6]; break;                                         // lights
                case 8: brand = b[0]; break;                                         // stripes
                default: brand = b[7]; break;                                        // roof
            }
            return brand + " · " + generic;
        }

        // ---------- Wheels, calipers, tint ----------

        static readonly (string name, string hex, int cost)[] WheelSets =
        {
            ("Factory wheels", "", 0),
            ("BBS FI-R · gold", "#C9A13B", 7200),
            ("Volk TE37 · bronze", "#8C6A3C", 4200),
            ("HRE P101 · brushed", "#C8CBD0", 7500),
            ("Vossen HF-5 · gloss black", "#16171B", 3400),
            ("Work Meister S1 · white", "#EDEDED", 4800),
            ("Enkei RPF1 · silver", "#B5B9BF", 1800),
            ("Forgeline GS1R · gunmetal", "#3A3C42", 5600),
            ("Rays Gram Lights 57DR · blue", "#2B5BD7", 2600),
            // Real modeled designs (RimDesigns in LifeCustom, same order). Add at the end.
            ("Volk CE28 · bronze", "#8C6A3C", 4600),
            ("Torq Thrust · polished", "#C8CBD0", 1900),
            ("HRE Turbofan · silver", "#B5B9BF", 8200),
            ("Dayton wires · chrome", "#E4E6EA", 5200),
            ("BBS E88 centerlock · gold", "#C9A13B", 9800),
            ("Porsche phone dials · silver", "#C8CBD0", 2400),
            ("Advan GT · black", "#1A1B1F", 5400),
        };
        static readonly (string name, string hex)[] CaliperColors =
        {
            ("Factory", ""), ("Brembo red", "#C41E1A"), ("Brembo yellow", "#F2C14E"), ("Brembo blue", "#1F5FD6"),
            ("Brembo black", "#16171B"), ("AP Racing silver", "#C8CBD0"), ("Akebono gold", "#C9A13B"), ("Wilwood orange", "#F06A1A"),
        };
        static readonly string[] TintNames = { "Factory glass", "LLumar 35%", "LLumar 20%", "LLumar 5% limo" };

        /// Wheels, calipers and tint on your car (Blender cars only: they have named rim, caliper and glass parts).
        void ApplyStyle(Car c)
        {
            if (c == null || !BlenderCar.Is(c.Spec.Kit)) return;
            Color? rim = null, cal = null;
            int w = Mathf.Clamp(Save.carRim, 0, WheelSets.Length - 1), k = Mathf.Clamp(Save.carCaliper, 0, CaliperColors.Length - 1);
            if (w > 0) rim = Shapes.Hex(WheelSets[w].hex);
            if (Look0.wheelColor > 0) rim = Shapes.Hex(Pick(WheelTones, Look0.wheelColor).hex);
            if (k > 0) cal = Shapes.Hex(CaliperColors[k].hex);
            BlenderCar.SetStyle(c.Body.gameObject, rim, cal, Mathf.Clamp(Save.carTint, 0, 3));
        }

        /// Turbo and supercharger kits you can hear.
        void ApplyEngineMods(Car c)
        {
            if (c == null) return;
            EnsurePerf();
            c.EngineMods(new EngineParts
            {
                Turbo = PerfLevel(0), Super = PerfLevel(1), Cam = PerfLevel(2), Intake = PerfLevel(3), Exhaust = PerfLevel(4),
                ExhaustName = PerfProduct(4, PerfLevel(4)), Tips = Save.kit != null && Save.kit.Length > 5 ? Save.kit[5] : 0,
            });
        }

        void OpenStyle()
        {
            Hud.CloseModal();
            var items = new List<(string, string, bool, Action)>();
            string far = CarAtBay ? null : "Drive your car here first";
            bool own = MyCar != null && BlenderCar.Is(MyCar.Spec.Kit);
            string no = own ? null : "Not for this car";
            items.Add(("Wheels", far ?? no ?? WheelSets[Mathf.Clamp(Save.carRim, 0, WheelSets.Length - 1)].name, far == null && own, OpenWheels));
            items.Add(("Brake calipers", far ?? no ?? CaliperColors[Mathf.Clamp(Save.carCaliper, 0, CaliperColors.Length - 1)].name, far == null && own, OpenCalipers));
            items.Add(("Window tint", far ?? no ?? TintNames[Mathf.Clamp(Save.carTint, 0, 3)], far == null && own, OpenTint));
            Tiles("Wheels, brakes & tint  ·  " + MyCar.Spec.Full, items, 3);
        }

        void OpenWheels()
        {
            Hud.CloseModal();
            var items = new List<(string, string, bool, Action)>();
            for (int i = 0; i < WheelSets.Length; i++)
            {
                int idx = i, cost = Shop(WheelSets[i].cost);
                bool on = Save.carRim == i;
                items.Add((WheelSets[i].name, on ? "Installed" : cost == 0 ? "Free" : "$" + cost.ToString("N0"), !on && CanBuy(Save, cost), () =>
                {
                    if (cost > 0) PayBusiness(cost, "Wheels");
                    Save.carRim = idx;
                    ApplyStyle(MyCar);
                    Burst(MyCar.transform.position + Vector3.up * 1.0f, Hud.Gold);
                    Sfx("impactTin_medium_001", 0.5f);
                    if (idx > 0) Toast(WheelSets[idx].name.Split('·')[0].Trim() + " wheels mounted and balanced.");
                    OpenWheels();
                }));
            }
            Tiles("Wheels  ·  " + MyCar.Spec.Full, items, 3);
        }

        void OpenCalipers()
        {
            Hud.CloseModal();
            var items = new List<(string, string, bool, Action)>();
            int cost = Shop(650);
            for (int i = 0; i < CaliperColors.Length; i++)
            {
                int idx = i;
                bool on = Save.carCaliper == i;
                int c = i == 0 ? 0 : cost;
                items.Add((CaliperColors[i].name, on ? "Current" : c == 0 ? "Free" : "$" + c.ToString("N0"), !on && CanBuy(Save, c), () =>
                {
                    if (c > 0) PayBusiness(c, "Calipers");
                    Save.carCaliper = idx;
                    ApplyStyle(MyCar);
                    OpenCalipers();
                }));
            }
            Tiles("Brake calipers", items, 4);
        }

        void OpenTint()
        {
            Hud.CloseModal();
            var items = new List<(string, string, bool, Action)>();
            int[] cost = { 0, Shop(250), Shop(300), Shop(350) };
            for (int i = 0; i < TintNames.Length; i++)
            {
                int idx = i;
                bool on = Save.carTint == i;
                items.Add((TintNames[i], on ? "Current" : cost[i] == 0 ? "Free" : "$" + cost[i], !on && CanBuy(Save, cost[i]), () =>
                {
                    if (cost[idx] > 0) PayBusiness(cost[idx], "Tint");
                    Save.carTint = idx;
                    ApplyStyle(MyCar);
                    OpenTint();
                }));
            }
            Tiles("Window tint", items, 2);
        }

        // ---------- Screenshot tour: the service garage door and the drive-in menu ----------

        System.Collections.IEnumerator ServiceBayShots(Func<string, float, System.Collections.IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.minute = 13 * 60;
            Save.money = 120000;
            SaveCar();
            UnblockCar();
            int idx = Array.FindIndex(Car.Lineup, m => m.Kit == "bl-mustang");
            if (idx >= 0) Save.car = idx;
            Save.carClaimed = true;
            Save.carPaint = ""; Save.carGlow = ""; Save.carRim = 4; Save.carCaliper = 3; Save.carTint = 2;
            Save.kit = new int[KitParts.Length];
            RebuildCar();
            EnterCar();
            // Coming down Auto Row toward the shop: door shut while you're far off.
            MyCar.transform.SetPositionAndRotation(new Vector3(102f, 0, -25.3f), Quaternion.Euler(0, 90, 0));
            MyCar.Stop();
            Cam(BayDoorAt + new Vector3(-3f, 1.4f, 0), 70, 12, 13f);
            yield return snap("340-bay-door-shut", 2.5f);
            // Pulling up: it rolls up.
            MyCar.transform.SetPositionAndRotation(new Vector3(111.5f, 0, -25.3f), Quaternion.Euler(0, 90, 0));
            MyCar.Stop();
            Cam(BayDoorAt + new Vector3(-3f, 1.4f, 0), 70, 12, 13f);
            yield return snap("341-bay-door-rolling", 0.7f);
            yield return snap("342-bay-door-up", 2.2f);
            // Drive in and stop: Customize pops up for this car.
            bayFromOutside = true; bayPopped = false;
            MyCar.transform.SetPositionAndRotation(new Vector3(121.3f, 0, -25.3f), Quaternion.Euler(0, 90, 0));
            MyCar.Stop();
            Cam(BayAt + new Vector3(0, 1f, 0), 60, 14, 9f);
            yield return snap("343-bay-drive-in-menu", 2.2f);
            // The graphic shop: performance parts with the camera on the engine bay.
            if (ShopOpen)
            {
                ShopPickGroup(3);
                yield return snap("344-shop-performance", 1.6f);
                ShopPickSlot(1);
                yield return snap("345-shop-supercharger", 1.4f);
                ShopPickGroup(1);
                yield return snap("346-shop-wheels", 1.8f);
                shopCards.Show(Owned(() => CurSlot.Cards()), 2);
                ShopFocus(2);
                yield return snap("347-shop-wheel-preview", 1.4f);
                ShopPickGroup(2);
                ShopPickSlot(4);
                shopCards.Show(Owned(() => CurSlot.Cards()), 4); ShopFocus(4); shopCards.RefreshButton();
                yield return snap("348-shop-spoiler", 1.8f);
                ShopPickSlot(2);
                shopCards.Show(Owned(() => CurSlot.Cards()), 2); ShopFocus(2); shopCards.RefreshButton();
                yield return snap("351-shop-widebody", 1.8f);
                ShopPickGroup(0);
                ShopFocus(3);
                yield return snap("349-shop-paint", 1.6f);
            }
            Hud.CloseModal();
            yield return snap("350-shop-closed", 1.2f);
            // Every part shows on the car: twin turbos + blower through the hood, quad tips, big brakes, bottles.
            EnsurePerf();
            Save.carParts[0] = 2; Save.carParts[1] = 3; Save.carParts[3] = 1; Save.carParts[4] = 3; Save.carParts[10] = 2; Save.carParts[11] = 1; Save.nitrous = 2;
            MyCar.Spec = MySpec(); ApplyMods(MyCar);
            var at = MyCar.transform.position;
            Dash.Show(false); HideBayWalls(true);
            Cam(at + MyCar.transform.forward * 1.2f + Vector3.up * 0.9f, MyCar.transform.eulerAngles.y + 180, 50, 3.6f);
            yield return snap("352-visible-twin-turbo-blower", 1.5f);
            Cam(at - MyCar.transform.forward * 1.8f + Vector3.up * 0.4f, MyCar.transform.eulerAngles.y + 20, 12, 4f);
            yield return snap("353-visible-exhaust-rear", 1.0f);
            // Driving screen with NOS showing: nothing overlaps.
            HideBayWalls(false);
            Dash.ShowNitro(true);
            Rig.Mode = CameraRig.View.Chase; Rig.FollowTarget = null; Rig.Walker = MyCar.transform; Rig.Yaw = 0; Rig.LookPitch = 14; Rig.Snap();
            Dash.Show(true);
            yield return snap("354-drive-hud-nos", 1.5f);
            ExitCar();
        }
    }
}
