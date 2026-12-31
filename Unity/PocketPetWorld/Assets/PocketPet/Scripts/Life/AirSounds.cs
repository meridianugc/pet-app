using UnityEngine;

namespace PocketPet
{
    /// What the airport sounds like: the murmur of the hall, announcements over the loudspeakers, the
    /// trains, and jets going over. Every one is a real recording (Resources/PocketPet/AirAudio, sources
    /// in CREDITS.txt there).
    public class AirSounds : MonoBehaviour
    {
        static AirSounds it;
        AudioSource room, train, cabin, speaker, once, below, ride; string rideClip = ""; float rideGoal;
        float wait = 12, jet = 25, trainGoal; int said = -1;
        static readonly string[] Calls = { "pa_final", "pa_luggage", "pa_french" };

        public static AudioClip Clip(string name) => Resources.Load<AudioClip>(name == "birds" ? "PocketPet/Places/birds" : "PocketPet/AirAudio/" + name);

        static AirSounds I
        {
            get
            {
                if (it != null) return it;
                it = new GameObject("Airport sounds").AddComponent<AirSounds>();
                AudioSource Source(string child, bool loop) { var g = new GameObject(child); g.transform.SetParent(it.transform, false); var s = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; s.loop = loop; s.volume = 0; return s; }
                it.room = Source("Hall", true); it.train = Source("Train", true); it.cabin = Source("Cabin", true); it.once = Source("Once", false); it.below = Source("Below", true); it.ride = Source("Ride", true); it.once.volume = 1;
                // The loudspeakers are up in the roof of a very big room.
                it.speaker = Source("Loudspeakers", false); it.speaker.volume = 0.55f;
                it.speaker.gameObject.AddComponent<AudioReverbFilter>().reverbPreset = AudioReverbPreset.Hangar;
                return it;
            }
        }

        /// How fast the train you're on is going, 0 to 1.
        public static void Train(float speed) => I.trainGoal = speed;
        public static void Chime() => I.once.PlayOneShot(Clip("chime"), 0.5f);

        /// The takeoff you watch from outside, and the hum of the cabin at cruise.
        public static void Takeoff() => I.once.PlayOneShot(Clip("takeoff"), 0.9f);
        public static void Cabin(bool on) { var s = I.cabin; if (on) { if (!s.isPlaying) { s.clip = Clip("cabin"); s.Play(); } } s.volume = on ? 0.35f : 0; if (!on) s.Stop(); }
        public static void StopJet() { if (it != null) it.once.Stop(); }

        /// One sound from under the airport.
        public static void Under(string name, float volume) { var c = Clip("under_" + name); if (c != null) I.once.PlayOneShot(c, volume); }
        /// The thing carrying you: the elevator, the belt, the tug, a cart. fast 0 to 1; 0 lets it die away.
        public static void Ride(string name, float fast)
        {
            var s = I; s.rideGoal = Mathf.Clamp01(fast); if (fast <= 0) return;
            if (s.rideClip != name) { s.rideClip = name; s.ride.Stop(); s.ride.clip = Clip("under_ride_" + name); }
            if (!s.ride.isPlaying && s.ride.clip != null) s.ride.Play(); s.ride.pitch = 0.7f + 0.4f * s.rideGoal;
        }

        /// Say the next announcement now.
        public static void Announce() => I.wait = 0;
        public static bool Speaking => it != null && it.speaker.isPlaying;
        public static bool Busy => it != null && it.room.isPlaying;

        static void Fade(AudioSource s, float goal, string clip)
        {
            s.volume = Mathf.MoveTowards(s.volume, goal, Time.unscaledDeltaTime * 0.6f);
            if (goal > 0 && !s.isPlaying) { if (s.clip == null) s.clip = Clip(clip); s.Play(); }
            else if (goal <= 0 && s.volume <= 0 && s.isPlaying) s.Stop();
        }

        /// Called every frame with the airport place you're in (null when you aren't in one).
        public static void Tick(Workplace w)
        {
            if (w == null && it == null) return;
            var s = I; if (s.ride.isPlaying) { s.ride.volume = Mathf.MoveTowards(s.ride.volume, s.rideGoal > 0 ? 0.15f + 0.5f * s.rideGoal : 0, Time.unscaledDeltaTime * 1.5f); if (s.ride.volume <= 0 && s.rideGoal <= 0) s.ride.Stop(); }
            string bed = w == null ? null : w.Id == "mine" || w.Id == "climb" ? "under_drip" : w.UnderLevel == 1 ? "under_works" : w.UnderLevel == 2 ? "under_drip" : w.UnderLevel == 3 ? "under_hum" : w.UnderLevel == 4 ? "under_club" : w.UnderLevel == 6 ? "birds" : w.UnderLevel == 7 ? "under_hangar" : w.UnderLevel == 8 ? "under_nest" : null;
            if (bed != null && s.below.clip != null && s.below.clip.name != bed) { s.below.Stop(); s.below.clip = null; }
            Fade(s.below, bed != null ? 0.32f : 0, bed ?? "under_works");
            bool hall = w != null && (w.Id == "greathall" || w.IsConcourse), quiet = w != null && (w.Id == "airbridge" || w.Id == "airtrain" || w.Id == "citytrain" || w.Id == "airport");
            Fade(s.room, hall ? 0.34f : quiet ? 0.14f : 0, "hall");
            if (w == null || w.Train == null && w.City == null) s.trainGoal = 0;
            Fade(s.train, s.trainGoal * 0.5f, "train");
            if (s.train.isPlaying) s.train.pitch = 0.75f + 0.25f * s.trainGoal;
            if (!hall) { s.wait = Mathf.Max(s.wait, 6); return; }
            // Another jet leaves: you hear it through the glass.
            s.jet -= Time.unscaledDeltaTime; if (s.jet <= 0) { s.jet = Random.Range(55f, 95f); s.once.PlayOneShot(Clip("takeoff_far"), 0.22f); }
            s.wait -= Time.unscaledDeltaTime;
            if (s.wait > 0 || s.speaker.isPlaying) return;
            s.said = (s.said + 1) % Calls.Length; s.speaker.clip = Clip(Calls[s.said]); s.speaker.Play();
            s.wait = Random.Range(38f, 70f);
        }
    }
}
