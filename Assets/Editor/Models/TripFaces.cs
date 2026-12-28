using UnityEngine;

// What becomes of a friend's face in the trip: the eyes sink, the mouth runs down to the chest and has too many teeth. Made from the real head, so everybody knows who it was.
public static class TripFaces
{
    static readonly Paint Tooth = Paint.Of("#a08f68", 0.42f), Tongue = Paint.Of("#30130f", 0.28f), Wet = Paint.Of("#2a0a0a", 0.55f);
    static readonly float[] Sides = { -1f, 1f };

    // Where the mouth begins, and its middle and half size.
    const float Lip = 0.092f;
    static readonly Vector3 Maw = new Vector3(0.002f, -0.047f, 0.128f), Half = new Vector3(0.046f, 0.142f, 0.092f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static float Broad(Person who) => who.Role switch { Role.Belly => 1.22f, Role.Bro => 1.12f, Role.Nerd => 0.9f, _ => 1f };

    public static Vector3 EyeAt(Person who, float side) => PersonHead.EyeAt(who, side) + (side < 0f ? V(0.004f, -0.032f, -0.022f) : V(0f, -0.012f, -0.029f));

    // Three shapes of the same points: whole, with the mouth open further, and with less of everything.
    public static Mesh Melted(Person who)
    {
        float broad = Broad(who);
        Volume head = PersonHead.Shape(who);
        // The jaw came loose and hangs on two strings of cheek.
        head.Limb(V(0f, 0.05f, 0.05f), V(0.004f, -0.155f, 0.075f), 0.074f * broad, 0.054f * broad, 0.045f).Ball(V(0.006f, -0.2f, 0.092f), V(0.052f * broad, 0.036f, 0.042f), 0.035f);
        foreach (float side in Sides)
        {
            head.Limb(V(side * 0.082f * broad, 0.125f, 0.055f), V(side * 0.062f * broad, -0.16f, 0.085f), 0.02f, 0.015f, 0.025f);
            head.CarveBall(V(side * 0.092f * broad, -0.03f, 0.075f), V(0.02f, 0.075f, 0.04f), 0.03f);
        }
        head.CarveBall(Maw, new Vector3(Half.x * broad, Half.y, Half.z), 0.014f);
        foreach (float side in Sides)
        {
            Vector3 eye = EyeAt(who, side);
            head.CarveBall(eye + V(0f, 0.004f, 0.03f), V(0.037f, 0.036f, 0.052f), 0.012f).CarveLimb(eye + V(0f, -0.01f, 0.034f), eye + V(side * 0.012f, -0.075f, 0.052f), 0.016f, 0.004f, 0.016f);
            // Skin that ran down and set again.
            for (int i = 0; i < 3; i++) head.Crease(0.0065f, 0.005f, head.Front(side * (0.03f + 0.017f * i), 0.135f - 0.006f * i, side * (0.052f + 0.012f * i) * broad, 0.05f, side * (0.05f + 0.009f * i) * broad, -0.09f));
        }
        var sculpt = new Sculpt();
        head.Dress(sculpt, PersonHead.Hide(who), 0.0125f, 1.15f);
        PersonHead.Weather(sculpt, who);
        sculpt.Shade(0, (p, normal, c) =>
        {
            // Raw along the edge, black where it goes down.
            Vector3 q = p - Maw;
            float inside = new Vector3(q.x / (Half.x * broad), q.y / Half.y, q.z / Half.z).magnitude, front = p.z - (0.1f + 0.2f * Mathf.Max(0f, 0.05f - p.y) * 0.2f);
            if (inside < 1.22f && p.z > 0.02f) c = Color.Lerp(c, Wet.Color * 1.6f, Mathf.SmoothStep(1f, 0f, (inside - 1.02f) / 0.2f) * 0.85f);
            if (inside < 1.08f) c = Color.Lerp(c, Color.black, Mathf.SmoothStep(0f, 1f, -front / 0.05f) * 0.97f);
            foreach (float side in Sides)
            {
                Vector3 e = p - EyeAt(who, side) - V(0f, 0.004f, 0.02f);
                float socket = new Vector3(e.x / 0.044f, e.y / (e.y < 0f ? 0.085f : 0.042f), e.z / 0.06f).magnitude;
                c = Color.Lerp(c, new Color(0.006f, 0.003f, 0.003f), 0.96f * Mathf.SmoothStep(1f, 0f, (socket - 0.62f) / 0.5f));
            }
            return c;
        });
        Teeth(sculpt, head, broad, (int)who.Role);
        // Too long to go back in.
        Vector3[] tongue = Needle.Bow(V(0f, -0.1f, 0.055f), V(0.006f, -0.17f, 0.185f), V(0.02f, -0.315f, 0.145f));
        sculpt.Tube(Tongue, tongue, t => Mathf.Lerp(0.023f, 0.005f, t * t) * (1f + 0.07f * Mathf.Sin(t * 41f)), 11);
        // Skin that did not want to let go.
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1f) * 0.023f * broad + 0.006f;
            sculpt.Tube(PersonHead.Hide(who).Stained("#3a1212", 0.5f), Needle.Bow(V(x, 0.078f, 0.108f), V(x * 0.7f, -0.05f, 0.103f + 0.004f * i), V(x * 1.25f, -0.172f, 0.115f)), t => 0.0022f + 0.0055f * Mathf.Pow(Mathf.Abs(2f * t - 1f), 3f), 5);
        }
        foreach (float side in Sides) PersonHead.Brow(sculpt, PersonHead.Shape(who), who, side);
        PersonHead.HairOn(sculpt, PersonHead.Shape(who), who);
        if (who.Role == Role.Belly) PersonHead.TeethOn(sculpt, PersonHead.Shape(who), who);
        if (who.Role == Role.Nerd)
        {
            int from = sculpt.Count;
            PersonHead.GlassesOn(sculpt);
            sculpt.Move(from, V(-0.012f, 0.012f, 0.006f), Quaternion.Euler(0f, 0f, 9f), 1f);
        }
        int all = sculpt.Count;
        Sculpt wide = sculpt.Bent(all, p =>
        {
            float down = Mathf.SmoothStep(0f, 1f, (0.03f - p.y) / 0.2f) * Mathf.SmoothStep(0f, 1f, p.z / 0.05f), beside = Mathf.Exp(-Mathf.Pow((p.y + 0.05f) / 0.09f, 2f)) * Mathf.SmoothStep(0f, 1f, p.z / 0.06f);
            return p + V(p.x * 0.2f * beside, -0.055f * down, 0.004f * down);
        });
        Sculpt less = sculpt.Bent(all, p => p.y > Lip ? p : V(Mathf.Lerp(p.x, p.x * 0.86f, Mathf.SmoothStep(0f, 1f, (Lip - p.y) / 0.05f)), p.y > -0.04f && p.z < 0.03f ? p.y : Lip + (p.y - Lip) * 0.4f, p.y > -0.04f && p.z < 0.03f ? p.z : Mathf.Lerp(p.z, Mathf.Min(p.z, 0.105f), Mathf.SmoothStep(0f, 1f, (Lip - p.y) / 0.08f))));
        Sculpt.Lighten(1.5f, sculpt, wide, less);
        Mesh mesh = sculpt.ToMesh("Melted");
        Vector3[] rest = sculpt.Points.ToArray();
        foreach ((string name, Sculpt shape) in new[] { ("Open", wide), ("Less", less) })
        {
            var moves = new Vector3[rest.Length];
            for (int i = 0; i < moves.Length; i++) moves[i] = shape.Points[i] - rest[i];
            mesh.AddBlendShapeFrame(name, 100f, moves, null, null);
        }
        return mesh;
    }

    // An eye without life: the colour gone, and blood around it.
    public static Mesh Dead(Mesh ball)
    {
        Mesh mesh = Object.Instantiate(ball);
        Vector3[] at = mesh.vertices;
        Color[] colors = mesh.colors;
        for (int i = 0; i < at.Length; i++)
        {
            float aside = Vector3.Angle(at[i] - mesh.bounds.center, Vector3.forward);
            Color c = Color.Lerp(colors[i], Color.white * colors[i].grayscale * 0.8f, 0.75f);
            c = Color.Lerp(c, new Color(0.11f, 0.018f, 0.012f), 0.85f * Mathf.SmoothStep(0f, 1f, (aside - 32f) / 30f));
            colors[i] = new Color(c.r, c.g, c.b, colors[i].a);
        }
        mesh.colors = colors;
        return mesh;
    }

    // Three rows, one behind the other, all around. Human ones.
    static void Teeth(Sculpt sculpt, Volume head, float broad, int seed)
    {
        var random = new System.Random(seed + 11);
        float Odd() => (float)random.NextDouble();
        for (int row = 0; row < 3; row++)
        {
            int many = 38 - row * 7;
            for (int i = 0; i < many; i++)
            {
                if (Odd() < 0.07f) continue;
                float angle = (i + 0.3f * Odd()) * 2f * Mathf.PI / many;
                var outward = V(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                // The gums follow the hole, further in for every row.
                float lip = head.Touch(V(Maw.x + outward.x * Half.x * broad * 1.16f, Maw.y + outward.y * Half.y * 1.08f, 0.5f), Vector3.back).z, deep = lip - 0.011f - 0.024f * row, away = (deep - Maw.z) / Half.z, size = Mathf.Sqrt(Mathf.Max(0.2f, 1f - away * away)) * 0.985f;
                Vector3 root = V(Maw.x + outward.x * Half.x * broad * size, Maw.y + outward.y * Half.y * size, deep);
                Vector3 inward = V(-outward.x / (Half.x * broad), -outward.y / Half.y, 0f).normalized;
                bool isEnd = Mathf.Abs(outward.y) > 0.75f;
                float length = (isEnd ? 0.0145f : 0.0098f) * (0.6f + 0.75f * Odd()), wide = isEnd ? 0.006f : 0.0064f;
                Quaternion turn = Quaternion.LookRotation(V(0f, 0f, 1f), inward) * Quaternion.Euler(-14f + 22f * Odd(), 24f * (Odd() - 0.5f), 26f * (Odd() - 0.5f));
                int from = sculpt.Count;
                sculpt.Box(Tooth.Times((0.95f - 0.25f * row) * (0.6f + 0.5f * Odd())), root + inward * length * 0.55f, V(wide * (0.8f + 0.25f * Odd()), length, 0.0046f), 0.0038f, turn, 1);
                // Worn to a blunt point, and brown where it comes out of the gum.
                Vector3 across = turn * Vector3.right, foot = root;
                for (int p = from; p < sculpt.Count; p++)
                {
                    Vector3 q = sculpt.Points[p] - foot;
                    float t = Mathf.Clamp01(Vector3.Dot(q, inward) / (length * 1.5f));
                    sculpt.Points[p] -= across * (Vector3.Dot(q, across) * 0.62f * t * t);
                }
                sculpt.Shade(from, (p, _, c) => Color.Lerp(new Color(0.05f, 0.018f, 0.01f), c, 0.15f + 0.85f * Mathf.Clamp01(Vector3.Dot(p - foot, inward) / (length * 1.1f))));
            }
        }
    }

    // Between body and head, for a head that goes where it should not. Height: 0 in the body, 1 in the head.
    public static Mesh Neck(Person who, out float half)
    {
        half = 0.06f;
        float thick = who.Role switch { Role.Bro => 0.066f, Role.Belly => 0.062f, Role.Nerd => 0.036f, _ => 0.042f }, tall = half;
        var sculpt = new Sculpt();
        sculpt.Sheet(PersonHead.Hide(who).Stained("#3a1a16", 0.25f), (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, waist = 1f - 0.25f * Mathf.Sin(r * Mathf.PI);
            // Two cords, a windpipe and the bones of the back.
            float cord = 0.17f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos((angle - 0.7f) * 1f)), 24f) + 0.17f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(angle - (2f * Mathf.PI - 0.7f))), 24f) + 0.22f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(angle)), 14f) * (0.8f + 0.2f * Mathf.Sin(r * 95f)) + 0.2f * Mathf.Pow(Mathf.Max(0f, -Mathf.Cos(angle)), 20f) * Mathf.Abs(Mathf.Sin(r * 28f));
            Vector3 outward = V(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            return (outward * thick * waist * (0.9f + cord) + V(0f, (r * 2f - 1f) * tall, 0f), outward);
        }, 26, 41);
        sculpt.Shade(0, (p, _, c) => c * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01((new Vector2(p.x, p.z).magnitude / thick - 0.68f) / 0.35f)));
        return sculpt.ToMesh("Neck");
    }
}
