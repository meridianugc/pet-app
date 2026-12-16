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

        void VoiceTick()
        {
            bool linked = Linked && mate != null;
            if (linked && !Save.voiceOff && voice.Now == CoopVoice.State.Off && !voiceAsked && !Shooting) StartVoice();
            if (!linked && voice.Now != CoopVoice.State.Off && link == null) voice.Stop();
            bool show = voice.Now == CoopVoice.State.On && linked;
            if (show && micButton == null) MakeMicButton();
            if (micButton != null && micButton.gameObject.activeSelf != show) micButton.gameObject.SetActive(show);
            if (micButton != null && show)
            {
                micText.text = voice.Muted ? "Muted" : "Mic on";
                micIcon.color = voice.Muted ? Hud.Coral : Hud.Mint;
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
                voice.SetMuted(!voice.Muted);
                Sfx("ui_select_003", 0.4f);
            });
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
