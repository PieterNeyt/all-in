using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What hangs between the portraits instead of the same five pictures again, and who stands in the empty frame.
public static partial class PortraitGallery
{
    const string Turned = "Portrait gallery turned ", Scratched = "Portrait gallery scratched ", Nearer = "Portrait gallery nearer ";
    static readonly Paint Bare = Paint.Of("#57442f", 0.05f).With(Pattern.Wood, "#22180f", 1f), Backside = Paint.Of("#6a5a40", 0.03f).With(Pattern.Cloth, "#34291a", 1f), Black = Paint.Of("#070605", 0.04f), Eye = Paint.Of("#c9a24a", 0.5f, 0f, 0.25f);

    // Where a picture was taken away, on the right wall (1) and the left (-1).
    static readonly (float side, float z, float v, float half, float high)[] Gone = { (1f, -4.52f, 4.95f, 0.5f, 0.3f), (1f, -7.97f, 4.7f, 0.5f, 0.3f), (-1f, 6.47f, 3.25f, 0.24f, 0.3f) };

    static GameObject[] Dread() => new[] { Turn(1, H(0.36f, 0.45f), 2f), Turn(2, H(0.5f, 0.29f), -1.5f), Scratch(1, H(0.36f, 0.45f), -2f, "#2b2620", "#4a2a20"), Scratch(2, H(0.36f, 0.45f), 1.5f, "#26302f", "#33343f"), Corridor(1, H(0.25f, 0.46f), 0.62f), Corridor(2, H(0.2f, 0.26f), 1.25f), SupperOver() };

    static GameObject Hung(string name, float tilt, Sculpt s)
    {
        var model = new Model(name);
        model.Part("Painting", null, Vector3.zero, s, Quaternion.Euler(0f, 0f, tilt));
        return model.Save();
    }

    // Four mitred bars, without the carving that nobody sees between the others.
    static void Bars(Sculpt s, Shape shape, Vector2 half, Paint paint, float wide) =>
        Moulding(s, paint, Outline(shape, half), H(wide, 0f), H(wide, wide * 0.3f), H(wide * 0.75f, wide * 0.45f), H(wide * 0.3f, wide * 0.55f), H(0f, wide * 0.3f), H(-0.004f, 0.01f));

    // With its face to the wall. Somebody did not want to be looked at.
    static GameObject Turn(int number, Vector2 half, float tilt)
    {
        var s = new Sculpt();
        var f = new WallFace(Vector3.zero, Vector3.right, Vector3.forward);
        Flat(s, Backside, f, -half.x, half.x, -half.y, half.y, 0.03f);
        const float bar = 0.045f, wide = 0.075f;
        foreach (float side in Sides)
        {
            Block(s, Bare.Times(0.8f), f, side < 0f ? -half.x - wide : half.x, side < 0f ? -half.x : half.x + wide, -half.y - wide, half.y + wide, 0f, 0.07f, 0.012f);
            Block(s, Bare.Times(0.7f), f, -half.x, half.x, side < 0f ? -half.y - wide : half.y, side < 0f ? -half.y : half.y + wide, 0f, 0.07f, 0.012f);
        }
        Flat(s, Bare, f, -bar, bar, -half.y, half.y, 0.045f);
        foreach (float side in Sides) Flat(s, Black, f, side * bar - 0.004f, side * bar + 0.004f, -half.y, half.y, 0.046f);
        // The wire it hangs on, and a paper of the maker, half torn off.
        foreach (float side in Sides) Flat(s, Ink, Vector3.forward, V(side * half.x, half.y * 0.55f, 0.075f), V(side * half.x, half.y * 0.55f + 0.008f, 0.075f), V(0f, half.y + wide + 0.02f, 0.075f), V(0f, half.y + wide + 0.01f, 0.075f));
        Flat(s, Chalk.Times(0.8f), Vector3.forward, V(-half.x * 0.85f, half.y * 0.25f, 0.034f), V(-half.x * 0.35f, half.y * 0.2f, 0.034f), V(-half.x * 0.3f, half.y * 0.62f, 0.034f), V(-half.x * 0.5f, half.y * 0.7f, 0.034f), V(-half.x * 0.85f, half.y * 0.6f, 0.034f));
        Filth.Hand(s, f, half.x * 0.55f, -half.y * 0.25f, 0.034f, 14f * (number * 2 - 3), 0.25f, true);
        Filth.Nails(s, f, -half.x * 0.55f, -half.y * 0.2f, 0.034f, half.y * 0.6f, 0.2f, false);
        return Hung(Turned + number, tilt, s);
    }

