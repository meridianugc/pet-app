using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    public enum Skill { Cooking, Fitness, Creativity, Smarts, Charm, Music, Gardening }
    public enum Trait { Curious, Adventurous, Cuddly, Playful, Artsy }

    /// Skills that level up with practice, and a personality that forms from how the pet
    /// is raised. Both live inside Progress so they are saved with the pet.
    public static class Personality
    {
        public static readonly Skill[] Skills = { Skill.Cooking, Skill.Fitness, Skill.Creativity, Skill.Smarts, Skill.Charm, Skill.Music, Skill.Gardening };
        public static readonly Trait[] Traits = { Trait.Curious, Trait.Adventurous, Trait.Cuddly, Trait.Playful, Trait.Artsy };

        public static string Name(Skill s) => s.ToString();

        public static string Name(Trait t)
        {
            switch (t)
            {
                case Trait.Curious: return "Curious";
                case Trait.Adventurous: return "Adventurous";
                case Trait.Cuddly: return "Cuddly";
                case Trait.Playful: return "Playful";
                default: return "Artsy";
            }
        }

        public static string Describe(Trait t)
        {
            switch (t)
            {
                case Trait.Curious: return "Loves books and learning new things.";
                case Trait.Adventurous: return "Always wants to go outside and explore.";
                case Trait.Cuddly: return "Lives for hugs and quiet time with you.";
                case Trait.Playful: return "Never too tired for one more game.";
                default: return "Paints, dances and makes things.";
            }
        }

        public static Color Tint(Skill s)
        {
            switch (s)
            {
                case Skill.Cooking: return Shapes.Hex("#FF9F5A");
                case Skill.Fitness: return Shapes.Hex("#5FD3A0");
                case Skill.Creativity: return Shapes.Hex("#FF7FA6");
                case Skill.Smarts: return Shapes.Hex("#7FA8FF");
                case Skill.Charm: return Shapes.Hex("#FFC93C");
                case Skill.Music: return Shapes.Hex("#B98CFF");
                default: return Shapes.Hex("#7CC46A");
            }
        }

        /// Which skill an action practices, from what it is.
        public static Skill? SkillFor(PetAction a, bool outdoors)
        {
            string l = a.Label.ToLowerInvariant();
            if (l.Contains("cook") || l.Contains("baby food") || l.Contains("groceries")) return Skill.Cooking;
            if (l.Contains("hike") || l.Contains("slide") || l.Contains("splash") || l.Contains("sand")) return Skill.Fitness;
            if (l.Contains("paint") || l.Contains("dress") || l.Contains("stack") || l.Contains("pictures")) return Skill.Creativity;
            if (l.Contains("read") || l.Contains("study") || l.Contains("homework") || l.Contains("work")) return Skill.Smarts;
            if (l.Contains("hang out") || l.Contains("ducks") || l.Contains("hug") || l.Contains("visit")) return Skill.Charm;
            if (l.Contains("dance") || l.Contains("radio") || l.Contains("music")) return Skill.Music;
            if (l.Contains("water") || l.Contains("plant") || l.Contains("garden")) return Skill.Gardening;
            if (outdoors) return Skill.Fitness;
            return null;
        }

        /// Which way an action nudges the personality.
        public static Trait? TraitFor(PetAction a, bool outdoors)
        {
            var skill = SkillFor(a, outdoors);
            if (outdoors) return Trait.Adventurous;
            if (skill == Skill.Smarts) return Trait.Curious;
            if (skill == Skill.Creativity || skill == Skill.Music) return Trait.Artsy;
            if (a.Need == NeedKind.Social || a.Need == NeedKind.Comfort) return Trait.Cuddly;
            if (a.Need == NeedKind.Fun) return Trait.Playful;
            return null;
        }

        public static int Level(float xp) => Mathf.Min(10, Mathf.FloorToInt(Mathf.Sqrt(xp / 6f)));
        public static float LevelFraction(float xp)
        {
            int l = Level(xp);
            if (l >= 10) return 1;
            float lo = l * l * 6f, hi = (l + 1) * (l + 1) * 6f;
            return Mathf.Clamp01((xp - lo) / (hi - lo));
        }

        /// The things a pet with this personality likes to say on its own.
        public static string Chatter(Trait t)
        {
            string[] lines;
            switch (t)
            {
                case Trait.Curious: lines = new[] { "Why is the sky blue?", "I wonder what's in that book...", "How do birds fly?" }; break;
                case Trait.Adventurous: lines = new[] { "Can we go to the park?", "Let's hike to the top!", "I bet there are bugs outside!" }; break;
                case Trait.Cuddly: lines = new[] { "Hold me?", "You're my favorite.", "Let's snuggle on the sofa." }; break;
                case Trait.Playful: lines = new[] { "Tag! You're it!", "Play with me!", "Watch this trick!" }; break;
                default: lines = new[] { "I want to paint something!", "La la la~", "Do you like my dance?" }; break;
            }
            return lines[Random.Range(0, lines.Length)];
        }
    }
}
