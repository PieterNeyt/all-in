using UnityEngine;

// The luggage trolley of the night porter: a carpeted deck on four small wheels, with a brass rail around it. x is the way it goes. The sizes are those of BombBody, whose hands hold the rail.
public static class TrolleyModel
{
    public const string Name = "Luggage trolley", Wheel = "Wheel";
    // Height of what stands on it.
    public const float Deck = 0.24f;
    const float Radius = 0.1f, Bar = 0.017f, Bend = 0.12f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static GameObject Build()
    {
        Paint brass = Paint.Of("#9c7a35", 0.62f, 0.85f).With(Pattern.Metal, "#5e4519", 9f), iron = Paint.Of("#2b2826", 0.35f, 0.7f), rubber = Paint.Of("#1b1a19", 0.2f), wood = Paint.Of("#3b2416", 0.35f).With(Pattern.Wood, "#25150c", 5f), carpet = Paint.Of("#5a1418", 0.05f).With(Pattern.Cloth, "#3d0c10", 30f);
        var model = new Model(Name);
        var s = new Sculpt();
        float x = BombBody.RailLong - 0.04f, z = BombBody.RailWide - 0.03f, high = BombBody.RailHigh;
        s.Box(wood, V(0f, Deck - 0.045f, 0f), V(x, 0.025f, z), 0.012f, null, 1);
        s.Box(carpet, V(0f, Deck - 0.012f, 0f), V(x - 0.04f, 0.012f, z - 0.04f), 0.008f, null, 1);
        // The rail lies outside the deck, and its four posts come up through the corners.
        float along = BombBody.RailLong, wide = BombBody.RailWide;
        foreach (float side in new[] { -1f, 1f })
        {
            s.Tube(brass, Bar, 8, V(-along + Bend, high, side * wide), V(along - Bend, high, side * wide));
            s.Tube(brass, Bar, 8, V(side * along, high, -wide + Bend), V(side * along, high, wide - Bend));
            foreach (float end in new[] { -1f, 1f })
            {
                Vector3 corner = V(end * along, high, side * wide);
                s.Tube(brass, Bar, 8, corner - V(end * Bend, 0f, 0f), corner - V(end * Bend * 0.3f, 0f, side * Bend * 0.3f), corner - V(0f, 0f, side * Bend));
                Vector3 foot = V(end * (x - 0.05f), Deck, side * (z - 0.05f));
                s.Tube(brass, Bar * 1.15f, 8, foot, foot + V(0f, high - Deck - 0.2f, 0f), corner - V(end * Bend * 0.45f, 0f, side * Bend * 0.45f));
                s.Lathe(brass, foot, Vector3.up, 10, new Vector2(0.045f, 0f), new Vector2(0.045f, 0.012f), new Vector2(0.022f, 0.03f), new Vector2(0.022f, 0.05f));
                // The fork.
                Vector3 hub = V(end * BombBody.WheelAt, Radius, side * (z - 0.09f));
                s.Beam(iron, hub + V(0f, 0f, 0.035f), hub + V(0f, Deck - 0.07f - Radius, 0.035f), 0.03f, 0.008f);
                s.Beam(iron, hub - V(0f, 0f, 0.035f), hub + V(0f, Deck - 0.07f - Radius, -0.035f), 0.03f, 0.008f);
            }
        }
        model.Part("Frame", null, Vector3.zero, s);
        foreach (float side in new[] { -1f, 1f }) foreach (float end in new[] { -1f, 1f })
        {
            var wheel = new Sculpt();
            wheel.Lathe(rubber, V(0f, 0f, -0.02f), Vector3.forward, 16, new Vector2(0.06f, 0f), new Vector2(Radius, 0.004f), new Vector2(Radius, 0.036f), new Vector2(0.06f, 0.04f));
            wheel.Lathe(iron, V(0f, 0f, -0.026f), Vector3.forward, 10, new Vector2(0f, 0f), new Vector2(0.026f, 0f), new Vector2(0.03f, 0.008f), new Vector2(0.03f, 0.044f), new Vector2(0.026f, 0.052f), new Vector2(0f, 0.052f));
            for (int i = 0; i < 3; i++) wheel.Beam(iron, Quaternion.Euler(0f, 0f, i * 60f) * V(-0.07f, 0f, 0f), Quaternion.Euler(0f, 0f, i * 60f) * V(0.07f, 0f, 0f), 0.014f, 0.02f);
            model.Part(Wheel, null, V(end * BombBody.WheelAt, Radius, side * (z - 0.09f)), wheel);
        }
        return model.Save();
    }
}
