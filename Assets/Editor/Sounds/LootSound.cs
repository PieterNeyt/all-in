using UnityEditor;
using UnityEngine;
using static SoundKit;

// What falls (recordings, all CC0, see Recorded/LICENCES.md), who carries too much, and the music box that nobody wound up.
public static class LootSound
{
    // E minor, one tooth after the other. 0 is a rest: there a tooth is gone.
    static readonly int[] Tune = { 76, 79, 83, 78, 0, 75, 76, 71, 72, 0, 71, 67, 66, 64, 0, 63 };

    [MenuItem("Hotel/Parts/Loot sounds")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        for (int i = 1; i <= 4; i++)
        {
            int which = i;
            batch.Short($"Loot clangs {i}", 0.5f, () => InRoom(Falls($"Metal falls {which}", 0.88f, 0.35f), 2.2f, 1.6f, 0.2f));
            batch.Short($"Loot thuds {i}", 0.6f, () => InRoom(Falls($"Thing falls {which}", 0.72f, 0.8f), 1.6f, 1.4f, 0.2f));
        }
        batch.Four("Porcelain breaks", 0.5f, () => InRoom(Porcelain(), 2f, 1.8f, 0.25f));
        batch.Four("Strains", 0.22f, () => InRoom(Strain(), 2.4f, 0.6f, 0.1f));
        batch.Four("Loot trembles", 0.2f, () => InRoom(Tremble(), 1.8f, 0.6f, 0.1f));
        batch.Four("Loot whispers", 0.12f, () => InRoom(Whispers(), 3f, 0.7f, 0.12f));
        batch.Four("Loot gnashes", 0.22f, () => InRoom(Gnash(), 1.5f, 0.6f, 0.1f));
        batch.Four("Loot bites", 0.6f, () => InRoom(Bite(), 1.1f, 1f, 0.2f));
        batch.Four("Loot groans", 0.4f, () => InRoom(Groan(), 3.2f, 1.6f, 0.25f));
        batch.Short("Music box plays", 0.3f, () => InRoom(MusicBox(), 7.5f, 2.2f, 0.3f));
        return batch.Report;
    }

    // Rattles in the hand, and a wet lid goes open.
    static float[] Tremble()
    {
        float[] sound = Empty(1.3f);
        float tone = R(1500f, 2300f);
        for (float at = 0.1f; at < 1.1f; at += R(0.028f, 0.045f)) Burst(sound, at, tone * R(0.85f, 1.15f), 4f, 160f, 0.8f * Hump(at / 1.2f));
        TurnSound.Lay(sound, 0f, TurnSound.Read("Slime 9"), 0.1f, 0.25f, _ => 1.5f, _ => 0.35f);
        return sound;
    }

    // Air through a small mouth, faster than anybody speaks: no words.
    static float[] Whispers()
    {
        float[] sound = Empty(2.4f);
        float at = 0f;
        while (at < 2.1f)
        {
            float length = R(0.07f, 0.16f), low = R(700f, 1300f), high = R(2100f, 3600f), size = R(0.5f, 1f) * Mathf.Clamp01((2.4f - at) * 1.5f);
            Hiss(sound, at, length, t => (low, 4f, 0.45f * size * Hump(t)));
            Hiss(sound, at, length, t => (high * (1f - 0.15f * t), 6f, 0.6f * size * Hump(t)));
            if (R(0f, 1f) < 0.5f) Hiss(sound, at, 0.07f, t => (6200f, 1.4f, 0.3f * size * Hump(t)));
            at += length * R(0.8f, 1.1f) + (R(0f, 1f) < 0.18f ? 0.12f : 0f);
        }
        return sound;
    }

    static float[] Gnash()
    {
        float[] sound = Empty(1f);
        for (float at = 0.05f; at < 0.8f; at += R(0.09f, 0.17f)) Click(sound, at, R(0.4f, 0.8f));
        return sound;
    }

    static void Click(float[] sound, float at, float size)
    {
        float tone = R(1700f, 2400f);
        Ring(sound, at, tone, 120f, size * 0.5f);
        Burst(sound, at, tone * 1.4f, 2f, 190f, size);
    }

    // The teeth come together, with something between them.
    static float[] Bite()
    {
        float[] sound = Empty(0.5f);
        TurnSound.Lay(sound, 0f, TurnSound.Read("Wet break 2"), 0f, 0.3f, _ => 1.15f, t => 0.8f * Mathf.Exp(-3f * t));
        Click(sound, 0.01f, 1.6f);
        Click(sound, 0.03f, 1f);
        Thud(sound, 0f, 170f, 30f, 0.7f);
        return sound;
    }

