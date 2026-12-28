using UnityEngine;
using static ChaseSound;
using static SoundKit;

// The music of the last day (LastDayTune): one long piece in D that goes from a clock to everything at once.
public static class LastDayTunes
{
    const float Road = 40000f / 48000f, Broken = 25600f / 48000f, Chase = 22500f / 48000f;

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Layer("Last road clock", -31f, RoadClock);
        batch.Layer("Last road pulse", -30f, RoadPulse);
        batch.Layer("Last road strings", -30f, RoadStrings);
        batch.Layer("Last road iron", -30f, RoadIron);
        batch.Layer("Last road voices", -30f, RoadVoices);
        batch.Layer("Last tone", -29f, HighTone);
        batch.Short("Last break", 0.7f, Break);
        batch.Layer("Last broken drums", -22f, BrokenDrums);
        batch.Layer("Last broken brass", -22f, BrokenBrass);
        batch.Layer("Last chase drums", -22f, ChaseDrums);
        batch.Layer("Last chase bass", -22f, ChaseBass);
        batch.Layer("Last chase strings", -22f, ChaseStrings);
        batch.Layer("Last chase brass", -22f, ChaseBrass);
        batch.Layer("Last chase choir", -22f, ChaseChoir);
        return batch.Report;
    }

    static Track Loop(float seconds, float echo, float dry, float wet, System.Action<Track> things)
    {
        var loop = new Track(seconds);
        Happen(loop, echo, dry, wet, things);
        return loop;
    }

    // ---- The road: eight bars of four, 72 to the minute

    const int RoadBars = 8;
    // The root of every bar, a half tone away and back.
    static readonly int[] Under = { 38, 38, 39, 38, 38, 38, 36, 37 };

    static Track OnRoad(float echo, float wet, System.Action<Track> things) => Loop(RoadBars * 4 * Road, echo, 0.8f, wet, things);

    static Track RoadClock() => OnRoad(3f, 0.35f, music =>
    {
        for (int beat = 0; beat < RoadBars * 4; beat++) music.Add(beat * Road, Cog(beat % 2 == 0 ? 0.62f : 0.5f, beat % 4 == 0 ? 0.7f : 0.45f), beat % 4 == 0 ? 0.5f : 0.34f, beat % 2 == 0 ? -0.25f : 0.25f);
        for (int half = 0; half < 2; half++) foreach ((float note, float side) in new[] { (26f, -0.4f), (38f, 0.3f), (38.3f, 0.6f) }) music.Add(half * 16 * Road, Instruments.Strings(note, 16f * Road + 3f, 3f, 3f, 420f), 0.3f, side);
    });

    static Track RoadPulse() => OnRoad(1.6f, 0.2f, music =>
    {
        for (int n = 0; n < RoadBars * 8; n++)
        {
            int k = n % 8;
            float at = n * Road / 2f;
            // The last of every fourth bar is left out: it listens too.
            if (n / 8 % 4 == 3 && k > 4) continue;
            music.Add(at, Bows(Under[n / 8] - (k == 0 ? 12 : 0), Road * 0.42f, 520f), k == 0 ? 0.6f : k % 2 == 0 ? 0.36f : 0.22f, -0.1f);
            if (k is 0 or 4) music.Add(at, Sub(58f, 40f, 0.7f), 0.4f);
        }
    });

    static Track RoadStrings() => OnRoad(4f, 0.45f, music =>
    {
        (int bar, float bars, float note, float slide)[] lines = { (0, 2f, 74f, 0f), (1, 2f, 75f, -0.5f), (3, 2f, 77f, 0f), (4, 2f, 74f, 1f), (5, 2f, 80f, -1f), (7, 1.5f, 73f, 0.5f) };
        foreach ((int bar, float bars, float note, float slide) in lines)
        {
            float length = bars * 4f * Road;
            music.Add(bar * 4 * Road, Instruments.Strings(note, length, length * 0.45f, length * 0.45f, 2200f, 0.3f, slide), 0.3f, bar % 2 == 0 ? -0.5f : 0.5f);
            music.Add(bar * 4 * Road, Instruments.Strings(note - 12f, length, length * 0.4f, length * 0.4f, 1200f, 0.2f, slide), 0.2f, bar % 2 == 0 ? 0.3f : -0.3f);
        }
    });

    static Track RoadIron() => OnRoad(3f, 0.35f, music =>
    {
        for (int bar = 0; bar < RoadBars; bar++)
        {
            float at = bar * 4 * Road;
            music.Add(at, Skin(48f, 1.6f, 0.5f), 0.7f);
            music.Add(at + 2.5f * Road, Skin(60f, 0.9f, 0.4f), 0.4f, 0.3f);
            for (int k = 0; k < 8; k++) if (k is 1 or 3 or 6) music.Add(at + k * Road / 2f, Instruments.Pluck(Under[bar] + (k == 3 ? 13 : 12), 0.8f, 0.4f), 0.4f, 0.4f);
            if (bar % 2 == 1)
            {
                float[] iron = Empty(2f);
                Iron(iron, 0f, 148f, 3f, 0.6f);
                music.Add(at + 3f * Road, iron, 0.3f, -0.6f);
            }
        }
    });

    static Track RoadVoices() => OnRoad(4f, 0.5f, music =>
    {
        for (int half = 0; half < 4; half++)
        {
            float at = half * 8 * Road, length = 8f * Road + 1f;
            foreach ((float higher, float side) in new[] { (12f, -0.6f), (18f, 0f), (25f, 0.6f) }) music.Add(at, Instruments.Choir(Under[half * 2] + higher + half * 0.5f, length, length * 0.5f, length * 0.35f, 0.3f), 0.34f, side);
        }
    });

    // ---- The mirror and the soul: one note, with a little of its neighbour. Whole turns, so it goes round without a seam

    static Track HighTone() => Blow(24f, ear => (at, noise) => (Mathf.Sin(at * Circle * 1174.5f) * (0.75f + 0.25f * Drift(at / 24f, 1f + ear)) + 0.35f * Mathf.Sin(at * Circle * (1176f + ear * 0.25f)) + 0.12f * Mathf.Sin(at * Circle * 2349f)) * 0.2f + noise * 0.0015f);

    // ---- He bursts out: 112.5 to the minute

    static Track Break()
    {
        var music = new Track(5f);
        Strike(music, 0f, 26f, 1f);
        Strike(music, 0.02f, 38f, 0.6f);
        foreach ((float note, float side) in new[] { (38f, -0.5f), (45f, 0.5f), (51f, -0.2f), (56f, 0.3f) }) music.Add(0f, Brass(note, 2.6f, 2f), 0.3f, side);
        for (int k = 0; k < 6; k++) music.Add((2f + k * 0.25f) * Broken, Skin(70f - k * 3f, 0.8f, 1f), 0.3f + 0.08f * k, 0.5f - k * 0.2f);
        return Finish(music, 3f, 0.3f);
    }

    static Track OnBroken(System.Action<Track> things) => Loop(8 * 4 * Broken, 2.4f, 0.9f, 0.22f, things);

    static Track BrokenDrums() => Press(OnBroken(music =>
    {
        for (int bar = 0; bar < 8; bar++)
        {
            float at = bar * 4 * Broken;
            // Every fourth bar only its first blow.
            bool isBare = bar % 4 == 3;
            music.Add(at, Skin(46f, 1.2f, 1f), 0.9f);
            music.Add(at, Bows(26f, 1.2f * Broken, 1500f), 0.6f);
            if (isBare) continue;
            foreach ((float when, float loud) in new[] { (1.5f, 0.5f), (2f, 0.75f), (3.5f, 0.5f) }) music.Add(at + when * Broken, Skin(56f, 0.7f, 0.9f), loud, 0.2f);
            for (int k = 1; k < 8; k++) music.Add(at + k * Broken / 2f, Bows(Under[bar], Broken * 0.4f, k % 3 == 0 ? 2200f : 1100f), k % 3 == 0 ? 0.5f : 0.3f, -0.3f);
        }
    }), 1.1f);

    static Track BrokenBrass() => Press(OnBroken(music =>
    {
        for (int bar = 0; bar < 8; bar++)
        {
            float at = bar * 4 * Broken;
            if (bar % 4 == 3) continue;
            foreach ((float higher, float side) in new[] { (0f, -0.4f), (7f, 0.1f), (13f, 0.5f) }) music.Add(at, Brass(Under[bar] + higher, (bar % 2 == 0 ? 3f : 1.6f) * Broken, 0.5f), 0.4f, side);
            if (bar % 2 == 1) foreach (float higher in new[] { 1f, 14f }) music.Add(at + 2.5f * Broken, Brass(Under[bar] + higher, 1.2f * Broken, 1.5f), 0.4f, 0.2f);
            music.Add(at, Instruments.Choir(Under[bar] + 24f, 4f * Broken, 0.6f, 0.6f, 0.8f), 0.25f);
        }
    }), 1f);

    // ---- The chase: sixteen bars, 128 to the minute, LastDayMusic runs it up to 150

    const int ChaseBars = 16;
    static readonly int[] Flees = { 38, 38, 41, 39, 38, 38, 44, 43 };

    // The eighth and the sixteenth breathe.
    static bool Breathes(int bar) => bar % 8 == 7;
    static Track OnChase(float echo, float wet, System.Action<Track> things) => Press(Loop(ChaseBars * 4 * Chase, echo, 0.92f, wet, things), 1.15f);

    static Track ChaseDrums() => OnChase(1.6f, 0.15f, music =>
    {
        for (int bar = 0; bar < ChaseBars; bar++)
        {
            float at = bar * 4 * Chase;
            // A heart below it that never stops.
            foreach (int beat in new[] { 0, 2 }) music.Add(at + beat * Chase, Thump(), 0.7f);
            music.Add(at, Skin(50f, 1f, 1f), 0.9f);
            if (Breathes(bar))
            {
                for (int k = 0; k < 6; k++) music.Add(at + (2.5f + k * 0.25f) * Chase, Skin(96f - 5f * k, 0.5f, 0.9f), 0.2f + 0.09f * k, 0.6f - k * 0.2f);
                continue;
            }
            foreach ((float when, float tone, float loud) in new[] { (0.75f, 66f, 0.4f), (1f, 92f, 0.55f), (1.5f, 58f, 0.6f), (2.25f, 66f, 0.45f), (3f, 92f, 0.65f), (3.5f, bar % 2 == 0 ? 58f : 74f, 0.5f) }) music.Add(at + when * Chase, Skin(tone * R(0.97f, 1.03f), 0.6f, 0.9f), loud, (tone - 70f) * 0.012f);
            for (int k = 0; k < 16; k++) music.Add(at + k * Chase / 4f, Cog(k % 4 == 2 ? 1.2f : 0.9f, 0.6f), k % 4 == 2 ? 0.2f : 0.1f, 0.5f);
        }
    });

    static Track ChaseBass() => OnChase(1.4f, 0.14f, music =>
    {
        int[] run = { 0, 0, 1, 0, 0, 3, 0, 1, 0, 0, 6, 0, 5, 3, 1, 0 };
        for (int bar = 0; bar < ChaseBars; bar++)
        {
            int root = Flees[bar % 8];
            for (int k = 0; k < 16; k++)
            {
                bool isAccent = k is 0 or 3 or 6 or 10 or 13;
                if (Breathes(bar) && k > 3) break;
                float at = (bar * 4 + k / 4f) * Chase + R(0f, 0.006f);
                music.Add(at, Bows(root + run[k], Chase / 4f * (isAccent ? 1.7f : 1.1f), isAccent ? 2600f : 1300f), isAccent ? 0.6f : 0.34f, -0.3f);
                if (isAccent) music.Add(at, Bows(root - 12, Chase / 2f, 1100f), 0.5f, 0.2f);
            }
        }
    });

    static Track ChaseStrings() => OnChase(2f, 0.2f, music =>
    {
        for (int bar = 0; bar < ChaseBars; bar++)
        {
            int root = Flees[bar % 8] + 24;
            float at = bar * 4 * Chase;
            if (Breathes(bar))
            {
                foreach (float higher in new[] { 12f, 13f }) music.Add(at, Instruments.Strings(root + higher, 4f * Chase, 1.5f, 0.05f, 2600f, 0.6f, 3f), 0.25f, higher - 12.5f);
                continue;
            }
            for (int k = 0; k < 16; k++) music.Add(at + k * Chase / 4f, Bows(root + (k % 4 == 0 ? 12 : k % 4 == 2 ? 7 : k % 8 < 4 ? 1 : 3), Chase / 4f, k % 4 == 0 ? 4200f : 2600f), k % 4 == 0 ? 0.5f : 0.3f, k % 2 == 0 ? -0.5f : 0.5f);
        }
    });

    static Track ChaseBrass() => OnChase(2.2f, 0.22f, music =>
    {
        // Two bars and two bars: it calls, and it is answered lower.
        (float at, float beats, int note)[] call = { (0f, 1.4f, 50), (1.5f, 0.45f, 51), (2f, 1.8f, 56), (4f, 1.4f, 55), (5.5f, 0.45f, 51), (6f, 1.8f, 50) };
        for (int pair = 0; pair < ChaseBars / 2; pair++)
        {
            float from = pair * 8 * Chase;
            int lower = pair % 2 * -5;
            foreach ((float at, float beats, int note) in call)
            {
                if (Breathes(pair * 2 + (int)(at / 4f))) continue;
                foreach ((int other, float side) in new[] { (0, -0.4f), (-12, 0.3f), (-6, 0.5f) }) music.Add(from + at * Chase, Brass(note + lower + other, beats * Chase, 0.4f), other == 0 ? 0.45f : 0.28f, side);
            }
        }
    });

    static Track ChaseChoir() => OnChase(3f, 0.3f, music =>
    {
        for (int bar = 0; bar < ChaseBars; bar++)
        {
            int root = Flees[bar % 8] + 24;
            float at = bar * 4 * Chase;
            for (int half = 0; half < 2; half++) foreach ((int higher, float side) in new[] { (0, -0.6f), (6, 0f), (12, 0.6f) }) music.Add(at + half * 2 * Chase, Instruments.Choir(root + higher + half, 2f * Chase + 0.15f, 0.04f, 0.2f, 1f), 0.4f, side);
            music.Add(at, Instruments.Bell(220f, 2f), 0.25f, 0.3f);
            if (bar % 4 == 2) music.Add(at, Screech(86f, 6f * Chase, 3f * Chase, 3f), 0.2f, -0.4f);
        }
    });
}
