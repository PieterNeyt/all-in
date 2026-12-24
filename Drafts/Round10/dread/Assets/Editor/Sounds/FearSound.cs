using System;
using UnityEditor;
using UnityEngine;
using static SoundKit;

// The sounds of fear, see Fear and Dread. Made of bodies with their own tones: a force goes into wood, glass, bone or a throat, and
// what that thing cannot hold comes out. How fast a tone dies follows from what it is made of (Klatzky, Pai and Krotkov, 2000).
public static class FearSound
{
    const float NapkinLoop = 10.8f, GlassLoop = 12f, HeartLoop = 9f, LowLoop = 24f;
    // What a material loses in every swing. Bone lies in flesh, so nothing rings there.
    const float Wood = 0.028f, Cloth = 0.11f, Stone = 0.05f, Bone = 0.16f, Horn = 0.07f;

    static readonly (float tone, float size)[]
        DoorWood = { (96f, 1f), (173f, 0.9f), (262f, 0.55f), (388f, 0.5f), (551f, 0.3f), (760f, 0.2f), (1130f, 0.1f) },
        FloorWood = { (58f, 1f), (111f, 0.85f), (196f, 0.6f), (334f, 0.4f), (610f, 0.22f), (980f, 0.12f) },
        TableWood = { (82f, 1f), (151f, 0.8f), (236f, 0.5f), (410f, 0.25f) },
        StoneFloor = { (140f, 0.35f), (420f, 0.2f), (2150f, 0.1f) },
        Nail = { (1480f, 0.5f), (2650f, 1f), (4300f, 0.5f) },
        Knuckle = { (310f, 1f), (820f, 0.8f), (1650f, 0.5f), (2900f, 0.22f) };

    [MenuItem("Hotel/Sounds/Fear")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        const AudioClipLoadType AtHand = AudioClipLoadType.CompressedInMemory;
        batch.Air("Fear glass", 0.024f, Glass, AtHand);
        batch.Air("Fear heart", 0.05f, OtherHeart, AtHand);
        batch.Air("Fear napkin", 0.028f, UnderNapkin, AtHand);
        batch.Air("Fear low", 0.05f, Low, AtHand);

        batch.Four("Fear breath in", 0.2f, () => InRoom(BreathIn(R(1.7f, 2.3f)), 3.2f, 1.2f, 0.1f));
        batch.Four("Fear swallow", 0.32f, () => InRoom(Swallows(), 1.7f, 1.8f, 0.14f));
        batch.Four("Fear napkin in", 0.3f, () => InRoom(NapkinIn(), 1.8f, 1f, 0.08f));
        batch.Four("Fear nails", 0.2f, () => InRoom(Nails(), 2.6f, 1.2f, 0.12f));
        batch.Four("Fear seam", 0.26f, () => InRoom(Seam(), 4.6f, 1.2f, 0.12f));
        batch.Four("Fear joint", 0.42f, () => InRoom(Joint(), 1.7f, 1.4f, 0.12f));
        batch.Four("Fear neck", 0.34f, () => InRoom(Neck(), 3.8f, 1.4f, 0.12f));
        batch.Four("Fear chair", 0.3f, () => InRoom(ChairLegs(), 1.7f, 1.8f, 0.2f));
        batch.Four("Fear knock", 0.4f, () => InRoom(Knocks(new[] { 0f, 0.31f, R(1.05f, 1.35f) }), 2.8f, 1.6f, 0.16f));
        batch.Short("Fear knock Barnaby", 0.34f, () => InRoom(Begs(Speaker.Bro), 5f, 1.6f, 0.16f));
        batch.Short("Fear knock Pip", 0.34f, () => InRoom(Begs(Speaker.Tourist), 5f, 1.6f, 0.16f));
        batch.Four("Fear above", 0.42f, () => InRoom(Above(), 4.4f, 2.4f, 0.3f));
        batch.Four("Fear on wood", 0.42f, () => InRoom(Limb(FloorWood, Wood, 1f, 1f, false), 1.1f, 1.2f, 0.14f));
        batch.Four("Fear on cloth", 0.4f, () => InRoom(Limb(TableWood, Cloth, 1.2f, 0.18f, true), 1.1f, 1.2f, 0.12f));
        batch.Four("Fear on stone", 0.36f, () => InRoom(Limb(StoneFloor, Stone, 0.8f, 1.5f, false), 1.2f, 1.8f, 0.2f));
        batch.Short("Fear host laughs", 0.4f, () => InRoom(LateLaugh(), 5f, 2.4f, 0.3f));
        batch.Four("Fear hold in", 0.18f, () => InRoom(HoldIn(), 0.9f, 0.3f, 0.04f));
        batch.Four("Fear let go", 0.2f, () => InRoom(LetGo(), 2.6f, 0.3f, 0.04f));
        batch.Short("Fear fright", 0.8f, () => InRoom(Fright(), 4.2f, 2.8f, 0.3f));
        batch.Short("Fear lullaby 1", 0.16f, () => InRoom(Hum(new[] { 62, 65, 69, 68 }, false), 14f, 3.4f, 0.5f));
        batch.Short("Fear lullaby 2", 0.16f, () => InRoom(Hum(new[] { 62, 65, 69, 68, 69 }, true), 16f, 3.4f, 0.5f));
        return batch.Report;
    }

