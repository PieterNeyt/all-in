using UnityEditor;
using UnityEngine;
using static SoundKit;

// What falls, who carries too much, and the music box that nobody wound up.
public static class LootSound
{
    // E minor, one tooth after the other. 0 is a rest: there a tooth is gone.
    static readonly int[] Tune = { 76, 79, 83, 78, 0, 75, 76, 71, 72, 0, 71, 67, 66, 64, 0, 63 };

    [MenuItem("Hotel/Parts/Loot sounds")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Loot clangs", 0.5f, () => InRoom(Clang(), 2.2f, 2f, 0.3f));
        batch.Four("Loot thuds", 0.6f, () => InRoom(Fall(), 1.6f, 1.6f, 0.3f));
        batch.Four("Porcelain breaks", 0.5f, () => InRoom(Porcelain(), 2f, 1.8f, 0.25f));
        batch.Four("Strains", 0.22f, () => InRoom(Strain(), 2.4f, 0.6f, 0.1f));
        batch.Short("Music box plays", 0.3f, () => InRoom(MusicBox(), 7.5f, 2.2f, 0.3f));
        return batch.Report;
    }

    // Once hard, and then it dances until it lies still.
    static float[] Clang()
    {
        float[] sound = Empty(1.6f);
        float tone = R(520f, 760f), at = 0f, wait = R(0.16f, 0.22f), size = 1f;
        for (int k = 0; k < 5; k++)
        {
            Iron(sound, at, tone * R(0.94f, 1.06f), 9f + k * 5f, size);
            (at, wait, size) = (at + wait, wait * 0.62f, size * 0.45f);
        }
        Thud(sound, 0f, 150f, 26f, 0.5f);
        return sound;
    }

    static float[] Fall()
    {
        float[] sound = Empty(1.1f);
        float tone = R(62f, 84f);
        Thud(sound, 0f, tone, 15f, 1f);
        Thud(sound, R(0.11f, 0.16f), tone * 1.25f, 24f, 0.35f);
        Burst(sound, R(0.02f, 0.05f), 640f, 5f, 70f, 0.4f);
        return sound;
    }

    // The crack, then shards that each have a tone of their own and come to rest one after the other.
    static float[] Porcelain()
    {
        float[] sound = Empty(1.5f);
        Burst(sound, 0f, 3200f, 0.7f, 55f, 1.6f);
        Burst(sound, 0f, 900f, 1.1f, 90f, 0.9f);
        Burst(sound, 0.012f, 5200f, 1f, 40f, 0.9f);
        for (int k = 0; k < 16; k++)
        {
            float at = k < 6 ? R(0f, 0.03f) : 0.05f + 0.75f * Mathf.Pow(R(0f, 1f), 1.6f), tone = R(1900f, 5600f), size = R(0.25f, 0.6f) * Mathf.Exp(-at * 3f);
            Ring(sound, at, tone, R(28f, 60f), size);
            Ring(sound, at, tone * 1.71f, R(50f, 90f), size * 0.5f);
            Burst(sound, at, tone, 2f, 220f, size);
        }
        return sound;
    }

    // In through the teeth, held, and out again. Only air: no voice.
    static float[] Strain()
    {
        float[] sound = Empty(2.1f);
        float inhale = R(0.5f, 0.62f), exhale = R(0.8f, 1f), tone = R(620f, 760f);
        Hiss(sound, 0f, inhale, t => (Mathf.Lerp(tone * 1.3f, tone * 2f, t), 1.6f, Hump(t) * 0.55f));
        Hiss(sound, inhale + 0.16f, exhale, t => (Mathf.Lerp(tone * 1.25f, tone * 0.6f, t), 1.3f, Mathf.Clamp01(t * 14f) * Mathf.Pow(1f - t, 1.4f)));
        Hiss(sound, inhale + 0.16f, exhale, t => (Mathf.Lerp(260f, 170f, t), 3.5f, Mathf.Clamp01(t * 10f) * Mathf.Pow(1f - t, 1.2f) * (0.8f + 0.2f * Mathf.Sin(t * 60f)) * 1.1f));
        return sound;
    }

    // The spring runs down: every tooth comes later and a little lower.
    static float[] MusicBox()
    {
        var loop = new Track(7f);
        float at = 0.05f;
        for (int k = 0; k < Tune.Length; k++)
        {
            float tired = k / (float)Tune.Length;
            if (Tune[k] > 0) loop.Add(at, Instruments.Tooth(Tune[k], 1f - 0.025f * tired * tired + R(-0.004f, 0.004f)), R(0.7f, 1f));
            at += Mathf.Lerp(0.27f, 0.62f, tired * tired);
        }
        return loop.Left;
    }
}
