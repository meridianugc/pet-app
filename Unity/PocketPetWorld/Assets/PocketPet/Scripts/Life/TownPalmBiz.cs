using UnityEngine;

namespace PocketPet
{
    /// Palm Shores part 3, the world side: the six beach businesses' buildings and doors,
    /// the cliffside homes you can buy in Realty, bonfires and weekend fireworks.
    public partial class Town
    {
        /// The Cliffside homes sold in the Realty app (x along Shore Boulevard). The last is Cliffside
        /// Manor, up on its own point: its front door is on the motor court.
        public static readonly float[] BeachHomeX = { -435.5f, -396.5f, -338, -299, -240.5f, -146 };
        public const float BeachHomeZ = -668;
        public static Vector3 BeachHomeStand(int i) => new Vector3(BeachHomeX[i], 0, i == 5 ? -727.4f : -650.1f);
        public static readonly Vector3 TikiAt = new Vector3(255, 0, -664);
        public static readonly Vector3 HeliPad = new Vector3(712, 0, -667);
        public static readonly Vector3 RideRollAt = new Vector3(140, 0, -659);
        public static readonly float[] FirePitX = { 260, 390, 520 };
        public const float FirePitZ = -682;
        public static readonly float[] LifeguardX = { 40, 210, 470 };
        public static Vector3 LifeguardStand(int i) => new Vector3(LifeguardX[i] + 2.2f, 0, -666.5f);

        Transform heliRotor;
        readonly System.Collections.Generic.List<GameObject> bonfires = new System.Collections.Generic.List<GameObject>();
        /// Bonfires burn from 7 PM to 1 AM.
        public bool BonfiresLit { set { foreach (var b in bonfires) if (b.activeSelf != value) b.SetActive(value); } }

        static void SetSite(string id, Vector3 door, float inward)
        {
            var s = Site(id);
            if (s == null) return;
            s.Door = door;
            s.Face = inward;
            s.Stand = door + Quaternion.Euler(0, inward, 0) * new Vector3(0, 0, -1.4f);
        }

        void PalmBizSites()
        {
            // Sunset Pier: the pier office in the third booth.
            var pierSite = Site("pier");
            if (pierSite != null) FrontDoor(pierSite, V(PierX - 3.48f, 0, -708), 270, Shapes.Mat(Shapes.Hex("#1F6FB2"), 0.4f));
            // Swell Surf: the side door of the shack.
            SetSite("surf", SurfShack + V(3.6f, 0, -1.6f), 270);

            AirTours();

            // Bonfires in the fire pits after dark.
            foreach (var x in FirePitX)
            {
                var f = new GameObject("Bonfire").transform; f.SetParent(root, false);
                f.position = V(x, 0, FirePitZ);
                Shapes.Ball(f, V(0, 0.55f, 0), 0.9f, Shapes.Glow(Shapes.Hex("#FF8A2A")), "Flame").transform.localScale = V(0.9f, 1.3f, 0.9f);
                Shapes.Ball(f, V(0, 0.9f, 0), 0.5f, Shapes.Glow(Shapes.Hex("#FFD36A")), "Flame core").transform.localScale = V(0.5f, 0.9f, 0.5f);
                foreach (var b in f.GetComponentsInChildren<Transform>()) if (b != f) b.localPosition = b.name == "Flame" ? V(0, 0.55f, 0) : V(0, 0.9f, 0);
                bonfires.Add(f.gameObject);
                Solids.Add(new Rect(x - 1.5f, FirePitZ - 1.5f, 3, 3));
            }
            Pins.Add((new Vector2(SurfShack.x, SurfShack.z), Shapes.Hex("#2EC4B6"), "Swell Surf"));
            Pins.Add((new Vector2(PierX - 30, PierEnd - 20), Shapes.Hex("#E2463F"), "Pacific Plunge"));
        }

        void TickPalmBiz(float dt)
        {
            if (heliRotor != null) heliRotor.Rotate(0, 30 * dt, 0, Space.Self);
            foreach (var b in bonfires)
                if (b.activeSelf)
                {
                    float k = 1 + Mathf.PerlinNoise(Time.time * 3, b.transform.position.x) * 0.25f;
                    b.transform.localScale = V(1, k, 1);
                }
        }
    }
}
