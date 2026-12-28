using UnityEditor;
using UnityEngine;
using static SoundKit;

// The bomb on its way: taken up, rolled, nearly falling, chained to the door, set down, and the fuse that runs out. And the morning behind the door.
public static class BombRunSound
{
    [MenuItem("Hotel/Night/Bomb run sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Fuse ticks", 0.5f, () => InRoom(Tick(), 0.7f, 0.5f, 0.08f));
        batch.Four("Bomb lurches", 0.7f, () => InRoom(Lurch(), 2.4f, 1f, 0.16f));
        batch.Four("Bomb lands", 0.85f, () => InRoom(Land(), 2.2f, 1.2f, 0.18f));
        batch.Four("Bomb taken up", 0.5f, () => InRoom(TakenUp(), 1.8f, 0.8f, 0.12f));
        batch.Air("Bomb rolls", 0.1f, Rolls, AudioClipLoadType.DecompressOnLoad);
        batch.Four("Bomb chained", 0.6f, () => InRoom(Chained(), 1.6f, 0.9f, 0.14f));
        batch.Short("Ears ring", 0.22f, () => InRoom(Rings(), 5.5f, 0.4f, 0.04f));
        batch.Short("Lord laughs", 0.95f, () => InRoom(VillainSound.Laugh(LordDinner.Laugh, 0, LordDinner.Laugh.Length - 1), 6.4f, 1.1f, 0.3f));
        batch.Four("Candle dies", 0.4f, () => InRoom(Dies(), 0.9f, 0.6f, 0.12f));
        batch.Short("Lord laughs close", 0.95f, () => InRoom(VillainSound.Laugh(LordDinner.Near, 0, LordDinner.Near.Length - 1), 2f, 0.25f, 0.05f));
        batch.Short("Guests arrive", 0.5f, () => InRoom(Guests(), 11f, 2.2f, 0.3f));
        batch.Air("Morning birds", 0.05f, Birds);
        return batch.Report;
    }

