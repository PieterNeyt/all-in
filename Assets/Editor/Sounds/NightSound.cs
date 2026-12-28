using System;
using UnityEditor;
using UnityEngine;
using static SoundKit;

// Everything after dinner that had no sound of its own: the kitchen, the comfort room, the cellar, the way out and the van.
// After RoomSound, ThingSound and TortureSound.
public static class NightSound
{
    const float KitchenLoop = 48f, YardLoop = 48f, VanLoop = 36f, EngineLoop = 8f, RollLoop = 12f, PressLoop = 4.8f, WheelLoop = 3.6f, ChainLoop = 2.4f, GroanLoop = 6f;
    // Pulses in one loop of the engine: a number of four, so that the uneven bangs fit.
    const int Bangs = 280;

    static readonly (float tone, float ring, float size)[] Gate = { (92f, 9f, 1f), (171f, 12f, 1.3f), (288f, 14f, 1.4f), (455f, 16f, 0.9f) };

    [MenuItem("Hotel/Sounds/After dinner")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Air("Room kitchen", 0.017f, Kitchen);
        batch.Air("Air yard", 0.015f, Yard);
        batch.Air("Air van", 0.011f, InVan);

        // Things that go on for as long as somebody does them.
        const AudioClipLoadType AtHand = AudioClipLoadType.CompressedInMemory;
        batch.Air("Van engine", 0.045f, Engine, AtHand);
        batch.Air("Van rolls", 0.026f, Rolls, AtHand);
        batch.Air("Press turns", 0.036f, PressTurns, AtHand);
        batch.Air("Gate wheel", 0.034f, GateWheel, AtHand);
        batch.Air("Gate chain", 0.036f, GateChain, AtHand);
        batch.Air("Gate groans", 0.045f, GateGroans, AtHand);

        batch.Short("Press lands", 0.6f, () => InRoom(PressLands(), 4f, 2.6f, 0.35f));
        batch.Four("Lever pulled", 0.44f, () => InRoom(LeverPulled(), 2f, 1.8f, 0.3f));
        batch.Four("Lever falls back", 0.38f, () => InRoom(LeverFallsBack(), 2f, 1.8f, 0.3f));
        batch.Four("Slab sinks", 0.36f, () => InRoom(SlabSinks(), 2f, 1.6f, 0.3f));
        batch.Short("Lid shuts", 0.64f, () => InRoom(LidShuts(), 5f, 4f, 0.45f));
        batch.Short("Lid falls shut", 0.5f, () => InRoom(LidFallsShut(), 2.4f, 1.8f, 0.3f));
        batch.Short("Lid opens", 0.36f, () => InRoom(LidOpens(), 3f, 2.4f, 0.4f));
        batch.Four("Cold door opens", 0.4f, () => InRoom(ColdDoorOpens(), 2.8f, 1.6f, 0.25f));
        batch.Four("Cold door shuts", 0.54f, () => InRoom(ColdDoorShuts(), 2.6f, 1.8f, 0.3f));
        batch.Four("Let loose", 0.42f, () => InRoom(LetLoose(), 2.2f, 1.6f, 0.25f));
        batch.Short("Steps come down", 0.3f, () => InRoom(StepsComeDown(), 7f, 3f, 0.6f));
        batch.Four("Host step", 0.4f, () => InRoom(HostStep(), 0.8f, 1f, 0.2f));
        batch.Four("Chalk writes", 0.1f, () => InRoom(Chalk(), 1.4f, 1f, 0.2f));

        batch.Short("Book shuts", 0.32f, () => InRoom(BookShuts(), 1.8f, 1.6f, 0.3f));
        batch.Four("Pen scratches", 0.1f, () => InRoom(PenScratches(), 1.6f, 1.2f, 0.25f));
        // The first one was there already, and it is pushed six times in a row.
        for (int i = 2; i <= 4; i++) batch.Short($"Crate pushed {i}", 0.48f, () => InRoom(ThingSound.Pushed(R(1.45f, 1.9f), R(94f, 118f), 0f), 2.6f, 1.6f, 0.3f));

        batch.Short("Bolt slides 1", 0.45f, () => InRoom(BoltSlides(1f), 2.6f, 2.2f, 0.35f));
        batch.Short("Bolt slides 2", 0.45f, () => InRoom(BoltSlides(0.82f), 2.6f, 2.2f, 0.35f));
        batch.Short("Gate bangs open", 0.6f, () => InRoom(GateBangs(), 4.5f, 1.8f, 0.2f));
        batch.Short("Van door 1", 0.46f, () => InRoom(VanDoor(1f), 1.8f, 0.5f, 0.1f));
        batch.Short("Van door 2", 0.46f, () => InRoom(VanDoor(0.92f), 1.8f, 0.5f, 0.1f));
        batch.Short("Van starts", 0.42f, () => InRoom(VanStarts(), 4.5f, 0.5f, 0.08f));
        batch.Four("Paper rustles", 0.16f, () => InRoom(PaperRustles(), 1.4f, 0.3f, 0.06f));
        batch.Four("Somebody chews", 0.13f, () => InRoom(Chews(), 2.2f, 0.3f, 0.06f));
        return batch.Report;
    }