    // ---- Bodies ----

    // Every tone swings by itself on the same force. Fall follows from the material: high tones die first.
    static void Body(float[] sound, float[] force, float at, (float tone, float size)[] tones, float loss, float size)
    {
        int first = (int)(at * Rate);
        foreach ((float tone, float loud) in tones)
        {
            float turn = Circle * tone / Rate, r = Mathf.Exp(-Mathf.PI * tone * loss / Rate), a = 2f * r * Mathf.Cos(turn), b = r * r, push = Mathf.Sin(turn) * loud * size, one = 0f, two = 0f;
            int rings = (int)(9f / (Mathf.PI * tone * loss) * Rate);
            for (int i = 0; i < force.Length + rings && first + i < sound.Length; i++)
            {
                float now = a * one - b * two + (i < force.Length ? force[i] * push : 0f);
                sound[first + i] += now;
                (two, one) = (one, now);
            }
        }
    }

    // How long two things touch says how hard they are: a nail a fifth of a millisecond, a palm seven.
    static float[] Touch(float milliseconds, float rough)
    {
        var force = new float[Mathf.Max(3, (int)(milliseconds * 0.001f * Rate))];
        for (int i = 0; i < force.Length; i++) force[i] = Mathf.Sin(Mathf.PI * (i + 0.5f) / force.Length) * (1f + rough * R(-1f, 1f)) * 20f / force.Length;
        return force;
    }

    // Air through a throat. Tones as in a mouth that breathes in: open, and nobody holds the voice.
    static void Air(float[] sound, float at, float length, Func<float, float> loud, Func<float, float> open, float cloth, float flutter, float size)
    {
        Filter chest = new Filter(), one = new Filter(), two = new Filter(), three = new Filter(), first = new Filter(), second = new Filter();
        int from = (int)(at * Rate), count = Mathf.Min((int)(length * Rate), sound.Length - from);
        float flap = 1f, goal = 1f, wait = 0f, tone = R(0.94f, 1.06f);
        for (int i = 0; i < count; i++)
        {
            float t = i / (length * Rate), air = R(-1f, 1f), wide = open(t);
            if (--wait <= 0f) (goal, wait) = (R(1f - flutter, 1f), Rate / R(17f, 34f));
            flap += (goal - flap) * 0.004f;
            chest.Pass(air, 420f * tone * wide, 1.3f);
            one.Pass(air, 760f * tone * wide, 2.4f);
            two.Pass(air, 1420f * tone * wide, 3.4f);
            three.Pass(air, 2560f * tone * wide, 3f);
            first.Pass(chest.Band * 0.35f + one.Band * 0.5f + two.Band * 0.5f + three.Band * 0.2f, cloth, 0.7f);
            second.Pass(first.Low, cloth * 1.6f, 0.7f);
            sound[from + i] += second.Low * loud(t) * flap * size;
        }
    }

