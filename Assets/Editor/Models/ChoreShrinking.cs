using UnityEngine;
using static ChoreParts;
using static Stonework;

// For the task of the shrinking corridor: two frames of boards, one before each wall, that two backs push apart.
public static class ChoreShrinking
{
    public const string Frame = "Chore push frame";
    // Along the corridor. Its origin is on the floor in the middle.
    public const float FrameZ = 1.5f;
    // From the wall to a frame, and from the middle of its timber to the side where a back leans.
    const float RibIn = 0.38f;
    public const float Front = 0.08f;

    static readonly Paint Plaster = Paint.Of("#8f8d86", 0.1f).With(Pattern.Plaster, "#5a564e", 1f);

    public static float HalfAt(float z) => Mathf.Lerp(2.6f, 1.1f, Mathf.InverseLerp(-5f, 5.7f, z));
    public static float HighAt(float z) => Mathf.Lerp(5f, 2.5f, Mathf.InverseLerp(-5f, 5.7f, z));

    public static GameObject[] All() => new[] { FrameModel() };

    static GameObject FrameModel()
    {
        var model = new Model(Frame);
        float half = HalfAt(FrameZ), high = HighAt(FrameZ), x = half - RibIn;
        foreach (float side in Sides)
        {
            string name = side < 0f ? "Left" : "Right";
            var s = new Sculpt();
            // The middle of the timber is the origin along x; what is behind it bulges with the wall.
            s.Box(Oak, V(0f, high / 2f - 0.05f, 0f), V(0.08f, high / 2f - 0.07f, 0.1f), 0.014f);
            for (int i = 0; i < 9; i++)
            {
                float y = 0.2f + i * 0.34f, tilt = 7f * (Own(V(i, side, 0f), 233) - 0.5f), away = 0.09f + 0.03f * Own(V(i, side, 1f), 234);
                if (y > high - 0.2f) continue;
                s.Box(i % 3 == 1 ? Old : Oak.Times(0.8f), V(side * away, y, 0.03f * Mathf.Sin(i * 2f)), V(0.016f, 0.13f, 0.52f + 0.07f * Own(V(i, side, 2f), 235)), 0.006f, Quaternion.Euler(tilt, side * 3f * Mathf.Sin(i * 1.7f), 0f));
                foreach (float z in Sides) Bolt(s, V(side * (away - 0.016f), y, z * 0.42f), V(-side, 0f, 0f), 0.009f);
            }
            // Plaster that came along.
            for (int i = 0; i < 7; i++) s.Box(Plaster, V(side * (0.15f + 0.02f * (i % 3)), 0.35f + i * 0.42f, 0.3f * Mathf.Sin(i * 2.6f)), V(0.03f, 0.17f, 0.24f), 0.02f, Quaternion.Euler(12f * Mathf.Sin(i * 1.3f), side * 6f * Mathf.Cos(i * 2f), 0f));
            model.Part(name + " rib", null, V(side * x, 0f, 0f), s);

        }
        return model.Save();
    }
}
