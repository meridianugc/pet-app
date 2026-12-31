using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Scopes for every gun: the round button over Aim goes from the plain sights to 2x and 3x (6x too on a sniper rifle with
    /// a scope of its own). Pick one and it sits on the gun; aim, and you look through it, standing, crouched or behind cover.
    public partial class Life
    {
        static readonly float[] GlassStops = { 1, 2, 3 }, GlassLong = { 1, 2, 3, 6 };
        Image glassBtn, glassRim; Text glassText; float glassSaid = -1;
        RectTransform glassUi, glassMark; RawImage glassLens; Image glassL, glassR, glassDot; CanvasGroup glassFade;
        readonly List<Image> glassBars = new List<Image>(), glassHolds = new List<Image>();
        bool glassWas;

        float[] Stops => GunNow >= 0 && Arms.Guns[GunNow].Type == Arms.SniperRifle && Save.scope > 0 ? GlassLong : GlassStops;
        static string GlassKey(int g) => "glass" + (Arms.Guns[g].Long ? "long" : "short");      // one choice for the big guns, one for the small

        /// The scope on the gun in your hands: 1 is none.
        float GunGlass
        {
            get { if (GunNow < 0) return 1; float want = PlayerPrefs.GetFloat(GlassKey(GunNow), 1), best = 1; foreach (float s in Stops) if (s <= want + 0.01f) best = s; return best; }
            set { if (GunNow >= 0) PlayerPrefs.SetFloat(GlassKey(GunNow), value); }
        }

        /// Looking through it. Fire on its own only brings the plain sights up, so a fast shot never throws you into the glass.
        bool Scoped => Aiming && (aimHeld || aimOn) && GunGlass > 1 && !rangeOn;

        /// These come with glass on top already, so nothing gets stacked on it.
        static bool OwnGlass(int g) { var k = Arms.Guns[g]; return k.Type == Arms.SniperRifle || k.Key == "m4a1" || k.Key == "g36" || k.Key == "aug" || k.Key == "p90"; }

        void NextGlass()
        {
            if (GunNow < 0) return;
            var s = Stops; int i = System.Array.IndexOf(s, GunGlass);
            GunGlass = s[(i + 1) % s.Length]; Sfx("ui_click_002", 0.3f); PlayClip(Arms.Sound("empty"), 0.25f);
        }

        void GlassDial()
        {
            if (GunNow < 0) return;
            var items = new List<RadialDial.Item>();
            foreach (float s in Stops) { float z = s; items.Add(new RadialDial.Item { Label = z <= 1 ? "Sights" : z.ToString("0") + "x", Sub = z <= 1 ? "The gun's own" : z < 3 ? "Across the street" : z < 6 ? "Down the block" : "Far away", Art = Icons.Get(z <= 1 ? "aim" : "crosshair"), Current = GunGlass == z, Pick = () => GunGlass = z }); }
            Hud.OpenDial("Scope", items); if (Hud.Dial != null && !Hud.Dial.Closing) SlideOnDial(glassBtn);
        }

        /// Every frame with a gun out, from AimTick.
        void GlassTick()
        {
            bool on = Scoped;
            if (on && !glassWas && !Rig.Eyes)
            {
                // From over the shoulder to your own eye: what was under the crosshair stays under it.
                var eye = You.transform.position + Vector3.up * (1.66f - crouchNow * 0.5f + (FightMap.On ? FightMap.Ground - You.transform.position.y : 0));
                var look = Quaternion.LookRotation(aimPoint - eye).eulerAngles;
                if ((aimPoint - eye).sqrMagnitude > 4) { Rig.Yaw = look.y; Rig.ShoulderPitch = Mathf.DeltaAngle(0, look.x); }
            }
            if (on != glassWas) { glassWas = on; Sfx("ui_click_002", 0.12f); }
            Rig.Zoom = on ? GunGlass : 1; Rig.Glass = on;
        }

        void SetUpGlassHud()
        {
            Hud.PressButton(gunUi, "aim", HudDark, Color.white, 92, NextGlass, GlassDial, out glassBtn);
            AtCorner(glassBtn, 180, 522, 46); Hud.AddCaption(glassBtn.transform, "Scope");
            glassBtn.transform.Find("Icon").gameObject.SetActive(false);
            glassRim = RingPart("Rim", glassBtn.transform, new Color(1, 1, 1, 0.5f), 78, 0.06f);
            glassText = Ui.Label("Power", glassBtn.transform, "", 32, Color.white, true); glassText.raycastTarget = false; Ui.Stretch(glassText.rectTransform);

            glassUi = Ui.Rect("Gun scope", Hud.Root); Ui.Stretch(glassUi); glassUi.SetAsFirstSibling();
            glassFade = glassUi.gameObject.AddComponent<CanvasGroup>(); glassFade.blocksRaycasts = glassFade.interactable = false;
            var lens = Ui.Rect("Glass", glassUi); lens.anchorMin = lens.anchorMax = new Vector2(0.5f, 0.5f); glassLens = lens.gameObject.AddComponent<RawImage>(); glassLens.raycastTarget = false;
            glassL = Ui.Panel("Left", glassUi, Color.black); glassL.sprite = null; glassL.raycastTarget = false;
            glassR = Ui.Panel("Right", glassUi, Color.black); glassR.sprite = null; glassR.raycastTarget = false;
            glassMark = Ui.Rect("Mark", glassUi); glassMark.anchorMin = glassMark.anchorMax = new Vector2(0.5f, 0.5f); glassMark.sizeDelta = Vector2.zero;
            for (int i = 0; i < 4; i++) glassBars.Add(Bar(glassMark, Color.black));
            for (int i = 0; i < 3; i++) glassHolds.Add(Bar(glassMark, Color.black));
            glassDot = RoundPart("Dot", glassMark, Shapes.Hex("#FF2A1F"), 7, Vector2.zero);
            glassUi.gameObject.SetActive(false);
        }

        /// The inside of the tube: clear glass, darker toward the edge, a thin line of light on the rim, black outside.
        static Texture2D GlassPicture()
        {
            const int n = 512; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Scope glass", wrapMode = TextureWrapMode.Clamp }; var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1, r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = r < 0.93f ? Mathf.Pow(Mathf.InverseLerp(0.62f, 0.93f, r), 2.4f) * 0.75f : 1, rim = Mathf.Clamp01(1 - Mathf.Abs(r - 0.952f) / 0.012f) * (0.35f + 0.65f * Mathf.Clamp01(dy * 0.7f + 0.3f));
                if (r >= 0.92f && r < 0.94f) a = Mathf.Lerp(0.75f, 1, (r - 0.92f) / 0.02f);
                byte v = (byte)(rim * 70); px[y * n + x] = new Color32(v, v, (byte)(rim * 78), (byte)(a * 255));
            }
            t.SetPixels32(px); t.Apply(false, true); return t;
        }

        void GlassHudTick(bool on)
        {
            float k = on ? CameraRig.Through : 0; bool show = k > 0.01f;
            if (glassUi.gameObject.activeSelf != show) glassUi.gameObject.SetActive(show);
            if (!on) return;
            bool gun = GunNow >= 0 && !(knifeOut && !rangeOn) && !rangeOn; Show(glassBtn, gun);
            if (gun)
            {
                float z = GunGlass; glassBtn.color = Scoped ? HudOn : HudDark;
                if (z != glassSaid) { glassSaid = z; glassText.text = z.ToString("0") + "x"; glassRim.color = new Color(1, 1, 1, z > 1 ? 0.95f : 0.4f); }
            }
            if (!show) return;
            if (glassLens.texture == null) glassLens.texture = GlassPicture();
            glassFade.alpha = k;
            float H = Hud.Root.rect.height, W = Hud.Root.rect.width, side = Mathf.Max(0, (W - H) / 2 + 2), R = H * 0.46f;
            glassLens.rectTransform.sizeDelta = new Vector2(H, H);
            Ui.Place(glassL.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(side, H + 4)); Ui.Place(glassR.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(side, H + 4));
            // Thin near the middle so nobody hides behind it, with a red dot where the bullet goes and marks to judge a lead by.
            float inner = 16, outer = R; var ink = darkness > 0.45f ? new Color(0.9f, 0.25f, 0.2f, 0.9f) : new Color(0, 0, 0, 0.85f);
            for (int i = 0; i < 4; i++) { var d = i == 0 ? Vector2.right : i == 1 ? Vector2.left : i == 2 ? Vector2.down : Vector2.up; float from = i == 3 ? R * 0.55f : inner; PlaceBar(glassBars[i], d * (from + outer) / 2, i < 2 ? new Vector2(outer - from, 2) : new Vector2(2, outer - from)); glassBars[i].color = ink; }
            for (int i = 0; i < 3; i++) { PlaceBar(glassHolds[i], new Vector2(0, -R * 0.14f * (i + 1)), new Vector2(34 - i * 8, 2)); glassHolds[i].color = ink; }
            glassDot.color = aimOnFoe ? Shapes.Hex("#FF5A4E") : Shapes.Hex("#FF2A1F"); glassDot.rectTransform.sizeDelta = Vector2.one * (aimOnFoe ? 10 : 7);
        }
    }
}
