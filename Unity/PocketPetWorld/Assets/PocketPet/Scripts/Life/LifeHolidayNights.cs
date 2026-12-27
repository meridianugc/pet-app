using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The nights themselves: the ball coming down in Maple Park at midnight, fireworks over the bay on the Fourth of July, kids in
    /// costumes at your door on Halloween. And birthdays: yours, your partner's and your friends', on the real day.
    public partial class Life
    {
        // ---------- New Year's ----------

        Transform nyBall; readonly List<UnityEngine.UI.Text> nyWords = new List<UnityEngine.UI.Text>(); int nyCount = -1, nyDone; bool nyRunning; float nyMast = 13; ParticleSystem nyPaper; Light nyLight;
        /// Tests: ten seconds to go, now.
        bool forceCount;

        void MakeBall()
        {
            var c = F(6.4f, -6.4f); c.y = Town.GroundY(c.x, c.z, 0.4f); var root = new GameObject("Midnight").transform; root.SetParent(fair, false); root.SetPositionAndRotation(c, Quaternion.Euler(0, 135, 0)); nyMast = c.y + 12.6f; var steel = Mt("#A9AEB4", 0.75f); var dark = Mt("#1B1D21", 0.4f);
            FolkKit(root, "Mast", k =>
            {
                // Three legs of lattice, a platform for the board, a winch wheel at the top.
                Vector3 Leg(int i, float y) { float a = i * Mathf.PI * 2 / 3, r = Mathf.Lerp(0.85f, 0.12f, y / 13.4f); return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r); }
                for (int i = 0; i < 3; i++) { k.Tube(steel, Leg(i, 0), Leg(i, 13.4f), 0.045f, 8); k.Cyl(dark, Leg(i, 0), 0.16f, 0.06f, 12); for (int s = 0; s < 14; s++) { float y = s * 0.957f; k.Tube(steel, Leg(i, y), Leg((i + 1) % 3, y + 0.957f), 0.018f, 5, false); k.Tube(steel, Leg(i, y + 0.957f), Leg((i + 1) % 3, y + 0.957f), 0.018f, 5, false); } } k.Tube(dark, new Vector3(-0.05f, 13.5f, 0), new Vector3(0.05f, 13.5f, 0), 0.16f, 18); k.Tube(dark, new Vector3(0, 13.4f, 0), new Vector3(0, 13.4f, 0.62f), 0.03f, 8);
                foreach (int e in new[] { -1, 1 }) { k.Box(dark, new Vector3(0, 2.75f, e * 0.80f), new Vector3(3.5f, 1.5f, 0.12f), 0, 0.5f, true, true); k.Box(steel, new Vector3(0, 3.53f, e * 0.80f), new Vector3(3.6f, 0.07f, 0.18f), 0, 0.5f, true, true); k.Box(steel, new Vector3(0, 1.97f, e * 0.80f), new Vector3(3.6f, 0.07f, 0.18f), 0, 0.5f, true, true); foreach (int s in new[] { -1, 1 }) k.Box(steel, new Vector3(s * 1.77f, 2.75f, e * 0.80f), new Vector3(0.07f, 1.62f, 0.18f)); for (int i = 0; i < 22; i++) foreach (float y in new[] { 3.45f, 2.05f }) Orb(k, Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#FFE08A" : "#FFFFFF")), new Vector3(-1.68f + i * 0.16f, y, e * 0.875f), 0.026f, 6); }
            }); nyWords.Clear(); foreach (int e in new[] { -1, 1 }) { var t = Print(root, new Vector3(0, 2.75f, e * 0.868f), "11:59", "#FFD86B", 3.3f, 1.15f); if (e < 0) t.transform.parent.localRotation = Quaternion.identity; nyWords.Add(t); }
            nyBall = new GameObject("The ball").transform; nyBall.SetParent(root, false); FolkKit(nyBall, "Ball", k =>
            {
                // Triangles of cut glass, every one lit a little differently.
                string[] tone = { "#FFFFFF", "#BFE3FF", "#FFE9B8", "#FFC4E1", "#C9D4FF" }; const int U = 10, W = 18; Vector3 P(int i, int j) { float a = (i / (float)U - 0.5f) * Mathf.PI, o = (j + (i % 2) * 0.5f) * Mathf.PI * 2 / W; return new Vector3(Mathf.Cos(o) * Mathf.Cos(a), Mathf.Sin(a), Mathf.Sin(o) * Mathf.Cos(a)) * 0.72f; }
                void T(Vector3 a, Vector3 b, Vector3 c2, int n) { var mid = (a + b + c2) / 3; if (Vector3.Dot(Vector3.Cross(b - a, c2 - a), mid) < 0) (b, c2) = (c2, b); var m = Shapes.Glow(Color.Lerp(Shapes.Hex(tone[n % 5]), Color.black, (n * 7 % 5) * 0.09f)); var tip = mid * 1.05f; k.Tri(m, a, b, tip, Vector2.zero, Vector2.zero, Vector2.zero); k.Tri(Shapes.Glow(Shapes.Hex(tone[(n + 2) % 5])), b, c2, tip, Vector2.zero, Vector2.zero, Vector2.zero); k.Tri(m, c2, a, tip, Vector2.zero, Vector2.zero, Vector2.zero); }
                for (int i = 0; i < U; i++) for (int j = 0; j < W; j++) { if (i % 2 == 0) { T(P(i, j), P(i, j + 1), P(i + 1, j), i * 5 + j); T(P(i, j + 1), P(i + 1, j + 1), P(i + 1, j), i * 3 + j * 2); } else { T(P(i, j), P(i, j + 1), P(i + 1, j + 1), i * 5 + j); T(P(i, j), P(i + 1, j + 1), P(i + 1, j), i * 3 + j * 2); } } k.Tube(dark, new Vector3(0, 0.7f, 0), new Vector3(0, 0.95f, 0), 0.05f, 8); k.Ring(steel, new Vector3(0, 0.90f, 0), 0.09f, 0.05f, 14);
            }); nyBall.localPosition = new Vector3(0, 12.4f, 0.62f); nyLight = new GameObject("Glow").AddComponent<Light>(); nyLight.transform.SetParent(nyBall, false); nyLight.transform.localPosition = new Vector3(0, -0.2f, 1.2f); nyLight.type = LightType.Point; nyLight.color = Shapes.Hex("#DCE9FF"); nyLight.range = 14; nyLight.intensity = 2.2f; nyLight.shadows = LightShadows.None; FairSolid(c, 1.9f, 1.9f);
        }

        void NewYearTick(float hour)
        {
            if (Season.Plain) return; if (nyBall != null) { nyBall.Rotate(0, 16 * Time.deltaTime, 0, Space.Self); if (nyCount < 0) { string w = hour >= 12 ? Clock12(Save.minute) : (Season.Now.Month == 1 ? Season.Now.Year : Season.Now.Year + 1).ToString(); if (nyWords.Count > 0 && nyWords[0].text != w) foreach (var t in nyWords) t.text = w; if (hour >= 6 && hour < 23.9f) nyBall.localPosition = new Vector3(0, 12.4f, 0.62f); } }
            if (nyRunning) return; var now = Season.Now; bool real = Season.Force == null && now.Month == 12 && now.Day == 31 && now.Hour == 23 && now.Minute == 59 && now.Second >= 50, game = Season.NewYearsEve && Save.minute >= 1440 - 10.5f / 30 && nyDone != Save.day; if (!real && !game && !forceCount) return; forceCount = false; nyDone = Save.day; nyRunning = true; StartCoroutine(CountDown(real));
        }
        static string Clock12(float minute) { int m = Mathf.FloorToInt(minute) % 1440, h = m / 60 % 12; return (h == 0 ? 12 : h) + ":" + (m % 60).ToString("00"); }

        IEnumerator CountDown(bool real)
        {
            bool outside = !Inside && Abroad.Here == null && !Underground; var top = 12.4f; for (float t = 0; t < 10; t += Time.deltaTime)
            {
                int n = 10 - Mathf.FloorToInt(t); if (n != nyCount) { nyCount = n; foreach (var w in nyWords) if (w != null) w.text = n.ToString(); if (!InFight) { Hud.Say(n.ToString(), Hud.Gold, 0.95f); Haptics.Hit(0.2f); } if (outside && fairgoers.Count > 0 && Flat(You.transform.position - FairAt).magnitude < 40) NpcLine(fairgoers[n % fairgoers.Count].A, new[] { "ONE!", "TWO!", "THREE!", "FOUR!", "FIVE!", "SIX!", "SEVEN!", "EIGHT!", "NINE!", "TEN!" }[Mathf.Clamp(n - 1, 0, 9)], 0.95f); }
                if (nyBall != null) nyBall.localPosition = new Vector3(0, Mathf.Lerp(top, 4.6f, t / 10), 0.62f); yield return null;
            }
            int year = real || Season.Now.Month == 12 ? Season.Now.Year + 1 : Season.Now.Year; nyCount = 0; foreach (var w in nyWords) if (w != null) w.text = year.ToString(); if (!InFight) Hud.Say("Happy New Year!", Hud.Gold, 5); if (!Shooting) RadioHears("new year", year.ToString()); var cheer = Resources.Load<AudioClip>("PocketPet/Holiday/cheer"); if (cheer != null && outside) PlayClip(cheer, Flat(You.transform.position - FairAt).magnitude < 60 ? 0.9f : 0.35f);
            if (outside) { nyPaper = PaperRain(Flat(You.transform.position - FairAt).magnitude < 60 ? F(3, -3, 9) : You.transform.position + Vector3.up * 7); } var love = Love; if (love != null) { bool with = love.Made && love.Out && Flat(love.Look.transform.position - You.transform.position).magnitude < 14; if (with) { NpcLine(love.Look, "Happy New Year. Come here.", 3.5f); love.B.romance = Mathf.Min(100, love.B.romance + 6); } else if (Save.First("nylove" + year)) Notify("newyear", love.P.First, "Happy New Year!! I want you in every photo of this one.", "You too", () => { love.B.romance = Mathf.Min(100, love.B.romance + 3); }, 7); }
            // A minute of it, over the park and over the bay.
            float next = 0; for (float t = 0; t < 60; t += Time.deltaTime) { if ((next -= Time.deltaTime) <= 0) { next = t < 6 || t > 52 ? UnityEngine.Random.Range(0.10f, 0.3f) : UnityEngine.Random.Range(0.35f, 0.9f); var me = Rig.Focus; if (Abroad.Here == null && !Underground) { bool park = Flat(me - FairAt).magnitude < 420; Shell(park ? F(UnityEngine.Random.Range(-50f, 45f), UnityEngine.Random.Range(-85f, -50f), UnityEngine.Random.Range(34f, 62f)) : me + Quaternion.Euler(0, Rig.Yaw + UnityEngine.Random.Range(-45f, 45f), 0) * Vector3.forward * UnityEngine.Random.Range(90f, 170f) + Vector3.up * UnityEngine.Random.Range(40f, 80f), UnityEngine.Random.Range(1.3f, 2.1f)); } } yield return null; }
            nyCount = -1; nyRunning = false; if (nyPaper != null) { nyPaper.Stop(); Destroy(nyPaper.gameObject, 9); nyPaper = null; } foreach (var g in fairgoers) { if (g.A == null) continue; HandsOf(g.A).Set(PocketPet.Gesture.Kind.None); g.A.LookAt = null; }
        }

        static ParticleSystem PaperRain(Vector3 at, float wide = 22, float rate = 70)
        {
            var go = new GameObject("Paper"); go.transform.position = at; var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = ps.main; m.loop = true; m.duration = 5; m.startLifetime = 7; m.startSpeed = 0.5f; m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f); m.gravityModifier = 0.09f; m.maxParticles = 520; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); m.startColor = new ParticleSystem.MinMaxGradient(new Gradient { mode = GradientMode.Fixed, colorKeys = new[] { new GradientColorKey(Shapes.Hex("#F2C230"), 0.25f), new GradientColorKey(Shapes.Hex("#E8476A"), 0.5f), new GradientColorKey(Shapes.Hex("#F4F1EA"), 0.75f), new GradientColorKey(Shapes.Hex("#2F9BD6"), 1) } }) { mode = ParticleSystemGradientMode.RandomColor };
            var e = ps.emission; e.rateOverTime = rate; var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(wide, 0.5f, wide); var n = ps.noise; n.enabled = true; n.strength = 0.6f; var r = ps.rotationOverLifetime; r.enabled = true; r.z = new ParticleSystem.MinMaxCurve(-4, 4); go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle"); ps.Play(); return ps;
        }

        // ---------- Fireworks ----------

        static readonly string[] ShellHues = { "#FF5A5F", "#FFD166", "#3DDC97", "#6FB6FF", "#E86AC0", "#FFFFFF", "#B58CFF" };
        /// One shell: the light first, the bang when it gets to you.
        void Shell(Vector3 at, float big = 1) { var hue = Shapes.Hex(ShellHues[UnityEngine.Random.Range(0, ShellHues.Length)]); Firework(at, hue, big); if (UnityEngine.Random.value < 0.35f) Firework(at + UnityEngine.Random.insideUnitSphere * 4, Shapes.Hex(ShellHues[UnityEngine.Random.Range(0, ShellHues.Length)]), big * 0.7f); StartCoroutine(Bang((at - Rig.Cam.transform.position).magnitude)); }
        IEnumerator Bang(float d) { yield return new WaitForSeconds(d / 343f); var c = Resources.Load<AudioClip>("PocketPet/Holiday/firework_" + UnityEngine.Random.Range(1, 7)); if (c != null) PlayClip(c, Mathf.Clamp(95 / Mathf.Max(60, d), 0.06f, 0.9f) * (Inside ? 0.3f : 1)); }

        float bayNext;
        /// The Fourth of July: a show from barges in the bay, ending in one long roar.
        void BayShow()
        {
            if (!Season.July4 || Abroad.Here != null || Underground || Save.minute < 21 * 60 || Save.minute > 22 * 60 + 15) return; var me = Rig.Focus; var barge = new Vector3(Town.BayW - 60, 0, -40); if (Flat(me - barge).magnitude > 1100 || (bayNext -= Time.deltaTime) > 0) return;
            bool finale = Save.minute > 22 * 60 + 10; bayNext = finale ? UnityEngine.Random.Range(0.08f, 0.22f) : UnityEngine.Random.Range(0.45f, 1.5f); Shell(barge + new Vector3(UnityEngine.Random.Range(-14f, 14f), UnityEngine.Random.Range(48f, 92f), UnityEngine.Random.Range(-150f, 150f)), UnityEngine.Random.Range(2.1f, 3.2f)); if (Save.First("bayshow" + Season.Now.Year)) Toast("Fireworks over the bay! Every night from the 3rd to the 5th, 9 PM.");
        }

        // ---------- People at your door ----------

        class Callers { public readonly List<Avatar> Who = new List<Avatar>(); public Transform Root; public Thing Tap; public bool Party, Served, Leaving; public float T; public int Stage; public GameObject Cake; public ParticleSystem Paper; }
        Callers porch; float callersNext = -1; int treated; Transform eggs; int partyYear;
        static readonly Vector3[] PorchSpots = { new Vector3(5.5f, 0, -2.3f), new Vector3(4.6f, 0, -2.7f), new Vector3(6.4f, 0, -2.7f), new Vector3(5.5f, 0, -3.6f) };

        void TreatersTick(float hour)
        {
            bool home = Home != null && Flat(You.transform.position - Home.FrontDoor).magnitude < 24 && !InCar && Abroad.Here == null && !Underground;
            if (porch == null)
            {
                if (!home || Hud.Busy || InFight || guest != null) return; bool bday = IsMyBirthday && hour > 10 && hour < 21 && partyYear != Season.Now.Year && !Save.firsts.Contains("party" + Season.Now.Year);
                if (bday) { partyYear = Season.Now.Year; Save.First("party" + Season.Now.Year); porch = Come(true); return; }
                if (!Season.HalloweenNight || hour < 17.3f || hour > 21) return; if (callersNext < 0) callersNext = Shooting ? 0 : UnityEngine.Random.Range(8f, 40f); if ((callersNext -= Time.deltaTime) > 0) return; callersNext = -1; porch = Come(false); return;
            }
            var c = porch; float dt = Time.deltaTime; c.T += dt; bool all = true;
            for (int i = 0; i < c.Who.Count; i++)
            {
                var a = c.Who[i]; if (a == null || Scared.On(a)) { c.Leaving = true; continue; } var goal = c.Leaving ? new Vector3(-18 - i * 0.8f, 0, -8.6f) : PorchSpots[i % 4]; var at = a.transform.position; if (!c.Leaving && at.z < -7.2f) goal = Mathf.Abs(at.x - 5.5f) > 0.5f ? new Vector3(5.5f, 0, -8.6f + i * 0.2f) : new Vector3(5.5f, 0, -6.6f); else if (c.Leaving && at.z > -7.9f) goal = Mathf.Abs(at.x - 5.5f) > 0.45f && at.z > -4.6f ? new Vector3(5.5f, 0, -4.8f) : new Vector3(5.5f, 0, -8.6f); var to = Flat(goal - at);
                if (to.magnitude > 0.12f) { all = false; float pace = c.Party ? 1.2f : c.Leaving ? 1.9f : 1.5f; var p = at + to.normalized * Mathf.Min(to.magnitude, pace * dt * (1 - i * 0.05f)); p.y = Town.GroundY(p.x, p.z, 0.5f); a.transform.SetPositionAndRotation(p, Quaternion.RotateTowards(a.transform.rotation, Quaternion.LookRotation(to), 420 * dt)); a.Play(pace > 1.7f ? "run" : "walk", false, true); }
                else if (!c.Leaving) { a.Play("idle", false, true); a.transform.rotation = Quaternion.RotateTowards(a.transform.rotation, Quaternion.identity, 300 * dt); a.LookAt = You.Head; }
            }
            if (c.Cake != null && c.Who[0] != null) { var f = c.Who[0].transform; HandsOf(c.Who[0]).Set(PocketPet.Gesture.Kind.Carry, f.position + f.forward * 0.36f + Vector3.up * 1.05f); c.Cake.transform.SetPositionAndRotation(f.position + f.forward * 0.40f + Vector3.up * 1.02f, f.rotation); }
            if (c.Leaving) { if (all || c.T > 45) { Destroy(c.Root.gameObject); if (c.Cake != null) Destroy(c.Cake); if (c.Paper != null) { c.Paper.Stop(); Destroy(c.Paper.gameObject, 8); } porch = null; callersNext = UnityEngine.Random.Range(50f, 130f); } return; }
            if (c.Stage == 0 && all) { c.Stage = 1; c.T = 0; Sfx("impactPlank_medium_000", 0.6f); if (c.Party) { foreach (var a in c.Who) HandsOf(a).Set(PocketPet.Gesture.Kind.Clap); NpcLine(c.Who[0], "Happy birthday to youuu!", 4); Hud.Say("There's singing at your front door", Hud.Gold, 4); } else { NpcLine(c.Who[0], "Trick or treat!", 3.5f); Hud.Say("Trick-or-treaters at the front door", Hud.Gold, 3); } c.Tap.Stand = new Vector3(5.5f, 0, -1.15f); c.Tap.Face = 180; }
            if (c.Stage == 1 && c.T > (c.Party ? 180 : 32) && !c.Served) { c.Stage = 2; c.T = 0; c.Leaving = true; Destroy(c.Tap); if (!c.Party) { NpcLine(c.Who[0], OneOf("Trick it is!", "You had your chance!"), 3); Eggs(); } }
            if (c.Served && c.T > (c.Party ? 40 : 3.5f)) { c.Leaving = true; c.T = 0; }
        }

        Callers Come(bool party)
        {
            var c = new Callers { Party = party }; c.Root = new GameObject(party ? "Birthday crowd" : "Trick-or-treaters").transform; c.Root.SetParent(Town.transform, false); int seed = Save.day * 7 + treated * 13 + Mathf.FloorToInt(Save.minute);
            if (party)
            {
                var close = new List<Townie>(townies); close.Sort((x, y) => ((y.B.partner ? 500 : 0) + y.B.friend).CompareTo((x.B.partner ? 500 : 0) + x.B.friend)); for (int i = 0; i < 4 && i < close.Count; i++) { var p = close[i].P; var a = Avatar.Spawn(c.Root, p.Model, p.Skin, p.Hair, p.Top, p.Bottom, p.First); a.AutoLook = false; a.transform.position = new Vector3(-14 - i * 0.9f, 0, -8.6f); Costume.On(a, Costume.Kind.Party); c.Who.Add(a); }
                c.Cake = MakeCake();
            }
            else for (int i = 0; i < 3; i++) { var a = Avatar.Spawn(c.Root, i % 2 == 0 ? "Casual3_Male" : "Casual2_Female", (seed + i * 2) % 6, (seed + i) % 6, (seed + i * 3) % 10, i, "Trick-or-treater"); a.AutoLook = false; a.transform.position = new Vector3(-14 - i * 0.9f, 0, -8.6f); Smaller.On(a, 6 + (seed + i * 3) % 5); Costume.On(a, (Costume.Kind)(1 + (seed + i * 2) % 7)); c.Who.Add(a); }
            var tap = c.Who[0].gameObject.AddComponent<Thing>(); tap.Id = party ? "birthday" : "treaters"; tap.Title = party ? "Your birthday cake" : "Trick-or-treaters"; tap.Stand = new Vector3(5.5f, 0, -1.15f); tap.Face = 180; if (!c.Who[0].TryGetComponent<Collider>(out _)) { var cap = c.Who[0].gameObject.AddComponent<CapsuleCollider>(); cap.center = Vector3.up * 0.9f; cap.height = 1.8f; cap.radius = 0.4f; } c.Tap = tap;
            if (party) tap.Add(new Act { Name = "Blow out the candles", Minutes = 3, Main = Need.Fun, Gain = 900, Also = new[] { (Need.Social, 900f) }, Line = "I'm not telling you what I wished for.", OnDone = l => l.BlowOut(c) });
            else { tap.Add(new Act { Name = "Hand out candy · $3", Cost = 3, Minutes = 1, Main = Need.Social, Gain = 120, Line = "Great costumes! Take two.", OnDone = l => l.Treated(c, false) }); tap.Add(new Act { Name = "Full-size candy bars · $15", Cost = 15, Minutes = 1, Main = Need.Social, Gain = 240, Line = "Full size. Tell your friends.", OnDone = l => l.Treated(c, true) }); } return c;
        }

        void Treated(Callers c, bool big) { if (c.Served) return; c.Served = true; c.T = 0; treated++; foreach (var a in c.Who) if (a != null) HandsOf(a).Set(big ? PocketPet.Gesture.Kind.Clap : PocketPet.Gesture.Kind.Wave); NpcLine(c.Who[0], big ? "FULL SIZE! This is the best house!" : "Thank you! Happy Halloween!", 3); Save[Need.Fun] += big ? 10 : 5; if (big) RadioHears("halloween", "a certain house on Maple Lane"); }

        void BlowOut(Callers c)
        {
            if (c.Served) return; c.Served = true; c.T = 0; foreach (Transform t in c.Cake.transform) if (t.name == "Flames") t.gameObject.SetActive(false); c.Paper = PaperRain(new Vector3(5.5f, 5.5f, -3), 7, 45); var cheer = Resources.Load<AudioClip>("PocketPet/Holiday/cheer"); if (cheer != null) PlayClip(cheer, 0.55f); int gift = 0; foreach (var t in townies) if (t.B.partner || t.B.friend >= 25) gift += t.B.partner ? 500 : 100; gift = Mathf.Max(100, gift); Earn(gift, "Birthday cards"); NpcLine(c.Who[Mathf.Min(1, c.Who.Count - 1)], OneOf("Speech! Speech!", "You don't look a day older. Two, maybe.", "Cut me a corner piece."), 3.5f);
        }

        GameObject MakeCake()
        {
            var g = new GameObject("Cake"); g.transform.SetParent(Town.transform, false); FolkKit(g.transform, "Cake", k =>
            {
                k.Cyl(Mt("#E9EDF0", 0.7f), Vector3.zero, 0.19f, 0.012f, 26); foreach (var (y, r, hh, hex) in new[] { (0.012f, 0.155f, 0.085f, "#F7E6EC"), (0.097f, 0.105f, 0.07f, "#F3B8C9") }) { k.Cyl(Mt(hex, 0.35f), Vector3.up * y, r, hh, 28); int n = Mathf.RoundToInt(r * 130); for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; var o = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); Orb(k, Mt("#FFFFFF", 0.35f), o + Vector3.up * y, 0.013f, 7); Orb(k, Mt("#FFFFFF", 0.35f), o * 0.94f + Vector3.up * (y + hh), 0.012f, 7); } } for (int i = 0; i < 26; i++) { float a = i * 2.399f; Orb(k, Mt(new[] { "#E8476A", "#F2C230", "#2F9BD6", "#58B368" }[i % 4], 0.6f), new Vector3(Mathf.Cos(a) * 0.156f, 0.03f + (i * 7 % 10) * 0.006f, Mathf.Sin(a) * 0.156f), 0.006f, 5); }
                for (int i = 0; i < 9; i++) { var p = Spot(i); k.Tube(Mt(i % 2 == 0 ? "#2F9BD6" : "#F2C230", 0.4f), p, p + Vector3.up * 0.06f, 0.0045f, 7); }
            }); FolkKit(g.transform, "Flames", k => { for (int i = 0; i < 9; i++) { var p = Spot(i) + Vector3.up * 0.066f; k.Tube(Shapes.Glow(Shapes.Hex("#FFB23E")), p, p + Vector3.up * 0.008f, 0.001f, 6, false, 0.0045f); k.Tube(Shapes.Glow(Shapes.Hex("#FFE9A8")), p + Vector3.up * 0.008f, p + Vector3.up * 0.026f, 0.0045f, 6, false, 0.0004f); } }); return g;
            static Vector3 Spot(int i) { float a = i * Mathf.PI * 2 / 8; float r = i == 8 ? 0 : 0.075f; return new Vector3(Mathf.Cos(a) * r, 0.166f, Mathf.Sin(a) * r); }
        }

        /// Egg on the front of the house, there until you scrub it off.
        void Eggs()
        {
            if (eggs != null || Home == null) return; Sfx("impactSoft_medium_000", 0.7f); eggs = new GameObject("Egg").transform; eggs.SetParent(Town.transform, false); eggs.position = Home.FrontDoor + new Vector3(0, 0, 0.48f); var rng = new System.Random(Save.day); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            FolkKit(eggs, "Egg", k => { for (int i = 0; i < 5; i++) { var p = new Vector3(R(-1.9f, 1.9f), R(0.9f, 2.3f), -0.03f - i * 0.0012f); if (Mathf.Abs(p.x) < 0.5f) p.x += p.x < 0 ? -0.5f : 0.5f; void Blot(Material m, float r, float z, float run) { var c = p + new Vector3(0, 0, z); int n = 22; Vector3 P(int j) { float a = j * Mathf.PI * 2 / n, w = r * (1 + 0.28f * Mathf.Sin(a * 5 + i) + 0.14f * Mathf.Sin(a * 9 + i * 2)); return c + new Vector3(Mathf.Cos(a) * w, Mathf.Sin(a) * w, 0); } for (int j = 0; j < n; j++) { k.Tri(m, c, P(j + 1), P(j), Vector2.zero, Vector2.zero, Vector2.zero); k.Tri(m, c, P(j), P(j + 1), Vector2.zero, Vector2.zero, Vector2.zero); } for (int j = 0; j < 3; j++) k.Box(m, c + new Vector3((j - 1) * r * 0.5f, -r - run * (0.5f + j % 2 * 0.4f) / 2, 0), new Vector3(r * 0.16f, run * (0.7f + j % 2 * 0.5f), 0.002f)); } Blot(Mt("#EFEADF", 0.85f), 0.13f, 0, 0.24f); Blot(Mt("#E9A21E", 0.85f), 0.055f, -0.004f, 0.15f); } });
            var tap = eggs.gameObject.AddComponent<Thing>(); tap.Id = "egg"; tap.Title = "Egg on your house"; tap.Stand = Home.FrontDoor + new Vector3(-1.3f, 0, -0.9f); tap.Face = 0; var box = eggs.gameObject.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.5f, -0.1f); box.size = new Vector3(4, 1.7f, 0.2f); tap.Add(new Act { Name = "Scrub the egg off", Minutes = 12, Move = "Wipe", Main = Need.Fun, Gain = -20, Line = "Kids today. Good arm, though.", OnDone = l => { if (l.eggs != null) Destroy(l.eggs.gameObject); l.eggs = null; } });
        }

        // ---------- Birthdays ----------

        static readonly string[] Months = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };
        static readonly string[] MonthArt = { "snowflake", "red-heart", "seedling", "umbrella-with-rain-drops", "tulip", "sun", "sparkles", "sunflower", "backpack", "jack-o-lantern", "mushroom", "evergreen-tree" };
        static readonly int[] MonthDays = { 31, 29, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 };
        bool IsMyBirthday => !Season.Plain && Save.birthday == Season.Now.Month * 100 + Season.Now.Day; int birthdaySeen = -1; float bdayClock;

        /// Everybody has one, the same every year.
        static int BirthdayOf(string id) { unchecked { uint h = 2166136261; foreach (char c in id) h = (h ^ c) * 16777619; var d = new DateTime(2025, 1, 1).AddDays(h % 365); return d.Month * 100 + d.Day; } }
        static string DayWords(int when) => Months[when / 100 - 1] + " " + when % 100;

        /// Your birthday, off a dial: the month, about when, and the day.
        public void PickBirthday()
        {
            var months = new List<RadialDial.Item>(); for (int i = 0; i < 12; i++) { int m = i; months.Add(new RadialDial.Item { Label = Months[i], Icon = MonthArt[i], Current = Save.birthday / 100 == i + 1, Pick = () => Days(m) }); } Hud.OpenDial("When's your birthday?", months, new RadialDial.Options { Icon = "shortcake" });
            void Days(int m) { var part = new List<RadialDial.Item>(); int n = MonthDays[m]; for (int a = 1; a <= n; a += 8) { int from = a, to = Mathf.Min(n, a + 7); part.Add(new RadialDial.Item { Label = from + " to " + to, Icon = MonthArt[m], Pick = () => Day(m, from, to) }); } Hud.OpenDial(Months[m], part, new RadialDial.Options { Icon = MonthArt[m] }); }
            void Day(int m, int from, int to) { var days = new List<RadialDial.Item>(); for (int d = from; d <= to; d++) { int day = d; days.Add(new RadialDial.Item { Label = d.ToString(), Icon = "shortcake", Pick = () => { Save.birthday = (m + 1) * 100 + day; Hud.Say(DayWords(Save.birthday) + ". People will remember", Hud.Gold, 4); } }); } Hud.OpenDial(Months[m] + " " + from + " to " + to, days, new RadialDial.Options { Icon = "shortcake" }); }
        }

        void BirthdayTick(float hour)
        {
            if (Season.Plain || (bdayClock -= Time.deltaTime) > 0) return; bdayClock = 3; if (Hud.Busy || InFight || hour < 8 || hour > 22) return; var now = Season.Now; int today = now.Month * 100 + now.Day; var tm = now.AddDays(1); int tomorrow = tm.Month * 100 + tm.Day;
            if (Save.birthday == 0 && Save.day >= 2 && Save.First("birthdayask")) { var asks = Love ?? townies.Find(t => t.B.met); Notify("bday", asks != null ? asks.P.First : "Maple City Hall", asks != null ? "Wait. I don't even know when your birthday is." : "Your ID card is missing a birthday.", "Tell them", PickBirthday, 9); return; }
            if (birthdaySeen == today) return; birthdaySeen = today;
            if (IsMyBirthday && Save.First("mybday" + now.Year)) { var love = Love; Notify("bday", love != null ? love.P.First : "Maple City", love != null ? "HAPPY BIRTHDAY!! Go home. Don't ask questions. Just go home." : "Happy birthday! Word is there's something waiting at your front door.", "On my way", () => SetWaypoint(Home.FrontDoor, "Home"), 9); }
            foreach (var t in townies)
            {
                if (!t.B.met || !t.B.partner && !t.B.dating && t.B.friend < 25) continue; int b = BirthdayOf(t.P.Id); var who = t; if (b == tomorrow && Save.First("bdaysoon" + t.P.Id + now.Year)) { Notify("bday" + t.P.Id, "Reminder", t.P.First + "'s birthday is tomorrow, " + DayWords(b) + ". A present wouldn't hurt.", "Got it", null, 7); return; }
                if (b == today && Save.First("bday" + t.P.Id + now.Year)) { Notify("bday" + t.P.Id, "Reminder", "Today is " + t.P.First + "'s birthday.", "Text them", () => { Bump(who, 5, who.B.partner ? 3 : 0, "You remembered! Thank you!!"); Hud.Say(who.P.First + ": you remembered!", Hud.Gold, 3); }, 8); return; }
                // Your own partner, and nothing at all from you: they noticed.
                int y = now.AddDays(-1).Month * 100 + now.AddDays(-1).Day; if (b == y && t.B.partner && !Save.firsts.Contains("gave" + t.P.Id + now.Year) && Save.First("bdaymiss" + t.P.Id + now.Year)) { t.B.romance = Mathf.Max(20, t.B.romance - 8); Notify("bday" + t.P.Id, t.P.First, "It was my birthday yesterday. It's fine. It's not fine, but it's fine.", "I'm sorry", () => { who.B.romance = Mathf.Min(100, who.B.romance + 3); }, 8); return; }
            }
        }

        /// For the dial you get when you talk to somebody: something wrapped, if it's their day or the season for it.
        (string, string, bool, Action)? PresentFor(Townie t)
        {
            if (Season.Plain) return null; var now = Season.Now; bool bday = BirthdayOf(t.P.Id) == now.Month * 100 + now.Day, xmas = Season.Dressed == Season.Day.Christmas; if (!bday && !xmas && Save.presents <= 0) return null; string key = "gave" + t.P.Id + now.Year; bool have = Save.presents > 0; int cost = have ? 0 : 60; bool again = Save.firsts.Contains((bday ? "" : "x") + key);
            return (bday ? "Birthday present" : "Give a present", again ? "They loved the last one" : have ? "Wrapped, " + Save.presents + " on hand" : "$60  ·  picked out just now", !again && (have || CanBuy(Save, 60)), () => Talk(t, "Give a present", 8, bday ? "Happy birthday. Open it." : "I saw this and thought of you.", () => { if (have) Save.presents--; Save.First((bday ? "" : "x") + key); Bump(t, bday ? 18 : 12, t.B.romance >= 10 ? bday ? 14 : 8 : 0, OneOf("You didn't have to! ...I'm so glad you did.", "Is this... how did you know?", "I'm never taking this off.")); }, cost));
        }
    }
}
