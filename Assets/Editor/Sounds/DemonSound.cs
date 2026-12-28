using UnityEditor;
using UnityEngine;
using static SoundKit;

// What he sounds like: his scream, his breath, his feet, his horns and what he says when he sees you.
public static class DemonSound
{
    // The loudest twentieth of a second of a step, the same on every floor.
    const float Loud = 0.16f;

    [MenuItem("Hotel/Night/Demon sounds")]
    static void Again() => Debug.Log(Make("Demon screams", "Demon breath", "Demon step", "Demon horns", "Demon growls", "Demon step wood", "Demon step stone", "Demon step carpet", "Demon step tiles", "Demon step water", "Demon step blood", "Gerald step"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Demon screams", 0.92f, () => InRoom(Screams(), 1.9f, 0.9f, 0.1f));
        batch.Short("Demon breath", 0.5f, () => Breath());
        batch.Four("Demon step", 0.75f, () => InRoom(Step(), 0.9f, 1.1f, 0.14f));
        void Floor(string name, float echo, float wet, System.Action<float[]> lay) => batch.Even("Demon step " + name, 4, Loud, i =>
        {
            float[] sound = Empty(1f);
            Foot(sound);
            lay(sound);
            // Every other foot he drags after him, and its nail ticks behind it.
            if (i % 2 == 0) Trails(sound, name);
            return InRoom(sound, 1.3f, echo, wet);
        });
        Floor("wood", 0.9f, 0.1f, s => { StepSound.Lay(s, 0f, "Boot wood", Which(8), 0.75f, 6000f, 3.2f); Burst(s, 0f, R(260f, 330f), 3f, 26f, 1.6f); Burst(s, 0f, R(900f, 1200f), 2f, 34f, 9f); Rub(s, R(0.06f, 0.12f), R(0.32f, 0.45f), Plank, t => (22f + 46f * Hump(t), 0.55f * Hump(t)), R(0.95f, 1.2f), 3f); });
        Floor("stone", 1.2f, 0.16f, s => { StepSound.Lay(s, 0f, "Boot stone", Which(8), 0.6f, 3600f, 0.8f); Nails(s, 1.2f); });
        Floor("carpet", 0.5f, 0.03f, s => StepSound.Lay(s, 0f, "Boot soft", Which(8), 0.6f, 700f, 1.1f));
        Floor("tiles", 1.7f, 0.24f, s => { StepSound.Lay(s, 0f, "Boot stone", Which(8), 0.72f, 6500f, 0.6f); Nails(s, 2f); });
        Floor("water", 1.2f, 0.14f, s => StepSound.Lay(s, 0.01f, "Splash 7", 0, R(0.48f, 0.6f), 4200f, 1.3f, 0.7f));
        Floor("blood", 0.7f, 0.08f, s => StepSound.Lay(s, 0.01f, "Shoe mud", 0, R(0.42f, 0.55f), 3400f, 1.4f, 0.6f));
        // What Gerald weighs more than the demon, under the step of the floor: the boards and the stone give way, and what is loose in the room shivers.
        batch.Even("Gerald step", 4, Loud * 1.3f, i => InRoom(Weight(), 1.8f, 1.6f, 0.2f));
        batch.Short("Demon horns", 0.85f, () => InRoom(Horns(), 2f, 1.2f, 0.16f));
        batch.Short("Demon growls", 0.7f, () => InRoom(Growl(), 2.4f, 1.3f, 0.18f));
        return batch.Report;
    }

    // A throat: a rough tone that breaks, through the shape of an open mouth.
    public static void Throat(float[] sound, float low, float rough, float size)
    {
        Filter first = new Filter(), second = new Filter(), third = new Filter();
        float turn = R(0f, 1f), under = R(0f, 1f), torn = 0f, wait = 0f;
        for (int i = 0; i < sound.Length; i++)
        {
            float s = i / (float)Rate, t = s / 1.25f;
            if (--wait <= 0f) (torn, wait) = (R(-1f, 1f), R(0.002f, 0.009f) * Rate);
            float tone = low * (0.75f + 0.5f * Mathf.Clamp01(s * 9f) - 0.35f * t * t) * (1f + 0.09f * rough * torn + 0.03f * Mathf.Sin(Circle * 27f * s));
            turn = (turn + tone / Rate) % 1f;
            under = (under + tone * 0.5f / Rate) % 1f;
            float raw = (turn * 2f - 1f) * (0.6f + 0.4f * Mathf.Sign(under - 0.5f)) + rough * 0.6f * R(-1f, 1f);
            first.Pass(raw, Mathf.Lerp(620f, 980f, Mathf.Clamp01(s * 8f)), 4f);
            second.Pass(raw, 1650f - 250f * t, 5f);
            third.Pass(raw, 3100f, 4f);
            float now = Mathf.Clamp01(s * 180f) * Mathf.Clamp01((1.25f - s) * 9f);
            sound[i] += (first.Band * 1.1f + second.Band * 0.9f + third.Band * 0.7f + first.Low * 0.25f) * now * size;
        }
    }

    static float[] Screams()
    {
        float[] sound = Empty(1.3f);
        Throat(sound, 118f, 0.8f, 0.9f);
        Throat(sound, 431f, 0.5f, 0.75f);
        Throat(sound, 611f, 0.9f, 0.5f);
        Throat(sound, 905f, 0.3f, 0.45f);
        Hiss(sound, 0f, 1.2f, t => (2700f - 700f * t, 0.9f, 0.9f * Mathf.Clamp01(t * 200f) * Mathf.Clamp01((1f - t) * 8f)));
        Thud(sound, 0f, 43f, 5f, 1.8f);
        Thud(sound, 0.004f, 88f, 9f, 1.2f);
        // Pressed together, so that it is loud and cannot clip.
        for (int i = 0; i < sound.Length; i++) sound[i] = sound[i] * 1.7f / (1f + Mathf.Abs(sound[i] * 1.7f));
        return sound;
    }

    // In and out once, and silent at both ends, so that it goes round without a click.
    static Track Breath()
    {
        const float length = 3.4f;
        float[] sound = Empty(length);
        Hiss(sound, 0.05f, 1.3f, t => (700f + 500f * t, 1.5f, 0.45f * Hump(t)));
        Hiss(sound, 1.55f, 1.75f, t => (520f - 230f * t, 1.3f, 0.9f * Mathf.Sqrt(Hump(t))));
        // Something wet lies loose in there.
        Rub(sound, 1.6f, 1.45f, new[] { (150f, 5f, 1f), (330f, 6f, 0.7f), (720f, 5f, 0.35f) }, t => (34f - 14f * t, 0.7f * Hump(t)), 1f, 0.8f);
        var track = new Track(length);
        track.Add(0f, sound, 1f);
        return track;
    }

    // Bone that bends, gives way twice, and skin that tears after it.
    static float[] Horns()
    {
        float[] sound = Empty(1.5f);
        Rub(sound, 0f, 0.5f, Plank, t => (18f + 60f * t, 0.3f + 0.7f * t), 1.5f, 0.7f);
        foreach ((float at, float loud) in new[] { (0.46f, 1f), (0.52f, 0.5f), (0.79f, 1.2f), (0.83f, 0.6f), (0.9f, 0.35f) })
        {
            Burst(sound, at, R(900f, 1300f), 1.1f, 70f, 2.2f * loud);
            Burst(sound, at + 0.004f, R(2300f, 3100f), 1.4f, 120f, 1.4f * loud);
            Thud(sound, at, R(80f, 100f), 22f, 0.8f * loud);
        }
        Hiss(sound, 0.82f, 0.55f, t => (1500f + 1400f * t, 1.1f, 0.8f * (1f - t) * (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(t * 70f)))));
        return sound;
    }

