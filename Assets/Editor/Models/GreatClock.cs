using System;
using UnityEngine;

// The great clock above the landing: the eye of the castle. A stone drum on iron arms with lids around its mouth, and in it a disc that can turn. Origin on the wall, the front looks along +z.
public static class GreatClock
{
    // Everything that turns stays inside Mouth, everything around it outside.
    const float Axis = 1.75f, Mouth = 1.56f, MouthHalf = 1.02f;

    static readonly Paint Block = Paint.Of("#8d8489", 0.12f).With(Pattern.Stone, "#5f565b", 0.55f), Inside = Paint.Of("#17131a", 0.2f), Rim = Paint.Of("#2e1a10", 0.3f), Brass = Paint.Of("#6e5426", 0.5f, 0.8f),
        Dial = Paint.Of("#b09c6c", 0.3f), Bone = Paint.Of("#d6c795", 0.55f), Ring = Paint.Of("#1a1012", 0.3f), Ink = Paint.Of("#17110f", 0.4f),
        Skin = Paint.Of("#a39467", 0.35f), Gums = Paint.Of("#4a1014", 0.7f), Hollow = Paint.Of("#070304", 0.4f), Ember = Paint.Of("#c0260c", 0.3f, 0f, 1.6f),
        Glow = Paint.Of("#ffe9a8", 0.5f, 0f, 7f), Iris = Paint.Of("#ff7a1c", 0.4f, 0f, 1.4f), Peep = Paint.Of("#c04a10", 0.4f, 0f, 0.3f), Thread = Paint.Of("#a7a2a0", 0.1f);

    static readonly Vector2 EyeAt = new Vector2(0.45f, 0.2f);
    static readonly float[] Sides = { -1f, 1f };
    static readonly string[] Hours = { "XII", "I", "II", "III", "IIII", "V", "VI", "VII", "VIII", "IX", "X", "XI" };
    static System.Random random;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

    public static GameObject Build()
    {
        random = new System.Random(5);
        var model = new Model("Great clock");
        // The clay shader grows moss on masonry below 3.2 m of its own space, and this hangs high and dry.
        const float dry = 6f;
        Sculpt frame = Frame();
        for (int i = 0; i < frame.Count; i++) frame.Points[i] += Vector3.up * dry;
        model.Part("Frame", null, Vector3.down * dry, frame);

        Transform turn = model.Joint("Turn", null, V(0f, 0f, Axis));
        model.Part("Dial", turn, Vector3.zero, Front());
        model.Part("Hour hand", turn, V(0f, 0f, 0.165f), Hand(0.6f, 0.05f, Castle.Iron));
        model.Part("Minute hand", turn, V(0f, 0f, 0.205f), Hand(1.02f, 0.036f, Brass));

        Transform face = model.Part("Face", turn, Vector3.zero, Face(), Quaternion.Euler(0f, 180f, 0f));
        model.Part("Jaw", face, Vector3.zero, Jaw());
        model.Part("Pupils", face, Vector3.zero, Pupils());
        return model.Save();
    }

