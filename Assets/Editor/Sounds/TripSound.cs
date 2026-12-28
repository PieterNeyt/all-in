using UnityEditor;
using UnityEngine;
using static SoundKit;

// What a trip sounds like for whoever is in it: soft, dull, and a little too close.
public static class TripSound
{
    const float RoomLoop = 12f, BreathLoop = 8f, FeetLoop = 4f, VoicesLoop = 6f;

    static readonly (float tone, float ring, float size)[] Rubber = { (640f, 7f, 1f), (1180f, 9f, 0.7f), (1900f, 10f, 0.35f) }, Leather = { (190f, 5f, 1f), (410f, 6f, 0.7f), (760f, 7f, 0.3f) };

    [MenuItem("Hotel/Parts/Trip sounds")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Trip heart", 0.5f, () => InRoom(Heart(), 0.8f, 0.3f, 0.05f));
        batch.Air("Trip room", 0.05f, Room, AudioClipLoadType.CompressedInMemory);
        batch.Four("Trip swallow", 0.4f, () => InRoom(Swallow(), 1.5f, 0.5f, 0.12f));
        batch.Four("Trip rubber", 0.3f, () => InRoom(Stretches(), 1.6f, 0.5f, 0.08f));
        batch.Short("Trip pop", 0.45f, () => InRoom(Pop(), 1.4f, 0.8f, 0.15f));
        batch.Four("Trip folds", 0.35f, () => InRoom(Folds(), 1f, 0.4f, 0.06f));
        batch.Short("Trip zipper", 0.35f, () => InRoom(Zipper(), 2f, 0.4f, 0.06f));
        batch.Air("Trip tiny feet", 0.03f, TinyFeet, AudioClipLoadType.CompressedInMemory);
        batch.Air("Trip tiny voices", 0.03f, TinyVoices, AudioClipLoadType.CompressedInMemory);
        batch.Short("Trip ceiling cracks", 0.6f, () => InRoom(CeilingCracks(), 4.5f, 2f, 0.25f));
        batch.Short("Trip huge wood", 0.6f, () => InRoom(HugeWood(), 6f, 3f, 0.35f));
        batch.Air("Trip giant breathes", 0.06f, GiantBreathes, AudioClipLoadType.CompressedInMemory);
        batch.Four("Trip glove", 0.35f, () => InRoom(Glove(), 1.6f, 0.4f, 0.06f));
        batch.Short("Trip falls", 0.5f, Falls);
        return batch.Report;
    }

    // As through a pillow: twice through the same low filter.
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

    // From the inside: the blood after the beat is louder than the beat. The second one falls where the walls of ThroatAct bulge.
    static float[] Heart()
    {
        float[] sound = Empty(0.6f);
        foreach ((float at, float tone, float size) in new[] { (0f, 46f, 1f), (0.243f, 57f, 0.6f) })
        {
            Glide(sound, at, tone * 1.7f, tone, 0.07f, 13f, size * R(0.9f, 1f));
            Burst(sound, at, 125f, 1f, 34f, 0.7f * size);
            Hiss(sound, at + 0.03f, 0.17f, t => (Mathf.Lerp(260f, 120f, t), 1.2f, Hump(t) * 0.22f * size));
        }
        return Dull(sound, 420f);
    }

    // Tones that nearly agree, in air that leans to one side. TripSounds bends it.
    static Track Room()
    {
        Track loop = Blow(RoomLoop, ear =>
        {
            Filter low = new Filter(), ring = new Filter();
            return (at, noise) =>
            {
                float turn = at / RoomLoop;
                low.Pass(noise, 130f + 60f * Drift(turn, ear * 2f), 1.2f);
                ring.Pass(noise, 430f + 180f * Drift(turn, 3f + ear), 14f);
                return low.Band * 0.5f + ring.Band * 0.1f * Drift(turn, 5f + ear * 3f);
            };
        });
        for (int i = 0; i < loop.Length; i++)
        {
            float turn = i / (float)loop.Length;
            // Whole numbers of waves in the loop, so there is no seam.
            float Tone(int waves, float seed) => (float)System.Math.Sin(2.0 * System.Math.PI * waves * i / loop.Length) * Drift(turn, seed);
            float middle = Tone(660, 1f) + 0.6f * Tone(989, 2f);
            loop.Left[i] += 0.16f * (middle + 0.8f * Tone(667, 4f) + 0.25f * Tone(1871, 6f));
            loop.Right[i] += 0.16f * (middle + 0.8f * Tone(655, 5f) + 0.25f * Tone(1880, 7f));
        }
        return loop;
    }

