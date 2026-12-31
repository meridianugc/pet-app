using UnityEngine;

namespace PocketPet
{
    /// The cliff house at the end of Birdview Avenue on Point Dume. It's never for sale: you take it from Dray at the
    /// end of act 2, and from then on it does everything your other homes do. Its garage stands across the street.
    public partial class Life
    {
        const float CliffX = -5244.6f;

        /// Where you stand to go in.
        static Vector3 CliffDoor => West.W(CliffX - 0.65f, West.DumeY, West.MalibuK - 165.1f);
        static Vector3 CliffGarage => West.W(-5231.4f, West.DumeY, West.MalibuK - 138.2f);

        void WireCliffHouse(Abroad.Land land)
        {
            var d = new Aurelia.DoorSpot { Door = West.W(CliffX - 0.65f, West.DumeY, West.MalibuK - 166.2f), Stand = CliffDoor, Face = 270, Ok = true }; d.Stand.y = 0;
            var t = SpotThing(land.Root, "westhome0", "Point Dume cliff house", d, new Vector3(1.9f, 2.5f, 0.8f));
            t.Add(new Act { Name = "Ring the bell", Minutes = 0, Blocked = s => s.westHomes[0] > 0 ? "It's yours" : null, OnDone = l => l.Toast("Nobody answers. Someone's watching from upstairs.") });
            HomeDoorActs(t, "west0");
        }

        /// The night it becomes yours: the keys, the garage and the way down to your vault come with it.
        void GiveCliffHouse()
        {
            Pick_("cliff house"); Save.westHomes[0] = 1; Save.lastPlace = "west0"; GiveUp(HomeOf("west0"), UpGarage | UpVault); homeGaragesDirty = true;
            Hud.Say("The cliff house on Point Dume is yours", Hud.Gold, 4); Sfx("jingle_skill", 0.8f);
        }
    }
}
