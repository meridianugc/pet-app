using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PocketPet
{
    /// Where every button under your thumbs goes. A button belongs to a spot (Fire, Punch and "Go in" share the big one),
    /// so moving or resizing a spot moves everything that ever shows there, and left-handed swaps the two sides.
    public static class Thumbs
    {
        public class Spot { public string Key; public Vector2 At; public bool Left; public Vector2 Move; public float Size = 1; }

        /// Measured from the bottom corner on their own side, in canvas units.
        public static readonly List<Spot> All = new List<Spot>
        {
            New("main", 97, 150), New("jump", 300, 97), New("gun", 258, 270), New("reload", 97, 345), New("side", 410, 250), New("throw", 436, 110), New("hands", 225, 422), New("pick", 345, 400), New("phone", 66, 505), New("far", 560, 97),
            New("gas", 122.5f, 211), New("brake", 324, 134), New("drift", 324, 315), New("nos", 324, 440), New("horn", 494, 132), New("door", 494, 318),
            New("stick", 124, 128, true), New("fire2", 124, 400, true), New("crew", 350, 210, true), New("window", 175, 478, true), New("duck", 345, 330, true), New("nos2", 175, 346, true),
        };
        static Spot New(string key, float x, float y, bool left = false) => new Spot { Key = key, At = new Vector2(x, y), Left = left };

        public static bool LeftHanded { get; private set; }
        /// Goes up whenever something moved, so whoever keeps a place of their own (the stick) knows to look again.
        public static int Version { get; private set; } = 1;
        static readonly List<Placed> placed = new List<Placed>();

        public static Spot Of(string key) => All.Find(s => s.Key == key);
        static Spot Nearest(Vector2 at, bool left)
        {
            Spot best = null; float least = float.MaxValue;
            foreach (var s in All) { if (s.Left != left || s.Key == "stick" || IsPedal(s.Key)) continue; float d = (s.At - at).sqrMagnitude; if (d < least) { least = d; best = s; } }
            return best;
        }
        static bool IsPedal(string key) => key == "gas" || key == "brake" || key == "drift" || key == "nos" || key == "horn" || key == "door";

        /// Puts a button's middle at `at`, measured from its own bottom corner. Cheap to call every frame.
        public static void Put(RectTransform r, Vector2 at, Vector2 size, bool left = false, float scale = 1, string spot = null)
        {
            var p = r.GetComponent<Placed>(); if (p == null) { p = r.gameObject.AddComponent<Placed>(); p.Seen = 0; placed.Add(p); }
            if (p.Seen == Version && p.At == at && p.Size == size && p.Left == left && p.Scale == scale) return;
            if (p.Spot == null || p.At != at || p.Left != left) p.Spot = spot != null ? Of(spot) : Nearest(at, left);
            p.At = at; p.Size = size; p.Left = left; p.Scale = scale; p.Lay();
        }

        public class Placed : MonoBehaviour
        {
            public Vector2 At, Size; public bool Left; public float Scale = 1; public Spot Spot; public int Seen;
            public void Lay()
            {
                Seen = Version; bool onLeft = Left != LeftHanded; var at = At + Spot.Move; float k = Scale * Spot.Size; var r = (RectTransform)transform;
                Ui.Place(r, new Vector2(onLeft ? 0 : 1, 0), new Vector2(0.5f, 0.5f), new Vector2(onLeft ? at.x : -at.x, at.y), Size); r.localScale = new Vector3(k, k, 1);
                var press = GetComponent<HudPress>(); if (press != null) press.Rest = k;
            }
        }

        /// How big a placed button is drawn, for whoever makes it pulse or sink.
        public static float SizeOf(Component c) { var p = c.GetComponent<Placed>(); return p == null ? 1 : p.Scale * p.Spot.Size; }

        public static void Changed()
        {
            Version++; placed.RemoveAll(p => p == null);
            foreach (var p in placed) p.Lay();
        }

        public static void Flip(bool left) { if (LeftHanded == left) return; LeftHanded = left; Changed(); }
        public static void StartOver() { foreach (var s in All) { s.Move = Vector2.zero; s.Size = 1; } LeftHanded = false; Changed(); }

        /// "main 12 -30 1.2" for each spot that isn't where it started.
        public static List<string> Write()
        {
            var list = new List<string>();
            foreach (var s in All) if (s.Move.sqrMagnitude > 0.5f || Mathf.Abs(s.Size - 1) > 0.005f) list.Add(string.Format(CultureInfo.InvariantCulture, "{0} {1:0.#} {2:0.#} {3:0.##}", s.Key, s.Move.x, s.Move.y, s.Size));
            return list;
        }

        public static void Read(List<string> list, bool left)
        {
            foreach (var s in All) { s.Move = Vector2.zero; s.Size = 1; }
            LeftHanded = left; var c = CultureInfo.InvariantCulture;
            if (list != null) foreach (var line in list)
            {
                var part = line.Split(' '); var s = part.Length == 4 ? Of(part[0]) : null; if (s == null) continue;
                if (float.TryParse(part[1], NumberStyles.Float, c, out var x) && float.TryParse(part[2], NumberStyles.Float, c, out var y) && float.TryParse(part[3], NumberStyles.Float, c, out var k)) { s.Move = new Vector2(x, y); s.Size = Mathf.Clamp(k, 0.6f, 1.6f); }
            }
            Changed();
        }
    }
}
