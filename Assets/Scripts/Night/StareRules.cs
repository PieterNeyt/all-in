using System;

// The seconds of the first look, apart from the scene.
public static class StareRules
{
    // The view comes through the door, he stands dead still while his smile grows too wide, then he walks to the planks; what is left is for DemonWorm.
    public const float Comes = 0.9f, Smiles = 1.2f, Grown = 2.5f, Leaves = 3.2f, Stops = NightRules.StareLength - 4.3f;
    const float Starting = 0.3f;

    // From 0 to 1 along his way: at full speed after the first moment, until the last one.
    public static float Along(float since)
    {
        float takes = Stops - Leaves, t = Math.Clamp(since - Leaves, 0f, takes), left = takes - t, all = takes - Starting;
        return t < Starting ? t * t / (2f * Starting) / all : left < Starting ? 1f - left * left / (2f * Starting) / all : (t - Starting / 2f) / all;
    }
}
