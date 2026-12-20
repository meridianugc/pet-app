using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Little hands-on games used by bowling and cooking: a sweeping meter you stop with a
    /// tap (aim, power, timing), and a tap-as-fast-as-you-can bar (chopping, whisking).
    public partial class Life
    {
        RectTransform miniPanel, miniMarker, miniZone, miniFill;
        Text miniTitle, miniHint;
        bool miniTapped;
        int miniTaps;

        void MiniBuild(string title, string hint, Color zoneColor, float zoneWidth, bool showMarker)
        {
            MiniClose();
            Hud.SetGameUi(true);
            var panel = Ui.Panel("Mini game", Hud.Root, new Color(0.06f, 0.07f, 0.12f, 0.9f), false, 2.4f);
            miniPanel = panel.rectTransform;
            Ui.Place(miniPanel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(980, 280));
            var tap = panel.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => { miniTapped = true; miniTaps++; });
            miniTitle = Ui.Label("Title", miniPanel, title, 34, Color.white, true);
            Ui.Place(miniTitle.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -14), new Vector2(980, 50));
            miniHint = Ui.Label("Hint", miniPanel, hint, 22, new Color(1, 1, 1, 0.7f), false);
            Ui.Place(miniHint.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -62), new Vector2(980, 36));
            var track = Ui.Panel("Track", miniPanel, new Color(1, 1, 1, 0.12f), false, 3f);
            Ui.Place(track.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(860, 56));
            track.raycastTarget = false;
            var zone = Ui.Panel("Zone", track.transform, zoneColor, false, 3f);
            miniZone = zone.rectTransform; zone.raycastTarget = false;
            Ui.Place(miniZone, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860 * zoneWidth, 56));
            var fill = Ui.Panel("Fill", track.transform, Hud.Gold, false, 3f);
            miniFill = fill.rectTransform; fill.raycastTarget = false;
            Ui.Place(miniFill, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 56));
            var mark = Ui.Panel("Marker", track.transform, Color.white, false, 1f);
            miniMarker = mark.rectTransform; mark.raycastTarget = false;
            Ui.Place(miniMarker, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14, 84));
            miniMarker.gameObject.SetActive(showMarker);
            var go = Ui.Label("Tap", miniPanel, "TAP", 26, Hud.Gold, true);
            Ui.Place(go.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(300, 40));
            miniTapped = false; miniTaps = 0;
        }

        void MiniClose()
        {
            if (miniPanel != null) Destroy(miniPanel.gameObject);
            miniPanel = null;
            if (!bowling && !InBootCamp && !palmBusy) Hud.SetGameUi(false);
        }

        /// A marker sweeps across the bar; tap to stop it. Reports where it stopped, -1 (left) to 1 (right).
        IEnumerator MiniMeter(string title, string hint, float speed, float zoneWidth, Action<float> done)
        {
            MiniBuild(title, hint, new Color(0.24f, 0.86f, 0.6f, 0.55f), zoneWidth, true);
            float t = UnityEngine.Random.value * 6f, waited = 0, pos = 0;
            yield return null;
            miniTapped = false;
            while (!miniTapped && waited < 9f)
            {
                t += Time.unscaledDeltaTime * speed;
                waited += Time.unscaledDeltaTime;
                pos = Mathf.Sin(t);
                if (miniMarker != null) miniMarker.anchoredPosition = new Vector2(pos * 422, 0);
                yield return null;
            }
            Sfx("ui_select_003", 0.5f);
            float ok = 1 - Mathf.Clamp01((Mathf.Abs(pos) - zoneWidth / 2 * 0.98f) / (1 - zoneWidth / 2));
            if (miniHint != null) { miniHint.text = ok >= 0.99f ? "Perfect!" : ok > 0.7f ? "Nice!" : ok > 0.4f ? "Okay" : "Oops"; miniHint.color = ok > 0.7f ? Hud.Mint : Hud.Gold; }
            yield return Wait(0.45f);
            MiniClose();
            done(pos);
        }

        /// How close a meter stop was to the middle, 0 to 1.
        static float MeterScore(float pos, float zoneWidth) => 1 - Mathf.Clamp01((Mathf.Abs(pos) - zoneWidth / 2) / (1 - zoneWidth / 2));

        /// A power bar that fills and drains; tap at the top. Reports 0 to 1.
        IEnumerator MiniPower(string title, string hint, float speed, Action<float> done)
        {
            MiniBuild(title, hint, new Color(1, 0.4f, 0.4f, 0.0f), 0, false);
            float t = 0, waited = 0, p = 0;
            yield return null;
            miniTapped = false;
            while (!miniTapped && waited < 9f)
            {
                t += Time.unscaledDeltaTime * speed;
                waited += Time.unscaledDeltaTime;
                p = Mathf.PingPong(t, 1f);
                if (miniFill != null) { miniFill.sizeDelta = new Vector2(860 * p, 56); miniFill.GetComponent<Image>().color = Color.Lerp(Hud.Mint, Hud.Coral, p); }
                yield return null;
            }
            Sfx("ui_select_003", 0.5f);
            yield return Wait(0.3f);
            MiniClose();
            done(p);
        }

        /// Tap as many times as you can before time runs out. Reports 0 to 1 of the goal.
        IEnumerator MiniMash(string title, string hint, float seconds, int goal, Action<float> done)
        {
            MiniBuild(title, hint, new Color(0, 0, 0, 0), 0, false);
            yield return null;
            miniTaps = 0;
            float left = seconds;
            int shown = -1;
            while (left > 0 && miniTaps < goal)
            {
                left -= Time.unscaledDeltaTime;
                if (miniFill != null) miniFill.sizeDelta = new Vector2(860 * Mathf.Clamp01(miniTaps / (float)goal), 56);
                if (miniTaps != shown) { shown = miniTaps; if (shown > 0) { Sfx("impactSoft_medium_000", 0.25f); You.Look.Play("pickup", true); } }
                if (miniHint != null) miniHint.text = hint + "  ·  " + Mathf.CeilToInt(left) + "s";
                yield return null;
            }
            float score = Mathf.Clamp01(miniTaps / (float)goal);
            if (miniHint != null) { miniHint.text = score >= 1 ? "Perfect!" : score > 0.7f ? "Nice!" : "Okay"; miniHint.color = score > 0.7f ? Hud.Mint : Hud.Gold; }
            yield return Wait(0.45f);
            MiniClose();
            done(score);
        }

        static IEnumerator Wait(float seconds)
        {
            float t = 0;
            while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
        }
    }
}
