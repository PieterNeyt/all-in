using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using static Instruments;

// Music, voices and noises of the trailer in one file. 120 beats a minute, so a bar is two seconds and every cut can fall on a beat.
public static class TrailerSound
{
    const float Beat = 0.5f;
    // The tune of the holiday, and the same one after dark.
    static readonly int[] Sunny = { 79, 76, 72, 74, 76, 72, 69, 72, 69, 65, 67, 71, 74, 79 }, Dark = { 77, 74, 69, 70, 76, 73, 69, 75, 72, 69, 70, 74, 71, 68 };
    static readonly float[] SunnyLong = { 1f, 1f, 1f, 1f, 1f, 1f, 2f, 1f, 1f, 1f, 1f, 1f, 1f, 2f };
    // D minor, then the ground slides away.
    static readonly int[][] Chords = { new[] { 38, 50, 57, 62, 65 }, new[] { 34, 46, 58, 62, 65 }, new[] { 39, 51, 58, 63, 67 }, new[] { 33, 45, 57, 61, 64 } };

    public static string Make(string planned, string root, string path)
    {
        TrailerPlan plan = TrailerPlan.Read(planned);
        Track dry = new Track(plan.duration), far = new Track(plan.duration), voices = new Track(plan.duration), noises = new Track(plan.duration);
        Hook(dry);
        Welcome(dry, far);
        Tied(dry, far);
        Hunt(dry, far);
        Faster(dry, far);
        Scare(dry);
        Dinner(far);
        Title(dry, far);
        End(dry, far);

        foreach (TrailerPlan.Word word in plan.lines)
        {
            Line line = TrailerPlan.LineOf(word);
            float[] spoken = word.clip == "" ? Babble.Say(line, word.text.Length) : Read(Path.Combine(root, $"Assets/Resources/Voices/{word.clip}.wav"));
            Level(spoken, 0.17f);
            voices.Add(word.start, spoken, 1f);
        }
        foreach (TrailerPlan.Noise noise in plan.sounds)
        {
            float[] sound = Read(Path.Combine(root, $"Assets/Sounds/{noise.clip}.wav"));
            float peak = sound.Max(Mathf.Abs), cut = plan.shots.Find(s => noise.at < s.end).end - noise.at;
            // What belongs to a picture goes with it.
            for (int i = 0; i < sound.Length; i++) sound[i] *= Mathf.Clamp01((cut + 0.35f - i / (float)Track.Rate) / 0.35f);
            noises.Add(noise.at, sound, noise.loud * 0.55f / Mathf.Max(peak, 0.01f), noise.side);
        }

        var all = new Track(plan.duration);
        far.Mix(dry, t => 0.35f);
        // Whoever speaks is heard; the silence and the black are really silent.
        float Under(float t) => Hole(t) * plan.lines.Aggregate(1f, (loud, w) => Mathf.Min(loud, Mathf.Lerp(1f, 0.42f, Mathf.Clamp01((t - w.start + 0.15f) * 6f) * Mathf.Clamp01((w.start + TrailerPlan.LineOf(w).Length + 0.25f - t) * 4f))));
        all.Mix(dry, Under);
        all.Mix(far.Echo(2.6f), t => Under(t) * 0.55f);
        all.Mix(voices, t => 1f);
        all.Mix(voices.Echo(1.1f), t => t > 11.5f && t < 13.5f ? 0f : 0.16f);
        all.Mix(noises, Quiet);
        all.Mix(noises.Echo(1.8f), t => 0.2f * Quiet(t));
        float loudest = Mathf.Max(all.Left.Max(Mathf.Abs), all.Right.Max(Mathf.Abs));
        for (int i = 0; i < all.Length; i++)
        {
            float t = i / (float)Track.Rate, ends = Mathf.Clamp01((plan.duration - t) / 0.6f) * 0.69f / loudest;
            (all.Left[i], all.Right[i]) = (all.Left[i] * ends, all.Right[i] * ends);
        }
        all.Save(path);
        return $"{path}: {plan.duration} s, {plan.lines.Count} lines, {plan.sounds.Count} noises";
    }

