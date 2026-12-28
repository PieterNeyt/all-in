using System;
using UnityEditor;
using UnityEngine;
using static SoundKit;

// The cleaning lady: a wheel that has not had oil in 300 years, slippers, dirty water, and a voice behind a mouth that is sewn shut. No words and no recorded voices.
public static class MaidSound
{
    [MenuItem("Hotel/Night/Maid sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Air("Maid wheel", 0.075f, Wheel, AudioClipLoadType.DecompressOnLoad);
        batch.Air("Maid cart", 0.07f, Rattles, AudioClipLoadType.DecompressOnLoad);
        for (int i = 1; i <= 5; i++)
        {
            int k = i;
            batch.Short($"Maid slipper {k}", 0.6f, () => InRoom(Slipper(k), 0.7f, 0.9f, 0.1f));
            batch.Short($"Maid drags {k}", 0.6f, () => InRoom(Drags(k), 1f, 0.9f, 0.1f));
        }
        batch.Four("Maid mops", 0.45f, () => InRoom(Mops(), 1.7f, 1f, 0.1f));
        batch.Short("Maid wrings", 0.7f, () => InRoom(Wrings(), 1.8f, 1f, 0.12f));
        batch.Four("Maid dips", 0.6f, () => InRoom(Dips(), 1.3f, 1f, 0.12f));
        batch.Even("Maid mutters", 8, 0.24f, k => InRoom(Mutters(k), 4f, 1.4f, 0.16f));
        batch.Four("Maid gasps", 0.8f, () => InRoom(Gasps(), 1.9f, 1.3f, 0.16f));
        batch.Four("Maid strings", 0.6f, () => InRoom(Strings(), 1.6f, 1f, 0.1f));
        batch.Four("Maid sign", 0.7f, () => InRoom(Clacks(), 0.9f, 1.1f, 0.14f));
        batch.Short("Maid tips", 0.85f, () => InRoom(Tips(), 2.3f, 1.3f, 0.14f));
        batch.Short("Maid grabs", 0.85f, () => InRoom(Grabs(), 1.1f, 1f, 0.1f));
        batch.Four("Maid shrieks", 0.95f, () => InRoom(Shrieks(), 2.6f, 1.6f, 0.2f));
        return batch.Report;
    }

    static void Lay(float[] sound, float at, string name, float start, float length, float speed, Func<float, float> size) => TurnSound.Lay(sound, at, TurnSound.Read(name), start, length, _ => speed, size);

    // ---- The cart. One round of the bad wheel is 0.4 seconds, eight of them and it begins again.

    const float Round = 0.4f;
    const int Rounds = 8;

    // Every round the same two cries, high and then lower, and never quite the same.
    static Track Wheel()
    {
        var loop = new Track(Round * Rounds);
        Happen(loop, 0.8f, 1f, 0.12f, all =>
        {
            for (int k = 0; k < Rounds; k++)
            {
                float[] cry = Empty(0.36f);
                float pitch = R(0.96f, 1.05f), loud = k % 4 == 2 ? 0.45f : R(0.8f, 1.1f);
                Rub(cry, 0f, 0.17f, Axle, t => (640f + 420f * t - 260f * t * t, Hump(t) * 0.8f), 1.05f * pitch, loud);
                Rub(cry, 0.19f, 0.13f, Axle, t => (520f - 190f * t, Hump(t) * 0.7f), 0.86f * pitch, loud * 0.75f);
                all.Add(k * Round + R(0f, 0.012f), cry, 1f, -0.1f);
            }
        });
        return loop;
    }

    static readonly (float tone, float ring, float size)[] Axle = { (840f, 26f, 0.8f), (1530f, 34f, 1f), (2380f, 30f, 0.6f), (3350f, 24f, 0.3f) };

    // Iron on stone, bottles, the handle of the bucket, and water that goes from one side to the other.
    static Track Rattles()
    {
        var loop = new Track(Round * Rounds);
        Happen(loop, 0.9f, 1f, 0.1f, all =>
        {
            for (int k = 0; k < 42; k++)
            {
                float[] stone = Empty(0.12f);
                Burst(stone, 0f, R(90f, 210f), 0.8f, 55f, R(0.4f, 1f));
                Burst(stone, 0f, R(700f, 1500f), 1.2f, 130f, R(0.05f, 0.25f));
                all.Add(k * Round * Rounds / 42f + R(0f, 0.03f), stone, 1f, R(-0.3f, 0.3f));
            }
            for (int k = 0; k < 13; k++)
            {
                float[] glass = Empty(0.25f);
                float tone = R(2100f, 3400f);
                Ring(glass, 0f, tone, 26f, 0.12f);
                Ring(glass, 0f, tone * 1.52f, 34f, 0.07f);
                all.Add(R(0f, Round * Rounds - 0.3f), glass, R(0.4f, 1f), 0.3f);
            }
            for (int k = 0; k < 5; k++)
            {
                float[] handle = Empty(0.4f);
                Iron(handle, 0f, R(520f, 610f), 13f, 0.2f);
                all.Add(k * 0.63f + R(0f, 0.1f), handle, R(0.5f, 1f), -0.3f);
            }
            for (int k = 0; k < 4; k++)
            {
                float[] water = Empty(0.7f);
                Lay(water, 0f, "Splash 7", R(0.05f, 0.3f), 0.65f, R(0.5f, 0.66f), t => 0.55f * Hump(t));
                Lay(water, 0f, "Burble", R(0f, 0.8f), 0.6f, 0.7f, t => 0.4f * Hump(t));
                all.Add(k * 0.8f + R(0f, 0.05f), water, 1f, k % 2 == 0 ? -0.4f : 0.4f);
            }
        });
        return loop;
    }

    // ---- Her feet: a loose heel that claps after the step, and a foot that does not come up

    static float[] Slipper(int k)
    {
        float[] sound = Empty(0.5f);
        Lay(sound, 0f, $"Scuff {k}", 0f, 0.3f, R(0.75f, 0.9f), t => 0.8f * (1f - t));
        Burst(sound, 0.01f, R(110f, 150f), 0.8f, 38f, 0.7f);
        float claps = R(0.11f, 0.15f);
        Burst(sound, claps, R(620f, 820f), 1.1f, 95f, 0.55f);
        Burst(sound, claps, R(190f, 240f), 0.9f, 60f, 0.5f);
        return sound;
    }

    static float[] Drags(int k)
    {
        float[] sound = Empty(0.7f);
        Hiss(sound, 0f, 0.42f, t => (900f + 500f * Hump(t), 0.8f, 0.42f * Hump(Mathf.Sqrt(t))));
        Lay(sound, 0f, $"Scuff {k + 3}", 0f, 0.4f, R(0.5f, 0.62f), t => 0.9f * Hump(t));
        Lay(sound, 0.05f, "Slime 3", 0f, 0.3f, R(0.8f, 1f), t => 0.18f * Hump(t));
        Burst(sound, 0.36f, R(95f, 125f), 0.8f, 34f, 0.6f);
        return sound;
    }

    // ---- Water

    static float[] Mops()
    {
        float[] sound = Empty(1.4f);
        Hiss(sound, 0f, 1.25f, t => (620f + 700f * Hump(t), 0.7f, 0.42f * Mathf.Pow(Hump(t), 0.8f)));
        Lay(sound, 0.05f, "Cloth rubbed " + (int)R(1f, 2.99f), 0f, 1f, R(0.55f, 0.7f), t => 0.5f * Hump(t));
        Lay(sound, R(0.1f, 0.4f), "Slime 9", 0f, 0.8f, R(0.7f, 0.9f), t => 0.4f * Hump(t));
        Lay(sound, 0.7f, "Slime 2", 0f, 0.4f, R(0.8f, 1f), t => 0.3f * Hump(t));
        return sound;
    }

    static float[] Dips()
    {
        float[] sound = Empty(1f);
        Lay(sound, 0f, "Splash 7", 0f, 0.8f, R(0.62f, 0.8f), t => 1f - t);
        Lay(sound, 0.1f, "Burble", R(0f, 0.6f), 0.7f, R(0.8f, 1f), t => 0.7f * Hump(t));
        Iron(sound, 0.06f, R(480f, 560f), 12f, 0.12f);
        return sound;
    }

    // The lever, cloth that is squeezed, and what runs out of it.
    static float[] Wrings()
    {
        float[] sound = Empty(1.5f);
        Rub(sound, 0f, 0.7f, Hinge, t => (24f + 70f * t, 0.35f + 0.4f * t), 0.8f, 0.55f);
        Lay(sound, 0.15f, "Slime 9", 0f, 0.8f, 0.62f, t => 1f * Hump(t));
        Lay(sound, 0.25f, "Slime 3", 0f, 0.5f, 0.6f, t => 0.8f * Hump(t));
        Lay(sound, 0.3f, "Splash 7", 0.1f, 0.9f, 0.9f, t => 0.6f * Hump(t));
        for (int k = 0; k < 9; k++) Glide(sound, 0.7f + k * R(0.05f, 0.08f), R(500f, 800f), R(900f, 1500f), 0.04f, 60f, 0.14f);
        Iron(sound, 0.95f, 430f, 9f, 0.35f);
        return sound;
    }

    // ---- Her voice. It comes through the nose that she does not have: a low, worn hum that goes up and down like a complaint, but nothing in it is a word.

    static float[] Mutters(int k)
    {
        float[] sound = Empty(3.6f);
        int parts = (int)R(4f, 8.99f);
        float at = 0.12f, low = R(122f, 158f);
        // One in four is a tune: something she sang to somebody, three notes, always the last one too low.
        bool isTune = k % 4 == 0;
        float[] tune = { 1f, 1.19f, 1.335f, 1.19f, 0.89f, 0.84f };
        if (isTune) parts = tune.Length;
        for (int n = 0; n < parts && at < 3f; n++)
        {
            float length = isTune ? R(0.36f, 0.5f) : R(0.1f, 0.34f), tone = isTune ? low * 1.35f * tune[n] : low * R(0.82f, 1.3f) * (1f - 0.03f * n);
            Hum(sound, at, length, tone, isTune ? tone * 0.98f : tone * R(0.72f, 1.12f), R(0.6f, 1f), isTune ? 0.25f : R(0.3f, 0.8f));
            at += length + (isTune ? R(0.01f, 0.05f) : R(0.02f, 0.13f));
        }
        // And air through what is left of her nose.
        Hiss(sound, Mathf.Min(at + 0.05f, 2.9f), 0.6f, t => (1500f + 500f * t, 3f, 0.09f * Hump(t)));
        return sound;
    }

    // Vocal cords that stick, behind a shut mouth: only what is low gets out, and a whistle.
    static void Hum(float[] sound, float at, float length, float from, float to, float size, float rough)
    {
        Filter mouth = new Filter(), nose = new Filter(), wood = new Filter();
        float turn = 0f, slip = 0f, breath = R(0f, 9f), opens = R(230f, 330f), moves = R(-60f, 130f);
        int first = (int)(at * Rate), count = Mathf.Min((int)(length * Rate), sound.Length - first);
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count, s = i / (float)Rate, tone = Mathf.Lerp(from, to, t) * (1f + 0.012f * Mathf.Sin(Circle * 5.3f * s + breath)) * (1f + 0.05f * rough * slip);
            float was = turn;
            turn = (turn + tone / Rate) % 1f;
            // Every other time they do not quite close: that is what makes it creak.
            if (turn < was) slip = slip > 0f ? -R(0.2f, 1f) : R(0.2f, 1f);
            float open = Mathf.Max(0f, Mathf.Sin(Circle * turn)), raw = (open * open - 0.25f) * (1f + 0.75f * rough * slip) + R(-1f, 1f) * (0.03f + 0.09f * rough) * (0.3f + open);
            mouth.Pass(raw, opens + moves * Hump(t), 4f);
            nose.Pass(raw, 960f, 5f);
            wood.Pass(raw, 2350f, 7f);
            sound[first + i] += (mouth.Band * 1f + mouth.Low * 0.35f + nose.Band * 0.5f + wood.Band * 0.32f) * size * Mathf.Clamp01(t * 9f) * Mathf.Clamp01((1f - t) * 6f);
        }
    }

