using System;
using System.Collections.Generic;
using UnityEngine;

// Talks without saying anything: a buzz through three mouth shapes, one syllable per vowel of the text. Nothing is recorded.
// Everybody has a tone, a throat, a tune and a pace (Manner) of their own, so that you know who talks with your eyes shut.
public static class Babble
{
    // The three resonances of a, e, i, o, u.
    static readonly Vector3[] Mouths = { new Vector3(730, 1090, 2440), new Vector3(530, 1840, 2480), new Vector3(300, 2250, 3000), new Vector3(570, 840, 2410), new Vector3(320, 870, 2240) };

    // Size: a small head is above 1. Edge: 1.5 is a flute, 7 a saw. Tune: semitones, one after the other. Slide: where a syllable
    // ends, and Falls where a sentence ends. Nose: a honk at 1 kHz. Shout: bends the wave. Twin: a second voice below the first.
    struct Voice { public float Pitch, Size, Edge, Breath, Rough, Nose, Shout, Twin, Shiver, Slide, Falls, Loose; public float[] Tune; }

    static Voice Of(Speaker who) => who switch
    {
        // Big and slow: from the bottom of a barrel, always down.
        Speaker.Driver => new Voice { Pitch = 72f, Size = 0.76f, Edge = 3.5f, Breath = 0.06f, Rough = 0.25f, Shiver = 0.004f, Slide = 0.94f, Falls = 0.74f, Loose = 0.4f, Tune = new[] { 2f, 1f, 0f, -1f } },
        // Through his nose on one tone, and now and then his voice breaks.
        Speaker.Nerd => new Voice { Pitch = 176f, Size = 1.02f, Edge = 6f, Breath = 0.03f, Nose = 1.5f, Shiver = 0.006f, Slide = 1f, Falls = 1.06f, Loose = 0.3f, Tune = new[] { 0f, 0f, 0f, 0.5f, 0f, 0f, -0.5f, 0f, 8f } },
        // Pip hops, and everything is a question.
        Speaker.Tourist => new Voice { Pitch = 325f, Size = 1.34f, Edge = 2.2f, Breath = 0.08f, Shiver = 0.01f, Slide = 1.1f, Falls = 1.4f, Loose = 1f, Tune = new[] { 0f, 4f, 0f, 7f, 2f, 5f } },
        // Barks: first loud and high, then flat.
        Speaker.Bro => new Voice { Pitch = 104f, Size = 0.9f, Edge = 7f, Breath = 0.1f, Rough = 0.9f, Shout = 1f, Slide = 0.86f, Falls = 0.7f, Loose = 0.6f, Tune = new[] { 5f, 0f, 0f, 3f, 0f } },
        // Smooth as oil, up and down like a lullaby, and a little too friendly at the end.
        Speaker.Host => new Voice { Pitch = 122f, Size = 0.96f, Edge = 1.7f, Breath = 0.12f, Twin = 0.25f, Shiver = 0.02f, Slide = 1.04f, Falls = 1.12f, Loose = 0.15f, Tune = new[] { 0f, 2f, 4f, 7f, 5f, 4f, 2f, -1f } },
        // Hardly a tone left, only air.
        Speaker.Guest => new Voice { Pitch = 92f, Size = 0.9f, Edge = 2f, Breath = 1.3f, Rough = 1f, Shiver = 0.01f, Slide = 0.9f, Falls = 0.8f, Loose = 0.8f, Tune = new[] { 0f, -1f } },
        // Down and up again as if there is an audience, with a rattle.
        Speaker.Gerald => new Voice { Pitch = 222f, Size = 1.1f, Edge = 5f, Breath = 0.1f, Rough = 0.8f, Twin = 0.6f, Shiver = 0.045f, Slide = 1.22f, Falls = 0.6f, Loose = 1.5f, Tune = new[] { 9f, 0f, -3f, 5f, -5f, 2f } },
        // The evening voice: low, slow and never surprised.
        Speaker.Radio => new Voice { Pitch = 108f, Size = 1f, Edge = 4f, Breath = 0.08f, Shiver = 0.012f, Slide = 0.97f, Falls = 0.82f, Loose = 0.2f, Tune = new[] { 3f, 1f, 2f, 0f, -1f } },
        _ => throw new ArgumentOutOfRangeException(nameof(who)),
    };

    // The pit boss: low, hollow and polite, on two tones, with something below it that says the same. Every sentence sinks away.
    static readonly Voice Dealer = new Voice { Pitch = 84f, Size = 0.84f, Edge = 2.4f, Breath = 0.4f, Rough = 0.4f, Nose = 0.35f, Twin = 0.6f, Shiver = 0.005f, Slide = 0.98f, Falls = 0.66f, Loose = 0.12f, Tune = new[] { 0f, 0f, 3f, 0f, -2f } };

