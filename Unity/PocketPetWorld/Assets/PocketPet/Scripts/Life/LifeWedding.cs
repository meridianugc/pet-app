using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// A wedding dress: a skirt of soft folds that hangs from the waist, trails a little behind and swings with the walk, and a veil.
    [DefaultExecutionOrder(70)]
    public class Gown : MonoBehaviour
    {
        Avatar who; Transform hips, head, skirt, veil, seen; float sway, swing, was;

        public static Gown On(Avatar a) { if (a.TryGetComponent<Gown>(out var g)) return g; g = a.gameObject.AddComponent<Gown>(); g.who = a; return g; }
        public static void Off(Avatar a) { if (a != null && a.TryGetComponent<Gown>(out var g)) { if (g.skirt != null) Destroy(g.skirt.gameObject); if (g.veil != null) Destroy(g.veil.gameObject); Destroy(g); } }

        void Build()
        {
            var satin = Shapes.Mat(Shapes.Hex("#F7F2EA"), 0.62f); var lace = Shapes.Mat(Shapes.Hex("#FFFDF8"), 0.25f); var k = new Kit();
            // Rings from the waist to the floor: more folds and a longer back the lower they are.
            const int N = 48, R = 9; var g = new Vector3[R + 1, N + 1];
            for (int r = 0; r <= R; r++) for (int i = 0; i <= N; i++)
                {
                    float t = r / (float)R, a = i / (float)N * Mathf.PI * 2, fold = Mathf.Sin(a * 12 + Mathf.Sin(a * 3) * 1.4f) * 0.034f * t * t, wide = Mathf.Lerp(0.155f, 0.50f, Mathf.Pow(t, 0.8f)) + fold; float back = Mathf.Max(0, -Mathf.Cos(a));
                    g[r, i] = new Vector3(Mathf.Sin(a) * wide, 0.10f - t * 1.04f, Mathf.Cos(a) * wide * 0.92f - back * back * t * t * t * 0.42f);
                }
            for (int r = 0; r < R; r++) for (int i = 0; i < N; i++) { var m = r == R - 1 ? lace : satin; k.Quad(m, g[r, i + 1], g[r, i], g[r + 1, i], g[r + 1, i + 1], Vector2.zero, Vector2.right, Vector2.one, Vector2.up); k.Quad(m, g[r, i], g[r, i + 1], g[r + 1, i + 1], g[r + 1, i], Vector2.zero, Vector2.right, Vector2.one, Vector2.up); }
            k.Tube(lace, new Vector3(-0.15f, 0.10f, 0), new Vector3(0.15f, 0.10f, 0), 0.012f, 6); skirt = k.Build(null, "Gown").transform;
            var v = new Kit(); const int M = 14; var s = new Vector3[8, M + 1];
            for (int r = 0; r < 8; r++) for (int i = 0; i <= M; i++) { float t = r / 7f, a = Mathf.Lerp(-1.25f, 1.25f, i / (float)M), w = Mathf.Lerp(0.115f, 0.27f, t) + Mathf.Sin(a * 9) * 0.014f * t; s[r, i] = new Vector3(Mathf.Sin(a) * w, 0.13f - t * 0.82f, -Mathf.Cos(a) * w * 0.8f - 0.02f - t * 0.06f); }
            for (int r = 0; r < 7; r++) for (int i = 0; i < M; i++) if ((r + i) % 2 == 0 || r == 0 || r == 6) { v.Quad(lace, s[r, i], s[r, i + 1], s[r + 1, i + 1], s[r + 1, i], Vector2.zero, Vector2.right, Vector2.one, Vector2.up); v.Quad(lace, s[r, i + 1], s[r, i], s[r + 1, i], s[r + 1, i + 1], Vector2.zero, Vector2.right, Vector2.one, Vector2.up); }
            for (int i = 0; i < 9; i++) { float a = Mathf.Lerp(-1.2f, 1.2f, i / 8f); v.Dome(Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#FFFFFF" : "#F3C6CF"), 0.3f), new Vector3(Mathf.Sin(a) * 0.105f, 0.12f, -Mathf.Cos(a) * 0.085f), 0.021f, 0.02f, 8, 3); }
            veil = v.Build(null, "Veil").transform;
        }

        void LateUpdate()
        {
            if (who == null || who.Body == null) return; if (seen != who.Body) { seen = who.Body; hips = head = null; foreach (var t in GetComponentsInChildren<Transform>()) { if (t.name == "Hips") hips = t; if (t.name == "Head") head = t; } }
            if (hips == null) return; if (skirt == null) Build(); float yaw = transform.eulerAngles.y; swing += Mathf.DeltaAngle(was, yaw) * 0.35f; was = yaw; swing *= Mathf.Exp(-Time.deltaTime * 4); swing = Mathf.Clamp(swing, -26, 26); sway += Time.deltaTime * (who.Moving ? 6.4f : 1.1f);
            // It stands on the floor: the hem stays down when the hips bob.
            var p = hips.position; float tall = Mathf.Max(0.3f, p.y - transform.position.y); skirt.SetPositionAndRotation(p, Quaternion.Euler(who.Moving ? 3.5f : 0, yaw - swing, Mathf.Sin(sway) * (who.Moving ? 2.2f : 0.4f))); skirt.localScale = new Vector3(1, (tall - 0.012f) / 0.94f, 1);
            if (head != null) veil.SetPositionAndRotation(head.position + Vector3.up * 0.06f, Quaternion.Slerp(Quaternion.Euler(0, yaw - swing * 0.6f, 0), head.rotation * Quaternion.identity, 0) * Quaternion.Euler(who.Moving ? 5 : 0, 0, 0)); bool on = gameObject.activeInHierarchy; if (skirt.gameObject.activeSelf != on) { skirt.gameObject.SetActive(on); veil.gameObject.SetActive(on); }
        }

        void OnDisable() { if (skirt != null) skirt.gameObject.SetActive(false); if (veil != null) veil.gameObject.SetActive(false); }
        void OnEnable() { if (skirt != null) skirt.gameObject.SetActive(true); if (veil != null) veil.gameObject.SetActive(true); }
        void OnDestroy() { if (skirt != null) Destroy(skirt.gameObject); if (veil != null) Destroy(veil.gameObject); }
    }

    /// The ring, the question, and the wedding: a tray of four rings at Halcyon & Sons, one knee wherever you like, then the place, the
    /// guest list by faces and what you'll wear. On the beach in Palm Shores, by the sea in Italia, or at City Hall with two strangers for
    /// witnesses, which also works with the police two streets away. You stand at the front, they walk up, you say it, you dance.
    public partial class Life
    {
        LoveSave L => Save.love;
        static readonly (string name, string sub, string icon, int price, string metal, string stone, float size)[] Rings =
        {
            ("A plain gold band", "Warm, simple, forever", "ring", 900, "#D9B45B", null, 0),
            ("The halo", "A round diamond in a ring of small ones", "gem-stone", 8500, "#E4E6EA", "#EAF6FF", 0.0034f),
            ("Green fire", "An old emerald on yellow gold", "seedling", 24000, "#D9B45B", "#1E9E62", 0.0044f),
            ("The big one", "Six carats. People will hold your partner's hand to look at it", "crown", 95000, "#E4E6EA", "#F4FAFF", 0.0062f),
        };
        static readonly (string name, string sub, string icon, int price)[] WedPlaces =
        {
            ("The beach", "Palm Shores, on the sand, late sun", "beach-with-umbrella", 9500),
            ("Italia", "By the sea at Costa Limone. Everybody's flights are on you", "lemon", 38000),
            ("The courthouse", "City Hall steps, two strangers for witnesses, no questions", "classical-building", 85),
        };

        Transform ringTray; Transform wedRoot; Avatar wedLove, wedJudge; readonly List<Avatar> wedGuests = new List<Avatar>(); readonly List<Rect> wedSolids = new List<Rect>();
        Vector3 wedAt; float wedYaw; bool wedOn, wedParty, wedBuilding; float proposeBusy, wedNag; AudioSource wedMusic; int wedCake; string[] wedWear;

        Townie Love => townies.Find(t => t.B.partner) ?? townies.Find(t => t.B.dating && t.P.Id == L.who);
        static string Their(People.Person p) => p.Pronoun == "they" ? "their" : p.Pronoun == "she" ? "her" : "his";
        static string Theyre(People.Person p) => p.Pronoun == "they" ? "they're" : p.Pronoun + "'s";
        Vector3 WedW(float x, float z, float y = 0) { var p = wedAt + Quaternion.Euler(0, wedYaw, 0) * new Vector3(x, 0, z); p.y = Town.GroundY(p.x, p.z, wedAt.y + 0.6f) + y; return p; }

        void Lens(Vector3 eye, Vector3 look, float fov = 50) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = look; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.06f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); }
        void FilmOver() { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; Rig.Snap(); }

        // ---------- The ring ----------

        static GameObject RingModel(Transform parent, int kind, float scale = 1)
        {
            var r = Rings[kind]; var k = new Kit(); var metal = Shapes.Mat(Shapes.Hex(r.metal), 0.92f); const float Rad = 0.0095f; const int N = 28;
            for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N, b = (i + 1) * Mathf.PI * 2 / N; k.Tube(metal, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * Rad * scale, new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0) * Rad * scale, (kind == 0 ? 0.0016f : 0.0012f) * scale, 8, false); }
            if (r.stone != null)
            {
                var gem = Shapes.Mat(Shapes.Hex(r.stone), 0.98f); float s = r.size * scale; var at = new Vector3(0, Rad * scale + s * 0.55f, 0); k.Cyl(gem, at, s, s * 0.35f, 8, true, 0.5f, s * 0.6f); k.Cyl(gem, at - Vector3.up * s * 0.75f, s * 0.12f, s * 0.75f, 8, false, 0.5f, s);
                for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.785f; k.Tube(metal, new Vector3(0, Rad * scale, 0), at + new Vector3(Mathf.Cos(a) * s, s * 0.12f, Mathf.Sin(a) * s), 0.00045f * scale, 5); }
                if (kind == 1 || kind == 3) for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7; k.Dome(gem, at + new Vector3(Mathf.Cos(a) * s * 1.4f, -s * 0.05f, Mathf.Sin(a) * s * 1.4f), s * 0.24f, s * 0.2f, 6, 2); }
            }
            return k.Build(parent, "Ring", false);
        }

        /// The small box: velvet inside, lid up, the ring standing in its slot.
        static Transform RingBox(Transform parent, int kind)
        {
            var root = new GameObject("Ring box").transform; root.SetParent(parent, false); var k = new Kit(); var skin = Shapes.Mat(Shapes.Hex("#1F2A44"), 0.35f); var velvet = Shapes.Mat(Shapes.Hex("#F1E9DA"), 0.1f);
            k.Box(skin, new Vector3(0, 0.014f, 0), new Vector3(0.056f, 0.028f, 0.056f), 0, 0.5f, true, true); k.Box(velvet, new Vector3(0, 0.0285f, 0), new Vector3(0.048f, 0.006f, 0.048f)); k.Box(skin, new Vector3(0, 0.052f, -0.034f), new Vector3(0.056f, 0.05f, 0.016f), Quaternion.Euler(-12, 0, 0), Vector2.one * 0.5f, true, true); k.Box(velvet, new Vector3(0, 0.053f, -0.0255f), new Vector3(0.046f, 0.04f, 0.004f), Quaternion.Euler(-12, 0, 0), Vector2.one * 0.5f, true, true); k.Build(root, "Box");
            RingModel(root, kind, 1.25f).transform.localPosition = new Vector3(0, 0.037f, 0.004f); return root;
        }

        /// Four rings on cream velvet, on the middle case at the back of the shop.
        void RingTick(Vector3 me)
        {
            var c = Town.JewelCases[11]; var at = Town.Jewel(c.x, 1.155f, c.z); bool near = Flat(me - at).sqrMagnitude < 900 && Save.day != Score(0).doneDay;
            if (!near) { if (ringTray != null) { Destroy(ringTray.gameObject); ringTray = null; } return; }
            if (ringTray == null)
            {
                ringTray = new GameObject("Ring tray").transform; ringTray.SetParent(transform, false); ringTray.position = at; var k = new Kit(); k.Box(Shapes.Mat(Shapes.Hex("#3A2A22"), 0.5f), new Vector3(0, 0.008f, 0), new Vector3(0.46f, 0.016f, 0.2f), 0, 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#EFE4D0"), 0.08f), new Vector3(0, 0.018f, 0), new Vector3(0.43f, 0.01f, 0.17f));
                for (int i = 0; i < 4; i++) k.Dome(Shapes.Mat(Shapes.Hex("#F6EEDF"), 0.08f), new Vector3(-0.15f + i * 0.1f, 0.02f, 0), 0.034f, 0.03f, 16, 5); k.Build(ringTray, "Tray"); for (int i = 0; i < 4; i++) { var r = RingModel(ringTray, i, 1.7f).transform; r.localPosition = new Vector3(-0.15f + i * 0.1f, 0.062f, 0); r.localRotation = Quaternion.Euler(0, 180 + (i - 1.5f) * 10, 0); }
            }
            if (InCar || !InJewel(me) || !JewelOpen || L.ring >= 0 || L.engaged || L.married || Flat(me - (at + Vector3.back * 1.0f)).magnitude > 1.15f) return;
            var love = Love; JobButton("ring", RingDial, 0, Hud.Mint); if (love != null && wedNag < Time.time) { wedNag = Time.time + 60; var boss = jewelBoss?.Body; if (boss != null) NpcLine(boss, "Take your time. Nobody ever regrets the second look.", 3.2f); }
        }

        void RingDial()
        {
            var items = new List<RadialDial.Item>(); var love = Love;
            for (int i = 0; i < Rings.Length; i++) { int k = i; var r = Rings[i]; items.Add(new RadialDial.Item { Label = r.name, Sub = r.sub + (love != null && RingTaste(love.P) == k ? ".\nThis is so " + love.P.First + "." : ""), Tag = "$" + r.price.ToString("N0"), Enabled = CanBuy(Save, r.price), Model = p => RingModel(p, k, 40), ModelKey = "ring" + k, Pick = () => BuyRing(k) }); }
            Hud.OpenDial("The ring", items, new RadialDial.Options { Icon = "ring", Confirm = true });
        }

        /// The one they'd pick themselves. They'd never tell you, but it shows when they see it.
        static int RingTaste(People.Person p) => p.Trait switch { People.Trait.Confident => 3, People.Trait.Dreamy => 2, People.Trait.LaidBack => 0, People.Trait.Shy => 0, People.Trait.Warm => 2, _ => 1 };

        void BuyRing(int k)
        {
            if (!CanBuy(Save, Rings[k].price)) return; Spend(Rings[k].price, "Love"); L.ring = k; Sfx("jingle_money", 0.6f); if (jewelBoss?.Body != null) NpcLine(jewelBoss.Body, k == 3 ? "Oh my. Do sit down, whoever you give this to." : "Wonderful. Keep it in your inside pocket. They always find the coat pocket.", 3.8f);
            var love = Love; Toast(love != null ? "It's in your pocket. Stand close to " + love.P.First + " wherever you want to ask." : "It's in your pocket. Now you only need somebody to ask."); Save.Write();
        }

        // ---------- The question ----------

        void ProposeTick(Vector3 me)
        {
            if (L.ring < 0 || L.engaged || L.married || InCar || wedOn || Save.wanted > 0 || Time.time < proposeBusy || Hud.Busy || ScoreOn) return; var t = Love; if (t == null || !t.Out || !t.B.partner && !t.B.dating || Flat(t.Look.transform.position - me).magnitude > 2.2f || Mathf.Abs(t.Look.transform.position.y - me.y) > 1.5f) return;
            JobButton("ring", () => StartCoroutine(Propose(t)), 0, Pink);
        }

        IEnumerator Propose(Townie t)
        {
            if (proposeBusy > Time.time) yield break; proposeBusy = Time.time + 40; var p = t.P; ShowScoreButton(null); wedOn = true; StopFor(t); if (t.Sitting) StandUpTownie(t); int mode = t.Mode; t.Mode = 5; Hud.SetFight(true); You.ResetAll();
            var me = You.transform.position; var them = t.Look.transform; var way = Flat(me - them.position); if (way.sqrMagnitude < 0.01f) way = them.forward; way.Normalize(); var mine = Flat(them.position) + way * 0.95f + Vector3.up * me.y; if (ShopIn == null && !Home.IsInside(me) && !Town.Walkable(mine)) mine = me; You.Place(mine, Quaternion.LookRotation(-way).eulerAngles.y); them.rotation = Quaternion.LookRotation(way); t.Look.Play("idle", false, true); var side = Vector3.Cross(Vector3.up, way); var mid = (mine + them.position) / 2 + Vector3.up * 1.05f;
            // Which side has room for the camera?
            float Room(Vector3 d) => Physics.Raycast(mid, d, out var h, 4) ? h.distance : 4; if (Room(side) < Room(-side)) side = -side; float far = Mathf.Min(2.9f, Room(side) - 0.25f);
            void Shot(float a) => Lens(mid + Quaternion.Euler(0, a, 0) * side * far + Vector3.up * 0.25f, mid - Vector3.up * 0.1f, 46);
            var pose = WoundPose.On(You.Look); pose.Bad = 1; pose.Speed = 1.7f; pose.Now = WoundPose.Shape.Knee; var hands = HandsOf(You.Look); Transform box = null; Sfx("impactSoft_medium_001", 0.25f); NpcLine(t.Look, Pick(new[] { "What are you... oh.", "Did you drop something? Oh my God.", "Get up, people are... wait. Wait." }), 2.6f); t.Look.LookAt = mine + Vector3.up * 0.95f;
            yield return Over(2.2f, x => { Shot(-20 + x * 10); if (x > 0.45f && box == null) { box = RingBox(transform, L.ring); hands.Set(PocketPet.Gesture.Kind.Cup, null, false); } if (box != null) BoxInHands(box, them.position); });
            Voice.Of(You.Look, p.First + ". Marry me.", MePos, false); Hud.Say(p.First + ". Marry me?", Color.white, 3); HandsOf(t.Look).Set(PocketPet.Gesture.Kind.Clap, null, false); WoundPose.On(t.Look).Arms = WoundPose.Hands.Clutch; yield return Over(3.0f, x => { Shot(-10 + x * 26); BoxInHands(box, them.position); });
            bool yes = t.B.romance >= 70 && t.B.dates >= 3 && L.trust >= 45; WoundPose.On(t.Look).Arms = WoundPose.Hands.Free; HandsOf(t.Look).Set(PocketPet.Gesture.Kind.None);
            if (yes)
            {
                bool taste = RingTaste(p) == L.ring; Reply(t, taste ? "Yes. Yes! And it's exactly the one. How did you know?" : L.ring == 3 ? "Yes! Is this real? This can't be real. Yes!" : "Yes. Of course yes. Get up here."); t.B.partner = t.B.dating = true; t.B.romance = 100; t.B.friend = Mathf.Min(100, t.B.friend + (taste ? 15 : 8)); L.who = p.Id; L.engaged = true; L.worn = L.ring; L.ring = -1; L.trust = Mathf.Min(100, L.trust + 10);
                Sfx("jingle_skill", 0.8f); RingOn(t.Look, L.worn); yield return Over(1.4f, x => { Shot(16 + x * 10); BoxInHands(box, them.position); }); if (box != null) Destroy(box.gameObject); pose.Now = WoundPose.Shape.None; hands.Set(PocketPet.Gesture.Kind.None); yield return Over(0.7f, x => Shot(26));
                // Up, and into each other's arms.
                var from = You.transform.position; var close = Flat(them.position) + way * 0.42f + Vector3.up * me.y; WoundPose.On(You.Look).Arms = WoundPose.Hands.Free; bool burst = false; yield return Over(3.6f, x => { You.transform.position = Vector3.Lerp(from, close, Mathf.Clamp01(x * 5)); Embrace(You.Look, t.Look); Shot(26 + x * 30); if (!burst && x > 0.25f) { burst = true; Burst(t.Head, Pink); Burst(You.Head, Pink); Sfx("jingle_achievement_00", 0.5f); } });
                EndEmbrace(You.Look, t.Look); You.Place(mine, You.transform.eulerAngles.y); Toast("You're engaged! Talk to " + p.First + " about the wedding whenever you like."); RadioHears("engaged", p.First);
            }
            else
            {
                Reply(t, L.trust < 45 ? "I want to. But there's so much you don't tell me. Ask me again when I know who I'm marrying." : t.B.dates < 3 ? "You're sweet, and it's too soon. Take me out a few more times." : "I... not yet. Ask me again. Please do ask me again."); t.B.romance = Mathf.Max(0, t.B.romance - 6); yield return Over(2.6f, x => { Shot(16); BoxInHands(box, them.position); }); if (box != null) Destroy(box.gameObject); pose.Now = WoundPose.Shape.None; hands.Set(PocketPet.Gesture.Kind.None); yield return new WaitForSeconds(0.8f);
            }
            t.Look.LookAt = null; t.Mode = mode; wedOn = false; Hud.SetFight(false); FilmOver(); Save.Write();
        }

        void BoxInHands(Transform box, Vector3 to) { if (box == null) return; var t = You.transform; Vector3 at = t.position + t.forward * 0.36f + Vector3.up * 0.86f; if (wedHandL == null || !wedHandL.gameObject.activeInHierarchy) { foreach (var b in You.Look.GetComponentsInChildren<Transform>()) { if (b.name == "Fist.L") wedHandL = b; if (b.name == "Fist.R") wedHandR = b; } } if (wedHandL != null && wedHandR != null) at = (wedHandL.position + wedHandR.position) / 2 + Vector3.up * 0.055f + t.forward * 0.05f; box.SetPositionAndRotation(at, Quaternion.LookRotation(Flat(to - at) + Vector3.forward * 1e-4f)); }
        Transform wedHandL, wedHandR;

        /// The ring on the hand, for good.
        void RingOn(Avatar a, int kind)
        {
            if (a == null || kind < 0) return; Transform fist = null, finger = null; foreach (var b in a.GetComponentsInChildren<Transform>()) { if (b.name == "Fist.L") fist = b; if (b.name == "Wedding ring") return; if (b.name.StartsWith("Ring") && b.name.EndsWith("L") && finger == null) finger = b; } var on = finger != null ? finger : fist; if (on == null) return; var r = RingModel(on, kind, 1.05f); r.name = "Wedding ring"; r.transform.localPosition = finger != null ? new Vector3(0, 0.012f, 0) : new Vector3(0, 0.085f, 0); r.transform.localRotation = Quaternion.Euler(90, 0, 0);
        }

        /// Two people holding each other, cheek to cheek.
        void Embrace(Avatar a, Avatar b)
        {
            foreach (var (who, o) in new[] { (a, b), (b, a) }) { var to = Flat(o.transform.position - who.transform.position); if (to.sqrMagnitude > 1e-4f) who.transform.rotation = Quaternion.LookRotation(to); var g = HandsOf(who); if (g.Now != PocketPet.Gesture.Kind.Shake) g.Set(PocketPet.Gesture.Kind.Shake, null, false); g.At = o.transform.position + Vector3.up * 1.22f - to.normalized * -0.16f; WoundPose.On(who).Bend = 0.10f; who.LookAt = o.transform.position + Vector3.up * 1.62f; who.Play("idle", false, true); }
        }
        void EndEmbrace(Avatar a, Avatar b) { foreach (var who in new[] { a, b }) { if (who == null) continue; HandsOf(who).Set(PocketPet.Gesture.Kind.None); WoundPose.Off(who); who.LookAt = null; } }


        // ---------- Planning it ----------

        void WeddingPlans(Townie t)
        {
            Reply(t, Pick(new[] { "I have a list. It's a short list. It's not a short list.", "Okay. Big question first. Where?" }));
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < WedPlaces.Length; i++) { int k = i; var w = WedPlaces[i]; items.Add(new RadialDial.Item { Label = w.name, Sub = w.sub + "." + (WedTaste(t.P) == k ? "\n" + t.P.First + " would love this one." : ""), Tag = "$" + w.price.ToString("N0"), Icon = w.icon, Enabled = CanBuy(Save, w.price), Pick = () => GuestDial(t, k) }); }
            Hud.OpenDial("Where", items, new RadialDial.Options { Icon = "ring", Confirm = true });
        }
        static int WedTaste(People.Person p) => p.Trait switch { People.Trait.Dreamy => 1, People.Trait.Warm => 1, People.Trait.Confident => 1, People.Trait.LaidBack => 2, People.Trait.Shy => 2, _ => 0 };

        /// Faces round the dial: tap to invite, tap again to not.
        void GuestDial(Townie t, int place)
        {
            if (place == 2) { L.guests.Clear(); WearDial(t, place); return; }
            var known = townies.FindAll(o => o != t && o.B.met && o.B.friend >= 5); known.Sort((a, b) => b.B.friend.CompareTo(a.B.friend)); if (L.weddingDay < 0 && L.place != place) { L.place = place; L.guests.Clear(); foreach (var o in known) if (o.B.friend >= 25 && L.guests.Count < 12) L.guests.Add(o.P.Id); }
            var items = new List<RadialDial.Item>(); items.Add(new RadialDial.Item { Label = "That's everyone", Icon = "check-mark-button", Sub = L.guests.Count + " coming, and the neighbors", Tint = Hud.Mint, Pick = () => WearDial(t, place) });
            foreach (var o in known) { var q = o; bool on = L.guests.Contains(q.P.Id); items.Add(new RadialDial.Item { Label = q.P.First, Sub = on ? "Coming. " + GuestNote(q) : "Not invited", Current = on, Model = pr => FaceOf(pr, q.P), ModelKey = "face:" + q.P.Id, Pick = () => { if (!L.guests.Remove(q.P.Id)) L.guests.Add(q.P.Id); GuestDial(t, place); } }); }
            Hud.OpenDial("Who's coming", items, new RadialDial.Options { Icon = "envelope", Closed = () => { } });
        }
        static string GuestNote(Townie q) => q.P.Trait switch { People.Trait.Goofy => "Will want to make a speech.", People.Trait.Shy => "Will sit at the back and cry.", People.Trait.Confident => "Will network.", People.Trait.Cheerful => "Will catch the bouquet or break something trying.", People.Trait.Upbeat => "Will be on the dance floor first.", People.Trait.LaidBack => "Will be late.", People.Trait.Dreamy => "Will paint you both.", _ => "Will bring food even though there's food." };

        static GameObject FaceOf(Transform parent, People.Person p) { var a = Avatar.Spawn(parent, p.Model, p.Skin, p.Hair, p.Top, p.Bottom, p.First); a.transform.localPosition = new Vector3(0, -1.58f, 0); a.transform.localRotation = Quaternion.Euler(0, 180, 0); return a.gameObject; }

        void WearDial(Townie t, int place)
        {
            var items = new List<RadialDial.Item>(); foreach (var (n, art, sub, k) in new[] { ("A suit", "necktie", "Black, sharp, a white flower", 1), ("A gown", "dress", "Silk, folds, a veil", 2), ("As I am", "t-shirt", t.P.First + " said yes to this, after all", 0) }) { int w = k; items.Add(new RadialDial.Item { Label = n, Icon = art, Sub = sub, Pick = () => SetTheDate(t, place, w) }); }
            Hud.OpenDial("You'll wear", items, new RadialDial.Options { Icon = "mirror" });
        }

        void SetTheDate(Townie t, int place, int wear)
        {
            if (!CanBuy(Save, WedPlaces[place].price)) return; Spend(WedPlaces[place].price, "Love"); L.place = place; L.wear = wear; L.weddingDay = place == 2 ? Save.day : Save.day + 1; L.trust = Mathf.Min(100, L.trust + (WedTaste(t.P) == place ? 8 : 3)); Save.Write();
            Reply(t, place == 2 ? "Now? Like, now now? Okay. OKAY. City Hall closes at six!" : place == 1 ? "Italia. We're getting married in ITALIA." : "Sand in our shoes. Perfect."); Toast(place == 2 ? "City Hall, any time before 6 PM. " + t.P.First + " will be on the steps." : place == 1 ? "Tomorrow from 3 PM at Costa Limone. Fly over; everybody will wait for you." : "Tomorrow from 3 PM on the beach in Palm Shores. Everybody will wait for you."); if (place == 2) SetWaypoint(Town.HallFront + new Vector3(0, 0, -14), "City Hall");
        }

        // ---------- The place ----------

        bool WedHours => L.place == 2 ? Save.minute >= 8 * 60 && Save.minute < 18 * 60 : Save.minute >= 15 * 60 && Save.minute < 21 * 60;
        Vector3 WedNear() { if (L.place == 0) return new Vector3(430, 0, -640); if (L.place == 2) return Town.HallFront + new Vector3(0, 0, -15); var land = Abroad.Italy; foreach (var s in land.Spots) if (s.Item1 == "Costa Limone beach") return s.Item2; return Vector3.zero; }

        void WeddingTick(float dt, Vector3 me)
        {
            RingTick(me); ProposeTick(me);
            if (L.weddingDay < 0 || L.married) { if (wedParty) PartyTick(dt, me); return; }
            if (Save.day < L.weddingDay || Love == null) return; bool there = Flat(me - WedNear()).magnitude < 170 && (L.place != 1 || Abroad.Here == Abroad.Italy);
            if (!there || !WedHours && wedRoot == null) { if (wedRoot != null && !wedOn && !wedParty) ClearWedding(); if (WedHours && !Hud.Busy && wedNag < Time.time && !InFight) { wedNag = Time.time + 420; var t = Love; Notify("wedding", t.P.First, L.place == 1 && Abroad.Here != Abroad.Italy ? "Everybody's at the hotel in Costa Limone. The only thing missing is you." : L.place == 2 ? "I'm on the steps at City Hall. I'm not nervous. You're nervous." : "They've put the chairs out. Come and marry me.", L.place == 1 && Abroad.Here != Abroad.Italy ? null : "Take me there", () => SetWaypoint(WedNear(), WedPlaces[L.place].name), 7); } return; }
            if (wedRoot == null && !wedBuilding) StartCoroutine(BuildWedding()); if (wedRoot == null || wedOn || wedBuilding || InCar) return;
            var mark = WedW(-0.62f, 5.4f); float d = Flat(me - mark).magnitude; if (d < 1.0f && Mathf.Abs(me.y - mark.y) < 1.5f) StartCoroutine(Wed()); else if (d < 12 && jobT < Time.time) { jobT = Time.time + 9; NpcLine(wedJudge, L.place == 2 ? (Save.wanted > 0 ? "Is that siren for you? Stand here. Quickly." : "Next couple! Stand right there, please.") : "Whenever you're ready. Your spot's right here, by the flowers.", 3); }
        }

        /// A flat, open patch near where it should be, big enough for the chairs and the walk up the middle.
        bool FindPatch(Vector3 near, float halfX, float back, float front, float yaw, out Vector3 at)
        {
            var turn = Quaternion.Euler(0, yaw, 0);
            for (int ring = 0; ring < 24; ring++) for (int i = 0; i < Mathf.Max(1, ring * 5); i++)
                {
                    float a = i * Mathf.PI * 2 / Mathf.Max(1, ring * 5); var c = near + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * ring * 3; c.y = Town.GroundY(c.x, c.z, near.y + 2); bool ok = true;
                    for (float x = -halfX; ok && x <= halfX; x += 1.2f) for (float z = -back; ok && z <= front; z += 1.2f) { var p = c + turn * new Vector3(x, 0, z); p.y = Town.GroundY(p.x, p.z, c.y + 1); if (Mathf.Abs(p.y - c.y) > 0.45f || !Town.Walkable(p)) ok = false; } if (ok) { at = c; return true; }
                }
            at = near; return false;
        }

        IEnumerator BuildWedding()
        {
            wedBuilding = true; ClearWedding(); var t = Love; bool hall = L.place == 2; wedYaw = L.place == 0 ? 180 : L.place == 1 ? 270 : 0; var near = L.place == 0 ? new Vector3(430, 0, -672) : hall ? Town.HallFront + new Vector3(0, 0, -17) : WedNear(); FindPatch(near, hall ? 2.6f : 4.6f, hall ? 3 : 8.5f, 8, wedYaw, out wedAt); if (hall && Flat(wedAt - near).magnitude > 40) wedAt = near; yield return null;
            var root = new GameObject("Wedding").transform; root.SetParent(Town.transform, false); float yaw = wedYaw; int theme = L.place == 1 ? 0 : 1; void Solid(Vector3 c, float r) { var q = new Rect(c.x - r, c.z - r, r * 2, r * 2); Town.Solids.Add(q); wedSolids.Add(q); }
            GameObject Put(string maker, Vector3 at, float turn, Vector3 size, int seed = 1) => EventStyled(theme, () => Town.Fit.Make(root, maker, at, yaw + turn, size, seed));
            if (!hall)
            {
                // A carpet of petals up the middle, the arch, a pair of tall flower columns, chairs in rows with a ribbon on every end chair.
                Put("flowerArch", WedW(0, 7.6f), 0, new Vector3(3.2f, 2.8f, 0.8f)); Solid(WedW(-1.4f, 7.6f), 0.3f); Solid(WedW(1.4f, 7.6f), 0.3f); yield return null;
                var k = new Kit(); var stone = Shapes.Mat(Shapes.Hex(L.place == 1 ? "#E6D9BF" : "#F4EFE6"), 0.3f); var white = Shapes.Mat(Shapes.Hex("#FBF8F2"), 0.35f); var petal = new[] { Shapes.Mat(Shapes.Hex("#F4B9C4"), 0.2f), Shapes.Mat(Shapes.Hex("#FFFFFF"), 0.2f), Shapes.Mat(Shapes.Hex("#E88CA0"), 0.2f) };
                foreach (int e in new[] { -1, 1 }) { var c = WedW(e * 2.35f, 6.6f); k.Cyl(stone, c, 0.20f, 0.10f, 20); k.Cyl(stone, c + Vector3.up * 0.10f, 0.14f, 0.82f, 20); k.Cyl(stone, c + Vector3.up * 0.92f, 0.20f, 0.08f, 20); Solid(c, 0.22f); }
                var rng = new System.Random(7); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); for (int i = 0; i < 520; i++) { float z = R(-8, 6.6f), x = R(-0.95f, 0.95f); if (Mathf.Abs(x) < 0.45f && rng.NextDouble() < 0.55) x = Mathf.Sign(x) * R(0.45f, 0.95f); var c = WedW(x, z, 0.012f); float a = R(0, 6.28f), s = R(0.018f, 0.032f); var u = new Vector3(Mathf.Cos(a), R(-0.15f, 0.25f), Mathf.Sin(a)) * s; var v = new Vector3(-Mathf.Sin(a), R(-0.1f, 0.25f), Mathf.Cos(a)) * s * 0.7f; k.Quad(petal[i % 3], c - u - v, c - u + v, c + u + v, c + u - v, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                // Your two spots, a ring of petals each.
                foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 26; i++) { float a = i * Mathf.PI / 13; var c = WedW(e * 0.62f, 5.4f, 0.014f) + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R(0.36f, 0.44f); float s = R(0.018f, 0.03f); k.Disc(petal[i % 3], c, s, 6); }
                k.Build(root, "Petals and columns"); yield return null; foreach (int e in new[] { -1, 1 }) Put("bouquet", WedW(e * 2.35f, 6.6f, 1.0f), 0, new Vector3(0.62f, 0.62f, 0.62f), 2 + e);
                for (int row = 0; row < 4; row++) { foreach (float x in new[] { -2.95f, -2.2f, -1.45f, 1.45f, 2.2f, 2.95f }) { var c = WedW(x, 2.6f - row * 1.35f); Put("chairCushion", c, 0, new Vector3(0.48f, 0.92f, 0.5f), row); Solid(c, 0.27f); if (Mathf.Abs(x) < 1.5f) Put("bouquet", c + Quaternion.Euler(0, yaw, 0) * new Vector3(-Mathf.Sign(x) * 0.27f, 0, 0) + Vector3.up * 0.55f, 0, new Vector3(0.2f, 0.26f, 0.2f), row); } yield return null; }
                foreach (var (x, z) in new[] { (-4.4f, 7f), (4.4f, 7f), (-4.4f, 0f), (4.4f, 0f), (-4.4f, -7.5f), (4.4f, -7.5f) }) { Put("lightPost", WedW(x, z), 0, new Vector3(0.3f, 3.2f, 0.3f)); Solid(WedW(x, z), 0.2f); } yield return null;
                Put("cakeTable", WedW(-4.0f, 4.4f), 60, new Vector3(1.4f, 1.4f, 0.8f)); Solid(WedW(-4.0f, 4.4f), 0.75f); if (L.place == 1) foreach (int e in new[] { -1, 1 }) Catalog.Spawn(root, new[] { "CommonTree_3", "tree-small" }, WedW(e * 3.5f, 7.9f), e * 40, new Vector3(1.6f, 2.6f, 1.6f), true, "Lemon tree"); yield return null;
            }
            // Who marries you, and who came.
            wedJudge = hall ? Avatar.Spawn(root, "Suit_Female", 3, 5, 101, 1, "Judge Whitfield") : Avatar.Spawn(root, L.place == 1 ? "Suit_Male" : "OldClassy_Female", 1, 6, L.place == 1 ? 1 : 0, 1, L.place == 1 ? "Don Luca" : "June"); wedJudge.transform.SetPositionAndRotation(WedW(0, 6.7f), Quaternion.Euler(0, yaw + 180, 0)); HandsOf(wedJudge).Set(PocketPet.Gesture.Kind.Clipboard); wedJudge.AutoLook = false; Solid(WedW(0, 6.7f), 0.3f); yield return null;
            var come = new List<(string model, int skin, int hair, int top, int bottom, string name)>(); if (hall) { come.Add(("Worker_Male", 2, 0, 5, 3, "A man with a parking ticket")); come.Add(("OldClassy_Female", 0, 6, 7, 7, "A lady who was just passing")); } else { foreach (var id in L.guests) { var p = People.Get(id); if (p != null) { bool her = p.Model.Contains("Female"); come.Add((p.Trait == People.Trait.LaidBack ? p.Model : her ? "Suit_Female" : "Suit_Male", p.Skin, p.Hair, her ? new[] { 7, 5, 8, 3 }[come.Count % 4] : 1, 1, p.First)); } } for (int i = 0; come.Count < 9; i++) { var l = Locals.All[(i * 7 + 3) % Locals.All.Count]; come.Add((l.Model, l.Skin, l.Hair, l.Top, l.Bottom, l.Name)); } }
            var seats = new List<Vector3>(); for (int row = 0; row < 4; row++) foreach (float x in new[] { -1.45f, 1.45f, -2.2f, 2.2f, -2.95f, 2.95f }) seats.Add(WedW(x, 2.6f - row * 1.35f));
            for (int i = 0; i < come.Count && i < seats.Count; i++)
            {
                var c = come[i]; var a = Avatar.Spawn(root, c.model, c.skin, c.hair, c.top, c.bottom, c.name); a.AutoLook = false; if (hall) { a.transform.SetPositionAndRotation(WedW(i == 0 ? -1.9f : 1.9f, 4.6f), Quaternion.Euler(0, yaw + (i == 0 ? 50 : -50), 0)); a.Play("idle", false, true); } else { a.transform.SetPositionAndRotation(seats[i] + Vector3.up * (0.46f + Sim.SitLift), Quaternion.Euler(0, yaw, 0)); a.Freeze("sitdown"); if (i % 3 == 1) HandsOf(a).Set(PocketPet.Gesture.Kind.Rest); } wedGuests.Add(a); yield return null;
            }
            var lp = t.P; bool gown = lp.Model.Contains("Female"); wedLove = Avatar.Spawn(root, gown ? "Suit_Female" : "Suit_Male", lp.Skin, lp.Hair, gown ? 105 : 1, gown ? 105 : 1, lp.First); if (gown) Gown.On(wedLove); wedLove.transform.SetPositionAndRotation(hall ? WedW(0.62f, 5.4f) : WedW(0, -8), Quaternion.Euler(0, hall ? yaw - 90 : yaw, 0)); wedLove.Play("idle", false, true); RingOn(wedLove, L.worn); wedLove.gameObject.SetActive(hall); if (t.Out) t.Look.gameObject.SetActive(false); t.Mode = 5;
            Reach.Sort(root); wedRoot = root; wedBuilding = false; if (!hall) StartWedMusic(0.12f);
        }

        void StartWedMusic(float volume) { if (wedMusic == null) { var clip = Resources.Load<AudioClip>("PocketPet/Radio/waltz"); if (clip == null) return; wedMusic = new GameObject("Wedding trio").AddComponent<AudioSource>(); wedMusic.transform.SetParent(transform, false); wedMusic.clip = clip; wedMusic.loop = true; wedMusic.spatialBlend = 0.6f; wedMusic.minDistance = 9; wedMusic.maxDistance = 70; } wedMusic.transform.position = WedW(4, 6, 1); wedMusic.volume = volume; if (!wedMusic.isPlaying) wedMusic.Play(); }

        void ClearWedding()
        {
            foreach (var r in wedSolids) Town.Solids.Remove(r); wedSolids.Clear(); wedGuests.Clear(); if (wedRoot != null) Destroy(wedRoot.gameObject); wedRoot = null; wedLove = wedJudge = null; wedParty = false; if (wedMusic != null) { Destroy(wedMusic.gameObject); wedMusic = null; } var t = Love; if (t != null && t.Mode == 5) { t.Mode = 0; t.SpotIndex = -1; }
        }

        // ---------- The day ----------

        IEnumerator Wed()
        {
            wedOn = true; var t = Love; var p = t.P; bool hall = L.place == 2, hot = Save.wanted > 0; float yaw = wedYaw; ShowScoreButton(null); Hud.SetFight(true); You.ResetAll(); Vector3 mine = WedW(-0.62f, 5.4f), theirs = WedW(0.62f, 5.4f); var wearing = You.Look.Model; bool wore = L.wear > 0; if (wore) { bool her = You.Look.Female || L.wear == 2; You.Look.Rebuild(her && L.wear == 2 ? "Suit_Female" : You.Look.Female ? "Suit_Female" : "Suit_Male", Save.skin, Save.hair, L.wear == 2 ? 105 : 1, L.wear == 2 ? 105 : 1); if (L.wear == 2) Gown.On(You.Look); }
            void Pin(float turn) { You.ResetAll(); You.Place(mine, turn); } Pin(hall ? yaw + 90 : yaw + 180); wedLove.gameObject.SetActive(true); Vector3 W(float x, float z, float y) => WedW(x, z, y); float slow = Shooting ? 1 : 1;
            if (!hall)
            {
                // Everybody turns round. They walk up the middle.
                StartWedMusic(0.5f); foreach (var g in wedGuests) g.StartCoroutine(Turn(g)); yield return Over(1.6f * slow, x => Lens(W(-1.3f, 6.3f, 1.72f), W(0.1f, -8, 1.2f), 40)); float went = -8; const float Pace = 0.92f; bool said = false;
                while (went < 5.4f) { float dt = Time.deltaTime; went += Pace * dt; var at = WedW(Mathf.Lerp(0, 0.62f, Mathf.Clamp01((went - 3.4f) / 2)), went); wedLove.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw + (went > 3.4f && went < 5.2f ? 16 : 0), 0)); wedLove.Play("walk", false, true); wedLove.SetRate(0.72f); var face = at + Vector3.up * 1.55f; foreach (var g in wedGuests) g.LookAt = face; if (went < -2.2f) Lens(W(-1.3f, 6.3f, 1.72f), face, Mathf.Lerp(34, 26, (went + 8) / 6)); else if (went < 2.4f) Lens(W(-0.55f, 3.9f, 0.42f), at + Vector3.up * 1.05f, 48); else Lens(You.Head + Quaternion.Euler(0, yaw, 0) * new Vector3(0.05f, 0.02f, -0.1f), face, 44); if (!said && went > 2.6f) { said = true; Hud.Say(Pick(new[] { "Breathe.", "Oh.", "Don't cry. Don't cry." }), Color.white, 2.4f); } yield return null; }
                wedLove.SetRate(1);
            }
            wedLove.Play("idle", false, true); wedLove.transform.SetPositionAndRotation(theirs, Quaternion.Euler(0, yaw - 90, 0)); Pin(yaw + 90); foreach (var g in wedGuests) g.LookAt = WedW(0, 5.6f, 1.4f); wedLove.LookAt = You.Head; if (wedMusic != null) wedMusic.volume = 0.12f;
            var both = (mine + theirs) / 2; void Wide(float x) => Lens(both + Quaternion.Euler(0, yaw + 180 - 18 + x * 14, 0) * new Vector3(0, 0, 4.1f) + Vector3.up * 1.55f, both + Vector3.up * 1.2f, 44); void Them() => Lens(You.Head + Quaternion.Euler(0, yaw + 90, 0) * new Vector3(0.34f, 0.02f, -0.16f), wedLove.transform.position + Vector3.up * 1.52f, 38); void Me2() => Lens(wedLove.transform.position + Vector3.up * 1.62f + Quaternion.Euler(0, yaw - 90, 0) * new Vector3(-0.34f, 0.02f, -0.16f), You.Head, 38);
            NpcLine(wedJudge, hall ? hot ? "By the power of the city, and quickly." : "By the power vested in me by Maple City, and it's nearly lunch." : L.place == 1 ? "Amici. We are here because two people were brave." : "Friends. Forty years on Maple Lane, and I've never seen two people look at each other like this.", 4.2f); yield return Over(4.4f, Wide);
            // Your words.
            int vow = -1; string them = p.First; var vows = new[] { ("Honest", "speech-balloon", "I'm not easy. You know that. You stayed anyway, and I'm going to spend my life being worth it."), ("Funny", "face-with-tears-of-joy", "I promise to share my fries. Most of them. Some of them. We'll talk about the fries."), ("Short", "red-heart", them + ". It's you. It was always going to be you.") }; var items = new List<RadialDial.Item>(); for (int i = 0; i < 3; i++) { int k = i; items.Add(new RadialDial.Item { Label = vows[i].Item1, Icon = vows[i].Item2, Sub = vows[i].Item3, Pick = () => vow = k }); }
            Hud.OpenDial("Your vows", items, new RadialDial.Options { Icon = "ring", MustPick = true, Offset = new Vector2(330, 0), Scale = 0.86f }); for (float w = 0; vow < 0; w += Time.unscaledDeltaTime) { Them(); if (Shooting && w > 4) { Hud.Dial?.Close(); vow = 0; } yield return null; }
            HandsOf(You.Look).Set(PocketPet.Gesture.Kind.HoldRight, both + Vector3.up * 1.02f); HandsOf(wedLove).Set(PocketPet.Gesture.Kind.HoldLeft, both + Vector3.up * 1.02f); Voice.Of(You.Look, vows[vow].Item3, MePos, false); Hud.Say(vows[vow].Item3, Color.white, 5.4f); yield return Over(5.4f, x => Me2()); if (vow == 1) foreach (var g in wedGuests) if (g.GetInstanceID() % 2 == 0) HandsOf(g).Set(PocketPet.Gesture.Kind.Clap);
            string back = VowOf(t); NpcLine(wedLove, back, 6); yield return Over(6.2f, x => Them()); foreach (var g in wedGuests) if (HandsOf(g).Now == PocketPet.Gesture.Kind.Clap) HandsOf(g).Set(PocketPet.Gesture.Kind.None);
            if (hot) { Sfx("impactBell_heavy_000", 0.3f); NpcLine(wedJudge, "Sirens. I'll skip a page.", 2.2f); yield return Over(2.2f, Wide); } NpcLine(wedJudge, L.place == 1 ? "Gli anelli. The rings." : "The rings, please.", 2.4f);
            // Hold to put it on.
            evNap = 0; for (float w = 0; ; w += Time.deltaTime) { Lens(both + Quaternion.Euler(0, yaw + 180, 0) * new Vector3(0.1f, 0, 0.95f) + Vector3.up * 1.22f, both + Vector3.up * 1.02f, 40); jobButtonUp = false; bool done = HoldFor(Time.deltaTime, 1.5f, "ring", null); HandsOf(You.Look).Set(PocketPet.Gesture.Kind.HoldRight, both + Vector3.up * 1.02f); if (done || Shooting && w > 2.5f) break; yield return null; } jobButtonUp = false; ShowScoreButton(null); RingOn(You.Look, 0); RingOn(wedLove, L.worn); Sfx("ui_confirmation_002", 0.5f); Buzz();
            NpcLine(wedJudge, hall ? "Then you're married. Kiss, sign here, mind the step." : L.place == 1 ? "Allora. Married! Bacio! Bacio!" : "Then that's that. You're married! Go on, kiss!", 3.2f); yield return Over(2.0f, Wide);
            // The kiss.
            var fromA = mine; var fromB = theirs; var mid = both; var axis = (theirs - mine).normalized; bool cheered = false; HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); HandsOf(wedLove).Set(PocketPet.Gesture.Kind.None);
            yield return Over(5.2f, x =>
            {
                float c = Mathf.SmoothStep(0, 1, x * 4); You.transform.position = Vector3.Lerp(fromA, mid - axis * 0.20f, c); wedLove.transform.position = Vector3.Lerp(fromB, mid + axis * 0.20f, c); Embrace(You.Look, wedLove); Lens(mid + Quaternion.Euler(0, yaw + 180 - 24 + x * 34, 0) * new Vector3(0, 0, 2.5f) + Vector3.up * 1.62f, mid + Vector3.up * 1.42f, 40);
                if (!cheered && x > 0.24f) { cheered = true; if (wedMusic != null) wedMusic.volume = 0.55f; Sfx("impactBell_heavy_000", 0.7f); Sfx("jingle_achievement_00", 0.6f); StartCoroutine(PetalRain(both, 7)); foreach (var g in wedGuests) { if (!hall) { g.transform.position = new Vector3(g.transform.position.x, WedW(0, 2).y, g.transform.position.z) + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.36f; g.Play("idle", true, true); } HandsOf(g).Set(PocketPet.Gesture.Kind.Clap); } }
                if (x > 0.5f && !wedShot) { wedShot = true; WeddingPhoto(); }
            });
            wedShot = false; EndEmbrace(You.Look, wedLove); L.married = true; L.engaged = false; L.livesIn = true; L.movedDay = Save.day; L.wedOn = Save.day; L.trust = Mathf.Min(100, L.trust + 12); L.weddings++; t.B.romance = 100; Save[Need.Social] = 100; Save[Need.Fun] = 100; Save.First("married");
            if (hot) { Hud.Say(them + ": Back door. My cousin has a boat. Run!", Hud.Gold, 4); }
            else if (!hall)
            {
                // The first dance, with everybody round you.
                yield return Over(1.0f, Wide); var floor = WedW(0, 0.2f); for (int i = 0; i < wedGuests.Count; i++) { float a = i * 360f / wedGuests.Count; var at = floor + Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 3.4f + i % 2 * 0.5f); at.y = floor.y; wedGuests[i].transform.SetPositionAndRotation(WedClear(at), Quaternion.Euler(0, a + 180, 0)); wedGuests[i].LookAt = null; wedGuests[i].Play("idle", false, true); } ChairsAside(); NpcLine(wedJudge, "The first dance!", 2.2f); Vector3 d0 = floor;
                float turn = 0; yield return Over(15, x => { turn += Time.deltaTime * 1.1f; var c = d0 + new Vector3(Mathf.Sin(turn * 0.35f), 0, Mathf.Cos(turn * 0.35f)) * 0.5f; Pair(You.Look, wedLove, c, turn, true, turn * 2.2f); You.transform.SetPositionAndRotation(You.Look.transform.position, You.Look.transform.rotation); Lens(d0 + Quaternion.Euler(0, yaw + 200 + x * 120, 0) * new Vector3(0, 0, Mathf.Lerp(5.2f, 2.9f, Mathf.Sin(x * Mathf.PI))) + Vector3.up * Mathf.Lerp(2.1f, 1.45f, x), c + Vector3.up * 1.15f, 46); });
            }
            foreach (var a in new[] { You.Look, wedLove }) { HandsOf(a).Set(PocketPet.Gesture.Kind.None); a.LookAt = null; } You.ResetAll(); You.Place(hall ? mine : WedW(-0.5f, 0.2f), yaw + 180); wedOn = false; wedParty = true; wedCake = 0; Hud.SetFight(false); FilmOver(); Toast("Married. " + them + " lives with you now."); RadioHears("wedding", Save.name + " and " + them); Save.Write();
            IEnumerator Turn(Avatar g) { yield return new WaitForSeconds(UnityEngine.Random.value * 0.8f); g.LookAt = WedW(0, -7, 1.4f); }
        }
        bool wedShot;
        Vector3 WedClear(Vector3 at) => at;

        /// The rows go to the sides: room to dance.
        void ChairsAside()
        {
            foreach (var r in wedSolids) Town.Solids.Remove(r); wedSolids.Clear(); int n = 0; var turn = Quaternion.Euler(0, wedYaw, 0); foreach (Transform c in wedRoot) { if (!c.name.StartsWith("chairCushion") && c.name != "chairCushion") continue; float side = n % 2 == 0 ? -1 : 1; var at = WedW(side * (4.2f + n / 2 % 2 * 0.1f), -5.6f + n / 2 * 0.86f); c.SetPositionAndRotation(at, Quaternion.Euler(0, wedYaw - side * 90, 0)); n++; }
            foreach (Transform c in wedRoot) if (c.name.StartsWith("bouquet") && c.position.y - wedAt.y < 0.8f) c.gameObject.SetActive(false);
        }

        static string VowOf(Townie t) => t.B.dates + (t.B.dates == 1 ? " date" : " dates") + " ago I thought you were trouble. " + (t.P.Trait switch { People.Trait.Warm => "You are. You're also home.", People.Trait.Goofy => "You are trouble. I'm also trouble. We're a two-for-one.", People.Trait.Dreamy => "Now I paint you without looking.", People.Trait.Upbeat => "I'd run every mile of it again.", People.Trait.Shy => "I wrote four pages. I'm just going to say yes.", People.Trait.Confident => "Best investment I ever made.", People.Trait.Cheerful => "Best! Trouble! Ever!", _ => "And here we are. No rush. Just forever." });

        /// Petals thrown from both sides, turning as they come down.
        IEnumerator PetalRain(Vector3 at, float seconds)
        {
            var root = new GameObject("Petals").transform; root.SetParent(transform, false); var bits = new List<(Transform t, Vector3 v, Vector3 spin)>(); var kits = new GameObject[3]; for (int i = 0; i < 3; i++) { var k = new Kit(); var m = Shapes.Mat(Shapes.Hex(new[] { "#F4B9C4", "#FFFFFF", "#E88CA0" }[i]), 0.2f); Vector3 a = new Vector3(-0.024f, 0, -0.016f), b = new Vector3(-0.024f, 0.004f, 0.016f), c = new Vector3(0.024f, 0, 0.016f), d = new Vector3(0.024f, 0.004f, -0.016f); k.Quad(m, a, b, c, d, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, d, c, b, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); kits[i] = k.Build(root, "Petal", false); kits[i].SetActive(false); }
            for (int i = 0; i < 150; i++) { var p = Instantiate(kits[i % 3], root).transform; p.gameObject.SetActive(true); float side = i % 2 == 0 ? -1 : 1; p.position = at + new Vector3(0, 1.4f, 0) + Quaternion.Euler(0, wedYaw, 0) * new Vector3(side * UnityEngine.Random.Range(1.6f, 2.4f), UnityEngine.Random.value * 0.4f, UnityEngine.Random.Range(-1.6f, 1.2f)); bits.Add((p, Quaternion.Euler(0, wedYaw, 0) * new Vector3(-side * UnityEngine.Random.Range(0.7f, 2.2f), UnityEngine.Random.Range(1.6f, 3.6f), UnityEngine.Random.Range(-0.6f, 0.6f)), UnityEngine.Random.insideUnitSphere * 420)); }
            float floor = at.y + 0.014f; for (float t = 0; t < seconds; t += Time.deltaTime) { float dt = Time.deltaTime; for (int i = 0; i < bits.Count; i++) { var (p, v, spin) = bits[i]; if (p.position.y <= floor) continue; v.y = Mathf.Max(-0.85f, v.y - 5.5f * dt); v.x *= 1 - dt * 0.9f; v.z *= 1 - dt * 0.9f; var q = p.position + v * dt + new Vector3(Mathf.Sin(t * 3 + i), 0, Mathf.Cos(t * 2.6f + i)) * 0.22f * dt; if (q.y < floor) { q.y = floor + i % 7 * 0.001f; p.rotation = Quaternion.Euler(0, i * 37, 0); } else p.Rotate(spin * dt, Space.World); p.position = q; bits[i] = (p, v, spin); } yield return null; }
            Destroy(root.gameObject, 25);
        }

        string WedPicture => Path.Combine(GlimDir, "wedding.jpg");
        /// The photographer gets the kiss. It hangs at home afterward.
        void WeddingPhoto()
        {
            const int w = 960, h = 720; var cam = Rig.Cam; var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, PictureLooks); var was = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = was; var keep = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = keep; RenderTexture.ReleaseTemporary(rt);
            try { Directory.CreateDirectory(GlimDir); File.WriteAllBytes(WedPicture, tex.EncodeToJPG(88)); } catch (Exception e) { Debug.LogWarning("wedding photo: " + e.Message); } Destroy(tex); Sfx("ui_click_002", 0.8f);
        }

        /// Afterward: cake, people who want to tell you things, and music until you leave.
        void PartyTick(float dt, Vector3 me)
        {
            if (wedRoot == null) { wedParty = false; return; } float d = Flat(me - wedAt).magnitude;
            if (d > 55 || InCar && d > 14) { bool gown = L.wear > 0; ClearWedding(); if (gown) { Gown.Off(You.Look); You.Restyle(Save); RingOn(You.Look, 0); } if (InCar) JustMarried(); return; }
            // They stay near you.
            if (wedLove != null) { var to = Flat(me - wedLove.transform.position); if (to.magnitude > 1.9f) { wedLove.transform.position += to.normalized * Mathf.Min(to.magnitude - 1.6f, 1.6f * dt); wedLove.transform.rotation = Quaternion.Slerp(wedLove.transform.rotation, Quaternion.LookRotation(to), dt * 6); wedLove.Play("walk", false, true); } else wedLove.Play("idle", false, true); }
            if (L.place == 2) return; var cake = WedW(-4.0f, 4.4f); if (wedCake == 0 && !InCar && Flat(me - cake).magnitude < 1.9f && HoldFor(dt, 1.6f, "shortcake", null)) { wedCake = 1; Save[Need.Hunger] = Mathf.Min(100, Save[Need.Hunger] + 40); Sfx("impactPlate_light_000", 0.6f); NpcLine(wedLove, "Don't you dare put it on my face. Don't you dare. I WILL...", 3.4f); Burst(You.Head, Color.white); }
            if (wedNag < Time.time) { wedNag = Time.time + 8; Avatar best = null; float n = 9; foreach (var g in wedGuests) { float q = Flat(g.transform.position - me).magnitude; if (q < n) { n = q; best = g; } } if (best != null && n < 3.4f) { best.LookAt = me + Vector3.up * 1.6f; HandsOf(best).Set(PocketPet.Gesture.Kind.Talk); NpcLine(best, Pick(new[] { "I cried at the fries part. Don't tell anyone.", "To the two of you!", "I had money on this. I won.", "The cake is lemon. I've had three.", "You clean up well.", "If you hurt them, I know people. You also know people. We'll figure it out." }), 3.4f); } }
        }

        /// Cans on strings and a hand-painted board on the back of whatever you leave in.
        void JustMarried()
        {
            if (MyCar == null || MyCar.Spec.Bike || MyCar.transform.Find("Just married") != null) return; var root = new GameObject("Just married").transform; root.SetParent(MyCar.transform, false); float back = -MyCar.Length / 2; var k = new Kit(); var tin = Shapes.Mat(Shapes.Hex("#C9CDD4"), 0.85f); var str = Shapes.Mat(Shapes.Hex("#F4F1EA"), 0.2f); k.Box(Shapes.Mat(Shapes.Hex("#FBF8F1"), 0.3f), new Vector3(0, 0.86f, back - 0.03f), new Vector3(0.92f, 0.30f, 0.02f), 0, 0.5f, true, true);
            for (int i = 0; i < 6; i++) { float x = -0.6f + i * 0.24f, z = back - 0.55f - i % 3 * 0.28f; k.Tube(str, new Vector3(x * 0.8f, 0.34f, back), new Vector3(x, 0.07f, z), 0.004f, 5); k.Tube(tin, new Vector3(x - 0.05f, 0.055f, z - 0.05f), new Vector3(x + 0.05f, 0.055f, z - 0.05f), 0.036f, 12); } k.Build(root, "Cans"); Jet.Letters(root, new Vector3(0, 0.86f, back - 0.045f), 180, "JUST MARRIED", "#C2405C", 0.88f, 0.2f); Destroy(root.gameObject, 600);
        }
    }
}
