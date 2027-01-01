using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace PocketPet
{
    /// A part of the map that comes and goes with you. Far is every big shape, wall and lit window you can
    /// see from a distance; it's built at launch and stays. Near is only what Reach already hides at Range,
    /// so nothing in view changes when it's put up as you come closer or taken down after you leave.
    /// Roads, solids, pins and doors aren't in either: they're data, laid out at launch.
    public class Place
    {
        public string Id;
        public Rect Area;
        public Func<Transform, IEnumerator> Far, Near;
        /// Near is up within this many meters of Area.
        public float Range = 450;
        /// Meshes, textures and materials Near made itself, freed with it. Kit's own meshes needn't be listed.
        public readonly List<UnityEngine.Object> Own = new List<UnityEngine.Object>();

        const float Linger = 100, Hurry = 250, AtOnce = 60;

        Transform far, near;
        readonly Stack<IEnumerator> steps = new Stack<IEnumerator>();
        int filed;

        public bool Up => near != null && steps.Count == 0;

        public float Away(Vector3 p)
        {
            float x = PocketPet.Num.Max(Area.xMin - p.x, 0, p.x - Area.xMax), z = PocketPet.Num.Max(Area.yMin - p.z, 0, p.z - Area.yMax);
            return Mathf.Sqrt(x * x + z * z);
        }

        /// At launch, before the town is sorted by size.
        public void BuildFar(Transform root)
        {
            if (Far == null || far != null) return;
            far = Holder(root, Id);
            steps.Push(Far(far));
            while (Step()) { }
        }

        /// Every frame. Returns true if it used this frame's time.
        public bool Tick(Transform root, Vector3 me)
        {
            if (Near == null) return false;
            float away = Away(me);
            if (near == null)
            {
                if (away > Range || leaving.Exists(l => l.Of == this)) return false;
                near = Holder(root, Id + " near"); filed = 0;
                steps.Push(Near(near));
            }
            else if (away > Range + Linger) { TakeDown(); return true; }
            if (steps.Count == 0) return false;
            var clock = Stopwatch.StartNew();
            double room = away < AtOnce && !Gentle ? double.MaxValue : away < Hurry ? 5 : 2;
            bool more;
            do more = Step(); while (more && clock.Elapsed.TotalMilliseconds < room);
            // Small things stay hidden from afar while the rest goes up.
            for (; filed < near.childCount; filed++) Reach.Sort(near.GetChild(filed), false);
            if (!more) { Reach.Sort(near, false); PerfLog.Did("put up " + Id); }
            return true;
        }

        bool Step()
        {
            if (steps.Count == 0) return false;
            var top = steps.Peek();
            if (!top.MoveNext()) steps.Pop();
            else if (top.Current is IEnumerator inner) steps.Push(inner);
            return steps.Count > 0;
        }

        void TakeDown()
        {
            steps.Clear();
            var all = near.GetComponentsInChildren<Transform>(true);
            leaving.Add(new Leaving { Of = this, All = all, Left = all.Length, Own = Own.ToArray() });
            Own.Clear(); near = null;
            PerfLog.Did("taking down " + Id);
        }

        /// In the air, and for a few seconds after, nothing goes up all in one go: at 230 mph the next place is
        /// always "right here", and putting it up in one frame stops the game.
        public static bool Gentle => Time.time < gentleTill;
        public static void InTheAir() => gentleTill = Time.time + 8;
        static float gentleTill = -1;

        class Leaving { public Place Of; public Transform[] All; public int Left; public UnityEngine.Object[] Own; }
        static readonly List<Leaving> leaving = new List<Leaving>();

        /// What's been left behind goes a few things each frame, the innermost first. Returns true while there's more.
        public static bool Clear()
        {
            if (leaving.Count == 0) return false;
            var l = leaving[0]; var clock = Stopwatch.StartNew();
            for (int n = 0; l.Left > 0 && n < 40 && clock.Elapsed.TotalMilliseconds < 1.5; n++)
            {
                var t = l.All[--l.Left]; if (t == null) continue;
                if (t.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) UnityEngine.Object.Destroy(f.sharedMesh);
                UnityEngine.Object.Destroy(t.gameObject);
            }
            if (l.Left > 0) return true;
            foreach (var o in l.Own) if (o != null) UnityEngine.Object.Destroy(o);
            leaving.RemoveAt(0); PerfLog.Did("took down " + l.Of.Id); return true;
        }

        static Transform Holder(Transform root, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            return t;
        }
    }

    public partial class Town
    {
        /// Add a place in its roads step, where its data is laid out.
        public readonly List<Place> Places = new List<Place>();

        void FarPlaces() { foreach (var p in Places) p.BuildFar(root); }

        /// One place at a time, so two never share a frame.
        public void PlaceTick(Vector3 me) { if (PocketPet.Place.Clear()) return; foreach (var p in Places) if (p.Tick(root, me)) return; }
    }
}