    public static float[] SayDealer(Line line, int seed) => Say(line, seed, Dealer);

    public static float[] Say(Line line, int seed) => Say(line, seed, Of(line.Who));

    static float[] Say(Line line, int seed, Voice voice)
    {
        var random = new System.Random(seed);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        int count = (int)((line.Length + 0.3f) * Track.Rate), note = 0;
        var pitch = new float[count];
        var loud = new float[count];
        var hiss = new float[count];
        var mouth = new Vector3[count];

        List<Plan.Syllable> syllables = Manner.Syllables(line);
        foreach (Plan.Syllable syllable in syllables)
        {
            (float at, float length, char before, bool isLast, bool isAsked) = (syllable.At, syllable.Length, syllable.Before, syllable.IsLast, syllable.IsAsked);
            float tone = voice.Pitch * Mathf.Pow(2f, (voice.Tune[note++ % voice.Tune.Length] + voice.Loose * R(-1f, 1f)) / 12f), slide = isAsked ? 1.45f : isLast ? voice.Falls : voice.Slide * R(0.97f, 1.03f);
            Vector3 from = Mouths[syllable.Vowel] * voice.Size, to = Vector3.Lerp(from, Mouths[random.Next(5)] * voice.Size, 0.4f);
            int first = (int)(at * Track.Rate), size = (int)(length * Track.Rate);
            // Every sentence begins its tune again.
            if (isLast) note = 0;
            for (int i = 0; i < size && first + i < count; i++)
            {
                float t = i / (float)size;
                pitch[first + i] = tone * Mathf.Lerp(1f, slide, t * t);
                loud[first + i] = Mathf.Clamp01(i / 700f) * Mathf.Clamp01((size - i) / Mathf.Min(1800f, size * 0.4f)) * Mathf.Lerp(1f, 0.7f, t);
                mouth[first + i] = Vector3.Lerp(from, to, t);
            }
            // S, f and t become air in front of the vowel.
            float air = "sfzxhc".IndexOf(before) >= 0 ? 0.075f : "tkpdbg".IndexOf(before) >= 0 ? 0.018f : 0f;
            for (int i = 0; i < air * Track.Rate; i++)
            {
                int place = first - (int)(air * Track.Rate) + i;
                if (place >= 0) hiss[place] = Mathf.Sin(Mathf.PI * i / (air * Track.Rate)) * 0.3f;
            }
        }

        var sound = new float[count];
        Filter one = new Filter(), two = new Filter(), three = new Filter(), nose = new Filter(), air2 = new Filter(), soft = new Filter();
        float phase = 0f, second = 0f, tune = voice.Pitch, peak = 0.001f, flat = 1f / (voice.Edge + 1f);
        Vector3 shape = Mouths[0] * voice.Size;
        for (int i = 0; i < count; i++)
        {
            if (pitch[i] > 0f)
            {
                tune += (pitch[i] - tune) * 0.004f;
                shape = Vector3.Lerp(shape, mouth[i], 0.004f);
            }
            float noise = R(-1f, 1f), shiver = 1f + voice.Shiver * Mathf.Sin(i * 2f * Mathf.PI * 5.2f / Track.Rate);
            phase = (phase + tune * shiver / Track.Rate) % 1f;
            second = (second + tune * 1.012f * 0.5f / Track.Rate) % 1f;
            float buzz = (Mathf.Pow(1f - phase, voice.Edge) - flat) * 2f + voice.Twin * (Mathf.Pow(1f - second, 4f) - 0.2f) * 2f;
            buzz *= 1f - voice.Rough * 0.5f * (0.5f + 0.5f * Mathf.Sin(phase * Mathf.PI + i * 2f * Mathf.PI * 31f / Track.Rate));
            float source = (buzz + noise * voice.Breath) * loud[i];
            one.Pass(source, shape.x, 7f);
            two.Pass(source, shape.y, 10f);
            three.Pass(source, shape.z, 11f);
            nose.Pass(source, 1000f, 5f);
            air2.Pass(noise * hiss[i], 5200f, 1.2f);
            float said = one.Band * (1f - 0.35f * Mathf.Min(1f, voice.Nose)) + two.Band * 0.62f + three.Band * 0.3f + nose.Band * voice.Nose + source * 0.1f;
            if (voice.Shout > 0f) said = (float)Math.Tanh(said * 3f * voice.Shout) * 0.6f;
            soft.Pass(said, 5200f, 0.7f);
            sound[i] = soft.Low + air2.Band * 0.5f;
            peak = Mathf.Max(peak, Mathf.Abs(sound[i]));
        }
        for (int i = 0; i < count; i++) sound[i] /= peak;
        return sound;
    }
}
