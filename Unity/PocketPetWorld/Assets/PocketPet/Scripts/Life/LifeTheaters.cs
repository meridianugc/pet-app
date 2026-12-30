using UnityEngine;

namespace PocketPet
{
    /// The sound and weather of each theater: wind in the spruces and falling snow at Kessel,
    /// birds by day and crickets by night at Tamaru. All real recordings (Resources/PocketPet/Places).
    public partial class Life
    {
        AudioSource theaterSound;
        string theaterClip;
        ParticleSystem theaterSnow;

        void TheaterTick()
        {
            bool on = Deployed && deployMap != null && deployMap.Id.StartsWith("deploy") && !InJet;
            int th = on ? deployMap.Theme : -1;
            string want = OnContract ? "pines" : th == 1 ? "pines" : th == 2 ? (darkness > 0.5f ? "crickets" : "birds") : null;
            if (want != theaterClip)
            {
                theaterClip = want;
                if (theaterSound == null) { theaterSound = gameObject.AddComponent<AudioSource>(); theaterSound.loop = true; theaterSound.spatialBlend = 0; }
                theaterSound.Stop();
                if (want != null)
                {
                    theaterSound.clip = Resources.Load<AudioClip>("PocketPet/Places/" + want);
                    theaterSound.volume = want == "pines" ? 0.45f : 0.35f;
                    if (theaterSound.clip != null) theaterSound.Play();
                }
            }
            bool snow = th == 1;
            if (snow && theaterSnow == null)
            {
                var go = new GameObject("Snowfall");
                theaterSnow = go.AddComponent<ParticleSystem>();
                theaterSnow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = theaterSnow.main; main.loop = true; main.startLifetime = 7; main.startSpeed = 0.6f; main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.11f);
                main.startColor = new Color(1, 1, 1, 0.9f); main.gravityModifier = 0.04f; main.maxParticles = 1500; main.simulationSpace = ParticleSystemSimulationSpace.World;
                var em = theaterSnow.emission; em.rateOverTime = 220;
                var sh = theaterSnow.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(46, 1, 46);
                var noise = theaterSnow.noise; noise.enabled = true; noise.strength = 0.5f; noise.frequency = 0.3f;
                var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.transform.rotation = Quaternion.Euler(0, 0, 0);
            }
            if (theaterSnow != null)
            {
                if (snow && !theaterSnow.isPlaying) theaterSnow.Play();
                if (!snow && theaterSnow.isPlaying) theaterSnow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                if (snow && Rig.Cam != null) theaterSnow.transform.position = Rig.Cam.transform.position + Rig.Cam.transform.forward * 12 + Vector3.up * 11;
            }
        }
    }
}
