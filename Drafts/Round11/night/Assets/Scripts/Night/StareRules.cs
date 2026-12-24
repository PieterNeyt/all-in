using System;

// The five seconds in which he stands in the hall, apart from the scene.
public static class StareRules
{
    // Black, then he stands dead still, then he is gone within what is left.
    public const float Shut = 0.15f, Open = 0.35f, Still = 3f, Leaves = Open + Still, Gone = NightRules.StareLength;
    const float Starting = 0.3f;

    // How much of the black there is.
    public static float Black(float since) => since < Shut ? since / Shut : Math.Clamp((Open - since) / (Open - Shut), 0f, 1f);

    // From 0 to 1 along his way: at full speed after the first moment.
    public static float Along(float since)
    {
        float t = Math.Clamp(since - Leaves, 0f, Gone - Leaves), all = Gone - Leaves - Starting / 2f;
        return (t < Starting ? t * t / (2f * Starting) : t - Starting / 2f) / all;
    }
}
