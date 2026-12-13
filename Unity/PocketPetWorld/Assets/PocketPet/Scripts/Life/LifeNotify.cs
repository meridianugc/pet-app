using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Phone notifications: a banner that drops in at the top of the screen with who's texting,
    /// what they want and a "Take me there" button that sets a map waypoint.
    public partial class Life
    {
        RectTransform notice;
        string noticeKey;
        float noticeLeft, noticeDrop;

        public void Notify(string key, string from, string text, string action, Action onAction, float seconds = 30)
        {
            HideNotice(null);
            noticeKey = key;
            noticeLeft = seconds;
            noticeDrop = 0;
            var card = Hud.Card("Notification", Hud.Root, new Color(0.1f, 0.12f, 0.2f, 0.97f));
            notice = card.rectTransform;
            Ui.Place(notice, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(640, 140));
            var dot = Ui.Panel("App", card.transform, Hud.Mint, true, 1f);
            Ui.Place(dot.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -18), new Vector2(58, 58));
            var ic = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            ic.transform.SetParent(dot.transform, false);
            ic.sprite = Icons.Get("phone"); ic.color = Hud.Ink; ic.raycastTarget = false;
            Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 32);
            var who = Ui.Label("From", card.transform, from, 24, Color.white, true, TextAnchor.UpperLeft);
            Ui.Place(who.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(92, -16), new Vector2(330, 32));
            var now = Ui.Label("When", card.transform, "now", 18, Hud.Muted, false, TextAnchor.UpperRight);
            Ui.Place(now.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-64, -20), new Vector2(80, 28));
            var body = Ui.Label("Text", card.transform, text, 20, new Color(1, 1, 1, 0.85f), false, TextAnchor.UpperLeft);
            Ui.Place(body.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(92, -50), new Vector2(330, 80));
            if (action != null)
            {
                var go = Hud.Pill(card.transform, action, Hud.Mint, Hud.Ink, 20, () => { Sfx("ui_select_003", 0.5f); onAction?.Invoke(); HideNotice(null); });
                Ui.Place((RectTransform)go.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-18, 18), new Vector2(180, 56));
            }
            var x = Hud.Pill(card.transform, "×", new Color(1, 1, 1, 0.1f), Color.white, 26, () => HideNotice(null));
            Ui.Place((RectTransform)x.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -12), new Vector2(44, 44));
            notice.anchoredPosition = new Vector2(0, 160);
        }

        /// Hides the banner (only if it's the one with this key, when a key is given).
        void HideNotice(string key)
        {
            if (notice == null || (key != null && key != noticeKey)) return;
            Destroy(notice.gameObject);
            notice = null; noticeKey = null;
        }

        void NoticeTick()
        {
            if (notice == null) return;
            noticeDrop = Mathf.MoveTowards(noticeDrop, 1, Time.unscaledDeltaTime * 4);
            float k = 1 - Mathf.Pow(1 - noticeDrop, 3);
            notice.anchoredPosition = new Vector2(0, Mathf.Lerp(160, -18, k));
            noticeLeft -= Time.unscaledDeltaTime;
            if (noticeLeft <= 0) HideNotice(null);
        }
    }
}
