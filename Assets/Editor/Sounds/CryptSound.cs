using UnityEditor;
using UnityEngine;
using static SoundKit;

// Guests who sleep, and the bell of whoever wakes one of them.
public static class CryptSound
{
    [MenuItem("Hotel/Parts/Crypt sounds")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Crypt bell", 0.85f, () => InRoom(Bell(), 4.5f, 3.2f, 0.3f));
        batch.Four("Crypt snore", 0.5f, () => InRoom(Snore(), 3f, 2f, 0.25f));
        return batch.Report;
    }

    // A servants' bell on a spring: it goes on by itself, faster and weaker.
    static float[] Bell()
    {
        float[] sound = Empty(3.2f);
        float at = 0.01f, tone = R(1480f, 1560f), wait = 0.17f;
        for (int i = 0; i < 13; i++)
        {
            float size = Mathf.Pow(0.8f, i) * R(0.8f, 1f);
            // The hum, the strike, and two that do not agree.
            foreach ((float part, float fall, float loud) in new[] { (0.5f, 2.2f, 0.35f), (1f, 3f, 1f), (1.19f, 4f, 0.5f), (1.51f, 5f, 0.35f), (2.02f, 7f, 0.4f), (2.74f, 11f, 0.25f) }) Ring(sound, at, tone * part, fall, loud * size * 0.3f);
            Burst(sound, at, tone * 2.6f, 2f, 220f, 0.4f * size);
            at += wait * R(0.9f, 1.12f);
            wait *= 0.985f;
        }
        return sound;
    }

    // In through a throat that flutters, a moment of nothing, and out through dry lips.
    static float[] Snore()
    {
        const float inLong = 1.15f, rest = 0.28f, outLong = 0.8f;
        float[] sound = Empty(inLong + rest + outLong + 0.1f);
        float flutter = R(24f, 31f), throat = R(210f, 260f), turn = 0f;
        Filter low = new Filter(), nose = new Filter();
        for (int i = 0; i < (int)(inLong * Rate); i++)
        {
            float t = i / (inLong * Rate);
            turn = (turn + flutter * (1f + 0.25f * t + 0.08f * Mathf.Sin(t * 19f)) / Rate) % 1f;
            // Every flap lets a burst of air through.
            float flap = Mathf.Exp(-turn * 7f), force = Mathf.SmoothStep(0f, 1f, t * 3f) * Mathf.SmoothStep(0f, 1f, (1f - t) * 9f), air = R(-1f, 1f) * (0.25f + flap) + flap * 1.4f;
            low.Pass(air, throat * (1f + 0.2f * t), 2.4f);
            nose.Pass(air, 780f, 3f);
            sound[i] = (low.Band + nose.Band * 0.4f) * force;
        }
        Hiss(sound, inLong + rest, outLong, t => (Mathf.Lerp(900f, 480f, t), 1.3f, 0.32f * Hump(Mathf.Sqrt(t))));
        // The lips let go.
        for (int i = 0; i < 3; i++) Burst(sound, inLong + rest + 0.04f + i * R(0.06f, 0.09f), 340f, 2f, 60f, 0.35f - 0.09f * i);
        return sound;
    }
}
