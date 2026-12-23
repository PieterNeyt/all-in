using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// All sound of the entrance hall, calculated. The hall itself is the instrument: air, wood, stone and brass.
public static class HallSound
{
    const int Rate = Track.Rate;
    const float AirLength = 60f, AirOverlap = 6f, ClockLength = 2f, Circle = 2f * Mathf.PI;
    static System.Random Chance;

    // How the room breathes: length in seconds and depth. Once it holds its breath.
    static readonly (float length, float depth)[] Breaths = { (7f, 0.8f), (8f, 1f), (7.5f, 0.75f), (8.5f, 1f), (6.5f, 0.85f), (7f, 0.7f), (6f, 0f), (9.5f, 1.25f) };
    const float FootstepAt = 22.8f, WhisperAt = 47.4f;

    static float R(float a, float b) => Mathf.Lerp(a, b, (float)Chance.NextDouble());
    static float[] Empty(float seconds) => new float[(int)(seconds * Rate)];

    // Wanders between 0 and 1 and is back where it began after 60 seconds.
    static float Drift(float at, float seed)
    {
        float turn = at / AirLength * Circle;
        return 0.5f + 0.2f * Mathf.Sin(turn * 3f + seed) + 0.15f * Mathf.Sin(turn * 7f + seed * 2.3f) + 0.1f * Mathf.Sin(turn * 11f + seed * 4.1f) + 0.05f * Mathf.Sin(turn * 23f + seed * 5.7f);
    }

    public static string Make()
    {
        Chance = new System.Random(13);
        var report = new List<string>();

        Track air = Air();
        Scale(air, 0.017f / Average(air));
        report.Add(Write("Hall air", air, AudioClipLoadType.Streaming));

        void Short(string name, Track track, float peak)
        {
            Scale(track, peak / Peak(track));
            report.Add(Write(name, track, AudioClipLoadType.DecompressOnLoad));
        }
        Short("Hall clock", Clock(), 0.4f);
        Short("Hall door", Door(), 0.69f);
        for (int i = 1; i <= 4; i++) Short($"Step wood {i}", InRoom(StepWood(), 0.7f, 0.9f, 0.3f), 0.3f);
        for (int i = 1; i <= 4; i++) Short($"Step stone {i}", InRoom(StepStone(), 0.7f, 1.1f, 0.3f), 0.5f);
        Short("Creak 1", InRoom(Creak(1.7f, 34f, 78f, 1f), 2.8f, 1.8f, 0.35f), 0.26f);
        Short("Creak 2", InRoom(Creak(0.65f, 95f, 48f, 1.25f), 1.8f, 1.8f, 0.35f), 0.26f);
        Short("Creak 3", InRoom(Creak(2.6f, 21f, 44f, 0.72f), 3.8f, 1.8f, 0.35f), 0.26f);
        Short("Bell", InRoom(Bell(), 4f, 2.2f, 0.25f), 0.3f);
        return string.Join("\n", report);
    }

    static float Peak(Track track) => Mathf.Max(track.Left.Max(Mathf.Abs), track.Right.Max(Mathf.Abs));
    static float Average(Track track) => Mathf.Sqrt((track.Left.Average(x => x * x) + track.Right.Average(x => x * x)) * 0.5f);

    static void Scale(Track track, float size)
    {
        for (int i = 0; i < track.Length; i++)
        {
            track.Left[i] *= size;
            track.Right[i] *= size;
        }
    }

    static string Write(string name, Track track, AudioClipLoadType loadType)
    {
        string path = $"Assets/Sounds/{name}.wav";
        track.Save(path);
        AssetDatabase.ImportAsset(path);
        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.loadType = loadType;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.7f;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
        return $"{name}: peak {Peak(track):F2}, average {Average(track):F3}";
    }

    // One tone of a struck thing, dying out.
    static void Ring(float[] sound, float at, float tone, float fall, float size)
    {
        int first = (int)(at * Rate);
        for (int i = first; i < sound.Length; i++)
        {
            float t = (i - first) / (float)Rate;
            sound[i] += Mathf.Sin(Circle * tone * t) * Mathf.Exp(-t * fall) * size;
        }
    }

    // A short breath of noise around one tone.
    static void Burst(float[] sound, float at, float tone, float sharpness, float fall, float size)
    {
        int first = (int)(at * Rate);
        var band = new Filter();
        for (int i = first; i < sound.Length; i++)
        {
            float t = (i - first) / (float)Rate;
            band.Pass(R(-1f, 1f) * Mathf.Exp(-t * fall) * Mathf.Clamp01(t * 1500f), tone, sharpness);
            sound[i] += band.Band * size;
        }
    }

