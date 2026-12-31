using UnityEngine;

namespace PocketPet
{
    /// The planes you can own, each with the real one's measurements. Airframe builds them all.
    public partial class AirSpec
    {
        public static readonly AirSpec SR22 = new AirSpec
        {
            Id = "sr22", Name = "Cirrus SR22", Cowl = true, SlimTail = true, Power = Drive.Nose, Piston = true, PropR = 0.99f, Blades = 3,
            Length = 7.92f, Half = 0.64f, Belly = 0.60f, Tall = 1.36f, NoseD = 2.62f, NoseLen = 2.95f, TailLen = 3.9f,
            WindowsFrom = 2.86f, WindowsTo = 4.20f, Pitch = 0.67f, WinTop = 0.47f, WinLow = 0.10f, WinWide = 0.45f, WinTall = 0.46f, Doors = new float[0], Exits = new float[0], Holds = new float[0], SideDoors = new[] { 3.02f },
            WingD = 2.30f, WingY = 0.78f, Sweep = 1.5f, Rise = 4.5f, Span = 5.84f, Root = 1.45f, KinkX = 2.5f, Kink = 1.30f, Tip = 0.78f, Winglet = 0,
            FinD = 6.05f, FinRoot = 1.30f, FinTip = 0.62f, FinTop = 2.70f, FinSweep = 26, TailD = 6.50f, TailRoot = 0.88f, TailTip = 0.52f, TailSpan = 1.98f, TailY = 1.42f, TailBack = 0.06f, TailRise = 0,
            GearX = 1.38f, WheelR = 0.20f, HingeY = 0.80f, NoseGear = 1.82f, NoseR = 0.17f, LegWheels = 1, FixedLegs = true, Spats = true, TitleD = 5.35f, TitleWide = 1.5f, TitleTall = 0.2f, TitleAt = 72,
        };

        public static readonly AirSpec Baron = new AirSpec
        {
            Id = "baron", Name = "Beech Baron", SlimTail = true, Power = Drive.Props, Piston = true, PropR = 0.97f, Blades = 3, GlassFrom = 0.56f, GlassTo = 0.82f,
            Length = 9.09f, Half = 0.55f, Belly = 0.70f, Tall = 1.36f, NoseD = 3.35f, NoseLen = 3.15f, TailLen = 4.4f,
            WindowsFrom = 3.0f, WindowsTo = 5.16f, Pitch = 0.72f, WinTop = 0.47f, WinLow = 0.10f, WinWide = 0.44f, WinTall = 0.46f, Doors = new float[0], Exits = new float[0], Holds = new float[0], SideDoors = new[] { 3.36f },
            WingD = 2.85f, WingY = 0.86f, Sweep = 3, Rise = 6, Span = 5.76f, Root = 2.05f, KinkX = 2.05f, Kink = 1.72f, Tip = 0.85f, Winglet = 0,
            EngineX = 1.68f, EngineY = 1.12f, EngineR = 0.40f, EngineLong = 2.5f, EngineAhead = 1.25f,
            FinD = 7.05f, FinRoot = 1.55f, FinTip = 0.75f, FinTop = 2.97f, FinSweep = 32, TailD = 7.55f, TailRoot = 1.02f, TailTip = 0.6f, TailSpan = 2.42f, TailY = 1.52f, TailBack = 0.14f, TailRise = 0,
            GearX = 1.46f, WheelR = 0.25f, HingeY = 0.95f, NoseGear = 2.15f, NoseR = 0.20f, LegWheels = 1, TitleD = 6.1f, TitleWide = 1.6f, TitleTall = 0.2f, TitleAt = 72,
        };

