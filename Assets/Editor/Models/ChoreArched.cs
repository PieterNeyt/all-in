using UnityEngine;
using static ChoreParts;
using static Stonework;

// For the task of the arched corridor: candle stands and a taper.
public static class ChoreArched
{
    public const string Stand = "Chore candle stand", Taper = "Chore taper", Hatch = "Chore draught hatch";
    public const float WickHigh = 1.262f, TaperLong = 0.26f;

    static readonly Paint Tip = Paint.Of("#ff9a40", 0.3f, 0f, 2.4f);

    public static GameObject[] All() => new[] { StandModel(), TaperModel(), HatchModel() };

    static GameObject StandModel()
    {
        var model = new Model(Stand);
        var s = new Sculpt();
        for (int i = 0; i < 3; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 60f + i * 120f, 0f) * Vector3.forward;
            s.Tube(Iron, new[] { Vector3.up * 0.2f, way * 0.05f + Vector3.up * 0.17f, way * 0.11f + Vector3.up * 0.075f, way * 0.165f + Vector3.up * 0.018f, way * 0.2f + Vector3.up * 0.022f, way * 0.2f + Vector3.up * 0.045f }, t => 0.0095f, 8);
        }
        s.Lathe(Iron, V(0f, 0.17f, 0f), Vector3.up, 14, H(0.012f, 0f), H(0.022f, 0.015f), H(0.011f, 0.04f), H(0.01f, 0.36f), H(0.024f, 0.385f), H(0.024f, 0.395f), H(0.01f, 0.42f), H(0.009f, 0.8f), H(0.03f, 0.835f), H(0.092f, 0.855f), H(0.098f, 0.872f), H(0.093f, 0.872f), H(0.085f, 0.862f), H(0f, 0.86f));
        // Wax of many evenings over the edge of the dish.
        for (int i = 0; i < 7; i++)
        {
            float a = i * 0.93f, low = 0.05f + 0.11f * Own(V(i, 0f, 0f), 221);
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
            s.Tube(Castle.Wax, new[] { way * 0.06f + Vector3.up * 1.037f, way * 0.096f + Vector3.up * 1.045f, way * 0.1f + Vector3.up * 1.02f, way * 0.099f + Vector3.up * (1.02f - low) }, t => 0.007f + 0.003f * Mathf.Sin(t * 5f), 7);
        }
        HallFurniture.Candle(s, V(0f, 1.03f, 0f), 0.225f, 0.034f, 5);
        model.Part("Stand", null, Vector3.zero, s);
        Transform wick = model.Joint("Wick", null, V(0f, WickHigh, 0f));
        var flame = new Sculpt();
        HallFurniture.Flame(flame, Vector3.zero);
        model.Part("Flame", wick, Vector3.zero, flame);
        return model.Save();
    }

    // Flat on the wall, that looks to +z, and behind it only dark. The leaf hangs on its -x side.
    static GameObject HatchModel()
    {
        var model = new Model(Hatch);
        const float half = 0.17f, high = 0.21f, thick = 0.035f;
        var s = new Sculpt();
        s.Box(Paint.Of("#050506", 0.02f), V(0f, 0f, 0.004f), V(half, high, 0.004f), 0f);
        foreach (float side in Sides)
        {
            s.Box(Castle.Wood, V(side * (half + 0.02f), 0f, thick / 2f), V(0.022f, high + 0.042f, thick / 2f), 0.004f);
            s.Box(Castle.Wood, V(0f, side * (high + 0.02f), thick / 2f), V(half, 0.022f, thick / 2f), 0.004f);
        }
        model.Part("Frame", null, Vector3.zero, s);
        Transform hinge = model.Joint("Leaf", null, V(-half, 0f, thick));
        var leaf = new Sculpt();
        for (int i = 0; i < 3; i++) leaf.Box(Castle.Wood.Times(1.1f - i * 0.12f), V(half * (1f + 2f * i) / 3f, 0f, 0.009f), V(half / 3f - 0.002f, high - 0.004f, 0.009f), 0.003f);
        foreach (float side in Sides) leaf.Box(Iron, V(half * 0.8f, side * high * 0.6f, 0.02f), V(half * 0.8f, 0.014f, 0.003f), 0.002f);
        Ironwork.Hoop(leaf, Iron, V(half * 1.75f, 0f, 0.028f), Vector3.forward, 0.026f, 0.004f, 14, 5);
        model.Part("Boards", hinge, Vector3.zero, leaf);
        return model.Save();
    }

    // The hand has it at the origin; it glows at the tip.
    static GameObject TaperModel()
    {
        var model = new Model(Taper);
        var s = new Sculpt();
        s.Tube(Castle.Wax, new[] { V(0f, -0.07f, 0f), V(0f, 0.08f, 0.002f), V(0.002f, TaperLong - 0.012f, 0f) }, t => Mathf.Lerp(0.0075f, 0.005f, t), 9);
        s.Lathe(Tip, V(0f, TaperLong - 0.014f, 0f), Vector3.up, 8, H(0.0025f, 0f), H(0.007f, 0.01f), H(0.005f, 0.03f), H(0.0005f, 0.05f));
        model.Part("Taper", null, Vector3.zero, s);
        return model.Save();
    }
}
