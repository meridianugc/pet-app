using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Jets (Army part 6): the Ironwood Shrike fighter out of the strip south of FOB Anvil.
    /// Takeoff is automatic. The stick flies the jet (left and right turn and bank, up climbs,
    /// down dives), BOOST lights the afterburner, GUN fires the cannon straight ahead and
    /// MISSILE fires at whatever the lock box has held long enough to turn red. FLARES pull
    /// incoming missiles off you. On the strike mission BOMB drops a guided bomb on the ground
    /// target under the box. When the job's done, fly back near the strip and tap LAND.
    public partial class Life
    {
        class JetPlane
        {
            public string Kind; public int Side;
            public Transform Root, Model, Flame;
            public float Hp, MaxHp, Speed, Yaw, Pitch, Roll, NextGun, NextMissile, Jink, FlareAt = -99;
            public bool Dead;
            public Vector3 Goal;
            public AudioSource Engine;
            public Vector3 Pos => Root.position;
            public Vector3 Fwd => Root.forward;
        }

        class Ground { public string Kind; public Transform T; public float Hp, NextShot; public bool Dead; public Vector3 Pos => T.position; }

        class Shot3 { public Transform T; public Vector3 Vel; public object Target; public int Side; public float Life, Speed; public bool Bomb, Decoyed; }

        readonly List<JetPlane> planes = new List<JetPlane>();
        readonly List<Ground> grounds = new List<Ground>();
        readonly List<Shot3> shots3 = new List<Shot3>();
        readonly List<(Vector3 c, float r, float h)> mesas = new List<(Vector3, float, float)>();
        JetPlane myJet;
        public bool InJet => myJet != null && Deployed;
        GameObject jetRange;
        float jetShake, jetTakeoff, lockFor, flareReady, landing = -1, jetFar, jetFog0, jetFog1, jetWarn, nextBeep, camRoll;
        int jetMissiles, jetFlares, jetBombs, bombersHome;
        object lockOn; bool lockGround;
        bool jetGun, jetBoost, jetMissileTap, jetFlareTap, jetBombTap, jetLandTap;
        Vector3 jetCam; bool jetCamHold;
        RectTransform jetUi, lockBox; Image lockImg; Text jetText, warnText, missileText, flareText, bombText;
        readonly List<Image> jetMarks = new List<Image>();
        Button landBtn, bombBtn;

        /// The range is its own place, far out east of everything, so a jet at 3 km up sees only desert.
        static readonly Vector3 JetO = new Vector3(14000, 0, 14000);
        static Vector3 JP(float x, float z) => JetO + new Vector3(x, 0, z);
        Vector3 RunwayStart => JP(60, -120);
        Vector3 RunwayEnd => JP(60, -560);
        Vector3 RangeCenter => JP(60, 900);
        const float RangeRadius = 3600;

        // ---------- The range: a big desert, mesas, the strip ----------

        void BuildJetRange()
        {
            if (jetRange != null) { jetRange.SetActive(true); return; }
            jetRange = new GameObject("Jet range");
            jetRange.transform.SetParent(transform, false);
            var root = jetRange.transform;
            var sand = PocketPet.Surf.Get("sand", "#D3B98C", 0.5f);
            var sand2 = PocketPet.Surf.Get("sand", "#C9AA7A", 0.5f);
            var rock = PocketPet.Surf.Get("ashlar", "#A27F58", 0.08f) ?? Shapes.Mat(Shapes.Hex("#A27F58"), 0.1f);
            var rock2 = PocketPet.Surf.Get("slabs", "#8E6B47", 0.08f) ?? Shapes.Mat(Shapes.Hex("#8E6B47"), 0.1f);
            var asphalt = PocketPet.Surf.Get("asphalt", "#55555A", 0.5f);
            var concrete = PocketPet.Surf.Get("concrete", "#B9B3A6", 0.5f);
            var white = Shapes.Mat(Shapes.Hex("#ECEBE4"), 0.3f);
            var c = RangeCenter;
            Look.Ground(root, new Rect(c.x - 5200, c.z - 5200, 10400, 10400), -0.06f, sand, "Open desert");
            Look.Ground(root, new Rect(c.x - 1400, c.z + 1500, 1800, 900), -0.05f, sand2, "Dry wash");

            // The strip: 36 m of asphalt with markings, lights, a taxiway and shelters.
            var a = RunwayStart; var b = RunwayEnd;
            Look.Ground(root, new Rect(a.x - 18, b.z - 20, 36, a.z - b.z + 40), 0.02f, asphalt, "Runway");
            Look.Ground(root, new Rect(a.x - 22, b.z - 26, 44, a.z - b.z + 52), 0.012f, concrete, "Runway shoulders");
            for (float z = b.z + 30; z < a.z - 30; z += 24) Shapes.Box(root, new Vector3(a.x, 0.04f, z), new Vector3(0.9f, 0.02f, 12), white, "Centerline");
            foreach (float zz in new[] { a.z - 6, b.z + 6 })
                for (int i = -7; i <= 7; i++) if (i != 0) Shapes.Box(root, new Vector3(a.x + i * 2.2f, 0.04f, zz), new Vector3(1.2f, 0.02f, 9), white, "Threshold");
            Shapes.Box(root, new Vector3(a.x - 17, 0.04f, (a.z + b.z) / 2), new Vector3(0.6f, 0.02f, a.z - b.z), white, "Edge line");
            Shapes.Box(root, new Vector3(a.x + 17, 0.04f, (a.z + b.z) / 2), new Vector3(0.6f, 0.02f, a.z - b.z), white, "Edge line");
            var lampOn = Shapes.Glow(Shapes.Hex("#FFE2A0"));
            var lampEnd = Shapes.Glow(Shapes.Hex("#FF4A3A"));
            for (float z = b.z; z <= a.z; z += 30)
                foreach (int s in new[] { -1, 1 }) Shapes.Box(root, new Vector3(a.x + s * 20, 0.25f, z), new Vector3(0.3f, 0.5f, 0.3f), lampOn, "Edge light");
            for (int i = -6; i <= 6; i++) Shapes.Box(root, new Vector3(a.x + i * 2.8f, 0.25f, b.z - 22), new Vector3(0.3f, 0.5f, 0.3f), lampEnd, "End light");
            Look.Ground(root, new Rect(a.x + 26, b.z + 60, 14, a.z - b.z - 120), 0.015f, asphalt, "Taxiway");
            Look.Ground(root, new Rect(a.x + 40, a.z - 200, 70, 150), 0.016f, concrete, "Apron");
            var tin = PocketPet.Surf.Get("corrugated", "#8A8C7C", 0.8f);
            var dark = Shapes.Mat(Shapes.Hex("#1E2022"), 0.4f);
            for (int i = 0; i < 3; i++)
            {
                // Hardened shelters: rounded concrete hoods with a dark mouth facing the taxiway.
                var at = new Vector3(a.x + 80, 0, a.z - 70 - i * 44);
                var hood = Shapes.Cylinder(root, at + Vector3.up * 0, new Vector3(26, 15, 26), PocketPet.Surf.Get("concrete", "#A9A497", 0.4f), "Shelter");
                hood.transform.rotation = Quaternion.Euler(0, 0, 90);
                hood.transform.localScale = new Vector3(26, 15, 26);
                Shapes.Box(root, at + new Vector3(-15.1f, 5.5f, 0), new Vector3(0.3f, 11, 20), dark, "Shelter door");
                Shapes.Box(root, at + new Vector3(-15.3f, 5.5f, 0), new Vector3(0.2f, 11.6f, 0.5f), tin, "Door seam");
                Town.Sign(at + new Vector3(-15.5f, 10.4f, 0), 270, "SHELTER " + (i + 1), "#B49A6C", 5, 1.1f, root);
            }
            // The tower and the windsock.
            var tw = new Vector3(a.x + 56, 0, a.z - 250);
            Shapes.Box(root, tw + new Vector3(0, 7, 0), new Vector3(6, 14, 6), PocketPet.Surf.Get("stucco", "#CDB892"), "Tower");
            Shapes.Box(root, tw + new Vector3(0, 15.5f, 0), new Vector3(8.5f, 3, 8.5f), Shapes.Mat(Shapes.Hex("#2E3B44"), 0.9f), "Tower glass");
            Shapes.Box(root, tw + new Vector3(0, 17.2f, 0), new Vector3(9.4f, 0.4f, 9.4f), steelGrey, "Tower roof");
            Shapes.Cylinder(root, tw + new Vector3(0, 19.4f, 0), new Vector3(0.12f, 2, 0.12f), steelGrey, "Mast");
            var ws = new Vector3(a.x - 30, 0, a.z - 40);
            Shapes.Cylinder(root, ws + Vector3.up * 3, new Vector3(0.12f, 3, 0.12f), steelGrey, "Windsock pole");
            var sock = Shapes.Cylinder(root, ws + new Vector3(1.4f, 5.8f, 0), new Vector3(0.7f, 1.4f, 0.7f), Shapes.Mat(Shapes.Hex("#E2702A"), 0.3f), "Windsock");
            sock.transform.rotation = Quaternion.Euler(0, 0, 80);
            Town.Sign(new Vector3(a.x + 40, 3, a.z + 6), 0, "ANVIL STRIP  ·  RWY 18", "#B49A6C", 10, 1.6f, root);
            var fob = Look.Wood("#7A5636", 0.6f);
            for (int i = 0; i < 6; i++) Shapes.Box(root, new Vector3(a.x + 48 + i * 6, 0.6f, a.z - 120), new Vector3(1.2f, 1.2f, 1.2f), fob, "Crate");

            // Mesas and buttes, tall red rock all over the range, and a ring of far mountains.
            mesas.Clear();
            var rng = new System.Random(41);
            for (int i = 0; i < 40; i++)
            {
                var at = c + new Vector3((float)(rng.NextDouble() * 2 - 1) * 3400, 0, (float)(rng.NextDouble() * 2 - 1) * 3400);
                if (Flat(at - JP(60, 50)).magnitude < 420) continue;          // not on the bombers' run
                if (Mathf.Abs(at.x - a.x) < 320 && at.z < a.z + 300 && at.z > b.z - 1400) continue;   // nor the strip and its approach
                float r = 60 + (float)rng.NextDouble() * 160, h = 50 + (float)rng.NextDouble() * 170;
                var mat = i % 2 == 0 ? rock : rock2;
                var body = Shapes.Cylinder(root, at + Vector3.up * h / 2, new Vector3(r * 2, h / 2, r * 2), mat, "Mesa");
                body.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360, 0);
                var skirt = Shapes.Ball(root, at + Vector3.up * 2, 1, mat, "Talus");
                skirt.transform.localScale = new Vector3(r * 2.7f, h * 0.45f, r * 2.5f);
                var cap = Shapes.Cylinder(root, at + Vector3.up * (h + 3), new Vector3(r * 1.86f, 3, r * 1.86f), i % 2 == 0 ? rock2 : rock, "Caprock");
                mesas.Add((new Vector3(at.x, 0, at.z), r * 1.2f, h + 6));
            }
            for (int i = 0; i < 36; i++)
            {
                float t = i / 36f * Mathf.PI * 2;
                var at = c + new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t)) * (4900 + (float)rng.NextDouble() * 300);
                var mt = Shapes.Ball(root, at, 1, i % 2 == 0 ? rock : rock2, "Far mountain");
                mt.transform.localScale = new Vector3(700 + (float)rng.NextDouble() * 500, 380 + (float)rng.NextDouble() * 420, 600);
                mt.transform.rotation = Quaternion.Euler(0, t * Mathf.Rad2Deg + 90, 0);
            }
        }

        Material steelGrey => steelGreyM != null ? steelGreyM : (steelGreyM = Shapes.Mat(Shapes.Hex("#5A5D60"), 0.55f));
        Material steelGreyM;

        /// The highest thing under a point: sand, or a mesa top.
        float RangeFloor(Vector3 p)
        {
            foreach (var (mc, r, h) in mesas) if (Flat(p - mc).magnitude < r) return h;
            return 0;
        }

        // ---------- Planes ----------

        JetPlane SpawnPlane(string kind, int side, Vector3 at, float yaw, float speed)
        {
            var root = new GameObject(kind).transform;
            root.SetParent(jetRange.transform, false);
            root.position = at; root.rotation = Quaternion.Euler(0, yaw, 0);
            var p = new JetPlane { Kind = kind, Side = side, Root = root, Yaw = yaw, Speed = speed };
            p.MaxHp = p.Hp = kind == "bomber" ? 260 : kind == "jet" ? 240 : 110;
            var prefab = Catalog.Find("bl-" + kind);
            if (prefab != null)
            {
                var m = Object.Instantiate(prefab, root, false);
                m.name = "Model";
                BlenderCar.Dress(m, null);
                var body = m.transform.Find("Body");
                if (body != null)
                {
                    var bnd = Catalog.LocalBounds(root, body);
                    float want = kind == "bomber" ? 21 : kind == "jet" ? 16.6f : 14;
                    if (bnd.size.z > 0.01f && Mathf.Abs(bnd.size.z / want - 1) > 0.3f) m.transform.localScale *= want / bnd.size.z;
                    // Pivot round the middle of the plane, not the wheels.
                    m.transform.localPosition = -Vector3.up * (kind == "bomber" ? 2.8f : 1.7f);
                }
                p.Model = m.transform;
            }
            else Shapes.Box(root, Vector3.zero, new Vector3(10, 1.4f, 14), Shapes.Mat(Shapes.Hex(side == 0 ? "#7E8790" : "#9C8A66"), 0.2f), "Plane");
            // Afterburner glow at the tail.
            var flame = Shapes.Cylinder(root, new Vector3(0, kind == "bomber" ? 0.4f : -0.1f, kind == "bomber" ? -11 : -8.8f), new Vector3(0.9f, 1.1f, 0.9f), Shapes.Glow(Shapes.Hex("#FF9A40")), "Afterburner");
            flame.transform.localRotation = Quaternion.Euler(90, 0, 0);
            flame.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            p.Flame = flame.transform;
            if (kind == "bomber") flame.SetActive(false);
            var trail = root.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            trail.time = 1.2f; trail.startWidth = 0.6f; trail.endWidth = 0; trail.minVertexDistance = 4;
            trail.startColor = new Color(1, 1, 1, 0.25f); trail.endColor = new Color(1, 1, 1, 0);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // A real jet recording on each plane, loud close by.
            var clip = AirSounds.Clip(side == 0 ? "takeoff" : "takeoff_far");
            if (clip != null)
            {
                var au = root.gameObject.AddComponent<AudioSource>();
                au.clip = clip; au.loop = true; au.spatialBlend = side == 0 ? 0 : 1; au.minDistance = 60; au.maxDistance = 1400;
                au.rolloffMode = AudioRolloffMode.Linear; au.volume = side == 0 ? 0.32f : 0.8f; au.dopplerLevel = 0.4f;
                au.time = Random.Range(0, Mathf.Max(0.1f, clip.length - 1)); au.Play();
                p.Engine = au;
            }
            planes.Add(p);
            return p;
        }

        void ClearPlanes()
        {
            foreach (var p in planes) if (p.Root != null) Destroy(p.Root.gameObject);
            planes.Clear();
            foreach (var g in grounds) if (g.T != null) Destroy(g.T.gameObject);
            grounds.Clear();
            foreach (var s in shots3) if (s.T != null) Destroy(s.T.gameObject);
            shots3.Clear();
            myJet = null;
        }

        void PlaneDown(JetPlane p, Vector3 at)
        {
            if (p.Dead) return;
            p.Dead = true;
            Boom(at, false);
            Fire(p.Root, 2.2f);
            if (p.Engine != null) p.Engine.Stop();
            if (p.Side == 1) { missionKills++; Toast(p.Kind == "bomber" ? "Bomber down!" : "Splash one!"); }
            StartCoroutine(Fall(p));
            if (p == myJet) { Save.hp = 0; StartCoroutine(Eject()); }
        }

        System.Collections.IEnumerator Fall(JetPlane p)
        {
            var v = p.Fwd * p.Speed * 0.7f;
            float spin = Random.Range(-260f, 260f);
            while (p.Root != null && p.Pos.y > RangeFloor(p.Pos) + 1)
            {
                v += Vector3.down * 18 * Time.deltaTime;
                p.Root.position += v * Time.deltaTime;
                p.Root.Rotate(Vector3.forward, spin * Time.deltaTime, Space.Self);
                p.Root.rotation = Quaternion.Slerp(p.Root.rotation, Quaternion.LookRotation(v), Time.deltaTime * 0.8f);
                yield return null;
            }
            if (p.Root == null) yield break;
            Boom(p.Pos, false);
            ShellHit(p.Pos, 1);
            p.Root.position = new Vector3(p.Pos.x, RangeFloor(p.Pos), p.Pos.z);
            if (p.Model != null) p.Model.gameObject.SetActive(false);
            if (p.Flame != null) p.Flame.gameObject.SetActive(false);
        }

        System.Collections.IEnumerator Eject()
        {
            Radio("Capt. Brooks", "Shrike is down, Shrike is down! I see a chute!", 3);
            yield return new WaitForSeconds(2.2f);
            if (Deployed) Medevac();
        }

        // ---------- Boarding and the HUD ----------

        void BoardJet()
        {
            BuildJetRange();
            var at = RunwayStart + Vector3.up * 1.7f;
            myJet = SpawnPlane("jet", 0, at, 180, 0);
            myJet.Pitch = 0;
            jetTakeoff = 0; landing = -1; lockFor = 0; lockOn = null; jetWarn = 0;
            jetMissiles = 6; jetFlares = 12; jetBombs = 0;
            You.ResetAll();
            ShowPlayer(false);
            jetFar = Rig.Cam.farClipPlane; jetFog0 = RenderSettings.fogStartDistance; jetFog1 = RenderSettings.fogEndDistance;
            Rig.Mode = CameraRig.View.Scope;
            Rig.Cam.farClipPlane = 5600;
            Rig.Cam.fieldOfView = 58;
            jetCam = at - myJet.Fwd * 24 + Vector3.up * 6;
            camRoll = 0;
            BuildJetUi();
            Radio("Capt. Brooks", "Shrike, Anvil. You're cleared for takeoff, runway one-eight. Good hunting.");
        }

        void LeaveJet()
        {
            if (jetUi != null) jetUi.gameObject.SetActive(false);
            if (lockImg != null) lockImg.gameObject.SetActive(false);
            foreach (var mk in jetMarks) if (mk != null) mk.gameObject.SetActive(false);
            if (myJet != null && myJet.Engine != null) myJet.Engine.Stop();
            ShowPlayer(true);
            myJet = null;
            jetGun = jetBoost = false;
            Rig.Mode = CameraRig.View.Overview;
            Rig.Cam.fieldOfView = 42;
            if (jetFar > 0) { Rig.Cam.farClipPlane = jetFar; RenderSettings.fogStartDistance = jetFog0; RenderSettings.fogEndDistance = jetFog1; jetFar = 0; }
            if (objBeacon != null) objBeacon.transform.localScale = Vector3.one;
            if (jetRange != null) jetRange.SetActive(false);
            if (Deployed) { You.Place(deployMap.FobSpawn, 0); DeployCamera(0); }
        }

        void BuildJetUi()
        {
            if (jetUi == null)
            {
                jetUi = Ui.Rect("Jet", Hud.Safe);
                Ui.Stretch(jetUi);
                Button Btn(string name, string icon, Color bg, Color fg, float size, Vector2 at, string caption, System.Action tap, System.Action<bool> hold, out Image img)
                {
                    var b = Hud.RoundButton(jetUi, icon, bg, fg, size, tap, out img);
                    b.name = name;
                    Ui.Place(img.rectTransform, new Vector2(1, 0), new Vector2(1, 0), at, new Vector2(size, size));
                    Hud.AddCaption(img.transform, caption);
                    if (hold != null) b.gameObject.AddComponent<HoldButton>().Changed = d => hold(d);
                    return b;
                }
                Btn("Gun", "crosshair", Shapes.Hex("#E2463A"), Color.white, 150, new Vector2(-140, 230), "Gun", null, d => jetGun = d, out _);
                Btn("Missile", "bolt", Shapes.Hex("#E2463A"), Color.white, 110, new Vector2(-330, 300), "Missile", () => jetMissileTap = true, null, out var mImg);
                missileText = Ui.Label("Count", mImg.transform, "", 22, Color.white, true);
                Ui.Place(missileText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -2), new Vector2(110, 40));
                Btn("Flares", "lights", Hud.Glass, Hud.Gold, 96, new Vector2(-150, 430), "Flares", () => jetFlareTap = true, null, out var fImg);
                flareText = Ui.Label("Count", fImg.transform, "", 20, Color.white, true);
                Ui.Place(flareText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(96, 30));
                bombBtn = Btn("Bomb", "minus", Hud.Glass, Hud.Gold, 96, new Vector2(-480, 230), "Bomb", () => jetBombTap = true, null, out var bImg);
                bombText = Ui.Label("Count", bImg.transform, "", 20, Color.white, true);
                Ui.Place(bombText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(96, 30));
                Btn("Boost", "fuel", Hud.Glass, Hud.Mint, 96, new Vector2(-330, 160), "Boost", null, d => jetBoost = d, out _);
                landBtn = Btn("Land", "down", Shapes.Hex("#3E8E5A"), Color.white, 120, new Vector2(-480, 380), "Land", () => jetLandTap = true, null, out _);
                var card = Hud.Card("Jet", jetUi, Hud.Glass);
                Ui.Place(card.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(620, 70));
                jetText = Ui.Label("Text", card.transform, "", 20, Color.white, true, TextAnchor.MiddleCenter);
                Ui.Stretch(jetText.rectTransform, 16, 16, 0, 0);
                warnText = Ui.Label("Warn", jetUi, "", 40, Shapes.Hex("#FF4A3A"), true);
                Ui.Place(warnText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 210), new Vector2(900, 60));
                // The gun cross in the middle and the lock box that slides onto targets.
                var cross = Ui.Panel("Gun cross", jetUi, new Color(0.6f, 1f, 0.6f, 0.8f), false, 1.6f);
                cross.raycastTarget = false; cross.sprite = Icons.Ring(1f);
                Ui.Place(cross.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(46, 46));
                lockImg = Ui.Panel("Lock", Hud.Root, new Color(0.6f, 1f, 0.6f, 0.9f), false, 1.6f);
                lockImg.raycastTarget = false; lockImg.sprite = Icons.Ring(1f);
                lockBox = lockImg.rectTransform;
                lockBox.anchorMin = lockBox.anchorMax = new Vector2(0.5f, 0.5f);
                lockBox.sizeDelta = new Vector2(90, 90);
            }
            jetUi.gameObject.SetActive(true);
        }

        /// Puts a HUD image over a point in the world; off screen, it sits on the edge pointing at it.
        bool PinTo(RectTransform rt, Vector3 world, bool clamp)
        {
            var sp = Rig.Cam.WorldToScreenPoint(world);
            bool behind = sp.z < 0;
            if (behind) { sp.x = Screen.width - sp.x; sp.y = Screen.height - sp.y; }
            bool on = !behind && sp.x > 0 && sp.x < Screen.width && sp.y > 0 && sp.y < Screen.height;
            if (!on && !clamp) return false;
            if (!on)
            {
                var mid = new Vector2(Screen.width, Screen.height) / 2;
                var d = (Vector2)sp - mid; if (behind && d.sqrMagnitude < 1) d = Vector2.down;
                float k = Mathf.Min((mid.x - 50) / Mathf.Max(1, Mathf.Abs(d.x)), (mid.y - 50) / Mathf.Max(1, Mathf.Abs(d.y)));
                sp = mid + d * k;
            }
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Hud.Root, sp, null, out var local)) return false;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = local + Hud.Root.rect.size * (Hud.Root.pivot - new Vector2(0.5f, 0.5f));
            return on;
        }

        // ---------- Flying ----------

        void JetTick(float dt)
        {
            var j = myJet;
            if (j == null) return;
            if (jetRange != null) { RenderSettings.fogStartDistance = 700; RenderSettings.fogEndDistance = 5200; }
            if (j.Dead) { JetCamera(dt); return; }
            var v = Hud.Stick.Value;
            bool flying = jetTakeoff >= 5.5f && landing < 0;
            if (landing >= 0) { LandTick(dt); if (myJet == null) return; }
            else if (!flying)
            {
                // Rolling down the strip, then rotate and climb out.
                jetTakeoff += dt;
                j.Speed = Mathf.Min(150, j.Speed + dt * 34);
                if (jetTakeoff > 3.2f) j.Pitch = Mathf.MoveTowards(j.Pitch, -14, dt * 12);
                j.Root.position += j.Fwd * j.Speed * dt;
                if (jetTakeoff < 3.2f) j.Root.position = new Vector3(j.Pos.x, 0 + 1.7f, j.Pos.z);
                if (jetTakeoff > 4.6f) SetGear(j, false);
                j.Root.rotation = Quaternion.Euler(j.Pitch, j.Yaw, 0);
            }
            else
            {
                // Stick: turn with bank, climb and dive. Out past the range it turns you home.
                float turn = v.x, climb = v.y;
                var toCenter = Flat(RangeCenter - j.Pos);
                if (toCenter.magnitude > RangeRadius)
                {
                    float want = Quaternion.LookRotation(toCenter).eulerAngles.y;
                    turn = Mathf.Clamp(Mathf.DeltaAngle(j.Yaw, want) / 30f, -1, 1);
                    if (Time.time > nextBeep) { Toast("Leaving the range. Turning back."); nextBeep = Time.time + 4; }
                }
                float floor = RangeFloor(j.Pos + j.Fwd * 60);
                float alt = j.Pos.y - 0;
                if (alt - floor < 40 && j.Pitch > -5) climb = Mathf.Max(climb, 0.6f);     // ground warning pulls up
                j.Yaw += turn * 62 * dt * Mathf.Lerp(0.8f, 1.1f, Mathf.InverseLerp(220, 120, j.Speed));
                j.Pitch = Mathf.Clamp(j.Pitch - climb * 48 * dt, -70, 70);
                if (Mathf.Abs(climb) < 0.1f) j.Pitch = Mathf.MoveTowards(j.Pitch, 0, dt * 6);
                j.Roll = Mathf.MoveTowards(j.Roll, -turn * 62, dt * 160);
                float target = jetBoost ? 235 : 150;
                target += j.Pitch * 0.6f;   // diving speeds you up, climbing slows you
                j.Speed = Mathf.MoveTowards(j.Speed, Mathf.Clamp(target, 95, 260), dt * (jetBoost ? 40 : 24));
                j.Root.rotation = Quaternion.Euler(j.Pitch, j.Yaw, j.Roll);
                var next = j.Pos + Quaternion.Euler(j.Pitch, j.Yaw, 0) * Vector3.forward * j.Speed * dt;
                next.y = Mathf.Min(next.y, 0 + 2600);
                j.Root.position = next;
                if (next.y - 0 < RangeFloor(next) + 1.5f) { Toast("You flew into the ground!", true); PlaneDown(j, next); return; }
                if (j.Flame != null) { j.Flame.gameObject.SetActive(jetBoost); j.Flame.localScale = new Vector3(0.9f, 1.1f + Mathf.Sin(Time.time * 40) * 0.15f, 0.9f); }
                if (j.Engine != null) j.Engine.pitch = Mathf.Lerp(0.85f, 1.2f, Mathf.InverseLerp(100, 240, j.Speed));
                JetWeapons(dt);
            }
            You.transform.position = j.Pos;
            JetCamera(dt);
            JetHud(flying);
        }

        void SetGear(JetPlane p, bool down)
        {
            if (p.Model == null) return;
            var g = p.Model.Find("Gear"); if (g != null && g.gameObject.activeSelf != down) g.gameObject.SetActive(down);
        }

        void JetCamera(float dt)
        {
            var j = myJet;
            if (j == null || Rig.Cam == null || jetCamHold) return;
            var flat = Quaternion.Euler(j.Pitch * 0.85f, j.Yaw, 0);
            var want = j.Pos - flat * Vector3.forward * (jetBoost ? 27 : 23) + Vector3.up * 5.5f;
            if (j.Dead) want = j.Pos - Vector3.forward * 40 + Vector3.up * 18;
            jetCam = Vector3.Lerp(jetCam, want, 1 - Mathf.Exp(-dt * 7));
            camRoll = Mathf.Lerp(camRoll, j.Roll * 0.35f, 1 - Mathf.Exp(-dt * 4));
            jetShake = Mathf.MoveTowards(jetShake, 0, dt * 1.5f);
            Rig.Cam.transform.position = jetCam + Random.insideUnitSphere * jetShake;
            Rig.Cam.transform.rotation = Quaternion.LookRotation(j.Pos + flat * Vector3.forward * 40 - jetCam) * Quaternion.Euler(0, 0, camRoll);
            Rig.Cam.fieldOfView = Mathf.Lerp(Rig.Cam.fieldOfView, jetBoost ? 68 : 58, dt * 3);
        }

        void JetWeapons(float dt)
        {
            var j = myJet;
            // The lock box: air targets for missiles, ground targets for bombs.
            object best = null; float score = 999; bool ground = false;
            foreach (var p in planes)
            {
                if (p.Dead || p.Side != 1) continue;
                var to = p.Pos - j.Pos; float ang = Vector3.Angle(j.Fwd, to);
                if (ang > 28 || to.magnitude > 2400) continue;
                float s = ang + to.magnitude * 0.004f;
                if (s < score) { score = s; best = p; ground = false; }
            }
            if (jetBombs > 0)
                foreach (var g in grounds)
                {
                    if (g.Dead) continue;
                    var to = g.Pos - j.Pos; float ang = Vector3.Angle(Quaternion.Euler(Mathf.Max(j.Pitch, 0) + 30, j.Yaw, 0) * Vector3.forward, to);
                    if (ang > 45 || to.magnitude > 2600) continue;
                    float s = ang * 0.8f + to.magnitude * 0.004f;
                    if (s < score) { score = s; best = g; ground = true; }
                }
            if (best != lockOn) { lockOn = best; lockFor = 0; lockGround = ground; }
            else if (best != null) lockFor += dt;
            bool locked = lockOn != null && lockFor > 1.1f;
            if (lockOn != null && !locked && Time.time > nextBeep) { Sfx("ui_click_002", 0.25f); nextBeep = Time.time + 0.25f; }
            if (locked && Time.time > nextBeep) { Sfx("ui_click_005", 0.3f); nextBeep = Time.time + 0.12f; }

            // The cannon.
            if (jetGun && Time.time >= j.NextGun)
            {
                j.NextGun = Time.time + 0.07f;
                var from = j.Pos + j.Root.TransformDirection(new Vector3(0.9f, 0.4f, 6));
                JetPlane hit = null; Ground ghit = null;
                foreach (var p in planes)
                {
                    if (p.Dead || p.Side != 1) continue;
                    var to = p.Pos - j.Pos;
                    if (Vector3.Angle(j.Fwd, to) < 3.5f && to.magnitude < 1000) { hit = p; break; }
                }
                if (hit == null)
                    foreach (var g in grounds)
                    {
                        if (g.Dead) continue;
                        var to = g.Pos - j.Pos;
                        if (Vector3.Angle(j.Fwd, to) < 3f && to.magnitude < 1200) { ghit = g; break; }
                    }
                var end = hit != null ? hit.Pos + Random.insideUnitSphere * 2 : ghit != null ? ghit.Pos + Random.insideUnitSphere * 2 : j.Pos + j.Fwd * 900 + Random.insideUnitSphere * 6;
                Tracer(from, end, 0.12f);
                if (Time.frameCount % 2 == 0) PlayClip(Arms.Sound("lmg"), 0.45f);
                if (hit != null && Random.value < 0.6f) { HurtPlane(hit, 7, end); Spark(end, true); }
                if (ghit != null && Random.value < 0.5f) HurtGround(ghit, 4, end);
                if (holdFire) DeployFired(j.Pos, end, hit != null);
            }
            if (jetMissileTap)
            {
                jetMissileTap = false;
                if (jetMissiles <= 0) { Toast("Out of missiles. Use the gun.", true); Sfx("ui_error_004", 0.3f); }
                else
                {
                    jetMissiles--;
                    var target = locked && !lockGround ? lockOn : null;
                    LaunchMissile(j.Pos + j.Root.TransformDirection(new Vector3(jetMissiles % 2 == 0 ? 2.6f : -2.6f, -0.4f, 0)), j.Fwd, j.Speed + 120, target, 0);
                    if (target == null) Toast("No lock. The missile flies blind.");
                }
            }
            if (jetBombTap)
            {
                jetBombTap = false;
                if (jetBombs <= 0) Sfx("ui_error_004", 0.3f);
                else
                {
                    jetBombs--;
                    var target = locked && lockGround ? lockOn : null;
                    var bomb = Shapes.Cylinder(jetRange.transform, j.Pos - j.Root.up * 1.2f, new Vector3(0.5f, 1.5f, 0.5f), Shapes.Mat(Shapes.Hex("#5E6447"), 0.3f), "Bomb");
                    bomb.transform.rotation = j.Root.rotation * Quaternion.Euler(90, 0, 0);
                    shots3.Add(new Shot3 { T = bomb.transform, Vel = j.Fwd * j.Speed, Target = target, Side = 0, Life = 30, Bomb = true });
                    PlayClip(Arms.Sound("shotgun"), 0.25f);
                    if (target == null) Toast("No lock. The bomb falls free.");
                }
            }
            if (jetFlareTap)
            {
                jetFlareTap = false;
                if (jetFlares > 0 && Time.time > flareReady) { jetFlares--; flareReady = Time.time + 1.2f; Flares(j); }
                else Sfx("ui_error_004", 0.3f);
            }
        }

        void Flares(JetPlane p)
        {
            p.FlareAt = Time.time;
            for (int i = 0; i < 6; i++)
            {
                var f = Shapes.Ball(jetRange.transform, p.Pos - p.Fwd * 4, 0.7f, Shapes.Glow(Shapes.Hex("#FFF0C0")), "Flare");
                var l = f.AddComponent<Light>(); l.type = LightType.Point; l.range = 30; l.intensity = 4; l.color = Shapes.Hex("#FFD27A"); l.shadows = LightShadows.None;
                var tr = f.AddComponent<TrailRenderer>(); tr.sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
                tr.time = 1.4f; tr.startWidth = 1.2f; tr.endWidth = 0.1f; tr.startColor = new Color(1, 1, 1, 0.7f); tr.endColor = new Color(1, 1, 1, 0);
                StartCoroutine(FlareFall(f, p.Fwd * p.Speed * 0.4f + Quaternion.Euler(0, p.Yaw + (i - 2.5f) * 30, 0) * Vector3.back * 30 + Vector3.down * 8));
            }
            if (p == myJet) PlayClip(Arms.Sound("shotgun"), 0.2f);
            // Missiles chasing this plane go for the flares instead (most of the time).
            foreach (var s in shots3)
                if (!s.Bomb && s.Target == p && Random.value < (p == myJet ? 0.92f : 0.4f)) { s.Target = null; s.Decoyed = true; }
        }

        System.Collections.IEnumerator FlareFall(GameObject f, Vector3 v)
        {
            float t = 0;
            while (t < 3 && f != null) { t += Time.deltaTime; v += Vector3.down * 9 * Time.deltaTime; f.transform.position += v * Time.deltaTime; yield return null; }
            if (f != null) Destroy(f);
        }

        void Tracer(Vector3 from, Vector3 to, float width)
        {
            var go = new GameObject("Tracer");
            var lr = go.AddComponent<LineRenderer>();
            if (tracerMat == null) tracerMat = Shapes.Glow(Shapes.Hex("#FFE7A3"));
            lr.sharedMaterial = tracerMat; lr.positionCount = 2;
            lr.SetPosition(0, from); lr.SetPosition(1, Vector3.Lerp(from, to, 0.9f));
            lr.startWidth = width; lr.endWidth = width * 0.3f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Destroy(go, 0.06f);
        }

        void LaunchMissile(Vector3 from, Vector3 dir, float speed, object target, int side)
        {
            var go = Shapes.Cylinder(jetRange.transform, from, new Vector3(0.3f, 1.4f, 0.3f), Shapes.Mat(Shapes.Hex("#DADAD2"), 0.3f), "Missile");
            go.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(90, 0, 0);
            var glow = Shapes.Ball(go.transform, Vector3.down * 1.5f, 0.7f, Shapes.Glow(Shapes.Hex("#FFC66A")), "Motor");
            var l = glow.AddComponent<Light>(); l.type = LightType.Point; l.range = 16; l.intensity = 3; l.color = Shapes.Hex("#FFB35A"); l.shadows = LightShadows.None;
            var tr = go.AddComponent<TrailRenderer>(); tr.sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            tr.time = 2.4f; tr.startWidth = 1.4f; tr.endWidth = 3.5f; tr.minVertexDistance = 2;
            tr.startColor = new Color(0.95f, 0.93f, 0.9f, 0.7f); tr.endColor = new Color(0.8f, 0.8f, 0.8f, 0);
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shots3.Add(new Shot3 { T = go.transform, Vel = dir.normalized * speed, Target = target, Side = side, Life = 9, Speed = speed });
            float d = (from - You.transform.position).magnitude;
            PlayClip(Arms.Sound("shotgun"), Mathf.Clamp01(1.1f - d / 900f) * 0.6f);
        }

        void ShotsTick(float dt)
        {
            for (int i = shots3.Count - 1; i >= 0; i--)
            {
                var s = shots3[i];
                if (s.T == null) { shots3.RemoveAt(i); continue; }
                s.Life -= dt;
                Vector3 aim = Vector3.zero; bool has = false;
                if (s.Target is JetPlane tp && !tp.Dead) { aim = tp.Pos + tp.Fwd * tp.Speed * 0.15f; has = true; }
                else if (s.Target is Ground tg && !tg.Dead) { aim = tg.Pos + Vector3.up; has = true; }
                if (s.Bomb)
                {
                    // Falls; with a lock its fins steer it onto the target.
                    s.Vel += Vector3.down * 9.8f * dt;
                    if (has)
                    {
                        var to = aim - s.T.position;
                        var flatV = new Vector3(s.Vel.x, 0, s.Vel.z);
                        float tHit = Mathf.Max(0.3f, (s.T.position.y - aim.y) / Mathf.Max(5, -s.Vel.y));
                        var wantFlat = new Vector3(to.x, 0, to.z) / tHit;
                        flatV = Vector3.MoveTowards(flatV, wantFlat, dt * 60);
                        s.Vel = new Vector3(flatV.x, s.Vel.y, flatV.z);
                    }
                    s.Vel *= 1 - dt * 0.05f;
                }
                else
                {
                    if (has) s.Vel = Vector3.RotateTowards(s.Vel, aim - s.T.position, (s.Side == 0 ? 2.4f : 1.6f) * dt, 0);
                    else if (s.Decoyed) s.Vel = Vector3.RotateTowards(s.Vel, Vector3.down, 0.5f * dt, 0);
                    s.Vel = s.Vel.normalized * Mathf.MoveTowards(s.Vel.magnitude, s.Speed + 90, dt * 60);
                }
                var next = s.T.position + s.Vel * dt;
                s.T.rotation = Quaternion.LookRotation(s.Vel) * Quaternion.Euler(90, 0, 0);
                s.T.position = next;
                bool done = s.Life <= 0;
                if (has && (aim - next).magnitude < (s.Bomb ? 14 : 12))
                {
                    if (s.Target is JetPlane hp) HurtPlane(hp, s.Side == 0 ? 160 : 80, next);
                    else if (s.Target is Ground hg) HurtGround(hg, 999, next);
                    done = true;
                }
                if (next.y - 0 < RangeFloor(next) + 0.5f)
                {
                    done = true;
                    // A bomb on the ground still wrecks anything close.
                    foreach (var g in grounds) if (!g.Dead && Flat(g.Pos - next).magnitude < (s.Bomb ? 28 : 10)) HurtGround(g, 999, g.Pos);
                }
                if (done)
                {
                    Boom(next, false);
                    if (s.Bomb || next.y - 0 < 30) ShellHit(new Vector3(next.x, 0 + RangeFloor(next), next.z), 1);
                    Destroy(s.T.gameObject);
                    shots3.RemoveAt(i);
                }
            }
        }

        void HurtPlane(JetPlane p, float dmg, Vector3 at)
        {
            if (p.Dead) return;
            p.Hp -= dmg;
            if (p == myJet)
            {
                jetShake = 0.6f;
                Sfx("ui_error_004", 0.5f);
                if (p.Hp < p.MaxHp * 0.4f && Time.time > jetWarn) { Radio("Capt. Brooks", "Shrike, you're trailing smoke! Bring it home!", 2.5f); jetWarn = Time.time + 12; }
            }
            if (p.Hp <= 0) PlaneDown(p, at);
        }

        void HurtGround(Ground g, float dmg, Vector3 at)
        {
            if (g.Dead) return;
            g.Hp -= dmg;
            if (g.Hp > 0) { Spark(at, true); return; }
            g.Dead = true;
            Boom(g.Pos + Vector3.up * 2, false);
            Fire(g.T, g.Kind == "depot" ? 4 : 2.5f);
            foreach (Transform t in g.T) if (t.name != "Wreck fire") t.localScale = new Vector3(t.localScale.x, t.localScale.y * 0.4f, t.localScale.z);
            missionKills++;
            Toast(g.Kind == "sam" ? "SAM site destroyed!" : "Target destroyed!");
        }

        // ---------- Red Talon pilots and gunners ----------

        void PlanesTick(float dt)
        {
            var me = myJet;
            foreach (var p in planes)
            {
                if (p.Dead || p == me) continue;
                Vector3 want;
                float alt = p.Pos.y - 0;
                if (p.Kind == "bomber")
                {
                    // Bombers fly straight at their target and drop when they get there.
                    want = p.Goal + Vector3.up * 520 - p.Pos;
                    if (Flat(p.Goal - p.Pos).magnitude < 260) { BomberDrops(p); continue; }
                }
                else if (me != null && !me.Dead && landing < 0 && jetTakeoff > 5)
                {
                    var to = me.Pos - p.Pos;
                    bool tailed = Vector3.Angle(me.Fwd, p.Pos - me.Pos) < 25 && to.magnitude < 900;
                    if (tailed && Time.time > p.Jink) { p.Jink = Time.time + Random.Range(2.5f, 4.5f); p.Goal = p.Pos + Quaternion.Euler(Random.Range(-30, 30), Random.Range(-120, 120), 0) * p.Fwd * 600; if (Random.value < 0.35f && p.FlareAt < Time.time - 6) Flares(p); }
                    want = tailed && Time.time < p.Jink - 0.8f ? p.Goal - p.Pos : (me.Pos + me.Fwd * me.Speed * 0.8f) - p.Pos;
                    // Guns and missiles when you're in front of them.
                    float ang = Vector3.Angle(p.Fwd, to);
                    if (ang < 7 && to.magnitude < 750 && Time.time >= p.NextGun)
                    {
                        p.NextGun = Time.time + 0.12f;
                        var end = me.Pos + Random.insideUnitSphere * (Random.value < 0.3f ? 1 : 12);
                        Tracer(p.Pos + p.Fwd * 7, end, 0.18f);
                        if ((end - me.Pos).magnitude < 3) HurtPlane(me, 2.2f, end);
                    }
                    if (ang < 22 && to.magnitude < 2000 && to.magnitude > 400 && Time.time >= p.NextMissile)
                    {
                        p.NextMissile = Time.time + Random.Range(11f, 17f);
                        LaunchMissile(p.Pos - p.Root.up * 1.2f, p.Fwd, p.Speed + 80, me, 1);
                    }
                }
                else want = p.Goal - p.Pos;
                // Keep off the ground and the mesas.
                if (alt < RangeFloor(p.Pos + p.Fwd * 200) + 120) want = new Vector3(want.x, Mathf.Abs(want.magnitude) * 0.6f, want.z);
                if (Flat(RangeCenter - p.Pos).magnitude > RangeRadius) want = RangeCenter + Vector3.up * 600 - p.Pos;
                var dir = Vector3.RotateTowards(p.Fwd, want, (p.Kind == "bomber" ? 0.25f : 0.85f) * dt, 0);
                dir.y = Mathf.Clamp(dir.y, -0.6f, 0.6f);
                float yawWas = p.Yaw;
                var rot = Quaternion.LookRotation(dir);
                p.Yaw = rot.eulerAngles.y; p.Pitch = rot.eulerAngles.x;
                p.Roll = Mathf.Lerp(p.Roll, Mathf.Clamp(-Mathf.DeltaAngle(yawWas, p.Yaw) / Mathf.Max(dt, 0.001f) * 1.4f, -70, 70), dt * 3);
                p.Root.rotation = rot * Quaternion.Euler(0, 0, p.Roll);
                p.Root.position += dir * p.Speed * dt;
            }
            // SAM sites shoot at you when you're in their bubble and low enough.
            if (me != null && !me.Dead && landing < 0)
                foreach (var g in grounds)
                {
                    if (g.Dead || g.Kind != "sam") continue;
                    var to = me.Pos - g.Pos;
                    var turret = g.T.Find("Launcher"); if (turret != null) turret.rotation = Quaternion.Slerp(turret.rotation, Quaternion.LookRotation(Flat(to)), dt * 2);
                    if (to.magnitude < 2400 && to.y < 1900 && Time.time > g.NextShot)
                    {
                        g.NextShot = Time.time + Random.Range(8f, 12f);
                        LaunchMissile(g.Pos + Vector3.up * 4, (to.normalized + Vector3.up * 0.6f).normalized, 140, me, 1);
                        Radio("Capt. Brooks", "SAM launch! Flares, flares!", 2);
                    }
                }
        }

        void BomberDrops(JetPlane p)
        {
            p.Dead = true;
            bombersHome++;
            for (int i = 0; i < 5; i++) ShellHit(p.Goal + new Vector3(Random.Range(-30f, 30f), 0, Random.Range(-30f, 30f)), 1);
            Boom(p.Goal, false);
            Radio("Capt. Brooks", "Bombs on the strip! We've got wounded!", 3);
            p.Root.gameObject.SetActive(false);
        }

        void JetHud(bool flying)
        {
            var j = myJet;
            bool show = !Hud.Busy;
            if (jetUi.gameObject.activeSelf != show) jetUi.gameObject.SetActive(show);
            float alt = j.Pos.y - 0;
            int enemies = planes.FindAll(p => p.Side == 1 && !p.Dead).Count + grounds.FindAll(g => !g.Dead).Count;
            jetText.text = Mathf.RoundToInt(j.Speed * 1.94f) + " kn    ALT " + Mathf.RoundToInt(alt * 3.28f) + " ft    HULL " + Mathf.RoundToInt(Mathf.Max(0, 100 * j.Hp / j.MaxHp)) + "%    " + enemies + " hostile";
            missileText.text = jetMissiles.ToString();
            flareText.text = jetFlares.ToString();
            bombText.text = jetBombs.ToString();
            bombBtn.gameObject.SetActive(jetBombs > 0);
            bool canLand = landing < 0 && flying && missionStage >= 3 && Flat(RunwayStart - j.Pos).magnitude < 2600 && alt < 900;
            landBtn.gameObject.SetActive(canLand);
            if (jetLandTap) { jetLandTap = false; if (canLand) StartLanding(); }
            // Missiles coming for you.
            bool incoming = shots3.Exists(s => !s.Bomb && s.Target == (object)j);
            warnText.text = incoming && Mathf.Repeat(Time.time, 0.5f) < 0.32f ? "MISSILE  ·  FLARES!" : "";
            if (incoming && Time.time > warnBeep) { Sfx("ui_error_004", 0.35f); warnBeep = Time.time + 0.5f; }
            // Lock box and a red mark over every enemy.
            bool locked = lockOn != null && lockFor > 1.1f;
            Vector3? lockAt = lockOn is JetPlane lp ? lp.Pos : lockOn is Ground lg ? lg.Pos + Vector3.up * 3 : (Vector3?)null;
            bool boxOn = show && flying && lockAt != null && PinTo(lockBox, lockAt.Value, false);
            if (lockImg.gameObject.activeSelf != boxOn) lockImg.gameObject.SetActive(boxOn);
            if (boxOn)
            {
                float k = locked ? 1 : 1.6f - Mathf.Min(1, lockFor / 1.1f) * 0.6f;
                lockBox.sizeDelta = Vector2.one * 80 * k;
                lockImg.color = locked ? new Color(1, 0.3f, 0.25f, 0.95f) : new Color(0.6f, 1f, 0.6f, 0.9f);
            }
            int n = 0;
            if (show && flying)
            {
                foreach (var p in planes) if (!p.Dead && p.Side == 1) Mark(ref n, p.Pos, p.Kind == "bomber" ? "#FFB35A" : "#FF5A4A");
                foreach (var g in grounds) if (!g.Dead) Mark(ref n, g.Pos + Vector3.up * 4, "#FFD27A");
                if (missionStage >= 3) Mark(ref n, RunwayStart, "#7FE0A0");
            }
            for (int i = n; i < jetMarks.Count; i++) jetMarks[i].gameObject.SetActive(false);
        }

        float warnBeep;

        void Mark(ref int n, Vector3 at, string hex)
        {
            if (n >= jetMarks.Count)
            {
                var d = Ui.Panel("Mark", Hud.Root, Color.white, false, 1.6f);
                d.raycastTarget = false; d.sprite = Icons.Ring(1f);
                jetMarks.Add(d);
            }
            var img = jetMarks[n++];
            img.gameObject.SetActive(true);
            img.color = Shapes.Hex(hex);
            bool on = PinTo(img.rectTransform, at, true);
            img.rectTransform.sizeDelta = Vector2.one * (on ? 26 : 18);
        }

        // ---------- Landing ----------

        Vector3 landFrom; Quaternion landRot; float landSpeed;

        void StartLanding()
        {
            landing = 0;
            landFrom = myJet.Pos; landRot = myJet.Root.rotation; landSpeed = myJet.Speed;
            jetBoost = false; jetGun = false;
            Radio("Capt. Brooks", "Shrike, Anvil. Cleared to land runway one-eight. Welcome home.");
        }

        void LandTick(float dt)
        {
            var j = myJet;
            landing += dt;
            // Swing onto the approach and glide down onto the numbers, then roll out and stop.
            var approach = RunwayStart + Vector3.forward * 1400 + Vector3.up * 120;
            var touch = RunwayStart + Vector3.back * 40 + Vector3.up * 1.7f;
            var stop = RunwayStart + Vector3.back * 380 + Vector3.up * 1.7f;
            Vector3 at; Vector3 look;
            if (landing < 5)
            {
                float t = Mathf.SmoothStep(0, 1, landing / 5);
                var mid = Vector3.Lerp(landFrom, approach, 0.5f) + Vector3.up * 60;
                at = Vector3.Lerp(Vector3.Lerp(landFrom, mid, t), Vector3.Lerp(mid, approach, t), t);
                look = Vector3.Lerp(landRot * Vector3.forward, Vector3.back, t);
                j.Speed = Mathf.Lerp(landSpeed, 90, t);
            }
            else if (landing < 11)
            {
                float t = (landing - 5) / 6;
                at = Vector3.Lerp(approach, touch, t);
                look = Vector3.back + Vector3.up * 0.06f;
                j.Speed = 80;
                if (landing > 6) SetGear(j, true);
            }
            else
            {
                float t = Mathf.Clamp01((landing - 11) / 5);
                at = Vector3.Lerp(touch, stop, 1 - (1 - t) * (1 - t));
                look = Vector3.back;
                j.Speed = Mathf.Lerp(70, 0, t);
                if (landing > 16.2f) { Debrief(bombersHome == 0 || Missions[mission].id != "intercept"); return; }
            }
            var flatPrev = j.Pos;
            j.Root.position = at;
            j.Pitch = Mathf.Lerp(j.Pitch, landing > 11 ? 0 : -4, dt * 2);
            j.Roll = Mathf.Lerp(j.Roll, 0, dt * 2);
            j.Yaw = Quaternion.LookRotation(Flat(look).sqrMagnitude > 0.01f ? Flat(look) : Vector3.back).eulerAngles.y;
            j.Root.rotation = Quaternion.Euler(j.Pitch, j.Yaw, j.Roll);
            if (j.Engine != null) j.Engine.pitch = Mathf.Lerp(j.Engine.pitch, 0.8f, dt);
        }

        // ---------- Missions ----------

        Ground SamSite(Vector3 at)
        {
            var root = new GameObject("SAM site").transform;
            root.SetParent(jetRange.transform, false);
            root.position = at;
            var olive = Shapes.Mat(Shapes.Hex("#6B6A4A"), 0.3f);
            var sack = PocketPet.Surf.Get("weave", "#B49C72", 1.6f);
            for (int i = 0; i < 14; i++)
            {
                float t = i / 14f * Mathf.PI * 2;
                var s = Shapes.Box(root, at + new Vector3(Mathf.Cos(t) * 9, 0.6f, Mathf.Sin(t) * 9), new Vector3(4.2f, 1.2f, 1.4f), sack, "Berm");
                s.transform.rotation = Quaternion.Euler(0, -t * Mathf.Rad2Deg + 90, 0);
            }
            var launcher = new GameObject("Launcher").transform; launcher.SetParent(root, false); launcher.position = at;
            Shapes.Box(launcher, at + new Vector3(0, 0.8f, 0), new Vector3(3.2f, 1.6f, 4.4f), olive, "Base");
            for (int k = 0; k < 4; k++)
            {
                var tube = Shapes.Cylinder(launcher, at + new Vector3(-1.05f + k * 0.7f, 2.6f, 0.4f), new Vector3(0.55f, 2.4f, 0.55f), olive, "Tube");
                tube.transform.rotation = Quaternion.Euler(55, 0, 0);
                Shapes.Ball(launcher, at + new Vector3(-1.05f + k * 0.7f, 3.9f, 2.3f), 0.26f, Shapes.Mat(Shapes.Hex("#DADAD2"), 0.3f), "Warhead");
            }
            var radar = Shapes.Box(root, at + new Vector3(6, 1.2f, -4), new Vector3(2.4f, 2.2f, 4), olive, "Radar truck");
            var dish = Shapes.Cylinder(root, at + new Vector3(6, 3.3f, -4), new Vector3(3.2f, 0.12f, 3.2f), Shapes.Mat(Shapes.Hex("#8A8C7C"), 0.4f), "Radar dish");
            dish.transform.rotation = Quaternion.Euler(70, 0, 0);
            dish.AddComponent<Spinner>();
            var g = new Ground { Kind = "sam", T = root, Hp = 40, NextShot = Time.time + 4 };
            grounds.Add(g);
            return g;
        }

        Ground Depot(Vector3 at, float yaw)
        {
            var root = new GameObject("Depot").transform;
            root.SetParent(jetRange.transform, false);
            root.position = at; root.rotation = Quaternion.Euler(0, yaw, 0);
            var mud = PocketPet.Surf.Get("stucco", "#BFA27C");
            var tin = PocketPet.Surf.Get("corrugated", "#7C705A", 0.8f);
            var dark = Shapes.Mat(Shapes.Hex("#1E2022"), 0.4f);
            Shapes.Box(root, at + new Vector3(0, 3, 0), new Vector3(22, 6, 12), mud, "Bunker");
            Shapes.Box(root, at + new Vector3(0, 6.2f, 0), new Vector3(23, 0.4f, 13), tin, "Bunker roof");
            Shapes.Box(root, at + new Vector3(0, 2.2f, -6.05f), new Vector3(6, 4.4f, 0.2f), dark, "Bunker door");
            for (int i = 0; i < 3; i++) Shapes.Cylinder(root, at + new Vector3(16 + i * 5, 2.2f, 4), new Vector3(4, 2.2f, 4), Shapes.Mat(Shapes.Hex("#8E8A7A"), 0.5f), "Fuel tank");
            var wood = Look.Wood("#7A5636", 0.6f);
            for (int i = 0; i < 8; i++) Shapes.Box(root, at + new Vector3(-16 + (i % 4) * 1.6f, 0.6f + (i / 4) * 1.2f, 3), new Vector3(1.4f, 1.1f, 1.4f), wood, "Crate");
            var flag = Shapes.Box(root, at + new Vector3(-11, 9, -5), new Vector3(0.1f, 1.2f, 2), Shapes.Mat(Shapes.Hex("#9E1F1A"), 0.2f), "Talon flag");
            Shapes.Cylinder(root, at + new Vector3(-11, 4.5f, -6), new Vector3(0.12f, 4.5f, 0.12f), steelGrey, "Flagpole");
            var g = new Ground { Kind = "depot", T = root, Hp = 60 };
            grounds.Add(g);
            return g;
        }

        void StartJetMission(string id)
        {
            ClearPlanes();
            missionKills = 0; bombersHome = 0;
            BoardJet();
            var c = RangeCenter;
            switch (id)
            {
                case "intercept":
                    // Two bombers and an escort coming down from the north at the FOB.
                    for (int i = 0; i < 2; i++)
                    {
                        var b = SpawnPlane("bomber", 1, JP(-600 + i * 120, 4100 + i * 80) + Vector3.up * 520, 170, 62);
                        b.Goal = RunwayStart + new Vector3(80, 0, -110);
                    }
                    var e = SpawnPlane("talonjet", 1, JP(-520, 3900) + Vector3.up * 650, 170, 120); e.Goal = JP(60, 400) + Vector3.up * 500; e.NextMissile = Time.time + 30;
                    SetObjective(JP(-500, 3600), "Stop the bombers before they reach Anvil Strip");
                    Radio("Capt. Brooks", "Two Talon bombers and an escort, inbound from the north for the strip. Don't let them get there.", 4);
                    break;
                case "dogfight":
                    for (int i = 0; i < 3; i++) { var f = SpawnPlane("talonjet", 1, c + new Vector3(-400 + i * 300, 700, 1800), 180, 130); f.Goal = c + Vector3.up * 600; f.NextMissile = Time.time + 20 + i * 5; }
                    SetObjective(c + new Vector3(0, 0, 1600), "Clear the sky: three Talon fighters");
                    Radio("Capt. Brooks", "Three Talon fighters over the range. Clear the sky, Shrike.", 3.5f);
                    break;
                case "strike":
                    jetBombs = 4;
                    var site = c + new Vector3(900, 0, 2300);
                    SamSite(site + new Vector3(-420, 0, -260));
                    SamSite(site + new Vector3(380, 0, -180));
                    Depot(site, 20);
                    for (int i = 0; i < 2; i++) { var f = SpawnPlane("talonjet", 1, site + new Vector3(-300 + i * 600, 800, 400), 200, 125); f.Goal = site + Vector3.up * 700; f.NextMissile = Time.time + 25 + i * 8; }
                    SetObjective(site, "Knock out the SAM sites, then bomb the depot");
                    Radio("Capt. Brooks", "Red Talon's arms depot in the north valley. Two SAM sites guard it, and a pair of fighters. Bombs are on the rails.", 4);
                    break;
            }
            if (objBeacon != null) objBeacon.transform.localScale = new Vector3(14, 40, 14);
            missionStage = 1; stageAt = Time.time;
        }

        void JetMissionTick(float dt)
        {
            if (myJet == null) return;
            ShotsTick(dt);
            PlanesTick(dt);
            if (myJet.Dead || landing >= 0) return;
            float since = Time.time - stageAt;
            bool talonAir = planes.Exists(p => p.Side == 1 && !p.Dead);
            switch (Missions[mission].id)
            {
                case "intercept":
                    if (missionStage == 1 && planes.Exists(p => p.Kind == "bomber" && !p.Dead))
                    {
                        var lead = planes.Find(p => p.Kind == "bomber" && !p.Dead);
                        objective = lead.Pos; if (objBeacon != null) objBeacon.SetActive(false);
                    }
                    if (missionStage == 1 && !talonAir && since > 2)
                    {
                        missionStage = 3; stageAt = Time.time;
                        Radio("Capt. Brooks", bombersHome == 0 ? "All bandits down and the strip's untouched. Nice flying. Come home." : "Sky's clear, but they hit the strip. Bring it in.", 3.5f);
                        SetObjective(RunwayStart, "Fly back to Anvil Strip and land");
                        if (objBeacon != null) objBeacon.transform.localScale = new Vector3(14, 40, 14);
                    }
                    break;
                case "dogfight":
                    if (missionStage == 1 && !talonAir && since > 2)
                    {
                        missionStage = 2; stageAt = Time.time;
                        var c = RangeCenter;
                        for (int i = 0; i < 3; i++) { var f = SpawnPlane("talonjet", 1, c + new Vector3(1500, 900, -600 + i * 300), 270, 140); f.Goal = myJet.Pos; f.NextMissile = Time.time + 10 + i * 4; }
                        Radio("Capt. Brooks", "Three more coming in from the east, fast. Heads up!", 3);
                        SetObjective(c + new Vector3(1500, 0, -300), "Three more fighters from the east");
                        if (objBeacon != null) objBeacon.transform.localScale = new Vector3(14, 40, 14);
                    }
                    else if (missionStage == 2 && !talonAir && since > 2)
                    {
                        missionStage = 3; stageAt = Time.time;
                        Radio("Capt. Brooks", "Six for six. The sky is ours. Come home, Shrike.", 3);
                        SetObjective(RunwayStart, "Fly back to Anvil Strip and land");
                    }
                    break;
                case "strike":
                    if (missionStage == 1 && !grounds.Exists(g => g.Kind == "sam" && !g.Dead))
                    {
                        missionStage = 2; stageAt = Time.time;
                        Radio("Capt. Brooks", "SAMs are down. The depot's yours. Put a bomb on it.", 3);
                        objectiveText = "Bomb the depot"; ShowObjective();
                    }
                    if (missionStage >= 1 && missionStage < 3 && !grounds.Exists(g => !g.Dead))
                    {
                        missionStage = 3; stageAt = Time.time;
                        Radio("Capt. Brooks", "Secondary explosions! That depot is gone. Come home.", 3);
                        SetObjective(RunwayStart, "Fly back to Anvil Strip and land");
                        if (objBeacon != null) objBeacon.transform.localScale = new Vector3(14, 40, 14);
                    }
                    else if (missionStage < 3 && jetBombs == 0 && jetMissiles == 0 && !shots3.Exists(s => s.Bomb) && grounds.Exists(g => g.Kind == "depot" && !g.Dead) && since > 3 && Time.time > nextBeep + 3)
                    {
                        Toast("Out of bombs. Strafe the depot with the gun.");
                        nextBeep = Time.time + 6;
                    }
                    break;
            }
        }

        void EndJetMission()
        {
            LeaveJet();
            ClearPlanes();
        }
    }

    /// Turns a radar dish round and round.
    public class Spinner : MonoBehaviour
    {
        public float Speed = 60;
        void Update() { transform.Rotate(Vector3.up, Speed * Time.deltaTime, Space.World); }
    }
}
