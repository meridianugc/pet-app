using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Barcelona's moving parts: the bag thief you run down over the roofs of the old town, the tower built out of people in the big
    /// square, the fountain that dances in color below the palace, and the lizard everybody has to touch. The places are in the
    /// CityBarcelona files.
    public partial class Life
    {
        const float BagTime = 55, BagPace = 5.6f, CastellStep = 1.42f; const int BagPay = 900, CastellPay = 1500;
        Avatar bagWoman, bagThief, castellBoss; BagRun bag; Castell castell; Transform magicTree; AudioSource magicMusic; readonly List<(Transform t, int ring, float at)> magicJets = new List<(Transform, int, float)>(); readonly Material[] magicInk = new Material[4]; bool magicSaid;
        /// The way he runs: round one courtyard, over the bridge, round the other, and back.
        static readonly Vector2[] BagWay = { new Vector2(72, -330.4f), new Vector2(43, -330.4f), new Vector2(43, -299.4f), new Vector2(72, -299.4f), new Vector2(75, -315), new Vector2(90, -315), new Vector2(112, -315), new Vector2(112, -330.4f), new Vector2(133, -330.4f), new Vector2(167, -330.4f), new Vector2(167, -299.4f), new Vector2(133, -299.4f), new Vector2(112, -299.4f), new Vector2(112, -315), new Vector2(90, -315), new Vector2(75, -315) };
        static Vector3 BagWomanAt => Barcelona.B3(64, 0.02f, -356.4f); static Vector3 CastellAt => Barcelona.B3(10, 0.03f, -67); static Vector3 CastellStand => Barcelona.B3(10, 0.03f, -71.2f); static Vector3 CastellBossAt => Barcelona.B3(6, 0.03f, -73);

        void WireBarcelona(Abroad.Land land)
        {
            var w = SpotThing(land.Root, "bagwoman", "Montse, very angry", new Aurelia.DoorSpot { Door = BagWomanAt, Stand = Barcelona.B3(64, 0, -358), Face = 0, Ok = true }, new Vector3(1.2f, 2, 1));
            w.Add(new Act { Name = "Go after the bag", Minutes = 1, Trains = Skill.Fitness, Xp = 6, Anim = "idle", Blocked = s => bag != null ? "He's getting away" : s.bagDay == s.day ? "Nobody's been robbed since" : null, OnDone = l => l.BagGo() });
            var c = SpotThing(land.Root, "castellboss", "Quim, head of the tower", new Aurelia.DoorSpot { Door = CastellBossAt, Stand = Barcelona.B3(6, 0, -74.6f), Face = 0, Ok = true }, new Vector3(1.2f, 2, 1));
            c.Add(new Act { Name = "Hold up the tower", Minutes = 1, Trains = Skill.Fitness, Xp = 10, Anim = "idle", Blocked = s => castell != null ? "You're holding it" : s.minute < 10 * 60 || s.minute >= 22 * 60 ? "They build from ten in the morning" : null, OnDone = l => l.CastellGo() });
            var d = SpotThing(land.Root, "mosaicdragon", "The mosaic lizard", new Aurelia.DoorSpot { Door = Barcelona.DragonAt, Stand = Barcelona.DragonAt + new Vector3(0, -2.2f, -3.4f), Face = 0, Ok = true }, new Vector3(2.4f, 2.4f, 4));
            d.Add(new Act { Name = "Touch it for luck", Minutes = 2, Anim = "pickup", Gain = 6, Main = Need.Fun, Done = "Cold, smooth, and worn down by a hundred years of hands." });
        }

        void BarcelonaTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "barcelona" || !land.Built || land.Root == null) { if (bagWoman != null || castellBoss != null || magicTree != null || bag != null || castell != null) BarcelonaGone(); return; }
            float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position; BagTick(land, me, dt); CastellTick(land, me, dt); MagicTick(land, me);
            void Stand(ref Avatar a, bool here, Vector3 at, float yaw, string model, int skin, int hair, int top, int bottom, string name) { float far = Flat(me - at).magnitude; if (a == null && here && far < 90) { a = Avatar.Spawn(land.Root, model, skin, hair, top, bottom, name); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.Play("idle", false, true); } else if (a != null && (!here || far > 120)) Destroy(a.gameObject); }
            Stand(ref bagWoman, true, BagWomanAt, 180, "Casual3_Female", 1, 2, 5, 3, "Montse"); Stand(ref castellBoss, true, CastellBossAt, 180, "Casual_Bald", 1, 3, 7, 1, "Quim");
        }

        void BarcelonaGone()
        {
            foreach (var a in new[] { bagWoman, castellBoss, bagThief }) if (a != null) Destroy(a.gameObject); bag = null; CastellClear(); if (magicTree != null) Destroy(magicTree.gameObject); magicTree = null; magicJets.Clear(); magicMusic = null;
        }

        // ---------- The bag ----------

        class BagRun { public bool Up; public float Clock = BagTime, V, D, Trip; public int Next = 1, Way = 1; public Vector3 At; public float Near = 99; }
        static Vector3 BagSpot(int i) { var p = BagWay[(i % BagWay.Length + BagWay.Length) % BagWay.Length]; return Barcelona.B3(p.x, Barcelona.RoofDeck != null ? Barcelona.RoofDeck.Y : 15, p.y); }

        void BagGo()
        {
            var land = Abroad.Here; if (bag != null || land == null || Barcelona.RoofDeck == null) return; if (Speed == 0) SetSpeed(1); bag = new BagRun { At = BagSpot(0) }; Save.bagDay = Save.day;
            string line = Save.bagWins == 0 ? "He's got my bag! Forty years I've lived here and he takes MY bag. He went up that ladder. They all go up. Up there it's one roof, all the way over the bridge. Go, go!" : "Again! The same ladder! Do they hold meetings up there?"; if (bagWoman != null) NpcLine(bagWoman, line, 7); else Hud.Say(line, Hud.Gold, 6); SetWaypoint(Barcelona.B3(60, 0, -354.4f), "The ladder", null);
            if (bagThief != null) Destroy(bagThief.gameObject); bagThief = Avatar.Spawn(land.Root, "Casual2_Male", 1, 4, 0, 6, "The thief"); bagThief.transform.SetPositionAndRotation(bag.At, Quaternion.Euler(0, 180, 0)); bagThief.Play("idle", false, true); var k = new Kit(); k.Box(Shapes.Mat(Shapes.Hex("#C8322E"), 0.3f), new Vector3(0.34f, 0.95f, -0.04f), new Vector3(0.14f, 0.3f, 0.4f), 0, 1, true, true); k.Tube(Shapes.Mat(Shapes.Hex("#8E1F1C"), 0.3f), new Vector3(0.34f, 1.08f, -0.18f), new Vector3(0.1f, 1.46f, 0), 0.02f, 4); k.Build(bagThief.transform, "Bag", false, true);
        }

        void BagTick(Abroad.Land land, Vector3 me, float dt)
        {
            var b = bag; if (b == null) { if (bagThief != null && Flat(me - bagThief.transform.position).magnitude > 60) Destroy(bagThief.gameObject); return; } if (bagThief == null) { bag = null; return; } if (Speed == 0) return; dt = Mathf.Min(dt, 0.1f); bool roof = Rooftops.On == Barcelona.RoofDeck && !InCar; float gap = Flat(me - b.At).magnitude; b.Near = gap;
            if (!b.Up) { if (Flat(me - BagWomanAt).magnitude > 260) { BagLost("You walked off. So did he."); return; } if (!roof) return; b.Up = true; if (waypoint != null) ClearWaypoint(false, true); Hud.Say("There! Red bag!", Hud.Coral, 2); Sfx("whistle", 0.5f); bagThief.Play("run", false, true); }
            if ((b.Clock -= dt) <= 0) { BagLost("He went down somebody's stairs, and the stairs have three doors."); return; } JobButton("man-running", null, b.Clock / BagTime, b.Clock < 12 ? Hud.Coral : Hud.Gold);
            if (b.Trip > 0) { b.Trip -= dt; b.V = Mathf.MoveTowards(b.V, 0.4f, dt * 14); if (b.Trip <= 0) bagThief.Play("run", false, true); }
            else
            {
                // He's as fast as you are for a while, then he's got a smoker's lungs. Get close and he bolts; at a corner he skids.
                float tired = Mathf.Lerp(1, 0.74f, Mathf.InverseLerp(BagTime - 6, BagTime * 0.45f, b.Clock)), want = BagPace * tired * (gap < 4 ? 1.12f : gap > 22 ? 0.72f : 1); b.V = Mathf.MoveTowards(b.V, want, dt * 7);
            }
            var to = BagSpot(b.Next); var d = Flat(to - b.At); float step = b.V * dt; if (d.magnitude <= step + 0.05f) { b.At = to; int was = b.Next; b.Next += b.Way; b.V *= 0.62f; if (gap > 9 && UnityEngine.Random.value < 0.12f) { b.Trip = 0.9f; bagThief.Play("roll", true, true); } var on = Flat(BagSpot(b.Next) - b.At).normalized; if (roof && gap < 16 && Vector3.Dot(on, Flat(me - b.At).normalized) > 0.8f) { b.Way = -b.Way; b.Next = was + b.Way; } }
            else { b.At += d.normalized * step; bagThief.transform.rotation = Quaternion.Slerp(bagThief.transform.rotation, Quaternion.LookRotation(d), dt * 10); } bagThief.transform.position = b.At;
            if (roof && gap < 1.35f) BagWon();
        }

        void BagLost(string why) { bag = null; if (bagThief != null) Destroy(bagThief.gameObject); Toast(why, true); Save.bagDay = Save.day - (Save.bagWins == 0 ? 1 : 0); }
        void BagWon()
        {
            float left = bag.Clock; bag = null; bagThief.Play("defeat", true, true); You.Look.Play("punch"); Sfx("impactGeneric_light_002", 0.8f); Haptics.Hit(0.8f); Save.bagWins++; int pay = BagPay + Mathf.RoundToInt(left) * 14; Save.money += pay; Save[Need.Fun] += 14; Save[Need.Energy] -= 6; GainXp(Skill.Fitness, 26); Sfx("cash_rustle", 0.5f);
            if (Save.bagWins == 1) { Sfx("jingle_skill", 0.6f); Toast("Got him, with " + Mathf.CeilToInt(left) + " seconds of breath left. Montse pays you $" + pay.ToString("N0") + " out of the bag. There was a lot more in there than she said."); } else Toast("Got him. $" + pay.ToString("N0") + " from Montse, and she's asking the neighbors about you.");
        }

        // ---------- The tower made of people ----------

        class Castell { public int Goal, Floors; public float Next = 2.5f, Hold, Done; public Vector2 Lean, V; public readonly List<(Avatar who, int floor, float a, float up)> People = new List<(Avatar, int, float, float)>(); public bool Down; public float Fall; public float Seed; }
        bool CastellHold(Vector3 push, bool run, float dt)
        {
            var c = castell; if (c == null) return false; if (c.Down || Speed == 0) return true; dt = Mathf.Min(dt, 0.05f); float t = Time.time, hard = 0.55f + c.Floors * 0.13f; var wind = new Vector2(Mathf.PerlinNoise(t * 0.55f, c.Seed) - 0.5f, Mathf.PerlinNoise(c.Seed, t * 0.55f) - 0.5f) * 1.7f * hard;
            c.V += (c.Lean * (0.9f + c.Floors * 0.16f) + wind + new Vector2(push.x, push.z) * 2.6f) * dt; c.V *= Mathf.Exp(-dt * 0.9f); c.Lean += c.V * dt; return true;
        }

        void CastellGo()
        {
            var land = Abroad.Here; if (castell != null || land == null) return; if (Speed == 0) SetSpeed(1); You.ResetAll(); gunOut = false; castell = new Castell { Goal = Mathf.Clamp(Save.castellBest + 1, 5, 9), Seed = UnityEngine.Random.value * 90 }; You.Mover = CastellHold; You.transform.SetPositionAndRotation(CastellStand, Quaternion.identity); upLast = CastellStand; You.Look.Play("idle"); Rig.Yaw = 0; Rig.ShoulderPitch = -16; Rig.Snap();
            for (int i = 0; i < 8; i++) CastellAdd(land, 0, i * Mathf.PI / 4 + 0.39f); string line = castell.Goal == 5 ? "You. Shoulders like that, you go in the base. Hold my belt. When it leans, push against it. Five floors today, and don't look up, looking up is how it falls." : castell.Goal + " floors. We've " + (castell.Goal > 7 ? "done that twice since my grandfather." : "got the people. Have you got the back?"); if (castellBoss != null) NpcLine(castellBoss, line, 6); else Hud.Say(line, Hud.Gold, 6);
        }

        void CastellAdd(Abroad.Land land, int floor, float a)
        {
            string[] who = { "Casual_Male", "Casual2_Male", "Casual_Bald", "Casual3_Male", "Casual2_Female", "Casual3_Female" }; int n = castell.People.Count; bool top = floor == castell.Goal; var v = Avatar.Spawn(land.Root, who[top ? 5 : floor > 3 ? 4 + n % 2 : n % 4], 1 + n % 2, n % 5, 7, 1, "Casteller"); if (floor > 0) v.transform.localScale = Vector3.one * (1 - floor * 0.035f) * (top ? 0.78f : 1); v.Play("idle", false, true); castell.People.Add((v, floor, a, floor == 0 ? 1 : 0));
        }

        void CastellTick(Abroad.Land land, Vector3 me, float dt)
        {
            var c = castell; if (c == null) return; if (You.Mover != CastellHold || InCar) { CastellClear(); return; } You.transform.position = upLast = CastellStand; if (Speed == 0) return; dt = Mathf.Min(dt, 0.1f); float bad = c.Lean.magnitude;
            if (!c.Down)
            {
                if (bad > 1) { c.Down = true; c.Fall = 0; foreach (var (w, _, _, _) in c.People) if (w != null) w.Play("defeat", true, true); Sfx("impactGeneric_light_002", 0.9f); Haptics.Hit(1); }
                else if (c.Floors < c.Goal) { if ((c.Next -= dt) <= 0) { c.Floors++; c.Next = 3.2f; int many = c.Floors == c.Goal ? 1 : c.Floors == c.Goal - 1 ? 2 : 3; for (int i = 0; i < many; i++) CastellAdd(land, c.Floors, i * Mathf.PI * 2 / many + c.Floors * 0.5f); Sfx("cloth1", 0.5f); if (c.Floors == c.Goal) { Hud.Say("The little one's going up. Nobody breathe.", Hud.Gold, 2.5f); c.Hold = 4.5f; } } }
                else if ((c.Hold -= dt) <= 0) { CastellWon(); return; } JobButton("man-standing", null, 1 - Mathf.Clamp01(bad), bad > 0.62f ? Hud.Coral : Hud.Gold);
            }
            else if ((c.Fall += dt) > 2.6f) { int f = c.Floors; CastellClear(); Save[Need.Energy] -= 5; GainXp(Skill.Fitness, 6 + f * 2); Toast("Down she comes, floor by floor, into a hundred arms. Nobody's hurt. Quim counts heads and says: again.", true); return; }
            for (int i = 0; i < c.People.Count; i++)
            {
                var (w, floor, a, up) = c.People[i]; if (w == null) continue; if (up < 1) { up = Mathf.Min(1, up + dt / 1.5f); c.People[i] = (w, floor, a, up); } float h = floor * CastellStep * (floor > 0 ? Mathf.SmoothStep(0, 1, up) : 0), r = floor == 0 ? 1.75f : floor == c.Goal ? 0 : floor == c.Goal - 1 ? 0.26f : 0.46f; var lean = c.Lean * (h * h * 0.012f); var o = CastellAt + new Vector3(Mathf.Cos(a) * r + lean.x, h, Mathf.Sin(a) * r + lean.y);
                if (c.Down && floor > 0) { float t = Mathf.Max(0, c.Fall - (c.Goal - floor) * 0.12f); o += new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * t * 1.5f; o.y = Mathf.Max(CastellAt.y + 0.02f, o.y - 4.9f * t * t); } w.transform.position = o; if (!c.Down) w.transform.rotation = Quaternion.Euler(c.Lean.y * h * 1.2f, Mathf.Atan2(-Mathf.Cos(a), -Mathf.Sin(a)) * Mathf.Rad2Deg, -c.Lean.x * h * 1.2f);
            }
        }

        void CastellWon()
        {
            int f = castell.Goal; foreach (var (w, floor, _, _) in castell.People) if (w != null && floor == f) w.Play("victory", true, true); bool best = f > Save.castellBest, paid = Save.castellDay != Save.day; Save.castellBest = Mathf.Max(f, Save.castellBest); Save.castellDay = Save.day; int pay = best || paid ? CastellPay * (f - 3) / 2 : 0; if (pay > 0) { Save.money += pay; Sfx("cash_rustle", 0.5f); }
            PlayClip(Resources.Load<AudioClip>("PocketPet/Holiday/cheer"), 0.7f); Sfx("jingle_skill", 0.6f); Haptics.Hit(0.6f); Save[Need.Fun] += 18; Save[Need.Social] += 22; Save[Need.Energy] -= 8; GainXp(Skill.Fitness, 14 + f * 4); Toast(f + " floors, and a hand in the air at the top." + (pay > 0 ? " The city gives the club a prize, and your share's $" + pay.ToString("N0") + "." : "") + (f < 9 ? " Next time, " + (f + 1) + "." : " There isn't a ten. Not one anybody's seen.")); CastellClear();
        }
        void CastellClear() { var c = castell; castell = null; if (c == null) return; foreach (var (w, _, _, _) in c.People) if (w != null) Destroy(w.gameObject); if (You.Mover == CastellHold) { You.Mover = null; You.ResetAll(); You.Look.Play("idle"); } }

        // ---------- The fountain below the palace ----------

        /// From eight to midnight: every drop colored, never the same way twice in a row.
        void MagicTick(Abroad.Land land, Vector3 me)
        {
            float m = Save.minute; bool on = m >= 20 * 60; float far = Flat(me - Barcelona.MagicAt).magnitude, dt = Time.deltaTime; if (magicTree == null) { if (!on || far > 330) return; MagicMake(land); magicSaid = false; } if (!on || far > 420) { magicMusic.volume = Mathf.MoveTowards(magicMusic.volume, 0, dt * 0.6f); foreach (var j in magicJets) { var s = j.t.localScale; s.y = Mathf.MoveTowards(s.y, 0.01f, dt * 16); j.t.localScale = s; } if (magicMusic.volume <= 0.001f) { Destroy(magicTree.gameObject); magicTree = null; magicJets.Clear(); } return; }
            if (!magicMusic.isPlaying && magicMusic.clip != null) magicMusic.Play(); magicMusic.volume = Mathf.MoveTowards(magicMusic.volume, 0.75f, dt * 0.5f); float t = Time.time; int act = Mathf.FloorToInt(t / 8) % 4; for (int i = 0; i < 4; i++) { var ink = Color.HSVToRGB(Mathf.Repeat(t * 0.035f + i * (act == 1 ? 0.02f : 0.13f), 1), act == 3 && i == 0 ? 0.1f : 0.62f, 1); magicInk[i].color = ink; if (magicInk[i].HasProperty("_EmissionColor")) magicInk[i].SetColor("_EmissionColor", ink * 1.3f); }
            foreach (var j in magicJets) { float a = j.at, h = j.ring == 0 ? act == 3 ? 30 * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 0.8f)), 2) + 8 : 13 + 5 * Mathf.Sin(t * 1.1f + a) : (act == 0 ? 4 + 3 * Mathf.Sin(a * 3 - t * 2) : act == 1 ? 5 + 3 * Mathf.Sin(t * 1.6f + j.ring) : act == 2 ? 3 + 4 * Mathf.Abs(Mathf.Sin(a * 2 + t)) : 7 - j.ring) * (1.6f - j.ring * 0.26f), tilt = j.ring == 0 ? 0 : act == 2 ? -24 : 12 * Mathf.Sin(t * 0.8f + j.ring); var s = j.t.localScale; s.y = Mathf.Lerp(s.y, h, dt * 4); j.t.localScale = s; j.t.localRotation = Quaternion.Euler(tilt * Mathf.Sin(a), 0, -tilt * Mathf.Cos(a)); }
            if (!magicSaid && far < 60 && !InCar) { magicSaid = true; Save[Need.Fun] += 14; if (Save.First("magicfountain")) Hud.Say("A thousand people say 'oh' in forty languages.", Hud.Gold, 4); }
        }

        void MagicMake(Abroad.Land land)
        {
            magicTree = new GameObject("Magic fountain").transform; magicTree.SetParent(land.Root, false); magicTree.position = Barcelona.MagicAt; magicJets.Clear(); for (int i = 0; i < 4; i++) magicInk[i] = new Material(Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#DDF2FB" : "#DCF2FA")));
            for (int r = 0; r < 4; r++) { var k = new Kit(); var ink = magicInk[r]; k.Cyl(ink, Vector3.zero, 0.11f, 0.8f, 6, true, 0.5f, 0.17f); k.Cyl(ink, Vector3.up * 0.8f, 0.17f, 0.2f, 6, true, 0.5f, 0.4f); var one = new GameObject("Jet"); one.transform.SetParent(magicTree, false); k.Build(one.transform, "Water", false, true); int n = r == 0 ? 7 : 8 + r * 7; float far = r == 0 ? 1.1f : 1.6f + r * 3.6f, y = r == 0 ? 0 : r < 3 ? -0.9f : -1.7f; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; var t = Instantiate(one, magicTree).transform; t.localPosition = new Vector3(Mathf.Cos(a) * far, y, Mathf.Sin(a) * far); t.localScale = new Vector3(r == 0 ? 1.7f : 1, 0.01f, r == 0 ? 1.7f : 1); magicJets.Add((t, r, a)); } one.SetActive(false); }
            magicMusic = magicTree.gameObject.AddComponent<AudioSource>(); magicMusic.clip = Resources.Load<AudioClip>("PocketPet/Radio/waltz"); magicMusic.loop = true; magicMusic.spatialBlend = 1; magicMusic.minDistance = 40; magicMusic.maxDistance = 260; magicMusic.rolloffMode = AudioRolloffMode.Linear; magicMusic.volume = 0;
        }

        // ---------- Test pictures ----------

        IEnumerator BarcelonaShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => Barcelona.B3(x, y, z); yield return look("rambla", W(10, 1.7f, -330), W(9, 4, -200), 74, 18); yield return look("boqueria-inside", W(-5, 1.7f, -225), W(-40, 2.5f, -224), 80, 11); yield return look("sagrada-inside", W(150, 1.7f, 192), W(150, 15, 236), 84, 10); yield return look("batllo-night", W(22, 1.7f, 30), W(-6, 12, 33), 74, 21); yield return look("beach-evening", W(486, 1.7f, -230), W(520, 5, -60), 70, 19.4f); yield return look("park-guell", W(-634, 14, 84), W(-644, 20, 110), 76, 17); yield return look("fair-night", W(-838, 71.7f, 570), W(-880, 80, 570), 78, 21.5f); yield return look("fountain-night", W(-250, 1.7f, -458), W(-250, 12, -520), 74, 21.5f);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } IEnumerator Until(Func<bool> done, float limit) { for (float t = 0; t < limit && !done(); t += Time.deltaTime) yield return null; } bool Free(Rooftops.Deck d, Vector3 p) { if (d == null || !d.Area.Contains(new Vector2(p.x, p.z))) return false; foreach (var b in d.Blocks) if (b.Contains(new Vector2(p.x, p.z))) return false; return true; }
            IEnumerator Stand(Vector3 p, float yaw, Rooftops.Deck on = null) { You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false; if (on == null) You.Place(p, yaw); else { p.y = on.Y; You.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); Rooftops.On = on; Rooftops.Aloft = true; } upLast = You.transform.position; Rig.Yaw = yaw; Rig.Snap(); Abroad.Stream(p, true); yield return Play(0.6f); }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); int money = Save.money; float minute = Save.minute; Save.minute = 11 * 60;
            // The whole of his way has to be open roof.
            string shut = ""; for (int i = 0; i < BagWay.Length; i++) { var a = BagSpot(i); var b = BagSpot(i + 1); for (float t = 0; t <= 1; t += 0.05f) { var p = Vector3.Lerp(a, b, t); if (!Free(Barcelona.RoofDeck, p)) { shut += $" {p.x - Barcelona.OX:0},{p.z - Barcelona.OZ:0}"; break; } } } test("his way over the roofs is open" + shut, shut == "");
            Save.bagDay = -1; Save.bagWins = 0; yield return Stand(W(64, 0, -358.4f), 0); test("Montse's in the street", bagWoman != null); BagGo(); test("the thief's up there", bag != null && bagThief != null); yield return snap("2500-montse", 0.2f); yield return Stand(W(80, 0, -330.4f), 270, Barcelona.RoofDeck); yield return Play(0.4f); test("he runs when you come up", bag != null && bag.Up); yield return snap("2501-over-the-roofs", 0.1f); var from = bag != null ? bag.At : Vector3.zero; yield return Play(3); test("he's getting away", bag != null && Flat(bag.At - from).magnitude > 4);
            if (bag != null) { yield return Stand(bag.At - Flat(BagSpot(bag.Next) - bag.At).normalized * 0.9f, bagThief.transform.eulerAngles.y, Barcelona.RoofDeck); for (int i = 0; i < 40 && bag != null; i++) { You.transform.position = upLast = bag.At + Vector3.right * 0.6f; Rooftops.On = Barcelona.RoofDeck; yield return null; } } test("you got the bag", bag == null && Save.bagWins == 1); yield return snap("2502-got-him", 0.1f);
            // Five floors, held by somebody who pushes against every lean.
            Save.castellBest = 0; Save.castellDay = -1; yield return Stand(W(6, 0, -74.6f), 0); test("Quim's in the square", castellBoss != null); CastellGo(); test("you're in the base", castell != null && You.Mover == CastellHold); bool shot = false; for (float t = 0; t < 60 && castell != null; t += Time.deltaTime) { castell.Lean *= 0.4f; castell.V *= 0.4f; castell.Next = Mathf.Min(castell.Next, 0.4f); if (castell.Floors == castell.Goal && castell.Hold > 2.4f) castell.Hold = 2.4f; if (!shot && castell.Floors == castell.Goal && castell.Hold < 2) { shot = true; yield return snap("2503-five-floors", 0.02f); } yield return null; } test("five floors stood", castell == null && Save.castellBest == 5); test("you can walk away", Town.Walkable(You.transform.position)); CastellGo(); yield return Play(3); if (castell != null) castell.Lean = Vector2.right * 1.2f; yield return Play(1); yield return snap("2504-down-it-comes", 0.02f); yield return Until(() => castell == null, 12); test("and falls when it leans", castell == null);
            // Doors and roofs.
            test("the roof of the Quarry", Barcelona.QuarryDeck != null); yield return Stand(W(57, 0, 210), 45, Barcelona.QuarryDeck); yield return snap("2505-the-warriors", 0.1f); yield return Stand(W(-640, 0, 124), 160, Barcelona.Terrace); yield return snap("2506-the-long-bench", 0.1f); yield return Stand(W(-212, 0, -770), 200, Barcelona.FortDeck); yield return snap("2507-the-castle", 0.1f);
            Save.minute = 21 * 60; yield return Stand(W(-250, 0, -459), 180); yield return Play(4); test("the fountain dances", magicTree != null && magicJets.Count > 40 && magicJets[0].t.localScale.y > 3); yield return snap("2508-the-magic-fountain", 0.1f); Save.money = money; Save.minute = minute; Save.bagDay = Save.castellDay = -1; Save.bagWins = Save.castellBest = 0; Rooftops.On = null; Rooftops.Aloft = false; You.ResetAll();
        }
    }
}
