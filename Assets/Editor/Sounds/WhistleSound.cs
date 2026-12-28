using UnityEditor;
using UnityEngine;
using static SoundKit;

// Somebody whistles between his lips for a friend: two notes, every body his own. Heard: Whistles.
public static class WhistleSound
{
    // By body: the first note, the second and how fast. Low and slow for the driver, high and quick for the bro.
    static readonly (float low, float high, float quick)[] notes = { (980f, 1310f, 0.85f), (1420f, 1190f, 1f), (1250f, 1680f, 1.1f), (1560f, 2080f, 1.3f) };

    [MenuItem("Hotel/Night/Whistles")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        for (int i = 0; i < notes.Length; i++)
        {
            int body = i;
            batch.Short(Whistles.Names[i], 0.6f, () => InRoom(Call(notes[body]), 2.4f, 1.3f, 0.08f));
        }
        return batch.Report;
    }

    // A short note that jumps to a long one, which sinks at its end. Lips are never quite steady. A lot of air in it: of a bare tone nobody hears where it comes from.
    static float[] Call((float low, float high, float quick) note)
    {
        float first = 0.2f / note.quick, gap = 0.05f, second = 0.5f / note.quick;
        float[] sound = Empty(first + gap + second + 0.1f);
        float turn = 0f, breath = 0f;
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate, late = (t - first - gap) / second;
            float tone = late < 0f ? note.low * (0.94f + 0.06f * Mathf.SmoothStep(0f, 1f, t / 0.06f)) : note.high * (1f - 0.12f * Mathf.SmoothStep(0.65f, 1f, late));
            tone *= 1f + 0.006f * Mathf.Sin(Circle * 6.3f * t) + 0.003f * Mathf.Sin(Circle * 17f * t);
            float loud = late < 0f ? Edge(t, first) : 1.1f * Edge(late * second, second);
            turn += Circle * tone / Rate;
            breath = 0.45f * breath + 0.55f * R(-1f, 1f);
            sound[i] = loud * (Mathf.Sin(turn) + 0.14f * Mathf.Sin(2f * turn) + 0.07f * Mathf.Sin(3f * turn) + 0.45f * breath * (1f + Mathf.Sin(turn)));
        }
        return sound;
    }

    static float Edge(float t, float length) => Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((length - t) / 0.07f);
}
