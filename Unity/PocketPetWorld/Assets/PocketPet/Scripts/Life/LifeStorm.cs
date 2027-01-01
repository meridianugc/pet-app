using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PocketPet
{
    /// Over the weather, round Dray's ship: the storm that throws you back when you drop into it, the lightning, and the four guns
    /// on the shoulders of the gasbags. Also anything else in the air that can be hit, whatever it is. The ship is in WorkplaceAloft.
    public partial class Life
    {
        /// Something in the air that isn't the Hound: how far a point is from its skin, and what happens to it.
        class AirThing { public Func<Vector3, float> Away; public Action<Vector3, float, HurtBy> Hurt; public Action<float> Daze; public Func<Vector3> At; public bool On = true; }
        readonly List<AirThing> airThings = new List<AirThing>();
        AirThing ThingAt(Vector3 p, float slack) { foreach (var t in airThings) if (t.On && t.Away(p) < slack) return t; return null; }
        /// A blow, a flame or a blast here. True if there was something to feel it.
        bool HitThing(Vector3 p, float slack, float much, HurtBy by) { var t = ThingAt(p, slack); if (t == null) return false; t.Hurt(p, much, by); return true; }

        bool OverStorm => InMine && mine.Id == "aloft";
        float stormNext = 3, stormThunder = -1, stormLoud, stormTold, stormIn;

        /// Too far out, too high or too low: the wind has the last word.
        void StormEdge(float dt)
        {
            var o = mine.ShipO + new Vector3(0, 0, 84); var p = suitFly.Pos - o; float out_ = Mathf.Max(0, Flat(p).magnitude - 400), up = Mathf.Max(0, p.y - 230), low = Mathf.Max(0, Workplace.CloudTop - 4 - p.y);
            if (up > 0) suitFly.Vel += Vector3.down * dt * Mathf.Min(40, up * 3);
            if (low > 0) { suitFly.Vel += Vector3.up * dt * Mathf.Min(150, 26 + low * 5); if (suitFly.Vel.y < 0) suitFly.Vel = new Vector3(suitFly.Vel.x, suitFly.Vel.y * Mathf.Exp(-dt * 3), suitFly.Vel.z); suitTilt = Mathf.MoveTowards(suitTilt, 35, dt * Mathf.Min(120, low * 6)); flyShake = Mathf.Max(flyShake, 0.35f); }
            stormIn = low; if (out_ > 0) { float want = Yaw(Flat(-p)), k = Mathf.Clamp01(out_ / 80); if (Mathf.Abs(Mathf.DeltaAngle(suitYaw, want)) > 35) suitYaw = Mathf.MoveTowardsAngle(suitYaw, want, dt * Mathf.Lerp(60, 220, k)); suitFly.Vel += Quaternion.Euler(0, want, 0) * Vector3.forward * dt * 70 * k; }
            if ((out_ > 0 || low > 22) && Time.time > stormTold) { stormTold = Time.time + 25; Hud.Say(low > 22 ? "The storm throws you back up." : "Only weather out there. Turning back.", Hud.Gold, 3); }
        }

        void StormTick(float dt)
        {
            float eye = Rig.Cam.transform.position.y - mine.ShipO.y; WarLight.Cloud = Mathf.Clamp01(Mathf.InverseLerp(Workplace.CloudTop + 14, Workplace.CloudTop - 14, eye)); WarLight.You = suitFly.Pos + Vector3.up; var sea = mine.Under; if (sea == null) return;
            if (WarLight.Dawn < 0.4f && (stormNext -= dt) < 0)
            {
                stormNext = Random.Range(3.5f, 11); float a = Random.Range(0, 360f), far = Random.Range(180f, 620); var at = mine.ShipO + new Vector3(0, Workplace.CloudTop - 10, 84) + Quaternion.Euler(0, a, 0) * Vector3.forward * far; bool seen = far > 330 && Random_(0.45f); float loud = Mathf.InverseLerp(700, 150, far);
                sea.Strike(at + (seen ? Vector3.up * 30 : Vector3.zero), Mathf.Lerp(0.35f, 1, loud), seen ? at + new Vector3(Random.Range(-60f, 60), Random.Range(130f, 210), Random.Range(-60f, 60)) : (Vector3?)null); stormThunder = far / 340; stormLoud = loud;
            }
            if (stormThunder >= 0 && (stormThunder -= dt) < 0) Thunder(stormLoud);
            SkyGunsTick(dt); ShellsTick(dt); GreatTick(dt); SaleTick(dt);
        }
        void Thunder(float loud) { bool near = loud > 0.6f; PlayClip(Resources.Load<AudioClip>("PocketPet/Places/" + (near ? "thunder_near" : "thunder_far")), Mathf.Lerp(0.3f, 0.95f, loud)); if (near) { flyShake = Mathf.Max(flyShake, 0.5f); Haptics.Hit(0.5f); } }

        // ---------- Up again ----------

        /// The suit gave out up here: it drops, the storm has it, and Ines brings it back.
        IEnumerator SkyUp(Vector3 at, float yaw, bool onFeet, string say)
        {
            suitSpared = Mathf.Max(0.3f, suitSpared * 0.72f); suitPinned = true; yield return PitWait(0.8f); yield return Curtain(1, 0.5f); foreach (var f in foes.ToArray()) Remove(f); foes.Clear(); foeSkin.Clear(); lockFoe = null; gaveUpToast = false; foreach (var s in shells) ShellOff(s); foreach (var s in houndShots) if (s.On) HoundShotOff(s);
            suitHull = 100; suitFly.Heat = 0.15f; SuitMoves(at, yaw); if (!onFeet) { suitFly.Throw(at, Quaternion.Euler(0, yaw, 0) * Vector3.forward * 26); suitYaw = yaw; } yield return PitWait(0.6f); AirSounds.Under("breaker", 0.5f); yield return Curtain(0, 0.7f); suitPinned = false; if (say != null) Aside(Ines, say);
        }
        /// Until it's done, up here. again: what has to be there once more after you fell.
        IEnumerator UpHere(string icon, string text, Func<Vector3?> at, Func<bool> done, Vector3 from, float yaw, bool onFeet, Action again = null, Action<float> each = null)
        {
            Goal(icon, text); int falls = 0; while (!done()) { if (suitFell) { falls++; yield return SkyUp(from, yaw, onFeet, falls == 1 ? "I've got you. The wind brought you round. Go again." : "Shield first, then teeth."); again?.Invoke(); Goal(icon, text); } goalAt = at(); each?.Invoke(Mathf.Min(Time.deltaTime, 0.1f)); yield return null; } goalAt = null; GoalBar(-1, default);
        }

        // ---------- What the guns send up ----------

        class Flak { public Transform T; public TrailRenderer Tail; public Vector3 V; public float Age, Fuse; public bool On; }
        readonly List<Flak> shells = new List<Flak>(); static Material shellHot;
        void SendShell(Vector3 from, Vector3 v, float fuse)
        {
            var s = shells.Find(q => !q.On); if (s == null)
            {
                if (shells.Count >= 40) return; shellHot ??= Shapes.Glow(new Color(5, 2.6f, 0.9f)); var g = new GameObject("Shell"); g.transform.SetParent(transform, false); var k = new Kit(); k.Tube(shellHot, new Vector3(0, 0, -0.35f), new Vector3(0, 0, 0.35f), 0.07f, 7); k.Build(g.transform, "Shell", false, false);
                var t = g.AddComponent<TrailRenderer>(); t.sharedMaterial = shellHot; t.time = 0.16f; t.widthCurve = AnimationCurve.Linear(0, 0.13f, 1, 0); t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; shells.Add(s = new Flak { T = g.transform, Tail = t });
            }
            s.On = true; s.Age = 0; s.Fuse = fuse; s.V = v; s.T.SetPositionAndRotation(from, Quaternion.LookRotation(v)); s.T.gameObject.SetActive(true); s.Tail.Clear();
        }
        void ShellOff(Flak s) { s.On = false; if (s.T != null) s.T.gameObject.SetActive(false); }
        void ShellsTick(float dt)
        {
            foreach (var s in shells)
            {
                if (!s.On) continue; s.Age += dt; var p = s.T.position; var to = SuitChest - p; float t = Mathf.Clamp(Vector3.Dot(to, s.V) / Mathf.Max(1, s.V.sqrMagnitude), 0, dt); var close = p + s.V * t; float miss = (SuitChest - close).magnitude; p += s.V * dt;
                if (miss < 1.1f && suitOn) { ShellOff(s); Flames.Blast(close, 0.35f, -60); if (!SuitWound(5, SuitChest, close - s.V.normalized * 5)) { Haptics.Hit(0.4f); flyShake = Mathf.Max(flyShake, 0.3f); } continue; }
                // It goes off by itself where it thinks you'll be.
                if (s.Age > s.Fuse || AirHit(p)) { ShellOff(s); float far = (p - SuitChest).magnitude; Flames.Blast(p, 0.55f, -60); Clip("PocketPet/Audio/blast", Mathf.Clamp01(0.5f - far / 260), p); if (far < 7) { SuitWound(Mathf.Lerp(4, 0.6f, far / 7), SuitChest, p); flyShake = Mathf.Max(flyShake, 0.4f); } continue; }
                s.T.position = p;
            }
        }
        void ShellsAway() { foreach (var s in shells) if (s.T != null) Destroy(s.T.gameObject); shells.Clear(); }

        // ---------- The four guns ----------

        class SkyGun { public Transform Root, Turn, Tilt; public float Hp = 320, Next, Rounds, Stun, Kick; public SuitMark Mark; public AirThing Thing; public bool Dead; public Material Eye; }
        readonly List<SkyGun> skyGuns = new List<SkyGun>(); int GunsLeft => skyGuns.FindAll(g => !g.Dead).Count; bool gunsAwake;
        void PutGuns()
        {
            GunsAway(); gunsAwake = false; for (int i = 0; i < 4; i++)
            {
                var g = new SkyGun { Eye = new Material(Shapes.Glow(new Color(3, 0.5f, 0.2f))) }; g.Root = new GameObject("Sky gun").transform; g.Root.SetParent(mine.transform, false); g.Root.position = mine.ShipSpot("gun", i); g.Turn = new GameObject("Turn").transform; g.Turn.SetParent(g.Root, false); g.Tilt = new GameObject("Tilt").transform; g.Tilt.SetParent(g.Turn, false); g.Tilt.localPosition = V3(0, 1.5f, 0);
                Material navy = Shapes.Mat(Shapes.Hex("#2E3A4C"), 0.5f), dark = Shapes.Mat(Shapes.Hex("#15181D"), 0.55f), copper = Shapes.Mat(Shapes.Hex("#B07A4E"), 0.62f), steel = Shapes.Mat(Shapes.Hex("#8D949C"), 0.7f); var k = new Kit { Chart = true };
                k.Cyl(dark, V3(0, 0, 0), 1.45f, 0.22f, 26, true, 0.5f, 1.35f); k.Cyl(navy, V3(0, 0.22f, 0), 1.2f, 0.42f, 26, true, 0.5f, 0.86f); k.Ring(copper, V3(0, 0.24f, 0), 1.24f, 0.07f, 26); for (int b = 0; b < 12; b++) { float a = b * Mathf.PI / 6; k.Cyl(steel, V3(Mathf.Cos(a) * 1.32f, 0.2f, Mathf.Sin(a) * 1.32f), 0.055f, 0.06f, 7); }
                foreach (int e in new[] { -1, 1 }) { k.Box(navy, V3(e * 0.78f, 1.22f, -0.05f), V3(0.2f, 1.35f, 1.15f), 0, 0.5f, true, true); k.Box(copper, V3(e * 0.89f, 1.5f, 0), V3(0.05f, 0.5f, 0.5f), 0, 0.5f, true, true); k.Tube(steel, V3(e * 0.62f, 1.5f, 0), V3(e * 0.97f, 1.5f, 0), 0.2f, 18); k.Box(dark, V3(e * 1.12f, 1.05f, -0.35f), V3(0.42f, 0.66f, 0.72f), 0, 0.5f, true, true); for (int r = 0; r < 5; r++) k.Tube(copper, V3(e * 0.98f, 1.42f + r * 0.02f, -0.42f + r * 0.1f), V3(e * 0.6f, 1.56f, -0.2f + r * 0.1f), 0.035f, 6); }
                k.Build(g.Turn, "Stand", true, true); k = new Kit { Chart = true }; k.Box(dark, V3(0, 0, -0.2f), V3(1.05f, 0.62f, 1.5f), 0, 0.5f, true, true); k.Box(navy, V3(0, 0.36f, -0.25f), V3(0.8f, 0.14f, 1.2f), 0, 0.5f, true, true); k.Box(navy, V3(0, 0.1f, 0.62f), V3(1.3f, 0.95f, 0.09f), 0, 0.5f, true, true); k.Tube(g.Eye, V3(0, 0.47f, 0.3f), V3(0, 0.47f, 0.42f), 0.13f, 16); k.Tube(dark, V3(0, 0.47f, -0.3f), V3(0, 0.47f, 0.36f), 0.17f, 16);
                foreach (int e in new[] { -1, 1 }) foreach (float y in new[] { -0.14f, 0.17f }) { k.Tube(dark, V3(e * 0.3f, y, 0.5f), V3(e * 0.3f, y, 1.7f), 0.115f, 14); for (int r = 0; r < 7; r++) k.Tube(steel, V3(e * 0.3f, y, 0.85f + r * 0.12f), V3(e * 0.3f, y, 0.89f + r * 0.12f), 0.135f, 14); k.Tube(steel, V3(e * 0.3f, y, 1.7f), V3(e * 0.3f, y, 3.1f), 0.066f, 12); k.Tube(dark, V3(e * 0.3f, y, 3.05f), V3(e * 0.3f, y, 3.42f), 0.1f, 12, true, 0.13f); }
                k.Build(g.Tilt, "Barrels", true, true); g.Mark = new SuitMark { Where = () => g.Root != null ? g.Root.position + Vector3.up * 1.5f : Vector3.down * 999, Size = 2.2f }; g.Mark.Hit = at => { Flames.Blast(at, 0.8f, -60); Sfx("blast", 0.5f); HurtGun(g, at, 46); }; suitGoals.Add(g.Mark);
                g.Thing = new AirThing { Away = p => (p - g.Root.position - Vector3.up * 1.3f).magnitude - 1.5f, Hurt = (at, much, by) => HurtGun(g, at, by == HurtBy.Fist ? 130 : much), Daze = s => g.Stun = Mathf.Max(g.Stun, s * 1.6f), At = () => g.Root.position + Vector3.up * 1.4f }; airThings.Add(g.Thing); g.Next = 2 + i * 0.8f; skyGuns.Add(g);
            }
        }
        void HurtGun(SkyGun g, Vector3 at, float much)
        {
            if (g.Dead) return; g.Hp -= much; gunsAwake = true; Bullets.Burst(at, Vector3.up, Vector3.down, Bullets.Kind.Metal, 2); if (g.Hp > 0) { Sfx("metal_hit", 0.5f); return; } g.Dead = true; g.Mark.Alive = false; suitGoals.Remove(g.Mark); g.Thing.On = false; airThings.Remove(g.Thing); var c = g.Root.position + Vector3.up * 1.4f; PitBlast(c, 7, 160, 1.9f, 0); burnt ??= Shapes.Mat(Shapes.Hex("#17140F"), 0.08f); foreach (var r in g.Root.GetComponentsInChildren<Renderer>()) { var l = r.sharedMaterials; for (int i = 0; i < l.Length; i++) l[i] = burnt; r.sharedMaterials = l; }
            g.Tilt.localRotation = Quaternion.Euler(24, 0, 9); g.Turn.localRotation *= Quaternion.Euler(4, 0, -7); Flames.Burn(c, 1.2f, 9999, false, g.Root); Haptics.Hit(1);
        }
        void SkyGunsTick(float dt)
        {
            foreach (var g in skyGuns)
            {
                if (g.Dead) { if (Random_(dt * 3)) SuitSmokeAt(g.Root.position + Vector3.up * 2.5f); continue; } var muzzle = g.Tilt.position; var to = SuitChest - muzzle; float far = to.magnitude; const float Quick = 165; g.Kick = Mathf.MoveTowards(g.Kick, 0, dt * 3); bool on = gunsAwake && suitOn && !suitFell && far < 330 && g.Stun <= 0; g.Stun -= dt; if (g.Stun > 0) { g.Tilt.localRotation = Quaternion.RotateTowards(g.Tilt.localRotation, Quaternion.Euler(20, 0, 0), dt * 60); if (Random_(dt * 9)) Bullets.Burst(muzzle, Vector3.up, Vector3.down, Bullets.Kind.Metal, 1); }
                Shapes.SetColor(g.Eye, g.Stun > 0 ? new Color(0.1f, 0.05f, 0.04f) : on ? new Color(5, 0.7f, 0.3f) : new Color(1.2f, 0.4f, 0.2f)); if (!on) continue; var lead = SuitChest + suitFly.Vel * (far / Quick) * 0.85f - muzzle; float yaw = Yaw(Flat(lead)), up = Mathf.Asin(Mathf.Clamp(lead.normalized.y, -1, 1)) * Mathf.Rad2Deg; g.Turn.rotation = Quaternion.RotateTowards(g.Turn.rotation, Quaternion.Euler(0, yaw, 0), dt * 62); float have = -Mathf.DeltaAngle(0, g.Tilt.localEulerAngles.x); have = Mathf.MoveTowards(have, Mathf.Clamp(up, -14, 80), dt * 55); g.Tilt.localRotation = Quaternion.Euler(-have, 0, 0); g.Tilt.localPosition = V3(0, 1.5f, 0) - g.Tilt.localRotation * Vector3.forward * g.Kick * 0.22f;
                if ((g.Next -= dt) > 0) continue; if (Vector3.Angle(g.Tilt.forward, lead) > 9 || up < -14 || !mine.ShipClear(muzzle + g.Tilt.forward * 5, SuitChest)) { g.Next = 0.3f; continue; }
                if (g.Rounds <= 0) { g.Rounds = 8; g.Next = Random.Range(1.5f, 3.2f); continue; } int n = (int)g.Rounds--; g.Next = 0.11f; g.Kick = 1; var from = g.Tilt.TransformPoint(V3(n % 2 == 0 ? 0.3f : -0.3f, n % 4 < 2 ? -0.14f : 0.17f, 3.5f)); var way = (lead.normalized + Random.insideUnitSphere * 0.028f).normalized; SendShell(from, way * Quick, far / Quick + Random.Range(-0.05f, 0.09f)); WarLight.Flash(from, 14, 7); Clip("PocketPet/Audio/guns/bigrifle_" + (1 + n % 4), 0.8f, from);
            }
        }
        void GunsAway() { foreach (var g in skyGuns) { g.Mark.Alive = false; suitGoals.Remove(g.Mark); airThings.Remove(g.Thing); if (g.Root != null) Destroy(g.Root.gameObject); if (g.Eye != null) Destroy(g.Eye); } skyGuns.Clear(); }
        void StormAway() { SaleAway(); GreatAway(); GunsAway(); ShellsAway(); airThings.Clear(); }
    }
}