        public static readonly AirSpec Caravan = new AirSpec
        {
            Id = "caravan", Name = "Cessna Caravan", Cowl = true, SlimTail = true, Power = Drive.Nose, PropR = 1.35f, Blades = 3, HighWing = true, Strut = true,
            Length = 12.68f, Half = 0.84f, Belly = 0.90f, Tall = 1.80f, NoseD = 4.35f, NoseLen = 4.0f, TailLen = 5.0f,
            WindowsFrom = 4.0f, WindowsTo = 8.2f, Pitch = 0.84f, WinTop = 0.50f, WinLow = 0.06f, WinWide = 0.32f, WinTall = 0.46f, Doors = new float[0], Exits = new float[0], Holds = new float[0], SideDoors = new[] { 3.78f }, BigDoor = 7.3f,
            WingD = 3.55f, WingY = 2.58f, Sweep = 2, Rise = 3, Span = 7.94f, Root = 1.98f, KinkX = 3.7f, Kink = 1.86f, Tip = 1.12f, Winglet = 0,
            FinD = 10.15f, FinRoot = 2.1f, FinTip = 1.15f, FinTop = 4.53f, FinSweep = 34, TailD = 10.9f, TailRoot = 1.35f, TailTip = 0.88f, TailSpan = 3.12f, TailY = 2.12f, TailBack = 0.08f, TailRise = 0,
            GearX = 1.78f, WheelR = 0.37f, HingeY = 1.12f, NoseGear = 3.30f, NoseR = 0.29f, LegWheels = 1, FixedLegs = true, TitleD = 9.0f, TitleWide = 2.2f, TitleTall = 0.3f, TitleAt = 74,
        };

        public static readonly AirSpec KingAir = new AirSpec
        {
            Id = "kingair", Name = "King Air 350", Power = Drive.Props, PropR = 1.33f, Blades = 4, HighTail = true, GlassFrom = 0.60f, GlassTo = 0.83f, RoundWindows = true,
            Length = 14.22f, Half = 0.75f, Belly = 0.98f, Tall = 1.64f, NoseD = 6.0f, NoseLen = 4.1f, TailLen = 5.0f,
            WindowsFrom = 4.9f, WindowsTo = 8.98f, Pitch = 0.68f, WinTop = 0.44f, WinLow = 0.08f, WinWide = 0.25f, WinTall = 0.45f, Doors = new[] { 9.6f }, LeftDoorOnly = true, Exits = new float[0], Holds = new float[0],
            WingD = 4.75f, WingY = 1.18f, Sweep = 4, Rise = 6, Span = 8.83f, Root = 2.75f, KinkX = 3.0f, Kink = 2.35f, Tip = 0.98f, Winglet = 0.62f,
            EngineX = 2.62f, EngineY = 1.52f, EngineR = 0.52f, EngineLong = 4.2f, EngineAhead = 2.15f,
            FinD = 11.05f, FinRoot = 2.5f, FinTip = 1.55f, FinTop = 4.22f, FinSweep = 40, TailD = 12.45f, TailRoot = 1.45f, TailTip = 0.85f, TailSpan = 2.80f, TailY = 4.22f, TailBack = 0.24f, TailRise = 0,
            GearX = 2.62f, WheelR = 0.29f, HingeY = 1.25f, NoseGear = 4.75f, NoseR = 0.24f, TitleD = 6.9f, TitleWide = 2.2f, TitleTall = 0.24f, TitleAt = 48,
        };

