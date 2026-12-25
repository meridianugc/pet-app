using UnityEngine;

namespace PocketPet
{
    /// The service floor of The Vantage: the laundry room, the storage cages and the residents' workshop.
    public partial class Workplace
    {
        static readonly Town.Decor LaundryDecor = Furnish("#B58A5C", "#EDEBE4", "#2F7F8C", "#DAD8D0", "#7FA3A8", "#3A3F44", true, 1);

        void Laundry(RealtySave r)
        {
            Town.Fit.Look = LaundryDecor; float H = Skin.H; FloorMat(Surf.Get("terrazzo", "#A9A8A2"));
            var white = Look.Paint("#E9ECE8"); var teal = Look.Paint("#5F8F94"); var trim = Look.Paint("#F2F2EC"); var brick = Surf.Get("brick", "#B0705A"); var tile = Surf.Get("tile", "#DCE8E6", 1.6f);
            GameObject Set(string name, float x, float y, float z, int facing, float w, float h, float d, bool block = false) => Put(new[] { name }, V(x, y, z), facing, V(w, h, d), block);
            void High(string name, float x, float y, float z, int facing, float w, float h, float d) => Skin.Tall.Add(Set(name, x, y, z, facing, w, h, d));

            // ---- Laundry room ----
            Partition(0, 10.94f, 10, 11.06f, teal, trim, 2.5f); Partition(9.94f, 11, 10.06f, 18, teal, trim, 13.5f); Look.Ground(root, new Rect(O.x + 0.06f, O.z + 11.06f, 9.88f, 6.88f), 0.01f, Surf.Get("tile", "#C9CFCB", 0.9f), "Laundry floor");
            tallWalls.Box(tile, P(5, H / 2, 17.94f), V(9.9f, H, 0.08f));
            for (int i = 0; i < 6; i++) { Set("washer", 1.95f + i * 0.9f, 0, 17.45f, 180, 0.86f, 0.95f, 0.76f); High("dryer", 1.95f + i * 0.9f, 0.96f, 17.45f, 180, 0.86f, 0.95f, 0.76f); } BlockRect(1.4f, 17.05f, 7.0f, 18);
            Spot("laundry", "Laundry room", V(4.2f, 0, 17.4f), V(5.6f, 1.9f, 0.8f), V(4.5f, 0, 16.3f), 0, V(4.5f, 0.9f, 17.0f));
            Set("kitchenSink", 7.6f, 0, 17.56f, 180, 0.95f, 0.92f, 0.62f, true); Set("kitchenCabinet", 8.55f, 0, 17.56f, 180, 0.95f, 0.92f, 0.62f, true); High("wallCabinet", 8.05f, 1.62f, 17.72f, 180, 1.85f, 0.72f, 0.34f); Set("trashcan", 9.55f, 0, 17.5f, 180, 0.4f, 0.62f, 0.4f, true);
            Set("table", 6.0f, 0, 13.9f, 0, 2.4f, 0.88f, 1.0f, true); foreach (var (x, z, s) in new[] { (5.2f, 13.75f, 0), (5.65f, 14.05f, 1), (6.7f, 13.85f, 2) }) Set("towelShelf", x, 0.88f, z, 180, 0.36f, 0.3f, 0.3f); Set("clothesBasket", 7.6f, 0, 14.2f, 0, 0.5f, 0.42f, 0.5f, true); Set("clothesBasket", 4.3f, 0, 13.6f, 0, 0.5f, 0.42f, 0.5f, true);
            Stander("folder", "Casual3_Female", 5, V(6.4f, 0, 15.0f), 180, Gesture.Kind.Box); Set("bench", 0.5f, 0, 14.3f, 90, 1.8f, 0.46f, 0.45f, true); Set("clothesRail", 1.5f, 0, 11.5f, 0, 1.0f, 1.75f, 0.5f, false); Set("vending", 9.5f, 0, 11.75f, 270, 0.98f, 1.95f, 0.8f, true); Set("passShelf", 9.72f, 0, 15.6f, 270, 1.6f, 1.7f, 0.4f, true);
            High("poolClock", 5, 2.35f, 11.1f, 0, 0.5f, 0.5f, 0.06f); Label(V(5.2f, 2.5f, 17.86f), 180, "LAUNDRY", "#2F5F66", 2.2f, 0.4f); Label(V(10.09f, 2.6f, 13.5f), 270, "LAUNDRY", "#2F5F66", 1.7f, 0.32f);
            Skin.Tall.Add(Town.Fit.Picture(root, P(7.4f, 1.7f, 11.09f), 180, 1.2f, 0.7f, 4, "#B58A5C"));

            // ---- Storage: five cages of welded wire on timber frames, with an aisle behind them along the glass ----
            var frame = Surf.Get("timber", "#A37A50"); var wire = Shapes.Mat(Shapes.Hex("#8C949B"), 0.7f); var lockm = Shapes.Mat(Shapes.Hex("#B8924A"), 0.85f); var k = new Kit { Chart = true }; const float z0 = 3, z1 = 7, hgt = 2.4f; const float x0 = 9, w0 = 3;
            void Mesh(bool alongX, float at, float a, float b)
            {
                for (float t = a; t <= b + 0.01f; t += 1.0f) k.Box(frame, alongX ? P(t, hgt / 2, at) : P(at, hgt / 2, t), V(0.07f, hgt, 0.07f)); foreach (float y in new[] { 0.05f, 1.2f, hgt }) k.Box(frame, alongX ? P((a + b) / 2, y, at) : P(at, y, (a + b) / 2), alongX ? V(b - a, 0.07f, 0.05f) : V(0.05f, 0.07f, b - a));
                for (float t = a + 0.1f; t < b; t += 0.1f) k.Box(wire, alongX ? P(t, hgt / 2, at) : P(at, hgt / 2, t), V(0.006f, hgt, 0.006f), 0, 0.5f, false, false); for (float y = 0.15f; y < hgt; y += 0.1f) k.Box(wire, alongX ? P((a + b) / 2, y, at) : P(at, y, (a + b) / 2), alongX ? V(b - a, 0.006f, 0.006f) : V(0.006f, 0.006f, b - a), 0, 0.5f, false, false);
            }
            Mesh(true, z0, x0, x0 + w0 * 5); Mesh(true, z1, x0, x0 + w0 * 5); for (int i = 0; i <= 5; i++) Mesh(false, x0 + i * w0, z0, z1);
            for (int i = 0; i < 5; i++) { float x = x0 + i * w0 + 1.5f; k.Box(frame, P(x, 2.05f, z1 + 0.05f), V(1.0f, 0.09f, 0.05f)); foreach (int e in new[] { -1, 1 }) k.Box(frame, P(x + e * 0.48f, 1.05f, z1 + 0.05f), V(0.09f, 2.05f, 0.05f)); k.Box(lockm, P(x + 0.44f, 1.05f, z1 + 0.09f), V(0.07f, 0.09f, 0.035f)); }
            k.Build(root, "Cages", false, true); BlockRect(x0 + 0.02f, z0 + 0.02f, x0 + w0 * 5 - 0.02f, z1 - 0.02f);
            for (int i = 0; i < 5; i++) Label(V(x0 + i * w0 + 1.5f, 2.22f, z1 + 0.09f), 0, "S" + (i + 1), "#3A3F44", 0.4f, 0.2f);
            void In(int cage, string name, float x, float y, float z, int facing, float w, float h, float d) => Set(name, x0 + cage * w0 + x, y, z0 + z, facing, w, h, d);
            In(0, "bookcaseOpen", 1.0f, 0, 0.3f, 0, 1.6f, 1.9f, 0.4f); In(0, "cardboardBoxClosed", 2.4f, 0, 0.6f, 15, 0.6f, 0.5f, 0.6f); In(0, "cardboardBoxClosed", 2.38f, 0.5f, 0.62f, 35, 0.5f, 0.4f, 0.5f); In(0, "spinBike", 1.1f, 0, 2.4f, 60, 0.6f, 1.2f, 1.2f); In(0, "golfBag", 2.5f, 0, 2.6f, 20, 0.4f, 1.2f, 0.4f);
            In(1, "loungeChair", 0.8f, 0, 0.9f, 30, 0.8f, 0.85f, 0.8f); In(1, "lampRoundFloor", 1.8f, 0, 0.5f, 0, 0.42f, 1.65f, 0.42f); In(1, "footlocker", 2.3f, 0, 1.4f, 270, 0.9f, 0.45f, 0.5f); In(1, "guitar", 0.4f, 0, 2.5f, 90, 0.4f, 1.05f, 0.3f); In(1, "cardboardBoxClosed", 2.4f, 0, 2.7f, 10, 0.6f, 0.5f, 0.6f);
            In(2, "ammoShelf", 1.5f, 0, 0.35f, 0, 2.4f, 1.9f, 0.5f); In(2, "toolChest", 0.6f, 0, 2.3f, 90, 0.8f, 1.0f, 0.5f); for (int i = 0; i < 3; i++) In(2, "cardboardBoxClosed", 2.3f, i * 0.46f, 2.2f, i * 14, 0.62f, 0.46f, 0.55f);
            In(3, "bedSingle", 0.8f, 0, 1.4f, 0, 0.95f, 0.8f, 2.0f); In(3, "televisionVintage", 2.3f, 0.5f, 0.6f, 330, 0.7f, 0.6f, 0.45f); In(3, "footlocker", 2.3f, 0, 0.6f, 330, 0.95f, 0.5f, 0.55f); In(3, "mannequin", 2.3f, 0, 2.2f, 340, 0.5f, 1.6f, 0.5f);
            In(4, "bookcaseOpen", 1.5f, 0, 0.3f, 0, 2.2f, 1.9f, 0.4f); In(4, "easel", 0.8f, 0, 2.2f, 20, 0.8f, 1.6f, 0.7f); In(4, "handTruck", 2.5f, 0, 1.6f, 270, 0.5f, 1.2f, 0.45f); In(4, "cardboardBoxClosed", 2.2f, 0, 2.7f, 25, 0.6f, 0.5f, 0.6f);
            Spot("cages", "Storage cages", V(16.5f, 0, z1), V(15, 2.4f, 0.3f), V(16.5f, 0, 8.4f), 180, V(16.5f, 1.2f, z1 + 0.1f)); Label(V(16.5f, 2.75f, z1 + 0.05f), 0, "RESIDENT STORAGE", "#2F5F66", 3.6f, 0.36f);

            // ---- Workshop ----
            Partition(19.94f, 11, 20.06f, 18, brick, trim, 13.5f); Partition(20, 10.94f, 28, 11.06f, brick, trim, 26.5f); Look.Ground(root, new Rect(O.x + 20.06f, O.z + 11.06f, 7.88f, 6.88f), 0.01f, Surf.Get("concrete", "#8F8E8A"), "Workshop floor"); tallWalls.Box(white, P(24, H / 2, 17.94f), V(7.9f, H, 0.08f));
            Set("workbench", 22.4f, 0, 17.4f, 180, 2.4f, 0.95f, 0.75f, true); High("pegTools", 22.4f, 1.15f, 17.86f, 180, 2.4f, 1.2f, 0.1f); Set("toolChest", 24.4f, 0, 17.5f, 180, 1.0f, 1.1f, 0.55f, true); Set("ammoShelf", 26.6f, 0, 17.55f, 180, 1.8f, 1.95f, 0.5f, true); Set("workbench", 24.2f, 0, 14.2f, 0, 2.2f, 0.92f, 0.9f, true); foreach (var x in new[] { 23.4f, 25.0f }) Set("stoolBarSquare", x, 0, 13.2f, 0, 0.4f, 0.68f, 0.4f);
            Set("compressor", 27.3f, 0, 14.6f, 270, 0.95f, 0.8f, 0.5f, true); Set("buildStack", 20.7f, 0, 16.0f, 90, 1.8f, 0.7f, 0.9f, true); Set("handTruck", 20.5f, 0, 12.0f, 90, 0.5f, 1.2f, 0.45f, true); Set("oilDrum", 27.4f, 0, 12.2f, 270, 0.55f, 0.85f, 0.55f, true); Label(V(19.91f, 2.6f, 13.5f), 90, "WORKSHOP", "#7A3B2A", 1.8f, 0.32f);
            // By the elevator: parcels, carts and a place to sit down.
            Set("mailWall", 10.25f, 0, 16.2f, 90, 2.2f, 1.9f, 0.4f, true); foreach (float z in new[] { 12.0f, 16.0f }) Set("bench", 19.6f, 0, z == 12f ? 12.2f : 15.6f, 270, 1.4f, 0.46f, 0.42f, true); Set("handTruck", 19.6f, 0, 14.6f, 270, 0.5f, 1.2f, 0.45f, true); Rug(V(14, 0.012f, 14.4f), V(2.6f, 0.01f, 4.2f), "#5E7F84");
            Set("tableRound", 4.0f, 0, 6.4f, 0, 1.2f, 0.75f, 1.2f, true); for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, 45 + i * 90, 0) * V(0, 0, 0.95f); Set("chairModernCushion", 4.0f + q.x, 0, 6.4f + q.z, 225 + i * 90, 0.5f, 0.88f, 0.5f); } Set("bouquet", 4.0f, 0.75f, 6.4f, 0, 0.32f, 0.42f, 0.32f); Set("bookcaseOpenLow", 7.4f, 0, 10.7f, 180, 1.6f, 0.88f, 0.36f, true); Set("arcade", 5.6f, 0, 10.45f, 180, 0.75f, 1.8f, 0.8f, true); Rug(V(4.0f, 0.012f, 6.4f), V(3.4f, 0.01f, 3.4f), "#7FA3A8");
        }

        void DressLaundry()
        {
            foreach (var x in new[] { 5.6f, 11.2f, 16.8f, 22.4f }) Fill("planterBox", x, 0.45f, 0, V(1.7f, 0.95f, 0.42f)); foreach (var z in new[] { 4.75f, 8.25f }) { Fill("planterBox", 0.45f, z, 90, V(1.4f, 0.95f, 0.42f)); Fill("planterBox", 27.55f, z, 270, V(1.4f, 0.95f, 0.42f)); } foreach (var (x, z) in new[] { (0.7f, 0.7f), (27.3f, 0.7f), (26.4f, 8.4f) }) Fill("pottedPlant", x, z, 0, V(0.7f, 1.9f, 0.7f));
        }
    }
}
