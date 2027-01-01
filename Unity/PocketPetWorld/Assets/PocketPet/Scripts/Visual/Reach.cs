using UnityEngine;

namespace PocketPet
{
    /// How far you can see. Big things show all the way out; the smaller something is, the sooner
    /// it's left out, so the street can be full of small things without slowing the phone down.
    public static class Reach
    {
        public const float Far = 900, FogNear = 90, FogFar = 700, FogNearCar = 120, FogFarCar = 860;

        // Unity layers used only for this, smallest things first.
        const int First = 20;
        /// Things this big or bigger show all the way out.
        public const float Big = 11;
        static readonly float[] Sizes = { 0.7f, 1.8f, 4.5f, 11f };
        static readonly float[] SeenFrom = { 42, 95, 210, 420 };
        /// Trim, bars and ledges thinner than 10 cm on something big (Kit splits them off). From 420 m that's a third
        /// of a pixel or less, half gone in the haze.
        public const int Fine = First + 4;
        const float FineSeen = 420;
        /// Everything smaller than Big, for the on-phone cost test.
        public const int SmallLayers = 1 << First | 1 << First + 1 | 1 << First + 2 | 1 << First + 3 | 1 << Fine;
        /// Street lamps are thin but tall: seen as far as something twice their size.
        public const int Lamp = First + 3;
        /// Thin parts in one long shape (rails, lines on a ramp): seen from 210 m, like something 2 to 4 m big.
        public const int Detail = First + 2;
        /// The shadows of a shop's furniture: only near by.
        public const int RoomShade = First + 1;
        /// Tests: show the fine parts from any distance, to see what leaving them out changes.
        public static bool FineAlways;
        static bool fineShown;
        static readonly float[] Shade = { 14, 34, 75, 130 };
        static readonly float[] near = new float[32];

        /// How much farther than usual small things show right now: 1 normally, up to 9 through a scope.
        public static float Zoom { get; private set; } = 1;
        /// Below deck you look out through a window or a doorway: small things ashore stop showing sooner (1 = as usual).
        public static float Cabin = 1;
        /// High over the town in the suit the whole map is in the picture: thin trim and things of 5 to 11 m far below stop showing a little sooner (1 = as usual).
        public static float High = 1; static float highShown = 1;
        /// From how far something on this layer is drawn right now.
        public static float Seen(int layer) => near[layer] > 0 ? near[layer] : float.MaxValue;

        public static readonly float[] Shadows = MakeShadows();
        static float[] MakeShadows()
        {
            var d = new float[32];
            for (int i = 0; i < Shade.Length; i++) d[First + i] = Shade[i];
            d[Fine] = Shade[3];
            return d;
        }

        /// Where something is, worked out from its mesh: what is switched off doesn't know yet.
        public static Bounds Bounds(MeshRenderer r)
        {
            if (r.gameObject.activeInHierarchy || !r.TryGetComponent<MeshFilter>(out var f)) return r.bounds;
            // Put away on the ShapeShelf, it still knows its own size.
            var m = f.sharedMesh != null ? f.sharedMesh.bounds : r.localBounds; var t = r.transform.localToWorldMatrix; var b = new Bounds(t.MultiplyPoint3x4(m.center), Vector3.zero);
            for (int i = 0; i < 8; i++) b.Encapsulate(t.MultiplyPoint3x4(m.center + Vector3.Scale(m.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
            return b;
        }

        /// Files everything under root by size.
        public static int Sort(Transform root, bool ground = true)
        {
            int n = 0;
            if (ground) Meadow.Learn(root);
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.gameObject.layer != 0) continue;
                float size = Bounds(r).size.magnitude;
                for (int i = 0; i < Sizes.Length; i++)
                    if (size < Sizes[i]) { r.gameObject.layer = First + i; n++; break; }
            }
            return n;
        }

        /// Under the ground, looking at solid rock: nothing farther off than this is drawn. 0: everything is.
        public static float Rock; static float rockShown; static readonly float[] behind = new float[32];

        /// Called every frame: zoomed in (a scope), small things show from farther away.
        public static void Apply(Camera cam, int tier)
        {
            float k = Mathf.Clamp(58f / Mathf.Max(cam.fieldOfView, 2), 1, 9) * (tier == 0 ? 1 : tier == 1 ? 0.8f : 0.6f) * Cabin;
            if (Mathf.Abs(near[First] - SeenFrom[0] * k) < 0.5f && fineShown == FineAlways && rockShown == Rock && Mathf.Abs(High - highShown) < 0.02f) return; highShown = High;
            Zoom = Mathf.Max(k, 1);
            for (int i = 0; i < SeenFrom.Length; i++) near[First + i] = SeenFrom[i] * k * (i == 3 ? High : 1);
            fineShown = FineAlways; near[Fine] = FineAlways ? 9000 : FineSeen * k * High;
            rockShown = Rock; if (Rock <= 0) { cam.layerCullDistances = near; return; }
            for (int i = 0; i < 32; i++) behind[i] = near[i] > 0 ? Mathf.Min(near[i], Rock) : Rock; cam.layerCullDistances = behind;
        }
    }
}
