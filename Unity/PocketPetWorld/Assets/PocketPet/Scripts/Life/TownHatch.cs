using UnityEngine;

namespace PocketPet
{
    /// The ways into Hangar Zero from up here, none of which look like anything: two leaves of lawn between the west
    /// taxiway and the west runway with a jet lift under them, a fuel tank by the airfield fence that has no fuel in it,
    /// and a steel shutter in the wall of the truck tunnel. LifeHangar.cs and LifeHangarRoads.cs open them.
    public partial class Town
    {
        /// The middle of the hatch. The plate under it is Workplace.PlateW by PlateL, and a jet comes up facing north.
        public static readonly Vector3 HatchAt = new Vector3(-69, 0, 890);
        const float HatchX = Workplace.PlateW / 2 + 0.3f, HatchZ = Workplace.PlateL / 2 + 0.3f;
        /// The hole in the grass (CargoTunnel.Around leaves it out of every sheet of ground there).
        public static readonly Rect HatchCut = Rect.MinMaxRect(HatchAt.x - HatchX, HatchAt.z - HatchZ, HatchAt.x + HatchX, HatchAt.z + HatchZ);
        /// How far down the shaft under it goes: a round number of bands, so it lines up with the one below.
        public const float HatchDeep = 24;
        static Transform hatchWest, hatchEast; static Light[] hatchLamps;
        public static Transform HatchPlate { get; private set; }

        /// The tank that isn't one, its sliding stone and where you stand in front of it. It opens to the south.
        public static readonly Vector3 TankAt = new Vector3(-5, 0, 798.6f);
        public static Transform TankDoor, TankInner; public static Vector3 TankDoorHome;

        /// The shutter in the truck tunnel's west wall: its foot in the middle of the opening.
        public const float ShutterS = 124; public static readonly Vector3 ShutterAt = CargoTunnel.At(ShutterS, CargoTunnel.Wall);
        public static Transform TruckShutter { get; private set; }

        void Hatches()
        {
            var g = new GameObject("Jet hatch").transform; g.SetParent(AirRoot, false); var k = new Kit(); var dark = Shapes.Mat(Shapes.Hex("#15181B"), 0.3f); var steel = Sf("brushed", "#7C858C"); var rim = Look.Concrete(0.4f);
            Workplace.JetShaft(k, HatchAt + V(0, -HatchDeep, 0), HatchDeep - 0.36f, 0); k.Box(dark, HatchAt + V(0, -HatchDeep - 0.1f, 0), V(HatchX * 2, 0.2f, HatchZ * 2), 0, 0.5f); k.Build(g, "Jet shaft", false);
            // The leaves: grass on top, ribs and lamps underneath, hinged along their outer edges.
            Transform Leaf(int side)
            {
                var d = new Kit(); var grass = Look.Lawn(0.35f); var yellow = Shapes.Mat(Shapes.Hex("#E3B32E"), 0.35f); var glow = Shapes.Glow(Shapes.Hex("#7FD0FF")); float x0 = side < 0 ? 0 : -HatchX, x1 = x0 + HatchX, mid = (x0 + x1) / 2;
                d.Ground(grass, Rect.MinMaxRect(x0, -HatchZ, x1, HatchZ), 0.008f, 0.12f); d.Box(rim, V(mid, -0.12f, 0), V(HatchX, 0.24f, HatchZ * 2), 0, 0.5f, false, true);
                for (int i = 0; i < 6; i++) d.Box(steel, V(mid, -0.28f, -HatchZ + 1 + i * (HatchZ * 2 - 2) / 5), V(HatchX - 0.3f, 0.12f, 0.22f), 0, 0.5f, true, true);
                float inner = side < 0 ? x1 : x0; for (int i = 0; i < 24; i++) d.Box(i % 2 == 0 ? yellow : dark, V(inner + side * 0.16f, -0.25f, -HatchZ + (i + 0.5f) * HatchZ / 12), V(0.3f, 0.03f, HatchZ / 12), 0, 0.5f, true, true);
                d.Box(glow, V(mid, -0.262f, 0), V(0.1f, 0.05f, HatchZ * 2 - 1.4f), 0, 0.5f, true, true);
                var t = d.Build(g, side < 0 ? "West leaf" : "East leaf", false).transform; t.position = HatchAt + V(side * HatchX, 0, 0); return t;
            }
            hatchWest = Leaf(-1); hatchEast = Leaf(1); HatchPlate = Workplace.MakePlate(g); HatchPlate.position = HatchAt + V(0, -HatchDeep + 0.4f, 0); HatchPlate.gameObject.SetActive(false);
            hatchLamps = new Light[2]; for (int i = 0; i < 2; i++) { var l = new GameObject("Hatch light").AddComponent<Light>(); l.transform.SetParent(g, false); l.transform.position = HatchAt + V(i == 0 ? -5 : 5, -5, 0); l.type = LightType.Point; l.range = 18; l.intensity = 11; l.color = Shapes.Hex("#9FD4FF"); l.shadows = LightShadows.None; l.enabled = false; hatchLamps[i] = l; }
            FuelTank(TankAt); TruckShutter = Workplace.MakeShutter(g); TruckShutter.SetPositionAndRotation(ShutterAt + V(-0.02f, 0, 0), Quaternion.Euler(0, 90, 0));
        }

