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

        /// A text: it goes into Messages, and a banner slides down for a few seconds.
        /// Tap the banner to open the chat; a red badge stays on the phone until you read it.
        public void Notify(string key, string from, string text, string action, Action onAction, float seconds = 4, Func<bool> live = null, Action decline = null)
        {
            AddMessage(key, from, text, action, onAction, live, decline);
            HideNotice(null);
            noticeKey = key;
            noticeLeft = seconds;
            noticeDrop = 0;
            var card = Hud.Card("Notification", Hud.Root, new Color(0.08f, 0.1f, 0.16f, 0.95f));
            notice = card.rectTransform;
            Ui.Place(notice, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(600, 104));
            var dot = Ui.Panel("App", card.transform, Hud.Mint, false, 3f);
            Ui.Place(dot.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -18), new Vector2(68, 68));
            var ic = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            ic.transform.SetParent(dot.transform, false);
            ic.sprite = Icons.Get("mail"); ic.color = Color.white; ic.raycastTarget = false;
            Ui.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 36);
            var who = Ui.Label("From", card.transform, from, 22, Color.white, true, TextAnchor.UpperLeft);
            Ui.Place(who.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(104, -14), new Vector2(380, 30));
            var now = Ui.Label("When", card.transform, "now", 17, Hud.Muted, false, TextAnchor.UpperRight);
            Ui.Place(now.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -16), new Vector2(80, 26));
            var body = Ui.Label("Text", card.transform, text, 19, new Color(1, 1, 1, 0.85f), false, TextAnchor.UpperLeft);
            body.resizeTextForBestFit = true; body.resizeTextMinSize = 14; body.resizeTextMaxSize = 19;
            Ui.Place(body.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(104, -44), new Vector2(474, 50));
            var tap = card.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => { Sfx("ui_select_003", 0.5f); HideNotice(null); OpenMessages(); });
            notice.anchoredPosition = new Vector2(0, 140);
            Sfx("ui_pluck_001", 0.5f);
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
            notice.anchoredPosition = new Vector2(0, Mathf.Lerp(140, -18, k));
            noticeLeft -= Time.unscaledDeltaTime;
            if (noticeLeft <= 0) HideNotice(null);
        }
    }
}
