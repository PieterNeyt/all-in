using System.Linq;
using UnityEngine;

// A hat box, the last jam of the house, and what hangs over your eyes when somebody sits on you. All stand on their origin.
public static class CarryModels
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // 0.24 high, so that nobody alone reaches what stands on top of it on the clock.
    public const float BoxHigh = 0.24f;

    public static GameObject HatBox()
    {
        var model = new Model("Hat box");
        var s = new Sculpt();
        Paint paper = Paint.Of("#3f5c55", 0.25f).With(Pattern.Leather, "#2c423d", 2f), lid = Paint.Of("#c9b88f", 0.25f), ribbon = Paint.Of("#7a1a22", 0.35f);
        s.Lathe(paper, Vector3.zero, Vector3.up, 40, new Vector2(0f, 0f), new Vector2(0.17f, 0f), new Vector2(0.172f, 0.17f));
        s.Lathe(lid, V(0f, 0.165f, 0f), Vector3.up, 40, new Vector2(0.17f, 0f), new Vector2(0.181f, 0f), new Vector2(0.181f, 0.065f), new Vector2(0.174f, BoxHigh - 0.165f), new Vector2(0f, BoxHigh - 0.165f));
        foreach (Vector3 way in new[] { Vector3.right, Vector3.forward }) s.Tube(ribbon, new[] { way * 0.174f, way * 0.176f + V(0f, 0.16f, 0f), way * 0.184f + V(0f, 0.17f, 0f), way * 0.184f + V(0f, 0.228f, 0f) }, _ => 0.006f, 8);
        model.Part("Box", null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject Jam()
    {
        var model = new Model("Jam");
        var s = new Sculpt();
        Paint glass = Paint.Of("#6e0f1a", 0.9f), cloth = Paint.Of("#d8cfb6", 0.15f), label = Paint.Of("#e6dcc0", 0.2f), string_ = Paint.Of("#7a5a30", 0.2f);
        s.Lathe(glass, Vector3.zero, Vector3.up, 32, new Vector2(0f, 0f), new Vector2(0.046f, 0f), new Vector2(0.052f, 0.008f), new Vector2(0.052f, 0.088f), new Vector2(0.041f, 0.104f), new Vector2(0.041f, 0.112f));
        // A cloth over the lid, tied with a string.
        s.Lathe(cloth, V(0f, 0.096f, 0f), Vector3.up, 32, new Vector2(0.062f, 0f), new Vector2(0.045f, 0.014f), new Vector2(0.046f, 0.03f), new Vector2(0f, 0.036f));
        s.Tube(string_, Enumerable.Range(0, 25).Select(i => V(Mathf.Cos(i / 12f * Mathf.PI) * 0.0465f, 0.11f, Mathf.Sin(i / 12f * Mathf.PI) * 0.0465f)).ToArray(), _ => 0.0022f, 6);
        s.Sheet(label, (r, c) =>
        {
            float a = Mathf.Lerp(-0.62f, 0.62f, c);
            Vector3 way = V(Mathf.Sin(a), 0f, -Mathf.Cos(a));
            return (way * 0.0528f + V(0f, Mathf.Lerp(0.025f, 0.07f, r), 0f), way);
        }, 2, 13);
        model.Part("Jar", null, Vector3.zero, s);
        return model.Save();
    }

    // Seen from the eye, looking along z: the hem of a coat, and a knee on both sides.
    public static GameObject Hem()
    {
        var model = new Model("Coat over the eyes");
        var s = new Sculpt();
        Paint coat = Paint.Of("#1b1a22", 0.1f), lining = Paint.Of("#2c2430", 0.12f);
        Vector3 Edge(float t) => V(Mathf.Lerp(-0.26f, 0.26f, t), 0.064f + 0.012f * Mathf.Cos((t - 0.5f) * 2f * Mathf.PI) + 0.003f * Mathf.Sin(t * 41f), 0.15f);
        s.Sheet(coat, (r, c) => (Edge(c) + V(0f, 0.12f * r, -0.03f * r), Vector3.back), 3, 41);
        s.Tube(lining, Enumerable.Range(0, 41).Select(i => Edge(i / 40f)).ToArray(), _ => 0.0035f, 8);
        model.Part("Hem", null, Vector3.zero, s);
        return model.Save();
    }
}
