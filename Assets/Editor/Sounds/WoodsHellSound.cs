using UnityEngine;
using static SoundKit;

// What is heard of hell. Throats, breaking bone and falling rock are recordings (Recorded, all CC0, see Recorded/LICENCES.md); fire, wood and the depth below them are reckoned.
public static class WoodsHellSound
{
    static readonly (float tone, float ring, float size)[] Trunk = { (82f, 9f, 1f), (147f, 12f, 1f), (236f, 14f, 0.8f), (410f, 13f, 0.5f), (730f, 12f, 0.25f) };
    static readonly string[] Throats = { "Woman screams", "Horror scream", "Creature scream 1", "Creature scream 2", "Creature hurt 1", "Creature hurt 2", "Creature hurt 3", "Creature hurt 4", "Creature hurt 5", "Undead moan 1", "Undead moan 2", "Undead moan 3", "Undead moan 4", "Ghost moan 2", "Ghost moan 3" };

    public static void Into(Batch batch)
    {
        batch.Layer("Woods hell burns", -25f, Burns);
        batch.Layer("Woods damned", -24f, Damned);
        batch.Layer("Woods damned near", -22f, DamnedNear);
        batch.Layer("Woods man comes", -20f, ManComes);
        batch.Four("Woods damned scream", 0.6f, () => InRoom(One(), 5f, 3f, 0.4f));
        batch.Four("Woods demon roars", 0.9f, () => InRoom(Demon(), 4.4f, 1.8f, 0.2f));
        for (int i = 1; i <= 2; i++) batch.Short($"Woods gate howls {i}", 0.85f, () => InRoom(Gate(), 8f, 3.4f, 0.35f));
        for (int i = 1; i <= 2; i++) batch.Short($"Woods giant roars {i}", 0.9f, () => InRoom(Giant(), 11f, 4.5f, 0.5f));
        batch.Four("Woods island falls", 0.7f, () => InRoom(Falls(), 2.4f, 1.4f, 0.2f));
        batch.Four("Woods island lands", 0.95f, () => InRoom(Lands(), 4.4f, 2.4f, 0.25f));
        batch.Four("Woods ground gives", 0.8f, () => InRoom(Gives(), 3.6f, 2f, 0.25f));
        batch.Four("Woods man jerks", 0.7f, () => InRoom(Jerks(), 2f, 1.1f, 0.18f));
        batch.Four("Woods man steps", 0.6f, () => InRoom(Steps(), 1.3f, 0.7f, 0.12f));
        batch.Short("Woods man loose", 0.95f, () => InRoom(Loose(), 6.5f, 2.6f, 0.25f));
        batch.Short("Woods lava takes", 0.85f, () => InRoom(Takes(), 2.4f, 0.8f, 0.12f));
    }

    static float[] Of(string name) => TurnSound.Read(name);

