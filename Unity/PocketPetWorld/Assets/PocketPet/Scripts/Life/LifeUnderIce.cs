using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PocketPet
{
    /// Under the ice off Norrhamn. 26: a suit for the water, and the first time down in it. 27: into the wreck of the Halvard, what she was
    /// carrying, what was left to guard it, and a paper that says where the rest is going.
    public partial class Life
    {
        /// Into the water under the hole, in the Undertow, with the dark round everything.
        IEnumerator IntoTheIce(Vector3 at, float yaw) { yield return Curtain(1, 0.7f); yield return BelowBecomes("ice"); SuitUpBelow(at + Vector3.down, yaw, 6); suitHull = 100; suitFly.Heat = 0.1f; SeaBegin(); yield return PitWait(0.7f); yield return Curtain(0, 1.4f); }
        IEnumerator SwimTo(string icon, string text, Vector3 at, float near, Vector3 back) => DownHere(icon, text, () => at, () => (SuitChest - at).magnitude < near, back + Vector3.down, 0, null);

        // ---------- 26. Undertow ----------

        IEnumerator Undertow()
        {
            if (!Save.suits.built.Contains(6))
            {
                Goal("house", "Ines is at the bench, down in the lab"); while (!(Lab.At == Lab.Level.Below && LabInes != null && !suitOn && !LabBusy)) { goalAt = Lab.Down ? (suitOn ? Lab.Platform : InesSpot) : Manor.Rotunda; if (suitOn && Lab.Down && chipText.text != "Step out of the suit") GoalText("Step out of the suit"); yield return null; }
                Goal("speech-balloon", "Talk to Ines"); goalAt = LabInes.At; while (Flat(You.transform.position - LabInes.At).magnitude > 3) yield return null; yield return WSay(Ines, "The Halvard. She went down off Norrhamn in March, in water you could walk on. A hundred units of something, and nobody ever looked."); yield return WSay(Me, "Because she's under the ice."); yield return WSay(Ines, "Forty meters under the ice. Do you know what happens to a wing at forty meters?"); yield return WSay(Me, "No."); yield return WSay(Ines, "Me neither. So this one hasn't got any.");
                Vector3 bench = LabNear(Manor.At(3.5f, -95.6f, Lab.Deck)), hot = Manor.At(3.5f, -97.4f, Lab.Deck + 1.05f); yield return PitWork("wrench", "Beat out the helmet, round as a bell", bench, 2.4f, "hammer", "Beat", 9, n => { LabSparks(hot); Sfx("impactPlate_heavy_001", 0.4f); }); yield return WSay(Ines, "Round. The sea leans on everything the same. Corners are where it gets in.");
                yield return PitWork("gear", "Pack the seals with salt grease", bench, 2.4f, "gear", "Pack", 6, n => Sfx("cloth", 0.7f)); yield return PitWork("high-voltage", "Fit the screws to the calves", bench, 2.4f, "wrench", "Turn", 8, n => { Sfx("shop_wrench", 0.6f); Haptics.Hit(0.2f); });
                yield return WSay(Me, "It has fins."); yield return WSay(Ines, "It has fins, and torpedoes, and on land you'll walk like a wardrobe. Don't show anybody."); Save.suits.built.Add(6); if (!Shooting) Save.Write(); PlayClip(AirSounds.Clip("under_hiss"), 0.8f); Hud.Say("Undertow is in its case.", Hud.Gold, 3); yield return PitWait(1.6f);
            }
            yield return WSay(Ines, "I know a woman in Norrhamn with a saw and a truck. She's cut you a hole. Say thank you to her."); if (WingLost) yield break;
            var hole = Vector3.zero; yield return IntoTheIce(new Vector3(4800, 0, 420) + new Vector3(72, -4.4f, 20), 0); hole = mine.IceSpot("hole"); var start = hole + Vector3.down * 4.4f; AirSounds.Under("drip", 0.5f); yield return Tell(Ines, "Talk to me. What do you see?"); yield return Tell(Me, "It's green. It's all green, and it's very quiet."); yield return Tell(Ines, "Good. The stick goes where you look. Push it past the edge and the screws come in.");
            // Down the shelf, lamp by lamp.
            var first = mine.IceFree(hole + new Vector3(1, -9.5f, 15), 1); yield return SwimTo("person-swimming", "Swim down along the shelf", first, 4, start); yield return Tell(Me, "It pulls to the left."); yield return Tell(Ines, "You pull to the left."); var hatch = mine.IceSpot("hatch"); var edge = mine.IceFree(Vector3.Lerp(hole, hatch, 0.5f) + Vector3.up * 5, 1.2f); yield return SwimTo("person-swimming", "Over the edge, where it gets dark", edge, 5, first); Aside(Ines, "Your lamp's on. The seals are good. Try the tubes on something that isn't me.");
            // Something to shoot at: old mooring floats, still tied to the bed.
            int left = 3; for (int i = 0; i < 3; i++) { var p = mine.IceFree(Vector3.Lerp(edge, hatch, 0.35f + i * 0.12f) + new Vector3((i - 1) * 7, 2 + i, 0), 1.4f); var f = Float(p); var m = new SuitMark { T = f, Size = 1.6f }; m.Hit = at => { m.Alive = false; suitGoals.Remove(m); if (f != null) Destroy(f.gameObject); SeaBang(at, 0.7f); left--; }; suitGoals.Add(m); }
            yield return DownHere("bullseye", "Torpedoes. Three old floats, straight ahead", () => { SuitMark best = null; foreach (var m in suitGoals) if (m.Alive && (best == null || (m.At - SuitChest).sqrMagnitude < (best.At - SuitChest).sqrMagnitude)) best = m; return best?.At; }, () => left <= 0, edge + Vector3.down, 0, null); yield return Tell(Ines, "I felt that in the table. All right. Go and find her."); var ship = mine.IceFree(hatch + Vector3.up * 5, 1.2f); yield return SwimTo("ship", "The Halvard", ship, 8, edge);
            yield return Tell(Me, "I've got her. She's in two pieces. She's huge."); yield return Tell(Ines, "Is there anybody..."); yield return Tell(Me, "No. No, there's nobody. There's a light on."); yield return Tell(Ines, "She's been down there nine months. What do you mean, there's a light on?"); yield return PitWait(1);
        }

        /// A steel float on a chain.
        Transform Float(Vector3 at)
        {
            var t = new GameObject("Float").transform; t.SetParent(mine.transform, false); t.position = at; var k = new Kit { Chart = true }; Material red = Shapes.Mat(Shapes.Hex("#B5432E"), 0.3f), rust = Shapes.Mat(Shapes.Hex("#5C3B28"), 0.15f), steel = Shapes.Mat(Shapes.Hex("#6B7072"), 0.45f); const int R = 9, S = 18; Vector3 P(int i, int j) { float a = i * Mathf.PI / R, b = j * Mathf.PI * 2 / S; return V3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)) * 0.8f; } for (int i = 0; i < R; i++) for (int j = 0; j < S; j++) k.Quad(i == 4 ? rust : red, P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            k.Tube(rust, V3(0, -0.75f, 0), V3(0, -1, 0), 0.07f, 9); k.Tube(rust, V3(-0.15f, 0.8f, 0), V3(0.15f, 0.8f, 0), 0.05f, 8); float deep = Mathf.Min(14, at.y - mine.MineFloor(at)); for (float y = 1; y < deep; y += 0.24f) { bool x = Mathf.RoundToInt(y / 0.24f) % 2 == 0; k.Box(steel, V3(0, -y, 0), x ? V3(0.12f, 0.2f, 0.035f) : V3(0.035f, 0.2f, 0.12f), 0, 0.5f, true, true); } k.Build(t, "Float", true, true); return t;
        }

        // ---------- 27. The Halvard ----------

        IEnumerator TheHalvard()
        {
            if (!Save.suits.built.Contains(6)) Save.suits.built.Add(6); yield return IntoTheIce(new Vector3(4800, 0, 420) + new Vector3(72, -4.4f, 20), 0); Vector3 hatch = mine.IceSpot("hatch"), hold = mine.IceSpot("hold"), up = mine.IceFree(hatch + (hatch - hold).normalized * 4, 1.2f); if (!Shooting || true) SuitMoves(up + Vector3.down, 180); var back = up;
            // Three of them, asleep in the dark round the engine room, till somebody comes in.
            var eng = mine.IceSpot("engine"); yield return Tell(Ines, "There's a light on. You said there's a light on."); yield return Tell(Me, "Inside. It's blue.");
            yield return SwimTo("ship", "In through the hatch", mine.IceFree(hold, 0.6f), 3.2f, back); back = mine.IceFree(hold, 0.6f); yield return Tell(Me, "Cases. Rows and rows of them. They look like your cases."); int open = 2; var c = mine.IceSpot("case", open); var by = mine.IceFree(c + (hold - c).normalized * 1.8f, 0.6f); yield return SwimTo("magnifying-glass-tilted-left", "One of them is open", by, 2.4f, back);
            yield return Tell(Me, "It's a suit. It's his suit. The one that beat me."); yield return Tell(Ines, "How many cases?"); yield return Tell(Me, "It says forty on this row. There's a hundred, Ines. They're all him."); yield return Tell(Ines, "Not him. Empty. He's calling them Hollow because there doesn't have to be anybody in them."); yield return Choose("The hold", "A hundred of them, standing in the dark, with their visors toward you.", ("Count them", "clipboard", "Somebody has to know"), ("Take one apart", "wrench", "Ines will want to see its hands"), ("Leave them asleep", "zipper-mouth-face", "And swim quietly")); Remember(new[] { "counted", "tookone", "quiet27" }[Mathf.Clamp(chose, 0, 2)]);
            yield return Tell(Ines, chose == 0 ? "Ninety-four. So six are already somewhere else." : chose == 1 ? "Its hands are Teo's hands. The way the wire's tied. Oh, Teo." : "Good. Don't touch anything that has my handwriting on it.");
            var plate = mine.PlateAt; var front = mine.IceFree(plate + (hold - plate).normalized * 1.8f, 0.6f); yield return SwimTo("door", "The light's behind that door", front, 3, back); back = front; Aside(Me, "Somebody welded this shut. From this side."); yield return DownHere("fire", "Hold the fist, and burn along the weld", () => mine.PlateAt, () => { if (mine.PlateCut > 0.01f) GoalBar(mine.PlateCut, new Color(1, 0.6f, 0.2f)); return mine.PlateOpen; }, back + Vector3.down, 0, null); GoalBar(-1, default); yield return PitWait(0.8f); yield return SwimTo("eyes", "Inside", mine.IceFree(eng, 0.52f), 3.4f, back);
            yield return Tell(Me, "It's a charger. There's a cable coming out of it, and it goes... out through the side."); yield return Tell(Ines, "Out to what?"); AirSounds.Under("breaker", 0.8f); Haptics.Hit(0.6f); DogSays(0.34f, 1); yield return PitWait(1.2f); yield return Tell(Me, "They're awake.");
            // Out of the ship, and round it.
            var outside = up; void Pack() { SeaDogsAway(); for (int i = 0; i < 3; i++) { var d = AddSeaDog(up + Quaternion.Euler(0, 70 + i * 120, 0) * Vector3.forward * (15 + i * 2) + Vector3.up * (3 + i * 2), i * 90, false); if (d != null) d.Next = 3 + i * 3.5f; } } Pack(); Goal("warning", "Hounds. In the water"); Aside(Ines, "One at a time! They come one at a time, they always have. Fist out when its mouth opens!");
            yield return DownHere("shield", "Stop them", () => { SeaDog best = null; foreach (var d in seaDogs) if (d.Now != DogDoes.Dead && (best == null || d.Now == DogDoes.Rush || (d.At - SuitChest).sqrMagnitude < (best.At - SuitChest).sqrMagnitude)) best = d; return best?.At; }, () => DogsLeft == 0, outside + Vector3.down, 0, Pack, dt => { float all = 0; foreach (var d in seaDogs) if (d.Now != DogDoes.Dead) all += Mathf.Max(0, d.Hp); GoalBar(all / (3 * DogWhole), Hud.Coral); }); GoalBar(-1, default); yield return PitWait(1.6f); yield return Tell(Me, "That's all of them."); yield return Tell(Ines, "The captain wrote things down. They always do. Where's the bridge?");
            var bridge = mine.IceFree(mine.IceSpot("bridge"), 0.52f); yield return SwimTo("anchor", "The bridge", bridge, 2.6f, outside); Sfx("cloth", 0.5f); Bubbles(bridge, 14, 0.4f, 0.09f); yield return Tell(Me, "There's a tin box. It's dry. There's a card in it, printed. With gold on the edge."); yield return Tell(CasimirDray, "Mr. Casimir Dray requests the pleasure of your company, for the sale of one hundred pieces and one. Above the weather."); yield return Tell(Me, "It's an invitation."); yield return Tell(Ines, "One hundred and one. He's got something that isn't in the boxes."); yield return Tell(Me, "What do we do with these?"); yield return Tell(Ines, "Is the engine room still dry behind the boiler? No? Then the sea has already done it. Come up.");
            var hole = mine.IceSpot("hole"); yield return SwimTo("sun", "Up, to the light", hole + Vector3.down * 2.4f, 3.4f, outside); yield return Curtain(1, 1);
        }
    }
}