    // After something far too loud: one high tone that beats against itself and goes, and the own blood under it.
    static float[] Rings()
    {
        float[] sound = Empty(5.5f);
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Track.Rate, falls = Mathf.Clamp01(t * 6f) * Mathf.Exp(-t * 0.62f) * Mathf.Clamp01((5.5f - t) * 2f);
            sound[i] = falls * (0.6f * Mathf.Sin(2f * Mathf.PI * 4180f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * 4187f * t) + 0.12f * Mathf.Sin(2f * Mathf.PI * 6240f * t));
        }
        for (int beat = 0; beat < 5; beat++) Thud(sound, 0.5f + beat * 0.85f, 46f, 9f, 0.7f * Mathf.Exp(-beat * 0.5f));
        return sound;
    }

    // A flame that goes out by itself: a puff, and the wick that hisses after it.
    static float[] Dies()
    {
        float[] sound = Empty(0.6f);
        Burst(sound, 0f, R(380f, 520f), 1.2f, 22f, 0.9f);
        Burst(sound, 0.03f, R(3800f, 5200f), 1.5f, 9f, 0.16f);
        return sound;
    }

    // From behind two walls: a car comes up the gravel and stops, its doors fall shut one after the other, and people who know nothing walk to the door and laugh. When it opens they are heard as they are.
    static float[] Guests()
    {
        float[] sound = Empty(10.6f);
        float turn = 0f;
        for (int i = 0; i < 3.3f * Track.Rate; i++)
        {
            float at = i / (float)Track.Rate, near = Mathf.Clamp01(at / 2.4f);
            turn += Mathf.Lerp(17f, 9f, near) / Track.Rate;
            float t = turn - Mathf.Floor(turn);
            sound[i] += 0.8f * near * near * Mathf.Clamp01((3.3f - at) * 8f) * Mathf.Exp(-t * 4f) * Mathf.Sin(t * 2f * Mathf.PI * 2.5f);
        }
        Hiss(sound, 0f, 2.7f, t => (1300f, 0.6f, 0.5f * t * Mathf.Clamp01((1f - t) * 5f)));
        foreach ((float at, float pitch) in new[] { (3.3f, 1f), (3.85f, 0.92f), (4.6f, 1.06f) }) Lay(sound, NightSound.VanDoor(pitch), at, 1.6f);
        foreach ((float from, float pace) in new[] { (5f, 0.54f), (5.2f, 0.49f), (5.9f, 0.58f) })
            for (float at = from; at < 9.9f; at += pace * R(0.95f, 1.05f)) for (int grain = 0; grain < 7; grain++) Burst(sound, at + R(0f, 0.11f), R(900f, 3200f), 0.9f, R(30f, 80f), R(0.15f, 0.5f));
        Lay(sound, VillainSound.Laugh(Friends(235f), 0, 4), 5.7f, 0.5f);
        Lay(sound, VillainSound.Laugh(Friends(150f), 0, 3), 6.5f, 0.55f);
        Lay(sound, VillainSound.Laugh(Friends(265f), 0, 5), 8.3f, 0.5f);
        Filter one = new Filter(), two = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float tone = Mathf.Lerp(480f, 2600f, Mathf.Clamp01((i / (float)Track.Rate - 8.6f) / 1.2f));
            one.Pass(sound[i], tone, 0.7f);
            two.Pass(one.Low, tone, 0.7f);
            sound[i] = two.Low;
        }
        return sound;
    }

    static DinnerLaugh.Ha[] Friends(float pitch)
    {
        var all = new DinnerLaugh.Ha[6];
        for (int i = 0; i < all.Length; i++) all[i] = new DinnerLaugh.Ha { At = i * 0.19f, Length = 0.12f, Pitch = pitch * (1.1f - 0.05f * i) * R(0.97f, 1.03f), Loud = 0.4f - 0.04f * i };
        return all;
    }

    static void Lay(float[] on, float[] what, float at, float size)
    {
        int first = (int)(at * Track.Rate);
        for (int i = 0; i < what.Length && first + i < on.Length; i++) on[first + i] += what[i] * size;
    }

    static float[] Tick()
    {
        float[] sound = Empty(0.3f);
        Burst(sound, 0f, 3300f, 2.5f, 170f, 0.8f);
        Iron(sound, 0f, R(1900f, 2050f), 80f, 0.6f);
        Iron(sound, 0.012f, 940f, 60f, 0.4f);
        return sound;
    }

    // Everything on it slides to one side, the bell rings once by itself, and the poles creak.
    static float[] Lurch()
    {
        float[] sound = Empty(1.9f);
        Rub(sound, 0f, 0.7f, Plank, t => (Mathf.Lerp(34f, 15f, t), Hump(t)), R(0.6f, 0.8f), 1f);
        float at = 0.08f;
        for (int k = 0; k < 9; k++)
        {
            Iron(sound, at, R(420f, 2400f), R(16f, 38f), R(0.2f, 0.6f) * (1f - k * 0.08f));
            if (k % 3 == 0) Thud(sound, at, R(90f, 150f), 26f, 0.5f);
            at += R(0.04f, 0.13f);
        }
        foreach ((float tone, float fall, float size) in new[] { (523f, 2.4f, 0.4f), (631f, 2.9f, 0.24f), (1050f, 3.8f, 0.22f) }) Ring(sound, 0.32f, tone, fall, size);
        return sound;
    }

    static float[] Land()
    {
        float[] sound = Empty(1.6f);
        for (int hop = 0; hop < 3; hop++)
        {
            float at = hop == 0 ? 0f : hop == 1 ? 0.16f : 0.25f, loud = Mathf.Pow(0.45f, hop);
            Thud(sound, at, R(52f, 64f), 12f, 1.2f * loud);
            Thud(sound, at, R(130f, 170f), 22f, 0.8f * loud);
            Burst(sound, at, 1200f, 1f, 50f, 0.5f * loud);
            Iron(sound, at + 0.01f, R(320f, 460f), 14f, 0.6f * loud);
        }
        for (int k = 0; k < 7; k++) Iron(sound, R(0.02f, 0.5f), R(900f, 2600f), 36f, R(0.1f, 0.3f));
        return sound;
    }

    static float[] TakenUp()
    {
        float[] sound = Empty(1.3f);
        Rub(sound, 0f, 0.8f, Plank, t => (Mathf.Lerp(14f, 30f, t), Hump(t)), R(0.7f, 0.9f), 1f);
        for (int k = 0; k < 6; k++) Iron(sound, 0.1f + k * R(0.07f, 0.13f), R(600f, 2100f), 32f, R(0.12f, 0.35f));
        return sound;
    }

    // Four small iron wheels over stone, one of them squeaks, and everything on it rattles.
    static Track Rolls()
    {
        const float length = 4f;
        Track loop = Blow(length, ear =>
        {
            Filter low = new Filter(), grain = new Filter();
            float rough = 1f, next = 0f;
            return (t, noise) =>
            {
                if (t >= next) (rough, next) = (R(0.5f, 1f), t + R(0.03f, 0.08f));
                low.Pass(noise * rough, 120f, 1.4f);
                grain.Pass(noise * rough, 640f, 0.9f);
                return low.Band * 1.1f + grain.Band * 0.22f;
            };
        });
        Happen(loop, 0.6f, 1f, 0.1f, track =>
        {
            for (float at = 0f; at < length - 0.4f; at += R(0.1f, 0.19f))
            {
                float[] knock = Empty(0.3f);
                Thud(knock, 0f, R(70f, 110f), 30f, R(0.3f, 0.7f));
                Iron(knock, 0.004f, R(500f, 2300f), R(30f, 60f), R(0.08f, 0.3f));
                track.Add(at, knock, 1f, R(-0.3f, 0.3f));
            }
            for (float at = 0.15f; at < length - 0.4f; at += 0.62f)
            {
                float[] squeak = Empty(0.3f);
                Glide(squeak, 0f, 1650f, 1980f, 0.14f, 14f, 0.13f);
                track.Add(at, squeak, 1f, 0.2f);
            }
        });
        return loop;
    }

    static float[] Chained()
    {
        float[] sound = Empty(0.9f);
        for (float at = 0f; at < 0.6f; at += R(0.03f, 0.08f)) Iron(sound, at, R(900f, 3400f), R(26f, 60f), R(0.15f, 0.5f));
        Thud(sound, 0.55f, R(120f, 160f), 24f, 0.8f);
        Iron(sound, 0.56f, R(380f, 520f), 12f, 0.6f);
        return sound;
    }

    // A robin and two that answer, over a soft wind.
    static Track Birds()
    {
        const float length = 16f;
        Track loop = Blow(length, ear =>
        {
            Filter wind = new Filter(), leaves = new Filter();
            return (t, noise) =>
            {
                float gust = Drift(t / length, ear * 0.7f);
                wind.Pass(noise, 260f + 160f * gust, 0.6f);
                leaves.Pass(noise, 2600f, 0.7f);
                return wind.Band * 0.35f * gust + leaves.Band * 0.05f * gust;
            };
        });
        Happen(loop, 1.4f, 1f, 0.3f, track =>
        {
            for (int bird = 0; bird < 3; bird++)
            {
                float at = R(0.2f, 2f), pitch = 2700f + bird * 620f, side = new[] { -0.6f, 0.5f, 0.1f }[bird], loud = new[] { 0.5f, 0.32f, 0.2f }[bird];
                while (at < length - 2f)
                {
                    float[] song = Empty(1.5f);
                    float when = 0f;
                    for (int k = 0; k < (int)R(4f, 10f) && when < 1.2f; k++)
                    {
                        float tone = pitch * R(0.8f, 1.5f);
                        Glide(song, when, tone, tone * R(0.75f, 1.35f), R(0.04f, 0.11f), R(18f, 30f), loud * R(0.5f, 1f));
                        when += R(0.06f, 0.16f);
                    }
                    track.Add(at, song, 1f, side);
                    at += R(1.8f, 4.5f);
                }
            }
        });
        return loop;
    }
}
