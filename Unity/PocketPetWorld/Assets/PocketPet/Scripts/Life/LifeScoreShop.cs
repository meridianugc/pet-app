using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Halcyon & Sons while you're near it: the jewels, the glass, the people, the guard on his round and the cameras.
    /// Everything here exists only within sixty metres, and comes in one piece a frame.
    public partial class Life
    {
        class GlassCase { public Vector3 At; public float Yaw; public int Kind, Worth, Hits; public GameObject Pane, Goods, Mess; public bool Broken, Empty; public Bounds Box; public Vector3 Front; }
        class JewelPerson { public Avatar Body; public string Role; public Vector3 Home; public float Yaw, Pause; public int Leg; }

        readonly List<GlassCase> cases = new List<GlassCase>(); readonly List<JewelPerson> jewelFolk = new List<JewelPerson>(); readonly List<Transform> jewelCams = new List<Transform>();
        static readonly GameObject[] jewelMold = new GameObject[8]; static Transform jewelMolds;
        GameObject jewelStock; int jewelStep; bool jewelNightSet; float jewelShut; Light guardTorch; JewelPerson jewelGuard, jewelClerk, jewelBoss; float shopWait;

        /// Ten in the morning to seven at night.
        bool JewelOpen => (Save.day - Score(0).doneDay > 1 || Score(0).doneDay > Save.day) && Save.minute >= 10 * 60 && Save.minute < 19 * 60;
        bool InJewel(Vector3 p) => p.y < Town.JewelTop && Town.JewelHall.Contains(new Vector2(p.x, p.z));
        /// Seven days after you hit it, everything is back in the cases.
        bool JewelStocked => Save.day - Score(0).doneDay >= 7 || Score(0).doneDay > Save.day;

        /// The guard's round, day and night. It keeps to the aisles.
        static readonly Vector3[] GuardDay = { Town.JewelGuard, Town.Jewel(17.4f, 0, 1.7f), Town.Jewel(17.4f, 0, 7.95f), Town.Jewel(13.4f, 0, 7.95f), Town.Jewel(4.6f, 0, 7.95f), Town.Jewel(4.6f, 0, 1.7f) };
        static readonly Vector3[] GuardNight = { Town.Jewel(14.6f, 0, 13.4f), Town.Jewel(14.6f, 0, 7.95f), Town.Jewel(17.4f, 0, 7.95f), Town.Jewel(17.4f, 0, 1.7f), Town.Jewel(4.6f, 0, 1.7f), Town.Jewel(4.6f, 0, 7.95f), Town.Jewel(14.6f, 0, 7.95f), Town.Jewel(14.6f, 0, 13.4f), Town.Jewel(18.6f, 0, 14.2f) };

        static GameObject JewelPiece(int n)
        {
            if (jewelMold[n] != null) return jewelMold[n];
            if (jewelMolds == null) { jewelMolds = new GameObject("Jewel molds").transform; jewelMolds.gameObject.SetActive(false); }
            return jewelMold[n] = n < 5 ? Town.JewelGoods(jewelMolds, n) : n == 5 ? Town.JewelGlass(jewelMolds) : n == 6 ? Town.JewelBell(jewelMolds) : Town.JewelMess(jewelMolds);
        }

        void JewelTick()
        {
            if (Town == null || Town.JewelRoot == null) return;
            var at = MePos; var H = Town.JewelHall; float far = Abroad.Here != null || Inside || Underground ? 9999 : Mathf.Max(Mathf.Abs(at.x - H.center.x) - H.width / 2, Mathf.Abs(at.z - H.center.y) - H.height / 2);
            void See(Component t, bool on) { if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
            See(Town.JewelRoot, far < 260); See(Town.JewelInside, far < 70);
            bool night = ScoreOn && jewelStock != null ? jewelNightSet : !JewelOpen;
            if (jewelStock != null && (far > 90 || jewelNightSet != night && far > 25 && !ScoreOn)) ClearJewels();
            if (far > 60) return;
            if (jewelStock == null) { jewelStock = new GameObject("Halcyon stock"); jewelStock.transform.SetParent(Town.JewelInside, false); jewelStep = 0; jewelNightSet = night; }
            if (jewelStep < 26) { if (Time.frameCount % 2 == 0) StockJewels(jewelStep++, night); }
            JewelDoors();
            // The front is shuttered at night, and when somebody has hit the button. The alley door opens with the lock.
            bool shut = ScoreOn ? scoreShut : night; jewelShut = Mathf.MoveTowards(jewelShut, shut ? 1 : 0, Time.deltaTime * (ScoreOn ? 0.55f : 9)); See(Town.JewelShutter, jewelShut > 0.02f);
            Town.JewelShutter.localPosition = new Vector3(0, 2.75f * (1 - jewelShut), 0);
            float swing = Mathf.MoveTowardsAngle(Town.JewelBackDoor.localEulerAngles.y, JewelBackOpen ? 96 : 0, Time.deltaTime * 190); Town.JewelBackDoor.localRotation = Quaternion.Euler(0, swing, 0);
            bool lit = !night || far < 30; for (int i = 0; i < Town.JewelLights.Count; i++) { var l = Town.JewelLights[i]; bool on = far < 34 && (i == 3 ? darkness > 0.3f : lit); if (l.enabled != on) l.enabled = on; if (i < 3) l.intensity = night ? 0.22f : 1.5f; }
            float inside = Mathf.Clamp01(1 - far / 5) * (night ? 0.2f : 0.6f);
            if (inside > 0.01f)
            {
                RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, Shapes.Hex("#CDBEA2"), inside); RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, Shapes.Hex("#A89A82"), inside); RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, Shapes.Hex("#77695A"), inside);
            }
            See(Town.JewelRoof, Rig.Cam.transform.position.y < Town.JewelTop - 0.05f || !H.Contains(new Vector2(Rig.Focus.x, Rig.Focus.z)));
            for (int i = 0; i < jewelCams.Count; i++) if (jewelCams[i] != null) { var e = Town.JewelEyes[i]; jewelCams[i].rotation = Quaternion.LookRotation(e.look - e.at) * Quaternion.Euler(0, scoreEyes > 0 ? 38 : Mathf.Sin(Time.time * 0.5f + i * 1.7f) * 30, 0); }
            if (jewelStep >= 26 && !ScoreOn) { GuardWalk(Time.deltaTime, night ? GuardNight : GuardDay, night ? 1.25f : 1.0f); if (!night) ShopFolk(at); }
        }

        /// Whether the alley door stands open right now.
        bool JewelBackOpen => scoreBackOpen;
        /// Closed doors are solid; open ones aren't.
        bool jewelSolidFront, jewelSolidBack;
        void JewelDoors()
        {
            void Solid(ref bool now, bool want, Rect r) { if (now == want) return; now = want; if (want) Town.Solids.Add(r); else Town.Solids.Remove(r); }
            Solid(ref jewelSolidFront, jewelShut > 0.55f, new Rect(Town.JewelX + Town.JewelDoorX - Town.JewelDoorHalf - 0.1f, Town.JewelZ + 0.1f, Town.JewelDoorHalf * 2 + 0.2f, 0.6f));
            Solid(ref jewelSolidBack, !JewelBackOpen, new Rect(Town.JewelX + Town.JewelBackX - Town.JewelBackHalf - 0.1f, Town.JewelZ + Town.JewelD - 0.5f, Town.JewelBackHalf * 2 + 0.2f, 0.6f));
        }

        void StockJewels(int step, bool night)
        {
            var root = jewelStock.transform; bool full = JewelStocked;
            if (step < 14)
            {
                bool star = step == 13; var c = new GlassCase(); cases.Add(c);
                if (star) { c.At = Town.JewelStar; c.Yaw = 0; c.Kind = 4; c.Worth = 62000 + 4000 * Mathf.Min(5, Score(0).times); c.Hits = 4; c.Front = c.At + new Vector3(0, 0, -1.5f); }
                else { var (x, z, yaw, kind) = Town.JewelCases[step]; c.At = Town.Jewel(x, 0, z); c.Yaw = yaw; c.Kind = kind; c.Worth = Mathf.RoundToInt((new[] { 7200, 6400, 5800, 4600 }[kind] + (step * 7919 + Save.day * 131) % 1900) * (1 + 0.12f * Mathf.Min(5, Score(0).times))); c.Hits = 1; }
                var turn = Quaternion.Euler(0, c.Yaw, 0); c.Box = new Bounds(c.At + Vector3.up * (star ? 1.28f : 1.05f), star ? new Vector3(0.6f, 0.6f, 0.6f) : Mathf.Abs(c.Yaw) > 1 ? new Vector3(0.64f, 0.34f, 1.9f) : new Vector3(1.9f, 0.34f, 0.64f));
                c.Pane = Instantiate(JewelPiece(star ? 6 : 5), root, false); c.Pane.transform.SetPositionAndRotation(c.At, turn);
                if (full) { c.Goods = Instantiate(JewelPiece(c.Kind), root, false); c.Goods.transform.SetPositionAndRotation(c.At, turn); } else c.Empty = true;
                return;
            }
            if (step < 18) { var e = Town.JewelEyes[step - 14]; var cam = new GameObject("Shop camera").transform; cam.SetParent(root, false); cam.position = e.at; var k = new Kit { Chart = true }; var white = Shapes.Mat(Shapes.Hex("#E3E6E9"), 0.4f); var black = Shapes.Mat(Shapes.Hex("#101216"), 0.6f); k.Box(white, new Vector3(0, 0, 0.02f), new Vector3(0.1f, 0.09f, 0.26f)); k.Tube(black, new Vector3(0, 0, 0.14f), new Vector3(0, 0, 0.19f), 0.036f, 14); k.Dome(Shapes.Glow(Shapes.Hex("#E5484D")), new Vector3(0.034f, 0.045f, 0.1f), 0.007f, 0.007f, 6, 2); k.Tube(black, new Vector3(0, 0.04f, -0.06f), new Vector3(0, 0.16f, -0.12f), 0.014f, 8); k.Build(cam, "Camera", false, true); jewelCams.Add(cam); return; }
            JewelPerson Add(string role, string model, int skin, int hair, int top, int bottom, Vector3 where, float yaw, string name)
            {
                var a = Avatar.Spawn(root, model, skin, hair, top, bottom, name); a.transform.SetPositionAndRotation(where, Quaternion.Euler(0, yaw, 0)); a.Play("idle", false, true); var p = new JewelPerson { Body = a, Role = role, Home = where, Yaw = yaw, Pause = 3 + jewelFolk.Count * 2 }; jewelFolk.Add(p); return p;
            }
            if (step == 18)
            {
                jewelGuard = Add("guard", "Casual_Bald", 3, 0, 1, 1, night ? GuardNight[0] : GuardDay[0], 200, "Earl"); if (!night) MeetThing(jewelGuard.Body, "Earl", new Act { Name = "Say hello", Minutes = 1, Anim = "idle", OnDone = l => l.NpcLine(l.jewelGuard?.Body, Pick3("Morning. Look all you like. With your eyes.", "Nineteen years on this door. You see everything.", "The big one's insured for more than my street."), 3.4f) });
                if (night) { guardTorch = new GameObject("Flashlight").AddComponent<Light>(); guardTorch.transform.SetParent(jewelGuard.Body.transform, false); guardTorch.transform.localPosition = new Vector3(0.24f, 1.15f, 0.35f); guardTorch.transform.localRotation = Quaternion.Euler(7, 0, 0); guardTorch.type = LightType.Spot; guardTorch.spotAngle = 44; guardTorch.range = 13; guardTorch.intensity = 5; guardTorch.color = Shapes.Hex("#FFF4DA"); guardTorch.shadows = LightShadows.None; HandsOf(jewelGuard.Body).Set(PocketPet.Gesture.Kind.HoldLeft); }
                return;
            }
            if (night) return;
            if (step == 19) { jewelClerk = Add("clerk", "Suit_Female", 2, 0, 1, 1, Town.JewelClerk, 180, "Nadia"); HandsOf(jewelClerk.Body).Set(PocketPet.Gesture.Kind.Wipe); MeetThing(jewelClerk.Body, "Nadia", new Act { Name = "Ask about the necklace", Minutes = 2, Anim = "idle", OnDone = l => l.NpcLine(l.jewelClerk?.Body, "That's the Halcyon. Forty-one carats, from the first Mr. Halcyon's honeymoon. It isn't for sale.", 5) }); }
            else if (step == 20) { jewelBoss = Add("manager", "Suit_Male", 0, 6, 1, 1, Town.JewelBoss, 200, "Mr. Halcyon"); HandsOf(jewelBoss.Body).Set(PocketPet.Gesture.Kind.Clipboard); MeetThing(jewelBoss.Body, "Mr. Halcyon", new Act { Name = "Talk", Minutes = 1, Anim = "idle", OnDone = l => l.NpcLine(l.jewelBoss?.Body, "My grandfather opened these doors in 1921. We have never been robbed. Not once.", 4.5f) }); }
            else if (step < 24)
            {
                int i = step - 21; var spots = new[] { (Town.Jewel(3.5f, 0, 5.3f), 270f), (Town.Jewel(18.5f, 0, 2.9f), 90f), (Town.Jewel(9.0f, 0, 7.95f), 0f) }; var body = Avatar.Bodies[(i * 5 + Save.day) % Avatar.Bodies.Length];
                Add("customer", body.model, (i * 2 + Save.day) % 6, (i * 3 + 1) % 7, (i * 4 + Save.day) % 9, i % 5, spots[i].Item1, spots[i].Item2, "Customer");
            }
        }

        static string Pick3(params string[] l) => l[UnityEngine.Random.Range(0, l.Length)];

        void ClearJewels()
        {
            cases.Clear(); jewelFolk.Clear(); jewelCams.Clear(); jewelGuard = jewelClerk = jewelBoss = null; guardTorch = null; if (jewelStock != null) Destroy(jewelStock); jewelStock = null; jewelStep = 0;
        }

        /// He walks his round, stops, looks about, and walks on.
        void GuardWalk(float dt, Vector3[] way, float pace, JewelPerson who = null)
        {
            var g = who ?? jewelGuard; if (g == null || g.Body == null || g.Body.Limp || Scared.On(g.Body)) return; var t = g.Body.transform; var me = You.transform.position;
            if (g.Pause > 0)
            {
                g.Pause -= dt; g.Body.Play("idle", false, true); bool near = !InCar && (who != null || InJewel(me)) && Flat(me - t.position).sqrMagnitude < 9; g.Body.LookAt = near ? me + Vector3.up * 1.6f : (Vector3?)null;
                if (!near) t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.Euler(0, g.Yaw + Mathf.Sin(Time.time * 0.8f) * 34, 0), 70 * dt); return;
            }
            var to = Flat(way[g.Leg % way.Length] - t.position); float d = to.magnitude;
            if (d < 0.12f) { g.Leg = (g.Leg + 1) % way.Length; g.Pause = g.Leg % 2 == 0 ? UnityEngine.Random.Range(2.5f, 6f) : 0.2f; g.Yaw = t.eulerAngles.y; return; }
            // He waits for you to get out of his way instead of walking through you.
            if (!InCar && Vector3.Dot(Flat(me - t.position), to / d) > 0 && Flat(me - t.position).sqrMagnitude < 0.9f) { g.Body.Play("idle", false, true); return; }
            g.Body.LookAt = null; t.position += to / d * Mathf.Min(d, pace * dt); t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(to), 260 * dt); g.Body.Play("walk", false, true);
        }

        /// The clerk and the manager look up when you come close; customers lean in, point, and move along to the next case.
        void ShopFolk(Vector3 at)
        {
            shopWait -= Time.deltaTime;
            foreach (var p in jewelFolk)
            {
                if (p == jewelGuard || p.Body == null || Scared.On(p.Body)) continue; bool near = !InCar && Flat(at - p.Body.transform.position).sqrMagnitude < 8; p.Body.LookAt = near ? at + Vector3.up * 1.6f : (Vector3?)null;
                if (p.Role != "customer" || (p.Pause -= Time.deltaTime) > 0) continue; p.Pause = UnityEngine.Random.Range(5f, 13f); HandsOf(p.Body).Set(UnityEngine.Random.value < 0.4f ? PocketPet.Gesture.Kind.Point : UnityEngine.Random.value < 0.4f ? PocketPet.Gesture.Kind.Arms : PocketPet.Gesture.Kind.None);
            }
            if (shopWait < 0 && InJewel(at) && !InCar && jewelClerk?.Body != null) { shopWait = 240; NpcLine(jewelClerk.Body, Save.day - Score(0).doneDay < 30 && Score(0).times > 0 ? "Welcome to Halcyon's. Please keep your hands where Earl can see them." : "Welcome to Halcyon and Sons. Looking for something special?", 3.5f); }
        }

        /// The case you're standing at and looking at.
        GlassCase CaseNear(Vector3 me, float reach = 1.75f)
        {
            GlassCase best = null; float off = 55; var cam = Rig.Cam.transform.forward; var look = CameraRig.FirstPerson && Rig.Mode == CameraRig.View.Overview ? Flat(cam) : You.transform.forward;
            foreach (var c in cases)
            {
                if (c.Empty && (c.Broken || c.Goods == null)) continue; var near = c.Box.ClosestPoint(me + Vector3.up); var to = Flat(near - me); if (to.magnitude > reach) continue;
                float a = to.magnitude < 0.35f ? 0 : Vector3.Angle(look, to); if (a < off) { off = a; best = c; }
            }
            return best;
        }

        /// The glass goes. True when that opened the case.
        bool HitCase(GlassCase c, float loud = 1)
        {
            if (c.Broken) return false; var top = c.Box.center;
            Sfx(--c.Hits > 0 ? "impactGlass_light_001" : "glass_break", 0.85f * loud); Bullets.Burst(top, Vector3.up, Vector3.down, Bullets.Kind.Glass, c.Hits > 0 ? 0.7f : 1.7f, Shapes.Hex("#DDF1F6")); Buzz(); if (c.Hits > 0) return false;
            c.Broken = true; if (c.Pane != null) Destroy(c.Pane); if (c.Kind < 4) { c.Mess = Instantiate(JewelPiece(7), jewelStock.transform, false); c.Mess.transform.SetPositionAndRotation(c.At, Quaternion.Euler(0, c.Yaw, 0)); }
            return true;
        }

        /// Into the bag.
        int EmptyCase(GlassCase c) { if (c.Empty) return 0; c.Empty = true; if (c.Goods != null) c.Goods.SetActive(false); Sfx("jingle_money", 0.5f); return c.Worth; }
    }
}
