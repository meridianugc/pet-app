using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PocketPet
{
    /// What the pet remembers: what it did each day, where it went, its firsts, and
    /// which things it loves most. Turns each day into a little diary entry in the
    /// pet's own voice.
    [Serializable]
    public class Journal
    {
        [Serializable]
        public class Day
        {
            public string date;   // yyyy-MM-dd, local time
            public List<string> did = new List<string>();
            public List<string> went = new List<string>();
            public List<string> firsts = new List<string>();
        }

        [Serializable]
        public class Count { public string key; public int n; }

        public List<Day> days = new List<Day>();
        public List<Count> loves = new List<Count>();
        public List<Count> places = new List<Count>();

        const string SaveKey = "pocketpet.journal.v1";

        public static Journal Load()
        {
            var json = PlayerPrefs.GetString(SaveKey, "");
            if (string.IsNullOrEmpty(json)) return new Journal();
            try { return JsonUtility.FromJson<Journal>(json) ?? new Journal(); }
            catch (Exception) { return new Journal(); }
        }

        public void Save()
        {
            while (days.Count > 60) days.RemoveAt(0);
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(this));
        }

        static string TodayKey => DateTime.Now.ToString("yyyy-MM-dd");

        public Day Today
        {
            get
            {
                if (days.Count == 0 || days[days.Count - 1].date != TodayKey) days.Add(new Day { date = TodayKey });
                return days[days.Count - 1];
            }
        }

        static void Bump(List<Count> list, string key)
        {
            var c = list.Find(x => x.key == key);
            if (c == null) list.Add(new Count { key = key, n = 1 }); else c.n++;
        }

        public void Did(string label)
        {
            var today = Today;
            if (!today.did.Contains(label)) today.did.Add(label);
            Bump(loves, label);
        }

        public void Went(string place)
        {
            var today = Today;
            if (!today.went.Contains(place)) today.went.Add(place);
            Bump(places, place);
        }

        public void First(string text) => Today.firsts.Add(text);

        public string Favorite => loves.Count == 0 ? null : loves.OrderByDescending(c => c.n).First().key;
        public string FavoritePlace => places.Count == 0 ? null : places.OrderByDescending(c => c.n).First().key;

        /// Something the pet might say that shows it remembers.
        public string Remember()
        {
            var fav = Favorite;
            var place = FavoritePlace;
            var pastTrip = days.Count > 1 ? days[UnityEngine.Random.Range(0, days.Count - 1)].went.FirstOrDefault() : null;
            var options = new List<string>();
            if (fav != null) options.Add("My favorite thing is to " + fav.ToLowerInvariant() + "!");
            if (place != null) options.Add("Can we go to the " + place.ToLowerInvariant() + " again? It's my favorite place.");
            if (pastTrip != null) options.Add("Remember when we went to the " + pastTrip.ToLowerInvariant() + "?");
            return options.Count == 0 ? null : options[UnityEngine.Random.Range(0, options.Count)];
        }

        static string Join(List<string> items)
        {
            if (items.Count == 1) return items[0];
            if (items.Count == 2) return items[0] + " and " + items[1];
            return string.Join(", ", items.Take(items.Count - 1)) + " and " + items[items.Count - 1];
        }

        /// The diary entry for a day, written how the pet talks at its age.
        public static string Write(Day day, LifeStage stage, Needs needs)
        {
            var did = day.did.Take(4).Select(x => x.ToLowerInvariant()).ToList();
            var went = day.went.Take(3).Select(x => "the " + x.ToLowerInvariant()).ToList();
            if (stage == LifeStage.Baby)
            {
                var babble = new List<string> { "Ba-ba!" };
                foreach (var d in did.Take(3)) babble.Add(d.Split(' ')[0] + "!");
                if (went.Count > 0) babble.Add("Outside! *giggle*");
                if (day.firsts.Count > 0) babble.Add("*proud squeal*");
                babble.Add("Goo.");
                return string.Join(" ", babble);
            }
            var lines = new List<string>();
            lines.Add("Dear diary,");
            if (did.Count == 0 && went.Count == 0) lines.Add("Today was a quiet day at home.");
            if (did.Count > 0) lines.Add("Today I got to " + Join(did) + ".");
            if (went.Count > 0) lines.Add("We went to " + Join(went) + "!");
            foreach (var f in day.firsts.Take(2)) lines.Add("Big news: " + f.ToLowerInvariant().TrimEnd('!') + "!");
            if (needs != null)
            {
                float mood = needs.Mood;
                lines.Add(mood > 0.66f ? "Best day ever. Love you!" : mood > 0.4f ? "Pretty good day. Night night." : "I was a little grumpy, but tomorrow will be better.");
            }
            var text = string.Join(" ", lines);
            if (stage == LifeStage.Kid) text = text.Replace("Dear diary,", "Dear diary!!");
            return text;
        }

        public static string Pretty(string date)
        {
            if (DateTime.TryParse(date, out var d))
            {
                if (d.Date == DateTime.Now.Date) return "Today";
                if (d.Date == DateTime.Now.Date.AddDays(-1)) return "Yesterday";
                return d.ToString("dddd, MMM d");
            }
            return date;
        }
    }
}
