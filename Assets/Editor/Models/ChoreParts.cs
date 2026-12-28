using System.Linq;
using UnityEngine;
using static Stonework;

// What the tasks of the dining hall and the two corridors have in common: their materials, an arm, and somebody under a sheet.
public static class ChoreParts
{
    public const string Shape = "Chore shape", Arm = "Chore arm";

    public static readonly Paint Iron = Paint.Of("#25262a", 0.4f, 0.6f).With(Pattern.Metal, "#121317", 0.6f), Steel = Paint.Of("#7d8088", 0.6f, 0.8f).With(Pattern.Metal, "#43464d", 0.6f),
        Oak = Paint.Of("#4a3524", 0.2f).With(Pattern.Wood, "#2a1c11", 0.7f), Old = Paint.Of("#2f241a", 0.12f).With(Pattern.Wood, "#17110b", 0.8f);

    static readonly Paint Sheet = Paint.Of("#6a6353", 0.03f).With(Pattern.Cloth, "#35302a", 1f), Dead = Paint.Of("#6a6a5c", 0.12f).With(Pattern.Skin, "#33342c", 1f), Nail = Paint.Of("#191310", 0.3f);
    static readonly Color Brown = new Color(0.016f, 0.004f, 0.003f);

    public static GameObject[] All() => new[] { ShapeModel(), ArmModel() };

    // Two metres, and the head lies on one shoulder. Looks along +z.
    static GameObject ShapeModel()
    {
        var model = new Model(Shape);
        var s = new Sculpt();
        Shrouded.Cover(s, Sheet, new[]
        {
            (V(0.09f, 2.08f, 0.09f), 0.002f, 0.002f, 0.002f), (V(0.088f, 2.06f, 0.088f), 0.06f, 0.07f, 0.07f), (V(0.075f, 1.97f, 0.08f), 0.09f, 0.112f, 0.105f), (V(0.055f, 1.86f, 0.05f), 0.082f, 0.1f, 0.1f), (V(0.03f, 1.8f, 0.01f), 0.1f, 0.09f, 0.11f),
            (V(0f, 1.73f, -0.02f), 0.2f, 0.11f, 0.12f), (V(0f, 1.55f, 0f), 0.235f, 0.14f, 0.14f), (V(0f, 1.2f, 0.01f), 0.2f, 0.13f, 0.13f), (V(0f, 0.95f, 0f), 0.215f, 0.15f, 0.15f), (V(0.01f, 0.5f, 0.02f), 0.22f, 0.17f, 0.15f), (V(0.02f, 0.03f, 0.03f), 0.27f, 0.23f, 0.21f),
        }, 25, 2f, 0.12f);
        s.Shade(0, (at, way, color) =>
        {
            float near(float x, float y, float size) => 1f - Mathf.SmoothStep(0f, 1f, (V(at.x - x, at.y - y, 0f).magnitude - size * 0.4f) / size);
            float deep = way.z < 0.2f || at.y < 1.78f ? 0f : Mathf.Max(near(0.062f, 1.885f, 0.055f), Mathf.Max(near(0.035f, 1.975f, 0.035f), near(0.115f, 1.965f, 0.035f)));
            float hem = Mathf.SmoothStep(0f, 1f, (0.55f - at.y + 0.5f * (Field(at, 0.2f, 201) - 0.5f)) / 0.5f);
            return Color.Lerp(color, Brown, Mathf.Max(0.85f * deep, 0.8f * hem)) * Mathf.Lerp(0.6f, 1.15f, Field(at, 0.3f, 202));
        });
        // One arm came out from under it.
        s.Tube(Dead, new[] { V(-0.17f, 1.5f, 0.1f), V(-0.27f, 1.2f, 0.13f), V(-0.26f, 0.95f, 0.2f) }, t => Mathf.Lerp(0.04f, 0.024f, t), 9);
        Shrouded.Hand(s, V(-0.26f, 0.95f, 0.2f), Quaternion.Euler(8f, 60f, 0f));
        model.Part("Sheet", null, Vector3.zero, s);
        return model.Save();
    }

    // Lies along +z from the elbow, 0.42 long with its fingers, palm down.
    static GameObject ArmModel()
    {
        var model = new Model(Arm);
        var s = new Sculpt();
        s.Tube(Dead, new[] { V(0.02f, -0.03f, -0.25f), V(0.012f, -0.012f, -0.08f), V(0.004f, 0f, 0.08f), V(0f, 0.004f, 0.22f) }, t => Mathf.Lerp(0.043f, 0.025f, t) + 0.004f * Mathf.Sin(t * 9f), 10);
        Shrouded.Hand(s, V(0f, 0.004f, 0.22f), Quaternion.Euler(-82f, 0f, 0f));
        s.Shade(0, (at, way, color) => Color.Lerp(color, Brown, 0.75f * Mathf.SmoothStep(0f, 1f, (at.z - 0.3f + 0.12f * Field(at, 0.05f, 203)) / 0.16f) + 0.35f * Mathf.Clamp01(Field(at, 0.12f, 204) - 0.4f)));
        model.Part("Skin", null, Vector3.zero, s);
        return model.Save();
    }

    public static void Bolt(Sculpt s, Vector3 at, Vector3 axis, float size) =>
        s.Lathe(Iron, at, axis, 6, H(size, 0f), H(size, size * 0.7f), H(size * 0.55f, size * 0.95f), H(0.0005f, size));
}
