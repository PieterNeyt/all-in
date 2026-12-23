using UnityEngine;
using static SoundKit;

// The sounds of the host who comes for you himself. The last two are much louder than everything else in the game, on purpose.
public static class CatchSound
{
    const float Loudest = 0.9f;

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Polite cough", 0.3f, () => InRoom(PoliteCough(), 1.8f, 1.4f, 0.25f));
        batch.Short("Host hums", 0.2f, () => InRoom(HostHums(), 2.2f, 1.6f, 0.3f));
        batch.Four("Host hammers", 0.6f, () => InRoom(HostHammers(), 0.7f, 0.9f, 0.15f));
        batch.Short("He comes", 0.6f, () => InRoom(HeComes(), 5f, 1.2f, 0.12f));
        batch.Short("He has you", Loudest, () => InRoom(HeHasYou(), 1.45f, 0.6f, 0.06f));
        return batch.Report;
    }

    // Twice, behind a glove.
    static float[] PoliteCough()
    {
        float[] sound = Empty(0.9f);
        foreach ((float at, float loud) in new[] { (0f, 1f), (0.34f, 0.7f) })
        {
            Burst(sound, at, 520f, 1.6f, 26f, 1.2f * loud);
            Burst(sound, at + 0.005f, 1250f, 2f, 34f, 0.7f * loud);
            Glide(sound, at + 0.01f, 150f, 105f, 0.12f, 24f, 0.5f * loud);
            Hiss(sound, at + 0.03f, 0.13f, t => (900f - 300f * t, 1.2f, 0.25f * loud * Hump(t)));
        }
        return sound;
    }

    // Four notes of a waltz, with the mouth shut.
    static float[] HostHums()
    {
        float[] sound = Empty(1.7f);
        float turn = 0f;
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate, beat = t / 0.4f;
            int note = Mathf.Min(3, (int)beat);
            float tone = new[] { 146.8f, 185f, 174.6f, 138.6f }[note] * (1f + 0.012f * Mathf.Sin(t * 34f)), size = Hump(Mathf.Clamp01((beat - note) * (note == 3 ? 0.8f : 1f)));
            turn = (turn + tone / Rate) % 1f;
            sound[i] = (Mathf.Sin(Circle * turn) + 0.35f * Mathf.Sin(Circle * turn * 2f) + 0.12f * Mathf.Sin(Circle * turn * 3f)) * Mathf.Sqrt(Mathf.Max(0f, size));
        }
        return sound;
    }

    // A whole man on one heel.
    static float[] HostHammers()
    {
        float[] sound = Empty(0.4f);
        Thud(sound, 0f, R(66f, 76f), 20f, 1f);
        Burst(sound, 0f, R(1500f, 1900f), 0.9f, 90f, 0.8f);
        Burst(sound, 0.045f, 700f, 0.8f, 60f, 0.4f);
        return sound;
    }

    // Many strings that do not agree, pressed hard.
    static void Strings(float[] sound, float at, float length, float low, System.Func<float, float> bend, System.Func<float, float> size)
    {
        float[] parts = { 1f, 1.06f, 1.414f, 1.5f, 2.02f, 2.13f, 2.83f, 3.18f };
        int first = (int)(at * Rate), count = Mathf.Min((int)(length * Rate), sound.Length - first);
        for (int k = 0; k < parts.Length; k++)
        {
            var body = new Filter();
            float turn = R(0f, 1f), shiver = R(7f, 13f), off = R(0f, 6f);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count, s = i / (float)Rate;
                turn = (turn + low * parts[k] * bend(t) * (1f + 0.02f * Mathf.Sin(Circle * shiver * s + off)) / Rate) % 1f;
                // The bow bites: noise that comes with the tone.
                body.Pass((turn * 2f - 1f) * (0.75f + 0.5f * R(-1f, 1f)), 2600f, 0.9f);
                sound[first + i] += (body.Low * 0.5f + body.Band * 0.9f) * size(t) * 0.22f;
            }
        }
    }

    static float[] HeComes()
    {
        float[] sound = Empty(4.6f);
        // He is there in a second and a half; what follows is for whoever runs away.
        Strings(sound, 0f, 4.5f, 310f, t => 1f + 1.1f * Mathf.Clamp01(t * 3f) + 0.3f * t, t => Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(t * 3.4f)) * Mathf.Clamp01((1f - t) * 12f));
        Hiss(sound, 0f, 4.5f, t => (900f + 3200f * Mathf.Clamp01(t * 3f), 1.6f, 0.5f * Mathf.Clamp01(t * 3f)));
        Thud(sound, 0f, 58f, 7f, 1.1f);
        return sound;
    }

    static float[] HeHasYou()
    {
        float[] sound = Empty(1.4f);
        Thud(sound, 0f, 47f, 5f, 2.2f);
        Thud(sound, 0.004f, 92f, 9f, 1.4f);
        foreach (float tone in new[] { 415f, 655f, 1180f, 1730f }) Iron(sound, 0f, tone * R(0.97f, 1.03f), 5f, 0.9f);
        Strings(sound, 0f, 1.25f, 640f, t => 1.35f - 0.45f * t, t => Mathf.Clamp01(t * 400f) * Mathf.Exp(-t * 2.6f) * 2.2f);
        Hiss(sound, 0f, 0.9f, t => (3300f - 1500f * t, 0.8f, 1.6f * Mathf.Clamp01(t * 300f) * Mathf.Exp(-t * 4f)));
        // Pressed together, so that it is loud and not only high.
        for (int i = 0; i < sound.Length; i++) sound[i] = sound[i] * 1.6f / (1f + Mathf.Abs(sound[i] * 1.6f));
        return sound;
    }
}