    // It shuts, something goes down, and behind it everything lets go again.
    static float[] Swallow()
    {
        float[] sound = Empty(1f);
        float slow = R(0.9f, 1.15f), tone = R(0.9f, 1.1f);
        Burst(sound, 0.01f, 700f * tone, 2f, 70f, 0.5f);
        Hiss(sound, 0.02f, 0.16f * slow, t => (Mathf.Lerp(900f, 260f, t) * tone, 2.5f, Hump(t) * 0.6f));
        Glide(sound, 0.13f * slow, 95f * tone, 60f * tone, 0.12f, 14f, 0.9f);
        Glide(sound, 0.19f * slow, 210f * tone, 520f * tone, 0.09f, 26f, 0.55f);
        Glide(sound, 0.3f * slow, 330f * tone, 170f * tone, 0.1f, 24f, 0.4f);
        for (int k = 0; k < 9; k++)
        {
            float at = R(0.34f, 0.8f) * slow;
            Glide(sound, at, R(260f, 420f), R(480f, 800f), 0.035f, 55f, R(0.05f, 0.16f));
            Burst(sound, at, R(500f, 1200f), 2f, 90f, R(0.05f, 0.2f));
        }
        return Dull(sound, 1900f);
    }

    // Rubber that is pulled: it sticks and slips so evenly that it sings, up to where it cannot go any further, and a little back.
    static float[] Stretches()
    {
        float[] sound = Empty(1.3f);
        float from = R(170f, 230f), to = from * R(1.6f, 2.3f), length = R(0.6f, 0.95f);
        Squeak(sound, 0.02f, length, t => Mathf.Lerp(from, to, t * t), 1f);
        Squeak(sound, length + 0.07f, 0.17f, t => to * (1.25f - 0.5f * t), 0.5f);
        return Dull(sound, 1700f);
    }

