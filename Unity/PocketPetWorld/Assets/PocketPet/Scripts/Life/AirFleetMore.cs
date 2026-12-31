using UnityEngine;

namespace PocketPet
{
    /// The rest of the fleet: two dozen more, again with the real ones' measurements. A few need something the first twelve
    /// didn't have: a tail wheel, a propeller facing backwards, one engine on the roof, a third in the tail, a wing like an arrowhead.
    public partial class AirSpec
    {
        /// How far the nose points up when she stands on a tail wheel, in degrees.
        public float Sit;
        /// The two halves of the tail lean out and there is no fin; one engine stands on the back of the body; a third blows out of the tail.
        public bool VTail, TopEngine, Third;
        /// A boat's belly, with a stub wing on each side to float on.
        public bool Hull;
        /// The wing of Concorde: no tailplane, engines in boxes under it, and a nose that bows to land.
        public bool Delta;
        /// The tips split in two from the factory. One seat behind the other. Built to carry freight and nothing else.
        public bool Split, Tandem, Hauler;
        /// Where the cabin ends, for the small ones and the private jets, when it isn't where the rule puts it.
        public float CabinTo;

        AirSpec With(string id, string name, System.Action<AirSpec> change) { var s = (AirSpec)MemberwiseClone(); s.Id = id; s.Name = name; change(s); return s; }
        /// The same plane with the body cut and a piece put in ahead of the wing and another behind it.
        void Stretch(float ahead, float behind) { NoseD += ahead; WingD += ahead; Length += ahead + behind; FinD += ahead + behind; TailD += ahead + behind; NoseGear += ahead; if (EngineD > 0) EngineD += ahead + behind; }
        AirSpec Freighter(string id, string name) => With(id, name, s => { s.Hauler = true; s.Fit = new AirFit { hold = 1 }; s.WindowsTo = s.WindowsFrom + s.Pitch * 0.5f; s.BigDoor = Mathf.Lerp(WindowsFrom, WingD, 0.42f); });

        // ---------- Small ones ----------

        public static readonly AirSpec Cub = new AirSpec
        {
            Id = "cub", Name = "Piper Cub", Cowl = true, SlimTail = true, Power = Drive.Nose, Piston = true, PropR = 0.91f, Blades = 2, HighWing = true, Strut = true, Tandem = true, Sit = 11.5f,
            Length = 6.80f, Half = 0.40f, Belly = 0.56f, Tall = 1.26f, NoseD = 1.72f, NoseLen = 1.95f, TailLen = 3.7f,
            WindowsFrom = 1.98f, WindowsTo = 3.58f, Pitch = 0.80f, WinTop = 0.50f, WinLow = 0.02f, WinWide = 0.46f, WinTall = 0.47f, Doors = new float[0], Exits = new float[0], Holds = new float[0], SideDoors = new[] { 2.78f },
            WingD = 1.62f, WingY = 1.74f, Sweep = 0, Rise = 1.2f, Span = 5.37f, Root = 1.60f, KinkX = 2.6f, Kink = 1.60f, Tip = 1.42f, Winglet = 0,
            FinD = 5.66f, FinRoot = 1.02f, FinTip = 0.62f, FinTop = 2.06f, FinSweep = 24, TailD = 5.62f, TailRoot = 1.02f, TailTip = 0.62f, TailSpan = 1.46f, TailY = 1.27f, TailBack = 0.12f, TailRise = 0,
            GearX = 0.92f, WheelR = 0.21f, HingeY = 0.72f, NoseGear = -4.72f, NoseR = 0.10f, LegWheels = 1, FixedLegs = true, TitleD = 4.6f, TitleWide = 1.2f, TitleTall = 0.18f, TitleAt = 76,
        };