        public static readonly AirSpec Citation = new AirSpec
        {
            Id = "cj4", Name = "Citation CJ4", Power = Drive.Tail, HighTail = true, GlassFrom = 0.52f, GlassTo = 0.77f, RoundWindows = true,
            Length = 16.26f, Half = 0.80f, Belly = 0.80f, Tall = 1.68f, NoseD = 8.3f, NoseLen = 4.3f, TailLen = 5.9f,
            WindowsFrom = 5.5f, WindowsTo = 9.7f, Pitch = 0.70f, WinTop = 0.46f, WinLow = 0.08f, WinWide = 0.26f, WinTall = 0.45f, Doors = new[] { 4.85f }, LeftDoorOnly = true, Exits = new float[0], Holds = new float[0],
            WingD = 6.75f, WingY = 0.96f, Sweep = 14, Rise = 5, Span = 7.75f, Root = 3.0f, KinkX = 2.7f, Kink = 2.2f, Tip = 0.9f, Winglet = 0,
            EngineX = 1.52f, EngineY = 1.92f, EngineR = 0.47f, EngineLong = 2.55f, EngineD = 9.9f,
            FinD = 11.9f, FinRoot = 3.0f, FinTip = 1.6f, FinTop = 4.69f, FinSweep = 45, TailD = 14.15f, TailRoot = 1.55f, TailTip = 0.78f, TailSpan = 3.2f, TailY = 4.69f, TailBack = 0.42f, TailRise = 0,
            GearX = 1.95f, WheelR = 0.29f, HingeY = 1.02f, NoseGear = 6.1f, NoseR = 0.21f, LegWheels = 1, TitleD = 7.4f, TitleWide = 2.4f, TitleTall = 0.26f, TitleAt = 47,
        };

        public static readonly AirSpec Gulfstream = new AirSpec
        {
            Id = "g650", Name = "Gulfstream G650", Power = Drive.Tail, HighTail = true, GlassFrom = 0.50f, GlassTo = 0.73f, RoundWindows = true,
            Length = 30.41f, Half = 1.30f, Belly = 1.25f, Tall = 2.62f, NoseD = 17.4f, NoseLen = 5.9f, TailLen = 9.6f,
            WindowsFrom = 8.0f, WindowsTo = 17.36f, Pitch = 1.17f, WinTop = 0.56f, WinLow = 0.02f, WinWide = 0.29f, WinTall = 0.46f, Doors = new[] { 6.7f }, LeftDoorOnly = true, Exits = new float[0], Holds = new[] { 19.2f },
            WingD = 12.9f, WingY = 1.56f, Sweep = 35, Rise = 3.5f, Span = 14.6f, Root = 7.0f, KinkX = 4.9f, Kink = 4.4f, Tip = 1.35f, Winglet = 1.7f,
            EngineX = 2.45f, EngineY = 3.12f, EngineR = 0.84f, EngineLong = 4.7f, EngineD = 19.4f,
            FinD = 23.0f, FinRoot = 5.6f, FinTip = 3.0f, FinTop = 7.72f, FinSweep = 42, TailD = 26.7f, TailRoot = 2.9f, TailTip = 1.35f, TailSpan = 4.1f, TailY = 7.72f, TailBack = 0.62f, TailRise = 0,
            GearX = 2.25f, WheelR = 0.45f, HingeY = 1.62f, NoseGear = 13.7f, NoseR = 0.28f, TitleD = 12.6f, TitleWide = 5.0f, TitleTall = 0.5f, TitleAt = 45,
        };

        public static readonly AirSpec ATR = new AirSpec
        {
            Id = "atr72", Name = "ATR 72", Power = Drive.Props, PropR = 1.97f, Blades = 6, HighWing = true, HighTail = true, GlassFrom = 0.38f, GlassTo = 0.66f,
            Length = 27.17f, Half = 1.43f, Belly = 0.78f, Tall = 2.77f, NoseD = 12.4f, NoseLen = 4.5f, TailLen = 8.4f,
            WindowsFrom = 5.0f, WindowsTo = 19.44f, Pitch = 0.76f, WinTop = 0.62f, WinLow = 0.16f, WinWide = 0.22f, WinTall = 0.45f, Doors = new[] { 19.9f }, Exits = new[] { 5.5f }, Holds = new float[0], BigDoor = 6.1f,
            WingD = 10.8f, WingY = 3.36f, Sweep = 3, Rise = 1.5f, Span = 13.52f, Root = 2.65f, KinkX = 5.0f, Kink = 2.57f, Tip = 1.55f, Winglet = 0,
            EngineX = 4.05f, EngineY = 3.18f, EngineR = 0.62f, EngineLong = 5.9f, EngineAhead = 2.4f,
            FinD = 21.2f, FinRoot = 4.2f, FinTip = 2.4f, FinTop = 7.65f, FinSweep = 32, TailD = 23.9f, TailRoot = 2.0f, TailTip = 1.15f, TailSpan = 3.66f, TailY = 7.65f, TailBack = 0.12f, TailRise = 0,
            GearX = 1.75f, WheelR = 0.43f, HingeY = 1.35f, NoseGear = 10.77f, NoseR = 0.23f, TitleD = 7.6f, TitleWide = 4.4f, TitleTall = 0.55f, TitleAt = 50,
        };

