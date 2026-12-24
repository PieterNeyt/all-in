using System.Linq;
using UnityEngine;

// What is only there in the scare, from closer than anybody ever stands: skin and slime that hang between his jaws, sinews over the cheeks and swollen vessels around the eyes.
public static class DemonFlesh
{
    static readonly Color Skin = Flesh.Of("#4a100e"), Thin = Flesh.Of("#5e221b"), Vessel = Flesh.Of("#2c0510"), Tendon = Flesh.Of("#6a352a"), Slime = Flesh.Of("#4c432c"), Red = Flesh.Of("#650507");

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static float Own(int i, float seed) => Mathf.Repeat(Mathf.Sin(i * 12.9f + seed * 78.2f) * 437.5f, 1f);

    public static Sculpt Build(int stage, bool isOpen)
    {
        var s = new DemonSkull(stage, isOpen);
        var sculpt = new Sculpt();
        float much = stage == 0 ? 0f : s.G;
        Webs(sculpt, s, much);
        Tendons(sculpt, s, much);
        Vessels(sculpt, s, much);
        Curtain(sculpt, s, much);
        return sculpt;
    }

    // Behind the corners of the mouth the cheek is nothing but rags.
    static void Webs(Sculpt sculpt, DemonSkull s, float much)
    {
        foreach (float side in DemonHead.Sides)
            for (int i = 0; i < 4; i++)
            {
                float from = new[] { 0.6f, 0.73f, 0.83f, 0.92f }[i], wide = new[] { 0.09f, 0.07f, 0.07f, 0.06f }[i], own = Own(i, side);
                sculpt.Hide(DemonHead.Wet, 11, 6, (r, c) =>
                {
                    // Pulled thin in the middle, like something that sticks.
                    float middle = 4f * r * (1f - r), v = (c - 0.5f) * Mathf.Lerp(1f, 0.16f + 0.3f * own, Mathf.Sqrt(middle)), u = side * Mathf.Min(0.985f, from + wide * (0.5f + v));
                    Vector3 a = DemonHead.Lip(s, u, true, 0.004f, -0.002f), b = DemonHead.Lip(s, side * Mathf.Min(0.985f, Mathf.Abs(u) + 0.04f * (own - 0.5f)), false, 0.004f, -0.002f);
                    return Vector3.Lerp(a, b, r) + V(a.x, 0f, a.z).normalized * (-0.016f * s.Open * middle + 0.004f * much * Mathf.Sin(c * 9f + r * 5f));
                }, (p, n, r, c) => Color.Lerp(Skin, Thin, 4f * r * (1f - r) * 0.7f) * ((0.55f + 0.8f * Flesh.Noise(p, 80f)) * much), side > 0f);
            }
    }

    static void Tendons(Sculpt sculpt, DemonSkull s, float much)
    {
        foreach (float side in DemonHead.Sides)
            for (int i = 0; i < 9; i++)
            {
                float u = side * (0.24f + 0.085f * i), own = Own(i, side * 3f), high = s.Upper(u), top = high + s.M(0.05f, 0.062f) * (0.7f + 0.6f * own), thick = much * Mathf.Lerp(0.0014f, 0.0032f, own);
                sculpt.Cord(DemonHead.Wet, 9, 5, t =>
                {
                    float at = u * s.Wide + side * 9f * (t - 0.5f), up = Mathf.Lerp(top, high + 0.006f, t);
                    return DemonHead.Skin(s, at, up, true) + V(Mathf.Sin(at * Mathf.Deg2Rad), 0f, Mathf.Cos(at * Mathf.Deg2Rad)) * (-thick * 0.25f - (much == 0f ? 0.004f : 0f));
                }, (r, c) => thick * (0.35f + 0.9f * Mathf.Sin(r * Mathf.PI)), V(0f, 0.1f, 1f), (p, n, r, c) => Color.Lerp(Tendon, Skin, Mathf.Clamp01(1.4f * Flesh.Noise(p, 60f) + 0.6f * Mathf.Abs(r * 2f - 1f) - 0.3f)));
            }
    }

    // From the eyes over the forehead and the cheeks.
    static void Vessels(Sculpt sculpt, DemonSkull s, float much)
    {
        for (int i = 0; i < 22; i++)
        {
            float side = i % 2 == 0 ? 1f : -1f, way = side * Mathf.Lerp(-0.35f, 2.5f, Own(i, 1f)), length = Mathf.Lerp(0.035f, 0.075f, Own(i, 2f)), thick = much * Mathf.Lerp(0.0007f, 0.0019f, Own(i, 4f));
            (Vector3 eye, float size) = s.Eye(side, false);
            Vector3[] places = Enumerable.Range(0, 25).Select(k =>
            {
                float t = k / 24f, turned = way + 0.5f * Mathf.Sin(t * 5f + i) + 0.14f * Mathf.Sin(t * 19f + i * 2f), far = size * 1.42f + length * t;
                float turn = Mathf.Clamp(Mathf.Atan2(eye.x + Mathf.Sin(turned) * far, 0.1f) * Mathf.Rad2Deg, -100f, 100f), lowest = s.Upper(Mathf.Clamp(turn / s.Wide, -1f, 1f)) + 0.012f;
                Vector3 p = DemonHead.Skin(s, turn, Mathf.Max(lowest, eye.y + Mathf.Cos(turned) * far), true);
                return p + V(p.x, 0f, p.z).normalized * (thick * 0.3f - (much == 0f ? 0.004f : 0f));
            }).ToArray();
            sculpt.Cord(DemonHead.Wet, 13, 4, t => Flesh.On(places, t), (r, c) => thick * (1f - 0.75f * r) * (0.75f + 0.4f * Mathf.Sin(r * 31f + i)), V(0.1f, 0.2f, 1f), (p, n, r, c) => Color.Lerp(Vessel, Red, r));
        }
    }

    // Slime along the upper gums, half way down.
    static void Curtain(Sculpt sculpt, DemonSkull s, float much)
    {
        for (int i = 0; i < 16; i++)
        {
            float u = -0.78f + 1.56f * (i + 0.6f * Own(i, 5f)) / 16f, length = s.Open * Mathf.Lerp(0.02f, 0.12f, Own(i, 6f) * Own(i, 6f)), thick = much * s.Open * Mathf.Lerp(0.0011f, 0.0024f, Own(i, 7f)), bead = 0.45f + 0.2f * Own(i, 8f);
            Vector3 from = DemonHead.Lip(s, u, true, s.M(0.002f, 0.003f), 0.004f * much);
            int own = i;
            sculpt.Cord(DemonHead.Wet, 9, 5, t => from + V(0.004f * Mathf.Sin(t * 4f + own) * t, -length * t, 0.006f * t * t), (r, c) => thick * (0.9f * Mathf.Pow(1f - r, 3f) + 0.34f + 1.1f * Flesh.Bell(r - 0.9f, 0.08f) + 0.5f * Flesh.Bell(r - bead, 0.07f)) * (r > 0.98f ? 0.1f : 1f) + 1e-6f, Vector3.forward, (p, n, r, c) => own % 3 == 0 ? Red : Color.Lerp(Slime, Red, 0.4f * (1f - r)));
        }
    }
}
