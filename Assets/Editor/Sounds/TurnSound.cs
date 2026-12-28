using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static SoundKit;

// The host breaks and becomes the demon. Recordings (Recorded, all CC0, see Recorded/LICENCES.md) with our own bone, rope, stone and throat around them.
// Times and names: DemonTurn.Sounds. After DemonSound.
public static class TurnSound
{
    const string Recorded = "Assets/Editor/Sounds/Recorded/";

    static readonly (float tone, float ring, float size)[] Sinew = { (140f, 6f, 1f), (232f, 9f, 0.9f), (395f, 8f, 0.7f), (690f, 7f, 0.4f) }, Skull = { (180f, 6f, 0.9f), (420f, 9f, 1f), (930f, 10f, 0.8f), (1750f, 9f, 0.5f) };

    [MenuItem("Hotel/Night/Turn sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Turn drone", 0.42f, Drone);
        for (int i = 1; i <= 2; i++)
        {
            int turn = i;
            batch.Short($"Turn twitch {i}", 0.3f, () => Close(Twitch(turn), 0.25f));
            batch.Short($"Turn neck {i}", 0.58f, () => Close(Neck(turn), 0.45f));
        }
        batch.Short("Turn mask", 0.45f, () => Close(Mask(), 0.5f));
        batch.Short("Turn spine", 0.52f, () => Close(Spine(), 0.7f));
        batch.Short("Turn ribs", 0.5f, () => Close(Ribs(), 0.8f));
        batch.Short("Turn arm", 0.82f, () => Close(Arm(), 0.5f));
        batch.Short("Turn stretch", 0.45f, () => Close(Stretch(), 0.55f));
        batch.Short("Turn fingers", 0.45f, () => Close(Fingers(), 0.75f));
        batch.Short("Turn jaw", 0.66f, () => Close(Jaw(), 0.3f));
        batch.Short("Turn tear", 0.52f, () => Close(Tear(), 0.5f));
        batch.Short("Turn horns", 0.68f, () => Close(Horns(), 0.7f));
        batch.Short("Turn fall", 0.58f, () => Close(Fall(), 0.6f));
        batch.Short("Turn breath", 0.42f, () => Close(Breath(), 0.55f));
        batch.Short("Turn scream", 0.88f, () => InRoom(Scream(1.1f), 1.1f, 0.6f, 0.06f));
        return batch.Report;
    }

    // Pressed first, or a crack is one thin tick: high for a hundredth of a second and hardly there.
    public static Track Close(float[] dry, float length)
    {
        float peak = dry.Max(Mathf.Abs);
        for (int i = 0; i < dry.Length; i++)
        {
            float loud = dry[i] * 2.5f / peak;
            dry[i] = loud / (1f + Mathf.Abs(loud)) * Mathf.Clamp01(i / 48f);
        }
        return InRoom(dry, length, 0.45f, 0.12f);
    }

    // ---- Recordings ----

    public static float[] Read(string name)
    {
        byte[] file = File.ReadAllBytes($"{Recorded}{name}.wav");
        int at = 12;
        while (BitConverter.ToInt32(file, at) != 0x61746164) at += 8 + BitConverter.ToInt32(file, at + 4);
        var sound = new float[BitConverter.ToInt32(file, at + 4) / 2];
        for (int i = 0; i < sound.Length; i++) sound[i] = BitConverter.ToInt16(file, at + 8 + i * 2) / 32768f;
        float peak = sound.Max(Mathf.Abs);
        for (int i = 0; i < sound.Length; i++) sound[i] /= peak;
        return sound;
    }

    // A piece of a recording. Speed and size for 0 to 1; slower is also lower.
    public static void Lay(float[] sound, float at, float[] from, float start, float length, Func<float, float> speed, Func<float, float> size)
    {
        int first = (int)(at * Rate), count = Mathf.Min((int)(length * Rate), sound.Length - first);
        float place = Mathf.Max(0f, start) * Rate;
        for (int i = 0; i < count && place < from.Length - 1; i++)
        {
            float t = i / (length * Rate), edge = Mathf.Clamp01(i / 96f) * Mathf.Clamp01((count - i) / 480f) * Mathf.Clamp01((from.Length - 1 - place) / 480f);
            int k = (int)place;
            sound[first + i] += Mathf.Lerp(from[k], from[k + 1], place - k) * edge * size(t);
            place += speed(t);
        }
    }

    static void Lay(float[] sound, float at, string name, float start, float length, float speed, float size) => Lay(sound, at, Read(name), start, length, _ => speed, _ => size);

