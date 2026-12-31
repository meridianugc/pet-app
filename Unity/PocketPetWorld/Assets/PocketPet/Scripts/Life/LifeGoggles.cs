using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Night vision: the goggles on your helmet. Everything turns green and bright, with a grain in it, and lasers show as lines
    /// in the air. Without them a street at night is a few fires, the moon and whatever light is on your gun.
    public partial class Life
    {
        LateGun lateGun; bool gogglesOn; float nightIn; Image goggleImg; RawImage grain; Image rim; static Texture2D grainTex; static Sprite rimArt;
        float gradeSat, gradeCon; Color gradeTint; bool gradeKept;
        bool NightKit => OnContract && WarLight.Night && !InTheCell;

        void PressGoggles() { if (!NightKit) return; gogglesOn = !gogglesOn; Sfx(gogglesOn ? "ui_open_002" : "ui_close_002", 0.5f); }

        void NightTick(bool show)
        {
            if (lateGun == null) { lateGun = gameObject.AddComponent<LateGun>(); lateGun.Late = () => { DropLate(); GunPartsLate(); NightLate(); }; }
            bool can = NightKit; if (!can) gogglesOn = false;
            if (goggleImg == null) { if (!can || !show) return; Hud.RoundButton(Hud.Safe, "goggles", HudDark, Color.white, 80, PressGoggles, out goggleImg); AtLeft(goggleImg, 150, 535, 40); Hud.AddCaption(goggleImg.transform, "Goggles"); }
            Show(goggleImg, can && show); goggleImg.color = gogglesOn ? Shapes.Hex("#2F7A45") : HudDark;
        }

        /// After the sky has set the picture for this frame.
        void NightLate()
        {
            var g = Lighting.Grade; bool on = gogglesOn && !(Hud.Dial == null && Hud.Busy); nightIn = Mathf.MoveTowards(nightIn, on ? 1 : 0, Time.unscaledDeltaTime * 5);
            if (g == null) return;
            if (!on && gradeKept) { gradeKept = false; g.saturation.value = gradeSat; g.contrast.value = gradeCon; g.colorFilter.value = gradeTint; Lighting.Phosphor(false); if (grain != null) { grain.gameObject.SetActive(false); rim.gameObject.SetActive(false); } }
            if (WarLight.Night && !on) g.postExposure.value += lakeOn && lakeDay == 1 ? 1.6f : 0.75f;      // your own eyes get used to it
            if (!on) return;
            if (!gradeKept) { gradeKept = true; gradeSat = g.saturation.value; gradeCon = g.contrast.value; gradeTint = g.colorFilter.value; Lighting.Phosphor(true); if (grain == null) MakeGoggles(); grain.gameObject.SetActive(true); rim.gameObject.SetActive(true); }
            g.saturation.Override(0); g.contrast.Override(gradeCon + 8); g.colorFilter.Override(Color.white); g.postExposure.value += 3.7f * nightIn;
            if (Speed > 0) grain.uvRect = new Rect(Random.value, Random.value, Screen.width / 2.4f / 256, Screen.height / 2.4f / 256);
        }

        void MakeGoggles()
        {
            if (grainTex == null)
            {
                const int N = 256; grainTex = new Texture2D(N, N, TextureFormat.Alpha8, false) { name = "Grain", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; var px = new byte[N * N]; var r = new System.Random(3);
                for (int i = 0; i < px.Length; i++) { double v = r.NextDouble(); px[i] = (byte)(v * v * v * 255); } grainTex.LoadRawTextureData(px); grainTex.Apply(false, true);
                const int M = 128; var t = new Texture2D(M, M, TextureFormat.RGBA32, false) { name = "Goggle rim", wrapMode = TextureWrapMode.Clamp }; var c = new Color32[M * M];
                for (int y = 0; y < M; y++) for (int x = 0; x < M; x++) { float u = (x + 0.5f) / M * 2 - 1, v = (y + 0.5f) / M * 2 - 1, d = Mathf.Pow(Mathf.Pow(Mathf.Abs(u), 3.2f) + Mathf.Pow(Mathf.Abs(v), 3.2f), 1 / 3.2f); c[y * M + x] = new Color32(0, 0, 0, (byte)(255 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.80f, 1.06f, d)))); }
                t.SetPixels32(c); t.Apply(false, true); rimArt = Sprite.Create(t, new Rect(0, 0, M, M), Vector2.one / 2);
            }
            grain = Ui.Rect("Grain", Hud.Root).gameObject.AddComponent<RawImage>(); grain.texture = grainTex; grain.color = new Color(0.75f, 1, 0.75f, 0.022f); grain.raycastTarget = false; Ui.Stretch(grain.rectTransform); grain.transform.SetAsFirstSibling();
            rim = Ui.Panel("Goggle rim", Hud.Root, Color.white); rim.sprite = rimArt; rim.type = Image.Type.Simple; rim.raycastTarget = false; Ui.Stretch(rim.rectTransform); rim.transform.SetSiblingIndex(1);
        }

        /// In the dark they miss more, until your light, your laser or your own shots show them where you are.
        float NightMiss(float d) => !WarLight.Night || d < 7 || Time.time - lastShotAt < 1.2f || torchLit ? 0 : 2.2f;
    }

    /// Runs after the body, the hands and the view are where they belong this frame.
    [DefaultExecutionOrder(62)]
    public class LateGun : MonoBehaviour { public System.Action Late; void LateUpdate() => Late?.Invoke(); }
}
