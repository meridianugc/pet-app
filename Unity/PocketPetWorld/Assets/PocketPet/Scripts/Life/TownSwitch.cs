using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace PocketPet
{
    /// Things switched on and off by distance, a few at a time. A city block, a patch of street or a row of shops is
    /// dozens of things; switching them all in one frame held the picture up for as long as 0.15 s while driving.
    /// Now a group's things come on one after the other, a millisecond or so a frame, 200 m ahead of you. When the
    /// camera jumps somewhere else, everything there is switched at once, before you see it.
    public partial class Town
    {
        class Turn
        {
            public GameObject Go, Far; public bool On;      // Far: the simple version that steps aside once this one is all there
            public readonly List<GameObject> Kids = new List<GameObject>();     // the ones that are on when the group is
            public int At;                                                      // how many of them are on now
        }
        readonly List<Turn> turns = new List<Turn>();
        readonly Dictionary<GameObject, Turn> turning = new Dictionary<GameObject, Turn>();
        readonly Stopwatch turnClock = new Stopwatch();
        Vector3 lodAt = new Vector3(1e6f, 0, 0);
        bool jumped;        // the camera is somewhere else than a moment ago: no time to lose

        /// Wants a group on or off.
        void Want(GameObject go, bool on)
        {
            if (go == null) return;
            if (turning.TryGetValue(go, out var t)) { t.On = on; return; }
            if (go.activeSelf == on) return;
            t = new Turn { Go = go, On = on };
            foreach (Transform k in go.transform) if (k.gameObject.activeSelf) t.Kids.Add(k.gameObject);
            if (on)
            {
                foreach (var k in t.Kids) k.SetActive(false);       // costs next to nothing under something that's off
                go.SetActive(true);
            }
            else t.At = t.Kids.Count;
            turns.Add(t); turning[go] = t;
        }

        /// The full version of a place in, its simple one out, or the other way round. The simple one goes last and comes
        /// back first, so there's never a hole.
        void SwapNear(GameObject near, GameObject far, bool show)
        {
            if (!show && far != null && !far.activeSelf) far.SetActive(true);
            Want(near, show);
            if (turning.TryGetValue(near, out var t)) { t.Far = far; if (jumped) TurnAll(); }
            else if (show && far != null && far.activeSelf) far.SetActive(false);
        }

        /// One thing more. True when the group is where it should be.
        static bool Step(Turn t)
        {
            if (t.Go == null) return true;
            if (t.On)
            {
                if (t.At < t.Kids.Count) { var k = t.Kids[t.At++]; if (k != null) k.SetActive(true); }
                return t.At >= t.Kids.Count;
            }
            if (t.At > 0) { var k = t.Kids[--t.At]; if (k != null) k.SetActive(false); }
            if (t.At > 0) return false;
            t.Go.SetActive(false);
            foreach (var k in t.Kids) if (k != null) k.SetActive(true);     // so whoever switches the whole group on gets all of it
            return true;
        }

        /// Every frame: carries on with what's being switched and put up, for a millisecond and a half.
        public void TurnTick()
        {
            if (turns.Count == 0 && prep == null) return;
            turnClock.Restart();
            while (turnClock.Elapsed.TotalMilliseconds < 1.5)
            {
                if (turns.Count > 0) TurnOne();
                else if (prep != null) { if (PrepOne(prep)) prep = null; }
                else return;
            }
        }

        void TurnOne()
        {
            var t = turns[0];
            if (!Step(t)) return;
            turns.RemoveAt(0); if (!ReferenceEquals(t.Go, null)) turning.Remove(t.Go);
            if (t.Go != null && t.On && t.Far != null) t.Far.SetActive(false);
        }

        void TurnAll() { while (turns.Count > 0) TurnOne(); }

        // ---------- Street patches ----------

        /// The trees and lamps of a patch go up a few at a time while it's still off, before you're near enough for it.
        class Prep
        {
            public Transform Patch; public Vector2Int Key; public Transform Lamps;
            public List<(Vector3 at, float w, float h, int seed)> Trees; public List<(Vector3 at, Vector3 toRoad)> Spots;
            public int Tree, Spot; public bool Sorted;
        }
        Prep prep;
        const int LampsTogether = 3;

        static Vector2Int Cell(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x / StreetCell), Mathf.FloorToInt(p.z / StreetCell));
        bool Bare(Vector3 c) { var key = Cell(c); return plants.ContainsKey(key) || lampSpots.ContainsKey(key); }

        Prep Begin(GameObject patch, Vector3 c)
        {
            var p = new Prep { Patch = patch.transform, Key = Cell(c) };
            plants.TryGetValue(p.Key, out p.Trees); lampSpots.TryGetValue(p.Key, out p.Spots);
            return p;
        }

        /// One tree or one lamp. True when the patch has all of its own.
        bool PrepOne(Prep p)
        {
            if (p.Trees != null && p.Tree < p.Trees.Count)
            {
                var (at, w, h, seed) = p.Trees[p.Tree++];
                Catalog.Spawn(p.Patch, new[] { StreetTrees[seed % 5], "tree-large" }, at, seed * 37 % 360, V(w, h, w), true, "Street tree");
                return false;
            }
            if (!p.Sorted) { p.Sorted = true; Reach.Sort(p.Patch); return false; }      // before the lamps, which have a layer of their own
            if (p.Spots != null && p.Spot < p.Spots.Count)
            {
                if (p.Lamps == null) { p.Lamps = new GameObject("City lamps").transform; p.Lamps.SetParent(p.Patch, false); }
                var (at, toRoad) = p.Spots[p.Spot++];
                PocketPet.Pole.Stand(p.Lamps, "city", at, Quaternion.LookRotation(toRoad), 7.2f, Vector3.forward, LampGlows, CityLamp, null, false);
                if (p.Spot % LampsTogether == 0 || p.Spot == p.Spots.Count) { Sightline.Add(p.Lamps.gameObject); p.Lamps = null; }      // not drawn while buildings hide them
                return false;
            }
            plants.Remove(p.Key); lampSpots.Remove(p.Key);
            if (Horizon.Off) fromAbove.Add(p);
            return true;
        }

        /// Patches that only went up because you flew over them. Back on the ground they come down again, one a frame, unless you're near.
        readonly List<Prep> fromAbove = new List<Prep>(); bool swept = true;
        void TakeDownPatch(Vector3 cam)
        {
            for (int i = fromAbove.Count - 1; i >= 0; i--)
            {
                var p = fromAbove[i]; if (p.Patch == null) { fromAbove.RemoveAt(i); continue; }
                var c = new Vector3((p.Key.x + 0.5f) * StreetCell, 0, (p.Key.y + 0.5f) * StreetCell);
                if (Mathf.Max(Mathf.Abs(c.x - cam.x), Mathf.Abs(c.z - cam.z)) < StreetShown + 200 || p.Patch.gameObject.activeSelf || turning.ContainsKey(p.Patch.gameObject)) continue;
                for (int k = p.Patch.childCount - 1; k >= 0; k--) { var t = p.Patch.GetChild(k); if (t.name == "Street tree" || t.name == "City lamps") Object.Destroy(t.gameObject); }
                if (p.Trees != null) plants[p.Key] = p.Trees; if (p.Spots != null) lampSpots[p.Key] = p.Spots;
                fromAbove.RemoveAt(i); swept = false; return;
            }
            if (!swept) { swept = true; Sightline.Forget(); }
        }

        void PatchesLod(Vector3 cam)
        {
            const float Ahead = 70;
            if (!Horizon.Off && (fromAbove.Count > 0 || !swept)) TakeDownPatch(cam);
            float best = 1e9f; GameObject next = null; Vector3 at = default;
            foreach (var (go, c) in streetPatches)
            {
                float d = Mathf.Max(Mathf.Abs(c.x - cam.x), Mathf.Abs(c.z - cam.z));
                bool on = d < StreetShown;
                if (d < StreetShown + Ahead && Bare(c))
                {
                    if (on && jumped) { var p = prep != null && prep.Patch == go.transform ? prep : Begin(go, c); while (!PrepOne(p)) { } if (p == prep) prep = null; }
                    else { if (d < best) { best = d; next = go; at = c; } continue; }
                }
                Want(go, on);
            }
            if (prep == null && next != null) prep = Begin(next, at);
        }
    }
}