    // ---- Air ----

    // Tiles, a chimney that pulls, copper that hangs too close together, and a tap.
    static Track Kitchen()
    {
        Track loop = Blow(KitchenLoop, ear =>
        {
            Filter chest = new Filter(), flue = new Filter(), coals = new Filter();
            float seed = 5.3f + ear * 0.7f;
            return (at, noise) =>
            {
                float gust = Drift(at / KitchenLoop, seed);
                chest.Pass(noise, 120f + 70f * gust, 0.8f);
                flue.Pass(noise, 208f + 60f * gust, 12f);
                coals.Pass(noise, 520f, 0.6f);
                return chest.Low * (0.3f + 0.3f * gust) + flue.Band * 0.06f * gust * gust + coals.Band * 0.018f;
            };
        });
        Happen(loop, 1.6f, 0.4f, 0.4f, things =>
        {
            for (float at = 1.1f; at < KitchenLoop; at += 4.3f * R(0.9f, 1.1f)) things.Add(at, Drop(R(820f, 900f)), 0.13f, -0.7f);
            foreach ((float at, float side) in new[] { (7.4f, 0.6f), (21.8f, 0.2f), (22.3f, 0.35f), (39.2f, 0.7f) })
            {
                float[] pan = Empty(1.4f);
                Iron(pan, 0f, R(720f, 1050f), 7f, 0.5f);
                things.Add(at, pan, 0.05f, side);
            }
            things.Add(30.6f, Settle(230f), 0.14f, 0.5f);
        });
        return loop;
    }

    // Between night and morning: wind over an open yard, dry leaves, a crow that is awake, and later the first small birds.
    static Track Yard()
    {
        Track loop = Blow(YardLoop, ear =>
        {
            Filter low = new Filter(), whistle = new Filter(), leaves = new Filter();
            float seed = 6.4f + ear * 0.6f, crackle = 0f;
            return (at, noise) =>
            {
                float gust = Drift(at / YardLoop, seed);
                low.Pass(noise, 150f + gust * 260f, 0.9f);
                whistle.Pass(noise, 420f + gust * 260f, 12f);
                if (R(0f, 1f) < 0.0016f * gust * gust) crackle = R(0.3f, 1f);
                crackle *= 0.994f;
                leaves.Pass(noise * (0.1f + crackle), 3600f, 0.9f);
                return low.Low * (0.15f + 0.4f * gust) + whistle.Band * 0.03f * gust * gust + leaves.Band * 0.1f * gust * gust;
            };
        });
        Happen(loop, 2.6f, 0.5f, 0.35f, things =>
        {
            foreach ((float at, float side) in new[] { (9.2f, -0.7f), (9.75f, -0.65f), (33.5f, 0.6f) }) things.Add(at, Instruments.Caw(), 0.05f, side);
            foreach ((float at, float side) in new[] { (17.4f, 0.8f), (24.9f, 0.75f), (27.1f, -0.4f), (41.3f, 0.8f), (44f, -0.45f) }) things.Add(at, Bird(), 0.035f, side);
        });
        return loop;
    }

