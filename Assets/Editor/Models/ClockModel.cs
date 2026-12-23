using UnityEngine;

// The wall clock above the beds, and what it turns into at three. Hangs flat, its face looks along +z.
public static class ClockModel
{
    const float Radius = 0.17f;

    static readonly Paint Wood = Paint.Of("#4a2714", 0.55f), Brass = Paint.Of("#b98a3a", 0.75f, 0.9f), Dial = Paint.Of("#e9dfc3", 0.4f),
        Ink = Paint.Of("#17110f", 0.4f), OldDial = Paint.Of("#c9b179", 0.35f), Hollow = Paint.Of("#0b0405", 0.4f), Glow = Paint.Of("#ffe9a8", 0.5f, 0f, 6f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static GameObject Build()
    {
        var model = new Model("Clock");
        var body = new Sculpt();
        new Volume().Ring(Vector3.zero, Radius + 0.018f, Radius + 0.018f, 0.03f).Skin(body, Wood, 0.024f, V(0f, 0f, 0.03f), Quaternion.Euler(90f, 0f, 0f));
        // A carved crest with a small bell, and a case for the pendulum.
        new Volume().Limb(V(-0.075f, 0.185f, 0.03f), V(0f, 0.235f, 0.03f), 0.014f, 0.024f).Limb(V(0.075f, 0.185f, 0.03f), V(0f, 0.235f, 0.03f), 0.014f, 0.024f).Ball(V(0f, 0.262f, 0.03f), Vector3.one * 0.018f).Skin(body, Wood, 0.02f);
        body.Box(Wood, V(0f, -0.3f, 0.012f), V(0.075f, 0.13f, 0.012f), 0.008f);
        foreach (float side in new[] { -1f, 1f }) body.Box(Wood, V(side * 0.068f, -0.3f, 0.035f), V(0.01f, 0.13f, 0.03f), 0.006f);
        body.Box(Wood, V(0f, -0.435f, 0.035f), V(0.085f, 0.012f, 0.036f), 0.008f);
        body.Lathe(Dial, V(0f, 0f, 0.02f), Vector3.forward, 24, new Vector2(Radius, 0f), new Vector2(Radius * 0.98f, 0.012f), new Vector2(0f, 0.014f));
        body.Lathe(Brass, V(0f, 0f, 0.03f), Vector3.forward, 24, new Vector2(Radius + 0.004f, 0f), new Vector2(Radius + 0.002f, 0.012f), new Vector2(Radius - 0.008f, 0.006f), new Vector2(Radius - 0.01f, 0f));
        for (int hour = 0; hour < 12; hour++)
        {
            Quaternion turn = Quaternion.Euler(0f, 0f, -hour * 30f);
            bool isQuarter = hour % 3 == 0;
            body.Box(Ink, turn * V(0f, 0.132f, 0f) + V(0f, 0f, 0.0345f), V(isQuarter ? 0.0075f : 0.0035f, isQuarter ? 0.02f : 0.014f, 0.002f), 0.001f, turn, 1);
        }
        model.Part("Case", null, Vector3.zero, body);

        // Seen from the front the model looks at you, so its right is on your left.
        model.Part("Hour hand", null, V(0f, 0f, 0.041f), Hand(0.075f, 0.0075f), Quaternion.Euler(0f, 0f, -2f));
        model.Part("Minute hand", null, V(0f, 0f, 0.046f), Hand(0.12f, 0.005f));
        var pendulum = new Sculpt();
        pendulum.Tube(Brass, 0.003f, 6, V(0f, 0f, 0f), V(0f, -0.2f, 0f));
        pendulum.Lathe(Brass, V(0f, -0.215f, -0.004f), Vector3.forward, 24, new Vector2(0f, -0.004f), new Vector2(0.034f, 0f), new Vector2(0.034f, 0.004f), new Vector2(0f, 0.01f));
        model.Part("Pendulum", null, V(0f, -0.17f, 0.035f), pendulum, Quaternion.Euler(0f, 0f, 6f));
        return model.Save();
    }

    static Sculpt Hand(float length, float width)
    {
        var sculpt = new Sculpt();
        sculpt.Tube(Ink, new[] { V(0f, -0.02f, 0f), V(0f, length * 0.35f, 0f), V(0f, length * 0.7f, 0f), V(0f, length, 0f) }, t => Mathf.Lerp(width, 0.0015f, t * t), 8);
        sculpt.Lathe(Brass, V(0f, 0f, -0.002f), Vector3.forward, 16, new Vector2(0.011f, 0f), new Vector2(0.011f, 0.006f), new Vector2(0f, 0.008f));
        return sculpt;
    }

    public static GameObject BuildLaughing()
    {
        var model = new Model("Clock laughing");
        var body = new Sculpt();
        // The same clock, but soft: the rim has sagged and drips.
        var rim = new Volume();
        const int steps = 26;
        Vector3 Rim(int i)
        {
            float angle = i * 2f * Mathf.PI / steps, sag = Mathf.Max(0f, -Mathf.Sin(angle));
            return V(Mathf.Cos(angle) * (0.19f + 0.012f * Mathf.Sin(angle * 5f)), Mathf.Sin(angle) * 0.19f * (1f + sag * 0.32f) + 0.006f * Mathf.Sin(angle * 7f), 0.03f);
        }
        for (int i = 0; i < steps; i++) rim.Limb(Rim(i), Rim(i + 1), 0.028f + 0.006f * Mathf.Sin(i * 1.7f), 0.028f + 0.006f * Mathf.Sin((i + 1) * 1.7f), 0.012f);
        foreach ((float x, float length) in new[] { (-0.13f, 0.09f), (-0.07f, 0.17f), (-0.01f, 0.1f), (0.055f, 0.22f), (0.115f, 0.07f) })
        {
            float y = -0.19f * Mathf.Sqrt(1f - x * x / 0.037f) * 1.3f;
            rim.Limb(V(x, y, 0.035f), V(x * 1.02f, y - length, 0.03f), 0.018f, 0.006f, 0.03f).Ball(V(x * 1.02f, y - length, 0.03f), V(0.011f, 0.017f, 0.011f), 0.012f);
        }
        foreach (float side in new[] { -1f, 1f }) rim.Limb(V(side * 0.07f, 0.185f, 0.03f), V(side * 0.115f, 0.285f, 0.045f), 0.026f, 0.004f, 0.03f);
        rim.Skin(body, Wood, 0.022f);

        // The dial bulges outwards into a face.
        var dial = new Volume().Ball(V(0f, -0.02f, 0.0f), V(0.182f, 0.215f, 0.085f)).Limb(V(-0.1f, 0.082f, 0.06f), V(-0.025f, 0.05f, 0.085f), 0.013f, 0.02f, 0.03f).Limb(V(0.1f, 0.082f, 0.06f), V(0.025f, 0.05f, 0.085f), 0.013f, 0.02f, 0.03f);
        foreach (float side in new[] { -1f, 1f })
        {
            dial.CarveBall(V(side * 0.066f, 0.035f, 0.09f), V(0.042f, 0.03f, 0.035f), 0.014f, Quaternion.Euler(0f, 0f, side * 18f));
            dial.Ball(V(side * 0.115f, -0.03f, 0.055f), V(0.035f, 0.025f, 0.025f), 0.03f);
        }
        dial.Skin(body, OldDial, 0.02f);
        for (int hour = 0; hour < 12; hour++)
        {
            if (hour >= 2 && hour <= 10) continue;
            Vector3 spot = Quaternion.Euler(0f, 0f, -hour * 30f + 5f * Mathf.Sin(hour * 3f)) * V(0f, 0.145f, 0f);
            Vector3 at = dial.Touch(V(spot.x, spot.y, 0.4f), Vector3.back);
            body.Box(Ink, at, V(0.005f, 0.017f, 0.003f), 0.001f, Quaternion.LookRotation(dial.Normal(at), spot), 1);
        }
        (Vector3, Vector3) Face(float x, float y)
        {
            Vector3 point = dial.Touch(V(x, y, 0.4f), Vector3.back);
            return (point, dial.Normal(point));
        }
        Grin.On(body, Face, 0.142f, -0.155f, 0.1f, 0.115f, 15, "#e0d5aa", 8);
        model.Part("Face", null, Vector3.zero, body);

        foreach (float side in new[] { -1f, 1f })
        {
            var eye = new Sculpt();
            new Volume().Ball(Vector3.zero, V(0.034f, 0.026f, 0.02f)).Skin(eye, Hollow, 0.012f);
            new Volume().Ball(V(0f, 0f, 0.0195f), V(0.0065f, 0.0065f, 0.004f)).Skin(eye, Glow, 0.004f);
            model.Part(side < 0f ? "Eye L" : "Eye R", null, V(side * 0.062f, 0.034f, 0.052f), eye);
        }
        return model.Save();
    }
}