        public static readonly AirSpec Icon = new AirSpec
        {
            Id = "a5", Name = "Icon A5", SlimTail = true, Power = Drive.Push, Piston = true, PropR = 0.84f, Blades = 3, HighWing = true, HighTail = true, Hull = true, GlassFrom = 0.42f, GlassTo = 0.78f,
            Length = 7.02f, Half = 0.62f, Belly = 0.42f, Tall = 1.42f, NoseD = 3.35f, NoseLen = 2.75f, TailLen = 3.75f,
            WindowsFrom = 2.78f, WindowsTo = 3.50f, Pitch = 0.72f, WinTop = 0.48f, WinLow = 0.06f, WinWide = 0.44f, WinTall = 0.46f, Doors = new float[0], Exits = new float[0], Holds = new float[0], SideDoors = new[] { 2.62f },
            WingD = 2.72f, WingY = 1.80f, Sweep = 2, Rise = 1.5f, Span = 5.30f, Root = 1.42f, KinkX = 2.2f, Kink = 1.40f, Tip = 0.98f, Winglet = 0.34f,
            EngineX = 0, EngineY = 2.46f, EngineR = 0.30f, EngineLong = 1.55f, EngineD = 3.05f,
            FinD = 5.55f, FinRoot = 1.20f, FinTip = 0.80f, FinTop = 2.52f, FinSweep = 30, TailD = 6.05f, TailRoot = 0.86f, TailTip = 0.60f, TailSpan = 1.42f, TailY = 2.52f, TailBack = 0.08f, TailRise = 0,
            GearX = 0.86f, WheelR = 0.19f, HingeY = 0.86f, NoseGear = 2.25f, NoseR = 0.16f, LegWheels = 1, TitleD = 4.75f, TitleWide = 1.1f, TitleTall = 0.18f, TitleAt = 66,
        };

        public static readonly AirSpec Kestrel = new AirSpec
        {
            Id = "kestrel", Name = "Kestrel twin", SlimTail = true, Power = Drive.Props, Piston = true, PropR = 0.95f, Blades = 2, GlassFrom = 0.55f, GlassTo = 0.82f,
            Length = 8.75f, Half = 0.60f, Belly = 0.66f, Tall = 1.38f, NoseD = 3.30f, NoseLen = 3.05f, TailLen = 4.3f,
            WindowsFrom = 2.9f, WindowsTo = 5.06f, Pitch = 0.72f, WinTop = 0.46f, WinLow = 0.08f, WinWide = 0.43f, WinTall = 0.45f, Doors = new float[0], Exits = new float[0], Holds = new float[0], SideDoors = new[] { 3.26f },
            WingD = 2.85f, WingY = 0.84f, Sweep = 0, Rise = 7, Span = 5.93f, Root = 1.70f, KinkX = 2.1f, Kink = 1.62f, Tip = 1.45f, Winglet = 0,
            EngineX = 1.82f, EngineY = 1.14f, EngineR = 0.38f, EngineLong = 2.35f, EngineAhead = 1.15f,
            FinD = 6.75f, FinRoot = 1.60f, FinTip = 0.80f, FinTop = 3.02f, FinSweep = 36, TailD = 7.70f, TailRoot = 0.92f, TailTip = 0.80f, TailSpan = 2.05f, TailY = 1.50f, TailBack = 0.02f, TailRise = 0,
            GearX = 1.69f, WheelR = 0.24f, HingeY = 0.94f, NoseGear = 2.13f, NoseR = 0.20f, LegWheels = 1, TitleD = 5.9f, TitleWide = 1.5f, TitleTall = 0.2f, TitleAt = 72,
        };

        // ---------- Workhorses ----------

        public static readonly AirSpec Kodiak = new AirSpec
        {
            Id = "kodiak", Name = "Kodiak 100", Cowl = true, SlimTail = true, Power = Drive.Nose, PropR = 1.22f, Blades = 4, HighWing = true, Strut = true,
            Length = 10.40f, Half = 0.74f, Belly = 0.98f, Tall = 1.74f, NoseD = 3.62f, NoseLen = 3.4f, TailLen = 3.7f,
            WindowsFrom = 3.42f, WindowsTo = 6.94f, Pitch = 0.88f, WinTop = 0.52f, WinLow = 0.04f, WinWide = 0.36f, WinTall = 0.46f, Doors = new float[0], Exits = new float[0], Holds = new float[0], SideDoors = new[] { 3.30f }, BigDoor = 6.75f, CabinTo = 7.4f,
            WingD = 2.95f, WingY = 2.64f, Sweep = 1, Rise = 3, Span = 6.86f, Root = 1.78f, KinkX = 3.6f, Kink = 1.76f, Tip = 1.46f, Winglet = 0,
            FinD = 8.05f, FinRoot = 1.95f, FinTip = 1.15f, FinTop = 4.69f, FinSweep = 26, TailD = 8.85f, TailRoot = 1.35f, TailTip = 0.98f, TailSpan = 2.46f, TailY = 2.20f, TailBack = 0.04f, TailRise = 0,
            GearX = 1.62f, WheelR = 0.38f, HingeY = 1.18f, NoseGear = 2.72f, NoseR = 0.32f, LegWheels = 1, FixedLegs = true, TitleD = 7.25f, TitleWide = 1.8f, TitleTall = 0.28f, TitleAt = 74,
        };

