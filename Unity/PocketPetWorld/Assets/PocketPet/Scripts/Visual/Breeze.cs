using UnityEngine;

namespace PocketPet
{
    /// What the wind carries past you: leaves in the fall, petals in spring, and old newspapers down any street.
    /// The sheet of raindrops drawn a second time with its own numbers (Rain.shader), so it costs one draw and no memory.
    public static class Breeze
    {
        static GameObject go; static Vector3 fallen;
        static readonly int Fall = Shader.PropertyToID("_LeafFall"), Kind = Shader.PropertyToID("_LeafKind"), Self = Shader.PropertyToID("_RainSelf");

        /// much: how many leaves, 0 to 1. paper: how much of it is litter. wind: 0 still, 1 a storm.
        public static void Tick(Camera cam, float ground, float much, bool petals, float paper, float wind, bool open)
        {
            bool show = open && much > 0.004f;
            if (go == null)
            {
                if (!show) return;
                var template = Resources.Load<Material>("PocketPet/Rain"); var mesh = Weather.Drops; if (template == null || mesh == null) return;
                var m = new Material(template) { name = "Blown" }; m.SetFloat("_Leaf", 1);
                go = new GameObject("Blown leaves"); go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            }
            if (go.activeSelf != show) go.SetActive(show);
            if (!show) return;
            var way = new Vector2(0.86f, 0.5f) * (0.3f + 6 * wind) * (0.75f + 0.45f * Mathf.Sin(Time.time * 0.55f) + 0.25f * Mathf.Sin(Time.time * 1.4f));
            fallen += new Vector3(way.x, -(petals ? 0.55f : 0.8f), way.y) * Time.deltaTime;
            for (int i = 0; i < 3; i++) if (Mathf.Abs(fallen[i]) > 7800) fallen[i] = i == 1 ? 0 : fallen[i] % 26;
            go.transform.position = cam.transform.position;
            Shader.SetGlobalVector(Fall, new Vector4(fallen.x, fallen.y, fallen.z, Mathf.Clamp01(much) * 0.09f));
            Shader.SetGlobalVector(Kind, new Vector4(petals ? 1 : 0, paper, way.x, way.y));
            var s = Shader.GetGlobalVector(Self); s.w = ground; Shader.SetGlobalVector(Self, s);
        }
    }
}
