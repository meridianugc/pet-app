using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PocketPet
{
    /// Fighting in the Mule. It's tank plate: a rifle or a machine gun rings off it, sparks, leaves a mark and that's all, and
    /// now and then it comes straight back at whoever fired it. Two things down here can stop it, and you see both coming: a
    /// rocket, and the big gun on its stand. The guards find all that out while you walk at them, and it goes badly for their nerves.
    public partial class Life
    {
        partial class Foe { public bool Manned; public int Steady; public float Awe; public Vector3 RanAt; public float RanSince; }

        class PitHeavy { public Foe F; public int Kind; public Transform Gun, Barrel, Warhead; public Vector3 At, Aim; public float Yaw, Base, Pitch, Until, Next; public int Phase; public bool Tipped; }
        class PitRocket { public Transform T; public Vector3 V; public float Left; public ParticleSystem Trail; }
        const int BigGun = 0, Rocketeer = 1, InLine = 2;
        readonly List<PitHeavy> heavies = new List<PitHeavy>(); readonly List<PitRocket> pitRockets = new List<PitRocket>(); readonly List<(Foe f, float at)> comingBack = new List<(Foe, float)>();
        float muleSlowTill = -9, muleBlowAt = -9, muleRangAt = -9, muleMercy = 1, muleDark, goutAt = -9, goutLong = GoutReach, patchAt, lineFrom = -9; internal int muleRang, muleBlows, muleFalls, muleSeared; bool toldRocket, toldGun;
        ParticleSystem gout, goutCore, goutSmoke;

        static readonly string[] AweLines = { "It's not stopping! Why isn't it stopping?", "I'm hitting it! I AM hitting it!", "Shoot it in the face!", "What IS that thing?", "It just walks!", "They bounce off! They all bounce off!" };
        static readonly string[] MuleRunLines = { "I don't get paid for this!", "Run! It doesn't bleed!", "Back! Everybody back!", "Open the gate! OPEN THE GATE!", "Get away from it!" };

        // ---------- What bullets do to it ----------

        /// A bullet. It rings, it sparks, it leaves a mark.
        void MuleHurt(float dmg, Vector3 at)
        {
            if (muleFell) return; muleRang++; var way = (at - lastShotFrom).normalized; if (way.sqrMagnitude < 0.5f) way = -MuleAhead; var n = (Quaternion.Euler(Random.Range(-40, 40), Random.Range(-40, 40), 0) * -way).normalized;
            Bullets.Burst(at, n, way, Bullets.Kind.Metal, 1.3f); mule.Dent(at, way); WarLight.Flash(at + n * 0.25f, 3.5f, 1.3f, 0.05f); if (Time.time - muleRangAt > 0.045f) { muleRangAt = Time.time; Sfx(Random.value < 0.6f ? "impactPlate_light_000" : "metal_hit", Random.Range(0.28f, 0.5f)); Haptics.Hit(0.14f); }
            // From inside you see them burst across the slit.
            if (muleInside && Random.value < 0.35f) { var c = Rig.Cam.transform; Bullets.Burst(c.position + c.forward * 0.42f + c.right * Random.Range(-0.26f, 0.26f) + c.up * Random.Range(-0.13f, 0.13f), -c.forward * 0.3f + c.up * 0.6f, c.right * (Random.value < 0.5f ? 1 : -1), Bullets.Kind.Metal, 0.7f); }
            muleShake = Mathf.Max(muleShake, 0.07f); Foe by = null; float near = 1.5f; foreach (var f in foes) if (f.Active) { float m = Flat(f.Pos - lastShotFrom).magnitude; if (m < near) { near = m; by = f; } } if (by == null) return;
            float d = Flat(by.Pos - muleAt).magnitude; if (!Stays(by)) by.Awe += d < 14 ? 0.017f : 0.007f; if (d < 7 && Random.value < 0.11f) comingBack.Add((by, Time.time + 0.03f));
        }

        /// The one with the rocket, the one on the big gun and the line at the mouth stay where they are till they've had their try.
        static bool Stays(Foe f) => f.Manned && f.Steady > 0;

        /// It's as wide as a door and it doesn't dodge: most of what they fire lands somewhere on it.
        bool MuleTakesIt(Foe f, Arms.Gun gun, Vector3 start, Vector3 muzzle, float d)
        {
            if (!muleOn || mule == null || Random.value > Mathf.Clamp(0.86f - d * 0.014f, 0.4f, 0.8f)) return false; var way = Flat(muleAt - start).normalized; var side = Vector3.Cross(Vector3.up, way); var at = muleAt + Vector3.up * Random.Range(0.45f, 1.75f) + side * Random.Range(-0.34f, 0.34f) - way * 0.34f; if (FightMap.On && !FightMap.Clear(start, at)) return false;
            lastShotFrom = start; lastShotPower = GorePower(gun); MuleHurt(gun.Damage * 0.45f, at); Shot(muzzle, at, gun, false); return true;
        }

        /// Something that can stop it: a rocket, or the big gun. Big ones stagger it and take a plate along.
        void MuleBlow(float dmg, Vector3 at, Vector3 way, bool big)
        {
            if (muleFell || mulePinned) return; muleBlows++; muleHurtAt = muleBlowAt = Time.time; float was = muleHull; muleHull -= dmg * muleMercy / MuleTop; if (Shooting && !tourDies) muleHull = Mathf.Max(muleHull, 6); muleSlowTill = Mathf.Max(muleSlowTill, Time.time + (big ? 1.2f : 0.35f)); MuleWarm(big ? 0.05f : 0.004f); mule.Knock(); mule.Dent(at, way);
            Bullets.Burst(at, -way + Vector3.up * 0.4f, way, Bullets.Kind.Metal, 2); Sfx(big ? "impactPlate_heavy_001" : "metal_hit", big ? 1 : 0.7f); Haptics.Hit(big ? 1 : 0.5f); muleShake = Mathf.Max(muleShake, big ? 1.3f : 0.4f); if (big) muleVel = Flat(way).normalized * 2.2f;
            if ((big || Mathf.FloorToInt(was / 34) != Mathf.FloorToInt(Mathf.Max(muleHull, 0) / 34)) && muleLost < PlatesBy(mine.Id == "climb" ? climbAt : 0)) LosePlate(at - mule.ChestAt); if (muleHull > 0) return; muleHull = 0; muleFell = true; muleFalls++; muleMercy = muleFalls == 1 ? 0.6f : 0.4f; AirSounds.Under("breaker", 0.6f);
        }

        // ---------- Every frame ----------

        void MuleFightTick(float dt)
        {
            float now = Time.time; if (muleHull < 100 && now - muleBlowAt > 6 && (mine.Id == "climb" || mine.Id == "mine")) muleHull = Mathf.Min(100, muleHull + dt * 5);
            for (int i = comingBack.Count - 1; i >= 0; i--)
            {
                var (f, at) = comingBack[i]; if (now < at) continue; comingBack.RemoveAt(i); if (!f.Active || !foes.Contains(f)) continue; lastShotFrom = mule.ChestAt; lastShotPower = 1.1f; hitSide = Random.Range(0, 2); HitFoe(f, 48, f.Pos + Vector3.up * 1.2f); Nerves_(f.Pos, 9, 0.3f);
            }
            foreach (var f in foes.ToArray())
            {
                if (f.Body == null || f.Down || f.Team != 0 || f.Calm) continue; var to = Flat(f.Pos - muleAt); float d = to.magnitude;
                if (f.Leaving) { CowerTick(f, d, now); continue; } if (!f.Active) continue;
                // Right on top of them, and still walking.
                if (d < 4.5f && !Stays(f)) f.Awe += dt * 0.55f; if (d < 1.05f && muleVel.magnitude > 0.8f && f.Floor == 0 && !f.Manned && Vector3.Dot(muleVel.normalized, to) > 0.25f) Shoved(f, to);
                if (f.Awe > 0.45f && f.Saw && Random.value < dt * 0.5f) Shout(f, AweLines, 3.2f); if (f.Awe >= 1 && f.RunAt < 0 && !Stays(f)) { f.Manned = false; f.RunAt = now + Random.Range(0.05f, 0.7f); }
            }
            PitRocketsTick(dt); ShellBoxesTick(dt); if (muleDark > 0 && foes.Count > 0 && !PitFight) muleDark = Mathf.MoveTowards(muleDark, 0, dt * 0.25f);
        }

        /// Everybody who sees something like that happen near them.
        void Nerves_(Vector3 at, float reach, float by) { foreach (var f in foes) if (f.Active && !Stays(f) && Flat(f.Pos - at).magnitude < reach) f.Awe += by; }

        /// Four hundred pounds doesn't go round you.
        void Shoved(Foe f, Vector3 way)
        {
            f.Awe += 0.5f; f.OnBack = true; var back = -way; if (back.sqrMagnitude > 0.01f) f.Body.transform.rotation = Quaternion.LookRotation(back); ToFloor(f, Time.time + KnockTime + Random.Range(1.2f, 2.2f)); f.StaggerDir = way.normalized; f.NextShot = Time.time + 3; Sfx("impactSoft_heavy_000", 0.7f); Sfx("punch_big", 0.35f); Haptics.Hit(0.4f); Cry(f.Body, "hurt", 0.6f);
        }

        /// They ran, and there's a shut gate at the end of it: down on their knees. Out of sight, they're gone.
        void CowerTick(Foe f, float d, float now)
        {
            if (!f.Fled || f.Alight != null && !f.Alight.Out) return; float ran = now - f.DownAt; if (ran < 2.2f) { f.RanAt = f.Pos; f.RanSince = now; return; } if (Flat(f.Pos - f.RanAt).magnitude > 0.7f) { f.RanAt = f.Pos; f.RanSince = now; } if (now - f.RanSince < 0.8f && ran < 7) return;
            if (d > 9 && !Clear(muleAt, f.Pos)) { f.DownAt = now - 20; return; }
            f.Last = Ending.GiveUp; f.LastAt = now; f.LastUntil = now + 999; f.Leaving = f.Fled = false; f.RunAt = -1; f.SayAt = now + Random.Range(0.2f, 2); f.Phase = 0; if (f.Held != null) { DropGun(f.Held, f.Pos); f.Held = null; } var g = GunPose.On(f.Body); g.Crouch = 0; g.Lean = 0; g.Strafe = false; var pose = WoundPose.On(f.Body); pose.Now = WoundPose.Shape.Kneel; pose.Arms = Random.value < 0.5f ? WoundPose.Hands.Up : WoundPose.Hands.Head; f.Body.Play("idle", true, true);
        }

        // ---------- The flame ----------

        const float GoutReach = 7;
        /// What the torch turns into with the valve all the way open: seven meters of it. Steel it cuts only close up.
        void TorchBurns(Vector3 from, Vector3 d, float secs)
        {
            goutAt = Time.time; float reach = GoutReach; var chest = muleAt + Vector3.up * 1.2f; bool steel = false;
            for (float r = 0.2f; r < 2.1f && !steel; r += 0.25f) { var at = from + d * r; if (!MuleStrikes(at, secs * 1.5f * MuleArm, true)) continue; steel = true; reach = r; Bullets.Burst(at, -d + Vector3.up * 0.5f, d, Bullets.Kind.Metal, 1.5f); if (Random.value < 0.3f) Sfx("metal_hit", 0.14f); Haptics.Hit(0.12f); }
            if (!steel) { if (FightMap.On && FightMap.Ray(chest, Flat(d).normalized, GoutReach, out var wall, false, false)) reach = Mathf.Min(reach, Mathf.Max(0.6f, wall.Distance)); for (float r = 0.5f; r < reach; r += 0.3f) { var at = from + d * r; if (mine.MineRoof(at) < at.y || at.y < mine.MineFloor(at)) { reach = r; break; } } }
            goutLong = reach; WarLight.Flash(from + d * Mathf.Min(reach * 0.55f, 3.2f), 12, 2.5f + Mathf.Sin(Time.time * 47) * 0.6f, 0.16f);
            foreach (var f in foes.ToArray())
            {
                if (!f.Alive) continue; var to = f.Pos + Vector3.up * (f.Floor == 2 ? 0.4f : 1) - from; float along = Vector3.Dot(to, d); if (along < -0.2f || along > reach + 0.5f || (to - d * along).magnitude > 0.6f + Mathf.Max(0, along) * 0.13f) continue;
                Seared(f, 95 * secs, from);
            }
            BurnCrates(from, d, reach, secs); if (steel || Time.time < patchAt) return; patchAt = Time.time + 0.5f; blazes.RemoveAll(b => b.fire == null || b.fire.Out); if (blazes.Count >= 6) return; var end = from + d * Mathf.Max(0.8f, reach - 0.4f); end.y = mine.MineFloor(end); if (Flat(end - muleAt).magnitude > 2.2f) blazes.Add((Flames.Burn(end, 0.55f, 4.5f), true));
        }

        void Seared(Foe f, float dmg, Vector3 from)
        {
            f.HasHide = f.Manned = false; f.NextShot = Time.time + 2; f.HurtAt = f.Engaged = Time.time; if (f.Alight != null && f.Alight.Out) f.Alight = null;
            if (f.Alight == null) { muleSeared++; f.Alight = Flames.Burn(f.Pos + Vector3.up * 0.95f, 0.32f, 7, false, f.Body.transform); Cry(f.Body, "scream", 0.9f); Nerves_(f.Pos, 12, 0.42f); if (f.Active) { f.Awe = 1.2f; f.RunAt = Time.time + 0.1f; } }
            Scald(f, dmg, from);
        }

        void GoutTick()
        {
            if (mule == null) return; bool on = muleTorch && mule.Has("ForeL"); if (gout == null)
            {
                if (!on) return; gout = Flames.Puffs(mule.transform, "Flame", true, 0.5f, 0.99f, 130); goutCore = Flames.Puffs(mule.transform, "Flame core", true, 0.5f, 0.99f, 70); goutSmoke = Flames.Puffs(mule.transform, "Flame smoke", false, 0, 0.99f, 50);
                void Set(ParticleSystem ps, float rate, float angle, float small, float large) { var m = ps.main; m.loop = true; m.startSize = Flames.Two(small, large); m.startRotation = Flames.Two(0, 6.28f); var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = angle; s.radius = 0.04f; var e = ps.emission; e.rateOverTime = rate; }
                Set(gout, 88, 5.5f, 0.36f, 0.62f); Set(goutCore, 60, 2.2f, 0.16f, 0.28f); Set(goutSmoke, 15, 8, 0.5f, 0.9f); { var m = goutSmoke.main; m.gravityModifier = -0.12f; m.startColor = new Color(0.10f, 0.09f, 0.085f, 0.5f); m = gout.main; m.gravityModifier = -0.05f; }
                Flames.Grows(gout, 0.5f, 3.4f); Flames.Fade(gout, (0, 0.9f, new Color(1, 0.95f, 0.8f)), (0.35f, 0.95f, new Color(1, 0.74f, 0.38f)), (0.75f, 0.7f, new Color(0.95f, 0.38f, 0.12f)), (1, 0, new Color(0.45f, 0.10f, 0.03f))); Flames.Grows(goutCore, 0.6f, 2.2f); Flames.Fade(goutCore, (0, 1, Color.white), (0.6f, 0.8f, new Color(1, 0.9f, 0.62f)), (1, 0, new Color(1, 0.5f, 0.2f))); Flames.Grows(goutSmoke, 0.5f, 2.6f); Flames.Fade(goutSmoke, (0, 0, Color.white), (0.35f, 0.7f, Color.white), (1, 0, Color.white));
            }
            var way = Quaternion.LookRotation(MuleAhead); foreach (var ps in new[] { gout, goutCore, goutSmoke }) { ps.transform.SetPositionAndRotation(mule.TipAt + MuleAhead * (ps == goutSmoke ? 1.2f : 0.1f), way); if (on != ps.isEmitting) { if (on) ps.Play(); else ps.Stop(true, ParticleSystemStopBehavior.StopEmitting); } }
            if (!on) return; float k = Mathf.Clamp(goutLong, 0.9f, GoutReach); { var m = gout.main; m.startSpeed = Flames.Two(11, 14.5f); m.startLifetime = Flames.Two(k / 15, k / 11.5f); m = goutCore.main; m.startSpeed = Flames.Two(13, 16); m.startLifetime = Flames.Two(k / 30, k / 22); m = goutSmoke.main; m.startSpeed = Flames.Two(5, 8); m.startLifetime = Flames.Two(0.8f, 1.5f); }
            muleShake = Mathf.Max(muleShake, 0.05f);
        }

        // ---------- What can stop it ----------

        /// A rocket, the big gun, or somebody in the line at the mouth of the mine.
        Foe HeavyFoe(Foe f, string what, float yaw)
        {
            var h = new PitHeavy { F = f, Kind = what == "heavy" ? BigGun : what == "rpg" ? Rocketeer : InLine, At = f.Pos, Yaw = yaw, Base = yaw, Next = Time.time + Random.Range(1.2f, 2.2f), Phase = what == "line" ? -1 : 0 }; f.Manned = true; f.Steady = h.Kind == BigGun ? 3 : h.Kind == Rocketeer ? 2 : 1; f.Body.transform.rotation = Quaternion.Euler(0, yaw, 0); heavies.Add(h); if (h.Kind == InLine) return f;
            if (f.Held != null) Destroy(f.Held); var go = new GameObject(what); go.transform.SetParent(mine.transform, true); go.AddComponent<GunTag>().Gun = GunKey("ak47"); var muzzle = new GameObject("Muzzle").transform; muzzle.SetParent(go.transform, false); muzzle.localPosition = new Vector3(0, 0.1f, 0.62f); f.Held = go; var hold = go.AddComponent<GunHold>(); hold.Hand = f.Body.Hand; hold.Owner = f.Body.transform; hold.Raise = 1;
            if (h.Kind == Rocketeer) { h.Warhead = Launcher(go.transform); return f; }
            h.Gun = BuildBigGun(h.At = mine.MineNear(f.Pos.x - mine.O.x, f.Pos.z - mine.O.z, 0.7f), yaw, out h.Barrel); return f;
        }

        /// A tube on the shoulder with the rocket sticking out of the front of it. Gives back the rocket.
        Transform Launcher(Transform on)
        {
            var steel = Shapes.Mat(Shapes.Hex("#4A4D46"), 0.5f); var dark = Shapes.Mat(Shapes.Hex("#26282A"), 0.55f); var wood = Shapes.Mat(Shapes.Hex("#6B4327"), 0.35f); var k = new Kit(); Vector3 Z(float z, float y = 0.1f, float x = 0) => new Vector3(x, y, z);
            k.Tube(steel, Z(-0.42f), Z(0.42f), 0.024f, 14); k.Tube(steel, Z(-0.62f), Z(-0.42f), 0.024f, 14, true, 0.030f); k.Tube(dark, Z(-0.78f), Z(-0.62f), 0.052f, 16, false, 0.030f); k.Tube(wood, Z(-0.30f), Z(0.02f), 0.034f, 14); foreach (float z in new[] { -0.31f, 0.02f, 0.30f }) k.Tube(dark, Z(z), Z(z + 0.018f), 0.037f, 14); k.Tube(dark, Z(0, 0.08f), Z(-0.03f, -0.04f), 0.014f, 8); k.Tube(wood, Z(-0.20f, 0.08f), Z(-0.22f, -0.04f), 0.016f, 8);
            k.Tube(dark, Z(-0.02f, 0.13f), Z(-0.02f, 0.19f), 0.008f, 6); k.Tube(dark, Z(0.28f, 0.13f), Z(0.28f, 0.19f), 0.006f, 6); k.Tube(dark, Z(-0.10f, 0.18f, -0.045f), Z(0.04f, 0.18f, -0.045f), 0.019f, 10); k.Build(on, "Tube", true, true);
            var r = Rocket(on); r.localPosition = new Vector3(0, 0.1f, 0.44f); return r;
        }
        static Transform Rocket(Transform on)
        {
            var olive = Shapes.Mat(Shapes.Hex("#56603A"), 0.4f); var dark = Shapes.Mat(Shapes.Hex("#2A2C2A"), 0.5f); var tip = Shapes.Mat(Shapes.Hex("#A58B3A"), 0.6f); var t = new GameObject("Rocket").transform; t.SetParent(on, false); var k = new Kit(); Vector3 Z(float z) => new Vector3(0, 0, z);
            k.Tube(dark, Z(-0.20f), Z(0.02f), 0.018f, 10); k.Tube(olive, Z(0), Z(0.09f), 0.020f, 16, false, 0.046f); k.Tube(olive, Z(0.09f), Z(0.15f), 0.046f, 16, false, 0.048f); k.Tube(tip, Z(0.15f), Z(0.162f), 0.049f, 16); k.Tube(olive, Z(0.162f), Z(0.32f), 0.047f, 16, false, 0.014f); k.Tube(dark, Z(0.32f), Z(0.37f), 0.012f, 10, true, 0.006f); for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, 0, i * 90 + 45); k.Box(dark, Z(-0.15f) + q * new Vector3(0, 0.035f, 0), new Vector3(0.003f, 0.05f, 0.08f), q, Vector2.one, true, true); } k.Build(t, "Shape", true, true); return t;
        }

        /// The big gun: a heavy barrel with cooling ribs on three splayed legs, a belt out of a steel box, and a slotted shield the gunner looks through.
        Transform BuildBigGun(Vector3 at, float yaw, out Transform barrel)
        {
            at.y = mine.MineFloor(at); var root = new GameObject("The big gun").transform; root.SetParent(mine.transform, true); root.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var steel = Shapes.Mat(Shapes.Hex("#3B3E40"), 0.6f); var green = Shapes.Mat(Shapes.Hex("#4C5238"), 0.35f); var brass = Shapes.Mat(Shapes.Hex("#B8893A"), 0.75f); var dark = Shapes.Mat(Shapes.Hex("#232526"), 0.5f); var worn = Shapes.Mat(Shapes.Hex("#7C8084"), 0.7f);
            var s = new Kit(); var top = new Vector3(0, 1.06f, 0); foreach (float a in new[] { -42f, 42f, 180f }) { var way = Quaternion.Euler(0, a, 0) * Vector3.forward; var foot = way * 0.78f + Vector3.up * 0.03f; var mid = Vector3.Lerp(top, foot, 0.55f); s.Tube(green, top + Vector3.down * 0.08f, mid, 0.034f, 12); s.Tube(steel, mid - (foot - mid) * 0.15f, foot, 0.024f, 12); s.Tube(dark, mid - way * 0.005f + Vector3.up * 0.02f, mid + way * 0.02f - Vector3.up * 0.03f, 0.042f, 12); s.Box(dark, foot, new Vector3(0.13f, 0.03f, 0.17f), a, 0.5f, true, true); s.Tube(steel, mid + Vector3.down * 0.06f, new Vector3(0, 0.52f, 0), 0.010f, 6); }
            s.Tube(steel, new Vector3(0, 0.50f, 0), new Vector3(0, 1.10f, 0), 0.036f, 14); s.Tube(green, new Vector3(0, 0.98f, 0), new Vector3(0, 1.10f, 0), 0.075f, 18); s.Build(root, "Stand", true, true);
            barrel = new GameObject("Gun").transform; barrel.SetParent(root, false); barrel.localPosition = new Vector3(0, 1.22f, 0); var k = new Kit(); Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
            k.Box(steel, P(0, 0, -0.16f), new Vector3(0.11f, 0.14f, 0.62f), 0, 0.5f, true, true); k.Box(dark, P(0, 0.078f, -0.12f), new Vector3(0.10f, 0.022f, 0.34f), 0, 0.5f, true, true); k.Tube(steel, P(0, 0.01f, 0.15f), P(0, 0.01f, 0.52f), 0.040f, 16); for (int i = 0; i < 13; i++) k.Tube(dark, P(0, 0.01f, 0.20f + i * 0.026f), P(0, 0.01f, 0.211f + i * 0.026f), 0.050f, 16); k.Tube(steel, P(0, 0.01f, 0.52f), P(0, 0.01f, 1.18f), 0.025f, 14, false, 0.021f); k.Tube(dark, P(0, 0.01f, 1.18f), P(0, 0.01f, 1.34f), 0.036f, 14); foreach (float z in new[] { 1.21f, 1.26f, 1.31f }) k.Tube(worn, P(-0.039f, 0.01f, z), P(0.039f, 0.01f, z), 0.010f, 8);
            foreach (int e in new[] { -1, 1 }) { k.Tube(dark, P(e * 0.10f, -0.06f, -0.53f), P(e * 0.10f, 0.08f, -0.55f), 0.016f, 10); k.Tube(steel, P(e * 0.03f, 0, -0.46f), P(e * 0.10f, 0.02f, -0.54f), 0.010f, 8); for (int i = 0; i < 4; i++) k.Tube(worn, P(e * 0.056f, 0.04f, -0.40f + i * 0.14f), P(e * 0.062f, 0.04f, -0.40f + i * 0.14f), 0.010f, 6); }
            // The belt up out of its box, one brass round after another.
            k.Box(green, P(-0.24f, -0.16f, -0.05f), new Vector3(0.20f, 0.24f, 0.34f), 0, 0.5f, true, true); k.Box(dark, P(-0.24f, -0.035f, -0.05f), new Vector3(0.205f, 0.012f, 0.345f), 0, 0.5f, true, true); k.Tube(dark, P(-0.345f, -0.06f, -0.12f), P(-0.345f, -0.06f, 0.02f), 0.007f, 6); for (int i = 0; i < 9; i++) { float a = i / 8f; var c = P(Mathf.Lerp(-0.22f, -0.06f, a), Mathf.Sin(a * Mathf.PI * 0.8f) * 0.085f - 0.02f, -0.05f); k.Tube(brass, c + P(0, 0, -0.07f), c + P(0, 0, 0.03f), 0.0095f, 8); k.Tube(worn, c + P(0, 0, 0.03f), c + P(0, 0, 0.075f), 0.0075f, 8, true, 0.002f); }
            // A bent shield with a slot: bullets don't mind it, a flame goes round it.
            foreach (int e in new[] { -1, 1 }) { var turn = Quaternion.Euler(0, e * 16, 0); k.Box(green, P(e * 0.27f, 0.02f, 0.21f), new Vector3(0.40f, 0.62f, 0.014f), turn, Vector2.one, true, true); k.Box(steel, P(e * 0.27f, 0.325f, 0.205f), new Vector3(0.41f, 0.022f, 0.028f), turn, Vector2.one, true, true); k.Box(steel, P(e * 0.27f, -0.285f, 0.205f), new Vector3(0.41f, 0.022f, 0.028f), turn, Vector2.one, true, true); for (int i = 0; i < 4; i++) k.Tube(worn, P(e * 0.27f, -0.2f + i * 0.14f, 0.20f) + turn * P(e * 0.15f, 0, 0), P(e * 0.27f, -0.2f + i * 0.14f, 0.20f) + turn * P(e * 0.15f, 0, 0.022f), 0.011f, 6); }
            k.Box(green, P(0, 0.27f, 0.235f), new Vector3(0.18f, 0.12f, 0.014f), 0, 0.5f, true, true); k.Box(green, P(0, -0.17f, 0.235f), new Vector3(0.18f, 0.24f, 0.014f), 0, 0.5f, true, true); k.Build(barrel, "Barrel", true, true); LightUp(root.GetComponentsInChildren<Renderer>(true), at + Vector3.up); return root;
        }

        bool ManTick(Foe f, float dt)
        {
            var h = heavies.Find(x => x.F == f); if (h == null || !muleOn || mine == null) { f.Manned = false; return false; }
            float now = Time.time; var p = f.Pos; var goal = muleAt + Vector3.up * 1.25f; var to = Flat(muleAt - p); float d = to.magnitude; bool sees = Clear(p, muleAt); if (h.Kind == Rocketeer && !sees && h.Phase != 1) return false; if (sees && !f.Saw) f.Seen = now; f.Saw = sees; f.HasHide = f.Rush = false; f.Phase = 0; f.Engaged = now;
            if (h.Kind == BigGun) { BigGunTick(h, f, goal, d, sees, dt); return true; }
            f.Body.transform.rotation = Quaternion.Slerp(f.Body.transform.rotation, Quaternion.LookRotation(to.sqrMagnitude > 0.01f ? to : Vector3.forward), dt * 6); f.Body.Play("idle", false, true);
            if (h.Kind == InLine)
            {
                // Five of them side by side, everything they have, and then all of them empty at once.
                float t = Mathf.Repeat(now - lineFrom, 7.5f); bool firing = now > lineFrom && t < 4; f.OnKnee = foes.IndexOf(f) % 2 == 0; PoseFoe(f, goal, t < 4.3f, false, dt); if (firing && sees && f.Held != null && now >= h.Next) { h.Next = now + Random.Range(0.13f, 0.21f); f.LastShot = now; FoeShot(f, Arms.Guns[f.Gun], null, d); } else if (now > lineFrom && !firing && h.Phase != Mathf.FloorToInt((now - lineFrom) / 7.5f)) { h.Phase = Mathf.FloorToInt((now - lineFrom) / 7.5f); f.Steady = 0; PlayClip(Arms.Sound("empty"), 0.7f); } return true;
            }
            f.OnKnee = h.Phase == 1; PoseFoe(f, h.Phase == 1 ? h.Aim : goal, sees || h.Phase == 1, false, dt); if (h.Warhead != null && h.Phase != 2 && !h.Warhead.gameObject.activeSelf) h.Warhead.gameObject.SetActive(true);
            switch (h.Phase)
            {
                case 0: if (sees && d > 5 && now > h.Next) { h.Phase = 1; h.Until = now + 1.5f; h.Aim = goal; shoutAt = -99; Shout(f, new[] { "Rocket! Get down!", "Rocket! Heads!", "Clear behind me! Rocket!" }, 0); if (!toldRocket) { toldRocket = true; Aside(Ines, "Rocket! That one counts! Step sideways!", ines); } } break;
                // You can see where he's pointing it, and for the last of it he doesn't change his mind.
                case 1:
                    if (now < h.Until - 0.35f) h.Aim = goal; if (now < h.Until) break; h.Phase = 2; f.Steady--; h.Until = now + 5.5f; f.LastShot = now; var from = Muzzle(f.Held, p + Vector3.up * 1.3f); if (h.Warhead != null) h.Warhead.gameObject.SetActive(false); RocketOff(from, (h.Aim - from).normalized); var hold = f.Held != null ? f.Held.GetComponent<GunHold>() : null; if (hold != null) hold.Fired(1.2f); break;
                default: if (now > h.Until) { h.Phase = 0; h.Next = now + Random.Range(0.3f, 1); } break;
            }
            return true;
        }

        void RocketOff(Vector3 from, Vector3 way)
        {
            var t = Rocket(mine.transform); t.SetPositionAndRotation(from, Quaternion.LookRotation(way)); var trail = Flames.Puffs(t, "Trail", false, 0, 0.99f, 90); { var m = trail.main; m.loop = true; m.startLifetime = Flames.Two(0.9f, 1.8f); m.startSpeed = Flames.Two(0.1f, 0.5f); m.startSize = Flames.Two(0.22f, 0.4f); m.startRotation = Flames.Two(0, 6.28f); m.startColor = new Color(0.62f, 0.60f, 0.57f, 0.5f); var e = trail.emission; e.rateOverTime = 60; Flames.Grows(trail, 0.5f, 2.4f); Flames.Fade(trail, (0, 0.9f, Color.white), (1, 0, Color.white)); trail.Play(); }
            var burn = Flames.Puffs(t, "Burn", true, 0.5f, 0.99f, 30); { var m = burn.main; m.loop = true; m.startLifetime = Flames.Two(0.05f, 0.12f); m.startSpeed = Flames.Two(0, 1); m.startSize = Flames.Two(0.18f, 0.34f); var e = burn.emission; e.rateOverTime = 120; burn.transform.localPosition = new Vector3(0, 0, -0.24f); burn.Play(); } LightUp(t.GetComponentsInChildren<MeshRenderer>(true), from);
            pitRockets.Add(new PitRocket { T = t, V = way * 19, Left = 3.5f, Trail = trail }); Sfx("blast_b", 0.35f); PlayClip(AirSounds.Clip("suit_launch"), 0.5f); WarLight.Flash(from, 14, 7, 0.14f); for (int i = 0; i < 3; i++) Bullets.Burst(from - way * (0.9f + i * 0.4f), -way, way, Bullets.Kind.Soft, 2, new Color(0.7f, 0.68f, 0.64f, 0.6f));
        }

        void PitRocketsTick(float dt)
        {
            for (int i = pitRockets.Count - 1; i >= 0; i--)
            {
                var s = pitRockets[i]; if (s.T == null) { pitRockets.RemoveAt(i); continue; } var from = s.T.position; var way = s.V.normalized; float go = s.V.magnitude * dt; bool hit = false; var end = from + way * go; s.Left -= dt; var me = muleAt + Vector3.up * 1.2f;
                float along = Mathf.Clamp(Vector3.Dot(me - from, way), 0, go); var close = from + way * along; bool you = Flat(close - me).magnitude < 0.62f && Mathf.Abs(close.y - me.y) < 1.2f; if (you) { end = close; hit = true; }
                else if (FightMap.On && FightMap.Ray(from, way, go, out var wall, false, false)) { end = wall.Point - way * 0.1f; hit = true; } else if (mine.MineRoof(end) < end.y || end.y < mine.MineFloor(end) + 0.05f || s.Left < 0) hit = true;
                s.T.position = end; WarLight.Flash(end - way * 0.4f, 8, 3, 0.05f); if (!hit) continue; pitRockets.RemoveAt(i); s.Trail.transform.SetParent(mine.transform, true); s.Trail.Stop(true, ParticleSystemStopBehavior.StopEmitting); Destroy(s.Trail.gameObject, 2.5f); Destroy(s.T.gameObject);
                WarLight.Flash(end, 26, 12, 0.3f); Blow(end, 4, 90, false, 0.75f); var off = Flat(muleAt - end); if (you) MuleBlow(34, end, way, true); else if (off.magnitude < 3) { muleShake = Mathf.Max(muleShake, 0.8f); MuleBlow(13 * (1 - off.magnitude / 3.2f), me - off.normalized * 0.4f, off, false); }
            }
        }

        /// It swings slowly, it can't turn all the way round, and it has to stop now and then or the barrel goes.
        void BigGunTick(PitHeavy h, Foe f, Vector3 goal, float d, bool sees, float dt)
        {
            float now = Time.time; var pivot = h.Gun.position + Vector3.up * 1.22f; var to = goal - pivot; float want = Quaternion.LookRotation(Flat(to).sqrMagnitude > 0.01f ? Flat(to) : Vector3.forward).eulerAngles.y, off = Mathf.DeltaAngle(h.Base, want); bool can = Mathf.Abs(off) < 80 && sees; want = h.Base + Mathf.Clamp(off, -80, 80);
            if (can || h.Phase == 0) h.Yaw = Mathf.MoveTowardsAngle(h.Yaw, want, dt * (h.Phase == 2 ? 13 : 40)); h.Pitch = Mathf.MoveTowards(h.Pitch, Mathf.Clamp(-Mathf.Atan2(to.y, Mathf.Max(1, Flat(to).magnitude)) * Mathf.Rad2Deg, -14, 14), dt * 12); var turn = Quaternion.Euler(h.Pitch, h.Yaw, 0); h.Barrel.rotation = turn; var way = turn * Vector3.forward; float aimed = Mathf.Abs(Mathf.DeltaAngle(h.Yaw, want));
            var stand = h.Gun.position - Flat(way).normalized * 0.86f; stand.y = mine.MineFloor(stand); f.Body.transform.SetPositionAndRotation(stand, Quaternion.Euler(0, h.Yaw, 0)); f.Body.Play("idle", false, true); f.OnKnee = false; PoseFoe(f, pivot + way * 20, true, false, dt);
            if (Flat(muleAt - h.Gun.position).magnitude < 1.15f) { TipGun(h); f.Awe = 1.2f; return; }
            switch (h.Phase)
            {
                case 0: if (can && aimed < 7 && now > h.Next) { h.Phase = 1; h.Until = now + 0.85f; AirSounds.Under("latch", 0.9f); PlayClip(Arms.Sound("reload"), 0.7f); shoutAt = -99; Shout(f, new[] { "Big gun! Get out of the way!", "Get it in the open! I've got it!" }, 0); if (!toldGun) { toldGun = true; Aside(Ines, "The big one on the stand goes through plate! Get behind a rock till it stops!", ines); } } break;
                case 1: if (now > h.Until) { h.Phase = 2; h.Until = now + 2.3f; h.Next = now; } break;
                case 2:
                    if (now > h.Until || !sees && now > h.Until - 1.2f) { h.Phase = 3; f.Steady--; h.Until = now + 2.1f; if (sees && d < 22) Shout(f, new[] { "Barrel's hot! Hold on!", "Changing the belt!" }, 1); break; }
                    if (now < h.Next) break; h.Next = Mathf.Max(h.Next + 0.115f, now - 0.05f); f.LastShot = now; var from = h.Barrel.TransformPoint(0, 0.01f, 1.36f); var line = Stray(way, 1.1f); float reach = 60; FightMap.Hit wall = default; bool solid = FightMap.On && FightMap.Ray(from, line, 60, out wall, false, false); if (solid) reach = wall.Distance; else for (float r = 2; r < 60; r += 1) { var q = from + line * r; if (mine.MineRoof(q) < q.y || q.y < mine.MineFloor(q)) { reach = r; break; } }
                    var me = muleAt + Vector3.up * 1.2f; float along = Vector3.Dot(me - from, line); var close = from + line * along; bool you = along > 0 && along < reach && Flat(close - me).magnitude < 0.5f && Mathf.Abs(close.y - me.y) < 1.1f; if (you) reach = along - 0.3f; Shot(from, from + line * reach, Arms.Guns[GunKey("barrett")], false); WarLight.Flash(from, 11, 5, 0.05f); Bullets.Case(h.Barrel.TransformPoint(0.08f, 0, -0.1f), h.Barrel.right, false); h.Barrel.position -= way * 0.012f; h.Barrel.localPosition = Vector3.Lerp(h.Barrel.localPosition, new Vector3(0, 1.22f, 0), 0.5f);
                    if (you) MuleBlow(2.1f, from + line * reach, line, false); else Bullets.Burst(from + line * (reach - 0.05f), -line, line, Bullets.Kind.Stone, 2); break;
                default: if (Random.value < dt * 8) Bullets.Burst(h.Barrel.TransformPoint(0, 0.06f, 0.7f), Vector3.up, Vector3.down, Bullets.Kind.Soft, 0.7f, new Color(0.7f, 0.7f, 0.7f, 0.35f)); if (now > h.Until) { h.Phase = 0; h.Next = now + 0.2f; } break;
            }
        }
        void TipGun(PitHeavy h) { if (h.Tipped || h.Gun == null) return; h.Tipped = true; StartCoroutine(Tips(h.Gun, Flat(h.Gun.position - muleAt).normalized)); }
        IEnumerator Tips(Transform t, Vector3 way) { var from = t.rotation; var over = Quaternion.AngleAxis(78, Vector3.Cross(Vector3.up, way)) * from; for (float k = 0; k < 1 && t != null; k += Time.deltaTime / 0.5f) { t.rotation = Quaternion.Slerp(from, over, k * k); yield return null; } if (t == null) yield break; Sfx("impactPlate_heavy_001", 0.9f); muleShake = Mathf.Max(muleShake, 0.4f); }

        /// Rockets, guns and fires of a fight that's over.
        void HeaviesGone(bool all) { foreach (var s in pitRockets) if (s.T != null) Destroy(s.T.gameObject); pitRockets.Clear(); comingBack.Clear(); foreach (var h in heavies) if (all && h.Gun != null) Destroy(h.Gun.gameObject); heavies.Clear(); if (all) { foreach (var (fire, _) in blazes) if (fire != null) fire.Ends = Mathf.Min(fire.Ends, Time.time); } }

        // ---------- The mouth of the mine ----------

        class ShellBox { public Transform T; public float Heat, GoesAt = -1; public bool Gone; }
        readonly List<ShellBox> shellBoxes = new List<ShellBox>(); bool mouthBlew;

        /// A long box of shells with the lid off one side: planks, iron corners, rope to carry it by, and what's in it.
        void PutCrate(float x, float z, float yaw, bool open, bool second)
        {
            var at = mine.P0(x, 0, z); at.y = mine.MineFloor(at); var t = new GameObject("Shells").transform; t.SetParent(mine.transform, true); t.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var k = new Kit(); var wood = Shapes.Mat(Shapes.Hex("#5F6240"), 0.2f); var wood2 = Shapes.Mat(Shapes.Hex("#555838"), 0.2f); var bare = Shapes.Mat(Shapes.Hex("#8A6E48"), 0.2f); var iron = Shapes.Mat(Shapes.Hex("#3A3632"), 0.5f); var brass = Shapes.Mat(Shapes.Hex("#B98F3E"), 0.7f); var olive = Shapes.Mat(Shapes.Hex("#3F4A2E"), 0.45f); var red = Shapes.Mat(Shapes.Hex("#A3352A"), 0.3f); var rope = Shapes.Mat(Shapes.Hex("#9A8A66"), 0.1f);
            void Box(float y, bool lid) { const float L = 1.16f, D = 0.42f, H = 0.40f; for (int i = 0; i < 3; i++) foreach (int e in new[] { -1, 1 }) { k.Box(i % 2 == 0 ? wood : wood2, new Vector3(0, y + 0.07f + i * 0.13f, e * D / 2), new Vector3(L, 0.122f, 0.022f), 0, 0.5f, true, true); k.Box(i % 2 == 0 ? wood2 : wood, new Vector3(e * L / 2, y + 0.07f + i * 0.13f, 0), new Vector3(0.022f, 0.122f, D), 0, 0.5f, true, true); } k.Box(bare, new Vector3(0, y + 0.03f, 0), new Vector3(L, 0.02f, D), 0, 0.5f, true, true);
                foreach (int a in new[] { -1, 1 }) { foreach (int b in new[] { -1, 1 }) k.Box(iron, new Vector3(a * (L / 2 + 0.004f), y + H / 2, b * (D / 2 + 0.004f)), new Vector3(0.045f, H, 0.045f), 0, 0.5f, true, true); k.Box(wood, new Vector3(a * 0.34f, y + H / 2, D / 2 + 0.018f), new Vector3(0.07f, H, 0.02f), 0, 0.5f, true, true); k.Box(wood, new Vector3(a * 0.34f, y + H / 2, -D / 2 - 0.018f), new Vector3(0.07f, H, 0.02f), 0, 0.5f, true, true); for (int i = 0; i < 6; i++) { float u = i / 6f * Mathf.PI, v = (i + 1) / 6f * Mathf.PI; Vector3 R(float q) => new Vector3(a * (L / 2 + 0.03f), y + 0.28f - Mathf.Sin(q) * 0.09f, Mathf.Cos(q) * 0.10f); k.Tube(rope, R(u), R(v), 0.011f, 6); } }
                k.Box(red, new Vector3(0, y + 0.20f, D / 2 + 0.0125f), new Vector3(0.30f, 0.06f, 0.003f), 0, 0.5f, true, true); k.Box(red, new Vector3(0, y + 0.20f, -D / 2 - 0.0125f), new Vector3(0.30f, 0.06f, 0.003f), 0, 0.5f, true, true); if (lid) { for (int i = 0; i < 3; i++) k.Box(i % 2 == 0 ? wood2 : wood, new Vector3(0, y + H + 0.012f, -0.14f + i * 0.14f), new Vector3(L + 0.03f, 0.024f, 0.134f), 0, 0.5f, true, true); foreach (int a in new[] { -1, 1 }) k.Box(iron, new Vector3(a * 0.42f, y + H + 0.027f, 0), new Vector3(0.05f, 0.006f, D + 0.03f), 0, 0.5f, true, true); return; }
                for (int i = 0; i < 9; i++) { float u = -0.48f + i * 0.12f; k.Tube(brass, new Vector3(u, y + 0.27f, -0.18f), new Vector3(u, y + 0.27f, 0.04f), 0.045f, 12); k.Tube(olive, new Vector3(u, y + 0.27f, 0.04f), new Vector3(u, y + 0.27f, 0.18f), 0.042f, 12, true, 0.012f); } }
            Box(0, !open); if (second) Box(0.44f, true); if (open) for (int i = 0; i < 3; i++) k.Box(wood, new Vector3(-0.30f + 0.02f * i, 0.22f + i * 0.002f, 0.36f + i * 0.02f), new Vector3(0.9f, 0.13f, 0.022f), Quaternion.Euler(-14, 4, i * 2), Vector2.one, true, true); k.Build(t, "Box", true, true); LightUp(t.GetComponentsInChildren<Renderer>(true), at + Vector3.up * 0.8f); shellBoxes.Add(new ShellBox { T = t });
        }

        void BurnCrates(Vector3 from, Vector3 d, float reach, float secs)
        {
            foreach (var c in shellBoxes) { if (c.T == null || c.GoesAt > 0) continue; var to = c.T.position + Vector3.up * 0.4f - from; float along = Vector3.Dot(to, d); if (along < 0 || along > reach + 1 || (to - d * along).magnitude > 0.9f + along * 0.1f || (c.Heat += secs) < 0.5f) continue; LightCrate(c, 1.5f); }
        }
        void LightCrate(ShellBox c, float wait)
        {
            if (c.GoesAt > 0) return; c.GoesAt = Time.time + wait; Flames.Burn(c.T.position + Vector3.up * 0.4f, 0.45f, wait + 0.3f); foreach (var f in foes) if (f.Active) { f.Awe = 1.2f; if (f.RunAt < 0) { f.Manned = false; f.RunAt = Time.time + Random.Range(0.1f, 0.5f); } } shoutAt = -99; var who = foes.Find(f => f.Active); if (who != null) Shout(who, new[] { "The shells! RUN!" }, 0);
        }
        void ShellBoxesTick(float dt)
        {
            foreach (var c in shellBoxes)
            {
                if (c.Gone || c.GoesAt < 0 || Time.time < c.GoesAt || c.T == null) continue; c.Gone = mouthBlew = true; var at = c.T.position + Vector3.up * 0.4f; Destroy(c.T.gameObject); WarLight.Flash(at, 40, 16, 0.5f); Blow(at, 6, 220, false, 1.5f); muleShake = 1.7f; Flames.Burn(at + Vector3.down * 0.4f, 1.3f, 30); foreach (var o in shellBoxes) if (!o.Gone) LightCrate(o, Random.Range(0.25f, 0.6f)); return;
            }
        }

        /// Everybody who's left has come round to the front. They line up, they fire until they're empty, and it's still walking.
        IEnumerator AtTheMouth(Vector3 gate)
        {
            shellBoxes.Clear(); mouthBlew = false; Vector3 At(float x, float z) => mine.MineNear(x, z); PutCrate(49.9f, 112.5f, 8, true, false); PutCrate(49.4f, 115.5f, -6, false, true); PutCrate(46.4f, 112.4f, 84, false, true); foreach (var (x, z) in new[] { (47.9f, 112.9f), (47.6f, 113.5f), (47.8f, 114.1f), (47.5f, 114.7f), (47.9f, 115.2f) }) PitFoe(x, z, "line", 80);
            SendTo(ines, At(60.9f, 112.6f), 270, true); Goal("man-standing", "Keep walking"); goalAt = At(50.5f, 113.8f); lineFrom = Time.time + 999; float turnBy = Time.time + 9; while (MuleAhead.x > -0.5f && Time.time < turnBy && PitFight) yield return null; lineFrom = Time.time + 1.1f; var first = foes.Find(f => f.Active); if (first != null) { shoutAt = -99; Shout(first, new[] { "All of you, together! On me! FIRE!" }, 0); } bool told = false;
            while (muleAt.x > mine.O.x + 51.5f && PitFight && !mouthBlew)
            {
                if (!told && Time.time > lineFrom + 4.2f) { told = true; Aside(Ines, "That was everything they had. Burn it. Burn all of it.", ines); Goal("fire", "Hold the flame on the shells"); var c = shellBoxes.Find(x => x.T != null); if (c != null) goalAt = c.T.position; } if (muleFell) { muleFell = false; muleHull = 30; } yield return null;
            }
            if (!shellBoxes.Exists(c => c.GoesAt > 0)) { Goal("fire", "Hold the flame on the shells"); for (float t = 0; t < 22 && !shellBoxes.Exists(c => c.GoesAt > 0) && muleAt.x > mine.O.x + 47.5f; t += Time.deltaTime) { var c = shellBoxes.Find(x => x.T != null); if (c != null) goalAt = c.T.position; yield return null; } }
            if (shellBoxes.Exists(c => c.GoesAt > 0)) { goalAt = null; for (float t = 0; t < 3.2f && !shellBoxes.TrueForAll(c => c.Gone); t += Time.deltaTime) yield return null; yield return PitWait(0.5f); }
        }

        /// What you left burning in there, going up behind you while you walk away from it.
        IEnumerator MineBurns()
        {
            var at = mine.FlatO + new Vector3(0, 1.2f, -7); var m = mine; var fire = Flames.Burn(at, 2.6f, 70); fire.transform.SetParent(m.transform, true); foreach (float wait in new[] { 1.2f, 2.6f, 4.5f, 7f }) { yield return new WaitForSeconds(wait); if (mine != m) yield break; var p = at + new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0, 1.5f), Random.Range(-1, 2)); Flames.Blast(p, Random.Range(1.6f, 2.4f), m.MineFloor(p)); WarLight.Flash(p, 60, 14, 0.6f); float far = Flat(p - YouAt).magnitude; Sfx("blast", Mathf.Clamp01(1.15f - far / 90)); Sfx("blast_b", Mathf.Clamp01(1 - far / 90)); muleShake = Mathf.Max(muleShake, 0.9f); Haptics.Hit(0.7f); }
        }
    }
}