    static float[] Bird()
    {
        float[] sound = Empty(1.2f);
        float tone = R(2500f, 3300f), at = 0f;
        for (int k = 0; k < 4; k++, at += R(0.13f, 0.2f)) Glide(sound, at, tone * R(1f, 1.15f), tone * R(0.8f, 0.95f), 0.09f, 26f, 1f);
        return sound;
    }

    // What is left of the wind behind thin tin.
    static Track InVan() => Blow(VanLoop, ear =>
    {
        Filter chest = new Filter(), gap = new Filter();
        float seed = 7.7f + ear * 0.4f;
        return (at, noise) =>
        {
            float gust = Drift(at / VanLoop, seed);
            chest.Pass(noise, 180f + 90f * gust, 0.8f);
            gap.Pass(noise, 690f + 120f * gust, 9f);
            return chest.Low * (0.3f + 0.25f * gust) + gap.Band * 0.03f * gust * gust;
        };
    });

    // ---- The van ----

    // The engine of the opening, on its own: four uneven bangs. How fast it runs is up to the pitch.
    static Track Engine() => Blow(EngineLoop, ear =>
    {
        Filter pipe = new Filter(), box = new Filter();
        float[] bangs = { 1f, 0.72f, 0.94f, 0.63f };
        return (at, noise) =>
        {
            float turn = at / EngineLoop * Bangs + 0.35f * Mathf.Sin(at / EngineLoop * Circle * 3f), t = turn - Mathf.Floor(turn);
            float bang = bangs[((int)Mathf.Floor(turn) % 4 + 4) % 4] * (Mathf.Exp(-t * 5f) * Mathf.Sin(t * Circle * 2.5f) + noise * Mathf.Exp(-t * 9f) * 0.3f);
            pipe.Pass(bang, 330f, 0.8f);
            box.Pass(bang, 118f, 3f);
            return pipe.Low * 0.2f + box.Band * 0.1f;
        };
    });

    // Tyres on a road that nobody repaired, and what lies loose in the back.
    static Track Rolls()
    {
        Track loop = Blow(RollLoop, ear =>
        {
            Filter tyre = new Filter(), stone = new Filter();
            float stones = 0f;
            return (at, noise) =>
            {
                tyre.Pass(noise, 340f + 60f * Drift(at / RollLoop, 2f + ear), 0.8f);
                stones = R(0f, 1f) < 0.0007f ? R(0.2f, 1f) : stones * 0.985f;
                stone.Pass(noise * stones, 1900f, 1.6f);
                return tyre.Band * 0.12f + stone.Band * 0.07f;
            };
        });
        Happen(loop, 0.4f, 0.8f, 0.1f, things =>
        {
            for (float at = 0.6f; at < RollLoop; at += R(1.1f, 2.7f))
            {
                float[] bump = Empty(0.6f);
                Thud(bump, 0f, R(70f, 90f), 24f, 0.6f);
                for (int k = 0; k < 3; k++) Iron(bump, 0.03f + k * R(0.04f, 0.07f), R(900f, 1500f), 40f, 0.12f);
                things.Add(at, bump, 0.14f, R(-0.6f, 0.6f));
            }
        });
        return loop;
    }

    // The handle, the slide, and it shuts on the second try, as always.
    public static float[] VanDoor(float pitch)
    {
        float[] sound = Empty(1.5f);
        Iron(sound, 0f, 560f * pitch, 36f, 0.2f);
        Hiss(sound, 0.08f, 0.42f, t => (420f * pitch + 200f * t, 1.2f, 0.35f * Hump(t)));
        Thud(sound, 0.5f, 96f * pitch, 20f, 0.9f);
        Iron(sound, 0.505f, 330f * pitch, 22f, 0.35f);
        Iron(sound, 0.56f, 980f * pitch, 45f, 0.12f);
        return sound;
    }

