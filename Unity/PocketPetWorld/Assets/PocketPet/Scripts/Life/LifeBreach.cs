using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Getting in: doors in a war zone swing when you walk at them, fly open when you run at them or kick them, and come off
    /// when you blow them. Windows are low walls you go over. And leaning: aim past the edge of a wall and you lean out round it.
    public partial class Life
    {
        class WarDoor
        {
            public Vector3 At, In;                  // the middle of the way through, on the ground, and which way is inside
            public readonly Transform[] Leaf = new Transform[2]; public readonly float[] Turn = new float[2];
            public FightMap.Box Box; public bool Open, Gone; public float Want, Fast; public Transform Charge; public float Fuse = -1, Beep;
        }
        class WarWindow { public Vector3 At, Out; public FightMap.Box Box; }

        readonly List<WarDoor> warDoors = new List<WarDoor>(); readonly List<WarWindow> warWindows = new List<WarWindow>(); Transform warLoose;
        readonly List<(Transform t, Vector3 speed, Vector3 spin)> flung = new List<(Transform, Vector3, Vector3)>();
        Image breachKickImg, chargeImg, climbImg; WarDoor doorBy; WarWindow windowBy; float breachScan, breachKickAt = -9; int chargesLeft;

        /// Doors and windows in the open houses of Karsa. The wall windows are part of the place's walls (WorkplaceKarsa).
        void KarsaOpenings()
        {
            warLoose = new GameObject("Doors and windows").transform; warLoose.SetParent(karsa.transform, false); warLoose.position = Vector3.zero; warDoors.Clear(); warWindows.Clear(); flung.Clear(); FightMap.Leaves.Clear(); FightMap.Sills.Clear(); chargesLeft = 3;
            foreach (var (x, z, metal) in Workplace.KarsaDoors)
            {
                var d = new WarDoor { At = K(x, z), In = x > 40 ? Vector3.right : Vector3.left }; d.Box = new FightMap.Box { R = new Rect(d.At.x - 0.05f, d.At.z - 1.15f, 0.1f, 2.3f), Top = 2.66f };
                for (int i = 0; i < 2; i++) { d.Leaf[i] = WarProps.Put(metal ? "doorsheet" : "doorwood", warLoose); d.Leaf[i].position = d.At + Vector3.forward * (i == 0 ? -1.145f : 1.145f); }
                HangDoor(d); warDoors.Add(d); FightMap.Leaves.Add(d.Box);
            }
            foreach (var (x, z) in Workplace.KarsaWindows)
            {
                var w = new WarWindow { At = K(x, z), Out = x > 40 ? Vector3.left : Vector3.right }; w.Box = new FightMap.Box { R = new Rect(w.At.x - 0.2f, w.At.z - 1.15f, 0.4f, 2.3f), Top = 0.92f };
                var t = WarProps.Put("sill", warLoose); t.SetPositionAndRotation(w.At, Quaternion.Euler(0, x > 40 ? 90 : -90, 0)); warWindows.Add(w); FightMap.Sills.Add(w.Box);
            }
            UpsStand();
        }

        /// The street as it was before you came: every door shut and on its hinges.
        void ShutOpenings()
        {
            flung.Clear(); chargesLeft = RoleIs(Breacher) ? 6 : 3; leanTo = 0;
            foreach (var d in warDoors)
            {
                if (d.Charge != null) Destroy(d.Charge.gameObject); d.Charge = null; d.Fuse = -1; d.Turn[0] = d.Turn[1] = d.Want = 0; d.Open = d.Gone = false;
                for (int i = 0; i < 2; i++) if (d.Leaf[i] != null) d.Leaf[i].position = d.At + Vector3.forward * (i == 0 ? -1.145f : 1.145f);
                HangDoor(d); if (!FightMap.Leaves.Contains(d.Box)) FightMap.Leaves.Add(d.Box);
            }
        }

        void NoOpenings() { warDoors.Clear(); warWindows.Clear(); flung.Clear(); FightMap.Leaves.Clear(); FightMap.Sills.Clear(); FightMap.Exact = null; FightMap.ExactTops = null; doorBy = null; windowBy = null; leanNow = 0; Rig.LeanBy = 0; WarProps.Free(); }

        static void HangDoor(WarDoor d)
        {
            for (int i = 0; i < 2; i++)
            {
                if (d.Leaf[i] == null) continue; float a = d.Turn[i] * Mathf.Deg2Rad; var way = (i == 0 ? Vector3.forward : Vector3.back) * Mathf.Cos(a) + d.In * Mathf.Sin(a);
                d.Leaf[i].rotation = Quaternion.Euler(0, -Mathf.Atan2(way.z, way.x) * Mathf.Rad2Deg, 0);
            }
        }

        void OpenDoor(WarDoor d, bool hard, Vector3 from, bool yours)
        {
            if (d.Open) return; d.Open = true; FightMap.Leaves.Remove(d.Box); bool inward = Vector3.Dot(d.At - from, d.In) >= 0; d.Want = (hard ? 108 : 84) * (inward ? 1 : -1); d.Fast = hard ? 760 : 150;
            float loud = Mathf.Clamp01(1.15f - Flat(d.At - You.transform.position).magnitude / 40);
            if (!hard) { Sfx("door_creak", 0.5f * loud); return; }
            Sfx("impactWood_light_000", loud); Sfx("impactPlate_heavy_001", 0.7f * loud); Bullets.Burst(d.At + Vector3.up * 1.1f, inward ? d.In : -d.In, inward ? d.In : -d.In, Bullets.Kind.Stone, 1.6f);
            if (yours) { Rig.KickBy(1.6f, Random.Range(-0.6f, 0.6f)); Haptics.Hit(0.8f); }
            // Whoever was waiting behind it needs a moment.
            if (yours) foreach (var f in foes) if (f.Active && f.Team == 2 && Vector3.Dot(Flat(f.Pos - d.At), inward ? d.In : -d.In) > 0 && Flat(f.Pos - d.At).magnitude < 6.5f) { f.NextShot = Mathf.Max(f.NextShot, Time.time + Random.Range(1.1f, 1.8f) * (RoleIs(Breacher) ? 1.8f : 1)); f.Pinned = Time.time; }
        }

        void KickWarDoor()
        {
            var d = doorBy; if (d == null || d.Open || Plating || dying) return; breachKickAt = Time.time; You.ResetAll();
            var way = Flat(d.At - You.transform.position).normalized; You.transform.rotation = Quaternion.LookRotation(way); if (Mathf.Abs(Mathf.DeltaAngle(Rig.Yaw, You.transform.eulerAngles.y)) > 50) Rig.Yaw = You.transform.eulerAngles.y;
            StartCoroutine(Boot(d, You.transform.position));
        }
        IEnumerator Boot(WarDoor d, Vector3 from) { yield return new WaitForSeconds(0.2f); if (d.Leaf[0] != null || d.Leaf[1] != null) OpenDoor(d, true, from, true); }

        void PlaceCharge()
        {
            var d = doorBy; if (d == null || d.Open || d.Fuse > 0 || chargesLeft <= 0) return; chargesLeft--; d.Fuse = 2.6f; d.Beep = 0; bool inward = Vector3.Dot(d.At - You.transform.position, d.In) >= 0;
            d.Charge = WarProps.Put("charge", d.Leaf[0]); d.Charge.localPosition = new Vector3(0.98f, 1.25f, 0); var side = d.Leaf[0].InverseTransformDirection(inward ? -d.In : d.In); d.Charge.localPosition += side * 0.05f; d.Charge.localRotation = side.z < 0 ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
            Sfx("impactSoft_medium_000", 0.5f); Radio("Boone", "Charge set! Get back!", 1.8f);
        }

        /// Off its hinges, and not much left standing behind it.
        void BlowDoor(WarDoor d)
        {
            bool inward = Vector3.Dot(d.At - You.transform.position, d.In) >= 0; var way = inward ? d.In : -d.In; d.Open = d.Gone = true; FightMap.Leaves.Remove(d.Box); if (d.Charge != null) Destroy(d.Charge.gameObject);
            Blow(d.At + Vector3.up * 1.2f + way * 0.5f, 4.6f, 130, true, 0.8f); WarLight.Flash(d.At + Vector3.up, 16, 16, 0.16f);
            for (int i = 0; i < 2; i++) flung.Add((d.Leaf[i], way * Random.Range(5f, 8f) + Vector3.up * Random.Range(1.5f, 3.5f), new Vector3(Random.Range(-260, 260), Random.Range(-300, 300), Random.Range(-200, 200))));
            foreach (var f in foes) if (f.Active && f.Team == 2 && Flat(f.Pos - d.At).magnitude < 9) { f.NextShot = Mathf.Max(f.NextShot, Time.time + Random.Range(2f, 3.2f)); f.Pinned = Time.time; }
        }

        void ClimbWindow()
        {
            var w = windowBy; if (w == null || vaultAt >= 0 || rollLeft > 0 || HandsBusy || Plating || dying || Sliding) return;
            float side = Mathf.Sign(Vector3.Dot(You.transform.position - w.At, w.Out)); var o = w.Out * side; var p = You.transform.position; float y = p.y;
            cover = new FightMap.Face { A = w.At - Vector3.forward, B = w.At + Vector3.forward, Out = o, Top = w.Box.Top, Deep = 0.4f, Box = w.Box };
            var to = new Vector3(w.At.x, y, Mathf.Clamp(p.z, w.At.z - 0.6f, w.At.z + 0.6f)) - o * 0.85f; if (!StandOk(to)) return;
            You.ResetAll(); ClimbOver(); vaultTo = to; Sfx("impactGlass_light_001", 0.35f);
        }

        void BreachTick(float dt, bool show)
        {
            LadderButton(show);
            if (warDoors.Count == 0 && warWindows.Count == 0) { if (breachKickImg != null) { Show(breachKickImg, false); Show(chargeImg, false); Show(climbImg, false); } return; }
            var me = You.transform.position;
            foreach (var d in warDoors)
            {
                if (d.Fuse > 0)
                {
                    d.Fuse -= dt; if ((d.Beep -= dt) <= 0) { d.Beep = d.Fuse > 1 ? 0.4f : 0.16f; Sfx("ui_click_002", 0.7f); }
                    if (d.Fuse <= 0) { BlowDoor(d); break; }
                }
                if (!d.Open)
                {
                    bool At(Vector3 p, float r) => Mathf.Abs(p.x - d.At.x) < r && Mathf.Abs(p.z - d.At.z) < 1.1f;
                    if (At(me, You.Run && You.Moving || Sliding ? 1.25f : 0.95f) && You.Moving && Vector3.Dot(You.Heading, Flat(d.At - me)) > 0) OpenDoor(d, You.Run || Sliding, me, true);
                    else foreach (var f in foes) if (f.Active && At(f.Pos, 1.1f)) { OpenDoor(d, true, f.Pos, false); break; }
                    if (!d.Open) foreach (var a in Mates) if (a.Active && At(a.Pos, 1.1f)) { OpenDoor(d, false, a.Pos, false); break; }
                }
                else if (!d.Gone && !Mathf.Approximately(d.Turn[0], d.Want))
                {
                    d.Turn[0] = d.Turn[1] = Mathf.MoveTowards(d.Turn[0], d.Want, d.Fast * dt); HangDoor(d);
                    if (d.Fast > 300 && Mathf.Approximately(d.Turn[0], d.Want)) { d.Want *= 0.86f; d.Fast = 60; }      // off the wall behind it, and still
                }
            }
            for (int i = flung.Count - 1; i >= 0; i--)
            {
                var (t, v, s) = flung[i]; if (t == null) { flung.RemoveAt(i); continue; } v += Physics.gravity * dt; var p = t.position + v * dt; float floor = me.y + 0.06f; t.rotation = Quaternion.Euler(s * dt) * t.rotation;
                if (p.y < floor && v.y < 0) { p.y = floor; t.position = p; t.rotation = Quaternion.Euler(90, t.eulerAngles.y, 0); Sfx("impactWood_light_000", 0.6f); flung.RemoveAt(i); continue; }
                t.position = p; flung[i] = (t, v, s);
            }
            if ((breachScan -= dt) <= 0)
            {
                breachScan = 0.12f; doorBy = null; windowBy = null; var look = Quaternion.Euler(0, Rig.Yaw, 0) * Vector3.forward;
                bool Facing(Vector3 at, float far) { var to = Flat(at - me); return to.magnitude < far && Vector3.Dot(look, to.normalized) > 0.35f; }
                foreach (var d in warDoors) if (!d.Open && Mathf.Abs(d.At.z - me.z) < 1.5f && Facing(d.At, 3)) doorBy = d;
                foreach (var w in warWindows) if (Mathf.Abs(w.At.z - me.z) < 1.05f && Mathf.Abs(w.At.x - me.x) < 1.7f && Facing(w.At, 2.2f)) windowBy = w;
            }
            // Sprinting at a window takes you straight over it.
            if (windowBy != null && You.Run && You.Moving && !Sliding && Mathf.Abs(windowBy.At.x - me.x) < 1.05f && Vector3.Dot(You.Heading, Flat(windowBy.At - me).normalized) > 0.75f) ClimbWindow();
            bool hud = show && gunOut && !inCover && vaultAt < 0;
            if (breachKickImg == null)
            {
                if (!hud || doorBy == null && windowBy == null) return;
                Hud.RoundButton(gunUi, "boot", HudReady, Hud.Ink, 100, KickWarDoor, out breachKickImg); AtCorner(breachKickImg, 505, 335, 50); Hud.AddCaption(breachKickImg.transform, "Kick");
                Hud.RoundButton(gunUi, "charge", HudReady, Hud.Ink, 92, PlaceCharge, out chargeImg); AtCorner(chargeImg, 615, 335, 46); Hud.AddCaption(chargeImg.transform, "Blow it");
                Hud.RoundButton(gunUi, "window", HudReady, Hud.Ink, 100, ClimbWindow, out climbImg); AtCorner(climbImg, 505, 335, 50); Hud.AddCaption(climbImg.transform, "Climb in");
            }
            Show(breachKickImg, hud && doorBy != null && doorBy.Fuse <= 0); Show(chargeImg, hud && doorBy != null && doorBy.Fuse <= 0 && chargesLeft > 0); Show(climbImg, hud && doorBy == null && windowBy != null);
        }

        // ---------- Leaning ----------

        const float LeanFar = 0.44f;
        float leanNow, leanTo;
        /// How far your head is out to the side, for eyes and bullets.
        Vector3 LeanOff => Mathf.Abs(leanNow) < 0.02f ? Vector3.zero : Quaternion.Euler(0, Rig.Yaw, 0) * Vector3.right * (leanNow * LeanFar);

        /// Aim with a wall right in front of you and open air just past its edge: you lean out round it, and back when you stop.
        void LeanTick(float dt)
        {
            float want = 0;
            if (Aiming && !inCover && FightMap.On && !InCar && !You.Run && !(You.Moving && You.Pace > 2.2f))
            {
                var look = Quaternion.Euler(0, Rig.Yaw, 0); Vector3 way = look * Vector3.forward, right = look * Vector3.right; var eye = You.transform.position; eye.y = FightMap.Ground + 1.5f - crouchNow * 0.5f;
                bool Shut(Vector3 p, float far) => FightMap.Ray(p, way, far, out _, false, false);
                if (Shut(eye, 1.9f))
                {
                    bool Free(float s) => !Shut(eye + right * (s * LeanFar), 7) && !FightMap.Ray(eye, right * s, LeanFar + 0.12f, out _, false, false);
                    if (leanTo != 0 && Free(leanTo)) want = leanTo; else if (Free(1)) want = 1; else if (Free(-1)) want = -1;
                }
            }
            leanTo = want; leanNow = Mathf.MoveTowards(leanNow, want, dt * 5.5f); Rig.LeanBy = leanNow * LeanFar; GunPose.On(You.Look).Lean = leanNow * 24;
            if (want != 0 && !inCover) Rig.Side = want; else if (!inCover && leanNow == 0 && Rig.Gun) Rig.Side = 1;
        }
    }
}
