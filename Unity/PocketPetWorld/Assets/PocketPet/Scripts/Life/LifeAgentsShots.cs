using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Test tour of the agents: hire them with a finger, see what they do in a month, step in and hand back.
    public partial class Life
    {
        IEnumerator AgentShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Say(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "agents-report.txt"), log.ToString()); }
            void Check(string what, bool ok) => Say((ok ? "ok    " : "WRONG ") + what);
            Transform Page() => Hud.Root.Find("Modal") == null ? Hud.Root : Hud.Root.Cast<Transform>().Last(t => t.name == "Modal");
            // Pressed through the screen, as a finger does.
            IEnumerator Tap(string word)
            {
                yield return null; yield return null;
                Button hit = null;
                foreach (var b in Page().GetComponentsInChildren<Button>()) if (b.name == word) { hit = b; break; }
                if (hit == null) foreach (var t in Page().GetComponentsInChildren<Text>()) if (t.text == word) { hit = t.GetComponentInParent<Button>(); if (hit != null) break; }
                if (hit == null) { Check("tap \"" + word + "\": it isn't there", false); yield break; }
                var img = hit.GetComponent<Image>(); string bad = ThumbBlocked(img);
                if (bad == null) Thumb(img, word);
                Check("tap \"" + word + "\"" + (bad != null ? ": the finger lands on " + bad : ""), bad == null);
                yield return null; yield return null;
            }
            bool On(string title) => Page().GetComponentsInChildren<Text>().Any(t => t.text == title && t.fontSize >= 36);

            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(0);
            Save.minute = 15 * 60; Save.money = 2000000000; Save.dirty = 0; Save.dealOn = false; Save.day = 13;

            // Every business there is, in the sector it belongs to.
            foreach (var g in Ceo.Defs.GroupBy(d => Sectors.Of(d))) Say("      " + g.Key + ": " + string.Join(", ", g.Select(d => d.Name + " (" + d.Kind + ")")));
            Check("every business has a sector", Ceo.Defs.All(d => Sectors.Get(Sectors.Of(d)) != null));
            Check("no sector is empty", Sectors.All.All(s => s.Id == "property" || Ceo.Defs.Any(d => Sectors.Of(d) == s.Id)));
            foreach (var s in Sectors.All)
            {
                var three = Sectors.Applicants(s.Id, Save.day);
                Check(s.Name + ": three people want the job", three.Count == 3 && three.Select(a => a.name.Split(' ')[0]).Distinct().Count() == 3 && three.All(a => a.eye <= 10 && a.calm <= 10 && a.deal <= 10));
            }

            foreach (var g in SideBizes.GroupBy(s => s.Sector)) Say("      without staff, " + g.Key + ": " + string.Join(", ", g.Select(s => s.Name + " (" + s.What + ")")));
            Check("every business abroad and the studio has a sector", SideBizes.Count > 100 && SideBizes.All(s => s.Sector != "property" && Sectors.Get(s.Sector) != null));
            Check("each of them has its picture and its place: " + string.Join(", ", SideBizes.Where(s => ActIcons.Art(s.Icon) == null || AgentPlace(s.Key) == null).Select(s => s.Name)), SideBizes.All(s => ActIcons.Art(s.Icon) != null && AgentPlace(s.Key) != null));

            OpenAgents(); yield return snap("3920-agents-nothing-owned", 6); Hud.CloseModal();
            foreach (var d in Ceo.Defs) { if (E.Get(d.Id) == null) BuyBiz(d.Id); Hud.CloseModal(); }
            Check("owns every business: " + E.owned.Count + " of " + Ceo.Defs.Length, E.owned.Count == Ceo.Defs.Length);
            R.office = R.apts = true; if (R.units.Count == 0) SeedUnits();

            // The same month twice: nobody in charge, then agents. Same start, same money.
            string e0 = JsonUtility.ToJson(E), r0 = JsonUtility.ToJson(R); int start = Save.money, day0 = Save.day; const int days = 28;
            Save.money = 5000000; UnityEngine.Random.InitState(7);
            for (int i = 0; i < days; i++) { Save.day++; CeoNewDay(); }
            int alone = Save.money - 5000000, waiting = EmpireBadge(); int lastAlone = E.lastTotal; float moodAlone = (float)E.owned.Average(b => b.staff.Count == 0 ? 0 : b.staff.Average(w => w.morale)), starsAlone = E.owned.Average(b => b.stars);
            Say("      28 days with nobody in charge: $" + alone.ToString("N0") + " in the bank, $" + lastAlone.ToString("N0") + " on the last day, " + starsAlone.ToString("0.00") + " stars, mood " + moodAlone.ToString("0") + ", " + waiting + " decisions waiting");
            Save.empire = JsonUtility.FromJson<EmpireSave>(e0); Save.empire.Fix(); Save.realty = JsonUtility.FromJson<RealtySave>(r0); Save.day = day0; Save.money = 5000000; UnityEngine.Random.InitState(7);
            foreach (var s in Sectors.All) if (s.Id != "property") { var a = BestApplicant(AgentApplicants(s.Id)); HireAgent(a); }
            int lowest = Save.money, over = 0, before = 0;
            for (int i = 0; i < days; i++) { Save.day++; before = Save.money; CeoNewDay(); AgentsNewDay(); lowest = Mathf.Min(lowest, Save.money); if (EmpireBadge() > 0) over++; }
            int with = Save.money - 5000000, wages = E.hired.Sum(a => a.lastPay); float moodWith = (float)E.owned.Average(b => b.staff.Count == 0 ? 0 : b.staff.Average(w => w.morale)), starsWith = E.owned.Average(b => b.stars);
            Say("      28 days with agents: $" + with.ToString("N0") + " in the bank, $" + E.lastTotal.ToString("N0") + " on the last day before their pay of $" + wages.ToString("N0") + ", " + starsWith.ToString("0.00") + " stars, mood " + moodWith.ToString("0"));
            foreach (var a in E.hired) Say("      " + a.sector + ": " + a.name + ", level " + a.level + ", " + a.calls + " decisions, " + a.hires + " hired, made you $" + a.made.ToString("N0") + ", $" + a.fund.ToString("N0") + " set aside");
            foreach (var b in E.owned.OrderBy(b => b.lastProfit).Take(6)) Say("      weakest: " + DefOf(b).Name + " " + Money(b.lastProfit) + ", " + b.staff.Count + " staff, " + b.stars.ToString("0.0") + " stars");
            Check("no decision ever waited for you", over == 0);
            Check("the money never ran out", lowest > 0);
            Check("agents are worth their pay by the last day", E.lastTotal - wages > lastAlone);
            Check("the staff is happier with an agent", moodWith > moodAlone);
            Check("no agent sold or lost a business", E.owned.Count == Ceo.Defs.Length);
            Check("nobody works for less than they ask", E.owned.All(b => b.staff.All(w => w.wage >= w.ask - 20)));
            Check("their level and skills stay in range", E.hired.All(a => a.level <= Sectors.MaxLevel && a.eye <= 10 && a.calm <= 10 && a.deal <= 10 && a.log.Count <= 60));
            var back = JsonUtility.FromJson<EmpireSave>(JsonUtility.ToJson(E)); back.Fix();
            Check("agents survive saving and loading", back.hired.Count == E.hired.Count && back.hired.All(a => a.log.Count > 0) && back.agentsDay == E.agentsDay);
            var old = JsonUtility.FromJson<EmpireSave>("{}"); old.Fix(); Check("a save from before agents opens", old.hired != null && old.hired.Count == 0);

            // Little money: they don't spend the last of it.
            Save.money = 2500; foreach (var a in E.hired) AgentWork(a, false); Check("with $2,500 left they keep $2,000 for you: $" + Save.money.ToString("N0"), Save.money >= 2000);

            // By hand from here: back to the start, a few decisions waiting.
            Save.empire = JsonUtility.FromJson<EmpireSave>(e0); Save.empire.Fix(); Save.day = day0; Save.money = 11800000; var rng = new System.Random(5);
            foreach (var b in E.owned) { b.evt = b.report = -1; b.lastProfit = 1200 + rng.Next(9000); b.weekRev = b.lastProfit * 6; b.lastCustomers = 180 + rng.Next(200); b.lastLost = rng.Next(3) == 0 ? 60 : 0; }
            for (int i = 0; i < 9; i++) { var b = E.owned[i * 4 % E.owned.Count]; b.evt = i % 8; b.evtDay = Save.day; } E.owned[2].report = 0;
            for (int i = 0; i < 3; i++) R.units[i].kind = 0;
            int stuck = EmpireBadge(); Say("      " + stuck + " decisions waiting");
            OpenBusinesses(); yield return snap("3921-businesses-agents-button", 6);
            yield return Tap("Agents"); Check("the Agents page opens", On("Agents")); yield return snap("3922-agents-nobody", 6);
            yield return Tap("Sector food"); Check("a sector with nobody goes to the three candidates", On("Food & drink")); yield return snap("3923-hire-food", 6);
            int foodWait = SectorWaiting("food"); yield return Tap("Hire 1"); Check("hired in one tap", AgentFor("food") != null); Check("food had " + foodWait + " waiting, now " + SectorWaiting("food"), SectorWaiting("food") == 0);
            yield return snap("3924-agent-first-day", 6);
            yield return Tap("Style 2"); Check("grow fast", AgentFor("food").style == 2); yield return Tap("Style 1"); Check("grow steadily", AgentFor("food").style == 1);
            string mine = SectorPlaces("food")[0].b.id; yield return Tap("Who runs " + mine); Check("you run one yourself", E.Get(mine).mine && AgentOf(E.Get(mine)) == null); yield return snap("3925-you-run-one", 3);
            E.Get(mine).evt = 0; AgentWork(AgentFor("food"), false); Check("they leave yours alone", E.Get(mine).evt == 0);
            yield return Tap("Who runs " + mine); Check("handed back, and the decision is made", !E.Get(mine).mine && E.Get(mine).evt < 0);

            // From a business's own page.
            OpenPlaceFrom(PlaceOf(mine), E.Get(mine), () => OpenBusinesses()); yield return snap("3926-business-with-agent", 5);
            yield return Tap("Agent strip"); Check("Take over", E.Get(mine).mine); yield return snap("3927-business-yours", 2); yield return Tap("Agent strip"); Check("and back to them", !E.Get(mine).mine);
            string other = E.owned.First(b => Sectors.Of(DefOf(b)) == "stays" && b.evt < 0 && b.report < 0).id;
            OpenPlaceFrom(PlaceOf(other), E.Get(other), () => OpenBusinesses()); yield return snap("3928-business-no-agent", 4); yield return Tap("Agent strip"); Check("nobody yet: straight to the candidates", On("Hotels & stays"));

            Check("the 21 people looking for work all have their own first name", Sectors.All.SelectMany(x => Sectors.Applicants(x.Id, Save.day)).Select(a => a.name.Split(' ')[0]).Distinct().Count() == 21);

            // All the rest at once.
            OpenAgents(); yield return Tap("Hire all"); Check("all seven sectors have somebody", Sectors.All.All(s => AgentFor(s.Id) != null)); Check("nothing is waiting any more: " + EmpireBadge(), EmpireBadge() == 0);
            yield return snap("3929-agents-all", 10);
            for (int i = 0; i < 6; i++) { Save.day++; CeoNewDay(); RealtyNewDay(); AgentsNewDay(); }
            OpenAgents(); yield return snap("3930-agents-week-later", 6);
            yield return Tap("Sector food"); yield return snap("3931-agent-food-week", 6);
            OpenAgent("property"); yield return snap("3932-agent-property", 6);
            OpenBusinesses(); yield return snap("3933-businesses-faces", 8);

            // A new one goes to them right away.
            string sold = E.owned.First(b => Sectors.Of(DefOf(b)) == "fun").id; E.owned.RemoveAll(b => b.id == sold); BuyBiz(sold); Hud.CloseModal(); Check("a business you buy next goes straight to the sector's agent", AgentOf(E.Get(sold)) != null);

            // Abroad and the studio: nothing owned at home in the sector at all.
            E.hired.Clear(); var kept = E.owned.ToList(); E.owned.Clear(); R.office = R.apts = false; R.biz.Clear();
            foreach (var key in new[] { "biz-forno", "biz-pizza", "biz-ramen", "biz-moulin", "biz-vegas", "biz-azur", "biz-exchange", "biz-capsule", "biz-parfum" }) SetFarHome(key, 1);
            Save.studio = true; Save.films.Clear(); Save.money = 50000000;
            OpenBusinesses(); yield return snap("3935-only-abroad", 8); yield return Tap("Agents"); yield return snap("3936-agents-abroad", 8);
            Check("six sectors need somebody, without one business at home", OpenSectors().Count == 6); yield return Tap("Hire all"); Check("all six hired", E.hired.Count == 6);
            var fun = AgentFor("fun"); var food = AgentFor("food"); fun.fund = 5000000; food.fund = 3000000; int cash0 = Save.money, lv = FarHome("biz-forno") + FarHome("biz-pizza") + FarHome("biz-ramen");
            AgentWork(food, false); Check("the food agent built a level abroad from the money set aside", FarHome("biz-forno") + FarHome("biz-pizza") + FarHome("biz-ramen") > lv && Save.money < cash0 && food.fund < 3000000 && food.fund >= 0);
            AgentWork(fun, false); Check("the studio made a picture", Save.films.Count == 1 && Save.films[0].gross > 0 && fun.fund >= 0); AgentWork(fun, false); Check("and doesn't start a second one the same week", Save.films.Count == 1);
            int made0 = fun.made; for (int i = 0; i < 6; i++) { Save.day++; StudioNewDay(); AgentsNewDay(); }
            var pic = Save.films[0]; Say("      \"" + pic.title + "\" cost $" + pic.cost.ToString("N0") + " and made $" + pic.paid.ToString("N0")); Check("the tickets came in", Mathf.Abs(pic.paid - pic.gross) <= 2); Check("the agent's made grew", fun.made > made0);
            long spent = 0, back2 = 0; for (int i = 0; i < 300; i++) { var f = new StudioFilm { genre = 5, star = 2, cost = 2800000 }; FilmResult(f, 0.55f + 0.18f); spent += f.cost; back2 += f.gross; } Say("      300 agent pictures: each dollar brings back " + ((float)back2 / spent).ToString("0.00")); Check("agents' pictures pay off on the whole", back2 > spent);
            Hud.CloseModal(); OpenAgent("fun"); yield return snap("3937-agent-studio", 8); yield return Tap("Le Coq Écarlate"); Check("a place abroad opens its own page", On("Le Coq Écarlate")); yield return snap("3938-place-abroad", 3);
            OpenBusinesses(); yield return snap("3939-businesses-abroad", 8);
            Hud.CloseModal(); E.owned.AddRange(kept); HireAllAgents();

            // Letting go takes two taps.
            OpenAgent("shops"); yield return Tap("Let go"); Check("one tap doesn't let anyone go", AgentFor("shops") != null); yield return Tap("Let go"); Check("two do", AgentFor("shops") == null && On("Agents")); yield return snap("3934-one-open", 4);
            Hud.CloseModal(); Say("done");
        }
    }
}
