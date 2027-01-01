using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PocketPet
{
    /// The suits in the salt mine and out on the salt. Down there the rock, the gates and the dead tanks stop you instead of the
    /// town's walls, nothing cruises, and a fist, a flame or a missile bends steel the way the Mule's claw did. Also what's
    /// there with you: Dray's trucks, to be picked up and thrown, and the prisoners, who have hammers. The missions are in LifeBack.cs.
    public partial class Life
    {
        /// Inside the rock, rather than out on the salt flat.
        bool Tunnels => InMine && mine.Id != "saltflat" && mine.Id != "aloft";
        bool suitFell; Renderer[] belowSkin; Suit belowSkinOf; float belowLitAt, belowMarksAt, saltTold; readonly Dictionary<Foe, SuitMark> foeMarks = new Dictionary<Foe, SuitMark>();

        /// Is there something solid here?
        bool AirHit(Vector3 q) => InMine ? mine.RockAt(q) || HoldWall(q) || InTruck(q) != null : flyAir != null && flyAir.Hit(q) || trucks.Count > 0 && InTruck(q) != null;

        static readonly Vector2[] bodyRound = { Vector2.zero, Vector2.right, Vector2.left, Vector2.up, Vector2.down };
        /// Would the whole of you, wings folded, be in the rock here?
        bool BodyInRock(Vector3 p, float floor)
        {
            float big = SuitNow.Big, r = 0.42f * big, tall = 1.95f * big;
            for (float up = 0.4f; ; up = Mathf.Min(up + 0.52f, tall)) { foreach (var a in bodyRound) { var q = p + new Vector3(a.x * r, up, a.y * r); if (q.y > floor + 0.3f && AirHit(q)) return true; } if (up >= tall) return false; }
        }

        // ---------- In and out ----------

        /// Another place under the ground, or the first one. Only while it's dark. Home is remembered, and you come back to it.
        IEnumerator BelowBecomes(string id)
        {
            if (InMine) { if (suitOn) SuitOffBelow(suitFly.Pos, 0); BelowAway(); }
            else
            {
                if (suitOn) LeaveSuitNow(suitFly.Pos, suitFly.Yaw); SuitAway(); if (InCar) ExitCar(); You.ResetAll(); if (Lab.Down) Lab.Put(Lab.Level.Up, OnGround(Manor.Court)); mineFrom = OnGround(Manor.Court); mineFace = suitHomeYaw; mineGridWas = You.Grid; mineViewWas = CameraRig.View.Overview; mineBoundsWas = Rig.Bounds; mineNeeds = (float[])Save.needs.Clone(); mineHp = Mathf.RoundToInt(Save.hp); wingBelow = true;
                You.Look.Rebuild(Save.body, Save.skin, Save.hair, 104, 103, 104, 1, 0); gunOut = false; fistsOn = false;
            }
            MineBecomes(id); StandInMule(); MochiAway = true; if (id == "mine") { mine.MineDoorFalls(1); mine.MineDoorGone(1); mine.MineGate(false, true); } You.transform.position = mine.Entry; suitFell = false; for (int i = 0; i < 3; i++) yield return null; Resources.UnloadUnusedAssets(); yield return null;
        }

        /// Into a suit, standing there already.
        void SuitUpBelow(Vector3 at, float yaw, int which)
        {
            if (suitOn) SuitOffBelow(at, yaw); SuitAway(); SuitIs = which; suitHull = 100; suit = Suit.Build(transform, at, yaw, which); WearSuit(); SuitMoves(at, yaw); SuitView(!CameraRig.ThirdPerson);
        }

        void SuitMoves(Vector3 at, float yaw) { suitFly.Stand(at, yaw); suitYaw = suitCamYaw = yaw; suitTilt = 0; suitCamHigh = at.y; flyGround = at.y; suitFell = false; suitStunned = 0; if (suit != null) { suit.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); suit.CutTrails(); } You.transform.position = at; trail.Clear(); }

        void SuitOffBelow(Vector3 at, float yaw)
        {
            if (!suitOn) return; SuitLogOff(); SuitFightAway(); suitOn = InPlane = false; suitOffAt = -99; suitAiming = suitPinned = suitLifts = false; HideSuitHud(); suitDeck = null; RaftsAway(); SplintersAway(); WarLight.Headlight(default, default, 1, 0); pineViewLock = false;
            foreach (var a in new[] { suitBurn, suitWind, suitBreath }) if (a != null) Destroy(a.gameObject); suitBurn = suitWind = suitBreath = null; SuitAway(); suitMade = false; belowSkin = null; belowSkinOf = null; foreach (var m in foeMarks.Values) { m.Alive = false; suitGoals.Remove(m); } foeMarks.Clear(); foeSkin.Clear();
            Rig.Cam.nearClipPlane = 0.1f; You.gameObject.SetActive(true); You.ResetAll(); You.transform.position = at; Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform;
        }

        /// Whatever the last place had in it besides people.
        void BelowAway()
        {
            foreach (var t in trucks) TruckGone(t); trucks.Clear(); freed.Clear(); if (cargoHold != null) Destroy(cargoHold.gameObject); cargoHold = null; if (heldBy != null) Destroy(heldBy.gameObject); heldBy = null; foreach (var m in truckGlow) Destroy(m); truckGlow.Clear(); if (houndTown != null && houndTown.Below) LooseAway(); if (belowSea != null) Destroy(belowSea); belowSea = null; belowOther.Clear(); SeaAway(); StormAway();
        }

        /// Way out on the salt there's nothing, and you come round by yourself.
        void SaltEdge(float dt)
        {
            if (OverStorm) { StormEdge(dt); return; } if (Tunnels) return; var p = suitFly.Pos - mine.FlatO; if (cargoHold != null) return; float dx = Mathf.Max(Mathf.Abs(p.x) - 95, 0), dz = PocketPet.Num.Max(-5 - p.z, p.z - 290, 0), dy = Mathf.Max(p.y - 170, 0); if (dy > 0 && !SuitNow.Heavy) suitFly.Vel += Vector3.down * dt * Mathf.Min(40, dy * 3); if (dx <= 0 && dz <= 0) return;
            float want = Yaw(new Vector3(-p.x, 0, 110 - p.z)), k = Mathf.Clamp01((dx + dz) / 60); if (Mathf.Abs(Mathf.DeltaAngle(suitYaw, want)) > 35) suitYaw = Mathf.MoveTowardsAngle(suitYaw, want, dt * Mathf.Lerp(60, 220, k)); suitFly.Vel += Quaternion.Euler(0, want, 0) * Vector3.forward * dt * 70 * k;
            if (Time.time > saltTold) { saltTold = Time.time + 25; Hud.Say("Nothing out there but salt. Turning back.", Hud.Gold, 3); }
        }

        // ---------- Every frame ----------

        readonly List<Renderer[]> belowOther = new List<Renderer[]>();       // things that stand still and need lighting now and then
        void BelowTick(float dt)
        {
            if (UnderSea) { DeepTick(dt); return; } FoesInMine(dt); var way = SuitAhead; float glare = suitFell ? Mathf.PerlinNoise(Time.time * 14, 2) : 1; WarLight.Headlight(suit.HeadAt + way * 0.2f, way, 38, 2.5f * glare);
            if (Time.time > belowLitAt)
            {
                belowLitAt = Time.time + 0.1f; if (belowSkin == null || belowSkinOf != suit) { belowSkinOf = suit; belowSkin = Array.FindAll(suit.GetComponentsInChildren<Renderer>(true), r => r is MeshRenderer); } LightUp(belowSkin, suitFly.Pos); foreach (var t in trucks) if (t.Skin != null && t.H.T != null && (t.H.T.position - suitFly.Pos).sqrMagnitude < 160 * 160) LightUp(t.Skin, t.H.T.position);
                if (hound != null && InMine) LightUp(houndSkinOf == hound ? houndSkin : houndSkin = Array.FindAll((houndSkinOf = hound).GetComponentsInChildren<Renderer>(true), r => r is MeshRenderer), houndAt); if (heldBy != null) LightUp(heldSkin, heldBy.transform.position);
            }
            if (Time.time > belowMarksAt)
            {
                // Anybody who's shooting at you can be marked for a Splinter.
                belowMarksAt = Time.time + 0.3f; foreach (var f in foes) if (f.Active && !foeMarks.ContainsKey(f)) { var g = f; var m = new SuitMark { Where = () => g.Body != null ? g.Pos + Vector3.up * 1.1f : Vector3.down * 99, Size = 1.6f }; m.Hit = at => PitBlast(at, 4.2f, 190, 0.8f, 0.9f); foeMarks[f] = m; suitGoals.Add(m); }
                foreach (var f in new List<Foe>(foeMarks.Keys)) if (!f.Active || !foes.Contains(f)) { var m = foeMarks[f]; m.Alive = false; suitGoals.Remove(m); foeMarks.Remove(f); }
            }
            FreedTick(); if (OverStorm) StormTick(dt);
        }
        Renderer[] houndSkin, heldSkin; DrayHound houndSkinOf;

        // ---------- What a fist, a flame and a missile do ----------

        /// The gates and the trucks. True if there was one of them here.
        bool HitsBelow(Vector3 at, float power, bool cut)
        {
            if (UnderSea) return SeaStrikes(at, power, cut); if (Tunnels && MuleStrikes(at, power, cut)) { if (!cut) flyShake = Mathf.Max(flyShake, 0.7f); return true; }
            var t = InTruck(at, cut ? 0.1f : 0.8f); if (t == null) return false; HurtTruck(t, power * 26); return true;
        }

        /// A bang under the ground: no street, no police, only whoever is standing there and whatever is shut.
        void PitBlast(Vector3 at, float reach, float dmg, float size, float steel)
        {
            if (UnderSea) { SeaBang(at, size); BangSeaDogs(at, reach, dmg); return; } float g = mine != null ? mine.MineFloor(at) : FlyFloor(at), far = (at - Rig.Cam.transform.position).magnitude; Flames.Blast(at, size, at.y < g + 2.5f ? g : -60); WarLight.Flash(at + Vector3.up * 0.4f, 10 + size * 12, 8 + size * 9, 0.3f); Sfx("blast", Mathf.Clamp01(1.1f - far / 260)); if (size > 1.2f) Sfx("blast_b", Mathf.Clamp01(1.05f - far / 260)); Bullets.Burst(at, Vector3.up, Vector3.down, Bullets.Kind.Stone, 2 + size); if (far < 70) { flyShake = Mathf.Max(flyShake, Mathf.Lerp(0.5f + size * 0.4f, 0.1f, far / 70)); Haptics.Hit(Mathf.Clamp01(1 - far / 70)); }
            foreach (var f in foes.ToArray())
            {
                if (!f.Alive) continue; var chest = f.Pos + Vector3.up; float d = (chest - at).magnitude; if (d > reach) continue; float k = Mathf.Min(1, (1 - d / reach) * 1.35f); if (d > 1.5f && mine != null && !mine.MineClear(at, f.Pos)) k *= 0.25f; if (k < 0.04f) continue; lastShotFrom = at - Vector3.up * 0.8f; lastShotPower = Mathf.Lerp(1.2f, 3.4f, k); if (k > 0.45f) fallAs = Falling.Limp; HitFoe(f, dmg * k, chest + (at - chest).normalized * 0.13f);
            }
            if (Tunnels) foreach (var o in new[] { Vector3.zero, Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) if (MuleStrikes(at + o * 0.7f, steel, false)) break;
            foreach (var t in trucks.ToArray()) { if (t.H.T == null) continue; float d = Flat(t.H.T.position - at).magnitude - 2; if (d < reach) HurtTruck(t, dmg * Mathf.Clamp01(1 - Mathf.Max(0, d) / reach)); }
            if (HoundUp) { float d = hound.Away(at); if (d < reach * 0.6f) HoundHit(at, dmg * 0.22f, HurtBy.Splinter); }
        }

        // ---------- Dray's trucks ----------

        /// A truck with a gun on the back. It comes along the salt, stops, and two men get down. Empty or not, it can be thrown.
        class PitTruck { public Heavy H; public Hauler Wheels; public float Hp = 260, V; public Vector3? To; public bool Out, Empty; public Renderer[] Skin; public SuitMark Mark; public int Crew = 2, Rounds; public bool Hunts, Charging; public float Next, Stun, Clock, Side = 1; }
        readonly List<PitTruck> trucks = new List<PitTruck>(); readonly List<Material> truckGlow = new List<Material>();

        PitTruck Truck(Vector3 at, float yaw, Vector3? to = null, int crew = 2)
        {
            if (truckGlow.Count == 0) { truckGlow.Add(new Material(Shapes.Glow(new Color(1, 0.94f, 0.8f)))); truckGlow.Add(new Material(Shapes.Glow(new Color(0.9f, 0.08f, 0.04f)))); }
            var w = new Hauler { Root = new GameObject("Dray's truck").transform }; w.Root.SetParent(InMine ? mine.transform : WingRoot, false); WarProps.Put("guntruck", w.Root); foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { 1.9f, -1.85f }) { var hub = new GameObject("Hub").transform; hub.SetParent(w.Root, false); hub.localPosition = new Vector3(s * 1.12f, 0.57f, z); hub.localRotation = Quaternion.Euler(0, s < 0 ? 180 : 0, 0); w.Wheels.Add((WarProps.Put("truckwheel", hub), s < 0 ? -1 : 1)); }
            HaulerLamps(w, truckGlow[0], truckGlow[1]); at.y = FlyFloor(at); w.Root.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var t = new PitTruck { Wheels = w, H = new Heavy { T = w.Root, Old = true, Long = 6.5f, Wide = 2.35f, High = 2.5f }, To = to, Crew = crew, Skin = w.Root.GetComponentsInChildren<Renderer>(true) };
            t.Mark = new SuitMark { T = w.Root, Lift = 1.4f, Size = 2.6f }; t.Mark.Hit = p => { if (InMine) PitBlast(p, 4.5f, 120, 0.9f, 0); else { BangAt(p, 0.9f); HurtTruck(t, 60); } }; suitGoals.Add(t.Mark); trucks.Add(t); if (to == null) { oldWrecks.Add(t.H); t.V = 0; } return t;
        }

        void TruckGone(PitTruck t) { t.Mark.Alive = false; suitGoals.Remove(t.Mark); oldWrecks.Remove(t.H); if (hefted == t.H) hefted = null; thrown.Remove(t.H); if (t.H.T != null) Destroy(t.H.T.gameObject); }

        PitTruck InTruck(Vector3 p, float slack = 0)
        {
            foreach (var t in trucks) { if (t.H.T == null || hefted == t.H || t.H.V.sqrMagnitude > 1) continue; var q = t.H.T.InverseTransformPoint(p); if (Mathf.Abs(q.x) < 1.2f + slack && Mathf.Abs(q.z) < 3.3f + slack && q.y > -slack && q.y < 2.5f + slack) return t; } return null;
        }

        void HurtTruck(PitTruck t, float dmg)
        {
            if (t.Out || t.H.T == null) return; t.Hp -= dmg; var at = t.H.T.position + Vector3.up * 1.2f; Bullets.Burst(at, Vector3.up, Vector3.down, Bullets.Kind.Metal, 2); if (t.Hp > 0) return; t.Out = true; t.Mark.Alive = false; suitGoals.Remove(t.Mark); burnt ??= Shapes.Mat(Shapes.Hex("#17140F"), 0.08f); gone ??= new Material(Resources.Load<Shader>("PocketPet/BloodPool")) { name = "Blown out" };
            Blacken(t.H.T); t.To = null; t.Empty = true; if (!oldWrecks.Contains(t.H) && hefted != t.H) oldWrecks.Add(t.H); if (InMine) PitBlast(at, 7, 170, 2, 0); else BangAt(at, 2); Flames.Burn(at, 1.4f, 40, false, t.H.T);
        }

        void TrucksTick(float dt)
        {
            foreach (var t in trucks)
            {
                if (t.H.T == null) continue; if (t.Hunts && !t.Out) { TruckHunts(t, dt); continue; } if (t.To is Vector3 to)
                {
                    var root = t.H.T; var way = Flat(to - root.position); float far = way.magnitude; t.V = Mathf.MoveTowards(t.V, far < 14 ? Mathf.Max(1.5f, far * 0.8f) : 13, dt * 7); if (far > 0.5f) { root.rotation = Quaternion.RotateTowards(root.rotation, Quaternion.LookRotation(way), dt * 50); var p = root.position + root.forward * t.V * dt; p.y = mine.MineFloor(p) + 0.03f * Mathf.PerlinNoise(p.z * 0.6f, 4); root.position = p; foreach (var (w, side) in t.Wheels.Wheels) w.Rotate(t.V * dt / 0.57f * Mathf.Rad2Deg * side, 0, 0, Space.Self); if (Random_(dt * 9)) SuitPuffs(p - root.forward * 3, false, 1, 1, 1.4f); }
                    if (far < 1.2f || Vector3.Dot(way, root.forward) < 0 && far < 8) { t.To = null; t.V = 0; oldWrecks.Add(t.H); Unload(t); Sfx("tire", 0.3f); } continue;
                }
                if (t.Out && hefted != t.H && Random_(dt * 2)) SuitSmokeAt(t.H.T.position + Vector3.up * 2);
            }
        }
        void BangAt(Vector3 at, float size) { float far = (at - Rig.Cam.transform.position).magnitude; Flames.Blast(at, size, FlyFloor(at)); Sfx("blast", Mathf.Clamp01(1.1f - far / 260)); if (size > 1.2f) Sfx("blast_b", Mathf.Clamp01(1.05f - far / 260)); if (far < 70) { flyShake = Mathf.Max(flyShake, Mathf.Lerp(0.5f + size * 0.4f, 0.1f, far / 70)); Haptics.Hit(Mathf.Clamp01(1 - far / 70)); } }

        /// One that was thrown comes down: that's the end of it, and of whichever it came down on.
        void TruckLands(Heavy h, Vector3 at) { foreach (var t in trucks.ToArray()) if (t.H == h) HurtTruck(t, 999); else if (t.H.T != null && hefted != t.H && Flat(t.H.T.position - at).magnitude < 5.5f) HurtTruck(t, 400); }

        /// Nobody at the wheel. It goes round you, fires, and then it comes straight at you.
        void TruckHunts(PitTruck t, float dt)
        {
            var root = t.H.T; if (hefted == t.H || thrown.Contains(t.H)) { t.Stun = 0; return; } float now = Time.time; var me = suitFly.Pos; var way = Flat(me - root.position); float far = way.magnitude; bool low = me.y - FlyFloor(me) < 2;
            if (now < t.Stun) { if (!oldWrecks.Contains(t.H)) { oldWrecks.Add(t.H); SolidAlong(t.H.Solid, root.position, root.eulerAngles.y, 6, 2.2f); } if (Random_(dt * 3)) SuitSmokeAt(root.position + root.forward * 2.6f + Vector3.up * 1.6f); return; } if (oldWrecks.Remove(t.H)) Unsolid(t.H);
            t.Clock -= dt; if (t.Clock < 0) { t.Charging = !t.Charging && low && far > 12; t.Clock = t.Charging ? 4 : Random.Range(4f, 7f); if (!t.Charging) t.Side = -t.Side; else PlayClip(CarSound.Any("skid") ?? CarSound.Any("thud"), Mathf.Clamp01(0.7f - far / 120)); }
            var aim = t.Charging ? way : way + Vector3.Cross(Vector3.up, way.normalized) * t.Side * 26 - way.normalized * 14; foreach (var o in trucks) if (o != t && o.H.T != null) { var off = Flat(root.position - o.H.T.position); if (off.magnitude < 9 && off.magnitude > 0.1f) aim += off.normalized * 18; }
            float turn = Mathf.DeltaAngle(root.eulerAngles.y, Yaw(aim)), top = t.Charging ? 20 : 12; t.V = Mathf.MoveTowards(t.V, top * Mathf.Clamp(1.2f - Mathf.Abs(turn) / 110, 0.35f, 1), dt * 9); float yaw = root.eulerAngles.y + Mathf.Clamp(turn, -1, 1) * Mathf.Min(Mathf.Abs(turn), (t.Charging ? 46 : 70) * dt); var p = root.position + Quaternion.Euler(0, yaw, 0) * Vector3.forward * t.V * dt; var a = Dunes.Area; p.x = Mathf.Clamp(p.x, a.xMin + 12, a.xMax - 20); p.z = Mathf.Clamp(p.z, a.yMin + 12, a.yMax - 12); p.y = FlyFloor(p);
            float H(float x, float z) => FlyFloor(new Vector3(x, p.y + 1, z)); var up = new Vector3(H(p.x - 1.5f, p.z) - H(p.x + 1.5f, p.z), 3, H(p.x, p.z - 1.5f) - H(p.x, p.z + 1.5f)).normalized; root.SetPositionAndRotation(p, Quaternion.Slerp(root.rotation, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-dt * 12))); foreach (var (w, side) in t.Wheels.Wheels) w.Rotate(t.V * dt / 0.57f * Mathf.Rad2Deg * side, 0, 0, Space.Self); if (Random_(dt * 12)) SuitPuffs(p - root.forward * 3, false, 1, 1.3f, 2);
            // Into you. A fist or the shield meets it, or your feet leave the ground.
            if (t.Charging && low && Mathf.Abs(way.x) < 7 && InTruck(me + Vector3.up, 0.8f * SuitNow.Big) == t && Vector3.Dot(way, root.forward) > 0)
            {
                var push = Flat(root.forward).normalized; t.Charging = false; t.Clock = 5; PlayClip(CarSound.Any("crash"), 1); Haptics.Hit(1); flyShake = Mathf.Max(flyShake, 0.9f); Bullets.Burst(me + Vector3.up - push, -push, push, Bullets.Kind.Metal, 4);
                if (now - punchAt < 0.6f || Shielded(root.position)) { t.V = 0; t.Stun = now + 10; root.position -= push * 1.6f; HurtTruck(t, 40); if (now > truckTold) { truckTold = now + 60; Hud.Say("It's stopped. Pick it up.", Hud.Gold, 2.5f); } return; } SuitWound(16, me + Vector3.up, root.position); SuitThrow(push * 10 + Vector3.up * 5, 0.5f); t.V *= 0.3f; return;
            }
            if (t.Charging || far > 85) return; if (now < t.Next) return; if (t.Rounds <= 0) { t.Rounds = 7; t.Next = now + Random.Range(1.6f, 3f); return; } t.Rounds--; t.Next = now + 0.12f;
            var from = root.position + root.up * 2.7f; var chest = SuitChest; float wide = 0.5f + far * 0.014f + suitFly.Speed * 0.06f; var at = chest + Random.insideUnitSphere * wide; bool hit = (at - chest).magnitude < 0.6f * SuitNow.Big; Bullets.Fired(from, hit ? chest : at + (at - from).normalized * 30, 1.8f, false); Clip("PocketPet/Audio/guns/bigrifle_" + (1 + t.Rounds % 4), 0.5f, from); if (hit && !SuitWound(3, chest, from)) { Spark(chest, true); flyShake = Mathf.Max(flyShake, 0.2f); }
        }
        float truckTold;
        void SuitSmokeAt(Vector3 at) { if (suitDust == null) return; suitDust.Emit(new ParticleSystem.EmitParams { position = at, velocity = Vector3.up * 1.6f, startSize = Random.Range(0.8f, 1.6f), startColor = new Color(0.08f, 0.075f, 0.07f, 0.45f), startLifetime = 2.4f }, 1); }

        /// They get down on the side away from you.
        void Unload(PitTruck t)
        {
            if (t.Empty) return; t.Empty = true; var side = t.H.T.right * (Vector3.Dot(t.H.T.right, suitFly.Pos - t.H.T.position) > 0 ? -1 : 1); for (int i = 0; i < t.Crew; i++) { var p = t.H.T.position + side * 2.1f + t.H.T.forward * (i * 2.2f - 1.4f) - mine.O; PitFoe(p.x, p.z, i == 1 ? "pkm" : "ak47", 80); }
        }

        // ---------- Everybody else ----------

        /// The ones you've let out, with whatever they could pick up. They keep behind you, and when there's a guard near they go for him.
        readonly List<Digger> freed = new List<Digger>(); float freedAt; Material hammerWood, hammerSteel;

        void Joins(Digger d, bool armed = true)
        {
            if (d == null || d.Look == null || freed.Contains(d)) return; GetUp(d); d.Guard = false; d.Does = PocketPet.Gesture.Kind.None; if (d.Look.TryGetComponent<PocketPet.Gesture>(out var g)) g.Clear(); freed.Add(d); if (!armed || d.Held != null || d.Look.Hand == null) return;
            hammerWood ??= Shapes.Mat(Shapes.Hex("#6B4E32"), 0.2f); hammerSteel ??= Shapes.Mat(Shapes.Hex("#4B4744"), 0.5f); var h = new GameObject("Hammer"); var k = new Kit(); bool bar_ = freed.Count % 3 == 0; k.Tube(bar_ ? hammerSteel : hammerWood, new Vector3(0, -0.18f, 0), new Vector3(0, 0.62f, 0), bar_ ? 0.014f : 0.019f, 8); if (!bar_) k.Box(hammerSteel, new Vector3(0, 0.62f, 0), new Vector3(0.09f, 0.1f, 0.24f), 0, 0.5f, true, true); else k.Tube(hammerSteel, new Vector3(0, 0.62f, 0), new Vector3(0, 0.68f, 0.07f), 0.014f, 8);
            k.Build(h.transform, "Tool", true, true); h.transform.SetParent(d.Look.Hand, false); var s = d.Look.Hand.lossyScale; h.transform.localScale = new Vector3(1 / Mathf.Max(0.01f, s.x), 1 / Mathf.Max(0.01f, s.y), 1 / Mathf.Max(0.01f, s.z)); h.transform.rotation = d.Look.transform.rotation * Quaternion.Euler(70, 0, 0); d.Held = h; d.Skin = null;
        }

        void FreedTick()
        {
            if (Time.time < freedAt) return; freedAt = Time.time + 0.3f; if (suitOn && Tunnels) { var on = suitFly.Pos; on.y = mine.MineFloor(on); if (trail.Count == 0 || Flat(trail[trail.Count - 1] - on).magnitude > 0.9f) { trail.Add(on); if (trail.Count > 60) trail.RemoveAt(0); } } int n = 0;
            foreach (var d in freed)
            {
                if (d.Look == null) continue; n++; Foe near = null; float least = 16; foreach (var f in foes) if (f.Active) { float q = (f.Pos - d.Look.transform.position).magnitude; if (q < least) { least = q; near = f; } }
                if (near != null)
                {
                    if (least > 1.7f) { if (Flat(near.Pos - d.Goal).magnitude > 1.2f) SendTo(d, near.Pos, -1, true); }
                    else { d.There = true; d.Yaw = Yaw(near.Pos - d.Look.transform.position); if (Time.time > d.NextAt) { d.NextAt = Time.time + Random.Range(1.0f, 1.5f); d.Look.Play("punch", true, true); lastShotFrom = d.Look.transform.position; lastShotPower = 1.6f; HitFoe(near, 42, near.Pos + Vector3.up * 1.3f); Sfx("punch_big", 0.4f); } }
                    continue;
                }
                Behind(d, 3 + n * 2);
            }
        }

        // ---------- The plane ----------

        Transform cargoHold; GameObject belowSea;
        /// The walls of the hold, from inside. Its back is open.
        bool HoldWall(Vector3 p) { if (cargoHold == null) return false; var q = cargoHold.InverseTransformPoint(p); return q.z > -9.6f && q.z < 9.4f && q.y > -0.5f && q.y < 6 && (Mathf.Abs(q.x) > 2.55f || q.y > 4.7f || q.z > 8.4f); }
        bool OnHold(Vector3 p, out float y) { y = 0; if (cargoHold == null) return false; var q = cargoHold.InverseTransformPoint(p); y = cargoHold.position.y; return Mathf.Abs(q.x) < 2.8f && q.z > -9.4f && q.z < 9 && q.y > -0.8f; }

        /// Ribs, rollers, straps, two rows of lamps, and the night where the ramp is down. Nose toward +z; you leave by the back.
        void BuildHold(Vector3 at, float yaw)
        {
            cargoHold = new GameObject("The hold").transform; cargoHold.SetParent(mine.transform, false); cargoHold.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var k = new Kit { Chart = true }; Material skin = Shapes.Mat(Shapes.Hex("#59605A"), 0.35f), rib = Shapes.Mat(Shapes.Hex("#7C8478"), 0.4f), deck = Shapes.Mat(Shapes.Hex("#3B3F41"), 0.45f), steel = Shapes.Mat(Shapes.Hex("#A3A8AA"), 0.65f), web = Shapes.Mat(Shapes.Hex("#A2322A"), 0.15f), yellow = Shapes.Mat(Shapes.Hex("#C79A2B"), 0.3f), wire = Shapes.Mat(Shapes.Hex("#1E2022"), 0.3f);
            // The tube, as ten flat sides.
            Vector3 Ring(int i, float z) { float a = Mathf.Lerp(-28, 208, i / 10f) * Mathf.Deg2Rad; return V3(Mathf.Cos(a) * 2.95f, 1.9f + Mathf.Sin(a) * 2.95f, z); } for (int j = 0; j < 9; j++) for (int i = 0; i < 10; i++) { float z = -9 + j * 2; k.Quad(skin, Ring(i, z), Ring(i + 1, z), Ring(i + 1, z + 2), Ring(i, z + 2), Vector2.zero, Vector2.right, Vector2.one, Vector2.up); k.Quad(skin, Ring(i, z + 2), Ring(i + 1, z + 2), Ring(i + 1, z), Ring(i, z), Vector2.zero, Vector2.right, Vector2.one, Vector2.up); }
            for (int j = 0; j <= 12; j++) { float z = -9 + j * 1.5f; for (int i = 0; i < 10; i++) k.Tube(rib, Ring(i, z) * 0.985f + V3(0, 0.03f, 0), Ring(i + 1, z) * 0.985f + V3(0, 0.03f, 0), 0.05f, 6); } foreach (int i in new[] { 2, 3, 7, 8 }) k.Tube(rib, Ring(i, -9) * 0.98f, Ring(i, 9) * 0.98f, 0.035f, 6);
            k.Box(deck, V3(0, -0.1f, 0), V3(5.3f, 0.2f, 18), 0, 0.5f, true, true); foreach (float x in new[] { -1.5f, -0.5f, 0.5f, 1.5f }) { k.Box(steel, V3(x, 0.01f, 0), V3(0.14f, 0.03f, 17.6f), 0, 0.5f, true, true); for (int j = 0; j < 44; j++) k.Tube(steel, V3(x - 0.05f, 0.03f, -8.6f + j * 0.4f), V3(x + 0.05f, 0.03f, -8.6f + j * 0.4f), 0.022f, 6); } foreach (int e in new[] { -1, 1 }) for (int j = 0; j < 30; j++) if (j % 2 == 0) k.Box(yellow, V3(e * 2.3f, 0.005f, -8.7f + j * 0.6f), V3(0.12f, 0.012f, 0.55f), 0, 0.5f, true, true);
            // Folded seats down both sides, and what's strapped to them.
            foreach (int e in new[] { -1, 1 }) for (int j = 0; j < 9; j++) { float z = -6.5f + j * 1.6f; k.Box(web, V3(e * 2.68f, 1.35f, z), V3(0.05f, 0.9f, 1.3f), 0, 0.5f, true, true); k.Box(web, V3(e * 2.5f, 0.78f, z), V3(0.4f, 0.05f, 1.3f), 0, 0.5f, true, true); k.Tube(steel, V3(e * 2.3f, 0.78f, z - 0.66f), V3(e * 2.3f, 0.78f, z + 0.66f), 0.022f, 7); foreach (int q in new[] { -1, 1 }) { k.Tube(steel, V3(e * 2.32f, 0.78f, z + q * 0.6f), V3(e * 2.6f, 0.05f, z + q * 0.6f), 0.018f, 6); k.Box(wire, V3(e * 2.62f, 1.35f, z + q * 0.3f), V3(0.03f, 0.9f, 0.05f)); } }
            k.Quad(rib, V3(-2.6f, 0, 9), V3(-2.6f, 4.8f, 9), V3(2.6f, 4.8f, 9), V3(2.6f, 0, 9), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Box(deck, V3(0, 1.1f, 8.95f), V3(0.9f, 2, 0.08f), 0, 0.5f, true, true); k.Tube(wire, V3(-1.9f, 4.35f, -9), V3(-1.9f, 4.35f, 9), 0.03f, 6); k.Tube(wire, V3(1.9f, 4.35f, -9), V3(1.9f, 4.35f, 9), 0.03f, 6);
            // The ramp, down, with its two rams.
            var down = Quaternion.Euler(-14, 0, 0); k.Box(deck, V3(0, -0.62f, -11), V3(4.9f, 0.18f, 4.2f), down, Vector2.one, true, true); for (int j = 0; j < 7; j++) k.Box(steel, V3(0, -0.52f, -11) + down * V3(0, 0, -1.8f + j * 0.6f), V3(4.6f, 0.05f, 0.07f), down, Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) k.Tube(steel, V3(e * 2.45f, 2.7f, -8.9f), V3(e * 2.35f, -0.7f, -12), 0.05f, 9); k.Build(cargoHold, "Hold", true, true);
            var glow = new Material(Shapes.Glow(new Color(1, 0.12f, 0.06f))); truckGlow.Add(glow); holdLamp = glow; var l = new Kit(); foreach (int e in new[] { -1, 1 }) for (int j = 0; j < 6; j++) l.Box(glow, V3(e * 1.75f, 4.3f, -7.5f + j * 3), V3(0.12f, 0.07f, 0.4f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) l.Box(glow, V3(e * 2.35f, 2.9f, -8.9f), V3(0.2f, 0.32f, 0.12f), 0, 0.5f, true, true); l.Build(cargoHold, "Lamps", false, false);
            var lit = new GameObject("Hold light").AddComponent<Light>(); lit.transform.SetParent(cargoHold, false); lit.transform.localPosition = V3(0, 3.6f, -2); lit.type = LightType.Point; lit.range = 14; lit.intensity = 1.6f; lit.shadows = LightShadows.None; holdLight = lit; HoldGreen(false);
        }
        Material holdLamp; Light holdLight;
        void HoldGreen(bool go) { var c = go ? new Color(0.16f, 1, 0.35f) : new Color(1, 0.14f, 0.07f); if (holdLamp != null) holdLamp.color = c; if (holdLight != null) holdLight.color = Color.Lerp(c, Color.white, 0.15f); }

        /// The salt goes on past what was modelled, dark and flat, so there's ground under you from up there.
        void SaltBelow()
        {
            var g = belowSea = new GameObject("Far salt"); g.transform.SetParent(mine.transform, false); var k = new Kit(); var m = new Material(Shapes.Glow(new Color(0.030f, 0.034f, 0.042f))); truckGlow.Add(m); const float R = 1500; float y = -0.35f; var o = mine.FlatO; k.Quad(m, o + V3(-R, y, -R), o + V3(-R, y, R), o + V3(R, y, R), o + V3(R, y, -R), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Build(g.transform, "Salt", false, false);
        }

        // ---------- The Anvil, with somebody else in it ----------

        Suit heldBy;
        /// It stands there with its arms up, holding whatever it's holding.
        void AnvilHolds(Vector3 at, float yaw) { heldBy = Suit.Build(mine.transform, at, yaw, 5); heldBy.Wear(); heldBy.Hold = true; heldBy.Heat = 0.5f; heldSkin = Array.FindAll(heldBy.GetComponentsInChildren<Renderer>(true), r => r is MeshRenderer); LightUp(heldSkin, at); }
    }
}