        static float hatchAt, hatchMown;
        /// 0 is a lawn, 1 is a hole with two walls of grass beside it.
        public static void OpenHatch(float t)
        {
            if (hatchWest == null) return; if (t != hatchAt && Time.time > hatchMown) { hatchMown = Time.time + 0.3f; Meadow.Again(); } if (t != hatchAt && (t <= 0 || t >= 1)) Meadow.Again(); hatchAt = t; float a = Mathf.SmoothStep(0, 1, t) * 94; hatchWest.rotation = Quaternion.Euler(0, 0, a); hatchEast.rotation = Quaternion.Euler(0, 0, -a); foreach (var l in hatchLamps) l.enabled = t > 0;
        }

        /// A squat white tank with a ladder and a warning on it. Inside is the same round room as under the statue.
        void FuelTank(Vector3 at)
        {
            var k = new Kit(); var white = Sf("stucco", "#D9DCD8", 0.5f); var steel = Sf("brushed", "#8C949B"); var red = Shapes.Mat(Shapes.Hex("#B23A2E"), 0.4f); var dark = Shapes.Mat(Shapes.Hex("#24282C"), 0.4f); var pad = Look.Concrete(0.4f); const float R = 2.0f, H = 3.2f;
            // Angles run from +x toward +z, so 270 is south. The gap is as wide as the stone that fills it.
            k.Disc(pad, at + V(0, 0.03f, 0), 3.0f, 28); k.Ring(pad, at, 3.0f, 0.03f, 28); k.Ring(white, at, R, H, 30, 270 + 21, 270 + 339); k.Cyl(white, at + V(0, H, 0), R, 0.05f, 36); k.Dome(white, at + V(0, H + 0.05f, 0), R, 0.55f, 36, 5); k.Ring(red, at + V(0, 2.05f, 0), R + 0.012f, 0.34f, 30, 270 + 21, 270 + 339); k.Ring(steel, at + V(0, H - 0.08f, 0), R + 0.05f, 0.14f, 36); k.Ring(steel, at + V(0, 0.03f, 0), R + 0.04f, 0.12f, 30, 270 + 21, 270 + 339);
            Workplace.PlateWall(k, at, 3, true, 180); Workplace.Plate(k, at); for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12, b = (i + 1) * Mathf.PI / 12; k.Tri(dark, at + V(0, 3, 0), at + V(Mathf.Cos(a) * R, 3, Mathf.Sin(a) * R), at + V(Mathf.Cos(b) * R, 3, Mathf.Sin(b) * R), Vector2.zero, Vector2.up, Vector2.right); }
            foreach (int s in new[] { -1, 1 }) k.Box(white, at + V(s * 0.68f, 1.5f, -1.6f), V(0.14f, 3, 0.62f), 0, 0.5f); k.Box(white, at + V(0, 2.78f, -1.62f), V(1.4f, 0.44f, 0.6f), 0, 0.5f, true, true);
            // A ladder, a vent and the pipe that goes nowhere.
            foreach (int s in new[] { -1, 1 }) k.Tube(steel, at + V(R + 0.16f, 0.1f, s * 0.22f), at + V(R + 0.16f, H + 0.5f, s * 0.22f), 0.025f, 7); for (int i = 0; i < 10; i++) k.Tube(steel, at + V(R + 0.16f, 0.35f + i * 0.32f, -0.22f), at + V(R + 0.16f, 0.35f + i * 0.32f, 0.22f), 0.018f, 6);
            var dome = Rooftops.Add(new Rect(at.x - 1.1f, at.z - 1.1f, 2.2f, 2.2f), H + 0.5f, 0); Rooftops.Block(dome, at.x + 0.5f, at.z + 0.3f, 0.1f, 0.1f);
            Rooftops.Add(new Rooftops.Climb { A = at + V(R + 0.46f, 0, 0), B = at + V(R + 0.46f, H + 0.2f, 0), Foot = at + V(R + 0.8f, 0, 0), Land = at + V(0.95f, H + 0.5f, -0.3f), Yaw = 270, High = dome });
            k.Tube(steel, at + V(0.5f, H + 0.5f, 0.3f), at + V(0.5f, H + 1.2f, 0.3f), 0.08f, 10); k.Cyl(steel, at + V(0.5f, H + 1.2f, 0.3f), 0.16f, 0.1f, 14); k.Tube(red, at + V(-R - 0.1f, 0.5f, 0.4f), at + V(-R - 0.9f, 0.5f, 0.4f), 0.07f, 10); k.Tube(red, at + V(-R - 0.9f, 0.5f, 0.4f), at + V(-R - 0.9f, 0, 0.4f), 0.07f, 10); k.Tube(dark, at + V(-R - 0.55f, 0.5f, 0.4f), at + V(-R - 0.55f, 0.78f, 0.4f), 0.025f, 7); k.Cyl(dark, at + V(-R - 0.55f, 0.78f, 0.4f), 0.13f, 0.03f, 14);
            k.Build(AirRoot, "Fuel tank"); Sign(at + V(-1.18f, 1.5f, -1.74f), 180 + 36, "EMPTY", "#B23A2E", 0.62f, 0.2f, AirRoot); Sign(at + V(1.18f, 1.5f, -1.74f), 180 - 36, "TANK 0", "#20262B", 0.66f, 0.2f, AirRoot);
            var d = new Kit(); for (int i = 0; i < 4; i++) { float a = (249 + i * 10.5f) * Mathf.Deg2Rad, b = (249 + (i + 1) * 10.5f) * Mathf.Deg2Rad; Vector3 E(float q, float y, float r) => V(Mathf.Cos(q) * r, y, Mathf.Sin(q) * r); foreach (var (m, y0, y1, r) in new[] { (white, 0f, 2.6f, R - 0.02f), (red, 2.05f, 2.39f, R - 0.008f) }) d.Quad(m, E(a, y0, r), E(a, y1, r), E(b, y1, r), E(b, y0, r), new Vector2(i, y0), new Vector2(i, y1), new Vector2(i + 1, y1), new Vector2(i + 1, y0)); }
            TankDoor = d.Build(AirRoot, "Tank slab", false).transform; TankDoor.position = at; TankDoorHome = TankDoor.localPosition; TankInner = Workplace.PlateDoor(AirRoot, 180).transform; TankInner.position = at;
            var lamp = new GameObject("Tank light").AddComponent<Light>(); lamp.transform.SetParent(AirRoot, false); lamp.transform.position = at + V(0, 2.4f, 0); lamp.type = LightType.Point; lamp.range = 4; lamp.intensity = 1.7f; lamp.color = Shapes.Hex("#8FB4FF"); lamp.shadows = LightShadows.None;
            var block = new Rect(at.x - 2.1f, at.z - 2.1f, 4.2f, 4.2f); Solids.Add(block); Car.Solids.Add(block);
        }

