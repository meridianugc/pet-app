using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Sniper nests in every city: Silver Bay, Palm Shores, Pinecrest, the Flats, Santa Monica, Aurelia and Norrhamn.
    /// Each is on an ordinary roof you climb to yourself (ladders, walls, jumps from the next roof); nothing here draws
    /// a ladder. Stand at one and Prone sets you up exactly there. Abroad and on the coast the roofs only exist while
    /// that land (or that piece of the coast) is up, so a nest is placed the first time its roofs are there.
    /// Any other roof you climb works too (Prone, LifeMoves.cs): these are the good ones, marked with a red pennant.
    public partial class Life
    {
        class CityNest
        {
            public string Id, Name, Land;                 // Land: null = home
            public System.Func<string, bool> In;          // the districts it may stand in
            public float Lo = 7, Hi = 45;                 // roof heights it may take
            public Perch P; public Transform Root;
            public float NextTry;
            public bool Checked;                          // the real roof under it was looked at and is there
            public readonly HashSet<Rect> Bad = new HashSet<Rect>();   // roofs that turned out pitched or not where the list said
        }

        readonly List<CityNest> cityNests = new List<CityNest>();

        void SetUpCityNests()
        {
            void N(string id, string name, string land, System.Func<string, bool> inside, float lo = 7, float hi = 45) =>
                cityNests.Add(new CityNest { Id = id, Name = name, Land = land, In = inside, Lo = lo, Hi = hi });
            N("bay_fin", "Silver Bay · Financial District roof", null, d => d == "Silver Bay · Financial District", 10, 60);
            N("bay_old", "Silver Bay · Old Town roof", null, d => d == "Silver Bay · Old Town" || d == "Silver Bay · The Port", 6, 40);
            N("palm_strip", "Palm Shores · The Strip roof", null, d => d == "Palm Shores · The Strip", 6, 50);
            N("palm_surf", "Palm Shores · Surf Town roof", null, d => d == "Palm Shores · Surf Town" || d == "Palm Shores · Sunset Pier" || d == "Palm Shores · The Harbor", 5, 40);
            N("pine_main", "Main Street, Pinecrest roof", null, d => d == "Main Street, Pinecrest" || d == "Pinecrest", 4, 30);
            N("flats", "The Flats roof", null, d => d == "The Flats", 5, 30);
            N("sm_city", "Santa Monica roof", "west", d => d == "Santa Monica" || d == "Palisades Park", 6, 60);
            N("sm_canyon", "Pacific Palisades roof", "west", d => d == "Pacific Palisades" || d == "Santa Monica Canyon" || d == "Sunset", 5, 40);
            N("aur_centro", "Centro Storico roof", "italy", d => d == "Centro Storico", 9, 40);
            N("aur_esq", "Esquilino roof", "italy", d => d == "Esquilino" || d == "Monti" || d == "Testaccio" || d == "Oltrefiume", 9, 40);
            N("nor_gamla", "Gamla Öya roof", "sweden", d => d == "Gamla Öya" || d == "Riddarö", 8, 40);
            N("nor_city", "Norrmalm roof", "sweden", d => d == "Norrmalm" || d == "Söder" || d == "Skeppsö", 8, 40);
            foreach (var n in cityNests) if (n.Land == null) PlaceCityNest(n);
        }

        float cityNestAt; IEnumerator<int> nestWork;

        void CityNestTick()
        {
            if (Time.time < cityNestAt) return;
            // One nest at a time, a few roofs a picture: all of a city in one go held the game for a second (TestFlight 462 and 468).
            if (nestWork != null) { var clock = System.Diagnostics.Stopwatch.StartNew(); while (clock.Elapsed.TotalMilliseconds < 1.5) if (!nestWork.MoveNext()) { nestWork = null; break; } return; }
            cityNestAt = Time.time + 2;
            var here = Abroad.Here;
            foreach (var n in cityNests)
            {
                // A piece of the coast that came down took its nest with it.
                if (n.P != null && n.Root == null) { perches.Remove(n.P); n.P = null; }
                if (n.P != null && !n.Checked) CheckNestRoof(n);
                if (n.P != null || Time.time < n.NextTry) continue;
                if (n.Land == null ? here != null : here == null || here.Id != n.Land || !here.Built) continue;
                n.NextTry = Time.time + 8; nestWork = PlaceNestSteps(n); cityNestAt = 0; return;
            }
        }

        /// The listed roof height is the top of the walls; tiles can rise over it. Once the real roof round the nest is known
        /// (from the roof picture, asked for when you're near and on the ground), keep the nest if it's on open flat roof,
        /// or move it to another building.
        void CheckNestRoof(CityNest n)
        {
            var p = n.P; var at = p.Roof;
            if (RoofMap.Knows(at, 2, 8))
            {
                // Where you lie down, not the sandbags: a patch round that spot, most of it level and near the listed height.
                // (The mat and the ammo box poke up a little; tiles or rafters overhead don't fit at all.)
                var fwd = Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward; var side = Vector3.Cross(Vector3.up, fwd);
                var hs = new List<float>();
                for (int i = -2; i <= 2; i++) for (int j = -2; j <= 1; j++) hs.Add(RoofMap.At(p.Stand + side * (i * 0.5f) + fwd * (j * 0.5f)));
                hs.Sort(); float y = hs[hs.Count / 2]; int level = 0; foreach (var h in hs) if (Mathf.Abs(h - y) < 0.25f) level++;
                // The list can give the top of a low wall round the roof, so the floor may sit lower; never higher (that's tiles overhead).
                float off = y - p.Stand.y;
                bool ok = off < 0.8f && off > -1.8f && level >= hs.Count * 0.5f;
                if (ok)
                {
                    float dy = y - p.Stand.y; n.Checked = true;
                    if (Mathf.Abs(dy) > 0.03f) { n.Root.position += Vector3.up * dy; p.Roof.y += dy; p.Stand.y += dy; p.Door.y += dy; }
                    Debug.Log("[nests] " + n.Id + " roof checked, " + (dy >= 0 ? "+" : "") + dy.ToString("0.00") + " m");
                    return;
                }
                Debug.Log("[nests] " + n.Id + " roof at " + at + " isn't open flat roof (" + y.ToString("0.0") + " where you'd lie, " + level + " of " + hs.Count + " level), trying another");
                n.Bad.Add(p.Own); perches.Remove(p); Destroy(n.Root.gameObject); n.P = null; n.Root = null; n.NextTry = 0;
                return;
            }
            if (Rooftops.On != null || OnLadder || InCar) return;
            var me = You.transform.position;
            if (new Vector2(me.x - at.x, me.z - at.z).magnitude < 70) RoofMap.Look(at, true);
        }

        /// The roofs a nest of this land can choose from: home's, the blocks abroad, and the coast's pieces that are up.
        IEnumerable<(Rect foot, float top, Transform under)> NestRoofsOf(string land)
        {
            if (land == null) { foreach (var r in Town.Roofs) yield return (r.foot, r.top, Town.transform); yield break; }
            var l = Abroad.Lands.Find(x => x.Id == land);
            if (l == null) yield break;
            if (land == "west")
            {
                if (Town.I == null) yield break;
                foreach (var s in Town.I.WestParcels)
                    if (s.Ready && s.Root != null) foreach (var r in s.Roofs) yield return (s.W(r.foot), s.At.y + r.top, s.Root);
                yield break;
            }
            foreach (var r in Town.EuroFlatRoofs) if (l.Area.Overlaps(r.foot)) yield return (r.foot, r.top, l.Tile(new Vector3(r.foot.center.x, 0, r.foot.center.y)));
        }

        string NestDistrict(string land, Vector3 p)
        {
            if (land == null) return Town.I != null ? Town.I.District(p) : "";
            var l = Abroad.Lands.Find(x => x.Id == land);
            return l == null ? "" : l.DistrictAt(p) ?? "";
        }

        /// Pick the best roof: about the right height, room to lie down, a street right below one edge, and
        /// another roof close enough to jump to.
        void PlaceCityNest(CityNest n) { var steps = PlaceNestSteps(n); while (steps.MoveNext()) { } }

        IEnumerator<int> PlaceNestSteps(CityNest n)
        {
            var roofs = new List<(Rect foot, float top, Transform under)>(NestRoofsOf(n.Land));
            if (roofs.Count == 0) yield break;
            float bestScore = -1e9f; (Rect foot, float top, Transform under) best = default; Vector3 bestAt = default; float bestYaw = 0, bestStreet = 10;
            int[] why = new int[5]; var seen = new HashSet<string>(); float hLo = 1e9f, hHi = -1e9f;
            foreach (var r in roofs)
            {
                var f = r.foot;
                if (f.width < 5 || f.height < 5 || f.width > 70 || f.height > 70 || n.Bad.Contains(f)) { why[0]++; continue; }
                string dn = NestDistrict(n.Land, new Vector3(f.center.x, 0, f.center.y));
                if (!n.In(dn)) { why[2]++; if (seen.Count < 4) seen.Add(dn); if (why[2] % 6 == 0) yield return 0; continue; }
                yield return 0;
                // Abroad the ground under a roof can be a deck or a bridge: look down from just under the roof.
                float ground = Town.GroundY(f.center.x, f.center.y, n.Land == null ? 0 : r.top - 1);
                float high = r.top - ground;
                hLo = Mathf.Min(hLo, high); hHi = Mathf.Max(hHi, high);
                if (high < n.Lo || high > n.Hi) { why[1]++; continue; }
                // Another nest of ours too close by: spread them out.
                bool near = false;
                foreach (var o in cityNests) if (o != n && o.P != null && (new Vector2(o.P.Roof.x, o.P.Roof.z) - f.center).magnitude < 90) near = true;
                if (near) { why[3]++; continue; }
                // The edge with a street closest below it.
                float yaw; Vector3 edge; float street = StreetBelow(n.Land, f, out yaw, out edge);
                if (street > 26) { why[4]++; continue; }
                // A roof within jumping reach (6 m) at about the same height.
                bool hop = false;
                foreach (var o in roofs)
                {
                    if (o.foot == f) continue;
                    float dx = PocketPet.Num.Max(o.foot.xMin - f.xMax, f.xMin - o.foot.xMax, 0), dz = PocketPet.Num.Max(o.foot.yMin - f.yMax, f.yMin - o.foot.yMax, 0);
                    if (dx < 6 && dz < 6 && Mathf.Abs(o.top - r.top) < 2.5f) { hop = true; break; }
                }
                float score = -street - Mathf.Abs(high - 18) * 0.4f + (hop ? 12 : 0);
                if (score > bestScore) { bestScore = score; best = r; bestAt = edge; bestYaw = yaw; bestStreet = street; }
            }
            if (bestScore < -1e8f)
            {
                if (!string.IsNullOrEmpty(OnlyShots)) Debug.Log("[nests] " + n.Id + " no roof yet: " + roofs.Count + " roofs, size " + why[0] + ", height " + why[1] + " (" + hLo.ToString("0") + "-" + hHi.ToString("0") + " m), district " + why[2] + " (" + string.Join(", ", seen) + "), near " + why[3] + ", street " + why[4]);
                yield break;
            }
            if (best.under == null) yield break;      // that piece of the map came down meanwhile
            var fwd = Quaternion.Euler(0, bestYaw, 0) * Vector3.forward;
            var roof = new Vector3(bestAt.x, best.top, bestAt.z) - fwd * 1.4f;
            var stand = roof - fwd * 1.6f;
            var p = new Perch
            {
                Id = n.Id, Name = n.Name, Own = best.foot, Roof = roof, Door = stand, Stand = stand, Face = bestYaw + 180,
                Yaw = bestYaw, Pitch = Mathf.Clamp(Mathf.Atan2(best.top - Town.GroundY(roof.x, roof.z, n.Land == null ? 0 : best.top - 1), bestStreet + 12) * Mathf.Rad2Deg, 10, 35), Far = 280, OnRoof = true,
            };
            var root = new GameObject("Sniper nest " + n.Id).transform;
            root.SetParent(best.under, true);
            NestProps(root, p);
            NestPennant(root, p);
            n.P = p; n.Root = root; n.Checked = false;
            perches.Add(p);
            var pin = (new Vector2(stand.x, stand.z), Shapes.Hex("#3B4034"), "Sniper nest");
            var l = n.Land == null ? null : Abroad.Lands.Find(x => x.Id == n.Land);
            if (l != null) { if (!l.Pins.Contains(pin)) l.Pins.Add(pin); }
            else if (nestsPinned) Town.Pins.Add(pin);
            Debug.Log("[nests] " + n.Id + " on roof " + best.foot + " top " + best.top.ToString("0.0") + " at " + roof + " yaw " + bestYaw);
        }

        /// How far the nearest street is from the roof's best edge, which way that edge looks, and its middle.
        readonly List<Abroad.Way> nestWays = new List<Abroad.Way>();
        float StreetBelow(string land, Rect f, out float yaw, out Vector3 edge)
        {
            yaw = 0; edge = new Vector3(f.center.x, 0, f.yMax);
            float best = 1e9f;
            var sides = new[] { (new Vector2(f.center.x, f.yMin), 180f, new Vector2(0, -1)), (new Vector2(f.center.x, f.yMax), 0f, new Vector2(0, 1)),
                                (new Vector2(f.xMin, f.center.y), 270f, new Vector2(-1, 0)), (new Vector2(f.xMax, f.center.y), 90f, new Vector2(1, 0)) };
            var l = land == null ? null : Abroad.Lands.Find(x => x.Id == land);
            // Only the streets that come within reach of the roof: the West has hundreds.
            nestWays.Clear(); if (l != null) foreach (var w in l.Ways) if (w.Kind <= 1 && w.Lift < 0.5f && w.Box.xMin - w.Width < f.xMax + 40 && w.Box.xMax + w.Width > f.xMin - 40 && w.Box.yMin - w.Width < f.yMax + 40 && w.Box.yMax + w.Width > f.yMin - 40) nestWays.Add(w);
            foreach (var (mid, y, out1) in sides)
            {
                float d = 1e9f;
                for (float t = 2; t < 40; t += 2)
                {
                    var q = mid + out1 * t;
                    if (l == null) { foreach (var r in Town.Roads) if (!r.Highway && !r.Sky && r.Area.Contains(q)) { d = t; break; } }
                    else foreach (var w in nestWays) if (w.Gap(q) < 0) { d = t; break; }
                    if (d < 1e8f) break;
                }
                if (d < best) { best = d; yaw = y; edge = new Vector3(mid.x, 0, mid.y); }
            }
            return best;
        }

        /// A little red pennant on a pole so you can spot a nest from the street.
        void NestPennant(Transform root, Perch p)
        {
            var fwd = Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward;
            var right = Vector3.Cross(Vector3.up, fwd);
            var at = p.Roof - fwd * 1.3f - right * 0.9f;
            Shapes.Box(root, at + Vector3.up * 1.2f, new Vector3(0.05f, 2.4f, 0.05f), Shapes.Mat(Shapes.Hex("#2E3138"), 0.4f), "Pennant pole");
            var flag = Shapes.Box(root, at + Vector3.up * 2.15f + right * 0.32f, new Vector3(0.6f, 0.36f, 0.02f), Shapes.Mat(Shapes.Hex("#C8322B"), 0.2f), "Pennant");
            flag.transform.rotation = Quaternion.LookRotation(fwd);
        }

        /// A nest (marked, or an old one) right where you're standing on a roof.
        Perch NestAtFeet()
        {
            if (Rooftops.On == null) return null;
            var me = You.transform.position;
            Perch best = null; float bd = 3.2f;
            foreach (var p in perches)
            {
                if (p.Window) continue;
                var d = new Vector2(p.Roof.x - me.x, p.Roof.z - me.z).magnitude;
                if (d < bd && Mathf.Abs(p.Roof.y - me.y) < 2.5f) { bd = d; best = p; }
            }
            return best;
        }

        Perch nestToldOf;

        void NestHintTick()
        {
            var p = OnFootFree ? NestAtFeet() : null;
            if (p != null && p != nestToldOf && !Sniping) Toast(p.Name + ": a sniper nest. " + (HasSniper ? "Tap Prone to set up." : "Bring a sniper rifle (Maple Outfitters, or Vic)."));
            nestToldOf = p;
        }

        /// The nearest nest to send you to for a hit job: in this land, any kind.
        Perch NearestNest(Vector3 from)
        {
            Perch best = null; float bd = 1e9f; var land = Abroad.At(from);
            foreach (var p in perches)
            {
                if (p.Window || Abroad.At(p.Roof) != land) continue;
                float d = (p.Roof - from).magnitude;
                if (d < bd) { bd = d; best = p; }
            }
            return best;
        }
    }
}
