using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The far north: the night train between Norrhamn Centralen and Kiruvik, and the
    /// northern lights that come out over the snow at night.
    public partial class Life
    {
        const float NorthSnow = 90;      // light, dry flakes up north
        const int TrainFare = 90;
        const float TrainHours = 11;
        bool onTrain;

        void WireTrains(Abroad.Land land, Func<string, string, Vector3, Vector3, float, Vector3, Thing> make)
        {
            if (land.Id == "norrland")
            {
                var st = make("nighttrain-n", "Kiruvik station", Norrland.Station + new Vector3(0, 0, -6), Norrland.Station, 180, new Vector3(6, 2.8f, 0.8f));
                st.Add(new Act { Name = "Night train to Norrhamn · $" + TrainFare, Minutes = 0, Cost = TrainFare, Line = "One sleeper south, please.", Blocked = s => onTrain ? "You're already on the train" : null, OnDone = l => l.StartCoroutine(l.TrainTo("sweden")) });
            }
            else if (land.Id == "sweden")
            {
                var at = land.W(100, 0, 261.2f);
                var st = make("nighttrain-s", "Norrhamn Centralen", land.W(100, 0, 262), at, 0, new Vector3(10, 4, 0.8f));
                st.Add(new Act { Name = "Night train north to Kiruvik · $" + TrainFare, Minutes = 0, Cost = TrainFare, Line = "A sleeper to Kiruvik, please.", Blocked = s => onTrain ? "You're already on the train" : null, OnDone = l => l.StartCoroutine(l.TrainTo("norrland")) });
            }
        }

        /// Ride the overnight sleeper: the screen goes dark while the other land is built,
        /// you wake up 11 hours later at the other end.
        IEnumerator TrainTo(string id)
        {
            var land = LandOf(id);
            if (land == null || onTrain) yield break;
            onTrain = true;
            Hud.CloseModal();
            yield return Curtain(1, 0.6f);
            if (InCar) ExitCar();
            if (renting) ReturnRental();
            var from = Abroad.Here;
            Stack<IEnumerator> stack = new Stack<IEnumerator>(); stack.Push(BuildLand(land, null));
            while (stack.Count > 0)
            {
                var top = stack.Peek();
                if (!top.MoveNext()) { stack.Pop(); continue; }
                if (top.Current is IEnumerator inner) stack.Push(inner);
            }
            if (from != null && from != land && from.Root != null) from.Root.gameObject.SetActive(false);
            Abroad.Here = land; Save.abroad = id; vaultReturn = null;
            land.Root.gameObject.SetActive(true);
            AddMinutes(TrainHours * 60);
            You.ResetAll(); You.Grid = null;
            You.Place(land.Arrive, land.ArriveYaw);
            Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; Rig.FollowTarget = You.transform; Rig.Focus = land.Arrive; Rig.Snap();
            Abroad.Stream(land.Arrive, true);
            Save.Write();
            yield return new WaitForSeconds(0.4f);
            yield return Curtain(0, 0.8f);
            onTrain = false;
            Toast(id == "norrland"
                ? "Good morning, Kiruvik! Snow on the fells, -18 out. Look up at night for the northern lights."
                : "Back in Norrhamn after a night on the sleeper. Flights home leave from Norrhamn Airport.");
        }

        /// Every frame: the northern lights fade in after dark and out before dawn.
        void NorrlandTick()
        {
            var sky = Norrland.Sky;
            if (sky == null) return;
            bool here = Abroad.Here != null && Abroad.Here.Id == "norrland";
            float h = Save.minute / 60f;
            // Fully out 20:00-04:00, fading over an hour either side.
            float night = h >= 12 ? Mathf.InverseLerp(18.5f, 20f, h) : 1 - Mathf.InverseLerp(4f, 5.5f, h);
            float target = here ? Mathf.Clamp01(night) * (0.75f + 0.25f * Mathf.Sin(Save.day * 1.7f)) : 0;
            sky.Strength = Mathf.MoveTowards(sky.Strength, target, Time.deltaTime * 0.25f);
        }
    }
}
