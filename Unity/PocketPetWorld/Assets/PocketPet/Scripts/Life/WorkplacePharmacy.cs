using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Willow Pharmacy on Main Street: store aisles up front, the pickup counter, the
    /// dispensing bench at the back, a consult booth, and a back door marked Staff Only.
    public partial class Workplace
    {
        IEnumerator PharmacySteps()
        {
            Shell("tile", "#F4F7F6", "#DDE6E3", "#F1F6F3", "#1F6E4A", "Willow Pharmacy", "#2FA36B", 0.25f);

            yield return null;
            // Store aisles up front, stocked with little boxes and bottles.
            Look.Ground(root, new Rect(O.x + 3.5f, O.z + 0.3f, 8.2f, 5.2f), 0.004f, Look.Tile("#EDF1EC", "#C9DAD0", 0.5f), "Aisle floor");
            yield return null;
            foreach (var z in new[] { 2.4f, 4.6f })
                foreach (var x in new[] { 5.2f, 7.4f, 9.6f })
                {
                yield return null;
                    Put(new[] { "gondola" }, V(x, 0, z), 0, V(2.0f, 1.6f, 0.6f), false);
                    Block(V(x, 0, z), 0, V(2.0f, 1, 0.5f));
                }
            yield return null;
            var aisle = Group("Aisle", V(7.4f, 0, 2.4f)); var aisleBox = aisle.AddComponent<BoxCollider>(); aisleBox.center = V(0, 0.8f, 0); aisleBox.size = V(6.4f, 1.6f, 0.7f);
            var stock = Station(aisle, "stock", "Store shelves", V(7.4f, 0, 3.5f), 180);
            Person("shopper", "Shopper", "Casual2_Female", 3, 2, 3, 6, V(9.0f, 0, 3.5f), 160, false);

            yield return null;
            // The pickup counter on the right with a customer waiting.
            foreach (var x in new[] { 13.6f, 14.6f, 15.6f, 16.6f }) Put(new[] { "kitchenBar", "kitchenCabinet" }, V(x, 0, 6.2f), 0, V(1.0f, 1.05f, 0.7f));
            yield return null;
            Put(new[] { "computerScreen" }, V(14.2f, 1.05f, 6.25f), 180, V(0.5f, 0.4f, 0.15f), false);
            yield return null;
            Put(new[] { "paperBags" }, V(15.9f, 1.05f, 6.25f), 180, V(0.8f, 0.28f, 0.24f), false);
            yield return null;
            Town.Sign(P(15.1f, 2.5f, 6.6f), 180, "PICKUP", "#2FA36B", 1.6f, 0.36f, root);
            yield return null;
            var counter = Group("Counter", V(15.1f, 0, 6.2f));
            var tCounter = Station(counter, "counter", "Pickup counter", V(15.1f, 0, 7.3f), 180);
            Person("customer", "Customer", "Casual_Male", 1, 4, 7, 2, V(15.1f, 0, 5.0f), 0, false);

            yield return null;
            // The dispensing bench along the back, with shelves of bottles.
            foreach (var x in new[] { 12.6f, 13.6f, 14.6f, 15.6f, 16.6f }) Put(new[] { "kitchenCabinet" }, V(x, 0, 11.5f), 180, V(1.0f, 0.9f, 0.8f));
            yield return null;
            Put(new[] { "pillShelf" }, V(14.6f, 1.35f, 11.98f), 180, V(5.0f, 1.2f, 0.26f), false);
            yield return null;
            var tray = Group("Counting tray", V(14.0f, 0, 11.5f));
            Put(new[] { "pillTray" }, V(14.0f, 0.9f, 11.35f), 180, V(0.42f, 0.05f, 0.28f), false); Put(new[] { "computerScreen" }, V(15.9f, 0.9f, 11.5f), 180, V(0.5f, 0.42f, 0.18f), false); Put(new[] { "labKit" }, V(12.8f, 0.9f, 11.5f), 180, V(1.1f, 0.4f, 0.4f), false);
            yield return null;
            var trayBox = tray.AddComponent<BoxCollider>(); trayBox.center = V(0, 0.8f, 0); trayBox.size = V(2.4f, 1.6f, 0.9f);
            Station(tray, "fill", "Dispensing bench", V(14.0f, 0, 10.4f), 0);
            yield return null;
            Glass(V(12.0f, 0.6f, 8.6f), V(0.06f, 1.2f, 2.0f));
            yield return null;
            Town.Sign(P(14.6f, 2.95f, 11.9f), 180, "PHARMACY", "#2FA36B", 2.4f, 0.42f, root);

            yield return null;
            // A small consult booth.
            Put(new[] { "tableRound", "table" }, V(4.4f, 0, 8.8f), 0, V(0.9f, 0.75f, 0.9f));
            yield return null;
            Put(new[] { "chairModernCushion", "chair" }, V(4.4f, 0, 9.7f), 180, V(0.55f, 0.9f, 0.55f), false);
            yield return null;
            Put(new[] { "chairModernCushion", "chair" }, V(4.4f, 0, 7.9f), 0, V(0.55f, 0.9f, 0.55f), false);
            yield return null;
            Person("consult", "Customer", "Casual3_Female", 2, 5, 9, 3, V(4.4f, 0, 9.7f), 180, true, 0.45f);
            yield return null;
            var booth = Group("Consult booth", V(4.4f, 0, 8.8f));
            var tBooth = Station(booth, "consult", "Consult booth", V(4.4f, 0, 7.6f), 0);
            Town.Sign(P(4.4f, 2.4f, 11.9f), 180, "Ask your pharmacist", "#2FA36B", 2.4f, 0.32f, root);

            yield return null;
            // The back door on the right wall: Staff Only.
            var back = Group("Back door", V(18, 0, 9.4f));
            Town.Fit.Door(back.transform, Vector3.zero, 90, "#5A6270", false, "STAFF ONLY", "#C8322B");
            yield return null;
            Put(new[] { "cardboardBoxClosed" }, V(17.5f, 0, 10.4f), 270, V(0.6f, 0.5f, 0.5f)); Put(new[] { "cardboardBoxClosed" }, V(17.55f, 0.5f, 10.4f), 280, V(0.45f, 0.35f, 0.4f), false);
            yield return null;
            Station(back, "backdoor", "Back door", V(16.9f, 0, 9.4f), 90);

            yield return null;
            Boss = MakeThing(Person("boss", "Mr. Okafor", "Suit_Male", 5, 0, 1, 0, V(12.8f, 0, 9.3f), 200, false).gameObject, "boss", "Mr. Okafor", V(12.8f, 0, 8.2f), 0);
            yield return null;
            Mate("bea", "Bea", "Casual2_Female", 2, 6, 5, 2, V(16.2f, 0, 10.6f), 180, V(16.2f, 0, 9.6f), 0);
        }
    }
}