    // Threads that let go of each other and catch again.
    static void Rustle(float[] sound, float at, float length, float tone, Func<float, float> much, float size)
    {
        float grain = 0f;
        Hiss(sound, at, length, t =>
        {
            if (R(0f, 1f) < 0.006f * much(t)) grain = R(0.2f, 1f);
            grain *= 0.984f;
            return (tone, 0.8f, (0.05f + grain) * much(t) * size);
        });
    }

    static float Edge(float t, float opens, float shuts) => Mathf.SmoothStep(0f, 1f, t / opens) * Mathf.SmoothStep(0f, 1f, (1f - t) / shuts);

    // ---- Breath and cloth ----

    // In, longer than anybody can. It stops when the cloth is against the mouth, and nothing comes out again.
    static float[] BreathIn(float length)
    {
        float[] sound = Empty(length + 0.3f);
        Air(sound, 0f, length, t => Mathf.Pow(t, 0.8f) * Mathf.Clamp01((1f - t) * length / 0.03f), t => 0.86f + 0.2f * t, 1900f, 0.6f, 1f);
        Rustle(sound, length * 0.45f, length * 0.55f, 2100f, t => t * t * Mathf.Clamp01((1f - t) * 20f), 0.25f);
        Burst(sound, length - 0.02f, 210f, 1.2f, 90f, 0.6f);
        return sound;
    }

    // Seven tenths of a breath, and a napkin that slaps shut like a valve.
    static float[] NapkinIn()
    {
        float[] sound = Empty(1.4f);
        float length = R(0.5f, 0.8f);
        Air(sound, 0f, length, t => t * t * Mathf.Clamp01((1f - t) * 25f), t => 0.8f + 0.35f * t, 1500f, 0.85f, 1f);
        Rustle(sound, 0.05f, length, 1700f, t => t * t, 0.6f);
        Glide(sound, length - 0.01f, 150f, 88f, 0.05f, 38f, 0.5f);
        Burst(sound, length - 0.01f, 640f, 0.9f, 80f, 0.7f);
        // It is still being pulled at.
        Rustle(sound, length + 0.06f, 0.4f, 1300f, t => 0.6f * (1f - t), 0.35f);
        return sound;
    }

    // Fifteen throats. A swallow is a click, a mouthful that goes down and a click again, 0.44 s in all.
    static float[] Swallows()
    {
        float[] sound = Empty(0.95f);
        for (int who = 0; who < 15; who++)
        {
            float at = 0.07f + R(0f, 1f) * 0.028f + R(0f, 1f) * 0.028f, lasts = R(0.39f, 0.48f), size = R(0.4f, 1f), throat = R(0.82f, 1.18f), bubble = 0f;
            Burst(sound, at, 1250f * throat, 3.5f, 170f, 0.35f * size);
            Glide(sound, at + 0.05f, 290f * throat, 128f * throat, 0.13f, 20f, 0.3f * size);
            Hiss(sound, at + 0.06f, lasts * 0.62f, t =>
            {
                if (R(0f, 1f) < 0.004f) bubble = R(0.4f, 1f);
                bubble *= 0.993f;
                return (Mathf.Lerp(2100f, 620f, t) * throat, 3.2f, bubble * Hump(t) * 0.5f * size);
            });
            Burst(sound, at + lasts, 860f * throat, 3f, 130f, 0.3f * size);
        }
        return sound;
    }

    // Your own breath, with cloth in the way: in it comes against your lips, out it blows away.
    static Track UnderNapkin()
    {
        var loop = new Track(NapkinLoop);
        Happen(loop, 0.2f, 1f, 0.04f, things =>
        {
            for (int n = 0; n < 3; n++)
            {
                float[] breath = Empty(3.4f);
                float into = R(1.15f, 1.35f), pause = R(0.12f, 0.2f), outOf = R(1.5f, 1.7f);
                Air(breath, 0f, into, t => Edge(t, 0.35f, 0.12f), t => 0.95f + 0.1f * t, 1250f, 0.5f, 0.75f);
                Burst(breath, into - 0.05f, 240f, 1.1f, 60f, 0.35f);
                Rustle(breath, into * 0.5f, into * 0.5f, 1500f, t => t, 0.2f);
                Air(breath, into + pause, outOf, t => Edge(t, 0.12f, 0.7f), t => 0.72f - 0.08f * t, 950f, 0.7f, 1f);
                Rustle(breath, into + pause, 0.5f, 900f, t => 1f - t, 0.3f);
                things.Add(n * NapkinLoop / 3f + R(0f, 0.15f), breath, 1f);
            }
        });
        return loop;
    }

