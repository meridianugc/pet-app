using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Once the story is over there's still a city underneath. Somebody is on a burning roof, in the water, lost in the snow
    /// or in a plane with no engine; now and then one of Dray's machines wakes up somewhere it shouldn't. A call comes in, you
    /// go or you don't. Whoever you won back flies with you, and so does a friend in the same town.
    public partial class Life
    {
        // ---------- What can come in ----------

        const int AfterFirst = 41, AfterRoof = 41, AfterSea = 42, AfterSnow = 43, AfterPlane = 44, AfterHound = 45, AfterLast = 45, RaceFirst = 51;

        static readonly Wing[] Afters =
        {
            new Wing { Name = "Roof", Icon = "fire", Sub = "A tower is burning, and there are people on the roof", End = "Everybody's down" },
            new Wing { Name = "In the water", Icon = "person-swimming", Sub = "A boat is going down off Palm Shores", End = "Everybody's on the sand" },
            new Wing { Name = "White out", Icon = "snowflake", Sub = "Two people went up the mountain and didn't come down", End = "They're by the stove" },
            new Wing { Name = "Engine out", Icon = "airplane", Sub = "A small plane, a big sky, and no engine", End = "All wheels on the ground" },
            new Wing { Name = "Loose again", Icon = "warning", Sub = "One of his is awake", End = "One fewer" },
        };
        static Wing AfterOf(int m) => m >= RaceFirst ? RaceWing(m - RaceFirst) : Afters[Mathf.Clamp(m - AfterFirst, 0, Afters.Length - 1)];
        bool AfterOpen => Save.suits.next > WingLast;

        float afterCallAt = 150; int afterWas, afterSeed, afterCount; bool afterJoined, raceUnder;

        /// Something happens every ten minutes or so. Leave it and somebody else deals with it.
        void AfterCalls()
        {
            if (Shooting || !StoryFree || Speed == 0 || Save.wanted > 0 || InMine || Lab.Down || Abroad.Here != null || !SuitCallable || (afterCallAt -= Time.unscaledDeltaTime) > 0) return;
            afterCallAt = UnityEngine.Random.Range(480f, 840f); int m; do m = UnityEngine.Random.Range(AfterFirst, AfterLast + 1); while (m == afterWas); afterWas = m; int until = Mathf.RoundToInt(Time.unscaledTime) + 60;
            Notify("after" + until, m == AfterHound ? Ines.Name : Dispatch.Name, AfterOf(m).Sub + ".", "Go", () => { if (!WingsOn) StartAfter(m); }, 9, () => !WingsOn && Time.unscaledTime < until);
        }

        void StartAfter(int m, int seed = 0, bool joined = false)
        {
            afterSeed = seed != 0 ? seed : UnityEngine.Random.Range(1, 1000000); StartWing(m); afterJoined = joined; if (WingsOn && wingOn == m && !joined) AskMate(m);
        }

        /// Which one? The radio on Ines's bench has all of them.
        void CallsDial()
        {
            var items = new List<RadialDial.Item>(); for (int m = AfterFirst; m <= AfterLast; m++) { int k = m; items.Add(new RadialDial.Item { Label = AfterOf(k).Name, Sub = AfterOf(k).Sub, Icon = AfterOf(k).Icon, Pick = () => StartAfter(k) }); }
            Hud.OpenDial("The radio", items, new RadialDial.Options { Icon = "telephone-receiver" });
        }

        /// One of these from start to finish. Nobody goes again from the top: what happened, happened.
        IEnumerator PlayAfter(int m)
        {
            wingLost = null; WingTidy(); var dice = new System.Random(afterSeed == 0 ? 7 : afterSeed); afterCount = 0; MatesCome(); if (!suitOn && !Lab.Down && !InCar && !Inside && ShopIn == null && (suit == null || Flat(suit.transform.position - You.transform.position).magnitude > 25)) CallSuit();
            yield return m >= RaceFirst ? SkyRace(m - RaceFirst) : m == AfterRoof ? RoofCall(dice) : m == AfterSea ? SeaCall(dice) : m == AfterSnow ? SnowCall(dice) : m == AfterPlane ? PlaneCall(dice) : HoundCall(dice);
            string why = wingLost; wingLost = null; workOn = false; goalAt = null; GoalBar(-1, default); if (why != null) yield return Tell(Ines, why);
            else if (m < RaceFirst) { Save.suits.calls++; Save.suits.helped += afterCount; if (!Shooting) Save.Write(); Sfx("jingle_skill", 0.6f); Hud.Say(AfterOf(m).Name + ". " + AfterOf(m).End + (Save.suits.helped > 0 && afterCount > 0 ? ".  " + Save.suits.helped + " people so far" : ""), Hud.Gold, 4.2f); yield return PitWait(3); }
            StoryChip(false); afterCallAt = Mathf.Max(afterCallAt, 300); StopWing();
        }

        /// However it ended, whoever came along is told.
        void AfterOver() { if (Linked && (mateJoined || afterJoined)) link.Send("J|off", true); mateJoined = afterJoined = raceUnder = false; }

        void GoalOnce(string icon, string text) { if (chipText == null || chip == null || !chip.gameObject.activeSelf || chipText.text != text) Goal(icon, text); }

        // ---------- Carrying people, one at a time ----------

        class Soul { public Avatar A; public Vector3 At; public float Face; public int Look, By; public float Since; }        // By: 0 waiting, 1 you have them, 2 your friend has them, 3 safe
        readonly List<Soul> souls = new List<Soul>(); Vector3 soulsTo;
        Soul AddSoul(int look, Vector3 at, float yaw) { var s = new Soul { Look = look, At = at, Face = yaw, A = Passerby(look, at, yaw) }; souls.Add(s); return s; }
        int SoulsSafe { get { int n = 0; foreach (var s in souls) if (s.By == 3) n++; return n; } }

        /// Fetch them, bring them there. each: what else goes on meanwhile. late: how it ends if you run out of time.
        IEnumerator Ferry(string icon, string fetch, string bring, Vector3 to, float reach, float time, string late, Who thanks, string[] says, Action<float> each = null)
        {
            soulsTo = to; float left = time; int told = 0; bool slow = false;
            while (!WingLost && SoulsSafe < souls.Count)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); left -= dt; GoalBar(left / time, left < time * 0.22f ? Hud.Coral : Hud.Gold); if (left <= 0) { wingLost = late; break; } each?.Invoke(dt);
                foreach (var s in souls) { if (s.By == 1 && (s.A == null || s.A != wingHeld)) { if (s.A == null) s.A = Passerby(s.Look, s.At, s.Face); else { s.A.transform.SetParent(WingRoot, true); s.A.transform.SetPositionAndRotation(s.At, Quaternion.Euler(0, s.Face, 0)); } s.By = 0; SoulSay(s, 0, s.At); } if (s.By == 2 && (mateSuit == null || Time.time - s.Since > 90)) SoulBack(s); }
                if (wingHeld == null)
                {
                    Soul near = null; float least = 1e9f; if (suitOn) foreach (var s in souls) if (s.By == 0 && s.A != null) { float d = (s.A.transform.position + Vector3.up * 1.1f - suitFly.Pos - Vector3.up * 0.6f).magnitude; if (d < least) { least = d; near = s; } }
                    if (!suitOn) { GoalOnce("shield", "Get into the suit. You can call it from your phone"); goalAt = suit != null ? suit.transform.position : (Vector3?)null; }
                    else if (near == null) { GoalOnce("handshake", "Your friend has the last one"); goalAt = to; }
                    else { GoalOnce(icon, fetch); goalAt = near.A.transform.position + Vector3.up; if (least < reach && suitFly.Speed < 9 && !suitFly.Locked) { Take(near.A); near.By = 1; near.Since = Time.time; SoulSay(near, 1, near.At); if (!slow) { slow = true; Aside(Ines, "Slowly. They don't have a helmet."); } } }
                }
                else
                {
                    GoalOnce("hospital", bring); goalAt = to; if (suitOn && suitFly.Now == SuitFlight.Way.Stand && Mathf.Abs(suitFly.Pos.y - to.y) < 7 && Flat(suitFly.Pos - to).magnitude < 24)
                    {
                        var s = souls.Find(q => q.By == 1 && q.A == wingHeld); PutPerson(suitFly.Pos + Quaternion.Euler(0, suitYaw, 0) * Vector3.forward * 1.3f); if (s != null) { s.By = 3; s.At = s.A.transform.position; SoulSay(s, 3, s.At); } Sfx("jingle_skill", 0.2f);
                    }
                }
                int safe = SoulsSafe; if (safe > told) { told = safe; if (safe < souls.Count && says.Length > 0) Aside(thanks, says[(safe - 1) % says.Length]); } yield return null;
            }
            GoalBar(-1, default); goalAt = null; if (!WingLost) afterCount += souls.Count;
        }

        void SoulBack(Soul s) { s.By = 0; if (s.A == null) { s.A = Passerby(s.Look, s.At, s.Face); return; } s.A.transform.SetParent(WingRoot, true); s.A.transform.SetPositionAndRotation(s.At, Quaternion.Euler(0, s.Face, 0)); }

        static T OneOf<T>(System.Random d, params T[] of) => of[d.Next(of.Length)];

        // ---------- A roof ----------

        IEnumerator RoofCall(System.Random dice)
        {
            var ks = new List<int>(); for (int i = 0; i < Town.HighRises.Length; i++) if (Town.HighRises[i] != null) ks.Add(i); if (ks.Count == 0) yield break; int k = ks[dice.Next(ks.Count)], fl = 9 + dice.Next(12), n = 3 + dice.Next(2); var tower = Town.HighRises[k]; float roof = PocketPet.Town.TowerHeight + 1.25f, w = tower.Foot.width;
            Vector3 On_(float f, float px, float pz) { var p = Town.OnTower(k, 1, px, pz); p.y = (f - 1) * Facade.Storey; return p; }
            for (int i = 0; i < 6; i++) Flames.Burn(On_(fl + 0.4f + i % 4, w * (0.2f + 0.12f * i), -0.35f), 1.7f + i % 3 * 0.5f, 600, false, WingRoot); foreach (float q in new[] { 0.32f, 0.7f }) Flames.Burn(On_(fl + 4.7f, w * q, -0.3f), 2.6f, 600, true, WingRoot);
            OpenSpot(tower.Stand + Vector3.back * 9, 0, 26, 2.2f, out var street); foreach (var (kit, side) in new[] { ("firetruck", -1), ("ambulance", 1) }) if (OpenSpot(street + Vector3.right * side * 11, 0, 9, 1.4f, out var spot)) Catalog.Spawn(WingRoot, new[] { kit }, spot, 90, new Vector3(kit == "firetruck" ? 2.6f : 2.2f, 0, kit == "firetruck" ? 7.6f : 5.6f));
            souls.Clear(); for (int i = 0; i < n; i++) { var at = On_(1, w * (0.2f + 0.6f * i / (n - 1)), 2.2f); at.y = roof; AddSoul(dice.Next(8), at, 180); }
            yield return Suited(); yield return Outside(); yield return WSay(Dispatch, OneOf(dice, "Structure fire, " + tower.Name + ", floor " + fl + " and climbing. " + n + " people went up instead of down.", "Every ladder we have is outside the " + tower.Name + " building, and every one of them is too short. " + n + " on the roof.")); if (!suitOn) yield return Suited();
            yield return FlyTo("fire", "The " + tower.Name + " building, the burning one", new Vector3(tower.Foot.center.x, roof, tower.Foot.yMin), 70);
            yield return Ferry("fire", "Get them off the roof", "Down to the street, gently", street, 2.9f, 70 + n * 45, "Engine 9 got a line up the stairs. They're all right. Go home and sleep.", Engine9, new[] { "One! Keep them coming!", "That's two. You make this look easy.", "Nearly there. Don't look at the flames, look at them." }, dt =>
            {
                if (suitOn && suitFly.Pos.z > tower.Foot.yMin - 5 && suitFly.Pos.y > (fl - 1) * Facade.Storey && suitFly.Pos.y < (fl + 5) * Facade.Storey && suitFly.Pos.x > tower.Foot.xMin - 3 && suitFly.Pos.x < tower.Foot.xMax + 3) suitFly.Add(dt * 0.06f);
            });
            if (!WingLost) yield return WSay(Engine9, OneOf(dice, "All of them. All of them! Drinks are on Engine 9 for the rest of your life.", "I've stopped being surprised. I haven't stopped being glad.", "They want to know who to write to. I said, look up."));
        }

        // ---------- The water ----------

        IEnumerator SeaCall(System.Random dice)
        {
            float x = dice.Next(-40, 250), z = -905 - dice.Next(150), sea = PocketPet.Town.OceanY; int n = 3 + dice.Next(2); var at = new Vector3(x, sea, z); var boat = new GameObject("The boat").transform; boat.SetParent(WingRoot, false); float yaw = dice.Next(360); Skylark.Dress(boat, "bl-gofast"); Flames.Burn(at + Vector3.up * 1.2f, 1.3f, 900, true, boat); float sink = 0;
            souls.Clear(); for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n + 0.6f; var p = at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (8 + i * 1.7f); p.y = sea - 1.05f; AddSoul(dice.Next(8), p, Yaw(p, at)).A.Play("victory", true, true); }
            OpenSpot(new Vector3(x, 0, PocketPet.Town.SandEdge + 14), 0, 40, 1.6f, out var sand);
            // The bow goes up and she settles by the stern, and they lift and drop with the swell.
            void Swell(float dt) { sink = Mathf.Min(1, sink + dt / 130); boat.SetPositionAndRotation(at + Vector3.down * (0.35f + sink * 2.2f + 0.12f * Mathf.Sin(Time.time * 1.1f)), Quaternion.Euler(-6 - sink * 34, yaw, 9 + 3 * Mathf.Sin(Time.time * 0.8f))); foreach (var s in souls) if (s.By == 0 && s.A != null) s.A.transform.position = s.At + Vector3.up * 0.16f * Mathf.Sin(Time.time * 1.3f + s.At.x); }
            Swell(0); yield return Suited(); yield return Outside(); yield return WSay(Dispatch, OneOf(dice, "Coast guard's twenty minutes out. The boat has about two. " + n + " people, no life jackets.", "Mayday off Palm Shores, engine fire, they've jumped. " + n + " in the water.")); if (!suitOn) yield return Suited();
            Goal("person-swimming", "The smoke off Palm Shores"); while (!WingLost && !(suitOn && (suitFly.Pos - at).magnitude < 80)) { Swell(Mathf.Min(Time.deltaTime, 0.1f) * 0.2f); goalAt = suitOn ? at + Vector3.up * 3 : suit != null ? suit.transform.position : at; yield return null; }
            yield return Ferry("person-swimming", "Get them out of the water", "Put them down on the sand", sand, 3.2f, 70 + n * 45, "A fishing boat got to them. They're cold, and they're fine. You'll beat the fishing boat next time.", Dispatch, new[] { "One on the beach. Somebody's bringing towels.", "That's two. The lifeguard is clapping.", "One more. Hang on out there!" }, Swell);
            if (!WingLost) yield return WSay(Ines, OneOf(dice, "There's sand in the hinges. There's always sand in the hinges. Well done.", "You smell of diesel and seaweed. I can tell from here."));
        }

        // ---------- The snow ----------

        /// Somewhere high and white and not too steep, off the road and a fair way from the ranger station.
        bool SnowSpot(System.Random dice, out Vector3 at)
        {
            at = default; float best = 1e9f; for (int i = 0; i < 260; i++)
            {
                float a = (float)dice.NextDouble() * Mathf.PI * 2, r = 260 + (float)dice.NextDouble() * 420, x = HeartFrom.x + Mathf.Cos(a) * r, z = HeartFrom.z + Mathf.Sin(a) * r; if (!Mtn.In(x, z) || !Mtn.Field.Contains(new Vector2(x, z)) || x > Mtn.Field.xMax - 90 || x < Mtn.Field.xMin + 70 || z < Mtn.Field.yMin + 70) continue; float h = Mtn.H(x, z); if (h < 40 || !Mtn.Snowy(new Vector3(x, h, z)) || Mtn.OnPath(x, z, 20) != null || Mtn.BasinAt(x, z) != null) continue;
                float tip = Mathf.Abs(Mtn.H(x + 4, z) - Mtn.H(x - 4, z)) + Mathf.Abs(Mtn.H(x, z + 4) - Mtn.H(x, z - 4)); var ring = new Rect(x - 7, z - 7, 14, 14); bool clear = true; foreach (var s in Town.Solids) if (s.Overlaps(ring)) { clear = false; break; } if (clear && tip < best) { best = tip; at = new Vector3(x, h, z); if (tip < 2) return true; }
            }
            return best < 8;
        }

        IEnumerator SnowCall(System.Random dice)
        {
            if (!SnowSpot(dice, out var at)) { Debug.LogError("[PocketPet] Nowhere to be lost in the snow."); yield break; } OpenSpot(HeartFrom, 6, 40, 2, out var home); souls.Clear(); Turn(Passerby(5, home + Vector3.forward * 2, 180), at);
            for (int i = 0; i < 2; i++) { var p = at + new Vector3(i * 1.5f - 0.7f, 0, i * 0.6f); p.y = Mtn.H(p.x, p.z); AddSoul(dice.Next(8), p, i == 0 ? 90 : 270); } SnowCamp(at + new Vector3(-0.4f, 0, 2.6f));
            var ranger = new Who { Id = "ranger", Name = "Ranger", Model = "Casual_Male", Color = "#5BAA6E", Voice = 2, Pitch = 0.95f, Rate = 1.05f }; float a = dice.Next(360) * Mathf.Deg2Rad; var about = at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 90; about.y = FlyFloor(about) + 30;
            yield return Suited(); yield return Outside(); yield return WSay(ranger, OneOf(dice, "Two hikers, up above the tree line since this morning. It'll be ten below in an hour, and I can't see my own hand.", "They called, and then the phone died. They said they could see the lake. Everybody up there can see the lake.")); yield return WSay(Ines, "Look for red. If they've any sense, they've got a flare."); if (!suitOn) yield return Suited();
            yield return FlyTo("snowflake", "Somewhere up here. Look for a red light", about, 130); if (WingLost) yield break; StartCoroutine(FlareUp(at + Vector3.up * 1.5f)); Aside(Me, "Got a flare. I see them.");
            float again = 9; yield return Ferry("snowflake", "Pick them up", "Down to the ranger station", home, 3, 170, "The snow cat got through. They've lost a glove and a lot of pride.", ranger, new[] { "That's one. Kettle's on!" }, dt => { if ((again -= dt) < 0 && souls.Exists(s => s.By == 0)) { again = 14; StartCoroutine(FlareUp(at + Vector3.up * 1.5f)); } });
            if (!WingLost) yield return WSay(ranger, OneOf(dice, "They'd like to know if you do birthdays.", "I've got a map on the wall with a pin for everyone we found. You've used up my pins."));
        }

        /// A small red tent, half dug in, a pack and a lantern.
        void SnowCamp(Vector3 at)
        {
            at.y = Mtn.H(at.x, at.z); var t = new GameObject("Tent").transform; t.SetParent(WingRoot, false); t.SetPositionAndRotation(at, Quaternion.Euler(0, 20, 0)); var k = new Kit { Chart = true }; Material red = PocketPet.Surf.Get("canvas", "#C8372D"), dark = Shapes.Mat(Shapes.Hex("#2A2D33"), 0.4f), pack = PocketPet.Surf.Get("canvas", "#2F6FB0"), snow = Shapes.Mat(Shapes.Hex("#EEF3F7"), 0.3f);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { float x0 = e * (1.05f - i * 0.262f), x1 = e * (1.05f - (i + 1) * 0.262f), y0 = Mathf.Sin(i / 4f * Mathf.PI / 2) * 1.15f, y1 = Mathf.Sin((i + 1) / 4f * Mathf.PI / 2) * 1.15f; Vector3 A = V3(x0, y0, -1.1f), B = V3(x1, y1, -1.1f), C = V3(x1, y1, 1.1f), D = V3(x0, y0, 1.1f); if (e < 0) k.Face(red, D, C, B, A, Vector2.one); else k.Face(red, A, B, C, D, Vector2.one); k.Tube(dark, A, B, 0.012f, 5); k.Tube(dark, D, C, 0.012f, 5); k.Face(red, e < 0 ? V3(0, 0, 1.1f) : D, e < 0 ? C : C, e < 0 ? D : V3(0, 0, 1.1f), V3(0, 0, 1.1f), Vector2.one); }
            for (int i = 0; i < 9; i++) k.Dome(snow, V3(Mathf.Sin(i * 2.4f) * 1.25f, -0.06f, -1.2f + i * 0.3f), 0.3f + i % 3 * 0.09f, 0.2f, 9, 3); k.Box(pack, V3(1.5f, 0.27f, 0.7f), V3(0.36f, 0.54f, 0.24f), 20, 0.5f, true, true); k.Tube(pack, V3(1.3f, 0.62f, 0.64f), V3(1.7f, 0.62f, 0.78f), 0.09f, 9); k.Tube(dark, V3(-1.4f, 0, 0.9f), V3(-1.4f, 0.3f, 0.9f), 0.05f, 8); k.Tube(Shapes.Glow(Shapes.Hex("#FFB45A")), V3(-1.4f, 0.07f, 0.9f), V3(-1.4f, 0.22f, 0.9f), 0.054f, 8); k.Build(t, "Tent", true, true);
        }

        /// A red light on a string of smoke, up and slowly down.
        IEnumerator FlareUp(Vector3 from)
        {
            if (wingRoot == null) yield break; var g = Shapes.Ball(WingRoot, from, 0.7f, Shapes.Glow(Shapes.Hex("#FF3B30")), "Flare"); g.transform.position = from; var t = g.AddComponent<TrailRenderer>(); t.time = 5; t.minVertexDistance = 0.8f; t.sharedMaterial = Suit.Soft(false); t.widthMultiplier = 2.2f; t.widthCurve = new AnimationCurve(new Keyframe(0, 0.3f), new Keyframe(1, 1)); t.colorGradient = Trail_((new Color(1, 0.5f, 0.4f), 1, 0), (new Color(0.95f, 0.25f, 0.2f), 0.7f, 0.3f), (new Color(0.7f, 0.3f, 0.3f), 0, 1)); Clip("PocketPet/AirAudio/suit_launch", 0.7f, from);
            float v = 30; for (float s = 0; s < 9 && g != null; s += Time.deltaTime) { v = Mathf.MoveTowards(v, -2.2f, Time.deltaTime * 13); g.transform.position += (Vector3.up * v + new Vector3(1.6f, 0, 0.7f)) * Time.deltaTime; yield return null; } if (g != null) Destroy(g);
        }

        // ---------- A plane with no engine ----------

        IEnumerator PlaneCall(System.Random dice)
        {
            float runX = PocketPet.Town.FieldRunX, z0 = PocketPet.Town.FieldZ0 + 60, z1 = PocketPet.Town.FieldZ1 - 60; var mid = new Vector3(1230, 330, 640 + dice.Next(300)); float turn = 0, yaw = 90, pitch = 3; Vector3 pos = mid + V3(-130, 0, 0), v = Vector3.zero; string tint = OneOf(dice, "#C8372D", "#2F6FB0", "#3E7C4F", "#E3A72F");
            var plane = Skylark.Build(WingRoot, pos, yaw, tint); plane.enabled = true; plane.Rpm = 0; plane.Legs = false; plane.Down = false; var pilot = Seated("Casual_Male", dice.Next(6), dice.Next(7), 1 + dice.Next(6), 1, plane.transform, -0.262f); var smoke = 0f; bool held = false, near = false, spoke = false; float lost = 0;
            var pilotWho = new Who { Id = "pilot", Name = "Pilot", Model = "Casual_Male", Color = "#4F7CC7", Voice = 2, Pitch = 1.04f, Rate = 1.15f };
            yield return Suited(); yield return Outside(); yield return WSay(Dispatch, OneOf(dice, "Eastgate Tower has a light plane with a dead engine, east of the city. Two on board, and it's too far from anything flat.", "Skylark over the beltway. No engine. The pilot's asking for a field, and there isn't one.")); if (!suitOn) yield return Suited(); Goal("airplane", "The plane east of the city");
            Vector3 Under() => plane.transform.position + plane.transform.rotation * V3(0, -1.55f, 0.5f);
            while (!WingLost)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); var was = pos; float far = suitOn ? (suitFly.Pos - pos).magnitude : 9999; if (!near && far < 420) { near = true; Aside(pilotWho, "Is that... there's somebody out there. There's somebody flying next to us!"); Goal("airplane", "Get underneath it, and match its speed"); }
                if (!held)
                {
                    // It glides in wide circles until you're there, and then it only has so much height left.
                    float speed = 31; turn = Mathf.MoveTowards(turn, near ? 4 : 12, dt * 6); yaw += turn * dt; float fall = near ? 4.2f : 0; v = Quaternion.Euler(0, yaw, 0) * Vector3.forward * speed + Vector3.down * fall; if (near && lost > 0) { lost -= dt; v.y = -11; } pos += v * dt; pitch = Mathf.MoveTowards(pitch, near ? -5 : 2, dt * 6); float high = pos.y - FlyFloor(pos);
                    plane.transform.SetPositionAndRotation(pos, Quaternion.Euler(-pitch, yaw, -turn * 1.6f)); goalAt = suitOn ? (near ? Under() : pos) : suit != null ? suit.transform.position : pos; if (near) GoalBar(Mathf.Clamp01(high / 320), high < 110 ? Hud.Coral : Hud.Gold); if (high < 5) { wingLost = "They got it down in a beet field. Bent, wet, and alive. It would have been nicer with you."; break; }
                    var d = Under() - suitFly.Pos; if (suitOn && !suitFly.Locked && suitFly.Stagger <= 0 && suitFly.Aloft && Mathf.Abs(d.y) < 3.2f && Flat(d).magnitude < 4.5f && (suitFly.Vel - v).magnitude < 22) { held = true; PlayClip(CarSound.Any("thud"), 1); Haptics.Hit(1); flyShake = 0.6f; Goal("airplane-arrival", "You've got it. Eastgate Field, and gently"); Aside(Me, "I'm under you. Hands off the yoke. Breathe."); suitFly.Throw(suitFly.Pos, v); }
                }
                else
                {
                    if (!suitOn || suitFly.Locked || suitFly.Stagger > 0) { held = false; suitLifts = false; lost = 2.5f; Goal("airplane", "Get back underneath it!"); yaw = plane.transform.eulerAngles.y; turn = 0; continue; }
                    var f = suitFly; suitLifts = true; f.Vel = Vector3.ClampMagnitude(new Vector3(f.Vel.x, Mathf.Clamp(f.Vel.y, -13, 11), f.Vel.z), 58); f.Add(dt * 0.006f); bool cruise = f.Now == SuitFlight.Way.Cruise; pos = f.Pos + Vector3.up * (cruise ? 1.75f : 2.0f) + f.Vel * dt; yaw = Mathf.MoveTowardsAngle(yaw, f.Vel.magnitude > 6 ? Yaw(Flat(f.Vel)) : f.Yaw, dt * 90); pitch = Mathf.Lerp(pitch, cruise ? Mathf.Clamp(f.Pitch * 0.5f, -12, 12) : 0, dt * 3); plane.transform.SetPositionAndRotation(pos, Quaternion.Euler(-pitch, yaw, -Mathf.Clamp(f.Bank * 0.4f, -24, 24))); GoalBar(1 - f.Heat, f.Heat > 0.75f ? Hud.Coral : Hud.Mint);
                    goalAt = new Vector3(runX, 1, Mathf.Clamp(f.Pos.z, z0, z1)); plane.Legs = f.Pos.y - FlyFloor(f.Pos) < 60; if (!spoke && f.Heat > 0.6f) { spoke = true; Aside(Ines, "You're carrying a ton of somebody else's engine. Slow down before the cell does it for you."); }
                    float low = f.Pos.y - FlyFloor(f.Pos); if (low < 2.6f && !suitAfloat && (f.Now == SuitFlight.Way.Stand || f.Vel.magnitude < 18)) break;
                }
                if ((smoke -= dt) < 0) { smoke = held ? 0.3f : 0.12f; SuitSmokeAt2(plane.transform.TransformPoint(0, 1.5f, 1.9f), v * 0.2f); } yield return null;
            }
            suitLifts = false; GoalBar(-1, default); goalAt = null; if (WingLost) yield break; afterCount += 2;
            // Down off your shoulders and onto its own wheels.
            var set = suitFly.Pos + Quaternion.Euler(0, plane.transform.eulerAngles.y, 0) * V3(-5.2f, 0, 0); set.y = FlyFloor(set); var from = plane.transform.position; var turnTo = Quaternion.Euler(0, plane.transform.eulerAngles.y, 0); plane.Legs = plane.Down = true; suitFly.Vel = Vector3.zero; for (float t = 0; t < 1; t += Mathf.Min(Time.deltaTime, 0.1f) / 1.3f) { float q = Mathf.SmoothStep(0, 1, t); plane.transform.SetPositionAndRotation(Vector3.Lerp(from, set, q) + Vector3.up * Mathf.Sin(q * Mathf.PI) * 0.7f, turnTo); yield return null; }
            plane.transform.SetPositionAndRotation(set, turnTo); PlayClip(CarSound.Any("thud"), 0.7f); Haptics.Hit(0.6f); bool field = PocketPet.Town.FieldArea.Contains(new Vector2(set.x, set.z)); if (pilot != null) Destroy(pilot.gameObject); var out_ = Passerby(5, OnGround(set + turnTo * V3(-1.9f, 0, 0.4f)), 0); Turn(out_, suitFly.Pos); out_.Play("victory", true, true);
            yield return WSay(pilotWho, field ? "That's the best landing I've ever made, and I didn't make it." : "This isn't the airport. I don't care. I don't care! I love it here."); yield return WSay(Ines, field ? "The tower wants to know your call sign. I said, white, and on fire." : "Close enough. They'll come for it with a truck.");
        }

        // ---------- One of his ----------

        /// Somewhere it could have got to: a crossing downtown, the quay, or the sand at Palm Shores.
        HoundGround AfterGround(System.Random dice, out string where)
        {
            int pick = dice.Next(4); if (pick == 2) { var q = PocketPet.Town.BayQuayFloor; var g = new HoundGround { Area = new Rect(q.xMin + 1.5f, q.yMin + 1.5f, q.width - 3, q.height - 3), Yaw = 180, Den = new Vector3(q.center.x, 0, q.center.y) }; g.Read(Town.Solids, 1); g.Den = g.Near(g.Den); where = "the Port of Silver Bay"; return g; }
            if (pick == 3) { var g = new HoundGround { Area = new Rect(110, PocketPet.Town.SandEdge + 3, 96, 40), Yaw = 180 }; g.Read(Town.Solids, 1.1f); g.Den = g.Near(new Vector3(158, 0, PocketPet.Town.SandEdge + 20)); int open = 0; for (float x = 0; x < 96; x += 4) for (float z = 0; z < 40; z += 4) if (g.Open(new Vector3(110 + x, 0, PocketPet.Town.SandEdge + 3 + z))) open++; if (open > 150) { where = "the beach at Palm Shores"; return g; } }
            where = "Maple City"; return CityGround(dice.Next(6));
        }

        IEnumerator HoundCall(System.Random dice)
        {
            var g = AfterGround(dice, out string where); if (g == null) { Debug.LogError("[PocketPet] Nowhere for a Hound."); yield break; } int down = afterJoined ? afterDown : Mathf.Max(0, Save.hounds - 6), many = down >= 4 && dice.Next(3) == 0 ? 2 : 1; g.Tough = 0.85f + Mathf.Min(6, down) * 0.07f;
            yield return Suited(); yield return Outside(); yield return WSay(Ines, OneOf(dice, "There's a cell lit up that isn't one of ours. It's in " + where + ", and it's walking.", "He's gone, and they're still getting up. " + char.ToUpper(where[0]) + where.Substring(1) + ". Go.", "Somebody plugged one in to see what it did. It's in " + where + ". They've seen what it does.")); if (!suitOn) yield return Suited(); if (WingLost) yield break;
            var people = new List<Avatar>(); for (int i = 0; i < 5; i++) { var p = g.Near(g.Den + Quaternion.Euler(0, i * 72 + 25, 0) * Vector3.forward * 12); people.Add(Passerby(dice.Next(8), OnGround(p), Yaw(p, g.Den))); } HoundIn(g); yield return FlyTo("warning", "Something is loose in " + where, g.Den + Vector3.up * 6, 58); if (WingLost) yield break;
            foreach (var a in people) { if (a == null) continue; var way = Flat(a.transform.position - g.Den).normalized; Vector3 to = a.transform.position; for (float s = 1; s < 60; s += 1) { var q = a.transform.position + way * s; if (!Town.Walkable(q)) break; to = q; } fleeing.Add((a, to)); }
            for (int i = 0; i < many && !WingLost; i++)
            {
                if (i > 0) { Aside(Ines, "There's another one behind it!"); HoundStays(); houndTown = new HoundGround { Den = g.Den, Area = g.Area, Yaw = g.Yaw, Tough = g.Tough }; houndTown.Read(Town.Solids, 1.1f); houndTown.Den = houndTown.Near(g.Den + V3(9, 0, 11)); houndGone = -9999; suitHull = Mathf.Min(100, suitHull + 35); } int before = Save.hounds; Goal("shield", "Stop it"); bool half = false; float wait = 0;
                while (!WingLost && Save.hounds == before)
                {
                    Fleeing(Time.deltaTime); goalAt = !suitOn && suit != null ? suit.transform.position : hound != null ? houndAt + Vector3.up * 2 : g.Den; wait += Time.deltaTime; if (hound != null) { if (houndNow == HoundIs.Sleep && suitOn && wait > 1 && (suitFly.Pos - houndAt).magnitude < HoundWakes) HoundWakesUp(); GoalBar(houndHp / HoundFull, Hud.Coral); }
                    if (!half && hound != null && houndHp < HoundFull * 0.5f) { half = true; Aside(Ines, OneOf(dice, "The plates are off on one side. Get round there!", "It's slowing down. It isn't sorry, it's slowing down.", "Keep it facing you. Not them. You.")); } yield return null;
                }
                GoalBar(-1, default); if (!WingLost && i < many - 1) yield return PitWait(2.4f);
            }
            goalAt = null; if (!WingLost) { yield return PitWait(1.6f); yield return WSay(Ines, OneOf(dice, "Bring me the cell. I'll make a lamp out of it.", "One fewer. He built a hundred of everything, that man.", "Look at them down there. They're clapping. Wave, you're allowed to wave.")); }
        }

        // ---------- Who flies with you ----------

        class SkyMate { public Suit S; public Vector3 At, V, Side; public Vector3? To; public float Yaw, Next; public string Name; }
        readonly List<SkyMate> skyMates = new List<SkyMate>();

        /// Teo, if there's a bench in the lab with his name on it, and two more if you gave the drawings away.
        void MatesCome()
        {
            MatesAway(); if (!AfterOpen || SuitNow.Swims) return; if (Recalls("teohome")) skyMates.Add(new SkyMate { Name = "Teo", Side = V3(-5, 1.4f, -4) }); if (Recalls("end_gave")) foreach (int e in new[] { 1, 2 }) skyMates.Add(new SkyMate { Name = e == 1 ? "Forty" : "Nineteen", Side = V3(e * 5.5f, 2.2f + e, -4 - e * 3) });
        }
        void MatesAway() { foreach (var m in skyMates) if (m.S != null) Destroy(m.S.gameObject); skyMates.Clear(); }

        void MatesTick(float dt)
        {
            if (skyMates.Count == 0 || dt <= 0) return; if (InMine || Lab.Down || LabBusy) { foreach (var m in skyMates) if (m.S != null) { Destroy(m.S.gameObject); m.S = null; } return; } if (!suitOn) return; int n = 0;
            foreach (var m in skyMates)
            {
                n++; var turn = Quaternion.Euler(0, suitYaw, 0); if (m.S == null) { if (!suitFly.Aloft) continue; m.At = suitFly.Pos + turn * V3(m.Side.x * 16, 46, -90 - n * 14); m.V = suitFly.Vel; m.Yaw = suitYaw; m.S = Suit.Build(WingRoot, m.At, m.Yaw, HollowKind); m.S.Wear(); m.Next = 3 + n; }
                // Beside you in the air; round the thing you're fighting, once there's one; on the ground near you when you're down.
                var to = m.To ?? suitFly.Pos + turn * m.Side; bool fight = m.To == null && HoundUp && (houndAt - suitFly.Pos).magnitude < 120; if (fight) { float a = Time.time * 0.5f + n * 2.1f; to = houndAt + new Vector3(Mathf.Cos(a) * 24, 13 + 3 * Mathf.Sin(Time.time + n), Mathf.Sin(a) * 24); } else if (m.To == null && !suitFly.Aloft) { to = suitFly.Pos + turn * V3(m.Side.x * 0.8f, 0, 1.5f - n); to.y = Mathf.Max(FlyFloor(to), suitFly.Pos.y - 3); if (suitOnDeck) to.y = suitFly.Pos.y + 2.5f; }
                var d = to - m.At; var want = Vector3.ClampMagnitude(d * 1.7f, m.To != null ? 200 : Mathf.Max(34, suitFly.Speed + 16)) + (m.To == null && !fight ? suitFly.Vel * 0.85f : Vector3.zero); if (m.V.sqrMagnitude > 9 && (AirHit(m.At + m.V.normalized * 6) || AirHit(m.At + m.V.normalized * 14))) want += Vector3.up * 40; m.V = Vector3.MoveTowards(m.V, want, dt * (m.To != null ? 120 : 60)); var p = m.At + m.V * dt; if (AirHit(p + Vector3.up)) { p = m.At + Vector3.up * 14 * dt; m.V *= 0.8f; }
                float floor = FlyFloor(p); bool down = p.y < floor + 0.05f && d.magnitude < 4; if (p.y < floor) { p.y = floor; m.V.y = Mathf.Max(0, m.V.y); } m.At = p; float v = m.V.magnitude; bool cruise = v > 30; float face = cruise && Flat(m.V).sqrMagnitude > 9 ? Yaw(Flat(m.V)) : fight ? Yaw(Flat(houndAt - m.At)) : suitYaw, off = Mathf.DeltaAngle(m.Yaw, face); m.Yaw = Mathf.MoveTowardsAngle(m.Yaw, face, dt * 220);
                var s = m.S; s.transform.SetPositionAndRotation(m.At, Quaternion.Euler(0, m.Yaw, 0)); s.Now = down ? Suit.Pose.Stand : cruise ? Suit.Pose.Cruise : Suit.Pose.Hover; s.Thrust = down ? 0 : cruise ? 0.9f : 0.5f; s.Heat = down ? 0.1f : 0.4f; s.Pace = cruise ? v : 0; s.Climb = v > 3 ? Mathf.Asin(Mathf.Clamp(m.V.y / v, -1, 1)) * Mathf.Rad2Deg : 0; s.Side = cruise ? Mathf.Clamp(off * 1.4f, -55, 55) : 0; s.Open = down ? 0 : cruise ? 1 : 0.5f; s.Lean = 0; s.Dark = FlyDark; s.Aim = Mathf.MoveTowards(s.Aim, fight ? 1 : 0, dt * 3); s.Tick(dt);
                if (fight && (m.Next -= dt) < 0) { m.Next = UnityEngine.Random.Range(3.6f, 6.4f); MateFires(m); }
            }
        }

        /// One Splinter from a friend, at whichever side of it is open.
        void MateFires(SkyMate m)
        {
            SuitMark to = null; foreach (var h in houndMarks) if (h.Alive && (to == null || Random_(0.4f))) to = h; if (to == null) return; var d = darts.Find(q => !q.On); if (d == null) { if (darts.Count >= 28) return; d = MakeDart(); darts.Add(d); } int side = Random_(0.5f) ? 1 : -1; var from = m.S.Rack(side); var look = (to.At - from).normalized;
            d.T.position = from; d.On = true; d.To = to; d.Goal = to.At; d.Age = 0; d.V = m.V + m.S.transform.right * side * 12 + Vector3.up * 9 + look * 20; d.Curl = UnityEngine.Random.insideUnitSphere * 30; d.T.rotation = Quaternion.LookRotation(d.V); d.T.gameObject.SetActive(true); d.Tail.colorGradient = Flame; d.Tail.Clear(); d.Tail.emitting = true; Clip("PocketPet/AirAudio/suit_launch", 0.6f, from);
        }
    }
}
