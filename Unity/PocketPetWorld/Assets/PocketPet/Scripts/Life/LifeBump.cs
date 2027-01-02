using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Personal space, and what's lying around. Walk into somebody once and they grumble. Twice and they shove you.
    /// Pick the wrong person and it's a fight. Behind the dumpsters there's usually something to swing.
    public partial class Life
    {
        class Bumped { public Avatar Who; public int Times; public float At; }
        readonly List<Bumped> bumps = new List<Bumped>();
        float bumpClock; Vector3 bumpFrom;

        static readonly string[] Grumbles = { "Hey, watch it.", "Excuse you.", "Seriously?", "Walk much?", "Eyes up, buddy.", "Ugh. Rude." };
        static readonly string[] Pushed = { "I said watch it!", "Back off!", "Get out of my face!", "What's your problem?" };

        void ShoveTick(float dt)
        {
            bumpClock -= dt; if (bumpClock > 0) return; bumpClock = 0.08f;
            var me = You.transform.position; var v = Flat(me - bumpFrom) / 0.08f; bumpFrom = me; if (v.sqrMagnitude < 1.4f * 1.4f || v.sqrMagnitude > 100 || !FistFree || fistsOn || gunOut || Town == null || !You.InTown(me)) return;
            foreach (var a in Avatar.Live)
            {
                if (a == null) continue; var to = a.transform.position - me; if (to.x * to.x + to.z * to.z > 0.72f * 0.72f || Mathf.Abs(to.y) > 1) continue; to.y = 0;
                if (Vector3.Dot(v.normalized, to.normalized) < 0.25f || !Fightable(a) || Scared.On(a) && !Acting.On(a)) continue; Bump(a, v); break;
            }
        }

        void Bump(Avatar a, Vector3 v)
        {
            float now = Time.time; bumps.RemoveAll(x => x.Who == null || now - x.At > 40); var b = bumps.Find(x => x.Who == a); if (b != null && now - b.At < 1.3f) return;
            if (b == null) bumps.Add(b = new Bumped { Who = a }); b.Times++; b.At = now; var way = v.normalized; bool friend = townies.Exists(t => t.Is(a));
            WoundPose.On(a).Jolt(way, 0.45f); WoundPose.On(You.Look).Jolt(-way, 0.3f); Rig.KickBy(0.3f, Random.Range(-0.5f, 0.5f)); Sfx("impactSoft_medium_000", 0.4f); Remember(a, "bumped", 0.1f);
            if (friend) { NpcLine(a, "Oh! Hey, you.", 2); return; }
            float temper = Abroad.Here != null ? MindOf(a).Temper : Nature(a, 1);
            if (b.Times == 1 && temper < 0.93f) { NpcLine(a, Grumble(a), 2.2f); return; }
            var f = StartBrawl(a, true, true); if (f == null) return; f.OnlyShoves = temper < 0.62f && b.Times < 3; f.Now = Scuffle.Do.Shove; f.Since = now; f.For = 0.6f; f.Landed = false; NpcLine(a, Pick(Pushed), 2.4f); if (!f.OnlyShoves) Crowd(a.transform.position);
        }

        // ---------- Things to swing ----------

        readonly List<(Vector3 bin, Makeshift it)> scraps = new List<(Vector3, Makeshift)>(); readonly HashSet<Vector3> scrapTaken = new HashSet<Vector3>(); int scrapDay = -1; float scrapClock; Makeshift scrapNear;

        /// One thing by some of the dumpsters, a different one each day, only while you're close enough to see it.
        void ScrapTick(float dt)
        {
            scrapClock -= dt; if (scrapClock > 0 || Town == null) return; scrapClock = 0.4f; var me = You.transform.position; scrapNear = null; if (InTower || AtWork || ShopIn != null || Deployed) return;
            if (scrapDay != Save.day) { scrapDay = Save.day; scrapTaken.Clear(); }
            for (int i = scraps.Count - 1; i >= 0; i--) if (scraps[i].it == null || !scraps[i].it.Lying || Flat(scraps[i].bin - me).sqrMagnitude > 70 * 70) { if (scraps[i].it != null && scraps[i].it.Lying) Destroy(scraps[i].it.gameObject); scraps.RemoveAt(i); }
            foreach (var bin in Town.Dumpsters)
            {
                if (Flat(bin - me).sqrMagnitude > 45 * 45 || scrapTaken.Contains(bin) || scraps.Exists(x => x.bin == bin)) continue;
                int roll = Mathf.Abs(Mathf.RoundToInt(bin.x * 13.7f) * 73 + Mathf.RoundToInt(bin.z * 9.1f) * 179 + Save.day * 311) % 12; if (roll >= Makeshift.All.Length) { scrapTaken.Add(bin); continue; }
                bool found = false; for (int k = 0; k < 8 && !found; k++) { var q = bin + Quaternion.Euler(0, k * 45 + roll * 20, 0) * Vector3.forward * 1.75f; if (!Town.Walkable(q)) continue; var s = Makeshift.Make(Town.transform, roll); s.Lay(new Vector3(q.x, SandFeet.Ground(q), q.z), roll * 47 + k * 30); scraps.Add((bin, s)); found = true; }
                if (!found) scrapTaken.Add(bin);
            }
            float best = 1.7f * 1.7f; foreach (var s in Makeshift.Down) if (s != null && s.Lying && !s.Spent) { float d = Flat(s.transform.position - me).sqrMagnitude; if (d < best && Mathf.Abs(s.transform.position.y - me.y) < 1) { best = d; scrapNear = s; } }
        }

        void PickUpScrap()
        {
            if (scrapNear == null || !FistFree || dying) return; foreach (var x in scraps) if (x.it == scrapNear) scrapTaken.Add(x.bin); scraps.RemoveAll(x => x.it == scrapNear); var s = scrapNear; scrapNear = null; liftFrom = Time.time; fistsOn = true; gunOut = false; fistUpUntil = Time.time + 14; StartCoroutine(Lifted(s));
        }

        System.Collections.IEnumerator Lifted(Makeshift s) { yield return new WaitForSeconds(0.24f); if (s != null && s.Lying) { Mine.Take(s); Sfx(s.Kind.Steel ? "impactPlate_light_000" : s.Kind.Glass ? "impactGlass_light_001" : "impactWood_light_000", 0.4f); } }

        // ---------- Lessons ----------

        /// The boxing gym's lesson: one combination at a time, once you're good enough to use it.
        string LessonBlocked() => (Save.combos & 7) == 7 ? "You know everything they teach here" : FightLevel < NextLesson() ? "Come back at Fighting level " + NextLesson() : null;
        int NextLesson() => (Save.combos & ComboHook) == 0 ? 0 : (Save.combos & ComboCounter) == 0 ? 1 : 3;
        void Lesson()
        {
            string say; if ((Save.combos & ComboHook) == 0) { Save.combos |= ComboHook; say = "One, two, hook: tap, tap, hold. The hook lands almost twice as hard."; } else if ((Save.combos & ComboCounter) == 0) { Save.combos |= ComboCounter; say = "The counter: block a punch, then tap right away."; } else { Save.combos |= ComboBody; say = "Go downstairs: hold, hold, hold. Hook, body, uppercut."; }
            TrainFight(35); Sfx("jingle_skill", 0.6f); Hud.Say(say, Hud.Gold, 6);
        }
    }
}
