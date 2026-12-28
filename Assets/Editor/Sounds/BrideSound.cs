using UnityEngine;
using static SoundKit;

// The stone bride: stone over stone each time she stops, one breath when she wakes, a knock on a door, a low tone near her, and lamps that are about to go out. No steps and no words.
public static class BrideSound
{
    static readonly (float tone, float ring, float size)[] Block = { (58f, 5f, 1f), (117f, 7f, 0.9f), (236f, 9f, 0.5f), (610f, 9f, 0.22f), (1340f, 8f, 0.1f) };

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Stone bride grinds", 0.75f, () => InRoom(Grinds(), 2.4f, 2.4f, 0.3f));
        batch.Short("Stone bride breath", 0.6f, () => InRoom(Breath(), 4f, 2.8f, 0.45f));
        batch.Short("Stone bride knock", 0.85f, () => InRoom(Knock(), 3f, 2.8f, 0.4f));
        batch.Short("Stone bride grabs", 0.95f, () => InRoom(Grabs(), 3.4f, 1.8f, 0.2f));
        batch.Short("Stone bride flicker", 0.5f, () => InRoom(Flicker(), 1.8f, 1.6f, 0.2f));
        batch.Air("Stone bride tone", 0.06f, Tone);
        return batch.Report;
    }

    static void Lay(float[] sound, float at, string name, float speed, float size, float length) => TurnSound.Lay(sound, at, TurnSound.Read(name), 0f, length, _ => speed, t => size * (1f - t * t));

    // A hundred kilos that are pushed on and stand still at once, and the grit that falls after it.
    static float[] Grinds()
    {
        float[] sound = Empty(1.4f);
        float length = R(0.32f, 0.5f);
        Drag(sound, 0f, length, R(62f, 84f), 0.55f, t => Mathf.Clamp01(t * 9f) * (1f - 0.35f * t), 1.3f);
        Rub(sound, 0f, length, Block, t => (R(26f, 40f) * (1f - 0.55f * t), 0.7f + 0.3f * t), R(0.9f, 1.15f), 1.1f);
        Thud(sound, length, R(44f, 54f), 13f, 1.1f);
        Lay(sound, 0f, $"Scuff {Chance.Next(1, 9)}", 0.5f, 0.6f, 0.5f);
        for (int i = 0; i < 5; i++) Burst(sound, length + R(0.05f, 0.6f), R(1700f, 3600f), 3f, 160f, R(0.04f, 0.14f));
        return sound;
    }

    // In, through a mouth that has been shut since they carved it.
    static float[] Breath()
    {
        float[] sound = Empty(3f);
        Rub(sound, 0f, 0.5f, Block, t => (18f, 0.4f * (1f - t)), 1.3f, 0.5f);
        Hiss(sound, 0.25f, 1.9f, t => (Mathf.Lerp(480f, 1500f, t), 1.4f, 1f * Hump(Mathf.Pow(t, 1.5f))));
        HookSound.Voice(sound, 0.4f, 1.7f, 0.9f, t => (150f + 70f * t, 0.35f, 0.3f * Hump(Mathf.Pow(t, 1.5f))));
        return sound;
    }

    static float[] Knock()
    {
        float[] sound = Empty(1.6f);
        Thud(sound, 0f, 62f, 9f, 1.2f);
        Burst(sound, 0f, 480f, 2f, 60f, 0.9f);
        Lay(sound, 0f, "Deep break 3", 0.7f, 0.5f, 0.6f);
        for (int i = 0; i < 6; i++) Burst(sound, R(0.1f, 0.8f), R(1500f, 3200f), 3f, 150f, R(0.05f, 0.16f));
        return sound;
    }

    // Stone hands that shut, and a scream that is rough: its loudness shakes seventy times a second.
    static float[] Grabs()
    {
        const float length = 2.1f;
        float[] sound = Empty(2.6f);
        TurnSound.Lay(sound, 0.03f, TurnSound.Read("Woman screams"), 0.6f, length, t => 0.92f - 0.2f * t, t => 1.5f * Mathf.SmoothStep(1f, 0f, (t - 0.45f) / 0.55f) * (0.6f + 0.4f * Mathf.Sin(Circle * 70f * t * length)));
        Drag(sound, 0f, 0.3f, 70f, 0.6f, t => 1f - 0.4f * t, 0.9f);
        Thud(sound, 0.02f, 52f, 9f, 1.2f);
        Lay(sound, 0.05f, "Deep break 7", 0.8f, 0.5f, 0.6f);
        return sound;
    }

    // A flame that is short of air: it flutters, faster and faster, and then nothing.
    static float[] Flicker()
    {
        float[] sound = Empty(1.3f);
        for (float at = 0f, apart = 0.2f; at < 0.88f; at += apart, apart = Mathf.Max(0.05f, apart * 0.84f))
        {
            Hiss(sound, at, 0.1f, t => (R(500f, 800f), 1.1f, 0.8f * Hump(t)));
            Burst(sound, at, R(2400f, 3800f), 4f, 220f, 0.35f);
        }
        Hiss(sound, 0.88f, 0.3f, t => (Mathf.Lerp(900f, 200f, t), 1f, 1.1f * (1f - t)));
        return sound;
    }

    // Low but to be heard, two tones that rub against each other. Whole turns in the loop, so it has no seam.
    static Track Tone()
    {
        const float loop = 12f;
        return Blow(loop, ear =>
        {
            var stone = new Filter();
            return (at, noise) =>
            {
                float swell = Drift(at / loop, 2.4f + ear);
                stone.Pass(noise, 190f + 60f * swell, 9f);
                return (Mathf.Sin(Circle * 61f * at) + 0.8f * Mathf.Sin(Circle * 64.5f * at) + 0.35f * Mathf.Sin(Circle * 122.5f * at)) * 0.3f * (0.5f + swell) + stone.Band * 0.5f * swell;
            };
        });
    }
}
