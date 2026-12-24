using UnityEditor;
using UnityEngine;
using static SoundKit;

// The loot that does something and the tools for two.
public static class OddSound
{
    [MenuItem("Hotel/Parts/Odd loot sounds")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Egg breaks", 0.6f, () => InRoom(Egg(), 1.6f, 1f, 0.2f));
        batch.Short("Coffin knocks", 0.7f, () => InRoom(Knocks(), 3f, 1.4f, 0.25f));
        batch.Short("Heart beats", 0.6f, () => InRoom(Beats(), 8.5f, 0.8f, 0.12f));
        batch.Four("Mask creaks", 0.25f, () => InRoom(Creak(), 0.9f, 0.5f, 0.1f));
        batch.Four("Little bell", 0.6f, () => InRoom(Bell(), 2.8f, 1.8f, 0.25f));
        batch.Short("Rope snaps", 0.85f, () => InRoom(Snap(), 2f, 1.6f, 0.25f));
        return batch.Report;
    }

    // The shell first, thin and dry, and then everything that was in it.
    static float[] Egg()
    {
        float[] sound = Empty(1.2f);
        for (int k = 0; k < 9; k++) Burst(sound, k < 4 ? R(0f, 0.02f) : R(0.03f, 0.3f), R(2200f, 4600f), 2.5f, R(120f, 260f), k < 4 ? 1.2f : 0.35f);
        Thud(sound, 0.005f, R(105f, 130f), 30f, 0.6f);
        float tone = R(520f, 700f);
        Hiss(sound, 0.02f, 0.4f, t => (Mathf.Lerp(tone * 1.8f, tone * 0.5f, t), 2.2f, Mathf.Clamp01(t * 12f) * Mathf.Pow(1f - t, 2f) * 1.3f));
        for (int k = 0; k < 7; k++) Glide(sound, 0.08f + k * R(0.05f, 0.09f), R(260f, 420f), R(520f, 760f), 0.05f, 45f, 0.4f / (1f + k * 0.4f));
        return sound;
    }

    // Three times, polite. Then nails over the wood, and once more, not polite.
    static float[] Knocks()
    {
        float[] sound = Empty(2.4f);
        void Knock(float at, float size)
        {
            foreach ((float tone, float ring, float loud) in Plank) Ring(sound, at, tone * 0.62f * R(0.97f, 1.03f), ring * 3.4f, loud * size);
            Thud(sound, at, 98f, 24f, 0.7f * size);
        }
        Knock(0.02f, 0.55f);
        Knock(0.36f, 0.5f);
        Knock(0.71f, 0.6f);
        Rub(sound, 1.05f, 0.55f, Plank, t => (Mathf.Lerp(95f, 55f, t), 0.5f * Hump(t)), 1.9f, 0.5f);
        Knock(1.82f, 1f);
        return sound;
    }

    // Slow, and never quite even. A loop of a beat of its own would be a machine.
    static float[] Beats()
    {
        float[] sound = Empty(8f);
        for (float at = 0.05f; at < 7.4f; at += R(0.86f, 1f))
        {
            foreach ((float later, float tone, float size) in new[] { (0f, 52f, 1f), (R(0.23f, 0.27f), 64f, 0.7f) })
            {
                Glide(sound, at + later, tone * 1.7f, tone, 0.06f, 13f, size);
                Burst(sound, at + later, 190f, 1.2f, 32f, size * 1.1f);
            }
            Hiss(sound, at + 0.3f, 0.3f, t => (Mathf.Lerp(420f, 240f, t), 2.5f, Hump(t) * 0.25f));
        }
        return sound;
    }

    static float[] Creak()
    {
        float[] sound = Empty(0.6f);
        Rub(sound, 0f, R(0.3f, 0.42f), Plank, t => (Mathf.Lerp(38f, 70f, t), Hump(t)), R(1.7f, 2.1f), 0.7f);
        return sound;
    }

    // Two strokes of a tongue that is not there.
    static float[] Bell()
    {
        float[] sound = Empty(2.2f);
        float at = 0f, tone = R(1480f, 1530f);
        for (int k = 0; k < 5; k++)
        {
            float size = 1f - k * 0.13f;
            foreach ((float part, float fall, float loud) in new[] { (1f, 3.2f, 0.6f), (1.006f, 3.4f, 0.4f), (2.41f, 6f, 0.5f), (3.87f, 11f, 0.3f), (5.63f, 19f, 0.18f) }) Ring(sound, at, tone * part, fall, loud * size * 0.5f);
            Burst(sound, at, 4200f, 2f, 240f, 0.3f * size);
            at += R(0.11f, 0.15f);
        }
        return sound;
    }

    // It hums, a strand goes, then all of it, and he comes down.
    static float[] Snap()
    {
        float[] sound = Empty(1.7f);
        Glide(sound, 0f, 70f, 190f, 0.16f, 9f, 0.8f);
        Burst(sound, 0.07f, 1500f, 1.2f, 90f, 0.6f);
        Burst(sound, 0.16f, 2300f, 0.8f, 45f, 1.6f);
        Hiss(sound, 0.17f, 0.24f, t => (Mathf.Lerp(3000f, 700f, t), 1.3f, Mathf.Pow(1f - t, 1.5f)));
        Thud(sound, 0.62f, 55f, 9f, 1.5f);
        Thud(sound, 0.74f, 80f, 16f, 0.8f);
        return sound;
    }
}
