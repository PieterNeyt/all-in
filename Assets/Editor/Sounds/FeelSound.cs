using UnityEditor;
using UnityEngine;
using static SoundKit;

// Glass and iron that answer his steps: many small touches that die out, never one clear stroke, so that nobody takes them for a bell or a clock.
public static class FeelSound
{
    [MenuItem("Hotel/Parts/Feel sounds")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Glass trembles", 0.35f, () => InRoom(Glasses(), 2.2f, 1.1f, 0.2f));
        batch.Four("Iron trembles", 0.35f, () => InRoom(Links(), 2f, 1.2f, 0.2f));
        return batch.Report;
    }

    // Two or three glasses that stand against each other.
    static float[] Glasses()
    {
        float[] sound = Empty(1.8f);
        float[] tones = { R(1750f, 2100f), R(2350f, 2800f), R(3100f, 3700f) };
        for (float at = 0.005f, size = 1f; at < 0.85f; at += R(0.035f, 0.075f), size *= R(0.78f, 0.95f))
        {
            float tone = tones[(int)R(0f, 2.99f)], hit = size * R(0.4f, 1f);
            foreach ((float part, float faster, float loud) in new[] { (1f, 1f, 0.6f), (2.32f, 1.8f, 0.3f), (4.25f, 3.2f, 0.12f) }) Ring(sound, at, tone * part, 9f * faster, loud * hit);
            Burst(sound, at, 6500f, 1.2f, 600f, 0.12f * hit);
        }
        return sound;
    }

    static float[] Links()
    {
        float[] sound = Empty(1.6f);
        float low = R(620f, 820f);
        for (float at = 0.005f, size = 1f; at < 0.75f; at += R(0.05f, 0.1f), size *= R(0.72f, 0.92f))
            Iron(sound, at, low * (R(0f, 1f) < 0.4f ? 1.62f : 1f) * R(0.99f, 1.01f), 17f, size * R(0.35f, 0.9f));
        return sound;
    }
}
