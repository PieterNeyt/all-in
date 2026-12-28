using System.Linq;
using UnityEditor;
using UnityEngine;
using static SoundKit;

// His scream at every full hour, from eight to twelve: first somebody who calls out at the far end of the castle, dull through all the walls, at midnight the whole demon at your ear.
// The recordings of TurnSound (CC0) and the throat of DemonSound. How loud each is played: HourRules.Loud.
public static class HourSound
{
    static string Name(int hour) => $"Hour scream {HourRules.First + hour}";

    [MenuItem("Hotel/Night/Hour screams")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        for (int i = 1; i <= HourRules.Hours; i++)
        {
            int hour = i;
            float late = (hour - 1f) / (HourRules.Hours - 1f);
            batch.Short(Name(hour), 0.95f, () => InRoom(Cry(hour), Mathf.Lerp(5.5f, 6.5f, late), Mathf.Lerp(3.6f, 2.2f, late), Mathf.Lerp(1.1f, 0.12f, late)));
        }
        return batch.Report;
    }

    public static AudioClip[] Clips() => Enumerable.Range(1, HourRules.Hours).Select(hour => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Sounds/{Name(hour)}.wav") ?? throw new System.InvalidOperationException($"Make {Name(hour)} first, with HourSound.Make.")).ToArray();

    static float[] Cry(int hour)
    {
        float late = (hour - 1f) / (HourRules.Hours - 1f), length = Mathf.Lerp(1.9f, 4.3f, late);
        float[] sound = Empty(length), beast = Empty(length + 1.6f);
        // What is left of a man in it goes higher and breaks; at midnight only its first moment.
        TurnSound.Lay(sound, 0f, TurnSound.Read("Woman screams"), 0.6f, length, t => 0.5f + 0.1f * late - 0.2f * t, t => Mathf.Lerp(1.1f, 0.8f, late) * Mathf.SmoothStep(1f, 0f, (t - Mathf.Lerp(0.5f, 0.1f, late)) / 0.5f) * (1f - late * (0.5f + 0.5f * Mathf.Sin(Circle * 61f * t * length))));
        // Every breath of the beast is lower than the one before. The later, the more of them and the closer together.
        float at = Mathf.Lerp(0.5f, 0f, late), low = Mathf.Lerp(0.72f, 1f, late), much = Mathf.Lerp(0.25f, 1f, late);
        for (; at < length; at += Mathf.Lerp(1.5f, 0.8f, late), low *= 0.9f)
        {
            float deep = low;
            TurnSound.Lay(beast, at, TurnSound.Read("Big roar"), 0.12f, 1.7f, t => (0.8f - 0.25f * t) * deep, t => 1.5f * much * Mathf.SmoothStep(0f, 1f, t * 5f));
            if (hour >= 3) TurnSound.Lay(beast, at, TurnSound.Read("Roar"), 0.25f, 1.5f, t => (0.8f - 0.25f * t) * deep, t => 1.4f * much * Mathf.SmoothStep(0f, 1f, t * 5f));
            if (hour >= 4) TurnSound.Lay(beast, at, TurnSound.Read("Beast screams"), 0.01f, 1.4f, t => (1f - 0.4f * t) * deep, t => 1.2f * much);
            if (hour < 4) continue;
            float[] throat = Empty(1.3f);
            DemonSound.Throat(throat, 88f * low, 0.9f, 0.7f * much);
            DemonSound.Throat(throat, 352f * low, 0.8f, 0.6f * much);
            for (int i = 0, first = (int)(at * Rate); i < throat.Length && first + i < beast.Length; i++) beast[first + i] += throat[i];
        }
        if (hour == HourRules.Hours) Thud(beast, 0f, 39f, 3f, 1.6f);
        // Pressed together ever harder, and the walls take what is high until he is near.
        float drive = Mathf.Lerp(0.8f, 3.2f, late * late), open = 420f * Mathf.Pow(40f, late), swells = Mathf.Lerp(0.35f, 0.01f, late);
        Filter wall = new Filter(), second = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float loud = (sound[i] + beast[i]) * drive;
            wall.Pass(loud / (1f + Mathf.Abs(loud)), open, 0.7f);
            second.Pass(wall.Low, open, 0.7f);
            sound[i] = second.Low * Mathf.Clamp01(i / (swells * Rate)) * Mathf.Clamp01((sound.Length - i) / (0.5f * Rate));
        }
        return sound;
    }
}
