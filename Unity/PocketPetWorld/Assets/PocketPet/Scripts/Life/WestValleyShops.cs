using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    public partial class Town
    {
        /// The Valley's own shops, each town's by itself: the boulevard, Van Nuys, NoHo, Burbank, Glendale, Foothill, Montrose.
        static readonly MainShop[] VaShops =
        {
            new MainShop { Name = "Boulevard Roasters", Color = "#2F4A3C", Kind = "bakery", Frame = "#F1EADC", Awning = "#4C8B3B" },
            new MainShop { Name = "Sushi Row", Color = "#1F2226", Kind = "diner", Frame = "#C9A66B", Awning = "#A8281E" },
            new MainShop { Name = "Encino Eyes", Color = "#2B3A4A", Kind = "clinic", Frame = "#DDE5E8" },
            new MainShop { Name = "Valley Vintage Guitars", Color = "#8E3B1F", Kind = "tech", Frame = "#2D201A", Awning = "#E0702B" },
            new MainShop { Name = "Laurel Canyon Records", Color = "#5A3A7A", Kind = "books", Frame = "#26282B", Awning = "#8573A8" },
            new MainShop { Name = "Sherman Oaks Shoes", Color = "#A8763C", Kind = "clothes", Frame = "#F4ECD8", Awning = "#C9A45C" },
            new MainShop { Name = "Ventura Blowouts", Color = "#C2567E", Kind = "salon", Frame = "#F7F1E6", Awning = "#E39AB4" },
            new MainShop { Name = "Van Nuys Auto Parts", Color = "#B5382E", Kind = "parts", Frame = "#26282B", Awning = "#C8452F" },
            new MainShop { Name = "Panaderia La Luna", Color = "#E0702B", Kind = "bakery", Frame = "#F6E7B8", Awning = "#C2567E" },
            new MainShop { Name = "Cruise Night Diner", Color = "#22586B", Kind = "diner", Frame = "#DADDE0", Awning = "#C8322E" },
            new MainShop { Name = "Lavanderia Rapida", Color = "#2D6CDF", Kind = "laundry", Frame = "#E9ECEE", Awning = "#4FB3BF" },
            new MainShop { Name = "Farmacia del Valle", Color = "#2F7A4B", Kind = "pharmacy", Frame = "#F4F0E4", Awning = "#3E7A55" },
            new MainShop { Name = "Tire & Rim Kingdom", Color = "#1F2226", Kind = "parts", Frame = "#E3AE1E", Awning = "#1F2226" },
            new MainShop { Name = "Quinceanera Palace", Color = "#C2567E", Kind = "clothes", Frame = "#FBF6E8", Awning = "#E88AA0" },
            new MainShop { Name = "Iliad Street Books", Color = "#5A3A2E", Kind = "books", Frame = "#2D201A", Awning = "#8E5A3A" },
            new MainShop { Name = "The Black Box Cafe", Color = "#1B1B22", Kind = "bakery", Frame = "#C9A66B", Awning = "#5A4E48" },
            new MainShop { Name = "Lankershim Ink", Color = "#7A2E22", Kind = "tattoo", Frame = "#101114" },
            new MainShop { Name = "Tap Shoe Dancewear", Color = "#A8281E", Kind = "clothes", Frame = "#F4EFE2", Awning = "#D9577F" },
            new MainShop { Name = "NoHo Noodle Bar", Color = "#C8452F", Kind = "diner", Frame = "#26282B", Awning = "#C8322E" },
            new MainShop { Name = "Audition Headshots", Color = "#3B3E42", Kind = "tech", Frame = "#E4E1DA", Awning = "#5C6369" },
            new MainShop { Name = "Magnolia Costume Hire", Color = "#8E4F9A", Kind = "clothes", Frame = "#F3ECE4", Awning = "#8573A8" },
            new MainShop { Name = "Magnolia Park Vintage", Color = "#2F7F86", Kind = "clothes", Frame = "#F1EADC", Awning = "#4FB3BF" },
            new MainShop { Name = "Porto Real Bakery", Color = "#B5532A", Kind = "bakery", Frame = "#F6EBD6", Awning = "#D9A552" },
            new MainShop { Name = "Golden Age Comics", Color = "#C9A227", Kind = "books", Frame = "#22304A", Awning = "#C8322E" },
            new MainShop { Name = "Tiki Kai", Color = "#4F6E3C", Kind = "diner", Frame = "#6B4A2E", Awning = "#A8763C" },
            new MainShop { Name = "Halloween All Year", Color = "#E0702B", Kind = "toys", Frame = "#1F2226", Awning = "#5A3A7A" },
            new MainShop { Name = "Backlot Barbers", Color = "#22304A", Kind = "salon", Frame = "#EDE9E0", Awning = "#A33232" },
            new MainShop { Name = "Airport Donuts", Color = "#D9577F", Kind = "bakery", Frame = "#FBF6E8", Awning = "#E39AB4" },
            new MainShop { Name = "Ararat Bakery", Color = "#8E3B1F", Kind = "bakery", Frame = "#F4EFE2", Awning = "#C9A45C" },
            new MainShop { Name = "Brand Blvd Jewelers", Color = "#1E2A50", Kind = "clothes", Frame = "#D9B24A", Awning = "#22304A" },
            new MainShop { Name = "Kebab House on Brand", Color = "#A8281E", Kind = "diner", Frame = "#F6E7B8", Awning = "#A8281E" },
            new MainShop { Name = "Glendale Toy Works", Color = "#C8452F", Kind = "toys", Frame = "#F6E7B8", Awning = "#2D6CDF" },
            new MainShop { Name = "Verdugo Phones", Color = "#2B3A4A", Kind = "tech", Frame = "#E9ECEE", Awning = "#4FB3BF" },
            new MainShop { Name = "Galleria Flowers", Color = "#4C8B3B", Kind = "flowers", Frame = "#F7F1E6", Awning = "#7FB35A" },
            new MainShop { Name = "Foothill Feed & Tack", Color = "#7A4F2C", Kind = "parts", Frame = "#4A2F1C", Awning = "#A8764A" },
            new MainShop { Name = "Sunland Saddle Co.", Color = "#8E5A3A", Kind = "clothes", Frame = "#4A2F1C", Awning = "#A8764A" },
            new MainShop { Name = "Tujunga Tavern", Color = "#5B3A22", Kind = "diner", Frame = "#2A1E16", Awning = "#7A2E22" },
            new MainShop { Name = "Commerce Avenue Coffee", Color = "#4F6E58", Kind = "bakery", Frame = "#F1EADC", Awning = "#6F8F86" },
            new MainShop { Name = "Big Tujunga Bikes", Color = "#E0762B", Kind = "parts", Frame = "#26282B", Awning = "#E0762B" },
            new MainShop { Name = "Mercado San Fernando", Color = "#2F7A4B", Kind = "deli", Frame = "#F6E7B8", Awning = "#C8452F" },
            new MainShop { Name = "Tacos El Cerrito", Color = "#C9A227", Kind = "diner", Frame = "#F4ECD8", Awning = "#2F7A4B" },
            new MainShop { Name = "Honolulu Avenue Books", Color = "#33586B", Kind = "books", Frame = "#F1EADC", Awning = "#4F6472" },
            new MainShop { Name = "Montrose Sweet Shop", Color = "#D9577F", Kind = "toys", Frame = "#FBF6E8", Awning = "#E39AB4" },
            new MainShop { Name = "Oak & Ember", Color = "#2F4A3C", Kind = "diner", Frame = "#C9A66B", Awning = "#2F4A3C" },
            new MainShop { Name = "Rocket Ship Hobbies", Color = "#2D6CDF", Kind = "toys", Frame = "#E9ECEE", Awning = "#C8322E" },
            new MainShop { Name = "Crescenta Drug", Color = "#2F7A4B", Kind = "pharmacy", Frame = "#F4F0E4", Awning = "#3E7A55" },
            new MainShop { Name = "Verdugo Wool", Color = "#5B4A72", Kind = "clothes", Frame = "#F3ECE4", Awning = "#8573A8" },
            new MainShop { Name = "Blackbird Bakery", Color = "#22272E", Kind = "bakery", Frame = "#F1EADC", Awning = "#C97F4E" },
            new MainShop { Name = "Panaderia Mariachi", Color = "#D9577F", Kind = "bakery", Frame = "#F6E7B8", Awning = "#E0702B" },
            new MainShop { Name = "Birrieria Don Beto", Color = "#A8281E", Kind = "diner", Frame = "#F6E7B8", Awning = "#2F7A4B" },
            new MainShop { Name = "Trajes El Charro", Color = "#1F2226", Kind = "clothes", Frame = "#D9B24A", Awning = "#1F2226" },
            new MainShop { Name = "Guitarras de la Plaza", Color = "#8E5A3A", Kind = "tech", Frame = "#F4ECD8", Awning = "#C9A227" },
            new MainShop { Name = "Mariscos Boyle", Color = "#2F7F86", Kind = "diner", Frame = "#F4F1E8", Awning = "#4FB3BF" },
            new MainShop { Name = "Botanica La Rosa", Color = "#8E4F9A", Kind = "flowers", Frame = "#F7F1E6", Awning = "#E88AA0" },
            new MainShop { Name = "Whittier Lowrider Supply", Color = "#5A3A7A", Kind = "parts", Frame = "#D9B24A", Awning = "#5A3A7A" },
            new MainShop { Name = "Eastside Records", Color = "#22586B", Kind = "books", Frame = "#F1EADC", Awning = "#E0702B" },
        };
        static readonly int[] BoylePick = { 9048, 9049, 9050, 9051, 9052, 9053, 9054, 9055 }, VenturaPick = { 9000, 9001, 9002, 9003, 9004, 9005, 9006 }, VanNuysPick = { 9007, 9008, 9009, 9010, 9011, 9012, 9013 }, NohoPick = { 9014, 9015, 9016, 9017, 9018, 9019, 9020 }, BurbankPick = { 9021, 9022, 9023, 9024, 9025, 9026, 9027 }, GlendalePick = { 9028, 9029, 9030, 9031, 9032, 9033 }, FoothillPick = { 9034, 9035, 9036, 9037, 9038, 9039, 9040 }, MontrosePick = { 9041, 9042, 9043, 9044, 9045, 9046, 9047 };

        static int[] VaPick(Vector2 at) => at.x < -2400 ? at.y > 3000 ? MontrosePick : FoothillPick : at.y > West.GlendaleZ ? GlendalePick : at.y > West.BurbankZ ? BurbankPick : at.x > -1936 ? VenturaPick : at.y > 1650 ? NohoPick : VanNuysPick;
        static bool InTheValley(Vector2 at) => at.x < -1650 && at.x > West.DzFrom && at.y > 600 && at.y < 3560;
    }
}
