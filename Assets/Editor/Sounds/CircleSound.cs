using static SoundKit;
using UnityEngine;

// What the circle in the witch room says as long as nobody listens.
public static class CircleSound
{
    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Air("Ritual whispers", 0.05f, () =>
        {
            const float length = 9f;
            var loop = new Track(length);
            Happen(loop, 3.4f, 0.55f, 0.6f, all =>
            {
                for (float at = 0f; at < length; at += R(0.35f, 0.8f)) all.Add(at, Whisper(), R(0.4f, 1f), R(-0.8f, 0.8f));
                // Something large that breathes under it, twice in a round.
                for (int i = 0; i < 2; i++) all.Add(i * length / 2f, Breath(), 0.8f, 0f);
            });
            return loop;
        });
        return batch.Report;
    }

    // Air through a mouth that says something backwards: it swells to its end and stops.
    static float[] Whisper()
    {
        float[] sound = Empty(1.6f);
        float at = 0f;
        for (int i = 0; i < 4; i++)
        {
            float length = R(0.14f, 0.34f), low = R(380f, 820f), high = R(1300f, 2500f), size = R(0.5f, 1f) * (0.4f + 0.2f * i);
            float Swells(float t) => Mathf.Pow(t, 1.8f) * Mathf.Clamp01((1f - t) * 9f);
            Hiss(sound, at, length, t => (low * (1.15f - 0.3f * t), 4f, 0.5f * size * Swells(t)));
            Hiss(sound, at, length, t => (high * (0.85f + 0.3f * t), 6f, 0.6f * size * Swells(t)));
            at += length * R(0.8f, 1.1f);
        }
        return sound;
    }

    static float[] Breath()
    {
        float[] sound = Empty(4.4f);
        Hiss(sound, 0f, 2f, t => (210f + 60f * t, 2.4f, 0.8f * Hump(t)));
        Hiss(sound, 2.2f, 2.1f, t => (170f - 50f * t, 2.6f, 1f * Hump(t)));
        return sound;
    }
}
