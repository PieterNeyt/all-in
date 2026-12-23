using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// The voice of the great clock, calculated: a cracked bell, a wheel that sticks, and a laugh of wood, leather and rust.
public static class ClockSound
{
    const int Rate = Track.Rate;
    const float Circle = 2f * Mathf.PI, TurnLength = 3.5f, LaughLength = 6f;

    // Second and degrees of the turn. The same moments as in Midnight.
    static readonly (float at, float degrees)[] Movement = { (0f, 0f), (0.15f, 0f), (0.85f, 44f), (0.95f, 41f), (1.4f, 41f), (2f, 83f), (2.1f, 79f), (2.75f, 79f), (3.05f, 180f), (3.17f, 173f), (3.29f, 180f), (3.39f, 178f), (TurnLength, 180f) };
    // When the jaw falls shut in the laugh. The same moments as in Midnight.
    static readonly float[] Knocks = { 0.8f, 1.4f, 1.92f, 2.38f, 2.8f, 3.26f, 3.84f, 4.6f, 5.6f };

    static readonly (float tone, float ring, float size)[] Hinge = { (310f, 14f, 1f), (655f, 18f, 0.8f), (1130f, 20f, 0.5f), (1890f, 18f, 0.25f) }, Beam = { (92f, 6f, 1.2f), (171f, 8f, 1f), (296f, 10f, 0.8f), (520f, 12f, 0.35f) };
    static System.Random Chance;

    static float R(float a, float b) => Mathf.Lerp(a, b, (float)Chance.NextDouble());
    static float[] Empty(float seconds) => new float[(int)(seconds * Rate)];

    public static string Make()
    {
        Chance = new System.Random(12);
        return string.Join("\n",
            Write("Clock strike", InRoom(Strike(), 8f, 6f, 0.5f), 0.68f),
            Write("Clock gears", InRoom(Gears(), TurnLength + 2.5f, 4.5f, 0.4f), 0.66f),
            Write("Clock laugh", InRoom(Laugh(), LaughLength + 1.2f, 4.5f, 0.4f), 0.66f));
    }

    static float Peak(Track track) => Mathf.Max(track.Left.Max(Mathf.Abs), track.Right.Max(Mathf.Abs));

    static string Write(string name, Track track, float peak)
    {
        float size = peak / Peak(track);
        for (int i = 0; i < track.Length; i++)
        {
            track.Left[i] *= size;
            track.Right[i] *= size;
        }
        string path = $"Assets/Sounds/{name}.wav";
        track.Save(path);
        AssetDatabase.ImportAsset(path);
        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.7f;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
        return $"{name}: {track.Length / (float)Rate:F1} s, peak {Peak(track):F2}";
    }

    // One tone of a struck thing, dying out.
    static void Ring(float[] sound, float at, float tone, float fall, float size)
    {
        int first = (int)(at * Rate);
        for (int i = first; i < sound.Length; i++)
        {
            float t = (i - first) / (float)Rate;
            if (t * fall > 9f) break;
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
            if (t * fall > 9f) break;
            band.Pass(R(-1f, 1f) * Mathf.Exp(-t * fall) * Mathf.Clamp01(t * 1500f), tone, sharpness);
            sound[i] += band.Band * size;
        }
    }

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

    // Sticks and slips, through the tones of the thing that sticks. Pace gives slips per second and force.
    static void Rub(float[] sound, (float tone, float ring, float size)[] body, Func<float, (float slips, float force)> pace, float pitch, float size)
    {
        Filter[] rings = body.Select(_ => new Filter()).ToArray();
        float wait = 0f, push = 0f, wander = 1f;
        for (int i = 0; i < sound.Length; i++)
        {
            (float slips, float force) = pace(i / (float)Rate);
            wait -= slips / Rate;
            if (wait <= 0f)
            {
                push = R(0.45f, 1f) * force;
                wait = R(0.7f, 1.3f);
                wander = R(0.96f, 1.05f);
            }
            for (int k = 0; k < rings.Length; k++)
            {
                rings[k].Pass(push, body[k].tone * pitch * wander, body[k].ring);
                sound[i] += rings[k].Band * body[k].size * size;
            }
            push *= 0.88f;
        }
    }

