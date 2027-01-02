using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The end of the suit story, on the airship. 34: up through the storm, four guns to break, and down on the deck. 35: the sale, with
    /// everybody who came to buy sitting in rows, and lot one hundred and one. 36: the port engines are out, the city is underneath, and
    /// it's nearly morning. What you do with the suits after that is up to you, and it's kept.
    public partial class Life
    {
        Vector3 OnShip(float x, float y, float z) => mine.ShipO + new Vector3(x, y, z);

        /// Onto the airship in Daybreak, or on it already. air: still flying, and that fast.
        IEnumerator ToShip(Vector3 at, float yaw, Vector3 air)
        {
            if (!OverStorm) yield return BelowBecomes("aloft"); var p = OnShip(at.x, at.y, at.z); SuitUpBelow(p, yaw, 7); Weather.Want = null; if (air != Vector3.zero) { suitFly.Throw(p, air); suitYaw = suitCamYaw = yaw; } PutSale();
        }

        // ---------- The hall ----------

        class Lot { public Suit S; public Vector3 At; public Renderer[] Skin; public bool Gone, Broken; public int I; }
        readonly List<Lot> lots = new List<Lot>(); readonly List<(Avatar a, int seat)> bidders = new List<(Avatar, int)>(); Avatar dray; Renderer[] draySkin; float saleLitAt; bool saleOver; Suit palSuit; Vector3 palAt, palV, palTo; float palYaw; bool palOn;

        /// Eight gray ones in their frames, twelve people on chairs, and the man himself.
        void PutSale()
        {
            if (lots.Count > 0 || !OverStorm) return; saleOver = false;
            for (int i = 0; i < 8; i++) { var at = mine.ShipSpot("stand", i); float yaw = at.x < mine.ShipO.x ? 90 : 270; var s = Suit.Build(mine.transform, at, yaw, HollowKind); s.Rest(); lots.Add(new Lot { S = s, At = at, I = i, Skin = Array.FindAll(s.GetComponentsInChildren<Renderer>(true), r => r is MeshRenderer) }); }
            var k = new Kit { Chart = true }; Material wood = Shapes.Mat(Shapes.Hex("#3A2418"), 0.5f), seat = PocketPet.Surf.Get("leather", "#5A2E2A"), brass = Shapes.Mat(Shapes.Hex("#C09A52"), 0.7f); for (int i = 0; i < 12; i++)
            {
                int row = i / 4; float x = (i % 4 < 2 ? -1 : 1) * (i % 2 == 0 ? 2.5f : 4.2f), z = 29 + row * 3.1f; var c = OnShip(x, 0, z); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(b > 0 ? brass : wood, c + V3(a * 0.24f, 0, b * 0.24f), c + V3(a * 0.24f, b > 0 ? 0.98f : 0.44f, b * 0.27f), 0.022f, 7); k.Box(seat, c + V3(0, 0.46f, 0), V3(0.54f, 0.07f, 0.54f), 0, 0.5f, true, true); k.Box(seat, c + V3(0, 0.82f, 0.27f), V3(0.5f, 0.34f, 0.05f), 0, 0.5f, true, true); if (i == 5) continue;
                var b_ = Buyers[i % 3]; var w = Avatar.Spawn(mine.transform, i % 5 == 3 ? "Suit_Female" : b_.body, (i * 5 + 1) % 6, i * 3 % 7, 1 + i % 3, 1, "A buyer"); w.transform.SetPositionAndRotation(c + V3(0, 0.45f + Sim.SitLift, -0.04f), Quaternion.Euler(0, 180, 0)); w.Freeze("sitdown"); bidders.Add((w, i));
            }
            var chairs = new GameObject("Chairs"); chairs.transform.SetParent(mine.transform, true); k.Build(chairs.transform, "Chairs", true, true); var d = CasimirDray; dray = Avatar.Spawn(mine.transform, d.Model, d.Skin, d.Hair, d.Top, d.Bottom, d.Name); dray.transform.SetPositionAndRotation(mine.ShipSpot("lectern"), Quaternion.Euler(0, 0, 0)); dray.Play("idle", false, true); saleLitAt = 0;
        }
        void SaleAway()
        {
            foreach (var l in lots) if (l.S != null) Destroy(l.S.gameObject); lots.Clear(); foreach (var (a, _) in bidders) if (a != null) Destroy(a.gameObject); bidders.Clear(); if (dray != null) Destroy(dray.gameObject); dray = null; draySkin = null; PalAway(); RacksAway();
        }

        /// Once it's gone wrong they all want to be somewhere else.
        IEnumerator CrowdRuns()
        {
            saleOver = true; foreach (var (a, _) in bidders) if (a != null) { var p = a.transform.position; p.y = mine.ShipO.y; a.transform.position = p + Vector3.back * 0.5f; a.Play("run", false, true); } for (float t = 0; t < 7 && bidders.Count > 0 && mine != null && OverStorm; t += Time.deltaTime)
            {
                foreach (var (a, seat) in bidders) { if (a == null || t < seat * 0.12f) continue; var p = a.transform.position - mine.ShipO; float side = p.x < 0 ? -1 : 1; var to = Mathf.Abs(p.x) < 7.4f && p.z > 27 && t < 2.4f ? new Vector3(side * 7.8f, 0, p.z) : new Vector3(side * 6.4f, 0, 20.5f); var d = Flat(to - p); if (d.magnitude < 0.6f) { a.Play("idle", false, true); continue; } a.transform.SetPositionAndRotation(a.transform.position + d.normalized * 4.4f * Time.deltaTime, Quaternion.Slerp(a.transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 9)); } yield return null;
            }
            foreach (var (a, _) in bidders) if (a != null) a.Play("idle", false, true);
        }

        void SaleTick(float dt)
        {
            PalTick(dt); if (lots.Count == 0) return; foreach (var l in lots) if (l.S != null && !l.Gone) { l.S.Dark = 1; if (!l.S.enabled) continue; l.S.Tick(dt); } if (Time.time < saleLitAt) return; saleLitAt = Time.time + 0.25f; foreach (var l in lots) if (l.S != null && l.Skin != null) LightUp(l.Skin, l.S.transform.position); if (dray != null) { draySkin ??= dray.GetComponentsInChildren<Renderer>(true); LightUp(draySkin, dray.transform.position); } foreach (var (a, _) in bidders) if (a != null) LightUp(a.GetComponentsInChildren<Renderer>(), a.transform.position);
        }

        /// One of the gray ones steps out of its frame and leaves by the door.
        IEnumerator LotLeaves(Lot l, float wait)
        {
            if (l.S == null || l.Broken) yield break; yield return PitWait(wait); if (l.S == null) yield break; l.Gone = true; l.S.Wear(); PlayClip(AirSounds.Clip("suit_light"), 0.8f); float side = l.At.x < mine.ShipO.x ? -1 : 1; var way = new[] { l.At, l.At + V3(-side * 5, 0.8f, 0), OnShip(side * 1.6f, 1.6f, 62), OnShip(side * 2.5f, 2.2f, 78), OnShip(side * 24, 27, 104) }; var was = l.At;
            for (int i = 1; i < way.Length; i++) { float len = Vector3.Distance(way[i - 1], way[i]), v = i == 1 ? 5 : 24; for (float t = 0; t < 1 && l.S != null; t += Time.deltaTime * v / len) { var p = Vector3.Lerp(way[i - 1], way[i], t); l.S.transform.SetPositionAndRotation(p, Quaternion.Slerp(l.S.transform.rotation, Quaternion.LookRotation(Flat(way[i] - way[i - 1]).normalized), Time.deltaTime * 7)); l.S.Now = Suit.Pose.Hover; l.S.Thrust = 0.8f; l.S.Heat = 0.7f; l.S.Open = 0.3f; l.S.Lean = 18; l.S.Tick(Time.deltaTime); yield return null; } }
            if (l.S == null) yield break; float yaw = l.S.transform.eulerAngles.y; Destroy(l.S.gameObject); l.S = null; if (OverStorm) PutHusk(way[4], yaw);
        }

        // ---------- Somebody beside you ----------

        /// Teo, in the last of his own suits, a little behind your left wing.
        void PalComes(Vector3 at, float yaw) { PalAway(); palSuit = Suit.Build(mine != null ? mine.transform : transform, at, yaw, HollowKind); palSuit.Wear(); palAt = at; palV = Vector3.zero; palYaw = yaw; palOn = true; palTo = Vector3.zero; }
        void PalAway() { if (palSuit != null) Destroy(palSuit.gameObject); palSuit = null; palOn = false; }
        void PalTick(float dt)
        {
            if (!palOn || palSuit == null || dt <= 0) return; var turn = Quaternion.Euler(0, suitYaw, 0); var to = palTo != Vector3.zero ? palTo : suitFly.Pos + turn * V3(-4.5f, 1.2f, -3.2f); if (palTo == Vector3.zero && suitFly.Now == SuitFlight.Way.Stand) { to = suitFly.Pos + turn * V3(-2.6f, 0, 0.6f); to.y = FlyFloor(to); }
            var d = to - palAt; var want = Vector3.ClampMagnitude(d * 1.7f, Mathf.Max(34, suitFly.Speed + 14)) + (palTo == Vector3.zero ? suitFly.Vel * 0.85f : Vector3.zero); palV = Vector3.MoveTowards(palV, want, dt * 60); var p = palAt + palV * dt; if (!mine.ShipRoom(p + Vector3.up, 0.8f) && d.magnitude > 3) p = palAt + Vector3.up * 14 * dt; float floor = FlyFloor(p); bool down = p.y < floor + 0.05f && d.magnitude < 4; if (p.y < floor) { p.y = floor; palV.y = Mathf.Max(0, palV.y); } palAt = p; float v = palV.magnitude; bool cruise = v > 30; palYaw = Mathf.MoveTowardsAngle(palYaw, cruise && Flat(palV).sqrMagnitude > 9 ? Yaw(Flat(palV)) : suitYaw, dt * 220);
            var s = palSuit; s.transform.SetPositionAndRotation(palAt, Quaternion.Euler(0, palYaw, 0)); s.Now = down ? Suit.Pose.Stand : cruise ? Suit.Pose.Cruise : Suit.Pose.Hover; s.Thrust = down ? 0 : cruise ? 0.9f : 0.5f; s.Heat = down ? 0.1f : 0.4f; s.Pace = cruise ? v : 0; s.Climb = v > 3 ? Mathf.Asin(Mathf.Clamp(palV.y / v, -1, 1)) * Mathf.Rad2Deg : 0; s.Open = down ? 0 : cruise ? 1 : 0.5f; s.Lean = 0; s.Dark = 1 - WarLight.Dawn; s.Tick(dt);
        }

        // ---------- 34. Above the weather ----------

        IEnumerator AboveTheWeather()
        {
            Vector3 aft = V3(0, -96, -230);
            yield return Dark(); yield return WSay(Ines, "It's over the town. I can hear it in the spoons."); yield return WSay(Me, "What's between me and it?"); yield return WSay(Ines, "Eleven thousand feet of thunderstorm. Then four guns. Then everybody who ever bought anything from him."); if (Recalls("teohome")) yield return WSay(Teo, "Let me come."); if (Recalls("teohome")) yield return WSay(Ines, "You'll stay by the radio until somebody needs you. Then we'll see."); yield return Suited(7); if (WingLost) yield break; Weather.Want = Weather.Kind.Shower; yield return Outside(); if (WingLost) yield break;
            Goal("airplane-departure", "Climb into the storm"); goalAt = null; float high = 0, next = 3; while (!WingLost && high < 235) { if (suitOn) high = suitFly.Pos.y; GoalBar(Mathf.Clamp01(high / 235), Hud.Mint); goalAt = suitOn ? (Vector3?)null : suit?.transform.position; if ((next -= Time.deltaTime) < 0) { next = UnityEngine.Random.Range(3f, 7); Lightning(high > 150); } yield return null; } GoalBar(-1, default); if (WingLost) yield break; Lightning(true); yield return Curtain(1, 0.35f);
            yield return ToShip(aft, 0, V3(0, 24, 26)); WarLight.Cloud = 1; suitTilt = 45; yield return Curtain(0, 1.1f); Aside(Ines, "I can't see you. I can hear rain on the helmet. Keep going up!"); Goal("airplane-departure", "Up, out of the cloud"); goalAt = null; float t = 0; while (suitFly.Pos.y < mine.ShipO.y - 38 && t < 40) { t += Time.deltaTime; if (t > 9) suitFly.Vel += Vector3.up * Time.deltaTime * 30; yield return null; } suitFell = false; suitHull = 100;
            Goal("eyes", "The Equinox"); goalAt = OnShip(0, 6, 60); yield return Tell(Me, "Oh, it's beautiful. That's annoying."); PutGuns(); yield return Tell(CasimirDray, "There's a rule at an auction, number forty-one. You sit down, or you're removed."); gunsAwake = true; AirSounds.Under("alarm", 0.6f);
            Vector3? Gun() { SkyGun near = null; float least = 1e9f; foreach (var g in skyGuns) if (!g.Dead) { float d = (g.Root.position - suitFly.Pos).sqrMagnitude; if (d < least) { least = d; near = g; } } return near == null ? (Vector3?)null : near.Root.position + Vector3.up * 1.4f; }
            Aside(Ines, "They shoot where you're going to be. So don't go there."); int left = 4; yield return UpHere("bullseye", "Break the guns.  4 left", Gun, () => GunsLeft == 0, OnShip(0, 60, -150), 0, false, () => GoalText("Break the guns.  " + GunsLeft + " left"), dt => { GoalBar(GunsLeft / 4f, Hud.Coral); if (GunsLeft == left) return; left = GunsLeft; GoalText("Break the guns.  " + left + " left"); if (left == 3) Aside(Ines, "One! Tap the sun if they've got you boxed in. It puts them out for a bit."); else if (left == 1) Aside(Me, "One more. It's looking at me."); }); yield return PitWait(0.8f);

            // Down on the bow, where the small planes land. It isn't empty.
            var bow = mine.ShipSpot("bow"); Goal("bullseye", "Land on the bow, in the ring"); while (!(suitFly.Now == SuitFlight.Way.Stand && Flat(suitFly.Pos - bow).magnitude < 13 && suitFly.Pos.y < bow.y + 4)) { goalAt = bow + Vector3.up; if (suitFell) yield return SkyUp(bow + Vector3.up * 26, 180, false, null); yield return null; }
            suitHull = Mathf.Min(100, suitHull + 40); void Crew() { foreach (var (x, z, gun, hp) in new[] { (-9f, 104f, "ak47", 80f), (9f, 100f, "ak47", 80f), (-4f, 88f, "ak47", 80f), (6f, 84f, "pkm", 120f), (-10f, 78f, "ak47", 80f), (10f, 74f, "ak47", 80f), (0f, 71f, "pkm", 120f) }) PitFoe(60 + x, 14 + z, gun, hp); }
            Crew(); Aside(Ines, "Seven of them, and a long deck. You're the only one up here who isn't afraid of the edge."); yield return UpHere("crossed-swords", "Clear the deck", () => NearestFoe(), () => !PitFight, bow, 180, true, Crew); suitHull = Mathf.Min(100, suitHull + 50);
            var door = mine.ShipSpot("door"); Goal("door", "Into the hall"); while (Flat(suitFly.Pos - door).magnitude > 5.5f || suitFly.Pos.y > door.y + 5) { goalAt = door + Vector3.up; if (suitFell) yield return SkyUp(bow, 180, true, null); yield return null; }
        }

        // ---------- 35. The sale ----------

        IEnumerator TheSale()
        {
            if (!(OverStorm && suitOn)) { yield return Suited(7); if (WingLost) yield break; yield return Curtain(1, 0.6f); yield return ToShip(V3(0, 0, 66), 180, Vector3.zero); yield return PitWait(0.4f); yield return Curtain(0, 0.9f); } PutSale(); foreach (var g in skyGuns) g.Stun = 99;
            var aisle = mine.ShipSpot("aisle"); Goal("man-standing", "Walk in"); while (Flat(suitFly.Pos - aisle).magnitude > 5 && suitFly.Pos.z > aisle.z) { goalAt = aisle + Vector3.up; yield return null; } foreach (var (a, _) in bidders) if (a != null) a.LookAt = SuitChest; goalAt = null; Goal("ear", "Listen"); bool talking = true; StartCoroutine(TheyWatch(() => talking));
            yield return Tell(CasimirDray, "Lots one to one hundred. Never tired, never paid, never sorry. And here is where they came from. Do come in, forty-one.", dray, false); yield return Tell(Me, "You put two hundred people in a hole for this."); yield return Tell(CasimirDray, "I've never made anything in my life. I find the people who can, and I keep them. It's the only talent I have, and look how far up it got me.", dray, false);
            yield return Tell(new Who { Id = "bid", Name = "Somebody in the second row", Model = "Suit_Male", Color = "#C9B27C", Voice = 2, Pitch = 0.9f, Rate = 1 }, "Forty million. For all of them."); yield return Tell(CasimirDray, "You see? They don't even look round.", dray, false); talking = false;
            yield return Choose("The sale", "Eleven people with their hands half up. Eight gray suits in glass light. He's smiling at you.", ("\"Ask him who built them\"", "busts-in-silhouette", "Say it to the room"), ("Break the nearest one", "boxing-glove", "One less to fight"), ("\"I'll bid\"", "hammer", "Everything he owes")); int way = Mathf.Clamp(chose, 0, 2); foreach (var o in new[] { "sale_said", "sale_broke", "sale_bid" }) Pit.picks.Remove(o); Remember(new[] { "sale_said", "sale_broke", "sale_bid" }[way]);
            if (way == 0) { yield return Tell(Me, "Ask him who built them. Ask him their names. He had numbers painted on the beds."); yield return Tell(new Who { Id = "bid2", Name = "A woman in the front", Model = "Suit_Female", Color = "#C9B27C", Voice = 1, Pitch = 1, Rate = 1 }, "Is that true, Casimir?"); }
            else if (way == 1) { Lot near = null; float least = 1e9f; foreach (var l in lots) if (l.S != null) { float d = (l.At - suitFly.Pos).sqrMagnitude; if (d < least) { least = d; near = l; } } if (near != null) { near.Broken = true; near.S.Damage = 4; suit.Punch(); PitBlast(near.At + Vector3.up * 1.3f, 2, 0, 1, 0); near.S.transform.rotation *= Quaternion.Euler(-12, 0, 9); PlayClip(CarSound.Any("crash"), 1); Haptics.Hit(1); flyShake = 0.8f; } yield return Tell(CasimirDray, "That was lot sixty-one. You broke it, you've bought it.", dray, false); }
            else { yield return Tell(Me, "Eight weeks of my life. Thirty-nine people who didn't come up. What am I bid?"); yield return Tell(CasimirDray, "Sentiment. It never holds its price.", dray, false); }
            yield return Tell(CasimirDray, "Ladies and gentlemen, a demonstration. All of this, to whoever would like to see that one's helmet on my wall.", dray, false); AirSounds.Under("alarm", 0.9f); Haptics.Hit(0.8f); StartCoroutine(CrowdRuns()); int sent = 0; foreach (var l in lots) if (!l.Broken && sent < 4) { StartCoroutine(LotLeaves(l, 0.4f + sent * 0.7f)); sent++; }
            Aside(Ines, "Out! Get out on the deck, you can't turn round in there!"); var deck = OnShip(0, 1, 82); float since = Time.time; Goal("door", "Out on the deck"); while (suitFly.Pos.z < deck.z - 6 || Time.time - since < 7) { goalAt = deck; if (suitFell) yield return SkyUp(OnShip(0, 0, 90), 0, true, null); yield return null; }
            yield return UpHere("crossed-swords", "Four of them", () => NearestHusk(), () => HusksUp == 0, OnShip(0, 40, 160), 180, false, null, dt => { float hp = 0; foreach (var h in husks) if (h.Now != HuskDoes.Fall) hp += Mathf.Max(0, h.Hp); GoalBar(hp / (sent * HuskWhole), new Color(0.5f, 0.8f, 1)); }); suitHull = 100;

            // Lot one hundred and one.
            Goal("warning", "Something's coming up out of the cloud"); yield return Tell(CasimirDray, "They were never going to buy a hundred, you know. A hundred is what you show them. This is what you sell."); StormUnder(OnShip(0, 0, 215), 1); yield return PitWait(1.1f); GreatComes(OnShip(0, -92, 215), 180); greatSpot = OnShip(0, 14, 205); GreatGo(GreatDoes.Watch); AirSounds.Under("works", 1); float rise = 0; while (rise < 6.5f) { rise += Time.deltaTime; goalAt = great != null ? great.Cell : (Vector3?)null; suitFly.Heat = Mathf.Max(suitFly.Heat, 0.1f); if (rise > 3 && rise - Time.deltaTime <= 3) { StormUnder(OnShip(30, 0, 240), 1); Aside(Me, "Ines. It's got four arms."); } yield return null; }
            Aside(Ines, "It has to breathe! Everything that size has to breathe. When the shutters open, hit what's glowing!"); GreatGo(GreatDoes.Ride); greatNext = 2; int told = 0;
            yield return UpHere("robot", "Lot one hundred and one", () => great != null ? great.Cell : (Vector3?)null, () => great == null || greatNow == GreatDoes.Fall, OnShip(0, 46, 150), 0, false, () => { if (great != null && GreatUp) { GreatGo(GreatDoes.Ride); greatNext = 2.5f; } }, dt => { GoalBar(Mathf.Clamp01(greatHp / GreatWhole), GreatBare ? Hud.Mint : Hud.Coral); if (greatStage <= told) return; told = greatStage; suitHull = Mathf.Min(100, suitHull + 30); if (told == 1) Aside(CasimirDray, "Do you know what that arm cost?"); else if (told == 2) Aside(Ines, "It's slower on that side. Get round it!"); else if (told == 3) { Aside(Recalls("teohome") ? Teo : Ines, "It can't shut them any more! Finish it!"); } });

            // It goes, and it takes something with it.
            goalAt = null; Goal("warning", "It's going down"); if (great != null) greatSpot = mine.PropAt(1) + V3(-3, 6, 0); yield return Tell(Me, "It's down. It's... no. No, not that way."); float fall = 0; while (great != null && fall < 14 && (greatAt - greatSpot).magnitude > 5) { fall += Time.deltaTime; goalAt = greatAt; yield return null; }
            if (great != null) { var at = greatAt; Flames.Blast(at, 4, -60); Flames.Blast(at + V3(0, 3, 12), 3, -60); PitBlastSound(); WarLight.Flash(at, 90, 30, 1); GreatAway(); } flyShake = 1.6f; Haptics.Hit(1); for (int i = 0; i < 4; i++) { mine.Engines[i] = 0; Flames.Burn(mine.PropAt(i) + V3(0, 1.4f, -3), 1.7f, 900, true, mine.transform); } AirSounds.Under("breaker", 1); suitHull = 100; yield return PitWait(1.8f);
        }
        void StormUnder(Vector3 at, float power) { at.y = mine.ShipO.y + Workplace.CloudTop - 8; mine.Under?.Strike(at, power); Thunder(power); }
        IEnumerator TheyWatch(Func<bool> on) { while (on() && OverStorm) { foreach (var (a, _) in bidders) if (a != null) a.LookAt = SuitChest; if (dray != null) { dray.LookAt = SuitChest; Turn(dray, suitFly.Pos); } yield return null; } foreach (var (a, _) in bidders) if (a != null) a.LookAt = null; }

        // ---------- 36. Morning ----------

        IEnumerator TheMorning()
        {
            bool boy = Recalls("teohome"); if (!(OverStorm && suitOn)) { yield return Suited(7); if (WingLost) yield break; yield return Curtain(1, 0.6f); yield return ToShip(V3(0, 0, 100), 270, Vector3.zero); foreach (var l in lots) if (l.I < 4 && l.S != null) { Destroy(l.S.gameObject); l.S = null; } StartCoroutine(CrowdRuns()); for (int i = 0; i < 4; i++) { mine.Engines[i] = 0; Flames.Burn(mine.PropAt(i) + V3(0, 1.4f, -3), 1.7f, 900, true, mine.transform); } yield return PitWait(0.4f); yield return Curtain(0, 0.9f); }
            PutSale(); foreach (var g in skyGuns) g.Stun = 9999; WarLight.Dawn = 0.06f; suitHull = 100; var again = OnShip(0, 0, 100); float sway = 0;
            yield return Tell(Ines, "Every engine on the port side is out. It's coming down, and it's coming down on Maple City."); yield return Tell(Me, "How long?"); yield return Tell(Ines, "Fourteen minutes. There are forty people on it. There's a quarter of a million under it.");
            if (boy) { PalComes(OnShip(-70, -58, 40), 60); StormUnder(OnShip(-70, 0, 40), 0.8f); yield return Tell(TeoIn, "Forty-one. Look left."); yield return Tell(Ines, "I told him to stay by the radio."); yield return Tell(TeoIn, "The radio's fine. I'll take the two at the back."); }
            else yield return Tell(Ines, "They burn salt, the same as you. They've gone cold, that's all. Give them some of yours.");

            // The engines: let go of the heat next to one, or keep a hand on it until it catches.
            float mate = 0; int dark = 4, was = 4; float touch = 0; var ends = boy ? new[] { 0, 1 } : new int[0]; bool Out(int i) => mine.Engines[i] < 0.5f; int Near() { int best = -1; float least = 1e9f; for (int i = 0; i < 4; i++) if (Out(i) && Array.IndexOf(ends, i) < 0) { float d = (mine.PropAt(i) - suitFly.Pos).magnitude; if (d < least) { least = d; best = i; } } return best; }
            void Catch(int i) { mine.Engines[i] = 1; Flames.Blast(mine.PropAt(i), 1.4f, -60); PlayClip(AirSounds.Clip("suit_light"), 1); Sfx("blast_b", 0.7f); Haptics.Hit(0.9f); flyShake = Mathf.Max(flyShake, 0.6f); touch = 0; }
            int burst = dawns; yield return UpHere("sun", "Light the engines. Fly up to one and tap the sun", () => { int i = Near(); return i < 0 ? (Vector3?)null : mine.PropAt(i) + Vector3.up; }, () => dark == 0, OnShip(-90, 20, 84), 90, false, null, dt =>
            {
                int i = Near(); float far = i < 0 ? 99 : (mine.PropAt(i) - suitFly.Pos).magnitude; if (dawns > burst) { burst = dawns; if (i >= 0 && far < 24) Catch(i); } else if (i >= 0 && far < 11) { touch += dt / 9; suitFly.Heat = Mathf.Max(suitFly.Heat, 0.2f); if (Random_(dt * 9)) Bullets.Burst(mine.PropAt(i) + UnityEngine.Random.insideUnitSphere, Vector3.up, Vector3.down, Bullets.Kind.Metal, 1.5f); if (touch >= 1) Catch(i); } else touch = Mathf.Max(0, touch - dt * 0.1f);
                if (boy && dark > 0) { mate += dt; int j = Out(1) ? 1 : 0; if (Out(j)) { palTo = mine.PropAt(j) + V3(-6, 1, -5); if (mate > 15) { mate = 0; Catch(j); if (j == 1) Aside(TeoIn, "Two! I mean, one! That's my first one!"); } } else palTo = Vector3.zero; }
                dark = 0; for (int q = 0; q < 4; q++) if (Out(q)) dark++; if (dark != was) { was = dark; if (dark == 2) Aside(Ines, "Two turning. I can feel it in the floor down here. Go on!"); else if (dark == 1 && !boy) Aside(Me, "One more, and I'm nearly out of morning."); } GoalBar(Mathf.Max(touch, (4 - dark) / 4f), Hud.Gold);
            }); palTo = Vector3.zero;

            // Then round, by the nose, away from the town and into the light.
            yield return Tell(Ines, "It's holding. But it's pointing at the wrong half of the world. Get to the bow and lean on it."); float x0 = -40; while (x0 < 0 && !mine.Ship(OnShip(x0, -1.5f, 128)) && !mine.Ship(OnShip(x0, 0.5f, 128))) x0 += 0.25f; var push = OnShip(x0 - 0.9f, -1.6f, 128); if (boy) palTo = push + V3(0.1f, 0, -3.4f); float round = 0; int said = 0; bool on = false; Goal("compass", "Get to the bow, on the port side");
            while (round < 1)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); goalAt = push + Vector3.up; if (suitFell) { on = suitPinned = false; yield return SkyUp(push + V3(-12, 4, 0), 90, false, null); Goal("compass", "Get to the bow, on the port side"); }
                if (!on) { if ((suitFly.Pos - push).magnitude < 6 && suitFly.Now != SuitFlight.Way.Cruise || (suitFly.Pos - push).magnitude < 3.5f) { on = suitPinned = true; Goal("compass", "Push the stick into it"); PlayClip(CarSound.Any("thud"), 1); Haptics.Hit(1); } yield return null; continue; }
                suitFly.Throw(push, Vector3.zero); suitYaw = Mathf.MoveTowardsAngle(suitYaw, 90, dt * 160); suitFly.Thrust = Mathf.MoveTowards(suitFly.Thrust, suitPush ? 1 : 0.4f, dt * 3); suitFly.Heat = Mathf.Clamp(suitFly.Heat + dt * (suitPush ? 0.02f : -0.02f), 0.1f, 0.9f); if (suitPush) round = Mathf.Min(1, round + dt / 26); sway = Mathf.MoveTowards(sway, suitPush ? 1 : 0, dt); flyShake = Mathf.Max(flyShake, 0.05f + sway * 0.13f); if (suitPush && Random_(dt * 7)) Bullets.Burst(push + V3(0.8f, 1.4f, 0), Vector3.left, Vector3.right, Bullets.Kind.Metal, 1.5f);
                WarLight.Dawn = Mathf.Lerp(0.06f, 1, Mathf.SmoothStep(0, 1, round)); if (mine.Under != null) mine.Under.Wind = Vector2.Lerp(new Vector2(3, -9), new Vector2(-11, -3), round); GoalBar(round, Hud.Gold); if (said == 0 && round > 0.15f) { said = 1; Aside(Me, "It isn't moving."); } else if (said == 1 && round > 0.33f) { said = 2; Aside(Ines, "It is. It's as slow as a building, but it is. I can see the compass on the card."); } else if (said == 2 && round > 0.6f) { said = 3; Aside(boy ? TeoIn : Me, boy ? "Is that the sun?" : "There's the coast. There's the water. Oh, look at that."); } else if (said == 3 && round > 0.85f) { said = 4; Aside(Ines, "Hold it there. Hold it. That's the open sea."); } yield return null;
            }
            suitPinned = false; GoalBar(-1, default); palTo = Vector3.zero; suitFly.Vel = Vector3.left * 5; WarLight.Dawn = 1; yield return Tell(Ines, "Let go. You can let go now. It'll come down on the water by itself, like a duck.");

            // One man on the deck, with a case.
            var rail = OnShip(-9.5f, 0, 96); rail.y = FlyFloor(rail + Vector3.up); if (dray != null) { dray.transform.SetPositionAndRotation(rail, Quaternion.Euler(0, 90, 0)); dray.Play("idle", true, true); dray.LookAt = null; } foreach (var f in foes.ToArray()) Remove(f); Goal("briefcase", "Mr. Dray is alone on the deck"); while (!(suitFly.Now == SuitFlight.Way.Stand && Flat(suitFly.Pos - rail).magnitude < 7.5f && suitFly.Pos.y < rail.y + 2)) { goalAt = rail + Vector3.up * 1.4f; if (suitFell) yield return SkyUp(again, 270, true, null); yield return null; } goalAt = null; if (dray != null) { Turn(dray, suitFly.Pos); dray.LookAt = SuitChest; }
            yield return Tell(CasimirDray, "Every drawing there is, in here. Hers. His. Yours. I open my hand and nobody ever builds one again. Not me, and not you.", dray, false); yield return Tell(Me, "You're holding it like it's yours."); yield return Tell(CasimirDray, "Everything's somebody's, forty-one. What's this worth to you?", dray, false);
            yield return Choose("The case", "He's holding it out over the rail. Under it there's a lot of morning and then the sea.", ("Hold out your hand to him", "handshake", "Not to the case. To him"), ("\"Drop it\"", "dove", "We know how to make them")); bool hand = chose != 1; foreach (var o in new[] { "dray_down", "dray_dropped" }) Pit.picks.Remove(o); Remember(hand ? "dray_down" : "dray_dropped");
            if (hand) { yield return Tell(Me, "Nothing. You're coming down with me. There are two hundred people who'd like to hear you say your own name."); yield return Tell(CasimirDray, "...You could have just taken the case.", dray, false); yield return Tell(Me, "That's what you'd have done."); }
            else { yield return Tell(CasimirDray, "You don't mean that.", dray, false); yield return Tell(Me, "She drew it on a wall, with a nail, in the dark. You think she needs your case?"); Sfx("shop_wrench", 0.4f); yield return PitWait(0.8f); yield return Tell(CasimirDray, "It's gone. It's all gone.", dray, false); yield return Tell(Ines, "I've got copies."); }

            // And what the world gets to know.
            yield return Curtain(1, 0.8f); if (dray != null) dray.gameObject.SetActive(false); var seat = OnShip(0, 0, 124); SuitMoves(seat, 52); suitCamHigh = seat.y; Rig.Snap(); if (boy) { palAt = seat + V3(-2.4f, 0, 1.2f); palV = Vector3.zero; palYaw = 52; } yield return PitWait(0.5f); yield return Curtain(0, 1.4f); Goal("sun", "Morning"); yield return PitWait(2.2f); yield return Tell(Ines, "The coast guard's an hour out. Every camera in the country is half an hour out. You've got as long as it takes to drink a coffee, and then somebody's going to ask you who you are."); if (boy) yield return Tell(TeoIn, "What are you going to say?");
            yield return Choose("Who are you?", "The sun's all the way up. There's nobody up here but you.", ("Tell the world", "newspaper", "Your name, and Ines's, and the mine"), ("Stay a rumor", "zipper-mouth-face", "Something people think they saw"), ("Hand out the suits", "wrapped-gift", "To people who run toward things")); int end = Mathf.Clamp(chose, 0, 2); foreach (var o in new[] { "end_told", "end_rumor", "end_gave" }) Pit.picks.Remove(o); Remember(new[] { "end_told", "end_rumor", "end_gave" }[end]);
            if (end == 0) { yield return Tell(Me, "I'm going to tell them. All of it. The road, the salt, the numbers on the beds."); yield return Tell(Ines, "Your real name?"); yield return Tell(Me, "And yours."); yield return Tell(Ines, "Spell it right."); yield return Tell(Dispatch, "Maple City to the suit. We, uh. We know who you are now. The whole room's standing up. I just thought you'd want to know."); }
            else if (end == 1) { yield return Tell(Me, "Nothing. I'm going to say nothing. I was never here."); yield return Tell(Ines, "They'll make things up."); yield return Tell(Me, "They'll make up something better."); yield return Tell(Dispatch, "Maple City to... anybody. Nobody saw anything. That's from all forty of us on this shift. Nobody saw a thing. Thank you."); }
            else { yield return Tell(Me, "How many can you build by spring?"); yield return Tell(Ines, "For who?"); yield return Tell(Me, "Engine 9. The mountain rescue. The boats. People who were going anyway."); yield return Tell(Engine9, "Is this a joke? Is somebody... No, I'm not crying, it's smoke. When do we start?"); }
            yield return Tell(Ines, boy ? "Come home, the two of you. There's soup." : "Come home. There's soup. Bring your own spoon, you still owe me one."); goalAt = null; Goal("sun", "Fly home"); float go = 0; while (go < 14 && !(suitFly.Aloft && go > 5)) { go += Time.deltaTime; yield return null; } yield return Curtain(1, 1.6f); if (Save.minute < 6 * 60 + 40 || Save.minute > 20 * 60) Save.minute = 7 * 60;
        }
    }
}
