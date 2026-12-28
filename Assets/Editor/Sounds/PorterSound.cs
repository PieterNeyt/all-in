using System;
using UnityEditor;
using UnityEngine;
using static SoundKit;

// The night porter: hundreds of keys, a heavy body, breath and a throat behind leather. No words. When what plays: NightPorter.Hear.
public static class PorterSound
{
    static readonly (float tone, float ring, float size)[] Leather = { (170f, 5f, 0.8f), (330f, 7f, 1f), (610f, 7f, 0.6f), (1150f, 6f, 0.25f) };

    [MenuItem("Hotel/Night/Porter sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Porter keys soft", 0.3f, () => InRoom(Soft(), 1.4f, 1.1f, 0.12f));
        batch.Four("Porter keys loud", 0.42f, () => InRoom(Loud(), 1.7f, 1.2f, 0.14f));
        batch.Four("Porter keys wave", 0.55f, () => InRoom(Wave(), 2.6f, 1.4f, 0.16f));
        batch.Four("Porter turns", 0.45f, () => InRoom(Turns(), 1.8f, 1.2f, 0.14f));
        batch.Four("Porter leans", 0.55f, () => InRoom(Leans(), 1.9f, 1.2f, 0.15f));
        batch.Short("Porter rises", 0.7f, () => InRoom(Rises(), 4f, 1.6f, 0.18f));
        batch.Short("Porter sinks", 0.7f, () => InRoom(Sinks(), 3.6f, 1.6f, 0.18f));
        batch.Four("Porter sniffs", 0.35f, () => InRoom(Sniffs(), 1.6f, 0.8f, 0.1f));
        batch.Four("Porter takes", 0.4f, () => InRoom(Takes(), 1.1f, 0.9f, 0.1f));
        batch.Four("Porter seam", 0.5f, () => InRoom(Seam(), 1.4f, 0.8f, 0.1f));
        batch.Four("Porter swallows", 0.6f, () => InRoom(Swallows(), 2.2f, 0.9f, 0.1f));
        batch.Short("Porter gives a part", 0.6f, () => InRoom(GivesPart(), 1.8f, 1.2f, 0.15f));
        batch.Short("Porter gives coins", 0.5f, () => InRoom(GivesCoins(), 2.2f, 1.2f, 0.14f));
        batch.Short("Porter gives a door", 0.6f, () => InRoom(GivesDoor(), 2.4f, 2f, 0.22f));
        batch.Short("Porter gives calm", 0.35f, () => InRoom(GivesCalm(), 3.6f, 1.4f, 0.16f));
        batch.Four("Porter hums", 0.5f, () => InRoom(Hums(), 3f, 1.3f, 0.15f));
        batch.Four("Porter points", 0.45f, () => InRoom(Points(), 2f, 1.2f, 0.14f));
        batch.Air("Porter breath", 0.05f, Breath);
        return batch.Report;
    }

    static void Lay(float[] sound, float at, string name, float start, float length, float speed, Func<float, float> size) => TurnSound.Lay(sound, at, TurnSound.Read(name), start, length, _ => speed, size);

    // ---- Keys

    // Small iron against small iron, and between it a recording of a real bunch. Size for 0 to 1.
    static void Keys(float[] sound, float at, float length, int count, Func<float, float> size)
    {
        for (int k = 0; k < count; k++)
        {
            float t = R(0f, 1f), much = size(t) * R(0.15f, 1f);
            // Most are small; a few large ones ring on.
            bool isLarge = R(0f, 1f) < 0.16f;
            Iron(sound, at + t * length, isLarge ? R(1150f, 1900f) : R(2100f, 4600f), isLarge ? R(11f, 22f) : R(26f, 70f), 0.3f * much);
            if (R(0f, 1f) < 0.5f) Iron(sound, at + t * length + R(0.012f, 0.05f), R(2400f, 5000f), 60f, 0.17f * much);
        }
        for (int k = 0; k < Mathf.CeilToInt(count / 14f); k++)
        {
            float t = R(0f, 0.8f), much = size(t) * R(0.3f, 0.6f);
            Lay(sound, at + t * length, "Thing taken", 0f, 0.4f, R(0.7f, 1.05f), s => much * (1f - s));
        }
    }

