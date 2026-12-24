using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Armor (Army part 3). Tank drivers and tank gunners ship out to Saltwell too, in the
    /// M9 Bulwark. Drivers steer with the stick while Sgt. Vance on the gun picks off infantry;
    /// gunners ride while Cpl. Diaz drives the route and you run the turret. Either way the turret
    /// follows the camera: swipe to look, tap FIRE for the main gun, hold MG for the coax.
    /// The Ram armored trucks run convoys with a gunner up top. Red Talon field gun pickups
    /// ("technicals") and two old tanks. Everything that blows up stays on the map as a wreck.
    public partial class Life
    {
        class Rig3
        {
            public string Kind;            // tank, talontank, ram, technical
            public int Side;               // 0 us, 1 Red Talon
            public Transform Root, Turret, Gun, Model;
            public float Hp, MaxHp, Yaw, Speed, TurretYaw, NextShot, NextMg, Burned = -1, Bob;
            public List<Vector3> Path; public int PathAt; public bool Loop, Stop;
            public bool Dead => Hp <= 0;
            public Vector3 Pos => Root.position;
            public TrailRenderer Wake; public float Spot; public Vector3 Goal;   // ships: wake, how alert, last known enemy spot
            public float Half => ShipHalf(Kind) > 0 ? ShipHalf(Kind) : Kind == "tank" || Kind == "talontank" ? 1.8f : Kind == "ram" ? 1.35f : Kind == "heli" ? 1.4f : 1.0f;
            public float Len => ShipLen(Kind) > 0 ? ShipLen(Kind) : Kind == "tank" ? 3.9f : Kind == "talontank" ? 3.4f : Kind == "ram" ? 3.1f : Kind == "heli" ? 6.8f : 2.7f;
        }

        readonly List<Rig3> armor = new List<Rig3>();
        Rig3 myTank;
        public bool InTank => myTank != null && Deployed;
        bool tankDriver => Save.armyRoute != "tankgunner";
        float cannonReadyAt, mgHeld, tankHurtAt = -99;
        RectTransform tankUi; Image cannonImg, hullBar; Text cannonText, hullText;
        bool mgDown;
        readonly List<GameObject> armorProps = new List<GameObject>();

        // ---------- Vehicles ----------

        Rig3 SpawnRig(string kind, int side, Vector3 at, float yaw)
        {
            var map = deployMap;
            var root = new GameObject(kind).transform;
            root.SetParent(map.transform, false);
            root.position = at; root.rotation = Quaternion.Euler(0, yaw, 0);
            var r = new Rig3 { Kind = kind, Side = side, Root = root, Yaw = yaw };
            r.MaxHp = r.Hp = kind == "tank" ? 1500 : kind == "talontank" ? 900 : kind == "ram" ? 700 : 260;
            var prefab = Catalog.Find("bl-" + kind);
            if (prefab != null)
            {
                var m = Object.Instantiate(prefab, root, false);
                m.name = "Model";
                BlenderCar.Dress(m, kind == "tank" || kind == "ram" ? Shapes.Hex(map.Theme == 1 ? "#C9CCC6" : map.Theme == 2 ? "#56663F" : "#B49A6C") : (Color?)null);
                // Built in meters; if the import came in at another scale, fit the hull to its real length.
                var body = m.transform.Find("Body");
                if (body != null)
                {
                    var b = Catalog.LocalBounds(root, body);
                    float want = r.Len * 2;
                    if (b.size.z > 0.01f && Mathf.Abs(b.size.z / want - 1) > 0.3f) m.transform.localScale *= want / b.size.z;
                }
                r.Model = m.transform;
                r.Turret = m.transform.Find("Turret");
                r.Gun = m.transform.Find("Gun");
                if (r.Gun != null && r.Turret != null) r.Gun.SetParent(r.Turret, true);
                foreach (var rd in m.GetComponentsInChildren<Renderer>()) rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            armor.Add(r);
            return r;
        }

        void ClearArmor()
        {
            foreach (var r in armor) if (r.Root != null) Destroy(r.Root.gameObject);
            armor.Clear();
            myTank = null;
            foreach (var g in armorProps) if (g != null) Destroy(g);
            armorProps.Clear();
        }

        /// Can a vehicle sit here? Its four corners and nose all have to be on open ground.
        bool RigFits(Rig3 r, Vector3 at, float yaw)
        {
            var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var s = Vector3.Cross(Vector3.up, f);
            foreach (var p in new[] { at + f * r.Len * 0.9f, at + f * r.Len * 0.8f + s * r.Half * 0.85f, at + f * r.Len * 0.8f - s * r.Half * 0.85f, at - f * r.Len * 0.85f + s * r.Half * 0.85f, at - f * r.Len * 0.85f - s * r.Half * 0.85f })
                if (!deployMap.Grid.Walkable(HouseGrid.ToCell(p))) return false;
            return true;
        }

        void MoveRig(Rig3 r, float throttle, float turn, float dt)
        {
            float top = r.Kind == "tank" || r.Kind == "talontank" ? 8.5f : r.Kind == "ram" ? 11f : 14f;
            float want = throttle * top * (throttle < 0 ? 0.45f : 1);
            r.Speed = Mathf.MoveTowards(r.Speed, want, dt * (Mathf.Abs(want) > Mathf.Abs(r.Speed) ? 3.2f : 6f));
            // Tracks turn on the spot; wheels only turn while rolling.
            bool tracks = r.Kind == "tank" || r.Kind == "talontank";
            float rate = tracks ? 38 : 55 * Mathf.Clamp01(Mathf.Abs(r.Speed) / 3f) * Mathf.Sign(r.Speed == 0 ? 1 : r.Speed);
            float yaw = r.Yaw + turn * rate * dt;
            var at = r.Root.position + Quaternion.Euler(0, yaw, 0) * Vector3.forward * r.Speed * dt;
            if (RigFits(r, at, yaw)) { r.Root.position = at; r.Yaw = yaw; }
            else if (RigFits(r, r.Root.position, yaw)) { r.Yaw = yaw; r.Speed *= 0.3f; }
            else r.Speed = 0;
            // A little pitch and sway from the suspension.
            r.Bob += dt * Mathf.Abs(r.Speed);
            float pitch = Mathf.Sin(r.Bob * 1.7f) * 0.5f * Mathf.Clamp01(Mathf.Abs(r.Speed) / 4f) - (r.Speed - want) * 0.15f;
            r.Root.rotation = Quaternion.Euler(Mathf.Clamp(pitch, -2.5f, 2.5f), r.Yaw, Mathf.Sin(r.Bob * 1.1f) * 0.4f * Mathf.Clamp01(Mathf.Abs(r.Speed) / 4f));
        }

        /// Drive toward the next point on the path; slow for the turns.
        void FollowPath(Rig3 r, float dt)
        {
            if (r.Path == null || r.PathAt >= r.Path.Count || r.Stop) { MoveRig(r, 0, 0, dt); return; }
            var goal = r.Path[r.PathAt];
            var to = Flat(goal - r.Pos);
            if (to.magnitude < 3f) { r.PathAt++; if (r.PathAt >= r.Path.Count && r.Loop) r.PathAt = 0; return; }
            float ang = Vector3.SignedAngle(Quaternion.Euler(0, r.Yaw, 0) * Vector3.forward, to, Vector3.up);
            float turn = Mathf.Clamp(ang / 30f, -1, 1);
            float throttle = Mathf.Abs(ang) > 60 ? 0.15f : Mathf.Lerp(1, 0.4f, Mathf.Abs(ang) / 60f);
            if (to.magnitude < 10 && r.PathAt == r.Path.Count - 1) throttle *= 0.5f;
            MoveRig(r, throttle * (r.Kind == "ram" ? 0.6f : 1), turn, dt);
        }

        void AimTurret(Rig3 r, Vector3 at, float dt, float speed = 50)
        {
            if (r.Turret == null) return;
            var to = Flat(at - r.Pos);
            if (to.sqrMagnitude < 0.01f) return;
            float world = Quaternion.LookRotation(to).eulerAngles.y;
            r.TurretYaw = Mathf.MoveTowardsAngle(r.TurretYaw, world - r.Yaw, speed * dt);
            r.Turret.localRotation = Quaternion.Euler(0, r.TurretYaw, 0);
        }

        Vector3 Muzzle(Rig3 r)
        {
            float yaw = r.Yaw + r.TurretYaw;
            var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            float reach = r.Kind == "tank" ? 7.0f : r.Kind == "talontank" ? 5.6f : 1.8f;
            float h = r.Kind == "tank" ? 2.1f : r.Kind == "talontank" ? 1.85f : r.Kind == "ram" ? 3.3f : 2.2f;
            var pivot = r.Turret != null ? r.Turret.position : r.Pos;
            return new Vector3(pivot.x, r.Pos.y + h, pivot.z) + f * reach;
        }

        bool TurretOn(Rig3 r, Vector3 at, float cone)
        {
            var f = Quaternion.Euler(0, r.Yaw + r.TurretYaw, 0) * Vector3.forward;
            return Vector3.Angle(f, Flat(at - r.Pos)) < cone;
        }

        // ---------- Damage ----------

        void HurtRig(Rig3 r, float dmg, Vector3 at)
        {
            if (r.Dead) return;
            r.Hp -= dmg;
            Spark(at, true);
            if (r == myShip && dmg > 15 && Time.time - shipHurtAt > 5) { shipHurtAt = Time.time; var hc = hurt.color; hc.a = Mathf.Min(0.3f, hc.a + dmg / 900f); hurt.color = hc; Radio(OnSub ? "XO Park" : shipHelm ? "Chief Torres" : "Cmdr. Reyes", r.Hp < r.MaxHp * 0.35f ? (OnSub ? "Flooding in the engine room! We can't take another!" : "Fires on two decks! She can't take much more!") : (OnSub ? "Close one! Damage control!" : "We're hit! Damage control, report!")); }
            if (r == myHeli && dmg > 20 && Time.time - tankHurtAt > 5) { tankHurtAt = Time.time; Radio(heliPilot ? "Spc. Okafor" : "Capt. Hale", r.Hp < r.MaxHp * 0.35f ? "We're losing hydraulics! Get us home!" : "Taking fire! Taking fire!"); }
            if (r == myTank)
            {
                tankHurtAt = Time.time;
                var c = hurt.color; c.a = Mathf.Min(0.3f, c.a + dmg / 900f); hurt.color = c;
                if (dmg > 100 && r == myTank) Radio("Sgt. Vance", r.Hp < r.MaxHp * 0.35f ? "Armor's cracking! We can't take many more!" : "We're hit! Still in the fight!");
            }
            if (r.Hp > 0) return;
            if (IsShip(r.Kind)) { ShipDown(r); return; }
            // Brewed up: fireball, black hull, burning wreck that stays.
            Blast(r.Pos + Vector3.up * 1.5f);
            if (r.Model != null) ArmyKit.Tint(r.Model.gameObject, "#1A1714", 0.75f);
            if (r.Turret != null && r.Side == 1 && r.Kind == "talontank") { r.Turret.localPosition += new Vector3(0.4f, 0.5f, -0.3f); r.Turret.localRotation *= Quaternion.Euler(12, 25, 8); }
            r.Burned = Time.time;
            Fire(r.Root, 1.6f);
            r.Speed = 0;
            if (r.Side == 1) { missionKills++; Radio(r == myTank ? "Sgt. Vance" : tankDriver ? "Sgt. Vance" : "Cpl. Diaz", r.Kind == "talontank" ? "Target destroyed! Their tank is burning!" : "Gun truck's down!"); }
            if (r == myTank || r == myHeli || r == myShip) { Save.hp = 0; Medevac(); }
        }

        int missionKills;

        void Fire(Transform on, float size)
        {
            var go = new GameObject("Wreck fire"); go.transform.SetParent(on, false); go.transform.localPosition = Vector3.up * 1.6f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.startLifetime = 2.5f; main.startSpeed = 1.6f; main.startSize = size * 1.4f;
            main.startColor = new ParticleSystem.MinMaxGradient(Shapes.Hex("#2A2420"), Shapes.Hex("#5A4E44")); main.gravityModifier = -0.08f; main.maxParticles = 60;
            var em = ps.emission; em.rateOverTime = 10;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.6f;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            ps.Play();
            var flame = Shapes.Ball(go.transform, Vector3.zero, size * 0.7f, Shapes.Glow(Shapes.Hex("#FF8A2A")), "Flame");
            var l = flame.AddComponent<Light>(); l.type = LightType.Point; l.range = 9; l.intensity = 2; l.color = Shapes.Hex("#FF9A40"); l.shadows = LightShadows.None;
            flame.AddComponent<Flicker>();
        }

        /// The main gun: a shell down the barrel at whatever's under the reticle.
        void FireCannon(Rig3 r, object target, Vector3 aim)
        {
            var from = Muzzle(r);
            var flash = Shapes.Ball(null, from, 1.1f, Shapes.Glow(Shapes.Hex("#FFD27A")), "Muzzle blast");
            var l = flash.AddComponent<Light>(); l.type = LightType.Point; l.range = 14; l.intensity = 6; l.color = Shapes.Hex("#FFB35A"); l.shadows = LightShadows.None;
            Destroy(flash, 0.09f);
            float dist = (from - You.transform.position).magnitude;
            PlayClip(Arms.Sound("sniper"), Mathf.Clamp01(1.2f - dist / 90f));
            PlayClip(Arms.Sound("shotgun"), Mathf.Clamp01(1.0f - dist / 90f) * 0.8f);
            var dust = new GameObject("Muzzle dust"); dust.transform.position = from;
            var ps = dust.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.duration = 0.3f; main.loop = false; main.startLifetime = 1.6f; main.startSpeed = 3; main.startSize = 1.4f; main.startColor = Shapes.Hex("#B8A688");
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, 18) });
            dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            ps.Play(); Destroy(dust, 2.5f);
            if (r.Model != null) r.Model.localPosition -= Vector3.forward * 0.0f;
            // The shell: a streak, then the hit.
            var tr = new GameObject("Shell"); var lr = tr.AddComponent<LineRenderer>();
            if (tracerMat == null) tracerMat = Shapes.Glow(Shapes.Hex("#FFE7A3"));
            lr.sharedMaterial = tracerMat; lr.positionCount = 2; lr.SetPosition(0, from); lr.SetPosition(1, aim); lr.startWidth = 0.16f; lr.endWidth = 0.05f;
            Destroy(tr, 0.08f);
            if (target is Rig3 hitRig) HurtRig(hitRig, r.Side == 0 ? 460 : 260, aim);
            // Blast at the impact point: foot soldiers nearby go down.
            ShellHit(aim, r.Side);
        }

        void ShellHit(Vector3 at, int side)
        {
            var go = Shapes.Ball(null, at, 1.2f, Shapes.Glow(Shapes.Hex("#FFB347")), "Impact");
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.range = 18; l.intensity = 5; l.color = Shapes.Hex("#FFB35A"); l.shadows = LightShadows.None;
            StartCoroutine(Grow(go, 0.5f, 4.5f));
            var smoke = new GameObject("Impact dust"); smoke.transform.position = at;
            var ps = smoke.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.duration = 0.4f; main.loop = false; main.startLifetime = 2.6f; main.startSpeed = 4f; main.startSize = 2.2f;
            main.startColor = Shapes.Hex("#8E7E66"); main.gravityModifier = 0.05f;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, 26) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 1f;
            smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            ps.Play(); Destroy(smoke, 4);
            float dist = (at - You.transform.position).magnitude;
            PlayClip(Arms.Sound("shotgun"), Mathf.Clamp01(1.1f - dist / 110f));
            if (side != 0) return;
            lastShotFrom = at - Vector3.up; lastShotPower = 2.4f;
            foreach (var f in foes.ToArray()) if (f.Active && f.Team == 2 && Flat(f.Pos - at).magnitude < 4.5f) HitFoe(f, 400, f.Pos + Vector3.up);
        }

        /// MG fire from a vehicle: tracers, and hits on people or soft trucks.
        void RigMg(Rig3 r, object target, Vector3 aim, float chance, float dmg)
        {
            var from = Muzzle(r) + Vector3.up * (r.Kind == "tank" ? 0.1f : 0);
            if (r.Kind == "tank") from = (r.Turret != null ? r.Turret.position : r.Pos) + Vector3.up * 0.5f + Quaternion.Euler(0, r.Yaw + r.TurretYaw, 0) * new Vector3(0.3f, 0, 2.2f);
            bool hit = Random.value < chance;
            var end = hit ? aim : aim + new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(-0.5f, 0.8f), Random.Range(-1.2f, 1.2f));
            Shot(from, end, Arms.Guns[GunKey("m60")], r == myTank);
            if (!hit) { Spark(end, false); return; }
            if (target is Foe f) HitFoe(f, dmg, end);
            else if (target is Rig3 o) HurtRig(o, dmg * 0.3f, end);
            else if (target is Ally a) HurtAlly(a, dmg * 0.4f, end);
        }

        // ---------- The player's tank ----------

        void BoardTank(Vector3 at, float yaw)
        {
            myTank = SpawnRig("tank", 0, at, yaw);
            You.ResetAll();
            ShowPlayer(false);
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = myTank.Root;
            Rig.Yaw = yaw; Rig.Pitch = 26; Rig.Distance = 13;   // high enough to see over the town walls
            Rig.Snap();
            cannonReadyAt = Time.time + 1;
            BuildTankUi();
            Radio("Sgt. Vance", tankDriver ? "Gun's up, driver. You steer, I'll handle the infantry. Main gun's yours." : "Diaz is driving. You're on the gun. Swipe to traverse, FIRE for the main gun.");
        }

        void ShowPlayer(bool on)
        {
            foreach (var rd in You.GetComponentsInChildren<Renderer>(true)) rd.enabled = on;
            if (heldGun != null) heldGun.SetActive(on);
            if (deployVest != null) deployVest.SetActive(on);
        }

        void BuildTankUi()
        {
            if (tankUi != null) { tankUi.gameObject.SetActive(true); return; }
            tankUi = Ui.Rect("Tank", Hud.Safe);
            Ui.Stretch(tankUi);
            var fire = Hud.RoundButton(tankUi, "crosshair", Shapes.Hex("#E2463A"), Color.white, 150, () => playerCannon = true, out cannonImg);
            Ui.Place(cannonImg.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-140, 250), new Vector2(150, 150));
            Hud.AddCaption(cannonImg.transform, "Main gun");
            cannonText = Ui.Label("Ready", cannonImg.transform, "", 22, Color.white, true);
            Ui.Place(cannonText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140, 40));
            var mg = Hud.RoundButton(tankUi, "crosshair", Hud.Glass, Hud.Gold, 96, null, out var mgImg);
            Ui.Place(mgImg.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-320, 230), new Vector2(96, 96));
            Hud.AddCaption(mgImg.transform, "MG");
            mg.gameObject.AddComponent<HoldButton>().Changed = d => mgDown = d;
            var card = Hud.Card("Hull", tankUi, Hud.Glass);
            Ui.Place(card.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(470, 70));
            hullText = Ui.Label("Hull text", card.transform, "HULL", 20, Color.white, true, TextAnchor.MiddleLeft);
            Ui.Place(hullText.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(150, 40));
            var back = Ui.Panel("Bar back", card.transform, new Color(1, 1, 1, 0.12f), false, 1.6f);
            Ui.Place(back.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(170, 0), new Vector2(280, 22));
            hullBar = Ui.Panel("Bar", back.transform, Shapes.Hex("#B49A6C"), false, 1.6f);
            Ui.Place(hullBar.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(280, 22));
        }

        bool playerCannon;

        void LeaveTank()
        {
            if (tankUi != null) tankUi.gameObject.SetActive(false);
            ShowPlayer(true);
            myTank = null;
            mgDown = false;
            if (Deployed) DeployCamera(0);
        }

        /// What the reticle is on: the nearest Red Talon vehicle or soldier close to where the turret points.
        object TankTarget(Rig3 me, out Vector3 aim, float cone)
        {
            object best = null; aim = Muzzle(me) + Quaternion.Euler(0, me.Yaw + me.TurretYaw, 0) * Vector3.forward * 60; float bestScore = float.MaxValue;
            var f0 = Quaternion.Euler(0, me.Yaw + me.TurretYaw, 0) * Vector3.forward;
            foreach (var r in armor)
            {
                if (r.Dead || r.Side == me.Side) continue;
                var to = Flat(r.Pos - me.Pos);
                float ang = Vector3.Angle(f0, to);
                if (ang > cone || to.magnitude > 95 || !RigClear(me.Pos, r.Pos)) continue;
                float score = ang * 2 + to.magnitude * 0.2f;
                if (score < bestScore) { bestScore = score; best = r; aim = r.Pos + Vector3.up * 1.4f; }
            }
            if (me.Side == 0)
                foreach (var f in foes)
                {
                    if (!f.Active || f.Team != 2) continue;
                    var to = Flat(f.Pos - me.Pos);
                    float ang = Vector3.Angle(f0, to);
                    if (ang > cone || to.magnitude > 70 || !Clear(me.Pos + to.normalized * (me.Len + 0.5f), f.Pos)) continue;
                    float score = ang * 2 + to.magnitude * 0.25f + 6;
                    if (score < bestScore) { bestScore = score; best = f; aim = f.Pos + Vector3.up * 1.1f; }
                }
            return best;
        }

        /// Line of sight between two vehicles, starting clear of their own hulls.
        bool RigClear(Vector3 a, Vector3 b)
        {
            var d = Flat(b - a);
            float len = d.magnitude;
            if (len < 8 || a.y > deployMap.O.y + 5 || b.y > deployMap.O.y + 5) return true;   // up in the air: nothing in the way
            var dir = d / len;
            return Clear(a + dir * 4.2f, b - dir * 4.2f);
        }

        /// In Saltwell's narrow streets the chase camera would end up inside a house: it comes in
        /// toward the tank until no wall stands between them, then eases back out.
        readonly List<Bounds> camWalls = new List<Bounds>();
        Workplace camWallsOf; int camWallsMission = -2;
        void TankCameraClear(Rig3 t, float dt)
        {
            if (deployMap == null || Rig.FollowTarget != t.Root) return;
            if (camWallsOf != deployMap || camWallsMission != mission)
            {
                camWallsOf = deployMap; camWallsMission = mission; camWalls.Clear();
                foreach (var r in deployMap.GetComponentsInChildren<MeshRenderer>())
                {
                    if (armor.Exists(a => a.Root != null && r.transform.IsChildOf(a.Root))) continue;   // the vehicles themselves
                    var b = r.bounds;
                    if (b.size.y > 2.4f && b.size.x + b.size.z > 1.5f && b.size.x < 60 && b.size.z < 60 && b.min.y < 1) camWalls.Add(b);
                }
            }
            const float want = 13;
            var focus = t.Pos + Vector3.up * 2;
            var dir = Quaternion.Euler(Rig.Pitch, Rig.Yaw, 0) * Vector3.back;
            float clear = want;
            for (float d = 2.5f; d <= want + 1; d += 0.5f)
            {
                var p = focus + dir * d;
                bool hit = false;
                foreach (var b in camWalls)
                    if (p.x > b.min.x - 0.6f && p.x < b.max.x + 0.6f && p.z > b.min.z - 0.6f && p.z < b.max.z + 0.6f && p.y < b.max.y + 0.6f) { hit = true; break; }
                if (hit) { clear = Mathf.Max(3.5f, d - 1.2f); break; }
            }
            Rig.Distance = clear < Rig.Distance ? clear : Mathf.MoveTowards(Rig.Distance, clear, 6 * dt);
        }

        void TankTick(float dt)
        {
            var t = myTank;
            if (t == null) return;
            if (t.Dead) return;
            TankCameraClear(t, dt);
            // Driving: the stick for drivers, the route for gunners.
            if (tankDriver)
            {
                var v = Hud.Stick.Value;
                // Stick up = forward, sideways = turn (relative to the hull, like real tracks).
                MoveRig(t, Mathf.Clamp(v.y * 1.4f, -1, 1), Mathf.Clamp(v.x * 1.4f, -1, 1), dt);
            }
            else FollowPath(t, dt);
            // The turret follows the camera.
            float camYaw = Rig.Yaw;
            t.TurretYaw = Mathf.MoveTowardsAngle(t.TurretYaw, camYaw - t.Yaw, 45 * dt);
            if (t.Turret != null) t.Turret.localRotation = Quaternion.Euler(0, t.TurretYaw, 0);
            You.transform.position = t.Pos + Vector3.up * 0.1f;
            var target = TankTarget(t, out var aim, 9);
            bool ready = Time.time >= cannonReadyAt;
            if (playerCannon)
            {
                playerCannon = false;
                if (ready)
                {
                    cannonReadyAt = Time.time + 3.2f;
                    if (target is Foe) { /* HE on people */ }
                    FireCannon(t, target, target != null ? aim : Muzzle(t) + Quaternion.Euler(0, t.Yaw + t.TurretYaw, 0) * Vector3.forward * 45 + Vector3.down * 1.5f);
                    if (holdFire) DeployFired(Muzzle(t), aim, target != null);
                }
                else Sfx("ui_error_004", 0.3f);
            }
            if (mgDown && Time.time >= t.NextMg)
            {
                t.NextMg = Time.time + 0.11f;
                var mt = TankTarget(t, out var maim, 14);
                RigMg(t, mt, mt != null ? maim : Muzzle(t) + Quaternion.Euler(0, t.Yaw + t.TurretYaw, 0) * Vector3.forward * 40, mt is Foe ? 0.35f : 0.5f, 26);
                lastShotAt = Time.time;
            }
            // The crewman on the other seat fights too: coax at infantry for the driver, nothing extra for the gunner.
            if (tankDriver && Time.time >= t.NextShot)
            {
                Foe near = null; float nd = 45;
                foreach (var f in foes) { if (!f.Active || f.Team != 2) continue; float d = Flat(f.Pos - t.Pos).magnitude; if (d < nd && Clear(t.Pos + Flat(f.Pos - t.Pos).normalized * 4, f.Pos)) { nd = d; near = f; } }
                if (near != null) { t.NextShot = Time.time + Random.Range(0.7f, 1.3f); RigMg(t, near, near.Pos + Vector3.up * 1.1f, 0.4f, 22); }
                else t.NextShot = Time.time + 0.5f;
            }
            // HUD.
            if (cannonText != null)
            {
                cannonText.text = ready ? (target != null ? "ON TARGET" : "READY") : "LOADING " + Mathf.CeilToInt(cannonReadyAt - Time.time);
                cannonImg.color = ready ? (target != null ? Shapes.Hex("#FF6B5E") : Shapes.Hex("#E2463A")) : Shapes.Hex("#6E3A33");
                hullBar.rectTransform.sizeDelta = new Vector2(280 * Mathf.Clamp01(t.Hp / t.MaxHp), 22);
                hullBar.color = t.Hp < t.MaxHp * 0.35f ? Hud.Coral : Shapes.Hex("#B49A6C");
                hullText.text = "HULL " + Mathf.RoundToInt(100 * t.Hp / t.MaxHp) + "%";
                bool show = !Hud.Busy;
                if (tankUi.gameObject.activeSelf != show) tankUi.gameObject.SetActive(show);
            }
            // The reticle ring over the target.
            if (target != null && reticle != null && !Hud.Busy)
            {
                var sp = Rig.Cam.WorldToScreenPoint(aim);
                if (sp.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(Hud.Root, sp, null, out var local))
                {
                    reticle.gameObject.SetActive(true);
                    reticle.rectTransform.anchorMin = reticle.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    reticle.rectTransform.anchoredPosition = local + Hud.Root.rect.size * (Hud.Root.pivot - new Vector2(0.5f, 0.5f));
                }
            }
            else if (reticle != null) reticle.gameObject.SetActive(false);
        }

        // ---------- Everyone else's vehicles ----------

        void RigsTick(float dt)
        {
            foreach (var r in armor)
            {
                if (r == myTank || r.Kind == "heli" || r.Dead || r.Root == null) continue;
                // Pick the closest enemy in sight: vehicles first, then people.
                object target = null; Vector3 aim = Vector3.zero; float best = r.Side == 1 ? 80 : 60;
                foreach (var o in armor)
                {
                    if (o.Dead || o.Side == r.Side) continue;
                    float d = Flat(o.Pos - r.Pos).magnitude;
                    if (d < best && RigClear(r.Pos, o.Pos)) { best = d; target = o; aim = o.Pos + Vector3.up * 1.4f; }
                }
                if (r.Side == 0)
                    foreach (var f in foes)
                    {
                        if (!f.Active || f.Team != 2) continue;
                        float d = Flat(f.Pos - r.Pos).magnitude;
                        if (d < best && Clear(r.Pos + Flat(f.Pos - r.Pos).normalized * 3.5f, f.Pos)) { best = d; target = f; aim = f.Pos + Vector3.up * 1.1f; }
                    }
                // Moving.
                if (r.Side == 0) FollowPath(r, dt);
                else if (target is Rig3 tr)
                {
                    float d = Flat(tr.Pos - r.Pos).magnitude;
                    float stand = r.Kind == "talontank" ? 38 : 24;
                    var to = Flat(tr.Pos - r.Pos);
                    float ang = Vector3.SignedAngle(Quaternion.Euler(0, r.Yaw, 0) * Vector3.forward, r.Kind == "technical" && d < stand ? Vector3.Cross(Vector3.up, to) : to, Vector3.up);
                    MoveRig(r, d > stand ? 0.8f : r.Kind == "technical" ? 0.6f : 0, Mathf.Clamp(ang / 30f, -1, 1), dt);
                }
                else if (r.Path != null) FollowPath(r, dt);
                else MoveRig(r, 0, 0, dt);
                // Shooting.
                if (target == null) { if (r.Turret != null) AimTurret(r, r.Pos + Quaternion.Euler(0, r.Yaw, 0) * Vector3.forward * 10, dt, 30); continue; }
                AimTurret(r, aim, dt, r.Kind == "talontank" ? 22 : 90);
                if (Time.time < r.NextShot || !TurretOn(r, aim, r.Kind == "talontank" ? 4 : 20)) continue;
                if (r.Kind == "talontank")
                {
                    r.NextShot = Time.time + Random.Range(5.5f, 7.5f);
                    bool hit = Random.value < Mathf.Clamp(0.75f - best / 140f, 0.3f, 0.7f);
                    var end = hit ? aim : aim + new Vector3(Random.Range(-4f, 4f), Random.Range(-1f, 0.5f), Random.Range(-4f, 4f));
                    FireCannon(r, hit ? target : null, end);
                }
                else
                {
                    r.NextShot = Time.time + 0.14f;
                    float dmg = r.Kind == "ram" ? 30 : 14;
                    if (target is Rig3 hr && hr == myTank) { if (Random.value < 0.4f) HurtRig(hr, 3, aim); else Spark(aim, false); Shot(Muzzle(r), aim + Random.insideUnitSphere * 0.6f, Arms.Guns[GunKey("pkm")], false); }
                    else RigMg(r, target, aim, r.Kind == "ram" ? 0.35f : 0.25f, dmg);
                }
            }
        }

        // ---------- Armor missions ----------

        Vector3 MP(float x, float z) => deployMap.O + new Vector3(x, 0, z);

        void StartArmorMission(string id)
        {
            ClearArmor();
            missionKills = 0;
            var m = deployMap;
            You.Place(m.FobGate + new Vector3(0, 0, 6), 0);
            var route = new List<Vector3> { MP(60, 32), MP(60, 46), MP(61, 60), MP(60, 69), MP(50, 69), MP(40, 69) };
            BoardTank(MP(62, 30), 0);
            myTank.Path = new List<Vector3>(route);
            switch (id)
            {
                case "convoy":
                    for (int i = 0; i < 2; i++)
                    {
                        var ram = SpawnRig("ram", 0, MP(60, 23 - i * 9), 0);
                        ram.Path = new List<Vector3> { MP(60, 36), MP(60, 46), MP(61, 58), MP(56, 66 + i * 2.5f) };
                    }
                    myTank.Path = new List<Vector3> { MP(61, 38), MP(61, 50), MP(62, 62), MP(66, 69), MP(80, 69) };
                    SetObjective(MP(58, 68), "Get the convoy to the market");
                    Radio("Sgt. Vance", "Rams are behind us. Stay out front and keep the road clear.");
                    break;
                case "roadblock":
                    myTank.Path = new List<Vector3> { MP(61, 40), MP(61, 56), MP(62, 68), MP(70, 69), MP(80, 69) };
                    // Sandbags and a burned car across the street, gun trucks and RPG men behind.
                    for (int i = 0; i < 3; i++) RoadblockBags(MP(92, 66.5f + i * 2.6f));
                    SpawnRig("technical", 1, MP(98, 67), 270);
                    SpawnRig("technical", 1, MP(101, 71), 250);
                    foreach (var p in new[] { MP(95, 64.8f), MP(96, 72.8f), MP(103, 69), MP(89, 64.8f) }) Talon(p, true, 70);
                    SetObjective(MP(92, 69), "Break the roadblock");
                    Radio("Sgt. Vance", "Roadblock's east end of the main street. Watch for RPGs.");
                    break;
                case "duel":
                    myTank.Path = new List<Vector3> { MP(60, 34), MP(70, 36), MP(84, 34) };
                    var a = SpawnRig("talontank", 1, MP(112, 40), 250); a.Path = new List<Vector3> { MP(90, 34), MP(70, 30) };
                    var b = SpawnRig("talontank", 1, MP(14, 42), 110); b.Path = new List<Vector3> { MP(34, 32), MP(52, 30) };
                    var c = SpawnRig("technical", 1, MP(104, 18), 300); c.Path = new List<Vector3> { MP(84, 26) };
                    SetObjective(MP(84, 34), "Stop the Red Talon tanks");
                    Radio("Sgt. Vance", "Two tanks, east and west. Hit them before they hit us. Frontal armor's thick, go for the sides.");
                    break;
            }
            missionStage = 1; stageAt = Time.time;
        }

        void RoadblockBags(Vector3 at)
        {
            var g = new GameObject("Roadblock"); g.transform.SetParent(deployMap.transform, false); g.transform.position = at;
            var sack = PocketPet.Surf.Get("weave", "#B49C72", 1.6f);
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 4; i++)
                    Shapes.RoundedBox(g.transform, new Vector3(0, 0.14f + row * 0.26f, (i - 1.5f) * 0.62f + (row % 2) * 0.3f), new Vector3(0.38f, 0.26f, 0.6f), sack, "Sandbag", false, 0.1f);
            armorProps.Add(g);
            for (float dz = -1.2f; dz <= 1.2f; dz += 0.5f) deployMap.Grid.Block(HouseGrid.ToCell(at + new Vector3(0, 0, dz)));
        }

        void EndArmorMission()
        {
            // Roadblock cells open again; wrecks and the tank go.
            foreach (var g in armorProps)
                if (g != null && g.name == "Roadblock") for (float dz = -1.2f; dz <= 1.2f; dz += 0.5f) deployMap.Grid.Block(HouseGrid.ToCell(g.transform.position + new Vector3(0, 0, dz)), false);
            LeaveTank();
            ClearArmor();
        }

        void ArmorMissionTick(float dt)
        {
            var m = deployMap;
            var t = myTank;
            if (t == null) return;
            float since = Time.time - stageAt;
            bool talonRigs = armor.Exists(r => r.Side == 1 && !r.Dead);
            switch (Missions[mission].id)
            {
                case "convoy":
                {
                    var rams = armor.FindAll(r => r.Kind == "ram");
                    if (rams.TrueForAll(r => r.Dead)) { Radio("Sgt. Vance", "We lost the convoy. Pull back."); Debrief(false); return; }
                    if (missionStage == 1 && rams.Exists(r => !r.Dead && Flat(r.Pos - MP(60, 52)).magnitude < 6))
                    {
                        missionStage = 2; stageAt = Time.time;
                        SpawnRig("technical", 1, MP(110, 60), 260).Path = new List<Vector3> { MP(80, 62) };
                        SpawnRig("technical", 1, MP(10, 62), 80).Path = new List<Vector3> { MP(40, 66) };
                        foreach (var p in new[] { m.TalonSpots[0], m.TalonSpots[1], m.TalonSpots[3], m.TalonSpots[5] }) Talon(p, false, 60);
                        Radio("Ram 2", "Contact both sides! Gun trucks!", 3.2f);
                    }
                    else if (missionStage == 2 && !talonRigs && !TalonLeft && since > 3)
                    {
                        missionStage = 3; stageAt = Time.time;
                        Radio("Ram 1", "Unloading. Medicine's on the ground. Thanks for the escort, tankers.");
                        SetObjective(m.FobGate + new Vector3(4, 0, 8), "Lead the convoy home");
                        foreach (var r in rams) { r.Path = new List<Vector3> { MP(61, 50), MP(60, 34), MP(57 + rams.IndexOf(r) * 6, 28) }; r.PathAt = 0; }
                        t.Path = new List<Vector3> { MP(61, 52), MP(62, 32) }; t.PathAt = 0;
                    }
                    else if (missionStage == 3 && Flat(t.Pos - (m.FobGate + new Vector3(4, 0, 8))).magnitude < 10) Debrief(true);
                    break;
                }
                case "roadblock":
                    if (missionStage == 1 && !talonRigs && !TalonLeft && since > 2)
                    {
                        missionStage = 2; stageAt = Time.time;
                        Radio("Sgt. Vance", "Roadblock's broken. Nice shooting. Back to Anvil.");
                        foreach (var g in armorProps) if (g != null && g.name == "Roadblock") g.SetActive(false);
                        SetObjective(m.FobGate + new Vector3(4, 0, 8), "Return to FOB Anvil");
                        t.Path = new List<Vector3> { MP(62, 69), MP(61, 50), MP(62, 32) }; t.PathAt = 0;
                    }
                    else if (missionStage == 2 && Flat(t.Pos - (m.FobGate + new Vector3(4, 0, 8))).magnitude < 10) Debrief(true);
                    break;
                case "duel":
                    if (missionStage == 1 && !talonRigs && since > 2)
                    {
                        missionStage = 2; stageAt = Time.time;
                        Radio("Sgt. Vance", "Both tanks burning. That's a kill for the history books. Take us home.");
                        SetObjective(m.FobGate + new Vector3(4, 0, 8), "Return to FOB Anvil");
                        t.Path = new List<Vector3> { MP(62, 32) }; t.PathAt = 0;
                    }
                    else if (missionStage == 2 && Flat(t.Pos - (m.FobGate + new Vector3(4, 0, 8))).magnitude < 12) Debrief(true);
                    break;
            }
        }

        void ArmorTick()
        {
            if (!Deployed || armor.Count == 0) return;
            float dt = Time.deltaTime;
            TankTick(dt);
            HeliTick(dt);
            RigsTick(dt);
        }
    }

    /// A flame that won't sit still.
    public class Flicker : MonoBehaviour
    {
        Light l; float seed;
        void Start() { l = GetComponent<Light>(); seed = Random.value * 10; }
        void Update()
        {
            float k = Mathf.PerlinNoise(seed, Time.time * 6);
            transform.localScale = Vector3.one * (0.8f + k * 0.5f);
            if (l != null) l.intensity = 1.2f + k * 1.6f;
        }
    }
}
