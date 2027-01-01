using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PocketPet
{
    /// A stranger who won't forget you, and what they look like. Saved.
    [Serializable]
    public class FaceSaved { public string model, deed; public int skin, hair, top, bottom, day, land; public float like; }

    /// People with minds, out in the West and abroad (the home town's crowd has its own, in StreetCrowd and Locals). Everybody
    /// has a temper, nerves, curiosity and a liking for company that stay theirs; fear and anger come and go. They notice guns,
    /// your driving, the police, blood, the dead and each other, and do what somebody like that would do. They remember you.
    public partial class Life
    {
        class Mind
        {
            public Avatar Who; public float Temper, Nerve, Social, Nosy;            // who they are, 0..1
            public float Fear, Anger, Like; public string Deed = "";               // how they feel now, and about you
            public float High, NextScene, NextYou, NextTalk, Close, SawGun = -99, SawBody = -99; public FaceSaved Face; public bool Sits;
            public Passer Walks;
        }

        readonly Dictionary<Avatar, Mind> minds = new Dictionary<Avatar, Mind>(); readonly List<Mind> round = new List<Mind>();
        float mindsClock, roundClock, mindSayAt, chatAt, aidAt; Vector3 scareAt; internal int chats, rows, leaps, hitByCar, yells, marches, recalls, helped, caught;

        /// California 0, Los Angeles 1, the desert 2, Texas 3, the mountains 4; other countries 9.
        static int LandAt(Vector3 p)
        {
            if (Abroad.Here != Abroad.Coast) return 9; var s = West.S(p.x, p.z);
            return s.y < West.InlandEnd - 2 ? 0 : West.InMountains(s.x, s.y) ? 4 : s.y > West.TxFrom ? 3 : s.x < West.DzFrom ? 2 : 1;
        }

        Mind MindOf(Avatar a)
        {
            if (minds.TryGetValue(a, out var m)) return m; var w = WaysOf(Abroad.Here != null ? LandAt(a.transform.position) : 9, a.transform.position);
            m = new Mind { Who = a, Temper = Mathf.Clamp01(Nature(a, 1) + w.Temper), Nerve = Mathf.Clamp01(Nature(a, 21) + w.Nerve), Social = Mathf.Clamp01(Nature(a, 22) + w.Social), Nosy = Mathf.Clamp01(Nature(a, 23) + w.Nosy), NextTalk = Time.time + Random.Range(2f, 20f) }; float roll = Nature(a, 31); m.High = roll < w.High ? Mathf.Lerp(0.95f, 0.45f, roll / Mathf.Max(0.01f, w.High)) : 0;
            return minds[a] = m;
        }

        /// Everybody who could notice something: the West's walkers and sitters, and people out walking in other countries.
        void RoundUp(Vector3 me)
        {
            round.Clear(); if (minds.Count > 160) { var old = new List<Avatar>(); foreach (var a in minds.Keys) if (a == null) old.Add(a); foreach (var a in old) minds.Remove(a); }
            void Add(Avatar a, Passer walks, bool sits) { if (a == null || !a.isActiveAndEnabled || a.Limp || (a.transform.position - me).sqrMagnitude > 60 * 60) return; var m = MindOf(a); m.Walks = walks; m.Sits = sits; round.Add(m); }
            foreach (var p in passers) Add(p.Look, p, false); foreach (var p in resters) if (p.Out && !p.Fled) Add(p.Look, null, true);
            if (Abroad.Here != Abroad.Coast) foreach (var a in Avatar.Live) if (a != null && a.TryGetComponent<Stroller>(out _)) Add(a, null, false);
        }

        void MindsTick()
        {
            float dt = Time.deltaTime, now = Time.time; if (dt <= 0) return;
            if (Abroad.Here == null || Town == null || Deployed || InTower || AtWork || ShopIn != null || Underground || Sniping) { if (round.Count > 0) round.Clear(); return; }
            var me = MePos; if ((roundClock -= dt) <= 0) { roundClock = 0.5f; RoundUp(me); Scared.CanStand = StreetOk; }
            if (round.Count == 0) return; if (InCar && MyCar != null) CarAmongPeople();
            if ((mindsClock -= dt) > 0) return; const float step = 0.2f; mindsClock = step;

            bool police = Save.wanted > 0, fight = InFight, blood = Save.bloodOn > 0.3f && !InCar, gun = gunOut && !InCar; Avatar dead = DeadNear(me);
            for (int i = 0; i < round.Count; i++)
            {
                var m = round[i]; var a = m.Who; if (a == null || a.Limp || !a.isActiveAndEnabled) continue;
                m.Fear = Mathf.Max(0, m.Fear - step * 0.06f); m.Anger = Mathf.Max(0, m.Anger - step * 0.05f);
                if (a.TryGetComponent<Scared>(out _) || Taken.On(a)) continue; var at = a.transform.position;
                // Fear spreads: people running past you make you want to run.
                int running = 0; foreach (var o in round) if (o != m && o.Who != null && (o.Who.transform.position - at).sqrMagnitude < 81 && o.Who.TryGetComponent<Scared>(out var s) && s.Now == Scared.Doing.Run) running++;
                if (running > 0) m.Fear = Mathf.Min(1, m.Fear + 0.05f * Mathf.Min(running, 4) * (1.25f - m.Nerve));
                if (m.Fear > 0.7f) { Scared.Start(a, m.Nerve < 0.25f && Random.value < 0.4f ? Scared.Doing.Freeze : Scared.Doing.Run, scareAt, Vector3.zero, 9); caught++; m.Fear = 0.45f; continue; }
                var act = Acting.Of(a); if (act != null && act.Now != Acting.Doing.Chat && act.Now != Acting.Doing.Argue && act.Now != Acting.Doing.Back && act.Now < Acting.Doing.Rant) continue;
                var to = Flat(me - at); float d = to.magnitude; bool sees = d < 2 || Vector3.Angle(a.transform.forward, to) < 85;
                if (Mathf.Abs(me.y - at.y) < 4 && sees && d < 26 && AboutYou(m, d, gun, blood, police, fight, step)) continue;
                if (dead != null && !m.Sits && AboutTheDead(m, dead)) continue;
                if (act == null && !fight && !m.Sits && now > m.NextTalk) LookForCompany(m);
            }
            CityLife(step);
        }

        // ---------- You ----------

        bool AboutYou(Mind m, float d, bool gun, bool blood, bool police, bool fight, float step)
        {
            float now = Time.time; var a = m.Who; if (fight) return false;
            if (gun && d < 17 && now - m.SawGun > 14)
            {
                m.SawGun = now; bool aimed = aimOn && Vector3.Angle(Flat(Rig.Cam.transform.forward), Flat(a.transform.position - YouAt)) < 9; float brave = m.Nerve - (aimed ? 0.25f : 0);
                if (m.High > 0.5f && !aimed && d > 4 && Random.value < m.High) { Acting.Start(a, Acting.Doing.Stare, 4, You.transform); Say(m, "Nice prop, man.", "Is that real? No way that's real."); return true; }
                if (m.Sits || brave < 0.3f) { scareAt = YouAt; Say(m, "Gun! He's got a gun!", "Oh my god, run!", "Gun!"); Scared.Start(a, Scared.Doing.Run, YouAt, Vector3.zero, 10); }
                else if (brave < 0.55f && d < 8) { Acting.Start(a, Acting.Doing.HandsUp, Random.Range(4f, 7), You.transform); Say(m, "Okay, okay! Take whatever you want.", "Please. I have kids.", "Don't shoot. Don't shoot."); }
                else if (brave < 0.72f) { Acting.Start(a, Acting.Doing.Avoid, Random.Range(5f, 8), You.transform); Say(m, "Nope. Nope, nope, nope.", "I didn't see anything."); }
                else if (m.Nosy > 0.5f) Acting.Start(a, Acting.Doing.Film, Random.Range(5f, 9), You.transform);
                else if (m.Temper > 0.5f) Yell(m, "Put that thing away!", "You think that scares me?", "Big man with a gun, huh?");
                else { Acting.Start(a, Acting.Doing.Call, 7, You.transform); if (Save.permit == false) CallItIn(7, 1, "Somebody called about a person with a gun."); }
                Feel(m, "threatened", 0.3f); return true;
            }
            if (now < m.NextYou || m.Sits) return false;
            // They know you.
            if (d < 12 && m.Like <= -22)
            {
                m.NextYou = now + Random.Range(35f, 60); recalls++;
                if (!InCar && m.Temper > 0.66f && m.Nerve > 0.35f) { March(m, m.Like < -45 || m.Temper > 0.85f, Why(m.Deed)); return true; }
                if (m.Nerve < 0.45f) { Acting.Start(a, Acting.Doing.Avoid, 7, You.transform); Say(m, "Oh no. Not you again.", "Stay away from me!", "Leave me alone!"); return true; }
                if (m.Like < -50) { Acting.Start(a, Acting.Doing.Call, 8, You.transform); Say(m, "That's the one. Yes. Right in front of me.", "Police? They're back."); CallItIn(6, 1, "Somebody recognized you and called the police."); return true; }
                Yell(m, Why(m.Deed)); return true;
            }
            if (d < 9 && m.Like >= 20) { m.NextYou = now + 90; recalls++; Acting.Start(a, Acting.Doing.Wave, 2, You.transform); Say(m, "Hey! It's you! Thank you again!", "There's my hero!", "Good to see you!"); return true; }
            if (police && d < 24) { m.NextYou = now + Random.Range(10f, 18); if (m.Nerve < 0.35f) Acting.Start(a, Acting.Doing.Avoid, 6, You.transform); else if (m.Nosy > 0.45f) Acting.Start(a, m.Nosy > 0.7f ? Acting.Doing.Film : Acting.Doing.Stare, 6, You.transform); return true; }
            if (blood && d < 7) { m.NextYou = now + 40; if (m.Social > 0.55f && m.Nerve > 0.4f) { var s = Acting.Start(a, Acting.Doing.March, 9, You.transform); if (s != null) s.Reached = _ => Say(m, true, "Is that blood? Are you okay?", "Hey, do you need a doctor?"); } else { Acting.Start(a, Acting.Doing.Stare, 3.5f, You.transform); Say(m, "Is that... blood?", "Oh my god."); } return true; }
            // Somebody who stays right behind them.
            if (!InCar && d < 2.6f && a.Moving) { if ((m.Close += step) > 6) { m.Close = 0; m.NextYou = now + 30; if (m.Temper > 0.7f) Yell(m, "Are you following me?", "Back up. Now."); else { Acting.Start(a, Acting.Doing.Avoid, 5, You.transform); Say(m, "Are you following me?", "Um. Can I help you?"); } return true; } }
            else m.Close = Mathf.Max(0, m.Close - step * 0.5f);
            return false;
        }

        static string Why(string deed) => deed switch { "hit" or "beat" or "shoved" => "You! You put your hands on me!", "robbed" or "picked" => "That's the one who robbed me!", "car" => "You! You nearly killed me with that car!", "threatened" => "You're the one who pulled a gun on me!", "bumped" => "You again? Watch where you're walking!", _ => "I know you." };

        void Yell(Mind m, params string[] lines) { if (Acting.Start(m.Who, Acting.Doing.Yell, Random.Range(2.2f, 3.4f), You.transform) == null) return; yells++; Say(m, true, lines); }

        /// They come over and have it out with you. Some only talk.
        void March(Mind m, bool swings, string line)
        {
            var s = Acting.Start(m.Who, Acting.Doing.March, 13, InCar && MyCar != null ? MyCar.transform : You.transform); if (s == null) return; marches++; Say(m, true, line);
            s.Reached = a =>
            {
                if (swings && !InCar && !gunOut && FistFree) { m.Like = Mathf.Min(0, m.Like + 15); Keep(m); StartBrawl(a, true); return; }
                Say(m, true, gunOut ? "Okay. Okay. Forget it." : "You owe me an apology.", "Say it again. To my face."); m.Like = Mathf.Min(0, m.Like + 10); Keep(m);
            };
        }

        void Say(Mind m, params string[] lines) => Say(m, false, lines);
        /// One voice at a time; the ones shouting at you go first.
        void Say(Mind m, bool must, params string[] lines)
        {
            if (m.Who == null || Time.time < mindSayAt && !must || Flat(m.Who.transform.position - MePos).sqrMagnitude > 18 * 18) return;
            mindSayAt = Time.time + (must ? 3 : Random.Range(4f, 7)); lines = InTheirWords(m, lines); NpcLine(m.Who, lines[Random.Range(0, lines.Length)], 2.8f);
        }

        // ---------- What they keep ----------

        /// You did something to them. Small things fade when you leave; the rest they remember for days.
        void Feel(Mind m, string deed, float weight)
        {
            m.Like = Mathf.Clamp(m.Like + weight * (deed == "helped" ? 45 : deed == "bumped" ? -60 : -70), -100, 100); m.Deed = deed; m.Anger = Mathf.Min(1, m.Anger + weight * m.Temper); if (deed != "helped") m.NextYou = Mathf.Max(m.NextYou, Time.time + 12); Keep(m);
        }

        void MindDid(Avatar who, string deed, float weight) { if (Abroad.Here != null && who != null && who != You.Look && minds.ContainsKey(who)) Feel(MindOf(who), deed, weight); }

        const int MostFaces = 24;
        void Keep(Mind m)
        {
            if (Mathf.Abs(m.Like) < 20 && m.Face == null) return; var a = m.Who; if (a == null) return;
            if (m.Face == null)
            {
                m.Face = new FaceSaved { model = a.Model, skin = a.Skin, hair = a.Hair, top = a.Top, bottom = a.Bottom, land = LandAt(a.transform.position) }; Save.faces.Add(m.Face);
                if (Save.faces.Count > MostFaces) { int least = 0; for (int i = 1; i < Save.faces.Count - 1; i++) if (Mathf.Abs(Save.faces[i].like) < Mathf.Abs(Save.faces[least].like)) least = i; Save.faces.RemoveAt(least); }
            }
            m.Face.like = m.Like; m.Face.deed = m.Deed; m.Face.day = Save.day;
        }

        /// Somebody new turns up on the street: now and then it's somebody who knows you.
        FaceSaved OldFace(Vector3 at)
        {
            if (Save.faces.Count == 0 || Random.value > 0.25f) return null; int land = LandAt(at); Save.faces.RemoveAll(f => Save.day - f.day > 21);
            foreach (var f in Save.faces) { if (f.land != land) continue; bool out_ = false; foreach (var m in minds.Values) if (m.Who != null && m.Face == f) out_ = true; if (!out_) return f; }
            return null;
        }
        void Recall(Avatar a, FaceSaved f) { if (f == null) return; var m = MindOf(a); m.Face = f; m.Like = f.like; m.Deed = f.deed; }

        // ---------- Your car ----------

        /// People get out of the way if they can, some too late. Then they have something to say about it.
        void CarAmongPeople()
        {
            var car = MyCar; float v = car.Speed; if (Mathf.Abs(v) < 2.5f) return; var t = car.transform; float dir = Mathf.Sign(v), speed = Mathf.Abs(v), half = (car.Spec != null && car.Spec.Width > 0 ? car.Spec.Width : 2.1f) / 2;
            foreach (var m in round)
            {
                var a = m.Who; if (a == null || a.Limp || Taken.On(a)) continue; var d = a.transform.position - t.position; if (Mathf.Abs(d.y) > 2) continue;
                float along = Vector3.Dot(d, t.forward) * dir, off = Vector3.Dot(d, t.right), ahead = along - car.Length / 2; if (ahead < -car.Length || ahead > speed * 1.15f + 1 || Mathf.Abs(off) > half + 0.75f) continue;
                var act = Acting.Of(a); if (act != null && act.Now == Acting.Doing.Down) continue;
                if (ahead < 0.25f && Mathf.Abs(off) < half + 0.22f && speed > 3) { RunDown(m, t.forward * dir * Mathf.Min(speed * 0.55f, 7) + t.right * (Mathf.Sign(off) * 1.6f), speed); continue; }
                if (act != null && act.Now == Acting.Doing.Leap || a.TryGetComponent<Scared>(out _) || m.Sits) continue;
                float side = off >= 0 ? 1 : -1; Vector3 to = default; bool ok = false; for (int k = 0; k < 4 && !ok; k++) { float far = k < 2 ? 2.6f : 1.9f; to = a.transform.position + t.right * (side * (half + far) - off); ok = StreetOk(to); side = -side; }
                if (!ok) to = a.transform.position + t.right * ((off >= 0 ? 1 : -1) * (half + 1.5f) - off);
                var s = Acting.Start(a, Acting.Doing.Leap, 1.1f, null, to); if (s == null) continue; leaps++; s.To(to); bool faces = Vector3.Angle(a.transform.forward, Flat(-d)) < 95; s.Late(faces ? 0 : Random.Range(0, 0.22f) * (1 - m.Nosy) + m.High * 0.15f);
                Feel(m, "car", 0.22f + speed * 0.008f); StartCoroutine(AfterLeap(m));
            }
        }

        System.Collections.IEnumerator AfterLeap(Mind m)
        {
            yield return new WaitForSeconds(1); if (m.Who == null || m.Who.Limp || Scared.On(m.Who) && !Acting.On(m.Who) || Acting.Of(m.Who)?.Now == Acting.Doing.Down) yield break;
            if (m.Temper > 0.72f && MyCar != null && Mathf.Abs(MyCar.Speed) < 4) { March(m, m.Temper > 0.85f, "Hey! Get out of the car!"); yield break; }
            if (m.Temper > 0.35f) { Yell(m, "Are you out of your mind?!", "Learn to drive!", "I'm walking here!", "What is wrong with you?!"); yield break; }
            if (m.Nerve < 0.3f) { Acting.Start(m.Who, Acting.Doing.Avoid, 5, MyCar != null ? MyCar.transform : You.transform); Say(m, "Oh my god. Oh my god."); } else Acting.Start(m.Who, Acting.Doing.Stare, 2.5f, MyCar != null ? MyCar.transform : You.transform);
        }

        void RunDown(Mind m, Vector3 push, float speed)
        {
            var a = m.Who; if (a.TryGetComponent<Scared>(out var s)) Destroy(s); var act = Acting.Start(a, Acting.Doing.Down, Mathf.Lerp(0.8f, 5, Mathf.InverseLerp(3, 18, speed)), null, a.transform.position - push);
            if (act == null && s != null) return; if (act == null) return; hitByCar++; act.Pushed(push); if (push.sqrMagnitude > 0.1f) a.transform.rotation = Quaternion.LookRotation(Flat(-push)); cryAt = -9; Cry(a, "die", 0.7f); Sfx("impactSoft_heavy_000", 0.7f); Rig.Knock(Mathf.Min(speed, 9) * 0.5f); Haptics.Hit(0.4f);
            Feel(m, "car", 0.9f); act.Reached = _ => { if (m.Temper > 0.6f && m.Nerve > 0.4f) Yell(m, "You hit me! You actually hit me!", "I'm going to sue you so hard!"); else { Acting.Start(a, Acting.Doing.Call, 8, MyCar != null ? MyCar.transform : You.transform); Say(m, "I need help. Somebody hit me.", "Police? I've been run over."); } };
            Stir(a.transform.position, 24, 0.5f, a); CallItIn(6, 1, "Somebody saw you hit a person with your car.");
        }

        // ---------- Whatever happens on the street ----------

        /// Something loud or ugly: the nervous back off, the nosy film, somebody kind runs over to help.
        internal void Stir(Vector3 at, float reach, float fright, Avatar hurt = null)
        {
            scareAt = at; int film = 0; Mind kind = null; float best = 14;
            foreach (var m in round)
            {
                var a = m.Who; if (a == null || a == hurt || a.Limp || m.Sits || Taken.On(a) || a.TryGetComponent<Scared>(out _)) continue; float d = Flat(a.transform.position - at).magnitude; if (d > reach) continue; var act = Acting.Of(a); if (act != null && act.Now >= Acting.Doing.Yell && act.Now <= Acting.Doing.Down) continue;
                m.Fear = Mathf.Min(1, m.Fear + fright * (1.3f - m.Nerve) * (1 - 0.6f * d / reach)); if (m.Fear > 0.7f) continue;
                if (hurt != null && m.Social > 0.45f && m.Nerve > 0.35f && d < best) { if (kind != null) Acting.Start(kind.Who, Acting.Doing.Stare, 4, hurt.transform); best = d; kind = m; continue; }
                if (m.Nosy > 0.6f && film < 2) { film++; Acting.Start(a, Acting.Doing.Film, Random.Range(5f, 8), hurt != null ? hurt.transform : null, at); } else if (m.Nosy > 0.25f) Acting.Start(a, Acting.Doing.Stare, Random.Range(2.5f, 5), hurt != null ? hurt.transform : null, at);
            }
            if (kind != null) Help(kind, hurt);
        }

        void Help(Mind m, Avatar hurt) { var s = Acting.Start(m.Who, Acting.Doing.Help, 11, hurt.transform); if (s == null) return; aidAt = Time.time; helped++; s.Reached = _ => Say(m, true, "Hey, hey, can you hear me?", "Don't move. Help is coming.", "Somebody call an ambulance!"); }

        Avatar deadSeen; float deadClock;
        Avatar DeadNear(Vector3 me)
        {
            if (Time.time < deadClock) return deadSeen != null && deadSeen.Limp ? deadSeen : null; deadClock = Time.time + 1; deadSeen = null; float best = 30 * 30;
            foreach (var a in Avatar.Live) if (a != null && a.Limp && a != You.Look) { float d = (a.transform.position - me).sqrMagnitude; if (d < best) { best = d; deadSeen = a; } }
            return deadSeen;
        }

        bool AboutTheDead(Mind m, Avatar dead)
        {
            if (Time.time - m.SawBody < 90 || Time.time - alarmAt < 10) return false; var to = Flat(dead.transform.position - m.Who.transform.position); float d = to.magnitude; if (d > 11 || Vector3.Angle(m.Who.transform.forward, to) > 80 || Mathf.Abs(dead.transform.position.y - m.Who.transform.position.y) > 3) return false;
            m.SawBody = Time.time; scareAt = dead.transform.position; if (m.Nerve < 0.35f) { m.Fear = 0.69f; cryAt = -9; Cry(m.Who, "scream", 0.5f); Scared.Start(m.Who, Scared.Doing.Run, scareAt, Vector3.zero, 8); return true; }
            if (m.Social > 0.5f && Time.time - aidAt > 20) { Help(m, dead); return true; }
            if (m.Nosy > 0.65f) Acting.Start(m.Who, Acting.Doing.Film, 7, dead.transform); else { Acting.Start(m.Who, Acting.Doing.Call, 8, dead.transform); Say(m, "There's somebody lying here. I think they're dead.", "Please hurry. There's a body."); if (Random.value < 0.5f) CallItIn(10, 1, "Somebody found a body and called the police."); }
            return true;
        }

        // ---------- Each other ----------

        static readonly string[][] Overheard =
        {
            new[] { "So I told him, it's over.", "You did not!" }, new[] { "Have you eaten?", "Not since breakfast." }, new[] { "My landlord raised it again.", "Again? That's twice this year." },
            new[] { "Did you see that game?", "Don't even talk to me about it." }, new[] { "I'm thinking of quitting.", "You say that every Monday." }, new[] { "How's your mom doing?", "Better. She's bossing everybody around." },
        };
        static readonly string[][] Quarrels = { new[] { "You still owe me money.", "I paid you!" }, new[] { "Watch where you're going!", "You walked into me!" }, new[] { "Say that again.", "You heard me." } };

        void LookForCompany(Mind m)
        {
            float now = Time.time; m.NextTalk = now + 1; if (now < chatAt) return; int talking = 0; Mind other = null; float best = 3.2f; var at = m.Who.transform.position;
            foreach (var o in round)
            {
                if (o == m || o.Who == null || o.Sits || o.Who.Limp) continue; var act = Acting.Of(o.Who); if (act != null) { if (act.Now == Acting.Doing.Chat || act.Now == Acting.Doing.Argue) talking++; continue; }
                if (Scared.On(o.Who) || now < o.NextTalk) continue; float d = Flat(o.Who.transform.position - at).magnitude; if (d < best && Mathf.Abs(o.Who.transform.position.y - at.y) < 1) { best = d; other = o; }
            }
            if (talking >= round.Count / 3 || other == null) return; bool row = m.Temper > 0.6f && other.Temper > 0.6f && Random.value < 0.6f; if (!row && m.Social + other.Social < 0.75f) { m.NextTalk = now + 12; return; }
            float secs = row ? Random.Range(6f, 9) : Random.Range(9f, 24); if (!Acting.Pair(m.Who, other.Who, row, secs)) return;
            chatAt = now + 1.5f; if (row) rows++; else chats++; m.NextTalk = now + secs + Random.Range(25f, 60); other.NextTalk = now + secs + Random.Range(25f, 60); StartCoroutine(row ? Quarrel(m, other, secs) : Chatting(m, other));
        }

        System.Collections.IEnumerator Chatting(Mind a, Mind b)
        {
            var l = Overheard[Random.Range(0, Overheard.Length)]; yield return new WaitForSeconds(2); if (!Near(a) || Acting.Of(a.Who)?.Now != Acting.Doing.Chat) yield break; Say(a, l[0]); yield return new WaitForSeconds(2.9f); if (b.Who != null && Near(b) && Acting.Of(b.Who)?.Now == Acting.Doing.Chat) NpcLine(b.Who, l[1], 2.6f);
        }
        bool Near(Mind m) => m.Who != null && Flat(m.Who.transform.position - MePos).sqrMagnitude < 8 * 8;

        /// It gets loud, and sometimes one of them ends up on the ground.
        System.Collections.IEnumerator Quarrel(Mind a, Mind b, float secs)
        {
            bool On(Mind m) => m.Who != null && Acting.Of(m.Who)?.Now == Acting.Doing.Argue; var l = Quarrels[Random.Range(0, Quarrels.Length)];
            yield return new WaitForSeconds(1.2f); if (!On(a) || !On(b)) yield break; Say(a, true, l[0]); yield return new WaitForSeconds(2.2f); if (!On(a) || !On(b)) yield break; Say(b, true, l[1]); yield return new WaitForSeconds(Mathf.Max(1, secs - 4.4f)); if (!On(a) || !On(b)) yield break;
            if (Random.value > 0.3f + 0.35f * (a.Temper + b.Temper - 1)) yield break; var from = a.Who.transform; var down = b.Who; var way = Flat(down.transform.position - from.position).normalized; from.rotation = Quaternion.LookRotation(way); a.Who.Play("punch", true, false); yield return new WaitForSeconds(0.25f); if (down == null || down.Limp) yield break;
            var s = Acting.Start(down, Acting.Doing.Down, 1.2f, null, from.position); if (s == null) yield break; down.transform.rotation = Quaternion.LookRotation(-way); s.Pushed(way * 1.8f); Sfx("impactSoft_medium_001", 0.5f * Mathf.Clamp01(1.2f - Flat(down.transform.position - MePos).magnitude / 25)); var puncher = a.Who;
            s.Reached = _ => { if (puncher != null && b.Nerve < 0.6f) { scareAt = puncher.transform.position; Scared.Start(down, Scared.Doing.Run, scareAt, Vector3.zero, 7); } }; Stir(down.transform.position, 14, 0.25f, down);
        }
    }
}
