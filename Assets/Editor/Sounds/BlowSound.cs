using UnityEditor;
using UnityEngine;
using static SoundKit;
using static TurnSound;

// How he kills. Times and names: Sounds of every BlowAct. What hits begins at 0, so it falls together with what is seen.
public static class BlowSound
{
    [MenuItem("Hotel/Night/Blow sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Blow grips", 0.6f, () => Close(Grips(), 0.6f));
        batch.Short("Blow chokes", 0.5f, () => Close(Chokes(), 1.7f));
        batch.Short("Blow through", 0.9f, () => Close(Through(), 1.1f));
        batch.Short("Blow leaves", 0.7f, () => Close(Leaves(), 0.9f));
        batch.Short("Blow hands", 0.6f, () => Close(Hands(), 1.2f));
        batch.Short("Blow sinks", 0.75f, () => Close(Sinks(), 1.8f));
        batch.Short("Blow bites", 0.88f, () => Close(Bites(), 0.9f));
        batch.Even("Blow shakes", 3, 0.2f, i => Close(Shakes(i), 0.6f));
        batch.Short("Blow throws", 0.6f, () => Close(Throws(), 0.8f));
        batch.Short("Blow last breath", 0.42f, () => InRoom(LastBreath(), 2.2f, 0.6f, 0.08f));
        batch.Even("Blow falls", 3, 0.24f, i => InRoom(Falls(i), 1.4f, 1f, 0.14f));
        return batch.Report;
    }

    // A hand as large as a head shuts around a throat.
    static float[] Grips()
    {
        float[] sound = Empty(0.6f);
        Burst(sound, 0f, 420f, 0.8f, 45f, 1.5f);
        Thud(sound, 0f, 92f, 24f, 0.8f);
        Snap(sound, 0.03f, "Deep break 9", 0, 0.12f, 0.9f, 0.6f);
        Lay(sound, 0.02f, Read("Cloth rubbed 1"), 0.12f, 0.35f, _ => 0.8f, t => 0.7f * (1f - t));
        HookSound.Voice(sound, 0.05f, 0.16f, 1f, t => (190f - 70f * t, 0.2f, 0.8f * (1f - t)));
        return sound;
    }

    // He wants to scream and has no air for it.
    static float[] Chokes()
    {
        float[] sound = Empty(1.7f);
        float at = 0f;
        for (int k = 0; k < 5; k++, at += R(0.24f, 0.33f))
        {
            float size = 1f - 0.14f * k, high = R(150f, 200f);
            HookSound.Voice(sound, at, 0.17f, 1f, t => (high * (1f - 0.35f * t), 0.1f, size * Hump(Mathf.Sqrt(t))));
            Burst(sound, at + 0.16f, R(500f, 750f), 3f, 80f, 0.7f * size);
            Hiss(sound, at + 0.05f, 0.14f, t => (1900f, 3f, 0.25f * size * Hump(t)));
        }
        Lay(sound, 0.35f, Read("Burble"), 0.12f, 0.75f, _ => 0.85f, t => 0.5f * Hump(t));
        return sound;
    }

    // In at one side and out at the other: the ribs first, then everything behind them, then the drops.
    static float[] Through()
    {
        float[] sound = Empty(1.1f);
        Snap(sound, 0f, "Wet break 3", 0, 0.3f, 0.85f, 1f);
        Snap(sound, 0.018f, "Deep break 6", 0, 0.22f, 0.8f, 0.9f);
        Snap(sound, 0.05f, "Wet break 1", 1, 0.2f, 0.95f, 0.7f);
        Bone(sound, 0f, 132f, 1.4f);
        Bone(sound, 0.03f, 176f, 0.9f);
        Thud(sound, 0f, 54f, 13f, 1.2f);
        Lay(sound, 0.02f, Read("Paper ripped"), 0.16f, 0.3f, _ => 0.5f, t => 0.7f * (1f - t));
        Lay(sound, 0.05f, Read("Mud 4"), 0f, 0.45f, _ => 0.7f, t => 0.9f * (1f - t));
        Lay(sound, 0.1f, Read("Splash 7"), 0f, 0.5f, _ => 0.75f, t => 0.6f * (1f - t));
        for (int k = 0; k < 6; k++) Burst(sound, 0.4f + 0.1f * k + R(0f, 0.05f), R(700f, 1300f), 2.5f, 110f, R(0.15f, 0.35f));
        return sound;
    }