        public static readonly AirSpec Embraer = new AirSpec
        {
            Id = "e175", Name = "Embraer E175",
            Length = 31.68f, Half = 1.50f, Belly = 1.36f, Tall = 3.35f, NoseD = 14.9f, NoseLen = 5.3f, TailLen = 10.6f,
            WindowsFrom = 6.4f, WindowsTo = 22.99f, Pitch = 0.79f, WinTop = 0.62f, WinLow = 0.17f, WinWide = 0.21f, Doors = new[] { 5.35f, 23.6f }, Exits = new float[0], Holds = new[] { 8.8f, 20.6f },
            WingD = 11.3f, WingY = 1.92f, Sweep = 26, Rise = 5, Span = 13.6f, Root = 5.5f, KinkX = 4.7f, Kink = 3.8f, Tip = 1.4f, Winglet = 1.9f,
            EngineX = 4.1f, EngineY = 1.52f, EngineR = 0.82f, EngineLong = 3.5f, EngineAhead = 2.9f,
            FinD = 24.7f, FinRoot = 5.2f, FinTip = 1.9f, FinTop = 9.86f, FinSweep = 36, TailD = 26.9f, TailRoot = 3.2f, TailTip = 1.15f, TailSpan = 5.0f, TailY = 4.15f,
            GearX = 2.6f, WheelR = 0.48f, NoseGear = 11.4f, NoseR = 0.30f, TitleD = 8.6f, TitleWide = 6.2f, TitleTall = 0.75f,
        };

        public static readonly AirSpec A320 = new AirSpec
        {
            Id = "a320", Name = "Airbus A320", GlassFrom = 0.29f, GlassTo = 0.60f,
            Length = 37.57f, Half = 1.975f, Belly = 1.70f, Tall = 4.14f, NoseD = 17.7f, NoseLen = 5.7f, TailLen = 13.4f,
            WindowsFrom = 7.0f, WindowsTo = 29.39f, Pitch = 0.533f, Doors = new[] { 5.2f, 30.4f }, Exits = new[] { 15.2f, 16.27f }, Holds = new[] { 9.2f, 25.0f },
            WingD = 12.9f, WingY = 2.36f, Sweep = 27, Rise = 5.1f, Span = 16.6f, Root = 7.0f, KinkX = 6.3f, Kink = 4.4f, Tip = 1.55f, Winglet = 2.45f,
            EngineX = 5.75f, EngineY = 1.86f, EngineR = 1.14f, EngineLong = 4.4f, EngineAhead = 3.6f,
            FinD = 29.6f, FinRoot = 6.0f, FinTip = 2.2f, FinTop = 11.76f, FinSweep = 36, TailD = 31.6f, TailRoot = 3.9f, TailTip = 1.3f, TailSpan = 6.22f, TailY = 5.05f,
            GearX = 3.79f, WheelR = 0.58f, NoseGear = 12.64f, NoseR = 0.38f, TitleD = 10.2f,
        };

