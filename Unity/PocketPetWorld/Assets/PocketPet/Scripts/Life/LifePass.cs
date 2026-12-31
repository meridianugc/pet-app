using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Narrows: what's different about a fight in the mountains. They're above you. All you see of them is a flash and the
    /// dust where it lands, until the rest of them come down the side valleys. And somebody hurt has to be walked out of there,
    /// with an arm round your neck, as slowly as that goes.
    public partial class Life
    {
        bool OnPass => InKarsaCity && karsa.Varos.Zone == 1;
        bool OnPort => InKarsaCity && karsa.Varos.Zone == 2;
        /// The winter front, where your own company fights (LifeFront.cs).
        bool OnFront => InKarsaCity && karsa.Varos.Zone == 3;

        // ---------- The road ----------

        readonly List<float> roadLong = new List<float>(); WarCity roadOf;
        /// How far along the road, from the south, the nearest point of it is.
        float RoadFar(Vector3 p)
        {
            var r = karsa.Varos.Road; if (roadOf != karsa.Varos) { roadOf = karsa.Varos; roadLong.Clear(); float s = 0; for (int i = 0; i < r.Count; i++) { if (i > 0) s += Flat(r[i] - r[i - 1]).magnitude; roadLong.Add(s); } }
            float best = 1e9f, at = 0; for (int i = 0; i + 1 < r.Count; i++) { var d = Flat(r[i + 1] - r[i]); float t = Mathf.Clamp01(Vector3.Dot(Flat(p - r[i]), d) / Mathf.Max(0.01f, d.sqrMagnitude)); float q = Flat(p - r[i] - d * t).sqrMagnitude; if (q < best) { best = q; at = roadLong[i] + d.magnitude * t; } } return at;
        }
        (Vector3 at, Vector3 way) RoadAt(float s)
        {
            var r = karsa.Varos.Road; if (roadOf != karsa.Varos) RoadFar(Vector3.zero); if (r.Count < 2) return (karsa.O, Vector3.forward); int i = 0; while (i + 2 < r.Count && roadLong[i + 1] < s) i++;
            var d = Flat(r[i + 1] - r[i]); return (r[i] + d.normalized * Mathf.Clamp(s - roadLong[i], 0, d.magnitude), d.normalized);
        }
        Vector3 PassAt(string spot) => TourPlace(spot).at;

        // ---------- What stands there and changes ----------

        Transform passBridge, passWreck, passWreckRotor; bool bridgeGone, bridgeStands;
        void PassOpenings()
        {
            warLoose = new GameObject("Loose things").transform; warLoose.SetParent(karsa.transform, false); warLoose.position = Vector3.zero; warDoors.Clear(); warWindows.Clear(); flung.Clear(); FightMap.Leaves.Clear(); FightMap.Sills.Clear(); chargesLeft = 3; bridgeGone = false; passWreck = null; passBridge = null;
            PutBridge(TourDid(JobBridge) && !bridgeStands); if (TourDid(JobKite)) PutWreck(false);
        }
        void PutBridge(bool down)
        {
            if (passBridge != null) Destroy(passBridge.gameObject); var at = PassAt("bridge"); passBridge = WarProps.Put(down ? "bridgedown" : "bridge", warLoose); passBridge.SetPositionAndRotation(at, Quaternion.LookRotation(RoadAt(RoadFar(at)).way)); if (down && !bridgeGone) karsa.Varos.NoBridge(karsa.Dry); bridgeGone |= down;
        }
        /// Kite's sister, on her side in the bowl.
        void PutWreck(bool burning)
        {
            if (passWreck != null) return; var at = PassAt("crash"); passWreck = new GameObject("Kite Two").transform; passWreck.SetParent(warLoose, false); passWreck.SetPositionAndRotation(at + Vector3.up * 0.9f, Quaternion.Euler(8, 214, 31)); var m = Skylark.Dress(passWreck, "bl-kite"); if (m != null) { m.localPosition = new Vector3(0, -1.5f, 0); foreach (var t in m.GetComponentsInChildren<Transform>(true)) if (t.name == "Rotor") { t.localRotation *= Quaternion.Euler(0, 37, 0); passWreckRotor = t; } else if (t.name.EndsWith("Disc")) t.gameObject.SetActive(false); }
            var f = Quaternion.Euler(0, 214, 0) * Vector3.forward; for (int i = -2; i <= 2; i++) { var p = at + f * i * 1.7f; var r = new Rect(p.x - 1.1f, p.z - 1.1f, 2.2f, 2.2f); FightMap.Sills.Add(new FightMap.Box { R = r, Top = 1.9f }); for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) { var c = HouseGrid.ToCell(p + new Vector3(x * 0.8f, 0, z * 0.8f)); if (karsa.Grid.IsBlocked(c)) continue; karsa.Grid.Block(c); karsa.Dry.Block(c); } }
            if (burning) { Flames.Burn(at + f * -3.4f + Vector3.up * 1.3f, 0.8f, 99999, false, passWreck); PassSmoke(at + Vector3.up * 2); }
        }
        void PassSmoke(Vector3 at) { if (karsaSmoke != null) { karsaSmoke.transform.position = at; karsaSmoke.Clear(); karsaSmoke.Play(); } }

        // ---------- Above you ----------

        class RidgeMan { public Foe F; public Vector3 At; public float Next, Until, Low, LowUntil; public int Rounds; public bool Tube; public Ally At_; public Transform Flashlight; }
        readonly List<RidgeMan> ridgeMen = new List<RidgeMan>(); int wavesComing; float ridgeSaid;
        int RidgeLeft => ridgeMen.FindAll(r => r.F.Active).Count;

        /// A straight line over the ground, past everything that stands there (the fight's own map only reaches as far as rifles do).
        bool OverTheRocks(Vector3 a, Vector3 b)
        {
            var s = karsa.Varos.Solids; var tops = karsa.Varos.Tops; float dx = b.x - a.x, dz = b.z - a.z, x0 = Mathf.Min(a.x, b.x), x1 = Mathf.Max(a.x, b.x), z0 = Mathf.Min(a.z, b.z), z1 = Mathf.Max(a.z, b.z);
            for (int i = 0; i < s.Count; i++)
            {
                var r = s[i]; if (r.xMin > x1 || r.xMax < x0 || r.yMin > z1 || r.yMax < z0 || tops[i] < Mathf.Min(a.y, b.y)) continue; float t0 = 0, t1 = 1;
                if (Mathf.Abs(dx) > 1e-4f) { float p = (r.xMin - a.x) / dx, q = (r.xMax - a.x) / dx; t0 = Mathf.Max(t0, Mathf.Min(p, q)); t1 = Mathf.Min(t1, Mathf.Max(p, q)); } if (Mathf.Abs(dz) > 1e-4f) { float p = (r.yMin - a.z) / dz, q = (r.yMax - a.z) / dz; t0 = Mathf.Max(t0, Mathf.Min(p, q)); t1 = Mathf.Min(t1, Mathf.Max(p, q)); } if (t0 >= t1) continue;
                if (Mathf.Min(Mathf.Lerp(a.y, b.y, t0), Mathf.Lerp(a.y, b.y, t1)) < tops[i] - 0.05f) return false;
            }
            return true;
        }

        /// Men on the ledges who can see this spot. The first of them has the tube.
        void RidgeUp(Vector3 about, int n, float near = 24, float far = 96, bool tube = true)
        {
            var l = new List<Vector3>(karsa.Varos.Ridges); for (int i = l.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (l[i], l[j]) = (l[j], l[i]); } int put = 0;
            for (int pass = 0; pass < 2 && put < n; pass++) foreach (var at in l)
            {
                if (put >= n) break; if (highOnly != null && !highOnly(at)) continue; float d = Flat(at - about).magnitude; if (d < near || d > far || ridgeMen.Exists(r => r.F.Active && (r.At - at).sqrMagnitude < 1) || pass == 0 && !OverTheRocks(at + Vector3.up * 1.6f, about + Vector3.up * 1.2f)) continue;
                var f = Talon(Flat(at), true, 58); f.Body.transform.position = at; f.Body.transform.rotation = Quaternion.LookRotation(Flat(about - at)); f.Post = at; f.Fight = false; f.Story = true; f.Calm = false; f.NextShot = Time.time + 9999; ridgeMen.Add(new RidgeMan { F = f, At = at, Next = Time.time + Random.Range(0.3f, 2.6f), Tube = tube && put == 0 }); put++;
            }
        }

        void RidgeClear() { foreach (var r in ridgeMen) if (r.F != null && r.F.Body != null && foes.Contains(r.F) && !r.F.Down) { Remove(r.F); foes.Remove(r.F); } ridgeMen.Clear(); wavesComing = 0; }

        /// Nobody has to climb after the last of them. They've gone over the top.
        void RidgeGo() { bool any = false; foreach (var r in ridgeMen.ToArray()) if (r.F.Active && !(SeenByYou(r.At) && Flat(r.At - You.transform.position).magnitude < 45)) { Remove(r.F); foes.Remove(r.F); ridgeMen.Remove(r); any = true; } if (any && RidgeLeft == 0) Side("Imani", new[] { "They're off the ridge. Gone over the top.", "Nobody up there now. I don't like it any better.", "Ridge is empty. Drink something." }[Random.Range(0, 3)], 2.6f); }

        void RidgeTick(float dt)
        {
            var me = You.transform.position;
            foreach (var r in ridgeMen)
            {
                if (r.F.Body == null || !r.F.Active) continue; r.Low = Mathf.MoveTowards(r.Low, Time.time < r.LowUntil ? 1 : 0, dt * 3.5f); r.F.Body.transform.position = r.At + Vector3.down * r.Low * 1.15f; if (Time.time < r.Next || r.Low > 0.2f || dying) continue;
                if (r.Rounds <= 0)
                {
                    // Who it is this time: whoever stands up straightest, and more often you.
                    r.At_ = null; r.Rounds = r.Tube ? 1 : Random.Range(3, 9); if (Random.value < 0.45f && !lakeRide) { var seen = squad.FindAll(a => a.Active && !a.Aboard && Flat(a.Pos - r.At).magnitude < 100); if (seen.Count > 0) r.At_ = seen[Random.Range(0, seen.Count)]; }
                }
                var goal = r.At_ != null && r.At_.Active ? r.At_.Pos + Vector3.up * Depth(r.At_.Pos) : lakeRide && truck != null ? truck.Pos : me + Vector3.up * Depth(me); var eye = r.At + Vector3.up * 1.45f; float d = Flat(goal - r.At).magnitude; if (d > 118) { r.Next = Time.time + 2; continue; } var to = Flat(goal - r.At); if (to.sqrMagnitude > 0.1f) r.F.Body.transform.rotation = Quaternion.LookRotation(to); r.F.LastShot = Time.time;
                if (r.Tube) { r.Rounds = 0; r.Next = Time.time + Random.Range(13f, 22f); var o = Random.insideUnitCircle * Random.Range(1.6f, 4.6f); StartCoroutine(TubeRound(eye, goal + new Vector3(o.x, 0.2f, o.y))); continue; }
                r.Rounds--; r.Next = Time.time + (r.Rounds > 0 ? 0.105f : Random.Range(1.6f, 4.8f)); var gun = Arms.Guns[r.F.Gun]; var end = goal + new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(0.02f, 1.7f), Random.Range(-1.8f, 1.8f));
                if (r.At_ != null) { bool got = Random.value < 0.07f && OverTheRocks(eye, goal + Vector3.up * 1.1f); if (got) end = goal + Vector3.up * 1.1f; Shot(eye, end, gun, false); if (got) HurtAlly(r.At_, 14, end); else Spark(end, false); continue; }
                float chance = lakeRide ? 0.4f : (You.Moving ? You.Run ? 0.07f : 0.13f : 0.2f) * (crouched ? 0.7f : 1) * Mathf.Lerp(1.15f, 0.7f, d / 110); bool hit = Random.value < chance && OverTheRocks(eye, goal + Vector3.up * (crouched || inCover ? 0.7f : 1.4f)) && FightClear(eye, goal + Vector3.up * (crouched || inCover ? 0.7f : 1.4f)) && !Smoked(eye, goal);
                if (hit) end = goal + Vector3.up * (lakeRide ? 1.5f : crouched ? 0.8f : 1.2f); Shot(eye, end, gun, false); if (hit) { lastShotFrom = eye; lastShotPower = 1; hitPart = BodyParts.Part.Chest; Hurt(lakeRide ? 9 : 10, end); } else Spark(end, false);
            }
        }

        /// A round of yours past somebody's ear up there keeps his head down for a while.
        void RidgeShot(Vector3 from, Vector3 end)
        {
            if (ridgeMen.Count == 0) return; var way = (end - from).normalized; foreach (var r in ridgeMen) { if (!r.F.Active) continue; var q = r.At + Vector3.up * 1.2f; float t = Vector3.Dot(q - from, way); if (t < 0 || (from + way * t - q).magnitude > 1.7f) continue; if (Random.value < 0.55f) { r.LowUntil = Time.time + Random.Range(1.8f, 4.2f); r.Rounds = 0; } }
        }

        /// You see the smoke, and then you've got as long as it takes to get here.
        IEnumerator TubeRound(Vector3 from, Vector3 to, float dmg = 62)
        {
            if (Time.time - ridgeSaid > 9) { ridgeSaid = Time.time; Side("Boone", new[] { "RPG! RPG!", "TUBE! On the ridge! MOVE!", "Incoming! Get DOWN!" }[Random.Range(0, 3)], 1.8f); }
            PlayClip(Resources.Load<AudioClip>("PocketPet/Places/thunder_far"), 0.2f); Bullets.Burst(from, Vector3.up, Vector3.down, Bullets.Kind.Stone, 2.2f); yield return new WaitForSeconds(0.35f); var t = Shapes.Box(tourLoose != null ? tourLoose : transform, Vector3.zero, new Vector3(0.09f, 0.09f, 0.7f), Shapes.Glow(new Color(1, 0.72f, 0.36f)), "Rocket").transform; t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; float len = (to - from).magnitude, puff = 0;
            for (float s = 0; s < len && t != null; s += Time.deltaTime * 52) { t.position = Vector3.Lerp(from, to, s / len) + Vector3.up * Mathf.Sin(s / len * Mathf.PI) * 0.8f; t.rotation = Quaternion.LookRotation(to - from); if (s > puff) { puff = s + 3.2f; Bullets.Burst(t.position, Vector3.up, from - to, Bullets.Kind.Stone, 0.9f); } yield return null; }
            if (t != null) Destroy(t.gameObject); if (!OnContract || karsa == null) yield break; Blow(to, 5.6f, dmg, false, 1.2f); WarLight.Flash(to + Vector3.up * 1.4f, 26, 22, 0.18f);
        }

        // ---------- Down out of the mountains ----------

        /// So many of them, in twos and threes, from wherever you aren't looking: a side valley, behind the houses, up the wash.
        IEnumerator OffTheMountain(Vector3 about, int n, float near = 36, float far = 88)
        {
            karsaFightAt = Time.time; var zone = karsa; int put = 0, stage = missionStage, job = tourJob; wavesComing++; var me = Flat(about);
            for (int tries = 0; tries < 400 && put < n; tries++)
            {
                if (karsa != zone || karsa == null || missionStage != stage || tourJob != job || jobEnding) break; if (tries % 10 == 9) yield return null; var o = Random.insideUnitCircle.normalized * Random.Range(near, far); var at = me + new Vector3(o.x, 0, o.y);
                if (!zone.Dry.Stand(at, 0.4f) || (at - Flat(You.transform.position)).magnitude < near - 6 || (at - Flat(You.transform.position)).magnitude < 84 && SeenByYou(at)) continue;
                var cells = zone.Dry.FindPath(HouseGrid.ToCell(at), HouseGrid.ToCell(me)); yield return null; if (karsa != zone || cells.Count < 12 || cells.Count > 185 || Flat(HouseGrid.ToWorld(cells[cells.Count - 1]) - me).sqrMagnitude > 36) continue;
                int end = Mathf.Max(2, cells.Count - Random.Range(11, 19)); var way = new List<Vector3> { at }; for (int i = 1; i < end; i++) if (i == end - 1 || cells[i + 1] - cells[i] != cells[i] - cells[i - 1]) way.Add(HouseGrid.ToWorld(cells[i]));
                int k = Mathf.Min(n - put, Random.Range(2, 4)); for (int i = 0; i < k; i++) { way[0] = CityStand(new Vector2(at.x, at.z) + Random.insideUnitCircle * 2.4f, 3); Ash(way.ToArray(), i == 0 && Random.value < 0.35f); } put += k; yield return new WaitForSeconds(Random.Range(0.2f, 1.6f));
            }
            wavesComing = Mathf.Max(0, wavesComing - 1); karsaFightAt = Time.time;
        }

        // ---------- An arm round your neck ----------

        Escort leaner; float leanBlood = 1, leanSaid; string leanName = "";
        /// Up on their feet, and most of the weight is yours.
        void LeanOn(Escort e) { leaner = e; if (e == null) { lakeCap = 99; return; } var p = WoundPose.On(e.B); p.Now = WoundPose.Shape.None; p.Arms = WoundPose.Hands.Clutch; p.Limp = 0.9f; p.Bend = 0.35f; Sfx("impactSoft_medium_000", 0.5f); Haptics.Hit(0.4f); }
        void SetDown() { if (leaner == null) return; var p = WoundPose.On(leaner.B); p.Limp = 0; p.Bend = 0.4f; p.Now = WoundPose.Shape.Sit; leaner.B.Play("idle", false, true); leaner = null; lakeCap = 99; }
        void LeanOnTick(float dt)
        {
            if (leaner == null) return; if (leaner.B == null) { leaner = null; lakeCap = 99; return; } lakeCap = 2.35f; var t = You.transform; var at = t.position + t.right * 0.52f - t.forward * 0.12f; if (!WalkableHere(at)) at = t.position - t.forward * 0.5f; var b = leaner.B.transform; b.position = Vector3.Lerp(b.position, at, 1 - Mathf.Exp(-dt * 14)); b.rotation = Quaternion.Slerp(b.rotation, t.rotation, dt * 9); leaner.B.Play(You.Moving ? "walk" : "idle", false, true);
        }

        // ---------- Kite comes in ----------

        bool kiteIn; int kiteTrip;
        IEnumerator KiteLands(Vector3 at, float yaw, float secs = 11)
        {
            if (kite == null) MakeKite(); int trip = ++kiteTrip; kiteAt = -1; kiteIn = false; at = Flat(at); var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var from = at - f * 170 + Vector3.up * 62; kite.position = from; kite.gameObject.SetActive(true); kiteSound.Play(); float shot = 0;
            for (float t = 0; t < secs; t += Time.deltaTime)
            {
                if (kite == null || trip != kiteTrip) yield break; float k = t / secs, e = 1 - (1 - k) * (1 - k); var p = Vector3.Lerp(from, at, e); p.y = Mathf.Lerp(62, 1.55f, Mathf.SmoothStep(0, 1, k)); kite.SetPositionAndRotation(p, Quaternion.Euler(Mathf.Lerp(8, -9, k) * Mathf.Clamp01((1 - k) * 5), yaw + Mathf.Sin(t) * 1.5f, Mathf.Sin(t * 0.8f) * 2)); if (kiteRotor != null) kiteRotor.Rotate(0, 1100 * Time.deltaTime, 0, Space.Self); if (kiteTail != null) kiteTail.Rotate(1500 * Time.deltaTime, 0, 0, Space.Self);
                if (p.y < 14 && Time.time > shot) { shot = Time.time + 0.14f; var o = Random.insideUnitCircle.normalized * Random.Range(3f, 9f); Bullets.Burst(at + new Vector3(o.x, 0.1f, o.y), Vector3.up, new Vector3(-o.x, 0, -o.y), Bullets.Kind.Stone, 2.4f); }
                yield return null;
            }
            kiteIn = true; while (kite != null && trip == kiteTrip && kiteIn) { if (kiteRotor != null) kiteRotor.Rotate(0, 900 * Time.deltaTime, 0, Space.Self); if (kiteTail != null) kiteTail.Rotate(1300 * Time.deltaTime, 0, 0, Space.Self); yield return null; }
        }
        void KiteStays() { kiteTrip++; kiteIn = false; if (kite != null) { kiteSound.Stop(); kite.gameObject.SetActive(false); } }

        /// Everything of the pass a job put down.
        void PassClear() { RidgeClear(); leaner = null; lakeCap = 99; if (kiteTrip > 0 && kiteAt < 0) KiteStays(); DronesGone(); passTrucks.Clear(); bridgeSpots.Clear(); bombTruck = null; walkDay = false; }
    }
}
