namespace UnityEngine
{
    // The four that NoteCounter uses, as Unity describes them.
    public static class Mathf
    {
        public static float Abs(float a) => System.Math.Abs(a);
        public static float Sign(float a) => a >= 0f ? 1f : -1f;
        public static float MoveTowards(float a, float to, float most) => Abs(to - a) <= most ? to : a + Sign(to - a) * most;
        public static float DeltaAngle(float a, float b)
        {
            float d = (b - a) % 360f;
            return d > 180f ? d - 360f : d < -180f ? d + 360f : d;
        }
    }
}
