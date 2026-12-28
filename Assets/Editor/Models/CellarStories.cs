using System.Linq;
using UnityEngine;
using static Stonework;
using static Ironwork;

// What the cellar is for: the wine of the house, and who it is made of. The press in the nave, the names on the barrels, and in every niche somebody who did not want to be next.
public static class CellarStories
{
    public const string Press = "Cellar press", Tasting = "Cellar tasting", NamesLeft = "Cellar names left", NamesRight = "Cellar names right", Niche = "Cellar bricked niche", Hideaway = "Cellar hideaway", Trunks = "Cellar trunks", Hoist = "Cellar hoist", Fingers = "Cellar fingers";

    static readonly Paint Timber = Paint.Of("#4b3525", 0.26f).With(Pattern.Wood, "#1a110b", 1f), Stained = Paint.Of("#3a1a16", 0.5f).With(Pattern.Wood, "#160807", 1f), Stone = Paint.Of("#6b686b", 0.34f), Rusty = Paint.Of("#5b3a2a", 0.3f, 0.35f), Black = Paint.Of("#2b2a2d", 0.45f, 0.5f).With(Pattern.Metal, "#121113", 2f), Must = Paint.Of("#23080b", 0.7f), Wine = Paint.Of("#2e050b", 0.95f), Hollow = Paint.Of("#040304", 0.02f), Chalk = Paint.Of("#8f8c80", 0.05f), Dead = Paint.Of("#6e6a58", 0.22f).With(Pattern.Skin, "#38372a", 1f), Hair = Paint.Of("#0b0908", 0.4f), Glass = Paint.Of("#39443f", 0.92f), Bottle = Paint.Of("#152019", 0.9f), Paper = Paint.Of("#8c836d", 0.03f), Ink = Paint.Of("#1a1416", 0.2f), Bright = Paint.Of("#9a7c44", 0.5f, 0.7f).With(Pattern.Metal, "#4d3b1c", 2.4f),
        Brick = Paint.Of("#6a3a2c", 0.12f), Mortar = Paint.Of("#77736a", 0.12f), Fresh = Paint.Of("#8b877c", 0.5f), Wool = Paint.Of("#4a4236", 0.03f).With(Pattern.Cloth, "#241f18", 1.2f), Stripe = Paint.Of("#5a2a26", 0.03f).With(Pattern.Cloth, "#2b1210", 1.2f), Cloth = Paint.Of("#2f3540", 0.04f).With(Pattern.Cloth, "#171a21", 1.4f), Tin = Paint.Of("#6f7073", 0.5f, 0.6f).With(Pattern.Metal, "#3a3027", 3f), Boot = Paint.Of("#251a14", 0.3f).With(Pattern.Leather, "#100a07", 3f), Rope = Paint.Of("#4a3c28", 0.03f);

    public static GameObject[] All() => new[] { PressModel(), TastingModel(), NamesModel(NamesLeft, 0, 7), NamesModel(NamesRight, 7, 6), NicheModel(), HideawayModel(), TrunksModel(), HoistModel(), FingersModel() };

    // ---- What the room asks for

    public static RoomPlan.Piece PressAt(Vector3 at, float turn) => DrugParts.Piece(Press, at, turn, new[] { DrugParts.Solid("Press", -0.82f, 0.82f, 0f, 2.6f, -0.62f, 0.62f), DrugParts.Solid("Must tub", -0.27f, 0.27f, 0f, 0.36f, 0.62f, 1.06f) });

    public static RoomPlan.Piece TastingAt(int top, Vector3 at, float turn) => DrugParts.Piece(Tasting, at, turn, new[] { DrugParts.Solid("Tasting barrel", -0.4f, 0.4f, 0f, 1.06f, -0.4f, 0.4f), DrugParts.Solid("Stool", 0.52f, 0.86f, 0f, 0.62f, -0.12f, 0.22f) },
        new RoomPlan.Loot(top, StashKind.Open, Size.Small, V(-0.02f, 1.085f, 0.26f), 25f));

    public static RoomPlan.Piece NicheAt(Vector3 at, float turn) => DrugParts.Piece(Niche, at, turn, new[] { DrugParts.Solid("Bricked niche", -0.62f, 0.62f, 0f, 1.95f, -0.07f, 0.1f), DrugParts.Solid("Mortar tub", -0.27f, 0.07f, 0f, 0.26f, 0.45f, 0.79f), DrugParts.Solid("Bricks", 0.2f, 0.46f, 0f, 0.26f, 0.35f, 0.62f) });

    public static RoomPlan.Piece HideawayAt(Vector3 at, float turn) => DrugParts.Piece(Hideaway, at, turn, new[] { DrugParts.Solid("Rubble", -0.42f, 0.42f, 0f, 0.6f, 0f, 0.3f) });

    public static RoomPlan.Piece TrunksAt(int top, Vector3 at, float turn) => DrugParts.Piece(Trunks, at, turn, new[] { DrugParts.Solid("Trunks", -1.05f, -0.12f, 0f, 1.2f, 0f, 0.42f), DrugParts.Solid("Trunks", -0.12f, 0.62f, 0f, 0.78f, 0f, 0.42f), DrugParts.Solid("Trunks", 0.62f, 1.12f, 0f, 0.52f, 0f, 0.42f) },
        new RoomPlan.Loot(top, StashKind.Open, Size.Medium, V(0.25f, 0.785f, 0.2f), 10f));

    // ---- Shapes

    static Vector3[] Line(int count, params Vector3[] path) => Curve(count, t => Flesh.Bent(path, t));

    static void Lettered(Sculpt s, Paint paint, string text, WallFace f, float u, float v, float d, float high, float thick) => Write(s, paint, text, f.At(u, v, d), f.Out, f.Up, high, thick);

    static void Stem(Sculpt s, Vector3 foot, Vector3 up, float full)
    {
        s.Lathe(Glass, foot, up, 22, H(0f, 0f), H(0.034f, 0f), H(0.033f, 0.004f), H(0.006f, 0.01f), H(0.005f, 0.08f), H(0.014f, 0.086f), H(0.036f, 0.112f), H(0.04f, 0.14f), H(0.032f, 0.19f), H(0.03f, 0.19f), H(0.037f, 0.14f), H(0.03f, 0.11f));
        if (full > 0f) s.Lathe(Wine, foot, up, 22, H(0.034f, 0.11f), H(0.038f, 0.11f + full), H(0f, 0.11f + full));
    }

    // Two halves of leather around a dark opening, the toes along +z.
    static void Shoe(Sculpt s, Vector3 at, Quaternion turn)
    {
        s.Box(Hollow.Times(3f), at + turn * V(0f, 0.01f, 0.02f), V(0.041f, 0.01f, 0.135f), 0.03f, turn, 3);
        s.Box(Hollow.Times(3f), at + turn * V(0f, 0.004f, -0.085f), V(0.036f, 0.014f, 0.035f), 0.012f, turn, 2);
        DrugParts.Egg(s, Boot, at + turn * V(0f, 0.04f, 0.075f), V(0.042f, 0.036f, 0.082f), turn, 8, 14);
        DrugParts.Egg(s, Boot, at + turn * V(0f, 0.052f, -0.045f), V(0.038f, 0.052f, 0.068f), turn, 8, 14);
    }

