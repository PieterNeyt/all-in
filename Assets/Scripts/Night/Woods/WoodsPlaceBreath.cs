using UnityEngine;

// How the woods breathe: all of them together, but it begins at the man in the tree and runs outwards from him.
public static class WoodsPlaceBreath
{
    // Seconds: in, out, and then nothing for a moment. How many metres it runs in a second.
    const float In = 1.8f, Out = 2.2f, Wait = 1.2f, Runs = 50f;
    // The first breath, right after the silence, and how much faster they go when they chase.
    const float First = 1.9f, Panic = 2.6f;
    // Until it has come from the man to the mouth.
    const float Comes = 124f / Runs;

    static float clock;

    // Once a frame, by WoodsPlaceTrees. The first one reaches the mouth when the silence is over, and it stops halfway in the hush.
    public static void Run(WoodsMoment now)
    {
        if (now.Stage == WoodsStage.Throat || now.Stage == WoodsStage.Silence && now.Since < WoodsTimes.FirstBreath - Comes) clock = 0f;
        else if (now.Stage != WoodsStage.Hush) clock += now.Delta * (now.Stage == WoodsStage.Chase ? Panic : 1f);
    }

    // 0 is empty and 1 is full, for something at this place in the woods.
    public static float At(Vector3 place)
    {
        float late = clock - Vector2.Distance(new Vector2(place.x, place.z), new Vector2(WoodsMap.Trunk.x, WoodsMap.Trunk.z)) / Runs, t = Mathf.Repeat(late, In + Out + Wait);
        if (late <= 0f) return 0f;
        float full = t < In ? Mathf.SmoothStep(0f, 1f, t / In) : Mathf.SmoothStep(1f, 0f, (t - In) / Out);
        return full * (late < In + Out ? First : 1f);
    }
}
