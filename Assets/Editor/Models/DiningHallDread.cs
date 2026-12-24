using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// Why it costs so much to open: what hangs from the beams, the way in, and the light around his empty chair.
public static partial class DiningHall
{
    const string HungGuest = "Dining hall hung guest ", HungRest = "Dining hall hung rest";
    static readonly Paint Shroud = Paint.Of("#6a5f4a", 0.03f).With(Pattern.Cloth, "#2b2417", 1f), Rope = Paint.Of("#3a2d1c", 0.04f), CarpetRed = Paint.Of("#5e161d", 0.04f).With(Pattern.Cloth, "#1c0508", 1f), CarpetGold = Paint.Of("#6b5228", 0.06f).With(Pattern.Cloth, "#2c200e", 1f), Icing = Paint.Of("#5c5340", 0.06f).With(Pattern.Plaster, "#25210f", 1f);

    static GameObject[] Dread() => new[] { Guest(1, false), Guest(2, true), Rest(), Cake() };

    // Every dragon holds one in its mouth. Two let go.
    static IEnumerable<RoomPlan.Spot> Hanging()
    {
        foreach ((int frame, float side, string name, float turn) in new[]
        {
            (1, -1f, HungGuest + 2, 200f), (1, 1f, HungRest, 30f), (2, 1f, HungGuest + 1, 75f), (3, -1f, HungGuest + 1, 160f), (4, 1f, HungGuest + 2, 310f), (5, -1f, HungRest, 80f), (5, 1f, HungGuest + 1, 20f),
        }) yield return new RoomPlan.Spot(name, V(side * (HammerEnd - 0.72f), HammerHigh - 0.14f, Frames[frame]), turn);
        yield return new RoomPlan.Spot("Dining hall cake", V(-0.6f, TableHigh + 0.002f, -5.45f), 25f);
    }

