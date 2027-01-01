using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The ferry that really goes somewhere: the same white boat as in Stockholm, with an opening in the rail on both decks, so
    /// that her gangway fits a low quay and a high one. Where she sails is LifeSeaTrip.cs.
    public partial class Town
    {
        public class SeaBoat
        {
            public Vessel V; public Transform G; internal object Stop; internal Transform Plank, Low, High;
            internal readonly List<Vessel.Floor> Floors = new List<Vessel.Floor>(); internal readonly List<Vessel.Block> Bars = new List<Vessel.Block>(), Rails = new List<Vessel.Block>();
            /// Tied up with the gangway out.
            public bool Tied => Plank != null;
            /// Are you properly on board, not on the gangway?
            public bool Holds(Vector3 p) => Vessel.Here == V && Mathf.Abs(V.Local(p).x) < 2.6f;
            /// She and everything fixed to her goes there. Who walks about on her is moved by whoever calls this.
            public void Move(Vector3 at, float yaw) { V.Move(at, yaw); G.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); }
        }
        public const float SeaGap = 4.1f;

        public static SeaBoat MoorSea(Transform root, string name, Vector3 at, float yaw, float shore)
        {
            var v = new Vessel("sea" + name, name, at, yaw, shore); var s = Moor(root, v, y => FerryShell(y, 1, SeaGap, name, true), y => FerryDeck(y, 1, SeaGap, true), y => FerryRooms(y, 2, true), 30); var b = new SeaBoat { V = v, G = s.G, Stop = s };
            foreach (bool up in new[] { false, true })
            {
                var t = new GameObject(up ? "Upper bar" : "Lower bar").transform; t.SetParent(s.G, false); float x = up ? 2.79f : FerHalf(FerGate) - 0.1f, h = up ? FerB : FerA; var k = new Kit(); foreach (float r in new[] { 0.35f, 0.7f, 1.05f }) k.Tube(Pt("#C4392E", 0.4f), new Vector3(x, h + r, FerGate - 0.6f), new Vector3(x, h + r, FerGate + 0.6f), 0.022f, 6); k.Build(t, "Bar", false, true); if (up) b.High = t; else b.Low = t;
                b.Bars.Add(new Vessel.Block { R = Rect.MinMaxRect(x - 0.02f, FerGate - 0.62f, x + 0.02f, FerGate + 0.62f), Y0 = h, Y1 = h + 1.05f });
            }
            v.Blocks.AddRange(b.Bars); Tie(b, shore); return b;
        }

        /// The gangway goes out, to the deck that's nearest the quay's own height.
        public static void Tie(SeaBoat b, float shore)
        {
            Untie(b); var v = b.V; v.Shore = shore; float high = shore - v.Origin.y; bool up = Mathf.Abs(high - FerB) < Mathf.Abs(high - FerA); int floors = v.Floors.Count, blocks = v.Blocks.Count; b.Plank = new GameObject("Gangway").transform; b.Plank.SetParent(b.G, false);
            var y = new ShipYard((ShipStop)b.Stop, b.Plank); y.Gangway(SeaGap + 1, high, 2.72f, up ? FerB : FerA, FerGate); y.K.Build(b.Plank, "Gangway", true, true); for (int i = floors; i < v.Floors.Count; i++) b.Floors.Add(v.Floors[i]); for (int i = blocks; i < v.Blocks.Count; i++) b.Rails.Add(v.Blocks[i]);
            v.Blocks.Remove(b.Bars[up ? 1 : 0]); (up ? b.High : b.Low).gameObject.SetActive(false); v.Ready();
        }
        /// And in again, with the bar down behind it.
        public static void Untie(SeaBoat b)
        {
            if (b.Plank == null) return; var v = b.V; TakeIn(b.Plank.gameObject); b.Plank = null; foreach (var f in b.Floors) v.Floors.Remove(f); foreach (var r in b.Rails) v.Blocks.Remove(r); foreach (var r in b.Bars) if (!v.Blocks.Contains(r)) v.Blocks.Add(r); b.Floors.Clear(); b.Rails.Clear(); v.Gates.Clear(); b.Low.gameObject.SetActive(true); b.High.gameObject.SetActive(true); v.Ready();
        }
        /// Where the gangway leads, for looking at: AboardSpot puts you there.
        public static Vector3 AboardAim(SeaBoat b) => b.V.World(0, 0, FerGate);
        public static Vector3 AboardSpot(SeaBoat b) => b.V.Board(new Vector2(0, FerGate), FerA);
    }
}