    // ---- The press

    // Origin on the floor in the middle; the must runs out along +z. Oak, and a screw that two people turn.
    static GameObject PressModel()
    {
        Seed(2201);
        var model = new Model(Press);
        var s = new Sculpt();
        s.Lathe(Stone.Times(0.6f), Vector3.zero, Vector3.up, 44, H(0.62f, 0f), H(0.62f, 0.15f), H(0.59f, 0.19f), H(0.545f, 0.19f), H(0.53f, 0.13f), H(0.47f, 0.13f), H(0.46f, 0.2f), H(0f, 0.2f));
        s.Lathe(Wine, Vector3.zero, Vector3.up, 44, H(0.536f, 0.152f), H(0.464f, 0.152f));
        // The lip it runs over.
        s.Box(Stone.Times(0.55f), V(0f, 0.115f, 0.66f), V(0.1f, 0.035f, 0.11f), 0.02f, Quaternion.Euler(8f, 0f, 0f), 2);
        s.Sheet(Wine, (r, c) => (V((c - 0.5f) * 0.09f * (1f - 0.5f * r), 0.158f - 0.02f * r - 0.16f * Mathf.Pow(Mathf.Max(0f, r - 0.55f) / 0.45f, 2f), Mathf.Lerp(0.52f, 0.81f, Mathf.Sqrt(r))), V((c - 0.5f) * 0.6f, 1f - r, r).normalized), 12, 6);

        // Two posts with a foot, and a head that has bent a little over the years.
        foreach (float side in Sides)
        {
            float x = side * 0.7f;
            s.Box(Timber, V(x, 0.06f, 0f), V(0.09f, 0.06f, 0.56f), 0.02f, null, 2);
            s.Box(Timber.Times(1.1f), V(x, 1.22f, 0f), V(0.08f, 1.12f, 0.1f), 0.018f, null, 2);
            foreach (float z in Sides) s.Beam(Timber.Times(0.85f), V(x, 0.1f, z * 0.46f), V(x, 0.62f, z * 0.08f), 0.035f, 0.045f);
            foreach (float y in new[] { 0.2f, 2.02f }) { s.Box(Black, V(x, y, 0f), V(0.085f, 0.028f, 0.105f), 0.006f, null, 1); foreach (float z in Sides) Rivet(s, Rusty, V(x + side * 0.086f, y, z * 0.06f), Vector3.right * side, 0.014f); }
        }
        s.Box(Timber.Times(1.05f), V(0f, 2.24f, 0f), V(0.84f, 0.13f, 0.14f), 0.03f, null, 3);
        foreach (float x in new[] { -0.7f, 0.7f }) { s.Box(Black, V(x, 2.24f, 0f), V(0.03f, 0.136f, 0.146f), 0.006f, null, 1); }
        s.Lathe(Black, V(0f, 2.09f, 0f), Vector3.up, 26, H(0f, 0f), H(0.13f, 0f), H(0.13f, 0.03f), H(0f, 0.03f));

        // The screw: a core and a thread that winds around it.
        const float from = 1.42f, to = 2.92f;
        s.Lathe(Black, V(0f, 1.1f, 0f), Vector3.up, 20, H(0f, 0f), H(0.05f, 0f), H(0.05f, 1.8f), H(0f, 1.82f));
        s.Tube(Tin.Times(0.7f), Curve(210, t => { float a = t * 2f * Mathf.PI * 17f; return V(Mathf.Cos(a) * 0.053f, Mathf.Lerp(from + 0.06f, to - 0.04f, t), Mathf.Sin(a) * 0.053f); }), _ => 0.013f, 5);
        s.Lathe(Rusty, V(0f, 1.3f, 0f), Vector3.up, 24, H(0f, 0f), H(0.1f, 0f), H(0.115f, 0.03f), H(0.115f, 0.13f), H(0.09f, 0.17f), H(0f, 0.17f));
        // The bar is worn thin where hands were.
        Quaternion bar = Quaternion.Euler(0f, 24f, 0f);
        s.Tube(Timber.Times(1.25f), Curve(14, t => V(0f, 1.38f, 0f) + bar * V((t - 0.5f) * 1.5f, 0.012f * Mathf.Sin(t * Mathf.PI), 0f)), t => 0.033f - 0.006f * Mathf.Pow(Mathf.Abs(2f * t - 1f), 2f), 10);

        // The basket: staves with a finger between them, and two hoops.
        const int staves = 26;
        const float low = 0.21f, high = 0.98f, size = 0.415f;
        s.Lathe(Must, Vector3.zero, Vector3.up, 32, H(size - 0.045f, low), H(size - 0.04f, 0.84f), H(0f, 0.86f));
        for (int i = 0; i < staves; i++)
        {
            Quaternion way = Quaternion.Euler(0f, (i + 0.5f) * 360f / staves, 0f);
            s.Box((i % 5 == 1 ? Stained : Timber).Times(R(0.85f, 1.2f)), way * V(0f, 0f, size - 0.012f) + Vector3.up * ((low + high) / 2f + R(-0.006f, 0.006f)), V(0.037f, (high - low) / 2f, 0.013f), 0.007f, way, 1);
        }
        foreach (float y in new[] { 0.3f, 0.86f }) s.Lathe(Rusty, Vector3.up * y, Vector3.up, 48, H(size, -0.024f), H(size + 0.009f, -0.022f), H(size + 0.009f, 0.022f), H(size, 0.024f));
        // The lid it is pressed with is not down yet.
        s.Lathe(Timber.Times(0.9f), V(0f, 0.95f, 0f), Vector3.up, 32, H(0f, 0f), H(0.36f, 0f), H(0.36f, 0.05f), H(0f, 0.05f));
        foreach (float z in Sides) s.Box(Timber.Times(1.1f), V(0f, 1.05f, z * 0.17f), V(0.3f, 0.05f, 0.05f), 0.014f, null, 2);
        s.Box(Timber.Times(1.15f), V(0f, 1.15f, 0f), V(0.09f, 0.05f, 0.25f), 0.014f, null, 2);
        for (int i = 0; i < 15; i++)
        {
            Quaternion way = Quaternion.Euler(0f, R(0f, 360f), 0f);
            float top = R(0.35f, 0.8f), far = R(0.1f, top - 0.22f);
            s.Tube(Wine, new[] { way * V(0f, top, size - 0.026f), way * V(0f, top - far * 0.5f, size - 0.021f), way * V(0f, top - far, size - 0.022f) }, t => Mathf.Lerp(0.003f, 0.007f, t), 5);
        }
        model.Part("Press", null, Vector3.zero, s);

        // What came out between the staves are not grapes: a sleeve with a hand, and further round the toe of a shoe.
        var rest = new Sculpt();
        Quaternion gap = Quaternion.Euler(0f, 24f * 360f / staves, 0f);
        Vector3 root = gap * V(0f, 0.6f, size - 0.04f), wrist = gap * V(0.01f, 0.54f, size + 0.09f);
        Flesh.Cord(rest, Cloth, 8, 14, t => Vector3.Lerp(root, wrist, t), (t, c) => (0.031f + 0.012f * t) * (1f + 0.1f * Mathf.Sin(c * 8f * Mathf.PI)), Vector3.up, (at, n, t, c) => Cloth.Color * (0.75f + 0.25f * Mathf.Sin(c * 8f * Mathf.PI)));
        Lean.Cord(rest, Dead, new[] { wrist - gap * V(0f, 0f, 0.02f), wrist + gap * V(0.003f, -0.02f, 0.035f) }, _ => 0.021f, 10);
        DrugParts.Hand(rest, Dead, wrist + gap * V(0.003f, -0.02f, 0.03f), gap * V(0.05f, -0.8f, 0.6f), gap * V(0f, -0.5f, -0.8f), 0.45f, 1f);
        Quaternion other = Quaternion.Euler(0f, 5f * 360f / staves, 0f);
        Shoe(rest, other * V(0f, 0.33f, size - 0.06f), other * Quaternion.Euler(-14f, 0f, 78f));
        model.Part("Rest", null, Vector3.zero, rest);

        // Half a barrel catches it.
        var tub = new Sculpt();
        Vector3 at0 = V(0f, 0f, 0.84f);
        const int planks = 18;
        for (int i = 0; i < planks; i++)
        {
            float a0 = i * 2f * Mathf.PI / planks, a1 = (i + 1f) * 2f * Mathf.PI / planks;
            Paint paint = Timber.Times(R(0.8f, 1.2f));
            Vector3 On(float a, float far, float y) => at0 + V(Mathf.Cos(a) * far, y, Mathf.Sin(a) * far);
            tub.Sheet(paint, (r, c) => { float a = Mathf.Lerp(a0, a1, c); return (On(a, Mathf.Lerp(0.2f, 0.232f, r) - (c == 0f || c == 1f ? 0.005f : 0f), r * 0.3f), V(Mathf.Cos(a), -0.1f, Mathf.Sin(a)).normalized); }, 2, 4);
            tub.Sheet(Stained, (r, c) => { float a = Mathf.Lerp(a0, a1, c); return (On(a, 0.212f, 0.14f + r * 0.16f), -V(Mathf.Cos(a), 0f, Mathf.Sin(a))); }, 2, 3);
            Flat(tub, paint, Vector3.up, On(a0, 0.232f, 0.3f), On(a1, 0.232f, 0.3f), On(a1, 0.212f, 0.3f), On(a0, 0.212f, 0.3f));
        }
        foreach (float y in new[] { 0.06f, 0.23f }) Hoop(tub, Rusty, at0 + Vector3.up * y, Vector3.up, 0.203f + y * 0.107f, 0.007f, 32, 6);
        tub.Lathe(Wine, at0, Vector3.up, 28, H(0.213f, 0.2f), H(0f, 0.2f));
        tub.Tube(Tin, Line(10, at0 + V(-0.05f, 0.18f, -0.02f), at0 + V(-0.13f, 0.32f, 0.02f), at0 + V(-0.24f, 0.46f, 0.06f), at0 + V(-0.27f, 0.45f, 0.075f)), _ => 0.006f, 6);
        // It was full more than once: from here to the ditch the floor is dark.
        tub.Sheet(Wine.Times(0.7f), (r, c) => { float wide = 0.1f + 0.05f * Mathf.Sin(r * 9f) + 0.09f * (1f - r); return (V((c * 2f - 1f) * wide + 0.05f * Mathf.Sin(r * 5f), 0.006f, 0.98f + r * 0.33f), Vector3.up); }, 9, 4);
        Puddle(tub, Wine.Times(0.7f), at0 + V(0.02f, 0.005f, 0.02f), 0.34f, 0.9f);
        model.Part("Tub", null, Vector3.zero, tub);
        return model.Save();
    }

