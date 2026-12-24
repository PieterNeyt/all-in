using System;
using UnityEngine;
using static Instruments;

// What Instruments does not have and a trailer needs.
public static class TrailerBand
{
    const int Rate = Track.Rate;
    const float Circle = 2f * Mathf.PI;
    static float Tone(float note) => 440f * Mathf.Pow(2f, (note - 69f) / 12f);
    static float[] Empty(float seconds) => new float[(int)(seconds * Rate)];

    // A bassoon: short, dry and a little stupid.
    public static float[] Bassoon(float note, float length)
    {
        float[] sound = Empty(length);
        float turn = 0f;
        Filter nose = new Filter(), wood = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate, loud = Mathf.SmoothStep(0f, 1f, t / 0.018f) * Mathf.SmoothStep(0f, 1f, (length - t) / 0.07f) * (0.65f + 0.35f * Mathf.Exp(-t * 9f));
            turn = (turn + Tone(note) * (1f - 0.02f * Mathf.Exp(-t * 60f)) / Rate) % 1f;
            float raw = turn < 0.22f ? 1f - turn / 0.11f : 0f;
            nose.Pass(raw, 480f, 2.4f);
            wood.Pass(raw, 1150f, 2f);
            sound[i] = (nose.Band * 0.9f + wood.Band * 0.35f + 0.35f * Mathf.Sin(Circle * turn)) * loud;
        }
        return sound;
    }

    // The clock in the tower. Its hum lies an octave under the note.
    public static float[] Tower(float note, float length)
    {
        float[] sound = Empty(length);
        foreach ((float part, float size, float fall) in new[] { (0.5f, 0.55f, 0.55f), (1f, 0.8f, 0.8f), (1.006f, 0.3f, 0.8f), (1.2f, 0.4f, 1.3f), (1.5f, 0.2f, 1.8f), (2f, 0.45f, 1.7f), (2.52f, 0.2f, 3f), (3.01f, 0.2f, 3.6f), (4.2f, 0.14f, 6f), (5.4f, 0.1f, 9f) })
            for (int i = 0; i < sound.Length; i++)
            {
                float t = i / (float)Rate;
                sound[i] += size * Mathf.Sin(Circle * part * Tone(note) * t) * Mathf.Exp(-fall * t) * Mathf.Clamp01(t * 900f) * Mathf.SmoothStep(0f, 1f, (length - t) / 0.8f);
            }
        return sound;
    }

    public static float[] Tick(float pitch)
    {
        float[] sound = Empty(0.12f);
        var knock = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate;
            knock.Pass(R(-1f, 1f) * Mathf.Exp(-t * 320f), 2300f * pitch, 3f);
            sound[i] = knock.Band * 0.9f + (Mathf.Sin(Circle * 905f * pitch * t) * 0.35f + Mathf.Sin(Circle * 438f * pitch * t) * 0.3f) * Mathf.Exp(-t * 60f);
        }
        return sound;
    }

    // Deep, but bent so far that a telephone hears it too.
    public static float[] Boom(float low, float length)
    {
        float[] sound = Empty(length);
        float turn = 0f;
        var skin = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate;
            turn += low * (1f + 2.6f * Mathf.Exp(-t * 26f)) / Rate;
            skin.Pass(R(-1f, 1f) * Mathf.Exp(-t * 38f), 900f, 0.8f);
            sound[i] = ((float)Math.Tanh(Mathf.Sin(Circle * turn) * 2.2f * Mathf.Exp(-t * 1.5f)) * Mathf.Exp(-t * 1.6f) + skin.Low * 1.1f) * Mathf.SmoothStep(0f, 1f, (length - t) / 0.6f);
        }
        return sound;
    }

    // All the brass there is, in one breath: it opens and closes again.
    public static float[] Braam(float note, float length)
    {
        float[] sound = Empty(length);
        var turns = new float[7];
        for (int k = 0; k < turns.Length; k++) turns[k] = R(0f, 1f);
        Filter mouth = new Filter(), growl = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate, loud = Mathf.Clamp01(t * 140f) * Mathf.Exp(-t * 3f / length) * Mathf.SmoothStep(0f, 1f, (length - t) / (length * 0.5f)), sum = 0f;
            for (int k = 0; k < turns.Length; k++)
            {
                turns[k] = (turns[k] + Tone(note + (k % 3 == 2 ? 12f : 0f)) * (1f + (k - 3) * 0.0028f) * (1f + 0.012f * Mathf.Exp(-t * 8f)) / Rate) % 1f;
                sum += turns[k] * 2f - 1f;
            }
            float raw = (float)Math.Tanh(sum * 0.55f) * (0.82f + 0.18f * Mathf.Sin(Circle * 23f * t));
            mouth.Pass(raw, 160f + 2300f * loud * loud, 0.9f);
            growl.Pass(raw, 620f, 1.4f);
            sound[i] = (mouth.Low + growl.Band * 0.3f) * loud;
        }
        return sound;
    }

    // Breath that is drawn in: a drum that is played backwards, up to nothing.
    public static float[] Swallow(float length)
    {
        float[] sound = Empty(length);
        Filter air = new Filter(), top = new Filter();
        float turn = 0f;
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)sound.Length, noise = R(-1f, 1f), grown = Mathf.Pow(t, 2.6f);
            air.Pass(noise, 250f + 3600f * t * t, 1.1f);
            top.Pass(noise, 6800f, 0.8f);
            turn += (60f + 380f * t * t) / Rate;
            sound[i] = (air.Band + top.Band * 0.3f * t + 0.3f * Mathf.Sin(Circle * turn)) * grown * Mathf.SmoothStep(0f, 1f, (sound.Length - i) / (0.03f * Rate));
        }
        return sound;
    }

    // Too low for a small loudspeaker: there the picture is simply silent.
    public static float[] Below(float from, float to, float length)
    {
        float[] sound = Empty(length);
        float turn = 0f;
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)sound.Length;
            turn += Mathf.Lerp(from, to, t * t) / Rate;
            sound[i] = Mathf.Sin(Circle * turn) * t * Mathf.Sqrt(t) * (0.88f + 0.12f * Mathf.Sin(Circle * 1.7f * t * length)) * Mathf.SmoothStep(0f, 1f, (length - t * length) / 0.2f);
        }
        return sound;
    }
}
