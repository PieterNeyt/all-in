using UnityEditor;
using UnityEngine;
using static SoundKit;

// The mirror door: it breathes and whispers with a slow heart in it, all its eyes turn at once, and it tears.
public static class MirrorDoorSound
{
    const float Loop = 12f;

    [MenuItem("Hotel/Night/Mirror door sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Air("Mirror door breath", 0.08f, Breath);
        batch.Four("Mirror door stares", 0.6f, () => InRoom(Stares(), 2.6f, 1.4f, 0.3f));
        batch.Four("Mirror door tears", 0.9f, () => InRoom(Tears(), 6f, 1.8f, 0.22f));
        return batch.Report;
    }

    // In and out four times, whispers that are nearly words, and the heart.
    static Track Breath()
    {
        Track loop = Blow(Loop, ear =>
        {
            Filter throat = new Filter(), wet = new Filter(), words = new Filter(), hiss = new Filter();
            return (at, noise) =>
            {
                float turn = at / Loop, breath = Mathf.Sin(turn * Circle * 4f), force = 0.15f + 0.85f * breath * breath, says = Mathf.Pow(Drift(turn * 2f, 1.3f + 2.1f * ear), 3f) * (0.5f + 0.5f * Mathf.Sin(turn * Circle * 53f));
                throat.Pass(noise, breath > 0f ? 420f : 260f, 3.2f);
                wet.Pass(noise, 120f + 50f * breath, 4f);
                words.Pass(noise, 1500f + 900f * Mathf.Sin(turn * Circle * 31f + ear), 5f);
                hiss.Pass(noise, 4200f, 2f);
                return throat.Band * 0.35f * force + wet.Band * 0.3f * force + words.Band * 0.4f * says + hiss.Band * 0.06f * says;
            };
        });
        Happen(loop, 1.2f, 1f, 0.2f, track =>
        {
            for (int i = 0; i < 12; i++)
            {
                float[] beat = Empty(0.6f);
                Thud(beat, 0f, 46f, 13f, 0.7f);
                Thud(beat, 0.21f, 58f, 17f, 0.45f);
                track.Add(i, beat, 0.5f, 0f);
            }
        });
        return loop;
    }

    // Thirty wet eyes in their sockets, and one breath in that stops.
    static float[] Stares()
    {
        float[] sound = Empty(1.7f);
        for (int i = 0; i < 26; i++) Burst(sound, R(0f, 0.16f), R(700f, 2400f), 5f, R(60f, 120f), R(0.1f, 0.3f));
        Hiss(sound, 0.25f, 1.2f, t => (Mathf.Lerp(380f, 1500f, t), 2.4f, 0.5f * t * t));
        return sound;
    }

    // Threads first, then the flesh from the hinges, and a long breath out of the dark behind it.
    static float[] Tears()
    {
        float[] sound = Empty(5.4f);
        for (int i = 0; i < 16; i++) Burst(sound, 0.75f * Mathf.Sqrt(i / 16f) + R(0f, 0.04f), R(500f, 1900f), 3f, R(40f, 90f), R(0.3f, 0.8f));
        Hiss(sound, 0.05f, 1.1f, t => (Mathf.Lerp(900f, 320f, t), 1.2f, 0.9f * Hump(t) * R(0.3f, 1f)));
        Rub(sound, 0.4f, 3.6f, new[] { (92f, 12f, 1f), (233f, 16f, 0.6f), (410f, 20f, 0.3f) }, t => (6f + 13f * Hump(t), Hump(t)), R(0.8f, 0.95f), 0.8f);
        Hiss(sound, 1.2f, 4f, t => (Mathf.Lerp(520f, 190f, t), 2.8f, 0.8f * Hump(Mathf.Sqrt(t))));
        Glide(sound, 1f, 71f, 38f, 3.6f, 0.9f, 0.5f);
        Thud(sound, 0f, 44f, 6f, 0.9f);
        return sound;
    }
}
