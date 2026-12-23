using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A corner you hold at one of the city spots, maybe with a dealer working it.
    [Serializable]
    public class CityCorner
    {
        public string crew;             // the Markets entry it sits on
        public string dealer = "";      // "" = nobody working it
        public int day, sold, pay;      // last day's numbers
    }

    /// Corners in every city. Every buyer spot (the same ones the Market app and bulk orders
    /// point to, in Maple City, Silver Bay, Palm Shores and Pinecrest) has people standing
    /// around who'll buy, at that spot's street price. Claim the corner and put a dealer on it,
    /// and it sells from your stash every day: more money in, and stock draining faster, so
    /// the daily corner report is something to watch. All in-game fiction.
    public partial class Life
    {
        const int CornerClaim = 6000, CornerDealerFee = 1500, CornerDaily = 30;
        static readonly string[] CornerDealerPool = { "Rico", "Shay", "Bones", "Vee", "Mookie", "Tasha", "Junior", "Pacho", "Lil Ray", "Keisha", "Smalls", "Dutch" };
        static readonly string[] CornerHeads = { "Ayo, you holding?", "What you got?", "Been waiting on somebody like you.", "Quick, before security comes back." };

        class CornerCrowd
        {
            public Market M;
            public GameObject Flag;
            public readonly List<Avatar> People = new List<Avatar>();
        }
        readonly Dictionary<string, CornerCrowd> crowds = new Dictionary<string, CornerCrowd>();
        readonly HashSet<Avatar> cornerSoldTo = new HashSet<Avatar>();
        float cornerClock;
        int cornerSoldDay = -1;

        CityCorner CornerOf(Market m) => Save.corners.Find(c => c.crew == m.Crew);

        /// Twice a second: buyers show up at spots near you and leave the ones you're far from.
        void CornersTick()
        {
            cornerClock += Time.deltaTime;
            if (cornerClock < 0.5f) return;
            cornerClock = 0;
            if (cornerSoldDay != Save.day) { cornerSoldDay = Save.day; cornerSoldTo.Clear(); }
            var me = You.transform.position;
            foreach (var m in Markets)
            {
                float d = Flat(m.At - me).magnitude;
                bool want = Save.dealOn && !Save.kingpinMode && d < 60;
                crowds.TryGetValue(m.Crew, out var c);
                if (want && c == null) crowds[m.Crew] = BuildCrowd(m);
                else if (!want && c != null && d > 90) { ClearCrowd(c); crowds.Remove(m.Crew); }
            }
        }

        CornerCrowd BuildCrowd(Market m)
        {
            var c = new CornerCrowd { M = m };
            c.Flag = MakeCornerFlag(m);
            var corner = CornerOf(m);
            int n = 3 + (int)((m.Premium - 0.8f) * 10);
            for (int i = 0; i < n; i++)
            {
                var spot = m.At + Quaternion.Euler(0, i * (360f / n) + 20, 0) * Vector3.forward * (2.2f + i % 2 * 1.3f);
                if (!Town.Walkable(spot)) spot = m.At + new Vector3(i * 1.2f - 2, 0, 1.5f);
                var look = Avatar.Bodies[(m.Crew.Length * 7 + i * 3) % Avatar.Bodies.Length].model;
                var a = Avatar.Spawn(Town.transform, look, (i * 2 + m.Crew.Length) % 6, (i * 3) % 8, (i * 5 + 1) % 12, i % 8, "Buyer");
                a.transform.position = spot;
                a.transform.rotation = Quaternion.LookRotation(Flat(m.At - spot) + Vector3.forward * 1e-4f);
                a.Play("idle", false, true);
                var col = a.gameObject.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.4f;
                var t = a.gameObject.AddComponent<Thing>();
                t.Id = "cornerbuyer"; t.Title = m.Crew;
                t.Stand = spot + (m.At - spot).normalized * 1.0f; t.Face = Quaternion.LookRotation(Flat(spot - m.At) + Vector3.forward * 1e-4f).eulerAngles.y;
                var who = a; var mm = m;
                t.Add(new Act
                {
                    Name = "Sell to them", Minutes = 3, Anim = "pickup", Loop = false, Line = CornerHeads[i % CornerHeads.Length],
                    Blocked = s => !s.dealOn ? "Only with the after-dark side hustle" : s.wanted > 0 ? "Not with the police after you" : cornerSoldTo.Contains(who) ? "They already bought today" : CornerGood(mm) < 0 ? "Nothing they buy in your stash" : null,
                    OnDone = l => l.CornerSale(who, mm),
                });
                c.People.Add(a);
            }
            if (corner != null && corner.dealer != "")
            {
                // Your dealer, leaning on the pole.
                var dl = Avatar.Spawn(Town.transform, Avatar.Bodies[(corner.dealer.Length * 5) % Avatar.Bodies.Length].model, 2, 4, 4, 1, corner.dealer);
                dl.transform.position = m.At + new Vector3(-1.6f, 0, 0.6f);
                dl.transform.rotation = Quaternion.Euler(0, 90, 0);
                dl.Play("idle", false, true);
                c.People.Add(dl);
            }
            return c;
        }

        GameObject MakeCornerFlag(Market m)
        {
            var corner = CornerOf(m);
            var go = new GameObject("Corner " + m.Place);
            go.transform.SetParent(Town.transform, false);
            go.transform.position = m.At + new Vector3(-1.2f, 0, 0);
            var dark = Shapes.Mat(Shapes.Hex("#2C2F36"), 0.4f);
            Shapes.Cylinder(go.transform, new Vector3(0, 1.1f, 0), new Vector3(0.07f, 1.1f, 0.07f), dark, "Pole");
            var color = corner != null ? CrewColor : Shapes.Hex("#8A94A6");
            var cloth = Shapes.RoundedBox(go.transform, new Vector3(0.32f, 1.85f, 0), new Vector3(0.6f, 0.4f, 0.03f), Shapes.Mat(color, 0.3f), "Bandana", false, 0.02f);
            cloth.transform.localRotation = Quaternion.Euler(0, 0, -6);
            if (corner != null) Shapes.Ball(go.transform, new Vector3(0, 2.3f, 0), 0.16f, Shapes.Glow(color), "Glow");
            var col = go.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 1.1f, 0); col.height = 2.4f; col.radius = 0.4f;
            var t = go.AddComponent<Thing>();
            t.Id = "corner"; t.Title = m.Place + (corner != null ? " (your corner)" : "");
            t.Stand = go.transform.position + new Vector3(1.0f, 0, 0); t.Face = 270;
            var mm = m;
            t.Add(new Act { Name = "Corner options", Minutes = 0, OnDone = l => l.CornerDial(mm) });
            return go;
        }

        void ClearCrowd(CornerCrowd c)
        {
            foreach (var a in c.People) if (a != null) Destroy(a.gameObject);
            if (c.Flag != null) Destroy(c.Flag);
        }

        void RebuildCrowd(Market m)
        {
            if (crowds.TryGetValue(m.Crew, out var c)) { ClearCrowd(c); crowds[m.Crew] = BuildCrowd(m); }
        }

        /// What a corner buys: what this crowd likes if you have it, otherwise the best street
        /// product you're holding. Velvet and Halo are bulk only, so never on a corner.
        int CornerGood(Market m)
        {
            if (m.Likes < Velvet && Save.dealStock[m.Likes] > 0) return m.Likes;
            for (int g = Crystal; g >= 0; g--) if (Save.dealStock[g] > 0 && !GoodLocked(g)) return g;
            return -1;
        }

        void CornerSale(Avatar who, Market m)
        {
            var lanes = StreetLanes();
            int g = lanes.Count == 0 ? -1 : lanes.Contains(m.Likes) && UnityEngine.Random.value < 0.4f ? m.Likes : lanes[UnityEngine.Random.Range(0, lanes.Count)];
            if (g < 0) { Toast("You're out of anything they buy.", true); return; }
            int qty = Mathf.Min(Save.dealStock[g], UnityEngine.Random.Range(1, 4) + (m.Premium >= 0.95f ? 2 : 0));
            if (UnityEngine.Random.value < BustRisk() * 0.8f) { Busted(); return; }
            int pay = qty * StreetPrice(g, m.At);
            Save.dealStock[g] -= qty;
            Save.heat = Mathf.Min(100, Save.heat + 4 + g * 2);
            Save.dealSales += qty;
            Save.lastDealDay = Save.day;
            DirtyEarn(pay);
            BrandSold(g, qty);
            cornerSoldTo.Add(who);
            if (who != null) NpcLine(who, Lines.BuyerThanks());
            Sfx("jingle_money", 0.4f);
            Toast(qty + " " + Goods[g].name.ToLower() + " at " + m.Place + ". +$" + pay.ToString("N0") + " dirty   Heat " + Mathf.RoundToInt(Save.heat) + "/100", Save.heat >= 60);
        }

        void CornerDial(Market m)
        {
            var corner = CornerOf(m);
            var items = new List<RadialDial.Item>();
            if (corner == null)
                items.Add(new RadialDial.Item { Label = "Claim this corner", Icon = "triangular-flag", Tag = "$" + CornerClaim.ToString("N0"), Sub = "Pay off the locals. Then you can put a dealer here", Enabled = Save.money + Save.dirty >= CornerClaim && DealRank >= 1, Pick = () => { PayMixed(CornerClaim); Save.corners.Add(new CityCorner { crew = m.Crew, day = Save.day }); Sfx("jingle_skill", 0.5f); Toast(m.Place + " is your corner now. Put a dealer on it."); RebuildCrowd(m); if (!Shooting) Save.Write(); } });
            else if (corner.dealer == "")
                items.Add(new RadialDial.Item { Label = "Put a dealer here", Icon = "man-standing", Tag = "$" + CornerDealerFee.ToString("N0"), Sub = "Sells about " + CornerQty(m) + " bags of each product a day from your stash, you keep 60%", Enabled = Save.money + Save.dirty >= CornerDealerFee, Pick = () => { PayMixed(CornerDealerFee); corner.dealer = NewCornerDealer(); Sfx("jingle_skill", 0.5f); Toast(corner.dealer + " is working " + m.Place + ". Keep your stash full."); RebuildCrowd(m); if (!Shooting) Save.Write(); } });
            else
            {
                items.Add(new RadialDial.Item { Label = corner.dealer, Icon = "man-standing", Tag = corner.sold > 0 ? "+$" + corner.pay.ToString("N0") : null, Sub = corner.sold > 0 ? "Moved " + corner.sold + " bags last day" : "Working the corner", Enabled = false });
                items.Add(new RadialDial.Item { Label = "Pull " + corner.dealer, Icon = "cross-mark", Sub = "Nobody works this corner until you hire again", Pick = () => { corner.dealer = ""; RebuildCrowd(m); } });
            }
            if (corner != null) items.Add(new RadialDial.Item { Label = "Give up the corner", Icon = "white-flag", Sub = "Walk away from " + m.Place, Pick = () => { Save.corners.Remove(corner); RebuildCrowd(m); } });
            Hud.OpenDial(m.Place, items, new RadialDial.Options { Icon = "triangular-flag", Text = m.City + ". Buyers here: " + m.Crew.ToLower() + ". Street price for " + Goods[Mathf.Max(0, CornerGood(m))].name.ToLower() + ": $" + StreetPrice(Mathf.Max(0, CornerGood(m)), m.At) + ". You hold " + Save.corners.Count + " corner" + (Save.corners.Count == 1 ? "" : "s") + "." });
        }

        string NewCornerDealer()
        {
            foreach (var n in CornerDealerPool) if (!Save.corners.Exists(c => c.dealer == n)) return n;
            return "Dealer " + (Save.corners.Count + 1);
        }

        int CornerQty(Market m) => Mathf.RoundToInt(CornerDaily * (0.6f + m.Premium) * (m.City == "Maple" ? 1f : 1.3f));

        /// Once a day: every staffed corner sells from your stash. A short daily report shows
        /// what came in, what went out, and how long the stock will last at this pace.
        void CornersNewDay()
        {
            if (!Save.dealOn || Save.corners.Count == 0) return;
            int bags = 0, cash = 0, dry = 0, robbed = 0;
            var used = new int[Goods.Length];
            foreach (var c in Save.corners)
            {
                c.sold = 0; c.pay = 0;
                if (c.dealer == "") continue;
                var m = Markets.Find(x => x.Crew == c.crew);
                if (m == null) continue;
                if (UnityEngine.Random.value < 0.05f) { robbed++; c.dealer = ""; continue; }
                var lanes = StreetLanes();
                if (lanes.Count == 0) { dry++; continue; }
                // Every product sells side by side; what this crowd likes sells half again as much.
                foreach (int g in lanes)
                {
                    int n = Mathf.Min(Save.dealStock[g], Mathf.RoundToInt(CornerQty(m) * (g == m.Likes ? 1.5f : 1f)));
                    Save.dealStock[g] -= n; used[g] += n;
                    c.sold += n; c.pay += Mathf.RoundToInt(n * StreetPrice(g, m.At) * DealerShare);
                }
                bags += c.sold; cash += c.pay;
            }
            if (cash > 0) DirtyEarn(cash);
            Save.dealSales += bags;
            Save.heat = Mathf.Min(100, Save.heat + Save.corners.FindAll(c => c.dealer != "").Count * 0.8f);
            Save.probe = Mathf.Min(100, Save.probe + Save.corners.FindAll(c => c.dealer != "").Count * 0.4f);
            // How long the stash lasts at today's pace.
            int left = int.MaxValue;
            for (int g = 0; g < Goods.Length; g++) if (used[g] > 0) left = Mathf.Min(left, Save.dealStock[g] / used[g]);
            string last = left == int.MaxValue ? "" : left == 0 ? " Your corners ran dry: restock now." : " Stock lasts about " + left + " more day" + (left == 1 ? "" : "s") + " at this pace.";
            Notify("corners" + Save.day, "Your corners", bags + " bags moved on " + Save.corners.FindAll(c => c.dealer != "").Count + " corners. +$" + cash.ToString("N0") + " dirty." + last + (robbed > 0 ? " " + robbed + " dealer" + (robbed == 1 ? " got" : "s got") + " robbed and quit." : "") + (dry > 0 ? " " + dry + " corner" + (dry == 1 ? " is" : "s are") + " out of product." : ""), "Kingpin", () => OpenMarket(4), 7);
        }

        // ---------- Screenshot tour ----------

        IEnumerator CornerShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            Save.day = 31; Save.minute = 19 * 60;
            Save.money = 60000; Save.dirty = 200000; Save.dealOn = true; Save.dealSales = 2000; Save.stash = true; Save.cartel = true;
            Save.turf = new[] { 1, 1, 1, 1, 1, 1 };
            Save.dealStock = new[] { 80, 40, 120, 60, 200, 150, 400, 100, 50 };
            var lodge = Markets.Find(m => m.City == "Pinecrest") ?? Markets[0];
            Save.corners.Clear();
            Save.corners.Add(new CityCorner { crew = lodge.Crew, dealer = "Rico", day = 29 });
            var bay = Markets.Find(m => m.City == "Silver Bay");
            if (bay != null) Save.corners.Add(new CityCorner { crew = bay.Crew, dealer = "Shay", day = 29 });
            You.Place(lodge.At + new Vector3(5, 0, -4), 300);
            for (int i = 0; i < 6; i++) { cornerClock = 1; CornersTick(); yield return null; }
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = lodge.At + Vector3.up; Rig.Yaw = 300; Rig.Pitch = 18; Rig.Distance = 11;
            yield return snap("740-corner-crowd", 3.0f);
            CornerDial(lodge);
            yield return snap("741-corner-dial", 1.2f);
            Hud.CloseModal();
            CornersNewDay();
            yield return snap("742-corner-report", 1.5f);
            OpenMarket(4);
            yield return snap("743-kingpin-corners", 1.5f);
            Hud.CloseModal();
            foreach (var c in crowds.Values) ClearCrowd(c);
            crowds.Clear();
            Save.corners.Clear();
            Save.dealOn = false; Save.stash = false; Save.cartel = false; Save.dealStock = new int[9]; Save.dirty = 0; Save.turf = new int[6];
        }
    }
}
