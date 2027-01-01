using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// The light over the place you picked: a column as tall as a skyscraper that you can see from anywhere, day or night.
    /// Past the end of the view it's drawn nearer and smaller, so it looks just the same.
    public class WayTower : MonoBehaviour
    {
        public const float High = 460;
        /// Where it stands now, or nowhere.
        public static System.Func<Vector3?> At;
        Material paint; MeshRenderer sheet;
        public bool Lit => sheet != null && sheet.enabled; public float ShownAt { get; private set; }

        public static WayTower Make(Transform on, Color color)
        {
            var t = new GameObject("Waypoint tower") { layer = 1 }.AddComponent<WayTower>(); t.transform.SetParent(on, false);
            var m = new Mesh { name = "Tower of light" }; m.SetVertices(new[] { new Vector3(-1, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) }); m.SetUVs(0, new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(-1, 1) }); m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); m.bounds = new Bounds(new Vector3(0, 0.5f, 0), Vector3.one * 2);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = m; t.sheet = t.gameObject.AddComponent<MeshRenderer>(); t.sheet.shadowCastingMode = ShadowCastingMode.Off; t.sheet.receiveShadows = false; t.sheet.lightProbeUsage = LightProbeUsage.Off; t.sheet.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var load = Resources.Load<Material>("PocketPet/Beam"); if (load != null) { t.paint = new Material(load); t.paint.SetColor("_Color", color); t.sheet.sharedMaterial = t.paint; } t.sheet.enabled = false; return t;
        }

        void OnEnable() => RenderPipelineManager.beginCameraRendering += Face;
        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Face;
        void OnDestroy() { if (paint != null) Destroy(paint); }

        void LateUpdate() { bool on = paint != null && At?.Invoke() != null; if (sheet.enabled != on) sheet.enabled = on; }

        /// The camera has moved for the last time this frame: turn to it, and come within its sight.
        void Face(ScriptableRenderContext c, Camera cam)
        {
            if (sheet == null || !sheet.enabled || cam != Camera.main) return; var at = At?.Invoke(); if (at == null) return;
            var eye = cam.transform.position; var to = at.Value - eye; float far = new Vector2(to.x, to.z).magnitude, most = cam.farClipPlane * 0.8f, k = far > most ? most / far : 1; ShownAt = far * k;
            // Never thinner than a finger's width of the picture, or nobody would find it from across the map.
            float wide = Mathf.Max(7, far * 0.016f); transform.position = eye + to * k; transform.rotation = Quaternion.Euler(0, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0); transform.localScale = new Vector3(wide * k, High * k, 1);
            paint.SetFloat("_Near", Mathf.Clamp01(Mathf.InverseLerp(6, 60, far) * 0.75f + 0.25f));
        }
    }
}
