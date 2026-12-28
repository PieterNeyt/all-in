using UnityEditor;
using UnityEngine;
using static SoundKit;

// The tricks of the freed Gerald on the way back, and what falls on him.
public static class FinaleSound
{
    [MenuItem("Hotel/Night/Finale sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Lord lifts", 0.7f, () => InRoom(Lifts(), 1.8f, 1.1f, 0.16f));
        batch.Four("Lord hurls", 0.75f, () => InRoom(Hurls(), 1.4f, 1.1f, 0.14f));
        batch.Four("Furniture breaks", 0.9f, () => InRoom(Breaks(), 2.4f, 1.3f, 0.18f));
        batch.Four("Ceiling creaks", 0.75f, () => InRoom(Creaks(), 2.6f, 1.2f, 0.16f));
        batch.Four("Ceiling gives", 0.8f, () => InRoom(Gives(), 1.2f, 1.1f, 0.14f));
        batch.Four("Ceiling falls", 0.95f, () => InRoom(Falls(), 3.6f, 1.6f, 0.22f));
        batch.Four("Chain snaps", 0.7f, () => InRoom(Snaps(), 1.5f, 1.2f, 0.16f));
        batch.Four("Chandelier falls", 0.95f, () => InRoom(Hoop(), 3.4f, 1.5f, 0.2f));
        batch.Four("Cabinet tips", 0.8f, () => InRoom(Tips(), 1.4f, 1f, 0.14f));
        batch.Four("Cabinet falls", 0.98f, () => InRoom(Cabinet(), 3.2f, 1.5f, 0.2f));
        batch.Four("Lamps blown out", 0.8f, () => InRoom(BlownOut(), 2.6f, 1.4f, 0.22f));
        batch.Four("Lord sniffs", 0.6f, () => InRoom(Sniffs(), 1.7f, 0.8f, 0.12f));
        batch.Four("Lord overhead", 0.7f, () => InRoom(Overhead(), 1.1f, 0.9f, 0.2f));
        batch.Four("Lord lands", 0.98f, () => InRoom(Lands(), 2.6f, 1.4f, 0.2f));
        batch.Four("Money falls", 0.6f, () => InRoom(Money(), 1.9f, 0.9f, 0.14f));
        return batch.Report;
    }

    // Wood over stone, and then the weight is off the floor.
    static float[] Lifts()
    {
        float[] sound = Empty(1f);
        Drag(sound, 0f, 0.4f, R(150f, 190f), 0.7f, Hump, 0.8f);
        Rub(sound, 0.25f, 0.5f, Plank, t => (Mathf.Lerp(18f, 40f, t), Hump(t)), R(0.6f, 0.8f), 0.7f);
        Thud(sound, 0.38f, R(80f, 100f), 20f, 0.5f);
        return sound;
    }

    static float[] Hurls()
    {
        float[] sound = Empty(0.7f);
        Hiss(sound, 0f, 0.5f, t => (Mathf.Lerp(300f, 1100f, Hump(t)), 1.4f, 1.1f * Hump(t)));
        Glide(sound, 0f, R(105f, 120f), 62f, 0.3f, 6f, 0.6f);
        return sound;
    }

    static float[] Breaks()
    {
        float[] sound = Empty(1.4f);
        Thud(sound, 0f, R(60f, 75f), 12f, 1.1f);
        Burst(sound, 0f, 1500f, 0.8f, 38f, 0.9f);
        for (int k = 0; k < 13; k++)
        {
            float at = R(0f, 0.12f) + k * R(0.015f, 0.06f), loud = Mathf.Exp(-k * 0.16f);
            Burst(sound, at, R(700f, 3200f), 2f, R(60f, 130f), 0.6f * loud);
            Thud(sound, at, R(180f, 420f), 34f, 0.4f * loud);
        }
        return sound;
    }

    // A beam under too much weight, and plaster that trickles.
    static float[] Creaks()
    {
        float[] sound = Empty(2f);
        Rub(sound, 0f, 0.75f, Plank, t => (Mathf.Lerp(9f, 22f, t), Hump(t)), R(0.45f, 0.55f), 1f);
        Rub(sound, 0.85f, 1f, Plank, t => (Mathf.Lerp(12f, 46f, t), Hump(t)), R(0.5f, 0.6f), 1.2f);
        for (int k = 0; k < 5; k++) Burst(sound, 0.3f + k * R(0.2f, 0.36f), R(500f, 900f), 3f, 90f, 0.7f);
        for (int k = 0; k < 50; k++) Burst(sound, R(0.3f, 1.9f), R(2500f, 6000f), 1.5f, 150f, R(0.04f, 0.16f));
        return sound;
    }

    static float[] Gives()
    {
        float[] sound = Empty(0.6f);
        Burst(sound, 0f, 900f, 2.2f, 60f, 1f);
        Burst(sound, 0.06f, 600f, 2f, 40f, 0.9f);
        Rub(sound, 0.02f, 0.4f, Plank, t => (Mathf.Lerp(50f, 20f, t), Hump(t)), 0.6f, 0.9f);
        return sound;
    }

    static float[] Falls()
    {
        float[] sound = Empty(2.4f);
        Thud(sound, 0f, R(38f, 46f), 6f, 1.3f);
        Thud(sound, 0.05f, R(85f, 105f), 11f, 1f);
        Hiss(sound, 0f, 1.4f, t => (Mathf.Lerp(1900f, 500f, t), 0.6f, 0.8f * Mathf.Exp(-t * 4f)));
        for (int k = 0; k < 34; k++)
        {
            float at = 0.05f + 1.9f * Mathf.Pow(R(0f, 1f), 1.8f);
            Thud(sound, at, R(130f, 520f), 40f, R(0.1f, 0.5f) * (1.1f - at * 0.45f));
            Burst(sound, at, R(900f, 3400f), 1.4f, 80f, R(0.05f, 0.3f));
        }
        return sound;
    }

