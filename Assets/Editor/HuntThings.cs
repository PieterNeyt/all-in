using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: the things of "Don't look away". Five keys of which you see from afar which one it is, a candle, the camera of the tourist and the hook.
public static class HuntThings
{
    static readonly Paint Gold = Paint.Of("#b08a3e", 0.55f, 0.75f).With(Pattern.Metal, "#6e5426", 3f), Iron = Castle.Iron, Bone = Paint.Of("#d8cba6", 0.4f), Hollow = Paint.Of("#0d0908", 0.1f), Red = Paint.Of("#a3202c", 0.85f), Green = Paint.Of("#3f8f63", 0.9f),
        Black = Paint.Of("#121013", 0.6f), Silver = Paint.Of("#b4b1a8", 0.72f, 0.9f), Glass = Paint.Of("#1b2c3a", 0.98f), Card = Paint.Of("#cfc09a", 0.12f), Ink = Paint.Of("#17110f", 0.4f), Yellow = Paint.Of("#d8a81e", 0.5f), Lamp = Paint.Of("#f2efe4", 0.9f),
        Wood = Paint.Of("#5a3a24", 0.35f).With(Pattern.Wood, "#38220f", 2f), Wax = Paint.Of("#cfc3a4", 0.4f), Wick = Paint.Of("#120d0c", 0.2f), Flame = Castle.Light.Times(1.6f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);

    public static readonly string[] KeyNames = { "Hunt key eye", "Hunt key skull", "Hunt key heart", "Hunt key hand", "Hunt key moon" };

    [MenuItem("Hotel/Hunt/Models")]
    public static void MakeAll()
    {
        KeyEye();
        KeySkull();
        KeyHeart();
        KeyHand();
        KeyMoon();
        Candle();
        Camera();
        Hook();
        AssetDatabase.SaveAssets();
    }

    static void Ball(Sculpt s, Paint paint, Vector3 middle, Vector3 half, int sides = 16) =>
        s.Sheet(paint, (r, c) =>
        {
            float up = (r - 0.5f) * Mathf.PI, round = c * 2f * Mathf.PI;
            Vector3 way = V(Mathf.Cos(round) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Sin(round) * Mathf.Cos(up));
            return (middle + Vector3.Scale(way, half), V(way.x / half.x, way.y / half.y, way.z / half.z).normalized);
        }, sides / 2 + 2, sides + 1);

    static Vector3[] Arc(Vector3 middle, float wide, float deep, float from = 0f, float to = 360f) => Enumerable.Range(0, 33).Select(i =>
    {
        float angle = Mathf.Lerp(from, to, i / 32f) * Mathf.Deg2Rad;
        return middle + V(Mathf.Cos(angle) * wide, 0f, Mathf.Sin(angle) * deep);
    }).ToArray();

    // Lies flat, 0.3 long and thicker than a real one, with its beard towards +z. What makes it special sits around the bow.
    static readonly Vector3 Bow = V(0f, 0.02f, -0.09f);

    static Sculpt Shaft(Paint paint, params float[] teeth)
    {
        var s = new Sculpt();
        s.Lathe(paint, V(0f, 0.02f, -0.045f), Vector3.forward, 20, H(0.014f, 0f), H(0.017f, 0.006f), H(0.011f, 0.014f), H(0.009f, 0.022f), H(0.009f, 0.176f), H(0.013f, 0.182f), H(0.013f, 0.19f), H(0f, 0.195f));
        for (int i = 0; i < teeth.Length; i++) s.Box(paint, V(teeth[i] / 2f + 0.006f, 0.02f, 0.085f + i * 0.02f), V(teeth[i] / 2f, 0.006f, 0.0065f), 0.002f);
        return s;
    }

