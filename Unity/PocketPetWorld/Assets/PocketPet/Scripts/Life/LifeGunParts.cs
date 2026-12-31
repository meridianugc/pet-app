using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// The parts on your own gun while it's in your hands: its numbers, the laser's dot and beam, the light, the bipod.
    public partial class Life
    {
        Arms.Gun MyGun(int g) => rangeOn ? Arms.Guns[g] : GunKit.Gun(g, GunKit.Of(Save, g));
        float ReloadOf(int g) => Arms.ReloadTime(g) * MyGun(g).Hands;

        LineRenderer beam; Transform beamDot; Light gunTorch; Material beamMat;
        static readonly int TorchAt = Shader.PropertyToID("_WarTorch"), TorchWay = Shader.PropertyToID("_WarTorchWay");

        /// After everything has moved: the beam starts at the gun as it's drawn.
        void GunPartsLate()
        {
            bool laser = false, lamp = gunOut && !knifeOut && heldGun != null && heldGun.activeInHierarchy && Rig.Mode == CameraRig.View.Overview && !Hud.Busy; Vector3 at = default;
            lamp = lamp && GunKit.Lamp(heldGun, out at, out laser);
            if (heldGun != null) GunKit.Legs(heldGun, crouched && !You.Moving || inCover && !Aiming);
            bool shine = lamp && laser && Shooty && reloadUntil <= 0;
            if (beam != null && beam.enabled != shine) { beam.enabled = shine; beamDot.gameObject.SetActive(shine); }
            if (shine)
            {
                if (beam == null) MakeBeam();
                var to = aimPoint; var way = to - at; float far = way.magnitude; if (far < 0.4f) { to = at + heldGun.transform.forward * 40; way = to - at; far = 40; }
                // Bright air only shows the dot. In the dark, and through the goggles, the whole line hangs there.
                float seen = gogglesOn ? 0.75f : Mathf.Lerp(0.05f, 0.3f, darkness); var c = gogglesOn ? new Color(0.75f, 1, 0.75f) : new Color(1, 0.12f, 0.08f);
                beam.SetPosition(0, at); beam.SetPosition(1, to); float w = gogglesOn ? 0.011f : 0.005f; beam.startWidth = w; beam.endWidth = w + far * 0.0004f;
                beam.startColor = new Color(c.r, c.g, c.b, seen); beam.endColor = new Color(c.r, c.g, c.b, seen * 0.45f);
                float away = (to - Rig.Cam.transform.position).magnitude; beamDot.position = to - way / far * 0.03f; beamDot.rotation = Rig.Cam.transform.rotation; beamDot.localScale = Vector3.one * Mathf.Clamp(away * 0.007f, 0.02f, 0.3f) * Random.Range(0.85f, 1.1f);
            }
            bool light = lamp && !laser;
            if (gunTorch != null && gunTorch.enabled != light) gunTorch.enabled = light;
            if (light)
            {
                if (gunTorch == null) { gunTorch = new GameObject("Gun light").AddComponent<Light>(); gunTorch.transform.SetParent(transform, false); gunTorch.type = LightType.Spot; gunTorch.range = 26; gunTorch.spotAngle = 42; gunTorch.innerSpotAngle = 12; gunTorch.intensity = 26; gunTorch.color = new Color(1, 0.96f, 0.88f); gunTorch.shadows = LightShadows.None; }
                var way = Shooty ? (aimPoint - at).normalized : heldGun.transform.forward; gunTorch.transform.SetPositionAndRotation(at, Quaternion.LookRotation(way));
                Shader.SetGlobalVector(TorchAt, new Vector4(at.x, at.y, at.z, 1f / (26 * 26))); Shader.SetGlobalVector(TorchWay, new Vector4(way.x, way.y, way.z, 2.6f)); torchLit = true;
            }
            else if (torchLit) { torchLit = false; Shader.SetGlobalVector(TorchWay, Vector4.zero); }
        }
        bool torchLit;

        void MakeBeam()
        {
            beamMat = new Material(Resources.Load<Material>("PocketPet/Particle")) { name = "Laser" };
            beam = new GameObject("Laser").AddComponent<LineRenderer>(); beam.transform.SetParent(transform, false); beam.sharedMaterial = beamMat; beam.positionCount = 2; beam.useWorldSpace = true; beam.shadowCastingMode = ShadowCastingMode.Off; beam.receiveShadows = false; beam.textureMode = LineTextureMode.Stretch;
            var dot = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(dot.GetComponent<Collider>()); dot.name = "Laser dot"; beamDot = dot.transform; beamDot.SetParent(transform, false);
            var r = dot.GetComponent<Renderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.sharedMaterial = new Material(beamMat) { color = new Color(1, 0.16f, 0.1f, 1) };
        }
    }
}
