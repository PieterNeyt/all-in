using System;
using UnityEditor;
using UnityEngine;
using static SoundKit;

// The things of Gerald that are used up.
public static class ItemSound
{
    [MenuItem("Hotel/Parts/Item sounds")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Wedge kicked", 0.55f, () => InRoom(Kicked(), 1f, 0.7f, 0.15f));
        batch.Four("Wedge pounds", 0.9f, () => InRoom(Pounds(), 2.6f, 1.8f, 0.3f));
        batch.Short("Wedge slips", 0.6f, () => InRoom(Slips(), 1.6f, 1f, 0.2f));
        batch.Four("Mouse wound", 0.4f, () => InRoom(Wound(), 1.2f, 0.4f, 0.08f));
        batch.Air("Mouse rattles", 0.12f, () => Blow(2f, ear => Rattle()), UnityEngine.AudioClipLoadType.DecompressOnLoad);
        batch.Four("Yarn jumps", 0.35f, () => InRoom(Jumps(), 0.8f, 0.5f, 0.1f));
        batch.Air("Yarn rolls", 0.1f, () => Blow(3f, ear => Rolls()), UnityEngine.AudioClipLoadType.DecompressOnLoad);
        batch.Four("Tonic drunk", 0.5f, () => InRoom(Drunk(), 1.8f, 0.5f, 0.1f));
        batch.Four("Lonely beat", 0.9f, () => InRoom(Lonely(), 2.2f, 1.6f, 0.3f));
        return batch.Report;
    }

    // Two taps of a heel, and it sits.
    static float[] Kicked()
    {
        float[] sound = Empty(0.6f);
        for (int k = 0; k < 2; k++)
        {
            float at = k * 0.17f;
            Thud(sound, at, R(150f, 185f), 34f, 0.6f + 0.3f * k);
            Burst(sound, at, R(900f, 1300f), 3f, 90f, 0.5f);
        }
        Rub(sound, 0.19f, 0.14f, new[] { (620f, 9f, 1f), (1480f, 12f, 0.5f) }, t => (240f, 1f - t), 1f, 0.5f);
        return sound;
    }

    // A shoulder against the whole door: it gives, and jumps back on the wedge.
    static float[] Pounds()
    {
        float[] sound = Empty(1.4f);
        float at = 0f;
        for (int k = 0; k < 3; k++)
        {
            float size = R(0.8f, 1f);
            Thud(sound, at, R(58f, 72f), 14f, size);
            foreach ((float tone, float ring, float loud) in Plank) Ring(sound, at, tone * 0.7f * R(0.96f, 1.04f), ring * 2.6f, loud * 0.7f * size);
            Iron(sound, at + 0.03f, R(420f, 520f), 26f, 0.16f * size);
            Burst(sound, at + 0.06f, R(1500f, 2100f), 5f, 70f, 0.25f);
            at += R(0.3f, 0.42f);
        }
        return sound;
    }

    // Six teeth of a small spring.
    static float[] Wound()
    {
        float[] sound = Empty(0.9f);
        for (int k = 0; k < 6; k++)
        {
            float at = k * 0.09f + R(0f, 0.015f);
            Burst(sound, at, R(2600f, 3400f), 5f, 240f, 0.8f);
            Ring(sound, at, 1450f + 120f * k, 90f, 0.3f);
        }
        return sound;
    }

    // Tin on stone with a gear in it: 14 teeth a second, so that the loop closes.
    static Func<float, float, float> Rattle()
    {
        Filter tin = new Filter(), low = new Filter();
        return (time, noise) =>
        {
            float tooth = time * 14f % 1f, hop = time * 7f % 1f, hit = Mathf.Exp(-tooth * 9f), knock = Mathf.Exp(-hop * 7f);
            tin.Pass(noise * hit, 2700f, 4f);
            low.Pass(noise * knock, 480f, 3f);
            return tin.Band * 0.9f + low.Band * 0.8f + 0.14f * Mathf.Sin(Circle * 1850f * time) * hit;
        };
    }

    static float[] Jumps()
    {
        float[] sound = Empty(0.5f);
        Hiss(sound, 0f, 0.16f, t => (Mathf.Lerp(700f, 1900f, t), 1.4f, Mathf.Sin(t * Mathf.PI) * 0.7f));
        for (int k = 0; k < 3; k++) Thud(sound, 0.2f + k * 0.11f, R(150f, 190f), 40f, 0.6f / (1f + k));
        return sound;
    }

    // Soft, with a bump once a turn.
    static Func<float, float, float> Rolls()
    {
        Filter soft = new Filter(), dull = new Filter();
        return (time, noise) =>
        {
            float bump = Mathf.Exp(-(time * 5f % 1f) * 5f);
            soft.Pass(noise * (0.35f + 0.65f * bump), 420f, 1f);
            dull.Pass(noise * bump, 130f, 2f);
            return soft.Band * 0.6f + dull.Band * 1.4f;
        };
    }

    // As if somebody knocks from inside the wood: a deep one and a shorter one after it.
    static float[] Lonely()
    {
        float[] sound = Empty(0.9f);
        foreach ((float at, float tone, float size) in new[] { (0f, 52f, 1f), (0.17f, 68f, 0.7f) })
        {
            Thud(sound, at, tone * R(0.97f, 1.03f), 11f, size);
            Glide(sound, at, tone * 2.2f, tone * 1.1f, 0.12f, 16f, 0.6f * size);
            Burst(sound, at, 340f, 1.5f, 40f, 0.5f * size);
        }
        return sound;
    }

    // The cork, three swallows, and the first drop on the floor.
    static float[] Drunk()
    {
        float[] sound = Empty(1.7f);
        Glide(sound, 0f, 420f, 1100f, 0.03f, 60f, 0.8f);
        for (int k = 0; k < 3; k++) Glide(sound, 0.3f + k * 0.27f, R(210f, 250f), R(420f, 520f), 0.09f, 22f, 0.6f);
        float[] drop = Drop(R(900f, 1200f));
        int first = (int)(1.3f * Rate);
        for (int i = 0; i < drop.Length && first + i < sound.Length; i++) sound[first + i] += drop[i] * 0.6f;
        return sound;
    }

    // It gives way over the stone, and the wood falls over.
    static float[] Slips()
    {
        float[] sound = Empty(1f);
        Rub(sound, 0f, 0.3f, new[] { (540f, 10f, 1f), (1260f, 14f, 0.6f) }, t => (Mathf.Lerp(120f, 420f, t), 1f), 1f, 0.8f);
        for (int k = 0; k < 4; k++) Burst(sound, 0.34f + k * 0.09f, R(700f, 1100f), 4f, 80f, 0.8f / (1f + k));
        return sound;
    }
}
