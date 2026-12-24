using UnityEngine;

namespace PocketPet
{
    /// On every copy of a piece of furniture: which piece it's a copy of, so the shared mesh can go
    /// when the last copy does (Town.Fit.Sweep).
    public class Fitting : MonoBehaviour
    {
        public string Key;
    }
}