    static float[] HoldIn()
    {
        float[] sound = Empty(0.8f);
        float length = R(0.42f, 0.52f);
        Air(sound, 0f, length, t => Edge(t, 0.3f, 0.06f), t => 0.9f + 0.25f * t, 3600f, 0.1f, 1f);
        // The throat shuts.
        Burst(sound, length - 0.012f, 520f, 2f, 150f, 0.5f);
        return sound;
    }

    // Too long held: it comes out in pieces.
    static float[] LetGo()
    {
        float[] sound = Empty(2.2f);
        float shakes = R(6.5f, 8.5f);
        Air(sound, 0f, 1.5f, t => Edge(t, 0.05f, 0.8f) * (1f - 0.55f * (1f - t) * (0.5f + 0.5f * Mathf.Sin(t * 1.5f * Circle * shakes))), t => 0.78f - 0.1f * t, 3000f, 0.15f, 1f);
        Air(sound, 1.62f, 0.5f, t => 0.35f * Hump(t), t => 0.95f, 3000f, 0.1f, 1f);
        return sound;
    }

    // ---- Nails, seams, joints ----

    // Four nails over linen: every thread is a small step, half a millimetre further, and the table below hears it.
    static float[] Nails()
    {
        const float Thread = 0.00052f;
        float[] sound = Empty(2.1f), force = Empty(2f);
        for (int finger = 0; finger < 4; finger++)
        {
            float at = finger * R(0.03f, 0.09f), length = R(1.3f, 1.7f), gone = 0f, hangs = R(0.45f, 0.7f);
            for (int i = 0; i < (int)(length * Rate) && (int)(at * Rate) + i < force.Length; i++)
            {
                float t = i / (length * Rate);
                // It hesitates half way.
                float speed = 0.055f * Mathf.Pow(Hump(t), 0.6f) * (1f - 0.85f * Mathf.Exp(-Mathf.Pow(Mathf.Abs(t - hangs) * 14f, 2f)));
                gone += speed / Rate / Thread;
                if (gone < 1f) continue;
                gone -= R(0.75f, 1.25f);
                force[(int)(at * Rate) + i] += R(0.35f, 1f) * (0.4f + speed * 12f) * (finger == 1 ? 1f : 0.65f);
            }
        }
        Body(sound, force, 0f, Nail, Horn, 0.6f);
        Body(sound, force, 0f, TableWood, Cloth, 0.35f);
        Rustle(sound, 0f, 1.7f, 2600f, Hump, 0.12f);
        // One of them catches in a thread.
        Body(sound, Touch(0.4f, 0.3f), R(1.55f, 1.7f), Nail, Horn, 0.35f);
        return sound;
    }

    // Stitch by stitch, each a bit sooner than the last. And then one that waits.
    static float[] Seam()
    {
        float[] sound = Empty(4.2f);
        float at = 0.45f, wait = R(0.42f, 0.5f);
        int stitches = (int)R(11f, 14.9f);
        for (int k = 0; k <= stitches; k++)
        {
            bool isLast = k == stitches;
            if (isLast) at += 0.6f;
            float size = isLast ? 1f : R(0.45f, 0.85f), before = Mathf.Min(wait * 0.8f, 0.3f);
            // The thread is pulled tight, and gives.
            Rub(sound, at - before, before, new[] { (1150f, 9f, 0.5f), (1900f, 11f, 0.7f), (3100f, 9f, 0.4f) }, t => (45f + 130f * t * t, 0.15f + 0.85f * t), R(0.92f, 1.08f), 0.05f * size);
            Body(sound, Touch(R(0.15f, 0.35f), 0.8f), at, new[] { (720f, 0.6f), (1900f, 1f), (3700f, 0.8f), (6100f, 0.4f) }, 0.12f, 0.3f * size);
            Rustle(sound, at, isLast ? 0.5f : 0.09f, 2500f, t => 1f - t, 0.45f * size);
            at += wait * R(0.85f, 1.15f);
            wait *= 0.87f;
        }
        return sound;
    }