    static GameObject Key(int which, Sculpt s)
    {
        var model = new Model(KeyNames[which]);
        model.Part("Key", null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject KeyEye()
    {
        Sculpt s = Shaft(Gold, 0.034f, 0.022f, 0.034f);
        s.Tube(Gold, 0.007f, 10, Arc(Bow, 0.058f, 0.04f));
        Ball(s, Bone, Bow, V(0.036f, 0.02f, 0.034f), 24);
        Ball(s, Green, Bow + V(0f, 0.012f, 0f), V(0.017f, 0.011f, 0.017f));
        Ball(s, Hollow, Bow + V(0f, 0.0185f, 0f), V(0.008f, 0.0055f, 0.008f));
        return Key(0, s);
    }

    public static GameObject KeySkull()
    {
        Sculpt s = Shaft(Iron, 0.022f, 0.036f);
        Ball(s, Bone, Bow + V(0f, 0.004f, -0.012f), V(0.043f, 0.026f, 0.042f), 24);
        s.Box(Bone, Bow + V(0f, 0f, 0.034f), V(0.022f, 0.013f, 0.014f), 0.006f);
        foreach (float side in new[] { -1f, 1f }) Ball(s, Hollow, Bow + V(side * 0.017f, 0.0225f, -0.002f), V(0.0115f, 0.008f, 0.0125f));
        Ball(s, Hollow, Bow + V(0f, 0.022f, 0.02f), V(0.005f, 0.006f, 0.008f));
        for (int i = 0; i < 4; i++) s.Box(Hollow, Bow + V((i - 1.5f) * 0.009f, 0.013f, 0.04f), V(0.0009f, 0.0016f, 0.007f), 0.0005f);
        return Key(1, s);
    }

    public static GameObject KeyHeart()
    {
        Sculpt s = Shaft(Gold, 0.03f, 0.03f);
        foreach (float side in new[] { -1f, 1f })
        {
            Ball(s, Red, Bow + V(side * 0.02f, 0f, -0.02f), V(0.028f, 0.018f, 0.026f), 20);
            // A vein that did not stay on the inside.
            s.Tube(Red.Times(0.6f), 0.004f, 8, Bow + V(side * 0.022f, 0.012f, -0.036f), Bow + V(side * 0.014f, 0.017f, -0.01f), Bow + V(side * 0.004f, 0.015f, 0.016f));
        }
        Ball(s, Red, Bow + V(0f, 0f, 0.008f), V(0.03f, 0.017f, 0.034f), 20);
        s.Tube(Red.Times(0.75f), 0.009f, 10, Bow + V(0f, 0.002f, -0.03f), Bow + V(0.006f, 0.004f, -0.052f), Bow + V(0.022f, 0.004f, -0.062f));
        return Key(2, s);
    }

    public static GameObject KeyHand()
    {
        Sculpt s = Shaft(Iron, 0.036f, 0.018f, 0.018f);
        Ball(s, Bone, Bow + V(0f, 0f, 0.012f), V(0.028f, 0.014f, 0.027f), 20);
        for (int i = 0; i < 4; i++)
        {
            float x = (i - 1.5f) * 0.014f, length = i == 3 ? 0.032f : 0.048f - Mathf.Abs(i - 1.2f) * 0.006f;
            s.Tube(Bone, new[] { Bow + V(x, 0.002f, -0.004f), Bow + V(x * 1.3f, 0.011f, -0.01f - length * 0.5f), Bow + V(x * 1.5f, 0.001f, -0.01f - length) }, t => Mathf.Lerp(0.0075f, 0.005f, t), 10);
        }
        s.Tube(Bone, new[] { Bow + V(0.018f, 0f, 0.014f), Bow + V(0.04f, 0.006f, -0.002f), Bow + V(0.046f, 0.002f, -0.02f) }, t => Mathf.Lerp(0.0085f, 0.0055f, t), 10);
        return Key(3, s);
    }

    public static GameObject KeyMoon()
    {
        Sculpt s = Shaft(Silver, 0.018f, 0.028f, 0.038f);
        s.Tube(Silver, Arc(Bow, 0.044f, 0.044f, 130f, 410f), t => Mathf.Lerp(0.002f, 0.013f, Mathf.Sin(t * Mathf.PI)), 12);
        Ball(s, Yellow, Bow + V(-0.004f, 0f, 0.004f), V(0.012f, 0.01f, 0.012f));
        return Key(4, s);
    }

    // Stands. The flame is its own part, so that it can lick and go out.
    public static GameObject Candle()
    {
        var model = new Model("Hunt candle");
        var s = new Sculpt();
        s.Lathe(Gold, Vector3.zero, Vector3.up, 36, H(0.05f, 0f), H(0.07f, 0.004f), H(0.078f, 0.016f), H(0.074f, 0.018f), H(0.06f, 0.008f), H(0.02f, 0.008f), H(0.017f, 0.034f), H(0.024f, 0.04f), H(0.024f, 0.046f), H(0f, 0.047f));
        s.Tube(Gold, 0.005f, 10, V(0.074f, 0.014f, 0f), V(0.098f, 0.032f, 0f), V(0.116f, 0.022f, 0f), V(0.106f, 0.007f, 0f), V(0.08f, 0.008f, 0f));
        s.Lathe(Wax, Vector3.up * 0.046f, Vector3.up, 24, H(0.017f, 0f), H(0.0165f, 0.1f), H(0.018f, 0.112f), H(0.013f, 0.115f), H(0f, 0.108f));
        for (int i = 0; i < 4; i++)
        {
            float angle = i * 1.7f, length = 0.02f + i * 0.014f;
            Vector3 way = V(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.0175f;
            s.Tube(Wax, 0.0034f, 8, way + Vector3.up * 0.156f, way + Vector3.up * (0.156f - length));
        }
        s.Tube(Wick, 0.0016f, 6, Vector3.up * 0.15f, Vector3.up * 0.17f);
        model.Part("Holder", null, Vector3.zero, s);
        var fire = new Sculpt();
        fire.Lathe(Flame, Vector3.zero, Vector3.up, 16, H(0f, -0.004f), H(0.008f, 0.004f), H(0.011f, 0.016f), H(0.007f, 0.034f), H(0.003f, 0.05f), H(0f, 0.062f));
        model.Part("Flame", null, Vector3.up * 0.168f, fire);
        return model.Save();
    }

    // Looks towards +z, with the strap still around it.
    public static GameObject Camera()
    {
        var model = new Model("Hunt camera");
        var s = new Sculpt();
        s.Box(Black, V(0f, 0.045f, 0f), V(0.075f, 0.043f, 0.026f), 0.008f, null, 3);
        s.Box(Yellow, V(0f, 0.052f, 0f), V(0.0765f, 0.012f, 0.0272f), 0.003f);
        s.Lathe(Silver, V(0f, 0.044f, 0.024f), Vector3.forward, 28, H(0.031f, 0f), H(0.031f, 0.012f), H(0.027f, 0.014f), H(0.027f, 0.034f), H(0.022f, 0.036f), H(0.02f, 0.028f));
        s.Lathe(Glass, V(0f, 0.044f, 0.05f), Vector3.forward, 24, H(0.021f, 0f), H(0.014f, 0.005f), H(0f, 0.007f));
        // The flash is far too large for it, just like the hat of the tourist.
        s.Box(Black, V(-0.03f, 0.112f, -0.002f), V(0.036f, 0.026f, 0.02f), 0.006f);
        s.Box(Lamp, V(-0.03f, 0.112f, 0.018f), V(0.03f, 0.02f, 0.003f), 0.002f);
        s.Lathe(Red, V(0.046f, 0.088f, 0f), Vector3.up, 16, H(0.009f, 0f), H(0.009f, 0.007f), H(0f, 0.009f));
        s.Tube(Wood, 0.0045f, 8, V(-0.075f, 0.07f, 0f), V(-0.115f, 0.03f, 0.02f), V(-0.1f, 0.004f, 0.07f), V(0f, 0.004f, 0.1f), V(0.1f, 0.004f, 0.07f), V(0.115f, 0.03f, 0.02f), V(0.075f, 0.07f, 0f));
        model.Part("Camera", null, Vector3.zero, s);
        return model.Save();
    }

    // Hangs from its origin: 2.4 of chain, a hook, and a coat hanger for whoever is in the coat. The ticket says nineteen.
    public static GameObject Hook()
    {
        var model = new Model("Hunt hook");
        var s = new Sculpt();
        s.Lathe(Iron, Vector3.zero, Vector3.down, 24, H(0.11f, 0f), H(0.11f, 0.02f), H(0.05f, 0.04f), H(0f, 0.045f));
        const float pitch = 0.075f;
        const int links = 31;
        for (int i = 0; i < links; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 90f, 0f);
            Vector3 middle = Vector3.down * (0.07f + i * pitch);
            s.Tube(Iron, 0.0075f, 8, Enumerable.Range(0, 17).Select(k => middle + turn * V(Mathf.Cos(k / 8f * Mathf.PI) * 0.026f, Mathf.Sin(k / 8f * Mathf.PI) * 0.048f, 0f)).ToArray());
        }
        Vector3 end = Vector3.down * (0.07f + links * pitch);
        s.Tube(Iron, new[] { end + V(0f, 0.04f, 0f), end + V(0f, -0.06f, 0f), end + V(0.05f, -0.12f, 0f), end + V(0.045f, -0.2f, 0f), end + V(-0.02f, -0.235f, 0f), end + V(-0.075f, -0.19f, 0f), end + V(-0.085f, -0.13f, 0f) }, t => Mathf.Lerp(0.02f, 0.004f, t * t), 14);
        // The shoulders of the hanger.
        Vector3 bar = end + V(-0.015f, -0.215f, 0f);
        s.Tube(Wood, new[] { bar + V(0f, -0.09f, 0.27f), bar + V(0f, -0.02f, 0.12f), bar, bar + V(0f, -0.02f, -0.12f), bar + V(0f, -0.09f, -0.27f) }, _ => 0.017f, 14);
        s.Tube(Iron, 0.003f, 6, bar + V(0.012f, -0.02f, 0.14f), bar + V(0.05f, -0.09f, 0.155f));
        s.Box(Card, bar + V(0.05f, -0.135f, 0.155f), V(0.0025f, 0.045f, 0.03f), 0.001f);
        s.Tube(Ink, 0.0028f, 6, bar + V(0.0535f, -0.115f, 0.168f), bar + V(0.0535f, -0.155f, 0.168f));
        s.Tube(Ink, 0.0028f, 6, Enumerable.Range(0, 13).Select(k => bar + V(0.0535f, -0.127f + Mathf.Sin(k / 6f * Mathf.PI) * 0.011f, 0.148f + Mathf.Cos(k / 6f * Mathf.PI) * 0.009f)).ToArray());
        s.Tube(Ink, 0.0028f, 6, bar + V(0.0535f, -0.127f, 0.139f), bar + V(0.0535f, -0.155f, 0.139f));
        model.Part("Hook", null, Vector3.zero, s);
        return model.Save();
    }
}
