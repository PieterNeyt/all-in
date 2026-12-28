using UnityEditor;
using UnityEngine;
using static SoundKit;

// Whoever knocks between two nights: the door, a veil of coins, cards, wooden legs, an old camera, and what the cards of the fortune teller let you hear. No words. When what plays: Visitors.
public static class VisitorSound
{
    // The tune of the small orchestra: semitones above its lowest note, in eighths; below 0 is silence. The bass goes with it, one note in a bar of three.
    static readonly int[] tune = { 12, 16, 19, 24, -1, 19, 21, 19, 17, 16, -1, 12, 14, 17, 21, 26, -1, 21, 23, 21, 19, 17, -1, 14, 16, 19, 24, 28, -1, 24, 26, 24, 23, 21, 19, 17, 16, 14, 11, 7, 11, 14, 12, -1, 12, 12, -1, -1 }, bass = { 0, 0, 5, 0, 2, 5, 7, 2, 0, 9, 5, 7, 2, 7, 0, 0 };
    const float Eighth = 0.135f;

    [MenuItem("Hotel/Night/Visitor sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Visitor knocks", 0.75f, () => InRoom(Knocks(), 3f, 1.5f, 0.2f));
        batch.Short("Visitor bangs", 0.9f, () => InRoom(Bangs(), 3.4f, 1.6f, 0.22f));
        batch.Four("Visitor coins", 0.4f, () => InRoom(Coins(), 1.8f, 1.1f, 0.14f));
        batch.Four("Visitor card", 0.45f, () => InRoom(Card(), 0.7f, 0.8f, 0.12f));
        batch.Four("Visitor leg", 0.5f, () => InRoom(Leg(), 0.9f, 1f, 0.15f));
        batch.Short("Visitor winds", 0.45f, () => InRoom(Winds(), 1.6f, 0.9f, 0.12f));
        batch.Short("Visitor flash", 0.9f, () => InRoom(Flash(), 3f, 1.5f, 0.2f));
        batch.Four("Visitor wet step", 0.4f, () => InRoom(WetStep(), 1.3f, 0.9f, 0.12f));
        batch.Four("Visitor quack", 0.6f, () => InRoom(Quack(), 0.6f, 0.7f, 0.1f));
        batch.Air("Visitor breath", 0.035f, Breath);
        batch.Air("Visitor orchestra", 0.09f, Orchestra);
        return batch.Report;
    }

    static void Wood(float[] sound, float at, float tone, float size)
    {
        Thud(sound, at, tone, 24f, 0.7f * size);
        foreach ((float body, float ring, float loud) in Plank) Ring(sound, at + 0.001f, body * tone / 110f, ring * 4f, 0.16f * loud * size);
        Burst(sound, at, 1500f, 0.9f, 160f, 0.5f * size);
    }

    // Polite, and far too slow.
    static float[] Knocks()
    {
        float[] sound = Empty(2.2f);
        for (int i = 0; i < 3; i++) Wood(sound, 0.02f + i * 0.62f, 104f - 4f * i, 1f - 0.08f * i);
        return sound;
    }

    static float[] Bangs()
    {
        float[] sound = Empty(2.4f);
        float at = 0.02f;
        for (int i = 0; i < 6; i++, at += R(0.2f, 0.34f))
        {
            Wood(sound, at, R(58f, 70f), R(0.85f, 1.1f));
            for (int k = 0; k < 4; k++) Iron(sound, at + R(0.02f, 0.09f), R(700f, 1700f), 40f, R(0.05f, 0.13f));
        }
        return sound;
    }

    static float[] Coins()
    {
        float[] sound = Empty(1.1f);
        for (int i = 0; i < 34; i++)
        {
            float t = R(0f, 1f);
            Iron(sound, 0.75f * t * t, R(2800f, 6200f), R(28f, 60f), R(0.05f, 0.2f) * (1f - 0.6f * t));
        }
        return sound;
    }

    static float[] Card()
    {
        float[] sound = Empty(0.35f);
        Hiss(sound, 0f, 0.13f, t => (2600f + 2400f * t, 0.8f, 0.5f * Hump(t)));
        Burst(sound, 0.13f, R(1900f, 2500f), 1f, 120f, 1.1f);
        Thud(sound, 0.131f, 210f, 70f, 0.25f);
        return sound;
    }

    // Wood with a claw of brass on a stone floor.
    static float[] Leg()
    {
        float[] sound = Empty(0.5f);
        Wood(sound, 0f, R(150f, 185f), 0.7f);
        Iron(sound, 0.003f, R(1700f, 2300f), 55f, 0.22f);
        Rub(sound, 0.05f, 0.22f, Plank, t => (46f * (1f - 0.5f * t), Hump(t)), R(1.2f, 1.5f), 0.35f);
        return sound;
    }

