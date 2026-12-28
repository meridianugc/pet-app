using System;
using UnityEngine;

namespace PocketPet
{
    /// What's been bolted onto a plane since she left the factory, and how worn each part of her is.
    [Serializable]
    public class AirFit
    {
        /// The parts that wear, in the order everything else uses them.
        public const int Engines = 0, Wheels = 1, Body = 2, Deck = 3, Cabin = 4;
        public const int Mood = 1, Screens = 2, Wifi = 4, Bar = 8;

        public int fans, tips, stops, deck, plan, cabin, hold;      // how far up each goes; cabin: the four extras together; hold: 1 flies freight
        public float[] worn = new float[5]; public int light = -1, spent, mended;      // worn: 0 new to 1 finished; light: the part that lit up in the air

        /// One number for how she's fitted out, 0 as she came.
        public int Key => fans + tips * 4 + stops * 16 + deck * 64 + plan * 256 + cabin * 1024 + hold * 16384;
        public bool Has(int extra) => (cabin & extra) != 0;
        public int Worst { get { int w = 0; for (int i = 1; i < 5; i++) if (worn[i] > worn[w]) w = i; return w; } }
        public float Most => worn[Worst];
        public bool Freight => hold > 0;

        // ---------- What it does ----------

        public float Push => 1 + (fans == 1 ? 0.11f : fans == 2 ? 0.24f : 0); public float Pull => Push * (1 - 0.16f * Mathf.InverseLerp(0.5f, 1, worn[Engines]));
        /// Fuel, against what she burned when she was stock and new.
        public float Thirst => (fans == 1 ? 0.92f : fans == 2 ? 0.83f : 1) * (tips == 1 ? 0.95f : tips == 2 ? 0.91f : 1) * (1 + 0.14f * worn[Engines]);
        public float Reach => 1 / ((fans == 1 ? 0.94f : fans == 2 ? 0.87f : 1) * (tips == 1 ? 0.95f : tips == 2 ? 0.91f : 1));
        public float Slick => tips == 1 ? 0.86f : tips == 2 ? 0.74f : 1;
        public float Grip => (stops == 1 ? 1.2f : stops == 2 ? 1.5f : 1) * (1 - 0.34f * Mathf.InverseLerp(0.5f, 1, worn[Wheels]));
        /// How much runway she wants, against stock.
        public float Need => (fans == 1 ? 0.95f : fans == 2 ? 0.90f : 1) * (stops == 1 ? 0.94f : stops == 2 ? 0.86f : 1);
        public int Seats(int stock)
        {
            if (hold > 0) return Mathf.Max(1, Mathf.RoundToInt(stock * 0.14f)); if (stock < 20) return stock;
            return plan switch { 1 => Mathf.RoundToInt(stock * 1.12f), 2 => Mathf.RoundToInt(stock * 0.85f), 3 => Mathf.RoundToInt(stock * 0.70f), _ => stock };
        }
        /// What a seat goes for against stock: legroom is worth little on a short hop and a lot across an ocean. A ton of freight pays like six people who don't complain.
        public float Fare(float km, bool small)
        {
            if (hold > 0) return small ? 3.4f : 6.4f; if (small) return 1; float far = Mathf.Clamp01(km / 8000); return plan switch { 1 => Mathf.Lerp(0.97f, 0.82f, far), 2 => Mathf.Lerp(1.10f, 1.28f, far), 3 => Mathf.Lerp(1.14f, 1.64f, far), _ => 1 };
        }
        /// What people think of it back there, on top of everything else.
        public float Joy(float km)
        {
            if (hold > 0) return 0; float far = Mathf.Clamp01(km / 5000); return (Has(Mood) ? 0.07f : 0) + (Has(Screens) ? Mathf.Lerp(0.04f, 0.16f, far) : 0) + (Has(Wifi) ? 0.09f : 0) + (Has(Bar) ? Mathf.Lerp(0.04f, 0.14f, far) : 0) + (plan == 1 ? Mathf.Lerp(-0.08f, -0.3f, far) : plan == 2 ? 0.08f : plan == 3 ? 0.18f : 0) - 0.4f * Mathf.InverseLerp(0.45f, 1, worn[Cabin]);
        }

        // ---------- Wearing out ----------

