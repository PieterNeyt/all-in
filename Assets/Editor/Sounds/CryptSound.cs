using UnityEditor;
using UnityEngine;
using static SoundKit;

// Guests who sleep, and the bell of whoever wakes one of them.
public static class CryptSound
{
    [MenuItem("Hotel/Parts/Crypt sounds")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Crypt bell", 0.85f, () => InRoom(Bell(), 4.5f, 3.2f, 0.3f));
        batch.Four("Crypt snore", 0.5f, () => InRoom(Snore(), 3f, 2f, 0.25f));
        batch.Four("Vampire sniffs", 0.6f, () => InRoom(Sniffs(), 1.6f, 1.2f, 0.12f));
        batch.Short("Vampire sits up", 0.7f, () => InRoom(SitsUp(), 1.8f, 1.6f, 0.2f));
        batch.Short("Vampire wakes", 0.9f, () => InRoom(Wakes(), 3.4f, 2.2f, 0.2f));
        batch.Four("Vampire hisses", 0.85f, () => InRoom(Hisses(1f), 1.7f, 1.8f, 0.18f));
        batch.Four("Vampire burns", 0.9f, () => InRoom(Burns(), 1.6f, 1.8f, 0.18f));
        batch.Four("Vampire bites", 0.92f, () => InRoom(Bites(), 1.9f, 1.2f, 0.1f));
        batch.Four("Vampire steps", 0.45f, () => InRoom(Steps(), 0.5f, 0.9f, 0.14f));
        batch.Four("Vampire scratches", 0.5f, () => InRoom(Scratches(), 1.5f, 1f, 0.14f));
        batch.Four("Coffin lid falls", 0.9f, () => InRoom(LidFalls(), 1.8f, 2f, 0.22f));
        batch.Four("Coffin lid opens", 0.75f, () => InRoom(LidOpens(), 1.6f, 1.8f, 0.2f));
        batch.Four("Coffin bangs", 0.85f, () => InRoom(Knocks(), 1.2f, 1.8f, 0.2f));
        return batch.Report;
    }

    // ---- When they wake up

    static void Lay(float[] sound, float at, string name, float start, float length, float speed, System.Func<float, float> size) => TurnSound.Lay(sound, at, TurnSound.Read(name), start, length, _ => speed, size);

    // Three breaths in, through a nose that has been shut for a hundred years, and one out.
    static float[] Sniffs()
    {
        float[] sound = Empty(1.3f);
        float tone = R(1500f, 1900f);
        for (int i = 0; i < 3; i++)
        {
            float at = 0.02f + i * 0.28f, up = tone * (1f + 0.14f * i);
            Hiss(sound, at, 0.21f, t => (Mathf.Lerp(up * 0.7f, up * 1.5f, t), 1.6f, 0.9f * t * Hump(Mathf.Pow(t, 0.7f))));
            Hiss(sound, at, 0.21f, t => (420f + 200f * t, 3f, 0.7f * Hump(t)));
        }
        Hiss(sound, 0.86f, 0.42f, t => (Mathf.Lerp(700f, 330f, t), 1.2f, 0.4f * Hump(Mathf.Sqrt(t))));
        return sound;
    }

    // Straw, dry cloth, and a back that was not used to it any more.
    static float[] SitsUp()
    {
        float[] sound = Empty(1f);
        Lay(sound, 0f, "Cloth 3", 0.05f, 0.5f, 0.8f, t => 0.9f * (1f - t));
        Drag(sound, 0f, 0.5f, 240f, 0.6f, Hump, 0.5f);
        float at = 0.1f;
        for (int i = 0; i < 7; i++)
        {
            TurnSound.Bone(sound, at, R(150f, 260f), R(0.25f, 0.6f));
            at += R(0.03f, 0.1f);
        }
        return sound;
    }

    // The crack of a whole back, air that goes into empty lungs, and then all of it out again at you.
    static float[] Wakes()
    {
        float[] sound = Empty(2.6f);
        TurnSound.Snap(sound, 0.02f, "Deep break 9", 0, 0.3f, 0.7f, 1f);
        float at = 0.06f;
        for (int i = 0; i < 9; i++)
        {
            TurnSound.Bone(sound, at, R(110f, 230f), R(0.4f, 0.9f));
            at += R(0.025f, 0.08f);
        }
        Hiss(sound, 0.2f, 0.7f, t => (Mathf.Lerp(500f, 2100f, t), 1.8f, 0.85f * t));
        float[] hiss = Hisses(0.8f);
        for (int i = 0; i < hiss.Length && i + (int)(0.95f * Rate) < sound.Length; i++) sound[i + (int)(0.95f * Rate)] += hiss[i] * 1.3f;
        return sound;
    }

