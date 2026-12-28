using System;
using UnityEditor;
using UnityEngine;
using static SoundKit;

// What is heard at the tasks of the chair room, the library and the bath house. Where: TableChore, SortChore, SearchChore, DrainChore and PipeChore.
public static class ChairLibraryBathSound
{
    const float HairLoop = 5f, LeakLoop = 7f;

    [MenuItem("Hotel/Night/Sounds for the tasks of chair room, library and bath house")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Gavel", 0.7f, () => InRoom(Gavel(), 3f, 2.4f, 0.4f));
        batch.Short("Case spits", 0.75f, () => InRoom(Spits(), 2.6f, 2f, 0.3f));
        batch.Four("Book coughs", 0.8f, () => InRoom(Coughs(), 1.4f, 1f, 0.12f));
        batch.Air("Book weeps", 0.07f, () => Close(4.6f, Weeps), AudioClipLoadType.DecompressOnLoad);
        batch.Air("Book snores", 0.07f, () => Close(4.4f, Snores), AudioClipLoadType.DecompressOnLoad);
        batch.Air("Book laughs", 0.07f, () => Close(4.2f, Laughs), AudioClipLoadType.DecompressOnLoad);
        batch.Air("Book ticks", 0.05f, () => Close(3f, Ticks), AudioClipLoadType.DecompressOnLoad);
        batch.Air("Book gnaws", 0.05f, () => Close(3.6f, Gnaws), AudioClipLoadType.DecompressOnLoad);
        batch.Air("Book beats", 0.07f, () => Close(3.6f, Beats), AudioClipLoadType.DecompressOnLoad);
        batch.Air("Hair pulled", 0.05f, Hair, AudioClipLoadType.DecompressOnLoad);
        batch.Four("Drain swallows", 0.7f, () => InRoom(Swallows(), 2.6f, 1.9f, 0.28f));
        batch.Short("Drain empties", 0.6f, () => InRoom(Empties(), 4.8f, 1.9f, 0.25f));
        batch.Four("Tap squeaks", 0.35f, () => InRoom(Squeaks(), 1.6f, 1.7f, 0.25f));
        batch.Air("Pipe leaks", 0.07f, Leaks, AudioClipLoadType.DecompressOnLoad);
        batch.Short("Pipe knocks", 0.8f, () => InRoom(Knocks(), 3f, 2f, 0.3f));
        batch.Short("Pipe bursts", 0.85f, () => InRoom(Bursts(), 4f, 2.4f, 0.3f));
        return batch.Report;
    }

    static float[] Gavel()
    {
        float[] sound = Empty(0.8f);
        Thud(sound, 0f, 165f, 20f, 1f);
        foreach ((float tone, float ring, float size) in Plank) Ring(sound, 0f, tone * 1.15f, ring * 2.6f, size * 0.7f);
        Burst(sound, 0f, 2300f, 1.4f, 190f, 0.9f);
        Thud(sound, 0.11f, 180f, 30f, 0.22f);
        return sound;
    }

    // A throat of wood clears itself, and the book hits the floor.
    static float[] Spits()
    {
        float[] sound = Empty(1.3f);
        Rub(sound, 0f, 0.22f, Plank, t => (Mathf.Lerp(40f, 130f, t), 0.6f + 0.4f * t), 0.55f, 1.5f);
        Burst(sound, 0.22f, 420f, 0.8f, 22f, 1.2f);
        Thud(sound, 0.22f, 95f, 14f, 1.1f);
        Thud(sound, 0.62f, 140f, 26f, 0.9f);
        Burst(sound, 0.62f, 1300f, 1f, 70f, 0.6f);
        for (int i = 0; i < 5; i++) Burst(sound, 0.68f + 0.05f * i, R(1700f, 3200f), 1.6f, 90f, 0.12f);
        return sound;
    }

    // With an ear against the leather: nothing of the room.
    static Track Close(float length, Action<Track> things)
    {
        var loop = new Track(length);
        Happen(loop, 0.5f, 1f, 0.06f, things);
        return loop;
    }

    // A throat without words. Of the moment, from 0 to 1: the tone, how far the mouth is open, how much is breath, and how loud.
    static float[] Throat(float length, Func<float, (float tone, float mouth, float breath, float size)> shape)
    {
        float[] sound = Empty(length + 0.1f);
        var low = new Filter();
        var high = new Filter();
        float turn = 0f;
        for (int i = 0; i < (int)(length * Rate); i++)
        {
            (float tone, float mouth, float breath, float size) = shape(i / (length * Rate));
            turn = (turn + tone / Rate) % 1f;
            float air = Mathf.Lerp(2f * turn - 1f, R(-1f, 1f), breath);
            low.Pass(air, 380f + 520f * mouth, 4f);
            high.Pass(air, 1150f + 900f * mouth, 5f);
            sound[i] = (low.Band + 0.5f * high.Band) * size;
        }
        return sound;
    }

