using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Everybody else on the street when shots go off: they scream, run, get down behind a car, film it or call it in.
    /// Strangers can be hit too, and the police take that seriously. A while after a fight, once you've gone, the
    /// police tape the place off and an ambulance comes for whoever is lying there.
    public partial class Life
    {
        const float Earshot = 34, Quiet = 16;
        readonly List<Avatar> street = new List<Avatar>();
        readonly List<FightMap.Face> hideFaces = new List<FightMap.Face>();
        float alarmAt = -99, screamAt;
        Avatar shotPasserby; Vector3 shotPasserbyAt, shotPasserbyDir;
        readonly List<(Avatar who, float back)> away = new List<(Avatar, float)>();

        /// Shots, heard from here.
        void Alarm(Vector3 at)
        {
            if (Time.time - alarmAt < 0.6f || Town == null || Deployed || InTower || ShopIn != null || AtWork) return;
            alarmAt = Time.time; Scared.CanStand = StreetOk;
            GatherStreet(at, Earshot + 8);
            int known = street.Count;
            foreach (var t in townies) if (t.Out && t.Mode == 0 && !t.Sitting && (t.Look.transform.position - at).sqrMagnitude < Earshot * Earshot) street.Add(t.Look);
            int films = 0, calls = 0; Avatar loud = null; float close = float.MaxValue;
            foreach (var a in street) if (a.TryGetComponent<Scared>(out var s)) { if (s.Now == Scared.Doing.Film) films++; else if (s.Now == Scared.Doing.Call) calls++; }
            foreach (var a in street)
            {
                if (Taken.On(a)) continue;
                float d = Flat(a.transform.position - at).magnitude;
                if (d < close) { close = d; loud = a; }
                if (a.TryGetComponent<Scared>(out var s)) { s.Again(at, Quiet); continue; }
                if (d > Earshot) continue;
                float roll = Random.value; if (Abroad.Here != null) { scareAt = at; var m = MindOf(a); m.Fear = Mathf.Min(1, m.Fear + 0.3f); if (d > 5 && Mellow(m, at)) continue; roll = d < 19 ? Mathf.Lerp(roll, m.Nerve, 0.6f) : Mathf.Lerp(roll, 1 - m.Nosy, 0.5f); } var what = Scared.Doing.Run; var goal = Vector3.zero;
                if (d < 9) what = roll < 0.3f ? Scared.Doing.Freeze : roll < 0.45f ? Scared.Doing.Hide : Scared.Doing.Run;
                else if (d < 19) what = roll < 0.5f ? Scared.Doing.Run : roll < 0.8f ? Scared.Doing.Hide : Scared.Doing.Film;
                else what = roll < 0.4f ? Scared.Doing.Run : roll < 0.72f ? Scared.Doing.Film : Scared.Doing.Call;
                if (what == Scared.Doing.Film && films++ >= 3) what = Scared.Doing.Run;
                if (what == Scared.Doing.Call && calls++ >= 2) what = Scared.Doing.Run;
                if (what == Scared.Doing.Hide && !HidingSpot(a.transform.position, at, out goal)) what = d < 12 ? Scared.Doing.Freeze : Scared.Doing.Run;
                Scared.Start(a, what, at, goal, Quiet);
            }
            if (loud != null && Time.time > screamAt && close < 30) { screamAt = Time.time + Random.Range(1.6f, 4); cryAt = -9; Cry(loud, "scream", 0.6f); }
            if (known < street.Count) street.RemoveRange(known, street.Count - known);         // friends of yours can't be hit
        }

        float gatheredAt = -99;

        /// The strangers out walking near a spot.
        void GatherStreet(Vector3 at, float reach)
        {
            street.Clear(); gatheredAt = Time.time;
            foreach (var a in Avatar.Live)
            {
                if (a == null || !a.isActiveAndEnabled || a == You.Look || a.Limp || (a.transform.position - at).sqrMagnitude > reach * reach) continue;
                if (a.GetComponent<Stroller>() != null) street.Add(a);
            }
            foreach (var p in passers) Out(p.Look); foreach (var p in resters) if (p.Out) Out(p.Look);
            void Out(Avatar a) { if (a != null && a.isActiveAndEnabled && !a.Limp && (a.transform.position - at).sqrMagnitude < reach * reach) street.Add(a); }
            if (Traffic != null) foreach (var a in Traffic.People) if (a != null && a.isActiveAndEnabled && !a.Limp && (a.transform.position - at).sqrMagnitude < reach * reach) street.Add(a);
        }

        bool StreetOk(Vector3 q) => Town.Walkable(q) && (!FightMap.On || !FightMap.InCar(q, 0.1f));

        /// Behind something, with it between them and the shots.
        bool HidingSpot(Vector3 p, Vector3 from, out Vector3 goal)
        {
            goal = p; if (!FightMap.Inside(p)) return false;
            FightMap.Faces(Flat(p), 9, hideFaces); float best = float.MaxValue;
            foreach (var f in hideFaces)
            {
                var spot = f.Spot(Mathf.Clamp(Vector3.Dot(Flat(p) - f.A, f.Along), 0.3f, Mathf.Max(0.3f, f.Length - 0.3f)));
                float d = Flat(spot - p).magnitude;
                if (d >= best || Vector3.Dot(f.Out, Flat(from - spot).normalized) > -0.2f || FightMap.Blocked(spot, 0.1f) || !Town.Walkable(spot)) continue;
                best = d; goal = new Vector3(spot.x, p.y, spot.z);
            }
            return best < 11;
        }

        void PanicTick(float dt)
        {
            for (int i = away.Count - 1; i >= 0; i--)
            {
                var (who, back) = away[i];
                if (who == null) { away.RemoveAt(i); continue; }
                if (who.gameObject.activeSelf) who.gameObject.SetActive(false);        // the crowd may try to use them again
                if (Time.time < back || (who.transform.position - YouAt).sqrMagnitude < 50 * 50) continue;
                who.gameObject.SetActive(true); away.RemoveAt(i);
            }
        }

        // ---------- Somebody in the way ----------

        bool PasserbyRay(Vector3 from, Vector3 d, float far, out float at, out Avatar who)
        {
            at = far; who = null;
            if (Time.time - Mathf.Max(alarmAt, gatheredAt) > 30 || Deployed || InTower) return false;
            foreach (var a in street)
            {
                if (a == null || !a.isActiveAndEnabled || a.Limp || Near(from, d, far, a.transform.position + Vector3.up) > 1.4f) continue;
                if (BodyParts.Of(a).Ray(from, d, at, out float t, out _)) { at = t; who = a; }
            }
            return who != null;
        }

        /// You hit a stranger. A look-alike falls where they stood, and the street has one person fewer for a while.
        bool HitPasserby(Arms.Gun gun)
        {
            var a = shotPasserby; shotPasserby = null;
            if (a == null || !a.isActiveAndEnabled) return false;
            DropPasserby(a, shotPasserbyAt, shotPasserbyDir, GorePower(gun));
            return true;
        }

        void DropPasserby(Avatar a, Vector3 at, Vector3 dir, float power, Vector3 thrown = default)
        {
            var body = Avatar.Spawn(Town.transform, a.Model, a.Skin, a.Hair, a.Top, a.Bottom, "Passer-by");
            body.Mirror = a.Mirror; body.transform.SetPositionAndRotation(a.transform.position, a.transform.rotation); body.Play("idle", true, true);
            a.gameObject.SetActive(false); street.Remove(a); away.Add((a, Time.time + 240));
            Gore.Hit(at, dir, body.transform.position.y, power); Gore.Wound(body, at);
            cryAt = -9; Cry(body, "die", 0.9f);
            StartCoroutine(FallSoon(body, at, dir, power, thrown));
            if (thrown != default) { } else if (quietShot) Witnessed(at, NoiseKnife, true);          // nobody saw it, nobody calls
            else if (Save.wanted < 2) { Save.wanted = 2; Toast("You shot a bystander. The police are coming for you.", true); }
            else if (Random.value < 0.5f) Save.wanted = Mathf.Min(5, Save.wanted + 1);
            Save.heat = Mathf.Min(100, Save.heat + 10); Rap(Crime.Murder); FirstOne();
            // A clerk who never got to hand it over leaves the bag from the till where they fell.
            if (a.TryGetComponent<Keeper>(out var till)) { cornered.RemoveAll(c => c.Who == a); string place = PlaceOf(a); if (RobbedDaysAgo(place) > 3) { Save.robbed.Add(place); Save.robbedDay.Add(Save.day); int cash = till.Bank ? 2600 : 180 + Mathf.RoundToInt(Nature(a, 25) * 420); Haul.Make(ShopIn != null ? ShopIn.transform : Town.transform, "bag", body.transform.position + body.transform.forward * 0.5f + Vector3.up * 0.005f, 40, cash); Rap(Crime.Robbery); } }
        }

        System.Collections.IEnumerator FallSoon(Avatar body, Vector3 at, Vector3 dir, float power, Vector3 thrown = default)
        {
            yield return null; yield return null;          // the clip has to pose them once before they can fall out of it
            if (body == null) yield break;
            Gore.Ragdoll(body, at, dir, power, thrown == default ? 0.6f : 0); if (thrown != default && body.TryGetComponent<Ragdoll>(out var rig)) rig.Throw(thrown, MyCar != null ? MyCar.transform.position : default); Gore.Pool(body); Gore.Corpse(body);
        }

        // ---------- Afterward ----------

        class Scene { public Vector3 At; public GameObject Root; public float Ends; public Renderer Red, Blue, Red2, Blue2; public Car Cruiser, Van; }
        Scene scene;
        Vector3 fightAt; float fightDone = -1;
        readonly List<Vector3> dead = new List<Vector3>();

        /// Tape, a cruiser and an ambulance where the bodies are, once it's quiet and you're not watching.
        void AfterTick(float dt)
        {
            if (scene != null)
            {
                bool flash = Mathf.Repeat(Time.time * 2.4f, 1) < 0.5f;
                void Blink(Renderer r, bool red, bool on) { if (r != null) r.sharedMaterial = on ? SirenOn(red) : SirenOff; }
                Blink(scene.Red, true, flash); Blink(scene.Blue, false, !flash); Blink(scene.Red2, true, !flash); Blink(scene.Blue2, true, flash);
                float d = Flat(scene.At - YouAt).magnitude;
                if (d > 150 || Time.time > scene.Ends && (d > 40 || !InView(scene.At)) || Time.time - alarmAt < 1 && d < 40 && !InView(scene.At)) ClearScene();
                return;
            }
            if (fightDone < 0) return;
            if (InFight || Time.time - alarmAt < 20 || foes.Exists(f => f.Active)) return;
            if (Deployed || InTower || ShopIn != null || Time.time - fightDone > 220) { fightDone = -1; return; }
            float far = Flat(fightAt - YouAt).magnitude;
            if (Time.time - fightDone < 32 || far > 130 || far < 18 || InView(fightAt)) return;
            Corpse.Near(fightAt, 16, dead);
            fightDone = -1;
            if (dead.Count > 0) SetScene();
        }

        bool InView(Vector3 p) { var v = Rig.Cam.WorldToViewportPoint(p + Vector3.up); return v.z > 0 && v.z < 120 && v.x > -0.15f && v.x < 1.15f && v.y > -0.2f && v.y < 1.2f; }

        void ClearScene()
        {
            if (scene == null) return;
            foreach (var c in new[] { scene.Cruiser, scene.Van }) if (c != null) { Car.All.Remove(c); Destroy(c.gameObject); }
            Corpse.Clear(scene.At, 18);
            if (scene.Root != null) Destroy(scene.Root);
            scene = null;
        }

        static Material tapeMat;
        static Material Tape
        {
            get
            {
                if (tapeMat != null) return tapeMat;
                var t = new Texture2D(64, 16, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat, name = "Police tape" };
                for (int y = 0; y < 16; y++) for (int x = 0; x < 64; x++) t.SetPixel(x, y, Mathf.Repeat(x + y, 32) < 16 ? new Color(0.98f, 0.79f, 0.05f) : new Color(0.05f, 0.05f, 0.05f));
                t.Apply(true, true);
                tapeMat = new Material(Shapes.Mat(new Color(1, 1, 1), 0.45f)) { name = "Police tape", mainTexture = t }; tapeMat.SetFloat("_Cull", 0); tapeMat.doubleSidedGI = true;
                return tapeMat;
            }
        }

        void SetScene()
        {
            var mid = Vector3.zero; foreach (var p in dead) mid += p; mid /= dead.Count;
            scene = new Scene { At = mid, Ends = Time.time + 170, Root = new GameObject("Crime scene") };
            var root = scene.Root.transform; root.SetParent(Town.transform, false);
            float r = 2.6f; foreach (var p in dead) r = Mathf.Max(r, Flat(p - mid).magnitude + 1.6f); r = Mathf.Min(r, 6.5f);
            // Posts round the bodies with tape between them, sagging a little.
            var posts = new List<Vector3>(); var steel = Shapes.Mat(Shapes.Hex("#D8742A"), 0.4f);
            for (int i = 0; i < 7; i++) { var q = mid + Quaternion.Euler(0, i * 360f / 7 + 11, 0) * Vector3.forward * r; if (Town.Walkable(q)) posts.Add(new Vector3(q.x, SandFeet.Ground(q), q.z)); }
            foreach (var p in posts)
            {
                Shapes.Cylinder(root, p + Vector3.up * 0.5f, new Vector3(0.05f, 0.5f, 0.05f), steel, "Post");
                Shapes.Cylinder(root, p + Vector3.up * 0.03f, new Vector3(0.32f, 0.03f, 0.32f), Shapes.Mat(Shapes.Hex("#22242A"), 0.3f), "Foot");
            }
            for (int i = 0; i < posts.Count && posts.Count > 2; i++) Ribbon(root, posts[i] + Vector3.up * 0.93f, posts[(i + 1) % posts.Count] + Vector3.up * 0.93f);

            // A cruiser and an ambulance on the closest street.
            Town.Road road = null; float best = 26;
            foreach (var q in Town.Roads)
            {
                if (q.Highway || q.Sky || q.Mountain) continue;
                float along = q.Horizontal ? mid.x : mid.z, off = Mathf.Abs((q.Horizontal ? mid.z : mid.x) - q.At);
                if (along > q.From + 8 && along < q.To - 8 && off < best) { best = off; road = q; }
            }
            var stand = mid + Vector3.forward * (r + 0.8f);
            if (road != null)
            {
                Vector3 On(float along, float off) => road.Horizontal ? new Vector3(mid.x + along, 0, road.At + off) : new Vector3(road.At + off, 0, mid.z + along);
                float side = ((road.Horizontal ? mid.z : mid.x) >= road.At ? 1 : -1) * (road.Width / 2 - 1.5f), yaw = road.Horizontal ? 90 : 0;
                bool Free(Vector3 p) { if (FightMap.InCar(p, 2.2f)) return false; foreach (var d in dead) if (Flat(d - p).magnitude < 3.6f) return false; return true; }
                for (float a = r + 2.6f; a < 24 && scene.Cruiser == null; a += 1.5f) if (Free(On(a, side))) scene.Cruiser = Emergency(PoliceModel, "police", On(a, side), yaw + 12, out scene.Red, out scene.Blue);
                for (float a = r + 3.2f; a < 26 && scene.Van == null; a += 1.5f) if (Free(On(-a, side))) scene.Van = Emergency(AmbulanceModel, "van", On(-a, side), yaw + 180, out scene.Red2, out scene.Blue2);
                if (scene.Van != null) Stripes(scene.Van);
                stand = On(r + 1.2f, side * 0.4f);
            }
            // An officer writing it down, one keeping people back, and a medic on their knees.
            Avatar Person(string model, int top, int bottom, Vector3 at, Vector3 look, string name)
            {
                for (int i = 0; i < 8 && !Town.Walkable(at); i++) at = Vector3.MoveTowards(at, mid, 0.5f);
                var a = Avatar.Spawn(root, model, Random.Range(0, 6), Random.Range(0, 8), top, bottom, name); a.Mirror = true;
                a.transform.position = new Vector3(at.x, SandFeet.Ground(at), at.z); a.transform.rotation = Quaternion.LookRotation(Flat(look - at) + Vector3.forward * 1e-3f); a.Play("idle", false, true);
                return a;
            }
            var one = Person("Casual3_Male", 102, 102, stand, mid, "Officer"); ArmyKit.Hat(one, ArmyKit.Police); one.gameObject.AddComponent<PocketPet.Gesture>().Set(PocketPet.Gesture.Kind.Write);
            var two = Person("Casual3_Female", 102, 102, mid + Quaternion.Euler(0, 200, 0) * Vector3.forward * (r + 0.7f), mid + Quaternion.Euler(0, 200, 0) * Vector3.forward * (r + 6), "Officer"); ArmyKit.Hat(two, ArmyKit.Police); two.gameObject.AddComponent<PocketPet.Gesture>().Set(PocketPet.Gesture.Kind.Rest);
            var body = dead[0]; var medic = Person("Doctor_Female_Young", 0, 1, body + (Flat(mid - body).normalized + Vector3.right * 0.3f).normalized * 0.75f, body, "Medic");
            var pose = WoundPose.On(medic); pose.Now = WoundPose.Shape.Knee; pose.Arms = WoundPose.Hands.Brace; pose.Bend = 0.5f;
        }

        static readonly Car.Model AmbulanceModel = new Car.Model { Brand = "Maple", Name = "Ambulance", Kit = "van", Price = 0, TopSpeed = 22, Accel = 7, Paint = "#F4F4F0" };

        Car Emergency(Car.Model model, string kit, Vector3 at, float yaw, out Renderer red, out Renderer blue)
        {
            var car = Car.Spawn(Town.transform, model, at, yaw, kit); car.Ai = true;
            red = BlenderCar.Part(car.Body, "SirenR")?.GetComponent<Renderer>(); blue = BlenderCar.Part(car.Body, "SirenB")?.GetComponent<Renderer>();
            if (red != null && blue != null) return car;
            float roof = Catalog.LocalBounds(car.Body, car.Body).max.y;
            red = Shapes.RoundedBox(car.Body, new Vector3(-0.42f, roof + 0.07f, 0.7f), new Vector3(0.6f, 0.15f, 0.26f), SirenOff, "Red", false, 0.04f).GetComponent<Renderer>();
            blue = Shapes.RoundedBox(car.Body, new Vector3(0.42f, roof + 0.07f, 0.7f), new Vector3(0.6f, 0.15f, 0.26f), SirenOff, "Blue", false, 0.04f).GetComponent<Renderer>();
            return car;
        }

        /// A red band down both sides and a cross.
        static void Stripes(Car van)
        {
            var b = Catalog.LocalBounds(van.Body, van.Body); var red = Shapes.Mat(Shapes.Hex("#C8201E"), 0.5f);
            foreach (float s in new[] { -1f, 1f })
            {
                float x = s * (b.extents.x * 0.985f) + b.center.x;
                Shapes.Box(van.Body, new Vector3(x, b.min.y + b.size.y * 0.44f, b.center.z - b.size.z * 0.12f), new Vector3(0.012f, 0.16f, b.size.z * 0.62f), red, "Stripe");
                Shapes.Box(van.Body, new Vector3(x, b.min.y + b.size.y * 0.68f, b.center.z - b.size.z * 0.2f), new Vector3(0.012f, 0.42f, 0.14f), red, "Cross");
                Shapes.Box(van.Body, new Vector3(x, b.min.y + b.size.y * 0.68f, b.center.z - b.size.z * 0.2f), new Vector3(0.012f, 0.14f, 0.42f), red, "Cross");
            }
        }

        static void Ribbon(Transform root, Vector3 a, Vector3 b)
        {
            const int N = 8; var v = new Vector3[(N + 1) * 2]; var uv = new Vector2[v.Length]; var t = new int[N * 6]; float len = (b - a).magnitude;
            for (int i = 0; i <= N; i++)
            {
                float k = i / (float)N; var p = Vector3.Lerp(a, b, k) + Vector3.down * 0.13f * 4 * k * (1 - k) + Vector3.Cross(Vector3.up, (b - a).normalized) * Mathf.Sin(k * 9) * 0.012f;
                v[i * 2] = p - Vector3.up * 0.038f; v[i * 2 + 1] = p + Vector3.up * 0.038f; uv[i * 2] = new Vector2(k * len * 3, 0); uv[i * 2 + 1] = new Vector2(k * len * 3, 1);
                if (i < N) { int q = i * 6, w = i * 2; t[q] = w; t[q + 1] = w + 1; t[q + 2] = w + 2; t[q + 3] = w + 1; t[q + 4] = w + 3; t[q + 5] = w + 2; }
            }
            var m = new Mesh { name = "Tape", vertices = v, uv = uv, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds();
            var go = new GameObject("Police tape"); go.transform.SetParent(root, true); go.transform.position = Vector3.zero;
            go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = Tape; go.AddComponent<OwnMesh>();
        }
    }

    /// Throws its own shape away with it.
    public class OwnMesh : MonoBehaviour { void OnDestroy() { var f = GetComponent<MeshFilter>(); if (f != null && f.sharedMesh != null) Destroy(f.sharedMesh); } }
}
