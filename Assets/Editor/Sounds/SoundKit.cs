using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// The tools of RoomSound, ThingSound, TortureSound and Music: struck iron, thuds, things that stick and slip, air, drops and loops without a seam.
public static class SoundKit
{
    public const int Rate = Track.Rate;
    public const float Circle = 2f * Mathf.PI;

    public static readonly (float tone, float ring, float size)[] Hinge = { (310f, 14f, 1f), (655f, 18f, 0.8f), (1130f, 20f, 0.5f), (1890f, 18f, 0.25f) }, Plank = { (265f, 7f, 0.7f), (480f, 10f, 1f), (790f, 12f, 0.8f), (1260f, 13f, 0.45f), (2050f, 12f, 0.2f) };
    public static System.Random Chance;

    public static float R(float a, float b) => Mathf.Lerp(a, b, (float)Chance.NextDouble());
    public static float[] Empty(float seconds) => new float[(int)(seconds * Rate)];
    public static float Hump(float t) => t <= 0f || t >= 1f ? 0f : Mathf.Sin(Mathf.PI * t);

    // Makes only what is not there yet. Names given as "again" are made again, without a number behind them all of that name; "all" is everything.
    public class Batch
    {
        readonly string[] again;
        readonly List<string> report = new List<string>();
        int kept;

        public Batch(string[] again) => this.again = again;

        // Loops are set by their average, everything short by its peak.
        public void Air(string name, float average, Func<Track> make, AudioClipLoadType loadType = AudioClipLoadType.Streaming) => Make(name, loadType, make, track => average / Average(track));

        public void Short(string name, float peak, Func<Track> make) => Make(name, AudioClipLoadType.DecompressOnLoad, make, track => peak / Peak(track));

        public void Four(string name, float peak, Func<Track> make)
        {
            for (int i = 1; i <= 4; i++) Short($"{name} {i}", peak, make);
        }

        // Things that come one after another: each as loud as the next, by its loudest twentieth of a second.
        public void Even(string name, int count, float loud, Func<int, Track> make)
        {
            for (int i = 1; i <= count; i++)
            {
                int number = i;
                Make($"{name} {i}", AudioClipLoadType.DecompressOnLoad, () => make(number), track => loud / Loudest(track));
            }
        }

        // Layers of one piece: as loud as they are heard (LUFS), so that a low one counts the same as a high one.
        public void Layer(string name, float lufs, Func<Track> make) => Make(name, AudioClipLoadType.CompressedInMemory, make, track => Mathf.Pow(10f, (lufs - Lufs(track)) / 20f));

        void Make(string name, AudioClipLoadType loadType, Func<Track> make, Func<Track, float> size)
        {
            string path = $"Assets/Sounds/{name}.wav";
            if (File.Exists(path) && !again.Any(a => a == "all" || a == name || a == Mixer.Group(name)))
            {
                kept++;
                return;
            }
            // The same name always sounds the same.
            int seed = 17;
            foreach (char letter in name) seed = seed * 31 + letter;
            Chance = new System.Random(seed & 0xffffff);
            Track track = make();
            Scale(track, size(track));
            track.Save(path);
            AssetDatabase.ImportAsset(path);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = loadType;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            report.Add($"{name}: {track.Length / (float)Rate:F1} s, peak {Peak(track):F2}, average {Average(track):F3}");
        }

        public string Report => string.Join("\n", report.Append($"{report.Count} made, {kept} were there already"));
    }

    static float Peak(Track track) => Mathf.Max(track.Left.Max(Mathf.Abs), track.Right.Max(Mathf.Abs));
    static float Loudest(Track track)
    {
        float most = 0f;
        for (int at = 0; at + Rate / 20 <= track.Length; at += Rate / 200)
        {
            float sum = 0f;
            for (int i = at; i < at + Rate / 20; i++) sum += track.Left[i] * track.Left[i] + track.Right[i] * track.Right[i];
            most = Mathf.Max(most, sum);
        }
        return Mathf.Sqrt(most / (Rate / 10));
    }

    static float Average(Track track) => Mathf.Sqrt((track.Left.Average(x => x * x) + track.Right.Average(x => x * x)) * 0.5f);

    // The loudness of ITU-R BS.1770 at 48000 a second, without its gate.
    public static float Lufs(Track track)
    {
        double all = 0;
        foreach (float[] side in new[] { track.Left, track.Right })
        {
            double a1 = 0, a2 = 0, b1 = 0, b2 = 0;
            foreach (float x in side)
            {
                double a = x + 1.69065929318241 * a1 - 0.73248077421585 * a2, high = 1.53512485958697 * a - 2.69169618940638 * a1 + 1.19839281085285 * a2;
                (a2, a1) = (a1, a);
                double b = high + 1.99004745483398 * b1 - 0.99007225036621 * b2, heard = b - 2.0 * b1 + b2;
                (b2, b1) = (b1, b);
                all += heard * heard;
            }
        }
        return (float)(-0.691 + 10.0 * Math.Log10(all / track.Length));
    }

