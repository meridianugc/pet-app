using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The home end of the tunnel to the West: I-10 goes on past Pinecrest, dips under the valley floor, and a little
    /// way in the road carries on in the tunnel over there (LifeWest.cs).
    public static class WestDive
    {
        /// The mouth, and what you add to a spot in this tunnel to get the same spot in the other one.
        public static readonly Vector3 Mouth = new Vector3(-1318, 0, -128);
        public static readonly Vector3 By = new Vector3(West.O.x + West.TubeEnd, 0, West.O.y - West.TubeX) - Mouth;
        public const float Long = 200, Out = 60, Back = 42;       // how far in the change happens, going and coming
        public static readonly List<Vector3> Line = new List<Vector3>();
        static Abroad.Deck deck;

        public static void Plan()
        {
            Line.Clear(); const float x0 = -1252; float z0 = Town.I10WEndZ;
            for (int i = 0; i <= 22; i++) { float t = i / 22f, e = t * t * (3 - 2 * t); Line.Add(new Vector3(Mathf.Lerp(x0, Mouth.x, t), 0, Mathf.Lerp(z0, Mouth.z, e))); }
            for (float s = 4; s <= Long; s += 4) Line.Add(new Vector3(Mouth.x - s, West.TubeY(s), Mouth.z));
            deck = new Abroad.Deck { Name = "I-10 West", Half = Town.WestTubeHalf }; deck.P.AddRange(Line); deck.Close();
            float a = deck.S[22]; Mtn.AddCut("West tunnel", Line, 11.5f, a, a + Long + 60, Town.WestTubeHalf);
            Town.ValleyClear.Add(Rect.MinMaxRect(-1352, -166, -1254, -92)); Town.ValleyClear.Add(Rect.MinMaxRect(-1306, -192, -1270, -162));      // and the clearing by it where a suit comes down
        }

        /// How far in from the mouth (below zero: still outside).
        public static float In(Vector3 p) => Mouth.x - p.x;
        static bool Along(float x, float z, out float lat, out float y) { lat = y = 0; return deck != null && z < -80 && z > -180 && deck.Over(x, z, out lat, out _, out y, 1); }

        /// On the road in the cut or down in the tunnel.
        public static bool Floor(float x, float z, float fromY, out float y) => Along(x, z, out _, out y) && fromY < y + 7;
        public static bool InTube(float x, float z, out float off) => Along(x, z, out off, out _) && Mouth.x - x > 1;

        /// The tunnel's walls, for cars.
        public static bool Stops(Vector3 here, Vector3 there)
        {
            if (Mouth.x - there.x < 0 || !Along(here.x, here.z, out _, out float y) || here.y > y + 5) return false;
            return Mathf.Abs(there.z - Mouth.z) > Town.WestTubeHalf - 0.5f || Mouth.x - there.x > Long - 3;
        }
    }

    public partial class Town
    {
        /// The road, the tunnel and the signs at the end of I-10.
        void WestLink(Transform holder)
        {
            var mid = new Way { Name = "I-10 West", Half = 5 }; mid.P.AddRange(WestDive.Line); mid.S.Add(0); for (int i = 1; i < mid.P.Count; i++) mid.S.Add(mid.S[i - 1] + FlatLen(mid.P[i] - mid.P[i - 1]));
            foreach (bool back in new[] { false, true }) { var w = Carriage(back ? "I-10 East" : "I-10 West", mid.P, back ? -DiagOff : DiagOff, back); w.OwnPiers = true; w.Id = back ? 7 : 6; DrawWay(holder, w); }
            int m = mouths.Count; float a = mid.S[22]; var shape = new Way { Name = "West tunnel" }; for (int i = 0; i < mid.P.Count; i++) { shape.P.Add(mid.P[i] + Vector3.up * 0.3f); shape.S.Add(mid.S[i]); }
            Tunnel(holder, shape, a, mid.Len + 40, "SANTA MONICA  ·  PACIFIC COAST"); if (mouths.Count > m + 1) mouths.RemoveRange(m + 1, mouths.Count - m - 1);
            Shapes.Box(holder, V(WestDive.Mouth.x - WestDive.Long - 0.6f, WestDive.Line[WestDive.Line.Count - 1].y + 3.5f, WestDive.Mouth.z), V(0.4f, 9, 28), TubeBand, "Tunnel end");
            GroundSign(V(-1262, 0, WestDive.Mouth.z + 34), 90, "I-10 WEST\nSANTA MONICA  ·  LOS ANGELES"); Pins.Add((new Vector2(WestDive.Mouth.x + 6, WestDive.Mouth.z), Shapes.Hex("#C23A2C"), "I-10 West: Santa Monica"));
            Map.Add((Rect.MinMaxRect(-1318, -139, -1250, -99), MapRoad, 4));
        }
    }
}
