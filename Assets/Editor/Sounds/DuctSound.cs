using UnityEditor;
using UnityEngine;
using static SoundKit;

// The secret ducts: how they open, somebody on hands and knees, and what does not want him to stay. Where they are heard: DuctEnd, CrawlPose, Ducts.
public static class DuctSound
{
    [MenuItem("Hotel/Night/Duct sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        int step = 0;
        batch.Four("Crawl", 0.4f, () => InRoom(Crawls(step++), 0.75f, 0.6f, 0.16f));
        batch.Short("Passage pushes", 0.6f, () => InRoom(Pushes(), 1.6f, 0.9f, 0.2f));
        batch.Short("Secret back", 0.5f, () => InRoom(Back(), 1.5f, 0.8f, 0.14f));
        batch.Short("Secret grate", 0.4f, () => InRoom(Opens(true), 1.4f, 0.9f, 0.14f));
        batch.Short("Secret painting", 0.4f, () => InRoom(Opens(false), 1.4f, 0.7f, 0.1f));
        batch.Short("Secret hatch", 0.45f, () => InRoom(Lifts(), 1.4f, 0.7f, 0.1f));
        return batch.Report;
    }

    static void Lay(float[] sound, float at, string name, float speed, float size, float length) => TurnSound.Lay(sound, at, TurnSound.Read(name), 0f, length, _ => speed, t => size * (1f - t * t));

    // A palm, a knee, and the cloth that is dragged along.
    static float[] Crawls(int step)
    {
        float[] sound = Empty(0.7f);
        Lay(sound, 0f, $"Scuff {1 + step % 8}", 0.8f, 0.6f, 0.3f);
        Lay(sound, 0.05f, $"Cloth rubbed {1 + step % 2}", 0.9f, 0.7f, 0.4f);
        Lay(sound, 0.24f, $"Boot soft {1 + step % 8}", 0.8f, 0.5f, 0.3f);
        Lay(sound, 0.27f, $"Scuff {1 + (step + 3) % 8}", 0.65f, 0.7f, 0.34f);
        return sound;
    }

    // Something large breathes out behind him, and its feet drag over the boards.
    static float[] Pushes()
    {
        float[] sound = Empty(1.7f);
        Hiss(sound, 0f, 1.1f, t => (Mathf.Lerp(900f, 420f, t), 1.2f, 0.9f * Hump(t)));
        HookSound.Voice(sound, 0.1f, 0.9f, 1f, t => (Mathf.Lerp(74f, 52f, t), 0.6f, 0.8f * Hump(t)));
        Drag(sound, 0.35f, 0.8f, 340f, 0.9f, Hump, 0.8f);
        Thud(sound, 0.3f, 70f, 14f, 1f);
        return sound;
    }

    // Boards that hung there for a hundred years: they stick, give, turn and knock against the wall.
    static float[] Back()
    {
        float[] sound = Empty(1.25f);
        Thud(sound, 0f, 120f, 26f, 0.6f);
        Rub(sound, 0.05f, 0.8f, Plank, t => (14f + 34f * Hump(t), Hump(t)), 1f, 0.75f);
        Drag(sound, 0.1f, 0.7f, 420f, 0.7f, Hump, 0.5f);
        Thud(sound, 0.88f, 95f, 20f, 0.7f);
        return sound;
    }

    static float[] Opens(bool isIron)
    {
        float[] sound = Empty(0.9f);
        if (isIron) Iron(sound, 0f, 620f, 26f, 0.5f);
        Rub(sound, 0.03f, 0.5f, isIron ? Hinge : Plank, t => (25f + 50f * Hump(t), Hump(t)), 1f, 0.65f);
        Drag(sound, 0.05f, 0.45f, isIron ? 900f : 520f, 0.7f, Hump, 0.4f);
        return sound;
    }

    static float[] Lifts()
    {
        float[] sound = Empty(0.9f);
        Lay(sound, 0f, "Cloth lands 1", 0.8f, 0.6f, 0.4f);
        Rub(sound, 0.05f, 0.45f, Plank, t => (18f + 35f * Hump(t), Hump(t)), 0.7f, 0.7f);
        Thud(sound, 0.5f, 105f, 22f, 0.6f);
        return sound;
    }
}
