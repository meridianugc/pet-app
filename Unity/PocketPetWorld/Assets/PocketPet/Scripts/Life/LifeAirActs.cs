using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What comes over during a show, never in any order: loops, rolls down the runway, two planes that miss each other by a
    /// wing, a heart drawn in smoke, a pair of Mustangs going by at your eye level. And your own planes, when you send them.
    public partial class Life
    {
        /// One plane doing one thing: where it is at each moment, and which way is up for it.
        class Flyer { public Transform T; public Func<float, (Vector3 at, Vector3 up)> Way; public AudioSource Sound; public float From; public bool Slow; public string Said; }
        class ShowAct { public readonly List<Flyer> All = new List<Flyer>(); public float T, Len, Cheer = -1; public string Say; }
        ShowAct act; ShowAct passing; int lastAct = -1;

        void ActsDown() { foreach (var a in new[] { act, passing }) if (a != null) foreach (var f in a.All) if (f.T != null) FreePlane(f.T); act = passing = null; }

        Flyer Send(ShowAct a, string id, Jet.Livery paint, float from, Func<float, (Vector3, Vector3)> way, Color? smoke = null)
        {
            Airframe.Flown = true; var s = AirSpec.Of(id); var t = Airframe.Parked(transform, s.Name + " in the air", new Vector3(0, -900, 0), 0, s, paint); Airframe.Flown = false; var f = new Flyer { T = t, Way = way, From = from }; if (smoke is Color c) SmokeOn(t, new Vector3(0, 0.6f, -s.Length * 0.35f), c, 700);
            var src = f.Sound = t.gameObject.AddComponent<AudioSource>(); bool jets = !s.Piston && s.Power != AirSpec.Drive.Nose && s.Power != AirSpec.Drive.Props; src.clip = jets ? AirSounds.Clip("takeoff") : CarSound.Clip("propeller"); src.loop = true; src.spatialBlend = 1; src.dopplerLevel = 0.8f; src.minDistance = jets ? 60 : 26; src.maxDistance = 1500; src.volume = 0.9f; src.pitch = id == "p51" || id == "geebee" ? 0.82f : 1.05f; if (src.clip != null) { src.time = src.clip.length * (jets ? 0.4f : UnityEngine.Random.value * 0.8f); src.Play(); } a.All.Add(f); return f;
        }

        /// Straight along the crowd, rolling as told; positive speed goes north.
        static Func<float, (Vector3, Vector3)> Along(float x, float y, float speed, float when, Func<float, float> roll) => t => { float z = 2060 + (t - when) * speed, r = roll(t - when) * Mathf.Deg2Rad, e = Mathf.Sign(speed); return (new Vector3(x, y, z), new Vector3(Mathf.Sin(r) * e, Mathf.Cos(r), 0)); };
        static float Step(float t, float at, float over) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(at, at + over, t));

        ShowAct NextAct(int which)
        {
            var a = new ShowAct(); var white = Color.white; var red = Shapes.Hex("#FF7A6B"); var blue = Shapes.Hex("#7FB8FF"); int dir = Luck() < 0.5f ? -1 : 1; float x = Town.FieldRunX + UnityEngine.Random.Range(8f, 40f); switch (which)
            {
                case 0:      // a loop, or two of them joined up
                {
                    int loops = Luck() < 0.5f ? 1 : 2; float v = 62, R = UnityEngine.Random.Range(62f, 88f), when = 13, round = 2 * Mathf.PI * R / v, low = 48; Send(a, "extra", ShowPaint("extra"), 0, t => { float u = t - when; if (u < 0) return (new Vector3(x, low, 2060 + u * v * dir), Vector3.up); if (u > loops * round) return (new Vector3(x, low + Mathf.Max(0, u - loops * round - 4) * 9, 2060 + (u - loops * round) * v * dir), Vector3.up); float g = u / R * v; return (new Vector3(x, low + R - Mathf.Cos(g) * R, 2060 + Mathf.Sin(g) * R * dir), new Vector3(0, Mathf.Cos(g), -Mathf.Sin(g) * dir)); }, white); a.Len = when + loops * round + 15; a.Cheer = when + loops * round; a.Say = Pick("\"All the way over. And he's smiling, I can tell from here.\"", "\"Your lunch would not enjoy that.\""); break;
                }
                case 1:      // rolls, low, down the runway
                {
                    int turns = UnityEngine.Random.Range(2, 5); bool stops = Luck() < 0.5f; float y = UnityEngine.Random.Range(22f, 40f); Send(a, "pitts", ShowPaint("pitts"), 0, Along(x, y, 58 * dir, 12, u => stops ? 90 * (Step(u, -3, 0.3f) + Step(u, -1.5f, 0.3f) + Step(u, 0, 0.3f) + Step(u, 1.5f, 0.3f)) : 360 * turns * Mathf.InverseLerp(-1.4f * turns, 1.4f * turns, u)), red); a.Len = 26; a.Cheer = 13; a.Say = stops ? "\"Count them. One. Two. Three. Four.\"" : "\"Round and round and round she goes.\""; break;
                }
                case 2:      // straight at each other
                {
                    foreach (int e in new[] { -1, 1 }) Send(a, e < 0 ? "pitts" : "extra", ShowPaint(e < 0 ? "pitts" : "extra"), 0, Along(x + e * 7, 34, 66 * e, 13, u => 90 * e * (Step(u, -0.8f, 0.5f) - Step(u, 0.7f, 0.5f))), e < 0 ? red : blue); a.Len = 27; a.Cheer = 13.4f; a.Say = Pick("\"They do talk about it beforehand. I'm told.\"", "\"Don't. Look. Away.\""); break;
                }
                case 3:      // a heart
                {
                    foreach (int e in new[] { -1, 1 }) { Vector3 H(float g) { float s = Mathf.Sin(g); return new Vector3(1900, 190 + 7.2f * (13 * Mathf.Cos(g) - 5 * Mathf.Cos(2 * g) - 2 * Mathf.Cos(3 * g) - Mathf.Cos(4 * g)), 2060 + e * 7.2f * 16 * s * s * s); } Send(a, "extra", ShowPaint("extra"), 0, t => { if (t < 9) { var from = new Vector3(1900, 60, 2060 + e * -520); var to = H(Mathf.PI); float u = t / 9; return (Vector3.Lerp(from, to, u) + Vector3.down * Mathf.Sin(u * Mathf.PI) * 24, Vector3.up); } if (t < 23) { float g = Mathf.PI * (1 - (t - 9) / 14); return (H(g), new Vector3(0, 0.3f, -e)); } return (H(0) + new Vector3(40 * (t - 23), 10 * (t - 23), e * 22 * (t - 23)), Vector3.up); }, Shapes.Hex("#FF8FA3")); } a.Len = 34; a.Cheer = 22; a.Say = Pick("\"Somebody out there knows who that's for.\"", "\"Aww. Tough pilots. Very tough.\""); break;
                }
                case 4:      // two Mustangs, low and very fast
                {
                    for (int i = 0; i < 2; i++) { int n = i; Send(a, "p51", ShowPaint("p51", i == 0 ? 0 : 3), i * 0.35f, Along(x + i * 14, 17 + i * 5, 112 * dir, 9, u => 8 * Mathf.Sin(u + n)), null); } a.Len = 19; a.Cheer = 9.5f; a.Say = Pick("\"You don't hear that. You feel it.\"", "\"Eighty years old and nobody's told her.\""); break;
                }
                default:      // a slow old lady, for the grandparents
                {
                    Send(a, "dc3", new Jet.Livery { Name = "", Body = "#D7DBE1", Belly = "#C9CED4", Tail = "#1F4E8C", Stripe = "#1F4E8C", Engine = "#1F4E8C", Text = "#1F4E8C" }, 0, Along(x + 20, 52, 44 * dir, 17, u => 14 * Mathf.Sin(u * 1.4f) * Mathf.Clamp01(1 - Mathf.Abs(u) / 6)), null); a.Len = 36; a.Cheer = 17; a.Say = "\"She waves her wings at anybody who learned to fly in her. There's a few of you.\""; break;
                }
            }
            return a;
        }

        void ActsTick(float dt, Vector3 me, bool racing)
        {
            float d = Flat(me - PocketPet.Town.ShowIn).magnitude; if (act == null) { if (!racing && !InPlane && passing == null && d < 900 && (showAct -= dt) <= 0) { int n; do n = UnityEngine.Random.Range(0, 6); while (n == lastAct); lastAct = n; act = NextAct(n); } }
            else if (RunAct(act, dt, d < 330) || racing) { foreach (var f in act.All) if (f.T != null) FreePlane(f.T); act = null; showAct = UnityEngine.Random.Range(7f, 48f); }
            if (passing != null && RunAct(passing, dt, true)) { foreach (var f in passing.All) if (f.T != null) FreePlane(f.T); passing = null; showAct = 10; PassedOver(); }
            if (!racing && d < 120 && (showTalk -= dt) <= 0) { showTalk = UnityEngine.Random.Range(40f, 95f); if (act == null && passing == null) Hud.Say(Pick("\"Would the owner of a blue pickup please... no, it's fine. It's fine now.\"", "\"The ribs are down to the last hundred pounds, people.\"", "\"If you've lost a small boy called Wyatt, he's up here and he's eaten my lunch.\"", "\"Signing in for the pylon race at the blue and white tent.\"", "\"The balloon is tied down. We checked. We checked twice.\"", "\"Look at that sky. I ordered that.\""), Color.white, 4.5f); }
        }

        /// Moves everybody in it along. True when it's over.
        bool RunAct(ShowAct a, float dt, bool near)
        {
            a.T += dt; foreach (var f in a.All)
            {
                float t = a.T - f.From; if (t < 0 || f.T == null) continue; var (at, up) = f.Way(t); var (next, _) = f.Way(t + 0.06f); var way = next - at; if (way.sqrMagnitude < 1e-5f) continue; if (Vector3.Cross(way, up).sqrMagnitude < 1e-6f) up = Vector3.forward; var want = Quaternion.LookRotation(way, up); bool fresh = f.T.position.y < -500; f.T.SetPositionAndRotation(at, fresh ? want : Quaternion.Slerp(f.T.rotation, want, 1 - Mathf.Exp(-dt * 12)));
                if (f.Said != null && at.z > 1840) { if (near) Hud.Say(f.Said, Color.white, 4.2f); f.Said = null; }
            }
            if (a.Say != null && near && a.T > a.Cheer - 5) { Hud.Say(a.Say, Color.white, 4); a.Say = null; } if (a.Cheer >= 0 && a.T > a.Cheer) { a.Cheer = -1; if (near) ShowCheer(0.55f); } return a.T > a.Len;
        }

        // ---------- Your own, nose to tail ----------

        List<OwnedPlane> Parade() { var l = new List<OwnedPlane>(); foreach (var p in Save.planes) if (p.shopDay <= Save.day && p.trip == null && p.land == "") l.Add(p); l.Sort((a, b) => a.Spec.Length.CompareTo(b.Spec.Length)); while (l.Count > 6) l.RemoveAt(l.Count / 2 - 1); return l; }

        void FlyPast()
        {
            var l = Parade(); if (l.Count == 0 || passing != null) return; if (act != null) { foreach (var f in act.All) if (f.T != null) FreePlane(f.T); act = null; } var a = new ShowAct(); float from = 0; foreach (var p in l)
            {
                var s = p.Spec; float v = Mathf.Clamp(s.Card.knots * 0.27f, 34, 84), y = 40 + s.Length * 0.6f, start = (2060 - 1100) / v; var f = Send(a, p.id, p.Paint, from, Along(Town.FieldRunX + 6 + s.Span, y, v, start, u => 16 * Mathf.Sin(u * 1.3f) * Mathf.Clamp01(1 - Mathf.Abs(u - 1) / 5)), null); string nick = p.nick != "" ? "\"" + p.nick + "\", " : ""; f.Said = "\"" + p.tail + ", " + nick + "a " + s.Name + ". " + (p.find > 0 ? "They found her in pieces. Look at her now." : p.prize ? "Not bought. Won." : p.flights > 40 ? p.flights + " trips and still shiny." : p.dents > 0 ? "Every dent's a story." : Pick("Isn't she something.", "Wave, she's waving at you.", "Fresh paint and full tanks.")) + "\""; a.Len = Mathf.Max(a.Len, from + start * 2); from += 5.5f + s.Length / v;
            }
            passing = a; a.Cheer = a.Len * 0.55f; Hud.Say("\"And now, folks, the people whose grass you're standing on...\"", Hud.Gold, 4.5f);
        }

        void PassedOver() { if (!ShowOn) return; bool first = !AirDay.passed; AirDay.passed = true; if (first && AirOn) { Air.A.fame = Mathf.Min(10, Air.A.fame + 0.1f + 0.02f * Save.planes.Count); Air.News("The whole fleet over " + FieldTiers[FieldTier].name + ", low enough to count the rivets."); } ShowCheer(0.8f); if (!Shooting) Save.Write(); }

        /// After dark it ends the way it should.
        void ShowSkyTick(float dt, Vector3 me)
        {
            if (FlyDark < 0.6f || odd != null || Flat(me - PocketPet.Town.ShowIn).magnitude > 700 || (showShell -= dt) > 0) return; showShell = Luck() < 0.12f ? UnityEngine.Random.Range(9f, 24f) : UnityEngine.Random.Range(0.25f, 2.2f); Shell(new Vector3(UnityEngine.Random.Range(1775f, 1840f), UnityEngine.Random.Range(70f, 130f), UnityEngine.Random.Range(1960f, 2160f)), UnityEngine.Random.Range(0.9f, 1.6f));
        }
    }
}
