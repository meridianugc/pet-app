using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Pinecrest part 3, the after-dark side (all in-game fiction): bulk buyers in the
    /// mountains (the ski crowd pays the most on weekends), the Mesa Airstrip (cheaper plane
    /// drops that a storm can ground), a grow cabin in the woods (a hired grower, grow lights,
    /// and a power bill that can tip off the cops), a lab in the old Silver Queen mine (cook
    /// Crystal or Velvet without the plane, at the risk of fumes, a ranger and a raid), and the
    /// snowmobile run over the back side of the pass (the one route that skips the state
    /// trooper checkpoint). Halo still only comes in off the plane.
    public partial class Life
    {
        public const int MesaPrice = 150000, GrowPrice = 60000, LabPrice = 120000, GrowerWage = 300, LightsPrice = 25000;
        public const int CrystalBatchCost = 12000, VelvetBatchCost = 20000;
        Thing mesaCrate;

        int MesaCost(int g, int qty) => Mathf.RoundToInt(Goods[g].buy * 0.35f * qty);

        void SetUpPineDeal()
        {
            // Bulk buyers in the mountains. Pinecrest is on the road network, so cars reach it too
            // (past the trooper checkpoint on the pass).
            AddMarket(new Market { Crew = "Ski crowd", Place = "the Summit Ski Resort lodge", City = "Pinecrest", At = Town.SkiLodgeDoor + new Vector3(6, 0, -10), Premium = 0.97f, Likes = Velvet });
            AddMarket(new Market { Crew = "Mill hands", Place = "Ridgeline Lumber", City = "Pinecrest", At = new Vector3(-1258, 0, -60), Premium = 0.86f, Likes = Crystal });
            AddMarket(new Market { Crew = "Cabin Ridge renters", Place = "Cabin Ridge", City = "Pinecrest", At = new Vector3(-1270, 0, Town.PineNorthZ + 6), Premium = 0.92f, Likes = 2 });

            // The Mesa Airstrip.
            {
                var t = MtnSpot("mesa", "Mesa Airstrip", Town.MesaHangar, 270, new Vector3(1.2f, 4, 5.4f));
                t.Add(new Act { Name = "Buy the airstrip · $" + MesaPrice.ToString("N0"), Minutes = 5, Line = "Cash. No paperwork.", Blocked = s => s.mesaOwned ? "It's yours" : !s.dealOn ? "A private strip in the hills. Nobody's selling to you" : s.money + s.dirty < MesaPrice ? "Needs $" + MesaPrice.ToString("N0") + " (clean or dirty)" : null, OnDone = l => l.BuyMesa() });
                t.Add(new Act { Name = "Order a mesa drop", Minutes = 0, Blocked = s => !s.mesaOwned ? "Buy the airstrip first" : !s.cartel ? "Los Halcones fly in here once you know them" : s.mesaGood >= 0 ? "A flight's already booked" : null, OnDone = l => l.OpenMesaDrops() });
                t.Add(new Act { Name = "Check the weather", Minutes = 1, Anim = "idle", Blocked = s => !s.mesaOwned ? "Buy the airstrip first" : null, OnDone = l => l.Toast(l.MesaWeather()) });
            }
            // The grow cabin.
            {
                var t = MtnSpot("grow", "Cabin in the woods", Town.GrowDoor, 180, new Vector3(2.2f, 2.4f, 1.0f));
                t.Add(new Act { Name = "Buy the cabin · $" + GrowPrice.ToString("N0"), Minutes = 5, Line = "Off the grid. Perfect.", Blocked = s => s.growOwned ? "It's yours" : !s.dealOn ? "An old hunting cabin. Not for sale" : s.money + s.dirty < GrowPrice ? "Needs $" + GrowPrice.ToString("N0") : null, OnDone = l => l.BuyGrow() });
                t.Add(new Act { Name = "Harvest", Minutes = 20, Anim = "pickup", Line = "Smells like money.", Blocked = s => !s.growOwned ? "Not yours" : s.growWeed + s.growShrooms == 0 ? "Nothing's ready yet" : null, OnDone = l => l.Harvest() });
                t.Add(new Act { Name = "Tend the plants yourself", Minutes = 60, Anim = "pickup", Trains = Skill.Creativity, Xp = 30, Line = "Water, trim, repeat.", Blocked = s => !s.growOwned ? "Not yours" : s.growHired ? "Your grower has it covered" : s.growDay == s.day ? "Done for today" : null, OnDone = l => { l.Save.growDay = l.Save.day; l.GrowYield(); l.Toast("Watered and trimmed. Tomorrow's harvest is coming along."); } });
                t.Add(new Act { Name = "Hire a grower · $" + GrowerWage + " a day", Minutes = 2, Blocked = s => !s.growOwned ? "Not yours" : s.growHired ? "You have one" : null, OnDone = l => { l.Save.growHired = true; l.Toast("Dale moves in with a sleeping bag and a radio. He'll tend it every day for $" + GrowerWage + "."); } });
                t.Add(new Act { Name = "Let the grower go", Minutes = 2, Blocked = s => !s.growHired ? "No grower" : null, OnDone = l => { l.Save.growHired = false; l.Toast("Dale packs up his radio."); } });
                t.Add(new Act { Name = "Install more grow lights · $" + LightsPrice.ToString("N0"), Minutes = 5, Blocked = s => !s.growOwned ? "Not yours" : s.growLights >= 2 ? "Every rack is lit" : s.money + s.dirty < LightsPrice ? "Needs $" + LightsPrice.ToString("N0") : null, OnDone = l => { l.PayMixed(LightsPrice); l.Save.growLights++; l.Toast("More lights: bigger harvests, and a bigger power bill. Mountain Power might notice."); } });
            }
            // The lab in the old mine.
            {
                var t = MtnSpot("lab", "Silver Queen mine", Town.MineDoor, 270, new Vector3(1.0f, 3.2f, 3.6f));
                t.Add(new Act { Name = "Set up a lab in the mine · $" + LabPrice.ToString("N0"), Minutes = 5, Line = "Nobody's been down here in a hundred years.", Blocked = s => s.labOwned ? "It's yours" : !s.dealOn ? "Boarded up. KEEP OUT" : s.money + s.dirty < LabPrice ? "Needs $" + LabPrice.ToString("N0") : null, OnDone = l => l.BuyLab() });
                t.Add(new Act { Name = "Cook Crystal · $" + CrystalBatchCost.ToString("N0") + " in supplies", Minutes = 1, Anim = "idle", Blocked = s => PalmBlocked() ?? LabWhy(s, Crystal, CrystalBatchCost), OnDone = l => l.StartCoroutine(l.Cook(Crystal)) });
                t.Add(new Act { Name = "Cook Velvet · $" + VelvetBatchCost.ToString("N0") + " in supplies", Minutes = 1, Anim = "idle", Blocked = s => PalmBlocked() ?? LabWhy(s, Velvet, VelvetBatchCost), OnDone = l => l.StartCoroutine(l.Cook(Velvet)) });
            }
        }

        string LabWhy(LifeSave s, int g, int cost) =>
            !s.labOwned ? "Set up the lab first" : GoodLocked(g) ? LockWhy(g) : s.labDay == s.day ? "One batch a day (the fumes need to clear)" : s.money + s.dirty < cost ? "Needs $" + cost.ToString("N0") : null;

        // ---------- The Mesa Airstrip ----------

        void BuyMesa()
        {
            if (Save.mesaOwned || Save.money + Save.dirty < MesaPrice) return;
            PayMixed(MesaPrice);
            Save.mesaOwned = true;
            Sfx("jingle_skill", 0.6f);
            Toast("The Mesa Airstrip is yours. Los Halcones can land here: drops cost less than the backyard run, but storms over the pass can ground a flight.");
        }

        bool StormTonight(int day) => (day * 13 + 5) % 9 < 2;

        string MesaWeather() => StormTonight(Save.minute < 60 ? Save.day : Save.day + 1)
            ? "Tonight: heavy snow over the pass, winds 40 mph. A flight tonight would probably be grounded."
            : "Tonight: clear and cold, light winds. Good flying weather.";

        void OpenMesaDrops()
        {
            Hud.CloseModal();
            var items = new List<(string, string, bool, Action)>();
            for (int g = 0; g < Goods.Length; g++)
            {
                int k = g;
                bool locked = GoodLocked(g);
                items.Add((Goods[g].name, locked ? "Not open to you yet" : "$" + Mathf.RoundToInt(Goods[g].buy * 0.35f) + " a bag at the mesa (backyard drop: $" + Mathf.RoundToInt(Goods[g].buy * 0.45f) + ")", !locked, () => OpenMesaSizes(k)));
            }
            Tiles("Mesa drop  ·  lands 1 AM  ·  " + (StormTonight(Save.minute < 60 ? Save.day : Save.day + 1) ? "storm tonight" : "clear tonight"), items, 3);
        }

        void OpenMesaSizes(int g)
        {
            Hud.CloseModal();
            var items = new List<(string, string, bool, Action)>();
            foreach (var q_ in Save.kingpinMode ? new[] { 500, 1000, 2500, 5000 } : new[] { 250, 500, 1000 })
            {
                int q = q_;
                int cost = MesaCost(g, q);
                bool ok = Save.money + Save.dirty >= cost;
                items.Add((q + " " + Goods[g].name.ToLower(), "$" + cost.ToString("N0") + "  ·  lands at the mesa at 1 AM", ok, () =>
                {
                    PayMixed(cost);
                    Save.mesaGood = g; Save.mesaQty = q;
                    Save.mesaNight = Save.minute < 60 ? Save.day : Save.day + 1;
                    Hud.CloseModal();
                    Toast("Los Halcones: \"" + q + " " + Goods[g].name.ToLower() + ". The mesa, 1 AM. Light the strip.\"");
                    if (!Shooting) Save.Write();
                }));
            }
            Tiles("How big a load?  ·  " + Goods[g].name, items, Save.kingpinMode ? 2 : 3);
        }

        void MesaTick()
        {
            if (Save.mesaCrate >= 0 && mesaCrate == null) MakeMesaCrate();
            if (Save.mesaGood < 0 || Save.day < Save.mesaNight || (Save.day == Save.mesaNight && Save.minute < 60)) return;
            if (StormTonight(Save.mesaNight) && !Shooting)
            {
                Save.mesaNight = Save.day + 1;
                Notify("mesastorm" + Save.day, "Los Halcones", "\"Storm over the pass. We can't put down on the mesa tonight. Tomorrow, 1 AM.\"", null, null, 6);
                return;
            }
            if (Save.mesaCrate >= 0) Save.dealStock[Save.mesaCrate] += Save.mesaCrateQty;   // never stack two crates
            Save.mesaCrate = Save.mesaGood; Save.mesaCrateQty = Save.mesaQty;
            Save.mesaGood = -1;
            MakeMesaCrate();
            Notify("mesadrop" + Save.day, "Los Halcones", "\"Down on the mesa.\" " + Save.mesaCrateQty + " " + Goods[Save.mesaCrate].name.ToLower() + " by the hangar. Load it up.", "Take me there", () => SetWaypoint(Town.MesaHangar, "Mesa Airstrip"), 6);
            if (!Shooting) Save.Write();
        }

        void MakeMesaCrate()
        {
            if (mesaCrate != null) Destroy(mesaCrate.gameObject);
            var go = new GameObject("Mesa crate");
            go.transform.SetParent(transform, false);
            go.transform.position = Town.MesaCrateAt;
            go.transform.rotation = Quaternion.Euler(0, 17, 0);
            Shapes.RoundedBox(go.transform, new Vector3(0, 0.5f, 0), new Vector3(1.3f, 1.0f, 1.1f), PM("#7A5A3A", 0.2f), "Crate", false, 0.04f);
            foreach (var x in new[] { -0.35f, 0.35f }) Shapes.RoundedBox(go.transform, new Vector3(x, 0.5f, 0), new Vector3(0.08f, 1.04f, 1.14f), PM("#26282E", 0.4f), "Strap", false, 0.01f);
            Shapes.Ball(go.transform, new Vector3(0.5f, 1.05f, 0.4f), 0.12f, Shapes.Glow(Shapes.Hex("#FF4A3A")), "Beacon");
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, 0.5f, 0); box.size = new Vector3(1.4f, 1.1f, 1.2f);
            var t = go.AddComponent<Thing>();
            t.Id = "mesacrate"; t.Title = "Drop crate";
            t.Stand = new Vector3(Town.MesaCrateAt.x, 0, Town.MesaCrateAt.z - 1.4f); t.Face = 0;
            t.Add(new Act { Name = "Load it into the stash", Minutes = 5, Anim = "pickup", Line = "Heavy. Good.", Blocked = s => s.mesaCrate < 0 ? "Empty" : null, OnDone = l => l.UnloadMesa() });
            mesaCrate = t;
        }

        void UnloadMesa()
        {
            if (Save.mesaCrate < 0) return;
            Save.dealStock[Save.mesaCrate] += Save.mesaCrateQty;
            Toast("Loaded " + Save.mesaCrateQty + " " + Goods[Save.mesaCrate].name.ToLower() + " into the stash.");
            Save.mesaCrate = -1; Save.mesaCrateQty = 0;
            if (mesaCrate != null) Destroy(mesaCrate.gameObject);
            mesaCrate = null;
            Sfx("impactTin_medium_001", 0.5f);
            if (!Shooting) Save.Write();
        }

        // ---------- The grow cabin ----------

        void BuyGrow()
        {
            if (Save.growOwned || Save.money + Save.dirty < GrowPrice) return;
            PayMixed(GrowPrice);
            Save.growOwned = true;
            Save.growBillDay = Save.day;
            Sfx("jingle_skill", 0.6f);
            Toast("The cabin is yours. Tend the plants every day or hire a grower, then harvest weed and shrooms into your stash.");
        }

        /// One day of growth.
        void GrowYield()
        {
            Save.growWeed += 80 * (1 + Save.growLights);
            Save.growShrooms += 30 * (1 + Save.growLights);
        }

        void Harvest()
        {
            Save.dealStock[0] += Save.growWeed;
            Save.dealStock[1] += Save.growShrooms;
            Toast("Harvest: " + Save.growWeed + " weed and " + Save.growShrooms + " shrooms into the stash.");
            Save.growWeed = 0; Save.growShrooms = 0;
            Sfx("impactSoft_medium_000", 0.5f);
            if (!Shooting) Save.Write();
        }

        /// Every morning: the grower's day, the power bill, and whether Mountain Power noticed.
        void GrowNewDay()
        {
            Save.growBillDay = Save.day;
            int bill = 120 + Save.growLights * 180 + (Save.growHired ? GrowerWage : 0);
            if (Save.growHired) GrowYield();
            Save.money -= bill;
            float odds = Save.growLights == 0 ? 0.02f : Save.growLights == 1 ? 0.05f : 0.1f;
            if (!Shooting && UnityEngine.Random.value < odds)
            {
                Save.heat = Mathf.Min(100, Save.heat + 12);
                Save.probe = Mathf.Min(100, Save.probe + 8);
                Notify("growbill" + Save.day, "Mountain Power", "Your cabin used " + (6 + Save.growLights * 5) + " times what a hunting cabin should. Their fraud desk sent it to the sheriff. Heat and the probe went up.", "Pay the lineman $2,000", () =>
                {
                    if (Save.money + Save.dirty < 2000) { Toast("Not enough cash.", true); return; }
                    PayMixed(2000);
                    Save.heat = Mathf.Max(0, Save.heat - 8);
                    Save.probe = Mathf.Max(0, Save.probe - 6);
                    Toast("The lineman \"lost\" the meter readings.");
                }, 8);
            }
            else if (Save.First("growbill")) Toast("Grow cabin: $" + bill + " in power" + (Save.growHired ? " and wages" : "") + " this morning.");
        }

        // ---------- The woods lab ----------

        void BuyLab()
        {
            if (Save.labOwned || Save.money + Save.dirty < LabPrice) return;
            PayMixed(LabPrice);
            Save.labOwned = true;
            Sfx("jingle_skill", 0.6f);
            Toast("Glassware, burners and a vent up through the rock. Cook a batch a day. Watch the temperature, and keep your heat down: a raid would end it.");
        }

        IEnumerator Cook(int g)
        {
            int cost = g == Velvet ? VelvetBatchCost : CrystalBatchCost;
            if (LabWhy(Save, g, cost) != null) yield break;
            BeginPalmGame();
            PayMixed(cost);
            Save.labDay = Save.day;
            var at = Town.MineAt;
            You.Place(at + new Vector3(2.4f, 0, 1.2f), 270);
            PalmCam(OnGround(at) + Vector3.up * 1.6f, 250, 14, 8);
            var smoke = Steam(transform);
            smoke.transform.position = at + new Vector3(-2.5f, 8, -1.5f);
            float total = 0, worst = 1;
            string[] steps = { "Heat the mix", "Hold the temperature", "Cool it slowly" };
            for (int i = 0; i < 3; i++)
            {
                float q = 0;
                yield return MiniMeter(steps[i], "Tap in the green", 2.8f + i * 0.5f, 0.26f, p => q = MeterScore(p, 0.26f));
                total += q; worst = Mathf.Min(worst, q);
                if (q < 0.3f) { Hud.Say("Fumes!", Hud.Coral, 1.0f); Buzz(); }
                yield return Wait(0.3f);
            }
            Destroy(smoke.gameObject, 2);
            total /= 3;
            int bags = g == Velvet ? Mathf.RoundToInt(40 + 70 * total) : Mathf.RoundToInt(60 + 110 * total);
            string note = "";
            if (worst < 0.3f) { bags /= 2; Save[Need.Energy] -= 30; Save[Need.Hygiene] -= 20; note = " The fumes got you: half the batch is ruined and your head is pounding."; }
            bags = bags / 5 * 5;
            Save.labBatches++;
            // A ranger on patrol, or a raid when the heat's up.
            bool raid = !Shooting && Save.heat > 60 && UnityEngine.Random.value < 0.25f;
            bool ranger = !Shooting && !raid && UnityEngine.Random.value < (Save.rangerShifts > 0 ? 0.05f : 0.12f);
            if (raid)
            {
                Save.labOwned = false;
                Save.heat = Mathf.Min(100, Save.heat + 20);
                Save.wanted = Mathf.Max(Save.wanted, 2);
                EndPalmGame(at + new Vector3(8, 0, 0), 90);
                Notify("labraid" + Save.day, "Police scanner", "Sheriff's deputies and state police are at the Silver Queen mine. The lab and the batch are gone. Get out of there.", null, null, 8);
                yield break;
            }
            Save.dealStock[g] += bags;
            AddQuality(g, bags, 1 + 4 * total);   // your own cook: 1 to 5 stars
            if (ranger)
            {
                Save.heat = Mathf.Min(100, Save.heat + 10);
                note += " A ranger on the trail stopped to look at the smoke from the vent. Heat went up.";
            }
            Sfx("jingle_money", 0.5f);
            Toast("Batch done: " + bags + " " + Goods[g].name.ToLower() + " into the stash." + note);
            EndPalmGame(at + new Vector3(3, 0, 0), 90);
            if (!Shooting) Save.Write();
        }

        // ---------- Bulk orders in the mountains ----------

        /// The ski crowd pays a weekend premium on every order that comes in Friday to Sunday.
        void SkiCrowdPremium()
        {
            if (!Weekend(Save) || Save.bulk == null) return;
            foreach (var o in Save.bulk)
            {
                if (o.route >= 0 || o.id <= Save.skiCrowdBumped) continue;
                if (o.market < 0 || o.market >= Markets.Count || Markets[o.market].Crew != "Ski crowd") continue;
                o.pay = Mathf.RoundToInt(o.pay * 1.25f);
                Save.skiCrowdBumped = o.id;
            }
        }

        /// The state troopers' checkpoint on Pinecrest Pass: extra risk driving a load in yourself.
        float PassCheckpoint(BulkOrder o) => o != null && o.market >= 0 && o.market < Markets.Count && Markets[o.market].City == "Pinecrest" ? 0.12f : 0;

        void PineDealTick()
        {
            if (!Save.dealOn) return;
            if (Save.growOwned && Save.minute >= 6 * 60 && Save.growBillDay != Save.day) GrowNewDay();
            MesaTick();
            SkiCrowdPremium();
        }
    }
}
