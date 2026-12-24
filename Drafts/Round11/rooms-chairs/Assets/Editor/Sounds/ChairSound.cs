using UnityEditor;
using UnityEngine;
using static SoundKit;

// A chair that falls over, and one that somebody walks into.
public static class ChairSound
{
    [MenuItem("Hotel/Parts/Chair sounds")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Chair falls", 0.8f, () => InRoom(Falls(), 2.8f, 2.4f, 0.35f));
        batch.Four("Chair scrapes", 0.5f, () => InRoom(Scrapes(), 2f, 1.8f, 0.3f));
        return batch.Report;
    }

    // The back hits the stone, then the legs, and it rattles out.
    static float[] Falls()
    {
        float[] sound = Empty(1.1f);
        Thud(sound, 0.005f, R(92f, 120f), 16f, 1f);
        float at = 0.005f;
        for (int i = 0; i < 5; i++)
        {
            foreach ((float tone, float ring, float size) in Plank) Ring(sound, at, tone * R(1.1f, 1.5f), ring * 4f, size * 0.5f / (1f + i));
            Burst(sound, at, R(1300f, 2100f), 1.5f, 120f, 0.7f / (1f + i));
            at += R(0.07f, 0.13f) / (1f + 0.35f * i);
        }
        return sound;
    }

    // One leg over the stone, and a knock.
    static float[] Scrapes()
    {
        float[] sound = Empty(0.6f);
        Drag(sound, 0.02f, R(0.2f, 0.32f), R(380f, 520f), 0.6f, Hump, 0.8f);
        Thud(sound, 0f, R(130f, 170f), 24f, 0.6f);
        foreach ((float tone, float ring, float size) in Plank) Ring(sound, 0.005f, tone * 1.6f, ring * 5f, size * 0.35f);
        return sound;
    }
}
