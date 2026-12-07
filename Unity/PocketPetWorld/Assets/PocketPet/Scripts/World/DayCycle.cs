using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace PocketPet
{
    public enum Weather { Clear, Cloudy, Rain, Snow, Storm }
    public enum Season { Winter, Spring, Summer, Autumn }

    /// Real time in the game: the sun follows the phone's clock, lamps come on at night,
    /// the weather matches outside (when location is allowed), trees change with the
    /// seasons, and the house decorates itself for holidays.
    public class DayCycle : MonoBehaviour
    {
        public static Weather Weather { get; private set; } = Weather.Clear;
        public static float Temperature { get; private set; } = float.NaN;
        public static Season Season { get; private set; }
        public static bool IsNight { get; private set; }
        public event Action<string> Remark;   // something the pet might say about the weather

        Camera cam;
        House house;
        ParticleSystem rain, snow;
        float clock;
        public float? HourOverride;           // used by the screenshot run
        /// Asking for location shows a system prompt, so the game says when it's a good moment.
        public Func<bool> MayAskLocation = () => true;

        public static DayCycle Build(Transform parent, Camera cam, House house)
        {
            var go = new GameObject("DayCycle");
            go.transform.SetParent(parent, false);
            var d = go.AddComponent<DayCycle>();
            d.cam = cam;
            d.house = house;
            d.Construct();
            return d;
        }

        void Construct()
        {
            var now = DateTime.Now;
            Season = now.Month == 12 || now.Month <= 2 ? Season.Winter : now.Month <= 5 ? Season.Spring : now.Month <= 8 ? Season.Summer : Season.Autumn;
            ApplySeason();
            Decorate(now);
            rain = MakeParticles("Rain", new Color(0.7f, 0.8f, 0.95f, 0.7f), 0.05f, 14f, 900, true);
            snow = MakeParticles("Snow", new Color(1f, 1f, 1f, 0.95f), 0.14f, 1.6f, 500, false);
            Apply(true);
            StartCoroutine(FetchWeather());
        }

        // ---------- Time of day ----------

        public float Now => Hour;

        float Hour
        {
            get
            {
                if (HourOverride.HasValue) return HourOverride.Value;
                var now = DateTime.Now;
                return now.Hour + now.Minute / 60f;
            }
        }

        void Update()
        {
            clock -= Time.deltaTime;
            if (clock <= 0) { clock = 2f; Apply(false); }
            if (rain.isPlaying || snow.isPlaying)
            {
                var focus = cam.transform.position + cam.transform.forward * 12f;
                rain.transform.position = snow.transform.position = new Vector3(focus.x, 14f, focus.z);
            }
        }

        static Color Lerp3(Color night, Color dawn, Color day, float sunUp, float golden)
            => Color.Lerp(Color.Lerp(night, dawn, Mathf.Clamp01(sunUp * 3)), day, Mathf.Clamp01(sunUp * 1.5f - golden * 0.5f));

        void Apply(bool snap)
        {
            float h = Hour;
            // The sun is up from about 6:30 to 19:30. sunUp is 0 at night and 1 at noon.
            float dayT = Mathf.InverseLerp(6.5f, 19.5f, h);
            float sunUp = (h > 6.5f && h < 19.5f) ? Mathf.Sin(dayT * Mathf.PI) : 0;
            float golden = Mathf.Clamp01(1 - Mathf.Abs(sunUp - 0.25f) * 4) * (sunUp > 0 ? 1 : 0);
            IsNight = sunUp <= 0.02f;
            bool grey = Weather == Weather.Cloudy || Weather == Weather.Rain || Weather == Weather.Storm || Weather == Weather.Snow;

            var sun = Lighting.Sun;
            if (sun != null)
            {
                float elevation = IsNight ? 50 : Mathf.Lerp(8, 62, sunUp);
                float azimuth = Mathf.Lerp(120, 280, dayT);
                sun.transform.rotation = Quaternion.Euler(elevation, azimuth, 0);
                var sunColor = IsNight ? Shapes.Hex("#8FA6E8") : Color.Lerp(Shapes.Hex("#FFC08A"), Shapes.Hex("#FFE9CC"), Mathf.Clamp01(sunUp * 1.6f));
                if (grey) sunColor = Color.Lerp(sunColor, Shapes.Hex("#D8DEE8"), 0.6f);
                sun.color = sunColor;
                sun.intensity = IsNight ? 0.35f : Mathf.Lerp(0.8f, 1.6f, sunUp) * (grey ? 0.55f : 1f);
                sun.shadowStrength = IsNight ? 0.4f : grey ? 0.35f : 0.75f;
            }

            var sky = Lerp3(Shapes.Hex("#1B2347"), Shapes.Hex("#F6B994"), Shapes.Hex(Themes.Current.Sky), sunUp, golden);
            if (grey) sky = Color.Lerp(sky, IsNight ? Shapes.Hex("#1E2333") : Shapes.Hex("#AEB8C4"), 0.65f);
            cam.backgroundColor = sky;
            RenderSettings.fogColor = Color.Lerp(sky, Color.white, IsNight ? 0.05f : 0.15f);
            RenderSettings.ambientSkyColor = IsNight ? Shapes.Hex("#3A4A80") : Color.Lerp(Shapes.Hex("#F0C9A8"), Shapes.Hex("#C9DDF2"), Mathf.Clamp01(sunUp * 2));
            RenderSettings.ambientEquatorColor = IsNight ? Shapes.Hex("#2E3550") : Shapes.Hex("#E9D9CC");
            RenderSettings.ambientGroundColor = IsNight ? Shapes.Hex("#1E1E2A") : Shapes.Hex("#8A7A66");
            RenderSettings.ambientIntensity = IsNight ? 0.75f : grey ? 0.9f : 1f;

            // Lamps glow brighter after dark.
            float lamp = IsNight ? 1.8f : sunUp < 0.25f ? 1.3f : 0.9f;
            foreach (var l in Lighting.Lamps) if (l != null) l.intensity = lamp;

            if (Weather == Weather.Rain || Weather == Weather.Storm) { if (!rain.isPlaying) rain.Play(); } else if (rain.isPlaying) rain.Stop();
            if (Weather == Weather.Snow) { if (!snow.isPlaying) snow.Play(); } else if (snow.isPlaying) snow.Stop();
        }

        // ---------- Weather ----------

        [Serializable] class Current { public int weather_code; public float temperature_2m; }
        [Serializable] class Reply { public Current current; }

        IEnumerator FetchWeather()
        {
            yield return new WaitForSeconds(6f);
            while (!MayAskLocation()) yield return new WaitForSeconds(3f);
            if (!Input.location.isEnabledByUser) yield break;
            Input.location.Start(5000f, 5000f);
            float wait = 15f;
            while (Input.location.status == LocationServiceStatus.Initializing && wait > 0) { wait -= 1; yield return new WaitForSeconds(1); }
            if (Input.location.status != LocationServiceStatus.Running) yield break;
            // Rounded to about 10 km: enough for the weather, and no more precise than that.
            float lat = Mathf.Round(Input.location.lastData.latitude * 10) / 10f;
            float lon = Mathf.Round(Input.location.lastData.longitude * 10) / 10f;
            Input.location.Stop();
            while (true)
            {
                string url = "https://api.open-meteo.com/v1/forecast?latitude=" + lat.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    + "&longitude=" + lon.ToString(System.Globalization.CultureInfo.InvariantCulture) + "&current=weather_code,temperature_2m";
                using (var request = UnityWebRequest.Get(url))
                {
                    request.timeout = 10;
                    yield return request.SendWebRequest();
                    if (request.result == UnityWebRequest.Result.Success)
                    {
                        try
                        {
                            var reply = JsonUtility.FromJson<Reply>(request.downloadHandler.text);
                            if (reply != null && reply.current != null) SetWeather(FromCode(reply.current.weather_code), reply.current.temperature_2m);
                        }
                        catch (Exception) { }
                    }
                }
                yield return new WaitForSeconds(20 * 60);
            }
        }

        static Weather FromCode(int code)
        {
            if (code >= 95) return Weather.Storm;
            if ((code >= 71 && code <= 77) || code == 85 || code == 86) return Weather.Snow;
            if ((code >= 51 && code <= 67) || (code >= 80 && code <= 82)) return Weather.Rain;
            if (code >= 2) return Weather.Cloudy;
            return Weather.Clear;
        }

        public void SetWeather(Weather weather, float temperature)
        {
            bool changed = weather != Weather;
            Weather = weather;
            Temperature = temperature;
            Apply(false);
            if (Weather == Weather.Snow && Themes.Current.Seasonal) { Palette.Grass.SetColor("_BaseColor", Shapes.Hex("#E8F0F2")); GrassField.SetColor(Shapes.Hex("#DCE8E4")); }
            else ApplySeason();
            if (!changed) return;
            switch (weather)
            {
                case Weather.Rain: Remark?.Invoke("It's raining! Splash time?"); break;
                case Weather.Storm: Remark?.Invoke("Thunder! Can we stay in and cuddle?"); break;
                case Weather.Snow: Remark?.Invoke("Snow!! Let's go play outside!"); break;
                case Weather.Clear: if (!float.IsNaN(temperature) && temperature > 26) Remark?.Invoke("It's so hot today!"); else if (!float.IsNaN(temperature) && temperature < 3) Remark?.Invoke("Brr, it's cold out!"); break;
            }
        }

        ParticleSystem MakeParticles(string name, Color color, float size, float speed, int rate, bool streaks)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(90, 0, 0);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = streaks ? 1.2f : 9f;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.maxParticles = rate * 3;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34, 34, 1);
            if (!streaks)
            {
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.6f;
                noise.frequency = 0.3f;
            }
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var material = Resources.Load<Material>("PocketPet/Particle");
            if (material != null) renderer.sharedMaterial = material;
            if (streaks)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 6f;
                renderer.velocityScale = 0.04f;
            }
            return ps;
        }

        // ---------- Seasons and holidays ----------

        /// Re-applies colors after the world theme changes.
        public void RefreshLook()
        {
            if (Weather == Weather.Snow && Themes.Current.Seasonal) { Shapes.SetColor(Palette.Grass, Shapes.Hex("#E8F0F2")); GrassField.SetColor(Shapes.Hex("#DCE8E4")); }
            else ApplySeason();
            Apply(true);
        }

        void ApplySeason()
        {
            var theme = Themes.Current;
            if (!theme.Seasonal)
            {
                Shapes.SetColor(Palette.Grass, Shapes.Hex(theme.Ground));
                GrassField.SetColor(Shapes.Hex(theme.Grass));
                Shapes.SetColor(Palette.Leaf, Shapes.Hex(theme.Leaf));
                return;
            }
            Color grass = Shapes.Hex("#8CCB6A"), leaf = Shapes.Hex("#5FAE5A");
            switch (Season)
            {
                case Season.Winter: grass = Shapes.Hex("#8FBF7C"); leaf = Shapes.Hex("#6E9F78"); break;
                case Season.Spring: grass = Shapes.Hex("#93D474"); leaf = Shapes.Hex("#77C46A"); break;
                case Season.Autumn: grass = Shapes.Hex("#A8BE6A"); leaf = Shapes.Hex("#E08A3C"); break;
            }
            Shapes.SetColor(Palette.Grass, grass);
            GrassField.SetColor(grass);
            Shapes.SetColor(Palette.Leaf, leaf);
        }

        void Decorate(DateTime now)
        {
            var root = new GameObject("Holiday").transform;
            root.SetParent(transform, false);
            if (now.Month == 12)
            {
                // A little tree in the living room corner and lights along the front of the house.
                var tree = new GameObject("Holiday tree").transform;
                tree.SetParent(root, false);
                tree.position = new Vector3(6.4f, 0, 0.6f);
                Shapes.Cylinder(tree, new Vector3(0, 0.12f, 0), new Vector3(0.4f, 0.12f, 0.4f), Shapes.Mat(Shapes.Hex("#C0504D")), "Pot");
                var needles = Shapes.Mat(Shapes.Hex("#2F7D4F"), 0.25f);
                for (int i = 0; i < 4; i++)
                {
                    var layer = Shapes.Ball(tree, new Vector3(0, 0.55f + i * 0.33f, 0), 1f, needles, "Needles");
                    layer.transform.localScale = new Vector3(0.95f - i * 0.2f, 0.45f, 0.95f - i * 0.2f);
                }
                Shapes.Ball(tree, new Vector3(0, 1.75f, 0), 0.16f, Shapes.Glow(Shapes.Hex("#FFE27A")), "Star");
                string[] baubles = { "#FF6B6B", "#FFD36E", "#7FA8FF", "#FF8FB1", "#FFFFFF" };
                for (int i = 0; i < 14; i++)
                {
                    float y = 0.45f + (i % 7) * 0.17f;
                    float r = 0.42f - (y - 0.45f) * 0.3f;
                    float a = i * 2.4f;
                    Shapes.Ball(tree, new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), 0.08f, Shapes.Glow(Shapes.Hex(baubles[i % baubles.Length])), "Bauble");
                }
                house.Grid.Block(new Vector2Int(6, 0));
                for (float x = -0.1f; x <= 12.1f; x += 0.5f)
                    Shapes.Ball(root, new Vector3(x, 2.55f, -0.12f), 0.09f, Shapes.Glow(Shapes.Hex(baubles[Mathf.RoundToInt(x * 2) % 4])), "Light");
                // Wreath on the front door.
                var wreath = Shapes.Cylinder(root, new Vector3(3.5f, 1.6f, -0.12f), new Vector3(0.45f, 0.03f, 0.45f), needles, "Wreath");
                wreath.transform.rotation = Quaternion.Euler(90, 0, 0);
                Shapes.Ball(root, new Vector3(3.5f, 1.38f, -0.15f), 0.1f, Shapes.Mat(Shapes.Hex("#E04848")), "Bow");
            }
            else if (now.Month == 10)
            {
                foreach (var p in new[] { new Vector3(2.6f, 0, -0.7f), new Vector3(4.4f, 0, -0.7f), new Vector3(4.8f, 0, -1.2f) })
                {
                    var pumpkin = Shapes.Ball(root, p + Vector3.up * 0.18f, 0.4f, Shapes.Mat(Shapes.Hex("#F08A24"), 0.4f), "Pumpkin");
                    pumpkin.transform.localScale = new Vector3(0.45f, 0.34f, 0.45f);
                    Shapes.Cylinder(root, p + Vector3.up * 0.38f, new Vector3(0.05f, 0.05f, 0.05f), Shapes.Mat(Shapes.Hex("#5C7A3A")), "Stem");
                }
            }
            else if (now.Month == 2 && now.Day <= 14)
            {
                for (int i = 0; i < 6; i++)
                {
                    var heart = Shapes.Ball(root, new Vector3(1 + i * 2f, 2.55f, -0.12f), 0.22f, Shapes.Glow(Shapes.Hex("#FF7FA6")), "Heart");
                    heart.transform.localScale = new Vector3(0.24f, 0.2f, 0.08f);
                }
            }
        }
    }
}
