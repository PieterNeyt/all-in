using UnityEngine;
using static SoundKit;

// The tasks of the throne room: a crown that does not want to shine, and two trumpets that do not belong together.
public static class CrownSound
{
    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Cloth rubs", 0.16f, () => InRoom(Rubs(), 0.7f, 1f, 0.1f));
        batch.Four("Crown rattles", 0.3f, () => InRoom(Rattles(), 0.9f, 2.2f, 0.25f));
        batch.Short("Crown shines", 0.35f, () => InRoom(Shines(), 4f, 2.8f, 0.45f));
        batch.Air("Duet tone", 0.12f, Tone, AudioClipLoadType.DecompressOnLoad);
        batch.Four("Duet ends", 0.3f, () => InRoom(Ends(), 1.2f, 2.4f, 0.4f));
        batch.Short("Duet dies", 0.55f, () => InRoom(Dies(), 6f, 2.8f, 0.4f));
        batch.Short("Duet answer", 0.4f, () => InRoom(Answers(), 6f, 4.5f, 0.75f));
        return batch.Report;
    }

    static float[] Rubs()
    {
        float[] sound = Empty(0.4f);
        float length = R(0.16f, 0.24f), tone = R(1500f, 2300f);
        Hiss(sound, 0f, length, t => (tone * (1f + 0.4f * t), 1.2f, Hump(t)));
        // Clean gold squeaks.
        Rub(sound, 0.02f, length * 0.7f, new[] { (R(1900f, 2400f), 26f, 1f) }, t => (R(110f, 150f), Hump(t) * 0.35f), 1f, 0.35f);
        return sound;
    }

    static float[] Rattles()
    {
        float[] sound = Empty(0.5f);
        for (int i = 0; i < 6; i++) Iron(sound, i * R(0.03f, 0.042f), R(1500f, 2300f), R(24f, 40f), R(0.3f, 0.7f));
        return sound;
    }

    // Small bells, and the last one is wrong.
    static float[] Shines()
    {
        float[] sound = Empty(3f);
        float[] tones = { 1318f, 1568f, 1976f, 2700f };
        for (int i = 0; i < tones.Length; i++)
        {
            Ring(sound, i * 0.11f, tones[i], 2.6f, 0.4f);
            Ring(sound, i * 0.11f, tones[i] * 2.756f, 5f, 0.12f);
        }
        return sound;
    }

    // Lips that buzz into brass.
    static float Buzz(float turn) => turn < 0.28f ? 1f - turn * 5f : -0.4f + 0.4f * turn;

    // One note, that wobbles whole turns in a round, so that it has no seam.
    static Track Tone()
    {
        var loop = new Track(2f);
        Filter bell = new Filter(), nose = new Filter(), mute = new Filter();
        float turn = 0f;
        // The first round only warms the filters up.
        for (int i = 0; i < loop.Length * 2; i++)
        {
            float at = i % loop.Length / (float)loop.Length, tone = 233f * (1f + 0.011f * Mathf.Sin(at * 11f * Circle) + 0.006f * Mathf.Sin(at * 3f * Circle));
            turn = (turn + tone / Rate) % 1f;
            bell.Pass(Buzz(turn) + 0.08f * R(-1f, 1f), 3300f + 700f * Mathf.Sin(at * 5f * Circle), 0.9f);
            nose.Pass(bell.Low, 1250f, 2.2f);
            mute.Pass(bell.Low, 2600f, 2.5f);
            float wet = (bell.Low * 0.55f + nose.Band * 0.8f + mute.Band * 0.35f) * 1.6f;
            if (i >= loop.Length) loop.Left[i - loop.Length] = loop.Right[i - loop.Length] = wet / (1f + Mathf.Abs(wet));
        }
        return loop;
    }

    // What is left of the breath.
    static float[] Ends()
    {
        float[] sound = Empty(0.5f);
        Glide(sound, 0f, 233f, R(150f, 180f), 0.1f, 26f, 0.8f);
        Glide(sound, 0f, 466f, R(290f, 350f), 0.1f, 34f, 0.4f);
        Hiss(sound, 0f, 0.22f, t => (900f, 1f, (1f - t) * 0.5f));
        return sound;
    }

    // One long note of somebody else, through walls: dull, and a little too low.
    static float[] Answers()
    {
        float[] sound = Empty(3.4f);
        var bell = new Filter();
        float turn = 0f;
        for (int i = (int)(0.9f * Rate); i < sound.Length; i++)
        {
            float t = (i / (float)Rate - 0.9f) / 2.5f;
            turn = (turn + 196f * (1f + 0.012f * Mathf.Sin(t * 40f) - 0.05f * t * t) / Rate) % 1f;
            bell.Pass(Buzz(turn), 620f, 0.9f);
            sound[i] = bell.Low * Mathf.Clamp01(t * 9f) * Mathf.Clamp01((1f - t) * 5f);
        }
        return sound;
    }

    // All horns at once run out of air.
    static float[] Dies()
    {
        float[] sound = Empty(4f);
        foreach (float note in new[] { 117f, 158f, 239f })
        {
            var bell = new Filter();
            float turn = 0f, flutter = R(17f, 27f);
            for (int i = 0; i < sound.Length; i++)
            {
                float t = i / (float)sound.Length;
                turn = (turn + note * Mathf.Pow(2f, -2.2f * t * t) * (1f + 0.03f * t * Mathf.Sin(i / (float)Rate * Circle * flutter)) / Rate) % 1f;
                bell.Pass(Buzz(turn), 300f + 2600f * (1f - t), 1.1f);
                sound[i] += bell.Low * 0.4f * Mathf.Clamp01(t * 30f) * Mathf.Pow(1f - t, 1.3f);
            }
        }
        Hiss(sound, 1f, 2.8f, t => (700f, 0.8f, Hump(t) * 0.4f));
        return sound;
    }
}
