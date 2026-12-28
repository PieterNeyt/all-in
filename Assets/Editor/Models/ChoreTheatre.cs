using System.Linq;
using UnityEngine;
using static Stonework;

// For the two tasks of the theatre: a little stage with a marionette and her shadow, and three pieces of scenery on a foot.
public static class ChoreTheatre
{
    public const string Booth = "Chore puppet booth", Puppet = "Chore marionette", Shadow = "Chore puppet shadow", Cross = "Chore puppet cross";
    // Of the marionette.
    public const string Hip = "Hip", Head = "Head", Arm = "Arm ", Leg = "Leg ", Shin = "Shin ", Tie = "Tie ";
    public static readonly string[] Flats = { "Chore scenery moon", "Chore scenery tower", "Chore scenery tree" };
    // The floor of the little stage, where her shadow is beside and behind her, and the middle of every piece of scenery.
    public const float BoothHigh = 0.65f;
    public static readonly Vector3 ShadowAt = new Vector3(0.41f, 0f, 0.165f);
    public static readonly float[] Middles = { 1.05f, 1.1f, 1f };

    static readonly Paint Oak = Paint.Of("#4a3020", 0.2f).With(Pattern.Wood, "#1f120a", 1f), Dark = Paint.Of("#1c110b", 0.15f).With(Pattern.Wood, "#0c0704", 1f), Velvet = Paint.Of("#5a1016", 0.1f).With(Pattern.Cloth, "#2a0609", 1f), Paper = Paint.Of("#d8a45c", 0f, 0f, 1.1f), Black = Paint.Of("#060403", 0f), Limewood = Paint.Of("#b08a5a", 0.3f).With(Pattern.Wood, "#7a5a34", 0.8f), Worn = Paint.Of("#6a1f1f", 0.1f).With(Pattern.Cloth, "#35100f", 1.4f), Ochre = Paint.Of("#8a6a34", 0.1f).With(Pattern.Cloth, "#4a381a", 1.4f),
        Canvas = Paint.Of("#6b5a44", 0.05f).With(Pattern.Cloth, "#3a3024", 1f), MoonCloth = Paint.Of("#c2b486", 0.05f).With(Pattern.Cloth, "#8a7d58", 1f), Night = Paint.Of("#222b4a", 0.05f).With(Pattern.Cloth, "#131a30", 1f), Wall = Paint.Of("#55504a", 0.05f).With(Pattern.Stone, "#2d2a27", 1f), Roof = Paint.Of("#5a2020", 0.05f), Lit = Paint.Of("#b98a3c", 0.05f), Leaf = Paint.Of("#2f3a22", 0.05f).With(Pattern.Cloth, "#182012", 1f), Trunk = Paint.Of("#3a2a1e", 0.05f);

    public static GameObject[] All() => new[] { BoothModel(), FigureModel(Puppet, false), FigureModel(Shadow, true), CrossModel(), MoonModel(), TowerModel(), TreeModel() };

    // ---- The marionette

