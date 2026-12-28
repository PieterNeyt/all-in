
using UnityEditor;
using UnityEngine;
using static SoundKit;
using static TurnSound;

// The soul in the cage: whispers without a word in them, the iron, and its way home. Glass and breath, and under it something with another throat.
public static class SoulSound
{
    const float SpeaksLoop = 9f, UnderLoop = 7f, StrainsLoop = 6f, FliesLoop = 8f;

    [MenuItem("Hotel/Night/Soul sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Air("Soul speaks", 0.05f, Speaks, AudioClipLoadType.DecompressOnLoad);
        batch.Air("Soul under", 0.05f, Under, AudioClipLoadType.DecompressOnLoad);
        batch.Air("Soul strains", 0.05f, Strains, AudioClipLoadType.DecompressOnLoad);
        batch.Air("Soul flies", 0.06f, Flies, AudioClipLoadType.DecompressOnLoad);
        batch.Four("Soul lock", 0.75f, () => InRoom(Lock(), 2.2f, 1.6f, 0.22f));
        batch.Short("Soul bars", 0.8f, () => InRoom(Bars(), 3.4f, 1.9f, 0.25f));
        batch.Short("Soul free", 0.6f, Free);
        batch.Four("Soul passes", 0.5f, () => InRoom(Passes(), 1.9f, 1.4f, 0.2f));
        batch.Short("Soul shies", 0.65f, () => InRoom(Shies(), 2.4f, 1.4f, 0.2f));
        batch.Short("Soul enters", 0.8f, () => InRoom(Enters(), 3.6f, 2f, 0.22f));
        return batch.Report;
    }

    // Without a stop, because SoulCage opens and shuts it with the mouth: vowels in breath, and glass that sings along.
    static Track Speaks()
    {
        Track loop = Blow(SpeaksLoop, ear =>
        {
            Filter low = new Filter(), high = new Filter(), teeth = new Filter();
            return (at, noise) =>
            {
                float turn = at / SpeaksLoop, a = Drift(turn, 1f), b = Drift(turn, 4f + 0.2f * ear);
                low.Pass(noise, 430f + 520f * a, 7f);
                high.Pass(noise, 1350f + 1100f * b, 9f);
                teeth.Pass(noise, 5200f, 1.4f);
                return low.Band * 0.55f + high.Band * 0.5f + teeth.Band * 0.05f * b;
            };
        });
        Happen(loop, 1.2f, 1f, 0.35f, things =>
        {
            for (float at = 0f; at < SpeaksLoop; at += R(0.45f, 0.9f))
            {
                float[] glass = Empty(1.4f);
                Ring(glass, 0f, new[] { 587f, 698f, 880f, 1047f }[(int)R(0f, 3.99f)] * R(0.994f, 1.006f), 3.2f, 0.5f);
                things.Add(at, glass, R(0.02f, 0.05f), R(-0.5f, 0.5f));
            }
        });
        return loop;
    }

    // The same, an octave and more below, out of a throat that is too wide.
    static Track Under()
    {
        Track loop = Blow(UnderLoop, ear =>
        {
            Filter chest = new Filter();
            return (at, noise) =>
            {
                chest.Pass(noise, 150f + 60f * Drift(at / UnderLoop, 2f + ear), 3f);
                return chest.Band * 0.3f;
            };
        });
        Happen(loop, 0.8f, 1f, 0.2f, things =>
        {
            for (float at = 0f; at < UnderLoop; at += R(0.5f, 0.8f))
            {
                float length = R(0.6f, 1f), tone = R(48f, 66f), size = R(0.5f, 1f);
                float[] throat = Empty(length);
                HookSound.Voice(throat, 0f, length, 0.9f, t => (tone * (1f - 0.12f * t), 0.25f + 0.3f * Hump(t), size * Hump(t)));
                things.Add(at, throat, 0.6f, R(-0.3f, 0.3f));
            }
        });
        return loop;
    }

    // Iron under a load that several people hang on.
    static Track Strains()
    {
        Track loop = Blow(StrainsLoop, ear =>
        {
            Filter body = new Filter();
            return (at, noise) =>
            {
                body.Pass(noise, 95f + 30f * Drift(at / StrainsLoop, 3f + ear), 2.5f);
                return body.Band * 0.25f;
            };
        });
        Happen(loop, 1.4f, 1f, 0.3f, things =>
        {
            for (float at = 0f; at < StrainsLoop; at += R(0.55f, 1.05f))
            {
                float length = R(0.5f, 0.95f), pace = R(26f, 60f), pitch = R(0.55f, 0.95f);
                float[] creak = Empty(length + 0.6f);
                Rub(creak, 0f, length, Hinge, t => (pace * (1f + 0.6f * t), 0.3f + 0.7f * Hump(t)), pitch, 0.7f);
                if (R(0f, 1f) < 0.5f) Iron(creak, length * R(0.3f, 0.9f), R(260f, 420f), 14f, 0.3f);
                things.Add(at, creak, R(0.4f, 0.9f), R(-0.5f, 0.5f));
            }
        });
        return loop;
    }

    static Track Flies()
    {
        Track loop = Blow(FliesLoop, ear =>
        {
            Filter wind = new Filter(), whistle = new Filter(), second = new Filter();
            return (at, noise) =>
            {
                float turn = at / FliesLoop, gust = Drift(turn, 1.7f + 0.4f * ear), other = Drift(turn, 5f);
                wind.Pass(noise, 260f + 420f * gust, 1.4f);
                whistle.Pass(noise, 880f * (1f + 0.02f * other), 45f);
                second.Pass(noise, 1318f * (1f + 0.02f * gust), 55f);
                return wind.Band * (0.35f + 0.5f * gust) + whistle.Band * 0.5f * other + second.Band * 0.35f * gust;
            };
        });
        Happen(loop, 2f, 0.6f, 0.6f, things => { for (float at = 0.3f; at < FliesLoop; at += R(1.4f, 2.4f)) things.Add(at, DreadSound.WhisperBeside(), 0.16f, R(-0.9f, 0.9f)); });
        return loop;
    }

    // It holds, it holds, and then it does not.
    static float[] Lock()
    {
        float[] sound = Empty(1.4f);
        float tone = R(300f, 370f);
        Rub(sound, 0f, 0.16f, Hinge, t => (60f + 160f * t, 0.5f + 0.5f * t), 1.2f, 0.4f);
        Burst(sound, 0.16f, 1700f, 1.4f, 90f, 1f);
        Iron(sound, 0.16f, tone, 11f, 1f);
        Iron(sound, 0.163f, tone * 2.32f, 19f, 0.7f);
        Thud(sound, 0.16f, 92f, 20f, 0.7f);
        // The spring goes on for a moment.
        for (int k = 0; k < 5; k++) Iron(sound, 0.24f + 0.045f * k, tone * 3.7f, 45f, 0.25f * Mathf.Exp(-0.5f * k));
        return sound;
    }

    static float[] Bars()
    {
        float[] sound = Empty(2.4f);
        Rub(sound, 0f, 0.25f, Hinge, t => (40f + 60f * t, 1f), 0.6f, 0.8f);
        Thud(sound, 0.02f, 70f, 12f, 1f);
        Rub(sound, 0.4f, 1.15f, Hinge, t => (35f + 85f * Hump(t), Hump(Mathf.Pow(t, 0.7f))), 0.7f, 1f);
        // One after the other they strike against the next.
        for (int k = 0; k < 9; k++) Iron(sound, 0.55f + 0.1f * k + R(0f, 0.04f), R(230f, 520f), R(6f, 12f), 0.35f + 0.05f * k);
        Thud(sound, 1.52f, 84f, 14f, 0.8f);
        Iron(sound, 1.52f, 196f, 4f, 0.8f);
        return sound;
    }

    // Beautiful, and at the very end one tone in it that does not belong.
    static Track Free()
    {
        const float length = 5.4f;
        var track = new Track(length);
        foreach ((float at, float note, float light, float side) in new[] { (0f, 50f, 0.2f, -0.3f), (0.3f, 57f, 0.35f, 0.4f), (0.8f, 62f, 0.5f, -0.6f), (1.3f, 66f, 0.7f, 0.6f), (1.8f, 69f, 0.8f, -0.2f), (2.9f, 68f, 0.6f, 0.3f), (3.1f, 38f, 0.1f, 0f) })
            track.Add(at, Instruments.Choir(note, length - at, 1.1f, 0.4f, light), 0.5f, side);
        float[] breath = Empty(3f);
        Hiss(breath, 0f, 1.6f, t => (500f + 1500f * t, 1.6f, 0.9f * Hump(t)));
        Hiss(breath, 1.5f, 1.4f, t => (1900f - 1300f * t, 1.6f, 0.6f * Hump(t)));
        track.Add(0.2f, breath, 0.35f, 0f);
        return track;
    }

    static float[] Passes()
    {
        float[] sound = Empty(1.1f);
        float tone = R(480f, 620f);
        Hiss(sound, 0f, 0.9f, t => (tone * (1f + 1.6f * Hump(t)), 1.6f, Mathf.Pow(Hump(Mathf.Pow(t, 0.6f)), 2f)));
        Hiss(sound, 0.05f, 0.7f, t => (tone * 4f * (1f - 0.4f * t), 3f, 0.35f * Hump(t)));
        Glide(sound, 0.1f, tone * 1.5f, tone * 1.05f, 0.5f, 5f, 0.12f);
        return sound;
    }

    // Somebody large who draws in his breath and does not dare to let it go.
    static float[] Shies()
    {
        float[] sound = Empty(1.7f);
        Hiss(sound, 0f, 0.55f, t => (380f + 700f * t, 1.6f, Hump(Mathf.Pow(t, 0.8f))));
        HookSound.Voice(sound, 0.06f, 0.5f, 1f, t => (62f + 75f * t, 0.4f, 0.8f * Hump(t)));
        HookSound.Voice(sound, 0.72f, 0.85f, 0.95f, t => ((98f - 34f * t) * (1f + 0.05f * Mathf.Sin(t * 60f)), 0.2f, 0.45f * Hump(t)));
        return sound;
    }

    // Sucked in, silence, and a heart.
    static float[] Enters()
    {
        float[] sound = Empty(3f);
        Hiss(sound, 0f, 0.34f, t => (700f + 2600f * t, 1.3f, t * t));
        Glide(sound, 0f, 240f, 980f, 0.32f, 0.5f, 0.3f);
        Thud(sound, 0.35f, 46f, 7f, 1.4f);
        Hiss(sound, 0.4f, 0.75f, t => (620f + 1100f * t, 1.5f, 0.7f * Hump(Mathf.Pow(t, 0.7f))));
        HookSound.Voice(sound, 0.44f, 0.6f, 1f, t => (170f + 120f * t, 0.6f, 0.5f * Hump(t)));
        for (int k = 0; k < 2; k++)
        {
            Thud(sound, 1.55f + 0.95f * k, 52f, 15f, 1f);
            Thud(sound, 1.77f + 0.95f * k, 44f, 13f, 0.7f);
        }
        return sound;
    }
}
