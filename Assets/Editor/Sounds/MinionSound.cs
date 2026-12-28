using UnityEditor;
using UnityEngine;
using static SoundKit;

// The minion and his hole: wet tearing, a dry little laugh, bare feet with nails and a squeal when he has to let go.
public static class MinionSound
{
    [MenuItem("Hotel/Night/Minion sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Portal opens", 0.85f, () => InRoom(Opens(), 2.2f, 1.4f, 0.16f));
        batch.Short("Portal shuts", 0.8f, () => InRoom(Shuts(), 1.3f, 1.2f, 0.14f));
        batch.Four("Minion giggles", 0.6f, () => InRoom(Giggle(), 1.4f, 1f, 0.14f));
        batch.Short("Minion runs", 0.5f, () => Runs());
        batch.Short("Minion squeals", 0.85f, () => InRoom(Squeal(), 1.5f, 1.2f, 0.14f));
        return batch.Report;
    }

    static void Lay(float[] sound, float at, string name, float start, float length, float speed, System.Func<float, float> size) => TurnSound.Lay(sound, at, TurnSound.Read(name), start, length, _ => speed, size);

    // It pulls at the floor, gives way in three jerks and stays open with a breath out of it.
    static float[] Opens()
    {
        float[] sound = Empty(1.9f);
        Hiss(sound, 0f, 1.8f, t => (160f + 420f * t, 1f, 0.9f * Hump(Mathf.Sqrt(t))));
        Drag(sound, 0f, 1.2f, 62f, 0.15f, t => t, 1.6f);
        foreach ((float at, float loud) in new[] { (0.12f, 0.45f), (0.55f, 0.7f), (0.98f, 1.1f) })
        {
            Lay(sound, at, "Paper ripped", 0f, 0.5f, R(0.42f, 0.55f), t => loud * (1f - t));
            Lay(sound, at + 0.02f, "Wet break " + (int)R(1f, 4.99f), 0f, 0.5f, R(0.6f, 0.75f), t => loud * (1f - t));
            Burst(sound, at, R(60f, 80f), 0.7f, 14f, 1.8f * loud);
        }
        Lay(sound, 0.9f, "Slime 9", 0f, 0.9f, 0.6f, t => 0.8f * (1f - t));
        return sound;
    }

    // Everything is sucked back, and then two wet edges hit each other.
    static float[] Shuts()
    {
        float[] sound = Empty(1f);
        Hiss(sound, 0f, 0.36f, t => (300f + 1500f * t * t, 1.2f, 1.6f * t * t));
        Lay(sound, 0.05f, "Slime 3", 0f, 0.35f, 1.1f, t => 0.7f * t);
        Lay(sound, 0.35f, "Wet break 7", 0f, 0.5f, 0.7f, t => 1.1f * (1f - t));
        Lay(sound, 0.36f, "Mud 4", 0f, 0.4f, 0.75f, t => 0.8f * (1f - t));
        Burst(sound, 0.35f, 68f, 0.7f, 16f, 2.6f);
        return sound;
    }

    // A small throat, squeezed, that lets go of its breath in bits. Every bit is lower than the one before, and he breathes in at the end.
    static float[] Giggle()
    {
        float[] sound = Empty(1.2f);
        int count = (int)R(5f, 8.99f);
        float at = 0.01f, tone = R(300f, 390f), gap = R(0.085f, 0.115f);
        for (int k = 0; k < count; k++)
        {
            float length = gap * R(0.6f, 0.75f), size = Mathf.Lerp(1f, 0.5f, k / (float)count) * R(0.8f, 1.1f);
            float[] bit = Empty(length);
            DemonSound.Throat(bit, tone * R(0.93f, 1.1f), 0.95f, 1f);
            for (int i = 0; i < bit.Length; i++) sound[(int)(at * Rate) + i] += bit[i] * size * Hump(i / (float)bit.Length);
            Hiss(sound, at, length * 1.3f, t => (2300f, 1f, 0.5f * size * (1f - t)));
            at += gap * R(0.92f, 1.1f);
            tone *= 0.95f;
        }
        Hiss(sound, at + 0.03f, 0.2f, t => (1300f + 1500f * t, 2f, 0.4f * Hump(t)));
        return sound;
    }

    // Eleven steps a second, and it goes round without a seam.
    static Track Runs()
    {
        const int steps = 26;
        const float apart = 0.09f;
        var loop = new Track(steps * apart);
        Happen(loop, 0.6f, 1f, 0.1f, all =>
        {
            for (int k = 0; k < steps; k++)
            {
                float[] step = Empty(0.2f);
                bool isHand = k % 4 == 3;
                Lay(step, 0f, $"Shoe stone {k % 6 + 1}", 0f, 0.12f, R(1.25f, 1.5f), t => 0.5f * (1f - t));
                Lay(step, 0f, "Shoe mud", 0f, 0.1f, R(1.4f, 1.7f), t => 0.45f * (1f - t));
                Burst(step, 0f, R(120f, 170f), 0.7f, 60f, 0.7f);
                for (int n = 0; n < 3; n++) Burst(step, 0.012f + n * 0.009f + R(0f, 0.004f), R(2200f, 3600f), 1.6f, 330f, R(0.4f, 0.9f));
                all.Add(k * apart + R(0f, 0.012f), step, (isHand ? 0.55f : 0.9f) * R(0.8f, 1.1f), k % 2 == 0 ? -0.15f : 0.15f);
            }
        });
        return loop;
    }

    static float[] Squeal()
    {
        float[] sound = Empty(1.1f);
        TurnSound.Lay(sound, 0f, TurnSound.Read("Beast screams"), 0.01f, 0.95f, t => 1.9f - 0.7f * t, t => 1.1f * (1f - t * t));
        TurnSound.Lay(sound, 0.01f, TurnSound.Read("Woman screams"), 0.7f, 0.8f, t => 1.65f - 0.6f * t, t => 0.6f * (1f - t));
        float[] throat = Empty(0.8f);
        DemonSound.Throat(throat, 520f, 1f, 0.5f);
        for (int i = 0; i < throat.Length; i++) sound[i] += throat[i] * (1f - i / (float)throat.Length);
        return sound;
    }
}
