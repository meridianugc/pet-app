using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Silver Screen Cinema: a lobby with the popcorn counter and posters at the front, and the
    /// screening room behind a low wall: rows of red velvet seats stepping up toward you, curtains
    /// either side of a big glowing screen on the back wall.
    public partial class Workplace
    {
        /// The film on the screen, so the game can play it while you watch.
        public Renderer CinemaScreen { get; private set; }

        static Town.RoomLook CinemaLook(string accent) => new Town.RoomLook
        {
            Floor = "carpet", FloorHex = "#5A1E24", Wall = "plaster", WallHex = "#3A2226", Back = "weave", BackHex = "#1E1416",
            Dado = "panel", DadoHex = "#2A1A1C", DadoH = 1.1f, Trim = "#C9A24A", Frame = "#1A1012", Ceil = "plaster", CeilHex = "#2A1E20", H = 4.6f, Lamp = "globe", LampHex = "#C9A24A", Light = "#FFD9A8", Power = 1.6f,
            Decor = Furnish("#5C3A26", "#8E2A2A", accent, "#E8D9B8", "#9E1E2A", "#C9A24A", false, 1),
        };

        IEnumerator CinemaRoomSteps(string name, string color, int seed)
        {
            Shell("carpet", "#5A1E24", null, "#3A2226", color, null, color, 0.7f, true);
            yield return null;
            var gold = Shapes.Mat(Shapes.Hex("#C9A24A"), 0.7f);
            var velvet = Shapes.Mat(Shapes.Hex("#8E1E28"), 0.2f);
            // The screen on the back wall, with curtains and a gold frame.
            var screen = Shapes.Box(root, P(10.4f, 2.75f, 11.92f), V(9.0f, 3.6f, 0.04f), new Material(Shapes.Glow(Shapes.Hex("#E9E2D2"))), "Screen");
            CinemaScreen = screen.GetComponent<Renderer>();
            Shapes.Box(root, P(10.4f, 4.62f, 11.88f), V(9.6f, 0.14f, 0.08f), gold, "Screen frame");
            Shapes.Box(root, P(10.4f, 0.88f, 11.88f), V(9.6f, 0.1f, 0.08f), gold, "Screen frame");
            foreach (int e in new[] { -1, 1 })
            {
                yield return null;
                for (int f = 0; f < 6; f++) Shapes.Box(root, P(10.4f + e * (5.0f + f * 0.12f), 2.3f, 11.75f - f * 0.03f), V(0.14f, 4.6f, 0.12f), velvet, "Curtain");
                Shapes.Box(root, P(10.4f + e * 5.4f, 2.3f, 11.7f), V(0.05f, 4.6f, 0.05f), gold, "Tie rope");
            }
            yield return null;
            // A stage edge under the screen.
            Shapes.Box(root, P(10.4f, 0.3f, 11.3f), V(10.6f, 0.6f, 1.2f), Shapes.Mat(Shapes.Hex("#2A1A1C"), 0.4f), "Stage");
            BlockRect(5.0f, 10.6f, 15.8f, 12);
            yield return null;
            // Rows of seats facing the screen, stepping up toward the lobby.
            for (int row = 0; row < 4; row++)
            {
                yield return null;
                float z = 9.4f - row * 1.15f, rise = row * 0.22f;
                // Two banks of seats with a flat aisle down the middle (x 10..11).
                if (rise > 0) foreach (var (cx, w) in new[] { (8.05f, 3.9f), (13.2f, 4.4f) }) Shapes.Box(root, P(cx, rise / 2, z), V(w, rise, 1.15f), Shapes.Mat(Shapes.Hex("#4A1A1E"), 0.2f), "Riser");
                for (int i = 0; i < 8; i++)
                {
                    float x = 6.6f + i * 1.0f + (i >= 4 ? 0.8f : 0);
                    Put(new[] { "loungeChairRelax" }, V(x, rise, z), 0, V(0.72f, 0.95f, 0.8f), false);
                }
                BlockRect(6.1f, z - 0.5f, 10.0f, z + 0.5f);
                BlockRect(11.0f, z - 0.5f, 15.4f, z + 0.5f);
            }
            yield return null;
            var seats = Group("Seats", V(11.4f, 0, 9.4f));
            var seat = Station(seats, "seats", "Seats", V(10.5f, 0, 9.4f), 90);
            seat.Seat = P(11.4f, 0, 9.4f); seat.SeatYaw = 0; seat.SeatHeight = 0.45f;
            // Moviegoers.
            Sitter("viewer1", "Casual2_Female", seed + 1, V(8.6f, 0, 9.4f), 0, PocketPet.Gesture.Kind.Rest);
            yield return null;
            Sitter("viewer2", "Casual_Male", seed + 2, V(9.6f, 0, 9.4f), 0, PocketPet.Gesture.Kind.Rest);
            yield return null;
            Sitter("viewer3", "Casual3_Female", seed + 3, V(12.4f, 0, 8.25f), 0, PocketPet.Gesture.Kind.Sip, seat: 0.67f);
            yield return null;
            // The lobby: popcorn counter, a popcorn machine, posters, the box office.
            for (float x = 13.4f; x <= 16.4f; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, 3.0f), 180, V(1.0f, 1.0f, 0.7f));
            yield return null;
            var machine = Group("Popcorn machine", V(16.9f, 0, 3.6f));
            Shapes.Box(root, P(16.9f, 0.5f, 3.6f), V(0.8f, 1.0f, 0.6f), Shapes.Mat(Shapes.Hex("#B3261E"), 0.5f), "Popcorn cart");
            Shapes.Box(root, P(16.9f, 1.4f, 3.6f), V(0.78f, 0.8f, 0.58f), Shapes.Mat(new Color(0.9f, 0.85f, 0.7f, 0.45f), 0.95f), "Popcorn glass");
            Shapes.Box(root, P(16.9f, 1.18f, 3.6f), V(0.72f, 0.34f, 0.52f), Shapes.Mat(Shapes.Hex("#F6E2A0"), 0.2f), "Popcorn");
            Shapes.Box(root, P(16.9f, 1.86f, 3.6f), V(0.84f, 0.1f, 0.64f), Shapes.Mat(Shapes.Hex("#B3261E"), 0.5f), "Popcorn top");
            BlockRect(16.4f, 3.2f, 17.4f, 4.0f);
            yield return null;
            var counter = Group("Concessions", V(14.9f, 0, 3.0f));
            Station(counter, "buy", "Box office and concessions", V(14.9f, 0, 1.9f), 0);
            yield return null;
            Station(Group("Projector booth", V(14.9f, 0, 4.0f)), "work", "Behind the counter", V(14.9f, 0, 3.9f), 180);
            yield return null;
            Stander("concessions", "Casual2_Female", seed + 4, V(14.4f, 0, 3.8f), 180, PocketPet.Gesture.Kind.Pour, P(14.4f, 1.05f, 3.0f));
            yield return null;
            Put(new[] { "menuBoard" }, V(14.9f, 2.4f, 4.4f), 180, V(2.6f, 0.9f, 0.06f), false);
            yield return null;
            // Lit posters along the left wall.
            string[] posters = { "#B3261E", "#2D6CDF", "#E8829B", "#1E5A3A", "#F2B705" };
            for (int i = 0; i < posters.Length; i++)
            {
                yield return null;
                float z = 1.6f + i * 1.9f;
                if (z > 10.5f) break;
                Shapes.Box(root, P(0.05f, 1.75f, z), V(0.05f, 1.5f, 1.0f), gold, "Poster frame");
                Shapes.Box(root, P(0.085f, 1.75f, z), V(0.02f, 1.36f, 0.86f), Shapes.Glow(Shapes.Hex(posters[i]) * 0.9f), "Poster");
                Shapes.Box(root, P(0.09f, 1.35f, z), V(0.01f, 0.3f, 0.7f), Shapes.Mat(Shapes.Hex("#F4EFE4"), 0.2f), "Poster title");
            }
            yield return null;
            // A low wall and a rope line between the lobby and the seats.
            Shapes.Box(root, P(9.0f, 0.5f, 4.9f), V(7.0f, 1.0f, 0.15f), Shapes.Mat(Shapes.Hex("#2A1A1C"), 0.4f), "Low wall");
            Shapes.Box(root, P(9.0f, 1.02f, 4.9f), V(7.1f, 0.05f, 0.22f), gold, "Low wall cap");
            BlockRect(5.5f, 4.8f, 12.5f, 5.0f);
            yield return null;
            Put(new[] { "ropeLine" }, V(14.0f, 0, 5.0f), 0, V(2.4f, 1.0f, 0.3f), false);
            yield return null;
            Stander("usher", "Suit_Male", seed + 5, V(13.0f, 0, 5.6f), 200, PocketPet.Gesture.Kind.Attention);
            yield return null;
            BizBoss("OldClassy_Female", V(3.0f, 0, 3.0f), 60, PocketPet.Gesture.Kind.Clipboard);
            yield return null;
            // The owner's desk sits in the lobby here: the back right corner is the screen.
            var g = Group("CEO desk", V(2.6f, 0, 9.4f));
            Put(new[] { "desk" }, V(2.6f, 0, 9.4f), 0, V(1.6f, 0.8f, 0.85f));
            yield return null;
            Put(new[] { "chairDesk" }, V(2.6f, 0, 10.3f), 180, V(0.6f, 1.0f, 0.6f), false);
            yield return null;
            Put(new[] { "laptop" }, V(2.6f, 0.78f, 9.35f), 0, V(0.4f, 0.25f, 0.3f), false);
            yield return null;
            Put(new[] { "lampSquareTable" }, V(3.2f, 0.78f, 9.3f), 0, V(0.3f, 0.5f, 0.3f), false);
            yield return null;
            Station(g, "ceo", "Your desk", V(2.6f, 0, 8.5f), 0);
        }
    }
}
