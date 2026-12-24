using System;

// The seconds in which he stands in the hall, apart from the scene.
public static class StareRules
{
    // Black, then he stands dead still, then he walks to the planks; what is left is for DemonWorm.
    public const float Shut = 0.15f, Open = 0.35f, Still = 2.3f, Leaves = Open + Still, Stops = NightRules.StareLength - 4.3f;
    const float Starting = 0.3f;

    // How much of the black there is.
    public static float Black(float since) => since < Shut ? since / Shut : Math.Clamp((Open - since) / (Open - Shut), 0f, 1f);

    // From 0 to 1 along his way: at full speed after the first moment, until the last one.
    public static float Along(float since)
    {
        float takes = Stops - Leaves, t = Math.Clamp(since - Leaves, 0f, takes), left = takes - t, all = takes - Starting;
        return t < Starting ? t * t / (2f * Starting) / all : left < Starting ? 1f - left * left / (2f * Starting) / all : (t - Starting / 2f) / all;
    }
}