    static Sculpt Frame()
    {
        var s = new Sculpt();
        s.Lathe(Castle.Dark, Vector3.zero, Vector3.forward, 32, H(1.72f, 0f), H(1.76f, 0.9f), H(1.8f, 1.62f), H(1.7f, 1.88f), H(1.63f, 1.88f));
        s.Lathe(Inside, Vector3.zero, Vector3.forward, 32, H(1.63f, 1.88f), H(1.63f, 1.46f), H(Mouth + 0.02f, 1.46f), H(Mouth + 0.02f, 0.03f), H(0f, 0.03f));
        Lids(s);

        // A crooked little roof, as on the towers outside.
        foreach (float side in Sides)
        {
            Vector3 low = V(side * 1.5f, side < 0f ? 1.42f : 1.46f, 1.08f), ridge = V(0f, 2.93f, 1.08f);
            s.Prism(Castle.Roof, low, H(0.045f, 1.06f), low + Vector3.up * (ridge - low).magnitude, H(0.045f, 1.06f), Quaternion.FromToRotation(Vector3.up, ridge - low));
        }
        s.Prism(Castle.Stone, V(0f, 1.62f, 1.7f), H(1.15f, 0.13f), V(0f, 2.78f, 1.7f), H(0.03f, 0.13f));
        s.Prism(Castle.Iron, V(0f, 2.86f, 1.95f), H(0.035f, 0.035f), V(0.05f, 3.18f, 1.95f), H(0.006f, 0.006f));

        // The arms that carry it all.
        foreach (float side in Sides)
        {
            float x = side * 1.02f;
            s.Beam(Castle.Iron, V(x, -2.38f, 0.06f), V(x, -1.5f, 0.06f), 0.13f, 0.05f);
            s.Beam(Castle.Iron, V(x, -1.65f, 0.05f), V(x, -1.65f, 1.98f), 0.075f, 0.085f);
            s.Tube(Castle.Iron, new[] { V(x, -2.24f, 0.08f), V(x + side * 0.03f, -2.17f, 0.6f), V(x, -1.97f, 1.1f), V(x, -1.66f, 1.6f) }, _ => 0.062f, 8);
            foreach (float y in new[] { -2.3f, -1.95f }) s.Lathe(Castle.Iron, V(x, y, 0.1f), Vector3.forward, 8, H(0.045f, 0f), H(0.035f, 0.035f), H(0f, 0.045f));
            // The bearings of the disc, just clear of its axle.
            s.Lathe(Castle.Iron, V(0f, side * 1.48f, Axis), Vector3.up * side, 16, H(0f, 0f), H(0.13f, 0f), H(0.17f, 0.05f), H(0.17f, 0.14f));
        }
        Web(s, V(-1.02f, -1.74f, 0.13f), V(0f, -0.36f, 0f), V(0f, 0f, 0.95f));

        Gear(s, V(0.3f, 0.35f, 0.06f), Vector3.forward, 0.82f, 22, 0.05f, Castle.Iron);
        Gear(s, V(-0.6f, -0.55f, 0.075f), Vector3.forward, 0.42f, 12, 0.05f, Brass);
        return s;
    }

