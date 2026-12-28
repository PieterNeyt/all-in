using UnityEngine;
using static Stonework;

// Cloth with somebody behind it: it lies on what sticks out and hangs as a tent from there to its edges.
public class PressedCloth
{
    // Metres it is pushed out, across 1.4 m and down 2.4.
    const int Across = 141, Down = 241;
    readonly float[,] over;

    public PressedCloth()
    {
        var body = new float[Across, Down];
        for (int i = 0; i < Across; i++) for (int k = 0; k < Down; k++) body[i, k] = Body((i / (Across - 1f) - 0.5f) * 1.4f, -2.4f * k / (Down - 1f));
        var now = (float[,])body.Clone();
        for (int turn = 0; turn < 110; turn++)
        {
            var next = new float[Across, Down];
            for (int i = 1; i < Across - 1; i++) for (int k = 1; k < Down - 1; k++)
                // It weighs something, so it pulls harder up and down than aside.
                next[i, k] = Mathf.Max(body[i, k], (now[i - 1, k] + now[i + 1, k]) * 0.2f + now[i, k - 1] * 0.32f + now[i, k + 1] * 0.28f - 0.00001f);
            now = next;
        }
        over = now;
    }

    // Aside from his middle, and down from about 0.7 above his head.
    public float At(float z, float y)
    {
        float a = Mathf.Clamp((z / 1.4f + 0.5f) * (Across - 1f), 0f, Across - 1.001f), b = Mathf.Clamp(-y / 2.4f * (Down - 1f), 0f, Down - 1.001f);
        int i = (int)a, k = (int)b;
        return Mathf.Lerp(Mathf.Lerp(over[i, k], over[i + 1, k], a - i), Mathf.Lerp(over[i, k + 1], over[i + 1, k + 1], a - i), b - k);
    }

    // How far a head, shoulders, a chest, knees and two flat hands come out towards the corridor.
    static float Body(float z, float y)
    {
        float Bump(float z0, float y0, float wide, float high, float deep) => deep * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((z - z0) / wide, 2f) - Mathf.Pow((y - y0) / high, 2f)));
        float Line(Vector2 a, Vector2 b, float ra, float rb, float da, float db)
        {
            Vector2 p = H(z, y);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude), away = (p - Vector2.Lerp(a, b, t)).magnitude / Mathf.Lerp(ra, rb, t);
            return away >= 1f ? 0f : Mathf.Lerp(da, db, t) - Mathf.Lerp(ra, rb, t) * (1f - Mathf.Sqrt(1f - away * away));
        }
        float head = Bump(0.02f, -0.85f, 0.085f, 0.13f, 0.17f);
        if (head > 0.02f)
        {
            foreach (float side in Sides) head -= 0.02f * Flesh.Bell(z - 0.02f - side * 0.031f, 0.017f) * Flesh.Bell(y + 0.835f, 0.014f);
            head += 0.012f * Flesh.Bell(z - 0.02f, 0.011f) * Flesh.Bell(y + 0.865f, 0.02f);
            head -= 0.026f * Flesh.Bell(z - 0.02f, 0.02f) * Flesh.Bell(y + 0.913f, 0.016f);
        }
        float most = Mathf.Max(head, Mathf.Max(Line(H(-0.14f, -1.1f), H(0.14f, -1.1f), 0.05f, 0.05f, 0.05f, 0.05f), Bump(0f, -1.24f, 0.13f, 0.17f, 0.065f)));
        most = Mathf.Max(most, Bump(0.09f, -1.93f, 0.045f, 0.07f, 0.075f));
        foreach (float side in Sides)
        {
            Vector2 palm = H(side * 0.27f, -0.98f - 0.05f * side);
            most = Mathf.Max(most, Bump(palm.x, palm.y, 0.043f, 0.05f, 0.105f));
            for (int i = 0; i < 5; i++)
            {
                // The last one is the thumb.
                float lean = i == 4 ? -side * 1.1f : (i - 1.5f) * 0.24f, far = i == 4 ? 0.08f : i == 0 || i == 3 ? 0.115f : 0.13f;
                most = Mathf.Max(most, Line(palm, palm + H(Mathf.Sin(lean), Mathf.Cos(lean)) * far, 0.013f, 0.0085f, 0.105f, 0.112f));
            }
        }
        return most;
    }
}