    // Where the music may not be heard at all, also not its echo.
    static float Hole(float t) => t < 60f ? Mathf.Clamp01((60.35f - t) * 4f) : t < 64.5f ? 0f : t < 66f ? 1f : t < 67.5f ? Mathf.Clamp01((66.5f - t) * 3f) : t > 79.4f && t < 82.5f ? Mathf.Clamp01((79.9f - t) * 2f) : 1f;

    // Nothing that was started before the black goes on in it.
    static float Quiet(float t) => t > 66f && t < 67.5f ? Mathf.Clamp01((66.9f - t) * 1.2f) : t > 60f && t < 60.5f ? Mathf.Clamp01((60.5f - t) * 2f) : 1f;

    static void Level(float[] sound, float loud)
    {
        float sum = 0f;
        int heard = 0;
        foreach (float x in sound) if (Mathf.Abs(x) > 0.01f) (sum, heard) = (sum + x * x, heard + 1);
        float size = loud / Mathf.Sqrt(sum / Mathf.Max(1, heard));
        for (int i = 0; i < sound.Length; i++) sound[i] *= size;
    }

    static void Chord(Track to, float at, float length, float loud, float bright, float shiver, params int[] notes)
    {
        for (int i = 0; i < notes.Length; i++) to.Add(at, Strings(notes[i], length, 0.12f, 0.3f, bright, shiver), loud, (i % 3 - 1) * 0.5f);
    }

    // Everybody at once.
    static void Hit(Track dry, Track far, float at, float size, int root = 38)
    {
        dry.Add(at, Drum(26, 1.6f), 0.9f * size);
        dry.Add(at, Drum(33, 0.8f), 0.6f * size);
        far.Add(at, Horn(root, 0.9f, 1500f), 0.5f * size, -0.3f);
        far.Add(at, Horn(root + 7, 0.9f, 1300f), 0.35f * size, 0.3f);
        far.Add(at, Strings(root + 24, 0.8f, 0.01f, 0.5f, 3200f), 0.3f * size);
        far.Add(at, Strings(root + 25, 0.8f, 0.01f, 0.5f, 3200f), 0.2f * size);
    }

    static void Tune(Track to, float at, int[] notes, float beat, float loud, bool isBox)
    {
        for (int i = 0; i < notes.Length; i++)
        {
            if (isBox) to.Add(at, Tooth(notes[i], 1f + R(-0.003f, 0.003f)), loud, i % 2 == 0 ? -0.2f : 0.2f);
            else to.Add(at, Pluck(notes[i] - 12, 0.9f, 0.55f), loud, i % 2 == 0 ? -0.3f : 0.3f);
            at += beat * SunnyLong[i];
        }
    }

    // Running, before anybody knows why.
    static void Hook(Track dry)
    {
        for (int i = 0; i < 10; i++)
        {
            dry.Add(i * 0.25f, Drum(i % 4 == 0 ? 28 : 35, 0.5f), i % 2 == 0 ? 0.75f : 0.45f, i % 2 * 0.3f - 0.15f);
            dry.Add(i * 0.25f, Strings(38 + (i > 5 ? 1 : 0), 0.22f, 0.01f, 0.08f, 1700f), 0.5f);
        }
        Chord(dry, 0f, 2.5f, 0.16f, 2600f, 0.8f, 74, 75, 81);
        dry.Add(0.4f, Rush(2.1f, 300f, 5200f), 0.55f);
        dry.Add(2.36f, Tap(900f, 0.05f), 0.3f);
    }