        public static AirSpec Viking => viking ??= Otter.With("dhc6s", "Twin Otter 400", s => { s.Blades = 4; s.PropR = 1.27f; }); static AirSpec viking;

        public static readonly AirSpec Pilatus = new AirSpec
        {
            Id = "pc12", Name = "Pilatus PC-12", Cowl = true, Power = Drive.Nose, PropR = 1.33f, Blades = 5, HighTail = true,
            Length = 14.40f, Half = 0.82f, Belly = 0.86f, Tall = 1.74f, NoseD = 5.75f, NoseLen = 4.3f, TailLen = 5.4f,
            WindowsFrom = 5.28f, WindowsTo = 9.6f, Pitch = 0.72f, WinTop = 0.45f, WinLow = 0.07f, WinWide = 0.28f, WinTall = 0.45f, Doors = new[] { 4.62f }, LeftDoorOnly = true, Exits = new float[0], Holds = new float[0], CabinTo = 10.3f,
            WingD = 5.02f, WingY = 1.10f, Sweep = 3, Rise = 5, Span = 7.75f, Root = 2.42f, KinkX = 3.1f, Kink = 2.0f, Tip = 1.08f, Winglet = 0.62f,
            FinD = 11.3f, FinRoot = 2.65f, FinTip = 1.68f, FinTop = 4.26f, FinSweep = 36, TailD = 12.75f, TailRoot = 1.42f, TailTip = 0.90f, TailSpan = 2.60f, TailY = 4.26f, TailBack = 0.12f, TailRise = 0,
            GearX = 2.27f, WheelR = 0.30f, HingeY = 1.18f, NoseGear = 3.54f, NoseR = 0.24f, LegWheels = 1, TitleD = 9.9f, TitleWide = 2.1f, TitleTall = 0.26f, TitleAt = 48,
        };

        public static readonly AirSpec Dakota = new AirSpec
        {
            Id = "dc3", Name = "Douglas DC-3", Power = Drive.Props, Piston = true, PropR = 1.72f, Blades = 3, GlassFrom = 0.44f, GlassTo = 0.72f, Sit = 11.5f,
            Length = 19.66f, Half = 1.24f, Belly = 1.72f, Tall = 2.52f, NoseD = 5.70f, NoseLen = 4.0f, TailLen = 9.0f,
            WindowsFrom = 5.1f, WindowsTo = 12.24f, Pitch = 1.02f, WinTop = 0.58f, WinLow = 0.10f, WinWide = 0.30f, WinTall = 0.45f, Doors = new[] { 13.3f }, LeftDoorOnly = true, Exits = new float[0], Holds = new float[0],
            WingD = 4.35f, WingY = 1.98f, Sweep = 13, Rise = 5, Span = 14.48f, Root = 4.5f, KinkX = 4.4f, Kink = 3.9f, Tip = 1.45f, Winglet = 0,
            EngineX = 2.88f, EngineY = 2.32f, EngineR = 0.72f, EngineLong = 4.3f, EngineAhead = 1.85f,
            FinD = 14.7f, FinRoot = 3.9f, FinTip = 1.7f, FinTop = 6.10f, FinSweep = 30, TailD = 15.9f, TailRoot = 2.75f, TailTip = 1.25f, TailSpan = 4.06f, TailY = 3.72f, TailBack = 0.24f, TailRise = 0,
            GearX = 2.82f, WheelR = 0.56f, HingeY = 1.85f, NoseGear = -12.0f, NoseR = 0.24f, LegWheels = 1, TitleD = 8.4f, TitleWide = 4.4f, TitleTall = 0.46f, TitleAt = 48,
        };

        // ---------- Private jets ----------

