using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The secret room behind the bookcase: a dark slatwall gun wall with a light strip, an
    /// armor rack, an ammo bench, a big floor safe, a desk with the police scanner and the
    /// door camera screens, a drone pad and a disguise wardrobe with a mirror.
    public partial class Workplace
    {
        /// One model per gun on the wall; Life shows the ones you own.
        public readonly List<GameObject> GunShown = new List<GameObject>();
        public readonly List<GameObject> GunEmpty = new List<GameObject>();
        public Thing GunWall, ArmorRack, AmmoBench, Safe, Scanner, Monitors, DronePad, Wardrobe;
        public Transform Drone;
        public Vector3 DroneHome => P(11, 0.12f, 4.2f);

        void GunRoom()
        {
            var dark = Shapes.Mat(Shapes.Hex("#15171C"), 0.2f);
            var slat = Shapes.Mat(Shapes.Hex("#22252C"), 0.35f);
            var steel = Shapes.Mat(Shapes.Hex("#7E858F"), 0.85f);
            var gunmetal = Shapes.Mat(Shapes.Hex("#3A3F48"), 0.7f);
            var red = Shapes.Glow(Shapes.Hex("#E5484D"));
            var amber = Shapes.Glow(Shapes.Hex("#F2A93B"));
            var wood = Look.Wood("#5A3E2B", 1);
            var concrete = Look.Concrete(0.8f);

            Shapes.Box(root, P(W / 2, -0.26f, D / 2), V(W + 1.2f, 0.5f, D + 1.2f), Shapes.Mat(Shapes.Hex("#1A1C21"), 0.3f), "Slab");
            Look.Ground(root, new Rect(O.x, O.z, W, D), 0.0f, Look.Tile("#24272E", "#1D1F25", 0.6f), "Floor");
            Shapes.Box(root, P(-0.15f, 1.6f, D / 2), V(0.3f, 3.2f, D + 0.3f), concrete, "Left wall");
            Shapes.Box(root, P(W + 0.15f, 1.6f, D / 2), V(0.3f, 3.2f, D + 0.3f), concrete, "Right wall");
            Shapes.Box(root, P(W / 2, 1.6f, D + 0.15f), V(W + 0.6f, 3.2f, 0.3f), concrete, "Back wall");
            Shapes.Box(root, P(W / 2, 0.15f, -0.1f), V(W + 0.6f, 0.3f, 0.2f), concrete, "Front curb");
            // A rug in the middle and red light strips along the top of the walls.
            Shapes.Box(root, P(9, 0.006f, 6.2f), V(7, 0.01f, 4.2f), Shapes.Mat(Shapes.Hex("#3B2A2A"), 0.1f), "Rug");
            Shapes.Box(root, P(W / 2, 2.95f, D - 0.02f), V(W, 0.05f, 0.05f), red, "Strip");
            foreach (var x in new[] { 0.02f, W - 0.02f }) Shapes.Box(root, P(x, 2.95f, D / 2), V(0.05f, 0.05f, D), red, "Strip");
            foreach (var p in new[] { V(4.5f, 3.0f, 4), V(13.5f, 3.0f, 4), V(4.5f, 3.0f, 9.5f), V(13.5f, 3.0f, 9.5f), V(9, 3.0f, 8.5f) })
            {
                var l = new GameObject("Light").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.position = O + p;
                l.type = LightType.Point; l.range = 9; l.intensity = 0.95f; l.color = Shapes.Hex("#FFE6C7"); l.shadows = LightShadows.None;
            }

            // ----- The gun wall on the back wall -----
            Shapes.Box(root, P(9, 1.65f, D - 0.06f), V(7.4f, 2.5f, 0.06f), dark, "Gun wall");
            for (int i = 0; i < 9; i++) Shapes.Box(root, P(9, 0.6f + i * 0.27f, D - 0.1f), V(7.2f, 0.04f, 0.03f), slat, "Slat");
            Shapes.Box(root, P(9, 2.95f, D - 0.12f), V(7.4f, 0.05f, 0.05f), amber, "Wall light");
            var wallLight = new GameObject("Gun wall light").AddComponent<Light>();
            wallLight.transform.SetParent(root, false);
            wallLight.transform.position = P(9, 2.6f, D - 1.2f);
            wallLight.type = LightType.Spot; wallLight.spotAngle = 110; wallLight.range = 6; wallLight.intensity = 2.2f; wallLight.color = Shapes.Hex("#FFD9A0");
            wallLight.transform.rotation = Quaternion.LookRotation(Vector3.forward * 0.4f + Vector3.down);
            for (int g = 0; g < Arms.Guns.Length; g++)
            {
                int col = g % 4, row = g / 4;
                var at = V(6.4f + col * 1.75f + row * 0.85f, row == 0 ? 2.25f : 1.25f, D - 0.2f);
                var peg = Group("Peg " + g, at);
                Shapes.Box(peg.transform, V(-0.25f, 0.18f, 0.05f), V(0.06f, 0.06f, 0.12f), steel, "Hook");
                Shapes.Box(peg.transform, V(0.25f, 0.18f, 0.05f), V(0.06f, 0.06f, 0.12f), steel, "Hook");
                var shown = new GameObject("Shown");
                shown.transform.SetParent(peg.transform, false);
                var model = Arms.Make(shown.transform, g, 2.3f);
                model.transform.localRotation = Quaternion.Euler(0, 90, 0);
                model.transform.localPosition = V(-0.5f, -0.05f, -0.02f);
                GunShown.Add(shown);
                // An outline where a gun you don't own yet would hang.
                var empty = Shapes.Box(peg.transform, V(0, 0.02f, 0.02f), V(0.9f, 0.3f, 0.01f), Shapes.Mat(Shapes.Hex("#2D3038"), 0.2f), "Outline");
                GunEmpty.Add(empty);
            }
            Town.Sign(P(9, 3.15f, D - 0.03f), 180, "THE ARMORY", "#E5484D", 2.6f, 0.5f, root);
            var gw = Group("Gun wall thing", V(9, 0, D - 0.3f));
            var gwBox = gw.AddComponent<BoxCollider>(); gwBox.center = V(0, 1.6f, 0); gwBox.size = V(7.2f, 2.4f, 0.4f);
            GunWall = MakeThing(gw, "gunwall", "Gun wall", V(9, 0, 10.4f), 0);
            Block(V(9, 0, D - 0.3f), 0, V(7.4f, 2, 0.4f));

            // ----- Armor rack, back right -----
            var rack = Group("Armor rack", V(14.6f, 0, 11.2f));
            Shapes.Box(rack.transform, V(0, 0.05f, 0), V(2.2f, 0.1f, 0.7f), gunmetal, "Base");
            for (int i = 0; i < 2; i++)
            {
                float x = -0.55f + i * 1.1f;
                Shapes.Cylinder(rack.transform, V(x, 0.6f, 0), V(0.06f, 0.5f, 0.06f), steel, "Pole");
                Shapes.RoundedBox(rack.transform, V(x, 1.35f, 0), V(0.5f, 0.6f, 0.28f), Shapes.Mat(Shapes.Hex("#C9C2B8"), 0.2f), "Torso", false, 0.08f);
                Shapes.RoundedBox(rack.transform, V(x, 1.32f, -0.03f), V(0.56f, 0.5f, 0.3f), Shapes.Mat(Shapes.Hex(i == 0 ? "#8A7A5A" : "#2A2D33"), 0.3f), "Vest", false, 0.06f);
                Shapes.Box(rack.transform, V(x, 1.42f, -0.19f), V(0.32f, 0.12f, 0.02f), Shapes.Mat(Shapes.Hex("#1A1C20"), 0.2f), "Pouch");
            }
            // Helmets and a medkit cabinet on the wall.
            Shapes.Ball(root, P(16.6f, 2.05f, D - 0.2f), 0.34f, Shapes.Mat(Shapes.Hex("#2F3430"), 0.3f), "Helmet");
            Shapes.RoundedBox(root, P(16.6f, 1.25f, D - 0.18f), V(0.7f, 0.6f, 0.22f), Shapes.Mat(Shapes.Hex("#EDEFF3"), 0.4f), "Medkit cabinet", false, 0.05f);
            Shapes.Box(root, P(16.6f, 1.25f, D - 0.3f), V(0.24f, 0.07f, 0.02f), red, "Cross");
            Shapes.Box(root, P(16.6f, 1.25f, D - 0.3f), V(0.07f, 0.24f, 0.02f), red, "Cross");
            Block(V(14.6f, 0, 11.2f), 0, V(2.2f, 1.6f, 0.7f));
            ArmorRack = MakeThing(rack, "armorrack", "Armor rack", V(14.8f, 0, 10.0f), 0);

            // ----- Ammo bench, back left -----
            var bench = Group("Ammo bench", V(3.2f, 0, 11.2f));
            Shapes.Box(bench.transform, V(0, 0.92f, 0), V(2.6f, 0.08f, 0.8f), wood, "Top");
            foreach (var x in new[] { -1.2f, 1.2f }) Shapes.Box(bench.transform, V(x, 0.45f, 0), V(0.08f, 0.9f, 0.7f), gunmetal, "Leg");
            for (int i = 0; i < 4; i++)
                Shapes.Box(bench.transform, V(-0.9f + i * 0.5f, 1.06f, 0.1f), V(0.36f, 0.2f, 0.26f), Shapes.Mat(Shapes.Hex(Arms.Ammo[i].color), 0.3f), "Ammo box");
            Shapes.Box(bench.transform, V(0.9f, 1.0f, -0.15f), V(0.5f, 0.08f, 0.3f), steel, "Press");
            Shapes.Box(root, P(3.2f, 1.9f, D - 0.05f), V(2.6f, 1.0f, 0.04f), Shapes.Mat(Shapes.Hex("#3A2F25"), 0.2f), "Pegboard");
            Block(V(3.2f, 0, 11.2f), 0, V(2.6f, 1, 0.8f));
            AmmoBench = MakeThing(bench, "ammobench", "Ammo bench", V(3.2f, 0, 10.2f), 0);

            // ----- The floor safe on the right wall -----
            var safe = Group("Safe", V(17.2f, 0, 6.6f));
            Shapes.RoundedBox(safe.transform, V(0, 0.75f, 0), V(1.0f, 1.5f, 1.1f), Shapes.Mat(Shapes.Hex("#2E3138"), 0.6f), "Body", false, 0.05f);
            Shapes.Box(safe.transform, V(-0.51f, 0.75f, 0), V(0.03f, 1.3f, 0.9f), Shapes.Mat(Shapes.Hex("#3A3E46"), 0.75f), "Door");
            Shapes.Cylinder(safe.transform, V(-0.54f, 0.95f, 0.1f), V(0.22f, 0.02f, 0.22f), steel, "Dial").transform.localRotation = Quaternion.Euler(0, 0, 90);
            Shapes.Box(safe.transform, V(-0.55f, 0.6f, 0.1f), V(0.04f, 0.05f, 0.4f), steel, "Handle");
            Shapes.Box(safe.transform, V(-0.53f, 1.3f, -0.3f), V(0.01f, 0.04f, 0.04f), Shapes.Glow(Shapes.Hex("#3DDC97")), "Lamp");
            Block(V(17.2f, 0, 6.6f), 0, V(1.0f, 1.5f, 1.1f));
            Safe = MakeThing(safe, "safe", "Floor safe", V(16.0f, 0, 6.6f), 90);

            // ----- Desk with the scanner and the door camera screens -----
            var desk = Group("Desk", V(4.6f, 0, 6.2f));
            Shapes.Box(desk.transform, V(0, 0.76f, 0), V(2.8f, 0.06f, 0.9f), Shapes.Mat(Shapes.Hex("#1F2228"), 0.5f), "Top");
            foreach (var x in new[] { -1.3f, 1.3f }) Shapes.Box(desk.transform, V(x, 0.38f, 0), V(0.06f, 0.76f, 0.8f), steel, "Leg");
            for (int i = 0; i < 3; i++)
            {
                var screen = Shapes.Box(desk.transform, V(-0.8f + i * 0.8f, 1.3f + (i == 1 ? 0.08f : 0), 0.3f), V(0.72f, 0.44f, 0.04f), Shapes.Glow(Shapes.Hex(i == 1 ? "#5A7FA8" : "#3E5E4E")), "Screen");
                screen.transform.localRotation = Quaternion.Euler(0, (i - 1) * -14, 0);
                Shapes.Box(desk.transform, V(-0.8f + i * 0.8f, 0.92f, 0.32f), V(0.06f, 0.3f, 0.06f), gunmetal, "Stand");
            }
            var scan = Shapes.Box(desk.transform, V(1.05f, 0.88f, -0.15f), V(0.4f, 0.18f, 0.24f), Shapes.Mat(Shapes.Hex("#2B2B2B"), 0.4f), "Scanner");
            Shapes.Cylinder(desk.transform, V(1.18f, 1.12f, -0.1f), V(0.02f, 0.18f, 0.02f), gunmetal, "Antenna");
            Shapes.Box(desk.transform, V(0.98f, 0.9f, -0.28f), V(0.18f, 0.05f, 0.01f), amber, "Readout");
            Put(new[] { "chairDesk", "chairModernCushion", "chair" }, V(4.6f, 0, 5.3f), 0, V(0.6f, 1.0f, 0.6f), false);
            Block(V(4.6f, 0, 6.2f), 0, V(2.8f, 1, 0.9f));
            Monitors = MakeThing(desk, "monitors", "Camera screens", V(4.2f, 0, 5.0f), 0);
            var scanGo = Group("Scanner thing", V(5.7f, 0, 6.1f));
            var sc = scanGo.AddComponent<BoxCollider>(); sc.center = V(0, 0.9f, 0); sc.size = V(0.5f, 0.4f, 0.4f);
            Scanner = MakeThing(scanGo, "scanner", "Police scanner", V(5.6f, 0, 5.0f), 0);

            // ----- Drone pad -----
            Shapes.Cylinder(root, P(11, 0.02f, 4.2f), V(1.4f, 0.02f, 1.4f), Shapes.Mat(Shapes.Hex("#2A2D33"), 0.4f), "Pad");
            Shapes.Cylinder(root, P(11, 0.035f, 4.2f), V(1.0f, 0.01f, 1.0f), amber, "Pad ring");
            Shapes.Cylinder(root, P(11, 0.04f, 4.2f), V(0.9f, 0.012f, 0.9f), Shapes.Mat(Shapes.Hex("#2A2D33"), 0.4f), "Pad inner");
            var drone = new GameObject("Drone");
            drone.transform.SetParent(root, false);
            drone.transform.position = DroneHome;
            Shapes.RoundedBox(drone.transform, V(0, 0.08f, 0), V(0.34f, 0.12f, 0.34f), Shapes.Mat(Shapes.Hex("#E8EAEE"), 0.6f), "Body", false, 0.04f);
            Shapes.Ball(drone.transform, V(0, 0.03f, 0.16f), 0.08f, Shapes.Mat(Shapes.Hex("#111111"), 0.9f), "Camera");
            foreach (var (x, z) in new[] { (-0.26f, -0.26f), (0.26f, -0.26f), (-0.26f, 0.26f), (0.26f, 0.26f) })
            {
                var arm = Shapes.Box(drone.transform, V(x / 2, 0.1f, z / 2), V(0.04f, 0.03f, 0.38f), gunmetal, "Arm");
                arm.transform.localRotation = Quaternion.LookRotation(new Vector3(x, 0, z));
                Shapes.Cylinder(drone.transform, V(x, 0.14f, z), V(0.24f, 0.006f, 0.24f), Shapes.Mat(Shapes.Hex("#1A1C20"), 0.3f), "Rotor");
            }
            Shapes.Ball(drone.transform, V(0, 0.15f, -0.17f), 0.04f, red, "Tail light");
            Drone = drone.transform;
            var padGo = Group("Drone pad thing", V(11, 0, 4.2f));
            var pc = padGo.AddComponent<BoxCollider>(); pc.center = V(0, 0.2f, 0); pc.size = V(1.4f, 0.4f, 1.4f);
            DronePad = MakeThing(padGo, "dronepad", "Scout drone", V(11, 0, 3.0f), 0);

            // ----- Disguise wardrobe and mirror, front right -----
            var ward = Put(new[] { "bookcaseClosedWide", "bookcaseClosed" }, V(17.35f, 0, 2.6f), 270, V(0.6f, 2.0f, 1.4f), true);
            foreach (var (z, c) in new[] { (2.2f, "#6B4B3A"), (2.5f, "#2F3B52"), (2.8f, "#5C6B43"), (3.1f, "#8B2E2E") })
                Shapes.Box(root, P(17.0f, 1.3f, z), V(0.06f, 0.9f, 0.24f), Shapes.Mat(Shapes.Hex(c), 0.15f), "Coat");
            Shapes.Box(root, P(W - 0.05f, 1.2f, 4.4f), V(0.03f, 1.8f, 0.7f), Shapes.Mat(Shapes.Hex("#C9D6E3"), 0.95f), "Mirror");
            Shapes.Box(root, P(16.9f, 0.9f, 1.4f), V(0.5f, 0.06f, 0.5f), wood, "Hat shelf");
            Shapes.Cylinder(root, P(16.9f, 1.0f, 1.4f), V(0.3f, 0.08f, 0.3f), Shapes.Mat(Shapes.Hex("#2B2B2B"), 0.2f), "Cap");
            Wardrobe = MakeThing(ward, "wardrobe", "Disguise wardrobe", V(16.1f, 0, 2.8f), 90);

            // ----- The hidden door back up -----
            var door = Group("Hidden door", V(0.05f, 0, 2.2f));
            Shapes.Box(door.transform, V(0, 1.1f, 0), V(0.08f, 2.2f, 1.1f), wood, "Door");
            Shapes.Box(door.transform, V(0.02f, 2.3f, 0), V(0.1f, 0.18f, 1.4f), gunmetal, "Frame");
            Shapes.RoundedBox(door.transform, V(0.08f, 2.62f, 0), V(0.04f, 0.2f, 0.6f), Shapes.Glow(Shapes.Hex("#3DDC97")), "Exit sign", false, 0.02f);
            Exit = MakeThing(door, "exit", "Back through the bookcase", V(1.1f, 0, 2.2f), 270);
        }
    }
}