    static float[] Soft()
    {
        float[] sound = Empty(0.9f);
        Keys(sound, 0f, R(0.25f, 0.5f), (int)R(5f, 10f), t => 1f - 0.7f * t);
        return sound;
    }

    static float[] Loud()
    {
        float[] sound = Empty(1.2f);
        float top = R(0.1f, 0.35f);
        Keys(sound, 0f, R(0.5f, 0.8f), (int)R(26f, 38f), t => t < top ? 0.4f + 0.6f * t / top : 1f - 0.8f * (t - top) / (1f - top));
        return sound;
    }

    // All of them, from his shoulders down.
    static float[] Wave()
    {
        float[] sound = Empty(2f);
        Keys(sound, 0f, 1.3f, 95, t => Mathf.Pow(Hump(Mathf.Sqrt(t)), 1.5f));
        Hiss(sound, 0f, 1.3f, t => (5200f - 2200f * t, 0.9f, 0.12f * Hump(Mathf.Sqrt(t))));
        return sound;
    }

    // ---- His weight

    static void Creak(float[] sound, float at, float length, float slips, float pitch, float size) => Rub(sound, at, length, Plank, t => (slips * (0.6f + 0.9f * Hump(t)), Hump(t)), pitch, size);

    static void Stretch(float[] sound, float at, float length, float slips, float pitch, float size) => Rub(sound, at, length, Leather, t => (slips * (0.7f + 0.8f * t), Hump(t)), pitch, size);

    static float[] Turns()
    {
        float[] sound = Empty(1.3f);
        Stretch(sound, 0f, R(0.4f, 0.55f), R(38f, 55f), R(0.8f, 1f), 1.1f);
        Lay(sound, 0f, "Cloth rubbed " + (int)R(1f, 2.99f), 0f, 0.6f, 0.6f, t => 0.35f * Hump(t));
        Keys(sound, 0.08f, 0.6f, 24, t => 0.7f * (1f - t));
        return sound;
    }

    // A hand as heavy as a sack, five iron caps after it, and then the desk has to carry him.
    static float[] Leans()
    {
        float[] sound = Empty(1.5f);
        float tone = R(62f, 78f);
        Thud(sound, 0f, tone, 15f, 0.9f);
        Ring(sound, 0.002f, tone * 3.3f, 17f, 0.3f);
        for (int k = 0; k < 5; k++) Iron(sound, 0.006f + k * R(0.008f, 0.02f), R(900f, 1500f), 75f, 0.14f);
        Creak(sound, R(0.12f, 0.2f), R(0.55f, 0.85f), R(22f, 34f), R(0.55f, 0.7f), 1.1f);
        Keys(sound, 0.03f, 0.45f, 10, t => 0.35f * (1f - t));
        return sound;
    }

    static float[] Rises()
    {
        float[] sound = Empty(3.2f);
        Drag(sound, 0f, 2.3f, 54f, 0.12f, t => Mathf.Pow(Hump(t), 0.7f), 1.7f);
        foreach (float at in new[] { 0.05f, 0.62f, 1.25f }) Thud(sound, at, R(38f, 48f), 8f, 0.75f);
        Creak(sound, 0.5f, 1.5f, 17f, 0.45f, 1f);
        Keys(sound, 0.15f, 2.3f, 110, t => 0.25f + 0.75f * t);
        return sound;
    }

    static float[] Sinks()
    {
        float[] sound = Empty(2.9f);
        Creak(sound, 0f, 0.9f, 26f, 0.5f, 1f);
        Drag(sound, 0.2f, 2f, 50f, 0.12f, t => Hump(Mathf.Sqrt(t)), 1.6f);
        Keys(sound, 0f, 2f, 105, t => Mathf.Pow(1f - t, 0.8f));
        Thud(sound, 1.95f, 36f, 7f, 1.1f);
        return sound;
    }

    // ---- Behind the leather

    // Air through a small hole: low, with the sack that moves along.
    static void Air(float[] sound, float at, float length, bool isIn, float size)
    {
        Hiss(sound, at, length, t => ((isIn ? 380f + 190f * t : 330f - 110f * t), 1.6f, size * Mathf.Pow(Hump(isIn ? t : Mathf.Sqrt(t)), 1.4f)));
        Hiss(sound, at, length, t => ((isIn ? 950f : 720f), 2.4f, 0.22f * size * Mathf.Pow(Hump(t), 1.6f)));
    }

