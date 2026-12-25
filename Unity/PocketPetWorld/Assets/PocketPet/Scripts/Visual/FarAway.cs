using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Stops drawing what is too far off to make out (your house from another city, cars and people streets away).
    /// They go on living there; only the drawing stops.
    public static class FarAway
    {
        class One { public Transform T; public Vector3 Off; public float Far, Fresh; public bool Hidden; }
        static readonly List<One> all = new List<One>();
        static readonly List<Renderer> parts = new List<Renderer>();
        static int next;

        /// off: the middle of it, measured from its own origin.
        public static void Add(Transform t, float far, Vector3 off = default) { if (t != null && !all.Exists(o => o.T == t)) all.Add(new One { T = t, Far = far, Off = off }); }
        /// Is this part of something that comes and goes here?
        public static bool Owns(Transform t) { for (; t != null; t = t.parent) foreach (var o in all) if (o.T == t) return true; return false; }
        public static void Clear() { all.Clear(); next = 0; }

        /// Looks at a few every frame. zoom: 1 normally, more through a scope.
        public static void Tick(Vector3 eye, float zoom)
        {
            for (int n = Mathf.Min(all.Count, 12); n > 0 && all.Count > 0; n--)
            {
                next = (next + 1) % all.Count; var o = all[next];
                if (o.T == null) { all.RemoveAt(next); continue; }
                float d = (o.T.position + o.Off - eye).magnitude / zoom;
                bool hide = d > (o.Hidden ? o.Far * 0.94f : o.Far);
                // Hidden things get looked over again now and then, in case something was added to them.
                if (hide == o.Hidden && (!hide || Time.unscaledTime < o.Fresh)) continue;
                o.Hidden = hide; o.Fresh = Time.unscaledTime + 6;
                o.T.GetComponentsInChildren(true, parts);
                foreach (var r in parts) if (r.forceRenderingOff != hide) r.forceRenderingOff = hide;
                parts.Clear();
            }
        }
    }
}