    // In, through thread and teeth, with a voice that goes up with it.
    static float[] Gasps()
    {
        float[] sound = Empty(1.4f);
        float length = R(0.7f, 1f), low = R(210f, 260f);
        Hiss(sound, 0f, length, t => (850f + 1900f * t, 2.2f, 1.1f * Mathf.Pow(t, 0.7f) * Mathf.Clamp01((1f - t) * 9f)));
        Hum(sound, 0.08f, length - 0.1f, low, low * R(1.5f, 1.9f), 0.8f, 1f);
        Rub(sound, 0.1f, length - 0.15f, new[] { (420f, 6f, 1f), (980f, 7f, 0.6f), (1900f, 6f, 0.3f) }, t => (26f + 38f * t, 0.5f * Hump(t)), 1f, 0.6f);
        Burst(sound, length - 0.02f, 900f, 1.5f, 60f, 0.4f);
        return sound;
    }

    // The stitches go, and then all of it comes out at once: a cry that breaks upwards and tears.
    static float[] Shrieks()
    {
        float[] sound = Empty(1.7f);
        float low = R(330f, 370f), breaks = R(0.3f, 0.4f);
        for (int k = 0; k < 4; k++) Burst(sound, k * 0.025f, R(1300f, 2300f), 2f, 150f, 0.8f);
        (float, float, float)[] throat = { (880f, 5f, 1f), (1480f, 6f, 0.9f), (2750f, 6f, 0.75f), (3900f, 7f, 0.35f) };
        float Up(float t) => t < breaks ? 1f + 0.9f * t / breaks : 1.9f + 0.32f * Mathf.Sin((t - breaks) * 5f) - 0.55f * Mathf.Pow(t, 4f);
        float Size(float t) => Mathf.Clamp01(t * 14f) * Mathf.Pow(1f - t, 0.45f);
        Cry(sound, 0.05f, 1.3f, throat, t => (low * Up(t), 0.8f * Size(t)));
        Cry(sound, 0.06f, 1.25f, throat, t => (low * 1.034f * Up(t), 0.6f * Size(t)));
        // Below it something that is not a voice.
        Rub(sound, 0.1f, 1.1f, throat, t => (low * 0.25f * Up(t), 0.55f * Size(t)), 0.55f, 0.6f);
        Hiss(sound, 0.04f, 1.35f, t => (2300f + 1500f * Hump(t), 1.4f, 0.4f * Size(t)));
        return sound;
    }