    // ---- The tasting

    // Origin on the floor below the barrel. Three glasses, a bottle and what the house says about it.
    static GameObject TastingModel()
    {
        Seed(2202);
        Cellar.random = new System.Random(2202);
        var model = new Model(Tasting);
        var cask = new Sculpt();
        Cellar.Cask(cask, 0.38f, 1f, 22, 0.06f, 0.22f, 0.78f, 0.94f);
        model.Part("Cask", null, V(0f, 0.5f, 0f), Spare.Rough(cask), Quaternion.Euler(-90f, 0f, 0f));
        var s = new Sculpt();
        const float top = 1.05f;
        s.Lathe(Timber.Times(1.1f), V(0f, top - 0.045f, 0f), Vector3.up, 44, H(0f, 0f), H(0.4f, 0f), H(0.41f, 0.012f), H(0.41f, 0.035f), H(0.4f, 0.045f), H(0f, 0.045f));
        for (int i = 0; i < 5; i++) { float x = -0.27f + i * 0.135f, z = Mathf.Sqrt(0.395f * 0.395f - x * x); Lean.Stroke(s, Hollow.Times(2f), V(x, top + 0.0006f, -z), V(x, top + 0.0006f, z), Vector3.up, 0.0025f); }
        Stem(s, V(-0.2f, top, 0.1f), Vector3.up, 0.03f);
        Stem(s, V(0.16f, top, 0.2f), Vector3.up, 0.012f);
        // The third one fell over, and nobody wiped it up.
        Stem(s, V(0.1f, top + 0.034f, -0.1f), V(1f, 0.02f, 0.35f), 0f);
        Puddle(s, Wine, V(0.3f, top + 0.0015f, -0.03f), 0.085f, 0.7f);
        Vector3 bottle = V(-0.06f, top, -0.2f);
        s.Lathe(Bottle, bottle, Vector3.up, 28, H(0f, 0.012f), H(0.03f, 0f), H(0.039f, 0.004f), H(0.04f, 0.19f), H(0.035f, 0.215f), H(0.016f, 0.25f), H(0.0145f, 0.31f), H(0.018f, 0.312f), H(0.018f, 0.325f), H(0.012f, 0.326f));
        s.Sheet(Paper, (r, c) => { float a = Mathf.Lerp(-0.95f, 0.95f, c); Vector3 way = V(Mathf.Sin(a), 0f, Mathf.Cos(a)); return (bottle + way * 0.0412f + Vector3.up * (0.06f + r * 0.095f), way); }, 2, 13);
        for (int i = 0; i < 3; i++) Lean.Stroke(s, i == 0 ? Wine : Ink, bottle + V(-0.018f, 0.137f - i * 0.024f, 0.0425f), bottle + V(0.018f, 0.137f - i * 0.024f, 0.0425f), Vector3.forward, i == 0 ? 0.0055f : 0.002f);
        // The cork, still on its screw.
        Vector3 screw = V(0.05f, top + 0.013f, -0.02f);
        s.Lathe(Paper.Times(0.7f), screw, V(1f, 0f, -0.6f), 12, H(0f, -0.02f), H(0.011f, -0.02f), H(0.0115f, 0.02f), H(0f, 0.02f));
        Vector3 along = V(1f, 0f, -0.6f).normalized, aside = Vector3.Cross(along, Vector3.up);
        s.Tube(Tin, Curve(24, t => screw + along * (0.02f + t * 0.03f) + (aside * Mathf.Cos(t * 18f) + Vector3.up * Mathf.Sin(t * 18f)) * 0.0045f), _ => 0.0017f, 5);
        s.Tube(Timber, 0.009f, 9, screw + along * 0.055f - aside * 0.04f, screw + along * 0.055f + aside * 0.04f);
        HallFurniture.Candle(s, V(-0.27f, top, -0.1f), 0.075f, 0.034f, 5);
        // A card against the bottle.
        Quaternion lean = Quaternion.Euler(-16f, -18f, 0f);
        var card = new WallFace(V(0.0f, top + 0.062f, 0.02f), lean * Vector3.left, lean * Vector3.up, lean * Vector3.forward);
        Block(s, Paper, card, -0.095f, 0.095f, -0.065f, 0.065f, 0f, 0.003f, 0.001f);
        Flat(s, Paper.Times(0.7f), -card.Out, card.At(-0.095f, -0.065f), card.At(0.095f, -0.065f), card.At(0.095f, 0.065f), card.At(-0.095f, 0.065f));
        Lettered(s, Wine, "HOUSE RED", card, 0f, 0.035f, 0.0045f, 0.024f, 0.0021f);
        Lettered(s, Ink, "FULL BODY", card, 0f, 0f, 0.0045f, 0.017f, 0.0015f);
        Lettered(s, Ink, "A HINT OF FEAR", card, 0f, -0.032f, 0.0045f, 0.014f, 0.0013f);

        // One stool stands, the other was left in a hurry.
        void Stool(Vector3 at, Quaternion turn)
        {
            s.Lathe(Timber.Times(1.15f), at + turn * V(0f, 0.55f, 0f), turn * Vector3.up, 26, H(0f, 0f), H(0.155f, 0f), H(0.165f, 0.012f), H(0.155f, 0.036f), H(0f, 0.03f));
            for (int i = 0; i < 3; i++)
            {
                Quaternion leg = turn * Quaternion.Euler(0f, i * 120f, 0f);
                s.Lathe(Timber.Times(0.85f), at + leg * V(0f, 0.555f, 0.08f), leg * V(0f, -1f, 0.16f), 9, H(0.015f, 0f), H(0.02f, 0.2f), H(0.013f, 0.3f), H(0.018f, 0.42f), H(0.012f, 0.56f), H(0f, 0.56f));
            }
            Hoop(s, Black, at + turn * V(0f, 0.2f, 0f), turn * Vector3.up, 0.128f, 0.006f, 26, 5);
        }
        Stool(V(0.69f, 0f, 0.05f), Quaternion.identity);
        Stool(V(-0.42f, 0.155f, 0.62f), Quaternion.Euler(0f, 35f, 0f) * Quaternion.Euler(0f, 0f, 90f));
        model.Part("Tasting", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- The barrels

    // Whose they are, in chalk. The ones of tonight are written already.
    static readonly (string who, string when)[] Names =
    {
        ("MR HOLLIS", "1911"), ("ROOM 4", "1926"), ("THE COOK", "1934"), ("MISS ADA", "1938"), ("MR AND MRS PIKE", "1952"), ("ROOM 9", "1967"), ("THE PLUMBER", "1988"),
        ("THE DRIVER", "TONIGHT"), ("THE NERD", "TONIGHT"), ("THE BRO", "TONIGHT"), ("THE TOURIST", "TONIGHT"), ("MR ELLIS", "2019"), ("THE INSPECTOR", "2021"),
    };

    // Origin on the floor below the middle lid, looking out of the niche along +z: four barrels, and on them three or two.
    static GameObject NamesModel(string name, int first, int count)
    {
        Seed(2203 + first);
        var model = new Model(name);
        var s = new Sculpt();
        for (int i = 0; i < count; i++)
        {
            bool isHigh = i >= 4;
            Vector3 lid = isHigh ? V((1f - (i - 4)) * 0.92f, 1.38f, -0.03f) : V((1.5f - i) * 0.92f, 0.6f, -0.01f);
            var f = new WallFace(lid, Quaternion.Euler(0f, 0f, R(-4f, 4f)) * Vector3.left, Vector3.forward);
            (string who, string when) = Names[first + i];
            Paint chalk = when == "TONIGHT" ? Chalk.Times(1.25f) : Chalk.Times(R(0.5f, 0.75f));
            float high = Mathf.Min(0.07f, 0.62f / who.Length);
            Write(s, chalk, who, f.At(0f, 0.13f, 0.003f), Vector3.forward, f.Up, high, Mathf.Max(0.003f, high * 0.05f), 0.12f);
            Write(s, chalk, when, f.At(0f, 0.02f, 0.003f), Vector3.forward, f.Up, 0.055f, 0.003f, 0.12f);
        }
        if (first == 0)
        {
            // One of them was not dead yet: broken from inside, three fingers.
            Vector3 hole = V(0f, 1.38f, -0.028f) + V(0.17f, -0.12f, 0f);
            Flat(s, Hollow, Vector3.forward, Enumerable.Range(0, 14).Select(i => i * Mathf.PI / 7f).Select(a => hole + V(Mathf.Cos(a) * 0.075f, Mathf.Sin(a) * 0.05f, 0.001f)).ToArray());
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI / 7f + R(-0.15f, 0.15f);
                Vector3 edge = hole + V(Mathf.Cos(a) * 0.08f, Mathf.Sin(a) * 0.054f, 0f);
                s.Lathe(Timber.Times(R(1.1f, 1.7f)), edge, V(-Mathf.Cos(a) * 0.5f, -Mathf.Sin(a) * 0.3f, R(0.5f, 1f)).normalized, 4, H(R(0.008f, 0.014f), 0f), H(0f, R(0.03f, 0.055f)));
            }
            for (int i = 0; i < 3; i++)
            {
                float x = -0.03f + i * 0.026f;
                Lean.Cord(s, Dead, Line(8, hole + V(x, 0.01f, -0.02f), hole + V(x * 1.1f, 0.012f, 0.03f), hole + V(x * 1.15f, -0.005f, 0.055f), hole + V(x * 1.1f, -0.035f - 0.006f * (i % 2), 0.052f)), t => 0.0105f - 0.002f * t + 0.0016f * Mathf.Sin(t * 9f), 8);
                s.Lathe(Brick.Times(0.5f), hole + V(x * 1.1f, -0.03f - 0.006f * (i % 2), 0.06f), Vector3.forward, 8, H(0.0065f, 0f), H(0f, 0.002f));
            }
            Drips(s, Wine, hole + V(-0.05f, -0.045f, 0.003f), hole + V(0.05f, -0.045f, 0.003f), Vector3.forward, 5, 0.2f);
        }
        model.Part("Names", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- The niche that was closed

    // Origin on the floor, 6 cm before the wall because its stones stand out, front along +z. Whoever laid the last stone did not wait until it was quiet behind it.
    static GameObject NicheModel()
    {
        Seed(2204);
        var model = new Model(Niche);
        var s = new Sculpt();
        const float half = 0.5f, spring = 1.3f, rise = 0.45f, course = 0.088f, wide = 0.235f;
        var f = new WallFace(Vector3.zero, Vector3.left, Vector3.forward);
        float HalfAt(float v) => v <= spring ? half : half * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((v - spring) / rise, 2f)));
        // Dressed stones around it.
        const int stones = 11;
        for (int i = 0; i < stones; i++)
        {
            float a0 = Mathf.PI * i / stones + 0.012f, a1 = Mathf.PI * (i + 1f) / stones - 0.012f;
            Stonework.Stone(s, Stone.Times(R(0.8f, 1.1f)), f, -0.07f, 0.085f + R(0f, 0.012f), 0.014f, H(Mathf.Cos(a0) * half, spring + Mathf.Sin(a0) * rise), H(Mathf.Cos(a0) * (half + 0.13f), spring + Mathf.Sin(a0) * (rise + 0.13f)), H(Mathf.Cos(a1) * (half + 0.13f), spring + Mathf.Sin(a1) * (rise + 0.13f)), H(Mathf.Cos(a1) * half, spring + Mathf.Sin(a1) * rise));
        }
        foreach (float side in Sides)
            for (int i = 0; i < 4; i++)
            {
                float v = i * spring / 4f, inner = side * half, outer = side * (half + R(0.11f, 0.15f));
                Block(s, Stone.Times(R(0.8f, 1.1f)), f, Mathf.Min(inner, outer), Mathf.Max(inner, outer), v + 0.005f, v + spring / 4f - 0.005f, -0.07f, 0.085f + R(0f, 0.012f), 0.014f);
            }
        Vector2[] arch = Enumerable.Range(0, 21).Select(i => i * Mathf.PI / 20f).Select(a => H(Mathf.Cos(a) * half, spring + Mathf.Sin(a) * rise)).Concat(new[] { H(-half, 0f), H(half, 0f) }).ToArray();
        Flat(s, Mortar.Times(0.6f), Vector3.forward, arch.Select(p => f.At(p.x, p.y, 0.012f)).ToArray());
        // Where the last brick should be.
        var hole = Rect.MinMaxRect(-0.02f, 1.14f, 0.23f, 1.32f);
        for (int row = 0; row * course < spring + rise; row++)
        {
            float v0 = row * course + 0.006f, v1 = (row + 1f) * course - 0.006f, reach = Mathf.Min(HalfAt(v0), HalfAt(v1)) - 0.008f;
            for (float u = -half - (row % 2) * wide / 2f; u < half; u += wide)
            {
                float u0 = Mathf.Max(u + 0.006f, -reach), u1 = Mathf.Min(u + wide - 0.006f, reach);
                if (u1 - u0 < 0.03f || Rect.MinMaxRect(u0, v0, u1, v1).Overlaps(hole)) continue;
                float push = row * course > 1.05f ? R(0.03f, 0.055f) : R(0.034f, 0.042f);
                Block(s, Brick.Times(R(0.6f, 1.15f)), f, u0, u1, v0, v1, 0.006f, push, 0.007f);
                // The highest joints are still wet and came out.
                if (row * course > 0.95f && R(0f, 1f) < 0.75f) s.Tube(Fresh.Times(R(0.8f, 1f)), Line(6, f.At(u0, v0 - 0.006f, push - 0.004f), f.At((u0 + u1) / 2f, v0 - 0.012f - R(0f, 0.012f), push + 0.002f), f.At(u1, v0 - 0.006f, push - 0.004f)), t => 0.0075f + 0.003f * Mathf.Sin(t * 17f + row), 6);
            }
        }
        Flat(s, Hollow, Vector3.forward, f.At(hole.xMin - 0.1f, hole.yMin - 0.05f, 0.016f), f.At(hole.xMax + 0.1f, hole.yMin - 0.05f, 0.016f), f.At(hole.xMax + 0.1f, hole.yMax + 0.05f, 0.016f), f.At(hole.xMin - 0.1f, hole.yMax + 0.05f, 0.016f));
        // Nails went along the bricks first.
        for (int i = 0; i < 2; i++) Filth.Nails(s, f, 0.02f + i * 0.16f, 1.1f - i * 0.04f, 0.058f, 0.2f, 0.1f + 0.2f * i);
        model.Part("Niche", null, Vector3.zero, s);

        var hand = new Sculpt();
        Vector3 inside = f.At(0.12f, 1.24f, -0.02f), wrist = f.At(0.1f, 1.215f, 0.15f);
        Flesh.Cord(hand, Cloth, 9, 14, t => Vector3.Lerp(inside, f.At(0.105f, 1.225f, 0.09f), t), (t, c) => 0.045f * (1f + 0.09f * Mathf.Sin(c * 8f * Mathf.PI + 6f * t)), Vector3.up, (at, n, t, c) => Cloth.Color * (0.75f + 0.25f * Mathf.Sin(c * 8f * Mathf.PI + 6f * t)));
        Lean.Cord(hand, Dead, Line(6, inside, f.At(0.105f, 1.225f, 0.09f), wrist), t => Mathf.Lerp(0.032f, 0.022f, t), 12);
        DrugParts.Hand(hand, Dead, wrist, V(0.1f, -0.75f, 0.65f), V(0f, -0.65f, -0.75f), 0.4f, 1f);
        model.Part("Hand", null, Vector3.zero, hand);

        var work = new Sculpt();
        Vector3 tub = V(-0.1f, 0f, 0.62f);
        work.Lathe(Tin.Times(0.6f), tub, Vector3.up, 28, H(0f, 0f), H(0.12f, 0f), H(0.165f, 0.24f), H(0.17f, 0.25f), H(0.162f, 0.25f), H(0.15f, 0.17f));
        work.Lathe(Fresh, tub, Vector3.up, 28, H(0.153f, 0.18f), H(0.09f, 0.2f), H(0.04f, 0.225f), H(0f, 0.23f));
        // The trowel was just put down in it.
        Quaternion leaning = Quaternion.Euler(28f, 40f, 0f);
        Lean.Slab(work, Tin, tub + V(0.02f, 0.25f, 0.01f), V(0.045f, 0.07f, 0.0025f), 0.002f, leaning);
        work.Tube(Tin, 0.006f, 6, tub + V(0.02f, 0.25f, 0.01f) + leaning * V(0f, 0.06f, 0f), tub + V(0.02f, 0.25f, 0.01f) + leaning * V(0f, 0.11f, 0.03f));
        work.Lathe(Timber.Times(1.3f), tub + V(0.02f, 0.25f, 0.01f) + leaning * V(0f, 0.11f, 0.03f), leaning * V(0f, 1f, 0.1f), 12, H(0f, 0f), H(0.013f, 0.004f), H(0.017f, 0.05f), H(0.012f, 0.1f), H(0f, 0.105f));
        foreach ((float x, float y, float z, float turn) in new[] { (0.3f, 0.04f, 0.48f, 8f), (0.4f, 0.04f, 0.47f, -4f), (0.34f, 0.122f, 0.48f, 88f), (0.35f, 0.2f, 0.47f, 20f), (0.05f, 0.04f, 0.84f, 50f) }) work.Box(Brick.Times(R(0.7f, 1.15f)), V(x, y, z), V(0.044f, 0.039f, 0.108f), 0.007f, Quaternion.Euler(0f, turn, 0f), 1);
        Puddle(work, Fresh.Times(0.7f), V(-0.12f, 0.005f, 0.66f), 0.25f, 0.8f);
        model.Part("Work", null, Vector3.zero, work);
        return model.Save();
    }

    // ---- The one who hid

    // Origin on the floor against the wall, front along +z. A tunnel of three weeks and one spoon; it was not wide enough. Around it how he lived.
    static GameObject HideawayModel()
    {
        Seed(2205);
        var model = new Model(Hideaway);
        var s = new Sculpt();
        var f = new WallFace(V(0f, 0.3f, 0f), Vector3.left, Vector3.forward);
        Vector2[] rim = Enumerable.Range(0, 15).Select(i => i * 2f * Mathf.PI / 15f).Select(a => H(Mathf.Cos(a) * R(0.25f, 0.3f), Mathf.Sin(a) * R(0.21f, 0.25f))).ToArray();
        Flat(s, Hollow, Vector3.forward, rim.Select(p => f.At(p.x, p.y, 0.05f)).ToArray());
        for (int i = 0; i < rim.Length; i++)
        {
            Vector2 a = rim[i], b = rim[(i + 1) % rim.Length];
            float out0 = R(1.25f, 1.5f), out1 = R(1.25f, 1.5f);
            if (Mathf.Max(a.y * out0, b.y * out1) < -0.29f) continue;
            Stonework.Stone(s, Stone.Times(R(0.6f, 1f)), f, 0f, R(0.075f, 0.12f), 0.012f, a, a * out0, b * out1, b);
        }
        // Both shoes still look out of it, soles this way.
        foreach (float side in Sides)
        {
            Quaternion lie = Quaternion.Euler(0f, side * 16f, 0f) * Quaternion.Euler(78f, 0f, 0f);
            Vector3 heel = f.At(-side * 0.09f, -0.12f + 0.03f * side, 0.19f);
            Shoe(s, heel, lie);
            Flesh.Cord(s, Cloth, 8, 14, t => heel + V(0f, 0.03f, 0f) + V(-side * 0.02f, 0.05f, -0.19f) * t, (t, c) => (0.05f + 0.008f * t) * (1f + 0.08f * Mathf.Sin(c * 6f * Mathf.PI)), Vector3.up, (at, n, t, c) => Cloth.Color * (0.7f + 0.25f * Mathf.Sin(c * 6f * Mathf.PI)));
        }
        // What he dug out.
        for (int i = 0; i < 30; i++)
        {
            float size = R(0.02f, 0.065f), far = R(0.1f, 0.34f);
            s.Box(Stone.Times(R(0.45f, 0.95f)), V(R(-0.42f, 0.42f), size * 0.5f, far), V(size * R(0.8f, 1.4f), size * 0.7f, size), size * 0.25f, Quaternion.Euler(R(-25f, 25f), R(0f, 180f), R(-25f, 25f)), 1);
        }
        Vector3 spoon = V(0.36f, 0.012f, 0.5f);
        s.Tube(Tin, Line(8, spoon, spoon + V(-0.05f, 0.012f, 0.03f), spoon + V(-0.09f, 0.002f, 0.08f)), t => 0.0045f, 6);
        DrugParts.Egg(s, Tin, spoon + V(0.018f, 0f, -0.01f), V(0.026f, 0.006f, 0.017f), Quaternion.Euler(0f, 30f, 0f), 6, 12);
        Lettered(s, Chalk.Times(0.8f), "ALMOST OUT", new WallFace(Vector3.zero, Vector3.left, Vector3.forward), 0.03f, 0.86f, 0.066f, 0.085f, 0.0045f);
        model.Part("Tunnel", null, Vector3.zero, s);

        // A blanket thrown back, a coat for a pillow, and three weeks of tins.
        var nest = new Sculpt();
        Vector3 bed = V(0.45f, 0f, 1.75f);
        Quaternion turned = Quaternion.Euler(0f, 24f, 0f);
        HallFurniture.Soft(nest, Wool, 22, 30, (r, c) =>
        {
            float x = (c - 0.5f) * 1.1f, z = (r - 0.5f) * 0.8f, fold = 0.018f * Mathf.Sin(c * 17f + 4f * r) + 0.022f * Mathf.Sin(r * 13f + 5f * c) + 0.09f * Mathf.Exp(-Mathf.Pow((c - 0.8f) / 0.13f, 2f)), edge = Mathf.Min(1f, 9f * Mathf.Min(Mathf.Min(r, 1f - r), Mathf.Min(c, 1f - c)));
            return bed + turned * V(x + 0.05f * Mathf.Sin(r * 7f), 0.085f + edge * (0.03f + fold) - (1f - edge) * 0.04f, z + 0.04f * Mathf.Sin(c * 9f));
        }, (r, c) => (Mathf.Repeat(r * 5f, 1f) < 0.16f ? 0.45f : 0.95f) * (0.85f + 0.2f * Mathf.Sin(c * 17f + 4f * r)));
        nest.Tube(Stripe, Curve(16, t => bed + turned * V(-0.68f + 0.02f * Mathf.Sin(t * 5f), 0.13f, (t - 0.5f) * 0.42f)), t => 0.075f * Mathf.Pow(Mathf.Sin(Mathf.Lerp(0.12f, 0.88f, t) * Mathf.PI), 0.4f) * (1f + 0.05f * Mathf.Sin(t * 40f)), 14);
        Vector3 corner = V(-0.62f, 0f, 1.25f);
        for (int i = 0; i < 7; i++)
        {
            bool isDown = i > 4;
            Vector3 at = corner + V((i % 3) * 0.085f - 0.05f, i > 2 && i < 5 ? 0.108f : 0f, (i / 3) * 0.02f + (isDown ? 0.12f : 0f));
            Vector3 up = isDown ? V(1f, 0f, i == 5 ? 0.6f : -0.7f).normalized : Vector3.up;
            if (isDown) at += V(0.05f * (i - 5), 0.038f, 0f);
            nest.Lathe(Tin.Times(R(0.6f, 1f)), at, up, 20, H(0f, 0.002f), H(0.036f, 0f), H(0.038f, 0.004f), H(0.0365f, 0.02f), H(0.038f, 0.05f), H(0.0365f, 0.08f), H(0.038f, 0.104f), H(0.035f, 0.106f), H(0.034f, 0.03f), H(0f, 0.028f));
        }
        HallFurniture.Candle(nest, corner + V(0.28f, 0f, 0.12f), 0.055f, 0.036f, 7);
        // On its page he wrote how often the lamp was lit.
        Vector3 book = bed + turned * V(-0.35f, 0.02f, -0.62f);
        foreach (float side in Sides)
        {
            nest.Sheet(Paper, (r, c) => (book + turned * V(side * c * 0.105f, 0.028f + 0.012f * Mathf.Sin(c * Mathf.PI) - 0.008f * c, (r - 0.5f) * 0.16f), (turned * V(side * -0.35f * Mathf.Cos(c * Mathf.PI), 1f, 0f)).normalized), 2, 7);
            nest.Box(Boot, book + turned * V(side * 0.055f, 0.006f, 0f), V(0.056f, 0.006f, 0.084f), 0.004f, turned, 1);
            for (int i = 0; i < 6; i++) Lean.Stroke(nest, Ink, book + turned * V(side * 0.03f, 0.041f, (i - 2.5f) * 0.021f), book + turned * V(side * 0.085f, 0.0335f, (i - 2.5f) * 0.021f), Vector3.up, 0.0016f);
        }
        model.Part("Nest", null, Vector3.zero, nest);
        return model.Save();
    }

    // ---- What the guests brought

    // Origin on the floor against the wall, front along +z.
    static GameObject TrunksModel()
    {
        Seed(2206);
        var model = new Model(Trunks);
        var s = new Sculpt();
        Paint[] hides = { Paint.Of("#4a3020", 0.3f).With(Pattern.Leather, "#20130c", 3f), Paint.Of("#2f3a33", 0.25f).With(Pattern.Leather, "#141a16", 3f), Paint.Of("#4c2226", 0.3f).With(Pattern.Leather, "#210d10", 3f), Paint.Of("#58482f", 0.22f).With(Pattern.Leather, "#2a2115", 3f), Paint.Of("#2b2b33", 0.3f).With(Pattern.Leather, "#131318", 3f) };
        // Its foot in the middle of the back.
        void Case(Vector3 at, Vector3 size, float turn, int hide, bool isTrunk, string name)
        {
            Quaternion way = Quaternion.Euler(0f, turn, 0f);
            Vector3 On(float x, float y, float z) => at + way * V(x, y, z);
            Vector3 half = size / 2f;
            float split = size.y * (isTrunk ? 0.68f : 0.5f);
            Paint skin = hides[hide].Times(R(0.85f, 1.1f));
            s.Box(skin, On(0f, split / 2f, half.z), V(half.x, split / 2f - 0.002f, half.z), 0.018f, way, 3);
            s.Box(skin.Times(0.95f), On(0f, (split + size.y) / 2f, half.z), V(half.x, (size.y - split) / 2f - 0.002f, half.z), 0.018f, way, 3);
            foreach (float x in Sides)
            {
                foreach (float y in Sides) foreach (float z in Sides) DrugParts.Egg(s, Bright.Times(0.7f), On(x * (half.x - 0.018f), half.y + y * (half.y - 0.018f), half.z + z * (half.z - 0.018f)), Vector3.one * 0.026f, way, 5, 8);
                float strap = half.x * 0.52f * x;
                s.Box(Boot, On(strap, half.y, half.z), V(0.017f, half.y + 0.004f, half.z + 0.004f), 0.006f, way, 1);
                s.Box(Bright, On(strap, split, size.z + 0.006f), V(0.023f, 0.019f, 0.006f), 0.004f, way, 1);
                s.Box(Hollow.Times(2f), On(strap, split, size.z + 0.011f), V(0.013f, 0.009f, 0.003f), 0.002f, way, 1);
            }
            if (isTrunk) for (int i = 0; i < 2; i++) s.Box(Timber, On(0f, size.y * (0.22f + 0.6f * i), size.z + 0.003f), V(half.x - 0.01f, 0.018f, 0.007f), 0.005f, way, 1);
            else s.Tube(Boot, Line(10, On(-0.06f, split + 0.005f, size.z), On(-0.05f, split + 0.012f, size.z + 0.035f), On(0.05f, split + 0.012f, size.z + 0.035f), On(0.06f, split + 0.005f, size.z)), _ => 0.009f, 7);
            // A label on a string.
            var label = new WallFace(On(half.x * 0.05f, split * 0.52f, size.z + (isTrunk ? 0.012f : 0.004f)), way * Quaternion.Euler(0f, 0f, R(-9f, 9f)) * Vector3.left, way * Quaternion.Euler(0f, 0f, R(-9f, 9f)) * Vector3.up, way * Vector3.forward);
            Block(s, Paper.Times(R(0.75f, 1f)), label, -0.085f, 0.085f, -0.036f, 0.036f, 0f, 0.003f, 0.001f);
            Lettered(s, Ink, name, label, 0f, 0f, 0.0045f, 0.026f, 0.0019f);
        }
        Case(V(-0.58f, 0f, 0f), V(0.9f, 0.5f, 0.4f), 0f, 0, true, "HOLLIS");
        Case(V(0.26f, 0f, 0.01f), V(0.7f, 0.42f, 0.38f), 2f, 1, true, "PIKE");
        Case(V(-0.62f, 0.5f, 0.02f), V(0.74f, 0.21f, 0.35f), -4f, 2, false, "ADA");
        Case(V(-0.55f, 0.71f, 0.03f), V(0.58f, 0.18f, 0.3f), 6f, 3, false, "ELLIS");
        Case(V(-0.6f, 0.89f, 0.02f), V(0.5f, 0.15f, 0.3f), -3f, 4, false, "ROOM 9");
        Case(V(0.26f, 0.42f, 0.02f), V(0.62f, 0.19f, 0.34f), -3f, 4, false, "ROOM 4");
        Case(V(0.24f, 0.61f, 0.03f), V(0.55f, 0.165f, 0.32f), 4f, 0, false, "DRIVER");
        // A child's one, and what lay on it.
        Case(V(0.86f, 0f, 0.05f), V(0.4f, 0.3f, 0.22f), -14f, 2, false, "LILY");
        Vector3 hat = V(-0.6f, 1.05f, 0.17f);
        s.Lathe(Wool, hat, V(0.06f, 1f, 0.02f), 30, H(0.165f, 0.004f), H(0.17f, 0.012f), H(0.1f, 0.018f), H(0.098f, 0.08f), H(0.08f, 0.105f), H(0f, 0.098f));
        s.Lathe(Stripe, hat, V(0.06f, 1f, 0.02f), 30, H(0.104f, 0.018f), H(0.102f, 0.042f));
        s.Lathe(Timber.Times(1.5f), V(0.86f, 0.33f, 0.16f), V(0.2f, 1f, 0f), 20, H(0f, -0.03f), H(0.012f, -0.012f), H(0.034f, 0.006f), H(0.036f, 0.018f), H(0.012f, 0.026f), H(0.007f, 0.05f), H(0f, 0.052f));
        model.Part("Trunks", null, Vector3.zero, Spare.Rough(s));
        return model.Save();
    }

    // ---- The hoist

    // Origin in the vault. The barrel that is missing from the pile, and it was not quite closed.
    static GameObject HoistModel()
    {
        Seed(2207);
        Cellar.random = new System.Random(2207);
        var model = new Model(Hoist);
        const float middle = -1.08f;
        var iron = new Sculpt();
        iron.Lathe(Black, V(0f, 0.1f, 0f), Vector3.down, 20, H(0f, 0f), H(0.12f, 0f), H(0.12f, 0.1f), H(0.04f, 0.13f), H(0f, 0.13f));
        // A block with a wheel, and two hooks that hold the rims.
        Chain(iron, Black, V(0f, -0.03f, 0f), V(0f, -0.24f, 0f), 0.045f, 0.008f);
        foreach (float side in Sides) iron.Box(Black, V(side * 0.035f, -0.32f, 0f), V(0.008f, 0.09f, 0.06f), 0.007f, null, 1);
        iron.Lathe(Rusty, V(-0.025f, -0.31f, 0f), Vector3.right, 24, H(0f, 0f), H(0.055f, 0f), H(0.045f, 0.012f), H(0.045f, 0.038f), H(0.055f, 0.05f), H(0f, 0.05f));
        foreach (float side in Sides)
        {
            Chain(iron, Black, V(0f, -0.4f, side * 0.02f), V(0f, middle + 0.36f, side * 0.46f), 0.045f, 0.008f);
            iron.Tube(Rusty, Line(12, V(0f, middle + 0.37f, side * 0.46f), V(0f, middle + 0.4f, side * 0.54f), V(0f, middle + 0.34f, side * 0.565f), V(0f, middle + 0.3f, side * 0.52f)), t => 0.013f, 8);
        }
        model.Part("Chain", null, Vector3.zero, iron);
        var cask = new Sculpt();
        Cellar.Cask(cask, 0.4f, 1.05f, 20, 0.06f, 0.22f, 0.36f, 0.64f, 0.78f, 0.94f);
        Transform barrel = model.Part("Cask", null, V(0f, middle, 0f), Spare.Rough(cask), Quaternion.Euler(4f, 0f, 0f));
        // The end along +z has lost two planks, and an arm and hair hang out of the dark.
        var end = new Sculpt();
        const float lid = 0.505f;
        for (int i = 0; i < 7; i++)
        {
            if (i == 2 || i == 3) continue;
            float x0 = -0.33f + i * 0.0943f, x1 = x0 + 0.09f, high = Mathf.Sqrt(0.33f * 0.33f - Mathf.Pow(Mathf.Min(0.32f, Mathf.Max(Mathf.Abs(x0), Mathf.Abs(x1))), 2f));
            end.Box(Timber.Times(R(0.8f, 1.2f)), V((x0 + x1) / 2f, 0f, lid - 0.02f), V((x1 - x0) / 2f, high, 0.012f), 0.004f, null, 1);
        }
        end.Lathe(Hollow, V(0f, 0f, lid - 0.045f), Vector3.forward, 26, H(0.335f, 0f), H(0f, 0f));
        Vector3[] arm = { V(-0.03f, 0.02f, lid - 0.08f), V(-0.035f, 0.03f, lid + 0.07f), V(-0.04f, -0.14f, lid + 0.13f), V(-0.045f, -0.42f, lid + 0.115f) };
        Flesh.Cord(end, Cloth, 16, 16, t => Flesh.Bent(arm, t * 0.8f), (t, c) => 0.05f * (1f + 0.08f * Mathf.Sin(c * 8f * Mathf.PI + 9f * t)), Vector3.right, (at, n, t, c) => Cloth.Color * (0.75f + 0.25f * Mathf.Sin(c * 8f * Mathf.PI + 9f * t)));
        Flesh.Cord(end, Dead, 10, 12, t => Flesh.Bent(arm, Mathf.Lerp(0.72f, 1f, t)), (t, c) => Mathf.Lerp(0.033f, 0.022f, t), Vector3.right, (at, n, t, c) => Dead.Color * Mathf.Lerp(0.6f, 1.1f, Field(at, 0.07f, 341)));
        DrugParts.Hand(end, Dead, arm[3], V(0f, -1f, 0.05f), V(1f, 0f, 0.2f), 0.35f, 1f);
        for (int i = 0; i < 20; i++)
        {
            float x = R(-0.1f, 0.05f), length = R(0.18f, 0.42f);
            Lean.Cord(end, Hair, Line(7, V(x, -0.12f, lid - 0.06f), V(x, -0.13f, lid + 0.01f), V(x + R(-0.015f, 0.015f), -0.2f, lid + 0.03f), V(x + R(-0.03f, 0.03f), -0.2f - length, lid + 0.02f)), t => 0.0065f * (1f - 0.85f * t), 4);
        }
        Drips(end, Wine, V(-0.13f, -0.34f, lid + 0.003f), V(0.06f, -0.34f, lid + 0.003f), Vector3.forward, 5, 0.07f);
        model.Part("End", barrel, Vector3.zero, end);
        return model.Save();
    }

    // ---- Below the grate

    // Origin on the floor in the middle of a grate over the ditch, which runs along x. Something holds on to it from below. The must of the press colours the water up to here.
    static GameObject FingersModel()
    {
        Seed(2208);
        var model = new Model(Fingers);
        var s = new Sculpt();
        foreach (float hand in Sides)
            for (int i = 0; i < 4; i++)
            {
                float x = hand * 0.19f + (i - 1.5f) * 0.0235f, reach = i == 0 || i == 3 ? 0.9f : 1f;
                Vector3[] path = { V(x, -0.05f, 0.06f), V(x, -0.02f, 0.082f), V(x, 0.013f, 0.1f), V(x + 0.002f, 0.019f, 0.1f + 0.034f * reach), V(x + 0.003f, 0.008f, 0.1f + 0.056f * reach) };
                Lean.Cord(s, Dead, Line(12, path), t => 0.0098f - 0.0022f * t + 0.0014f * Mathf.Cos(t * 11f), 8);
                s.Lathe(Brick.Times(0.45f), V(x + 0.003f, 0.0155f, 0.1f + 0.05f * reach), V(0f, 1f, 0.35f), 8, H(0.0062f, 0f), H(0f, 0.0018f));
            }
        // Hair floats away from below it, towards the drain.
        for (int i = 0; i < 26; i++)
        {
            float z = R(-0.07f, 0.03f), length = R(0.5f, 1.2f), phase = R(0f, 6f);
            Lean.Cord(s, Hair, Curve(9, t => V(-0.1f - t * length, -0.036f, z + 0.022f * Mathf.Sin(t * 7f + phase) * t)), t => 0.0042f * (1f - 0.9f * t), 3);
        }
        // From the press on, 5.6 m further.
        s.Sheet(Wine, (r, c) => (V(Mathf.Lerp(6.2f, -0.9f, r), -0.0425f, (c * 2f - 1f) * 0.12f * Mathf.Min(1f, 0.35f + 5f * r) * (r > 0.8f ? Mathf.Lerp(1f, 0.25f, (r - 0.8f) / 0.2f) : 1f) + 0.012f * Mathf.Sin(r * 60f)), Vector3.up), 40, 3);
        model.Part("Fingers", null, Vector3.zero, s);
        return model.Save();
    }
}
