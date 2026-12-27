using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The top of your house: a ceiling with lights and trim in every room, and a shingle roof over it. It's there
    /// whenever you see the house the way a person does. From high up, or behind you indoors, it lifts off so you
    /// can look into the rooms.
    public partial class Home
    {
        const float CeilingY = WallHeight - 0.005f, Eave = WallHeight + 0.06f, Overhang = 0.55f, RoofPitch = 0.55f;

        Transform roof, fixtures;
        bool roofed;
        int fixturesFor;
        readonly List<Mesh> roofMeshes = new List<Mesh>();

        class Sheet
        {
            public readonly List<Vector3> P = new List<Vector3>(); public readonly List<Vector2> Uv = new List<Vector2>(); public readonly List<int> T = new List<int>();
            /// Corners clockwise as seen from the side that shows.
            public void Face(Vector3 along, params Vector3[] c)
            {
                int n = P.Count; var normal = Vector3.Cross(c[1] - c[0], c[2] - c[0]).normalized; var down = Vector3.Cross(normal, along).normalized;
                foreach (var p in c) { P.Add(p); Uv.Add(new Vector2(Vector3.Dot(p, along), Vector3.Dot(p, down)) * 0.5f); }
                for (int i = 2; i < c.Length; i++) { T.Add(n); T.Add(n + i - 1); T.Add(n + i); }
            }
        }

        void Put(Sheet s, string name, Material m)
        {
            var mesh = new Mesh { name = name }; mesh.SetVertices(s.P); mesh.SetUVs(0, s.Uv); mesh.SetTriangles(s.T, 0); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            MeshPack.Finish(mesh); roofMeshes.Add(mesh);
            var go = new GameObject(name); go.transform.SetParent(roof, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void BuildRoof()
        {
            if (roof != null) Destroy(roof.gameObject);
            foreach (var m in roofMeshes) if (m != null) Destroy(m);
            roofMeshes.Clear();
            roof = Child("Roof"); if (fixtures == null) fixtures = Child("Ceiling lights");
            var shingles = new Sheet(); var under = new Sheet(); var ceiling = new Sheet();
            Hip(shingles, under, new Rect(0, 0, 14, 10));
            Lid(ceiling, new Rect(0, 0, 14, 10));
            for (int i = 5; i < rooms.Count; i++) { var a = rooms[i].Area; var r = new Rect(a.xMin, a.yMin, a.width, a.height); Hip(shingles, under, r); Lid(ceiling, r); }
            Put(shingles, "Shingles", Surf.Get("shingle", "#5A5551"));
            Put(under, "Soffit", Trim);
            Put(ceiling, "Ceiling", Look.Paint("#F6F3EC"));
            // Crown trim where the walls meet the ceiling, and a light in the middle of every room.
            foreach (var room in rooms)
            {
                var a = room.Area; float x0 = a.xMin + 0.09f, x1 = a.xMax - 0.09f, z0 = a.yMin + 0.09f, z1 = a.yMax - 0.09f, y = CeilingY - 0.04f;
                foreach (var z in new[] { z0, z1 }) Quiet(Shapes.RoundedBox(roof, V((x0 + x1) / 2, y, z), V(x1 - x0, 0.08f, 0.05f), Trim, "Crown", false, 0.01f));
                foreach (var x in new[] { x0, x1 }) Quiet(Shapes.RoundedBox(roof, V(x, y, (z0 + z1) / 2), V(0.05f, 0.08f, z1 - z0), Trim, "Crown", false, 0.01f));
            }
            for (; fixturesFor < rooms.Count; fixturesFor++)
            {
                var c = rooms[fixturesFor].Area.center;
                Quiet(Shapes.Cylinder(fixtures, V(c.x, CeilingY - 0.02f, c.y), V(0.42f, 0.02f, 0.42f), Shapes.Mat(Shapes.Hex("#C9B27C"), 0.8f), "Rim"));
                Quiet(Shapes.Cylinder(fixtures, V(c.x, CeilingY - 0.055f, c.y), V(0.36f, 0.025f, 0.36f), Shapes.Mat(Shapes.Hex("#FFF6E4"), 0.5f), "Shade"));
            }
            // A gutter along the eaves of the main house.
            var gutter = Shapes.Mat(Shapes.Hex("#EDEAE3"), 0.5f);
            foreach (var z in new[] { -Overhang, 10 + Overhang }) Quiet(Shapes.RoundedBox(roof, V(7, Eave, z), V(14 + Overhang * 2 + 0.1f, 0.13f, 0.12f), gutter, "Gutter", false, 0.03f));
            foreach (var x in new[] { -Overhang, 14 + Overhang }) Quiet(Shapes.RoundedBox(roof, V(x, Eave, 5), V(0.12f, 0.13f, 10 + Overhang * 2 + 0.1f), gutter, "Gutter", false, 0.03f));
            var ridge = Surf.Get("shingle", "#5A5551");
            Quiet(Shapes.RoundedBox(roof, V(7, Eave + (5 + Overhang) * RoofPitch - 0.02f, 5), V(4.1f, 0.06f, 0.24f), ridge, "Ridge", false, 0.03f));
            roof.gameObject.SetActive(roofed); fixtures.gameObject.SetActive(roofed);
        }

        static void Quiet(GameObject go) { foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

        static void Lid(Sheet s, Rect r) => s.Face(Vector3.right, V(r.xMin, CeilingY, r.yMin), V(r.xMax, CeilingY, r.yMin), V(r.xMax, CeilingY, r.yMax), V(r.xMin, CeilingY, r.yMax));

        static void Hip(Sheet s, Sheet under, Rect r)
        {
            float x0 = r.xMin - Overhang, x1 = r.xMax + Overhang, z0 = r.yMin - Overhang, z1 = r.yMax + Overhang, y = Eave, half = Mathf.Min(x1 - x0, z1 - z0) / 2, top = y + half * RoofPitch;
            Vector3 a = V(x0, y, z0), b = V(x1, y, z0), c = V(x1, y, z1), d = V(x0, y, z1);
            bool wide = x1 - x0 >= z1 - z0;
            var p = wide ? V(x0 + half, top, (z0 + z1) / 2) : V((x0 + x1) / 2, top, z0 + half); var q = wide ? V(x1 - half, top, (z0 + z1) / 2) : V((x0 + x1) / 2, top, z1 - half);
            if (wide)
            {
                s.Face(Vector3.right, a, p, q, b); s.Face(Vector3.left, c, q, p, d);
                s.Face(Vector3.forward, b, q, c); s.Face(Vector3.back, d, p, a);
            }
            else
            {
                s.Face(Vector3.right, a, p, b); s.Face(Vector3.left, c, q, d);
                s.Face(Vector3.forward, b, p, q, c); s.Face(Vector3.back, d, q, p, a);
            }
            under.Face(Vector3.right, V(x0, y - 0.02f, z0), V(x1, y - 0.02f, z0), V(x1, y - 0.02f, z1), V(x0, y - 0.02f, z1));
        }

        void RoofOverTick()
        {
            var me = Avatar.Player; bool inside = me != null && me.gameObject.activeInHierarchy && IsInside(me.position);
            bool on = !AllWallsDown && (Rooftops.Aloft || CameraRig.EyeCam != null || !inside && cam.transform.forward.y > -0.45f && !IsInside(cam.transform.position));
            if (on == roofed || roof == null) return;
            roofed = on; roof.gameObject.SetActive(on); fixtures.gameObject.SetActive(on);
        }
    }
}
