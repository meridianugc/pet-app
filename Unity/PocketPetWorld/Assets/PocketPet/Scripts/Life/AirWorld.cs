using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The world your airline flies in: the airports, how far apart they are, and the land itself (Natural Earth, public
    /// domain, packed by Tools/world into Resources/PocketPet/Maps/world.bytes). No scene code.
    public static class AirWorld
    {
        public class Port
        {
            public string Code, Name; public float Lon, Lat;
            public float Size;                      // how many people want to go: 1 is New York
            public int Run = 3000;                  // the runway, in game meters
            public bool Home, Near, Beach, Ski, Big; // yours; a short hop from home; what makes people want to go when
            public int Rights;                      // what landing rights cost, once
            public Vector2 At => Flat(Lon, Lat);
        }

        static Port P(string code, string name, float lon, float lat, float size, int rights) => new Port { Code = code, Name = name, Lon = lon, Lat = lat, Size = size, Rights = rights };
        static Port With(Port p, Action<Port> and) { and(p); return p; }

        /// Your two home fields first. New places go at the end: saves name them by code, never by number.
        public static readonly Port[] Ports =
        {
            With(P("EAS", "Eastgate", -107.1f, 38.4f, 0.55f, 0), p => p.Home = true), With(P("MPL", "Maple International", -108.9f, 38.9f, 0.85f, 0), p => { p.Home = true; p.Run = 1700; }),
            With(P("MSA", "Mesa Airstrip", -109.6f, 37.4f, 0.10f, 2000), p => { p.Near = true; p.Run = 760; }), With(P("PBC", "Main Beach", -107.9f, 37.0f, 0.22f, 4000), p => { p.Near = p.Beach = true; p.Run = 760; }),
            With(P("SBS", "Steamboat", -106.6f, 40.7f, 0.24f, 9000), p => { p.Ski = true; p.Run = 1250; }), With(P("LAS", "Las Vegas", -115.1f, 36.1f, 0.62f, 26000), p => p.Big = true),
            With(P("LAX", "Los Angeles", -118.4f, 33.9f, 0.95f, 60000), p => p.Beach = p.Big = true), With(P("DFW", "Dallas", -97.0f, 32.9f, 0.72f, 42000), p => p.Big = true),
            With(P("CUN", "Cancun", -86.9f, 21.0f, 0.55f, 70000), p => p.Beach = true), With(P("JFK", "New York", -73.8f, 40.6f, 1, 120000), p => p.Big = true),
            With(P("GIG", "Rio", -43.2f, -22.9f, 0.55f, 260000), p => p.Beach = p.Big = true), P("LHR", "London", -0.5f, 51.5f, 0.95f, 420000), P("CDG", "Paris", 2.5f, 49.0f, 0.85f, 380000), P("BER", "Berlin", 13.5f, 52.4f, 0.55f, 280000),
            P("FCO", "Rome", 12.2f, 41.8f, 0.75f, 320000), With(P("ARN", "Stockholm", 17.9f, 59.6f, 0.5f, 260000), p => p.Ski = true), P("DXB", "Dubai", 55.4f, 25.2f, 0.7f, 460000),
            P("HND", "Tokyo", 139.8f, 35.6f, 0.95f, 520000), With(P("BKK", "Bangkok", 100.7f, 13.7f, 0.6f, 380000), p => p.Beach = true), With(P("SYD", "Sydney", 151.2f, -33.9f, 0.6f, 480000), p => p.Beach = p.Big = true),
        };
        public static Port Of(string code) { foreach (var p in Ports) if (p.Code == code) return p; return Ports[0]; }

        /// Round the globe, in kilometers. The fields in your own valley are a short hop whatever the map says.
        public static float Km(Port a, Port b)
        {
            if ((a.Home || a.Near) && (b.Home || b.Near)) return a.Near || b.Near ? 60 : 25; const float R = Mathf.Deg2Rad; float s1 = Mathf.Sin((b.Lat - a.Lat) * R / 2), s2 = Mathf.Sin((b.Lon - a.Lon) * R / 2);
            return 12742 * Mathf.Asin(Mathf.Sqrt(Mathf.Clamp01(s1 * s1 + Mathf.Cos(a.Lat * R) * Mathf.Cos(b.Lat * R) * s2 * s2)));
        }

        /// The map's own flat space: x is the longitude, y grows a little faster toward the poles (Miller), both in degrees.
        public static Vector2 Flat(float lon, float lat) { float a = Mathf.Clamp(lat, -60, 84) * Mathf.Deg2Rad; return new Vector2(lon, 1.25f * Mathf.Log(Mathf.Tan(Mathf.PI / 4 + 0.4f * a)) * Mathf.Rad2Deg); }
        /// The part of it that's drawn.
        public static readonly Rect All = Rect.MinMaxRect(-180, -62.8f, 180, 100);

        static Vector3 Ball(float lon, float lat) { float a = lat * Mathf.Deg2Rad, o = lon * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a) * Mathf.Cos(o), Mathf.Sin(a), Mathf.Cos(a) * Mathf.Sin(o)); }
        /// The way a plane really goes, 0 to 1. Close together it's a straight line with a small bow, so an arc is always an arc.
        public static Vector2 Along(Port a, Port b, float u)
        {
            Vector2 p = a.At, q = b.At; float d = (q - p).magnitude; var up = new Vector2(-(q - p).y, (q - p).x).normalized; if (up.y < 0) up = -up;
            if (d < 40) return Vector2.Lerp(p, q, u) + up * d * 0.13f * 4 * u * (1 - u);
            var v = Vector3.Slerp(Ball(a.Lon, a.Lat), Ball(b.Lon, b.Lat), u); float lon = Mathf.Atan2(v.z, v.x) * Mathf.Rad2Deg, lat = Mathf.Asin(Mathf.Clamp(v.y, -1, 1)) * Mathf.Rad2Deg; return Flat(lon, Mathf.Min(lat, 80));
        }

        /// Where it's night, for the map: how high the sun is at a longitude, -1 to 1, when it's this hour at home.
        public static float Sun(float lon, float hourHome) => -Mathf.Cos((hourHome + (lon + 107) / 15) / 24 * Mathf.PI * 2);

        // ---------- The land ----------

        public static Vector2[] Land, Lakes; public static int[] LandTris, LakeTris; public static List<Vector2[]> Coasts, Borders;
        public static bool Load()
        {
            if (Land != null) return true; var file = Resources.Load<TextAsset>("PocketPet/Maps/world"); if (file == null) return false; var b = file.bytes; int at = 0; Resources.UnloadAsset(file);
            int U() { int v = b[at] | b[at + 1] << 8; at += 2; return v; } Vector2 Q() { float x = (short)U() / 180f, y = (short)U() / 180f; return new Vector2(x, y); }
            void Area(out Vector2[] v, out int[] t) { v = new Vector2[U()]; t = new int[U() * 3]; for (int i = 0; i < v.Length; i++) v[i] = Q(); for (int i = 0; i < t.Length; i++) t[i] = U(); }
            List<Vector2[]> Lines() { int n = U(); var l = new List<Vector2[]>(n); for (int i = 0; i < n; i++) { var p = new Vector2[U()]; for (int j = 0; j < p.Length; j++) p[j] = Q(); l.Add(p); } return l; }
            Area(out Land, out LandTris); Area(out Lakes, out LakeTris); Coasts = Lines(); Borders = Lines(); return true;
        }
    }
}
