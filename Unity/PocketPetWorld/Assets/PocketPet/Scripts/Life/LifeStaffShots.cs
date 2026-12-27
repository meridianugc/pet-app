using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour of staff growing at your businesses: an old save's staff, a class, a workshop, two weeks of shifts.
    public partial class Life
    {
        IEnumerator StaffShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Check(string what, bool ok) => log.AppendLine((ok ? "ok    " : "WRONG ") + what);
            void Pick(string label) { var it = Hud.Dial?.Find(label); Hud.Dial?.Close(); it?.Pick(); }
            Hud.CloseModal(); You.ResetAll(); SetSpeed(1);
            Save.minute = 10 * 60; Save.money = 3000000;
            foreach (var id in new[] { "bolt", "tiki", "bank" }) BuyBiz(id);
            Hud.CloseModal();
            var b = E.Get("bolt"); var d = Ceo.Def("bolt");
            for (int i = 0; i < 5; i++) b.staff.Add(NewWorker(d, new System.Random(40 + i), i % 3, 3, 8));
            Check("new staff start at level 1", b.staff.TrueForAll(w => w.level == 1));

            // Staff from before they could grow, 25 days in: a real save, written and read back.
            foreach (var w in b.staff) { w.level = 0; w.days = 25; w.model = Mathf.Max(1, w.model); }
            int before = 0; foreach (var w in b.staff) before += w.skill + w.speed + w.charm;
            var back = JsonUtility.FromJson<EmpireSave>(JsonUtility.ToJson(E));
            back.Fix();
            var old = back.Get("bolt");
            int after = 0; foreach (var w in old.staff) after += w.skill + w.speed + w.charm;
            Check("25 days on the job counts: team level " + TeamLevel(old) + ", stats " + before + " to " + after, TeamLevel(old) >= 5 && after > before);
            int lv = TeamLevel(old); back.Fix();
            Check("the credit is only given once", TeamLevel(back.Get("bolt")) == lv);
            for (int i = 0; i < b.staff.Count; i++) { var w = b.staff[i]; w.level = Mathf.Min(StaffGrowth.MaxLevel, i * 2 + 1); w.xp = StaffGrowth.Need(w.level) * (i % 4) / 4f; }
            b.staff[0].manager = true;
            OpenCeo("bolt", 1);
            yield return snap("760-staff-levels", 2.5f);

            // A class for one of them, on the dial.
            var pupil = b.staff[1]; pupil.skill = 6; pupil.speed = 5; pupil.charm = 4; pupil.wage = pupil.ask;
            OpenTraining(b, d, pupil);
            yield return snap("761-train-dial", 1.5f);
            Hud.Dial?.Preview(1);
            yield return snap("762-train-speed", 1f);
            int cash = Save.money, speed = pupil.speed;
            Pick("Speed");
            Check("a class costs money and starts", Save.money < cash && pupil.course == 2);
            yield return snap("763-in-class", 1.5f);
            Save.day++; E.paidDay = -1; CeoNewDay();
            Check("the class paid off by morning: speed " + speed + " to " + pupil.speed, pupil.speed > speed && pupil.course == 0);
            Check("pay kept up with what they ask", pupil.wage >= pupil.ask);
            OpenCeo("bolt", 1);
            yield return snap("764-next-morning", 2f);

            // The whole team.
            float had = b.staff[2].xp; int hadLv = b.staff[2].level;
            OpenTraining(b, d, b.staff[2]);
            yield return null;
            Pick("Team");
            Check("a workshop teaches everyone", b.staff[2].level > hadLv || b.staff[2].xp > had);
            yield return snap("765-workshop", 1.5f);
            OpenTraining(b, d, b.staff[2]);
            yield return null;
            Check("one workshop a day", Hud.Dial?.Find("Team") != null && !Hud.Dial.Find("Team").Enabled);
            Hud.Dial?.Close();

            // Two weeks go by.
            var tiki = E.Get("tiki"); int start = TeamLevel(tiki);
            for (int i = 0; i < 14; i++) { Save.day++; E.paidDay = -1; CeoNewDay(); }
            Check("two weeks of shifts: Tiki Tide's team went from level " + start + " to " + TeamLevel(tiki), TeamLevel(tiki) > start);
            foreach (var o in E.owned) foreach (var w in o.staff)
                if (w.skill > 10 || w.speed > 10 || w.charm > 10 || w.honesty > 10 || w.level > StaffGrowth.MaxLevel) Check(w.name + " is over the limit", false);
            OpenCeo("tiki", 1);
            yield return snap("766-two-weeks-later", 2f);
            OpenCeo("tiki", 0);
            yield return snap("767-overview", 1.5f);
            OpenBusinesses();
            yield return snap("768-empire", 1.5f);
            Hud.CloseModal();
            File.WriteAllText(Path.Combine(folder, "staff-report.txt"), log.ToString());
        }
    }
}
