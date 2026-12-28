using UnityEditor;
using UnityEngine;
using static SoundKit;

// The fanfare of the throne room: four trumpets that nobody tuned, blown by nobody.
public static class ThroneSound
{
    [MenuItem("Hotel/Parts/Throne sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Throne fanfare", 0.7f, () => InRoom(Fanfare(), 3.6f, 2.4f, 0.28f));
        return batch.Report;
    }

    // Ta-ta-ta taaa, but each has his own idea of when and how high, and the last note cracks.
    static float[] Fanfare()
    {
        float[] sound = Empty(2.4f);
        (float at, float length, int step)[] tune = { (0f, 0.15f, 0), (0.18f, 0.15f, 0), (0.36f, 0.17f, 4), (0.56f, 1.15f, 7) };
        foreach (int part in new[] { 0, 4, 7 })
        {
            float off = R(-0.62f, 0.62f), late = R(0f, 0.07f);
            for (int i = 0; i < tune.Length; i++)
            {
                (float at, float length, int step) = tune[i];
                Blow(sound, 0.02f + at + late + R(0f, 0.025f), length * R(0.9f, 1.1f), 63f + part + step + off + R(-0.25f, 0.25f), i == 3, 0.3f);
            }
        }
        return sound;
    }

    // Lips that buzz into brass: it slides up to its note, brightens with the breath, and a long one breaks and falls down like a tyre.
    static void Blow(float[] sound, float at, float length, float note, bool isLast, float size)
    {
        float turn = R(0f, 1f), crack = R(0.42f, 0.6f), wobble = R(5.5f, 7.5f);
        Filter bell = new Filter(), nose = new Filter(), mute = new Filter();
        int first = (int)(at * Rate), count = Mathf.Min((int)(length * Rate), sound.Length - first);
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate, gone = i / (float)count, loud = Mathf.SmoothStep(0f, 1f, t / 0.025f) * Mathf.SmoothStep(0f, 1f, (1f - gone) / (isLast ? 0.35f : 0.2f));
            float bend = -1.4f * Mathf.Exp(-t * 45f) + 0.16f * Mathf.Sin(t * wobble * 6.28f) * Mathf.Clamp01(t * 3f);
            // It jumps to the wrong tone for a moment, and then the air runs out.
            if (isLast && gone > crack) bend += gone < crack + 0.1f ? 4.8f : -7f * Mathf.Pow((gone - crack - 0.1f) / (0.9f - crack), 2f);
            float tone = 440f * Mathf.Pow(2f, (note + bend - 69f) / 12f);
            turn = (turn + tone * (1f + 0.004f * R(-1f, 1f)) / Rate) % 1f;
            float buzz = (turn < 0.28f ? 1f - turn * 5f : -0.4f + 0.4f * turn) + 0.09f * R(-1f, 1f);
            bell.Pass(buzz, 500f + 4200f * loud * loud, 0.9f);
            nose.Pass(bell.Low, 1250f, 2.2f);
            mute.Pass(bell.Low, 2600f, 2.5f);
            float wet = (bell.Low * 0.55f + nose.Band * 0.8f + mute.Band * 0.35f) * loud * 1.6f;
            sound[first + i] += wet / (1f + Mathf.Abs(wet)) * size;
        }
    }
}
