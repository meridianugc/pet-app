using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Madrid's moving parts: a night's shift inside the house where they print the money, the one real antique on the Sunday junk
    /// stalls, and twelve grapes on twelve bells under the clock. The places are in the CityMadrid files.
    public partial class Life
    {
        const float MintCap = 60000, MintSee = 15; const int GrapeBells = 12; const float GrapeBeat = 1.7f;
        Avatar mintLady, mintGuard, grapeMan; MintRun mint; GrapeRun grapes; AudioSource mintHum; readonly Avatar[] junkFolk = new Avatar[4];
        static Vector3 MintLadyAt => Madrid.M3(389, 0.03f, 178); static Vector3 GrapeAt => Madrid.SolAt; static Vector3 GrapeManAt => Madrid.SolAt + new Vector3(3, 0, 1.4f);
        /// The guard's round: in at the front, down one side, along the back, up the other.
        static readonly Vector2[] MintWay = { new Vector2(421, 191), new Vector2(421, 199.5f), new Vector2(412.7f, 201.5f), new Vector2(412.7f, 211.5f), new Vector2(421, 224), new Vector2(420, 234), new Vector2(436, 238), new Vector2(434, 224), new Vector2(429.3f, 211.5f), new Vector2(429.3f, 201.5f), new Vector2(421, 199.5f), new Vector2(421, 191) };
        static readonly Rect[] MintHide = { Rect.MinMaxRect(402.8f, 225, 405.2f, 227), Rect.MinMaxRect(408.8f, 227, 411.2f, 229), Rect.MinMaxRect(422.8f, 225, 425.2f, 227), Rect.MinMaxRect(428.8f, 228, 431.2f, 230), Rect.MinMaxRect(436.8f, 225, 439.2f, 227), Rect.MinMaxRect(441.8f, 232, 444.2f, 234) };

        void WireMadrid(Abroad.Land land)
        {
            var w = SpotThing(land.Root, "mintlady", "La Profesora", new Aurelia.DoorSpot { Door = MintLadyAt, Stand = MintLadyAt + new Vector3(0, 0, -1.6f), Face = 0, Ok = true }, new Vector3(1.2f, 2, 1));
            w.Add(new Act { Name = "Run the presses tonight", Minutes = 1, Trains = Skill.Business, Xp = 6, Anim = "idle", Blocked = s => mint != null ? "The night's running" : s.mintDay == s.day ? "One night is one night" : s.minute < 22 * 60 && s.minute >= 5 * 60 ? "The printers go home at ten at night" : null, OnDone = l => l.MintGo() });
            var h = SpotThing(land.Root, "minthatch", "The floor hatch", new Aurelia.DoorSpot { Door = Madrid.HatchAt, Stand = Madrid.HatchAt + new Vector3(1.8f, 0, 0), Face = 270, Ok = true }, new Vector3(2, 0.4f, 2));
            h.Add(new Act { Name = "Down the tunnel", Minutes = 1, Anim = "pickup", OnDone = l => l.MintOut() });
            for (int i = 0; i < 4; i++) { int n = i; var (x, z, yaw) = Madrid.JunkAt[i]; var q = Quaternion.Euler(0, yaw, 0); var o = Madrid.M3(x, 0, z); var j = SpotThing(land.Root, "junk" + i, JunkNames[i], new Aurelia.DoorSpot { Door = o + Vector3.up * 0.9f, Stand = o - q * Vector3.forward * 1.7f, Face = yaw, Ok = true }, new Vector3(2.4f, 1.4f, 2.4f)); j.Add(new Act { Name = "What's the good piece?", Minutes = 4, Anim = "idle", Blocked = s => JunkShut(s), OnDone = l => l.JunkAsk(n) }); j.Add(new Act { Name = "Buy it", Minutes = 2, Trains = Skill.Business, Xp = 8, Anim = "pickup", Blocked = s => JunkShut(s) ?? (s.junkDay == s.day ? "One deal a day, or they talk" : !CanBuy(s, JunkPrice(s, n)) ? "They want $" + JunkPrice(s, n).ToString("N0") : null), OnDone = l => l.JunkBuy(n) }); }
            var g = SpotThing(land.Root, "grapes", "Twelve grapes", new Aurelia.DoorSpot { Door = GrapeManAt, Stand = GrapeAt, Face = 65, Ok = true }, new Vector3(1.2f, 2, 1));
            g.Add(new Act { Name = "Eat them on the bells", Minutes = 1, Anim = "idle", Blocked = s => grapes != null ? "Chew!" : s.minute < 22 * 60 && s.minute >= 60 ? "He comes after ten at night" : null, OnDone = l => l.GrapesGo() });
        }

        void MadridTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "madrid" || !land.Built || land.Root == null) { if (mintLady != null || mintGuard != null || grapeMan != null || mint != null || grapes != null || mintHum != null || junkFolk[0] != null || junkFolk[2] != null) MadridGone(); return; }
            float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position; MintTick(land, me, dt); GrapeTick(me, dt); float m = Save.minute; bool late = m >= 22 * 60 || m < 5 * 60;
            void Stand(ref Avatar a, bool here, Vector3 at, float yaw, string model, int skin, int hair, int top, int bottom, string name) { float far = Flat(me - at).magnitude; if (a == null && here && far < 80) { a = Avatar.Spawn(land.Root, model, skin, hair, top, bottom, name); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.Play("idle", false, true); } else if (a != null && (!here || far > 110)) { Destroy(a.gameObject); a = null; } }
            Stand(ref mintLady, true, MintLadyAt, 180, "Suit_Female", 1, 0, 5, 5, "La Profesora"); Stand(ref grapeMan, m >= 22 * 60 || m < 60, GrapeManAt, 245, "OldClassy_Male", 1, 5, 5, 1, "The grape man");
            for (int i = 0; i < 4; i++) { var (x, z, yaw) = Madrid.JunkAt[i]; Stand(ref junkFolk[i], JunkShut(Save) == null, Madrid.M3(x, 0.03f, z) + Quaternion.Euler(0, yaw, 0) * new Vector3(0.4f, 0, 1.5f), yaw + 180, i == 0 ? "OldClassy_Female" : i == 1 ? "Casual_Bald" : i == 2 ? "OldClassy_Male" : "Casual3_Female", 1 + i % 2, i, i + 2, i, JunkNames[i]); }
            float loud = late ? Mathf.InverseLerp(46, 8, Flat(me - Madrid.M3(421, 0, 214)).magnitude) * (InCar ? 0.3f : 1) : 0; if (loud > 0 && mintHum == null) { var go = new GameObject("Presses"); go.transform.SetParent(land.Root, false); go.transform.position = Madrid.M3(421, 1.5f, 206); mintHum = go.AddComponent<AudioSource>(); mintHum.clip = Resources.Load<AudioClip>("PocketPet/AirAudio/under_hum"); mintHum.loop = true; mintHum.spatialBlend = 0.6f; mintHum.volume = 0; if (mintHum.clip != null) mintHum.Play(); }
            if (mintHum != null) { float good = mint == null ? 0.6f : 1 - (mint.Off[0] + mint.Off[1] + mint.Off[2]) / 3; mintHum.volume = Mathf.MoveTowards(mintHum.volume, loud * 0.7f, dt); mintHum.pitch = Mathf.Lerp(mintHum.pitch, 1.1f + good * 0.5f, dt * 2); if (loud <= 0 && mintHum.volume <= 0.001f) { Destroy(mintHum.gameObject); mintHum = null; } }
        }

        void MadridGone()
        {
            MintClear(); if (mintLady != null) Destroy(mintLady.gameObject); if (grapeMan != null) Destroy(grapeMan.gameObject); if (mintHum != null) Destroy(mintHum.gameObject); mintLady = grapeMan = null; mintHum = null; for (int i = 0; i < 4; i++) { if (junkFolk[i] != null) Destroy(junkFolk[i].gameObject); junkFolk[i] = null; } grapes = null;
        }

        // ---------- The Mint ----------

        class MintRun { public readonly float[] Off = { 0.15f, 0.3f, 0.2f }, Pace = { 0.034f, 0.046f, 0.04f }; public float Cash, T, Walk = 26, Seen, Pop, Way = -1; public bool In, Told; public int Rounds, Said; }

        void MintGo()
        {
            if (mint != null) return; if (Speed == 0) SetSpeed(1); mint = new MintRun(); Save.mintDay = Save.day; Hot(false); string line = Save.mintRuns == 0 ? "We don't steal it. Listen, it matters. We print it. Three presses, and they drift, so you keep them true. The paper comes out the back in the tunnel by itself. When the guard whistles, get behind something. And leave by the hatch in the floor. Never the door. The door counts." : "Same three presses. Same guard, new shoes, so he's quieter. The hatch, not the door."; if (mintLady != null) NpcLine(mintLady, line, 9); else Hud.Say(line, Hud.Gold, 8); SetWaypoint(Madrid.M3(421, 0, 186), "The press hall", null);
            void Hot(bool on) { gunOut = on; }
        }

        static bool MintBlocked(Vector2 a, Vector2 b, bool low)
        {
            foreach (var r in Madrid.Presses) if (MintCuts(r, a, b)) return true; if (low) foreach (var r in MintHide) if (MintCuts(r, a, b)) return true; return false;
        }
        static bool MintCuts(Rect r, Vector2 a, Vector2 b) { for (int i = 1; i < 24; i++) if (r.Contains(Vector2.Lerp(a, b, i / 24f))) return true; return false; }
        static Vector2 MintLocal(Vector3 p) => new Vector2(p.x - Madrid.OX, p.z - Madrid.OZ);

        void MintTick(Abroad.Land land, Vector3 me, float dt)
        {
            var r = mint; if (r == null || Speed == 0) return; dt = Mathf.Min(dt, 0.1f); var at = MintLocal(me); bool inside = !InCar && at.x > 393 && at.x < 449 && at.y > 188.6f && at.y < 248 && me.y < 6; r.T += dt;
            if (inside && !r.In) { r.In = true; if (waypoint != null) ClearWaypoint(false, true); Hud.Say("Keep all three needles in the green", Hud.Gold, 3); } if (!inside) { if (r.In) { MintLost(r.Cash > 500 ? "The front door counts paper. All of it. You leave with your hands up and your pockets out." : "You walked out. The presses didn't notice."); return; } if (r.T > 240) { mint = null; Toast("You never went in. La Profesora folds up her map.", true); } return; }
            // The presses drift; three in the green print best, one in the red prints rags.
            float sum = 0; int near = -1; float close = 3.4f; for (int i = 0; i < 3; i++) { r.Off[i] = Mathf.Min(1, r.Off[i] + r.Pace[i] * (1 + r.Rounds * 0.12f) * dt); sum += r.Off[i] < 0.35f ? 1 : r.Off[i] < 0.7f ? 0.5f : 0; var p = Madrid.Presses[i]; float d = Vector2.Distance(at, new Vector2(Mathf.Clamp(at.x, p.xMin, p.xMax), Mathf.Clamp(at.y, p.yMin, p.yMax))); if (d < close) { close = d; near = i; } }
            if (r.Cash < MintCap) { r.Cash = Mathf.Min(MintCap, r.Cash + sum / 3 * 520 * dt); if (r.Cash >= MintCap) Hud.Say("The tunnel's full. Get out.", Hud.Gold, 4); } if ((r.Pop += dt) > 1.6f) { r.Pop = 0; if (sum >= 3) Sfx("cloth1", 0.25f); else if (sum < 1.2f) Sfx("ui_error_004", 0.2f); }
            if (near >= 0) { int n = near; float off = r.Off[n]; JobButton("stopwatch", () => MintTrue(n), 1 - off, off < 0.35f ? Hud.Mint : off < 0.7f ? Hud.Gold : Hud.Coral); } else JobButton("money-bag", null, r.Cash / MintCap, sum >= 3 ? Hud.Mint : sum >= 1.5f ? Hud.Gold : Hud.Coral);
            int tens = Mathf.FloorToInt(r.Cash / 10000); if (tens > r.Said) { r.Said = tens; Hud.Say("$" + (tens * 10000).ToString("N0"), Hud.Mint, 1.6f); Sfx("cash_rustle", 0.35f); }
            // The guard whistles while he walks. That's the only warning, and it's a good one.
            if (r.Way < 0) { r.Walk -= dt; if (r.Walk < 5 && !r.Told) { r.Told = true; Sfx("whistle", 0.35f); Hud.Say("Somebody's whistling. Get behind something and stay low.", Hud.Coral, 3.5f); } if (r.Walk <= 0) { r.Way = 0; mintGuard = Avatar.Spawn(land.Root, "Casual_Male", 1, 1, 5, 5, "The night guard"); var g0 = Madrid.M3(MintWay[0].x, 0.06f, MintWay[0].y); mintGuard.transform.SetPositionAndRotation(g0, Quaternion.identity); mintGuard.Play("walk", false, true); } return; }
            if (mintGuard == null) { r.Way = -1; r.Walk = 20; r.Told = false; return; } int leg = Mathf.FloorToInt(r.Way); if (leg >= MintWay.Length - 1) { Destroy(mintGuard.gameObject); mintGuard = null; r.Way = -1; r.Told = false; r.Rounds++; r.Seen = 0; r.Walk = Mathf.Max(13, 27 - r.Rounds * 3); return; }
            var a = MintWay[leg]; var b = MintWay[leg + 1]; r.Way = Mathf.Min(leg + 1, r.Way + 2.1f * dt / Vector2.Distance(a, b)); var here = Vector2.Lerp(a, b, r.Way - leg); if (r.Way >= leg + 1) here = b; mintGuard.transform.position = Madrid.M3(here.x, 0.06f, here.y); mintGuard.transform.rotation = Quaternion.Slerp(mintGuard.transform.rotation, Quaternion.LookRotation(new Vector3(b.x - a.x, 0, b.y - a.y)), dt * 5);
            var to = at - here; float far = to.magnitude; var look = mintGuard.transform.forward; bool sees = far < 1.6f || far < MintSee && Vector2.Dot(to / Mathf.Max(0.01f, far), new Vector2(look.x, look.z)) > 0.55f && !MintBlocked(here, at, crouched); r.Seen = Mathf.Clamp01(r.Seen + (sees ? dt * Mathf.Lerp(2.4f, 0.8f, far / MintSee) : -dt * 0.5f)); if (r.Seen > 0.05f) JobButton("warning", null, r.Seen, Hud.Coral); if (r.Seen >= 1) { NpcLine(mintGuard, "Hey! You're not Paco!", 4); Sfx("whistle", 0.8f); MintLost("Caught beside a warm press. They keep the money, and they were very interested in the hatch."); }
        }

        void MintTrue(int n) { var r = mint; if (r == null) return; r.Off[n] = Mathf.Max(0, r.Off[n] - 0.34f); You.Look.Play("pickup"); Sfx("ui_click_002", 0.5f); Haptics.Hit(0.3f); if (r.Off[n] < 0.05f) Sfx("impactBell_heavy_000", 0.12f); }

        void MintOut()
        {
            var r = mint; Sfx("lock_open", 0.5f); float cash = r != null ? r.Cash : 0; MintClear(); You.ResetAll(); You.Place(Madrid.MintBack, 90); upLast = You.transform.position; Rig.Yaw = 90; Rig.Snap(); Abroad.Stream(Madrid.MintBack, true); if (r == null) { Toast("A damp tunnel, forty steps, and a trapdoor behind the building."); return; }
            int pay = Mathf.RoundToInt(cash / 100) * 100; if (pay < 500) { Toast("You came up with ink on your hands and nothing else.", true); return; } Save.money += pay; Save.mintRuns++; Save.mintBest = Mathf.Max(Save.mintBest, pay); Save[Need.Fun] += 20; Save[Need.Energy] -= 8; GainXp(Skill.Business, 30); Sfx("cash_rustle", 0.7f); Sfx("jingle_skill", 0.6f); Haptics.Hit(0.5f); Toast("$" + pay.ToString("N0") + ", still warm. Nobody's missing any money tonight. There's just a little more of it.");
        }
        void MintLost(string why) { MintClear(false); Save[Need.Fun] -= 6; Toast(why, true); }
        void MintClear(bool all = true) { mint = null; if (mintGuard != null) Destroy(mintGuard.gameObject, all ? 0 : 6); mintGuard = null; }

        // ---------- The junk stalls ----------

        static readonly string[] JunkNames = { "Doña Pilar's table", "Nacho's bargains", "The colonel's things", "Lola's blanket" };
        static readonly (string what, int worth)[] JunkGood = { ("a pocket watch with a cracked glass", 21000), ("a little saint with one hand", 34000), ("a blue plate, chipped", 16000), ("a fan with a bullfight on it", 12500), ("a brass sextant", 18500), ("a small dark painting of a goat", 46000), ("a guitar with three strings", 28000) };
        static readonly string[] JunkTrue = { "That? It was in the bottom of my aunt's sewing box. There's a name scratched inside, but it's not a name I know. Take it, it's heavy.", "I don't like it. It's got little marks underneath and my wife says it looks at her. Make me an offer.", "Oh, that's just what the other things were wrapped around. It's been in the family since the house. Dusty, no?", "My grandfather brought it home and never said from where. The back's worn right through from hands. I only want it off the table." };
        static readonly string[] JunkFalse = { "Museum quality! The museum begged me! It comes with a certificate. I print them myself. I mean, I have them printed.", "Four hundred years old, my friend, and look, like new! Not a scratch! They built to last.", "Only one in the world. I've got two more at home if you like it.", "King Alfonso himself held this. You can tell from the sticker.", "For you, special price, because you've got an honest face. Everybody today has an honest face.", "Genuine! Smell it. That's old. That's not shoe polish." };
        static int JunkReal(LifeSave s) => new System.Random(s.day * 31 + 7).Next(4);
        static int JunkPrice(LifeSave s, int n) => 900 + new System.Random(s.day * 57 + n * 13).Next(22) * 100;
        static (string what, int worth) JunkPiece(LifeSave s, int n) => JunkGood[(s.day * 3 + n * 2) % JunkGood.Length];
        static string JunkShut(LifeSave s) => s.minute < 8 * 60 || s.minute >= 16 * 60 ? "The stalls are up from eight to four" : null;

        void JunkAsk(int n) { string line = JunkReal(Save) == n ? JunkTrue[(Save.day + n) % JunkTrue.Length] : JunkFalse[(Save.day * 5 + n) % JunkFalse.Length]; line = "It's " + JunkPiece(Save, n).what + ". $" + JunkPrice(Save, n).ToString("N0") + ". " + line; if (junkFolk[n] != null) NpcLine(junkFolk[n], line, 9); else Hud.Say(line, Hud.Gold, 8); }
        void JunkBuy(int n)
        {
            if (Save.junkDay == Save.day) return; int price = JunkPrice(Save, n); if (!CanBuy(Save, price)) return; Spend(price, "The flea market"); Save.junkDay = Save.day; var (what, worth) = JunkPiece(Save, n); if (JunkReal(Save) == n) { Save.junkFinds++; Earn(worth, "An antique"); Sfx("cash_rustle", 0.6f); Sfx("jingle_skill", 0.6f); Save[Need.Fun] += 14; GainXp(Skill.Business, 30); Toast("It's real. The auction house on Calle de Alcalá goes very quiet, and then pays $" + worth.ToString("N0") + " for " + what + "."); }
            else { Earn(price / 10, "A souvenir"); Sfx("ui_error_004", 0.4f); Toast("Made last spring, in a shed. The real one was on another table. You get $" + (price / 10).ToString("N0") + " for it as a souvenir.", true); }
        }

        // ---------- Twelve grapes ----------

        class GrapeRun { public float T; public int Bell, Ate; public bool Bit; }
        void GrapesGo() { if (grapes != null) return; if (Speed == 0) SetSpeed(1); grapes = new GrapeRun { T = -3.4f }; You.Place(GrapeAt, 180); upLast = GrapeAt; Rig.Yaw = 180; Rig.ShoulderPitch = -14; Rig.Snap(); string line = "One on every bell. Not before. If you laugh, you choke, and if you choke, it's a bad year. Look at the clock."; if (grapeMan != null) NpcLine(grapeMan, line, 4); else Hud.Say(line, Hud.Gold, 4); }
        void GrapeBite() { var g = grapes; if (g == null || g.T < 0) return; float off = Mathf.Abs(g.T - Mathf.Round(g.T / GrapeBeat) * GrapeBeat); if (g.Bit) { Sfx("ui_error_004", 0.3f); return; } g.Bit = true; You.Look.Play("eating"); if (off < 0.36f) { g.Ate++; Sfx("ui_confirmation_002", 0.35f); Haptics.Hit(0.3f); } else Sfx("ui_error_004", 0.3f); }
        void GrapeTick(Vector3 me, float dt)
        {
            var g = grapes; if (g == null || Speed == 0) return; if (InCar || Flat(me - GrapeAt).magnitude > 12) { grapes = null; Toast("You walked off with your mouth full.", true); return; } float was = g.T; g.T += Mathf.Min(dt, 0.1f); if (g.T < -GrapeBeat / 2) { JobButton("bell", null, 0, Hud.Gold); return; }
            if (Mathf.FloorToInt(was / GrapeBeat + 0.5f) != Mathf.FloorToInt(g.T / GrapeBeat + 0.5f)) g.Bit = false; int bell = Mathf.FloorToInt(g.T / GrapeBeat) + 1; if (g.T >= 0 && bell > g.Bell && g.Bell < GrapeBells) { g.Bell++; Sfx("impactBell_heavy_000", 0.7f); } float near = 1 - Mathf.Abs(g.T / GrapeBeat - Mathf.Round(g.T / GrapeBeat)) * 2; JobButton("bell", GrapeBite, near, g.Bit ? Hud.Mint : near > 0.6f ? Hud.Gold : Hud.Coral);
            if (g.T > (GrapeBells - 0.5f) * GrapeBeat) GrapesDone();
        }
        void GrapesDone()
        {
            int n = grapes.Ate; grapes = null; Save.grapeBest = Mathf.Max(Save.grapeBest, n); bool first = Save.grapeDay != Save.day; Save.grapeDay = Save.day; Save[Need.Hunger] += 4; if (first) { Save[Need.Fun] += 4 + n; Save[Need.Social] += 4 + n; } if (n >= 12) { PlayClip(Resources.Load<AudioClip>("PocketPet/Holiday/cheer"), 0.7f); Sfx("jingle_skill", 0.6f); if (first) { Save.money += 1200; Sfx("cash_rustle", 0.4f); } Toast("Twelve out of twelve. The whole square cheers for itself." + (first ? " The grape man had $1,200 on you." : "")); }
            else Toast(n + " of twelve. " + (n > 8 ? "A good year, with a few flat tires in it." : n > 4 ? "A year like most years." : "You look like a hamster. Be careful in spring."));
        }

        // ---------- Test pictures ----------

        IEnumerator MadridShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => Madrid.M3(x, y, z); yield return look("plaza-mayor", W(60, 1.7f, -400), W(110, 9, -340), 78, 18); yield return look("gran-via-night", W(60, 1.7f, -90), W(-60, 14, -60), 74, 21.5f); yield return look("cibeles", W(270, 1.7f, -140), W(320, 12, -90), 76, 19); yield return look("retiro-lake", W(612, 1.7f, -200), W(720, 6, -150), 76, 18); yield return look("crystal-palace", W(788, 1.7f, -376), W(788, 10, -318), 76, 11); yield return look("debod-sunset", W(-540, 17.7f, -108), W(-540, 20, -50), 74, 20.3f); yield return look("leaning-gate", W(290, 1.7f, 340), W(290, 40, 424), 80, 17); yield return look("ventas-inside", W(640, 1.7f, 168), W(690, 10, 180), 80, 21.8f);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            IEnumerator Stand(Vector3 p, float yaw, Rooftops.Deck on = null) { You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false; if (on == null) You.Place(p, yaw); else { p.y = on.Y; You.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); Rooftops.On = on; Rooftops.Aloft = true; } upLast = You.transform.position; Rig.Yaw = yaw; Rig.Snap(); Abroad.Stream(p, true); yield return Play(0.6f); }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); int money = Save.money; float minute = Save.minute; Save.minute = 23 * 60; Save.mintDay = -1; Save.mintRuns = 0;
            // One night at the Mint.
            string shut = ""; for (int i = 0; i + 1 < MintWay.Length; i++) for (float t = 0; t <= 1; t += 0.05f) { var p = Vector2.Lerp(MintWay[i], MintWay[i + 1], t); if (!Town.Walkable(W(p.x, 0.06f, p.y))) { shut += $" {p.x:0},{p.y:0}"; break; } } test("the guard's round is open" + shut, shut == "");
            yield return Stand(MintLadyAt + new Vector3(0, 0, -1.8f), 0); test("La Profesora is outside", mintLady != null); MintGo(); yield return snap("2510-la-profesora", 0.2f); test("the front door's open to walk through", Town.Walkable(W(421, 0, 187)) && Town.Walkable(W(421, 0, 188.5f)) && Town.Walkable(W(421, 0, 192))); yield return Stand(W(421, 0, 199), 0); test("the night's running", mint != null && mint.In); yield return snap("2511-the-press-hall", 0.1f);
            yield return Stand(W(412.7f, 0, 207), 270); if (mint != null) { mint.Off[0] = 0.8f; mint.Walk = 60; } for (int i = 0; i < 3; i++) MintTrue(0); test("a press comes true", mint != null && mint.Off[0] < 0.2f); float before = mint != null ? mint.Cash : 0; yield return Play(2); test("it prints", mint != null && mint.Cash > before + 100); yield return snap("2512-keep-it-true", 0.1f);
            if (mint != null) { mint.Walk = 0.1f; mint.Cash = 24000; } yield return Stand(W(400, 0, 230), 90); yield return Play(1); test("the guard's on his round", mintGuard != null); yield return snap("2513-the-guard", 0.1f); if (mint != null) { mint.Seen = 0; } MintOut(); test("out through the tunnel with the money", mint == null && Save.mintRuns == 1 && Save.money > money + 20000 && Town.Walkable(You.transform.position));
            Save.mintDay = -1; MintGo(); yield return Stand(W(421, 0, 199.5f), 180); if (mint != null) { mint.Off[0] = 0; mint.Walk = 0.05f; } for (float t = 0; t < 14 && mint != null; t += Time.deltaTime) yield return null; test("and he catches you standing in the open", mint == null && Save.mintRuns == 1);
            // Twelve grapes.
            Save.minute = 23.9f * 60; Save.grapeDay = -1; yield return Stand(GrapeAt, 180); test("the grape man's here", grapeMan != null); GrapesGo(); test("grapes in hand", grapes != null); for (int i = 0; i < GrapeBells && grapes != null; i++) { grapes.T = i * GrapeBeat; grapes.Bit = false; GrapeBite(); if (i == 5) yield return snap("2514-twelve-grapes", 0.02f); yield return null; } test("twelve eaten", grapes == null || grapes.Ate == 12); if (grapes != null) grapes.T = GrapeBells * GrapeBeat; yield return Play(0.3f); test("and it's a good year", grapes == null && Save.grapeBest == 12);
            // The junk stalls: ask all four, buy the shy one.
            Save.minute = 11 * 60; Save.junkDay = -1; int finds = Save.junkFinds, real = JunkReal(Save); var (jx, jz, jy) = Madrid.JunkAt[real]; yield return Stand(W(jx, 0, jz) - Quaternion.Euler(0, jy, 0) * Vector3.forward * 1.7f, jy); test("somebody's behind the table", junkFolk[real] != null); test("you can stand at every table", Array.TrueForAll(Madrid.JunkAt, j => Town.Walkable(W(j.x, 0, j.z) - Quaternion.Euler(0, j.yaw, 0) * Vector3.forward * 1.7f))); JunkAsk(real); yield return snap("2515-the-flea-market", 0.2f); Save.money = 90000; JunkBuy(real); test("the shy one's the real one", Save.junkFinds == finds + 1 && Save.money > 95000);
            yield return Stand(W(90, 0, -320), 180, Madrid.MayorDeck); yield return snap("2516-over-the-square", 0.1f); yield return Stand(W(340, 0, -80), 220, Madrid.CityHallDeck); yield return snap("2517-over-cibeles", 0.1f); Save.money = money; Save.minute = minute; Save.mintDay = Save.junkDay = Save.grapeDay = -1; Save.mintRuns = Save.mintBest = Save.junkFinds = Save.grapeBest = 0; Rooftops.On = null; Rooftops.Aloft = false; You.ResetAll();
        }
    }
}
