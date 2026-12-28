using UnityEditor;
using UnityEngine;
using static SoundKit;
using static TurnSound;

// The mouth over the door of the throne room: something the size of a cow behind clenched teeth. Where they are heard: ToothMouth, ToothAct.
public static class MouthSound
{
    [MenuItem("Hotel/Night/Mouth sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Teeth click", 0.45f, () => InRoom(Clicks(), 0.8f, 0.6f, 0.12f));
        batch.Short("Mouth takes tooth", 0.8f, () => InRoom(Takes(), 1.4f, 0.8f, 0.14f));
        batch.Short("Mouth tastes", 0.6f, () => InRoom(Tastes(), 2f, 0.6f, 0.1f));
        batch.Four("Mouth grinds", 0.85f, () => Close(Grinds(), 1.1f));
        batch.Short("Mouth swallows", 0.7f, () => InRoom(Swallows(), 1.5f, 0.9f, 0.14f));
        batch.Short("Mouth yawns", 0.85f, () => InRoom(Yawns(), 3.6f, 1.6f, 0.22f));
        batch.Short("Mouth tears", 0.95f, () => Close(Tears(), 1.9f));
        batch.Short("Mouth sighs", 0.55f, () => InRoom(Sighs(), 2.4f, 1.2f, 0.16f));
        batch.Short("Mouth snaps", 0.95f, () => InRoom(Snaps(), 1.6f, 1.2f, 0.18f));
        batch.Short("Mouth breathes", 0.4f, () => InRoom(Breathes(), 4.3f, 0.4f, 0.06f));
        batch.Four("Mouth drips", 0.4f, () => InRoom(TortureSound.Thick(), 0.9f, 0.9f, 0.2f));
        return batch.Report;
    }

    // Gold against enamel.
    static float[] Clicks()
    {
        float[] sound = Empty(0.5f);
        Iron(sound, 0f, 1350f, 34f, 0.5f);
        Bone(sound, 0.002f, 330f, 0.7f);
        Iron(sound, 0.11f, 1480f, 40f, 0.25f);
        Bone(sound, 0.112f, 360f, 0.35f);
        return sound;
    }

    // Through the gum, onto the bone, and the gum shuts around it.
    static float[] Takes()
    {
        float[] sound = Empty(1f);
        Lay(sound, 0f, Read("Slime 2"), 0f, 0.4f, _ => 0.75f, _ => 0.7f);
        TortureSound.Sticky(sound, 0f, 0.22f, 0.7f, 0.5f);
        Snap(sound, 0.13f, "Deep break 1", 0, 0.25f, 0.7f, 0.9f);
        Bone(sound, 0.13f, 150f, 1f);
        Thud(sound, 0.13f, 62f, 12f, 0.9f);
        Iron(sound, 0.135f, 980f, 16f, 0.25f);
        Lay(sound, 0.25f, Read("Slime 9"), 0f, 0.6f, _ => 0.6f, t => 0.6f * (1f - t));
        return sound;
    }

    static float[] Tastes()
    {
        float[] sound = Empty(1.7f);
        string[] wet = { "Slime 3", "Mud 4", "Slime 9", "Slime 2" };
        for (int k = 0; k < 5; k++)
        {
            float at = 0.05f + k * 0.29f + R(-0.03f, 0.03f), speed = R(0.62f, 0.85f);
            Lay(sound, at, Read(wet[k % wet.Length]), 0f, R(0.3f, 0.45f), t => speed * (0.8f + 0.5f * t), t => Hump(t));
            TortureSound.Sticky(sound, at + 0.1f, 0.2f, R(0.6f, 0.9f), 0.35f);
        }
        // It hums while it does that: it likes it.
        HookSound.Voice(sound, 0.5f, 1.1f, 0.5f, t => (52f + 9f * Mathf.Sin(t * 7f), 0.05f, 0.5f * Hump(t)));
        return sound;
    }

    // Teeth as large as bricks: a crunch, the wood that breaks between them, and enamel that shrieks over enamel.
    public static float[] Grinds()
    {
        float[] sound = Empty(0.9f);
        Thud(sound, 0f, R(52f, 62f), 14f, 0.8f);
        Bone(sound, 0f, R(130f, 170f), 0.9f);
        Snap(sound, 0.01f, $"Deep break {(R(0f, 1f) < 0.5f ? 3 : 7)}", 0, 0.3f, R(0.55f, 0.7f), 0.9f);
        for (int k = 0; k < 7; k++) Snap(sound, 0.05f + R(0f, 0.4f), k % 2 == 0 ? "Wet break 7" : "Deep break 9", k, 0.12f, R(0.6f, 1f), R(0.2f, 0.55f));
        Drag(sound, 0.05f, 0.5f, 165f, 0.5f, t => Hump(Mathf.Sqrt(t)), 1.1f);
        Rub(sound, 0.08f, 0.42f, Plank, t => (30f + 50f * t, Hump(t)), R(1.1f, 1.4f), 0.45f);
        Rub(sound, 0.12f, 0.36f, Hinge, t => (130f + 60f * Mathf.Sin(t * 9f), 0.5f * Hump(t)), R(1.6f, 1.9f), 0.12f);
        Lay(sound, 0.4f, Read("Mud 2"), 0f, 0.4f, _ => 0.7f, t => 0.6f * (1f - t));
        return sound;
    }