    // The holiday: music box, plucks, sun. One tooth of it is bent.
    static void Welcome(Track dry, Track far)
    {
        Tune(far, 3f, new[] { 79, 76, 72, 74 }, Beat, 0.32f, true);
        Tune(far, 5f, Sunny, 0.5f, 0.3f, true);
        foreach ((float at, int[] notes) in new[] { (5f, new[] { 48, 55, 64 }), (7f, new[] { 45, 52, 60 }), (9f, new[] { 41, 53, 57 }), (11f, new[] { 43, 50, 59 }) })
        {
            Chord(far, at, 2.1f, 0.15f, 1100f, 0f, notes);
            for (int i = 0; i < 4; i++) dry.Add(at + i * Beat, Pluck(notes[i % 3], 0.8f, 0.4f), 0.3f, i * 0.2f - 0.3f);
        }
        Tune(far, 12.5f, new[] { 79, 76 }, Beat, 0.25f, true);
        far.Add(13.5f, Tooth(73, 0.975f), 0.35f);
        Chord(far, 13.5f, 2.6f, 0.13f, 700f, 0.3f, 37, 49, 56);
        dry.Add(15.25f, Drum(29, 0.8f), 0.7f);
        // The hall is really grand, and he knows it.
        dry.Add(16f, Drum(26, 1.8f), 0.7f);
        foreach (int note in new[] { 36, 48, 55, 60, 64 }) far.Add(16f, Organ(note, 2.9f), 0.07f, (note % 3 - 1) * 0.4f);
        foreach (int note in new[] { 60, 64, 67, 72 }) far.Add(16f, Choir(note, 3f, 0.4f, 0.8f, 0.9f), 0.2f, (note % 3 - 1) * 0.5f);
    }

    static void Tied(Track dry, Track far)
    {
        Chord(far, 18.9f, 6.2f, 0.12f, 600f, 0.4f, 38, 45, 53);
        Tune(far, 19.25f, new[] { 77, 74, 69, 70, 76, 73, 69 }, Beat, 0.25f, true);
        for (float t = 19f; t < 25f; t += 1f)
        {
            dry.Add(t, Drum(28, 0.5f), 0.4f);
            dry.Add(t + 0.22f, Drum(26, 0.5f), 0.28f);
        }
        Hit(dry, far, 21.95f, 0.65f);
        for (int i = 0; i < 6; i++) dry.Add(25.25f + i * 0.25f, Drum(33 + i, 0.5f), 0.4f + i * 0.06f);
        Hit(dry, far, 26.75f, 0.9f);
        // He leaves, and takes the air along.
        dry.Add(27.5f, Rush(2f, 200f, 4500f), 0.7f);
        Chord(dry, 27.5f, 2f, 0.13f, 2400f, 0.9f, 62, 63, 69);
        for (int i = 0; i < 8; i++) dry.Add(27.5f + i * 0.25f, Drum(35, 0.3f), 0.2f + i * 0.05f);
    }

    static readonly int[] Steps = { 0, 0, 12, 0, 7, 0, 12, 13 };

