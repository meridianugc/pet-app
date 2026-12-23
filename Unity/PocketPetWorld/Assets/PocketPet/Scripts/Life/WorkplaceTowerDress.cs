using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The finishing of the tower floors: each kind of floor gets its own colors, and whatever fills
    /// it up is only put where nobody stands, works or walks, so the tasks and paths stay as they are.
    public partial class Workplace
    {
        static readonly Town.Decor
            TowerDark = Furnish("#6B4A33", "#2E3442", "#A9823C", "#D8D3C8", "#46546B", "#25272B", false, 1),
            TowerWarm = Furnish("#8A6442", "#E9E1D2", "#B8924A", "#E6DECF", "#B9A88E", "#8A6A3A", false, 1),
            TowerOffice = Furnish("#A9825A", "#353C46", "#4F7CA8", "#E4E1DA", "#5A6675", "#25272B", false, 1),
            TowerFood = Furnish("#A9784E", "#33544A", "#D08A2E", "#DDD6C8", "#C2543B", "#25272B", false, 0),
            TowerGym = Furnish("#8A6A4E", "#33373C", "#D9682E", "#C9CCCB", "#2A2D31", "#1C1E21", true, 5),
            TowerNight = Furnish("#4A2E22", "#241C2E", "#B8924A", "#2A2630", "#5A2E5E", "#B8924A", false, 2);

        static Town.Decor TowerDecor(int kind, int f)
        {
            if (kind == 1) return f == 23 ? TowerNight : TowerWarm;
            if (kind > 1) return f == 1 ? TowerDark : TowerOffice;
            return f == 8 ? TowerFood : f == 12 ? TowerGym : f == 1 || f == 16 || f == 24 ? TowerDark : TowerOffice;
        }

        readonly List<Vector3> keep = new List<Vector3>();   // spots that must stay free, and how far around them (y)

        /// Is this piece of floor free, with room to walk all the way round it?
        bool Clear(float x0, float z0, float x1, float z1)
        {
            if (x0 < 0 || z0 < 0 || x1 > TowerW || z1 > PlateD) return false;
            foreach (var k in keep)
            {
                float dx = Mathf.Max(x0 - k.x, 0, k.x - x1), dz = Mathf.Max(z0 - k.z, 0, k.z - z1);
                if (dx * dx + dz * dz < k.y * k.y) return false;
            }
            for (int x = Mathf.FloorToInt(x0 + 0.02f) - 1; x <= Mathf.FloorToInt(x1 - 0.02f) + 1; x++)
                for (int z = Mathf.FloorToInt(z0 + 0.02f) - 1; z <= Mathf.FloorToInt(z1 - 0.02f) + 1; z++)
                    if (x >= 0 && z >= 0 && x < TowerW && z < PlateD && !Grid.Walkable(new Vector2Int((int)O.x + x, (int)O.z + z))) return false;
            return true;
        }

        bool Claim(float x0, float z0, float x1, float z1)
        {
            if (!Clear(x0, z0, x1, z1)) return false;
            for (int x = Mathf.FloorToInt(x0 + 0.02f); x <= Mathf.FloorToInt(x1 - 0.02f); x++)
                for (int z = Mathf.FloorToInt(z0 + 0.02f); z <= Mathf.FloorToInt(z1 - 0.02f); z++) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z));
            return true;
        }

        /// One piece of furniture, if there's room for it.
        GameObject Fill(string name, float x, float z, float facing, Vector3 size)
        {
            GameObject made = null;
            // Against a wall it only slides along it; out on the floor it may move any way.
            bool sideWall = x < 1.3f || x > TowerW - 1.3f, endWall = z < 1.3f || z > PlateD - 1.3f;
            Near(x, z, sideWall ? 0 : 1, endWall ? 0 : 1, (a, b) => (made = FillAt(name, a, b, facing, size)) != null);
            return made;
        }

        /// Tries a spot, then the ones around it, up to three meters off.
        static bool Near(float x, float z, float alongX, float alongZ, System.Func<float, float, bool> put)
        {
            if (put(x, z)) return true;
            for (float r = 0.5f; r <= 3f; r += 0.5f)
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4, dx = Mathf.Cos(a) * r * alongX, dz = Mathf.Sin(a) * r * alongZ;
                    if (Mathf.Abs(dx) + Mathf.Abs(dz) > 0.1f && put(x + dx, z + dz)) return true;
                }
            return false;
        }

        GameObject FillAt(string name, float x, float z, float facing, Vector3 size)
        {
            bool side = Mathf.Abs(Mathf.Sin(facing * Mathf.Deg2Rad)) > 0.7f; float hw = (side ? size.z : size.x) / 2, hd = (side ? size.x : size.z) / 2;
            return Claim(x - hw, z - hd, x + hw, z + hd) ? Put(new[] { name }, V(x, 0, z), facing, size, false) : null;
        }

        /// Something that stands from floor to ceiling. From above only its foot shows.
        void FillTall(string name, float x, float z, Vector3 size)
        {
            if (Skin == null || !Claim(x - size.x / 2, z - size.z / 2, x + size.x / 2, z + size.z / 2)) return;
            Skin.Tall.Add(Put(new[] { name }, V(x, 0, z), 0, size, false)); Shapes.Box(root, P(x, 0.09f, z), V(size.x + 0.05f, 0.18f, size.z + 0.05f), Shapes.Mat(Shapes.Hex("#5E5A54"), 0.4f), "Foot");
        }

        /// A sofa, two chairs, a table and a lamp on a rug.
        bool Pod(float x, float z, float yaw, string rug, bool lamp = true) => Near(x, z, 1, 1, (a, b) => PodAt(a, b, yaw, rug, lamp));

        bool PodAt(float x, float z, float yaw, string rug, bool lamp)
        {
            bool side = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.7f; float hw = side ? 1.35f : 1.5f, hd = side ? 1.5f : 1.35f;
            if (!Claim(x - hw, z - hd, x + hw, z + hd)) return false;
            var turn = Quaternion.Euler(0, yaw, 0); Vector3 At(float a, float b) => V(x, 0, z) + turn * V(a, 0, b);
            Rug(V(x, 0.012f, z), side ? V(2.7f, 0.01f, 3.4f) : V(3.4f, 0.01f, 2.7f), rug);
            Put(new[] { "loungeDesignSofa" }, At(0, -0.95f), yaw, V(2.0f, 0.82f, 0.88f), false); Put(new[] { "tableCoffee" }, At(0, 0.12f), yaw, V(1.0f, 0.4f, 0.55f), false);
            foreach (int e in new[] { -1, 1 }) Put(new[] { "loungeDesignChair" }, At(e * 0.72f, 1.02f), yaw + 180 + e * 14, V(0.78f, 0.85f, 0.78f), false);
            if (lamp) Put(new[] { "lampRoundFloor" }, At(1.28f, -1.0f), yaw, V(0.4f, 1.6f, 0.4f), false);
            return true;
        }

        /// A table with chairs around it.
        bool Tables(float x, float z, string table, string chair, int seats, float r = 0.55f, string on = null) => Near(x, z, 1, 1, (a, b) => TablesAt(a, b, table, chair, seats, r, on));

        bool TablesAt(float x, float z, string table, string chair, int seats, float r, string on)
        {
            if (!Claim(x - r - 0.55f, z - r - 0.55f, x + r + 0.55f, z + r + 0.55f)) return false;
            Put(new[] { table }, V(x, 0, z), 0, V(r * 2, 0.75f, r * 2), false);
            for (int i = 0; i < seats; i++) { float a = i * 360f / seats + 45; var d = Quaternion.Euler(0, a, 0) * V(0, 0, r + 0.3f); Put(new[] { chair }, V(x, 0, z) + d, a + 180, V(0.5f, 0.88f, 0.5f), false); }
            if (on != null) Put(new[] { on }, V(x, 0.75f, z), 0, V(0.3f, 0.26f, 0.3f), false);
            return true;
        }

        void TowerKeep(int f)
        {
            keep.Clear();
            void Free(float x, float z, float r) => keep.Add(new Vector3(x, r, z));
            foreach (var t in Things) if (t != null) { Free(t.Stand.x - O.x, t.Stand.z - O.z, 0.9f); if (t.SeatHeight > 0) Free(t.Seat.x - O.x, t.Seat.z - O.z, 0.9f); }
            foreach (var a in People.Values) if (a != null) Free(a.transform.position.x - O.x, a.transform.position.z - O.z, 0.75f);
            foreach (var a in Folk) if (a != null) Free(a.transform.position.x - O.x, a.transform.position.z - O.z, 0.75f);
            // The way out of the elevator and down the middle, and in from the front doors.
            for (float z = 11.5f; z < 18; z += 1) Free(14, z, 1.7f);
            if (f == 1) for (float z = 0; z < 5.5f; z += 1) Free(14, z, 2.1f);
        }

        /// Everything that isn't part of a task: planters between the windows, columns, seating, machines.
        void DressTower(int kind, int f)
        {
            TowerKeep(f);
            bool roof = f >= 25, vacant = St.Count == 0 && false;
            foreach (var t in Things) if (t != null && t.Id == "vacant") vacant = true;
            if (kind >= 2 && !roof && f > 1 && HighriseType(kind, f) == 3) vacant = true;
            if (roof) { DressRoof(kind); return; }
            Ledges(kind);
            if (vacant) { DressVacant(f); return; }
            bool homes = kind == 1 && f > 3 && f < 23;
            if (homes) { DressHallway(); return; }
            foreach (var (x, z) in new[] { (8f, 9.5f), (20f, 9.5f), (8f, 4.6f), (20f, 4.6f) }) FillTall("column", x, z, V(0.6f, Skin.H, 0.6f));

            if (f == 1) DressLobby(kind);
            else if (kind == 0 && f == 8) DressFood();
            else if (kind == 0 && f == 12) DressGym();
            else if (kind == 0 && f == 18) DressSecurity();
            else if (kind == 0 && f == 24) DressExecutive();
            else if (kind == 1 && f == 23) DressSkyLounge();
            else if (kind == 1 && f == 24) DressPenthouse();
            else if (kind == 1 && f == 2) for (int i = 0; i < 3; i++) Fill("pottedPlant", 18.2f, 9.5f + i * 2.6f, 0, V(0.7f, 1.7f, 0.7f));
            else
            {
                // Working floors.
                Fill("copier", 26.9f, 12.6f, 270, V(1.0f, 1.1f, 0.65f)); Fill("waterCooler", 0.5f, 12.4f, 90, V(0.34f, 1.25f, 0.34f));
                foreach (var z in new[] { 4.75f, 8.25f }) { Fill("filing", 0.45f, z, 90, V(0.9f, 1.0f, 0.5f)); Fill("bookcaseOpenLow", 27.6f, z, 270, V(1.2f, 0.88f, 0.36f)); }
                Pod(24.6f, 13.6f, 270, "#5A6675"); Pod(4.2f, 13.6f, 90, "#5A6675"); Tables(9, 13.4f, "tableRound", "chairModernCushion", 4, 0.55f, "bouquet");
            }
            // Green along the glass, between the places you can stand.
            foreach (var x in new[] { 5.6f, 11.2f, 16.8f, 22.4f }) Fill("planterBox", x, 0.5f, 0, V(1.7f, 0.95f, 0.42f));
            foreach (var z in new[] { 4.75f, 8.25f, 12.6f }) { Fill("planterBox", 0.5f, z, 90, V(1.4f, 0.95f, 0.42f)); Fill("planterBox", 27.5f, z, 270, V(1.4f, 0.95f, 0.42f)); }
            foreach (var (x, z) in new[] { (0.7f, 17.3f), (27.3f, 17.3f), (0.7f, 0.7f), (27.3f, 0.7f) }) Fill("pottedPlant", x, z, 0, V(0.7f, 1.9f, 0.7f));
        }

        /// A ledge on the window sills and a skirting under them.
        void Ledges(int kind)
        {
            var top = kind == 1 ? Surf.Get("marble", "#D9CDB8") : Surf.Get("marble", "#5E6066"); var foot = Shapes.Mat(Shapes.Hex(kind == 1 ? "#F1EADB" : "#23262C"), 0.4f); var k = new Kit { Chart = true };
            foreach (var x in new[] { 0.1f, TowerW - 0.1f }) { k.Box(top, P(x, 0.92f, 9), V(0.3f, 0.045f, PlateD), 0, 0.5f, true, true); k.Box(foot, P(x < 5 ? 0.02f : TowerW - 0.02f, 0.07f, 9), V(0.05f, 0.14f, PlateD)); }
            foreach (var x in new[] { 6.0f, 22.0f }) { k.Box(top, P(x, 0.92f, PlateD - 0.08f), V(11.8f, 0.045f, 0.3f), 0, 0.5f, true, true); k.Box(foot, P(x, 0.07f, PlateD - 0.02f), V(11.8f, 0.14f, 0.05f)); }
            if (OnFloor > 1) k.Box(top, P(TowerW / 2, 0.92f, 0.08f), V(TowerW, 0.045f, 0.3f), 0, 0.5f, true, true);
            k.Build(root, "Ledges", false, true);
        }

        void DressLobby(int kind)
        {
            string rug = kind == 1 ? "#8C7A5C" : "#3E4656";
            Fill("sculpture", 8.6f, 2.6f, 180, V(1.3f, 2.1f, 1.3f)); Fill("sculpture", 19.4f, 2.6f, 180, V(1.3f, 2.1f, 1.3f));
            Pod(4.2f, 11.2f, 90, rug); Pod(23.8f, 11.2f, 270, rug); Pod(23.8f, 14.6f, 270, rug); Pod(4.2f, 3.2f, 90, rug); Pod(23.8f, 3.2f, 270, rug); Pod(8.6f, 13.6f, 180, rug);
            foreach (var x in new[] { 10.6f, 17.4f }) { Fill("flagStand", x, 7.6f, 180, V(0.5f, 2.4f, 0.4f)); Fill("pottedPlant", x, 4.4f, 0, V(0.8f, 1.9f, 0.8f)); }
            foreach (var x in new[] { 7.2f, 20.8f }) Fill("ropeLine", x, 10.2f, 0, V(2.0f, 0.95f, 0.3f));
            Put(new[] { "bouquet" }, V(kind == 1 ? 21 : 15.3f, 1.11f, kind == 1 ? 7.6f : 6.4f), 180, V(0.5f, 0.62f, 0.5f), false);
            if (Skin != null) foreach (var x in kind == 1 ? new[] { 7f, 14f, 21f } : new[] { 14f }) Skin.Tall.Add(Put(new[] { "chandelier" }, V(x, 2.35f, 3.9f), 0, V(1.5f, Skin.H - 2.35f, 1.5f), false));
        }

        /// The hallway between the apartments: pictures, wall lights and a rail along the walls.
        void DressHallway()
        {
            var rail = Look.Paint("#CDBE9F"); var brass = Shapes.Mat(Shapes.Hex("#B8924A"), 0.8f); var glow = Shapes.Glow(Shapes.Hex("#FFE3B5")); int n = 0;
            foreach (var (z, x0, x1) in new[] { (7.58f, 0.2f, 6.4f), (7.58f, 7.8f, 20.4f), (7.58f, 21.8f, 27.8f), (11.42f, 0.2f, 5.4f), (11.42f, 6.8f, 11.4f), (11.42f, 16.6f, 21.4f), (11.42f, 22.8f, 27.8f) })
            {
                bool far = z > 9; float s = far ? -1 : 1, mid = (x0 + x1) / 2, len = x1 - x0;
                UpperWall(P(mid, 1.0f, z + s * 0.01f), V(len, 0.09f, 0.05f), rail); UpperWall(P(mid, 0.1f, z + s * 0.01f), V(len, 0.2f, 0.05f), rail);
                int count = Mathf.Max(1, Mathf.RoundToInt(len / 3.2f));
                for (int i = 0; i < count; i++)
                {
                    float x = x0 + len * (i + 0.5f) / count;
                    Skin.Tall.Add(Town.Fit.Picture(root, P(x, 1.72f, z), far ? 0 : 180, 0.85f, 0.62f, n++, "#6B4F2E"));
                    if (x + 1.1f < x1) { UpperWall(P(x + 1.1f, 1.85f, z + s * 0.05f), V(0.09f, 0.26f, 0.08f), brass); UpperWall(P(x + 1.1f, 2.04f, z + s * 0.08f), V(0.17f, 0.2f, 0.15f), glow); }
                }
            }
        }

        void DressFood()
        {
            // The kitchens get walls: tile behind the stoves, a menu, a hood, shelves and a fridge.
            var tile = Surf.Get("tile", "#ECE7DC"); var post = Shapes.Mat(Shapes.Hex("#2B2F34"), 0.45f);
            for (int i = 0; i < Stalls.Length; i++)
            {
                float x = 3 + i * 4.2f; Shapes.Box(root, P(x, 1.45f, 17.72f), V(3.9f, 2.9f, 0.12f), tile, "Stall back"); foreach (int e in new[] { -1, 1 }) Shapes.Box(root, P(x + e * 1.95f, 1.45f, 17.1f), V(0.1f, 2.9f, 1.3f), tile, "Stall side");
                Shapes.Box(root, P(x, 2.95f, 16.5f), V(4.0f, 0.1f, 2.6f), post, "Stall top"); Put(new[] { "hoodModern" }, V(x, 1.95f, 17.66f), 180, V(1.2f, 0.6f, 0.6f), false); Put(new[] { "menuBoard" }, V(x - 1.2f, 1.75f, 17.65f), 180, V(0.95f, 0.8f, 0.05f), false); Put(new[] { "menuBoard" }, V(x + 1.2f, 1.75f, 17.65f), 180, V(0.95f, 0.8f, 0.05f), false);
                Put(new[] { "kitchenFridge" }, V(x + 1.45f, 0, 17.25f), 180, V(0.75f, 1.7f, 0.7f), false); Put(new[] { "kitchenSink" }, V(x - 1.3f, 0, 17.25f), 180, V(1.0f, 0.9f, 0.7f), false); Put(new[] { "plateStack" }, V(x - 0.8f, 1.06f, 14.7f), 180, V(0.26f, 0.2f, 0.26f), false); Put(new[] { "paperBags" }, V(x + 0.85f, 1.06f, 14.7f), 180, V(0.36f, 0.32f, 0.25f), false);
                BlockRect(x - 2.0f, 16.8f, x + 2.0f, 17.9f);
            }
            foreach (var x in new[] { 7.2f, 20.8f }) Fill("binStation", x, 11.6f, 180, V(1.2f, 1.05f, 0.55f));
            foreach (var x in new[] { 20.6f, 21.7f, 22.8f }) Fill("vending", x, 17.4f, 180, V(0.98f, 1.9f, 0.8f));
            foreach (var (x, z) in new[] { (11.6f, 7.0f), (16.4f, 7.0f), (6.4f, 6.9f), (21.6f, 6.9f), (14f, 4.0f), (11.4f, 9.9f), (16.6f, 10.0f), (6.4f, 11.8f), (24.6f, 12.2f) }) Tables(x, z, "tableRound", "chairModernCushion", 4, 0.5f, "bouquet");
            for (int i = 0; i < 4; i++) Skin.Tall.Add(Put(new[] { "hangingPlant" }, V(6 + i * 5.3f, 2.35f, 7.2f), i * 70, V(0.8f, Skin.H - 2.35f, 0.8f), false));
        }

        void DressGym()
        {
            foreach (var (x, z) in new[] { (6f, 9.4f), (10f, 9.4f) }) Fill("cableTower", x, z, 180, V(2.6f, 2.3f, 0.9f));
            for (int i = 0; i < 5; i++) Fill("spinBike", 17.4f + i * 1.7f, 11.2f, 0, V(0.55f, 1.2f, 1.15f));
            for (int i = 0; i < 3; i++) Fill("benchPress", 6 + i * 3f, 6.9f, 0, V(1.9f, 1.3f, 1.6f));
            for (int i = 0; i < 6; i++) Put(new[] { "locker" }, V(22.4f + i * 0.5f, 0, 17.6f), 180, V(0.49f, 1.95f, 0.45f), false);
            BlockRect(22.2f, 17.2f, 25.2f, 17.9f); Fill("bench", 23.6f, 15.2f, 0, V(2.0f, 0.46f, 0.45f)); Fill("vending", 20.6f, 17.4f, 180, V(0.98f, 1.9f, 0.8f));
            for (int i = 0; i < 2; i++) Fill("dumbbells", 0.6f, 10.6f + i * 2.4f, 90, V(1.9f, 1.05f, 0.6f)); Fill("punchBag", 13.4f, 6.8f, 180, V(0.42f, 3.6f, 0.42f));
        }

        void DressSecurity()
        {
            for (int i = 0; i < 3; i++) Rows(6 + i * 3.0f, 10.4f, 40 + i, i == 0);
            for (int i = 0; i < 3; i++) Fill("serverRack", 0.7f, 5.4f + i * 1.25f, 90, V(0.9f, 2.1f, 0.9f));
            for (int i = 0; i < 6; i++) if (i != 3) Fill("locker", 19.8f + i * 0.5f, 17.55f, 180, V(0.49f, 1.95f, 0.45f));
            Tables(16.4f, 7.2f, "tableRound", "chairDesk", 5, 0.8f, "laptop"); Tables(12.2f, 5.2f, "tableRound", "chairDesk", 4, 0.7f, "laptop"); Pod(6.2f, 5.6f, 0, "#3A4250"); Pod(23.6f, 13.2f, 270, "#3A4250"); Fill("caseBoard", 18.2f, 4.0f, 180, V(1.6f, 1.6f, 0.4f));
            Fill("vending", 25.6f, 17.4f, 180, V(0.98f, 1.9f, 0.8f)); Fill("waterCooler", 24.6f, 17.5f, 180, V(0.34f, 1.25f, 0.34f)); Fill("ammoShelf", 27.5f, 5.9f, 270, V(1.4f, 1.9f, 0.45f)); Fill("armorStand", 25.2f, 1.6f, 200, V(0.6f, 1.7f, 0.5f));
        }

        void Rows(float x, float z, int seed, bool sitter)
        {
            if (Claim(x - 0.8f, z - 1.1f, x + 0.8f, z + 0.45f)) Desk(V(x, 0, z), 0, seed, sitter, "computerScreen", true);
        }

        void DressExecutive()
        {
            Tables(8.6f, 11.6f, "tableRound", "chairDesk", 6, 1.0f, "bouquet"); Pod(6.4f, 3.4f, 0, "#5A2E2A"); Pod(24.2f, 14.4f, 270, "#2E3442"); Fill("sculpture", 14.6f, 2.6f, 180, V(1.1f, 1.9f, 1.1f)); Fill("sculpture", 19.0f, 14.6f, 180, V(1.1f, 1.9f, 1.1f));
            for (int i = 0; i < 4; i++) Fill("bookcaseOpenLow", 2.4f + i * 1.7f, 17.6f, 180, V(1.65f, 0.88f, 0.42f)); for (int i = 0; i < 3; i++) Fill("bookcaseOpenLow", 21.0f + i * 1.7f, 17.6f, 180, V(1.65f, 0.88f, 0.42f));
            Fill("golfBag", 18.0f, 6.0f, 90, V(0.4f, 1.2f, 0.4f)); Fill("filing", 12.0f, 8.4f, 180, V(0.9f, 1.05f, 0.5f)); Fill("lampRoundFloor", 26.6f, 11.4f, 0, V(0.45f, 1.7f, 0.45f));
        }

        void DressSkyLounge()
        {
            Pod(17.6f, 13.4f, 180, "#4A2E52"); Pod(26.0f, 7.5f, 270, "#4A2E52"); Pod(4.4f, 13.4f, 90, "#4A2E52"); Pod(10.4f, 13.2f, 180, "#4A2E52");
            foreach (var (x, z) in new[] { (6.4f, 4.2f), (6.4f, 8.6f), (9.0f, 6.4f), (18.6f, 6.6f), (18.6f, 9.2f), (9.6f, 9.6f), (13.8f, 9.6f) })
                if (Fill("highTable", x, z, 0, V(0.75f, 1.08f, 0.75f)) != null) Put(new[] { "bottleService" }, V(x, 1.08f, z), x * 40, V(0.4f, 0.42f, 0.4f), false);
            foreach (var x in new[] { 11.2f, 16.8f }) Fill("speakerStack", x, 2.0f, 0, V(1.0f, 2.3f, 0.9f)); Fill("grandPiano", 20.6f, 15.4f, 200, V(1.5f, 1.0f, 1.9f));
            foreach (var x in new[] { 6f, 14f, 22f }) Skin.Tall.Add(Put(new[] { "chandelier" }, V(x, 2.4f, 10.4f), 0, V(1.4f, Skin.H - 2.4f, 1.4f), false));
            foreach (var x in new[] { 0.5f, 9.4f, 18.8f, 27.5f }) if (x > 10 || x < 1) Skin.Tall.Add(Put(new[] { "drape" }, V(x, 0, PlateD - 0.25f), 180, V(1.1f, Skin.H - 0.1f, 0.2f), false));
        }

        void DressPenthouse()
        {
            Fill("grandPiano", 14.6f, 6.6f, 215, V(1.6f, 1.05f, 2.0f)); Tables(8.6f, 10.2f, "tableRound", "chairCushion", 6, 0.95f, "bouquet"); Pod(20.2f, 7.8f, 90, "#C9B79A"); Fill("fireplace", 0.6f, 5.0f, 90, V(1.9f, 1.3f, 0.5f));
            for (int i = 0; i < 4; i++) Fill("kitchenCabinet", 4.2f + i * 1.0f, 17.35f, 180, V(0.98f, 0.9f, 0.7f)); for (int i = 0; i < 3; i++) Fill("stoolBar", 2.6f + i * 1.1f, 12.2f, 0, V(0.45f, 0.8f, 0.45f));
            Fill("bathtub", 19.4f, 16.9f, 180, V(1.8f, 0.62f, 0.85f)); for (int i = 0; i < 2; i++) Fill("bookcaseClosedDoors", 27.35f, 12.4f + i * 1.3f, 270, V(1.2f, 2.0f, 0.6f)); Fill("sideTable", 21.6f, 17.2f, 180, V(0.45f, 0.5f, 0.45f)); Rug(V(23.5f, 0.012f, 14.2f), V(3.8f, 0.01f, 2.6f), "#D9CDB8"); Fill("easel", 25.6f, 2.0f, 200, V(0.95f, 1.85f, 0.8f));
            for (int i = 0; i < 3; i++) Fill("bookcaseOpenLow", 27.6f, 5.0f + i * 1.5f, 270, V(1.4f, 0.88f, 0.36f)); Fill("sculpture", 11.0f, 3.0f, 180, V(1.0f, 1.8f, 1.0f)); Fill("loungeDesignChair", 4.0f, 3.2f, 60, V(0.85f, 0.9f, 0.85f)); Fill("lampRoundFloor", 9.6f, 5.4f, 0, V(0.45f, 1.7f, 0.45f));
            foreach (var x in new[] { 8.6f }) Skin.Tall.Add(Put(new[] { "chandelier" }, V(x, 2.2f, 10.2f), 0, V(1.3f, Skin.H - 2.2f, 1.3f), false));
        }

        void DressVacant(int f)
        {
            FillTall("column", 8, 9.5f, V(0.6f, Skin.H, 0.6f)); FillTall("column", 20, 9.5f, V(0.6f, Skin.H, 0.6f));
            Fill("buildStack", 4.4f, 7.4f, 0, V(2.4f, 0.95f, 1.2f)); Fill("buildStack", 23.6f, 7.6f, 90, V(2.4f, 0.7f, 1.2f)); Fill("workbench", 6.0f, 12.8f, 180, V(1.9f, 0.9f, 0.7f)); Fill("toolChest", 9.6f, 13.6f, 180, V(0.9f, 1.05f, 0.5f)); Fill("handTruck", 22.0f, 4.0f, 150, V(0.6f, 1.25f, 0.5f));
            Fill("oilDrum", 26.4f, 12.8f, 0, V(0.58f, 0.88f, 0.58f)); Fill("compressor", 18.6f, 13.6f, 200, V(1.0f, 0.8f, 0.5f)); for (int i = 0; i < 3; i++) Fill("cardboardBoxClosed", 10.6f + i * 1.8f, 3.4f + i % 2 * 0.5f, i * 20, V(0.6f, 0.5f, 0.6f));
        }

        void DressRoof(int kind)
        {
            foreach (var (x, z) in new[] { (24.6f, 8.6f), (24.6f, 11.2f), (2.4f, 15.4f), (5.2f, 15.4f) }) if (kind != 1) Fill("acUnit", x, z, 180, V(1.9f, 1.35f, 1.2f));
            foreach (var (x, z) in new[] { (0.6f, 4.75f), (0.6f, 8.25f), (0.6f, 13f), (27.4f, 4.75f), (27.4f, 8.25f), (27.4f, 13f) }) Fill("planterBox", x, z, x < 5 ? 90 : 270, V(1.7f, 1.0f, 0.5f));
            if (kind != 1) return;
            for (int i = 0; i < 4; i++) Fill("loungeChairRelax", 4.2f + i * 2.4f, 15.2f, 180, V(0.8f, 0.8f, 1.7f)); foreach (var x in new[] { 5.6f, 11.2f, 16.8f }) Fill("planterBox", x, 0.6f, 0, V(1.7f, 1.0f, 0.5f)); Fill("longBar", 17.2f, 12.6f, 270, V(3.0f, 1.08f, 0.8f)); Fill("pottedPlant", 18.2f, 4.0f, 0, V(0.9f, 2.0f, 0.9f)); Fill("pottedPlant", 26.6f, 10.6f, 0, V(0.9f, 2.0f, 0.9f));
        }
    }
}
