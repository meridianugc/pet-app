using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PocketPet
{
    /// 25, "By hand". Every cell is gone and so is every suit with them: a whole mission on foot, at night, on the quay at Silver Bay, with a
    /// wrench, whatever gun you carry, and one glove off the Saltfire with a last bit of salt in it. The glove hits like the suit does,
    /// and then it needs a moment.
    public partial class Life
    {
        /// The forearm of a suit on somebody's right arm: it follows the bones, whatever they're doing.
        class GloveHold : MonoBehaviour
        {
            public Transform Wrist, Elbow; public Material Lit; public Func<float> Full;
            void LateUpdate() { if (Wrist == null || Elbow == null) return; var d = (Wrist.position - Elbow.position).normalized; if (d.sqrMagnitude < 0.5f) return; var turn = Quaternion.FromToRotation(Vector3.down, d); transform.SetPositionAndRotation(Wrist.position + d * 0.10f + turn * new Vector3(0, 0.33f, 0), turn); float k = Full != null ? Full() : 1; Shapes.SetColor(Lit, Color.Lerp(new Color(0.12f, 0.05f, 0.02f), k >= 1 ? new Color(3.4f, 1.9f, 0.7f) * (0.9f + 0.1f * Mathf.Sin(Time.time * 9)) : new Color(1.1f, 0.42f, 0.1f), k)); }
            void OnDestroy() { Destroy(Lit); }
        }
        bool handOn; float handAt = -99, handTold; GloveHold handPiece; const float HandRests = 2.4f;
        float HandFull => Mathf.Clamp01((Time.time - handAt) / HandRests);

        void HandPutOn()
        {
            HandAway(); handOn = true; handAt = -99; fistsOn = true; gunOut = false; var wrist = You.Look.Hand; if (wrist == null) return; Transform elbow = null; foreach (var t in You.Look.GetComponentsInChildren<Transform>(true)) if (t.name == "LowerArm.R") elbow = t; if (elbow == null) elbow = wrist.parent;
            var lit = new Material(Shapes.Glow(new Color(3.4f, 1.9f, 0.7f))); var p = Suit.Piece(1, "ForeArmR", transform, lit); if (p == null) { Destroy(lit); return; } handPiece = p.gameObject.AddComponent<GloveHold>(); handPiece.Wrist = wrist; handPiece.Elbow = elbow; handPiece.Lit = lit; handPiece.Full = () => HandFull;
        }
        void HandAway() { handOn = false; if (handPiece != null) Destroy(handPiece.gameObject); handPiece = null; }

        /// Your fist just landed, and there's a suit's arm round it. True if that was what did it.
        bool HandLands(Vector3 way)
        {
            if (HandFull < 1) return false; Foe best = null; float least = 3.1f; foreach (var f in foes) if (f.Alive && !f.Held_) { var to = Flat(f.Pos - YouAt); if (to.magnitude < least && Vector3.Angle(way, to) < 55) { least = to.magnitude; best = f; } } if (best == null) return false;
            var at = best.Pos + Vector3.up * 1.2f; handAt = Time.time; lastShotFrom = YouAt; lastShotPower = 3.6f; fallAs = Falling.Limp; HitFoe(best, 400, at); HandBang(at, way); return true;
        }
        void HandBang(Vector3 at, Vector3 way) { handAt = Time.time; Bullets.Burst(at, -way, way, Bullets.Kind.Metal, 3); Sfx("punch_big", 1); PlayClip(CarSound.Any("crash"), 0.5f); PlayClip(AirSounds.Clip("suit_light"), 0.35f); Haptics.Hit(1); SuitPuffs(at + Vector3.down, false, 8, 0.8f, 5); }

        /// One of the cells they took: a cage the size of a lunch box, and what's in it lights up the hands that hold it.
        Transform SaltCell(Vector3 at, Transform on)
        {
            var t = new GameObject("Salt cell").transform; t.SetParent(on, false); t.position = at; var k = new Kit { Chart = true }; Material cage = Shapes.Mat(Shapes.Hex("#B98A5A"), 0.6f), dark = Shapes.Mat(Shapes.Hex("#26282D"), 0.4f), lit = Shapes.Glow(new Color(2.6f, 1.25f, 0.35f));
            foreach (float y in new[] { 0.03f, 0.37f }) k.Cyl(dark, V3(0, y - 0.03f, 0), 0.15f, 0.06f, 18); k.Cyl(lit, V3(0, 0.07f, 0), 0.1f, 0.26f, 16); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; var p = V3(Mathf.Cos(a) * 0.13f, 0.03f, Mathf.Sin(a) * 0.13f); k.Tube(cage, p, p + Vector3.up * 0.34f, 0.012f, 7); } k.Tube(cage, V3(-0.09f, 0.4f, 0), V3(-0.09f, 0.49f, 0), 0.011f, 6); k.Tube(cage, V3(0.09f, 0.4f, 0), V3(0.09f, 0.49f, 0), 0.011f, 6); k.Tube(cage, V3(-0.1f, 0.49f, 0), V3(0.1f, 0.49f, 0), 0.014f, 7); k.Build(t, "Cell", true, true);
            var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = Vector3.up * 0.3f; l.type = LightType.Point; l.range = 5; l.intensity = 2.4f; l.color = Shapes.Hex("#FF9A3C"); l.shadows = LightShadows.None; return t;
        }

        IEnumerator ByHand()
        {
            if (suitOn) { Goal("door", "Step out of the suit. There's nothing left in it"); while (suitOn) { goalAt = null; yield return null; } } yield return Dark(); if (WingLost) yield break; handOn = true;
            yield return WSay(Ines, "Three cells. He took the three good ones. The suits are furniture until we get them back."); yield return WSay(Me, "Where?"); yield return WSay(Ines, "They still talk to my bench. They're warm, and they're at the port. Dray's putting them on a boat."); yield return WSay(Me, "Then I'm going to the port."); yield return WSay(Ines, "In what? Oh, no. No. That's one glove.");
            HandPutOn(); yield return PitWait(0.6f); yield return WSay(Ines, "It has a teaspoon of salt in it. It'll hit like the suit does, once. Then count to two."); var quay = PocketPet.Town.BayQuayFloor;
            Goal("ship", "The Port of Silver Bay. On foot, once you're close", PortGate, "The port"); while (!WingLost && Flat(MePos - PortGate).magnitude > 70) yield return null; if (WingLost) yield break; ClearWaypoint(false, true);
            var g = new HoundGround { Den = new Vector3(quay.center.x, 0, quay.center.y), Area = new Rect(quay.xMin + 1.5f, quay.yMin + 1.5f, quay.width - 3, quay.height - 3) }; g.Read(Town.Solids, 1.0f); Vector3 On(float x, float z) => OnGround(g.Near(new Vector3(quay.center.x + x, 0, quay.center.y + z)));
            float half = quay.height / 2; var spots = new[] { On(3, -half + 24), On(1, half - 12) }; var crates = new Transform[2]; for (int i = 0; i < 2; i++) { crates[i] = Crate(spots[i], i == 0 ? 180 : 0, i + 1); SolidAlong(looseSolid, spots[i], i == 0 ? 180 : 0, 6.8f, 3.7f); }
            void Guard(Vector3 at, int gun, float hp, bool calm) { var f = Bad(at, gun, hp, calm, "Dray's man", spots[0]); f.Style = Manner.Street; } for (int i = 0; i < 2; i++) { Guard(spots[i] + new Vector3(4.5f, 0, 4), 5, 52, true); Guard(spots[i] + new Vector3(-5, 0, -5), 6, 56, true); } Guard(On(-3, 0), 5, 60, true);
            Aside(Ines, "Five of them, and they're bored. In the dark you're nobody. Get close, and use the glove.");
            for (int i = 0; i < 2 && !WingLost; i++)
            {
                var front = crates[i].position + crates[i].forward * 4.3f; Goal("package", i == 0 ? "One's in the first box. I can hear it" : "The second box"); goalAt = front + Vector3.up; while (!WingLost && Flat(MePos - front).magnitude > 2.6f) { goalAt = front + Vector3.up; yield return null; } if (WingLost) yield break;
                yield return PitWork("boxing-glove", "Knock on the door with the glove", front, 3, "boxing-glove", "Hit it", 3, n => { var at = crates[i].position + crates[i].forward * 3.5f + Vector3.up * 1.5f; HandBang(at, -crates[i].forward); if (n < 3) handAt = Time.time - HandRests; }); if (WingLost) yield break;
                foreach (var r in looseSolid.ToArray()) if ((r.center - new Vector2(crates[i].position.x, crates[i].position.z)).magnitude < 6) { looseSolid.Remove(r); Town.Solids.Remove(r); Car.Solids.Remove(r); } var cell = SaltCell(crates[i].position + Vector3.up * 0.1f, WingRoot); StartCoroutine(Bursts(crates[i])); foreach (var f in foes) if (f.Story && f.Active && f.Calm && (f.Pos - YouAt).magnitude < 60) f.Wary = 1; yield return PitWait(1.6f);
                yield return PitWork("high-voltage", "Take the cell", cell.position, 2.6f, "high-voltage", "Take", 1); if (WingLost) yield break; Destroy(cell.gameObject); Sfx("cloth", 0.5f); Haptics.Hit(0.5f); handAt = -99;
                if (i == 0) Aside(Ines, "That's one! It's singing. I can hear it from here."); else { Aside(Ines, "Two. And now everybody's coming."); for (int n = 0; n < 4; n++) Guard(PortGate + new Vector3(n * 2 - 3, 0, 3), n % 2 == 0 ? 5 : 6, 58, false); }
            }
            if (WingLost) yield break; Goal("boxing-glove", "Clear the quay"); while (!WingLost && BadLeft > 0) { Foe near = null; float least = 1e9f; foreach (var f in foes) if (f.Story && f.Active) { float d = (f.Pos - YouAt).sqrMagnitude; if (d < least) { least = d; near = f; } } goalAt = near != null ? near.Pos + Vector3.up * 2 : (Vector3?)null; yield return null; } if (WingLost) yield break; yield return PitWait(1);
            // The last one is in somebody's hands.
            var end = On(-2, half - 6); var boss = new Who { Id = "foreman", Name = "The foreman", Model = "Casual_Bald", Skin = 1, Hair = 0, Top = 1, Bottom = 1, Color = "#8E9AA6", Voice = 3, Pitch = 0.84f, Rate = 0.96f }; Aside(boss, "You came here without the suit. In a glove."); var big = Bad(end, 5, 230, false, "The foreman"); big.Armor = 40; Goal("high-voltage", "He's got the last cell"); while (!WingLost && big.Active) { goalAt = big.Pos + Vector3.up * 2; yield return null; } if (WingLost) yield break;
            var last = SaltCell(OnGround(big.Pos + Vector3.right * 0.8f), WingRoot); yield return PitWait(0.8f); yield return PitWork("high-voltage", "Take the last cell", last.position, 2.6f, "high-voltage", "Take", 1); Destroy(last.gameObject); Haptics.Hit(0.6f);
            yield return WSay(Me, "Three. There's a paper on the box. The freighter Halvard, out of Silver Bay for Norrhamn. One hundred units. Lost with everything."); yield return WSay(Ines, "One hundred units of what?");
            yield return Choose("The quay", "A docker is standing in a doorway with a broom, and has been for the whole of it.", ("\"You didn't see me\"", "zipper-mouth-face", "He nods for a long time"), ("\"Go home. Take the week off\"", "house", "On Dray's account"), ("\"What do you know about the Halvard?\"", "ship", "He was here when she sailed")); Remember(new[] { "docker_hush", "docker_home", "docker_ask" }[Mathf.Clamp(chose, 0, 2)]);
            yield return WSay(Dispatch, chose == 0 ? "Caller at the port says he saw nothing. He says it was the most amazing nothing he ever saw." : chose == 1 ? "Port of Silver Bay is short a night shift. All of them. Something about the week off." : "Caller at the port says the Halvard sat too low when she left. Says whatever was in her was steel, and stood up."); yield return WSay(Ines, "Come home. I'm going to need more salt, and you're going to need a coat."); HandAway();
        }
    }
}
