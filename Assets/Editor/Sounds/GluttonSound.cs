using UnityEditor;
using UnityEngine;
using static SoundKit;
using static TurnSound;

// The Glutton in the wall: the mouth of the throne room, larger, slower and full of slime. Where they are heard: GluttonMouth.
public static class GluttonSound
{
    [MenuItem("Hotel/Night/Glutton sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Glutton breathes in", 0.5f, () => InRoom(In(), 2.8f, 1.2f, 0.16f));
        batch.Four("Glutton breathes out", 0.7f, () => InRoom(Out(), 3f, 1.4f, 0.18f));
        batch.Four("Glutton chews", 0.7f, () => InRoom(Chews(), 1.1f, 0.6f, 0.1f));
        batch.Four("Glutton stretches", 0.4f, () => InRoom(Stretches(), 1.3f, 0.6f, 0.12f));
        batch.Four("Glutton drips", 0.4f, () => InRoom(Drips(), 1.4f, 1f, 0.2f));
        batch.Four("Glutton heart", 0.55f, () => InRoom(Heart(), 0.9f, 0.5f, 0.1f));
        batch.Short("Glutton swallows", 0.8f, () => InRoom(Swallows(), 2.2f, 1.2f, 0.16f));
        batch.Short("Glutton eats", 0.95f, () => InRoom(Eats(), 5.6f, 1.8f, 0.2f));
        batch.Short("Glutton burps", 1f, () => InRoom(Burps(), 2.4f, 1.6f, 0.2f));
        batch.Short("Glutton gags", 0.95f, () => InRoom(Gags(), 1.9f, 1.2f, 0.16f));
        batch.Short("Glutton screams", 1f, () => InRoom(Screams(), 3.4f, 1.8f, 0.24f));
        batch.Four("Glutton snores", 0.75f, () => InRoom(Snores(), 4.2f, 1.4f, 0.18f));
        return batch.Report;
    }

    // Bubbles in a throat that is never empty.
    static void Rattle(float[] sound, float at, float length, float size)
    {
        Lay(sound, at, Read("Burble"), R(0f, 0.3f), length, t => 0.34f + 0.12f * t, t => 0.55f * size * Hump(t));
        for (int k = 0; k < length * 16f; k++) Glide(sound, at + R(0.1f, 0.9f) * length, R(110f, 260f), R(280f, 520f), 0.03f, 60f, R(0.05f, 0.2f) * size);
    }

    static float[] In()
    {
        float[] sound = Empty(2.4f);
        Lay(sound, 0f, MouthSound.Breathes(), 0.1f, 2.2f, _ => 0.72f, _ => 1f);
        Lay(sound, 0.1f, Read("Snore"), 0f, 2f, t => 0.36f + 0.1f * t, t => 0.45f * Hump(t));
        Hiss(sound, 0f, 2.2f, t => (210f + 240f * t, 2f, 0.4f * Mathf.Pow(Hump(t), 1.2f)));
        Rattle(sound, 0.5f, 1.5f, 0.5f);
        return sound;
    }

    static float[] Out()
    {
        float[] sound = Empty(2.5f);
        Lay(sound, 0f, MouthSound.Breathes(), 1.95f, 2.3f, _ => 0.8f, _ => 1f);
        float tone = R(36f, 42f);
        HookSound.Voice(sound, 0.05f, 2.2f, 0.95f, t => (tone * (1f - 0.22f * t), 0.55f - 0.3f * t, 0.75f * Mathf.Clamp01(t * 7f) * Mathf.Pow(1f - t, 0.8f)));
        Hiss(sound, 0f, 2.3f, t => (380f - 190f * t, 1.2f, 0.5f * Mathf.Clamp01(t * 6f) * Mathf.Pow(1f - t, 0.9f)));
        Rattle(sound, 0.15f, 2f, 1f);
        return sound;
    }

    // One bite: lips that come loose, something soft, now and then something hard.
    static float[] Chews()
    {
        float[] sound = Empty(0.85f);
        TortureSound.Sticky(sound, 0f, 0.26f, R(0.5f, 0.65f), 0.8f);
        Lay(sound, 0.02f, Read(R(0f, 1f) < 0.5f ? "Slime 3" : "Slime 9"), 0f, 0.45f, t => 0.5f + 0.35f * t, t => 0.9f * Hump(Mathf.Sqrt(t)));
        Lay(sound, 0.3f, MouthSound.Grinds(), 0f, 0.45f, _ => 0.75f, t => 0.3f * (1f - t));
        Lay(sound, 0.32f, Read("Mud 4"), 0f, 0.45f, _ => 0.55f, t => 0.8f * (1f - t));
        Thud(sound, 0.32f, R(48f, 58f), 15f, 0.5f);
        return sound;
    }

    // Threads that get longer between his teeth, and go one by one.
    static float[] Stretches()
    {
        float[] sound = Empty(1f);
        TortureSound.Sticky(sound, 0f, 0.75f, 0.55f, 0.6f);
        Lay(sound, 0f, Read("Slime 2"), 0f, 0.8f, t => 0.35f + 0.4f * t, t => 0.6f * Hump(t));
        for (int k = 0; k < 5; k++) Burst(sound, 0.35f + R(0f, 0.5f), R(500f, 950f), 2.5f, 130f, R(0.15f, 0.4f));
        return sound;
    }

    // Into the puddle, and it bites.
    static float[] Drips()
    {
        float[] sound = Empty(1f);
        Lay(sound, 0f, TortureSound.Thick(), 0f, 0.5f, _ => 0.8f, _ => 1f);
        Hiss(sound, 0.05f, 0.8f, t => (3200f - 900f * t, 1.2f, 0.09f * Mathf.Pow(1f - t, 1.6f)));
        for (int k = 0; k < 5; k++) Glide(sound, 0.1f + R(0f, 0.5f), R(400f, 700f), R(900f, 1400f), 0.015f, 120f, R(0.04f, 0.12f));
        return sound;
    }

