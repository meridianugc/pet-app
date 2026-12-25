using UnityEngine;

namespace PocketPet
{
    /// The four knives Vic sells. The models come from Tools/blender/guns/knives.py: the handle at the origin, the tip
    /// along +Z and the edge down.
    public static class Knives
    {
        public class Knife
        {
            public string Key, Name, Blurb;
            public int Price, Damage;
            public float Rate, Reach, Weight;      // seconds between swings, how far it cuts, and how hard it lands
        }

        public static readonly Knife[] All =
        {
            new Knife { Key = "folding", Name = "Folding knife", Price = 120, Damage = 26, Rate = 0.46f, Reach = 1.45f, Weight = 0.55f, Blurb = "Fits in a pocket. Quick and quiet." },
            new Knife { Key = "hunting", Name = "Hunting knife", Price = 340, Damage = 38, Rate = 0.54f, Reach = 1.55f, Weight = 0.75f, Blurb = "Bone handle, five inches of steel." },
            new Knife { Key = "karambit", Name = "Karambit", Price = 780, Damage = 32, Rate = 0.36f, Reach = 1.4f, Weight = 0.6f, Blurb = "A claw. The fastest one." },
            new Knife { Key = "machete", Name = "Machete", Price = 560, Damage = 55, Rate = 0.74f, Reach = 1.9f, Weight = 1.25f, Blurb = "Long, heavy and slow. One is enough." },
        };

        public static GameObject Make(Transform parent, int kind)
        {
            var k = All[Mathf.Clamp(kind, 0, All.Length - 1)];
            var go = new GameObject("Knife " + k.Name); go.transform.SetParent(parent, false);
            var prefab = Resources.Load<GameObject>("Packs/Guns/" + k.Key);
            if (prefab == null) { Debug.LogWarning("PocketPet: no model for " + k.Key); return go; }
            var model = Object.Instantiate(prefab, go.transform, false); model.name = "Model";
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) if (mats[i] != null) mats[i] = Arms.Skin(mats[i].name);
                r.sharedMaterials = mats;
            }
            return go;
        }
    }
}
