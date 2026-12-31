using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// One of the lost planes you've come across: still out there, or home in the yard with some of it done.
    [Serializable]
    public class LostFound { public int i, done, day; public bool home; }

    /// Finding the ten lost planes, hauling them home to Second Wind's yard and putting them right a part at a time. Somebody
    /// mentions one now and then, nobody says when, and you can walk into one without being told. LostPlanes.cs has their stories.
    public partial class Life
    {
        LostFound FoundOf(int i) => Save.lost.Find(f => f.i == i);

        bool LostStays(Stood st) { var f = FoundOf(st.Which); return !Save.planes.Exists(p => p.find == st.Which + 1) && (f != null && f.home) == st.Home && (f == null || !f.home || f.done == st.Done) && !(f != null && f.done == Mend.Whole); }

        void PlanLost()
        {
            for (int i = 0; i < LostPlane.All.Length; i++)
            {
                var f = FoundOf(i); if (f != null && f.done == Mend.Whole || stood.Exists(x => x.Lost != null && x.Which == i)) continue; var l = LostPlane.All[i]; bool home = f != null && f.home; var (at, yaw) = home ? LostPlane.Yard[i] : (l.At, l.Yaw);
                stood.Add(new Stood { S = l.Spec, Lost = l, Which = i, Home = home, Done = f != null ? f.done : 0, At = at, BaseAt = at, Yaw = yaw, BaseYaw = yaw });
            }
        }

        static float LostGround(float x, float z) => SandFeet.Ground(new Vector3(x, 0.5f, z));

        void StandLost(Stood st)
        {
            var l = st.Lost; var s = st.S; int which = st.Which; var bits = new GameObject("Round " + l.Nick).transform; bits.SetParent(transform, false); st.Bits = bits; var k = new Kit { Chart = true }; var q = Quaternion.Euler(0, st.Yaw, 0); float drop = 0;
            // The things lying round her stop you where they lie.
            void Solid(Vector3 at, float w, float d) { bool side = Mathf.Abs(Mathf.Sin(st.Yaw * Mathf.Deg2Rad)) > 0.7f; if (side) (w, d) = (d, w); var r = new Rect(at.x - w / 2, at.z - d / 2, w, d); Town.Solids.Add(r); Car.Solids.Add(r); st.Solids.Add(r); }
            if (st.Home) { st.At.y = 0; st.T = Airframe.Lost(transform, l.Nick, st.At, q, s, l.Paint, st.Done, true, which, l.Dirt); l.Works(k, st.Done, Solid, st.At, st.Yaw); }
            else { var (at, turn) = l.Rest(LostGround); st.At.y = at.y; st.T = Airframe.Lost(transform, l.Nick, at, turn, s, l.Paint, 0, l.Wheels, which, l.Dirt); l.Round(k, which, LostGround, Solid); drop = l.Sunk + (l.Wheels ? 0 : s.Belly * 0.93f); }
            k.Build(bits, "Round her", true, true); LostSolids(st, drop, st.Home || l.Wheels);
            // The nose is where you talk about her. Out there you find her first.
            float side = s.Half + 1.4f; var by = (st.Home ? st.At : l.At) + q * new Vector3(-side, 0, s.NoseD * 0.55f); st.Deal = MtnSpot("lost" + which, l.Nick, by - q * new Vector3(0.8f, 0, 0), st.Yaw + 90, V3(1.4f, 2.2f, 2.6f)); st.Deal.Add(new Act { Name = st.Home ? "Put her right" : "Look her over", Minutes = 0, Dial = true, OnDone = x => x.LostDial(st) });
        }

        /// Its body and tail stop you, and its wings where they hang low enough, strip by strip as they're swept.
        void LostSolids(Stood st, float drop, bool wheels)
        {
            var s = st.S; var q = Quaternion.Euler(0, st.Yaw, 0); var o = new Vector3(st.At.x, 0, st.At.z); bool square = Mathf.Abs(Mathf.DeltaAngle(st.Yaw, Mathf.Round(st.Yaw / 90) * 90)) < 2;
            void Put(float x, float z, float w, float d) { float bit = square ? 99 : Mathf.Clamp(Mathf.Min(w, d), 0.45f, 2.2f); int a = Mathf.Max(1, Mathf.RoundToInt(w / bit)), b = Mathf.Max(1, Mathf.RoundToInt(d / bit)); float cw = w / a, cd = d / b; if (square && Mathf.Abs(Mathf.Sin(st.Yaw * Mathf.Deg2Rad)) > 0.7f) (cw, cd) = (cd, cw); if (!square) { cw = Mathf.Min(cw, bit); cd = Mathf.Min(cd, bit); } for (int i = 0; i < a; i++) for (int j = 0; j < b; j++) { var c = o + q * new Vector3(x - w / 2 + (i + 0.5f) * w / a, 0, z - d / 2 + (j + 0.5f) * d / b); var r = new Rect(c.x - cw / 2, c.z - cd / 2, cw, cd); Town.Solids.Add(r); Car.Solids.Add(r); st.Solids.Add(r); } }
            float belly = s.Belly - drop, wide = belly > 1.1f ? 0.58f * s.Half : 0.9f * s.Half, back = s.Z(s.Length - s.TailLen * (belly > 1.1f ? 0.68f : 0.42f)), front = s.Z(s.U < 0.5f ? 0.15f : 1.2f); Put(0, (back + front) / 2, wide * 2, front - back);
            bool engines = (st.Done & Mend.Power) != 0 || s.Power == AirSpec.Drive.Props;
            foreach (int e in new[] { -1, 1 })
            {
                if (wheels) Put(e * s.GearX, 0, s.WheelR * 1.8f, s.WheelR * 2.2f);
                if (engines && s.Power != AirSpec.Drive.Tail && s.Power != AirSpec.Drive.Nose && s.EngineY - s.EngineR - drop < 1.7f) { float lead = s.Z(s.WingD + (s.EngineX - s.Half) * Mathf.Tan(s.Sweep * Mathf.Deg2Rad)) + s.EngineAhead; Put(e * s.EngineX, lead - s.EngineLong * 0.45f, s.EngineR * 1.7f, s.EngineLong * 0.85f); }
                int n = Mathf.CeilToInt((s.Span - s.Half) / 1.6f); for (int i = 0; i < n; i++)
                {
                    float x = Mathf.Lerp(s.Half, s.Span, (i + 0.5f) / n), lead = s.Z(s.WingD + (x - s.Half) * Mathf.Tan(s.Sweep * Mathf.Deg2Rad)), chord = x < s.KinkX ? Mathf.Lerp(s.Root, s.Kink, x / s.KinkX) : Mathf.Lerp(s.Kink, s.Tip, (x - s.KinkX) / Mathf.Max(0.1f, s.Span - s.KinkX)), y = s.WingY + x * Mathf.Tan(s.Rise * Mathf.Deg2Rad) - drop + (st.Home ? 0 : e * x * Mathf.Sin(st.Lost.Roll * Mathf.Deg2Rad));
                    if (y < 1.6f && y > -0.2f) Put(e * x, lead - chord * 0.5f, (s.Span - s.Half) / n, chord * 0.92f);
                }
                if (s.TailY - drop < 1.6f && !s.HighTail) Put(e * s.TailSpan * 0.5f, s.Z(s.TailD + s.TailRoot * 0.6f), s.TailSpan * 0.95f, s.TailRoot * 0.8f);
            }
        }

        // ---------- Finding one ----------

        /// Close enough to see what it is: she's found. Nobody has to have told you.
        void LostTick(Vector3 me)
        {
            if (InPlane || fieldFlying || InCabin) return;
            foreach (var st in stood)
            {
                if (st.Lost == null || st.Home || !st.Up || FoundOf(st.Which) != null) continue; float near = 13 + st.S.Length * 0.4f; if (Flat(st.At - me).sqrMagnitude > near * near) continue;
                Save.lost.Add(new LostFound { i = st.Which, day = Save.day }); Sfx("jingle_skill", 0.6f); Haptics.Hit(0.4f); Say(st.Lost.Found); Toast("Lost plane found  ·  " + Save.lost.Count + " of " + LostPlane.All.Length); if (Save.lost.Count == LostPlane.All.Length) Medal(4); if (!Shooting) Save.Write(); return;
            }
        }

        /// Now and then somebody has heard something. No day is the day for it.
        void Rumor()
        {
            if (Save.day - Save.rumorDay < 2 || Save.day < 4 || UnityEngine.Random.value > 0.28f) return; var left = new List<int>(); for (int i = 0; i < LostPlane.All.Length; i++) if (FoundOf(i) == null) left.Add(i); if (left.Count == 0) return;
            Save.rumorDay = Save.day; var l = LostPlane.All[left[UnityEngine.Random.Range(0, left.Count)]]; var off = UnityEngine.Random.insideUnitCircle * 45; var by = l.At + new Vector3(off.x, 0, off.y); string[] who = { "Hank", "Hank", "Walt, Second Wind" };
            Notify("rumor" + l.Id, who[UnityEngine.Random.Range(0, who.Length)], l.Clue, "Mark it", () => SetWaypoint(by, "Somewhere round here"), 8, () => FoundOf(Array.IndexOf(LostPlane.All, l)) == null);
        }

        // ---------- The dial beside her ----------

        static readonly (string name, string icon, string say)[] MendParts =
        {
            ("Metal", "hammer", "New skin where it's gone, and every spot of rust ground out."), ("Engines", "gear", "Overhauled, hung back on and run up."), ("Glass", "airplane-departure", "The boards come off and clear windows go in."), ("Cabin", "chair", "Seats, floor and panels back where they were."), ("Paint", "paintbrush", "The colors she wore, stripe and all."),
        };

        void LostDial(Stood st)
        {
            var l = st.Lost; var f = FoundOf(st.Which); if (f == null) { Save.lost.Add(f = new LostFound { i = st.Which, day = Save.day }); } var items = new List<RadialDial.Item>();
            items.Add(new RadialDial.Item { Label = "Her story", Sub = "How she got here.", Icon = "open-book", Pick = () => LostStory(st) });
            if (!st.Home) items.Add(new RadialDial.Item { Label = "Haul her home", Sub = Funds < l.Haul ? "You're $" + (l.Haul - Funds).ToString("N0") + " short." : "Walt brings a crane and a low truck. She goes to Second Wind's yard, beside Summit at Maple International.", Icon = "delivery-truck", Tag = "$" + Millions(l.Haul), Enabled = Funds >= l.Haul, Pick = () => HaulHome(st) });
            else for (int i = 0; i < 5; i++)
            {
                int part = i, bit = 1 << i, cost = l.Cost(i); bool did = (f.done & bit) != 0, early = i == 4 && (f.done & Mend.Metal) == 0; var (name, icon, say) = MendParts[i];
                items.Add(new RadialDial.Item { Label = name, Sub = did ? "Done, and it shows." : early ? "The metal first. Nobody paints over holes." : Funds < cost ? "You're $" + (cost - Funds).ToString("N0") + " short." : say, Icon = icon, Tag = did ? "Done" : "$" + Millions(cost), Current = did, Enabled = !did && !early && Funds >= cost, Pick = () => PutRight(st, part) });
            }
            int have = 0; for (int i = 0; i < 5; i++) if ((f.done & 1 << i) != 0) have++; Hud.OpenDial(l.Nick, items, new RadialDial.Options { Icon = "airplane", Confirm = true, Text = st.S.Name + ", " + l.Tail + ". " + (st.Home ? have + " of 5 done." : AirSpec.Found is var x && Array.IndexOf(x, st.S) >= 0 ? "Nobody sells these anymore." : "She'd be $" + Millions(st.S.Card.price) + " new.") });
        }

        void LostStory(Stood st)
        {
            Hud.OpenStory("airplane", st.Lost.Nick, new Vector2(1120, 600), out var body); var t = Ui.Label("Text", body, st.Lost.Tale, 30, Color.white, false, TextAnchor.UpperLeft); Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -8), new Vector2(1060, 330));
            var u = Ui.Label("Plane", body, st.S.Name + "  ·  " + st.Lost.Tail, 24, Hud.Gold, true, TextAnchor.LowerLeft); Ui.Place(u.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 14), new Vector2(620, 40));
        }

        void HaulHome(Stood st)
        {
            var l = st.Lost; var f = FoundOf(st.Which); if (f == null || f.home || Funds < l.Haul) return; Spend(l.Haul, "Crane and truck"); f.home = true; Drop(st); Sfx("metal_hit", 0.5f); Burst(You.Head, Hud.Gold);
            var yard = LostPlane.Yard[st.Which].at; Notify("haul" + l.Id, "Walt, Second Wind", "Got her on the truck in one piece, more or less. " + l.Nick + "'s in my yard. Come and tell me what you want done first.", "Take me there", () => SetWaypoint(yard + new Vector3(0, 0, yard.z > 1700 ? -26 : 14), "Second Wind"), 7); if (!Shooting) Save.Write();
        }

        void Drop(Stood st) { Unstand(st); stood.Remove(st); stoodFor = null; stoodDue = 0; }

        void PutRight(Stood st, int part)
        {
            var l = st.Lost; var f = FoundOf(st.Which); int bit = 1 << part, cost = l.Cost(part); if (f == null || (f.done & bit) != 0 || Funds < cost) return; Spend(cost, "Second Wind: " + MendParts[part].name.ToLower()); f.done |= bit; Sfx("shop_wrench", 0.6f); PlayClip(CarSound.Any("thud"), 0.3f); Haptics.Hit(0.3f);
            if (f.done != Mend.Whole) { st.Done = f.done; stoodFor = null; Stand(st); string[] say = { "Listen to that. No rattle.", "Ran up first try. Well, third.", "You can see right through her now. In a good way.", "Go on, sit down in there.", "Now that's a color." }; Hud.Say(say[part], Hud.Mint, 3); if (!Shooting) Save.Write(); return; }
            // The last part: she's a plane again, and she's yours.
            var (at, yaw) = LostPlane.Yard[st.Which]; var c = l.Paint; var p = new OwnedPlane { id = l.Id, find = st.Which + 1, tail = l.Tail, nick = l.Nick, body = c.Body, fin = c.Tail, stripe = c.Stripe, engine = c.Engine, name = c.Name, quirk = l.Quirk, fame = 12, paid = l.Haul, since = Save.day, At = at, yaw = yaw }; for (int i = 0; i < 5; i++) p.paid += l.Cost(i);
            Log(p, "Found, hauled home and put right by you."); Save.planes.Add(p); Drop(st); int back = 0; foreach (var x in Save.lost) if (x.done == Mend.Whole) back++; Burst(You.Head, Hud.Gold); Sfx("jingle_skill", 0.7f); Toast(l.Nick + " flies again  ·  " + back + " of " + LostPlane.All.Length); Say("There she is. Go on, she's fueled. Take her up."); if (back == 1) Medal(3); if (back == LostPlane.All.Length) Medal(5); if (!Shooting) Save.Write();
        }
    }
}