    // The sound itself, the room behind it, and silence at the end.
    static Track InRoom(float[] dry, float length, float echo, float wet)
    {
        var room = new Track(length);
        room.Add(0f, dry, 1f);
        room.Mix(room.Echo(echo), _ => wet);
        for (int i = 0; i < room.Length; i++)
        {
            float fade = Mathf.SmoothStep(0f, 1f, (room.Length - i) / (length * 0.25f * Rate));
            room.Left[i] *= fade;
            room.Right[i] *= fade;
        }
        return room;
    }

    static Track Air()
    {
        const float length = AirLength + AirOverlap;
        Track all = Wind(length), far = new Track(length);
        foreach ((float at, float tone, float loud, float side) in new[] { (9.3f, 210f, 0.5f, 0.7f), (14.1f, 330f, 0.22f, -0.3f), (31.6f, 165f, 0.6f, -0.8f), (33.1f, 240f, 0.25f, -0.7f), (41.2f, 390f, 0.2f, 0.4f), (54.7f, 185f, 0.45f, 0.6f) })
            far.Add(at, Settle(tone), loud, side);
        far.Add(FootstepAt, Overhead(), 0.5f, -0.55f);
        all.Mix(far, _ => 0.35f);
        all.Mix(far.Echo(4.5f), _ => 0.8f);
        var whisper = new Track(length);
        whisper.Add(WhisperAt, Whisper(), 0.11f, 0.6f);
        all.Mix(whisper, _ => 1f);
        all.Mix(whisper.Echo(3f), _ => 0.5f);

        // What comes after the end flows into the beginning, so the loop has no seam.
        var air = new Track(AirLength);
        int overlap = (int)(AirOverlap * Rate);
        for (int i = 0; i < air.Length; i++)
        {
            float into = Mathf.Min(1f, i / (float)overlap) * Mathf.PI * 0.5f, come = Mathf.Sin(into), go = Mathf.Cos(into);
            air.Left[i] = all.Left[i] * come + (i < overlap ? all.Left[air.Length + i] * go : 0f);
            air.Right[i] = all.Right[i] * come + (i < overlap ? all.Right[air.Length + i] * go : 0f);
            // Two tones just beside each other, both whole turns in 60 seconds.
            double at = i / (double)Rate;
            float first = (float)Math.Sin(at * 37.0 * 2.0 * Math.PI), second = (float)Math.Sin(at * 37.15 * 2.0 * Math.PI);
            air.Left[i] += first * 0.013f + second * 0.009f;
            air.Right[i] += first * 0.009f + second * 0.013f;
        }
        return air;
    }

