using UnityEditor;
using UnityEngine;
using static SoundKit;

// A pan that is walked into. The others of its row follow by themselves.
public static class PanSound
{
    [MenuItem("Hotel/Parts/Pan sounds")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Pan clangs", 0.85f, () => InRoom(Clang(), 2.6f, 1.6f, 0.25f));
        return batch.Report;
    }

    // Copper on iron, and then the hook that rattles on the rail.
    static float[] Clang()
    {
        float[] sound = Empty(1.9f);
        float tone = R(290f, 520f), at = 0.11f;
        Iron(sound, 0.002f, tone, 3.2f, 1f);
        Iron(sound, 0.004f, tone * 2.37f, 6f, 0.4f);
        for (int i = 0; i < 6; i++)
        {
            Iron(sound, at, R(1500f, 2300f), 28f, 0.3f / (1f + i));
            at += R(0.1f, 0.16f);
        }
        return sound;
    }
}
