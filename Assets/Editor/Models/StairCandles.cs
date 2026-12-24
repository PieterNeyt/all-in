using UnityEngine;
using static Stonework;

// The way up: candles along both railings of the great stairs. The clock does not put them out, so the way home can always be seen.
// In the space of the hall itself.
public static class StairCandles
{
    public const string Name = "Stair candles";
    const float Foot = 12.5f, Going = 9.5f / 24f, Rise = 5.4f / 24f;

    static readonly Paint Wax = Paint.Of("#8f8168", 0.35f), Warm = Paint.Of("#c8772e", 0.35f, 0f, 1.1f), Flame = Paint.Of("#ff8420", 0.4f, 0f, 3f);

    public static GameObject Build()
    {
        Seed(19);
        var model = new Model(Name);
        var s = new Sculpt();
        foreach (float side in Sides)
            for (int step = 1; step < 24; step += 2)
                for (int i = 0; i < 1 + step / 2 % 3; i++)
                {
                    float z = Foot + (step + 0.38f + 0.2f * i) * Going;
                    // Behind the edge of what one bumps into.
                    Candle(s, V(side * (Hall.HalfWidth(z) - 0.17f - 0.05f * (i % 2)), (step + 1) * Rise - 0.012f, z), R(0.1f, 0.34f), R(0.028f, 0.04f));
                }
        model.Part("Candles", null, Vector3.zero, s);
        return model.Save();
    }

    // Warm at the top, where the light comes through the wax.
    public static void Candle(Sculpt s, Vector3 foot, float high, float thick)
    {
        s.Lathe(Wax, foot, Vector3.up, 7, H(thick * 2f, 0f), H(thick * 1.15f, 0.014f), H(thick, high * 0.6f));
        s.Lathe(Warm, foot, Vector3.up, 7, H(thick, high * 0.6f), H(thick * 0.92f, high), H(0f, high - 0.008f));
        s.Lathe(Flame, foot + Vector3.up * high, Vector3.up, 6, H(0f, 0.004f), H(0.02f, 0.03f), H(0.013f, 0.07f), H(0f, 0.125f));
    }
}
