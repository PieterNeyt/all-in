using UnityEngine;
using static SoundKit;

// The tasks of the night: frames over plaster, the hand and the wheels of the clock, what a pendulum says when somebody holds it, and a brush.
public static class ChoreSound
{
    static readonly (float tone, float ring, float size)[] Cast = { (96f, 16f, 1f), (171f, 20f, 0.8f), (263f, 22f, 0.6f), (412f, 22f, 0.3f), (740f, 20f, 0.12f) };

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Portrait scrapes", 0.3f, () => InRoom(Scrapes(), 1f, 1.2f, 0.18f));
        batch.Four("Portrait hangs", 0.42f, () => InRoom(Hangs(), 1.4f, 1.6f, 0.25f));
        batch.Four("Crank ticks", 0.2f, () => InRoom(Tick(), 0.7f, 1.6f, 0.2f));
        batch.Four("Crank jams", 0.6f, () => InRoom(Jams(), 2.6f, 3f, 0.4f));
        batch.Four("Bob groans", 0.5f, () => InRoom(Groans(), 3.4f, 3f, 0.4f));
        batch.Four("Bob caught", 0.5f, () => InRoom(Caught(), 2.6f, 3f, 0.4f));
        batch.Four("Cog falls", 0.55f, () => InRoom(CogFalls(), 3f, 3f, 0.4f));
        batch.Four("Cog meshes", 0.55f, () => InRoom(Meshes(), 2f, 3f, 0.35f));
        batch.Air("Brush paints", 0.05f, Paints, UnityEngine.AudioClipLoadType.DecompressOnLoad);
        batch.Four("Brush splats", 0.5f, () => InRoom(Splats(), 1.2f, 1.4f, 0.2f));
        return batch.Report;
    }

    // Gilded wood over old plaster: grit, and the wire that gives.
    static float[] Scrapes()
    {
        float[] sound = Empty(0.7f);
        float length = R(0.3f, 0.42f);
        Drag(sound, 0f, length, R(230f, 300f), 0.55f, t => Mathf.Pow(Hump(t), 0.6f), 0.9f);
        Rub(sound, R(0f, 0.06f), length * 0.8f, Plank, t => (R(30f, 44f), Hump(t) * 0.6f), R(1.1f, 1.35f), 0.35f);
        for (int i = 0; i < 4; i++) Burst(sound, R(0.05f, length), R(1800f, 3400f), 3f, 170f, R(0.05f, 0.14f));
        return sound;
    }

    // The frame falls against the wall and its wire finds the nail.
    static float[] Hangs()
    {
        float[] sound = Empty(0.9f);
        Thud(sound, 0f, R(150f, 180f), 26f, 0.7f);
        Burst(sound, 0.004f, 900f, 2f, 90f, 0.5f);
        Thud(sound, R(0.1f, 0.13f), 210f, 34f, 0.25f);
        foreach (float tone in new[] { 1240f, 1870f }) Ring(sound, 0.02f, tone * R(0.97f, 1.03f), 16f, 0.09f);
        return sound;
    }

    // The pawl falls behind a tooth.
    static float[] Tick()
    {
        float[] sound = Empty(0.4f);
        Iron(sound, 0f, R(820f, 900f), 46f, 0.5f);
        Iron(sound, R(0.022f, 0.03f), R(560f, 620f), 38f, 0.7f);
        Thud(sound, 0.024f, 120f, 60f, 0.4f);
        return sound;
    }

    static float[] Jams()
    {
        float[] sound = Empty(1.8f);
        Thud(sound, 0f, R(70f, 82f), 11f, 0.9f);
        Iron(sound, 0f, R(205f, 230f), 7f, 0.9f);
        Iron(sound, 0.012f, R(480f, 540f), 12f, 0.5f);
        for (int i = 0; i < 4; i++) Iron(sound, 0.07f + i * R(0.045f, 0.06f), R(600f, 760f), 26f, 0.4f * Mathf.Pow(0.65f, i));
        Rub(sound, 0.05f, 0.4f, Hinge, t => (26f - 12f * t, 1f - t), 0.6f, 0.4f);
        return sound;
    }

    // Eleven metres of iron that somebody bends.
    static float[] Groans()
    {
        float[] sound = Empty(2.4f);
        float length = R(1.2f, 1.7f), deep = R(0.85f, 1.05f);
        Rub(sound, 0f, length, Cast, t => (11f + 9f * Hump(t), Mathf.Pow(Hump(t), 0.7f)), deep, 0.8f);
        Rub(sound, 0.15f, length * 0.7f, Cast, t => (23f + 14f * t, Hump(t) * 0.5f), deep * 1.7f, 0.35f);
        Hiss(sound, 0f, length, t => (120f, 2f, Hump(t) * 0.5f));
        return sound;
    }

    // Hands on brass, and the weight that goes on.
    static float[] Caught()
    {
        float[] sound = Empty(1.8f);
        Burst(sound, 0f, 420f, 1.4f, 60f, 0.8f);
        Burst(sound, 0.03f, 520f, 1.4f, 70f, 0.5f);
        foreach ((float tone, float size) in new[] { (131f, 0.5f), (197f, 0.35f), (352f, 0.2f) }) Ring(sound, 0f, tone * R(0.99f, 1.01f), 3.4f, size);
        Rub(sound, 0.08f, 0.9f, Cast, t => (30f * (1f - t) + 8f, 1f - t), 1f, 0.5f);
        return sound;
    }

    // A wheel on stone: it lands on its teeth, and sings while it lies down.
    static float[] CogFalls()
    {
        float[] sound = Empty(2.2f);
        float tone = R(300f, 360f), at = 0f, wait = R(0.16f, 0.2f);
        for (int i = 0; i < 9; i++, at += wait, wait *= 0.76f)
        {
            float size = Mathf.Pow(0.72f, i);
            Iron(sound, at, tone * R(0.98f, 1.03f), 9f, 0.7f * size);
            Thud(sound, at, 95f, 30f, 0.5f * size);
        }
        return sound;
    }

    static float[] Meshes()
    {
        float[] sound = Empty(1.4f);
        for (int i = 0; i < 3; i++) Iron(sound, i * 0.035f, R(640f, 800f), 40f, 0.35f);
        Thud(sound, 0.11f, 105f, 18f, 0.9f);
        Iron(sound, 0.11f, R(255f, 275f), 9f, 0.7f);
        Iron(sound, 0.115f, 590f, 14f, 0.35f);
        return sound;
    }

    // Hairs full of paint over linen, there and back.
    static Track Paints()
    {
        const float length = 4f;
        return Blow(length, ear =>
        {
            Filter hairs = new Filter(), wet = new Filter();
            return (at, noise) =>
            {
                float there = Mathf.Pow(Mathf.Abs(Mathf.Sin(at * Mathf.PI * 1.25f)), 0.6f), gust = Drift(at / length, 2f + ear);
                hairs.Pass(noise, 2100f + 900f * there, 1.1f);
                wet.Pass(noise, 520f + 260f * gust, 2.6f);
                return (hairs.Band * 0.45f + wet.Band * 0.5f * gust) * there;
            };
        });
    }

    static float[] Splats()
    {
        float[] sound = Empty(0.7f);
        Burst(sound, 0f, R(700f, 900f), 1.2f, 45f, 1f);
        Glide(sound, 0.01f, R(240f, 300f), 110f, 0.09f, 26f, 0.6f);
        for (int i = 0; i < 5; i++) Burst(sound, 0.06f + 0.05f * i + R(0f, 0.03f), R(1300f, 2600f), 2f, 110f, R(0.1f, 0.3f));
        return sound;
    }
}
