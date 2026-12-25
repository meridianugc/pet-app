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

        public string id;
        public List<Area> shapes = new List<Area>(), roads = new List<Area>(), water = new List<Area>(), dry = new List<Area>(), canals = new List<Area>(), districts = new List<Area>();
        public List<Pin> pins = new List<Pin>(), spots = new List<Pin>();
        public List<Door> doors = new List<Door>();
        public float airX, airZ;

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

        /// Reads a country that is built right now.
        public static LandMap From(Abroad.Land l, Dictionary<string, Aurelia.DoorSpot> doors)
        {
            Area A(Rect r, string color = "", int layer = 0, string name = "") => new Area { x = r.x, z = r.y, w = r.width, h = r.height, color = color, layer = layer, name = name };
            string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
            var m = new LandMap { id = l.Id, airX = l.DoorStand.x, airZ = l.DoorStand.z };
            foreach (var (area, color, layer) in l.Map) m.shapes.Add(A(area, Hex(color), layer));
            foreach (var r in l.Roads) m.roads.Add(A(r));
            foreach (var r in l.Water) m.water.Add(A(r));
            foreach (var r in l.Dry) m.dry.Add(A(r));
            foreach (var r in l.Canals) m.canals.Add(A(r));
            foreach (var (r, name) in l.Districts) m.districts.Add(A(r, "", 0, name));
            foreach (var (at, color, label) in l.Pins) m.pins.Add(new Pin { x = at.x, z = at.y, color = Hex(color), name = label });
            foreach (var (name, at, _) in l.Spots) m.spots.Add(new Pin { x = at.x, z = at.z, color = "#FFD166", name = name });
            foreach (var d in doors) if (d.Value.Ok) m.doors.Add(new Door { id = d.Key, x = d.Value.Stand.x, y = d.Value.Stand.y, z = d.Value.Stand.z, face = d.Value.Face });
            return m;
        }
    }
}
