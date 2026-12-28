using UnityEditor;
using UnityEngine;
using static SoundKit;

// The behind of Gerald on the run: bare feet, wet rubber, no breath left, and a box full of jewels. And what falls over in its throne room.
public static class BehindSound
{
    [MenuItem("Hotel/Parts/Behind sounds")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Behind slaps", 0.55f, () => InRoom(Slap(), 0.9f, 0.9f, 0.16f));
        batch.Four("Behind squeaks", 0.42f, () => InRoom(Squeak(), 1f, 0.9f, 0.16f));
        batch.Four("Behind slips", 0.6f, () => InRoom(Slip(), 1.4f, 1.1f, 0.18f));
        batch.Four("Behind pants", 0.22f, () => InRoom(Pant(), 0.9f, 0.5f, 0.1f));
        batch.Four("Box rattles", 0.42f, () => InRoom(Rattle(), 1f, 1f, 0.18f));
        batch.Four("Pillar falls", 0.95f, () => InRoom(Pillar(), 3f, 2.6f, 0.35f));
        batch.Four("Cords fall", 0.75f, () => InRoom(Cords(), 2.8f, 2.2f, 0.3f));
        return batch.Report;
    }

    // A flat hand on a wet table.
    static float[] Slap()
    {
        float[] sound = Empty(0.4f);
        float tone = R(0.88f, 1.14f);
        Burst(sound, 0f, 1500f * tone, 0.7f, 95f, 1.3f);
        Burst(sound, 0.004f, 620f * tone, 1.4f, 60f, 1f);
        Glide(sound, 0f, 250f * tone, 120f * tone, 0.05f, 38f, 0.55f);
        // And it comes off the floor again.
        Hiss(sound, 0.05f, 0.07f, t => (Mathf.Lerp(900f, 2300f, t) * tone, 3f, 0.35f * Hump(t)));
        return sound;
    }

