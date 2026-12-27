using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Fighting from a car, and what bullets do to one. You lean out the window and shoot while you drive, or duck
    /// behind the dash. Tires go flat, drivers get hit, engines smoke, then burn, then the whole thing blows up.
    public partial class Life
    {
        class CarHurt { public float Hp = 100, BlowAt = -1, SparkAt; public int Flat; public float Pull; public bool Driver, Mine; public Flames.Blaze Smoke, Burn; }

        readonly Dictionary<Car, CarHurt> hurtCars = new Dictionary<Car, CarHurt>();
        readonly List<(GameObject go, Rect solid, float until)> wrecks = new List<(GameObject, Rect, float)>();
        readonly List<(Car car, float until)> parkedAway = new List<(Car, float)>();
        bool windowOut, windowFire, ducked; Avatar gunner; GameObject gunnerGun; int gunnerKind = -1; float windowAt; Vector3 windowGoal;
        RectTransform windowUi; Image windowFireImg, duckImg, engineImg, engineRing; Foe windowFoe;

        CarHurt HurtOf(Car c) { if (!hurtCars.TryGetValue(c, out var h)) hurtCars[c] = h = new CarHurt(); return h; }

        // ---------- Bullets into cars ----------

        void CarShot(FightMap.Hit w, float dmg, bool mine)
        {
            var c = w.Car; var h = HurtOf(c); var q = c.transform.InverseTransformPoint(w.Point);
            if (w.Part == FightMap.CarPart.Wheel)
            {
                int k = 1 << ((q.x > 0 ? 1 : 0) + (q.z > 0 ? 2 : 0)); if ((h.Flat & k) == 0 && dmg > 6) { h.Flat |= k; h.Pull = Mathf.Clamp(h.Pull + (q.x > 0 ? 0.16f : -0.16f), -0.3f, 0.3f); Sfx("bang_flash", 0.22f * Mathf.Clamp01(1.1f - (w.Point - MePos).magnitude / 50)); Bullets.Burst(w.Point, w.Normal, -w.Normal, Bullets.Kind.Soft, 1.6f); if (c == MyCar && InCar) Toast("They shot out a tire! It pulls to one side.", true); }
                return;
            }
            var cr = cruisers.Find(x => x.Car == c);
            if (w.Part == FightMap.CarPart.Glass && mine && cr != null && !h.Driver && !cr.Deployed && Random.value < 0.4f)
            {
                h.Driver = true; Gore.Hit(w.Point - w.Normal * 0.3f, -w.Normal, 0, 1); hitShownAt = Time.unscaledTime; hitKill = true; TrainAim(6);
                Save.wanted = Mathf.Min(5, Save.wanted + 1); Hud.Say("Driver down!", Color.white, 1.4f);
            }
            HurtCar(c, dmg * (w.Part == FightMap.CarPart.Engine ? 0.42f : 0.09f), mine);
        }

        void HurtCar(Car c, float dmg, bool mine)
        {
            if (c == null || c.Spec != null && c.Spec.Bike || scene != null && (c == scene.Cruiser || c == scene.Van)) return;
            var h = HurtOf(c); if (h.BlowAt > 0 && dmg < 40) return;
            h.Hp -= dmg; h.Mine |= mine && c != MyCar; if (mine && dmg > 3) hitShownAt = Time.unscaledTime;
            var hood = c.transform.TransformPoint(new Vector3(0, FightMap.HeightOf(c) * 0.6f, c.Length * 0.36f));
            if (h.Hp < 50 && h.Smoke == null) h.Smoke = Flames.Burn(hood, 0.5f, 600, true, c.transform);
            if (h.Hp < 20 && h.Burn == null)
            {
                h.Burn = Flames.Burn(hood, 0.6f, 600, false, c.transform); h.BlowAt = Time.time + Random.Range(6f, 8.5f);
                if (c == MyCar && InCar) { Hud.Say("It's going to blow! Get out!", Hud.Coral, 3); Buzz(); }
            }
            if (h.Hp <= -45) h.BlowAt = Mathf.Min(h.BlowAt, Time.time + 0.15f);
        }

        void CarHurtTick(float dt)
        {
            foreach (var kv in new List<KeyValuePair<Car, CarHurt>>(hurtCars))
            {
                var c = kv.Key; var h = kv.Value; if (c == null) { hurtCars.Remove(c); continue; }
                if (h.Flat != 0 && Mathf.Abs(c.Speed) > 6 && Time.time > h.SparkAt)
                {
                    h.SparkAt = Time.time + 0.09f;
                    for (int k = 0; k < 4; k++) if ((h.Flat & 1 << k) != 0) { var at = c.transform.TransformPoint(new Vector3((k & 1) != 0 ? c.Width * 0.44f : -c.Width * 0.44f, 0.06f, (k & 2) != 0 ? c.Length * 0.31f : -c.Length * 0.31f)); Bullets.Burst(at, Vector3.up, c.transform.forward, Bullets.Kind.Metal, 0.35f); }
                }
                if (h.BlowAt > 0 && Time.time >= h.BlowAt) BlowCar(c);
            }
            for (int i = wrecks.Count - 1; i >= 0; i--)
            {
                var (go, solid, until) = wrecks[i];
                if (go != null && (Time.time < until || InView(go.transform.position) && Flat(go.transform.position - MePos).magnitude < 80)) continue;
                Car.Solids.Remove(solid); Town.Solids.Remove(solid); if (go != null) Destroy(go); wrecks.RemoveAt(i);
            }
            for (int i = parkedAway.Count - 1; i >= 0; i--)
            {
                var (car, until) = parkedAway[i]; if (car != null && (Time.time < until || InView(car.transform.position))) continue;
                if (car != null) car.gameObject.SetActive(true); parkedAway.RemoveAt(i);
            }
        }

        static Material burnt, gone;

        /// It goes up. What's left is a black shell that burns for a while.
        void BlowCar(Car c)
        {
            hurtCars.TryGetValue(c, out var h); hurtCars.Remove(c); if (h != null) { if (h.Smoke != null) Destroy(h.Smoke.gameObject); if (h.Burn != null) Destroy(h.Burn.gameObject); }
            var t = c.transform; var at = t.position; float w = c.Width, l = c.Length; bool mineCar = c == MyCar, inside = mineCar && InCar;
            burnt ??= Shapes.Mat(Shapes.Hex("#17140F"), 0.08f); gone ??= new Material(Resources.Load<Shader>("PocketPet/BloodPool")) { name = "Blown out" };      // a pool that never grew draws nothing at all
            var shell = new GameObject("Burnt out car"); shell.transform.SetPositionAndRotation(at, t.rotation); shell.transform.SetParent(Town.transform, true);
            var copy = Instantiate(c.Body.gameObject, shell.transform); copy.transform.SetPositionAndRotation(c.Body.position, c.Body.rotation); copy.transform.localScale = c.Body.localScale;
            foreach (var b in copy.GetComponentsInChildren<MonoBehaviour>()) Destroy(b);
            foreach (var x in copy.GetComponentsInChildren<Light>()) Destroy(x); foreach (var x in copy.GetComponentsInChildren<ParticleSystem>()) Destroy(x.gameObject); foreach (var x in copy.GetComponentsInChildren<AudioSource>()) Destroy(x); foreach (var x in copy.GetComponentsInChildren<Collider>()) Destroy(x);
            foreach (var r in copy.GetComponentsInChildren<Renderer>()) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) { bool glass = m[i] != null && m[i].name.ToLowerInvariant().Contains("glass"); m[i] = glass ? gone : burnt; } r.sharedMaterials = m; }
            copy.transform.localPosition += Vector3.down * 0.11f; copy.transform.localRotation *= Quaternion.Euler(1.5f, 0, Random.Range(-2.5f, 2.5f));      // down on its rims
            var way = Quaternion.Euler(0, t.eulerAngles.y, 0); float hx = Mathf.Abs((way * Vector3.right).x) * w / 2 + Mathf.Abs((way * Vector3.forward).x) * l / 2, hz = Mathf.Abs((way * Vector3.right).z) * w / 2 + Mathf.Abs((way * Vector3.forward).z) * l / 2;
            var solid = new Rect(at.x - hx * 0.9f, at.z - hz * 0.9f, hx * 1.8f, hz * 1.8f); Car.Solids.Add(solid);
            wrecks.Add((shell, solid, Time.time + 100)); Flames.Burn(at + Vector3.up * 0.7f, 1.2f, 28, false, shell.transform);

            var cr = cruisers.Find(x => x.Car == c);
            if (cr != null) { cruisers.Remove(cr); Car.All.Remove(c); Destroy(c.gameObject); }
            else if (!mineCar) { c.gameObject.SetActive(false); parkedAway.Add((c, Time.time + 130)); }
            else if (!inside) TotalMine();
            else { MyCar.Stop(); WindowIn(); ExitCar(); if (!InCar) TotalMine(); Save.hp = Mathf.Min(Save.hp, 30); }
            Blow(at + Vector3.up * 0.8f, 9.5f, 170, h != null && h.Mine, 1.6f);
        }

        /// Yours is gone. The insurance brings the same car back to where you keep it.
        void TotalMine()
        {
            if (superOut || boating || riding || renting || boosting || testing) return;
            int bill = Mathf.Clamp(MyCar.Spec.Price / 40, 250, 2500); Save.billsDue += bill;
            Car.All.Remove(MyCar); Destroy(MyCar.gameObject); SpawnMyCar();
            Toast("Your car is a wreck. The insurance is bringing it back home for $" + bill.ToString("N0") + " on your bills.", true);
        }

        /// What damage does to how yours drives.
        void HurtDriving()
        {
            if (MyCar == null || !hurtCars.TryGetValue(MyCar, out var h)) return;
            int flats = 0; for (int k = 0; k < 4; k++) if ((h.Flat & 1 << k) != 0) flats++;
            if (flats > 0) { MyCar.Steer = Mathf.Clamp(MyCar.Steer + h.Pull * Mathf.Clamp01(Mathf.Abs(MyCar.Speed) / 8) + Mathf.Sin(Time.time * 9) * 0.03f * flats, -1, 1); if (MyCar.Speed > 17 - flats * 2.5f) MyCar.Throttle = 0; MyCar.Nitro = false; }
            if (h.Hp < 50 && MyCar.Speed > 20) MyCar.Throttle *= 0.4f;
        }

        bool RepairAction(out string text, out System.Action act)
        {
            text = null; act = null;
            if (MyCar == null || InFight || !hurtCars.TryGetValue(MyCar, out var h) || h.BlowAt > 0 || h.Flat == 0 && h.Hp > 70 || Mathf.Abs(MyCar.Speed) > 0.6f) return false;
            text = "Roadside repair  ·  $120"; act = () => { if (!CanBuy(Save, 120)) { Toast("A roadside repair costs $120.", true); return; } Spend(120, "Repair"); MendMine(); Sfx("ui_confirmation_002", 0.5f); }; return true;
        }

        void MendMine() { if (MyCar != null && hurtCars.TryGetValue(MyCar, out var h)) { if (h.Smoke != null) h.Smoke.Ends = 0; if (h.Burn != null) h.Burn.Ends = 0; hurtCars.Remove(MyCar); } }

        // ---------- Out the window ----------

        int WindowGun()
        {
            bool Fits(int g) => g >= 0 && Save.guns.Contains(g) && (Arms.Guns[g].Type == Arms.Pistol || Arms.Guns[g].Type == Arms.Revolver || Arms.Guns[g].Type == Arms.Smg);
            if (Fits(Save.gun)) return Save.gun;
            return Save.guns.Find(g => Fits(g)) is int k && Fits(k) ? k : -1;
        }

        void WindowIn() { windowOut = windowFire = false; if (gunner != null) { Destroy(gunner.gameObject); gunner = null; } if (gunnerGun != null) { Destroy(gunnerGun); gunnerGun = null; } gunnerKind = -1; }

        void WindowTick(float dt)
        {
            CarHurtTick(dt);
            bool can = InCar && MyCar != null && !MyCar.Spec.Bike && Dash != null && !StripOn && !SlideOn && !GpOn && !boating && !Hud.Busy && !testing && (Save.permit | Save.dealOn | StoryOn);
            int g = can ? WindowGun() : -1; bool trouble = can && (Save.wanted > 0 || Hounded || wheels.Exists(x => x.Fleeing) || foes.Exists(f => f.Active && !f.Calm && Flat(f.Pos - MyCar.transform.position).magnitude < 60));
            bool show = can && (g >= 0 && (trouble || windowOut) || trouble);
            if (windowUi == null) { if (!show) return; SetUpWindowHud(); }
            Show(windowUi, show);
            if (!show || g < 0) { if (windowOut) WindowIn(); if (!show) { ducked = false; return; } }
            Show(windowFireImg, g >= 0); Show(duckImg, trouble); duckImg.color = ducked ? HudOn : HudDark;
            float hp = hurtCars.TryGetValue(MyCar, out var h) ? Mathf.Clamp01(h.Hp / 100) : 1; engineRing.fillAmount = hp; engineRing.color = hp > 0.5f ? Shapes.Hex("#3DDC97") : hp > 0.2f ? Shapes.Hex("#FFC93C") : Shapes.Hex("#FF5A4E");
            if (!windowOut) { return; }
            if (Time.time - windowAt > 14 && !trouble) { WindowIn(); return; }

            // You, half out of the driver's window.
            var car = MyCar.transform; var cam = Rig.Cam.transform; var from = cam.position + cam.forward * (Vector3.Dot(car.position - cam.position, cam.forward) + MyCar.Length * 0.5f);
            var dir = cam.forward; var goal = from + dir * 80; windowFoe = null; bool onSomething = false;
            if (FightMap.Ray(from, dir, 80, out var wall, true, true, MyCar)) { goal = wall.Point; onSomething = wall.Car != null && cruisers.Exists(x => x.Car == wall.Car); }
            // A thumb is on the wheel, so the aim leans toward whoever is near the middle.
            float best = 9;
            void Try(Vector3 p, Foe f) { var to = p - cam.position; if (to.magnitude > 60) return; float a = Vector3.Angle(dir, to); if (a < best && FightMap.Clear(car.position + Vector3.up * 1.4f, p)) { best = a; goal = p; windowFoe = f; onSomething = true; } }
            foreach (var f in foes) if (f.Active && !f.Calm) Try(BodyParts.Of(f.Body).Chest, f);
            if (windowFoe == null) foreach (var c in cruisers) if (c.Car != null && c.Leave < 0) { var t = c.Car.transform; for (int s = -1; s <= 1; s += 2) Try(t.TransformPoint(new Vector3(s * c.Car.Width * 0.49f, 0.34f, c.Car.Length * 0.31f)), null); Try(t.TransformPoint(new Vector3(0, FightMap.HeightOf(c.Car) * 0.8f, c.Car.Length * 0.12f)), null); }

            if (windowFoe == null) { foreach (var x in hounds) if (x.Car != null && !x.Out) Try(x.Pos + Vector3.up * 0.95f, null); foreach (var x in wheels) if (x.Fleeing && x.Car != null) Try(x.Car.transform.TransformPoint(new Vector3(0, 0.45f, -x.Car.Length * 0.45f)), null); }
            if (Shooting && Rig.Mode == CameraRig.View.Scope) goal = windowGoal; else windowGoal = goal;      // a test picture from the side doesn't turn them round
            if (gunner == null) { var me = You.Look; gunner = Avatar.Spawn(car, me.Model, me.Skin, me.Hair, me.Top, me.Bottom, "You, out the window"); gunner.Play("idle", true, true); gunner.gameObject.AddComponent<NoLegs>().Body = gunner; }
            gunner.gameObject.SetActive(!ducked);
            gunner.transform.position = car.TransformPoint(new Vector3(-MyCar.Width * 0.38f, FightMap.HeightOf(MyCar) * 0.62f - 1.14f, MyCar.Length * 0.02f)); var look = Flat(goal - gunner.transform.position);
            if (look.sqrMagnitude > 0.1f) gunner.transform.rotation = Quaternion.LookRotation(look);
            if (gunnerKind != g || gunnerGun == null) { if (gunnerGun != null) Destroy(gunnerGun); gunnerGun = Arms.Make(Town.transform, g); var hold = gunnerGun.AddComponent<GunHold>(); hold.Hand = gunner.Hand; hold.Owner = gunner.transform; hold.Solo = true; gunnerKind = g; if (Silenced(g)) FitSilencer(gunnerGun, g); }
            gunnerGun.SetActive(!ducked); var gh = gunnerGun.GetComponent<GunHold>(); gh.Raise = 1; var rise = goal - (gunner.transform.position + Vector3.up * GunHeight); gh.Pitch = Mathf.Clamp(-Mathf.Atan2(rise.y, Mathf.Max(0.5f, Flat(rise).magnitude)) * Mathf.Rad2Deg, -45, 40);

            if (!cross.gameObject.activeSelf) cross.gameObject.SetActive(true); crossDot.color = onSomething ? Shapes.Hex("#FF5A4E") : Color.white;
            for (int i = 0; i < 4; i++) { arms[i].color = onSomething ? Shapes.Hex("#FF5A4E") : Color.white; arms[i].rectTransform.anchoredPosition = Quaternion.Euler(0, 0, i * 90) * new Vector3(0, 15); float a = Mathf.Clamp01(1 - (Time.unscaledTime - hitShownAt - 0.12f) / 0.16f); ticks[i].color = hitKill ? new Color(1, 0.3f, 0.25f, a) : new Color(1, 1, 1, a); ticks[i].rectTransform.anchoredPosition = Quaternion.Euler(0, 0, 45 + i * 90) * new Vector3(0, 16); }
            if (windowFire && !ducked) WindowShot(g, goal);
        }

        void WindowShot(int g, Vector3 goal)
        {
            var gun = Arms.Guns[g]; if (Time.time < nextShot || Save.ammo[gun.Ammo] <= 0) { if (Save.ammo[gun.Ammo] <= 0 && Time.time > nextShot) { nextShot = Time.time + 0.4f; PlayClip(Arms.Sound("empty"), 0.6f); } return; }
            nextShot = Time.time + gun.Rate * 1.15f; Save.ammo[gun.Ammo]--; windowAt = lastShotAt = Time.time; quietShot = Silenced(g);
            var start = Muzzle(gunnerGun, gunner.transform.position + Vector3.up * 1.35f); struck.Clear(); shotPasserby = null; int none = -1; lastShotFrom = start; lastShotPower = GorePower(gun);
            var end = Fly(start, Stray((goal - start).normalized, 1.1f + Mathf.Abs(MyCar.Speed) * 0.09f + (1 - gun.Accuracy) * 1.6f), gun, gun.Damage, null, MyCar, null, true, ref none);
            Shot(start, end, gun, true); gunnerGun.GetComponent<GunHold>().Fired(0.7f); Bullets.Case(gunnerGun.GetComponent<GunHold>().Port, gunnerGun.transform.right, false);
            foreach (var kv in new List<KeyValuePair<Foe, (float dmg, Vector3 at, BodyParts.Part part, int side)>>(struck)) { if (!foes.Contains(kv.Key)) continue; hitSide = kv.Value.side; yourShot = true; HitFoe(kv.Key, kv.Value.dmg, kv.Value.at, kv.Value.part); yourShot = false; hitShownAt = Time.unscaledTime; hitKill = !kv.Key.Active; }
            HitPasserby(gun);
            if (raidStage == 2 && foes.Exists(f => f.Raid)) { raidStage = 3; raidStageAt = Time.time; }
            if (quietShot) { Noise(start, QuietReach(gun), 0, true); Witnessed(MePos, QuietReach(gun) * 0.8f, true); } else { firedAt = Time.time; Alarm(start); LoudShot(start, true); if (Save.wanted > 0 || AnybodyHears(MePos)) ShotsFired(); }
            quietShot = false;
        }

        void WindowLean() { ducked = false; if (windowOut) return; windowOut = true; windowAt = Time.time; Sfx("rack", 0.3f); }

        void SetUpWindowHud()
        {
            // Under the steering thumb, so the other one stays on the gas. A touch leans you out of the window and shoots.
            windowUi = Ui.Rect("Car fight", Hud.Safe); Ui.Stretch(windowUi); windowUi.SetAsFirstSibling();
            Hud.RoundButton(windowUi, "crosshair", Shapes.Hex("#E2463A"), Color.white, 120, null, out windowFireImg); AtLeft(windowFireImg, 175, 478, 60); Hud.AddCaption(windowFireImg.transform, "Fire");
            var hold = windowFireImg.gameObject.AddComponent<HoldButton>(); hold.Changed = v => { windowFire = v; if (v) WindowLean(); }; hold.Dragged = Rig.LookBy;
            Hud.RoundButton(windowUi, "crouch", HudDark, Color.white, 96, () => { ducked = !ducked; }, out duckImg); AtLeft(duckImg, 345, 330, 48); Hud.AddCaption(duckImg.transform, "Duck");
            Dash.KeepOff.Add(windowFireImg.rectTransform); Dash.KeepOff.Add(duckImg.rectTransform);
            engineImg = RoundPart("Engine", windowUi, HudDark, 74, Vector2.zero); Ui.Place(engineImg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(232, -118), new Vector2(74, 74));
            var pic = RoundPart("Car", engineImg.transform, Color.white, 38, Vector2.zero); pic.sprite = Icons.Get("car"); engineRing = RingPart("Health", engineImg.transform, HudOn, 74, 0.1f);
        }
    }

    /// Whoever leans out of a window keeps their legs in the car.
    public class NoLegs : MonoBehaviour
    {
        public Avatar Body; Transform bound; readonly System.Collections.Generic.List<Transform> legs = new System.Collections.Generic.List<Transform>();

        void LateUpdate()
        {
            if (Body == null || Body.Body == null) return;
            if (bound != Body.Body) { bound = Body.Body; legs.Clear(); foreach (var t in bound.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("UpperLeg.")) legs.Add(t); }
            foreach (var l in legs) if (l != null) l.localScale = Vector3.one * 0.001f;
        }
    }
}