    // It does not want to, it does not want to, and then it does.
    static float[] VanStarts()
    {
        float[] sound = Empty(4.4f);
        Iron(sound, 0f, 1500f, 60f, 0.12f);
        Filter pipe = new Filter(), box = new Filter();
        float turn = 0f;
        int count = 0;
        const float catches = 1.55f;
        for (int i = (int)(0.12f * Rate); i < sound.Length; i++)
        {
            float at = i / (float)Rate, after = at - catches;
            bool isCranking = after < 0f;
            float pace = isCranking ? 8.5f + 1.5f * Mathf.Sin(at * 9f) : Mathf.Lerp(46f, 29f, Mathf.Clamp01(after / 0.9f));
            turn += pace / Rate;
            if (turn >= 1f) (turn, count) = (turn - 1f, count + 1);
            float bang = (count % 2 == 0 ? 1f : 0.7f) * (Mathf.Exp(-turn * 5f) * Mathf.Sin(turn * Circle * 2.5f) + R(-1f, 1f) * Mathf.Exp(-turn * 9f) * 0.35f);
            pipe.Pass(bang, isCranking ? 520f : 380f, 0.8f);
            box.Pass(bang, 118f, 3f);
            sound[i] += (pipe.Low * 0.5f + box.Band * 0.25f) * (isCranking ? 0.5f : Mathf.Lerp(1.2f, 0.7f, Mathf.Clamp01(after / 1.2f)));
        }
        return sound;
    }

    // ---- The back seat ----

    // Grease-proof paper, held by somebody who tries to be quiet.
    static float[] PaperRustles()
    {
        float[] sound = Empty(1.1f);
        float fold = 0f, length = R(0.55f, 0.95f);
        Hiss(sound, 0f, length, t =>
        {
            if (R(0f, 1f) < 0.0035f * Hump(t)) fold = R(0.3f, 1f);
            fold *= 0.9925f;
            return (1900f + 700f * t, 0.8f, 0.5f * (0.1f + fold) * Mathf.Pow(Hump(t), 0.7f));
        });
        return sound;
    }

    // Very politely, with the mouth shut.
    static float[] Chews()
    {
        float[] sound = Empty(2f);
        int bites = (int)R(3f, 4.99f);
        for (int k = 0; k < bites; k++)
        {
            float at = k * R(0.4f, 0.46f);
            Hiss(sound, at, 0.16f, t => (380f + 160f * t, 1.6f, 0.4f * Hump(t)));
            for (int c = 0; c < 4; c++) Burst(sound, at + R(0f, 0.09f), R(600f, 1100f), 3f, 170f, R(0.2f, 0.5f) * (k == 0 ? 1.3f : 0.7f));
        }
        return sound;
    }

    // ---- The comfort room ----

    // A long screw that comes down thread by thread, and the pawl that keeps it there.
    static Track PressTurns()
    {
        var loop = new Track(PressLoop);
        Happen(loop, 2.2f, 0.8f, 0.3f, things =>
        {
            for (int n = 0; n < 4; n++)
            {
                float[] turn = Empty(1.5f);
                Rub(turn, 0f, 1.15f, Hinge, t => (24f + 22f * Hump(t), 0.35f + 0.65f * Hump(t)), 0.42f, 0.4f);
                Rub(turn, 0.1f, 1f, Plank, t => (15f + 10f * t, Hump(t)), 0.55f, 0.3f);
                Iron(turn, 0.6f, 410f, 28f, 0.25f);
                Iron(turn, 1.17f, 430f, 28f, 0.35f);
                Thud(turn, 1.17f, 84f, 22f, 0.3f);
                things.Add(n * PressLoop / 4f, turn, 0.5f);
            }
        });
        return loop;
    }

    // All its points in the floor at the same time.
    static float[] PressLands()
    {
        float[] sound = Empty(2.4f);
        Thud(sound, 0f, 55f, 9f, 1f);
        Iron(sound, 0.004f, 196f, 6f, 0.4f);
        for (int k = 0; k < 9; k++) Iron(sound, 0.012f + k * 0.011f, R(900f, 1700f), 36f, 0.12f);
        Thud(sound, 0.31f, 68f, 18f, 0.25f);
        Rub(sound, 0.4f, 0.8f, Plank, t => (22f - 12f * t, 1f - t), 0.5f, 0.12f);
        return sound;
    }