    // One crack out of a recording of many: rank 0 is the loudest one.
    public static void Snap(float[] sound, float at, string name, int rank, float length, float speed, float size)
    {
        const int step = 240;
        float[] from = Read(name);
        float[] loud = Enumerable.Range(0, from.Length / step).Select(k => from.Skip(k * step).Take(step).Max(Mathf.Abs)).ToArray();
        for (; ; rank--)
        {
            int best = Array.IndexOf(loud, loud.Max());
            if (rank == 0)
            {
                float[] piece = Empty(length);
                Lay(piece, 0f, from, (best * step - 100f) / Rate, length, _ => speed, t => Mathf.Exp(-3f * t));
                float peak = piece.Max(Mathf.Abs);
                int first = (int)(at * Rate);
                for (int i = 0; i < piece.Length && first + i < sound.Length; i++) sound[first + i] += piece[i] / peak * size;
                return;
            }
            for (int k = Mathf.Max(0, best - 12); k < Mathf.Min(loud.Length, best + 12); k++) loud[k] = 0f;
        }
    }

    // Our own bone under a recorded crack: a dry tick and a hollow knock.
    public static void Bone(float[] sound, float at, float tone, float size)
    {
        Burst(sound, at, tone * 6f, 1.3f, 190f, 1.5f * size);
        Burst(sound, at + 0.002f, tone * 2.4f, 3f, 80f, 1.1f * size);
        Ring(sound, at, tone, 38f, 0.5f * size);
    }

    // ---- The breaking ----

    static float[] Twitch(int turn)
    {
        float[] sound = Empty(0.25f);
        Lay(sound, 0f, "Paper crushed", 0.1f * turn, 0.16f, 0.62f, 0.45f);
        Bone(sound, 0.03f, 210f + 40f * turn, 0.35f);
        Snap(sound, 0.03f, "Deep break 9", turn, 0.12f, 1.25f, 0.7f);
        return sound;
    }

    static float[] Neck(int turn)
    {
        float[] sound = Empty(0.45f);
        float at = 0f;
        for (int k = 0; k < 2 + turn; k++, at += R(0.035f, 0.06f))
        {
            float size = k == 0 ? 1f : 0.65f;
            Snap(sound, at, turn == 1 ? "Deep break 7" : "Deep break 1", k, 0.16f, 0.95f - 0.06f * k, size);
            Bone(sound, at, R(140f, 175f), 0.6f * size);
        }
        Lay(sound, at - 0.01f, "Slime 9", 0.1f, 0.25f, 0.85f, 0.45f);
        return sound;
    }

    static float[] Mask()
    {
        float[] sound = Empty(0.5f);
        Lay(sound, 0f, "Paper crushed", 0.2f, 0.25f, 1.4f, 0.3f);
        Rub(sound, 0f, 0.14f, Plank, t => (160f, 1f - t), 1.6f, 1.4f);
        foreach ((float when, float loud) in new[] { (0f, 1f), (0.045f, 0.6f), (0.11f, 0.4f) }) Burst(sound, when, R(1100f, 1700f), 3f, 60f, 2.4f * loud);
        // What falls down.
        for (int k = 0; k < 9; k++) Burst(sound, R(0.16f, 0.42f), R(1500f, 3600f), 7f, 110f, R(0.4f, 1.2f));
        return sound;
    }

    // One after the other, faster, lower and louder.
    static float[] Spine()
    {
        float[] sound = Empty(0.7f);
        float at = 0f, wait = 0.125f;
        for (int k = 0; k < 8; k++, at += wait, wait *= 0.82f)
        {
            float size = 0.45f + 0.08f * k;
            Snap(sound, at, new[] { "Deep break 1", "Deep break 7", "Wet break 2", "Deep break 6" }[k % 4], k / 4, 0.15f, 1.15f - 0.05f * k, size);
            Bone(sound, at, 190f - 11f * k, 0.6f * size);
        }
        Thud(sound, at, 64f, 14f, 0.4f);
        return sound;
    }

    static float[] Ribs()
    {
        float[] sound = Empty(0.8f);
        Lay(sound, 0f, "Paper ripped", 0.24f, 0.3f, 0.6f, 0.75f);
        for (int k = 0; k < 6; k++)
        {
            Snap(sound, 0.09f * k, k % 2 == 0 ? "Wet break 7" : "Wet break 4", k / 2, 0.2f, 0.95f - 0.03f * k, 0.9f);
            Bone(sound, 0.09f * k, R(150f, 215f), 0.45f);
        }
        Lay(sound, 0.46f, "Slime 3", 0.1f, 0.33f, 0.8f, 0.5f);
        return sound;
    }

