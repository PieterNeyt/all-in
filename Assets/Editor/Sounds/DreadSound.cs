using UnityEngine;
using static SoundKit;

// What only one player hears. Softer than everything in ScareSound: it has to be doubted.
public static class DreadSound
{
    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Breath beside", 0.075f, () => InRoom(BreathBeside(), 5.4f, 0.3f, 0.03f));
        batch.Four("Whisper beside", 0.07f, () => InRoom(WhisperBeside(), 2.6f, 0.5f, 0.06f));
        return batch.Report;
    }

    // In, out, in, and then it is held: somebody else is listening too.
    static float[] BreathBeside()
    {
        float[] sound = Empty(5f);
        void In(float at, float length, float size) => Hiss(sound, at, length, t => (1250f + 500f * t, 1.7f, size * Mathf.Pow(Hump(t), 1.3f)));
        void Out(float at, float length, float size)
        {
            Hiss(sound, at, length, t => (620f - 150f * t, 2.2f, size * Mathf.Pow(Hump(Mathf.Sqrt(t)), 1.4f)));
            Hiss(sound, at, length, t => (1500f - 300f * t, 2.6f, 0.3f * size * Mathf.Pow(Hump(Mathf.Sqrt(t)), 1.4f)));
        }
        In(0f, 0.95f, 0.3f);
        Out(1.1f, 1.5f, 0.5f);
        // Shorter, and cut off.
        Hiss(sound, 3.1f, 0.6f, t => (1350f + 600f * t, 1.8f, 0.36f * Mathf.Clamp01(t * 4f) * Mathf.Clamp01((1f - t) * 12f)));
        return sound;
    }

    // Air through a mouth that forms something, but no words.
    public static float[] WhisperBeside()
    {
        float[] sound = Empty(2.2f);
        float at = 0f;
        int count = Mathf.RoundToInt(R(5f, 8f));
        for (int i = 0; i < count; i++)
        {
            float length = R(0.13f, 0.27f), low = R(430f, 900f), high = R(1250f, 2300f), goes = R(0.8f, 1.2f), size = R(0.6f, 1f) * (1f - 0.5f * i / count);
            Hiss(sound, at, length, t => (low * Mathf.Lerp(1f, goes, t), 4f, 0.5f * size * Hump(t)));
            Hiss(sound, at, length, t => (high * Mathf.Lerp(1f, goes, t), 6f, 0.6f * size * Hump(t)));
            if (R(0f, 1f) < 0.45f) Hiss(sound, at, 0.09f, t => (5200f, 1.4f, 0.22f * size * Hump(t)));
            at += length * R(0.75f, 1.05f) + (R(0f, 1f) < 0.2f ? 0.14f : 0f);
        }
        return sound;
    }
}
