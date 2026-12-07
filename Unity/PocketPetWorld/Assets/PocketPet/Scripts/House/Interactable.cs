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

        public Interactable Add(string label, NeedKind need, float gain, float seconds, PetPose pose, string line)
        {
            Actions.Add(new PetAction { Label = label, Need = need, Gain = gain, Seconds = seconds, Pose = pose, Line = line });
            return this;
        }

        /// How appealing this object is to the pet right now, given its needs.
        public float Appeal(Needs needs, out PetAction best)
        {
            best = null;
            float score = 0;
            foreach (var action in Actions)
            {
                float lack = 1 - needs.Get(action.Need);
                float value = lack * lack * action.Gain * 10;
                if (value > score) { score = value; best = action; }
            }
            return score;
        }
    }
}