    static (float loud, float open) Breath(float at)
    {
        at %= AirLength;
        int n = 0;
        while (at >= Breaths[n].length) at -= Breaths[n++].length;
        float t = at / Breaths[n].length;
        float Swell(float early) => Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, early)), 2f) * Breaths[n].depth;
        return (Swell(1.05f), Swell(0.65f));
    }

    // The room that breathes and the chimney that answers.
    static Track Wind(float length)
    {
        var wind = new Track(length);
        foreach (bool isLeft in new[] { true, false })
        {
            float[] side = isLeft ? wind.Left : wind.Right;
            float seed = isLeft ? 1f : 1.7f, chimneySide = isLeft ? 0.55f : 1f, gust = 0f, loud = 0f, open = 0f;
            Filter chest = new Filter(), soft = new Filter(), flue = new Filter(), over = new Filter();
            for (int i = 0; i < side.Length; i++)
            {
                float at = i / (float)Rate, noise = R(-1f, 1f);
                if (i % 32 == 0)
                {
                    // The right side breathes a moment later: the air moves through the room.
                    (loud, open) = Breath(at + (isLeft ? 0f : AirLength - 0.35f));
                    gust = Drift(at, seed);
                }
                chest.Pass(noise, 95f + 90f * open, 0.8f);
                soft.Pass(chest.Low, 520f, 0.7f);
                flue.Pass(noise, 235f + 130f * gust, 16f);
                over.Pass(noise, 470f + 255f * gust, 20f);
                side[i] = soft.Low * (0.42f + 0.3f * loud) + (flue.Band * 0.06f + over.Band * 0.022f) * gust * gust * chimneySide;
            }
        }
        return wind;
    }

    // Old wood that gives a little, somewhere: one crack and sometimes a few small ones after it.
    static float[] Settle(float tone)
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

    // Heel and toe on the boards of the gallery, and then the board comes back up.
    static float[] Overhead()
    {
        float[] sound = Empty(1.6f);
        Ring(sound, 0f, 71f, 16f, 0.8f);
        Burst(sound, 0f, 150f, 3f, 60f, 1.4f);
        Ring(sound, 0.13f, 84f, 20f, 0.45f);
        Burst(sound, 0.13f, 210f, 3f, 70f, 0.7f);
        float[] board = Creak(0.35f, 60f, 42f, 0.8f);
        for (int i = 0; i < board.Length; i++) sound[(int)(0.95f * Rate) + i] += board[i] * 0.12f;
        return sound;
    }

    // Only air between teeth, in the rhythm of somebody who says something.
    static float[] Whisper()
    {
        float[] sound = Empty(1.7f);
        Filter throat = new Filter(), mouth = new Filter(), teeth = new Filter();
        (float at, float length, float throat, float mouth, float teeth)[] parts = { (0f, 0.3f, 620f, 1700f, 0.15f), (0.27f, 0.22f, 850f, 1350f, 0.5f), (0.62f, 0.2f, 480f, 2100f, 0.1f), (0.8f, 0.75f, 700f, 1150f, 0.3f) };
        float low = parts[0].throat, high = parts[0].mouth;
        for (int i = 0; i < sound.Length; i++)
        {
            float at = i / (float)Rate, noise = R(-1f, 1f), loud = 0f, sharp = 0f;
            foreach (var part in parts)
            {
                float t = (at - part.at) / part.length;
                if (t < 0f || t > 1f) continue;
                float swell = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.7f)), 2f);
                loud += swell;
                sharp += swell * part.teeth;
                low += (part.throat - low) * 0.0006f;
                high += (part.mouth - high) * 0.0006f;
            }
            throat.Pass(noise, low, 4f);
            mouth.Pass(noise, high, 6f);
            teeth.Pass(noise, 4600f, 1.5f);
            sound[i] = (throat.Band * 0.5f + mouth.Band * 0.6f) * loud + teeth.Band * 0.16f * sharp;
        }
        return sound;
    }

    // The tock is lower and comes a little too late.
    static Track Clock()
    {
        var clock = new Track(ClockLength * 3f);
        clock.Add(0.08f, Beat(1f), 1f, -0.08f);
        clock.Add(1.135f, Beat(0.84f), 0.86f, 0.08f);
        clock.Mix(clock.Echo(1.7f), _ => 0.28f);
        // The room behind the last beat is still there when the loop begins again.
        var loop = new Track(ClockLength);
        for (int i = 0; i < clock.Length; i++)
        {
            loop.Left[i % loop.Length] += clock.Left[i];
            loop.Right[i % loop.Length] += clock.Right[i];
        }
        return loop;
    }

    // A steel tooth lets go, and the tall wooden case answers.
    static float[] Beat(float pitch)
    {
        float[] sound = Empty(0.5f);
        Burst(sound, 0f, 2900f * pitch, 3f, 420f, 0.35f);
        Burst(sound, 0.021f, 2100f * pitch, 3f, 300f, 0.8f);
        foreach ((float tone, float fall, float size) in new[] { (128f, 24f, 0.4f), (247f, 32f, 0.35f), (438f, 46f, 0.3f), (905f, 75f, 0.18f), (1720f, 130f, 0.1f) })
            Ring(sound, 0.021f, tone * pitch, fall, size);
        return sound;
    }

    // Two oak leaves, the frame, the air that is pushed into the hall, and then the bolt.
    static Track Door()
    {
        float[] slam = Empty(2.6f);
        foreach ((float at, float pitch, float size) in new[] { (0.004f, 1f, 1f), (0.062f, 1.17f, 0.7f) })
        {
            Ring(slam, at, 53f * pitch, 6f, 0.75f * size);
            Ring(slam, at, 76f * pitch, 8f, 0.6f * size);
            Ring(slam, at, 139f * pitch, 13f, 0.5f * size);
            Ring(slam, at, 223f * pitch, 19f, 0.35f * size);
            Burst(slam, at, 260f * pitch, 0.8f, 26f, 1.3f * size);
            Burst(slam, at, 1300f * pitch, 0.9f, 70f, 0.7f * size);
        }
        // The hinges and the ring on the door shake a little longer.
        for (int k = 0; k < 7; k++) Burst(slam, 0.11f + 0.045f * k + 0.005f * k * k, R(480f, 900f), 14f, 60f, 0.55f * Mathf.Exp(-k * 0.35f));
        Burst(slam, 0.05f, 110f, 0.7f, 3.2f, 0.5f);

        float[] bolt = Empty(1.6f);
        var iron = new Filter();
        int drop = (int)(0.24f * Rate);
        for (int i = 0; i < drop; i++)
        {
            float t = i / (float)drop;
            iron.Pass(R(-1f, 1f) * (0.4f + 0.6f * Mathf.Sin(t * t * 90f)), 1100f + 900f * t, 4f);
            bolt[i] = iron.Band * 0.16f * Mathf.Sin(Mathf.PI * t);
        }
        foreach ((float at, float size) in new[] { (0.24f, 1f), (0.335f, 0.35f), (0.385f, 0.15f) })
        {
            Ring(bolt, at, 92f, 18f, 0.6f * size);
            Burst(bolt, at, 700f, 1.2f, 80f, 1.1f * size);
            foreach ((float tone, float fall, float loud) in new[] { (318f, 13f, 0.3f), (871f, 19f, 0.2f), (1706f, 27f, 0.12f), (2822f, 38f, 0.06f) }) Ring(bolt, at, tone, fall, loud * size);
        }

        var door = new Track(8f);
        door.Add(0f, slam, 1f);
        door.Add(1.45f, bolt, 0.5f, 0.1f);
        door.Mix(door.Echo(9f), _ => 0.8f);
        for (int i = 0; i < door.Length; i++)
        {
            float fade = Mathf.SmoothStep(0f, 1f, (door.Length - i) / (2.5f * Rate));
            door.Left[i] *= fade;
            door.Right[i] *= fade;
        }
        return door;
    }

    // Parquet over an empty space: the boards sound, not the shoe.
    static float[] StepWood()
    {
        float[] sound = Empty(0.4f);
        float pitch = R(0.92f, 1.08f), toe = R(0.075f, 0.105f);
        foreach ((float at, float size, float higher) in new[] { (0.002f, 1f, 1f), (toe, R(0.35f, 0.5f), 1.16f) })
        {
            foreach ((float tone, float fall, float loud) in new[] { (98f, 26f, 0.7f), (187f, 34f, 0.5f), (329f, 48f, 0.28f), (540f, 70f, 0.14f) })
                Ring(sound, at, tone * pitch * higher * R(0.97f, 1.03f), fall, loud * size * R(0.8f, 1.2f));
            Burst(sound, at, 420f * pitch, 1.2f, 85f, 0.8f * size);
            Burst(sound, at, 1700f * pitch, 1.2f, 200f, 0.3f * size);
        }
        return sound;
    }

    // Marble gives nothing back: a hard heel, a softer sole and a little sand.
    static float[] StepStone()
    {
        float[] sound = Empty(0.4f);
        float pitch = R(0.93f, 1.07f), toe = R(0.07f, 0.1f);
        foreach ((float at, float size) in new[] { (0.002f, 1f), (toe, R(0.28f, 0.42f)) })
        {
            Ring(sound, at, 165f * pitch, 75f, 0.16f * size);
            Ring(sound, at, 1180f * pitch, 170f, 0.22f * size);
            Ring(sound, at, 2350f * pitch, 230f, 0.14f * size);
            Burst(sound, at, 950f * pitch, 1.1f, 190f, 0.9f * size);
            Burst(sound, at, 3100f * pitch, 1f, 260f, 0.6f * size);
        }
        Burst(sound, toe + 0.01f, 4200f, 1.2f, 38f, 0.05f * R(0.6f, 1.3f));
        return sound;
    }

    // Dry wood sticks and slips like a hinge, but the plank around it is dull and hollow. Slips per second go from one pace to the other.
    static float[] Creak(float length, float from, float to, float pitch)
    {
        float[] sound = Empty(length);
        (float tone, float ring, float size)[] plank = { (265f, 7f, 0.7f), (480f, 10f, 1f), (790f, 12f, 0.8f), (1260f, 13f, 0.45f), (2050f, 12f, 0.2f) };
        var rings = plank.Select(_ => new Filter()).ToArray();
        float next = 0f, push = 0f, seed = R(0f, 9f);
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)sound.Length, wander = 0.5f + 0.3f * Mathf.Sin(t * 7f + seed) + 0.2f * Mathf.Sin(t * 17f + seed * 3f);
            if (i >= next)
            {
                push = R(0.45f, 1f);
                next = i + Rate / (Mathf.Lerp(from, to, t) * Mathf.Lerp(0.6f, 1.4f, wander)) * R(0.88f, 1.12f);
            }
            for (int k = 0; k < rings.Length; k++)
            {
                rings[k].Pass(push, plank[k].tone * pitch * (0.9f + 0.2f * wander), plank[k].ring);
                sound[i] += rings[k].Band * plank[k].size;
            }
            push *= 0.88f;
            sound[i] *= Mathf.Clamp01(t * 9f) * Mathf.Clamp01((1f - t) * 7f) * Mathf.Lerp(0.35f, 1f, wander);
        }
        return sound;
    }

    // A small brass dome. No dome is perfectly round, so every tone is two that drift apart.
    static float[] Bell()
    {
        float[] sound = Empty(3.8f);
        foreach ((float tone, float fall, float size) in new[] { (1870f, 1.5f, 0.5f), (4720f, 3.2f, 0.26f), (8310f, 7f, 0.1f) })
        {
            Ring(sound, 0.002f, tone, fall, size);
            Ring(sound, 0.002f, tone * 1.0016f, fall * 1.1f, size * 0.6f);
        }
        Burst(sound, 0f, 2600f, 1f, 350f, 0.35f);
        Ring(sound, 0f, 240f, 60f, 0.15f);
        return sound;
    }
}
