using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    public enum NeedKind { Hunger, Energy, Fun, Hygiene, Social, Comfort }

    /// One thing the pet can do with an object, like "Nap" on the bed.
    public class PetAction
    {
        public string Label;
        public NeedKind Need;
        public float Gain;          // how much of the need it fills over the whole action (0..1)
        public float Seconds;       // how long it takes
        public PetPose Pose;        // how the pet looks while doing it
        public string Line;         // what the pet says when it starts
        public int Cost;            // bricks it costs (a cafe treat, a toy from the shop)
        public int Reward;          // bricks it earns (going to work)
        public int Xp = 5;          // growth points for finishing it
        public float EnergyCost;    // how tiring it is
        public LifeStage MinStage = LifeStage.Baby;
        public LifeStage MaxStage = LifeStage.Adult;
        public bool Fits(LifeStage stage) => stage >= MinStage && stage <= MaxStage;
    }

    public enum PetPose { Stand, Eat, Sleep, Play, Sit, Bathe, Dance, Read }

    /// A piece of furniture the pet can use. Tapping it opens a ring of actions.
    public class Interactable : MonoBehaviour
    {
        public string Title;
        public readonly List<PetAction> Actions = new List<PetAction>();
        /// Where the pet stands to use it, in world space, and the direction it faces.
        public Vector3 UsePoint;
        public Vector3 FacePoint;
        /// Some objects (bed, sofa, tub) let the pet get on them.
        public Vector3? OnPoint;
        /// False for places the pet only goes when you send it (work, the shop).
        public bool Autonomous = true;
        /// Places outside the house show up on the map.
        public bool OnMap;

        public Interactable Add(string label, NeedKind need, float gain, float seconds, PetPose pose, string line)
        {
            Actions.Add(new PetAction { Label = label, Need = need, Gain = gain, Seconds = seconds, Pose = pose, Line = line });
            return this;
        }

        /// Tweaks the action added last.
        public Interactable With(int cost = 0, int reward = 0, int xp = -1, float energy = 0, LifeStage min = LifeStage.Baby, LifeStage max = LifeStage.Adult)
        {
            var a = Actions[Actions.Count - 1];
            a.Cost = cost; a.Reward = reward; if (xp >= 0) a.Xp = xp; a.EnergyCost = energy; a.MinStage = min; a.MaxStage = max;
            return this;
        }

        /// How appealing this object is to the pet right now, given its needs.
        public float Appeal(Needs needs, LifeStage stage, out PetAction best)
        {
            best = null;
            float score = 0;
            if (!Autonomous) return 0;
            foreach (var action in Actions)
            {
                if (!action.Fits(stage) || action.Cost > 0 || action.Reward > 0) continue;
                float lack = 1 - needs.Get(action.Need);
                float value = lack * lack * action.Gain * 10;
                if (value > score) { score = value; best = action; }
            }
            return score;
        }
    }
}