        public static readonly AirSpec Dreamliner = new AirSpec
        {
            Id = "787", Name = "Boeing 787-9", GlassFrom = 0.27f, GlassTo = 0.53f, Chevrons = true,
            Length = 62.81f, Half = 2.885f, Belly = 2.0f, Tall = 5.95f, NoseD = 30.5f, NoseLen = 8.8f, TailLen = 21,
            WindowsFrom = 10, WindowsTo = 47.2f, Pitch = 0.62f, WinTop = 0.98f, WinLow = 0.40f, WinWide = 0.27f, Doors = new[] { 8.2f, 20.3f, 34.6f, 48.6f }, Exits = new float[0], Holds = new[] { 14.5f, 41.0f },
            WingD = 21.2f, WingY = 2.95f, Sweep = 32, Rise = 7, Span = 30.0f, Root = 12.2f, KinkX = 10, Kink = 7.5f, Tip = 0.95f, Winglet = 0,
            EngineX = 9.9f, EngineY = 2.42f, EngineR = 1.72f, EngineLong = 6.3f, EngineAhead = 5.0f,
            FinD = 49.6f, FinRoot = 9.6f, FinTip = 3.0f, FinTop = 17.02f, FinSweep = 40, TailD = 52.8f, TailRoot = 6.5f, TailTip = 1.9f, TailSpan = 9.9f, TailY = 6.5f,
            GearX = 4.9f, WheelR = 0.66f, NoseGear = 25.8f, NoseR = 0.50f, LegWheels = 4, TitleD = 14.6f, TitleWide = 11, TitleTall = 1.35f,
        };

        public static readonly AirSpec Jumbo = new AirSpec
        {
            Id = "747", Name = "Boeing 747-400", GlassFrom = 0.40f, GlassTo = 0.60f, Upper = 0.21f, UpperTo = 27,
            Length = 70.66f, Half = 3.25f, Belly = 2.15f, Tall = 6.85f, NoseD = 32.6f, NoseLen = 10, TailLen = 24,
            WindowsFrom = 11, WindowsTo = 51.92f, Pitch = 0.62f, WinTop = 0.72f, WinLow = 0.20f, WinWide = 0.25f, Doors = new[] { 9.0f, 19.6f, 30.4f, 41.4f, 53.2f }, Exits = new float[0], Holds = new[] { 15.0f, 46.0f },
            WingD = 19.8f, WingY = 3.15f, Sweep = 39, Rise = 6.5f, Span = 30.6f, Root = 15.2f, KinkX = 11.8f, Kink = 9.2f, Tip = 3.5f, Winglet = 1.9f,
            EngineX = 11.7f, EngineY = 2.35f, EngineR = 1.36f, EngineLong = 5.6f, EngineAhead = 5.4f, Engine2X = 20.9f, Engine2Y = 3.35f,
            FinD = 53.0f, FinRoot = 11.8f, FinTip = 4.0f, FinTop = 19.41f, FinSweep = 43, TailD = 57.8f, TailRoot = 8.6f, TailTip = 2.3f, TailSpan = 11.08f, TailY = 7.7f,
            GearX = 5.5f, WheelR = 0.62f, HingeY = 3.0f, NoseGear = 24.4f, NoseR = 0.60f, LegWheels = 4, MoreLegs = new[] { new Vector2(1.95f, -3.2f) }, TitleD = 17.5f, TitleWide = 13, TitleTall = 1.6f, TitleAt = 40,
        };

