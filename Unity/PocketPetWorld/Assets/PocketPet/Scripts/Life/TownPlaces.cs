using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A place that can be built and taken down on its own (the growth plan's load-by-place).
    /// Far: every big shape, wall and lit window seen from a distance; it stays loaded.
    /// Near: only what Reach.cs already hides at a distance, so the view doesn't change when it goes.
    /// Nothing outside Near may keep a reference to anything inside it. Roads, solids, pins, doors and
    /// parking are laid as data at launch and never depend on Near. Both steppers yield about every
    /// 2 ms of work; Near builds the same thing every time (fixed seeds, no adding to shared lists).
    public class Place
    {
        public string Id;
        public Rect Area;
        public Func<Transform, IEnumerator> Far, Near;
        public Transform FarRoot, NearRoot;
        /// Meshes, textures and materials made for this place that aren't Kit meshes (Kit meshes are found by Kit.KitMesh).
        public readonly List<UnityEngine.Object> Owned = new List<UnityEngine.Object>();
    }

    public partial class Town
    {
        public readonly List<Place> Places = new List<Place>();

        /// Until the loader runs them a piece per frame, every place is built at launch, far then near.
        void BuildPlaces()
        {
            foreach (var p in Places)
            {
                p.FarRoot = new GameObject(p.Id + " (far)").transform; p.FarRoot.SetParent(root, false);
                p.NearRoot = new GameObject(p.Id + " (near)").transform; p.NearRoot.SetParent(root, false);
                Drain(p.Far?.Invoke(p.FarRoot));
                Drain(p.Near?.Invoke(p.NearRoot));
            }
        }

        static void Drain(IEnumerator e)
        {
            if (e == null) return;
            var stack = new Stack<IEnumerator>(); stack.Push(e);
            while (stack.Count > 0)
            {
                var top = stack.Peek();
                if (!top.MoveNext()) { stack.Pop(); continue; }
                if (top.Current is IEnumerator inner) stack.Push(inner);
            }
        }

        /// For the steppers: true once about 2 ms have gone by since the last yield (then reset the clock).
        static float placeClock;
        static bool PlaceBreak()
        {
            float now = Time.realtimeSinceStartup;
            if (now - placeClock < 0.002f) return false;
            placeClock = now; return true;
        }
    }
}
