using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// London Albion, the football club you can own. There's a home match every Saturday at three: come and watch and it's
    /// really played, with a full house round it; stay away and you read how it went. Buy the club, sign players, and it
    /// climbs: better sides win more, and a winning side fills the ground.
    public partial class Life
    {
        const int AlbionPrice = 18000000, AlbionKick = 15 * 60, AlbionLong = 105, AlbionTop = 10;
        static readonly string[] AlbionFoes = { "Northgate Rovers", "Mersey Town", "Tyne City", "Forest Vale", "Wessex United", "Black Country FC", "Humber Athletic", "Kingsbridge" };
        static readonly string[] AlbionSigned = { "a young goalkeeper with hands like shovels", "a left back who never stops running", "a midfielder who sees everything", "a striker from Milan", "a winger from Rio", "a captain who's won it all", "the best number ten in Europe", "a defender nobody gets past", "last season's top scorer" };
        static int AlbionSign(LifeSave s) => 1500000 * Mathf.Max(1, s.albion);
        static string AlbionFoe(int day) => AlbionFoes[Mathf.Abs(day / 7) % AlbionFoes.Length];
        static bool AlbionDay(int day) => day % 7 == 6;

        void WireAlbion(Abroad.Land land)
        {
            var at = London.Pitch + new Vector3(0, 0, 65.6f); at.y = 0; var t = SpotThing(land.Root, "albion", "London Albion", new Aurelia.DoorSpot { Door = at, Stand = at + Vector3.forward * 1.3f, Face = 180, Ok = true }, new Vector3(3, 2.8f, 1.2f));
            t.Add(new Act { Name = "How's the club doing?", Minutes = 0, OnDone = l => l.Toast(l.AlbionNews()) });
            t.Add(new Act { Name = "Buy the club · $" + AlbionPrice.ToString("N0"), Minutes = 5, Line = "I'll take the club. And a scarf.", Blocked = s => s.albion > 0 ? "It's yours" : !CanBuy(s, AlbionPrice) ? ShortBy(s, AlbionPrice) : null, OnDone = l => l.AlbionBuy() });
            t.Add(new Act { Name = "Sign a player", Minutes = 10, Line = "Get me their agent.", Blocked = s => s.albion < 1 ? "You don't own the club" : s.albion >= AlbionTop ? "There's nobody better left to sign" : !CanBuy(s, AlbionSign(s)) ? ShortBy(s, AlbionSign(s)) : null, OnDone = l => l.AlbionGet() });
            t.Add(new Act { Name = "Pie at the ground · $5", Minutes = 5, Cost = 5, Main = Need.Hunger, Gain = 26, Also = new[] { (Need.Fun, 8f) }, Line = "Careful, it's lava in there." });
        }

        string AlbionNews()
        {
            int to = (6 - Save.day % 7 + 7) % 7; string next = to == 0 && Save.minute < AlbionKick + AlbionLong ? "Today at three: " + AlbionFoe(Save.day) + "." : "Next home match: Saturday at three."; if (Save.albion < 1) return "London Albion: the ground's old, the fans are loud and the owner wants out for $" + AlbionPrice.ToString("N0") + ". " + next;
            return "Your side is " + Save.albion + " of " + AlbionTop + " strong. Won " + Save.albionWon + " of " + Save.albionPlayed + ". " + next + (Save.albion < AlbionTop ? " The next signing costs $" + AlbionSign(Save).ToString("N0") + "." : "");
        }

        void AlbionBuy()
        {
            if (Save.albion > 0 || !CanBuy(Save, AlbionPrice)) return; PayBusiness(AlbionPrice, "London Albion"); Save.albion = 1; Save.albionDay = AlbionDay(Save.day) && Save.minute > AlbionKick ? Save.day : Save.day - 1; Sfx("jingle_skill", 0.8f); Burst(You.Head, Shapes.Hex("#8E1F3A")); Toast("London Albion is yours! Home match every Saturday at three. Sign players and watch them climb."); RadioHears("bought a football club", "London Albion"); if (!Shooting) Save.Write();
        }

        void AlbionGet() { int price = AlbionSign(Save); if (Save.albion < 1 || Save.albion >= AlbionTop || !CanBuy(Save, price)) return; PayBusiness(price, "London Albion signing"); string who = AlbionSigned[(Save.albion - 1) % AlbionSigned.Length]; Save.albion++; Sfx("jingle_skill", 0.6f); Toast("You signed " + who + ". Your side's " + Save.albion + " of " + AlbionTop + " strong."); if (!Shooting) Save.Write(); }

        /// How often one of your shots goes in against one of theirs. An unowned club is an average one.
        float AlbionEdge => 0.75f + 0.09f * Mathf.Max(1, Save.albion);

        void AlbionTick()
        {
            AlbionMatch(); if (Save.albion < 1) return;
            // The last Saturday that's over and hasn't been counted yet.
            int last = Save.day - (Save.day % 7 + 1) % 7; if (last == Save.day && Save.minute < AlbionKick + AlbionLong) last -= 7; if (last <= Save.albionDay || last < 0) return;
            if (match != null) return; int us = 0, them = 0; for (int i = 0; i < 9; i++) { if (UnityEngine.Random.value < 0.2f * AlbionEdge) us++; if (UnityEngine.Random.value < 0.2f / AlbionEdge) them++; } AlbionPaid(last, us, them);
        }

        void AlbionPaid(int day, int us, int them)
        {
            if (day <= Save.albionDay) return; Save.albionDay = day; Save.albionPlayed++; bool won = us > them; if (won) Save.albionWon++; float full = Mathf.Clamp(0.5f + Save.albion * 0.045f + (won ? 0.05f : 0), 0, 1); int take = Mathf.RoundToInt((90000 + Save.albion * 62000) * full) + (won ? 40000 : us == them ? 15000 : 0);
            Earn(take, "London Albion"); Toast("London Albion " + us + ", " + AlbionFoe(day) + " " + them + (won ? ". Get in! " : us == them ? ". A point each. " : ". Not our day. ") + "Your club took $" + take.ToString("N0") + ".");
        }

        // ---------- The match itself ----------

        class Baller { public Avatar A; public int Side, No; public Vector2 Home, At, V; public float Wait; }
        class MatchOn { public Transform Root, Ball; public Transform[] Crowd = new Transform[2]; public readonly List<Baller> Men = new List<Baller>(); public int Us, Them, Has = -1, Day; public float Hold, Fly, FlyLong, Party, Clock; public Vector2 B, From, To; public float Height; public bool Shot, In; public Coroutine Make; public bool Ready; public AudioSource Roar; public UnityEngine.UI.Text Score; }
        MatchOn match;
        static readonly Vector2[] Shape = { new Vector2(-46, 0), new Vector2(-31, -20), new Vector2(-34, -7), new Vector2(-34, 7), new Vector2(-31, 20), new Vector2(-14, -22), new Vector2(-17, -7), new Vector2(-17, 7), new Vector2(-14, 22), new Vector2(-3, -6), new Vector2(-2, 7) };

        void AlbionMatch()
        {
            var land = Abroad.Here; bool here = land != null && land.Id == "london" && land.Built && land.Root != null, time = AlbionDay(Save.day) && Save.minute > AlbionKick - 40 && Save.minute < AlbionKick + AlbionLong + 15;
            float far = here ? Flat(MePos - London.Pitch).magnitude : 9999; if (match == null) { if (here && time && far < 230 && Save.minute < AlbionKick + AlbionLong - 10) { match = new MatchOn { Day = Save.day, Root = new GameObject("Match").transform }; match.Root.SetParent(land.Root, false); match.Make = StartCoroutine(MatchMake(match)); } return; }
            if (match.Root == null || !here || !time || far > 330) { MatchOver(); return; }
            if (match.Ready) for (float left = Mathf.Min(Time.deltaTime, 0.35f); left > 0 && match != null; left -= 0.05f) MatchPlay(match, Mathf.Min(left, 0.05f));
        }

        void MatchOver() { var m = match; if (m == null) return; match = null; if (m.Make != null) StopCoroutine(m.Make); if (m.Root != null) { foreach (var f in m.Root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(m.Root.gameObject); } if (Save.albion > 0 && m.Day > Save.albionDay && m.Ready && (Save.day > m.Day || Save.minute >= AlbionKick + AlbionLong - 1)) AlbionPaid(m.Day, m.Us, m.Them); }

        static Vector3 OnPitch(Vector2 p, float y = 0.03f) => London.Pitch + new Vector3(p.x, y, p.y);

        /// The crowd in eight parts and the two sides one by one, so nothing ever stops for it.
        IEnumerator MatchMake(MatchOn m)
        {
            Material C(string hex) => Shapes.Mat(Shapes.Hex(hex), 0.1f); var coats = new[] { C("#8E1F3A"), C("#8E1F3A"), C("#A9CBE0"), C("#22283A"), C("#E9E4DA"), C("#3A4A3A"), C("#8E1F3A"), C("#5A4A3E") }; var skins = new[] { C("#E3B796"), C("#C68E68"), C("#8A5A3C"), C("#F0CBB0") }; var hairs = new[] { C("#2A1E16"), C("#8A5A2C"), C("#8E1F3A"), C("#D9B36A") }; float full = Mathf.Clamp(0.55f + Save.albion * 0.045f, 0.55f, 0.97f);
            for (int g = 0; g < 2; g++) { m.Crowd[g] = new GameObject("Crowd").transform; m.Crowd[g].SetParent(m.Root, false); } var seats = London.Seats; const int parts = 16;
            for (int part = 0; part < parts; part++)
            {
                var k = new Kit(); int a = seats.Count * part / parts, b = seats.Count * (part + 1) / parts; for (int i = a; i < b; i++)
                {
                    int d = Mathf.Abs(i * 7919 + 13) % 1000; if (d > full * 1000) continue; var (at, yaw) = seats[i]; var q = Quaternion.Euler(0, yaw + d % 17 - 8, 0); float up = 0.38f + d % 7 * 0.012f; var coat = coats[d % coats.Length]; Vector3 V(float x, float y, float z) => at + q * new Vector3(x, y + up, z);
                    void Bust(Material mat, float w, float y0, float y1, float dz) { Vector3 fl = V(w, y0, dz), fr = V(-w, y0, dz), tl = V(w * 0.8f, y1, dz * 0.8f), tr = V(-w * 0.8f, y1, dz * 0.8f), bl = V(w, y0, -dz), br = V(-w, y0, -dz), cl = V(w * 0.8f, y1, -dz * 0.8f), cr = V(-w * 0.8f, y1, -dz * 0.8f); k.Face(mat, fl, tl, tr, fr, Vector2.one); k.Face(mat, bl, cl, tl, fl, Vector2.one); k.Face(mat, fr, tr, cr, br, Vector2.one); }
                    Bust(coat, 0.22f, 0, 0.55f, 0.13f); Bust(skins[d % 4], 0.09f, 0.57f, 0.77f, 0.1f); Bust(hairs[d / 5 % 4], 0.105f, 0.72f, 0.83f, 0.11f);
                }
                var steps = k.BuildSteps(m.Crowd[part % 2], "Fans", false, true); while (steps.MoveNext()) yield return null; yield return null;
            }
            for (int i = 0; i < 22; i++) { int side = i / 11, no = i % 11; var h = Shape[no]; if (side == 1) h = -h; var p = new Baller { Side = side, No = no, Home = h, At = h }; p.A = Avatar.Spawn(m.Root, i % 3 == 0 ? "Casual_Male" : i % 3 == 1 ? "Casual2_Male" : "Casual3_Male", 1 + i * 5 % 4, i * 3 % 6, no == 0 ? 5 : side == 0 ? 3 : 0, side == 0 ? 0 : 1, "Player"); p.A.transform.position = OnPitch(h); p.A.transform.rotation = Quaternion.Euler(0, side == 0 ? 90 : -90, 0); p.A.Play("idle"); m.Men.Add(p); yield return null; }
            { var k = new Kit(); var w = C("#F6F6F2"); var bl = C("#1B1C20"); k.Tube(w, new Vector3(-0.08f, 0, 0), new Vector3(0.08f, 0, 0), 0.09f, 12); k.Dome(w, Vector3.zero, 0.11f, 0.11f, 14, 6); k.Tube(bl, new Vector3(0, 0.06f, 0), new Vector3(0, 0.113f, 0), 0.035f, 5); k.Tube(bl, new Vector3(0.05f, 0, 0), new Vector3(0.112f, 0, 0), 0.035f, 5); k.Tube(bl, new Vector3(-0.112f, 0, 0), new Vector3(-0.05f, 0, 0), 0.035f, 5); k.Tube(w, new Vector3(0, -0.1f, 0), new Vector3(0, 0.02f, 0), 0.075f, 12); var ball = new GameObject("Ball"); ball.transform.SetParent(m.Root, false); k.Build(ball.transform, "Ball", true, true); m.Ball = ball.transform; m.Ball.position = OnPitch(Vector2.zero, 0.14f); }
            var clip = Resources.Load<AudioClip>("PocketPet/Holiday/cheer"); if (clip != null) { var s = m.Roar = new GameObject("Roar").AddComponent<AudioSource>(); s.transform.SetParent(m.Root, false); s.transform.position = London.Pitch + Vector3.up * 8; s.clip = clip; s.loop = true; s.spatialBlend = 1; s.minDistance = 40; s.maxDistance = 260; s.rolloffMode = AudioRolloffMode.Linear; s.volume = 0.12f; s.pitch = 0.82f; s.Play(); }
            { var k = new Kit(); var bl = C("#141519"); k.Box(bl, London.Pitch + new Vector3(-54.3f, 28.1f, 0), new Vector3(0.3f, 2.6f, 17), 0, 1, true, true); foreach (int e in new[] { -1, 1 }) k.Tube(bl, London.Pitch + new Vector3(-54.2f, 29, e * 6), London.Pitch + new Vector3(-54.2f, 30.6f, e * 6), 0.08f, 6); k.Build(m.Root, "Scoreboard", false, true); }
            m.Score = Jet.Letters(m.Root, London.Pitch + new Vector3(-54.1f, 28.1f, 0), -90, "ALBION 0 : 0", "#FFE9A8", 14, 1.6f).GetComponentInChildren<UnityEngine.UI.Text>(); m.Ready = true;
        }

        void MatchPlay(MatchOn m, float dt)
        {
            float into = Save.minute - AlbionKick; bool on = into >= 0 && into < AlbionLong && !(into > 45 && into < 60), live = Speed > 0 && dt > 0; if (!live) return; float t = Time.time;
            // The stands: everybody sways a little, and all of it goes up when it's in the net.
            m.Party = Mathf.Max(0, m.Party - dt); for (int g = 0; g < 2; g++) m.Crowd[g].localPosition = Vector3.up * (m.Party > 0 ? Mathf.Abs(Mathf.Sin(t * 7 + g * 1.4f)) * 0.3f : Mathf.Max(0, Mathf.Sin(t * 2.4f + g * Mathf.PI)) * 0.05f); if (m.Roar != null) m.Roar.volume = Mathf.MoveTowards(m.Roar.volume, m.Party > 0 ? 0.85f : on ? 0.16f : 0.08f, dt * 1.2f);
            if (!on) { m.Has = -1; m.Clock = 0; m.B = Vector2.zero; m.Fly = 0; m.FlyLong = 0; foreach (var p in m.Men) Run(p, into < 0 ? p.Home * new Vector2(0.98f, 1) : new Vector2(p.Side == 0 ? -4 : 4, 34 + p.No * 0.2f), 2, dt); m.Ball.position = OnPitch(m.B, 0.14f); return; }
            if (m.Clock <= 0) { Sfx("whistle", Flat(MePos - London.Pitch).magnitude < 90 ? 0.6f : 0.15f); m.Has = into > 50 ? 20 : 9; } m.Clock += dt; if (m.Party > 2.5f && m.Has < 0) { foreach (var p in m.Men) Run(p, p.Home, 5, dt); return; }
            if (m.FlyLong > 0)
            {
                // The ball's on its way: a pass along the grass, or a shot.
                m.Fly += dt; float f = Mathf.Clamp01(m.Fly / m.FlyLong); m.B = Vector2.Lerp(m.From, m.To, f); m.Ball.position = OnPitch(m.B, 0.14f + Mathf.Sin(f * Mathf.PI) * m.Height); m.Ball.Rotate(new Vector3(720 * dt, 60 * dt, 0), Space.World);
                if (f >= 1) { m.FlyLong = 0; if (m.Shot) { m.Shot = false; bool ours = m.To.x > 0; if (m.In) { if (ours) m.Us++; else m.Them++; m.Party = ours ? 7 : 3.4f; m.Has = -1; if (m.Score != null) m.Score.text = "ALBION " + m.Us + " : " + m.Them; Sfx("whistle", 0.4f); if (Flat(MePos - London.Pitch).magnitude < 110) { if (ours) Save[Need.Fun] += 12; Toast(ours ? "GOAL! London Albion " + m.Us + ", " + AlbionFoe(m.Day) + " " + m.Them + "." : AlbionFoe(m.Day) + " score. " + m.Us + " : " + m.Them + "."); } foreach (var p in m.Men) if (p.Side == (ours ? 0 : 1)) { p.A.Play("victory", true); p.Wait = 2.4f; } } else m.Has = ours ? 11 : 0; } else m.Has = Nearest(m, -1); m.Hold = 0; }
            }
            else if (m.Has >= 0)
            {
                var p = m.Men[m.Has]; m.Hold += dt; float way = p.Side == 0 ? 1 : -1; m.B = p.At + (p.V.sqrMagnitude > 0.5f ? p.V.normalized : new Vector2(way, 0)) * 0.55f; m.Ball.position = OnPitch(m.B, 0.14f); if (p.V.sqrMagnitude > 0.5f) m.Ball.Rotate(new Vector3(500 * dt, 0, 0), Space.World); var goal = new Vector2(way * 50, 0); float left = (goal - p.At).magnitude; int foe = Nearest(m, 1 - p.Side); float press = (m.Men[foe].At - p.At).magnitude; float edge = p.Side == 0 ? AlbionEdge : 1 / AlbionEdge;
                if (left < 24 && m.Hold > 0.5f && p.No != 0) { m.Shot = true; m.In = UnityEngine.Random.value < Mathf.Clamp(0.3f * edge * (1.2f - left / 40), 0.05f, 0.6f); m.From = m.B; m.To = new Vector2(way * (m.In ? 51.4f : 50.6f), m.In ? UnityEngine.Random.Range(-3f, 3f) : UnityEngine.Random.Range(4.4f, 8) * (UnityEngine.Random.value < 0.5f ? 1 : -1)); m.FlyLong = (m.To - m.From).magnitude / 24; m.Fly = 0; m.Height = UnityEngine.Random.Range(0.3f, 1.4f); m.Has = -1; }
                else if (press < 1.3f && m.Hold > 0.8f && UnityEngine.Random.value < dt * 2.2f / edge) { m.Has = foe; m.Hold = 0; }
                else if (m.Hold > 2.6f || press < 3.5f && m.Hold > 0.9f)
                {
                    int best = -1; float score = -1e9f; for (int i = 0; i < 22; i++) { var o = m.Men[i]; if (o.Side != p.Side || i == m.Has || o.No == 0) continue; float d = (o.At - p.At).magnitude; if (d < 6 || d > 32) continue; float free = 99; foreach (var e in m.Men) if (e.Side != p.Side) free = Mathf.Min(free, (e.At - o.At).magnitude); float s = (o.At.x - p.At.x) * way * 0.6f + Mathf.Min(free, 8) * 1.6f - d * 0.15f + UnityEngine.Random.value * 9; if (s > score) { score = s; best = i; } }
                    if (best >= 0) { var o = m.Men[best]; m.From = m.B; m.To = o.At + o.V * 0.6f; m.To = new Vector2(Mathf.Clamp(m.To.x, -48, 48), Mathf.Clamp(m.To.y, -30, 30)); float d = (m.To - m.From).magnitude; m.FlyLong = d / 15; m.Fly = 0; m.Height = d > 22 ? 2.4f : 0.02f; m.Has = -1; } else m.Hold = 1;
                }
            }
            else { m.Has = 9; m.B = Vector2.zero; m.Men[9].At = m.Men[9].At; m.Hold = 0; }
            // Everybody else keeps their shape round the ball; the nearest of each side goes for it.
            int c0 = Nearest(m, 0), c1 = Nearest(m, 1); for (int i = 0; i < 22; i++)
            {
                var p = m.Men[i]; float way = p.Side == 0 ? 1 : -1; Vector2 to; float v; if (i == m.Has) { to = new Vector2(way * 47, Mathf.Clamp(p.At.y * 0.6f, -12, 12)); v = 5.2f; } else if (p.No == 0) { to = new Vector2(-way * 47.5f, Mathf.Clamp(m.B.y * 0.2f, -3.2f, 3.2f)); v = 3.6f; }
                else if (m.Shot && m.FlyLong > 0) { to = p.At + p.V * 0.3f; v = 3; } else if (i == c0 || i == c1) { to = m.FlyLong > 0 ? m.To : m.B; v = 6.2f; } else { bool ours = m.Has >= 0 && m.Men[m.Has].Side == p.Side; to = new Vector2(Mathf.Clamp(p.Home.x + m.B.x * 0.62f + (ours ? way * 9 : 0), -47, 47), Mathf.Clamp(p.Home.y * 0.9f + m.B.y * 0.28f + Mathf.Sin(t * 0.4f + i * 1.7f) * 2.4f, -31, 31)); v = (to - p.At).magnitude > 7 ? 5.4f : 2.2f; }
                Run(p, to, v, dt);
            }
        }

        int Nearest(MatchOn m, int side) { int at = 0; float best = 1e9f; for (int i = 0; i < 22; i++) { var p = m.Men[i]; if (side >= 0 && p.Side != side) continue; float d = (p.At - (m.FlyLong > 0 ? m.To : m.B)).sqrMagnitude; if (p.No == 0) d += 60; if (d < best) { best = d; at = i; } } return at; }

        static void Run(Baller p, Vector2 to, float fast, float dt)
        {
            if (p.Wait > 0) { p.Wait -= dt; p.V = Vector2.zero; return; } var d = to - p.At; var want = d.magnitude < 0.4f ? Vector2.zero : d.normalized * Mathf.Min(fast, d.magnitude * 1.8f); p.V = Vector2.MoveTowards(p.V, want, dt * 9); p.At += p.V * dt; var t = p.A.transform; t.position = OnPitch(p.At); float v = p.V.magnitude; p.A.Play(v > 3 ? "run" : v > 0.4f ? "walk" : "idle", false, true); if (v > 0.3f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(new Vector3(p.V.x, 0, p.V.y)), dt * 9);
        }
    }
}
