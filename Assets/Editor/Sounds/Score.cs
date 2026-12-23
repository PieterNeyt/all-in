using System.Linq;
using UnityEngine;
using static Instruments;

// The music, written to the picture. Every scene has its own: a holiday, a doubt, an arrival, a trap, a host and a door that closes.
public static class Score
{
    public static Track Make()
    {
        var music = new Track(Plan.Duration);
        Holiday(music, 1.2f, Plan.Reading - 0.2f);
        Doubt(music, Plan.Reading + 0.1f);
        Procession(music, Plan.Arrival);
        Trap(music, Plan.Courtyard);
        Host(music, 39.9f);
        Enter(music, Plan.Unload);
        return music;
    }

    static void Chord(Track music, float at, float length, float loud, float attack, float bright, params int[] notes)
    {
        for (int i = 0; i < notes.Length; i++) music.Add(at, Strings(notes[i], length + 0.5f, attack, 0.6f, bright), loud, (i % 2 == 0 ? -1f : 1f) * 0.12f * i);
    }

    // Light and a little silly: plucked strings in a major key.
    static void Holiday(Track music, float start, float end)
    {
        const float beat = 0.4f;
        int[][] chords = { new[] { 48, 64, 67 }, new[] { 45, 60, 64 }, new[] { 41, 60, 65 }, new[] { 43, 59, 65 } };
        int[][] tune = { new[] { 79, 0, 76, 0, 72, 74 }, new[] { 76, 0, 0, 72, 69, 0 }, new[] { 72, 0, 69, 0, 65, 67 }, new[] { 71, 0, 74, 0, 79, 0 } };
        for (int bar = 0; start + bar * beat * 3f < end; bar++)
        {
            float at = start + bar * beat * 3f;
            music.Add(at, Pluck(chords[bar % 4][0], 1f, 0.3f), 0.3f);
            for (int k = 1; k < 3; k++)
                foreach (int note in chords[bar % 4].Skip(1)) music.Add(at + k * beat + R(0f, 0.012f), Pluck(note, 0.32f, 0.45f), 0.11f, k == 1 ? -0.3f : 0.3f);
            // The tune steps aside as soon as they talk, and comes back when we are outside.
            if (bar < 5 || at >= Plan.Passing - 0.1f) for (int k = 0; k < 6; k++) if (tune[bar % 4][k] != 0) music.Add(at + k * beat / 2f, Pluck(tune[bar % 4][k], 0.9f, 0.7f), 0.2f, 0.15f);
        }
    }

    // The same strings, but they start to hesitate.
    static void Doubt(Track music, float start)
    {
        int[] steps = { 45, 60, 64, 45, 60, 63, 44, 59, 62, 40 };
        for (int i = 0; i < steps.Length; i++) music.Add(start + i * 0.5f + i * i * 0.006f, Pluck(steps[i], 0.7f, 0.35f), 0.2f * (1f - i * 0.05f), i % 3 * 0.2f - 0.2f);
        music.Add(Plan.Arrival - 2.1f, Strings(28, 2.4f, 0.8f, 0.9f, 500f), 0.3f);
        music.Add(Plan.Arrival - 1.5f, Tooth(87, 1f), 0.08f, 0.3f);
        music.Add(Plan.Arrival - 1.1f, Tooth(86, 0.995f), 0.07f, -0.3f);
        music.Add(Plan.Arrival - 1.1f, Rush(1.1f, 300f, 5000f), 0.16f);
    }