    static float[] Winds()
    {
        float[] sound = Empty(1.1f);
        TurnSound.Lay(sound, 0f, TurnSound.Read("Camera winds and clicks"), 0f, 0.8f, _ => 0.7f, _ => 1f);
        return sound;
    }

    // The shutter, and the powder that goes up at once.
    static float[] Flash()
    {
        float[] sound = Empty(2f);
        TurnSound.Lay(sound, 0f, TurnSound.Read("Camera winds and clicks"), 0.19f, 0.2f, _ => 0.8f, _ => 0.6f);
        Burst(sound, 0.03f, 260f, 0.6f, 11f, 1.8f);
        Burst(sound, 0.03f, 1800f, 0.5f, 26f, 1.2f);
        Hiss(sound, 0.05f, 1.4f, t => (3400f - 2000f * t, 0.6f, 0.3f * (1f - t) * (1f - t)));
        for (int i = 0; i < 14; i++) Burst(sound, R(0.15f, 1.1f), R(2500f, 5000f), 1.5f, 240f, R(0.1f, 0.35f));
        return sound;
    }

    static float[] WetStep()
    {
        float[] sound = Empty(0.8f);
        TurnSound.Lay(sound, 0f, TurnSound.Read("Shoe mud"), 0f, 0.4f, _ => R(0.98f, 1f), _ => 0.9f);
        for (int i = 0; i < 4; i++) Glide(sound, R(0.2f, 0.6f), R(700f, 1100f), R(1500f, 2100f), 0.04f, 60f, 0.12f);
        return sound;
    }

    // A reed that is pinched, through a wide open beak.
    static float[] Quack()
    {
        float length = R(0.17f, 0.24f), pitch = R(205f, 250f), turn = 0f;
        float[] sound = Empty(0.4f);
        Filter throat = new Filter(), beak = new Filter();
        for (int i = 0; i < length * Rate; i++)
        {
            float t = i / (length * Rate), open = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.7f));
            turn = (turn + pitch * (1.12f - 0.4f * t) / Rate) % 1f;
            float reed = (turn < 0.22f ? 1f : -0.28f) + 0.2f * R(-1f, 1f);
            throat.Pass(reed, 780f + 520f * open, 4f);
            beak.Pass(reed, 1900f + 600f * open, 6f);
            sound[i] = (throat.Band + 0.8f * beak.Band) * Mathf.Clamp01(t * 14f) * Mathf.Clamp01((1f - t) * 5f);
        }
        return sound;
    }

    // Air through coins, with nobody behind them.
    static Track Breath()
    {
        const float length = 12f;
        Track loop = Blow(length, ear =>
        {
            Filter mouth = new Filter();
            return (at, noise) =>
            {
                float breath = Mathf.Repeat(at / 4f, 1f), size = breath < 0.42f ? Hump(breath / 0.42f) : 0.7f * Hump((breath - 0.48f) / 0.5f);
                mouth.Pass(noise, breath < 0.42f ? 900f + 500f * size : 620f + 200f * size, 1.6f);
                return mouth.Band * size;
            };
        });
        Happen(loop, 0.8f, 0.6f, 0.2f, things =>
        {
            for (int i = 0; i < 26; i++)
            {
                float[] coin = Empty(0.3f);
                Iron(coin, 0f, R(3000f, 6000f), 45f, 0.12f);
                things.Add(R(0f, length), coin, 1f, R(-0.5f, 0.5f));
            }
        });
        return loop;
    }

    // Four who hurry along behind whoever runs: a fiddle, two that pluck, and a drum that is too large.
    static Track Orchestra()
    {
        var loop = new Track(tune.Length * Eighth);
        Happen(loop, 0.7f, 1f, 0.18f, things =>
        {
            for (int i = 0; i < tune.Length; i++)
            {
                float at = i * Eighth;
                if (tune[i] >= 0) things.Add(at + R(0f, 0.008f), Instruments.Strings(60 + tune[i] + R(-0.12f, 0.12f), 0.17f, 0.012f, 0.06f, 4200f), 0.8f, 0.3f);
                int bar = i / 3 % bass.Length;
                if (i % 3 == 0)
                {
                    things.Add(at, Instruments.Pluck(36 + bass[bar], 0.5f, 0.35f), 1.1f, -0.3f);
                    things.Add(at, Instruments.Drum(33f, 0.4f), 0.5f, -0.1f);
                }
                else foreach (int note in new[] { 4, 7 }) things.Add(at, Instruments.Pluck(48 + bass[bar] + note, 0.22f, 0.7f), 0.4f, 0.1f);
            }
        });
        return loop;
    }
}
