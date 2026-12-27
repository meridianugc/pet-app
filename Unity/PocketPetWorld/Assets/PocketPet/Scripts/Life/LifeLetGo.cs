using UnityEngine;

namespace PocketPet
{
    /// Things that carry you along by themselves (a swim, a soak, a ride for the fun of it) always let go of you when you
    /// want them to: the big button says so, and a push of the stick or a tap does the same.
    public partial class Life
    {
        string letGoSay; bool letGo, letGoStill, undressed; float letGoFor, letGoPush; MainAct letGoAct;

        /// From here on you can stop. What moves you looks at LetMeGo and puts you back on your feet.
        void CanLetGo(string say)
        {
            letGoSay = say; letGo = false; letGoFor = letGoPush = 0; letGoStill = Hud.Stick.Value.sqrMagnitude < 0.01f;
            letGoAct = new MainAct { Key = "let go", Say = say, Icon = "stop", Tap = () => letGo = true };
        }

        bool LetMeGo => garageRide && letGoSay != null && letGo;
        bool LettingGo => garageRide && letGoSay != null && !letGo && !Hud.Busy;

        void LetGoTick(bool feet, float dt)
        {
            if (letGoSay != null && !garageRide) letGoSay = null;
            if (!LettingGo) return;
            letGoFor += dt; float push = Hud.Stick.Value.magnitude;
            // Still pushing from the walk here doesn't count.
            if (push < 0.1f) { letGoStill = true; letGoPush = 0; } else if (letGoStill && push > 0.3f && (letGoPush += dt) > 0.12f) letGo = true;
        }

        void LetGoTap() { if (LettingGo && letGoFor > 0.8f) letGo = true; }

        // ---------- What you wear in the water ----------

        struct Worn { public int Top, Bottom; public bool Uniform, Robe; }

        /// The robe or the uniform comes off, and the armor with it.
        Worn Undress()
        {
            var w = new Worn { Top = Save.top, Bottom = Save.bottom, Uniform = Dressed, Robe = InRobe }; undressed = true; if (w.Uniform) HangUpVest(); return w;
        }

        void Dress(Worn w)
        {
            undressed = false; if (!w.Uniform || Dressed) return;
            Save.underTop = Save.top; if (w.Bottom != Save.bottom) Save.underBottom = Save.bottom; Save.top = w.Top; Save.bottom = w.Bottom; You.Restyle(Save);
            if (w.Robe) Robe.On(You.Look, false, Member ? "#23325C" : null, Member ? "#B98E3E" : null);
        }

        // ---------- Walls ----------

        /// A wall of this room between you and there?
        public bool WallTo(Vector3 to) => You.WallTo(to) || ShopIn != null && ShopIn.RockBetween(You.transform.position, to);

        /// Underground, a thing on the far side of a wall can't be tapped or used from here. Whatever you're standing right
        /// at always can.
        bool BehindWall(Thing t, Vector3 at)
        {
            if (!Underground || ShopIn == null || t.Dynamic || You.SeesSpot(t.Stand)) return false;
            var d = Flat(at - You.transform.position); return d.magnitude > 0.6f && WallTo(You.transform.position + d.normalized * (d.magnitude - 0.6f));
        }
    }
}
