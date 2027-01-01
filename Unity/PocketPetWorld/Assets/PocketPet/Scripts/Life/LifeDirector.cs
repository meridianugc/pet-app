using UnityEngine;

namespace PocketPet
{
    /// What everybody shooting at you does together. Nobody knows where you are for free: they know where they last saw
    /// or heard you, shoot at that, go and look there, and then spread out. One of them rushes while you reload, a
    /// grenade comes when you sit in one place, and whoever is badly hurt gets to better cover further off. They say
    /// what they're doing while they do it. Keeping you pinned and coming round the side is in LifeTactics (PairUp).
    public partial class Life
    {
        static readonly string[] ReloadLines = { "They're reloading! Go!", "Empty! Move up!", "Now, while they reload!" };
        static readonly string[] PushLines = { "Push up! Push up!", "They're hurt, finish it!", "I'm moving in!" };
        static readonly string[] HurtLines = { "I'm hit! I'm hit!", "I'm bleeding, falling back!", "Cover me, I'm hit!" };
        static readonly string[] WhereLines = { "Where'd they go?", "I lost them!", "Anybody got eyes on?" };
        static readonly string[] ThereLines = { "There! Right there!", "Found them!", "Got eyes on!" };
        static readonly string[] NadeLines = { "Grenade out!", "Frag going in!", "Flush them out!" };

        Vector3 satAt; float satSince, pushNext, nadeNext, lostSaid; bool wasReloading;
        /// For the test: how often each of these happened.
        static int pushes, nades, fallBacks, searches, blindShots;

        /// The middle of whoever is fighting you, for the map of what's solid.
        Vector3? FoesMiddle()
        {
            var sum = Vector3.zero; int n = 0;
            foreach (var f in foes) if (f.Active && !f.Calm) { sum += f.Pos; n++; }
            return n > 0 ? sum / n : (Vector3?)null;
        }

        /// Swaps where you really are for where they think you are.
        void Believes(Foe f, bool sees, bool knows, ref Vector3 me, ref Vector3 to, ref float d)
        {
            float now = Time.time; bool first = f.KnownAt < 0;
            // A shot gives you away to anybody close enough, unless it's a quiet one.
            bool heard = now - firedAt < 0.4f && !quietShot && d < 60;
            if (first || knows || sees || heard)
            {
                if (!first && !knows && sees && f.Searching) { f.Searching = false; Shout(f, ThereLines, 1.2f); }
                f.Known = me; f.KnownAt = now; return;
            }
            float gone = now - f.KnownAt; if (gone < 0.7f) { f.Known = me; f.KnownAt = now - gone; return; }      // they saw which way you went
            if (!f.Searching && gone > 5) { f.Searching = true; f.LookNext = now + Random.Range(1.5f, 3.5f); f.HasHide = false; f.Rush = false; f.Phase = 0; f.Think = now; searches++; if (now - lostSaid > 9) { lostSaid = now; Shout(f, WhereLines, 1); } }
            // There, and nobody's there: each tries another spot, closer to the truth the longer it takes.
            if (f.Searching && (Flat(f.Known - f.Pos).sqrMagnitude < 9 || now > f.LookNext))
            {
                f.LookNext = now + Random.Range(4f, 6.5f); float wide = Mathf.Lerp(13, 5, Mathf.Clamp01((gone - 5) / 25));
                for (int i = 0; i < 6; i++)
                {
                    var spot = me + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(wide * 0.4f, wide);
                    if (WalkableHere(spot)) { f.Known = spot; break; }
                }
            }
            me = f.Known; to = Flat(me - f.Pos); d = to.magnitude;
        }

        /// Walking over to look where they think you went. True while they do.
        bool Searches(Foe f, float d, float dt, out Vector3 move, out float speed, ref Vector3 face)
        {
            move = Vector3.zero; speed = 0; if (!f.Searching || f.Posted || f.LegHurt >= 0) return false;
            if (!FightMap.Inside(f.Known) || !FightMap.Inside(f.Pos)) return false;
            if (d < 2.5f) { face = Quaternion.Euler(0, Mathf.Sin(Time.time * 1.7f + f.StrafeFlip) * 70, 0) * f.Body.transform.forward; return true; }
            if (!RouteTo(f, f.Known)) return false;
            move = Flat(f.Way[Mathf.Min(f.WayAt, f.Way.Count - 1)] - f.Pos).normalized; speed = 2.0f; face = move; return true;
        }

