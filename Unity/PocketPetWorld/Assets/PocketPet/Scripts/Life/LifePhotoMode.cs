using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Photo mode: the whole world stops, in the middle of a drift, a gunfight or a kiss, and the camera comes off its
    /// hook. Left thumb flies, right thumb looks, the slider zooms, the colors are Glimmer's. The shutter puts a
    /// full-size picture in the phone's own Photos.
    public partial class Life
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void PocketPetSavePhoto(string path);
        [DllImport("__Internal")] static extern int PocketPetPhotoResult();
#else
        static void PocketPetSavePhoto(string path) { }
        static int PocketPetPhotoResult() => 1;
#endif
        RectTransform photoUi, photoKnob; bool PhotoUp => photoUi != null;
        Vector3 photoAt, photoFrom, photoFly; float photoYaw, photoPitch, photoTilt, photoFov, photoRise, photoFovKeep, photoNearKeep; bool photoBusy, photoSafe; Quaternion photoTurnKeep; Vector3 photoAtKeep;
        CameraRig.View photoModeKeep; Image photoFlash; Text photoSay;
        const float PhotoReach = 14;

        string NoPhoto() => shooting || live ? "You're already filming" : Sniping ? "Put the rifle away first" : MapUp ? "Close the map first" : null;

        public void StartPhoto()
        {
            if (PhotoUp) return; var why = NoPhoto(); if (why != null) { Toast(why, true); return; }
            Hud.CloseModal(); Hud.CloseMenu(); Hud.Stick.Unlock(); Freeze(true);
            var cam = Rig.Cam; photoModeKeep = Rig.Mode; photoFovKeep = cam.fieldOfView; photoNearKeep = cam.nearClipPlane; photoAtKeep = cam.transform.position; photoTurnKeep = cam.transform.rotation;
            var t = InCar && MyCar != null ? MyCar.transform : You.transform; photoFrom = t.position + Vector3.up * 1.2f;
            // It starts a step back and to the side, so you're in the picture.
            var e = cam.transform.eulerAngles; photoYaw = e.y; photoPitch = 6; photoTilt = 0; photoFov = 50; photoFly = Vector3.zero; photoRise = 0;
            photoAt = photoFrom - Quaternion.Euler(0, photoYaw, 0) * Vector3.forward * (InCar ? 6.5f : 3f) + Vector3.up * 0.5f; photoAt = PhotoStep(photoFrom, photoAt);
            Rig.Mode = CameraRig.View.Scope; cam.nearClipPlane = 0.05f;
            if (Lighting.Grade != null) { gradeKeep = new[] { Lighting.Grade.saturation.value, Lighting.Grade.contrast.value }; filterKeep = Lighting.Grade.colorFilter.value; }
            BuildPhotoUi(); photoSafe = Hud.Safe.gameObject.activeSelf; Hud.Safe.gameObject.SetActive(false); ApplyFilter(shootFilter); PhotoTick(); Sfx("ui_open_002", 0.4f);
        }

        void EndPhoto()
        {
            if (!PhotoUp) return;
            Destroy(photoUi.gameObject); photoUi = null; photoKnob = null; filterRings.Clear(); photoBusy = false; Hud.Safe.gameObject.SetActive(photoSafe);
            if (Lighting.Grade != null && gradeKeep != null) { Lighting.Grade.saturation.value = gradeKeep[0]; Lighting.Grade.contrast.value = gradeKeep[1]; Lighting.Grade.colorFilter.value = filterKeep; }
            var cam = Rig.Cam; cam.fieldOfView = photoFovKeep; cam.nearClipPlane = photoNearKeep; cam.transform.SetPositionAndRotation(photoAtKeep, photoTurnKeep); Rig.Mode = photoModeKeep; Freeze(false);
        }

        /// As far as the camera gets before something solid is in the way.
        static Vector3 PhotoStep(Vector3 from, Vector3 to)
        {
            var d = to - from; float far = d.magnitude; if (far < 0.001f) return from;
            foreach (var h in Physics.SphereCastAll(from, 0.12f, d / far, far, ~0, QueryTriggerInteraction.Ignore)) if (h.distance > 0 && h.collider.GetComponentInParent<Thing>() == null) far = Mathf.Min(far, h.distance);
            return from + d.normalized * far;
        }

        /// Every frame while it's up. Nothing else moves, so this runs on real time.
        void PhotoTick()
        {
            if (!PhotoUp) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); var turn = Quaternion.Euler(photoPitch, photoYaw, 0);
            var go = turn * new Vector3(photoFly.x, 0, photoFly.y) + Vector3.up * photoRise;
            if (go.sqrMagnitude > 0.0001f)
            {
                var to = PhotoStep(photoAt, photoAt + go * (4.2f * dt)); var off = to - photoFrom; if (off.magnitude > PhotoReach) to = photoFrom + off.normalized * PhotoReach;
                float ground = Town != null && ShopIn == null && !Inside && !Underground ? PocketPet.Town.GroundY(to.x, to.z, to.y) + 0.12f : photoFrom.y - 1.1f; if (to.y < ground) to.y = ground; photoAt = to;
            }
            Rig.Cam.transform.SetPositionAndRotation(photoAt, Quaternion.Euler(photoPitch, photoYaw, photoTilt)); Rig.Cam.fieldOfView = photoFov;
        }

        void BuildPhotoUi()
        {
            filterRings.Clear(); photoUi = Ui.Rect("Photo mode", Hud.Root); Ui.Stretch(photoUi);
            var pad = Ui.Panel("Look", photoUi, new Color(0, 0, 0, 0)); Ui.Stretch(pad.rectTransform);
            pad.gameObject.AddComponent<ShopSpin>().Drag = d => { float k = photoFov / 50 * 0.16f; photoYaw += d.x * k; photoPitch = Mathf.Clamp(photoPitch - d.y * k, -80, 85); };
            Vector2 left = new Vector2(0, 0), right = new Vector2(1, 0.5f), mid = new Vector2(0.5f, 0.5f);

            // Left thumb: fly.
            var ring = Ui.Panel("Fly", photoUi, new Color(0, 0, 0, 0.32f), true); Ui.Place(ring.rectTransform, left, mid, new Vector2(190, 190), new Vector2(230, 230));
            var knob = Ui.Panel("Knob", ring.transform, new Color(1, 1, 1, 0.85f), true); knob.raycastTarget = false; Ui.Place(knob.rectTransform, mid, mid, Vector2.zero, new Vector2(88, 88)); photoKnob = knob.rectTransform;
            var hold = ring.gameObject.AddComponent<HoldButton>(); Vector2 at = Vector2.zero;
            hold.Changed = on => { at = Vector2.zero; photoFly = Vector3.zero; if (photoKnob != null) photoKnob.anchoredPosition = Vector2.zero; };
            hold.Dragged = d => { at += d / Mathf.Max(0.1f, Hud.Root.lossyScale.x); var v = Vector2.ClampMagnitude(at, 80); photoKnob.anchoredPosition = v; photoFly = v / 80; };
            foreach (int s in new[] { 1, -1 })
            {
                var b = Hud.RoundButton(photoUi, "up", new Color(0, 0, 0, 0.45f), Color.white, 84, () => { }, out _); var r = (RectTransform)b.transform; Ui.Place(r, left, mid, new Vector2(370, 190 + s * 52), new Vector2(84, 84)); if (s < 0) r.localRotation = Quaternion.Euler(0, 0, 180);
                b.gameObject.AddComponent<HoldButton>().Changed = on => photoRise = on ? s * 0.6f : 0;
            }

            // Right: shutter, zoom and tilt sliders.
            var shutter = Ui.Panel("Shutter", photoUi, Color.white, true); Ui.Place(shutter.rectTransform, right, mid, new Vector2(-150, 0), new Vector2(140, 140));
            var gap = Ui.Panel("Gap", shutter.transform, new Color(0.1f, 0.1f, 0.12f), true); gap.raycastTarget = false; Ui.Place(gap.rectTransform, mid, mid, Vector2.zero, new Vector2(124, 124)); var inner = Ui.Panel("Button", shutter.transform, new Color(0.94f, 0.94f, 0.94f), true); inner.raycastTarget = false; Ui.Place(inner.rectTransform, mid, mid, Vector2.zero, new Vector2(112, 112));
            shutter.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (!photoBusy) StartCoroutine(TakePhoto()); });
            Slide("Zoom", "find", new Vector2(-300, 0), 0.5f, v => photoFov = Mathf.Lerp(72, 14, v)); Slide("Tilt", "camera", new Vector2(-385, 0), 0.5f, v => photoTilt = Mathf.Lerp(-35, 35, v)); photoFov = 50; photoTilt = 0;
            var close = Hud.RoundButton(photoUi, "close", new Color(0, 0, 0, 0.55f), Color.white, 84, () => { if (!photoBusy) EndPhoto(); }, out _); Ui.Place((RectTransform)close.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -26), new Vector2(84, 84));

            // The colors along the bottom.
            for (int i = 0; i < Filters.Length; i++)
            {
                int k = i; float x = (i - (Filters.Length - 1) / 2f) * 84; var foot = new Vector2(0.5f, 0);
                var halo = Ui.Panel("Ring", photoUi, Hud.Gold, true); Ui.Place(halo.rectTransform, foot, mid, new Vector2(x, 70), new Vector2(72, 72)); halo.enabled = i == shootFilter; filterRings.Add(halo);
                var chip = Ui.Panel("Filter", photoUi, Shapes.Hex(Filters[i].hex), true); Ui.Place(chip.rectTransform, foot, mid, new Vector2(x, 70), new Vector2(62, 62)); chip.gameObject.AddComponent<Button>().onClick.AddListener(() => { ApplyFilter(k); Sfx("ui_click_002", 0.35f); });
            }
            photoSay = Ui.Label("Say", photoUi, "", 24, Color.white, true); photoSay.raycastTarget = false; Ui.Place(photoSay.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(800, 40));
            photoFlash = Ui.Panel("Flash", photoUi, new Color(1, 1, 1, 0)); photoFlash.raycastTarget = false; Ui.Stretch(photoFlash.rectTransform);

            void Slide(string name, string icon, Vector2 where, float start, Action<float> set)
            {
                const float tall = 330; var track = Ui.Panel(name, photoUi, new Color(0, 0, 0, 0.35f), true); Ui.Place(track.rectTransform, right, mid, where, new Vector2(58, tall));
                var dot = Ui.Panel("Dot", track.transform, Color.white, true); dot.raycastTarget = false; Ui.Place(dot.rectTransform, mid, mid, Vector2.zero, new Vector2(50, 50));
                Hud.Art(track.transform, ActIcons.Art(name == "Zoom" ? "eyes" : "joystick"), new Vector2(0, tall / 2 + 34), 44); float v = start; const float run = tall / 2 - 30;
                var h = track.gameObject.AddComponent<HoldButton>(); h.Dragged = d => { v = Mathf.Clamp01(v + d.y / Mathf.Max(0.1f, Hud.Root.lossyScale.x) / (run * 2)); if (name == "Tilt" && Mathf.Abs(v - 0.5f) < 0.03f) { dot.rectTransform.anchoredPosition = Vector2.zero; set(0.5f); return; } dot.rectTransform.anchoredPosition = new Vector2(0, (v - 0.5f) * 2 * run); set(v); };
            }
        }

        /// A picture has to be drawn with the same corner smoothing as the screen, or the drawing stops halfway.
        static int PictureLooks => UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset a ? Mathf.Max(1, a.msaaSampleCount) : 1;

        IEnumerator TakePhoto()
        {
            photoBusy = true; Sfx("ui_click_002", 0.9f);
            float shape = Rig.Cam.aspect; int w = 2400, h = Mathf.RoundToInt(w / shape) / 2 * 2; photoUi.gameObject.SetActive(false); yield return null;
            var rt = new RenderTexture(w, h, 24) { antiAliasing = PictureLooks, name = "Photo" }; var cam = Rig.Cam; var was = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = was; if (photoUi != null) photoUi.gameObject.SetActive(true);
            var keep = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = keep; rt.Release(); Destroy(rt);
            string file = null;
            try { Directory.CreateDirectory(GlimDir); file = Path.Combine(GlimDir, "photo-" + Save.day + "-" + Mathf.RoundToInt(Save.minute * 60) + ".jpg"); File.WriteAllBytes(file, tex.EncodeToJPG(95)); PocketPetSavePhoto(file); } catch (Exception e) { Debug.LogWarning("Photo not saved: " + e.Message); file = null; }
            LastPhoto = file; Destroy(tex);
            for (float t = 0; t < 0.35f && photoFlash != null; t += Time.unscaledDeltaTime) { photoFlash.color = new Color(1, 1, 1, 0.9f * (1 - t / 0.35f)); yield return null; }
            if (photoFlash != null) photoFlash.color = new Color(1, 1, 1, 0);
            // The phone may be asking you right now whether the game can add to Photos.
            int got = 0; for (float t = 0; t < 40 && got == 0 && file != null; t += Time.unscaledDeltaTime) { got = PocketPetPhotoResult(); if (got == 0) yield return null; if (t > 1.5f && photoBusy) photoBusy = false; }
            if (got == 1 && file != null) try { if (Application.platform == RuntimePlatform.IPhonePlayer) File.Delete(file); } catch (Exception) { }
            if (photoSay != null) { photoSay.text = got == 1 ? "In your Photos" : "Photos said no. Allow it in iPhone Settings, Pocket Pet, Photos."; yield return new WaitForSecondsRealtime(got == 1 ? 1.6f : 4); if (photoSay != null) photoSay.text = ""; }
            photoBusy = false;
        }
        internal string LastPhoto;
    }
}