    // Deep, and split: the tones do not agree and the edges of the crack buzz against each other.
    static float[] Strike()
    {
        float[] sound = Empty(7.5f);
        const float tone = 98f;
        foreach ((float part, float fall, float size) in new[] { (0.5f, 0.45f, 0.2f), (1f, 0.6f, 0.75f), (1.18f, 0.75f, 0.6f), (1.53f, 1.1f, 0.3f), (2f, 0.9f, 0.7f), (2.67f, 1.3f, 0.5f), (3.04f, 1.6f, 0.45f), (4.15f, 2.2f, 0.35f), (5.4f, 3.2f, 0.24f), (6.9f, 5.5f, 0.08f) })
        {
            Ring(sound, 0.003f, tone * part, fall, size);
            Ring(sound, 0.003f, tone * part * 1.011f + 0.4f, fall * 1.25f, size * 0.55f);
        }
        var buzz = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate, touch = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Circle * tone * t)), 6f);
            buzz.Pass(R(-1f, 1f) * touch, 1250f, 1.8f);
            sound[i] += buzz.Band * 1.6f * Mathf.Exp(-t * 2.6f);
        }
        // The hammer.
        Burst(sound, 0f, 420f, 0.9f, 55f, 1.1f);
        Burst(sound, 0f, 1900f, 1.2f, 160f, 0.5f);
        Ring(sound, 0f, 61f, 14f, 0.4f);
        return sound;
    }

    static float DegreesAt(float t)
    {
        for (int i = 1; i < Movement.Length; i++)
            if (t < Movement[i].at) return Mathf.Lerp(Movement[i - 1].degrees, Movement[i].degrees, Mathf.SmoothStep(0f, 1f, (t - Movement[i - 1].at) / (Movement[i].at - Movement[i - 1].at)));
        return 180f;
    }

    static void Clank(float[] sound, float at, float size)
    {
        Ring(sound, at, 58f, 11f, 0.4f * size);
        Ring(sound, at, 97f, 13f, 0.45f * size);
        Burst(sound, at, 240f, 1f, 40f, 1.3f * size);
        foreach ((float tone, float fall, float loud) in new[] { (347f, 9f, 0.45f), (812f, 13f, 0.35f), (1490f, 20f, 0.2f) }) Ring(sound, at, tone * R(0.97f, 1.03f), fall, loud * size);
    }

    static float[] Gears()
    {
        float[] sound = Empty(TurnLength + 1.5f);
        const float step = 0.002f, cog = 5f;
        // Every cog that passes is heard, so the sound cannot run ahead of the disc.
        for (float t = step; t < TurnLength; t += step)
        {
            float before = DegreesAt(t - step), now = DegreesAt(t);
            if (Mathf.Floor(before / cog) == Mathf.Floor(now / cog)) continue;
            float size = 0.3f + 0.3f * Mathf.Clamp01(Mathf.Abs(now - before) / step / 350f);
            Ring(sound, t, R(115f, 135f), 30f, 0.8f * size);
            Ring(sound, t, R(520f, 600f), 45f, 0.35f * size);
            Burst(sound, t, R(800f, 1100f), 1.5f, 110f, 1.1f * size);
        }
        float Speed(float t) => Mathf.Abs(DegreesAt(t + 0.01f) - DegreesAt(t - 0.01f)) / 0.02f;
        Rub(sound, Beam, t => (12f + Speed(t) * 0.35f, Mathf.Clamp01(Speed(t) / 40f)), 1f, 1.6f);
        // Stuck, the hinges strain harder and harder until they let go.
        float Strain(float t) => t > 0.95f && t < 1.4f ? (t - 0.95f) / 0.45f : t > 2.1f && t < 2.75f ? (t - 2.1f) / 0.65f : 0f;
        Rub(sound, Hinge, t => (24f + 60f * Strain(t), Strain(t)), 0.8f, 2f);
        foreach ((float at, float size) in new[] { (0.12f, 0.6f), (0.85f, 0.75f), (1.4f, 0.4f), (2f, 0.85f), (2.75f, 0.5f), (3.05f, 1.9f), (3.29f, 0.7f), (TurnLength, 0.3f) }) Clank(sound, at, size);
        return sound;
    }

    static float[] Laugh()
    {
        float[] sound = Empty(LaughLength + 0.6f);
        // The jaw sinks open on a rusty hinge.
        Rub(sound, Hinge, t => (17f + 30f * Mathf.Min(t, 0.6f), 0.9f * Mathf.Sin(Mathf.Min(t / 0.6f, 1f) * Mathf.PI)), 0.62f, 1.8f);
        for (int k = 0; k < Knocks.Length; k++)
        {
            float at = Knocks[k], sag = Mathf.Lerp(1.12f, 0.74f, k / 8f), loud = Mathf.Lerp(1f, 0.7f, k / 8f);
            // Wood on wood, and all the teeth a moment later.
            foreach ((float tone, float fall, float size) in new[] { (74f, 15f, 0.5f), (143f, 19f, 0.65f), (262f, 25f, 0.6f), (467f, 36f, 0.4f) }) Ring(sound, at, tone * sag, fall, size * loud);
            Burst(sound, at, 620f * sag, 1.2f, 70f, loud);
            for (int tooth = 0; tooth < 4; tooth++) Ring(sound, at + 0.012f + tooth * R(0.012f, 0.02f), R(900f, 1500f), 90f, 0.14f * loud);
            if (k < Knocks.Length - 1) Breath(sound, at + 0.05f, (Knocks[k + 1] - at) * 0.85f, sag, loud);
        }
        // The last air leaves the bellows.
        Breath(sound, Knocks[8] + 0.05f, 0.75f, 0.6f, 0.5f);
        return sound;
    }

    // Leather bellows blow through a cracked wooden pipe, and the hinge falls along with them.
    static void Breath(float[] sound, float start, float length, float pitch, float loud)
    {
        Filter low = new Filter(), pipe = new Filter(), leak = new Filter();
        float[] air = Empty(length);
        for (int i = 0; i < air.Length; i++)
        {
            float t = i / (float)air.Length, swell = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.45f)), 1.5f), fall = pitch * Mathf.Lerp(1.25f, 0.72f, t);
            float flap = 0.55f + 0.45f * Mathf.Sin(i / (float)Rate * Circle * 23f), noise = R(-1f, 1f) * swell * flap;
            low.Pass(noise, 150f * fall, 5f);
            pipe.Pass(noise, 395f * fall, 11f);
            leak.Pass(noise, 2300f, 1f);
            air[i] = (low.Band * 1.6f + pipe.Band * 3.6f + leak.Band * 0.16f) * loud;
        }
        Rub(air, Hinge, t => (Mathf.Lerp(70f, 26f, t / length), 0.7f * Mathf.Sin(Mathf.PI * t / length)), 0.55f * pitch, 1.1f * loud);
        int first = (int)(start * Rate);
        for (int i = 0; i < air.Length && first + i < sound.Length; i++) sound[first + i] += air[i];
    }
}
