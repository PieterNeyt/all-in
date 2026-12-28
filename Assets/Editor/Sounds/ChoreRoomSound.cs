using UnityEngine;
using static SoundKit;

// The tasks of the dining hall, the two corridors and the witch room: china, a cauldron, a wind that comes for candles, walls with somebody behind them, a needle and a glass.
public static class ChoreRoomSound
{
    static readonly (float tone, float ring, float size)[] China = { (1630f, 26f, 0.8f), (2710f, 30f, 1f), (4090f, 30f, 0.5f) }, Tumbler = { (1240f, 20f, 1f), (2980f, 26f, 0.6f), (5200f, 34f, 0.25f) }, Pot = { (118f, 18f, 1f), (236f, 22f, 0.8f), (391f, 24f, 0.6f), (640f, 22f, 0.35f) }, Timber = { (92f, 9f, 1f), (171f, 12f, 0.8f), (330f, 13f, 0.4f) };

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Chore plate rattles", 0.3f, () => InRoom(Rattles(), 1.6f, 2f, 0.25f));
        batch.Four("Chore plate set down", 0.4f, () => InRoom(SetDown(), 2f, 2.4f, 0.3f));
        batch.Four("Chore plate breaks", 0.75f, () => InRoom(Breaks(), 3f, 2.4f, 0.35f));
        batch.Four("Chore soup slops", 0.35f, () => InRoom(Slops(), 1.6f, 2f, 0.2f));
        batch.Four("Chore kettle falls", 0.75f, () => InRoom(KettleFalls(), 3.4f, 2.8f, 0.4f));
        batch.Four("Chore match", 0.3f, () => InRoom(Match(), 1.4f, 1.8f, 0.15f));
        batch.Four("Chore flame out", 0.28f, () => InRoom(FlameOut(), 1.2f, 1.8f, 0.2f));
        batch.Short("Chore shape goes", 0.4f, () => InRoom(ShapeGoes(), 3f, 3f, 0.5f));
        batch.Four("Wall shoves", 0.7f, () => InRoom(Shoves(), 2.4f, 2f, 0.3f));
        batch.Short("Wall breathes", 0.6f, () => InRoom(Breathes(), 4f, 1.4f, 0.2f));
        batch.Short("Chore wind comes", 0.6f, () => InRoom(Wind(), 5.5f, 3f, 0.4f));
        batch.Air("Chore kettle drags", 0.07f, () => Turning(5f, loop => { float[] s = Empty(6f); Drag(s, 0f, 6f, 210f, 0.7f, t => 0.8f, 1f); Rub(s, 0f, 5.8f, Pot, t => (17f + 7f * Mathf.Sin(t * 19f), 0.55f + 0.4f * Mathf.Sin(t * 31f)), 1f, 0.5f); loop.Add(0f, s, 1f); }));
        batch.Air("Chore wood groans", 0.07f, () => Turning(4f, loop => { for (float at = 0f; at < 4f; at += R(0.5f, 0.9f)) loop.Add(at, Groan(R(0.5f, 0.9f)), R(0.6f, 1f)); }));
        batch.Four("Thread pulls", 0.25f, () => InRoom(ThreadPulls(), 0.9f, 1.4f, 0.15f));
        batch.Four("Needle pricks", 0.45f, () => InRoom(Pricks(), 1.2f, 1.4f, 0.18f));
        batch.Short("Doll sighs", 0.4f, () => InRoom(Sighs(), 3f, 1.6f, 0.25f));
        batch.Four("Glass stops", 0.35f, () => InRoom(GlassStops(), 1.4f, 1.8f, 0.2f));
        batch.Four("Glass falls over", 0.6f, () => InRoom(GlassFalls(), 2.4f, 1.8f, 0.25f));
        batch.Air("Glass slides", 0.06f, () => Turning(4f, loop => { float[] s = Empty(5f); Drag(s, 0f, 5f, 760f, 0.35f, t => 0.7f, 0.8f); Rub(s, 0f, 4.8f, Tumbler, t => (46f + 9f * Mathf.Sin(t * 23f), 0.5f + 0.2f * Mathf.Sin(t * 37f)), 0.8f, 0.3f); loop.Add(0f, s, 1f); }));
        return batch.Report;
    }

    static Track Turning(float length, System.Action<Track> things)
    {
        var loop = new Track(length);
        Happen(loop, 1.6f, 1f, 0.25f, things);
        return loop;
    }

    // ---- The dining hall

    static float[] Rattles()
    {
        float[] sound = Empty(0.8f);
        float at = 0f;
        for (int i = 0; i < 7; i++)
        {
            Ring(sound, at, R(2500f, 2900f), 38f, R(0.2f, 0.4f));
            Ring(sound, at, R(4100f, 4700f), 50f, R(0.1f, 0.25f));
            Burst(sound, at, 3300f, 2f, 220f, 0.4f);
            at += R(0.035f, 0.085f);
        }
        Rub(sound, 0f, 0.4f, China, t => (60f, 0.3f * Hump(t)), 1f, 0.2f);
        return sound;
    }

    static float[] SetDown()
    {
        float[] sound = Empty(1f);
        Thud(sound, 0f, 190f, 42f, 0.35f);
        foreach ((float tone, float size) in new[] { (1480f, 0.35f), (2390f, 0.3f), (3870f, 0.15f) }) Ring(sound, 0f, tone * R(0.98f, 1.02f), 17f, size);
        Ring(sound, R(0.09f, 0.12f), R(3000f, 3300f), 30f, 0.2f);
        Rub(sound, 0.05f, 0.18f, China, t => (75f, Hump(t) * 0.4f), 0.8f, 0.25f);
        return sound;
    }

    static float[] Breaks()
    {
        float[] sound = Empty(1.8f);
        Thud(sound, 0f, 160f, 30f, 0.7f);
        Burst(sound, 0f, 2600f, 0.8f, 45f, 1.3f);
        for (int i = 0; i < 34; i++)
        {
            float at = 0.9f * Mathf.Pow(R(0f, 1f), 2.2f);
            Ring(sound, at, R(1700f, 6200f), R(22f, 60f), 0.34f * (1f - at) * R(0.4f, 1f));
            Burst(sound, at, R(2600f, 5200f), 2f, 190f, 0.4f * (1f - at));
        }
        return sound;
    }

    static float[] Slops()
    {
        float[] sound = Empty(0.8f);
        Hiss(sound, 0f, 0.42f, t => (Mathf.Lerp(420f, 900f, t), 1.6f, Hump(t) * 0.8f));
        for (int i = 0; i < 5; i++) Glide(sound, R(0.05f, 0.45f), R(170f, 300f), R(380f, 620f), 0.08f, 30f, R(0.2f, 0.5f));
        Burst(sound, R(0.3f, 0.42f), 1500f, 1f, 60f, 0.4f);
        return sound;
    }

    static float[] KettleFalls()
    {
        float[] sound = Empty(2.2f);
        Thud(sound, 0f, R(58f, 68f), 12f, 1f);
        Iron(sound, 0f, R(118f, 132f), 4f, 1f);
        Iron(sound, 0.01f, R(310f, 350f), 8f, 0.5f);
        foreach (float at in new[] { 0.16f, 0.25f, 0.31f }) Iron(sound, at + R(0f, 0.02f), R(150f, 180f), 12f, 0.4f - at);
        Hiss(sound, 0.08f, 0.5f, t => (700f, 1.2f, Hump(t) * 0.7f));
        return sound;
    }

    // ---- The arched corridor

    static float[] Match()
    {
        float[] sound = Empty(0.9f);
        Hiss(sound, 0f, 0.55f, t => (Mathf.Lerp(3800f, 1300f, t), 0.8f, Mathf.Exp(-t * 5f) * Mathf.Clamp01(t * 30f) + 0.12f * Hump(t)));
        for (int i = 0; i < 6; i++) Burst(sound, R(0.02f, 0.5f), R(2000f, 4200f), 3f, 160f, R(0.1f, 0.25f));
        return sound;
    }

    static float[] FlameOut()
    {
        float[] sound = Empty(0.8f);
        Hiss(sound, 0f, 0.16f, t => (Mathf.Lerp(700f, 260f, t), 1f, Hump(t)));
        Hiss(sound, 0.12f, 0.5f, t => (3600f, 1.2f, 0.12f * (1f - t)));
        return sound;
    }

    // Thin and far first, and then it is there.
    static float[] Wind()
    {
        float[] sound = Empty(4.2f);
        Hiss(sound, 0f, 1.75f, t => (620f + 260f * t + 45f * Mathf.Sin(t * 17f), 26f, 0.9f * t * t));
        Hiss(sound, 0.3f, 1.5f, t => (930f + 390f * t, 32f, 0.5f * t * t));
        Hiss(sound, 1.1f, 2.6f, t => (Mathf.Lerp(420f, 170f, t), 0.9f, 1.5f * Mathf.Clamp01(t * 5f) * Mathf.Pow(1f - t, 1.4f)));
        Hiss(sound, 1.5f, 1.6f, t => (1500f, 0.7f, 0.35f * Hump(t)));
        return sound;
    }

    // ---- The shrinking corridor

    static float[] Groan(float length)
    {
        float[] sound = Empty(length + 0.3f);
        float deep = R(0.8f, 1.4f);
        Rub(sound, 0f, length, Timber, t => (12f + 14f * Hump(t), Hump(t)), deep, 0.9f);
        Rub(sound, length * 0.2f, length * 0.6f, Plank, t => (25f, Hump(t) * 0.5f), deep * 0.7f, 0.3f);
        return sound;
    }

    // Boards that jump forward, and the grunt of something that did not like it.
    static float[] Shoves()
    {
        float[] sound = Empty(1.6f);
        Thud(sound, 0f, 62f, 11f, 1.2f);
        Rub(sound, 0f, 0.35f, Timber, t => (44f - 20f * t, 1f - t), 0.8f, 0.9f);
        float tone = R(66f, 78f);
        HookSound.Voice(sound, 0.08f, 0.6f, 0.9f, t => (tone * (1.15f - 0.4f * t), 0.35f * Hump(t), 0.9f * Hump(Mathf.Sqrt(t))));
        return sound;
    }

    // Out, long and warm, with a throat somewhere far down in it.
    static float[] Breathes()
    {
        float[] sound = Empty(3f);
        Hiss(sound, 0f, 0.7f, t => (900f + 500f * t, 1.4f, 0.35f * Hump(t)));
        Hiss(sound, 0.8f, 2f, t => (Mathf.Lerp(850f, 380f, t), 1.2f, 1.2f * Hump(Mathf.Pow(t, 0.5f))));
        HookSound.Voice(sound, 0.85f, 1.7f, 1f, t => (58f - 14f * t, 0.25f, 0.28f * Hump(t)));
        return sound;
    }

    // Cloth that falls together, and a breath in.
    static float[] ShapeGoes()
    {
        float[] sound = Empty(1.6f);
        Hiss(sound, 0f, 0.5f, t => (Mathf.Lerp(1900f, 500f, t), 0.7f, Hump(Mathf.Pow(t, 0.5f)) * 0.7f));
        Hiss(sound, 0.25f, 0.8f, t => (Mathf.Lerp(700f, 1500f, t), 5f, 0.6f * t * t * (1f - t) * 4f));
        Thud(sound, 0.05f, 46f, 9f, 0.8f);
        return sound;
    }

    // ---- The witch room

    static float[] ThreadPulls()
    {
        float[] sound = Empty(0.5f);
        Hiss(sound, 0f, 0.34f, t => (Mathf.Lerp(1900f, 3600f, t), 2.4f, 0.8f * Hump(Mathf.Sqrt(t))));
        for (int i = 0; i < 9; i++) Burst(sound, i * 0.034f + R(0f, 0.01f), 2700f, 2.5f, 260f, 0.25f);
        return sound;
    }

    // Through cloth, and something under it that was not cloth.
    static float[] Pricks()
    {
        float[] sound = Empty(0.6f);
        Burst(sound, 0f, 3400f, 1.6f, 170f, 0.8f);
        Glide(sound, 0.01f, 520f, 190f, 0.07f, 30f, 0.8f);
        HookSound.Voice(sound, 0.05f, 0.32f, 0.7f, t => (330f - 130f * t, 0.5f * (1f - t), 0.8f * Hump(Mathf.Sqrt(t))));
        return sound;
    }

    static float[] Sighs()
    {
        float[] sound = Empty(2f);
        HookSound.Voice(sound, 0.1f, 1.6f, 1f, t => (290f - 90f * t, 0.3f * Hump(t), 0.35f * Hump(t)));
        Hiss(sound, 0f, 1.7f, t => (1500f - 600f * t, 1.2f, 0.6f * Hump(Mathf.Sqrt(t))));
        return sound;
    }

    static float[] GlassStops()
    {
        float[] sound = Empty(0.7f);
        Thud(sound, 0f, 240f, 46f, 0.5f);
        foreach ((float tone, float ring, float size) in Tumbler) Ring(sound, 0f, tone * R(0.98f, 1.02f), ring * 0.7f, size * 0.5f);
        return sound;
    }

    // Over the edge, and round on its side.
    static float[] GlassFalls()
    {
        float[] sound = Empty(1.8f);
        float at = 0f;
        for (int i = 0; i < 9; i++)
        {
            float size = Mathf.Exp(-i * 0.32f);
            Thud(sound, at, 230f, 50f, 0.5f * size);
            foreach ((float tone, float ring, float loud) in Tumbler) Ring(sound, at, tone * R(0.96f, 1.04f), ring, loud * size);
            at += Mathf.Lerp(0.26f, 0.05f, i / 8f);
        }
        return sound;
    }
}