    // Bubbles in the joint that burst, inside meat: short, dull, and wet in between.
    static void Crack(float[] sound, float at, float pitch, float size)
    {
        var tones = Array.ConvertAll(Knuckle, k => (k.tone * pitch, k.size));
        Body(sound, Touch(0.45f, 0.4f), at, tones, Bone, 0.5f * size);
        Body(sound, Touch(0.3f, 0.4f), at + R(0.003f, 0.007f), tones, Bone, 0.22f * size);
        Glide(sound, at, 170f * pitch, 95f * pitch, 0.03f, 55f, 0.25f * size);
    }

    static void Sinew(float[] sound, float at, float length, float pitch, float size) =>
        Rub(sound, at, length, new[] { (230f, 5f, 1f), (540f, 7f, 0.8f), (1180f, 8f, 0.35f) }, t => (14f + 42f * t, Mathf.Pow(Hump(t), 0.5f)), pitch, size);

    static float[] Joint()
    {
        float[] sound = Empty(1.3f);
        float pitch = R(0.85f, 1.1f);
        Sinew(sound, 0f, 0.55f, pitch, 0.1f);
        Crack(sound, 0.34f, pitch * 1.2f, 0.4f);
        Crack(sound, 0.58f, pitch, 1f);
        // Further than it can.
        Sinew(sound, 0.64f, 0.36f, pitch * 0.8f, 0.14f);
        Crack(sound, 1f, pitch * 0.74f, 0.7f);
        return sound;
    }

    static float[] Neck()
    {
        float[] sound = Empty(3.4f);
        float pitch = R(0.9f, 1.1f);
        Sinew(sound, 0f, 2.7f, pitch * 0.8f, 0.07f);
        for (float at = R(0.3f, 0.5f); at < 2.4f; at += R(0.16f, 0.5f)) Crack(sound, at, pitch * R(1f, 1.5f), R(0.12f, 0.34f));
        Crack(sound, 2.78f, pitch * 0.85f, 1f);
        return sound;
    }

    // ---- Glass, wood, stone ----

    // A wet finger that goes round: it sticks and slips, only the lowest tone and its doubles are heard, and it beats with the finger
    // (4 to 8 times a second, Rossing). The second glass is half a semitone away.
    static Track Glass()
    {
        Track loop = Blow(GlassLoop, ear =>
        {
            Filter skin = new Filter(), wet = new Filter();
            return (at, noise) =>
            {
                float turn = 0.5f + 0.5f * Mathf.Cos(at * Circle * 5f);
                skin.Pass(noise, 611f, 14f);
                wet.Pass(noise, 3300f, 1.4f);
                return (skin.Band * 0.03f + wet.Band * 0.035f * turn * turn) * (0.4f + 0.6f * Drift(at / GlassLoop, ear));
            };
        });
        for (int i = 0; i < loop.Length; i++)
        {
            double turn = i / (double)loop.Length;
            float slow = (float)turn, sum = 0f;
            for (int glass = 0; glass < 2; glass++)
            {
                // Whole swings in the loop, so that it has no seam.
                double swings = Mathf.Round((glass == 0 ? 611f : 629f) * GlassLoop);
                float loud = (0.35f + 0.65f * Drift(slow, 2f + glass * 1.9f)) * (0.62f + 0.38f * Mathf.Cos(slow * (glass == 0 ? 60f : 51f) * Circle)) * (glass == 0 ? 1f : 0.55f);
                float bend = 1.1f * Mathf.Sin(slow * Circle * 7f + glass);
                for (int k = 1; k <= 4; k++) sum += Mathf.Sin((float)(turn * swings * k % 1.0) * Circle + bend * k) * loud / (k * k * 1.15f);
            }
            loop.Left[i] += sum * 0.5f;
            loop.Right[i] += sum * 0.5f;
        }
        return loop;
    }