    // A guest who did not stay the night. His shoulders are left, his face is not.
    static GameObject Scratch(int number, Vector2 half, float tilt, string ground, string coat)
    {
        var s = new Sculpt();
        var f = new WallFace(Vector3.zero, Vector3.right, Vector3.forward);
        Flat(s, Paint.Of(ground, 0.15f), f, -half.x, half.x, -half.y, half.y, 0.02f);
        Cut(s, coat, 1, H(-0.31f, -half.y), H(0.31f, -half.y), H(0.27f, -0.24f), H(0.1f, -0.13f), H(-0.1f, -0.13f), H(-0.27f, -0.24f));
        Cut(s, "#6d5644", 2, H(-0.06f, -0.2f), H(0.06f, -0.2f), H(0.06f, 0f), H(-0.06f, 0f));
        Cut(s, "#7d6450", 2, Enumerable.Range(0, 10).Select(i => H(Mathf.Cos(i * Mathf.PI / 5f) * 0.13f, 0.1f + Mathf.Sin(i * Mathf.PI / 5f) * 0.18f)).ToArray());
        // Four claws went through the canvas. It is black behind, and the cloth curls out.
        for (int i = 0; i < 4; i++)
        {
            float x = -0.17f + i * 0.11f, lean = number == 1 ? -0.16f : 0.13f, top = 0.33f - 0.04f * Own(V(number, i, 1f), 7), low = -0.12f - 0.2f * Own(V(number, i, 2f), 7), wide = 0.022f + 0.012f * Own(V(number, i, 3f), 7);
            Vector3 At(float t, float aside, float d) => V(x + lean * (t - 0.5f) + aside, Mathf.Lerp(top, low, t), d);
            Flat(s, Black, Vector3.forward, At(0f, 0f, 0.046f), At(0.45f, wide, 0.046f), At(1f, 0f, 0.046f), At(0.45f, -wide, 0.046f));
            Flat(s, Backside.Times(1.1f), V(1f, 0.3f, 1f), At(0.05f, 0f, 0.046f), At(0.45f, wide, 0.046f), At(0.6f, wide + 0.03f, 0.085f));
            Flat(s, Backside.Times(0.8f), V(1f, -0.3f, 1f), At(0.45f, wide, 0.046f), At(0.95f, 0f, 0.046f), At(0.6f, wide + 0.03f, 0.085f));
        }
        Bars(s, Shape.Square, half, Gold, 0.1f);
        return Hung(Scratched + number, tilt, s);
    }

    // The corridor of painting 2 again, but whoever waits at the end came closer.
    static GameObject Corridor(int number, Vector2 half, float size)
    {
        var s = new Sculpt();
        Flat(s, Paint.Of("#5b5160", 0.2f), Vector3.forward, Outline(Shape.Pointed, half).Select(p => V(p.x, p.y, 0.02f)).ToArray());
        string[] deeper = { "#4c4452", "#3b3542", "#2b2631", "#1b1820", "#0d0b10" };
        for (int i = 0; i < deeper.Length; i++)
        {
            float k = 0.84f - i * 0.15f;
            Cut(s, deeper[i], i + 1, Outline(Shape.Pointed, half * k).Select(p => p + H(0f, -0.036f * half.y * i)).ToArray());
        }
        // Closest by there is only his head left in the picture.
        Vector2 foot = number == 1 ? H(0f, -half.y * 0.72f) : H(0.01f, -1.057f * size);
        float low = -half.y, wide = half.x;
        Vector2 Inside(Vector2 p) => H(Mathf.Clamp(p.x, -wide, wide), Mathf.Max(p.y, low));
        foreach (Vector2[] piece in Dragged.Horned)
        {
            Vector2[] shape = piece.Select(p => Inside(foot + p * size)).ToArray();
            if (shape.Max(p => p.y) > low + 0.001f) Flat(s, Black, Vector3.forward, shape.Select(p => V(p.x, p.y, 0.09f)).ToArray());
        }
        foreach (float side in Sides)
        {
            Vector2 at = foot + H(side * 0.032f, 0.945f) * size;
            Flat(s, Eye, Vector3.forward, Enumerable.Range(0, 8).Select(i => V(at.x + Mathf.Cos(i * Mathf.PI / 4f) * 0.017f * size, at.y + Mathf.Sin(i * Mathf.PI / 4f) * 0.017f * size, 0.092f)).ToArray());
            Flat(s, Black, Vector3.forward, Enumerable.Range(0, 5).Select(i => V(at.x + Mathf.Cos(i * Mathf.PI / 2.5f) * 0.005f * size, at.y + Mathf.Sin(i * Mathf.PI / 2.5f) * 0.005f * size, 0.094f)).ToArray());
        }
        Bars(s, Shape.Pointed, half, GoldDark, 0.09f);
        return Hung(Nearer + number, number == 1 ? 1.5f : -3f, s);
    }