        /// The room behind the shutter, and the steel round it on the tunnel side.
        void TruckBay(Transform on)
        {
            var k = new Kit(); var steel = Sf("brushed", "#7C858C"); var dark = Shapes.Mat(Shapes.Hex("#22272C"), 0.4f); var yellow = Shapes.Mat(Shapes.Hex("#E3B32E"), 0.35f); var at = ShutterAt; const float w = Workplace.TruckW;
            Workplace.TruckRoom(k, at, 90, 0); foreach (int s in new[] { -1, 1 }) k.Box(steel, at + V(0.05f, 2.35f, s * (w / 2 + 0.06f)), V(0.3f, 4.7f, 0.3f), 0, 0.5f, true, true); k.Box(steel, at + V(0.05f, 4.78f, 0), V(0.34f, 0.44f, w + 0.4f), 0, 0.5f, true, true);
            for (int i = 0; i < 16; i++) k.Box(i % 2 == 0 ? yellow : dark, at + V(0.232f, 4.66f, -w / 2 + (i + 0.5f) * w / 16), V(0.02f, 0.13f, w / 16), 0, 0.5f, true, true); k.Build(on, "Truck lift"); Workplace.TruckBands(on, at, 90);
            Sign(at + V(0.24f, 4.88f, 0), 90, "SERVICE BAY 7  ·  SNOW PLOWS ONLY", "#5E3FA8", 4.2f, 0.2f, on);
            var l = new GameObject("Truck lift light").AddComponent<Light>(); l.transform.SetParent(on, false); l.transform.position = at + V(-5.2f, 4.2f, 0); l.type = LightType.Point; l.range = 9; l.intensity = 8; l.color = Shapes.Hex("#FFE3B5"); l.shadows = LightShadows.None;
        }
    }
}
