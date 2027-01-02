using UnityEngine;

namespace PocketPet
{
    /// The other half of BonesBack: after everybody else's Update, and when the person is switched off.
    [DefaultExecutionOrder(1000)]
    public class BonesBackLate : MonoBehaviour
    {
        public BonesBack Early;
        void Update() { if (Early != null) Early.Restore(); }
        void OnDisable() { if (Early != null) Early.Restore(); }
    }
}
