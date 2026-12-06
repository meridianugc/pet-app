using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PocketPet
{
    /// Builds the whole world in code when the app starts, so the scene file stays empty
    /// and everything lives in readable scripts.
    public class World : MonoBehaviour
    {
        Camera cam;
        Vector3 camBase;
        Transform focus;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<World>() != null) return;
            var go = new GameObject("PocketPetWorld");
            go.AddComponent<NativeBridge>();
            go.AddComponent<World>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Input.multiTouchEnabled = false;

            var nursery = Nursery.Build(transform);
            var pet = NewbornPet.Build(nursery.MatCenter, Shapes.Hex("#B9A4FF"));
            pet.transform.localRotation = Quaternion.identity;
            focus = pet.transform;

            cam = BuildCamera();
            BuildPostEffects();

            var babble = Babble.Build(transform);
            babble.Pitch = 1.15f;
            var firsts = Firsts.Build(transform);
            var hud = Hud.Build(transform);
            firsts.Celebrated += entry =>
            {
                hud.Celebrate(entry);
                babble.Play(Sound.Chime);
                Sparkles.Burst(pet.Head.position + Vector3.up * 0.4f, Shapes.Hex("#FFE07A"));
            };

            var care = gameObject.AddComponent<Care>();
            care.Init(pet, babble, firsts, nursery, cam, hud);
            NativeBridge.Received += (topic, json) =>
            {
                if (topic == "pause") Time.timeScale = 0;
                if (topic == "resume") Time.timeScale = 1;
            };
            NativeBridge.Send("ready", "{}");
        }

        Camera BuildCamera()
        {
            var go = new GameObject("Camera");
            go.transform.SetParent(transform, false);
            go.tag = "MainCamera";
            var camera = go.AddComponent<Camera>();
            camera.fieldOfView = 46;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 60;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Shapes.Hex("#F7D9E3");
            go.AddComponent<AudioListener>();
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camBase = new Vector3(0, 2.1f, -3.6f);
            go.transform.position = camBase;
            go.transform.LookAt(focus.position + Vector3.up * 0.55f);
            return camera;
        }

        /// Soft glow, warm color grading, a gentle vignette and a touch of film grain.
        void BuildPostEffects()
        {
            var go = new GameObject("PostFX");
            go.transform.SetParent(transform, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.55f);
            bloom.threshold.Override(0.95f);
            bloom.scatter.Override(0.75f);
            bloom.tint.Override(Shapes.Hex("#FFE3D1"));
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            var grade = profile.Add<ColorAdjustments>(true);
            grade.postExposure.Override(0.15f);
            grade.contrast.Override(8f);
            grade.saturation.Override(10f);
            grade.colorFilter.Override(Shapes.Hex("#FFF6EE"));
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.5f);
            vignette.color.Override(Shapes.Hex("#5B3A55"));
            var dof = profile.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(5.5f);
            dof.gaussianEnd.Override(12f);
            dof.gaussianMaxRadius.Override(1.2f);
            volume.sharedProfile = profile;
        }

        void LateUpdate()
        {
            // A slow, breathing camera drift so the room never feels frozen.
            float t = Time.time;
            cam.transform.position = camBase + new Vector3(Mathf.Sin(t * 0.13f) * 0.12f, Mathf.Sin(t * 0.21f) * 0.05f, 0);
            var look = Quaternion.LookRotation(focus.position + Vector3.up * 0.55f - cam.transform.position);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, look, Time.deltaTime * 3f);
        }
    }
}