    // Origin on the floor; the stage is 0.8 higher, and whoever plays stands at -z.
    static GameObject BoothModel()
    {
        var model = new Model(Booth);
        var s = new Sculpt();
        const float half = 0.46f, front = -0.2f, back = 0.22f, top = BoothHigh + 0.66f;
        Joinery.Board(s, Oak, -half, half, BoothHigh - 0.035f, BoothHigh, front, back);
        foreach (float side in Sides)
        {
            foreach (float z in new[] { front + 0.04f, back - 0.03f }) s.Beam(Dark, V(side * (half - 0.04f), 0f, z), V(side * (half - 0.04f), BoothHigh - 0.03f, z), 0.022f, 0.022f);
            s.Beam(Oak, V(side * half, BoothHigh, back), V(side * half, top, back), 0.02f, 0.016f);
        }
        s.Beam(Oak, V(-half - 0.03f, top, back), V(half + 0.03f, top, back), 0.024f, 0.018f);
        s.Beam(Dark, V(-half + 0.04f, 0.2f, back - 0.03f), V(half - 0.04f, 0.2f, back - 0.03f), 0.016f, 0.016f);
        // A skirt before the legs.
        HallFurniture.Soft(s, Velvet, 2, 20, (r, c) => V(Mathf.Lerp(half, -half, c), BoothHigh - 0.03f - 0.32f * r, front - 0.006f - 0.012f * (1f + Mathf.Sin(c * 44f)) * (0.4f + r)), (r, c) => Mathf.Lerp(0.6f, 1.1f, 0.5f + 0.5f * Mathf.Sin(c * 44f)));
        model.Part("Booth", null, Vector3.zero, s);
        s = new Sculpt();
        foreach (float face in Sides) Flat(s, face < 0f ? Paper : Paper.Times(0.7f), V(0f, 0f, face), V(-half, BoothHigh, back - 0.004f), V(half, BoothHigh, back - 0.004f), V(half, top, back - 0.004f), V(-half, top, back - 0.004f));
        model.Part("Paper", null, Vector3.zero, s);
        return model.Save();
    }