        public static readonly AirSpec Vision = new AirSpec
        {
            Id = "sf50", Name = "Vision Jet", Power = Drive.Tail, TopEngine = true, VTail = true, GlassFrom = 0.46f, GlassTo = 0.76f, RoundWindows = true,
            Length = 9.42f, Half = 0.78f, Belly = 0.64f, Tall = 1.52f, NoseD = 5.05f, NoseLen = 3.9f, TailLen = 3.7f,
            WindowsFrom = 4.42f, WindowsTo = 6.34f, Pitch = 0.96f, WinTop = 0.46f, WinLow = 0.10f, WinWide = 0.36f, WinTall = 0.45f, Doors = new[] { 3.92f }, LeftDoorOnly = true, Exits = new float[0], Holds = new float[0], CabinTo = 6.5f,
            WingD = 4.28f, WingY = 0.84f, Sweep = 4, Rise = 5, Span = 5.90f, Root = 1.95f, KinkX = 2.1f, Kink = 1.72f, Tip = 0.88f, Winglet = 0,
            EngineX = 0, EngineY = 2.64f, EngineR = 0.40f, EngineLong = 2.5f, EngineD = 5.35f,
            FinD = 7.85f, FinRoot = 1.30f, FinTip = 0.85f, FinTop = 3.32f, FinSweep = 36, TailD = 7.75f, TailRoot = 1.42f, TailTip = 0.78f, TailSpan = 2.02f, TailY = 1.52f, TailBack = 0.46f, TailRise = 0.92f,
            GearX = 1.75f, WheelR = 0.22f, HingeY = 0.90f, NoseGear = 3.4f, NoseR = 0.18f, LegWheels = 1, TitleD = 6.0f, TitleWide = 1.3f, TitleTall = 0.2f, TitleAt = 46,
        };

        public static readonly AirSpec Lear45 = new AirSpec
        {
            Id = "lear45", Name = "Learjet 45", Power = Drive.Tail, HighTail = true, GlassFrom = 0.50f, GlassTo = 0.74f, RoundWindows = true,
            Length = 17.68f, Half = 0.82f, Belly = 0.78f, Tall = 1.74f, NoseD = 9.1f, NoseLen = 4.5f, TailLen = 6.0f,
            WindowsFrom = 5.95f, WindowsTo = 10.85f, Pitch = 0.70f, WinTop = 0.47f, WinLow = 0.08f, WinWide = 0.27f, WinTall = 0.45f, Doors = new[] { 5.25f }, LeftDoorOnly = true, Exits = new float[0], Holds = new float[0],
            WingD = 8.05f, WingY = 0.96f, Sweep = 16, Rise = 3, Span = 7.05f, Root = 3.1f, KinkX = 2.6f, Kink = 2.3f, Tip = 1.05f, Winglet = 1.05f,
            EngineX = 1.52f, EngineY = 2.02f, EngineR = 0.48f, EngineLong = 2.8f, EngineD = 11.3f,
            FinD = 13.1f, FinRoot = 3.15f, FinTip = 1.75f, FinTop = 4.31f, FinSweep = 44, TailD = 15.4f, TailRoot = 1.62f, TailTip = 0.82f, TailSpan = 2.62f, TailY = 4.31f, TailBack = 0.45f, TailRise = 0,
            GearX = 1.42f, WheelR = 0.27f, HingeY = 1.0f, NoseGear = 6.6f, NoseR = 0.21f, TitleD = 8.2f, TitleWide = 2.4f, TitleTall = 0.26f, TitleAt = 47,
        };

        public static readonly AirSpec Challenger = new AirSpec
        {
            Id = "cl650", Name = "Challenger 650", Power = Drive.Tail, HighTail = true, GlassFrom = 0.46f, GlassTo = 0.71f,
            Length = 20.86f, Half = 1.345f, Belly = 0.98f, Tall = 2.69f, NoseD = 10.9f, NoseLen = 5.0f, TailLen = 7.4f,
            WindowsFrom = 6.5f, WindowsTo = 12.5f, Pitch = 1.0f, WinTop = 0.56f, WinLow = 0.08f, WinWide = 0.26f, WinTall = 0.45f, Doors = new[] { 5.5f }, LeftDoorOnly = true, Exits = new float[0], Holds = new float[0], CabinTo = 13.9f,
            WingD = 8.9f, WingY = 1.34f, Sweep = 28, Rise = 2.5f, Span = 9.80f, Root = 4.9f, KinkX = 3.9f, Kink = 3.3f, Tip = 1.3f, Winglet = 1.15f,
            EngineX = 2.25f, EngineY = 2.72f, EngineR = 0.68f, EngineLong = 3.7f, EngineD = 13.1f,
            FinD = 15.4f, FinRoot = 3.9f, FinTip = 2.5f, FinTop = 6.30f, FinSweep = 40, TailD = 18.0f, TailRoot = 2.2f, TailTip = 1.1f, TailSpan = 3.3f, TailY = 6.30f, TailBack = 0.5f, TailRise = 0,
            GearX = 1.6f, WheelR = 0.34f, HingeY = 1.42f, NoseGear = 8.0f, NoseR = 0.23f, TitleD = 9.6f, TitleWide = 3.6f, TitleTall = 0.42f, TitleAt = 44,
        };

