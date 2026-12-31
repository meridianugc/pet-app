using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace PocketPet
{
    /// The first mission of the armored suit story. You ride to the salt mine at night, beside the driver of the second truck of
    /// three. The road blows up under the first, you fight with a borrowed rifle, you go down, and a bag goes over your head.
    public partial class Life
    {
        Workplace road; bool roadFight, roadOver; public bool OnConvoy => road != null;

        /// One truck of the convoy.
        class Hauler
        {
            public Transform Root; public readonly List<(Transform t, float way)> Wheels = new List<(Transform, float)>(); public float Turn, Drop, Roll;
            /// On the road at z, nose along it. turn, roll and drop come on top when it's been hit.
            public void To(Workplace road, float z, float shake)
            {
                Vector3 a = road.RoadAt(z - 1.9f), b = road.RoadAt(z + 1.9f); var p = (a + b) / 2; float moved = Root.position.z - p.z;
                float bump = shake * (Mathf.PerlinNoise(z * 0.55f, 3) - 0.5f), tip = shake * (Mathf.PerlinNoise(z * 0.4f, 9) - 0.5f), lean = shake * (Mathf.PerlinNoise(z * 0.31f, 15) - 0.5f);
                Root.SetPositionAndRotation(p + Vector3.up * (bump * 0.05f - Drop), Quaternion.LookRotation(b - a) * Quaternion.Euler(tip * 1.6f, Turn, lean * 2.2f + Roll)); if (Mathf.Abs(moved) < 5) foreach (var (t, way) in Wheels) t.Rotate(-moved / 0.57f * Mathf.Rad2Deg * way, 0, 0, Space.Self);
            }
        }

        Hauler MakeHauler()
        {
            var h = new Hauler { Root = new GameObject("Truck").transform }; h.Root.SetParent(road.transform, false); WarProps.Put("guntruck", h.Root);
            foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { 1.9f, -1.85f }) { var hub = new GameObject("Hub").transform; hub.SetParent(h.Root, false); hub.localPosition = new Vector3(s * 1.12f, 0.57f, z); hub.localRotation = Quaternion.Euler(0, s < 0 ? 180 : 0, 0); var w = WarProps.Put("truckwheel", hub); h.Wheels.Add((w, s < 0 ? -1 : 1)); }
            return h;
        }

        /// Two round lamps on a truck: white in front, red behind.
        static void HaulerLamps(Hauler h, Material white, Material red)
        {
            foreach (int s in new[] { -1, 1 }) { var k = new Kit(); k.Tube(white, new Vector3(s * 0.92f, 1.28f, 3.18f), new Vector3(s * 0.92f, 1.28f, 3.24f), 0.085f, 14); k.Tube(red, new Vector3(s * 1.0f, 1.22f, -3.24f), new Vector3(s * 1.0f, 1.22f, -3.28f), 0.06f, 12); var g = new GameObject("Lamps"); g.transform.SetParent(h.Root, false); k.Build(g.transform, "Lamps", false, false); }
        }

        /// The driver's hands stay on the wheel.
        public class AtTheWheel : MonoBehaviour
        {
            public Avatar Who; public Transform Truck, Helm; readonly RiderRig rig = new RiderRig(); bool found;
            void LateUpdate() { if (Who == null || Who.Limp || Helm == null) return; if (!found) { found = true; rig.Find(Who); } foreach (int s in new[] { -1, 1 }) rig.Hand(s, Truck, Helm.TransformPoint(new Vector3(s * 0.195f, 0.07f, -0.01f))); }
        }

        static readonly Who Bram = new Who { Id = "bram", Name = "Bram Oster", Model = "Casual2_Male", Skin = 1, Hair = 3, Top = 111, Bottom = 111, Color = "#8A7A4F", Voice = 3, Pitch = 0.92f, Rate = 0.98f };

        /// If anything about the ride breaks, the story goes on in the mine instead of staying dark.
        IEnumerator RoadOrNot()
        {
            var run = new Stack<IEnumerator>(); run.Push(TheRoad());
            while (run.Count > 0)
            {
                var top = run.Peek(); bool more; try { more = top.MoveNext(); } catch (Exception e) { Debug.LogException(e); if (curtain != null) { curtain.color = Color.black; curtain.gameObject.SetActive(true); } CloseScene(); CloseRoad(); Pit.next = 1; yield break; }
                if (!more) { run.Pop(); continue; } if (top.Current is IEnumerator deeper) { run.Push(deeper); continue; } yield return top.Current;
            }
        }

        /// Dark until the mine takes over.
        IEnumerator TheRoad()
        {
            var made = new List<UnityEngine.Object>(); roadOver = roadFight = false; road = deployMap = Workplace.Build(transform, "road", new Vector3(4800, 0, 640)); Deployed = true; WarLight.Begin(true); WarLight.Moon = 2.6f; You.ResetAll(); You.Grid = road.Grid; Save.hp = Mathf.Max(Save.hp, 80); for (int i = 0; i < 3; i++) yield return null;
            Material Lit(Color c) { var m = new Material(Shapes.Glow(c)); made.Add(m); return m; } Material white = Lit(new Color(1, 0.94f, 0.8f)), red = Lit(new Color(0.9f, 0.08f, 0.04f)), white1 = Lit(new Color(1, 0.94f, 0.8f)), red1 = Lit(new Color(0.9f, 0.08f, 0.04f));
            Hauler first = MakeHauler(), mine_ = MakeHauler(), last = MakeHauler(); HaulerLamps(first, white1, red1); HaulerLamps(mine_, white, red); HaulerLamps(last, white, red);
            var cabin = WarProps.Put("truckcabin", mine_.Root); var helm = new GameObject("Helm").transform; helm.SetParent(mine_.Root, false); helm.localPosition = new Vector3(-0.5f, 1.80f, 0.50f); helm.localRotation = Quaternion.Euler(-28.6f, 0, 0); var turning = WarProps.Put("truckhelm", helm);
            var bram = Avatar.Spawn(mine_.Root, Bram.Model, Bram.Skin, Bram.Hair, Bram.Top, Bram.Bottom, Bram.Name); bram.transform.localPosition = new Vector3(-0.52f, 1.49f + Sim.SitLift, -0.10f); bram.transform.localRotation = Quaternion.identity; bram.Freeze("sitdown"); var hold = bram.gameObject.AddComponent<AtTheWheel>(); hold.Who = bram; hold.Truck = mine_.Root; hold.Helm = turning;
            var dash = new GameObject("Dash light").AddComponent<Light>(); dash.transform.SetParent(mine_.Root, false); dash.transform.localPosition = new Vector3(-0.1f, 2.15f, 0.55f); dash.type = LightType.Point; dash.range = 2.6f; dash.intensity = 0.42f; dash.color = new Color(1, 0.74f, 0.46f); dash.shadows = LightShadows.None;
            var motor = mine_.Root.gameObject.AddComponent<AudioSource>(); motor.clip = AirSounds.Clip("under_ride_tug"); motor.loop = true; motor.spatialBlend = 0; motor.volume = 0; motor.pitch = 0.82f; motor.Play(); var wind = mine_.Root.gameObject.AddComponent<AudioSource>(); wind.clip = AirSounds.Clip("under_vent"); wind.loop = true; wind.spatialBlend = 0; wind.volume = 0; wind.Play();
            You.Look.gameObject.SetActive(false); OpenScene(); foreach (Transform c in scene_) if (c.name == "Bar") c.gameObject.SetActive(false);

            // ---------- The ride ----------
            const float Stop = 116, Gap = 23; float z = -560, speed = 11.5f, yaw = 6, pitch = 4, firstZ = z + Gap, lastZ = z - Gap, shake = 1, jolt = 0; Vector2 from = default; bool drag = false; float dragged = 0; Vector3 seat = new Vector3(0.52f, 2.24f, -0.02f);
            roadLookAt = null; void Look()
            {
                if (roadLookAt is Vector2 turn) { yaw = turn.x; pitch = turn.y; }
                if (Input.GetMouseButtonDown(0)) { drag = true; from = Input.mousePosition; dragged = 0; } if (Input.GetMouseButtonUp(0)) { drag = false; if (dragged > 14) skip = false; }
                if (drag) { Vector2 now = Input.mousePosition; var d = (now - from) * (100f / Screen.height); dragged += (now - from).magnitude; from = now; yaw = Mathf.Clamp(yaw + d.x, -150, 105); pitch = Mathf.Clamp(pitch - d.y, -38, 52); }
            }
            void Drive(float dt)
            {
                if (dt <= 0) return; z += speed * dt; road.RoadAround(z); first.To(road, firstZ, speed > 1 ? 1 : 0); mine_.To(road, z, shake); last.To(road, lastZ, shake); float bend = Workplace.RoadWay(z + 9).x - 2 * Workplace.RoadWay(z + 4.5f).x + Workplace.RoadWay(z).x; turning.localRotation = Quaternion.Slerp(turning.localRotation, Quaternion.Euler(0, 0, -bend * 75 + (Mathf.PerlinNoise(z * 0.2f, 1) - 0.5f) * 9), dt * 5);
                motor.volume = Mathf.MoveTowards(motor.volume, 0.30f, dt * 0.2f); wind.volume = Mathf.MoveTowards(wind.volume, 0.16f, dt * 0.1f); motor.pitch = 0.62f + speed * 0.018f + 0.02f * Mathf.PerlinNoise(z * 0.06f, 0); You.transform.position = mine_.Root.position;
            }
            void Lamps(bool burning)
            {
                var r = mine_.Root; WarLight.MoveLamp(0, r.TransformPoint(new Vector3(-0.15f, 2.02f, 0.45f)), 2.6f, new Color(1, 0.70f, 0.40f) * 0.42f, true); WarLight.Headlight(r.TransformPoint(new Vector3(0, 1.35f, 3.3f)), (r.forward * 14 - r.up * 0.9f).normalized, 70, 4.2f);
                WarLight.MoveLamp(1, first.Root.TransformPoint(new Vector3(0, 1.0f, burning ? 0.5f : 9.5f)) + Vector3.up * (burning ? 1.6f : 0.4f), burning ? 26 : 13, burning ? new Color(1, 0.46f, 0.14f) * 2.5f : new Color(1, 0.94f, 0.8f) * 0.8f, !burning); WarLight.MoveLamp(2, first.Root.TransformPoint(new Vector3(0, 0.9f, -4.2f)), 5, burning ? Color.black : new Color(1, 0.06f, 0.03f) * 0.35f, true); WarLight.MoveLamp(3, last.Root.TransformPoint(new Vector3(0, 0.9f, 7.5f)), 12, new Color(1, 0.94f, 0.8f) * 0.7f, true);
            }
            void Eyes()
            {
                var r = mine_.Root; var e = r.TransformPoint(seat) + Vector3.up * ((Mathf.PerlinNoise(Time.time * 2.3f, 4) - 0.5f) * 0.018f * shake) + Random.insideUnitSphere * jolt * 0.05f; var q = r.rotation * Quaternion.Euler(pitch, yaw, 0); EyeFrom(e, e + q * Vector3.forward * 10, 64); Rig.Cam.nearClipPlane = 0.05f; Rig.Focus = r.position;
            }
            IEnumerator Ride(IEnumerator talk)
            {
                var run = new Stack<IEnumerator>(); run.Push(talk); while (run.Count > 0)
                {
                    float dt = Mathf.Min(Time.deltaTime, 0.1f); Look(); firstZ += speed * dt; lastZ += speed * dt; Drive(dt); Lamps(false); Eyes();
                    for (int guard = 0; guard < 20 && run.Count > 0; guard++) { var top = run.Peek(); if (!top.MoveNext()) { run.Pop(); continue; } if (top.Current is IEnumerator deeper) { run.Push(deeper); continue; } break; }
                    yield return null;
                }
            }
            IEnumerator B(string line) { yield return Tell(Bram, line, null); } IEnumerator I(string line) { yield return Tell(Me, line, null); } void Glance(float to) => bramLook = to;
            IEnumerator Talk()
            {
                yield return PitWait(2.4f); yield return B("Forty more minutes of nothing, then the mine. You want the radio?"); yield return I("What does it play?"); yield return B("Static. It's better than the songs."); yield return PitWait(1.6f); Glance(28);
                yield return B("So you're the pump person. They flew you across the world for a pump?"); yield return I("It's a good pump."); yield return B("My wife says that about me."); Glance(0); yield return PitWait(1.8f);
                yield return B("See the white stones? People paint them so drivers stay on the road. One stone for every driver who didn't."); yield return PitWait(1.4f); yield return I("Who runs a salt mine all the way out here?"); yield return B("Mister Dray. Polite man. Pays on time. Never raises his voice."); Glance(24);
                yield return B("I drive in with empty trucks and I drive out with full ones. Nobody says what's under the sheets, and I don't lift them."); Glance(0); yield return PitWait(1.2f);
            }
            StartCoroutine(Lift(1.4f)); IEnumerator Lift(float s) { yield return null; yield return Curtain(0, s); }
            StartCoroutine(BramLooks(bram)); yield return Ride(Talk());
            // The same road again: whole laps are taken off, and nothing you can see changes.
            float over = Stop - z; int laps = Mathf.FloorToInt((over - 60) / Workplace.RoadD); z += laps * Workplace.RoadD; firstZ += laps * Workplace.RoadD; lastZ += laps * Workplace.RoadD; foreach (var h in new[] { first, mine_, last }) h.Root.position += Vector3.forward * laps * Workplace.RoadD;
            IEnumerator Wait_() { while (z < Stop - 14 - speed * 5.6f) yield return null; } yield return Ride(Wait_());
            Shout(Bram, "That's wrong. There's always a fire at the checkpoint. The old man never lets it..."); IEnumerator Close() { while (z < Stop - 14) yield return null; } yield return Ride(Close());

            // ---------- The blast ----------
            Voice.Stop(); var at = first.Root.position + first.Root.forward * 1.5f; Blow(at, 5, 0, false, 1.9f); WarLight.Flash(at + Vector3.up, 60, 30, 0.35f); white1.color = red1.color = Color.black; Flames.Burn(first.Root.position + Vector3.up * 1.7f, 1.1f, 99999, false, first.Root); jolt = 1; float was = speed; Shout(Bram, "CONTACT! Hold on! HOLD ON!"); Glance(0);
            for (float t = 0; z < Stop - 0.6f && t < 4; t += Time.deltaTime)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); Look(); speed = Mathf.Max(1.2f, speed - was * dt * 0.42f); firstZ = Mathf.MoveTowards(firstZ, 139, dt * 8); first.Turn = Mathf.MoveTowards(first.Turn, -34, dt * 42); first.Roll = Mathf.MoveTowards(first.Roll, 11, dt * 14); first.Drop = Mathf.MoveTowards(first.Drop, 0.12f, dt * 0.3f); lastZ = Mathf.MoveTowards(lastZ, 96, dt * 9); jolt = Mathf.Max(0, jolt - dt * 0.7f); mine_.Turn = Mathf.MoveTowards(mine_.Turn, 12, dt * 7); Drive(dt); Lamps(true); Eyes(); yield return null;
            }
            speed = 0; shake = 0; var under = mine_.Root.TransformPoint(new Vector3(-1.1f, 0.2f, 2.6f)); Blow(under, 4, 0, false, 1.6f); WarLight.Flash(under + Vector3.up, 30, 40, 0.3f); Sfx("glass_break", 0.9f); Haptics.Hit(1); jolt = 1;
            for (float t = 0; t < 0.34f; t += Time.deltaTime) { mine_.Roll = Mathf.Lerp(0, -9, t / 0.3f); mine_.Drop = -0.35f * Mathf.Sin(t / 0.34f * Mathf.PI); mine_.Turn = Mathf.Lerp(12, 27, t / 0.34f); firstZ = Mathf.MoveTowards(firstZ, 139, Time.deltaTime * 8); Drive(0.0001f); Lamps(true); Eyes(); yield return null; }
            Voice.Stop(); subText.text = subName.text = ""; yield return Curtain(1, 0.06f); motor.Stop(); wind.Stop(); mine_.Roll = 7; mine_.Drop = 0.05f; mine_.Turn = 27; z = Stop; first.Turn = -34; first.Roll = 11; first.Drop = 0.12f; firstZ = 139; lastZ = 96; last.Turn = -21; Drive(0.0001f); Lamps(true); foreach (var h in new[] { first, last }) h.To(road, h == first ? firstZ : lastZ, 0); mine_.To(road, z, 0); red.color = new Color(0.5f, 0.04f, 0.02f); dash.enabled = false;
            Flames.Burn(mine_.Root.TransformPoint(new Vector3(-0.6f, 1.6f, 2.5f)), 0.35f, 99999, false, mine_.Root); subText.text = subName.text = ""; var lying = AirSounds.Clip("suit_breath"); if (lying != null) PlayClip(lying, 0.6f); yield return PitWait(2.6f); yield return Tell(Bram, "Out. Get out. My rifle's by your feet. Take it, I can't feel my hands.", null);

            // ---------- The fight ----------
            var blocks = new List<Rect>(); void Block(Hauler h) { for (float l = -2.6f; l <= 2.7f; l += 0.66f) for (float w = -0.8f; w <= 0.85f; w += 0.8f) { var p = h.Root.TransformPoint(new Vector3(w, 0, l)); blocks.Add(new Rect(p.x - 0.5f, p.z - 0.5f, 1.0f, 1.0f)); } } Block(first); Block(mine_); Block(last); road.RoadBlocks(blocks);
            CloseScene(); You.Look.gameObject.SetActive(true); var spot = RoadStand(mine_.Root.TransformPoint(new Vector3(2.3f, 0, -0.4f))); You.ResetAll(); You.Place(spot, 14); DeployCamera(14); int rifle = GunKey("m4a1"); if (!Save.guns.Contains(rifle)) { Save.guns.Add(rifle); Save.armyIssued = rifle; } Save.gun = rifle; mag = -1; magGun = -1; gunOut = true; Save.hp = 90; roadFight = true; float began = Time.time, next = Time.time + 1.2f; int wave = 0; Goal("shield", "Hold them off"); StartCoroutine(Lift(0.8f));
            while (!roadOver)
            {
                float now = Time.time - began; Lamps(true); You.Cap = 1; if (now < 18) Save.hp = Mathf.Max(Save.hp, 34); if (!gunOut && Hud.Walking && !Hud.Busy) gunOut = true; int up = foes.FindAll(f => f.Team == 2 && f.Active).Count;
                if (Time.time > next && up < 7) { int many = Mathf.Min(2 + wave / 2, 4); for (int i = 0; i < many; i++) RoadFoe(wave % 3 == 2, i); next = Time.time + Mathf.Max(5, 10 - wave); wave++; if (wave == 1) Hud.Say("Bram: They're coming down off the rocks!", Hud.Gold, 3); else if (wave == 4) Hud.Say("Bram: There's too many. There's too many of them.", Hud.Gold, 3); }
                // Nobody wins this one. Past a minute and a quarter somebody has got round behind you.
                if (now > 75) { Sfx("punch_big", 1); Haptics.Hit(1); Jar(14); break; }
                yield return null;
            }

            // ---------- Down ----------
            yield return Curtain(1, 0.12f); roadFight = false; StoryChip(false); firing = gunOut = false; ClearFoes(); Gore.Clean(You.Look); Save.hp = 60; ReturnIssuedGun(); You.ResetAll(); var lie = RoadStand(You.transform.position); lie.y = 0; You.Look.gameObject.SetActive(false); OpenScene();
            var toFire = Flat(first.Root.position - lie).normalized; var men = new List<Avatar>(); var guns = new List<GameObject>(); for (int i = 0; i < 2; i++)
            {
                var a = Avatar.Spawn(road.transform, MilitiaModels[i % MilitiaModels.Length], 2 + i, i, i == 0 ? 106 : 103, 103, "Ash Column"); ArmyKit.Hat(a, ArmyKit.Scarf, i == 0 ? "ScarfBlack" : "ScarfSand"); a.transform.position = RoadStand(lie + toFire * (6.5f + i * 1.3f) + Right(toFire) * (i == 0 ? -0.5f : 1.2f)); a.transform.rotation = Quaternion.LookRotation(-toFire); men.Add(a); var g = Arms.Make(road.transform, GunKey("ak47")); var hh = g.AddComponent<GunHold>(); hh.Hand = a.Hand; hh.Owner = a.transform; guns.Add(g);
            }
            var bag = Bag(made); var how = lie + Vector3.up * 0.22f; IEnumerator Boots()
            {
                for (float t = 0; t < 30; t += Time.deltaTime)
                {
                    if (road == null) yield break;
                    for (int i = 0; i < 2; i++) { var a = men[i]; var goal = lie + toFire * (i == 0 ? 2.0f : 3.2f) + Right(toFire) * (i == 0 ? -0.25f : 0.8f); var to = Flat(goal - a.transform.position); if (to.magnitude > 0.08f) { a.transform.position += Vector3.ClampMagnitude(to.normalized * 1.25f * Time.deltaTime, to.magnitude); a.Play("walk", false, true); } else a.Play("idle", false, true); }
                    Lamps(true); var sway = new Vector3(Mathf.Sin(t * 0.9f) * 0.02f, Mathf.Sin(t * 1.7f) * 0.012f, 0); EyeFrom(how + sway, how + toFire * 5 + Vector3.up * Mathf.Lerp(0.5f, 2.9f, Mathf.SmoothStep(0, 1, (t - 3.5f) / 3)), 58); Rig.Cam.transform.Rotate(0, 0, 15 + Mathf.Sin(t * 0.7f) * 2, Space.Self); yield return null;
                }
            }
            var boots = StartCoroutine(Boots()); if (lying != null) PlayClip(lying, 0.7f); yield return Curtain(0, 1.5f); yield return PitWait(2.6f);
            var one = new Who { Name = "A voice", Voice = 3, Pitch = 0.76f, Rate = 0.92f, Color = "#5E2E2A" }; var two = new Who { Name = "Another voice", Voice = 1, Pitch = 0.95f, Rate = 1, Color = "#5E2E2A" };
            yield return Tell(two, "This one's still breathing.", null); yield return Tell(one, "Look at the hands. That's no soldier. That's somebody who fixes things.", null); yield return Tell(one, "Mister Dray pays double for those.", null);
            AirSounds.Under("cloth", 0.9f); for (float t = 0; t < 1; t += Time.deltaTime / 0.55f) { bag.anchoredPosition = new Vector2(0, Mathf.Lerp(1400, 0, 1 - (1 - t) * (1 - t))); yield return null; } bag.anchoredPosition = Vector2.zero; Haptics.Hit(0.5f); if (lying != null) PlayClip(lying, 0.9f);
            yield return PitWait(1.2f); Sfx("body_drag", 0.7f); yield return PitWait(1.6f); Sfx("car_door", 0.8f); yield return Tell(Me, "I counted eleven turns. After that the road only went down.", null); yield return Curtain(1, 1.2f); StopCoroutine(boots); CloseScene(); foreach (var g in guns) Destroy(g);
            CloseRoad(); foreach (var m in made) if (m != null) Destroy(m); yield return null; Pit.next = 1;
        }

        /// Said while something else is going on: it stays up until the next line or the next cut.
        void Shout(Who w, string line) { Voice.Say(line, w.Her, w.Voice, w.Pitch, w.Rate, 1, true); subName.text = w.Name; subName.color = Hud.Gold; subText.text = line; }

        float bramLook;
        /// He turns his head to you now and then.
        IEnumerator BramLooks(Avatar b) { bramLook = 0; float k = 0; while (b != null) { k = Mathf.MoveTowards(k, bramLook, Time.deltaTime * 60); b.LookAt = bramLook > 1 && !roadFight ? You.Head : (Vector3?)null; yield return null; } }

        /// The nearest place on the road where somebody can stand.
        Vector3 RoadStand(Vector3 p) { p.y = 0; for (float r = 0; r < 6; r += 0.25f) for (int i = 0; i < 16; i++) { var q = p + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward * r; if (road.Grid.Stand(q, 0.32f)) return q; } return p; }

        void RoadFoe(bool behind, int i)
        {
            float zz = behind ? Random.Range(91f, 93.5f) : Random.Range(142f, 146f); var mid = road.RoadAt(zz); mid.y = 0; var at = RoadStand(mid + Vector3.right * ((i % 2 == 0 ? -1 : 1) * Random.Range(2.2f, 5)));
            var f = SpawnFoe(2, at, Random.value < 0.8f ? GunKey("ak47") : GunKey("pkm"), 70, true, new[] { 1, 103, 106 }[Random.Range(0, 3)], 103, "Ash Column"); ArmyKit.Hat(f.Body, ArmyKit.Scarf, Random.value < 0.6f ? "ScarfSand" : "ScarfBlack");
        }

        /// Rough sacking right over your eyes: a little light comes through the weave.
        RectTransform Bag(List<UnityEngine.Object> made)
        {
            const int N = 96; var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; made.Add(t); var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float u = Mathf.Abs(Mathf.Repeat(x, 8) - 3.5f) / 4, v = Mathf.Abs(Mathf.Repeat(y, 8) - 3.5f) / 4; bool over = ((x / 8 + y / 8) & 1) == 0; float hi = over ? 1 - u * u : 1 - v * v, hole = u > 0.8f && v > 0.8f ? 1 : 0, n = Mathf.PerlinNoise(x * 0.31f, y * 0.27f); px[y * N + x] = new Color(0.115f * hi * (0.6f + 0.7f * n), 0.082f * hi * (0.6f + 0.7f * n), 0.05f * hi * (0.6f + 0.7f * n), hole > 0 ? 0.62f : 0.975f); }
            t.SetPixels32(px); t.Apply(true); var r = Ui.Rect("Bag", scene_); Ui.Stretch(r, -60, -60, -60, -60); var pic = r.gameObject.AddComponent<RawImage>(); pic.texture = t; pic.raycastTarget = false; pic.uvRect = new Rect(0, 0, 26, 12); r.SetAsFirstSibling(); r.anchoredPosition = new Vector2(0, 1400); return r;
        }

        /// Gone down out there. It's in the story, so there's no doctor and no bill.
        void RoadDown() { roadOver = true; Save.hp = Mathf.Max(Save.hp, 40); }

        void CloseRoad()
        {
            roadFight = false; ClearFoes(); Deployed = false; gunOut = firing = false; reloadUntil = 0; ReturnIssuedGun(); WarLight.Headlight(default, default, 1, 0); WarLight.End(); StoryChip(false); FightMap.Exact = null; TakeDown(ref road); deployMap = null; WarProps.Free(); You.Look.gameObject.SetActive(true); You.ResetAll(); Resources.UnloadUnusedAssets();
        }
    }
}
