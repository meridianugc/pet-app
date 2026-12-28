using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The planes that stand about for you: the ones for sale on Summit's lot at Maple International (TownSummit.cs), and your own,
    /// wherever you left them. Walk up the steps and you're inside (LifeAboard.cs); the board at the nose buys, leases, paints and sells.
    /// A plane left on a road, a beach or a runway is brought home by the crew once you've gone.
    public partial class Life
    {
        /// One plane on the ground: for sale when nobody owns it.
        class Stood
        {
            public AirSpec S; public OwnedPlane Own; public Vector3 At, BaseAt; public float Yaw, BaseYaw; public bool Up, Back; public int Look;
            public Workplace.ConGate Con; public Jet.Livery Wear;      // at a gate, seen from inside the concourse
            public LostPlane Lost; public int Which, Done; public bool Home;      // one that isn't flying yet: out where it was lost, or in the yard
            public Transform T, Bits; public Thing Door, Deal; public int Freight; public readonly List<Rect> Solids = new List<Rect>(); public readonly List<(Rect r, float low, float high)> Tops = new List<(Rect, float, float)>();
            public Jet.Livery Paint => Wear != null ? Wear : Own != null ? Own.Paint : SummitPaint[Look % SummitPaint.Length];
        }
        readonly List<Stood> stood = new List<Stood>(); string stoodFor; float stoodDue;

        /// What the ones for sale wear.
        static readonly Jet.Livery[] SummitPaint =
        {
            new Jet.Livery { Name = "", Tail = "#1C2A44", Stripe = "#C9A227", Engine = "#F0F1F3", Text = "#1C2A44" }, new Jet.Livery { Name = "", Tail = "#B3261E", Stripe = "#2A2F35", Engine = "#F0F1F3", Text = "#B3261E" },
            new Jet.Livery { Name = "", Tail = "#0F6E66", Stripe = "#E8742A", Engine = "#0F6E66", Text = "#0F6E66" }, new Jet.Livery { Name = "", Tail = "#2D6CDF", Stripe = "#F2C230", Engine = "#F0F1F3", Text = "#2D6CDF" },
            new Jet.Livery { Name = "", Body = "#2A2F35", Belly = "#1C1F24", Tail = "#2A2F35", Stripe = "#C9CED4", Engine = "#1C1F24", Text = "#C9CED4" }, new Jet.Livery { Name = "", Tail = "#5E3FA8", Stripe = "#29B6C9", Engine = "#F0F1F3", Text = "#5E3FA8" },
        };

        OwnedPlane Owned(string id) => Save.planes.Find(p => p.id == id && p.find == 0);

        // ---------- Where each one stands ----------

        /// Room on your own field for planes, by stage: the spot, the way they face, and the widest wings and longest body that fit.
        static (Vector3 at, float yaw, float wide, float tall, bool grass)[] FieldSpots(int t) => t switch
        {
            1 => new[] { (V3(1693, 0, 748), 90f, 17f, 13f, true), (V3(1693, 0, 768), 90f, 17f, 13f, true), (V3(1693, 0, 788), 90f, 17f, 13f, true) },
            2 => new[] { (V3(1665, 0, 848), 90f, 18.4f, 17f, false), (V3(1665, 0, 868), 90f, 18.4f, 17f, false), (V3(1665, 0, 888), 90f, 18.4f, 17f, false) },
            3 => new[] { (V3(1598, 0, NorthStands[1]), 90f, 37f, 42f, false), (V3(1598, 0, NorthStands[3]), 90f, 37f, 42f, false), (V3(1640, 0, 1781), 90f, 18.4f, 17f, false), (V3(1640, 0, 1800), 90f, 18.4f, 17f, false), (V3(1640, 0, 1819), 90f, 18.4f, 17f, false) },
            _ => new (Vector3, float, float, float, bool)[0],
        };

        /// A free spot on your own field that fits, if there is one.
        (Vector3 at, float yaw)? FieldSpot(OwnedPlane p)
        {
            var s = p.Spec; foreach (var (spot, yaw, wide, tall, grass) in FieldSpots(FieldTier))
            {
                if (s.Span * 2 > wide || s.Length > tall || grass && !s.Grass || tall > 20 && s.Length < 20) continue; var at = tall > 20 ? spot + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, s.Length - s.NoseD) : spot;
                if (!Save.planes.Exists(o => o != p && Flat(o.At - at).magnitude < 9)) return (at, yaw);
            }
            return null;
        }

        static (Vector3 at, float yaw) SummitSpot(string id) => PocketPet.Town.SummitSpot(id);
        /// Which one is out on each of Summit's stands. They swap overnight, or when you ask for another.
        readonly int[] summitOut = new int[PocketPet.Town.SummitSets.Length]; int summitDay = -1;
        string SummitNow(int stand) { var set = PocketPet.Town.SummitSets[stand]; return set[summitOut[stand] % set.Length]; }
        void SummitTurn(Vector3 me) { if (summitDay == Save.day || Shooting || Flat(me - V3(1395, 0, 1700)).magnitude < 330) return; summitDay = Save.day; for (int i = 0; i < summitOut.Length; i++) summitOut[i] = (Save.day + i * 5) % PocketPet.Town.SummitSets[i].Length; stoodFor = null; }
        void SummitBring(string id) { int i = PocketPet.Town.SummitSet(id); if (i < 0) return; summitOut[i] = System.Array.IndexOf(PocketPet.Town.SummitSets[i], id); summitDay = Save.day; stoodFor = null; stoodDue = 0; }

        /// Her own stand when she isn't at your field: Summit's, or the yard for one you brought back.
        static (Vector3 at, float yaw) HomeOf(OwnedPlane p) => p.gate > 0 && MapleGates.Of(p.gate - 1) is MapleGates.Stand dock ? (dock.Spot(p.Spec), dock.Yaw) : p.find > 0 ? LostPlane.Yard[p.find - 1] : p.stand > 0 ? PocketPet.Town.FleetSpot(p.stand, p.Spec) : SummitSpot(p.id);
        /// The smallest free stand on Fleet Row she fits, or 0.
        int FleetFree(AirSpec s) { int best = 0; float low = 999; var all = PocketPet.Town.FleetStands; for (int i = 0; i < all.Length; i++) if (s.Span * 2 <= all[i].wide && s.Length <= (all[i].wide > 60 ? 78 : all[i].wide > 30 ? 50 : 30) && all[i].wide < low && !Save.planes.Exists(p => p.stand == i + 1)) { low = all[i].wide; best = i + 1; } return best; }
        bool OwnedAt(Vector3 at) => Save.planes.Exists(p => p.find == 0 && Flat(p.At - at).magnitude < 12);

        /// Everything that should be standing somewhere: one of each for sale unless yours is still on its spot, and all of yours.
        bool SummitOut(AirSpec s) { int i = PocketPet.Town.SummitSet(s.Id); return i >= 0 && SummitNow(i) == s.Id; }
        void PlanStood()
        {
            string key = FieldTier + ":" + string.Join("", summitOut); foreach (var p in Save.planes) key += p.id + "," + p.x.ToString("0") + "," + p.z.ToString("0") + ";"; foreach (var f in Save.lost) key += f.i + "/" + f.home + f.done + ";"; if (key == stoodFor) return; stoodFor = key;
            for (int i = stood.Count - 1; i >= 0; i--)
            {
                var st = stood[i]; bool keep = st.Lost != null ? LostStays(st) : st.Own != null ? Save.planes.Contains(st.Own) : SummitOut(st.S) && !OwnedAt(st.BaseAt); if (keep || st == flight || inCabin != null && inCabin.St == st) continue; Unstand(st); stood.RemoveAt(i);
            }
            foreach (var p in Save.planes) if (!stood.Exists(s => s.Own == p)) stood.Add(new Stood { S = p.Spec, Own = p, At = p.At, Yaw = p.yaw });
            for (int i = 0; i < summitOut.Length; i++)
            {
                var s = AirSpec.Of(SummitNow(i)); var (at, yaw) = SummitSpot(s.Id); if (stood.Exists(x => x.Own == null && x.Lost == null && x.S == s) || OwnedAt(at)) continue;
                stood.Add(new Stood { S = s, At = at, BaseAt = at, Yaw = yaw, BaseYaw = yaw, Look = i + summitOut[i] });
            }
            PlanLost();
        }

        // ---------- Every frame ----------

        void PlanesTick()
        {
            if (Town == null || InPlane && flight == null && flyCrashed) return; if (inCabin == null || !inCabin.Air) AboardTick(); if (InPlane) FlightCabinTick();
            var me = InPlane && flyer != null ? flyer.Pos : InCar && MyCar != null ? MyCar.transform.position : You.transform.position; if (InCabin && !inCabin.Air || aloft != null) return; bool away = Abroad.Here != null; if (!away && Time.unscaledTime >= stoodDue) LostTick(me); VanTick(me);
            // The one you're walking up to gets its insides ready.
            Stood near = GateReady(me); if (near != null) { ReadyTick(near); return; } float low = 26; if (!InPlane && !InCar && !fieldFlying) foreach (var st in stood) if (st.Up && st.Lost == null) { float d = Flat(DoorAt(st) - me).magnitude; if (d < low) { low = d; near = st; } }
            if (near != null && low < 17 || readyFor != null && readyFor != near) ReadyTick(near != null && low < 17 ? near : null);
            if (Time.unscaledTime < stoodDue) return; stoodDue = Time.unscaledTime + 0.3f; SummitTurn(me); PlanStood(); float show = InPlane ? 1300 : 700; Stood next = null; float best = show;
            foreach (var st in stood)
            {
                if (st == flight) continue; if (st.Own != null && (st.Own.shopDay > Save.day || AirAway(st.Own))) { if (!airMoving.Contains(st.Own.tail)) Unstand(st); continue; } float d = Flat(st.At - me).magnitude;
                if (!away && d > 150 && (st.Back || NeedsHome(st))) { Unstand(st); GoHome(st); st.Back = false; stoodFor = null; return; }
                if (st.Up && d > show * 1.25f) Unstand(st); else if (!st.Up && d < best) { best = d; next = st; }
            }
            if (next != null) Stand(next);
        }

        Vector3 DoorAt(Stood st) => DockOf(st.Own) is MapleGates.Stand dock && Flat(st.At - st.Own.At).magnitude < 3 ? dock.Steps.at : st.At + Quaternion.Euler(0, st.Yaw, 0) * st.S.Foot;

        /// Left where a plane can't stay: on a runway, a road, a beach, or anywhere that isn't an airport. The ones for sale always go back.
        bool NeedsHome(Stood st)
        {
            if (st.Lost != null) return false; if (st.Own == null) return Flat(st.At - st.BaseAt).magnitude > 1; if (st.Own.land != "" || st.Own.trip != null && st.Own.trip.mine) return false; var p = st.At; var home = HomeOf(st.Own); if (Flat(p - home.at).magnitude < 3) return false;
            foreach (var (spot, yaw, _, tall, _) in FieldSpots(FieldTier)) if (Flat(p - spot).magnitude < (tall > 20 ? 45 : 3) && Mathf.Abs(p.z - spot.z) < 3 && Mathf.Abs(Mathf.DeltaAngle(yaw, st.Yaw)) < 3) return false;
            return true;
        }

        /// The crew brings her in: to your own field if she's there and there's room, or else to her stand at Summit.
        void GoHome(Stood st)
        {
            if (st.Own == null) { st.At = st.BaseAt; st.Yaw = st.BaseYaw; return; }
            var p = st.Own; bool field = Town.FieldArea.Contains(new Vector2(p.x, p.z)), out1 = StripAt(p.At, 60) == null && !field && !PocketPet.Town.Paved(p.x, p.z); var spot = field || out1 ? FieldSpot(p) : null; var to = spot ?? HomeOf(p);
            p.At = st.At = to.at; p.yaw = st.Yaw = to.yaw; if (out1) { p.fuel = 1; Notify("planeback" + p.id + Save.day, "Hank", "Found your " + p.Spec.Name + " where you left her. She's at " + (spot != null ? FieldTiers[FieldTier].name : p.stand > 0 ? "Fleet Row, at Maple International" : "Summit, at Maple International") + " now, tank full.", null, null, 5); }
        }

        /// The field was rebuilt a size up: everything of yours on it gets a new spot.
        void PlanesReplaced()
        {
            foreach (var p in Save.planes) if (Town.FieldArea.Contains(new Vector2(p.x, p.z))) p.At = V3(0, 0, 0); foreach (var p in Save.planes) if (p.x == 0 && p.z == 0) { var to = FieldSpot(p) ?? HomeOf(p); p.At = to.at; p.yaw = to.yaw; }
            foreach (var st in stood) if (st.Own != null && st != flight && (inCabin == null || inCabin.St != st)) { Unstand(st); st.At = st.Own.At; st.Yaw = st.Own.yaw; } stoodFor = null;
        }

        // ---------- Standing there ----------

        void Stand(Stood st)
        {
            if (st.Up) Unstand(st); st.Up = true; if (st.Lost != null) { StandLost(st); return; } var s = st.S; var turn = Quaternion.Euler(0, st.Yaw, 0); var root = transform; st.At.y = PocketPet.Town.GroundY(st.At.x, st.At.z, st.At.y + 1);
            st.T = Airframe.Parked(root, s.Name, st.At, st.Yaw, s, st.Paint); var bits = new GameObject("Steps and board").transform; bits.SetParent(root, false); bits.SetPositionAndRotation(st.At, turn); st.Bits = bits;
            // The steps go up with the plane, so they aren't in its way when it leaves.
            var dock = DockOf(st.Own); if (dock == null) { var k = new Kit { Chart = true }; s.Steps(k, st.Own != null ? st.Own.fin : "#1C2A44"); k.Build(st.T, "Steps", true, true); }
            var board = new Kit { Chart = true }; bool sale = st.Own == null; var at = new Vector3(s.Half + 1.6f, 0, s.NoseD + 1.2f); if (sale) Board(board, at); board.Build(bits, "Board", true, true);
            if (sale) { var w = st.At + turn * (at + new Vector3(0, 1.62f, 0.07f)); Town.Sign(w + Vector3.up * 0.30f, st.Yaw, s.Name, "#1C2A44", 2.3f, 0.52f, bits); Town.Sign(w - Vector3.up * 0.26f, st.Yaw, "$" + Millions(s.Card.price), "#B3261E", 2.3f, 0.52f, bits); }
            Pallets(st); Block(st, true);
            // Two things to do: go up the steps, and the board (or the nose, when she's yours).
            var foot = DoorAt(st); st.Door = MtnSpot("planedoor" + s.Id + (st.Own != null ? st.Own.tail : ""), s.Name, foot, dock != null ? Quaternion.LookRotation(dock.Steps.up).eulerAngles.y : st.Yaw + 90, V3(1.6f, 2.2f, 1.2f)); st.Door.Add(new Act { Name = s.SitOnly ? "Climb in" : "Step aboard", Minutes = 0, Door = !s.SitOnly, Dial = true, OnDone = l => l.StepAboard(st) });
            var by = st.At + turn * (at + new Vector3(0, 0, 1.5f)); st.Deal = MtnSpot("plane" + s.Id + (st.Own != null ? st.Own.tail : ""), s.Name, by, st.Yaw + 180, V3(2.4f, 2.2f, 0.8f)); st.Deal.Add(new Act { Name = sale ? "See the price" : "Your " + s.Name, Minutes = 0, Dial = true, OnDone = l => l.PlaneDial(st) });
        }

        static void Board(Kit k, Vector3 at)
        {
            var steel = Shapes.Mat(Shapes.Hex("#2A2F35"), 0.4f); foreach (int e in new[] { -1, 1 }) k.Box(steel, at + new Vector3(e * 1.0f, 0.95f, 0), new Vector3(0.07f, 1.9f, 0.07f)); k.Box(steel, at + new Vector3(0, 1.62f, -0.02f), new Vector3(2.42f, 1.18f, 0.06f), 0, 0.5f, true, true); k.Box(steel, at + new Vector3(0, 0.03f, 0), new Vector3(2.3f, 0.06f, 0.55f));
        }

        static string Millions(int n) => n >= 1000000 ? (n / 1000000f).ToString(n % 1000000 == 0 ? "0" : "0.0") + " million" : n.ToString("N0");

        void Unstand(Stood st)
        {
            if (!st.Up) return; st.Up = false; Block(st, false); FreePlane(st.T); FreePlane(st.Bits); st.T = st.Bits = null; if (st.Door != null) Destroy(st.Door.gameObject); if (st.Deal != null) Destroy(st.Deal.gameObject); st.Door = st.Deal = null; if (readyFor == st) DropReady();
        }

        /// Its body, wheels and engines stop you and your car; planes in the air hit all of it. At an odd angle each piece becomes a row of small squares.
        void Block(Stood st, bool on)
        {
            foreach (var r in st.Solids) { Town.Solids.Remove(r); while (Car.Solids.Remove(r)) { } Abroad.Parked.Remove(r); } st.Solids.Clear(); st.Tops.Clear(); if (!on) return;
            if (st.Lost != null) return; var s = st.S; var q = Quaternion.Euler(0, st.Yaw, 0); bool square = Mathf.Abs(Mathf.DeltaAngle(st.Yaw, Mathf.Round(st.Yaw / 90) * 90)) < 2; var list = new List<Rect>(s.Footprint());
            if (!s.SitOnly && DockOf(st.Own) == null) { float x0 = -s.Half * 0.9f, x1 = s.Foot.x + 0.85f; list.Add(Rect.MinMaxRect(x1, s.Z(s.Entry) - (s.RollUp ? 0.85f : 0.4f), x0, s.Z(s.Entry) + (s.RollUp ? 0.85f : 0.4f))); }
            if (st.Own == null) list.Add(new Rect(s.Half + 0.45f, s.NoseD + 0.95f, 2.3f, 0.5f));
            if (st.Own != null && st.Freight > 0) list.Add(PalletSpot(s, st.Freight));
            void Put(Vector2 mid, float w, float h) { var c = st.At + q * new Vector3(mid.x, 0, mid.y); if (square && Mathf.Abs(Mathf.Sin(st.Yaw * Mathf.Deg2Rad)) > 0.7f) (w, h) = (h, w); var r = new Rect(c.x - w / 2, c.z - h / 2, w, h); Town.Solids.Add(r); Car.Solids.Add(r); st.Solids.Add(r); if (st.At.z < -5000) Abroad.Parked.Add(r); }
            foreach (var r in list)
            {
                if (square) { Put(r.center, r.width, r.height); continue; }
                float bit = Mathf.Clamp(Mathf.Min(r.width, r.height), 0.5f, 2.6f); int a = Mathf.Max(1, Mathf.RoundToInt(r.width / bit)), b = Mathf.Max(1, Mathf.RoundToInt(r.height / bit)); for (int i = 0; i < a; i++) for (int j = 0; j < b; j++) Put(new Vector2(Mathf.Lerp(r.xMin, r.xMax, (i + 0.5f) / a), Mathf.Lerp(r.yMin, r.yMax, (j + 0.5f) / b)), r.width / a * 0.9f, r.height / b * 0.9f);
            }
            void Air(float half, float back, float front, float low, float high) { float n = Mathf.Max(1, Mathf.Ceil(half / 4)); for (int i = 0; i < n; i++) { var c = st.At + q * new Vector3(Mathf.Lerp(-half, half, (i + 0.5f) / n), 0, (back + front) / 2); float w = square ? half / n : Mathf.Max(half / n, (front - back) / 2 * 0.7f), h = square ? (front - back) / 2 : w; if (square && Mathf.Abs(Mathf.Sin(st.Yaw * Mathf.Deg2Rad)) > 0.7f) (w, h) = (h, w); st.Tops.Add((new Rect(c.x - w, c.z - h, w * 2, h * 2), low, high)); } }
            for (float d = 0; d < s.Length; d += s.Half * 2) Air(s.Half * 0.9f, s.Z(Mathf.Min(d + s.Half * 2, s.Length)), s.Z(d), 0, s.Belly + s.Tall); Air(s.Span, s.Z(s.WingD + s.Root), s.Z(s.WingD), s.WingY - 0.5f, s.WingY + 1.4f); Air(0.4f, s.Z(s.Length), s.Z(s.FinD), s.Belly, s.FinTop);
        }

        bool HitStood(Vector3 p) { foreach (var st in stood) if (st.Up && (p - st.At).sqrMagnitude < 6400) foreach (var (r, lo, hi) in st.Tops) if (p.y > lo && p.y < hi && r.Contains(new Vector2(p.x, p.z))) return true; return false; }

        // ---------- The board at the nose ----------

        void PlaneDial(Stood st)
        {
            var s = st.S; var c = s.Card; var items = new List<RadialDial.Item>(); string runway = "Needs " + (c.need * 1.094f).ToString("N0") + " yards of runway" + (s.Grass ? ", and grass will do." : ", paved.");
            items.Add(new RadialDial.Item { Label = s.SitOnly ? "Climb in" : "Step inside", Sub = c.say, Icon = "door", Pick = () => StepAboard(st) });
            if (st.Own == null)
            {
                bool one = Owned(s.Id) != null && FleetFree(s) == 0; string had = "Every stand on Fleet Row that fits her is taken.";
                items.Add(new RadialDial.Item { Label = "Test flight", Sub = "Take her up, free. If you bend her, you pay for it.", Icon = "airplane-departure", Tag = "Free", Pick = () => { StepAboard(st); if (InCabin) Buckle(); } });
                items.Add(new RadialDial.Item { Label = "Buy", Sub = one ? had : Funds < c.price ? "You're $" + (c.price - Funds).ToString("N0") + " short." : "She's yours, keys and all. " + runway, Icon = "key", Tag = "$" + Millions(c.price), Enabled = !one && Funds >= c.price, Pick = () => TakePlane(st, false) });
                items.Add(new RadialDial.Item { Label = "Lease", Sub = one ? had : Funds < s.Down ? "Ten percent down is $" + s.Down.ToString("N0") + "." : "Ten percent now and $" + s.Daily.ToString("N0") + " a day. Miss three days in a row and they come and get her.", Icon = "handshake", Tag = "$" + Millions(s.Down) + " down", Enabled = !one && Funds >= s.Down, Pick = () => TakePlane(st, true) });
                int set = PocketPet.Town.SummitSet(s.Id); if (set >= 0) items.Add(new RadialDial.Item { Label = "Bring out another", Sub = "Summit has more this size round the back.", Icon = "airplane-arrival", Pick = () => SummitDial(st, set) });
            }
            else
            {
                if (st.Own.land != "" && Abroad.Here != null) items.Add(new RadialDial.Item { Label = "Crew van", Sub = "Into the terminal, and wherever you like from there. She'll wait.", Icon = "delivery-truck", Pick = () => VanTo(Abroad.Here.Arrive, Abroad.Here.ArriveYaw) });
                var p = st.Own; string no = FlyBlockMine(st); bool field = Town.FieldArea.Contains(new Vector2(p.x, p.z)); var spot = field ? null : FieldSpot(p);
                items.Add(new RadialDial.Item { Label = "Fly", Sub = no ?? runway, Icon = "airplane-departure", Enabled = no == null, Pick = () => { StepAboard(st); if (InCabin) Buckle(); } });
                { string shut = WorksNo(p); float worn = p.fit.Most; items.Add(new RadialDial.Item { Label = "Work on her", Sub = shut ?? (p.fit.light >= 0 ? "There's an amber light on. " : "") + (worn > 0.05f ? PartNames[p.fit.Worst] + " " + Mathf.RoundToInt(worn * 100) + "% worn. " : "Nothing's worn. ") + "Into the hall for repairs, engines, wings, seats and screens.", Icon = "wrench", Enabled = shut == null, Pick = () => WorksEnter(p) }); }
                items.Add(new RadialDial.Item { Label = "Paint", Sub = "Body, tail, stripe and engines, in your own colors.", Icon = "artist-palette", Tag = "$" + PaintCost(s).ToString("N0"), Pick = () => PaintDial(st) });
                int fill = FillCost(p); items.Add(new RadialDial.Item { Label = "Fill the tanks", Sub = p.fuel > 0.97f ? "They're full." : Mathf.RoundToInt(p.fuel * 100) + "% left.", Icon = "fuel-pump", Tag = "$" + fill.ToString("N0"), Enabled = p.fuel <= 0.97f && Funds >= fill, Pick = () => { Spend(fill, "Jet fuel"); p.fuel = 1; Toast("Tanks full."); } }); NightItem(st, items);
                if (OwnField && !field) items.Add(new RadialDial.Item { Label = "Send to Eastgate", Sub = spot == null ? (s.Length > 42 ? "Too big for the stands at Eastgate. She lives here." : FieldTier < 3 ? "No room for her there until the field grows." : "Every stand there is taken.") : "The crew flies her over and parks her for you.", Icon = "airplane-arrival", Enabled = spot != null, Pick = () => { Unstand(st); p.At = st.At = spot.Value.at; p.yaw = st.Yaw = spot.Value.yaw; stoodFor = null; Toast("The crew's taking her over to Eastgate."); if (!Shooting) Save.Write(); } });
                items.Add(new RadialDial.Item { Label = "Logbook", Sub = "Where she's been, what she's been through, and what people call her.", Icon = "open-book", Pick = () => OpenLogbook(st) }); items.Add(new RadialDial.Item { Label = "Your wings", Sub = "Check rides, medals and your best landing at every runway.", Icon = "military-medal", Pick = () => OpenPilotBook(st) });
                int back = p.leased ? 0 : Mathf.RoundToInt((c.price * (p.prize ? 0.2f : 0.65f) * Worth(p) * (1 - 0.12f * p.fit.Most) + p.fit.spent * 0.4f) / 1000) * 1000; items.Add(new RadialDial.Item { Label = p.leased ? "End the lease" : "Sell", Sub = p.leased ? "Hand her back. What you've paid stays paid." : p.fame > 1 ? "People know her name, so Summit pays " + Mathf.RoundToInt(65 * Worth(p)) + "% of the sticker." : "Summit takes her for 65% of the sticker" + (p.fit.spent > 0 ? ", and pays for some of what you've put into her." : "."), Icon = p.leased ? "waving-hand" : "money-bag", Tag = back > 0 ? "+$" + Millions(back) : "$" + p.daily.ToString("N0") + " a day", Pick = () => LetGoOf(st, back) });
            }
            Hud.OpenDial(s.Name, items, new RadialDial.Options { Icon = "airplane", Confirm = true, Text = (st.Own != null ? st.Own.tail + ". " : "") + c.seats + (Airline.Freight(s) ? " tons, " : " seats, ") + c.knots + " knots. " + runway + (st.Own != null && st.Own.leased ? " Leased: $" + st.Own.daily.ToString("N0") + " a day" + (st.Own.missed > 0 ? ", " + st.Own.missed + " missed." : ".") : "") });
        }

        /// The others that fit this stand, each a photo of the real thing. Pick one and it's out here in her place.
        void SummitDial(Stood st, int set)
        {
            var items = new List<RadialDial.Item>(); foreach (var id in PocketPet.Town.SummitSets[set])
            {
                var s = AirSpec.Of(id); var c = s.Card; var wear = SummitPaint[(set + System.Array.IndexOf(PocketPet.Town.SummitSets[set], id)) % SummitPaint.Length]; bool here = id == st.S.Id;
                items.Add(new RadialDial.Item { Label = s.Name, Sub = c.say + " " + c.seats + (Airline.Freight(s) ? " tons, " : " seats, ") + c.knots + " knots.", Tag = "$" + Millions(c.price), Current = here, Model = r => Airframe.Parked(r, s.Name, Vector3.zero, 0, s, wear).gameObject, ModelKey = "summit-" + id, Pick = () => { if (here || inCabin != null || !stood.Contains(st) || st.Own != null) return; SummitBring(id); PlanStood(); var next = stood.Find(x => x.Own == null && x.Lost == null && x.S.Id == id); if (next != null) Stand(next); Sfx("ui_click_002", 0.4f); } });
            }
            Hud.OpenDial("Which one?", items, new RadialDial.Options { Icon = "airplane", Confirm = true, Text = "They'll have her out here before you've turned round." });
        }

        /// What you can spend right now, the way the shops count it: clean money, topped up with dirty.
        int Funds => Mathf.Max(0, Save.money) + (Save.dealOn && Save.dirty > 0 ? Mathf.FloorToInt(Save.dirty / DirtyPremium) : 0);
        static int PaintCost(AirSpec s) => Mathf.Max(900, Mathf.RoundToInt(s.Card.price * 0.0015f / 100) * 100);
        static int FillCost(OwnedPlane p) => Mathf.Max(20, Mathf.CeilToInt((1 - p.fuel) * p.Spec.Card.price * 0.0002f));

        void TakePlane(Stood st, bool lease)
        {
            var s = st.S; int now = lease ? s.Down : s.Card.price; int stand = FleetFree(s); if (Funds < now || stand == 0 && Owned(s.Id) != null) return; Spend(now, s.Name);
            var paint = st.Paint; bool ours = OwnField && FieldTier >= 3 && Save.airline.term.dress && Save.airline.open; var p = new OwnedPlane { id = s.Id, tail = TailNumber(s), body = paint.Body, fin = ours ? Save.airline.hex : paint.Tail, stripe = ours ? Save.airline.trim : paint.Stripe, engine = ours ? Save.airline.hex : paint.Engine, name = "", leased = lease, daily = lease ? s.Daily : 0, paid = now, since = Save.day, stand = stand, At = st.At, yaw = st.Yaw };
            Save.planes.Add(p); Unstand(st); stood.Remove(st); stoodFor = null; stoodDue = 0; Burst(You.Head, Hud.Gold); Sfx("jingle_money", 0.6f); Toast(s.Name + " " + p.tail + (lease ? " is leased to you." : " is yours.")); Hud.Say(lease ? "Sign here, and here. First payment's tomorrow." : "Congratulations. She's fueled and pointed at the runway.", Hud.Mint, 4.5f); GainXp(Skill.Business, 60); if (!Shooting) Save.Write();
        }

        string TailNumber(AirSpec s)
        {
            var rng = new System.Random(Save.day * 97 + Save.money % 9973 + Save.planes.Count * 31); const string L = "ABCDEFGHJKLMNPQRSTUVWXYZ"; return "N" + rng.Next(100, 999) + L[rng.Next(L.Length)] + L[rng.Next(L.Length)];
        }

        void LetGoOf(Stood st, int back)
        {
            foreach (var c in Save.airline.crew) if (c.plane == st.Own.tail) c.plane = ""; 
            Save.planes.Remove(st.Own); Unstand(st); stood.Remove(st); stoodFor = null; stoodDue = 0; if (back > 0) Earn(back, "Sold the " + st.S.Name); else Toast("The " + st.S.Name + " went back."); if (!Shooting) Save.Write();
        }

        // ---------- Paint ----------

        static readonly (string name, string hex)[] PlanePaints =
        {
            ("White", "#F4F5F7"), ("Silver", "#C3C8CE"), ("Charcoal", "#2A2F35"), ("Black", "#15171A"), ("Navy", "#12315E"), ("Blue", "#2D6CDF"), ("Sky", "#7CC4F0"), ("Teal", "#0F6E66"),
            ("Green", "#2E7D4F"), ("Lime", "#A7D129"), ("Yellow", "#F2C230"), ("Gold", "#C9A227"), ("Orange", "#E8742A"), ("Red", "#C8372D"), ("Maroon", "#6E1423"), ("Pink", "#F06EA9"), ("Purple", "#5E3FA8"), ("Cream", "#F2E6C8"),
        };

        void PaintDial(Stood st)
        {
            var p = st.Own; var items = new List<RadialDial.Item>(); int cost = PaintCost(st.S);
            void Part(string name, string now, Action<string> put) => items.Add(new RadialDial.Item { Label = name, Sub = "Pick a color for the " + name.ToLower() + ".", Swatch = Shapes.Hex(now), Tag = "$" + cost.ToString("N0"), Enabled = Funds >= cost, Pick = () => ColorDial(st, name, now, put) });
            Part("Body", p.body, h => p.body = h); Part("Tail", p.fin, h => p.fin = h); Part("Stripe", p.stripe, h => p.stripe = h); Part("Engines", p.engine, h => p.engine = h);
            items.Add(new RadialDial.Item { Label = "Name", Sub = p.name == "" ? "Put a name down her side." : p.name, Icon = "pencil", Tag = "$" + cost.ToString("N0"), Enabled = Funds >= cost, Pick = () => NameOnSide(st) });
            Hud.OpenDial("Paint", items, new RadialDial.Options { Icon = "artist-palette", Offset = new Vector2(works != null ? 330 : 0, 0), Closed = works != null ? (Action)WorksBack : null });
        }

        void ColorDial(Stood st, string part, string now, Action<string> put)
        {
            var items = new List<RadialDial.Item>(); foreach (var (name, hex) in PlanePaints) items.Add(new RadialDial.Item { Label = name, Swatch = Shapes.Hex(hex), Current = hex == now, Pick = () => { if (hex == now) { PaintDial(st); return; } int cost = PaintCost(st.S); if (Funds < cost) return; Spend(cost, "Paint"); put(hex); Repaint(st); PaintDial(st); } });
            Hud.OpenDial(part, items, new RadialDial.Options { Icon = "artist-palette", Closed = () => PaintDial(st) });
        }

        void Repaint(Stood st) { if (works != null) StartCoroutine(WorksSwap(works, () => { })); if (st.Up) Stand(st); if (!Shooting) Save.Write(); }

        void NameOnSide(Stood st) => AskWords("NAME", st.Own.name, 16, v => { if (v == st.Own.name) return; int cost = PaintCost(st.S); if (Funds < cost) return; Spend(cost, "Lettering"); st.Own.name = v; Repaint(st); });

        // ---------- Every morning ----------

        void PlanesNewDay()
        {
            Rumor(); PlaneNames(); PlanesFromAbroad();
            for (int i = Save.planes.Count - 1; i >= 0; i--)
            {
                var p = Save.planes[i]; if (!p.leased) continue; var s = p.Spec;
                if (Save.money >= p.daily) { Save.money -= p.daily; p.paid += p.daily; p.missed = 0; if (p.paid >= s.Card.price * 1.15f) { p.leased = false; p.daily = 0; Notify("planepaid" + p.id, "Summit", "That was the last payment on the " + s.Name + ". She's all yours.", null, null, 6); } continue; }
                p.missed++; if (p.missed < 3) { Notify("planedue" + p.id + Save.day, "Summit", "We couldn't collect $" + p.daily.ToString("N0") + " for the " + s.Name + ". " + (p.missed == 2 ? "She's locked until you pay. One more and we take her back." : "We'll try again tomorrow."), null, null, 6); continue; }
                if (flight != null && flight.Own == p || inCabin != null && inCabin.St.Own == p) { p.missed = 2; continue; }
                Save.planes.RemoveAt(i); foreach (var st in stood) if (st.Own == p) { Unstand(st); stood.Remove(st); break; } stoodFor = null; Notify("planegone" + p.id, "Summit", "Three payments missed. We've taken the " + s.Name + " back.", null, null, 7);
            }
        }
    }
}
