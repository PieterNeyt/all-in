using System.Linq;
using UnityEngine;
using static Stonework;
using static Joinery;
using static DrugParts;
using static WitchParts;

public enum JarKind { Heart, Gut, Bones, Moved, Root, Kidneys, Backbone, Finger }

// Three crooked cases full of jars. Origin on the floor in the middle of the back, the front looks along +z.
public static class WitchJars
{
    public const string Name = "Witch shelves";
    // The next numbers are for the herbs and the book.
    public const string Loose = "Loose jar ";
    const float Deep = 0.42f;
    // The first case has two boards at the height of the hands for what goes in the kettle: a place for each, with its name in front of it. KettleSetup puts the things there.
    public const string PlaceOf = "Place of ";
    static readonly Good[][] Kept = { new[] { Good.Salt, Good.Knuckles, Good.Tail }, new[] { Good.ToadSweat, Good.ColdMoon, Good.WidowsBlush } };
    const int LowestKept = 2;

    static readonly Paint[] Brines = { Paint.Of("#2f3018", 0.85f), Paint.Of("#3b2413", 0.85f), Paint.Of("#231d14", 0.88f), Paint.Of("#2c3320", 0.85f), Paint.Of("#41331a", 0.82f), Paint.Of("#2a1512", 0.88f) };
    static readonly JarKind[] Row = { JarKind.Gut, JarKind.Bones, JarKind.Heart, JarKind.Root, JarKind.Kidneys, JarKind.Moved, JarKind.Bones, JarKind.Finger, JarKind.Heart, JarKind.Gut, JarKind.Root, JarKind.Kidneys, JarKind.Finger };

    public static RoomPlan.Piece Shelves(Vector3 at, float turn) => Piece(Name, at, turn, new[] { Solid("Shelves", -2.52f, 2.55f, 0f, 2.6f, 0f, Deep + 0.02f) });

    // ---- A jar

