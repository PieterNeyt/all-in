using UnityEngine;

// How the whole picture grows stranger through a trip. The acts add to it.
public static class TripMood
{
    // Seconds before the first act that it begins, and before the ending that it is at its strongest and lets go.
    const float Comes = 4f, Goes = 1.5f;

    public static TripLook At(float seconds, float ending)
    {
        float much = Much(seconds, ending);
        // The picture itself only comes loose once the colours are there: walking has to stay possible.
        float loose = Mathf.InverseLerp(0.25f, 1f, much);
        return new TripLook { Breath = 0.1f * much, Melt = 0.3f * much * much, Color = Mathf.Sqrt(much), Trails = 0.7f * loose, Split = 0.8f * loose, Swirl = 0.6f * loose * loose };
    }

    // Slow at first. Nothing of it in the silence of the ending.
    static float Much(float seconds, float ending)
    {
        float from = TripRules.Quiet - Comes, top = ending - Goes;
        return Mathf.Pow(Mathf.InverseLerp(from, top, seconds), 1.2f) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(top, ending, seconds));
    }
}
