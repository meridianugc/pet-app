using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Thousands of grass blades over the lawns and the park, swaying in the wind.
    /// Blades are baked into a few big meshes (one per patch of ground) so it stays fast.
    public class GrassField : MonoBehaviour
    {
        static Material material;
        static Color baseColor = Shapes.Hex("#8CCB6A");

        /// The season (or snow) sets the grass color.
        public static void SetColor(Color c)
        {
            baseColor = c;
            if (material != null) material.SetColor("_Base", c);
        }

        public static GrassField Build(Transform parent, House house, HashSet<Vector2Int> skip)
        {
            var go = new GameObject("Grass");
            go.transform.SetParent(parent, false);
            var field = go.AddComponent<GrassField>();
            field.Grow(house, skip);
            return field;
        }

        static Material Mat()
        {
            if (material != null) return material;
            var saved = Resources.Load<Material>("PocketPet/Grass");
            if (saved != null) material = new Material(saved);
            else
            {
                var shader = Shader.Find("PocketPet/Grass");
                if (shader == null) return null;
                material = new Material(shader);
            }
            material.SetColor("_Base", baseColor);
            material.SetFloat("_Wind", 1f);
            return material;
        }

        static bool IsGrass(House house, HashSet<Vector2Int> skip, Vector2Int c)
        {
            if (!house.Grid.InBounds(c)) return false;
            if (house.RoomOf(c) != 0) return false;
            if (skip.Contains(c)) return false;
            if (c.y >= -11 && c.y <= -6) return false;              // street and sidewalks
            if (house.Grid.IsBlocked(c)) return false;               // buildings, trees, the pond
            if (c.x >= 8 && c.x <= 12 && c.y >= -4 && c.y <= -2) return false; // garden beds
            if (c.x == 3 && c.y >= -6 && c.y <= 0) return false;     // stepping stones
            return true;
        }

        void Grow(House house, HashSet<Vector2Int> skip)
        {
            var mat = Mat();
            if (mat == null) return;
            var rng = new System.Random(11);
            var g = house.Grid;
            const int chunk = 8;
            const int bladesPerCell = 52;
            Color[] flowers = { Shapes.Hex("#FFFFFF"), Shapes.Hex("#FFE066"), Shapes.Hex("#FF9EC0"), Shapes.Hex("#C9B6FF") };
            bool winter = DayCycle.Season == Season.Winter;

            for (int cx = g.MinX; cx < g.MinX + g.Width; cx += chunk)
                for (int cz = g.MinZ; cz < g.MinZ + g.Depth; cz += chunk)
                {
                    var verts = new List<Vector3>();
                    var colors = new List<Color>();
                    var uvs = new List<Vector2>();
                    var tris = new List<int>();
                    for (int x = cx; x < cx + chunk; x++)
                        for (int z = cz; z < cz + chunk; z++)
                        {
                            var cell = new Vector2Int(x, z);
                            if (!IsGrass(house, skip, cell)) continue;
                            // Thinner grass right next to things so edges look natural.
                            int n = bladesPerCell;
                            for (int dx = -1; dx <= 1; dx += 2)
                                if (!IsGrass(house, skip, cell + new Vector2Int(dx, 0)) || !IsGrass(house, skip, cell + new Vector2Int(0, dx))) { n = bladesPerCell * 2 / 3; break; }
                            for (int b = 0; b < n; b++)
                            {
                                float px = x + (float)rng.NextDouble(), pz = z + (float)rng.NextDouble();
                                float height = 0.14f + (float)rng.NextDouble() * 0.2f;
                                float width = 0.035f + (float)rng.NextDouble() * 0.03f;
                                float yaw = (float)rng.NextDouble() * Mathf.PI * 2;
                                float lean = ((float)rng.NextDouble() - 0.5f) * 0.12f;
                                float shade = 0.82f + (float)rng.NextDouble() * 0.32f;
                                bool flower = !winter && rng.NextDouble() < 0.012;
                                if (flower) height *= 0.8f;
                                var side = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw)) * width;
                                var tilt = new Vector3(Mathf.Sin(yaw), 0, -Mathf.Cos(yaw)) * lean;
                                var root = new Vector3(px, -0.06f, pz);
                                int i0 = verts.Count;
                                verts.Add(root - side);
                                verts.Add(root + side);
                                verts.Add(root + Vector3.up * (height + 0.06f) + tilt);
                                if (flower)
                                {
                                    // A tiny flower head at the tip.
                                    var head = root + Vector3.up * (height + 0.06f) + tilt;
                                    verts.Add(head + side * 1.8f + Vector3.up * 0.02f);
                                    verts.Add(head - side * 1.8f + Vector3.up * 0.02f);
                                    verts.Add(head + Vector3.up * 0.07f);
                                }
                                var fc = flower ? flowers[rng.Next(flowers.Length)] : Color.white;
                                colors.Add(new Color(fc.r, fc.g, fc.b, 0));
                                colors.Add(new Color(fc.r, fc.g, fc.b, 0));
                                colors.Add(new Color(fc.r, fc.g, fc.b, 1));
                                var uv = new Vector2(shade, flower ? 1 : 0);
                                uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
                                tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
                                if (flower)
                                {
                                    colors.Add(new Color(fc.r, fc.g, fc.b, 1));
                                    colors.Add(new Color(fc.r, fc.g, fc.b, 1));
                                    colors.Add(new Color(fc.r, fc.g, fc.b, 1));
                                    uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
                                    tris.Add(i0 + 3); tris.Add(i0 + 4); tris.Add(i0 + 5);
                                }
                            }
                        }
                    if (verts.Count == 0) continue;
                    var mesh = new Mesh { name = "Grass" };
                    if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.SetVertices(verts);
                    mesh.SetColors(colors);
                    mesh.SetUVs(0, uvs);
                    mesh.SetTriangles(tris, 0);
                    var normals = new Vector3[verts.Count];
                    for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
                    mesh.normals = normals;
                    mesh.RecalculateBounds();
                    var bounds = mesh.bounds;
                    bounds.Expand(new Vector3(0.6f, 0.3f, 0.6f));   // room for swaying
                    mesh.bounds = bounds;
                    var patch = new GameObject("Grass patch");
                    patch.transform.SetParent(transform, false);
                    patch.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = patch.AddComponent<MeshRenderer>();
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = true;
                }
        }
    }
}
