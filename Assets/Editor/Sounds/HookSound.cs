using System;
using UnityEditor;
using UnityEngine;
using static SoundKit;
using static TurnSound;

// Whoever is hung up: the iron that shuts around his ankle, the chain at every pull, what hangs and turns, his groaning, and how he is laid down.
// Where they are heard: Minions, NightTied, TiedPoses.
public static class HookSound
{
    // One pull of the minion, as MinionPoses.PullLasts.
    const float Pull = 0.29f;

    [MenuItem("Hotel/Night/Hook sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Hook closes", 0.55f, () => InRoom(Closes(), 1.5f, 1.2f, 0.16f));
        batch.Four("Chain hoists", 0.5f, () => InRoom(Hoists(), 1.6f, 1.3f, 0.2f));
        batch.Four("Hook sways", 0.3f, () => InRoom(Sways(), 3f, 1.2f, 0.18f));
        batch.Four("Hung groans", 0.42f, () => InRoom(Groans(), 3.2f, 0.7f, 0.1f));
        batch.Short("Hung lands", 0.5f, () => InRoom(Lands(), 1.5f, 0.6f, 0.08f));
        return batch.Report;
    }

    // A throat without words: a tone that shakes, through a mouth that is nearly shut (open 0) or cries (open 1). Shape is for 0 to 1.
    public static void Voice(float[] sound, float at, float length, float rough, Func<float, (float tone, float open, float size)> shape)
    {
        Filter one = new Filter(), two = new Filter(), three = new Filter();
        float turn = R(0f, 1f), torn = 0f, wait = 0f, beat = 1f;
        int first = (int)(at * Rate), count = Mathf.Min((int)(length * Rate), sound.Length - first);
        for (int i = 0; i < count; i++)
        {
            (float tone, float open, float size) = shape(i / (length * Rate));
            if (--wait <= 0f) (torn, wait) = (R(-1f, 1f), R(0.006f, 0.02f) * Rate);
            turn += tone * (1f + 0.05f * rough * torn) / Rate;
            // No two beats of a throat are as strong.
            if (turn >= 1f) (turn, beat) = (turn - 1f, R(1f - 0.7f * rough, 1f));
            float raw = (Mathf.Pow(1f - turn, 2f) * 2f - 0.667f) * beat + R(-0.25f, 0.25f) * rough;
            one.Pass(raw, Mathf.Lerp(300f, 700f, open), 5f);
            two.Pass(raw, Mathf.Lerp(850f, 1250f, open), 6f);
            three.Pass(raw, 2600f, 6f);
            sound[first + i] += (one.Band + one.Low * 0.15f + two.Band * 0.4f + three.Band * 0.12f * open) * size;
        }
    }

    // The band goes round, the pin falls in, and the links after it.
    static float[] Closes()
    {
        const float shut = 0.13f;
        float[] sound = Empty(1f);
        Rub(sound, 0f, shut, Hinge, t => (50f + 120f * t, 0.4f + 0.6f * t), 1.1f, 0.4f);
        Iron(sound, shut, 390f, 16f, 1f);
        Iron(sound, shut + 0.004f, 830f, 24f, 0.6f);
        Thud(sound, shut, 118f, 26f, 0.8f);
        Lay(sound, shut, Read("Metal falls 2"), 0f, 0.3f, _ => 1.15f, t => 0.35f * (1f - t));
        Iron(sound, shut + 0.09f, 1250f, 40f, 0.5f);
        for (int k = 0; k < 4; k++) RoomSound.Link(sound, shut + 0.17f + 0.06f * k + R(0f, 0.02f), 0.3f - 0.05f * k);
        return sound;
    }

    // The links run over the hook, then all of his weight comes on it at once and the rope gives a little.
    static float[] Hoists()
    {
        const int links = 7;
        float[] sound = Empty(1.2f);
        for (int k = 0; k < links; k++) RoomSound.Link(sound, Pull * k / links + R(0f, 0.012f), 0.22f + 0.05f * k);
        Rub(sound, 0f, Pull, Hinge, t => (40f + 90f * t, Hump(t)), R(0.6f, 0.75f), 0.5f);
        RoomSound.Tight(sound, Pull, 1f);
        Thud(sound, Pull, R(56f, 66f), 13f, 0.9f);
        Rub(sound, Pull + 0.04f, 0.6f, Plank, t => (38f - 22f * t, 1f - t), R(0.8f, 1f), 0.6f);
        Lay(sound, Pull, Read("Cloth 1"), 0.08f, 0.3f, _ => 0.85f, t => 0.35f * (1f - t));
        return sound;
    }

    // Iron on iron under a whole man: slow, once there and once back.
    static float[] Sways()
    {
        float[] sound = Empty(2.5f);
        float pitch = R(0.42f, 0.55f);
        Rub(sound, 0f, 1f, Hinge, t => (9f + 13f * Hump(t), Hump(t)), pitch, 1f);
        Rub(sound, 1.25f, 1f, Hinge, t => (8f + 9f * Hump(t), 0.7f * Hump(t)), pitch * 0.92f, 1f);
        Rub(sound, 0.15f, 1.9f, Plank, t => (14f + 12f * Hump(t), Hump(t)), 0.7f, 0.35f);
        for (int k = 0; k < 3; k++) RoomSound.Link(sound, R(0.2f, 2f), R(0.05f, 0.14f));
        return sound;
    }

    // A breath he has to fetch, a groan through his teeth that breaks at the end, and what is left of the air.
    static float[] Groans()
    {
        const float into = 0.34f;
        float length = R(1.1f, 1.6f), low = R(98f, 114f), high = R(1.3f, 1.55f), open = R(0.1f, 0.45f);
        float[] sound = Empty(into + length + 0.7f);
        Hiss(sound, 0f, into, t => (850f + 900f * t, 1.8f, 0.3f * Hump(t)));
        Voice(sound, into + 0.05f, length, 0.75f, t => (low * Mathf.Lerp(1f, high, Hump(Mathf.Pow(t, 0.6f))) * (1f - 0.18f * t), open * Hump(t), Mathf.Clamp01(t * 9f) * Mathf.Pow(1f - t, 0.7f)));
        // Only loose beats: his own weight shuts his throat.
        Voice(sound, into + 0.05f + length * 0.86f, 0.4f, 1f, t => (46f - 14f * t, 0.05f, 0.6f * (1f - t)));
        Hiss(sound, into + length, 0.6f, t => (780f - 330f * t, 1.4f, 0.28f * Hump(Mathf.Sqrt(t))));
        return sound;
    }

    // Laid down by a friend, not dropped: shoulders, back, and then the heels.
    static float[] Lands()
    {
        float[] sound = Empty(1.1f);
        foreach ((float at, float tone, float loud) in new[] { (0f, 74f, 0.7f), (0.12f, 62f, 1f), (0.34f, 105f, 0.5f), (0.41f, 112f, 0.4f) })
        {
            Thud(sound, at, tone, 22f, 0.7f * loud);
            Lay(sound, at, Read("Cloth lands 1"), 0f, 0.3f, _ => 0.8f, t => 0.6f * loud * (1f - t));
        }
        Hiss(sound, 0.16f, 0.6f, t => (900f - 400f * t, 1.3f, 0.35f * Mathf.Clamp01(t * 9f) * (1f - t)));
        return sound;
    }
}
