using System;
using System.Linq;
using UnityEngine;
using static Instruments;
using static TrailerBand;

// One tune of four notes: D, F sharp, A and then a wrong one, half a tone under the A. By day somebody corrects the mistake at once.
// At night the F sharp has become an F, and nobody corrects anything. Every part is written in beats; how long a beat lasts follows from timing.txt.
public class TrailerScore
{
    static readonly int[] Night = { 74, 77, 81, 80 };

    // The same music, near and at the far end of the hall.
    public readonly Track Dry, Far;
    readonly TrailerTable.Part part;
    float Beat => part.Beat;
    float Length => part.End - part.Start;

    public TrailerScore(TrailerTable.Part part)
    {
        this.part = part;
        Dry = new Track(Length + 6f);
        Far = new Track(Length + 6f);
        Action play = part.Kind switch
        {
            "behind" => Behind,
            "ticks" => Ticks,
            "stare" => Stare,
            "waltz" => Waltz,
            "rundown" => RunDown,
            "under" => Under,
            "drag" => Dragged,
            "solemn" => Solemn,
            "tired" => Tired,
            "warm" => Warm,
            "run" => Running,
            "name" => Name,
            _ => throw new ArgumentException($"No music is called {part.Kind}.")
        };
        play();
    }

    void Near(float beat, float[] sound, float loud, float side = 0f) => Dry.Add(beat * Beat, sound, loud, side);
    void Away(float beat, float[] sound, float loud, float side = 0f) => Far.Add(beat * Beat, sound, loud, side);
    void Both(float beat, float[] sound, float loud, float side = 0f)
    {
        Near(beat, sound, loud, side);
        Away(beat, sound, loud * 0.6f, -side * 0.5f);
    }

    // The whole part swells, from this to its full size at the end.
    void Grow(float from)
    {
        foreach (float[] side in new[] { Dry.Left, Dry.Right, Far.Left, Far.Right })
            for (int i = 0; i < side.Length; i++) side[i] *= Mathf.Lerp(from, 1f, i / (Length * Track.Rate));
    }

    // It is there from the first picture, and it comes closer.
    void Behind()
    {
        Near(0f, Boom(36f, 1.6f), 0.35f);
        foreach ((float note, float loud, float side) in new[] { (38f, 0.3f, 0f), (39f, 0.2f, 0.5f), (45.1f, 0.14f, -0.5f) }) Near(0f, Strings(note, Length + 0.3f, 0.02f, 0.3f, 520f), loud, side);
        foreach ((float note, float side) in new[] { (50f, -0.5f), (51f, 0.5f), (56f, 0f) }) Away(0f, Strings(note, Length + 0.3f, Length * 1.2f, 0.3f, 1500f, 0.4f, 0.6f), 0.55f, side);
        Grow(0.4f);
    }

    void Ticks()
    {
        for (int i = 0; i < part.Beats; i++) Both(i, Tick(i % 2 == 0 ? 1f : 0.82f), 0.3f, 0.3f);
    }

    // One high string that holds its breath until there is none left.
    void Stare()
    {
        Both(0f, Strings(86f, Length, 0.25f, Length - 0.3f, 3400f), 0.3f, -0.3f);
        Away(0f, Strings(85f, Length * 0.7f, 0.5f, Length * 0.5f, 2600f, 0.3f), 0.16f, 0.5f);
    }

    static readonly (float at, int note)[] Merry = { (0f, 74), (1f, 78), (2f, 81), (3f, 80), (4f, 81), (5f, 78), (6f, 76), (7f, 79), (8f, 83), (9f, 82), (10f, 83), (11f, 79), (12f, 81), (13f, 78), (14f, 74), (15f, 73), (16f, 74) };
    static readonly int[][] Steps = { new[] { 38, 57, 62, 66 }, new[] { 38, 57, 62, 66 }, new[] { 40, 59, 64, 67 }, new[] { 35, 59, 62, 67 }, new[] { 38, 57, 62, 66 }, new[] { 33, 57, 61, 67 } };

    // Sneaking with a bag full of somebody else's candlesticks. The left leg is shorter than the right one: every second bar misses its last step.
    void Waltz()
    {
        for (int bar = 0; bar * 3 < part.Beats; bar++)
        {
            int[] chord = Steps[bar % 6];
            float at = bar * 3f;
            Near(at, Bassoon(chord[0] + 12, Beat * 0.5f), 0.34f, -0.2f);
            Near(at, Pluck(chord[0] + 12, 0.9f, 0.35f), 0.3f);
            for (int k = 1; k < (bar % 2 == 0 ? 3 : 2); k++)
                foreach (int note in chord.Skip(1)) Both(at + k + 0.04f * k, Pluck(note, 0.3f, 0.4f), 0.13f, k * 0.6f - 0.9f);
        }
        for (int i = 0; i < part.Beats; i++) Near(i, Tick(i % 2 == 0 ? 1f : 0.82f), i % 2 == 0 ? 0.12f : 0.05f, 0.35f);
        foreach ((float at, int note) in Merry.Where(n => n.at < part.Beats))
        {
            Both(at, Tooth(note, 1f + 0.003f * Mathf.Sin(note * 2.7f)), 0.24f, 0.2f);
            Near(at, Pluck(note - 12, 0.7f, 0.6f), 0.32f, 0.1f);
        }
    }