    // Round and round in table linen, head down. Its lowest point is 2.8 m above the floor.
    static GameObject Guest(int number, bool hasArm)
    {
        var model = new Model(HungGuest + number);
        var s = new Sculpt();
        const int sides = 9;
        s.Beam(Rope, V(0f, -0.95f, 0f), V(0f, 0.06f, 0f), 0.013f, 0.013f);
        // From the feet down: how low, how wide, how deep.
        Vector3[] body = { V(0.02f, 0.92f, 0.02f), V(0.09f, 0.95f, 0.08f), V(0.075f, 1.12f, 0.07f), V(0.115f, 1.35f, 0.1f), V(0.105f, 1.5f, 0.09f), V(0.19f, 1.86f, 0.15f), V(0.16f, 2.08f, 0.13f), V(0.25f, 2.42f, 0.16f), V(0.21f, 2.54f, 0.15f), V(0.08f, 2.6f, 0.08f), V(0.125f, 2.72f, 0.13f), V(0.1f, 2.86f, 0.11f), V(0.02f, 2.92f, 0.02f) };
        Vector3 At(int r, int k)
        {
            float a = k * 2f * Mathf.PI / sides, sag = 0.06f * Mathf.Sin(body[r].y * 2.1f + number);
            return V(Mathf.Cos(a) * body[r].x + sag, -body[r].y + 0.02f * Mathf.Sin(a + r), Mathf.Sin(a) * body[r].z);
        }
        for (int r = 0; r < body.Length - 1; r++)
        {
            int first = s.Count;
            for (int row = r; row <= r + 1; row++)
                for (int k = 0; k <= sides; k++)
                {
                    float a = k * 2f * Mathf.PI / sides;
                    // Old and dark towards the head: it ran down.
                    Paint paint = Shroud.Times((r % 2 == 0 ? 1f : 0.72f) * (0.85f + 0.3f * Own(V(k % sides, r, number), 3))).Stained("#1b0605", Mathf.Clamp01((body[row].y - 1.9f) / 0.9f) * 0.8f);
                    s.Add(At(row, k), V(Mathf.Cos(a), 0f, Mathf.Sin(a)), paint);
                }
            for (int k = 0; k < sides; k++)
            {
                int a = first + k, b = a + sides + 1;
                s.Triangle(a, a + 1, b + 1);
                s.Triangle(a, b + 1, b);
            }
        }
        // The cords, one of them around the neck.
        foreach ((int row, float wide) in new[] { (2, 1.12f), (4, 1.1f), (6, 1.08f), (9, 1.25f) })
            for (int k = 0; k < sides; k++)
            {
                Vector3 axis = V(0.06f * Mathf.Sin(body[row].y * 2.1f + number), -body[row].y, 0f);
                Vector3 Around(int i, float up) { Vector3 at = axis + (At(row, i % sides) - axis) * wide; return at + Vector3.up * up; }
                Flat(s, Rope.Times(k % 2 == 0 ? 1f : 0.75f), At(row, k) - axis, Around(k, -0.02f), Around(k + 1, -0.02f), Around(k + 1, 0.02f), Around(k, 0.02f));
            }
        if (hasArm)
        {
            // One arm came loose, and points at the floor.
            Paint skin = Paint.Of("#4d4438", 0.08f);
            Vector3 shoulder = V(0.24f, -2.38f, 0f), elbow = V(0.31f, -2.68f, 0.03f), wrist = V(0.29f, -2.94f, 0.07f);
            s.Beam(Shroud.Times(0.6f), elbow, shoulder, 0.045f, 0.042f);
            s.Beam(skin, wrist, elbow, 0.026f, 0.024f);
            s.Beam(skin, wrist + V(0f, -0.09f, 0.01f), wrist, 0.036f, 0.016f);
            for (int i = 0; i < 4; i++) s.Beam(skin.Times(0.9f), wrist + V(-0.034f + i * 0.021f, -0.19f + 0.012f * Mathf.Abs(i - 1), 0.025f), wrist + V(-0.027f + i * 0.018f, -0.085f, 0.01f), 0.007f, 0.007f);
        }
        model.Part("Hung", null, Vector3.zero, s);
        return model.Save();
    }