    // Two breaths, and round again.
    static Track Breath()
    {
        var loop = new Track(8.4f);
        Happen(loop, 0.7f, 1f, 0.07f, all =>
        {
            for (int k = 0; k < 2; k++)
            {
                float[] breath = Empty(4.2f);
                Air(breath, 0.1f, 1.5f, true, 0.7f);
                Air(breath, 1.9f, 1.9f, false, 1f);
                Stretch(breath, 0.9f, 0.7f, R(13f, 18f), 0.8f, 0.1f);
                Groan(breath, 2f, 1.3f, t => 47f - 5f * t, 0.1f);
                all.Add(k * 4.2f, breath, 1f - 0.12f * k);
            }
        });
        return loop;
    }

    // A throat as wide as a barrel, with the mouth shut: hardly more than its lowest tones.
    static void Groan(float[] sound, float at, float length, Func<float, float> tone, float size)
    {
        Filter chest = new Filter(), nose = new Filter(), sack = new Filter();
        float turn = 0f, shake = 0f, wait = 0f;
        int first = (int)(at * Rate), count = Mathf.Min((int)(length * Rate), sound.Length - first);
        for (int i = 0; i < count; i++)
        {
            float t = i / (length * Rate);
            if (--wait <= 0f) (shake, wait) = (R(-1f, 1f), R(0.006f, 0.02f) * Rate);
            turn = (turn + tone(t) * (1f + 0.05f * shake) / Rate) % 1f;
            float raw = Mathf.Pow(1f - turn, 3f) - 0.25f + 0.05f * R(-1f, 1f);
            chest.Pass(raw, 118f, 2.2f);
            nose.Pass(raw, 265f + 40f * Hump(t), 3.5f);
            sack.Pass(chest.Band + nose.Band * 0.7f, 620f, 0.7f);
            sound[first + i] += sack.Low * size * Mathf.Pow(Hump(Mathf.Pow(t, 0.7f)), 0.8f) * 3f;
        }
    }

    static float[] Hums()
    {
        float[] sound = Empty(2.4f);
        float low = R(50f, 60f), second = R(0.75f, 0.9f);
        Groan(sound, 0f, 0.8f, t => low * (1f + 0.12f * Hump(t)), 0.8f);
        Groan(sound, second, 1.4f, t => low * (0.95f - 0.17f * t), 1f);
        Air(sound, 0f, 0.7f, false, 0.12f);
        Air(sound, second + 0.5f, 1f, false, 0.2f);
        return sound;
    }

    static float[] Sniffs()
    {
        float[] sound = Empty(1.2f);
        Air(sound, 0f, 0.22f, true, 0.7f);
        Air(sound, 0.3f, 0.8f, true, 1f);
        Stretch(sound, 0.35f, 0.6f, 24f, 0.95f, 0.3f);
        return sound;
    }

    // ---- What he gets

    static float[] Takes()
    {
        float[] sound = Empty(0.8f);
        Lay(sound, 0f, "Cloth lands " + (int)R(1f, 3.99f), 0f, 0.35f, 0.8f, t => 0.6f * (1f - t));
        Stretch(sound, 0.03f, 0.35f, 60f, 1.2f, 0.9f);
        Keys(sound, 0.05f, 0.4f, 9, t => 0.5f * (1f - t));
        return sound;
    }

    // Threads that are pulled through their holes, one after another, and leather that has to give way.
    static float[] Seam()
    {
        float[] sound = Empty(1f);
        Stretch(sound, 0f, 0.65f, 48f, 1.1f, 1f);
        float at = 0.05f;
        for (int k = 0; k < 6; k++, at += R(0.06f, 0.11f))
        {
            Rub(sound, at, 0.05f, Leather, t => (190f, 1f - t), R(2f, 2.8f), 0.5f);
            Burst(sound, at + 0.045f, R(1300f, 2300f), 2.5f, 170f, 0.55f);
        }
        Lay(sound, 0.25f, "Slime 2", 0f, 0.4f, 0.7f, t => 0.25f * Hump(t));
        return sound;
    }

