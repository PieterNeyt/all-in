using UnityEngine;

// The only guest who ever left a review, and nothing else ever left. Sewn together from a tourist, a parasol and a chair.
public static class Reviewer
{
    const float Body = 0.034f, Fine = 0.0155f, Tiny = 0.0105f;

    static readonly Paint Green = Paint.Of("#8ba36a", 0.45f), Tan = Paint.Of("#d3a273", 0.4f), Grey = Paint.Of("#8d8a94", 0.4f), Shirt = Paint.Of("#2f8f96", 0.15f).With(Pattern.Flowers, "#ffd76a", 12f), Shorts = Paint.Of("#b9a06d", 0.12f),
        Thread = Paint.Of("#17110f", 0.3f), Steel = Paint.Of("#a9adb0", 0.85f, 0.9f), Black = Paint.Of("#141318", 0.5f), Wood = Paint.Of("#6d4424", 0.35f), Red = Paint.Of("#c23a2c", 0.15f), Cream = Paint.Of("#ecdfc0", 0.15f),
        White = Paint.Of("#f1ede2", 0.85f), Star = Paint.Of("#ffc93a", 0.4f, 0f, 1.4f), Flash = Paint.Of("#ffffff", 0.8f, 0f, 3f), Straw = Paint.Of("#d9bd7c", 0.1f), Bone = Paint.Of("#5b4a40", 0.3f);

    static readonly float[] Sides = { -1f, 1f };
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static Paint green, tan, grey;
    static bool isWhole;

    public static GameObject Build()
    {
        (isWhole, green, tan, grey) = (false, Green, Tan, Grey);
        return Make("The Reviewer");
    }

    // Who it was on the day of the review.
    public static GameObject Before()
    {
        (isWhole, green, tan, grey) = (true, Tan, Tan, Tan);
        return Make("The Reviewer before");
    }

