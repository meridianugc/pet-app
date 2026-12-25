using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The map of a country you fly to, kept as a small file (Resources/PocketPet/Maps) so the phone can
    /// show it, and every door in it, from anywhere: the country itself is only built while you're there.
    /// The "photosabroad" test tour writes the files again when a country changes.
    [Serializable]
    public class LandMap
    {
        [Serializable] public class Area { public float x, z, w, h; public string color; public int layer; public string name; public Rect R => new Rect(x, z, w, h); }
        [Serializable] public class Pin { public float x, z; public string color, name; }
        /// A door you can walk up to: where you stand and the way you face it. Everything is in world meters.
        [Serializable] public class Door { public string id; public float x, y, z, face; public Vector3 Stand => new Vector3(x, y, z); }

        /// A street name on the map: where it is written and how it is turned.
        [Serializable] public class Street { public string name; public float x, z, tilt; public bool main; }
        /// Somewhere worth finding. `id` is set for a home ("italy2") or business ("hotel") you can own.
        [Serializable] public class Place { public string name, cat, pic, id; public float x, z, sx, sy, sz, face; public Vector2 At => new Vector2(x, z); public Vector3 Stand => new Vector3(sx, sy, sz); }

        public string id;
        public Area area;
        public List<Area> districts = new List<Area>();
        public List<Street> streets = new List<Street>();
        public List<Place> places = new List<Place>();
        public List<Door> doors = new List<Door>();
        /// The drawn map: ax, az, bx, bz and half width of every strip in tenths of a meter, and which of `colors` it has.
        public int[] strips; public int[] paint; public string[] colors;
        public float airX, airY, airZ, taxiX, taxiZ;

        List<MapArt.Bit> bits;

        /// The country's map as strips, ready for MapArt.
        public List<MapArt.Bit> Bits
        {
            get
            {
                if (bits != null) return bits;
                bits = new List<MapArt.Bit>(paint.Length);
                var c = Array.ConvertAll(colors, h => (Color32)Shapes.Hex(h));
                for (int i = 0; i < paint.Length; i++)
                    bits.Add(new MapArt.Bit { A = new Vector2(strips[i * 5] / 10f, strips[i * 5 + 1] / 10f), B = new Vector2(strips[i * 5 + 2] / 10f, strips[i * 5 + 3] / 10f), Half = strips[i * 5 + 4] / 10f, C = c[paint[i]] });
                return bits;
            }
        }

        static readonly Dictionary<string, LandMap> loaded = new Dictionary<string, LandMap>();

        /// Null for home, or when there is no file for that country.
        public static LandMap Of(string land)
        {
            if (string.IsNullOrEmpty(land)) return null;
            if (loaded.TryGetValue(land, out var m)) return m;
            var file = Resources.Load<TextAsset>("PocketPet/Maps/" + land);
            m = file == null ? null : JsonUtility.FromJson<LandMap>(file.text);
            loaded[land] = m;
            return m;
        }

        public Door DoorOf(string key) => doors.Find(d => d.id == key);

        public string DistrictAt(Vector3 p)
        {
            var q = new Vector2(p.x, p.z);
            foreach (var d in districts) if (d.R.Contains(q)) return d.name;
            return null;
        }

        /// Reads a country that is built right now. Its places are added by Life, which knows what they are.
        public static LandMap From(Abroad.Land l, Dictionary<string, Aurelia.DoorSpot> doors)
        {
            Area A(Rect r, string name = "") => new Area { x = r.x, z = r.y, w = r.width, h = r.height, name = name };
            var m = new LandMap { id = l.Id, area = A(l.Area), airX = l.DoorStand.x, airY = l.DoorStand.y, airZ = l.DoorStand.z, taxiX = l.Taxi.x, taxiZ = l.Taxi.z };
            foreach (var (r, name) in l.Districts) m.districts.Add(A(r, name));
            foreach (var d in doors) if (d.Value.Ok) m.doors.Add(new Door { id = d.Key, x = d.Value.Stand.x, y = d.Value.Stand.y, z = d.Value.Stand.z, face = d.Value.Face });
            var all = MapArt.Of(l); var strip = new List<int>(); var paint = new List<int>(); var colors = new List<string>();
            int T(float v) => Mathf.RoundToInt(v * 10);
            foreach (var b in all)
            {
                string c = "#" + ColorUtility.ToHtmlStringRGBA(b.C); int k = colors.IndexOf(c); if (k < 0) { k = colors.Count; colors.Add(c); }
                strip.Add(T(b.A.x)); strip.Add(T(b.A.y)); strip.Add(T(b.B.x)); strip.Add(T(b.B.y)); strip.Add(T(b.Half)); paint.Add(k);
            }
            m.strips = strip.ToArray(); m.paint = paint.ToArray(); m.colors = colors.ToArray();
            foreach (var w in l.Ways)
            {
                if (string.IsNullOrEmpty(w.Name)) continue;
                int n = Mathf.Max(1, Mathf.RoundToInt(w.Len / (w.Main ? 520 : 420)));
                for (int i = 0; i < n; i++)
                {
                    var at = w.At(w.Len * (i + 0.5f) / n, out var d); float tilt = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    if (tilt > 90) tilt -= 180; else if (tilt < -89) tilt += 180;
                    m.streets.Add(new Street { name = w.Name, x = at.x, z = at.y, tilt = tilt, main = w.Main });
                }
            }
            return m;
        }
    }
}