    // It holds on to the arm, stretches, and lets go in one slap.
    static float[] Leaves()
    {
        const float gone = 0.36f;
        float[] sound = Empty(0.9f);
        TortureSound.Sticky(sound, 0f, gone, 0.65f, 1.1f);
        Lay(sound, 0f, Read("Slime 2"), 0.08f, gone, _ => 0.7f, t => 0.5f + 0.7f * t);
        Rub(sound, 0.05f, gone - 0.05f, Plank, t => (60f + 120f * t, 0.5f * t), 0.5f, 0.5f);
        Glide(sound, gone, 210f, 90f, 0.06f, 22f, 1.1f);
        Burst(sound, gone, 620f, 0.8f, 50f, 1.4f);
        Lay(sound, gone, Read("Splash 7"), 0f, 0.4f, _ => 0.9f, t => 0.8f * (1f - t));
        return sound;
    }

    // Seven of them, out of the floor and around his legs.
    static float[] Hands()
    {
        float[] sound = Empty(1.2f);
        for (int k = 0; k < 7; k++)
        {
            float at = Mathf.Pow(k / 7f, 0.8f) * 0.55f, size = R(0.6f, 1f);
            Burst(sound, at, R(380f, 620f), 0.8f, 50f, 1.2f * size);
            Thud(sound, at, R(95f, 135f), 30f, 0.5f * size);
            for (int n = 0; n < 4; n++) Burst(sound, at + 0.018f * n + R(0f, 0.008f), R(1900f, 3000f), 2.5f, 140f, 0.6f * size);
        }
        Lay(sound, 0.1f, Read("Cloth rubbed 2"), 0.1f, 0.95f, _ => 0.75f, t => 0.7f * Hump(t));
        TortureSound.Sticky(sound, 0.15f, 0.8f, 0.6f, 0.5f);
        return sound;
    }

    // The dark shuts over him. After that only what comes up.
    static float[] Sinks()
    {
        float[] sound = Empty(1.8f);
        Glide(sound, 0f, 175f, 48f, 0.22f, 7f, 1.5f);
        Thud(sound, 0.02f, 46f, 9f, 0.9f);
        Lay(sound, 0f, Read("Mud 2"), 0f, 0.6f, _ => 0.6f, t => 1.1f * (1f - t));
        Lay(sound, 0.05f, Read("Slime 9"), 0.1f, 0.6f, _ => 0.6f, t => 0.8f * (1f - t));
        float at = 0.4f, gap = 0.06f;
        for (int k = 0; k < 11; k++, at += gap, gap *= 1.16f)
        {
            float tone = R(110f, 240f);
            Glide(sound, at, tone, tone * R(1.6f, 2.2f), 0.09f, 24f, 0.6f * (1f - k / 14f));
        }
        return sound;
    }

    // Two rows of teeth, not at the same moment, and what they find between them.
    static float[] Bites()
    {
        float[] sound = Empty(0.9f);
        foreach ((float at, float loud) in new[] { (0f, 1f), (0.035f, 0.8f) })
        {
            for (int n = 0; n < 5; n++) Burst(sound, at + R(0f, 0.012f), R(1300f, 2500f), 5f, 150f, 0.8f * loud);
            Bone(sound, at, R(120f, 150f), 1.3f * loud);
        }
        Snap(sound, 0.02f, "Wet break 7", 0, 0.3f, 0.75f, 1f);
        Snap(sound, 0.07f, "Deep break 7", 0, 0.25f, 0.75f, 0.9f);
        Snap(sound, 0.15f, "Wet break 4", 1, 0.2f, 0.85f, 0.6f);
        Thud(sound, 0f, 60f, 15f, 1f);
        Lay(sound, 0.08f, Read("Mud 4"), 0f, 0.5f, _ => 0.65f, t => 0.8f * (1f - t));
        TortureSound.Sticky(sound, 0.2f, 0.5f, 0.6f, 0.5f);
        return sound;
    }

