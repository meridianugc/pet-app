using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Going live on Glimmer. You sit at your desk and the camera becomes the webcam: chat
    /// scrolls up the side, hearts float, gifts pop. Every so often chat asks for something on
    /// the dial (with how many want it). Give them what they want and the hype climbs.
    public partial class Life
    {
        bool live;
        float liveT, liveRoundT, liveViewers, livePeak, liveHype, liveQuality, liveGifts, liveChatT, liveGiftT;
        int liveRound;
        bool liveStudio, liveSeated;
        Thing liveAt;
        RectTransform liveUi, liveChat;
        Text liveCount, liveTitle;
        Image liveHypeBar;
        readonly List<(RectTransform rt, float born)> liveLines = new List<(RectTransform, float)>();
        readonly List<(RectTransform rt, float born, float x)> liveHearts = new List<(RectTransform, float, float)>();
        const int LiveRounds = 5;
        const float LiveRoundSeconds = 10;

        static readonly string[] ChatNames = { "luna.bee", "kai_drives", "mapleqt", "jaybird22", "sunnyside", "rico_v", "neonnights", "pixelpaws", "itsmarcy", "bayboi", "palmgirl", "skylinesid", "pinecrest_pete", "glowup.gia", "noodle", "fastlane" };
        static readonly string[] ChatLines = { "hiiii", "first!", "love the setup", "what camera is that?", "W stream", "the lighting tho ✨", "you're so funny", "drop the fit details", "where was your last photo??", "how do I get famous like you", "say hi to chat!", "😂😂😂", "this is my comfort stream", "gift incoming!", "hi from Silver Bay", "can you say my name", "no way", "LET'S GO", "ok but the vibes", "been here since day one" };

        static readonly (string label, string icon, string chat)[] LiveAsks =
        {
            ("Answer questions", "speech-balloon", "Q&A!! Q&A!!"),
            ("Show your setup", "light-bulb", "show the setup pls"),
            ("Play a game", "video-game", "play something!!"),
            ("Sing a song", "microphone", "SING SING SING"),
            ("Do a giveaway", "wrapped-gift", "GIVEAWAY??"),
            ("Rate their outfits", "t-shirt", "rate my fit next"),
            ("Show Mochi", "dog-face", "WHERE IS MOCHI"),
            ("Shout out viewers", "megaphone", "shout me out!"),
        };

        void StartLive(Thing at, bool studio)
        {
            if (live || shooting) return;
            if (!Save.glimOn) { Save.glimOn = true; Save.glimFit = OutfitKey(); }
            live = true; liveAt = at; liveStudio = studio; liveSeated = false;
            liveT = 0; liveRound = 0; liveRoundT = 0; liveGifts = 0; livePeak = 0; liveChatT = 0; liveGiftT = 0;
            liveQuality = (studio && Save.glimGear.Contains(6) ? 1f : 0.6f) + GearSum(g => g.Stream, studio) / 100f;
            liveHype = Mathf.Clamp01(0.35f + liveQuality * 0.1f);
            liveViewers = 3;
            // Stay seated for the whole stream.
            You.Enqueue(at, new Act { Name = "Live on Glimmer", Minutes = 900, Pose = Pose.Sit, Move = "Type", Hidden = true, Hold = true }, true);
            modeKeep = Rig.Mode; boundsKeep = Rig.Bounds; focusKeep = Rig.Focus; followKeep = Rig.FollowTarget; yawKeep = Rig.Yaw; pitchKeep = Rig.Pitch; distKeep = Rig.Distance;
            fovKeep = Rig.Cam.fieldOfView; nearKeep = Rig.Cam.nearClipPlane;
            BuildLiveUi();
            Hud.Safe.gameObject.SetActive(false);
            Sfx("ui_open_002", 0.4f);
            if (Save.First("glimlive")) Toast("You're live! Chat will ask for things. Give the crowd what most of them want.");
        }

        void BuildLiveUi()
        {
            if (liveUi != null) Destroy(liveUi.gameObject);
            liveLines.Clear(); liveHearts.Clear();
            liveUi = Ui.Rect("Glimmer live", Hud.Root);
            Ui.Stretch(liveUi);
            var pill = Ui.Panel("Live", liveUi, new Color(0.9f, 0.2f, 0.25f), false, 3f);
            Ui.Place(pill.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -24), new Vector2(110, 46));
            var lt = Ui.Label("Text", pill.transform, "LIVE", 24, Color.white, true); Ui.Stretch(lt.rectTransform);
            var eye = Ui.Panel("Viewers", liveUi, new Color(0, 0, 0, 0.5f), false, 3f);
            Ui.Place(eye.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(148, -24), new Vector2(170, 46));
            Hud.Art(eye.transform, ActIcons.Art("eyes"), new Vector2(-55, 0), 34);
            liveCount = Ui.Label("Count", eye.transform, "3", 24, Color.white, true, TextAnchor.MiddleLeft);
            Ui.Place(liveCount.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(62, 0), new Vector2(100, 40));
            liveTitle = Ui.Label("Title", liveUi, Handle + " is live", 22, Color.white, true);
            Ui.Place(liveTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(700, 36));
            // Hype meter along the bottom left.
            var hb = Ui.Panel("Hype", liveUi, new Color(0, 0, 0, 0.5f), false, 3f);
            Ui.Place(hb.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 28), new Vector2(380, 64));
            Hud.Art(hb.transform, ActIcons.Art("fire"), new Vector2(-160, 0), 44);
            var track = Ui.Panel("Track", hb.transform, new Color(1, 1, 1, 0.15f), false, 4f);
            Ui.Place(track.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(64, 0), new Vector2(296, 18));
            liveHypeBar = Ui.Panel("Fill", track.transform, new Color(1, 0.5f, 0.25f), false, 4f);
            liveHypeBar.type = Image.Type.Filled; liveHypeBar.fillMethod = Image.FillMethod.Horizontal;
            Ui.Stretch(liveHypeBar.rectTransform);
            // Chat down the right side.
            liveChat = Ui.Rect("Chat", liveUi);
            Ui.Place(liveChat, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 24), new Vector2(460, 640));
            var end = Hud.Pill(liveUi, "End stream", new Color(0, 0, 0, 0.55f), Color.white, 20, () => EndLive(true));
            Ui.Place((RectTransform)end.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(190, 50));
        }

        void ChatLine(string who, string text, Color? color = null)
        {
            var row = Ui.Panel("Line", liveChat, new Color(0, 0, 0, 0.45f), false, 3f); row.raycastTarget = false;
            Ui.Place(row.rectTransform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(460, 46));
            var t = Ui.Label("Text", row.transform, "<b>" + who + "</b>  " + text, 19, color ?? Color.white, false, TextAnchor.MiddleLeft);
            t.supportRichText = true; Hud.Fit(t, 12);
            Ui.Stretch(t.rectTransform, 14, 10, 0, 0);
            liveLines.Add((row.rectTransform, Time.unscaledTime));
            while (liveLines.Count > 11) { if (liveLines[0].rt != null) Destroy(liveLines[0].rt.gameObject); liveLines.RemoveAt(0); }
        }

        void Heart(Color c)
        {
            var h = Ui.Rect("Heart", liveUi).gameObject.AddComponent<Image>();
            h.sprite = Icons.Get("heart"); h.color = c; h.raycastTarget = false;
            float x = UnityEngine.Random.Range(-60f, 60f);
            Ui.Place(h.rectTransform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-540 + x, 80), new Vector2(46, 46));
            liveHearts.Add((h.rectTransform, Time.unscaledTime, x));
        }

        void LiveTick()
        {
            if (!live) return;
            bool onIt = You.Current != null && You.Current.Thing == liveAt && You.Current.Act.Name == "Live on Glimmer";
            if (onIt) liveSeated = true;
            else if (liveSeated || liveT > 8) { EndLive(liveSeated); return; }
            float dt = Time.unscaledDeltaTime;
            liveT += dt;
            // The webcam: on top of the screen, looking back at you.
            var me = You.transform;
            var head = me.position + Vector3.up * 1.2f;
            var cam = head + me.forward * 0.85f + Vector3.up * 0.12f;
            if (liveT > 0.6f)
            {
                Rig.Mode = CameraRig.View.Scope;
                Rig.Cam.nearClipPlane = 0.05f; Rig.Cam.fieldOfView = 58;
                Rig.Cam.transform.SetPositionAndRotation(cam, Quaternion.LookRotation(head - cam));
            }
            bool asking = Hud.Busy;
            if (!asking) liveRoundT += dt;
            if (liveRoundT >= LiveRoundSeconds)
            {
                liveRoundT = 0; liveRound++;
                if (liveRound >= LiveRounds) { EndLive(true); return; }
                LiveAsk();
            }
            // The crowd follows the hype.
            float mates = mate != null && Linked && (mate.transform.position - me.position).magnitude < 4 ? 1.3f : 1f;
            float target = (4 + Save.glimFollowers * 0.02f) * (0.4f + liveHype) * liveQuality * mates;
            liveViewers = Mathf.Lerp(liveViewers, target, dt * 0.5f);
            livePeak = Mathf.Max(livePeak, liveViewers);
            if (liveCount != null) liveCount.text = Short(Mathf.RoundToInt(liveViewers));
            if (liveHypeBar != null) liveHypeBar.fillAmount = liveHype;
            liveHype = Mathf.Clamp01(liveHype - dt * 0.006f);

            liveChatT -= dt;
            if (liveChatT <= 0)
            {
                liveChatT = Mathf.Lerp(2.2f, 0.45f, Mathf.Clamp01(liveViewers / 400f)) * UnityEngine.Random.Range(0.7f, 1.3f);
                ChatLine(ChatNames[UnityEngine.Random.Range(0, ChatNames.Length)], ChatLines[UnityEngine.Random.Range(0, ChatLines.Length)]);
                if (UnityEngine.Random.value < 0.5f + liveHype * 0.4f) Heart(Color.HSVToRGB(UnityEngine.Random.Range(0.9f, 1.05f) % 1, 0.7f, 1));
            }
            liveGiftT -= dt;
            if (liveGiftT <= 0)
            {
                liveGiftT = UnityEngine.Random.Range(3f, 7f);
                if (UnityEngine.Random.value < Mathf.Clamp01(liveViewers * 0.01f) * (0.4f + liveHype))
                {
                    int amount = UnityEngine.Random.value < 0.08f ? Mathf.RoundToInt(Mathf.Clamp(liveViewers * 0.5f, 25, 2000)) : UnityEngine.Random.Range(1, 6) * (liveViewers > 200 ? 10 : 2);
                    liveGifts += amount;
                    ChatLine(ChatNames[UnityEngine.Random.Range(0, ChatNames.Length)], "sent a gift  🎁 $" + amount, Hud.Gold);
                    Sfx("ui_pluck_001", 0.35f);
                    for (int i = 0; i < 3; i++) Heart(Hud.Gold);
                }
            }
            for (int i = liveLines.Count - 1; i >= 0; i--)
            {
                var (rt, _) = liveLines[i];
                if (rt == null) { liveLines.RemoveAt(i); continue; }
                int up = liveLines.Count - 1 - i;
                rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, new Vector2(0, up * 54), dt * 10);
            }
            for (int i = liveHearts.Count - 1; i >= 0; i--)
            {
                var (rt, born, x) = liveHearts[i];
                float age = Time.unscaledTime - born;
                if (rt == null || age > 2.6f) { if (rt != null) Destroy(rt.gameObject); liveHearts.RemoveAt(i); continue; }
                rt.anchoredPosition = new Vector2(-540 + x + Mathf.Sin(age * 3 + x) * 20, 80 + age * 150);
                var img = rt.GetComponent<Image>(); var c = img.color; c.a = 1 - age / 2.6f; img.color = c;
            }
        }

        /// Chat wants something: four asks on the dial, with how much of chat wants each.
        void LiveAsk()
        {
            var pool = new List<int>();
            for (int i = 0; i < LiveAsks.Length; i++) if (i != 6 || (AtHome && Mochi != null && !MochiAway)) pool.Add(i);
            var picks = new List<int>();
            while (picks.Count < 4 && pool.Count > 0) { int j = UnityEngine.Random.Range(0, pool.Count); picks.Add(pool[j]); pool.RemoveAt(j); }
            var votes = new List<float>();
            float sum = 0;
            foreach (var _ in picks) { float v = UnityEngine.Random.Range(0.2f, 1f); votes.Add(v); sum += v; }
            int top = 0;
            for (int i = 0; i < votes.Count; i++) { votes[i] /= sum; if (votes[i] > votes[top]) top = i; }
            ChatLine(ChatNames[UnityEngine.Random.Range(0, ChatNames.Length)], LiveAsks[picks[top]].chat, new Color(0.7f, 0.9f, 1f));
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < picks.Count; i++)
            {
                int k = picks[i], rank = i; float share = votes[i];
                var a = LiveAsks[k];
                int cost = k == 4 ? Mathf.Max(50, Mathf.RoundToInt(Mathf.Min(5000, Save.glimFollowers * 0.01f))) : 0;
                items.Add(new RadialDial.Item
                {
                    Label = a.label, Icon = a.icon, Tag = Mathf.RoundToInt(share * 100) + "% of chat" + (cost > 0 ? " · $" + cost : ""),
                    Sub = rank == top ? "Most of chat wants this." : "Some of chat wants this.", Enabled = cost == 0 || CanBuy(Save, cost),
                    Pick = () => LiveDo(k, rank == top, share, cost),
                });
            }
            Hud.OpenDial("Chat wants...", items, new RadialDial.Options { Icon = "speech-balloon", Closed = () => { liveHype = Mathf.Clamp01(liveHype - 0.08f); ChatLine("chat", "ignored 😢", Hud.Muted); } });
        }

        void LiveDo(int k, bool top, float share, int cost)
        {
            float gain = top ? 0.22f : share > 0.25f ? 0.1f : 0.02f;
            switch (k)
            {
                case 0: GainXp(Skill.Charisma, 30); You.Hands?.Set(PocketPet.Gesture.Kind.Talk); break;
                case 1: gain += Save.glimGear.Count * 0.015f; You.Hands?.Set(PocketPet.Gesture.Kind.Point); break;
                case 2: You.Hands?.Set(PocketPet.Gesture.Kind.Type); Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + 6); break;
                case 3: gain += SkillLevel(Skill.Charisma) * 0.01f; You.Look.Play("victory", true); break;
                case 4: Spend(cost, "Stream giveaway"); gain += 0.3f; Burst(You.Head, Hud.Gold); break;
                case 5: GainXp(Skill.Creativity, 20); You.Hands?.Set(PocketPet.Gesture.Kind.Point); break;
                case 6: gain += 0.15f; break;
                case 7: GainXp(Skill.Charisma, 20); You.Hands?.Set(PocketPet.Gesture.Kind.Talk); break;
            }
            liveHype = Mathf.Clamp01(liveHype + gain);
            for (int i = 0; i < (top ? 6 : 2); i++) Heart(Color.HSVToRGB(UnityEngine.Random.Range(0.9f, 1.05f) % 1, 0.7f, 1));
            ChatLine(ChatNames[UnityEngine.Random.Range(0, ChatNames.Length)], top ? "YESSS 🔥" : "ok ok", top ? Hud.Mint : (Color?)null);
            Sfx(top ? "jingle_skill" : "ui_pluck_001", 0.35f);
        }

        void EndLive(bool summary)
        {
            if (!live) return;
            live = false;
            if (liveUi != null) Destroy(liveUi.gameObject);
            liveUi = null;
            Hud.Safe.gameObject.SetActive(true);
            Rig.Cam.fieldOfView = fovKeep; Rig.Cam.nearClipPlane = nearKeep;
            Rig.Mode = modeKeep == CameraRig.View.Scope ? CameraRig.View.Overview : modeKeep;
            Rig.Bounds = boundsKeep; Rig.Yaw = yawKeep; Rig.Pitch = pitchKeep; Rig.Distance = distKeep;
            Rig.Focus = You.transform.position; Rig.FollowTarget = followKeep ?? You.transform;
            Rig.Snap();
            if (You.Current != null && You.Current.Thing == liveAt) You.ResetAll();
            You.Hands?.Set(PocketPet.Gesture.Kind.None);
            if (liveT < 8) return;

            int peak = Mathf.RoundToInt(livePeak), gifts = Mathf.RoundToInt(liveGifts);
            int gain = Mathf.RoundToInt(livePeak * (0.2f + liveHype * 0.4f)) + 2;
            Save.glimFollowers += gain;
            Save.glimStreams++;
            Save.glimLastDay = Save.day;
            if (gifts > 0) { HustleEarn(gifts); Save.glimEarned += gifts; }
            Save.minute += 15 + liveRound * 15;
            Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + 20);
            Save.needs[(int)Need.Social] = Mathf.Min(100, Save.needs[(int)Need.Social] + 25);
            Save.needs[(int)Need.Energy] = Mathf.Max(Needs.Floor, Save.needs[(int)Need.Energy] - 8);
            GainXp(Skill.Charisma, 40 + liveRound * 10);
            CheckDeal(2);
            Save.Write();
            if (!summary) { Toast("Stream ended. +" + Short(gain) + " followers" + (gifts > 0 ? ", $" + gifts + " in gifts" : "") + "."); return; }

            Hud.OpenModal("Stream recap", new Vector2(760, 430), out var body);
            PicStat(body, new Vector2(0, 0), new Vector2(170, 190), "eyes", Short(peak), "Peak viewers");
            PicStat(body, new Vector2(180, 0), new Vector2(170, 190), "busts-in-silhouette", "+" + Short(gain), "New followers", Hud.Mint);
            PicStat(body, new Vector2(360, 0), new Vector2(170, 190), "wrapped-gift", "$" + gifts.ToString("N0"), "Gifts", Hud.Gold);
            PicStat(body, new Vector2(540, 0), new Vector2(170, 190), "fire", Mathf.RoundToInt(liveHype * 100) + "%", "Hype");
            var tip = Ui.Label("Tip", body, liveQuality < 1 ? "A Streaming PC and a Creator studio make streams look and sound pro, so more people stay." : "Great stream. More followers means bigger crowds next time.", 19, Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(tip.rectTransform, TopLeft, TopLeft, new Vector2(0, -210), new Vector2(710, 60));
            var ok = Hud.Pill(body, "Done", Hud.Mint, new Color(0.05f, 0.1f, 0.08f), 24, () => Hud.CloseModal());
            Ui.Place((RectTransform)ok.transform, TopLeft, TopLeft, new Vector2(0, -290), new Vector2(220, 62));
        }
    }
}
