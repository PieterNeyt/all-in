using UnityEditor;
using UnityEngine;
using static SoundKit;

// The rats: their feet, their teeth and a squeak. All small and dry, so that nobody takes them for him.
public static class LifeSound
{
    [MenuItem("Hotel/Parts/Life sounds")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Rat feet", 0.4f, () => InRoom(Feet(), 0.9f, 0.7f, 0.12f));
        batch.Four("Rat gnaws", 0.3f, () => InRoom(Gnaw(), 1.3f, 0.6f, 0.1f));
        batch.Four("Rat squeaks", 0.4f, () => InRoom(Squeak(), 1f, 1.1f, 0.18f));
        return batch.Report;
    }

    // Four little nails at a time, seven times a second.
    static float[] Feet()
    {
        float[] sound = Empty(0.6f);
        for (float at = 0f; at < 0.5f; at += R(0.125f, 0.145f))
            foreach (float foot in new[] { 0f, 0.018f, 0.062f, 0.075f })
            {
                float when = at + foot + R(-0.004f, 0.004f);
                Burst(sound, Mathf.Max(when, 0f), R(2300f, 4200f), 2f, 420f, R(0.35f, 0.9f));
                Burst(sound, Mathf.Max(when, 0f), R(500f, 800f), 1.5f, 260f, R(0.1f, 0.3f));
            }
        return sound;
    }

    static float[] Gnaw()
    {
        float[] sound = Empty(1.1f);
        for (float at = R(0f, 0.05f); at < 1f; at += R(0.07f, 0.1f))
        {
            if (R(0f, 1f) < 0.16f) at += R(0.1f, 0.2f);
            Drag(sound, at, 0.035f, R(1500f, 2100f), 0.7f, Hump, R(0.4f, 0.8f));
        }
        return sound;
    }

    static float[] Squeak()
    {
        float[] sound = Empty(0.6f);
        int count = 1 + (int)R(0f, 2.99f);
        float at = 0.01f;
        for (int k = 0; k < count; k++)
        {
            float tone = R(2900f, 4100f), length = R(0.05f, 0.11f);
            Glide(sound, at, tone, tone * R(1.15f, 1.4f), length, 26f, 0.7f);
            Glide(sound, at, tone * 2.01f, tone * 2.6f, length, 40f, 0.18f);
            at += length + R(0.04f, 0.13f);
        }
        return sound;
    }
}
