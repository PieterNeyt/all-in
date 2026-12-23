using UnityEngine;
using static SoundKit;

// The van that gives up on the way home. The rest of what is heard there is in NightSound.
public static class EndingSound
{
    [UnityEditor.MenuItem("Hotel/Ending/Sounds")]
    public static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Van coughs", 0.36f, () => InRoom(Coughs(), 2.6f, 0.6f, 0.06f));
        return batch.Report;
    }

    // One stroke of an old engine: a soft blow with loose metal around it.
    static void Stroke(float[] sound, float at, float size)
    {
        Thud(sound, at, R(52f, 60f), 34f, size);
        Burst(sound, at, R(180f, 260f), 1.2f, 60f, 0.5f * size);
        if (R(0f, 1f) < 0.4f) Burst(sound, at + 0.006f, R(1500f, 2300f), 5f, 130f, 0.12f * size);
    }

    static float[] Coughs()
    {
        float[] sound = Empty(2.2f);
        foreach ((float at, float size) in new[] { (0f, 0.8f), (0.09f, 0.4f), (0.42f, 1f), (0.5f, 0.5f), (0.62f, 0.3f), (1.1f, 0.6f), (1.45f, 0.3f) }) Stroke(sound, at, size);
        // What is loose in the back.
        Iron(sound, 0.45f, 930f, 30f, 0.12f);
        Hiss(sound, 1.2f, 0.9f, t => (2600f - 1500f * t, 1.5f, 0.1f * (1f - t)));
        return sound;
    }
}