    // Vocal cords wide open: every beat of them rings in the throat, and none is quite as the one before.
    static void Cry(float[] sound, float at, float length, (float tone, float ring, float size)[] throat, Func<float, (float tone, float size)> pace)
    {
        Filter[] rings = Array.ConvertAll(throat, _ => new Filter());
        int first = (int)(at * Rate), count = Mathf.Min((int)(length * Rate), sound.Length - first);
        float turn = 0f, off = 1f, beat = 1f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count, was = turn;
            (float tone, float size) = pace(t);
            turn = (turn + tone * off * (1f + 0.025f * Mathf.Sin(Circle * 7f * i / Rate)) / Rate) % 1f;
            if (turn < was) (off, beat) = (R(0.97f, 1.03f), R(0.65f, 1f));
            float raw = (1f - 2f * turn) * beat;
            for (int k = 0; k < rings.Length; k++)
            {
                rings[k].Pass(raw, throat[k].tone, throat[k].ring);
                sound[first + i] += rings[k].Band * throat[k].size * size;
            }
        }
    }

    // Twine that is pulled through old skin, one stitch after another.
    static float[] Strings()
    {
        float[] sound = Empty(1.3f);
        Rub(sound, 0f, 1.1f, Plank, t => (14f + 60f * t, 0.3f + 0.3f * t), 2.1f, 0.35f);
        Lay(sound, 0.05f, "Cloth rubbed 1", 0f, 0.9f, 0.6f, t => 0.35f * Hump(t));
        for (int k = 0; k < 5; k++)
        {
            float at = 0.12f + k * R(0.17f, 0.21f);
            Burst(sound, at, R(1300f, 2100f), 2f, 170f, R(0.6f, 1.1f));
            Burst(sound, at, R(260f, 380f), 2f, 90f, 0.6f);
            Lay(sound, at, "Slime 2", 0f, 0.2f, R(1f, 1.3f), t => 0.35f * (1f - t));
        }
        return sound;
    }

    // ---- What she puts down

    static float[] Clacks()
    {
        float[] sound = Empty(0.6f);
        foreach ((float at, float loud) in new[] { (0f, 1f), (R(0.05f, 0.08f), 0.7f), (R(0.13f, 0.17f), 0.25f) })
        {
            Burst(sound, at, R(420f, 520f), 1.6f, 70f, 1.2f * loud);
            Burst(sound, at, R(1250f, 1600f), 2f, 110f, 0.8f * loud);
            Burst(sound, at, R(2600f, 3300f), 1.4f, 190f, 0.4f * loud);
        }
        return sound;
    }

    static float[] Tips()
    {
        float[] sound = Empty(1.9f);
        Rub(sound, 0f, 0.35f, Hinge, t => (30f + 90f * t, 0.5f * Hump(t)), 0.7f, 0.6f);
        Lay(sound, 0.05f, "Cloth 2", 0f, 0.5f, 0.7f, t => 0.8f * (1f - t));
        Lay(sound, 0.22f, "Thing falls 2", 0f, 0.8f, 0.62f, t => 1f * (1f - t));
        Lay(sound, 0.3f, "Cloth lands 1", 0f, 0.6f, 0.8f, t => 1f * (1f - t));
        Thud(sound, 0.24f, 72f, 9f, 1.6f);
        Lay(sound, 0.3f, "Metal falls 3", 0f, 1.1f, 0.8f, t => 0.35f * (1f - t));
        Lay(sound, 0.35f, "Splash 7", 0f, 0.9f, 0.7f, t => 0.55f * (1f - t));
        return sound;
    }

    static float[] Grabs()
    {
        float[] sound = Empty(0.8f);
        Lay(sound, 0f, "Cloth 1", 0f, 0.5f, 0.95f, t => 1f * (1f - t));
        Lay(sound, 0.06f, "Cloth 4", 0f, 0.5f, 0.75f, t => 0.8f * (1f - t));
        Burst(sound, 0f, 85f, 0.8f, 20f, 1.6f);
        // Rubber that is stretched.
        Rub(sound, 0.05f, 0.4f, new[] { (310f, 8f, 1f), (720f, 10f, 0.8f), (1400f, 9f, 0.4f) }, t => (55f + 60f * t, 0.4f * Hump(t)), 1f, 0.5f);
        return sound;
    }
}