    // What is in it was pressed against the glass, for the brine is too thick to see through. Front: +z.
    public static void Jar(Sculpt s, Vector3 foot, float r, float high, JarKind kind, int seed)
    {
        float Chance(int what) => Own(V(seed, what, 0f), 331);
        bool isDry = kind == JarKind.Bones;
        float level = high * (isDry ? 0.16f : Mathf.Lerp(0.74f, 0.83f, Chance(1)));
        Vessel(s, isDry ? Powder.Times(0.3f) : Brines[(int)(Chance(0) * 5.99f)], level, foot, Vector3.up, 12, H(r * 0.9f, 0f), H(r, r * 0.12f), H(r, high * 0.84f), H(r * 0.86f, high * 0.94f), H(r * 0.9f, high));
        // Around the axis of the jar, 0 is the front.
        Vector3 On(float angle, float y, float far) => foot + V(Mathf.Sin(angle) * r * far, y, Mathf.Cos(angle) * r * far);
        void Mark(Paint paint, float a, float y, float b, float to, float wide) => Lean.Stroke(s, paint, On(a, y, 1.006f), On(b, to, 1.006f), On((a + b) / 2f, 0f, 1f) - foot, wide);
        // Light from the side shows the wall of the glass.
        foreach (float a in new[] { -0.95f, 1.1f }) Mark(Milk.Times(0.6f), a, high * 0.14f, a, high * 0.8f, r * 0.035f);

        switch (kind)
        {
            case JarKind.Heart:
                Egg(s, Raw.Times(0.8f + 0.5f * Chance(2)), On(0.5f * (Chance(3) - 0.5f), level * 0.4f, 0.58f), V(r * 0.5f, Mathf.Min(r * 0.64f, level * 0.36f), r * 0.5f), Quaternion.Euler(0f, 0f, 20f), 8, 12);
                for (int i = 0; i < 3; i++) Lean.Cord(s, Raw.Times(0.7f + 0.2f * i), new[] { On(-0.18f + 0.2f * i, level * 0.58f, 0.92f), On(-0.24f + 0.26f * i, level * 0.78f, 0.98f), On(-0.42f + 0.4f * i, level * 0.98f, 0.93f) }, t => r * Mathf.Lerp(0.15f, 0.09f, t), 6);
                break;
            case JarKind.Gut:
                Lean.Cord(s, Gutted.Times(0.8f + 0.4f * Chance(2)), Enumerable.Range(0, 34).Select(i => On(1.25f * Mathf.Sin(i * 0.52f + seed), r * 0.14f + (level - r * 0.28f) * i / 33f, 0.94f)).ToArray(), _ => r * 0.12f, 6);
                break;
            case JarKind.Bones:
                for (int i = 0; i < 15; i++)
                {
                    float a = -1.2f + 2.4f * Chance(10 + i), y = Mathf.Lerp(level, high * 0.62f, Chance(30 + i)), lean = Mathf.PI * Chance(50 + i), half = Mathf.Lerp(0.2f, 0.42f, Chance(70 + i));
                    Bit(s, OldBone.Times(0.6f + 0.6f * Chance(90 + i)), On(a - half * Mathf.Cos(lean), y - half * r * Mathf.Sin(lean), 0.96f), On(a + half * Mathf.Cos(lean), y + half * r * Mathf.Sin(lean), 0.96f), r * 0.055f, 4);
                }
                break;
            case JarKind.Moved:
                // Three lines wiped clean from the bottom to the top, and at their end what came out below the lid.
                for (int line = 0; line < 3; line++)
                    for (int k = 0; k < 6; k++)
                    {
                        float Way(int step) => -0.75f + 0.17f * step + 0.13f * line + 0.06f * Mathf.Sin(step * 1.7f + line);
                        Mark(Milk.Times(0.42f), Way(k), level * (0.1f + 0.14f * k), Way(k + 1), level * (0.24f + 0.14f * k), r * 0.028f);
                    }
                Lean.Cord(s, Skin.Times(0.85f), new[] { On(0.15f, level * 0.66f, 0.9f), On(0.3f, high * 0.84f, 0.95f), On(0.36f, high * 0.97f, 0.9f), On(0.38f, high + r * 0.09f, 0.95f), On(0.4f, high + r * 0.02f, 1.13f), On(0.46f, high * 0.84f, 1.12f), On(0.62f, high * 0.7f, 1.06f) }, t => r * Mathf.Lerp(0.13f, 0.02f, t), 6);
                s.Lathe(Cork, foot + V(-r * 0.12f, high + r * 0.06f, -r * 0.1f), V(-0.3f, 1f, -0.32f), 11, H(r * 0.8f, 0f), H(r * 0.84f, r * 0.24f), H(0f, r * 0.24f));
                return;
            case JarKind.Root:
                // It has arms and legs, and that is all it has.
                Paint pale = Rooted.Times(0.9f + 0.4f * Chance(2));
                Lean.Cord(s, pale, new[] { On(0f, level * 0.93f, 0.84f), On(0.04f, level * 0.74f, 0.82f), On(-0.02f, level * 0.5f, 0.8f), On(0f, level * 0.36f, 0.84f) }, t => r * (t < 0.1f ? 0.06f : 0.24f), 7);
                foreach (float side in Sides)
                {
                    Lean.Cord(s, pale.Times(0.85f), new[] { On(side * 0.12f, level * 0.7f, 0.92f), On(side * 0.6f, level * (0.6f + 0.1f * side), 0.95f), On(side * 1.05f, level * (0.78f - 0.2f * Chance(4)), 0.98f) }, t => r * Mathf.Lerp(0.12f, 0.025f, t), 5);
                    Lean.Cord(s, pale.Times(0.85f), new[] { On(side * 0.1f, level * 0.4f, 0.92f), On(side * 0.32f, level * 0.22f, 0.95f), On(side * (0.3f + 0.3f * Chance(5)), level * 0.05f, 0.98f) }, t => r * Mathf.Lerp(0.14f, 0.025f, t), 5);
                }
                break;
            case JarKind.Kidneys:
                for (int i = 0; i < 5; i++) Egg(s, (i % 2 == 0 ? Raw : Gutted).Times(0.7f + 0.5f * Chance(10 + i)), On(-1.05f + 0.52f * i, level * (i % 2 == 0 ? 0.3f : 0.66f), 0.8f), V(r * 0.26f, Mathf.Min(r * 0.36f, level * 0.24f), r * 0.25f), Quaternion.Euler(0f, -60f + 30f * i, 50f * (Chance(20 + i) - 0.5f)), 6, 9);
                break;
            case JarKind.Backbone:
                // Too long for the jar, so it was bent.
                Vector3[] bent = Enumerable.Range(0, 13).Select(i => On(-1.25f + i * 2.5f / 12f, level * (0.16f + 0.62f * Mathf.Sin(i * Mathf.PI / 12f)), 0.95f)).ToArray();
                Spine(s, OldBone, bent, Vector3.forward, r * 0.17f);
                for (int i = 2; i < 11; i++) Lean.Cord(s, OldBone.Times(0.8f), new[] { bent[i], Vector3.Lerp(bent[i], On(0f, level * 0.2f, 0.98f), 0.3f), Vector3.Lerp(bent[i], On(0f, level * 0.12f, 1f), 0.58f) }, t => r * Mathf.Lerp(0.04f, 0.012f, t), 4);
                break;
            case JarKind.Finger:
                // Nearly black, and something in there that touches the glass.
                Lean.Cord(s, Skin.Times(0.8f), new[] { On(0.35f, level * 0.24f, 0.82f), On(0.2f, level * 0.36f, 0.93f), On(0.06f, level * 0.5f, 0.98f), On(0f, level * 0.6f, 0.99f) }, t => r * Mathf.Lerp(0.16f, 0.1f, t), 6);
                Egg(s, Skin, On(0f, level * 0.62f, 0.99f), V(r * 0.13f, r * 0.17f, r * 0.05f), null, 5, 8);
                for (int k = 0; k < 4; k++) Mark(Milk.Times(0.3f), -0.36f + 0.03f * k, level * (0.62f + 0.05f * k), -0.3f + 0.05f * k, level * (0.42f + 0.05f * k), r * 0.014f);
                break;
        }

        Vector3 top = foot + V(0f, high, 0f);
        if (Chance(6) < 0.45f)
        {
            s.Lathe(Cork, top, Vector3.up, 10, H(r * 0.8f, -0.004f), H(r * 0.84f, r * 0.24f), H(0f, r * 0.24f));
            if (Chance(7) < 0.5f) s.Lathe(Clotted.Times(1.3f), top, Vector3.up, 10, H(r * 0.95f, -high * 0.05f), H(r * 0.9f, r * 0.26f), H(0f, r * 0.3f));
            return;
        }
        // Skin, tied down.
        HallFurniture.Soft(s, (Chance(8) < 0.5f ? Linen : Leather).Times(0.5f + 0.4f * Chance(9)), 5, 15, (t, c) =>
        {
            float a = (1f - c) * 2f * Mathf.PI, hem = Mathf.Max(0f, t - 0.6f), far = Mathf.Lerp(0f, 1.05f, Mathf.Min(1f, t * 1.6f)) + hem * 0.55f * (1f + 0.6f * Mathf.Sin(a * 6f + seed));
            return top + V(Mathf.Cos(a) * r * far, r * 0.08f * (1f - t) - hem * r * 0.9f, Mathf.Sin(a) * r * far);
        }, (t, c) => 1f);
        Ironwork.Hoop(s, Twine, top - V(0f, r * 0.1f, 0f), Vector3.up, r * 1.01f, r * 0.05f, 10, 4);
    }