    static float[] LeverPulled()
    {
        float[] sound = Empty(1.3f);
        float pitch = R(0.93f, 1.07f);
        Rub(sound, 0f, 0.26f, Hinge, t => (40f + 60f * t, 0.4f + 0.6f * t), 0.7f * pitch, 0.35f);
        Iron(sound, 0.27f, 340f * pitch, 14f, 0.8f);
        Thud(sound, 0.27f, 92f * pitch, 17f, 0.9f);
        // Something in the wall answers.
        Iron(sound, R(0.38f, 0.44f), 610f * pitch, 30f, 0.2f);
        return sound;
    }

    static float[] LeverFallsBack()
    {
        float[] sound = Empty(1.4f);
        float pitch = R(0.93f, 1.07f), at = 0f;
        for (int k = 0; k < 6; k++, at += Mathf.Lerp(0.11f, 0.05f, k / 5f)) Iron(sound, at, 720f * pitch * R(0.96f, 1.04f), 40f, 0.25f);
        Iron(sound, at + 0.03f, 300f * pitch, 16f, 0.7f);
        Thud(sound, at + 0.03f, 104f * pitch, 22f, 0.5f);
        return sound;
    }

    // A stone that gives way under somebody heavy.
    static float[] SlabSinks()
    {
        float[] sound = Empty(1.2f);
        Drag(sound, 0f, 0.34f, 120f, 0.12f, t => 0.4f + 0.6f * t, 0.6f);
        Thud(sound, 0.33f, R(67f, 75f), 17f, 1f);
        Iron(sound, 0.36f, 480f, 30f, 0.18f);
        return sound;
    }

    // As long as the lid takes: nine tenths of a second.
    static float[] LidShuts()
    {
        const float shut = 0.88f;
        float[] sound = Empty(3.4f);
        Rub(sound, 0f, shut - 0.03f, Hinge, t => (15f + 55f * t * t, 0.35f + 0.65f * t), 0.5f, 0.35f);
        Thud(sound, shut, 47f, 7f, 1f);
        Iron(sound, shut, 176f, 3.6f, 0.8f);
        Iron(sound, shut + 0.01f, 263f, 5f, 0.5f);
        for (int k = 0; k < 10; k++) Iron(sound, shut + 0.04f + k * 0.015f + R(0f, 0.01f), R(1000f, 1900f), 42f, 0.12f);
        return sound;
    }

    // Of a wooden chest: the lid, and what shakes in it.
    static float[] LidFallsShut()
    {
        float[] sound = Empty(1.2f);
        TurnSound.Lay(sound, 0f, TurnSound.Read("Door closes 2"), 0.125f, 1f, _ => 0.85f, _ => 1f);
        Thud(sound, 0.01f, 82f, 14f, 0.6f);
        for (int k = 0; k < 5; k++) Thud(sound, 0.07f + k * 0.05f, R(180f, 320f), 34f, 0.12f * Mathf.Pow(0.7f, k));
        return sound;
    }

    static float[] LidOpens()
    {
        float[] sound = Empty(1.8f);
        Iron(sound, 0f, 420f, 22f, 0.5f);
        Thud(sound, 0f, 90f, 24f, 0.4f);
        Rub(sound, 0.1f, 0.85f, Hinge, t => (42f - 22f * t, Mathf.Pow(Hump(t), 0.6f)), 0.52f, 0.42f);
        Iron(sound, 1.02f, 230f, 12f, 0.3f);
        return sound;
    }

    // ---- The kitchen ----

    // A bar, thick rubber that lets go, and the cold that falls out.
    static float[] ColdDoorOpens()
    {
        float[] sound = Empty(2.2f);
        Iron(sound, 0f, 390f, 22f, 0.6f);
        Thud(sound, 0.01f, 112f, 26f, 0.5f);
        TortureSound.Sticky(sound, 0.16f, 0.3f, 0.6f, 0.5f);
        Rub(sound, 0.3f, 0.75f, Hinge, t => (20f + 18f * Hump(t), Hump(t)), 0.6f, 0.3f);
        Hiss(sound, 0.35f, 1.6f, t => (520f - 160f * t, 0.9f, 0.16f * Mathf.Pow(Hump(Mathf.Sqrt(t)), 1.3f)));
        return sound;
    }