    static float[] Arm()
    {
        float[] sound = Empty(0.5f);
        Snap(sound, 0f, "Wet break 3", 0, 0.3f, 0.9f, 1f);
        Snap(sound, 0f, "Deep break 6", 0, 0.2f, 0.85f, 0.8f);
        Bone(sound, 0f, 128f, 1.5f);
        Lay(sound, 0f, "Wet break 8", 0.25f, 0.2f, 1f, 0.6f);
        Thud(sound, 0f, 72f, 18f, 0.7f);
        Snap(sound, 0.075f, "Wet break 1", 0, 0.15f, 1.1f, 0.5f);
        return sound;
    }

    static float[] Stretch()
    {
        float[] sound = Empty(0.55f);
        Rub(sound, 0f, 0.5f, Sinew, t => (38f + 95f * t, 0.5f + 0.5f * Hump(t)), 1f, 1f);
        Rub(sound, 0.05f, 0.42f, Sinew, t => (24f + 50f * t, 0.8f * Hump(t)), 1.7f, 0.6f);
        Lay(sound, 0f, "Slime 2", 0f, 0.5f, 0.75f, 0.45f);
        return sound;
    }

    static float[] Fingers()
    {
        float[] sound = Empty(0.75f);
        for (int k = 0; k < 5; k++)
        {
            Snap(sound, 0.1f * k, k % 2 == 0 ? "Deep break 9" : "Wet break 2", k / 2, 0.09f, 1.5f + 0.08f * k, 0.8f);
            Bone(sound, 0.1f * k, R(330f, 430f), 0.4f);
        }
        // Nails over nails.
        Rub(sound, 0.5f, 0.2f, Hinge, t => (170f + 160f * t, Hump(t)), 2.3f, 0.35f);
        Hiss(sound, 0.5f, 0.22f, t => (3600f + 1200f * t, 2.5f, 0.45f * Hump(t) * (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(t * 60f)))));
        return sound;
    }

    static float[] Jaw()
    {
        float[] sound = Empty(0.3f);
        Glide(sound, 0f, 260f, 84f, 0.05f, 24f, 1f);
        Ring(sound, 0f, 415f, 60f, 0.35f);
        Snap(sound, 0f, "Deep break 6", 0, 0.2f, 0.7f, 0.9f);
        Lay(sound, 0.07f, "Slime 9", 0.25f, 0.2f, 0.8f, 0.3f);
        return sound;
    }

    static float[] Tear()
    {
        float[] sound = Empty(0.5f);
        Lay(sound, 0f, "Paper ripped", 0.16f, 0.45f, 0.48f, 0.8f);
        Lay(sound, 0f, "Mud 4", 0f, 0.48f, 0.8f, 0.8f);
        Lay(sound, 0.03f, "Mud 2", 0f, 0.45f, 0.75f, 0.7f);
        Rub(sound, 0f, 0.4f, Sinew, t => (70f + 120f * t, 0.6f * (1f - t)), 1.8f, 0.5f);
        return sound;
    }

    static float[] Horns()
    {
        const float through = 0.2f;
        float[] sound = Empty(0.7f);
        Rub(sound, 0f, through, Skull, t => (90f + 160f * t, 0.4f + 0.6f * t), 1f, 0.9f);
        Lay(sound, 0f, "Deep break 3", 0.1f, through, 0.6f, 0.5f);
        Snap(sound, through, "Wet break 8", 0, 0.4f, 0.8f, 1f);
        Snap(sound, through + 0.03f, "Wet break 4", 0, 0.2f, 0.75f, 0.7f);
        Bone(sound, through, 118f, 1.3f);
        Thud(sound, through, 58f, 16f, 0.6f);
        Lay(sound, through + 0.08f, "Slime 9", 0.1f, 0.4f, 0.75f, 0.5f);
        return sound;
    }

    static float[] Fall()
    {
        float[] sound = Empty(0.6f);
        foreach ((float at, float tone, float loud) in new[] { (0f, 47f, 1f), (0.05f, 55f, 0.8f) })
        {
            Thud(sound, at, tone, 13f, loud);
            for (int k = 0; k < 4; k++) Burst(sound, at + 0.006f + 0.013f * k, R(2100f, 3300f), 4f, 100f, 1.1f * loud);
        }
        Lay(sound, 0.02f, "Splash 7", 0f, 0.5f, 0.9f, 0.7f);
        Hiss(sound, 0.14f, 0.3f, t => (3000f - 900f * t, 2f, 0.3f * (1f - t) * Mathf.Abs(Mathf.Sin(t * 45f))));
        return sound;
    }

    static float[] Breath()
    {
        float[] sound = Empty(0.55f);
        Hiss(sound, 0f, 0.55f, t => (550f + 1100f * t, 1.4f, 0.7f * Mathf.Sqrt(Hump(t))));
        Hiss(sound, 0f, 0.55f, t => (1700f + 900f * t, 2.5f, 0.35f * Hump(t)));
        Lay(sound, 0f, Read("Snore"), 0.1f, 0.55f, t => 0.9f + 0.4f * t, t => 0.9f * Hump(t));
        Lay(sound, 0.03f, Read("Burble"), 0.05f, 0.5f, t => 0.8f + 0.3f * t, t => 0.8f * Hump(t));
        return sound;
    }

    // ---- What he was and what he is ----

    // Begins as somebody who screams and ends as something that has no name. At full strength at once.
    public static float[] Scream(float length)
    {
        float[] sound = Empty(length), own = Empty(length + 1.3f);
        // The voice breaks up while it goes: 65 times a second it nearly stops.
        Lay(sound, 0f, Read("Woman screams"), 0.7f, length, t => 0.66f - 0.3f * t, t => 1.6f * Mathf.SmoothStep(1f, 0f, (t - 0.1f) / 0.45f) * (1f - Mathf.Clamp01(0.2f + t) * (0.5f + 0.5f * Mathf.Sin(Circle * 65f * t * length))));
        // The beast comes up under it, and every next breath of it is lower.
        float at = 0f, low = 1f;
        for (; at < length; at += 0.85f, low *= 0.88f)
        {
            float deep = low;
            Lay(sound, at, Read("Beast screams"), 0.01f, 1.4f, t => (0.95f - 0.4f * t) * deep, t => Mathf.Lerp(0.8f, 1.2f, t * 3f));
            Lay(sound, at, Read("Roar"), 0.25f, 1.4f, t => (0.75f - 0.2f * t) * deep, t => 1.5f * Mathf.SmoothStep(0f, 1f, t * 4f));
            Lay(sound, at, Read("Big roar"), 0.12f, 1.6f, t => (0.8f - 0.2f * t) * deep, t => 1.4f * Mathf.SmoothStep(0.2f, 1f, t * 4f));
            float[] throat = Empty(1.3f);
            DemonSound.Throat(throat, 96f * low, 0.9f, 0.7f);
            DemonSound.Throat(throat, 377f * low, 0.8f, 0.5f);
            for (int i = 0, first = (int)(at * Rate); i < throat.Length && first + i < own.Length; i++) own[first + i] += throat[i];
        }
        Thud(own, 0f, 41f, 4f, 0.9f);
        for (int i = 0; i < sound.Length; i++)
        {
            float loud = (sound[i] + own[i] * 0.6f) * 1.5f;
            // Pressed together, so that it is loud and cannot clip.
            sound[i] = loud / (1f + Mathf.Abs(loud)) * Mathf.Clamp01((sound.Length - i) / (0.15f * Rate));
        }
        return sound;
    }

    // Nearly nothing, then under everything, then sucked away: half a second of silence before he screams.
    static Track Drone()
    {
        const float length = 7.3f, gone = 6.8f;
        var track = new Track(length);
        foreach (float[] side in new[] { track.Left, track.Right })
        {
            Filter low = new Filter(), air = new Filter();
            float[] turns = new float[5], tones = { 34f, 51.3f, 68.4f, 103f, 137.5f }, sizes = { 0.8f, 0.7f, 0.6f, 0.3f, 0.2f };
            for (int i = 0; i < side.Length; i++)
            {
                float s = i / (float)Rate, t = Mathf.Clamp01(s / gone), pull = Mathf.Clamp01((s - gone + 0.5f) / 0.5f), sum = 0f;
                for (int k = 0; k < turns.Length; k++)
                {
                    // They climb, each at its own pace, and rub against each other.
                    turns[k] = (turns[k] + tones[k] * (1f + (0.12f + 0.05f * k) * t * t + 0.5f * pull * pull) / Rate) % 1f;
                    sum += Mathf.Sin(Circle * turns[k]) * sizes[k] * (1f + 0.3f * Mathf.Sin(Circle * (0.7f + 0.37f * k) * s + (side == track.Left ? 0f : 1.1f)));
                }
                low.Pass(R(-1f, 1f), 90f + 160f * t, 1.5f);
                air.Pass(R(-1f, 1f), 300f + 2600f * pull * pull, 2f);
                side[i] = (sum + low.Band * 1.2f + air.Band * 1.1f * pull * pull) * (0.03f + 0.97f * Mathf.Pow(t, 2.2f)) * Mathf.Clamp01(s * 4f) * Mathf.Clamp01((gone - s) / 0.05f);
            }
        }
        return track;
    }
}
