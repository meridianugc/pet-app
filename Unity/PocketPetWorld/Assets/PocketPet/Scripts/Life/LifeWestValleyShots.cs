using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The San Fernando Valley and the towns under its mountains: tour "westvalley", pictures 3500-3562; "westvalleyroads" drives it.
    public partial class Life
    {
        static void ValleySpots(System.Action<string, float, float, float, float> spot)
        {
            spot("Universe Studios", -1711.6f, West.TownY, 1920f, 270); spot("Sherman Oaks Galleria", -1711.6f, West.TownY, 1334f, 270); spot("Lake Balboa", -1995f, West.TownY, 806f, 270); spot("Van Nuys Airport", -2111f, West.TownY, 846f, 270); spot("Van Nuys City Hall", -1996.4f, West.TownY, 1466f, 270); spot("NoHo Arts District", -2060f, West.TownY, 1928.6f, 0); spot("Hollywood Burbank Airport", -2111f, West.TownY, 2180f, 270); spot("Burbank Studios", -1996.4f, West.TownY, 2310f, 270); spot("Burbank City Hall", -2111f, West.TownY, 2636f, 270); spot("Big Bo's Double Decker", -2111f, West.TownY, 2376f, 270); spot("Fountain Court", -1996.4f, West.TownY, 3026f, 270); spot("Alexandria Theatre", -2160f, West.TownY, 3099.6f, 0); spot("Sunland Park", -2540f, West.TownY, 2100f, 270); spot("Little Lands Hall", -2590f, West.TownY, 2317.4f, 0); spot("St. Luke's Church", -2590f, West.TownY, 2838.6f, 0); spot("Montrose", -2540f, West.TownY, 3160f, 270);
            spot("Hillside Bowl", -1191.6f, West.TownY, 2430, 270); spot("Farmers Market", -670.4f, West.TownY, 2262, 270); spot("Mosaic Towers", 129.6f, West.TownY, 2846, 270); spot("Big Donut", 129.6f, West.TownY, 1500, 270); spot("Chinatown", -538.4f, West.TownY, 3609, 270); spot("Olvera Street", -411.4f, West.TownY, 3726, 270); spot("Grand Central Market", -273.4f, West.TownY, 3512, 270); spot("Ravine Ballpark", -538.4f, West.TownY, 2990, 270); spot("The Chateau", -930.4f, West.TownY, 1869, 270);
        }

        static (string, float, bool, Vector3, Vector3, float)[] ValleyViews(string tour)
        {
            (string, float, bool, Vector3, Vector3, float) At(string name, float x, float z, float tx, float ty, float tz, float fov = 70, float hour = 13) => (name, hour, false, new Vector3(x, 1.7f, z), new Vector3(tx, ty, tz), fov);
            (string, float, bool, Vector3, Vector3, float) Up(string name, float x, float y, float z, float tx, float ty, float tz, float hour = 13) => (name, hour, true, new Vector3(x, West.TownY + y, z), new Vector3(tx, ty, tz), 62);
            return tour == "westlamore" ? new[]
            {
                At("3580-bowl-gate", -1178, 2430, -1215, 7, 2430, 80),
                Up("3581-bowl-stage", -1252, 9, 2430, -1222, 6, 2430),
                Up("3582-bowl-above", -1290, 34, 2392, -1225, 2, 2432),
                At("3583-bowl-night", -1232, 2424, -1222, 7, 2430, 84, 20.8f),
                At("3584-market", -664, 2238, -700, 9, 2270, 80),
                At("3585-market-aisle", -761, 2246, -762, 2, 2300, 80),
                At("3586-mosaic-towers", 102, 2840, 62, 13, 2848, 80),
                At("3587-big-donut", 136, 1484, 104, 8, 1500, 78),
                At("3588-chinatown-gate", -530, 3600, -560, 5, 3612, 78),
                At("3589-chinatown-plaza", -560, 3604, -610, 4, 3616, 80),
                At("3590-chinatown-night", -560, 3604, -610, 4, 3616, 80, 20.6f),
                At("3591-olvera", -486, 3676, -490, 3, 3710, 80),
                At("3592-olvera-plaza", -418, 3712, -445, 4, 3728, 80),
                At("3593-angels-flight", -264, 3462, -310, 9, 3466, 78),
                At("3594-central-market", -272, 3512, -310, 3, 3514, 84),
                At("3595-market-night", -262, 3500, -300, 5, 3514, 84, 20.6f),
                Up("3596-ballpark-above", -536, 42, 3046, -605, 2, 2970),
                Up("3597-ballpark-plate", -606, 2, 2972, -560, 6, 3020),
                At("3598-chateau", -930, 1850, -985, 16, 1868, 82),
                Up("3599-strip-above", -880, 60, 1800, -1000, 10, 1880)
            } : new[]
            {
                Up("3500-valley-from-the-pass", -1560, 150, 1000, -2000, 10, 1500),
                Up("3501-valley-whole", -1700, 520, 560, -2250, 0, 2200),
                Up("3502-burbank-above", -1840, 120, 2060, -2150, 5, 2380),
                Up("3503-glendale-above", -1830, 120, 3480, -2150, 20, 3020),
                Up("3504-foothill-above", -2470, 120, 1700, -2640, 10, 2300),
                Up("3505-hills-and-sign-back", -2200, 90, 2000, -1640, 120, 2350),
                At("3510-ventura-blvd", -1714, 1300, -1722, 8f, 1420, 70, 13f),
                At("3511-ventura-night", -1714, 1700, -1722, 6f, 1800, 70, 20.6f),
                At("3512-galleria", -1712, 1290, -1770, 8f, 1345, 78, 13f),
                At("3513-lake-balboa", -2020, 740, -2070, 2f, 800, 74, 13f),
                At("3514-tea-garden", -2020, 880, -2070, 3f, 860, 74, 13f),
                At("3515-airfield", -2136, 760, -2190, 4f, 800, 76, 13f),
                At("3516-van-nuys-blvd", -2030, 1406, -2160, 6f, 1404, 70, 13f),
                At("3517-valley-city-hall", -2012, 1465, -2070, 26f, 1465, 80, 13f),
                At("3518-brewery", -2126, 1335, -2180, 8f, 1335, 78, 13f),
                At("3519-drive-in-night", -2150, 1600, -2200, 8f, 1590, 74, 20.8f),
                At("3520-universe-gate", -1708, 1920, -1770, 7f, 1920, 80, 13f),
                At("3521-universe-globe", -1730, 1908, -1752, 5f, 1922, 78, 13f),
                At("3522-universe-castle", -1774, 1960, -1830, 24f, 1995, 78, 13f),
                At("3523-universe-night", -1728, 1928, -1760, 6f, 1918, 80, 20.6f),
                At("3524-noho-playhouse", -2094, 1914, -2086, 8f, 1960, 78, 13f),
                At("3525-noho-metro", -2030, 1922, -2022, 3f, 1945, 76, 13f),
                At("3530-burbank-airport", -2114, 2150, -2136, 6f, 2195, 80, 13f),
                At("3531-airport-apron", -2196, 2150, -2180, 4f, 2112, 76, 13f),
                At("3532-studio-gate", -1996, 2310, -2020, 6f, 2310, 80, 13f),
                At("3533-studio-lot", -2046, 2290, -2070, 10f, 2380, 76, 13f),
                At("3534-new-york-street", -2070, 2283, -2095, 5f, 2300, 78, 13f),
                At("3535-burbank-hall", -2126, 2635, -2200, 14f, 2635, 76, 13f),
                At("3536-big-bos", -2112, 2362, -2160, 9f, 2380, 78, 13f),
                At("3537-big-bos-night", -2112, 2362, -2160, 9f, 2380, 78, 20.6f),
                At("3538-magnolia-park", -2114, 2500, -2122, 5f, 2600, 70, 13f),
                At("3540-brand-blvd", -1900, 3084, -2060, 10f, 3094, 70, 13f),
                At("3541-fountain-court", -2030, 3000, -2064, 4f, 3025, 78, 13f),
                At("3542-alexandria-night", -2150, 3084, -2170, 16f, 3118, 84, 20.6f),
                At("3543-alexandria", -2150, 3084, -2170, 14f, 3118, 84, 13f),
                At("3544-glendale-towers", -2114, 2980, -2200, 40f, 3060, 80, 13f),
                At("3550-foothill-blvd", -2659, 1700, -2667, 6f, 1850, 70, 13f),
                At("3551-sunland-park", -2560, 2060, -2600, 3f, 2110, 76, 13f),
                At("3552-stone-hall", -2596, 2318, -2602, 7f, 2350, 78, 13f),
                At("3553-commerce-ave", -2560, 2304, -2650, 5f, 2312, 70, 13f),
                At("3554-stone-church", -2590, 2838, -2602, 10f, 2880, 80, 13f),
                At("3555-montrose", -2539, 3110, -2547, 5f, 3240, 70, 13f),
                At("3556-la-crescenta-homes", -2600, 2706, -2660, 4f, 2700, 70, 13f),
                At("3557-foothill-mountains", -2540, 2440, -2700, 50f, 2440, 70, 13f),
                At("3558-sepulveda", -1900, 1134, -2100, 8f, 1144, 70, 13f),
                At("3559-valley-homes", -2060, 1700, -2060, 3f, 1760, 70, 13f),
                Up("3560-405-over-101", -1870, 34, 1050, -1936, 14, 1100),
                Up("3561-101-burbank", -1930, 14, 2200, -1936, 8, 2330),
                Up("3562-valley-night", -1700, 160, 1500, -2100, 0, 1900, 20.8f)
            };
        }
    }
}