    // Wood and a chest at once, going down.
    static float[] Groan()
    {
        float[] sound = Empty(2.4f);
        var chest = new Filter();
        var throat = new Filter();
        float turn = 0f, beat = 1f, tone = R(62f, 78f);
        for (int i = 0; i < sound.Length; i++)
        {
            float s = i / (float)Rate, t = s / 2.4f;
            turn += tone * (1f + 0.25f * Hump(t * 1.3f) - 0.3f * t) * (1f + 0.03f * Mathf.Sin(s * 31f)) / Rate;
            if (turn >= 1f) (turn, beat) = (turn - 1f, R(0.6f, 1f));
            float raw = beat * Mathf.Exp(-turn * 6f) * (0.7f + 0.3f * R(-1f, 1f));
            chest.Pass(raw, 210f, 2.5f);
            throat.Pass(raw, 380f + 330f * Hump(t), 4f);
            sound[i] = (chest.Band + 1.1f * throat.Band + 0.08f * raw) * Mathf.Clamp01(t * 6f) * Mathf.Clamp01((1f - t) * 2.5f);
        }
        Rub(sound, 0.1f, 2f, Plank, t => (18f + 14f * Hump(t), 0.5f * Hump(t)), 0.7f, 0.25f);
        return sound;
    }

    // Slower is bigger. The weight below it has no tone.
    static float[] Falls(string what, float speed, float weight)
    {
        float[] sound = Empty(1.7f);
        float pace = speed * R(0.95f, 1.05f);
        TurnSound.Lay(sound, 0f, TurnSound.Read(what), 0f, 1.6f, _ => pace, _ => 1f);
        Burst(sound, 0f, 85f, 0.6f, 24f, weight);
        return sound;
    }

    // The crack, then shards that each have a tone of their own and come to rest one after the other.
    static float[] Porcelain()
    {
        float[] sound = Empty(1.5f);
        Burst(sound, 0f, 3200f, 0.7f, 55f, 1.6f);
        Burst(sound, 0f, 900f, 1.1f, 90f, 0.9f);
        Burst(sound, 0.012f, 5200f, 1f, 40f, 0.9f);
        for (int k = 0; k < 16; k++)
        {
            float at = k < 6 ? R(0f, 0.03f) : 0.05f + 0.75f * Mathf.Pow(R(0f, 1f), 1.6f), tone = R(1900f, 5600f), size = R(0.25f, 0.6f) * Mathf.Exp(-at * 3f);
            Ring(sound, at, tone, R(28f, 60f), size);
            Ring(sound, at, tone * 1.71f, R(50f, 90f), size * 0.5f);
            Burst(sound, at, tone, 2f, 220f, size);
        }
        return sound;
    }

    // In through the teeth, held, and out again. Only air: no voice.
    static float[] Strain()
    {
        float[] sound = Empty(2.1f);
        float inhale = R(0.5f, 0.62f), exhale = R(0.8f, 1f), tone = R(620f, 760f);
        Hiss(sound, 0f, inhale, t => (Mathf.Lerp(tone * 1.3f, tone * 2f, t), 1.6f, Hump(t) * 0.55f));
        Hiss(sound, inhale + 0.16f, exhale, t => (Mathf.Lerp(tone * 1.25f, tone * 0.6f, t), 1.3f, Mathf.Clamp01(t * 14f) * Mathf.Pow(1f - t, 1.4f)));
        Hiss(sound, inhale + 0.16f, exhale, t => (Mathf.Lerp(260f, 170f, t), 3.5f, Mathf.Clamp01(t * 10f) * Mathf.Pow(1f - t, 1.2f) * (0.8f + 0.2f * Mathf.Sin(t * 60f)) * 1.1f));
        return sound;
    }

    // The spring runs down: every tooth comes later and a little lower.
    static float[] MusicBox()
    {
        var loop = new Track(7f);
        float at = 0.05f;
        for (int k = 0; k < Tune.Length; k++)
        {
            float tired = k / (float)Tune.Length;
            if (Tune[k] > 0) loop.Add(at, Instruments.Tooth(Tune[k], 1f - 0.025f * tired * tired + R(-0.004f, 0.004f)), R(0.7f, 1f));
            at += Mathf.Lerp(0.27f, 0.62f, tired * tired);
        }
        return loop.Left;
    }
}