    // Shaking and bursting is done by the ritual, so it stands on its own foot.
    public static void LooseJar(Model model, int number, Vector3 foot, Quaternion turn, float r, float high, JarKind kind, int seed)
    {
        var s = new Sculpt();
        Jar(s, Vector3.zero, r, high, kind, seed);
        model.Part(Loose + number, null, foot, s, turn);
    }

    // ---- The cases

    public static GameObject Build()
    {
        Seed(61);
        var model = new Model(Name);
        int number = 1;
        number = Case(model, 1.74f, 0.74f, 2.75f, 1.5f, new[] { 0.1f, 0.68f, 1.12f, 1.54f, 1.96f, 2.36f }, 100, number, new[] { 4 }, -1, true);
        number = Case(model, 0f, 0.84f, 3.2f, -1.3f, new[] { 0.1f, 0.62f, 1.08f, 1.5f, 1.92f, 2.34f, 2.76f }, 200, number, new[] { 2, 3 }, -1, false);
        Case(model, -1.8f, 0.64f, 2.5f, 2.4f, new[] { 0.1f, 0.6f, 1.1f, 1.55f, 1.98f }, 300, number, new[] { 3, 4 }, 2, false);

        // An iron arm between the first two, with three candles that ran down it.
        var s = new Sculpt();
        var fire = new Sculpt();
        Vector3 arm = V(0.93f, 1.36f, 0.62f);
        Lean.Cord(s, Iron, 0.011f, 6, V(0.93f, 1.12f, 0.3f), V(0.93f, 1.16f, 0.5f), arm);
        s.Lathe(Iron, arm, Vector3.up, 12, H(0f, 0f), H(0.09f, 0.004f), H(0.115f, 0.022f), H(0.108f, 0.022f), H(0f, 0.01f));
        Vector3 wick = Stub(s, arm + V(0f, 0.01f, 0f), 0.17f, 0.027f);
        Stick(s, fire, arm + V(0.062f, 0.012f, 0.03f), 0.1f, 0.018f);
        Stick(s, fire, arm + V(-0.055f, 0.012f, 0.035f), 0.07f, 0.02f);
        for (int i = 0; i < 6; i++) { Vector3 way = Quaternion.Euler(0f, i * 60f + 20f, 0f) * Vector3.forward; Run(s, arm + way * 0.105f + V(0f, 0.022f, 0f), way, R(0.05f, 0.17f)); }
        model.Part("Arm", null, Vector3.zero, s);
        Flames(model, fire);
        Lick(model, wick);
        Quiet(model.Part("Trail", null, Vector3.zero, Trail()));

        Vector3[] burns = { arm + V(0f, 0.2f, 0f) };
        Filth.Over(model, (at, way, color) => color.r > 0.9f ? color : Filth.Sooty(at, Filth.Dull(color, 0.92f, 0.5f + 0.75f * Field(at, 0.3f, 332)), burns));
        return model.Save();
    }

