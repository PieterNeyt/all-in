using UnityEngine;
using static SoundKit;

// The armoury: cold air between plates that hang still, a suit that sets its foot down, and helmets.
public static class ArmourySound
{
    const float Loop = 48f;

    static readonly (float tone, float ring, float size)[] Sheet = { (286f, 13f, 1f), (612f, 17f, 0.7f), (1043f, 21f, 0.45f), (1710f, 26f, 0.22f) };

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Air("Room armoury", 0.014f, Air);
        batch.Four("Suit settles", 0.4f, () => InRoom(Settles(1f), 2.6f, 2.2f, 0.35f));
        batch.Short("Suits stand", 0.6f, () => InRoom(AllSettle(), 5f, 2.6f, 0.45f));
        batch.Four("Helmet lifted", 0.35f, () => InRoom(Lifted(), 1.6f, 2f, 0.25f));
        batch.Air("Helmet turns", 0.05f, Turns);
        batch.Four("Helmet locks", 0.55f, () => InRoom(Locks(), 2.2f, 2.2f, 0.3f));
        batch.Four("Helmet falls", 0.8f, () => InRoom(Falls(), 3.4f, 2.6f, 0.4f));
        batch.Short("Hair slides", 0.5f, () => InRoom(HairSlides(), 3f, 2f, 0.25f));
        batch.Four("Suit heaved", 0.6f, () => InRoom(Heaved(), 2.4f, 2.2f, 0.35f));
        batch.Short("Suit slips", 0.9f, () => InRoom(Slips(), 3.4f, 2.6f, 0.4f));
        batch.Short("Suit breathes", 0.5f, () => InRoom(Breathes(), 4f, 2.2f, 0.3f));
        return batch.Report;
    }

    // A draught low along the floor, a chain that turns, and now and then a plate that gives a little.
    static Track Air()
    {
        Track loop = Blow(Loop, ear =>
        {
            Filter chest = new Filter(), hollow = new Filter();
            float seed = 8.1f + ear * 0.7f;
            return (at, noise) =>
            {
                float gust = Drift(at / Loop, seed);
                chest.Pass(noise, 110f + 70f * gust, 0.8f);
                hollow.Pass(noise, 340f + 120f * gust, 14f);
                return chest.Low * (0.3f + 0.4f * gust) + hollow.Band * 0.04f * gust * gust;
            };
        });
        Happen(loop, 2.2f, 0.4f, 0.4f, things =>
        {
            foreach ((float at, float side) in new[] { (8.4f, -0.7f), (21.7f, 0.6f), (37.9f, 0.2f) }) things.Add(at, Settles(0.6f), 0.09f, side);
            foreach (float at in new[] { 15.2f, 30.6f, 43.1f })
            {
                float[] chain = Empty(1.4f);
                Rub(chain, 0f, 1.1f, Hinge, t => (12f + 6f * t, Hump(t)), 1.3f, 0.6f);
                things.Add(at, chain, 0.08f, -0.2f);
            }
            // Behind one of the visors, once in every round.
            float[] breath = Empty(3f);
            Hiss(breath, 0f, 1.1f, t => (520f + 200f * t, 1.4f, 0.8f * Hump(t)));
            Hiss(breath, 1.4f, 1.4f, t => (430f - 120f * t, 1.6f, Hump(Mathf.Sqrt(t))));
            things.Add(26.2f, breath, 0.12f, 0.8f);
        });
        return loop;
    }

    // Plate on plate, softly, and then the foot.
    static float[] Settles(float weight)
    {
        float[] sound = Empty(1.2f);
        float at = 0f;
        for (int i = 0; i < 4; i++)
        {
            foreach ((float tone, float ring, float size) in Sheet) Ring(sound, at, tone * R(1.1f, 1.6f), ring * 1.6f, size * R(0.15f, 0.35f));
            Burst(sound, at, R(2200f, 3400f), 2f, 150f, 0.15f);
            at += R(0.04f, 0.12f);
        }
        Thud(sound, at, 105f, 24f, 0.6f * weight);
        Iron(sound, at, R(420f, 480f), 20f, 0.25f);
        return sound;
    }

    // The whole row puts itself straight, from the banner to the door.
    static float[] AllSettle()
    {
        float[] sound = Empty(3.4f);
        for (int i = 0; i < 9; i++)
        {
            float at = 0.24f * i + R(0f, 0.05f);
            foreach ((float tone, float ring, float size) in Sheet) Ring(sound, at, tone * R(1f, 1.4f), ring * 1.5f, size * 0.3f);
            Thud(sound, at + 0.05f, R(90f, 115f), 22f, 0.5f);
        }
        return sound;
    }

    static float[] Lifted()
    {
        float[] sound = Empty(0.9f);
        Rub(sound, 0f, 0.16f, Sheet, t => (60f, 1f - t), 1.2f, 0.5f);
        foreach ((float tone, float ring, float size) in Sheet) Ring(sound, 0.13f, tone * R(1.2f, 1.3f), ring, size * 0.5f);
        return sound;
    }

    static Track Turns()
    {
        var loop = new Track(4f);
        Happen(loop, 1.4f, 1f, 0.2f, things =>
        {
            float[] grates = Empty(5f);
            Rub(grates, 0f, 4.8f, Sheet, t => (27f + 9f * Mathf.Sin(t * 19f), 0.5f + 0.3f * Mathf.Sin(t * 31f)), 1.4f, 0.6f);
            things.Add(0f, grates, 1f);
        });
        return loop;
    }

    static float[] Locks()
    {
        float[] sound = Empty(1.2f);
        Rub(sound, 0f, 0.12f, Sheet, t => (90f, 1f), 1.1f, 0.5f);
        Iron(sound, 0.12f, R(610f, 660f), 15f, 0.8f);
        Thud(sound, 0.12f, 150f, 30f, 0.7f);
        Iron(sound, 0.21f, R(1500f, 1700f), 34f, 0.35f);
        return sound;
    }

    // The plates take the weight, the chain runs back into the wall, and it settles.
    static float[] Heaved()
    {
        float[] sound = Empty(1.7f);
        Rub(sound, 0f, 0.7f, Sheet, t => (34f + 20f * t, Hump(t)), 1.2f, 0.6f);
        for (int i = 0; i < 6; i++) Iron(sound, 0.16f + 0.085f * i, R(880f, 1080f), 26f, 0.3f);
        Thud(sound, 0.76f, 92f, 20f, 0.8f);
        foreach ((float tone, float ring, float size) in Sheet) Ring(sound, 0.77f, tone * R(0.8f, 0.9f), ring, size * 0.45f);
        return sound;
    }

    // It drops back into its chain, which stops it hard.
    static float[] Slips()
    {
        float[] sound = Empty(2.4f);
        for (int i = 0; i < 9; i++) Iron(sound, 0.028f * i, R(900f, 1300f), 28f, 0.45f);
        Iron(sound, 0.28f, 410f, 7f, 1f);
        Thud(sound, 0.28f, 80f, 14f, 1f);
        for (int i = 0; i < 5; i++) foreach ((float tone, float ring, float size) in Sheet) Ring(sound, 0.3f + 0.13f * i, tone * R(0.9f, 1.2f), ring, size * 0.6f / (i + 1f));
        return sound;
    }

    // Behind the visor: in, a while nothing, and long out.
    static float[] Breathes()
    {
        float[] sound = Empty(3.4f);
        Hiss(sound, 0f, 0.7f, t => (620f + 260f * t, 1.6f, 0.7f * Hump(t)));
        Hiss(sound, 1.25f, 1.9f, t => (480f - 190f * t, 1.8f, Hump(Mathf.Sqrt(t))));
        HookSound.Voice(sound, 1.3f, 1.7f, 1f, t => (92f - 22f * t, 0.2f * Hump(t), 0.5f * Hump(Mathf.Sqrt(t))));
        return sound;
    }

    // Falls on stone, jumps up three times and rolls to a stop.
    static float[] Falls()
    {
        float[] sound = Empty(2.4f);
        float at = 0.42f;
        for (int i = 0; i < 4; i++)
        {
            float size = Mathf.Pow(0.6f, i);
            Iron(sound, at, R(500f, 620f), 9f, size);
            foreach ((float tone, float ring, float loud) in Sheet) Ring(sound, at, tone * R(0.95f, 1.1f), ring * 0.6f, loud * 0.6f * size);
            Thud(sound, at, 140f, 30f, 0.6f * size);
            at += 0.3f * Mathf.Pow(0.62f, i);
        }
        Rub(sound, at, 0.6f, Sheet, t => (18f - 8f * t, 1f - t), 1f, 0.5f);
        return sound;
    }

    // Something dry comes loose inside, and slides.
    static float[] HairSlides()
    {
        float[] sound = Empty(2f);
        for (int i = 0; i < 9; i++) Burst(sound, 0.02f * i + R(0f, 0.02f), R(700f, 1500f), 2f, 120f, 0.4f);
        Hiss(sound, 0.15f, 1.3f, t => (Mathf.Lerp(1900f, 900f, t), 1.2f, 0.7f * Hump(t)));
        HookSound.Voice(sound, 0.3f, 1.2f, 1f, t => (150f - 40f * t, 0.12f * Hump(t), 0.5f * Hump(t)));
        return sound;
    }
}
