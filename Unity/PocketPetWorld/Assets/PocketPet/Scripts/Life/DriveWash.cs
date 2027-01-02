using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The moving half of the drive-through wash (the building is in TownWash.cs): arches that spray, felt curtains,
    /// brushes that swing in to the sides of your car, a roller that rides over it, and blowers. It's put up
    /// while you're near and taken down after you leave.
    public class DriveWash : MonoBehaviour
    {
        Rect lane; float mid, zIn, deep;
        class Brush { public Transform T; public int Side; public float At, X; }
        class Blower { public Transform T; public int Side; public float At, Y; }
        class Curtain { public Transform T; public float At, Turn, Phase; }
        readonly List<Brush> brushes = new List<Brush>(); readonly List<Blower> blowers = new List<Blower>(); readonly List<Curtain> curtains = new List<Curtain>();
        readonly List<(ParticleSystem p, float at, float reach)> sprays = new List<(ParticleSystem, float, float)>();
        Transform roller, suds; float rollerY, spin; Material drops; Renderer red, green; Light cool, warm;
        AudioSource spray, brush, dryer;

        /// Your car while it's being washed: where its middle is along the tunnel, and how big it is.
        public Transform Car; public float Long = 4.4f, Wide = 2, Tall = 1.45f;
        public bool Ready { get; private set; }
        public float Along => Car == null ? -99 : zIn - Car.position.z;

        const float Park = 2.4f, RollerUp = 3.62f, Bar = 3.95f, Hang = 2.75f;

        public static DriveWash Build(Transform parent, Rect lane)
        {
            var go = new GameObject("Wash works"); go.transform.SetParent(parent, false); var w = go.AddComponent<DriveWash>();
            w.lane = lane; w.mid = lane.center.x; w.zIn = lane.yMax; w.deep = lane.height; w.StartCoroutine(w.PutUp()); return w;
        }

        Vector3 At(float x, float y, float along) => new Vector3(mid + x, y, zIn - along);
        Transform Piece(string name, Vector3 at, float yaw, Vector3 size, int seed) { var g = Town.Fit.Make(transform, name, at, yaw, size, seed); return g.transform; }

        IEnumerator PutUp()
        {
            drops = Resources.Load<Material>("PocketPet/Particle");
            int[] tint = { 2, 0, 1, 2 };     // blue, pink, green, blue
            for (int i = 0; i < Town.WashArches.Length; i++) { Piece("washArch", At(0, 0.05f, Town.WashArches[i]), 0, new Vector3(5.6f, 3.95f, 0.24f), tint[i]); yield return null; }
            for (int i = 0; i < Town.WashMitters.Length; i++) { curtains.Add(new Curtain { T = Piece("washMitter", At(0, Bar, Town.WashMitters[i]), 0, new Vector3(4.6f, Hang, 0.3f), i), At = Town.WashMitters[i], Phase = i * 1.9f }); yield return null; }
            for (int i = 0; i < Town.WashBrushes.Length; i++) foreach (int s in new[] { -1, 1 }) { brushes.Add(new Brush { T = Piece("washBrush", At(s * Park, 0.1f, Town.WashBrushes[i]), 0, new Vector3(1.15f, 2.5f, 1.15f), 1 - i), Side = s, At = Town.WashBrushes[i], X = Park }); yield return null; }
            roller = Piece("washRoller", At(0, RollerUp, Town.WashRoller), 0, new Vector3(4.2f, 0.9f, 0.9f), 0); rollerY = RollerUp; yield return null;
            for (int i = 0; i < Town.WashDryers.Length; i++)
            {
                float d = Town.WashDryers[i]; blowers.Add(new Blower { T = Piece("washDryer", At(0, 3.05f, d), 0, new Vector3(1.9f, 0.95f, 0.8f), 0), Side = 0, At = d, Y = 3.05f });
                foreach (int s in new[] { -1, 1 }) { var t = Piece("washDryer", At(s * 2.0f, 0.9f + i * 0.5f, d), 0, new Vector3(1.3f, 0.95f, 0.8f), 0); t.rotation = Quaternion.Euler(0, 0, s * -68); blowers.Add(new Blower { T = t, Side = s, At = d }); }
                yield return null;
            }
            // Water from the arches, three colors of foam, a clear rinse, wax, and what the blowers knock off the car.
            Arch(Town.WashArches[0], new Color(0.88f, 0.96f, 1, 0.9f), 0.085f, 300); Arch(Town.WashArches[2], new Color(0.86f, 0.95f, 1, 0.95f), 0.095f, 420); Arch(Town.WashArches[3], new Color(1, 0.88f, 0.6f, 0.8f), 0.075f, 220);
            var foam = new[] { new Color(1, 0.55f, 0.8f, 0.9f), new Color(0.5f, 0.8f, 1, 0.9f), new Color(1, 0.88f, 0.45f, 0.9f) };
            for (int i = 0; i < 3; i++) sprays.Add((Puff(At((i - 1) * 1.7f, 3.7f, Town.WashArches[1]), Quaternion.Euler(90, 0, 0), new Vector3(1.6f, 0.25f, 0.1f), 0.24f, 1.6f, foam[i], 150, 0.95f, 0.7f), Town.WashArches[1], 0.4f));
            foreach (float d in Town.WashBrushes) sprays.Add((Puff(At(0, 1.7f, d), Quaternion.Euler(-90, 0, 0), new Vector3(3.6f, 0.6f, 0.4f), 0.16f, 0.8f, new Color(1, 1, 1, 0.6f), 50, 1.1f, 0.25f), d, 0.6f));
            foreach (float d in Town.WashDryers) sprays.Add((Puff(At(0, 1.5f, d), Quaternion.Euler(-35, 0, 0), new Vector3(2.4f, 0.3f, 0.2f), 0.07f, 4.5f, new Color(0.9f, 0.97f, 1, 0.85f), 220, 0.6f, 0.5f), d, 0.2f));
            sprays.Add((Puff(At(0, 0.4f, 12), Quaternion.Euler(-90, 0, 0), new Vector3(4.5f, 20, 0.2f), 1.3f, 0.12f, new Color(1, 1, 1, 0.07f), 9, 4, -0.01f), 12, 12));     // mist hanging in the air
            suds = Piece("washFoam", At(0, -9, 0), 0, new Vector3(1.9f, 1.45f, 4.2f), 1); suds.gameObject.SetActive(false);
            yield return null;
            // The stop light at the way in.
            var box = Shapes.RoundedBox(transform, At(-3.24f, 2.7f, -0.45f), new Vector3(0.3f, 0.66f, 0.16f), Shapes.Mat(Shapes.Hex("#20262B"), 0.4f), "Signal", false, 0.05f); box.name = "Signal";
            red = Lens(0.16f, "#FF3B30"); green = Lens(-0.16f, "#34E06A"); Show(false);
            cool = Lamp(8, "#7FD8FF"); warm = Lamp(20, "#FFC4E4");
            spray = Sound("spray"); brush = Sound("brush"); dryer = Sound("dryer");
            Ready = true;
        }

        Renderer Lens(float up, string hex)
        {
            var g = Shapes.RoundedBox(transform, At(-3.24f, 2.7f + up, -0.54f), new Vector3(0.2f, 0.2f, 0.05f), Shapes.Glow(Shapes.Hex(hex)), "Lens", false, 0.09f); return g.GetComponentInChildren<Renderer>();
        }
        void Show(bool busy) { if (red != null) red.enabled = busy; if (green != null) green.enabled = !busy; }

        Light Lamp(float along, string hex)
        {
            var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(transform, false); l.transform.position = At(0, 3.6f, along); l.type = LightType.Point; l.color = Shapes.Hex(hex); l.range = 11; l.intensity = 0; l.shadows = LightShadows.None; l.enabled = false; return l;
        }

        AudioSource Sound(string clip)
        {
            var s = new GameObject("Sound " + clip).AddComponent<AudioSource>(); s.transform.SetParent(transform, false); s.playOnAwake = false; s.spatialBlend = 0; s.loop = true; s.volume = 0; s.clip = Resources.Load<AudioClip>("PocketPet/Wash/" + clip); return s;
        }

        void Arch(float along, Color c, float size, float rate)
        {
            sprays.Add((Puff(At(0, 3.75f, along), Quaternion.Euler(90, 0, 0), new Vector3(4.6f, 0.15f, 0.1f), size, 5, c, rate, 0.6f, 0.6f), along, 0.3f));
            foreach (int s in new[] { -1, 1 }) sprays.Add((Puff(At(s * 2.6f, 1.7f, along), Quaternion.Euler(0, s * -90, 0), new Vector3(0.15f, 2.2f, 0.1f), size, 4.5f, c, rate * 0.45f, 0.45f, 0.5f), along, 0.3f));
        }

        ParticleSystem Puff(Vector3 at, Quaternion turn, Vector3 box, float size, float speed, Color c, float rate, float life, float fall)
        {
            var go = new GameObject("Spray"); go.transform.SetParent(transform, false); go.transform.SetPositionAndRotation(at, turn);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = life; m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.8f, speed * 1.2f); m.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f); m.startColor = c; m.maxParticles = 420; m.gravityModifier = fall; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = ps.emission; e.rateOverTime = rate; var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = box;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = drops; if (speed > 3) { var look = go.GetComponent<ParticleSystemRenderer>(); look.renderMode = ParticleSystemRenderMode.Stretch; look.lengthScale = 2.5f; look.velocityScale = 0.06f; } return ps;
        }

        static void Run(ParticleSystem p, bool on) { if (on && !p.isEmitting) p.Play(); else if (!on && p.isEmitting) p.Stop(true, ParticleSystemStopBehavior.StopEmitting); }

        /// How high the car is at a spot this far ahead of its middle: hood, roof or trunk. 0 past its bumpers.
        float Top(float ahead)
        {
            float t = Mathf.Abs(ahead) / (Long / 2); if (t > 1.02f) return 0;
            return Tall * (Long < 3 ? 1 : ahead > 0 ? Mathf.Lerp(1, 0.64f, Mathf.InverseLerp(0.12f, 0.55f, t)) : Mathf.Lerp(1, 0.7f, Mathf.InverseLerp(0.5f, 0.85f, t)));
        }

        void LateUpdate()
        {
            if (!Ready) return;
            float dt = Time.deltaTime, s = Along, half = Long / 2; bool on = Car != null; if (dt <= 0) return;
            Show(on); float cam = Camera.main != null && lane.Contains(new Vector2(Camera.main.transform.position.x, Camera.main.transform.position.z)) ? zIn - Camera.main.transform.position.z : -99;
            float ease = 1 - Mathf.Exp(-dt * 6);
            spin = Mathf.MoveTowards(spin, on ? 330 : 0, dt * 240);

            foreach (var b in brushes)
            {
                // Out by the wall until the nose gets here, then in against the doors, and back out behind the car.
                bool here = on && s + half + 0.5f > b.At && s - half - 0.2f < b.At;
                float over = on ? Car.position.x - mid : 0, want = here ? Wide / 2 + 0.44f + over * b.Side : Park; b.X = Mathf.Lerp(b.X, Mathf.Clamp(want, 0.7f, Park), ease);
                b.T.position = At(b.X * b.Side, 0.1f, b.At); b.T.Rotate(Vector3.up, spin * b.Side * dt, Space.Self);
            }
            {
                float top = 0; if (on) for (float q = -0.35f; q <= 0.36f; q += 0.35f) top = Mathf.Max(top, Top(Town.WashRoller - s + q));
                float want = top > 0 ? top + 0.36f : on && s + half > Town.WashRoller - 1.6f && s < Town.WashRoller ? Tall * 0.64f + 0.5f : RollerUp;
                rollerY = Mathf.Lerp(rollerY, want, 1 - Mathf.Exp(-dt * 7)); roller.position = At(0, rollerY, Town.WashRoller); roller.Rotate(Vector3.right, -spin * dt, Space.Self);
            }
            foreach (var c in curtains)
            {
                // Swinging back and forth, dragged along by the car, and lifted out of the way of your view.
                float top = on ? Top(c.At - s) : 0, want = on ? Mathf.Sin(Time.time * 2.3f + c.Phase) * 13 : Mathf.Sin(Time.time * 0.8f + c.Phase) * 1.5f;
                if (top > 0) want = Mathf.Acos(Mathf.Clamp((Bar - top - 0.02f) / Hang, 0.1f, 1)) * Mathf.Rad2Deg + Mathf.Sin(Time.time * 3 + c.Phase) * 3 + 4;
                if (cam > -50 && c.At - cam > -1.5f && (c.At - cam < 2.6f || on && top <= 0 && c.At < s)) want = 84;
                c.Turn = Mathf.Lerp(c.Turn, want, ease); c.T.localRotation = Quaternion.Euler(c.Turn, 0, 0);
            }
            foreach (var b in blowers)
            {
                bool here = on && Mathf.Abs(b.At - s) < half + 1.2f; float shake = here ? Mathf.Sin(Time.time * 60 + b.At) * 0.004f : 0;
                if (b.Side == 0) { float top = on ? PocketPet.Num.Max(Top(b.At - s), Top(b.At - s + 0.5f), Top(b.At - s - 0.5f)) : 0; b.Y = Mathf.Lerp(b.Y, top > 0 ? Mathf.Max(top + 0.55f, 1.9f) : 3.05f, 1 - Mathf.Exp(-dt * 4)); b.T.position = At(0, b.Y + shake, b.At); }
            }
            foreach (var (p, at, reach) in sprays) Run(p, on && Mathf.Abs(at - s) < half + reach);

            // Foam covers the car from the nose back, and the rinse takes it off the same way.
            float f = on ? Mathf.Clamp01((s + half - Town.WashArches[1]) / Long) : 0, off = on ? Mathf.Clamp01((s + half - Town.WashArches[2]) / Long) : 1; bool foam = f > 0.04f && off < 0.96f;
            if (suds.gameObject.activeSelf != foam) suds.gameObject.SetActive(foam);
            if (foam)
            {
                float from = half - off * Long, to = half - f * Long; var fwd = Car.forward;
                suds.SetPositionAndRotation(Car.position + fwd * (from + to) / 2, Car.rotation); suds.localScale = new Vector3((Wide + 0.04f) / 1.9f, (Tall + 0.04f) / 1.45f, Mathf.Max(0.03f, (from - to + 0.14f) / 4.2f));
            }
            foreach (var l in new[] { cool, warm }) { l.intensity = Mathf.MoveTowards(l.intensity, on ? 2.2f : 0.9f, dt * 2); l.enabled = l.intensity > 0.01f; }
            float Near(float a, float b) => on ? Mathf.Clamp01(1 - PocketPet.Num.Max(a - s - half, s - half - b, 0) / 1.5f) : 0;
            Fade(spray, Mathf.Max(Near(Town.WashArches[0], Town.WashArches[1]), Near(Town.WashArches[2], Town.WashArches[3])) * 0.5f, dt); Fade(brush, Near(Town.WashMitters[0], Town.WashBrushes[1]) * 0.6f, dt); Fade(dryer, Near(Town.WashDryers[0], Town.WashDryers[1]) * 0.6f, dt);
        }

        static void Fade(AudioSource s, float goal, float dt)
        {
            s.volume = Mathf.MoveTowards(s.volume, goal, dt * 1.2f);
            if (goal > 0 && !s.isPlaying) s.Play(); else if (goal <= 0 && s.volume <= 0 && s.isPlaying) s.Stop();
        }

        /// Keeps the driving camera inside the tunnel with your car, under the lamps and between the walls.
        public static Vector3 CameraFit(Vector3 car, Vector3 cam)
        {
            if (Town.I == null) return cam; var r = Town.I.WashTunnel; if (r.width < 1) return cam;
            bool carIn = car.y < 3 && car.x > r.xMin && car.x < r.xMax && car.z > r.yMin && car.z < r.yMax;
            bool camIn = car.y < 3 && cam.x > r.xMin - 0.4f && cam.x < r.xMax + 0.4f && cam.z > r.yMin && cam.z < r.yMax && car.z > r.yMin - 9 && car.z < r.yMax + 9;
            if (!carIn && !camIn) return cam;
            // Coming in or going out, it eases toward the middle instead of jumping there.
            float k = carIn ? Mathf.InverseLerp(0, 2, Mathf.Min(r.yMax - car.z, car.z - r.yMin)) : 0; if (camIn) k = Mathf.Max(k, 1);
            var fit = new Vector3(Mathf.Clamp(cam.x, r.center.x - 1.6f, r.center.x + 1.6f), Mathf.Min(cam.y, car.y + 2.75f), cam.z);
            return Vector3.Lerp(cam, fit, k);
        }

        /// A few glints that stay on the clean car for a while.
        public static void Shine(Transform car, float wide, float tall, float length)
        {
            var go = new GameObject("Clean shine"); go.transform.SetParent(car, false); go.transform.localPosition = new Vector3(0, tall * 0.7f, 0);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = 0.5f; m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.16f); m.startColor = new Color(1, 1, 1, 0.9f); m.maxParticles = 20;
            var e = ps.emission; e.rateOverTime = 5; var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(wide, tall * 0.6f, length * 0.9f);
            var grow = ps.sizeOverLifetime; grow.enabled = true; grow.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.4f, 1), new Keyframe(1, 0)));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle"); ps.Play(); Destroy(go, 60);
        }
    }
}
