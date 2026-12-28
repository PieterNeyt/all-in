using UnityEngine;
using static SoundKit;

// The gambling room: lamps that hum over the felt, bones, skulls, coins and cards, the wheel of meat, and how the pit boss talks and eats.
public static class GambleSound
{
    const float Loop = 40f, Talks = -19f;

    static readonly (float tone, float ring, float size)[] Bone = { (840f, 60f, 1f), (1530f, 80f, 0.7f), (2480f, 95f, 0.4f) };

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Air("Room gambling", 0.012f, Air);
        batch.Four("Gamble coins laid", 0.55f, () => InRoom(Coins(5, 0.05f), 1.2f, 0.9f, 0.15f));
        batch.Short("Gamble coins taken", 0.6f, () => InRoom(Coins(16, 0.035f), 1.8f, 0.9f, 0.15f));
        batch.Four("Gamble bones shaken", 0.6f, () => InRoom(Shaken(), 1.2f, 0.8f, 0.12f));
        batch.Four("Gamble bones land", 0.6f, () => InRoom(Lands(), 0.7f, 0.8f, 0.15f));
        batch.Four("Gamble skull slides", 0.4f, () => InRoom(Slides(), 0.8f, 0.8f, 0.12f));
        batch.Four("Gamble skull set", 0.55f, () => InRoom(Set(), 0.7f, 0.8f, 0.15f));
        batch.Four("Gamble wheel ticks", 0.5f, () => InRoom(Ticks(), 0.4f, 0.8f, 0.15f));
        batch.Four("Gamble riffle", 0.4f, () => InRoom(Riffle(), 1.1f, 0.8f, 0.1f));
        batch.Four("Gamble card", 0.35f, () => InRoom(CardGoes(), 0.5f, 0.8f, 0.1f));
        batch.Four("Gamble knock", 0.6f, () => InRoom(Knock(), 0.6f, 0.8f, 0.2f));
        batch.Four("Gamble bites", 0.8f, () => InRoom(Bites(), 1f, 0.9f, 0.2f));
        batch.Four("Gamble chews", 0.6f, () => InRoom(Chews(), 2.2f, 0.9f, 0.2f));
        batch.Four("Gamble lamp out", 0.6f, () => InRoom(LampOut(), 1.4f, 1f, 0.25f));
        batch.Short("Gamble put out", 0.8f, () => InRoom(PutOut(), 2.6f, 1.2f, 0.3f));
        batch.Four("Gamble guest turns", 0.4f, () => InRoom(GuestTurns(), 1.6f, 1f, 0.3f));
        for (int i = 0; i < GambleWords.Count; i++)
        {
            int line = i;
            batch.Layer(GambleWords.ClipOf(line), Talks, () => Speaks(line));
        }
        return batch.Report;
    }

    static Track Speaks(int line)
    {
        Line said = GambleWords.LineOf(line);
        return InRoom(Babble.SayDealer(said, 900 + line), said.Length + 1.4f, 1.1f, 0.16f);
    }

    // Three lamps that do not quite agree, and heavy cloth that takes the rest. Once in every round somebody lays down a coin who is not there.
    static Track Air()
    {
        Track loop = Blow(Loop, ear =>
        {
            Filter deep = new Filter();
            float seed = 3.7f + ear * 0.9f;
            return (at, noise) =>
            {
                float turn = at / Loop, hum = 0f;
                for (int k = 0; k < 3; k++) hum += Mathf.Sin(Circle * (100f + k * 0.25f) * at) * (0.3f + 0.7f * Drift(turn, seed + k * 2f)) + 0.35f * Mathf.Sin(Circle * (200f + k * 0.5f) * at + k);
                deep.Pass(noise, 150f + 40f * Drift(turn, seed), 0.8f);
                return hum * 0.035f + deep.Low * 0.45f;
            };
        });
        Happen(loop, 1.2f, 0.4f, 0.5f, things =>
        {
            things.Add(11.3f, Coins(1, 0.05f), 0.05f, -0.8f);
            things.Add(29.8f, Coins(3, 0.4f), 0.04f, -0.8f);
            foreach (float at in new[] { 6.2f, 19.5f, 34.1f }) things.Add(at, Settle(R(240f, 330f)), 0.07f, R(-0.6f, 0.6f));
        });
        return loop;
    }

    static float[] Coins(int count, float apart)
    {
        float[] sound = Empty(0.35f + count * apart + 0.3f);
        float at = 0f;
        for (int i = 0; i < count; i++)
        {
            float tone = R(3300f, 4600f), size = R(0.5f, 1f);
            Ring(sound, at, tone, 26f, 0.4f * size);
            Ring(sound, at, tone * 1.52f, 34f, 0.3f * size);
            Ring(sound, at, tone * 2.3f, 48f, 0.15f * size);
            Burst(sound, at, 5200f, 1.2f, 300f, 0.5f * size);
            Thud(sound, at, 190f, 60f, 0.12f * size);
            at += apart * R(0.5f, 1.5f);
        }
        return sound;
    }

    static void Click(float[] sound, float at, float pitch, float size)
    {
        foreach ((float tone, float ring, float loud) in Bone) Ring(sound, at, tone * pitch, ring, loud * size * 0.5f);
        Burst(sound, at, 2600f * pitch, 1.5f, 380f, 0.7f * size);
    }

    static float[] Shaken()
    {
        float[] sound = Empty(0.95f);
        for (float at = 0.02f; at < 0.8f; at += R(0.035f, 0.075f)) Click(sound, at, R(0.8f, 1.2f), R(0.3f, 1f));
        return sound;
    }

    static float[] Lands()
    {
        float[] sound = Empty(0.35f);
        Thud(sound, 0f, 170f, 45f, 0.7f);
        Click(sound, 0f, R(0.75f, 0.95f), 0.5f);
        Click(sound, R(0.05f, 0.09f), R(0.9f, 1.1f), 0.2f);
        return sound;
    }

    static float[] Slides()
    {
        float[] sound = Empty(0.5f);
        Hiss(sound, 0f, 0.36f, t => (900f + 500f * Hump(t), 0.9f, Hump(t)));
        Rub(sound, 0.02f, 0.3f, Bone, t => (70f, 0.4f * Hump(t)), 0.6f, 0.3f);
        return sound;
    }

    static float[] Set()
    {
        float[] sound = Empty(0.4f);
        Thud(sound, 0f, 150f, 40f, 0.6f);
        Click(sound, 0f, 0.6f, 0.6f);
        Click(sound, 0.035f, 0.68f, 0.2f);
        return sound;
    }

    // A bone peg slips from under the hook, and what hangs on the wheel shakes.
    static float[] Ticks()
    {
        float[] sound = Empty(0.2f);
        Click(sound, 0f, R(0.95f, 1.05f), 0.9f);
        Iron(sound, 0.002f, 900f, 60f, 0.25f);
        Burst(sound, 0.01f, 260f, 1f, 60f, 0.5f);
        return sound;
    }

    static float[] Riffle()
    {
        float[] sound = Empty(0.8f);
        float at = 0f;
        for (int i = 0; i < 34; i++)
        {
            float t = i / 33f;
            Burst(sound, at, R(2200f, 3600f), 1.4f, 420f, 0.3f + 0.7f * Hump(t));
            at += Mathf.Lerp(0.024f, 0.012f, t);
        }
        Hiss(sound, at, 0.16f, t => (1500f, 1f, 0.5f * Hump(t)));
        return sound;
    }

    static float[] CardGoes()
    {
        float[] sound = Empty(0.35f);
        Burst(sound, 0f, 3000f, 1.2f, 260f, 0.7f);
        Hiss(sound, 0f, 0.28f, t => (Mathf.Lerp(3200f, 1500f, t), 1f, (1f - t) * 0.8f));
        return sound;
    }

    static float[] Knock()
    {
        float[] sound = Empty(0.4f);
        Thud(sound, 0f, 128f, 34f, 0.8f);
        foreach ((float tone, float ring, float size) in Plank) Ring(sound, 0f, tone * 0.9f, ring * 3.5f, size * 0.3f);
        Click(sound, 0.001f, 0.8f, 0.25f);
        return sound;
    }

    // Teeth on metal.
    static float[] Bites()
    {
        float[] sound = Empty(0.7f);
        Thud(sound, 0f, 120f, 26f, 0.6f);
        for (int i = 0; i < 5; i++) Click(sound, 0.012f * i, R(0.6f, 0.8f), 0.8f);
        for (int i = 0; i < 4; i++) Iron(sound, 0.02f + 0.03f * i, R(1800f, 2600f), 30f, 0.35f);
        Hiss(sound, 0.05f, 0.3f, t => (480f, 1.2f, 0.4f * Hump(t)));
        return sound;
    }

    static float[] Chews()
    {
        float[] sound = Empty(1.9f);
        for (int bite = 0; bite < 3; bite++)
        {
            float at = 0.05f + 0.48f * bite;
            for (int i = 0; i < 9; i++)
            {
                Burst(sound, at + R(0f, 0.16f), R(900f, 2200f), 2.5f, 130f, R(0.3f, 0.8f));
                if (i % 3 == 0) Iron(sound, at + R(0f, 0.16f), R(1500f, 2400f), 38f, 0.2f);
            }
            Hiss(sound, at + 0.12f, 0.22f, t => (420f + 300f * t, 2f, 0.6f * Hump(t)));
        }
        // And it goes down.
        Glide(sound, 1.5f, 210f, 95f, 0.16f, 14f, 0.8f);
        Hiss(sound, 1.52f, 0.2f, t => (380f - 160f * t, 2f, 0.7f * Hump(t)));
        return sound;
    }

    static float[] LampOut()
    {
        float[] sound = Empty(1f);
        Click(sound, 0f, 1.3f, 0.5f);
        Hiss(sound, 0.01f, 0.35f, t => (Mathf.Lerp(1400f, 300f, t), 0.8f, 1f - t));
        foreach (float tone in new[] { 1760f, 2643f, 3511f }) Ring(sound, 0.02f, tone, 7f, 0.12f);
        return sound;
    }

    // Many long fingers, cloth, and the floor under your heels.
    static float[] PutOut()
    {
        float[] sound = Empty(2f);
        Hiss(sound, 0f, 0.9f, t => (300f + 500f * Hump(t), 0.7f, 0.9f * Hump(t)));
        Drag(sound, 0.15f, 0.9f, 110f, 0.4f, t => Hump(t), 0.9f);
        for (int i = 0; i < 9; i++) Click(sound, R(0.02f, 0.3f), R(0.6f, 0.9f), 0.25f);
        Thud(sound, 1.05f, 70f, 14f, 0.9f);
        HookSound.Voice(sound, 0.3f, 1.4f, 0.8f, t => (58f - 10f * t, 0.2f, 0.5f * Hump(t)));
        return sound;
    }

    static float[] GuestTurns()
    {
        float[] sound = Empty(1.1f);
        Rub(sound, 0f, 0.8f, Hinge, t => (22f + 14f * t, 0.5f * Hump(t)), 1.6f, 0.35f);
        for (int i = 0; i < 4; i++) Click(sound, 0.15f + 0.17f * i, R(0.6f, 0.75f), R(0.3f, 0.7f));
        return sound;
    }
}
