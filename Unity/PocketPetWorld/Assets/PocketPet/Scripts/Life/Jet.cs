using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// A twin-engine airliner built in code, about 38 m long with a 34 m wingspan: a round
    /// fuselage with a pointed nose and upswept tail, a cockpit and a row of cabin windows each
    /// side, swept wings with winglets and flap lines, two big engines on pylons, a swept fin
    /// in the airline's colors, tailplanes, doors, lights, and landing gear that folds away.
    /// The nose points +Z; the root sits on the ground under the main wheels.
    public class Jet : MonoBehaviour
    {
        /// Its shapes are its own: let go of them with it, or every arrival leaves a plane's worth behind.
        void OnDestroy() { foreach (var f in GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); }

        public class Livery
        {
            public string Name, Body = "#F4F5F7", Belly = "#D9DDE3", Tail, Stripe, Engine = "#E8EAEE", Text = "#1C2A44"; public bool Leaf; public int Scars;
        }

        public static readonly Livery MapleAir = new Livery { Leaf = true, Name = "MAPLE AIR", Tail = "#C8372D", Stripe = "#C8372D", Engine = "#C8372D", Text = "#1C2A44" };
        public static readonly Livery AureliaAir = new Livery { Name = "AURELIA", Tail = "#0F6E66", Stripe = "#C9A227", Engine = "#F0F1F3", Text = "#0F6E66" };
        public static readonly Livery Nordvind = new Livery { Name = "NORDVIND", Tail = "#1D3F8A", Stripe = "#F2C230", Engine = "#1D3F8A", Text = "#1D3F8A" };
        public static readonly Livery Hexagone = new Livery { Name = "HEXAGONE", Tail = "#1B2F63", Stripe = "#E1343F", Engine = "#F0F1F3", Text = "#1B2F63" };
        public static readonly Livery Albion = new Livery { Name = "ALBION", Tail = "#1B2F63", Stripe = "#C8102E", Engine = "#1B2F63", Text = "#1B2F63" };
        public static readonly Livery Shamrock = new Livery { Name = "EMERALD", Tail = "#1F7A52", Stripe = "#7FC24A", Engine = "#F0F1F3", Text = "#1F5A40" };
        public static readonly Livery Tulp = new Livery { Name = "TULP AIR", Tail = "#E8642A", Stripe = "#1E5FA8", Engine = "#F0F1F3", Text = "#1E5FA8" };
        public static readonly Livery Zinneke = new Livery { Name = "ZINNEKE AIR", Tail = "#17191C", Stripe = "#E8B93A", Engine = "#C8202E", Text = "#17191C" };
        public static readonly Livery Adler = new Livery { Name = "ADLERWING", Tail = "#8E1F2A", Stripe = "#E8B93A", Engine = "#2B2E33", Text = "#2B2E33" };
        public static readonly Livery Koruna = new Livery { Name = "KORUNA AIR", Tail = "#1F4E9A", Stripe = "#D7141A", Engine = "#F0EDE4", Text = "#1F4E9A" };
        public static readonly Livery Toro = new Livery { Name = "TORO AIR", Tail = "#C8202E", Stripe = "#F5C518", Engine = "#F4F1E8", Text = "#8E1F2A" };
        public static readonly Livery Sinilintu = new Livery { Name = "SINILINTU", Tail = "#0B3C8C", Stripe = "#8AB8E8", Engine = "#F6F7F8", Text = "#0B3C8C" };
        public static readonly Livery Vrabac = new Livery { Name = "VRABAC", Tail = "#1F2F5E", Stripe = "#C8283A", Engine = "#F4F6F7", Text = "#1F2F5E" };
        public static readonly Livery Lastun = new Livery { Name = "LASTUN", Tail = "#1F3F8E", Stripe = "#F2C230", Engine = "#F4F6F7", Text = "#1F3F8E" };
        public static readonly Livery Hezarfen = new Livery { Name = "HEZARFEN", Tail = "#C8202E", Stripe = "#1F5E6E", Engine = "#F4F6F7", Text = "#C8202E" };
        public static readonly Livery TallinnAir = new Livery { Name = "PÄÄSUKE", Tail = "#0072CE", Stripe = "#22262A", Engine = "#F4F6F7", Text = "#0072CE" };
        public static readonly Livery RigaAir = new Livery { Name = "SPĀRE", Tail = "#9E3039", Stripe = "#D9AE4E", Engine = "#F4F6F7", Text = "#9E3039" };
        public static readonly Livery VilniusAir = new Livery { Name = "GANDRAS", Tail = "#006A44", Stripe = "#FDB913", Engine = "#F4F6F7", Text = "#006A44" };
        public static readonly Livery LuxembourgAir = new Livery { Name = "MELUSINA", Tail = "#00A3E0", Stripe = "#EF3340", Engine = "#F4F6F7", Text = "#1C2A44" };
        public static readonly Livery BernAir = new Livery { Name = "BÄRLI", Tail = "#D8232A", Stripe = "#F2C230", Engine = "#F4F6F7", Text = "#D8232A" };
        public static readonly Livery VaduzAir = new Livery { Name = "KRONE", Tail = "#002B7F", Stripe = "#CE1126", Engine = "#F4F6F7", Text = "#002B7F" };
        public static readonly Livery BratislavaAir = new Livery { Name = "TATRAN", Tail = "#0B4EA2", Stripe = "#EE1C25", Engine = "#F4F6F7", Text = "#0B4EA2" };
        public static readonly Livery LjubljanaAir = new Livery { Name = "ZMAJ", Tail = "#2E7A3E", Stripe = "#005CE5", Engine = "#F4F6F7", Text = "#2E7A3E" };
        public static readonly Livery ZagrebAir = new Livery { Name = "LICITAR", Tail = "#C8202A", Stripe = "#F4F1E8", Engine = "#F4F6F7", Text = "#1F62A8" };
        public static readonly Livery SarajevoAir = new Livery { Name = "VUČKO", Tail = "#1F3F8E", Stripe = "#F2C230", Engine = "#F4F6F7", Text = "#1F3F8E" };
        public static readonly Livery PodgoricaAir = new Livery { Name = "ORAO", Tail = "#C8202A", Stripe = "#D9A82E", Engine = "#F4F6F7", Text = "#C8202A" };
        public static readonly Livery TiranaAir = new Livery { Name = "SHQIPONJA", Tail = "#C8102E", Stripe = "#22262A", Engine = "#F4F6F7", Text = "#C8102E" };
        public static readonly Livery SkopjeAir = new Livery { Name = "SONCE", Tail = "#D8202A", Stripe = "#F2C230", Engine = "#F4F6F7", Text = "#D8202A" };
        public static readonly Livery PristinaAir = new Livery { Name = "YJET", Tail = "#244AA5", Stripe = "#D0A650", Engine = "#F4F6F7", Text = "#244AA5" };
        public static readonly Livery SofiaAir = new Livery { Name = "ROZA", Tail = "#00966E", Stripe = "#D8486A", Engine = "#F4F6F7", Text = "#00966E" };
        public static readonly Livery ChisinauAir = new Livery { Name = "BARZA", Tail = "#0046AE", Stripe = "#FFD200", Engine = "#F4F6F7", Text = "#0046AE" };
        public static readonly Livery VallettaAir = new Livery { Name = "FALKUN", Tail = "#CF142B", Stripe = "#E8D4A6", Engine = "#F4F6F7", Text = "#CF142B" };
        public static readonly Livery NicosiaAir = new Livery { Name = "MOUFLON", Tail = "#D57800", Stripe = "#2E6E4E", Engine = "#F4F6F7", Text = "#D57800" };
        public static readonly Livery AndorraAir = new Livery { Name = "ISARD", Tail = "#10069F", Stripe = "#FEDD00", Engine = "#F4F6F7", Text = "#D50032" };
        public static readonly Livery SanMarinoAir = new Livery { Name = "TRE PENNE", Tail = "#5EB6E4", Stripe = "#D8B84E", Engine = "#F4F6F7", Text = "#2E7EB4" };
        public static readonly Livery MinskAir = new Livery { Name = "ZUBR", Tail = "#007C30", Stripe = "#CE1720", Engine = "#F4F6F7", Text = "#007C30" };
        public static readonly Livery MoscowAir = new Livery { Name = "ZHAR-PTITSA", Tail = "#B4202A", Stripe = "#D9A82E", Engine = "#F4F6F7", Text = "#0039A6" };
        public static readonly Livery KyivAir = new Livery { Name = "LELEKA", Tail = "#0057B7", Stripe = "#FFD700", Engine = "#F4F6F7", Text = "#0057B7" };
        public static readonly Livery RioAir = new Livery { Name = "TUCANO", Tail = "#009C3B", Stripe = "#F2B81E", Engine = "#F4F6F7", Text = "#1F2E7A" };
        public static readonly Livery VegasAir = new Livery { Name = "SILVER STATE", Tail = "#8E2E9A", Stripe = "#F2B81E", Engine = "#F4F6F7", Text = "#8E2E9A" };
        public static readonly Livery CancunAir = new Livery { Name = "AEROCARIBE", Tail = "#D0287A", Stripe = "#22BCC4", Engine = "#F4F6F7", Text = "#D0287A" };
        public static readonly Livery BangkokAir = new Livery { Name = "SAMUT AIR", Tail = "#6A2E8E", Stripe = "#F2C230", Engine = "#F4F6F7", Text = "#6A2E8E" };
        public static readonly Livery SydneyAir = new Livery { Name = "SOUTHERN CROSS", Tail = "#C8322E", Stripe = "#F2C230", Engine = "#F4F6F7", Text = "#C8322E" };
        public static readonly Livery Galeb = new Livery { Name = "GALEB", Tail = "#C8322E", Stripe = "#1F3F8E", Engine = "#F4F6F7", Text = "#1F3F8E" };
        public static readonly Livery Meltemi = new Livery { Name = "MELTEMI", Tail = "#1F5FA8", Stripe = "#F2C230", Engine = "#1F5FA8", Text = "#1F5FA8" };
        public static readonly Livery Lundi = new Livery { Name = "LUNDI", Tail = "#1B1D22", Stripe = "#F2792A", Engine = "#F2792A", Text = "#1B1D22" };
        public static readonly Livery Nordlys = new Livery { Name = "NORDLYS", Tail = "#1F3F6E", Stripe = "#4AC8A0", Engine = "#F4F6F7", Text = "#BA0C2F" };
        public static readonly Livery Luz = new Livery { Name = "LUZ AIR", Tail = "#1F7A4A", Stripe = "#C8322E", Engine = "#F6F2E6", Text = "#1F5E3A" };
        public static readonly Livery Falcon = new Livery { Name = "FALCON AIR", Tail = "#8E1F2A", Stripe = "#C8A24A", Engine = "#F4F1E8", Text = "#8E6E2E" };
        public static readonly Livery Gotham = new Livery { Name = "GOTHAM AIR", Tail = "#1C2A44", Stripe = "#F2B21E", Engine = "#1C2A44", Text = "#1C2A44" };
        public static readonly Livery Bocian = new Livery { Name = "BOCIAN AIR", Tail = "#1F2F4E", Stripe = "#C8102E", Engine = "#F4F4F0", Text = "#1F2F4E" };
        public static readonly Livery Paprika = new Livery { Name = "PAPRIKA AIR", Tail = "#C8202E", Stripe = "#477050", Engine = "#F2EDE2", Text = "#C8202E" };
        public static readonly Livery Walzer = new Livery { Name = "WALZER AIR", Tail = "#C8102E", Stripe = "#8E1F24", Engine = "#F2EFE6", Text = "#C8102E" };
        public static readonly Livery Enzian = new Livery { Name = "ENZIAN AIR", Tail = "#C8202E", Stripe = "#2F4FA8", Engine = "#EDEFF2", Text = "#26282B" };
        public static readonly Livery Hinode = new Livery { Name = "HINODE 日の出", Tail = "#D3171E", Stripe = "#1E3F8A", Engine = "#F0F1F3", Text = "#1E3F8A" };
        public static readonly Livery Skyline = new Livery { Name = "SKYLINE", Tail = "#5E3FA8", Stripe = "#29B6C9", Engine = "#F0F1F3", Text = "#5E3FA8" };

        public const float Length = 38, GearHeight = 2.15f;
        public Transform Gear { get; private set; }
        public Transform[] Lights { get; private set; }
        public Livery Paint { get; private set; }
        Light beacon;
        Renderer strobeL, strobeR, beaconGlow;
        float blink;

        public static Jet Build(Transform parent, Livery livery, Vector3 at, float yaw)
        {
            var go = new GameObject("Jet " + livery.Name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            var j = go.AddComponent<Jet>();
            j.Paint = livery;
            j.Make();
            return j;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        void Make()
        {
            var body = Shapes.Mat(Shapes.Hex(Paint.Body), 0.7f);
            var belly = Shapes.Mat(Shapes.Hex(Paint.Belly), 0.6f);
            var tail = Shapes.Mat(Shapes.Hex(Paint.Tail), 0.6f);
            var stripe = Shapes.Mat(Shapes.Hex(Paint.Stripe), 0.6f);
            var engine = Shapes.Mat(Shapes.Hex(Paint.Engine), 0.65f);
            var metal = Shapes.Mat(Shapes.Hex("#AEB4BD"), 0.8f);
            var dark = Shapes.Mat(Shapes.Hex("#20262F"), 0.6f);
            var glass = Shapes.Mat(Shapes.Hex("#16202C"), 0.95f);
            var wingM = Shapes.Mat(Shapes.Hex("#C9CDD3"), 0.55f);
            var line = Shapes.Mat(Shapes.Hex("#9097A1"), 0.4f);
            var tire = Shapes.Mat(Shapes.Hex("#1A1A1C"), 0.2f);

            var k = new Kit();
            float y0 = GearHeight + 2.0f;          // fuselage center height
            const float R = 2.0f;
            // ----- Fuselage: nose cone in steps, the long barrel, then the tail cone sweeping up.
            float[] noseZ = { 19.0f, 18.6f, 18.0f, 17.0f, 15.6f, 14.0f };
            float[] noseR = { 0.05f, 0.55f, 0.95f, 1.40f, 1.78f, 2.0f };
            float[] noseY = { -0.55f, -0.45f, -0.32f, -0.18f, -0.06f, 0f };
            for (int i = 0; i < noseZ.Length - 1; i++)
                k.Tube(body, V(0, y0 + noseY[i + 1], noseZ[i + 1]), V(0, y0 + noseY[i], noseZ[i]), noseR[i + 1], 18, false, noseR[i]);
            k.Tube(body, V(0, y0, -10.5f), V(0, y0, 14.0f), R, 18, false);
            float[] tailZ = { -10.5f, -13.0f, -15.5f, -17.6f, -19.0f };
            float[] tailR = { 2.0f, 1.8f, 1.35f, 0.8f, 0.3f };
            float[] tailY = { 0f, 0.2f, 0.55f, 0.95f, 1.2f };
            for (int i = 0; i < tailZ.Length - 1; i++)
                k.Tube(body, V(0, y0 + tailY[i + 1], tailZ[i + 1]), V(0, y0 + tailY[i], tailZ[i]), tailR[i + 1], 18, i == tailZ.Length - 2, tailR[i]);
            // Grey belly fairing where the wings meet the body.
            k.Box(belly, V(0, y0 - 1.55f, 1.0f), V(3.2f, 1.1f, 9.5f), 0, 0.5f);
            // Cheat line down each side, under the windows.
            foreach (var s in new[] { -1f, 1f })
            {
                k.Box(stripe, V(s * 1.96f, y0 - 0.45f, 2.5f), V(0.06f, 0.28f, 25f), 0, 0.5f);
                k.Box(stripe, V(s * 1.9f, y0 - 0.85f, 2.5f), V(0.06f, 0.12f, 25f), 0, 0.5f);
                // Cabin windows: a long row of small dark ports.
                for (float z = -8.6f; z < 13.4f; z += 0.53f)
                {
                    if (z > 12.2f && z < 13.0f) continue;   // the front door
                    k.Box(glass, V(s * 1.985f, y0 + 0.18f, z), V(0.04f, 0.3f, 0.22f), 0, 0.5f);
                }
                // Doors (front and back) outlined.
                foreach (var dz in new[] { 12.6f, -9.4f })
                {
                    k.Box(line, V(s * 1.99f, y0 + 0.05f, dz + 0.45f), V(0.03f, 1.85f, 0.05f), 0, 0.5f);
                    k.Box(line, V(s * 1.99f, y0 + 0.05f, dz - 0.45f), V(0.03f, 1.85f, 0.05f), 0, 0.5f);
                    k.Box(line, V(s * 1.99f, y0 + 0.98f, dz), V(0.03f, 0.05f, 0.95f), 0, 0.5f);
                }
                // Cockpit windows wrapping the nose.
                var r1 = Quaternion.Euler(0, s * 18, 0);
                k.Box(glass, V(s * 0.55f, y0 + 0.62f, 16.75f), V(0.85f, 0.42f, 0.05f), s * 22, 0.5f);
                k.Box(glass, V(s * 1.25f, y0 + 0.5f, 16.0f), V(0.05f, 0.38f, 0.95f), 0, 0.5f);
            }
            k.Box(glass, V(0, y0 + 0.66f, 17.05f), V(0.6f, 0.4f, 0.05f), 0, 0.5f);

            // ----- Wings: swept, tapered and tipped up a little, with winglets.
            Wing(k, wingM, line, y0 - 1.2f, 1.9f, 17f, 6.4f, 1.6f, 26f, 5f, 3.8f, 0.55f, true);
            // ----- Tailplanes.
            Wing(k, wingM, line, y0 + 0.8f, 1.0f, 6.2f, 3.4f, 1.2f, 30f, 6f, -14.6f, 0.25f, false);
            // ----- The fin, in the airline's color.
            Fin(k, tail, y0 + 0.9f, -12.6f, 4.6f, 1.6f, 6.4f, 38f);
            // ----- Engines on pylons under each wing.
            foreach (var s in new[] { -1f, 1f })
            {
                float ex = s * 5.8f, ez = 6.6f, ey = y0 - 2.15f;
                k.Tube(engine, V(ex, ey, ez - 2.2f), V(ex, ey, ez + 1.6f), 1.05f, 18, false, 1.12f);
                k.Tube(engine, V(ex, ey, ez + 1.6f), V(ex, ey, ez + 1.9f), 1.12f, 18, false, 1.05f);
                k.Tube(metal, V(ex, ey, ez - 3.1f), V(ex, ey, ez - 2.2f), 0.55f, 14, true, 0.85f);
                k.Disc(dark, V(0, 0, 0), 0.01f, 3);
                k.Tube(dark, V(ex, ey, ez + 1.85f), V(ex, ey, ez + 1.9f), 0.95f, 18, true);   // the fan face
                k.Box(wingM, V(ex, ey + 1.05f, ez - 0.4f), V(0.32f, 0.9f, 4.2f), 0, 0.5f);       // pylon
            }
            // Navigation lights: red left tip, green right, white tail.
            var red = Shapes.Glow(Shapes.Hex("#FF3B30")); var green = Shapes.Glow(Shapes.Hex("#30D158")); var white = Shapes.Glow(Color.white);
            k.Box(red, V(-17.1f, y0 - 1.2f + 17f * Mathf.Tan(5f * Mathf.Deg2Rad) + 0.2f, -4.6f), V(0.18f, 0.18f, 0.3f), 0, 0.5f);
            k.Box(green, V(17.1f, y0 - 1.2f + 17f * Mathf.Tan(5f * Mathf.Deg2Rad) + 0.2f, -4.6f), V(0.18f, 0.18f, 0.3f), 0, 0.5f);
            k.Box(white, V(0, y0 + 1.2f, -19.05f), V(0.2f, 0.2f, 0.1f), 0, 0.5f);
            k.Build(transform, "Body", true, true);

            // Strobes and the red beacon, blinking.
            beaconGlow = Shapes.Box(transform, V(0, y0 + 2.05f, 2f), V(0.3f, 0.18f, 0.4f), Shapes.Glow(Shapes.Hex("#FF3B30")), "Beacon").GetComponent<Renderer>();
            strobeL = Shapes.Box(transform, V(-17.2f, y0 + 0.4f, -5.0f), V(0.12f, 0.12f, 0.2f), new Material(Shapes.Glow(Color.white)), "Strobe").GetComponent<Renderer>();
            strobeR = Shapes.Box(transform, V(17.2f, y0 + 0.4f, -5.0f), V(0.12f, 0.12f, 0.2f), new Material(Shapes.Glow(Color.white)), "Strobe").GetComponent<Renderer>();

            // Name down both sides of the cabin, and on the fin.
            Letters(transform, V(-2.03f, y0 + 0.75f, 4.5f), 90, Paint.Name, Paint.Text, 10f, 1.0f);
            Letters(transform, V(2.03f, y0 + 0.75f, 4.5f), -90, Paint.Name, Paint.Text, 10f, 1.0f);

            // ----- Landing gear (its own object, so it can fold away in flight).
            var g = new Kit();
            foreach (var s in new[] { -1f, 1f })
            {
                float gx = s * 3.2f, gz = 0.6f;
                g.Box(metal, V(gx, GearHeight * 0.5f + 0.55f, gz), V(0.32f, GearHeight + 0.2f, 0.32f), 0, 0.5f);
                g.Box(metal, V(gx, 0.62f, gz), V(0.24f, 0.24f, 1.5f), 0, 0.5f);
                foreach (var wz in new[] { -0.62f, 0.62f })
                    foreach (var wx in new[] { -0.32f, 0.32f })
                    {
                        g.Tube(tire, V(gx + wx - 0.17f, 0.6f, gz + wz), V(gx + wx + 0.17f, 0.6f, gz + wz), 0.6f, 16, true);
                        g.Tube(metal, V(gx + wx - 0.18f, 0.6f, gz + wz), V(gx + wx + 0.18f, 0.6f, gz + wz), 0.3f, 10, true);
                    }
            }
            g.Box(metal, V(0, GearHeight * 0.5f + 0.5f, 14.6f), V(0.26f, GearHeight + 0.3f, 0.26f), 0, 0.5f);
            foreach (var wx in new[] { -0.26f, 0.26f })
                g.Tube(tire, V(wx - 0.14f, 0.45f, 14.7f), V(wx + 0.14f, 0.45f, 14.7f), 0.45f, 14, true);
            var gearGo = g.Build(transform, "Gear", true, true);
            Gear = gearGo.transform;
            // Little landing lights under the wing roots (bright, for night approaches).
            beacon = new GameObject("Landing light").AddComponent<Light>();
            beacon.transform.SetParent(transform, false);
            beacon.transform.localPosition = V(0, y0 - 1.6f, 12f);
            beacon.type = LightType.Spot; beacon.spotAngle = 40; beacon.range = 60; beacon.intensity = 0; beacon.shadows = LightShadows.None;
            beacon.transform.localRotation = Quaternion.Euler(8, 0, 0);
        }

        /// One pair of wings (or tailplanes): root at x = ±rootX, span to the tip, chords tapering,
        /// swept back by sweep degrees and tipped up by dihedral. z = where the root's front edge is.
        static void Wing(Kit k, Material m, Material line, float y, float rootX, float tipX, float rootChord, float tipChord, float sweep, float dihedral, float z, float thick, bool winglet)
        {
            foreach (var s in new[] { -1f, 1f })
            {
                float span = tipX - rootX;
                float back = span * Mathf.Tan(sweep * Mathf.Deg2Rad);
                float up = span * Mathf.Tan(dihedral * Mathf.Deg2Rad);
                var rf = V(s * rootX, y, z); var rb = V(s * rootX, y, z - rootChord);
                var tf = V(s * tipX, y + up, z - back); var tb = V(s * tipX, y + up, z - back - tipChord);
                var th = Vector3.up * (thick / 2); var tt = Vector3.up * (thick * 0.3f);
                // Top and bottom skins, front and back edges, the tip.
                if (s > 0)
                {
                    k.Face(m, rb + th, rf + th, tf + tt, tb + tt, Vector2.one * 0.5f);
                    k.Face(m, rf - th, rb - th, tb - tt, tf - tt, Vector2.one * 0.5f);
                    k.Face(m, rf - th, rf + th, tf + tt, tf - tt, Vector2.one * 0.5f);
                    k.Face(m, tb - tt, tb + tt, rb + th, rb - th, Vector2.one * 0.5f);
                    k.Face(m, tf - tt, tf + tt, tb + tt, tb - tt, Vector2.one * 0.5f);
                }
                else
                {
                    k.Face(m, tb + tt, tf + tt, rf + th, rb + th, Vector2.one * 0.5f);
                    k.Face(m, tf - tt, tb - tt, rb - th, rf - th, Vector2.one * 0.5f);
                    k.Face(m, tf - tt, tf + tt, rf + th, rf - th, Vector2.one * 0.5f);
                    k.Face(m, rb - th, rb + th, tb + tt, tb - tt, Vector2.one * 0.5f);
                    k.Face(m, tb - tt, tb + tt, tf + tt, tf - tt, Vector2.one * 0.5f);
                }
                if (winglet)
                {
                    var wf = tf + V(s * 0.25f, 2.1f, -1.2f); var wb = tb + V(s * 0.25f, 2.1f, -0.35f);
                    k.Face(m, tf, wf, wb, tb, Vector2.one * 0.5f);
                    k.Face(m, tb, wb, wf, tf, Vector2.one * 0.5f);
                    // Flap and aileron lines along the trailing edge.
                    for (int i = 1; i < 4; i++)
                    {
                        var p = Vector3.Lerp(rb, tb, i / 4f) + th * 0.9f + V(0, 0.01f, 0.9f);
                        k.Box(line, p, V(0.06f, 0.02f, 1.6f), 0, 0.5f);
                    }
                    var fl = Vector3.Lerp(rb, tb, 0.5f) + th + V(0, 0.015f, 0.75f);
                    k.Box(line, fl, V(span * 0.8f, 0.02f, 0.05f), 0, 0.5f);
                }
            }
        }

        static void Fin(Kit k, Material m, float y, float z, float rootChord, float tipChord, float height, float sweep)
        {
            float back = height * Mathf.Tan(sweep * Mathf.Deg2Rad);
            float t = 0.22f;
            var rf = V(0, y, z); var rb = V(0, y, z - rootChord);
            var tf = V(0, y + height, z - back); var tb = V(0, y + height, z - back - tipChord);
            var sx = V(t, 0, 0); var st = V(t * 0.4f, 0, 0);
            k.Face(m, rb + sx, tb + st, tf + st, rf + sx, Vector2.one * 0.5f);
            k.Face(m, rf - sx, tf - st, tb - st, rb - sx, Vector2.one * 0.5f);
            k.Face(m, rf + sx, tf + st, tf - st, rf - sx, Vector2.one * 0.5f);
            k.Face(m, rb - sx, tb - st, tb + st, rb + sx, Vector2.one * 0.5f);
            k.Face(m, tf - st, tf + st, tb + st, tb - st, Vector2.one * 0.5f);
        }

        /// Painted lettering (no board): text on a world-space canvas.
        public static RectTransform Letters(Transform parent, Vector3 local, float yaw, string text, string hex, float width, float height)
        {
            var cgo = new GameObject("Letters " + text, typeof(RectTransform));
            cgo.transform.SetParent(parent, false);
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)cgo.transform;
            rt.sizeDelta = new Vector2(width * 100, height * 100);
            rt.localScale = Vector3.one * 0.01f;
            rt.localPosition = local;
            rt.localRotation = Quaternion.Euler(0, yaw + 180, 0);
            var label = Ui.Label("Name", rt, text, Mathf.RoundToInt(height * 80), Shapes.Hex(hex), true);
            Ui.Stretch(label.rectTransform);
            Ui.Paint(label, text, 0, 0, height * 80, false);
            cgo.AddComponent<OneSided>().Face = canvas; return rt;
        }

        /// Letters are flat pictures: seen from behind they'd read backwards, so there they don't show.
        class OneSided : MonoBehaviour
        {
            public Canvas Face; float wait;
            void OnEnable() { wait = 0; }
            void LateUpdate()
            {
                if ((wait -= Time.unscaledDeltaTime) > 0) return;
                wait = 0.15f; var cam = Camera.main; if (cam == null || Face == null) return;
                bool front = Vector3.Dot(cam.transform.position - transform.position, transform.forward) < 0.02f;
                if (Face.enabled != front) Face.enabled = front;
            }
        }

        public void GearDown(bool down) { if (Gear != null) Gear.gameObject.SetActive(down); }

        public void LandingLight(bool on) { if (beacon != null) beacon.intensity = on ? 3.5f : 0; }

        void Update()
        {
            blink += Time.deltaTime;
            float b = blink % 1.2f;
            if (beaconGlow != null) beaconGlow.enabled = b < 0.15f || (b > 0.6f && b < 0.7f);
            bool strobe = b > 0.3f && b < 0.36f;
            if (strobeL != null) strobeL.enabled = strobe;
            if (strobeR != null) strobeR.enabled = strobe;
        }
    }
}
