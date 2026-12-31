using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Armor plates: three spare ones on you, slipped into the vest in the middle of a fight. And what a blast does to your
    /// ears: everything goes dull for a few seconds, with a thin tone on top of it.
    public partial class Life
    {
        const int PlatesMost = 3; const float PlateTime = 1.7f, PlateGives = 40;
        float plateUntil, armorHome; Image plateImg, plateRing; Text plateText;
        bool Plating => plateUntil > 0;
        /// What your vest holds when it's whole. On a contract everybody wears the company's own.
        float ArmorFull => OnContract ? Mathf.Max(80, Save.armorKind > 0 ? Arms.Armor[Save.armorKind].max : 0) : Save.armorKind > 0 ? Arms.Armor[Save.armorKind].max : 0;

        void PressPlate()
        {
            if (Plating || Save.plates <= 0 || ArmorFull <= 0 || Save.armor >= ArmorFull - 1 || HandsBusy || dying || rollLeft > 0 || vaultAt >= 0) return;
            plateUntil = Time.time + PlateSeconds; reloadUntil = 0; firing = false; aimHeld = aimOn = false; Sfx("impactSoft_medium_001", 0.5f);
        }

        void PlateTick(bool show)
        {
            if (Plating && (dying || !gunOut)) plateUntil = 0;
            if (Plating && Time.time >= plateUntil) { plateUntil = 0; Save.plates--; Save.armor = Mathf.Min(ArmorFull, Save.armor + PlateGives); Sfx("impactPlate_light_000", 0.75f); Haptics.Hit(0.35f); }
            bool on = show && gunOut && Save.plates > 0 && ArmorFull > 0 && (OnContract || foes.Exists(f => f.Active)) && (Plating || Save.armor < ArmorFull - 1);
            if (plateImg == null)
            {
                if (!on) return;
                Hud.RoundButton(gunUi, "plates", HudDark, Color.white, 92, PressPlate, out plateImg); AtLeft(plateImg, 262, 430, 46); Hud.AddCaption(plateImg.transform, "Plate");
                plateRing = RingPart("Going", plateImg.transform, Shapes.Hex("#6FB6FF"), 98, 0.08f);
                var dot = RoundPart("Count", plateImg.transform, HudOn, 32, new Vector2(34, 34)); plateText = Ui.Label("N", dot.transform, "", 19, Hud.Ink, true, TextAnchor.MiddleCenter); Ui.Stretch(plateText.rectTransform);
            }
            Show(plateImg, on); if (!on) return;
            plateRing.fillAmount = Plating ? 1 - (plateUntil - Time.time) / PlateSeconds : 0; plateImg.color = Save.armor < ArmorFull * 0.35f && !Plating ? HudReady : HudDark; string n = Save.plates.ToString(); if (plateText.text != n) plateText.text = n;
        }

        // ---------- Ears ----------

        float deaf; AudioLowPassFilter dull; AudioSource tone;

        /// A blast went off this close.
        void Deafen(float near, float size) { float k = Mathf.Clamp01(1.15f - near / (11 * Mathf.Sqrt(size))); if (k > 0.1f && !InCar) deaf = Mathf.Max(deaf, k); }

        void EarsTick()
        {
            if (deaf <= 0 && (dull == null || !dull.enabled)) return;
            if (dull == null)
            {
                var ear = FindAnyObjectByType<AudioListener>(); if (ear == null) { deaf = 0; return; } dull = ear.gameObject.AddComponent<AudioLowPassFilter>();
                tone = gameObject.AddComponent<AudioSource>(); tone.clip = Ringing(); tone.loop = true; tone.playOnAwake = false; tone.bypassListenerEffects = true;
            }
            deaf = Mathf.MoveTowards(deaf, 0, Time.deltaTime / 4.2f); bool on = deaf > 0; if (dull.enabled != on) dull.enabled = on;
            if (!on) { tone.Stop(); return; }
            float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(deaf * 1.6f)); dull.cutoffFrequency = Mathf.Exp(Mathf.Lerp(Mathf.Log(18000), Mathf.Log(420), k)); if (!tone.isPlaying) tone.Play(); tone.volume = 0.13f * deaf;
        }
    }
}
