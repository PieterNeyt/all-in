using UnityEditor;
using UnityEngine;
using static SoundKit;

// The storm outside. As long as EventRules says that he hears nothing.
public static class ThunderSound
{
    const float Length = EventRules.RollsTo - EventRules.RollsFrom;

    [MenuItem("Hotel/Night/Thunder")]
    static void Again() => Debug.Log(Make("Thunder"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Thunder", 0.75f, () => InRoom(Roll(), Length, 5f, 0.5f));
        return batch.Report;
    }

    // It tears first, then a blow, and then it rolls away behind the hills.
    static float[] Roll()
    {
        float[] sound = Empty(Length);
        for (float at = 0f; at < 0.35f; at += R(0.012f, 0.05f)) Burst(sound, at, R(700f, 2600f), 0.8f, R(40f, 90f), R(0.2f, 0.5f));
        Thud(sound, 0.32f, R(38f, 46f), 2.2f, 1.6f);
        float seed = R(0f, 6f);
        Hiss(sound, 0.25f, Length - 0.3f, t => (Mathf.Lerp(190f, 62f, Mathf.Sqrt(t)), 0.7f, 3.2f * Mathf.Min(1f, t * 25f) * Mathf.Pow(1f - t, 1.1f) * (0.35f + 0.9f * Drift(t * 0.9f, seed))));
        for (float at = R(0.9f, 1.4f); at < Length - 1.5f; at += R(0.6f, 1.3f)) Thud(sound, at, R(32f, 52f), R(2.5f, 4f), R(0.35f, 0.9f) * (1f - at / Length));
        return sound;
    }
}
