using UnityEngine;

namespace PocketPet
{
    /// What the suit can come down on: a picture from straight above of the 24 m round it (GunProbe), so a roof, a
    /// billboard walk or a parked truck is exactly as high as it's drawn. Asked for again as it moves.
    public class SuitDeck
    {
        const int N = 192; const float Half = 12, Over = 2.6f, Under = 46, Cell = Half * 2 / N, Deep = -9999;
        float[] high; Vector3 mid; float takenAt = -99, askedAt = -99; int turn;

        public bool Knows(Vector3 p, float round = 0.6f, float old = 3) => high != null && Time.time - takenAt < old && Mathf.Abs(p.x - mid.x) < Half - round && Mathf.Abs(p.z - mid.z) < Half - round && p.y - mid.y < 8 && mid.y - p.y < Under - 6;

        public void Look(Vector3 p, Vector3 v)
        {
            if (Time.time - askedAt < 0.2f || askedAt > takenAt && Time.time - askedAt < 0.8f) return;
            var at = p + new Vector3(Mathf.Clamp(v.x * 0.35f, -8, 8), 0, Mathf.Clamp(v.z * 0.35f, -8, 8)); if (Knows(p, 6, 1) && Mathf.Abs(p.y - mid.y) < 3) return;
            int mine = ++turn; float now = Time.time;
            if (!GunProbe.FromAbove(at, Half, p.y + Over, p.y - Under, look =>
            {
                if (mine != turn) return; var h = look.Far; float top = look.Origin.y; for (int i = 0; i < h.Length; i++) h[i] = h[i] < 0 ? Deep : top - h[i];
                high = h; mid = new Vector3(at.x, p.y, at.z); takenAt = Time.time;
            })) return;
            askedAt = now;
        }

        public float At(float x, float z)
        {
            int i = Mathf.FloorToInt((x - mid.x + Half) / Cell), j = Mathf.FloorToInt((z - mid.z + Half) / Cell);
            return high == null || i < 0 || j < 0 || i >= N || j >= N ? Deep : high[j * N + i];
        }

        /// The height under both feet: the middle of nine looks, so a cable or a seam doesn't count.
        public float Floor(Vector3 p)
        {
            for (int k = 0, a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) nine[k++] = At(p.x + a * 0.17f, p.z + b * 0.17f);
            System.Array.Sort(nine); return nine[4];
        }
        readonly float[] nine = new float[9];
    }
}
