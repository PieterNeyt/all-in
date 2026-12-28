using UnityEngine;

// Whoever wants the eyes of the player, the least important first.
public enum Claim { Lesson, Plan, Hint, Prompt, News, Asked, Note, Speech }

// There is one thing to read at a time. Whoever has words asks every frame; the most important one gets the eyes and the others wait
// with their clock standing still. Speech goes first, because it does not come back.
public static class Reading
{
    static readonly int[] asked = new int[System.Enum.GetValues(typeof(Claim)).Length];

    public static bool May(Claim what)
    {
        asked[(int)what] = Time.frameCount;
        for (int i = (int)what + 1; i < asked.Length; i++) if (asked[i] > 0 && Time.frameCount - asked[i] <= 1) return false;
        return true;
    }

    public static bool IsSpeech => asked[(int)Claim.Speech] > 0 && Time.frameCount - asked[(int)Claim.Speech] <= 1;

    // The editor can keep statics between two games.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => System.Array.Clear(asked, 0, asked.Length);
}