    // The castle in full: horns, choir and drums, proud and in minor.
    static void Procession(Track music, float start)
    {
        const float bar = 1.55f;
        int[][] chords = { new[] { 38, 50, 57, 62, 65 }, new[] { 34, 46, 58, 62, 65 }, new[] { 31, 43, 58, 62, 67 }, new[] { 33, 45, 57, 61, 64 } };
        int[][] tune = { new[] { 62, 69, 67, 65 }, new[] { 65, 70, 69, 62 }, new[] { 67, 70, 74, 70 }, new[] { 69, 67, 64, 61 } };
        for (int b = 0; b < 4; b++)
        {
            float at = start + b * bar;
            Chord(music, at, bar, 0.115f, 0.06f, 2600f, chords[b]);
            foreach (int note in chords[b].Skip(2)) music.Add(at, Choir(note + 12, bar + 0.5f, 0.25f, 0.6f, 0.9f), 0.13f, note % 3 * 0.2f - 0.2f);
            music.Add(at, Drum(38, 1.4f), 0.4f);
            music.Add(at + bar * 0.75f, Drum(33, 0.7f), 0.24f);
            music.Add(at + bar * 0.875f, Drum(33, 0.7f), 0.28f);
            for (int k = 0; k < 4; k++)
            {
                music.Add(at + k * bar / 4f, Horn(tune[b][k], bar / 4f + 0.12f, 2300f), 0.26f, -0.1f);
                music.Add(at + k * bar / 4f, Horn(tune[b][k] - 12, bar / 4f + 0.12f, 1500f), 0.2f, 0.15f);
            }
            for (int k = 0; k < 16; k++) music.Add(at + k * bar / 16f, Strings(chords[b][2 + k % 3] + 12, 0.16f, 0.01f, 0.06f, 3200f), 0.05f, 0.35f);
        }
        music.Add(start, Bell(196f, 4.5f), 0.12f);
        music.Add(start + bar * 2f, Bell(174.6f, 4.5f), 0.1f);
    }

    // The gate takes the music over. After the slam nothing is left.
    static void Trap(Track music, float start)
    {
        music.Add(start, Strings(38, Plan.GateShut - start + 0.05f, 0.1f, 0.05f, 700f), 0.2f);
        music.Add(start + 0.4f, Strings(45, Plan.GateShut - start - 0.35f, 1f, 0.05f, 900f, 0.7f), 0.12f, -0.3f);
        music.Add(Plan.GateMoves, Strings(56, Plan.GateShut - Plan.GateMoves, 1.6f, 0.04f, 1900f, 0.8f, 1f), 0.13f, 0.3f);
        for (float at = start + 0.2f; at < Plan.GateShut - 0.1f; at += 0.62f) music.Add(at, Drum(29, 0.6f), 0.2f);
        music.Add(Plan.GateShut, Drum(24, 2.2f), 0.5f);
    }

    // Friendly manners over a hole in the ground: a low hum, a heart, breathing, a music box that is wrong.
    static void Host(Track music, float start)
    {
        float end = Plan.Unload, length = end - start;
        music.Add(start, Strings(26, length, 4f, 0.3f, 420f), 0.3f);
        music.Add(start + 2f, Strings(26.35f, length - 2f, 4f, 0.3f, 380f), 0.24f, 0.4f);
        music.Add(Plan.HostSpeaks, Strings(32, end - Plan.HostSpeaks, 3f, 0.3f, 480f), 0.2f, -0.4f);
        for (float at = Plan.HostSpeaks; at < end - 0.5f; at += 1.3f)
        {
            music.Add(at, Drum(26, 0.5f), 0.26f);
            music.Add(at + 0.26f, Drum(25, 0.5f), 0.17f);
        }
        // Two voices that stand too close to each other.
        foreach ((float at, float note, float long_) in new[] { (Plan.HostSpeaks + 2.4f, 50f, 3f), (Plan.HostSpeaks + 2.6f, 51f, 3f), (Plan.LightsFail + 0.9f, 49f, 3.4f), (Plan.LightsFail + 1f, 50f, 3.4f), (51.1f, 56f, 2f), (51.3f, 57f, 1.8f) })
            music.Add(at, Choir(note, long_, 1.2f, 0.5f, 0.15f), 0.3f, note % 2f == 0f ? -0.4f : 0.4f);
        music.Add(51f, Strings(80, end - 51f, 2.4f, 0.1f, 3000f, 0.8f, 1f), 0.05f, 0.2f);
        music.Add(51f, Strings(81, end - 51f, 2.4f, 0.1f, 3000f, 0.8f, 1f), 0.05f, -0.2f);
        int[] tune = { 79, 76, 72, 74, 75, 72, 68, 66 };
        for (int i = 0; i < tune.Length; i++) music.Add(start + 0.6f + i * (0.95f + i * 0.09f), Tooth(tune[i], 1f + R(-0.02f, 0.012f)), 0.055f, R(-0.4f, 0.4f));
    }