    // Leans over to one side as a whole, and every board to its own. Loose: the boards with a jar that bursts; open: the board on which one lies on its side. Gives the next free number.
    static int Case(Model model, float x, float half, float high, float lean, float[] boards, int seed, int number, int[] loose, int open, bool isPantry)
    {
        Quaternion leans = Quaternion.Euler(0f, 0f, lean);
        Vector3 stands = V(x, 0f, 0f);
        var frame = new Sculpt();
        Boards(frame, Wood.Times(0.7f), -half + 0.01f, half - 0.01f, 0.04f, high - 0.04f, 0.02f, 0.036f, 6);
        foreach (float side in Sides) Board(frame, Wood, side * (half - 0.017f) - 0.018f, side * (half - 0.017f) + 0.018f, 0f, high, 0.02f, Deep);
        Board(frame, Wood, -half - 0.05f, half + 0.05f, high, high + 0.035f, 0.02f, Deep + 0.03f);
        for (int b = 0; b < boards.Length; b++)
        {
            float Chance(int what) => Own(V(seed + b, what, 0f), 333);
            Quaternion tilt = Quaternion.Euler(0f, 0f, 3.4f * (Chance(0) - 0.5f));
            Vector3 up = V(0f, boards[b], 0f);
            int first = frame.Count;
            Board(frame, Pale.Times(0.8f), -half + 0.036f, half - 0.036f, -0.032f, 0f, 0.036f, Deep - 0.01f - 0.02f * Chance(1));
            Filth.Drips(frame, Front(Deep - 0.007f), -half * 0.8f, half * 0.8f, -0.003f, 0f, 0.13f, 3);
            frame.Move(first, up, tilt, 1f);

            if (isPantry && b >= LowestKept && b < LowestKept + Kept.Length)
            {
                Keeps(model, Kept[b - LowestKept], half, stands + leans * up, leans * tilt);
                continue;
            }
            float room = (b + 1 < boards.Length ? boards[b + 1] : high) - boards[b] - 0.11f;
            var jars = new Sculpt();
            int count = 0;
            float left = -half + 0.06f;
            for (int k = 0; k < 14; k++)
            {
                float C(int what) => Own(V(seed + b, k, what), 334);
                float r = Mathf.Lerp(0.05f, b == 0 ? 0.155f : 0.095f, C(1)), at = left + r;
                left += 2f * r + 0.014f + 0.035f * C(2);
                if (at + r > half - 0.055f) break;
                if (b == open && at > -0.3f - r && at < 0.24f + r) continue;
                float tall = Mathf.Min(room, r * Mathf.Lerp(2.1f, 3.7f, C(3)));
                JarKind kind = b == 0 && r > 0.11f ? JarKind.Backbone : Row[(seed / 100 * 5 + b * 4 + k) % Row.Length];
                Vector3 foot = V(at, 0f, Deep - 0.045f - r - 0.05f * C(4));
                if (count++ == 2 && loose.Contains(b))
                {
                    LooseJar(model, number++, stands + leans * (up + tilt * foot), leans * tilt, r, tall, kind, seed + b * 20 + k);
                    continue;
                }
                Jar(jars, foot, r, tall, kind, seed + b * 20 + k);
                if (r < 0.066f || C(5) < 0.45f) continue;
                // A paper with a sign for whoever can read it.
                var face = new WallFace(foot + V(0f, 0.018f, r * 1.03f), Quaternion.Euler(0f, 0f, 12f * (C(6) - 0.5f)) * Vector3.right, Vector3.forward);
                Flat(jars, Card.Times(0.5f + 0.4f * C(7)), face, -r * 0.5f, r * 0.5f, 0f, 0.045f);
                Sign(jars, HostInk.Times(0.6f), face, 0f, 0.022f, 0.0012f, 0.032f, k + b * 3 + seed / 100, 0.0016f);
            }
            if (b == open) Fallen(jars);
            jars.Move(0, up, tilt, 1f);
            jars.Move(0, stands, leans, 1f);
            model.Part("Jars", null, Vector3.zero, jars);
        }

        // On top stands what is too large for a board.
        int above = frame.Count;
        for (int i = 0; i < 3; i++)
        {
            float C(int what) => Own(V(seed, i, what), 335);
            float r = Mathf.Lerp(0.1f, 0.16f, C(0));
            Vector3 foot = V((i - 1) * half * 0.62f, high + 0.035f, 0.22f);
            if (i == 1) for (int k = 0; k < 4; k++) frame.Prism(Leather.Times(0.6f + 0.25f * k), foot + V(0f, 0.052f * k, 0f), H(0.15f, 0.11f), foot + V(0f, 0.052f * k + 0.048f, 0f), H(0.15f, 0.11f), Quaternion.Euler(0f, 40f * (C(k) - 0.5f), 0f));
            else frame.Lathe(Murks[(seed / 100 + i) % 6].Times(0.8f), foot, Vector3.up, 12, H(r * 0.7f, 0f), H(r, r * 0.6f), H(r * 0.95f, r * 1.4f), H(r * 0.6f, r * 1.9f), H(r * 0.68f, r * 2.05f), H(0f, r * 2f));
        }
        // Long bones that found no jar.
        for (int i = 0; i < 4; i++) Bit(frame, OldBone.Times(0.6f + 0.1f * i), V(-half * 0.7f + 0.09f * i, high + 0.05f + 0.03f * (i % 2), 0.12f), V(-half * 0.2f + 0.12f * i, high + 0.06f + 0.03f * (i % 2), 0.4f), 0.015f, 6);
        frame.Move(0, stands, leans, 1f);
        Vector3 corner = stands + leans * V(half - 0.09f, high - 0.12f, 0.3f);
        Filth.Cobweb(frame, corner, corner + V(0.07f, 0.1f, 0.09f), corner + V(-0.3f, 0.1f, 0.08f), corner + V(0.07f, -0.28f, 0.07f), corner + V(0.06f, 0f, -0.25f));
        model.Part("Case", null, Vector3.zero, frame);
        return number;
    }