        public static readonly AirSpec Falcon = new AirSpec
        {
            Id = "f8x", Name = "Falcon 8X", Power = Drive.Tail, Third = true, GlassFrom = 0.50f, GlassTo = 0.73f,
            Length = 24.46f, Half = 1.25f, Belly = 1.14f, Tall = 2.55f, NoseD = 14.0f, NoseLen = 5.4f, TailLen = 8.4f,
            WindowsFrom = 7.1f, WindowsTo = 15.42f, Pitch = 1.04f, WinTop = 0.56f, WinLow = 0.06f, WinWide = 0.27f, WinTall = 0.45f, Doors = new[] { 6.05f }, LeftDoorOnly = true, Exits = new float[0], Holds = new float[0], CabinTo = 17.0f,
            WingD = 10.0f, WingY = 1.46f, Sweep = 31, Rise = 3, Span = 13.0f, Root = 6.4f, KinkX = 4.6f, Kink = 4.0f, Tip = 1.25f, Winglet = 1.35f,
            EngineX = 2.12f, EngineY = 2.86f, EngineR = 0.56f, EngineLong = 3.1f, EngineD = 16.1f,
            FinD = 18.2f, FinRoot = 4.7f, FinTip = 2.5f, FinTop = 7.94f, FinSweep = 41, TailD = 20.9f, TailRoot = 2.9f, TailTip = 1.15f, TailSpan = 3.95f, TailY = 5.05f, TailBack = 0.60f, TailRise = -0.10f,
            GearX = 2.05f, WheelR = 0.42f, HingeY = 1.55f, NoseGear = 10.9f, NoseR = 0.27f, TitleD = 11.4f, TitleWide = 4.4f, TitleTall = 0.46f, TitleAt = 45,
        };

        // ---------- Regional ----------

        public static readonly AirSpec Dash = new AirSpec
        {
            Id = "dash8", Name = "Dash 8 Q400", Power = Drive.Props, PropR = 2.05f, Blades = 6, HighWing = true, HighTail = true, GlassFrom = 0.38f, GlassTo = 0.66f,
            Length = 32.83f, Half = 1.35f, Belly = 1.10f, Tall = 2.70f, NoseD = 15.4f, NoseLen = 4.6f, TailLen = 9.2f,
            WindowsFrom = 5.4f, WindowsTo = 22.42f, Pitch = 0.74f, WinTop = 0.60f, WinLow = 0.16f, WinWide = 0.21f, WinTall = 0.45f, Doors = new[] { 4.72f, 23.2f }, Exits = new float[0], Holds = new[] { 24.8f },
            WingD = 13.4f, WingY = 3.62f, Sweep = 3, Rise = 2, Span = 14.21f, Root = 2.95f, KinkX = 5.2f, Kink = 2.85f, Tip = 1.55f, Winglet = 0,
            EngineX = 4.40f, EngineY = 3.28f, EngineR = 0.68f, EngineLong = 7.2f, EngineAhead = 2.7f,
            FinD = 26.2f, FinRoot = 4.7f, FinTip = 2.8f, FinTop = 8.34f, FinSweep = 30, TailD = 29.0f, TailRoot = 2.35f, TailTip = 1.45f, TailSpan = 4.64f, TailY = 8.34f, TailBack = 0.10f, TailRise = 0,
            GearX = 4.40f, WheelR = 0.44f, HingeY = 2.75f, NoseGear = 13.94f, NoseR = 0.28f, TitleD = 8.2f, TitleWide = 5.0f, TitleTall = 0.55f, TitleAt = 50,
        };