    static float[] Heart()
    {
        float[] sound = Empty(0.7f);
        Thud(sound, 0f, 47f, 13f, 1f);
        Glide(sound, 0f, 70f, 42f, 0.12f, 14f, 0.6f);
        Thud(sound, 0.2f, 58f, 18f, 0.55f);
        Lay(sound, 0.02f, Read("Mud 2"), 0f, 0.3f, _ => 0.35f, t => 0.2f * (1f - t));
        return sound;
    }

    static float[] Swallows()
    {
        float[] sound = Empty(1.7f);
        Lay(sound, 0f, MouthSound.Swallows(), 0f, 1.4f, _ => 0.72f, _ => 1f);
        Glide(sound, 0.1f, 95f, 40f, 0.45f, 5f, 0.7f);
        Rattle(sound, 0.6f, 0.9f, 0.6f);
        return sound;
    }

    // What you gave him: broken in three bites, down it goes, and he lets you know.
    static float[] Eats()
    {
        float[] sound = Empty(5f);
        for (int k = 0; k < 3; k++)
        {
            float at = 0.05f + k * 0.62f;
            Lay(sound, at, MouthSound.Grinds(), 0f, 0.9f, _ => 0.8f - 0.06f * k, _ => 1f - 0.2f * k);
            Lay(sound, at + 0.1f, Chews(), 0f, 0.8f, _ => 0.9f, _ => 0.7f);
        }
        Lay(sound, 1.95f, Swallows(), 0f, 1.6f, _ => 0.9f, _ => 1.3f);
        const float belch = 3.35f;
        HookSound.Voice(sound, belch, 1.4f, 1f, t => (58f + 14f * Hump(Mathf.Min(1f, t * 2f)) - 24f * t, 0.35f + 0.6f * Hump(t), 1.2f * Mathf.Clamp01(t * 14f) * Mathf.Pow(1f - t, 0.6f)));
        Rattle(sound, belch, 1.3f, 1.6f);
        Hiss(sound, belch + 0.05f, 1.3f, t => (520f - 260f * t, 1.1f, 0.35f * Mathf.Clamp01(t * 10f) * (1f - t)));
        return sound;
    }

    // More than fits through one throat: three of them, that go up, break and come down again.
    static float[] Screams()
    {
        float[] sound = Empty(2.6f);
        foreach (float high in new[] { 1f, 1.51f, 0.52f })
        {
            float own = R(0f, 6f);
            HookSound.Voice(sound, R(0f, 0.05f), 2.3f, 0.7f, t => (high * (96f + 110f * Mathf.Sqrt(Hump(Mathf.Min(1f, t * 1.4f))) - 50f * t + 7f * Mathf.Sin(own + t * 74f)), 0.55f + 0.4f * Hump(t), 0.8f * Mathf.Clamp01(t * 16f) * Mathf.Pow(1f - t, 0.45f)));
        }
        Rattle(sound, 0.1f, 2f, 1.8f);
        Hiss(sound, 0f, 2.3f, t => (900f + 900f * Hump(t), 0.9f, 0.4f * Mathf.Clamp01(t * 12f) * (1f - t)));
        Thud(sound, 0f, 44f, 6f, 0.8f);
        return sound;
    }

    // Full, and everybody may know it.
    static float[] Burps()
    {
        float[] sound = Empty(1.9f);
        HookSound.Voice(sound, 0f, 1.5f, 1f, t => (54f + 16f * Hump(Mathf.Min(1f, t * 2f)) - 26f * t, 0.35f + 0.6f * Hump(t), 1.2f * Mathf.Clamp01(t * 14f) * Mathf.Pow(1f - t, 0.6f)));
        Rattle(sound, 0f, 1.4f, 1.6f);
        Hiss(sound, 0.05f, 1.4f, t => (520f - 260f * t, 1.1f, 0.35f * Mathf.Clamp01(t * 10f) * (1f - t)));
        return sound;
    }

    // Twice in his throat, and at half a second it comes out.
    static float[] Gags()
    {
        float[] sound = Empty(1.3f);
        for (int k = 0; k < 2; k++) HookSound.Voice(sound, 0.02f + 0.2f * k, 0.2f, 1f, t => (88f - 26f * t, 0.3f + 0.5f * t, (0.7f + 0.3f * k) * Hump(t)));
        HookSound.Voice(sound, 0.48f, 0.6f, 1f, t => (76f - 30f * t, 0.9f - 0.4f * t, 1.1f * Mathf.Clamp01(t * 16f) * (1f - t)));
        TortureSound.Sticky(sound, 0.46f, 0.35f, 0.5f, 1f);
        Burst(sound, 0.52f, 420f, 1.4f, 26f, 1f);
        Rattle(sound, 0.4f, 0.6f, 1.2f);
        return sound;
    }

    // In with a rattle, a moment of nothing, and out over loose lips.
    static float[] Snores()
    {
        float[] sound = Empty(4f);
        Lay(sound, 0f, Read("Snore"), 0f, 1.9f, t => 0.46f + 0.05f * t, t => 1.1f * Hump(t));
        Rattle(sound, 0.4f, 1.2f, 0.4f);
        Lay(sound, 2.2f, MouthSound.Breathes(), 1.95f, 1.6f, _ => 0.7f, _ => 0.8f);
        for (float at = 2.35f; at < 3.7f; at += R(0.085f, 0.105f)) Thud(sound, at, R(62f, 80f), 34f, 0.3f * Hump((at - 2.2f) / 1.7f));
        return sound;
    }
}
