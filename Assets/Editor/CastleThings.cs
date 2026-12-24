using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: the few things only the walk through the castle has: three candles above a door, what lies behind the stone, and who is in there.
public static class CastleThings
{
    static readonly Paint Iron = Castle.Iron, Wax = Paint.Of("#cfc3a4", 0.4f), Wick = Paint.Of("#120d0c", 0.2f), Flame = Castle.Light.Times(1.6f), Stone = Paint.Of("#6d6670", 0.1f).With(Pattern.Masonry, "#2f2a33", 1f), Block = Paint.Of("#7a727d", 0.12f).With(Pattern.Stone, "#514a53", 0.55f),
        Boards = Paint.Of("#3b291d", 0.15f).With(Pattern.Wood, "#1a110b", 1f), Paper = Paint.Of("#40323a", 0.08f).With(Pattern.Paper, "#2c2129", 1.6f), Pyjama = Paint.Of("#8d93a3", 0.06f), Stripe = Paint.Of("#4c5570", 0.06f), Skin = Paint.Of("#c9a892", 0.35f),
        Pale = Paint.Of("#b9b3a4", 0.5f), White = Paint.Of("#d9d4c6", 0.95f), Iris = Paint.Of("#6b7a3c", 0.95f), Pupil = Paint.Of("#050404", 0.98f), Linen = Paint.Of("#c6bda9", 0.05f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);

    public static void MakeAll()
    {
        Shelf();
        Wall();
        Cell();
        Sleeper();
        Peeper();
        Pillow();
        AssetDatabase.SaveAssets();
    }

    // Origin on the wall, z towards the room. Every flame turns on its wick.
    static void Shelf()
    {
        var model = new Model("Castle candle shelf");
        var s = new Sculpt();
        s.Box(Iron, V(0f, -0.015f, 0.09f), V(0.36f, 0.012f, 0.075f), 0.005f);
        foreach (float side in new[] { -0.26f, 0.26f }) s.Tube(Iron, 0.009f, 8, V(side, -0.14f, 0.01f), V(side, -0.11f, 0.06f), V(side, -0.03f, 0.13f));
        float[] high = { 0.15f, 0.11f, 0.17f };
        for (int i = 0; i < 3; i++)
        {
            Vector3 foot = V((i - 1) * 0.22f, -0.003f, 0.09f);
            s.Lathe(Iron, foot, Vector3.up, 16, H(0.05f, 0f), H(0.055f, 0.012f), H(0.03f, 0.012f), H(0f, 0.012f));
            s.Lathe(Wax, foot, Vector3.up, 14, H(0.034f, 0.01f), H(0.029f, 0.04f), H(0.027f, high[i] - 0.01f), H(0.021f, high[i]), H(0f, high[i] - 0.006f));
            s.Tube(Wick, 0.0025f, 5, foot + V(0f, high[i] - 0.006f, 0f), foot + V(0.002f, high[i] + 0.018f, 0f));
        }
        model.Part("Shelf", null, Vector3.zero, s);
        for (int i = 0; i < 3; i++)
        {
            var flame = new Sculpt();
            flame.Lathe(Flame, Vector3.zero, Vector3.up, 10, H(0f, 0f), H(0.011f, 0.012f), H(0.014f, 0.026f), H(0.009f, 0.052f), H(0f, 0.085f));
            model.Part($"Flame {i + 1}", null, V((i - 1) * 0.22f, high[i] + 0.008f, 0.09f), flame);
        }
        model.Save();
    }

    // Fills the hole of a doorway. It has always been there.
    static void Wall()
    {
        var model = new Model("Castle bare wall");
        var random = new System.Random(5);
        var s = new Sculpt();
        s.Box(Stone, V(0f, 1.89f, -0.2f), V(1.49f, 1.89f, 0.2f), 0.01f);
        // A few stones stand out, so that it does not look painted.
        for (int i = 0; i < 26; i++)
        {
            var half = V(0.1f + 0.14f * (float)random.NextDouble(), 0.07f + 0.05f * (float)random.NextDouble(), 0.02f);
            float x = Mathf.Lerp(-1.48f + half.x, 1.48f - half.x, (float)random.NextDouble()), y = Mathf.Lerp(half.y, 3.2f, (float)random.NextDouble());
            s.Box(Block.Times(0.75f + 0.3f * (float)random.NextDouble()), V(x, y, 0f), half, 0.012f);
        }
        model.Part("Wall", null, Vector3.zero, s);
        model.Save();
    }

    // A small room that is only looked into. Its opening is the hole of the doorway, z points out of it.
    static void Cell()
    {
        const float half = 1.9f, deep = 3.8f, high = 3.8f, thick = 0.05f;
        var model = new Model("Castle cell");
        var s = new Sculpt();
        s.Box(Boards, V(0f, -thick, -deep / 2f), V(half, thick, deep / 2f), 0f, null, 1);
        s.Box(Paper, V(0f, high / 2f, -deep - thick), V(half, high / 2f, thick), 0f, null, 1);
        foreach (float side in new[] { -1f, 1f })
        {
            s.Box(Paper, V(side * (half + thick), high / 2f, -deep / 2f), V(thick, high / 2f, deep / 2f), 0f, null, 1);
            s.Box(Boards.Times(0.7f), V(side * (half - 0.02f), 0.09f, -deep / 2f), V(0.02f, 0.09f, deep / 2f), 0.008f);
        }
        s.Box(Boards.Times(0.7f), V(0f, 0.09f, -deep + 0.02f), V(half, 0.09f, 0.02f), 0.008f);
        s.Box(Boards.Times(0.5f), V(0f, high + thick, -deep / 2f), V(half, thick, deep / 2f), 0f, null, 1);
        model.Part("Cell", null, Vector3.zero, s);
        model.Save();
    }