        public static readonly AirSpec CRJ = new AirSpec
        {
            Id = "crj7", Name = "CRJ-700", Power = Drive.Tail, HighTail = true, GlassFrom = 0.44f, GlassTo = 0.70f,
            Length = 32.33f, Half = 1.345f, Belly = 1.18f, Tall = 2.69f, NoseD = 17.1f, NoseLen = 5.0f, TailLen = 8.8f,
            WindowsFrom = 6.2f, WindowsTo = 20.42f, Pitch = 0.79f, WinTop = 0.60f, WinLow = 0.18f, WinWide = 0.20f, WinTall = 0.45f, Doors = new[] { 5.35f, 21.2f }, Exits = new[] { 14.1f }, Holds = new[] { 23.0f },
            WingD = 14.4f, WingY = 1.52f, Sweep = 27, Rise = 2.5f, Span = 11.62f, Root = 5.4f, KinkX = 4.3f, Kink = 3.7f, Tip = 1.3f, Winglet = 1.25f,
            EngineX = 2.45f, EngineY = 2.88f, EngineR = 0.72f, EngineLong = 3.9f, EngineD = 22.4f,
            FinD = 25.3f, FinRoot = 4.9f, FinTip = 3.0f, FinTop = 7.57f, FinSweep = 40, TailD = 28.7f, TailRoot = 2.8f, TailTip = 1.25f, TailSpan = 4.27f, TailY = 7.57f, TailBack = 0.55f, TailRise = 0,
            GearX = 2.05f, WheelR = 0.42f, HingeY = 1.55f, NoseGear = 14.9f, NoseR = 0.24f, TitleD = 9.6f, TitleWide = 5.0f, TitleTall = 0.52f, TitleAt = 47,
        };

        public static readonly AirSpec A220 = new AirSpec
        {
            Id = "a220", Name = "Airbus A220", GlassFrom = 0.32f, GlassTo = 0.61f,
            Length = 38.71f, Half = 1.75f, Belly = 1.52f, Tall = 3.72f, NoseD = 18.6f, NoseLen = 5.5f, TailLen = 12.4f,
            WindowsFrom = 6.9f, WindowsTo = 30.1f, Pitch = 0.80f, WinTop = 0.68f, WinLow = 0.16f, WinWide = 0.22f, Doors = new[] { 5.3f, 31.1f }, Exits = new[] { 16.6f }, Holds = new[] { 9.6f, 25.6f },
            WingD = 13.8f, WingY = 2.14f, Sweep = 27, Rise = 5.4f, Span = 17.0f, Root = 6.7f, KinkX = 6.0f, Kink = 4.3f, Tip = 1.5f, Winglet = 1.55f,
            EngineX = 5.35f, EngineY = 1.78f, EngineR = 1.08f, EngineLong = 4.0f, EngineAhead = 3.5f,
            FinD = 30.0f, FinRoot = 6.0f, FinTip = 2.2f, FinTop = 11.5f, FinSweep = 37, TailD = 32.6f, TailRoot = 3.8f, TailTip = 1.3f, TailSpan = 6.1f, TailY = 4.70f,
            GearX = 3.36f, WheelR = 0.53f, NoseGear = 13.6f, NoseR = 0.36f, TitleD = 9.9f, TitleWide = 7.6f, TitleTall = 0.88f,
        };

        // ---------- Airliners ----------

        public static AirSpec Max8 => max8 ??= Medium.With("max8", "737 MAX 8", s => { s.Split = true; s.Chevrons = true; s.Winglet = 2.55f; s.EngineR = 1.12f; s.EngineAhead = 4.15f; s.EngineY = 1.70f; s.EngineLong = 4.5f; s.Span = 17.1f; }); static AirSpec max8;
        public static AirSpec A321 => a321 ??= A320.With("a321", "Airbus A321", s => { s.Stretch(4.27f, 2.67f); s.WindowsTo = 7.0f + 0.533f * 55; s.Doors = new[] { 5.2f, 37.34f }; s.Exits = new[] { 13.7f, 23.6f }; s.Holds = new[] { 10.4f, 31.5f }; s.TitleD = 11; }); static AirSpec a321;

