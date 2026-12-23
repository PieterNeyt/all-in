using UnityEngine;

// Our own small orchestra. Every instrument is a formula that gives one note.
public static class Instruments
{
    const int Rate = Track.Rate;
    static readonly System.Random random = new System.Random(4);

    public static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
    static float Tone(float note) => 440f * Mathf.Pow(2f, (note - 69f) / 12f);
    static float[] Empty(float seconds) => new float[(int)(seconds * Rate)];

    // A note that swells and dies: attack and release in seconds.
    static float Swell(int i, int length, float attack, float release) => Mathf.SmoothStep(0f, 1f, i / (attack * Rate)) * Mathf.SmoothStep(0f, 1f, (length - i) / (release * Rate));

    // A plucked string: noise that runs in a circle and gets duller every round.
    public static float[] Pluck(int note, float length, float bright)
    {
        var line = new float[Mathf.Max(2, Mathf.RoundToInt(Rate / Tone(note)))];
        float before = 0f;
        for (int i = 0; i < line.Length; i++) line[i] = before += (R(-1f, 1f) - before) * bright;
        float[] sound = Empty(length);
        for (int i = 0; i < sound.Length; i++)
        {
            int k = i % line.Length;
            sound[i] = line[k] * Mathf.Clamp01((sound.Length - i) / 2400f);
            line[k] = (line[k] + line[(k + 1) % line.Length]) * 0.4985f;
        }
        return sound;
    }

