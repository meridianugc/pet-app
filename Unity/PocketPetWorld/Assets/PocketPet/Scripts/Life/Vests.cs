using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The street vest and the tactical vest (Tools/people/vest): one cut for each of the 12 bodies, on the same
    /// skeleton, so it bends with the person. It switches detail together with them, long hair goes
    /// inside the collar, and bullet holes show up as the armor wears down.
    public class Vests : MonoBehaviour
    {
        public int Kind;
        Avatar who;
        Transform body;
        LODGroup group;
        LOD[] before;
        readonly List<(Renderer r, int slot, Material was)> hair = new List<(Renderer, int, Material)>();
        readonly List<(int n, GameObject go)> holes = new List<(int, GameObject)>();
        int shown = -1;

        public const int Holes = 7;
        static Texture2D clear;
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        /// Still on the body it was put on (a new outfit builds a new body).
        public bool On => who != null && body != null && who.Body == body;

        /// Puts a vest on someone. Kind 1 is the street vest, 2 the tactical one; cloth recolors it (an army camo).
        public static GameObject Wear(Avatar who, int kind, string cloth = null)
        {
            if (who == null || who.Body == null || !who.Real) return null;
            var prefab = Resources.Load<GameObject>("Packs/Gear/Vest" + kind + "_" + who.Model);
            if (prefab == null) return null;
            var bones = new Dictionary<string, Transform>();
            foreach (var t in who.Body.GetComponentsInChildren<Transform>()) if (!bones.ContainsKey(t.name)) bones[t.name] = t;
            if (!bones.TryGetValue("Torso", out var torso)) return null;

            var holder = new GameObject("Vest");
            holder.transform.SetParent(who.Body, false);
            var v = holder.AddComponent<Vests>();
            v.Kind = kind; v.who = who; v.body = who.Body; Changes++;
            var made = Instantiate(prefab, holder.transform);
            var levels = new Renderer[3]; var tucked = new Renderer[3];
            foreach (var r in made.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                // Same skeleton, so every bone is looked up by name on the person.
                var from = r.bones; var to = new Transform[from.Length];
                for (int i = 0; i < from.Length; i++) to[i] = from[i] != null && bones.TryGetValue(from[i].name, out var b) ? b : torso;
                r.bones = to;
                r.rootBone = r.rootBone != null && bones.TryGetValue(r.rootBone.name, out var root) ? root : torso;
                r.transform.SetParent(holder.transform, false);
                int level = r.name[r.name.Length - 1] - '0';
                if (r.name.Contains("_Hit")) { Dress(r, kind, cloth); r.gameObject.SetActive(false); v.holes.Add((level, r.gameObject)); }
                else if (r.name.StartsWith("Hair")) tucked[level] = r;
                else { Dress(r, kind, cloth); levels[level] = r; }
            }
            // Out from under the person right away: until the frame ends, whoever looks for a hip or a foot by name would find this second skeleton (and could never crouch again).
            made.SetActive(false); made.transform.SetParent(null); Destroy(made);

            // Change detail together with the person.
            v.group = who.Body.GetComponentInChildren<LODGroup>();
            var lods = v.group != null ? v.group.GetLODs() : null;
            if (lods != null && lods.Length == 3)
            {
                v.before = v.group.GetLODs();
                for (int i = 0; i < 3; i++)
                {
                    var list = new List<Renderer>(lods[i].renderers);
                    if (levels[i] != null) list.Add(levels[i]);
                    // Swap long hair for the same hair tucked into the vest.
                    if (tucked[i] != null)
                    {
                        Material real = null;
                        foreach (var r in lods[i].renderers)
                        {
                            if (r == null) continue;
                            var m = r.sharedMaterials;
                            for (int k = 0; k < m.Length; k++)
                                if (m[k] != null && m[k].name.StartsWith("Real hair_")) { real = m[k]; v.hair.Add((r, k, real)); m[k] = Hidden(real); }
                            r.sharedMaterials = m;
                        }
                        if (real != null) { tucked[i].sharedMaterial = real; list.Add(tucked[i]); }
                        else Destroy(tucked[i].gameObject);
                    }
                    if (i == 0) foreach (var h in v.holes) list.Add(h.go.GetComponent<Renderer>());
                    lods[i].renderers = list.ToArray();
                }
                v.group.SetLODs(lods);
            }
            else for (int i = 0; i < 3; i++)
            {
                if (tucked[i] != null) Destroy(tucked[i].gameObject);
                if (i > 0 && levels[i] != null) Destroy(levels[i].gameObject);
            }
            return holder;
        }

        /// A vest on its own, for the shop: the middle of the chest at the parent's origin, facing forward.
        public static GameObject Show(Transform parent, int kind, int holes = 0)
        {
            var go = new GameObject("Vest");
            go.transform.SetParent(parent, false);
            var prefab = Resources.Load<GameObject>("Packs/Gear/Vest" + kind + "_Casual_Male");
            if (prefab == null) return go;
            var made = Instantiate(prefab, go.transform);
            // The body it was cut for is 1.81 m to the top of the hair and is drawn 1.72 m tall.
            made.transform.localPosition = new Vector3(0, -1.25f, 0);
            made.transform.localScale *= 0.95f;
            foreach (var r in made.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                bool hole = r.name.Contains("_Hit") && r.name[r.name.Length - 1] - '0' <= holes;
                if (!hole && (!r.name.EndsWith("_LOD0") || r.name.StartsWith("Hair"))) { r.enabled = false; Destroy(r.gameObject); continue; }
                Dress(r, kind, null);
            }
            return go;
        }

        /// Bullet holes for the armor that's gone: none at full, all seven when it's nearly shot through.
        public void Wear(float left)
        {
            int n = HolesAt(left);
            if (n == shown) return;
            shown = n;
            foreach (var h in holes) if (h.go != null) h.go.SetActive(h.n <= n);
        }

        public static int HolesAt(float left) => Mathf.Clamp(Mathf.CeilToInt((1 - left) * Holes - 0.2f), 0, Holes);

        public int HolesShown => Mathf.Max(0, shown);

        /// Goes up when anybody puts a vest on, which swaps their hair: whoever hides your own hair looks again.
        public static int Changes;

        /// Take it off: call this instead of Destroy, so the hair and the detail levels go back right away.
        public void Off()
        {
            if (group != null && before != null) group.SetLODs(before);
            before = null;
            foreach (var h in hair)
            {
                if (h.r == null) continue;
                var m = h.r.sharedMaterials;
                if (h.slot < m.Length) m[h.slot] = h.was;
                h.r.sharedMaterials = m;
            }
            hair.Clear();
            Destroy(gameObject);
        }

        static void Dress(Renderer r, int kind, string cloth)
        {
            var m = r.sharedMaterials;
            for (int i = 0; i < m.Length; i++)
            {
                string n = m[i] != null ? m[i].name : "";
                if (n.StartsWith("VestHard")) m[i] = Mat(kind, "Hard", "#FFFFFF", 2.4f, 0.5f, 0.2f);
                else if (n.StartsWith("VestColor")) m[i] = Mat(kind, "Color", "#FFFFFF", 1, 0.12f, 0.3f);
                else m[i] = Mat(kind, "Cloth", cloth ?? (kind == 2 ? "#44474B" : Arms.Armor[kind].color), kind == 1 && cloth == null ? 4f : 5f, 0.16f, 0.6f);
            }
            r.sharedMaterials = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        static Material Mat(int kind, string part, string hex, float gain, float smooth, float fine)
        {
            string key = kind + part + hex;
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Resources.Load<Material>("PocketPet/PersonCloth")) { name = "Vest " + part };
            m.SetTexture("_BaseMap", Resources.Load<Texture2D>("Packs/Gear/Tex/vest" + kind));
            m.SetTexture("_BumpMap", Resources.Load<Texture2D>("Packs/Gear/Tex/vest" + kind + "_n"));
            m.SetColor("_BaseColor", Shapes.Hex(hex)); m.SetFloat("_Gain", gain); m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Bump", 1); m.SetFloat("_FineTile", 70); m.SetFloat("_FineBump", fine);
            mats[key] = m;
            return m;
        }

        /// The person's own hair while the tucked copy stands in: see-through everywhere, so the shader drops it.
        static Material Hidden(Material hair)
        {
            string key = "hidden" + hair.name;
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            if (clear == null)
            {
                clear = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "Clear" };
                clear.SetPixel(0, 0, new Color(0, 0, 0, 0)); clear.Apply();
            }
            m = new Material(hair) { name = "Hidden hair" };
            m.SetTexture("_BaseMap", clear);
            mats[key] = m;
            return m;
        }
    }
}