    // A cat of two metres: air through teeth, with a rattle of a dry throat below it. No voice.
    static float[] Hisses(float speed)
    {
        float[] sound = Empty(1.25f / speed);
        float high = R(3000f, 3800f), low = R(62f, 84f) * speed;
        Hiss(sound, 0f, 1.15f / speed, t => (high * (1.15f - 0.4f * t), 1.1f, 1.1f * Mathf.Clamp01(t * 14f) * Mathf.Pow(1f - t, 0.8f)));
        Hiss(sound, 0f, 1f / speed, t => (1150f - 300f * t, 2.4f, 0.8f * Mathf.Clamp01(t * 10f) * (1f - t)));
        Lay(sound, 0f, "Beast screams", 0.05f, 0.9f, 0.62f * speed, t => 0.5f * Mathf.Clamp01(t * 8f) * (1f - t));
        float flap = 0f;
        var throat = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)sound.Length;
            flap = (flap + low * (1f - 0.35f * t) / Rate) % 1f;
            throat.Pass(Mathf.Exp(-flap * 9f) * (0.6f + 0.4f * R(-1f, 1f)), 340f, 2.2f);
            sound[i] += throat.Band * 1.1f * Mathf.Clamp01(t * 12f) * (1f - t);
        }
        return sound;
    }

    static float[] Burns()
    {
        float[] sound = Empty(1.2f);
        TurnSound.Lay(sound, 0f, TurnSound.Read("Beast screams"), 0.02f, 0.9f, t => 1.5f - 0.5f * t, t => 0.9f * (1f - t * t));
        Hiss(sound, 0f, 1.1f, t => (4200f - 1600f * t, 1f, 0.9f * Mathf.Clamp01(t * 25f) * (1f - t)));
        for (int i = 0; i < 14; i++) Burst(sound, R(0.05f, 1f), R(2500f, 5200f), 3f, 300f, R(0.1f, 0.4f));
        return sound;
    }

    // Two teeth through skin, a mouth that shuts on it, and three swallows.
    static float[] Bites()
    {
        float[] sound = Empty(1.4f);
        Burst(sound, 0f, 75f, 0.7f, 16f, 2.4f);
        Lay(sound, 0f, "Wet break " + (int)R(1f, 4.99f), 0f, 0.4f, R(0.75f, 0.95f), t => 1.2f * (1f - t));
        TurnSound.Bone(sound, 0.015f, R(170f, 220f), 0.7f);
        Lay(sound, 0.04f, "Slime 9", 0f, 0.6f, 0.8f, t => 0.7f * (1f - t));
        for (int i = 0; i < 3; i++)
        {
            float at = 0.36f + i * R(0.27f, 0.32f);
            Hiss(sound, at, 0.13f, t => (480f + 700f * t, 2.4f, 0.55f * Hump(t)));
            Glide(sound, at + 0.12f, 190f, 95f, 0.09f, 26f, 0.7f);
            Lay(sound, at + 0.1f, "Mud 4", 0f, 0.18f, R(1f, 1.3f), t => 0.45f * (1f - t));
        }
        return sound;
    }

    // Bare skin like leather, and a nail that comes just after it.
    static float[] Steps()
    {
        float[] sound = Empty(0.28f);
        Burst(sound, 0f, R(130f, 170f), 0.8f, 55f, 0.9f);
        Hiss(sound, 0f, 0.09f, t => (900f, 0.9f, 0.4f * (1f - t)));
        for (int i = 0; i < 3; i++) Burst(sound, 0.02f + 0.014f * i + R(0f, 0.005f), R(2100f, 3300f), 1.8f, 260f, R(0.3f, 0.7f));
        return sound;
    }

    static float[] Scratches()
    {
        float[] sound = Empty(1.1f);
        for (int nail = 0; nail < 4; nail++)
        {
            float pitch = R(0.8f, 1.35f), length = R(0.6f, 0.85f);
            Rub(sound, 0.03f + nail * 0.035f, length, Plank, t => (Mathf.Lerp(130f, 60f, t), 0.6f * Hump(Mathf.Sqrt(t))), pitch, 0.5f);
            Hiss(sound, 0.03f + nail * 0.035f, length, t => (2600f * pitch, 2f, 0.16f * Hump(t)));
        }
        return sound;
    }

    static float[] LidFalls()
    {
        float[] sound = Empty(1.2f);
        Rub(sound, 0f, 0.3f, Hinge, t => (60f + 160f * t, 0.5f * t), 0.8f, 0.5f);
        Hiss(sound, 0.1f, 0.25f, t => (260f + 300f * t, 1f, 0.5f * t));
        Thud(sound, 0.36f, R(66f, 78f), 9f, 1.6f);
        Burst(sound, 0.36f, 700f, 1f, 60f, 1.1f);
        Thud(sound, 0.36f + R(0.1f, 0.13f), 92f, 14f, 0.45f);
        Hiss(sound, 0.37f, 0.4f, t => (520f, 0.7f, 0.35f * (1f - t)));
        return sound;
    }

    static float[] LidOpens()
    {
        float[] sound = Empty(1.1f);
        Thud(sound, 0f, R(80f, 95f), 12f, 1f);
        Rub(sound, 0.02f, 0.45f, Hinge, t => (170f - 90f * t, 0.9f * Hump(Mathf.Sqrt(t))), 0.75f, 0.9f);
        Thud(sound, 0.5f, 120f, 18f, 0.6f);
        return sound;
    }

    // From below: two fists, and once in a while all of him.
    static float[] Knocks()
    {
        float[] sound = Empty(0.8f);
        int count = (int)R(1f, 3.99f);
        for (int i = 0; i < count; i++)
        {
            float at = 0.01f + i * R(0.11f, 0.16f);
            Thud(sound, at, R(88f, 112f), 16f, R(0.7f, 1.1f));
            Rub(sound, at, 0.08f, Hinge, t => (220f, 0.5f * (1f - t)), 1.2f, 0.4f);
        }
        return sound;
    }

    // A servants' bell on a spring: it goes on by itself, faster and weaker.
    static float[] Bell()
    {
        float[] sound = Empty(3.2f);
        float at = 0.01f, tone = R(1480f, 1560f), wait = 0.17f;
        for (int i = 0; i < 13; i++)
        {
            float size = Mathf.Pow(0.8f, i) * R(0.8f, 1f);
            // The hum, the strike, and two that do not agree.
            foreach ((float part, float fall, float loud) in new[] { (0.5f, 2.2f, 0.35f), (1f, 3f, 1f), (1.19f, 4f, 0.5f), (1.51f, 5f, 0.35f), (2.02f, 7f, 0.4f), (2.74f, 11f, 0.25f) }) Ring(sound, at, tone * part, fall, loud * size * 0.3f);
            Burst(sound, at, tone * 2.6f, 2f, 220f, 0.4f * size);
            at += wait * R(0.9f, 1.12f);
            wait *= 0.985f;
        }
        return sound;
    }

    // In through a throat that flutters, a moment of nothing, and out through dry lips.
    static float[] Snore()
    {
        const float inLong = 1.15f, rest = 0.28f, outLong = 0.8f;
        float[] sound = Empty(inLong + rest + outLong + 0.1f);
        float flutter = R(24f, 31f), throat = R(210f, 260f), turn = 0f;
        Filter low = new Filter(), nose = new Filter();
        for (int i = 0; i < (int)(inLong * Rate); i++)
        {
            float t = i / (inLong * Rate);
            turn = (turn + flutter * (1f + 0.25f * t + 0.08f * Mathf.Sin(t * 19f)) / Rate) % 1f;
            // Every flap lets a burst of air through.
            float flap = Mathf.Exp(-turn * 7f), force = Mathf.SmoothStep(0f, 1f, t * 3f) * Mathf.SmoothStep(0f, 1f, (1f - t) * 9f), air = R(-1f, 1f) * (0.25f + flap) + flap * 1.4f;
            low.Pass(air, throat * (1f + 0.2f * t), 2.4f);
            nose.Pass(air, 780f, 3f);
            sound[i] = (low.Band + nose.Band * 0.4f) * force;
        }
        Hiss(sound, inLong + rest, outLong, t => (Mathf.Lerp(900f, 480f, t), 1.3f, 0.32f * Hump(Mathf.Sqrt(t))));
        // The lips let go.
        for (int i = 0; i < 3; i++) Burst(sound, inLong + rest + 0.04f + i * R(0.06f, 0.09f), 340f, 2f, 60f, 0.35f - 0.09f * i);
        return sound;
    }
}