    // Somebody who got up at seven. Stands, looks along +z, and has a face nobody is going to see.
    static void Sleeper()
    {
        var model = new Model("Castle sleeper");
        var s = new Sculpt();
        foreach (float side in new[] { -1f, 1f })
        {
            new Volume().Limb(V(side * 0.09f, 0.86f, 0f), V(side * 0.095f, 0.1f, 0f), 0.092f, 0.075f).Skin(s, Pyjama, 0.02f);
            new Volume().Ball(V(side * 0.095f, 0.035f, 0.05f), V(0.045f, 0.035f, 0.12f)).Skin(s, Skin, 0.014f);
            new Volume().Limb(V(side * 0.2f, 1.36f, 0f), V(side * 0.255f, 1.08f, 0.01f), 0.062f, 0.055f).Limb(V(side * 0.255f, 1.08f, 0.01f), V(side * 0.25f, 0.84f, 0.05f), 0.055f, 0.052f).Skin(s, Pyjama, 0.018f);
            new Volume().Ball(V(side * 0.25f, 0.765f, 0.06f), V(0.028f, 0.065f, 0.036f)).Skin(s, Skin, 0.012f);
        }
        var chest = new Volume().Ball(V(0f, 0.93f, 0f), V(0.17f, 0.15f, 0.12f)).Ball(V(0f, 1.22f, -0.01f), V(0.19f, 0.26f, 0.125f), 0.1f).Limb(V(-0.17f, 1.38f, 0f), V(0.17f, 1.38f, 0f), 0.06f, 0.06f, 0.06f);
        chest.Skin(s, Pyjama, 0.022f);
        // Stripes down the back.
        for (int i = -3; i <= 3; i++)
        {
            Vector3[] line = Enumerable.Range(0, 9).Select(k => chest.Touch(V(i * 0.045f, Mathf.Lerp(0.86f, 1.36f, k / 8f), -0.6f), Vector3.forward) + V(0f, 0f, -0.002f)).ToArray();
            s.Tube(Stripe, line, _ => 0.006f, 5);
        }
        // Tired, so the head hangs a little against the wall.
        new Volume().Limb(V(0f, 1.42f, 0f), V(0f, 1.52f, 0.02f), 0.05f, 0.048f).Ball(V(0f, 1.6f, 0.05f), V(0.082f, 0.11f, 0.1f)).Skin(s, Skin, 0.014f);
        foreach (float side in new[] { -1f, 1f }) new Volume().Ball(V(side * 0.085f, 1.59f, 0.045f), V(0.012f, 0.03f, 0.02f)).Skin(s, Skin, 0.008f);
        s.Tube(Stripe, new[] { V(0f, 1.63f, 0.05f), V(0f, 1.72f, 0.03f), V(0.03f, 1.77f, -0.04f), V(0.07f, 1.7f, -0.13f), V(0.09f, 1.58f, -0.15f) }, t => Mathf.Lerp(0.1f, 0.02f, t), 16);
        new Volume().Ball(V(0.09f, 1.55f, -0.15f), V(0.03f, 0.03f, 0.03f)).Skin(s, Linen, 0.01f);
        model.Part("Body", null, Vector3.zero, s);
        model.Save();
    }

    // Half a face that comes around the edge of a door. The eye looks along +z.
    static void Peeper()
    {
        var model = new Model("Castle peeper");
        var s = new Sculpt();
        new Volume().Ball(V(0f, 0f, -0.05f), V(0.085f, 0.13f, 0.09f)).Ball(V(0f, 0.045f, 0.03f), V(0.05f, 0.02f, 0.018f), 0.03f).CarveBall(V(0f, 0f, 0.045f), V(0.03f, 0.024f, 0.03f)).Skin(s, Pale, 0.008f);
        model.Part("Head", null, Vector3.zero, s);
        var eye = new Sculpt();
        eye.Lathe(White, V(0f, 0f, -0.024f), Vector3.forward, 24, Enumerable.Range(0, 13).Select(i => H(Mathf.Sin(i * Mathf.PI / 12f) * 0.024f, 0.024f - Mathf.Cos(i * Mathf.PI / 12f) * 0.024f)).ToArray());
        eye.Lathe(Iris, V(0f, 0f, 0.0215f), Vector3.forward, 20, H(0.0105f, 0f), H(0.009f, 0.002f), H(0f, 0.0025f));
        eye.Lathe(Pupil, V(0f, 0f, 0.0236f), Vector3.forward, 14, H(0.0045f, 0f), H(0f, 0.0012f));
        model.Part("Eye", null, V(0f, 0f, 0.03f), eye);
        model.Save();
    }

    static void Pillow()
    {
        var model = new Model("Castle pillow");
        var s = new Sculpt();
        new Volume().Block(Vector3.zero, V(0.27f, 0.17f, 0.03f), 0.03f).Ball(Vector3.zero, V(0.22f, 0.13f, 0.09f), 0.08f).Skin(s, Linen, 0.02f);
        model.Part("Pillow", null, Vector3.zero, s);
        model.Save();
    }
}
