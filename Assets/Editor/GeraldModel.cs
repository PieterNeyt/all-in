using System.Linq;
using UnityEngine;

// Gerald, who came for one night. The same person as the Reviewer, but made to move: Gerald.cs puts him in his poses.
// Origin on the floor between his feet, looks to +z. A fan is three pieces of a beach parasol that slide over each other around the wrist of a wing.
public static class GeraldModel
{
    const float Body = 0.03f, Fine = 0.0145f, Tiny = 0.0095f;
    public const float Hips = 0.79f, Thigh = 0.36f, Upper = 0.29f, Lower = 0.26f;

    static readonly Paint Green = Paint.Of("#8ba36a", 0.45f), Tan = Paint.Of("#d3a273", 0.4f), Grey = Paint.Of("#8d8a94", 0.4f), Shirt = Paint.Of("#2f8f96", 0.15f).With(Pattern.Flowers, "#ffd76a", 12f), Shorts = Paint.Of("#b9a06d", 0.12f),
        Thread = Paint.Of("#17110f", 0.3f), Steel = Paint.Of("#a9adb0", 0.85f, 0.9f), Black = Paint.Of("#141318", 0.5f), Wood = Paint.Of("#6d4424", 0.35f), Red = Paint.Of("#c23a2c", 0.15f).With(Pattern.Cloth, "#9c2a20", 7f), Cream = Paint.Of("#ecdfc0", 0.15f).With(Pattern.Cloth, "#d2c29c", 7f),
        White = Paint.Of("#f1ede2", 0.85f), Star = Paint.Of("#ffc93a", 0.4f, 0f, 1.4f), Straw = Paint.Of("#d9bd7c", 0.1f), Bone = Paint.Of("#5b4a40", 0.3f), Tired = Paint.Of("#6c6f52", 0.35f), Hair = Paint.Of("#4a3a26", 0.3f);

    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);

    public static GameObject Build()
    {
        var model = new Model("Gerald");
        var torso = new Sculpt();
        Volume shirt = new Volume().Ball(V(0f, 0.18f, 0.02f), V(0.185f, 0.17f, 0.155f)).Ball(V(0f, 0.4f, 0f), V(0.195f, 0.13f, 0.12f), 0.08f).Cut(V(0f, 0.07f, 0f), Vector3.down);
        shirt.Skin(torso, Shirt, Body);
        new Volume().Ball(V(0f, 0.05f, 0f), V(0.17f, 0.12f, 0.14f)).Cut(V(0f, 0.1f, 0f), Vector3.up).Skin(torso, Shorts, Body);
        new Volume().Limb(V(0f, 0.48f, 0f), V(0f, 0.62f, 0.01f), 0.06f, 0.054f).Skin(torso, Grey, Fine * 1.3f);
        Seam(torso, shirt, V(-0.12f, 0.44f, 0.4f), V(0.1f, 0.12f, 0.4f), 9);
        foreach (float side in Sides)
        {
            torso.Lathe(Steel, V(side * 0.05f, 0.57f, 0.005f), V(side, 0f, 0f), 8, H(0.018f, 0f), H(0.018f, 0.05f), H(0.036f, 0.051f), H(0.036f, 0.074f), H(0f, 0.075f));
            torso.Tube(Black, 0.007f, 5, V(side * 0.09f, 0.52f, 0.03f), V(side * 0.09f, 0.4f, 0.135f), V(side * 0.05f, 0.3f, 0.19f));
        }
        torso.Box(Black, V(0f, 0.26f, 0.21f), V(0.075f, 0.05f, 0.03f), 0.012f, null, 1);
        torso.Lathe(Steel, V(0f, 0.255f, 0.235f), Vector3.forward, 14, H(0.036f, 0f), H(0.036f, 0.045f), H(0.028f, 0.046f), H(0f, 0.03f));
        Transform body = model.Part("Body", null, V(0f, Hips, 0f), torso);
        Head(model, model.Joint("Head", body, V(0f, 0.6f, 0.02f)));
        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            Wing(model, body, side, which);
            Arm(model, body, side, which);
            Leg(model, body, side, which);
        }
        return model.Save();
    }

    // Hangs straight down. The right hand became one with the selfie stick; the thin end slides out.
    static void Arm(Model model, Transform body, float side, string which)
    {
        var sleeve = new Sculpt();
        new Volume().Limb(Vector3.zero, V(0f, -0.11f, 0f), 0.072f, 0.08f).Cut(V(0f, -0.13f, 0f), Vector3.down).Skin(sleeve, Shirt, Body * 0.8f);
        new Volume().Limb(V(0f, -0.1f, 0f), V(0f, -Upper, 0f), 0.044f, 0.039f).Skin(sleeve, side < 0f ? Green : Tan, Fine * 1.4f);
        Transform upper = model.Part("Upper arm" + which, body, V(side * 0.2f, 0.42f, 0f), sleeve);
        var lower = new Sculpt();
        new Volume().Limb(Vector3.zero, V(0f, -Lower, 0f), 0.04f, 0.032f).Skin(lower, side < 0f ? Grey : Green, Fine * 1.4f);
        Rings(lower, 0f, 0.042f);
        Transform elbow = model.Part("Lower arm" + which, upper, V(0f, -Upper, 0f), lower);
        if (side < 0f)
        {
            model.Part("Hand L", elbow, V(0f, -Lower, 0f), People.Hand(Tan, -1f)).localScale = Vector3.one * 1.3f;
            return;
        }
        var stick = new Sculpt();
        new Volume().Ball(Vector3.zero, V(0.036f, 0.045f, 0.04f)).Skin(stick, Tan, Fine);
        Rings(stick, -0.035f, 0.024f);
        stick.Tube(Steel, 0.012f, 10, V(0f, -0.02f, 0f), V(0f, -0.52f, 0f));
        stick.Tube(Black, 0.0155f, 10, V(0f, -0.06f, 0f), V(0f, -0.2f, 0f));
        Transform hand = model.Part("Stick", elbow, V(0f, -Lower, 0f), stick);
        var thin = new Sculpt();
        thin.Tube(Steel, 0.0085f, 8, V(0f, 0.46f, 0f), V(0f, -0.06f, 0f));
        Transform end = model.Part("Stick end", hand, V(0f, -0.5f, 0f), thin);
        model.Part("Phone", end, V(0f, -0.1f, 0f), Phone());
    }

    static void Leg(Model model, Transform body, float side, string which)
    {
        var thigh = new Sculpt();
        new Volume().Limb(Vector3.zero, V(0f, -0.19f, 0f), 0.084f, 0.092f).Cut(V(0f, -0.21f, 0f), Vector3.down).Skin(thigh, Shorts, Body);
        if (side > 0f)
        {
            // The leg of a chair.
            thigh.Lathe(Wood, V(0f, -0.17f, 0f), Vector3.down, 14, H(0.05f, 0f), H(0.032f, 0.05f), H(0.048f, 0.1f), H(0.048f, 0.13f), H(0.026f, 0.16f), H(0.03f, 0.19f), H(0f, 0.19f));
            Transform knee = model.Part("Upper leg" + which, body, V(side * 0.09f, 0.02f, 0f), thigh);
            var peg = new Sculpt();
            peg.Lathe(Wood, Vector3.zero, Vector3.down, 14, H(0f, -0.02f), H(0.03f, -0.01f), H(0.042f, 0.1f), H(0.024f, 0.2f), H(0.036f, 0.24f), H(0.018f, 0.44f), H(0.022f, 0.45f), H(0f, 0.45f));
            model.Part("Lower leg" + which, knee, V(0f, -Thigh, 0f), peg);
            return;
        }
        new Volume().Limb(V(0f, -0.18f, 0f), V(0f, -Thigh, 0f), 0.05f, 0.044f).Skin(thigh, Tan, Fine * 1.5f);
        Transform leg = model.Part("Upper leg" + which, body, V(side * 0.09f, 0.02f, 0f), thigh);
        var shin = new Sculpt();
        new Volume().Limb(Vector3.zero, V(0f, -0.36f, -0.015f), 0.044f, 0.032f).Skin(shin, Tan, Fine * 1.5f);
        // One sock, one flip-flop.
        new Volume().Limb(V(0f, -0.2f, -0.008f), V(0f, -0.37f, -0.015f), 0.043f, 0.038f).Ball(V(0f, -0.4f, 0.03f), V(0.043f, 0.032f, 0.085f), 0.03f).Skin(shin, White, Fine * 1.3f);
        shin.Box(Red, V(0f, -0.44f, 0.045f), V(0.05f, 0.01f, 0.12f), 0.01f, null, 1);
        foreach (float way in Sides) shin.Tube(Red, 0.006f, 6, V(0f, -0.405f, 0.11f), V(way * 0.03f, -0.39f, 0.07f), V(way * 0.046f, -0.432f, 0.02f));
        model.Part("Lower leg" + which, leg, V(0f, -Thigh, 0f), shin);
    }

    // Stretched it goes to the side and a little up. Turning a fan over z lays it over the first one.
    static void Wing(Model model, Transform body, float side, string which)
    {
        var s = new Sculpt();
        Vector3 wrist = V(side * 0.4f, 0.24f, -0.02f), low = V(side * 0.03f, -0.4f, 0f);
        s.Tube(Bone, new[] { Vector3.zero, V(side * 0.2f, 0.17f, -0.03f), wrist }, t => Mathf.Lerp(0.03f, 0.02f, t), 10);
        s.Lathe(Steel, wrist + V(0f, 0f, 0.012f), Vector3.back, 14, H(0f, 0f), H(0.026f, 0.002f), H(0.026f, 0.03f), H(0f, 0.032f));
        Vector3 under = wrist + Quaternion.Euler(0f, 0f, side * -112f) * V(side * 0.6f, 0f, 0f);
        Panel(s, Cream, wrist, under, low, 0.16f, 0f);
        Panel(s, Cream, wrist, low, Vector3.zero, 0f, 0f);
        Transform wing = model.Part("Wing" + which, body, V(side * 0.09f, 0.42f, -0.115f), s);
        // From the leading edge down.
        for (int i = 0; i < 3; i++)
        {
            float from = 18f - i * 43f, to = from - 45f, length = 0.74f - i * 0.05f, next = 0.74f - (i + 1) * 0.05f, away = 0.006f * (i - 1);
            Vector3 a = Quaternion.Euler(0f, 0f, side * from) * V(side * length, 0f, 0f), b = Quaternion.Euler(0f, 0f, side * to) * V(side * next, 0f, 0f);
            var fan = new Sculpt();
            fan.Tube(Bone, new[] { Vector3.zero, a * 0.5f + V(0f, 0.012f, -0.006f), a }, t => Mathf.Lerp(0.013f, 0.005f, t), 8);
            fan.Lathe(Steel, a, a, 8, H(0.007f, -0.012f), H(0.007f, 0.004f), H(0f, 0.008f));
            Panel(fan, i % 2 == 0 ? Red : Cream, Vector3.zero, a, b, 0.17f, away);
            if (i == 1)
            {
                // Where it tore before.
                Vector3 patch = (a + b) * 0.36f;
                foreach (float face in Sides) fan.Box(Shorts, patch + V(0f, 0f, away + face * 0.012f), V(0.06f, 0.07f, 0.002f), 0.0015f, Quaternion.Euler(0f, 0f, side * 12f), 1);
            }
            model.Part($"Fan{which} {i + 1}", wing, wrist, fan);
        }
    }

    // Cloth between two ribs, slack at the edge and hollow in the middle.
    static void Panel(Sculpt s, Paint paint, Vector3 root, Vector3 a, Vector3 b, float slack, float away)
    {
        const int rows = 5, columns = 9;
        foreach (float side in Sides)
            s.Sheet(paint, (r, c) =>
            {
                float bend = Mathf.Sin(c * Mathf.PI);
                Vector3 edge = Vector3.Lerp(a, b, c);
                Vector3 point = Vector3.Lerp(root, Vector3.Lerp(edge, root, bend * slack), Mathf.Lerp(0.02f, 1f, r));
                return (point + V(0f, 0f, away + side * 0.0008f - bend * 0.03f * r), V(0f, 0.15f * bend, side).normalized);
            }, rows, columns);
        // A hem.
        s.Tube(paint.Times(0.7f), Enumerable.Range(0, columns).Select(i =>
        {
            float t = i / (columns - 1f), bend = Mathf.Sin(t * Mathf.PI);
            return Vector3.Lerp(Vector3.Lerp(a, b, t), root, bend * slack) + V(0f, 0f, away - bend * 0.03f);
        }).ToArray(), _ => 0.004f, 5);
    }

    static void Rings(Sculpt sculpt, float y, float radius)
    {
        for (int i = 0; i < 9; i++)
        {
            Vector3 outward = Quaternion.Euler(0f, i * 40f, 0f) * Vector3.forward;
            sculpt.Beam(Thread, outward * radius + V(0f, y - 0.018f, 0f), outward * radius + V(0f, y + 0.018f, 0f), 0.004f, 0.004f);
        }
    }

    static void Seam(Sculpt sculpt, Volume under, Vector3 from, Vector3 to, int count)
    {
        var line = new Vector3[count];
        for (int i = 0; i < count; i++) line[i] = under.Touch(Vector3.Lerp(from, to, i / (count - 1f)), Vector3.back);
        sculpt.Tube(Thread, line, _ => 0.0045f, 5);
        Vector3 across = Vector3.Cross((to - from).normalized, Vector3.forward) * 0.022f;
        for (int i = 1; i < count - 1; i++) sculpt.Beam(Thread, line[i] - across + Vector3.forward * 0.004f, line[i] + across + Vector3.forward * 0.004f, 0.004f, 0.004f);
    }

    static void Head(Model model, Transform joint)
    {
        Volume Skull() => new Volume().Ball(V(0f, 0.19f, 0f), V(0.145f, 0.15f, 0.14f)).Ball(V(0f, 0.07f, 0.035f), V(0.112f, 0.083f, 0.102f), 0.06f).Limb(V(0f, 0.16f, 0.135f), V(0f, 0.12f, 0.18f), 0.016f, 0.024f, 0.018f)
            .CarveBall(V(-0.058f, 0.195f, 0.135f), V(0.05f, 0.05f, 0.03f), 0.02f).CarveBall(V(0.056f, 0.19f, 0.135f), V(0.036f, 0.036f, 0.026f), 0.02f)
            .Ball(V(-0.15f, 0.15f, 0f), V(0.02f, 0.05f, 0.035f), 0.015f).Ball(V(0.15f, 0.17f, 0f), V(0.018f, 0.034f, 0.026f), 0.015f);
        Volume head = Skull();
        var skin = new Sculpt();
        // Two halves that never met before.
        Skull().Cut(V(0.012f, 0f, 0f), Vector3.right).Skin(skin, Green, Fine);
        Skull().Cut(V(0.012f, 0f, 0f), Vector3.left).Skin(skin, Tan, Fine);
        int jawed = skin.Count;
        Seam(skin, head, V(0.012f, 0.32f, 0.5f), V(0.012f, 0.215f, 0.5f), 6);
        Seam(skin, head, V(-0.12f, 0.13f, 0.5f), V(-0.07f, 0.1f, 0.5f), 5);
        foreach (float side in Sides)
        {
            // Friendly, and very tired.
            var brow = new Vector3[5];
            for (int i = 0; i < brow.Length; i++)
            {
                float t = i / 4f;
                brow[i] = head.Touch(V(side * (0.026f + t * 0.06f), 0.262f + Mathf.Sin(t * Mathf.PI) * 0.008f - t * 0.02f, 0.5f), Vector3.back);
            }
            skin.Tube(Hair, brow, t => Mathf.Lerp(0.009f, 0.005f, t), 6);
        }
        int browed = skin.Count;
        // A straw hat, for the sun.
        Vector3 tilt = V(0.1f, 1f, -0.12f), crown = V(0f, 0.278f, -0.01f);
        skin.Lathe(Straw, crown, tilt, 28, H(0.25f, -0.02f), H(0.15f, 0.005f), H(0.14f, 0.1f), H(0.1f, 0.125f), H(0f, 0.12f));
        skin.Lathe(Straw.Times(0.7f), crown - V(0f, 0.002f, 0f), tilt, 28, H(0f, -0.01f), H(0.25f, -0.024f));
        skin.Lathe(Red, crown, tilt, 28, H(0.153f, 0.006f), H(0.149f, 0.045f));
        // Ends of straw that came loose.
        for (int i = 0; i < 14; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 26f + i % 3 * 7f, 0f) * Vector3.forward;
            skin.Tube(Straw.Times(0.9f), 0.0025f, 4, crown + way * 0.24f + V(0f, -0.022f, 0f), crown + way * (0.275f + i % 4 * 0.012f) + V(0f, -0.035f - i % 3 * 0.01f, 0f));
        }
        model.Living("Face", joint, skin, skin, ("Open", skin.Bent(jawed, Model.Jaw(0.05f))), ("Brows", skin.Bent(browed, Model.Brows(0.262f))));

        (Vector3, Vector3) Face(float x, float y)
        {
            float angle = x / 0.118f;
            Vector3 point = head.Touch(V(Mathf.Sin(angle) * 0.5f, y, 0.02f + Mathf.Cos(angle) * 0.5f), V(-Mathf.Sin(angle), 0f, -Mathf.Cos(angle)));
            return (point, head.Normal(point));
        }
        Sculpt Laugh(float drop)
        {
            var grin = new Sculpt();
            Grin.On(grin, Face, 0.108f, 0.036f, 0.042f, 0.034f, 11, "#e9dfb8", 9, drop);
            return grin;
        }
        model.Living("Mouth", joint, Laugh(0f), Laugh(0f), ("Open", Laugh(0.034f)), ("Round", Laugh(0.012f)));

        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            float size = side < 0f ? 0.045f : 0.033f;
            Vector3 at = V(side * 0.057f, 0.193f, 0.117f);
            var eye = new Sculpt();
            new Volume().Ball(Vector3.zero, Vector3.one * size).Skin(eye, White, Tiny);
            eye.Lathe(Black, V(0f, 0f, size * 0.9f), Vector3.forward, 16, H(size * 0.4f, 0f), H(size * 0.32f, size * 0.1f), H(0f, size * 0.13f));
            model.Part("Eye" + which, joint, at, eye, Quaternion.Euler(side < 0f ? -4f : 6f, side * -7f, 0f));
            var lid = new Sculpt();
            new Volume().Ball(Vector3.zero, Vector3.one * (size + 0.0035f)).Cut(Vector3.zero, Vector3.down).Skin(lid, side < 0f ? Tired : Tan.Times(0.8f), Tiny);
            model.Part("Lid" + which, joint, at, lid, Quaternion.Euler(-28f, 0f, 0f));
        }
    }

    // Read from +z when the stick points to -y. Five stars, of course.
    static Sculpt Phone()
    {
        var s = new Sculpt();
        s.Box(Black, Vector3.zero, V(0.15f, 0.078f, 0.01f), 0.012f, null, 2);
        foreach (float side in Sides)
            for (int i = 0; i < 5; i++)
            {
                Vector3 middle = V(-0.1f + i * 0.05f, 0f, side * 0.0106f), out1 = Vector3.forward * side;
                int first = s.Add(middle, out1, Star);
                for (int k = 0; k < 10; k++) s.Add(middle + V(Mathf.Sin(k * Mathf.PI / 5f), Mathf.Cos(k * Mathf.PI / 5f), 0f) * (k % 2 == 0 ? 0.023f : 0.01f), out1, Star);
                for (int k = 0; k < 10; k++) s.Triangle(first, first + 1 + k, first + 1 + (k + 1) % 10);
            }
        return s;
    }
}
