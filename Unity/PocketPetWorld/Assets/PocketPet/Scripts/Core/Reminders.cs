using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace PocketPet
{
    /// Gentle local notifications, scheduled when the app goes to the background and
    /// cleared when it comes back. Never more than a few, never at night (9 PM to 9 AM),
    /// and only about things that are actually waiting: a letter, a finished build,
    /// the weekend town event, a little one who's hungry, or Mochi missing you.
    public class Reminders : MonoBehaviour
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void PocketPetNotifyAsk();
        [DllImport("__Internal")] static extern void PocketPetNotifyClear();
        [DllImport("__Internal")] static extern void PocketPetNotifySchedule(string id, string title, string body, double seconds);
        [DllImport("__Internal")] static extern void PocketPetWidgetSave(string name, int level, double hunger, double fun, double energy, string kid, string fur, string sky);
#else
        static void PocketPetWidgetSave(string name, int level, double hunger, double fun, double energy, string kid, string fur, string sky) { }
        static void PocketPetNotifyAsk() { }
        static void PocketPetNotifyClear() { }
        static void PocketPetNotifySchedule(string id, string title, string body, double seconds) => Debug.Log($"[PocketPet] reminder in {seconds / 3600:0.0}h: {title} / {body}");
#endif
        const string AskedKey = "pocketpet.notify.asked";
        Pet pet;

        public static Reminders Build(Transform parent, Pet pet)
        {
            var go = new GameObject("Reminders");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<Reminders>();
            r.pet = pet;
            Safe(PocketPetNotifyClear);
            return r;
        }

        /// Asks once, at a calm moment after the pet has a name.
        public void AskOnce()
        {
            if (PlayerPrefs.GetInt(AskedKey, 0) == 1) return;
            PlayerPrefs.SetInt(AskedKey, 1);
            PlayerPrefs.Save();
            Safe(PocketPetNotifyAsk);
        }

        static void Safe(Action a) { try { a(); } catch (Exception) { } }

        void OnApplicationPause(bool paused)
        {
            if (paused) { Schedule(); ShareWithWidget(); }
            else Safe(PocketPetNotifyClear);
        }

        void OnApplicationQuit() { Schedule(); ShareWithWidget(); }

        /// The home screen widget shows the pet's face and how it's doing.
        void ShareWithWidget()
        {
            if (pet == null || !pet.Progress.named) return;
            var kid = Family.Babies.Find(b => b.Id == pet.Progress.kid);
            Safe(() => PocketPetWidgetSave(pet.Name, pet.Progress.level, pet.Needs.Get(NeedKind.Hunger), pet.Needs.Get(NeedKind.Fun), pet.Needs.Get(NeedKind.Energy),
                kid != null ? kid.Name : "", "F2B57A", Themes.Current.Sky.TrimStart('#')));
        }

        /// Moves a time out of the quiet hours to 9:30 the next morning.
        static DateTime Gentle(DateTime t)
        {
            if (t.Hour >= 21) return t.Date.AddDays(1).AddHours(9.5);
            if (t.Hour < 9) return t.Date.AddHours(9.5);
            return t;
        }

        void Schedule()
        {
            if (pet == null || !pet.Progress.named) return;
            Safe(PocketPetNotifyClear);
            var now = DateTime.Now;
            var plans = new List<(string id, string title, string body, DateTime when)>();
            string name = pet.Name;

            // A letter from Trenton that unlocks on a future date.
            foreach (var note in Notes.All())
            {
                if (pet.Progress.notesRead.Contains(note.Id)) continue;
                if (!DateTime.TryParse(note.Date, out var day)) continue;
                var when = day.Date.AddHours(9.5);
                if (when <= now) when = now.AddHours(2);
                plans.Add(("note", name + " has a letter for you", "Something special just arrived. Come see!", Gentle(when)));
                break;
            }

            // Builds that finish while the app is closed.
            if (pet.Progress.jobs != null)
            {
                long latest = 0;
                foreach (var j in pet.Progress.jobs) if (j.start > 0) latest = Math.Max(latest, j.start + j.seconds - j.helped);
                if (latest > 0)
                {
                    var done = DateTimeOffset.FromUnixTimeSeconds(latest).LocalDateTime;
                    if (done > now.AddMinutes(1)) plans.Add(("build", "The builder bots are done!", "Come see what they built for " + name + ".", Gentle(done)));
                }
            }

            // The weekend town event.
            int toFriday = ((int)DayOfWeek.Friday - (int)now.DayOfWeek + 7) % 7;
            var friday = now.Date.AddDays(toFriday == 0 && now.Hour >= 10 ? 7 : toFriday).AddHours(10);
            plans.Add(("event", "Town event today: " + TownEvents.All[(TownEvents.WeekNumber(friday) + friday.Year) % TownEvents.All.Count].Name, name + "'s friends are heading to the park.", friday));

            // The little one gets hungry.
            if (!string.IsNullOrEmpty(pet.Progress.kid))
            {
                var kid = Family.Babies.Find(b => b.Id == pet.Progress.kid);
                float hours = Mathf.Max(1, (pet.Progress.kidFed - 0.25f) / 0.008f * 10 / 3600f);
                if (kid != null) plans.Add(("kid", kid.Name + " is hungry", kid.Name + " would love a snack with " + name + ".", Gentle(now.AddHours(Mathf.Max(3, hours)))));
            }

            // Missing you, after most of a day away.
            plans.Add(("miss", name + " misses you", name + " has been waiting by the window. Say hi?", Gentle(now.AddHours(20))));

            plans.Sort((a, b) => a.when.CompareTo(b.when));
            int count = 0;
            foreach (var p in plans)
            {
                if (count >= 4) break;
                double seconds = (p.when - now).TotalSeconds;
                if (seconds < 60) continue;
                var plan = p;
                Safe(() => PocketPetNotifySchedule("pocketpet." + plan.id, plan.title, plan.body, seconds));
                count++;
            }
        }
    }
}
