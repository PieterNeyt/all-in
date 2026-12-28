using UnityEditor;
using UnityEngine;
using static SoundKit;

// The horn of the car before the door, heard from inside: a recording (Recorded, CC0, see Recorded/LICENCES.md), twice, dull from the wood in between.
public static class CarSound
{
    [MenuItem("Hotel/Night/Car horn")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Car horn", 0.7f, () => InRoom(Horn(), 1.6f, 1.4f, 0.2f));
        return batch.Report;
    }

    static float[] Horn()
    {
        float[] sound = Empty(1f), horn = TurnSound.Read("Horn of a car");
        foreach ((float at, float length) in new[] { (0f, 0.26f), (0.36f, 0.4f) }) TurnSound.Lay(sound, at, horn, 0f, length, _ => 0.86f, _ => 1f);
        Filter wood = new Filter(), door = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            wood.Pass(sound[i], 850f, 0.7f);
            door.Pass(wood.Low, 1100f, 0.7f);
            sound[i] = door.Low;
        }
        return sound;
    }
}
