using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The rest of the customize screen: paint finishes, wraps, roof and hood, lights, real wheel
    /// designs with their own color, size and tires, stance, cabin, plate, tire smoke, horn and
    /// engine swaps. All of it is picture cards in the auto shop, and all of it shows on the car.
    public partial class Life
    {
        /// Which modeled rim each wheel set in the shop bolts on (null: the car's own).
        static readonly string[] RimDesigns = { null, "bbs", "te37", "ten", "five", "meister", "rpf1", "split5", "star", "ce28", "torq", "turbine", "wire", "centerlock", "phonedial", "blade" };

        static readonly (string name, string sub, float smooth, float metal, int flip, int cost)[] Finishes =
        {
            ("Factory gloss", "Stock", 0.82f, 0.55f, 0, 0), ("Deep gloss", "Three coats of clear", 0.95f, 0.1f, 0, 900), ("Metallic flake", "House of Kolor", 0.86f, 0.85f, 0, 1200),
            ("Pearl", "Glows lighter at an angle", 0.92f, 0.35f, 1, 1800), ("Candy", "Deep and wet", 0.97f, 0.92f, 0, 2200), ("Satin", "3M film", 0.52f, 0.35f, 0, 1400),
            ("Matte", "3M film", 0.12f, 0f, 0, 1400), ("Brushed metal", "Avery film", 0.6f, 1f, 0, 1900), ("Chrome", "Mirror wrap", 0.98f, 1f, 0, 3500),
            ("Color shift", "Two-tone flip", 0.93f, 0.6f, 2, 4200), ("Chameleon", "Full rainbow flip", 0.95f, 0.65f, 3, 5500),
        };
        static readonly (string name, string hex)[] Tones =
        {
            ("White", "#F2F2F2"), ("Black", "#101114"), ("Red", "#D21F26"), ("Orange", "#F06A1A"), ("Gold", "#D6A435"), ("Yellow", "#F7D21E"), ("Lime", "#8CE02B"), ("Teal", "#19C2B0"),
            ("Sky blue", "#57B8F2"), ("Royal blue", "#1F4FD6"), ("Purple", "#7B2FD0"), ("Hot pink", "#F2379A"), ("Silver", "#B9BEC6"), ("Bronze", "#8C6A3C"),
        };
        static readonly (string name, string hex)[] Tops = { ("Body color", ""), ("Carbon fiber", "carbon"), ("Gloss black", "#0D0E10"), ("White", "#F2F2F2"), ("Red", "#C41E1A"), ("Silver", "#B9BEC6"), ("Gold", "#D6A435"), ("Royal blue", "#1F4FD6") };
        static readonly (string name, string hex)[] HeadTones = { ("Factory", ""), ("Ice white", "#E8F4FF"), ("Yellow", "#FFD21E"), ("Ice blue", "#5CB8FF"), ("Purple", "#A66BFF"), ("Red", "#FF3A2E"), ("Green", "#4DFF7A"), ("Pink", "#FF5FB0") };
        static readonly string[] TailLooks = { "Factory red", "Light smoke", "Blackout" };
        static readonly string[] GlowModes = { "Steady", "Breathing", "Strobe", "Rainbow" };
        static readonly (string name, string hex)[] WheelTones =
        {
            ("As made", ""), ("Gloss black", "#121317"), ("Silver", "#B9BDC4"), ("Chrome", "#F2F4F7"), ("White", "#F2F2F2"), ("Gold", "#C9A13B"), ("Bronze", "#8C6A3C"), ("Gunmetal", "#3F4249"),
            ("Red", "#C41E1A"), ("Blue", "#2B5BD7"), ("Orange", "#F06A1A"), ("Lime", "#8CE02B"), ("Pink", "#F2379A"), ("Purple", "#7B2FD0"), ("Teal", "#19C2B0"),
        };
        static readonly string[] WheelSizes = { "Factory size", "Plus one", "Plus two" };
        static readonly (string name, string sub, string ink, string hex, int cost)[] TireLooks =
        {
            ("Plain", "Stock", "", "", 0), ("BFGoodrich", "Raised white letters", "bfg", "#F2F2F2", 350), ("Michelin", "White letters", "michelin", "#F2F2F2", 350), ("Toyo Tires", "White letters", "toyo", "#F2F2F2", 350),
            ("Yokohama", "Yellow letters", "yokohama", "#F7D21E", 380), ("Pirelli", "Red letters", "pirelli", "#E3242B", 420), ("Goodyear", "Yellow letters", "goodyear", "#F7D21E", 380),
            ("Whitewall", "Classic wide", "wide", "#F2F0EA", 300), ("Redline", "Muscle era", "thin", "#E3242B", 300), ("White pinstripe", "Thin line", "thin", "#F2F2F2", 260),
        };
        static readonly (string name, string sub, float m)[] Spacers = { ("Factory", "Tucked in", 0), ("15 mm spacers", "H&R", 0.015f), ("30 mm spacers", "Flush", 0.03f), ("50 mm spacers", "Poke", 0.05f) };
        static readonly (string name, string sub, float m, int cost)[] Heights = { ("Factory", "Stock", 0, 0), ("Lowered", "Eibach springs", -0.025f, 700), ("Low", "KW coilovers", -0.045f, 1800), ("Slammed", "Air Lift bags", -0.07f, 3400), ("Lifted", "Rally springs", 0.06f, 1200), ("Sky high", "Off-road lift", 0.13f, 2600) };
        static readonly (string name, string sub, float deg)[] Cambers = { ("Factory", "0 degrees", 0), ("Street", "3 degrees", 3), ("Track", "6 degrees", 6), ("Stance", "10 degrees", 10), ("Oni", "17 degrees", 17) };
        static readonly (string name, string sub, string seat, string trim, int cost)[] SeatLooks =
        {
            ("Factory", "Stock", "", "", 0), ("Red leather", "Recaro", "#B3221E", "#17171A", 1800), ("Tan leather", "Hand stitched", "#B98A58", "#5E3F24", 2200), ("White leather", "Hand stitched", "#EDE9E1", "#B9BEC6", 2200),
            ("Blue suede", "Sparco", "#1F4FD6", "#E9E9EC", 1900), ("Black and gold", "Bride", "#151518", "#D6A435", 2400), ("Orange", "Recaro", "#F06A1A", "#17171A", 1800), ("Purple", "Bride", "#6B2FB8", "#F2379A", 2000), ("Lime", "Sparco", "#7ED321", "#151518", 1900),
        };
        static readonly (string name, string hex)[] SmokeTones = { ("Plain", ""), ("Red", "#E8322B"), ("Blue", "#3A7BFF"), ("Pink", "#FF6FB5"), ("Purple", "#9B5CFF"), ("Green", "#4DDB6A"), ("Orange", "#FF8A2B"), ("Gold", "#F2C14E"), ("Black", "#1A1A1E") };
        static readonly (string name, string sub, int cost)[] Horns = { ("Factory", "Stock", 0), ("Euro twin tone", "Hella Supertone", 180), ("Air horn", "Truck pair", 350), ("Train horn", "Nathan K5", 900), ("La Cucaracha", "Five trumpets", 450), ("Old-time ahooga", "Klaxon", 300) };
        static readonly (string name, string sub, string id, float accel, float top, int cost, int hp, int torque)[] Engines =
        {
            ("Factory engine", "Stock", "", 0, 0, 0, 0, 0), ("Toyota 2JZ-GTE", "Twin-turbo six", "i6", 14.2f, 40.5f, 18000, 320, 315), ("Nissan RB26DETT", "Twin-turbo six", "i6", 14.4f, 40, 21000, 320, 289), ("Mazda 13B-REW", "Twin-turbo rotary", "rotary", 13.4f, 39, 12000, 276, 231),
            ("Nissan SR20DET", "Turbo four", "sr20", 12.6f, 37, 8000, 247, 203), ("Honda F20C", "9,000 rpm four", "f20", 12.0f, 36, 7000, 240, 153), ("Ford Coyote 5.0", "Quad-cam V8", "coyote", 14.0f, 40, 15000, 460, 420), ("Chevrolet LS7", "7.0 liter V8", "v8", 14.8f, 41, 19000, 505, 470),
            ("Dodge Hellcat HEMI", "Supercharged V8", "hellcat", 16.6f, 42, 32000, 717, 656), ("Dodge Viper V10", "8.4 liter V10", "v10", 15.6f, 42.5f, 36000, 645, 600), ("Ferrari F140 V12", "6.5 liter V12", "v12", 16.4f, 45, 90000, 789, 530), ("Bugatti W16", "Quad-turbo W16", "w16", 18.2f, 48, 240000, 1479, 1180),
        };

        static T Pick<T>(T[] list, int i) => list[Mathf.Clamp(i, 0, list.Length - 1)];
        CarLook Look0 { get { if (Save.carLook == null) Save.carLook = new CarLook(); return Save.carLook; } }

        /// An engine swap gives a car most of that engine's speed. It never makes a faster car slower.
        void SwapNumbers(ref float accel, ref float top)
        {
            var e = Pick(Engines, Look0.engine);
            if (e.id == "") return;
            accel = Mathf.Max(accel, Mathf.Lerp(accel, e.accel, 0.7f)); top = Mathf.Max(top, Mathf.Lerp(top, e.top, 0.7f));
        }
        string SwapEngine(Car.Model m) { var e = Pick(Engines, Look0.engine); return e.id == "" ? m.Engine ?? m.Kit : e.id; }

        // ---------- Onto the car ----------

        /// Stance, wheels and tires. Goes first, so kits and engine parts are fitted to the lowered body.
        void ApplyLookShape(Car c)
        {
            if (c == null || !BlenderCar.Is(c.Spec.Kit) || c.Wheels.Count == 0) return;
            var k = Look0;
            string rim = Pick(RimDesigns, Save.carRim);
            bool stock = rim == null && k.height + k.camber + k.spacer + k.wheelSize + k.letters == 0;
            if (stock && c.GetComponent<CarDress>() == null) return;
            var t = Pick(TireLooks, k.letters);
            CarDress.On(c).Shape(Pick(Heights, k.height).m, Pick(Cambers, k.camber).deg, Pick(Spacers, k.spacer).m, rim, 1 + Mathf.Clamp(k.wheelSize, 0, 2) * 0.08f, t.ink, t.hex == "" ? Color.white : Shapes.Hex(t.hex));
        }

        /// Paint, wrap, lights, cabin, plate, smoke and sounds. Goes last.
        void ApplyLookPaint(Car c)
        {
            if (c == null) return;
            var k = Look0;
            c.SetEngine(SwapEngine(c.Spec));
            c.SmokeTint = k.smoke > 0 ? WithAlpha(Shapes.Hex(Pick(SmokeTones, k.smoke).hex), 0.62f) : (Color?)null;
            c.SetHorn(HornClip(k.horn));
            if (!BlenderCar.Is(c.Spec.Kit)) return;
            if (k.head + k.tail > 0 || c.LampsStyled) c.SetLampStyle(k.head > 0 ? Shapes.Hex(Pick(HeadTones, k.head).hex) : (Color?)null, Mathf.Clamp(k.tail, 0, 2) * 0.5f);
            var tube = BlenderCar.Part(c.Body, "Kit_Neon");
            var fx = c.GetComponent<GlowFx>();
            if (fx != null || (k.glowMode > 0 && !string.IsNullOrEmpty(Save.carGlow)))
            {
                if (fx == null) fx = c.gameObject.AddComponent<GlowFx>();
                bool on = !string.IsNullOrEmpty(Save.carGlow);
                fx.Begin(on ? k.glowMode : 0, on ? Shapes.Hex(Save.carGlow) : Color.black, tube != null ? tube.GetComponent<Renderer>() : null, freshGlow);
            }
            bool plain = k.finish + k.livery + k.roof + k.hood + k.seats == 0 && string.IsNullOrEmpty(k.plate);
            if (plain && c.GetComponent<CarDress>() == null) return;
            var d = CarDress.On(c);
            var f = Pick(Finishes, k.finish);
            Color paint = Shapes.Hex(!string.IsNullOrEmpty(Save.carPaint) ? Save.carPaint : string.IsNullOrEmpty(c.Spec.Paint) ? "#888888" : c.Spec.Paint);
            if (k.finish == 4) { Color.RGBToHSV(paint, out float h, out float s, out float v); paint = Color.HSVToRGB(h, Mathf.Min(1, s * 1.25f), v * 0.8f); }
            else if (k.finish == 8) paint = Color.Lerp(paint, Color.white, 0.35f);
            string roof = Pick(Tops, k.roof).hex, hood = Pick(Tops, k.hood).hex;
            d.Paint(new CarDress.PaintJob
            {
                Paint = paint, Second = LiveryTone(k), Smooth = f.smooth, Metal = f.metal, Flip = f.flip, Livery = Mathf.Clamp(k.livery, 0, Livery.Names.Length - 1), Number = k.number ?? "",
                RoofOn = roof != "", RoofCarbon = roof == "carbon", Roof = roof == "" || roof == "carbon" ? Color.black : Shapes.Hex(roof),
                HoodOn = hood != "", HoodCarbon = hood == "carbon", Hood = hood == "" || hood == "carbon" ? Color.black : Shapes.Hex(hood),
            });
            var seat = Pick(SeatLooks, k.seats);
            d.Seats(seat.seat == "" ? (Color?)null : Shapes.Hex(seat.seat), seat.trim == "" ? (Color?)null : Shapes.Hex(seat.trim));
            d.Plate(k.plate);
        }
        Light freshGlow;      // the underglow lamp ApplyMods just made
        static Color WithAlpha(Color c, float a) { c.a = a; return c; }
        static Color LiveryTone(CarLook k) => Shapes.Hex(Pick(Tones, k.liveryColor).hex);

        // ---------- Horns ----------

        static readonly AudioClip[] hornClips = new AudioClip[6];
        static AudioClip HornClip(int i)
        {
            if (i <= 0 || i >= hornClips.Length) return null;
            if (hornClips[i] != null) return hornClips[i];
            hornClips[i] = CarSound.Clip("horn_" + i);      // a real one, where there is a recording
            if (hornClips[i] != null) return hornClips[i];
            // Each horn is a list of notes: start, length, pitches.
            (float at, float len, float[] hz)[] notes;
            float bright = 0.55f;
            switch (i)
            {
                case 1: notes = new[] { (0f, 0.32f, new[] { 415f, 522f }), (0.34f, 0.4f, new[] { 494f, 622f }) }; break;
                case 2: notes = new[] { (0f, 1.0f, new[] { 150f, 180f }) }; bright = 0.78f; break;
                case 3: notes = new[] { (0f, 1.9f, new[] { 311f, 370f, 415f, 494f, 622f }) }; bright = 0.72f; break;
                case 4:
                {
                    var l = new List<(float, float, float[])>(); float t = 0;
                    foreach (var (hz, beats) in new[] { (262f, 1f), (262f, 1f), (262f, 1f), (349f, 2.4f), (440f, 1.6f), (262f, 1f), (262f, 1f), (262f, 1f), (349f, 2.4f), (440f, 2.6f) }) { l.Add((t, beats * 0.12f * 0.88f, new[] { hz * 1.5f })); t += beats * 0.12f; }
                    notes = l.ToArray(); break;
                }
                default: notes = new[] { (0f, 0.95f, new[] { -1f }) }; bright = 0.8f; break;     // the ahooga slides, worked out below
            }
            const int Rate = 22050;
            float total = 0; foreach (var n in notes) total = Mathf.Max(total, n.at + n.len);
            var data = new float[(int)((total + 0.05f) * Rate)];
            foreach (var n in notes)
                foreach (float hz in n.hz)
                {
                    float phase = 0;
                    int from = (int)(n.at * Rate), count = (int)(n.len * Rate);
                    for (int s = 0; s < count && from + s < data.Length; s++)
                    {
                        float k = s / (float)count, f = hz > 0 ? hz : k < 0.42f ? Mathf.Lerp(190, 420, k / 0.42f) : Mathf.Lerp(560, 230, (k - 0.42f) / 0.58f);
                        phase += f / Rate;
                        float v = 0, g = 1;
                        for (int h = 1; h <= 7; h++) { v += Mathf.Sin(phase * h * 2 * Mathf.PI) * g; g *= bright; }
                        float env = Mathf.Min(1, s / 180f) * Mathf.Min(1, (count - s) / 500f);
                        data[from + s] += v * env;
                    }
                }
            float peak = 0.01f; foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            for (int s = 0; s < data.Length; s++) data[s] *= 0.8f / peak;
            var clip = AudioClip.Create("Horn " + i, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return hornClips[i] = clip;
        }

        // ---------- The cards ----------

        struct LookCard { public string Name, Sub, Art; public Color? Swatch, Tint; public Sprite Pic; public int Cost; }

        /// One row of choices: a card for each, paid once, previewed on the car as you swipe.
        ShopSlot LookSlot(string name, string art, ShopView view, Func<LookCard[]> cards, Func<CarLook, int> get, Action<CarLook, int> set, Action<int> preview = null)
        {
            return new ShopSlot
            {
                Name = name, Art = art, View = view,
                Current = () => Mathf.Max(0, get(Look0)),
                Cards = () =>
                {
                    var l = new List<PartCarousel.Card>(); int cur = get(Look0), i = 0;
                    foreach (var o in cards())
                    {
                        var c = Card(o.Name, o.Sub, o.Pic != null ? o.Pic : o.Swatch.HasValue ? null : PartArt.Get(o.Art ?? art), o.Swatch, i == cur, o.Cost <= 0 ? "Free" : Cash(Shop(o.Cost)));
                        if (o.Tint.HasValue) c.ArtTint = o.Tint.Value;
                        l.Add(c); i++;
                    }
                    return l;
                },
                Button = i => Btn(i, get(Look0), Shop(Pick(cards(), i).Cost), name),
                Press = i => { int cost = Shop(Pick(cards(), i).Cost); if (cost > 0) PayBusiness(cost, name); set(Look0, i); Sfx("shop_wrench", 0.5f); },
                Preview = i => { set(Look0, i); preview?.Invoke(i); },
            };
        }

        static LookCard[] Swatches((string name, string hex)[] list, string sub, int cost, string firstArt = null)
        {
            var l = new LookCard[list.Length];
            for (int i = 0; i < l.Length; i++)
                l[i] = list[i].hex == "" ? new LookCard { Name = list[i].name, Sub = "Stock", Art = firstArt }
                    : list[i].hex == "carbon" ? new LookCard { Name = list[i].name, Sub = "Seibon", Pic = Livery.Swatch(11, Color.black, Color.black, ""), Cost = cost * 2 }
                    : new LookCard { Name = list[i].name, Sub = sub, Swatch = Shapes.Hex(list[i].hex), Cost = cost };
            return l;
        }

        Color PaintNow() => Shapes.Hex(!string.IsNullOrEmpty(Save.carPaint) ? Save.carPaint : string.IsNullOrEmpty(MyCar.Spec.Paint) ? "#888888" : MyCar.Spec.Paint);

        void AddPaintSlots(List<ShopSlot> look)
        {
            if (!BlenderCar.Is(MyCar.Spec.Kit)) return;
            look.Insert(1, LookSlot("Finish", "finish", ShopView.Whole, () => Array.ConvertAll(Finishes, f => new LookCard { Name = f.name, Sub = f.sub, Pic = FinishArt(f.smooth, f.metal, f.flip), Cost = f.cost }), k => k.finish, (k, i) => k.finish = i));
            look.Insert(2, LookSlot("Wrap", "livery", ShopView.Side, () =>
            {
                var l = new LookCard[Livery.Names.Length];
                for (int i = 0; i < l.Length; i++) l[i] = new LookCard { Name = Livery.Names[i], Sub = i == 0 ? "Bare paint" : "Printed wrap", Pic = Livery.Swatch(i, PaintNow(), LiveryTone(Look0), Look0.number ?? ""), Cost = Livery.Cost[i] };
                return l;
            }, k => k.livery, (k, i) => k.livery = i));
            look.Insert(3, LookSlot("Wrap color", "paint", ShopView.Side, () =>
            {
                var l = new LookCard[Tones.Length];
                for (int i = 0; i < l.Length; i++) l[i] = new LookCard { Name = Tones[i].name, Sub = "Second color", Pic = Look0.livery > 0 ? Livery.Swatch(Look0.livery, PaintNow(), Shapes.Hex(Tones[i].hex), Look0.number ?? "") : null, Swatch = Look0.livery > 0 ? (Color?)null : Shapes.Hex(Tones[i].hex), Cost = 250 };
                return l;
            }, k => k.liveryColor, (k, i) => k.liveryColor = i));
            look.Insert(4, NumberSlot());
            if (CarDress.On(MyCar).HasRoof) look.Insert(5, LookSlot("Roof", "k_roof0", ShopView.Top, () => Swatches(Tops, "Roof wrap", 500), k => k.roof, (k, i) => k.roof = i));
            look.Add(LookSlot("Hood", "k_hood0", ShopView.Top, () => Swatches(Tops, "Hood wrap", 450), k => k.hood, (k, i) => k.hood = i));
            look.Add(LookSlot("Headlights", "headlight", ShopView.Front, () => Swatches(HeadTones, "HID bulbs", 320, "headlight"), k => k.head, (k, i) => k.head = i, i => MyCar.SetLights(true)));
            look.Add(LookSlot("Tail lights", "taillight", ShopView.Rear, () => new[] { new LookCard { Name = TailLooks[0], Sub = "Stock" }, new LookCard { Name = TailLooks[1], Sub = "Lamin-X film", Tint = new Color(0.62f, 0.62f, 0.62f), Cost = 180 }, new LookCard { Name = TailLooks[2], Sub = "Lamin-X film", Tint = new Color(0.32f, 0.32f, 0.32f), Cost = 260 } }, k => k.tail, (k, i) => k.tail = i));
            look.Add(LookSlot("Glow effect", "underglow", ShopView.Side, () => Array.ConvertAll(GlowModes, g => new LookCard { Name = g, Sub = string.IsNullOrEmpty(Save.carGlow) ? "Needs underglow" : "LED controller", Cost = g == "Steady" ? 0 : 280 }), k => k.glowMode, (k, i) => k.glowMode = i));
        }

        void AddWheelSlots(List<ShopSlot> wheels)
        {
            if (!BlenderCar.Is(MyCar.Spec.Kit)) return;
            string Art() => Pick(WheelArt, Save.carRim);
            wheels.Insert(1, LookSlot("Wheel color", "w_ce28", ShopView.Wheel, () => Array.ConvertAll(WheelTones, w => w.hex == "" ? new LookCard { Name = w.name, Sub = "Stock", Art = Art() } : new LookCard { Name = w.name, Sub = "Powder coat", Swatch = Shapes.Hex(w.hex), Cost = 420 }), k => k.wheelColor, (k, i) => k.wheelColor = i));
            wheels.Insert(2, LookSlot("Wheel size", "w_torq", ShopView.Wheel, () => new[] { new LookCard { Name = WheelSizes[0], Sub = "Stock", Art = Art() }, new LookCard { Name = WheelSizes[1], Sub = "Bigger wheel, thinner tire", Art = Art(), Cost = 900 }, new LookCard { Name = WheelSizes[2], Sub = "Rubber-band tires", Art = Art(), Cost = 1700 } }, k => k.wheelSize, (k, i) => k.wheelSize = i));
            wheels.Insert(3, LookSlot("Tire letters", "tires", ShopView.Wheel, () => Array.ConvertAll(TireLooks, t => new LookCard { Name = t.name, Sub = t.sub, Art = "tires", Tint = t.hex == "" ? (Color?)null : Color.Lerp(Color.white, Shapes.Hex(t.hex), 0.7f), Cost = t.cost }), k => k.letters, (k, i) => k.letters = i));
            wheels.Insert(4, LookSlot("Spacers", "spacer", ShopView.Rear, () => Array.ConvertAll(Spacers, s => new LookCard { Name = s.name, Sub = s.sub, Cost = s.m > 0 ? 180 + (int)(s.m * 4000) : 0 }), k => k.spacer, (k, i) => k.spacer = i));
        }

        List<ShopSlot> StanceSlots()
        {
            var l = new List<ShopSlot>();
            if (BlenderCar.Is(MyCar.Spec.Kit))
            {
                l.Add(LookSlot("Ride height", "suspension", ShopView.Side, () => Array.ConvertAll(Heights, h => new LookCard { Name = h.name, Sub = h.sub, Cost = h.cost }), k => k.height, (k, i) => k.height = i));
                l.Add(LookSlot("Wheel lean", "camber", ShopView.Front, () => Array.ConvertAll(Cambers, c => new LookCard { Name = c.name, Sub = c.sub, Cost = (int)c.deg * 90 }), k => k.camber, (k, i) => k.camber = i));
                l.Add(LookSlot("Seats", "seat", ShopView.Top, () => Array.ConvertAll(SeatLooks, s => new LookCard { Name = s.name, Sub = s.sub, Tint = s.seat == "" ? new Color(0.45f, 0.45f, 0.5f) : (Color?)null, Swatch = s.seat == "" ? (Color?)null : Shapes.Hex(s.seat), Cost = s.cost }), k => k.seats, (k, i) => k.seats = i));
                if (CarDress.On(MyCar).HasPlate) l.Add(PlateSlot());
            }
            l.Add(LookSlot("Tire smoke", "smoke", ShopView.Rear, () => Swatches(SmokeTones, "Colored compound", 380, "smoke"), k => k.smoke, (k, i) => k.smoke = i));
            l.Add(LookSlot("Horn", "horn", ShopView.Front, () => Array.ConvertAll(Horns, h => new LookCard { Name = h.name, Sub = h.sub, Cost = h.cost }), k => k.horn, (k, i) => k.horn = i, i => { MyCar.SetHorn(HornClip(i)); MyCar.Honk(); }));
            l.Add(EngineSlot());
            return l;
        }

        ShopSlot EngineSlot()
        {
            var s = LookSlot("Engine swap", "engine", ShopView.Engine, () =>
            {
                int keep = Look0.engine, now = Horsepower(MySpec()); var l = new LookCard[Engines.Length];
                for (int i = 0; i < l.Length; i++) { Look0.engine = i; int dhp = Horsepower(MySpec()) - now; l[i] = new LookCard { Name = Engines[i].name, Sub = i == keep ? Engines[i].sub : Engines[i].sub + "  ·  " + (dhp >= 0 ? "+" : "") + dhp + " hp", Art = i == 0 ? "internals" : "engine", Cost = Engines[i].cost }; }
                Look0.engine = keep;
                return l;
            }, k => k.engine, (k, i) => k.engine = i);
            var buy = s.Press;
            s.Press = i => { buy(i); MyCar.SetEngine(SwapEngine(MyCar.Spec)); MyCar.RevUp(); };
            return s;
        }

        static readonly string[] Numbers = { "", "1", "7", "23", "46", "69", "77", "88", "99" };
        ShopSlot NumberSlot() => TextSlot("Race number", "number", ShopView.Side, Numbers, "Type a number", 2, true, k => k.number, (k, v) => { k.number = v; if (k.livery != 5 && k.livery != 6 && v != "") k.livery = 5; }, 150);
        static readonly string[] Plates = { "", "FAST 1", "BOOSTED", "DRIFT K", "V8 LIFE", "JDM", "NO LIFT", "LEGEND", "SEE YA" };
        ShopSlot PlateSlot() => TextSlot("Plate", "plate", ShopView.Rear, Plates, "Type your plate", 8, false, k => k.plate, (k, v) => k.plate = v, 90);

        /// Cards of ready-made words, with your own typed one first.
        ShopSlot TextSlot(string name, string art, ShopView view, string[] ready, string ask, int max, bool digits, Func<CarLook, string> get, Action<CarLook, string> set, int cost)
        {
            // Card 0 opens the keyboard, card 1 is stock, the rest are ready made; yours joins the end if it isn't one of them.
            List<string> All() { var l = new List<string>(ready); string mine = get(Look0) ?? ""; if (!l.Contains(mine)) l.Add(mine); return l; }
            return new ShopSlot
            {
                Name = name, Art = art, View = view,
                Current = () => All().IndexOf(get(Look0) ?? "") + 1,
                Cards = () =>
                {
                    var all = All(); int cur = all.IndexOf(get(Look0) ?? "");
                    var l = new List<PartCarousel.Card> { new PartCarousel.Card { Title = ask, Sub = digits ? "0 to 99" : "Up to " + max + " letters", Art = ActIcons.Art("pencil"), Price = Cash(Shop(cost)) } };
                    for (int i = 0; i < all.Count; i++) l.Add(Card(all[i] == "" ? "None" : all[i], all[i] == "" ? "Stock" : i >= ready.Length ? "Yours" : name, PartArt.Get(art), null, i == cur, all[i] == "" ? "Free" : Cash(Shop(cost))));
                    return l;
                },
                Button = i => i == 0 ? ("Type it", Hud.Mint, CanBuy(Save, Shop(cost))) : Btn(i - 1, All().IndexOf(get(Look0) ?? ""), i == 1 ? 0 : Shop(cost), name),
                Press = i =>
                {
                    if (i == 0) { AskText(ask, get(Look0) ?? "", max, digits, v => { if (v == (get(Look0) ?? "")) return; if (v != "") PayBusiness(Shop(cost), name); set(Look0, v); ShopFitted(); }); return; }
                    if (i > 1) PayBusiness(Shop(cost), name);
                    set(Look0, All()[i - 1]); Sfx("shop_wrench", 0.5f);
                },
                Preview = i => { if (i > 0) set(Look0, All()[Mathf.Min(i - 1, All().Count - 1)]); },
            };
        }

        /// Something typed was bought: keep it and show it.
        void ShopFitted()
        {
            if (!ShopOpen) return;
            shopKept = PackCurrent();
            ShopApplyLook();
            Burst(MyCar.transform.position + Vector3.up * 1.4f, Hud.Gold);
            ShopRefresh(CurSlot.Current());
        }

        /// A single line to type on, over the shop.
        void AskText(string ask, string now, int max, bool digits, Action<string> done) => AskOn(shopRoot, ask, now, max, digits, done);
        /// The same with nothing else open.
        void AskWords(string ask, string now, int max, Action<string> done) => AskOn(Hud.Safe, ask, now, max, false, done);

        void AskOn(RectTransform on, string ask, string now, int max, bool digits, Action<string> done)
        {
            var shade = Ui.Panel("Ask", on, new Color(0, 0, 0, 0.55f), false);
            Ui.Stretch(shade.rectTransform);
            shade.gameObject.AddComponent<Button>().onClick.AddListener(() => Destroy(shade.gameObject));
            var card = Hud.Card("Card", shade.transform, Hud.Glass);
            Ui.Place(card.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(720, 210));
            card.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
            var field = Ui.Panel("Field", card.transform, new Color(1, 1, 1, 0.94f), false, 1.6f);
            Ui.Place(field.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(480, 130));
            var text = Ui.Label("Text", field.transform, "", 72, Shapes.Hex("#16307A"), true, TextAnchor.MiddleCenter);
            text.raycastTarget = true; Ui.Stretch(text.rectTransform, 14, 14, 6, 6);
            var hint = Ui.Label("Hint", field.transform, ask, 34, new Color(0.1f, 0.15f, 0.3f, 0.4f), true, TextAnchor.MiddleCenter);
            Ui.Stretch(hint.rectTransform, 14, 14, 6, 6);
            var input = field.gameObject.AddComponent<InputField>();
            input.textComponent = text; input.placeholder = hint; input.characterLimit = max;
            input.contentType = digits ? InputField.ContentType.IntegerNumber : InputField.ContentType.Standard;
            input.onValidateInput += (s, at, ch) => digits ? (char.IsDigit(ch) ? ch : '\0') : char.IsLetterOrDigit(ch) || ch == ' ' || ch == '-' ? char.ToUpperInvariant(ch) : '\0';
            input.text = now;
            Hud.RoundButton(card.transform, "check", Hud.Mint, Hud.Ink, 130, () => { string v = input.text.Trim(); Destroy(shade.gameObject); done(v); }, out var ok);
            Ui.Place(ok.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-34, 0), new Vector2(130, 130));
            input.ActivateInputField();
        }

        // ---------- Finish pictures: a painted ball, shaded like the real thing ----------

        readonly Dictionary<string, Sprite> finishArt = new Dictionary<string, Sprite>();
        Sprite FinishArt(float smooth, float metal, int flip)
        {
            var paint = PaintNow();
            string key = smooth + "/" + metal + "/" + flip + ColorUtility.ToHtmlStringRGB(paint);
            if (finishArt.TryGetValue(key, out var s) && s != null) return s;
            const int N = 160; var px = new Color[N * N];
            Color.RGBToHSV(paint, out float h, out float sat, out float val);
            var sun = new Vector3(-0.45f, 0.62f, 0.64f).normalized;
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2 - 1, v = (y + 0.5f) / N * 2 - 1, r = Mathf.Sqrt(u * u + v * v) / 0.94f;
                    if (r > 1.02f) continue;
                    var n = new Vector3(u / 0.94f, v / 0.94f, Mathf.Sqrt(Mathf.Max(0, 1 - r * r)));
                    Color c = flip == 1 ? Color.Lerp(paint, Color.white, (1 - n.z) * 0.6f) : flip == 2 ? Color.HSVToRGB(Mathf.Repeat(h + (0.5f - n.y * 0.5f) * 0.38f, 1), Mathf.Max(sat, 0.75f), Mathf.Max(val, 0.55f)) : flip == 3 ? Color.HSVToRGB(Mathf.Repeat(n.y * 0.5f + n.x * 0.25f + 1, 1), 0.72f, 0.95f) : paint;
                    float lit = 0.32f + 0.75f * Mathf.Max(0, Vector3.Dot(n, sun));
                    c *= lit;
                    var refl = Vector3.Reflect(Vector3.back, n);
                    // The studio in the reflection: a bright softbox above, a dark floor below.
                    float box = Mathf.SmoothStep(0, 1, Mathf.Clamp01((refl.y - 0.25f) / Mathf.Lerp(0.9f, 0.08f, smooth))) * Mathf.SmoothStep(0, 1, Mathf.Clamp01((0.92f - refl.y) / Mathf.Lerp(0.9f, 0.08f, smooth)));
                    c = Color.Lerp(c, Color.Lerp(Color.white, paint, metal * 0.55f), box * smooth * smooth * Mathf.Lerp(0.42f, 0.85f, metal));
                    if (metal > 0.9f) c = Color.Lerp(c, Color.black, Mathf.Clamp01(-refl.y) * 0.45f);
                    float spec = Mathf.Pow(Mathf.Max(0, Vector3.Dot(refl, sun)), Mathf.Lerp(4, 160, smooth * smooth)); c += Color.white * spec * Mathf.Lerp(0.1f, 0.9f, smooth);
                    c.a = Mathf.Clamp01((1.0f - r) * 60);
                    px[y * N + x] = c;
                }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px); t.Apply(false, true);
            s = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100);
            finishArt[key] = s;
            return s;
        }
    }
}