    // The spring is empty: every tooth later than the one before it, and flatter.
    void RunDown()
    {
        float[] when = { 0f, 0.2f, 0.46f, 0.8f };
        for (int i = 0; i < 4; i++)
        {
            float at = when[i] * part.Beats;
            Both(at, Tooth(Night[i], 1f - 0.011f * i), 0.3f, 0.2f);
            Near(at, Pluck(Night[i] - 12, 0.9f, 0.45f), 0.3f - 0.05f * i, 0.1f);
            Near(at, Tick(0.95f - 0.08f * i), 0.16f, 0.3f);
        }
        Near(0f, Bassoon(50, 0.3f), 0.3f, -0.2f);
        Away(0f, Strings(44f, Length + 0.1f, Length, 0.1f, 600f, 0f, -1f), 0.3f);
    }

    void Under() => Near(0f, Below(44f, 57f, Length + 0.3f), 1f);

    // One low string that is pulled over the floor.
    void Dragged()
    {
        Both(0f, Strings(38f, Length * 0.55f, 0.15f, 0.5f, 700f, 0f, -0.4f), 0.5f, -0.2f);
        Both(part.Beats * 0.5f, Strings(37.6f, Length * 0.5f + 0.4f, 0.2f, 0.8f, 600f, 0f, -0.6f), 0.45f, -0.2f);
    }

    // A small organ for a small funeral. One finger lies on the wrong key.
    void Solemn()
    {
        foreach (int note in new[] { 38, 50, 53, 57, 62 }) Both(0f, Organ(note, Length - 0.35f), 0.14f, (note % 3 - 1) * 0.3f);
        Both(0f, Organ(56, Length - 0.2f), 0.12f, 0.3f);
    }

    // The tune of the waltz, on toes, by the only one that is left.
    void Tired()
    {
        foreach ((float at, int note, float length) in new[] { (0f, 50, 0.45f), (1.05f, 54, 0.45f), (2.12f, 57, 0.5f), (3.15f, 56, 1.6f) })
        {
            Both(at, Bassoon(note - 0.012f * at * at, Beat * length), 0.4f, -0.15f);
            Near(at, Pluck(note - 12, 0.7f, 0.3f), 0.14f);
        }
        Near(part.Beats - 1f, Pluck(38, 1f, 0.3f), 0.2f);
    }

    // Almost a consolation. The wrong note lies in the middle of it and stays.
    void Warm()
    {
        foreach ((int note, float side) in new[] { (38, 0f), (45, 0.4f), (54, -0.4f), (56, 0.6f), (61, -0.6f) }) Both(0f, Strings(note, Length + 0.12f, 0.6f, 0.12f, 1100f), 0.3f, side);
    }

    // Every beat there is a little more. After the eighth beat the drums go half as fast and everything else twice.
    void Running()
    {
        int[] steps = { 0, 12, 0, 7, 0, 12, 6, 1 };
        for (int beat = 0; beat < part.Beats; beat++)
        {
            float grown = beat / (part.Beats - 1f);
            bool isLate = beat >= 8;
            int up = beat / 4 * 3, parts = isLate ? 4 : 2;
            for (int k = 0; k < parts; k++)
            {
                float at = beat + k / (float)parts;
                int step = beat * parts + k;
                Near(at, Strings(38 + up + steps[step % 8], Beat * 0.8f / parts, 0.005f, 0.03f, 1500f + 2200f * grown), 0.34f, step % 2 * 0.5f - 0.25f);
                Near(at, Tick(step % 2 == 0 ? 1.15f : 0.9f), 0.2f + 0.14f * grown, 0.4f);
                if (beat >= 2) Near(at, Tap(k % 2 == 0 ? 3000f : 5200f, 0.05f), 0.05f + 0.12f * grown, -0.4f);
                if (beat >= 4 || k == 0) Near(at, Drum(k == 0 ? 33 : 40, 0.3f), k == 0 ? 0.4f : 0.16f + 0.2f * grown, k % 2 * 0.4f);
            }
            if (!isLate || beat % 2 == 0) Both(beat, Boom(isLate ? 36f : 44f, isLate ? 0.95f : 0.45f), isLate ? 0.75f : 0.45f);
            int note = Night[beat % 4] + up;
            Both(beat, Bassoon(note - 24, Beat * 0.8f), 0.36f, -0.2f);
            Both(beat, Bassoon(note - 36, Beat * 0.8f), 0.26f, 0.2f);
            Both(beat, Tooth(note, 1f), 0.16f + 0.1f * grown, 0.4f);
            foreach ((float high, float side) in new[] { (62f, -0.6f), (63f, 0.6f) }) Both(beat, Strings(high + beat, Beat + 0.04f, 0.03f, 0.04f, 1800f + 2200f * grown, 0.6f), 0.05f + 0.13f * grown, side);
        }
        Grow(0.6f);
    }

    // Under the name the box plays its four notes, one after the other, and leaves the last one hanging.
    void Name()
    {
        for (int i = 0; i < 4; i++) Both(i == 3 ? part.Beats - 1f : i, Tooth(Night[i], i == 3 ? 0.988f : 0.997f), 0.3f, 0.2f);
    }
}
