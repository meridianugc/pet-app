using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// The Navy (Army part 5). Navy routes ship out to Naval Station Port Ironwood instead of the
    /// desert. Destroyer crews sail the Stalwart: the captain has the helm (stick: throttle and
    /// rudder) while Chief Torres works the 5-inch gun; the deck gunner runs the gun (swipe to
    /// train it, FIRE) and the close-in guns while Commander Reyes conns the ship. Submarine crews
    /// take Ironwood Deep out: dive and surface, look through the periscope, fire torpedoes, and
    /// stay quiet, because Red Talon gunboats hunt anything they hear and drop depth charges.
    /// Fishing boats work the same water. Hitting one is a civilian casualty on your record.
    public partial class Life
    {
        Workplace fleetMap;
        Workplace Fleet
        {
            get
            {
                if (fleetMap == null) { fleetMap = Workplace.Build(transform, "fleet", new Vector3(6000, 0, 200)); PocketPet.Town.MoorNavy(fleetMap.transform, fleetMap.DestroyerBerth, fleetMap.PatrolBerth1, fleetMap.PatrolBerth2, fleetMap.SubBerth); }
                return fleetMap;
            }
        }
        bool AtSea => !OnContract && RouteGroup == "navy";
        bool OnSub => !OnContract && Save.armyRoute == "subcrew";
        string Skipper => OnSub ? "XO Park" : "Cmdr. Reyes";

        readonly List<Rig3> ships = new List<Rig3>();
        Rig3 myShip;
        public bool InShip => myShip != null && Deployed;
        bool shipHelm => Save.armyRoute != "deckgunner";
        int subDepth;            // 0 surfaced, 1 periscope depth, 2 deep
        bool periscope;          // looking through it
        float scopeYaw, scopeZoom = 1, deckReadyAt, tubeReadyAt, shipHurtAt = -99;
        int tubes = 4, photos, spottedTimes;
        bool deckFire, torpFire, gunsDown, photoTap;
        RectTransform shipUi, scopeUi2, sonar;
        Image deckImg, shipHullBar; Text deckText, shipHullText, depthText;
        readonly List<Image> sonarDots = new List<Image>();
        Transform shipCam;
        AudioSource seaSound;
        readonly HashSet<Rig3> filmed = new HashSet<Rig3>();
        int scopeFinger = -1; Vector2 scopeLast; Vector3 scopeBase;

        class Torpedo { public Transform T; public TrailRenderer Trail; public Vector3 Dir; public float Born; public int Side; public Rig3 Lock; }
        readonly List<Torpedo> torps = new List<Torpedo>();
        class Charge { public GameObject Go; public Vector3 At; public float Boom; }
        readonly List<Charge> charges = new List<Charge>();

        static bool IsShip(string k) => k == "destroyer" || k == "patrolboat" || k == "skiff" || k == "gunboat" || k == "freighter" || k == "sub" || k == "fishing";
        static float ShipLen(string k) => k == "destroyer" ? 40 : k == "patrolboat" ? 9.3f : k == "skiff" || k == "fishing" ? 4.5f : k == "gunboat" ? 14.5f : k == "freighter" ? 34.5f : k == "sub" ? 29.5f : 0;
        static float ShipHalf(string k) => k == "destroyer" ? 5.8f : k == "patrolboat" ? 2.7f : k == "skiff" || k == "fishing" ? 1.3f : k == "gunboat" ? 3.8f : k == "freighter" ? 6.0f : k == "sub" ? 3.9f : 0;
        /// Top speed (m/s), how fast it gets there, how fast it turns (degrees a second at speed).
        static (float top, float acc, float rate) Handling(string k) =>
            k == "destroyer" ? (13f, 1.1f, 7f) : k == "patrolboat" ? (17f, 2.4f, 20f) : k == "skiff" ? (19f, 4f, 42f) : k == "fishing" ? (6f, 1f, 18f) :
            k == "gunboat" ? (12f, 1.6f, 13f) : k == "freighter" ? (7f, 0.5f, 4f) : (8.5f, 0.8f, 8f);

        float SubY(int depth) => Workplace.SeaY + (depth == 0 ? -3.4f : depth == 1 ? -9.5f : -28f);

        // ---------- Ships ----------

        Rig3 SpawnShip(string kind, int side, Vector3 at, float yaw)
        {
            var r = SpawnRig(kind == "fishing" ? "skiff" : kind, side, new Vector3(at.x, Workplace.SeaY, at.z), yaw);
            armor.Remove(r);
            r.Kind = kind;
            r.MaxHp = r.Hp = kind == "destroyer" ? 4200 : kind == "patrolboat" ? 900 : kind == "skiff" ? 150 : kind == "fishing" ? 120 : kind == "gunboat" ? 1100 : kind == "freighter" ? 2700 : 1800;
            r.Bob = Random.value * 10;
            if (r.Model != null)
            {
                // The import fit in SpawnRig used the old vehicle lengths: fit again to the ship's.
                var body = r.Model.Find("Body");
                if (body != null)
                {
                    r.Model.localScale = Vector3.one;
                    var b = Catalog.LocalBounds(r.Root, body);
                    float want = ShipLen(kind) * 2;
                    if (b.size.z > 0.01f && Mathf.Abs(b.size.z / want - 1) > 0.3f) r.Model.localScale *= want / b.size.z;
                }
                if (kind == "fishing")
                {
                    // A fisherman's boat: no gun, a blue hull, nets and a little wheelhouse.
                    if (r.Turret != null) r.Turret.gameObject.SetActive(false);
                    ArmyKit.Tint(r.Model.gameObject, "#3F6E9A", 0.35f);
                    var house = Shapes.Box(r.Model, new Vector3(0, 2.0f, -1.6f), new Vector3(1.4f, 1.3f, 1.4f), Shapes.Mat(Shapes.Hex("#ECEBE6"), 0.3f), "Wheelhouse");
                    Shapes.Box(r.Model, new Vector3(0, 1.4f, 2.4f), new Vector3(1.6f, 0.5f, 1.2f), Shapes.Mat(Shapes.Hex("#C9A227"), 0.1f), "Nets");
                }
                // Haze grey warships, a dark grey boat, a weathered gunboat: lifted so they read in the sun.
                if (side == 0 && (kind == "destroyer" || kind == "patrolboat")) ArmyKit.Tint(r.Model.gameObject, "#9AA3AB", 0.5f);
                if (kind == "sub") ArmyKit.Tint(r.Model.gameObject, "#46525C", 0.45f);
                if (kind == "gunboat" || kind == "skiff") ArmyKit.Tint(r.Model.gameObject, "#8A8676", 0.45f);
                if (side == 0 && kind == "freighter") ArmyKit.Tint(r.Model.Find("Body") != null ? r.Model.Find("Body").gameObject : r.Model.gameObject, "#3A4E66", 0.25f);
            }
            // A white wake behind every hull.
            var w = new GameObject(kind + " wake");
            w.transform.SetParent(deployMap.transform, false);
            var tr = w.AddComponent<TrailRenderer>();
            tr.sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            tr.alignment = LineAlignment.TransformZ;
            w.transform.rotation = Quaternion.Euler(90, 0, 0);
            tr.time = kind == "destroyer" || kind == "freighter" ? 9 : 5;
            float beam = ShipHalf(kind) * 2;
            tr.widthCurve = new AnimationCurve(new Keyframe(0, beam * 0.8f), new Keyframe(1, beam * 3.2f));
            tr.colorGradient = new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, alphaKeys = new[] { new GradientAlphaKey(0.75f, 0), new GradientAlphaKey(0, 1) } };
            tr.minVertexDistance = 1.2f;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.emitting = false;
            r.Wake = tr;
            ships.Add(r);
            return r;
        }

        void ClearShips()
        {
            foreach (var r in ships) { if (r.Root != null) Destroy(r.Root.gameObject); if (r.Wake != null) Destroy(r.Wake.gameObject); }
            ships.Clear();
            myShip = null;
            foreach (var t in torps) if (t.T != null) Destroy(t.T.gameObject);
            torps.Clear();
            foreach (var c in charges) if (c.Go != null) Destroy(c.Go);
            charges.Clear();
        }

        bool ShipFits(Rig3 r, Vector3 at, float yaw)
        {
            var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            float len = ShipLen(r.Kind), half = ShipHalf(r.Kind);
            return fleetMap.SeaOpen(at + f * len * 0.9f, half * 0.6f) && fleetMap.SeaOpen(at - f * len * 0.9f, half * 0.6f) && fleetMap.SeaOpen(at, half);
        }

        void MoveShip(Rig3 r, float throttle, float turn, float dt)
        {
            var (top, acc, rate) = Handling(r.Kind);
            if (r.Kind == "sub" && subDepth > 0) top *= 0.85f;
            float want = throttle * top * (throttle < 0 ? 0.35f : 1);
            r.Speed = Mathf.MoveTowards(r.Speed, want, dt * acc * (Mathf.Abs(want) < Mathf.Abs(r.Speed) ? 1.4f : 1));
            // Rudders only bite with water moving past them.
            float bite = Mathf.Clamp01(Mathf.Abs(r.Speed) / (top * 0.3f)) * 0.85f + 0.15f;
            float yaw = r.Yaw + turn * rate * bite * dt * (r.Speed < -0.1f ? -1 : 1);
            var at = r.Root.position + Quaternion.Euler(0, yaw, 0) * Vector3.forward * r.Speed * dt;
            if (ShipFits(r, at, yaw)) { r.Yaw = yaw; at.y = r.Root.position.y; r.Root.position = at; }
            else if (ShipFits(r, r.Root.position, yaw)) { r.Yaw = yaw; r.Speed *= 0.5f; }
            else r.Speed = Mathf.MoveTowards(r.Speed, 0, dt * 6);
            // Riding the swell: big hulls barely move, skiffs bounce and lean into turns.
            r.Bob += dt;
            float size = Mathf.Clamp(ShipLen(r.Kind) / 8f, 1, 5);
            float fast = Mathf.Clamp01(Mathf.Abs(r.Speed) / top);
            float pitch = Mathf.Sin(r.Bob * 0.8f + size) * 1.8f / size - (r.Kind == "skiff" || r.Kind == "patrolboat" ? fast * 4 : 0);
            float roll = Mathf.Sin(r.Bob * 0.55f) * 2.6f / size - turn * fast * (r.Kind == "skiff" ? 9 : r.Kind == "destroyer" ? -2.5f : 4);
            float y = r.Kind == "sub" && r == myShip ? Mathf.MoveTowards(r.Root.position.y, SubY(subDepth), dt * 2.2f) : r.Kind == "sub" ? r.Root.position.y : Workplace.SeaY + Mathf.Sin(r.Bob * 0.9f) * 0.25f / size;
            if (r.Kind == "sub" && r == myShip && subDepth > 0) { pitch = (SubY(subDepth) < r.Root.position.y - 0.3f ? 4 : SubY(subDepth) > r.Root.position.y + 0.3f ? -4 : 0); roll *= 0.2f; }
            var p = r.Root.position; p.y = y; r.Root.position = p;
            r.Root.rotation = Quaternion.Euler(pitch, r.Yaw, roll);
            if (r.Wake != null)
            {
                var f = Quaternion.Euler(0, r.Yaw, 0) * Vector3.forward;
                var stern = r.Root.position - f * ShipLen(r.Kind) * 0.85f;
                r.Wake.transform.position = new Vector3(stern.x, Workplace.SeaY + 0.06f, stern.z);
                r.Wake.emitting = Mathf.Abs(r.Speed) > 1.2f && !(r.Kind == "sub" && r.Root.position.y < SubY(1) - 1);
            }
        }

        void SteerShip(Rig3 r, float dt)
        {
            if (r.Path == null || r.PathAt >= r.Path.Count || r.Stop) { MoveShip(r, 0, 0, dt); return; }
            var goal = r.Path[r.PathAt];
            var to = Flat(goal - r.Pos);
            if (to.magnitude < ShipLen(r.Kind) * 0.6f + 8) { r.PathAt++; if (r.PathAt >= r.Path.Count && r.Loop) r.PathAt = 0; return; }
            float ang = Vector3.SignedAngle(Quaternion.Euler(0, r.Yaw, 0) * Vector3.forward, to, Vector3.up);
            float throttle = Mathf.Abs(ang) > 70 ? 0.4f : Mathf.Lerp(1, 0.55f, Mathf.Abs(ang) / 70f);
            if (r.PathAt == r.Path.Count - 1 && to.magnitude < 60 && !r.Loop) throttle *= Mathf.Clamp01(to.magnitude / 60f) + 0.15f;
            MoveShip(r, throttle * (r.Side == 0 && r.Kind == "freighter" ? 0.8f : 1), Mathf.Clamp(ang / 25f, -1, 1), dt);
        }

        /// Head for a point (or away from it when flee) at a given throttle.
        void ShipToward(Rig3 r, Vector3 at, float throttle, float dt, float sideways = 0)
        {
            var to = Flat(at - r.Pos);
            if (sideways != 0) to = Vector3.Cross(Vector3.up, to) * sideways + to * 0.25f;
            float ang = Vector3.SignedAngle(Quaternion.Euler(0, r.Yaw, 0) * Vector3.forward, to, Vector3.up);
            // About to run into rocks: turn away from them.
            var ahead = r.Pos + Quaternion.Euler(0, r.Yaw, 0) * Vector3.forward * (ShipLen(r.Kind) + 18);
            if (!fleetMap.SeaOpen(ahead, ShipHalf(r.Kind))) ang = 90;
            MoveShip(r, throttle, Mathf.Clamp(ang / 25f, -1, 1), dt);
        }

        void ShipDown(Rig3 r)
        {
            r.Speed = 0; r.Burned = Time.time;
            Blast(r.Pos + Vector3.up * 2);
            SeaSplash(r.Pos, 3);
            if (r.Model != null) ArmyKit.Tint(r.Model.gameObject, "#24221F", 0.6f);
            Fire(r.Root, Mathf.Clamp(ShipHalf(r.Kind), 1, 3.5f));
            PlayClip(Resources.Load<AudioClip>("PocketPet/Places/thunder_near"), Mathf.Clamp01(1.2f - Flat(r.Pos - You.transform.position).magnitude / 400f));
            if (r.Side == 1) { missionKills++; Radio(OnSub ? "Sonar" : "Chief Torres", r.Kind == "freighter" ? "She's breaking up! The freighter's going down!" : r.Kind == "gunboat" ? "Gunboat's sinking!" : "Fast boat's down!"); }
            if (r.Side == 2) { civHits++; Reprimand("Check fire! Check fire! That was a fishing boat!", true); }
            if (r == myShip) { Save.hp = 0; Medevac(); return; }
            StartCoroutine(Sink(r));
        }

        IEnumerator Sink(Rig3 r)
        {
            float roll = Random.Range(18f, 34f) * (Random.value < 0.5f ? -1 : 1), pitch = Random.Range(-9f, 9f);
            float t = 0, secs = r.Kind == "skiff" || r.Kind == "fishing" ? 7 : 22;
            var from = r.Root.position;
            if (r.Wake != null) r.Wake.emitting = false;
            while (t < secs && r.Root != null)
            {
                t += Time.deltaTime;
                float k = t / secs;
                r.Root.position = from + Vector3.down * (ShipHalf(r.Kind) * 2.6f + 4) * k * k;
                r.Root.rotation = Quaternion.Euler(pitch * k, r.Yaw, roll * Mathf.Sqrt(k));
                yield return null;
            }
            if (r.Root != null) r.Root.gameObject.SetActive(false);
        }

        // ---------- Water effects ----------

        void SeaSplash(Vector3 at, float size, float top = Workplace.SeaY)
        {
            var go = new GameObject("Splash"); go.transform.position = new Vector3(at.x, top + 0.1f, at.z);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.duration = 0.3f; main.loop = false; main.startLifetime = 1.4f + size * 0.2f; main.startSpeed = 5 + size * 3; main.startSize = 0.8f + size * 0.5f;
            main.startColor = new Color(0.92f, 0.96f, 1f, 0.85f); main.gravityModifier = 1.1f; main.maxParticles = 80;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, (short)(14 + size * 10)) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12; sh.radius = 0.3f + size * 0.3f;
            go.transform.rotation = Quaternion.Euler(-90, 0, 0);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            ps.Play(); Destroy(go, 4);
            var ring = Shapes.Cylinder(null, go.transform.position, new Vector3(size, 0.02f, size), Shapes.Mat(new Color(0.9f, 0.95f, 1f, 1), 0.6f), "Foam ring");
            ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            StartCoroutine(Grow(ring, 1.2f, size * 4));
        }

        /// A big shell or torpedo hit: fireball if it's on a hull, a tall white column if it's water.
        void Boom(Vector3 at, bool water)
        {
            if (water) SeaSplash(at, 4); else Blast(at);
            float d = Flat(at - You.transform.position).magnitude;
            PlayClip(Resources.Load<AudioClip>(d > 140 ? "PocketPet/Places/thunder_far" : "PocketPet/Places/thunder_near"), Mathf.Clamp01(1.3f - d / 500f) * 0.9f);
            PlayClip(Arms.Sound("shotgun"), Mathf.Clamp01(1.0f - d / 160f));
        }

        // ---------- Boarding and the HUD ----------

        void BoardShip(Rig3 s)
        {
            myShip = s;
            You.ResetAll();
            ShowPlayer(false);
            if (shipCam == null) shipCam = new GameObject("Ship camera target").transform;
            shipCam.SetParent(deployMap.transform, false);
            Rig.Mode = CameraRig.View.Overview;
            Rig.MaxDistanceOverride = s.Kind == "destroyer" ? 110 : 80;
            Rig.FollowTarget = shipCam;
            Rig.Yaw = s.Yaw; Rig.Pitch = s.Kind == "destroyer" ? 13 : 16; Rig.Distance = s.Kind == "destroyer" ? 62 : 50;
            ShipCamTick();
            Rig.Snap();
            deckReadyAt = Time.time + 1; tubeReadyAt = Time.time; tubes = 4; subDepth = 0; periscope = false; photos = 0;
            BuildShipUi();
            var sp = s.Model != null ? s.Model.Find("Periscope") : null;
            if (sp != null) scopeBase = sp.localPosition;
            if (seaSound == null)
            {
                seaSound = gameObject.AddComponent<AudioSource>();
                seaSound.clip = Resources.Load<AudioClip>("PocketPet/Places/waves"); seaSound.loop = true; seaSound.spatialBlend = 0; seaSound.volume = 0.5f;
            }
            if (seaSound.clip != null && !seaSound.isPlaying) seaSound.Play();
            if (s.Kind == "sub") Radio("XO Park", "Boat's yours, Captain. Dive with minus, surface with plus. Periscope's up at periscope depth.");
            else if (shipHelm) Radio("Chief Torres", "Gun's manned, Captain. You have the conn. I'll take what you put in front of me.");
            else Radio("Cmdr. Reyes", "I have the conn. You're on the 5-inch. Swipe to train the gun, FIRE to shoot, hold GUNS for the close-in mount.");
        }

        void LeaveShip()
        {
            if (periscope) ScopeOff();
            if (shipUi != null) shipUi.gameObject.SetActive(false);
            ShowPlayer(true);
            myShip = null;
            gunsDown = false;
            Rig.MaxDistanceOverride = 0;
            if (seaSound != null) seaSound.Stop();
            if (Deployed && deployMap == fleetMap && fleetMap != null) { You.Place(fleetMap.FleetSpawn, 180); DeployCamera(180); }
            else if (Deployed) DeployCamera(0);
        }

        void ShipCamTick()
        {
            if (myShip == null || shipCam == null) return;
            var p = myShip.Pos;
            shipCam.position = new Vector3(p.x, Mathf.Max(p.y, Workplace.SeaY) + (myShip.Kind == "destroyer" ? 7 : myShip.Kind == "sub" ? 3 : 2), p.z);
        }

        void BuildShipUi()
        {
            if (shipUi == null)
            {
                shipUi = Ui.Rect("Ship", Hud.Safe);
                Ui.Stretch(shipUi);
                Button Btn(string name, string icon, Color bg, Color fg, float size, Vector2 at, string caption, System.Action tap, System.Action<bool> hold, out Image img)
                {
                    var b = Hud.RoundButton(shipUi, icon, bg, fg, size, tap, out img);
                    b.name = name;
                    AtCorner(img, at.x, at.y, size / 2);
                    Hud.AddCaption(img.transform, caption);
                    if (hold != null) b.gameObject.AddComponent<HoldButton>().Changed = d => hold(d);
                    return b;
                }
                Btn("Deck gun", "crosshair", Shapes.Hex("#E2463A"), Color.white, 182, new Vector2(97, 150), "Deck gun", () => deckFire = true, null, out deckImg);
                deckText = Ui.Label("Ready", deckImg.transform, "", 22, Color.white, true);
                Ui.Place(deckText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(120, 30)); Hud.Fit(deckText, 12);
                Btn("Guns", "crosshair", Hud.Glass, Hud.Gold, 128, new Vector2(258, 270), "Guns", null, d => gunsDown = d, out _);
                Btn("Torpedo", "crosshair", Shapes.Hex("#E2463A"), Color.white, 182, new Vector2(97, 150), "Torpedo", () => torpFire = true, null, out var torpImg);
                var tt = Ui.Label("Tubes", torpImg.transform, "", 22, Color.white, true); tt.name = "Tubes";
                Ui.Place(tt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(120, 30));
                Btn("Dive", "minus", Hud.Glass, Hud.Mint, 120, new Vector2(300, 97), "Dive", () => SetDepth(subDepth + 1), null, out _);
                Btn("Surface", "plus", Hud.Glass, Hud.Mint, 128, new Vector2(258, 270), "Surface", () => SetDepth(subDepth - 1), null, out _);
                Btn("Scope", "find", Hud.Glass, Hud.Gold, 108, new Vector2(436, 110), "Periscope", () => { if (periscope) ScopeOff(); else ScopeOn(); }, null, out _);
                Btn("Photo", "pin", Hud.Glass, Hud.Gold, 108, new Vector2(410, 250), "Photo", () => photoTap = true, null, out _);
                var card = Hud.Card("Hull", shipUi, Hud.Glass);
                Ui.Place(card.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(560, 70));
                shipHullText = Ui.Label("Hull text", card.transform, "HULL", 20, Color.white, true, TextAnchor.MiddleLeft);
                Ui.Place(shipHullText.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(150, 40));
                var back = Ui.Panel("Bar back", card.transform, new Color(1, 1, 1, 0.12f), false, 1.6f);
                Ui.Place(back.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(170, 0), new Vector2(200, 22));
                shipHullBar = Ui.Panel("Bar", back.transform, Shapes.Hex("#7FA2B8"), false, 1.6f);
                Ui.Place(shipHullBar.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(200, 22));
                depthText = Ui.Label("Speed", card.transform, "", 19, Hud.Gold, true, TextAnchor.MiddleRight);
                Ui.Place(depthText.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-16, 0), new Vector2(190, 40));
                // Sonar / radar: a round scope top-left with a dot for every contact.
                var sc = Ui.Panel("Sonar", shipUi, new Color(0.04f, 0.12f, 0.08f, 0.82f), false, 1.6f);
                sonar = sc.rectTransform;
                sc.sprite = Icons.Ring(0.5f);
                Ui.Place(sonar, new Vector2(0, 1), new Vector2(0, 1), new Vector2(130, -230), new Vector2(220, 220));
                var ringIn = Ui.Panel("Ring", sonar, new Color(0.3f, 0.9f, 0.5f, 0.35f), false, 1.6f);
                ringIn.sprite = Icons.Ring(0.06f);
                Ui.Place(ringIn.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 120));
                var me = Ui.Panel("Me", sonar, new Color(0.6f, 1f, 0.7f, 1), false, 1.6f);
                Ui.Place(me.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8, 16));
                var sl = Ui.Label("Sonar label", sonar, "", 17, new Color(0.6f, 1f, 0.7f, 1), true);
                sl.name = "Sonar label";
                Ui.Place(sl.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -18), new Vector2(220, 30));
            }
            shipUi.gameObject.SetActive(true);
            bool sub = myShip != null && myShip.Kind == "sub";
            foreach (Transform t in shipUi)
            {
                if (t.name == "Deck gun") t.gameObject.SetActive(!sub);
                if (t.name == "Guns") t.gameObject.SetActive(!sub && !shipHelm);
                if (t.name == "Torpedo" || t.name == "Dive" || t.name == "Surface" || t.name == "Scope") t.gameObject.SetActive(sub);
                if (t.name == "Photo") t.gameObject.SetActive(false);
            }
            shipUi.Find("Sonar").Find("Sonar label").GetComponent<Text>().text = sub ? "SONAR" : "RADAR";
        }

        void SetDepth(int d)
        {
            if (myShip == null || myShip.Kind != "sub") return;
            d = Mathf.Clamp(d, 0, 2);
            if (d == subDepth) return;
            if (d == 2 && periscope) ScopeOff();
            subDepth = d;
            Sfx("ui_click_002", 0.4f);
            Radio("XO Park", d == 0 ? "Surface, surface! Blow all ballast." : d == 1 ? "Periscope depth. Up scope when you're ready." : "Make your depth 90 feet. Rig for silent running.", 2.6f);
        }

        // ---------- The periscope ----------

        void ScopeOn()
        {
            if (myShip == null || subDepth > 1) { Toast("Come up to periscope depth first", true); return; }
            periscope = true;
            scopeYaw = myShip.Yaw; scopeZoom = 1;
            Rig.Mode = CameraRig.View.Scope;
            Rig.Cam.nearClipPlane = 0.1f;
            if (scopeUi2 == null)
            {
                scopeUi2 = Ui.Rect("Periscope", Hud.Root);
                Ui.Stretch(scopeUi2);
                // Black all round a round lens, with a range-finding cross.
                var tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
                for (int y = 0; y < 256; y++)
                    for (int x = 0; x < 256; x++)
                    {
                        float d = new Vector2(x - 127.5f, y - 127.5f).magnitude / 127.5f;
                        tex.SetPixel(x, y, new Color(0, 0, 0, Mathf.SmoothStep(0, 1, (d - 0.9f) / 0.08f)));
                    }
                tex.Apply();
                var lensImg = new GameObject("Lens", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                lensImg.transform.SetParent(scopeUi2, false); lensImg.texture = tex; lensImg.raycastTarget = false;
                var ar = lensImg.gameObject.AddComponent<AspectRatioFitter>(); ar.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth; ar.aspectRatio = 1;
                var lens = lensImg.rectTransform; lens.anchorMin = new Vector2(0.5f, 0); lens.anchorMax = new Vector2(0.5f, 1); lens.pivot = new Vector2(0.5f, 0.5f); lens.anchoredPosition = lens.sizeDelta = Vector2.zero;
                foreach (int s in new[] { -1, 1 })
                {
                    var side = Ui.Panel("Side", scopeUi2, Color.black, false, 0);
                    side.raycastTarget = false;
                    side.rectTransform.anchorMin = new Vector2(s < 0 ? 0 : 0.5f, 0); side.rectTransform.anchorMax = new Vector2(s < 0 ? 0.5f : 1, 1);
                    side.rectTransform.pivot = new Vector2(s < 0 ? 0 : 1, 0.5f);
                    float half = Hud.Root.rect.height / 2 - 2; side.rectTransform.offsetMin = new Vector2(s < 0 ? 0 : half, 0); side.rectTransform.offsetMax = new Vector2(s < 0 ? -half : 0, 0);
                    side.name = s < 0 ? "Left" : "Right";
                }
                var cross = new Color(0.05f, 0.05f, 0.05f, 0.9f);
                var h = Ui.Panel("Cross h", scopeUi2, cross, false, 0); h.raycastTarget = false;
                Ui.Place(h.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 3));
                var v = Ui.Panel("Cross v", scopeUi2, cross, false, 0); v.raycastTarget = false;
                Ui.Place(v.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3, 900));
                for (int i = -4; i <= 4; i++)
                {
                    if (i == 0) continue;
                    var tick = Ui.Panel("Tick", scopeUi2, cross, false, 0); tick.raycastTarget = false;
                    Ui.Place(tick.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(i * 90, 0), new Vector2(3, i % 2 == 0 ? 34 : 18));
                }
                var bearing = Ui.Label("Bearing", scopeUi2, "", 30, new Color(1f, 0.82f, 0.35f), true);
                bearing.name = "Bearing";
                Ui.Place(bearing.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -250), new Vector2(700, 50));
                var range = Ui.Label("Range", scopeUi2, "", 26, new Color(1f, 0.82f, 0.35f), true);
                range.name = "Range";
                Ui.Place(range.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(700, 44));
            }
            scopeUi2.gameObject.SetActive(true);
            scopeUi2.SetSiblingIndex(Mathf.Max(0, Hud.Safe.GetSiblingIndex()));
            Sfx("ui_open_002", 0.4f);
            if (Save.First("periscope")) Toast("Swipe to turn the periscope. Put a ship on the cross and fire a torpedo: it runs down the bearing you're looking at.");
        }

        void ScopeOff()
        {
            periscope = false;
            if (scopeUi2 != null) scopeUi2.gameObject.SetActive(false);
            Rig.Mode = CameraRig.View.Overview;
            Rig.Cam.fieldOfView = 42;
            Rig.Cam.nearClipPlane = 0.3f;
            Rig.Yaw = scopeYaw;
            Rig.Snap();
        }

        void ScopeTick(float dt)
        {
            var s = myShip;
            var scope = s.Model != null ? s.Model.Find("Periscope") : null;
            var head = s.Pos + Vector3.up * 12.4f;
            if (scope != null) head = scope.position + s.Root.up * 4.2f;
            head.y = Mathf.Max(head.y, Workplace.SeaY + 0.9f);
            // Swipe to turn it (anywhere that isn't a button).
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.phase == TouchPhase.Began && scopeFinger < 0 && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject(t.fingerId))) { scopeFinger = t.fingerId; scopeLast = t.position; }
                    if (t.fingerId == scopeFinger)
                    {
                        scopeYaw += (t.position.x - scopeLast.x) * 0.12f * (1080f / Mathf.Max(Screen.height, 1)) / scopeZoom;
                        scopeLast = t.position;
                        if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) scopeFinger = -1;
                    }
                }
            }
            else if (Input.GetMouseButton(0))
            {
                if (Input.GetMouseButtonDown(0)) scopeLast = Input.mousePosition;
                scopeYaw += (Input.mousePosition.x - scopeLast.x) * 0.12f;
                scopeLast = Input.mousePosition;
            }
            float bob = Mathf.Sin(Time.time * 1.3f) * 0.6f;
            Rig.Cam.transform.position = head + Vector3.up * Mathf.Sin(Time.time * 0.9f) * 0.15f;
            Rig.Cam.transform.rotation = Quaternion.Euler(bob * 0.5f, scopeYaw, bob * 0.3f);
            Rig.Cam.fieldOfView = 30 / scopeZoom;
            // Waves wash over the lens when the boat rolls low.
            var target = ScopeTarget(out float dist);
            scopeUi2.Find("Bearing").GetComponent<Text>().text = "BEARING " + Mathf.RoundToInt(Mathf.Repeat(scopeYaw, 360)).ToString("000") + "°";
            scopeUi2.Find("Range").GetComponent<Text>().text = target != null ? ShipName(target) + "  ·  " + Mathf.RoundToInt(dist) + " m" : "";
        }

        Rig3 ScopeTarget(out float dist)
        {
            Rig3 best = null; dist = 0; float bestAng = 4;
            var f = Quaternion.Euler(0, scopeYaw, 0) * Vector3.forward;
            foreach (var r in ships)
            {
                if (r == myShip || r.Dead || r.Root == null) continue;
                var to = Flat(r.Pos - myShip.Pos);
                if (to.magnitude > 900) continue;
                float ang = Vector3.Angle(f, to) - Mathf.Atan2(ShipHalf(r.Kind) * 2, to.magnitude) * Mathf.Rad2Deg;
                if (ang < bestAng) { bestAng = ang; best = r; dist = to.magnitude; }
            }
            return best;
        }

        static string ShipName(Rig3 r) => r.Side == 2 ? "Fishing boat" : r.Kind == "freighter" ? (r.Side == 0 ? "Supply ship" : "Arms freighter") : r.Kind == "gunboat" ? "Red Talon gunboat" : r.Kind == "skiff" ? "Fast attack boat" : r.Kind == "patrolboat" ? "Patrol boat" : r.Kind;

        // ---------- Weapons ----------

        /// What the deck gun or guns are on: the nearest hull close to where the barrel points.
        Rig3 GunTarget(Rig3 me, float yaw, float cone, float range, bool small)
        {
            Rig3 best = null; float bestScore = float.MaxValue;
            var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            foreach (var r in ships)
            {
                if (r == me || r.Dead || r.Side == me.Side || r.Root == null) continue;
                if (r.Kind == "sub" && r.Root.position.y < SubY(0) - 1) continue;
                if (small && r.Kind != "skiff" && r.Kind != "fishing" && r.Kind != "gunboat") continue;
                var to = Flat(r.Pos - me.Pos);
                float d = to.magnitude;
                if (d > range) continue;
                float ang = Vector3.Angle(f, to) - Mathf.Atan2(ShipHalf(r.Kind) * 2, d) * Mathf.Rad2Deg;
                if (ang > cone) continue;
                float score = ang * 3 + d * 0.02f + (r.Side == 2 ? 6 : 0);
                if (score < bestScore) { bestScore = score; best = r; }
            }
            return best;
        }

        Vector3 GunMuzzle(Rig3 r)
        {
            if (r.Gun != null) return r.Gun.position + Quaternion.Euler(0, r.Yaw + r.TurretYaw, 0) * Vector3.forward * (r.Kind == "destroyer" ? 6.5f : 2.5f);
            return r.Pos + Vector3.up * 3 + Quaternion.Euler(0, r.Yaw, 0) * Vector3.forward * ShipLen(r.Kind) * 0.6f;
        }

        void ShipCannon(Rig3 from, Rig3 target, float hitChance, float dmg)
        {
            var at = GunMuzzle(from);
            var flash = Shapes.Ball(null, at, from.Kind == "destroyer" ? 1.6f : 0.9f, Shapes.Glow(Shapes.Hex("#FFD27A")), "Muzzle blast");
            var l = flash.AddComponent<Light>(); l.type = LightType.Point; l.range = 20; l.intensity = 6; l.color = Shapes.Hex("#FFB35A"); l.shadows = LightShadows.None;
            Destroy(flash, 0.09f);
            float dist = (at - You.transform.position).magnitude;
            PlayClip(Arms.Sound("sniper"), Mathf.Clamp01(1.2f - dist / 220f));
            PlayClip(Arms.Sound("shotgun"), Mathf.Clamp01(1.0f - dist / 220f) * 0.8f);
            Vector3 aim;
            bool hit = target != null && Random.value < hitChance;
            if (target != null) aim = target.Pos + Vector3.up * (target.Kind == "skiff" ? 0.8f : 2.4f) + Quaternion.Euler(0, target.Yaw, 0) * Vector3.forward * target.Speed * 0.3f;
            else aim = at + Quaternion.Euler(0, from.Yaw + from.TurretYaw, 0) * Vector3.forward * 260;
            if (!hit) aim += new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)).normalized * Random.Range(ShipHalf(target != null ? target.Kind : "skiff") + 2, 14);
            if (!hit) aim.y = Workplace.SeaY;
            var tr = new GameObject("Shell"); var lr = tr.AddComponent<LineRenderer>();
            if (tracerMat == null) tracerMat = Shapes.Glow(Shapes.Hex("#FFE7A3"));
            lr.sharedMaterial = tracerMat; lr.positionCount = 2; lr.SetPosition(0, at); lr.SetPosition(1, aim); lr.startWidth = 0.22f; lr.endWidth = 0.06f;
            Destroy(tr, 0.08f);
            if (hit) { HurtRig(target, dmg, aim); Boom(aim, false); }
            else Boom(aim, true);
        }

        void ShipMg(Rig3 from, Rig3 target, Vector3 muzzle, float chance, float dmg, bool mine)
        {
            bool hit = Random.value < chance;
            var aim = target.Pos + Vector3.up * (target.Kind == "skiff" || target.Kind == "fishing" ? 0.9f : 2.2f);
            var end = hit ? aim + Random.insideUnitSphere * 0.4f : new Vector3(aim.x + Random.Range(-4f, 4f), Workplace.SeaY, aim.z + Random.Range(-4f, 4f));
            Shot(muzzle, end, Arms.Guns[GunKey("m60")], mine);
            if (hit) HurtRig(target, dmg, end);
            else if (Random.value < 0.5f) SeaSplash(end, 0.3f);
        }

        void FireTorpedo(Rig3 from, float yaw, Rig3 lockOn)
        {
            var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var go = Shapes.Cylinder(null, from.Pos + f * ShipLen(from.Kind) * 0.9f, new Vector3(0.53f, 3, 0.53f), Shapes.Mat(Shapes.Hex("#3A4048"), 0.5f), "Torpedo");
            var t = new GameObject("Torpedo").transform; t.position = new Vector3(go.transform.position.x, Workplace.SeaY - 2.5f, go.transform.position.z);
            go.transform.SetParent(t, true); go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.Euler(90, 0, 0);
            t.rotation = Quaternion.LookRotation(f);
            var w = new GameObject("Torpedo wake"); w.transform.SetParent(t, false); w.transform.localPosition = new Vector3(0, 2.4f, -2);
            var tr = w.AddComponent<TrailRenderer>();
            tr.sharedMaterial = Resources.Load<Material>("PocketPet/Particle"); tr.alignment = LineAlignment.TransformZ; w.transform.rotation = Quaternion.Euler(90, 0, 0);
            tr.time = 7; tr.widthCurve = new AnimationCurve(new Keyframe(0, 0.5f), new Keyframe(1, 2.2f));
            tr.colorGradient = new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, alphaKeys = new[] { new GradientAlphaKey(0.7f, 0), new GradientAlphaKey(0, 1) } };
            torps.Add(new Torpedo { T = t, Trail = tr, Dir = f, Born = Time.time, Side = from.Side, Lock = lockOn });
            SeaSplash(t.position, 1.2f);
            PlayClip(Arms.Sound("shotgun"), 0.3f);
            Radio(from == myShip ? "Weapons" : "Sonar", from == myShip ? "Tube " + (5 - tubes) + " fired electrically. Torpedo running." : "Torpedo in the water!", 2.4f);
        }

        void TorpsTick(float dt)
        {
            for (int i = torps.Count - 1; i >= 0; i--)
            {
                var t = torps[i];
                if (t.T == null) { torps.RemoveAt(i); continue; }
                // Acoustic homing: in the last stretch it turns onto whatever it hears ahead.
                if (t.Lock == null || t.Lock.Dead)
                {
                    t.Lock = null;
                    foreach (var r in ships)
                    {
                        if (r.Dead || r.Side == t.Side || r.Kind == "sub" || r.Root == null) continue;
                        var to = Flat(r.Pos - t.T.position);
                        if (to.magnitude < 160 && Vector3.Angle(t.Dir, to) < 18) { t.Lock = r; break; }
                    }
                }
                if (t.Lock != null)
                {
                    var to = Flat(t.Lock.Pos - t.T.position).normalized;
                    t.Dir = Vector3.RotateTowards(t.Dir, to, dt * 0.35f, 0).normalized;
                }
                t.T.position += t.Dir * 24 * dt;
                t.T.rotation = Quaternion.LookRotation(t.Dir);
                bool gone = Time.time - t.Born > 32 || !fleetMap.SeaOpen(t.T.position, 0);
                foreach (var r in ships)
                {
                    if (r.Dead || r.Side == t.Side || r.Kind == "sub" || r.Root == null) continue;
                    var local = Quaternion.Inverse(Quaternion.Euler(0, r.Yaw, 0)) * Flat(t.T.position - r.Pos);
                    if (Mathf.Abs(local.x) < ShipHalf(r.Kind) + 0.8f && Mathf.Abs(local.z) < ShipLen(r.Kind) + 0.5f)
                    {
                        var at = new Vector3(t.T.position.x, Workplace.SeaY, t.T.position.z);
                        Boom(at, true); Blast(at + Vector3.up * 2);
                        HurtRig(r, 1500, at);
                        if (r.Side == 2) { }
                        else Radio("Sonar", r.Dead ? "Hit! Breaking-up noises on the bearing!" : "Hit! She's still making way!", 2.6f);
                        if (holdFire && t.Side == 0) { }
                        gone = true; break;
                    }
                }
                if (gone) { if (t.Trail != null) { t.Trail.transform.SetParent(null, true); t.Trail.emitting = false; Destroy(t.Trail.gameObject, 7); } Destroy(t.T.gameObject); torps.RemoveAt(i); }
            }
        }

        void DropCharge(Vector3 at)
        {
            var go = Shapes.Cylinder(null, new Vector3(at.x, Workplace.SeaY + 0.3f, at.z), new Vector3(0.6f, 0.4f, 0.6f), Shapes.Mat(Shapes.Hex("#2A2C2E"), 0.3f), "Depth charge");
            SeaSplash(at, 0.6f);
            charges.Add(new Charge { Go = go, At = at, Boom = Time.time + 2.6f });
        }

        void ChargesTick(float dt)
        {
            for (int i = charges.Count - 1; i >= 0; i--)
            {
                var c = charges[i];
                if (c.Go != null) c.Go.transform.position += Vector3.down * dt * 3;
                if (Time.time < c.Boom) continue;
                if (c.Go != null) Destroy(c.Go);
                charges.RemoveAt(i);
                SeaSplash(c.At, 5);
                float d = Flat(c.At - You.transform.position).magnitude;
                PlayClip(Resources.Load<AudioClip>("PocketPet/Places/thunder_near"), Mathf.Clamp01(1.4f - d / 300f));
                if (myShip != null && myShip.Kind == "sub")
                {
                    float hd = Flat(myShip.Pos - c.At).magnitude;
                    if (hd < 24)
                    {
                        HurtRig(myShip, 460 * (1 - hd / 24) * (subDepth == 2 ? 0.75f : 1), myShip.Pos);
                        CameraRig.Woozy = Mathf.Max(CameraRig.Woozy, 0.6f);
                    }
                }
            }
            if (CameraRig.Woozy > 0) CameraRig.Woozy = Mathf.MoveTowards(CameraRig.Woozy, 0, dt * 0.4f);
        }

        // ---------- The player's ship every frame ----------

        void ShipTick(float dt)
        {
            var s = myShip;
            if (s == null || s.Dead) return;
            bool sub = s.Kind == "sub";
            if (shipHelm)
            {
                var v = Hud.Stick.Value;
                MoveShip(s, Mathf.Clamp(v.y * 1.3f, -1, 1), Mathf.Clamp(v.x * 1.3f, -1, 1), dt);
            }
            else SteerShip(s, dt);
            You.transform.position = new Vector3(s.Pos.x, 0, s.Pos.z);
            ShipCamTick();
            if (periscope) ScopeTick(dt);
            // Periscope up or down.
            var scope = s.Model != null ? s.Model.Find("Periscope") : null;
            if (scope != null) scope.localPosition = Vector3.MoveTowards(scope.localPosition, scopeBase + new Vector3(0, subDepth == 2 ? -3.5f : 0, 0), dt * 2);
            if (!sub)
            {
                // The deck gun trains with the camera, the way the tank turret does.
                s.TurretYaw = Mathf.MoveTowardsAngle(s.TurretYaw, Mathf.DeltaAngle(0, Rig.Yaw - s.Yaw), 30 * dt);
                s.TurretYaw = Mathf.Clamp(Mathf.DeltaAngle(0, s.TurretYaw), -150, 150);
                if (s.Turret != null) s.Turret.localRotation = Quaternion.Euler(0, s.TurretYaw, 0);
                var target = GunTarget(s, s.Yaw + s.TurretYaw, 7, 480, false);
                bool ready = Time.time >= deckReadyAt;
                bool mine = !shipHelm;
                if (deckFire && mine)
                {
                    deckFire = false;
                    if (ready)
                    {
                        deckReadyAt = Time.time + 2.4f;
                        float d = target != null ? Flat(target.Pos - s.Pos).magnitude : 0;
                        float chance = target == null ? 0 : Mathf.Clamp(0.95f - d / 700f - (target.Kind == "skiff" ? 0.3f : 0) - Mathf.Abs(target.Speed) * 0.01f, 0.2f, 0.92f) + (Save.armyMedals.Contains("Silver Star") ? 0.1f : 0);
                        if (holdFire) DeployFired(s.Pos, s.Pos, true);
                        ShipCannon(s, target, chance, 520);
                    }
                    else Sfx("ui_error_004", 0.3f);
                }
                deckFire = false;
                if (shipHelm && Time.time >= deckReadyAt && !holdFire)
                {
                    // Chief Torres on the gun: shoots at whatever's in range.
                    Rig3 near = null; float nd = 380;
                    foreach (var r in ships) { if (r.Side != 1 || r.Dead || r.Root == null || r.Kind == "sub") continue; float dd = Flat(r.Pos - s.Pos).magnitude; if (dd < nd) { nd = dd; near = r; } }
                    if (near != null)
                    {
                        AimTurret(s, near.Pos, dt, 40);
                        if (TurretOn(s, near.Pos, 6)) { deckReadyAt = Time.time + Random.Range(3.4f, 4.6f); ShipCannon(s, near, Mathf.Clamp(0.75f - nd / 700f - (near.Kind == "skiff" ? 0.25f : 0), 0.2f, 0.7f), 520); }
                    }
                }
                // Close-in guns: the deck gunner holds GUNS; for the captain they fire on their own.
                bool guns = mine ? gunsDown : !holdFire;
                if (guns && Time.time >= s.NextMg)
                {
                    s.NextMg = Time.time + 0.09f;
                    var small = GunTarget(s, mine ? Rig.Yaw : s.Yaw, mine ? 30 : 180, 170, true);
                    var muzzle = s.Pos + Vector3.up * 10 + Quaternion.Euler(0, s.Yaw, 0) * Vector3.forward * -16.5f;
                    if (small != null) { ShipMg(s, small, muzzle, mine ? 0.42f : 0.25f, 24, mine); lastShotAt = Time.time; if (holdFire && mine) DeployFired(muzzle, muzzle, true); }
                    else if (mine) { var end = muzzle + Quaternion.Euler(0, Rig.Yaw, 0) * Vector3.forward * 120; end.y = Workplace.SeaY; Shot(muzzle, end, Arms.Guns[GunKey("m60")], true); SeaSplash(end, 0.3f); }
                }
                if (deckText != null)
                {
                    deckText.text = !mine ? (Time.time >= deckReadyAt ? "TORRES" : "FIRING") : ready ? (target != null ? "ON TARGET" : "READY") : "LOADING";
                    deckImg.color = mine ? (ready ? (target != null ? Shapes.Hex("#FF6B5E") : Shapes.Hex("#E2463A")) : Shapes.Hex("#6E3A33")) : Shapes.Hex("#6E3A33");
                }
                ReticleOn(target != null && mine ? target.Pos + Vector3.up * 2 : (Vector3?)null);
            }
            else
            {
                // Torpedoes: down the periscope bearing when it's up, straight ahead otherwise.
                if (Time.time >= tubeReadyAt && tubes < 4) { tubes++; tubeReadyAt = Time.time + 9; if (tubes == 4) Radio("Weapons", "All tubes loaded.", 1.8f); }
                if (torpFire)
                {
                    torpFire = false;
                    if (tubes > 0 && subDepth < 2)
                    {
                        float yaw = periscope ? scopeYaw : s.Yaw;
                        var lockOn = periscope ? ScopeTarget(out _) : null;
                        tubes--; if (tubes < 4) tubeReadyAt = Mathf.Max(tubeReadyAt, Time.time + 9);
                        if (holdFire) { firedEarly++; Reprimand("Who ordered a torpedo? We're here to look, not shoot!", true); }
                        FireTorpedo(s, yaw, lockOn);
                    }
                    else { Sfx("ui_error_004", 0.3f); Toast(subDepth == 2 ? "Too deep to fire. Come up to periscope depth" : "Tubes are reloading", true); }
                }
                var tt = shipUi.Find("Torpedo").Find("Tubes").GetComponent<Text>();
                tt.text = tubes + " / 4";
                if (photoTap)
                {
                    photoTap = false;
                    float pd = 0; var target = periscope ? ScopeTarget(out pd) : null;
                    Sfx("ui_click_005", 0.6f);
                    if (target != null && target.Side == 1 && pd < 420 && !filmed.Contains(target)) { filmed.Add(target); photos++; Radio("XO Park", "Got it. " + ShipName(target) + " on film. " + (photos >= 2 && FilmedFreighter ? "That's everything. Take us home." : FilmedFreighter ? "Now one of the gunboats." : "Now the freighter."), 2.6f); }
                    else Toast(periscope ? "Nothing new on the cross. Get closer than 420 m to a Red Talon ship" : "Raise the periscope first", true);
                }
                var photo = shipUi.Find("Photo");
                if (photo != null) photo.gameObject.SetActive(mission >= 0 && Missions[mission].id == "recon" && periscope);
                ReticleOn(null);
            }
            // HUD: hull, speed, depth, the sonar dots.
            if (shipHullText != null)
            {
                shipHullBar.rectTransform.sizeDelta = new Vector2(200 * Mathf.Clamp01(s.Hp / s.MaxHp), 22);
                shipHullBar.color = s.Hp < s.MaxHp * 0.35f ? Hud.Coral : Shapes.Hex("#7FA2B8");
                shipHullText.text = "HULL " + Mathf.RoundToInt(100 * s.Hp / s.MaxHp) + "%";
                depthText.text = Mathf.RoundToInt(Mathf.Abs(s.Speed) * 1.94f) + " kn" + (sub ? "  ·  " + (subDepth == 0 ? "SURFACED" : subDepth == 1 ? "PERISCOPE" : "DEEP " + Mathf.RoundToInt(-(s.Pos.y - Workplace.SeaY) * 3.28f) + " ft") : "");
                bool show = !Hud.Busy;
                if (shipUi.gameObject.activeSelf != show) shipUi.gameObject.SetActive(show);
            }
            SonarTick();
        }

        void ReticleOn(Vector3? at)
        {
            if (reticle == null) return;
            if (at == null || Hud.Busy || periscope) { reticle.gameObject.SetActive(false); return; }
            var sp = Rig.Cam.WorldToScreenPoint(at.Value);
            if (sp.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(Hud.Root, sp, null, out var local))
            {
                reticle.gameObject.SetActive(true);
                reticle.rectTransform.anchorMin = reticle.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                reticle.rectTransform.anchoredPosition = local + Hud.Root.rect.size * (Hud.Root.pivot - new Vector2(0.5f, 0.5f));
            }
        }

        void SonarTick()
        {
            if (sonar == null || myShip == null) return;
            int n = 0;
            float range = 600;
            foreach (var r in ships)
            {
                if (r == myShip || r.Dead || r.Root == null || !r.Root.gameObject.activeSelf) continue;
                var to = Flat(r.Pos - myShip.Pos);
                if (to.magnitude > range) continue;
                var local = Quaternion.Inverse(Quaternion.Euler(0, myShip.Yaw, 0)) * to / range * 105;
                if (n >= sonarDots.Count)
                {
                    var d = Ui.Panel("Dot", sonar, Color.white, false, 1.6f);
                    d.raycastTarget = false;
                    d.sprite = Icons.Ring(1f);
                    sonarDots.Add(d);
                }
                var dot = sonarDots[n++];
                dot.gameObject.SetActive(true);
                Ui.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(local.x, local.z), Vector2.one * (r.Kind == "freighter" || r.Kind == "destroyer" ? 14 : 10));
                dot.color = r.Side == 1 ? Shapes.Hex("#FF5A4A") : r.Side == 2 ? Shapes.Hex("#E8E2C8") : Shapes.Hex("#7FE0FF");
            }
            for (int i = n; i < sonarDots.Count; i++) sonarDots[i].gameObject.SetActive(false);
        }

        // ---------- Everyone else at sea ----------

        void ShipsTick(float dt)
        {
            foreach (var r in ships)
            {
                if (r == myShip || r.Dead || r.Root == null) continue;
                switch (r.Kind)
                {
                    case "fishing":
                        if (r.Path != null) SteerShip(r, dt); else MoveShip(r, 0, 0, dt);
                        break;
                    case "skiff": SkiffAi(r, dt); break;
                    case "gunboat": GunboatAi(r, dt); break;
                    case "patrolboat": PatrolAi(r, dt); break;
                    default: if (r.Path != null) SteerShip(r, dt); else MoveShip(r, 0, 0, dt); break;
                }
            }
        }

        /// The nearest ship of the other side that a boat on side `side` would go for (subs only when surfaced).
        Rig3 Enemy(Rig3 me, float range)
        {
            Rig3 best = null; float bd = range;
            foreach (var o in ships)
            {
                if (o.Dead || o.Root == null || o.Side == me.Side || o.Side == 2) continue;
                if (o.Kind == "sub" && (o != myShip || subDepth > 0)) continue;
                float d = Flat(o.Pos - me.Pos).magnitude;
                if (d < bd) { bd = d; best = o; }
            }
            return best;
        }

        void SkiffAi(Rig3 r, float dt)
        {
            var t = Enemy(r, r.Spot > 0 ? 900 : 320);
            if (t == null) { if (r.Path != null) SteerShip(r, dt); else MoveShip(r, 0.2f, 0.3f, dt); return; }
            r.Spot = 1;
            float d = Flat(t.Pos - r.Pos).magnitude;
            // Run in fast, then circle at about 60 m spraying it.
            if (d > 75) ShipToward(r, t.Pos, 1, dt);
            else ShipToward(r, t.Pos, 0.9f, dt, r.Root.GetInstanceID() % 2 == 0 ? 1 : -1);
            if (r.Gun != null || r.Turret != null) AimTurret(r, t.Pos, dt, 120);
            if (d < 150 && Time.time >= r.NextMg)
            {
                if (holdFire && r.Side == 1) { holdFire = false; Radio(Skipper, "They're shooting at us! Weapons free! Weapons free!", 3); }
                r.NextMg = Time.time + Random.Range(0.12f, 0.22f);
                ShipMg(r, t, GunMuzzle(r), 0.3f, t.Kind == "destroyer" ? 2.4f : 4, false);
            }
            // An RPG now and then.
            if (d < 110 && Time.time >= r.NextShot)
            {
                r.NextShot = Time.time + Random.Range(9f, 14f);
                if (r.NextShot > 0 && Random.value < 0.5f) { var at = t.Pos + Vector3.up * 3; bool hit = Random.value < 0.45f; Shot(GunMuzzle(r), hit ? at : at + Random.insideUnitSphere * 6, Arms.Guns[GunKey("pkm")], false); if (hit) { HurtRig(t, 110, at); Blast(at); } else SeaSplash(at + Random.insideUnitSphere * 5, 1); }
            }
        }

        void GunboatAi(Rig3 r, float dt)
        {
            var me = myShip;
            // Hunting the submarine: they listen, and when they hear you they come and drop charges.
            if (me != null && me.Kind == "sub" && !me.Dead)
            {
                float d = Flat(me.Pos - r.Pos).magnitude;
                float hear = subDepth == 0 ? 320 : subDepth == 1 ? (Mathf.Abs(me.Speed) > 4 ? 120 : 75) + (periscope ? 40 : 0) : (Mathf.Abs(me.Speed) > 5 ? 45 : 0);
                if (d < hear)
                {
                    if (r.Spot <= 1) { spottedTimes++; Radio("Sonar", "Gunboat's turning toward us! They've got us!", 3); if (holdFire) { straggles++; Reprimand("We've been heard. That's going in the log.", true); } }
                    r.Spot = 2; r.Goal = me.Pos; r.Burned = Time.time;
                }
                else if (r.Spot >= 2 && Time.time - r.Burned > 25) { r.Spot = 1; Radio("Sonar", "Gunboat's lost us. She's searching the wrong patch.", 2.6f); }
                if (r.Spot >= 2)
                {
                    float gd = Flat(r.Goal - r.Pos).magnitude;
                    ShipToward(r, r.Goal, gd < 30 ? 0.7f : 1, dt);
                    if (gd < 16 && Time.time >= r.NextShot) { r.NextShot = Time.time + 2.2f; DropCharge(r.Pos - Quaternion.Euler(0, r.Yaw, 0) * Vector3.forward * 12); }
                    if (subDepth == 0 && d < 300 && Time.time >= r.NextMg) { r.NextMg = Time.time + Random.Range(4f, 6f); AimTurret(r, me.Pos, 1, 360); ShipCannon(r, me, 0.4f, 140); }
                    return;
                }
            }
            var t = Enemy(r, r.Spot > 0 ? 900 : 420);
            if (t != null)
            {
                r.Spot = Mathf.Max(r.Spot, 1);
                float d = Flat(t.Pos - r.Pos).magnitude;
                if (d > 230) ShipToward(r, t.Pos, 1, dt);
                else if (d < 130) ShipToward(r, t.Pos, 0.8f, dt, 1);
                else ShipToward(r, t.Pos, 0.6f, dt, 0.6f);
                AimTurret(r, t.Pos, dt, 40);
                if (holdFire && r.Side == 1 && d < 300) { holdFire = false; Radio(Skipper, "Gunboat's opening fire! Weapons free!", 3); }
                if (d < 320 && Time.time >= r.NextShot && TurretOn(r, t.Pos, 10)) { r.NextShot = Time.time + Random.Range(4.5f, 6.5f); ShipCannon(r, t, Mathf.Clamp(0.65f - d / 600f, 0.25f, 0.55f), t.Kind == "destroyer" ? 140 : 180); }
                if (d < 130 && Time.time >= r.NextMg) { r.NextMg = Time.time + 0.16f; ShipMg(r, t, r.Pos + Vector3.up * 4.5f, 0.3f, 4, false); }
                return;
            }
            if (r.Path != null) SteerShip(r, dt); else MoveShip(r, 0, 0, dt);
        }

        void PatrolAi(Rig3 r, float dt)
        {
            Rig3 t = null; float bd = 260;
            foreach (var o in ships) { if (o.Side != 1 || o.Dead || o.Root == null || o.Kind == "sub") continue; float d = Flat(o.Pos - r.Pos).magnitude; if (d < bd) { bd = d; t = o; } }
            if (t != null)
            {
                if (bd > 90) ShipToward(r, t.Pos, 1, dt); else ShipToward(r, t.Pos, 0.8f, dt, 1);
                AimTurret(r, t.Pos, dt, 120);
                if (bd < 160 && Time.time >= r.NextMg) { r.NextMg = Time.time + 0.13f; ShipMg(r, t, GunMuzzle(r), 0.3f, 14, false); }
                return;
            }
            // Nothing to fight: keep station off the destroyer's quarter, or run the path.
            if (myShip != null && myShip.Kind == "destroyer")
            {
                var spot = myShip.Pos + Quaternion.Euler(0, myShip.Yaw, 0) * new Vector3(r.Root.GetInstanceID() % 2 == 0 ? 40 : -40, 0, -50);
                float d = Flat(spot - r.Pos).magnitude;
                if (d > 12) ShipToward(r, spot, Mathf.Clamp01(d / 80f + 0.2f), dt); else MoveShip(r, Mathf.Abs(myShip.Speed) / 17f, Mathf.Clamp(Mathf.DeltaAngle(r.Yaw, myShip.Yaw) / 25f, -1, 1), dt);
                return;
            }
            if (r.Path != null) SteerShip(r, dt); else MoveShip(r, 0, 0, dt);
        }

        // ---------- Navy missions ----------

        Vector3 SP(float x, float z) => fleetMap.O + new Vector3(x, Workplace.SeaY, z);

        void StartNavyMission(string id)
        {
            ClearShips();
            missionKills = 0; spottedTimes = 0; photos = 0; filmed.Clear();
            var m = fleetMap;
            bool sub = Missions[mission].group == "sub";
            // Our own ships alongside; the one you crew gets steam up.
            var destroyer = SpawnShip("destroyer", 0, m.DestroyerBerth, m.DestroyerYaw);
            var pb1 = SpawnShip("patrolboat", 0, m.PatrolBerth1, 0);
            var pb2 = SpawnShip("patrolboat", 0, m.PatrolBerth2, 0);
            var boat = SpawnShip("sub", 0, m.SubBerth, m.SubYaw);
            boat.Root.position = new Vector3(boat.Pos.x, SubY(0), boat.Pos.z);
            BoardShip(sub ? boat : destroyer);
            var home = sub ? m.SubBerth : m.DestroyerBerth;
            myShip.Path = new List<Vector3> { home + new Vector3(0, 0, 90), SP(20, 260) };
            // Fishermen out on the water (stay clear of them).
            foreach (var (x, z) in new[] { (-60f, 300f), (180f, 360f), (-260f, 540f), (420f, 640f) })
            {
                var f = SpawnShip("fishing", 2, SP(x, z), Random.Range(0, 360f));
                f.Side = 2;
                f.Path = new List<Vector3> { SP(x + 60, z + 40), SP(x - 40, z + 80), SP(x - 70, z - 20) }; f.Loop = true;
            }
            switch (id)
            {
                case "harbor":
                    holdFire = true;
                    pb1.Path = new List<Vector3> { SP(82, 160), SP(60, 300) };
                    pb2.Path = new List<Vector3> { SP(66, 160), SP(-20, 300) };
                    myShip.Path = new List<Vector3> { SP(37, 150), SP(30, 240), SP(40, 330), SP(140, 360), SP(40, 400), SP(-60, 340) }; myShip.Loop = true;
                    SetObjective(SP(30, 330), "Take station off the harbor");
                    Radio("Cmdr. Reyes", "Single up all lines. Take her out past the breakwater. Weapons tight: fishermen work these waters.");
                    break;
                case "freighter":
                {
                    pb1.Path = new List<Vector3> { SP(82, 160), SP(160, 420) };
                    pb2.Path = new List<Vector3> { SP(66, 160), SP(0, 420) };
                    var fr = SpawnShip("freighter", 1, SP(-430, 560), 60);
                    fr.Path = new List<Vector3> { SP(-260, 660), SP(-40, 780), SP(220, 860) };
                    foreach (var dx in new[] { -40f, 40f }) { var g = SpawnShip("gunboat", 1, SP(-430 + dx, 560 + 30), 60); g.Path = new List<Vector3> { SP(-250 + dx, 690), SP(-20 + dx, 800), SP(220 + dx, 860) }; }
                    myShip.Path = new List<Vector3> { SP(37, 150), SP(20, 260), SP(-80, 520), SP(-120, 720) };
                    SetObjective(SP(-200, 600), "Stop the arms freighter");
                    Radio("Cmdr. Reyes", "Intel says a freighter full of rifles is running for the Red Talon coast. Two gunboats with her. She does not get there.");
                    break;
                }
                case "escort":
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var c = SpawnShip("freighter", 0, SP(-10 - i * 50, 270 - i * 40), 30);
                        c.Path = new List<Vector3> { SP(140, 420), SP(250, 620), SP(560, 760) };
                    }
                    pb1.Path = new List<Vector3> { SP(82, 160), SP(200, 330) };
                    pb2.Path = new List<Vector3> { SP(66, 160), SP(80, 330) };
                    myShip.Path = new List<Vector3> { SP(37, 150), SP(60, 300), SP(150, 460), SP(260, 640), SP(560, 760) };
                    SetObjective(SP(560, 760), "Get the convoy through the strait");
                    Radio("Cmdr. Reyes", "Two supply ships for the Saltwell garrison. We take them through the strait. Expect company.");
                    break;
                }
                case "recon":
                {
                    holdFire = true;
                    var fr = SpawnShip("freighter", 1, m.Anchorage, 100);
                    fr.Stop = true;
                    var g1 = SpawnShip("gunboat", 1, m.Anchorage + new Vector3(-120, 0, -90), 90); g1.Path = new List<Vector3> { m.Anchorage + new Vector3(120, 0, -100), m.Anchorage + new Vector3(140, 0, -200), m.Anchorage + new Vector3(-100, 0, -200), m.Anchorage + new Vector3(-120, 0, -90) }; g1.Loop = true;
                    var g2 = SpawnShip("gunboat", 1, m.Anchorage + new Vector3(60, 0, 30), 270); g2.Stop = true;
                    SetObjective(m.Anchorage + new Vector3(0, 0, -300), "Slip in close to the Red Talon anchorage");
                    Radio("XO Park", "Orders are look, don't touch. Photograph the freighter and her escort. Stay deep near the gunboats. If they hear us, they'll drop charges.");
                    break;
                }
                case "sink":
                {
                    var fr = SpawnShip("freighter", 1, SP(-460, 620), 80);
                    fr.Path = new List<Vector3> { SP(-200, 690), SP(60, 790), SP(220, 860) };
                    foreach (var off in new[] { new Vector3(-30, 0, 60), new Vector3(60, 0, -70) }) { var g = SpawnShip("gunboat", 1, SP(-460, 620) + off, 80); g.Path = new List<Vector3> { SP(-200, 690) + off, SP(60, 790) + off, SP(220, 860) + off }; }
                    SetObjective(SP(-180, 560), "Get ahead of the arms freighter");
                    Radio("XO Park", "Freighter with two gunboats, running west to east for the Talon coast. Get ahead of her, go to periscope depth and put two fish into her.");
                    break;
                }
                case "wolf":
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var fr = SpawnShip("freighter", 1, SP(560 - i * 70, 560 + i * 20), 290);
                        fr.Path = new List<Vector3> { SP(320 - i * 70, 680), SP(220 - i * 40, 860) };
                    }
                    foreach (var off in new[] { new Vector3(-60, 0, -60), new Vector3(40, 0, 80), new Vector3(-120, 0, 40) }) { var g = SpawnShip("gunboat", 1, SP(520, 580) + off, 290); g.Path = new List<Vector3> { SP(290, 690) + off, SP(200, 860) + off }; }
                    SetObjective(SP(360, 560), "Intercept the Red Talon convoy");
                    Radio("XO Park", "Two freighters, three gunboats. Every one of those freighters we sink is a shipload of guns that never reaches Saltwell. Good hunting, Captain.");
                    break;
                }
            }
            if (sub && shipHelm) myShip.Path = null;
            missionStage = 1; stageAt = Time.time;
        }

        void EndNavyMission()
        {
            LeaveShip();
            ClearShips();
        }

        bool FilmedFreighter { get { foreach (var r in filmed) if (r.Kind == "freighter") return true; return false; } }
        bool TalonShips => ships.Exists(r => r.Side == 1 && !r.Dead);

        void NavyMissionTick(float dt)
        {
            var m = fleetMap;
            var s = myShip;
            if (s == null) return;
            float since = Time.time - stageAt;
            var home = s.Kind == "sub" ? m.SubBerth : m.DestroyerBerth;
            bool Home() => Flat(s.Pos - home).magnitude < 70 || Flat(s.Pos - m.HarborMouth).magnitude < 60 && missionStage >= 9;
            switch (Missions[mission].id)
            {
                case "harbor":
                    if (missionStage == 1 && Flat(s.Pos - SP(30, 330)).magnitude < 90)
                    {
                        missionStage = 2; stageAt = Time.time;
                        Radio("Lookout", "Fast boats! Bearing two-seven-zero, coming off the west island!", 3);
                        foreach (var off in new[] { -20f, 0f, 20f, 40f }) { var k = SpawnShip("skiff", 1, SP(-120 + off, 500 + off * 0.3f), 120); k.Spot = 1; }
                        SetObjective(SP(-60, 400), "Stop the fast boats");
                    }
                    else if (missionStage == 2 && !TalonShips && since > 4)
                    {
                        missionStage = 3; stageAt = Time.time;
                        Radio("Lookout", "More of them! East island, and there's a gunboat with them!", 3);
                        foreach (var off in new[] { -20f, 0f, 20f }) { var k = SpawnShip("skiff", 1, SP(290 + off, 470), 230); k.Spot = 1; }
                        SpawnShip("gunboat", 1, SP(340, 580), 220).Spot = 1;
                        SetObjective(SP(240, 460), "Stop the second attack");
                    }
                    else if (missionStage == 3 && !TalonShips && since > 4)
                    {
                        missionStage = 9; stageAt = Time.time;
                        Radio("Cmdr. Reyes", "Harbor's clear. Well done. Bring her home.");
                        SetObjective(m.HarborMouth, "Return to Port Ironwood");
                        s.Path = new List<Vector3> { SP(40, 260), SP(37, 170), m.DestroyerBerth + new Vector3(0, 0, 50) }; s.PathAt = 0; s.Loop = false;
                    }
                    else if (missionStage == 9 && Home()) Debrief(true);
                    break;
                case "freighter":
                {
                    var fr = ships.Find(r => r.Kind == "freighter" && r.Side == 1);
                    if (fr == null) break;
                    if (!fr.Dead) objective = fr.Pos;
                    if (missionStage == 1 && !fr.Dead && Flat(fr.Pos - m.Anchorage).magnitude < 60) { Radio("Cmdr. Reyes", "She made the anchorage. Those rifles are ashore. Mission failed."); Debrief(false); return; }
                    if (missionStage == 1 && fr.Dead)
                    {
                        missionStage = 2; stageAt = Time.time;
                        Radio("Cmdr. Reyes", "Freighter's going down. Finish the gunboats if they want more.");
                        SetObjective(s.Pos, "Clear the area");
                    }
                    else if (missionStage == 2 && (!TalonShips || since > 50))
                    {
                        missionStage = 9; stageAt = Time.time;
                        SetObjective(m.HarborMouth, "Return to Port Ironwood");
                        s.Path = new List<Vector3> { SP(-40, 420), SP(30, 240), m.DestroyerBerth + new Vector3(0, 0, 50) }; s.PathAt = 0;
                    }
                    else if (missionStage == 9 && Home()) Debrief(true);
                    break;
                }
                case "escort":
                {
                    var convoy = ships.FindAll(r => r.Kind == "freighter" && r.Side == 0);
                    if (convoy.TrueForAll(r => r.Dead)) { Radio("Cmdr. Reyes", "We lost both of them. God help the garrison."); Debrief(false); return; }
                    var lead = convoy.Find(r => !r.Dead);
                    if (missionStage == 1 && Flat(lead.Pos - SP(140, 420)).magnitude < 90)
                    {
                        missionStage = 2; stageAt = Time.time;
                        Radio("Lookout", "Gunboats to the north! Fast boats with them!", 3);
                        SpawnShip("gunboat", 1, SP(180, 720), 180).Spot = 1;
                        SpawnShip("gunboat", 1, SP(300, 760), 200).Spot = 1;
                        foreach (var off in new[] { 0f, 25f, 50f }) SpawnShip("skiff", 1, SP(420 + off, 740), 210).Spot = 1;
                    }
                    else if (missionStage == 2 && Flat(lead.Pos - SP(250, 620)).magnitude < 90)
                    {
                        missionStage = 3; stageAt = Time.time;
                        Radio("Lookout", "More fast boats coming off the east island!", 3);
                        foreach (var off in new[] { 0f, 25f, 50f }) SpawnShip("skiff", 1, SP(300 + off, 470), 300).Spot = 1;
                    }
                    else if (missionStage >= 2 && convoy.Exists(r => !r.Dead && Flat(r.Pos - SP(560, 760)).magnitude < 80))
                    {
                        int saved = convoy.FindAll(r => !r.Dead).Count;
                        Radio("Supply ship", saved == 2 ? "Both ships through the strait. Thank you, Stalwart." : "We made it through. We lost our sister ship.");
                        Debrief(true); return;
                    }
                    break;
                }
                case "recon":
                    if (missionStage == 1 && Flat(s.Pos - m.Anchorage).magnitude < 420)
                    {
                        missionStage = 2; stageAt = Time.time;
                        Radio("XO Park", "Close enough. Periscope depth, up scope, and get pictures of the freighter and a gunboat.");
                        SetObjective(m.Anchorage, "Photograph the freighter and a gunboat");
                    }
                    else if (missionStage == 2 && photos >= 2 && FilmedFreighter)
                    {
                        missionStage = 9; stageAt = Time.time;
                        SetObjective(m.HarborMouth, "Slip away and return to Port Ironwood");
                    }
                    else if (missionStage == 9 && Home()) Debrief(true);
                    break;
                case "sink":
                case "wolf":
                {
                    var targets = ships.FindAll(r => r.Kind == "freighter" && r.Side == 1);
                    var alive = targets.Find(r => !r.Dead);
                    if (alive != null) { objective = alive.Pos; if (objBeacon != null) objBeacon.transform.position = alive.Pos; }
                    if (missionStage == 1 && alive != null && targets.Exists(r => !r.Dead && Flat(r.Pos - m.Anchorage).magnitude < 60)) { Radio("XO Park", "She's made the anchorage. Too late. Take us home."); Debrief(false); return; }
                    if (missionStage == 1 && alive == null)
                    {
                        missionStage = 9; stageAt = Time.time;
                        Radio("XO Park", targets.Count > 1 ? "Both freighters on the bottom. Outstanding. Take us home deep and quiet." : "Freighter's on the bottom. Take us home.");
                        SetObjective(m.HarborMouth, "Return to Port Ironwood");
                    }
                    else if (missionStage == 9 && Home()) Debrief(true);
                    break;
                }
            }
        }

        void NavyTick()
        {
            if (!Deployed || deployMap != fleetMap || fleetMap == null) return;
            float dt = Time.deltaTime;
            // Between missions the ships at the piers are ones you can walk about on.
            PocketPet.Town.NavyAlongside(ships.Count == 0); PocketPet.Town.ShipLod(Rig.Cam.transform.position);
            if (ships.Count == 0) return;
            ShipTick(dt);
            ShipsTick(dt);
            TorpsTick(dt);
            ChargesTick(dt);
        }
    }
}