    // Two fingers wide, and then it stands still again. Somebody was looking.
    static float[] ChairLegs()
    {
        float[] sound = Empty(1.3f);
        float length = R(0.32f, 0.6f), pitch = R(0.62f, 0.85f);
        Rub(sound, 0.02f, length, Plank, t => (26f + 46f * Hump(t), Mathf.Pow(Hump(t), 0.4f)), pitch, 0.4f);
        Rub(sound, 0.03f, length, Hinge, t => (52f + 90f * Hump(t), Hump(t)), pitch * 0.8f, 0.05f);
        Drag(sound, 0.02f, length, 128f, 0.25f, t => Edge(t, 0.15f, 0.08f), 0.22f);
        if (R(0f, 1f) < 0.5f) Rub(sound, length + R(0.18f, 0.3f), 0.09f, Plank, _ => (30f, 0.6f), pitch, 0.3f);
        return sound;
    }

    static float[] Knocks(float[] times)
    {
        float[] sound = Empty(times[times.Length - 1] + 1.2f);
        for (int k = 0; k < times.Length; k++)
        {
            // Not a fist: the flat of a hand that is tired.
            float size = k == times.Length - 1 ? 0.55f : R(0.85f, 1f);
            Body(sound, Touch(R(2.2f, 3.2f), 0.25f), times[k], DoorWood, Wood, 0.8f * size);
            Body(sound, Touch(1.2f, 0.4f), times[k] + R(0.006f, 0.012f), DoorWood, Wood, 0.25f * size);
        }
        return sound;
    }

    // Five centimetres of oak with a friend behind it, or what says that it is one. The last word is the first one again, exactly.
    static float[] Begs(Speaker who)
    {
        float[] sound = Empty(4.2f), knocks = Knocks(new[] { 0f, 0.3f });
        for (int i = 0; i < knocks.Length; i++) sound[i] += knocks[i] * 0.6f;
        Behind(sound, Babble.Say(new Line { Who = who, Text = "Please. Let me in." }, 77), 0.95f, 640f, 0.75f);
        Behind(sound, Babble.Say(new Line { Who = who, Text = "Please." }, 77), 3f, 520f, 0.5f);
        return sound;
    }

    static void Behind(float[] sound, float[] what, float at, float tone, float size)
    {
        Filter one = new Filter(), two = new Filter();
        int first = (int)(at * Rate);
        for (int i = 0; i < what.Length && first + i < sound.Length; i++)
        {
            one.Pass(what[i], tone, 0.7f);
            two.Pass(one.Low, tone, 0.7f);
            sound[first + i] += two.Low * size;
        }
    }

    // A beam that gets a weight on it, and the weight that moves over: slow, and then it is still, right above you.
    static float[] Above()
    {
        float[] sound = Empty(3.8f);
        var beam = new[] { (66f, 7f, 1f), (118f, 9f, 1.1f), (187f, 10f, 0.7f), (342f, 11f, 0.35f) };
        Rub(sound, 0f, R(1.3f, 1.7f), beam, t => (5f + 17f * t * t, 0.3f + 0.7f * t), R(0.88f, 1.08f), 0.35f);
        float lands = R(1.75f, 1.95f);
        Body(sound, Touch(16f, 0.1f), lands, new[] { (34f, 1f), (52f, 1f), (88f, 0.6f), (141f, 0.3f) }, 0.07f, 1.5f);
        Rub(sound, lands + 0.25f, 0.9f, beam, t => (19f - 13f * t, 1f - t), 0.85f, 0.2f);
        for (int k = 0; k < 14; k++) Burst(sound, lands + 0.12f + 1.4f * R(0f, 1f) * R(0f, 1f), R(1700f, 4200f), 3f, R(120f, 260f), R(0.01f, 0.05f));
        return sound;
    }