        /// Shooting at where they last saw you, to keep you there.
        void BlindFire(Foe f, Arms.Gun gun)
        {
            float now = Time.time;
            if (f.Held == null || f.Searching || now < f.NextShot || f.CrouchNow > 0.75f || f.ArmHurt >= 0) return;
            if (now - f.KnownAt > 4.5f || now - f.KnownAt < 0.3f || now > f.PinUntil && f.Phase != 2 && !f.OnKnee) return;
            var start = f.Pos + Vector3.up * ((FightMap.On ? FightMap.GroundAt(f.Pos) - f.Pos.y : 0) + 1.42f - f.CrouchNow * 0.52f);
            var goal = f.Known + Vector3.up * 0.9f; var way = goal - start; if (way.magnitude > gun.Range || way.magnitude < 3) return;
            f.LastShot = now; f.NextShot = now + (gun.Auto && f.Burst-- > 0 ? Mathf.Max(0.1f, gun.Rate) : Random.Range(0.6f, 1.3f)); if (gun.Auto && f.Burst < 0) f.Burst = Random.Range(2, 5);
            int none = -1; var end = Fly(start, Stray(way.normalized, 2.6f), gun, gun.Damage * 0.3f, f, f.HasHide ? f.Hide.Car : null, f.HasHide ? f.Hide.Box : null, true, ref none); blindShots++;
            if (f.Body == null || !foes.Contains(f)) return;
            Shot(Muzzle(f.Held, start), end, gun, false); if (f.Held.TryGetComponent<GunHold>(out var hold)) hold.Fired(0.7f);
        }

        static bool Trained(Foe f) => f.Style == Manner.Squad || f.Style == Manner.Jacks || f.Style == Manner.Owls;

        /// Twice a second: who does what next.
        void Direct()
        {
            float now = Time.time; var me = YouAt; bool reloading = reloadUntil > now, started = reloading && !wasReloading; wasReloading = reloading;
            if (Flat(me - satAt).sqrMagnitude > 3.5f * 3.5f) { satAt = me; satSince = now; }

            int up = 0;
            foreach (var f in foes)
            {
                if (!f.Active || f.Calm || f.Held_ || f.Team == 1) continue;
                up++;
                // Badly hurt: out of there, to something solid further back.
                if (!f.Back && f.HpFull > 0 && f.Hp < f.HpFull * 0.45f && f.LegHurt < 0)
                {
                    f.Back = true; f.HasHide = f.Rush = f.Flanking = f.OnKnee = false; f.Phase = 0; f.PinUntil = -9; f.Think = now; fallBacks++; Shout(f, HurtLines, 1.5f);
                }
            }
            if (up == 0 || InCar || HiddenAt(me)) return;

            // Somebody rushes: while you reload, when you're nearly done for, or when nothing has come from you for a while.
            bool weak = Save.hp < 35, quiet = (crouched || inCover) && now - firedAt > 9 && now - satSince > 6;
            if (now > pushNext && up > 1 && (started || weak || quiet))
            {
                Foe who = null; float best = 30;
                foreach (var f in foes)
                {
                    if (!f.Active || f.Calm || f.Held_ || f.Team == 1 || f.Back || f.Posted || f.Rush || f.Searching || f.LegHurt >= 0 || f.Shop || now < f.PinUntil) continue;
                    float d = Flat(f.Pos - me).magnitude; if (d > 8 && d < best) { best = d; who = f; }
                }
                if (who != null && RushIn(who, me)) { pushes++; pushNext = now + Random.Range(8f, 13f); Shout(who, started ? ReloadLines : PushLines, 1); }
                else pushNext = now + 1.5f;
            }

            // Sitting in one place behind something: a grenade lands beside you. Crews that know how, and soldiers; never at somebody nearly dead.
            if (now > nadeNext && up > 1 && now - satSince > 11 && (crouched || inCover) && Save.hp > 45 && !paintOn && !InTower && ShopIn == null)
            {
                Foe who = null; float best = float.MaxValue;
                foreach (var f in foes)
                {
                    if (!f.Active || f.Calm || f.Held_ || !Trained(f) || f.ArmHurt >= 0 || f.Searching || now - f.KnownAt > 6) continue;
                    float d = Flat(f.Pos - me).magnitude; if (d > 11 && d < 27 && d < best) { best = d; who = f; }
                }
                if (who != null)
                {
                    nadeNext = now + Random.Range(18f, 28f); satSince = now - 3; nades++; Shout(who, NadeLines, 0.2f); Hud.Say("Grenade! Move!", Hud.Coral, 1.8f);
                    var off = Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(1.8f, 3.2f); ThrowFrom(who.Body, Thrown.Kind.Frag, me + off, who);
                }
                else nadeNext = now + 2;
            }
        }
    }
}