    // The build. Every four bars there is somebody more in it.
    static void Hunt(Track dry, Track far)
    {
        Hit(dry, far, 30f, 1.1f);
        for (int bar = 0; bar < 10; bar++)
        {
            float at = 30f + bar * 2f;
            // The two friends are not in a hurry at all, and neither is the music.
            bool isDry = at >= 47f - 1f && at < 50f + 1f && bar >= 8;
            int[] chord = Chords[bar % 4];
            if (isDry) continue;
            for (int i = 0; i < 8; i++)
            {
                dry.Add(at + i * 0.25f, Strings(chord[0] + Steps[i], 0.21f, 0.008f, 0.07f, 1500f + bar * 120f), 0.6f, i % 2 * 0.3f - 0.15f);
                dry.Add(at + i * 0.25f, Tap(i % 2 == 0 ? 3200f : 5200f, 0.045f), 0.13f, 0.4f);
            }
            for (int i = 0; i < 4; i++) dry.Add(at + i * Beat, Drum(i % 2 == 0 ? 28 : 38, 0.6f), i % 2 == 0 ? 0.85f : 0.55f);
            if (bar >= 1) dry.Add(at + 1.75f, Drum(28, 0.3f), 0.5f);
            foreach (int note in chord.Skip(2)) far.Add(at, Strings(note, 1.95f, 0.05f, 0.2f, 1500f, 0.5f), 0.14f, (note % 3 - 1) * 0.6f);
            if (bar >= 4) foreach (int note in chord.Skip(3)) far.Add(at, Choir(note + 12, 1.95f, 0.1f, 0.3f, 0.5f), 0.14f, (note % 3 - 1) * 0.5f);
        }
        Tune(dry, 32f, Dark, 0.5f, 0.42f, false);
        Tune(far, 32f, Dark, 0.5f, 0.12f, true);
        int[] call = { 62, 65, 69, 68, 62, 65, 70, 69 };
        for (int i = 0; i < 8; i++) far.Add(38f + i * 1f, Horn(call[i] - 12, 0.95f, 1500f), 0.42f, -0.2f);
        Hit(dry, far, 34.5f, 0.7f, 39);
        Hit(dry, far, 36f, 0.6f, 38);
        Hit(dry, far, 42.5f, 0.7f, 39);
        Hit(dry, far, 44f, 0.7f, 38);
        // Two fools and a tuba.
        int[] tuba = { 38, 45, 38, 45, 39, 46, 38, 45 };
        for (int i = 0; i < 10; i++)
        {
            float at = 46f + i * Beat;
            dry.Add(at, Horn(tuba[i % 8], 0.24f, 500f), 0.5f);
            dry.Add(at + 0.25f, Pluck(62 + (i % 3) * 3, 0.4f, 0.5f), 0.26f, 0.3f);
        }
        dry.Add(50.3f, Drum(30, 0.4f), 0.4f);
        // The clock, alone.
        for (int i = 0; i < 4; i++) dry.Add(51f + i * Beat, Tap(i % 2 == 0 ? 2100f : 1600f, 0.06f), 0.45f, i % 2 * 0.6f - 0.3f);
        far.Add(51f, Bell(220f, 2.6f), 0.28f);
        far.Add(52.5f, Bell(146.8f, 2.6f), 0.4f);
        dry.Add(51.5f, Rush(1.5f, 200f, 4200f), 0.5f);
    }

    // Every cut comes sooner than the one before it.
    static void Faster(Track dry, Track far)
    {
        float[] cuts = { 53f, 54f, 55f, 56f, 56.75f, 57.5f, 58f, 58.5f, 59f, 59.5f };
        for (int i = 0; i < cuts.Length; i++) Hit(dry, far, cuts[i], 0.6f + i * 0.05f, 38 + i / 2);
        for (float t = 53f; t < 59.6f;)
        {
            float through = (t - 53f) / 6.6f, step = through < 0.45f ? 0.25f : through < 0.8f ? 0.125f : 0.0625f;
            dry.Add(t, Drum(35 + through * 8f, 0.3f), 0.3f + through * 0.3f, R(-0.4f, 0.4f));
            dry.Add(t, Strings(38 + Mathf.Floor(through * 7f), step * 0.9f, 0.005f, 0.03f, 1800f + through * 2500f), 0.5f);
            t += step;
        }
        dry.Add(53f, Rush(6.6f, 180f, 7500f), 0.95f);
        far.Add(53f, Strings(62f, 6.6f, 2f, 0.03f, 4000f, 0.7f, 13f), 0.34f, -0.4f);
        far.Add(53f, Strings(63f, 6.6f, 2f, 0.03f, 4000f, 0.7f, 13f), 0.34f, 0.4f);
        foreach (int note in new[] { 50, 57, 62, 63 }) far.Add(55f, Choir(note, 4.6f, 1.5f, 0.05f, 1f), 0.24f, (note % 3 - 1) * 0.6f);
        dry.Add(59.62f, Drum(24, 1.5f), 1.2f);
    }

