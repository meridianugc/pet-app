using UnityEngine;

namespace PocketPet
{
    /// Runs the ShapeShelf once a frame, after everything that moves the camera.
    [DefaultExecutionOrder(32000)]
    public class ShapeShelfKeeper : MonoBehaviour
    {
        public CameraRig Rig;
        public Life Game;

        void LateUpdate()
        {
            if (Rig == null || Rig.Cam == null) return;
            // Rooms stand far north of the map. The street outside the door stays loaded while you're in one.
            float z = Rig.Cam.transform.position.z;
            PerfLog.At("ShapeShelf");
            ShapeShelf.Away = Game != null && (Game.Underground || Game.OnContract || Game.DeepAway || Abroad.Here != null && Abroad.Here.Id == "west");
            ShapeShelf.Tick(Rig.Cam, z > Workplace.From);
            PerfLog.At("OutOfSight"); OutOfSight.Tick(z > Workplace.From || Abroad.Here != null || ShapeShelf.Away || Horizon.Off && Rig.Cam.transform.position.y > 70);      // in a plane there's nothing to be behind; hovering between the houses there is
            PerfLog.At("");
        }
    }
}
