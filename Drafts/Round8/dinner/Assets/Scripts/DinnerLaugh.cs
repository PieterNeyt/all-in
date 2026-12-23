using UnityEngine;

// The laugh of the host in numbers: the sound (VillainSound) and his body (DinnerNight) both follow it.
public static class DinnerLaugh
{
    public struct Ha { public float At, Length, Pitch, Loud; }

    // From the first chuckle until it stops dead.
    public const float Length = 7.1f;
    public const float Gasps = 3.85f;

    // Three behind his hand, a few that he cannot hold in, then he does not hold in anything.
    public static readonly Ha[] All =
    {
        H(0f, 0.13f, 128f, 0.1f), H(0.24f, 0.12f, 122f, 0.12f), H(0.46f, 0.12f, 116f, 0.09f),
        H(1.15f, 0.13f, 132f, 0.16f), H(1.36f, 0.13f, 138f, 0.2f), H(1.57f, 0.13f, 142f, 0.22f), H(1.78f, 0.13f, 136f, 0.2f),
        H(2.2f, 0.14f, 150f, 0.32f), H(2.39f, 0.14f, 162f, 0.38f), H(2.58f, 0.14f, 175f, 0.45f), H(2.77f, 0.14f, 188f, 0.52f), H(2.96f, 0.14f, 202f, 0.6f), H(3.15f, 0.14f, 216f, 0.68f), H(3.34f, 0.15f, 230f, 0.76f), H(3.53f, 0.17f, 246f, 0.84f),
        H(4.3f, 0.85f, 262f, 1f),
        H(5.25f, 0.24f, 236f, 1f), H(5.56f, 0.24f, 220f, 1f), H(5.87f, 0.25f, 204f, 1f), H(6.18f, 0.26f, 188f, 1f), H(6.5f, 0.55f, 170f, 1f),
    };

    // After a mistake, behind the door: which part of the laugh, longer every time, and after how long.
    public const float Answers = 1.1f, Knocks = 0.55f;

    public static (int first, int last, float length) Behind(int mistakes)
    {
        (int first, int last) = mistakes == 1 ? (0, 2) : mistakes == 2 ? (3, 10) : (7, 20);
        return (first, last, All[last].At + All[last].Length - All[first].At + (mistakes == 1 ? Knocks : 0f));
    }

    static Ha H(float at, float length, float pitch, float loud) => new Ha { At = at, Length = length, Pitch = pitch, Loud = loud };

    // How much of him laughs along, from 0 to 1: goes up slowly and is gone at once.
    public static float Strength(float t) => t < 0f || t >= Length ? 0f : Mathf.Lerp(0.08f, 1f, Mathf.SmoothStep(0f, 1f, (t - 1.1f) / 3.2f));

    // One beat for every ha: 1 when it comes out, 0 when it is over.
    public static float Beat(float t)
    {
        float beat = 0f;
        foreach (Ha ha in All) if (t >= ha.At && t < ha.At + ha.Length + 0.06f) beat = Mathf.Max(beat, ha.Loud * Mathf.Clamp01(1f - (t - ha.At) / (ha.Length + 0.06f)));
        return beat;
    }
}