    static float[] ColdDoorShuts()
    {
        float[] sound = Empty(1.6f);
        Thud(sound, 0f, R(60f, 66f), 13f, 1f);
        Burst(sound, 0f, 260f, 0.8f, 26f, 0.7f);
        Iron(sound, 0.09f, 360f, 20f, 0.45f);
        Iron(sound, 0.15f, 540f, 34f, 0.15f);
        return sound;
    }

    // The irons slide off, and two feet find the floor again.
    static float[] LetLoose()
    {
        float[] sound = Empty(1.5f);
        for (int k = 0; k < 5; k++) Iron(sound, k * R(0.035f, 0.06f), R(850f, 1350f), 30f, R(0.15f, 0.35f));
        Hiss(sound, 0.12f, 0.3f, t => (700f, 0.8f, 0.2f * Hump(t)));
        float lands = R(0.38f, 0.44f);
        Thud(sound, lands, R(84f, 98f), 22f, 0.9f);
        Thud(sound, lands + R(0.07f, 0.12f), R(98f, 112f), 26f, 0.6f);
        Iron(sound, lands + 0.25f, 640f, 18f, 0.18f);
        return sound;
    }

    // He takes his time. Every step is a little less behind the wall than the one before.
    static float[] StepsComeDown()
    {
        const int steps = 8;
        float[] sound = Empty(5.6f);
        Filter wall = new Filter();
        for (int k = 0; k < steps; k++)
        {
            float at = 0.05f + k * 0.63f + R(0f, 0.03f), near = k / (steps - 1f);
            float[] step = HostStep();
            for (int i = 0; i < step.Length && (int)(at * Rate) + i < sound.Length; i++)
            {
                wall.Pass(step[i], Mathf.Lerp(260f, 1700f, near * near), 0.7f);
                sound[(int)(at * Rate) + i] += wall.Low * Mathf.Lerp(0.35f, 1f, near);
            }
            Thud(sound, at, 82f, 24f, 0.3f * Mathf.Lerp(0.4f, 1f, near));
        }
        return sound;
    }

    // Good shoes, a thin heel first, and leather that is a hundred years old.
    static float[] HostStep()
    {
        float[] sound = Empty(0.5f);
        float pitch = R(0.94f, 1.06f), sole = R(0.075f, 0.095f);
        Ring(sound, 0f, 205f * pitch, 40f, 0.6f);
        Burst(sound, 0f, 1150f * pitch, 1.2f, 150f, 0.7f);
        Ring(sound, sole, 150f * pitch, 48f, 0.35f);
        Burst(sound, sole, 620f * pitch, 0.9f, 90f, 0.35f);
        Rub(sound, sole + 0.02f, 0.11f, Plank, t => (90f + 60f * t, Hump(t)), 1.9f * pitch, 0.05f);
        return sound;
    }

    // Four strokes on the board with the menu.
    static float[] Chalk()
    {
        float[] sound = Empty(1.1f);
        float at = 0f;
        for (int k = 0; k < 4; k++)
        {
            float length = R(0.09f, 0.2f), tone = R(1500f, 2100f);
            Burst(sound, at, 900f, 2f, 160f, 0.5f);
            Hiss(sound, at, length, t => (tone + 300f * t, 1.8f, 0.3f * Mathf.Pow(Hump(t), 0.5f)));
            at += length + R(0.06f, 0.12f);
        }
        return sound;
    }

    // ---- The cellar ----

    static float[] BookShuts()
    {
        float[] sound = Empty(1f);
        Hiss(sound, 0f, 0.5f, t => (1300f + 500f * t, 0.9f, 0.14f * t));
        Thud(sound, 0.5f, 118f, 26f, 0.8f);
        Burst(sound, 0.5f, 520f, 0.8f, 40f, 0.7f);
        Hiss(sound, 0.52f, 0.35f, t => (380f, 0.8f, 0.14f * (1f - t)));
        return sound;
    }

