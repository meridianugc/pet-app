using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What the airline's trade looks like where you stand: pallets waiting beside the plane that will take them, boxes that aren't
    /// what the label says, a customs officer with a dog, and a woman in a gray suit reading your tail numbers. The rules are in AirTrade.cs.
    public partial class Life
    {
        // ---------- Pallets ----------

        /// What's waiting beside her: people's freight for places she flies to, and then yours.
        List<int> PalletsFor(Stood st)
        {
            var l = new List<int>(); var p = st.Own; if (p == null || p.trip != null || p.land != "" || Save.airline == null) return l; int room = Airline.Room(p.Spec); bool door = Airline.Freight(p.Spec);
            foreach (var x in Save.airline.loads) { if (room <= 0 || l.Count >= 4 || x.heavy && !door || !p.slots.Exists(s => Air.Route(s.route)?.to == x.port)) continue; room -= x.tons; l.Add(x.heavy ? 11 : 10); if (x.tons > 3 && l.Count < 4) l.Add(x.heavy ? 11 : 10); } if (p.hid > 0) l.Add(p.hidCover); return l;
        }
        static Rect PalletSpot(AirSpec s, int n) => new Rect(s.Half + 1.2f, s.Z(s.Length * 0.64f) - n * 0.9f, 1.3f, n * 1.7f);

        /// Puts them there, or takes them away when they've gone aboard.
        void Pallets(Stood st)
        {
            if (st.Bits == null) return; var old = st.Bits.Find("Pallets"); if (old != null) { old.name = "Gone"; FreePlane(old); } var l = PalletsFor(st); st.Freight = l.Count; if (l.Count == 0) return; var root = new GameObject("Pallets").transform; root.SetParent(st.Bits, false); var r = PalletSpot(st.S, l.Count); var k = new Kit { Chart = true };
            for (int i = 0; i < l.Count; i++) Pallet(k, new Vector3(r.center.x, 0, r.yMin + 0.85f + i * 1.7f), l[i], i * 7 + st.S.Id.Length); k.Build(root, "Pallets", true, true);
        }

        static void Pallet(Kit k, Vector3 at, int what, int seed)
        {
            Material M(string hex, float shine = 0.2f) => Shapes.Mat(Shapes.Hex(hex), shine); var wood = M("#B98F5C"); var strap = M("#E8742A", 0.4f); for (int i = 0; i < 5; i++) k.Box(wood, at + new Vector3(0, 0.13f, -0.5f + i * 0.25f), new Vector3(1.2f, 0.025f, 0.17f)); foreach (float x in new[] { -0.52f, 0, 0.52f }) k.Box(wood, at + new Vector3(x, 0.06f, 0), new Vector3(0.1f, 0.12f, 1.16f)); float y = 0.145f;
            float R(int n) { float v = Mathf.Sin((seed * 13 + n) * 12.9898f) * 43758.5453f; return v - Mathf.Floor(v); }
            void Boxes(int nx, int nz, int ny, Vector3 size, Material a, Material tape, bool gaps = false) { for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) for (int m = 0; m < nz; m++) { if (gaps && j == ny - 1 && R(i * 5 + m) < 0.35f) continue; var c = at + new Vector3((i - (nx - 1) / 2f) * size.x * 1.03f, y + size.y * (j + 0.5f), (m - (nz - 1) / 2f) * size.z * 1.03f); float turn = (R(i + m * 3 + j * 7) - 0.5f) * 5; k.Box(a, c, size * 0.98f, turn, 0.5f, true, true); if (tape != null) k.Box(tape, c + Vector3.up * size.y * 0.495f, new Vector3(size.x * 0.13f, 0.006f, size.z * 0.985f), turn); } }
            switch (what)
            {
                case 0: Boxes(2, 2, 3, new Vector3(0.56f, 0.34f, 0.56f), M("#EEF3F5", 0.35f), M("#3E86C6", 0.4f)); break;
                case 1: for (int j = 0; j < 4; j++) for (int i = 0; i < 2; i++) for (int m = 0; m < 2; m++) { var c = at + new Vector3((i - 0.5f) * 0.57f, y + 0.1f + j * 0.19f, (m - 0.5f) * 0.57f + (R(j * 4 + i) - 0.5f) * 0.06f); k.Dome(M("#A88457"), c - Vector3.up * 0.04f, 0.30f, 0.16f, 14, 4); k.Box(M("#9A784D"), c - Vector3.up * 0.05f, new Vector3(0.5f, 0.13f, 0.5f), 0, 0.5f, true, true); if (j == 3) k.Box(M("#5B3B22"), c + Vector3.up * 0.118f, new Vector3(0.2f, 0.006f, 0.12f)); } break;
                case 2: k.Box(M("#5C6670", 0.45f), at + new Vector3(0, y + 0.36f, 0), new Vector3(1.12f, 0.72f, 1.08f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) k.Box(M("#454D55", 0.45f), at + new Vector3(-0.42f + i * 0.28f, y + 0.36f, e * 0.55f), new Vector3(0.06f, 0.66f, 0.03f)); k.Tube(M("#22262B", 0.3f), at + new Vector3(-0.2f, y + 0.72f, 0.1f), at + new Vector3(-0.2f, y + 0.92f, 0.1f), 0.29f, 20); k.Tube(M("#C9CED3", 0.7f), at + new Vector3(-0.2f, y + 0.9f, 0.1f), at + new Vector3(-0.2f, y + 0.93f, 0.1f), 0.17f, 16); k.Tube(M("#8E9CA8", 0.6f), at + new Vector3(0.35f, y + 0.78f, -0.45f), at + new Vector3(0.35f, y + 0.78f, 0.45f), 0.06f, 10); break;
                case 3: for (int i = 0; i < 3; i++) for (int m = 0; m < 3; m++) { var c = at + new Vector3((i - 1) * 0.38f, y, (m - 1) * 0.38f); k.Cyl(M("#3E5A4B", 0.4f), c, 0.15f, 0.34f, 14); for (int n = 0; n < 7; n++) { float a = n * 0.9f; var h = c + new Vector3(Mathf.Cos(a) * (n == 0 ? 0 : 0.11f), 0.52f + R(n + i * 9 + m * 31) * 0.12f, Mathf.Sin(a) * (n == 0 ? 0 : 0.11f)); k.Tube(M("#4C8F4A"), c + Vector3.up * 0.3f, h, 0.008f, 5); k.Dome(M(new[] { "#E2557A", "#F2C230", "#F5F3EC", "#C8452F" }[(i + m + n % 2) % 4]), h, 0.055f, 0.06f, 9, 3); } } break;
                case 4: k.Box(M("#4A2A1A", 0.6f), at + new Vector3(0, y + 0.22f, 0), new Vector3(0.66f, 0.42f, 1.9f), 0, 0.5f, true, true); k.Box(M("#5B3522", 0.65f), at + new Vector3(0, y + 0.48f, 0), new Vector3(0.52f, 0.12f, 1.78f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Tube(M("#C9A227", 0.7f), at + new Vector3(e * 0.37f, y + 0.26f, -0.7f), at + new Vector3(e * 0.37f, y + 0.26f, 0.7f), 0.018f, 8); foreach (float z in new[] { -0.55f, 0, 0.55f }) k.Box(M("#C9A227", 0.7f), at + new Vector3(e * 0.35f, y + 0.26f, z), new Vector3(0.05f, 0.07f, 0.04f)); } break;
                case 5: Boxes(2, 2, 2, new Vector3(0.56f, 0.46f, 0.56f), M("#C79A63"), M("#E5C58E", 0.4f)); { var c = at + new Vector3(0.1f, y + 0.92f, 0); var fur = M("#8A5A34", 0.1f); k.Dome(fur, c, 0.15f, 0.22f, 14, 5); k.Dome(fur, c + Vector3.up * 0.2f, 0.115f, 0.13f, 14, 5); foreach (int e in new[] { -1, 1 }) { k.Dome(fur, c + new Vector3(0.0f, 0.31f, e * 0.085f), 0.04f, 0.045f, 9, 3); k.Tube(fur, c + new Vector3(0.05f, 0.05f, e * 0.1f), c + new Vector3(0.24f, 0.03f, e * 0.13f), 0.05f, 9); } k.Dome(M("#D9B48A"), c + new Vector3(0.09f, 0.2f, 0), 0.05f, 0.05f, 9, 3); } break;
                case 11: k.Box(M("#C79A63"), at + new Vector3(0, y + 0.62f, 0), new Vector3(1.14f, 1.22f, 1.5f), 0, 0.5f, true, true); for (int e = -1; e <= 1; e += 2) { foreach (float z in new[] { -0.68f, 0, 0.68f }) k.Box(wood, at + new Vector3(e * 0.59f, y + 0.62f, z), new Vector3(0.04f, 1.22f, 0.12f)); k.Box(M("#B8322A", 0.3f), at + new Vector3(e * 0.6f, y + 0.95f, 0.33f), new Vector3(0.03f, 0.2f, 0.3f)); } k.Box(wood, at + new Vector3(0, y + 1.25f, 0), new Vector3(1.2f, 0.04f, 1.56f)); break;
                default: Boxes(2, 3, 3, new Vector3(0.56f, 0.36f, 0.38f), M(R(1) < 0.5f ? "#C79A63" : "#B98653"), M("#E5C58E", 0.4f), true); break;
            }
            if (what != 3 && what != 4 && what != 11) foreach (float x in new[] { -0.3f, 0.3f }) { float top = what == 0 ? 1.03f : what == 1 ? 0.88f : what == 2 ? 0.725f : what == 5 ? 0.93f : 0.73f; foreach (int e in new[] { -1, 1 }) k.Box(strap, at + new Vector3(x, y + top / 2, e * 0.592f), new Vector3(0.04f, top, 0.008f)); }
        }

        void FreightChanged(OwnedPlane p) { foreach (var st in stood) if (st.Own == p && st.Up) { Block(st, false); Pallets(st); Block(st, true); } }
        float freightDue; string freightWas;
        /// Pallets come and go as people ring, and as she comes and goes.
        void TradeTick()
        {
            StampWalk(); if (Time.unscaledTime < freightDue || Save.airline == null) return; freightDue = Time.unscaledTime + 1.1f; foreach (var st in stood) if (st.Up && st.Own != null && PalletsFor(st).Count != st.Freight) { FreightChanged(st.Own); break; }
            string day = Save.day.ToString(); if (freightWas != day) { freightWas = day; foreach (var p in Save.planes) { if (!p.hidHeld) continue; bool asked = false; foreach (var k in airAsks.Keys) asked |= k.StartsWith("customs" + p.tail); if (!asked) Air.Forgotten(p); } } CalderTick();
        }

        // ---------- The night side ----------

        bool NightReady { get { foreach (int n in Save.dealStock) if (n > 0) return true; return false; } }

        /// The hold of one of your planes, after dark or any other time nobody's looking.
        void NightItem(Stood st, List<RadialDial.Item> items)
        {
            var p = st.Own; if (p.trip != null || p.land != "") return; if (p.hid > 0) items.Add(new RadialDial.Item { Label = "Take it back out", Sub = p.hid + " " + Goods[p.hidGood].name.ToLowerInvariant() + ", in with the " + Airline.Covers[p.hidCover].name.ToLowerInvariant() + ". It goes with her next flight.", Icon = Airline.Covers[p.hidCover].icon, Pick = () => { Save.dealStock[p.hidGood] += p.hid; p.hid = p.hidPay = 0; FreightChanged(p); Toast("Back in the stash."); if (!Shooting) Save.Write(); } });
            else if (NightReady) items.Add(new RadialDial.Item { Label = "Something of yours", Sub = "In the hold, under somebody else's label. Room for " + Airline.HidRoom(st.S) + ".", Icon = "package", Pick = () => NightGoods(st) });
        }

        void NightGoods(Stood st)
        {
            var items = new List<RadialDial.Item>(); for (int i = 0; i < Goods.Length; i++) { int g = i; if (Save.dealStock[i] <= 0) continue; items.Add(new RadialDial.Item { Label = Goods[i].name, Sub = Save.dealStock[i] + " in the stash. Worth about $" + Mathf.RoundToInt(Goods[i].sell * 1.1f).ToString("N0") + " each, somewhere else.", Icon = "package", Tint = Shapes.Hex(Goods[i].color), Tag = Save.dealStock[i].ToString(), Pick = () => NightCover(st, g) }); }
            Hud.OpenDial("What goes in?", items, new RadialDial.Options { Icon = "crescent-moon", Text = CalderMood() });
        }

        void NightCover(Stood st, int good)
        {
            var items = new List<RadialDial.Item>(); var p = st.Own; var r = AirNext(p)?.r; for (int i = 0; i < Airline.Covers.Length; i++) { int c = i; var o = Airline.Covers[i]; int again = 0; foreach (int u in Save.airline.hidLately) if (u == i) again++; items.Add(new RadialDial.Item { Label = o.name, Sub = o.say + (again > 1 ? " They've seen a lot of this from you lately." : ""), Icon = o.icon, Tag = again > 1 ? "again?" : null, Pick = () => NightMuch(st, good, c) }); }
            Hud.OpenDial("Under what?", items, new RadialDial.Options { Icon = "clipboard", Text = r != null ? "Her next flight goes to " + r.B.Name + "." : "She has nothing on her wheel, so it goes where you fly her." });
        }

        void NightMuch(Stood st, int good, int cover)
        {
            var p = st.Own; int have = Save.dealStock[good], room = Airline.HidRoom(st.S); var r = AirNext(p)?.r; var items = new List<RadialDial.Item>(); int last = 0; foreach (var (part, say) in new[] { (0.25f, "A few boxes"), (0.55f, "Half the pallet"), (1f, "All that fits") })
            {
                int n = Mathf.Min(have, Mathf.Max(1, Mathf.RoundToInt(room * part))); if (n == last) continue; last = n; int street = n * Goods[good].sell; string worth = r != null ? "About $" + Mathf.RoundToInt(street * Airline.HidWorth(r.B, r.Km)).ToString("N0") + " in cash you can't bank. " + Feeling(Air.HidRisk(p, cover, n, r)) : "More the further you take it.";
                items.Add(new RadialDial.Item { Label = say, Sub = worth, Tag = n.ToString(), Icon = Airline.Covers[cover].icon, Pick = () => { p.hid = n; p.hidGood = good; p.hidCover = cover; p.hidPay = street; p.hidHeld = p.hidSold = false; Save.dealStock[good] -= n; FreightChanged(p); PlayClip(CarSound.Any("thud"), 0.4f); Sfx("impactPlate_heavy_001", 0.3f); Hud.Say(Pick("It's on the pallet. Nobody saw.", "Loaded. It even smells right.", "One pallet of " + Airline.Covers[cover].name.ToLowerInvariant() + ". Mostly."), Hud.Mint, 3); if (!Shooting) Save.Write(); } });
            }
            Hud.OpenDial("How much?", items, new RadialDial.Options { Icon = Airline.Covers[cover].icon, Text = CalderMood() });
        }
        static string Feeling(float risk) => risk < 0.09f ? "It feels fine." : risk < 0.17f ? "Your hands are a little damp." : risk < 0.3f ? "You've got a bad feeling." : "This is a terrible idea.";
        string CalderMood() { float e = Save.airline.eye; return e < 12 ? "Nobody's looking at your planes." : e < 32 ? "Somebody's been asking about your planes." : e < 60 ? "Agent Calder knows your tail numbers by heart." : "Calder is one phone call from a warrant. Fly clean for a while."; }

        /// It's sold, over there.
        void NightSold(OwnedPlane p, int cash) { DirtyEarn(cash); Toast("+$" + cash.ToString("N0") + " dirty  ·  " + p.hid + " " + Goods[Mathf.Clamp(p.hidGood, 0, Goods.Length - 1)].name.ToLowerInvariant() + " out of the " + p.Spec.Name); }

        /// They found it. All: the agent and everybody she could bring.
        void NightBusted(OwnedPlane p, bool all)
        {
            Save.heat = Mathf.Min(100, Save.heat + (all ? 30 : 12)); bool out1 = p.trip != null && p.trip.mine || p.land != ""; if (!out1) p.shopDay = Mathf.Max(p.shopDay, Save.day + (all ? 3 : 2)); if (all) { Save.wanted = Mathf.Max(Save.wanted, 2); lostFor = 0; copClock = 6; PlayClip(CarSound.Clip("siren"), 0.4f); }
            Notify("busted" + p.tail + Save.day, "Hank", out1 ? "They took it all, and they've written your name down." : "They're keeping the " + p.Spec.Name + " for " + (all ? "three days" : "two days") + ". They're going through her with tweezers.", null, null, 6); FreightChanged(p);
        }

        // ---------- The officer and the dog ----------

        Transform stamp; Pup stampDog; Avatar stampMan; float stampT; Vector3 stampAt, stampTo; Stood stampFor;
        /// You flew it there yourself, so you get to stand and watch.
        void StampCome(Stood st)
        {
            if (stamp != null) Destroy(stamp.gameObject); var q = Quaternion.Euler(0, st.Yaw, 0); var s = st.S; stampAt = st.At + q * new Vector3(s.Half + 3.4f, 0, s.NoseD * 0.4f); stampTo = st.At + q * new Vector3(s.Half + 2.4f, 0, s.Z(s.Length * 0.56f)); stamp = new GameObject("Customs").transform; stamp.SetParent(transform, false); stampFor = st;
            float Y(Vector3 p) => PocketPet.Town.GroundY(p.x, p.z, st.At.y + 1); stampMan = Avatar.Spawn(stamp, "Suit_Male", 2, 1, 103, 1, "Customs officer"); stampMan.transform.SetPositionAndRotation(new Vector3(stampAt.x, Y(stampAt), stampAt.z), Quaternion.Euler(0, st.Yaw + 180, 0)); stampDog = Pup.Spawn(stamp, "Husky", "customs dog", Shapes.Hex("#B98A5A"), new Vector3(stampAt.x, Y(stampAt), stampAt.z), 1); stampT = 0;
        }
        void StampWalk()
        {
            if (stamp == null) return; float dt = Mathf.Min(Time.deltaTime, 0.1f); stampT += dt; var me = InPlane && flyer != null ? flyer.Pos : You.transform.position; if (stampT > 55 || stampFor == null || !stampFor.Up && !InCabin && !InPlane || Flat(me - stampAt).magnitude > 160) { Destroy(stamp.gameObject); stamp = null; return; }
            // Down along her side to the hold, a good long sniff, and back.
            float far = Flat(stampTo - stampAt).magnitude, walk = far / 1.25f, u = stampT < walk ? stampT / walk : stampT < walk + 14 ? 1 : Mathf.Max(0, 1 - (stampT - walk - 14) / walk); bool moves = u > 0.001f && u < 0.999f, home = stampT > walk + 14; var dir = Flat(stampTo - stampAt).normalized * (home ? -1 : 1); var side = new Vector3(dir.z, 0, -dir.x);
            void Put(Transform t, Vector3 p, Vector3 look) { p.y = PocketPet.Town.GroundY(p.x, p.z, stampAt.y + 1); t.position = p; if (look.sqrMagnitude > 0.01f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(look), 1 - Mathf.Exp(-7 * dt)); } var c = Vector3.Lerp(stampAt, stampTo, u); var sniff = !moves && !home && stampT > walk ? new Vector3(Mathf.Sin(stampT * 0.9f), 0, Mathf.Cos(stampT * 0.7f)) * 0.7f : Vector3.zero;
            Put(stampMan.transform, c + side * 0.45f, moves ? dir : side * -1); stampMan.Play(moves ? "walk" : "idle"); Put(stampDog.transform, c - side * 0.5f + dir * 0.4f + sniff, moves ? dir : sniff); stampDog.Play(moves || sniff.sqrMagnitude > 0 ? "walk" : "idle");
        }

        /// The ones who aren't regulars talk about what's on their mind.
        string SpecialSays(string who) => who switch
        {
            "vip" => Pick("\"You haven't seen me.\"", "\"You own this whole thing? Good. Somebody normal should.\"", "\"Do you have any chips that aren't gold? People keep giving me gold chips.\""),
            "team" => Pick("\"Cap-TAIN! Cap-TAIN!\"", "\"Coach says if we win you get a jersey.\"", "\"My knees are in row twelve. I'm in row fourteen.\"", "\"Nobody say the score. Nobody. I'm recording it.\""),
            "patient" => Pick("\"Is it far?\"", "\"The nurse let me pick the window.\"", "\"You're doing fine. I keep telling them you're doing fine.\""),
            "first" => Pick("\"Who's holding the wheel right now?\"", "\"I've read the card. Both sides.\"", "\"It's a very nice plane. When does it stop?\""),
            _ => null
        };

        // ---------- Agent Calder ----------

        Avatar calder; Thing calderSpot; int calderDay = -1; Stood calderAt; float calderGo;
        /// Some days, when she has a reason to, she's just standing there next to one of your planes.
        void CalderTick()
        {
            if (calder != null)
            {
                bool far = Flat(calder.transform.position - You.transform.position).magnitude > 95; if (far || calderAt == null || !calderAt.Up || InPlane || calderGo > 0 && Time.time > calderGo) { Destroy(calder.gameObject); if (calderSpot != null) Destroy(calderSpot.gameObject); calder = null; calderSpot = null; calderAt = null; calderGo = 0; } return;
            }
            var a = Save.airline; if (a.eye < 38 || calderDay == Save.day || InPlane || InCar || InCabin || Abroad.Here != null || Shooting && !calderShot) return; Stood by = null; float low = 48; foreach (var st in stood) { if (st.Own == null || !st.Up || DockOf(st.Own) != null) continue; float d = Flat(st.At - You.transform.position).magnitude; if (d < low && d > 16) { low = d; by = st; } } if (by == null) return;
            calderDay = Save.day; if (!calderShot && UnityEngine.Random.value > 0.2f + a.eye * 0.006f) return; calderAt = by; var q = Quaternion.Euler(0, by.Yaw, 0); var at = by.At + q * new Vector3(-by.S.Half - 3.2f, 0, by.S.Z(by.S.Length * 0.6f)); at.y = PocketPet.Town.GroundY(at.x, at.z, by.At.y + 1); calder = Avatar.Spawn(transform, "Suit_Female", 1, 3, 1, 1, Airline.Agent); calder.transform.SetPositionAndRotation(at, Quaternion.Euler(0, by.Yaw + 90, 0)); calder.Play("idle");
            calderSpot = MtnSpot("calder", Airline.Agent, at + q * new Vector3(-1.1f, 0, 0), by.Yaw + 90, V3(1.4f, 2, 1.4f)); calderSpot.Add(new Act { Name = "Talk to her", Minutes = 0, Dial = true, OnDone = l => l.CalderDial() });
        }
        bool calderShot;

        void CalderDial()
        {
            if (calder == null || calderAt == null) return; var st = calderAt; var a = Save.airline; void Says(string line) { NpcLine(calder, line, 4.5f); calderGo = Time.time + 9; if (calderSpot != null) { Destroy(calderSpot.gameObject); calderSpot = null; } if (!Shooting) Save.Write(); }
            Hud.OpenDial(Airline.Agent, new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Lost something?", Sub = "Keep it light.", Icon = "eyes", Pick = () => { a.eye = Mathf.Clamp(a.eye + UnityEngine.Random.Range(-4, 4), 0, 100); Says(Pick("Not yet. I'm just counting your rivets.", "This one came home four hundred pounds lighter than she left. Isn't that something.", "I like planes. They always go where the paper says. Usually.")); } },
                new RadialDial.Item { Label = "Look inside", Sub = "Open the hold for her. You'd better be sure.", Icon = "light-bulb", Pick = () => { if (st.Own.hid > 0) { st.Own.hid = st.Own.hidPay = 0; a.eye = Mathf.Min(100, a.eye + 28); NightBusted(st.Own, false); Says("Well. Would you look at that."); } else { a.eye = Mathf.Max(0, a.eye - 18); Says(Pick("Huh. It's clean. It's very clean. Who cleans a hold like this?", "Nothing. All right. Have a good day.")); } } },
                new RadialDial.Item { Label = "Buy her a coffee", Sub = "She looks like she's been up since four.", Icon = "hot-beverage", Tag = "$6", Pick = () => { Spend(6, "Coffee"); a.eye = Mathf.Max(0, a.eye - 6); Says(Pick("Black, two sugars. You remembered. That's going in the file.", "You're the first one who ever offered. That doesn't mean I like you.")); } },
                new RadialDial.Item { Label = "Got a warrant?", Sub = "It's your ramp.", Icon = "door", Pick = () => { a.eye = Mathf.Min(100, a.eye + 4); Says(Pick("Not today. Ask me on Thursday.", "I'm on the public side of that line. I measured.")); } },
            }, new RadialDial.Options { Icon = "detective", Text = Pick("She doesn't turn round. \"Nice paint.\"", "She's writing down your tail number. She underlines it.", "She's eating sunflower seeds out of a paper bag.") });
        }
    }
}