    // Loose stones around the mouth: a heavy upper lid, a thin lower one, and two pointed corners.
    static void Lids(Sculpt s)
    {
        const int stones = 16;
        for (int i = 0; i < stones; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, 0f, i * 360f / stones);
            float up = Mathf.Cos(i * 2f * Mathf.PI / stones);
            bool isCorner = i % 8 == 4, isBesideCorner = i % 8 == 3 || i % 8 == 5, isLoose = i == 10;
            float inner = Mouth + R(0f, 0.02f), outer = isCorner ? 2.08f : isBesideCorner ? 1.97f : Mathf.Lerp(1.82f, 1.93f, up * 0.5f + 0.5f) + R(-0.02f, 0.02f);
            float front = 1.99f + 0.16f * Mathf.Max(0f, up) + R(-0.02f, 0.02f) + (isLoose ? 0.1f : 0f), back = R(1.5f, 1.56f);
            Vector3 foot = turn * V(0f, inner, 0f) + Vector3.forward * (front + back) / 2f;
            float deep = (front - back) / 2f;
            s.Prism(Block.Times(R(0.68f, 1.05f)), foot, H(0.292f, deep), foot + Vector3.up * (outer - inner), H(isCorner ? 0.09f : 0.355f, deep * (isCorner ? 0.8f : 1f)), turn);
        }
        // The fold above the upper lid.
        var fold = new Vector3[15];
        for (int i = 0; i < fold.Length; i++)
        {
            float across = i / 7f - 1f, angle = across * 72f * Mathf.Deg2Rad;
            fold[i] = V(Mathf.Sin(angle) * 1.8f, Mathf.Cos(angle) * 1.8f, 2.12f - 0.1f * across * across);
        }
        s.Tube(Block.Times(0.62f), fold, t => Mathf.Lerp(0.03f, 0.12f, Mathf.Sin(t * Mathf.PI)), 8);
    }

    static void Gear(Sculpt s, Vector3 at, Vector3 axis, float radius, int teeth, float thick, Paint paint)
    {
        s.Lathe(paint, at, axis, 24, H(radius, 0f), H(radius, thick), H(radius * 0.8f, thick), H(radius * 0.78f, thick * 0.4f), H(radius * 0.25f, thick * 0.4f), H(radius * 0.22f, thick * 1.4f), H(0f, thick * 1.4f));
        for (int i = 0; i < teeth; i++)
        {
            Quaternion turn = Quaternion.LookRotation(axis) * Quaternion.Euler(0f, 0f, i * 360f / teeth);
            Vector3 foot = at + axis * thick * 0.5f + turn * V(0f, radius * 0.96f, 0f);
            s.Prism(paint, foot, H(radius * 1.8f / teeth, thick * 0.42f), foot + Vector3.up * radius * 0.17f, H(radius * 1.1f / teeth, thick * 0.42f), turn);
        }
    }

    static void Web(Sculpt s, Vector3 corner, Vector3 first, Vector3 last)
    {
        Vector3 Spoke(int i, float far) => corner + (Vector3.Slerp(first.normalized, last.normalized, i / 4f) * Mathf.Lerp(first.magnitude, last.magnitude, i * i / 16f)) * far;
        for (int i = 0; i <= 4; i++)
        {
            s.Beam(Thread, corner, Spoke(i, 1f), 0.003f, 0.003f);
            for (int ring = 1; ring <= 3 && i < 4; ring++) s.Beam(Thread, Spoke(i, ring * 0.27f), Spoke(i + 1, ring * 0.27f), 0.0025f, 0.0025f);
        }
    }

    static Sculpt Front()
    {
        var s = new Sculpt();
        s.Lathe(Rim, Vector3.zero, Vector3.forward, 40, H(1.23f, -0.11f), H(1.36f, -0.12f), H(1.41f, -0.06f), H(1.41f, 0.06f), H(1.36f, 0.13f), H(1.24f, 0.15f), H(1.2f, 0.06f));
        s.Lathe(Ring, V(0f, 0f, 0.07f), Vector3.forward, 40, H(1.22f, 0f), H(0.78f, 0f));
        s.Lathe(Brass, V(0f, 0f, 0.06f), Vector3.forward, 40, H(1.215f, 0f), H(1.21f, 0.05f), H(1.18f, 0.05f), H(1.17f, 0f));
        s.Lathe(Brass, V(0f, 0f, 0.06f), Vector3.forward, 40, H(0.81f, 0f), H(0.8f, 0.055f), H(0.76f, 0.055f), H(0.75f, 0f));
        s.Lathe(Dial, V(0f, 0f, 0.06f), Vector3.forward, 40, H(0.77f, 0.02f), H(0.4f, 0.05f), H(0f, 0.06f));
        foreach (float side in Sides)
        {
            s.Lathe(Castle.Iron, V(0f, side * 1.38f, 0f), Vector3.up * side, 12, H(0.09f, 0f), H(0.08f, 0.09f), H(0f, 0.09f));
            // Two holes for the winding key, exactly where the eyes behind them are.
            Vector3 hole = V(side * EyeAt.x, EyeAt.y, 0.08f);
            s.Lathe(Brass, hole, Vector3.forward, 16, H(0.085f, 0f), H(0.08f, 0.045f), H(0.056f, 0.045f), H(0.052f, 0.032f));
            s.Lathe(Hollow, hole, Vector3.forward, 16, H(0.054f, 0.033f), H(0f, 0.033f));
            s.Lathe(Peep, hole, Vector3.forward, 10, H(0.011f, 0.044f), H(0f, 0.044f));
        }

        // Bone in a dark ring, a little too close together: at first sight numerals, at second sight teeth.
        for (int hour = 0; hour < 12; hour++) Numeral(s, hour, 0.985f, 0.165f, Bone, p => (V(p.x, p.y, 0.085f), Vector3.forward));

        // One crack, from the axle to the edge.
        Vector2[] crack = { H(0.05f, -0.04f), H(0.2f, -0.13f), H(0.27f, -0.3f), H(0.46f, -0.38f), H(0.5f, -0.55f) };
        for (int i = 1; i < crack.Length; i++)
        {
            Vector3 Lifted(Vector2 p) => V(p.x, p.y, p.magnitude < 0.4f ? Mathf.Lerp(0.12f, 0.11f, p.magnitude / 0.4f) : Mathf.Lerp(0.11f, 0.08f, (p.magnitude - 0.4f) / 0.37f));
            s.Beam(Ink, Lifted(crack[i - 1]), Lifted(crack[i]), 0.011f - i * 0.0015f, 0.011f - i * 0.0015f);
        }
        return s;
    }

    // Clockwise for whoever looks at it, and that is with x to the left.
    static void Numeral(Sculpt s, int hour, float radius, float half, Paint paint, Func<Vector2, (Vector3 point, Vector3 normal)> surface)
    {
        const float narrow = 0.092f, wide = 0.19f;
        float total = 0f, size = half / 0.165f;
        foreach (char sign in Hours[hour]) total += sign == 'I' ? narrow : wide;
        Quaternion turn = Quaternion.Euler(0f, 0f, hour * 30f);
        void Stroke(float outerX, float innerX, float lift)
        {
            (Vector3 outer, Vector3 normal) = surface(turn * V(-outerX * size, radius + half, 0f));
            (Vector3 inner, _) = surface(turn * V(-innerX * size, radius - half * R(0.9f, 1.06f), 0f));
            Vector3 along = inner - outer;
            outer += normal * lift;
            s.Prism(paint.Times(R(0.72f, 1.05f)), outer, H(0.037f * size, 0.022f), outer + Vector3.up * along.magnitude, H(0.02f * size, 0.016f), Quaternion.LookRotation(normal, along));
        }
        float x = -total / 2f;
        foreach (char sign in Hours[hour])
        {
            float width = sign == 'I' ? narrow : wide, middle = x + width / 2f;
            if (sign == 'I') Stroke(middle, middle, 0f);
            else
            {
                Stroke(middle - 0.062f, sign == 'V' ? middle - 0.008f : middle + 0.055f, 0f);
                Stroke(middle + 0.062f, sign == 'V' ? middle + 0.008f : middle - 0.055f, 0.012f);
            }
            x += width;
        }
    }

    static Sculpt Hand(float length, float width, Paint paint)
    {
        var s = new Sculpt();
        s.Prism(paint, V(0f, -length * 0.22f, 0f), H(width * 1.5f, 0.012f), V(0f, length * 0.72f, 0f), H(width * 0.55f, 0.012f));
        s.Prism(paint, V(0f, length * 0.62f, 0f), H(width * 0.3f, 0.015f), V(0f, length * 0.74f, 0f), H(width * 1.9f, 0.015f));
        s.Prism(paint, V(0f, length * 0.74f, 0f), H(width * 1.9f, 0.015f), V(0f, length, 0f), H(0.004f, 0.015f));
        s.Lathe(paint, V(0f, 0f, -0.018f), Vector3.forward, 16, H(0.09f, 0f), H(0.09f, 0.03f), H(0f, 0.036f));
        return s;
    }

    // From here on x, y and z of the face itself, that looks along its own +z.
    static float Bulge(float x, float y) => 0.58f * Mathf.Sqrt(Mathf.Max(0.04f, 1f - x * x / 1.44f - y * y / 1.49f));
    static float Lips(float x, float y) => Bulge(x, y * 0.7f) - 0.02f;
    static float Upper(float u) => -0.38f + 0.4f * u * u;
    static float Lower(float u) => -1f + 1.02f * u * u;

    static Sculpt Face()
    {
        var s = new Sculpt();
        var skull = new Volume().Ball(Vector3.zero, V(1.2f, 1.22f, 0.58f));
        foreach (float side in Sides)
        {
            // Brows that press down on the eyes, and cheeks pushed up by the grin.
            skull.Limb(V(side * 0.82f, 0.74f, 0.3f), V(side * 0.13f, 0.32f, 0.57f), 0.07f, 0.15f, 0.1f);
            skull.Ball(V(side * 0.85f, 0.1f, 0.35f), V(0.19f, 0.13f, 0.17f), 0.12f);
            skull.CarveBall(V(side * EyeAt.x, EyeAt.y, 0.62f), V(0.31f, side < 0f ? 0.21f : 0.25f, 0.36f), 0.05f, Quaternion.Euler(0f, 0f, side * 22f));
            skull.CarveLimb(V(side * 0.055f, -0.15f, 0f), V(side * 0.02f, 0.02f, 0.75f), 0.055f, 0.035f, 0.03f);
        }
        for (int i = -6; i <= 6; i++)
        {
            float x = i * 0.16f, y = Upper(x / MouthHalf) - 0.32f;
            skull.CarveLimb(V(x, y, -0.4f), V(x, y, 1.1f), 0.32f, 0.32f, 0.02f);
        }
        skull.Cut(V(0f, -0.5f, 0f), Vector3.down).Cut(V(0f, 0f, 0.05f), Vector3.back);
        skull.Skin(s, Skin, 0.058f);

        // What is left of the clock: a rim that has melted over the forehead, two horns of it, and three hours.
        var melted = new Volume();
        foreach ((float x, float low, float thick) in new[] { (-0.94f, 0.42f, 0.045f), (-0.64f, 0.7f, 0.04f), (-0.23f, 0.52f, 0.045f), (0.24f, 0.74f, 0.04f), (0.62f, 0.56f, 0.045f), (0.93f, 0.6f, 0.04f) })
        {
            float top = Mathf.Sqrt(1.27f * 1.27f - x * x), middle = Mathf.Lerp(top, low, 0.45f);
            melted.Limb(V(x, top, 0.08f), V(x * 0.98f, middle, Bulge(x, middle)), 0.1f, thick, 0.08f).Limb(V(x * 0.98f, middle, Bulge(x, middle)), V(x * 0.98f, low, Bulge(x, low) + 0.02f), thick, thick * 0.7f, 0.05f);
            melted.Ball(V(x * 0.98f, low, Bulge(x, low) + 0.02f), V(thick, thick * 1.7f, thick), 0.05f);
        }
        foreach (float side in Sides) melted.Limb(V(side * 0.52f, 1.2f, 0.08f), V(side * 0.72f, 1.18f, 0.3f), 0.12f, 0.08f, 0.06f).Limb(V(side * 0.72f, 1.18f, 0.3f), V(side * 0.86f, 1.12f, 0.5f), 0.08f, 0.015f, 0.05f);
        melted.Skin(s, Rim, 0.045f);
        // It has been hanging here with its face to the wall for a long time.
        Web(s, V(0.72f, 1.14f, 0.32f), V(0.2f, -0.42f, 0f), V(-0.5f, -0.2f, 0.16f));
        foreach (int hour in new[] { 11, 0, 1 })
            Numeral(s, hour, hour == 1 ? 0.75f : 0.8f, 0.1f, Ink, p =>
            {
                Vector3 at = skull.Touch(V(p.x, p.y, 1.2f), Vector3.back);
                return (at, skull.Normal(at));
            });

        foreach (float side in Sides) new Volume().Ball(V(side * EyeAt.x, EyeAt.y, 0.28f), V(0.34f, 0.27f, 0.11f)).Skin(s, Hollow, 0.075f);

        // Cracks in the enamel, down from the eyes.
        foreach (Vector2[] crack in new[] { new[] { H(-0.5f, 0.02f), H(-0.53f, -0.07f), H(-0.48f, -0.14f), H(-0.52f, -0.23f) }, new[] { H(0.4f, -0.02f), H(0.43f, -0.12f), H(0.37f, -0.2f), H(0.39f, -0.28f) }, new[] { H(0.72f, 0.36f), H(0.83f, 0.45f), H(0.86f, 0.56f), H(0.98f, 0.6f) } })
            for (int i = 1; i < crack.Length; i++)
                s.Beam(Ink, skull.Touch(V(crack[i - 1].x, crack[i - 1].y, 1.2f), Vector3.back), skull.Touch(V(crack[i].x, crack[i].y, 1.2f), Vector3.back), 0.014f - i * 0.003f, 0.014f - i * 0.003f);

        // A throat of clockwork with something burning behind it.
        s.Lathe(Hollow, V(0f, 0f, 0.09f), Vector3.forward, 32, H(1.25f, 0f), H(0f, 0f));
        s.Lathe(Ember, V(0f, -0.7f, 0.11f), Vector3.forward, 20, H(0.4f, 0f), H(0f, 0.01f));
        Gear(s, V(-0.26f, -0.64f, 0.16f), Vector3.forward, 0.3f, 11, 0.05f, Castle.Iron);
        Gear(s, V(0.31f, -0.74f, 0.18f), Vector3.forward, 0.22f, 9, 0.05f, Brass);
        Teeth(s, 19, true);
        return s;
    }

    static Sculpt Jaw()
    {
        var s = new Sculpt();
        var jaw = new Volume();
        const int steps = 10;
        Vector3 Middle(int i)
        {
            float u = i * 2f / steps - 1f, y = Lower(u) - 0.13f * (1f - 0.6f * u * u);
            return V(u * MouthHalf, y, Lips(u * MouthHalf, y) - 0.09f);
        }
        float Thick(int i) => Mathf.Lerp(0.16f, 0.07f, Mathf.Pow(i * 2f / steps - 1f, 2f));
        for (int i = 0; i < steps; i++) jaw.Limb(Middle(i), Middle(i + 1), Thick(i), Thick(i + 1), 0.05f);
        jaw.Ball(V(0f, -1.16f, 0.43f), V(0.27f, 0.15f, 0.17f), 0.1f);
        jaw.Skin(s, Skin, 0.055f);
        Teeth(s, 17, false);
        return s;
    }

    // Long, crowded and never quite straight. Shut, the upper row bites over the lower one.
    static void Teeth(Sculpt s, int count, bool isUpper)
    {
        float Edge(float u) => isUpper ? Upper(u) : Lower(u);
        for (int i = 0; i < count; i++)
        {
            float u = ((i + 0.5f) / count * 2f - 1f) * 0.93f, x = u * MouthHalf, root = Edge(u), gap = Upper(u) - Lower(u);
            float tip = root + (isUpper ? -1f : 1f) * gap * R(0.42f, 0.62f), aside = x + R(-0.015f, 0.015f), back = isUpper ? 0f : 0.075f;
            Vector3 from = V(x, root, Lips(x, root) - 0.03f - back), to = V(aside, tip, Lips(aside, tip) - 0.01f - back), along = to - from;
            Vector3 normal = V(x / 1.44f, 0f, Lips(x, root) / 0.336f).normalized;
            float width = MouthHalf * 0.93f / count * Mathf.Sqrt(1f + Mathf.Pow(normal.x / normal.z, 2f)) * R(0.9f, 1.02f);
            s.Box(Bone.Times(R(0.45f, 0.95f)), (from + to) / 2f, V(width, along.magnitude / 2f + 0.03f, 0.045f), width * 0.55f, Quaternion.LookRotation(normal, along) * Quaternion.Euler(0f, 0f, R(-4f, 4f)), 1);
        }
        var gums = new Vector3[17];
        for (int i = 0; i < gums.Length; i++)
        {
            float u = i / 8f - 1f, y = Edge(u);
            gums[i] = V(u * MouthHalf, y, Lips(u * MouthHalf, y) - 0.02f);
        }
        s.Tube(Gums, gums, t => Mathf.Lerp(0.03f, 0.06f, Mathf.Sin(t * Mathf.PI)), 8);
    }

    // Two sparks far back in the sockets, with room to move 0.1 aside and 0.05 up and down.
    static Sculpt Pupils()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            s.Lathe(Iris, V(side * EyeAt.x, EyeAt.y, 0.35f), Vector3.forward, 20, H(0.075f, 0f), H(0.07f, 0.045f), H(0f, 0.05f));
            s.Lathe(Glow, V(side * EyeAt.x, EyeAt.y, 0.39f), Vector3.forward, 16, H(0.045f, 0f), H(0.04f, 0.022f), H(0f, 0.03f));
        }
        return s;
    }
}