        public static readonly AirSpec B757 = new AirSpec
        {
            Id = "757", Name = "Boeing 757", GlassFrom = 0.34f, GlassTo = 0.63f,
            Length = 47.32f, Half = 1.88f, Belly = 1.98f, Tall = 4.01f, NoseD = 24.0f, NoseLen = 5.9f, TailLen = 14.6f,
            WindowsFrom = 6.75f, WindowsTo = 37.23f, Pitch = 0.508f, Doors = new[] { 5.4f, 14.4f, 38.4f }, Exits = new[] { 22.6f }, Holds = new[] { 11.2f, 31.0f },
            WingD = 17.6f, WingY = 2.62f, Sweep = 27, Rise = 5.2f, Span = 18.6f, Root = 8.3f, KinkX = 6.6f, Kink = 5.4f, Tip = 1.75f, Winglet = 2.5f,
            EngineX = 6.50f, EngineY = 2.06f, EngineR = 1.16f, EngineLong = 5.0f, EngineAhead = 3.9f,
            FinD = 37.0f, FinRoot = 7.2f, FinTip = 2.5f, FinTop = 13.56f, FinSweep = 37, TailD = 40.2f, TailRoot = 4.7f, TailTip = 1.6f, TailSpan = 7.6f, TailY = 5.30f,
            GearX = 3.66f, WheelR = 0.50f, HingeY = 2.5f, NoseGear = 18.29f, NoseR = 0.39f, LegWheels = 4, TitleD = 10.6f, TitleWide = 8.6f,
        };

        // ---------- Big jets ----------

        public static readonly AirSpec B767 = new AirSpec
        {
            Id = "767", Name = "Boeing 767", GlassFrom = 0.29f, GlassTo = 0.55f,
            Length = 54.94f, Half = 2.515f, Belly = 2.02f, Tall = 5.35f, NoseD = 28.2f, NoseLen = 8.0f, TailLen = 18.2f,
            WindowsFrom = 9.0f, WindowsTo = 42.6f, Pitch = 0.56f, WinTop = 0.80f, WinLow = 0.32f, WinWide = 0.27f, Doors = new[] { 7.4f, 18.4f, 43.9f }, Exits = new[] { 27.6f }, Holds = new[] { 13.2f, 36.0f },
            WingD = 20.2f, WingY = 2.86f, Sweep = 31.5f, Rise = 6, Span = 23.79f, Root = 10.4f, KinkX = 7.9f, Kink = 6.5f, Tip = 1.95f, Winglet = 2.9f,
            EngineX = 7.92f, EngineY = 2.22f, EngineR = 1.37f, EngineLong = 5.6f, EngineAhead = 4.5f,
            FinD = 42.8f, FinRoot = 8.7f, FinTip = 2.8f, FinTop = 15.85f, FinSweep = 38, TailD = 46.4f, TailRoot = 5.9f, TailTip = 1.8f, TailSpan = 9.31f, TailY = 6.10f,
            GearX = 4.65f, WheelR = 0.58f, HingeY = 2.7f, NoseGear = 22.76f, NoseR = 0.47f, LegWheels = 4, TitleD = 13.2f, TitleWide = 9.6f, TitleTall = 1.2f, TitleAt = 45,
        };

        public static readonly AirSpec A330 = new AirSpec
        {
            Id = "a330", Name = "Airbus A330", GlassFrom = 0.28f, GlassTo = 0.54f,
            Length = 63.66f, Half = 2.82f, Belly = 2.05f, Tall = 5.64f, NoseD = 32.1f, NoseLen = 8.2f, TailLen = 21,
            WindowsFrom = 8.9f, WindowsTo = 48.875f, Pitch = 0.533f, WinTop = 0.78f, WinLow = 0.34f, WinWide = 0.27f, Doors = new[] { 7.3f, 19.8f, 35.6f, 50.4f }, Exits = new float[0], Holds = new[] { 14.0f, 43.0f },
            WingD = 22.4f, WingY = 2.92f, Sweep = 31.5f, Rise = 6, Span = 30.15f, Root = 11.4f, KinkX = 9.5f, Kink = 7.5f, Tip = 2.2f, Winglet = 2.0f,
            EngineX = 9.37f, EngineY = 2.36f, EngineR = 1.52f, EngineLong = 6.3f, EngineAhead = 4.9f,
            FinD = 50.0f, FinRoot = 9.0f, FinTip = 3.1f, FinTop = 16.79f, FinSweep = 41, TailD = 53.6f, TailRoot = 6.2f, TailTip = 2.0f, TailSpan = 9.7f, TailY = 6.40f,
            GearX = 5.34f, WheelR = 0.69f, HingeY = 2.75f, NoseGear = 25.38f, NoseR = 0.52f, LegWheels = 4, TitleD = 14.0f, TitleWide = 10.4f, TitleTall = 1.3f, TitleAt = 45,
        };

