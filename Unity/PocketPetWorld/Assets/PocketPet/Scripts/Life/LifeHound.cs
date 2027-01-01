using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The first Hound. It lies half asleep in the Sandline Dunes among the cars it has torn up, and wakes for one thing:
    /// somebody in a suit. It circles and fires its twin guns, runs at you and jumps, throws wrecks, and sends up
    /// three slow missiles. Its flanks are the way in: the side plates come off, and what's behind them burns.
    /// Leave, and it lies down again. The body is DrayHound; the suit's weapons are in LifeSuitFight.
    public partial class Life
    {
        enum HoundIs { Sleep, Wake, Stalk, Burst, Leap, Volley, Fling, Reel, Dead }
        enum HurtBy { Splinter, Lance, Torch, Fist, Heavy }

        const float HoundWhole = 1300, PlateWhole = 220, HoundWakes = 62, HoundLeaves = 270; static readonly Vector3 HoundSpot = new Vector3(-352, 0, -132);
        DrayHound hound; HoundIs houndNow; float houndHp, houndFor, houndNext, houndTurn = 1, houndGone = -9999, houndLost, houndRounds, houndRoundClock, houndHitTold, houndShown; readonly float[] plate = new float[2]; Vector3 houndAt, houndVel, houndLeap; bool houndJumped, houndTouched; int houndPick; float houndYaw; bool houndComing;
        readonly List<SuitMark> houndMarks = new List<SuitMark>(); readonly List<Rect> houndSolid = new List<Rect>(); GameObject houndSite; AudioSource houndVoice, houndMotor;

        float HoundFull => HoundWhole * (houndTown != null ? houndTown.Tough : 1);
        /// Awake and able to be hurt.
        bool HoundUp => hound != null && houndNow != HoundIs.Dead && houndNow != HoundIs.Sleep;
        /// Somewhere in town instead of the dunes: a street or a yard, and what's open in it. Set by a mission.
        class HoundGround
        {
            public Vector3 Den; public float Yaw, Tough = 1; public bool Hold, Below, High; public Rect Area; public Vector3[] Wrecks = new Vector3[0]; public const float Cell = 0.5f; bool[,] shut; int nx, nz;
            /// Every wall in there, drawn half a Hound fatter on a grid, so asking about a spot costs nothing.
            public void Read(List<Rect> solids, float fat)
            {
                nx = Mathf.CeilToInt(Area.width / Cell); nz = Mathf.CeilToInt(Area.height / Cell); shut = new bool[nx, nz];
                foreach (var r in solids) { if (!r.Overlaps(Area)) continue; int x0 = Mathf.Max(0, Mathf.FloorToInt((r.xMin - fat - Area.xMin) / Cell)), x1 = Mathf.Min(nx - 1, Mathf.FloorToInt((r.xMax + fat - Area.xMin) / Cell)), z0 = Mathf.Max(0, Mathf.FloorToInt((r.yMin - fat - Area.yMin) / Cell)), z1 = Mathf.Min(nz - 1, Mathf.FloorToInt((r.yMax + fat - Area.yMin) / Cell)); for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) shut[x, z] = true; }
            }
            public bool Open(Vector3 p) { int x = Mathf.FloorToInt((p.x - Area.xMin) / Cell), z = Mathf.FloorToInt((p.z - Area.yMin) / Cell); return shut != null && x >= 0 && z >= 0 && x < nx && z < nz && !shut[x, z]; }
            /// The nearest open spot.
            public Vector3 Near(Vector3 p) { for (float r = 0; r < 40; r += 0.7f) for (int a = 0; a < 16; a++) { var q = p + Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward * r; if (Open(q)) return q; } return p; }
        }
        HoundGround houndTown; float houndStuck;
        Vector3 HoundDen => houndTown != null ? houndTown.Den : HoundSpot;
        float SandAt(Vector3 p) => InMine ? mine.MineFloor(p) : houndTown != null && houndTown.High ? Mtn.H(p.x, p.z) : houndTown != null ? PocketPet.Town.GroundY(p.x, p.z, 1.5f) : Dunes.H(p.x, p.z);
        /// Somewhere it can go.
        bool HoundOn(Vector3 p) => InMine ? !Tunnels : houndTown != null ? houndTown.Area.Contains(new Vector2(p.x, p.z)) && (houndTown.High || p.y < 6) : Dunes.OnSand(p);

        // ---------- Being there ----------

        void HoundTick(float dt)
        {
            if (Town == null || dt <= 0) return; var me = suitOn ? suitFly.Pos : MePos; float far = Flat(me - (hound != null ? houndAt : HoundDen)).magnitude;
            if (hound == null) { if (far < 230 && me.z > -5000 && (houndTown != null || Time.time - houndGone > 240) && !(houndTown != null && houndTown.Hold) && !InTower && !Deployed && !houndComing) { houndComing = true; StartCoroutine(SetUpHound()); } return; }
            if (far > 330 && (houndNow == HoundIs.Sleep || houndNow == HoundIs.Dead)) { HoundAway(); return; }
            if (houndGuest) HoundFollows(dt, me); else HoundThinks(dt, HoundPrey(me), far); if (hound == null) return;
            hound.transform.SetPositionAndRotation(houndAt, Quaternion.Euler(0, houndYaw, 0)); hound.Vel = houndVel; hound.Tick(dt); HoundShotsTick(dt);
            if (houndMotor != null) { float on = houndNow == HoundIs.Sleep || houndNow == HoundIs.Dead ? 0 : 0.55f; houndMotor.volume = Mathf.MoveTowards(houndMotor.volume, on, dt); houndMotor.pitch = 0.75f + houndVel.magnitude * 0.035f + (1 - houndHp / HoundWhole) * 0.2f; houndMotor.transform.position = houndAt + Vector3.up * 2; }
        }

        /// Loaded a piece at a time while you're still far off, so nothing stops for it.
        IEnumerator SetUpHound()
        {
            foreach (string path in new[] { "Packs/Suit/bl-hound", "PocketPet/Suit/hound", "PocketPet/Suit/saltfire-worn", "PocketPet/Suit/rust" }) { var load = path.StartsWith("Packs") ? Resources.LoadAsync<GameObject>(path) : (ResourceRequest)Resources.LoadAsync<Texture2D>(path); while (!load.isDone) yield return null; }
            houndComing = false; if (hound != null) yield break;
            var here = houndSite = new GameObject("The Hound's sand"); houndSite.transform.SetParent(transform, false); houndAt = HoundDen; houndAt.y = SandAt(houndAt); houndYaw = houndTown != null ? houndTown.Yaw : 118; houndVel = Vector3.zero;
            hound = DrayHound.Build(houndSite.transform, houndAt, houndYaw, SandAt); if (!hound.Ready) { HoundAway(); houndGone = Time.time; yield break; } hound.Step = HoundStep; houndHp = HoundFull; plate[0] = plate[1] = PlateWhole; HoundLiesDown(); hound.Low = hound.Rest = 1;
            for (int i = 0; i < 4; i++) { int n = i; var m = new SuitMark { Where = () => hound == null ? Vector3.zero : n == 0 ? hound.HeadAt : n == 1 ? hound.Side(-1) : n == 2 ? hound.Side(1) : hound.Middle + Vector3.up * 0.9f, Size = 1.7f }; m.Hit = at => { HoundHit(at, 26, HurtBy.Splinter); Flames.Blast(at, 0.8f, -60); Sfx("blast", 0.5f); }; houndMarks.Add(m); suitGoals.Add(m); }
            AudioSource Src(string name, float reach) { var a = new GameObject(name).AddComponent<AudioSource>(); a.transform.SetParent(houndSite.transform, false); a.spatialBlend = 1; a.minDistance = 14; a.maxDistance = reach; a.rolloffMode = AudioRolloffMode.Linear; a.playOnAwake = false; return a; }
            houndVoice = Src("Voice", 320); houndMotor = Src("Motor", 160); houndMotor.clip = AirSounds.Clip("under_works"); houndMotor.loop = true; houndMotor.volume = 0; if (houndMotor.clip != null) houndMotor.Play();
            // What it has brought home: five cars, black and half sunk.
            burnt ??= Shapes.Mat(Shapes.Hex("#17140F"), 0.08f); gone ??= new Material(Resources.Load<Shader>("PocketPet/BloodPool")) { name = "Blown out" };
            var kinds = new[] { "bl-taxi", "bl-van", "bl-delivery", "bl-taxi", "bl-police" }; var spots = new[] { (13f, 6f, 40f), (-9f, 15f, 205f), (17f, -13f, 300f), (-15f, -9f, 110f), (3f, -20f, 10f) };
            if (houndTown != null) { spots = new (float, float, float)[houndTown.Wrecks.Length]; for (int i = 0; i < spots.Length; i++) { var d = houndTown.Wrecks[i] - HoundDen; spots[i] = (d.x, d.z, i * 73 % 360); } }
            for (int i = 0; i < spots.Length; i++)
            {
                yield return null; if (houndSite != here) yield break; var model = Catalog.Find(kinds[i % kinds.Length]); if (model == null) continue; var g = new GameObject("Old wreck"); g.transform.SetParent(houndSite.transform, false); var body = Instantiate(model, g.transform, false); foreach (var c in body.GetComponentsInChildren<Collider>()) Destroy(c); foreach (var a in body.GetComponentsInChildren<Animator>()) Destroy(a); if (houndTown != null) Blacken(body.transform); else Rusted(body);
                bool any = false; var box = new Bounds(); foreach (var r in body.GetComponentsInChildren<MeshRenderer>()) { if (!any) box = r.bounds; else box.Encapsulate(r.bounds); any = true; } if (!any) { Destroy(g); continue; } body.transform.localPosition -= new Vector3(box.center.x - g.transform.position.x, box.min.y - g.transform.position.y, box.center.z - g.transform.position.z);
                bool side = box.size.x > box.size.z; if (side) body.transform.localRotation = Quaternion.Euler(0, 90, 0) * body.transform.localRotation; var h = new Heavy { T = g.transform, Old = true, Long = Mathf.Max(box.size.x, box.size.z), Wide = Mathf.Min(box.size.x, box.size.z), High = box.size.y }; g.transform.rotation = Quaternion.Euler(0, spots[i].Item3, 0); RestWreck(h, HoundDen + new Vector3(spots[i].Item1, 0, spots[i].Item2));
            }
        }

        static Material rust; readonly List<Mesh> rustShapes = new List<Mesh>();
        /// A car's whole body as one rusty shape, windows gone. The rust is laid on from whichever side each face looks at.
        void Rusted(GameObject body)
        {
            if (rust == null) { rust = new Material(Shapes.Mat(Color.white, 0.12f)) { name = "Rust" }; var tex = Resources.Load<Texture2D>("PocketPet/Suit/rust"); if (tex != null) { if (rust.HasProperty("_BaseMap")) rust.SetTexture("_BaseMap", tex); rust.mainTexture = tex; } }
            var parts = new List<CombineInstance>(); var back = body.transform.worldToLocalMatrix; var made = new List<GameObject>();
            foreach (var r in body.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null) continue; if (!f.sharedMesh.isReadable) { Blacken(body.transform); return; } var mats = r.sharedMaterials; made.Add(r.gameObject);
                for (int i = 0; i < f.sharedMesh.subMeshCount; i++) if (i >= mats.Length || mats[i] == null || !mats[i].name.ToLowerInvariant().Contains("glass")) parts.Add(new CombineInstance { mesh = f.sharedMesh, subMeshIndex = i, transform = back * r.transform.localToWorldMatrix });
            }
            var m = new Mesh { name = "Rusted car", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.CombineMeshes(parts.ToArray(), true, true); var v = m.vertices; var n = m.normals; if (n.Length != v.Length) { m.RecalculateNormals(); n = m.normals; } var uv = new Vector2[v.Length]; var scale = body.transform.lossyScale; float shift = rustShapes.Count * 0.37f;
            for (int i = 0; i < v.Length; i++) { var p = Vector3.Scale(v[i], scale) / 1.7f; float x = Mathf.Abs(n[i].x), y = Mathf.Abs(n[i].y), z = Mathf.Abs(n[i].z); uv[i] = (x > y && x > z ? new Vector2(p.z, p.y) : y > z ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y)) + Vector2.one * shift; }
            m.uv = uv; m.colors = null; m.RecalculateTangents(); m.UploadMeshData(true); rustShapes.Add(m); foreach (var g in made) if (g != null) { if (g == body) { Destroy(g.GetComponent<MeshRenderer>()); Destroy(g.GetComponent<MeshFilter>()); } else g.SetActive(false); }
            var one = new GameObject("Rusted"); one.transform.SetParent(body.transform, false); one.AddComponent<MeshFilter>().sharedMesh = m; one.AddComponent<MeshRenderer>().sharedMaterial = rust;
        }

        void HoundAway()
        {
            foreach (var m in houndMarks) { m.Alive = false; suitGoals.Remove(m); } houndMarks.Clear(); foreach (var h in oldWrecks) { Unsolid(h); if (h.T != null) Destroy(h.T.gameObject); } oldWrecks.Clear(); if (hefted != null && hefted.Old) hefted = null; thrown.RemoveAll(h => h.Old);
            foreach (var m in rustShapes) Destroy(m); rustShapes.Clear(); HoundSoft(); foreach (var s in houndShots) if (s.T != null) Destroy(s.T.gameObject); houndShots.Clear(); if (houndSite != null) Destroy(houndSite); houndSite = null; hound = null; houndNow = HoundIs.Sleep;
        }

        void HoundSoft() { foreach (var r in houndSolid) { Car.Solids.Remove(r); Town.Solids.Remove(r); } houndSolid.Clear(); }

        /// Lying down, it's something you walk round like anything else.
        void HoundLiesDown() { houndNow = HoundIs.Sleep; houndFor = 0; houndVel = Vector3.zero; if (hound.Air) { hound.Air = false; houndAt.y = SandAt(houndAt); hound.Plant(); } HoundDrops(); hound.Dark = true; hound.Jaw = 0; HoundSoft(); SolidAlong(houndSolid, houndAt, houndYaw, 4.2f, 2.3f); }

        void HoundRests() { if (HoundUp) { houndHp = HoundFull; HoundLiesDown(); foreach (var s in houndShots) HoundShotOff(s); } }

        // ---------- What it does ----------

        void HoundGo(HoundIs to) { houndNow = to; houndFor = 0; houndJumped = houndTouched = false; }

        bool HoundSees(Vector3 at) { var from = houndAt + Vector3.up * 2.9f; var d = at - from; float far = d.magnitude; for (float s = 3; s < far - 2; s += 2.5f) { var p = from + d * (s / far); if (houndTown != null ? AirHit(p) : p.y < SandAt(p) && Dunes.OnSand(p)) return false; } return true; }

        void HoundThinks(float dt, Vector3 me, float far)
        {
            houndFor += dt; float angry = Mathf.InverseLerp(HoundWhole * 0.6f, HoundWhole * 0.15f, houndHp); var to = Flat(me - houndAt); var chest = me + Vector3.up * 1.2f; hound.Heat = Mathf.Lerp(0.35f, 1, angry); var want = Vector3.zero; float turnTo = houndYaw, turn = 110, low = 0, jaw = 0;
            switch (houndNow)
            {
                case HoundIs.Sleep:
                    low = 1; hound.Rest = Mathf.MoveTowards(hound.Rest, 1, dt * 0.8f); if (suitOn && (me - houndAt).magnitude < HoundWakes && SuitStage < 4 && (houndTown != null || Dunes.OnSand(houndAt))) HoundWakesUp(); break;
                case HoundIs.Wake:
                    low = 1 - Mathf.SmoothStep(0, 1, (houndFor - 0.7f) / 0.8f); jaw = Mathf.Clamp01(Mathf.Sin((houndFor - 1.3f) / 1.1f * Mathf.PI)); hound.Eye = hound.Gun = chest; turnTo = Yaw(to); turn = houndFor > 1 ? 80 : 0; if (houndFor > 2.6f) { HoundGo(HoundIs.Stalk); houndNext = 0.8f; } break;
                case HoundIs.Dead: hound.Dead = Mathf.Clamp01(houndFor / 1.1f); hound.Heat = Mathf.Lerp(1, 0, houndFor / 6); if (houndFor > 6) hound.Dark = true; houndVel = Vector3.zero; return;
                case HoundIs.Reel: low = 0.75f + 0.1f * Mathf.Sin(houndFor * 9); jaw = 0.5f; hound.Eye = houndAt + Quaternion.Euler(0, houndYaw + 40 * Mathf.Sin(houndFor * 5), 0) * Vector3.forward * 6; if (houndFor > 3.2f) { HoundGo(HoundIs.Stalk); houndNext = 0.9f; } break;
                case HoundIs.Burst:
                case HoundIs.Volley:
                case HoundIs.Stalk:
                    hound.Eye = hound.Gun = chest;
                    // Round you at a distance, now one way and now the other, up onto the next ridge if there's one between.
                    { bool sees = HoundSees(chest); float wish = sees ? houndTown != null ? 17 : 25 : houndTown != null ? 6 : 12, off = to.magnitude - wish; var in_ = to.normalized; var side = Vector3.Cross(Vector3.up, in_) * houndTurn; want = (side * (sees ? 1 : 0.5f) + in_ * Mathf.Clamp(off / 9, -1.2f, 1.6f)).normalized * Mathf.Lerp(6, 8.5f, angry) * (houndNow == HoundIs.Volley ? 0.25f : houndNow == HoundIs.Burst ? 0.6f : 1); turnTo = Yaw(want);
                      if (houndNow == HoundIs.Burst) HoundFires(dt, chest, sees); else if (houndNow == HoundIs.Volley) HoundVolley(); else if ((houndNext -= dt) < 0) HoundPicks(me, to.magnitude, sees); }
                    break;
                case HoundIs.Leap: HoundLeaps(dt, me, to, ref want, ref turnTo, ref turn, ref low, ref jaw); break;
                case HoundIs.Fling: HoundFlings(dt, me, ref want, ref turnTo, ref turn, ref jaw); break;
            }
            if (houndNow != HoundIs.Sleep) hound.Rest = Mathf.MoveTowards(hound.Rest, 0, dt * (houndNow == HoundIs.Wake && houndFor < 0.6f ? 0 : 1.8f)); hound.Low = Mathf.MoveTowards(hound.Low, low, dt * 3.4f); hound.Jaw = Mathf.MoveTowards(hound.Jaw, jaw, dt * 6);
            if (!hound.Air)
            {
                // It goes where its nose points, like anything on four legs.
                houndYaw = Mathf.MoveTowardsAngle(houndYaw, turnTo, turn * dt); float v = want.magnitude; if (v > 0.1f) want = Quaternion.Euler(0, houndYaw, 0) * Vector3.forward * v * Mathf.Clamp01(1.15f - Mathf.Abs(Mathf.DeltaAngle(houndYaw, turnTo)) / 100);
                houndVel = Vector3.MoveTowards(houndVel, want, dt * 16); houndAt = HoundWalks(houndAt, houndVel * dt); houndAt.y = SandAt(houndAt);
            }
            if (!HoundUp) return;
            // You can't stand inside it, and it can't walk through you.
            if (suitOn) { float near = hound.Away(SuitChest); if (near < 0.55f && !hound.Air) { var push = Flat(suitFly.Pos - houndAt); push = push.sqrMagnitude > 0.01f ? push.normalized : Vector3.right; suitFly.Pos += push * Mathf.Min(0.55f - near, dt * 12); if (suitFly.Speed > 25) { SuitKnock(suitFly.Hit(suitFly.Pos, push), SuitChest); hound.Jolt(0.8f); HoundHit(SuitChest, 40, HurtBy.Heavy); } } }
            // Nobody to fight: it goes back to sleep where it stands.
            houndLost = !suitOn || (me - houndAt).magnitude > HoundLeaves ? houndLost + dt : 0; if (houndLost > (suitOn ? 7 : 1.5f)) { houndLost = 0; HoundRests(); }
        }

        static float Yaw(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        /// In town there are walls: along them, or back the other way.
        Vector3 HoundWalks(Vector3 from, Vector3 by)
        {
            var to = HoundKeepsIn(from + by); if (houndTown == null || !houndTown.Open(from)) return to; if (houndTown.Open(to)) { houndStuck = Mathf.Max(0, houndStuck - Time.deltaTime); return to; }
            if ((houndStuck += Time.deltaTime) > 0.5f) { houndStuck = 0; houndTurn = -houndTurn; } var x = new Vector3(to.x, to.y, from.z); var z = new Vector3(from.x, to.y, to.z); return houndTown.Open(x) ? x : houndTown.Open(z) ? z : from;
        }
        Vector3 HoundKeepsIn(Vector3 p) { if (houndTown != null) { var t = houndTown.Area; p.x = Mathf.Clamp(p.x, t.xMin + 1, t.xMax - 1); p.z = Mathf.Clamp(p.z, t.yMin + 1, t.yMax - 1); return p; } var a = Dunes.Area; p.x = Mathf.Clamp(p.x, a.xMin + 16, a.xMax - 24); p.z = Mathf.Clamp(p.z, a.yMin + 16, a.yMax - 16); return p; }

        void HoundWakesUp()
        {
            HoundSoft(); HoundGo(HoundIs.Wake); houndLost = 0; hound.Dark = false; houndPick = 0; HoundSays(0.42f, 1); PlayClip(AirSounds.Clip("under_blastdoor"), 0.7f); SuitPuffs(houndAt, false, 22, 2.6f, 7); flyShake = Mathf.Max(flyShake, 0.4f); Haptics.Hit(0.8f);
            if (Save.hounds == 0) Hud.Say("It's one of Dray's machines. The sides are thin: get the plates off.", Hud.Coral, 5);
        }

        void HoundSays(float pitch, float loud) { if (houndVoice == null) return; houndVoice.transform.position = hound.HeadAt; houndVoice.pitch = pitch; var c = Resources.Load<AudioClip>("PocketPet/Audio/dog_growl"); if (c != null) houndVoice.PlayOneShot(c, loud); }

        void HoundStep() { float near = (houndAt - Rig.Cam.transform.position).magnitude; if (near > 90) return; float k = 1 - near / 90; PlayClip(CarSound.Any("thud"), 0.22f * k * k); if (near < 25) flyShake = Mathf.Max(flyShake, 0.12f * (1 - near / 25)); }

        /// Each kind of attack in turn, and only ones that make sense from here.
        void HoundPicks(Vector3 me, float far, bool sees)
        {
            float high = me.y - SandAt(me); houndTurn = UnityEngine.Random.value < 0.35f ? -houndTurn : houndTurn;
            for (int i = 0; i < 5; i++)
            {
                switch (houndPick++ % 5)
                {
                    case 0: case 2: if (!sees || far > 170) continue; houndRounds = 6 + (houndHp < HoundWhole / 2 ? 3 : 0); houndRoundClock = 0.55f; HoundGo(HoundIs.Burst); return;
                    case 1: if (high > 9 || far > 55 || far < 7 || !HoundOn(me)) continue; HoundGo(HoundIs.Leap); houndRoundClock = 1; HoundSays(0.6f, 0.9f); return;
                    case 3: if (far > 220) continue; houndRounds = 3; houndRoundClock = 0.7f; HoundGo(HoundIs.Volley); return;
                    case 4: if (high > 30 || far > 75 || NearWreck(26) == null) continue; HoundGo(HoundIs.Fling); return;
                }
            }
            houndNext = 0.6f;
        }

        void HoundCalms() { HoundGo(HoundIs.Stalk); houndNext = Mathf.Lerp(2.4f, 1.1f, Mathf.InverseLerp(HoundWhole, HoundWhole * 0.2f, houndHp)) * UnityEngine.Random.Range(0.8f, 1.25f); }

        void HoundFires(float dt, Vector3 chest, bool sees)
        {
            if ((houndRoundClock -= dt) > 0) return; if (houndRounds <= 0 || !sees) { HoundCalms(); return; } houndRounds--; houndRoundClock = 0.14f;
            int s = houndRounds % 2 == 0 ? -1 : 1; var from = hound.Muzzle(s); var d = chest - from; float far = d.magnitude; if (Vector3.Angle(hound.GunWay, d) > 14) return;
            // It aims where you'll be, from how you were going a moment ago: keep changing and it misses.
            float wide = 0.35f + far * 0.011f + suitFly.Speed * 0.055f; var at = chest + UnityEngine.Random.insideUnitSphere * wide; bool hit = suitOn && !houndOnMate && (at - chest).magnitude < 0.75f; var end = hit ? chest : at + (at - from).normalized * 30; hound.Fire(); Bullets.Fired(from, end, 2.2f, false); Clip("PocketPet/Audio/guns/bigrifle_" + (1 + houndRounds % 4), 0.7f, from);
            if (!hit) return; bool stopped = SuitWound(4, chest, from); if (!stopped) { Spark(chest, true); PlayClip(CarSound.Any("thud"), 0.5f); Haptics.Hit(0.5f); flyShake = Mathf.Max(flyShake, 0.3f); }
        }

        void Clip(string path, float loud, Vector3 at) { var c = Resources.Load<AudioClip>(path); float near = (at - Rig.Cam.transform.position).magnitude; PlayClip(c, loud * Mathf.Clamp01(1.1f - near / 260)); }

        void HoundLeaps(float dt, Vector3 me, Vector3 to, ref Vector3 want, ref float turnTo, ref float turn, ref float low, ref float jaw)
        {
            hound.Eye = me + Vector3.up; hound.Gun = houndAt + Quaternion.Euler(0, houndYaw, 0) * Vector3.forward * 20 + Vector3.up * 3; jaw = 1; turnTo = Yaw(to); turn = 170;
            if (houndJumped)
            {
                // In the air.
                const float G = 22; houndLeap.y -= G * dt; houndAt += houndLeap * dt; houndVel = Flat(houndLeap); var in_ = houndTown != null ? HoundWalks(houndAt - Flat(houndLeap) * dt, Flat(houndLeap) * dt) : HoundKeepsIn(houndAt); houndAt.x = in_.x; houndAt.z = in_.z;
                // A fist already on its way out meets it: that's the counter, and the window is a wide one.
                if (suitOn && !houndTouched && Time.time - punchAt < 0.45f && hound.Away(SuitChest) < 2.4f && Vector3.Dot(Flat(houndAt - suitFly.Pos), Flat(SuitAhead)) > 0) { houndTouched = true; punchDue = false; HoundReels("counter"); HoundHit(hound.HeadAt, 45, HurtBy.Fist); PlayClip(CarSound.Any("crash"), 0.9f); Sfx("punch_big", 0.9f); Haptics.Hit(1); flyShake = Mathf.Max(flyShake, 0.7f); return; }
                if (suitOn && !houndTouched && hound.Away(SuitChest) < 0.9f)
                {
                    houndTouched = true; var push = Flat(houndLeap).normalized; hound.Jolt(1.2f); PlayClip(CarSound.Any("crash"), 1);
                    if (SuitWound(22, SuitChest, houndAt - push * 3)) { hound.Air = false; HoundReels("shield"); suitFly.Vel += push * 6; return; }
                    SuitThrow(push * 15 + Vector3.up * 7, 1); if (!HoundUp) return;
                }
                if (houndAt.y <= SandAt(houndAt) && houndLeap.y < 0) { houndAt.y = SandAt(houndAt); hound.Air = false; hound.Plant(); hound.Low = 0.8f; houndVel *= 0.4f; SuitPuffs(houndAt, false, 16, 2, 7); PlayClip(CarSound.Any("thud"), 0.9f); if (to.magnitude < 25) flyShake = Mathf.Max(flyShake, 0.7f); HoundCalms(); }
                return;
            }
            if (houndRoundClock < 0)
            {
                // Down on its haunches for a third of a second: that's your warning.
                low = 1; hound.Low = Mathf.MoveTowards(hound.Low, 1, dt * 5); if ((houndRoundClock += dt) < 0) return; houndRoundClock = 0; const float T = 0.78f; var aim = me + Flat(suitFly.Vel) * T * 0.6f; var d = Vector3.ClampMagnitude(Flat(aim - houndAt), 17); houndLeap = d / T + Vector3.up * (Mathf.Clamp(aim.y - houndAt.y, -4, 6) / T + 0.5f * 22 * T); houndJumped = true; hound.Air = true; hound.Low = 0; HoundSays(0.75f, 1); SuitPuffs(houndAt, false, 14, 1.8f, 6); return;
            }
            want = to.normalized * 13.5f; if (to.magnitude < 12) { houndRoundClock = -0.38f; want = Vector3.zero; } else if (houndFor > 4.5f) HoundCalms();
        }

        Heavy NearWreck(float reach) { Heavy best = null; foreach (var w in oldWrecks) { if (w.T == null) continue; float d = Flat(w.T.position - houndAt).magnitude; if (d < reach) { reach = d; best = w; } } return best; }

        Heavy houndTooth;
        void HoundFlings(float dt, Vector3 me, ref Vector3 want, ref float turnTo, ref float turn, ref float jaw)
        {
            turn = 170; jaw = 1; hound.Gun = me + Vector3.up;
            if (houndTooth == null || houndTooth.T == null)
            {
                var w = NearWreck(40); if (w == null || houndFor > 6) { HoundCalms(); return; } hound.Eye = w.T.position; var d = Flat(w.T.position - houndAt); turnTo = Yaw(d); want = d.normalized * 9; if (d.magnitude > 4.2f) return;
                oldWrecks.Remove(w); Unsolid(w); houndTooth = w; houndFor = 0; PlayClip(CarSound.Any("crash"), 0.6f); HoundSays(0.55f, 0.8f); return;
            }
            // It has it by the roof: up, round, and away.
            var h = houndTooth; hound.Eye = me + Vector3.up * 6; turnTo = Yaw(Flat(me - houndAt)); float k = Mathf.Clamp01(houndFor / 0.5f); h.T.SetPositionAndRotation(Vector3.Lerp(h.T.position, hound.Teeth + Vector3.down * 0.9f, k), Quaternion.Slerp(h.T.rotation, Quaternion.Euler(-12, houndYaw + 90, 0), k * 0.3f)); if (houndFor < 1.05f) return;
            houndTooth = null; var from = h.T.position; var to = me + Vector3.up * 0.8f + suitFly.Vel * 0.5f - from; float t = Mathf.Clamp(to.magnitude / 27, 0.6f, 2.2f); h.V = to / t + Vector3.up * 0.5f * 15 * t; h.Turn = Quaternion.Euler(0, houndYaw, 0) * new Vector3(150, 60, 0); h.Age = 0; h.Flung = true; thrown.Add(h); Sfx("punch_air_b", 0.8f); HoundCalms(); houndNext += 0.8f;
        }

        // ---------- Its missiles ----------

        class HoundShot { public Transform T; public TrailRenderer Tail; public Vector3 V; public float Age, Beep; public bool On; public Flare After; public Image Mark; }
        readonly List<HoundShot> houndShots = new List<HoundShot>();

        void HoundVolley()
        {
            if ((houndRoundClock -= Time.deltaTime) > 0) return; if (houndRounds <= 0) { HoundCalms(); return; } houndRounds--; houndRoundClock = 0.42f; int i = (int)houndRounds;
            var s = houndShots.Find(q => !q.On); if (s == null) { if (houndShots.Count >= 6) return; var d = MakeDart(); d.T.name = "Hound missile"; d.T.localScale = Vector3.one * 2.1f; s = new HoundShot { T = d.T, Tail = d.Tail }; houndShots.Add(s); }
            s.On = true; s.After = null; s.Age = 0; s.Beep = 0; s.T.position = hound.Tube(i * 2); s.V = Vector3.up * 20 + hound.GunWay * 7 + UnityEngine.Random.insideUnitSphere * 5; s.T.rotation = Quaternion.LookRotation(s.V); s.T.gameObject.SetActive(true); s.Tail.Clear(); s.Tail.emitting = true; hound.Jolt(0.3f); Clip("PocketPet/AirAudio/suit_launch", 0.8f, s.T.position);
        }

        void HoundShotOff(HoundShot s) { s.On = false; s.Tail.emitting = false; s.T.gameObject.SetActive(false); }

        void HoundShotsTick(float dt)
        {
            foreach (var s in houndShots)
            {
                if (!s.On) continue; s.Age += dt; if (!suitOn) { HoundShotOff(s); continue; } if (s.After != null && !s.After.T.gameObject.activeSelf) { Flames.Blast(s.T.position, 0.8f, -60); HoundShotOff(s); continue; }
                var goal = s.After != null ? s.After.T.position : SuitChest; var to = goal - s.T.position; float far = to.magnitude;
                if (s.Age > 0.5f) { float v = Mathf.MoveTowards(s.V.magnitude, 25, dt * 24); s.V = Vector3.RotateTowards(s.V, to, dt * 1.75f, 0).normalized * v; } else s.V += Vector3.down * 6 * dt;
                var p = s.T.position + s.V * dt; bool you = s.After == null && far < 1.5f + s.V.magnitude * dt, ground = p.y < FlyFloor(p), end = s.After != null && far < 2 || s.Age > 10 || s.Age > 0.8f && AirHit(p);
                // The closer it gets, the faster it beeps in your ear.
                if (s.After == null && (s.Beep -= dt) < 0) { s.Beep = Mathf.Lerp(0.09f, 0.5f, far / 90); Sfx("ui_click_005", 0.5f); }
                if (!you && !ground && !end) { s.T.SetPositionAndRotation(p, Quaternion.LookRotation(s.V)); continue; }
                HoundShotOff(s); Flames.Blast(p, 1.1f, ground ? FlyFloor(p) : -60); Sfx("blast", Mathf.Clamp01(1.05f - (p - Rig.Cam.transform.position).magnitude / 250)); if (!you) { if (ground && (p - SuitChest).magnitude < 5) SuitWound(6, SuitChest, p); continue; }
                if (!SuitWound(11, SuitChest, p - s.V.normalized * 4)) SuitThrow(suitFly.Vel * 0.5f + s.V.normalized * 7 + Vector3.up * 4, 0.45f); else suitFly.Vel += s.V.normalized * 3;
            }
        }

        // ---------- Hurting it ----------

        void HoundReels(string why) { if (!HoundUp) return; if (hound.Air) { hound.Air = false; houndAt.y = SandAt(houndAt); hound.Plant(); } HoundDrops(); HoundGo(HoundIs.Reel); houndVel = Vector3.zero; hound.Jolt(1.5f); HoundSays(0.9f, 0.9f); if (why == "counter") Hud.Say("Right on the nose!", Hud.Gold, 1.6f); }
        void HoundDrops() { if (houndTooth == null) return; var h = houndTooth; houndTooth = null; h.V = Vector3.zero; h.Age = 0; thrown.Add(h); }

        void HoundHit(Vector3 at, float dmg, HurtBy by)
        {
            if (hound == null || houndNow == HoundIs.Dead) return; if (houndNow == HoundIs.Sleep) { if (suitOn) HoundWakesUp(); else return; }
            if (houndGuest) { link.Send("J|hit|" + F(dmg) + "|" + F(at.x) + "|" + F(at.y) + "|" + F(at.z) + "|" + (int)by, true); Bullets.Burst(at, (at - hound.Middle).normalized, Vector3.down, Bullets.Kind.Metal, Mathf.Clamp(dmg / 30, 0.6f, 3)); hitShownAt = Time.unscaledTime; hound.Jolt(Mathf.Clamp(dmg / 160, 0.05f, 1)); return; }
            var q = hound.ToBody(at); int side = Mathf.Abs(q.x) > 0.4f && Mathf.Abs(q.z) < 1.5f && q.y > 1.1f ? q.x < 0 ? 0 : 1 : -1; if (houndNow == HoundIs.Reel) dmg *= 1.6f;
            if (side >= 0 && plate[side] > 0)
            {
                plate[side] -= dmg * (by == HurtBy.Torch ? 2 : 1); dmg *= by == HurtBy.Splinter ? 0.5f : 0.3f;
                if (plate[side] <= 0) { hound.Tear(side == 0 ? "PlateL" : "PlateR", hound.transform.right * (side == 0 ? -8 : 8)); hound.Jolt(1.4f); PlayClip(CarSound.Any("crash"), 0.9f); HoundSays(0.95f, 0.8f); Flames.Blast(at, 0.7f, -60); if (houndNow != HoundIs.Leap) HoundReels("plate"); }
            }
            else if (side >= 0) dmg *= 1.5f;      // the furnace itself
            houndHp -= dmg; houndShown = Time.time; Bullets.Burst(at, (at - hound.Middle).normalized, Vector3.down, Bullets.Kind.Metal, Mathf.Clamp(dmg / 30, 0.6f, 3)); if (Time.time > houndHitTold) { houndHitTold = Time.time + 0.09f; hitShownAt = Time.unscaledTime; hound.Jolt(Mathf.Clamp(dmg / 160, 0.05f, 1)); }
            if (houndHp <= 0) HoundDies(at);
        }

        void HoundDies(Vector3 at)
        {
            HoundDrops(); if (hound.Air) { hound.Air = false; houndAt.y = SandAt(houndAt); hound.Plant(); } HoundGo(HoundIs.Dead); houndHp = 0; houndGone = Time.time; foreach (var m in houndMarks) m.Alive = false; foreach (var s in houndShots) if (s.On) { Flames.Blast(s.T.position, 0.7f, -60); HoundShotOff(s); }
            HoundSays(0.3f, 1); Flames.Blast(hound.Middle, 2.4f, houndAt.y); Flames.Burn(hound.Middle, 1.6f, 45, false, hound.transform); Sfx("blast", 1); Sfx("blast_b", 0.9f); flyShake = Mathf.Max(flyShake, 1); Haptics.Hit(1); SolidAlong(houndSolid, houndAt, houndYaw, 4, 2.6f);
            Save.hounds++; if (!Shooting) Save.Write(); Hud.Say(Save.hounds == 1 ? "One Hound down. He'll have built more." : "That's " + Save.hounds + " Hounds.", Hud.Gold, 4); Sfx("jingle_skill", 0.5f); if (Save.hounds == 1) suitWay = 1;
        }
    }
}
