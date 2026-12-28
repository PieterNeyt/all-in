using UnityEngine;
using static ChaseSound;
using static SoundKit;

// The music of a trip (TripMusic): a piece for every TripKind in four layers of 28.8 seconds that lie on top of one another, one for every act and one for the finale.
public static class TripTunes
{
    const float Loud = -24f;

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Layer("Trip green strings", Loud, GreenStrings);
        batch.Layer("Trip green drips", Loud, GreenDrips);
        batch.Layer("Trip green song", Loud, GreenSong);
        batch.Layer("Trip green choir", Loud, GreenChoir);
        batch.Layer("Trip blue box", Loud, BlueBox);
        batch.Layer("Trip blue celesta", Loud, BlueCelesta);
        batch.Layer("Trip blue glass", Loud, BlueGlass);
        batch.Layer("Trip blue choir", Loud, BlueChoir);
        batch.Layer("Trip red organ", Loud, RedOrgan);
        batch.Layer("Trip red tune", Loud, RedTune);
        batch.Layer("Trip red limp", Loud, RedLimp);
        batch.Layer("Trip red crowd", Loud, RedCrowd);
        return batch.Report;
    }

    static Track Loop(float echo, float dry, float wet, System.Action<Track> things)
    {
        var loop = new Track(TripTune.Loop);
        Happen(loop, echo, dry, wet, things);
        return loop;
    }

    // ---- Green, your own flesh: slow and wet, strings a quarter of a tone off, in the time of the heart that TripSounds plays

    const float Pulse = TripTune.GreenBeat;
    // Two bars of four each.
    static readonly float[][] Flesh = { new[] { 38f, 45.4f, 50f, 53.3f }, new[] { 37f, 44.3f, 49.5f, 52f }, new[] { 34f, 46.4f, 50f, 53f }, new[] { 33f, 45f, 49.6f, 52.4f } };

    static Track GreenStrings() => Loop(3.2f, 0.8f, 0.35f, music =>
    {
        for (int c = 0; c < 4; c++)
        {
            float at = c * 8 * Pulse;
            // Every one of them sags away from where it began.
            for (int k = 0; k < 4; k++) music.Add(at, Instruments.Strings(Flesh[c][k], 8f * Pulse + 2.4f, 2.2f, 2.4f, k == 0 ? 500f : 1100f, 0f, k == 0 ? 0f : -0.35f * k), k == 0 ? 0.34f : 0.2f, (k - 1.5f) * 0.5f);
            for (int n = 0; n < 8; n++) music.Add(at + n * Pulse, Bows(Flesh[c][0], n % 4 == 0 ? 0.8f : 0.5f, 380f), n % 4 == 0 ? 0.3f : 0.16f, -0.2f);
        }
    });

    static Track GreenDrips() => Loop(1.8f, 0.75f, 0.35f, music =>
    {
        for (int half = 0; half < 64; half++)
        {
            float at = half * Pulse / 2f;
            float[] chord = Flesh[half / 16];
            int k = half % 16;
            if (k is 0 or 6 or 11) music.Add(at, Instruments.Pluck((int)chord[0] + (k == 6 ? 12 : 0), 1.2f, 0.25f), 0.8f, 0.1f);
            if (k is 1 or 3 or 5 or 9 or 12 or 13) music.Add(at + R(0f, 0.02f), Drop(440f * Mathf.Pow(2f, (chord[1 + k % 3] + 12f - 69f) / 12f)), 0.4f * R(0.8f, 1.2f), k % 2 == 0 ? 0.6f : -0.6f);
            if (k is 7 or 15)
            {
                float[] wet = Empty(0.5f);
                Hiss(wet, 0f, 0.42f, t => (Mathf.Lerp(1500f, 330f, t) * (1f + 0.35f * Mathf.Sin(t * 60f)), 5f, Hump(t)));
                music.Add(at, wet, 0.5f, R(-0.5f, 0.5f));
            }
        }
    });

    static Track GreenSong() => Loop(3.4f, 0.7f, 0.45f, music =>
    {
        // Note and beats: every one is pulled to the next, and gets there too late.
        (float note, int beats)[] song = { (62f, 3), (61.4f, 1), (65f, 2), (64.4f, 2), (57f, 4), (58.5f, 2), (56.6f, 2), (62f, 2), (65f, 1), (68.4f, 3), (67f, 2), (64.6f, 3), (61f, 1), (57.4f, 4) };
        int at = 0;
        for (int i = 0; i < song.Length; i++)
        {
            (float note, int beats) = song[i];
            float length = beats * Pulse + 0.35f, slide = (song[(i + 1) % song.Length].note - note) * 0.3f;
            music.Add(at * Pulse, Instruments.Strings(note, length, 0.25f, 0.35f, 1900f, 0.12f, slide), 0.34f, -0.15f);
            music.Add(at * Pulse + 0.05f, Instruments.Strings(note + 0.45f, length, 0.4f, 0.35f, 1500f, 0.12f, slide * 0.7f), 0.24f, 0.4f);
            at += beats;
        }
    });

    static Track GreenChoir() => Loop(4f, 0.7f, 0.5f, music =>
    {
        for (int bar = 0; bar < 8; bar++)
        {
            float at = bar * 4 * Pulse;
            float[] chord = Flesh[bar / 2];
            for (int k = 1; k < 4; k++) music.Add(at, Instruments.Choir(chord[k] + 12f, 4f * Pulse + 0.8f, 0.5f, 0.8f, 0.35f + 0.08f * bar), 0.34f, (k - 2) * 0.6f);
            music.Add(at, Skin(44f, 1.8f, 0.7f), 0.7f);
            music.Add(at + 2.5f * Pulse, Skin(50f, 1.1f, 0.5f), 0.4f, -0.3f);
            if (bar % 2 == 0) music.Add(at, Brass(chord[0] - 12f, 7f * Pulse, 1.5f), 0.4f, 0.2f);
            if (bar >= 4) music.Add(at, Screech(74f + bar, 4f * Pulse, 2f, 1f), 0.05f * (bar - 3), 0.5f);
        }
    });

    // ---- Blue, a castle of paper and toys: a music box in three, and glass around it. TripMusic lets it sink

    const float Toy = 0.6f;
    // Two bars of three each. The fifth is the one that is wrong.
    static readonly int[][] Paper = { new[] { 38, 57, 61, 66 }, new[] { 35, 57, 62, 66 }, new[] { 31, 59, 62, 66 }, new[] { 33, 57, 61, 64 }, new[] { 38, 57, 61, 66 }, new[] { 39, 58, 62, 67 }, new[] { 31, 59, 62, 66 }, new[] { 33, 57, 61, 67 } };
    static readonly int[] Box = { 74, 78, 81, 83, 0, 81, 78, 0, 74, 71, 73, 74, 71, 74, 79, 78, 0, 79, 81, 79, 76, 73, 0, 0, 74, 78, 81, 83, 86, 0, 82, 0, 79, 75, 0, 74, 71, 74, 79, 78, 76, 0, 73, 76, 0, 74, 0, 0 };

    // A small steel plate under a felt hammer.
    static float[] Plate(float note)
    {
        float tone = 440f * Mathf.Pow(2f, (note - 69f) / 12f);
        float[] sound = Empty(1.5f);
        Ring(sound, 0f, tone, 3.2f, 0.7f);
        Ring(sound, 0f, tone * 4.01f, 9f, 0.18f);
        Burst(sound, 0f, tone * 2f, 2f, 160f, 0.12f);
        for (int i = 0; i < 96; i++) sound[i] *= i / 96f;
        return sound;
    }

    static Track BlueBox() => Loop(3.6f, 0.6f, 0.5f, music =>
    {
        for (int i = 0; i < Box.Length; i++) if (Box[i] > 0) music.Add(i * Toy + R(0f, 0.012f), Instruments.Tooth(Box[i], 1f + 0.006f * Mathf.Sin(Box[i] * 2.7f)), 0.34f * R(0.85f, 1.1f), 0.25f);
        for (int c = 0; c < 8; c++) for (int k = 0; k < 4; k++) music.Add(c * 6 * Toy, Instruments.Strings(Paper[c][k] + (k == 0 ? 12 : 0), 6f * Toy + 1.8f, 1.6f, 1.8f, 620f), 0.12f, (k - 1.5f) * 0.4f);
    });

    static Track BlueCelesta() => Loop(3f, 0.65f, 0.45f, music =>
    {
        int[] up = { 1, 2, 3, 1, 3, 2 };
        for (int i = 0; i < 96; i++)
        {
            int[] chord = Paper[i / 12];
            music.Add(i * Toy / 2f + R(0f, 0.01f), Plate(chord[up[i % 6]] + (i % 12 >= 6 ? 24 : 12)), (i % 6 == 0 ? 0.42f : 0.28f) * R(0.85f, 1.1f), Mathf.Sin(i * 0.52f) * 0.7f);
        }
    });

    static Track BlueGlass() => Loop(4f, 0.6f, 0.5f, music =>
    {
        for (int c = 0; c < 8; c++)
        {
            float at = c * 6 * Toy;
            for (int bar = 0; bar < 2; bar++)
            {
                music.Add(at + bar * 3 * Toy, Instruments.Pluck(Paper[c][0] + 12, 1.6f, 0.3f), 0.5f);
                // Paper that is folded on the other two beats.
                for (int k = 1; k < 3; k++)
                {
                    float[] fold = Empty(0.25f);
                    Burst(fold, 0f, 1700f, 1.4f, 34f, 0.5f);
                    Burst(fold, 0.05f, 3300f, 2f, 60f, 0.4f);
                    music.Add(at + (bar * 3 + k) * Toy, fold, k == 1 ? 0.3f : 0.2f, k == 1 ? -0.6f : 0.6f);
                }
            }
            // Wet fingers on the rims, a third below the box.
            music.Add(at, Instruments.Strings(Paper[c][3] + 12, 3.4f * Toy, 0.7f, 0.8f, 2600f, 0.2f), 0.16f, -0.5f);
            music.Add(at + 3 * Toy, Instruments.Strings(Paper[c][2] + 12, 3.6f * Toy, 0.7f, 0.9f, 2600f, 0.2f, -0.3f), 0.16f, 0.5f);
            music.Add(at, Instruments.Choir(Paper[c][1], 6f * Toy + 1f, 1.2f, 1f, 0.1f), 0.24f);
        }
    });

    static Track BlueChoir() => Loop(4f, 0.65f, 0.5f, music =>
    {
        for (int c = 0; c < 8; c++)
        {
            float at = c * 6 * Toy;
            for (int k = 1; k < 4; k++) music.Add(at, Instruments.Choir(Paper[c][k] + 12, 6f * Toy + 0.9f, 0.6f, 0.9f, 0.8f), 0.3f, (k - 2) * 0.6f);
            music.Add(at, Instruments.Strings(Paper[c][0], 6f * Toy + 0.6f, 0.2f, 0.6f, 900f), 0.3f);
            music.Add(at, Skin(58f, 1.6f, 0.4f), 0.45f);
            if (c % 2 == 0) music.Add(at, Instruments.Bell(293.7f, 4f), 0.14f, 0.3f);
            // Everything small falls off the shelves.
            for (int k = 0; k < 12; k++) music.Add(at + (3f + k * 0.25f) * Toy, Plate(98 - k * 2 - c % 2), 0.16f, 0.8f - k * 0.14f);
        }
        for (int i = 0; i < Box.Length; i++) if (Box[i] > 0) music.Add(i * Toy, Instruments.Strings(Box[i] - 12, Toy * 1.5f, 0.08f, 0.3f, 2800f), 0.14f, -0.2f);
    });

    // ---- Red, a party that goes wrong: a barrel organ in three. TripMusic lets it wobble

    const float Step = 0.4f;
    // Two bars of three each: the bass and what comes after it.
    static readonly int[][] Party = { new[] { 43, 55, 58, 62 }, new[] { 43, 55, 58, 62 }, new[] { 38, 54, 57, 60 }, new[] { 38, 54, 57, 60 }, new[] { 43, 55, 58, 62 }, new[] { 36, 55, 60, 63 }, new[] { 38, 54, 57, 60 }, new[] { 43, 55, 58, 62 }, new[] { 39, 55, 58, 63 }, new[] { 36, 55, 60, 63 }, new[] { 38, 54, 57, 60 }, new[] { 43, 55, 58, 62 } };
    static readonly int[] Crank =
    {
        79, 0, 74,   70, 74, 79,   82, 81, 79,   74, 0, 0,    78, 0, 74,   72, 74, 78,   81, 79, 78,   74, 0, 0,
        79, 0, 74,   70, 74, 79,   84, 82, 80,   79, 0, 75,   78, 81, 84,   83, 81, 78,   79, 0, 74,   67, 0, 0,
        75, 79, 82,   87, 0, 82,   84, 83, 84,   79, 0, 75,   74, 78, 81,   84, 80, 78,   79, 74, 70,   67, 0, 0
    };

    static Track RedOrgan() => Loop(1.4f, 0.9f, 0.2f, music =>
    {
        for (int bar = 0; bar < 24; bar++)
        {
            int[] chord = Party[bar / 2];
            float at = bar * 3 * Step;
            music.Add(at, Pipes(chord[0] - (bar % 2 == 0 ? 0 : 5), Step * 0.95f, 0.8f), 0.55f, -0.2f);
            for (int beat = 1; beat < 3; beat++) for (int k = 1; k < 4; k++) music.Add(at + beat * Step, Pipes(chord[k], Step * 0.5f, 0.5f), 0.22f, k * 0.25f - 0.3f);
        }
    });

    static Track RedTune() => Loop(1.6f, 0.85f, 0.25f, music =>
    {
        for (int i = 0; i < Crank.Length; i++)
        {
            if (Crank[i] == 0) continue;
            float length = i + 1 < Crank.Length && Crank[i + 1] == 0 ? Step * 1.8f : Step * 0.9f;
            music.Add(i * Step, Pipes(Crank[i], length, 0.35f), 0.36f, 0.3f);
            // One pipe is bent.
            if (Crank[i] is 78 or 84) music.Add(i * Step, Pipes(Crank[i] + 0.55f, length, 0.2f), 0.2f, 0.5f);
            if (i % 3 == 0) music.Add(i * Step, Instruments.Bell(1174.7f, 0.9f), 0.07f, -0.5f);
        }
    });

    // Somebody dances along who had too much: later on every beat, and half a tone too high.
    static Track RedLimp() => Loop(1.8f, 0.85f, 0.28f, music =>
    {
        for (int bar = 0; bar < 24; bar++)
        {
            int[] chord = Party[bar / 2];
            float at = bar * 3 * Step, drunk = bar % 8 / 7f;
            music.Add(at + 0.03f * drunk, Brass(chord[0] - 12, Step * 2.2f, 2.5f * drunk), 0.6f, -0.3f);
            music.Add(at, Skin(56f, 0.6f, 0.9f), 0.6f);
            music.Add(at + Step * (1f + 0.22f * drunk), Skin(R(150f, 170f), 0.22f, 0.8f), 0.3f, 0.4f);
            music.Add(at + Step * (2f + 0.34f * drunk), Skin(R(130f, 150f), 0.22f, 0.8f), 0.36f, 0.5f);
            for (int k = 0; k < 3; k++) if (Crank[bar * 3 + k] > 0) music.Add(at + (k + 0.12f + 0.2f * drunk) * Step, Pipes(Crank[bar * 3 + k] - 12 + drunk, Step * 0.8f, 1f), 0.16f, -0.6f);
        }
    });

    static Track RedCrowd() => Loop(2f, 0.8f, 0.3f, music =>
    {
        for (int bar = 0; bar < 24; bar++)
        {
            int[] chord = Party[bar / 2];
            float at = bar * 3 * Step;
            for (int k = 1; k < 4; k++)
            {
                music.Add(at, Pipes(chord[k] + 12.5f, 3f * Step, 1f), 0.14f, k * 0.5f - 1f);
                music.Add(at, Instruments.Choir(chord[k] + 12 + bar % 8 * 0.12f, 3f * Step + 0.3f, 0.1f, 0.3f, 1f), 0.34f, 1f - k * 0.5f);
            }
            for (int beat = 0; beat < 3; beat++) music.Add(at + beat * Step, Skin(48f, 0.7f, 1f), beat == 0 ? 0.8f : 0.45f);
            // Four against the three, down and down.
            for (int k = 0; k < 4; k++) music.Add(at + k * 0.75f * Step, Pipes(91 - k - bar % 4 * 4, Step * 0.5f, 0.6f), 0.13f, 0.7f);
            if (bar % 8 == 6) music.Add(at, Screech(80f, 6f * Step, 5f * Step, 3f), 0.3f);
        }
    });
}
