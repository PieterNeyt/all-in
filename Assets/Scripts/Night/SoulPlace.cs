using UnityEngine;

// The cage of the soul, in its own space: the origin on the floor below its middle, z into the room. SoulCageModel makes it like this and SoulCage moves it.
public static class SoulPlace
{
    public const int Bars = 12, Hoops = 4, PerPull = 4;
    // Where its floor is, how high it is from there, where the hips of the soul are, and where the chain hangs from.
    public const float Base = 0.5f, High = 1.78f, Hips = 1.02f, Hook = 5.45f;
    const float Shoulder = 1.12f, Narrow = 0.4f, Belly = 0.46f, Top = 0.055f;
    public static readonly float[] HoopHigh = { 0.3f, 0.7f, 1.1f, 1.42f };

    // From the middle to a bar, at a height above the floor of the cage.
    public static float Wide(float high)
    {
        if (high <= Shoulder) return Mathf.Lerp(Narrow, Belly, Mathf.Sin(high / Shoulder * Mathf.PI * 0.5f));
        float up = Mathf.Clamp01((high - Shoulder) / (High - Shoulder));
        return Mathf.Max(Top, Belly * Mathf.Sqrt(Mathf.Max(0f, 1f - up * up)));
    }

    // In degrees; none of them stands right in the middle of the front.
    public static float BarAt(int bar) => (bar + 0.5f) * 360f / Bars;

    public static Vector3 On(float degrees, float high, float over = 0f)
    {
        float wide = Wide(high) + over;
        return new Vector3(Mathf.Sin(degrees * Mathf.Deg2Rad) * wide, Base + high, Mathf.Cos(degrees * Mathf.Deg2Rad) * wide);
    }

    // The same place as GeraldPose wants it: he is moved in the space of the window that he was made for, at size 1 and in the middle of the cage.
    public static Vector3 InWindow(Vector3 inCage) => inCage - Vector3.up * Hips + GeraldHips;
    // GeraldShop.Hips.
    public static readonly Vector3 GeraldHips = new Vector3(0.02f, 0.96f, -0.47f);
}
