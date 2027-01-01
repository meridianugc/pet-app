namespace PocketPet
{
    /// The largest or smallest of three or four numbers. Unity's own makes a new list for every call with more than two,
    /// and the mountain heights ask millions of times: that had script memory cleaned some 200 times a launch.
    public static class Num
    {
        public static float Max(float a, float b, float c) { float m = a > b ? a : b; return m > c ? m : c; }
        public static float Min(float a, float b, float c) { float m = a < b ? a : b; return m < c ? m : c; }
        public static float Max(float a, float b, float c, float d) { float m = Max(a, b, c); return m > d ? m : d; }
        public static float Min(float a, float b, float c, float d) { float m = Min(a, b, c); return m < d ? m : d; }
        public static int Max(int a, int b, int c) { int m = a > b ? a : b; return m > c ? m : c; }
        public static int Min(int a, int b, int c) { int m = a < b ? a : b; return m < c ? m : c; }
        public static int Max(int a, int b, int c, int d) { int m = Max(a, b, c); return m > d ? m : d; }
        public static int Min(int a, int b, int c, int d) { int m = Min(a, b, c); return m < d ? m : d; }
    }
}
