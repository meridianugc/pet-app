using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Finds 3D models from the art packs in Resources and places them so they fit a
    /// given footprint. Each logical piece lists the model names to try, in order,
    /// because packs name things differently. If nothing is found it builds a neat
    /// stand-in so the game still runs.
    public static class Catalog
    {
        /// Where each model is, by name. A model is only loaded once something wants it: there are almost
        /// 600, with their animations and pictures, and most evenings need a fraction of them.
        static Dictionary<string, string> index;

        static void BuildIndex()
        {
            index = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
            var list = Resources.Load<TextAsset>("PocketPet/packs");   // written by Build.cs
            if (list != null)
                foreach (var line in list.text.Split('\n'))
                {
                    string path = line.Trim(); if (path.Length == 0) continue;
                    string name = path.Substring(path.LastIndexOf('/') + 1);
                    if (!index.ContainsKey(name)) index[name] = path;
                }
            else Debug.LogError("[PocketPet] The list of models (packs.txt) is missing.");
            Debug.Log($"[PocketPet] Catalog has {index.Count} models.");
        }

        public static GameObject Find(params string[] names)
        {
            if (index == null) BuildIndex();
            foreach (var name in names)
            {
                // Old kit names now point at the Blender-modeled versions.
                if (name != null && Remodeled.TryGetValue(name, out var bl) && index.TryGetValue(bl, out var nicer)) return Resources.Load<GameObject>(nicer);
                if (name != null && index.TryGetValue(name, out var found)) return Resources.Load<GameObject>(found);
            }
            return null;
        }

        /// The same model, read in the background.
        public static ResourceRequest Ask(string name) { if (index == null) BuildIndex(); if (Remodeled.TryGetValue(name, out var bl) && index.TryGetValue(bl, out var nicer)) return Resources.LoadAsync<GameObject>(nicer); return index.TryGetValue(name, out var found) ? Resources.LoadAsync<GameObject>(found) : null; }

        static readonly Dictionary<string, string> Remodeled = new Dictionary<string, string>
        {
            { "police", "bl-police" }, { "taxi", "bl-taxi" }, { "van", "bl-van" }, { "delivery", "bl-delivery" }, { "race", "bl-phantom" },
            { "sedan", "bl-sedan" }, { "hatchback-sports", "bl-hatch-lo" }, { "suv", "bl-suv-lo" }, { "suv-luxury", "bl-luxe-lo" }, { "sedan-sports", "bl-sprint-lo" }, { "truck", "bl-delivery" }, { "truck-flat", "bl-hauler-lo" },
        };

        public static int Count { get { if (index == null) BuildIndex(); return index.Count; } }

        /// Spawns a model scaled so its footprint fits size.x by size.z (meters) and,
        /// when height is given, so it is that tall. The pivot ends up at the bottom center.
        public static GameObject Spawn(Transform parent, string[] names, Vector3 position, float yaw, Vector3 size, bool keepAspect = true, string label = null)
        {
            var holder = new GameObject(label ?? (names.Length > 0 ? names[0] : "Piece"));
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = position;
            holder.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            // Trees and bushes are grown in code (Trees.cs), unless a better-fitting model comes first in the list.
            foreach (var name in names)
            {
                if (Trees.Grow(holder.transform, name, size, Mathf.RoundToInt(position.x * 7 + position.z * 13 + yaw))) return holder;
                if (Find(name) != null) break;
            }
            var prefab = Find(names);
            GameObject model;
            if (prefab != null)
            {
                model = Object.Instantiate(prefab, holder.transform);
                model.name = prefab.name;
                Cutout(model);
                if (BlenderCar.Is(prefab.name)) BlenderCar.Dress(model, null);   // Blender cars: real materials, kit parts hidden
            }
            else
            {
                model = Shapes.RoundedBox(holder.transform, Vector3.zero, Vector3.one, Shapes.Mat(new Color(0.85f, 0.82f, 0.9f), 0.3f), "StandIn");
            }
            Fit(holder.transform, model.transform, size, keepAspect);
            return holder;
        }

        static Material leafTemplate;
        static readonly Dictionary<Material, Material> cutouts = new Dictionary<Material, Material>();

        /// Leaves and flowers are cards cut out of a texture. The imported material can't
        /// be trusted to clip, so swap in a copy of the shipped Leaf material.
        public static void Cutout(GameObject model)
        {
            if (leafTemplate == null) leafTemplate = Resources.Load<Material>("PocketPet/Leaf");
            if (leafTemplate == null) return;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    string n = m.name.ToLowerInvariant();
                    if (!(n.Contains("lea") || n.Contains("flower") || n.Contains("petal") || n.Contains("fern") || n.Contains("clover") || n.Contains("bush") || n.Contains("grass") || n.Contains("plant"))) continue;
                    var tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                    if (tex == null && m.HasProperty("_MainTex")) tex = m.GetTexture("_MainTex");
                    if (tex == null) continue;
                    if (!cutouts.TryGetValue(m, out var c))
                    {
                        c = new Material(leafTemplate) { name = m.name + " cutout" };
                        c.SetTexture("_BaseMap", tex);
                        if (m.HasProperty("_BaseColor")) c.SetColor("_BaseColor", m.GetColor("_BaseColor"));
                        cutouts[m] = c;
                    }
                    mats[i] = c;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        public static void Fit(Transform holder, Transform model, Vector3 size, bool keepAspect)
        {
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            model.localScale = Vector3.one;
            var bounds = LocalBounds(holder, model);
            if (bounds.size.x < 1e-4f || bounds.size.z < 1e-4f) return;
            Vector3 scale;
            if (keepAspect)
            {
                float s = Mathf.Min(size.x / bounds.size.x, size.z / bounds.size.z);
                if (size.y > 0) s = Mathf.Min(s, size.y / Mathf.Max(bounds.size.y, 1e-4f));
                scale = Vector3.one * s;
            }
            else
            {
                scale = new Vector3(size.x / bounds.size.x, size.y > 0 ? size.y / Mathf.Max(bounds.size.y, 1e-4f) : 1, size.z / bounds.size.z);
            }
            model.localScale = scale;
            bounds = LocalBounds(holder, model);
            model.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
        }

        public static Bounds LocalBounds(Transform space, Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            bool any = false;
            var bounds = new Bounds();
            foreach (var r in renderers)
            {
                Mesh mesh = null;
                if (r is MeshRenderer) mesh = r.GetComponent<MeshFilter>()?.sharedMesh;
                else if (r is SkinnedMeshRenderer s) mesh = s.sharedMesh;
                if (mesh == null) continue;
                var b = mesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = space.InverseTransformPoint(r.transform.TransformPoint(corner));
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; }
                    else bounds.Encapsulate(p);
                }
            }
            return bounds;
        }
    }
}