    // Deep in the chest, with single beats in it.
    static float[] Growl()
    {
        float[] sound = Empty(1.8f);
        Filter chest = new Filter(), throat = new Filter();
        float turn = 0f, beat = 1f;
        for (int i = 0; i < sound.Length; i++)
        {
            float s = i / (float)Rate, t = s / 1.8f;
            turn += (46f - 14f * t) * (1f + 0.12f * Mathf.Sin(Circle * 5.3f * s)) / Rate;
            if (turn >= 1f) (turn, beat) = (turn - 1f, R(0.45f, 1f));
            float raw = beat * Mathf.Exp(-turn * 7f) * (0.5f + 0.5f * R(-1f, 1f));
            chest.Pass(raw, 165f, 2.5f);
            throat.Pass(raw, 430f + 160f * Hump(t), 3f);
            sound[i] = (chest.Band + 0.8f * throat.Band + 0.15f * raw) * Mathf.Clamp01(t * 7f) * Mathf.Clamp01((1f - t) * 3f);
        }
        return sound;
    }

    static int Which(int count) => 1 + Chance.Next(count);

    // Heavy and wet, whatever he walks on: the weight, and bare skin that lets go of the floor again.
    static void Foot(float[] sound)
    {
        Thud(sound, 0f, R(37f, 43f), 12f, 0.3f);
        // Small loudspeakers have nothing lower than this.
        Thud(sound, 0f, R(84f, 98f), 16f, 0.35f);
        StepSound.Lay(sound, 0.01f, Chance.Next(2) == 0 ? "Mud 2" : "Mud 4", 0, R(0.55f, 0.7f), 2600f, 0.7f, 0.3f);
        StepSound.Lay(sound, R(0.16f, 0.22f), "Slime 9", 0, R(0.8f, 1f), 3000f, 0.3f, 0.2f);
    }

