using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    public enum Pose { Stand, Sit, Lie }

    /// One thing you can do with an object: how long it takes, which needs it fills,
    /// which skill it trains, what it costs or pays, and how your sim looks doing it.
    public class Act
    {
        public string Name;
        public float Minutes = 30;            // game minutes
        public Need? Main;
        public float Gain;                    // points of Main per game hour
        public (Need need, float perHour)[] Also = new (Need, float)[0];
        public Skill? Trains;
        public float Xp;                      // per game hour
        public int Cost, Pay;
        public bool School;   // tuition: free for veterans (GI benefits)
        public bool PayBySkill;               // pay grows with the trained skill
        public Pose Pose;
        public string Anim = "idle";
        public bool Loop = true;              // restart one-shot clips while doing it
        public string Prop;                   // "plate", "mug", "phone", "book", "brush", "ball", "pan"
        public string Line;                   // what your sim says when starting
        public string Done;                   // toast when finished
        public bool UntilFull;                // keep going until Main is full
        public bool Asleep;
        public string Sound;
        public Func<LifeSave, string> Blocked;  // a reason it can't be done now, or null
        public Action<Life> OnDone;
        public string ThenThing, ThenAct;      // chain to another action (cook -> eat)
        public bool Hidden;                   // only reachable through a chain
        public Func<Careers.Choice> Ask;      // a question card shown as soon as you start (the answer is Life.Asked)
        public bool Hold;                     // runs in real game time (a live stream, a seat you stay in) instead of the quick play-out
        public bool App;                      // a phone app: opens right away instead of being a task
        public bool Door;                     // walking into it does it, no tap (LifeDoors.cs). Never on a vault door: those you open yourself
        public bool Dial;                     // a door that asks which floor first, so you aren't walked away from it
        public string Move;                   // what the hands do (a Gesture.Kind name): "Type", "Call", "Count"...
        public Act Copy() => (Act)MemberwiseClone();
    }

    /// An object in the world you can tap for a menu of actions.
    public class Thing : MonoBehaviour
    {
        public string Id, Title;
        public readonly List<Act> Acts = new List<Act>();
        public Vector3 Stand;       // where your sim stands to use it (world)
        public float Face;          // the way your sim faces while using it
        public Vector3 Seat;        // where your sim sits or lies (world)
        public float SeatYaw;
        public float SeatHeight;    // butt height for sitting
        public Vector3? Touch;      // where the hands go while using it (keyboard, counter, button)
        public bool Dynamic;        // moves around (Mochi): stand point is worked out live
        public Transform Follow;
        public Func<List<Hud.Choice>> Menu;   // builds its own action menu (people)

        public Act Get(string name) => Acts.Find(a => a.Name == name);

        public Thing Add(Act act) { Acts.Add(act); return this; }

        public void Refresh()
        {
            if (!Dynamic || Follow == null) return;
            var f = Follow.forward; f.y = 0; f.Normalize();
            Stand = Follow.position + f * 1.0f;
            Face = Quaternion.LookRotation(-f).eulerAngles.y;
            Seat = Stand;
        }
    }
}