    // A palm, four nails that arrive after it, and a bit of skin that slides.
    static float[] Limb((float tone, float size)[] floor, float loss, float heavy, float nails, bool isCloth)
    {
        float[] sound = Empty(0.8f);
        float pitch = R(0.93f, 1.07f);
        var under = Array.ConvertAll(floor, f => (f.tone * pitch, f.size));
        Body(sound, Touch(R(6f, 8.5f), 0.15f), 0f, under, loss, heavy * 1.3f);
        Burst(sound, 0f, isCloth ? 260f : 480f, 0.8f, 75f, 0.5f);
        float at = R(0.012f, 0.02f);
        for (int k = 0; k < 4; k++, at += R(0.007f, 0.019f))
        {
            float[] hard = Touch(R(0.18f, 0.3f), 0.2f);
            Body(sound, hard, at, Nail, Horn, 0.11f * nails * R(0.5f, 1f));
            Body(sound, hard, at, under, loss, 0.12f * nails);
        }
        Hiss(sound, 0.09f, 0.16f, t => (900f - 300f * t, 1.1f, 0.09f * Hump(t)));
        if (!isCloth) return sound;
        Rustle(sound, 0.02f, 0.4f, 1900f, t => 1f - t, 0.4f);
        // Plates know that somebody comes.
        for (int k = 0; k < 2; k++) Ring(sound, 0.02f + R(0.01f, 0.09f), R(2300f, 3100f), 24f, 0.03f);
        return sound;
    }

    // ---- What goes on inside ----

    // Slower than yours, and the fifth beat does not come. First tone 20 to 150 Hz for 0.13 s, second one higher and shorter.
    static Track OtherHeart()
    {
        var loop = new Track(HeartLoop);
        Happen(loop, 0.5f, 1f, 0.05f, things =>
        {
            for (int beat = 0; beat < 8; beat++)
            {
                if (beat == 4) continue;
                float[] sound = Empty(0.8f);
                Valve(sound, 0f, new[] { (31f, 1f), (47f, 0.9f), (74f, 0.5f), (118f, 0.22f) }, 0.13f, 1f);
                Valve(sound, 0.36f, new[] { (52f, 0.7f), (79f, 0.7f), (127f, 0.35f), (196f, 0.12f) }, 0.09f, 0.72f);
                things.Add(beat * HeartLoop / 8f + R(0.03f, 0.06f), sound, 1f);
            }
        });
        return loop;
    }

    static void Valve(float[] sound, float at, (float tone, float size)[] tones, float length, float size)
    {
        int first = (int)(at * Rate);
        foreach ((float tone, float loud) in tones)
            for (int i = 0; i < (int)(length * 1.6f * Rate); i++)
            {
                float t = i / (length * Rate);
                sound[first + i] += Mathf.Sin(Circle * tone * i / Rate) * Mathf.SmoothStep(0f, 1f, t * 7f) * Mathf.Exp(-3.2f * t) * Mathf.Clamp01((1.6f - t) * 4f) * loud * size;
            }
    }

    // Two pipes in the cellar that nearly agree. More in the chest than in the ears; the doubles are for small speakers.
    static Track Low()
    {
        var loop = new Track(LowLoop);
        for (int i = 0; i < loop.Length; i++)
        {
            double turn = i / (double)loop.Length;
            float slow = Drift((float)turn, 0.7f), sum = 0f;
            foreach ((double swings, float size) in new[] { (888.0, 1f), (902.0, 0.9f), (1320.0, 0.35f * slow), (1777.0, 0.16f), (2665.0, 0.05f) }) sum += Mathf.Sin((float)(turn * swings % 1.0) * Circle) * size;
            loop.Left[i] = loop.Right[i] = sum * (0.45f + 0.55f * slow);
        }
        return loop;
    }

    // First he has nothing to say. You think that you got away with it.
    static float[] LateLaugh()
    {
        const float Late = 1.15f;
        float[] sound = Empty(4.4f);
        Behind(sound, VillainSound.Laugh(3, 9), Late, 600f, 1f);
        return sound;
    }

    // ---- The tune ----

