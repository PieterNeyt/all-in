using UnityEngine;
using static SoundKit;

// The sounds that only the scares need. Nothing is louder than "Scare jumps". Before HallScene.Build, because MixerSetup takes what is there.
public static class ScareSound
{
    const float Loudest = 0.46f;

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Door slams", Loudest, () => InRoom(DoorSlams(), 3f, 2.4f, 0.4f));
        batch.Short("Chandelier drops", Loudest, () => InRoom(ChandelierDrops(), 4.5f, 2.6f, 0.4f));
        batch.Four("Wood knock", 0.36f, () => InRoom(WoodKnock(), 0.9f, 0.8f, 0.15f));
        batch.Four("Shoe pat", 0.2f, () => InRoom(ShoePat(), 0.5f, 0.5f, 0.08f));
        batch.Short("Cloth slides", 0.075f, () => InRoom(ClothSlides(), 1.8f, 0.7f, 0.1f));
        batch.Short("Canvas creaks", 0.2f, () => InRoom(CanvasCreaks(), 2f, 1.8f, 0.3f));
        batch.Four("Breath behind", 0.09f, () => InRoom(BreathBehind(), 2.6f, 0.4f, 0.05f));
        return batch.Report;
    }

    static float[] DoorSlams()
    {
        float[] sound = Empty(1.4f);
        Thud(sound, 0f, 74f, 9f, 1f);
        Thud(sound, 0.012f, 128f, 15f, 0.5f);
        // The latch, and what hangs on the door.
        Iron(sound, 0.02f, 780f, 26f, 0.22f);
        Iron(sound, 0.17f, 1240f, 34f, 0.07f);
        return sound;
    }

    // It slips, falls for a third of a second, and hangs with a blow. Then all the glass.
    static float[] ChandelierDrops()
    {
        const float holds = 0.32f;
        float[] sound = Empty(3f);
        for (int i = 0; i < 6; i++) Iron(sound, i * 0.05f, R(700f, 980f), 40f, 0.12f + 0.03f * i);
        Thud(sound, holds, 62f, 8f, 0.8f);
        Iron(sound, holds, 410f, 9f, 0.6f);
        for (int i = 0; i < 40; i++)
        {
            float at = holds + 0.03f + 1.9f * Mathf.Pow(R(0f, 1f), 1.7f);
            Ring(sound, at, R(2600f, 5200f), R(14f, 30f), 0.1f * Mathf.Exp(-(at - holds) * 1.3f));
        }
        return sound;
    }

    static float[] WoodKnock()
    {
        float[] sound = Empty(0.4f);
        foreach ((float tone, float fall, float loud) in new[] { (168f, 26f, 0.8f), (287f, 34f, 0.5f), (455f, 48f, 0.3f) }) Ring(sound, 0f, tone * R(0.96f, 1.04f), fall, loud);
        Burst(sound, 0f, 620f, 1.1f, 110f, 0.7f);
        return sound;
    }

    static float[] ShoePat()
    {
        float[] sound = Empty(0.2f);
        Burst(sound, 0f, R(230f, 300f), 0.9f, 60f, 1f);
        Burst(sound, 0.004f, 1500f, 0.8f, 130f, 0.2f);
        return sound;
    }

    static float[] ClothSlides()
    {
        float[] sound = Empty(1.4f);
        Hiss(sound, 0f, 1.3f, t => (900f + 500f * Hump(t), 0.9f, 0.3f * Hump(t) * (0.7f + 0.3f * Mathf.Sin(t * 31f))));
        return sound;
    }

    static float[] CanvasCreaks()
    {
        float[] sound = Empty(1.2f);
        Rub(sound, 0f, 0.8f, Plank, t => (22f + 20f * Hump(t), Hump(t)), 1.5f, 0.5f);
        Hiss(sound, 0.1f, 0.7f, t => (1700f, 1.2f, 0.05f * Hump(t)));
        return sound;
    }

    // Out, slowly, and a little in again. Warm, so low.
    static float[] BreathBehind()
    {
        float[] sound = Empty(2.4f);
        float tone = R(480f, 600f);
        Hiss(sound, 0f, 1.35f, t => (tone * (1.15f - 0.3f * t), 2.4f, 0.5f * Mathf.Pow(Hump(Mathf.Sqrt(t)), 1.4f)));
        Hiss(sound, 0f, 1.35f, t => (tone * 2.3f, 3f, 0.16f * Mathf.Pow(Hump(Mathf.Sqrt(t)), 1.4f)));
        Hiss(sound, 1.6f, 0.7f, t => (1500f + 400f * t, 1.6f, 0.13f * Hump(t)));
        return sound;
    }
}
