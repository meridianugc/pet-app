using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Sorvin, in winter: a town with a line of trenches on either side of the fields behind it. Your own company works here, for
    /// whoever's left in the town, against Corvus and the army that pays Corvus. This is what the place has of its own: people who
    /// fight from the slope of a trench, shells that come all day, fires in drums, and the way in when you're by yourself.
    /// The jobs are in LifeFrontJobs.cs and the company in LifeCompany.cs.
    public partial class Life
    {
        const int JobBread = 25, JobTower = 26, JobLine = 27, JobBuzz = 28, JobCross = 29, JobBigGuns = 30;
        internal bool CompanyOpen => Save.company > 0 && !Save.companySold;
        internal int FrontCount { get { int n = 0; for (int k = JobBread; k <= JobBigGuns; k++) if (TourDid(k)) n++; return n; } }

        static Vector2[] FrontFires(int k) => k == JobBread ? new[] { new Vector2(186, 92), new Vector2(176, 60), new Vector2(100, 46), new Vector2(66, 47) } : k == JobLine ? new[] { new Vector2(160, 199), new Vector2(188, 268), new Vector2(246, 300), new Vector2(130, 306) } : k == JobBigGuns ? new[] { new Vector2(12, 128), new Vector2(262, 322), new Vector2(284, 324), new Vector2(300, 326) } : new[] { new Vector2(186, 90), new Vector2(97, 170), new Vector2(186, 30), new Vector2(230, 182) };

        void FrontOpenings()
        {
            warLoose = new GameObject("Loose things").transform; warLoose.SetParent(karsa.transform, false); warLoose.position = Vector3.zero; warDoors.Clear(); warWindows.Clear(); flung.Clear(); FightMap.Leaves.Clear(); FightMap.Sills.Clear(); chargesLeft = 3; bridgeGone = false;
            // The queue for bread keeps one of these going all day, and the checkpoint the other.
            foreach (var p in new[] { new Vector2(188.4f, 100.6f), new Vector2(173.6f, 31) }) { var at = CityStandAt(p.x, p.y, 4); var d = WarProps.Put("firedrum", warLoose); d.position = at; Flames.Burn(at + Vector3.up * 0.86f, 0.2f, 99999, false, d); }
            Flames.Burn(CT(268, 330) + Vector3.up * 0.4f, 1.5f, 99999, true, warLoose);
        }

        // ---------- Low ground ----------

        /// Halfway up the slope of a trench, where your eyes are over the bags and nothing else is. South: the side that looks at the town.
        Vector3 OnTheStep(float x, bool theirs)
        {
            float from = theirs ? 276 : 214, to = theirs ? 287 : 203, step = theirs ? 0.12f : -0.12f; for (float z = from; theirs ? z < to : z > to; z += step) { var p = CT(x, z); if (WarCity.Low(p, out float y) && y < -0.72f && karsa.Grid.Stand(p, 0.3f)) return p; } return CityStandAt(x, theirs ? 285 : 205, 6);
        }
        /// Men along a stretch of a trench, up on the step and looking over it.
        List<Foe> Dug(float x0, float x1, int n, bool calm = false)
        {
            var l = new List<Foe>(); for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(x0, x1, (i + Random.Range(0.25f, 0.75f)) / n); var at = OnTheStep(x, true); if (l.Exists(o => Flat(o.Pos - at).sqrMagnitude < 5)) continue; var f = Talon(at, true, 62); f.Body.transform.rotation = Quaternion.Euler(0, 180 + Random.Range(-14f, 14f), 0); f.NextShot = Time.time + Random.Range(1.5f, 4); if (calm) { MakeCalm(f, CT(x, 250)); f.Body.transform.rotation = Quaternion.Euler(0, 180 + Random.Range(-40f, 40f), 0); f.Story = true; } l.Add(f);
            }
            return l;
        }
        /// And men down on the floor of it, going about it.
        void BelowUs(Rect r, int n, bool calm) { foreach (var f in PutFoes(r, n, 62)) { if (calm) { MakeCalm(f, f.Pos + Vector3.back * 3); f.Story = true; } else f.NextShot = Time.time + Random.Range(1f, 3); } }

        // ---------- Shells ----------

        float frontShell, frontSaid;
        /// They fire at the town all day, not at you: near enough to walk quicker, never on top of somebody who keeps moving.
        void FrontShells(float dt, Vector3 me, float least, float most, float near = 11, float far = 30, float dmg = 60)
        {
            if (Time.time < frontShell) return; frontShell = Time.time + Random.Range(least, most);
            for (int i = 0; i < 30; i++) { var o = Random.insideUnitCircle.normalized * Random.Range(near, far); var at = me + new Vector3(o.x, 0, o.y); if (!WalkableHere(at) || escorts.Exists(e => e.B != null && Flat(e.B.transform.position - at).magnitude < 7.5f) || UnderRoof(at)) continue; StartCoroutine(TheirShell(at, dmg)); return; }
        }
        /// Inside a house: the roof takes it.
        /// Snow stops at the roof: whatever drifts in under one is gone, and through the window you still see it fall.
        static ParticleSystem.Particle[] flakes; readonly List<Rect> roofsNear = new List<Rect>();
        void KeepSnowOut()
        {
            var o = CT(0, 0); var c = karsaDust.transform.position - o; roofsNear.Clear(); foreach (var r in FrontRoofs) if (c.x > r.xMin - 13 && c.x < r.xMax + 13 && c.z > r.yMin - 13 && c.z < r.yMax + 13) roofsNear.Add(r); if (roofsNear.Count == 0) return;
            flakes ??= new ParticleSystem.Particle[900]; int n = karsaDust.GetParticles(flakes); bool any = false; bool world = karsaDust.main.simulationSpace == ParticleSystemSimulationSpace.World;
            for (int i = 0; i < n; i++) { var p = (world ? flakes[i].position : karsaDust.transform.TransformPoint(flakes[i].position)) - o; foreach (var r in roofsNear) if (p.y < 5 && r.Contains(new Vector2(p.x, p.z))) { flakes[i].remainingLifetime = -1; any = true; break; } }
            if (any) karsaDust.SetParticles(flakes, n);
        }
        bool UnderRoof(Vector3 p) { var o = CT(0, 0); float x = p.x - o.x, z = p.z - o.z; foreach (var r in FrontRoofs) if (r.Contains(new Vector2(x, z))) return true; return false; }
        static readonly Rect[] FrontRoofs = { new Rect(198, 62, 46, 12), new Rect(222, 132, 12, 38), new Rect(118, 62, 48, 12), new Rect(262, 66, 12, 44), new Rect(118, 92, 28, 12), new Rect(100, 90, 12, 18), new Rect(64, 32, 24, 11), new Rect(54, 142, 24, 16), new Rect(94, 146, 16, 14), new Rect(76, 82, 16, 30), new Rect(286, 72, 10, 8), new Rect(304, 74, 9, 9), new Rect(304, 96, 11, 8), new Rect(286, 134, 10, 9), new Rect(258, 136, 10, 8), new Rect(286, 158, 10, 8), new Rect(304, 154, 9, 9), new Rect(196, 160, 10, 8), new Rect(128, 156, 9, 8), new Rect(26, 34, 10, 8), new Rect(40, 72, 9, 8), new Rect(300, 34, 9, 8), new Rect(318, 32, 10, 9), new Rect(268, 32, 9, 9), new Rect(262, 312, 13, 9), new Rect(150, 318, 10, 9), new Rect(100, 326, 9, 8) };

        // ---------- By yourself ----------

        /// Where somebody would hide money in a town like this.
        static readonly string[] FrontStash = { "hall", "class_", "nave", "village", "elev_yard", "farm", "cellar", "back", "wood", "h1", "h4" };
        int aloneZone;
        /// For whoever brings you to the last checkpoint by another way (the night train does): you, nobody else, and the town in front of you.
        public bool AloneAtTheFront(bool night = false)
        {
            if (contractBusy || Deployed) return false; aloneZone = 3; GoAlone(false, night); return contractBusy;
        }
        internal bool FrontKnown => Save.homeComing == 2 || Save.company > 0;

        void PutFrontStashes(Vector3 start)
        {
            var l = new List<string>(FrontStash); for (int i = l.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (l[i], l[j]) = (l[j], l[i]); }
            foreach (var n in l)
            {
                if (stashes.Count >= 3) break; var p = TourPlace(n).at; var at = CityStand(new Vector2(p.x, p.z), 6); if (!karsa.Grid.Stand(at, 0.4f) || stashes.Exists(s => Flat(s.T.position - at).magnitude < 60) || (at - start).magnitude < 50) continue; if (karsa.Grid.FindPath(HouseGrid.ToCell(at), HouseGrid.ToCell(start)).Count < 5) continue;
                var t = WarProps.Put("crate", tourLoose); t.SetPositionAndRotation(at + Vector3.up * SandFeet.Ground(at), Quaternion.Euler(0, Random.value * 360, 0)); stashes.Add(new Stash { T = t, Cash = Random.Range(40, 110) * 100 });
            }
        }
    }
}
