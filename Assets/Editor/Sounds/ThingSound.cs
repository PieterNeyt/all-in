using System;
using UnityEngine;
using static SoundKit;

// Things that are touched, the body of the player, steps and the two scares. Steps on wood and stone are those of HallSound.
public static class ThingSound
{
    // Moments in seconds, for whoever moves the picture along.
    public const float CuttersSnap = 1.12f, FlashAt = 0.05f, FlashReady = 2.5f, SwellTop = 3.7f;
    const float BreathLoop = 14f, ScaredLoop = 9f;

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Helmet turns", 0.32f, () => InRoom(HelmetTurns(), 3f, 2.6f, 0.4f));
        batch.Short("Vent lid", 0.45f, () => InRoom(VentLid(), 2.8f, 1.8f, 0.35f));
        batch.Short("Rug lifted", 0.17f, () => InRoom(RugLifted(), 1.8f, 1f, 0.15f));
        batch.Short("Crate pushed", 0.48f, () => InRoom(Pushed(1.7f, 105f, 0f), 2.6f, 1.6f, 0.3f));
        batch.Short("Sideboard pushed", 0.55f, () => InRoom(Pushed(2.4f, 72f, 1f), 3.6f, 2.4f, 0.35f));
        batch.Short("Dome lifted", 0.38f, () => InRoom(DomeLifted(), 3.4f, 2.2f, 0.3f));
        batch.Four("Cutlery", 0.24f, () => InRoom(Cutlery(), 1f, 1.8f, 0.2f));
        batch.Four("Plate", 0.3f, () => InRoom(Plate(), 1.2f, 1.8f, 0.2f));
        batch.Short("Bell cord", 0.26f, () => InRoom(BellCord(), 4.5f, 2.6f, 0.4f));
        batch.Short("Bolt cutters", 0.6f, () => InRoom(BoltCutters(), 3f, 2.2f, 0.35f));
        batch.Short("Water rises", 0.2f, () => InRoom(WaterRises(), 9f, 2.8f, 0.4f));
        batch.Short("Barrel knock", 0.5f, () => InRoom(BarrelKnock(), 3f, 2.4f, 0.4f));
        batch.Short("Camera flash", 0.36f, () => InRoom(CameraFlash(), 3f, 1.4f, 0.12f));
        batch.Short("Key picked up", 0.2f, () => InRoom(KeyPickedUp(), 1.8f, 1.6f, 0.25f));

        batch.Short("Blink", 0.09f, () => InRoom(Blink(), 0.3f, 0.3f, 0.05f));
        batch.Air("Breath", 0.0085f, () => Breath(BreathLoop, 4, 0f));
        batch.Air("Breath scared", 0.0105f, () => Breath(ScaredLoop, 7, 1f));
        batch.Four("Heartbeat", 0.45f, () => InRoom(Heartbeat(), 0.8f, 0.4f, 0.08f));
        batch.Four("Host close", 0.17f, () => InRoom(HostClose(), 2.6f, 0.9f, 0.12f, R(0f, 1f) < 0.5f ? -0.6f : 0.6f));

        batch.Short("Scare swells", 0.42f, () => InRoom(ScareSwells(), 7f, 3.5f, 0.6f));
        // Below -6 dB, also after the compression.
        batch.Short("Scare jumps", 0.46f, () => InRoom(ScareJumps(), 3f, 2.5f, 0.3f));

