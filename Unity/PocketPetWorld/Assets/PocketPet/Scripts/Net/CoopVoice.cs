#if UNITY_IOS || UNITY_ANDROID || UNITY_STANDALONE_OSX || UNITY_STANDALONE_WIN
using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Vivox;
using UnityEngine;

namespace PocketPet
{
    /// Voice chat for two-player play, on Unity's Vivox: both phones join one audio channel
    /// named after the pairing code. The mic can be muted; your partner's speech is reported
    /// so their name tag can light up while they talk.
    public class CoopVoice
    {
        public enum State { Off, Starting, On, Failed }
        public State Now { get; private set; } = State.Off;
        public string Error { get; private set; } = "";
        public bool Muted { get; private set; }
        public bool MateTalking => mate != null && mate.SpeechDetected;
        public bool MateHere => mate != null;

        string channel = "";
        VivoxParticipant mate;
        static bool inited, hooked;

        public async void Start(string code, string displayName)
        {
            if (Now == State.Starting || Now == State.On) return;
            Now = State.Starting; Error = "";
            channel = "pocketlife-" + Clean(code);
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
                if (!inited) { await VivoxService.Instance.InitializeAsync(); inited = true; }
                if (!hooked)
                {
                    hooked = true;
                    VivoxService.Instance.ParticipantAddedToChannel += Added;
                    VivoxService.Instance.ParticipantRemovedFromChannel += Removed;
                }
                await TryLogin(displayName);
                await VivoxService.Instance.JoinGroupChannelAsync(channel, ChatCapability.AudioOnly);
                if (Muted) VivoxService.Instance.MuteInputDevice(); else VivoxService.Instance.UnmuteInputDevice();
                Now = State.On;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PocketPet] Voice failed: " + e);
                Error = Friendly(e.Message);
                Now = State.Failed;
            }
        }

        static async Task TryLogin(string displayName)
        {
            try { await VivoxService.Instance.LoginAsync(new LoginOptions { DisplayName = Clean(displayName) }); }
            catch (Exception e) when (e.Message.IndexOf("already", StringComparison.OrdinalIgnoreCase) >= 0) { }
        }

        public async void Stop()
        {
            if (Now == State.Off) return;
            Now = State.Off;
            mate = null;
            try { await VivoxService.Instance.LeaveAllChannelsAsync(); } catch (Exception e) { Debug.LogWarning("[PocketPet] Voice leave: " + e.Message); }
        }

        public void SetMuted(bool muted)
        {
            Muted = muted;
            if (Now != State.On) return;
            try { if (muted) VivoxService.Instance.MuteInputDevice(); else VivoxService.Instance.UnmuteInputDevice(); }
            catch (Exception e) { Debug.LogWarning("[PocketPet] Mute: " + e.Message); }
        }

        void Added(VivoxParticipant p) { if (p != null && !p.IsSelf) mate = p; }
        void Removed(VivoxParticipant p) { if (p != null && p == mate) mate = null; }

        static string Clean(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var c in s ?? "") if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            return sb.Length > 0 ? sb.ToString() : "player";
        }

        static string Friendly(string m)
        {
            if (m.IndexOf("permission", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("microphone", StringComparison.OrdinalIgnoreCase) >= 0)
                return "The mic is blocked. Turn on Microphone for Pocket Pet in iPhone Settings.";
            if (m.IndexOf("network", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("connect", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Couldn't reach voice chat. Check your connection and try again.";
            return "Voice chat couldn't start. Try again in a moment.";
        }
    }
}
#else
namespace PocketPet
{
    /// Voice chat needs Vivox, which doesn't exist for Linux (the cloud screenshot build).
    public class CoopVoice
    {
        public enum State { Off, Starting, On, Failed }
        public State Now => State.Off;
        public string Error => "";
        public bool Muted => false;
        public bool MateTalking => false;
        public bool MateHere => false;
        public void Start(string code, string displayName) { }
        public void Stop() { }
        public void SetMuted(bool muted) { }
    }
}
#endif