    // From one side to the other in his jaw: cloth, limbs that come after, and something that gives a little more every time.
    static float[] Shakes(int turn)
    {
        float[] sound = Empty(0.6f);
        Hiss(sound, 0f, 0.3f, t => (350f + 700f * Hump(t), 1f, 0.9f * Hump(t)));
        Lay(sound, 0f, Read($"Cloth {turn}"), 0.08f, 0.4f, _ => 0.9f, t => 0.7f * (1f - t));
        Snap(sound, 0.14f, "Wet break 8", turn - 1, 0.2f, 0.85f, 0.6f);
        Bone(sound, 0.14f, R(150f, 190f), 0.5f);
        Lay(sound, 0.12f, Read("Paper ripped"), 0.16f, 0.25f, _ => 0.55f, t => 0.4f * (1f - t));
        Thud(sound, 0.24f, R(80f, 100f), 24f, 0.6f);
        return sound;
    }

    static float[] Throws()
    {
        float[] sound = Empty(0.8f);
        Hiss(sound, 0f, 0.6f, t => (300f + 1500f * Hump(Mathf.Sqrt(t)), 1.1f, 1.4f * Hump(Mathf.Sqrt(t))));
        Hiss(sound, 0f, 0.5f, t => (130f + 60f * t, 1f, 0.9f * Hump(t)));
        Lay(sound, 0f, Read("Cloth 3"), 0.08f, 0.45f, _ => 0.8f, t => 0.9f * (1f - t));
        return sound;
    }

    // What was still in him goes out by itself, and rattles.
    static float[] LastBreath()
    {
        float[] sound = Empty(1.8f);
        Hiss(sound, 0f, 1.6f, t => (820f - 420f * t, 1.3f, 0.7f * Mathf.Clamp01(t * 12f) * Mathf.Pow(1f - t, 1.3f)));
        HookSound.Voice(sound, 0f, 0.75f, 0.9f, t => (118f - 52f * t, 0.15f, 0.7f * Mathf.Clamp01(t * 10f) * Mathf.Pow(1f - t, 1.4f)));
        Lay(sound, 0.25f, Read("Burble"), 0.12f, 1.1f, t => 0.75f - 0.15f * t, t => 0.55f * Hump(t));
        for (int k = 0; k < 5; k++) Burst(sound, 0.9f + 0.13f * k + 0.02f * k * k, R(300f, 420f), 4f, 70f, 0.4f - 0.06f * k);
        return sound;
    }

    // Nobody in him any more: he does not catch himself. The trunk, an arm, the head.
    static float[] Falls(int turn)
    {
        float[] sound = Empty(1f);
        float head = 0.19f + 0.03f * turn;
        foreach ((float at, float tone, float loud) in new[] { (0f, 52f, 1f), (0.11f + 0.03f * turn, 96f, 0.45f), (head, 128f, 0.5f) })
        {
            Thud(sound, at, tone * R(0.95f, 1.05f), 17f, loud);
            Lay(sound, at, Read($"Cloth lands {turn}"), 0f, 0.35f, _ => 0.75f, t => 0.9f * loud * (1f - t));
        }
        Burst(sound, head, 640f, 2.5f, 75f, 0.5f);
        Lay(sound, 0.02f, Read("Splash 7"), 0f, 0.5f, _ => 0.8f, t => 0.45f * (1f - t));
        return sound;
    }
}
