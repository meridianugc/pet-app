using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Small helpers to build soft, toy-like objects from simple shapes and to
    /// make materials from the template materials the build script saves in Resources.
    public static class Shapes
    {
        static Material litTemplate;
        static Material glowTemplate;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        static Material LitTemplate
        {
            get
            {
                if (litTemplate == null) litTemplate = Resources.Load<Material>("PocketPet/Lit");
                if (litTemplate == null) litTemplate = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                return litTemplate;
            }
        }

        static Material GlowTemplate
        {
            get
            {
                if (glowTemplate == null) glowTemplate = Resources.Load<Material>("PocketPet/Glow");
                if (glowTemplate == null) glowTemplate = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"));
                return glowTemplate;
            }
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out var color);
            return color;
        }

        /// A soft plastic or fabric look. Smoothness 0 is matte felt, 0.8 is glossy candy.
        public static Material Mat(Color color, float smoothness = 0.35f)
        {
            string key = "L" + ColorUtility.ToHtmlStringRGBA(color) + smoothness.ToString("0.00");
            if (cache.TryGetValue(key, out var found)) return found;
            var material = new Material(LitTemplate);
            SetColor(material, color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            cache[key] = material;
            return material;
        }

        /// Ignores lighting, for glowing things like stars, the night light and highlights.
        public static Material Glow(Color color)
        {
            string key = "G" + ColorUtility.ToHtmlStringRGBA(color);
            if (cache.TryGetValue(key, out var found)) return found;
            var material = new Material(GlowTemplate);
            SetColor(material, color);
            cache[key] = material;
            return material;
        }

        public static void SetColor(Material material, Color color)
        {
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        }

        public static GameObject Make(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material, string name = null, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            go.name = name ?? type.ToString();
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return go;
        }

        public static GameObject Ball(Transform parent, Vector3 position, float size, Material material, string name = null, bool collider = false)
            => Make(PrimitiveType.Sphere, parent, position, Vector3.one * size, material, name, collider);

        public static GameObject Box(Transform parent, Vector3 position, Vector3 size, Material material, string name = null, bool collider = false)
            => RoundedBox(parent, position, size, material, name, collider);

        /// A box with soft, rounded edges so furniture looks like a toy, not a crate.
        public static GameObject RoundedBox(Transform parent, Vector3 position, Vector3 size, Material material, string name = null, bool collider = false, float radius = -1)
        {
            if (radius < 0) radius = Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.18f;
            var go = new GameObject(name ?? "Box");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = RoundedBoxMesh(size, radius);
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collider) go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        public static GameObject Pill(Transform parent, Vector3 position, Vector3 scale, Material material, string name = null)
            => Make(PrimitiveType.Capsule, parent, position, scale, material, name);

        public static GameObject Cylinder(Transform parent, Vector3 position, Vector3 scale, Material material, string name = null)
            => Make(PrimitiveType.Cylinder, parent, position, scale, material, name);

        static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();

        /// Builds a rounded box by pushing the vertices of a subdivided cube out to a rounded shape.
        public static Mesh RoundedBoxMesh(Vector3 size, float radius, int steps = 6)
        {
            string key = size.ToString("F3") + radius.ToString("F3");
            if (meshCache.TryGetValue(key, out var cached)) return cached;
            Vector3 half = size * 0.5f;
            radius = Mathf.Min(radius, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.99f);
            Vector3 inner = half - Vector3.one * radius;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            Vector3[] faceNormals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var n in faceNormals)
            {
                Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 v = Vector3.Cross(n, u);
                int start = vertices.Count;
                for (int i = 0; i <= steps; i++)
                {
                    for (int j = 0; j <= steps; j++)
                    {
                        float a = i / (float)steps * 2 - 1;
                        float b = j / (float)steps * 2 - 1;
                        Vector3 point = Vector3.Scale(n + u * a + v * b, half);
                        Vector3 clamped = new Vector3(
                            Mathf.Clamp(point.x, -inner.x, inner.x),
                            Mathf.Clamp(point.y, -inner.y, inner.y),
                            Mathf.Clamp(point.z, -inner.z, inner.z));
                        Vector3 normal = (point - clamped);
                        normal = normal.sqrMagnitude < 1e-8f ? n : normal.normalized;
                        vertices.Add(clamped + normal * radius);
                        normals.Add(normal);
                    }
                }
                for (int i = 0; i < steps; i++)
                {
                    for (int j = 0; j < steps; j++)
                    {
                        int a = start + i * (steps + 1) + j;
                        int b = a + steps + 1;
                        triangles.Add(a); triangles.Add(a + 1); triangles.Add(b);
                        triangles.Add(b); triangles.Add(a + 1); triangles.Add(b + 1);
                    }
                }
            }
            var mesh = new Mesh { name = "RoundedBox" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            // Make sure faces point outward whatever the winding produced.
            var tris = mesh.triangles;
            for (int t = 0; t < tris.Length; t += 3)
            {
                Vector3 p0 = vertices[tris[t]], p1 = vertices[tris[t + 1]], p2 = vertices[tris[t + 2]];
                Vector3 face = Vector3.Cross(p1 - p0, p2 - p0);
                if (Vector3.Dot(face, normals[tris[t]]) < 0) { int swap = tris[t + 1]; tris[t + 1] = tris[t + 2]; tris[t + 2] = swap; }
            }
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            meshCache[key] = mesh;
            return mesh;
        }
    }
}
