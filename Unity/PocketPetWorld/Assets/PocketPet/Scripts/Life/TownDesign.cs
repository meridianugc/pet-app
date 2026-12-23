using UnityEngine;

namespace PocketPet
{
    /// Nest & Nook's front window on Main Street: a living-room set you can see from the
    /// sidewalk (sofa, coffee table, a reading chair, a floor lamp, a mirror, books and plants).
    public partial class Town
    {
        void DecorWindow(Transform inside, float w, float deep, int seed)
        {
            var keep = Fit.Look;
            Fit.Look = new Decor { Wood = "#9C7148", Front = "#5E7A5A", Accent = "#C9707A", Top = "#EFE6D6", Seat = "#9DB59A", Leg = "#3A332B", Fill = 1, Stock = new[] { "#E8C5C1", "#9DB59A", "#F2E8D8", "#C98F5E", "#5E7A5A" } };
            Fit.Rug(inside, inside.TransformPoint(V(-0.6f, 0, 2.5f)), 2.9f, 1.9f, "#C9B8A6", true);
            Fit.Make(inside, "loungeSofa", V(-0.6f, 0, 3.4f), 0, V(2.1f, 0.85f, 0.9f), seed);
            Fit.Make(inside, "tableCoffee", V(-0.6f, 0, 2.35f), 0, V(1.0f, 0.42f, 0.6f), seed);
            Fit.Make(inside, "loungeDesignChair", V(1.6f, 0, 2.3f), 40, V(0.8f, 0.9f, 0.8f), seed);
            Fit.Make(inside, "sideTable", V(1.05f, 0, 3.5f), 0, V(0.45f, 0.55f, 0.45f), seed);
            Fit.Make(inside, "lampRoundTable", V(1.05f, 0.55f, 3.5f), 0, V(0.28f, 0.45f, 0.28f), seed);
            Fit.Make(inside, "lampRoundFloor", V(-2.3f, 0, 3.6f), 0, V(0.4f, 1.6f, 0.4f), seed);
            Fit.Make(inside, "bathroomMirror", V(-0.6f, 1.45f, deep - 0.03f), 0, V(1.1f, 0.75f, 0.04f), seed);
            Fit.Make(inside, "bookcaseOpenLow", V(2.6f, 0, deep - 0.25f), 0, V(1.2f, 1.0f, 0.4f), seed);
            Fit.Make(inside, "pottedPlant", V(-w + 0.6f, 0, deep - 0.5f), 0, V(0.6f, 1.4f, 0.6f), seed);
            Fit.Make(inside, "plantSmall2", V(-0.4f, 0.42f, 2.35f), 0, V(0.24f, 0.3f, 0.24f), seed);
            Fit.Look = keep;
        }
    }
}
