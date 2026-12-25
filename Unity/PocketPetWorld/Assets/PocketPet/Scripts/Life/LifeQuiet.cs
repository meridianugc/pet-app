using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The rest of being quiet: silencers on the barrel, a bottle thrown or a whistle to pull one of them away, and
    /// dragging bodies out of sight, into a dumpster or the trunk of your car.
    public partial class Life
    {
        partial class Foe { public bool Out; }          // choked out: no blood on them

        // ---------- Silencers ----------

        static readonly HashSet<string> NoThread = new HashSet<string> { "deagle", "luger", "thompson", "garand", "win94", "mosin" };

        static bool TakesSilencer(int g)
        {
            if (g < 0) return false;
            var gun = Arms.Guns[g];
            return (gun.Type == Arms.Pistol || gun.Type == Arms.Smg || gun.Type == Arms.Rifle || gun.Type == Arms.SniperRifle) && !NoThread.Contains(gun.Key);
        }

        bool Silenced(int g) => g >= 0 && !rangeOn && (Save.silenced.Contains(g) || Save.suppressor && Arms.Guns[g].Sniper) && TakesSilencer(g);

        static int SilencerPrice(int g) => Arms.Guns[g].Type == Arms.Pistol ? 450 : Arms.Guns[g].Type == Arms.Smg ? 650 : Arms.SuppressorPrice;

        /// How far a silenced shot carries: small rounds barely, a rifle a good way.
        static float QuietReach(Arms.Gun gun) => gun.Type == Arms.Pistol ? 20 : gun.Type == Arms.Smg ? 24 : gun.Type == Arms.Rifle ? 32 : 38;

        /// Screwed onto the end of the barrel. The flash and the smoke come out of the far end of it.
        static void FitSilencer(GameObject gun, int g)
        {
            var end = gun.transform.Find("Muzzle"); if (end == null) return;
            int type = Arms.Guns[g].Type; float s = type == Arms.Pistol ? 0.74f : type == Arms.Smg ? 0.8f : 0.92f, wide = type == Arms.Pistol ? 0.78f : 0.88f;
            var can = Arms.SuppressorModel(gun.transform); can.transform.localPosition = end.localPosition + Vector3.forward * 0.118f * s; can.transform.localScale = new Vector3(wide, wide, s);
            var hole = Shapes.Cylinder(can.transform, new Vector3(0, 0, 0.1205f), new Vector3(0.016f, 0.0012f, 0.016f), Shapes.Mat(Shapes.Hex("#050506"), 0.1f), "Hole"); hole.transform.localRotation = Quaternion.Euler(90, 0, 0);
            end.localPosition += Vector3.forward * 0.24f * s;
        }

        /// The button on a gun's page.
        void SilencerButton(RectTransform side, float w, int g, bool vic)
        {
            if (!TakesSilencer(g) || Arms.Guns[g].Sniper && Save.suppressor) return;
            if (Save.silenced.Contains(g)) { CardButton(side, w, "Silencer fitted", false, null, 72); return; }
            int cost = SilencerPrice(g);
            CardButton(side, w, "Fit a silencer · $" + cost, vic ? Save.money + Save.dirty >= cost : CanBuy(Save, cost), () =>
            {
                if (vic) PayMixed(cost); else Spend(cost, "Silencer");
                Save.silenced.Add(g); if (heldGun != null) { Destroy(heldGun); heldGun = null; heldKind = -1; }
                Sfx("jingle_money", 0.5f); PlayClip(Arms.Sound("reload"), 0.4f); OpenGunPage(g, vic);
            }, 72);
        }

        // ---------- A bottle, a whistle ----------

        bool bottleGone = true;

        void PressBottle()
        {
            if (HandsBusy || Swinging || Time.time < bottleReady || dying) return;
            bottleReady = Time.time + 5; throwFrom = Time.time; bottleGone = false; Sfx("knife_swing_c", 0.25f);
        }

        void PressWhistle()
        {
            if (HandsBusy || Swinging || Time.time < whistleReady || dying) return;
            whistleReady = Time.time + 4; whistleFrom = Time.time; StartCoroutine(WhistleSoon());
        }

        System.Collections.IEnumerator WhistleSoon() { yield return new WaitForSeconds(0.22f); Sfx("whistle", 0.6f); Noise(You.transform.position, 18, 1); }

        void ThrowTick()
        {
            if (bottleGone || Time.time < throwFrom + 0.36f) return;
            bottleGone = true;
            var from = LeftHand(You.Look).position; var cam = Rig.Cam.transform; float ground = FightMap.On ? FightMap.Ground : You.transform.position.y;
            // Lands where the crosshair is, or as far as you can throw.
            var to = aimPoint; var flat = Flat(to - from); if (flat.magnitude > 24 || aimPoint == Vector3.zero) { to = from + (flat.sqrMagnitude > 1 ? flat.normalized : Flat(cam.forward).normalized) * 24; to.y = ground; }
            ThrownBottle.Throw(from, to, ground, (at, n) =>
            {
                float near = Mathf.Clamp01(1.05f - Flat(at - You.transform.position).magnitude / 40);
                Sfx("glass_break", 0.8f * near); Bullets.Burst(at, n, Vector3.down, Bullets.Kind.Glass, 1.3f, Shapes.Hex("#4F7A4A")); Noise(at, 22, 2);
            });
        }

        // ---------- Bodies ----------

        class Dumping { public Avatar Who; public Vector3 From, To; public Quaternion Turn; public float T; public bool Trunk; }

        Avatar dragging; Dumping dumping;
        Avatar bodyNear; Vector3? binNear; bool trunkNear;
        Vector3 dragFeet, dragSmear; float dragLong, dragGround; Quaternion dragTurn; Vector3 dragRoot; bool dragBloody; float dragSeen;
        const int TrunkHolds = 2;

        static Vector3 Trunk(Car car) { var b = Catalog.LocalBounds(car.Body, car.Body); return car.Body.TransformPoint(new Vector3(b.center.x, 0, b.min.z - 0.35f)); }

        void PressBody()
        {
            if (dumping != null || grab != null || dying) return;
            if (dragging != null) { DropBody(); return; }
            if (bodyNear != null) PickUp(bodyNear);
        }

        void PickUp(Avatar a)
        {
            var rig = a.GetComponent<Ragdoll>(); if (rig == null) return;
            rig.Rest(); Transform chest = null, hips = null; var feet = Vector3.zero; int n = 0;
            foreach (var t in a.Body.GetComponentsInChildren<Transform>()) { if (t.name == "Torso") chest = t; else if (t.name == "Hips") hips = t; else if (t.name == "Foot.L" || t.name == "Foot.R") { feet += t.position; n++; } }
            if (chest == null || hips == null || n == 0) return;
            LeaveCover(); aimHeld = aimOn = blockHeld = false; crouched = false; You.ResetAll();
            feet /= n; var along = Flat(chest.position - feet); if (along.sqrMagnitude < 0.09f) along = Flat(chest.position - hips.position); if (along.sqrMagnitude < 0.01f) along = Vector3.forward;
            dragging = a; dragGround = a.transform.position.y; dragFeet = new Vector3(feet.x, dragGround, feet.z); dragLong = Mathf.Clamp(along.magnitude, 0.5f, 1.35f);
            var inv = Quaternion.Inverse(Quaternion.LookRotation(along)); dragTurn = inv * a.transform.rotation; dragRoot = inv * (a.transform.position - dragFeet);
            dragBloody = a.GetComponent<BloodPool>() != null; dragSmear = chest.position; dragSeen = Time.time + 1;
            Sfx("body_drag", 0.4f); if (dragBloody) Bloody(0.12f);
        }

        void DropBody(bool lay = true)
        {
            if (dragging == null) return;
            // Lay them flat again.
            if (lay) { var me = You.transform.position; var way = Flat(me + You.transform.forward * 0.55f - dragFeet); if (way.sqrMagnitude < 0.01f) way = You.transform.forward; var flat = Quaternion.LookRotation(way); dragging.transform.SetPositionAndRotation(dragFeet + flat * dragRoot, flat * dragTurn); }
            dragging = null; dragPull = Vector3.zero; if (You.Look != null) WoundPose.On(You.Look).Bend = 0;
        }

        Vector3 dragPull; float dragSound;

        void BodiesTick(float dt, bool show)
        {
            if (dumping != null) { DumpTick(dt); return; }
            var me = You.transform.position; bodyNear = null; binNear = null; trunkNear = false;
            if (dragging != null && (InCar || dying || gunOut && firing && !knifeOut)) DropBody();
            bool free = show && !InCar && grab == null && !Swinging && !foes.Exists(f => f.Active && !f.Calm && (f.Pos - me).sqrMagnitude < 40 * 40);
            if (dragging == null) { if (free) { var c = Corpse.Closest(me, 1.7f); if (c != null) bodyNear = c.GetComponent<Avatar>(); } if (bodyNear == null && Save.trunkBodies == 0) return; }
            foreach (var d in Town.Dumpsters) if (Flat(d - me).sqrMagnitude < 2.7f * 2.7f) { binNear = d; break; }
            if (MyCar != null && !InCar) trunkNear = Flat(Trunk(MyCar) - me).sqrMagnitude < 2.1f * 2.1f && Mathf.Abs(MyCar.Speed) < 0.5f;
            if (dragging == null) return;

            // You walk backward and they come after you, heels on the ground.
            lastShotAt = Mathf.Max(lastShotAt, Time.time - 6);
            // The ground is where they fell. Their own height goes up as they tilt, and reading it back every frame floats them away.
            float ground = dragGround; var hold = me + You.transform.forward * 0.55f; hold.y = ground;
            var pull = Flat(hold - dragFeet); if (pull.sqrMagnitude < 0.01f) pull = You.transform.forward;
            var way = pull.normalized; var feet = hold - way * dragLong; feet.y = ground;
            float moved = Flat(feet - dragFeet).magnitude; if (moved > 1.5f) { DropBody(); return; }
            dragFeet = feet;
            float up = Mathf.Asin(Mathf.Clamp(0.6f / Mathf.Max(0.5f, dragLong), 0, 0.6f)) * Mathf.Rad2Deg;
            var turn = Quaternion.LookRotation(way) * Quaternion.Euler(-up, 0, 0);
            dragging.transform.SetPositionAndRotation(dragFeet + turn * dragRoot, turn * dragTurn);
            You.AimYaw = Quaternion.LookRotation(Flat(dragFeet - me) + Vector3.forward * 1e-4f).eulerAngles.y; GunPose.On(You.Look).Strafe = true;
            WoundPose.On(You.Look).Bend = Mathf.MoveTowards(WoundPose.On(You.Look).Bend, 1.15f, dt * 3);
            if (dragging.TryGetComponent<Corpse>(out var keep)) keep.Stay();
            if (moved > 0.001f)
            {
                if (dragBloody && Flat(hold - dragSmear).magnitude > 0.42f) { if (Flat(hold - dragSmear).magnitude < 3) BloodMarks.Smear((hold + dragSmear) / 2 - way * 0.3f, Flat(hold - dragSmear), 0.5f, 0.6f); dragSmear = hold; }
                if (Time.time > dragSound) { dragSound = Time.time + 1.15f; Sfx("body_drag", 0.32f); Noise(me, 4); }
            }
            if (Time.time > dragSeen) { dragSeen = Time.time + 1.5f; Witnessed(me, 0, true); }
        }

        /// Into the dumpster, into the trunk, or out of the trunk into the dumpster.
        void PressDump()
        {
            if (dumping != null) return;
            if (dragging == null) { if (binNear != null && Save.trunkBodies > 0 && CarBy(binNear.Value)) { Save.trunkBodies = 0; Sfx("impactTin_medium_001", 0.7f); Hud.Say("The trunk is empty.", Hud.Mint, 2); } return; }
            bool trunk = binNear == null; if (trunk && (!trunkNear || Save.trunkBodies >= TrunkHolds)) return;
            var a = dragging; DropBody(false); You.ResetAll();
            var to = trunk ? Trunk(MyCar) + MyCar.transform.forward * 0.75f + Vector3.up * 0.75f : binNear.Value + Vector3.up * 0.7f;
            dumping = new Dumping { Who = a, From = a.transform.position, To = to, Turn = a.transform.rotation, Trunk = trunk };
            You.transform.rotation = Quaternion.LookRotation(Flat(to - You.transform.position) + Vector3.forward * 1e-3f); Noise(You.transform.position, 6);
        }

        bool CarBy(Vector3 p) => MyCar != null && (MyCar.transform.position - p).sqrMagnitude < 12 * 12;

        void DumpTick(float dt)
        {
            var d = dumping; d.T += dt / 1.1f;
            if (d.Who == null || d.T >= 1)
            {
                dumping = null; var pose = WoundPose.On(You.Look); pose.Bend = 0;
                if (d.Who == null) return;
                if (d.Trunk) { Save.trunkBodies++; Hud.Say(Save.trunkBodies >= TrunkHolds ? "The trunk is full." : "In the trunk.", Hud.Mint, 2); } else Hud.Say("Nobody will look in there.", Hud.Mint, 2);
                Sfx(d.Trunk ? "impactPlate_light_000" : "impactTin_medium_001", 0.8f);
                foreach (var f in foes) if (f.Body == d.Who) { Remove(f); foes.Remove(f); return; }
                Destroy(d.Who.gameObject); return;
            }
            float k = Mathf.SmoothStep(0, 1, d.T); var at = Vector3.Lerp(d.From, d.To, k); at.y += Mathf.Sin(k * Mathf.PI) * 0.75f;
            d.Who.transform.SetPositionAndRotation(at, Quaternion.Slerp(d.Turn, d.Turn * Quaternion.Euler(0, 35, 12), k));
            WoundPose.On(You.Look).Bend = Mathf.Sin(k * Mathf.PI) * 0.7f;
        }
    }

    /// A bottle in the air, turning over, and what's left of it.
    public class ThrownBottle : MonoBehaviour
    {
        Vector3 speed, spin; float floor; System.Action<Vector3, Vector3> broke; float age;

        public static void Throw(Vector3 from, Vector3 to, float ground, System.Action<Vector3, Vector3> onBreak)
        {
            var go = new GameObject("Bottle"); go.transform.position = from;
            var glass = Shapes.Mat(Shapes.Hex("#2F5B33"), 0.92f); var t = go.transform;
            Shapes.Cylinder(t, Vector3.zero, new Vector3(0.066f, 0.075f, 0.066f), glass, "Body"); Shapes.Ball(t, new Vector3(0, 0.075f, 0), 0.064f, glass, "Shoulder");
            Shapes.Cylinder(t, new Vector3(0, 0.125f, 0), new Vector3(0.026f, 0.045f, 0.026f), glass, "Neck"); Shapes.Cylinder(t, new Vector3(0, 0.17f, 0), new Vector3(0.032f, 0.008f, 0.032f), glass, "Lip");
            Shapes.Cylinder(t, new Vector3(0, -0.005f, 0), new Vector3(0.0675f, 0.036f, 0.0675f), Shapes.Mat(Shapes.Hex("#D9C79A"), 0.3f), "Label");
            var b = go.AddComponent<ThrownBottle>(); var d = to - from; float far = new Vector3(d.x, 0, d.z).magnitude, time = Mathf.Clamp(far / 13f, 0.35f, 1.7f);
            b.speed = d / time - Physics.gravity * time / 2; b.spin = new Vector3(620, 40, 90); b.floor = ground; b.broke = onBreak;
        }

        void Update()
        {
            float dt = Time.deltaTime; age += dt; if (dt <= 0) return;
            speed += Physics.gravity * dt; var p = transform.position; var step = speed * dt; var n = Vector3.up; bool hit = false; var at = p + step;
            if (age > 0.12f && FightMap.On && FightMap.Ray(p, step.normalized, step.magnitude + 0.05f, out var wall, true, true, null, null)) { hit = true; at = wall.Point; n = wall.Normal; }
            else if (at.y <= floor + 0.04f || age > 4) { hit = true; at.y = floor + 0.03f; }
            if (hit) { broke?.Invoke(at, n); Destroy(gameObject); return; }
            transform.position = at; transform.rotation = Quaternion.Euler(spin * dt) * transform.rotation;
        }
    }
}
