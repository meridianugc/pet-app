using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Being quiet. Guards don't know you're there until they see you or hear something: they get suspicious bit by bit,
    /// stop, turn, come and look, and only then raise the alarm. Every step, shot and thrown bottle makes a noise that
    /// carries so far and no farther. And the police only come if somebody saw or heard it and gets to call them.
    public partial class Life
    {
        partial class Foe
        {
            public bool Calm;                    // hasn't noticed anything yet
            public bool Held_;                   // in your hands right now
            public float Wary;                   // 0 easy, 1 they've got you
            public Vector3 Place;                // where they think something is
            public float LookUntil = -9, AlertAt = -1, RoundAt, BodyClock, NoticedAt = -9;
            public bool Going, Found;
            public Vector3 Round;                // where they're strolling to
            public int Mood;                     // the last thing they said: 0 nothing, 1 huh, 2 going to look
        }

        const float StepCrouched = 4, StepWalk = 8, StepRun = 14, NoiseKnife = 2, NoiseLoud = 100;
        float noiseShown, stepClock, sneakAt = -99, spottedAt = -99;
        bool quietShot;                          // the shot being fired right now has a silencer on it
        readonly List<Vector3> bodiesSeen = new List<Vector3>();
        readonly List<(Avatar who, float at, float from)> callers = new List<(Avatar, float, float)>();

        /// Guards nearby who haven't noticed you.
        bool Sneaking => foes.Exists(f => f.Active && f.Calm && (f.Pos - You.transform.position).sqrMagnitude < 45 * 45);

        void MakeCalm(Foe f, Vector3 around)
        {
            f.Calm = true; f.Wary = 0; f.Post = f.Pos; f.Round = f.Pos; f.RoundAt = Time.time + Random.Range(2f, 7f); f.Place = f.Pos;
            var o = Flat(f.Pos - around); f.Body.transform.rotation = Quaternion.LookRotation(o.sqrMagnitude > 0.1f ? Quaternion.Euler(0, Random.Range(-60f, 60f), 0) * o : Vector3.forward);
        }

        // ---------- What they see ----------

        /// 0 in the pitch dark, 1 in daylight or right under a lamp.
        float LightAt(Vector3 p)
        {
            if (darkness < 0.05f || InTower || ShopIn != null) return 1;
            float lit = 0;
            foreach (var l in Town.StreetLights) if (l != null && l.isActiveAndEnabled) lit = Mathf.Max(lit, 1 - Flat(l.transform.position - p).magnitude / (l.range * 0.8f));
            foreach (var g in Town.LampGlows) if (g != null && g.enabled) lit = Mathf.Max(lit, 1 - Flat(g.transform.position - p).magnitude / 8.5f);
            return Mathf.Lerp(1, 0.25f + 0.75f * Mathf.Clamp01(lit * 1.6f), darkness);
        }

        float yourLight = 1, lightClock;

        /// How fast somebody looking this way notices you, per second. 0: they can't.
        float Notices(Vector3 eye, Vector3 facing, Vector3 me, float range = 26)
        {
            var to = Flat(me - eye); float d = to.magnitude;
            range *= Mathf.Lerp(0.38f, 1, yourLight) * (InCar ? 0.8f : crouched || inCover ? 0.72f : You.Run && You.Moving ? 1.25f : 1) * (1 + 0.5f * Save.bloodOn);
            if (d > range) return 0;
            float off = d > 0.05f ? Vector3.Angle(Flat(facing), to) : 0;
            if (off > 56) return d < 1.3f && !crouched && You.Moving ? 1.1f : 0;       // brushing past somebody's back
            if (!Clear(eye, me)) return 0;
            float k = Mathf.Lerp(2.9f, 0.32f, Mathf.Sqrt(d / range)) * (off > 36 ? 0.55f : 1) * (crouched || inCover ? 0.6f : 1) * (gunOut ? 1 : 0.75f);
            return d < 3 ? k * 1.6f : k;
        }

        // ---------- What they hear ----------

        /// Something made a noise. Reach is how many meters it carries in the open; walls eat almost half of it. A lure is
        /// a bottle or a whistle: it brings the nearest one or two over instead of making them suspicious of you.
        void Noise(Vector3 at, float reach, int lure = 0, bool shot = false)
        {
            noiseShown = Mathf.Max(noiseShown, reach);
            if (lure > 0)
            {
                for (int n = 0; n < lure; n++)
                {
                    Foe best = null; float bd = float.MaxValue;
                    foreach (var f in foes) { if (!f.Active || !f.Calm || f.Held_ || f.Going) continue; float d = Heard(f, at); if (d < reach && d < bd) { bd = d; best = f; } }
                    if (best == null) return;
                    best.Wary = Mathf.Max(best.Wary, 0.62f); best.Place = at; best.Going = true; best.LookUntil = -1; best.NoticedAt = Time.time; Mutter(best, 2);
                }
                return;
            }
            foreach (var f in foes)
            {
                if (!f.Active || !f.Calm || f.Held_) continue;
                float d = Heard(f, at);
                if (d > reach) continue;
                float loud = 1 - d / reach;
                f.Wary = Mathf.Min(shot ? 0.96f : 0.9f, f.Wary + (shot ? 0.45f + 0.5f * loud : 0.10f + 0.34f * loud)); f.Place = at; f.NoticedAt = Time.time;
            }
        }

        /// A gun nobody could miss: everybody in earshot knows.
        void LoudShot(Vector3 at, bool mine)
        {
            if (mine) noiseShown = NoiseLoud;
            foreach (var f in foes) if (f.Active && f.Calm && !f.Held_ && Flat(f.Pos - at).sqrMagnitude < NoiseLoud * NoiseLoud) { f.Place = at; Rouse(f, Random.Range(0.15f, 0.55f)); }
        }

        float Heard(Foe f, Vector3 at) => Flat(f.Pos - at).magnitude * (Clear(f.Pos, at) ? 1 : 1.75f);

        static readonly string[] HuhLines = { "Huh?", "What was that?", "You hear that?", "Somebody there?" };
        static readonly string[] GoLines = { "I'm gonna check it out.", "Hold on. Lemme look.", "Who's back there?" };
        static readonly string[] SpotLines = { "Hey! Over there!", "We got company!", "There! Get him!", "Yo! Light 'em up!" };
        static readonly string[] BodyLines = { "Oh, man. He's dead!", "Somebody got him! Heads up!", "Body! We got a body here!" };
        static readonly string[] EaseLines = { "Must've been a cat.", "Nothing. Losing my mind.", "Nah. All good." };

        void Mutter(Foe f, int mood)
        {
            if (f.Mood == mood || f.Body == null) return;
            f.Mood = mood;
            if (Flat(f.Pos - You.transform.position).sqrMagnitude > 24 * 24) return;
            var lines = mood == 1 ? HuhLines : mood == 2 ? GoLines : EaseLines;
            NpcLine(f.Body, lines[Random.Range(0, lines.Length)], 1.8f);
        }

        /// The alarm goes up for this one, a moment from now.
        void Rouse(Foe f, float wait) { if (f.Calm && f.AlertAt < 0) f.AlertAt = Time.time + wait; }

        void Alert(Foe f, bool body = false)
        {
            if (!f.Calm) return;
            f.Calm = false; f.Wary = 1; f.AlertAt = -1; f.Going = false; f.Engaged = f.Seen = Time.time; f.NextShot = Time.time + Random.Range(0.75f, 1.3f); f.Think = 0;
            bool first = Time.time - spottedAt > 6;
            if (first)
            {
                spottedAt = Time.time; cryAt = -9;
                var lines = body ? BodyLines : SpotLines; NpcLine(f.Body, lines[Random.Range(0, lines.Length)], 2.2f);
                Sfx("ui_error_004", 0.45f);
                if (raidStage == 3 && f.Raid) Hud.Say("They know! Go, go, go!", CrewColor, 2);
            }
            foreach (var o in foes) if (o != f && o.Active && o.Calm && !o.Held_ && (o.Pos - f.Pos).sqrMagnitude < 25 * 25) { o.Place = f.Place; Rouse(o, Random.Range(0.35f, 1.1f)); }
        }

        // ---------- Every frame ----------

        void StealthTick(float dt, bool on)
        {
            bool sneaky = Sneaking;
            if (sneaky) { sneakAt = Time.time; if (gunOut) lastShotAt = Mathf.Max(lastShotAt, Time.time - 6); }
            if ((lightClock -= dt) <= 0) { lightClock = 0.25f; yourLight = sneaky || callers.Count > 0 || Save.bloodOn > 0.3f ? LightAt(You.transform.position) : 1; }
            noiseShown = Mathf.MoveTowards(noiseShown, 0, dt * Mathf.Max(6, noiseShown * 1.6f));
            if (sneaky && !InCar && You.Moving && rollLeft <= 0)
            {
                float reach = crouched || inCover ? StepCrouched : You.Run ? StepRun : StepWalk;
                noiseShown = Mathf.Max(noiseShown, reach);
                if ((stepClock -= dt) <= 0) { stepClock = 0.5f; Noise(You.transform.position, reach); }
            }
            CallersTick();
            BloodyTick(dt);
        }

        /// Somebody who doesn't know you're here: strolling round their spot, stopping to listen, coming to look.
        void CalmTick(Foe f, float dt)
        {
            if (f == jailer) { JailerTick(f, dt); return; }
            if (f.Guard != null) { if (UnderFight && !garageRide) { if (f.AlertAt > 0 && Time.time >= f.AlertAt) Alert(f, f.Found); else GuardTick(f, dt); } return; }   // they were there before the elevator was
            float now = Time.time; var p = f.Pos; var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position; float d = Flat(me - p).magnitude;
            if (f.Raid ? raidStage == 0 || (me - raidAt).magnitude > 85 : d > 90 && !f.Story) { f.Calm = false; GiveUp(f); return; }
            if (f.AlertAt > 0 && now >= f.AlertAt) { Alert(f, f.Found); return; }
            var t = f.Body.transform;

            // A prisoner in the cell is where they think you are; out of it, they're looking at the street, not at their own hall.
            bool cell = missionStage == CellStage, locked = cell && cellStep < 3;
            float see = locked || Sniping || HiddenAt(me) && !InCar ? 0 : Notices(p, t.forward, me) * (cell ? 0.45f : 1);
            if (see > 0)
            {
                f.Wary += see * dt; f.NoticedAt = now; f.Place = me;
                if (f.Wary >= 1) { Alert(f); return; }
            }
            else if (now - f.NoticedAt > 1.6f && !f.Going) f.Wary = Mathf.Max(0, f.Wary - dt * 0.13f);

            // One of their own on the ground.
            if (!locked && (f.BodyClock -= dt) <= 0)
            {
                f.BodyClock = 0.4f; Corpse.Near(p, 15, bodiesSeen);
                foreach (var b in bodiesSeen)
                {
                    var to = Flat(b - p); if (cell && to.magnitude > 7 || to.magnitude > 1.5f && Vector3.Angle(t.forward, to) > 56 || to.magnitude > Mathf.Lerp(5, 15, LightAt(b)) || !Clear(p, b + Flat(p - b).normalized * 0.5f)) continue;
                    f.Place = b; f.Wary = Mathf.Max(f.Wary, 0.9f); f.Found = true; Rouse(f, 0.9f); break;
                }
            }

            var move = Vector3.zero; float speed = 0; var face = Vector3.zero;
            if (f.Wary > 0.6f && now - f.NoticedAt > 0.7f && !f.Going && !f.Found) { f.Going = true; f.LookUntil = -1; Mutter(f, 2); }
            if (f.Going)
            {
                var to = Flat(f.Place - p);
                if (f.LookUntil < 0 && to.magnitude > 1.1f && now - f.NoticedAt < 22) { move = to.normalized; speed = 1.45f; face = to; }
                else
                {
                    // Has a look round.
                    if (f.LookUntil < 0) f.LookUntil = now + Random.Range(3.5f, 5.5f);
                    face = Quaternion.Euler(0, Mathf.Sin((f.LookUntil - now) * 1.5f) * 75, 0) * (to.sqrMagnitude > 0.02f ? to : t.forward);
                    if (now > f.LookUntil) { f.Going = false; f.Wary = Mathf.Min(f.Wary, 0.28f); f.Round = f.Post; f.RoundAt = now + 30; Mutter(f, 3); }
                }
            }
            else if (f.Wary > 0.3f) { face = f.Place - p; Mutter(f, 1); }
            else
            {
                if (f.Wary < 0.05f) f.Mood = 0;
                var to = Flat(f.Round - p);
                if (to.magnitude > 0.35f) { move = to.normalized; speed = 1.05f; face = to; if (now > f.RoundAt + 14) { f.Round = p; } }
                else if (now > f.RoundAt)
                {
                    f.RoundAt = now + Random.Range(6f, 13f);
                    for (int i = 0; i < 6; i++) { var q = f.Post + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(1.4f, 4.2f); if (WalkableHere(q) && Clear(p, q)) { f.Round = q; break; } }
                }
            }
            var was = p;
            if (speed > 0) { Step(f, move, speed, dt, false); if (Flat(f.Pos - was).sqrMagnitude < 1e-6f) { speed = 0; f.Round = p; if (f.Going) f.LookUntil = f.LookUntil < 0 ? now + 3 : f.LookUntil; } }
            face.y = 0;
            if (face.sqrMagnitude > 0.01f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(face), dt * (f.Wary > 0.3f ? 4.2f : 3));
            f.Body.Play(speed > 0 ? "walk" : "idle", false, true); f.Body.SetRate(speed > 0 ? Mathf.Clamp(speed / 1.4f, 0.7f, 1.1f) : 1);
            PoseFoe(f, f.Place + Vector3.up * 1.1f, f.Wary > 0.6f, false, dt);
        }

        // ---------- Who calls the police ----------

        /// Did anybody on the street see or hear this? If so, the closest one gets their phone out, and unless something
        /// stops them the police are on their way a few seconds later.
        bool Witnessed(Vector3 at, float heard, bool grim)
        {
            if (Town == null || Deployed || InTower || ShopIn != null || AtWork || !You.InTown(at)) return false;
            if (Save.wanted > 0) return true;
            GatherStreet(at, 34); Scared.CanStand = StreetOk;
            float light = LightAt(at); Avatar best = null; float bd = float.MaxValue; bool any = false;
            foreach (var a in street)
            {
                if (Taken.On(a)) continue;
                var to = Flat(at - a.transform.position); float d = to.magnitude;
                bool sees = d < Mathf.Lerp(11, 27, light) && (d < 3 || Vector3.Angle(a.transform.forward, to) < 72) && Clear(a.transform.position, at);
                if (!sees && d > heard * (Clear(a.transform.position, at) ? 1 : 0.55f)) continue;
                any = true;
                if (callers.Exists(c => c.who == a)) return true;
                if (d < bd) { if (best != null && grim) Scared.Start(best, Scared.Doing.Run, at, Vector3.zero, Quiet); bd = d; best = a; }
                else if (grim) Scared.Start(a, Scared.Doing.Run, at, Vector3.zero, Quiet);
            }
            if (best == null) return any;
            Scared.Start(best, bd < 7 ? Scared.Doing.Run : Scared.Doing.Call, at, Vector3.zero, Quiet);
            if (grim && bd < 16) { cryAt = -9; Cry(best, "scream", 0.5f); }
            callers.Add((best, Time.time + Random.Range(4.5f, 7.5f), Time.time));
            return true;
        }

        void CallersTick()
        {
            for (int i = callers.Count - 1; i >= 0; i--)
            {
                var (who, at, _) = callers[i];
                if (who == null || !who.isActiveAndEnabled || who.Limp || Save.wanted > 0) { callers.RemoveAt(i); continue; }
                if (Time.time < at) { if (at - Time.time < 3 && who.TryGetComponent<Scared>(out var s) && s.Now == Scared.Doing.Run) Scared.Start(who, Scared.Doing.Call, You.transform.position, Vector3.zero, Quiet); continue; }
                callers.RemoveAt(i); ShotsFired("Somebody saw you and called it in. Get out of sight!");
            }
        }

        /// Anybody at all who'd hear a gun go off here.
        bool AnybodyHears(Vector3 at)
        {
            foreach (var a in Avatar.Live) if (a != null && a != You.Look && a.isActiveAndEnabled && !a.Limp && (a.transform.position - at).sqrMagnitude < NoiseLoud * NoiseLoud && !foes.Exists(f => f.Body == a) && !allies.Exists(m => m.Body == a)) return true;
            return false;
        }

        // ---------- Blood on your clothes ----------

        float bloodyClock;
        bool bloodyTold;

        void Bloody(float more) { Save.bloodOn = Mathf.Min(1, Save.bloodOn + more); Gore.Wound(You.Look, You.transform.position + Vector3.up * Random.Range(1.0f, 1.35f) + You.transform.forward * 0.16f + You.transform.right * Random.Range(-0.14f, 0.2f)); }

        void WashOff() { if (Save.bloodOn > 0.3f) Hud.Say("Clean. Nobody will look twice.", Hud.Mint, 2); Save.bloodOn = 0; bloodyTold = false; Gore.Clean(You.Look); }

        void BloodyTick(float dt)
        {
            if (Save.bloodOn < 0.3f || InCar || (bloodyClock -= dt) > 0) return;
            bloodyClock = 1;
            if (!bloodyTold && !InFight && !Sneaking) { bloodyTold = true; Toast("There's blood all over your clothes. Change, shower or patch up before somebody notices."); }
            if (Save.wanted > 0 || callers.Count > 0 || Time.time - alarmAt < 20 || HiddenAt(You.transform.position) || Deployed) return;
            GatherStreet(You.transform.position, 9);
            var me = You.transform.position;
            foreach (var a in street)
            {
                var to = Flat(me - a.transform.position);
                if (to.magnitude > 8 * Mathf.Lerp(0.45f, 1, yourLight) || Vector3.Angle(a.transform.forward, to) > 65 || !Clear(a.transform.position, me) || Random.value > 0.35f * Save.bloodOn) continue;
                Witnessed(me, 0, false); bloodyClock = 25; return;
            }
        }
    }
}