    static void Scale(Track track, float size)
    {
        for (int i = 0; i < track.Length; i++)
        {
            track.Left[i] *= size;
            track.Right[i] *= size;
        }
    }

    // ---- What is hit ----

    // One tone of a struck thing, dying out.
    public static void Ring(float[] sound, float at, float tone, float fall, float size)
    {
        int first = (int)(at * Rate);
        for (int i = first; i < sound.Length; i++)
        {
            float t = (i - first) / (float)Rate;
            if (t * fall > 9f) break;
            sound[i] += Mathf.Sin(Circle * tone * t) * Mathf.Exp(-t * fall) * size;
        }
    }

    // A tone that slides while it dies out: a drop, a bubble.
    public static void Glide(float[] sound, float at, float from, float to, float time, float fall, float size)
    {
        int first = (int)(at * Rate);
        float turn = 0f;
        for (int i = first; i < sound.Length; i++)
        {
            float t = (i - first) / (float)Rate;
            if (t * fall > 9f) break;
            turn = (turn + Mathf.Lerp(from, to, t / time) / Rate) % 1f;
            sound[i] += Mathf.Sin(Circle * turn) * Mathf.Exp(-t * fall) * Mathf.Clamp01(t * 700f) * size;
        }
    }

    // A short breath of noise around one tone.
    public static void Burst(float[] sound, float at, float tone, float sharpness, float fall, float size)
    {
        int first = (int)(at * Rate);
        var band = new Filter();
        for (int i = first; i < sound.Length; i++)
        {
            float t = (i - first) / (float)Rate;
            if (t * fall > 9f) break;
            band.Pass(R(-1f, 1f) * Mathf.Exp(-t * fall) * Mathf.Clamp01(t * 1500f), tone, sharpness);
            sound[i] += band.Band * size;
        }
    }

    // A piece of iron is hit. Its tones do not agree, that makes it iron.
    public static void Iron(float[] sound, float at, float tone, float fall, float size)
    {
        foreach ((float part, float faster, float loud) in new[] { (1f, 1f, 0.5f), (1.47f, 1.2f, 0.42f), (2.09f, 1.5f, 0.34f), (2.76f, 2f, 0.24f), (3.61f, 2.7f, 0.14f) })
            Ring(sound, at, tone * part * R(0.98f, 1.02f), fall * faster, loud * size);
        Burst(sound, at, tone * 1.8f, 1.2f, 260f, 0.35f * size);
    }

    // Something heavy lands: deep tones and a dull slap.
    public static void Thud(float[] sound, float at, float tone, float fall, float size)
    {
        foreach ((float part, float faster, float loud) in new[] { (1f, 1f, 0.8f), (1.43f, 1.3f, 0.6f), (2.6f, 2f, 0.4f), (4.2f, 3f, 0.22f) }) Ring(sound, at, tone * part, fall * faster, loud * size);
        Burst(sound, at, tone * 5f, 0.8f, fall * 4f, 1.1f * size);
    }

    public static float[] Drop(float tone)
    {
        float[] sound = Empty(0.35f);
        Burst(sound, 0f, tone * 3f, 1.5f, 420f, 0.25f);
        Glide(sound, 0.012f, tone, tone * 1.5f, 0.05f, 48f, 0.9f);
        Glide(sound, R(0.07f, 0.1f), tone * 1.3f, tone * 1.8f, 0.04f, 70f, 0.25f);
        return sound;
    }

    // Old wood that gives a little, somewhere: one crack and a few small ones after it.
    public static float[] Settle(float tone)
    {
        float[] sound = Empty(0.9f);
        float at = 0f;
        for (int k = 0; k < 3; k++)
        {
            float size = Mathf.Pow(0.45f, k), pitch = tone * R(0.92f, 1.1f);
            Burst(sound, at, pitch, 7f, 90f, size * 1.6f);
            Burst(sound, at, pitch * 2.3f, 9f, 140f, size * 0.9f);
            at += R(0.07f, 0.26f);
        }
        return sound;
    }

    // ---- What moves ----

    // Sticks and slips, through the tones of the thing that sticks. Pace gives slips per second and force, for 0 to 1.
    public static void Rub(float[] sound, float at, float length, (float tone, float ring, float size)[] body, Func<float, (float slips, float force)> pace, float pitch, float size)
    {
        Filter[] rings = body.Select(_ => new Filter()).ToArray();
        float wait = 0f, push = 0f, wander = 1f;
        int first = (int)(at * Rate), count = Mathf.Min((int)((length + 0.15f) * Rate), sound.Length - first);
        for (int i = 0; i < count; i++)
        {
            float t = i / (length * Rate);
            (float slips, float force) = t < 1f ? pace(t) : (0f, 0f);
            wait -= slips / Rate;
            if (wait <= 0f && t < 1f)
            {
                push = R(0.45f, 1f) * force;
                wait = R(0.7f, 1.3f);
                wander = R(0.95f, 1.06f);
            }
            for (int k = 0; k < rings.Length; k++)
            {
                rings[k].Pass(push, body[k].tone * pitch * wander, body[k].ring);
                sound[first + i] += rings[k].Band * body[k].size * size;
            }
            push *= 0.88f;
        }
    }