    // Nobody holds it.
    static float[] PenScratches()
    {
        float[] sound = Empty(1.3f);
        float at = 0f;
        while (at < 1.05f)
        {
            float length = R(0.05f, 0.16f), tone = R(1900f, 2700f);
            Hiss(sound, at, length, t => (tone * (1f + 0.15f * Mathf.Sin(t * 9f)), 2.2f, 0.3f * Hump(t)));
            at += length + R(0.02f, 0.07f);
        }
        return sound;
    }

    // ---- The way out ----

    static float[] BoltSlides(float pitch)
    {
        float[] sound = Empty(1.7f);
        Iron(sound, 0f, 520f * pitch, 30f, 0.25f);
        Rub(sound, 0.05f, 0.4f, Hinge, t => (30f + 50f * t, 0.5f + 0.5f * t), 0.8f * pitch, 0.35f);
        Iron(sound, 0.46f, 300f * pitch, 11f, 0.9f);
        Thud(sound, 0.46f, 108f * pitch, 22f, 0.7f);
        return sound;
    }

    // Six teeth, and under every tooth a link of the chain comes up.
    static Track GateWheel()
    {
        var loop = new Track(WheelLoop);
        Happen(loop, 1.6f, 0.8f, 0.2f, things =>
        {
            for (int n = 0; n < 6; n++)
            {
                float[] tooth = Empty(0.8f);
                Rub(tooth, 0f, 0.42f, Hinge, t => (18f + 26f * t, 0.3f + 0.7f * t), 0.6f, 0.2f);
                Iron(tooth, 0.42f, 380f, 24f, 0.6f);
                Thud(tooth, 0.42f, 104f, 26f, 0.45f);
                Iron(tooth, R(0.15f, 0.3f), R(900f, 1200f), 30f, 0.18f);
                things.Add(n * WheelLoop / 6f, tooth, 0.5f, n % 2 == 0 ? -0.1f : 0.1f);
            }
        });
        return loop;
    }

    // It runs back, and takes everything with it that was gained.
    static Track GateChain()
    {
        var loop = new Track(ChainLoop);
        Happen(loop, 1.6f, 0.8f, 0.2f, things =>
        {
            for (float at = 0f; at < ChainLoop - 0.05f; at += R(0.055f, 0.1f))
            {
                float[] link = Empty(0.4f);
                Iron(link, 0f, R(620f, 980f), R(24f, 34f), R(0.3f, 0.6f));
                things.Add(at, link, 0.4f, R(-0.2f, 0.2f));
            }
        });
        return loop;
    }

    // The hinges, and a foot of iron over the stones.
    static Track GateGroans()
    {
        var loop = new Track(GroanLoop);
        Happen(loop, 1.8f, 0.8f, 0.2f, things =>
        {
            for (int n = 0; n < 3; n++)
            {
                float[] groan = Empty(2.8f);
                float pitch = R(0.94f, 1.06f);
                Rub(groan, 0f, 2.5f, Gate, t => (14f + 16f * Hump(t), 0.3f + 0.7f * Hump(t)), pitch, 0.5f);
                Drag(groan, 0f, 2.6f, 96f, 0.07f, t => Mathf.Pow(Hump(t), 0.6f), 0.4f);
                things.Add(n * GroanLoop / 3f, groan, 0.5f, n % 2 == 0 ? -0.25f : 0.25f);
            }
        });
        return loop;
    }

    // Two leaves against two walls, not at the same moment. It has not been this far open for a hundred years.
    static float[] GateBangs()
    {
        float[] sound = Empty(3.4f);
        foreach ((float at, float size, float pitch) in new[] { (0f, 1f, 1f), (0.19f, 0.7f, 0.93f) })
        {
            Thud(sound, at, 58f * pitch, 9f, size);
            Iron(sound, at + 0.004f, 214f * pitch, 4.5f, 0.6f * size);
            Iron(sound, at + 0.06f, 640f * pitch, 16f, 0.2f * size);
        }
        return sound;
    }
}
