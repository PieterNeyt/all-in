using System.Linq;
using UnityEditor;
using UnityEngine;

// What the library, the gallery and the clock room got later: the red books, the needle, late guests and somebody behind the dial.
public static class RoomThings
{
    public const string RedBook = "Rooms red book", Needle = "Rooms needle", Guest = "Rooms late guest", Shadow = "Rooms shadow";

    static readonly Paint Red = Paint.Of("#b3141d", 0.5f, 0f, 0.25f).With(Pattern.Leather, "#5c0a10", 1f), Brass = Paint.Of("#9a7238", 0.6f, 0.8f), Ink = Paint.Of("#151216", 0.35f), Pages = Paint.Of("#b8a888", 0.15f),
        Glow = Paint.Of("#ffcf6e", 0.4f, 0f, 2.2f), Black = Paint.Of("#09080a", 0.05f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);

    [MenuItem("Hotel/Parts/Rooms, later things")]
    public static void Build()
    {
        RedBookModel();
        NeedleModel();
        GuestModel();
        ShadowModel();
    }

    // Around its first point, seen from the side it looks at.
    static void Flat(Sculpt s, Paint paint, Vector3 normal, params Vector3[] shape)
    {
        int first = s.Count;
        foreach (Vector3 point in shape) s.Add(point, normal, paint);
        for (int i = 1; i < shape.Length - 1; i++) s.BothSides(first, first + i, first + i + 1);
    }

    // The spine looks along +z and the foot is at the origin, as with the book that stands alone.
    static void RedBookModel()
    {
        var model = new Model(RedBook);
        var s = new Sculpt();
        const float wide = 0.095f, high = 0.36f, deep = 0.24f;
        s.Box(Red, V(0f, high / 2f, -deep / 2f), V(wide / 2f, high / 2f, deep / 2f), 0.009f, null, 1);
        s.Prism(Pages, V(0f, high - 0.004f, -deep / 2f - 0.004f), H(wide / 2f - 0.01f, deep / 2f - 0.008f), V(0f, high + 0.001f, -deep / 2f - 0.004f), H(wide / 2f - 0.01f, deep / 2f - 0.008f));
        foreach (float y in new[] { 0.05f, 0.3f }) s.Prism(Brass, V(0f, y, 0f), H(wide / 2f - 0.004f, 0.003f), V(0f, y + 0.009f, 0f), H(wide / 2f - 0.004f, 0.003f));
        // It is shut, unlike the one on the lone book.
        s.Lathe(Brass, V(0f, 0.17f, -0.001f), Vector3.forward, 12, H(0.038f, 0f), H(0.038f, 0.004f), H(0.028f, 0.007f), H(0f, 0.008f));
        s.Prism(Ink, V(0f, 0.167f, 0.007f), H(0.027f, 0.003f), V(0f, 0.173f, 0.007f), H(0.027f, 0.003f));
        model.Part("Book", null, Vector3.zero, s);
        model.Save();
    }

    // Points along +z. The lights stand above each other, so that they can be counted from every side.
    static void NeedleModel()
    {
        var model = new Model(Needle);
        var s = new Sculpt();
        s.Beam(Glow, V(0f, 0f, -0.75f), V(0f, 0f, 0.4f), 0.045f, 0.03f);
        s.Lathe(Glow, V(0f, 0f, 0.36f), Vector3.forward, 12, H(0f, 0f), H(0.21f, 0.01f), H(0f, 0.5f));
        s.Lathe(Glow, V(0f, 0f, -0.8f), Vector3.forward, 12, H(0f, 0f), H(0.09f, 0.05f), H(0f, 0.1f));
        model.Part("Needle", null, Vector3.zero, s);
        for (int i = 0; i < 3; i++)
        {
            var light = new Sculpt();
            light.Lathe(Glow, V(0f, 0.2f + i * 0.24f, 0f), Vector3.up, 14, Enumerable.Range(0, 8).Select(k => k * Mathf.PI / 7f).Select(a => H(Mathf.Sin(a) * 0.08f, 0.08f - Mathf.Cos(a) * 0.08f)).ToArray());
            model.Part("Light " + (i + 1), null, Vector3.zero, light);
        }
        model.Save();
    }

    // In the manner of the supper: flat, and a little too large for the chair.
    static void GuestModel()
    {
        var model = new Model(Guest);
        var s = new Sculpt();
        void Shape(string color, float layer, params Vector2[] points) => Flat(s, Paint.Of(color, 0.3f), Vector3.forward, points.Select(p => V(p.x, p.y, layer)).ToArray());
        Vector2[] Round(float x, float y, float size, float flat) => Enumerable.Range(0, 20).Select(i => i * Mathf.PI / 10f).Select(a => H(x + Mathf.Cos(a) * size, y + Mathf.Sin(a) * size * flat)).ToArray();
        Shape("#2b2430", 0f, H(-0.075f, -0.15f), H(0.075f, -0.15f), H(0.045f, 0.13f), H(-0.045f, 0.13f));
        Shape("#a08c7a", 0.0035f, Round(0f, 0.17f, 0.048f, 1.2f));
        // This one looks at you, with wide eyes.
        foreach (float side in new[] { -1f, 1f })
        {
            Shape("#efe6c4", 0.007f, Round(side * 0.018f, 0.182f, 0.013f, 1f));
            Shape("#151216", 0.0085f, Round(side * 0.018f, 0.182f, 0.005f, 1f));
        }
        model.Part("Guest", null, Vector3.zero, s);
        model.Save();
    }

    // A hat, a head and shoulders as wide as a door, flat and black. The foot is at the origin.
    static void ShadowModel()
    {
        var model = new Model(Shadow);
        var s = new Sculpt();
        void Shape(params Vector2[] points) => Flat(s, Black, Vector3.back, points.Select(p => V(p.x, p.y, 0f)).ToArray());
        Shape(H(-1.05f, 0f), H(1.05f, 0f), H(1f, 1.2f), H(0.78f, 1.62f), H(0.2f, 1.85f), H(-0.2f, 1.85f), H(-0.78f, 1.62f), H(-1f, 1.2f));
        Shape(H(-0.17f, 1.7f), H(0.17f, 1.7f), H(0.15f, 2.1f), H(-0.15f, 2.1f));
        Shape(Enumerable.Range(0, 24).Select(i => i * Mathf.PI / 12f).Select(a => H(Mathf.Cos(a) * 0.34f, 2.35f + Mathf.Sin(a) * 0.45f)).ToArray());
        Shape(H(-0.72f, 2.56f), H(0.72f, 2.66f), H(0.7f, 2.72f), H(-0.74f, 2.62f));
        Shape(H(-0.36f, 2.6f), H(0.36f, 2.65f), H(0.4f, 3.3f), H(-0.36f, 3.24f));
        model.Part("Shadow", null, Vector3.zero, s);
        model.Save();
    }
}