        /// One leg flown. hard: how rough the landing was, 0 to 1.
        public void Fly(float hours, int people, System.Random r, float hard = 0)
        {
            void Wear(int part, float by) => worn[part] = Mathf.Min(1, worn[part] + by * (0.5f + (float)r.NextDouble()));
            Wear(Engines, 0.0062f * hours); Wear(Wheels, 0.009f + 0.09f * hard); Wear(Body, 0.0027f * hours + 0.05f * hard); Wear(Deck, 0.0024f * hours * (1 + deck * 0.15f)); Wear(Cabin, hold > 0 ? 0.002f : 0.003f + 0.005f * Mathf.Clamp01(people / 150f));
        }
        /// How likely this is to hold her up or light a lamp, 0 to about 0.5. Nothing at all while she's looked after.
        public float Risk { get { float r = 0; foreach (float w in worn) r += Mathf.Pow(Mathf.InverseLerp(0.5f, 1, w), 1.5f) * 0.26f; return Mathf.Min(0.5f, r); } }
        /// Too far gone to leave the ground. A tatty cabin never stops her.
        public int Dead { get { for (int i = 0; i < 4; i++) if (worn[i] >= 0.995f) return i; return -1; } }
        public void Mend(int part) { worn[part] = 0; mended++; if (light == part) light = -1; }

        // ---------- Money ----------

        static int Round(float n) => n > 200000 ? Mathf.RoundToInt(n / 10000) * 10000 : n > 20000 ? Mathf.RoundToInt(n / 1000) * 1000 : Mathf.Max(100, Mathf.RoundToInt(n / 100) * 100);
        public static int FanCost(int price, int to) => Round(price * (to == 1 ? 0.035f : 0.06f));
        public static int TipCost(int price, int to) => Round(price * (to == 1 ? 0.010f : 0.018f));
        public static int StopCost(int price, int to) => Round(price * (to == 1 ? 0.006f : 0.014f));
        public static int DeckCost(int price, int to) => Round(price * (to == 1 ? 0.012f : to == 2 ? 0.02f : 0.03f));
        public static int PlanCost(int price, int to) => Round(price * (to == 1 ? 0.012f : to == 2 ? 0.024f : to == 3 ? 0.034f : 0.008f));
        public static int ExtraCost(int price, int extra) => Round(price * (extra == Mood ? 0.003f : extra == Screens ? 0.008f : extra == Wifi ? 0.005f : 0.006f));
        public static int HoldCost(int price) => Round(price * 0.045f);
        /// New parts and somebody to put them in. Do it yourself and it's only the parts.
        public int MendCost(int price, int part, bool own) => Round(price * (part == Engines ? 0.0016f : part == Wheels ? 0.0006f : part == Body ? 0.0009f : part == Deck ? 0.0007f : 0.0005f) * (0.25f + 0.75f * worn[part]) * (own ? 0.4f : 1));
    }

    public partial class AirSpec
    {
        /// What's been done to this one. Null on a plane as it left the factory.
        public AirFit Fit;

        /// This plane with her own upgrades built in: the shape, the seats and the numbers all follow from it.
        public static AirSpec Fitted(string id, AirFit f)
        {
            var stock = Of(id); if (stock.Hauler) f ??= new AirFit(); if (f == null) return stock; if (stock.Hauler) f.hold = 1; var s = (AirSpec)stock.MemberwiseClone(); s.Fit = f; bool prop = s.Props;
            if (f.fans > 0 && !prop) { float by = f.fans == 1 ? 1.10f : 1.20f; float more = s.EngineR * (by - 1); s.EngineR *= by; s.EngineLong *= f.fans == 1 ? 1.03f : 0.98f; if (s.Power == Drive.Wing) { s.EngineAhead += more * 1.5f; float low = s.EngineY - s.EngineR * 0.93f, least = 0.42f; if (low < least) s.EngineY += least - low; } else s.EngineX += more * 0.8f; if (f.fans == 2) s.Chevrons = true; }
            if (f.fans > 0 && prop) { s.Blades = stock.Blades + (f.fans == 1 ? 1 : 2); s.PropR = stock.PropR * (f.fans == 1 ? 1 : 1.02f); }
            if (f.tips > 0) s.Winglet = stock.Winglet > 0 ? stock.Winglet * (f.tips == 1 ? 1.22f : 1.30f) : Mathf.Clamp(s.Span * 0.085f, 0.45f, 2.6f) * (f.tips == 1 ? 1 : 1.25f);
            if (f.Freight && !stock.Hauler) { s.WindowsTo = Mathf.Min(s.WindowsTo, s.WindowsFrom + s.Pitch * 0.5f); if (stock.BigDoor <= 0) s.BigDoor = Mathf.Lerp(stock.WindowsFrom, stock.WingD, stock.HighWing ? 0.35f : 0.42f); }
            return s;
        }
    }
}