        public static readonly AirSpec B777 = new AirSpec
        {
            Id = "777", Name = "Boeing 777", GlassFrom = 0.27f, GlassTo = 0.52f,
            Length = 73.86f, Half = 3.10f, Belly = 2.30f, Tall = 6.20f, NoseD = 37.1f, NoseLen = 9.2f, TailLen = 22.5f,
            WindowsFrom = 9.9f, WindowsTo = 59.682f, Pitch = 0.533f, WinTop = 0.86f, WinLow = 0.36f, WinWide = 0.27f, Doors = new[] { 8.1f, 19.2f, 32.6f, 46.6f, 61.2f }, Exits = new float[0], Holds = new[] { 14.8f, 52.0f },
            WingD = 25.4f, WingY = 3.15f, Sweep = 34, Rise = 7, Span = 32.4f, Root = 13.8f, KinkX = 10.4f, Kink = 8.4f, Tip = 1.2f, Winglet = 0,
            EngineX = 9.60f, EngineY = 2.62f, EngineR = 1.94f, EngineLong = 7.0f, EngineAhead = 5.6f,
            FinD = 58.4f, FinRoot = 10.8f, FinTip = 3.5f, FinTop = 18.7f, FinSweep = 40, TailD = 62.4f, TailRoot = 7.4f, TailTip = 2.1f, TailSpan = 10.75f, TailY = 7.0f,
            GearX = 5.49f, WheelR = 0.67f, HingeY = 3.0f, NoseGear = 31.22f, NoseR = 0.55f, LegWheels = 6, TitleD = 16, TitleWide = 12, TitleTall = 1.45f, TitleAt = 45,
        };

        // ---------- Freight, and one more ----------

        public static AirSpec F737 => f737 ??= Medium.Freighter("737f", "737 Freighter"); public static AirSpec F767 => f767 ??= B767.Freighter("767f", "767 Freighter"); public static AirSpec F747 => f747 ??= Jumbo.Freighter("747f", "747 Freighter"); static AirSpec f737, f767, f747;

        public static readonly AirSpec Concorde = new AirSpec
        {
            Id = "conc", Name = "Concorde", Delta = true, GlassFrom = 0.60f, GlassTo = 0.80f,
            Length = 61.66f, Half = 1.44f, Belly = 3.70f, Tall = 3.32f, NoseD = 35.6f, NoseLen = 12.4f, TailLen = 16,
            WindowsFrom = 13.8f, WindowsTo = 44.52f, Pitch = 0.80f, WinTop = 0.50f, WinLow = 0.22f, WinWide = 0.17f, WinTall = 0.45f, Doors = new[] { 12.4f, 28.4f, 45.6f }, Exits = new float[0], Holds = new[] { 47.4f },
            WingD = 17.0f, WingY = 3.98f, Sweep = 66, Rise = -1, Span = 12.8f, Root = 37, KinkX = 6.2f, Kink = 18.4f, Tip = 2.6f, Winglet = 0, WingThick = 0.22f,
            EngineX = 5.30f, EngineY = 2.92f, EngineR = 0.72f, EngineLong = 13.4f, EngineAhead = 0,
            FinD = 47.6f, FinRoot = 10.6f, FinTip = 2.9f, FinTop = 12.2f, FinSweep = 47, TailD = 54, TailRoot = 1, TailTip = 0.5f, TailSpan = 0.6f, TailY = 6,
            GearX = 3.86f, WheelR = 0.60f, HingeY = 3.5f, NoseGear = 18.19f, NoseR = 0.40f, LegWheels = 4, TitleD = 17.6f, TitleWide = 7, TitleTall = 0.8f, TitleAt = 48,
        };

        /// Where Concorde's wing begins, going out from the body: a long slim shoulder, then out to the tip.
        public static readonly Vector2[] Ogive = { new Vector2(0, 14.4f), new Vector2(1.44f, 17.0f), new Vector2(1.9f, 20.6f), new Vector2(2.6f, 24.6f), new Vector2(3.6f, 28.6f), new Vector2(4.8f, 32.2f), new Vector2(6.2f, 35.8f), new Vector2(8.0f, 39.8f), new Vector2(10.0f, 43.8f), new Vector2(11.6f, 47.4f), new Vector2(12.8f, 51.4f) };
    }
}
