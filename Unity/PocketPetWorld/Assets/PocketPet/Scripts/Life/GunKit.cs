using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PocketPet
{
    /// What you can fit to a gun at the bench: a sight, a barrel, a grip, a laser or a light, a magazine. Every part is a real
    /// piece on the gun (Tools/blender/guns/parts.py) and changes how it shoots. A part is bought once and fits every gun that
    /// has a place for it; where that place is comes from mounts.txt, measured off each gun's own model.
    public static class GunKit
    {
        public const int Sight = 0, Barrel = 1, Grip = 2, Side = 3, Mag = 4, Places = 5;
        public class Part { public string Key, Name, Does; public int Place, Price; public float Kick = 1, Hip = 1, Aimed = 1, Reach = 1, Room = 1, Hands = 1; }

        /// In each place, 0 is the gun as it came. Saves remember parts by where they are here: only add to the ends.
        public static readonly Part[][] Parts =
        {
            new[] { new Part { Name = "Iron sights", Does = "As it came" }, new Part { Key = "reflex", Name = "Reflex", Does = "Red dot, steadier aim", Price = 450, Aimed = 0.8f }, new Part { Key = "holo", Name = "Holo", Does = "Big window, ring and dot", Price = 900, Aimed = 0.7f } },
            new[] { new Part { Name = "Own barrel", Does = "As it came" }, new Part { Key = "longbarrel", Name = "Long barrel", Does = "Reaches a third further", Price = 850, Reach = 1.35f, Aimed = 0.85f, Hip = 1.15f }, new Part { Key = "brake", Name = "Muzzle brake", Does = "A third less kick", Price = 700, Kick = 0.66f }, new Part { Key = "silencer", Name = "Silencer", Does = "Quiet, no flash", Price = -1 } },
            new[] { new Part { Name = "No grip", Does = "As it came" }, new Part { Key = "upright", Name = "Upright grip", Does = "Less kick", Price = 350, Kick = 0.82f }, new Part { Key = "angled", Name = "Angled grip", Does = "Tighter from the hip", Price = 400, Hip = 0.72f, Kick = 0.94f }, new Part { Key = "legs", Name = "Bipod", Does = "Hardly kicks when you're low", Price = 650 } },
            new[] { new Part { Name = "Nothing", Does = "As it came" }, new Part { Key = "laser", Name = "Laser", Does = "Shows where it points", Price = 600, Hip = 0.62f }, new Part { Key = "torch", Name = "Light", Does = "Lights a dark room", Price = 300 } },
            new[] { new Part { Name = "Standard", Does = "As it came" }, new Part { Key = "magmore", Name = "Extended", Does = "Half as many again", Price = 500, Room = 1.5f, Hands = 1.12f }, new Part { Key = "magloop", Name = "Quick pull", Does = "Reloads a quarter faster", Price = 350, Hands = 0.75f } },
        };
        public static readonly string[] PlaceNames = { "Sight", "Barrel", "Grip", "Side", "Magazine" };

        // ---------- Where they go ----------

        class Spots { public Vector3 Top, Under, Side, Muzzle, Mag; public float Lean; public bool HasTop, HasUnder, HasSide, HasMag; }
        static Dictionary<string, Spots> spots;

        static Spots At(int gun)
        {
            if (spots == null)
            {
                spots = new Dictionary<string, Spots>(); var file = Resources.Load<TextAsset>("PocketPet/Guns/mounts");
                foreach (var line in file != null ? file.text.Split('\n') : new string[0])
                {
                    var w = line.Trim().Split(' '); if (w.Length < 2) continue; var s = new Spots();
                    for (int i = 1; i < w.Length; i++)
                    {
                        var kv = w[i].Split('='); var n = kv[1].Split(','); float N(int k) => float.Parse(n[k], CultureInfo.InvariantCulture) / 1000;
                        switch (kv[0])
                        {
                            case "muzzle": s.Muzzle = new Vector3(0, N(1), N(0)); break;
                            case "top": s.Top = new Vector3(0, N(1), N(0)); s.HasTop = true; break;
                            case "under": s.Under = new Vector3(0, N(1), N(0)); s.HasUnder = true; break;
                            case "side": s.Side = new Vector3(-N(2), N(1), N(0)); s.HasSide = true; break;
                            case "mag": s.Mag = new Vector3(0, N(1), N(0)); s.Lean = N(2) * 1000; s.HasMag = true; break;
                        }
                    }
                    spots[w[0]] = s;
                }
            }
            return gun >= 0 && gun < Arms.Guns.Length && spots.TryGetValue(Arms.Guns[gun].Key, out var at) ? at : null;
        }

        static bool Small(int gun) => Arms.Guns[gun].Type == Arms.Pistol;

        /// Whether this gun has anywhere to put it.
        public static bool Takes(int gun, int place, int part)
        {
            var s = At(gun); if (s == null) return false; if (part == 0) return true; var g = Arms.Guns[gun];
            switch (place)
            {
                case Sight: return s.HasTop;
                case Barrel: return part == 3 ? Life.TakesSilencer(gun) : g.Type != Arms.Revolver && g.Type != Arms.Shotgun && !Small(gun) && g.Key != "p90";
                case Grip: return s.HasUnder && g.Long && g.Key != "p90" && g.Key != "aug" && (part != 3 || g.Type == Arms.Rifle);
                case Side: return s.HasSide || s.HasUnder && Small(gun);
                default: return s.HasMag && (part != 2 || !Small(gun));
            }
        }
        public static bool TakesAny(int gun, int place) { for (int i = 1; i < Parts[place].Length; i++) if (Takes(gun, place, i)) return true; return false; }

        /// The spot on the gun itself, for the line from its picture.
        public static Vector3 Spot(int gun, int place)
        {
            var s = At(gun); if (s == null) return Vector3.zero;
            return place == Sight ? s.Top : place == Barrel ? s.Muzzle : place == Grip ? s.Under : place == Side ? (s.HasSide ? s.Side : s.Under) : s.Mag;
        }

        // ---------- What's on it ----------

        /// Three bits a place. The M4 comes with a red dot and a grip.
        public static int AsItCame(int gun) => gun >= 0 && Arms.Guns[gun].Key == "m4a1" ? Set(Set(0, Sight, 1), Grip, 1) : 0;
        public static int Get(int kit, int place) => kit >> place * 3 & 7;
        public static int Set(int kit, int place, int part) => kit & ~(7 << place * 3) | part << place * 3;

        public static int Of(LifeSave s, int gun)
        {
            if (gun < 0) return 0; int i = s.kitGuns.IndexOf(gun), kit = i >= 0 && i < s.kitParts.Count ? s.kitParts[i] : AsItCame(gun);
            if (s.silenced.Contains(gun)) kit = Set(kit, Barrel, 3); else if (Get(kit, Barrel) == 3) kit = Set(kit, Barrel, 0);
            return kit;
        }

        public static void Put(LifeSave s, int gun, int place, int part)
        {
            if (place == Barrel) { if (part == 3) { if (!s.silenced.Contains(gun)) s.silenced.Add(gun); } else s.silenced.Remove(gun); }
            int kit = Set(Of(s, gun), place, part), i = s.kitGuns.IndexOf(gun);
            if (i < 0) { s.kitGuns.Add(gun); s.kitParts.Add(kit); } else s.kitParts[i] = kit;
        }

        static int Bit(int place, int part) => 1 << place * 4 + part;
        public static bool Owned(LifeSave s, int place, int part) => part == 0 || (s.kitOwned & Bit(place, part)) != 0;
        public static void Own(LifeSave s, int place, int part) => s.kitOwned |= Bit(place, part);

        // ---------- How it shoots ----------

        static readonly Dictionary<int, Arms.Gun> fitted = new Dictionary<int, Arms.Gun>();

        /// The gun with its parts on.
        public static Arms.Gun Gun(int gun, int kit)
        {
            if (kit == AsItCame(gun) || kit == 0) return Arms.Guns[gun];
            int id = gun << 16 | kit; if (fitted.TryGetValue(id, out var g)) return g;
            g = Arms.Guns[gun].Copy();
            for (int p = 0; p < Places; p++)
            {
                int k = Get(kit, p); if (k >= Parts[p].Length || !Takes(gun, p, k) || k == Get(AsItCame(gun), p)) continue; var part = Parts[p][k];
                g.KickBy *= part.Kick; g.Hip *= part.Hip; g.Aimed *= part.Aimed; g.Range *= part.Reach; g.Hands *= part.Hands;
                if (part.Room > 1) g.Mag = Mathf.Max(g.Mag + 1, Mathf.RoundToInt(g.Mag * part.Room / 5) * 5);
                if (part.Key == "legs") g.Legs = true;
            }
            return fitted[id] = g;
        }

        // ---------- On the model ----------

        static GameObject parts;
        static Transform Piece(string key)
        {
            if (parts == null) parts = Resources.Load<GameObject>("Packs/Guns/gunparts"); if (parts == null) return null;
            foreach (var t in parts.GetComponentsInChildren<Transform>(true)) if (t.name == key) return t; return null;
        }

        static GameObject Fit(Transform gun, string key, Vector3 at, Quaternion turn)
        {
            var from = Piece(key); if (from == null) { Debug.LogWarning("PocketPet: no gun part " + key); return null; }
            var go = Object.Instantiate(from.gameObject, gun, false); go.name = "Part " + key; go.transform.localPosition = at; go.transform.localRotation = turn * from.rotation; go.transform.localScale = from.lossyScale;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) if (m[i] != null) m[i] = Arms.Skin(m[i].name); r.sharedMaterials = m; r.gameObject.layer = gun.gameObject.layer; }
            return go;
        }

        /// Puts the parts on a gun fresh from Arms.Make. The silencer is LifeQuiet's own.
        public static void Dress(GameObject gun, int g, int kit)
        {
            var s = At(g); if (s == null || kit == AsItCame(g)) return; var t = gun.transform; var hold = gun.GetComponent<GunHold>();
            int sight = Get(kit, Sight), barrel = Get(kit, Barrel), grip = Get(kit, Grip), side = Get(kit, Side), mag = Get(kit, Mag);
            if (Arms.Guns[g].Key == "m4a1")
            {
                // Its own sight and grip are part of the one shape: the bare one goes in its place.
                var bare = Piece("m4a1bare"); var model = t.Find("Model");
                if (bare != null && model != null) { model.gameObject.SetActive(false); Object.Destroy(model.gameObject); Fit(t, "m4a1bare", Vector3.zero, Quaternion.identity).name = "Model"; }
            }
            if (sight > 0 && s.HasTop) { Fit(t, sight == 1 ? "reflex" : "holo", s.Top, Quaternion.identity); if (hold != null) hold.SightLine = s.Top.y + (sight == 1 ? 0.028f : 0.037f); }
            if (barrel == 1 || barrel == 2)
            {
                Fit(t, barrel == 1 ? "longbarrel" : "brake", s.Muzzle, Quaternion.identity); var end = t.Find("Muzzle"); if (end != null) end.localPosition = s.Muzzle + Vector3.forward * (barrel == 1 ? 0.17f : 0.062f);
            }
            if (grip > 0 && s.HasUnder)
            {
                Fit(t, grip == 1 ? "upright" : grip == 2 ? "angled" : "legsup", s.Under, Quaternion.identity);
                if (grip == 3) { var down = Fit(t, "legs", s.Under, Quaternion.identity); if (down != null) down.SetActive(false); }
                if (hold != null && grip < 3) hold.Front = grip == 1 ? s.Under + new Vector3(-0.012f, -0.052f, -0.012f) : s.Under + new Vector3(-0.016f, -0.022f, -0.02f);
            }
            if (side > 0) Fit(t, side == 1 ? "laser" : "torch", s.HasSide ? s.Side : s.Under + new Vector3(-0.02f, side == 1 ? -0.018f : -0.012f, 0), Quaternion.identity);
            if (mag > 0 && s.HasMag) Fit(t, mag == 2 ? "magloop" : Small(g) || Arms.Guns[g].Key == "uzi" || Arms.Guns[g].Key == "mac10" ? "magsmall" : "magmore", s.Mag, Quaternion.Euler(-s.Lean, 0, 0));
        }

        /// The legs come down when there's something to rest them on.
        public static void Legs(GameObject gun, bool down)
        {
            if (gun == null) return; var up = gun.transform.Find("Part legsup"); var legs = gun.transform.Find("Part legs"); if (up == null || legs == null || legs.gameObject.activeSelf == down) return;
            legs.gameObject.SetActive(down); up.gameObject.SetActive(!down);
        }

        /// Where the beam leaves the laser, or the light.
        public static bool Lamp(GameObject gun, out Vector3 at, out bool laser)
        {
            at = default; laser = false; if (gun == null) return false; var l = gun.transform.Find("Part laser"); laser = l != null; if (l == null) l = gun.transform.Find("Part torch"); if (l == null) return false;
            at = l.parent.TransformPoint(l.localPosition + (laser ? new Vector3(0.022f, 0.008f, 0.041f) : new Vector3(0.02f, 0, 0.057f))); return true;
        }

        /// Its picture for the bench.
        public static Sprite Picture(string key)
        {
            if (key == null) return null; if (pictures.TryGetValue(key, out var s) && s != null) return s;
            var t = Resources.Load<Texture2D>("PocketPet/Guns/" + key); if (t == null) return null;
            return pictures[key] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f));
        }
        static readonly Dictionary<string, Sprite> pictures = new Dictionary<string, Sprite>();
    }
}
