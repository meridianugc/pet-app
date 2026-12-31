using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Kraków's moving parts: the trumpet call from the tall tower that stops in the middle of a note, the dragon under the castle, the
    /// cage down to the salt and the one who counts what's in it, and the bell it takes twelve to ring. The places are in CityKrakow.cs
    /// and CityKrakowOuter.cs.
    public partial class Life
    {
        // Where the call breaks off in the recording, and how long the recording goes on for if nobody stops.
        const float HornBreak = 15.91f, HornLong = 19.1f, PitLamp = 75; const int HornPay = 600, PitPrice = 24, SaltPay = 2600, SaltLast = 14000;
        Avatar hornMan, saltMan; AudioSource hornBox; int hornHour = -1; HornRun horn; ParticleSystem dragonFire; Light dragonLight; AudioSource dragonVoice; float dragonNext = 20, dragonFor; TowerLift pitLift; float pitDim = 1; Light pitLamp; readonly GameObject[] saltBits = new GameObject[7]; float saltClock; int saltGoal = -1; float bellSwing; int bellPulls = -1;
        static Vector3 HornManAt => Krakow.K3(2, Krakow.Horn + 0.02f, 165.9f); static readonly float[] HornYaw = { 270, 0, 90, 180 }; static readonly string[] HornFor = { "for the king", "for the fire brigade", "for the merchants", "for the bishop" };
        static Vector3 HornStand(int i) => Krakow.K3(i == 0 ? 1.5f : i == 1 ? 3.3f : i == 2 ? 6.25f : 5.4f, Krakow.Horn, i == 0 ? 163.8f : i == 1 ? 166.5f : i == 2 ? 163.8f : 162.4f);
        bool PitIn => CameraRig.Below && Abroad.Here != null && Abroad.Here.Id == "krakow"; int SaltsHeld { get { int n = 0; for (int i = 0; i < 7; i++) if ((Save.salts >> i & 1) != 0) n++; return n; } }

        void WireKrakow(Abroad.Land land)
        {
            var h = SpotThing(land.Root, "hornman", "Pan Stanisław, tower guard", new Aurelia.DoorSpot { Door = HornManAt, Stand = Krakow.K3(3.2f, Krakow.Horn, 164.8f), Face = -45, Ok = true }, new Vector3(1.2f, 2, 1));
            h.Add(new Act { Name = "Play the call", Minutes = 1, Trains = Skill.Creativity, Xp = 8, Anim = "idle", Blocked = s => horn != null ? "You're playing" : null, OnDone = l => l.HornGo() });
        }

        void KrakowTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "krakow" || !land.Built || land.Root == null) { if (hornBox != null || pitLift != null || hornMan != null || saltMan != null || dragonFire != null) KrakowGone(); return; }
            float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position; HornTick(land, me, dt); DragonTick(land, me, dt); PitTick(land, me, dt); BellTick(me, dt);
            void Stand(ref Avatar a, bool here, Vector3 at, float yaw, string model, int skin, int hair, int top, int bottom, string name) { float far = (me - at).magnitude; if (a == null && here && far < 70) { a = Avatar.Spawn(land.Root, model, skin, hair, top, bottom, name); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.Play("idle", false, true); } else if (a != null && (!here || far > 95)) Destroy(a.gameObject); }
            Stand(ref hornMan, true, HornManAt, 135, "Suit_Male", 1, 4, 3, 3, "Pan Stanisław"); Stand(ref saltMan, true, Krakow.TreasurerAt, 0, "OldClassy_Male", 0, 3, 7, 7, "The Treasurer");
        }

        void KrakowGone()
        {
            foreach (var a in new[] { hornMan, saltMan }) if (a != null) Destroy(a.gameObject); if (hornBox != null) Destroy(hornBox.gameObject); hornBox = null; hornHour = -1; if (horn != null) { horn = null; if (You.Mover == HornHold) You.Mover = null; } if (dragonFire != null) Destroy(dragonFire.gameObject); if (dragonLight != null) Destroy(dragonLight.gameObject);
            if (pitLift != null) { Rooftops.Decks.Remove(pitLift.Floor); if (pitLift.Cab != null) Destroy(pitLift.Cab.gameObject); if (pitLift.Riding) AirSounds.Ride("lift", 0); pitLift = null; CameraRig.Below = false; } pitDim = 1; if (pitLamp != null) Destroy(pitLamp.gameObject); for (int i = 0; i < 7; i++) { if (saltBits[i] != null) Destroy(saltBits[i]); saltBits[i] = null; } saltGoal = -1; bellPulls = -1;
        }

        // ---------- The call from the tower ----------

        class HornRun { public int Side; public float T = -1.4f, Off; public bool Stopped; public float Wait; }
        bool HornHold(Vector3 push, bool run, float dt) => horn != null;

        void HornGo()
        {
            if (horn != null || hornBox == null) return; if (Speed == 0) SetSpeed(1); You.ResetAll(); gunOut = false; horn = new HornRun(); You.Mover = HornHold; hornBox.Stop(); HornFace();
            string line = Save.hornBest == 0 ? "Seven hundred years ago he saw the Tatars and blew. The arrow took him in the throat, in the middle of a note. We stop where he stopped. Tap when the ring closes. Not before, and God help you, not after." : "Four windows. You know where it ends."; if (hornMan != null) NpcLine(hornMan, line, 9); else Hud.Say(line, Hud.Gold, 8);
            if (Save.hornBest == 0) horn.T = -7;
        }
        void HornFace() { var at = HornStand(horn.Side); You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, HornYaw[horn.Side], 0)); upLast = at; Rooftops.On = Krakow.HornDeck; Rooftops.Aloft = true; Rig.Yaw = HornYaw[horn.Side]; Rig.Snap(); You.Look.Play("idle"); }

        void HornTick(Abroad.Land land, Vector3 me, float dt)
        {
            if (hornBox == null) { var go = new GameObject("Trumpet"); go.transform.SetParent(land.Root, false); go.transform.position = Krakow.HornAt + Vector3.up * 1.6f; hornBox = go.AddComponent<AudioSource>(); hornBox.spatialBlend = 1; hornBox.rolloffMode = AudioRolloffMode.Linear; hornBox.minDistance = 30; hornBox.maxDistance = 330; hornBox.playOnAwake = false; hornBox.clip = Resources.Load<AudioClip>("PocketPet/Hejnal/hejnal"); }
            var h = horn; if (h == null)
            {
                // On every hour, day and night, he does it himself, and always breaks off in the same place.
                int hour = (int)Save.minute / 60; if (hour != hornHour) { bool first = hornHour < 0; hornHour = hour; if (!first && Speed > 0 && !hornBox.isPlaying && hornBox.clip != null) { hornBox.time = 0; hornBox.volume = 0.8f; hornBox.Play(); if (Flat(me - Krakow.HornAt).magnitude < 120 && Save.First("hejnal")) Hud.Say("Up in the tall tower, a trumpet. It stops in the middle of a note, and nobody on the square looks up.", Hud.Gold, 6); } }
                if (hornBox.isPlaying && hornBox.time >= HornBreak) hornBox.Stop(); return;
            }
            if (You.Mover != HornHold || InCar) { horn = null; hornBox.Stop(); if (You.Mover == HornHold) You.Mover = null; return; }
            var spot = HornStand(h.Side); You.transform.SetPositionAndRotation(spot, Quaternion.Euler(0, HornYaw[h.Side], 0)); upLast = spot; if (Speed == 0) return;
            if (h.Stopped) { if ((h.Wait -= dt) > 0) return; if (h.Side == 3) { HornPaid(); return; } h.Side++; h.T = -1.2f; h.Stopped = false; HornFace(); Hud.Say(HornFor[h.Side], Hud.Gold, 1.4f); return; }
            float was = h.T; h.T += dt; if (was < 0 && h.T >= 0) { h.T = 0; if (h.Side == 0) Hud.Say(HornFor[0], Hud.Gold, 1.4f); if (hornBox.clip != null) { hornBox.time = 0; hornBox.volume = 0.75f; hornBox.Play(); } } if (h.T < 0) return; if (hornBox.isPlaying && hornBox.time > 0.05f) h.T = hornBox.time;
            Save[Need.Energy] -= dt * 0.12f; if (h.T > HornBreak + 2.4f) { HornStop(); return; } JobButton("speaker", HornStop, Mathf.Clamp01(h.T / HornBreak), h.T > HornBreak - 2 ? Hud.Coral : Hud.Gold);
        }

        void HornStop()
        {
            var h = horn; if (h == null || h.Stopped || h.T < 0) return; hornBox.Stop(); float off = h.T - HornBreak, wide = Mathf.Abs(off); h.Off += Mathf.Min(wide, 2.4f); h.Stopped = true; h.Wait = 1.6f; Hud.Say(wide < 0.25f ? "The arrow." : wide < 0.7f ? off < 0 ? "A breath early." : "A breath late." : off < 0 ? "He was still alive then." : "He'd have been dead for a bar already.", wide < 0.7f ? Hud.Gold : Hud.Coral, 1.6f);
        }

        void HornPaid()
        {
            float off = horn.Off; horn = null; You.Mover = null; You.ResetAll(); Rooftops.On = Krakow.HornDeck; Rooftops.Aloft = true; upLast = You.transform.position; int mark = Mathf.RoundToInt(Mathf.Clamp01(1 - off / 5) * 100); bool best = mark > Save.hornBest; if (best) Save.hornBest = Mathf.Max(1, mark); Save[Need.Fun] += 10 + mark / 6; GainXp(Skill.Creativity, 10 + mark / 4); bool paid = Save.hornDay != Save.day; int pay = paid ? HornPay * mark / 100 : 0; Save.hornDay = Save.day; if (pay > 0) { Save.money += pay; Sfx("cash_rustle", 0.5f); }
            if (mark >= 85) { Sfx("jingle_skill", 0.6f); Toast("Four windows, " + mark + "%. Down on the square people looked at their watches" + (pay > 0 ? ", and the city paid $" + pay + "." : ".")); } else Toast("Four windows, " + mark + "%." + (pay > 0 ? " The city paid $" + pay + "." : "") + " He plays the next one himself.");
        }

        // ---------- The dragon ----------

        void DragonTick(Abroad.Land land, Vector3 me, float dt)
        {
            float far = Flat(me - Krakow.DragonAt).magnitude; if (far > 160) { if (dragonFire != null) { Destroy(dragonFire.gameObject); Destroy(dragonLight.gameObject); dragonFire = null; } return; }
            if (dragonFire == null)
            {
                dragonFire = Cloud("Dragon fire", Vector3.zero, land.Root, true, 160); { var see = dragonFire.main; see.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; } dragonFire.transform.SetPositionAndRotation(Krakow.DragonMouth, Quaternion.LookRotation(new Vector3(-1, 0.32f, -0.1f))); var m = dragonFire.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.95f); m.startSpeed = new ParticleSystem.MinMaxCurve(5, 9.5f); m.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.3f); m.gravityModifier = -0.12f; var e = dragonFire.emission; e.rateOverTime = 110; var sh = dragonFire.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 9; sh.radius = 0.12f; FadePuff(dragonFire, 0.35f, 1.7f, fireColors, new[] { (0f, 0f), (0.8f, 0.08f), (0.5f, 0.55f), (0f, 1f) });
                dragonLight = new GameObject("Dragon light").AddComponent<Light>(); dragonLight.transform.SetParent(land.Root, false); dragonLight.transform.position = Krakow.DragonMouth + new Vector3(-2, 0.4f, 0); dragonLight.type = LightType.Point; dragonLight.color = Shapes.Hex("#FF9A3A"); dragonLight.range = 18; dragonLight.intensity = 0; dragonLight.shadows = LightShadows.None; dragonFor = 0; dragonNext = 12;
            }
            if (dragonFor > 0) { dragonFor -= dt; if (dragonFor <= 0) { dragonFire.Stop(true, ParticleSystemStopBehavior.StopEmitting); if (dragonVoice != null) dragonVoice.Stop(); } } else if (Speed > 0 && (dragonNext -= dt) <= 0) DragonBreathe(); dragonLight.intensity = Mathf.MoveTowards(dragonLight.intensity, dragonFor > 0 ? 3 + Mathf.PerlinNoise(Time.time * 9, 0) * 1.5f : 0, dt * 14);
            if (dragonFor > 0 || InCar || Hud.Busy || ScoreOn || OnLadder || me.y > 2 || far > 9) return; JobButton("fire", () => { DragonBreathe(); if (Save.First("smok")) { Save[Need.Fun] += 20; Hud.Say("You texted a dragon. He answered.", Hud.Gold, 4); } else Save[Need.Fun] += 2; }, 0, Hud.Coral);
        }
        void DragonBreathe() { dragonFor = 3.4f; dragonNext = 75; dragonFire.Play(); float near = Mathf.Clamp01(1 - Flat(You.transform.position - Krakow.DragonAt).magnitude / 90); if (near <= 0) return; if (dragonVoice == null) { dragonVoice = dragonLight.gameObject.AddComponent<AudioSource>(); dragonVoice.playOnAwake = false; dragonVoice.loop = true; dragonVoice.clip = Resources.Load<AudioClip>("PocketPet/Audio/fire_loop"); } dragonVoice.volume = near * 0.8f; dragonVoice.pitch = 0.8f; if (dragonVoice.clip != null) dragonVoice.Play(); }

        // ---------- The salt ----------

        void PitTick(Abroad.Land land, Vector3 me, float dt)
        {
            var gate = Krakow.CageGate(true); float far = Flat(me - gate).magnitude; bool below = !InCar && me.y < -3 && far < 170; if (pitLift == null && far > 150) return;
            if (pitLift == null || pitLift.Cab == null)
            {
                if (pitLift != null) Rooftops.Decks.Remove(pitLift.Floor); var go = new GameObject("Cage"); go.transform.SetParent(land.Root, false); Krakow.Cage(go.transform); pitLift = new TowerLift { Which = 8, Cab = go.transform, Low = Krakow.Pit, High = 0, Y = 0, Pace = 5.5f, LowOn = Krakow.PitDeck, HighOn = null, At = y => Krakow.K3(Krakow.PitX, y, Krakow.PitZ), Gate = Krakow.CageGate }; pitLift.Floor = Rooftops.Add(new Rect(-99999, -99999, 1, 1), -9000, 1); Place(pitLift);
                pitLamp = new GameObject("Miner's lamp").AddComponent<Light>(); pitLamp.transform.SetParent(land.Root, false); pitLamp.type = LightType.Point; pitLamp.color = Shapes.Hex("#FFD9A0"); pitLamp.range = 24; pitLamp.intensity = 0; pitLamp.shadows = LightShadows.None;
            }
            bool rode = pitLift.Riding; if (!InCar) LiftTick(pitLift, dt);
            if (pitLift.Riding && !rode && !pitLift.Up && Save.pitDay != Save.day) { Save.pitDay = Save.day; if (CanBuy(Save, PitPrice)) Spend(PitPrice, "Salt mine ticket"); Hud.Say("Szczęść Boże. God give you luck, going down. It's only polite to say it back.", Hud.Gold, 5); }
            if (below != CameraRig.Below) CameraRig.Below = below; pitDim = Mathf.MoveTowards(pitDim, below ? 0.42f : 1, dt * 0.7f); if (pitDim < 0.999f) { RenderSettings.ambientSkyColor *= pitDim; RenderSettings.ambientEquatorColor *= pitDim; RenderSettings.ambientGroundColor *= pitDim; }
            float burn = saltGoal >= 0 ? Mathf.Lerp(0.5f, 1, saltClock / PitLamp) : 1; pitLamp.intensity = Mathf.MoveTowards(pitLamp.intensity, below ? 2.1f * burn : 0, dt * 3); pitLamp.range = 24 * burn; pitLamp.transform.position = me + Vector3.up * 1.9f + You.transform.forward * 0.5f;
            SaltTick(land, me, below, dt);
        }

        /// Seven clear crystals the Treasurer has lost count of. After that he hides one a day and lights a lamp.
        void SaltTick(Abroad.Land land, Vector3 me, bool below, float dt)
        {
            if (!below) { if (saltGoal >= 0) { saltGoal = -1; SaltShow(land); } return; } bool all = Save.salts == 127; if (saltGoal >= 0 && Speed > 0 && (saltClock -= dt) <= 0) { saltGoal = -1; SaltShow(land); Hud.Say("The lamp goes out. Somewhere in the dark somebody laughs, not unkindly.", Hud.Coral, 4); }
            if (Save.saltTalks > 0) SaltShow(land); if (Hud.Busy || pitLift.Riding || pitLift.Glide >= 0) return;
            for (int i = 0; i < 7; i++) { if (saltBits[i] == null || !saltBits[i].activeSelf || Flat(Krakow.Crystals[i] - me).magnitude > 1.9f) continue; int n = i; JobButton("ring", () => SaltTake(n), saltGoal >= 0 ? saltClock / PitLamp : 0, Hud.Gold); return; }
            if (Flat(Krakow.TreasurerAt - me).magnitude < 2.6f) { bool hunt = all && Save.saltDay != Save.day && saltGoal < 0; JobButton(hunt ? "light-bulb" : "speech-balloon", SaltTalk, 0, Hud.Gold); } else if (saltGoal >= 0) JobButton("light-bulb", null, saltClock / PitLamp, saltClock < 20 ? Hud.Coral : Hud.Gold);
        }

        void SaltShow(Abroad.Land land)
        {
            for (int i = 0; i < 7; i++)
            {
                if (saltBits[i] == null) { var go = new GameObject("Crystal").transform; go.SetParent(land.Root, false); go.position = Krakow.Crystals[i]; var k = new Kit(); var clear = Shapes.Glow(Shapes.Hex("#BFEFFF")); for (int j = 0; j < 6; j++) { float a = j * 1.05f; k.Tube(clear, new Vector3(Mathf.Cos(a) * 0.06f, 0, Mathf.Sin(a) * 0.06f), new Vector3(Mathf.Cos(a) * (0.14f + j % 3 * 0.05f), 0.28f + j % 3 * 0.14f, Mathf.Sin(a) * (0.14f + j % 3 * 0.05f)), 0.06f, 5, true, 0.015f); } k.Build(go, "Salt", false, true); saltBits[i] = go.gameObject; }
                bool on = Save.saltTalks > 0 && (Save.salts == 127 ? saltGoal == i : (Save.salts >> i & 1) == 0); if (saltBits[i].activeSelf != on) saltBits[i].SetActive(on);
            }
        }

        void SaltTalk()
        {
            Save.saltTalks++; string line; if (Save.salts != 127) line = Save.saltTalks == 1 ? "You can see me? Good. The tourists mostly can't. I count the salt. Seven clear ones are missing from my book, and I haven't left this gallery since 1690. Fetch them. They glow a little. So will your pockets." : (7 - SaltsHeld) + " still missing. One by the shaft, one in the queen's chapel, one by the lake, where the water makes it look green, and the rest in the old stores and by the wheel."; else if (Save.saltDay != Save.day) { Save.saltDay = Save.day; var d = new System.Random(Save.day * 31 + 7); saltGoal = d.Next(7); if ((Krakow.Crystals[saltGoal] - Krakow.TreasurerAt).magnitude < 25) saltGoal = (saltGoal + 1) % 4; saltClock = PitLamp; line = "I've hidden one again. A man gets bored. This lamp burns for " + (int)PitLamp + " seconds. Run."; } else line = "Once a day. I'm dead, not generous.";
            if (saltMan != null) NpcLine(saltMan, line, 8); else Hud.Say(line, Hud.Gold, 7); Sfx("ui_click_002", 0.4f);
        }

        void SaltTake(int i)
        {
            You.Look.Play("pickup"); Sfx("ui_confirmation_002", 0.5f); if (saltGoal == i) { saltGoal = -1; Save.money += SaltPay; Save[Need.Fun] += 10; GainXp(Skill.Fitness, 14); Sfx("cash_rustle", 0.5f); Toast("Found it with " + Mathf.CeilToInt(saltClock) + " seconds of lamp left. There's $" + SaltPay.ToString("N0") + " folded underneath, in very old notes that somehow work."); return; }
            Save.salts |= 1 << i; int have = SaltsHeld; Save[Need.Fun] += 6; GainXp(Skill.Creativity, 8); if (have < 7) { Toast("A clear crystal, warm as a hand. " + have + " of 7."); return; } int pay = Fence(SaltLast); Save.dirty += pay; Sfx("jingle_skill", 0.7f); Toast("All seven. The book closes by itself, and there's $" + pay.ToString("N0") + " in dirty cash in your bag. White gold, the old kings called it. He'll have a game for you every day now.");
        }

        // ---------- The big bell ----------

        void BellTick(Vector3 me, float dt)
        {
            if (Krakow.BellDeck == null || InCar || Hud.Busy || ScoreOn || OnLadder || Flat(me - Krakow.BellAt).magnitude > 6 || Mathf.Abs(me.y - Krakow.BellDeck.Y) > 1.5f) { bellPulls = -1; return; }
            if (bellPulls < 0) { bellPulls = 0; bellSwing = 0; } if (Save.bellDay == Save.day && bellPulls == 0) { JobButton("bell", () => Hud.Say("Once a day. The whole city thinks something happened.", Hud.Gold, 2.5f), 0, Hud.Gold); return; }
            bellSwing = (bellSwing + dt * 0.55f) % 1; bool ripe = bellSwing > 0.78f; JobButton("bell", BellPull, bellSwing, ripe ? Hud.Gold : Hud.Coral);
        }

        void BellPull()
        {
            if (bellPulls < 0) return; if (Save.First("zygmunt")) Hud.Say("Twelve and a half tons. Pull when the ring is full, let him swing back, pull again.", Hud.Gold, 4); if (bellSwing < 0.76f) { bellPulls = Mathf.Max(0, bellPulls - 1); Save[Need.Energy] -= 3; Sfx("ui_error_004", 0.4f); return; } bellPulls++; bellSwing = 0; Sfx("impactBell_heavy_000", 0.12f + bellPulls * 0.12f); You.Look.Play("pickup"); if (bellPulls < 7) return;
            bellPulls = 0; Save.bellDay = Save.day; Save[Need.Fun] += 24; Save[Need.Energy] -= 8; GainXp(Skill.Fitness, 40); Sfx("jingle_skill", 0.5f); Toast("Sigismund speaks. They say you can hear him thirty kilometers off. Touch the clapper with your left hand: you'll be lucky in love.");
        }

        // ---------- The tour ----------

        IEnumerator KrakowShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => Krakow.K3(x, y, z); yield return look("square-night", W(-150, 1.7f, 110), W(-20, 24, 160), 70, 21); yield return look("cloth-hall-inside", W(-85, 1.7f, 124), W(-85, 4, 190), 78, 12); yield return look("mary-inside", W(6, 1.7f, 152), W(50, 9, 152), 78, 12); yield return look("dragon-night", W(-214, 1.7f, -514), W(-206, 4, -526), 62, 21); yield return look("wawel-river", W(-256, 3, -610), W(-90, 26, -430), 58, 18); yield return look("plac-nowy-night", W(92, 1.7f, -398), W(120, 3, -380), 74, 21); yield return look("huta", W(640, 1.7f, -110), W(640, 10, 40), 70, 17);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } IEnumerator Until(Func<bool> done, float limit) { for (float t = 0; t < limit && !done(); t += Time.deltaTime) yield return null; } bool Free(Rooftops.Deck d, Vector3 p) { if (d == null || !d.Area.Contains(new Vector2(p.x, p.z))) return false; foreach (var b in d.Blocks) if (b.Contains(new Vector2(p.x, p.z))) return false; return true; }
            IEnumerator Stand(Vector3 p, float yaw, Rooftops.Deck on = null) { You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false; if (on == null) You.Place(p, yaw); else { p.y = on.Y; You.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); Rooftops.On = on; Rooftops.Aloft = true; } upLast = You.transform.position; Rig.Yaw = yaw; Rig.Snap(); Abroad.Stream(p, true); yield return Play(0.6f); }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); Save.minute = 11 * 60 + 5; int cash = Save.dirty, money = Save.money;
            for (int i = 0; i < 4; i++) test("window " + (i + 1) + " can be stood at", Free(Krakow.HornDeck, HornStand(i))); Save.hornBest = 0; Save.hornDay = -1; yield return Stand(W(4.8f, 0, 164.4f), 300, Krakow.HornDeck); test("the trumpeter's in his room", hornMan != null); yield return snap("2440-the-trumpeter", 0.1f); HornGo(); test("the trumpet is yours", horn != null); if (horn != null) { horn.T = -0.2f; for (int i = 0; i < 4; i++) { yield return Until(() => horn != null && !horn.Stopped && horn.T >= 0, 5); if (horn == null) break; if (hornBox.isPlaying) hornBox.time = HornBreak - 2; horn.T = HornBreak - 2; if (i == 0) yield return snap("2441-the-first-window", 0.05f); yield return Until(() => horn == null || horn.T >= HornBreak - 0.02f, 8); if (horn != null) horn.T = HornBreak; /* a test machine's frame is a second long */ HornStop(); } yield return Until(() => horn == null, 6); } test($"you stop where he stopped: {Save.hornBest}%", horn == null && Save.hornBest > 45);
            yield return Stand(W(-219, 0, -514), 140); yield return Play(0.4f); DragonBreathe(); yield return Play(1); test("the dragon breathes fire", dragonFire != null && dragonFire.particleCount > 20); yield return snap("2442-the-dragon", 0.05f);
            // Down to the salt, round the seven crystals, and a run with the lamp.
            Save.salts = 0; Save.saltTalks = 0; Save.saltDay = -1; var gate = Krakow.CageGate(true); yield return Stand(gate + Vector3.forward * 1.6f, 180); yield return Until(() => pitLift != null, 3); test("the cage is up", pitLift != null); if (pitLift == null) yield break; yield return snap("2443-the-cage", 0.1f); Go(pitLift, You.transform.position, pitLift.At(pitLift.Y), false); yield return Until(() => Rooftops.On == Krakow.PitDeck && !pitLift.Riding && pitLift.Glide < 0, 40); test($"down {-You.transform.position.y:0} m", Rooftops.On == Krakow.PitDeck && You.transform.position.y < -40); yield return snap("2444-the-bottom", 0.4f);
            yield return Stand(W(690, 0, -806), 180, Krakow.PitDeck); yield return Play(1.4f); yield return snap("2445-the-chapel", 0.1f); yield return Stand(W(662, 0, -826), 235, Krakow.PitDeck); yield return snap("2446-the-lake", 0.1f); yield return Stand(Krakow.TreasurerAt + new Vector3(0, 0, -2 + 4), 180, Krakow.PitDeck); test("somebody's counting", saltMan != null); SaltTalk(); yield return snap("2447-the-treasurer", 0.2f);
            for (int i = 0; i < 7; i++) { bool reach = false; foreach (var o in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) reach |= Free(Krakow.PitDeck, Krakow.Crystals[i] + o * 1.2f); test("crystal " + (i + 1) + " can be reached", reach); SaltTake(i); } test("the book is closed", Save.salts == 127); SaltTalk(); test("a lamp is lit", saltGoal >= 0); if (saltGoal >= 0) { int g = saltGoal; yield return Play(0.3f); test("one crystal glows", saltBits[g] != null && saltBits[g].activeSelf); SaltTake(g); }
            yield return Stand(Krakow.CageGate(false) + Vector3.back * 0.8f, 0, Krakow.PitDeck); Go(pitLift, You.transform.position, pitLift.At(pitLift.Y), false); yield return Until(() => Rooftops.On == null && !pitLift.Riding && pitLift.Glide < 0, 40); test("and back up to the day", Mathf.Abs(You.transform.position.y) < 0.5f && Town.Walkable(You.transform.position)); yield return Play(1.5f); test("the light's back", !CameraRig.Below && pitDim > 0.99f);
            Save.bellDay = -1; if (Krakow.BellDeck != null) { yield return Stand(Krakow.BellAt, 180, Krakow.BellDeck); test("you can stand by the bell", Free(Krakow.BellDeck, Krakow.BellAt)); yield return snap("2448-sigismund", 0.1f); for (int i = 0; i < 7; i++) { bellSwing = 0.9f; BellPull(); yield return null; } test("the bell rings", Save.bellDay == Save.day); } Save.dirty = cash; Save.money = money; Save.hornBest = 0; Save.salts = 0; Save.saltTalks = 0; Rooftops.On = null; Rooftops.Aloft = false; You.ResetAll();
        }
    }
}