    // Trembling of about seventy times a second: what makes a scream a scream.
    static float[] Rough(float[] sound, float much, float often = 70f)
    {
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate;
            sound[i] *= 1f - much * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (often * t + 1.4f * Mathf.Sin(t * 9f))));
        }
        return sound;
    }

    static float[] Bent(float[] sound, float hard)
    {
        for (int i = 0; i < sound.Length; i++) sound[i] = (float)System.Math.Tanh(sound[i] * hard);
        return sound;
    }

    static float[] Dull(float[] sound, float tone)
    {
        Filter one = new Filter(), two = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            one.Pass(sound[i], tone, 0.7f);
            two.Pass(one.Low, tone, 0.7f);
            sound[i] = two.Low;
        }
        return sound;
    }

    static float Fades(float t) => Mathf.Clamp01(t * 14f) * Mathf.SmoothStep(0f, 1f, (1f - t) / 0.45f);

    // Somebody, anybody: another throat, another piece of it, another height.
    static float[] Somebody(float low, float high)
    {
        float[] from = Of(Throats[Chance.Next(Throats.Length)]);
        float whole = from.Length / (float)Rate, speed = R(low, high), length = Mathf.Min(R(1.1f, 2.6f), whole / speed * 0.95f), ends = R(0.65f, 0.95f);
        float[] sound = Empty(length + 0.05f);
        TurnSound.Lay(sound, 0f, from, R(0f, Mathf.Max(0f, whole - length * speed)), length, t => speed * Mathf.Lerp(1f, ends, t * t), Fades);
        return sound;
    }

    static Track Loop(float length, float echo, float dry, float wet, System.Action<Track> things)
    {
        var loop = new Track(length);
        Happen(loop, echo, dry, wet, things);
        return loop;
    }

    // Hundreds of them, so far off that nobody can be told from another. It swells, and now and then it nearly stops.
    static Track Damned() => Loop(28f, 4.5f, 0.35f, 0.8f, all =>
    {
        for (int k = 0; k < 150; k++)
        {
            float at = R(0f, 28f), swell = 0.25f + 0.75f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(at * 2f * Mathf.PI * 2f / 28f), 1.4f);
            all.Add(at, Dull(Somebody(0.45f, 1.1f), R(700f, 1900f)), R(0.1f, 0.4f) * swell, R(-0.9f, 0.9f));
        }
    });

    // The same crowd from the edge: single throats come out of it.
    static Track DamnedNear() => Loop(24f, 3f, 0.6f, 0.5f, all =>
    {
        for (int k = 0; k < 46; k++) all.Add(R(0f, 24f), Dull(Rough(Somebody(0.5f, 0.95f), R(0f, 0.6f)), R(1500f, 3600f)), R(0.12f, 0.5f), R(-0.9f, 0.9f));
        for (int k = 0; k < 9; k++)
        {
            float[] chain = Empty(0.8f);
            TurnSound.Lay(chain, 0f, Of("Metal falls " + (1 + Chance.Next(4))), 0f, 0.7f, _ => 0.7f, Fades);
            all.Add(R(0f, 24f), chain, 0.12f, R(-0.8f, 0.8f));
        }
    });

    // The sea: slow and thick, with gas that comes up and burns.
    static Track Burns()
    {
        const float length = 22f;
        Track loop = Blow(length, ear =>
        {
            Filter low = new Filter(), high = new Filter();
            float flap = 0.6f, goal = 0.6f;
            int left = 0;
            return (t, noise) =>
            {
                if (--left <= 0) (goal, left) = (R(0.3f, 1f), (int)(R(0.04f, 0.2f) * Rate));
                flap += (goal - flap) * 0.0006f;
                low.Pass(noise, 80f + 110f * flap, 1.1f);
                high.Pass(noise, 700f, 0.7f);
                return (low.Low * 1.6f + high.Band * 0.1f) * flap;
            };
        });
        loop.Mix(Loop(length, 2.2f, 1f, 0.25f, all =>
        {
            for (int k = 0; k < 60; k++)
            {
                float[] bubble = Empty(0.7f);
                float tone = R(34f, 80f);
                Glide(bubble, 0f, tone, tone * 2.1f, 0.25f, 7f, 1f);
                Burst(bubble, 0.2f, tone * 6f, 0.8f, 26f, 0.5f);
                all.Add(R(0f, length), bubble, R(0.2f, 0.8f), R(-0.8f, 0.8f));
            }
        }), _ => 0.7f);
        return loop;
    }

    static float[] One()
    {
        float[] sound = Empty(3f), one = Rough(Somebody(0.62f, 0.9f), 0.5f);
        System.Array.Copy(one, sound, Mathf.Min(one.Length, sound.Length));
        return Bent(sound, 1.6f);
    }

    // Short, right at your face, out of three throats at once.
    static float[] Demon()
    {
        float[] sound = Empty(2.6f), roar = Of("Deep monster roar"), troll = Of("Troll");
        float pitch = R(0.8f, 1.1f);
        TurnSound.Lay(sound, 0f, roar, R(0f, 0.4f), 2.3f, t => pitch * (1.15f - 0.35f * t), t => 1f * Fades(t));
        TurnSound.Lay(sound, 0.02f, troll, R(0f, 3f), 2.2f, t => pitch * 0.75f, t => 0.8f * Fades(t));
        TurnSound.Lay(sound, 0.03f, Of("Horror scream"), R(0f, 1f), 1.9f, t => pitch * (1.3f - 0.4f * t), t => 0.55f * Fades(t));
        return Bent(Rough(sound, 0.55f), 2.4f);
    }

    static float[] Gate()
    {
        float[] sound = Empty(5.6f);
        for (int k = 0; k < 7; k++)
        {
            float at = 0.12f * k + R(0f, 0.2f), slow = R(0.28f, 0.6f);
            TurnSound.Lay(sound, at, Of(Throats[Chance.Next(Throats.Length)]), 0f, R(2.5f, 4.6f), t => slow * (1f - 0.25f * t), t => 0.4f * Hump(Mathf.Pow(t, 0.6f)));
        }
        TurnSound.Lay(sound, 0f, Of("Big roar"), 0f, 5f, t => 0.42f, t => 0.9f * Fades(t));
        Rub(sound, 0f, 5f, Trunk, t => (22f + 40f * Hump(t), Hump(t)), 0.6f, 0.7f);
        return Bent(Rough(sound, 0.3f, 48f), 1.8f);
    }

    // As large as the sky: far too slow, and the ground shakes with it.
    static float[] Giant()
    {
        float[] sound = Empty(8.5f);
        TurnSound.Lay(sound, 0f, Of("Deep monster roar"), 0f, 8f, t => 0.36f * (1f - 0.2f * t), t => 1.2f * Hump(Mathf.Pow(t, 0.55f)));
        TurnSound.Lay(sound, 0.2f, Of("Beast screams"), 0f, 7f, t => 0.24f, t => 0.7f * Hump(Mathf.Pow(t, 0.6f)));
        TurnSound.Lay(sound, 0.1f, Of("Troll"), 1f, 7.5f, t => 0.3f, t => 0.7f * Hump(t));
        TurnSound.Lay(sound, 0f, Of("Earthquake"), 0f, 7f, t => 0.6f, t => 0.6f * Hump(t));
        Glide(sound, 0f, 52f, 24f, 6f, 0.4f, 0.9f);
        return Dull(Bent(Rough(sound, 0.35f, 31f), 2f), 2600f);
    }

    static float[] Falls()
    {
        float[] sound = Empty(1.1f);
        float from = R(900f, 1300f);
        Hiss(sound, 0f, 1f, t => (Mathf.Lerp(from, 160f, t), 1.2f, 0.9f * t * t));
        Glide(sound, 0f, from * 0.4f, 60f, 0.95f, 0.3f, 0.5f);
        return sound;
    }

    static float[] Lands()
    {
        float[] sound = Empty(2.6f);
        Thud(sound, 0f, 34f, 4f, 1.8f);
        Thud(sound, 0.03f, 58f, 8f, 1.2f);
        float slow = R(0.7f, 1f);
        TurnSound.Lay(sound, 0f, Of("Earthquake"), R(0f, 2f), 2.2f, t => slow, t => 1.1f * (1f - t));
        for (int k = 0; k < 5; k++) TurnSound.Lay(sound, 0.02f + R(0f, 0.5f), Of("Thing falls " + (1 + Chance.Next(4))), 0f, 0.8f, t => R(0.45f, 0.46f), t => R(0.4f, 0.41f) * (1f - t));
        return Bent(sound, 1.6f);
    }

    static float[] Gives()
    {
        float[] sound = Empty(2.2f);
        foreach (int which in new[] { 1, 3, 6, 7, 9 })
        {
            float at = R(0f, 0.7f), slow = R(0.45f, 0.7f);
            TurnSound.Lay(sound, at, Of("Deep break " + which), 0f, 1.2f, t => slow, t => 0.7f * (1f - t));
        }
        TurnSound.Lay(sound, 0.1f, Of("Earthquake"), R(0f, 2f), 2f, t => 0.8f, t => 0.7f * Hump(t));
        Rub(sound, 0f, 1.4f, Trunk, t => (30f - 18f * t, 1f - t), 0.8f, 0.8f);
        return sound;
    }

    static readonly int[] wets = { 1, 2, 3, 4, 7, 8 };

    static float[] Jerks()
    {
        float[] sound = Empty(0.9f);
        for (int k = 0; k < 3; k++)
        {
            float speed = R(0.7f, 1f);
            TurnSound.Lay(sound, 0.05f * k, Of("Wet break " + wets[Chance.Next(wets.Length)]), 0f, 0.6f, t => speed, t => 0.8f);
        }
        Rub(sound, 0f, 0.5f, Trunk, t => (60f * (1f - t), 1f - t), R(1.2f, 1.7f), 0.8f);
        Thud(sound, 0f, 60f, 14f, 0.8f);
        return sound;
    }

    // A foot of wood, and the knee above it.
    static float[] Steps()
    {
        float[] sound = Empty(0.7f);
        Thud(sound, 0f, R(48f, 62f), 15f, 1.1f);
        TurnSound.Lay(sound, 0f, Of("Boot wood " + (1 + Chance.Next(8))), 0f, 0.4f, t => 0.62f, t => 0.9f);
        TurnSound.Lay(sound, 0.07f, Of("Wet break " + wets[Chance.Next(wets.Length)]), 0f, 0.4f, t => 1.1f, t => 0.35f);
        Rub(sound, 0.05f, 0.45f, Trunk, t => (34f + 30f * t, Hump(t)), R(1.6f, 2.3f), 0.5f);
        return sound;
    }

    // Roots out of the ground, the trunk that splits, and his voice in the middle of it.
    static float[] Loose()
    {
        float[] sound = Empty(4.6f);
        foreach (int which in new[] { 9, 7, 6, 3, 1 }) TurnSound.Lay(sound, R(0f, 0.35f), Of("Deep break " + which), 0f, 1.4f, t => 0.55f, t => 0.9f * (1f - t));
        for (int k = 0; k < 10; k++) TurnSound.Lay(sound, 0.05f + 0.11f * k, Of("Wet break " + wets[k % wets.Length]), 0f, 0.6f, t => 0.75f, t => 0.7f);
        Rub(sound, 0f, 2f, Trunk, t => (80f - 60f * t, 1f - 0.5f * t), 0.9f, 1f);
        float[] voice = Empty(4.6f);
        TurnSound.Lay(voice, 0.35f, Of("Woman screams"), 0.6f, 3.6f, t => 0.62f + 0.25f * t - 0.3f * t * t, t => 1.4f * Fades(t));
        TurnSound.Lay(voice, 0.35f, Of("Horror scream"), 0f, 3.8f, t => 0.8f - 0.2f * t, t => 1.1f * Fades(t));
        TurnSound.Lay(voice, 0.3f, Of("Roar"), 0f, 3.4f, t => 0.6f, t => 0.9f * Fades(t));
        Rough(voice, 0.75f);
        for (int i = 0; i < sound.Length; i++) sound[i] += voice[i] * 1.2f;
        return Bent(sound, 1.9f);
    }

    // His breath and his wood, for as long as he is behind you.
    static Track ManComes() => Loop(8f, 0.7f, 1f, 0.12f, all =>
    {
        for (int k = 0; k < 5; k++)
        {
            float[] breath = Empty(1.6f);
            float[] from = Of("Undead moan " + (1 + k % 4));
            float slow = R(0.5f, 0.7f);
            TurnSound.Lay(breath, 0f, from, 0f, 1.5f, t => slow, t => 0.9f * Hump(t));
            Hiss(breath, 0f, 1.5f, t => (600f + 900f * Hump(t), 1.3f, 0.35f * Hump(t)));
            all.Add(1.6f * k + R(0f, 0.15f), Rough(breath, 0.6f), 1f, 0f);
        }
        for (int k = 0; k < 14; k++)
        {
            float[] creak = Empty(0.6f);
            Rub(creak, 0f, 0.5f, Trunk, t => (24f + 40f * t, Hump(t)), R(1.2f, 2.2f), 0.6f);
            all.Add(R(0f, 8f), creak, R(0.2f, 0.6f), R(-0.4f, 0.4f));
        }
    });

    static float[] Takes()
    {
        float[] sound = Empty(1.8f);
        TurnSound.Lay(sound, 0f, Of("Splash 7"), 0f, 1.2f, t => 0.5f, t => 1f);
        Hiss(sound, 0.05f, 1.6f, t => (2600f - 1700f * t, 0.9f, 1.1f * (1f - t)));
        TurnSound.Lay(sound, 0.1f, Of("Burble"), 0f, 1.5f, t => 0.6f, t => 0.8f * (1f - t));
        return sound;
    }
}