        batch.Four("Step carpet", 0.3f, () => InRoom(StepCarpet(), 0.6f, 0.8f, 0.12f));
        batch.Four("Step tiles", 0.5f, () => InRoom(StepTiles(), 0.9f, 1.8f, 0.4f));
        batch.Four("Step water", 0.2f, () => InRoom(StepWater(), 1.1f, 1.8f, 0.35f));
        batch.Four("Step blood", 0.38f, () => InRoom(StepBlood(), 0.9f, 1f, 0.18f));
        return batch.Report;
    }

    // ---- Iron and silver ----

    // Slow, so that you do not know whether you heard it.
    static float[] HelmetTurns()
    {
        float[] sound = Empty(2f);
        Rub(sound, 0f, 1.35f, Hinge, t => (13f + 16f * Hump(t), Mathf.Pow(Hump(t), 0.7f)), 1.15f, 0.5f);
        Iron(sound, 1.42f, 870f, 13f, 0.35f);
        Iron(sound, 1.5f, 1130f, 28f, 0.1f);
        return sound;
    }

    static float[] VentLid()
    {
        float[] sound = Empty(2.2f);
        Iron(sound, 0f, 700f, 30f, 0.3f);
        Rub(sound, 0.08f, 0.75f, Hinge, t => (34f + 30f * t, Hump(t)), 0.95f, 0.42f);
        // The lid falls against the wall and sings.
        foreach ((float at, float size) in new[] { (0.95f, 1f), (1.09f, 0.4f), (1.17f, 0.18f) })
        {
            Iron(sound, at, 268f, 8f, 0.75f * size);
            Iron(sound, at, 611f, 14f, 0.35f * size);
        }
        return sound;
    }

    static float[] DomeLifted()
    {
        float[] sound = Empty(2.8f);
        Iron(sound, 0f, 1450f, 24f, 0.25f);
        Iron(sound, 0.07f, 1620f, 30f, 0.12f);
        // Silver that hangs free keeps ringing, and it was not round.
        foreach ((float tone, float fall, float size) in new[] { (884f, 2.2f, 0.4f), (2210f, 3f, 0.28f), (4060f, 5f, 0.12f) })
        {
            Ring(sound, 0.1f, tone, fall, size);
            Ring(sound, 0.1f, tone * 1.0035f, fall * 1.1f, size * 0.7f);
        }
        return sound;
    }

    static float[] Cutlery()
    {
        float[] sound = Empty(0.8f);
        int touches = (int)R(1f, 3.9f);
        for (int k = 0; k < touches; k++) Iron(sound, k * R(0.06f, 0.13f), R(2300f, 3600f), R(20f, 38f), R(0.4f, 1f) * Mathf.Pow(0.7f, k));
        // The table under it.
        Burst(sound, 0f, 380f, 1.5f, 90f, 0.35f);
        return sound;
    }

    // Glazed clay on wood; it lands on its edge and comes to rest.
    static float[] Plate()
    {
        float[] sound = Empty(0.9f);
        float tone = R(1150f, 1500f), wobble = R(0.05f, 0.08f), at = 0f;
        for (int k = 0; k < 4; k++, at += wobble, wobble *= 0.68f)
        {
            float size = Mathf.Pow(0.5f, k);
            Ring(sound, at, tone, 30f, 0.5f * size);
            Ring(sound, at, tone * 2.32f, 44f, 0.4f * size);
            Ring(sound, at, tone * 3.9f, 70f, 0.2f * size);
            Burst(sound, at, 520f, 1.3f, 110f, 0.5f * size);
        }
        return sound;
    }

    // You pull a rope here, and somewhere else a small bell moves that has not moved for years.
    static float[] BellCord()
    {
        float[] sound = Empty(3.6f);
        Rub(sound, 0f, 0.45f, Plank, t => (50f + 40f * t, Hump(t)), 1.2f, 0.12f);
        Iron(sound, 0.42f, 540f, 34f, 0.22f);
        foreach ((float at, float size) in new[] { (0.85f, 1f), (1.17f, 0.75f), (1.55f, 0.4f), (1.98f, 0.18f) })
        {
            foreach ((float tone, float fall, float loud) in new[] { (1240f, 3f, 0.4f), (1249f, 3.4f, 0.28f), (3180f, 5.5f, 0.2f), (5650f, 10f, 0.08f) }) Ring(sound, at, tone, fall, loud * size);
            Burst(sound, at, 2300f, 1f, 320f, 0.25f * size);
        }
        return sound;
    }

    // It strains, it strains, it snaps, and the halves fall.
    static float[] BoltCutters()
    {
        float[] sound = Empty(2.4f);
        Iron(sound, 0f, 620f, 32f, 0.25f);
        Rub(sound, 0.15f, 0.95f, Hinge, t => (18f + 75f * t * t, 0.25f + 0.75f * t), 0.95f, 0.26f);
        Iron(sound, CuttersSnap, 930f, 15f, 0.9f);
        Burst(sound, CuttersSnap, 2600f, 0.8f, 150f, 1.1f);
        Thud(sound, CuttersSnap, 150f, 26f, 0.5f);
        foreach ((float at, float size) in new[] { (1.42f, 0.45f), (1.5f, 0.3f), (1.56f, 0.32f), (1.66f, 0.14f), (1.73f, 0.08f) }) Iron(sound, at, R(1300f, 1900f), 26f, size);
        return sound;
    }

    static float[] KeyPickedUp()
    {
        float[] sound = Empty(1.3f);
        Hiss(sound, 0f, 0.14f, t => (2600f, 0.8f, 0.1f * Hump(t)));
        foreach ((float at, float tone, float size) in new[] { (0.12f, 2150f, 0.8f), (0.2f, 2720f, 0.5f), (0.33f, 2150f, 0.35f), (0.5f, 2720f, 0.16f) }) Iron(sound, at, tone, 13f, size);
        return sound;
    }

    // The flash, and then a small whine that climbs until it can do it again.
    static float[] CameraFlash()
    {
        float[] sound = Empty(2.8f);
        Iron(sound, 0f, 2300f, 90f, 0.5f);
        Burst(sound, FlashAt, 1500f, 0.6f, 55f, 1.1f);
        Thud(sound, FlashAt, 210f, 60f, 0.3f);
        float turn = 0f;
        int first = (int)(0.25f * Rate), last = (int)(FlashReady * Rate);
        for (int i = first; i < last; i++)
        {
            float t = (i - first) / (float)(last - first);
            turn = (turn + Mathf.Lerp(900f, 6400f, 1f - (1f - t) * (1f - t)) / Rate) % 1f;
            sound[i] += (Mathf.Sin(Circle * turn) + 0.3f * Mathf.Sin(Circle * 2f * turn)) * 0.045f * Mathf.Clamp01(t * 8f) * Mathf.Clamp01((1f - t) * 25f);
        }
        Ring(sound, FlashReady, 3100f, 45f, 0.12f);
        return sound;
    }

    // ---- Cloth, wood and water ----

    static float[] RugLifted()
    {
        float[] sound = Empty(1.4f);
        float fold = 0f;
        Hiss(sound, 0f, 0.95f, t =>
        {
            if (R(0f, 1f) < 0.0025f * Hump(t)) fold = R(0.3f, 1f);
            fold *= 0.996f;
            return (700f + 500f * t, 0.8f, 0.5f * (0.35f + fold) * Mathf.Pow(Hump(t), 0.8f));
        });
        Hiss(sound, 0f, 0.95f, t => (160f, 1f, 0.3f * Hump(t)));
        // The corner folds over.
        Burst(sound, 0.98f, 190f, 1f, 24f, 1.1f);
        Burst(sound, 0.99f, 1500f, 0.8f, 45f, 0.2f);
        return sound;
    }

    // One push of somebody heavy. Full means that there is porcelain in it.
    public static float[] Pushed(float length, float tone, float full)
    {
        float[] sound = Empty(length + 0.6f);
        Thud(sound, 0f, tone * 0.9f, 20f, 0.35f);
        Drag(sound, 0.05f, length, tone, 0.09f, t => Mathf.Clamp01(t * 9f) * Mathf.Clamp01((1f - t) * 5f) * (0.75f + 0.25f * Mathf.Sin(t * 17f)), 0.6f);
        Rub(sound, 0.1f, length * 0.85f, Plank, t => (24f + 22f * Hump(t), Hump(t)), tone / 125f, 0.2f);
        Thud(sound, length, tone, 17f, 0.6f);
        for (float at = 0.15f; full > 0f && at < length + 0.25f; at += R(0.05f, 0.2f)) Ring(sound, at, R(1500f, 3300f), R(35f, 60f), R(0.03f, 0.13f) * full);
        return sound;
    }

    // Seven seconds: the longer it lasts, the higher the bubbles, because there is less room left.
    static float[] WaterRises()
    {
        const float length = 7f;
        float[] sound = Empty(length + 0.6f);
        float Swell(float t) => Mathf.SmoothStep(0f, 1f, t * 5f) * Mathf.SmoothStep(0f, 1f, (1f - t) * 5f);
        Hiss(sound, 0f, length, t => (420f + 520f * t, 1.3f, 0.13f * Swell(t)));
        Hiss(sound, 0f, length, t => (130f + 90f * t, 1.6f, 0.16f * Swell(t)));
        for (float at = 0.3f; at < length - 0.4f; at += R(0.015f, 0.09f))
        {
            float tone = Mathf.Lerp(260f, 620f, at / length) * R(0.75f, 1.6f);
            Glide(sound, at, tone, tone * R(1.15f, 1.5f), 0.06f, R(28f, 60f), R(0.08f, 0.4f) * Mathf.Clamp01(at) * Mathf.Clamp01(length - at));
        }
        return sound;
    }

    // From the inside, and not in a hurry.
    static float[] BarrelKnock()
    {
        float[] sound = Empty(2.2f);
        foreach ((float at, float size) in new[] { (0f, 0.8f), (0.42f, 0.9f), (1.15f, 1f) })
        {
            foreach ((float tone, float fall, float loud) in new[] { (112f, 11f, 0.8f), (181f, 15f, 0.55f), (296f, 24f, 0.35f), (520f, 42f, 0.16f) }) Ring(sound, at, tone * R(0.98f, 1.02f), fall, loud * size);
            Burst(sound, at, 330f, 1.2f, 70f, 0.8f * size);
            // The hoops.
            Iron(sound, at + 0.01f, 640f, 40f, 0.07f * size);
        }
        return sound;
    }

    // ---- The body ----

    // Two lids. Nobody hears that in reality, but in a dark hall you do.
    static float[] Blink()
    {
        float[] sound = Empty(0.2f);
        Burst(sound, 0f, 260f, 1f, 90f, 0.6f);
        Burst(sound, 0.07f, 340f, 1f, 110f, 0.4f);
        Burst(sound, 0.07f, 1900f, 1.5f, 260f, 0.12f);
        return sound;
    }

    static float[] Heartbeat()
    {
        float[] sound = Empty(0.7f);
        Music.Heart(sound, 0f, R(0.85f, 1f));
        return sound;
    }

    // In through the nose, out through the mouth. Scared it goes faster, higher, and it shakes.
    static Track Breath(float length, int breaths, float fear)
    {
        float each = length / breaths;
        return Blow(length, ear =>
        {
            Filter nose = new Filter(), throat = new Filter(), mouth = new Filter();
            return (at, noise) =>
            {
                int n = (int)(at / each);
                float t = at / each % 1f, loud = 0.85f + 0.15f * Mathf.Sin(n * 2.4f), into = Mathf.Pow(Hump(t / 0.4f), 1.3f) * loud, outward = Mathf.Pow(Hump(Mathf.Pow(Mathf.Max(0f, (t - 0.44f) / 0.46f), 0.65f)), 1.4f) * loud;
                float shake = 1f - fear * 0.4f * (0.5f + 0.5f * Mathf.Sin(t * each * Circle * 8.5f));
                nose.Pass(noise, 1500f + 500f * into + 300f * fear, 1.6f);
                throat.Pass(noise, 560f + 120f * fear, 2.6f);
                mouth.Pass(noise, 1180f + 250f * fear, 3.4f);
                return nose.Band * 0.1f * into * shake + (throat.Band * 0.09f + mouth.Band * 0.045f) * outward * shake;
            };
        });
    }

    // Right behind your ear: lips, teeth and air, in the rhythm of a sentence, and never a word.
    static float[] HostClose()
    {
        float[] sound = Empty(2.2f);
        float at = 0f;
        int syllables = (int)R(4f, 6.9f);
        for (int k = 0; k < syllables; k++)
        {
            float length = R(0.13f, 0.24f) * (k == syllables - 1 ? 2.2f : 1f), low = R(420f, 820f), high = R(1050f, 2300f), end = R(0.7f, 1.2f), teeth = R(4300f, 5200f);
            if (at + length > 2.1f) break;
            Hiss(sound, at, length, t => (low * Mathf.Lerp(1f, end, t), 4.5f, 0.24f * Mathf.Pow(Hump(t), 1.3f)));
            Hiss(sound, at, length, t => (high * Mathf.Lerp(1f, end, t), 6f, 0.16f * Mathf.Pow(Hump(t), 1.3f)));
            if (R(0f, 1f) < 0.55f) Hiss(sound, at + length * 0.7f, 0.1f, t => (teeth, 1.3f, 0.09f * Hump(t)));
            // His mouth is too wet.
            if (R(0f, 1f) < 0.4f) Glide(sound, at, R(900f, 1500f), R(2000f, 2600f), 0.012f, 160f, 0.3f);
            at += length + (R(0f, 1f) < 0.25f ? R(0.15f, 0.3f) : R(0.01f, 0.05f));
        }
        return sound;
    }

    // ---- Scares ----

    // Many strings that begin together and slowly stop agreeing. No beat, only more and more, and then it is gone.
    static float[] ScareSwells()
    {
        const float length = 5f, top = SwellTop / length;
        float[] sound = Empty(length + 0.3f);
        float[] tones = { 73.4f, 77.8f, 146.8f, 155.6f, 220f, 233f, 311f, 329.6f, 466f, 494f };
        var turns = new float[tones.Length];
        float Swell(float t) => t < top ? Mathf.Pow(t / top, 2.4f) : Mathf.Pow(Mathf.SmoothStep(0f, 1f, (1f - t) / (1f - top)), 1.5f);
        for (int i = 0; i < (int)(length * Rate); i++)
        {
            float t = i / (length * Rate), swell = Swell(t);
            for (int k = 0; k < tones.Length; k++)
            {
                float bend = 1f + (k % 2 == 0 ? -0.035f : 0.05f) * t * t + 0.004f * Mathf.Sin(t * length * Circle * (4.3f + k * 0.37f));
                turns[k] = (turns[k] + tones[k] * bend / Rate) % 1f;
                // A bowed string: the edge gets sharper while it swells.
                float wave = Mathf.Sin(Circle * turns[k]) + swell * 0.5f * Mathf.Sin(Circle * 2f * turns[k]) + swell * swell * 0.35f * Mathf.Sin(Circle * 3f * turns[k]);
                sound[i] += wave * swell * 0.09f / Mathf.Sqrt(1f + k * 0.25f);
            }
        }
        Hiss(sound, 0f, length, t => (500f + 1900f * Swell(t), 2.5f, 0.07f * Swell(t) * Swell(t)));
        return sound;
    }

    // One time in the whole game. Loud because of what it is, not because of its level.
    static float[] ScareJumps()
    {
        const float length = 1.7f;
        float[] sound = Empty(length + 0.3f);
        float[] tones = { 311f, 329.6f, 466f, 523f, 740f, 784f, 1175f, 1245f };
        var turns = new float[tones.Length];
        Filter throat = new Filter(), teeth = new Filter();
        for (int i = 0; i < (int)(length * Rate); i++)
        {
            float t = i / (float)Rate, loud = Mathf.Clamp01(t / 0.02f) * Mathf.Exp(-Mathf.Max(0f, t - 0.45f) * 4f) * Mathf.Clamp01((length - t) * 8f), cry = 0f;
            for (int k = 0; k < tones.Length; k++)
            {
                float bend = 1f + 0.16f * Mathf.Clamp01(t / 0.12f) - 0.12f * Mathf.Clamp01((t - 0.35f) / 1.1f) + 0.02f * Mathf.Sin(t * Circle * (17f + k * 1.3f));
                turns[k] = (turns[k] + tones[k] * bend / Rate) % 1f;
                cry += turns[k] * 2f - 1f;
            }
            float noise = R(-1f, 1f);
            throat.Pass(cry * 0.12f + noise * 0.35f, 1150f, 1.1f);
            teeth.Pass(cry * 0.05f + noise * 0.4f, 2900f, 1.4f);
            sound[i] = (float)Math.Tanh((throat.Band * 1.1f + teeth.Band * 0.6f) * 1.6f) * loud * 0.55f;
        }
        Thud(sound, 0f, 49f, 6f, 0.4f);
        return sound;
    }

    // ---- Steps ----

    // Carpet eats the heel. What is left is the weight.
    static float[] StepCarpet()
    {
        float[] sound = Empty(0.4f);
        float pitch = R(0.92f, 1.08f), toe = R(0.08f, 0.11f);
        foreach ((float at, float size) in new[] { (0.002f, 1f), (toe, R(0.4f, 0.55f)) })
        {
            Ring(sound, at, 78f * pitch, 34f, 0.5f * size);
            Burst(sound, at, 170f * pitch, 0.9f, 48f, 1.1f * size);
            Burst(sound, at, 900f * pitch, 0.7f, 60f, 0.09f * size);
        }
        return sound;
    }

    static float[] StepTiles()
    {
        float[] sound = Empty(0.4f);
        float pitch = R(0.94f, 1.06f), toe = R(0.07f, 0.1f);
        foreach ((float at, float size) in new[] { (0.002f, 1f), (toe, R(0.3f, 0.45f)) })
        {
            Ring(sound, at, 205f * pitch, 70f, 0.18f * size);
            Ring(sound, at, 1640f * pitch, 130f, 0.26f * size);
            Ring(sound, at, 3320f * pitch, 190f, 0.16f * size);
            Burst(sound, at, 1500f * pitch, 1.2f, 210f, 0.8f * size);
            Burst(sound, at, 4300f * pitch, 1f, 280f, 0.45f * size);
        }
        // The floor is never quite dry.
        Burst(sound, toe + 0.02f, 2600f, 0.9f, 45f, 0.07f * R(0.6f, 1.3f));
        return sound;
    }

    static float[] StepWater()
    {
        float[] sound = Empty(0.8f);
        float pitch = R(0.9f, 1.1f);
        Ring(sound, 0.002f, 92f * pitch, 30f, 0.3f);
        Burst(sound, 0f, 620f * pitch, 0.8f, 26f, 0.8f);
        Burst(sound, 0.03f, 2300f * pitch, 0.7f, 17f, 0.22f);
        // What was thrown up falls back.
        int drops = (int)R(6f, 11.9f);
        for (int k = 0; k < drops; k++)
        {
            float tone = R(480f, 1500f);
            Glide(sound, R(0.05f, 0.5f), tone, tone * R(1.2f, 1.6f), 0.04f, R(45f, 90f), R(0.08f, 0.3f));
        }
        return sound;
    }

    // It does not splash, it holds on: a flat slap, and then the sole comes loose.
    static float[] StepBlood()
    {
        float[] sound = Empty(0.6f);
        float pitch = R(0.9f, 1.1f), loose = R(0.2f, 0.27f);
        Ring(sound, 0.002f, 84f * pitch, 34f, 0.45f);
        Burst(sound, 0f, 390f * pitch, 0.9f, 48f, 0.9f);
        TortureSound.Sticky(sound, loose, 0.13f, pitch, 0.5f);
        return sound;
    }
}