    public static float[] Swallows()
    {
        float[] sound = Empty(1.1f);
        Glide(sound, 0.05f, 150f, 62f, 0.3f, 7f, 0.8f);
        Glide(sound, 0.32f, 90f, 210f, 0.14f, 13f, 0.7f);
        Lay(sound, 0f, Read("Burble"), 0.1f, 0.8f, t => 0.45f + 0.25f * t, t => 0.8f * Hump(Mathf.Sqrt(t)));
        TortureSound.Sticky(sound, 0.1f, 0.4f, 0.5f, 0.4f);
        Thud(sound, 0.42f, 46f, 9f, 0.6f);
        return sound;
    }

    // In first, further than lungs go, and then all of it out at the moment that it tears.
    static float[] Yawns()
    {
        const float tears = ToothTimes.Tears - ToothTimes.Yawns;
        float[] sound = Empty(3f);
        Hiss(sound, 0f, tears, t => (260f + 620f * t * t, 1.4f, 0.75f * Mathf.Pow(t, 0.7f) * Mathf.Clamp01((1f - t) * 14f)));
        HookSound.Voice(sound, 0.05f, tears, 0.9f, t => (44f + 34f * t * t, 0.3f + 0.6f * t, 0.6f * Mathf.Pow(t, 1.4f) * Mathf.Clamp01((1f - t) * 12f)));
        HookSound.Voice(sound, tears, 1.9f, 0.95f, t => (86f * Mathf.Lerp(1f, 0.42f, Mathf.Pow(t, 0.7f)), 1f - 0.7f * t, 1.3f * Mathf.Clamp01(t * 18f) * Mathf.Pow(1f - t, 0.9f)));
        HookSound.Voice(sound, tears, 1.7f, 0.8f, t => (131f * Mathf.Lerp(1f, 0.45f, Mathf.Pow(t, 0.7f)), 1f - 0.6f * t, 0.6f * Mathf.Clamp01(t * 14f) * Mathf.Pow(1f - t, 1.2f)));
        Lay(sound, tears, Read("Big roar"), 0f, 2.1f, t => Mathf.Lerp(0.72f, 0.5f, t), t => 0.55f * Mathf.Pow(1f - t, 0.8f));
        Hiss(sound, tears, 2.1f, t => (900f - 600f * t, 0.9f, 0.6f * Mathf.Clamp01(t * 20f) * Mathf.Pow(1f - t, 1.5f)));
        return sound;
    }

    // Flesh first, then the door.
    static float[] Tears()
    {
        float[] sound = Empty(1.6f);
        Lay(sound, 0f, Read("Paper ripped"), 0f, 0.8f, t => 0.42f + 0.25f * t, _ => 0.9f);
        Lay(sound, 0.02f, Read("Wet break 1"), 0f, 0.9f, _ => 0.6f, _ => 0.8f);
        TortureSound.Sticky(sound, 0f, 0.6f, 0.8f, 0.7f);
        for (int k = 0; k < 6; k++) Snap(sound, 0.03f + 0.07f * k + R(0f, 0.03f), k % 2 == 0 ? "Wet break 7" : "Deep break 1", k, 0.2f, R(0.55f, 0.8f), 0.8f - 0.08f * k);
        Bone(sound, 0.16f, 95f, 1.3f);
        Thud(sound, 0.16f, 44f, 7f, 1.3f);
        Rub(sound, 0.1f, 0.7f, Plank, t => (95f - 60f * t, 1f - t), 0.6f, 0.9f);
        Lay(sound, 0.75f, Read("Splash 7"), 0f, 0.7f, _ => 0.7f, t => 0.5f * (1f - t));
        return sound;
    }

    static float[] Sighs()
    {
        float[] sound = Empty(2f);
        Hiss(sound, 0f, 1.8f, t => (620f - 330f * t, 1.1f, 0.6f * Mathf.Clamp01(t * 6f) * Mathf.Pow(1f - t, 1.1f)));
        HookSound.Voice(sound, 0.05f, 1.5f, 0.8f, t => (58f - 18f * t, 0.6f - 0.5f * t, 0.45f * Hump(Mathf.Sqrt(t))));
        Lay(sound, 0.2f, Read("Burble"), 0f, 1.2f, _ => 0.5f, t => 0.3f * Hump(t));
        return sound;
    }

    static float[] Snaps()
    {
        float[] sound = Empty(1.2f);
        for (int k = 0; k < 3; k++) Bone(sound, 0.012f * k, 120f + 45f * k, 1.1f - 0.25f * k);
        Thud(sound, 0f, 50f, 9f, 1.3f);
        Snap(sound, 0f, "Deep break 3", 0, 0.3f, 0.6f, 0.9f);
        Lay(sound, 0.03f, Read("Mud 2"), 0f, 0.6f, _ => 0.6f, t => 0.7f * (1f - t));
        return sound;
    }

    // Goes round: silent at both ends.
    public static float[] Breathes()
    {
        float[] sound = Empty(4.1f);
        Hiss(sound, 0.1f, 1.6f, t => (420f + 260f * t, 1.7f, 0.5f * Mathf.Pow(Hump(t), 1.4f)));
        Hiss(sound, 1.95f, 2f, t => (560f - 260f * t, 1.3f, 0.6f * Mathf.Pow(Hump(Mathf.Sqrt(t)), 1.3f)));
        Lay(sound, 0.25f, Read("Snore"), 0f, 1.3f, _ => 0.6f, t => 0.3f * Hump(t));
        Lay(sound, 2f, Read("Snore"), 0.1f, 1.7f, _ => 0.42f, t => 0.35f * Hump(t));
        for (int k = 0; k < 7; k++) Glide(sound, R(0.4f, 3.6f), R(200f, 420f), R(500f, 800f), 0.02f, 90f, 0.09f);
        return sound;
    }
}
