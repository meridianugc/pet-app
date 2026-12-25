using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Side hustles > Hit jobs: take a sniper contract from Vic, then get up high
    /// (a rooftop nest or any office tower window) and find the target on the street.
    public partial class Life
    {
        bool hitQueued;

        void HitJobsPage(RectTransform body)
        {
            string lines = "Vic texts you a name, a photo and what they're wearing. Find them on the street from a rooftop nest or any office tower window, and take the shot.\n\n"
                + "$10,000+ dirty per hit, more for long shots, +$2,000 for a headshot. Four minutes per job. Hitting the wrong person costs you $1,000.\n\n"
                + Save.contractsDone + " jobs done" + (Save.snipeLongest > 0 ? "  ·  longest shot " + Mathf.RoundToInt(Save.snipeLongest) + " m" : "")
                + (hitQueued ? "\n\nJob waiting: get up to a window or a nest." : "");
            var buttons = new List<(string, bool, Action)>();
            string why = !Save.dealOn ? "Meet Vic first" : !HasSniper ? "Buy a rifle first" : Save.ammo[3] <= 0 ? "No rifle rounds" : contract != null ? "Finish this job first" : null;
            buttons.Add((why ?? (hitQueued ? "Job waiting" : "Take a job"), why == null && !hitQueued, () => { Hud.CloseModal(); AcceptHitJob(); }));
            if (hitQueued) buttons.Add(("Cancel the job", true, () => { hitQueued = false; Hud.CloseModal(); Toast("Vic: \"Fine. I'll find someone else.\""); }));
            string near = !Save.dealOn ? "Meet Vic first" : Save.guns.Count == 0 && Save.knives.Count == 0 ? "Get a knife or a gun first" : closeHit != null ? "On your map" : null;
            if (contract == null && !hitQueued) buttons.Add((near ?? "Up close", near == null, () => { Hud.CloseModal(); AcceptCloseHit(); }));
            HustleCard(body, 0, "Vic's contracts", "run", "#B23A30", lines, buttons);

            var spots = new List<(string, bool, Action)>();
            for (int k = 2; k <= 4; k++)
            {
                var h = Town.HighRises[k];
                if (h == null) continue;
                var hr = h;
                spots.Add(("Map: " + hr.Name, true, () => { Hud.CloseModal(); SetWaypoint(hr.Stand, hr.Name); Toast(hr.Name + " is marked on your map. Walk in, take the elevator or stairs, pick a window."); }));
            }
            HustleCard(body, 1, "Where to shoot from", "map", "#3B4A63",
                "Any window on floors 2 to 24, or the roof edge, of Aurora Financial Center, the Kestrel Building or Northgate Tower. Anyone can walk in.\n\nAlso: the Main Street rooftop, the Maple City tower and Halden Tower's roof (if you own it).", spots);

            string gear = HasSniper
                ? Arms.Guns[SniperGun].Name + "\nScope: " + (Save.scope > 0 ? Arms.Scopes[Save.scope].Name : "none") + (Save.suppressor ? "\nSuppressor on" : "") + "\n" + Save.ammo[3] + " rifle rounds"
                : "No rifle yet. Maple Outfitters sells them (Snipers), and Vic has a Mosin-Nagant with no paperwork.";
            var gearButtons = new List<(string, bool, Action)> { ("Map: Maple Outfitters", true, () => { Hud.CloseModal(); SetWaypoint(OutfittersStand, "Maple Outfitters"); }) };
            HustleCard(body, 2, "Your rifle", "lights", "#5E4B8B", gear, gearButtons);
        }

        void AcceptHitJob()
        {
            if (Sniping) { contractCool = 0; TakeContract(); return; }
            hitQueued = true;
            Sfx("ui_confirmation_002", 0.5f);
            // Point at the nearest walk-in tower.
            Town.HighRise best = null; float bd = 1e9f;
            for (int k = 2; k <= 4; k++)
            {
                var h = Town.HighRises[k];
                if (h == null) continue;
                float d = (h.Stand - You.transform.position).magnitude;
                if (d < bd) { bd = d; best = h; }
            }
            if (InTower) Toast("Vic: \"Job's yours. Pick a window and I'll send the photo.\"");
            else if (best != null) { SetWaypoint(best.Stand, best.Name); Toast("Vic: \"Job's yours. Get up high. " + best.Name + " is marked on your map. I'll send the photo when you're set up.\""); }
            else Toast("Vic: \"Job's yours. Get up on a roof and I'll send the photo.\"");
        }
    }
}
