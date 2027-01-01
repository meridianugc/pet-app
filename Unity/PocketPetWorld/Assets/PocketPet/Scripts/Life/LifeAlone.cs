using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Karsa by yourself. No squad, no radio, nobody to pick you up. Out of the plane or in through a hole in the wall, and
    /// everybody in there wants you dead: patrols, men on the roofs with long rifles, and mortars if you fire twice from the same
    /// place. Three stashes somewhere in it. What you carry is yours once you're out of the south gate, and only then.
    public partial class Life
    {
        class Nest { public Foe F; public Vector3 At; public float Seen, Next; public Transform Glint; }
        class Stash { public Transform T; public int Cash; public bool Got; }
        readonly List<Nest> nests = new List<Nest>(); readonly List<Stash> stashes = new List<Stash>(); bool aloneOn, aloneJump, aloneNight; int aloneBag; float aloneNextPatrol, aloneSeenAt, shotAt, mortarUntil; Vector3 shotFrom; int shotsHere;

        void OpenAlone() => Hud.OpenDial(FrontKnown ? "Alone" : "Karsa, alone", new List<RadialDial.Item>
        {
            new RadialDial.Item { Label = "Jump by day", Icon = "parachute", Sub = "They'll see the cloth. Pull late and move", Pick = () => GoAlone(true, false) },
            new RadialDial.Item { Label = "Jump at night", Icon = "crescent-moon", Sub = "They see half as far. So do you, without the goggles", Pick = () => GoAlone(true, true) },
            new RadialDial.Item { Label = "Through the west wall", Icon = "door", Sub = "On foot, by day, as far from the south gate as it gets", Pick = () => GoAlone(false, false) },
            FrontKnown ? new RadialDial.Item { Label = "Sorvin", Icon = "snowflake", Tag = "Winter", Sub = "The last checkpoint, two lines of trenches, and a town that's half empty", Pick = () => { aloneZone = 3; GoAlone(false, false); } } : null,
            new RadialDial.Item { Label = "Not today", Icon = "waving-hand", Pick = OpenHarrow },
        }.FindAll(i => i != null), new RadialDial.Options { Icon = "man-standing", Confirm = true, Text = "Nobody's paying you for this one, and nobody's coming to get you. There's money in that city, in three places, and it belongs to people who aren't using it.\n\nMen on roofs with long rifles. Don't cross open ground. Don't shoot twice from the same spot. Out by the south gate, or you leave it all there." + (Save.aloneBest > 0 ? "\n\nThe most you've carried out: $" + Save.aloneBest.ToString("N0") + "." : "") });

        void GoAlone(bool jump, bool night) { if (jump) aloneZone = 0; landAs = 2; aloneJump = jump; aloneNight = night; GoToKarsa(night); }

        void AloneSetUp()
        {
            TourClear(); EndMission(); ClearFoes(); SquadAway(); aloneOn = true; mission = ContractMission; missionStage = AloneStage; stageAt = Time.time; aloneBag = 0; Save.hp = 100; Save.plates = PlatesMost; mag = -1; magGun = -1; aloneNextPatrol = Time.time + 40; shotsHere = 0; shotAt = -99; mortarUntil = 0; omenAt = Time.time + 50; cityTrail.Clear();
            if (OnFront) { var gate = CityStandAt(180, 20); PutFrontStashes(gate); PutNests(gate); You.Place(gate, 0); DeployCamera(0); Rig.ShoulderFrom(0); lakeNoGun = false; NextStash(); return; }
            var start = aloneJump ? CityStandAt(Random.Range(24f, 60f), Random.Range(56f, 108f), 10) : CityStandAt(8, 172); PutStashes(start); PutNests(start);
            if (aloneJump) { You.Place(CityStandAt(180, 20), 0); dropAlone = true; DropStart(start, AloneLanded); }
            else { You.Place(start, 90); DeployCamera(90); Rig.ShoulderFrom(90); lakeNoGun = false; }
            NextStash();
        }

        bool dropAlone;
        void AloneLanded(float off, bool hard) { if (hard) Save.hp = Mathf.Max(25, Save.hp - 25); StartCoroutine(OutOfTheStraps()); }
        IEnumerator OutOfTheStraps()
        {
            yield return new WaitForSeconds(1.5f); if (!OnContract || missionStage != AloneStage) yield break; var at = dropAt; float yaw = dropYaw; DropEnd(); dropAlone = false; SquadAway(); You.Place(CityStand(new Vector2(at.x, at.z), 14), yaw); DeployCamera(yaw); Rig.ShoulderFrom(yaw); NextStash(); Hud.Say("Nobody knows where you are. Keep it that way.", Hud.Gold, 3.4f);
        }

        /// Three of them, far apart and never the same three.
        void PutStashes(Vector3 start)
        {
            for (int tries = 0; tries < 400 && stashes.Count < 3; tries++)
            {
                var r = karsa.Varos.Lanes.Count > 0 && tries % 2 == 0 ? karsa.Varos.Lanes[Random.Range(0, karsa.Varos.Lanes.Count)] : CityPlace(Random.Range(0, CityPlaces.Length)).R; var at = new Vector3(Random.Range(r.xMin, r.xMax), 0, Random.Range(r.yMin, r.yMax)); if (!karsa.Grid.Stand(at, 0.6f) || WarCity.Wet(at) || (at - start).magnitude < 60 || stashes.Exists(s => (s.T.position - at).magnitude < 80)) continue;
                if (karsa.Grid.FindPath(HouseGrid.ToCell(at), HouseGrid.ToCell(CT(180, 6))).Count < 5) continue; var t = WarProps.Put("crate", tourLoose); t.SetPositionAndRotation(at, Quaternion.Euler(0, Random.value * 360, 0)); stashes.Add(new Stash { T = t, Cash = Random.Range(16, 65) * 100 });
            }
        }

        /// Men on roofs, over the long streets. They need a moment to find you, and you can see the glass before they do.
        void PutNests(Vector3 start)
        {
            var l = karsa.Varos.Ladders;
            for (int tries = 0; tries < 300 && nests.Count < 5; tries++)
            {
                var h = l[Random.Range(0, l.Count)]; if (h.top < 6 || h.top > (OnFront ? 24 : 16)) continue; var at = new Vector3(h.foot.center.x, h.top, h.foot.center.y); if (Flat(at - start).magnitude < 55 || nests.Exists(n => Flat(n.At - at).magnitude < 65)) continue;
                var f = Talon(Flat(at), true, 55); f.Body.transform.position = at; f.Post = at; f.Fight = false; f.Story = true; f.Calm = false; f.NextShot = Time.time + 9999; var g = new GameObject("Glint").transform; g.SetParent(tourLoose, false); g.position = at + Vector3.up * 1.4f; var ball = Shapes.Box(g, Vector3.zero, Vector3.one * 0.16f, Shapes.Glow(new Color(1, 0.96f, 0.8f)), "Glass"); ball.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.gameObject.SetActive(false); nests.Add(new Nest { F = f, At = at, Glint = g, Next = Time.time + 12 });
            }
        }

        void AloneClear() { foreach (var n in nests) if (n.F != null && n.F.Body != null && foes.Contains(n.F)) { Remove(n.F); foes.Remove(n.F); } nests.Clear(); stashes.Clear(); aloneOn = false; dropAlone = false; }

        void NextStash() { Stash best = null; float d = 1e9f; foreach (var s in stashes) if (!s.Got) { float q = Flat(s.T.position - You.transform.position).magnitude; if (q < d) { d = q; best = s; } } if (best != null) SetObjective(best.T.position, aloneBag > 0 ? "Another one   $" + aloneBag.ToString("N0") + " on you" : "Find the money"); else SetObjective(CT(180, 3), (OnFront ? "Out by the checkpoint   $" : "Out by the south gate   $") + aloneBag.ToString("N0")); }

        void AloneTick(float dt, Vector3 me, int left)
        {
            if (drop != Dive.None) { DropTick(dt); if (drop == Dive.Aboard || drop == Dive.Falling || drop == Dive.Canopy) JobText(drop == Dive.Aboard ? dropGreen ? "Walk off the ramp" : "Wait for the green light" : "Come down where nobody's looking"); return; }
            jobButtonUp = false; WatcherTick(dt); int near = foes.FindAll(f => f.Team == 2 && f.Active && f.Fight && !f.Leaving).Count;
            foreach (var s in stashes) if (!s.Got && Flat(s.T.position - me).magnitude < 2 && HoldFor(dt, 2.2f, "money-bag", null)) { s.Got = true; aloneBag += s.Cash; Sfx("jingle_money", 0.6f); Hud.Say("$" + s.Cash.ToString("N0") + "   get it out of here", Hud.Gold, 2.4f); Save.plates = PlatesMost; aloneNextPatrol = Mathf.Min(aloneNextPatrol, Time.time + Random.Range(6f, 18f)); NextStash(); }
            if (!jobButtonUp) ShowScoreButton(null);
            if (Time.time > aloneNextPatrol && near < 7) { aloneNextPatrol = Time.time + Random.Range(aloneBag > 0 ? 24f : 34f, 70f); CityPatrol(me); } else if (near == 0 && Time.time > omenAt) Omen(me, 0.35f); KarsaStragglers(near);
            foreach (var f in foes) if (f.Team == 2 && f.Active && f.Fight && (f.Pos - me).sqrMagnitude > 110 * 110) { f.Leaving = true; f.GaveUp = true; f.DownAt = Time.time - 1.2f; }
            NestsTick(dt, me); if (me.z < karsa.O.z + 5 && Mathf.Abs(me.x - CT(180, 0).x) < 6) AloneOut();
        }

        void NestsTick(float dt, Vector3 me)
        {
            foreach (var n in nests)
            {
                var low = Vector3.up * Depth(me); bool up = n.F.Body != null && n.F.Active; if (!up) { if (n.Glint.gameObject.activeSelf) n.Glint.gameObject.SetActive(false); continue; } n.F.Body.transform.position = n.At; var eye = n.At + Vector3.up * 1.4f; var to = me - n.At; float d = Flat(to).magnitude; if (Flat(to).sqrMagnitude > 0.1f && n.Seen > 0) n.F.Body.transform.rotation = Quaternion.Slerp(n.F.Body.transform.rotation, Quaternion.LookRotation(Flat(to)), dt * 3);
                float reach = WarLight.Night ? 62 : 118; bool sees = d < reach && d > 6 && FightClear(eye, me + low + Vector3.up * (crouched || inCover ? 0.75f : 1.5f)); n.Seen = Mathf.Clamp(n.Seen + (sees ? dt * (crouched ? 0.55f : You.Moving && You.Run ? 0.75f : 1.15f) : -dt * 1.4f), 0, 3.2f);
                bool glint = n.Seen > 0.6f; if (n.Glint.gameObject.activeSelf != glint) { n.Glint.gameObject.SetActive(glint); if (glint && Time.time - aloneSeenAt > 12) { aloneSeenAt = Time.time; Hud.Say("Glass, up on a roof. Get behind something.", Hud.Coral, 2.4f); } } if (glint) n.Glint.localScale = Vector3.one * Mathf.Clamp(d * 0.02f, 0.6f, 2.6f) * (0.7f + 0.3f * Mathf.Sin(Time.time * 23));
                if (n.Seen < 3 || Time.time < n.Next) continue; n.Next = Time.time + Random.Range(3.2f, 5); n.Seen = 1.2f; n.F.LastShot = Time.time; var gun = Arms.Guns[GunKey("m14")]; float quick = You.Moving ? You.Run ? 0.24f : 0.5f : 0.86f; bool hit = Random.value < quick; var end = me + low + Vector3.up * 1.2f + (hit ? Vector3.zero : new Vector3(Random.Range(-1.3f, 1.3f), Random.Range(-1, 0.5f), Random.Range(-1.3f, 1.3f)));
                Shot(eye, end, gun, false); PlayClip(Arms.Sound("sniper"), Mathf.Lerp(0.95f, 0.45f, d / 120)); WarLight.Flash(eye, 9, 8); if (hit) { lastShotFrom = eye; lastShotPower = 2; hitPart = BodyParts.Part.Chest; Hurt(46, end); } else Spark(end, false);
            }
        }

        static bool FightClear(Vector3 a, Vector3 b) => !FightMap.On || FightMap.Clear(a, b);

        /// Every round you fire in Karsa comes past here: bombs in the road go up, and alone, they work out where you are.
        void TourShot(Vector3 from, Vector3 end)
        {
            RidgeShot(from, end); DroneShot(from, end); TruckShot(from, end); var seg = end - from; foreach (var b in bombs) { if (b.Gone || b.T == null) continue; var q = b.T.position + Vector3.up * 0.2f; float t = Mathf.Clamp01(Vector3.Dot(q - from, seg) / Mathf.Max(0.01f, seg.sqrMagnitude)); if ((from + seg * t - q).magnitude > 0.75f) continue; if (b.Real) BombGoes(b); else { b.Gone = true; Radio("Dalton", "That was a pipe. You shot a pipe.", 2.4f); } break; }
            if (!aloneOn || Time.time < mortarUntil) return; var me = You.transform.position; if (Flat(me - shotFrom).magnitude > 9 || Time.time - shotAt > 40) { shotFrom = me; shotsHere = 1; shotAt = Time.time; return; } if (Time.time - shotAt < 2.2f) return; shotAt = Time.time; if (++shotsHere >= 2) { shotsHere = 0; mortarUntil = Time.time + 22; StartCoroutine(Mortars(me)); }
        }

        IEnumerator Mortars(Vector3 at)
        {
            Hud.Say("Tubes, far off. They've got your spot. Move!", Hud.Coral, 2.6f); PlayClip(Resources.Load<AudioClip>("PocketPet/Places/thunder_far"), 0.35f); yield return new WaitForSeconds(3.4f);
            for (int i = 0; i < 5; i++) { if (!OnContract || missionStage != AloneStage) yield break; var o = Random.insideUnitCircle * (i == 0 ? 1.5f : 5.5f); StartCoroutine(TheirShell(at + new Vector3(o.x, 0, o.y), 95)); yield return new WaitForSeconds(Random.Range(0.6f, 1.3f)); }
        }

        void AloneOut()
        {
            missionStage = 99; int bag = aloneBag; if (bag > 0) { Earn(bag, OnFront ? "Sorvin, alone" : "Karsa, alone"); Save.aloneBest = Mathf.Max(Save.aloneBest, bag); } Save.aloneTrips++; Sfx(bag > 0 ? "jingle_skill" : "ui_confirmation_002", 0.8f); if (objBeacon != null) objBeacon.SetActive(false); ShowScoreButton(null); firing = false; You.ResetAll(); if (!Shooting) Save.Write(); int got = stashes.FindAll(s => s.Got).Count;
            Hud.OpenDial("Out", new List<RadialDial.Item> { new RadialDial.Item { Label = frontLand != null ? "Back to Kyiv" : "Fly home", Icon = frontLand != null ? "door" : "airplane", Pick = LeaveKarsa }, OnFront && CompanyOpen ? new RadialDial.Item { Label = "Dry Lake", Icon = "tent", Sub = "They'll want to know where you've been", Pick = () => StartCoroutine(BackToHq()) } : new RadialDial.Item { Label = "Post Nine", Icon = "tent", Sub = "They'll want to know where you've been", Pick = () => StartCoroutine(BackToPost("gate")) } },
                new RadialDial.Options { Icon = "man-standing", MustPick = true, Text = (bag > 0 ? "$" + bag.ToString("N0") + " in a bag that used to be a flour sack, from " + got + (got == 1 ? " place" : " places") + "." : "Empty hands, and both of them still yours.") + (OnFront ? "\n\nThe soldier at the checkpoint has a blanket on under the helmet. \"You came OUT of there?\"" : "\n\nThe guard at the gate looks at you, and past you, for the others. \"Just you?\"") });
        }

        /// Down with nobody to drag you out.
        void AloneDown()
        {
            if (MayBeTaken) { Save.aloneTrips++; TakenPrisoner(); return; }
            int lost = aloneBag; bool snow = OnFront; Gore.Clean(You.Look); Save.hp = 40; Save.armor = 0; Save.aloneTrips++; HomeFromKarsa(); Sfx("ui_error_004", 0.6f);
            Hud.OpenDial(snow ? "Somebody's sledge" : "Somebody's cart", new List<RadialDial.Item> { new RadialDial.Item { Label = "Go home", Icon = "house", Pick = () => { } } }, new RadialDial.Options { Icon = "broken-heart", MustPick = true, Text = (snow ? "You wake up on a sledge between two sacks of potatoes, under a coat that isn't yours. The woman pulling it has it done up to where the coat should be. \"Don't talk,\" she says. \"You're heavy enough.\"" : "You wake up under a load of melons with your boots gone. An old man is leading the donkey. He doesn't look round, and he doesn't want to be thanked.") + (lost > 0 ? "\n\nThe $" + lost.ToString("N0") + " stayed in " + (snow ? "Sorvin." : "Karsa.") : "") });
        }
    }
}
