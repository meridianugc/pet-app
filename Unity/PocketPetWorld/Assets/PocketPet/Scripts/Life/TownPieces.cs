using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Pieces of a big land, put up around you a few milliseconds at a time and taken down behind you.
    /// A parcel is made with the same makers as the towns at home (shops, hotels, beach things): while its steps run,
    /// what they put in the town goes to the parcel instead. It's made around zero, out of sight, and moved to its
    /// place when it's whole.
    public partial class Town
    {
        public class Parcel
        {
            public Basement Ramp;                           // the garage it is, if it's one
            public string Name; public Rect Box;            // where it stands in the world
            public float Up = 420, First;                   // how near you have to be, and what goes up earlier (metres it counts as nearer)
            public float Lo = -4, Hi = 1e6f;                // its walls stand between these heights above its zero
            public Parcel AllHigh(bool on) { if (on) Hi = 1e5f; return this; }
            public System.Func<Town, IEnumerator> Make;
            public Vector3 At; public float Yaw;            // where its zero stands
            public readonly List<(string text, Vector3 at, float yaw, string hex, float w, float h)> Signs = new List<(string, Vector3, float, string, float, float)>();
            public List<(Rect, float)> Cuts;                 // the ramps that go down through it (WestRamps.cs)
            public System.Action<Parcel, bool> Shown;         // called when it's up and when it comes down

            public Transform Root, Hold; public IEnumerator Steps; public bool Ready, Filed; public int Made;
            public readonly List<Rect> Solids = new List<Rect>(), Parking = new List<Rect>();
            public readonly List<Rect> Firm = new List<Rect>();      // solid however small: the piers of a garage and its doors
            public readonly List<(Rect foot, float top)> Roofs = new List<(Rect, float)>();
            public readonly List<(Rect area, Color color, int layer)> Map = new List<(Rect, Color, int)>();
            public readonly List<(Vector2 at, Color color, string label)> Pins = new List<(Vector2, Color, string)>();
            internal readonly List<object> Fronts = new List<object>(); internal readonly List<Seat> Seats = new List<Seat>();
            public readonly List<(GameObject near, GameObject far, Vector3 at, float within)> Swaps = new List<(GameObject, GameObject, Vector3, float)>();
            public readonly List<System.Action<float>> Ticks = new List<System.Action<float>>();

            public Quaternion Turn => Quaternion.Euler(0, Yaw, 0);
            public Vector3 W(Vector3 p) => At + Turn * p;
            public Rect W(Rect r)
            {
                var a = W(new Vector3(r.xMin, 0, r.yMin)); var b = W(new Vector3(r.xMax, 0, r.yMax));
                return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
            }
            public float Far(Vector3 p) { float dx = PocketPet.Num.Max(Box.xMin - p.x, p.x - Box.xMax, 0), dz = PocketPet.Num.Max(Box.yMin - p.z, p.z - Box.yMax, 0); return Mathf.Sqrt(dx * dx + dz * dz); }
        }

        Parcel parcel;      // the one being made right now

        struct Kept { public Transform Root, Hold; public List<Rect> Solids, Parking; public List<(Rect, float)> Roofs; public List<(Rect, Color, int)> Map; public List<(Vector2, Color, string)> Pins; public Parcel Parcel; }

        Kept Into(Parcel s)
        {
            var k = new Kept { Root = root, Solids = Solids, Parking = Parking, Roofs = Roofs, Map = Map, Pins = Pins, Parcel = parcel };
            Kit.Elsewhere = true; Kit.Cuts = s.Cuts; root = s.Hold != null ? s.Hold : s.Root; Solids = s.Solids; Parking = s.Parking; Roofs = s.Roofs; Map = s.Map; Pins = s.Pins; parcel = s;
            return k;
        }

        void Back(Kept k) { root = k.Root; Solids = k.Solids; Parking = k.Parking; Roofs = k.Roofs; Map = k.Map; Pins = k.Pins; parcel = k.Parcel; Kit.Elsewhere = parcel != null; Kit.Cuts = parcel?.Cuts; }

        /// A little more of a parcel. True when it's up.
        public bool ParcelStep(Parcel s)
        {
            if (s.Ready) return true; Pace.Begin();
            if (s.Root == null)
            {
                s.Root = new GameObject(s.Name).transform; s.Root.gameObject.SetActive(false); s.Made = 0; s.Cuts = CutsIn(s);
                s.Solids.Clear(); s.Firm.Clear(); s.Parking.Clear(); s.Roofs.Clear(); s.Map.Clear(); s.Pins.Clear(); s.Fronts.Clear(); s.Swaps.Clear(); s.Ticks.Clear(); s.Seats.Clear();
            }
            if (s.Made == 0)
            {
            var was = Into(s); bool more; seating = s.Seats;
            // Made with the parcel already in place, so what it asks for as its parent is the parcel, not the town.
            try { s.Steps ??= InTurn(s.Make(this)); more = s.Steps.MoveNext(); } finally { Back(was); seating = null; }
            if (more) return false;
            s.Steps = null; s.Made = 1; if (Pace.Long) return false;
            }
            // Whole: sorted by size, then shown, each in a frame of its own if need be.
            if (s.Made == 1) { Reach.Sort(s.Root, false); s.Made = 2; if (Pace.Long) return false; }
            s.Root.SetPositionAndRotation(s.At, s.Turn);
            foreach (CityFronts f in s.Fronts) { f.Area = s.W(f.Area); cityFronts.Add(f); }
            s.Ready = true; s.Root.gameObject.SetActive(true); Meadow.Learn(s.Root, true); s.Shown?.Invoke(s, true);
            return true;
        }

        /// Steps inside steps, one at a time.
        public static IEnumerator StepTop;      // the routine that ran last (tests)
        static IEnumerator InTurn(IEnumerator e)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(e);
            while (stack.Count > 0) { var top = StepTop = stack.Peek(); if (!top.MoveNext()) { stack.Pop(); continue; } if (top.Current is IEnumerator inner) stack.Push(inner); else yield return null; }
        }

        public void ParcelDown(Parcel s)
        {
            if (s.Root == null) return;
            if (s.Ready) s.Shown?.Invoke(s, false);
            // The shops leave first: every copy of a shop shares its shapes, so they must not be freed with this piece.
            foreach (CityFronts f in s.Fronts) { if (f.Near != null) f.Near.transform.SetParent(null, false); if (f.Near != null || f.Putting != null) TakeIn(f); cityFronts.Remove(f); if (frontNext == f) frontNext = null; }
            foreach (var m in s.Root.GetComponentsInChildren<MeshFilter>(true)) if (m.sharedMesh != null && m.sharedMesh.name == Kit.KitMesh) Destroy(m.sharedMesh);
            Destroy(s.Root.gameObject);
            s.Root = null; s.Hold = null; s.Steps = null; s.Ready = false; s.Fronts.Clear(); s.Swaps.Clear(); s.Ticks.Clear();
        }

        /// Everything about the shops of a parcel is made around zero too, and moved to its place once it's whole.
        void Attach(CityFronts f) { if (f.Frame != null && f.Near != null && f.Near.transform.parent == null) { f.Near.transform.SetParent(f.Frame.Root, false); f.Near.transform.localPosition = f.Shift; } }

        IEnumerator CloseFrontsSteps(CityFronts f, Kit shell, Kit lit, string name)
        {
            var steps = shell.BuildSteps(root, name, true, true); while (steps.MoveNext()) yield return null;
            var go = shell.Built; steps = f.FarKit.BuildSteps(go.transform, "Shop windows from afar", false, true); while (steps.MoveNext()) yield return null; f.Far = f.FarKit.Built; yield return null;
            steps = f.Glow.BuildSteps(go.transform, "Window light", false, true); while (steps.MoveNext()) yield return null; foreach (var r in f.Glow.Built.GetComponentsInChildren<Renderer>()) { r.receiveShadows = false; r.enabled = false; r.gameObject.layer = 22; LampGlows.Add(r); }
            if (lit == null) yield break;
            yield return null; steps = lit.BuildSteps(go.transform, name + " lights", false, true); while (steps.MoveNext()) yield return null;
            foreach (var r in lit.Built.GetComponentsInChildren<Renderer>()) { r.receiveShadows = false; r.enabled = false; LampGlows.Add(r); }
        }
    }
}
