using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The far north: the northern lights that come out over the snow at night.
    public partial class Life
    {
        const float NorthSnow = 90;      // light, dry flakes up north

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
