using UnityEditor;
using UnityEngine;
using static SoundKit;

// What everybody hears of a trip: how it ends.
public static class SickSound
{
    [MenuItem("Hotel/Parts/Sound of being sick")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Retches", 0.7f, () => InRoom(Retch(), 2.6f, 1f, 0.18f));
        return batch.Report;
    }

    // The throat twice without anything, then all of it, and what falls on the floor.
    static float[] Retch()
    {
        float[] sound = Empty(2.2f);
        void Throat(float at, float length, float size)
        {
            float low = R(78f, 96f);
            Rub(sound, at, length, new[] { (430f, 60f, 1f), (820f, 80f, 0.7f), (1500f, 120f, 0.3f) }, t => (low * (1f + 0.5f * Hump(t)), Hump(t)), 1f, size);
            Hiss(sound, at, length, t => (Mathf.Lerp(700f, 380f, t), 1.6f, Hump(t) * size * 0.6f));
        }
        Throat(0.02f, 0.28f, 0.45f);
        Throat(0.48f, 0.34f, 0.6f);
        Throat(0.98f, 0.6f, 1f);
        Hiss(sound, 1.08f, 0.55f, t => (Mathf.Lerp(1500f, 600f, t), 1.2f, Hump(t) * 0.9f));
        for (int k = 0; k < 16; k++)
        {
            float at = 1.25f + R(0f, 0.6f);
            Burst(sound, at, R(350f, 1300f), 1.8f, R(35f, 80f), R(0.2f, 0.7f));
            Glide(sound, at, R(240f, 420f), R(500f, 800f), 0.04f, 50f, 0.2f);
        }
        return sound;
    }
}
