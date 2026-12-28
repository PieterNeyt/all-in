using System;
using UnityEditor;
using UnityEngine;
using static SoundKit;

// Everything that is heard in the woods behind the Glutton, reckoned but for the throats, the bones and the rocks of hell, which are recordings (WoodsHellSound). When and how loud: WoodsSoundScore.
public static class WoodsSound
{
    const float Song = 32f, Beat = 1.1f;
    static readonly (float tone, float ring, float size)[] Trunk = { (82f, 9f, 1f), (147f, 12f, 1f), (236f, 14f, 0.8f), (410f, 13f, 0.5f), (730f, 12f, 0.25f) };

    [MenuItem("Hotel/Night/Woods sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Layer("Woods throat", -24f, Throat);
        for (int i = 1; i <= 2; i++) batch.Short($"Woods gulp {i}", 0.8f, () => InRoom(Gulp(), 2.4f, 0.7f, 0.2f));
        batch.Four("Woods wet", 0.5f, () => InRoom(Wet(), 1.4f, 0.8f, 0.14f));
        batch.Short("Woods breath", 0.8f, ForestBreath);
        batch.Layer("Woods night near", -36f, () => Night(0));
        batch.Layer("Woods night wrong", -34f, () => Night(1));
        batch.Layer("Woods night worst", -32f, () => Night(2));
        batch.Four("Woods branch breaks", 0.8f, () => InRoom(Branch(), 2.6f, 1.6f, 0.2f));
        batch.Four("Woods groans", 0.6f, () => InRoom(Groan(), 4.6f, 2.4f, 0.35f));
        batch.Four("Woods step late", 0.4f, () => InRoom(StepLate(), 0.8f, 0.5f, 0.08f));
        batch.Layer("Woods scrapes", -25f, Scrapes);
        batch.Layer("Woods own breath", -26f, OwnBreath);
        batch.Four("Woods wood tightens", 0.6f, () => InRoom(Tightens(), 2.4f, 0.5f, 0.1f));
        batch.Layer("Woods ring sings", -24f, RingSings);
        batch.Layer("Woods ring answers", -24f, RingAnswers);
        batch.Layer("Woods man sings", -23f, ManSings);
        batch.Four("Woods man breathes", 0.5f, () => InRoom(ManBreathes(), 4.8f, 1.4f, 0.15f));
        batch.Four("Woods trees breathe", 0.35f, () => Leaves(4.6f, t => Hump(t / 0.42f) * 0.7f + Hump((t - 0.46f) / 0.54f)));
        batch.Layer("Woods sap", -27f, Sap);
        batch.Layer("Woods roots tear", -22f, RootsTear);
        batch.Four("Woods root gives", 0.6f, () => InRoom(RootGives(), 2.2f, 1.2f, 0.18f));
        batch.Four("Woods man screams", 0.45f, () => InRoom(ManScreams(), 5f, 2.6f, 0.3f));
        batch.Four("Woods trees scream", 0.32f, () => InRoom(TreeScreams(), 5.5f, 3.4f, 0.55f));
        batch.Layer("Woods heart beats", -23f, Heart);
        batch.Layer("Woods rises", -23f, Rises);
        batch.Layer("Woods flees", -22f, Flees);
        batch.Four("Woods folds", 0.75f, () => InRoom(Folds(), 2.8f, 1.4f, 0.18f));
        WoodsHellSound.Into(batch);
        batch.Short("Woods mouth shuts", 0.9f, () => InRoom(MouthShuts(), 2.6f, 0.8f, 0.14f));
        batch.Short("Woods spits", 0.85f, () => InRoom(Spits(), 4.6f, 1.2f, 0.18f));
        return batch.Report;
    }

    // ---- Tools

    static float Tone(float note) => 440f * Mathf.Pow(2f, (note - 69f) / 12f);
    static float Bent(float x) => (float)Math.Tanh(x);
    // Up in the first part, down in the last one.
    static float Edge(float t, float up, float down) => Mathf.SmoothStep(0f, 1f, t / up) * Mathf.SmoothStep(0f, 1f, (1f - t) / down);

    static Track Loop(float length, float echo, float dry, float wet, Action<Track> things)
    {
        var loop = new Track(length);
        Happen(loop, echo, dry, wet, things);
        return loop;
    }

    static void Lay(Track on, Track other, float loud) => on.Mix(other, _ => loud);

    // As it is heard through flesh or wood. Twice round, so that a loop keeps its seam.
    static Track Dull(Track track, float tone)
    {
        foreach (float[] side in new[] { track.Left, track.Right })
        {
            Filter one = new Filter(), two = new Filter();
            for (int i = -side.Length; i < side.Length; i++)
            {
                one.Pass(side[i < 0 ? i + side.Length : i], tone, 0.7f);
                two.Pass(one.Low, tone, 0.7f);
                if (i >= 0) side[i] = two.Low;
            }
        }
        return track;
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

    static float[] Backwards(float[] sound)
    {
        Array.Reverse(sound);
        return sound;
    }

    // A dry fibre that breaks, the lower the thicker.
    static void Crack(float[] sound, float at, float tone, float size)
    {
        Burst(sound, at, tone * 5.5f, 1.3f, 210f, 1.4f * size);
        Burst(sound, at + 0.0015f, tone * 2.2f, 2.8f, 75f, 1.2f * size);
        Ring(sound, at, tone, 32f, 0.6f * size);
        Ring(sound, at, tone * 1.63f, 44f, 0.3f * size);
    }

    // Bubbles and threads, low and thick.
    static void Slime(float[] sound, float at, float length, float pitch, float size)
    {
        Hiss(sound, at, length, t => ((420f + 520f * t) * pitch, 1.8f, 0.35f * size * Mathf.Pow(Hump(t), 1.4f)));
        for (int k = 0; k < length * 55f; k++)
        {
            float tone = R(150f, 620f) * pitch;
            Glide(sound, at + R(0f, 1f) * length, tone, tone * R(1.3f, 2.2f), 0.025f, R(50f, 120f), R(0.1f, 0.45f) * size);
        }
    }

    // A throat without words and without a name: its tone, how far it is open and how loud, for 0 to 1. Cracked from 0 to 1.
    static void Cry(float[] sound, float at, float length, float cracked, Func<float, (float tone, float open, float size)> shape)
    {
        Filter one = new Filter(), two = new Filter(), three = new Filter(), air = new Filter();
        float turn = R(0f, 1f), under = 0f, shake = 0f, goal = 0f, beat = 1f;
        int first = (int)(at * Rate), count = Mathf.Min((int)(length * Rate), sound.Length - first);
        for (int i = 0; i < count; i++)
        {
            (float tone, float open, float size) = shape(i / (length * Rate));
            if (i % 480 == 0) goal = R(-1f, 1f);
            shake += (goal - shake) * 0.004f;
            float now = tone * (1f + 0.045f * cracked * shake) / Rate;
            turn += now;
            under = (under + now * 0.5f) % 1f;
            if (turn >= 1f) (turn, beat) = (turn - 1f, R(1f - 0.75f * cracked, 1f));
            // Torn to the octave below when it cracks.
            float torn = cracked * Mathf.Clamp01(shake * 3f), raw = (Mathf.Pow(1f - turn, 2.4f) * 2f - 0.6f) * beat * (1f - 0.5f * torn * (under < 0.5f ? 1f : 0f));
            air.Pass(R(-1f, 1f), 1500f, 0.8f);
            raw += air.Band * (0.1f + 0.45f * cracked) * (1f - 0.6f * turn);
            one.Pass(raw, Mathf.Lerp(310f, 820f, open), 5f);
            two.Pass(raw, Mathf.Lerp(780f, 1300f, open), 6f);
            three.Pass(raw, 2500f, 5f);
            sound[first + i] += (one.Band + one.Low * 0.2f + two.Band * 0.5f + three.Band * 0.22f * open) * size;
        }
    }

    // ---- The throat

    static Track Throat()
    {
        const float every = WoodsSoundScore.SwallowEvery, length = every * 5f;
        Track loop = Blow(length, ear =>
        {
            Filter low = new Filter(), wet = new Filter();
            return (t, noise) =>
            {
                float wave = Mathf.Pow(0.5f + 0.5f * Mathf.Cos((t / every - 0.55f - ear * 0.03f) * Circle), 3f);
                low.Pass(noise, 85f + 120f * wave, 1.2f);
                wet.Pass(noise, 260f + 380f * wave, 2f);
                return low.Low * (0.5f + 1.3f * wave) + wet.Band * 0.35f * wave;
            };
        });
        Lay(loop, Loop(length, 0.7f, 1f, 0.3f, all =>
        {
            for (int k = 0; k < 20; k++) all.Add(k * 1.2f, Blood(1f), 0.8f, 0.1f);
            for (int k = 0; k < 5; k++)
            {
                float[] pull = Empty(2.6f);
                Slime(pull, 0f, 2.3f, 0.7f, 0.8f);
                Glide(pull, 0.9f, 105f, 38f, 0.9f, 2.6f, 0.9f);
                all.Add(k * every + 1.4f, pull, 0.6f, R(-0.4f, 0.4f));
            }
            for (int k = 0; k < 46; k++)
            {
                float[] drop = Empty(0.4f);
                Glide(drop, 0f, R(130f, 300f), R(320f, 560f), 0.05f, 34f, 0.8f);
                all.Add(R(0f, length), drop, R(0.1f, 0.35f), R(-0.9f, 0.9f));
            }
        }), 0.6f);
        return Dull(loop, 780f);
    }

    // Two beats of a heart, a little of it high enough for small speakers.
    static float[] Blood(float size)
    {
        float[] sound = Empty(0.95f);
        foreach ((float at, float tone, float loud) in new[] { (0f, 47f, 1f), (0.27f, 59f, 0.62f) })
        {
            Glide(sound, at, tone * 1.7f, tone, 0.06f, 11f, loud * size);
            Glide(sound, at, tone * 3.1f, tone * 1.9f, 0.05f, 22f, 0.4f * loud * size);
            Burst(sound, at, 210f, 1.3f, 40f, 0.55f * loud * size);
            Hiss(sound, at + 0.05f, 0.26f, t => (330f - 150f * t, 1.6f, 0.16f * loud * size * Hump(t)));
        }
        return sound;
    }

    static float[] Gulp()
    {
        float[] sound = Empty(1.8f);
        Glide(sound, 0.1f, 170f, 48f, 0.55f, 4f, 0.9f);
        Glide(sound, 0.62f, 70f, 190f, 0.16f, 12f, 0.7f);
        Slime(sound, 0f, 1.1f, 0.6f, 0.9f);
        Thud(sound, 0.72f, 42f, 8f, 0.7f);
        Slime(sound, 0.8f, 0.7f, 0.8f, 0.4f);
        return Dull(sound, 1500f);
    }

    static float[] Wet()
    {
        float[] sound = Empty(0.9f);
        Slime(sound, 0f, R(0.25f, 0.5f), R(0.7f, 1.1f), 0.9f);
        for (int k = 0; k < 3; k++)
        {
            float at = R(0.05f, 0.5f), tone = R(170f, 300f);
            Burst(sound, at, tone * 2.6f, 1f, 70f, 0.6f);
            Glide(sound, at + 0.01f, tone, tone * 1.8f, 0.05f, 38f, 0.7f);
        }
        return sound;
    }

    // ---- The woods

    // All leaves at once, as much as Much says for 0 to 1; both sides their own.
    static Track Leaves(float length, Func<float, float> much)
    {
        var all = new Track(length);
        foreach (float[] side in new[] { all.Left, all.Right })
        {
            Filter low = new Filter(), body = new Filter(), high = new Filter();
            float rustle = 0f;
            for (int i = 0; i < side.Length; i++)
            {
                float now = Mathf.Max(0f, much(i / (float)side.Length)), noise = R(-1f, 1f);
                if (R(0f, 1f) < 0.02f * now) rustle = R(0.3f, 1f);
                rustle *= 0.995f;
                low.Pass(noise, 120f + 110f * now, 0.9f);
                body.Pass(noise, 340f + 420f * now, 1.1f);
                high.Pass(noise, 2300f + 900f * now, 0.7f);
                side[i] = (low.Low * 1.1f + body.Band * 0.8f + high.Band * (0.12f + 0.3f * rustle)) * now;
            }
        }
        return Finish(all, 2.4f, 0.25f);
    }

    // The one breath of everything that stands there: in, a moment, and out over your face.
    static Track ForestBreath()
    {
        Track all = Leaves(7f, t => 0.65f * Mathf.Pow(Hump(t / 0.34f), 1.3f) + 1.1f * Mathf.Clamp01((t - 0.4f) * 14f) * Mathf.Pow(Mathf.Clamp01((1f - t) / 0.6f), 1.5f));
        float[] chest = Empty(7f);
        Cry(chest, 0.1f, 2.2f, 0.9f, t => (29f + 12f * t, 0.1f, 0.35f * Hump(t)));
        Cry(chest, 2.8f, 3.9f, 0.9f, t => (44f - 16f * t, 0.35f - 0.3f * t, 0.9f * Mathf.Clamp01(t * 9f) * Mathf.Pow(1f - t, 1.1f)));
        Glide(chest, 2.8f, 58f, 27f, 2.5f, 0.9f, 0.6f);
        all.Add(0f, chest, 0.8f);
        for (int k = 0; k < 14; k++)
        {
            float[] creak = Empty(1.3f);
            Rub(creak, 0f, 1f, Trunk, t => (9f + 16f * t, Hump(t)), R(0.8f, 1.6f), 0.5f);
            all.Add(R(2.6f, 5f), creak, R(0.15f, 0.4f), R(-0.95f, 0.95f));
        }
        return all;
    }

    // Wrong 0: as it should be. 1: the crickets are too low and the wind breathes. 2: no crickets, and something knocks in the wood.
    static Track Night(int wrong)
    {
        const float length = 30f;
        Track loop = Blow(length, ear =>
        {
            Filter low = new Filter(), high = new Filter();
            return (t, noise) =>
            {
                float turn = t / length, breath = Mathf.Lerp(1f, 0.25f + 1.5f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(turn * 8f * Circle), 1.6f), wrong * 0.5f);
                low.Pass(noise, 170f + 190f * Drift(turn, 1f + ear), 1.3f);
                high.Pass(noise, 700f + 600f * Drift(turn, 4f + ear), 1.1f);
                return (low.Band * 0.8f + high.Band * 0.22f) * (0.5f + 0.9f * Drift(turn, 2f)) * breath;
            };
        });
        Lay(loop, Loop(length, 2.4f, 0.9f, 0.35f, all =>
        {
            // Rain that falls up: every drop is heard backwards.
            for (int k = 0; k < 90; k++) all.Add(R(0f, length), Backwards(Drop(R(500f, 1300f))), R(0.02f, 0.09f) * (1f + 0.5f * wrong), R(-1f, 1f));
            if (wrong < 2) Crickets(all, length, wrong == 1);
            if (wrong > 0) foreach ((float note, float side) in new[] { (33f, -0.5f), (33.6f, 0.5f), (39.4f, 0f) }) all.Add(0f, Instruments.Strings(note, length + 3f, 3f, 3f, 260f), 0.14f * wrong, side);
            if (wrong == 2) Knocks(all, length);
        }), 1f);
        return loop;
    }

    // The wrong ones sink and slow down in every call.
    static void Crickets(Track all, float length, bool isWrong)
    {
        float[] pitches = { 4100f, 4650f, 3700f }, every = { 1.25f, 2f, 1.5f };
        for (int c = 0; c < 3; c++)
            for (float at = 0.3f * c; at < length; at += every[c])
            {
                float[] chirp = Empty(0.6f);
                for (int p = 0; p < 7; p++) Ring(chirp, p * 0.036f * (isWrong ? 1f + 0.13f * p : 1f), pitches[c] * (isWrong ? 0.52f - 0.02f * p : 1f), 90f, 0.5f * Hump((p + 1f) / 8f));
                if (R(0f, 1f) < 0.82f) all.Add(at, chirp, 0.07f, c * 0.8f - 0.8f);
            }
    }

    // A heart in every trunk, and somebody far in it.
    static void Knocks(Track all, float length)
    {
        for (float at = 0.6f; at < length; at += 2.5f)
        {
            float[] knocks = Empty(1f);
            foreach (float beat in new[] { 0f, 0.24f }) Rub(knocks, beat, 0.03f, Trunk, _ => (60f, 1f), 0.9f, 3f);
            all.Add(at + R(0f, 0.3f), knocks, R(0.3f, 0.6f), R(-1f, 1f));
        }
        for (int k = 0; k < 7; k++)
        {
            float[] moan = Empty(3.4f);
            float low = R(70f, 120f);
            Cry(moan, 0f, 3.2f, 0.5f, t => (low * (1f - 0.18f * t), 0.12f, 0.5f * Hump(t)));
            all.Add(k * 4.2f + R(0f, 1f), Dull(moan, 520f), 0.22f, R(-1f, 1f));
        }
    }

    static float[] Branch()
    {
        float[] sound = Empty(1.8f);
        float at = 0f, low = R(120f, 190f);
        Rub(sound, 0f, 0.5f, Plank, t => (22f + 90f * t * t, t), R(0.7f, 1f), 0.7f);
        for (int k = 0; k < 4; k++, at += R(0.04f, 0.14f)) Crack(sound, 0.1f + at, low * R(1.2f, 2f), 0.25f + 0.1f * k);
        Crack(sound, 0.52f, low, 1.3f);
        Thud(sound, 0.52f, low * 0.42f, 13f, 0.7f);
        for (int k = 0; k < 9; k++) Crack(sound, 0.55f + R(0f, 0.45f), low * R(2f, 5f), R(0.08f, 0.3f));
        // It bleeds.
        Slime(sound, 0.7f, 0.7f, 0.8f, 0.45f);
        return sound;
    }

    // Wood that sticks and slips so slowly that it nearly is a throat.
    static float[] Groan()
    {
        float[] sound = Empty(3.6f);
        float low = R(62f, 88f), bends = R(0.15f, 0.4f);
        Rub(sound, 0f, 3.2f, Trunk, t => (low * (0.6f + bends * Mathf.Sin(t * 5f) + 0.5f * Hump(t)), Edge(t, 0.2f, 0.4f)), R(1f, 1.5f), 1.1f);
        Cry(sound, 0.25f, 2.8f, 0.8f, t => (low * 1.5f * (1f + bends * Hump(t) - 0.2f * t), 0.15f + 0.35f * Hump(t), 0.55f * Edge(t, 0.3f, 0.5f)));
        for (int k = 0; k < 5; k++) Crack(sound, R(0.2f, 2.8f), R(170f, 420f), R(0.1f, 0.3f));
        return Dull(sound, 2200f);
    }

    static float[] StepLate()
    {
        float[] sound = Empty(0.5f);
        Thud(sound, 0f, R(66f, 80f), 26f, 0.7f);
        Hiss(sound, 0f, 0.22f, t => (1500f - 700f * t, 0.9f, 0.4f * (1f - t) * Mathf.Clamp01(t * 20f)));
        for (int k = 0; k < 5; k++) Burst(sound, R(0.01f, 0.2f), R(1400f, 3000f), 3f, 170f, R(0.1f, 0.4f));
        return sound;
    }

    // ---- Your own hole

    static Track Scrapes() => Loop(12f, 0.4f, 1f, 0.12f, all =>
    {
        for (int k = 0; k < 13; k++)
        {
            float length = R(1f, 1.7f);
            float[] cloth = Empty(length + 0.3f);
            Drag(cloth, 0f, length, R(190f, 280f), 0.6f, Hump, 1.4f);
            Rub(cloth, 0.1f, length * 0.8f, Plank, t => (20f + 50f * Hump(t), 0.7f * Hump(t)), R(0.7f, 1.1f), 0.5f);
            all.Add(k * 0.92f + R(0f, 0.12f), cloth, R(0.7f, 1f), k % 2 == 0 ? -0.55f : 0.55f);
        }
    });

    // So close that it is in your own head: in too fast, held, and out in jerks.
    static Track OwnBreath() => Loop(12f, 0.3f, 1f, 0.05f, all =>
    {
        for (int k = 0; k < 5; k++)
        {
            float[] air = Empty(2.4f);
            float pitch = R(0.92f, 1.08f);
            Hiss(air, 0f, 0.62f, t => ((1100f + 900f * t) * pitch, 1.6f, 0.7f * Mathf.Pow(Hump(Mathf.Pow(t, 1.4f)), 1.2f) * (0.85f + 0.15f * Mathf.Sin(t * 60f))));
            Hiss(air, 0.03f, 0.6f, t => ((2900f + 500f * t) * pitch, 1.2f, 0.12f * Hump(t)));
            Hiss(air, 0.95f, 1.2f, t => ((920f - 420f * t) * pitch, 1.3f, 0.8f * Mathf.Pow(Hump(Mathf.Sqrt(t)), 1.2f) * (0.7f + 0.3f * Mathf.Sin(t * 34f))));
            Cry(air, 1f, 0.8f, 1f, t => (105f - 20f * t, 0.1f, 0.05f * Hump(t)));
            all.Add(k * 2.4f, air, k == 3 ? 0.75f : 1f);
        }
    });

    static float[] Tightens()
    {
        float[] sound = Empty(1.9f);
        Rub(sound, 0f, 1.6f, Trunk, t => (14f + 62f * t * t, 0.4f + 0.6f * t), R(1.2f, 1.8f), 1f);
        for (int k = 0; k < 4; k++) Crack(sound, 0.5f + R(0f, 1.1f), R(230f, 420f), R(0.15f, 0.4f));
        return sound;
    }

    // ---- The ring

    // Eight bars of four seconds. The ring holds on, half a tone up and back again.
    static readonly float[][] Holds = { new[] { 38f, 45f, 50f }, new[] { 38f, 45f, 50f }, new[] { 39f, 46f, 51f }, new[] { 38f, 45f, 50f }, new[] { 36f, 43f, 51f }, new[] { 38f, 45f, 53f }, new[] { 39f, 46f, 51f }, new[] { 38f, 45f, 50f } };
    // What he sings: note and seconds, 0 is where he gets his breath.
    static readonly (float note, float length)[] Tune =
    {
        (57f, 2f), (58f, 1f), (57f, 1f), (53f, 3f), (0f, 1f), (57f, 1f), (60f, 2f), (58f, 1f), (57f, 3f), (0f, 1f),
        (62f, 3f), (60f, 1f), (58f, 2f), (57f, 1f), (0f, 1f), (53f, 2f), (51f, 1f), (50f, 4f), (0f, 1f)
    };

    static Track RingSings() => Loop(Song, 4f, 0.65f, 0.5f, all =>
    {
        for (int bar = 0; bar < 8; bar++)
        {
            // Under their hoods: dark, and never all at the same moment.
            for (int man = 0; man < 6; man++) all.Add(bar * 4f + R(0f, 0.18f), Instruments.Choir(Holds[bar][man / 2] + R(-0.14f, 0.14f), 4.5f, 0.6f, 0.9f, 0.05f), 0.4f, (man - 2.5f) * 0.32f);
            float[] throat = Empty(4.4f);
            Cry(throat, 0f, 4.2f, 0.45f, t => (Tone(Holds[bar][0] - 12f), 0.05f, 0.5f * Edge(t, 0.15f, 0.25f)));
            all.Add(bar * 4f, throat, 0.5f);
            all.Add(bar * 4f, ChaseSound.Skin(43f, 1.8f, 0.35f), bar % 2 == 0 ? 0.55f : 0.35f);
        }
    });

    // They know his song: a fifth and an octave below him, and something high that is not quite with them.
    static Track RingAnswers() => Loop(Song, 4.4f, 0.6f, 0.6f, all =>
    {
        float at = 0f;
        foreach ((float note, float length) in Tune)
        {
            if (note > 0f)
                foreach ((float off, float loud, float side) in new[] { (-7f, 0.5f, -0.5f), (-12f, 0.45f, 0.4f), (12f, 0.16f, 0.7f), (12.3f, 0.13f, -0.8f) })
                    all.Add(at + 0.12f + R(0f, 0.08f), Instruments.Choir(note + off, length + 0.7f, 0.3f, 0.6f, off > 0f ? 0.35f : 0.25f), loud, side);
            at += length;
        }
    });

    // He slides from note to note and nearly breaks; nobody ever taught him words for it.
    static Track ManSings() => Loop(Song, 2.6f, 0.9f, 0.3f, all =>
    {
        float at = 0f, before = 55f;
        foreach ((float note, float length) in Tune)
        {
            float[] voice = Empty(length + 0.25f);
            if (note == 0f)
            {
                Hiss(voice, 0.1f, 0.6f, t => (700f + 500f * t, 1.6f, 0.4f * Hump(t)));
                Rub(voice, 0.1f, 0.6f, Trunk, t => (18f, Hump(t)), 1.8f, 0.35f);
            }
            else
            {
                float from = before;
                Cry(voice, 0f, length + 0.2f, 0.32f, t =>
                {
                    float now = t * length, shakes = 0.28f * Mathf.Sin(now * 5.1f * Circle) * Mathf.Clamp01((now - 0.5f) * 1.2f);
                    return (Tone(Mathf.Lerp(from, note, Mathf.SmoothStep(0f, 1f, now / 0.28f)) + shakes), 0.25f + 0.4f * Hump(t), Edge(t, 0.09f / length + 0.02f, 0.2f / length + 0.05f));
                });
                before = note;
            }
            all.Add(at, voice, 0.8f);
            at += length;
        }
    });

    // ---- The man in the trunk

    static float[] ManBreathes()
    {
        float[] sound = Empty(4.3f);
        Hiss(sound, 0f, 1.6f, t => (460f + 420f * t, 1.8f, 0.55f * Mathf.Pow(Hump(t), 1.3f)));
        Rub(sound, 0.1f, 1.5f, Trunk, t => (8f + 22f * t, Hump(t)), R(1f, 1.3f), 0.8f);
        Hiss(sound, 1.95f, 2.1f, t => (620f - 320f * t, 1.3f, 0.65f * Mathf.Pow(Hump(Mathf.Sqrt(t)), 1.3f)));
        Cry(sound, 2f, 1.8f, 0.9f, t => (92f - 22f * t, 0.2f, 0.26f * Hump(Mathf.Sqrt(t))));
        Slime(sound, 2f, 1.4f, 0.6f, 0.25f);
        return sound;
    }

    // What runs through the veins of the sawn face, at the pace of the heart.
    static Track Sap() => Dull(Loop(Beat * 8f, 1.6f, 0.9f, 0.3f, all =>
    {
        for (int k = 0; k < 8; k++)
        {
            float[] pump = Empty(1.1f);
            foreach (float at in new[] { 0f, 0.27f }) Rub(pump, at, 0.05f, Trunk, _ => (45f, 1f), 0.75f, at == 0f ? 3f : 1.8f);
            Hiss(pump, 0.05f, 0.8f, t => (210f + 330f * Hump(t), 2.4f, 0.6f * Hump(t)));
            all.Add(k * Beat, Blood(1f), 0.8f);
            all.Add(k * Beat, pump, 0.6f, k % 2 == 0 ? -0.4f : 0.4f);
        }
    }), 900f);

    static Track RootsTear() => Loop(8f, 0.9f, 1f, 0.15f, all =>
    {
        for (int k = 0; k < 8; k++)
        {
            float[] pull = Empty(1.9f);
            Rub(pull, 0f, 1.6f, Trunk, t => (45f + 70f * Drift(t, k), 0.5f + 0.5f * Hump(t)), R(1f, 1.5f), 0.9f);
            Slime(pull, 0f, 1.6f, 0.8f, 0.5f);
            all.Add(k, pull, 0.7f, R(-0.4f, 0.4f));
        }
        for (int k = 0; k < 110; k++)
        {
            float[] fibre = Empty(0.25f);
            Crack(fibre, 0f, R(180f, 640f), 1f);
            all.Add(R(0f, 8f), fibre, R(0.08f, 0.4f), R(-0.6f, 0.6f));
        }
    });

    static float[] RootGives()
    {
        float[] sound = Empty(1.4f);
        for (int k = 0; k < 9; k++) Crack(sound, 0.02f * k + R(0f, 0.012f), R(130f, 380f), 0.3f + 0.06f * k);
        Thud(sound, 0.2f, 46f, 9f, 1.2f);
        Slime(sound, 0.18f, 0.9f, 0.6f, 1f);
        Glide(sound, 0.2f, 240f, 70f, 0.25f, 8f, 0.7f);
        return sound;
    }

    // Up until it tears, held far too long, and down into the wood. Little above 5000: loud, not sharp.
    static float[] ManScreams()
    {
        float[] sound = Empty(3.7f);
        float top = R(410f, 470f);
        float High(float t) => Mathf.Lerp(190f, top, Mathf.SmoothStep(0f, 1f, t / 0.14f)) * (1f - 0.52f * Mathf.Pow(Mathf.InverseLerp(0.55f, 1f, t), 1.4f)) * (1f + 0.03f * Mathf.Sin(t * 74f));
        float Loud(float t) => Mathf.Clamp01(t * 26f) * Mathf.Pow(1f - t, 0.55f);
        Cry(sound, 0f, 3.4f, 0.95f, t => (High(t), 0.75f + 0.25f * Hump(t), Loud(t)));
        Cry(sound, 0.03f, 3.2f, 0.8f, t => (High(t) * 0.503f, 0.75f, 0.6f * Loud(t)));
        // The wood he is shrieks at the same height.
        Rub(sound, 0f, 3.2f, Plank, t => (High(t) * 0.5f, 0.7f * Loud(t)), 1.1f, 0.5f);
        for (int i = 0; i < sound.Length; i++) sound[i] = Bent(sound[i] * 1.8f);
        return Dull(sound, 4800f);
    }

    static float[] TreeScreams()
    {
        float[] sound = Empty(3.4f);
        float top = R(210f, 390f), waits = R(0.12f, 0.3f);
        float High(float t) => Mathf.Lerp(80f, top, Mathf.SmoothStep(0f, 1f, t / waits)) * (1f - 0.45f * t * t) * (1f + 0.05f * Mathf.Sin(t * 47f));
        float Loud(float t) => Mathf.Clamp01(t * 12f) * Mathf.Pow(1f - t, 0.7f);
        Rub(sound, 0f, 3.1f, Trunk, t => (High(t), Loud(t)), R(1.7f, 2.4f), 1.2f);
        Cry(sound, 0.05f, 2.9f, 1f, t => (High(t) * 1.01f, 0.6f, 0.6f * Loud(t)));
        for (int k = 0; k < 4; k++) Crack(sound, R(0f, 1.6f), R(150f, 300f), 0.4f);
        return Dull(sound, 3000f);
    }

    // ---- The heart, the way out, and home

    static Track Heart() => Loop(Beat * 8f, 0.5f, 1f, 0.12f, all =>
    {
        for (int k = 0; k < 8; k++)
        {
            all.Add(k * Beat, Blood(1f), 1f);
            float[] wet = Empty(0.4f);
            Slime(wet, 0f, 0.3f, 0.7f, 0.5f);
            all.Add(k * Beat + 0.02f, wet, 0.3f, 0.15f);
        }
    });

    // Tones an octave apart that all climb one octave in one round: where the loop ends every one stands where the next began, so it rises for ever.
    static Track Rises()
    {
        const float length = 16f, lowest = 20f;
        const int count = 9;
        var loop = new Track(length);
        foreach ((float into, float loud, float side) in new[] { (1f, 0.4f, -0.5f), (1.0595f, 0.26f, 0.5f), (1.4983f, 0.26f, 0f) })
        {
            float[] sound = Empty(length);
            double start = 0.0;
            for (int k = 0; k < count; k++)
            {
                double scale = lowest * into * Math.Pow(2, k) * length / Math.Log(2);
                for (int i = 0; i < sound.Length; i++)
                {
                    double up = i / (double)sound.Length, turn = start + scale * (Math.Pow(2, up) - 1);
                    sound[i] += Bent((float)Math.Sin(2 * Math.PI * turn) * 1.8f) * Mathf.Pow(Hump((float)(k + up) / count), 2.2f);
                }
                start = (start + scale) % 1.0;
            }
            // Something shivers in it, a whole number of times in a round.
            for (int i = 0; i < sound.Length; i++) sound[i] *= 0.8f + 0.2f * Mathf.Sin(i * Circle * 96f / sound.Length);
            loop.Add(0f, sound, loud, side);
        }
        return loop;
    }

    // Feet that run, wood that is struck, and brass that falls: 143 to the minute, and no breath in it.
    static Track Flees()
    {
        const float beat = 0.42f;
        return Loop(beat * 32f, 1.6f, 0.9f, 0.22f, all =>
        {
            float[] roots = { 38f, 38f, 39f, 37f };
            for (int k = 0; k < 32; k++)
            {
                float at = k * beat, root = roots[k / 8];
                all.Add(at, ChaseSound.Skin(k % 4 == 0 ? 42f : 55f, 0.9f, k % 4 == 0 ? 0.9f : 0.6f), k % 4 == 0 ? 0.9f : 0.5f);
                if (k % 4 == 3) all.Add(at + beat * 0.66f, ChaseSound.Skin(66f, 0.5f, 0.8f), 0.5f, 0.3f);
                for (int half = 0; half < 2; half++) all.Add(at + half * beat / 2f, ChaseSound.Bows(root + (half == 1 && k % 2 == 1 ? 1f : 0f), 0.24f, 700f), half == 0 ? 0.6f : 0.42f, -0.35f);
                float[] knock = Empty(0.3f);
                Crack(knock, 0f, k % 2 == 0 ? 210f : 280f, 0.8f);
                all.Add(at + beat / 2f, knock, 0.3f, k % 2 == 0 ? 0.7f : -0.7f);
                if (k % 8 == 0) all.Add(at, ChaseSound.Brass(root - 12f, beat * 6f, 3f), 0.6f, 0.2f);
                if (k % 16 == 12) all.Add(at, ChaseSound.Screech(76f, beat * 4f, beat * 3.6f, 4f), 0.3f, -0.2f);
            }
        });
    }

    // Paper as large as a wood, with the wood still in it.
    static float[] Folds()
    {
        float[] sound = Empty(1.8f);
        float shut = R(0.75f, 1f);
        for (int k = 0; k < 90; k++)
        {
            float t = Mathf.Sqrt(R(0f, 1f));
            Burst(sound, t * shut, R(700f, 2900f), 1.8f, R(60f, 190f), R(0.1f, 0.6f) * t);
        }
        Hiss(sound, 0f, shut, t => (500f + 900f * t, 0.8f, 0.4f * t * t));
        Rub(sound, 0f, shut, Trunk, t => (16f + 80f * t * t, 0.3f + 0.7f * t), R(1f, 1.4f), 1f);
        for (int k = 0; k < 5; k++) Crack(sound, shut - 0.03f * k, R(120f, 300f), 0.9f - 0.13f * k);
        Thud(sound, shut, R(48f, 58f), 9f, 1.1f);
        return sound;
    }

    static float[] MouthShuts()
    {
        float[] sound = Empty(1.8f);
        Hiss(sound, 0f, 0.4f, t => (260f + 300f * t, 1f, 0.6f * t * t));
        Slime(sound, 0.1f, 0.5f, 0.6f, 0.8f);
        Thud(sound, 0.42f, 41f, 6f, 1.7f);
        for (int k = 0; k < 5; k++) Crack(sound, 0.42f + 0.012f * k, 90f + 40f * k, 0.9f - 0.12f * k);
        Slime(sound, 0.45f, 1f, 0.5f, 0.7f);
        return Dull(sound, 3000f);
    }

    // Twice for nothing, and then everybody at once.
    static float[] Spits()
    {
        const float bursts = 1.3f;
        float[] sound = Empty(3.6f);
        foreach ((float at, float loud) in new[] { (0f, 0.5f), (0.55f, 0.8f) })
        {
            Cry(sound, at, 0.4f, 1f, t => (74f - 18f * t, 0.3f + 0.4f * t, loud * Hump(t)));
            Slime(sound, at + 0.05f, 0.35f, 0.7f, 0.6f * loud);
        }
        Cry(sound, bursts, 1.5f, 1f, t => (88f - 46f * t, 1f - 0.6f * t, 1.5f * Mathf.Clamp01(t * 20f) * Mathf.Pow(1f - t, 0.8f)));
        Hiss(sound, bursts, 1.4f, t => (1100f - 750f * t, 0.9f, 1.1f * Mathf.Clamp01(t * 24f) * Mathf.Pow(1f - t, 1.3f)));
        Thud(sound, bursts, 44f, 6f, 1.1f);
        Slime(sound, bursts, 1.8f, 0.6f, 1.5f);
        // The floor, one after another.
        for (int k = 0; k < 4; k++)
        {
            float at = bursts + 0.45f + 0.3f * k + R(0f, 0.1f);
            Thud(sound, at, R(52f, 70f), 13f, 0.9f - 0.12f * k);
            Slime(sound, at, 0.4f, 0.8f, 0.6f);
        }
        return Dull(sound, 4500f);
    }
}
