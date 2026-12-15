using UnityEngine;

namespace PocketPet
{
    /// Freelance gigs climb from small clients to big companies, and the blog builds followers
    /// that bring in ad money and brand sponsors every day. All brands are made up.
    public partial class Life
    {
        static readonly (string name, int pay, int gigs, int skill)[] GigClients =
        {
            ("Small clients", 60, 0, 0),
            ("Local businesses", 250, 10, 2),
            ("Agencies", 900, 30, 5),
            ("Big companies", 2500, 60, 8),
        };
        static readonly (string brand, int followers, int daily)[] Sponsors =
        {
            ("Bean & Bloom", 1000, 40),
            ("Velo Athletic", 10000, 250),
            ("Lumen Phones", 50000, 1000),
            ("Northstar Motors", 200000, 3500),
        };

        int ClientTier
        {
            get
            {
                int lvl = Skills.Level(Save.skills[(int)Skill.Business]), t = 0;
                for (int i = 0; i < GigClients.Length; i++) if (Save.gigsDone >= GigClients[i].gigs && lvl >= GigClients[i].skill) t = i;
                return t;
            }
        }

        bool IsFreelance(Act a) => a.Name == "Do a freelance gig";
        bool IsBlog(Act a) => a.Name == "Write a blog post";

        int ActPay(Act a)
        {
            int lvl = a.Trains.HasValue ? Skills.Level(Save.skills[(int)a.Trains.Value]) : 0;
            if (IsFreelance(a)) return GigClients[ClientTier].pay + lvl * 15;
            if (IsBlog(a)) return a.Pay + lvl * 12 + Save.followers / 150;
            return a.Pay + (a.PayBySkill && a.Trains.HasValue ? lvl * 12 : 0);
        }

        void WorkDone(Act a)
        {
            if (IsFreelance(a))
            {
                int before = ClientTier;
                Save.gigsDone++;
                if (ClientTier > before) Notify("client" + ClientTier, "Freelance", "Word got around. " + GigClients[ClientTier].name + " are hiring you now: about $" + GigClients[ClientTier].pay.ToString("N0") + " a gig.", null, null, 5);
                else if (before < GigClients.Length - 1)
                {
                    var n = GigClients[before + 1];
                    int lvl = Skills.Level(Save.skills[(int)Skill.Business]);
                    if (Save.gigsDone < n.gigs && n.gigs - Save.gigsDone <= 3) Toast((n.gigs - Save.gigsDone) + " more gigs until " + n.name.ToLower() + " hire you.");
                    else if (Save.gigsDone >= n.gigs && lvl < n.skill && Save.First("clientskill" + before)) Toast(n.name + " want Business level " + n.skill + ".");
                }
            }
            else if (IsBlog(a))
            {
                Save.blogPosts++;
                int lvl = Skills.Level(Save.skills[(int)Skill.Creativity]);
                int gain = 40 + lvl * 25 + Mathf.RoundToInt(Save.followers * 0.03f);
                bool viral = Random.value < 0.06f + lvl * 0.006f;
                if (viral) gain = gain * 6 + 2000;
                Save.followers += gain;
                Toast(viral ? "Your post went viral! +" + gain.ToString("N0") + " followers." : "+" + gain.ToString("N0") + " followers. " + Save.followers.ToString("N0") + " now.");
                while (Save.sponsor < Sponsors.Length && Save.followers >= Sponsors[Save.sponsor].followers)
                {
                    var s = Sponsors[Save.sponsor];
                    Save.sponsor++;
                    Notify("sponsor" + Save.sponsor, s.brand, "\"We love your blog. We'd like to sponsor you.\" " + s.brand + " pays $" + s.daily.ToString("N0") + " a day.", null, null, 6);
                }
            }
        }

        int BlogDaily { get { int n = Save.followers / 100; for (int i = 0; i < Save.sponsor; i++) n += Sponsors[i].daily; return n; } }

        void BlogNewDay()
        {
            if (Save.followers <= 0) return;
            int pay = BlogDaily;
            if (pay <= 0) return;
            Save.money += pay;
            Save.hustleTotal += pay;
            Notify("blogday" + Save.day, "Blog", "Ads" + (Save.sponsor > 0 ? " and sponsors" : "") + " paid $" + pay.ToString("N0") + " overnight. " + Save.followers.ToString("N0") + " followers.", null, null, 4);
        }
    }
}
