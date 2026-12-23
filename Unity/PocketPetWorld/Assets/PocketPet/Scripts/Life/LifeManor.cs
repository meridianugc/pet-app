using System;
using UnityEngine;

namespace PocketPet
{
    /// Living at Cliffside Manor: walk in through the front doors and use the rooms.
    public partial class Life
    {
        const int ManorHome = 5;

        void SetUpManor()
        {
            Func<LifeSave, string> mine = s => BeachHomeUse(s, ManorHome);
            Thing Spot(string id, string title, Vector3 at, Vector3 size, Vector3 stand)
            {
                at.y = Manor.Top; stand.y = 0;
                var d = at - stand; d.y = 0;
                return PalmSpot(id, title, at, size, stand, Quaternion.LookRotation(d).eulerAngles.y);
            }
            Spot("manorfire", "Fire table", Manor.At(4, -94.5f), new Vector3(2.4f, 1.2f, 2.4f), Manor.At(4, -96.6f))
                .Add(new Act { Name = "Relax by the fire", Minutes = 60, Main = Need.Fun, Gain = 40, Also = new[] { (Need.Energy, 15f) }, Anim = "idle", Line = "The whole Pacific, wall to wall.", Blocked = mine });
            Spot("manorpiano", "Grand piano", Manor.At(12, -88.6f), new Vector3(1.8f, 1.6f, 2.6f), Manor.At(12, -91.0f))
                .Add(new Act { Name = "Play the piano", Minutes = 45, Main = Need.Fun, Gain = 25, Trains = Skill.Creativity, Xp = 50, Anim = "pickup", Line = "It's all about the echo in here.", Blocked = mine });
            var bar = Spot("manorbar", "The bar", Manor.At(-6, -90.6f), new Vector3(1.6f, 1.6f, 5f), Manor.At(-3.6f, -90.6f));
            bar.Add(new Act { Name = "Pour a green smoothie", Minutes = 10, Main = Need.Hunger, Gain = 18, Also = new[] { (Need.Energy, 8f) }, Anim = "pickup", Line = "Tastes like a lawn. A rich lawn.", Blocked = mine });
            bar.Add(new Act { Name = "Throw a party · $600", Minutes = 180, Cost = 600, Main = Need.Social, Gain = 90, Also = new[] { (Need.Fun, 70f) }, Trains = Skill.Charisma, Xp = 60, Anim = "victory", Line = "House rule: nobody touches the lab.", Blocked = mine });
            Spot("manorpool", "Infinity pool", Manor.At(28, -92), new Vector3(9, 1f, 5), Manor.At(28, -97.2f))
                .Add(new Act { Name = "Swim in the infinity pool", Minutes = 45, Main = Need.Fun, Gain = 40, Also = new[] { (Need.Hygiene, 25f), (Need.Energy, -5f) }, Trains = Skill.Fitness, Xp = 40, Anim = "run", Line = "The edge just disappears into the ocean.", Blocked = mine });
            Spot("manorterrace", "Ocean terrace", Manor.At(4, -111.4f), new Vector3(8, 1.2f, 0.4f), Manor.At(4, -110.2f))
                .Add(new Act { Name = "Watch the ocean", Minutes = 30, Main = Need.Fun, Gain = 25, Anim = "idle", Line = "You can hear the waves hit the rocks.", Blocked = mine });
            Spot("manorkitchen", "Kitchen island", Manor.At(-12.6f, -80.6f), new Vector3(3, 1.4f, 3), Manor.At(-14.2f, -83f))
                .Add(new Act { Name = "Cook a gourmet dinner · $30", Minutes = 40, Cost = 30, Main = Need.Hunger, Gain = 70, Trains = Skill.Cooking, Xp = 60, Anim = "pickup", Line = "Seared scallops. Easy.", Blocked = mine });
            Spot("manorcars", "Car gallery", Manor.At(-17.5f, -74), new Vector3(3, 1.6f, 3), Manor.At(-21.4f, -73f))
                .Add(new Act { Name = "Admire the collection", Minutes = 20, Main = Need.Fun, Gain = 25, Trains = Skill.Mechanic, Xp = 15, Anim = "idle", Line = "There's always room for one more.", Blocked = mine });
        }

        void ManorTick()
        {
            if (Town == null) return;
            var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position;
            Town.ManorTick(me, Save.beachHomes[ManorHome] > 0, darkness);
            if (!InCar && Manor.Indoors(me) && Save.First("manor")) Toast("Welcome home. The living room, kitchen, pool terrace and car gallery are all yours to use.");
        }
    }
}
