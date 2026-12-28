using UnityEditor;
using UnityEngine;
using static SoundKit;

// Gerald gets a part of himself back: every part goes in with a sound of its own, and then all of him grows. The times are those of GeraldGift.
public static class GiftSound
{
    // Every putting in begins so long before the click.
    const float Before = 0.28f, Grows = GeraldGift.Grown - GeraldGift.Grows;

    [MenuItem("Hotel/Parts/Gerald grows")]
    static void MakeAll() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Gerald brain in", 0.75f, () => InRoom(Brain(), 2.4f, 1f, 0.12f));
        batch.Short("Gerald leg in", 0.85f, () => InRoom(Leg(), 2.4f, 1.2f, 0.16f));
        batch.Short("Gerald heart in", 0.85f, () => InRoom(Heart(), 3.4f, 1f, 0.12f));
        batch.Short("Gerald behind in", 0.85f, () => InRoom(Behind(), 2.4f, 1f, 0.12f));
        batch.Short("Gerald grows", 0.85f, () => InRoom(Growing(), 3.6f, 1.6f, 0.2f));
        batch.Four("Window shakes", 0.7f, () => InRoom(Window(), 2.4f, 1.1f, 0.15f));
        batch.Four("Bar gives way", 0.7f, () => InRoom(Bar(), 2.6f, 2f, 0.25f));
        batch.Four("Gerald sighs", 0.4f, () => InRoom(Sigh(), 2.6f, 0.8f, 0.1f));
        return batch.Report;
    }

    // Something wet finds its own shape again, a lid shuts, and then a clear tone: a thought.
    static float[] Brain()
    {
        float[] sound = Empty(2f);
        TortureSound.Sticky(sound, 0f, 0.34f, 1.3f, 0.9f);
        for (int i = 0; i < 4; i++) Glide(sound, 0.03f + i * 0.06f, R(380f, 520f), R(150f, 210f), 0.06f, 26f, 0.6f);
        TurnSound.Bone(sound, Before, 1.5f, 1.1f);
        Thud(sound, Before, 190f, 26f, 0.6f);
        foreach ((float tone, float loud) in new[] { (1318.5f, 0.16f), (1975.5f, 0.1f), (2637f, 0.05f) }) Ring(sound, Before + 0.12f, tone, 3.2f, loud);
        return sound;
    }

    // The ball goes over the edge and falls into its cup, and a boot comes down.
    static float[] Leg()
    {
        float[] sound = Empty(1.8f);
        Rub(sound, 0f, 0.26f, Plank, t => (60f + 60f * t, t), 0.55f, 0.7f);
        for (int i = 0; i < 3; i++) TurnSound.Bone(sound, 0.05f + i * 0.08f, 0.9f - 0.15f * i, 0.35f + 0.2f * i);
        TurnSound.Bone(sound, Before, 0.55f, 1.6f);
        Thud(sound, Before, 88f, 12f, 1f);
        Thud(sound, Before + 0.42f, 64f, 9f, 0.9f);
        Burst(sound, Before + 0.42f, 700f, 0.8f, 60f, 0.5f);
        return sound;
    }

    // It sinks in, there is nothing for a moment, and then it beats.
    static float[] Heart()
    {
        float[] sound = Empty(3f);
        TortureSound.Sticky(sound, 0f, 0.4f, 0.7f, 1.1f);
        Glide(sound, 0.1f, 300f, 70f, 0.2f, 9f, 0.9f);
        TurnSound.Bone(sound, Before, 0.8f, 0.5f);
        for (int i = 0; i < 3; i++)
        {
            float at = Before + 0.45f + i * 0.72f, size = 0.55f + 0.2f * i;
            foreach ((float later, float tone, float loud) in new[] { (0f, 52f, 1f), (0.2f, 66f, 0.65f) })
            {
                Thud(sound, at + later, tone, 15f, size * loud);
                Glide(sound, at + later, tone * 2.4f, tone, 0.07f, 18f, size * loud);
            }
        }
        return sound;
    }

    // Two halves on a board. It gives, and it creaks.
    static float[] Behind()
    {
        float[] sound = Empty(1.8f);
        Hiss(sound, 0f, Before, t => (500f + 500f * t, 0.9f, 0.3f * t));
        Burst(sound, Before, 330f, 0.7f, 26f, 1.7f);
        Burst(sound, Before + 0.075f, 270f, 0.7f, 24f, 1.4f);
        Thud(sound, Before, 74f, 11f, 1f);
        for (int i = 0; i < 4; i++) Glide(sound, Before + 0.05f + i * 0.11f, 150f - 16f * i, 95f, 0.07f, 22f, 0.5f / (1f + i * 0.6f));
        Rub(sound, Before + 0.3f, 0.8f, Plank, t => (Mathf.Lerp(38f, 14f, t), Hump(t)), 0.8f, 0.6f);
        return sound;
    }

    // Three pushes, each with bones that come apart and find each other again, skin that is too small, and cloth that tears. Under it he groans.
    static float[] Growing()
    {
        float[] sound = Empty(Grows + 0.8f), throat = Empty(Grows + 0.3f);
        for (int push = 0; push < 3; push++)
        {
            float at = Grows * (push + 0.12f) / 3f, size = 0.7f + 0.2f * push;
            Rub(sound, at, Grows / 3f, Plank, t => (20f + 60f * Hump(t), Hump(t)), 0.5f + 0.06f * push, 0.8f * size);
            for (int i = 0; i < 5; i++) TurnSound.Bone(sound, at + 0.04f + i * R(0.055f, 0.09f), R(0.5f, 1.1f), R(0.35f, 0.8f) * size);
            TortureSound.Sticky(sound, at, 0.5f, 0.6f, 0.6f);
            Hiss(sound, at + 0.2f, 0.28f, t => (2600f + 1500f * t, 0.8f, 0.7f * Hump(t) * (Mathf.Repeat(t * 23f, 1f) < 0.55f ? 1f : 0.25f)));
            Thud(sound, at + 0.3f, 50f - 5f * push, 8f, 0.9f * size);
        }
        DemonSound.Throat(throat, 62f, 0.5f, 0.8f);
        for (int i = 0; i < throat.Length; i++)
        {
            float t = i / (float)throat.Length;
            sound[i] += throat[i] * 0.75f * Mathf.Clamp01(t * 6f) * Mathf.Clamp01((1f - t) * 4f) * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 3f * Mathf.PI)));
        }
        return sound;
    }

    // Glass that is loose in its lead, iron in its stone, and tins that hop on a plank.
    static float[] Window()
    {
        float[] sound = Empty(1.9f);
        Drag(sound, 0f, 1.7f, 70f, 0.12f, t => Hump(Mathf.Sqrt(t)), 0.9f);
        for (float at = 0.02f; at < 1.55f; at += R(0.035f, 0.08f))
        {
            float size = Hump(Mathf.Sqrt(at / 1.6f));
            Ring(sound, at, R(1900f, 3300f), 45f, 0.18f * size);
            if (R(0f, 1f) < 0.4f) Iron(sound, at, R(420f, 760f), 24f, 0.26f * size);
            if (R(0f, 1f) < 0.35f) Thud(sound, at, R(170f, 260f), 34f, 0.4f * size);
        }
        return sound;
    }

    static float[] Bar()
    {
        float[] sound = Empty(1.9f);
        Rub(sound, 0f, 1.3f, Hinge, t => (Mathf.Lerp(22f, 60f, t), Hump(t)), R(0.34f, 0.44f), 1f);
        Iron(sound, 1.25f, R(190f, 230f), 7f, 0.8f);
        return sound;
    }

    // All the air out, with a little voice in the beginning of it.
    static float[] Sigh()
    {
        float[] sound = Empty(2.1f), throat = Empty(1.1f);
        float pitch = R(0.9f, 1.1f);
        Hiss(sound, 0f, 0.45f, t => ((900f + 500f * t) * pitch, 1.4f, 0.35f * Hump(t)));
        Hiss(sound, 0.5f, 1.4f, t => ((1000f - 520f * t) * pitch, 1.2f, Mathf.Clamp01(t * 9f) * Mathf.Pow(1f - t, 1.3f)));
        DemonSound.Throat(throat, 84f * pitch, 0.2f, 0.5f);
        int first = (int)(0.5f * Rate);
        for (int i = 0; i < throat.Length; i++)
        {
            float t = i / (float)throat.Length;
            sound[first + i] += throat[i] * 0.35f * Mathf.Clamp01(t * 12f) * (1f - t) * (1f - t);
        }
        return sound;
    }
}