    static void Weeps(Track things)
    {
        float at = 0.1f;
        for (int i = 0; i < 3; i++)
        {
            float tone = R(330f, 390f), length = R(0.7f, 0.95f);
            things.Add(at, Throat(length, t =>
            {
                float shakes = Mathf.Sin(Circle * 6.5f * t * length);
                return (tone * (1.12f - 0.35f * t) * (1f + 0.045f * shakes), 0.55f - 0.3f * t, 0.12f + 0.25f * t, Hump(Mathf.Sqrt(t)) * (0.75f + 0.25f * shakes));
            }), 0.9f, 0f);
            // It gets its breath again, in jerks.
            for (int k = 0; k < 3; k++) things.Add(at + length + 0.08f + k * 0.13f, Throat(0.1f, t => (420f, 0.8f, 1f, 0.8f * Hump(t))), 0.5f, 0f);
            at += length + 0.6f;
        }
    }

    static void Snores(Track things)
    {
        for (int i = 0; i < 2; i++)
        {
            things.Add(0.1f + i * 2.2f, Throat(1f, t => (38f + 14f * t, 0.15f + 0.2f * t, 0.35f, 1.3f * Hump(t))), 1f, 0f);
            things.Add(1.3f + i * 2.2f, Throat(0.75f, t => (90f, 0.7f - 0.4f * t, 1f, 0.5f * Hump(t))), 0.6f, 0f);
        }
    }

    static void Laughs(Track things)
    {
        float at = 0.1f;
        foreach (int some in new[] { 7, 5 })
        {
            for (int i = 0; i < some; i++)
            {
                float tone = Mathf.Lerp(215f, 140f, i / (some - 1f)) * R(0.97f, 1.03f);
                things.Add(at, Throat(0.13f, t => (tone * (1.1f - 0.2f * t), 0.8f - 0.4f * t, 0.3f, Hump(Mathf.Sqrt(t)))), 1f - 0.07f * i, 0f);
                at += 0.17f + 0.008f * i;
            }
            at += 0.75f;
        }
    }

    static void Ticks(Track things)
    {
        for (int i = 0; i < 6; i++)
        {
            float[] tick = Empty(0.2f);
            Burst(tick, 0f, i % 2 == 0 ? 2600f : 1900f, 2.5f, 160f, 1f);
            Iron(tick, 0f, i % 2 == 0 ? 900f : 760f, 60f, 0.4f);
            things.Add(0.05f + i * 0.5f, tick, 0.9f, 0f);
        }
    }

    static void Gnaws(Track things)
    {
        for (float at = 0.05f; at < 3.3f; at += R(0.09f, 0.14f))
        {
            if (R(0f, 1f) < 0.22f) at += R(0.15f, 0.3f);
            float[] bite = Empty(0.12f);
            Rub(bite, 0f, 0.07f, Plank, t => (R(150f, 260f), Hump(t)), 2.4f, 1f);
            Burst(bite, 0.03f, R(1800f, 3200f), 1.4f, 110f, 0.5f);
            things.Add(at, bite, R(0.5f, 1f), 0f);
        }
    }

    static void Beats(Track things)
    {
        for (int i = 0; i < 4; i++)
            foreach ((float later, float tone, float size) in new[] { (0f, 58f, 1f), (0.24f, 72f, 0.6f) })
            {
                float[] beat = Empty(0.4f);
                Thud(beat, 0f, tone, 13f, 1f);
                things.Add(0.05f + i * 0.9f + later, beat, size, 0f);
            }
    }

    static float[] Coughs()
    {
        float[] sound = Empty(1.1f);
        foreach (float at in new[] { 0.02f, R(0.36f, 0.46f) })
        {
            float tone = R(120f, 160f);
            float[] one = Throat(0.26f, t => (tone * (1.3f - 0.5f * t), 0.9f - 0.6f * t, 0.65f, Mathf.Pow(1f - t, 1.5f) * Mathf.Clamp01(t * 40f)));
            for (int i = 0; i < one.Length; i++) sound[(int)(at * Rate) + i] += one[i];
            Burst(sound, at, 900f, 0.8f, 30f, 0.9f);
        }
        return sound;
    }

    // Three, far away in the iron, and slowly.
    static float[] Knocks()
    {
        float[] sound = Empty(2.4f);
        for (int i = 0; i < 3; i++)
        {
            Iron(sound, 0.05f + 0.62f * i, 210f, 9f, 0.9f);
            Thud(sound, 0.05f + 0.62f * i, 95f, 16f, 0.8f);
        }
        return sound;
    }