    static void Keeps(Model model, Good[] goods, float half, Vector3 at, Quaternion turn)
    {
        var s = new Sculpt();
        float each = (2f * half - 0.1f) / goods.Length;
        for (int i = 0; i < goods.Length; i++)
        {
            float x = (i - (goods.Length - 1) / 2f) * each;
            model.Joint(PlaceOf + goods[i], null, at + turn * V(x, 0f, 0.27f), turn);
            // Hangs from the edge of the board, so that nothing stands before it.
            Ingredients.Label(s, new WallFace(V(x, -0.036f, Deep - 0.002f), Vector3.left, Vector3.forward), goods[i], each - 0.09f);
            if (goods[i] == Good.Tail) Ingredients.Tray(s, V(x, 0.001f, 0.27f), each / 2f - 0.02f, 0.085f);
        }
        s.Move(0, at, turn, 1f);
        model.Part("Names", null, Vector3.zero, s);
    }

    // The largest one of all lies open, and nobody took out what was in it.
    static void Fallen(Sculpt s)
    {
        Vector3 foot = V(0.2f, 0.092f, 0.24f), way = V(-1f, -0.01f, 0.22f);
        Vessel(s, Blown.Times(0.7f), 0f, foot, way, 14, H(0f, 0f), H(0.084f, 0f), H(0.092f, 0.012f), H(0.092f, 0.2f), H(0.078f, 0.23f), H(0.082f, 0.25f));
        s.Lathe(Cork, V(-0.2f, 0.004f, 0.32f), Vector3.up, 11, H(0.068f, 0f), H(0.072f, 0.02f), H(0f, 0.02f));
        // Over the edge, in threads.
        Flat(s, Slime, Vector3.up, V(-0.03f, 0.003f, 0.22f), V(-0.02f, 0.003f, 0.36f), V(-0.06f, 0.003f, 0.402f), V(-0.2f, 0.003f, 0.402f), V(-0.17f, 0.003f, 0.3f), V(-0.1f, 0.003f, 0.23f));
        for (int i = 0; i < 6; i++) { float x = -0.07f - i * 0.022f; Lean.Cord(s, Slime, new[] { V(x, 0.004f, 0.39f), V(x, -0.004f, 0.416f), V(x, -0.06f - 0.05f * (i * 3 % 4), 0.417f), V(x, -0.1f - 0.09f * (i * 3 % 4), 0.416f) }, t => Mathf.Lerp(0.008f, 0.0035f, t), 5); }
    }

    // From below the shelf over the floor towards the platform, where it was wiped out.
    static Sculpt Trail()
    {
        var s = new Sculpt();
        Vector3 from = V(-1.95f, 0.013f, 0.44f);
        Puddle(s, Slime, from + V(0f, 0f, 0.05f), 0.16f, 0.8f);
        Vector3[] path = Ironwork.Curve(26, t => from + V(0.95f * t + 0.13f * Mathf.Sin(t * 9f), 0.001f, 1.75f * t));
        Ironwork.Smear(s, Slime, path, 0.055f);
        // What it pulled itself along with.
        for (int i = 2; i < 24; i += 2)
            foreach (float side in Sides)
            {
                Vector3 at = path[i] + V(side * (0.1f + 0.02f * Mathf.Sin(i)), 0.002f, 0.02f * side);
                Lean.Stroke(s, Slime, at, at + V(side * 0.05f, 0f, 0.035f), Vector3.up, 0.006f);
            }
        return s;
    }
}
