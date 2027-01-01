using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Cliffside, rebuilt as the coast from Malibu to Pacific Palisades: beach houses shoulder to
    /// shoulder over the sand, homes on top of the sandstone bluffs across the road, a street of
    /// Palisades homes behind them, and Cliffside Manor on its own point. The houses are modeled in
    /// Blender (Tools/blender/malibu); here they get their lots, colors, doors and walls.
    public partial class Town
    {
        const float BeachX0 = -455, BeachPitch = 19.5f, BeachFront = -652, BluffTop = 10.5f, BluffFront = -586;

        /// One home: which model, mirrored or not, and a new color for its main surfaces.
        struct HomeLot
        {
            public string Model; public bool Flip; public string[] Paint;
            public HomeLot(string model, bool flip = false, params string[] paint) { Model = model; Flip = flip; Paint = paint; }
        }

        // West to east. Empty lots are the public paths down to the sand.
        static readonly HomeLot[] BeachLots =
        {
            new HomeLot("pacific"), new HomeLot("bluff"), new HomeLot("cottage", true), new HomeLot("seaglass"), new HomeLot(null),
            new HomeLot("barn", true), new HomeLot("sunset"), new HomeLot("mid"), new HomeLot("overlook"), new HomeLot(null),
            new HomeLot("cottage", false, "Siding#A9CBD1", "Siding#E9D9A8", "WoodV#E0704F", "WoodV#2F6E78"), new HomeLot("casa"),
            new HomeLot("barn", false, "SidingV#2E3134", "SidingV#EDEAE2"),
        };

        // Three streets of ten: on the bluff, facing Sunset, and facing Palm Avenue.
        static readonly HomeLot[][] HillLots =
        {
            new[]
            {
                new HomeLot("pacific"), new HomeLot("seaglass", true), new HomeLot("casa"), new HomeLot("barn", true), new HomeLot("sunset"),
                new HomeLot("overlook", true), new HomeLot("mid"), new HomeLot("bluff", true), new HomeLot("pacific", false, "Stucco#EDE4D3", "Stucco#D8CDB9"), new HomeLot("seaglass", true, "Stucco#F7F6F2", "Stucco#E6D8C4"),
            },
            new[]
            {
                new HomeLot("casa", true), new HomeLot("cottage"), new HomeLot("mid", true), new HomeLot("pacific"), new HomeLot("bluff", false, "Shingle#8E8F8A", "Shingle#A08C70"),
                new HomeLot("sunset", true), new HomeLot("casa", false, "Stucco#F7EFDF", "Stucco#E9C9A4"), new HomeLot("cottage", true, "Siding#A9CBD1", "Siding#F1EDE2"), new HomeLot("barn"), new HomeLot("pacific", true),
            },
            new[]
            {
                new HomeLot("mid", false, "Stucco#EFE6D2", "Stucco#C9D3C4"), new HomeLot("bluff", true), new HomeLot("casa"), new HomeLot("seaglass"), new HomeLot("cottage", true, "Siding#A9CBD1", "Siding#8FA98F"),
                new HomeLot("overlook"), new HomeLot("barn", true, "SidingV#2E3134", "SidingV#EDEAE2"), new HomeLot("casa", true, "Stucco#F7EFDF", "Stucco#F2E2D2"), new HomeLot("sunset"), new HomeLot("bluff", false, "Shingle#8E8F8A", "Shingle#6F7F86"),
            },
        };

        static readonly Dictionary<string, (float half, float top)> HouseSize = new Dictionary<string, (float, float)>
        {
            { "bluff", (8.2f, 12.6f) }, { "seaglass", (8.6f, 11.8f) }, { "sunset", (8.8f, 10.5f) }, { "overlook", (8.7f, 14.4f) }, { "casa", (9.4f, 12.2f) },
            { "barn", (8.2f, 11.8f) }, { "mid", (8.7f, 8.8f) }, { "cottage", (7.4f, 11f) }, { "pacific", (9.3f, 10.4f) },
        };

        /// How far behind its street face a beach house's deck ends, and where along it the stairs to the sand are.
        static readonly Dictionary<string, (float deck, float stairs)> BeachDeck = new Dictionary<string, (float, float)>
        {
            { "bluff", (21.5f, 4.5f) }, { "seaglass", (22, 6.75f) }, { "sunset", (22, -7) }, { "overlook", (20, 0) }, { "casa", (22, 0) },
            { "barn", (22, 6.5f) }, { "mid", (20.5f, -7.5f) }, { "cottage", (19.5f, 0) }, { "pacific", (22.5f, 7.75f) },
        };

        readonly Dictionary<int, CityBlock> coastChunks = new Dictionary<int, CityBlock>();
        CityBlock CoastChunk(Vector3 at)
        {
            int key = Mathf.FloorToInt((at.x + 490) / 60) * 10 + (at.z > SunsetZ ? 1 : 0);
            if (coastChunks.TryGetValue(key, out var b)) return b;
            var near = new GameObject("Cliffside " + key); near.transform.SetParent(root, false);
            var far = new GameObject("Cliffside far " + key); far.transform.SetParent(root, false);
            b = new CityBlock { Near = near, Far = far, Center = V(-490 + (key / 10 + 0.5f) * 60, 0, at.z > SunsetZ ? -505 : -625) };
            CityBlocks.Add(b);
            return coastChunks[key] = b;
        }

        /// A model from the Malibu pack, dressed. Null (with a log line) if it isn't in the build.
        static GameObject Malibu(string name, Transform parent, Vector3 at, float yaw, bool flip = false, Dictionary<string, string> recolor = null)
        {
            var prefab = Resources.Load<GameObject>("Packs/Malibu/" + name);
            if (prefab == null) { Debug.LogError("[PocketPet] Missing model Malibu/" + name); return null; }
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.position = at; holder.rotation = Quaternion.Euler(0, yaw, 0);
            if (flip) holder.localScale = new Vector3(-1, 1, 1);
            Instantiate(prefab, holder, false);
            HouseMat.Dress(holder.gameObject, recolor);
            // The garage doors are parts of their own; shut, the wall's shadow is theirs too.
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("Garage")) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return holder.gameObject;
        }

        static Transform Deep(Transform t, string name)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == name) return c;
            return null;
        }

        void CoastHouse(HomeLot lot, string kind, Vector3 at, float yaw, bool walled)
        {
            var chunk = CoastChunk(at);
            Dictionary<string, string> paint = null;
            if (lot.Paint != null && lot.Paint.Length > 0)
            {
                paint = new Dictionary<string, string>();
                for (int i = 0; i + 1 < lot.Paint.Length; i += 2) paint[lot.Paint[i]] = lot.Paint[i + 1];
            }
            var h = Malibu(lot.Model + "-" + kind, chunk.Near.transform, at, yaw, lot.Flip, paint);
            if (h == null) return;
            var shell = Deep(h.transform, "Far");
            if (shell != null) shell.SetParent(chunk.Far.transform, true);
            if (!walled) return;
            var (half, top) = HouseSize[lot.Model];
            // The house runs from its street face back 25 m to the end of the deck.
            float z0 = yaw < 90 ? at.z - 25.5f : at.z - 0.2f, z1 = yaw < 90 ? at.z + 0.2f : at.z + 25.5f;
            Solid(Rect.MinMaxRect(at.x - half, z0, at.x + half, z1), at.y + top, Shapes.Hex("#EFE9DD"));
            if (kind == "beach") Slats(chunk.Near.transform, at, half, BeachDeck[lot.Model].deck);
        }

        /// Between the pilings under a beach house: the breakaway boards the real ones have, so you see why you can't walk in under it.
        void Slats(Transform to, Vector3 at, float half, float To)
        {
            var wood = Surf.Get("timber", "#8A7157"); var k = new Kit { Chart = true };
            const float From = 6.9f, Floor = 2.22f;      // behind the garage, to the edge of the deck; the main floor is 2.3 m up
            foreach (int s in new[] { -1, 1 })
            {
                float x = at.x + s * (half - 0.32f);
                for (float y = 0.12f; y < Floor; y += 0.24f) k.Box(wood, V(x, at.y + y, at.z - (From + To) / 2), V(0.05f, 0.16f, To - From), 0, 0.5f);
                for (float z = From + 0.1f; z < To; z += 2.2f) k.Box(wood, V(x - s * 0.06f, at.y + Floor / 2, at.z - z), V(0.09f, Floor, 0.09f), 0, 0.5f);
            }
            k.Build(to, "Under the house", false, true);
        }

        /// The same boards along the garden side of a house on a hill lot, between the posts that carry its deck.
        void BackSlats(Transform to, Vector3 at, float half, float deck)
        {
            var wood = Surf.Get("timber", "#8A7157"); var k = new Kit { Chart = true }; const float Floor = 2.22f; float z = at.z - deck + 0.3f, w = half * 2 - 0.5f;
            for (float y = 0.12f; y < Floor; y += 0.24f) k.Box(wood, V(at.x, at.y + y, z), V(w, 0.16f, 0.05f), 0, 0.5f);
            for (float x = -w / 2; x <= w / 2 + 0.01f; x += w / 7) k.Box(wood, V(at.x + x, at.y + Floor / 2, z + 0.06f), V(0.09f, Floor, 0.09f), 0, 0.5f);
            k.Build(to, "Under the house", false, true);
        }

        /// A low dry-stone wall that follows the ground.
        void StoneWall(Transform to, string name, params Vector2[] line)
        {
            var stone = Surf.Get("ashlar", "#B7A98F"); var cap = Surf.Get("concrete", "#CFC6B2"); var k = new Kit { Chart = true };
            for (int i = 0; i + 1 < line.Length; i++)
            {
                Vector2 a = line[i], b = line[i + 1]; float len = (b - a).magnitude; int n = Mathf.Max(1, Mathf.CeilToInt(len / 1.5f)); float yaw = Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg;
                for (int j = 0; j < n; j++)
                {
                    var p = Vector2.Lerp(a, b, (j + 0.5f) / n); float y = Mathf.Max(0, RoughGround(p.x, p.y));
                    k.Box(stone, V(p.x, y + 0.4f, p.y), V(0.5f, 1.1f, len / n + 0.04f), yaw, 0.5f); k.Box(cap, V(p.x, y + 0.99f, p.y), V(0.64f, 0.1f, len / n + 0.06f), yaw, 0.5f);
                }
            }
            k.Build(to, name, true, true);
        }

        void MalibuCoast()
        {
            // ---- the beach row ----
            for (int i = 0; i < BeachLots.Length; i++)
            {
                float x = BeachX0 + i * BeachPitch;
                if (BeachLots[i].Model == null) { BeachAccess(x); continue; }
                CoastHouse(BeachLots[i], "beach", V(x, 0, BeachFront), 0, true);
            }
            Look.Ground(root, Rect.MinMaxRect(PalmWest + 24, BeachFront - 0.6f, -197, ShoreZ - 4.5f - Sidewalk), 0.012f, HouseMat.Ground("Paver#D8D2C6", 2.4f), "Beach road apron");
            Malibu("headland", root, V(-479, 0, -674), 0);
            Solids.Add(Rect.MinMaxRect(PalmWest - 1, SandEdge, -471, -649));

            // ---- the bluff and the homes on it ----
            for (int i = 0; i < 6; i++) Malibu("bluff" + i, root, V(-280, 0, -590), 0);
            Solids.Add(Rect.MinMaxRect(-454, -629, -106, -549));
            Map.Add((Rect.MinMaxRect(-454, -629, -106, -613), Shapes.Hex("#C2A67C"), 2));
            for (int i = 0; i < 10; i++)
            {
                float x = -454 + 34.8f * (i + 0.5f);
                CoastHouse(HillLots[0][i], "hill", V(x, BluffTop, BluffFront), 0, false);
                Map.Add((new Rect(x - 9, BluffFront - 25, 18, 25), Shapes.Hex("#EFE9DD"), 3));
                Tree(x + 17.4f, -594 - i % 3 * 4, BluffTop, i, false);
                Tree(x + (i % 2 == 0 ? -7 : 7), -568 + i % 2 * 5, 6.2f - i % 2 * 2.6f, i + 3, false);
            }

            // ---- the two inland streets, back to back ----
            for (int i = 0; i < 10; i++)
            {
                float x = -454 + 34.8f * (i + 0.5f);
                CoastHouse(HillLots[1][i], "hill", V(x + 2, 0, -532.4f), 180, true);
                CoastHouse(HillLots[2][i], "hill", V(x - 2, 0, -477.6f), 0, true);
                Tree(x + 17.2f, -529, 0, i, true); Tree(x + 15.4f, -505, 0, i + 1, true); Tree(x + 17.6f, -481, 0, i + 2, true);
                for (int side = 0; side < 2; side++) Drive(x + (side == 0 ? 2 : -2), side == 0 ? -533 : -477, side == 0 ? -535.4f : -474.6f);
            }
            ManorPoint();
        }

        void Drive(float x, float z0, float z1) =>
            Look.Ground(root, Rect.MinMaxRect(x - 6.5f, Mathf.Min(z0, z1), x + 6.5f, Mathf.Max(z0, z1)), 0.035f, HouseMat.Ground("Paver#DDD6C9", 2.4f), "Driveway");

        void Tree(float x, float z, float y, int k, bool solid)
        {
            var g = Malibu("palm" + k % 3, CoastChunk(V(x, 0, z)).Near.transform, V(x, y - 0.1f, z), k * 77 % 360);
            if (g != null && solid) Solids.Add(new Rect(x - 0.3f, z - 0.3f, 0.6f, 0.6f));
        }

        /// A public path between the houses: planks over the sand, a post fence and the blue sign.
        void BeachAccess(float x)
        {
            var wood = HouseMat.For("Wood#A8906F");
            for (int i = 0; i < 24; i++) Shapes.Box(root, V(x + (i % 3 - 1) * 0.04f, 0.05f, -649.4f - i * 1.02f), V(2.2f, 0.06f, 0.92f), wood, "Beach path plank");
            foreach (float s in new[] { -1.5f, 1.5f })
                for (int i = 0; i < 10; i++)
                {
                    Shapes.Box(root, V(x + s, 0.5f, -651 - i * 2.4f), V(0.12f, 1.0f, 0.12f), wood, "Path post");
                    if (i < 9) Seg(root, V(x + s, 0.8f, -651 - i * 2.4f), V(x + s, 0.8f, -653.4f - i * 2.4f), 0.05f, wood, "Path rope");
                }
            Sign(V(x - 2.6f, 2.0f, -649.6f), 0, "BEACH ACCESS", "#1F6FB2", 1.9f, 0.6f);
            Tree(x + 4.6f, -655, 0, (int)-x, true); Tree(x - 5.2f, -663, 0, (int)-x + 1, true);
        }

        // ---------- Cliffside Manor ----------

        Transform manorDoorL, manorDoorR;
        readonly List<Light> manorLights = new List<Light>();

        void ManorPoint()
        {
            var at = Manor.At(0, 0);
            var g = Malibu("manor", root, at, 0);
            if (g == null) return;
            var near = Deep(g.transform, "Near"); var far = Deep(g.transform, "Far"); var rocks = Deep(g.transform, "Rocks");
            manorDoorL = Deep(g.transform, "DoorL"); manorDoorR = Deep(g.transform, "DoorR");
            var nearRoot = new GameObject("Cliffside Manor near"); nearRoot.transform.SetParent(root, false);
            var farRoot = new GameObject("Cliffside Manor far"); farRoot.transform.SetParent(root, false);
            foreach (var t in new[] { near, manorDoorL, manorDoorR }) if (t != null) t.SetParent(nearRoot.transform, true);
            if (far != null) far.SetParent(farRoot.transform, true);
            if (rocks != null) rocks.name = "Manor rock point";
            CityBlocks.Add(new CityBlock { Near = nearRoot, Far = farRoot, Center = Manor.Court });
            // Along the foot of the point on both sides, where the garden bank starts.
            StoneWall(root, "Manor garden wall", new Vector2(-197, -648.2f), new Vector2(-197, -668.5f)); StoneWall(root, "Manor garden wall", new Vector2(-197, -660.6f), new Vector2(-195.4f, -664.4f));
            StoneWall(root, "Manor garden wall", new Vector2(-104, -650), new Vector2(-104, -660.4f));
            // The garage: two cars on show, and a free bay for yours.
            ShowCar(nearRoot.transform, "bl-720s", "#C8102E", 213);
            ShowCar(nearRoot.transform, "bl-phantom", "#1B1D22", 219.5f);
            Sign(V(-150 + 28.2f, 1.1f, -650 - 3.6f), 0, "CLIFFSIDE MANOR", "#2B2D31", 4.3f, 0.74f, nearRoot.transform);
            // Warm light inside after dark.
            foreach (var p in new[] { Manor.At(4, -90, 16.4f), Manor.At(-12, -83, 15.6f), Manor.At(20, -83, 15.6f), Manor.At(4, -74, 15.5f) })
            {
                var l = new GameObject("Manor light").AddComponent<Light>();
                l.transform.SetParent(nearRoot.transform, false); l.transform.position = p;
                l.type = LightType.Point; l.color = new Color(1, 0.82f, 0.6f); l.range = 22; l.intensity = 0; l.enabled = false; l.shadows = LightShadows.None;
                manorLights.Add(l);
            }
            Map.Add((Rect.MinMaxRect(-192, -754, -108, -647), Shapes.Hex("#B7AE7E"), 2));
            Map.Add((Rect.MinMaxRect(-164, -761, -128, -725), Shapes.Hex("#F4F1EA"), 3));
            Pins.Add((new Vector2(-146, -730), Shapes.Hex("#E2B04A"), "Cliffside Manor"));
        }

        void ShowCar(Transform parent, string kit, string paint, float angle)
        {
            var prefab = Catalog.Find(kit);
            if (prefab == null) return;
            float a = angle * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var h = new GameObject("Show car").transform; h.SetParent(parent, false);
            h.position = Manor.Court + dir * 25.6f + Vector3.up * Manor.Top;
            h.rotation = Quaternion.LookRotation(dir);
            var m = Instantiate(prefab, h, false);
            BlenderCar.Dress(m, Shapes.Hex(paint));
            Catalog.Fit(h, m.transform, new Vector3(2.0f, 0, 20f), true);
            Manor.Extra.Add(new Rect(h.position.x - 1.7f, h.position.z - 1.7f, 3.4f, 3.4f));
        }

        float manorDoor;
        /// The doors slide open as you come up to them (once it's yours); lights come on at dusk.
        public void ManorTick(Vector3 you, bool yours, float darkness)
        {
            HouseMat.Night(darkness);
            Manor.DoorsOpen = yours;
            float want = yours && (new Vector2(you.x, you.z) - new Vector2(-146, -729.9f)).magnitude < 5 ? 1 : 0;
            if (!Mathf.Approximately(manorDoor, want))
            {
                manorDoor = Mathf.MoveTowards(manorDoor, want, Time.deltaTime * 2.4f);
                float s = Mathf.SmoothStep(0, 1, manorDoor) * 1.12f;
                if (manorDoorL != null) manorDoorL.localPosition = SlideFrom(manorDoorL, ref doorLHome, s);
                if (manorDoorR != null) manorDoorR.localPosition = SlideFrom(manorDoorR, ref doorRHome, -s);
            }
            bool lit = darkness > 0.25f;
            foreach (var l in manorLights) { if (l.enabled != lit) l.enabled = lit; if (lit) l.intensity = 3.2f * Mathf.InverseLerp(0.25f, 0.7f, darkness); }
        }
        Vector3? doorLHome, doorRHome;
        static Vector3 SlideFrom(Transform t, ref Vector3? home, float dx) { home = home ?? t.localPosition; return home.Value + new Vector3(dx, 0, 0); }
    }
}
