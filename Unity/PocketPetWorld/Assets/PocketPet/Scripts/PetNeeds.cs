using System;
using UnityEngine;

namespace PocketPet
{
    /// What the newborn can be asking for. Order matters: earlier needs win when two are equal.
    public enum Need { None, Hungry, Burp, Diaper, Messy, Sleepy, Cuddle }

    /// The newborn's needs as plain numbers from 0 (fine) to 1 (urgent).
    /// Pure data so it can be saved, tested and shared with the native app.
    [Serializable]
    public class PetNeeds
    {
        public float hunger = 0.55f;
        public float burp;
        public float diaper = 0.2f;
        public float mess;
        public float sleepy = 0.3f;
        public float lonely = 0.4f;
        public bool asleep;
        public float sleptSeconds;

        // How fast each need grows per real minute of play.
        const float HungerRate = 0.035f;
        const float DiaperRate = 0.02f;
        const float SleepyRate = 0.025f;
        const float LonelyRate = 0.04f;

        /// Needs at or above this make the baby fuss; above Cry it cries.
        public const float Fuss = 0.55f;
        public const float Cry = 0.8f;

        public void Tick(float seconds)
        {
            float minutes = seconds / 60f;
            if (asleep)
            {
                sleptSeconds += seconds;
                sleepy = Mathf.Max(0, sleepy - minutes * 0.25f);
                hunger = Mathf.Min(1, hunger + minutes * HungerRate * 0.4f);
                if (sleepy <= 0.01f || hunger >= Cry) asleep = false;
                return;
            }
            hunger = Mathf.Min(1, hunger + minutes * HungerRate);
            diaper = Mathf.Min(1, diaper + minutes * DiaperRate);
            sleepy = Mathf.Min(1, sleepy + minutes * SleepyRate);
            lonely = Mathf.Min(1, lonely + minutes * LonelyRate);
        }

        public Need Top
        {
            get
            {
                if (asleep) return Need.None;
                Need best = Need.None;
                float level = Fuss;
                void Consider(Need need, float value)
                {
                    if (value >= level) { best = need; level = value + 0.0001f; }
                }
                Consider(Need.Messy, mess);
                Consider(Need.Burp, burp);
                Consider(Need.Hungry, hunger);
                Consider(Need.Diaper, diaper);
                Consider(Need.Sleepy, sleepy);
                Consider(Need.Cuddle, lonely);
                return best;
            }
        }

        public float Level(Need need)
        {
            switch (need)
            {
                case Need.Hungry: return hunger;
                case Need.Burp: return burp;
                case Need.Diaper: return diaper;
                case Need.Messy: return mess;
                case Need.Sleepy: return sleepy;
                case Need.Cuddle: return lonely;
                default: return 0;
            }
        }

        /// 0 is miserable, 1 is perfectly content.
        public float Happiness
        {
            get
            {
                float worst = Mathf.Max(hunger, Mathf.Max(burp, Mathf.Max(diaper, Mathf.Max(mess, Mathf.Max(sleepy * 0.8f, lonely * 0.7f)))));
                return Mathf.Clamp01(1f - worst);
            }
        }

        public bool AllCaredFor => !asleep && Top == Need.None && Happiness > 0.6f;

        // Care actions. Each returns true when it helped.

        /// A sip of milk. Too fast a feed makes a burp build up, and an unburped baby may spit up.
        public bool Feed(float amount)
        {
            if (hunger <= 0.02f) return false;
            hunger = Mathf.Max(0, hunger - amount);
            burp = Mathf.Min(1, burp + amount * 0.9f);
            lonely = Mathf.Max(0, lonely - amount * 0.3f);
            return true;
        }

        public bool Pat(float amount)
        {
            if (burp <= 0.02f) return false;
            burp = Mathf.Max(0, burp - amount);
            return true;
        }

        public bool Change()
        {
            if (diaper < 0.25f) return false;
            diaper = 0;
            return true;
        }

        public bool Wipe(float amount)
        {
            if (mess <= 0.01f) return false;
            mess = Mathf.Max(0, mess - amount);
            return true;
        }

        public bool Cuddle(float amount)
        {
            lonely = Mathf.Max(0, lonely - amount);
            return true;
        }

        /// Gentle rocking. Returns true when the baby drifts off.
        public bool Rock(float amount)
        {
            if (asleep) return false;
            lonely = Mathf.Max(0, lonely - amount * 0.5f);
            if (sleepy < 0.35f || hunger > Fuss || diaper > Fuss || burp > Fuss) return false;
            asleep = true;
            sleptSeconds = 0;
            return true;
        }

        public void Spit()
        {
            mess = 1;
            burp = 0;
            hunger = Mathf.Min(1, hunger + 0.15f);
        }
    }
}