    // The supper above the other door, later that night: all chairs are empty, and one lies on its side.
    static GameObject SupperOver() => Scene("Portrait gallery supper over", Shape.Square, H(1.45f, 0.5f), 0.17f, -1.5f, "#6a5450", Gold, s =>
    {
        Bar(s, "#40302f", 1, -1.44f, 1.44f, -0.49f, 0.02f);
        for (int i = 0; i < 11; i++)
        {
            float x = (i - 5) * 0.24f;
            if (i == 5) continue;
            float lean = i == 2 ? 0.1f : i == 8 ? -0.07f : 0f;
            Cut(s, "#431a20", 2, H(x - 0.075f, -0.15f), H(x + 0.075f, -0.15f), H(x + 0.068f + lean, 0.24f), H(x + lean, 0.33f), H(x - 0.068f + lean, 0.24f));
        }
        foreach (Vector2[] piece in Dragged.Horned.Where(p => p.Max(c => c.y) > 0.4f)) Cut(s, "#060505", 4, piece.Select(p => H(p.x * 0.95f, Mathf.Max(-0.2f, p.y * 0.95f - 0.6f))).ToArray());
        foreach (float side in Sides) Disc(s, "#c9a24a", 5, H(side * 0.03f, 0.3f), 0.013f);
        Bar(s, "#4a1018", 5, -1.36f, 1.36f, -0.4f, -0.14f, 0.05f);
        Bar(s, "#5e1a22", 6, -1.32f, 1.32f, -0.19f, -0.135f, 0.012f);
        // What ran over the edge of the table.
        foreach ((float x, float low, float wide) in new[] { (-0.8f, -0.36f, 0.05f), (-0.3f, -0.42f, 0.07f), (0.42f, -0.33f, 0.04f), (0.95f, -0.4f, 0.06f) })
            Cut(s, "#150303", 7, H(x - wide, -0.14f), H(x + wide, -0.14f), H(x + wide * 0.5f, low * 0.8f), H(x, low), H(x - wide * 0.5f, low * 0.8f));
    });

    // On wall and floor of the room itself.
    static void Marks(Sculpt s)
    {
        // Burnt into the cloth inside the empty frame. The hole in the wall is his body.
        WallFace f = SideWall(1f);
        const float d = 0.046f, size = 2.02f;
        void On(Paint paint, float lift, IEnumerable<Vector2> shape) => Flat(s, paint, f.Out, shape.Select(p => f.At(p.x, p.y, lift)).ToArray());
        foreach (Vector2[] piece in Dragged.Horned.Where(p => p.Min(c => c.y) > 0.8f)) On(Black, d, piece.Select(p => H(p.x * size * 1.15f, p.y * size + 0.05f)));
        On(Black, d, new[] { H(-0.5f, 1.775f), H(0.5f, 1.775f), H(0.44f, 1.84f), H(0.12f, 1.88f), H(-0.12f, 1.88f), H(-0.44f, 1.84f) });
        foreach (float side in Sides) On(Eye, d + 0.002f, Enumerable.Range(0, 8).Select(i => H(side * 0.07f + Mathf.Cos(i * Mathf.PI / 4f) * 0.022f, 1.96f + Mathf.Sin(i * Mathf.PI / 4f) * 0.022f)));

        // Cleaner than the rest, and a nail.
        foreach ((float side, float z, float v, float half, float high) in Gone)
        {
            WallFace wall = SideWall(side);
            Flat(s, Black, wall, z - half - 0.03f, z + half + 0.03f, v - high - 0.03f, v + high + 0.03f, 0.0405f);
            Flat(s, DamaskLight.Times(1.7f), wall, z - half, z + half, v - high, v + high, 0.0425f);
            s.Prism(Castle.Iron, wall.At(z, v + high * 0.7f, 0.05f), H(0.008f, 0.02f), wall.At(z, v + high * 0.7f + 0.016f, 0.05f), H(0.008f, 0.02f));
        }

        // From the frame, over the runner, to the door of the hall.
        float Floor(Vector2 p) => Mathf.Abs(p.x) < 1.14f ? 0.0275f : 0.0105f;
        Dragged.Trail(s, 0.26f, Floor, H(3.2f, 0.05f), H(2.2f, 0.42f), H(1.16f, 0.62f));
        Dragged.Trail(s, 0.24f, Floor, H(1.1f, 0.64f), H(0.1f, 0.62f), H(-1.1f, 0.3f));
        Dragged.Trail(s, 0.2f, Floor, H(-1.16f, 0.28f), H(-2.3f, -0.05f), H(-3.35f, 0f));
    }
}
