using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Voice chat while playing together: turns on by itself once you're connected (unless
    /// you switched it off), with a mic button on screen to mute and unmute. Your partner's
    /// name tag glows while they're talking.
    public partial class Life
    {
        readonly CoopVoice voice = new CoopVoice();
        Button micButton;
        Text micText;
        Image micIcon;
        bool voiceAsked;
        Button chatButton;
        Text chatText;
        int chatUnread;
        readonly List<(bool me, string text)> chatLog = new List<(bool, string)>();
        static readonly string[] QuickChat = { "Hi babe", "Come here", "On my way", "Love you", "Where are you?", "Look at this!", "Haha", "Wait for me" };

        void ChatHeard(string text)
        {
            chatLog.Add((false, text));
            if (chatLog.Count > 40) chatLog.RemoveAt(0);
            Hud.Say(MateName + ": " + text, Pink, 5);
            Sfx("ui_open_002", 0.5f);
            if (chatOpen) OpenChat(); else chatUnread++;
        }

        bool chatOpen;

        void SendChat(string text)
        {
            text = (text ?? "").Replace("\n", " ").Trim();
            if (text.Length == 0 || link == null) return;
            if (text.Length > 140) text = text.Substring(0, 140);
            link.Send("M|" + text, true);
            chatLog.Add((true, text));
            if (chatLog.Count > 40) chatLog.RemoveAt(0);
            Sfx("ui_select_003", 0.4f);
            OpenChat();
        }

        void OpenChat()
        {
            chatUnread = 0;
            Hud.CloseModal();
            chatOpen = true;
            Hud.OpenModal("Chat with " + MateName, new Vector2(900, 700), out var body);
            body.gameObject.AddComponent<ChatCloseWatch>().Done = () => chatOpen = false;
            // Last messages, newest at the bottom.
            int n = Mathf.Min(chatLog.Count, 7);
            for (int i = 0; i < n; i++)
            {
                var (me, text) = chatLog[chatLog.Count - n + i];
                var l = Ui.Label("Msg", body, (me ? "You: " : MateName + ": ") + text, 22, me ? Color.white : Pink, me, me ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
                Ui.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -i * 40), new Vector2(860, 38));
            }
            if (n == 0) { var e = Ui.Label("Empty", body, "No messages yet. Say hi!", 22, Hud.Muted, false); Ui.Place(e.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -100), new Vector2(860, 40)); }
            // Quick replies.
            for (int i = 0; i < QuickChat.Length; i++)
            {
                string q = QuickChat[i];
                var b = Hud.Pill(body, q, new Color(1, 1, 1, 0.12f), Color.white, 19, () => SendChat(q));
                Ui.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2((i % 4) * 216, -296 - (i / 4) * 58), new Vector2(208, 50));
            }
            // Type your own.
            var field = Ui.Panel("Field", body, new Color(1, 1, 1, 0.1f), false, 2f);
            Ui.Place(field.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -420), new Vector2(660, 66));
            var text2 = Ui.Label("Text", field.transform, "", 24, Color.white, false, TextAnchor.MiddleLeft);
            text2.raycastTarget = true;
            Ui.Stretch(text2.rectTransform, 18, 18, 4, 4);
            var hint = Ui.Label("Hint", field.transform, "Type a message...", 24, new Color(1, 1, 1, 0.35f), false, TextAnchor.MiddleLeft);
            Ui.Stretch(hint.rectTransform, 18, 18, 4, 4);
            var input = field.gameObject.AddComponent<InputField>();
            input.textComponent = text2; input.placeholder = hint; input.characterLimit = 140;
            var send = Hud.Pill(body, "Send", Pink, Color.white, 22, () => SendChat(input.text));
            Ui.Place((RectTransform)send.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(676, -420), new Vector2(180, 66));
        }

        class ChatCloseWatch : MonoBehaviour { public System.Action Done; void OnDestroy() => Done?.Invoke(); }

        void VoiceTick()
        {
            bool linked = Linked && mate != null;
            if (openTogether && (link == null || link.Now == CoopLink.State.Off || link.Now == CoopLink.State.Failed) && Time.unscaledTime - worldsAt > 6 && !findingWorlds) FindWorlds();
            if (linked && !Save.voiceOff && voice.Now == CoopVoice.State.Off && !voiceAsked && !Shooting) StartVoice();
            if (!linked && voice.Now != CoopVoice.State.Off && link == null) voice.Stop();
            bool show = linked && !Hud.DrivingUi;
            if (show && micButton == null) MakeMicButton();
            if (micButton != null && micButton.gameObject.activeSelf != show) { micButton.gameObject.SetActive(show); chatButton.gameObject.SetActive(show); }
            if (micButton != null && show)
            {
                bool on = voice.Now == CoopVoice.State.On;
                micText.text = voice.Now == CoopVoice.State.Starting ? "Mic..." : !on ? "Mic off" : voice.Muted ? "Muted" : "Mic on";
                micIcon.color = on && !voice.Muted ? Hud.Mint : Hud.Coral;
                chatText.text = chatUnread > 0 ? "Chat (" + chatUnread + ")" : "Chat";
            }
            if (matePlateText != null)
            {
                bool talk = voice.Now == CoopVoice.State.On && voice.MateTalking;
                matePlateText.color = talk ? Hud.Gold : Color.white;
                if (matePlate != null) matePlate.localScale = Vector3.one * (talk ? 1.0f + 0.06f * Mathf.Sin(Time.unscaledTime * 14) : 1f);
            }
        }

        void StartVoice()
        {
            voiceAsked = true;
            StartCoroutine(StartVoiceAfterMic());
        }

        System.Collections.IEnumerator StartVoiceAfterMic()
        {
            if (!Application.HasUserAuthorization(UserAuthorization.Microphone))
                yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);
            if (!Application.HasUserAuthorization(UserAuthorization.Microphone))
            {
                Toast("Voice chat needs the mic. Turn on Microphone for Pocket Pet in iPhone Settings.", true);
                yield break;
            }
            voice.Start(link != null ? link.Code : "", Save.name);
            float t = 0;
            while (voice.Now == CoopVoice.State.Starting && t < 20) { t += Time.unscaledDeltaTime; yield return null; }
            if (voice.Now == CoopVoice.State.On) Hud.Say("Voice chat is on. Say hi to " + MateName + "!", Pink, 3f);
            else if (voice.Now == CoopVoice.State.Failed) Toast(voice.Error, true);
            if (openTogether) RefreshTogether();
        }

        void StopVoice(bool remember)
        {
            if (remember) Save.voiceOff = true;
            voice.Stop();
            voiceAsked = false;
        }

        void MakeMicButton()
        {
            micButton = Hud.Pill(Hud.Root, "", new Color(0.08f, 0.09f, 0.14f, 0.82f), Color.white, 20, () =>
            {
                Sfx("ui_select_003", 0.4f);
                if (voice.Now == CoopVoice.State.On) voice.SetMuted(!voice.Muted);
                else if (voice.Now != CoopVoice.State.Starting) { Save.voiceOff = false; voice.SetMuted(false); StartVoice(); }
            });
            chatButton = Hud.Pill(Hud.Root, "Chat", new Color(0.08f, 0.09f, 0.14f, 0.82f), Color.white, 20, OpenChat);
            Ui.Place((RectTransform)chatButton.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, 84), new Vector2(150, 58));
            chatText = chatButton.GetComponentInChildren<Text>();
            Ui.Place((RectTransform)micButton.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, 150), new Vector2(150, 58));
            micText = micButton.GetComponentInChildren<Text>();
            Ui.Stretch(micText.rectTransform, 44, 8, 0, 0);
            micIcon = new GameObject("Mic", typeof(RectTransform)).AddComponent<Image>();
            micIcon.transform.SetParent(micButton.transform, false);
            micIcon.sprite = Ui.Circle; micIcon.raycastTarget = false;
            Ui.Place(micIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(18, 18));
        }

        /// The voice row on the Together page, under Meet up.
        void VoiceRow(RectTransform page, float y)
        {
            string label = voice.Now == CoopVoice.State.On ? (voice.Muted ? "Unmute mic" : "Mute mic")
                : voice.Now == CoopVoice.State.Starting ? "Voice starting..." : "Turn on voice chat";
            var b = Hud.Pill(page, label, voice.Now == CoopVoice.State.On ? new Color(1, 1, 1, 0.1f) : Hud.Mint, voice.Now == CoopVoice.State.On ? Color.white : Hud.Ink, 21, () =>
            {
                if (voice.Now == CoopVoice.State.On) voice.SetMuted(!voice.Muted);
                else if (voice.Now != CoopVoice.State.Starting) { Save.voiceOff = false; StartVoice(); }
                RefreshTogether();
            });
            Ui.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, y), new Vector2(252, 58));
            if (voice.Now == CoopVoice.State.On)
            {
                var off = Hud.Pill(page, "Voice off", new Color(1, 1, 1, 0.14f), Color.white, 21, () => { StopVoice(true); RefreshTogether(); });
                Ui.Place((RectTransform)off.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(264, y), new Vector2(252, 58));
            }
        }
    }
}
