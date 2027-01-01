using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// Rooftop sniping. Climb a fire escape (or Halden Tower's service stairs) to a nest, lie
    /// down behind the rifle and look through a real scope: drag to aim, zoom in steps, the view
    /// sways with your breathing (hold your breath to steady it), the bullet takes time to land
    /// and drops over distance, wind pushes it sideways, and people keep walking while it flies,
    /// so you lead them. Long hits sometimes follow the bullet in slow motion.
    /// Action-movie style like the rest of the game: no blood, people drop dazed with stars over
    /// their heads and get up later. Shots and bodies bring the police to the bottom of your ladder.
    public partial class Life
    {
        class Perch
        {
            public string Id, Name;
            public Vector3 Roof, Door, Stand;     // the nest on the roof, the ladder foot, where you stand to climb
            public float Yaw, Pitch, Face;        // the way the nest looks, a little down, and the way you face the ladder
            public Rect Own;                      // the roof you're lying on (your bullets clear its edge)
            public float Far = 260;
            public bool OnRoof;                   // set up on a roof you climbed onto: you come back to that roof
            public Rooftops.Deck Deck;
            public Perch Copy() => (Perch)MemberwiseClone();
            public bool Window;                   // a window (or roof edge) inside a tower: you stay inside the building
            public Vector3 WindowStand; public float WindowFace;
        }

        class Walker
        {
            public Avatar Body;
            public Transform Head;
            public Vector3 A, B;                  // the sidewalk lane they pace along
            public string Street;
            public float S, Speed, Pause, DownAt, Talk;
            public int Dir = 1, State;            // 0 walk, 1 stopped, 2 panic, 3 down, 4 leaving, 5 gone
            public bool Mark;
            public GameObject Stars, Cap;
            public Vector3 Pos => Body.transform.position;
            public Vector3 Along => (B - A).normalized;
            public float Len => (B - A).magnitude;
            public Vector3 Velocity => State == 0 || State == 2 || State == 4 ? Along * Dir * Speed : Vector3.zero;
        }

        class Bullet
        {
            public Vector3 P, V, From;
            public float Age;
            public GameObject Look;
            public bool Cam;
        }

        // Ballistics (game-scaled so leading and holding over matter at city distances).
        const float MuzzleSpeed = 420, ZeroRange = 100, Gravity = 9.81f;

        readonly List<Perch> perches = new List<Perch>();
        readonly List<Walker> crowd = new List<Walker>();
        readonly List<(Vector3 a, Vector3 b, string street)> lanes = new List<(Vector3, Vector3, string)>();
        readonly List<Bullet> bullets = new List<Bullet>();
        readonly List<GameObject> hiddenPeople = new List<GameObject>();
        readonly Dictionary<Avatar, Transform> heads = new Dictionary<Avatar, Transform>();
        Perch perch;
        public bool Sniping => perch != null;

        float aimYaw, aimPitch, recoil, swayT, breath = 1, breathOutUntil, boltAt, reloadAt = -1, flashA, hitShowUntil;
        int inMag;
        float zoomF = 3;                      // the scope's power, anywhere between its lowest and highest (the slider)
        /// The nearest of the scope's printed steps; setting it jumps the slider there.
        int zoomIx
        {
            get { var z = Glass.Zooms; int best = 0; for (int i = 1; i < z.Length; i++) if (Mathf.Abs(z[i] - zoomF) < Mathf.Abs(z[best] - zoomF)) best = i; return best; }
            set { var z = Glass.Zooms; zoomF = z[Mathf.Clamp(value, 0, z.Length - 1)]; }
        }
        bool scoped;                          // false: the wide look-around view, true: through the glass
        const float WideFov = 52;
        Vector2 tapFrom; float tapAt = -1; bool tapMoved;
        readonly List<Image> markers = new List<Image>();
        readonly List<Image> brackets = new List<Image>();
        Image wideDot; Text tagText; Image scopeBtn, nvBtn, camBtn, breathRing;
        float CamFov => scoped ? Fov : WideFov;
        bool holding, nightVision, firedOnce;
        Vector3 wind;
        float respondAt = -1, copsAt = -1, contractUntil = -1, contractCool;
        int civDown, contractPay, sessionHits;
        Walker contract;
        Bullet camBullet;
        Vector3 camImpact; float camHoldUntil = -1; Walker camWho;
        float farBefore = 120, fogStartBefore = 34, fogEndBefore = 120;
        int aimFinger = -1; Vector2 aimLast; float pinchLast;

        // Interface.
        RectTransform scopeUi, scopeSafe, scopeReticle;
        RawImage lens;
        Image blackL, blackR, flash, nvTint, centerDot, dropDot;
        readonly List<Image> milDots = new List<Image>();
        readonly List<Image> posts = new List<Image>();
        Image lineH, lineV;
        Text zoomText, rangeText2, windText, ammoText, hitText, topText, recordText;
        GameObject nvButton, contractButton, camButton;
        Texture2D lensClean, lensDirty;
        static Material trailMat, bulletMat;

        int Scope => Mathf.Clamp(Save.scope, 0, Arms.Scopes.Length - 1);
        Arms.Scope Glass => Arms.Scopes[Mathf.Max(1, Scope)];
        float ZoomLo => Glass.Zooms[0];
        float ZoomHi => Glass.Zooms[Glass.Zooms.Length - 1];
        float Zoom => Mathf.Clamp(zoomF, ZoomLo, ZoomHi);
        float Fov => 36f / Zoom;
        /// The sniper rifle in his hand, or else the best one he owns.
        int SniperGun
        {
            get
            {
                if (Save.gun >= 0 && Save.gun < Arms.Guns.Length && Arms.Guns[Save.gun].Sniper && Save.guns.Contains(Save.gun)) return Save.gun;
                int best = -1;
                foreach (var g in Save.guns) if (Arms.Guns[g].Sniper && (best < 0 || Arms.Guns[g].Price > Arms.Guns[best].Price)) best = g;
                return best;
            }
        }
        bool HasSniper => SniperGun >= 0;
        // Lying at the parapet, the scope just past the sandbags so nothing of the nest itself is in the glass.
        Vector3 Eye => perch.Roof + Vector3.up * 0.85f + Quaternion.Euler(0, perch.Yaw, 0) * Vector3.forward * 1.2f;

        // ---------- Setting up the nests ----------

        void SetUpSniper()
        {
            // 1 Main Street: the roof of the corner shop at the east end, looking west down the street.
            var main = RoofAt(new Vector2(100, -50.5f));
            if (main.top > 0)
            {
                var f = main.foot;
                AddPerch(new Perch
                {
                    Id = "mainst", Name = "Main Street rooftop", Own = f,
                    Roof = new Vector3(f.xMax - 2.2f, main.top, f.yMin + 1.3f),
                    Door = new Vector3(f.xMax - 1.1f, 0, f.yMin - 0.05f), Stand = new Vector3(f.xMax - 1.1f, 0, f.yMin - 1.35f), Face = 0,
                    Yaw = 215, Pitch = 14, Far = 200,
                });
            }
            // 2 Maple City: a tower on the corner of Market Avenue and 1st Street.
            var corner = new Vector2(470, -60);
            (Rect foot, float top) best = (default, 0); float bestD = 1e9f;
            foreach (var r in Town.Roofs)
            {
                if (r.top < 14 || r.top > 80 || !Town.CityArea.Contains(r.foot.center)) continue;
                float d = (r.foot.center - corner).magnitude;
                if (d < bestD) { bestD = d; best = r; }
            }
            if (best.top > 0 && bestD < 60)
            {
                var f = best.foot;
                // The roof corner nearest the crossing, looking at it and on down the avenue.
                float cx = Mathf.Abs(f.xMin - corner.x) < Mathf.Abs(f.xMax - corner.x) ? f.xMin : f.xMax;
                float cz = Mathf.Abs(f.yMin - corner.y) < Mathf.Abs(f.yMax - corner.y) ? f.yMin : f.yMax;
                float sx = Mathf.Sign(f.center.x - cx), sz = Mathf.Sign(f.center.y - cz);
                var roof = new Vector3(cx + sx * 1.4f, best.top, cz + sz * 1.4f);
                var look = new Vector3(corner.x, 0, corner.y) - new Vector3(cx, 0, cz);
                float yaw = Quaternion.LookRotation(look.sqrMagnitude > 1 ? look : new Vector3(-sx, 0, -sz)).eulerAngles.y;
                // The ladder runs up the face that looks at the nearer street.
                bool onX = Mathf.Abs(cz - corner.y) < Mathf.Abs(cx - corner.x);
                var door = onX ? new Vector3(cx + sx * 2.2f, 0, cz - sz * 0.05f) : new Vector3(cx - sx * 0.05f, 0, cz + sz * 2.2f);
                var outward = onX ? new Vector3(0, 0, -sz) : new Vector3(-sx, 0, 0);
                var stand = door + outward * 1.3f;
                for (int i = 0; i < 6 && !Town.Walkable(stand); i++) stand += outward * 0.8f;
                AddPerch(new Perch
                {
                    Id = "city", Name = "Maple City tower roof", Own = f, Roof = roof, Door = door, Stand = stand,
                    Face = Quaternion.LookRotation(-outward).eulerAngles.y, Yaw = yaw, Pitch = 12, Far = 250,
                });
            }
            // 3 Halden Tower: a hundred meters up, over Summit Street in Skyline Downtown.
            var h = Town.HaldenNest;
            if (h.roof != Vector3.zero)
            {
                Rect own = default;
                foreach (var r in Town.Roofs) if (r.foot.Contains(new Vector2(h.roof.x, h.roof.z)) && r.top > 60) own = r.foot;
                var stand = h.stand;
                if (!Town.Walkable(stand)) stand += Vector3.left * 1.5f;
                AddPerch(new Perch { Id = "halden", Name = "Halden Tower helipad", Own = own, Roof = h.roof, Door = h.door, Stand = stand, Face = 90, Yaw = 180, Pitch = 28, Far = 300 });
            }
            BuildScopeUi();
            SetUpCityNests();
        }

        (Rect foot, float top) RoofAt(Vector2 p)
        {
            foreach (var r in Town.Roofs) if (r.foot.Contains(p)) return r;
            return (default, 0);
        }

        void AddPerch(Perch p)
        {
            perches.Add(p);
            var root = new GameObject("Sniper nest " + p.Id).transform;
            root.SetParent(Town.transform, false);
            var dark = Shapes.Mat(Shapes.Hex("#2E3138"), 0.45f);
            var rust = Shapes.Mat(Shapes.Hex("#5B4A3E"), 0.3f);
            var sand = Shapes.Mat(Shapes.Hex("#B9A27A"), 0.15f);
            var tarp = Shapes.Mat(Shapes.Hex("#4D5A3E"), 0.2f);

            // The fire escape: rails, rungs, a safety cage up high, and a rooftop grab bar.
            var outward = new Vector3(p.Stand.x - p.Door.x, 0, p.Stand.z - p.Door.z).normalized;
            var side = Vector3.Cross(Vector3.up, outward);
            float top = p.Roof.y;
            bool stairs = p.Id == "halden";
            var foot = p.Door + outward * 0.28f;
            if (!stairs)
            {
                foreach (var s in new[] { -0.28f, 0.28f })
                {
                    var rail = Shapes.Box(root, foot + side * s + Vector3.up * (top + 1.1f) / 2, new Vector3(0.06f, top + 1.1f, 0.06f), dark, "Ladder rail");
                    rail.transform.rotation = Quaternion.LookRotation(outward);
                }
                for (float y = 0.35f; y < top + 0.2f; y += 0.32f)
                {
                    var rung = Shapes.Box(root, foot + Vector3.up * y, new Vector3(0.56f, 0.035f, 0.035f), dark, "Rung");
                    rung.transform.rotation = Quaternion.LookRotation(outward);
                }
                for (float y = 3.0f; y < top; y += 0.9f)
                {
                    var hoop = Shapes.Box(root, foot + outward * 0.42f + Vector3.up * y, new Vector3(0.8f, 0.04f, 0.04f), dark, "Cage");
                    hoop.transform.rotation = Quaternion.LookRotation(outward);
                }
                Town.Sign(p.Door + outward * 0.05f + side * 0.9f + Vector3.up * 2.1f, Quaternion.LookRotation(outward).eulerAngles.y, "FIRE ESCAPE", "#8A2B22", 1.2f, 0.26f, root);
            }
            else
            {
                // A steel service door in the tower's west wall.
                var door = Shapes.Box(root, p.Door + Vector3.up * 1.15f, new Vector3(1.1f, 2.3f, 0.08f), Shapes.Mat(Shapes.Hex("#5E6470"), 0.5f), "Service door");
                door.transform.rotation = Quaternion.LookRotation(outward);
                Town.Sign(p.Door + outward * 0.06f + Vector3.up * 2.6f, Quaternion.LookRotation(outward).eulerAngles.y, "ROOF ACCESS", "#2E3442", 1.5f, 0.3f, root);
            }

            if (!stairs)
            {
                // Anybody can climb it, rifle or not.
                var land = p.Door - outward * 1.3f; land.y = top;
                var deck = Rooftops.At(land, top) ?? Rooftops.Add(Rect.MinMaxRect(p.Own.xMin + 0.6f, p.Own.yMin + 0.6f, p.Own.xMax - 0.6f, p.Own.yMax - 0.6f), top, 0.3f);
                land.y = deck.Y;
                Rooftops.Add(new Rooftops.Climb { A = foot + outward * 0.32f, B = foot + outward * 0.32f + Vector3.up * (top - 0.05f), Foot = p.Door + outward * 1.1f, Land = land, Yaw = Quaternion.LookRotation(-outward).eulerAngles.y, High = deck });
            }

            NestProps(root, p);
            if (!stairs)
                foreach (var s in new[] { -0.28f, 0.28f })
                    Shapes.Box(root, foot + side * s + Vector3.up * (top + 0.9f), new Vector3(0.06f, 0.06f, 0.5f), dark, "Grab bar").transform.rotation = Quaternion.LookRotation(outward);

            // What you tap on the street.
            var tap = new GameObject("Nest access");
            tap.transform.SetParent(root, false);
            tap.transform.position = p.Door;
            var box = tap.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 1.3f, 0) + outward * 0.4f; box.size = new Vector3(1.6f, 2.6f, 1.6f);
            var t = tap.AddComponent<Thing>();
            t.Id = "nest_" + p.Id; t.Title = p.Name;
            t.Stand = p.Stand; t.Face = p.Face;
            var me = p;
            t.Add(new Act { Name = stairs ? "Take the stairs to the roof" : "Climb to the sniper nest", Minutes = 1, Door = stairs, Line = "Let's get up there.", Blocked = s => NestBlocked(s), OnDone = l => l.EnterNest(me) });
            t.Add(new Act { Name = "Look up at the roof", Minutes = 1, Line = "Nice view from up there, I bet.", Blocked = s => HasSniper ? "You've got the rifle. Climb up" : null, OnDone = l => l.Toast("A good spot for a sniper. Maple Outfitters sells sniper rifles, and Vic has one without paperwork.") });
        }

        /// The nest itself: sandbags along the edge, a tarp to lie on, the rifle on its bipod, an ammo can.
        void NestProps(Transform root, Perch p)
        {
            var sand = Shapes.Mat(Shapes.Hex("#B9A27A"), 0.15f);
            var tarp = Shapes.Mat(Shapes.Hex("#4D5A3E"), 0.2f);
            var rust = Shapes.Mat(Shapes.Hex("#5B4A3E"), 0.3f);
            var fwd = Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward;
            var right = Vector3.Cross(Vector3.up, fwd);
            var nest = p.Roof;
            var mat = Shapes.Box(root, nest + Vector3.up * 0.02f - fwd * 0.6f, new Vector3(1.4f, 0.04f, 2.2f), tarp, "Tarp");
            mat.transform.rotation = Quaternion.LookRotation(fwd);
            for (int i = -2; i <= 2; i++)
            {
                var bag = Shapes.RoundedBox(root, nest + fwd * 0.75f + right * (i * 0.52f) + Vector3.up * 0.14f, new Vector3(0.5f, 0.26f, 0.34f), sand, "Sandbag", false, 0.1f);
                bag.transform.rotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(0, (i % 2) * 6, 0);
                if (Mathf.Abs(i) <= 1)
                {
                    var bag2 = Shapes.RoundedBox(root, nest + fwd * 0.75f + right * (i * 0.52f + 0.26f) + Vector3.up * 0.38f, new Vector3(0.5f, 0.24f, 0.32f), sand, "Sandbag", false, 0.1f);
                    bag2.transform.rotation = Quaternion.LookRotation(fwd);
                }
            }
            var rifle = Arms.Make(root, Arms.Hawkeye, 1.5f);
            rifle.transform.position = nest + Vector3.up * 0.42f - fwd * 0.35f + right * 0.95f;
            rifle.transform.rotation = Quaternion.LookRotation(fwd);
            var can = Shapes.RoundedBox(root, nest - fwd * 1.1f + right * 0.8f + Vector3.up * 0.13f, new Vector3(0.3f, 0.26f, 0.16f), rust, "Ammo can", false, 0.03f);
            can.transform.rotation = Quaternion.LookRotation(fwd);
        }

        string NestBlocked(LifeSave s)
        {
            if (!HasSniper) return "You need a sniper rifle (Maple Outfitters, or Vic)";
            if (s.ammo[3] <= 0) return "No rifle rounds left";
            if (InCar) return "Get out of the car first";
            return null;
        }

        // ---------- Up and down ----------

        void EnterNest(Perch p)
        {
            if (NestBlocked(Save) != null) { Toast(NestBlocked(Save), true); return; }
            if (Save.scope <= 0) { Save.scope = 1; Save.scopesOwned |= 2; }
            Hud.CloseModal(); Hud.CloseMenu();
            You.ResetAll();
            if (p.Window) { You.Place(p.WindowStand, p.WindowFace); You.Look.Play("idle"); }
            else You.Place(p.Stand, p.Face);
            gunOut = false; firing = false;
            perch = p;
            aimYaw = p.Yaw; aimPitch = p.Pitch; recoil = 0; zoomIx = 0; breath = 1; holding = false; scoped = false; tapAt = -1;
            boltAt = 0; reloadAt = -1; flashA = 0; firedOnce = false;
            inMag = Mathf.Min(Arms.Guns[SniperGun].Mag, Save.ammo[3]);
            float windSpeed = Random.Range(0f, 4.5f);
            wind = Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * windSpeed;
            civDown = 0; sessionHits = 0; respondAt = -1; copsAt = -1; contract = null; contractUntil = -1;
            if (Speed != 1) SetSpeed(1);

            farBefore = Rig.Cam.farClipPlane; fogStartBefore = RenderSettings.fogStartDistance; fogEndBefore = RenderSettings.fogEndDistance;
            Rig.Cam.farClipPlane = 900;
            RenderSettings.fogStartDistance = 180; RenderSettings.fogEndDistance = 820;
            Rig.Mode = CameraRig.View.Scope;
            Rig.Cam.nearClipPlane = 0.3f;
            MochiAway = true;

            Hud.Safe.gameObject.SetActive(false);
            scopeUi.gameObject.SetActive(true);
            scopeUi.SetSiblingIndex(Hud.Safe.GetSiblingIndex() + 1);
            lens.texture = Scope <= 1 ? lensDirty : lensClean;
            GatherNestRoofs();
            BuildLanes();
            HideStreetPeople(true);
            for (int i = 0; i < 18; i++) SpawnWalker(true);
            Life.PlayClip(Arms.Sound("reload"), 0.5f);
            Sfx("ui_open_002", 0.4f);
            if (Save.First("sniper"))
                Toast("Look around, then tap someone (or slide the zoom up) to bring the scope up. Slide it to the bottom to lower it. Hold your breath to steady the shot, and lead people who are walking.");
            else if (!hitQueued) Toast(p.Name + ". " + (wind.magnitude > 2.5f ? "Windy today." : "Calm air.") + (Save.suppressor ? " Suppressor on." : ""));
            if (hitQueued) { hitQueued = false; contractCool = 0; TakeContract(); }
        }

        void LeaveNest(bool forced)
        {
            if (perch == null) return;
            var p = perch;
            perch = null;
            ZoneHide();
            Time.timeScale = 1;
            camBullet = null; camHoldUntil = -1;
            foreach (var b in bullets) if (b.Look != null) Destroy(b.Look);
            bullets.Clear();
            ClearCrowd();
            HideStreetPeople(false);
            nightVision = false;
            aimFinger = -1;
            scopeUi.gameObject.SetActive(false);
            Hud.Safe.gameObject.SetActive(true);
            Rig.Cam.farClipPlane = farBefore;
            RenderSettings.fogStartDistance = fogStartBefore; RenderSettings.fogEndDistance = fogEndBefore;
            if (p.Window && InTower)
            {
                // Still in the building: back to the room you were in.
                You.ResetAll();
                You.Place(p.WindowStand - Quaternion.Euler(0, p.WindowFace, 0) * Vector3.forward * 0.6f, p.WindowFace + 180);
                TowerCamera(true);
                if (Save.wanted >= 2) { ClearFoes(); raidNext = Time.time + 5; }   // the street cops are coming in after you
                if (forced || Save.wanted >= 2) Toast("Police are in " + p.Name.Split('·')[0].Trim() + " and coming up! Fight them, keep moving floor to floor, or grab the janitor's coveralls.", true);
                else if (sessionHits > 0) Toast("Rifle packed away. " + sessionHits + " hit" + (sessionHits == 1 ? "" : "s") + " this time.");
                if (!Shooting) Save.Write();
                return;
            }
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = p.Stand; Rig.Yaw = p.Face + 180; Rig.Pitch = 38; Rig.Distance = 18;
            Rig.FollowTarget = You.transform;
            Rig.Snap();
            MochiAway = false;
            You.ResetAll();
            You.Place(p.Stand, p.Face + 180);
            if (p.OnRoof && p.Deck != null)
            {
                // Back on the roof you set up on, standing at its real height.
                if (p.Deck.Mapped) p.Deck.Y = p.Stand.y;
                Rooftops.On = p.Deck; Rooftops.Aloft = true;
            }
            if (sessionHits > 0) Toast((forced ? (p.OnRoof ? "Police below! Get off this roof. " : "They're on the stairs! You're back on the street. ") : (p.OnRoof ? "Rifle packed away. " : "Back on the street. ")) + sessionHits + " hit" + (sessionHits == 1 ? "" : "s") + " this time.", forced);
            if (forced || Save.wanted > 0) { gunOut = Save.gun >= 0; Rig.Distance = 14; }
            if (!Shooting) Save.Write();
        }

        void HideStreetPeople(bool hide)
        {
            if (!hide)
            {
                foreach (var g in hiddenPeople) if (g != null) g.SetActive(true);
                hiddenPeople.Clear();
                return;
            }
            if (Traffic == null) return;
            // The town's own strollers don't take part, so they step aside while you're up here (no new ones come: SetUpLocals).
            foreach (var a in Traffic.People)
                if (a != null && a.gameObject.activeSelf && (a.transform.position - perch.Roof).magnitude < perch.Far + 80) { a.gameObject.SetActive(false); hiddenPeople.Add(a.gameObject); }
        }

        // ---------- People on the street below ----------

        Walker SpawnWalker(bool anywhere)
        {
            if (lanes.Count == 0) return null;
            var lane = lanes[Random.Range(0, lanes.Count)];
            var body = Avatar.Bodies[Random.Range(0, Avatar.Bodies.Length)].model;
            var a = Avatar.Spawn(Town.transform, body, Random.Range(0, 6), Random.Range(0, 8), Random.Range(0, 12), Random.Range(0, 8), "Pedestrian");
            var w = new Walker { Body = a, A = lane.a, B = lane.b, Street = lane.street, Speed = Random.Range(1.05f, 1.6f), Dir = Random.value < 0.5f ? 1 : -1 };
            w.S = anywhere ? Random.Range(0, w.Len) : (w.Dir > 0 ? 0 : w.Len);
            if (Random.value < 0.22f) { w.State = 1; w.Pause = Random.Range(3f, 12f); a.Play("idle", false, true); }
            else a.Play("walk", false, true);
            a.transform.position = WalkerAt(w);
            a.transform.rotation = Quaternion.LookRotation(w.Along * w.Dir + Vector3.forward * 1e-4f);
            crowd.Add(w);
            return w;
        }

        void ClearCrowd()
        {
            foreach (var w in crowd) if (w.Body != null) Destroy(w.Body.gameObject);
            crowd.Clear();
            contract = null;
        }

        Transform HeadOf(Avatar a)
        {
            if (a == null) return null;
            if (heads.TryGetValue(a, out var h) && h != null) return h;
            foreach (var t in a.GetComponentsInChildren<Transform>())
            {
                var n = t.name.ToLowerInvariant();
                if (n == "head" || n.EndsWith("head")) { heads[a] = t; return t; }
            }
            heads[a] = null;
            return null;
        }

        Vector3 HeadPos(Avatar a)
        {
            var h = HeadOf(a);
            return h != null ? h.position + Vector3.up * 0.08f : a.transform.position + Vector3.up * 1.6f;
        }

        void CrowdTick(float dt)
        {
            int alive = 0;
            for (int i = crowd.Count - 1; i >= 0; i--)
            {
                var w = crowd[i];
                if (w.Body == null || w.State == 5) { if (w.Body != null) Destroy(w.Body.gameObject); crowd.RemoveAt(i); continue; }
                alive++;
                switch (w.State)
                {
                    case 0: case 2: case 4:
                        {
                            if (w.State == 4)
                            {
                                if (Time.time - w.DownAt < 1.4f) break;          // still getting up
                                if (w.Talk < 2) { w.Talk = 2; w.Body.Play("walk", false, true); }
                            }
                            w.S += w.Dir * w.Speed * dt;
                            if (w.S < 0 || w.S > w.Len)
                            {
                                if (w.State != 0)
                                {
                                    // Ran (or limped) off the end of the street: gone.
                                    if (w == contract) ContractFailed("They got away.");
                                    w.State = 5;
                                    continue;
                                }
                                w.S = Mathf.Clamp(w.S, 0, w.Len);
                                if (Random.value < 0.45f || w.Mark) { w.Dir = -w.Dir; }
                                else { w.State = 5; continue; }   // turns the corner out of sight
                            }
                            else if (w.State == 0 && Random.value < dt * 0.025f) { w.State = 1; w.Pause = Random.Range(2.5f, 9f); w.Body.Play("idle", false, true); }
                            var dir = w.Along * w.Dir;
                            w.Body.transform.position = WalkerAt(w);
                            w.Body.transform.rotation = Quaternion.Slerp(w.Body.transform.rotation, Quaternion.LookRotation(dir + Vector3.forward * 1e-4f), dt * 6);
                            break;
                        }
                    case 1:
                        w.Pause -= dt;
                        if (w.Pause <= 0) { w.State = 0; if (Random.value < 0.4f) w.Dir = -w.Dir; w.Body.Play("walk", false, true); }
                        break;
                    case 3:
                        // Down for good; the body clears itself away later (Gore.Corpse).
                        if (Time.time - w.DownAt > 1.3f && w.Talk == 0) { w.Talk = 1; if (!w.Body.Limp) w.Body.Freeze("death"); }
                        break;
                }
            }
            // Keep the street busy.
            if (alive < 16 && Random.value < dt * 0.8f) SpawnWalker(false);
        }

        void Panic(Vector3 at, float radius)
        {
            foreach (var w in crowd)
            {
                if (w.State == 3 || w.State == 5) continue;
                if ((w.Pos - at).magnitude > radius) continue;
                bool wasCalm = w.State != 2;
                w.State = 2;
                w.Speed = Random.Range(3.6f, 4.6f);
                // Run away from it, along the sidewalk.
                w.Dir = Vector3.Dot(w.Along, w.Pos - at) >= 0 ? 1 : -1;
                if (wasCalm) w.Body.Play("run", false, true);
            }
        }

        // ---------- Every frame ----------

        bool nestsPinned;

        void SniperTick()
        {
            if (HasSniper != nestsPinned)
            {
                nestsPinned = HasSniper;
                if (nestsPinned) foreach (var p in perches) Town.Pins.Add((new Vector2(p.Stand.x, p.Stand.z), Shapes.Hex("#3B4034"), "Sniper nest"));
                else Town.Pins.RemoveAll(x => x.label == "Sniper nest");
            }
            if (perch == null) { CityNestTick(); NestHintTick(); return; }
            float dt = Time.deltaTime, udt = Time.unscaledDeltaTime;
            if (Speed != 1 && camBullet == null && camHoldUntil < 0) SetSpeed(1);

            // Breathing: held breath steadies the glass until you run out, then it shakes while you catch it.
            if (holding && breath > 0 && Time.unscaledTime > breathOutUntil) breath = Mathf.Max(0, breath - udt / Glass.Breath);
            else breath = Mathf.Min(1, breath + udt / 5f);
            if (holding && breath <= 0 && breathOutUntil < Time.unscaledTime) { breathOutUntil = Time.unscaledTime + 2.6f; holding = false; }
            bool steady = holding && breath > 0 && Time.unscaledTime > breathOutUntil;
            float aimSkill = Mathf.Clamp01(1 - AimLevel * 0.05f);
            float sway = Glass.Sway * Mathf.Lerp(0.55f, 1f, aimSkill) * (steady ? 0.1f : Time.unscaledTime < breathOutUntil ? 2.0f : 1f) * (Save.needs[(int)Need.Energy] < 25 ? 1.3f : 1f);
            swayT += udt;
            float sy = (Mathf.PerlinNoise(swayT * 0.32f, 3.1f) - 0.5f) * 2 * sway + Mathf.Sin(swayT * 1.3f) * sway * 0.25f;
            float sp = (Mathf.PerlinNoise(7.7f, swayT * 0.29f) - 0.5f) * 2 * sway + Mathf.Sin(swayT * 2.1f) * sway * 0.35f;   // breathing rises and falls
            recoil = Mathf.MoveTowards(recoil, 0, udt * (2.6f + recoil * 4));
            flashA = Mathf.MoveTowards(flashA, 0, udt * 4);

            // The camera: through the scope, or riding along with the bullet.
            var cam = Rig.Cam;
            if (camBullet != null && camBullet.Look != null)
            {
                var v = camBullet.V.normalized;
                var sideways = Vector3.Cross(Vector3.up, v).normalized;
                cam.transform.position = camBullet.P - v * 1.5f + Vector3.up * 0.22f + sideways * 0.35f;
                cam.transform.rotation = Quaternion.LookRotation(camBullet.P + v * 4 - cam.transform.position);
                cam.fieldOfView = 38;
            }
            else if (camHoldUntil > 0)
            {
                // Hold on the impact a moment, slowly circling.
                float k = 1 - (camHoldUntil - Time.unscaledTime) / 1.8f;
                var focus = camWho != null && camWho.Body != null ? camWho.Pos + Vector3.up * 0.7f : camImpact;
                var from = (Eye - focus); from.y = 0; from = from.normalized;
                var orbit = Quaternion.Euler(0, 35 + k * 40, 0) * from;
                cam.transform.position = focus + orbit * 4.2f + Vector3.up * 1.5f;
                cam.transform.rotation = Quaternion.LookRotation(focus - cam.transform.position);
                cam.fieldOfView = 40;
                if (Time.unscaledTime >= camHoldUntil) { camHoldUntil = -1; camWho = null; Time.timeScale = 1; }
            }
            else
            {
                // Over the glass the sway is the scope's; over the top of it (the wide view) it's only your breathing.
                float k = scoped ? 1 : 0.15f;
                cam.transform.position = Eye;
                cam.transform.rotation = Quaternion.Euler(aimPitch + sp * k - recoil, aimYaw + sy * k, 0);
                cam.fieldOfView = Mathf.MoveTowards(cam.fieldOfView, CamFov, udt * 140);
            }

            // Bolt, reload.
            if (reloadAt > 0 && Time.time >= reloadAt)
            {
                reloadAt = -1;
                inMag = Mathf.Min(Arms.Guns[SniperGun].Mag, Save.ammo[3]);
            }
            if (firedOnce && boltAt > 0 && Time.time >= boltAt - 0.55f) { firedOnce = false; PlayClip(Arms.Sound("rack"), 0.45f); }

            BulletsTick(dt);
            CrowdTick(dt);
            RoofPoliceTick();
            ContractTick();
            if (perch == null) return;

            // Night vision: brighter picture, green glass.
            bool night = darkness > 0.45f;
            if (nightVision && (!night || !Glass.NightVision)) nightVision = false;
            if (nightVision && Lighting.Grade != null) Lighting.Grade.postExposure.value += 1.9f;
            ScopeUiTick(night);
        }

        // ---------- Input ----------

        void SniperInput()
        {
            if (Hud.Busy || camBullet != null || camHoldUntil > 0) { aimFinger = -1; return; }
            float perPixel = Rig.Cam.fieldOfView / Mathf.Max(1, Screen.height) * 0.95f;
            int fingers = 0;
            Vector2 a = Vector2.zero, b = Vector2.zero;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && aimFinger < 0 && !Hud.OverUi(t.position)) { aimFinger = t.fingerId; aimLast = t.position; tapFrom = t.position; tapAt = Time.unscaledTime; tapMoved = false; }
                if (t.fingerId == aimFinger)
                {
                    if ((t.position - tapFrom).magnitude > Screen.height * 0.025f) tapMoved = true;
                    if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary) { Turn(t.position - aimLast, perPixel); aimLast = t.position; }
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        aimFinger = -1;
                        if (t.phase == TouchPhase.Ended && !tapMoved && Time.unscaledTime - tapAt < 0.35f) TapAt(t.position);
                    }
                }
                if (!Hud.OverUi(t.position)) { if (fingers == 0) a = t.position; else b = t.position; fingers++; }
            }
            // Pinch to zoom.
            if (fingers >= 2)
            {
                float d = (a - b).magnitude;
                if (pinchLast > 0 && scoped && d > 1) { PinchZoom(d / pinchLast); pinchLast = d; }
                else if (pinchLast > 0 && Mathf.Abs(d - pinchLast) > Screen.height * 0.07f) { ZoomStep(d > pinchLast ? 1 : -1); pinchLast = d; }
                else if (pinchLast <= 0) pinchLast = d;
                aimFinger = -1;
            }
            else pinchLast = 0;
            if (Input.touchCount == 0)
            {
                Vector2 m = Input.mousePosition;
                if (Input.GetMouseButtonDown(0) && !Hud.OverUi(m)) { aimFinger = 99; aimLast = m; tapFrom = m; tapAt = Time.unscaledTime; tapMoved = false; }
                if (Input.GetMouseButton(0) && aimFinger == 99) { if ((m - tapFrom).magnitude > Screen.height * 0.025f) tapMoved = true; Turn(m - aimLast, perPixel); aimLast = m; }
                if (Input.GetMouseButtonUp(0) && aimFinger == 99) { aimFinger = -1; if (!tapMoved && Time.unscaledTime - tapAt < 0.35f) TapAt(m); }
                float wheel = Input.mouseScrollDelta.y;
                if (Mathf.Abs(wheel) > 0.01f) ZoomStep(wheel > 0 ? 1 : -1);
                if (Input.GetKeyDown(KeyCode.Space)) SniperFire();
            }
        }

        void Turn(Vector2 delta, float perPixel)
        {
            aimYaw += delta.x * perPixel;
            aimPitch -= delta.y * perPixel;
            float rel = Mathf.DeltaAngle(perch.Yaw, aimYaw);
            if (Mathf.Abs(rel) > 85) aimYaw = perch.Yaw + Mathf.Sign(rel) * 85;
            aimPitch = Mathf.Clamp(aimPitch, -12, 70);
        }

        void ZoomStep(int d)
        {
            // Zooming in from the wide view raises the scope; zooming out past its lowest power lowers it.
            if (!scoped) { if (d > 0) ScopeUp(true); return; }
            if (d < 0 && zoomIx == 0) { ScopeUp(false); return; }
            int was = zoomIx;
            zoomIx = Mathf.Clamp(zoomIx + d, 0, Glass.Zooms.Length - 1);
            if (zoomIx != was) Sfx("ui_click_002", 0.35f);
        }

        /// Pinching through the glass changes the power smoothly; squeezing on past the lowest lowers the scope.
        float pinchLow = 1;
        void PinchZoom(float k)
        {
            float was = zoomF;
            zoomF = Mathf.Clamp(Zoom * k, ZoomLo, ZoomHi);
            if (zoomF <= ZoomLo + 0.01f && k < 1) { pinchLow *= k; if (pinchLow < 0.8f) { pinchLow = 1; ScopeUp(false); } } else pinchLow = 1;
            if (Mathf.FloorToInt(was) != Mathf.FloorToInt(zoomF)) Sfx("ui_click_002", 0.15f);
        }

        // ---------- The zoom slider: bottom notch = the wide view, then the scope's lowest power up to its highest ----------
        const float SlideTall = 300, SlideWide = 0.12f;
        RectTransform zoomKnob, zoomFill; Text zoomKnobText, zoomTopText;

        /// The slider's spot for the current view, 0 (wide, at the bottom) to 1 (highest power, at the top).
        float ZoomSlideV => !scoped ? 0 : SlideWide + (1 - SlideWide) * Mathf.InverseLerp(Mathf.Log(ZoomLo), Mathf.Log(ZoomHi), Mathf.Log(Zoom));

        void ZoomSlideTo(float v)
        {
            if (v < SlideWide * 0.6f) { ScopeUp(false); return; }
            float was = Zoom;
            if (!scoped) ScopeUp(true);
            float t = Mathf.Clamp01((v - SlideWide) / (1 - SlideWide));
            zoomF = Mathf.Exp(Mathf.Lerp(Mathf.Log(ZoomLo), Mathf.Log(ZoomHi), t));
            if (Mathf.FloorToInt(was) != Mathf.FloorToInt(zoomF)) Sfx("ui_click_002", 0.15f);
        }

        void BuildZoomSlider(RectTransform parent)
        {
            var track = Ui.Panel("Zoom slider", parent, new Color(0.05f, 0.06f, 0.08f, 0.55f), true);
            track.type = Image.Type.Sliced;
            Thumbs.Put(track.rectTransform, new Vector2(97, 290 + SlideTall / 2), new Vector2(64, SlideTall));
            var fill = Ui.Panel("Fill", track.transform, new Color(1, 1, 1, 0.22f), true); fill.raycastTarget = false;
            zoomFill = fill.rectTransform; zoomFill.anchorMin = new Vector2(0.5f, 0); zoomFill.anchorMax = new Vector2(0.5f, 0); zoomFill.pivot = new Vector2(0.5f, 0);
            // The wide notch at the bottom, a line where the glass starts.
            var notch = Ui.Panel("Notch", track.transform, new Color(1, 1, 1, 0.5f)); notch.sprite = null; notch.raycastTarget = false;
            Ui.Place(notch.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 32 + (SlideTall - 64) * SlideWide * 0.8f), new Vector2(40, 3));
            Hud.Art(track.transform, ActIcons.Art("eyes"), new Vector2(0, -SlideTall / 2 - 26), 36);
            var knob = Ui.Panel("Knob", track.transform, Color.white, true); knob.raycastTarget = false;
            zoomKnob = knob.rectTransform; zoomKnob.anchorMin = zoomKnob.anchorMax = new Vector2(0.5f, 0); zoomKnob.sizeDelta = new Vector2(70, 70);
            zoomKnobText = Ui.Label("Power", zoomKnob, "", 20, Shapes.Hex("#15181F"), true); zoomKnobText.raycastTarget = false; Ui.Stretch(zoomKnobText.rectTransform);
            zoomTopText = Ui.Label("Most", track.transform, "", 18, Color.white, true); zoomTopText.raycastTarget = false; Ui.Shadow(zoomTopText, 0.7f, 2);
            Ui.Place(zoomTopText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(90, 26));
            var drag = track.gameObject.AddComponent<SlideBar>();
            drag.Moved = local => ZoomSlideTo(Mathf.InverseLerp(32, SlideTall - 32, local.y));
        }

        void ZoomSliderTick()
        {
            if (zoomKnob == null) return;
            float y = Mathf.Lerp(32, SlideTall - 32, ZoomSlideV);
            zoomKnob.anchoredPosition = new Vector2(0, y);
            zoomFill.anchoredPosition = Vector2.zero; zoomFill.sizeDelta = new Vector2(64, y + 32);
            zoomKnobText.text = scoped ? Zoom.ToString(Zoom < 10 ? "0.0" : "0") + "x" : "wide";
            zoomTopText.text = ZoomHi.ToString("0") + "x";
        }

        void ScopeUp(bool up)
        {
            if (scoped == up) return;
            scoped = up;
            if (up) zoomIx = Mathf.Min(1, Glass.Zooms.Length - 1);
            else holding = false;
            Sfx(up ? "ui_click_002" : "ui_close_002", 0.4f);
        }

        /// A tap in the wide view: bring the scope up on whoever was tapped (or just where you tapped).
        void TapAt(Vector2 screen)
        {
            if (scoped) return;
            var cam = Rig.Cam;
            Walker best = null; float bestD = Screen.height * 0.07f;
            foreach (var w in crowd)
            {
                if (w.Body == null || w.State == 5) continue;
                var sp = cam.WorldToScreenPoint(w.Pos + Vector3.up * 1.0f);
                if (sp.z <= 0) continue;
                float d = ((Vector2)sp - screen).magnitude;
                if (d < bestD) { bestD = d; best = w; }
            }
            Vector3 dir = best != null ? (best.Pos + Vector3.up * 1.2f - Eye).normalized : cam.ScreenPointToRay(screen).direction;
            aimYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            aimPitch = -Mathf.Asin(Mathf.Clamp(dir.y, -1, 1)) * Mathf.Rad2Deg;
            float rel = Mathf.DeltaAngle(perch.Yaw, aimYaw);
            if (Mathf.Abs(rel) > 85) aimYaw = perch.Yaw + Mathf.Sign(rel) * 85;
            aimPitch = Mathf.Clamp(aimPitch, -12, 70);
            ScopeUp(true);
        }

        // ---------- Shooting ----------

        void SniperFire()
        {
            if (perch == null || camBullet != null || camHoldUntil > 0) return;
            if (!scoped) { ScopeUp(true); return; }
            if (reloadAt > 0) return;
            if (Time.time < boltAt) { PlayClip(Arms.Sound("empty"), 0.4f); return; }
            if (inMag <= 0)
            {
                if (Save.ammo[3] <= 0) { PlayClip(Arms.Sound("empty"), 0.6f); Toast("Out of rifle rounds. Maple Outfitters sells more.", true); return; }
                reloadAt = Time.time + 2.4f;
                PlayClip(Arms.Sound("reload"), 0.6f);
                return;
            }
            var gun = Arms.Guns[SniperGun];
            inMag--;
            Save.ammo[3] = Mathf.Max(0, Save.ammo[3] - 1);
            boltAt = Time.time + gun.Rate;
            firedOnce = true;
            var cam = Rig.Cam.transform;
            var from = cam.position + cam.forward * 0.6f;
            // Zeroed at 100 m, or closer when they are closer: under that the bullet goes where the crosshair is.
            GatherStreet(from, perch.Far); gunStopped = ""; zeroNow = NearZero(); float zero = Mathf.Asin(Mathf.Clamp(Gravity * zeroNow / (MuzzleSpeed * MuzzleSpeed), -1, 1)) / 2 * Mathf.Rad2Deg;
            var dir = Quaternion.AngleAxis(-zero, cam.right) * cam.forward;
            var b = new Bullet { P = from, From = from, V = dir * MuzzleSpeed };
            if (trailMat == null) trailMat = Shapes.Glow(new Color(1f, 0.95f, 0.8f, 1f));
            if (bulletMat == null) bulletMat = Shapes.Glow(Shapes.Hex("#FFE7A3"));
            b.Look = Shapes.Pill(null, from, new Vector3(0.05f, 0.09f, 0.05f), bulletMat, "Bullet");
            b.Look.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(90, 0, 0);
            var trail = b.Look.AddComponent<TrailRenderer>();
            trail.time = 0.18f; trail.startWidth = 0.05f; trail.endWidth = 0.0f;
            trail.sharedMaterial = trailMat;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Up close there's nothing to lead: whoever the crosshair is on when you pull the trigger is hit, even as they turn away.
            bool there = false; foreach (var f in foes) if (!there && f.Alive) there = PersonHit(f.Body, from, from + cam.forward * 120, out _, out _);
            if (there && (there = Trace(b, from, from + cam.forward * 121))) { b.Look.transform.position = b.P; Destroy(b.Look, 0.25f); } else bullets.Add(b);
            PlayClip(Arms.Sound(Save.suppressor ? "suppressed" : Arms.ShotSound(SniperGun)), Save.suppressor ? 0.6f : 0.75f);
            recoil = Scope >= 3 ? 1.6f : 2.4f;
            flashA = Save.suppressor ? 0.25f : 0.55f;
            TrainAim(1);
            // The crack carries: anyone near where it's aimed scatters, and somebody calls it in.
            if (foes.Count > 0) Noise(from, Save.suppressor ? 14 : 110, 0, true);
            if (!Save.suppressor)
            {
                if (respondAt < 0 && copsAt < 0) { respondAt = Time.time + 32; }
            }
            // Ride along with the bullet when it's a long shot at someone right under the crosshair.
            if (!there && !Save.bulletCamOff && !Shooting)
            {
                var who = UnderCrosshair(out float dist, out bool head);
                if (who != null && dist > 55 && (head || who == contract || Random.value < 0.35f))
                {
                    b.Cam = true; camBullet = b;
                    Time.timeScale = Mathf.Clamp(dist / (MuzzleSpeed * 2.2f), 0.06f, 0.3f);   // about two seconds of flight, however far
                }
            }
        }

        /// Who's under the middle of the crosshair right now, along a straight line.
        Walker UnderCrosshair(out float dist, out bool head)
        {
            var cam = Rig.Cam.transform;
            Walker best = null; dist = 0; head = false;
            float bestD = 1e9f;
            foreach (var w in crowd)
            {
                if (w.State == 3 || w.State == 5 || w.Body == null) continue;
                var hp = HeadPos(w.Body);
                var chest = w.Pos + Vector3.up * 1.15f;
                float along = Vector3.Dot(chest - cam.position, cam.forward);
                if (along < 5) continue;
                float off = Vector3.Cross(cam.forward, chest - cam.position).magnitude;
                float offH = Vector3.Cross(cam.forward, hp - cam.position).magnitude;
                if (Mathf.Min(off, offH) < 0.9f && along < bestD) { bestD = along; best = w; head = offH < 0.35f; }
            }
            dist = bestD;
            return best;
        }

        void BulletsTick(float dt)
        {
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                var b = bullets[i];
                bool done = false;
                const int sub = 4;
                for (int k = 0; k < sub && !done; k++)
                {
                    float h = dt / sub;
                    var accel = Vector3.down * Gravity + new Vector3(wind.x, 0, wind.z) * 0.9f;
                    var next = b.P + b.V * h + accel * (0.5f * h * h);
                    b.V += accel * h;
                    done = Trace(b, b.P, next);
                    if (!done) b.P = next;
                    b.Age += h;
                }
                if (!done && (b.Age > 2.6f || b.P.y < -2)) done = true;
                if (!done && b == camBullet && b.Age > 0.9f) { camBullet = null; Time.timeScale = 1; }   // a long miss: stop riding it
                if (b.Look != null && !done) { b.Look.transform.position = b.P; b.Look.transform.rotation = Quaternion.LookRotation(b.V) * Quaternion.Euler(90, 0, 0); }
                if (done)
                {
                    if (b.Look != null) Destroy(b.Look, 0.25f);
                    bullets.RemoveAt(i);
                    if (b == camBullet)
                    {
                        camBullet = null;
                        camHoldUntil = Time.unscaledTime + 1.8f;
                        Time.timeScale = 0.3f;
                    }
                }
            }
        }

        /// Checks one step of the bullet's flight: people, cars, buildings, the ground. True if it stopped.
        bool Trace(Bullet b, Vector3 p0, Vector3 p1)
        {
            float bestT = 2; int kind = -1; Walker hitW = null; Foe hitF = null; bool head = false;
            var seg = p1 - p0;
            // People on the street.
            foreach (var w in crowd)
            {
                if (w.Body == null || w.State == 3 || w.State == 5) continue;
                if (PersonHit(w.Body, p0, p1, out float t, out bool hd) && t < bestT) { bestT = t; kind = 0; hitW = w; head = hd; }
            }
            // Police (and anyone else after you) in view.
            foreach (var f in foes)
            {
                if (!f.Alive) continue;
                if (PersonHit(f.Body, p0, p1, out float t, out bool hd) && t < bestT) { bestT = t; kind = 1; hitF = f; head = hd; }
            }
            // Everybody else who's really out there: abroad and in the West the street isn't cleared for you.
            Avatar hitA = null;
            foreach (var a in street)
            {
                if (a == null || !a.isActiveAndEnabled || a.Limp) continue;
                if (PersonHit(a, p0, p1, out float t, out _) && t < bestT) { bestT = t; kind = 5; hitA = a; }
            }
            // Cars.
            foreach (var c in Car.All)
            {
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                var ct = c.transform;
                if ((ct.position - p0).sqrMagnitude > (seg.magnitude + 8) * (seg.magnitude + 8)) continue;
                // Hood, cabin and glass as they are: over the hood is clear, and a rifle round goes through a window.
                float long1 = seg.magnitude; if (FightMap.RayCar(c, p0, seg / long1, long1, out var wall) && wall.Part != FightMap.CarPart.Glass && wall.Distance / long1 < bestT) { bestT = wall.Distance / long1; kind = 2; }
            }
            // Buildings.
            foreach (var r in nestRoofs)
            {
                if (perch != null && r.foot == perch.Own)
                {
                    // Your own roof only stops a shot that drops back across it.
                    if (SegBox(p0, p1, new Vector3(r.foot.xMin, 0, r.foot.yMin), new Vector3(r.foot.xMax, perch.Roof.y - 0.05f, r.foot.yMax), out float to) && to < bestT) { bestT = to; kind = 3; }
                    continue;
                }
                if (Mathf.Max(p0.x, p1.x) < r.foot.xMin || Mathf.Min(p0.x, p1.x) > r.foot.xMax || Mathf.Max(p0.z, p1.z) < r.foot.yMin || Mathf.Min(p0.z, p1.z) > r.foot.yMax) continue;
                if (SegBox(p0, p1, new Vector3(r.foot.xMin, r.floor, r.foot.yMin), new Vector3(r.foot.xMax, r.top, r.foot.yMax), out float t) && t < bestT) { bestT = t; kind = 3; }
            }
            // The ground.
            float g1 = Town.GroundY(p1.x, p1.z, p1.y + 1) + 0.02f;
            if (p1.y <= g1 && p0.y > g1)
            {
                float t = (p0.y - g1) / (p0.y - p1.y);
                if (t < bestT) { bestT = t; kind = 4; }
            }
            if (kind < 0) return false;
            var at = p0 + seg * bestT;
            b.P = at;
            float dist = (at - b.From).magnitude;
            lastShotFrom = b.From; lastShotPower = 2.3f;   // a .308 round: big spray, hard fall
            gunStopped = kind == 0 ? "a walker" : kind == 1 ? "them" : kind == 2 ? "a car" : kind == 3 ? "a building" : kind == 5 ? "a stranger" : "the ground"; gunStopped += " at " + dist.ToString("0");
            switch (kind)
            {
                case 5: DropPasserby(hitA, at, seg.normalized, 2.3f); camWho = null; camImpact = at; break;
                case 0: KnockWalker(hitW, head, dist, at); break;
                case 1:
                    hitF.HitAt = at; hitF.HitDir = seg.normalized; hitF.HitPower = head ? 2.4f : 2f;
                    Gore.Hit(at, seg.normalized, hitF.Pos.y, 2.3f, head);
                    Gore.Wound(hitF.Body, at);
                    if (head) hitF.HitPart = BodyParts.Part.Head; bool cop = hitF.Team == 1; if (hitF.Last != Ending.None) hitF.Hp = 0; KnockDown(hitF);
                    sessionHits++; Save.snipeHits++; if (head) Save.snipeHeads++;
                    ShowHit(head ? "HEADSHOT · " + Mathf.RoundToInt(dist) + " m" : (cop ? "Officer down · " : "Hit · ") + Mathf.RoundToInt(dist) + " m", Hud.Coral);
                    camWho = null; camImpact = at;
                    break;
                case 2:
                    Spark(at, true);
                    PlayClip(Arms.Sound("ricochet"), 0.4f);
                    Sfx("impactPlate_light_000", 0.4f);
                    Panic(at, 14);
                    camImpact = at;
                    break;
                default:
                    Spark(at, false);
                    Dust(at);
                    Panic(at, Save.suppressor ? 5 : 9);
                    camImpact = at;
                    break;
            }
            return true;
        }

        bool PersonHit(Avatar body, Vector3 p0, Vector3 p1, out float t, out bool head)
        {
            t = 2; head = false;
            var pos = body.transform.position;
            // Quick reject.
            var seg = p1 - p0;
            float len = seg.magnitude;
            if (len < 1e-4f) return false;
            float along = Vector3.Dot(pos + Vector3.up - p0, seg / len);
            if (along < -1.5f || along > len + 1.5f) return false;
            // The same shape every other gun hits: where their head, chest, arms and legs really are.
            if (BodyParts.Of(body).Ray(p0, seg / len, len, out float at, out var part)) { t = at / len; head = part == BodyParts.Part.Head; return true; }
            var hp = HeadPos(body);
            float hs = SegPoint(p0, p1, hp, out float ht);
            if (hs < 0.16f * 0.16f) { t = ht; head = true; return true; }
            // Torso and legs as capsules (lying down they're on the ground, but nobody shoots the downed).
            float d = SegSeg(p0, p1, pos + Vector3.up * 0.9f, pos + Vector3.up * 1.42f, out float st);
            if (d < 0.25f * 0.25f) { t = st; return true; }
            d = SegSeg(p0, p1, pos + Vector3.up * 0.1f, pos + Vector3.up * 0.9f, out st);
            if (d < 0.16f * 0.16f) { t = st; return true; }
            return false;
        }

        static float SegPoint(Vector3 a, Vector3 b, Vector3 p, out float t)
        {
            var ab = b - a;
            t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-8f));
            return (a + ab * t - p).sqrMagnitude;
        }

        /// Squared distance between segment p1-q1 and segment p2-q2; s is where on the first.
        static float SegSeg(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2, out float s)
        {
            var d1 = q1 - p1; var d2 = q2 - p2; var r = p1 - p2;
            float a = Vector3.Dot(d1, d1), e = Vector3.Dot(d2, d2), f = Vector3.Dot(d2, r);
            float t;
            if (a <= 1e-8f && e <= 1e-8f) { s = t = 0; return r.sqrMagnitude; }
            if (a <= 1e-8f) { s = 0; t = Mathf.Clamp01(f / e); }
            else
            {
                float c = Vector3.Dot(d1, r);
                if (e <= 1e-8f) { t = 0; s = Mathf.Clamp01(-c / a); }
                else
                {
                    float bb = Vector3.Dot(d1, d2), denom = a * e - bb * bb;
                    s = denom != 0 ? Mathf.Clamp01((bb * f - c * e) / denom) : 0;
                    t = (bb * s + f) / e;
                    if (t < 0) { t = 0; s = Mathf.Clamp01(-c / a); }
                    else if (t > 1) { t = 1; s = Mathf.Clamp01((bb - c) / a); }
                }
            }
            return ((p1 + d1 * s) - (p2 + d2 * t)).sqrMagnitude;
        }

        /// Where segment a-b first enters the box, as 0..1 along it.
        static bool SegBox(Vector3 a, Vector3 b, Vector3 min, Vector3 max, out float t)
        {
            t = 0;
            float t0 = 0, t1 = 1;
            var d = b - a;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(d[i]) < 1e-7f) { if (a[i] < min[i] || a[i] > max[i]) return false; continue; }
                float inv = 1 / d[i];
                float ta = (min[i] - a[i]) * inv, tb = (max[i] - a[i]) * inv;
                if (ta > tb) { var x = ta; ta = tb; tb = x; }
                t0 = Mathf.Max(t0, ta); t1 = Mathf.Min(t1, tb);
                if (t0 > t1) return false;
            }
            t = t0;
            return true;
        }

        /// True if a building stands between the two points.
        bool Blocked(Vector3 a, Vector3 b)
        {
            foreach (var r in nestRoofs)
            {
                if (perch != null && r.foot == perch.Own)
                {
                    // Your own roof only blocks a line that drops back across it.
                    if (SegBox(a, b, new Vector3(r.foot.xMin, 0, r.foot.yMin), new Vector3(r.foot.xMax, perch.Roof.y - 0.05f, r.foot.yMax), out _)) return true;
                    continue;
                }
                if (Mathf.Max(a.x, b.x) < r.foot.xMin || Mathf.Min(a.x, b.x) > r.foot.xMax || Mathf.Max(a.z, b.z) < r.foot.yMin || Mathf.Min(a.z, b.z) > r.foot.yMax) continue;
                if (SegBox(a, b, new Vector3(r.foot.xMin, r.floor, r.foot.yMin), new Vector3(r.foot.xMax, r.top, r.foot.yMax), out _)) return true;
            }
            return false;
        }

        void KnockWalker(Walker w, bool head, float dist, Vector3 at)
        {
            w.State = 3; w.DownAt = Time.time; w.Talk = 0;
            var dir = ShotDir(at);
            w.Body.Play("death", true);
            // A rifle round: a burst of blood out the far side, a hard ragdoll fall, a spreading pool.
            Gore.Hit(at, dir, w.Pos.y, 2.3f, head);
            Gore.Wound(w.Body, at);
            Gore.Ragdoll(w.Body, at, dir, head ? 2.2f : 1.9f);
            Gore.Pool(w.Body, head ? 1.3f : 1.1f);
            Gore.Corpse(w.Body);
            Sfx("impactGeneric_light_000", 0.6f);
            sessionHits++; Save.snipeHits++;
            if (head) Save.snipeHeads++;
            bool record = dist > Save.snipeLongest + 0.5f;
            if (record) Save.snipeLongest = dist;
            TrainAim(head ? 10 : 6);
            camWho = w; camImpact = at;
            Panic(w.Pos, Save.suppressor ? 16 : 30);
            if (w == contract)
            {
                contract = null; contractUntil = -1;
                int pay = contractPay + (head ? 2000 : 0);
                DirtyEarn(pay);
                Save.contractsDone++;
                Sfx("jingle_money", 0.6f);
                ShowHit((head ? "HEADSHOT · " : "") + "CONTRACT DONE · +$" + pay.ToString("N0") + " dirty", Hud.Mint);
                Toast("Vic: \"Clean work. $" + pay.ToString("N0") + " is in your stash.\"");
                contractCool = Time.time + 25;
            }
            else
            {
                civDown++;
                Save.heat = Mathf.Min(100, Save.heat + 2);
                ShowHit((head ? "HEADSHOT · " : "Hit · ") + Mathf.RoundToInt(dist) + " m" + (record ? "  ·  NEW LONGEST" : ""), head ? Hud.Gold : Color.white);
                if (contract != null) { contractPay = Mathf.Max(5000, contractPay - 1000); Toast("Vic: \"Wrong one. Check the photo. Every extra body costs you.\"", true); }
            }
            // Someone always calls it in. A suppressor buys you time.
            if (respondAt < 0 && copsAt < 0) respondAt = Time.time + (Save.suppressor ? 45 : 28);
            if (Save.wanted > 0 && civDown % 3 == 0) Save.wanted = Mathf.Min(5, Save.wanted + 1);
        }

        void Dust(Vector3 at)
        {
            var go = new GameObject("Dust");
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.3f; main.loop = false; main.startLifetime = 0.8f; main.startSpeed = 1.6f; main.startSize = 0.35f;
            main.startColor = new Color(0.78f, 0.72f, 0.62f, 0.8f); main.gravityModifier = -0.05f;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, 12) });
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Hemisphere; shape.radius = 0.1f;
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, alphaKeys = new[] { new GradientAlphaKey(0.8f, 0), new GradientAlphaKey(0, 1) } });
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            ps.Play();
            Destroy(go, 1.5f);
        }

        // ---------- The police come for the roof ----------

        void RoofPoliceTick()
        {
            if (respondAt > 0 && Time.time >= respondAt)
            {
                respondAt = -1;
                copsAt = Time.time;
                Save.wanted = Mathf.Max(Save.wanted, 2);
                lostFor = 0;
                // Cruisers pull up and officers spread out round the bottom of your ladder.
                int n = 0;
                for (int tries = 0; tries < 30 && n < 3; tries++)
                {
                    var spot = perch.Stand + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(9f, 16f);
                    if (!Town.Walkable(spot)) continue;
                    SpawnFoe(1, spot, 0, 75, false);
                    n++;
                }
                Sfx("ui_error_004", 0.5f);
                Toast(perch.Window ? "Police pulling up outside the building! Pack up and get away from the window, or hold them off for a bit." : "Police at the bottom of the " + (perch.Id == "halden" ? "stairs" : "fire escape") + "! Climb down and run, or hold them off for a bit.", true);
            }
            if (copsAt > 0 && Time.time - copsAt > 22 && camBullet == null && camHoldUntil < 0)
            {
                copsAt = -1;
                LeaveNest(true);
            }
        }

        // ---------- Contracts from Vic ----------

        // A hit: who they are, what they look like, and their photo.
        static readonly string[] TopNames = { "white", "charcoal", "blue", "red", "green", "yellow", "purple", "pink", "teal", "tan", "dark teal", "grey" };
        static readonly string[] BottomNames = { "navy", "black", "brown", "blue", "khaki", "maroon", "dark green", "white" };
        static readonly (string hex, string name)[] CapColors = { ("#E2231A", "red"), ("#2D6CDF", "blue"), ("#F2C14E", "yellow"), ("#1E1E24", "black"), ("#F2F0EA", "white"), ("#5BAA6E", "green") };
        static readonly string[] HitNames = { "Dez Moreno", "Victor Hale", "Nina Park", "Calvin Rook", "Marla Quinn", "Teddy Vance", "Rosa Delgado", "Sam Whitlock", "Lena Brandt", "Omar Fitch" };
        string hitDesc = "", hitName = "";
        int hitCap, hitTop, hitBottom; string hitModel; bool hitBag;
        RenderTexture hitPhoto;
        RectTransform hitCard; RawImage hitPhotoImg; Text hitCardText;

        void TakeContract()
        {
            if (contract != null) return;
            if (trainLane == null && Save.dealOn && Time.time >= contractCool && TrainContract(Eye)) return;      // somebody on the next train (LifeEuroJobs.cs)
            if (!Save.dealOn) { Toast("Vic doesn't know you yet. Get his number in the Hustles app.", true); return; }
            if (Time.time < contractCool) { Toast("Vic: \"Give it a minute. I'll text you the next one.\""); return; }
            var eye = Eye;
            // A lane far enough out to need the glass.
            var far = lanes.FindAll(l => ((l.a + l.b) / 2 - eye).magnitude > 45);
            if (far.Count == 0) far = lanes;
            if (far.Count == 0) { Toast("Vic: \"Nobody worth it out there right now. Try again soon.\""); return; }
            var lane = trainLane ?? far[Random.Range(0, far.Count)];

            // Who they are.
            var body = Avatar.Bodies[Random.Range(0, Avatar.Bodies.Length)];
            hitModel = body.model; hitTop = Random.Range(0, 12); hitBottom = Random.Range(0, 8);
            hitCap = Random.value < 0.75f ? Random.Range(0, CapColors.Length) : -1;
            hitBag = Random.value < 0.5f;
            int skin = Random.Range(0, 6), hair = Random.Range(0, 8);
            hitName = HitNames[Random.Range(0, HitNames.Length)];
            bool woman = hitModel.Contains("Female");
            string who = body.label == "Sharp" ? (woman ? "woman in a suit" : "man in a suit") : (woman ? "woman" : "man");
            hitDesc = who.Substring(0, 1).ToUpper() + who.Substring(1) + ", " + TopNames[hitTop] + " top, " + BottomNames[hitBottom] + " pants"
                + (hitCap >= 0 ? ", " + CapColors[hitCap].name + " cap" : ", no hat") + (hitBag ? ", carrying a briefcase" : "") + ".";

            var w = SpawnDressed(lane, hitModel, skin, hair, hitTop, hitBottom, hitCap, hitBag);
            w.Mark = true;
            contract = w;
            // Lookalikes: same cap or same top, one thing different.
            int fakes = Random.Range(2, 4);
            for (int i = 0; i < fakes; i++)
            {
                var l2 = lanes[Random.Range(0, lanes.Count)];
                var m2 = Random.value < 0.5f ? hitModel : Avatar.Bodies[Random.Range(0, Avatar.Bodies.Length)].model;
                int t2 = Random.value < 0.6f ? hitTop : Random.Range(0, 12), b2 = Random.value < 0.5f ? hitBottom : Random.Range(0, 8);
                int c2 = Random.value < 0.7f ? hitCap : Random.Range(-1, CapColors.Length);
                bool g2 = Random.value < 0.5f ? hitBag : !hitBag;
                if (m2 == hitModel && t2 == hitTop && b2 == hitBottom && c2 == hitCap && g2 == hitBag) g2 = !g2;   // never a perfect double
                SpawnDressed(l2, m2, Random.Range(0, 6), Random.Range(0, 8), t2, b2, c2, g2);
            }
            TakePhoto(hitModel, skin, hair, hitTop, hitBottom, hitCap, hitBag);

            float dist = (w.Pos - eye).magnitude;
            contractPay = Mathf.RoundToInt((10000 + dist * 20) / 500f) * 500;
            contractUntil = Time.time + 240;
            Sfx("ui_confirmation_002", 0.5f);
            if (trainLane != null) { w.S = trainLaneA ? 0 : w.Len; w.Dir = trainLaneA ? 1 : -1; w.Body.transform.position = trainLaneA ? lane.a : lane.b; w.Speed = Mathf.Clamp(w.Len / 80, 0.7f, 1.5f); contractPay = contractPay * 8 / 5; contractUntil = Time.time + 90; ZoneStart(); Toast("Vic: \"Doors are open. That's " + hitName + ", and a few who look the part. Ninety seconds.\""); return; }
            ZoneStart();
            Toast("Vic: \"" + hitName + ". Somewhere around " + lane.street + ", I marked the area in red. Photo's on your screen. You've got four minutes.\"");
        }

        Walker SpawnDressed((Vector3 a, Vector3 b, string street) lane, string model, int skin, int hair, int top, int bottom, int cap, bool bag)
        {
            var a = Avatar.Spawn(Town.transform, model, skin, hair, top, bottom, "Pedestrian");
            var w = new Walker { Body = a, A = lane.a, B = lane.b, Street = lane.street, Speed = Random.Range(1.0f, 1.4f), Dir = Random.value < 0.5f ? 1 : -1 };
            w.S = Random.Range(0, w.Len);
            a.Play("walk", false, true);
            a.transform.position = WalkerAt(w);
            a.transform.rotation = Quaternion.LookRotation(w.Along * w.Dir + Vector3.forward * 1e-4f);
            if (cap >= 0) w.Cap = MakeCap(a, CapColors[cap].hex);
            if (bag) MakeBag(a);
            crowd.Add(w);
            return w;
        }

        GameObject MakeCap(Avatar a, string hex)
        {
            var m = Shapes.Mat(Shapes.Hex(hex), 0.4f);
            var cap = Shapes.Cylinder(a.transform, new Vector3(0, 1.82f, 0), new Vector3(0.215f, 0.045f, 0.25f), m, "Cap");
            Shapes.Box(cap.transform, new Vector3(0, -0.2f, 0.55f), new Vector3(0.9f, 0.3f, 0.6f), m, "Brim");
            cap.AddComponent<CapFollow>().Body = a;
            return cap;
        }

        static void MakeBag(Avatar a)
        {
            var parent = a.Hand != null ? a.Hand : a.transform;
            var bag = Shapes.Box(parent, Vector3.zero, new Vector3(0.42f, 0.3f, 0.1f), Shapes.Mat(Shapes.Hex("#3A2A1E"), 0.5f), "Briefcase");
            bag.transform.position = parent.position + Vector3.down * 0.18f;
            bag.transform.rotation = Quaternion.Euler(0, a.transform.eulerAngles.y + 90, 0);
            var lossy = bag.transform.lossyScale;
            if (parent != a.transform && lossy.x > 0) { var ls = bag.transform.localScale; bag.transform.localScale = new Vector3(ls.x * 0.42f / lossy.x, ls.y * 0.3f / lossy.y, ls.z * 0.1f / lossy.z); }
        }

        /// The target's photo: a stand-in posed in a little studio far off the map, shot once.
        void TakePhoto(string model, int skin, int hair, int top, int bottom, int cap, bool bag)
        {
            var studio = new Vector3(-3000, 0, -3000);
            var root = new GameObject("Photo studio");
            root.transform.position = studio;
            var a = Avatar.Spawn(root.transform, model, skin, hair, top, bottom, "Photo");
            a.transform.position = studio;
            a.transform.rotation = Quaternion.Euler(0, 200, 0);
            a.Play("idle", true, true);
            if (cap >= 0) { var c = MakeCap(a, CapColors[cap].hex); c.transform.SetParent(root.transform, true); c.GetComponent<CapFollow>().enabled = true; }
            if (bag) MakeBag(a);
            Shapes.Box(root.transform, studio + new Vector3(0, 1.3f, 1.6f), new Vector3(4, 3, 0.1f), Shapes.Mat(Shapes.Hex("#8A93A3"), 0.1f), "Backdrop");
            var lightGo = new GameObject("Photo light"); lightGo.transform.SetParent(root.transform, false);
            var lt = lightGo.AddComponent<Light>(); lt.type = LightType.Point; lt.range = 8; lt.intensity = 2.2f;
            lightGo.transform.position = studio + new Vector3(0.8f, 2.2f, -2.2f);
            var camGo = new GameObject("Photo camera"); camGo.transform.SetParent(root.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Shapes.Hex("#8A93A3");
            cam.fieldOfView = 26; cam.nearClipPlane = 0.1f; cam.farClipPlane = 20;
            camGo.transform.position = studio + new Vector3(0, 1.25f, -4.6f);
            camGo.transform.LookAt(studio + new Vector3(0, 1.0f, 0));
            if (hitPhoto == null) hitPhoto = new RenderTexture(240, 300, 16);
            cam.targetTexture = hitPhoto;
            // The pose and the cap need a frame to settle; render on the next one.
            StartCoroutine(Snap(cam, root));
        }

        System.Collections.IEnumerator Snap(Camera cam, GameObject root)
        {
            // Let the camera render on its own for a few frames (URP), then put the studio away.
            yield return null;
            if (cam != null) { cam.depth = -20; cam.enabled = true; }
            for (int i = 0; i < 4; i++) yield return new WaitForEndOfFrame();
            if (cam != null) { cam.enabled = false; cam.targetTexture = null; }
            if (root != null) Destroy(root);
        }

        void ContractTick()
        {
            ZoneTick(); TrainMarkTick();
            if (contract == null) return;
            if (contract.Body == null || contract.State == 5) { ContractFailed("They slipped away."); return; }
            if (Time.time > contractUntil) ContractFailed("Too slow. The client walked.");
        }

        void ContractFailed(string why)
        {
            if (contract == null) return;
            contract.Mark = false;
            contract = null; contractUntil = -1; contractCool = Time.time + 20;
            Sfx("ui_error_004", 0.5f);
            Toast("Vic: \"" + why + " Contract's off.\"", true);
        }

        // ---------- The scope on screen ----------

        void BuildScopeUi()
        {
            lensClean = LensTexture(false);
            lensDirty = LensTexture(true);
            scopeUi = Ui.Rect("Scope", Hud.Root);
            Ui.Stretch(scopeUi);

            nvTint = Ui.Panel("Night vision", scopeUi, new Color(0.25f, 1f, 0.35f, 0.32f));
            nvTint.sprite = null; nvTint.raycastTarget = false;
            Ui.Stretch(nvTint.rectTransform);

            // The lens: the picture through a black ring, with black bars either side.
            var lensRt = Ui.Rect("Lens", scopeUi);
            lens = lensRt.gameObject.AddComponent<RawImage>();
            lens.raycastTarget = false;
            lensRt.anchorMin = lensRt.anchorMax = new Vector2(0.5f, 0.5f);
            blackL = Ui.Panel("Left", scopeUi, Color.black); blackL.sprite = null; blackL.raycastTarget = false;
            blackR = Ui.Panel("Right", scopeUi, Color.black); blackR.sprite = null; blackR.raycastTarget = false;

            // The scopeReticle, built from thin bars so the mil marks stay true at every zoom.
            scopeReticle = Ui.Rect("Reticle", scopeUi);
            scopeReticle.anchorMin = scopeReticle.anchorMax = new Vector2(0.5f, 0.5f);
            scopeReticle.sizeDelta = Vector2.zero;
            lineH = Bar(scopeReticle, Color.black); lineV = Bar(scopeReticle, Color.black);
            for (int i = 0; i < 4; i++) posts.Add(Bar(scopeReticle, Color.black));
            for (int i = 0; i < 40; i++)
            {
                var d = Ui.Panel("Mil", scopeReticle, Color.black, true);
                d.raycastTarget = false;
                milDots.Add(d);
            }
            centerDot = Ui.Panel("Center", scopeReticle, Shapes.Hex("#FF2A1F"), true); centerDot.raycastTarget = false;
            centerDot.rectTransform.sizeDelta = new Vector2(7, 7);
            dropDot = Ui.Panel("Drop", scopeReticle, Shapes.Hex("#FFB020"), true); dropDot.raycastTarget = false;
            dropDot.rectTransform.sizeDelta = new Vector2(9, 9);

            // The wide view: a small center mark and a marker over each person on the street.
            wideDot = Ui.Panel("Wide mark", scopeUi, new Color(1, 1, 1, 0.85f), true);
            wideDot.raycastTarget = false;
            Ui.Place(wideDot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10));
            for (int i = 0; i < 28; i++)
            {
                var m = Ui.Panel("Person mark", scopeUi, new Color(1, 1, 1, 0.75f), true);
                m.raycastTarget = false;
                m.rectTransform.anchorMin = m.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                m.rectTransform.sizeDelta = new Vector2(12, 12);
                m.gameObject.SetActive(false);
                markers.Add(m);
            }
            // Through the glass: corner brackets around whoever is nearest the crosshair.
            for (int i = 0; i < 8; i++) { var b = Bar(scopeUi, new Color(1, 1, 1, 0.8f)); b.gameObject.SetActive(false); brackets.Add(b); }
            tagText = Ui.Label("Tag", scopeUi, "", 18, Color.white, true);
            tagText.raycastTarget = false;
            Ui.Shadow(tagText, 0.8f, 2);
            tagText.rectTransform.anchorMin = tagText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            tagText.rectTransform.sizeDelta = new Vector2(260, 28);

            flash = Ui.Panel("Flash", scopeUi, new Color(1, 0.95f, 0.85f, 0));
            flash.sprite = null; flash.raycastTarget = false;
            Ui.Stretch(flash.rectTransform);

            // Readouts and buttons, inside the phone's safe area.
            scopeSafe = Hud.SafeArea(scopeUi);
            topText = Ui.Label("Top", scopeSafe, "", 24, Color.white, true);
            Ui.Shadow(topText, 0.7f, 2);
            Ui.Place(topText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(900, 70));
            hitText = Ui.Label("Hit", scopeSafe, "", 34, Hud.Gold, true);
            Ui.Shadow(hitText, 0.8f, 3);
            Ui.Place(hitText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(900, 50));
            zoomText = Ui.Label("Zoom", scopeSafe, "", 24, Color.white, true, TextAnchor.LowerLeft);
            Ui.Place(zoomText.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 92), new Vector2(380, 34));
            rangeText2 = Ui.Label("Range", scopeSafe, "", 24, Shapes.Hex("#FF8A80"), true, TextAnchor.LowerLeft);
            Ui.Place(rangeText2.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 58), new Vector2(380, 34));
            windText = Ui.Label("Wind", scopeSafe, "", 22, Hud.Muted, true, TextAnchor.LowerLeft);
            Ui.Place(windText.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 24), new Vector2(380, 34));
            recordText = Ui.Label("Record", scopeSafe, "", 18, Hud.Muted, true, TextAnchor.UpperLeft);
            Ui.Place(recordText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -140), new Vector2(320, 80));

            Hud.RoundButton(scopeSafe, "door", Hud.Glass, Color.white, 92, () => LeaveNest(false), out var down);
            down.type = Image.Type.Simple; Ui.Place(down.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -18), new Vector2(92, 92)); Hud.AddCaption(down.transform, "Leave");

            // The same spots as in a gunfight: Fire big in the corner, the scope where Aim is, breath where Crouch is.
            var fire = Hud.RoundButton(scopeSafe, "crosshair", Shapes.Hex("#E2463A"), Color.white, 182, null, out var fireImg);
            AtCorner(fireImg, 97, 150, MainR); Hud.AddCaption(fireImg.transform, "Fire");
            fire.gameObject.AddComponent<HoldButton>().Changed = d => { if (d) SniperFire(); };
            Hud.RoundButton(scopeSafe, "aim", HudDark, Color.white, 128, () => ScopeUp(!scoped), out scopeBtn);
            AtCorner(scopeBtn, 258, 270, 64); Hud.AddCaption(scopeBtn.transform, "Scope");
            var hold = Hud.RoundButton(scopeSafe, "lungs", Shapes.Hex("#2F6BD8"), Color.white, 120, null, out var holdImg);
            AtCorner(holdImg, 300, 97, 60); Hud.AddCaption(holdImg.transform, "Hold breath");
            hold.gameObject.AddComponent<HoldButton>().Changed = d => { holding = d && Time.unscaledTime > breathOutUntil; };
            RingPart("Breath back", holdImg.transform, new Color(1, 1, 1, 0.2f), 132, 0.07f); breathRing = RingPart("Breath", holdImg.transform, Shapes.Hex("#9FD4FF"), 132, 0.07f);
            BuildZoomSlider(scopeSafe);
            Hud.RoundButton(scopeSafe, "eye", HudDark, Shapes.Hex("#7CFF8A"), 108, () => { nightVision = !nightVision; }, out nvBtn); AtCorner(nvBtn, 410, 250, 54); Hud.AddCaption(nvBtn.transform, "Night"); nvButton = nvBtn.gameObject;
            ammoText = Ui.Label("Ammo", scopeSafe, "", 24, Color.white, true, TextAnchor.MiddleRight); Ui.Shadow(ammoText, 0.7f, 2);
            Ui.Place(ammoText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -140), new Vector2(300, 34));
            Hud.RoundButton(scopeSafe, "person", Shapes.Hex("#6B5444"), Color.white, 92, TakeContract, out var con); con.type = Image.Type.Simple; contractButton = con.gameObject;
            Ui.Place(con.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -18), new Vector2(92, 92)); Hud.AddCaption(con.transform, "Vic's hit");
            Hud.RoundButton(scopeSafe, "camera", HudDark, Color.white, 92, () => { Save.bulletCamOff = !Save.bulletCamOff; }, out camBtn); camBtn.type = Image.Type.Simple; camButton = camBtn.gameObject;
            Ui.Place(camBtn.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-148, -18), new Vector2(92, 92)); Hud.AddCaption(camBtn.transform, "Bullet cam");
            // The hit card: the target's photo and what Vic told you.
            var card = Ui.Panel("Hit card", scopeSafe, new Color(0.07f, 0.08f, 0.11f, 0.86f), false, 1.2f);
            card.raycastTarget = false;
            hitCard = card.rectTransform;
            Ui.Place(hitCard, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 30), new Vector2(300, 330));
            hitPhotoImg = Ui.Rect("Photo", hitCard).gameObject.AddComponent<RawImage>();
            hitPhotoImg.raycastTarget = false;
            Ui.Place(hitPhotoImg.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(150, 188));
            hitCardText = Ui.Label("Desc", hitCard, "", 17, Color.white, false, TextAnchor.UpperLeft);
            hitCardText.raycastTarget = false;
            hitCardText.horizontalOverflow = HorizontalWrapMode.Wrap;
            hitCardText.resizeTextForBestFit = true; hitCardText.resizeTextMinSize = 12; hitCardText.resizeTextMaxSize = 17;
            Ui.Place(hitCardText.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 8), new Vector2(272, 122));
            hitCard.gameObject.SetActive(false);
            scopeUi.gameObject.SetActive(false);
        }

        Image Bar(RectTransform parent, Color c)
        {
            var i = Ui.Panel("Bar", parent, c);
            i.sprite = null; i.raycastTarget = false;
            i.rectTransform.anchorMin = i.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            return i;
        }

        static void PlaceBar(Image i, Vector2 center, Vector2 size)
        {
            i.rectTransform.anchoredPosition = center;
            i.rectTransform.sizeDelta = size;
            if (!i.gameObject.activeSelf) i.gameObject.SetActive(true);
        }

        void ScopeUiTick(bool night)
        {
            bool riding = camBullet != null || camHoldUntil > 0;
            float H = Hud.Root.rect.height, W = Hud.Root.rect.width;
            float D = H * 1.0f;
            lens.rectTransform.sizeDelta = new Vector2(D, D);
            bool glass = scoped && !riding;
            lens.gameObject.SetActive(glass);
            float side = Mathf.Max(0, (W - D) / 2 + 2);
            blackL.gameObject.SetActive(glass); blackR.gameObject.SetActive(glass);
            Ui.Place(blackL.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(side, H + 4));
            Ui.Place(blackR.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(side, H + 4));
            scopeReticle.gameObject.SetActive(glass);
            nvTint.gameObject.SetActive(nightVision && !riding);
            wideDot.gameObject.SetActive(!scoped && !riding);
            scopeBtn.color = scoped ? HudOn : HudDark; nvBtn.color = nightVision ? Shapes.Hex("#24563A") : HudDark;
            MarkPeople(!scoped && !riding, glass, H / Mathf.Max(1, Screen.height), D * 0.47f);
            var fc = flash.color; fc.a = flashA; flash.color = fc;

            // Reticle: lit red at night on the Phantom, black otherwise.
            var g = Glass;
            var ink = night && Scope >= 3 ? Shapes.Hex("#FF3B30") : nightVision ? Shapes.Hex("#0B2A0E") : night ? new Color(0.85f, 0.85f, 0.85f, 0.9f) : Color.black;
            float R = D * 0.47f;
            float thin = Scope >= 3 ? 2 : 2.5f;
            float postIn = R * (Scope >= 2 ? 0.42f : 0.2f);
            PlaceBar(lineH, Vector2.zero, new Vector2(postIn * 2, thin)); lineH.color = ink;
            PlaceBar(lineV, Vector2.zero, new Vector2(thin, postIn * 2)); lineV.color = ink;
            float postLen = R - postIn, post = Scope >= 3 ? 6 : 9;
            PlaceBar(posts[0], new Vector2(postIn + postLen / 2, 0), new Vector2(postLen, post));
            PlaceBar(posts[1], new Vector2(-postIn - postLen / 2, 0), new Vector2(postLen, post));
            PlaceBar(posts[2], new Vector2(0, postIn + postLen / 2), new Vector2(post, postLen));
            PlaceBar(posts[3], new Vector2(0, -postIn - postLen / 2), new Vector2(post, postLen));
            foreach (var p in posts) p.color = ink;
            // Mil-dots: 1 mil = 1 m at 1,000 m. Placed for the current zoom (first focal plane).
            float pxPerMil = 0.001f / (Rig.Cam.fieldOfView * Mathf.Deg2Rad) * H;
            int n = 0;
            if (g.MilDots && glass)
                for (int arm = 0; arm < 4; arm++)
                    for (int k = 1; k <= 10; k++)
                    {
                        float off = k * pxPerMil;
                        if (off > postIn - 4 || n >= milDots.Count) break;
                        var dir = arm == 0 ? Vector2.right : arm == 1 ? Vector2.left : arm == 2 ? Vector2.up : Vector2.down;
                        var dot = milDots[n++];
                        float sz = k % 5 == 0 ? 9 : 6;
                        PlaceBar(dot, dir * off, new Vector2(sz, sz));
                        dot.color = ink;
                    }
            for (int i = n; i < milDots.Count; i++) if (milDots[i].gameObject.activeSelf) milDots[i].gameObject.SetActive(false);
            centerDot.gameObject.SetActive(Scope >= 3);

            // Rangefinder and the ballistic drop dot (Phantom only).
            float range = RangeUnderCrosshair();
            dropDot.gameObject.SetActive(false);
            if (g.Ballistic && range > 0)
            {
                float mils = DropMils(range);
                if (Mathf.Abs(mils) > 0.15f) { PlaceBar(dropDot, new Vector2(0, -mils * pxPerMil), new Vector2(9, 9)); dropDot.gameObject.SetActive(true); }
            }
            rangeText2.text = g.Rangefinder ? (range > 0 ? "Range " + Mathf.RoundToInt(range) + " m" : "Range ---") : "";
            float cross = Vector3.Dot(wind, Rig.Cam.transform.right);
            windText.text = g.Wind ? "Wind " + Mathf.Abs(cross).ToString("0.0") + " m/s " + (cross > 0.2f ? "→" : cross < -0.2f ? "←" : "·") : "";
            ZoomSliderTick();
            zoomText.text = scoped ? g.Name + "   " + Zoom.ToString("0.#") + "x" + (Save.suppressor ? "   ·   suppressed" : "") : g.Name + "   ·   wide view";
            int left = Mathf.Max(0, Save.ammo[3] - inMag);
            ammoText.text = reloadAt > 0 ? "Reloading..." : Time.time < boltAt ? "Working the bolt..." : inMag + " / " + left;
            breathRing.fillAmount = breath;
            breathRing.color = Time.unscaledTime < breathOutUntil ? Hud.Coral : holding ? Hud.Mint : Shapes.Hex("#9FD4FF");
            nvButton.SetActive(g.NightVision && night && !riding);
            contractButton.SetActive(Save.dealOn && contract == null && !riding);
            camBtn.color = Save.bulletCamOff ? HudDark : HudOn;
            camButton.SetActive(!riding);
            recordText.text = "Hits " + Save.snipeHits + "  ·  Headshots " + Save.snipeHeads + "\nLongest " + Mathf.RoundToInt(Save.snipeLongest) + " m" + (Save.contractsDone > 0 ? "  ·  Contracts " + Save.contractsDone : "");

            // Top line: the contract, then the police.
            string top = "";
            if (contract != null)
            {
                int secs = Mathf.CeilToInt(Mathf.Max(0, contractUntil - Time.time));
                top = "HIT: " + hitName + "  ·  $" + contractPay.ToString("N0") + "  ·  " + secs / 60 + ":" + (secs % 60).ToString("00");
                hitPhotoImg.texture = hitPhoto;
                hitCardText.text = "<b>" + hitName + "</b>\n" + hitDesc + "\nLast seen near " + contract.Street + ". Look inside the red circle.";
            }
            hitCard.gameObject.SetActive(contract != null && !riding);
            if (respondAt > 0) top += (top.Length > 0 ? "\n" : "") + "Police on the way · " + Mathf.CeilToInt(respondAt - Time.time) + "s";
            else if (copsAt > 0) top += (top.Length > 0 ? "\n" : "") + "POLICE AT YOUR LADDER · " + Mathf.CeilToInt(Mathf.Max(0, 22 - (Time.time - copsAt))) + "s";
            topText.text = top;
            topText.color = copsAt > 0 || respondAt > 0 && respondAt - Time.time < 10 ? Hud.Coral : Color.white;
            if (Time.unscaledTime > hitShowUntil) hitText.text = "";
        }

        /// Wide view: a small mark over every head you can see. Scope: brackets around the person
        /// nearest the crosshair, with how far away they are.
        void MarkPeople(bool wide, bool glass, float scale, float lensR)
        {
            var cam = Rig.Cam;
            float hw = Screen.width / 2f, hh = Screen.height / 2f;
            int n = 0;
            Walker near = null; float nearD = lensR * 0.55f;
            Vector2 nearFeet = Vector2.zero, nearHead = Vector2.zero;
            foreach (var w in crowd)
            {
                if (w.Body == null || w.State == 5) continue;
                var head = cam.WorldToScreenPoint(HeadPos(w.Body) + Vector3.up * 0.25f);
                var feet = cam.WorldToScreenPoint(w.Pos);
                if (head.z <= 0) continue;
                var h = new Vector2((head.x - hw) * scale, (head.y - hh) * scale);
                var f = new Vector2((feet.x - hw) * scale, (feet.y - hh) * scale);
                if (wide && n < markers.Count && Mathf.Abs(h.x) < hw * scale && Mathf.Abs(h.y) < hh * scale)
                {
                    var m = markers[n++];
                    m.rectTransform.anchoredPosition = h + new Vector2(0, 10);
                    m.color = w.State == 3 ? new Color(1, 0.82f, 0.3f, 0.8f) : w.State == 2 ? new Color(1, 0.45f, 0.4f, 0.85f) : new Color(1, 1, 1, 0.75f);
                    if (!m.gameObject.activeSelf) m.gameObject.SetActive(true);
                }
                if (glass && w.State != 3)
                {
                    var mid = (h + f) / 2;
                    float d = mid.magnitude;
                    if (d < nearD) { nearD = d; near = w; nearFeet = f; nearHead = h; }
                }
            }
            for (int i = n; i < markers.Count; i++) if (markers[i].gameObject.activeSelf) markers[i].gameObject.SetActive(false);

            bool show = near != null && (nearHead.y - nearFeet.y) > 14;
            foreach (var b in brackets) if (b.gameObject.activeSelf != show) b.gameObject.SetActive(show);
            tagText.gameObject.SetActive(show);
            if (!show) return;
            float tall = nearHead.y - nearFeet.y, wid = tall * 0.45f, arm = Mathf.Clamp(tall * 0.18f, 8, 40), th = 2.5f;
            var c = (nearHead + nearFeet) / 2;
            float x0 = c.x - wid / 2, x1 = c.x + wid / 2, y0 = nearFeet.y - 4, y1 = nearHead.y + 2;
            var corners = new[] { new Vector2(x0, y1), new Vector2(x1, y1), new Vector2(x0, y0), new Vector2(x1, y0) };
            for (int i = 0; i < 4; i++)
            {
                var p = corners[i];
                float sx = i % 2 == 0 ? 1 : -1, sy = i < 2 ? -1 : 1;
                PlaceBar(brackets[i * 2], p + new Vector2(sx * arm / 2, 0), new Vector2(arm, th));
                PlaceBar(brackets[i * 2 + 1], p + new Vector2(0, sy * arm / 2), new Vector2(th, arm));
            }
            float dist = (near.Pos - Eye).magnitude;
            string what = near.State == 2 ? "running" : near.State == 1 ? "standing" : "walking";
            tagText.text = what + " · " + Mathf.RoundToInt(dist) + " m";
            tagText.rectTransform.anchoredPosition = new Vector2(c.x, y1 + 18);
        }

        void ShowHit(string text, Color color)
        {
            hitText.text = text;
            hitText.color = color;
            hitShowUntil = Time.unscaledTime + 2.4f;
        }

        /// Distance to whatever is under the crosshair: a person, a building, the ground.
        float zeroNow = ZeroRange; internal string gunStopped = "";
        float NearZero() { float r = RangeUnderCrosshair(); return r > 0 ? Mathf.Clamp(r, 5, ZeroRange) : ZeroRange; }

        float RangeUnderCrosshair()
        {
            var cam = Rig.Cam.transform;
            var a = cam.position; var b = a + cam.forward * 700;
            float best = -1;
            foreach (var w in crowd)
            {
                if (w.Body == null || w.State == 5) continue;
                if (PersonHit(w.Body, a, b, out float t, out _)) { float d = t * 700; if (best < 0 || d < best) best = d; }
            }
            foreach (var f in foes) if (f.Alive && PersonHit(f.Body, a, b, out float tf, out _)) { float d = tf * 700; if (best < 0 || d < best) best = d; }
            foreach (var r in nestRoofs)
            {
                if (perch != null && r.foot == perch.Own)
                {
                    if (SegBox(a, b, new Vector3(r.foot.xMin, 0, r.foot.yMin), new Vector3(r.foot.xMax, perch.Roof.y - 0.05f, r.foot.yMax), out float to)) { float d = to * 700; if (best < 0 || d < best) best = d; }
                    continue;
                }
                if (SegBox(a, b, new Vector3(r.foot.xMin, r.floor, r.foot.yMin), new Vector3(r.foot.xMax, r.top, r.foot.yMax), out float t)) { float d = t * 700; if (best < 0 || d < best) best = d; }
            }
            if (cam.forward.y < -0.001f)
            {
                float d = (a.y - nestGround) / -cam.forward.y;
                if (best < 0 || d < best) best = d;
            }
            return best;
        }

        /// How far below the crosshair (in mils) the bullet will land at this range, from the zero.
        float DropMils(float range)
        {
            // Small-angle flight time along the line of sight; gravity acts across it by the cosine of the angle.
            float tFlight = range / MuzzleSpeed;
            float zero = Gravity * Mathf.Min(range, ZeroRange) / (MuzzleSpeed * MuzzleSpeed) / 2;   // radians up
            float cosA = Mathf.Cos(Mathf.Abs(aimPitch) * Mathf.Deg2Rad);
            float drop = 0.5f * Gravity * tFlight * tFlight * cosA - zero * range;
            return drop / range * 1000f;
        }

        static Texture2D LensTexture(bool dirty)
        {
            const int S = 512;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[S * S];
            var rng = new System.Random(dirty ? 7 : 3);
            var smudges = new List<(Vector2 c, float r)>();
            if (dirty) for (int i = 0; i < 9; i++) smudges.Add((new Vector2((float)rng.NextDouble() * 0.8f + 0.1f, (float)rng.NextDouble() * 0.8f + 0.1f), 0.04f + (float)rng.NextDouble() * 0.08f));
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S, v = (y + 0.5f) / S;
                    float r = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2;   // 0 center, 1 edge
                    float a;
                    if (r >= 0.94f) a = 1;
                    else if (r >= 0.86f) a = Mathf.SmoothStep(0, 1, (r - 0.86f) / 0.08f);
                    else a = Mathf.Pow(Mathf.Clamp01((r - 0.55f) / 0.31f), 2.2f) * 0.45f;   // a soft vignette inside the glass
                    float grime = 0;
                    if (dirty)
                    {
                        foreach (var s in smudges) grime += Mathf.Clamp01(1 - (new Vector2(u, v) - s.c).magnitude / s.r) * 0.14f;
                        if (((x * 7 + y * 3) % 97 == 0) && r < 0.86f) grime += 0.25f;   // fine scratches
                        grime = Mathf.Min(grime, 0.3f);
                    }
                    byte g = (byte)(grime > 0 && a < 1 ? 70 : 0);
                    px[y * S + x] = new Color32(g, g, (byte)(g * 0.85f), (byte)(Mathf.Clamp01(Mathf.Max(a, grime)) * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }

    /// A bar you press and slide along: reports where the finger is, in the bar's own points from its bottom left.
    public class SlideBar : MonoBehaviour, IPointerDownHandler, IDragHandler, IInitializePotentialDragHandler
    {
        public System.Action<Vector2> Moved;
        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public void OnPointerDown(PointerEventData e) => Report(e);
        public void OnDrag(PointerEventData e) => Report(e);
        void Report(PointerEventData e)
        {
            var r = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(r, e.position, e.pressEventCamera, out var p)) Moved?.Invoke(p - r.rect.min);
        }
    }
}
