using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Puts the music, the voices and the noises of the trailer in one file. The music is made by TrailerMix; everything else stands in plan.mjs.
public static class TrailerSound
{
    // Until the name comes the black is really silent, and nothing that was started before goes on in it.
    const float Dies = 43f, Silent = 43.5f, Name = 44.5f;

    public static string Make(string planned, string root, string music, string path)
    {
        TrailerPlan plan = TrailerPlan.Read(planned);
        Track voices = new Track(plan.duration), noises = new Track(plan.duration), all = new Track(plan.duration);
        foreach (TrailerPlan.Word word in plan.lines)
        {
            float[] spoken = Babble.Say(TrailerPlan.LineOf(word), word.text.Length);
            Level(spoken, 0.17f);
            voices.Add(word.start, spoken, 1f);
        }
        foreach (TrailerPlan.Noise noise in plan.sounds)
        {
            float[] sound = Read(Path.Combine(root, $"Assets/Sounds/{noise.clip}.wav")).Aggregate((a, b) => a.Zip(b, (x, y) => (x + y) / 2f).ToArray());
            float peak = sound.Max(Mathf.Abs), cut = plan.shots.Find(s => noise.at < s.end).end - noise.at;
            // What belongs to a picture goes with it.
            for (int i = 0; i < sound.Length; i++) sound[i] *= Mathf.Clamp01((cut + 0.35f - i / (float)Track.Rate) / 0.35f);
            noises.Add(noise.at, sound, noise.loud * 0.55f / Mathf.Max(peak, 0.01f), noise.side);
        }

        float[][] tune = Read(music);
        if (tune.Length != 2 || Math.Abs(tune[0].Length - all.Length) > Track.Rate / 100) throw new InvalidDataException($"{music} is not {plan.duration} seconds in stereo.");
        for (int i = 0; i < Math.Min(all.Length, tune[0].Length); i++) (all.Left[i], all.Right[i]) = (tune[0][i], tune[1][i]);
        all.Mix(voices, t => 1f);
        all.Mix(voices.Echo(1.1f), t => 0.16f);
        all.Mix(noises, Quiet);
        all.Mix(noises.Echo(1.8f), t => 0.2f * Quiet(t));
        float loudest = Mathf.Max(all.Left.Max(Mathf.Abs), all.Right.Max(Mathf.Abs));
        for (int i = 0; i < all.Length; i++)
        {
            float ends = Mathf.Clamp01((plan.duration - 0.1f - i / (float)Track.Rate) / 0.4f) * 0.69f / loudest;
            (all.Left[i], all.Right[i]) = (all.Left[i] * ends, all.Right[i] * ends);
        }
        all.Save(path);
        return $"{path}: {plan.duration} s, {plan.lines.Count} lines, {plan.sounds.Count} noises";
    }

    static float Quiet(float t) => t < Name ? Mathf.Clamp01((Silent - t) / (Silent - Dies)) : 1f;

    static void Level(float[] sound, float loud)
    {
        float sum = 0f;
        int heard = 0;
        foreach (float x in sound) if (Mathf.Abs(x) > 0.01f) (sum, heard) = (sum + x * x, heard + 1);
        float size = loud / Mathf.Sqrt(sum / Mathf.Max(1, heard));
        for (int i = 0; i < sound.Length; i++) sound[i] *= size;
    }

    // Every channel of a wav of 16 bits.
    static float[][] Read(string path)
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
                int count = Math.Min(size, file.Length - at) / 2 / channels, start = at;
                return Enumerable.Range(0, channels).Select(c => Enumerable.Range(0, count).Select(i => BitConverter.ToInt16(file, start + (i * channels + c) * 2) / 32768f).ToArray()).ToArray();
            }
            at += size + size % 2;
        }
        throw new InvalidDataException($"{path} has no sound in it.");
    }
}
