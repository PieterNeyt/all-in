using UnityEngine;
using static SoundKit;

// What the host keeps downstairs, calculated: wood, iron and something wet. Fairy-tale big, no recordings.
public static class TortureSound
{
    // Moments in seconds, for whoever moves the picture along. A stroke of the saw is one way.
    public const float SawStroke = 0.8f, BladePasses = 0.7f, RackTooth = 0.6f, RackToothFalls = 0.42f, MaidenShut = 1.7f, PressDown = 3.6f;
    const float SawLoop = SawStroke * 6f, RackLoop = RackTooth * 6f, RailLoop = 4.8f, CauldronLoop = 24f;

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Air("Saw", 0.05f, Saw, AudioClipLoadType.CompressedInMemory);
        batch.Four("Blade swings", 0.42f, Blade);
        batch.Air("Rack wheel", 0.04f, Rack, AudioClipLoadType.CompressedInMemory);
        batch.Short("Iron maiden shuts", 0.66f, () => InRoom(Maiden(), 6f, 4.5f, 0.45f));
        batch.Short("Press comes down", 0.6f, () => InRoom(Press(), 6f, 2.6f, 0.35f));
        batch.Four("Cage rattles", 0.42f, () => InRoom(Cage(), 2.4f, 2.4f, 0.35f));
        batch.Four("Cage swings", 0.26f, () => InRoom(CageSwings(), 3f, 2.4f, 0.35f));
        batch.Air("Hook rail", 0.03f, Rail, AudioClipLoadType.CompressedInMemory);
        batch.Air("Cauldron", 0.03f, Cauldron, AudioClipLoadType.CompressedInMemory);
        batch.Four("Wet slap", 0.45f, () => InRoom(Slap(), 1f, 1.4f, 0.25f));
        batch.Four("Blood drip", 0.2f, () => InRoom(Thick(), 0.9f, 2f, 0.3f));
        batch.Four("Bone cracks", 0.42f, () => InRoom(Bone(), 1f, 1.4f, 0.22f));
        batch.Short("Body dragged", 0.4f, () => InRoom(Body(), 5.6f, 1.8f, 0.3f));
        batch.Four("Muffled scream", 0.2f, () => InRoom(Scream(), 4f, 2.8f, 0.6f));
        return batch.Report;
    }

    // ---- Machines ----

    // There and back. The way back is lighter.
    static Track Saw()
    {
        var loop = new Track(SawLoop);
        Happen(loop, 1.8f, 0.8f, 0.3f, things =>
        {
            for (int n = 0; n < 6; n++)
            {
                bool isPush = n % 2 == 0;
                float[] stroke = Empty(SawStroke + 0.2f);
                float pitch = isPush ? 1f : 1.13f;
                // Teeth per second follow the arm: slow, fast, slow.
                Rub(stroke, 0f, SawStroke * 0.92f, Plank, t => (30f + 150f * Hump(t), Mathf.Pow(Hump(t), 0.6f)), 1.5f * pitch, 0.5f);
                Hiss(stroke, 0f, SawStroke * 0.92f, t => (1500f * pitch + 900f * Hump(t), 1.1f, 0.3f * Hump(t) * (0.6f + 0.4f * Mathf.Sin(t * 180f))));
                if (isPush) Burst(stroke, 0.46f, 420f, 1.5f, 60f, 0.6f);
                things.Add(n * SawStroke, stroke, isPush ? 0.6f : 0.4f, isPush ? -0.1f : 0.1f);
            }
        });
        return loop;
    }

    // It comes from one side, passes your nose and goes. The steel still sings.
    static Track Blade()
    {
        var pass = new Track(1.8f);
        float pitch = R(0.9f, 1.1f), way = R(0f, 1f) < 0.5f ? -1f : 1f;
        Filter left = new Filter(), right = new Filter(), deep = new Filter();
        for (int i = 0; i < pass.Length; i++)
        {
            float t = i / (float)Rate - BladePasses, near = Mathf.Exp(-t * t * 26f), side = Mathf.Clamp(t * 3.4f, -1f, 1f) * way, tone = (t < 0f ? 1f : Mathf.Lerp(1f, 0.6f, t * 4f)) * pitch;
            left.Pass(R(-1f, 1f), (500f + 900f * near) * tone, 1.6f);
            right.Pass(R(-1f, 1f), (500f + 900f * near) * tone, 1.6f);
            deep.Pass(R(-1f, 1f), 130f * tone, 1.5f);
            float sing = (Mathf.Sin(Circle * 1870f * pitch * t) + 0.6f * Mathf.Sin(Circle * 2893f * pitch * t)) * 0.035f * Mathf.Exp(-Mathf.Abs(t) * 5f);
            pass.Left[i] = ((left.Band * 0.5f + deep.Band * 0.4f) * near + sing) * Mathf.Sqrt(0.5f - side * 0.45f);
            pass.Right[i] = ((right.Band * 0.5f + deep.Band * 0.4f) * near + sing) * Mathf.Sqrt(0.5f + side * 0.45f);
        }
        return Finish(pass, 2.2f, 0.25f);
    }

    // Click by click the pawl falls into the next tooth, and the rope says how tight it is.
    static Track Rack()
    {
        var loop = new Track(RackLoop);
        Happen(loop, 2f, 0.8f, 0.3f, things =>
        {
            for (int n = 0; n < 6; n++)
            {
                float[] tooth = Empty(0.8f);
                Rub(tooth, 0f, RackToothFalls, Plank, t => (22f + 30f * t, 0.3f + 0.7f * t), 0.75f, 0.22f);
                Iron(tooth, RackToothFalls, 470f, 30f, 0.6f);
                Thud(tooth, RackToothFalls, 122f, 28f, 0.6f);
                Iron(tooth, RackToothFalls + 0.035f, 690f, 45f, 0.2f);
                things.Add(n * RackTooth, tooth, 0.5f);
            }
        });
        return loop;
    }

    static float[] Maiden()
    {
        float[] sound = Empty(4.5f);
        Rub(sound, 0f, MaidenShut - 0.05f, Hinge, t => (13f + 45f * t * t, 0.35f + 0.65f * t), 0.5f, 0.4f);
        // The iron, and then all the points that find their hole.
        Thud(sound, MaidenShut, 47f, 6f, 1f);
        Iron(sound, MaidenShut, 176f, 3.2f, 0.9f);
        Iron(sound, MaidenShut + 0.01f, 263f, 4.5f, 0.6f);
        for (int k = 0; k < 12; k++) Iron(sound, MaidenShut + 0.05f + k * 0.017f + R(0f, 0.012f), R(1100f, 2300f), 40f, 0.2f);
        // And the bolt.
        Iron(sound, MaidenShut + 0.75f, 520f, 20f, 0.3f);
        Thud(sound, MaidenShut + 0.75f, 110f, 26f, 0.3f);
        return sound;
    }

    // The screw turns three times, each time heavier; then what is below gives way.
    static float[] Press()
    {
        float[] sound = Empty(PressDown + 1.4f);
        foreach ((float at, float force) in new[] { (0f, 0.5f), (1.15f, 0.75f), (2.3f, 1f) })
        {
            Rub(sound, at, 0.95f, Hinge, t => (20f + 40f * force * t, force * Mathf.Pow(Hump(t), 0.7f)), 0.42f, 0.5f);
            Rub(sound, at + 0.1f, 0.85f, Plank, t => (16f + 14f * t, force * Hump(t)), 0.55f, 0.35f);
            Thud(sound, at + 1f, 82f, 20f, 0.25f);
        }
        for (int k = 0; k < 9; k++) Snap(sound, PressDown - 0.45f + k * 0.055f + R(0f, 0.03f), R(0.2f, 0.6f));
        Thud(sound, PressDown, 58f, 11f, 1f);
        Sticky(sound, PressDown + 0.03f, 0.32f, 0.7f, 0.8f);
        return sound;
    }

    // Somebody took hold of the bars.
    static float[] Cage()
    {
        float[] sound = Empty(1.6f);
        float at = 0f;
        for (int k = 0; k < 7; k++, at += R(0.07f, 0.17f)) Iron(sound, at, R(430f, 640f), R(15f, 24f), R(0.4f, 1f) * Mathf.Exp(-k * 0.12f));
        for (int k = 0; k < 6; k++) Iron(sound, R(0.05f, 1f), R(1500f, 2300f), 45f, R(0.1f, 0.25f));
        return sound;
    }

    static float[] CageSwings()
    {
        float[] sound = Empty(2.4f);
        float pitch = R(0.8f, 1.05f);
        Rub(sound, 0f, 1f, Hinge, t => (15f + 14f * Hump(t), Hump(t)), 0.8f * pitch, 0.5f);
        Rub(sound, 1.15f, 1f, Hinge, t => (13f + 10f * Hump(t), 0.75f * Hump(t)), 0.72f * pitch, 0.5f);
        for (int k = 0; k < 3; k++) Iron(sound, R(0.1f, 1.9f), R(1500f, 2100f), 40f, R(0.08f, 0.2f));
        return sound;
    }

    // Two small wheels over a rail, with a joint every 1.2 seconds, and a hook that swings below it.
    static Track Rail()
    {
        Track loop = Blow(RailLoop, ear =>
        {
            Filter roll = new Filter(), shrill = new Filter();
            return (at, noise) =>
            {
                float turn = at / 0.6f * Circle, wobble = 0.75f + 0.25f * Mathf.Sin(turn);
                roll.Pass(noise, 310f + 30f * Mathf.Sin(turn), 3f);
                shrill.Pass(noise, 1750f, 22f);
                return roll.Band * 0.12f * wobble + shrill.Band * 0.012f * Mathf.Pow(wobble, 6f);
            };
        });
        Happen(loop, 2f, 0.7f, 0.3f, things =>
        {
            for (int n = 0; n < 4; n++)
            {
                float[] joint = Empty(0.5f);
                Iron(joint, 0f, 610f, 26f, 0.5f);
                Iron(joint, 0.11f, 640f, 28f, 0.35f);
                things.Add(n * 1.2f + 0.3f, joint, 0.45f, -0.3f);
                float[] hook = Empty(0.4f);
                Iron(hook, 0f, R(1350f, 1600f), 24f, 0.3f);
                things.Add(n * 1.2f + R(0.6f, 0.9f), hook, 0.25f, 0.3f);
            }
        });
        return loop;
    }

    // Soup, says the host. It is too thick for soup.
    static Track Cauldron()
    {
        Track loop = Blow(CauldronLoop, ear =>
        {
            Filter fire = new Filter(), simmer = new Filter();
            return (at, noise) =>
            {
                float gust = Drift(at / CauldronLoop, 2f + ear);
                fire.Pass(noise, 130f + 60f * gust, 0.8f);
                simmer.Pass(noise, 340f + 60f * gust, 2.5f);
                return fire.Low * (0.15f + 0.15f * gust) + simmer.Band * 0.03f;
            };
        });
        Happen(loop, 1.2f, 0.85f, 0.2f, things =>
        {
            for (float at = 0f; at < CauldronLoop; at += R(0.05f, 0.42f))
            {
                float tone = R(95f, 300f);
                float[] bubble = Empty(0.6f);
                Glide(bubble, 0f, tone, tone * R(1.5f, 2.3f), R(0.08f, 0.16f), R(16f, 26f), 1f);
                Burst(bubble, R(0.05f, 0.09f), tone * 4f, 1.5f, 70f, 0.4f);
                things.Add(at, bubble, Mathf.Pow(R(0.3f, 1f), 2f) * 0.35f, R(-0.5f, 0.5f));
            }
        });
        return loop;
    }

    // ---- Wet ----

    // Something that does not want to let go: many small bubbles that burst while it is pulled loose.
    public static void Sticky(float[] sound, float at, float length, float pitch, float size)
    {
        Hiss(sound, at, length, t => ((520f + 900f * t) * pitch, 2.2f, 0.3f * size * Mathf.Pow(Hump(t), 1.5f)));
        for (int k = 0; k < length * 90f; k++)
        {
            float tone = R(320f, 1100f) * pitch;
            Glide(sound, at + R(0f, 1f) * length, tone, tone * R(1.4f, 2.4f), 0.015f, R(90f, 170f), R(0.1f, 0.4f) * size);
        }
    }

    static float[] Slap()
    {
        float[] sound = Empty(0.7f);
        float pitch = R(0.85f, 1.15f);
        Ring(sound, 0f, 98f * pitch, 28f, 0.6f);
        Burst(sound, 0f, 480f * pitch, 0.8f, 42f, 1.2f);
        Burst(sound, 0.004f, 1700f * pitch, 0.8f, 95f, 0.45f);
        Sticky(sound, 0.05f, R(0.12f, 0.22f), pitch, 0.4f);
        return sound;
    }

    // Lower than water, and it falls apart instead of ringing.
    public static float[] Thick()
    {
        float[] sound = Empty(0.4f);
        float tone = R(230f, 330f);
        Burst(sound, 0f, tone * 2.5f, 1f, 95f, 0.7f);
        Glide(sound, 0.008f, tone, tone * 1.7f, 0.05f, 40f, 0.8f);
        if (R(0f, 1f) < 0.5f) Glide(sound, R(0.09f, 0.16f), tone * 1.6f, tone * 2.2f, 0.03f, 80f, 0.25f);
        return sound;
    }

    static void Snap(float[] sound, float at, float size)
    {
        float tone = R(650f, 1300f);
        Burst(sound, at, tone, 2.5f, 210f, 1.6f * size);
        Burst(sound, at + 0.006f, tone * 2.4f, 2f, 320f, 0.9f * size);
        Ring(sound, at, tone * 0.32f, 75f, 0.35f * size);
    }

    static float[] Bone()
    {
        float[] sound = Empty(0.7f);
        float at = 0f;
        // A few fibres first, and then all of it.
        int fibres = (int)R(2f, 5.9f);
        for (int k = 0; k < fibres; k++, at += R(0.02f, 0.07f)) Snap(sound, at, R(0.15f, 0.4f));
        Snap(sound, at, 1f);
        Sticky(sound, at + 0.01f, 0.1f, 0.9f, 0.3f);
        return sound;
    }

    // Three pulls. Something with buttons goes over the edge of every stone.
    static float[] Body()
    {
        float[] sound = Empty(5f);
        foreach (float at in new[] { 0f, 1.6f, 3.2f })
        {
            Drag(sound, at, 1.25f, 150f, 0.12f, t => Mathf.Pow(Hump(t), 0.6f), 0.55f);
            Hiss(sound, at, 1.25f, t => (620f, 0.8f, 0.22f * Hump(t)));
            Sticky(sound, at + 0.2f, 0.9f, 0.7f, 0.12f);
            for (float bump = 0.25f; bump < 1.2f; bump += R(0.25f, 0.36f)) Thud(sound, at + bump, R(88f, 104f), 26f, 0.28f);
            Thud(sound, at + 1.3f, 74f, 18f, 0.5f);
        }
        return sound;
    }

    // An instrument that cries, behind stone. A throat of saw teeth, no person.
    static float[] Scream()
    {
        float length = R(1.3f, 2f), pitch = R(0.85f, 1.25f), turn = 0f, other = 0f;
        float[] sound = Empty(length + 0.3f);
        Filter throat = new Filter(), wall = new Filter(), behind = new Filter();
        for (int i = 0; i < (int)(length * Rate); i++)
        {
            float t = i / (length * Rate), seconds = i / (float)Rate, tone = pitch * (380f + 260f * Mathf.SmoothStep(0f, 1f, t * 4f) - 250f * t * t) * (1f + 0.03f * Mathf.Sin(seconds * Circle * 6.7f) + 0.02f * Mathf.Sin(seconds * Circle * 31f));
            turn = (turn + tone / Rate) % 1f;
            other = (other + tone * 1.51f / Rate) % 1f;
            throat.Pass(turn * 2f - 1f + (other - 0.5f) * 0.6f * t + R(-0.5f, 0.5f), 900f * pitch, 1.4f);
            // Two walls take away the words, if there were any.
            wall.Pass(throat.Band, 520f, 0.8f);
            behind.Pass(wall.Low, 700f, 0.7f);
            sound[i] = behind.Low * Mathf.Clamp01(t * 9f) * Mathf.Pow(Mathf.Clamp01((1f - t) * 3f), 1.3f);
        }
        return sound;
    }
}