    // Only the cord, and what it was wrapped in.
    static GameObject Rest()
    {
        var model = new Model(HungRest);
        var s = new Sculpt();
        s.Beam(Rope, V(0.01f, -1.02f, 0f), V(0f, 0.06f, 0f), 0.013f, 0.013f);
        for (int i = 0; i < 3; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 125f, 0f);
            float low = -1.55f - 0.55f * Own(V(i, 1f, 1f), 5);
            Vector3 a = turn * V(-0.05f, -0.96f, 0.03f), b = turn * V(0.06f, -0.98f, 0.03f), c = turn * V(0.13f, -1.35f, 0.06f), d = turn * V(-0.09f, -1.38f, 0.07f), e = turn * V(0.03f, low, 0.05f);
            foreach (float face in Sides)
            {
                Flat(s, Shroud.Times(face > 0f ? 0.8f : 0.5f), turn * V(0f, 0.1f, face), a, b, c, d);
                Flat(s, Shroud.Times(face > 0f ? 0.6f : 0.4f).Stained("#1b0605", 0.7f), turn * V(0f, 0f, face), d, c, e);
            }
        }
        model.Part("Hung", null, Vector3.zero, s);
        return model.Save();
    }

    // Nobody ever cut it. It sank, it went green, and something ate its way out.
    static GameObject Cake()
    {
        var model = new Model("Dining hall cake");
        var s = new Sculpt();
        s.Lathe(Silver, Vector3.zero, Vector3.up, 14, H(0.12f, 0f), H(0.05f, 0.03f), H(0.05f, 0.06f), H(0.3f, 0.075f), H(0.3f, 0.09f), H(0f, 0.09f));
        Vector3 foot = V(0f, 0.09f, 0f), up = Vector3.up;
        foreach ((float r, float high, float lean) in new[] { (0.25f, 0.17f, 4f), (0.185f, 0.17f, -9f), (0.12f, 0.16f, -24f) })
        {
            up = Quaternion.Euler(lean * 0.4f, 0f, lean) * Vector3.up;
            s.Lathe(Icing.Times(0.9f), foot, up, 12, H(r * 1.05f, 0f), H(r * 1.06f, 0.025f), H(r, 0.03f), H(r * 0.96f, high * 0.55f), H(r, high - 0.025f), H(r * 0.93f, high), H(0f, high - 0.012f));
            // Icing that ran and stopped.
            Vector3 along = Vector3.Cross(up, Vector3.forward).normalized, deep = Vector3.Cross(along, up);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.698f + r * 9f, fall = high * (0.25f + 0.6f * Own(V(i, r, 1f), 6));
                Vector3 way = along * Mathf.Cos(a) + deep * Mathf.Sin(a), aside = Vector3.Cross(up, way) * (r * 0.15f), rim = foot + up * (high - 0.018f) + way * (r * 1.02f);
                Flat(s, i % 2 == 0 ? Mould : Icing.Times(0.45f), way, rim - aside, rim + aside, rim + aside * 0.4f - up * fall, rim - aside * 0.4f - up * fall);
            }
            foot += up * (high - 0.005f);
        }
        // The hole, black, with crumbs before it.
        var front = new WallFace(V(0f, 0.19f, -0.262f), Vector3.right, Vector3.back);
        Filth.Stain(s, Black, front, 0.02f, 0f, 0.004f, 0.1f, 0.075f);
        // On top there stood two. One is left, without a head.
        s.Prism(Black, foot + V(-0.035f, -0.01f, 0f), H(0.022f, 0.016f), foot + V(-0.03f, 0.085f, 0f), H(0.014f, 0.012f));
        s.Prism(Black, foot + V(0.045f, -0.005f, 0.01f), H(0.012f, 0.012f), foot + V(0.045f, 0.015f, 0.01f), H(0.007f, 0.007f));
        WallFace top = TopAt(0.002f);
        for (int i = 0; i < 4; i++) Filth.Stain(s, Icing.Times(0.4f), top, 0.33f * Mathf.Cos(i * 1.9f), 0.33f * Mathf.Sin(i * 1.9f), 0f, 0.05f, 0.04f);
        model.Part("Cake", null, Vector3.zero, s);
        return model.Save();
    }

    // A stump of wax on every ray above his chair: seen from the door it is the only thing far away that burns.
    static void RayCandle(Model model, Sculpt s, Vector3 tip)
    {
        s.Lathe(Castle.Wax, tip + Vector3.down * 0.03f, Vector3.up, 7, H(0.012f, 0f), H(0.036f, 0.022f), H(0.028f, 0.1f), H(0f, 0.095f));
        Vector3 wick = tip + Vector3.up * 0.068f;
        Transform burning = model.Root.transform.Find("Candle");
        if (burning != null) { model.Copy(burning, wick); return; }
        var flame = new Sculpt();
        flame.Lathe(Castle.Light.Times(1.6f), Vector3.zero, Vector3.up, 7, H(0.012f, 0f), H(0.03f, 0.04f), H(0.022f, 0.085f), H(0f, 0.17f));
        model.Part("Candle", null, wick, flame);
    }

    // ---- The floor

    // From the door to the table, worn through. Then what fell from the first beam, and where it was taken.
    static Sculpt Carpet()
    {
        var s = new Sculpt();
        const float from = -14.6f, to = -8.5f, half = 1.45f;
        const int rows = 11;
        float[] lines = { -1f, -0.94f, -0.84f, -0.45f, 0f, 0.45f, 0.84f, 0.94f, 1f };
        Vector3 At(int r, int c)
        {
            float z = Mathf.Lerp(from, to, r / (float)rows), ragged = r == 0 || r == rows ? 0.4f * (Own(V(r, c, 1f), 31) - 0.5f) : 0f, bent = 0.05f * Mathf.Sin(z * 1.3f);
            return V(lines[c] * half + bent, 0.013f + 0.005f * Own(V(r, c, 2f), 31), z + ragged);
        }
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < lines.Length - 1; c++)
            {
                Paint paint = c == 1 || c == 6 ? CarpetGold : CarpetRed;
                float worn = c == 3 || c == 4 ? 1.25f : 0.85f;
                Flat(s, paint.Times(worn * (0.8f + 0.35f * Own(V(r, c, 4f), 31))), Vector3.up, At(r, c), At(r, c + 1), At(r + 1, c + 1), At(r + 1, c));
            }
        // A diamond on every other piece, half worn off, and holes that show the dirt below.
        for (int r = 1; r < rows; r += 2)
        {
            Vector3 middle = At(r, 4) + Vector3.up * 0.006f;
            Flat(s, CarpetGold.Times(0.6f + 0.4f * Own(middle, 32)), Vector3.up, middle + V(0f, 0f, -0.42f), middle + V(0.33f, 0f, 0f), middle + V(0f, 0f, 0.42f), middle + V(-0.33f, 0f, 0f));
        }
        foreach ((float x, float z, float size) in new[] { (0.75f, -13.1f, 0.3f), (-0.95f, -11.2f, 0.22f), (0.3f, -9.3f, 0.34f), (-0.4f, -14.2f, 0.2f) }) Filth.Stain(s, Black, TopAt(0.0205f), x, z, 0f, size, size * 0.6f);
        Filth.Stain(s, DryBlood, TopAt(0.0215f), 2.75f, -9.75f, 0f, 0.55f, 0.45f);
        Dragged.Trail(s, 0.36f, _ => 0.022f, H(2.8f, -9.9f), H(2.85f, -11.4f), H(4.3f, -12.6f), H(6.35f, -13.4f));
        // Under the others it still drips.
        foreach (RoomPlan.Spot guest in Hanging().Where(h => h.Name.StartsWith(HungGuest))) Filth.Stain(s, DryBlood, TopAt(0.0105f), guest.At.x, guest.At.z, 0f, 0.3f, 0.26f);
        // Hands on the stones around the vent.
        foreach ((float u, float v, float turn) in new[] { (-0.62f, 0.98f, 38f), (0.6f, 1.12f, -30f), (0.68f, 0.72f, -70f) }) Filth.Hand(s, VentFront, SlantFront / 2f + u, v, 0.014f, turn, 0.22f, true);
        return s;
    }

    static readonly (Vector2 from, Vector2 to)[] Ways = { (H(0f, -15f), H(-3.4f, -9.6f)), (H(-3.4f, -9.6f), H(-8.5f, PreviousZ)), (H(0f, -15f), H(3.4f, -9.6f)), (H(3.4f, -9.6f), H(3.4f, 3.8f)), (H(3.4f, 3.8f), H(8.5f, NextZ)) };

    // Feet kept the ways to the doors clean; everywhere else lies what a hundred years leave.
    static float Trodden(Vector3 at)
    {
        Vector2 p = H(at.x, at.z);
        float near = Ways.Min(way => { Vector2 along = way.to - way.from; return (p - way.from - along * Mathf.Clamp01(Vector2.Dot(p - way.from, along) / along.sqrMagnitude)).magnitude; });
        return Mathf.Lerp(1.5f, 0.92f, Mathf.SmoothStep(0f, 1f, (near - 0.5f) / 1.3f));
    }

    // Two hands that were pulled over the edge of the table, towards the door.
    static void PulledOff(Sculpt s, WallFace top)
    {
        Filth.Hand(s, top, 0.42f, -8.5f, 0.0022f, 8f, 0.45f, true);
        Filth.Hand(s, top, -0.28f, -8.62f, 0.0022f, -12f, 0.33f, true);
    }
}