    // A small steel tooth of a music box.
    public static float[] Tooth(int note, float detune)
    {
        float[] sound = Empty(1.6f);
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate, turn = t * Tone(note) * detune * 2f * Mathf.PI;
            sound[i] = Mathf.Sin(turn) * Mathf.Exp(-t * 3.4f) + 0.35f * Mathf.Sin(turn * 3.01f) * Mathf.Exp(-t * 9f) + 0.16f * Mathf.Sin(turn * 6.2f) * Mathf.Exp(-t * 24f);
        }
        return sound;
    }

    // A row of violins, never quite in tune with each other. Shiver makes them tremble.
    public static float[] Strings(float note, float length, float attack, float release, float bright, float shiver = 0f, float slide = 0f)
    {
        float[] sound = Empty(length);
        var turns = new[] { R(0f, 1f), R(0f, 1f), R(0f, 1f), R(0f, 1f) };
        var soft = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate, sum = 0f, tone = Tone(note + slide * i / sound.Length);
            for (int k = 0; k < 4; k++)
            {
                turns[k] = (turns[k] + tone * (1f + (k - 1.5f) * 0.0032f + 0.0025f * Mathf.Sin(t * (4.6f + k * 0.4f) * 6.28f + k)) / Rate) % 1f;
                sum += turns[k] * 2f - 1f;
            }
            soft.Pass(sum * 0.25f, Mathf.Lerp(300f, bright, Swell(i, sound.Length, attack * 1.3f, release)), 0.7f);
            sound[i] = soft.Low * Swell(i, sound.Length, attack, release) * (1f - shiver * (0.5f + 0.5f * Mathf.Sin(t * 13f * 6.28f)));
        }
        return sound;
    }

    // Voices without words. Dark is "oo", light is "aa".
    public static float[] Choir(float note, float length, float attack, float release, float light)
    {
        float[] sound = Empty(length);
        var turns = new[] { R(0f, 1f), R(0f, 1f), R(0f, 1f) };
        Filter one = new Filter(), two = new Filter(), three = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate, sum = R(-0.12f, 0.12f), open = light * (0.8f + 0.2f * Mathf.Sin(t * 0.9f));
            for (int k = 0; k < 3; k++)
            {
                turns[k] = (turns[k] + Tone(note) * (1f + (k - 1) * 0.005f + 0.006f * Mathf.Sin(t * (5f + k * 0.37f) * 6.28f + k * 2f)) / Rate) % 1f;
                sum += Mathf.Pow(1f - turns[k], 2f) * 2f - 0.67f;
            }
            one.Pass(sum, Mathf.Lerp(330f, 760f, open), 5f);
            two.Pass(sum, Mathf.Lerp(700f, 1180f, open), 7f);
            three.Pass(sum, 2700f, 7f);
            sound[i] = (one.Band * 0.5f + two.Band * 0.35f + three.Band * 0.1f * open) * 0.45f * Swell(i, sound.Length, attack, release);
        }
        return sound;
    }

    // Horns: the louder, the brighter.
    public static float[] Horn(float note, float length, float bright)
    {
        float[] sound = Empty(length);
        float turn = 0f, other = 0.3f;
        var soft = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float loud = Swell(i, sound.Length, 0.07f, 0.22f);
            turn = (turn + Tone(note) / Rate) % 1f;
            other = (other + Tone(note) * 1.003f / Rate) % 1f;
            soft.Pass((turn + other - 1f) * 0.6f, 200f + bright * loud, 0.8f);
            sound[i] = soft.Low * loud;
        }
        return sound;
    }

    public static float[] Organ(float note, float length)
    {
        float[] sound = Empty(length);
        float[] pipes = { 0.5f, 1f, 1.5f, 2f, 3f, 4f, 6f, 8f }, sizes = { 0.5f, 1f, 0.35f, 0.8f, 0.4f, 0.5f, 0.2f, 0.25f };
        for (int p = 0; p < pipes.Length; p++)
            for (int i = 0; i < sound.Length; i++) sound[i] += Mathf.Sin(i * Tone(note) * pipes[p] * (1f + p * 0.0004f) * 6.2832f / Rate) * sizes[p] * 0.25f;
        for (int i = 0; i < sound.Length; i++) sound[i] *= Swell(i, sound.Length, 0.02f, 0.12f);
        return sound;
    }

    public static float[] Drum(float note, float length)
    {
        float[] sound = Empty(length);
        float turn = 0f;
        var skin = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate;
            turn += Tone(note) * (1f + 0.5f * Mathf.Exp(-t * 28f)) / Rate;
            skin.Pass(R(-1f, 1f) * Mathf.Exp(-t * 45f), 700f, 0.8f);
            sound[i] = (Mathf.Sin(turn * 6.2832f) + 0.4f * Mathf.Sin(turn * 9.42f)) * Mathf.Exp(-t * 4.2f) + skin.Low * 0.6f;
        }
        return sound;
    }

    // Air that rushes towards you, up to its end.
    public static float[] Rush(float length, float low, float high)
    {
        float[] sound = Empty(length);
        var band = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)sound.Length;
            band.Pass(R(-1f, 1f), Mathf.Lerp(low, high, t * t), 1.2f);
            sound[i] = band.Band * t * t * t * Mathf.Clamp01((sound.Length - i) / 900f);
        }
        return sound;
    }

    public static float[] Bell(float tone, float length)
    {
        float[] sound = Empty(length);
        foreach ((float part, float size, float fall) in new[] { (0.5f, 0.5f, 0.6f), (1f, 0.6f, 0.9f), (1.19f, 0.5f, 1.1f), (1.5f, 0.3f, 1.5f), (2f, 0.45f, 1.7f), (2.74f, 0.25f, 2.8f), (4.1f, 0.15f, 5f) })
            for (int i = 0; i < sound.Length; i++) sound[i] += size * Mathf.Sin(i * part * tone * 6.2832f / Rate) * Mathf.Exp(-fall * i / Rate) * Mathf.Clamp01(i / 60f) * Mathf.Clamp01((sound.Length - i) / 9000f);
        return sound;
    }

    // Iron rings in a few places at once.
    static readonly (float tone, float ring, float size)[] Iron = { (310f, 26f, 0.6f), (570f, 30f, 1f), (940f, 34f, 0.8f), (1510f, 36f, 0.6f), (2380f, 34f, 0.35f) };

    // Rust: the hinge sticks and slips. The faster it moves, the closer the slips.
    public static float[] Creak(float length)
    {
        float[] sound = Empty(length);
        var rings = new Filter[Iron.Length];
        for (int k = 0; k < rings.Length; k++) rings[k] = new Filter();
        float next = 0f, push = 0f;
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)sound.Length, wander = Mathf.PerlinNoise(t * 9f, 3f), speed = Mathf.Lerp(26f, 120f, t) * Mathf.Lerp(0.35f, 1.8f, wander);
            if (i >= next)
            {
                push = R(0.5f, 1f);
                next = i + Rate / speed * R(0.8f, 1.2f);
            }
            float bend = 1f + 0.22f * (wander - 0.5f) + 0.1f * t;
            for (int k = 0; k < rings.Length; k++)
            {
                rings[k].Pass(push, Iron[k].tone * bend, Iron[k].ring);
                sound[i] += rings[k].Band * Iron[k].size;
            }
            push *= 0.9f;
            sound[i] *= Mathf.Clamp01(t * 12f) * Mathf.Clamp01((1f - t) * 20f) * 0.5f;
        }
        return sound;
    }

    // Two tall iron leaves that start to move: hinges that groan, bars that rattle in their frame, a foot that drags over the stones.
    public static float[] GateSwing(float length)
    {
        float[] sound = Empty(length);
        (float tone, float ring, float size)[] hinge = { (92f, 9f, 1f), (171f, 12f, 1.3f), (288f, 14f, 1.6f), (455f, 16f, 1.3f) }, bar = { (640f, 45f, 1.4f), (1130f, 50f, 1.1f), (1870f, 55f, 0.7f) };
        var rings = new Filter[hinge.Length + bar.Length];
        for (int k = 0; k < rings.Length; k++) rings[k] = new Filter();
        Filter drag = new Filter(), low = new Filter();
        float next = 0f, slip = 0f, knock = 0f;
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)sound.Length, wander = Mathf.PerlinNoise(t * 5f, 7f), noise = R(-1f, 1f), pace = 0.25f + 0.75f * t;
            if (i >= next)
            {
                slip = R(0.4f, 1f);
                next = i + Rate / (Mathf.Lerp(13f, 38f, t) * Mathf.Lerp(0.5f, 1.5f, wander)) * R(0.75f, 1.25f);
            }
            if (R(0f, 1f) < 0.00022f * pace) knock = R(0.4f, 1f);
            for (int k = 0; k < hinge.Length; k++)
            {
                rings[k].Pass(slip, hinge[k].tone * (0.88f + 0.24f * wander), hinge[k].ring);
                sound[i] += rings[k].Band * hinge[k].size;
            }
            for (int k = 0; k < bar.Length; k++)
            {
                rings[hinge.Length + k].Pass(knock * noise, bar[k].tone, bar[k].ring);
                sound[i] += rings[hinge.Length + k].Band * bar[k].size;
            }
            slip *= 0.94f;
            knock *= 0.985f;
            drag.Pass(noise, 750f, 0.9f);
            low.Pass(noise, 85f, 1.2f);
            sound[i] += (drag.Band * 0.16f * (0.6f + 0.4f * Mathf.Sin(t * 60f + wander * 9f)) + low.Low * 0.25f) * pace;
            sound[i] *= Mathf.Clamp01(t * 8f) * Mathf.Clamp01((1f - t) * 60f);
        }
        return sound;
    }

    // A struck iron bar rings in the ratios of a free bar, never in a chord.
    static readonly float[] Bar = { 1f, 2.756f, 5.404f, 8.933f };

    static void Strike(float[] sound, float at, float tone, float size, float fall)
    {
        int first = (int)(at * Rate);
        for (int k = 0; k < Bar.Length; k++)
            for (int i = first; i < sound.Length; i++)
            {
                float t = (i - first) / (float)Rate;
                sound[i] += Mathf.Sin(6.2832f * tone * Bar[k] * t) * Mathf.Exp(-t * fall * (1f + k * 0.9f)) * size / (1f + k * 0.55f);
            }
    }

    static void Thud(float[] sound, float at, float tone, float size, float fall)
    {
        int first = (int)(at * Rate);
        var dull = new Filter();
        for (int i = first; i < sound.Length; i++)
        {
            float t = (i - first) / (float)Rate;
            dull.Pass(R(-1f, 1f) * Mathf.Exp(-t * 28f), 420f, 0.8f);
            sound[i] += (Mathf.Sin(6.2832f * tone * (t - 0.12f * t * t)) * Mathf.Exp(-t * fall) + dull.Low * 1.3f) * size;
        }
    }

    // The walls around the yard answer, duller every time.
    static float[] Echo(float[] dry, float size, params float[] late)
    {
        var wet = (float[])dry.Clone();
        for (int k = 0; k < late.Length; k++)
        {
            int shift = (int)(late[k] * Rate);
            var far = new Filter();
            for (int i = shift; i < wet.Length; i++)
            {
                far.Pass(dry[i - shift], 1500f / (k + 1f), 0.7f);
                wet[i] += far.Low * size / (k + 1f);
            }
        }
        return wet;
    }

    // One leaf, then the other, everything rattles, and then the bolt falls.
    public static float[] GateLock()
    {
        float[] sound = Empty(4.2f);
        Thud(sound, 0f, 58f, 0.5f, 7f);
        Thud(sound, 0.07f, 71f, 0.4f, 9f);
        foreach ((float at, float tone, float size) in new[] { (0f, 118f, 0.6f), (0.004f, 163f, 0.55f), (0.07f, 131f, 0.55f), (0.074f, 207f, 0.5f) }) Strike(sound, at, tone, size, 1.7f);
        for (int k = 0; k < 11; k++) Strike(sound, 0.13f + 0.05f * k + 0.004f * k * k, R(260f, 520f), 0.34f * Mathf.Exp(-k * 0.2f), 11f);
        // The bolt.
        Thud(sound, 0.98f, 82f, 0.5f, 13f);
        Strike(sound, 0.98f, 236f, 0.6f, 5f);
        Strike(sound, 1.06f, 301f, 0.35f, 8f);
        return Echo(sound, 0.5f, 0.17f, 0.31f, 0.52f);
    }

    // Oak in a stone hall.
    public static float[] DoorShut()
    {
        float[] sound = Empty(2.6f);
        Thud(sound, 0f, 62f, 1f, 7f);
        Thud(sound, 0.045f, 88f, 0.6f, 11f);
        Strike(sound, 0.05f, 190f, 0.1f, 9f);
        return Echo(sound, 0.55f, 0.11f, 0.23f, 0.41f);
    }

    // Thin steel that falls open.
    public static float[] BootDrop()
    {
        float[] sound = Empty(0.9f);
        Thud(sound, 0f, 96f, 0.7f, 16f);
        Strike(sound, 0f, 148f, 0.16f, 14f);
        Thud(sound, 0.21f, 110f, 0.22f, 20f);
        return sound;
    }

    public static float[] Tap(float tone, float length)
    {
        float[] sound = Empty(length);
        for (int i = 0; i < sound.Length; i++) sound[i] = Mathf.Exp(-6f * i / sound.Length) * (Mathf.Sin(i * tone * 6.2832f / Rate) * 0.6f + R(-0.5f, 0.5f));
        return sound;
    }

    public static float[] Caw()
    {
        float[] sound = Empty(0.3f);
        Filter one = new Filter(), two = new Filter();
        float phase = 0f, high = R(0.92f, 1.08f);
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)sound.Length;
            phase = (phase + high * Mathf.Lerp(560f, 400f, t) * (1f + R(-0.25f, 0.25f)) / Rate) % 1f;
            float raw = (phase * 2f - 1f) * 0.7f + R(-0.5f, 0.5f);
            one.Pass(raw, 1250f * high, 4f);
            two.Pass(raw, 2100f * high, 5f);
            sound[i] = (one.Band + two.Band * 0.7f) * Mathf.Clamp01(t * 14f) * Mathf.Pow(1f - t, 0.7f);
        }
        return sound;
    }
}
