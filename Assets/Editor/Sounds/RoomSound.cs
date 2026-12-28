using System;
using UnityEngine;
using static SoundKit;

// The castle itself, calculated: the menu, the air of every room, the castle that moves, what goes on far away, doors and the chain.
public static class RoomSound
{
    const float Loop = 48f, ChairLoop = 60f, ClockLoop = PendulumSwing * 7f;

    // Moments in seconds, for whoever moves the picture along.
    public const float DoorShutsAt = 0.62f, DoorChainStops = 0.36f, ChainTiedTight = 2.7f, ChainTiedCheck = 3.5f, CastleLands = 6.5f;
    // There and back, the same as ClockRoom.Period: lowest at 0, 3.45, 6.9 ... seconds of "Room clock". The walls of the cellar are widest at 6, 18, 30 ... seconds of "Room cellar".
    public const float PendulumSwing = 6.9f, CellarBreath = 12f;

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Menu hover", 0.1f, () => InRoom(MenuHover(), 0.3f, 0.5f, 0.1f));
        batch.Short("Menu click", 0.28f, () => InRoom(MenuClick(), 0.9f, 1.2f, 0.2f));

        batch.Air("Room bedroom", 0.014f, Bedroom);
        batch.Air("Corridor draught", 0.018f, Corridor);
        batch.Air("Room dining hall", 0.016f, DiningHall);
        batch.Air("Room library", 0.013f, Library);
        batch.Air("Room bath house", 0.0145f, BathHouse);
        batch.Air("Room chairs", 0.008f, Chairs);
        batch.Air("Room clock", 0.04f, ClockRoom);
        batch.Air("Room gallery", 0.018f, Gallery);
        batch.Air("Room cellar", 0.034f, Cellar);
        batch.Air("Room torture", 0.026f, TortureRoom);

        batch.Short("Castle moves", 0.68f, CastleMoves);
        batch.Short("Dust trickle", 0.14f, () => InRoom(Dust(3.5f), 4.5f, 1.4f, 0.3f));

        batch.Short("Far door", 0.24f, () => Far(FarDoor(), 6f));
        batch.Short("Far steps", 0.2f, () => Far(FarSteps(), 6.5f));
        batch.Short("Far laugh", 0.13f, () => Far(FarLaugh(), 6f));
        batch.Short("Far dragging", 0.2f, () => Far(FarDragging(), 7.5f));
        batch.Short("Far pipes", 0.16f, () => Far(FarPipes(), 6f));

        batch.Short("Door opens", 0.5f, () => InRoom(DoorOpens(), 4f, 3f, 0.35f));
        batch.Short("Door shuts", 0.66f, () => InRoom(DoorShuts(), 4.5f, 4f, 0.45f));
        batch.Short("Door falls shut", 0.66f, () => InRoom(DoorFallsShut(), 3.9f, 3.4f, 0.4f));
        batch.Short("Door flies open", 0.5f, () => InRoom(DoorFliesOpen(), 3.5f, 3.2f, 0.4f));
        batch.Short("Door handle", 0.35f, () => InRoom(DoorHandle(), 1.6f, 1.5f, 0.3f));
        batch.Short("Door chain", 0.5f, () => InRoom(DoorChain(), 2.4f, 1.8f, 0.3f));
        batch.Short("Door lock", 0.45f, () => InRoom(DoorLock(), 2.4f, 2f, 0.35f));
        batch.Short("Door banging 1", 0.6f, () => InRoom(Fists(0f, 0.24f, 0.47f, 1.12f, 1.33f), 3.6f, 2.6f, 0.4f));
        batch.Short("Door banging 2", 0.5f, () => InRoom(Fists(0f, 0.31f), 2.6f, 2.6f, 0.4f));

