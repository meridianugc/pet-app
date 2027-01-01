using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The museum by day and by night. By day you look at the pictures. From 8 in the evening to 6 the guards walk their
    /// rounds with flashlights, and beams cross the gallery that blink out for a moment now and then. Take a picture off
    /// the wall, get out and far enough away, and a buyer who asks nothing pays in cash. The gallery is in CityParisMuseum.cs.
    public partial class Life
    {
        class ArtGuard { public Avatar Body; public Vector3 A, B, Place; public bool Back; public float Wary, Wait, Look; public GameObject Torch; }
        class Beam { public float X, At; public GameObject Go; public bool On; }
        readonly List<ArtGuard> artGuards = new List<ArtGuard>(); readonly List<Avatar> artVisitors = new List<Avatar>(); readonly List<Beam> artBeams = new List<Beam>(); readonly List<Paris.Painting> artLoot = new List<Paris.Painting>();
        bool artNight, artAlarm, artHere; float artLastX, artCaught, artRing, artHint; Light artRed;

        const int ArtShare = 9;         // percent of what it's worth, from a buyer who asks nothing
        static int ArtPay(Paris.Painting p) => p.Worth * ArtShare / 100;
        bool MuseumShut => Save.minute >= 20 * 60 || Save.minute < 6 * 60;

        void WireMuseum(Abroad.Land land)
        {
            artLoot.Clear(); artHere = false; artAlarm = false;
            foreach (var painting in Paris.Paintings)
            {
                var p = painting; var back = Quaternion.Euler(0, p.Yaw, 0) * Vector3.back; var stand = new Vector3(p.At.x, 0, p.At.z) + back * 1.1f;
                var t = SpotThing(land.Root, "art" + p.Name, p.Name, new Aurelia.DoorSpot { Door = new Vector3(p.At.x, 0, p.At.z), Stand = stand, Face = p.Yaw, Ok = true }, new Vector3(2, 4.6f, 0.8f));
                t.Add(new Act { Name = "Look at it for a while", Minutes = 10, Main = Need.Fun, Gain = 14, Trains = Skill.Creativity, Xp = 15, Anim = "idle", Line = p.Name + ", by " + p.By + ".", Blocked = s => ArtGone(p) ? "There's a pale patch on the wall where it hung" : null });
                t.Add(new Act { Name = "Take it off the wall", Minutes = 1, Anim = "pickup", Blocked = s => ArtGone(p) ? "It's already gone" : !MuseumShut ? "Far too many people about. Come back after 8 in the evening" : artLoot.Count >= 3 ? "Your arms are full" : null, OnDone = l => l.TakeArt(p) });
                p.Go.SetActive(!ArtGone(p));
            }
        }

        bool ArtGone(Paris.Painting p) => Save.artGone.Contains(p.Name) || artLoot.Contains(p);

        void TakeArt(Paris.Painting p)
        {
            if (ArtGone(p) || !artHere) return; artLoot.Add(p); p.Go.SetActive(false); Sfx("impactGeneric_light_002", 0.5f);
            if (p.Worth > 1000000) ArtAlarm("A plate behind the frame clicked."); else Hud.Say("Out of the frame and under your coat. Now out of here.", Hud.Gold, 3);
        }

        void ArtAlarm(string why)
        {
            if (artAlarm) return; artAlarm = true; artRing = 0; Hud.Say(why + " Run!", Hud.Coral, 3); foreach (var g in artGuards) g.Wary = 1; if (artGuards.Count > 0) NpcLine(artGuards[0].Body, "Arrêtez-vous ! Au voleur !", 2.5f);
        }

        void MuseumLeave()
        {
            if (!artHere) return; artHere = false; artAlarm = false; foreach (var g in artGuards) if (g.Body != null) Destroy(g.Body.gameObject); foreach (var v in artVisitors) if (v != null) Destroy(v.gameObject); foreach (var b in artBeams) if (b.Go != null) Destroy(b.Go); if (artRed != null) Destroy(artRed.gameObject); artGuards.Clear(); artVisitors.Clear(); artBeams.Clear();
        }

        void MuseumTick(float dt)
        {
            // Insurance is a wonderful thing: a week later there's something on every nail again.
            if (Save.artGone.Count > 0 && Save.day - Save.artDay >= 7) { Save.artGone.Clear(); foreach (var p in Paris.Paintings) if (p.Go != null && !artLoot.Contains(p)) p.Go.SetActive(true); }
            var room = Paris.Gallery; var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position; var c = room.center; float away = Mathf.Max(Mathf.Abs(me.x - c.x) - room.width / 2, Mathf.Abs(me.z - c.y) - room.height / 2);
            if (artLoot.Count > 0 && away > 130) { SellArt(); if (artHere) MuseumLeave(); return; }
            if (away > 150) { MuseumLeave(); return; }
            if (away > 90 && !artHere) return;
            if (artHere && artNight != MuseumShut && artLoot.Count == 0 && !artAlarm) MuseumLeave();
            if (!artHere) OpenMuseum();
            bool inside = room.Contains(new Vector2(me.x, me.z)) && !InCar;
            foreach (var g in artGuards) if (g.Body != null) GuardRound(g, me, inside, dt);
            if (!artHere) return;       // they had you
            BeamsTick(me, inside);
            if (artNight && inside && !artAlarm && (artHint -= dt) <= 0) { artHint = 9999; Hud.Say("Stay out of the flashlights, and wait for the red beams to blink out.", Hud.Gold, 4); }
            if (!artAlarm) return;
            if (artRed == null) { artRed = new GameObject("Alarm light").AddComponent<Light>(); artRed.transform.SetParent(Abroad.Here.Root, false); artRed.type = LightType.Point; artRed.range = 40; artRed.color = Shapes.Hex("#FF3B2E"); artRed.shadows = LightShadows.None; }
            artRed.transform.position = new Vector3(Mathf.Clamp(me.x, room.xMin, room.xMax), 7, c.y); artRed.intensity = 14 * (0.5f + 0.5f * Mathf.Sin(Time.time * 7));
            if ((artRing -= dt) <= 0) { artRing = 6; if (away < 60) AirSounds.Under("alarm", 0.6f); }
            if (artLoot.Count == 0 && away > 60) { artAlarm = false; foreach (var g in artGuards) g.Wary = 0; if (artRed != null) Destroy(artRed.gameObject); }
        }

        void OpenMuseum()
        {
            artHere = true; artNight = MuseumShut; artAlarm = false; artHint = 1; var room = Paris.Gallery; float x0 = room.xMin, z0 = room.yMin;
            // Two in the gallery at each end of it, one by the door, one in the court.
            Vector3 At(float x, float z) => new Vector3(x0 + x, 0, z0 + z); var rounds = artNight ? new[] { (At(6, 3), At(64, 3)), (At(136, 17), At(74, 17)), (At(66, 3), At(134, 3)), (At(0, 36), At(140, 36)) } : new[] { (At(30, 22.5f), At(30, 22.5f)), (At(136, 10), At(136, 10)) };
            for (int i = 0; i < rounds.Length; i++)
            {
                var body = Avatar.Spawn(Abroad.Here.Root, i % 2 == 0 ? "Casual3_Male" : "Casual3_Female", i, i + 1, 102, 102, "Museum guard"); body.Mirror = true; ArmyKit.Hat(body, ArmyKit.Police); var g = new ArtGuard { Body = body, A = rounds[i].Item1, B = rounds[i].Item2 }; body.transform.position = Vector3.Lerp(g.A, g.B, i * 0.3f); body.Play("idle", false, true); artGuards.Add(g);
                if (artNight) { var t = new GameObject("Flashlight").AddComponent<Light>(); t.transform.SetParent(body.transform, false); t.transform.localPosition = new Vector3(0.24f, 1.15f, 0.35f); t.transform.localRotation = Quaternion.Euler(7, 0, 0); t.type = LightType.Spot; t.spotAngle = 50; t.range = 18; t.intensity = 7; t.color = Shapes.Hex("#FFF4DA"); t.shadows = LightShadows.None; g.Torch = t.gameObject; }
            }
            if (!artNight) { for (int i = 0; i < 7; i++) { var p = Paris.Paintings[i * 3 % Paris.Paintings.Count]; var look = Avatar.Bodies[i % 5]; var v = Avatar.Spawn(Abroad.Here.Root, look.model, i % 6, i % 8, i % 5, i % 4, "Visitor"); var back = Quaternion.Euler(0, p.Yaw, 0) * new Vector3(i % 2 * 1.4f - 1.9f, 0, -2.6f); v.transform.position = new Vector3(p.At.x, 0, p.At.z) + back; v.transform.rotation = Quaternion.LookRotation(Flat(p.At - v.transform.position)); v.Play("idle", false, true); artVisitors.Add(v); } return; }
            var red = Shapes.Glow(Shapes.Hex("#FF2A1E")); foreach (float x in new[] { 18f, 44, 70, 98, 122 })
            {
                var k = new Kit(); foreach (float y in new[] { 0.35f, 0.95f, 1.55f }) k.Tube(red, new Vector3(0, y, 0.2f), new Vector3(0, y, room.height - 0.2f), 0.012f, 5, false); var go = k.Build(Abroad.Here.Root, "Beams", false, true); go.transform.position = At(x, 0); artBeams.Add(new Beam { X = x0 + x, At = Random.Range(0f, 5f), Go = go });
            }
            artLastX = You.transform.position.x;
        }

        /// Five curtains of light. Each goes dark for two seconds out of five, and flickers just before it's back.
        void BeamsTick(Vector3 me, bool inside)
        {
            foreach (var b in artBeams) { float t = Mathf.Repeat(Time.time + b.At, 5); b.On = t < 3; bool shown = !artAlarm && (b.On || t > 4.6f && Mathf.Repeat(t, 0.13f) < 0.06f); if (b.Go.activeSelf != shown) b.Go.SetActive(shown); if (b.On && inside && !artAlarm && (artLastX - b.X) * (me.x - b.X) <= 0 && Mathf.Abs(artLastX - me.x) < 3 && artLastX != me.x) ArtAlarm("You walked through a beam."); }
            artLastX = me.x;
        }

        void GuardRound(ArtGuard g, Vector3 me, bool inside, float dt)
        {
            var t = g.Body.transform; var p = t.position; float d = Flat(me - p).magnitude; Vector3 goal; float speed;
            if (artAlarm)
            {
                goal = me; speed = artLoot.Count > 0 || inside ? 4.9f : 0;
                if (d < 1.15f && !InCar) { artCaught += dt; if (artCaught > 0.25f) { CaughtInMuseum(g); return; } } else if (d < 3) artCaught = Mathf.Max(0, artCaught - dt * 0.2f);
                // Through the door, not through the wall.
                var room = Paris.Gallery; var door = Paris.GalleryDoor; bool gIn = room.Contains(new Vector2(p.x, p.z)); if (gIn != inside) { var mouth = new Vector3(door.x, 0, room.yMax); goal = Mathf.Abs(p.x - door.x) > 2.5f ? mouth + (gIn ? Vector3.back : Vector3.forward * 6) * 2 : mouth + (gIn ? Vector3.forward * 7 : Vector3.back * 2); }
            }
            else
            {
                float see = artNight && (inside || artLoot.Count > 0) && !InCar ? Notices(p, t.forward, me, 20) : 0;
                if (see > 0) { g.Wary += see * dt; g.Place = me; g.Look = 3; if (g.Wary >= 1) { ArtAlarm("They saw you."); return; } } else { g.Wary = Mathf.Max(0, g.Wary - dt * 0.12f); g.Look -= dt; }
                if (g.Wary > 0.35f && g.Look > 0) { goal = p; speed = 0; if (see > 0 && g.Wary - see * dt <= 0.35f) NpcLine(g.Body, "Qui est là ?", 1.8f); Face(t, g.Place - p, dt); }
                else { goal = g.Back ? g.A : g.B; speed = (g.A - g.B).sqrMagnitude < 1 ? 0 : 1.15f; if (g.Wait > 0) { g.Wait -= dt; speed = 0; Face(t, Quaternion.Euler(0, Mathf.Sin(g.Wait * 1.6f) * 70, 0) * (g.A - g.B) * (g.Back ? -1 : 1), dt); } else if (Flat(goal - p).magnitude < 0.4f) { g.Back = !g.Back; g.Wait = Random.Range(2.5f, 5f); } }
            }
            var to = Flat(goal - p); if (speed > 0 && to.magnitude > 0.8f)
            {
                var step = to.normalized; Face(t, step, dt); foreach (float a in new[] { 0f, 35, -35, 75, -75 }) { var q = p + Quaternion.Euler(0, a, 0) * step * Mathf.Min(to.magnitude, speed * dt); if (!WalkableHere(q)) continue; t.position = q; break; }
                g.Body.Play(speed > 3 ? "run" : "walk", false, true); g.Body.SetRate(1);
            }
            else g.Body.Play("idle", false, true);
        }

        static void Face(Transform t, Vector3 way, float dt) { way.y = 0; if (way.sqrMagnitude > 0.01f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(way), dt * 4); }

        void CaughtInMuseum(ArtGuard g)
        {
            artCaught = 0; NpcLine(g.Body, "C'est fini.", 2); foreach (var p in artLoot) p.Go.SetActive(true); int fine = Mathf.Min(Save.money, artLoot.Count > 0 ? 6000 : 1500); Save.money -= fine; artLoot.Clear(); You.ResetAll(); Rooftops.On = null; You.transform.position = upLast = Paris.GalleryDoor + new Vector3(0, 0, 9); Rig.Yaw = 0; Sfx("ui_error_004", 0.6f);
            Toast("The guards marched you out of the museum." + (fine > 0 ? " Fine: $" + fine.ToString("N0") + "." : ""), true); MuseumLeave();
        }

        void SellArt()
        {
            int pay = 0; foreach (var p in artLoot) { pay += Fence(ArtPay(p)); Save.artGone.Add(p.Name); Save.artTaken++; } Save.artDay = Save.day; Save.dirty += pay; string what = artLoot.Count == 1 ? artLoot[0].Name : artLoot.Count + " paintings"; artLoot.Clear(); Save[Need.Fun] += 25; Sfx("jingle_skill", 0.7f);
            Toast("A man with a van took " + what + " and asked nothing: $" + pay.ToString("N0") + " in dirty cash.");
        }
    }
}
