using UnityEditor;
using UnityEngine;
using static SoundKit;
using static TurnSound;

// The witch room: the stair down to it, the kettle, the platform and the scene of the return.
// The times of the scene are those of RitualSceneBeats: when they change these are made again.
public static class RitualSound
{
    // So long before the bones come loose choir and bass begin.
    const float Before = 0.4f;
    // From there to where the light goes up, and how long the platform takes.
    const float Rises = RitualSceneBeats.Bursts - RitualSceneBeats.Loose + Before, Climbs = RitualSceneBeats.Up - RitualSceneBeats.Lifts;
    // Between two pieces of his spine, as RitualSceneBeats.SpineBacks.
    const float SpineApart = 0.07f;
    const float StairLoop = 16f, StirLoop = 4f, StirRound = 2f;

    [MenuItem("Hotel/Night/Ritual sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Air("Stair whispers", 0.02f, Stair);

        batch.Four("Kettle swallows", 0.45f, () => InRoom(Swallows(), 2f, 1.4f, 0.2f));
        batch.Air("Kettle stirs", 0.05f, Stirs, AudioClipLoadType.DecompressOnLoad);
        batch.Short("Kettle is done", 0.55f, () => InRoom(Done(), 3.2f, 1.8f, 0.25f));
        batch.Short("Kettle likes", 0.45f, () => InRoom(Likes(), 2.4f, 1.6f, 0.3f));
        batch.Short("Kettle bang", 0.8f, () => InRoom(Bang(), 2.8f, 1.7f, 0.25f));
        batch.Short("Kettle lights", 0.6f, () => InRoom(Lights(), 2.6f, 1.6f, 0.25f));
        batch.Short("Brew taken", 0.4f, () => InRoom(Taken(), 1.6f, 0.8f, 0.12f));
        batch.Short("Brew thrown", 0.6f, () => InRoom(Thrown(), 2.4f, 1.6f, 0.2f));

        batch.Short("Ritual candles", 0.4f, () => InRoom(Candles(), 1.6f, 1.6f, 0.2f));
        batch.Four("Ritual rune", 0.4f, () => InRoom(Rune(), 1.8f, 1.6f, 0.2f));
        batch.Short("Ritual lift", 0.7f, () => InRoom(Lift(), Climbs + 2f, 1.9f, 0.25f));
        batch.Four("Ritual jar", 0.6f, () => InRoom(Jar(), 1.9f, 1.5f, 0.18f));
        batch.Short("Ritual ghosts", 0.4f, Ghosts);
        batch.Short("Ritual choir", 0.7f, Choir);
        batch.Short("Ritual bass", 0.75f, Bass);
        for (int i = 0; i < Cracks.Length; i++)
        {
            int number = i;
            batch.Short($"Ritual crack {i + 1}", 0.75f, () => Close(Crack(number), 0.45f));
        }
        batch.Short("Ritual spine", 0.75f, () => Close(Spine(), 0.8f));
        batch.Short("Ritual neck", 0.85f, () => Close(Neck(), 0.7f));
        batch.Short("Ritual pillar", 0.95f, () => InRoom(Pillar(), 3f, 2.4f, 0.3f));
        batch.Short("Ritual wave", 0.75f, () => InRoom(Wave(), 2.2f, 1.8f, 0.2f));
        batch.Short("Ritual slam", 0.85f, () => InRoom(Slam(), 1.8f, 1.6f, 0.14f));
        batch.Short("Ritual gasp", 0.6f, () => Close(Gasp(), 1.9f));
        return batch.Report;
    }

    // ---- The stair and the kettle ----

    // Air out of the deep, drops from one step to the next, and somebody who says something that is not a word.
    static Track Stair()
    {
        Track loop = Blow(StairLoop, ear =>
        {
            Filter deep = new Filter(), narrow = new Filter();
            return (at, noise) =>
            {
                float gust = Drift(at / StairLoop, 1f + 2f * ear);
                deep.Pass(noise, 105f + 60f * gust, 1.6f);
                narrow.Pass(noise, 420f + 240f * gust, 6f);
                return deep.Band * (0.1f + 0.14f * gust) + narrow.Band * 0.05f * gust * gust;
            };
        });
        Happen(loop, 3f, 0.7f, 0.6f, things =>
        {
            for (float at = 0.4f; at < StairLoop; at += R(0.7f, 1.9f)) things.Add(at, Drop(R(620f, 1250f)), R(0.05f, 0.16f), R(-0.6f, 0.6f));
            foreach ((float at, float side) in new[] { (1.6f, -0.6f), (3.1f, 0.5f), (7.4f, 0.7f), (9.9f, -0.3f), (10.8f, -0.8f), (13.7f, 0.2f) }) things.Add(at, DreadSound.WhisperBeside(), 0.13f, side);
        });
        return loop;
    }

    // It goes in, it is gone for a moment, and then the kettle answers.
    static float[] Swallows()
    {
        float[] sound = Empty(1.5f);
        Burst(sound, 0f, R(420f, 560f), 0.8f, 55f, 1.1f);
        Lay(sound, 0f, Read("Splash 7"), 0f, 0.35f, _ => 0.75f, t => 0.7f * (1f - t));
        Glide(sound, 0.05f, R(260f, 330f), R(90f, 120f), 0.12f, 14f, 1.2f);
        Hiss(sound, 0.1f, 1.1f, t => (3200f + 1500f * t, 1.2f, 0.5f * Mathf.Clamp01(t * 14f) * Mathf.Pow(1f - t, 2f)));
        for (int k = 0; k < 9; k++)
        {
            float tone = R(90f, 210f);
            Glide(sound, 0.3f + 0.09f * k + R(0f, 0.05f), tone, tone * R(1.6f, 2.3f), 0.1f, 20f, 0.8f * Mathf.Exp(-0.2f * k));
        }
        return sound;
    }

    // Two rounds: thick stuff goes along with the wood, and the wood goes along the iron. The bubbling itself is "Cauldron".
    static Track Stirs()
    {
        Track loop = Blow(StirLoop, ear =>
        {
            Filter thick = new Filter(), wet = new Filter();
            return (at, noise) =>
            {
                float push = 0.5f + 0.5f * Mathf.Sin(at / StirRound * Circle + ear * 0.9f);
                thick.Pass(noise, 230f + 190f * push, 1.8f);
                wet.Pass(noise, 900f + 600f * push, 2.2f);
                return thick.Band * (0.1f + 0.5f * push) + wet.Band * 0.12f * push * push;
            };
        });
        Happen(loop, 1f, 0.85f, 0.15f, things =>
        {
            for (int round = 0; round < StirLoop / StirRound; round++)
            {
                float[] wood = Empty(1.4f);
                Rub(wood, 0f, 1.1f, Plank, t => (26f + 22f * Hump(t), Hump(t)), 0.6f, 0.5f);
                Drag(wood, 0.1f, 1f, 210f, 0.2f, Hump, 0.5f);
                Iron(wood, 1.05f, R(300f, 340f), 16f, 0.22f);
                TortureSound.Sticky(wood, 0.2f, 0.9f, 0.45f, 0.35f);
                things.Add(round * StirRound + 0.2f, wood, 0.6f, round % 2 == 0 ? -0.3f : 0.3f);
                for (int k = 0; k < 4; k++) things.Add(round * StirRound + R(0f, StirRound), TortureSound.Thick(), R(0.15f, 0.35f), R(-0.4f, 0.4f));
            }
        });
        return loop;
    }

    // Three tones that go up over a warm bubble: right.
    static float[] Likes()
    {
        float[] sound = Empty(2f);
        foreach ((float at, float tone) in new[] { (0f, 293.7f), (0.13f, 440f), (0.27f, 587.3f) })
        {
            Ring(sound, at, tone, 3.2f, 0.42f);
            Ring(sound, at, tone * 2.76f, 7f, 0.09f);
            Glide(sound, at, tone * 0.25f, tone * 0.42f, 0.1f, 16f, 0.6f);
        }
        Hiss(sound, 0.05f, 1.1f, t => (1800f + 2600f * t, 1.4f, 0.22f * Hump(t)));
        return sound;
    }

    // A deep blow with iron around it, and then it spits and coughs soot: wrong.
    static float[] Bang()
    {
        float[] sound = Empty(2.4f);
        Burst(sound, 0f, 900f, 0.5f, 26f, 1.4f);
        Burst(sound, 0f, 190f, 0.5f, 9f, 1.8f);
        Thud(sound, 0f, 46f, 5f, 1.6f);
        Glide(sound, 0f, 150f, 38f, 0.35f, 6f, 1.3f);
        foreach (float tone in new[] { 233f, 247f, 349f }) Iron(sound, 0.02f, tone, 5f, 0.35f);
        Hiss(sound, 0.05f, 1.6f, t => (2600f - 1700f * t, 0.9f, 0.7f * Mathf.Pow(1f - t, 1.6f)));
        for (int k = 0; k < 12; k++) Burst(sound, 0.3f + 0.11f * k + R(0f, 0.08f), R(700f, 2600f), 2f, 60f, 0.4f * Mathf.Exp(-0.15f * k));
        foreach (float at in new[] { 0.55f, 0.95f }) Glide(sound, at, R(150f, 180f), R(70f, 85f), 0.16f, 12f, 0.6f);
        return sound;
    }

    // The Soul wick catches: air is drawn in below the iron, and then it stands and burns.
    static float[] Lights()
    {
        float[] sound = Empty(2.4f);
        Hiss(sound, 0f, 0.4f, t => (300f + 900f * t, 1f, 0.6f * t * t));
        Thud(sound, 0.38f, 62f, 6f, 0.9f);
        Hiss(sound, 0.36f, 1.9f, t => (700f - 380f * t, 0.8f, 1.1f * Mathf.Clamp01(t * 20f) * Mathf.Pow(1f - t, 1.5f)));
        foreach (float tone in new[] { 220f, 233f }) Ring(sound, 0.4f, tone, 1.8f, 0.18f);
        return sound;
    }

    // It boils over, and then it is still and hums.
    static float[] Done()
    {
        const float turns = 1.1f;
        float[] sound = Empty(3f);
        Hiss(sound, 0f, turns + 0.1f, t => (240f + 900f * t * t, 1.2f, 0.9f * t * t * Mathf.Clamp01((1f - t) * 14f)));
        for (float at = 0f; at < turns; at += Mathf.Lerp(0.09f, 0.025f, at / turns))
        {
            float tone = R(120f, 260f) * (1f + 0.6f * at);
            Glide(sound, at, tone, tone * 2f, 0.07f, 26f, 0.35f + 0.5f * at);
        }
        Thud(sound, turns, 58f, 7f, 0.9f);
        foreach ((float tone, float loud) in new[] { (146.8f, 0.5f), (155.6f, 0.3f), (293.7f, 0.35f), (440f, 0.2f), (880f, 0.08f) }) Ring(sound, turns, tone, 1.8f, loud);
        Hiss(sound, turns, 1.2f, t => (4200f - 1500f * t, 1.5f, 0.3f * Mathf.Clamp01(t * 40f) * Mathf.Pow(1f - t, 2f)));
        return sound;
    }

    // A bottle held under: every gulp is higher, because there is less room in it.
    static float[] Taken()
    {
        float[] sound = Empty(1.2f);
        Lay(sound, 0f, Read("Splash 7"), 0f, 0.3f, _ => 1.1f, t => 0.4f * (1f - t));
        for (int k = 0; k < 6; k++)
        {
            float at = 0.12f + 0.115f * k, tone = 170f + 45f * k;
            Glide(sound, at, tone, tone * 1.5f, 0.06f, 30f, 0.9f);
            Burst(sound, at + 0.03f, tone * 4f, 2f, 70f, 0.3f);
        }
        // The cork.
        Burst(sound, 0.98f, 720f, 4f, 85f, 0.9f);
        return sound;
    }

    // Out of the bottle and over him, and it burns into the circle.
    static float[] Thrown()
    {
        const float hits = 0.16f;
        float[] sound = Empty(2.1f);
        Hiss(sound, 0f, hits + 0.05f, t => (600f + 700f * t, 1.2f, 0.5f * Hump(t)));
        Lay(sound, hits, Read("Splash 7"), 0f, 0.8f, _ => 0.85f, t => 1.2f * (1f - t));
        Burst(sound, hits, 520f, 0.7f, 38f, 1.4f);
        for (int k = 0; k < 14; k++) Burst(sound, hits + 0.05f + R(0f, 0.4f), R(900f, 2200f), 2.5f, 130f, R(0.1f, 0.4f));
        float grain = 0f;
        Hiss(sound, hits + 0.1f, 1.7f, t =>
        {
            if (R(0f, 1f) < 0.004f) grain = R(0.3f, 1f);
            grain *= 0.996f;
            return (3600f + 1400f * t, 1f, (0.25f + 0.6f * grain) * Mathf.Clamp01(t * 10f) * Mathf.Pow(1f - t, 1.4f));
        });
        return sound;
    }

    // ---- The scene ----

    // Ring after ring, within half a second.
    static float[] Candles()
    {
        float[] sound = Empty(0.9f);
        for (int k = 0; k < 9; k++)
        {
            float at = 0.05f + 0.055f * k + R(0f, 0.02f), size = R(0.6f, 1f);
            Hiss(sound, at, 0.17f, t => (900f - 500f * t, 0.9f, size * Mathf.Clamp01(t * 20f) * (1f - t)));
            Burst(sound, at + 0.03f, R(2600f, 3800f), 4f, 160f, 0.35f * size);
        }
        Hiss(sound, 0f, 0.7f, t => (190f - 60f * t, 1.2f, 0.7f * Hump(t)));
        return sound;
    }

    // A line in the stone takes fire: one breath in, then it runs away from you.
    static float[] Rune()
    {
        float[] sound = Empty(1.4f);
        float pitch = R(0.9f, 1.1f), flap = 1f;
        Burst(sound, 0f, 2100f * pitch, 1.5f, 90f, 0.6f);
        Thud(sound, 0.02f, 68f * pitch, 13f, 0.6f);
        Hiss(sound, 0f, 0.6f, t => ((350f + 1500f * t) * pitch, 0.8f, 1.2f * Mathf.Clamp01(t * 12f) * Mathf.Pow(1f - t, 1.2f)));
        Hiss(sound, 0.1f, 1.2f, t =>
        {
            if (R(0f, 1f) < 0.0009f) flap = R(0.3f, 1f);
            return (280f * pitch, 0.9f, 0.7f * flap * Mathf.Clamp01(t * 6f) * (1f - t));
        });
        for (int k = 0; k < 12; k++) Burst(sound, 0.08f + R(0f, 1f), R(1800f, 4200f), 3f, 220f, R(0.1f, 0.45f));
        Ring(sound, 0.03f, 587f * pitch, 3.5f, 0.1f);
        Ring(sound, 0.03f, 622f * pitch, 4f, 0.07f);
        return sound;
    }

    // Stone out of stone, four chains that come tight one after the other, and it locks when it is up.
    static float[] Lift()
    {
        float[] sound = Empty(Climbs + 1.2f);
        Drag(sound, 0f, Climbs, 52f, 0.4f, t => Mathf.Clamp01(t * 6f) * (0.7f + 0.3f * t), 1.5f);
        Drag(sound, 0.05f, Climbs - 0.05f, 118f, 0.25f, t => Mathf.Clamp01(t * 5f), 0.7f);
        Thud(sound, 0f, 44f, 8f, 1.1f);
        for (int k = 0; k < 4; k++) RoomSound.Tight(sound, 0.12f + 0.17f * k, 0.35f + 0.08f * k);
        // The wheel that pulls them, tooth by tooth.
        for (float at = 0.75f; at < Climbs - 0.05f; at += 0.17f)
        {
            Iron(sound, at, R(260f, 300f), 22f, 0.3f);
            RoomSound.Link(sound, at + R(0.03f, 0.1f), 0.25f);
        }
        Thud(sound, Climbs, 40f, 7f, 1.6f);
        Iron(sound, Climbs, 172f, 6f, 0.6f);
        Hiss(sound, Climbs, 0.9f, t => (4300f, 0.8f, 0.25f * Mathf.Pow(1f - t, 2f)));
        return sound;
    }

    // From the inside: glass, what stood in it, and the pieces that come down later.
    static float[] Jar()
    {
        float[] sound = Empty(1.4f);
        Burst(sound, 0f, R(2500f, 3300f), 0.7f, 70f, 1.8f);
        Thud(sound, 0f, R(150f, 200f), 34f, 0.6f);
        for (int k = 0; k < 22; k++)
        {
            bool isFirst = k < 7;
            float at = isFirst ? R(0f, 0.03f) : R(0.12f, 0.95f), tone = R(2100f, 6200f), size = isFirst ? R(0.4f, 0.8f) : R(0.15f, 0.45f) * (1.1f - at);
            Ring(sound, at, tone, R(28f, 70f), 0.5f * size);
            Burst(sound, at, tone * 1.1f, 4f, 200f, size);
        }
        Lay(sound, 0.01f, Read("Splash 7"), 0f, 0.6f, _ => 1.05f, t => 0.8f * (1f - t));
        TortureSound.Sticky(sound, 0.12f, 0.4f, 0.8f, 0.3f);
        return sound;
    }

    // They come up out of the floor one by one, around whoever stands there.
    static Track Ghosts()
    {
        var track = new Track(5.4f);
        for (int k = 0; k < 8; k++) track.Add(0.38f * k + R(0f, 0.12f), Ghost(R(190f, 360f)), 0.6f + 0.06f * k, k % 2 == 0 ? -0.8f + 0.1f * k : 0.8f - 0.1f * k);
        return Finish(track, 3.2f, 0.5f);
    }

    // More air than voice, and it goes up until it is only air.
    static float[] Ghost(float tone)
    {
        const float length = 2.2f;
        float[] sound = Empty(length);
        Filter one = new Filter(), two = new Filter();
        float turn = 0f, shiver = R(4.5f, 6.5f);
        for (int i = 0; i < sound.Length; i++)
        {
            float s = i / (float)Rate, t = s / length, now = tone * (1f + 0.8f * t * t) * (1f + 0.02f * Mathf.Sin(Circle * shiver * s));
            turn = (turn + now / Rate) % 1f;
            float raw = R(-1f, 1f) * (0.35f + 0.5f * t) + (turn * 2f - 1f) * 0.35f * (1f - t);
            one.Pass(raw, now * 2f, 9f);
            two.Pass(raw, now * 4.1f, 8f);
            sound[i] = (one.Band + 0.5f * two.Band) * Mathf.Pow(Hump(t), 0.8f);
        }
        return sound;
    }

    // One voice after the other, two of them too close to each other. As loud as it gets when the light goes up; the scene cuts it off.
    static Track Choir()
    {
        const float length = Rises + 1.1f;
        var track = new Track(length);
        foreach ((float at, float note, float light, float side) in new[] { (0f, 38f, 0.05f, 0f), (0f, 45f, 0.1f, -0.4f), (0.9f, 50f, 0.15f, 0.4f), (1.8f, 53f, 0.25f, -0.6f), (2.7f, 56f, 0.35f, 0.6f), (3.5f, 57f, 0.5f, -0.2f), (4.2f, 62f, 0.7f, 0.5f), (4.7f, 68f, 0.85f, -0.7f), (5.1f, 69f, 1f, 0.7f) })
            track.Add(at, Instruments.Choir(note, length - at, 0.9f, 0.3f, light), 0.5f, side);
        return Swelling(track, 3.4f, 0.5f, 0.1f, 1.7f);
    }

    // It climbs and shakes faster and faster, and is gone in the moment that the light comes: that has its own.
    static Track Bass()
    {
        const float dies = 0.12f;
        float[] tones = { 36.7f, 38.2f, 55f, 73.6f, 110.8f };
        var track = new Track(Rises + 0.6f);
        foreach (float[] side in new[] { track.Left, track.Right })
        {
            var low = new Filter();
            var turns = new float[tones.Length];
            float shake = R(0f, 1f);
            for (int k = 0; k < turns.Length; k++) turns[k] = R(0f, 1f);
            for (int i = 0; i < side.Length; i++)
            {
                float s = i / (float)Rate, t = Mathf.Clamp01(s / Rises), sum = R(-0.4f, 0.4f);
                for (int k = 0; k < turns.Length; k++)
                {
                    turns[k] = (turns[k] + tones[k] * Mathf.Pow(2f, (0.7f + 0.03f * k) * t * t) / Rate) % 1f;
                    sum += (turns[k] * 2f - 1f) * (1f - 0.12f * k);
                }
                shake = (shake + (2f + 9f * t) / Rate) % 1f;
                // High enough to be heard on a small speaker too.
                low.Pass(sum, 80f + 520f * t * t, 1.1f);
                side[i] = low.Low * (1f - 0.4f * t * (0.5f + 0.5f * Mathf.Sin(Circle * shake))) * Mathf.Clamp01((Rises + dies - s) / dies);
            }
        }
        return Swelling(track, 1.5f, 0.12f, 0.06f, 1.9f);
    }

    // With the room behind it, from nearly nothing to all of it at Rises.
    static Track Swelling(Track track, float echo, float wet, float from, float power)
    {
        track.Mix(track.Echo(echo), _ => wet);
        for (int i = 0; i < track.Length; i++)
        {
            float s = i / (float)Rate, loud = Mathf.Lerp(from, 1f, Mathf.Pow(Mathf.Clamp01(s / Rises), power)) * Mathf.Clamp01(s * 8f) * Mathf.Clamp01((track.Length - i) / (0.3f * Rate));
            track.Left[i] *= loud;
            track.Right[i] *= loud;
        }
        return track;
    }

    // ---- The bones ----

    static readonly (string recording, float tone, float speed)[] Cracks = { ("Deep break 1", 158f, 0.9f), ("Wet break 3", 142f, 0.95f), ("Deep break 7", 187f, 1f), ("Deep break 6", 128f, 0.88f), ("Wet break 1", 171f, 1.05f), ("Deep break 9", 205f, 1.1f) };

    // Home at once and dry: the crack, and two hundredths later the bone that sits in its cup.
    static float[] Crack(int number)
    {
        (string recording, float tone, float speed) = Cracks[number];
        float[] sound = Empty(0.4f);
        Snap(sound, 0f, recording, 0, 0.16f, speed, 1f);
        Snap(sound, 0.006f, recording, 1, 0.1f, speed * 1.3f, 0.5f);
        Bone(sound, 0f, tone, 1.4f);
        Bone(sound, 0.024f, tone * 0.72f, 0.8f);
        Thud(sound, 0.024f, 82f, 26f, 0.8f);
        Lay(sound, 0.05f, Read("Slime 3"), 0.12f, 0.2f, _ => 1.1f, t => 0.3f * (1f - t));
        return sound;
    }

    // From below upwards, every piece higher and tighter than the one under it.
    static float[] Spine()
    {
        float[] sound = Empty(0.8f);
        for (int k = 0; k < RitualSceneBeats.Bones; k++)
        {
            float size = 0.7f + 0.06f * k;
            Snap(sound, SpineApart * k, k % 2 == 0 ? "Deep break 1" : "Deep break 7", k / 2, 0.12f, 0.85f + 0.11f * k, size);
            Bone(sound, SpineApart * k, 138f * Mathf.Pow(1.14f, k), 1.1f * size);
        }
        return sound;
    }

    // Around the corner first, and then all of it.
    static float[] Neck()
    {
        const float home = 0.06f;
        float[] sound = Empty(0.7f);
        Rub(sound, 0f, home, Plank, t => (200f, 0.5f + 0.5f * t), 1.3f, 1f);
        Snap(sound, home, "Deep break 6", 0, 0.25f, 0.75f, 1f);
        Snap(sound, home, "Wet break 8", 0, 0.25f, 0.8f, 0.8f);
        Snap(sound, home + 0.05f, "Deep break 7", 0, 0.16f, 0.9f, 0.6f);
        Bone(sound, home, 112f, 1.7f);
        Bone(sound, home + 0.05f, 168f, 0.8f);
        Thud(sound, home, 57f, 14f, 1.1f);
        return sound;
    }

    // ---- The light and after it ----

    // It begins at its loudest and stays there: the silence after it has to be a hole.
    static float[] Pillar()
    {
        const float length = 2.6f;
        float[] sound = Empty(length);
        Thud(sound, 0f, 37f, 3.5f, 1.8f);
        Thud(sound, 0.004f, 84f, 8f, 1.1f);
        Burst(sound, 0f, 1500f, 0.6f, 28f, 1.8f);
        Hiss(sound, 0f, length, t => (900f + 2300f * Mathf.Sqrt(t), 0.6f, 1.2f * Mathf.Clamp01(t * 200f) * Mathf.Pow(1f - t, 0.8f)));
        Hiss(sound, 0f, length, t => (140f + 60f * t, 1f, 1.6f * Mathf.Clamp01(t * 90f) * (1f - t)));
        foreach (float tone in new[] { 293.7f, 440f, 587.3f, 622.3f, 880f, 1174.7f, 1760f }) Ring(sound, 0.01f, tone * R(0.997f, 1.003f), 1.3f, 0.28f);
        // Pressed together, so that it is loud and cannot clip.
        for (int i = 0; i < sound.Length; i++) sound[i] = sound[i] * 1.6f / (1f + Mathf.Abs(sound[i] * 1.6f));
        return sound;
    }

    // Through you and past you, and everything that stood on a shelf goes along.
    static float[] Wave()
    {
        float[] sound = Empty(1.6f);
        Glide(sound, 0f, 120f, 34f, 0.35f, 5f, 1.8f);
        Hiss(sound, 0f, 0.8f, t => (2600f - 2200f * Mathf.Sqrt(t), 0.8f, 1.5f * Mathf.Clamp01(t * 25f) * Mathf.Pow(1f - t, 1.5f)));
        Lay(sound, 0.05f, Read("Thing falls 4"), 0f, 0.8f, _ => 0.8f, t => 0.8f * (1f - t));
        for (int k = 0; k < 26; k++)
        {
            float at = 0.06f + R(0f, 1f) * R(0f, 1.2f), tone = R(700f, 4800f);
            Burst(sound, at, tone, 4f, 150f, R(0.2f, 0.7f) * (1.4f - at));
            if (tone > 2400f) Ring(sound, at, tone, 45f, 0.2f);
        }
        return sound;
    }

    // Flat on the stone, from as high as a man: trunk, head, and an arm that comes later. Nothing else sounds then.
    static float[] Slam()
    {
        float[] sound = Empty(1.2f);
        foreach ((float at, float tone, float loud) in new[] { (0f, 43f, 1.4f), (0.03f, 61f, 0.9f), (0.12f, 98f, 0.45f) })
        {
            Thud(sound, at, tone, 11f, loud);
            Lay(sound, at, Read("Cloth lands 2"), 0f, 0.4f, _ => 0.8f, t => 0.8f * loud * (1f - t));
        }
        Burst(sound, 0f, 780f, 0.7f, 55f, 1.4f);
        Bone(sound, 0.03f, 150f, 0.5f);
        Hiss(sound, 0.05f, 0.7f, t => (4600f, 0.8f, 0.2f * Mathf.Pow(1f - t, 2f)));
        return sound;
    }

    // The first air of his new life goes in through a throat that was shut. It is held, it shakes out, and he wants more.
    static float[] Gasp()
    {
        const float into = 0.68f;
        float[] sound = Empty(1.6f);
        Burst(sound, 0f, 850f, 2f, 80f, 0.8f);
        Hiss(sound, 0f, into, t => (650f + 1500f * t, 1.5f, 1.1f * Mathf.Pow(Hump(Mathf.Pow(t, 0.7f)), 0.7f)));
        Hiss(sound, 0f, into, t => (2500f + 1100f * t, 2.2f, 0.45f * Hump(t)));
        Lay(sound, 0f, Read("Snore"), 0.05f, into, t => 1.2f + 0.3f * t, t => 0.6f * Hump(t));
        // A voice on the way in, that breaks.
        HookSound.Voice(sound, 0.08f, 0.5f, 1f, t => (210f + 190f * t, 0.6f, 0.45f * Hump(t)));
        Hiss(sound, 0.82f, 0.32f, t => (900f - 300f * t, 1.4f, 0.6f * Mathf.Clamp01(t * 12f) * (1f - t) * (0.65f + 0.35f * Mathf.Sin(t * 70f))));
        HookSound.Voice(sound, 0.84f, 0.24f, 0.9f, t => (135f - 30f * t, 0.3f, 0.35f * (1f - t)));
        Hiss(sound, 1.16f, 0.34f, t => (800f + 900f * t, 1.6f, 0.7f * Hump(t)));
        return sound;
    }
}
