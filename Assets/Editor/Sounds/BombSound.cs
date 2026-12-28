using UnityEditor;
using UnityEngine;
using static SoundKit;
using static TurnSound;

// The bomb in the bedroom: a thing that lands on it, all the rest of it that shakes, and what it does when it is whole.
// Where they are heard: BombLook.
public static class BombSound
{
    [MenuItem("Hotel/Night/Bomb sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Bomb clank", 0.72f, () => InRoom(Clank(), 1.8f, 1f, 0.14f));
        batch.Four("Bomb rattle", 0.4f, () => InRoom(Rattle(), 2.6f, 1f, 0.16f));
        batch.Air("Bomb ticks", 0.03f, Ticks, AudioClipLoadType.DecompressOnLoad);
        batch.Four("Bomb crackle", 0.4f, () => InRoom(Crackle(), 0.9f, 0.7f, 0.1f));
        batch.Short("Bomb ready", 0.62f, () => InRoom(Ready(), 4f, 1.4f, 0.22f));
        return batch.Report;
    }

    // Heavy iron and an empty barrel on wood, and the hop after it.
    static float[] Clank()
    {
        float[] sound = Empty(1.4f);
        float iron = R(300f, 460f);
        for (int hop = 0; hop < 2; hop++)
        {
            float at = hop * 0.17f, loud = hop == 0 ? 1f : 0.38f;
            Thud(sound, at, R(66f, 82f), 15f, loud);
            Thud(sound, at, R(150f, 190f), 24f, 0.6f * loud);
            Iron(sound, at, iron, 13f, 0.7f * loud);
            Iron(sound, at + 0.005f, iron * R(2.3f, 2.8f), 19f, 0.4f * loud);
            Burst(sound, at, R(1500f, 2300f), 1.2f, 70f, 0.4f * loud);
            Lay(sound, at, Read($"Metal falls {1 + (int)R(0f, 3.99f)}"), 0f, 0.5f, _ => R(0.75f, 0.8f), t => 0.5f * loud * (1f - t));
        }
        return sound;
    }

    // Loose lids, spokes and glass, all in their own time, and wood that gives.
    static float[] Rattle()
    {
        float[] sound = Empty(2f);
        for (int thing = 0; thing < 5; thing++)
        {
            float tone = R(700f, 2900f), often = R(8f, 14f), at = R(0f, 0.07f), loud = R(0.16f, 0.36f);
            for (int k = 0; k < 14 && at < 1.5f; k++)
            {
                Iron(sound, at, tone * R(0.98f, 1.02f), R(26f, 44f), loud * Mathf.Exp(-2.4f * at) * R(0.6f, 1f));
                // The longer it goes, the closer the beats come.
                at += 1f / (often * (1f + 0.5f * at)) * R(0.85f, 1.15f);
            }
        }
        Rub(sound, 0.05f, 1.1f, Plank, t => (30f - 17f * t, 1f - t), R(0.65f, 0.85f), 0.8f);
        for (int k = 0; k < 4; k++) Thud(sound, 0.12f + 0.19f * k, R(90f, 120f), 26f, 0.4f * Mathf.Exp(-0.8f * k));
        return sound;
    }

    // Two seconds that go round: a big cheap alarm clock, and under it the wheel that goes on a tooth.
    static Track Ticks()
    {
        const float length = 2f;
        float[] sound = Empty(length);
        for (int k = 0; k < 4; k++)
        {
            bool isTick = k % 2 == 0;
            float at = k * 0.5f + 0.012f, loud = isTick ? 1f : 0.6f;
            Burst(sound, at, isTick ? 3100f : 2500f, 2.5f, 160f, 0.7f * loud);
            Iron(sound, at, isTick ? 1850f : 1490f, 95f, 0.55f * loud);
            Iron(sound, at + 0.011f, isTick ? 960f : 820f, 75f, 0.4f * loud);
            if (isTick)
            {
                Thud(sound, at + 0.05f, 175f, 42f, 0.5f);
                Iron(sound, at + 0.052f, 430f, 34f, 0.4f);
            }
        }
        return Close(sound, length);
    }

    static float[] Crackle()
    {
        float[] sound = Empty(0.6f);
        float at = 0f;
        for (int k = 0; k < 11; k++)
        {
            Burst(sound, at, R(2600f, 6200f), 1.4f, R(140f, 320f), R(0.25f, 1f) * (1f - at));
            at += R(0.008f, 0.06f);
        }
        Hiss(sound, 0f, 0.4f, t => (5200f, 1.1f, 0.18f * (1f - t)));
        return sound;
    }

    // Somebody lets go of the spring: it runs, the wheels catch, the big bell once, and from there on it ticks.
    static float[] Ready()
    {
        float[] sound = Empty(3.2f);
        float at = 0f;
        for (int k = 0; k < 20; k++)
        {
            Iron(sound, at, R(1150f, 1500f), 70f, 0.22f + 0.012f * k);
            Burst(sound, at, 2700f, 2f, 170f, 0.25f);
            at += Mathf.Lerp(0.09f, 0.022f, k / 19f);
        }
        Iron(sound, at, 340f, 13f, 0.8f);
        Thud(sound, at, 72f, 13f, 1f);
        foreach ((float tone, float fall, float size) in new[] { (523f, 2.1f, 0.5f), (631f, 2.6f, 0.3f), (1050f, 3.4f, 0.32f), (1577f, 4.8f, 0.2f), (2213f, 7f, 0.12f) }) Ring(sound, at + 0.16f, tone, fall, size);
        Burst(sound, at + 0.16f, 2600f, 1.5f, 80f, 0.3f);
        Hiss(sound, at + 0.05f, 1.2f, t => (3400f - 1500f * t, 1f, 0.16f * Mathf.Clamp01(t * 12f) * (1f - t)));
        return sound;
    }
}
