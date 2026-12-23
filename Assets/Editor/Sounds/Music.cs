using System.Linq;
using UnityEngine;
using static SoundKit;

// The music. One tune, wound up in the menu and never gone: D, F, A, and then half a tone too high, as if somebody makes a mistake.
// Four layers of the same 48 seconds, 16 bars of three seconds, lie on top of one another; Mixer opens and shuts them.
public static class Music
{
    const float Length = 48f, Bar = 3f, Slot = 0.5f;

    // Half seconds, six in a bar. The last bar is empty: then you only hear the clock.
    static readonly int[] Tune =
    {
        74, 0, 77, 0, 81, 0,   80, 0, 81, 0, 0, 0,   77, 0, 74, 0, 70, 0,   72, 0, 74, 0, 0, 0,
        70, 0, 74, 0, 79, 0,   78, 0, 79, 0, 0, 82,  81, 0, 79, 0, 76, 0,   73, 0, 0, 0, 0, 0,
        74, 0, 77, 0, 81, 0,   80, 0, 86, 0, 0, 0,   79, 0, 75, 0, 82, 0,   81, 0, 79, 0, 0, 0,
        70, 0, 74, 0, 79, 0,   77, 0, 0, 76, 0, 0,   73, 0, 0, 0, 76, 0,    0, 0, 0, 0, 0, 0
    };
    // The same tune the way it was meant: in major, and without the mistake.
    static readonly int[] Sweet =
    {
        74, 0, 78, 0, 81, 0,   83, 0, 81, 0, 0, 0,   78, 0, 74, 0, 71, 0,   73, 0, 74, 0, 0, 0,
        71, 0, 74, 0, 79, 0,   78, 0, 79, 0, 0, 83,  81, 0, 79, 0, 76, 0,   73, 0, 0, 0, 0, 0,
        74, 0, 78, 0, 81, 0,   83, 0, 86, 0, 0, 0,   79, 0, 74, 0, 83, 0,   81, 0, 79, 0, 0, 0,
        71, 0, 74, 0, 79, 0,   78, 0, 0, 76, 0, 0,   73, 0, 0, 0, 76, 0,    74, 0, 0, 0, 0, 0
    };
    // Two bars each.
    static readonly int[][] Chords = { new[] { 38, 45, 53 }, new[] { 34, 46, 53 }, new[] { 31, 43, 58 }, new[] { 33, 45, 49 }, new[] { 38, 45, 53 }, new[] { 39, 46, 55 }, new[] { 31, 43, 58 }, new[] { 33, 45, 52 } };
    static readonly int[][] SweetChords = { new[] { 38, 45, 54 }, new[] { 35, 47, 54 }, new[] { 31, 43, 59 }, new[] { 33, 45, 49 }, new[] { 38, 45, 54 }, new[] { 31, 43, 59 }, new[] { 31, 43, 59 }, new[] { 33, 45, 52 } };

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        const AudioClipLoadType Together = AudioClipLoadType.CompressedInMemory; // Streams do not start at the same moment.
        batch.Air("Menu music", 0.03f, Menu);
        batch.Air("Music calm", 0.026f, Calm, Together);
        batch.Air("Music curious", 0.024f, Curious, Together);
        batch.Air("Music afraid", 0.04f, Afraid, Together);
        batch.Air("Music hunted", 0.062f, Hunted, Together);
        batch.Air("Music host", 0.04f, Waltz);
        batch.Air("Music safe", 0.032f, Safe);
        batch.Short("Music won", 0.36f, Won);
        batch.Short("Music lost", 0.34f, Lost);
        batch.Short("Music caught", 0.5f, Caught);
        batch.Short("He runs", 0.42f, HeRuns);
        return batch.Report;
    }

    // ---- Players that are not in Instruments ----

    // Something like a clarinet: a hollow pipe has only the odd tones.
    static float[] Reed(int note, float length)
    {
        float[] sound = Empty(length);
        float tone = 440f * Mathf.Pow(2f, (note - 69f) / 12f), turn = 0f;
        var breath = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate, loud = Mathf.SmoothStep(0f, 1f, t / 0.05f) * Mathf.SmoothStep(0f, 1f, (length - t) / 0.12f);
            turn = (turn + tone * (1f + 0.004f * Mathf.Clamp01(t * 3f) * Mathf.Sin(t * 31f)) / Rate) % 1f;
            breath.Pass(R(-1f, 1f), tone * 3f, 2f);
            sound[i] = (Mathf.Sin(Circle * turn) + 0.42f * Mathf.Sin(Circle * 3f * turn) + 0.2f * Mathf.Sin(Circle * 5f * turn) * loud + 0.08f * Mathf.Sin(Circle * 7f * turn) * loud + breath.Band * 0.02f) * loud * 0.6f;
        }
        return sound;
    }

    static float[] Tick(float pitch)
    {
        float[] sound = Empty(0.4f);
        Burst(sound, 0f, 2100f * pitch, 3f, 300f, 0.5f);
        foreach ((float tone, float fall, float size) in new[] { (128f, 24f, 0.4f), (247f, 32f, 0.35f), (438f, 46f, 0.3f), (905f, 75f, 0.18f) }) Ring(sound, 0f, tone * pitch, fall, size);
        return sound;
    }

    public static void Heart(float[] sound, float at, float size)
    {
        foreach ((float later, float tone, float loud) in new[] { (0f, 52f, 1f), (0.24f, 63f, 0.65f) })
        {
            Glide(sound, at + later, tone * 1.5f, tone, 0.05f, 17f, loud * size);
            Burst(sound, at + later, 110f, 1f, 40f, 0.5f * loud * size);
        }
    }

    static void Bed(Track music, int[][] chords, float each, float bright, float loud)
    {
        for (int c = 0; c < chords.Length; c++)
            for (int k = 0; k < chords[c].Length; k++) music.Add(c * each, Instruments.Strings(chords[c][k], each + 2.5f, 2.5f, 2.5f, bright), k == 0 ? loud : loud * 0.6f, (k - 1) * 0.5f);
    }

    // A bent tooth is always the same tooth. Slack is how far the spring has run down at the end.
    static void Box(Track music, int[] tune, float bend, float slack, float loud)
    {
        for (int i = 0; i < tune.Length; i++)
        {
            if (tune[i] == 0) continue;
            float gone = i / (float)tune.Length;
            music.Add(i * Slot + 0.02f + slack * gone * gone * R(0.05f, 0.2f), Instruments.Tooth(tune[i], (1f + bend * Mathf.Sin(tune[i] * 2.7f)) * (1f - 0.012f * slack * gone)), loud * R(0.85f, 1.15f), 0.3f);
        }
    }

    // ---- The menu ----

    // Somebody wound up a music box in the hall, and nobody is there.
    static Track Menu()
    {
        Track loop = Blow(Length, ear =>
        {
            var chest = new Filter();
            return (at, noise) =>
            {
                float gust = Drift(at / Length, 1.4f + ear * 0.6f);
                chest.Pass(noise, 110f + 120f * gust, 0.8f);
                return chest.Low * (0.05f + 0.09f * gust);
            };
        });
        Happen(loop, 3.5f, 0.8f, 0.35f, music => Bed(music, Chords, 6f, 480f, 0.16f));
        Happen(loop, 4f, 0.5f, 0.55f, music => Box(music, Tune, 0.018f, 1f, 0.155f));
        Happen(loop, 2.5f, 0.6f, 0.4f, music =>
        {
            for (int n = 0; n < (int)Length; n++) music.Add(n, Tick(n % 2 == 0 ? 1f : 0.84f), 0.075f, -0.35f);
        });
        return loop;
    }

    // ---- Four layers ----

    static Track Calm()
    {
        var loop = new Track(Length);
        Happen(loop, 3.5f, 0.8f, 0.4f, music => Bed(music, Chords, 6f, 420f, 0.15f));
        Happen(loop, 4f, 0.45f, 0.55f, music => Box(music, Tune, 0.008f, 0.3f, 0.13f));
        return loop;
    }

    // A harp that looks around the corner, and a clarinet that says everything after the music box, one bar later.
    static Track Curious()
    {
        var loop = new Track(Length);
        Happen(loop, 2.2f, 0.7f, 0.35f, music =>
        {
            for (int bar = 0; bar < 16; bar++)
            {
                int[] chord = Chords[bar / 2];
                int[] steps = { chord[0] + 12, chord[1] + 12, chord[2] + 12, chord[1] + 24, chord[2] + 12, chord[1] + 12 };
                // Every second bar it stops halfway, to listen.
                for (int k = 0; k < (bar % 2 == 0 ? 6 : 4); k++) music.Add(bar * Bar + k * Slot + R(0f, 0.015f), Instruments.Pluck(steps[k], 1.1f, 0.4f), k == 0 ? 0.2f : 0.13f, -0.4f);
                if (bar % 2 == 0) continue;
                for (int k = 0; k < 6; k++)
                {
                    int note = Tune[(bar - 1) * 6 + k];
                    if (note != 0) music.Add(bar * Bar + k * Slot + 0.03f, Reed(note - 12, k == 4 ? 0.9f : 0.34f), 0.1f, 0.35f);
                }
            }
        });
        return loop;
    }

    // Two tones that rub against each other below, a heart, and strings that stand too close.
    static Track Afraid()
    {
        Track loop = Blow(Length, ear =>
        {
            Filter hollow = new Filter();
            return (at, noise) =>
            {
                float gust = Drift(at / Length, 3.1f + ear);
                hollow.Pass(noise, 150f + 90f * gust, 7f);
                // Whole turns in one loop.
                float deep = Mathf.Sin(Circle * (at * 36.75f % 1f)) + 0.8f * Mathf.Sin(Circle * (at * 37.125f % 1f + ear * 0.15f)) + 0.5f * Mathf.Sin(Circle * (at * 73.5f % 1f)) + 0.35f * Mathf.Sin(Circle * (at * 77.75f % 1f)) * gust;
                return deep * 0.05f + hollow.Band * 0.035f * gust;
            };
        });
        Happen(loop, 1f, 0.9f, 0.1f, music =>
        {
            for (int n = 0; n < (int)Length; n++)
            {
                float[] beat = Empty(0.8f);
                Heart(beat, 0f, 1f);
                music.Add(n, beat, n % 4 == 3 ? 0.16f : 0.21f);
            }
        });
        Happen(loop, 4.5f, 0.5f, 0.6f, music =>
        {
            foreach ((float at, int low, int high) in new[] { (1f, 69, 70), (13f, 67, 68), (25f, 69, 70), (31.5f, 75, 76), (41f, 68, 69) })
            {
                music.Add(at, Instruments.Strings(low, 6.5f, 3.6f, 1.6f, 1500f, 0.35f), 0.05f, -0.6f);
                music.Add(at + 0.3f, Instruments.Strings(high, 6.2f, 3.4f, 1.6f, 1500f, 0.35f, -0.3f), 0.045f, 0.6f);
            }
            // The mistake of the tune, far away, like a finger on a glass.
            foreach (float at in new[] { 9f, 33f })
            {
                music.Add(at, Instruments.Strings(92, 1.6f, 0.5f, 0.9f, 3500f), 0.035f, 0.5f);
                music.Add(at + 1f, Instruments.Strings(93, 2.4f, 0.4f, 1.7f, 3500f), 0.035f, 0.5f);
            }
        });
        return loop;
    }

    // Drums, strings that chop, and the clock that has become the rhythm. The horns play the tune from the cellar.
    static Track Hunted()
    {
        const float step = Bar / 12f;
        var loop = new Track(Length);
        Happen(loop, 1.8f, 0.85f, 0.22f, music =>
        {
            for (int bar = 0; bar < 16; bar++)
            {
                int[] chord = Chords[bar / 2];
                for (int k = 0; k < 12; k++)
                {
                    float at = bar * Bar + k * step;
                    // Three, three, two, two, two: never quite the bar you expect.
                    bool isAccent = k == 0 || k == 3 || k == 6 || k == 8 || k == 10;
                    if (isAccent) music.Add(at, Instruments.Drum(k == 0 ? 33 : k == 6 ? 36 : 40, 0.7f), k == 0 ? 0.42f : 0.27f, k % 4 * 0.12f - 0.18f);
                    if (bar % 4 == 3 && k > 7) music.Add(at + step * 0.5f, Instruments.Drum(43, 0.4f), 0.16f, 0.2f);
                    int note = isAccent ? chord[0] + 12 : k % 2 == 0 ? chord[1] + 1 : chord[1];
                    foreach (int higher in new[] { 0, 12 }) music.Add(at, Instruments.Strings(note + higher, 0.19f, 0.012f, 0.08f, isAccent ? 2600f : 1500f), isAccent ? 0.2f : 0.11f, higher == 0 ? -0.35f : 0.35f);
                    if (k % 2 == 0) music.Add(at, Tick(k % 4 == 0 ? 1f : 0.84f), 0.17f, -0.5f);
                }
                for (int k = 0; k < 6; k++)
                {
                    int note = Tune[bar * 6 + k];
                    if (note != 0) music.Add(bar * Bar + k * Slot, Instruments.Horn(note - 24, 0.85f, 1300f), 0.15f, 0.15f);
                }
            }
        });
        return loop;
    }

    // ---- Whole pieces ----

    // For the host: a waltz with one leg shorter than the other. He plays the sweet tune, and always the same wrong note.
    static Track Waltz()
    {
        const float beat = 0.4f, bar = 3f * beat;
        var loop = new Track(32f * bar);
        Happen(loop, 1.6f, 0.75f, 0.35f, music =>
        {
            for (int b = 0; b < 32; b++)
            {
                int[] chord = SweetChords[b % 16 / 2];
                float at = b * bar;
                music.Add(at, Instruments.Horn(chord[0] + 12, 0.3f, 700f), 0.24f, -0.3f);
                // The second beat comes too late, every time.
                foreach ((float when, float loud) in new[] { (beat + 0.07f, 0.05f), (2f * beat, 0.065f) })
                    foreach (int note in new[] { chord[1] + 12, chord[2] + 12 }) music.Add(at + when, Instruments.Organ(note, 0.16f), loud, 0.25f);
                if (b % 8 == 7) music.Add(at + 2f * beat, Instruments.Drum(50, 0.35f), 0.12f, 0.4f);
                for (int k = 0; k < 6; k++)
                {
                    int note = Sweet[b % 16 * 6 + k];
                    if (note == 0) continue;
                    if (note == 83) note = 80;
                    float when = at + k * beat * 0.5f + (k == 2 ? 0.07f : 0f);
                    if (b < 16) music.Add(when, Reed(note - 12, 0.36f), 0.13f, 0.1f);
                    else
                    {
                        music.Add(when, Instruments.Organ(note, 0.3f), 0.07f, 0.1f);
                        music.Add(when + 0.02f, Instruments.Tooth(note + 12, 1.012f), 0.05f, 0.4f);
                    }
                }
            }
        });
        return loop;
    }

    // Behind a shut door, with a fire. For once every tooth is straight.
    static Track Safe()
    {
        var loop = new Track(Length);
        Happen(loop, 2.8f, 0.8f, 0.35f, music =>
        {
            Bed(music, SweetChords, 6f, 700f, 0.13f);
            for (int bar = 0; bar < 16; bar++)
            {
                int[] chord = SweetChords[bar / 2];
                int[] steps = { chord[0] + 12, chord[1] + 12, chord[2] + 12, chord[1] + 24, chord[2] + 12, chord[1] + 12 };
                for (int k = 0; k < 6; k++) music.Add(bar * Bar + k * Slot + R(0f, 0.02f), Instruments.Pluck(steps[k], 1.6f, 0.22f), k == 0 ? 0.16f : 0.09f, -0.3f);
            }
            for (int i = 0; i < Sweet.Length; i++)
                if (Sweet[i] != 0) music.Add(i * Slot + 0.02f, i < 48 ? Instruments.Tooth(Sweet[i] - 12, 1f) : Reed(Sweet[i] - 12, 0.8f), i < 48 ? 0.14f : 0.075f, 0.2f);
        });
        return loop;
    }

    // ---- Stings ----

    static Track Won()
    {
        var music = new Track(5.5f);
        float at = 0f, gap = 0.21f;
        foreach (int note in new[] { 62, 66, 69, 71, 74, 78, 81, 86 })
        {
            music.Add(at, Instruments.Pluck(note, 1.8f, 0.6f), 0.22f, at - 0.6f);
            music.Add(at, Instruments.Tooth(note + 12, 1f), 0.09f, 0.6f - at);
            at += gap;
            gap *= 0.92f;
        }
        foreach (int note in new[] { 38, 50, 57, 62, 66, 69 }) music.Add(at - 0.1f, Instruments.Strings(note, 3f, 0.25f, 1.8f, 2200f), 0.13f, (note - 55) * 0.03f);
        music.Add(at - 0.05f, Instruments.Bell(1174.7f, 3f), 0.1f, 0.3f);
        return Finish(music, 3f, 0.4f);
    }

    // The tune runs down, and the last tooth does not come.
    static Track Lost()
    {
        var music = new Track(7f);
        float at = 0f, gap = 0.36f;
        foreach (int note in new[] { 74, 77, 81, 80, 77, 74, 73 })
        {
            music.Add(at, Instruments.Tooth(note, 1f - at * 0.008f), 0.3f, 0.2f);
            at += gap;
            gap *= 1.17f;
        }
        foreach ((int note, float side) in new[] { (38, 0f), (45, -0.5f), (53, 0.5f) }) music.Add(0.7f, Instruments.Strings(note, 5f, 1.2f, 2.4f, 600f, 0f, -2f), 0.2f, side);
        float[] down = Empty(1.2f);
        Thud(down, 0f, 49f, 6f, 1f);
        music.Add(4.2f, down, 0.35f);
        return Finish(music, 4f, 0.45f);
    }

    // He ties you, and then he is gone. No warning: a blow, strings that run faster and faster and climb, your heart, and nothing after it.
    public const float HeRunsLength = 7.4f;

    static Track HeRuns()
    {
        var music = new Track(HeRunsLength);
        float[] blow = Empty(1.6f);
        Thud(blow, 0f, 44f, 5f, 1f);
        Iron(blow, 0.004f, 196f, 7f, 0.5f);
        Burst(blow, 0f, 1800f, 0.7f, 22f, 0.8f);
        music.Add(0f, blow, 0.75f);
        music.Add(0f, Instruments.Drum(29, 1.4f), 0.6f);
        foreach (int note in new[] { 50, 53, 56, 57, 62, 68, 69, 74, 80, 81 }) music.Add(0f, Instruments.Strings(note, 1.3f, 0.006f, 0.7f, 4200f, 0.4f, -2f), 0.15f, (note - 65) * 0.03f);
        foreach (int note in new[] { 26, 32, 38 }) music.Add(0f, Instruments.Horn(note, 1.1f, 1300f), 0.3f);

        // Two tones beside each other that never stop climbing.
        foreach ((int note, float side) in new[] { (74, -0.6f), (75, 0.6f), (86, 0.2f) }) music.Add(0.5f, Instruments.Strings(note, HeRunsLength - 0.5f, 5.5f, 0.01f, 3600f, 0.85f, 9f), 0.13f, side);

        int[] run = { 0, 1, 3, 1, 6, 5, 3, 1 };
        int step = 0;
        for (float at = 0.45f, wait = 0.105f; at < HeRunsLength; at += wait, wait = Mathf.Max(0.062f, wait * 0.991f), step++)
        {
            float gone = at / HeRunsLength;
            int root = 50 + step / 16, note = root + run[step % 8];
            bool isAccent = step % 8 == 0 || step % 8 == 3 || step % 8 == 6;
            foreach (int higher in new[] { 0, 12 }) music.Add(at, Instruments.Strings(note + higher, 0.13f, 0.006f, 0.05f, isAccent ? 4200f : 2600f), (isAccent ? 0.3f : 0.19f) * (0.75f + 0.5f * gone), higher == 0 ? -0.4f : 0.4f);
            if (isAccent) music.Add(at, Instruments.Strings(root - 24, 0.2f, 0.006f, 0.1f, 1500f), 0.32f);
            if (step % 16 == 0) music.Add(at, Instruments.Drum(31, 0.7f), 0.38f);
            if (step % 16 == 11 || gone > 0.7f && step % 4 == 2) music.Add(at, Instruments.Drum(41, 0.35f), 0.26f, 0.3f);
        }
        for (float at = 0.7f, wait = 0.62f; at < HeRunsLength - 0.3f; at += wait, wait *= 0.94f)
        {
            float[] beat = Empty(0.6f);
            Heart(beat, 0f, 1f);
            music.Add(at, beat, 0.55f);
        }
        music.Mix(music.Echo(1.2f), _ => 0.16f);
        // Pressed together, so that the running is as fierce as the blow.
        for (int i = 0; i < music.Length; i++) (music.Left[i], music.Right[i]) = ((float)System.Math.Tanh(music.Left[i] * 1.8f), (float)System.Math.Tanh(music.Right[i] * 1.8f));
        // Cut off, only without a click.
        int last = (int)(0.012f * Rate);
        for (int i = 0; i < last; i++)
        {
            music.Left[music.Length - 1 - i] *= i / (float)last;
            music.Right[music.Length - 1 - i] *= i / (float)last;
        }
        return music;
    }

    // All notes of the tune at the same time, pulled down, and then it is cut off.
    static Track Caught()
    {
        var music = new Track(4f);
        music.Add(0f, Instruments.Rush(0.45f, 300f, 3000f), 0.3f);
        foreach (int note in new[] { 50, 53, 56, 57, 62, 65, 68, 69 }) music.Add(0.42f, Instruments.Strings(note, 1.6f, 0.02f, 0.25f, 3200f, 0.5f, -3f), 0.12f, (note - 59) * 0.06f);
        foreach (int note in new[] { 26, 32, 38 }) music.Add(0.42f, Instruments.Horn(note, 1.5f, 900f), 0.22f);
        foreach (float at in new[] { 0.42f, 0.67f, 0.92f, 1.17f, 1.42f, 1.92f }) music.Add(at, Instruments.Drum(29, 0.9f), 0.4f);
        return Finish(music, 3f, 0.35f);
    }
}
