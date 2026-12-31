using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PocketPet
{
    /// The last fight: Dray in the hundred and first, over his own ship. Nothing goes through its plates. What burns behind the
    /// shutters does get hot, though, and when it's too hot it has to open them. That's when you hit it. It loses an arm
    /// each time it gets worse, and at the end it hasn't any shutters left to close.
    public partial class Life
    {
        enum GreatDoes { Watch, Ride, Lamps, Claw, Send, Vent, Dazed, Dive, Fall }
        GreatOne great; GreatDoes greatNow; Vector3 greatAt, greatV, greatSpot, lampAim; float greatYaw, greatHp, greatFor, greatNext, greatSide = 1, greatOpen, greatDaze, greatClang; int greatStage, greatRounds, greatTurns, greatHits; bool greatStruck; AirThing greatThing; SuitMark greatMark; AudioSource greatHum; readonly LineRenderer[] lampBeam = new LineRenderer[2];
        const float GreatWhole = 2100; bool GreatUp => great != null && greatNow != GreatDoes.Fall && greatNow != GreatDoes.Watch; bool GreatBare => greatOpen > 0.55f;

        void GreatComes(Vector3 at, float yaw)
        {
            GreatAway(); great = GreatOne.Build(mine.transform, at, yaw); greatAt = greatSpot = at; greatYaw = yaw; greatV = Vector3.zero; greatHp = GreatWhole; greatStage = greatTurns = greatHits = 0; greatOpen = 0; GreatGo(GreatDoes.Watch);
            greatMark = new SuitMark { Where = () => great != null ? great.Cell : Vector3.down * 999, Size = 2.6f }; greatMark.Hit = p => { Flames.Blast(p, 0.8f, -60); Sfx("blast", 0.5f); HurtGreat(p, 40, HurtBy.Splinter); }; suitGoals.Add(greatMark);
            greatThing = new AirThing { Away = p => great.Away(p), Hurt = HurtGreat, At = () => great.Cell, Daze = s => { if (!GreatUp) return; greatDaze = s; GreatGo(GreatDoes.Dazed); great.Jolt(1); } }; airThings.Add(greatThing);
            for (int i = 0; i < 2; i++) { var l = lampBeam[i] = new GameObject("Lamp beam").AddComponent<LineRenderer>(); l.transform.SetParent(great.transform, false); l.sharedMaterial = Suit.Soft(); l.colorGradient = Trail_((new Color(0.85f, 0.95f, 1), 0.95f, 0), (new Color(0.45f, 0.72f, 1), 0.5f, 0.75f), (new Color(0.35f, 0.6f, 1), 0, 1)); l.useWorldSpace = true; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.positionCount = 2; l.enabled = false; }
            greatHum = new GameObject("Its hum").AddComponent<AudioSource>(); greatHum.transform.SetParent(great.transform, false); greatHum.clip = AirSounds.Clip("under_works"); greatHum.loop = true; greatHum.spatialBlend = 1; greatHum.minDistance = 16; greatHum.maxDistance = 320; greatHum.rolloffMode = AudioRolloffMode.Linear; greatHum.pitch = 0.55f; greatHum.volume = 0.8f; if (greatHum.clip != null) greatHum.Play();
        }
        void GreatAway() { if (great == null) return; greatMark.Alive = false; suitGoals.Remove(greatMark); airThings.Remove(greatThing); Destroy(great.gameObject); great = null; }
        void GreatGo(GreatDoes to) { greatNow = to; greatFor = 0; greatStruck = false; for (int i = 0; i < 2; i++) if (lampBeam[i] != null) lampBeam[i].enabled = false; }

        void HurtGreat(Vector3 at, float much, HurtBy by)
        {
            if (!GreatUp) return; bool cell = GreatBare && (at - great.Cell).magnitude < (by == HurtBy.Splinter || by == HurtBy.Lance ? 4.5f : 3.4f); Bullets.Burst(at, Vector3.up, Vector3.down, Bullets.Kind.Metal, 2); great.Jolt(cell ? 0.8f : 0.2f);
            if (!cell) { greatHp -= much * 0.06f; if (Time.time > greatClang) { greatClang = Time.time + 0.4f; Sfx("metal_hit", 0.7f); } if (Save.First("greatplate")) Hud.Say("Nothing gets through that. Wait for the shutters.", Hud.Gold, 4); }
            else { greatHp -= much * (greatNow == GreatDoes.Dazed ? 1.25f : 1); greatHits++; Haptics.Hit(0.7f); PlayClip(CarSound.Any("crash"), 0.5f); if (by == HurtBy.Fist) greatV += (greatAt - SuitChest).normalized * 6; }
            int stage = greatHp <= 0 ? 4 : greatHp < GreatWhole * 0.28f ? 3 : greatHp < GreatWhole * 0.55f ? 2 : greatHp < GreatWhole * 0.8f ? 1 : 0; if (stage > greatStage) { greatStage = stage; GreatBreaks(); }
        }

        /// It loses something, in the order you'd want it to.
        void GreatBreaks()
        {
            var away = (greatAt - SuitChest).normalized; Flames.Blast(great.Cell, 1.8f, -60); PitBlastSound(); flyShake = Mathf.Max(flyShake, 0.9f); Haptics.Hit(1);
            if (greatStage == 1) { great.Lose("Upper1", away * 8 + Vector3.up * 7); GreatGo(GreatDoes.Dive); } else if (greatStage == 2) { great.Lose("Upper4", away * 8 + Vector3.up * 6); great.Lose("Veil2", away * 9); great.Lose("Veil5", away * 7); GreatGo(GreatDoes.Dive); }
            else if (greatStage == 3) { great.Lose("DoorL", away * 5 + Vector3.up * 9 + Vector3.right * 6); great.Lose("DoorR", away * 5 + Vector3.up * 8 - Vector3.right * 6); greatOpen = 1; GreatGo(GreatDoes.Vent); } else if (greatStage == 4) { greatMark.Alive = false; suitGoals.Remove(greatMark); greatThing.On = false; GreatGo(GreatDoes.Fall); }
        }
        void PitBlastSound() { Sfx("blast", 1); Sfx("blast_b", 0.9f); }

        void GreatTick(float dt)
        {
            if (great == null || dt <= 0) return; if (hound == null && hollow == null && husks.Count == 0) HoundShotsTick(dt); greatFor += dt; var me = SuitChest; var to = me - greatAt; float far = to.magnitude, top = 26, pull = 26, face = Yaw(Flat(to)); var want = Vector3.zero; bool bare = greatStage >= 3; float open = bare ? 1 : 0, hot = 0.45f, lamps = 0; great.Aim = null; great.Wind[0] = Mathf.MoveTowards(great.Wind[0], 0, dt * 3); great.Wind[1] = Mathf.MoveTowards(great.Wind[1], 0, dt * 3); great.Swipe[0] = Mathf.MoveTowards(great.Swipe[0], 0, dt * 3); great.Swipe[1] = Mathf.MoveTowards(great.Swipe[1], 0, dt * 3);
            float quick = 1 + greatStage * 0.14f;
            switch (greatNow)
            {
                case GreatDoes.Watch: want = (greatSpot - greatAt) * 1.1f; top = 16; break;
                case GreatDoes.Ride:
                    { var flat = Flat(to).normalized; want = suitFly.Vel * 0.55f + Vector3.Cross(Vector3.up, flat) * greatSide * 15 + to.normalized * Mathf.Clamp((far - 34) * 0.9f, -20, 50) + Vector3.up * Mathf.Clamp(me.y + 2 - greatAt.y, -14, 14); top = Mathf.Max(30, suitFly.Speed + 14); }
                    if ((greatNext -= dt * quick) < 0 && far < 160 && !suitFell)
                    {
                        // Three goes, and then it has to breathe.
                        if (greatTurns >= (bare ? 4 : 3)) { greatTurns = 0; GreatGo(GreatDoes.Vent); break; } greatTurns++; float r = Random.value; if (r < 0.40f && (great.Has("Hand3") || great.Has("Hand4"))) { GreatGo(GreatDoes.Lamps); lampAim = me + Random.onUnitSphere * 9; AirSounds.Under("alarm", 0.4f); } else if (r < 0.72f) { GreatGo(GreatDoes.Claw); Clip("PocketPet/AirAudio/suit_light", 1, greatAt); } else { GreatGo(GreatDoes.Send); greatRounds = 4; greatNext = 0.5f; }
                    } break;
                case GreatDoes.Lamps:
                    // Two beams that come after you slower than you can fly. Standing still is the mistake.
                    want = suitFly.Vel * 0.3f; top = 14; hot = 0.5f + greatFor * 0.12f; lamps = Mathf.Clamp01(greatFor / 0.9f); { float chase = Mathf.Lerp(8, 24, greatFor / 4) * quick; lampAim = Vector3.MoveTowards(lampAim, me, chase * dt); great.Aim = lampAim; if (greatFor > 1) LampBeams(dt, me); } if (greatFor > 4.2f) { GreatGo(GreatDoes.Ride); greatNext = Random.Range(1.4f, 2.6f); } break;
                case GreatDoes.Claw:
                    { int arm = great.Has("Hand2") && (greatTurns % 2 == 0 || !great.Has("Hand1")) ? 1 : 0; if (greatFor < 0.95f) { great.Wind[arm] = Mathf.SmoothStep(0, 1, greatFor / 0.6f); hot = 1; want = suitFly.Vel * 0.6f - to.normalized * 6; top = Mathf.Max(16, suitFly.Speed); break; } want = to.normalized * Mathf.Max(52, suitFly.Speed + 26) + suitFly.Vel * 0.3f; top = 105; pull = 120; hot = 1; if (!greatStruck) great.Wind[arm] = 1;
                    if (!greatStruck && far < 6 && !suitFell)
                    {
                        greatStruck = true; great.Swipe[arm] = 1.6f; var push = greatV.normalized; PlayClip(CarSound.Any("crash"), 1); flyShake = Mathf.Max(flyShake, 1); Haptics.Hit(1);
                        if (Time.time - punchAt < 0.5f && Vector3.Dot(-to.normalized, SuitAhead) > 0) { punchDue = false; Sfx("punch_big", 1); greatV = -push * 16; greatDaze = 4.5f; GreatGo(GreatDoes.Dazed); Hud.Say("You caught its hand. The shutters are open!", Hud.Mint, 2.4f); break; }
                        if (SuitWound(19, me, greatAt)) greatV = -push * 12; else SuitThrow(push * 21 + Vector3.up * 4, 0.7f);
                    } if (greatFor > 3 || greatStruck && far > 20) { GreatGo(GreatDoes.Ride); greatNext = Random.Range(1.6f, 3); greatSide = -greatSide; } } break;
                case GreatDoes.Send: want = suitFly.Vel * 0.7f; top = Mathf.Max(18, suitFly.Speed); if ((greatNext -= dt) < 0) { greatNext = 0.24f; var side = great.transform.right * (greatRounds % 2 == 0 ? -1 : 1); SendAfter(greatAt + Vector3.up * 2.4f + side * 1.3f - great.transform.forward, Vector3.up * 16 + side * 12 + to.normalized * 6); if (--greatRounds <= 0) { GreatGo(GreatDoes.Ride); greatNext = Random.Range(2f, 3.4f); } } break;
                case GreatDoes.Vent:
                    // Open, and slower for as long as it lasts. That's your turn.
                    open = 1; hot = 1.3f; want = suitFly.Vel * 0.25f + to.normalized * Mathf.Clamp(far - 22, -8, 18) + Vector3.up * Mathf.Clamp(me.y - greatAt.y, -8, 8); top = 13; if (Random_(dt * 20)) SuitSmokeAt2(great.Cell, greatV + Vector3.up * 5); if (greatFor < dt * 1.5f) { AirSounds.Under("hiss", 1); if (greatStage < 3) Aside(Ines, Pick("It's open! Now!", "It has to breathe. Hit what's glowing!", "Shutters! Go, go!")); } if (greatFor > (bare ? 4 : 6.5f)) { GreatGo(GreatDoes.Ride); greatNext = Random.Range(0.8f, 1.8f); } break;
                case GreatDoes.Dazed: open = 1; hot = 0.2f + 0.8f * Mathf.PerlinNoise(Time.time * 9, 1); want = Vector3.down * 2; top = 8; great.Limp = 0.5f; if (Random_(dt * 12)) Bullets.Burst(greatAt + Random.insideUnitSphere * 2, Random.insideUnitSphere, Vector3.down, Bullets.Kind.Metal, 2); if (greatFor > greatDaze) { GreatGo(GreatDoes.Ride); greatNext = 1; } break;
                case GreatDoes.Dive:
                    // Down into the storm, and up again somewhere you aren't looking. Lightning shows you where.
                    if (greatFor < 2.6f) { want = new Vector3(greatV.x * 0.4f, -58, greatV.z * 0.4f); top = 60; pull = 60; } else if (greatFor < 5) { var o = Flat(SuitAhead).normalized; greatAt = new Vector3(me.x - o.x * 40, Mathf.Min(mine.ShipO.y + Workplace.CloudTop - 24, me.y - 45), me.z - o.z * 40); greatV = Vector3.zero; if (!greatStruck && greatFor > 3.4f) { greatStruck = true; mine.Under?.Strike(greatAt + Vector3.up * 14, 1); Thunder(1); Aside(Ines, "Under you! Behind you!"); } } else { want = to.normalized * 60; top = 64; pull = 90; if (far < 40 || greatFor > 8) { GreatGo(GreatDoes.Claw); greatFor = 0.4f; } } break;
                case GreatDoes.Fall: great.Limp = Mathf.MoveTowards(great.Limp, 1, dt); open = 1; hot = 0.3f; if (Random_(dt * 20)) SuitSmokeAt2(greatAt + Random.insideUnitSphere * 2, greatV); break;
            }
            if (greatNow != GreatDoes.Dazed && greatNow != GreatDoes.Fall) great.Limp = Mathf.MoveTowards(great.Limp, 0, dt * 2);
            if (greatNow == GreatDoes.Fall) want = (greatSpot - greatAt) * 0.8f; want = Vector3.ClampMagnitude(want, greatNow == GreatDoes.Fall ? 14 : top); bool deep = greatNow == GreatDoes.Dive; if (!deep && greatV.sqrMagnitude > 4) { float look = Mathf.Clamp(greatV.magnitude * 0.7f, 7, 34); foreach (float f in new[] { 0.4f, 1f }) if (!mine.ShipRoom(greatAt + greatV.normalized * look * f, 5)) { want += Vector3.up * 34 + Flat(greatAt - mine.ShipO - new Vector3(0, 0, 84)).normalized * 14; break; } }
            greatV = Vector3.MoveTowards(greatV, want, dt * pull); var p = greatAt + greatV * dt; float low = mine.ShipO.y + Workplace.CloudTop + 16; if (!deep && p.y < low) { p.y = low; greatV.y = Mathf.Max(0, greatV.y); } if (!deep && greatNow != GreatDoes.Fall && !mine.ShipRoom(p, 3.2f)) { p = greatAt + Vector3.up * 16 * dt; greatV *= 0.8f; } greatAt = p;
            if (greatNow != GreatDoes.Dazed && greatNow != GreatDoes.Fall) greatYaw = Mathf.MoveTowardsAngle(greatYaw, face, dt * (greatNow == GreatDoes.Vent ? 70 : 150)); greatOpen = bare ? 1 : Mathf.MoveTowards(greatOpen, open, dt * (open > greatOpen ? 2.6f : 1.4f)); greatMark.Alive = GreatUp && GreatBare; great.transform.SetPositionAndRotation(greatAt, Quaternion.Euler(0, greatYaw, 0)); great.Vel = greatV; great.Eye = me; great.Open = greatOpen; great.Hot = Mathf.MoveTowards(great.Hot, hot, dt * 2); great.Lamps = Mathf.MoveTowards(great.Lamps, lamps, dt * 2); great.Tick(dt); if (greatHum != null) greatHum.pitch = 0.55f + greatV.magnitude * 0.006f + great.Hot * 0.2f;
        }

        void LampBeams(float dt, Vector3 me)
        {
            float flick = 0.8f + 0.3f * Mathf.PerlinNoise(Time.time * 30, 0); for (int i = 0; i < 2; i++)
            {
                var l = lampBeam[i]; if (!great.Has("Hand" + (3 + i))) { l.enabled = false; continue; } var a = great.Hand(3 + i); var way = (lampAim - a).normalized; float len = 260; for (float d = 6; d < len; d += 1.2f) if (mine.Ship(a + way * d)) { len = d; if (Random_(0.3f)) Bullets.Burst(a + way * d, -way, way, Bullets.Kind.Metal, 2); break; }
                float along = Mathf.Clamp(Vector3.Dot(me - a, way), 0, len); float miss = (a + way * along - me).magnitude; if (miss < 1.3f && !suitFell) { if (!SuitWound(20 * dt, me, a)) suitFly.Add(0.28f * dt); else suitFly.Add(0.12f * dt); flyShake = Mathf.Max(flyShake, 0.4f); if (Random_(dt * 18)) Bullets.Burst(me, -way, way, Bullets.Kind.Metal, 2); len = along; }
                l.enabled = true; l.widthMultiplier = 0.5f * flick; l.SetPosition(0, a); l.SetPosition(1, a + way * len);
            }
        }
    }
}
