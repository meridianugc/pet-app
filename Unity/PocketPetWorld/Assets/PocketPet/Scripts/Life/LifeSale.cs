using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The last act of the suit story, on the way to the sale. 29: listening for it from three rooftops in a thunderstorm. 30: six gray
    /// suits over Maple City, and nobody in any of them. 31: three buyers in three cars, each with a card that lets them in. 32: the
    /// depot in the dunes, before it's shipped. 33: Daybreak, made out of a piece of every suit there has been.
    public partial class Life
    {
        // ---------- Steps they share ----------

        /// Into anything that gets off the ground and doesn't live in the sea.
        IEnumerator InWings()
        {
            bool Good() => suitOn && !LabBusy && !SuitNow.Heavy && !SuitNow.Swims; if (Good()) yield break; Goal("shield", "Get into a suit that flies");
            while (!Good() && !WingLost) { goalAt = suitOn ? (Vector3?)null : suit != null ? suit.transform.position : Manor.Rotunda; GoalText(suitOn && !LabBusy ? "Not this one. Something that flies" : "Get into a suit that flies"); yield return null; }
        }

        static readonly (string name, string line, string card, string body, int skin, int hair)[] Buyers =
        {
            ("A man with two phones", "I buy fences. They told me these were for fences.", "A card, thick as a coin. It hums.", "Suit_Male", 1, 2),
            ("A woman in gray gloves", "My government will be very cross with you. No, I won't say which.", "The second card. It's warm.", "Suit_Female", 0, 3),
            ("A boy in a very good suit", "My father wanted ten. I only wanted one. To see what it's like, up there.", "Three. They click together, like tiles.", "Suit_Male", 4, 4),
        };

        // ---------- 29. An invitation ----------

        /// Something long and dark, up in the cloud. It's only there while the lightning is.
        Transform ShadowUp(Vector3 at, float yaw)
        {
            var t = new GameObject("Something up there").transform; t.SetParent(WingRoot, false); t.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var dark = Shapes.Glow(new Color(0.012f, 0.015f, 0.024f)); var k = new Kit();
            foreach (int e in new[] { -1, 1 }) { k.Tube(dark, V3(e * 19, 9, -92), V3(e * 19, 9, -58), 3, 22, true, 13); k.Tube(dark, V3(e * 19, 9, -58), V3(e * 19, 9, 58), 13, 22, false); k.Tube(dark, V3(e * 19, 9, 58), V3(e * 19, 9, 94), 13, 22, true, 2); for (int i = 0; i < 4; i++) { float z = -58 + i * 39; k.Tube(dark, V3(e * 28, 4, z), V3(e * 48, 1, z), 1.4f, 10); k.Tube(dark, V3(e * 48, 1, z - 5), V3(e * 48, 1, z + 5), 3, 14); } }
            k.Box(dark, V3(0, -3, -8), V3(30, 9, 128), 0, 0.5f, true, true); k.Box(dark, V3(0, 22, -86), V3(2, 26, 20), 0, 0.5f, true, true); k.Build(t, "Shadow", false, false); t.gameObject.SetActive(false); return t;
        }

        IEnumerator AnInvitation()
        {
            yield return Dark(); yield return WSay(Ines, "I've had the invitation under the lens all day. There's no address. There's a date, and it says: above the weather."); yield return WSay(Me, Recalls("teogone") ? "Teo said to look up when there's thunder." : "Teo says it's above the clouds."); yield return WSay(Ines, "Then it hides in storms. And the card hums, when there's lightning about. I think it's looking for its friends. Get me high, and hold still.");
            yield return InWings(); if (WingLost) yield break; Weather.Want = Weather.Kind.Shower; yield return Outside(); if (WingLost) yield break; Transform shadow = null; float next = 4;
            void Sparks(float dt) { if ((next -= dt) > 0) return; next = UnityEngine.Random.Range(4f, 9); Lightning(Random_(0.4f)); }
            var tops = new[] { (3, "The Kestrel Building's roof"), (4, "The Northgate Tower's roof"), (DrayTower, "Higher. The roof of the Aurora") }; for (int i = 0; i < tops.Length; i++)
            {
                if (Town.HighRises[tops[i].Item1] == null) continue; var roof = Town.OnTower(tops[i].Item1, 25, 14, 9); Goal("night-with-stars", tops[i].Item2); goalAt = roof; while (!WingLost && !(suitOn && suitFly.Now == SuitFlight.Way.Stand && (suitFly.Pos - roof).magnitude < 24)) { Sparks(Time.deltaTime); goalAt = suitOn ? roof : suit != null ? suit.transform.position : roof; yield return null; } if (WingLost) yield break;
                float got = 0; int told = 0; Vector3 stood = suitFly.Pos; Goal("ear", "Hold still. She's listening"); goalAt = null;
                while (!WingLost && got < 1)
                {
                    float dt = Mathf.Min(Time.deltaTime, 0.1f); if (i < 2) Sparks(dt); bool still = suitOn && suitFly.Now == SuitFlight.Way.Stand && suitFly.Speed < 0.6f && (suitFly.Pos - roof).magnitude < 26; got = still ? got + dt / 7 : Mathf.Max(0, got - dt * 0.4f); GoalBar(got, still ? Hud.Mint : Hud.Gold);
                    if (told == 0 && got > 0.25f) { told = 1; Aside(Ines, i == 0 ? "Rain. Rain. A taxi radio. Somebody's baby monitor." : i == 1 ? "There. No, that's a fridge. Wait. Something's counting." : "It's close. It's so close the card is shaking."); }
                    if (told == 1 && got > 0.7f) { told = 2; Aside(Ines, i == 0 ? "One line. It's north and it's up. I need another." : i == 1 ? "Two lines. They cross over the middle of town. One more, on his own roof." : "It isn't next to you. It isn't in front of you. Look up."); } yield return null;
                } GoalBar(-1, default); if (WingLost) yield break; PlayClip(AirSounds.Clip("under_latch"), 0.6f); stood = suitFly.Pos;
                if (i < 2) continue;
                // The third one's right underneath it.
                Goal("eyes", "Look up"); shadow = ShadowUp(stood + V3(-60, 250, 330), 62); float t = 0; for (int f = 0; f < 4; f++) { yield return PitWait(f == 0 ? 0.8f : 1.5f); t = 0; Lightning(f != 1); shadow.position += V3(20, 0, -46); while (t < 0.34f) { t += Time.deltaTime; bool on = t < 0.12f || t > 0.2f; if (shadow.gameObject.activeSelf != on) shadow.gameObject.SetActive(on); goalAt = shadow.position; yield return null; } shadow.gameObject.SetActive(false); }
                goalAt = null;
            }
            yield return WSay(Me, "Ines. There's a ship up there. It's as long as two streets."); yield return WSay(Ines, "In the sky."); yield return WSay(Me, "In the sky. It goes where the thunder goes, so nobody hears it."); yield return WSay(Ines, "Then it's called the Equinox, that's what it was counting. Come down. The card has stopped listening. I think it's started talking."); Weather.Want = null; yield return LandAt("house", "Bring it home", Manor.Court, 16);
        }

        // ---------- 30. Six of them ----------

        IEnumerator SixOfThem()
        {
            yield return Dark(); yield return WSay(Dispatch, "All units. We have, uh. We have people flying over Maple City. Six. Not the one we like."); yield return WSay(Ines, "The card told him where you stood. He's sent the six that were missing from the ship."); yield return InWings(); if (WingLost) yield break; yield return Outside(); if (WingLost) yield break;
            var tower = Town.HighRises[DrayTower]; if (tower == null) yield break; var mid = Town.OnTower(DrayTower, 25, 14, 9) + Vector3.up * 34; yield return FlyTo("cityscape", "Over Maple City", mid, 170); if (WingLost) yield break;
            for (int pair = 0; pair < 3; pair++)
            {
                for (int e = -1; e <= 1; e += 2) { var way = Quaternion.Euler(0, suitYaw + e * 38, 0) * Vector3.forward; var at = suitFly.Pos + way * (110 + pair * 12); at.y = Mathf.Max(at.y + 8, FlyFloor(at) + 26); PutHusk(at, Yaw(-way)); }
                if (pair == 0) { Aside(Me, "They don't say anything. They don't even look at me. They look at where I'll be."); } else if (pair == 1) Aside(Ines, "Two more, from the river. When one lights up, it's coming straight. Hit it just before it hits you."); else { suitHull = Mathf.Min(100, suitHull + 25); Aside(Ines, "Last two. And your number has been on every radio in town for a minute, so do hurry."); }
                yield return HusksDown("crossed-swords", pair == 0 ? "Two of them" : pair == 1 ? "Two more" : "The last two"); if (WingLost) yield break; suitHull = Mathf.Min(100, suitHull + 25); yield return PitWait(1.6f);
            }
            // One of them came down in one piece.
            var g = CityGround(); var down = g != null ? g.Near(g.Den) : OnGround(tower.Stand + Vector3.back * 8); down.y = FlyFloor(down); var shell = Suit.Build(WingRoot, down, 150, HollowKind); shell.Damage = 4; shell.Rest(); shell.transform.rotation = Quaternion.Euler(-84, 150, 0); shell.transform.position = down + Vector3.up * 0.32f; Flames.Burn(down + V3(1.2f, 0.1f, 0.6f), 0.5f, 400, false, WingRoot);
            for (int i = 0; i < 5; i++) { var p = down + Quaternion.Euler(0, 25 + i * 31, 0) * Vector3.forward * (6.5f + i % 2 * 1.4f); if (g == null || g.Open(p)) Turn(Passerby(i, OnGround(p), 0), down); }
            yield return LandAt("busts-in-silhouette", "One of them's lying in the street. Go and see who it is", down, 9); if (WingLost) yield break; Sfx("shop_wrench", 0.7f); yield return PitWait(0.8f); yield return WSay(Me, "I've got the helmet off."); yield return WSay(Ines, "And?"); yield return WSay(Me, "It's empty. There's a motor where the neck goes. And a tag: number four of a hundred and one."); yield return WSay(Ines, "Ninety-four to go, then. He isn't selling suits. He's selling an army that doesn't eat.");
        }

        // ---------- 31. The buyers ----------

        IEnumerator TheBuyers()
        {
            yield return Dark(); yield return WSay(Ines, "The ship only opens for a card, and yours only listens. Three buyers are in town. Three cards make a key, that's how he makes sure they all turn up."); yield return WSay(Me, "Where are they?"); yield return WSay(Ines, "In three long black cars, all going to the port. There's a plane on the water. Nobody gets hurt, please. They're only rich.");
            yield return InWings(); if (WingLost) yield break; yield return Outside(); if (WingLost) yield break; EnsureRoadGraph(); var from = new[] { 1, 3, 4 };
            for (int i = 0; i < 3; i++)
            {
                var tower = Town.HighRises[from[i]]; if (tower == null) continue; var route = RoadRoute(tower.Stand, PortGate); var start = route.Count > 0 ? route[0] : tower.Stand; var car = StoryCar(i == 1 ? "bl-van" : "bl-sedan", i == 1 ? "#23262C" : "#0E1014", start, 90); nightCars.Add(car); var drive = DriveTo(car, PortGate, 13 + i * 2.5f, i == 2); wheels.Remove(drive); drive.Go = false; bool held = false, escort = false; float grip = 0;
                var thing = new AirThing { Away = p => car == null ? 99 : (p - car.transform.position - Vector3.up * 0.8f).magnitude - 1.8f, At = () => car != null ? car.transform.position + Vector3.up : Vector3.down * 999 }; thing.Hurt = (p, much, by) => { held = true; Bullets.Burst(p, Vector3.up, Vector3.down, Bullets.Kind.Metal, 2); Sfx("metal_hit", 0.8f); }; thing.Daze = s => held = true; airThings.Add(thing);
                Goal("automobile", i == 0 ? "The first car, under the Vantage" : i == 1 ? "The second one's a van, by the Kestrel" : "The last car. It knows you're coming"); if (i == 2) Aside(Ines, "He's heard. He's got two gray ones flying over him. Mind them first.");
                while (!WingLost && !held)
                {
                    float dt = Mathf.Min(Time.deltaTime, 0.1f); if (car == null) break; WheelTick(drive, dt); var at = car.transform.position; float far = suitOn ? (suitFly.Pos - at).magnitude : 999; goalAt = suitOn ? at + Vector3.up * 2.4f : suit != null ? suit.transform.position : at;
                    if (!drive.Go && far < 170) { drive.Go = true; Goal("automobile", "Stop it. Land in front, or get a hand on the roof"); if (i == 2 && !escort) { escort = true; for (int e = -1; e <= 1; e += 2) { var p = at + car.transform.right * e * 13 + Vector3.up * 22; p.y = Mathf.Max(p.y, FlyFloor(p) + 9); PutHusk(p, car.transform.eulerAngles.y); } } }
                    // In front of it on your own two feet, and nobody drives into that.
                    var ahead = suitOn ? suitFly.Pos - at : Vector3.one * 99; bool stands = suitOn && suitFly.Now == SuitFlight.Way.Stand && Flat(ahead).magnitude < 15 && Vector3.Dot(Flat(ahead).normalized, car.transform.forward) > 0.72f, roof = suitOn && far < 4.4f && suitFly.Now != SuitFlight.Way.Cruise;
                    if ((stands || roof) && drive.Go) { grip += dt; flyShake = Mathf.Max(flyShake, roof ? 0.15f : 0); if (grip > (stands ? 0.35f : 0.9f)) held = true; } else grip = 0;
                    if (drive.There) { wingLost = "That one's on the plane, and it took its card along. Again, from the first car."; break; } yield return null;
                }
                airThings.Remove(thing); if (WingLost || car == null) yield break; drive.Go = false; PlayClip(CarSound.Any("skid"), 0.8f); for (float t = 0; t < 2.2f; t += Time.deltaTime) { WheelTick(drive, Mathf.Min(Time.deltaTime, 0.1f)); yield return null; } if (husks.Count > 0) { yield return HusksDown("crossed-swords", "And the two over it"); if (WingLost) yield break; }
                var b = Buyers[i]; var out_ = car.transform.position + car.transform.right * 2.3f; if (OpenSpot(out_, 0, 7, 0.6f, out var clear)) out_ = clear; var who = Avatar.Spawn(WingRoot, b.body, b.skin, b.hair, 1, 1, b.name); who.transform.position = OnGround(out_); who.Play("idle", true, true); Sfx("car_door", 0.7f);
                yield return LandAt("speech-balloon", "Ask for the card", who.transform.position, 8); if (WingLost) yield break; Turn(who, suitFly.Pos); var says = new Who { Id = "buyer" + i, Name = b.name, Model = b.body, Color = "#C9B27C", Voice = i == 1 ? 1 : 2, Pitch = i == 2 ? 1.12f : 0.94f, Rate = 1.02f }; yield return Tell(says, b.line, who, false); PlayClip(AirSounds.Clip("under_latch"), 0.6f); Hud.Say(b.card, Hud.Gold, 3.2f); yield return PitWait(1.4f);
            }
            yield return WSay(Me, "Three cards. They fit together. There's a light in the middle now, going round."); yield return WSay(Ines, "That's the Equinox, turning in its sleep. Friday, says the light. We've three days. And I know what he's selling, so I know what I want to break first.");
        }

        // ---------- 32. The depot ----------

        class Rack { public Transform T; public float Hp = 150; public bool Out; public SuitMark Mark; public AirThing Thing; public Vector3 At; }
        readonly List<Rack> racks = new List<Rack>(); static Material rackGlow;

        /// Crates with a suit's shape cut in the lid, on a steel frame, and the cells that go in them in a row on top.
        Rack PutRack(Vector3 at, float yaw)
        {
            var r = new Rack { At = at }; r.T = new GameObject("Suits, packed").transform; r.T.SetParent(WingRoot, false); r.T.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); rackGlow ??= Shapes.Glow(new Color(0.7f, 2.2f, 4)); Material wood = PocketPet.Surf.Get("planks", "#A8895F"), steel = Shapes.Mat(Shapes.Hex("#5B636C"), 0.6f), copper = Shapes.Mat(Shapes.Hex("#B07A4E"), 0.6f), gray = Shapes.Mat(Shapes.Hex("#8A9098"), 0.45f), foam = Shapes.Mat(Shapes.Hex("#1B1D21"), 0.1f), glass = Shapes.Mat(Shapes.Hex("#2B3B46"), 0.9f); var k = new Kit { Chart = true };
            foreach (float x in new[] { -3.3f, 0, 3.3f }) foreach (float z in new[] { -0.75f, 0.75f }) { k.Tube(steel, V3(x, 0, z), V3(x, 3.5f, z), 0.06f, 8); k.Cyl(steel, V3(x, 0, z), 0.16f, 0.03f, 10); } foreach (float y in new[] { 0.14f, 2.55f, 3.5f }) foreach (float z in new[] { -0.75f, 0.75f }) k.Tube(steel, V3(-3.4f, y, z), V3(3.4f, y, z), 0.05f, 8); foreach (int e in new[] { -1, 1 }) k.Tube(steel, V3(e * 3.3f, 0.2f, -0.75f), V3(e * 3.3f, 3.4f, 0.75f), 0.035f, 6);
            for (int i = 0; i < 6; i++)
            {
                float x = -2.75f + i * 1.1f; k.Box(wood, V3(x, 1.33f, -0.06f), V3(0.98f, 2.3f, 1.2f), 0, 0.5f, true, true); k.Box(foam, V3(x, 1.33f, 0.545f), V3(0.8f, 2.1f, 0.02f), 0, 0.5f, true, true); foreach (float y in new[] { 0.5f, 2.15f }) k.Box(copper, V3(x, y, -0.05f), V3(1.0f, 0.06f, 1.24f), 0, 0.5f, true, true);
                // What's in it: a head, a chest, two arms and two legs, lying in black foam.
                k.Tube(gray, V3(x, 2.02f, 0.56f), V3(x, 2.24f, 0.56f), 0.12f, 14); k.Box(glass, V3(x, 2.14f, 0.67f), V3(0.16f, 0.06f, 0.05f), 0, 0.5f, true, true); k.Tube(gray, V3(x, 1.42f, 0.55f), V3(x, 1.94f, 0.55f), 0.15f, 12, true, 0.23f); foreach (int e in new[] { -1, 1 }) { k.Tube(gray, V3(x + e * 0.29f, 1.85f, 0.56f), V3(x + e * 0.31f, 1.2f, 0.56f), 0.075f, 9, true, 0.06f); k.Tube(gray, V3(x + e * 0.11f, 1.35f, 0.56f), V3(x + e * 0.13f, 0.38f, 0.56f), 0.1f, 9, true, 0.075f); }
                k.Tube(glass, V3(x, 2.62f, 0), V3(x, 3.18f, 0), 0.24f, 16); k.Tube(rackGlow, V3(x, 2.72f, 0), V3(x, 3.08f, 0), 0.25f, 16, false); foreach (float y in new[] { 2.6f, 3.14f }) k.Tube(copper, V3(x, y, 0), V3(x, y + 0.08f, 0), 0.28f, 16);
            }
            k.Build(r.T, "Crates", true, true); r.Mark = new SuitMark { Where = () => r.At + Vector3.up * 2.4f, Size = 3 }; r.Mark.Hit = p => { Flames.Blast(p, 0.9f, -60); HurtRack(r, p, 60); }; suitGoals.Add(r.Mark); r.Thing = new AirThing { Away = p => { var q = Quaternion.Inverse(r.T.rotation) * (p - r.At); return new Vector3(Mathf.Max(0, Mathf.Abs(q.x) - 3.4f), Mathf.Max(0, Mathf.Abs(q.y - 1.7f) - 1.8f), Mathf.Max(0, Mathf.Abs(q.z) - 0.8f)).magnitude; }, Hurt = (p, much, by) => HurtRack(r, p, much), Daze = s => HurtRack(r, r.At + Vector3.up * 2, s * 30), At = () => r.At + Vector3.up * 2 }; airThings.Add(r.Thing); racks.Add(r); return r;
        }
        void HurtRack(Rack r, Vector3 at, float much)
        {
            if (r.Out) return; r.Hp -= much; Bullets.Burst(at, Vector3.up, Vector3.down, Bullets.Kind.Metal, 2); if (r.Hp > 0) { Sfx("metal_hit", 0.6f); return; } r.Out = true; RackOff(r); PitBlast(r.At + Vector3.up * 1.6f, 8, 120, 2, 0); Flames.Burn(r.At + Vector3.up * 0.6f, 1.8f, 600, true, WingRoot); burnt ??= Shapes.Mat(Shapes.Hex("#17140F"), 0.08f); foreach (var q in r.T.GetComponentsInChildren<Renderer>()) { var l = q.sharedMaterials; for (int i = 0; i < l.Length; i++) l[i] = burnt; q.sharedMaterials = l; } r.T.localScale = V3(1, 0.62f, 1); r.T.rotation *= Quaternion.Euler(0, 0, 4); Haptics.Hit(1);
        }
        void RackOff(Rack r) { r.Mark.Alive = false; suitGoals.Remove(r.Mark); r.Thing.On = false; airThings.Remove(r.Thing); }
        void RacksAway() { foreach (var r in racks) RackOff(r); racks.Clear(); }

        IEnumerator TheDepot()
        {
            yield return InWings(); if (WingLost) yield break; yield return WSay(Ines, "The light on the cards says where everything's coming from. It's the dunes again. Under a net, behind the big one. Five racks, six crates to a rack."); yield return WSay(Me, "Thirty suits."); yield return WSay(Ines, "Thirty suits that never get on the ship. Leave me one crate. I want what's in it."); yield return Outside(); if (WingLost) yield break; houndGone = Time.time;
            var a = Dunes.Area; var mid = new Vector3(a.xMin + 128, 0, a.yMin + 150); Vector3 best = mid; float least = 1e9f; for (float x = 60; x < a.width - 60; x += 8) for (float z = 60; z < a.height - 60; z += 8) { float hi = -99, lo = 99; for (int i = 0; i < 9; i++) { float h = Dunes.H(a.xMin + x + (i % 3 - 1) * 14, a.yMin + z + (i / 3 - 1) * 14); hi = Mathf.Max(hi, h); lo = Mathf.Min(lo, h); } float s = hi - lo + (new Vector3(a.xMin + x, 0, a.yMin + z) - mid).magnitude * 0.01f; if (s < least) { least = s; best = new Vector3(a.xMin + x, 0, a.yMin + z); } }
            Vector3 Sand(float x, float z) { var p = best + V3(x, 0, z); p.y = Dunes.H(p.x, p.z); return p; } for (int i = 0; i < 5; i++) { float w = -60 + i * 30; var p = Sand(Mathf.Sin(w * Mathf.Deg2Rad) * 15, Mathf.Cos(w * Mathf.Deg2Rad) * 15 - 5); PutRack(p, w + 180); }
            // A net over it on poles, the color of the sand.
            { var k = new Kit(); var net = PocketPet.Surf.Get("cotton", "#B99C6E"); var pole = Shapes.Mat(Shapes.Hex("#5B636C"), 0.5f); for (int i = 0; i < 6; i++) { float w = i * 60 * Mathf.Deg2Rad; var foot = Sand(Mathf.Sin(w) * 21, Mathf.Cos(w) * 21); k.Tube(pole, foot, foot + Vector3.up * 5.6f, 0.07f, 8); k.Tube(pole, foot + Vector3.up * 5.6f, foot + V3(Mathf.Sin(w), 0, Mathf.Cos(w)) * 4, 0.02f, 5); } for (int i = 0; i < 6; i += 2) { Vector3 P(int j, float r, float y) { float w = j * 60 * Mathf.Deg2Rad; var f = Sand(Mathf.Sin(w) * r, Mathf.Cos(w) * r); f.y = best.y + Dunes.H(best.x, best.z) + y; return f; } k.Quad(net, P(i, 21, 5.7f), P(i + 1, 21, 5.7f), P(i + 1, 9, 6.6f), P(i, 9, 6.6f), Vector2.zero, new Vector2(6, 0), new Vector2(5, 4), new Vector2(1, 4)); k.Quad(net, P(i, 9, 6.58f), P(i + 1, 9, 6.58f), P(i + 1, 21, 5.68f), P(i, 21, 5.68f), new Vector2(1, 4), new Vector2(5, 4), new Vector2(6, 0), Vector2.zero); } k.Build(WingRoot, "Net", true, false); }
            yield return FlyTo("desert", "The dunes, behind the big one", Sand(0, 0) + Vector3.up * 12, 130); if (WingLost) yield break;
            for (int e = -1; e <= 1; e += 2) { var t = Truck(Sand(e * 40, -34), Yaw(best - Sand(e * 40, -34)), null, 0); t.Empty = t.Hunts = true; t.Clock = 3 + e; t.Side = e; oldWrecks.Remove(t.H); PutHusk(Sand(e * 22, 26) + Vector3.up * 24, 180, true); }
            Aside(Ines, "Two trucks with nobody in them, and two suits with nobody in them. He really doesn't like people."); Goal("fire", "Burn the racks.  5 left"); int left = 5; float all = 5;
            while (!WingLost && left > 1)
            {
                int now = racks.FindAll(r => !r.Out).Count; if (now != left) { left = now; if (left > 1) Goal("fire", "Burn the racks.  " + (left - 1) + " to go, and one for Ines"); if (left == 3) Aside(Me, "That's twelve."); else if (left == 2) Aside(Ines, "One more. Then leave the last one alone, do you hear me?"); } Rack near = null; float d0 = 1e9f; foreach (var r in racks) if (!r.Out) { float d = suitOn ? (r.At - suitFly.Pos).magnitude : 0; if (d < d0) { d0 = d; near = r; } }
                goalAt = suitOn ? near?.At + Vector3.up * 3 : suit != null ? suit.transform.position : (Vector3?)null; GoalBar((left - 1) / (all - 1), Hud.Coral); yield return null;
            } GoalBar(-1, default); if (WingLost) yield break; if (HusksUp > 0) { yield return HusksDown("crossed-swords", "And the ones guarding it"); if (WingLost) yield break; }
            var last = racks.Find(r => !r.Out); if (last != null) { RackOff(last); yield return LandAt("package", "The last rack. Take a crate", last.At + last.T.forward * 4, 9); if (WingLost) yield break; yield return PitWait(0.6f); Sfx("shop_wrench", 0.8f); PlayClip(AirSounds.Clip("under_latch"), 0.8f); }
            yield return WSay(Me, "It's got our hinge in it. The shoulder one."); yield return WSay(Ines, "My hinge. In his box. Bring it here. I'm going to put it back where it belongs."); suitHull = Mathf.Min(100, suitHull + 30);
        }

        // ---------- 33. Daybreak ----------

        IEnumerator TheDaybreak()
        {
            bool boy = Recalls("teohome") || Recalls("teodone"); if (!Save.suits.built.Contains(7))
            {
                yield return ToInes(); yield return WSay(Ines, "I've stopped drawing new ones. Everything we need is standing round this room in glass."); yield return WSay(Me, "You want to take them apart."); yield return WSay(Ines, "I want to ask each of them for one thing.");
                foreach (var (which, icon, text, word, line) in new[] { (0, "gear", "The Mule. Take the bolt you cut in the mine", "Turn", "You made that with a file and a bucket. It goes over the heart."), (1, "high-voltage", "The Saltfire. Take its cell", "Lift", "Salt from down there. It's never once gone out."), (2, "airplane-departure", "Sunchaser. Take the long nozzles", "Undo", "For when you have to be somewhere else, very quickly."), (3, "crescent-moon", "Blackout. Take the felt", "Peel", "So the wind doesn't tell on you."), (4, "snowflake", "Frostline. Take the vents", "Undo", "This is the clever bit. It won't let the heat out. It'll save it up.") })
                {
                    if (!Save.suits.built.Contains(which) && which > 1) continue; var c = LabCase(which, out float face); var front = Quaternion.Euler(0, face, 0) * Vector3.forward; var stand = LabFront(c, front); yield return PitWork(icon, text, stand, 2.6f, which == 3 ? "grab" : "wrench", word, 4, n => { Sfx("shop_wrench", 0.5f); Haptics.Hit(0.2f); }); yield return WSay(Ines, line);
                }
                Vector3 bench = LabNear(Manor.At(3.5f, -95.6f, Lab.Deck)), hot = Manor.At(3.5f, -97.4f, Lab.Deck + 1.05f); if (boy) { yield return WSay(Teo, Recalls("teohome") ? "Can I do the shoulders? I know what's wrong with them. I put it there." : "You're doing the shoulders wrong. Move."); yield return WSay(Ines, "Slow hands."); yield return WSay(Teo, "Slow hands. I know."); }
                yield return PitWork("wrench", "Put it together", bench, 2.4f, "drill", "Bolt", 10, n => { LabSparks(hot); Haptics.Hit(0.2f); }); yield return PitWork("high-voltage", "Seat the cell behind the old bolt", bench, 2.4f, "drop", "Pour", 6, n => { AirSounds.Under("hiss", 0.5f); LabSparks(hot); }); yield return PitWork("sparkles", "Lay the copper round the nozzles", bench, 2.4f, "grab", "Lay", 8, n => { Sfx("impactPlate_light_000", 0.35f); LabSparks(hot); });
                yield return WSay(Me, "What does it do?"); yield return WSay(Ines, "Every suit you've had wanted to get rid of its heat. This one keeps it. And when you can't stand it any more, it lets go. All of it, at once, in every direction."); yield return WSay(Me, "What's it called?"); yield return WSay(Ines, "It's ten to six in the morning, and I haven't slept. It's called Daybreak."); SuitBuilt(7); yield return PitWait(1.5f);
            }
            if (Save.minute < 5 * 60 + 20 || Save.minute > 7 * 60 + 30) { bool there = false; Through(() => { Save.minute = 5 * 60 + 50; there = true; }); for (float t = 0; !there && t < 6; t += Time.unscaledDeltaTime) yield return null; if (!there) Save.minute = 5 * 60 + 50; yield return PitWait(1.4f); }
            yield return Suited(7); if (WingLost) yield break; yield return Outside(); if (WingLost) yield break; Goal("sun", "Fly it hard. The heat fills it up"); goalAt = null; float fill = 0; while (!WingLost && fill < 1) { fill = suitOn ? Mathf.Max(fill, suitFly.Heat / 0.4f) : fill; GoalBar(fill, Hud.Gold); goalAt = suitOn ? (Vector3?)null : suit?.transform.position; yield return null; } GoalBar(-1, default); if (WingLost) yield break;
            int had = dawns; Goal("sun", "Now tap the sun"); while (!WingLost && dawns == had) yield return null; if (WingLost) yield break; yield return PitWait(0.8f); Aside(Me, "Every window on the coast just lit up."); yield return PitWait(2.6f); Aside(Ines, "And two gray ones have seen it. Good. Let them come close, then let go. It puts them to sleep. After that, use your hands.");
            for (int e = -1; e <= 1; e += 2) { var way = Quaternion.Euler(0, suitYaw + e * 30, 0) * Vector3.forward; var p = suitFly.Pos + way * 120; p.y = Mathf.Max(p.y + 10, FlyFloor(p) + 30); PutHusk(p, Yaw(-way)); } yield return HusksDown("crossed-swords", "Let them come close. Then the sun"); if (WingLost) yield break;
            suitHull = 100; yield return WSay(Ines, "That's it, then. That's the one."); if (boy) yield return WSay(Teo, "It's better than mine."); yield return WSay(Me, "When's the storm?"); yield return WSay(Ines, "Friday. Tonight, you'd call it. Come in and eat something first."); yield return LandAt("house", "Home", Manor.Court, 16);
        }
    }
}