    // The holiday tune of the van, but in minor and on tiptoe. It grows with every step and is cut off by the doors.
    static void Enter(Track music, float start)
    {
        const float beat = 0.44f;
        int[][] chords = { new[] { 38, 53, 57 }, new[] { 37, 52, 57 }, new[] { 36, 51, 57 }, new[] { 35, 50, 56 } };
        int[][] tune = { new[] { 77, 0, 74, 0, 69, 70 }, new[] { 76, 0, 73, 0, 69, 0 }, new[] { 75, 0, 72, 0, 69, 70 }, new[] { 74, 0, 71, 0, 68, 0 } };
        for (int bar = 0; start + bar * beat * 3f < Plan.DoorsShut - 0.4f; bar++)
        {
            float at = start + bar * beat * 3f, grown = Mathf.InverseLerp(start, Plan.DoorsMove, at);
            int[] chord = chords[bar % 4];
            music.Add(at, Pluck(chord[0], 1.1f, 0.3f), 0.32f);
            for (int k = 1; k < 3; k++) foreach (int note in chord.Skip(1)) music.Add(at + k * beat, Pluck(note, 0.25f, 0.4f), 0.1f, k == 1 ? -0.3f : 0.3f);
            for (int k = 0; k < 6; k++)
                if (tune[bar % 4][k] != 0) music.Add(at + k * beat / 2f, bar % 8 < 4 ? Pluck(tune[bar % 4][k], 0.8f, 0.6f) : Tooth(tune[bar % 4][k], 0.997f), bar % 8 < 4 ? 0.17f : 0.09f, 0.15f);
            if (at < Plan.Stairs - 1f) continue;
            foreach (int note in chord) music.Add(at, Strings(note, beat * 3f + 0.2f, 0.25f, 0.2f, 900f + 1800f * grown), 0.09f * grown, note % 3 * 0.3f - 0.3f);
            music.Add(at, Drum(26, 0.8f), 0.24f * grown);
            if (at < Plan.Leave - 0.5f) continue;
            foreach (int note in chord) music.Add(at, Organ(note, beat * 3f), 0.06f);
            music.Add(at, Choir(chord[2] + 12, beat * 3f + 0.3f, 0.2f, 0.3f, 0.8f), 0.16f, -0.2f);
            music.Add(at, Choir(chord[1] + 12, beat * 3f + 0.3f, 0.2f, 0.3f, 0.8f), 0.16f, 0.2f);
        }
        music.Add(Plan.DoorsShut, Drum(24, 2.4f), 0.5f);
        // And then only a small happy tune, far away.
        int[] last = { 79, 76, 72, 73 };
        for (int i = 0; i < last.Length * 2; i++) music.Add(Plan.DoorsShut + 0.9f + i * 0.5f + (i > 3 ? 1.2f : 0f), Tooth(last[i % 4] - (i > 3 ? 12 : 0), i > 3 ? 0.985f : 1f), 0.09f);
        foreach (int note in new[] { 26, 38, 45 }) music.Add(Plan.DoorsShut + 0.6f, Strings(note, 7f, 1.6f, 2f, 520f), 0.17f);
        foreach (int note in new[] { 62, 65, 69 }) music.Add(Plan.DoorsShut + 1.4f, Choir(note, 5.8f, 1.8f, 1.6f, 0.7f), 0.1f, (note - 65) * 0.12f);
    }
}