        batch.Short("Chain tied", 0.45f, () => InRoom(ChainTied(), 5f, 1.3f, 0.2f));
        batch.Four("Chain clink", 0.22f, () => InRoom(ChainSlack(), 1.3f, 1.1f, 0.2f));
        batch.Four("Chain tightens", 0.28f, () => InRoom(ChainTightens(), 1.6f, 1.3f, 0.25f));
        return batch.Report;
    }

    // ---- The menu ----

    // The smallest tick of a clock.
    static float[] MenuHover()
    {
        float[] sound = Empty(0.15f);
        Ring(sound, 0f, 905f, 80f, 0.4f);
        Ring(sound, 0f, 438f, 60f, 0.4f);
        Burst(sound, 0f, 2100f, 2f, 320f, 0.4f);
        return sound;
    }

    // A key that turns one notch.
    static float[] MenuClick()
    {
        float[] sound = Empty(0.5f);
        Iron(sound, 0f, 1250f, 70f, 0.25f);
        Iron(sound, 0.055f, 640f, 28f, 0.5f);
        Thud(sound, 0.055f, 128f, 26f, 0.6f);
        return sound;
    }

    // ---- The air of the rooms ----

    // Thick curtains and carpets: small dull air, and a bed that is not quite still.
    static Track Bedroom()
    {
        Track loop = Blow(Loop, ear =>
        {
            Filter chest = new Filter(), window = new Filter();
            float seed = 2.1f + ear * 0.7f;
            return (at, noise) =>
            {
                float gust = Drift(at / Loop, seed);
                chest.Pass(noise, 110f + 60f * gust, 0.8f);
                window.Pass(noise, 340f + 110f * gust, 14f);
                return chest.Low * (0.3f + 0.4f * gust) + window.Band * 0.035f * gust * gust * gust;
            };
        });
        Happen(loop, 1.2f, 0.5f, 0.25f, things =>
        {
            things.Add(8.4f, Settle(190f), 0.3f, 0.6f);
            float[] bed = Empty(1f);
            Rub(bed, 0f, 0.8f, Plank, t => (Mathf.Lerp(26f, 15f, t), Hump(t)), 0.7f, 1f);
            things.Add(21.9f, bed, 0.07f, -0.35f);
            things.Add(37.3f, Settle(260f), 0.16f, -0.7f);
        });
        return loop;
    }

    // Long and narrow: the wind plays it like a flute, but never a clean note.
    static Track Corridor()
    {
        Track loop = Blow(Loop, ear =>
        {
            Filter chest = new Filter(), flute = new Filter(), over = new Filter();
            float seed = 8.1f + ear * 0.5f;
            return (at, noise) =>
            {
                float gust = Drift(at / Loop, seed);
                chest.Pass(noise, 130f + 190f * gust, 0.9f);
                flute.Pass(noise, 285f + 120f * gust, 15f);
                over.Pass(noise, 610f + 230f * gust, 18f);
                return chest.Low * (0.2f + 0.45f * gust) + (flute.Band * 0.05f + over.Band * 0.016f) * gust * gust;
            };
        });
        // A door a long way off moves in its lock.
        Happen(loop, 2.6f, 0.15f, 0.5f, things =>
        {
            foreach ((float at, float size) in new[] { (18.3f, 1f), (18.52f, 0.5f), (43.6f, 0.7f) })
            {
                float[] knock = Empty(0.6f);
                Thud(knock, 0f, 96f, 24f, 0.6f * size);
                things.Add(at, knock, 0.3f, 0.5f);
            }
        });
        return loop;
    }

    // Fires in iron baskets along both walls, and above them a hall so high that the wind has room.
    // Comes by, turns and is gone: the wings are a saw that never holds its tone.
    static float[] Fly(float length)
    {
        float[] sound = Empty(length);
        float turn = 0f, tone = R(165f, 215f), seed = R(0f, 9f);
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)sound.Length, at = i / (float)Rate;
            turn += tone * (1f + 0.07f * Mathf.Sin(at * 5.3f + seed) + 0.03f * Mathf.Sin(at * 23f)) / Rate;
            float saw = 2f * (turn - Mathf.Floor(turn)) - 1f, near = Mathf.Sin(t * Mathf.PI);
            sound[i] = saw * near * near * (0.7f + 0.3f * Mathf.Sin(at * 9f + seed));
        }
        return sound;
    }

    static Track DiningHall()
    {
        Track loop = Blow(Loop, ear =>
        {
            Filter fire = new Filter(), flame = new Filter(), hollow = new Filter(), high = new Filter();
            float seed = 1f + ear * 0.8f, lick = 0f, wanted = 0.5f;
            return (at, noise) =>
            {
                if (R(0f, 1f) < 9f / Rate) wanted = R(0.2f, 1f);
                lick += (wanted - lick) * 0.0004f;
                float gust = Drift(at / Loop, seed);
                fire.Pass(noise, 120f + 90f * lick, 0.8f);
                flame.Pass(noise, 480f, 0.7f);
                hollow.Pass(noise, 118f + 46f * gust, 9f);
                high.Pass(noise, 262f + 95f * gust, 13f);
                return fire.Low * (0.25f + 0.5f * lick) + flame.Band * 0.05f * lick * lick + (hollow.Band * 0.13f + high.Band * 0.045f) * gust * gust;
            };
        });
        Happen(loop, 5f, 0.5f, 0.22f, things =>
        {
            for (float at = 0f; at < Loop; at += R(0.01f, 0.6f) * R(0.05f, 1f))
            {
                float[] pop = Empty(0.09f);
                Burst(pop, 0f, R(700f, 3200f), R(1.5f, 5f), R(130f, 420f), 1f);
                things.Add(at, pop, Mathf.Pow(R(0f, 1f), 3f) * 0.55f + 0.03f, R(-0.9f, 0.9f));
            }
            // A log falls.
            foreach ((float at, float side) in new[] { (11.7f, -0.7f), (36.2f, 0.6f) })
            {
                float[] log = Empty(0.8f);
                Thud(log, 0f, 88f, 22f, 0.5f);
                for (int k = 0; k < 9; k++) Burst(log, R(0.02f, 0.5f), R(1200f, 3000f), 3f, 200f, R(0.1f, 0.5f));
                things.Add(at, log, 0.4f, side);
            }
            // Flies over the food, and the ship above the table that settles.
            for (float at = R(1f, 3f); at < Loop - 4f; at += R(3f, 7f)) things.Add(at, Fly(R(1.2f, 3.2f)), R(0.04f, 0.09f), R(-0.9f, 0.9f));
            foreach ((float at, float side) in new[] { (6.3f, 0.5f), (22.9f, -0.4f), (41.1f, 0.1f) }) things.Add(at, Instruments.Creak(1.6f), 0.22f, side);
        });
        return loop;
    }

    // Dry air, paper that moves by itself, and shelves that carry too much.
    static Track Library()
    {
        Track loop = Blow(Loop, ear =>
        {
            Filter chest = new Filter(), dry = new Filter();
            float seed = 3.3f + ear * 0.9f;
            return (at, noise) =>
            {
                float gust = Drift(at / Loop, seed);
                chest.Pass(noise, 170f + 80f * gust, 0.7f);
                dry.Pass(noise, 900f, 0.6f);
                return chest.Low * (0.35f + 0.25f * gust) + dry.Band * 0.018f;
            };
        });
        Happen(loop, 1.7f, 0.6f, 0.25f, things =>
        {
            foreach ((float at, float loud, float side) in new[] { (4.6f, 0.5f, -0.6f), (15.2f, 0.3f, 0.8f), (16.1f, 0.42f, 0.75f), (28.8f, 0.6f, 0.2f), (41.5f, 0.35f, -0.8f) }) things.Add(at, Paper(R(0.35f, 0.7f)), loud, side);
            foreach ((float at, float tone, float loud, float side) in new[] { (9.7f, 210f, 0.3f, 0.5f), (22.4f, 310f, 0.18f, -0.4f), (34.9f, 170f, 0.35f, -0.7f), (45.1f, 270f, 0.14f, 0.7f) }) things.Add(at, Settle(tone), loud, side);
        });
        return loop;
    }

    // One page: many small folds, and the air under it.
    static float[] Paper(float length)
    {
        float[] sound = Empty(length);
        float fold = 0f;
        float Folds(float t)
        {
            if (R(0f, 1f) < 0.006f * Hump(t)) fold = R(0.3f, 1f);
            fold *= 0.99f;
            return (0.2f + fold) * Mathf.Pow(Hump(t), 1.4f);
        }
        Hiss(sound, 0f, length, t => (1500f + 900f * t, 0.9f, 0.35f * Folds(t)));
        Hiss(sound, 0f, length, t => (5200f, 0.8f, 0.2f * Folds(t)));
        return sound;
    }

    // Every drop is heard for seconds, and somewhere in the wall hot water looks for its way.
    static Track BathHouse()
    {
        Track loop = Blow(Loop, ear =>
        {
            Filter chest = new Filter(), steam = new Filter(), pipe = new Filter();
            float seed = 4.2f + ear * 0.6f;
            return (at, noise) =>
            {
                float gust = Drift(at / Loop, seed);
                chest.Pass(noise, 150f, 0.8f);
                steam.Pass(noise, 3400f, 0.7f);
                pipe.Pass(noise, 186f, 26f);
                // Whole turns in one loop.
                float hum = Mathf.Sin(Circle * (at * 62f % 1f)) * 0.02f + Mathf.Sin(Circle * (at * 124.25f % 1f)) * 0.008f;
                return chest.Low * 0.2f + steam.Band * 0.008f * gust * gust + pipe.Band * 0.012f * gust + hum;
            };
        });
        Happen(loop, 5.5f, 0.35f, 0.5f, things =>
        {
            // Two taps that nearly keep time, and drops from the ceiling.
            foreach ((float first, float every, float tone, float side) in new[] { (0.8f, 3.4f, 980f, -0.6f), (2.3f, 5.1f, 760f, 0.7f), (1.6f, 7.7f, 1320f, 0.1f) })
                for (float at = first; at < Loop; at += every * R(0.9f, 1.1f)) things.Add(at, Drop(tone * R(0.93f, 1.08f)), R(0.35f, 0.7f), side);
            foreach ((float at, float side) in new[] { (12.9f, 0.8f), (31.4f, -0.8f) }) things.Add(at, Pipes(), 0.15f, side);
        });
        return loop;
    }

    static float[] Pipes()
    {
        float[] sound = Empty(2.2f);
        foreach ((float at, float size) in new[] { (0f, 1f), (0.31f, 0.6f), (0.55f, 0.75f), (1.02f, 0.3f), (1.61f, 0.45f) }) Iron(sound, at, R(228f, 240f), 14f, size);
        return sound;
    }

    // Almost nothing. A room full of chairs swallows its own air, and three times a minute one of them gets a weight.
    static Track Chairs()
    {
        Track loop = Blow(ChairLoop, ear =>
        {
            var chest = new Filter();
            float seed = 5.4f + ear * 0.5f;
            return (at, noise) =>
            {
                chest.Pass(noise, 95f, 0.7f);
                return chest.Low * (0.35f + 0.2f * Drift(at / ChairLoop, seed));
            };
        });
        Happen(loop, 1.4f, 0.5f, 0.3f, things =>
        {
            foreach ((float at, float length, float from, float to, float pitch, float loud, float side) in new[] { (13.6f, 0.7f, 30f, 17f, 1.15f, 0.07f, 0.7f), (38.2f, 1.1f, 14f, 26f, 0.95f, 0.05f, -0.5f), (53.1f, 0.35f, 40f, 24f, 1.3f, 0.045f, 0.15f) })
            {
                float[] chair = Empty(length + 0.2f);
                Rub(chair, 0f, length, Plank, t => (Mathf.Lerp(from, to, t), Hump(t)), pitch, 1f);
                things.Add(at, chair, loud, side);
            }
            things.Add(39.9f, Settle(330f), 0.12f, -0.5f);
        });
        return loop;
    }

    // Tonnes that pass by, there and back, and all wheels of the castle behind it.
    static Track ClockRoom()
    {
        Track loop = Blow(ClockLoop, ear =>
        {
            Filter mass = new Filter(), edge = new Filter(), chest = new Filter();
            float side = ear == 0 ? -1f : 1f;
            return (at, noise) =>
            {
                float swing = at / PendulumSwing * Circle, speed = Mathf.Abs(Mathf.Cos(swing)), here = 0.65f + 0.35f * side * Mathf.Sin(swing), rush = speed * speed * speed * here;
                mass.Pass(noise, 60f + 120f * speed, 1.6f);
                edge.Pass(noise, 220f + 260f * speed, 2.2f);
                chest.Pass(noise, 130f, 0.7f);
                return (mass.Band * 0.42f + edge.Band * 0.07f * speed) * rush + chest.Low * 0.13f;
            };
        });
        Happen(loop, 4.5f, 0.6f, 0.4f, things =>
        {
            for (int n = 0; n < 14; n++)
            {
                // At the end of every swing the anchor lets one tooth go.
                float side = n % 2 == 0 ? 0.5f : -0.5f, pitch = n % 2 == 0 ? 1f : 0.86f;
                float[] beat = Empty(1.6f);
                Thud(beat, 0f, 57f * pitch, 9f, 0.7f);
                Iron(beat, 0f, 214f * pitch, 7f, 0.4f);
                Iron(beat, 0.085f, 330f * pitch, 16f, 0.22f);
                things.Add((n + 0.5f) * PendulumSwing * 0.5f, beat, 0.7f, side);
            }
            for (int n = 0; n < 98; n++)
            {
                float[] cog = Empty(0.3f);
                Iron(cog, 0f, n % 2 == 0 ? 640f : 560f, 46f, 0.3f);
                Ring(cog, 0f, 128f, 30f, 0.25f);
                things.Add(n * PendulumSwing / 14f + 0.25f, cog, n % 7 == 0 ? 0.18f : 0.11f, -0.75f);
            }
            // One great wheel, dry on its axle.
            for (int n = 0; n < 4; n++)
            {
                float[] axle = Empty(2.4f);
                Rub(axle, 0f, 2.2f, Hinge, t => (11f + 8f * Hump(t), Hump(t)), 0.45f, 1f);
                things.Add(n * 12f + 7.3f, axle, 0.035f, 0.8f);
            }
        });
        return loop;
    }

    // In, a moment of nothing, out. Lengths differ, as with somebody who tries to be quiet; and it is only a draught.
    static readonly (float into, float still, float outward, float rest)[] Sighs = { (1.7f, 0.5f, 2.4f, 1.9f), (1.9f, 0.3f, 2.7f, 1.6f), (1.6f, 0.7f, 2.3f, 2.2f), (2f, 0.4f, 2.6f, 1.5f), (1.8f, 1.4f, 2.9f, 1.7f), (1.6f, 0.4f, 2.2f, 1.9f), (1.9f, 0.5f, 2.8f, 1.6f) };

    static Track Gallery()
    {
        float turn = 0f;
        foreach (var sigh in Sighs) turn += sigh.into + sigh.still + sigh.outward + sigh.rest;
        return Blow(turn, ear =>
        {
            Filter throat = new Filter(), mouth = new Filter(), chest = new Filter();
            float seed = 6.7f + ear * 0.4f, side = ear == 0 ? 1f : 0.62f;
            return (at, noise) =>
            {
                float t = at, into = 0f, outward = 0f;
                foreach (var sigh in Sighs)
                {
                    into += Mathf.Pow(Hump(t / sigh.into), 1.6f);
                    t -= sigh.into + sigh.still;
                    outward += Mathf.Pow(Hump(Mathf.Pow(Mathf.Max(0f, t / sigh.outward), 0.7f)), 1.6f);
                    t -= sigh.outward + sigh.rest;
                }
                float gust = Drift(at / turn, seed);
                throat.Pass(noise, 520f + 170f * into - 90f * outward, 3f);
                mouth.Pass(noise, 1350f + 420f * into - 200f * outward, 4f);
                chest.Pass(noise, 125f + 70f * gust, 0.8f);
                return (throat.Band * 0.05f + mouth.Band * 0.022f) * (into * 0.75f + outward) * side + chest.Low * (0.3f + 0.2f * gust);
            };
        });
    }

    // The walls go in and out in twelve seconds. You feel it before you hear it.
    static Track Cellar()
    {
        Track loop = Blow(Loop, ear =>
        {
            Filter chest = new Filter(), stone = new Filter();
            return (at, noise) =>
            {
                float wide = 0.5f - 0.5f * Mathf.Cos(at / CellarBreath * Circle), moving = Mathf.Abs(Mathf.Sin(at / CellarBreath * Circle));
                chest.Pass(noise, 70f + 150f * wide, 0.9f);
                stone.Pass(noise, 270f - 60f * wide, 5f);
                float deep = Mathf.Sin(Circle * (at * 41f % 1f)) + 0.7f * Mathf.Sin(Circle * (at * 41.25f % 1f + ear * 0.1f));
                return chest.Low * (0.16f + 0.5f * moving * moving) + stone.Band * 0.022f * moving * moving + deep * 0.012f * (0.4f + 0.6f * wide);
            };
        });
        Happen(loop, 3f, 0.4f, 0.4f, things =>
        {
            // Every time the walls turn, the mortar gives a little.
            for (int n = 0; n < 8; n++) things.Add(n * CellarBreath * 0.5f + R(0.1f, 0.5f), Settle(R(120f, 170f)), R(0.12f, 0.24f), R(-0.8f, 0.8f));
            foreach ((float at, float side) in new[] { (4.4f, 0.8f), (15.9f, 0.8f), (26.1f, 0.8f), (38.7f, 0.8f), (31.2f, -0.6f) }) things.Add(at, Drop(R(640f, 700f)), 0.16f, side);
        });
        return loop;
    }

    // Chains that still move from the last guest, a fire that is kept low, and a drain.
    static Track TortureRoom()
    {
        Track loop = Blow(Loop, ear =>
        {
            Filter chest = new Filter(), coals = new Filter(), drain = new Filter();
            float seed = 9.6f + ear * 0.7f;
            return (at, noise) =>
            {
                float gust = Drift(at / Loop, seed);
                chest.Pass(noise, 90f + 60f * gust, 0.9f);
                coals.Pass(noise, 430f, 0.6f);
                drain.Pass(noise, 205f + 25f * gust, 18f);
                float hum = Mathf.Sin(Circle * (at * 49f % 1f)) + 0.6f * Mathf.Sin(Circle * (at * 51.75f % 1f));
                return chest.Low * (0.25f + 0.3f * gust) + coals.Band * 0.02f + drain.Band * 0.03f * gust + hum * 0.012f;
            };
        });
        Happen(loop, 3.2f, 0.4f, 0.45f, things =>
        {
            foreach ((float at, float side) in new[] { (6.1f, -0.7f), (19.4f, 0.5f), (20.6f, 0.5f), (35.8f, -0.2f) }) things.Add(at, ChainSlack(), 0.09f, side);
            for (float at = 1.2f; at < Loop; at += R(2.6f, 4.1f)) things.Add(at, TortureSound.Thick(), 0.2f, 0.65f);
            foreach ((float at, float side) in new[] { (13.3f, 0.7f), (42f, -0.6f) })
            {
                float[] iron = Empty(1.8f);
                Rub(iron, 0f, 1.5f, Hinge, t => (13f + 7f * Hump(t), Hump(t)), 0.7f, 1f);
                things.Add(at, iron, 0.04f, side);
            }
        });
        return loop;
    }

    // ---- The castle that moves ----

    static float[] Dust(float length)
    {
        float[] sound = Empty(length + 0.2f);
        Hiss(sound, 0f, length, t => (5200f, 0.7f, 0.1f * Mathf.Clamp01(t * 14f) * (1f - t) * (1f - t)));
        // Grains and a few small stones that jump.
        for (int k = 0; k < length * 45f; k++) Burst(sound, Mathf.Pow(R(0f, 1f), 1.8f) * length, R(2400f, 6500f), 5f, R(300f, 700f), R(0.05f, 0.4f));
        for (int k = 0; k < 5; k++)
        {
            float at = R(0.1f, 0.6f) * length, tone = R(900f, 1700f), size = R(0.4f, 0.8f);
            for (int jump = 0; jump < 4 && at < length; jump++, size *= 0.5f)
            {
                Burst(sound, at, tone, 5f, 190f, size);
                at += 0.16f * Mathf.Pow(0.62f, jump);
            }
        }
        return sound;
    }

    // It begins far below you, the stone drags over stone, and the whole room falls into its new place.
    static Track CastleMoves()
    {
        const float drag = CastleLands - 0.35f;
        float[] stone = Empty(CastleLands + 2.5f);
        float Force(float t) => Mathf.SmoothStep(0f, 1f, t / 0.22f) * Mathf.Lerp(0.65f, 1f, t) * Mathf.Clamp01((1f - t) * 14f);
        Drag(stone, 0.35f, drag, 62f, 0.16f, t => Force(t) * (0.7f + 0.3f * Mathf.Sin(t * 21f)), 0.42f);
        Drag(stone, 0.9f, drag - 0.55f, 101f, 0.1f, t => Force(t) * (0.6f + 0.4f * Mathf.Sin(t * 33f + 1f)), 0.24f);
        Hiss(stone, 0f, CastleLands + 0.8f, t => (44f, 2.4f, 0.3f * Mathf.SmoothStep(0f, 1f, t * 3.6f) * Mathf.Clamp01((1f - t) * 9f)));
        // Blocks that hang behind each other on the way.
        for (float at = 1.1f; at < CastleLands - 0.5f; at += R(0.35f, 0.95f)) Thud(stone, at, R(66f, 90f), 14f, R(0.1f, 0.28f));
        Thud(stone, CastleLands, 41f, 4.5f, 1.35f);
        Thud(stone, CastleLands + 0.045f, 58f, 7f, 0.8f);
        Burst(stone, CastleLands, 700f, 0.7f, 38f, 0.5f);
        Thud(stone, CastleLands + 0.42f, 52f, 9f, 0.3f);

        var all = new Track(11.5f);
        all.Add(0f, stone, 1f);
        all.Add(2.2f, Dust(2.6f), 0.12f, -0.5f);
        all.Add(CastleLands + 0.25f, Dust(3.6f), 0.3f, 0.35f);
        return Finish(all, 5f, 0.5f);
    }

    // ---- What goes on elsewhere ----

    // Through three walls only the deep part is left, and all the rooms in between answer.
    static Track Far(float[] dry, float length)
    {
        Filter one = new Filter(), two = new Filter();
        for (int i = 0; i < dry.Length; i++)
        {
            one.Pass(dry[i], 620f, 0.7f);
            two.Pass(one.Low, 850f, 0.7f);
            dry[i] = two.Low;
        }
        return InRoom(dry, length, 4.5f, 1.3f);
    }

    static float[] FarDoor()
    {
        float[] sound = Empty(2.6f);
        Rub(sound, 0f, 1.2f, Hinge, t => (Mathf.Lerp(18f, 40f, t), Hump(t)), 0.6f, 0.5f);
        Thud(sound, 1.35f, 66f, 9f, 1f);
        return sound;
    }

    // Somebody walks, stops, and takes one more step.
    static float[] FarSteps()
    {
        float[] sound = Empty(4.6f);
        foreach (float at in new[] { 0f, 0.62f, 1.23f, 1.86f, 2.47f, 3.9f })
        {
            Thud(sound, at, R(80f, 88f), 20f, R(0.7f, 1f));
            Thud(sound, at + R(0.09f, 0.12f), R(98f, 106f), 26f, 0.35f);
        }
        return sound;
    }

    static float[] FarLaugh()
    {
        float[] sound = Empty(3.6f);
        float at = 0f;
        for (int k = 0; k < 8; k++)
        {
            float[] ha = Instruments.Choir(57.5f - k * 0.9f + (k == 6 ? 5f : 0f), 0.24f, 0.05f, 0.13f, 0.9f);
            for (int i = 0; i < ha.Length; i++) sound[(int)(at * Rate) + i] += ha[i] * (1f - k * 0.07f);
            // The last two come when you think it is over.
            at += k == 5 ? 0.85f : R(0.25f, 0.3f);
        }
        return sound;
    }

    static float[] FarDragging()
    {
        float[] sound = Empty(5f);
        foreach (float at in new[] { 0f, 1.65f, 3.3f })
        {
            Drag(sound, at, 1.15f, 92f, 0.3f, t => Mathf.Pow(Hump(t), 0.6f), 0.9f);
            Thud(sound, at + 1.2f, 82f, 18f, 0.35f);
        }
        return sound;
    }

    static float[] FarPipes()
    {
        float[] sound = Empty(4f);
        float[] knocks = Pipes();
        for (int i = 0; i < knocks.Length; i++) sound[i] += knocks[i];
        Rub(sound, 1.9f, 1.8f, Hinge, t => (28f + 30f * t, Hump(t)), 0.5f, 0.35f);
        return sound;
    }

    // ---- Doors ----

    static float[] DoorOpens()
    {
        float[] sound = Empty(3f);
        Iron(sound, 0f, 420f, 30f, 0.2f);
        Thud(sound, 0.06f, 92f, 20f, 0.35f);
        // The leaf comes loose from its frame, then the hinges carry all of it.
        Rub(sound, 0.12f, 2.3f, Hinge, t => (Mathf.Lerp(46f, 15f, Mathf.Sqrt(t)), Mathf.Pow(Hump(Mathf.Pow(t, 0.6f)), 0.7f) * (0.75f + 0.25f * Mathf.Sin(t * 19f))), 0.62f, 0.55f);
        Thud(sound, 2.45f, 74f, 15f, 0.3f);
        return sound;
    }

    // Recordings (all CC0, see Recorded/LICENCES.md): the hinges, then two doors at once, or it is a door of a flat.
    static float[] DoorShuts()
    {
        float[] sound = Empty(3f);
        TurnSound.Lay(sound, 0f, TurnSound.Read("Door creaks"), 0f, DoorShutsAt, _ => 0.6f, t => 0.12f * Hump(t));
        DoorLands(sound, DoorShutsAt);
        return sound;
    }

    static void DoorLands(float[] sound, float at)
    {
        TurnSound.Lay(sound, at - 0.02f, TurnSound.Read("Door closes 1"), 0.165f, 0.6f, _ => 0.75f, _ => 1f);
        TurnSound.Lay(sound, at - 0.01f, TurnSound.Read("Door closes 2"), 0.125f, 1f, _ => 0.6f, _ => 0.8f);
        Burst(sound, at, 70f, 0.6f, 12f, 0.9f);
    }

    // Only the end of it: the doors of the night creak by themselves.
    static float[] DoorFallsShut()
    {
        float[] sound = Empty(1.6f);
        DoorLands(sound, 0.03f);
        return sound;
    }

    // One tenth of a second of air, and then the leaf against the wall. What hangs on it goes on shaking.
    public const float DoorHitsAt = 0.13f;

    static float[] DoorFliesOpen()
    {
        float[] sound = Empty(2.4f);
        Iron(sound, 0f, 640f, 30f, 0.45f);
        Thud(sound, 0f, 118f, 26f, 0.5f);
        Hiss(sound, 0f, DoorHitsAt, t => (300f + 1500f * t, 1f, 0.7f * t));
        Thud(sound, DoorHitsAt, 58f, 8f, 1f);
        Thud(sound, DoorHitsAt + 0.02f, 97f, 13f, 0.6f);
        Burst(sound, DoorHitsAt, 1500f, 0.8f, 60f, 1f);
        for (int k = 0; k < 6; k++) Thud(sound, DoorHitsAt + 0.16f + 0.075f * k + 0.006f * k * k, 104f, 32f, 0.32f * Mathf.Exp(-k * 0.45f));
        for (int k = 0; k < 9; k++) Iron(sound, DoorHitsAt + 0.03f + 0.06f * k, R(520f, 900f), 28f, 0.24f * Mathf.Exp(-k * 0.35f));
        Rub(sound, DoorHitsAt + 0.55f, 0.9f, Hinge, t => (Mathf.Lerp(38f, 9f, t), Hump(Mathf.Sqrt(t))), 0.8f, 0.22f);
        for (int i = 0; i < sound.Length; i++) sound[i] = (float)Math.Tanh(sound[i] * 1.8f);
        return sound;
    }

    static float[] DoorHandle()
    {
        float[] sound = Empty(1.1f);
        Rub(sound, 0f, 0.22f, Hinge, t => (40f + 40f * t, Hump(t)), 1.25f, 0.22f);
        Iron(sound, 0.2f, 760f, 40f, 0.55f);
        Thud(sound, 0.2f, 165f, 45f, 0.3f);
        // And back, by its own spring.
        Iron(sound, 0.55f, 610f, 34f, 0.4f);
        Iron(sound, 0.6f, 690f, 50f, 0.16f);
        return sound;
    }

    // The door stops with a jerk, and the links hang shaking.
    static float[] DoorChain()
    {
        float[] sound = Empty(1.9f);
        Rub(sound, 0f, 0.32f, Hinge, t => (30f + 25f * t, 0.6f * Mathf.Clamp01(t * 5f)), 0.72f, 0.25f);
        for (int k = 0; k < 5; k++) Iron(sound, 0.12f + 0.042f * k, R(1500f, 2100f), 42f, 0.16f + 0.04f * k);
        Iron(sound, DoorChainStops, 1180f, 11f, 0.75f);
        Iron(sound, DoorChainStops + 0.006f, 1620f, 15f, 0.5f);
        Thud(sound, DoorChainStops, 108f, 19f, 0.6f);
        for (int k = 0; k < 8; k++) Iron(sound, 0.5f + 0.055f * k + 0.006f * k * k, R(1500f, 2300f), 36f, 0.22f * Mathf.Exp(-k * 0.35f));
        return sound;
    }

    static float[] DoorLock()
    {
        float[] sound = Empty(1.7f);
        for (int k = 0; k < 3; k++) Iron(sound, k * 0.05f + R(0f, 0.02f), R(1700f, 2300f), 80f, 0.14f);
        Rub(sound, 0.24f, 0.3f, Hinge, t => (55f - 20f * t, Hump(t)), 1.1f, 0.18f);
        Iron(sound, 0.56f, 330f, 16f, 0.65f);
        Thud(sound, 0.56f, 104f, 20f, 0.6f);
        Iron(sound, 0.64f, 520f, 30f, 0.22f);
        return sound;
    }

    // On the other side of thick wood: no slap of the hand, only the door that gets it and the lock that shakes.
    static float[] Fists(params float[] hits)
    {
        float[] sound = Empty(2.2f);
        foreach (float at in hits)
        {
            float size = R(0.75f, 1f);
            Thud(sound, at, R(76f, 84f), 15f, size);
            Iron(sound, at + 0.018f, R(480f, 560f), 38f, 0.1f * size);
        }
        return sound;
    }

    // ---- The chain ----

    public static void Link(float[] sound, float at, float size) => Iron(sound, at, R(1600f, 2700f), R(36f, 58f), size);

    // Three times the links run through, then it is tight, and then he pulls once more to be sure.
    static float[] ChainTied()
    {
        float[] sound = Empty(4.2f);
        foreach ((float start, float length, int links) in new[] { (0f, 0.6f, 9), (0.95f, 0.5f, 8), (1.75f, 0.45f, 9) })
        {
            for (int k = 0; k < links; k++) Link(sound, start + length * k / links + R(0f, 0.025f), R(0.12f, 0.32f));
            Thud(sound, start + length, 150f, 34f, 0.12f);
        }
        Tight(sound, ChainTiedTight, 1f);
        // The clasp.
        Iron(sound, ChainTiedTight + 0.32f, 1320f, 60f, 0.35f);
        Link(sound, ChainTiedCheck - 0.12f, 0.15f);
        Link(sound, ChainTiedCheck - 0.06f, 0.2f);
        Tight(sound, ChainTiedCheck, 0.65f);
        return sound;
    }

    static float[] ChainSlack()
    {
        float[] sound = Empty(0.9f);
        float length = R(0.3f, 0.55f);
        int links = (int)R(3f, 6.9f);
        for (int k = 0; k < links; k++) Link(sound, length * k / links + R(0f, 0.03f), R(0.25f, 0.8f));
        return sound;
    }

    static float[] ChainTightens()
    {
        float[] sound = Empty(1.2f);
        // The links run faster and faster, until there is nothing left to run.
        float at = 0f, gap = R(0.075f, 0.095f);
        for (int k = 0; k < 6; k++, at += gap, gap *= 0.78f) Link(sound, at, 0.2f + 0.05f * k);
        Tight(sound, at, 1f);
        return sound;
    }

    public static void Tight(float[] sound, float at, float size)
    {
        float pitch = R(0.94f, 1.06f);
        Iron(sound, at, 1040f * pitch, 14f, 0.7f * size);
        Iron(sound, at + 0.004f, 1490f * pitch, 18f, 0.45f * size);
        Thud(sound, at, 142f * pitch, 30f, 0.3f * size);
        Rub(sound, at + 0.03f, 0.3f, Hinge, t => (60f, 0.5f * (1f - t)), 1.7f * pitch, 0.1f * size);
    }
}
