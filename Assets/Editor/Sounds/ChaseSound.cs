using System;
using UnityEngine;
using static SoundKit;

// What plays while he runs after somebody (ChaseMusic): five pieces from the host to the demon, each wilder than the one before.
// Every piece is a loop that begins with a blow, and has an end of its own for whoever shakes him off.
public static class ChaseSound
{
    const float EndLong = 5f;

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        const AudioClipLoadType Ready = AudioClipLoadType.CompressedInMemory; // A stream comes too late for the blow.
        batch.Air("Chase heart", 0.083f, HeartRace, Ready);
        batch.Air("Chase clock", 0.083f, Clock, Ready);
        batch.Air("Chase organ", 0.083f, Organ, Ready);
        batch.Air("Chase drums", 0.083f, Drums, Ready);
        batch.Air("Chase demon", 0.083f, Demon, Ready);
        batch.Short("Chase heart end", 0.4f, HeartEnd);
        batch.Short("Chase clock end", 0.4f, ClockEnd);
        batch.Short("Chase organ end", 0.4f, OrganEnd);
        batch.Short("Chase drums end", 0.4f, DrumsEnd);
        batch.Short("Chase demon end", 0.4f, DemonEnd);
        return batch.Report;
    }

    static float Tone(float note) => 440f * Mathf.Pow(2f, (note - 69f) / 12f);
    static float Bent(float x) => (float)Math.Tanh(x);
    static float Late(float most) => R(-most, most);

    // ---- Players ----

    // A row of cellos with short bows: rough at the start, dull behind it, in a wooden body.
    public static float[] Bows(float note, float length, float bright)
    {
        float[] sound = Empty(length);
        float[] turns = new float[7], off = new float[7];
        for (int k = 0; k < turns.Length; k++) (turns[k], off[k]) = (R(0f, 1f), 1f + R(-0.007f, 0.007f));
        Filter soft = new Filter(), wood = new Filter(), nose = new Filter(), hair = new Filter();
        float tone = Tone(note);
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate, sum = 0f, bite = Mathf.Exp(-t * 16f);
            for (int k = 0; k < turns.Length; k++)
            {
                turns[k] = (turns[k] + tone * off[k] * (1f + 0.012f * bite) / Rate) % 1f;
                sum += turns[k] * 2f - 1f;
            }
            hair.Pass(R(-1f, 1f), 2600f, 0.9f);
            sum = sum * 0.2f + hair.Band * (0.05f + 0.35f * bite);
            soft.Pass(sum, 260f + bright * (0.3f + 0.7f * bite), 0.8f);
            wood.Pass(soft.Low, 230f, 3f);
            nose.Pass(soft.Low, 620f, 2.5f);
            float loud = Mathf.Clamp01(t / 0.006f) * Mathf.Exp(-t * 2.2f / length) * Mathf.SmoothStep(0f, 1f, (length - t) / 0.05f);
            sound[i] = Bent((soft.Low + wood.Band * 0.5f + nose.Band * 0.35f) * 1.6f) * loud * 0.7f;
        }
        return sound;
    }

    // A skin as wide as a man is tall. The tones of a round skin do not agree.
    public static float[] Skin(float tone, float length, float hard)
    {
        float[] sound = Empty(length);
        float turn = 0f, fall = 3.4f / length;
        Filter slap = new Filter(), stick = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate, noise = R(-1f, 1f);
            turn += tone * (1f + 0.7f * hard * Mathf.Exp(-t * 34f)) / Rate;
            float skin = Mathf.Sin(Circle * turn) * Mathf.Exp(-t * fall) + 0.55f * Mathf.Sin(Circle * turn * 1.59f) * Mathf.Exp(-t * fall * 2.1f) + 0.4f * Mathf.Sin(Circle * turn * 2.14f) * Mathf.Exp(-t * fall * 3.2f) + 0.25f * Mathf.Sin(Circle * turn * 2.92f) * Mathf.Exp(-t * fall * 4.4f);
            slap.Pass(noise * Mathf.Exp(-t * 38f), 480f, 0.8f);
            stick.Pass(noise * Mathf.Exp(-t * 160f), 2300f, 0.9f);
            sound[i] = Bent((skin * 0.9f + slap.Band * 1.5f * hard + stick.Band * 1.1f * hard) * 1.5f) * Mathf.Clamp01((sound.Length - i) / 2400f) * 0.8f;
        }
        return sound;
    }

    // A piano with screws and rubber between its strings: a knock, a tone that is not quite one, and something that rattles along.
    static float[] Screwed(float note, float length, float rattle)
    {
        float[] sound = Empty(length);
        float tone = Tone(note), buzz = R(1700f, 2200f);
        for (int part = 1; part <= 11; part++)
        {
            float high = tone * part * Mathf.Sqrt(1f + 0.0011f * part * part) * (part % 3 == 0 ? 1.021f : 1f), size = 0.5f / Mathf.Pow(part, 0.85f), fall = 1.1f + part * 0.85f;
            Ring(sound, 0f, high, fall, size);
            Ring(sound, 0f, high * 1.0021f, fall * 1.2f, size * 0.7f);
        }
        var screw = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            // Only where the string swings out far enough does it touch the screw.
            screw.Pass(Mathf.Max(0f, Mathf.Abs(sound[i]) - 0.25f) * R(-1f, 1f), buzz, 4f);
            sound[i] = Bent((sound[i] + screw.Band * 2.4f * rattle) * 1.3f) * Mathf.Clamp01(i / 53f) * Mathf.Clamp01((sound.Length - i) / 3600f) * 0.7f;
        }
        Burst(sound, 0f, 190f, 1.2f, 48f, 0.8f);
        Burst(sound, 0f, 1150f, 3f, 120f, 0.5f);
        return sound;
    }

    // A tooth of a wheel that catches: dry wood and brass.
    public static float[] Cog(float pitch, float hard)
    {
        float[] sound = Empty(0.22f);
        Burst(sound, 0f, 2600f * pitch, 4f, 320f, 0.9f * hard);
        Burst(sound, R(0.009f, 0.014f), 1500f * pitch, 5f, 240f, 0.5f);
        foreach ((float tone, float fall, float size) in new[] { (212f, 38f, 0.35f), (655f, 52f, 0.28f), (1730f, 70f, 0.16f), (3120f, 90f, 0.1f) }) Ring(sound, 0f, tone * pitch, fall, size * hard);
        return sound;
    }

    // Pipes with too much wind: each a little false, all through the same shaking bellows.
    public static float[] Pipes(float note, float length, float reed)
    {
        float[] sound = Empty(length);
        float[] pipes = { 0.5f, 1f, 1.5f, 2f, 3f, 4f, 5.04f }, sizes = { 0.8f, 1f, 0.3f, 0.7f, 0.4f, 0.4f, 0.2f }, turns = new float[7], off = new float[7];
        for (int p = 0; p < pipes.Length; p++) (turns[p], off[p]) = (R(0f, 1f), pipes[p] * (1f + R(-0.003f, 0.003f)));
        float tone = Tone(note), rasp = 0f;
        var throat = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate, wind = 1f + 0.0028f * Mathf.Sin(t * 41f), sum = 0f;
            for (int p = 0; p < pipes.Length; p++)
            {
                turns[p] = (turns[p] + tone * off[p] * wind / Rate) % 1f;
                sum += Mathf.Sin(Circle * turns[p]) * sizes[p];
            }
            rasp = (rasp + tone * wind * 1.002f / Rate) % 1f;
            throat.Pass((rasp < 0.32f ? 1f : -0.47f) + R(-0.1f, 0.1f), Mathf.Min(tone * 5f, 1900f), 1.1f);
            sound[i] = Bent(sum * 0.32f + throat.Low * 0.55f * reed) * Mathf.SmoothStep(0f, 1f, t / 0.018f) * Mathf.SmoothStep(0f, 1f, (length - t) / 0.07f) * 0.6f;
        }
        return sound;
    }

    // Low brass that is blown until it tears.
    public static float[] Brass(float note, float length, float drop)
    {
        float[] sound = Empty(length), turns = new float[5];
        for (int k = 0; k < turns.Length; k++) turns[k] = R(0f, 1f);
        Filter bell = new Filter(), nose = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate, gone = t / length, loud = Mathf.SmoothStep(0f, 1f, t / 0.05f) * Mathf.Pow(1f - gone, 1.3f), sum = 0f, tone = Tone(note - drop * gone * gone);
            for (int k = 0; k < turns.Length; k++)
            {
                turns[k] = (turns[k] + tone * (1f + (k - 2) * 0.0045f + 0.003f * Mathf.Sin(t * (5f + k) * 6f)) / Rate) % 1f;
                sum += turns[k] * 2f - 1f;
            }
            bell.Pass(Bent(sum * 0.9f), 160f + 2100f * loud * loud, 1.1f);
            nose.Pass(bell.Low, 520f, 2f);
            sound[i] = Bent((bell.Low + nose.Band * 0.5f) * 1.5f) * loud * 0.7f;
        }
        return sound;
    }

    // Bows pressed far too hard on the thinnest strings, each finding its own wrong tone.
    public static float[] Screech(float note, float length, float attack, float slide)
    {
        const int Players = 6;
        float[] sound = Empty(length), turns = new float[Players], off = new float[Players], shake = new float[Players], goal = new float[Players];
        for (int k = 0; k < Players; k++) (turns[k], off[k]) = (R(0f, 1f), R(-1.3f, 1.3f));
        Filter one = new Filter(), two = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate, gone = t / length, sum = 0f;
            for (int k = 0; k < Players; k++)
            {
                if (i % 700 == k * 100) goal[k] = R(-0.4f, 0.4f);
                shake[k] += (goal[k] - shake[k]) * 0.002f;
                turns[k] = (turns[k] + Tone(note + off[k] + shake[k] + slide * gone * gone) / Rate) % 1f;
                sum += turns[k] * 2f - 1f;
            }
            sum = sum * 0.22f + R(-0.22f, 0.22f);
            one.Pass(sum, 2300f, 1.1f);
            two.Pass(sum, 3900f, 2f);
            float loud = Mathf.SmoothStep(0f, 1f, t / attack) * Mathf.SmoothStep(0f, 1f, (length - t) / Mathf.Min(0.35f, length * 0.4f));
            sound[i] = Bent((one.Band + two.Band * 0.5f) * 1.7f) * loud * (0.72f + 0.28f * Mathf.Sin(t * 88f)) * 0.6f;
        }
        return sound;
    }

    // Down to where you no longer hear it but feel it.
    public static float[] Sub(float from, float to, float length)
    {
        float[] sound = Empty(length);
        float turn = 0f;
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate;
            turn += Mathf.Lerp(to, from, Mathf.Exp(-t * 7f)) / Rate;
            sound[i] = Bent(Mathf.Sin(Circle * turn) * 1.7f) * Mathf.Exp(-t * 3f / length) * Mathf.Clamp01(t * 300f) * Mathf.Clamp01((length - t) * 12f) * 0.8f;
        }
        return sound;
    }

    public static float[] Thump()
    {
        float[] sound = Empty(0.7f);
        Music.Heart(sound, 0f, 1f);
        // On small speakers there is no 50 hertz.
        foreach (float at in new[] { 0f, 0.24f }) Burst(sound, at, 240f, 1.4f, 55f, 0.5f);
        return sound;
    }

    // Air and strings that climb and break off where the next blow falls.
    public static void Rise(Track music, float until, float length, float note, float size)
    {
        float[] air = Empty(length);
        Hiss(air, 0f, length, t => (Mathf.Lerp(260f, 5200f, t * t), 1.6f, t * t * (0.75f + 0.25f * Mathf.Sin(t * t * length * 40f)) * Mathf.Clamp01((1f - t) * 60f)));
        music.Add(until - length, air, 0.5f * size, 0.3f);
        foreach ((float higher, float side) in new[] { (0f, -0.6f), (1f, 0.6f), (6f, 0f) }) music.Add(until - length, Instruments.Strings(note + higher, length, length * 0.9f, 0.03f, 2600f, 0.6f, 7f), 0.2f * size, side);
    }

    // All at once: he runs.
    public static void Strike(Track music, float at, float root, float size)
    {
        float[] iron = Empty(2.6f);
        Iron(iron, 0f, 118f, 2.6f, 0.7f);
        Iron(iron, 0.006f, 233f, 4f, 0.35f);
        music.Add(at, iron, 0.4f * size, 0.25f);
        music.Add(at, Skin(47f, 1.7f, 1f), 0.95f * size);
        music.Add(at + 0.011f, Skin(66f, 1.1f, 1f), 0.5f * size, -0.4f);
        music.Add(at, Sub(82f, 34f, 1.5f), 0.7f * size);
        foreach ((float note, float side) in new[] { (0f, -0.3f), (6f, 0.3f), (13f, 0f) }) music.Add(at, Brass(root + note, 1.5f, 1f), 0.34f * size, side);
        foreach (float note in new[] { 36f, 37f, 42f, 43f, 48f }) music.Add(at, Instruments.Strings(root + note, 1.1f, 0.006f, 0.6f, 4200f, 0.5f, -2f), 0.12f * size, (note - 42f) * 0.1f);
    }

    // ---- The desk ----

    // Every beat pushes the rest down for a moment: that is what makes it run.
    public static void Pump(Track bed, float beat, float depth)
    {
        for (int i = 0; i < bed.Length; i++)
        {
            float leaves = 1f - depth * Mathf.Exp(-(i / (float)Rate % beat) * 11f);
            bed.Left[i] *= leaves;
            bed.Right[i] *= leaves;
        }
    }

    // Pressed together, and nothing below what a speaker can do. Twice around, so that the filter has no seam either.
    public static Track Press(Track music, float drive)
    {
        double all = 0;
        for (int i = 0; i < music.Length; i++) all += music.Left[i] * music.Left[i] + music.Right[i] * music.Right[i];
        float size = drive * 0.25f / (float)Math.Sqrt(all / (2 * music.Length));
        foreach (float[] side in new[] { music.Left, music.Right })
        {
            var from = (float[])side.Clone();
            var low = new Filter();
            for (int i = 0; i < 2 * from.Length; i++)
            {
                low.Pass(from[i % from.Length] * size, 32f, 0.7f);
                side[i % from.Length] = Bent(low.High);
            }
        }
        return music;
    }

    // ---- 1. Low strings that run, and your heart below them ----

    static Track HeartRace()
    {
        const float beat = 60f / 156f, bar = beat * 4f, step = beat / 4f;
        const int bars = 32;
        int[] run = { 0, 0, 1, 0, 0, 3, 0, 0, 1, 0, 0, 6, 5, 0, 3, 1 }, roots = { 38, 38, 38, 39, 38, 38, 41, 37 };
        Track loop = new Track(bars * bar), bed = new Track(bars * bar);
        // Bars 17 to 20: he is so near that everything holds its breath.
        bool IsHeld(int b) => b >= 16 && b < 20;
        Happen(bed, 1.5f, 0.9f, 0.16f, music =>
        {
            for (int b = 0; b < bars; b++)
            {
                bool isFull = b >= 8 && !IsHeld(b), isLast = b >= 24;
                int root = roots[b % 8] + (b >= 28 ? 1 : 0);
                for (int k = 0; k < 16; k++)
                {
                    bool isAccent = k is 0 or 3 or 6 or 11 or 14;
                    if (IsHeld(b) && !isAccent) continue;
                    float at = b * bar + k * step + 0.005f + Late(0.005f), loud = (isAccent ? 0.6f : 0.36f) * R(0.88f, 1.1f) * (IsHeld(b) ? 0.45f : 1f);
                    int note = root + run[k];
                    music.Add(at, Bows(note, step * (isAccent ? 1.7f : 1.15f), isAccent ? 3000f : 1500f), loud, -0.35f);
                    if (isAccent) music.Add(at, Bows(note - 12, step * 2f, 1200f), loud * 0.85f, 0.15f);
                    if (isFull && (isLast || k % 2 == 0)) music.Add(at + 0.006f, Bows(note + 12, step * 1.1f, 3600f), loud * 0.5f, 0.5f);
                    if (isLast && k % 4 == 2) music.Add(at, Bows(note + 25, step * 1.4f, 4800f), loud * 0.3f, 0.7f);
                }
                if (b % 4 == 2 && !IsHeld(b)) foreach ((int note, float side) in new[] { (0, -0.3f), (1, 0.4f) }) music.Add(b * bar, Brass(26 + note + (isFull ? 12 : 0), bar * 1.7f, 0f), 0.24f, side);
                if (isFull && b % 4 == 0) foreach ((int note, float side) in new[] { (36, -0.5f), (37, 0.5f) }) music.Add(b * bar, Instruments.Strings(root + note, bar * 4f, bar * 2.2f, bar, 2400f, 0.7f, 1f), 0.1f, side);
            }
        });
        Pump(bed, beat * 2f, 0.4f);
        loop.Mix(bed, _ => 1f);
        Happen(loop, 1.9f, 1f, 0.14f, music =>
        {
            Strike(music, 0f, 26f, 1f);
            Strike(music, 20f * bar, 26f, 0.8f);
            for (int b = 0; b < bars; b++)
            {
                foreach (int half in new[] { 0, 2 }) music.Add((b * 4 + half) * beat, Thump(), IsHeld(b) ? 0.95f : 0.8f);
                if (b >= 4 && !IsHeld(b)) foreach ((float when, float loud) in new[] { (1f, 0.32f), (3f, 0.4f), (3.5f, b % 2 * 0.25f) }) music.Add((b * 4 + when) * beat + Late(0.006f), Skin(R(88f, 94f), 0.45f, 0.8f), loud, 0.3f);
                if (b >= 24) for (int k = 0; k < 8; k++) music.Add((b * 4 + k * 0.5f) * beat + Late(0.005f), Skin(R(118f, 128f), 0.2f, 0.6f), k % 3 == 0 ? 0.26f : 0.14f, -0.5f);
            }
            Rise(music, 20f * bar, 4f * bar, 62f, 0.9f);
            Rise(music, bars * bar, 2f * bar, 65f, 0.8f);
        });
        return Press(loop, 1.5f);
    }

    static Track HeartEnd()
    {
        var music = new Track(EndLong);
        music.Add(0f, Bows(26, 1.4f, 1800f), 0.8f);
        music.Add(0f, Bows(38, 1.2f, 2200f), 0.5f, -0.3f);
        foreach ((float note, float side) in new[] { (38f, -0.4f), (39f, 0.4f) }) music.Add(0.05f, Instruments.Strings(note, 3.4f, 0.1f, 2.8f, 900f, 0.4f, -1f), 0.35f, side);
        foreach ((float at, float loud) in new[] { (0f, 1f), (0.95f, 0.75f), (2.05f, 0.5f), (3.35f, 0.3f) }) music.Add(at, Thump(), loud);
        return Finish(music, 2.4f, 0.3f);
    }

    // ---- 2. A clock with a broken wheel, and a piano that cannot keep up ----

    // It runs faster and faster, and then the spring slips and it begins again.
    static Track Clock()
    {
        const float length = 49f, slips = 1.6f;
        const int all = 330;
        var loop = new Track(length);
        // The moment of every eighth, from slow to more than twice as fast.
        float When(int n)
        {
            float gone = n / (float)all;
            return (length - slips) * (1.36f * gone - 0.36f * gone * gone);
        }
        int[] low = { 26, 0, 0, 26, 0, 27, 0, 26, 0, 32 }, high = { 50, 0, 56, 51, 0, 0, 57, 50, 0, 63 };
        Happen(loop, 1.8f, 0.9f, 0.24f, music =>
        {
            Strike(music, 0f, 26f, 0.9f);
            for (int n = 0; n < all; n++)
            {
                float at = When(n), each = When(n + 1) - at;
                // Five and five, so that it limps.
                int k = n % 10, turn = n / 40 % 4, lift = turn == 1 ? 3 : turn == 3 ? 1 : 0;
                bool isAccent = k is 0 or 3 or 5 or 7, isBare = n >= 160 && n < 200;
                music.Add(at, Cog(k % 2 == 0 ? 1f : 0.81f, isAccent ? 1f : 0.7f), isAccent ? 0.5f : 0.32f, k % 2 == 0 ? -0.5f : 0.45f);
                // One tooth is bent: it always catches twice.
                if (k == 8) music.Add(at + each * 0.45f, Cog(1.24f, 0.8f), 0.36f, 0.6f);
                if (low[k] > 0) music.Add(at + 0.006f + Late(0.006f), Screwed(low[k] + lift, 1.1f, 1f), (k == 0 ? 0.75f : 0.52f) * (isBare ? 0.5f : 1f), -0.15f);
                if (k is 0 or 5) music.Add(at, Skin(54f, 0.8f, 0.7f), isBare ? 0.3f : 0.62f);
                if (n >= 40 && high[k] > 0 && !isBare) music.Add(at + 0.009f + Late(0.009f), Screwed(high[k] + lift, 0.55f, 0.5f), 0.27f * R(0.8f, 1.15f), 0.35f);
                if (n >= 80 && !isBare) music.Add(at + Late(0.004f), Bows(38 + lift + (isAccent ? 0 : 1), each * 0.9f, isAccent ? 2400f : 1300f), isAccent ? 0.34f : 0.2f, -0.4f);
                if (n >= 200 && k == 3) music.Add(at, Skin(R(100f, 108f), 0.35f, 0.9f), 0.34f, 0.4f);
                if (n >= 240) music.Add(at + each * 0.5f, Cog(1.5f, 0.6f), 0.24f, R(-0.8f, 0.8f));
                if (n >= 240 && k % 2 == 1) music.Add(at, Screwed(74 + lift + k % 3, 0.35f, 0.4f), 0.13f, 0.6f);
                // It strikes an hour that does not exist.
                if (n % 40 == 0 && n > 0) foreach ((float tone, float loud) in new[] { (146f, 0.2f), (207f, 0.13f) }) music.Add(at, Instruments.Bell(tone, 4.5f), loud, 0.2f);
            }
            for (int n = 80; n < all; n += 40) music.Add(When(n), Instruments.Strings(86 + n / 80, When(Mathf.Min(all, n + 38)) - When(n), 2.5f, 0.2f, 3000f, 0.8f, 1.5f), 0.07f, n % 80 == 0 ? -0.6f : 0.6f);
            Rise(music, When(200), 4f, 60f, 0.7f);
            for (float t = 0f, wait = 0.022f; t < 1.35f; t += wait, wait *= 1.035f) music.Add(length - slips + t, Cog(1.5f - t * 0.5f, 0.8f), 0.34f, 0.7f * Mathf.Sin(t * 9f));
            float[] spring = Empty(1.5f);
            Glide(spring, 0f, 520f, 96f, 1.3f, 1.6f, 0.4f);
            Glide(spring, 0f, 787f, 141f, 1.3f, 2.2f, 0.25f);
            music.Add(length - slips, spring, 0.4f, -0.3f);
            music.Add(length - slips, Instruments.Rush(slips - 0.02f, 200f, 4200f), 0.7f);
        });
        return Press(loop, 1.35f);
    }

    static Track ClockEnd()
    {
        var music = new Track(EndLong);
        music.Add(0f, Screwed(26, 3.5f, 1f), 0.9f, -0.2f);
        music.Add(0.02f, Screwed(33, 3f, 0.7f), 0.4f, 0.3f);
        for (float at = 0.18f, wait = 0.2f; at < 4.2f; at += wait, wait *= 1.27f) music.Add(at, Cog(0.95f - at * 0.05f, 0.9f), 0.5f - at * 0.08f, at % 0.5f > 0.25f ? 0.4f : -0.4f);
        music.Add(1.1f, Instruments.Bell(138f, 3.6f), 0.18f, 0.3f);
        return Finish(music, 2.6f, 0.35f);
    }

    // ---- 3. The organ of the host, and iron ----

    static Track Organ()
    {
        const float beat = 60f / 144f, bar = beat * 4f, step = beat / 3f;
        const int bars = 28;
        // Low, half a tone away from where it belongs, and never up to anything bright.
        int[][] chords = { new[] { 26, 38, 41, 44 }, new[] { 26, 38, 41, 44 }, new[] { 27, 39, 42, 45 }, new[] { 25, 37, 40, 46 } };
        int[] figure = { 0, 3, 6, 5, 3, 1, 0, 3, 8, 6, 5, 1 };
        Track loop = new Track(bars * bar), bed = new Track(bars * bar);
        bool IsBare(int b) => b >= 12 && b < 16;
        Happen(bed, 3.2f, 0.75f, 0.3f, music =>
        {
            for (int b = 0; b < bars; b++)
            {
                int[] chord = chords[b % 4];
                bool isFull = b >= 16;
                float at = b * bar;
                music.Add(at, Pipes(chord[0], bar * 0.97f, 0.7f), IsBare(b) ? 0.6f : 0.5f);
                if (!IsBare(b)) foreach ((float when, float length) in new[] { (0f, 0.62f), (1f, 0.3f), (1.667f, 0.62f), (2.667f, 0.62f), (3.333f, 0.3f) })
                    for (int k = 1; k < 4; k++) music.Add(at + when * beat + Late(0.004f), Pipes(chord[k], length * beat, 0.6f), 0.2f, (k - 2) * 0.5f);
                if (b >= 4 && !IsBare(b)) for (int k = 0; k < 12; k++) music.Add(at + k * step + Late(0.004f), Pipes(chord[1] + 12 + figure[k], step * 0.8f, 0.35f), k % 3 == 0 ? 0.17f : 0.11f, 0.4f);
                if (isFull) for (int k = 0; k < 12; k++) music.Add(at + k * step + Late(0.005f), Bows(chord[1] + (k % 3 == 0 ? 0 : figure[k]), step * 1.1f, k % 3 == 0 ? 3000f : 1700f), k % 3 == 0 ? 0.5f : 0.3f, -0.5f);
                if (b % 4 == 0 && b >= 12) foreach ((int note, float side) in new[] { (50, -0.5f), (51, 0.5f), (56, 0f) }) music.Add(at, Instruments.Choir(note, bar * 4f, bar * 1.5f, bar, isFull ? 0.7f : 0.15f), 0.3f, side);
            }
        });
        Pump(bed, beat * 2f, 0.35f);
        loop.Mix(bed, _ => 1f);
        Happen(loop, 2.6f, 0.95f, 0.22f, music =>
        {
            Strike(music, 0f, 26f, 1f);
            Strike(music, 16f * bar, 26f, 0.9f);
            for (int b = 0; b < bars; b++)
            {
                float at = b * bar;
                foreach ((float when, float loud) in new[] { (0f, 0.75f), (1.667f, 0.42f), (2f, 0.6f), (3.333f, b % 2 == 0 ? 0.3f : 0.5f) }) if (!IsBare(b) || when == 0f) music.Add(at + when * beat + Late(0.005f), Skin(when == 0f ? 50f : 58f, 0.9f, 0.8f), loud);
                // A chain, an anvil, a gate: never the same iron twice.
                if (b >= 2) foreach ((float when, float loud) in new[] { (1f, 0.42f), (3f, 0.55f), (3.667f, b % 4 == 3 ? 0.4f : 0f) })
                {
                    float[] iron = Empty(1.4f);
                    Iron(iron, 0f, R(165f, 330f), 6f, 0.9f);
                    Iron(iron, 0.004f, R(520f, 760f), 11f, 0.4f);
                    music.Add(at + when * beat + Late(0.006f), iron, loud * (IsBare(b) ? 0.45f : 0.72f), when < 2f ? -0.55f : 0.55f);
                }
                if (b >= 20) for (int k = 0; k < 12; k++) if (k % 3 != 0) music.Add(at + k * step + Late(0.005f), Skin(R(112f, 126f), 0.22f, 0.7f), 0.2f, 0.35f);
            }
            Rise(music, 16f * bar, 3f * bar, 60f, 0.9f);
            Rise(music, bars * bar, 2f * bar, 63f, 0.7f);
        });
        return Press(loop, 1.45f);
    }

    // The bellows run empty.
    static Track OrganEnd()
    {
        var music = new Track(EndLong);
        foreach ((float note, float loud, float side) in new[] { (26f, 0.6f, 0f), (38f, 0.4f, -0.4f), (41f, 0.3f, 0.4f), (44f, 0.3f, 0f) })
        {
            float[] pipe = Pipes(note, 3.6f, 0.5f), sunk = Empty(3.6f);
            float from = 0f;
            for (int i = 0; i < sunk.Length; i++)
            {
                float gone = i / (float)sunk.Length;
                sunk[i] = pipe[(int)from] * Mathf.Pow(1f - gone, 1.4f);
                from += 1f - 0.45f * gone * gone;
            }
            music.Add(0f, sunk, loud, side);
        }
        float[] iron = Empty(3f);
        Iron(iron, 0f, 131f, 1.9f, 0.8f);
        music.Add(0f, iron, 0.4f, 0.3f);
        music.Add(0f, Skin(48f, 1.6f, 0.9f), 0.8f);
        return Finish(music, 3.6f, 0.4f);
    }

    // ---- 4. Skins, and what climbs behind them ----

    static Track Drums()
    {
        const float beat = 60f / 168f, bar = beat * 4f, step = beat / 4f;
        const int bars = 36;
        // Sixteenths, and how hard. 9 is the largest skin.
        string[] large = { "9005007090006070", "9005007090600078" }, small = { "0030320300303033", "0330303303033034" };
        var loop = new Track(bars * bar);
        Happen(loop, 1.7f, 0.95f, 0.2f, music =>
        {
            foreach (int b in new[] { 0, 10, 20, 28 }) Strike(music, b * bar, 26f, b == 0 ? 1f : 0.85f);
            for (int b = 0; b < bars; b++)
            {
                // The last bar before every blow has a hole in it.
                bool hasHole = b is 9 or 19 or 27 or bars - 1, isBare = b >= 16 && b < 19, isFull = b >= 20;
                for (int k = 0; k < (hasHole ? 12 : 16); k++)
                {
                    float at = b * bar + k * step;
                    int hit = large[b % 2][k] - '0', edge = small[b % 2][k] - '0';
                    // Three men who never quite agree.
                    if (hit > 0 && (!isBare || hit == 9)) for (int man = 0; man < 3; man++) music.Add(at + 0.007f + Late(0.007f), Skin((hit == 9 ? 49f : hit > 6 ? 62f : 74f) * (1f + man * 0.06f), hit == 9 ? 1.2f : 0.7f, 0.6f + hit * 0.04f), hit * 0.052f * R(0.85f, 1.1f), (man - 1) * 0.6f);
                    if (edge > 0 && b >= 2 && !isBare) music.Add(at + Late(0.006f), Skin(R(132f, 150f) * (k % 4 == 1 ? 1.3f : 1f), 0.24f, 1f), edge * 0.085f * R(0.8f, 1.15f), k % 2 == 0 ? 0.65f : -0.65f);
                    if (isFull && edge > 0) music.Add(at + 0.006f + Late(0.005f), Cog(R(0.55f, 0.65f), 1f), 0.22f, -0.3f);
                    if (b >= 4 && !isBare && k % 2 == 0) music.Add(at, Bows(b % 4 == 3 ? 27 : 26, step * 1.8f, k % 4 == 0 ? 1500f : 800f), 0.42f, 0.1f);
                    if (isFull) music.Add(at + Late(0.004f), Bows(50 + (k % 3 == 0 ? 0 : k % 3 == 1 ? 1 : 6) + (b >= 28 ? 1 : 0), step * 1.05f, 3800f), k % 3 == 0 ? 0.3f : 0.17f, 0.5f);
                }
                if (b % 2 == 0 && b >= 2 && !isBare) foreach ((float note, float side) in new[] { (26f, -0.2f), (b % 4 == 0 ? 33f : 32f, 0.3f) }) music.Add(b * bar + beat * 1.5f, Brass(note, bar * 1.2f, 1f), 0.36f, side);
                if (hasHole) music.Add(b * bar + 12f * step, Instruments.Rush(4f * step - 0.03f, 400f, 5000f), 0.8f);
            }
            foreach ((int until, int length, float note) in new[] { (10, 5, 60f), (20, 4, 63f), (28, 4, 66f), (bars, 4, 69f) }) Rise(music, until * bar - 4f * step, length * bar, note, 1.1f);
        });
        return Press(loop, 1.5f);
    }

    static Track DrumsEnd()
    {
        var music = new Track(EndLong);
        for (int man = 0; man < 3; man++) music.Add(man * 0.009f, Skin(46f + man * 4f, 2.2f, 1f), 0.6f, (man - 1) * 0.5f);
        music.Add(0f, Sub(76f, 33f, 2.4f), 0.7f);
        music.Add(0f, Brass(26, 2.6f, 5f), 0.4f);
        foreach ((float at, float loud) in new[] { (0.75f, 0.4f), (1.05f, 0.24f), (1.95f, 0.18f), (3.1f, 0.1f) }) music.Add(at, Skin(52f, 1.2f, 0.5f), loud, 0.2f);
        return Finish(music, 3f, 0.4f);
    }

    // ---- 5. The demon: almost nothing, and then too much ----

    static Track Demon()
    {
        const float beat = 60f / 184f, bar = beat * 4f, length = 40 * bar;
        // Two tones that are too low and rub, and breath in and out. Whole turns in one loop.
        Track loop = Blow(length, ear =>
        {
            Filter chest = new Filter(), throat = new Filter();
            float Hum(float tone, float at) => Mathf.Sin(Circle * (at * Mathf.Round(tone * length) / length % 1f + ear * 0.2f));
            return (at, noise) =>
            {
                float breath = 0.5f - 0.5f * Mathf.Cos(Circle * at / (bar * 2f));
                chest.Pass(noise, 210f + 260f * breath, 3.5f);
                throat.Pass(noise, 900f + 500f * breath, 5f);
                return (Hum(36.7f, at) + 0.7f * Hum(38.9f, at) + 0.4f * Hum(77.8f, at)) * 0.09f + (chest.Band * 0.24f + throat.Band * 0.04f) * breath * (0.5f + 0.5f * Drift(at / length, 2f + ear));
            };
        });
        Happen(loop, 2.8f, 0.9f, 0.3f, music =>
        {
            Strike(music, 0f, 24f, 1.1f);
            for (int n = 0; n < 160; n++)
            {
                float[] pulse = Empty(0.4f);
                Glide(pulse, 0f, 88f, 43f, 0.05f, 13f, 1f);
                Burst(pulse, 0f, 230f, 1.2f, 60f, 0.5f);
                music.Add(n * beat, pulse, n % 4 == 0 ? 0.62f : n % 4 == 3 ? 0.5f : 0.38f);
            }
            // Bars in which it breaks loose, and how high.
            foreach ((int from, int count, float note) in new[] { (0, 3, 86f), (8, 2, 88f), (13, 1, 91f), (16, 4, 85f), (24, 1, 92f), (26, 1, 90f), (28, 8, 87f), (38, 1, 94f) })
            {
                float at = from * bar, lasts = count * bar;
                music.Add(at, Screech(note, lasts, 0.012f, 3f), 0.42f, -0.5f);
                music.Add(at + 0.02f, Screech(note - 6f, lasts, 0.02f, -4f), 0.36f, 0.55f);
                music.Add(at, Brass(25f, Mathf.Max(1.6f, lasts), 3f), 0.5f);
                music.Add(at, Skin(44f, 1.5f, 1f), 0.9f);
                music.Add(at, Sub(90f, 31f, 1.4f), 0.6f);
                // Stabs, where you do not expect them.
                for (int k = 1; k < count * 8; k++)
                {
                    if (R(0f, 1f) < 0.42f) continue;
                    float when = at + k * beat * 0.5f + Late(0.004f);
                    music.Add(when, Screech(note + R(-7f, 5f), R(0.09f, 0.2f), 0.004f, R(-3f, 5f)), R(0.3f, 0.55f), R(-0.8f, 0.8f));
                    music.Add(when, Bows(25 + (k % 3 == 0 ? 6 : 0), 0.22f, 3400f), 0.6f, 0.1f);
                    if (k % 2 == 1) music.Add(when, Skin(R(58f, 84f), 0.5f, 1f), 0.55f, R(-0.5f, 0.5f));
                }
            }
            // Between the fits something scratches along the wall beside you.
            foreach ((int b, float side) in new[] { (5, 0.9f), (11, -0.9f), (14, 0.8f), (21, -0.8f), (25, 0.9f), (37, -0.9f) }) music.Add(b * bar, Screech(79f + b % 5, bar * 1.6f, bar, 9f), 0.13f, side);
            foreach ((int until, float bars) in new[] { (8, 2f), (16, 2f), (28, 3f), (40, 1.6f) }) Rise(music, until * bar, bars * bar, 72f, 0.8f);
            foreach (int b in new[] { 3, 20, 36 }) music.Add(b * bar, Instruments.Choir(37f, bar * 4f, bar, bar * 1.5f, 0.05f), 0.5f, 0.2f);
        });
        return Press(loop, 1.6f);
    }

    static Track DemonEnd()
    {
        var music = new Track(EndLong);
        music.Add(0f, Screech(88f, 2.6f, 0.01f, -30f), 0.4f, -0.4f);
        music.Add(0f, Screech(83f, 2.9f, 0.02f, -26f), 0.35f, 0.5f);
        music.Add(0f, Sub(84f, 30f, 2.6f), 0.8f);
        music.Add(0f, Brass(25f, 3f, 9f), 0.45f);
        float[] breath = Empty(3f);
        Hiss(breath, 0f, 3f, t => (Mathf.Lerp(700f, 240f, t), 3f, Hump(Mathf.Sqrt(t)) * 0.8f));
        music.Add(1.3f, breath, 0.5f, 0.3f);
        return Finish(music, 3.2f, 0.4f);
    }
}