    static void Squeak(float[] sound, float at, float length, System.Func<float, float> tone, float size)
    {
        Filter[] rings = { new Filter(), new Filter(), new Filter() };
        float phase = 0f, loose = 0f;
        int first = (int)(at * Rate), count = (int)(length * Rate);
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            loose += (R(-1f, 1f) - loose) * 0.002f;
            phase = (phase + tone(t) * (1f + 1.6f * loose) / Rate) % 1f;
            float slip = (Mathf.Pow(1f - phase, 3f) - 0.25f + R(-0.12f, 0.12f)) * Mathf.Pow(Hump(t), 0.7f) * (0.75f + 0.25f * Mathf.Sin(t * length * Circle * 17f));
            for (int k = 0; k < rings.Length; k++)
            {
                rings[k].Pass(slip, Rubber[k].tone * (1f + 0.35f * t), Rubber[k].ring);
                sound[first + i] += rings[k].Band * Rubber[k].size * size;
            }
        }
    }

    // Behind a pillow, and then the scraps come down.
    static float[] Pop()
    {
        float[] sound = Empty(1.1f);
        Glide(sound, 0f, 260f, 70f, 0.05f, 24f, 1f);
        Burst(sound, 0f, 480f, 0.7f, 45f, 1.6f);
        Hiss(sound, 0.02f, 0.4f, t => (Mathf.Lerp(700f, 240f, t), 0.9f, (1f - t) * (1f - t) * 0.35f));
        for (int k = 0; k < 7; k++) Burst(sound, 0.12f + 0.1f * k + R(0f, 0.07f), R(350f, 800f), 1.5f, 60f, 0.2f * (1f - k * 0.1f));
        return Dull(sound, 1500f);
    }

    // The sheet bends with a rustle, and a nail goes along the fold.
    static float[] Folds()
    {
        float[] sound = Empty(0.85f);
        float grain = 0f, bends = R(0.26f, 0.36f), nail = R(0.12f, 0.18f);
        Hiss(sound, 0f, bends, t =>
        {
            if (R(0f, 1f) < 0.005f * Hump(t)) grain = R(0.3f, 1f);
            grain *= 0.991f;
            return (1500f + 500f * t, 0.8f, (0.1f + grain) * Hump(t) * 0.7f);
        });
        Hiss(sound, bends + 0.03f, nail, t => (Mathf.Lerp(1700f, 3000f, t), 1.6f, Mathf.Pow(Hump(t), 0.6f) * 0.8f));
        Burst(sound, bends + nail + 0.04f, 520f, 1f, 70f, 0.5f);
        return Dull(sound, 3600f);
    }

    // Tooth by tooth, down a whole back: it hangs once.
    static float[] Zipper()
    {
        float[] sound = Empty(1.6f);
        for (float at = 0.02f; at < 1.35f;)
        {
            float t = at / 1.35f, pace = t > 0.42f && t < 0.52f ? 24f : Mathf.Lerp(55f, 150f, t);
            Burst(sound, at, Mathf.Lerp(1500f, 2700f, t) * R(0.95f, 1.05f), 4f, 260f, R(0.6f, 1f) * (0.5f + 0.5f * t));
            Burst(sound, at, 620f, 2f, 200f, 0.35f);
            at += R(0.85f, 1.15f) / pace;
        }
        Burst(sound, 1.38f, 900f, 2f, 90f, 0.8f);
        return Dull(sound, 3800f);
    }

    // Bare feet of people a hand high, from the left to the right and the other way.
    static Track TinyFeet()
    {
        var loop = new Track(FeetLoop);
        Happen(loop, 0.4f, 1f, 0.12f, all =>
        {
            for (int who = 0; who < 11; who++)
            {
                float at = (who + R(0f, 1f)) / 11f * FeetLoop, pace = R(8f, 12f), tone = R(0.8f, 1.25f), from = R(-0.9f, 0.9f), to = -from * R(0.3f, 1f), near = R(0.3f, 1f);
                int steps = (int)(R(0.8f, 1.8f) * pace);
                for (int k = 0; k < steps; k++)
                {
                    float[] tap = Empty(0.06f);
                    float size = k % 2 == 0 ? 1f : 0.8f, t = k / (float)steps;
                    Burst(tap, 0f, 1150f * tone * R(0.94f, 1.06f), 1.6f, 150f, size);
                    Glide(tap, 0f, 420f * tone, 260f * tone, 0.02f, 120f, 0.35f * size);
                    all.Add(at + (k + R(0f, 0.2f)) / pace, Dull(tap, 3200f), near * (0.15f + 0.85f * Hump(t)), Mathf.Lerp(from, to, t));
                }
            }
        });
        return loop;
    }

    // They call each other. No words, only how a frightened crowd goes up and down.
    static Track TinyVoices()
    {
        var loop = new Track(VoicesLoop);
        Happen(loop, 0.5f, 1f, 0.2f, all =>
        {
            const int crowd = 44;
            for (int who = 0; who < crowd; who++) all.Add((who + R(0f, 1f)) / crowd * VoicesLoop, Call(R(430f, 760f), R(1.55f, 1.9f), Chance.Next(1, 6)), R(0.3f, 1f), R(-0.9f, 0.9f));
        });
        return loop;
    }

    // Small: how much smaller the mouth is than ours.
    static float[] Call(float tone, float small, int syllables)
    {
        float[] sound = Empty(syllables * 0.17f + 0.1f);
        Filter one = new Filter(), two = new Filter();
        float at = 0.01f, phase = 0f;
        for (int s = 0; s < syllables; s++)
        {
            float length = R(0.07f, 0.13f), pitch = tone * R(0.88f, 1.2f), slide = R(0.85f, 1.35f);
            Vector2 mouth = Vector2.Lerp(new Vector2(420f, 1900f), new Vector2(760f, 1150f), R(0f, 1f)) * small;
            int first = (int)(at * Rate), count = (int)(length * Rate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                phase = (phase + pitch * Mathf.Lerp(1f, slide, t) / Rate) % 1f;
                float source = ((Mathf.Pow(1f - phase, 2f) - 0.333f) * 2f + R(-0.08f, 0.08f)) * Mathf.Pow(Hump(t), 0.6f);
                one.Pass(source, mouth.x, 4f);
                two.Pass(source, mouth.y, 6f);
                sound[first + i] += one.Band + two.Band * 0.4f;
            }
            at += length + R(0.01f, 0.04f);
        }
        return Dull(sound, 3400f);
    }

    // First a hair, then all of it, and plaster that comes down.
    static float[] CeilingCracks()
    {
        const float breaks = 1.15f;
        float[] sound = Empty(3.6f);
        for (float at = 0.05f, wait = 0.3f; at < breaks && wait > 0.03f; at += wait, wait *= 0.8f)
        {
            float size = Mathf.Lerp(0.4f, 1.3f, at / breaks);
            Burst(sound, at, R(700f, 1700f), 4f, 110f, size);
            Burst(sound, at, 260f, 2f, 60f, size * 0.7f);
        }
        Thud(sound, breaks, 58f, 7f, 0.5f);
        Burst(sound, breaks, 900f, 0.6f, 28f, 2.6f);
        Burst(sound, breaks + 0.06f, 420f, 0.8f, 16f, 1.7f);
        for (int k = 0; k < 46; k++) Burst(sound, breaks + 0.1f + 2.1f * Mathf.Pow(R(0f, 1f), 1.6f), R(400f, 2200f), 2.5f, R(60f, 160f), R(0.08f, 0.45f));
        Hiss(sound, breaks + 0.05f, 2.2f, t => (Mathf.Lerp(1900f, 900f, t), 0.7f, (1f - t) * (1f - t) * 0.3f));
        return Dull(sound, 4200f);
    }

    // The lid of a house over its walls: wood on wood, as slow as something of a thousand tons.
    static float[] HugeWood()
    {
        float[] sound = Empty(4.6f);
        Drag(sound, 0f, 4f, 41f, 0.12f, t => Mathf.Pow(Hump(Mathf.Pow(t, 0.8f)), 0.6f), 1.3f);
        Rub(sound, 0.2f, 3.4f, Plank, t => (7f + 16f * t + 5f * Mathf.Sin(t * 9f), Hump(t)), 0.3f, 2.2f);
        Rub(sound, 0.9f, 2.2f, Plank, t => (38f + 22f * Mathf.Sin(t * 5f), Hump(t) * 0.5f), 0.42f, 1.8f);
        Thud(sound, 4.05f, 46f, 7f, 0.45f);
        return Dull(sound, 1600f);
    }

    // One breath in and one out. A nose as wide as a door.
    static Track GiantBreathes() => Blow(BreathLoop, ear =>
    {
        Filter chest = new Filter(), nose = new Filter(), flutter = new Filter();
        return (at, noise) =>
        {
            float into = Mathf.Pow(Hump((at - 1f) / 2.6f), 1.2f), outward = Mathf.Pow(Hump(Mathf.Pow(Mathf.Clamp01((at - 4.1f) / 3.6f), 0.7f)), 1.3f);
            chest.Pass(noise, 95f + 60f * into, 1.4f);
            nose.Pass(noise, 210f + 190f * into + 60f * outward + 25f * ear, 1.8f);
            flutter.Pass(noise, 520f, 3f);
            float shiver = 0.75f + 0.25f * Mathf.Sin(at * Circle * 9f);
            return chest.Band * (into * 0.7f + outward) + nose.Band * (into + outward * 0.7f) * 0.7f + flutter.Band * outward * shiver * 0.18f;
        };
    });

    // Cloth of a glove over you, and the leather below it gives.
    static float[] Glove()
    {
        float[] sound = Empty(1.3f);
        float thread = 0f, length = R(0.8f, 1.15f);
        Hiss(sound, 0f, length, t =>
        {
            if (R(0f, 1f) < 0.01f) thread = R(0.2f, 1f);
            thread *= 0.996f;
            return (Mathf.Lerp(600f, 1050f, Hump(t)), 0.7f, (0.35f + 0.65f * thread) * Mathf.Pow(Hump(t), 0.8f) * 0.8f);
        });
        Rub(sound, 0.15f, length * 0.7f, Leather, t => (22f + 20f * t, Hump(t)), R(0.9f, 1.1f), 0.5f);
        return Dull(sound, 1700f);
    }

    // Three seconds of air that gets higher and nearer, and then you are back in your body: it stops in one dull knock.
    static Track Falls()
    {
        const float lands = 3f;
        var all = new Track(3.8f);
        for (int ear = 0; ear < 2; ear++)
        {
            Filter wind = new Filter(), whistle = new Filter();
            float[] to = ear == 0 ? all.Left : all.Right;
            for (int i = 0; i < (int)(lands * Rate); i++)
            {
                float at = i / (float)Rate, t = at / lands, noise = R(-1f, 1f), beats = 1f + 0.3f * Mathf.Sin(Circle * (3f * at + 2f * at * at) + ear * 1.3f);
                wind.Pass(noise, Mathf.Lerp(140f, 620f, t * t), 0.9f);
                whistle.Pass(noise, Mathf.Lerp(300f, 1250f, t), 9f);
                to[i] += (wind.Band * beats + whistle.Band * 0.4f * t) * 2.6f * Mathf.Lerp(0.08f, 1f, t * t) * Mathf.Clamp01(at * 4f) * Mathf.Clamp01((lands - at) / 0.03f);
            }
        }
        float[] knock = Empty(0.7f);
        Thud(knock, 0f, 62f, 11f, 0.6f);
        all.Add(lands - 0.01f, Dull(knock, 500f), 1f);
        return all;
    }
}