    static float[] Swallows()
    {
        float[] sound = Empty(1.7f);
        // Twice his jaws behind the seam, and then down.
        foreach (float at in new[] { 0f, 0.27f })
        {
            TurnSound.Snap(sound, at, "Deep break 9", (int)R(0f, 2.99f), 0.14f, 0.8f, 0.5f);
            Burst(sound, at, 300f, 0.8f, 45f, 0.6f);
        }
        Lay(sound, 0.6f, "Slime 3", 0f, 0.35f, 0.55f, t => 0.5f * Hump(t));
        Glide(sound, 0.66f, 165f, 78f, 0.16f, 15f, 0.9f);
        Glide(sound, 0.84f, 96f, 58f, 0.2f, 11f, 0.7f);
        Air(sound, 1.05f, 0.6f, false, 0.45f);
        return sound;
    }

    // ---- What he gives

    // Out of a drawer, and laid down: something soft in cloth with a hard piece in it.
    static float[] GivesPart()
    {
        float[] sound = Empty(1.2f);
        Lay(sound, 0f, "Cloth lands 2", 0f, 0.4f, 0.7f, t => 0.8f * (1f - t));
        Thud(sound, 0.05f, 105f, 20f, 0.9f);
        Ring(sound, 0.05f, 340f, 22f, 0.2f);
        Bone(sound, 0.13f, 330f, 0.35f);
        Keys(sound, 0.15f, 0.45f, 12, t => 0.5f * (1f - t));
        return sound;
    }

    static void Bone(float[] sound, float at, float tone, float size) => TurnSound.Bone(sound, at, tone, size);

    static float[] GivesCoins()
    {
        float[] sound = Empty(1.7f);
        float at = 0f;
        for (int k = 0; k < 13; k++, at += R(0.02f, 0.075f))
        {
            float tone = R(3300f, 4900f), size = R(0.25f, 0.6f);
            Ring(sound, at, tone, R(11f, 22f), 0.5f * size);
            Ring(sound, at, tone * 1.52f, R(18f, 30f), 0.3f * size);
            Burst(sound, at, 900f, 1f, 120f, 0.4f * size);
        }
        // The last one turns on its edge until it lies.
        for (int k = 0; k < 14; k++) Ring(sound, 0.75f + 0.42f * (1f - Mathf.Pow(0.84f, k)), 3900f, 34f, 0.16f * (1f - k / 15f));
        return sound;
    }

    // A key in a lock that is somewhere else: in, round, and far away it goes open.
    static float[] GivesDoor()
    {
        float[] sound = Empty(1.9f);
        for (int k = 0; k < 4; k++) Iron(sound, k * 0.035f, R(1800f, 2600f), 70f, 0.2f);
        Rub(sound, 0.2f, 0.32f, Hinge, t => (60f + 50f * t, Hump(t)), 1.5f, 0.5f);
        Iron(sound, 0.56f, 760f, 20f, 0.8f);
        Thud(sound, 0.56f, 120f, 22f, 0.8f);
        Iron(sound, 0.63f, 1240f, 34f, 0.35f);
        Lay(sound, 0.85f, "Door creaks", 0.1f, 0.95f, 0.75f, t => 0.3f * Hump(t));
        return sound;
    }

    // One long breath, and everything lies down with it.
    static float[] GivesCalm()
    {
        float[] sound = Empty(3f);
        Air(sound, 0f, 0.7f, true, 0.5f);
        Air(sound, 0.8f, 2.1f, false, 1f);
        Groan(sound, 0.85f, 1.9f, t => 49f - 8f * t, 0.4f);
        Keys(sound, 0.9f, 1.4f, 9, t => 0.22f * (1f - t));
        return sound;
    }

    static float[] Points()
    {
        float[] sound = Empty(1.5f);
        Lay(sound, 0f, "Cloth " + (int)R(1f, 4.99f), 0f, 0.5f, 0.6f, t => 0.4f * Hump(t));
        Stretch(sound, 0f, 0.6f, 34f, 0.85f, 1.1f);
        Keys(sound, 0.05f, 0.8f, 34, t => t < 0.6f ? 0.8f * t / 0.6f : 1f - t);
        return sound;
    }
}