        // Three that nobody sells: you find them (LifeLost.cs).
        public static readonly AirSpec Otter = new AirSpec
        {
            Id = "dhc6", Name = "Twin Otter", SlimTail = true, Power = Drive.Props, PropR = 1.30f, Blades = 3, HighWing = true, Strut = true, GlassFrom = 0.52f, GlassTo = 0.80f,
            Length = 15.77f, Half = 0.86f, Belly = 0.92f, Tall = 1.90f, NoseD = 6.35f, NoseLen = 4.1f, TailLen = 5.6f,
            WindowsFrom = 4.7f, WindowsTo = 8.9f, Pitch = 0.80f, WinTop = 0.50f, WinLow = 0.04f, WinWide = 0.38f, WinTall = 0.46f, Doors = new float[0], Exits = new float[0], Holds = new float[0], SideDoors = new[] { 3.62f }, BigDoor = 8.6f,
            WingD = 5.15f, WingY = 2.72f, Sweep = 0, Rise = 2.5f, Span = 9.91f, Root = 1.98f, KinkX = 4.6f, Kink = 1.98f, Tip = 1.98f, Winglet = 0,
            EngineX = 2.82f, EngineY = 2.52f, EngineR = 0.42f, EngineLong = 3.1f, EngineAhead = 1.55f,
            FinD = 12.4f, FinRoot = 2.7f, FinTip = 1.5f, FinTop = 5.94f, FinSweep = 32, TailD = 13.7f, TailRoot = 1.55f, TailTip = 1.40f, TailSpan = 3.15f, TailY = 3.05f, TailBack = 0.04f, TailRise = 0,
            GearX = 1.86f, WheelR = 0.40f, HingeY = 1.15f, NoseGear = 4.45f, NoseR = 0.30f, LegWheels = 1, FixedLegs = true, TitleD = 9.9f, TitleWide = 2.4f, TitleTall = 0.3f, TitleAt = 74,
        };

        public static readonly AirSpec Lear = new AirSpec
        {
            Id = "lear", Name = "Learjet 25", Power = Drive.Tail, HighTail = true, GlassFrom = 0.50f, GlassTo = 0.75f, RoundWindows = true,
            Length = 14.50f, Half = 0.80f, Belly = 0.74f, Tall = 1.62f, NoseD = 7.3f, NoseLen = 4.0f, TailLen = 5.2f,
            WindowsFrom = 5.2f, WindowsTo = 8.0f, Pitch = 0.92f, WinTop = 0.48f, WinLow = 0.08f, WinWide = 0.40f, WinTall = 0.45f, Doors = new[] { 4.35f }, LeftDoorOnly = true, Exits = new float[0], Holds = new float[0],
            WingD = 6.55f, WingY = 0.92f, Sweep = 13, Rise = 2.5f, Span = 5.42f, Root = 2.75f, KinkX = 2.2f, Kink = 2.2f, Tip = 1.4f, Winglet = 0,
            EngineX = 1.40f, EngineY = 1.86f, EngineR = 0.40f, EngineLong = 2.5f, EngineD = 9.3f,
            FinD = 10.9f, FinRoot = 2.6f, FinTip = 1.5f, FinTop = 3.84f, FinSweep = 40, TailD = 12.75f, TailRoot = 1.35f, TailTip = 0.72f, TailSpan = 2.24f, TailY = 3.84f, TailBack = 0.45f, TailRise = 0,
            GearX = 1.26f, WheelR = 0.26f, HingeY = 0.94f, NoseGear = 5.35f, NoseR = 0.21f, TitleD = 6.6f, TitleWide = 2.0f, TitleTall = 0.24f, TitleAt = 47,
        };

