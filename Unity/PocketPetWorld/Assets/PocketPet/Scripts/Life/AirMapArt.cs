using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// A sheet you draw on with lines, discs and slices, all with soft edges. The airline's map, wheel and dials are made of these.
    public class AirSheet : MaskableGraphic
    {
        public Action<AirSheet> Draw; VertexHelper vh; int n; public int Count => n;

        protected override void OnPopulateMesh(VertexHelper v) { v.Clear(); vh = v; n = 0; Draw?.Invoke(this); vh = null; }
        public static AirSheet Make(string name, Transform parent, Action<AirSheet> draw, bool touch = false)
        {
            var r = Ui.Rect(name, parent); r.pivot = Vector2.zero; Ui.Stretch(r); var s = r.gameObject.AddComponent<AirSheet>(); s.raycastTarget = touch; s.Draw = draw; return s;
        }

        int V(Vector2 p, Color32 c) { vh.AddVert(p, c, Vector2.zero); return n++; }
        static Color32 Clear(Color32 c) { c.a = 0; return c; }

        /// A line through points. Soft on both sides.
        public void Line(IList<Vector2> p, float half, Color color, bool closed = false)
        {
            int m = p.Count; if (m < 2 || n + m * 4 > 64000) return; Color32 c = color, o = Clear(c); int first = n; const float soft = 1.3f;
            for (int i = 0; i < m; i++)
            {
                var a = p[i > 0 ? i - 1 : closed ? m - 1 : 0]; var b = p[i < m - 1 ? i + 1 : closed ? 0 : m - 1]; var d = b - a; var side = d.sqrMagnitude > 1e-8f ? new Vector2(-d.y, d.x).normalized : Vector2.up;
                V(p[i] - side * (half + soft), o); V(p[i] - side * half, c); V(p[i] + side * half, c); V(p[i] + side * (half + soft), o);
            }
            for (int i = 0; i < (closed ? m : m - 1); i++) { int a = first + i * 4, b = first + (i + 1) % m * 4; for (int k = 0; k < 3; k++) { vh.AddTriangle(a + k, a + k + 1, b + k + 1); vh.AddTriangle(a + k, b + k + 1, b + k); } }
        }
        readonly Vector2[] two = new Vector2[2];
        public void Line(Vector2 a, Vector2 b, float half, Color c) { two[0] = a; two[1] = b; Line(two, half, c); }

        public void Disc(Vector2 at, float r, Color color, Color? edge = null)
        {
            int m = Mathf.Clamp((int)(r * 0.8f) + 10, 12, 96); Color32 c = color, e = edge ?? color, o = Clear(e); int mid = V(at, c); int first = n; for (int i = 0; i < m; i++) { float a = i * Mathf.PI * 2 / m; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); V(at + d * r, e); V(at + d * (r + 1.3f), o); }
            for (int i = 0; i < m; i++) { int a = first + i * 2, b = first + (i + 1) % m * 2; vh.AddTriangle(mid, a, b); vh.AddTriangle(a, a + 1, b + 1); vh.AddTriangle(a, b + 1, b); }
        }

        /// A slice of a ring. Degrees run clockwise from the top, like a clock.
        public void Slice(Vector2 at, float r0, float r1, float from, float span, Color color, Color? outer = null)
        {
            if (span <= 0) return; int m = Mathf.Max(2, Mathf.CeilToInt(span / 3)); Color32 c = color, e = outer ?? color; int first = n; for (int i = 0; i <= m; i++) { float a = (from + span * i / m) * Mathf.Deg2Rad; var d = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); V(at + d * (r0 - 1.3f), Clear(c)); V(at + d * r0, c); V(at + d * r1, e); V(at + d * (r1 + 1.3f), Clear(e)); }
            for (int i = 0; i < m; i++) { int a = first + i * 4, b = a + 4; for (int k = 0; k < 3; k++) { vh.AddTriangle(a + k, a + k + 1, b + k + 1); vh.AddTriangle(a + k, b + k + 1, b + k); } }
        }

        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 ca, Color32 cb, Color32 cc, Color32 cd) { int f = n; V(a, ca); V(b, cb); V(c, cc); V(d, cd); vh.AddTriangle(f, f + 1, f + 2); vh.AddTriangle(f, f + 2, f + 3); }
        public void Box(Vector2 at, Vector2 size, float turn, Color c) { float a = turn * Mathf.Deg2Rad; Vector2 u = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * size.x / 2, w = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * size.y / 2; Quad(at - u - w, at - u + w, at + u + w, at + u - w, c, c, c, c); }
        public void Mesh(Vector2[] v, int[] t, Func<Vector2, Vector2> to, Func<Vector2, Color32> tint) { int f = n; foreach (var p in v) V(to(p), tint(p)); for (int i = 0; i + 2 < t.Length; i += 3) vh.AddTriangle(f + t[i], f + t[i + 1], f + t[i + 2]); }

        /// A little plane seen from above, nose toward `dir`.
        public void Plane(Vector2 at, Vector2 dir, float size, Color body, Color under)
        {
            dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.up; var side = new Vector2(dir.y, -dir.x);
            for (int pass = 0; pass < 2; pass++) { float s = size * (pass == 0 ? 1.28f : 1); var c = pass == 0 ? under : body; Vector2 P(float x, float y) => at + side * x * s + dir * y * s; Quad(P(-0.09f, -0.62f), P(-0.11f, 0.45f), P(0.11f, 0.45f), P(0.09f, -0.62f), c, c, c, c); Quad(P(-0.11f, 0.45f), P(-0.02f, 0.72f), P(0.02f, 0.72f), P(0.11f, 0.45f), c, c, c, c); foreach (int e in new[] { -1, 1 }) { Quad(P(0, 0.26f), P(e * 0.72f, -0.18f), P(e * 0.72f, -0.32f), P(0, -0.10f), c, c, c, c); Quad(P(0, -0.42f), P(e * 0.27f, -0.60f), P(e * 0.27f, -0.70f), P(0, -0.60f), c, c, c, c); } }
        }
    }

    /// A finger on something: where it goes down, where it moves and where it lets go, measured on `On`.
    public class AirGrab : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform On; public Action<Vector2> Down, Move, Up; int finger = int.MinValue;
        Vector2 At(PointerEventData e) { RectTransformUtility.ScreenPointToLocalPointInRectangle(On != null ? On : (RectTransform)transform, e.position, e.pressEventCamera, out var p); return p; }
        public void OnPointerDown(PointerEventData e) { if (finger != int.MinValue) return; finger = e.pointerId; Down?.Invoke(At(e)); }
        public void OnDrag(PointerEventData e) { if (e.pointerId == finger) Move?.Invoke(At(e)); }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId != finger) return; finger = int.MinValue; Up?.Invoke(At(e)); }
        void OnDisable() => finger = int.MinValue;
    }

    /// Runs something every frame for as long as the page it sits on is open.
    public class AirEach : MonoBehaviour { public Action Tick; void Update() => Tick?.Invoke(); }
}