    static void Scare(Track dry)
    {
        for (int i = 0; i < 14; i++) dry.Add(64.5f + i * 0.075f, Drum(30 + i, 0.25f), 0.5f + i * 0.04f, i % 2 * 0.4f - 0.2f);
        dry.Add(64.5f, Rush(1.06f, 300f, 8000f), 1.2f);
        for (int i = 0; i < 7; i++) dry.Add(65.55f, Strings(70 + i * 2.13f, 0.95f, 0.004f, 0.25f, 9000f, 0.3f, -1.5f), 0.55f, i % 3 * 0.6f - 0.6f);
        foreach (int note in new[] { 26, 27, 33, 39 }) dry.Add(65.55f, Horn(note, 0.9f, 3500f), 0.7f);
        dry.Add(65.55f, Drum(22, 1.5f), 1.4f);
    }

    static void Dinner(Track far)
    {
        Tune(far, 68f, new[] { 77, 74, 69, 70, 76, 73, 69 }, Beat, 0.16f, true);
        Chord(far, 67.6f, 5.4f, 0.05f, 500f, 0f, 38, 45);
    }

    // The name.
    static void Title(Track dry, Track far)
    {
        Hit(dry, far, 73f, 1.1f);
        for (int i = 0; i < 6; i++) dry.Add(73.5f + i * 0.25f, Drum(33 + i, 0.5f), 0.45f + i * 0.07f);
        dry.Add(73.2f, Rush(1.8f, 200f, 6000f), 0.6f);
        Hit(dry, far, 75f, 1.35f);
        foreach (int note in new[] { 26, 38, 50, 57, 62, 65 }) far.Add(75f, Organ(note, 4f), 0.075f, (note % 3 - 1) * 0.4f);
        foreach (int note in new[] { 62, 65, 69, 74 }) far.Add(75f, Choir(note, 4.2f, 0.06f, 1.2f, 1f), 0.26f, (note % 3 - 1) * 0.6f);
        foreach ((float at, int note) in new[] { (75f, 65), (75.5f, 62), (76f, 57), (76.5f, 58), (77f, 64), (77.5f, 61), (78f, 57) }) far.Add(at, Horn(note, at < 78f ? 0.48f : 1.3f, 2000f), 0.42f);
        for (int i = 0; i < 6; i++) dry.Add(76f + i * Beat, Drum(i % 2 == 0 ? 28 : 38, 0.6f), 0.6f);
    }

    // The holiday tune once more, and it never gets to its last note.
    static void End(Track dry, Track far)
    {
        Hit(dry, far, 82.5f, 0.85f);
        foreach (int note in new[] { 38, 50, 57, 62 }) far.Add(82.5f, Organ(note, 2.6f), 0.06f, (note % 3 - 1) * 0.4f);
        foreach (int note in new[] { 62, 65, 69 }) far.Add(82.5f, Choir(note, 3.6f, 0.2f, 1.4f, 0.6f), 0.18f, (note % 3 - 1) * 0.5f);
        dry.Add(85.1f, Drum(29, 0.8f), 0.8f);
        Tune(far, 83.5f, Sunny.Take(13).ToArray(), 0.42f, 0.27f, true);
    }

    static float[] Read(string path)
    {
        byte[] file = File.ReadAllBytes(path);
        int at = 12, channels = 0, rate = 0, bits = 0;
        while (at + 8 <= file.Length)
        {
            string kind = System.Text.Encoding.ASCII.GetString(file, at, 4);
            int size = BitConverter.ToInt32(file, at + 4);
            at += 8;
            if (kind == "fmt ") (channels, rate, bits) = (BitConverter.ToInt16(file, at + 2), BitConverter.ToInt32(file, at + 4), BitConverter.ToInt16(file, at + 14));
            if (kind == "data")
            {
                if (rate != Track.Rate || bits != 16) throw new InvalidDataException($"{path} is {rate} Hz with {bits} bits, wanted {Track.Rate} and 16.");
                var sound = new float[Math.Min(size, file.Length - at) / 2 / channels];
                for (int i = 0; i < sound.Length; i++)
                    for (int c = 0; c < channels; c++) sound[i] += BitConverter.ToInt16(file, at + (i * channels + c) * 2) / 32768f / channels;
                return sound;
            }
            at += size + size % 2;
        }
        throw new InvalidDataException($"{path} has no sound in it.");
    }
}
