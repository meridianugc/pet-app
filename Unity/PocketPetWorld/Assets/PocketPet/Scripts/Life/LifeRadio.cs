using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The car radio: six stations that keep broadcasting while you're elsewhere on the dial, DJs who talk about what you
    /// just did, ads for the businesses you own, and a morning show with last night's news, which is mostly you.
    /// Tap the radio for the next station, hold it for all six. It only plays in a car, boat or on a motorcycle.
    public partial class Life
    {
        AudioSource radio, hiss; ResourceRequest radioLoad; int radioOn = -1; float radioTalk, radioGap, radioVol, radioTunedAt, radioSpoke = -999, radioWatch;
        readonly Queue<string> radioLines = new Queue<string>(); bool radioIntro; int radioSaid, radioAdAt = -1, radioWildDay = -1; float radioWildAt = -99;
        string radioFresh, radioFreshWhat; int radioTold;      // the last thing you did, and what the DJ already covered
        readonly int[] radioNews = { -1, -1, -1, -1, -1, -1 };
        internal readonly List<string> RadioSpoken = new List<string>();      // for the test tour
        internal AudioSource RadioSource => radio;

        bool RadioHere => InCar && MyCar != null && MyCar.isActiveAndEnabled && !GpOn && (!riding || OnMoto);
        Station Tuned => radioOn >= 0 ? Station.All[radioOn] : null;

        void RadioTick()
        {
            RadioWatch();
            bool here = RadioHere;
            int want = here ? Mathf.Clamp(Save.radio, -1, Station.All.Length - 1) : -1;
            if (want != radioOn) RadioTune(want);
            Dash.Radio(here ? Tuned : null, here, radio, radioTalk > Time.unscaledTime && radioSaid > 0 && RadioSpoken.Count > 0 ? RadioSpoken[RadioSpoken.Count - 1] : null);
            if (radioOn < 0) return;
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime; var s = Tuned;
            if (radioLoad != null)
            {
                if (!radioLoad.isDone) return;
                var clip = radioLoad.asset as AudioClip; radioLoad = null;
                if (clip == null) { radioGap = now + 5; NextSong(s); return; }
                radio.clip = clip; radio.volume = 0; radio.Play();
                float at = s.At; if (s.LeftAt >= 0) at += now - s.LeftAt; s.LeftAt = -1;
                if (at > 1 && at < clip.length - 6) radio.time = at;
                else if (at >= clip.length - 6) { NextSong(s); return; }
            }
            if (radio.clip == null || (!radio.isPlaying && radio.clip.loadState != AudioDataLoadState.Loading))
            {
                // Between songs: that's when a DJ earns the money.
                if (now < radioGap) return;
                if (radio.clip != null) NextSong(s); else { radioLoad = Resources.LoadAsync<AudioClip>("PocketPet/" + s.Songs[s.Song]); }
                return;
            }
            // The DJ talks over the quiet start of a song, and the music steps back while they do.
            bool talking = now < radioTalk;
            if (!talking && radioLines.Count > 0) { RadioSay(s, radioLines.Dequeue()); talking = true; }
            else if (!talking)
            {
                if (radioIntro && now - radioTunedAt > 1.2f) { radioIntro = false; Break(s, false); }
                else if (radioFresh != null && now > radioWildAt + 5 && now - radioSpoke > 45) { var f = Station.Did[radioFresh].now; radioLines.Enqueue(string.Format(f[Random.Range(0, f.Length)], radioFreshWhat)); radioFresh = null; }
            }
            float vol = Save.radioLow ? 0.3f : 0.55f; if (talking) vol *= 0.28f;
            radioVol = Mathf.MoveTowards(radioVol, vol, dt * 0.9f); radio.volume = radioVol;
        }

        void RadioTune(int to)
        {
            float now = Time.unscaledTime;
            if (radio == null)
            {
                radio = gameObject.AddComponent<AudioSource>(); radio.playOnAwake = false; radio.spatialBlend = 0; radio.priority = 32; radio.ignoreListenerPause = false;
                hiss = gameObject.AddComponent<AudioSource>(); hiss.playOnAwake = false; hiss.spatialBlend = 0; hiss.volume = 0.35f; hiss.clip = Resources.Load<AudioClip>("PocketPet/Radio/static");
            }
            bool was = radioOn >= 0;
            if (was)
            {
                var old = Tuned; old.At = radio.clip != null && radio.isPlaying ? radio.time : 0; old.LeftAt = now;
                if (now < radioTalk) Voice.Stop();
            }
            RadioDrop(); radioLoad = null; radioLines.Clear(); radioTalk = 0; radioVol = 0; radioOn = to;
            if (to < 0) return;
            if (was) { if (hiss.clip != null) hiss.Play(); }
            radioTunedAt = now; radioIntro = true; radioGap = 0;
            radioLoad = Resources.LoadAsync<AudioClip>("PocketPet/" + Tuned.Songs[Tuned.Song]);
        }

        void RadioDrop()
        {
            if (radio == null || radio.clip == null) return;
            var c = radio.clip; radio.Stop(); radio.clip = null; Resources.UnloadAsset(c);
        }

        void NextSong(Station s)
        {
            RadioDrop(); s.Song = (s.Song + 1) % s.Songs.Length; s.At = 0; s.LeftAt = -1; radioVol = 0.12f;
            Break(s, true);
            radioLoad = Resources.LoadAsync<AudioClip>("PocketPet/" + s.Songs[s.Song]);
        }

        /// What the DJ says next: what you just did, the morning news, an ad, or whatever's on their mind.
        void Break(Station s, bool betweenSongs)
        {
            string Any(string[] from) => from[Random.Range(0, from.Length)];
            int i = System.Array.IndexOf(Station.All, s), hour = (int)(Save.minute / 60);
            if (!betweenSongs || Random.value < 0.4f) radioLines.Enqueue(Any(s.Hello));
            var news = hour >= 5 && hour < 12 && radioNews[i] != Save.day ? LastNight() : null;
            if (radioFresh != null) { radioLines.Enqueue(string.Format(Any(Station.Did[radioFresh].now), radioFreshWhat)); radioFresh = null; }
            else if (news != null && news.Count > 0)
            {
                radioNews[i] = Save.day; radioLines.Enqueue("It's " + (hour % 12 == 0 ? 12 : hour % 12) + (hour < 12 ? " in the morning" : " o'clock") + ". Here's what happened last night.");
                foreach (var n in news) radioLines.Enqueue(n);
                radioLines.Enqueue(Weather.Rain > 0.12f ? "And it's raining. Wipers on, everybody." : "And that's the news. The sky is doing its job today.");
            }
            else if (RaceHours && Save.nightBusted != NightNo && Random.value < 0.35f) radioLines.Enqueue("Word is, there are headlights in " + MeetPlaces[MeetPlace].name + " tonight. You didn't hear it from me.");
            else if (betweenSongs && Random.value < 0.6f) radioLines.Enqueue(RadioAd());
            else if (betweenSongs) radioLines.Enqueue(Weather.Rain > 0.12f && Random.value < 0.4f ? "It's wet out there. Brake early, and don't be a hero." : s.Chat[radioTold++ % s.Chat.Length]);
            if (betweenSongs) radioLines.Enqueue(string.Format(Any(s.Next), s.Titles[s.Song]));
        }

        /// Ads take turns through everything you own; a business you don't have yet never gets one.
        string RadioAd()
        {
            var mine = new List<string>();
            foreach (var b in Save.empire.owned)
            {
                if (Station.Ads.TryGetValue(b.id, out var line)) { mine.Add(line); continue; }
                var d = Ceo.Def(b.id); if (d != null && d.Items != null && d.Items.Length > 0) mine.Add(d.Name + ". " + d.Items[Random.Range(0, d.Items.Length)].Item1 + ", and a smile. The smile is free.");
            }
            if (Save.salonOwned) mine.Add("The salon on Main Street. Come in as you are. Leave as somebody your friends have questions about.");
            if (Save.lounge) mine.Add("The lounge is open tonight. Low lights, loud band, and a doorman who remembers your face. Behave.");
            radioAdAt++;
            if (mine.Count == 0 || radioAdAt % 4 == 3) return Station.OtherAds[radioAdAt / 4 % Station.OtherAds.Length];
            return mine[radioAdAt % mine.Count];
        }

        void RadioSay(Station s, string line)
        {
            radioSpoke = Time.unscaledTime; radioTalk = radioSpoke + 0.7f + line.Length / (14.5f * s.Rate); radioSaid++;
            RadioSpoken.Add(line); if (RadioSpoken.Count > 60) RadioSpoken.RemoveAt(0);
            Voice.Say(line, s.Female, s.Voice, s.Pitch, s.Rate, 0.9f);
        }

        // ---------- What there is to talk about ----------

        /// You did something worth a mention. The news remembers it until tomorrow; the DJ gets to it in a few seconds.
        internal void RadioHears(string what, string detail = null)
        {
            if (what == null || !Station.Did.ContainsKey(what)) return;
            detail ??= Town != null ? Town.District((InCar && MyCar != null ? MyCar.transform : You.transform).position) : "town";
            if (string.IsNullOrEmpty(detail)) detail = "town";
            string start = Save.day + "|" + what + "|"; Save.radioDid.RemoveAll(d => d.StartsWith(start)); Save.radioDid.Add(start + detail);
            while (Save.radioDid.Count > 12) Save.radioDid.RemoveAt(0);
            if (Time.unscaledTime - radioWildAt < 40 && radioFresh == null) return;       // one remark at a time
            radioFresh = what; radioFreshWhat = detail; radioWildAt = Time.unscaledTime;
        }

        /// Up to three stories from yesterday, or from after midnight.
        List<string> LastNight()
        {
            var said = new List<string>();
            for (int i = Save.radioDid.Count - 1; i >= 0 && said.Count < 3; i--)
            {
                var p = Save.radioDid[i].Split('|');
                if (p.Length < 3 || !int.TryParse(p[0], out int day) || day != Save.day - 1 || !Station.Did.TryGetValue(p[1], out var lines)) continue;
                said.Add(string.Format(lines.news[Random.Range(0, lines.news.Length)], p[2]));
            }
            return said;
        }

        int[] radioSeen;
        /// Things nobody calls in about: they show up in your own numbers.
        void RadioWatch()
        {
            if ((radioWatch -= Time.unscaledDeltaTime) > 0) return;
            radioWatch = 1.5f;
            var now = new[] { Save.shootouts, Save.arrests, Save.knockouts, Save.fleet.Count, Save.motos.Count, Save.empire.owned.Count, Save.careerLevel };
            if (radioSeen != null)
            {
                if (now[0] > radioSeen[0]) RadioHears("shootout");
                if (now[1] > radioSeen[1]) RadioHears("arrest");
                if (now[2] > radioSeen[2]) RadioHears("knockout");
                if (now[3] > radioSeen[3]) { int m = Save.fleet[now[3] - 1].model; if (m >= 0 && m < Car.Lineup.Length) RadioHears("new car", Car.Lineup[m].Name); }
                if (now[4] > radioSeen[4]) { int m = Save.motos[now[4] - 1].model; if (m >= 0 && m < Motorcycles.All.Length) RadioHears("new bike", Motorcycles.All[m].Name); }
                if (now[5] > radioSeen[5]) { var d = Ceo.Def(Save.empire.owned[now[5] - 1].id); if (d != null) RadioHears("new business", d.Name); }
                if (now[6] > radioSeen[6]) RadioHears("promotion");
            }
            radioSeen = now;
        }

        // ---------- The dial ----------

        void RadioNext()
        {
            Save.radio = Save.radio >= Station.All.Length - 1 ? -1 : Save.radio + 1;
            if (Save.First("radio")) Toast("Hold the radio to see every station.");
            if (!Shooting) Save.Write();
        }

        internal void RadioDial()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < Station.All.Length; i++)
            {
                int k = i; var s = Station.All[i];
                items.Add(new RadialDial.Item { Label = s.Name, Sub = s.Freq + " with " + s.Dj, Art = s.Badge, Tint = s.Color, Current = Save.radio == i, Pick = () => { Save.radio = k; if (!Shooting) Save.Write(); } });
            }
            items.Add(new RadialDial.Item { Label = "Off", Sub = "Just the engine", Icon = "cross-mark", Current = Save.radio < 0, Pick = () => { Save.radio = -1; if (!Shooting) Save.Write(); } });
            Hud.OpenDial("Radio", items, new RadialDial.Options { Icon = "headphone" });
        }
    }
}