    // Origin on her stage, her back to -z. Limewood without a face; her shadow has the same joints.
    static GameObject FigureModel(string name, bool isShadow)
    {
        Paint Of(Paint paint) => isShadow ? Black : paint;
        var model = new Model(name);
        Transform hip = model.Joint(Hip, null, V(0f, PuppetFigure.HipHigh, 0f));
        var s = new Sculpt();
        s.Lathe(Of(Worn), V(0f, -0.022f, 0f), Vector3.up, 8, H(0f, 0f), H(0.032f, 0.004f), H(0.024f, 0.045f), H(0.036f, 0.11f), H(0.03f, 0.145f), H(0.012f, 0.155f), H(0f, 0.156f));
        // A skirt in points, in two colours.
        for (int i = 0; i < 8; i++)
        {
            Quaternion a = Quaternion.Euler(0f, i * 45f, 0f), b = Quaternion.Euler(0f, (i + 1f) * 45f, 0f);
            Vector3 low = Quaternion.Euler(0f, (i + 0.5f) * 45f, 0f) * V(0f, -0.045f, 0.058f), way = Quaternion.Euler(0f, (i + 0.5f) * 45f, 0f) * V(0f, 0.4f, 1f);
            Flat(s, Of(i % 2 == 0 ? Ochre : Worn), way, a * V(0f, 0.02f, 0.029f), b * V(0f, 0.02f, 0.029f), low);
            Flat(s, Of(Dark), -way, a * V(0f, 0.02f, 0.029f), b * V(0f, 0.02f, 0.029f), low);
        }
        model.Part("Body", hip, Vector3.zero, s);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Transform arm = model.Joint(Arm + i, hip, V(side * 0.04f, 0.118f, 0f)), leg = model.Joint(Leg + i, hip, V(side * 0.018f, -0.014f, 0f)), shin = model.Joint(Shin + i, leg, V(0f, -0.088f, 0f));
            s = new Sculpt();
            Lean.Cord(s, Of(i == 0 ? Ochre : Worn), new[] { Vector3.zero, V(0f, -0.05f, 0f), V(0f, -0.1f, 0f) }, t => Mathf.Lerp(0.0125f, 0.0165f, t), 6);
            DrugParts.Egg(s, Of(Limewood), V(0f, -0.118f, 0f), V(0.0105f, 0.018f, 0.007f), null, 4, 6);
            model.Part("Sleeve", arm, Vector3.zero, s);
            model.Joint(Tie + (1 + i), arm, V(0f, -0.108f, 0f));
            s = new Sculpt();
            Lean.Cord(s, Of(i == 0 ? Worn : Ochre), new[] { Vector3.zero, V(0f, -0.045f, 0f), V(0f, -0.088f, 0f) }, t => Mathf.Lerp(0.016f, 0.0115f, t), 6);
            model.Part("Thigh", leg, Vector3.zero, s);
            model.Joint(Tie + (3 + i), leg, V(0f, -0.082f, 0.011f));
            s = new Sculpt();
            Lean.Cord(s, Of(Limewood), new[] { Vector3.zero, V(0f, -0.04f, 0f), V(0f, -0.078f, 0f) }, t => Mathf.Lerp(0.0105f, 0.008f, t), 6);
            // A shoe that curls up.
            Lean.Cord(s, Of(Dark), new[] { V(0f, -0.088f, -0.014f), V(0f, -0.09f, 0.018f), V(0f, -0.078f, 0.042f), V(0f, -0.062f, 0.044f) }, t => Mathf.Lerp(0.0125f, 0.003f, t), 5);
            model.Part("Shank", shin, Vector3.zero, s);
        }
        Transform head = model.Joint(Head, hip, V(0f, 0.142f, 0f));
        s = new Sculpt();
        s.Lathe(Of(Limewood), Vector3.zero, Vector3.up, 6, H(0.0085f, -0.012f), H(0.0085f, 0.014f));
        DrugParts.Egg(s, Of(Limewood), V(0f, 0.044f, 0f), V(0.029f, 0.036f, 0.031f), null, 7, 10);
        foreach (float side in Sides)
        {
            Lean.Cord(s, Of(side < 0f ? Ochre : Worn), new[] { V(side * 0.008f, 0.068f, -0.003f), V(side * 0.036f, 0.095f, 0f), V(side * 0.068f, 0.082f, 0.004f), V(side * 0.078f, 0.052f, 0.006f) }, t => Mathf.Lerp(0.027f, 0.004f, t), 6);
            DrugParts.Egg(s, Of(ThroneRoom.Gold), V(side * 0.079f, 0.045f, 0.006f), Vector3.one * 0.008f, null, 3, 5);
        }
        model.Part("Skull", head, Vector3.zero, s);
        model.Joint(Tie + 0, head, V(0f, 0.09f, 0f));
        return model.Save();
    }

    // Held in the middle, along z. The strings go down from its ends.
    static GameObject CrossModel()
    {
        var model = new Model(Cross);
        var s = new Sculpt();
        s.Beam(Oak, V(0f, 0.008f, -0.17f), V(0f, 0.008f, 0.05f), 0.011f, 0.008f);
        s.Beam(Oak, V(-0.18f, 0.02f, 0f), V(0.18f, 0.02f, 0f), 0.009f, 0.006f);
        s.Beam(Oak, V(-0.07f, 0.02f, -0.12f), V(0.07f, 0.02f, -0.12f), 0.008f, 0.005f);
        model.Part("Cross", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- The scenery. Origin on the floor, painted on the side of -z, and tips over around its foot.

    static GameObject Scenery(int which, System.Action<Sculpt> paint)
    {
        var model = new Model(Flats[which]);
        var s = new Sculpt();
        paint(s);
        foreach (float side in Sides)
        {
            s.Beam(Dark, V(side * 0.2f, 0.02f, 0.03f), V(side * 0.2f, Middles[which], 0.03f), 0.018f, 0.014f);
            s.Beam(Dark, V(side * 0.2f, 0.02f, 0.03f), V(side * 0.2f, 0.02f, 0.38f), 0.018f, 0.018f);
            s.Beam(Dark, V(side * 0.2f, 0.03f, 0.37f), V(side * 0.2f, 0.62f, 0.035f), 0.014f, 0.014f);
        }
        s.Beam(Dark, V(-0.26f, 0.03f, 0.03f), V(0.26f, 0.03f, 0.03f), 0.022f, 0.022f);
        model.Part("Scenery", null, Vector3.zero, s);
        return model.Save();
    }

    // A board of that shape: painted before, bare behind. Without its edge, which is as thin as the wood.
    static void Board(Sculpt s, Paint paint, params Vector2[] corners)
    {
        Flat(s, paint, Vector3.back, corners.Select(p => V(p.x, p.y, 0f)).ToArray());
        Flat(s, Canvas.Times(0.6f), Vector3.forward, corners.Select(p => V(p.x, p.y, 0.012f)).ToArray());
    }

    static void On(Sculpt s, Paint paint, int layer, params Vector2[] corners) => Flat(s, paint, Vector3.back, corners.Select(p => V(p.x, p.y, -0.003f * layer)).ToArray());

    static Vector2[] Round(Vector2 middle, float size, int corners, float from = 0f, float to = 360f) => Enumerable.Range(0, corners).Select(i => Mathf.Lerp(from, to, i / (to - from < 360f ? corners - 1f : corners)) * Mathf.Deg2Rad).Select(a => middle + size * H(Mathf.Cos(a), Mathf.Sin(a))).ToArray();

    // The moon on a cloud.
    static GameObject MoonModel() => Scenery(0, s =>
    {
        Board(s, Night, H(-0.5f, 0.04f), H(0.5f, 0.04f), H(0.56f, 0.3f), H(0.42f, 0.52f), H(-0.38f, 0.56f), H(-0.56f, 0.32f));
        Board(s, Night.Times(1.4f), Round(H(-0.2f, 0.52f), 0.24f, 9, 0f, 180f));
        Board(s, Night.Times(1.4f), Round(H(0.22f, 0.5f), 0.2f, 9, 0f, 180f));
        Board(s, MoonCloth, Round(H(0f, 1.25f), 0.52f, 20));
        foreach ((float x, float y, float size) in new[] { (-0.2f, 1.42f, 0.09f), (0.16f, 1.12f, 0.12f), (-0.12f, 1.02f, 0.06f), (0.24f, 1.48f, 0.05f) }) On(s, MoonCloth.Times(0.7f), 1, Round(H(x, y), size, 9));
    });

    // A tower with a lit window.
    static GameObject TowerModel() => Scenery(1, s =>
    {
        Board(s, Wall, H(-0.36f, 0.04f), H(0.36f, 0.04f), H(0.3f, 1.4f), H(-0.3f, 1.4f));
        Board(s, Wall.Times(1.15f), H(-0.38f, 1.4f), H(0.38f, 1.4f), H(0.38f, 1.55f), H(-0.38f, 1.55f));
        Board(s, Roof, H(-0.42f, 1.55f), H(0.42f, 1.55f), H(0f, 2.12f));
        On(s, Lit, 1, H(-0.08f, 0.95f), H(0.08f, 0.95f), H(0.08f, 1.14f), H(0f, 1.24f), H(-0.08f, 1.14f));
        On(s, Dark, 1, H(-0.13f, 0.04f), H(0.13f, 0.04f), H(0.13f, 0.4f), H(0f, 0.54f), H(-0.13f, 0.4f));
        foreach ((float x, float y) in new[] { (-0.22f, 0.7f), (0.2f, 0.62f), (0.18f, 1.28f), (-0.18f, 1.25f), (-0.24f, 0.3f), (0.24f, 0.24f) }) On(s, Wall.Times(0.65f), 1, H(x - 0.06f, y), H(x + 0.06f, y), H(x + 0.06f, y + 0.05f), H(x - 0.06f, y + 0.05f));
    });

    static GameObject TreeModel() => Scenery(2, s =>
    {
        Board(s, Trunk, H(-0.17f, 0.04f), H(0.17f, 0.04f), H(0.09f, 0.4f), H(0.08f, 0.8f), H(-0.08f, 0.8f), H(-0.09f, 0.4f));
        foreach ((float low, float high, float wide, float light) in new[] { (0.68f, 1.25f, 0.56f, 0.8f), (1.02f, 1.58f, 0.45f, 1f), (1.36f, 1.92f, 0.32f, 1.2f) }) Board(s, Leaf.Times(light), H(-wide, low), H(-wide * 0.4f, low - 0.05f), H(wide * 0.3f, low - 0.06f), H(wide, low + 0.01f), H(0f, high));
        // A knothole.
        On(s, Dark, 1, Round(H(0.01f, 0.5f), 0.045f, 8));
    });
}