    static GameObject Make(string name)
    {
        var model = new Model(name);
        var torso = new Sculpt();
        var shirt = new Volume().Ball(V(0f, 0.18f, 0.02f), V(0.2f, 0.17f, 0.16f)).Ball(V(0f, 0.4f, 0f), V(0.2f, 0.13f, 0.125f), 0.08f).Cut(V(0f, 0.07f, 0f), Vector3.down);
        shirt.Skin(torso, Shirt, Body);
        new Volume().Ball(V(0f, 0.05f, 0f), V(0.175f, 0.12f, 0.145f)).Cut(V(0f, 0.1f, 0f), Vector3.up).Skin(torso, Shorts, Body);
        new Volume().Limb(V(0f, 0.48f, 0f), V(0f, 0.62f, 0.01f), 0.062f, 0.056f).Skin(torso, grey, Fine);
        Seam(torso, shirt, V(-0.12f, 0.44f, 0.4f), V(0.1f, 0.12f, 0.4f), 9);
        if (!isWhole) foreach (float side in Sides) torso.Lathe(Steel, V(side * 0.05f, 0.57f, 0.005f), V(side, 0f, 0f), 8, new Vector2(0.018f, 0f), new Vector2(0.018f, 0.05f), new Vector2(0.036f, 0.051f), new Vector2(0.036f, 0.074f), new Vector2(0f, 0.075f));
        // Still has the camera.
        torso.Tube(Black, 0.007f, 5, V(-0.09f, 0.52f, 0.03f), V(-0.09f, 0.4f, 0.135f), V(-0.05f, 0.3f, 0.19f));
        torso.Tube(Black, 0.007f, 5, V(0.09f, 0.52f, 0.03f), V(0.09f, 0.4f, 0.135f), V(0.05f, 0.3f, 0.19f));
        torso.Box(Black, V(0f, 0.26f, 0.215f), V(0.075f, 0.05f, 0.03f), 0.012f, null, 1);
        torso.Lathe(Steel, V(0f, 0.255f, 0.24f), Vector3.forward, 14, new Vector2(0.036f, 0f), new Vector2(0.036f, 0.045f), new Vector2(0.028f, 0.046f), new Vector2(0f, 0.03f));
        Transform body = model.Part("Body", null, Vector3.zero, torso);
        Head(model, model.Joint("Head", body, V(0f, 0.6f, 0.02f), Quaternion.Euler(4f, 0f, -7f)));

        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            if (!isWhole) model.Part("Wing" + which, body, V(side * 0.09f, 0.42f, -0.12f), Wing(side));
            var sleeve = new Sculpt();
            new Volume().Limb(Vector3.zero, V(0f, -0.11f, 0f), 0.075f, 0.082f).Cut(V(0f, -0.13f, 0f), Vector3.down).Skin(sleeve, Shirt, Body * 0.8f);
            new Volume().Limb(V(0f, -0.1f, 0f), V(0f, -0.3f, 0f), 0.046f, 0.04f).Skin(sleeve, side < 0f ? Green : tan, Fine * 1.4f);
            Transform upper = model.Part("Upper arm" + which, body, V(side * 0.2f, 0.42f, 0f), sleeve, Quaternion.Euler(-24f, 0f, side * (side < 0f ? 38f : 34f)));
            var lower = new Sculpt();
            if (side < 0f)
            {
                new Volume().Limb(Vector3.zero, V(0f, -0.27f, 0f), 0.041f, 0.033f).Skin(lower, grey, Fine * 1.4f);
                Rings(lower, 0f, 0.043f);
                Transform hand = model.Part("Hand L", model.Part("Lower arm L", upper, V(0f, -0.3f, 0f), lower, Quaternion.Euler(-30f, 0f, -72f)), V(0f, -0.27f, 0f), People.Hand(tan, -1f), Quaternion.Euler(0f, 90f, 0f));
                hand.localScale = Vector3.one * 1.35f;
            }
            else
            {
                // The other hand became one with the selfie stick.
                new Volume().Limb(Vector3.zero, V(0f, -0.11f, 0f), 0.042f, 0.03f).Skin(lower, green, Fine * 1.4f);
                Rings(lower, -0.1f, 0.036f);
                lower.Tube(Steel, 0.012f, 7, V(0f, -0.1f, 0f), V(0f, -0.62f, 0f));
                lower.Tube(Steel, 0.008f, 7, V(0f, -0.6f, 0f), V(0f, -0.84f, 0f));
                Transform stick = model.Part("Stick", upper, V(0f, -0.3f, 0f), lower, Quaternion.Euler(-62f, 0f, 46f));
                model.Part("Phone", stick, V(0f, -0.86f, 0f), Phone()).rotation = Quaternion.Euler(0f, 6f, 8f);
            }

            var leg = new Sculpt();
            new Volume().Limb(Vector3.zero, V(0f, -0.19f, 0f), 0.088f, 0.095f).Cut(V(0f, -0.21f, 0f), Vector3.down).Skin(leg, Shorts, Body);
            if (side < 0f)
            {
                new Volume().Limb(V(0f, -0.18f, 0f), V(0f, -0.4f, 0f), 0.052f, 0.045f).Limb(V(0f, -0.4f, 0f), V(0f, -0.68f, -0.05f), 0.045f, 0.033f).Ball(V(0f, -0.72f, 0f), V(0.04f, 0.03f, 0.085f), 0.03f).Skin(leg, tan, Fine * 1.5f);
                // One sock, one flip-flop.
                new Volume().Limb(V(0f, -0.55f, -0.028f), V(0f, -0.68f, -0.05f), 0.044f, 0.04f).Ball(V(0f, -0.72f, -0.01f), V(0.045f, 0.034f, 0.08f), 0.03f).Skin(leg, White, Fine * 1.5f);
                leg.Box(Red, V(0f, -0.76f, 0.01f), V(0.05f, 0.011f, 0.12f), 0.01f, null, 1);
            }
            else leg.Lathe(Wood, V(0f, -0.17f, 0f), Vector3.down, 10, new Vector2(0.05f, 0f), new Vector2(0.032f, 0.05f), new Vector2(0.05f, 0.1f), new Vector2(0.05f, 0.14f), new Vector2(0.026f, 0.18f), new Vector2(0.042f, 0.34f), new Vector2(0.022f, 0.44f), new Vector2(0.034f, 0.47f), new Vector2(0.018f, 0.6f), new Vector2(0f, 0.6f));
            model.Part("Leg" + which, body, V(side * 0.09f, 0.03f, 0f), leg, Quaternion.Euler(side < 0f ? 16f : 34f, 0f, side * 7f));
        }
        return model.Save();
    }

    static void Rings(Sculpt sculpt, float y, float radius)
    {
        if (isWhole) return;
        for (int i = 0; i < 9; i++)
        {
            Vector3 outward = Quaternion.Euler(0f, i * 40f, 0f) * Vector3.forward;
            sculpt.Beam(Thread, outward * radius + V(0f, y - 0.018f, 0f), outward * radius + V(0f, y + 0.018f, 0f), 0.004f, 0.004f);
        }
    }

    // A line of crude stitches over whatever lies underneath.
    static void Seam(Sculpt sculpt, Volume under, Vector3 from, Vector3 to, int count)
    {
        if (isWhole) return;
        var line = new Vector3[count];
        for (int i = 0; i < count; i++) line[i] = under.Touch(Vector3.Lerp(from, to, i / (count - 1f)), Vector3.back);
        sculpt.Tube(Thread, line, _ => 0.005f, 5);
        Vector3 across = Vector3.Cross((to - from).normalized, Vector3.forward) * 0.022f;
        for (int i = 1; i < count - 1; i++) sculpt.Beam(Thread, line[i] - across + Vector3.forward * 0.004f, line[i] + across + Vector3.forward * 0.004f, 0.0045f, 0.0045f);
    }

    static void Head(Model model, Transform joint)
    {
        Volume Skull() => new Volume().Ball(V(0f, 0.19f, 0f), V(0.15f, 0.155f, 0.145f)).Ball(V(0f, 0.07f, 0.035f), V(0.115f, 0.085f, 0.105f), 0.06f).Limb(V(0f, 0.16f, 0.14f), V(0f, 0.12f, 0.185f), 0.016f, 0.024f, 0.018f)
            .CarveBall(V(-0.06f, 0.195f, 0.14f), V(0.05f, 0.05f, 0.03f), 0.02f).CarveBall(V(0.058f, 0.19f, 0.14f), V(0.034f, 0.034f, 0.026f), 0.02f)
            .Ball(V(-0.155f, 0.15f, 0f), V(0.02f, 0.05f, 0.035f), 0.015f).Ball(V(0.155f, 0.17f, 0f), V(0.018f, 0.034f, 0.026f), 0.015f);
        Volume head = Skull();
        var skin = new Sculpt();
        // Two halves that never met before.
        Skull().Cut(V(0.012f, 0f, 0f), Vector3.right).Skin(skin, green, Fine);
        Skull().Cut(V(0.012f, 0f, 0f), Vector3.left).Skin(skin, tan, Fine);
        Seam(skin, head, V(0.012f, 0.32f, 0.5f), V(0.012f, 0.2f, 0.5f), 6);
        Seam(skin, head, V(-0.13f, 0.13f, 0.5f), V(-0.07f, 0.09f, 0.5f), 5);
        (Vector3, Vector3) Face(float x, float y)
        {
            float angle = x / 0.12f;
            Vector3 point = head.Touch(V(Mathf.Sin(angle) * 0.5f, y, 0.02f + Mathf.Cos(angle) * 0.5f), V(-Mathf.Sin(angle), 0f, -Mathf.Cos(angle)));
            return (point, head.Normal(point));
        }
        Grin.On(skin, Face, 0.115f, 0.035f, 0.045f, 0.05f, 11, "#e9dfb8", 9);
        // A straw hat, for the sun.
        skin.Lathe(Straw, V(0f, 0.285f, -0.01f), V(0.12f, 1f, -0.12f), 18, new Vector2(0.255f, -0.02f), new Vector2(0.15f, 0.005f), new Vector2(0.14f, 0.1f), new Vector2(0.1f, 0.125f), new Vector2(0f, 0.12f));
        skin.Lathe(Straw.Times(0.7f), V(0f, 0.283f, -0.01f), V(0.12f, 1f, -0.12f), 18, new Vector2(0f, -0.01f), new Vector2(0.255f, -0.028f), new Vector2(0.255f, -0.018f));
        skin.Lathe(Red, V(0f, 0.285f, -0.01f), V(0.12f, 1f, -0.12f), 18, new Vector2(0.153f, 0.006f), new Vector2(0.149f, 0.045f));
        model.Part("Face", joint, Vector3.zero, skin);
        foreach (float side in Sides)
        {
            float size = side < 0f && !isWhole ? 0.047f : 0.034f;
            var eye = new Sculpt();
            new Volume().Ball(Vector3.zero, Vector3.one * size).Skin(eye, White, Tiny);
            new Volume().Ball(V(0f, 0f, size * 0.88f), V(size * 0.3f, size * 0.3f, size * 0.17f)).Skin(eye, side < 0f && !isWhole ? Red : Black, 0.0045f);
            model.Part("Eye" + (side < 0f ? " L" : " R"), joint, V(side * 0.059f, 0.193f, side < 0f ? 0.122f : 0.121f), eye, Quaternion.Euler(side < 0f ? -4f : 6f, side * -7f, 0f));
        }
    }

    // Half a beach parasol, stretched over somebody's ribs.
    static Sculpt Wing(float side)
    {
        var s = new Sculpt();
        Vector3 root = Vector3.zero, wrist = V(side * 0.62f, 0.42f, -0.05f), low = V(side * 0.08f, -0.42f, -0.02f);
        Vector3[] tips = { V(side * 1.55f, 0.5f, -0.12f), V(side * 1.42f, -0.02f, -0.1f), V(side * 1.02f, -0.38f, -0.07f), V(side * 0.55f, -0.5f, -0.04f), low };
        s.Tube(Bone, new[] { root, V(side * 0.3f, 0.28f, -0.04f), wrist }, t => Mathf.Lerp(0.032f, 0.022f, t), 6);
        foreach (Vector3 tip in tips) if (tip != low) s.Tube(Bone, new[] { wrist, Vector3.Lerp(wrist, tip, 0.5f) + V(0f, 0.05f, 0f), tip }, t => Mathf.Lerp(0.018f, 0.006f, t), 5);
        for (int i = 0; i < tips.Length - 1; i++)
        {
            // Every panel hangs in a curve between two ribs.
            Paint paint = i % 2 == 0 ? Red : Cream;
            Vector3 from = i == tips.Length - 2 ? root : wrist;
            const int steps = 6;
            int first = s.Add(wrist, Vector3.forward, paint);
            for (int k = 0; k <= steps; k++)
            {
                float t = k / (float)steps;
                Vector3 edge = Vector3.Lerp(tips[i], tips[i + 1], t);
                s.Add(Vector3.Lerp(edge, wrist, Mathf.Sin(t * Mathf.PI) * 0.2f), Vector3.forward, paint.Times(1f - 0.25f * Mathf.Sin(t * Mathf.PI)));
            }
            for (int k = 0; k < steps; k++) s.BothSides(first, first + 1 + k, first + 2 + k);
            if (from == root)
            {
                int a = s.Add(root, Vector3.forward, paint);
                s.Add(wrist, Vector3.forward, paint);
                s.Add(low, Vector3.forward, paint);
                s.BothSides(a, a + 1, a + 2);
            }
        }
        // Patches where it tore before.
        s.Prism(Shorts, V(side * 0.95f, 0.02f, -0.075f), new Vector2(0.09f, 0.012f), V(side * 0.99f, 0.17f, -0.075f), new Vector2(0.08f, 0.012f));
        for (int i = 0; i < 4; i++) s.Beam(Thread, V(side * (0.86f + i * 0.055f), 0.0f, -0.06f), V(side * (0.87f + i * 0.055f), 0.05f, -0.06f), 0.005f, 0.005f);
        return s;
    }

    // The back of the phone looks at you. Five stars, of course.
    static Sculpt Phone()
    {
        var s = new Sculpt();
        s.Box(Black, Vector3.zero, V(0.15f, 0.078f, 0.01f), 0.012f, null, 1);
        s.Lathe(Flash, V(-0.115f, 0.042f, 0.01f), Vector3.forward, 10, new Vector2(0.018f, 0f), new Vector2(0f, 0.004f));
        for (int i = 0; i < 5; i++)
        {
            Vector3 middle = V(-0.1f + i * 0.05f, -0.022f, 0.013f);
            int first = s.Add(middle, Vector3.forward, Star);
            for (int k = 0; k < 10; k++) s.Add(middle + V(Mathf.Sin(k * Mathf.PI / 5f), Mathf.Cos(k * Mathf.PI / 5f), 0f) * (k % 2 == 0 ? 0.023f : 0.01f), Vector3.forward, Star);
            for (int k = 0; k < 10; k++) s.Triangle(first, first + 1 + k, first + 1 + (k + 1) % 10);
        }
        return s;
    }
}
