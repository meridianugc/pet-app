using UnityEngine;

namespace PocketPet
{
    /// Entertainment you own: a food truck you can buy, built from the same step van as the
    /// Swell Yard's trucks, in your own wrap, with its name over the window.
    public partial class Town
    {
        public static GameObject TruckModel(Transform parent, string body, string stripe, string name)
        {
            var k = new Kit { Chart = true };
            FoodTruck(PenAt(k, Vector3.zero, 0), body, stripe);
            var d = new Kit { Chart = true };
            TruckDetail(PenAt(d, Vector3.zero, 0), body, stripe);
            var go = new GameObject("Food truck");
            go.transform.SetParent(parent, false);
            k.Build(go.transform, "Body", true, true);
            d.Build(go.transform, "Window", false, true);
            if (!string.IsNullOrEmpty(name))
            {
                var t = new GameObject(name).transform; t.SetParent(go.transform, false);
                Letters(t, new Vector3(-0.6f, 2.92f, -0.06f), name, Color.white, 4.4f, 0.42f);
            }
            return go;
        }
    }
}
