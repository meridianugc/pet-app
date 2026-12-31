using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Month three: Port Selka. A gate, a container yard you can get lost in, a ship, two sheds, a refinery and a wall out into the
    /// sea with a light on the end. This is what the place has of its own: the water, Corvus in gray, the tanks, and what month
    /// it is. The jobs are in LifePortJobs.cs and the battle for it in LifePortBattle.cs.
    public partial class Life
    {
        const int JobPics = 16, JobShip = 17, JobValves = 18, JobFuel = 19, JobStroud = 20, JobLast = 21, JobGate = 22, JobPumps = 23, JobMole = 24;
        internal int PortCount { get { int n = 0; for (int k = MonthTwoJobs; k < JobGate; k++) if (TourDid(k)) n++; return n; } }
        internal bool PortTried(int part) => (Save.portTried & 1 << part) != 0;
        void MonthThree() { if (Save.tourThree > 0 || !Save.passMonth) return; Save.tourThree = Save.tourDay + 1; if (!Shooting) Save.Write(); }

        /// One after the other with a second to pick from, and then the three parts of the battle: each of them once, won or lost.
        bool PortOpen(int k)
        {
            if (Save.tourThree == 0) return false; if (k >= JobGate) { int part = k - JobGate; return !PortTried(part) && PortCount == JobGate - MonthTwoJobs && (part == 0 || PortTried(part - 1)); }
            if (TourDid(k)) return true; int open = 0; for (int i = MonthTwoJobs; i < k; i++) if (!TourDid(i)) open++; return open <= 1 && (k == JobPics || PortCount > 0);
        }

        static Vector2[] PortFires(int k) => k == JobMole ? new[] { new Vector2(109, 122), new Vector2(116, 232), new Vector2(84, 308.6f), new Vector2(47, 308.6f) } : k == JobPics ? new[] { new Vector2(118, 252), new Vector2(150, 286), new Vector2(131, 219), new Vector2(206, 34) } : new[] { new Vector2(109, 104), new Vector2(116, 150), new Vector2(110, 198), new Vector2(122, 226) };

        // ---------- The sea ----------

        Transform portSea;
        void PortOpenings()
        {
            warLoose = new GameObject("Loose things").transform; warLoose.SetParent(karsa.transform, false); warLoose.position = Vector3.zero; warDoors.Clear(); warWindows.Clear(); flung.Clear(); FightMap.Leaves.Clear(); FightMap.Sills.Clear(); chargesLeft = 3; bridgeGone = false;
            // Off the quay to where you can't see any further.
            var o = CT(0, 0); var a = o + new Vector3(-1400, -1.7f, -1000); var b = o + new Vector3(99.4f, -1.7f, 1400); const int n = 12; var v = new Vector3[(n + 1) * (n + 1)]; var up = new Vector3[v.Length]; var t = new int[n * n * 6];
            for (int i = 0; i <= n; i++) for (int j = 0; j <= n; j++) { v[i * (n + 1) + j] = new Vector3(Mathf.Lerp(a.x, b.x, (float)i / n), a.y, Mathf.Lerp(a.z, b.z, (float)j / n)); up[i * (n + 1) + j] = Vector3.up; }
            for (int i = 0, k = 0; i < n; i++) for (int j = 0; j < n; j++) { int q = i * (n + 1) + j; t[k++] = q; t[k++] = q + 1; t[k++] = q + n + 2; t[k++] = q; t[k++] = q + n + 2; t[k++] = q + n + 1; }
            var m = new Mesh { name = "Sea", vertices = v, normals = up, triangles = t }; m.RecalculateBounds(); portSea = new GameObject("The sea").transform; portSea.SetParent(karsa.transform, false); portSea.position = Vector3.zero; portSea.gameObject.AddComponent<MeshFilter>().sharedMesh = m; var r = portSea.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = PocketPet.Surf.Water("#23576A", 0.3f, 2.5f); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (TourDid(JobShip)) Flames.Burn(CT(91, 153) + Vector3.up * 3.6f, 1.4f, 99999, true, warLoose);
        }

        // ---------- Corvus ----------

        /// How many of the people against you wear gray: none until they change sides, then most of them.
        float corvusPart;
        Foe Corvus(Vector3 at, bool posted, float hp)
        {
            var f = SpawnFoe(2, at, GunKey(Random.value < 0.82f ? "m4a1" : "m60"), hp + 12, true, 113, 113, "Corvus"); f.Posted = posted; f.Post = at; ArmyKit.Hat(f.Body, ArmyKit.Swat); Vests.Wear(f.Body, 2, "#2A2D31"); return f;
        }
        Escort InGray(string name, string model, int skin, float x, float z) { var e = NewEscort(name, model, skin, 1, 113, 113, x, z); Vests.Wear(e.B, 2, "#2A2D31"); if (name != "Captain Stroud") ArmyKit.Hat(e.B, ArmyKit.Swat); escorts.Add(e); return e; }

        /// Men up on the containers and the ship, from the list of high places, only where you say.
        void HighUp(Vector3 about, int n, float far, System.Predicate<Vector3> only) { highOnly = only; RidgeUp(about, n, 6, far, false); highOnly = null; }
        System.Predicate<Vector3> highOnly;
        bool OnTheShip(Vector3 p) { var o = CT(0, 0); return p.x - o.x < 99.5f && p.x - o.x > 78 && p.z - o.z > 88 && p.z - o.z < 224; }

        /// Everything after the first so many things put in the way, gone again.
        void BlocksGone(int from) { for (int i = bags.Count - 1; i >= from; i--) { FightMap.Sills.Remove(bags[i].box); foreach (var c in bags[i].cells) { karsa.Grid.Block(c, false); karsa.Dry?.Block(c, false); } bags.RemoveAt(i); } }

        // ---------- Two tanks ----------

        class PushTank { public Rig3 R; public float S, V, Hp = 100, Next, Gun; public bool Dead; }
        PushTank ourTank, theirTank;
        PushTank TankComes(string kind, int side, float s, bool north)
        {
            var (at, way) = RoadAt(s); var r = SpawnRig(kind, side, at, Quaternion.LookRotation(north ? way : -way).eulerAngles.y); armor.Remove(r); return new PushTank { R = r, S = s, Next = Time.time + 5 };
        }
        void TankDrive(PushTank t, float top, float dt, bool north)
        {
            t.V = Mathf.MoveTowards(t.V, top, dt * 2.4f); t.S += t.V * dt * (north ? 1 : -1); var (at, way) = RoadAt(t.S); if (!north) way = -way; t.R.Root.position = at; t.R.Speed = t.V; t.R.Yaw = Mathf.LerpAngle(t.R.Yaw, Quaternion.LookRotation(way).eulerAngles.y, dt * 1.8f); t.R.Root.rotation = Quaternion.Euler(0, t.R.Yaw, 0);
        }
        /// One round out of the big gun: the flash and the streak from the tank, and a real blast where it lands.
        void TankFires(PushTank t, Vector3 aim, float reach, float dmg) { FireCannon(t.R, null, aim); Blow(aim, reach, dmg, false, 1.5f); WarLight.Flash(aim + Vector3.up * 1.6f, 34, 28, 0.2f); }
        void TankDies(PushTank t) { if (t.Dead) return; t.Dead = true; t.V = 0; var p = t.R.Pos; Blow(p + Vector3.up, 7, 120, false, 2.6f); WarLight.Flash(p + Vector3.up * 3, 60, 44, 0.35f); Flames.Burn(p + Vector3.up * 1.9f, 1.4f, 9999, false, t.R.Root); if (t.R.Turret != null) t.R.Turret.localRotation *= Quaternion.Euler(-9, 24, 7); }
        void TankGone(ref PushTank t) { if (t != null && t.R.Root != null) Destroy(t.R.Root.gameObject); t = null; }

        // ---------- Everything a job there put down ----------

        void PortClear()
        {
            corvusPart = 0; highOnly = null; pics.Clear(); TankGone(ref ourTank); TankGone(ref theirTank); fuelBlock = null; hale = null; haleBoat = null; portBurn.Clear(); strouds.Clear();
        }
    }
}
