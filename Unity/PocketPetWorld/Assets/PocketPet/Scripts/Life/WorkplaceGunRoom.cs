using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The hideout under the house. Stairs come down from the living room bookcase into a
    /// concrete bunker: a lit armory wall, an armor rack, an ammo bench, a real floor safe
    /// sunk in the concrete with a pallet of cash and product that grows with what you lock
    /// up, a command desk with the door camera and the police scanner, a planning table with
    /// a glowing city map, a cot to lay low, a drone pad and a disguise wardrobe.
    /// A round vault door on the left wall opens onto a 20 m service tunnel that runs west
    /// straight into the underground car vault, so you can walk from your guns to your cars.
    public partial class Workplace
    {
        /// Tunnel length and the room's size. The tunnel starts at the vault's east wall.
        public const float HideTunnel = 20, HideW = 18, HideD = 15;
        /// The tunnel runs along this line (z, room local) and lines up with the vault door.
        public const float TunnelZ = 3.0f;

        /// One model per gun on the wall; Life shows the ones you own.
        public readonly List<GameObject> GunShown = new List<GameObject>();
        public readonly List<GameObject> GunEmpty = new List<GameObject>();
        /// Cash bricks and product bricks on the pallet by the safe (Life shows how many).
        public readonly List<GameObject> CashBricks = new List<GameObject>();
        public readonly List<GameObject> ProductBricks = new List<GameObject>();
        public Thing GunWall, ArmorRack, AmmoBench, Safe, Scanner, Monitors, DronePad, Wardrobe, PlanTable, Cot, VaultDoor;
        /// The steel shutter at the far end of the tunnel (down until you own the vault).
        public GameObject TunnelShutter;
        public Transform Drone;
        public Vector3 DroneHome => R(9, 0.12f, 3.2f);
        /// Standing spots at both ends of the tunnel.
        public Vector3 TunnelRoomEnd => R(1.1f, 0, TunnelZ);
        public Vector3 TunnelVaultEnd => P(0.6f, 0, TunnelZ);

        /// The round vault door: 0 shut (it plugs the doorway, and you can't walk through),
        /// 1 swung open against the wall.
        public Transform RoundDoor { get; private set; }
        public float RoundDoorOpen { get; private set; } = -1;
        public void SetRoundDoor(float open)
        {
            open = Mathf.Clamp01(open);
            bool wasShut = RoundDoorOpen < 0.5f, shut = open < 0.5f;
            if (RoundDoorOpen >= 0 && wasShut == shut) { } else
                for (int z = 2; z <= 3; z++)
                    Grid.Block(new Vector2Int((int)O.x + (int)HideTunnel - 1, (int)O.z + z), shut);
            RoundDoorOpen = open;
            if (RoundDoor == null) return;
            float k = Mathf.SmoothStep(0, 1, open);
            RoundDoor.localPosition = Vector3.Lerp(V(-0.2f, 1.3f, 0), V(1.15f, 1.3f, 1.45f), k);
            RoundDoor.localRotation = Quaternion.Slerp(Quaternion.Euler(0, 90, 0), Quaternion.Euler(0, 20, 0), k);
        }

        /// Room-local position (the room starts where the tunnel ends).
        Vector3 R(float x, float y, float z) => O + new Vector3(HideTunnel + x, y, z);
        static Vector3 RL(float x, float y, float z) => new Vector3(HideTunnel + x, y, z);

        void GunRoom()
        {
            var dark = Shapes.Mat(Shapes.Hex("#15171C"), 0.2f);
            var slat = Shapes.Mat(Shapes.Hex("#22252C"), 0.35f);
            var steel = Shapes.Mat(Shapes.Hex("#7E858F"), 0.85f);
            var gunmetal = Shapes.Mat(Shapes.Hex("#3A3F48"), 0.7f);
            var brass = Shapes.Mat(Shapes.Hex("#B08D57"), 0.8f);
            var red = Shapes.Glow(Shapes.Hex("#E5484D"));
            var amber = Shapes.Glow(Shapes.Hex("#F2A93B"));
            var green = Shapes.Glow(Shapes.Hex("#3DDC97"));
            var hazard = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f);
            var wood = Look.Wood("#5A3E2B", 1);
            var concrete = Look.Concrete(0.8f);
            var earth = Shapes.Mat(Shapes.Hex("#2A2420"), 0.05f);
            float T = HideTunnel;
            entryAt = R(16.9f, 0, 0.9f);
            centerAt = R(9, 0, 7.6f);
            Dugout(-1.3f, T + HideW + 0.3f, false, true);

            // ================= THE TUNNEL =================
            // Only the corridor cells are walkable on this side.
            for (int x = 0; x < (int)T; x++)
                for (int z = 0; z < (int)D; z++)
                    if (z != 2 && z != 3) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z));
            Shapes.Box(root, P(T / 2 - 0.6f, -0.26f, TunnelZ), V(T + 1.4f, 0.5f, 3.4f), Shapes.Mat(Shapes.Hex("#1A1C21"), 0.3f), "Tunnel slab");
            Look.Ground(root, new Rect(O.x - 1.2f, O.z + TunnelZ - 1.4f, T + 1.2f, 2.8f), 0.0f, Look.Concrete(2.5f), "Tunnel floor");
            // Packed earth all around it: low in front (cut away so you can see in), full height behind.
            Shapes.Box(root, P(T / 2 - 0.6f, 0.2f, (TunnelZ - 1.55f) / 2 - 0.3f), V(T + 1.4f, 0.4f, TunnelZ - 1.55f + 0.6f), earth, "Earth front");
            Shapes.Box(root, P(T / 2 - 0.6f, 1.6f, (TunnelZ + 1.55f + D) / 2 + 0.3f), V(T + 1.4f, 3.2f, D - TunnelZ - 1.55f + 0.6f), earth, "Earth back");
            for (int i = 0; i < 14; i++)
            {
                float x = 0.8f + i * 1.4f, z = TunnelZ + 3.2f + (i * 37 % 9);
                Shapes.Ball(root, P(x, 3.2f, Mathf.Min(z, D - 0.5f)), 0.5f + (i * 13 % 5) * 0.12f, Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#3A332D" : "#463E36"), 0.1f), "Rock");
            }
            // The corridor walls: concrete on the back, a low lip in front.
            Shapes.Box(root, P(T / 2 - 0.6f, 1.5f, TunnelZ + 1.55f), V(T + 1.4f, 3.0f, 0.3f), concrete, "Tunnel wall");
            Shapes.Box(root, P(T / 2 - 0.6f, 0.25f, TunnelZ - 1.55f), V(T + 1.4f, 0.5f, 0.3f), concrete, "Tunnel lip");
            // Steel ribs, pipes, a cable tray, caged lamps.
            for (int i = 0; i < 9; i++)
            {
                float x = -0.4f + i * 2.5f;
                Shapes.Box(root, P(x, 1.5f, TunnelZ + 1.36f), V(0.22f, 3.0f, 0.1f), gunmetal, "Rib");
                Shapes.Box(root, P(x, 0.52f, TunnelZ - 1.36f), V(0.22f, 0.1f, 0.12f), gunmetal, "Rib foot");
            }
            var pipeA = Shapes.Cylinder(root, P(T / 2 - 0.6f, 2.55f, TunnelZ + 1.22f), V(0.16f, (T + 1.4f) / 2, 0.16f), Shapes.Mat(Shapes.Hex("#8A5A3C"), 0.6f), "Pipe");
            pipeA.transform.localRotation = Quaternion.Euler(0, 0, 90);
            var pipeB = Shapes.Cylinder(root, P(T / 2 - 0.6f, 2.3f, TunnelZ + 1.22f), V(0.1f, (T + 1.4f) / 2, 0.1f), Shapes.Mat(Shapes.Hex("#5C6B7A"), 0.6f), "Pipe");
            pipeB.transform.localRotation = Quaternion.Euler(0, 0, 90);
            Shapes.Box(root, P(T / 2 - 0.6f, 2.05f, TunnelZ + 1.25f), V(T + 1.4f, 0.06f, 0.2f), steel, "Cable tray");
            for (int i = 0; i < 6; i++)
                Shapes.Box(root, P(0.4f + i * 3.6f, 2.1f, TunnelZ + 1.25f), V(1.4f, 0.05f, 0.08f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#C8322B" : "#2D6CDF"), 0.4f), "Cable");
            foreach (var x in new[] { 2.5f, 10f, 17.5f })
            {
                Shapes.Box(root, P(x, 2.65f, TunnelZ + 1.22f), V(0.4f, 0.22f, 0.2f), gunmetal, "Lamp cage");
                Shapes.Box(root, P(x, 2.62f, TunnelZ + 1.1f), V(0.28f, 0.14f, 0.06f), amber, "Lamp");
                var l = new GameObject("Tunnel light").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.position = P(x, 2.4f, TunnelZ + 0.4f);
                l.type = LightType.Point; l.range = 7; l.intensity = 1.1f; l.color = Shapes.Hex("#FFD7A3"); l.shadows = LightShadows.None;
            }
            // Dashed yellow centre line, drain grates, wayfinding signs.
            for (float x = -0.6f; x < T - 0.5f; x += 1.6f)
                Shapes.Box(root, P(x + 0.4f, 0.012f, TunnelZ), V(0.8f, 0.01f, 0.1f), hazard, "Line");
            foreach (var x in new[] { 6f, 14f })
            {
                Shapes.Box(root, P(x, 0.012f, TunnelZ - 0.9f), V(0.9f, 0.012f, 0.4f), Shapes.Mat(Shapes.Hex("#2A2D33"), 0.6f), "Grate");
                for (int k = 0; k < 5; k++) Shapes.Box(root, P(x - 0.36f + k * 0.18f, 0.02f, TunnelZ - 0.9f), V(0.05f, 0.01f, 0.36f), steel, "Grate bar");
            }
            Town.Sign(P(2.6f, 2.05f, TunnelZ + 1.38f), 180, "‹‹  CAR VAULT", "#2E3340", 2.2f, 0.45f, root);
            Town.Sign(P(T - 2.6f, 2.05f, TunnelZ + 1.38f), 180, "ARMORY  ››", "#5A1F22", 2.2f, 0.45f, root);
            // The vault end: a steel shutter that stays down until the vault is built.
            TunnelShutter = new GameObject("Tunnel shutter");
            TunnelShutter.transform.SetParent(root, false);
            TunnelShutter.transform.position = P(-0.2f, 0, TunnelZ);
            Shapes.Box(TunnelShutter.transform, V(0, 1.4f, 0), V(0.12f, 2.8f, 2.8f), Shapes.Mat(Shapes.Hex("#5C6370"), 0.7f), "Shutter");
            for (int k = 0; k < 8; k++) Shapes.Box(TunnelShutter.transform, V(0.08f, 0.25f + k * 0.33f, 0), V(0.03f, 0.04f, 2.7f), steel, "Shutter rib");
            Shapes.Box(TunnelShutter.transform, V(0.1f, 2.4f, 0), V(0.04f, 0.3f, 1.6f), hazard, "Shutter band");

            // ================= THE ROOM =================
            Shapes.Box(root, R(HideW / 2, -0.26f, D / 2), V(HideW + 1.2f, 0.5f, D + 1.2f), Shapes.Mat(Shapes.Hex("#1A1C21"), 0.3f), "Slab");
            Look.Ground(root, new Rect(O.x + T, O.z, HideW, D), 0.0f, Look.Concrete(3.5f), "Floor");
            // Polished epoxy panels so it reads as a finished bunker, not a basement.
            Look.Ground(root, new Rect(O.x + T + 0.6f, O.z + 0.6f, HideW - 1.2f, D - 1.2f), 0.004f, Look.Tile("#25282F", "#1C1E24", 0.45f), "Epoxy");
            // Walls: the left one has the vault door opening at the tunnel.
            float gap0 = TunnelZ - 1.25f, gap1 = TunnelZ + 1.25f;
            Shapes.Box(root, R(-0.15f, 1.6f, gap0 / 2 - 0.1f), V(0.3f, 3.2f, gap0 + 0.1f), concrete, "Left wall");
            Shapes.Box(root, R(-0.15f, 1.6f, (gap1 + D) / 2 + 0.08f), V(0.3f, 3.2f, D - gap1 + 0.15f), concrete, "Left wall");
            Shapes.Box(root, R(-0.15f, 2.95f, TunnelZ), V(0.3f, 0.5f, 2.6f), concrete, "Door lintel");
            Shapes.Box(root, R(HideW + 0.15f, 1.6f, D / 2), V(0.3f, 3.2f, D + 0.3f), concrete, "Right wall");
            Shapes.Box(root, R(HideW / 2, 1.6f, D + 0.15f), V(HideW + 0.6f, 3.2f, 0.3f), concrete, "Back wall");
            Shapes.Box(root, R(HideW / 2, 0.15f, -0.1f), V(HideW + 0.6f, 0.3f, 0.2f), concrete, "Front curb");
            // Wall panels: dark acoustic slats behind the work areas.
            foreach (var (x, w) in new[] { (2.6f, 4.0f), (15.6f, 4.0f) })
                Shapes.Box(root, R(x, 1.55f, D - 0.04f), V(w, 2.5f, 0.05f), Shapes.Mat(Shapes.Hex("#262A31"), 0.2f), "Panel");
            // Red light strips along the top of the walls, cool white down-lights.
            Shapes.Box(root, R(HideW / 2, 2.95f, D - 0.02f), V(HideW, 0.05f, 0.05f), red, "Strip");
            Shapes.Box(root, R(HideW - 0.02f, 2.95f, D / 2), V(0.05f, 0.05f, D), red, "Strip");
            Shapes.Box(root, R(0.02f, 2.95f, (gap1 + D) / 2), V(0.05f, 0.05f, D - gap1), red, "Strip");
            foreach (var p in new[] { RL(4.5f, 3.0f, 4.5f), RL(13.5f, 3.0f, 4.5f), RL(4.5f, 3.0f, 11f), RL(13.5f, 3.0f, 11f), RL(9, 3.0f, 8.5f) })
            {
                var l = new GameObject("Light").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.position = O + p;
                l.type = LightType.Point; l.range = 9.5f; l.intensity = 0.95f; l.color = Shapes.Hex("#FFE6C7"); l.shadows = LightShadows.None;
            }

            // ----- The round vault door, swung open against the left wall -----
            var frame = Group("Vault door frame", RL(0.05f, 0, TunnelZ));
            Shapes.Box(frame.transform, V(0.1f, 1.2f, -1.2f), V(0.24f, 2.4f, 0.2f), steel, "Jamb");
            Shapes.Box(frame.transform, V(0.1f, 1.2f, 1.2f), V(0.24f, 2.4f, 0.2f), steel, "Jamb");
            Shapes.Box(frame.transform, V(0.1f, 2.45f, 0), V(0.24f, 0.2f, 2.6f), steel, "Head");
            for (int k = 0; k < 6; k++)
                Shapes.Box(frame.transform, V(0.24f, 0.2f + k * 0.4f, -1.2f), V(0.02f, 0.18f, 0.2f), k % 2 == 0 ? hazard : dark, "Hazard");
            var round = new GameObject("Round door");
            round.transform.SetParent(frame.transform, false);
            RoundDoor = round.transform;
            var disc = Shapes.Cylinder(round.transform, Vector3.zero, V(2.5f, 0.22f, 2.5f), Shapes.Mat(Shapes.Hex("#8D949F"), 0.9f), "Disc");
            disc.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var face = Shapes.Cylinder(round.transform, V(0, 0, -0.24f), V(1.9f, 0.04f, 1.9f), Shapes.Mat(Shapes.Hex("#6E747E"), 0.85f), "Face");
            face.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var hub = Shapes.Cylinder(round.transform, V(0, 0, -0.3f), V(0.4f, 0.06f, 0.4f), brass, "Hub");
            hub.transform.localRotation = Quaternion.Euler(90, 0, 0);
            for (int k = 0; k < 3; k++)
            {
                var spoke = Shapes.Box(round.transform, V(0, 0, -0.34f), V(1.3f, 0.07f, 0.07f), brass, "Spoke");
                spoke.transform.localRotation = Quaternion.Euler(0, 0, k * 60);
            }
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4;
                var bolt = Shapes.Cylinder(round.transform, V(Mathf.Cos(a) * 1.05f, Mathf.Sin(a) * 1.05f, 0.24f), V(0.14f, 0.12f, 0.14f), steel, "Bolt");
                bolt.transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
            // A keypad and a green "open" light.
            Shapes.Box(root, R(0.08f, 1.35f, TunnelZ - 1.6f), V(0.06f, 0.3f, 0.2f), dark, "Keypad");
            Shapes.Box(root, R(0.12f, 1.42f, TunnelZ - 1.6f), V(0.02f, 0.06f, 0.12f), green, "Keypad light");
            Town.Sign(R(0.04f, 2.85f, TunnelZ), 90, "TUNNEL  ·  CAR VAULT", "#2E3340", 2.4f, 0.32f, root);
            // One big tap target over the doorway and the door itself, open or shut.
            var dc = frame.AddComponent<BoxCollider>(); dc.center = V(0.9f, 1.3f, 0.6f); dc.size = V(2.2f, 2.8f, 4.0f);
            VaultDoor = MakeThing(frame, "tunnel", "Vault door", RL(1.6f, 0, TunnelZ), 270);
            SetRoundDoor(0);

            // ----- The armory wall on the back wall -----
            Shapes.Box(root, R(9, 1.65f, D - 0.06f), V(7.8f, 2.6f, 0.06f), dark, "Gun wall");
            Shapes.Box(root, R(9, 0.3f, D - 0.35f), V(7.8f, 0.6f, 0.6f), Shapes.Mat(Shapes.Hex("#1F2228"), 0.5f), "Cabinet base");
            for (int i = 0; i < 6; i++) Shapes.Box(root, R(6.0f + i * 1.2f, 0.3f, D - 0.66f), V(0.5f, 0.03f, 0.02f), steel, "Drawer pull");
            for (int i = 0; i < 8; i++) Shapes.Box(root, R(9, 0.85f + i * 0.27f, D - 0.1f), V(7.6f, 0.04f, 0.03f), slat, "Slat");
            foreach (var x in new[] { 5.05f, 12.95f }) Shapes.Box(root, R(x, 1.65f, D - 0.2f), V(0.1f, 2.7f, 0.3f), gunmetal, "Case side");
            Shapes.Box(root, R(9, 2.98f, D - 0.2f), V(8.0f, 0.1f, 0.34f), gunmetal, "Case top");
            Shapes.Box(root, R(9, 2.9f, D - 0.12f), V(7.6f, 0.04f, 0.05f), amber, "Wall light");
            Shapes.Box(root, R(9, 0.64f, D - 0.12f), V(7.6f, 0.03f, 0.05f), amber, "Wall light");
            var wallLight = new GameObject("Gun wall light").AddComponent<Light>();
            wallLight.transform.SetParent(root, false);
            wallLight.transform.position = R(9, 2.6f, D - 1.3f);
            wallLight.type = LightType.Spot; wallLight.spotAngle = 115; wallLight.range = 6; wallLight.intensity = 2.4f; wallLight.color = Shapes.Hex("#FFD9A0");
            wallLight.transform.rotation = Quaternion.LookRotation(Vector3.forward * 0.4f + Vector3.down);
            for (int g = 0; g < Arms.Guns.Length; g++)
            {
                int col = g % 4, row = g / 4;
                bool longGun = Arms.Guns[g].Sniper;   // the sniper rifles lie along the bottom row
                var at = longGun ? RL(7.4f + (g - Arms.Hawkeye) * 3.3f, 0.98f, D - 0.2f) : RL(6.2f + col * 1.8f + row * 0.9f, row == 0 ? 2.35f : 1.35f, D - 0.2f);
                var peg = Group("Peg " + g, at);
                Shapes.Box(peg.transform, V(-0.25f, 0.18f, 0.05f), V(0.06f, 0.06f, 0.12f), steel, "Hook");
                Shapes.Box(peg.transform, V(0.25f, 0.18f, 0.05f), V(0.06f, 0.06f, 0.12f), steel, "Hook");
                var shown = new GameObject("Shown");
                shown.transform.SetParent(peg.transform, false);
                var model = Arms.Make(shown.transform, g, longGun ? 1.6f : 2.3f);
                model.transform.localRotation = Quaternion.Euler(0, 90, 0);
                model.transform.localPosition = longGun ? V(-0.7f, -0.05f, -0.02f) : V(-0.5f, -0.05f, -0.02f);
                GunShown.Add(shown);
                var empty = Shapes.Box(peg.transform, V(0, 0.02f, 0.02f), V(longGun ? 1.5f : 0.9f, 0.3f, 0.01f), Shapes.Mat(Shapes.Hex("#2D3038"), 0.2f), "Outline");
                GunEmpty.Add(empty);
            }
            Town.Sign(R(9, 3.3f, D - 0.03f), 180, "THE ARMORY", "#E5484D", 2.8f, 0.5f, root);
            var gw = Group("Gun wall thing", RL(9, 0, D - 0.35f));
            var gwBox = gw.AddComponent<BoxCollider>(); gwBox.center = V(0, 1.6f, 0); gwBox.size = V(7.8f, 2.6f, 0.6f);
            GunWall = MakeThing(gw, "gunwall", "Gun wall", RL(9, 0, D - 1.6f), 0);
            Block(RL(9, 0, D - 0.35f), 0, V(8.0f, 2, 0.7f));

            // ----- Armor rack and medkit, back right -----
            var rack = Group("Armor rack", RL(15.4f, 0, D - 0.8f));
            Shapes.Box(rack.transform, V(0, 0.05f, 0), V(2.2f, 0.1f, 0.7f), gunmetal, "Base");
            for (int i = 0; i < 2; i++)
            {
                float x = -0.55f + i * 1.1f;
                Shapes.Cylinder(rack.transform, V(x, 0.6f, 0), V(0.06f, 0.5f, 0.06f), steel, "Pole");
                Shapes.RoundedBox(rack.transform, V(x, 1.35f, 0), V(0.5f, 0.6f, 0.28f), Shapes.Mat(Shapes.Hex("#C9C2B8"), 0.2f), "Torso", false, 0.08f);
                Shapes.RoundedBox(rack.transform, V(x, 1.32f, -0.03f), V(0.56f, 0.5f, 0.3f), Shapes.Mat(Shapes.Hex(i == 0 ? "#8A7A5A" : "#2A2D33"), 0.3f), "Vest", false, 0.06f);
                Shapes.Box(rack.transform, V(x, 1.42f, -0.19f), V(0.32f, 0.12f, 0.02f), Shapes.Mat(Shapes.Hex("#1A1C20"), 0.2f), "Pouch");
                Shapes.Ball(rack.transform, V(x, 1.85f, 0), 0.3f, Shapes.Mat(Shapes.Hex("#2F3430"), 0.3f), "Helmet");
            }
            Shapes.RoundedBox(root, R(17.4f, 1.35f, D - 0.18f), V(0.7f, 0.6f, 0.22f), Shapes.Mat(Shapes.Hex("#EDEFF3"), 0.4f), "Medkit cabinet", false, 0.05f);
            Shapes.Box(root, R(17.4f, 1.35f, D - 0.3f), V(0.24f, 0.07f, 0.02f), red, "Cross");
            Shapes.Box(root, R(17.4f, 1.35f, D - 0.3f), V(0.07f, 0.24f, 0.02f), red, "Cross");
            Block(RL(15.4f, 0, D - 0.8f), 0, V(2.2f, 1.6f, 0.7f));
            ArmorRack = MakeThing(rack, "armorrack", "Armor rack", RL(15.4f, 0, D - 2.0f), 0);

            // ----- Ammo bench, back left -----
            var bench = Group("Ammo bench", RL(2.6f, 0, D - 0.8f));
            Shapes.Box(bench.transform, V(0, 0.92f, 0), V(2.8f, 0.08f, 0.8f), wood, "Top");
            foreach (var x in new[] { -1.3f, 1.3f }) Shapes.Box(bench.transform, V(x, 0.45f, 0), V(0.08f, 0.9f, 0.7f), gunmetal, "Leg");
            Shapes.Box(bench.transform, V(0, 0.25f, 0), V(2.6f, 0.05f, 0.7f), gunmetal, "Shelf");
            for (int i = 0; i < 4; i++)
            {
                Shapes.Box(bench.transform, V(-1.0f + i * 0.55f, 1.06f, 0.1f), V(0.38f, 0.2f, 0.26f), Shapes.Mat(Shapes.Hex(Arms.Ammo[i].color), 0.3f), "Ammo box");
                Shapes.Box(bench.transform, V(-1.0f + i * 0.55f, 0.38f, 0), V(0.42f, 0.22f, 0.3f), Shapes.Mat(Shapes.Hex("#4B5A3A"), 0.3f), "Ammo can");
            }
            Shapes.Box(bench.transform, V(1.0f, 1.0f, -0.15f), V(0.5f, 0.08f, 0.3f), steel, "Press");
            Shapes.Box(root, R(2.6f, 1.95f, D - 0.05f), V(2.8f, 1.0f, 0.04f), Shapes.Mat(Shapes.Hex("#3A2F25"), 0.2f), "Pegboard");
            for (int i = 0; i < 6; i++) Shapes.Box(root, R(1.5f + i * 0.44f, 1.95f, D - 0.09f), V(0.08f, 0.5f, 0.04f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#2F3542" : "#8A7A5A"), 0.5f), "Tool");
            Block(RL(2.6f, 0, D - 0.8f), 0, V(2.8f, 1, 0.8f));
            AmmoBench = MakeThing(bench, "ammobench", "Ammo bench", RL(2.6f, 0, D - 1.9f), 0);

            // ----- Command desk: three screens (door camera in the middle) and the scanner -----
            var desk = Group("Desk", RL(4.2f, 0, 9.2f));
            Shapes.Box(desk.transform, V(0, 0.76f, 0), V(3.2f, 0.06f, 1.0f), Shapes.Mat(Shapes.Hex("#1F2228"), 0.5f), "Top");
            foreach (var x in new[] { -1.5f, 1.5f }) Shapes.Box(desk.transform, V(x, 0.38f, 0), V(0.06f, 0.76f, 0.9f), steel, "Leg");
            Shapes.Box(desk.transform, V(0, 0.74f, 0.52f), V(3.2f, 0.03f, 0.03f), Shapes.Glow(Shapes.Hex("#5CE1E6")), "Edge light");
            for (int i = 0; i < 3; i++)
            {
                var screen = Shapes.Box(desk.transform, V(-0.9f + i * 0.9f, 1.32f + (i == 1 ? 0.08f : 0), 0.32f), V(0.82f, 0.5f, 0.04f), Shapes.Glow(Shapes.Hex(i == 1 ? "#5A7FA8" : "#3E5E4E")), "Screen");
                screen.transform.localRotation = Quaternion.Euler(0, (i - 1) * -14, 0);
                Shapes.Box(desk.transform, V(-0.9f + i * 0.9f, 0.92f, 0.34f), V(0.06f, 0.3f, 0.06f), gunmetal, "Stand");
            }
            Shapes.Box(desk.transform, V(1.2f, 0.88f, -0.15f), V(0.4f, 0.18f, 0.24f), Shapes.Mat(Shapes.Hex("#2B2B2B"), 0.4f), "Scanner");
            Shapes.Cylinder(desk.transform, V(1.33f, 1.12f, -0.1f), V(0.02f, 0.18f, 0.02f), gunmetal, "Antenna");
            Shapes.Box(desk.transform, V(1.13f, 0.9f, -0.28f), V(0.18f, 0.05f, 0.01f), amber, "Readout");
            Shapes.Box(desk.transform, V(-0.2f, 0.8f, -0.2f), V(0.5f, 0.03f, 0.18f), dark, "Keyboard");
            Put(new[] { "chairDesk", "chairModernCushion", "chair" }, RL(4.0f, 0, 8.3f), 0, V(0.6f, 1.0f, 0.6f), false);
            Block(RL(4.2f, 0, 9.2f), 0, V(3.2f, 1, 1.0f));
            Monitors = MakeThing(desk, "monitors", "Camera screens", RL(3.8f, 0, 8.0f), 0);
            var scanGo = Group("Scanner thing", RL(5.4f, 0, 9.05f));
            var sc = scanGo.AddComponent<BoxCollider>(); sc.center = V(0, 0.9f, 0); sc.size = V(0.5f, 0.4f, 0.4f);
            Scanner = MakeThing(scanGo, "scanner", "Police scanner", RL(5.3f, 0, 8.0f), 0);

            // ----- Planning table with a glowing city map -----
            var table = Group("Planning table", RL(9.4f, 0, 8.6f));
            Shapes.Box(table.transform, V(0, 0.45f, 0), V(2.8f, 0.9f, 1.7f), Shapes.Mat(Shapes.Hex("#24272E"), 0.5f), "Base");
            Shapes.Box(table.transform, V(0, 0.92f, 0), V(2.9f, 0.05f, 1.8f), gunmetal, "Rim");
            Shapes.Box(table.transform, V(0, 0.95f, 0), V(2.6f, 0.02f, 1.5f), Shapes.Glow(Shapes.Hex("#123344")), "Map");
            for (int i = 0; i < 6; i++) Shapes.Box(table.transform, V(-1.1f + i * 0.44f, 0.965f, 0), V(0.03f, 0.01f, 1.4f), Shapes.Glow(Shapes.Hex("#2F7FA3")), "Street");
            for (int i = 0; i < 4; i++) Shapes.Box(table.transform, V(0, 0.965f, -0.55f + i * 0.37f), V(2.5f, 0.01f, 0.03f), Shapes.Glow(Shapes.Hex("#2F7FA3")), "Street");
            Shapes.Box(table.transform, V(0.2f, 0.97f, -0.1f), V(1.6f, 0.01f, 0.05f), Shapes.Glow(Shapes.Hex("#F2C14E")), "Highway");
            foreach (var (x, z, c) in new[] { (-0.7f, 0.3f, "#E5484D"), (0.5f, -0.4f, "#E5484D"), (0.9f, 0.45f, "#3DDC97"), (-0.2f, -0.2f, "#F2A93B") })
                Shapes.Ball(table.transform, V(x, 1.0f, z), 0.09f, Shapes.Glow(Shapes.Hex(c)), "Pin");
            Shapes.Box(table.transform, V(-1.0f, 0.99f, -0.6f), V(0.3f, 0.02f, 0.22f), Shapes.Mat(Shapes.Hex("#E9E2D0"), 0.1f), "Notes");
            Block(RL(9.4f, 0, 8.6f), 0, V(2.9f, 1, 1.8f));
            PlanTable = MakeThing(table, "plantable", "Planning table", RL(9.4f, 0, 7.2f), 0);

            // ----- The floor safe, sunk in the concrete, and the pallet beside it -----
            var safe = Group("Floor safe", RL(14.2f, 0, 8.4f));
            Shapes.Box(safe.transform, V(0, 0.01f, 0), V(1.7f, 0.02f, 1.7f), hazard, "Safe border");
            Shapes.Box(safe.transform, V(0, 0.025f, 0), V(1.45f, 0.03f, 1.45f), Shapes.Mat(Shapes.Hex("#2E3138"), 0.7f), "Hatch");
            Shapes.Box(safe.transform, V(0, 0.045f, 0), V(1.2f, 0.02f, 1.2f), Shapes.Mat(Shapes.Hex("#454A54"), 0.85f), "Hatch plate");
            var dial = Shapes.Cylinder(safe.transform, V(0, 0.07f, 0), V(0.42f, 0.03f, 0.42f), steel, "Dial");
            Shapes.Cylinder(safe.transform, V(0, 0.1f, 0), V(0.14f, 0.03f, 0.14f), brass, "Knob");
            Shapes.Box(safe.transform, V(0.42f, 0.07f, 0), V(0.08f, 0.04f, 0.5f), steel, "Handle");
            Shapes.Box(safe.transform, V(-0.5f, 0.06f, 0.5f), V(0.08f, 0.02f, 0.08f), green, "Lamp");
            foreach (var (x, z) in new[] { (-0.6f, -0.6f), (0.6f, -0.6f), (-0.6f, 0.6f), (0.6f, 0.6f) })
                Shapes.Cylinder(safe.transform, V(x, 0.05f, z), V(0.08f, 0.02f, 0.08f), steel, "Rivet");
            var sbox = safe.AddComponent<BoxCollider>(); sbox.center = V(0, 0.25f, 0); sbox.size = V(1.7f, 0.5f, 1.7f);
            Safe = MakeThing(safe, "safe", "Floor safe", RL(14.2f, 0, 7.0f), 0);
            Block(RL(14.2f, 0, 8.4f), 0, V(1.5f, 0.1f, 1.5f));
            // The pallet: cash bricks on the left, product bricks on the right.
            var pallet = Group("Pallet", RL(16.6f, 0, 8.4f));
            Shapes.Box(pallet.transform, V(0, 0.07f, 0), V(1.4f, 0.14f, 1.6f), Look.Wood("#8A6A45", 1), "Pallet");
            for (int i = 0; i < 12; i++)
            {
                int lay = i / 4, k = i % 4;
                var brick = Shapes.Box(pallet.transform, V(-0.36f + (k % 2) * 0.26f, 0.2f + lay * 0.13f, -0.5f + (k / 2) * 0.42f), V(0.24f, 0.12f, 0.38f), Shapes.Mat(Shapes.Hex("#5E8C5A"), 0.15f), "Cash brick");
                Shapes.Box(brick.transform, V(0, 0, 0), V(0.25f, 0.04f, 0.39f), Shapes.Mat(Shapes.Hex("#E9E2D0"), 0.1f), "Band");
                CashBricks.Add(brick);
            }
            for (int i = 0; i < 12; i++)
            {
                int lay = i / 4, k = i % 4;
                var brick = Shapes.RoundedBox(pallet.transform, V(0.22f + (k % 2) * 0.28f, 0.2f + lay * 0.13f, -0.5f + (k / 2) * 0.42f), V(0.26f, 0.12f, 0.38f), Shapes.Mat(Shapes.Hex(k % 2 == 0 ? "#D9D4C7" : "#C2B59B"), 0.4f), "Product brick", false, 0.04f);
                ProductBricks.Add(brick);
            }
            Block(RL(16.6f, 0, 8.4f), 0, V(1.4f, 1, 1.6f));
            // A money counter on a little stand.
            var counter = Group("Money counter", RL(17.4f, 0, 6.4f));
            Shapes.Box(counter.transform, V(0, 0.45f, 0), V(0.6f, 0.9f, 0.6f), gunmetal, "Stand");
            Shapes.RoundedBox(counter.transform, V(0, 1.0f, 0), V(0.4f, 0.22f, 0.32f), Shapes.Mat(Shapes.Hex("#E8EAEE"), 0.5f), "Counter", false, 0.04f);
            Shapes.Box(counter.transform, V(-0.12f, 1.12f, -0.17f), V(0.14f, 0.05f, 0.01f), green, "Readout");
            Block(RL(17.4f, 0, 6.4f), 0, V(0.6f, 1, 0.6f));

            // ----- Cot and footlocker to lay low, front left -----
            var cot = Put(new[] { "bedSingle", "bench" }, RL(5.6f, 0, 1.15f), 90, V(1.0f, 0.8f, 2.1f));
            Tint(cot, Shapes.Hex("#4B5A3A"), Shapes.Hex("#3A3F48"));
            Cot = MakeThing(cot, "cot", "Cot", RL(5.6f, 0, 2.4f), 180);
            Cot.Seat = R(5.6f, 0.5f, 1.15f); Cot.SeatYaw = 90;
            Shapes.Box(root, R(3.8f, 0.25f, 0.75f), V(1.0f, 0.5f, 0.55f), Shapes.Mat(Shapes.Hex("#3B4A33"), 0.3f), "Footlocker");
            Shapes.Box(root, R(3.8f, 0.5f, 0.75f), V(1.04f, 0.04f, 0.58f), brass, "Footlocker trim");
            Block(RL(3.8f, 0, 0.75f), 0, V(1.0f, 0.5f, 0.55f));
            var fridge = Put(new[] { "kitchenFridgeSmall", "kitchenFridge" }, RL(7.6f, 0, 0.7f), 0, V(0.8f, 1.1f, 0.75f));
            var tFridge = MakeThing(fridge, "bunkerfridge", "Mini fridge", RL(7.6f, 0, 1.8f), 180);
            tFridge.Add(new Act { Name = "Grab an energy drink", Minutes = 5, Main = Need.Energy, Gain = 40, Also = new[] { (Need.Hunger, 20f) }, Anim = "pickup", Loop = false, Line = "Long night ahead." });
            tFridge.Add(new Act { Name = "Grab a snack", Minutes = 10, Main = Need.Hunger, Gain = 90, Anim = "pickup", Loop = false, Line = "Bunker rations." });

            // ----- Drone pad, front middle -----
            Shapes.Cylinder(root, R(9, 0.02f, 3.2f), V(1.6f, 0.02f, 1.6f), Shapes.Mat(Shapes.Hex("#2A2D33"), 0.4f), "Pad");
            Shapes.Cylinder(root, R(9, 0.035f, 3.2f), V(1.15f, 0.01f, 1.15f), amber, "Pad ring");
            Shapes.Cylinder(root, R(9, 0.04f, 3.2f), V(1.05f, 0.012f, 1.05f), Shapes.Mat(Shapes.Hex("#2A2D33"), 0.4f), "Pad inner");
            Shapes.Box(root, R(9, 0.05f, 3.2f), V(0.08f, 0.01f, 0.5f), Shapes.Mat(Color.white, 0.3f), "H");
            Shapes.Box(root, R(9.18f, 0.05f, 3.2f), V(0.08f, 0.01f, 0.5f), Shapes.Mat(Color.white, 0.3f), "H");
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
            var padGo = Group("Drone pad thing", RL(9, 0, 3.2f));
            var pc = padGo.AddComponent<BoxCollider>(); pc.center = V(0, 0.2f, 0); pc.size = V(1.6f, 0.4f, 1.6f);
            DronePad = MakeThing(padGo, "dronepad", "Scout drone", RL(9, 0, 1.9f), 0);

            // ----- Disguise wardrobe and mirror, right wall -----
            var ward = Put(new[] { "bookcaseClosedWide", "bookcaseClosed" }, RL(17.35f, 0, 11.2f), 270, V(0.6f, 2.0f, 1.4f), true);
            foreach (var (z, c) in new[] { (10.8f, "#6B4B3A"), (11.1f, "#2F3B52"), (11.4f, "#5C6B43"), (11.7f, "#8B2E2E") })
                Shapes.Box(root, R(17.0f, 1.3f, z), V(0.06f, 0.9f, 0.24f), Shapes.Mat(Shapes.Hex(c), 0.15f), "Coat");
            Shapes.Box(root, R(HideW - 0.05f, 1.2f, 9.9f), V(0.03f, 1.8f, 0.7f), Shapes.Mat(Shapes.Hex("#C9D6E3"), 0.95f), "Mirror");
            Shapes.Box(root, R(HideW - 0.08f, 2.15f, 9.9f), V(0.04f, 0.05f, 0.8f), Shapes.Glow(Shapes.Hex("#FFE6C7")), "Mirror light");
            Wardrobe = MakeThing(ward, "wardrobe", "Disguise wardrobe", RL(16.1f, 0, 11.2f), 90);

            // ----- Stairs back up to the living room bookcase, front right -----
            var stairs = Group("Stairs", RL(17.0f, 0, 1.4f));
            for (int i = 0; i < 9; i++)
            {
                float h = (i + 1) * 0.33f;
                Shapes.Box(stairs.transform, V(0, h / 2, 0.25f + i * 0.45f), V(1.6f, h, 0.47f), concrete, "Step");
                Shapes.Box(stairs.transform, V(0, h + 0.01f, 0.03f + i * 0.45f), V(1.6f, 0.02f, 0.05f), hazard, "Nosing");
            }
            Shapes.Box(stairs.transform, V(-0.85f, 1.9f, 2.0f), V(0.05f, 0.05f, 4.4f), steel, "Rail").transform.localRotation = Quaternion.Euler(-36, 0, 0);
            Shapes.Box(root, R(17.0f, 2.95f, 5.9f), V(1.7f, 0.1f, 0.6f), gunmetal, "Top landing");
            Shapes.Box(root, R(17.0f, 1.6f, 0.15f), V(0.06f, 0.06f, 0.06f), green, "Exit light");
            for (int x = 16; x <= 17; x++) for (int z = 1; z <= 5; z++) Grid.Block(new Vector2Int((int)(O.x + T) + x, (int)O.z + z));
            Shapes.RoundedBox(root, R(15.9f, 2.4f, 0.5f), V(0.6f, 0.2f, 0.04f), green, "Exit sign", false, 0.02f);
            var exitGo = Group("Stairs thing", RL(17.0f, 0, 1.0f));
            var ec = exitGo.AddComponent<BoxCollider>(); ec.center = V(0, 1.2f, 2.0f); ec.size = V(1.7f, 2.4f, 4.6f);
            Exit = MakeThing(exitGo, "exit", "Stairs up to the house", RL(16.9f, 0, 0.6f), 0);
        }

        /// Packed earth around an underground room so it reads as dug into the ground: full
        /// height behind and at the sides, low in front so the camera can look in.
        void Dugout(float x0, float x1, bool left, bool right)
        {
            var earth = Shapes.Mat(Shapes.Hex("#2A2420"), 0.05f);
            var top = Shapes.Mat(Shapes.Hex("#3A322B"), 0.05f);
            const float Far = 30, H = 3.2f;
            Shapes.Box(root, P((x0 + x1) / 2, H / 2, D + 0.3f + Far / 2), V(x1 - x0, H, Far), earth, "Earth behind");
            Shapes.Box(root, P((x0 + x1) / 2, 0.15f, -0.2f - Far / 2), V(x1 - x0, 0.3f, Far), top, "Earth in front");
            if (left) Shapes.Box(root, P(x0 - Far / 2, H / 2, D / 2), V(Far, H, D + 2 * Far), earth, "Earth left");
            if (right) Shapes.Box(root, P(x1 + Far / 2, H / 2, D / 2), V(Far, H, D + 2 * Far), earth, "Earth right");
            for (int i = 0; i < 16; i++)
            {
                float x = Mathf.Lerp(x0, x1, (i * 0.37f) % 1), z = D + 1.5f + (i * 29 % 11);
                Shapes.Ball(root, P(x, H, z), 0.6f + (i * 7 % 5) * 0.15f, Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#3A332D" : "#463E36"), 0.1f), "Rock");
            }
        }

        /// The vault's side of the tunnel: the right wall opens onto it at the same line.
        public Thing TunnelDoor { get; private set; }
        public GameObject TunnelDoorShut;

        void VaultTunnelDoor(Material concrete, Material steel)
        {
            var hazard = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f);
            var dark = Shapes.Mat(Shapes.Hex("#15171C"), 0.2f);
            var g = Group("Tunnel door", V(W - 0.05f, 0, TunnelZ));
            Shapes.Box(g.transform, V(-0.1f, 1.2f, -1.25f), V(0.24f, 2.4f, 0.2f), steel, "Jamb");
            Shapes.Box(g.transform, V(-0.1f, 1.2f, 1.25f), V(0.24f, 2.4f, 0.2f), steel, "Jamb");
            Shapes.Box(g.transform, V(-0.1f, 2.45f, 0), V(0.24f, 0.2f, 2.7f), steel, "Head");
            for (int k = 0; k < 6; k++)
                Shapes.Box(g.transform, V(-0.24f, 0.2f + k * 0.4f, 1.25f), V(0.02f, 0.18f, 0.2f), k % 2 == 0 ? hazard : dark, "Hazard");
            // Closed: a roll-down shutter in the doorway.
            TunnelDoorShut = new GameObject("Shut");
            TunnelDoorShut.transform.SetParent(g.transform, false);
            Shapes.Box(TunnelDoorShut.transform, V(-0.05f, 1.2f, 0), V(0.08f, 2.3f, 2.3f), Shapes.Mat(Shapes.Hex("#5C6370"), 0.7f), "Shutter");
            for (int k = 0; k < 7; k++) Shapes.Box(TunnelDoorShut.transform, V(-0.1f, 0.25f + k * 0.3f, 0), V(0.03f, 0.04f, 2.2f), steel, "Rib");
            Town.Sign(P(W - 0.04f, 2.85f, TunnelZ), 270, "TUNNEL  ·  ARMORY", "#5A1F22", 2.4f, 0.32f, root);
            var c = g.AddComponent<BoxCollider>(); c.center = V(-0.2f, 1.2f, 0); c.size = V(0.6f, 2.4f, 2.6f);
            TunnelDoor = MakeThing(g, "tunnel", "Tunnel door", V(W - 1.4f, 0, TunnelZ), 90);
        }
    }
}
