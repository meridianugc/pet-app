using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// What moves in Dubai: the little boats over the creek and the launch to the island, the fountain that dances in the evening, a skydive over
    /// the palm, a night shift in a police car that does 350, a race over the dunes and the price of gold. The places are in CityDubai*.cs.
    public partial class Life
    {
        // ---------- Boats that go to and fro ----------

        /// A boat between two landings, west and east of each other. You walk on, and walk off at the other side.
        class Shuttle
        {
            public Transform Root; public Rooftops.Deck Floor; public Vector3 W, E; public float HalfX, HalfZ, Deck, Top, S, V, Wait = 8, Glide = -1, Base; public bool West, Riding, Out; public Vector3 From, To; public string Hello, First, ArriveW, ArriveE; public Rect[] Holes; public Action<Transform> Draw;
        }
        Shuttle abra, launch; static readonly Vector3 abraGateW = Dubai.AbraW + Vector3.left * 6.3f;

        /// For the test tours: the boat is suddenly further along, and you with it.
        void ShuttleSkip(Shuttle f, float s, float v, bool west) { if (f == null) return; f.S = s; f.V = v; f.West = west; if (!f.Riding) return; var on = Vector3.Lerp(f.W, f.E, s) + Vector3.right * (f.HalfX - 1.6f); on.y = f.Deck; You.transform.position = upLast = on; }

        void ShuttleTick(ref Shuttle slot, Func<Shuttle> make, Abroad.Land land, Vector3 me, float dt)
        {
            var f = slot; if (f == null || f.Root == null)
            {
                if (f != null) Rooftops.Decks.Remove(f.Floor); f = make(); if (Mathf.Min(Flat(me - f.W).magnitude, Flat(me - f.E).magnitude) > 220) { slot = null; return; } slot = f; var go = new GameObject("Boat"); go.transform.SetParent(land.Root, false); f.Root = go.transform; f.Draw(go.transform); f.Floor = Rooftops.Add(NoFloor, -9000, 1); f.West = Flat(me - f.W).sqrMagnitude < Flat(me - f.E).sqrMagnitude; f.S = f.West ? 0 : 1;
            }
            float far = Mathf.Min(Flat(me - f.W).magnitude, Flat(me - f.E).magnitude); if (far > 340 && !f.Riding) { ShuttleGone(ref slot); return; }
            float len = (f.E - f.W).magnitude, was = f.S; int end = f.S <= 0 ? 0 : f.S >= 1 ? 1 : -1; Vector3 gateW = f.W + Vector3.left * (f.HalfX + 0.7f), gateE = f.E + Vector3.right * (f.HalfX + 0.7f); bool atW = Flat(me - gateW).magnitude < 24, atE = Flat(me - gateE).magnitude < 24, waits = !f.Riding && f.Glide < 0 && (end == 0 && atE && !atW || end == 1 && atW && !atE);
            if (end >= 0 && f.V <= 0) { if (f.Glide < 0) f.Wait -= dt * (waits ? 4 : 1); if (f.Wait <= 0) { f.V = 0.1f; f.West = end == 1; } }
            else { float left = (f.West ? f.S : 1 - f.S) * len; f.V = Mathf.Min(f.V + dt * 1.6f, Mathf.Min(f.Top, Mathf.Sqrt(2 * 1.2f * left) + 0.12f)); f.S = Mathf.MoveTowards(f.S, f.West ? 0 : 1, f.V * dt / len); if (f.S <= 0 || f.S >= 1) { f.V = 0; f.Wait = 11; if (f.Riding) { Save[Need.Fun] += 7; Hud.Say(f.S >= 1 ? f.ArriveE : f.ArriveW, Hud.Gold, 3); } } }
            var c = Vector3.Lerp(f.W, f.E, f.S); f.Root.SetPositionAndRotation(c + Vector3.up * Mathf.Sin(Time.time * 1.3f) * 0.014f, Quaternion.Euler(Mathf.Sin(Time.time * 0.9f) * 0.7f, 0, (f.West ? -1 : 1) * Mathf.Min(1.4f, f.V * 0.13f)));
            if (f.Riding || f.Glide >= 0 && !f.Out) { f.Floor.Y = f.Deck; f.Floor.Area = new Rect(c.x - f.HalfX, c.z - f.HalfZ, f.HalfX * 2, f.HalfZ * 2); f.Floor.Blocks.Clear(); foreach (var h in f.Holes) f.Floor.Blocks.Add(new Rect(c.x + h.x, c.z + h.y, h.width, h.height)); }
            float ear = f.Riding ? 0 : Flat(me - c).magnitude; if (f.Riding || (slot == abra || f.Base != 0) && (launch == null || !launch.Riding) && ear < 40) NyHum("tug", Mathf.Clamp01(0.12f + f.V / f.Top * 0.4f) * Mathf.InverseLerp(40, 6, ear));
            if (f.Glide >= 0)
            {
                f.Glide = Mathf.Min(1, f.Glide + dt * 1.9f / Mathf.Max(0.5f, Flat(f.To - f.From).magnitude)); var p = Vector3.Lerp(f.From, f.To, f.Glide); You.InAir = true; You.transform.position = upLast = p; You.Look.Play("walk", false, true); var d = Flat(f.To - f.From); if (d.sqrMagnitude > 0.01f) You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.LookRotation(d), dt * 8); if (f.Glide < 1) return;
                f.Glide = -1; You.InAir = false; You.Look.Play("idle"); if (!f.Out) { f.Riding = true; Rooftops.On = f.Floor; Rooftops.Aloft = true; f.Wait = Mathf.Min(f.Wait, 3); if (Save.First(f.First)) Toast(f.Hello); } else { f.Riding = false; f.Out = false; Rooftops.On = null; Rooftops.Aloft = false; f.Floor.Area = NoFloor; f.Wait = 9; if (f.Base != 0) { p.y = 0; You.transform.position = upLast = p; Abroad.Feet = f.Base; } } return;
            }
            if (f.Riding) { if (Rooftops.On != f.Floor) { f.Riding = false; f.Floor.Area = NoFloor; return; } me += Vector3.Lerp(f.W, f.E, f.S) - Vector3.Lerp(f.W, f.E, was); me.y = f.Deck; You.transform.position = upLast = me; }
            end = f.S <= 0 ? 0 : f.S >= 1 ? 1 : -1; if (end < 0 || f.V > 0 || InCar || !You.Moving || You.OnPath || You.Current != null || Leaping) return; int way = end == 0 ? -1 : 1; float gx = end == 0 ? gateW.x : gateE.x, run = You.Heading.normalized.x * way, off = Mathf.Abs(me.z - f.W.z), at = (me.x - c.x) * way;
            if (f.Riding && run > 0.5f && at > f.HalfX - 0.7f) ShuttleStep(f, me, new Vector3(gx + way * 0.9f, f.Base + 0.05f, Mathf.Clamp(me.z, f.W.z - 1.2f, f.W.z + 1.2f)), true); else if (!f.Riding && run < -0.5f && off < 2.6f && Mathf.Abs(me.y) < 1 && at > f.HalfX - 0.2f && at < f.HalfX + 2) ShuttleStep(f, me, new Vector3(c.x + way * (f.HalfX - 0.9f), f.Deck, c.z), false);
        }

        void ShuttleStep(Shuttle f, Vector3 from, Vector3 to, bool outOf) { if (Speed == 0) SetSpeed(1); gunOut = false; f.From = from; f.To = to; f.Out = outOf; f.Glide = 0; if (f.Base != 0 && !outOf) { f.From.y = f.Base + 0.05f; Rooftops.On = f.Floor; Rooftops.Aloft = true; f.Floor.Y = f.Deck; } }
        void ShuttleGone(ref Shuttle f) { if (f == null) return; Rooftops.Decks.Remove(f.Floor); if (f.Root != null) Destroy(f.Root.gameObject); f = null; NyHum("tug", 0); }

        static Shuttle MakeAbra() => new Shuttle
        {
            W = Dubai.AbraW, E = Dubai.AbraE, HalfX = 5.6f, HalfZ = 1.5f, Deck = 0.05f, Top = 4.2f, First = "abra", Hello = "One dirham, the same as sixty years ago. Mind the engine, it's under the lid.", ArriveW = "Bur Dubai. Coral houses, coffee, and shade.", ArriveE = "Deira. Follow your nose for spice, or your eyes for gold.", Holes = new[] { new Rect(-2.8f, -0.45f, 5.6f, 0.9f) },
            Draw = root => { var k = new Kit(); Town.EuroAbra(k, Vector3.zero, 0); k.Build(root, "Abra", true, true); string[] who = { "Casual_Male", "OldClassy_Female", "Casual3_Male" }; for (int i = 0; i < 3; i++) { int e = i % 2 == 0 ? 1 : -1; var a = Avatar.Spawn(root, who[i], i + 1, i + 1, i + 4, i + 2, "Passenger"); a.transform.localPosition = new Vector3(-1.8f + i * 1.7f, 0.5f + Sim.SitLift, e * 0.24f); a.transform.localRotation = Quaternion.Euler(0, e > 0 ? 0 : 180, 0); a.Freeze("sitdown"); } }
        };

        static Shuttle MakeLaunch() => new Shuttle
        {
            W = Dubai.LaunchW, E = Dubai.LaunchE, HalfX = 5.2f, HalfZ = 1.45f, Deck = 0.05f, Top = 13, First = "launch", Hello = "Four minutes from the city, says the skipper, and a thousand miles from anybody.", ArriveW = "The Private Island. Eleven palms, one house, nobody.", ArriveE = "Back on the beach, where everybody is.", Holes = new[] { new Rect(-0.9f, -0.75f, 1.8f, 1.5f), new Rect(-4.3f, -1.45f, 2.2f, 0.7f), new Rect(2.1f, 0.75f, 2.2f, 0.7f) }, Draw = LaunchDraw
        };

        /// Teak, white leather, the same at both ends, a wheel in the middle under a hard top.
        static void LaunchDraw(Transform root)
        {
            Material C(string h, float s = 0.4f) => Shapes.Mat(Shapes.Hex(h), s); var hull = C("#F4F6F7", 0.8f); var teak = PocketPet.Look.Wood("#B48A5A"); var navy = C("#1C2A44", 0.6f); var chrome = C("#D9DEE2", 0.9f); var leather = C("#F4EFE4", 0.3f); var k = new Kit(); const int N = 14; float W(float t) => 1.72f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(t, 0.03f, 0.97f)), 0.4f); float X(float t) => -6.6f + t * 13.2f; float Y(float t) => 0.72f + 0.5f * Mathf.Pow(Mathf.Abs(t * 2 - 1), 3);
            for (int i = 0; i < N; i++) { float a = i / (float)N, b = (i + 1f) / N; foreach (int e in new[] { -1, 1 }) { Vector3 S(float t, float y, float w) => new Vector3(X(t), y, e * W(t) * w); void F(Material m, Vector3 p, Vector3 q, Vector3 r, Vector3 s) { k.Face(m, p, q, r, s, Vector2.one * 0.4f); k.Face(m, s, r, q, p, Vector2.one * 0.4f); } F(hull, S(a, -1.5f, 0.7f), S(a, Y(a), 1), S(b, Y(b), 1), S(b, -1.5f, 0.7f)); F(navy, S(a, 0.1f, 0.94f) + Vector3.forward * e * 0.06f, S(a, 0.34f, 0.97f) + Vector3.forward * e * 0.05f, S(b, 0.34f, 0.97f) + Vector3.forward * e * 0.05f, S(b, 0.1f, 0.94f) + Vector3.forward * e * 0.06f); k.Tube(teak, S(a, Y(a), 1), S(b, Y(b), 1), 0.07f, 6, false); k.Quad(teak, e > 0 ? S(a, 0.04f, 0) : S(b, 0.04f, 0), e > 0 ? S(a, 0.04f, 0.92f) : S(b, 0.04f, 0.92f), e > 0 ? S(b, 0.04f, 0.92f) : S(a, 0.04f, 0.92f), e > 0 ? S(b, 0.04f, 0) : S(a, 0.04f, 0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } }
            void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => k.Box(m, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), 0, 0.5f, true, true); B(hull, -0.7f, 0.7f, 0.04f, 1.05f, -0.55f, 0.55f); B(Town.Fit.HouseGlass, -0.75f, 0.75f, 1.05f, 1.6f, -0.6f, -0.56f); B(Town.Fit.HouseGlass, -0.75f, 0.75f, 1.05f, 1.6f, 0.56f, 0.6f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(chrome, new Vector3(a * 0.75f, 0.9f, b * 0.6f), new Vector3(a * 1.1f, 2.25f, b * 0.95f), 0.04f, 5); B(hull, -1.7f, 1.7f, 2.25f, 2.35f, -1.25f, 1.25f); k.Tube(chrome, new Vector3(0.72f, 1.1f, 0), new Vector3(0.86f, 1.16f, 0), 0.2f, 14); foreach (int e in new[] { -1, 1 }) { B(leather, e * 3.2f - 1.1f, e * 3.2f + 1.1f, 0.04f, 0.48f, e > 0 ? 0.8f : -1.4f, e > 0 ? 1.4f : -0.8f); B(navy, e * 3.2f - 1.1f, e * 3.2f + 1.1f, 0.48f, 0.55f, e > 0 ? 0.8f : -1.4f, e > 0 ? 1.4f : -0.8f); B(leather, e * 3.2f - 1.1f, e * 3.2f + 1.1f, 0.48f, 0.95f, e > 0 ? 1.34f : -1.48f, e > 0 ? 1.48f : -1.34f); } k.Build(root, "Launch", true, true); var s = Avatar.Spawn(root, "Suit_Male", 2, 1, 6, 6, "Skipper"); s.transform.localPosition = new Vector3(1.25f, 0.05f, 0); s.transform.localRotation = Quaternion.Euler(0, -90, 0); s.Play("idle");
        }

        // ---------- Wiring ----------

        Text goldBoard; int goldShown = -1; Transform jetTree; readonly List<(Transform t, int ring, float at)> dubaiJets = new List<(Transform, int, float)>(); AudioSource dubaiMusic; bool jetsSaid;

        void WireDubai(Abroad.Land land)
        {
            var gold = SpotThing(land.Root, "goldsouk", "The gold scales", new Aurelia.DoorSpot { Door = Dubai.D3(452, 0.05f, 368.75f), Stand = Dubai.D3(452, 0.05f, 370.4f), Face = 180, Ok = true }, new Vector3(3, 1.6f, 0.8f));
            gold.Add(new Act { Name = "Buy a gold bar", Minutes = 2, Main = Need.Fun, Gain = 2, Trains = Skill.Business, Xp = 4, Line = "Put it on the scales. Slowly.", Blocked = s => CanBuy(s, GoldPrice(s.day) * 100) ? null : ShortBy(s, GoldPrice(s.day) * 100), OnDone = l => l.GoldTrade(1) }); gold.Add(new Act { Name = "Buy ten bars", Minutes = 3, Main = Need.Fun, Gain = 3, Trains = Skill.Business, Xp = 10, Line = "Ten. In the plain bag, please.", Blocked = s => CanBuy(s, GoldPrice(s.day) * 1000) ? null : ShortBy(s, GoldPrice(s.day) * 1000), OnDone = l => l.GoldTrade(10) });
            gold.Add(new Act { Name = "Sell all your gold", Minutes = 3, Main = Need.Fun, Gain = 4, Trains = Skill.Business, Xp = 10, Line = "What's it worth to you today?", Blocked = s => s.goldBars > 0 ? null : "You haven't got any gold", OnDone = l => l.GoldTrade(-Save.goldBars) }); goldShown = -1; goldBoard = Jet.Letters(land.Root, Dubai.D3(452, 2.6f, 368.12f) - land.Root.position, 0, "GOLD", "#F2C94A", 4, 0.7f).GetComponentInChildren<Text>();
            var dive = SpotThing(land.Root, "skydive", "Skydive the Palm", new Aurelia.DoorSpot { Door = Dubai.D3(-307, 0.05f, -817.5f), Stand = Dubai.D3(-307, 0.05f, -819.4f), Face = 0, Ok = true }, new Vector3(3.6f, 1.6f, 1)); dive.Add(new Act { Name = "Jump over the palm · $400", Minutes = 12, Cost = 400, Main = Need.Fun, Gain = 10, Line = "Is it too late to take the stairs?", Blocked = s => baseRun != null ? "You're falling already" : null, OnDone = l => l.SkyDive() });
            var cop = SpotThing(land.Root, "patrol", "Speed unit", new Aurelia.DoorSpot { Door = Dubai.D3(284, 0.05f, -161.3f), Stand = Dubai.D3(284, 0.05f, -159.6f), Face = 180, Ok = true }, new Vector3(3, 1.6f, 0.8f)); cop.Add(new Act { Name = "Take the patrol car out", Minutes = 1, Line = "You drive those? All day? And they pay you?", Blocked = s => PatrolOn ? "You've got it out already" : s.speedDay == s.day && s.speedRuns >= 3 ? "Three runs a day. They need new tires" : null, OnDone = l => l.PatrolGo() });
            for (int i = 0; i < 2 && i < Dubai.Camels.Count; i++) { var at = Dubai.Camels[i * 3]; var t = SpotThing(land.Root, "camel" + i, "A camel", new Aurelia.DoorSpot { Door = at, Stand = at + new Vector3(0, 0, -1.9f), Face = 0, Ok = true }, new Vector3(1.8f, 2.2f, 1.8f)); t.Add(new Act { Name = "Feed it a date", Minutes = 2, Main = Need.Fun, Gain = 14, Also = new[] { (Need.Social, 6f) }, Anim = "pickup", Line = "You have beautiful eyelashes.", Done = i == 0 ? "She took the date, the bag, and part of a sleeve." : "He looked at you as if you owed him money." }); }
            var fire = SpotThing(land.Root, "campfire", "The fire", new Aurelia.DoorSpot { Door = Dubai.D3(860, 1.2f, 146), Stand = Dubai.D3(860, 1.2f, 142.8f), Face = 0, Ok = true }, new Vector3(3, 1.4f, 3)); fire.Add(new Act { Name = "Coffee by the fire", Minutes = 20, Main = Need.Energy, Gain = 24, Also = new[] { (Need.Social, 14f), (Need.Fun, 10f) }, Line = "Three cups. The first for the guest, the second for the sword...", Done = "...and the third for the mood. Shake the cup when you've had enough." });
            WireLap(land, lapDunes);
        }

        static int GoldPrice(int day) => Mathf.RoundToInt(86 + 17 * Mathf.Sin(day * 0.61f) + 9 * Mathf.Sin(day * 1.93f + 1.2f) + 6 * Mathf.Sin(day * 4.7f + 0.4f));      // dollars a gram

        void GoldTrade(int bars)
        {
            int each = GoldPrice(Save.day) * 100; if (bars > 0) { if (!CanBuy(Save, each * bars)) { Toast(ShortBy(Save, each * bars), true); return; } Spend(each * bars, "Gold"); Save.goldPaid += each * bars; Save.goldBars += bars; Sfx("impactBell_heavy_000", 0.25f); Toast((bars == 1 ? "A hundred grams of gold for $" : "A kilo of gold for $") + (each * bars).ToString("N0") + ". You've got " + Save.goldBars + (Save.goldBars == 1 ? " bar." : " bars.")); return; }
            int n = -bars; if (n <= 0) return; int gain = each * n - Save.goldPaid; Earn(each * n, "Gold"); Save.goldBars = Save.goldPaid = 0; Sfx("cash_rustle", 0.6f); if (gain > 0) { Sfx("jingle_skill", 0.5f); GainXp(Skill.Business, 20); } Toast("Sold for $" + (each * n).ToString("N0") + (gain > 0 ? ", $" + gain.ToString("N0") + " more than you paid." : gain < 0 ? ", $" + (-gain).ToString("N0") + " less than you paid. Tomorrow was going to be better." : ".")); if (!Shooting) Save.Write();
        }

        void DubaiTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "dubai" || !land.Built || land.Root == null) { if (abra != null || launch != null || jetTree != null || PatrolOn) DubaiGone(); return; }
            float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position; ShuttleTick(ref abra, MakeAbra, land, me, dt); ShuttleTick(ref launch, MakeLaunch, land, me, dt); BaseTick(me, dt); EyeTick(land, dt); JetsTick(land, me); if (PatrolOn) PatrolTick(dt);
            if (goldBoard != null && goldShown != Save.day) { goldShown = Save.day; int now = GoldPrice(Save.day), was = GoldPrice(Save.day - 1); goldBoard.text = "$" + now + " A GRAM"; goldBoard.color = now >= was ? Hud.Mint : Hud.Coral; }
        }

        void DubaiGone() { ShuttleGone(ref abra); ShuttleGone(ref launch); if (jetTree != null) Destroy(jetTree.gameObject); jetTree = null; dubaiJets.Clear(); dubaiMusic = null; if (PatrolOn) PatrolEnd(null); if (Abroad.Here?.Id != "newyork") BaseEnd(); }

        // ---------- The fountain ----------

        /// Every half hour from six in the evening it dances for ten minutes: three rings and a middle that goes up as high as a church tower.
        void JetsTick(Abroad.Land land, Vector3 me)
        {
            float m = Save.minute, part = m % 30; bool on = m >= 18 * 60 && part < 10; float far = Flat(me - Dubai.FountainAt).magnitude; if (jetTree == null) { if (!on || far > 330) return; JetsMake(land); jetsSaid = false; } if (!on || far > 420) { dubaiMusic.volume = Mathf.MoveTowards(dubaiMusic.volume, 0, Time.deltaTime * 0.6f); foreach (var j in dubaiJets) { var s = j.t.localScale; s.y = Mathf.MoveTowards(s.y, 0.01f, Time.deltaTime * 16); j.t.localScale = s; } if (dubaiMusic.volume <= 0.001f) { Destroy(jetTree.gameObject); jetTree = null; dubaiJets.Clear(); } return; }
            if (!dubaiMusic.isPlaying && dubaiMusic.clip != null) dubaiMusic.Play(); float t = Time.time, up = Mathf.SmoothStep(0, 1, Mathf.Min(part, 10 - part) / 0.7f); dubaiMusic.volume = up * 0.75f; int act = Mathf.FloorToInt(t / 7) % 4; foreach (var j in dubaiJets)
            {
                float a = j.at, h, tilt = 0; if (j.ring == 0) h = act == 3 ? 46 * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 0.9f)), 2) + 6 : 10 + 8 * Mathf.Sin(t * 1.3f + a); else { float w = act == 0 ? Mathf.Sin(a * 2 - t * 2.2f) : act == 1 ? Mathf.Sin(t * 1.7f + j.ring) : act == 2 ? Mathf.Sin(a * 5 + t * 1.4f) : Mathf.Sin(t * 2.6f - j.ring * 1.1f); h = (5 + 9 * Mathf.Max(0, w)) * (1.5f - j.ring * 0.18f); tilt = act == 1 ? 26 * Mathf.Sin(t * 1.1f) : act == 2 ? 18 * Mathf.Cos(t * 0.9f + a) : 0; }
                var s = j.t.localScale; s.y = Mathf.Lerp(s.y, h * up + 0.01f, Time.deltaTime * 4); j.t.localScale = s; j.t.localRotation = Quaternion.Euler(tilt * Mathf.Cos(a), 0, tilt * Mathf.Sin(a));
            }
            if (!jetsSaid && far < 70 && !InCar) { jetsSaid = true; Save[Need.Fun] += 14; if (Save.First("dancingfountain")) Hud.Say("Everybody on the railing has stopped talking.", Hud.Gold, 4); }
        }

        void JetsMake(Abroad.Land land)
        {
            jetTree = new GameObject("Fountain").transform; jetTree.SetParent(land.Root, false); jetTree.position = Dubai.FountainAt; dubaiJets.Clear(); var k = new Kit(); var m = Shapes.Glow(Shapes.Hex("#DDF2FA")); k.Cyl(m, Vector3.zero, 0.09f, 0.62f, 6, false, 0.5f, 0.07f); for (int i = 0; i < 9; i++) { float a = i * 2.4f, c = 0.3f + i % 3 * 0.1f, top = 0.8f + i * 7 % 9 * 0.025f; Vector3 O(float r, float y) => new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); k.Tube(m, O(0.03f, 0.4f), O(c * 0.4f, top), 0.04f, 4, false, 0.03f); k.Tube(m, O(c * 0.4f, top), O(c, top - 0.05f - i % 4 * 0.05f), 0.03f, 4, false, 0.006f); } var one = new GameObject("Jet"); one.transform.SetParent(jetTree, false); k.Build(one.transform, "Water", false, true);
            void Put(int ring, float a, float r) { var t = Instantiate(one, jetTree).transform; t.localPosition = new Vector3(Mathf.Cos(a) * r * 1.7f, 0.05f, Mathf.Sin(a) * r); t.localScale = new Vector3(ring == 0 ? 1.6f : 1, 0.01f, ring == 0 ? 1.6f : 1); dubaiJets.Add((t, ring, a)); } for (int i = 0; i < 5; i++) Put(0, i * Mathf.PI * 2 / 5, 1.6f); for (int r = 0; r < 3; r++) { int n = 10 + r * 6; for (int i = 0; i < n; i++) Put(r + 1, i * Mathf.PI * 2 / n, 7 + r * 8); } one.SetActive(false);
            dubaiMusic = jetTree.gameObject.AddComponent<AudioSource>(); dubaiMusic.clip = Resources.Load<AudioClip>("PocketPet/Radio/waltz"); dubaiMusic.loop = true; dubaiMusic.spatialBlend = 1; dubaiMusic.minDistance = 40; dubaiMusic.maxDistance = 260; dubaiMusic.rolloffMode = AudioRolloffMode.Linear; dubaiMusic.volume = 0;
        }

        // ---------- Out of an airplane ----------

        /// A kilometer up, the marina under your feet and the palm behind you. The painted ring is where the sand begins.
        void SkyDive()
        {
            if (baseRun != null || InCar) return; if (Speed == 0) SetSpeed(1); var at = Dubai.D3(-420, 1050, -500); var to = Dubai.D3(Dubai.DropX, 0, Dubai.DropZ); float yaw = Quaternion.LookRotation(Flat(to - at)).eulerAngles.y; You.ResetAll(); gunOut = false; Rooftops.On = null; Rooftops.Aloft = true; var way = Quaternion.Euler(0, yaw, 0) * Vector3.forward; You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); upLast = at; Abroad.Stream(Flat(to), false);
            baseRun = new BaseRun { At = at, V = way * 24 + Vector3.up, Yaw = yaw, Drop = at.y }; You.Mover = BaseHold; You.InAir = true; You.Look.Freeze("jump"); Rig.Yaw = yaw; Rig.ShoulderPitch = 38; Rig.Snap(); Sfx("cloth1", 0.7f); Haptics.Hit(0.8f); MakeCanopy(); if (Save.First("skydive")) Hud.Say("That's all of Dubai. Lean forward to fly, pull when you've seen enough.", Hud.Gold, 5);
        }

        // ---------- The speed unit ----------

        enum PatrolPart { Off, Wait, Chase, Stopping, Ticket } PatrolPart patrol; Car patrolCar, patrolOld, speeder; bool patrolRent; RaceDriver speederAt; float patrolT, patrolNear, patrolBest, patrolFlash; Renderer patrolRed, patrolBlue; AudioSource patrolSiren; static readonly string[] speederSays = { "\"Officer, the camel was chasing ME.\"", "\"It's a rental. In rental years it's basically parked.\"", "\"My phone said eighty. It didn't say eighty what.\"", "\"I was late for my driving lesson.\"", "\"Is that... are you driving a supercar? Can I see?\"" };
        bool PatrolOn => patrol != PatrolPart.Off;

        void PatrolGo()
        {
            if (PatrolOn || LapOn || CabOn || Abroad.Here?.Id != "dubai") return; if (InCar) { ExitCar(); if (InCar) return; } if (Save.speedDay != Save.day) { Save.speedDay = Save.day; Save.speedRuns = 0; } Save.speedRuns++;
            patrolOld = MyCar; patrolRent = renting; var like = Array.Find(Car.Lineup, m => m.Name == "Aventador SVJ") ?? Car.Lineup[6]; var spec = like.Copy(); spec.Paint = "#F4F6F7"; var at = Dubai.D3(Dubai.PatrolBay.x, 0.06f, Dubai.PatrolBay.z); patrolCar = Car.Spawn(transform, spec, at, 0); patrolCar.Player = false; patrolCar.Stop(); patrolCar.SetUpSound(); patrolCar.Fuel = 100; MyCar = patrolCar; renting = true; EnterCar(); MyCar.Stop(); reverseGear = false;
            float roof = 1.16f; patrolRed = Shapes.RoundedBox(patrolCar.Body, new Vector3(-0.3f, roof + 0.05f, -0.2f), new Vector3(0.5f, 0.1f, 0.2f), SirenOff, "Red", false, 0.03f).GetComponent<Renderer>(); patrolBlue = Shapes.RoundedBox(patrolCar.Body, new Vector3(0.3f, roof + 0.05f, -0.2f), new Vector3(0.5f, 0.1f, 0.2f), SirenOff, "Blue", false, 0.03f).GetComponent<Renderer>(); foreach (int e in new[] { -1, 1 }) Shapes.RoundedBox(patrolCar.Body, new Vector3(e * 1.02f, 0.62f, 0.1f), new Vector3(0.03f, 0.2f, 1.7f), Shapes.Mat(Shapes.Hex("#1F6E4A"), 0.4f), "Stripe", false, 0.01f);
            patrol = PatrolPart.Wait; patrolT = 0; patrolNear = 0; if (Save.First("speedunit")) Toast("Roll out onto the street. When something blurry goes by, that's your customer.");
        }

        static List<Vector3> SpeederLoop()
        {
            var l = new List<Vector3> { Dubai.D3(322, 0, -150), Dubai.D3(260, 0, -150) }; for (int lap = 0; lap < 3; lap++) l.AddRange(new[] { Dubai.D3(60, 0, -150), Dubai.D3(60, 0, -50), Dubai.D3(-64, 0, -50), Dubai.D3(-64, 0, 420), Dubai.D3(-190, 0, 420), Dubai.D3(-190, 0, -250), Dubai.D3(190, 0, -250), Dubai.D3(190, 0, 150), Dubai.D3(327, 0, 150), Dubai.D3(327, 0, -150) }); l.Add(Dubai.D3(200, 0, -150)); return l;
        }

        void PatrolTick(float dt)
        {
            if (patrolCar == null || !InCar || MyCar != patrolCar) { PatrolEnd("You left the patrol car. They've come to fetch it, quietly furious."); return; } patrolT += dt; var me = MyCar.transform.position; bool blue = patrol is PatrolPart.Chase or PatrolPart.Stopping; bool flash = Mathf.Repeat(Time.time, 0.36f) < 0.18f; if (patrolRed != null) patrolRed.sharedMaterial = blue && flash ? SirenOn(true) : SirenOff; if (patrolBlue != null) patrolBlue.sharedMaterial = blue && !flash ? SirenOn(false) : SirenOff;
            if (patrolSiren == null) { patrolSiren = patrolCar.gameObject.AddComponent<AudioSource>(); patrolSiren.clip = Siren(); patrolSiren.loop = true; patrolSiren.volume = 0; patrolSiren.playOnAwake = false; } patrolSiren.volume = Mathf.MoveTowards(patrolSiren.volume, patrol == PatrolPart.Chase ? 0.2f : 0, dt * 0.5f); if (patrolSiren.volume > 0 && !patrolSiren.isPlaying) patrolSiren.Play();
            switch (patrol)
            {
                case PatrolPart.Wait: if (patrolT < 3) return; SpeederGo(me); return;
                case PatrolPart.Chase:
                {
                    if (speeder == null) { PatrolEnd(null); return; } float gap = Flat(speeder.transform.position - me).magnitude; speederAt.Push = gap > 160 ? 0.42f : gap > 80 ? 0.62f : patrolNear > 2.4f ? 0.7f : 0.82f; speederAt.Step(dt, true); if (Time.time > patrolFlash) { patrolFlash = Time.time + 0.5f; wayQuiet = true; SetWaypoint(speeder.transform.position, "the speeder"); }
                    if (gap < 16) { patrolNear += dt; if (patrolNear - dt < 0.01f) Hud.Say("Right behind them. Stay there.", Hud.Mint, 2); } else patrolNear = Mathf.Max(0, patrolNear - dt * 0.35f); if (patrolNear > 5) { patrol = PatrolPart.Stopping; patrolBest = patrolT; Sfx("whistle", 0.5f); return; } if (patrolT > 170 || speederAt.Done) { SpeederGone(); PatrolEnd("Gone. Somewhere in the sand there's a very fast car laughing. The patrol car's back at the station."); } return;
                }
                case PatrolPart.Stopping: speederAt.Push = Mathf.MoveTowards(speederAt.Push, 0.02f, dt * 0.5f); speederAt.Step(dt, true); if (speederAt.V < 1.2f && Flat(speeder.transform.position - me).magnitude < 26 && Mathf.Abs(MyCar.Speed) < 1.5f) { patrol = PatrolPart.Ticket; patrolT = 0; SpeedPay(); } return;
                case PatrolPart.Ticket: if (patrolT > 5) { SpeederGone(); PatrolEnd(null); } return;
            }
        }

        void SpeederGo(Vector3 me)
        {
            var line = RaceLine.Of(SpeederLoop(), 0); string[] cars = { "Chiron", "F40", "GT", "911 GT3 RS", "Corvette Z06" }, hue = { "#1C2A6E", "#C8202E", "#F2C230", "#8CF08C", "#E8702A" }; int n = (Save.day + Save.speedRuns) % 5; var like = Array.Find(Car.Lineup, m => m.Name == cars[n]) ?? Car.Lineup[6]; var spec = like.Copy(); spec.Paint = hue[n]; float s = 0, best = 1e9f; for (float q = 0; q < 700; q += 5) { float d = Mathf.Abs(Flat(line.At(q) - me).magnitude - 70); if (d < best) { best = d; s = q; } }
            speeder = Car.Spawn(transform, spec, line.At(s), Quaternion.LookRotation(line.Way(s)).eulerAngles.y); speeder.Player = false; speeder.SetUpSound(); speeder.Ai = true; speeder.Running = true; speederAt = new RaceDriver(speeder, line, 11, 64, 0.9f, RaceLine.Side) { S = s, V = 22 }; patrol = PatrolPart.Chase; patrolT = 0; patrolNear = 0; Hud.Say("There! Get right behind and stay there.", Hud.Gold, 3.5f); Haptics.Hit(0.5f);
        }

        void SpeedPay()
        {
            int pay = Mathf.RoundToInt(Mathf.Lerp(9000, 2500, Mathf.InverseLerp(25, 170, patrolBest))); Earn(pay, "Speed unit"); GainXp(Skill.Driving, 35); Save.speedWins++; Save[Need.Fun] += 18; Sfx("jingle_skill", 0.7f); Burst(MyCar.transform.position + Vector3.up * 1.6f, Hud.Gold); Toast(speederSays[UnityEngine.Random.Range(0, speederSays.Length)] + " Your cut of the fine: $" + pay.ToString("N0") + "."); if (Save.speedWins % 5 == 0) RadioHears("caught the fastest car in the city", "Dubai"); if (!Shooting) Save.Write();
        }

        void SpeederGone() { if (speeder != null) { Car.All.Remove(speeder); Destroy(speeder.gameObject); } speeder = null; speederAt = null; }

        void PatrolEnd(string say)
        {
            if (!PatrolOn) return; patrol = PatrolPart.Off; SpeederGone(); if (waypoint != null) ClearWaypoint(false, true); if (patrolCar != null) { patrolCar.Stop(); if (InCar && MyCar == patrolCar) ExitCar(); Car.All.Remove(patrolCar); Destroy(patrolCar.gameObject); } patrolCar = null; patrolSiren = null; MyCar = patrolOld; renting = patrolRent; patrolOld = null; if (say != null) Toast(say);
        }

        // ---------- Over the dunes ----------

        static readonly LapPlace lapDunes = new LapPlace
        {
            Land = "dubai", Title = "Empty Quarter Rally", Act = "Race the dunes  ·  $2,000", Shut = "They race from 7 in the morning, and again when it cools down, till 9", Won = "You own the desert!", Where = "the desert outside Dubai", Car = "Trail", Paint = "#E8762C", Start = Dubai.D3(Dubai.RallyX, 0, Dubai.RallyZ), Desk = new Vector3(4, 0, 13), Yaw = 90, Laps = 2, Fee = 2000, From = 7, To = 21, Prize = new[] { 60000, 24000, 9000 }, Ring = true, Round = Dubai.RallyRing,
            Field = new[] { ("Faisal", "#4F8BFF", "Ridge SUV", "#F4F6F7", 1f), ("Noor", "#FF4B3A", "Trail", "#C8202E", 0.985f), ("Old Hamdan", "#8CF08C", "Hauler", "#C9A24A", 0.96f), ("Layla", "#F2C230", "Trail", "#2E6E9A", 0.945f), ("The tourist", "#FFFFFF", "Ridge SUV", "#7A8A5A", 0.9f) }
        };

        // ---------- The tour ----------

        IEnumerator DubaiShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => Dubai.D3(x, y, z); yield return look("skyline-dusk", W(-620, 60, -330), W(60, 170, 60), 62, 18.5f); yield return look("fountain-night", W(150, 1.7f, -36), W(170, 50, 90), 78, 19.05f); yield return look("the-sail", W(-364, 1.7f, -262), W(-450, 70, -250), 74, 17); yield return look("the-palm", W(-330, 260, -260), W(-640, 0, 150), 66, 11); yield return look("marina-night", W(-330, 3, -612), W(-120, 60, -650), 74, 20.5f); yield return look("gold-souk", W(420, 1.7f, 374), W(470, 3, 374), 74, 12); yield return look("dunes", W(720, 24, -330), W(860, 6, -520), 66, 17.4f);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } IEnumerator Until(Func<bool> done, float limit) { for (float t = 0; t < limit && !done(); t += Time.deltaTime) yield return null; }
            IEnumerator Stand(Vector3 p, float yaw, Rooftops.Deck on = null) { You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false; if (on == null) You.Place(p, yaw); else { p.y = on.Y; You.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); Rooftops.On = on; Rooftops.Aloft = true; } upLast = You.transform.position; Rig.Yaw = yaw; Rig.Snap(); Abroad.Stream(p, true); yield return Play(0.6f); }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); Save.minute = 11 * 60; int money = Save.money, minute = (int)Save.minute;
            // Over the creek for a dirham, and out to the island.
            yield return Stand(W(341, 0, 360), 90); test("the landing can be stood on", Town.Walkable(You.transform.position)); yield return Until(() => abra != null && abra.S <= 0 && abra.V <= 0, 60); test("the abra's in", abra != null && abra.S <= 0); if (abra != null) { yield return snap("2470-the-abra", 0.1f); ShuttleStep(abra, You.transform.position, abra.W + new Vector3(-abra.HalfX + 0.9f, abra.Deck, 0), false); yield return Until(() => abra.Riding, 6); test("you're on it", abra.Riding); yield return Until(() => abra.S > 0.4f, 30); yield return snap("2471-crossing", 0.05f); yield return Until(() => abra.S >= 1 && abra.V <= 0, 40); test("it crossed the creek", abra.S >= 1 && abra.Riding); ShuttleStep(abra, You.transform.position, abra.E + new Vector3(abra.HalfX + 1.6f, 0.05f, 0), true); yield return Until(() => !abra.Riding && abra.Glide < 0, 6); test("and you're ashore", Town.Walkable(You.transform.position)); }
            yield return Until(() => abra == null || abra.Glide < 0 && !abra.Riding, 30); yield return Stand(W(-383, 0, -470), 270); test("the beach pontoon can be stood on", Town.Walkable(You.transform.position)); yield return Until(() => launch != null, 10); if (launch != null) { launch.S = 1; launch.V = 0; launch.Wait = 30; yield return Play(0.3f); } test("the launch is in (" + (launch == null ? "none, " + (int)Flat(You.transform.position - Dubai.LaunchE).magnitude + " m off" : "at " + launch.S.ToString("0.00") + ", wait " + launch.Wait.ToString("0") + (launch.Riding ? ", riding" : "")) + ")", launch != null && launch.S >= 1); if (launch != null) { ShuttleStep(launch, You.transform.position, launch.E + new Vector3(launch.HalfX - 0.9f, launch.Deck, 0), false); yield return Until(() => launch.Riding, 6); yield return Until(() => launch.S < 0.5f, 40); yield return snap("2472-to-the-island", 0.05f); yield return Until(() => launch.S <= 0 && launch.V <= 0, 60); test("it reached the island", launch.S <= 0 && launch.Riding); ShuttleStep(launch, You.transform.position, launch.W + new Vector3(-launch.HalfX - 1.6f, 0.05f, 0), true); yield return Until(() => !launch.Riding && launch.Glide < 0, 6); test("and you're on it", Town.Walkable(You.transform.position)); yield return Play(0.4f); yield return snap("2473-private-island", 0.1f); }
            // Off the top of the world, and out of a plane.
            yield return Stand(W(Dubai.BX, 0, Dubai.BZ - 19.5f), 180, Dubai.Burj); test("floor 101 can be stood on", Dubai.Burj != null && Dubai.Burj.Open(You.transform.position)); yield return snap("2474-floor-101", 0.1f); BaseGo(Vector3.back); yield return Until(() => baseRun == null || baseRun.Open, 30); test("the parachute opened", baseRun != null && baseRun.Open); yield return Play(1.5f); yield return snap("2475-under-canopy", 0.05f); if (baseRun != null && baseRun.At.y > 60) baseRun.At += Vector3.down * (baseRun.At.y - 60); if (baseRun != null) You.transform.position = upLast = baseRun.At; yield return Until(() => baseRun == null, 400); test("you came down", baseRun == null); Save.hp = 100; yield return Play(1); SkyDive(); yield return Play(3); yield return snap("2476-skydive", 0.05f); yield return Until(() => baseRun == null || baseRun.Open, 40); yield return Play(2); yield return snap("2477-over-the-ring", 0.05f); yield return Until(() => baseRun == null, 400); test("the skydive ended", baseRun == null); You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false;
            // The fountain.
            Save.minute = 18 * 60 + 29; yield return Stand(W(188, 0, -34.4f), 0); Save.minute = 18 * 60 + 30.6f; yield return Until(() => jetTree != null, 5); for (float t = 0; t < 6; t += Time.deltaTime) { Save.minute = 18 * 60 + 34; yield return null; } float high = 0; foreach (var j in dubaiJets) high = Mathf.Max(high, j.t.localScale.y); test("the fountain dances, " + high.ToString("0") + " m", high > 6); yield return snap("2478-the-fountain", 0.05f);
            // Gold up, gold down.
            Save.minute = 11 * 60; Save.money = 5000000; GoldTrade(10); test("ten bars bought", Save.goldBars == 10); GoldTrade(-Save.goldBars); test("and sold for the same", Save.goldBars == 0 && Save.money == 5000000); yield return Stand(W(452, 0, 371.2f), 180); yield return snap("2479-gold-scales", 0.1f);
            // One run with the speed unit, driven by the same kind of driver.
            yield return Stand(Dubai.D3(288, 0.06f, -160), 90); PatrolGo(); test("the patrol car's yours", PatrolOn && InCar && MyCar == patrolCar); yield return Until(() => patrol == PatrolPart.Chase, 8); test("a speeder came by", speeder != null); if (speeder != null)
            {
                yield return snap("2480-the-speeder", 0.05f); var bot = new RaceDriver(MyCar, speederAt.Line, 13, 80, 1.25f, 0.4f) { S = Mathf.Max(0, speederAt.S - 34) }; float limit = 0; while (patrol == PatrolPart.Chase && limit < 150) { limit += Time.deltaTime; bot.Push = Mathf.Clamp((speederAt.S - bot.S - 8) / 10, 0.1f, 1.2f); bot.Step(Time.deltaTime, true); if (limit > 6 && limit - Time.deltaTime <= 6) yield return snap("2481-the-chase", 0.02f); yield return null; } test("caught in " + limit.ToString("0") + " s", patrol == PatrolPart.Stopping); while (patrol == PatrolPart.Stopping && limit < 200) { limit += Time.deltaTime; bot.Push = Mathf.Clamp((speederAt.S - bot.S - 10) / 14, 0, 1); bot.Step(Time.deltaTime, true); if (bot.V < 1) MyCar.Stop(); yield return null; } yield return snap("2482-the-ticket", 0.05f); test("and paid", Save.speedWins > 0); yield return Until(() => !PatrolOn, 12); test("the car went back", !PatrolOn && !InCar);
            }
            PatrolEnd(null); Save.money = money; Save.minute = minute; yield return WheelRound(test, snap, 2484, 32);
        }
    }
}
