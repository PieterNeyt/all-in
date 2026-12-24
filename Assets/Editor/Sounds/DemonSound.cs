using UnityEditor;
using UnityEngine;
using static SoundKit;

// What he sounds like: his scream, his breath, his feet, his horns and what he says when he sees you.
public static class DemonSound
{
    [MenuItem("Hotel/Night/Demon sounds")]
    static void Again() => Debug.Log(Make("Demon screams", "Demon breath", "Demon step", "Demon horns", "Demon growls"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Demon screams", 0.92f, () => InRoom(Screams(), 1.9f, 0.9f, 0.1f));
        batch.Short("Demon breath", 0.5f, () => Breath());
        batch.Four("Demon step", 0.75f, () => InRoom(Step(), 0.9f, 1.1f, 0.14f));
        batch.Short("Demon horns", 0.85f, () => InRoom(Horns(), 2f, 1.2f, 0.16f));
        batch.Short("Demon growls", 0.7f, () => InRoom(Growl(), 2.4f, 1.3f, 0.18f));
        return batch.Report;
    }

    // A throat: a rough tone that breaks, through the shape of an open mouth.
    public static void Throat(float[] sound, float low, float rough, float size)
    {
        Filter first = new Filter(), second = new Filter(), third = new Filter();
        float turn = R(0f, 1f), under = R(0f, 1f), torn = 0f, wait = 0f;
        for (int i = 0; i < sound.Length; i++)
        {
            float s = i / (float)Rate, t = s / 1.25f;
            if (--wait <= 0f) (torn, wait) = (R(-1f, 1f), R(0.002f, 0.009f) * Rate);
            float tone = low * (0.75f + 0.5f * Mathf.Clamp01(s * 9f) - 0.35f * t * t) * (1f + 0.09f * rough * torn + 0.03f * Mathf.Sin(Circle * 27f * s));
            turn = (turn + tone / Rate) % 1f;
            under = (under + tone * 0.5f / Rate) % 1f;
            float raw = (turn * 2f - 1f) * (0.6f + 0.4f * Mathf.Sign(under - 0.5f)) + rough * 0.6f * R(-1f, 1f);
            first.Pass(raw, Mathf.Lerp(620f, 980f, Mathf.Clamp01(s * 8f)), 4f);
            second.Pass(raw, 1650f - 250f * t, 5f);
            third.Pass(raw, 3100f, 4f);
            float now = Mathf.Clamp01(s * 180f) * Mathf.Clamp01((1.25f - s) * 9f);
            sound[i] += (first.Band * 1.1f + second.Band * 0.9f + third.Band * 0.7f + first.Low * 0.25f) * now * size;
        }
    }

    static float[] Screams()
    {
        float[] sound = Empty(1.3f);
        Throat(sound, 118f, 0.8f, 0.9f);
        Throat(sound, 431f, 0.5f, 0.75f);
        Throat(sound, 611f, 0.9f, 0.5f);
        Throat(sound, 905f, 0.3f, 0.45f);
        Hiss(sound, 0f, 1.2f, t => (2700f - 700f * t, 0.9f, 0.9f * Mathf.Clamp01(t * 200f) * Mathf.Clamp01((1f - t) * 8f)));
        Thud(sound, 0f, 43f, 5f, 1.8f);
        Thud(sound, 0.004f, 88f, 9f, 1.2f);
        // Pressed together, so that it is loud and cannot clip.
        for (int i = 0; i < sound.Length; i++) sound[i] = sound[i] * 1.7f / (1f + Mathf.Abs(sound[i] * 1.7f));
        return sound;
    }

    // In and out once, and silent at both ends, so that it goes round without a click.
    static Track Breath()
    {
        const float length = 3.4f;
        float[] sound = Empty(length);
        Hiss(sound, 0.05f, 1.3f, t => (700f + 500f * t, 1.5f, 0.45f * Hump(t)));
        Hiss(sound, 1.55f, 1.75f, t => (520f - 230f * t, 1.3f, 0.9f * Mathf.Sqrt(Hump(t))));
        // Something wet lies loose in there.
        Rub(sound, 1.6f, 1.45f, new[] { (150f, 5f, 1f), (330f, 6f, 0.7f), (720f, 5f, 0.35f) }, t => (34f - 14f * t, 0.7f * Hump(t)), 1f, 0.8f);
        var track = new Track(length);
        track.Add(0f, sound, 1f);
        return track;
    }

    // Bone that bends, gives way twice, and skin that tears after it.
    static float[] Horns()
    {
        float[] sound = Empty(1.5f);
        Rub(sound, 0f, 0.5f, Plank, t => (18f + 60f * t, 0.3f + 0.7f * t), 1.5f, 0.7f);
        foreach ((float at, float loud) in new[] { (0.46f, 1f), (0.52f, 0.5f), (0.79f, 1.2f), (0.83f, 0.6f), (0.9f, 0.35f) })
        {
            Burst(sound, at, R(900f, 1300f), 1.1f, 70f, 2.2f * loud);
            Burst(sound, at + 0.004f, R(2300f, 3100f), 1.4f, 120f, 1.4f * loud);
            Thud(sound, at, R(80f, 100f), 22f, 0.8f * loud);
        }
        Hiss(sound, 0.82f, 0.55f, t => (1500f + 1400f * t, 1.1f, 0.8f * (1f - t) * (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(t * 70f)))));
        return sound;
    }

    // Deep in the chest, with single beats in it.
    static float[] Growl()
    {
        float[] sound = Empty(1.8f);
        Filter chest = new Filter(), throat = new Filter();
        float turn = 0f, beat = 1f;
        for (int i = 0; i < sound.Length; i++)
        {
            float s = i / (float)Rate, t = s / 1.8f;
            turn += (46f - 14f * t) * (1f + 0.12f * Mathf.Sin(Circle * 5.3f * s)) / Rate;
            if (turn >= 1f) (turn, beat) = (turn - 1f, R(0.45f, 1f));
            float raw = beat * Mathf.Exp(-turn * 7f) * (0.5f + 0.5f * R(-1f, 1f));
            chest.Pass(raw, 165f, 2.5f);
            throat.Pass(raw, 430f + 160f * Hump(t), 3f);
            sound[i] = (chest.Band + 0.8f * throat.Band + 0.15f * raw) * Mathf.Clamp01(t * 7f) * Mathf.Clamp01((1f - t) * 3f);
        }
        return sound;
    }

    static float[] Step()
    {
        float[] sound = Empty(0.6f);
        Thud(sound, 0f, R(38f, 44f), 11f, 1.3f);
        Drag(sound, 0.03f, 0.22f, 170f, 0.5f, t => 1f - t, 0.5f);
        Hiss(sound, 0f, 0.2f, t => (2900f - 900f * t, 1.2f, 2.2f * (1f - t)));
        // The nails come after the foot.
        for (int k = 0; k < 3; k++) Burst(sound, 0.03f + 0.018f * k + R(0f, 0.008f), R(1900f, 2700f), 2.5f, 90f, 1.8f);
        return sound;
    }
}