    // Rubber over rubber: a tone that slips, in one or two syllables.
    static void Rubber(float[] sound, float at, float length, float from, float top, float to, float size)
    {
        int first = (int)(at * Rate), count = Mathf.Min((int)(length * Rate), sound.Length - first);
        float turn = 0f, wander = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            if (i % 180 == 0) wander = R(-1f, 1f);
            float tone = (t < 0.4f ? Mathf.Lerp(from, top, Mathf.SmoothStep(0f, 1f, t / 0.4f)) : Mathf.Lerp(top, to, (t - 0.4f) / 0.6f)) * (1f + 0.018f * wander + 0.03f * Mathf.Sin(t * length * 230f));
            turn = (turn + tone / Rate) % 1f;
            float wave = Mathf.Sin(Circle * turn) + 0.55f * Mathf.Sin(2f * Circle * turn + 0.4f) + 0.35f * Mathf.Sin(3f * Circle * turn) + 0.16f * Mathf.Sin(5f * Circle * turn);
            // It catches, every few thousandths of a second.
            float slips = 0.72f + 0.28f * Mathf.Sin(t * length * Circle * 62f);
            sound[first + i] += (float)System.Math.Tanh(wave * 1.3f) * slips * Mathf.Pow(Hump(t), 0.6f) * size;
        }
    }

    static float[] Squeak()
    {
        float[] sound = Empty(0.55f);
        float tone = R(520f, 760f);
        float first = R(0.09f, 0.15f);
        Rubber(sound, 0f, first, tone, tone * R(1.5f, 1.9f), tone * 1.2f, 0.8f);
        if (R(0f, 1f) < 0.65f) Rubber(sound, first + R(0.02f, 0.05f), R(0.08f, 0.13f), tone * 1.3f, tone * R(1.9f, 2.3f), tone * 1.5f, 0.6f);
        return sound;
    }

    // Soap out of two hands: it squeezes, higher and higher, and is out.
    static float[] Slip()
    {
        float[] sound = Empty(0.9f);
        float tone = R(360f, 460f), out_ = R(0.17f, 0.22f);
        Hiss(sound, 0f, out_, t => (Mathf.Lerp(500f, 1500f, t), 2.4f, 0.9f * Hump(t * 0.8f)));
        Rubber(sound, 0.02f, out_, tone, tone * 2.6f, tone * 3.1f, 0.75f);
        Glide(sound, out_, 190f, 620f, 0.05f, 26f, 1.4f);
        Burst(sound, out_, 1100f, 1f, 70f, 1.3f);
        Rubber(sound, out_ + 0.09f, 0.2f, tone * 2.2f, tone * 2.9f, tone * 1.5f, 0.4f);
        for (int i = 0; i < 4; i++) Glide(sound, out_ + 0.05f + i * R(0.05f, 0.08f), R(300f, 500f), R(600f, 900f), 0.03f, 60f, 0.3f / (1f + i * 0.5f));
        return sound;
    }

    // In and out, through something that is no mouth.
    static float[] Pant()
    {
        float[] sound = Empty(0.55f);
        float tone = R(0.9f, 1.12f);
        Hiss(sound, 0f, 0.17f, t => (Mathf.Lerp(1000f, 1500f, t) * tone, 2.2f, 0.7f * Hump(t)));
        Hiss(sound, 0.22f, 0.24f, t => (Mathf.Lerp(900f, 480f, t) * tone, 2f, Mathf.Pow(1f - t, 0.7f) * Mathf.Clamp01(t * 12f)));
        Rubber(sound, 0.25f, 0.09f, 210f * tone, 230f * tone, 170f * tone, 0.16f);
        return sound;
    }

    // Leather and wood that land, and then everything that is in it.
    static float[] Rattle()
    {
        float[] sound = Empty(0.6f);
        foreach ((float tone, float ring, float size) in Plank) Ring(sound, 0f, tone * R(1.3f, 1.6f), ring * 5f, size * 0.5f);
        Burst(sound, 0f, R(1200f, 1700f), 1.5f, 130f, 0.5f);
        for (int i = 0; i < 11; i++) Ring(sound, R(0f, 0.05f) + i * R(0.008f, 0.026f), R(2600f, 6800f), R(35f, 90f), 0.34f / (1f + 0.25f * i));
        Iron(sound, R(0.02f, 0.05f), R(1500f, 1900f), 40f, 0.25f);
        return sound;
    }

    // A tonne of marble, by the sound of it: the blow, the pieces, and it rolls once.
    static float[] Pillar()
    {
        float[] sound = Empty(2f);
        Thud(sound, 0f, R(52f, 60f), 8f, 1.6f);
        Burst(sound, 0f, 900f, 0.6f, 40f, 1.6f);
        for (int i = 0; i < 16; i++) Burst(sound, 0.03f + i * R(0.02f, 0.05f), R(1300f, 3800f), 3f, R(90f, 200f), 0.6f / (1f + 0.3f * i));
        Drag(sound, 0.2f, R(0.6f, 0.8f), R(160f, 220f), 0.8f, t => 1f - t, 0.8f);
        foreach (float at in new[] { 0.24f, 0.5f }) Thud(sound, at + R(0f, 0.05f), R(80f, 95f), 18f, 0.6f);
        return sound;
    }

    static float[] Cords()
    {
        float[] sound = Empty(1.9f);
        float at = 0f;
        for (int i = 0; i < 6; i++)
        {
            float size = 1f / (1f + 0.6f * i);
            Iron(sound, at, R(360f, 520f) * (i % 2 == 0 ? 1f : 1.21f), R(6f, 9f), size);
            Thud(sound, at, R(120f, 150f), 26f, 0.5f * size);
            at += i == 0 ? 0.045f : R(0.07f, 0.15f) / (1f + 0.2f * i);
        }
        Rub(sound, 0.35f, 0.7f, Hinge, t => (Mathf.Lerp(46f, 18f, t), 1f - t), 1.5f, 0.35f);
        return sound;
    }
}
