using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// What's on screen with a gun out: Fire, Aim, Reload, Crouch and Cover under your right thumb, a crosshair that
    /// opens up as your aim gets worse, your rounds top right and your health and armor top left. All pictures.
    public partial class Life
    {
        RectTransform gunUi, cross;
        Image aimImg, reloadImg, crouchImg, coverImg, reloadRing, healthRing, armorRing, gunPic, helpImg, slowImg, slowDot;
        Image crouchIcon, coverIcon;
        readonly Image[] arms = new Image[4], ticks = new Image[4], helpDots = new Image[2];
        readonly List<Image> pips = new List<Image>();
        Image crossDot;
        Image healthDisc; bool medOut = true;
        Text magText, spareText;
        int picFor = -1, pipsFor = -1;
        string crouchPic = "crouch", coverPic = "cover";

        static readonly Color HudDark = new Color(0.094f, 0.118f, 0.18f, 0.62f), HudOn = new Color(0.24f, 0.86f, 0.59f, 0.88f);

        /// Buttons are placed by their middle, measured from the bottom right corner.
        static void AtCorner(Image img, float x, float y, float r) => Ui.Place(img.rectTransform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-x, y), Vector2.one * r * 2);

        Image RoundPart(string name, Transform parent, Color color, float size, Vector2 at)
        {
            var p = Ui.Panel(name, parent, color, true); p.type = Image.Type.Simple; p.raycastTarget = false;
            Ui.Place(p.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, Vector2.one * size);
            return p;
        }

        Image RingPart(string name, Transform parent, Color color, float size, float thick)
        {
            var p = RoundPart(name, parent, color, size, Vector2.zero);
            p.sprite = Icons.Ring(thick); p.type = Image.Type.Filled; p.fillMethod = Image.FillMethod.Radial360; p.fillOrigin = (int)Image.Origin360.Top; p.fillClockwise = true;
            return p;
        }

        void SetUpFightHud()
        {
            gunUi = Ui.Rect("Gun out", combatUi); Ui.Stretch(gunUi);

            var aim = Hud.RoundButton(gunUi, "aim", HudDark, Color.white, 104, null, out aimImg);
            AtCorner(aimImg, 312, 222, 52); Hud.AddCaption(aimImg.transform, "Aim");
            var a = aim.gameObject.AddComponent<HoldButton>(); a.Changed = PressAim; a.Dragged = Rig.LookBy;

            Hud.RoundButton(gunUi, "reload", HudDark, Color.white, 92, PressReload, out reloadImg);
            AtCorner(reloadImg, 280, 366, 46); Hud.AddCaption(reloadImg.transform, "Reload");
            reloadRing = RingPart("Going", reloadImg.transform, HudOn, 98, 0.07f); reloadRing.fillAmount = 0;

            Hud.RoundButton(gunUi, "crouch", HudDark, Color.white, 92, PressCrouch, out crouchImg);
            AtCorner(crouchImg, 300, 97, 46); Hud.AddCaption(crouchImg.transform, "Crouch");
            crouchIcon = crouchImg.transform.Find("Icon").GetComponent<Image>();

            Hud.RoundButton(gunUi, "cover", HudDark, Color.white, 92, PressCover, out coverImg);
            AtCorner(coverImg, 95, 92, 46); Hud.AddCaption(coverImg.transform, "Cover");
            coverIcon = coverImg.transform.Find("Icon").GetComponent<Image>();

            // Rounds: the gun itself, one mark per round, what's in it and what's left. Tap it for the weapon wheel.
            var card = Hud.Card("Rounds", gunUi, HudDark);
            Ui.Place(card.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -26), new Vector2(430, 112));
            var tap = card.gameObject.AddComponent<Button>(); tap.onClick.AddListener(() => { Sfx("ui_click_002", 0.5f); CycleGun(); });
            gunPic = Ui.Panel("Gun", card.transform, Color.white); gunPic.type = Image.Type.Simple; gunPic.preserveAspect = true; gunPic.raycastTarget = false;
            Ui.Place(gunPic.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -10), new Vector2(210, 58));
            magText = Ui.Label("In it", card.transform, "", 40, Color.white, true, TextAnchor.MiddleRight);
            Ui.Place(magText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-92, -10), new Vector2(110, 58));
            spareText = Ui.Label("Left", card.transform, "", 24, new Color(1, 1, 1, 0.7f), true, TextAnchor.MiddleLeft);
            Ui.Place(spareText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -14), new Vector2(72, 54));
            for (int i = 0; i < 30; i++)
            {
                var p = Ui.Panel("Round", card.transform, Color.white, false, 8f); p.raycastTarget = false;
                pips.Add(p);
            }

            // How much the aim help helps: off, light or strong.
            Hud.RoundButton(gunUi, "aimhelp", HudDark, Color.white, 64, NextAimHelp, out helpImg);
            Ui.Place(helpImg.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -150), new Vector2(64, 64));
            for (int i = 0; i < 2; i++) helpDots[i] = RoundPart("Dot", helpImg.transform, HudOn, 11, new Vector2(i * 15 - 7.5f, -23));

            // The last one falls in slow motion, or doesn't.
            Hud.RoundButton(gunUi, "slowfall", HudDark, Color.white, 64, NextSlowEnds, out slowImg);
            Ui.Place(slowImg.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-104, -150), new Vector2(64, 64));
            slowDot = RoundPart("Dot", slowImg.transform, HudOn, 11, new Vector2(0, -23));

            // Health and armor.
            var ring = Ui.Panel("Health", gunUi, HudDark, true); ring.type = Image.Type.Simple; ring.raycastTarget = false;
            Ui.Place(ring.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -26), new Vector2(120, 120));
            RingPart("Back", ring.transform, new Color(1, 1, 1, 0.13f), 104, 0.09f); healthRing = RingPart("Health", ring.transform, Shapes.Hex("#3DDC97"), 104, 0.09f);
            RingPart("Back", ring.transform, new Color(1, 1, 1, 0.13f), 78, 0.09f); armorRing = RingPart("Armor", ring.transform, Shapes.Hex("#6FB6FF"), 78, 0.09f);
            healthDisc = ring; fireImg.type = Image.Type.Simple; AtCorner(fireImg, 150, 272, 74);
            var heart = RoundPart("Heart", ring.transform, Color.white, 36, Vector2.zero); heart.sprite = Icons.Get("heart");

            SetUpStealthHud();
            SetUpBlastHud();

            // The crosshair: dead center, always.
            cross = Ui.Rect("Crosshair", Hud.Root);
            cross.anchorMin = cross.anchorMax = cross.pivot = new Vector2(0.5f, 0.5f); cross.anchoredPosition = Vector2.zero; cross.sizeDelta = Vector2.zero;
            cross.SetAsFirstSibling();
            Image Line(string name, float w, float h, float turn)
            {
                var p = Ui.Panel(name, cross, Color.white); p.sprite = null; p.raycastTarget = false;
                p.rectTransform.anchorMin = p.rectTransform.anchorMax = p.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                p.rectTransform.sizeDelta = new Vector2(w, h); p.rectTransform.localRotation = Quaternion.Euler(0, 0, turn);
                var s = p.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, 0.55f); s.effectDistance = new Vector2(1.2f, -1.2f);
                return p;
            }
            for (int i = 0; i < 4; i++) { arms[i] = Line("Arm", 3.5f, 14, i * 90); ticks[i] = Line("Hit", 3.5f, 13, 45 + i * 90); }
            crossDot = RoundPart("Dot", cross, Color.white, 5, Vector2.zero);
            cross.gameObject.SetActive(false);
            gunUi.gameObject.SetActive(false);
        }

        void PressReload()
        {
            int g = GunNow;
            if (g < 0 || reloadUntil > 0 || rollLeft > 0) return;
            var gun = Arms.Guns[g];
            int left = rangeOn || Deployed ? 999 : Save.ammo[gun.Ammo];
            if (magGun != g || mag < 0) { magGun = g; mag = Mathf.Min(gun.Mag, left); }
            if (mag >= Mathf.Min(gun.Mag, left)) return;
            StartReload(g);
        }

        /// With a knife in hand the card just shows the knife, and the crosshair is a dot.
        void BladeCard(bool aimed)
        {
            int k = Save.knife;
            if (picFor != -100 - k) { picFor = -100 - k; gunPic.sprite = k >= 0 ? GunArt.Shape(Knives.All[k].Key) : null; gunPic.enabled = gunPic.sprite != null; pipsFor = -1; foreach (var p in pips) p.gameObject.SetActive(false); }
            magText.enabled = spareText.enabled = false; aimImg.color = Blocking ? HudOn : HudDark;
            crouchImg.color = crouched && !inCover ? HudOn : HudDark; coverImg.color = inCover ? HudOn : coverNear ? HudDark : new Color(HudDark.r, HudDark.g, HudDark.b, 0.3f);
            healthRing.fillAmount = Save.hp / 100f; armorRing.fillAmount = Save.armorKind > 0 ? Save.armor / Arms.Armor[Save.armorKind].max : 0;
            if (!aimed) return;
            var tint = aimOnFoe ? Shapes.Hex("#FF5A4E") : Color.white; crossDot.color = tint; float a = Mathf.Clamp01(1 - (Time.unscaledTime - hitShownAt - 0.12f) / 0.16f);
            for (int i = 0; i < 4; i++) { arms[i].color = new Color(1, 1, 1, 0); ticks[i].rectTransform.anchoredPosition = Quaternion.Euler(0, 0, 45 + i * 90) * new Vector3(0, hitKill ? 19 : 15); ticks[i].color = hitKill ? new Color(1, 0.22f, 0.16f, a) : new Color(1, 1, 1, a); }
        }

        void StartReload(int g)
        {
            reloadUntil = Time.time + Arms.ReloadTime(g);
            PlayClip(Arms.Sound(Arms.ReloadSound(g)), 0.6f);
        }

        void FightHudTick(bool show)
        {
            bool on = show && gunOut;
            if (gunUi.gameObject.activeSelf != on) gunUi.gameObject.SetActive(on);
            Hud.SetFight(on || fistsOn || InPlane || flyRide);
            bool aimed = on && rollLeft <= 0 && vaultAt < 0 && Rig.Mode == CameraRig.View.Overview;
            if (!windowOut && cross.gameObject.activeSelf != aimed) cross.gameObject.SetActive(aimed);
            // Put away, the Gun button (LifeControls.cs) stands in for Fire.
            if (gunChip.activeSelf) gunChip.SetActive(false);
            Show(fireImg, on); Show(healthDisc, !Dash.MapShown);
            if (on != medOut) { medOut = on; if (on) Ui.Place(medImg.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-398, 178), new Vector2(78, 78)); else Ui.Place(medImg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(306, -118), new Vector2(62, 62)); }
            StealthHudTick(show, on); if (on) BlastHudTick();
            bool blade = knifeOut && !rangeOn; Show(reloadImg, on && !blade);
            if (!on) return;
            if (blade || GunNow < 0) { BladeCard(aimed); return; }

            int g = GunNow; var gun = Arms.Guns[g];
            int left = rangeOn || Deployed ? 999 : Save.ammo[gun.Ammo], inMag = magGun == g && mag >= 0 ? mag : Mathf.Min(gun.Mag, left);
            magText.enabled = spareText.enabled = true;
            if (picFor != g) { picFor = g; gunPic.sprite = GunArt.Shape(gun.Key); gunPic.enabled = gunPic.sprite != null; }
            int marks = Mathf.Min(30, gun.Mag);
            if (pipsFor != marks)
            {
                pipsFor = marks; float wide = 394f / marks, w = Mathf.Min(wide - 3, 11);
                for (int i = 0; i < pips.Count; i++) { pips[i].gameObject.SetActive(i < marks); Ui.Place(pips[i].rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(18 + i * Mathf.Min(wide, 16), 12), new Vector2(w, 22)); }
            }
            int lit = Mathf.CeilToInt(inMag * marks / (float)gun.Mag);
            bool low = inMag <= gun.Mag * 0.25f;
            for (int i = 0; i < marks; i++) pips[i].color = i < lit ? low ? Shapes.Hex("#FF8A5C") : Color.white : new Color(1, 1, 1, 0.22f);
            magText.text = inMag.ToString(); magText.color = low ? Shapes.Hex("#FF8A5C") : Color.white;
            spareText.text = rangeOn || Deployed ? "" : Mathf.Max(0, left - inMag).ToString();

            aimImg.color = Aiming ? HudOn : HudDark;
            crouchImg.color = crouched && !inCover ? HudOn : HudDark;
            coverImg.color = inCover ? HudOn : coverNear ? HudDark : new Color(HudDark.r, HudDark.g, HudDark.b, 0.3f);
            coverIcon.color = new Color(1, 1, 1, inCover || coverNear ? 1 : 0.35f);
            string c = WantsRoll ? "roll" : "crouch", v = canVault ? "vault" : "cover";
            if (c != crouchPic) { crouchPic = c; crouchIcon.sprite = Icons.Get(c); crouchImg.transform.Find("Caption").GetComponent<Text>().text = c == "roll" ? "Dive" : "Crouch"; }
            if (v != coverPic) { coverPic = v; coverIcon.sprite = Icons.Get(v); coverImg.transform.Find("Caption").GetComponent<Text>().text = v == "vault" ? "Climb over" : "Cover"; }
            reloadRing.fillAmount = reloadUntil > 0 ? Mathf.Clamp01(1 - (reloadUntil - Time.time) / Arms.ReloadTime(g)) : 0;
            for (int i = 0; i < 2; i++) helpDots[i].color = i < AimHelp ? HudOn : new Color(1, 1, 1, 0.2f);
            slowDot.color = SlowEnds ? HudOn : new Color(1, 1, 1, 0.2f);
            healthRing.fillAmount = Save.hp / 100f; healthRing.color = Save.hp < 30 ? Hud.Coral : Shapes.Hex("#3DDC97");
            armorRing.fillAmount = Save.armorKind > 0 ? Save.armor / Arms.Armor[Save.armorKind].max : 0;
            if (!aimed) return;

            float px = Hud.Root.rect.height / 2 / Mathf.Tan(Rig.Cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float gap = 5 + Mathf.Tan(Spread(gun) * Mathf.Deg2Rad) * px + 7;
            var tint = aimOnFoe ? Shapes.Hex("#FF5A4E") : Color.white; tint.a = Aiming ? 1 : 0.8f;
            for (int i = 0; i < 4; i++)
            {
                arms[i].rectTransform.anchoredPosition = Quaternion.Euler(0, 0, i * 90) * new Vector3(0, gap);
                arms[i].color = tint;
                float age = Time.unscaledTime - hitShownAt, a = Mathf.Clamp01(1 - (age - 0.12f) / 0.16f);
                ticks[i].rectTransform.anchoredPosition = Quaternion.Euler(0, 0, 45 + i * 90) * new Vector3(0, hitKill ? 19 : 15);
                ticks[i].color = hitKill ? new Color(1, 0.22f, 0.16f, a) : new Color(1, 1, 1, a);
            }
            crossDot.color = tint;
        }
    }
}
