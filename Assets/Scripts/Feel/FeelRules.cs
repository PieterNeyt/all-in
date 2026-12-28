using UnityEngine;

// How much the castle feels him, without a scene. It only says that he is near and how near about, never where he is going.
public static class FeelRules
{
    // In metres that he has to walk to the thing: from where on it answers at 19:00 and at midnight, and from where on it cannot be more. What a shut door counts for.
    public const float ReachEarly = 6f, ReachLate = 9f, Whole = 2f, ShutDoor = 2f;
    public const float Early = 0.55f;
    // Nobody sees less than this.
    public const float Least = 0.04f;

    public static float Reach(float danger) => Mathf.Lerp(ReachEarly, ReachLate, danger);

    // From 0 to 1.
    public static float Strength(float metres, float danger)
    {
        float near = Mathf.InverseLerp(Reach(danger), Whole, metres);
        // Rises early: it has to be read before he is there.
        float strength = near * (2f - near) * Mathf.Lerp(Early, 1f, danger);
        return strength < Least ? 0f : strength;
    }
}