    static void Nails(float[] sound, float size)
    {
        for (int k = 0; k < 3; k++) Burst(sound, 0.03f + 0.02f * k + R(0f, 0.008f), R(1700f, 2500f), 2.5f, 90f, size);
    }

    static void Trails(float[] sound, string floor)
    {
        bool isHard = floor is "wood" or "stone" or "tiles";
        Drag(sound, 0.3f, 0.42f, isHard ? 210f : 140f, isHard ? 0.7f : 0.1f, Hump, isHard ? 0.55f : 0.4f);
        if (!isHard) return;
        Burst(sound, 0.74f, floor == "wood" ? 900f : 1900f, 3f, 80f, 0.9f);
        Burst(sound, 0.75f, floor == "wood" ? 2100f : 3400f, 4f, 140f, 0.5f);
    }

    static float[] Weight()
    {
        float[] sound = Empty(1.4f);
        Thud(sound, 0f, R(29f, 33f), 5.5f, 1.4f);
        Thud(sound, 0.012f, R(58f, 66f), 9f, 0.8f);
        Drag(sound, 0.05f, 0.5f, 95f, 0.25f, t => (1f - t) * (1f - t), 0.6f);
        for (int k = 0; k < 5; k++) Ring(sound, R(0.06f, 0.4f), R(2300f, 4100f), R(16f, 30f), 0.035f);
        return sound;
    }

    static float[] Step()
    {
        float[] sound = Empty(0.6f);
        Thud(sound, 0f, R(38f, 44f), 11f, 1.3f);
        Drag(sound, 0.03f, 0.22f, 170f, 0.5f, t => 1f - t, 0.5f);
        Hiss(sound, 0f, 0.2f, t => (2900f - 900f * t, 1.2f, 2.2f * (1f - t)));
        // The nails come after the foot.
        for (int k = 0; k < 3; k++) Burst(sound, 0.03f + 0.018f * k + R(0f, 0.008f), R(1900f, 2700f), 2.5f, 90f, 1.8f);
        return sound;
    }
}