        public static readonly AirSpec Convair = new AirSpec
        {
            Id = "cv440", Name = "Convair 440", Power = Drive.Props, Piston = true, PropR = 2.0f, Blades = 3, GlassFrom = 0.42f, GlassTo = 0.68f,
            Length = 24.84f, Half = 1.42f, Belly = 1.52f, Tall = 2.86f, NoseD = 11.4f, NoseLen = 4.6f, TailLen = 8.0f,
            WindowsFrom = 5.4f, WindowsTo = 16.6f, Pitch = 0.98f, WinTop = 0.62f, WinLow = 0.12f, WinWide = 0.40f, WinTall = 0.45f, Doors = new[] { 17.5f }, LeftDoorOnly = true, Exits = new float[0], Holds = new float[0],
            WingD = 9.1f, WingY = 1.92f, Sweep = 5, Rise = 6.5f, Span = 16.05f, Root = 4.2f, KinkX = 4.8f, Kink = 3.5f, Tip = 1.5f, Winglet = 0,
            EngineX = 3.86f, EngineY = 2.34f, EngineR = 0.72f, EngineLong = 5.2f, EngineAhead = 2.7f,
            FinD = 18.3f, FinRoot = 4.6f, FinTip = 1.7f, FinTop = 8.59f, FinSweep = 38, TailD = 20.6f, TailRoot = 2.7f, TailTip = 1.3f, TailSpan = 5.55f, TailY = 3.9f, TailBack = 0.18f, TailRise = 0.06f,
            GearX = 3.86f, WheelR = 0.48f, HingeY = 1.85f, NoseGear = 8.05f, NoseR = 0.32f, TitleD = 9.6f, TitleWide = 5.2f, TitleTall = 0.55f, TitleAt = 50,
        };
        /// The army's, lent for a job: four turboprops, a fat body low to the ground, and a ramp at the back.
        public static readonly AirSpec Hercules = new AirSpec
        {
            Id = "c130", Name = "C-130 Hercules", Power = Drive.Props, PropR = 2.05f, Blades = 4, HighWing = true, GlassFrom = 0.34f, GlassTo = 0.70f,
            Length = 29.8f, Half = 2.16f, Belly = 0.62f, Tall = 4.30f, NoseD = 13.3f, NoseLen = 4.6f, TailLen = 11.6f, SlimTail = false,
            WindowsFrom = 7.6f, WindowsTo = 18.4f, Pitch = 3.6f, WinTop = 0.72f, WinLow = 0.30f, WinWide = 0.10f, WinTall = 0.45f, Doors = new[] { 5.2f }, LeftDoorOnly = true, Exits = new[] { 17.8f }, Holds = new float[0],
            WingD = 10.4f, WingY = 4.72f, Sweep = 2, Rise = 2.5f, Span = 20.2f, Root = 4.9f, KinkX = 8.2f, Kink = 4.6f, Tip = 2.45f, Winglet = 0,
            EngineX = 5.05f, EngineY = 4.30f, EngineR = 0.66f, EngineLong = 5.4f, EngineAhead = 2.6f, Engine2X = 10.2f, Engine2Y = 4.55f,
            FinD = 21.9f, FinRoot = 5.6f, FinTip = 2.1f, FinTop = 11.66f, FinSweep = 24, TailD = 25.0f, TailRoot = 4.3f, TailTip = 2.0f, TailSpan = 8.0f, TailY = 4.75f, TailBack = 0.12f, TailRise = 0,
            GearX = 2.18f, WheelR = 0.64f, HingeY = 1.5f, NoseGear = 10.0f, NoseR = 0.48f, MoreLegs = new[] { new Vector2(2.18f, -1.55f) }, LegWheels = 1, TitleD = 8.4f, TitleWide = 3.4f, TitleTall = 0.5f, TitleAt = 50,
        };
        public static AirSpec[] Found => found ??= new[] { Otter, Lear, Convair };
        static AirSpec[] found;

        /// Smallest first.
        public static AirSpec[] Fleet => fleet ??= new[] { Cub, Icon, SR22, Kestrel, Baron, Kodiak, Caravan, Viking, Pilatus, KingAir, Dakota, Vision, Citation, Lear45, Challenger, Falcon, Gulfstream, CRJ, ATR, Dash, Embraer, A220, Medium, Max8, A320, A321, B757, F737, B767, A330, Dreamliner, F767, B777, Jumbo, F747, Concorde };     // made when asked for: Medium lives in another file
        static AirSpec[] fleet;
        public static AirSpec Of(string id) { foreach (var s in Fleet) if (s.Id == id) return s; foreach (var s in Found) if (s.Id == id) return s; foreach (var s in Prizes) if (s.Id == id) return s; return Medium; }
    }
}
