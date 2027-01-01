using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What makes a city feel like itself: Los Angeles is loud, jumpy and always filming; in Breckenridge nobody minds much and half
    /// of them are high; Texans tip their hat and stand their ground. The same minds (LifeMinds.cs), leaning another way, with their
    /// own words and their own things going on.
    public partial class Life
    {
        /// A lean to who they are, and how likely they are to be on something.
        struct Ways { public float Temper, Nerve, Social, Nosy, High; }

        internal static bool PlainCities;       // the test compares with and without
        static Ways WaysOf(int land, Vector3 at)
        {
            if (PlainCities) return default;
            switch (land)
            {
                case 0: case 1: return new Ways { Temper = 0.24f, Nerve = 0.04f, Social = 0.08f, Nosy = 0.3f, High = 0.14f };
                case 4: return new Ways { Temper = -0.42f, Nerve = 0.18f, Social = 0.25f, Nosy = -0.3f, High = 0.52f };
                case 3: return new Ways { Temper = 0.02f, Nerve = 0.3f, Social = 0.3f, Nosy = -0.05f };
                case 9: return Abroad.Here == Abroad.Italy ? new Ways { Temper = 0.16f, Social = 0.3f } : new Ways { Temper = -0.25f, Nerve = 0.05f, Social = -0.25f, Nosy = -0.1f };
                default: return default;
            }
        }

        // ---------- Their own words ----------

        static readonly Dictionary<string, string[]> LaWords = new Dictionary<string, string[]>
        {
            ["Put that thing away!"] = new[] { "Is this for a movie? Where's the camera?", "Do you know who I AM?", "I will end you on the internet!" },
            ["Gun! He's got a gun!"] = new[] { "GUN! Oh my god, GUN!", "I'm too famous to die!", "Not today! Not TODAY!" },
            ["Are you out of your mind?!"] = new[] { "I have a CALLBACK in ten minutes, you maniac!", "I got your plate! I got your PLATE!", "My lawyer is going to love you!", "Hit me! Go on! I need the money!" },
            ["Are you following me?"] = new[] { "Are you paparazzi? Back OFF!", "Stop following me! I'm live right now!" },
            ["Is that... blood?"] = new[] { "Oh, that makeup is incredible.", "Is that blood? That's going on my story." },
            ["Excuse me."] = new[] { "Move! I'm walking!", "Hello? People are trying to walk!" },
            ["You owe me an apology."] = new[] { "Say sorry! Say it to my followers!", "You want to go? Let's GO!" },
            ["Okay, okay! Take whatever you want."] = new[] { "Take the phone! Not the phone. Okay, take the phone!", "I have a pilot on Monday! Please!" },
        };
        static readonly Dictionary<string, string[]> HillWords = new Dictionary<string, string[]>
        {
            ["Put that thing away!"] = new[] { "Hey, man. Nobody needs that up here.", "That's a lot of energy for a Tuesday." },
            ["Gun! He's got a gun!"] = new[] { "Oh. Oh no. Okay. Going now.", "Whoa, whoa, whoa." },
            ["Are you out of your mind?!"] = new[] { "Whoa. Easy there, friend.", "Did that car just go by? Or did I?", "All good. All good, man.", "Slow down. Smell the trees." },
            ["Are you following me?"] = new[] { "Are we walking together? Cool.", "You lost, friend?" },
            ["Is that... blood?"] = new[] { "Rough run, huh? Happens to me too.", "You should put some snow on that." },
            ["Excuse me."] = new[] { "No rush, man.", "Just sneaking by you, friend." },
            ["You owe me an apology."] = new[] { "I just feel like we should talk about it.", "I forgive you, man. I really do." },
            ["Okay, okay! Take whatever you want."] = new[] { "You can have my gloves, man. They're warm.", "Okay. Breathe. Let's both breathe." },
        };
        static readonly Dictionary<string, string[]> TexasWords = new Dictionary<string, string[]>
        {
            ["Put that thing away!"] = new[] { "Son, you don't want to do that here.", "Mine's bigger. Put it away." },
            ["Are you out of your mind?!"] = new[] { "Who taught you to drive, a steer?", "This ain't the rodeo!" },
            ["Excuse me."] = new[] { "Pardon me.", "Coming through, friend." },
            ["Are you following me?"] = new[] { "Something I can help you with, friend?" },
        };
        static readonly string[] LaGrumbles = { "Do you MIND?", "Ew. Don't touch me.", "That's a four thousand dollar jacket!", "Did everybody see that? Did you SEE that?" };
        static readonly string[] HillGrumbles = { "Oh, my bad, man.", "You're good, you're good.", "Whoa. Hey there.", "No worries." };

        static Dictionary<string, string[]> WordsOf(int land) => PlainCities ? null : land <= 1 ? LaWords : land == 4 ? HillWords : land == 3 ? TexasWords : null;
        string[] InTheirWords(Mind m, string[] lines) { var w = WordsOf(LandAt(m.Who.transform.position)); return w != null && w.TryGetValue(lines[0], out var own) ? own : lines; }
        string Grumble(Avatar a) { int land = Abroad.Here != null && !PlainCities ? LandAt(a.transform.position) : 9; return Pick(land <= 1 ? LaGrumbles : land == 4 ? HillGrumbles : Grumbles); }

        // ---------- Their own things going on ----------

        float sceneAt; internal readonly Dictionary<string, int> scenes = new Dictionary<string, int>();
        static readonly string[] Rants = { "The pigeons work for the studios! Wake up!", "They moved the ocean two inches and NOBODY noticed!", "I was in a commercial once! ONCE!", "The traffic is a mood, people! It's a MOOD!", "Everybody here is an actor! Even the dogs!" };
        static readonly string[] Lives = { "What's up guys, we are LIVE!", "You guys, you will not BELIEVE what I'm seeing.", "Smash that heart if you love this city!" };
        static readonly string[] PhoneFights = { "No, YOU tell my agent!", "I said oat milk! OAT!", "I'm five minutes away. I'm in the car. I'm basically there!", "He did WHAT? With WHO?" };
        static readonly string[] Highs = { "Dude. The mountains are, like, breathing.", "Have you ever really looked at a pine tree?", "I forgot what I was doing. It's great.", "Is it snowing, or is that just me?" };
        static readonly string[] Shares = { "This is the good stuff, man.", "Pass it over, friend.", "We've been here for, what, an hour? A day?" };
        static readonly string[] GoodVibes = { "You have really good energy, man.", "Hey. I love your whole vibe.", "You look like somebody who needs a day off." };
        static readonly string[] Howdies = { "Howdy.", "Afternoon.", "How y'all doing?", "Nice day for it." };

        /// Now and then somebody near you is being very much from here.
        void CityLife(float step)
        {
            if (PlainCities || Abroad.Here == null || Time.time < sceneAt || Time.time - alarmAt < 20 || Save.wanted > 0 || InFight) return; int land = LandAt(MePos); if (land == 2 || land == 9) { sceneAt = Time.time + 10; return; }
            bool la = land <= 1; var near = new List<Mind>();
            foreach (var m in round) { if (m.Who == null || m.Sits || m.Who.Limp || Scared.On(m.Who) || Time.time < m.NextScene) continue; float d = Flat(m.Who.transform.position - MePos).magnitude; if (d > 4 && d < 30) near.Add(m); }
            sceneAt = Time.time + 2; if (near.Count == 0) return; var who = near[Random.Range(0, near.Count)]; if (land == 4 && who.High < 0.4f) { who = near.Find(m => m.High >= 0.4f); if (who == null) return; }
            Mind other = null; float best = 6; foreach (var m in near) { if (m == who) continue; float d = Flat(m.Who.transform.position - who.Who.transform.position).magnitude; if (d < best) { best = d; other = m; } }
            string kind = la ? OneOfThese("rant", "dance", "live", "phone", "run", "rant", "dance") : land == 4 ? OneOfThese("smoke", "gaze", "vibes", "snow", "sway", "smoke", "gaze") : "howdy";
            if (kind == "vibes" && Flat(who.Who.transform.position - MePos).magnitude > 14 || InCar && kind == "vibes") kind = "gaze";
            if (!Begin(kind, who, other)) return; scenes[kind] = scenes.TryGetValue(kind, out int n) ? n + 1 : 1;
            who.NextScene = Time.time + Random.Range(50f, 90); sceneAt = Time.time + (la ? Random.Range(6f, 13) : land == 4 ? Random.Range(8f, 16) : Random.Range(18f, 35));
        }
        static string OneOfThese(params string[] kinds) => kinds[Random.Range(0, kinds.Length)];

        bool Begin(string kind, Mind m, Mind other)
        {
            var a = m.Who; Acting s; bool la = LandAt(a.transform.position) <= 1;
            switch (kind)
            {
                case "rant": s = Acting.Start(a, Acting.Doing.Rant, 15, null, a.transform.position + a.transform.forward); if (s == null) return false; StartCoroutine(Keeps(m, Acting.Doing.Rant, 4.2f, Rants)); break;
                case "dance": s = Acting.Start(a, Acting.Doing.Dance, 13, null, a.transform.position + a.transform.forward); if (s == null) return false; if (other != null) Acting.Start(other.Who, Acting.Doing.Film, 11, a.transform); return true;
                case "sway": s = Acting.Start(a, Acting.Doing.Sway, 14, null, a.transform.position + a.transform.forward); return s != null;
                case "live": s = Acting.Start(a, Acting.Doing.Film, 11, null, a.transform.position + a.transform.forward); if (s == null) return false; StartCoroutine(Keeps(m, Acting.Doing.Film, 5, Lives)); return true;
                case "phone": s = Acting.Start(a, Acting.Doing.Call, 13, null, a.transform.position + a.transform.forward); if (s == null) return false; StartCoroutine(Keeps(m, Acting.Doing.Call, 4.5f, PhoneFights)); return true;
                case "run": s = Acting.Start(a, Acting.Doing.Bolt, 4, null, a.transform.position + a.transform.forward); if (s == null) return false; Say(m, "I'm LATE! I'm so LATE!", "He's got my SCRIPT!", "I GOT THE PART! I GOT THE PART!"); break;
                case "smoke":
                    s = Acting.Start(a, Acting.Doing.Smoke, 18, other != null ? other.Who.transform : null, a.transform.position + a.transform.forward); if (s == null) return false; if (other != null && Acting.Start(other.Who, Acting.Doing.Smoke, 17, a.transform) != null) other.High = Mathf.Max(other.High, 0.6f); StartCoroutine(Keeps(m, Acting.Doing.Smoke, 7, Shares)); return true;
                case "gaze": s = Acting.Start(a, Acting.Doing.Gaze, 12, null, a.transform.position + Quaternion.Euler(0, Random.Range(-90f, 90), 0) * a.transform.forward * 30); if (s == null) return false; StartCoroutine(Keeps(m, Acting.Doing.Gaze, 7, Highs)); return true;
                case "snow": s = Acting.Start(a, Acting.Doing.Lie, 11, null, a.transform.position + a.transform.forward); if (s == null) return false; StartCoroutine(Keeps(m, Acting.Doing.Lie, 6, Highs)); return true;
                case "vibes": s = Acting.Start(a, Acting.Doing.Greet, 9, You.transform); if (s == null) return false; s.Reached = _ => Say(m, true, GoodVibes); return true;
                case "howdy": s = Acting.Start(a, Acting.Doing.Wave, 1.8f, You.transform); if (s == null) return false; Say(m, Howdies); return true;
                default: return false;
            }
            // In Los Angeles somebody always films it.
            if (la && other != null && other.Nosy > 0.4f) Acting.Start(other.Who, other.Nosy > 0.65f ? Acting.Doing.Film : Acting.Doing.Stare, 6, a.transform);
            return true;
        }

        /// Keeps talking while they're at it.
        System.Collections.IEnumerator Keeps(Mind m, Acting.Doing what, float every, string[] lines)
        {
            yield return new WaitForSeconds(1); int i = Random.Range(0, lines.Length);
            while (m.Who != null && Acting.Of(m.Who)?.Now == what) { if (Flat(m.Who.transform.position - MePos).sqrMagnitude < 13 * 13) Say(m, lines[i++ % lines.Length]); yield return new WaitForSeconds(every); }
        }

        /// Somebody who's high, and something loud: it takes them a moment, or it doesn't reach them at all.
        bool Mellow(Mind m, Vector3 at)
        {
            if (m.High < 0.4f || Random.value > m.High) return false; if (Acting.Start(m.Who, Acting.Doing.Gaze, Random.Range(3f, 6), null, at) == null) return false; Say(m, "Whoa. Fireworks?", "Did you hear that? Or was it in my head?", "That was loud, man."); return true;
        }

        /// Puts the joint between their fingers.
        static GameObject Joint(Transform hand)
        {
            var g = FolkKit(null, "Joint", k => { k.Tube(Mt("#EFE9DC", 0.1f), new Vector3(0, 0, 0), new Vector3(0, 0, 0.075f), 0.005f); k.Tube(Shapes.Glow(Shapes.Hex("#FF7A2E")), new Vector3(0, 0, 0.075f), new Vector3(0, 0, 0.083f), 0.0052f); }); IntoHand(g, hand); return g;
        }
        internal static void Joint(Avatar a, Acting s, ref GameObject joint, ref ParticleSystem puff)
        {
            if (joint == null && a.Hand != null) joint = Joint(a.Hand); var mouth = Vector3.up * 1.6f;
            if (puff == null) { puff = Cloud("Smoke", mouth, s.transform, false, 24); var m = puff.main; m.loop = false; var e = puff.emission; e.enabled = false; m.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.3f); m.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f); m.gravityModifier = -0.02f; m.startColor = new Color(0.86f, 0.88f, 0.9f, 0.34f); }
        }
    }
}