    // A heavy thing over a floor: it hangs, lets go and hangs again. Force from 0 to 1, for 0 to 1.
    public static void Drag(float[] sound, float at, float length, float tone, float grit, Func<float, float> force, float size)
    {
        Filter deep = new Filter(), body = new Filter(), sand = new Filter();
        float hold = 0.5f, now = 0f, wait = 0f, grain = 0f;
        int first = (int)(at * Rate), count = Mathf.Min((int)(length * Rate), sound.Length - first);
        for (int i = 0; i < count; i++)
        {
            float push = force(i / (length * Rate)), noise = R(-1f, 1f);
            if (--wait <= 0f)
            {
                hold = R(0.25f, 1f);
                wait = R(0.02f, 0.11f) * Rate;
            }
            now += (hold - now) * 0.0022f;
            if (R(0f, 1f) < 0.004f * push) grain = R(0.3f, 1f);
            grain *= 0.992f;
            deep.Pass(noise * now, tone, 2.2f);
            body.Pass(noise * now, tone * 3.3f, 1.4f);
            sand.Pass(noise * (0.12f + grain), 2100f, 0.8f);
            sound[first + i] += (deep.Band * 0.9f + body.Band * 0.5f + sand.Band * grit) * push * size;
        }
    }

    // Noise of which the tone, sharpness and strength change, for 0 to 1.
    public static void Hiss(float[] sound, float at, float length, Func<float, (float tone, float sharpness, float size)> shape)
    {
        var band = new Filter();
        int first = (int)(at * Rate), count = Mathf.Min((int)(length * Rate), sound.Length - first);
        for (int i = 0; i < count; i++)
        {
            (float tone, float sharpness, float size) = shape(i / (length * Rate));
            band.Pass(R(-1f, 1f), tone, sharpness);
            sound[first + i] += band.Band * size;
        }
    }

    // ---- Rooms and loops ----

    // The sound itself, the room behind it, and silence at the end.
    public static Track InRoom(float[] dry, float length, float echo, float wet, float side = 0f)
    {
        var room = new Track(length);
        room.Add(0f, dry, 1f, side);
        return Finish(room, echo, wet);
    }

    public static Track Finish(Track room, float echo, float wet)
    {
        room.Mix(room.Echo(echo), _ => wet);
        for (int i = 0; i < room.Length; i++)
        {
            float fade = Mathf.SmoothStep(0f, 1f, (room.Length - i) / (room.Length * 0.25f));
            room.Left[i] *= fade;
            room.Right[i] *= fade;
        }
        return room;
    }

    // Wanders between 0 and 1. Turn goes from 0 to 1 in one loop, and then it is back where it began.
    public static float Drift(float turn, float seed) => 0.5f + 0.2f * Mathf.Sin(turn * Circle * 3f + seed) + 0.15f * Mathf.Sin(turn * Circle * 7f + seed * 2.3f) + 0.1f * Mathf.Sin(turn * Circle * 11f + seed * 4.1f) + 0.05f * Mathf.Sin(turn * Circle * 23f + seed * 5.7f);

    // Moving air, each side its own voice of time and noise. What comes after the end flows into the beginning, so the loop has no seam.
    public static Track Blow(float length, Func<int, Func<float, float, float>> side)
    {
        var loop = new Track(length);
        int overlap = (int)(Mathf.Min(4f, length * 0.25f) * Rate);
        for (int ear = 0; ear < 2; ear++)
        {
            Func<float, float, float> voice = side(ear);
            float[] to = ear == 0 ? loop.Left : loop.Right;
            for (int i = 0; i < to.Length + overlap; i++)
            {
                float heard = voice(i % to.Length / (float)Rate, R(-1f, 1f));
                if (i < overlap) to[i] = heard * Mathf.Sin(i / (float)overlap * Mathf.PI * 0.5f);
                else if (i < to.Length) to[i] = heard;
                else to[i - to.Length] += heard * Mathf.Cos((i - to.Length) / (float)overlap * Mathf.PI * 0.5f);
            }
        }
        return loop;
    }

    // Things that happen now and then. What still sounds at the end runs on into the beginning of the loop.
    public static void Happen(Track loop, float echo, float dry, float wet, Action<Track> things)
    {
        var all = new Track(loop.Length / (float)Rate + 5f + echo * 1.3f);
        things(all);
        Track far = all.Echo(echo);
        for (int i = 0; i < all.Length; i++)
        {
            loop.Left[i % loop.Length] += all.Left[i] * dry + far.Left[i] * wet;
            loop.Right[i % loop.Length] += all.Right[i] * dry + far.Right[i] * wet;
        }
    }
}