    // The tune of the music box, hummed by somebody with a napkin over the mouth. Between the notes it breathes in. The first time the
    // last note does not come; the second time it comes, and somebody next to it hums along, half a tone too low.
    static float[] Hum(int[] notes, bool isTwo)
    {
        const float Beat = 1.9f;
        float[] sound = Empty(notes.Length * Beat + 1.2f);
        for (int voice = 0; voice < (isTwo ? 2 : 1); voice++)
        {
            Filter one = new Filter(), two = new Filter(), nose = new Filter(), cloth = new Filter();
            float phase = 0f, tone = 0f;
            for (int k = voice == 0 ? 0 : 3; k < notes.Length; k++)
            {
                float wanted = 440f * Mathf.Pow(2f, (notes[k] - 69 - voice) / 12f) * R(0.985f, 1.005f), length = k == notes.Length - 1 ? 1.9f : 1.32f, slow = R(4.1f, 5f);
                if (tone == 0f) tone = wanted * 0.94f;
                int first = (int)((k * Beat + 0.1f + voice * 0.13f) * Rate), count = (int)(length * Rate);
                for (int i = 0; i < count && first + i < sound.Length; i++)
                {
                    float t = i / (float)count, at = i / (float)Rate;
                    tone += (wanted * (1f - 0.02f * t * t) - tone) * 0.00025f;
                    phase = (phase + tone * (1f + 0.007f * t * Mathf.Sin(at * Circle * slow)) / Rate) % 1f;
                    float source = ((Mathf.Pow(1f - phase, 2.4f) - 0.294f) * 2f + R(-0.12f, 0.12f)) * Edge(t, 0.2f, 0.35f);
                    one.Pass(source, 270f, 3f);
                    two.Pass(source, 1050f, 6f);
                    nose.Pass(source, 2300f, 7f);
                    cloth.Pass(one.Band * 0.4f + two.Band * 0.05f + nose.Band * 0.02f + source * 0.1f, 1500f, 0.7f);
                    sound[first + i] += cloth.Low * (voice == 0 ? 0.6f : 0.42f);
                }
                if (voice == 0) Air(sound, k * Beat + 0.1f + length + 0.03f, 0.45f, x => 0.16f * x * Mathf.Clamp01((1f - x) * 9f), _ => 0.95f, 1700f, 0.4f, 1f);
            }
        }
        return sound;
    }

    // ---- The loud one ----

    // No bang out of nothing: the whole room breathes in, something shouts while breathing in, every chair moves at once, and it is cut off.
    static float[] Fright()
    {
        const float Comes = 0.42f, Cut = 1.35f;
        float[] sound = Empty(2.2f);
        for (int k = 0; k < 6; k++) Air(sound, R(0f, 0.05f), Comes + 0.05f, t => t * t * t * Mathf.Clamp01((1f - t) * 12f), t => 0.8f + 0.4f * t, 5200f, 0.2f, 0.5f);
        Body(sound, Touch(9f, 0.2f), Comes, new[] { (41f, 1f), (63f, 0.9f), (104f, 0.8f), (171f, 0.5f), (290f, 0.35f) }, 0.05f, 1.7f);
        for (int k = 0; k < 7; k++) Rub(sound, Comes + R(0f, 0.05f), R(0.3f, 0.6f), Plank, t => (40f + 80f * Hump(t), 1f - t * 0.6f), R(0.55f, 1f), 0.17f);
        // Voices on air that goes the wrong way: rough, and up.
        for (int k = 0; k < 3; k++)
        {
            Filter one = new Filter(), two = new Filter();
            float phase = R(0f, 1f), from = R(250f, 420f);
            for (int i = (int)(Comes * Rate); i < (int)(Cut * Rate); i++)
            {
                float t = (i / (float)Rate - Comes) / (Cut - Comes), shiver = 1f + 0.05f * Mathf.Sin(i / (float)Rate * Circle * (23f + 7f * k));
                phase = (phase + from * Mathf.Lerp(1f, 1.75f, t) * shiver / Rate) % 1f;
                float source = ((Mathf.Pow(1f - phase, 5f) - 0.167f) * 2f + R(-0.5f, 0.5f)) * Mathf.Clamp01(t * 40f) * Mathf.Clamp01((1f - t) * 12f);
                one.Pass(source, 900f + 260f * t, 3f);
                two.Pass(source, 2100f + 300f * t, 5f);
                sound[i] += (one.Band * 0.3f + two.Band * 0.22f) * (0.5f + 0.5f * t);
            }
        }
        return sound;
    }
}
