using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Your car against people and against the police. Whoever doesn't get out of the way goes down: a knock at walking
    /// pace, thrown off the hood at speed, and a hard hit kills. Hits on police cars add up, harder ones faster, until
    /// they come after you. And getting out in a fight puts the car between you and them.
    public partial class Life
    {
        float runClock; readonly Dictionary<Avatar, float> hitWhen = new Dictionary<Avatar, float>(); readonly List<Avatar> inWay = new List<Avatar>();
        internal int ranDown, ranDead, foesHit;

        // ---------- People ----------

        void RunOverTick(float dt)
        {
            var car = MyCar; if (Mathf.Abs(car.Speed) < 3 || boating || Town == null || Deployed) return;
            var t = car.transform; float v = car.Speed, speed = Mathf.Abs(v), dir = Mathf.Sign(v), half = (car.Width > 0.5f ? car.Width : 2) / 2, len = car.Length / 2;
            if ((runClock -= dt) <= 0)
            {
                runClock = 0.25f; GatherStreet(t.position, 20 + speed); inWay.Clear();
                foreach (var a in street) if (!inWay.Contains(a) && !townies.Exists(x => x.Is(a)) && !WithPram(a)) inWay.Add(a);
                if (hitWhen.Count > 40) hitWhen.Clear();
            }
            // Where the car went since the last picture counts too, or a fast one would jump over people.
            bool Touches(Vector3 at, out float off, out float ahead)
            {
                var d = at - t.position; off = Vector3.Dot(d, t.right); ahead = Vector3.Dot(d, t.forward) * dir;
                return Mathf.Abs(d.y) < 1.8f && Mathf.Abs(off) < half + 0.22f && ahead < len + 0.25f && ahead > len * 0.2f - speed * dt;
            }
            foreach (var a in inWay)
            {
                if (a == null || !a.isActiveAndEnabled || a.Limp || Taken.On(a) || !Touches(a.transform.position, out float off, out _) || hitWhen.TryGetValue(a, out float had) && Time.time - had < 1.5f) continue;
                if (Acting.Of(a) is { Now: Acting.Doing.Down }) continue;
                bool edge = Mathf.Abs(off) > half * 0.8f; var way = (t.forward * dir + t.right * (Mathf.Sign(off) * (edge ? 0.8f : 0.25f))).normalized;
                if (Random.value < Mathf.InverseLerp(8.5f, 17, speed * (edge ? 0.7f : 1))) RunDead(a, way, speed); else if (!RunDown(a, way * Mathf.Min(speed * 0.55f, 6), speed)) continue;
                hitWhen[a] = Time.time; car.Slow(0.93f); Knocked(a.transform.position, speed);
            }
            foreach (var f in foes)
            {
                if (!f.Active || !f.Body.isActiveAndEnabled || hitWhen.TryGetValue(f.Body, out float had) && Time.time - had < 1 || !Touches(f.Pos, out float off, out _)) continue;
                hitWhen[f.Body] = Time.time; foesHit++; var way = (t.forward * dir + t.right * (Mathf.Sign(off) * 0.3f)).normalized; var at = f.Pos + Vector3.up * 0.9f;
                if (f.Team == 1 && Save.wanted < 2) { Save.wanted = 2; Toast("You hit an officer. They're all coming for you.", true); }
                var from = lastShotFrom; float power = lastShotPower; lastShotFrom = at - way * 4; lastShotPower = Mathf.Lerp(0.8f, 2, speed / 18); f.Calm = false; HitFoe(f, speed * 9, at);
                if (f.Active) { Topple(f, BodyParts.Part.Chest, way, 130); } else StartCoroutine(ThrowSoon(f.Body, way, speed)); lastShotFrom = from; lastShotPower = power; car.Slow(0.93f); Knocked(f.Pos, speed);
            }
        }

        /// Somebody with a stroller, or walking next to one: the car never touches them, at home or out west.
        bool WithPram(Avatar a) => StreetCrowd.PasserOf(a) is { } p && (p.Pram != null || p.With.Exists(w => w.Pram != null)) || passers.Exists(q => q.Look == a && (q.Pram != null || q.Friend != null && q.Friend.Pram != null));

        void Knocked(Vector3 at, float speed) { Sfx("impactSoft_heavy_000", 0.7f); Sfx("body_fall", Mathf.Clamp01(speed / 14)); Rig.Knock(Mathf.Min(speed, 14) * 0.5f); Haptics.Hit(Mathf.Clamp01(speed / 18)); }

        void RunDead(Avatar a, Vector3 way, float speed)
        {
            ranDead++; var at = a.transform.position; if (Locals.Of(a) is { } l) Locals.Did(l, Deed.Hit, 1);
            DropPasserby(a, at + Vector3.up * 0.95f, way, Mathf.Lerp(0.9f, 2, speed / 22), Throw(way, speed));
            if (Abroad.Here != null) Stir(at, 30, 0.8f); else { Wild("ran somebody over"); Alarm(at); }
            if (Save.wanted < 2) CallItIn(2.5f, 2, "You ran somebody over. The police are coming for you."); else if (Random.value < 0.4f) Save.wanted = Mathf.Min(4, Save.wanted + 1);
        }

        /// How they come off the car: up over the hood and ahead, slower than the car was going.
        static Vector3 Throw(Vector3 way, float speed) => way * Mathf.Min(speed * 0.5f, 8) + Vector3.up * Mathf.Min(speed * 0.16f, 3);

        IEnumerator ThrowSoon(Avatar body, Vector3 way, float speed)
        {
            for (int i = 0; i < 20 && body != null && !body.Limp; i++) yield return null;
            if (body != null && body.Limp && body.TryGetComponent<Ragdoll>(out var rig)) rig.Throw(Throw(way, speed), MyCar != null ? MyCar.transform.position : default);
        }

        bool RunDown(Avatar a, Vector3 push, float speed)
        {
            bool had = a.TryGetComponent<Scared>(out var s); if (had) Destroy(s); Scared.CanStand = StreetOk;
            var act = Acting.Start(a, Acting.Doing.Down, Mathf.Lerp(0.8f, 5, Mathf.InverseLerp(3, 16, speed)), null, a.transform.position - push); if (act == null) return false;
            hitByCar++; ranDown++; act.Pushed(push); if (push.sqrMagnitude > 0.1f) a.transform.rotation = Quaternion.LookRotation(Flat(-push)); cryAt = -9; Cry(a, "die", 0.7f);
            if (speed > 6) Gore.Hit(a.transform.position + Vector3.up * 0.9f, push.normalized, a.transform.position.y, 0.4f);
            if (Abroad.Here != null)
            {
                var m = MindOf(a); Feel(m, "car", 0.9f); act.Reached = _ => { if (m.Temper > 0.6f && m.Nerve > 0.4f) Yell(m, "You hit me! You actually hit me!", "I'm going to sue you so hard!"); else { Acting.Start(a, Acting.Doing.Call, 8, MyCar != null ? MyCar.transform : You.transform); Say(m, "I need help. Somebody hit me.", "Police? I've been run over."); } };
                Stir(a.transform.position, 24, 0.5f, a);
            }
            else
            {
                if (Locals.Of(a) is { } l) Locals.Did(l, Deed.Hit, 0.8f); Wild("hit somebody with a car"); bool mad = Nature(a, 1) > 0.55f;
                act.Reached = _ => { Acting.Start(a, mad ? Acting.Doing.Yell : Acting.Doing.Call, mad ? 3 : 8, MyCar != null ? MyCar.transform : You.transform); NpcLine(a, mad ? OneOf("You hit me! You actually hit me!", "Are you blind?!") : OneOf("Police? Somebody just ran me over.", "I need an ambulance."), 3); };
            }
            CallItIn(6, 1, "Somebody saw you hit a person with your car."); return true;
        }

        // ---------- Police cars ----------

        float ramSum, ramAt = -9, ramLine = -9, ramSeen; internal float RamSum => ramSum;
        /// What one hit is worth: a tap about a third of a chase, a real ram all of it.
        static float RamWorth(float v) => Mathf.Clamp(Mathf.Pow(v / 7, 1.6f), 0.6f, 4);
        bool IsPolice(Car c) => c != null && (c.Spec != null && (c.Spec.Kit == "police" || c.Spec == SwatModel) || cruisers.Exists(x => x.Car == c));

        void HitPolice(Car cop, float v)
        {
            if (v < 1.5f || OnContract || Time.time - ramAt < 0.7f) return;
            ramSum = Mathf.Max(0, ramSum - (Time.time - ramSeen) * 0.015f); ramSeen = ramAt = Time.time; ramSum += RamWorth(v); ramsCounted++;
            if (Save.wanted > 0) { if (ramSum < 4 || Save.wanted >= 3) return; ramSum = 0; Save.wanted++; Toast("You keep ramming them. Wanted level " + Save.wanted + ".", true); return; }
            if (ramSum < 3)
            {
                if (Time.time - ramLine > 1.5f) { ramLine = Time.time; Hud.Say(ramSum > 1.9f ? OneOf("\"Last warning! Hit us again and you're coming with us!\"", "\"Do that once more. I dare you.\"") : OneOf("\"Hey! Watch where you're going!\"", "\"You just hit a police car. Back off!\""), Hud.Coral, 2.4f); }
                return;
            }
            ramSum = 0; Save.wanted = v > 17 ? 2 : 1; lostFor = 0; copClock = 2.5f; cruiserClock = Mathf.Max(cruiserClock, 5); Toast(v > 13 ? "You rammed a police car. They're after you!" : "One hit too many. The police are after you!", true); StartCoroutine(TurnsOnYou(cop));
        }
        internal int ramsCounted;

        /// The car you hit puts its lights on and comes after you itself.
        IEnumerator TurnsOnYou(Car cop)
        {
            yield return new WaitForSeconds(1.1f); if (cop == null || Save.wanted <= 0 || cruisers.Exists(x => x.Car == cop)) yield break;
            var at = cop.transform.position; float yaw = cop.transform.eulerAngles.y; bool free = Traffic != null && Traffic.Off(cop);
            if (!free && awayDrivers.Find(x => x.Car == cop) is { } d) { free = true; d.Line.Clear(); cop.transform.position += Vector3.down * 300; }
            if (!free && patrols.Find(x => x.Car == cop) is { } p) { free = true; p.Path.Clear(); p.Out = false; p.Speed = 0; p.Wait = 120; cop.transform.SetPositionAndRotation(Town.HQBays[p.Bay], Quaternion.Euler(0, 180, 0)); }
            if (free) SpawnCruiser(at, yaw).Speed = 0;
        }

        // ---------- Getting out behind it ----------

        float carCoverFor; Vector3 carCoverFrom;

        /// Where the trouble is, when there is any: everybody against you near the car.
        bool TroubleNear(Vector3 at, out Vector3 mid, out bool calm)
        {
            mid = default; calm = true; float sum = 0;
            foreach (var f in foes) { if (!f.Active || f.Team == 1 && Save.wanted < 2) continue; float d = Flat(f.Pos - at).magnitude; if (d > 70) continue; float w = (f.Calm ? 0.3f : 1) / Mathf.Max(d, 4); mid += f.Pos * w; sum += w; calm &= f.Calm; }
            if (sum <= 0) return false; mid /= sum; return true;
        }

        /// The side of the car you get out on: yours, unless somebody over there wants you dead.
        Vector3 SafeDoor(Vector3 door)
        {
            carCoverFor = 0; var t = MyCar.transform; if (boating || MyCar.Spec.Bike || !TroubleNear(t.position, out var mid, out bool calm)) return door;
            var to = Flat(mid - t.position).normalized; float right = Vector3.Dot(to, t.right); var other = t.position + t.right * 1.25f;
            if (Mathf.Abs(right) > 0.2f) { var safe = right > 0 ? t.position - t.right * 1.25f : other; if (WalkableHere(safe) && !FightMap.InCar(safe, 0.05f) || !WalkableHere(door)) door = safe; }
            if ((!calm || foes.Exists(f => f.Story && f.Active && Flat(f.Pos - t.position).magnitude < 60)) && Save.gun >= 0) { carCoverFor = 2.2f; carCoverFrom = mid; } return door;
        }

        /// Out of the car with the gun up, and down behind it.
        void CarCoverTick(float dt)
        {
            if (carCoverFor <= 0) return; carCoverFor -= dt; if (InCar || MyCar == null || inCover || dying || Hud.Busy || Hud.Stick != null && Hud.Stick.Value.magnitude > 0.6f && carCoverFor < 1.6f) { carCoverFor = 0; return; }
            if (!gunOut && Hud.Walking && !HandsBusy) { gunOut = true; lastShotAt = Time.time; } if (!gunOut || !FightMap.On || carCoverFor > 1.85f) return;
            var me = Flat(You.transform.position); var away = Flat(me - carCoverFrom).normalized; float best = 0.25f; FightMap.Face face = default; bool any = false; float at = 0;
            for (int k = 0; k < 4; k++)
            {
                var f = FightMap.Side(MyCar, k); float s = Vector3.Dot(f.Out, away); if (s < best || Vector3.Dot(me - f.A, f.Out) < -0.35f) continue; float along = Mathf.Clamp(Vector3.Dot(me - f.A, f.Along), 0.4f, Mathf.Max(0.4f, f.Length - 0.4f));
                if ((f.Spot(along) - me).magnitude > 2.6f || FightMap.Blocked(f.Spot(along), 0.1f)) continue; best = s; face = f; at = along; any = true;
            }
            if (!any) return; carCoverFor = 0; var look = Flat(carCoverFrom - me); Rig.ShoulderFrom(Quaternion.LookRotation(look).eulerAngles.y); TakeCover(face, at); lastShotAt = Time.time;
        }
    }
}
