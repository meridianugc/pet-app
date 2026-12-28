using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Somebody calls out of nowhere because they need a pilot, tonight, and it has to be you. A lent plane, one flight, and it
    /// never goes quite the way they said: a wildfire, a heart in a box, a rock band, a camp on the ice, a tornado, the president;
    /// and for the army, supplies into a valley that's shooting back, jets to refuel in the air, soldiers in and the wounded out.
    /// They use the paid flights' pictures and pin (LifeFlyJobs, kind 10). Some happen in places of their own, built when you come
    /// out of the clouds and gone when you leave.
    public partial class Life
    {
        class Odd
        {
            public string Key, Meter, Folk; public int Truth, Good, Tries; public bool Wild, DropAt, Down, Sim; public int Day; public float T, Left, All, Next; public Strip Land; public Action<float> Tick; public Action<Stop> Over; public Action Drop; public Func<int> Pay; public Func<string> End;
            public bool Metered => Meter != null || Wild || Folk != null; public readonly List<GameObject> Things = new List<GameObject>(); public readonly List<(Rect r, float high)> Walls = new List<(Rect, float)>(); public Transform Stage; public bool Away;      // Away: in a place of its own
        }
        Odd odd; Vector3 oddWind; string oddSet; int oddTruth = -1; float oddDue = 240;
        static readonly Vector3 OddO = new Vector3(0, 0, -15000), SkyAt = new Vector3(0, 800, -15000);
        static readonly string[] OddKeys = { "fire", "heart", "band", "ice", "storm", "president", "supply", "tanker", "wounded" };

        // ---------- The call ----------

        /// Now and then, never on a timetable, and never while you've got your hands full.
        void OddCall(float dt)
        {
            if (Shooting || (oddDue -= dt) > 0) return; oddDue = UnityEngine.Random.Range(14f, 38f); if (Luck() > 0.028f || Save.landings < 2 || InPlane || InCabin || fieldFlying || InCar || Inside || Abroad.Here != null || Save.wanted > 0 || Hud.Covered || Hud.Busy || trip != null || Sniping) return; oddDue = UnityEngine.Random.Range(300f, 1500f); OfferOdd(null);
        }

        void OfferOdd(string key)
        {
            var had = Save.airline.odds; var can = new List<string>(); foreach (var k in OddKeys) if (!had.Contains(k)) can.Add(k); if (key == null) key = can.Count > 0 ? can[UnityEngine.Random.Range(0, can.Count)] : OddKeys[UnityEngine.Random.Range(0, OddKeys.Length)];
            var (from, icon, text, yes) = key switch
            {
                "fire" => ("Ranger Okafor", "fire", Pick("Pinecrest's burning and my tanker pilot broke a wrist. The plane's full and running. You fly?", "Three fires up by Pinecrest, one airplane, no pilot. Tell me you're close."), "Drop on the fires, low"),
                "heart" => ("Mercy General", "red-heart", Pick("We have a heart in a box and four hours on it, and three and a half are gone. The crew timed out on the way. Can you take over in the air?", "There's a nine-year-old prepped for surgery. The heart's on a jet and the jet needs a captain."), "Get it down fast"),
                "band" => ("Dez, tour manager", "guitar", Pick("Pilot quit. Band's on the plane. They want the scenic route and they do NOT want it smooth. Cash.", "I've got five people in leather and no captain. They're bored. Please come before they find the fire extinguisher again."), "Throw them about a bit"),
                "ice" => ("Station Nord", "snowflake", Pick("Our doctor is the patient. There's a runway if you call sea ice a runway. Nobody else will come.", "The ice is breaking up and we're nine people and a stove. Can you land on skis?"), "Land on the ice"),
                "storm" => ("Dr. Lindqvist", "high-voltage", Pick("I need somebody to fly at a tornado. Not into it. Near it. My last pilot had questions.", "It's going to touch down in twenty minutes and I have three probes and no wings."), "Drop probes by a tornado"),
                "president" => ("A number that isn't one", "classical-building", Pick("You'll be picked up in ten minutes. You'll be flying the big one with the flag on it. You can't tell anybody.", "Both pilots ate at the same buffet. She lands at Maple in half an hour and you're the closest one with the hours."), "Fly the president"),
                "supply" => ("Major Reyes", "parachute", Pick("Forty people in a valley, two days without water. They'll shoot at you from both sides of it. I won't order you.", "My drop crew's grounded and my people are surrounded. Low, slow, and it isn't friendly."), "Drop supplies under fire"),
                "tanker" => ("Tanker Control", "fuel-pump", Pick("Three jets on fumes over water, and our tanker lost its captain. All you have to do is hold still.", "They've got nine minutes of fuel and you've got forty tons of it. Go up there and hold still."), "Refuel jets in the air"),
                _ => ("Major Reyes", "stethoscope", Pick("Troops in, wounded out. There's a dirt strip and it's hot. Nobody'd blame you.", "Six on stretchers. The helicopters can't get over the ridge in this heat. A plane could."), "Land in a fight"),
            };
            float until = Time.unscaledTime + 420; Notify("odd" + key + Save.day + Mathf.RoundToInt(Time.unscaledTime), from, text, "Answer", () => { if (Time.unscaledTime > until || InPlane || fieldFlying) { Toast(Pick("They found somebody else.", "Too late. It's done, one way or the other.")); return; } OddAsk(key, from, icon, text, yes); }, 9, () => Time.unscaledTime < until);
        }

        void OddAsk(string key, string from, string icon, string text, string yes) => Hud.OpenDial(from, new List<RadialDial.Item>
        {
            new RadialDial.Item { Label = "I'm on my way", Sub = yes + ". The plane's theirs, and so is the risk to it.", Icon = "pilot", Pick = () => OddStart(key) },
            new RadialDial.Item { Label = "Not today", Sub = "Somebody else will. Probably.", Icon = "cross-mark", Pick = () => Hud.Say(Pick("\"Understood.\" They'd already hung up.", "\"Right. No. Of course.\""), Hud.Muted, 3) },
        }, new RadialDial.Options { Icon = icon, Text = text, Confirm = true });

        // ---------- Into the seat ----------

        static readonly Jet.Livery OddRed = new Jet.Livery { Name = "FIRE", Body = "#F4F5F7", Belly = "#C8372D", Tail = "#C8372D", Stripe = "#E8742A", Engine = "#C8372D", Text = "#C8372D" }, OddWhite = new Jet.Livery { Name = "", Body = "#F4F5F7", Tail = "#C8372D", Stripe = "#C8372D", Engine = "#F4F5F7", Text = "#C8372D" }, OddBlack = new Jet.Livery { Name = "LOUD", Body = "#15171A", Belly = "#15171A", Tail = "#5E3FA8", Stripe = "#F06EA9", Engine = "#15171A", Text = "#F06EA9" },
            OddOrange = new Jet.Livery { Name = "", Body = "#E8742A", Belly = "#C85A1E", Tail = "#15171A", Stripe = "#F4F5F7", Engine = "#15171A", Text = "#F4F5F7" }, OddBlue = new Jet.Livery { Name = "", Body = "#DDE6EE", Belly = "#8FB3CF", Tail = "#1F4E8C", Stripe = "#1F4E8C", Engine = "#DDE6EE", Text = "#1F4E8C" }, OddOlive = new Jet.Livery { Name = "", Body = "#565C48", Belly = "#6C7260", Tail = "#4A503E", Stripe = "#565C48", Engine = "#4A503E", Text = "#2A2F26" };

        /// A plane that isn't yours, with you in it.
        bool Lend(AirSpec s, Jet.Livery paint, Vector3 at, float yaw)
        {
            if (InPlane || fieldFlying) return false; lentFree = true; if (InCabin) OffPlane(); TwinGone(); lentPlaneOut = planeOut; lentOut = true; planeOut = false; PlaneSolid(false); keptPlane = fieldPlane; if (keptPlane != null) keptPlane.gameObject.SetActive(false); if (fieldPlaneThing != null) fieldPlaneThing.gameObject.SetActive(false);
            Beyond.Prepare(Town); fieldPlane = Skylark.Build(transform, at, yaw, s, paint).transform; Board(true); if (!InPlane) { PutKestrelAway(); return false; } flyer.Park(at, yaw); flyer.Pos = at; flySky.SetMap(TownPicture()); return true;
        }

        /// Somebody else owns her and somebody else pays if she's bent.
        bool lentFree;

        /// Already up, at this speed over what she stalls at.
        void Fling(Vector3 at, float yaw, float fast = 1.7f, float lever = 0.6f)
        {
            var f = flyer; f.Pos = at; f.Yaw = yaw; f.OnGround = false; f.FlapSetting = 0; f.FlapDeg = 0; f.V = f.StallSpeed * fast; f.Lever = f.Power = lever; f.Gamma = 0; f.Pitch = 2; f.Bank = 0; flyAloft = 30; flyCamYaw = yaw; flyCam = at - Quaternion.Euler(0, yaw, 0) * Vector3.forward * 30 + Vector3.up * 8; flyWorst = 0; flyBounces = 0; flyAir.Follow(at, f.Velocity);
        }

        /// At the start of Maple's long runway with everything running.
        bool FromMaple(AirSpec s, Jet.Livery paint) { var m = Strips()[1]; if (!Lend(s, paint, m.A + m.Way(0) * (s.Length * 0.8f + 4), m.Yaw(0))) return false; flyer.FlapSetting = 1; flyPaved = true; return true; }

        void OddStart(string key)
        {
            if (InPlane || fieldFlying) return; var had = Save.airline.odds; had.Remove(key); had.Add(key); while (had.Count > 5) had.RemoveAt(0); You.ResetAll();
            Through(() =>
            {
                var o = new Odd { Key = key, Truth = oddTruth >= 0 ? oddTruth : UnityEngine.Random.Range(0, 60), Land = Strips()[1] }; odd = o; var j = new FlyJob { Kind = 10, Land = o.Land }; oddWind = Vector3.zero; bool ok = key switch { "fire" => OddFire(o, j), "heart" => OddHeart(o, j), "band" => OddBand(o, j), "ice" => OddIce(o, j), "storm" => OddStorm(o, j), "president" => OddPresident(o, j), "supply" => OddSupply(o, j), "tanker" => OddTanker(o, j), _ => OddWounded(o, j) };
                if (!ok) { OddClear(); return; } flyJob = j; flyFuel = 1; if (o.Away) DropRooms(); JobHud(true);
            }, () => flyAir == null || flyAir.Ready || odd != null && odd.Away);
        }
        void DropRooms() { DropGate(); DropRings(); }

        // ---------- Every frame of it ----------

        void OddTick(float dt, FlyJob j)
        {
            var o = odd; if (o == null) return; o.T += dt; o.Tick?.Invoke(dt); if (o != odd) return;
            if (o.Meter != null && o.All > 0 && !o.Down) j.Mood = Mathf.Clamp01(o.Left / o.All);
        }

        void OddClear()
        {
            var o = odd; odd = null; oddWind = Vector3.zero; oddFog = 0; if (o == null) return; if (o.Key is "race" or "stunt") ShowFlightGone(); foreach (var g in o.Things) if (g != null) Destroy(g); if (o.Stage != null) { FreePlane(o.Stage); } SkyOn(false);
        }

        /// Down and stopped where it ends: what it was worth to them.
        void OddDone(FlyJob j)
        {
            var o = odd; if (o == null) { flyJob = null; JobHud(false); return; } j.Down = true; float land = flyLast < 0.8f ? 1.15f : flyLast < 1.6f ? 1.05f : flyLast < 2.8f ? 0.95f : 0.8f; int pay = Mathf.Max(0, Mathf.RoundToInt((o.Pay?.Invoke() ?? 5000) * land / 50) * 50); string end = o.End?.Invoke(); if (pay > 0) Earn(pay, o.Key is "supply" or "tanker" or "wounded" ? "The Air Force" : "One good flight"); GainXp(Skill.Driving, 120); if (AirOn) Air.A.fame = Mathf.Min(10, Air.A.fame + 0.15f); if (!string.IsNullOrEmpty(end)) { Hud.Say(end, Hud.Mint, 7); Air.News(end); } Sfx("jingle_skill", 0.6f); Save.airline.oddsFlown++; WalkOff(j); JobHud(false); flyJob = null; OddClear(); if (!Shooting) Save.Write();
        }

        /// You got out, or she went in, before it was done.
        void OddOver(bool wreck) { var o = odd; OddClear(); if (o != null && !o.Sim && !wreck) Toast("You walked away from it. They'll remember that.", true); }

        bool OddWall(Vector3 p) { if (odd == null) return false; foreach (var (r, high) in odd.Walls) if (p.y < high && r.Contains(new Vector2(p.x, p.z))) return true; return false; }

        void Pic(FlyJob j, string name, string icon, Vector3 at, float near, float low, float high) => j.Stops.Add(new Stop { Name = name, Icon = icon, At = at, Near = near, Low = low, High = high });

        /// Out of a place of its own, through the clouds, and home.
        void OddHome(string say) => Through(() => { var o = odd; if (o == null || !InPlane) return; if (o.Stage != null) { FreePlane(o.Stage); o.Stage = null; } foreach (var g in o.Things) if (g != null) Destroy(g); o.Things.Clear(); o.Walls.Clear(); o.Tick = null; SkyOn(false); o.Away = false; oddWind = Vector3.zero; LineUp(o.Land, EasyEnd(o.Land)); Hud.Say(say, Hud.Mint, 5); }, () => flyAir.Ready);

        /// A shot from the ground at you. True if it hit.
        bool ShotAt(Vector3 from, float skill)
        {
            var f = flyer; bool hit = Luck() < skill * (Mathf.Abs(f.Bank) > 22 ? 0.45f : 1); var to = f.Pos + Vector3.up * 1.5f + (hit ? Vector3.zero : UnityEngine.Random.insideUnitSphere * 14); Tracer(from, to, 0.12f); PlayClip(Arms.Sound("rifle"), 0.45f * Mathf.InverseLerp(700, 60, (from - f.Pos).magnitude)); if (!hit) return false;
            flyHurt += 0.055f; flyShake = Mathf.Max(flyShake, 0.5f); Haptics.Hit(0.7f); Bullets.Burst(f.Pos + Vector3.up * 1.3f, Vector3.up, -f.Forward, Bullets.Kind.Metal, 1.4f); if (flyHurt > 0.45f && hurtSmoke == null) { HurtSmoke(); Hud.Say(Pick("Something's burning on the wing.", "We're hit. Oil's going."), Hud.Coral, 3); } return true;
        }

        /// A burning patch: flames you can see from miles off and a column of smoke leaning with the wind.
        GameObject Blaze(Vector3 at, float big)
        {
            var g = new GameObject("Wildfire"); g.transform.position = at; var fire = Cloud("Flames", Vector3.zero, g.transform, true, 90); var m = fire.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.9f); m.startSpeed = new ParticleSystem.MinMaxCurve(2, 8); m.startSize = new ParticleSystem.MinMaxCurve(5 * big, 12 * big); m.gravityModifier = -0.12f; var e = fire.emission; e.rateOverTime = 42; var s = fire.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = 26 * big; s.rotation = new Vector3(-90, 0, 0); FadePuff(fire, 0.5f, 1.2f, fireColors, new[] { (0f, 0f), (0.75f, 0.12f), (0.5f, 0.6f), (0f, 1f) }); fire.Play();
            var smoke = Cloud("Smoke", Vector3.up * 8, g.transform, false, 90); var n = smoke.main; n.loop = true; n.startLifetime = new ParticleSystem.MinMaxCurve(9, 14); n.startSpeed = new ParticleSystem.MinMaxCurve(7, 13); n.startSize = new ParticleSystem.MinMaxCurve(16 * big, 30 * big); n.startColor = new Color(0.32f, 0.29f, 0.27f, 0.75f); var e2 = smoke.emission; e2.rateOverTime = 6; var s2 = smoke.shape; s2.shapeType = ParticleSystemShapeType.Cone; s2.angle = 7; s2.radius = 14 * big; s2.rotation = new Vector3(-90, 0, 0); FadePuff(smoke, 0.7f, 3.4f, new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (0f, 0f), (0.7f, 0.12f), (0.4f, 0.7f), (0f, 1f) }); var v = smoke.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = 4.5f; v.y = 0; v.z = 2; smoke.Play();
            var glow = new GameObject("Glow").AddComponent<Light>(); glow.transform.SetParent(g.transform, false); glow.transform.localPosition = Vector3.up * 14; glow.range = 90 * big; glow.intensity = 4; glow.color = new Color(1, 0.5f, 0.18f); glow.shadows = LightShadows.None; return g;
        }

        // ---------- Wildfire ----------

        bool OddFire(Odd o, FlyJob j)
        {
            if (!FromMaple(AirSpec.Convair, OddRed)) return false; Vector3 spot = V3(-1240, 0, 420); for (int i = 0; i < 60; i++) { float x = UnityEngine.Random.Range(-1600f, -950f), z = UnityEngine.Random.Range(150f, 1000f); float h = Mtn.Grid(x, z), slope = Mathf.Max(Mathf.Abs(Mtn.Grid(x + 60, z) - h), Mathf.Abs(Mtn.Grid(x, z + 60) - h)); if (!Mtn.In(x, z) || Mtn.InLake(x, z, 90) || h > 95 || slope > 22) continue; spot = V3(x, h, z); break; }
            var fires = new List<GameObject>(); int loads = 7; void Light1(Vector3 p, string name) { p.y = Mtn.In(p.x, p.z) ? Mtn.Grid(p.x, p.z) : 0; var g = Blaze(p, 1); fires.Add(g); o.Things.Add(g); Pic(j, name, "fire", p, 210, 8, 185); } float a = Luck() * 360; for (int i = 0; i < 3; i++) Light1(spot + Quaternion.Euler(0, a, 0) * V3((i - 1) * 190, 0, UnityEngine.Random.Range(-60, 60)), "Fire " + (i + 1)); o.DropAt = true; bool jumped = false;
            o.Tick = dt => { for (int i = 0; i < fires.Count; i++) if (fires[i] != null && !j.Stops[i].Done && fires[i].transform.localScale.x < 1.6f) fires[i].transform.localScale += Vector3.one * dt * 0.0035f; if (o.T > 1.5f && o.T < 3 && o.Good == 0) { o.Good = 100; Hud.Say("Three fires, seven loads. Low enough to smell it, and let go just before you're over.", Hud.Mint, 6); } };
            o.Drop = () =>
            {
                if (Time.time < o.Next || loads <= 0) return; o.Next = Time.time + 2.5f; loads--; o.Tries++; var s = j.Next; int at = j.Stops.IndexOf(s); var f = flyer; var fall = f.Pos + f.Velocity * Mathf.Clamp((f.Pos.y - s.At.y) / 26, 0.8f, 4); float miss = Flat(fall - s.At).magnitude, good = Mathf.Clamp01(1.25f - miss / 105); RedRain(); AirSounds.Under("hatch", 0.6f);
                if (good > 0.35f) { s.Done = true; o.Good += 1; var g = fires[at]; Then(2.2f, () => { if (g != null) { foreach (var ps in g.GetComponentsInChildren<ParticleSystem>()) { var e = ps.emission; e.rateOverTime = ps.name == "Smoke" ? 1.5f : 0; } var l = g.GetComponentInChildren<Light>(); if (l != null) l.enabled = false; } }); Hud.Say(good > 0.85f ? "Right down the middle of it." : "That's got it.", Hud.Mint, 2.6f); }
                else Hud.Say(loads == 0 ? "That was the last load." : miss > 200 ? "You watered a hillside. " + loads + " left." : "It hit the edge. " + loads + " left.", Hud.Gold, 2.8f);
                if (!jumped && o.Good == 102 && o.Truth % 5 < 2) { jumped = true; Then(4, () => { if (odd != o || flyJob != j) return; loads++; Light1(fires[1].transform.position + Quaternion.Euler(0, a + 90, 0) * V3(230, 0, 0), "The cabins"); JobHud(true); Hud.Say("It's jumped the ridge! There are cabins down there, there are people in those!", Hud.Coral, 5); }); }
                if (loads == 0) foreach (var x in j.Stops) x.Done = true; if (j.Next == null) Then(4.5f, () => { if (odd == o) Hud.Say(o.Good - 100 >= j.Stops.Count ? "That's all of them. Look behind you, it's only smoke. Bring her home." : "We're empty. The ground crews will have to do the rest.", Hud.Mint, 4.5f); });
            };
            o.Pay = () => 6000 + (o.Good - 100) * 6500; o.End = () => o.Good - 100 >= j.Stops.Count ? jumped ? "Nobody lost a house. Somebody's painted a sign with your name on it, spelled wrong." : "The fire's out. Pinecrest smells like a campfire and that's all." : "They stopped it at the road, in the end. It took all night."; return true;
        }

        /// The load going out behind her, a red curtain that falls and drifts.
        void RedRain()
        {
            var ps = Cloud("Load", Vector3.zero, null, false, 260); ps.transform.SetParent(fieldPlane, false); ps.transform.localPosition = new Vector3(0, 0.4f, -2); var m = ps.main; m.loop = false; m.duration = 2; m.startLifetime = new ParticleSystem.MinMaxCurve(3.4f, 5.4f); m.startSpeed = new ParticleSystem.MinMaxCurve(1, 5); m.startSize = new ParticleSystem.MinMaxCurve(5, 9); m.gravityModifier = 0.85f; m.startColor = new Color(0.72f, 0.2f, 0.14f, 0.9f); var inh = ps.inheritVelocity; inh.enabled = true; inh.mode = ParticleSystemInheritVelocityMode.Initial; inh.curve = 0.45f; var e = ps.emission; e.rateOverTime = 115; var s = ps.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 1.2f; var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 26; lim.dampen = 0.08f; FadePuff(ps, 0.4f, 2.4f, new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (0f, 0f), (0.85f, 0.08f), (0.5f, 0.6f), (0f, 1f) }); ps.Play(); Destroy(ps.gameObject, 9); flyer.Gamma += 3; Haptics.Hit(0.5f);
        }

        // ---------- A heart ----------

        bool OddHeart(Odd o, FlyJob j)
        {
            var m = Strips()[1]; if (!Lend(AirSpec.Lear, OddWhite, m.A, 0)) return false; bool south = o.Truth % 2 == 0; var from = south ? V3(-700, 330, -1180) : V3(1980, 330, -900); var to = Flat(m.Mid - from); Fling(from, Quaternion.LookRotation(to).eulerAngles.y, 2, 0.7f); o.Meter = "red-heart"; o.All = o.Left = 185; int twist = o.Truth / 2 % 4; bool told = false;
            o.Tick = dt =>
            {
                if (!o.Down) { o.Left -= dt; if (flyer.OnGround && flyer.V < 20) o.Down = true; } if (o.T > 1.2f && o.T - dt <= 1.2f) Hud.Say("Your airplane. It's in the box behind you, and it's still beating. Maple, as fast as you dare.", Hud.Mint, 5);
                if (!told && o.T > 22) { told = true; if (twist == 0 && FieldTier >= 3) { o.Land = j.Land = Strips()[0]; Hud.Say("\"Maple's closed, there's a truck on its side across both runways. Can you make Eastgate?\"", Hud.Coral, 6); } else if (twist == 1) { o.Left -= 38; Hud.Say("\"The battery on the box is going. You've got less time than we said.\"", Hud.Coral, 5); } else if (twist == 2) { oddWind = Quaternion.Euler(0, 180, 0) * V3(0, 0, 8.5f); Hud.Say("\"Wind's come round. It'll be straight across the runway.\"", Hud.Gold, 5); } else Hud.Say("\"She's asking what your name is. The little girl.\"", Hud.Mint, 5); }
                if (o.Left <= 0 && !o.Down) { o.Left = 0; if (o.Tries++ == 0) Hud.Say("\"...Bring it in anyway. We'll try.\"", Hud.Gold, 4); }
            };
            o.Pay = () => o.Left > 0 ? 9000 + Mathf.RoundToInt(o.Left) * 60 : 4000; o.End = () => { bool lived = o.Left > 0 || Luck() < 0.3f; if (lived) Save.needs[(int)Need.Social] = 100; return lived ? Pick("It started on the first try. She woke up and asked for pancakes.", "It's beating, in there where it belongs. There's a drawing of an airplane at the desk for you.") : "They tried for two hours. The surgeon came down to the ramp to tell you himself."; }; return true;
        }

        // ---------- The band ----------

        bool OddBand(Odd o, FlyJob j)
        {
            if (!FromMaple(AirSpec.Gulfstream, OddBlack)) return false; o.Wild = true; j.Mood = 0.35f; var sights = new List<string> { "Skyline Downtown", "Sunset Pier", "Coast Highway", "Silver Bay Circuit", "Bay Bridge", "Cliffside" }; int skip = o.Truth % 4; for (int i = skip; i < sights.Count && j.Stops.Count < 3; i++) if (SightAt(sights[i]) is Vector3 at) Pic(j, sights[i], PlacePics.TryGetValue(sights[i], out var p) ? p : "camera", at, 300, 0, 210); float say = 0; float turned = 0, was = 0;
            o.Tick = dt =>
            {
                var f = flyer; if (o.T > 1.2f && o.T - dt <= 1.2f) Hud.Say("\"Captain! Do you do requests? LOW. That's the request.\"", Hud.Mint, 5); if (f.OnGround) { was = f.Bank; return; } float fun = Mathf.InverseLerp(20, 38, Mathf.Abs(f.Bank)) * 0.05f + Mathf.Abs(f.Load - 1) * 0.10f + Mathf.InverseLerp(120, 40, f.Pos.y - flyGround) * 0.03f; j.Mood = Mathf.Clamp01(j.Mood + (fun - 0.013f) * dt); turned += Mathf.Abs(f.Bank - was); was = f.Bank;
                if (Time.time > say && o.T > 12) { say = Time.time + UnityEngine.Random.Range(13f, 27f); Hud.Say(j.Mood > 0.65f ? Pick("\"AGAIN! DO IT AGAIN!\"", "Somebody's playing the bass line on the overhead bins.", "\"The drummer's upside down! He LOVES it!\"") : j.Mood > 0.3f ? Pick("\"Is that all it does?\"", "\"My grandmother flies like this.\"") : Pick("They're reading magazines. Leather magazines.", "Somebody back there yawned into the speaker."), j.Mood > 0.5f ? Hud.Mint : Hud.Gold, 3); }
            };
            o.Over = s => { s.Done = true; j.Mood = Mathf.Min(1, j.Mood + 0.12f); Sfx("ui_confirmation_002", 0.5f); Hud.Say(j.Next == null ? "\"That's the album cover! Take us down, captain. Gently? No. Whatever.\"" : s.Name + ". " + Pick("\"There's my ex's house! Wave!\"", "\"Write that down, that's a verse!\"", "\"I can see somebody's lunch!\""), Hud.Mint, 3.4f); };
            o.Pay = () => Mathf.RoundToInt(3000 + 15000 * j.Mood * j.Mood); o.End = () => j.Mood > 0.7f ? "You're in the song. It's the second verse, and it isn't flattering, and it's number one." : j.Mood > 0.35f ? "They signed the wing. In marker. You didn't ask them to." : "They took the bus home. They said the bus had more edge."; return true;
        }

        // ---------- Places of their own ----------

        /// Ground to the horizon, and what stands on it.
        Transform StageAt(Odd o, string ground, Action<Kit> put)
        {
            o.Away = true; o.Stage = new GameObject("Somewhere else").transform; o.Stage.SetParent(transform, false); o.Stage.position = OddO; var k = new Kit(); var m = PocketPet.Surf.Get("grass", ground, 1, true); for (int x = -6; x < 6; x++) for (int z = -6; z < 6; z++) k.Ground(m, new Rect(x * 900, z * 900, 900, 900), 0, 0.04f); put(k); k.Build(o.Stage, "Ground", true, true); return o.Stage;
        }
        void Hills(Kit k, Material m, System.Random r, float from) { for (int i = 0; i < 34; i++) { float a = i / 34f * 360 + (float)r.NextDouble() * 8, d = from + (float)r.NextDouble() * 900, big = 320 + (float)r.NextDouble() * 420; var p = Quaternion.Euler(0, a, 0) * V3(0, -20, d); k.Dome(m, p, big, big * (0.25f + (float)r.NextDouble() * 0.3f), 11, 4, 0.03f); } }
        Vector3 At0(float x, float y, float z) => OddO + V3(x, y, z);
        void OddBlock(Odd o, Kit k, Material wall, Material roof, float x, float z, float w, float d, float h, float yaw, bool broken, System.Random r)
        {
            var q = Quaternion.Euler(0, yaw, 0); if (broken) { for (int i = 0; i < 4; i++) { float hh = h * (0.35f + 0.65f * (float)r.NextDouble()); var side = i % 2 == 0; k.Block(wall, V3(x, 0, z) + q * (side ? V3(0, 0, (i - 1) * d / 2) : V3((i - 2) * w / 2, 0, 0)), side ? V3(w, hh, 0.4f) : V3(0.4f, hh, d), yaw, 0.3f); } k.Dome(roof, V3(x, 0, z), w * 0.35f, h * 0.22f, 9, 3); }
            else { k.Block(wall, V3(x, 0, z), V3(w, h, d), yaw, 0.3f); k.Gable(roof, wall, V3(x, h, z), w, d, d * 0.34f, yaw); } float s = Mathf.Max(w, d); var c = At0(x, 0, z); o.Walls.Add((new Rect(c.x - s / 2, c.z - s / 2, s, s), h * (broken ? 0.9f : 1.3f)));
        }
        /// Ones who stand about there: soldiers, people with a stretcher, a man with a flag.
        Avatar OddFolk(Odd o, Vector3 at, float yaw, int look, string act = null) { var a = SomeBody(o.Stage, look, look % 3 == 0 ? "Worker_Female" : "Casual_Bald"); a.transform.position = at; a.transform.rotation = Quaternion.Euler(0, yaw, 0); if (act != null) a.Play(act, false, true); return a; }

        // ---------- On the ice ----------

        bool OddIce(Odd o, FlyJob j)
        {
            var m = Strips()[1]; if (!Lend(AirSpec.Otter, OddOrange, m.A, 0)) return false; var r = new System.Random(o.Truth); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); int waits = o.Truth % 3; var ice = Shapes.Mat(Shapes.Hex("#DDEAF2"), 0.55f); var snow = Shapes.Mat(Shapes.Hex("#F4F8FB"), 0.1f); var sea = Shapes.Mat(Shapes.Hex("#16384C"), 0.75f); var red = Shapes.Mat(Shapes.Hex("#D8402F"), 0.25f); var drum = Shapes.Mat(Shapes.Hex("#1E2430"), 0.4f); var tent = Shapes.Mat(Shapes.Hex("#E8742A"), 0.2f);
            StageAt(o, "#EEF4F8", k =>
            {
                Hills(k, snow, r, 2300); k.Ground(ice, Rect.MinMaxRect(-420, -20, 420, 20), 0.03f, 0.05f);
                // Black water in long cracks, broken plates, and ridges the wind has piled up: keep off all of it.
                for (int i = 0; i < 26; i++) { float x = R(-1800, 1800), z = (r.Next(2) == 0 ? -1 : 1) * R(130, 1500), len = R(120, 520); var way = Quaternion.Euler(0, R(-30, 30), 0) * V3(1, 0, 0); var side = V3(-way.z, 0, way.x); float w = R(5, 26); var a = V3(x, 0.04f, z); k.Face(sea, a - way * len / 2 - side * w * 0.3f, a - way * len * 0.1f - side * w, a + way * len / 2 + side * w * 0.2f, a - way * len * 0.05f + side * w, Vector2.one * 0.1f); }
                for (int i = 0; i < 90; i++) { float x = R(-1500, 1500), z = (r.Next(2) == 0 ? -1 : 1) * R(60, 900), s = R(2, 9); k.Box(ice, V3(x, s * 0.2f, z), V3(s * 1.6f, s * 0.7f, s), Quaternion.Euler(R(-30, 30), R(0, 180), R(-25, 25)), Vector2.one * 0.3f); if (s > 4) { var c = At0(x, 0, z); o.Walls.Add((new Rect(c.x - s * 0.7f, c.z - s * 0.5f, s * 1.4f, s), s * 0.7f)); } }
                for (int i = -10; i <= 10; i++) foreach (int e in new[] { -1, 1 }) { var p = V3(i * 42, 0, e * 23); k.Cyl(drum, p, 0.3f, 0.9f, 12); k.Box(red, p + V3(0.45f, 1.7f, 0), V3(0.9f, 0.55f, 0.03f)); k.Cyl(drum, p, 0.03f, 2, 6); }
                for (int i = 0; i < 5; i++) { float x = -60 + i * 15; k.Dome(i % 2 == 0 ? tent : red, V3(x, 0, 58 + i % 2 * 9), 4.2f, 3.2f, 18, 7); var c = At0(x, 0, 58 + i % 2 * 9); o.Walls.Add((new Rect(c.x - 4, c.z - 4, 8, 8), 3)); } k.Cyl(drum, V3(20, 0, 60), 0.08f, 14, 8); k.Box(snow, V3(30, 1.1f, 62), V3(9, 2.2f, 3), 0);
            });
            for (int i = 0; i < 4; i++) OddFolk(o, At0(-14 + i * 5, 0, 27), 180, 31 + i * 17 + o.Truth, i == 0 ? "victory" : "idle"); var ice0 = new Strip { Name = "The ice", Icon = "snowflake", A = At0(-420, 0, 0), B = At0(420, 0, 0), Half = 20, In = 60 }; Pic(j, "Station Nord", "snowflake", At0(0, 0, 0), 0, 0, 0); Fling(At0(-1750, 150, 40), 90, 1.8f, 0.5f); oddWind = V3(0, 0, (o.Truth % 2 == 0 ? 1 : -1) * R(1.5f, 5.5f)); float still = 0, crack = 0; int stage = 0; flyPaved = false;
            o.Tick = dt =>
            {
                var f = flyer; if (o.T > 1 && o.T - dt <= 1) Hud.Say("Between the oil drums. It's thick there. It's thinner everywhere else.", Hud.Mint, 5);
                if (stage == 0 && f.OnGround && f.V < 0.7f) { if (!ice0.Over(f.Pos, 30)) return; still += dt; if (still > 0.6f) { stage = 1; still = 0; AirSounds.Under("latch", 0.6f); Hud.Say(waits == 0 ? "\"Nine of us. And a dog. There was always a dog.\" They're climbing in." : waits == 1 ? "They're lifting somebody in on a door. Hold her still." : "\"You came. She said nobody'd come.\"", Hud.Mint, 5); } }
                else if (stage == 1) { still += dt; if (still > 7.5f) { stage = 2; j.Stops[0].Done = true; foreach (var a in o.Stage.GetComponentsInChildren<Avatar>()) Destroy(a.gameObject); bool breaks = o.Truth % 5 < 3; crack = breaks ? 17 : 0; if (breaks) { PlayClip(CarSound.Any("thud"), 1); AirSounds.Under("stone", 0.8f); Haptics.Hit(1); flyShake = 0.8f; Hud.Say("That noise was the ice. GO.", Hud.Coral, 4); } else Hud.Say("Door's shut. Take us out of here.", Hud.Mint, 3.5f); } }
                else if (stage == 2) { if (crack > 0 && f.OnGround) { crack -= dt; if (crack < 9 && crack + dt >= 9) { flyShake = 0.7f; PlayClip(CarSound.Any("thud"), 0.8f); } if (crack <= 0) { CrashPlane("The ice let go under you."); return; } } if (!f.OnGround && f.Pos.y > 130) { stage = 3; OddHome(waits == 0 ? "\"Is that... trees? Look at the trees!\" Maple's ahead." : "Maple's ahead. There's an ambulance waiting."); } }
            };
            o.Pay = () => 16000; o.End = () => waits == 0 ? "Nine people and a dog kissed the runway. The dog went first." : waits == 1 ? "The doctor's going to be fine. She's already telling the nurses they're doing it wrong." : "She stood on the grass a long time. She hadn't seen any in fourteen months."; return true;
        }

        // ---------- The storm ----------

        bool OddStorm(Odd o, FlyJob j)
        {
            var m = Strips()[1]; if (!Lend(AirSpec.Baron, OddOrange, m.A, 0)) return false; var r = new System.Random(o.Truth); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); var barn = Shapes.Mat(Shapes.Hex("#8E2F27"), 0.15f); var tin = Shapes.Mat(Shapes.Hex("#9AA3AA"), 0.4f); var white = Shapes.Mat(Shapes.Hex("#E9E6DC"), 0.15f); var road = Shapes.Mat(Shapes.Hex("#4A4D52"), 0.1f); string[] crops = { "#8A8B3E", "#C2A64A", "#5E7A3A", "#A67C46", "#6F8D45" };
            StageAt(o, "#76803F", k =>
            {
                for (int x = -7; x < 7; x++) for (int z = -5; z < 5; z++) if (r.Next(4) > 0) k.Ground(PocketPet.Surf.Get("grass", crops[r.Next(5)], 1, true), new Rect(x * 260 + 12, z * 260 + 12, 236, 236), 0.05f, 0.07f); k.Ground(road, new Rect(-3000, -4, 6000, 8), 0.09f, 0.1f); k.Ground(road, new Rect(256, -2600, 8, 5200), 0.10f, 0.1f);
                for (int i = 0; i < 9; i++) { float x = R(-1500, 1500), z = (i % 2 == 0 ? 1 : -1) * R(50, 900); OddBlock(o, k, barn, tin, x, z, 22, 13, 7, R(0, 90), false, r); OddBlock(o, k, white, tin, x + 40, z + 18, 12, 9, 6, 0, false, r); k.Cyl(tin, V3(x - 26, 0, z + 6), 4, 15, 16); k.Dome(tin, V3(x - 26, 15, z + 6), 4, 2.5f, 16, 4); var c = At0(x - 26, 0, z + 6); o.Walls.Add((new Rect(c.x - 4, c.z - 4, 8, 8), 17)); } for (int i = -30; i < 30; i++) { k.Cyl(barn, V3(i * 60, 0, 9), 0.16f, 9, 6); k.Box(barn, V3(i * 60, 8.4f, 9), V3(0.14f, 0.14f, 2.4f)); }
            });
            var tw = new GameObject("Tornado").transform; tw.SetParent(o.Stage, false); var eye = At0(260, 0, 80); var funnel = Twister(tw); float turn = 1, twistAt = R(18, 34); bool split = o.Truth % 3 == 0, town = o.Truth % 3 == 1; Transform tw2 = null; for (int i = 0; i < 3; i++) Pic(j, "Probe " + (i + 1), "high-voltage", eye, 215, 0, 400); o.DropAt = true; Fling(At0(-1500, 210, -160), 85, 1.9f, 0.65f); var way = V3(R(4, 8), 0, R(-3, 3)); float flash = 3;
            o.Tick = dt =>
            {
                var f = flyer; eye += way * dt * turn; tw.position = eye; tw.rotation = Quaternion.Euler(Mathf.Sin(o.T * 0.4f) * 5, 0, Mathf.Cos(o.T * 0.33f) * 6); foreach (var s in j.Stops) if (!s.Done) s.At = eye; if (o.T > 1 && o.T - dt <= 1) Hud.Say("There. Get inside 200 yards, let one go, and get out before it notices you. Three times.", Hud.Mint, 6);
                var to = Flat(eye - f.Pos); float d = to.magnitude, pull = Mathf.InverseLerp(520, 60, d); oddWind = to.normalized * pull * 13 + V3(-to.normalized.z, 0, to.normalized.x) * pull * 17; airRough = pull; flyShake = Mathf.Max(flyShake, pull * 0.45f); if (d < 34 && f.Pos.y < 420) { CrashPlane("It noticed you."); return; }
                if (o.T > twistAt && o.Tries == 0) { o.Tries = 1; if (split) { var g = new GameObject("Second").transform; g.SetParent(o.Stage, false); Twister(g); g.localScale = Vector3.one * 0.6f; tw2 = g; Hud.Say("There's two of them. THERE'S TWO OF THEM.", Hud.Coral, 4); } else if (town) { turn = -2.2f; Hud.Say("It's turned round. It never does that. It's coming at us!", Hud.Coral, 4); } else Hud.Say("Look at the size of it. Look at it! I love my job.", Hud.Mint, 4); }
                if (tw2 != null) { var p = eye + Quaternion.Euler(0, o.T * 9, 0) * V3(260, 0, 0); tw2.position = p; if (Flat(p - f.Pos).magnitude < 24 && f.Pos.y < 300) { CrashPlane("The other one got you."); return; } } if ((flash -= dt) < 0) { flash = R(2.5f, 9); Lightning(d < 260); }
            };
            o.Drop = () =>
            {
                if (Time.time < o.Next) return; o.Next = Time.time + 3; var s = j.Next; if (s == null) return; float d = Flat(eye - flyer.Pos).magnitude; s.Done = true; o.Good += d < 120 ? 3 : d < 170 ? 2 : 1; AirSounds.Under("latch", 0.6f); Hud.Say(d < 120 ? "It took it! Right up the middle! Are you insane? Do it again!" : d < 170 ? "Good, that's good. It's climbing." : "A bit far. It'll read something. Probably.", d < 170 ? Hud.Mint : Hud.Gold, 3); if (j.Next == null) { Then(3, () => { if (odd == o && flyJob == j && !flyCrashed) OddHome("\"Three for three. I'm going to be so famous.\" Maple's ahead."); }); }
            };
            o.Pay = () => 5000 + o.Good * 1700; o.End = () => o.Good >= 8 ? "The best numbers anybody ever got out of one. She named the paper after your plane." : "Forty-one minutes more warning, next time, for everybody in its way. That's what it bought."; return true;
        }

        /// The spinning thing itself: a rope of dark air from the cloud to the ground, and the dirt it's eating.
        Transform Twister(Transform on)
        {
            var ps = Cloud("Funnel", Vector3.zero, on, false, 420); var m = ps.main; m.loop = true; m.simulationSpace = ParticleSystemSimulationSpace.Local; m.startLifetime = 6; m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(22, 34); m.startColor = new Color(0.27f, 0.27f, 0.29f, 0.85f); m.prewarm = true; var e = ps.emission; e.rateOverTime = 62; var s = ps.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = 13; s.rotation = new Vector3(-90, 0, 0); var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local; v.y = 72; v.x = 0; v.z = 0; v.orbitalY = 2.6f; v.orbitalX = 0; v.orbitalZ = 0; v.radial = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 0, 1, 26)); FadePuff(ps, 0.55f, 3.1f, new[] { (new Color(0.75f, 0.66f, 0.55f), 0f), (Color.white, 0.25f), (new Color(0.7f, 0.72f, 0.78f), 1f) }, new[] { (0.2f, 0f), (0.9f, 0.08f), (0.85f, 0.85f), (0f, 1f) }); ps.Play();
            var dirt = Cloud("Dirt", Vector3.up * 3, on, false, 160); var n = dirt.main; n.loop = true; n.simulationSpace = ParticleSystemSimulationSpace.Local; n.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3.2f); n.startSpeed = new ParticleSystem.MinMaxCurve(4, 14); n.startSize = new ParticleSystem.MinMaxCurve(12, 30); n.startColor = new Color(0.42f, 0.34f, 0.24f, 0.8f); var e2 = dirt.emission; e2.rateOverTime = 48; var s2 = dirt.shape; s2.shapeType = ParticleSystemShapeType.Hemisphere; s2.radius = 22; s2.rotation = new Vector3(-90, 0, 0); var w = dirt.velocityOverLifetime; w.enabled = true; w.orbitalY = 2.2f; w.orbitalX = 0; w.orbitalZ = 0; FadePuff(dirt, 0.6f, 1.7f, new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (0f, 0f), (0.8f, 0.2f), (0f, 1f) }); dirt.Play();
            var lid = Cloud("Wall cloud", Vector3.up * 440, on, false, 60); var q = lid.main; q.loop = true; q.simulationSpace = ParticleSystemSimulationSpace.Local; q.startLifetime = 16; q.startSpeed = 0.5f; q.startSize = new ParticleSystem.MinMaxCurve(170, 300); q.startColor = new Color(0.22f, 0.23f, 0.27f, 0.9f); q.prewarm = true; var e3 = lid.emission; e3.rateOverTime = 3.5f; var s3 = lid.shape; s3.shapeType = ParticleSystemShapeType.Circle; s3.radius = 330; s3.rotation = new Vector3(-90, 0, 0); FadePuff(lid, 0.9f, 1.2f, new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (0f, 0f), (0.9f, 0.2f), (0.9f, 0.8f), (0f, 1f) }); lid.Play(); return on;
        }

        // ---------- The president ----------

        /// Two fighters off your wingtips, a little loose, as real ones are.
        List<Transform> Fighters(Odd o, int n) { var l = new List<Transform>(); var prefab = Catalog.Find("bl-jet"); for (int i = 0; i < n; i++) { var g = new GameObject("Fighter"); g.transform.SetParent(transform, false); if (prefab != null) { var m = Instantiate(prefab, g.transform, false); BlenderCar.Dress(m, null); m.transform.localPosition = Vector3.down * 1.7f; } o.Things.Add(g); l.Add(g.transform); } return l; }
        void HoldAt(Transform t, Vector3 off, float dt, float stiff, int seed) { var f = flyer; var p = f.Pos + Quaternion.Euler(0, f.Yaw, 0) * (off + V3(Mathf.Sin(Time.time * 0.8f + seed) * 0.7f, Mathf.Sin(Time.time * 1.1f + seed * 2) * 0.6f, Mathf.Sin(Time.time * 0.5f + seed * 3) * 1.4f)); if ((t.position - p).magnitude > 900) t.position = p; t.position = Vector3.Lerp(t.position + f.Velocity * dt, p, 1 - Mathf.Exp(-dt * stiff)); t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(-f.Gamma, f.Yaw, -f.Bank + Mathf.Sin(Time.time + seed) * 3), 1 - Mathf.Exp(-dt * 3)); }

        bool OddPresident(Odd o, FlyJob j)
        {
            var m = Strips()[1]; if (!Lend(AirSpec.Jumbo, OddBlue, m.A, 0)) return false; o.Folk = "president"; var at = V3(1980, 380, -1000); Fling(at, 300, 1.75f, 0.6f); var a = SightAt("Skyline Downtown") ?? V3(600, 0, -300); Pic(j, "Past the city", "cityscape", a, 420, 90, 620); int what = o.Truth % 3; var jets = Fighters(o, 2); Transform other = null; float seen = -1; bool low = false; var b = m.Aim(m.Easy) - m.Way(m.Easy) * 1300; Pic(j, "Lined up", "airplane-arrival", b, 420, 0, 520);
            o.Tick = dt =>
            {
                for (int i = 0; i < 2; i++) if (seen < 0 || i == 1) HoldAt(jets[i], V3((i == 0 ? -1 : 1) * 52, 4, -14 - i * 7), dt, 2.4f, i * 5); if (o.T > 1.2f && o.T - dt <= 1.2f) Hud.Say("\"Good afternoon, captain. She's asleep. Everybody would like that to continue.\"", Hud.Mint, 6);
                if (o.T > 26 && seen < 0) { seen = 0; if (what == 0) { Hud.Say("\"Unknown traffic, two miles, closing. Get her below six hundred feet. NOW.\"", Hud.Coral, 6); other = new GameObject("Stranger").transform; other.SetParent(transform, false); Skylark.Build(other, flyer.Pos + V3(700, 80, 700), flyer.Yaw + 180); o.Things.Add(other.gameObject); } else if (what == 1) { Hud.Say(Pick("She's awake. She's standing behind you. \"Mind if I watch?\"", "\"Captain? My granddaughter's back here. Could you... wave the wings at Maple? Once?\""), Hud.Mint, 6); } else Hud.Say("\"There's a protest on the runway. Give them two minutes. Don't tell her.\"", Hud.Gold, 5); }
                if (seen >= 0) { seen += dt; if (what == 0) { if (jets[0] != null && seen < 14) { var to = flyer.Pos + V3(420, 60, 420); jets[0].position += (to - jets[0].position).normalized * dt * 170; if (seen > 4 && seen < 5.2f && Time.frameCount % 5 == 0) Tracer(jets[0].position, to + UnityEngine.Random.insideUnitSphere * 30, 0.2f); } low |= flyer.Pos.y - flyGround < 185; if (seen > 14 && o.Tries == 0) { o.Tries = 1; Hud.Say(low ? "\"It was a dentist. In a little plane. He's very sorry.\" The jet's back on your wing." : "\"We had to put a jet between you and him, captain. It was a dentist. Next time, dive.\"", low ? Hud.Mint : Hud.Gold, 5); if (!low) j.Mood -= 0.25f; if (other != null) Destroy(other.gameObject); seen = -1; o.T = -9999; } } }
            };
            o.Pay = () => Mathf.RoundToInt(12000 + 26000 * j.Mood * j.Mood); o.End = () => j.Mood > 0.75f ? "She shook your hand on the stairs and said your name right. There's a cufflink in your pocket you didn't put there." : j.Mood > 0.4f ? "\"Bumpy,\" she said. That was all she said." : "There's coffee on a treaty. They'd like you to never speak of this."; return true;
        }

        // ---------- A valley you won't find on a map ----------

        void WarValley(Odd o, System.Random r, float hot)
        {
            float R(float a, float b) => a + (float)r.NextDouble() * (b - a); var clay = Shapes.Mat(Shapes.Hex("#B79A72"), 0.08f); var roof = Shapes.Mat(Shapes.Hex("#8A7455"), 0.08f); var rock = PocketPet.Surf.Get("dirt", "#8C7656", 1, true); var dust = Shapes.Mat(Shapes.Hex("#CBB389"), 0.05f); var river = Shapes.Mat(Shapes.Hex("#4F7F86"), 0.7f); var scrub = Shapes.Mat(Shapes.Hex("#6E7444"), 0.05f); var burnt = Shapes.Mat(Shapes.Hex("#2E2A26"), 0.1f);
            StageAt(o, "#B49B6E", k =>
            {
                Hills(k, rock, r, 2150); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 13; i++) { float x = -2000 + i * 330 + R(-60, 60), z = e * R(620, 760), big = R(210, 330), high = big * R(0.35f, 0.62f); k.Dome(rock, V3(x, -8, z), big, high, 12, 5, 0.04f); var c = At0(x, 0, z); o.Walls.Add((new Rect(c.x - big * 0.55f, c.z - big * 0.55f, big * 1.1f, big * 1.1f), high * 0.72f)); }
                k.Ground(dust, Rect.MinMaxRect(-330, -13, 330, 13), 0.05f, 0.06f); k.Ground(dust, Rect.MinMaxRect(-2600, 90, 2600, 97), 0.04f, 0.1f); for (int i = -18; i < 18; i++) k.Ground(river, new Rect(i * 140, -150 + Mathf.Sin(i * 0.7f) * 40, 142, 26), 0.05f, 0.05f);
                for (int i = 0; i < 30; i++) { float x = (i % 2 == 0 ? 1 : -1) * R(120, 1300), z = 130 + R(0, 190); if (Mathf.Abs(x) < 330) z += 30; OddBlock(o, k, clay, roof, x, z, R(9, 17), R(8, 13), R(3.6f, 7), R(-12, 12), i % 3 == 0, r); } for (int i = 0; i < 160; i++) { float x = R(-1900, 1900), z = (r.Next(2) == 0 ? -1 : 1) * R(60, 560); k.Dome(scrub, V3(x, 0, z), R(1.2f, 3.4f), R(1, 2.6f), 7, 3); } for (int i = 0; i < 7; i++) { float x = R(-700, 700); k.Box(burnt, V3(x, 0.9f, 93), V3(4.6f, 1.5f, 2.1f), R(0, 180)); }
            });
            guns.Clear(); int n = Mathf.RoundToInt(hot * 7); for (int i = 0; i < n; i++) guns.Add((At0(R(-1000, 1000), 0, (i % 2 == 0 ? 1 : -1) * R(260, 500)) + Vector3.up * R(4, 30), Time.time + R(6, 14)));
        }
        readonly List<(Vector3 at, float due)> guns = new List<(Vector3, float)>();
        void GunsTick(float skill, float dt)
        {
            for (int i = 0; i < guns.Count; i++) { var (at, due) = guns[i]; if (Time.time < due) continue; float d = (flyer.Pos - at).magnitude; bool burst = Luck() < 0.72f; guns[i] = (at, Time.time + (burst ? 0.13f : UnityEngine.Random.Range(1.6f, 5f))); if (d > 850) continue; ShotAt(at, skill * Mathf.InverseLerp(900, 120, d) * (flyer.OnGround ? 0.7f : 1)); }
        }

        bool OddSupply(Odd o, FlyJob j)
        {
            var m = Strips()[1]; if (!Lend(AirSpec.Hercules, OddOlive, m.A, 0)) return false; var r = new System.Random(o.Truth); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); WarValley(o, r, 1); int what = o.Truth % 3; string[] smoke = { "#E8542A", "#8A4FD0", "#3FB36B" }; for (int i = 0; i < 3; i++) { var p = At0(-650 + i * 620 + R(-90, 90), 0, R(-70, 50)); o.Things.Add(Signal(p, Shapes.Hex(smoke[i]))); Pic(j, "Smoke " + (i + 1), "parachute", p, 260, 20, 210); } o.DropAt = true; Fling(At0(-2050, 170, -10), 90, 1.55f, 0.5f);
            o.Tick = dt =>
            {
                GunsTick(0.05f, dt); if (o.T > 1 && o.T - dt <= 1) Hud.Say("Three smokes down the valley. Let go just before each one, and don't fly straight in between.", Hud.Mint, 6); if (o.T > 13 && o.Tries == 0) { o.Tries = 1; if (what == 1) { var s = j.Stops[2]; if (!s.Done) { Hud.Say("\"Don't drop on the green! That's not our smoke! We're by the river!\"", Hud.Coral, 5); s.At = At0(R(430, 640), 0, -118); o.Things.Add(Signal(s.At, Color.white)); } } else if (what == 2) Hud.Say("\"We can hear you! Everybody can hear you! Keep coming!\"", Hud.Mint, 4); }
            };
            o.Drop = () =>
            {
                if (Time.time < o.Next) return; o.Next = Time.time + 2; var s = j.Next; if (s == null) return; s.Done = true; var f = flyer; float fall = f.Pos.y / 9; var land = f.Pos + f.Velocity * 1.4f + AirWind() * Mathf.Min(6, fall); land.y = 0; float miss = Flat(land - s.At).magnitude; o.Good += miss < 45 ? 3 : miss < 95 ? 2 : miss < 170 ? 1 : 0; AirSounds.Under("hatch", 0.7f); for (int i = 0; i < 3; i++) StartCoroutine(Crate(o, land + V3((i - 1) * 16, 0, (i - 1) * 7), i)); flyer.Gamma += 2.5f; Haptics.Hit(0.5f);
                Hud.Say(miss < 45 ? "Right on the smoke. They're running for it." : miss < 95 ? "Close. They'll get it after dark." : miss < 170 ? "That's a long way to crawl for water." : "That one went to the other side. They say thanks.", miss < 95 ? Hud.Mint : Hud.Gold, 3.4f); if (j.Next == null) Then(4, () => { if (odd == o && !flyCrashed) OddHome("Out over the ridge, and nobody's shooting. Maple's ahead. Count the holes when you're down."); });
            };
            o.Pay = () => 9000 + o.Good * 3200; o.End = () => o.Good >= 7 ? "Forty people drank tonight. One of them sent you a bottle cap. It's on a string." : o.Good >= 3 ? "They got enough of it to walk out. Thirty-eight of them." : "They walked out without it, in the end. It took three more days."; return true;
        }

        GameObject Signal(Vector3 at, Color c) { var g = new GameObject("Smoke"); g.transform.position = at; var ps = Cloud("Signal", Vector3.up, g.transform, false, 70); var m = ps.main; m.loop = true; m.prewarm = true; m.startLifetime = new ParticleSystem.MinMaxCurve(5, 8); m.startSpeed = new ParticleSystem.MinMaxCurve(3, 6); m.startSize = new ParticleSystem.MinMaxCurve(6, 11); m.startColor = new Color(c.r, c.g, c.b, 0.85f); var e = ps.emission; e.rateOverTime = 9; var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 9; s.radius = 1.5f; s.rotation = new Vector3(-90, 0, 0); var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = 2.5f; v.y = 0; v.z = 0; FadePuff(ps, 0.5f, 2.2f, new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (0f, 0f), (0.9f, 0.1f), (0f, 1f) }); ps.Play(); return g; }

        /// A pallet out of the back, a canopy, and down.
        System.Collections.IEnumerator Crate(Odd o, Vector3 land, int i)
        {
            yield return new WaitForSeconds(i * 0.35f); if (fieldPlane == null || odd != o) yield break; MakeCanopy(); var g = new GameObject("Crate").transform; o.Things.Add(g.gameObject); g.position = fieldPlane.TransformPoint(new Vector3(0, 1, -flySky.Air.S.NoseD * 0.8f)); var k = new Kit(); var wood = Shapes.Mat(Shapes.Hex("#9A7B4F"), 0.1f); var net = Shapes.Mat(Shapes.Hex("#3E4634"), 0.1f); k.Box(wood, V3(0, 0.1f, 0), V3(1.6f, 0.2f, 1.6f)); k.Box(net, V3(0, 0.95f, 0), V3(1.4f, 1.5f, 1.4f)); foreach (int e in new[] { -1, 1 }) { k.Box(wood, V3(e * 0.4f, 0.95f, 0), V3(0.08f, 1.54f, 1.44f)); k.Box(wood, V3(0, 0.95f, e * 0.4f), V3(1.44f, 1.54f, 0.08f)); } k.Build(g, "Pallet");
            var wing = new GameObject("Parachute").transform; wing.SetParent(g, false); wing.localPosition = Vector3.up * 0.6f; wing.gameObject.AddComponent<MeshFilter>().sharedMesh = canopy; wing.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Shapes.Mat(Shapes.Hex("#C9BE9C"), 0.2f); wing.localScale = Vector3.one * 0.1f; var v = flyer != null ? flyer.Velocity * 0.7f : Vector3.zero; float t = 0;
            while (g != null && g.position.y > land.y) { float dt = Time.deltaTime; t += dt; if (t > 0.5f) wing.localScale = Vector3.one * Mathf.MoveTowards(wing.localScale.x, 1.25f, dt * 2.2f); float left = Mathf.Max(0.4f, (g.position.y - land.y) / 9); var go = Flat(land - g.position) / left; v = Vector3.Lerp(v, new Vector3(go.x, t < 0.5f ? -14 : -9, go.z), 1 - Mathf.Exp(-dt * 1.6f)); g.position += v * dt; g.rotation = Quaternion.Euler(Mathf.Sin(t * 1.8f) * 9, t * 14, Mathf.Sin(t * 1.4f) * 9); yield return null; } if (g != null) { g.position = land; g.rotation = Quaternion.Euler(0, i * 50, 0); wing.gameObject.SetActive(false); }
        }

        bool OddWounded(Odd o, FlyJob j)
        {
            var m = Strips()[1]; if (!Lend(AirSpec.Caravan, OddOlive, m.A, 0)) return false; var r = new System.Random(o.Truth); WarValley(o, r, 0.8f); var dirt = new Strip { Name = "The strip", Icon = "stethoscope", A = At0(-330, 0, 0), B = At0(330, 0, 0), Half = 13, In = 45 }; Pic(j, "The strip", "stethoscope", At0(0, 0, 0), 0, 0, 0); Fling(At0(-1900, 150, 20), 90, 1.8f, 0.5f); int stage = 0, all = 4 + o.Truth % 3, on = 0; float still = 0, next = 0; bool more = o.Truth % 4 == 0; var men = new List<Avatar>(); for (int i = 0; i < all; i++) men.Add(OddFolk(o, At0(-20 + i * 2.6f, 0, 19 + i % 2 * 1.6f), 180, 11 + i * 23 + o.Truth, "idle")); o.Things.Add(Signal(At0(40, 0, 24), Shapes.Hex("#3FB36B")));
            o.Tick = dt =>
            {
                var f = flyer; GunsTick(stage == 1 ? 0.03f : 0.045f, dt); if (o.T > 1 && o.T - dt <= 1) Hud.Say("Green smoke by the strip. Six soldiers behind you, and they've stopped joking.", Hud.Mint, 5);
                if (stage == 0 && f.OnGround && f.V < 0.7f && dirt.Over(f.Pos, 40)) { still += dt; if (still > 0.5f) { stage = 1; next = Time.time + 1.6f; AirSounds.Under("door", 0.8f); Hud.Say("Your six are out. Here come the stretchers. Hold the throttle back until you've got them. Or don't.", Hud.Gold, 5); } }
                else if (stage == 1)
                {
                    foreach (var a in men) if (a != null) { var to = Flat(fieldPlane.TransformPoint(new Vector3(-2.2f, 0, -2.5f)) - a.transform.position); if (to.magnitude > 1.2f) { a.transform.position += to.normalized * dt * 2.6f; a.transform.rotation = Quaternion.LookRotation(to); if (Time.time > next - 1.5f) a.Play("run", false, true); } }
                    if (Time.time > next && men.Count > 0 && f.V < 0.7f) { next = Time.time + 2.4f; var a = men[0]; men.RemoveAt(0); if (a != null) Destroy(a.gameObject); on++; Sfx("footstep_carpet_00" + on % 5, 0.5f); Hud.Say(men.Count > 0 ? on + " aboard. " + men.Count + " to go." : "That's everybody. GO!", men.Count > 0 ? Hud.Gold : Hud.Mint, 2.2f); if (men.Count == 0 && more) { more = false; next = Time.time + 6; Then(1.5f, () => { if (stage != 1 || odd != o) return; Hud.Say("\"Wait! There's one more. He's coming. He's coming, just wait!\"", Hud.Coral, 4); men.Add(OddFolk(o, At0(-70, 0, 60), 180, 77, "run")); }); } }
                    if (f.V > 9 || men.Count == 0 && !more && Time.time > next + 1) { stage = 2; j.Stops[0].Done = true; o.Good = on; if (men.Count > 0) Hud.Say("You left " + men.Count + " of them on the strip.", Hud.Coral, 4); }
                }
                else if (stage == 2 && !f.OnGround && f.Pos.y > 150) { stage = 3; OddHome(on + " in the back, and somebody's singing. Maple's ahead."); }
            };
            o.Pay = () => 6000 + o.Good * 3000; o.End = () => o.Good >= all ? "Every one of them's going to walk again. One of them's already trying to." : o.Good > 0 ? o.Good + " came home. You'll think about the others." : "Your six are down there. Nobody came back with you."; return true;
        }

        // ---------- The tanker ----------

        bool OddTanker(Odd o, FlyJob j)
        {
            var m = Strips()[1]; if (!Lend(AirSpec.Hercules, OddOlive, m.A, 0)) return false; o.Away = true; SkyOn(true, SkyAt.y); Fling(SkyAt, 90, 1.6f, 0.62f); int what = o.Truth % 3; var jets = Fighters(o, 3); for (int i = 0; i < 3; i++) { Pic(j, "Jet " + (i + 1), "fuel-pump", SkyAt, 0, 0, 0); jets[i].position = SkyAt + V3(-160 - i * 40, 12 + i * 5, 60 + i * 26); } int now = 0; float full = 0, near = 0, gust = 6; o.Meter = "fuel-pump"; o.All = 1; o.Left = 0; bool told = false; var hose = new GameObject("Hose").AddComponent<LineRenderer>(); hose.transform.SetParent(transform, false); hose.positionCount = 9; hose.startWidth = hose.endWidth = 0.14f; hose.sharedMaterial = Shapes.Mat(Shapes.Hex("#1C1E22"), 0.3f); o.Things.Add(hose.gameObject); float level = SkyAt.y;
            o.Tick = dt =>
            {
                var f = flyer; if (o.T > 1 && o.T - dt <= 1) Hud.Say("Hold her level and straight. They'll come to you. The hose is eighty feet long and so is their temper.", Hud.Mint, 6);
                // The clouds under you repeat, so when you've flown past one stretch of them you're set back over it.
                if (f.Pos.x > SkyAt.x + SkyLong / 2) { var by = Vector3.left * SkyLong; f.Pos += by; flyCam += by; foreach (var t in jets) if (t != null) t.position += by; } if (f.Pos.y < SkyAt.y - 170 || Mathf.Abs(f.Pos.z - SkyAt.z) > 1700) { oddWind = Vector3.zero; var back = V3(f.Pos.x, SkyAt.y, SkyAt.z); var by = back - f.Pos; f.Pos = back; f.Gamma = 0; flyCam += by; Hud.Say("Your co-pilot took her for a second. \"I've got her. You've got her.\"", Hud.Gold, 3); }
                if ((gust -= dt) < 0) { gust = UnityEngine.Random.Range(2.5f, 7); oddWind = UnityEngine.Random.insideUnitSphere * (what == 0 ? 7 : 4); f.Bank += UnityEngine.Random.Range(-1f, 1f) * (what == 0 ? 13 : 8); flyShake = Mathf.Max(flyShake, 0.35f); } bool steady = Mathf.Abs(f.Bank) < 11 && Mathf.Abs(f.Climb) < 5;
                for (int i = 0; i < jets.Count; i++) { if (jets[i] == null) continue; if (i == now) { near = Mathf.MoveTowards(near, steady ? 1 : 0.55f, dt * (steady ? 0.2f : 0.9f)); HoldAt(jets[i], Vector3.Lerp(V3(34, 9, -62), V3(9.4f, -1.4f, -31), Mathf.SmoothStep(0, 1, near)), dt, 3, i * 7); } else if (i < now) { jets[i].position += (Quaternion.Euler(-24, 118, -50) * Vector3.forward * 210 + f.Velocity * 0.2f) * dt; jets[i].rotation = Quaternion.Slerp(jets[i].rotation, Quaternion.Euler(-24, 118, -62), dt * 2); if ((jets[i].position - f.Pos).magnitude > 1500) On(jets[i].gameObject, false); } else HoldAt(jets[i], V3(46 + (i - now) * 22, 7, -46 - i * 9), dt, 2, i * 7); }
                bool on = now < 3 && near > 0.93f && steady; var q = fieldPlane; var a = q.TransformPoint(new Vector3(9.4f, 3.6f, -4)); var b = near > 0.6f && now < 3 ? Vector3.Lerp(q.TransformPoint(new Vector3(9.4f, -1, -24)), jets[now].TransformPoint(new Vector3(0.6f, 0.5f, 4.5f)), Mathf.InverseLerp(0.6f, 0.93f, near)) : q.TransformPoint(new Vector3(9.4f + Mathf.Sin(o.T * 2) * 0.4f, -1, -24)); for (int i = 0; i < 9; i++) { float u = i / 8f; hose.SetPosition(i, Vector3.Lerp(a, b, u) + Vector3.down * Mathf.Sin(u * Mathf.PI) * 1.6f); }
                if (now >= 3) return; if (on) { full += dt / (what == 1 && now == 1 ? 15 : 10); if (full * 100 % 25 < dt * 10) Haptics.Hit(0.08f); } else if (near < 0.8f && full > 0.02f && !told) { told = true; o.Tries++; Hud.Say(Pick("\"Whoa! Lost the basket. Hold still!\"", "The hose whipped off his nose. \"You trying to paint me?\""), Hud.Coral, 3); } if (on) told = false; o.Left = Mathf.Clamp01(full); level = f.Pos.y;
                if (full < 1) return; full = 0; near = 0; j.Stops[now].Done = true; now++; o.Good++; Sfx("ui_confirmation_002", 0.5f); PlayClip(AirSounds.Clip("takeoff_far"), 0.5f); if (now < 3) Hud.Say(now == 1 && what == 1 ? "\"Two's leaking as fast as you fill him. Keep it coming, keep it coming.\"" : now == 1 && what == 2 ? "\"Two here. I'm at zero. It says zero. Ma'am, sir, whoever you are, please don't sneeze.\"" : Pick("\"Full. I owe you a steak.\"", "\"That's the good stuff.\" And he's gone."), Hud.Mint, 4); else { Hud.Say("\"All three full. Go home, tanker. Drinks are on us forever.\"", Hud.Mint, 4); Then(4.5f, () => { if (odd == o && !flyCrashed) OddHome("Down through the clouds, a lot lighter. Maple's ahead."); }); }
            };
            o.Pay = () => 22000 - Mathf.Min(8, o.Tries) * 1000; o.End = () => o.Tries == 0 ? "They went back to the ship and painted a little tanker on all three jets. It's got your plane's number on it." : "Three jets on a deck that would've been three jets in the water."; return true;
        }
    }
}
