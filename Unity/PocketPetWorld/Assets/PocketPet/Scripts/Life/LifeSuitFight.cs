using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Fighting in the suit. One button for the hands: tap to punch, hold for the Torch, and beside a car or a wreck a
    /// tap lifts it and the next one throws it. The Lance is one big missile that goes where you look until it hits.
    /// The last button is what you do about things coming at you: hold it and the shield opens on your left arm, tap
    /// it and flares go out behind. Everything costs heat. What gets through breaks the suit piece by piece
    /// (Suit.Damage), and it mends in the manor's court.
    public partial class Life
    {
        const float LanceWait = 14, FlareWait = 5, Lifts = 4.4f;
        /// The suit you're in, or would put on: counted as in the lab, 1 is the Saltfire.
        static int SuitIs = 1;
        static readonly float[] suitHulls = { 100, 100, 100, 100, 100, 100, 100, 100 };
        /// What's left of its plates; it stays as it is when you step out.
        static float suitHull { get => suitHulls[SuitIs]; set => suitHulls[SuitIs] = value; }
        float strikeDown = -9, strikeTap = -9, punchAt = -9, lanceAt = -99, guardDown = -9, flareAt = -99, torchClock, torchTold, carryAt, stopAt = -9; bool strikeHeld, torchOn, guardHeld, punchDue;
        AudioSource torchSound;

        // ---------- The hands ----------

        void PressStrike(bool down)
        {
            if (down) { if (!suitOn || suitFly.Stagger > 0) return; strikeHeld = true; strikeDown = Time.time; return; }
            if (!strikeHeld) return; strikeHeld = false; bool burned = torchOn; torchOn = false; if (burned || !suitOn) return; strikeTap = Time.time;
            if (hefted != null) { ThrowHefted(); return; } if (Liftable(out var car, out var wreck)) { Lift(car, wreck); return; }
            punchAt = Time.time; punchDue = true; suit.Punch(); Sfx("punch_air", 0.6f); suitFly.Add(0.03f); if (suitFly.Now == SuitFlight.Way.Stand) suitFly.Vel += Quaternion.Euler(0, suitYaw, 0) * Vector3.forward * 5;
        }

        Vector3 SuitChest => suitFly.Pos + Vector3.up * 1.35f * SuitNow.Big;
        Vector3 SuitAhead => Quaternion.Euler(-suitTilt, suitYaw, 0) * Vector3.forward;

        void HandsTick(float dt)
        {
            torchOn = strikeHeld && hefted == null && Time.time - strikeDown > 0.2f && suitFly.Stagger <= 0 && !suitFly.Locked && suitFly.Now != SuitFlight.Way.Cruise;
            if (punchDue && Time.time - punchAt > 0.1f) { punchDue = false; SuitPunchLands(); }
            suit.Torch = torchOn; suit.Hold = hefted != null || suitLifts; suit.Guard = guardHeld;
            if (torchSound == null) { torchSound = new GameObject("Torch").AddComponent<AudioSource>(); torchSound.transform.SetParent(transform, false); torchSound.clip = AirSounds.Clip("suit_burn"); torchSound.loop = true; torchSound.spatialBlend = 0; torchSound.volume = 0; torchSound.pitch = 1.9f; torchSound.playOnAwake = false; if (torchSound.clip != null) torchSound.Play(); }
            torchSound.volume = Mathf.MoveTowards(torchSound.volume, torchOn ? 0.34f : 0, dt * 3);
            if (torchOn) { suitFly.Add(0.12f * dt); if ((torchClock -= dt) <= 0) { torchClock = 0.1f; TorchCuts(0.1f); } }
            if (guardHeld) suitFly.Add(0.03f * dt);
            StopCars();
        }

        void SuitPunchLands()
        {
            var d = SuitAhead; float arm = SuitNow.Big; var at = SuitChest + d * 1.5f * arm + Vector3.down * (arm - 1) * 1.1f; bool hit = false;
            if (HoundUp && hound.Away(at) < 1.3f * arm) { hit = true; if (houndNow == HoundIs.Leap) HoundReels("counter"); HoundHit(at, 45 * arm * arm, HurtBy.Fist); hound.Jolt(0.8f * arm); }
            if (RivalAt(at, 1.1f * arm)) { hit = true; HurtRival(at, 80 * arm); }
            if (HitThing(at, 1.1f * arm, 80 * arm, HurtBy.Fist)) hit = true;
            { var sd = UnderSea ? SeaDogAt(at, 1.1f) : null; if (sd != null) { hit = true; HurtSeaDog(sd, at, 80, d * 6); } }
            foreach (var c in Car.All.ToArray()) { if (c == null || !c.gameObject.activeInHierarchy || !InBox(c, at, 0.9f * arm)) continue; hit = true; c.Shove(Flat(d).normalized * 9 * arm, at); HurtCar(c, 60 * arm * arm, true); Bullets.Burst(at, -d, d, Bullets.Kind.Metal, 2); }
            for (int i = foes.Count - 1; i >= 0; i--) { var f = foes[i]; if (!f.Alive || (f.Pos + Vector3.up - at).sqrMagnitude > 1.7f * 1.7f) continue; hit = true; lastShotFrom = SuitChest; lastShotPower = 3; fallAs = Falling.Limp; HitFoe(f, 200, f.Pos + Vector3.up * 1.2f); }
            if (InMine || trucks.Count > 0) { if (HitsBelow(at, 2.2f * arm * arm, false)) hit = true; else if (!hit && InMine && mine.RockAt(at)) { hit = true; Bullets.Burst(at, -d + Vector3.up * 0.3f, d, Bullets.Kind.Stone, 2); } }
            if (!hit) return; PlayClip(CarSound.Any("crash"), 0.55f); Sfx("punch_big", 0.8f); Haptics.Hit(1); flyShake = Mathf.Max(flyShake, 0.5f);
        }

        static bool InBox(Car c, Vector3 p, float slack) { var q = c.transform.InverseTransformPoint(p); return Mathf.Abs(q.x) < c.Width / 2 + slack && Mathf.Abs(q.z) < c.Length / 2 + slack && q.y > -slack && q.y < 1.7f + slack; }

        /// The Torch: a short white-hot blade off the right forearm. It cuts whatever it touches, a bit at a time.
        void TorchCuts(float s)
        {
            var a = suit.FistAt; var d = SuitAhead; Vector3 at = default; bool hit = false;
            for (float r = 0.3f; r < 2.7f && !hit; r += 0.3f)
            {
                at = a + d * r;
                if (HoundUp && hound.Away(at) < 0.15f) { hit = true; HoundHit(at, 130 * s, HurtBy.Torch); break; }
                if (RivalAt(at, 0.3f)) { hit = true; HurtRival(at, 150 * s); break; }
                if (HitThing(at, 0.3f, 150 * s, HurtBy.Torch)) { hit = true; break; }
                if (UnderSea && SeaDogAt(at, 0.2f) is SeaDog sd) { hit = true; HurtSeaDog(sd, at, 170 * s, Vector3.zero); break; }
                foreach (var c in Car.All) if (c != null && c.gameObject.activeInHierarchy && InBox(c, at, 0.05f)) { hit = true; HurtCar(c, 85 * s, true); break; }
                if (!hit) foreach (var f in foes.ToArray()) if (f.Alive && (f.Pos + Vector3.up - at).sqrMagnitude < 0.6f) { hit = true; lastShotFrom = a; lastShotPower = 1; HitFoe(f, 260 * s, at); break; }
                if (!hit && (InMine || trucks.Count > 0) && HitsBelow(at, s * 3.4f, true)) hit = true;
                if (!hit && (at.y < FlyFloor(at) || AirHit(at))) hit = true;
            }
            if (!hit) return; Bullets.Burst(at, -d + Vector3.up * 0.4f, d, Bullets.Kind.Metal, 1.4f); if (Time.time > torchTold) { torchTold = Time.time + 0.25f; Sfx("metal_hit", 0.16f); } Haptics.Hit(0.15f);
        }

        /// A car that runs at you while you stand there stops dead, and the front of it folds.
        void StopCars()
        {
            if (Time.time - stopAt < 0.5f || suitFly.Now == SuitFlight.Way.Cruise) return;
            foreach (var c in Car.All)
            {
                if (c == null || Mathf.Abs(c.Speed) < 6 || !c.gameObject.activeInHierarchy || Mathf.Abs(c.transform.position.y - suitFly.Pos.y) > 1.5f) continue; var way = c.transform.forward * Mathf.Sign(c.Speed); var to = Flat(suitFly.Pos - c.transform.position);
                if (Vector3.Dot(to, way) < 0 || !InBox(c, suitFly.Pos + Vector3.up * 0.5f, 0.9f)) continue;
                stopAt = Time.time; float v = Mathf.Abs(c.Speed); var at = suitFly.Pos + Vector3.up * 0.8f - way * 0.6f; suit.Punch(); c.Shove(-way * v * 1.05f, at); HurtCar(c, v * 3, true); PlayClip(CarSound.Any("crash"), 0.8f); Haptics.Hit(1); flyShake = Mathf.Max(flyShake, 0.6f); Bullets.Burst(at, -way, way, Bullets.Kind.Metal, 3); suitFly.Vel += way * v * 0.15f; return;
            }
        }

        // ---------- Lifting and throwing ----------

        /// A car off the street, or one of the old wrecks out in the dunes.
        class Heavy { public Transform T; public float Long = 4.4f, Wide = 1.9f, High = 1.4f, Age; public Vector3 V, Turn; public bool Old, Flung, AtHound; public readonly List<Rect> Solid = new List<Rect>(); }
        Heavy hefted; readonly List<Heavy> thrown = new List<Heavy>(), oldWrecks = new List<Heavy>(); Vector3 carryFrom; Quaternion carryTurn;

        bool Liftable(out Car car, out Heavy wreck)
        {
            car = null; wreck = null; if (suitFly.Now == SuitFlight.Way.Cruise || suitFly.Locked || suitFly.Speed > 9 || HoundUp && hound.Away(SuitChest + SuitAhead * 1.5f) < 1.5f) return false; float least = 1e9f; var me = suitFly.Pos; var d = Flat(SuitAhead).normalized;
            float Off(Vector3 at, float half) { var to = Flat(at - me); float far = to.magnitude; return Mathf.Abs(at.y - me.y) > 3 || far > Lifts * SuitNow.Big + half * 0.4f || far > 1.2f && Vector3.Dot(to / far, d) < 0.35f ? 1e9f : far; }
            foreach (var w in oldWrecks) { if (w.T == null) continue; float q = Off(w.T.position, w.Long / 2); if (q < least) { least = q; wreck = w; } }
            // Not your own, and nothing somebody on two wheels is sitting on.
            foreach (var c in Car.All) { if (c == null || c == MyCar || !c.gameObject.activeInHierarchy || c.Length > (SuitNow.Heavy ? 14 : 7) || c.Spec != null && (c.Spec.Bike || c.Spec.Boat) || cruisers.Exists(x => x.Car == c) || scene != null && (c == scene.Cruiser || c == scene.Van) || Mathf.Abs(c.Speed) > 7) continue; float q = Off(c.transform.position, c.Length / 2); if (q < least) { least = q; car = c; wreck = null; } }
            return least < 1e8f;
        }

        void Lift(Car car, Heavy wreck)
        {
            if (wreck == null)
            {
                // The street keeps its car, out of sight for a while; what you hold is its body.
                hurtCars.Remove(car); var g = new GameObject("Lifted car"); g.transform.SetPositionAndRotation(car.transform.position, car.transform.rotation); g.transform.SetParent(Town.transform, true); var copy = Instantiate(car.Body.gameObject, g.transform); copy.transform.SetPositionAndRotation(car.Body.position, car.Body.rotation); copy.transform.localScale = car.Body.localScale;
                foreach (var b in copy.GetComponentsInChildren<MonoBehaviour>()) Destroy(b); foreach (var x in copy.GetComponentsInChildren<Light>()) Destroy(x); foreach (var x in copy.GetComponentsInChildren<ParticleSystem>()) Destroy(x.gameObject); foreach (var x in copy.GetComponentsInChildren<AudioSource>()) Destroy(x); foreach (var x in copy.GetComponentsInChildren<Collider>()) Destroy(x);
                wreck = new Heavy { T = g.transform, Long = car.Length, Wide = car.Width }; car.Stop(); car.gameObject.SetActive(false); parkedAway.Add((car, Time.time + 130)); Alarm(g.transform.position); Bullets.Burst(g.transform.position + Vector3.up * 0.4f, Vector3.up, Vector3.down, Bullets.Kind.Glass, 1);
            }
            else { Unsolid(wreck); oldWrecks.Remove(wreck); }
            Carry(wreck); PlayClip(AirSounds.Clip("under_hatch"), 0.5f); suitFly.Add(0.05f);
        }

        void Carry(Heavy h) { hefted = h; h.Flung = false; carryAt = Time.time; carryFrom = h.T.position; carryTurn = h.T.rotation; Haptics.Hit(0.8f); PlayClip(CarSound.Any("thud"), 0.6f); }

        void ThrowHefted()
        {
            var h = hefted; hefted = null; suit.Punch(); var to = SuitAimAt() - h.T.position; float far = Mathf.Min(to.magnitude, 120); const float V = 38; float t = far / V; if (h.AtHound = HoundUp && Vector3.Angle(SuitAhead, hound.Middle - SuitChest) < 12) { t = (hound.Middle - h.T.position).magnitude / V; to = hound.Middle + houndVel * t - h.T.position; } h.V = to.normalized * V + Vector3.up * (0.5f * 15 * t) + Flat(suitFly.Vel) * 0.3f; h.Turn = Quaternion.Euler(0, suitYaw, 0) * new Vector3(190, 40, 30); h.Age = 0; h.Flung = false; thrown.Add(h);
            Sfx("punch_air_b", 0.9f); PlayClip(AirSounds.Clip("suit_light"), 0.3f); Haptics.Hit(0.9f); suitFly.Add(0.06f); flyShake = Mathf.Max(flyShake, 0.35f);
        }

        void HeavyTick(float dt)
        {
            if (hefted != null)
            {
                // Over your head, a little ahead so you still see the front of it from inside the helmet.
                float k = Mathf.SmoothStep(0, 1, (Time.time - carryAt) / 0.4f); var turn = Quaternion.Euler(0, suitFly.Yaw, 0); var over = suitFly.Pos + turn * new Vector3(0, 0, 0.55f * SuitNow.Big) + Vector3.up * (suitFly.Aloft ? 2.3f : 2.22f) * SuitNow.Big;
                hefted.T.SetPositionAndRotation(Vector3.Lerp(carryFrom, over, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.4f, Quaternion.Slerp(carryTurn, turn * Quaternion.Euler(-4, 90, 0), k)); suitFly.Add(0.02f * dt);
            }
            // One that broke up where it landed is nothing to pick up any more.
            for (int i = oldWrecks.Count - 1; i >= 0; i--) if (oldWrecks[i].T == null) { Unsolid(oldWrecks[i]); oldWrecks.RemoveAt(i); }
            for (int i = thrown.Count - 1; i >= 0; i--)
            {
                var h = thrown[i]; if (h.T == null) { thrown.RemoveAt(i); continue; } h.Age += dt; h.V += Vector3.down * 15 * dt; if (h.AtHound && HoundUp) { var q = Flat(hound.Middle - h.T.position); float left = q.magnitude / Mathf.Max(Flat(h.V).magnitude, 8); if (left > 0.05f) h.V = Vector3.Lerp(h.V, new Vector3(q.x / left, h.V.y, q.z / left), 1 - Mathf.Exp(-dt * 5)); } int n = Mathf.Max(1, Mathf.CeilToInt(h.V.magnitude * dt / 1)); bool done = false;
                for (int s = 0; s < n && !done; s++)
                {
                    var p = h.T.position + h.V * dt / n; h.T.position = p; h.T.Rotate(h.Turn * dt / n, Space.World); var mid = p + Vector3.up * 0.6f;
                    if (h.Flung && suitOn && (mid - SuitChest).sqrMagnitude < 2.6f * 2.6f * SuitNow.Big) { done = true; thrown.RemoveAt(i); WreckAtYou(h); }
                    else if (!h.Flung && HoundUp && hound.Away(mid) < 1.5f) { h.V = Vector3.Reflect(h.V, (mid - hound.Middle).normalized) * 0.2f; HoundHit(mid, 220, HurtBy.Heavy); hound.Jolt(1.6f); PlayClip(CarSound.Any("crash"), 1); done = true; thrown.RemoveAt(i); HeavyDown(h, p); }
                    else if (p.y < FlyFloor(p) || h.Age > 0.15f && AirHit(mid)) { done = true; thrown.RemoveAt(i); HeavyDown(h, p); }
                    else if (h.Age > 12) { done = true; thrown.RemoveAt(i); Destroy(h.T.gameObject); }
                }
            }
        }

        /// The Hound threw one at you. Hands ready, you catch it.
        void WreckAtYou(Heavy h)
        {
            if (hefted == null && suitFly.Now != SuitFlight.Way.Cruise && (strikeHeld || Time.time - strikeTap < 0.55f)) { Carry(h); torchOn = strikeHeld = false; PlayClip(CarSound.Any("crash"), 0.7f); flyShake = Mathf.Max(flyShake, 0.7f); suitFly.Vel += Flat(h.V) * 0.25f; Hud.Say("Caught it. Send it back.", Hud.Gold, 2); return; }
            SuitWound(18, h.T.position, houndAt); SuitThrow(Flat(h.V).normalized * 11 + Vector3.up * 5, 0.7f); PlayClip(CarSound.Any("crash"), 1); h.V *= 0.15f; HeavyDown(h, h.T.position);
        }

        void HeavyDown(Heavy h, Vector3 at)
        {
            float g = FlyFloor(at), near = (at - suitFly.Pos).magnitude; bool sand = HoundOn(at), street = !sand && Town.World.Contains(new Vector2(at.x, at.z)) && g < 1.5f && at.y < g + 2.5f; var low = at; low.y = 0;
            TruckLands(h, at); if (InMine) { at.y = Mathf.Max(at.y, g); PitBlast(at + Vector3.up * 0.5f, 6, 190, 1.3f, 3); RestWreck(h, at); return; }
            PlayClip(CarSound.Any("crash"), Mathf.Clamp01(1.1f - near / 120)); PlayClip(CarSound.Any("thud"), Mathf.Clamp01(1.1f - near / 90)); if (near < 50) flyShake = Mathf.Max(flyShake, Mathf.Lerp(0.6f, 0.1f, near / 50));
            if (!sand && FlySurface(low) == 1 && at.y < 3) { SuitSplash(at, 3.4f); Destroy(h.T.gameObject); return; }
            if (sand && h.Old) { RestWreck(h, at); SuitPuffs(h.T.position, false, 14, 1.8f, 6); return; }
            at.y = Mathf.Max(at.y, g); Blow(at + Vector3.up * 0.6f, 8, 170, true, 1.6f); if (!street) { Destroy(h.T.gameObject); return; }
            // What's left of it stays in the road for a while, black and burning.
            at.y = g; burnt ??= Shapes.Mat(Shapes.Hex("#17140F"), 0.08f); gone ??= new Material(Resources.Load<Shader>("PocketPet/BloodPool")) { name = "Blown out" }; Blacken(h.T); float yaw = Mathf.Round(h.T.eulerAngles.y / 90) * 90; h.T.SetPositionAndRotation(at + Vector3.down * 0.1f, Quaternion.Euler(1.5f, yaw, 2)); bool across = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.5f; float w = (across ? h.Long : h.Wide) * 0.92f, l = (across ? h.Wide : h.Long) * 0.92f;
            var solid = new Rect(at.x - w / 2, at.z - l / 2, w, l); Car.Solids.Add(solid); wrecks.Add((h.T.gameObject, solid, Time.time + 60)); Flames.Burn(at + Vector3.up * 0.7f, 1.2f, 22, false, h.T);
        }

        static void Blacken(Transform t, Material with = null) { foreach (var r in t.GetComponentsInChildren<Renderer>()) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) m[i] = m[i] != null && m[i].name.ToLowerInvariant().Contains("glass") ? gone : with ?? burnt; r.sharedMaterials = m; } }

        void Unsolid(Heavy h) { foreach (var r in h.Solid) { Car.Solids.Remove(r); Town.Solids.Remove(r); } h.Solid.Clear(); }

        /// Solid in strips along the way it lies, so nothing stops you in the air beside its corners.
        void SolidAlong(List<Rect> into, Vector3 at, float yaw, float len, float wide)
        {
            var q = Quaternion.Euler(0, yaw, 0); int n = Mathf.Max(2, Mathf.CeilToInt(len / (wide * 0.6f))); float half = wide * 0.5f;
            for (int i = 0; i < n; i++) { var p = at + q * Vector3.forward * Mathf.Lerp(-len / 2 + half * 0.8f, len / 2 - half * 0.8f, i / (n - 1f)); var r = new Rect(p.x - half * 0.8f, p.z - half * 0.8f, half * 1.6f, half * 1.6f); into.Add(r); Car.Solids.Add(r); Town.Solids.Add(r); }
        }

        /// Settled in the sand, leaning the way the dune does.
        void RestWreck(Heavy h, Vector3 at)
        {
            float H(float x, float z) => SandAt(new Vector3(x, at.y, z)); at.y = H(at.x, at.z); var up = new Vector3(H(at.x - 1.5f, at.z) - H(at.x + 1.5f, at.z), 3, H(at.x, at.z - 1.5f) - H(at.x, at.z + 1.5f)).normalized; float yaw = h.T.eulerAngles.y;
            h.T.SetPositionAndRotation(at + Vector3.down * 0.16f, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(3, yaw, 6)); h.V = Vector3.zero; h.Flung = false; SolidAlong(h.Solid, at, yaw, h.Long, h.Wide); if (!oldWrecks.Contains(h)) oldWrecks.Add(h);
        }

        // ---------- The Lance ----------

        Transform lance; TrailRenderer lanceTail; Vector3 lanceV; float lanceAge; bool lanceUp; AudioSource lanceSound;
        float LanceReady => Mathf.Clamp01((Time.time - lanceAt) / LanceWait);

        void FireLance()
        {
            if (!suitOn || SuitNow.Hush || SuitNow.Dawn || lanceUp || suitFly.Stagger > 0 || suitFly.Locked) return; if (LanceReady < 1) { Sfx("ui_error_004", 0.35f); return; }
            if (lance == null) { var d = MakeDart(); lance = d.T; lanceTail = d.Tail; lance.name = "Lance"; lance.localScale = Vector3.one * 3.6f; lanceTail.time = 2.2f; lanceTail.widthMultiplier = 1.7f; }
            lanceAt = Time.time; lanceUp = true; lanceAge = 0; lance.position = suit.LanceTop; lanceV = suitFly.Vel * 0.6f + (Tunnels ? SuitAhead * 26 : Vector3.up * 17 + SuitAhead * 6); lance.rotation = Quaternion.LookRotation(lanceV); lance.gameObject.SetActive(true); lanceTail.Clear(); lanceTail.emitting = true;
            suitFly.Add(0.18f); PlayClip(AirSounds.Clip("suit_launch"), 0.9f); Haptics.Hit(1); flyShake = Mathf.Max(flyShake, 0.7f); SuitPuffs(suitFly.Pos + Vector3.up, false, 8, 1, 3);
        }

        /// Looking near the Hound is enough for something this size; anywhere else it goes exactly where you look.
        Vector3 LanceGoal() { var c = Rig.Cam.transform; return HoundUp && Vector3.Angle(c.forward, hound.Middle - c.position) < 5 && SuitSees(hound.Middle) ? hound.Middle + houndVel * Mathf.Min(0.6f, (hound.Middle - lance.position).magnitude / 60) : SuitAimAt(); }

        void LanceTick(float dt)
        {
            suit.Lance = lanceUp || LanceReady < 0.8f ? 0 : 1; if (!lanceUp) return; lanceAge += dt; var p = lance.position;
            if (lanceAge > 0.3f)
            {
                var to = LanceGoal() - p; // Slower while it comes about, so it doesn't sail past what you look at.
                float v = Mathf.MoveTowards(lanceV.magnitude, Mathf.Lerp(26, 64, Mathf.InverseLerp(0.4f, 0.97f, Vector3.Dot(lanceV.normalized, to.normalized))), dt * 110); lanceV = Vector3.RotateTowards(lanceV, to, dt * (to.sqrMagnitude < 900 ? 7 : 4.4f), 0).normalized * v;
            }
            else lanceV += Vector3.down * 12 * dt;
            int n = Mathf.Max(1, Mathf.CeilToInt(lanceV.magnitude * dt / 1.2f));
            for (int i = 1; i <= n; i++)
            {
                var q = p + lanceV * dt * i / n; float g = FlyFloor(q); SuitMark mark = lanceAge > 0.3f ? suitGoals.Find(m => m.Alive && m.T != null && (m.At - q).sqrMagnitude < 16) : null; bool dog = HoundUp && hound.Away(q) < 0.5f || RivalAt(q, 1.4f) || ThingAt(q, 1) != null;
                if (!dog && mark == null && q.y > g && (lanceAge < 0.45f || !AirHit(q)) && lanceAge < 9) continue;
                LanceHits(q, g, mark, dog); return;
            }
            lance.SetPositionAndRotation(p + lanceV * dt, Quaternion.LookRotation(lanceV));
        }

        void LanceHits(Vector3 at, float g, SuitMark mark, bool dog)
        {
            lanceUp = false; lanceTail.emitting = false; lance.gameObject.SetActive(false); float far = (at - Rig.Cam.transform.position).magnitude, loud = Mathf.Clamp01(1.25f - far / 900); var low = at; low.y = 0;
            foreach (var th in airThings.ToArray()) if (th.On && th.Away(at) < 5) th.Hurt(at, dog ? 240 : 90, HurtBy.Lance); if (RivalAt(at, 5)) HurtRival(at, dog ? 220 : 90); if (HoundUp) { float d = hound.Away(at); if (d < 6) { HoundHit(at, dog ? 260 : Mathf.Lerp(200, 40, d / 6), HurtBy.Lance); hound.Jolt(2); } }
            if (mark != null && mark.Raft) mark.Hit?.Invoke(at); bool wet = at.y < 3 && FlySurface(low) == 1; if (wet) SuitSplash(at, 5);
            if (!InMine) foreach (var t in trucks.ToArray()) if (t.H.T != null && Flat(t.H.T.position - at).magnitude < 7) HurtTruck(t, 400);
            if (InMine) PitBlast(at, 9, 420, Tunnels ? 1.6f : 2.6f, 5); else if (Town.World.Contains(new Vector2(at.x, at.z)) && !Dunes.OnSand(at) && at.y < g + 8 && g < 1.5f && !wet) Blow(at, 13, 420, true, 2.6f); else Flames.Blast(at, 2.9f, at.y < g + 3 && !wet ? g : -60);
            Sfx("blast", loud); Sfx("blast_b", loud); if (far < 150) { flyShake = Mathf.Max(flyShake, Mathf.Lerp(1.4f, 0.1f, far / 150)); Haptics.Hit(Mathf.Clamp01(1.2f - far / 150)); }
        }

        // ---------- What you do about things coming at you ----------

        void PressGuard(bool down)
        {
            if (down) { if (!suitOn) return; guardHeld = true; guardDown = Time.time; PlayClip(AirSounds.Clip("under_latch"), 0.5f); return; }
            if (!guardHeld) return; guardHeld = false; if (suitOn && Time.time - guardDown < 0.24f) ThrowFlares();
        }

        class Flare { public Transform T; public Vector3 V; public float Until; public TrailRenderer Tail; }
        readonly List<Flare> flares = new List<Flare>(); Light flareLight;
        float FlareReady => Mathf.Clamp01((Time.time - flareAt) / FlareWait);

        void ThrowFlares()
        {
            if (FlareReady < 1) { Sfx("ui_error_004", 0.3f); return; } flareAt = Time.time; suitFly.Add(0.05f); PlayClip(AirSounds.Clip("suit_light"), 0.5f); Sfx("bang_flash", 0.25f); Haptics.Hit(0.5f);
            if (flares.Count == 0) for (int i = 0; i < 10; i++)
            {
                var t = new GameObject("Flare") { layer = 1 }.AddComponent<TrailRenderer>(); t.transform.SetParent(transform, false); t.sharedMaterial = Suit.Soft(); t.time = 0.5f; t.minVertexDistance = 0.15f; t.widthMultiplier = 0.55f; t.widthCurve = new AnimationCurve(new Keyframe(0, 0.6f), new Keyframe(0.1f, 1), new Keyframe(1, 0.1f)); t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var c = new Gradient(); c.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(1, 0.8f, 0.5f), 0.2f), new GradientColorKey(new Color(1, 0.35f, 0.1f), 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.8f, 0.3f), new GradientAlphaKey(0, 1) }); t.colorGradient = c; flares.Add(new Flare { T = t.transform, Tail = t });
            }
            if (flareLight == null) { flareLight = new GameObject("Flare light").AddComponent<Light>(); flareLight.transform.SetParent(transform, false); flareLight.type = LightType.Point; flareLight.range = 30; flareLight.color = Shapes.Hex("#FFC48A"); flareLight.shadows = LightShadows.None; }
            var back = Quaternion.Euler(0, suitFly.Yaw, 0);
            for (int i = 0; i < flares.Count; i++) { var f = flares[i]; float a = Mathf.Lerp(-100, 100, i / (flares.Count - 1f)); f.T.position = suit.Middle + back * Vector3.back * 0.4f; f.V = suitFly.Vel * 0.5f + back * Quaternion.Euler(0, a, 0) * Vector3.back * UnityEngine.Random.Range(11f, 17f) + Vector3.up * UnityEngine.Random.Range(5f, 11f); f.Until = Time.time + UnityEngine.Random.Range(2.4f, 3.2f); f.Tail.Clear(); f.Tail.emitting = true; f.T.gameObject.SetActive(true); }
            foreach (var m in houndShots) if (m.On && (m.T.position - suitFly.Pos).sqrMagnitude < 120 * 120) m.After = flares[UnityEngine.Random.Range(0, flares.Count)];
        }

        void FlareTick(float dt)
        {
            bool any = false; foreach (var f in flares)
            {
                if (!f.T.gameObject.activeSelf) continue; if (Time.time > f.Until + 0.5f) { f.T.gameObject.SetActive(false); continue; } if (Time.time > f.Until) { f.Tail.emitting = false; continue; } any = true;
                f.V = f.V * Mathf.Exp(-dt * 1.1f) + Vector3.down * 5 * dt; var p = f.T.position + f.V * dt; float g = FlyFloor(p) + 0.1f; if (p.y < g) { p.y = g; f.V *= 0.3f; } f.T.position = p; f.Tail.widthMultiplier = 0.55f + 0.2f * Mathf.Sin(Time.time * 50 + f.Until * 90);
            }
            if (flareLight != null) { flareLight.enabled = any; if (any) { flareLight.transform.position = flares[0].T.position; flareLight.intensity = 3 + Mathf.Sin(Time.time * 60); } }
        }

        // ---------- What gets through ----------

        /// Is the shield between you and this?
        bool Shielded(Vector3 from) => guardHeld && suitFly.Now != SuitFlight.Way.Cruise && Vector3.Dot(Flat(from - suitFly.Pos).normalized, Quaternion.Euler(0, suitYaw, 0) * Vector3.forward) > 0.15f;

        /// How much the plates lose. The shield takes nearly all of it and turns it into heat.
        /// Every time you go down in a mission, what hits you hurts less, so nobody stays stuck on one fight.
        float suitSpared = 1;
        bool SuitWound(float much, Vector3 at, Vector3 from)
        {
            if (!suitOn) return false; much *= suitSpared; if (Shielded(from)) { suitFly.Add(much * 0.006f); much *= 0.08f; suit.Clang(); Spark(suit.ShieldAt, true); Sfx("metal_hit", 0.5f); Haptics.Hit(0.4f); SuitBreak(much); return true; }
            suitFly.Add(Mathf.Clamp(much * 0.004f, 0.002f, 0.08f)); suitCrack = Mathf.Min(1, suitCrack + much * 0.02f); SuitBreak(much); return false;
        }

        static int SuitStage => StageAt(suitHull); static int StageAt(float hull) => hull <= 15 ? 4 : hull <= 30 ? 3 : hull <= 50 ? 2 : hull <= 75 ? 1 : 0;

        void SuitBreak(float much)
        {
            much *= SuitNow.Thin; int was = SuitStage; suitHull = Mathf.Max(0, suitHull - much); int now = SuitStage; if (now > was) SuitLoses(now);
            if (suitHull > 0) return; SuitGivesOut();
        }

        void SuitLoses(int stage)
        {
            suit.Damage = stage; var at = suit.Middle + Vector3.up * 0.4f; Bullets.Burst(at, Vector3.up, Vector3.down, Bullets.Kind.Metal, 4); PlayClip(CarSound.Any("crash"), 0.7f); Haptics.Hit(1); flyShake = Mathf.Max(flyShake, 0.8f);
            Hud.Say(stage == 1 ? "The plates are dented." : stage == 2 ? "Lost a shoulder plate." : stage == 3 ? "The left jets are dead. You're slower now." : "The visor is going. Get home and mend.", Hud.Coral, 2.6f);
        }

        /// Nothing left to stop anything with: it carries you home on what the cell has.
        void SuitGivesOut()
        {
            if (InMine) { if (suitFell) return; suitFell = true; suitHull = 1; strikeHeld = guardHeld = torchOn = false; AirSounds.Under("breaker", 0.6f); PlayClip(AirSounds.Clip("suit_light"), 0.8f); return; }
            if (WingsOn) wingLost = "I've got you. It flew itself home. Sit down, let it mend, and we go again.";
            if (hefted != null) { var h = hefted; hefted = null; h.V = Vector3.zero; h.Age = 0; thrown.Add(h); }
            HoundRests(); suitHull = 8; Flames.Blast(suit.Middle, 0.8f, -60); PlayClip(AirSounds.Clip("suit_light"), 0.8f); suitFly.Stand(SuitDock, SuitDockYaw); suitFly.Heat = 0.6f; suitYaw = suitCamYaw = SuitDockYaw; suitTilt = 0; suitCamHigh = SuitDock.y; if (suitDown) Lab.Put(Lab.Level.Below, SuitDock); suitStunned = 0; strikeHeld = guardHeld = torchOn = false;
            suitDeck = new SuitDeck(); suit.CutTrails(); homeDark = 1; Hud.Say("It got you home. Stand here and it mends.", Hud.Gold, 4);
        }

        /// Knocked off your feet.
        void SuitThrow(Vector3 v, float daze) { if (homeDark > 0.5f || InMine && (suitFell || suitPinned)) return; if (Tunnels) v *= 0.55f; var f = suitFly; f.Throw(f.Pos + Vector3.up * 0.15f, Vector3.ClampMagnitude(v, 24)); f.Stagger = Mathf.Max(f.Stagger, daze); strikeHeld = torchOn = false; flyShake = Mathf.Max(flyShake, 1); Haptics.Hit(1); }

        float suitSmoke, homeDark, suitStunned, mendTold; Image darkArt;

        void SuitWearTick(float dt)
        {
            suitFly.Weak = SuitStage >= 3 ? 0.68f : 1; suit.Damage = SuitStage; if (SuitStage >= 4) suitCrack = Mathf.Max(suitCrack, 0.75f);
            if (SuitStage >= 2 && (suitSmoke -= dt) < 0) { suitSmoke = SuitStage >= 3 ? 0.12f : 0.3f; if (UnityEngine.Random.value < 0.3f) Bullets.Burst(suit.Wound, Vector3.up, suitFly.Vel * 0.1f + Vector3.down, Bullets.Kind.Metal, 0.4f); SuitSmoke(suit.Wound); }
            // Home mends it: a few seconds of standing still.
            if (suitHull < 100 && suitFly.Now == SuitFlight.Way.Stand && (suitDown ? Lab.Down : Flat(suitFly.Pos - suitHome).sqrMagnitude < 14 * 14)) { int was = SuitStage; suitHull = Mathf.Min(100, suitHull + dt * 16); if ((mendTold -= dt) < 0) { mendTold = 0.35f; Sfx("shop_wrench", 0.3f); Bullets.Burst(suit.Wound, Vector3.up, Vector3.down, Bullets.Kind.Metal, 0.5f); } if (SuitStage < was) { PlayClip(AirSounds.Clip("under_latch"), 0.6f); Haptics.Hit(0.4f); } if (suitHull >= 100) Hud.Say("Good as new.", Hud.Mint, 2); }
            if (homeDark > 0 || darkArt != null && darkArt.color.a > 0)
            {
                if (darkArt == null) { darkArt = Ui.Panel("Home dark", Hud.Safe.parent, Color.black, false); Ui.Stretch(darkArt.rectTransform); darkArt.raycastTarget = false; }
                homeDark = Mathf.Max(0, homeDark - dt * 0.8f); darkArt.color = new Color(0, 0, 0, Mathf.Clamp01(homeDark * 1.6f)); On(darkArt.gameObject, homeDark > 0);
            }
        }

        // ---------- All of it, every frame ----------

        void SuitFightTick(float dt) { HandsTick(dt); HeavyTick(dt); LanceTick(dt); FlareTick(dt); SuitWearTick(dt); RivalTick(dt); HusksTick(dt); DawnTick(); }

        void SuitFightAway()
        {
            strikeHeld = torchOn = guardHeld = punchDue = false; if (hefted != null) { var h = hefted; hefted = null; var at = suitFly.Pos + Quaternion.Euler(0, suitFly.Yaw, 0) * Vector3.forward * 4; if (h.Old && HoundOn(at)) RestWreck(h, at); else Destroy(h.T.gameObject); }
            foreach (var h in thrown) if (h.T != null) { if (h.Old && HoundOn(h.T.position)) RestWreck(h, h.T.position); else Destroy(h.T.gameObject); } thrown.Clear();
            if (lance != null) Destroy(lance.gameObject); lance = null; lanceUp = false; foreach (var f in flares) Destroy(f.T.gameObject); flares.Clear(); if (flareLight != null) Destroy(flareLight.gameObject); flareLight = null; if (torchSound != null) Destroy(torchSound.gameObject); torchSound = null; if (darkArt != null) Destroy(darkArt.gameObject); darkArt = null; homeDark = 0;
            if (suit != null) { suit.Torch = suit.Hold = suit.Guard = false; suit.Lance = 1; }
        }
    }
}
