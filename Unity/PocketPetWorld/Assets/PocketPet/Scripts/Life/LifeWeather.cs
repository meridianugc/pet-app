using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Weather over the town and what each place sounds like.
    public partial class Life
    {
        Ambience ambience;
        float brollyClock;
        bool brolliesUp;

        void SetUpWeather()
        {
            ambience = Ambience.Build(transform);
            Weather.Thunder = far => { if (ambience != null) ambience.Thunder(far); };
            FarAway.Clear();
            FarAway.Add(Home.transform, 330, Home.Center);
            foreach (var c in capys) if (c != null) FarAway.Add(c.transform, 170);
            if (Traffic != null) foreach (var (t, far) in Traffic.Everyone()) FarAway.Add(t, far);
        }

        void WeatherTick(float hour, bool room)
        {
            Season.Still = Shooting;
            var cam = Rig.Cam.transform.position;
            bool snow = Mtn.Snowy(cam) && Abroad.Here == null || Abroad.Here != null && Abroad.Here.Id == "norrland";
            Weather.Tick(Rig.Cam, You.transform.position.y, Save.day, hour, !snow, !room && !Indoors(cam), Shooting);
            SeasonTick(hour, room, cam, snow);
            FarAway.Tick(cam, Mathf.Clamp(58f / Mathf.Max(Rig.Cam.fieldOfView, 2), 1, 9));
            if (Weather.Flash > 0 && !room && Lighting.Sun != null)
            {
                Lighting.Sun.color = Color.Lerp(Lighting.Sun.color, new Color(0.80f, 0.87f, 1), Weather.Flash);
                Lighting.Sun.intensity += Weather.Flash * 2.6f;
                RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, new Color(0.85f, 0.9f, 1), Weather.Flash * 0.7f);
            }

            // People out walking put their umbrellas up, a few just get wet.
            brollyClock -= Time.deltaTime;
            if (brollyClock <= 0)
            {
                brollyClock = 0.7f; bool wet = Weather.Rain > 0.12f; int i = 0;
                if ((wet || brolliesUp) && Traffic != null) foreach (var a in Traffic.People) { i++; if (a != null && (i * 7) % 10 < 7) Umbrella.Carry(a, wet && !a.Limp, i); }
                brolliesUp = wet;
            }
            PlaceSounds(Season.Sun(hour), room);
        }

        /// Under a tunnel's roof there's no rain either.
        bool Indoors(Vector3 cam) => Town != null && (cam.y < 7 && (Town.TunnelBox.Contains(new Vector2(cam.x, cam.z)) || CargoTunnel.Under(cam) || Basement.Under(cam)) || Vessel.Under(cam) || Mtn.InTube(cam) || (cam.z < -5000 ? Abroad.TunnelAt(cam) != null : cam.y < 6 && WestDive.InTube(cam.x, cam.z, out float side) && Mathf.Abs(side) < Town.WestTubeHalf));

        void PlaceSounds(float hour, bool room)
        {
            if (ambience == null) return;
            var p = You.transform.position; float x = p.x, z = p.z;
            float day = Mathf.Clamp01(Mathf.InverseLerp(5.2f, 7f, hour) * Mathf.InverseLerp(20.6f, 19f, hour)), night = Mathf.Clamp01(Mathf.InverseLerp(19.4f, 21f, hour) + Mathf.InverseLerp(6f, 4.8f, hour));
            float dawn = 1 + 0.6f * Mathf.Clamp01(1 - Mathf.Abs(hour - 7.2f) / 2);         // birds sing hardest early
            float rush = Mathf.Lerp(0.35f, 1, Mathf.Clamp01(Mathf.InverseLerp(5, 8, hour) * Mathf.InverseLerp(24.5f, 20, hour)));
            float rain = Weather.Rain, dry = 1 - Mathf.Clamp01(rain * 1.6f);
            float city = 0, sea = 0, dock = 0, hood = 0, woods = 0, field = 0;
            float Near(float a, float far) => Mathf.Clamp01(1 - a / far);

            if (Abroad.Here != null)
            {
                string id = Abroad.Here.Id;
                if (id == "norrland") { woods = 1; day *= 0.4f; night = 0; }
                else if (id == "west") { var q = West.S(x, z); float surf = q.y - West.SeaEdge - West.C(q.x); sea = surf < 0 ? 1 : Near(surf, 230); city = West.InLA(q.x, q.y) ? 1 : 0.55f * Near(Mathf.Max(0, -760 - q.x), 200); hood = 0.35f; }
                else { city = 0.6f; hood = 0.5f; }
            }
            else if (Mtn.Snowy(p)) { woods = 1; night *= 0; if (Mtn.Valley.Contains(new Vector2(x, z))) woods = 0.75f; }
            else
            {
                // The ocean runs along the south edge, the river past Silver Bay's port.
                float surf = z - Town.SandEdge; sea = surf < 0 ? 1 : Near(surf, 130);
                if (x >= Town.HarborWest && x < Town.RiverW && z < Town.ShoreZ + 60) { dock = Near(Mathf.Max(0, z - Town.ShoreZ), 60); sea *= 0.35f; }
                bool bay = x > Town.BayW - 30, palm = z < Town.PalmN + 20 && !bay;
                if (bay) { city = 0.85f; dock = Mathf.Max(dock, Near(Mathf.Abs(x - Town.BayW), 90) * 0.8f); }
                else if (palm) { city = 0.45f; hood = 0.4f; }
                else if (Town.CityArea.Contains(new Vector2(x, z)) || Town.SkyArea.Contains(new Vector2(x, z))) city = 1;
                else if (z > -40 && z < Town.LoopN && Mathf.Abs(x) < 200) { hood = 1; city = 0.08f; }
                else if (z > -130 && z <= -40 && Mathf.Abs(x) < 220) { city = 0.55f; hood = 0.4f; }
                else { field = 1; city = 0.05f; }
            }
            ambience.Set("rain", Mathf.Max(rain * 0.75f, Weather.Hail));
            ambience.Set("waves", sea * 0.6f);
            ambience.Set("harbor", dock * 0.6f);
            ambience.Set("street", city * rush * 0.65f * Mathf.Lerp(0.7f, 1, dry));
            ambience.Set("suburb", (hood * 0.5f + field * 0.3f) * 0.6f);
            float song = Season.Plain ? 1 : Season.Of == Season.Part.Winter ? 0.25f : Season.Of == Season.Part.Fall ? 0.6f : 1, bugs = Season.Plain ? 1 : Season.Of == Season.Part.Summer ? 1 : Season.Of == Season.Part.Winter ? 0 : 0.4f;
            ambience.Set("birds", hood * day * dawn * dry * 0.5f * song);
            ambience.Set("meadow", (field + city * 0.12f) * day * dawn * dry * 0.55f * song);
            ambience.Set("pines", Mathf.Max(woods * 0.6f, Mathf.InverseLerp(0.42f, 1, Weather.Gust)));     // a hard wind in the trees
            ambience.Set("crickets", (hood * 0.8f + field) * night * dry * (1 - sea) * 0.45f * bugs);
            float up = Rig.Mode == CameraRig.View.Overview ? Mathf.Clamp01((Rig.Cam.transform.position.y - p.y - 14) / 40) : 0;   // looking down from the sky
            ambience.Tick(room ? 1 : InCar ? 0.62f : 0, (InCar ? 0.75f : 1) * (1 - 0.5f * up), Time.unscaledDeltaTime);
        }
    }
}