    static float[] Snaps()
    {
        float[] sound = Empty(0.8f);
        Iron(sound, 0f, R(1200f, 1500f), 18f, 0.9f);
        for (float at = 0.03f; at < 0.35f; at += R(0.015f, 0.035f)) Iron(sound, at, R(1400f, 3800f), 46f, R(0.2f, 0.5f));
        return sound;
    }

    static float[] Hoop()
    {
        float[] sound = Empty(2.4f);
        Thud(sound, 0f, R(55f, 65f), 10f, 1.1f);
        foreach (float tone in new[] { 172f, 311f, 497f, 842f, 1330f }) Ring(sound, 0f, tone * R(0.97f, 1.03f), R(2.2f, 5f), 0.42f);
        // It wobbles until it lies.
        float when = 0.12f, gap = 0.17f;
        while (gap > 0.025f)
        {
            Iron(sound, when, R(290f, 420f), 16f, 0.5f * gap / 0.17f + 0.1f);
            when += gap;
            gap *= 0.84f;
        }
        for (int k = 0; k < 12; k++) Iron(sound, R(0f, 0.7f), R(1300f, 3400f), 40f, R(0.1f, 0.3f));
        return sound;
    }

    static float[] Tips()
    {
        float[] sound = Empty(0.8f);
        Rub(sound, 0f, 0.6f, Plank, t => (Mathf.Lerp(14f, 52f, t * t), Hump(t)), R(0.42f, 0.5f), 1.2f);
        Drag(sound, 0.05f, 0.45f, 120f, 0.5f, Hump, 0.5f);
        for (int k = 0; k < 6; k++) Iron(sound, R(0.1f, 0.6f), R(800f, 2800f), 34f, 0.25f);
        return sound;
    }

    static float[] Cabinet()
    {
        float[] sound = Empty(2f);
        Thud(sound, 0f, R(40f, 48f), 7f, 1.4f);
        Thud(sound, 0f, R(95f, 120f), 13f, 1f);
        Burst(sound, 0f, 900f, 0.7f, 26f, 1f);
        for (int k = 0; k < 18; k++)
        {
            float at = R(0.02f, 0.9f), loud = 1f - at * 0.8f;
            if (k % 2 == 0) Iron(sound, at, R(1700f, 4600f), 22f, 0.3f * loud);
            else Thud(sound, at, R(150f, 380f), 30f, 0.5f * loud);
        }
        return sound;
    }

    // All air that he has, and the flames under it.
    static float[] BlownOut()
    {
        float[] sound = Empty(1.9f);
        Hiss(sound, 0f, 0.55f, t => (Mathf.Lerp(500f, 1500f, t), 1.3f, 0.45f * t));
        Hiss(sound, 0.62f, 1.1f, t => (Mathf.Lerp(900f, 260f, t), 0.7f, 1.3f * Mathf.Sqrt(Hump(t))));
        for (int k = 0; k < 7; k++) Burst(sound, 0.75f + k * R(0.03f, 0.07f), R(300f, 480f), 1.2f, 20f, 0.4f);
        return sound;
    }

    static float[] Sniffs()
    {
        float[] sound = Empty(1.2f);
        float at = 0f;
        for (int k = 0; k < 3; k++)
        {
            float length = k == 2 ? 0.5f : 0.17f, tone = R(1300f, 1600f);
            Hiss(sound, at, length, t => (Mathf.Lerp(tone * 0.7f, tone * 1.3f, t), 1.8f, 0.9f * Hump(t)));
            Glide(sound, at, R(80f, 95f), 110f, length, 5f, 0.12f);
            at += length + 0.07f;
        }
        return sound;
    }

    // Hands and feet on the other side of the boards.
    static float[] Overhead()
    {
        float[] sound = Empty(0.6f);
        Thud(sound, 0f, R(58f, 82f), 15f, 1.1f);
        Thud(sound, 0.01f, R(150f, 210f), 30f, 0.4f);
        for (int k = 0; k < 5; k++) Burst(sound, R(0.02f, 0.3f), R(500f, 1500f), 3f, 80f, 0.14f);
        return sound;
    }

    static float[] Lands()
    {
        float[] sound = Empty(1.6f);
        Thud(sound, 0f, R(36f, 42f), 7f, 1.5f);
        Thud(sound, 0.05f, R(80f, 95f), 14f, 0.9f);
        Burst(sound, 0f, 500f, 0.7f, 24f, 0.8f);
        for (int k = 0; k < 10; k++) Burst(sound, R(0.05f, 0.9f), R(1200f, 3600f), 2f, 90f, R(0.05f, 0.2f));
        return sound;
    }

    static float[] Money()
    {
        float[] sound = Empty(1.4f);
        for (int coin = 0; coin < 6; coin++)
        {
            float at = R(0f, 0.16f), gap = R(0.12f, 0.2f), tone = R(3100f, 4700f), loud = 0.5f;
            while (gap > 0.02f && at < 1.3f)
            {
                Ring(sound, at, tone, 22f, loud);
                Ring(sound, at, tone * 1.52f, 30f, loud * 0.6f);
                (at, gap, loud) = (at + gap, gap * 0.72f, loud * 0.8f);
            }
        }
        return sound;
    }
}
