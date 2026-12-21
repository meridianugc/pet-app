using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour of Maple International, a flight and Aurelia (shots 620-649).
    public partial class Life
    {
        IEnumerator AirShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.minute = 13 * 60;
            Save.money = Mathf.Max(Save.money, 20000);
            float farWas = Rig.Cam.farClipPlane, fogA = RenderSettings.fogStartDistance, fogB = RenderSettings.fogEndDistance;
            void Far(float far, float f0, float f1) { Rig.Cam.farClipPlane = far; RenderSettings.fogStartDistance = f0; RenderSettings.fogEndDistance = f1; }
            void Wide() => Rig.Bounds = new Rect(-30000, -30000, 60000, 60000);

            // Maple International from the air and at the curb.
            Wide();
            Far(2200, 900, 2000);
            You.Place(Town.TerminalStand + new Vector3(0, 0, -6), 0);
            Cam(new Vector3(300, 0, 900), 200, 34, 620);
            yield return snap("620-airport-aerial", 4f);
            Cam(new Vector3(300, 0, 1000), 160, 22, 260);
            yield return snap("621-runway-and-gates", 3f);
            Far(farWas, fogA, fogB);
            Cam(Town.TerminalDoor + new Vector3(0, 4, -10), 20, 14, 46);
            yield return snap("622-terminal-curb", 3f);

            // Inside: check-in, the ticket screen, security, the gates.
            EnterTerminal(airHome, airHome.Entry, 0);
            Cam(airHome.O + new Vector3(36, 0, 9), 0, 38, 30);
            yield return snap("623-check-in-hall", 3f);
            TicketMenu();
            yield return snap("624-buy-a-ticket", 1.5f);
            Hud.CloseModal();
            PickFare("italy");
            yield return snap("625-pick-a-seat", 1.2f);
            Hud.CloseModal();
            BuyTicket("italy", 1);
            CheckInNow();
            Cam(airHome.O + new Vector3(36, 0, Workplace.AirSecZ), 0, 40, 22);
            yield return snap("626-security", 2.5f);
            Save.cleared = true;
            You.Place(airHome.AirsideIn, 0);
            Cam(airHome.O + new Vector3(36, 0, 36), 0, 30, 28);
            yield return snap("627-airside-shops", 2.5f);
            You.Place(airHome.GateDoor(Save.ticketGate) + new Vector3(0, 0, -3), 0);
            Cam(airHome.GateDoor(Save.ticketGate) + new Vector3(0, 1, -2), 0, 14, 12);
            yield return snap("628-gate-and-jet", 2.5f);

            // On board, then the flight.
            Board();
            Cam(cabin.CabinIn + new Vector3(0, 0, -6), 180, 48, 9);
            yield return snap("629-cabin-aisle", 2.5f);
            StartCoroutine(Flight());
            yield return snap("630-takeoff-roll", 4.5f);
            yield return snap("631-climb-out", 5.5f);
            float wait = 0;
            while ((clouds == null || !clouds.gameObject.activeSelf) && wait < 60) { wait += Time.unscaledDeltaTime; yield return null; }
            yield return snap("632-in-flight-menu", 3.5f);
            Hud.CloseModal();
            yield return snap("633-over-the-clouds", 1.5f);
            skipFlight = true;
            var italy = Abroad.Italy;
            wait = 0;
            while (Abroad.Here != italy && wait < 240) { wait += Time.unscaledDeltaTime; yield return null; }
            yield return snap("634-landing-aurelia", 7f);
            wait = 0;
            while (flying && wait < 60) { wait += Time.unscaledDeltaTime; yield return null; }
            var w = TerminalFor("italy");
            Cam(You.transform.position + new Vector3(0, 0, -4), 0, 24, 18);
            yield return snap("635-arrived-at-the-gate", 2.5f);
            Cam(w.O + new Vector3(56, 0, Workplace.AirSecZ + 2), 180, 40, 22);
            yield return snap("636-passport-control", 2f);
            PassportDone(w, "italy");
            Cam(w.O + new Vector3(60, 0, 8), 0, 40, 20);
            yield return snap("637-baggage-claim", 2f);
            LeaveTerminal();
            Save.minute = 10 * 60;   // daylight for the tour
            Cam(italy.DoorStand + new Vector3(0, 2, 8), 180, 16, 30);
            yield return snap("638-aurelia-airport-curb", 4f);

            // Aurelia: everything switched on for the camera.
            void ShowAll() { foreach (var t in italy.Tiles.Values) t.gameObject.SetActive(true); }
            void Go(float x, float z, float yaw) { You.ResetAll(); You.Place(italy.W(x, z), yaw); ShowAll(); }
            Go(-150, 130, 180);
            Far(2600, 1200, 2500);
            Cam(italy.W(-150, 0, 150), 200, 32, 700);
            yield return snap("639-aurelia-aerial", 6f);
            Cam(italy.W(-500, 0, 300), 150, 30, 190);
            yield return snap("640-the-arena", 4f);
            Far(900, 350, 850);
            Go(-500, 280, 180);
            Cam(italy.W(-500, 2, 285), 0, 18, 46);
            yield return snap("641-inside-the-arena", 4f);
            Cam(italy.W(-500, 2, 100), 120, 20, 110);
            yield return snap("642-foro-ruins", 3f);
            Go(-150, 128, 180);
            Cam(italy.W(-150, 8, 60), 180, 16, 75);
            yield return snap("643-la-rotonda", 3f);
            Go(-50, -210, 180);
            Cam(italy.W(-50, 2, -230), 190, 16, 70);
            yield return snap("644-piazza-lunga", 3f);
            Go(-250, 412, 0);
            Cam(italy.W(-250, 3, 440), 0, 12, 40);
            yield return snap("645-fontana-dei-sogni", 3f);
            Go(-50, 498, 0);
            Cam(italy.W(-50, 6, 560), 0, 14, 90);
            yield return snap("646-the-scalinata", 3f);
            Go(650, 120, 0);
            Far(1600, 600, 1500);
            Cam(italy.W(650, 10, 300), 0, 20, 260);
            yield return snap("647-san-aurelio", 4f);
            Go(400, 196, 0);
            Cam(italy.W(400, 2, 160), 20, 22, 140);
            yield return snap("648-fiume-aureo-bridges", 3f);
            Far(farWas, fogA, fogB);
            Go(-650, -50, 90);
            Cam(italy.W(-645, 2, -50), 70, 8, 16);
            yield return snap("649-old-town-street", 3f);
            Go(180, 796, 0);
            Cam(italy.W(200, 2, 900), 10, 26, 120);
            yield return snap("650-villa-borghi", 3f);
            Go(900, -596, 180);
            Cam(italy.W(900, 2, -580), 180, 18, 90);
            yield return snap("651-stazione-centrale", 3f);

            // A spin in the rental.
            Go(-2150, -1011, 0);
            StartRental(italy);
            if (InCar)
            {
                MyCar.transform.SetPositionAndRotation(italy.W(-800, 0, -600), Quaternion.Euler(0, 90, 0));
                Rig.Snap();
                Dash.ShotGas = 0.7f; Dash.ShotSteer = 0;
                yield return snap("652-driving-in-aurelia", 3f);
                Dash.ShotGas = 0; MyCar.Stop(); Dash.ShotGas = -1;
                ExitCar();
            }
            Far(farWas, fogA, fogB);

            // Build 3: the coast, the hills and the lagoon.
            Vector3 G(float x, float y, float z) => italy.W(x, Abroad.H(italy.Origin.x + x, italy.Origin.y + z) + y, z);
            Far(2200, 700, 2000);
            Go(-2380, 520, 270);
            Cam(G(-2480, 10, 560), 250, 22, 260);
            yield return snap("653-positina-cliffs", 4f);
            Go(-2585, 640, 270);
            Cam(G(-2600, 2, 640), 270, 14, 60);
            yield return snap("654-costa-limone-beach", 3f);
            Go(2300, 915, 0);
            Cam(G(2300, 8, 1020), 20, 24, 300);
            yield return snap("655-montecielo-hill-town", 4f);
            Cam(G(1900, 4, 640), 60, 18, 160);
            yield return snap("656-val-doro-vineyards", 3f);
            Go(2498, -1100, 0);
            Cam(italy.W(2498, 6, -1045), 0, 20, 160);
            yield return snap("657-piazza-del-leone", 4f);
            Cam(italy.W(2200, 3, -540), 90, 16, 120);
            yield return snap("658-grand-canal", 3f);
            Go(2000, -560, 0);
            Cam(italy.W(2000, 2, -800), 30, 40, 700);
            yield return snap("659-laguna-aerial", 4f);
            Far(farWas, fogA, fogB);
            if (Aurelia.GondolaDock != Vector3.zero)
            {
                You.ResetAll(); You.Place(Aurelia.GondolaDock, 180); ShowAll();
                StartGondola();
                yield return snap("660-gondola-ride", 4f);
                if (boating && MyCar != null) { MyCar.Stop(); ExitCar(); }
            }

            // Build 4: life in Italia.
            void At(string id, string name, float dist)
            {
                if (!Aurelia.Doors.TryGetValue(id, out var d) || !d.Ok) return;
                You.ResetAll(); You.Place(d.Stand, d.Face); ShowAll();
                var back = d.Stand - new Vector3(Mathf.Sin(d.Face * Mathf.Deg2Rad), 0, Mathf.Cos(d.Face * Mathf.Deg2Rad)) * 2;
                Cam(back + Vector3.up * 2.2f, d.Face + 180 + 25, 14, dist);
            }
            At("trattoria", "", 14); yield return snap("661-trattoria-door", 3f);
            At("gelato", "", 12); yield return snap("662-gelateria", 3f);
            At("cantina", "", 22); yield return snap("663-cantina-winery", 3f);
            At("hotelf", "", 16); yield return snap("664-hotel-fontana", 3f);
            At("home2", "", 24); yield return snap("665-villa-limonaia", 3f);
            At("home5", "", 18); yield return snap("666-palazzo-sul-canale", 3f);
            OpenRealtyApp(4);
            yield return snap("667-realty-italia-tab", 2f);
            Hud.CloseModal();
            OpenBizAbout("trattoria");
            yield return snap("668-trattoria-for-sale", 2f);
            Hud.CloseModal();
            Go(5, -300, 0);
            Cam(italy.W(5, 2, -260), 200, 10, 30);
            yield return snap("669-locals-walking", 3f);

            // Build 5: Norrhamn.
            foreach (var t in italy.Tiles.Values) t.gameObject.SetActive(false);
            var sweden = Abroad.Sweden;
            yield return BuildLand(sweden, null);
            Abroad.Here = sweden;
            italy.Root.gameObject.SetActive(false);
            sweden.Root.gameObject.SetActive(true);
            foreach (var t in sweden.Tiles.Values) t.gameObject.SetActive(true);
            void Se(float x, float z, float yaw) { You.ResetAll(); You.Grid = null; You.Place(sweden.W(x, Norrhamn.Height(x, z), z), yaw); }
            Vector3 SW(float x, float y, float z) => sweden.W(x, Norrhamn.Height(x, z) + y, z);
            Se(-2150, -1011, 0);
            Cam(SW(-2150, 3, -1030), 200, 16, 90);
            yield return snap("680-norrhamn-airport", 4f);
            Far(2600, 1200, 2500);
            Se(0, -80, 0);
            Cam(SW(0, 0, 0), 200, 32, 900);
            yield return snap("681-norrhamn-aerial", 6f);
            Cam(SW(-20, 0, -40), 160, 28, 260);
            yield return snap("682-gamla-oya-aerial", 4f);
            Far(farWas, fogA, fogB);
            Se(-30, -100, 0);
            Cam(SW(-30, 2, -75), 20, 12, 40);
            yield return snap("683-stortorget", 3f);
            Se(-130, -150, 0);
            Cam(SW(-130, 2, -140), 0, 8, 16);
            yield return snap("684-old-town-lane", 3f);
            Se(-100, 20, 0);
            Cam(SW(-100, 6, 40), 0, 14, 90);
            yield return snap("685-slottet", 3f);
            Se(-700, 160, 180);
            Far(1600, 600, 1500);
            Cam(SW(-700, 20, 100), 200, 14, 200);
            yield return snap("686-stadshuset", 4f);
            Se(100, 244, 0);
            Cam(SW(100, 4, 280), 0, 14, 90);
            yield return snap("687-centralen", 3f);
            Se(250, 170, 0);
            Cam(SW(250, 2, 260), 0, 22, 110);
            yield return snap("688-kungsparken", 3f);
            Se(1000, -150, 0);
            Cam(SW(1160, 10, -50), 300, 20, 160);
            yield return snap("689-tivoli-lyckan", 4f);
            Cam(SW(820, 2, -50), 330, 24, 120);
            yield return snap("690-gamlegard", 3f);
            Se(-312, -424, 0);
            Cam(SW(-312, 2, -420), 20, 10, 30);
            yield return snap("691-utsikten-view", 4f);
            Cam(SW(500, 10, -910), 0, 18, 220);
            yield return snap("692-sodra-arenan", 3f);
            // Build 7: life in Sverige.
            void AtS(string id, float dist)
            {
                if (!Norrhamn.Doors.TryGetValue(id, out var d) || !d.Ok) return;
                You.ResetAll(); You.Place(d.Stand, d.Face); ShowAll();
                var back = d.Stand - new Vector3(Mathf.Sin(d.Face * Mathf.Deg2Rad), 0, Mathf.Cos(d.Face * Mathf.Deg2Rad)) * 2;
                Cam(back + Vector3.up * 2.2f, d.Face + 180 + 25, 14, dist);
            }
            AtS("fika", 14); yield return snap("702-fikabaren-kanel", 3f);
            AtS("krogen", 14); yield return snap("703-gamla-krogen", 3f);
            AtS("nordstjarna", 24); yield return snap("704-hotell-nordstjarnan", 3f);
            AtS("home2", 26); yield return snap("705-villa-djuro", 3f);
            AtS("skargard", 16); yield return snap("706-boat-rental-quay", 3f);
            StartSkBoat(true);
            yield return snap("707-motorboat", 4f);
            if (boating && MyCar != null) { MyCar.Stop(); ExitCar(); }
            OpenRealtyApp(5);
            yield return snap("708-realty-sverige-tab", 2f);
            Hud.CloseModal();
            OpenBizAbout("fika");
            yield return snap("709-fika-for-sale", 2f);
            Hud.CloseModal();
            // Build 6: lake forest, archipelago, far north.
            Se(-2690, -850, 0);
            Cam(SW(-2690, 2, -830), 20, 16, 70);
            yield return snap("693-lake-sauna", 3f);
            Far(2600, 1200, 2500);
            Se(1300, -300, 90);
            Cam(SW(2100, 2, -600), 100, 26, 700);
            yield return snap("694-archipelago", 5f);
            var lh = Norrhamn.Lighthouse;
            Cam(lh + Vector3.up * 6, 260, 14, 70);
            yield return snap("695-lighthouse", 3f);
            Far(farWas, fogA, fogB);
            foreach (var t in sweden.Tiles.Values) t.gameObject.SetActive(false);
            sweden.Root.gameObject.SetActive(false);
            var north = Abroad.Lands.Find(l => l.Id == "norrland");
            yield return BuildLand(north, null);
            Abroad.Here = north; Save.abroad = "norrland";
            north.Root.gameObject.SetActive(true);
            foreach (var t in north.Tiles.Values) t.gameObject.SetActive(true);
            void No(float x, float z, float yaw) { You.ResetAll(); You.Grid = null; You.Place(north.W(x, Norrland.Height(x, z), z), yaw); }
            Vector3 NW(float x, float y, float z) => north.W(x, Norrland.Height(x, z) + y, z);
            Save.minute = 11 * 60;
            No(600, -322, 0);
            Cam(NW(600, 3, -330), 200, 14, 60);
            yield return snap("696-kiruvik-station", 4f);
            Far(2200, 260, 1900);
            Cam(NW(600, 4, 0), 180, 26, 420);
            yield return snap("697-kiruvik-town", 4f);
            No(-200, -300, 180);
            Cam(NW(-200, 2, -320), 200, 14, 70);
            yield return snap("698-ice-hotel", 3f);
            No(1100, -150, 0);
            Cam(NW(1050, 3, -170), 60, 16, 60);
            yield return snap("699-husky-kennel", 3f);
            if (Norrland.Doors.TryGetValue("home5", out var cab) && cab.Ok)
            {
                You.ResetAll(); You.Place(cab.Stand, cab.Face);
                Cam(cab.Stand + Vector3.up * 2, cab.Face + 205, 16, 20);
                yield return snap("710-fjallstugan", 3f);
            }
            Save.minute = 23 * 60;
            if (Norrland.Sky != null) Norrland.Sky.Strength = 1;
            No(600, 0, 0);
            Cam(NW(600, 2, 0), 0, -12, 40);
            yield return snap("700-northern-lights", 5f);
            Cam(NW(-580, 2, -300), 10, -6, 30);
            yield return snap("701-aurora-over-lake", 4f);
            Far(farWas, fogA, fogB);
            foreach (var t in north.Tiles.Values) t.gameObject.SetActive(false);
            north.Root.gameObject.SetActive(false);
            foreach (var t in sweden.Tiles.Values) t.gameObject.SetActive(false);
            sweden.Root.gameObject.SetActive(false);

            // Build 8: the detail pass back home.
            Abroad.Here = null; Save.abroad = "";
            foreach (var t in italy.Tiles.Values) t.gameObject.SetActive(false);
            Save.minute = 17 * 60;
            void Home(float x, float z, float yaw) { You.ResetAll(); You.Grid = null; You.Place(new Vector3(x, 0, z), yaw); Rig.Bounds = Town.CamBounds; }
            Home(476.5f, -136, 0);
            Cam(new Vector3(476.5f, 1.6f, -128), 160, 10, 22);
            yield return snap("670-maple-city-sidewalk", 8f);
            Cam(new Vector3(530, 2, -140), 210, 24, 70);
            yield return snap("671-maple-city-street-life", 4f);
            Home(560, -62, 90);
            Cam(new Vector3(560, 2, -66), 30, 14, 34);
            yield return snap("672-shop-awnings", 4f);
            Save.minute = 21 * 60;
            Cam(new Vector3(500, 2, -150), 200, 18, 60);
            yield return snap("673-maple-city-night", 4f);
            Save.minute = 12 * 60;
        }
    }
}
