using UnityEditor;
using UnityEngine;
using static SoundKit;

// What moves in the luggage of the guests, one for every kind in LuggageKinds, and the once that all of it opens. All behind leather or wood, so without anything sharp.
public static class LuggageSound
{
    [MenuItem("Hotel/Parts/Luggage sounds")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Luggage strings", 0.55f, () => InRoom(Bowed(), 4.2f, 1.2f, 0.22f));
        batch.Short("Luggage hums", 0.4f, () => InRoom(Shut(Hum(), 520f), 5.2f, 0.7f, 0.12f));
        batch.Short("Luggage breathes", 0.5f, () => InRoom(Shut(Breath(), 1500f), 4.6f, 0.6f, 0.12f));
        batch.Short("Luggage flutters", 0.55f, () => InRoom(Shut(Flutter(), 2600f), 2.8f, 0.7f, 0.12f));
        batch.Short("Luggage knocks", 0.75f, () => InRoom(Knocks(), 3f, 1f, 0.2f));
        batch.Short("Luggage music box", 0.4f, () => InRoom(Shut(WoundDown(), 2400f), 5.4f, 1f, 0.2f));
        batch.Short("Luggage scratches", 0.55f, () => InRoom(Scratch(), 3.6f, 0.8f, 0.16f));
        batch.Short("Luggage springs open", 0.8f, () => InRoom(Open(), 7f, 2f, 0.3f));
        batch.Short("Luggage slams shut", 0.9f, () => InRoom(Slam(), 3f, 2.2f, 0.35f));
        return batch.Report;
    }

    // Behind a lid.
    static float[] Shut(float[] sound, float tone)
    {
        var lid = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            lid.Pass(sound[i], tone, 0.7f);
            sound[i] = lid.Low;
        }
        return sound;
    }

    // One low string, pulled slowly, that slides away; and then the one next to it, that does not fit.
    static float[] Bowed()
    {
        float[] sound = Empty(4f);
        TurnSound.Lay(sound, 0f, Instruments.Strings(36f, 2.6f, 0.5f, 0.7f, 900f, 0.25f, -0.6f), 0f, 1f, _ => 1f, _ => 0.8f);
        TurnSound.Lay(sound, 1.6f, Instruments.Strings(42.6f, 2.2f, 0.7f, 0.9f, 1100f, 0.4f, 0.4f), 0f, 1f, _ => 1f, _ => 0.5f);
        return Shut(sound, 1300f);
    }

    // Three notes of a song for a child, with the mouth shut.
    static float[] Hum()
    {
        float[] sound = Empty(5f);
        float at = 0f;
        foreach ((float note, float length) in new[] { (57f, 1.3f), (60f, 1.1f), (56f, 2.3f) })
        {
            TurnSound.Lay(sound, at, Instruments.Choir(note, length, 0.3f, 0.5f, 0f), 0f, 1f, _ => 1f, _ => 1f);
            at += length * 0.85f;
        }
        return sound;
    }

    static float[] Breath()
    {
        float[] sound = Empty(4.4f);
        Hiss(sound, 0f, 1.3f, t => (900f + 500f * t, 1.8f, 0.4f * Mathf.Pow(Hump(t), 1.3f)));
        Hiss(sound, 1.6f, 2.2f, t => (560f - 170f * t, 2.4f, 0.6f * Hump(Mathf.Sqrt(t))));
        // What it lies in moves along.
        for (float at = 1.7f; at < 3.7f; at += R(0.07f, 0.2f)) Glide(sound, at, R(180f, 300f), R(380f, 620f), 0.04f, 60f, R(0.1f, 0.3f) * Hump((at - 1.5f) / 2.4f));
        return sound;
    }

    // Wings against wire, twice, and then it hangs still.
    static float[] Flutter()
    {
        float[] sound = Empty(2.4f);
        foreach ((float from, float length) in new[] { (0f, 0.75f), (1.1f, 0.5f) })
            for (float at = from; at < from + length; at += R(0.045f, 0.06f))
            {
                Burst(sound, at, R(420f, 700f), 0.9f, 60f, 0.9f * Hump((at - from) / length * 0.9f + 0.1f));
                if (R(0f, 1f) < 0.3f) Ring(sound, at, R(1700f, 2300f), 22f, 0.12f);
            }
        Ring(sound, 1.75f, 1240f, 9f, 0.12f);
        return sound;
    }

    // Two, as at a door, and one much lower in it.
    static float[] Knocks()
    {
        float[] sound = Empty(2.4f);
        foreach ((float at, float size) in new[] { (0.02f, 0.7f), (0.42f, 0.8f), (1.7f, 1f) })
        {
            foreach ((float tone, float ring, float loud) in Plank) Ring(sound, at, tone * (at > 1f ? 0.4f : 0.55f) * R(0.97f, 1.03f), ring * 3f, loud * size * 0.8f);
            Thud(sound, at, at > 1f ? 62f : 90f, 20f, size);
        }
        return sound;
    }

    static float[] WoundDown()
    {
        var loop = new Track(5f);
        float at = 0.1f;
        int[] tune = { 76, 72, 74, 71, 72 };
        for (int k = 0; k < tune.Length; k++)
        {
            loop.Add(at, Instruments.Tooth(tune[k], 1f - 0.012f * k * k), 1f - 0.1f * k);
            at += 0.34f + 0.16f * k * k * 0.5f;
        }
        return loop.Left;
    }

    // Nails over the inside of a plank: long, long, and quickly.
    static float[] Scratch()
    {
        float[] sound = Empty(3.2f);
        foreach ((float at, float length) in new[] { (0f, 0.8f), (1.05f, 0.7f), (2f, 0.22f), (2.28f, 0.2f), (2.54f, 0.3f) })
            Rub(sound, at, length, Plank, t => (Mathf.Lerp(110f, 60f, t), 0.6f * Hump(t)), R(1.6f, 2f), 0.8f);
        return sound;
    }

    // Locks, one after another in a moment, and then everybody who was in there speaks at the same time.
    static float[] Open()
    {
        float[] sound = Empty(6.4f);
        for (int i = 0; i < 9; i++)
        {
            float at = i * 0.035f + R(0f, 0.02f);
            Burst(sound, at, R(2400f, 3800f), 2f, 150f, 1f);
            Ring(sound, at, R(900f, 1700f), 26f, 0.5f);
            Thud(sound, at + 0.05f, R(85f, 130f), 26f, 0.4f);
        }
        for (int i = 0; i < 16; i++) TurnSound.Lay(sound, 0.4f + i * 0.24f + R(0f, 0.2f), DreadSound.WhisperBeside(), 0f, 1f, _ => 1f, _ => 0.55f);
        return sound;
    }

    static float[] Slam()
    {
        float[] sound = Empty(1.4f);
        for (int i = 0; i < 7; i++)
        {
            float at = i * 0.018f;
            Thud(sound, at, R(60f, 95f), 14f, 0.9f);
            foreach ((float tone, float ring, float loud) in Plank) Ring(sound, at, tone * R(0.45f, 0.7f), ring * 2.6f, loud * 0.35f);
            Burst(sound, at + 0.03f, R(1800f, 2800f), 2f, 130f, 0.5f);
        }
        return sound;
    }
}