    // Wet, through iron, a hand at a time.
    static Track Hair()
    {
        Track loop = Blow(HairLoop, ear =>
        {
            Filter wet = new Filter(), thin = new Filter();
            return (at, noise) =>
            {
                float gust = Drift(at / HairLoop, 3f + ear);
                wet.Pass(noise, 480f + 420f * gust, 3.2f);
                thin.Pass(noise, 3600f, 1.4f);
                return wet.Band * (0.15f + 0.6f * gust * gust) + thin.Band * 0.07f * gust;
            };
        });
        Happen(loop, 1f, 0.9f, 0.2f, things =>
        {
            for (float at = 0f; at < HairLoop; at += R(0.05f, 0.22f))
            {
                float tone = R(260f, 700f);
                float[] smack = Empty(0.25f);
                Glide(smack, 0f, tone, tone * R(1.6f, 2.6f), R(0.03f, 0.07f), 45f, 0.8f);
                Burst(smack, 0f, tone * 4f, 1.6f, 90f, 0.7f);
                things.Add(at, smack, R(0.1f, 0.5f), R(-0.4f, 0.4f));
            }
        });
        return loop;
    }

    // It takes a breath and gulps.
    static float[] Swallows()
    {
        float[] sound = Empty(1.5f);
        Hiss(sound, 0f, 0.35f, t => (300f + 900f * t, 2.4f, 0.9f * t * t));
        float at = 0.34f;
        for (int i = 0; i < 5; i++)
        {
            float tone = R(85f, 130f) * (1f - 0.06f * i);
            Glide(sound, at, tone, tone * R(1.9f, 2.6f), 0.13f, 13f, 1f / (1f + 0.35f * i));
            Burst(sound, at + 0.03f, tone * 6f, 1.4f, 40f, 0.5f / (1f + 0.4f * i));
            at += R(0.12f, 0.19f);
        }
        return sound;
    }

    // Round and round, faster and higher, and then nothing but a throat.
    static float[] Empties()
    {
        float[] sound = Empty(3.6f);
        Hiss(sound, 0f, 2.6f, t => (Mathf.Lerp(420f, 1250f, t * t) * (1f + 0.25f * Mathf.Sin(Circle * Mathf.Lerp(3f, 11f, t) * t * 2f)), 2.6f, 0.55f * Mathf.Sin(Mathf.Clamp01(t * 1.1f) * Mathf.PI * 0.5f) * (1f - Mathf.Pow(t, 6f))));
        for (float at = 0.1f; at < 2.6f; at += R(0.05f, 0.16f)) Glide(sound, at, R(140f, 380f), R(400f, 900f), 0.07f, 28f, R(0.1f, 0.45f));
        for (int i = 0; i < 4; i++) Glide(sound, 2.55f + 0.17f * i, 120f - 9f * i, 270f - 20f * i, 0.13f, 13f, 0.9f / (1f + 0.3f * i));
        return sound;
    }

    static float[] Squeaks()
    {
        float[] sound = Empty(0.6f);
        float from = R(55f, 80f);
        Rub(sound, 0f, R(0.22f, 0.36f), Hinge, t => (from * (1f + 0.7f * t), 0.5f + 0.5f * Hump(t)), R(0.9f, 1.15f), 1f);
        Iron(sound, R(0.2f, 0.3f), R(330f, 420f), 26f, 0.3f);
        return sound;
    }

    // Water under pressure out of a crack, against tiles.
    static Track Leaks()
    {
        Track loop = Blow(LeakLoop, ear =>
        {
            Filter jet = new Filter(), splash = new Filter(), pipe = new Filter();
            return (at, noise) =>
            {
                float gust = Drift(at / LeakLoop, 5f + ear);
                jet.Pass(noise, 4200f + 900f * gust, 0.8f);
                splash.Pass(noise, 1300f + 500f * gust, 0.7f);
                pipe.Pass(noise, 260f, 7f);
                return jet.Band * 0.35f + splash.Band * (0.25f + 0.2f * gust) + pipe.Band * 0.35f;
            };
        });
        Happen(loop, 1.4f, 0.8f, 0.3f, things =>
        {
            for (float at = 0f; at < LeakLoop; at += R(0.06f, 0.3f)) things.Add(at, Drop(R(500f, 1400f)), R(0.08f, 0.3f), R(-0.6f, 0.6f));
        });
        return loop;
    }

    // The iron knocks through the whole wall, and then the steam.
    static float[] Bursts()
    {
        float[] sound = Empty(3f);
        Thud(sound, 0f, 62f, 7f, 1.2f);
        Iron(sound, 0f, 145f, 5f, 1f);
        Iron(sound, 0.13f, 190f, 7f, 0.6f);
        Iron(sound, 0.31f, 160f, 8f, 0.4f);
        Hiss(sound, 0.02f, 2.7f, t => (Mathf.Lerp(5200f, 1700f, Mathf.Sqrt(t)), 0.6f, 1.1f * Mathf.Clamp01(t * 60f) * Mathf.Pow(1f - t, 1.8f)));
        return sound;
    }
}
