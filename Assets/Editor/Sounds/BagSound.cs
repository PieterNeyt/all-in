using UnityEditor;
using UnityEngine;
using static SoundKit;

// Something heavy goes into the bag: the cloth opens, it lands, the cloth closes over it. Recordings (Recorded, all CC0, see Recorded/LICENCES.md).
public static class BagSound
{
    [MenuItem("Hotel/Night/Bag sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Bag rustles", 0.4f, () => InRoom(Rustle(), 1.2f, 0.5f, 0.08f));
        return batch.Report;
    }

    static float[] Rustle()
    {
        float[] sound = Empty(1.1f), cloth = TurnSound.Read($"Cloth rubbed {(int)R(1f, 2.99f)}"), lands = TurnSound.Read($"Cloth lands {(int)R(1f, 3.99f)}");
        float speed = R(0.75f, 0.9f), heavy = R(0.62f, 0.72f), at = R(0.24f, 0.3f);
        TurnSound.Lay(sound, 0f, cloth, R(0.05f, 0.15f), 0.4f, _ => speed, t => 0.45f * Hump(t));
        TurnSound.Lay(sound, at, lands, 0f, 0.5f, _ => heavy, _ => 1f);
        Burst(sound, at, 75f, 0.6f, 26f, 0.6f);
        TurnSound.Lay(sound, at + 0.1f, cloth, R(0.4f, 0.5f), 0.65f, _ => speed, t => 0.5f * (1f - t));
        return sound;
    }
}
