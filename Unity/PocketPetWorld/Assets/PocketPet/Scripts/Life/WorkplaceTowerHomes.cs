using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Puts away what's in the apartments you can't see into. You see into one from inside it, or from outside
    /// close enough to its open door; further along the hallway only the door frame shows. From above all of it shows.
    public class HomeVeil : MonoBehaviour
    {
        public readonly List<(GameObject home, Rect area, float door)> Homes = new List<(GameObject, Rect, float)>();
        public float Top;
        Camera cam;

        void LateUpdate()
        {
            if (cam == null) { cam = Camera.main; if (cam == null) return; }
            Look(cam.transform.position);
        }

        public void Look(Vector3 at)
        {
            foreach (var (home, area, door) in Homes)
            {
                bool see = at.y > Top || Mathf.Abs(at.x - door) < 7f || area.Contains(new Vector2(at.x, at.z));
                if (home != null && home.activeSelf != see) home.SetActive(see);
            }
        }
    }

    /// The apartments on floors 4 to 22 of The Vantage. Every one has a bedroom, a bathroom, a kitchen and
    /// a living room, whoever has it: a tenant, nobody yet, short-stay guests, or one of the side businesses.
    public partial class Workplace
    {
        /// Four tastes, so no two neighbors live the same way.
        static readonly (string floor, string wall, string rug, string tile, string bath, Town.Decor decor)[] Homes =
        {
            ("#B48A5C", "#E6DFD0", "#7F9186", "#DDE5DC", "#8FB3AC", Furnish("#A9764A", "#4F6B5E", "#C0713F", "#E4DCCD", "#8FA294", "#8A6A3A", false, 1)),
            ("#7A583C", "#D9DDDC", "#39506B", "#E9E6DF", "#54718C", Furnish("#6B4730", "#2F4257", "#C99A3A", "#D8D4CB", "#5F7388", "#25272B", false, 1)),
            ("#C6A57C", "#EFE6D8", "#C98F78", "#F0E8DA", "#D6B7A2", Furnish("#C49A66", "#EDE7DA", "#B5604A", "#E9E2D3", "#D8C3AC", "#B8924A", false, 5)),
            ("#8C8378", "#D5D0C8", "#4A4C52", "#C9CCCB", "#6F7472", Furnish("#5A4636", "#33363B", "#7E9C5A", "#55585C", "#A6A19A", "#1C1E21", false, 2)),
        };

        /// Where everything stands in one apartment. D is C seen in a mirror, a little narrower.
        struct HomePlan { public Rect All, Bed, Bath, Living, Nook; }

        static readonly HomePlan[] Plans =
        {
            new HomePlan { All = Rect.MinMaxRect(0, 11.5f, 11.5f, 18), Bed = Rect.MinMaxRect(0, 11.5f, 4, 18), Bath = Rect.MinMaxRect(8, 11.5f, 11.5f, 14.5f), Living = Rect.MinMaxRect(4, 11.5f, 8, 18), Nook = Rect.MinMaxRect(8, 14.5f, 11.5f, 18) },
            new HomePlan { All = Rect.MinMaxRect(20, 11.5f, 28, 18), Bed = Rect.MinMaxRect(25, 14, 28, 18), Bath = Rect.MinMaxRect(25, 11.5f, 28, 14), Living = Rect.MinMaxRect(20, 11.5f, 25, 18), Nook = Rect.MinMaxRect(20, 11.5f, 21, 18) },
            new HomePlan { All = Rect.MinMaxRect(0, 0, 14.5f, 7.5f), Bed = Rect.MinMaxRect(0, 0, 5, 7.5f), Bath = Rect.MinMaxRect(10, 5, 14.5f, 7.5f), Living = Rect.MinMaxRect(5, 0, 10, 7.5f), Nook = Rect.MinMaxRect(10, 0, 14.5f, 5) },
            new HomePlan { All = Rect.MinMaxRect(14.5f, 0, 28, 7.5f), Bed = Rect.MinMaxRect(23, 0, 28, 7.5f), Bath = Rect.MinMaxRect(14.5f, 5, 19, 7.5f), Living = Rect.MinMaxRect(19, 0, 23, 7.5f), Nook = Rect.MinMaxRect(14.5f, 0, 19, 5) },
        };

        void Apartment(int f, int s, int kind, AptUnit u)
        {
            int seed = f * 5 + s * 3 + kind; var h = Homes[(f + s * 3) % 4]; var p = Plans[s]; var paint = Look.Paint(h.wall); var trim = Look.Paint("#F6F1E6"); bool side = kind == 2 || kind == 3 || kind == 5 || kind == 6;
            var was = Town.Fit.Look; Town.Fit.Look = h.decor;

            // Floors, inner walls and the open front door.
            void Floor(Rect r, Material m, string name) => Look.Ground(root, new Rect(O.x + r.x + 0.06f, O.z + r.y + 0.06f, r.width - 0.12f, r.height - 0.12f), 0.01f, m, name);
            Floor(p.All, Surf.Get("planks", h.floor), "Apartment floor"); Look.Ground(root, new Rect(O.x + p.Bath.x + 0.06f, O.z + p.Bath.y + 0.06f, p.Bath.width - 0.12f, p.Bath.height - 0.12f), 0.014f, Surf.Get(seed % 2 == 0 ? "mosaic" : "tile", h.bath), "Bathroom floor");
            switch (s)
            {
                case 0: Partition(3.94f, 11.5f, 4.06f, 17.95f, paint, trim, 12.5f); Partition(7.94f, 11.5f, 8.06f, 14.5f, paint, trim, 12.5f); Partition(8, 14.44f, 11.45f, 14.56f, paint, trim); break;
                case 1: Partition(24.94f, 11.5f, 25.06f, 14, paint, trim, 12.5f); Partition(25, 13.94f, 28, 14.06f, paint, trim); break;
                case 2: Partition(4.94f, 0.05f, 5.06f, 7.5f, paint, trim, 5.5f); Partition(9.94f, 5, 10.06f, 7.5f, paint, trim, 6.5f); Partition(10, 4.94f, 14.45f, 5.06f, paint, trim); break;
                default: Partition(22.94f, 0.05f, 23.06f, 7.5f, paint, trim, 5.5f); Partition(18.94f, 5, 19.06f, 7.5f, paint, trim, 6.5f); Partition(14.55f, 4.94f, 19, 5.06f, paint, trim); break;
            }
            foreach (var r in new[] { p.Bed, p.Bath, p.Living }) rooms.Add(new Rect(O.x + r.x, O.z + r.y, r.width, r.height));
            bool north = s < 2; float doorX = s == 0 ? 6.1f : s == 1 ? 22.1f : s == 2 ? 7.1f : 21.1f, doorZ = north ? 11.5f : 7.5f, inZ = north ? 1 : -1;
            // The front door stands open against the wall inside, with a number, a lever and a peephole.
            var leaf = Surf.Get("timber", "#6B4A33"); float dx = doorX - 0.98f, dz = doorZ + inZ * 0.1f; tallWalls.Box(leaf, P(dx, 1.06f, dz), V(0.94f, 2.12f, 0.045f)); foreach (var y in new[] { 0.55f, 1.55f }) tallWalls.Box(leaf, P(dx, y, dz + inZ * 0.026f), V(0.66f, 0.78f, 0.012f)); var brass = Shapes.Mat(Shapes.Hex("#B8924A"), 0.8f); tallWalls.Box(brass, P(dx - 0.38f, 1.02f, dz + inZ * 0.05f), V(0.13f, 0.025f, 0.03f)); tallWalls.Box(brass, P(dx - 0.42f, 1.02f, dz + inZ * 0.032f), V(0.05f, 0.18f, 0.012f)); Rug(V(doorX, 0.016f, doorZ + inZ * 0.75f), V(1.0f, 0.01f, 0.6f), h.rug);

            // What's in the home hangs from one root, so it can be put away while you can't see it. The people stay.
            var floorRoot = root; var home = new GameObject("Home " + s).transform; home.SetParent(floorRoot, false); root = home;
            HomeKitchen(s, seed, h.tile); HomeBath(s, seed, h.bath);
            if (!side || kind == 5) HomeCurtains(s, h.decor); else HomeBlackout(s);
            switch (kind)
            {
                case 0: VacantHome(s, seed); break;
                case 2: GrowHome(p); break;
                case 3: StashHome(s, seed); break;
                case 4: GuestHome(s, seed); break;
                case 5: CardHome(s, seed); break;
                case 6: SafeHome(s, seed); break;
                default: LivedIn(f, s, seed, u, h.rug); break;
            }
            foreach (var a in home.GetComponentsInChildren<Avatar>(true)) a.transform.SetParent(floorRoot, true);
            root = floorRoot; Town.Fit.Look = was;
            var veil = floorRoot.GetComponent<HomeVeil>(); if (veil == null) veil = floorRoot.gameObject.AddComponent<HomeVeil>();
            veil.Homes.Add((home.gameObject, new Rect(O.x + p.All.x, O.z + p.All.y, p.All.width, p.All.height), O.x + doorX)); veil.Top = O.y + (Skin != null ? Skin.H : 3.7f);
        }

        /// The kitchen wall: fridge, worktops, stove, sink, a hood, and cupboards or an open shelf over tile.
        void HomeKitchen(int s, int seed, string tileHex)
        {
            float x = s == 0 ? 11.42f : s == 1 ? 20.08f : s == 2 ? 14.42f : 14.58f, z0 = s == 0 ? 14.6f : s == 1 ? 13.2f : 1.75f, z1 = s == 0 ? 17.85f : s == 1 ? 16.8f : 4.92f; bool right = s == 0 || s == 2; int facing = right ? 270 : 90; float d = right ? -1 : 1, len = z1 - z0;
            bool flip = s != 0; float Z(float t) => flip ? z1 - t : z0 + t; float at = 0;
            void Piece(string name, float w, float hgt, float deep) { Put(new[] { name }, V(x + d * (deep / 2 + 0.02f), 0, Z(at + w / 2)), facing, V(w, hgt, deep)); at += w; }
            float rest = (len - 0.8f - 0.76f - 0.85f) / 2; Piece("kitchenFridge", 0.8f, 1.8f, 0.7f); Piece("kitchenCabinet", rest, 0.92f, 0.64f); float stove = at + 0.38f; Piece("kitchenStove", 0.76f, 0.92f, 0.66f); Piece("kitchenSink", 0.85f, 0.92f, 0.64f); Piece("kitchenCabinetDrawer", rest, 0.92f, 0.64f);
            GameObject Up(string name, float t, float y, Vector3 size) { var g = Put(new[] { name }, V(x + d * 0.005f, y, Z(t)), facing, size, false); Skin.Tall.Add(g); return g; }
            Skin.Tall.Add(Put(new[] { "hoodModern" }, V(x + d * 0.27f, 1.62f, Z(stove)), facing, V(0.76f, 0.7f, 0.5f), false));
            tallWalls.Box(Surf.Get("tile", tileHex, 1.6f), P(x, 1.27f, Z(0.8f + (len - 0.8f) / 2)), V(0.02f, 0.7f, len - 0.8f)); float a0 = 0.8f + rest / 2, b0 = stove + 0.38f + (0.85f + rest) / 2;
            if (seed % 2 == 0) { Up("wallCabinet", a0, 1.62f, V(rest - 0.02f, 0.72f, 0.34f)); Up("wallCabinet", b0, 1.62f, V(0.85f + rest - 0.02f, 0.72f, 0.34f)); }
            else { Up("wallCabinet", a0, 1.62f, V(rest - 0.02f, 0.72f, 0.34f)); Up("kitchenSplash", b0, 0.95f, V(0.85f + rest - 0.02f, 1.0f, 0.2f)); }
            void On(string name, float t, Vector3 size) => Put(new[] { name }, V(x + d * 0.24f, 0.92f, Z(t)), facing, size, false);
            On(seed % 3 == 0 ? "toaster" : "kitchenCoffeeMachine", a0, V(0.3f, seed % 3 == 0 ? 0.2f : 0.36f, 0.24f)); On(seed % 2 == 0 ? "kitchenMicrowave" : "plateStack", stove + 0.38f + 0.85f + rest / 2, seed % 2 == 0 ? V(0.46f, 0.28f, 0.32f) : V(0.26f, 0.2f, 0.26f));
        }

        void HomeBath(int s, int seed, string hex)
        {
            var tile = Surf.Get("tile", hex, 1.4f); bool tub = s >= 2 || seed % 3 == 0 && s == 0; float X(float x) => s == 3 ? 29 - x : x; int F(int f) => s == 3 ? (360 - f) % 360 : f;
            void Sheet(float x0, float z0, float x1, float z1) { tallWalls.Box(tile, P((x0 + x1) / 2, 0.65f, (z0 + z1) / 2), V(Mathf.Max(0.016f, x1 - x0), 1.3f, Mathf.Max(0.016f, z1 - z0))); }
            void High(string name, float x, float y, float z, int f, Vector3 size) => Skin.Tall.Add(Put(new[] { name }, V(x, y, z), f, size, false));
            if (s == 0)
            {
                Sheet(8.1f, 11.57f, 11.4f, 11.57f); Sheet(8.1f, 14.43f, 11.4f, 14.43f); Sheet(11.43f, 11.6f, 11.43f, 14.4f);
                if (tub) Put(new[] { "bathtub" }, V(10.95f, 0, 12.55f), 270, V(1.75f, 0.58f, 0.8f)); else Put(new[] { "shower" }, V(10.78f, 0, 12.25f), 270, V(1.25f, 2.3f, 1.2f));
                Put(new[] { "toilet" }, V(11.05f, 0, 13.95f), 270, V(0.42f, 0.78f, 0.68f)); Put(new[] { "bathroomSink" }, V(9.3f, 0, 14.16f), 180, V(0.95f, 0.9f, 0.5f)); High("bathroomMirror", 9.3f, 1.2f, 14.41f, 180, V(0.8f, 0.8f, 0.05f)); High("towelRail", 9.2f, 0.75f, 11.6f, 0, V(0.55f, 1.0f, 0.12f)); Rug(V(9.4f, 0.018f, 13.2f), V(0.9f, 0.01f, 0.6f), "#EDE7DA");
            }
            else if (s == 1)
            {
                Sheet(25.1f, 11.57f, 27.9f, 11.57f); Sheet(25.1f, 13.93f, 27.9f, 13.93f); tallWalls.Box(Shapes.Mat(Shapes.Hex("#EDEDE8"), 0.2f), P(27.86f, 1.95f, 12.75f), V(0.03f, 2.0f, 2.4f));
                Put(new[] { "shower" }, V(27.2f, 0, 12.22f), 270, V(1.2f, 2.3f, 1.15f)); Put(new[] { "toilet" }, V(27.4f, 0, 13.4f), 270, V(0.42f, 0.78f, 0.68f)); Put(new[] { "bathroomSink" }, V(25.75f, 0, 13.68f), 180, V(0.8f, 0.9f, 0.46f)); High("bathroomMirror", 25.75f, 1.2f, 13.9f, 180, V(0.7f, 0.8f, 0.05f)); High("towelRail", 25.9f, 0.75f, 11.6f, 0, V(0.5f, 1.0f, 0.12f));
            }
            else
            {
                Sheet(X(s == 3 ? 14.4f : 10.1f), 7.43f, X(s == 3 ? 10.1f : 14.4f), 7.43f); Sheet(X(s == 3 ? 14.4f : 10.1f), 5.07f, X(s == 3 ? 10.1f : 14.4f), 5.07f); Sheet(X(14.42f), 5.1f, X(14.42f), 7.4f);
                Put(new[] { "bathtub" }, V(X(13.95f), 0, 6.25f), F(270), V(1.8f, 0.58f, 0.82f)); Put(new[] { "toilet" }, V(X(12.7f), 0, 7.05f), 180, V(0.42f, 0.78f, 0.68f)); Put(new[] { "bathroomSink" }, V(X(11.3f), 0, 7.16f), 180, V(1.1f, 0.9f, 0.5f)); High("bathroomMirror", X(11.3f), 1.2f, 7.41f, 180, V(0.95f, 0.85f, 0.05f)); High("towelRail", X(12.0f), 0.75f, 5.1f, 0, V(0.55f, 1.0f, 0.12f)); Rug(V(X(12.5f), 0.018f, 6.2f), V(1.0f, 0.01f, 0.6f), "#EDE7DA");
            }
        }

        void HomeCurtains(int s, Town.Decor d)
        {
            void Pair(float a, float b, float at, int f) { foreach (var t in new[] { a, b }) Skin.Tall.Add(Put(new[] { "drape" }, f == 0 || f == 180 ? V(t, 0, at) : V(at, 0, t), f, V(0.85f, Skin.H - 0.35f, 0.18f), false)); }
            if (s == 0) { Pair(0.55f, 3.45f, 17.72f, 180); Pair(4.55f, 7.6f, 17.72f, 180); Pair(12.2f, 17.0f, 0.28f, 90); } else if (s == 1) { Pair(20.75f, 24.6f, 17.72f, 180); Pair(25.4f, 27.4f, 17.72f, 180); }
            else if (s == 2) { Pair(0.6f, 4.5f, 0.28f, 0); Pair(5.5f, 9.6f, 0.28f, 0); Pair(0.75f, 6.9f, 0.28f, 90); } else { Pair(23.5f, 27.4f, 0.28f, 0); Pair(18.6f, 22.5f, 0.28f, 0); Pair(0.75f, 6.9f, 27.72f, 270); }
        }

        /// Nobody sees into these: blackout blinds pulled down over every window.
        void HomeBlackout(int s)
        {
            var m = Surf.Get("weave", "#23262B"); var a = Plans[s].All; float z = s < 2 ? 17.93f : 0.06f; tallWalls.Box(m, P(a.center.x, 1.95f, z), V(a.width - 0.2f, 2.0f, 0.03f)); if (s != 1) tallWalls.Box(m, P(s == 3 ? 27.94f : 0.06f, 1.95f, a.center.y), V(0.03f, 2.0f, a.height - 0.2f)); else tallWalls.Box(m, P(27.94f, 1.95f, 16), V(0.03f, 2.0f, 3.8f));
        }

        // ---------- Who has it ----------

        /// The spots each kind of home fills, the same for all: bed, sofa, television, table.
        (Vector3 at, int f) BedAt(int s) => s == 0 ? (V(2.88f, 0, 15.6f), 270) : s == 1 ? (V(26.6f, 0, 15.15f), 0) : s == 2 ? (V(3.88f, 0, 3.3f), 270) : (V(24.12f, 0, 3.3f), 90);
        (Vector3 at, int f) SofaAt(int s) => s == 0 ? (V(7.45f, 0, 16.2f), 270) : s == 1 ? (V(23.4f, 0, 17.3f), 180) : s == 2 ? (V(9.1f, 0, 3.3f), 270) : (V(19.75f, 0, 3.3f), 90);

        void Bedroom(int s, int seed, bool big)
        {
            var (at, f) = BedAt(s); var q = Quaternion.Euler(0, f, 0); Vector3 Off(float x, float z) => at + q * V(x, 0, z); float w = big ? 1.65f : 1.2f;   // -z of a piece is its front, so the head is behind
            Put(new[] { "bedDouble" }, at, f, V(w, 1.05f, 2.1f)); string lamp = seed % 2 == 0 ? "lampRoundTable" : "lampSquareTable";
            foreach (int e in new[] { -1, 1 }) { var n = Off(e * (w / 2 + 0.3f), -0.78f); if (n.x > 27.6f) continue; Put(new[] { "sideTable" }, n, f, V(0.44f, 0.5f, 0.42f), false); if (e < 0 || big) Put(new[] { lamp }, n + V(0, 0.5f, 0), f, V(0.26f, 0.42f, 0.26f), false); }
            if (s != 1) Rug(Off(0, 0.55f), f == 270 || f == 90 ? V(1.9f, 0.01f, 2.6f) : V(2.6f, 0.01f, 1.9f), "#DED6C6");
            if (s == 0) Put(new[] { "bookcaseClosedDoors" }, V(1.6f, 0, 11.95f), 0, V(1.7f, 2.05f, 0.6f)); else if (s == 1) Put(new[] { "cabinetBedDrawer" }, V(27.55f, 0, 17.3f), 270, V(0.95f, 0.85f, 0.45f)); else Put(new[] { "bookcaseClosedDoors" }, V(s == 2 ? 3.4f : 24.6f, 0, 7.08f), 180, V(1.7f, 2.05f, 0.6f));
            var pic = s == 0 ? (V(3.92f, 1.85f, 15.6f), 90) : s == 1 ? (V(26.6f, 1.85f, 14.08f), 180) : s == 2 ? (V(4.92f, 1.85f, 3.3f), 90) : (V(23.08f, 1.85f, 3.3f), 270); Skin.Tall.Add(Town.Fit.Picture(root, O + pic.Item1, pic.Item2, 1.0f, 0.62f, seed, "#6B4F2E"));
        }

        void LivingRoom(int s, int seed, string rug, bool tv = true)
        {
            var (at, f) = SofaAt(s); var q = Quaternion.Euler(0, f, 0); Vector3 Off(float x, float z) => at + q * V(x, 0, z); bool side = f == 90 || f == 270;
            Rug(Off(0, 1.05f), side ? V(2.4f, 0.01f, 2.9f) : V(2.9f, 0.01f, 2.0f), rug); Put(new[] { seed % 2 == 0 ? "loungeSofa" : "loungeDesignSofa" }, at, f, V(1.95f, 0.84f, 0.88f)); Put(new[] { seed % 3 == 0 ? "tableCoffeeGlass" : "tableCoffee" }, Off(0, 0.98f), f, V(1.0f, 0.4f, 0.5f)); Put(new[] { seed % 2 == 0 ? "candles" : "mug" }, Off(0.2f, 0.98f) + V(0, 0.4f, 0), f, seed % 2 == 0 ? V(0.3f, 0.14f, 0.2f) : V(0.1f, 0.12f, 0.1f), false);
            Put(new[] { "lampRoundFloor" }, Off(s == 1 ? 1.25f : -1.25f, -0.15f), f, V(0.38f, 1.6f, 0.38f), false);
            if (s != 1 && tv) { var t = s == 0 ? V(4.32f, 0, 16.2f) : s == 2 ? V(5.32f, 0, 3.3f) : V(22.68f, 0, 3.3f); int tf = (f + 180) % 360; Put(new[] { "cabinetTelevision" }, t, tf, V(1.7f, 0.48f, 0.42f)); Put(new[] { "televisionModern" }, t + V(0, 0.48f, 0), tf, V(1.3f, 0.78f, 0.14f), false); }
            // A table for two or three by the kitchen.
            var d = s == 0 ? V(9.4f, 0, 16.6f) : s == 1 ? V(22.6f, 0, 14.6f) : s == 2 ? V(12.1f, 0, 3.4f) : V(17.0f, 0, 3.4f); Put(new[] { "tableRound" }, d, 0, V(0.9f, 0.75f, 0.9f)); for (int i = 0; i < 2; i++) { var o = V(0, 0, i == 0 ? -0.68f : 0.68f); Put(new[] { seed % 2 == 0 ? "chairCushion" : "chair" }, d + o, i == 0 ? 0 : 180, V(0.46f, 0.88f, 0.48f), false); } Put(new[] { seed % 3 == 1 ? "bouquet" : "plateStack" }, d + V(0, 0.75f, 0), 0, seed % 3 == 1 ? V(0.26f, 0.32f, 0.26f) : V(0.24f, 0.12f, 0.24f), false);
        }

        /// The hooks and the shoe bench by the front door, and something that shows what they're into.
        void Belongings(int s, int seed)
        {
            var hooks = s == 0 ? (V(7.35f, 0, 11.58f), 0) : s == 1 ? (V(23.55f, 0, 11.58f), 0) : s == 2 ? (V(8.7f, 0, 7.42f), 180) : (V(20.0f, 0, 7.42f), 180); Skin.Tall.Add(Put(new[] { "entryBench" }, hooks.Item1, hooks.Item2, V(0.95f, 1.85f, 0.36f), false));
            var c = s == 0 ? V(4.42f, 0, 14.0f) : s == 1 ? V(24.65f, 0, 15.9f) : s == 2 ? V(5.45f, 0, 7.0f) : V(22.55f, 0, 7.0f); int cf = s == 0 || s == 2 ? 90 : 270;
            switch (seed % 6)
            {
                case 0: Put(new[] { "guitar" }, c, cf, V(0.38f, 1.05f, 0.3f), false); break;
                case 1: Put(new[] { "easel" }, c, cf, V(0.7f, 1.6f, 0.6f), false); break;
                case 2: Put(new[] { "pottedPlant" }, c, cf, V(0.6f, 1.6f, 0.6f), false); break;
                case 3: Put(new[] { "petBed" }, c, cf, V(0.62f, 0.2f, 0.5f), false); break;
                case 4: Put(new[] { "golfBag" }, c, cf, V(0.36f, 1.15f, 0.36f), false); break;
                default: Put(new[] { "speaker" }, c, cf, V(0.34f, 0.95f, 0.34f), false); break;
            }
            // Under the window: books, records, a desk or plants.
            if (s >= 2) { float x = s == 2 ? 6.4f : 21.4f; Put(new[] { seed % 2 == 0 ? "bookcaseOpenLow" : "planterBox" }, V(x, 0, 0.42f), 0, V(1.3f, 0.86f, 0.36f)); float n = s == 2 ? 11.0f : 18.0f; Put(new[] { "bookcaseOpenLow" }, V(n, 0, 0.42f), 0, V(1.2f, 0.86f, 0.36f)); }
            else if (s == 0) { Put(new[] { "desk" }, V(1.0f, 0, 17.3f), 180, V(1.2f, 0.75f, 0.55f), false); Put(new[] { "laptop" }, V(1.0f, 0.75f, 17.3f), 0, V(0.34f, 0.24f, 0.26f), false); }
            foreach (var (at, f) in s == 0 ? new[] { (V(4.08f, 1.75f, 14.2f), 270), (V(9.6f, 1.85f, 14.58f), 180) } : s == 1 ? new[] { (V(24.92f, 1.75f, 13.4f), 90) } : s == 2 ? new[] { (V(5.08f, 1.75f, 6.7f), 270), (V(11.6f, 1.8f, 4.92f), 0) } : new[] { (V(22.92f, 1.75f, 6.7f), 90), (V(17.4f, 1.8f, 4.92f), 0) }) Skin.Tall.Add(Town.Fit.Picture(root, O + at, f, 0.62f, 0.5f, seed++, "#3A3530"));
        }

        void LivedIn(int f, int s, int seed, AptUnit u, string rug)
        {
            Bedroom(s, seed, true); LivingRoom(s, seed, rug); Belongings(s, seed);
            var (at, face) = SofaAt(s); Sitter("tenant" + s, Bodies[(seed * 3 + 2) % Bodies.Length], seed, at + Quaternion.Euler(0, face, 0) * V(0.45f, 0, 0.08f), face, seed % 3 == 0 ? Gesture.Kind.Text : seed % 3 == 1 ? Gesture.Kind.Sip : Gesture.Kind.None);
            // Something's broken: water on the kitchen floor under the sink, and a bucket.
            if (u != null && u.fix >= 0) { var k = s == 0 ? V(10.4f, 0, 16.6f) : s == 1 ? V(21.1f, 0, 14.6f) : s == 2 ? V(13.4f, 0, 2.9f) : V(15.6f, 0, 2.9f); var pk = new Kit(); pk.Disc(ClearWater(), P(k.x, 0.022f, k.z), 0.55f, 22); pk.Disc(ClearWater(), P(k.x + 0.35f, 0.021f, k.z + 0.4f), 0.32f, 18); pk.Build(root, "Leak puddle", false, true); Put(new[] { "trashcan" }, k + V(0, 0, 0.1f), 0, V(0.28f, 0.3f, 0.28f), false); }
        }

        /// Nobody lives here yet. Some are dressed to show, others are still being painted.
        void VacantHome(int s, int seed)
        {
            var c = Plans[s].Living.center; var sign = s == 0 ? V(5.0f, 0, 13.6f) : s == 1 ? V(24.3f, 0, 13.6f) : s == 2 ? V(8.8f, 0, 6.3f) : V(19.7f, 0, 5.9f); int face = s < 2 ? 180 : 0;
            Put(new[] { "easel" }, sign, face + 180, V(0.6f, 1.5f, 0.5f), false); Label(sign + V(0, 1.12f, (s < 2 ? -1 : 1) * 0.16f), face, "FOR LEASE", "#8A5A2E", 0.62f, 0.24f);
            if (seed % 3 != 0) { Bedroom(s, seed, true); LivingRoom(s, seed, "#CFC6B4", false); return; }
            // Paint day: a dust sheet, tins, a ladder's worth of boxes and a workbench.
            Rug(V(c.x, 0.016f, c.y), V(2.6f, 0.01f, 2.6f), "#E4DFD3"); Put(new[] { "workbench" }, V(c.x + 0.6f, 0, c.y + (s < 2 ? 1.6f : -1.0f)), 180, V(1.4f, 0.88f, 0.6f)); string[] tin = { "#D9DDDC", "#8FB3AC", "#C98F78", "#EFE6D8" };
            var k = new Kit(); for (int i = 0; i < 6; i++) { var at = P(c.x - 0.8f + i % 3 * 0.27f, i / 3 * 0.2f, c.y - 0.4f); k.Cyl(Shapes.Mat(Shapes.Hex("#B9BEC3"), 0.7f), at, 0.1f, 0.19f, 18); k.Cyl(Shapes.Mat(Shapes.Hex(tin[i % 4]), 0.5f), at + V(0, 0.19f, 0), 0.085f, 0.004f, 18); } k.Build(root, "Paint tins", true, true);
            for (int i = 0; i < 3; i++) Put(new[] { "cardboardBoxClosed" }, V(Plans[s].Bed.center.x + (i - 1) * 0.65f, 0, Plans[s].Bed.center.y + i % 2 * 0.3f), i * 20, V(0.55f, 0.45f, 0.5f), false);
        }

        /// A short-stay rental: neat as a hotel, with somebody's suitcase.
        void GuestHome(int s, int seed)
        {
            Bedroom(s, seed, true); LivingRoom(s, seed, "#C9A66B"); var (at, f) = BedAt(s); var o = at + Quaternion.Euler(0, f, 0) * V(s == 1 ? -1.1f : -1.25f, 0, 0.7f); Model(new[] { "bag" }, o, 30, V(0.5f, 0.6f, 0.3f), false);
            var hooks = s == 0 ? (V(7.35f, 0, 11.58f), 0) : s == 1 ? (V(23.55f, 0, 11.58f), 0) : s == 2 ? (V(8.7f, 0, 7.42f), 180) : (V(20.0f, 0, 7.42f), 180); Skin.Tall.Add(Put(new[] { "robeHooks" }, hooks.Item1 + V(0, 0.5f, 0), hooks.Item2, V(0.8f, 1.35f, 0.12f), false));
        }

        /// Raised beds under purple light, foil on the walls, a fan and feed tanks.
        void GrowHome(HomePlan p)
        {
            var wood = Surf.Get("timber", "#5A4331"); var soil = Surf.Get("dirt", "#3A2A1E"); var foil = Shapes.Mat(Shapes.Hex("#C9CED6"), 0.9f); var lamp = Shapes.Glow(Shapes.Hex("#C77DFF")); var hood = Shapes.Mat(Shapes.Hex("#E9ECEE"), 0.7f); var cord = Shapes.Mat(Shapes.Hex("#1E2024"), 0.3f); var k = new Kit { Chart = true }; var up = new Kit { Chart = true };
            void Row(float x, float z0, float z1)
            {
                float mid = (z0 + z1) / 2, len = z1 - z0; foreach (int e in new[] { -1, 1 }) { k.Box(wood, P(x + e * 0.4f, 0.2f, mid), V(0.05f, 0.4f, len)); k.Box(wood, P(x, 0.2f, mid + e * (len / 2 - 0.025f)), V(0.8f, 0.4f, 0.05f)); } k.Box(soil, P(x, 0.33f, mid), V(0.76f, 0.02f, len - 0.08f)); k.Tube(cord, P(x + 0.12f, 0.36f, z0 + 0.1f), P(x + 0.12f, 0.36f, z1 - 0.1f), 0.012f, 7);
                int n = Mathf.Max(2, Mathf.RoundToInt(len / 0.62f)); for (int i = 0; i < n; i++) Put(new[] { "pottedPlant" }, V(x, 0.2f, z0 + len * (i + 0.5f) / n), i * 70, V(0.62f, 1.05f, 0.62f), false);
                up.Box(hood, P(x, 2.16f, mid), V(0.62f, 0.06f, len - 0.2f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { up.Tube(lamp, P(x + e * 0.16f, 2.1f, z0 + 0.15f), P(x + e * 0.16f, 2.1f, z1 - 0.15f), 0.022f, 9); up.Tube(cord, P(x, 2.19f, mid + e * len * 0.35f), P(x, Skin.H, mid + e * len * 0.35f), 0.004f, 4); }
                BlockRect(x - 0.4f, z0, x + 0.4f, z1);
            }
            bool north = p.All.yMin > 9; float a = north ? 14.1f : 2.1f, b = north ? 17.4f : 4.9f; Row(p.Bed.xMin + (p.Bed.xMin > 24 ? 1.5f : 2.5f), north && p.Bed.xMin > 24 ? 15.05f : a, b); Row(p.Living.center.x + (p.All.xMin == 20 ? 1.0f : 0.5f), a, b); if (p.Bed.width > 4.5f) Row(p.Bed.xMin + (p.Bed.xMin > 20 ? 0.5f : 4.5f), a, b - 0.1f);
            foreach (var r in new[] { p.Bed, p.Living }) up.Box(foil, P(north ? r.center.x : r.center.x, 1.7f, north ? 17.9f : 7.42f), V(r.width - (north ? 0.3f : 2.6f), 2.4f, 0.01f));
            // The air duct along the ceiling, and the feed.
            float dz = north ? 13.2f : 6.3f; up.Tube(foil, P(p.All.xMin + 0.2f, Skin.H - 0.35f, dz), P(p.All.xMax - 0.2f, Skin.H - 0.35f, dz), 0.16f, 16); k.Build(root, "Grow beds", true, true); Skin.Tall.Add(up.Build(root, "Grow lights", false, true)); var o = north ? V(p.Living.xMin + 0.45f, 0, 13.7f) : V(p.Living.xMin + 0.45f, 0, 6.9f); Put(new[] { "oilDrum" }, o, 0, V(0.5f, 0.8f, 0.5f), false);
            foreach (var r in new[] { p.Bed, p.Living }) { var gl = new GameObject("Grow glow").AddComponent<Light>(); gl.transform.SetParent(root, false); gl.transform.position = P(r.center.x, 2.0f, r.center.y); gl.type = LightType.Point; gl.range = 5.5f; gl.intensity = 1.3f; gl.color = Shapes.Hex("#C77DFF"); gl.shadows = LightShadows.None; }
        }

        /// Steel shelves of boxes and drums, a sorting table, scales and a safe.
        void StashHome(int s, int seed)
        {
            var b = Plans[s].Bed; var l = Plans[s].Living; float zb = s < 2 ? 17.5f : 0.5f; int f = s < 2 ? 180 : 0;
            Put(new[] { "ammoShelf" }, V(b.center.x - (s == 1 ? 0.6f : 0.9f), 0, zb), f, V(1.3f, 1.9f, 0.45f), s >= 2 ? false : true); if (s != 1) Put(new[] { "gondola" }, s == 0 ? V(1.6f, 0, 12.0f) : V(b.center.x, 0, 7.05f), s == 0 ? 0 : 180, V(2.2f, 1.7f, 0.5f));
            for (int i = 0; i < 7; i++) Put(new[] { "cardboardBoxClosed" }, V(b.center.x - 0.7f + i % 3 * 0.62f, i / 3 * 0.46f, b.center.y + (s == 1 ? -0.6f : 0.2f)), i * 11 - 20, V(0.56f, 0.46f, 0.5f), i < 3); var t = V(l.center.x + 0.4f, 0, s < 2 ? 15.6f : 3.4f); Put(new[] { "workbench" }, t, 180, V(1.7f, 0.88f, 0.75f)); Put(new[] { "pillTray" }, t + V(0.3f, 0.88f, 0), 180, V(0.4f, 0.1f, 0.3f), false); Put(new[] { "paperBags" }, t + V(-0.45f, 0.88f, 0), 180, V(0.4f, 0.32f, 0.25f), false); Put(new[] { "stoolBar" }, t + V(0, 0, -0.75f), 0, V(0.42f, 0.7f, 0.42f), false);
            // The safe: a steel door with a wheel and a keypad.
            var g = s == 0 ? V(4.45f, 0, 17.4f) : s == 1 ? V(24.5f, 0, 17.4f) : s == 2 ? V(5.5f, 0, 0.55f) : V(22.5f, 0, 0.55f); SafeBox(g, f); Put(new[] { "oilDrum" }, g + V(s == 0 || s == 2 ? 0.9f : -0.9f, 0, 0), 0, V(0.5f, 0.8f, 0.5f), false);
        }

        /// A floor safe: thick door, hinges, a wheel, a keypad. facing is the way the door looks.
        void SafeBox(Vector3 at, float facing, float w = 0.75f, float h = 1.05f)
        {
            var k = new Kit { Chart = true }; var body = Shapes.Mat(Shapes.Hex("#2B3038"), 0.6f); var door = Shapes.Mat(Shapes.Hex("#3D444E"), 0.75f); var brass = Shapes.Mat(Shapes.Hex("#B8924A"), 0.85f); var g = Group("Safe", at); float d = 0.62f;
            k.Box(body, V(0, h / 2, 0), V(w, h, d)); k.Box(door, V(0, h / 2, -d / 2 - 0.02f), V(w - 0.1f, h - 0.1f, 0.04f), 0, 0.5f, true, true); foreach (var y in new[] { 0.25f, 0.75f }) k.Tube(brass, V(w / 2 - 0.04f, h * y - 0.07f, -d / 2 - 0.03f), V(w / 2 - 0.04f, h * y + 0.07f, -d / 2 - 0.03f), 0.018f, 10);
            for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 0.4f; k.Tube(brass, V(0, h * 0.5f, -d / 2 - 0.08f), V(Mathf.Cos(a) * 0.11f, h * 0.5f + Mathf.Sin(a) * 0.11f, -d / 2 - 0.08f), 0.01f, 7); } k.Tube(brass, V(0, h * 0.5f, -d / 2 - 0.04f), V(0, h * 0.5f, -d / 2 - 0.095f), 0.028f, 14);
            k.Box(Shapes.Mat(Shapes.Hex("#14171B"), 0.5f), V(-w * 0.27f, h * 0.68f, -d / 2 - 0.044f), V(0.12f, 0.16f, 0.012f), 0, 0.5f, true, true); for (int i = 0; i < 9; i++) k.Box(Shapes.Glow(Shapes.Hex(i == 8 ? "#3DDC97" : "#BFD3DA")), V(-w * 0.27f - 0.034f + i % 3 * 0.034f, h * 0.68f + 0.045f - i / 3 * 0.04f, -d / 2 - 0.051f), V(0.02f, 0.02f, 0.003f), 0, 0.5f, true, true);
            k.Build(g.transform, "Safe", true, true); g.transform.localRotation = Quaternion.Euler(0, facing + 180, 0); Grid.Block(HouseGrid.ToCell(O + at));
        }

        /// A card room: a felt table under a low lamp, players, a bar along the window and a sofa in the back.
        void CardHome(int s, int seed)
        {
            var c = s == 0 ? V(6.0f, 0, 15.9f) : s == 1 ? V(23.5f, 0, 15.5f) : s == 2 ? V(7.5f, 0, 3.5f) : V(21.0f, 0, 3.5f); var k = new Kit { Chart = true }; var rail = Surf.Get("leather", "#4A2A1E"); var felt = Surf.Get("weave", "#1F6B45"); var wood = Surf.Get("timber", "#4A2E1E");
            k.Cyl(wood, O + c, 0.36f, 0.06f, 24, true, 0.5f, 0.2f); k.Cyl(wood, O + c + V(0, 0.06f, 0), 0.1f, 0.62f, 18); k.Cyl(rail, O + c + V(0, 0.68f, 0), 0.82f, 0.08f, 40); k.Cyl(felt, O + c + V(0, 0.76f, 0), 0.7f, 0.006f, 40); string[] chip = { "#C23A34", "#F1EFE8", "#2B4F8C", "#22262B" };
            for (int i = 0; i < 9; i++) for (int j = 0; j < 3 + (i * 5) % 5; j++) k.Cyl(Shapes.Mat(Shapes.Hex(chip[(i + j / 3) % 4]), 0.4f), O + c + V(Mathf.Cos(i * 0.7f) * (i % 2 == 0 ? 0.5f : 0.22f), 0.766f + j * 0.008f, Mathf.Sin(i * 0.7f) * (i % 2 == 0 ? 0.5f : 0.22f)), 0.02f, 0.007f, 12);
            for (int i = 0; i < 5; i++) k.Box(Shapes.Mat(Shapes.Hex("#F6F4EC"), 0.3f), O + c + V(-0.16f + i * 0.075f, 0.768f, 0.02f), V(0.063f, 0.002f, 0.09f)); k.Build(root, "Card table", true, true); Grid.Block(HouseGrid.ToCell(O + c)); Rug(c + V(0, 0.016f, 0), V(3.0f, 0.01f, 3.0f), "#6B2B2B");
            for (int i = 0; i < 4; i++) { float ang = i * 90 + 45; var off = Quaternion.Euler(0, ang, 0) * V(0, 0, 1.12f); Put(new[] { "chairCushion" }, c + off, ang + 180, V(0.5f, 0.92f, 0.5f), false); if (i != 3) Sitter("player" + s + i, Bodies[(seed + i * 3) % Bodies.Length], seed + i, c + off, ang + 180, i == 0 ? Gesture.Kind.Count : Gesture.Kind.Arms); }
            var up = new Kit { Chart = true }; up.Tube(Shapes.Mat(Shapes.Hex("#1E2024"), 0.3f), O + c + V(0, 2.2f, 0), O + c + V(0, Skin.H, 0), 0.007f, 5); up.Cyl(Shapes.Mat(Shapes.Hex("#2F4A3A"), 0.6f), O + c + V(0, 1.98f, 0), 0.4f, 0.22f, 28, false, 0.5f, 0.08f); up.Tube(Shapes.Glow(Shapes.Hex("#FFD27A")), O + c + V(0, 2.0f, 0), O + c + V(0, 1.99f, 0), 0.36f, 24); Skin.Tall.Add(up.Build(root, "Card lamp", false, true));
            var b = Plans[s].Bed; var so = s == 1 ? V(26.6f, 0, 14.55f) : V(b.center.x, 0, s == 0 ? 17.2f : 6.95f); Put(new[] { "loungeSofa" }, so, s == 1 ? 0 : 180, V(1.9f, 0.84f, 0.88f)); var bar = s == 0 ? V(1.7f, 0, 12.0f) : s == 1 ? V(26.4f, 0, 17.4f) : V(b.center.x + (s == 2 ? 1.2f : -1.2f), 0, 0.5f); Put(new[] { "highTable" }, bar + V(0, 0, s == 0 ? 0.1f : 0), 0, V(0.7f, 1.05f, 0.7f), false); Put(new[] { "bottleService" }, bar + V(0, 1.05f, s == 0 ? 0.1f : 0), 0, V(0.36f, 0.4f, 0.36f), false); Belongings(s, seed);
        }

        /// A place to lie low: a cot, a wall of camera screens over a desk, a go bag, water and tins.
        void SafeHome(int s, int seed)
        {
            var (at, f) = BedAt(s); Put(new[] { "armyBunk" }, at, f, V(0.95f, 1.75f, 2.0f)); var (sat, sf) = SofaAt(s); Put(new[] { "loungeSofa" }, sat, sf, V(1.95f, 0.84f, 0.88f));
            var d = s == 0 ? V(4.5f, 0, 16.0f) : s == 1 ? V(23.2f, 0, 14.6f) : s == 2 ? V(5.5f, 0, 3.0f) : V(22.5f, 0, 3.0f); int df = s == 0 || s == 2 ? 90 : s == 1 ? 180 : 270; Put(new[] { "desk" }, d, df + 180, V(1.5f, 0.76f, 0.7f)); if (s != 1) Skin.Tall.Add(Put(new[] { "cctvWall" }, V(s == 0 ? 4.08f : s == 2 ? 5.08f : 22.92f, 1.0f, d.z), df, V(1.7f, 0.95f, 0.05f), false)); else Put(new[] { "computerScreen" }, d + V(0, 0.76f, 0.15f), 180, V(0.6f, 0.4f, 0.16f), false);
            var inward = Quaternion.Euler(0, df, 0) * V(0, 0, 0.75f); Put(new[] { "chairDesk" }, d + inward, df + 180, V(0.58f, 1.0f, 0.58f), false); Put(new[] { "radio" }, d + V(0, 0.76f, 0.5f), df, V(0.3f, 0.2f, 0.15f), false); Model(new[] { "bag" }, at + Quaternion.Euler(0, f, 0) * V(-0.85f, 0, 0.6f), 20, V(0.55f, 0.42f, 0.32f), false); var w = Plans[s].Bed; if (s != 1) Put(new[] { "ammoShelf" }, s == 0 ? V(1.6f, 0, 12.0f) : V(w.center.x + 0.4f, 0, 7.1f), s == 0 ? 0 : 180, V(1.4f, 1.9f, 0.45f)); Put(new[] { "footlocker" }, at + Quaternion.Euler(0, f, 0) * V(0, 0, 1.35f), f, V(0.85f, 0.4f, 0.42f), false);
        }
    }
}
