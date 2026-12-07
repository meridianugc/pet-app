using System;
using UnityEngine;

namespace PocketPet
{
    /// Six needs from 0 (empty) to 1 (full). They drain slowly while you play and
    /// a little while you're away, and objects in the house fill them back up.
    [Serializable]
    public class Needs
    {
        public float hunger = 0.7f, energy = 0.8f, fun = 0.6f, hygiene = 0.75f, social = 0.5f, comfort = 0.7f;

        // Drain per real minute.
        static readonly float[] Drain = { 0.030f, 0.018f, 0.035f, 0.015f, 0.025f, 0.020f };

        public static readonly NeedKind[] All = { NeedKind.Hunger, NeedKind.Energy, NeedKind.Fun, NeedKind.Hygiene, NeedKind.Social, NeedKind.Comfort };

        public float Get(NeedKind kind)
        {
            switch (kind)
            {
                case NeedKind.Hunger: return hunger;
                case NeedKind.Energy: return energy;
                case NeedKind.Fun: return fun;
                case NeedKind.Hygiene: return hygiene;
                case NeedKind.Social: return social;
                default: return comfort;
            }
        }

        public void Set(NeedKind kind, float value)
        {
            value = Mathf.Clamp01(value);
            switch (kind)
            {
                case NeedKind.Hunger: hunger = value; break;
                case NeedKind.Energy: energy = value; break;
                case NeedKind.Fun: fun = value; break;
                case NeedKind.Hygiene: hygiene = value; break;
                case NeedKind.Social: social = value; break;
                default: comfort = value; break;
            }
        }

        public void Add(NeedKind kind, float amount) => Set(kind, Get(kind) + amount);

        public void Tick(float seconds, NeedKind? beingFilled = null)
        {
            float minutes = seconds / 60f;
            for (int i = 0; i < All.Length; i++)
            {
                if (beingFilled == All[i]) continue;
                Add(All[i], -Drain[i] * minutes);
            }
        }

        public NeedKind Lowest
        {
            get
            {
                var lowest = NeedKind.Hunger;
                foreach (var kind in All) if (Get(kind) < Get(lowest)) lowest = kind;
                return lowest;
            }
        }

        /// Overall mood from 0 to 1; low needs weigh more.
        public float Mood
        {
            get
            {
                float total = 0, weight = 0;
                foreach (var kind in All)
                {
                    float v = Get(kind);
                    float w = 1.5f - v;
                    total += v * w;
                    weight += w;
                }
                return total / weight;
            }
        }

        public static string Name(NeedKind kind)
        {
            switch (kind)
            {
                case NeedKind.Hunger: return "Hunger";
                case NeedKind.Energy: return "Energy";
                case NeedKind.Fun: return "Fun";
                case NeedKind.Hygiene: return "Hygiene";
                case NeedKind.Social: return "Love";
                default: return "Comfort";
            }
        }

        public static Color Tint(NeedKind kind)
        {
            switch (kind)
            {
                case NeedKind.Hunger: return Shapes.Hex("#FF9F5A");
                case NeedKind.Energy: return Shapes.Hex("#7FA8FF");
                case NeedKind.Fun: return Shapes.Hex("#FFC93C");
                case NeedKind.Hygiene: return Shapes.Hex("#5FD3E0");
                case NeedKind.Social: return Shapes.Hex("#FF7FA6");
                default: return Shapes.Hex("#9BD67A");
            }
        }
    }
}
