using System.Linq;
using UnityEngine;

// What fits in one hand.
public static partial class LootModels
{
    // One eye, and a crack that runs into the other one. 18 x 40 x 12 cm.
    public static GameObject Doll()
    {
        var s = new Sculpt();
        Paint cloth = Paint.Of("#4d4a42", 0.05f).Worn(Pattern.Cloth, 0.6f, 5f), china = Paint.Of("#a59c86", 0.24f), hair = Paint.Of("#1d1512", 0.08f), lace = Paint.Of("#6d6654", 0.05f);
        foreach (float side in Sides)
        {
            Rod(s, china, 0.011f, 6, V(side * 0.022f, 0.014f, 0.006f), V(side * 0.022f, 0.08f, 0f));
            Egg(s, Black, V(side * 0.023f, 0.011f, 0.014f), V(0.012f, 0.011f, 0.021f), null, 5, 7);
        }
        // The skirt is torn at the hem.
        int skirt = s.Count;
        s.Lathe(cloth, V(0f, 0.045f, 0f), Vector3.up, 13, P(0.03f, 0.02f), P(0.074f, 0f), P(0.066f, 0.045f), P(0.048f, 0.11f), P(0.027f, 0.15f), P(0.034f, 0.185f), P(0.036f, 0.205f), P(0.012f, 0.225f));
        for (int i = skirt; i < s.Count; i++)
        {
            Vector3 p = s.Points[i];
            float around = Mathf.Atan2(p.x, p.z), low = Mathf.Clamp01((0.16f - p.y) / 0.11f);
            s.Points[i] = V(p.x * (1f + 0.1f * low * Mathf.Sin(around * 5f)), p.y + low * low * 0.012f * Mathf.Sin(around * 7f + 1f), p.z * (0.78f + 0.08f * low * Mathf.Sin(around * 5f)));
        }
        Rod(s, lace, Circle(V(0f, 0.198f, 0f), V(0.027f, 0f, 0f), V(0f, 0f, 0.021f), 12), _ => 0.0035f, 4);
        Rod(s, cloth, 0.013f, 6, V(-0.03f, 0.245f, 0f), V(-0.056f, 0.205f, 0.006f), V(-0.062f, 0.165f, 0.022f));
        Rod(s, china, 0.008f, 5, V(-0.062f, 0.165f, 0.022f), V(-0.064f, 0.138f, 0.03f));
        // This arm hangs from a thread.
        Rod(s, cloth, 0.013f, 6, V(0.032f, 0.243f, 0f), V(0.066f, 0.218f, -0.002f), V(0.074f, 0.172f, -0.004f));
        Rod(s, china, 0.008f, 5, V(0.078f, 0.155f, 0f), V(0.081f, 0.126f, 0.004f));
        Rod(s, Cord, 0.001f, 3, V(0.074f, 0.172f, -0.004f), V(0.078f, 0.155f, 0f));
        Quaternion tilt = Quaternion.Euler(0f, 6f, 13f);
        Vector3 head = V(-0.006f, 0.334f, 0.002f);
        Vector3 On(float x, float y, float lift = 0.0008f) => head + tilt * (V(x, y, 0.047f * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / 0.0021f - y * y / 0.0031f))) + V(0f, 0f, lift));
        Rod(s, china, 0.012f, 7, V(0f, 0.26f, 0f), V(-0.003f, 0.295f, 0f));
        Egg(s, china, head, V(0.0458f, 0.0557f, 0.047f), tilt, 8, 11);
        // Hair in strings, and thin on one side.
        Egg(s, hair, head + tilt * V(0f, 0.012f, -0.009f), V(0.0485f, 0.05f, 0.046f), tilt, 6, 10);
        foreach ((float x, float z, float down) in new[] { (-0.047f, 0.008f, 0.1f), (-0.045f, -0.014f, 0.125f), (0.047f, 0.004f, 0.06f), (0.044f, -0.02f, 0.115f), (0.02f, -0.045f, 0.12f), (-0.02f, -0.046f, 0.13f) })
            Rod(s, hair, new[] { head + tilt * V(x * 0.9f, 0.025f, z), head + tilt * V(x * 1.08f, -0.02f, z), head + tilt * V(x * 1.02f, -down, z * 1.1f + 0.004f) }, t => 0.0085f * (1.1f - t * 0.85f), 5);
        // The eye that is left looks up. The other one is only a hole.
        Vector3 out_ = tilt * Vector3.forward;
        Egg(s, Paint.Of("#b8ae93", 0.3f), On(-0.017f, 0.005f, -0.004f), V(0.0098f, 0.0088f, 0.0068f), tilt, 5, 7);
        Egg(s, Paint.Of("#20303a", 0.3f), On(-0.0165f, 0.0078f, 0.001f), V(0.0048f, 0.0048f, 0.0026f), tilt, 4, 7);
        Egg(s, Hollow, On(0.0175f, 0.004f, -0.0045f), V(0.0118f, 0.0108f, 0.0062f), tilt, 5, 7);
        Stroke(s, Hollow, On(0.018f, -0.004f), On(0.012f, -0.022f), out_, 0.0013f);
        Stroke(s, Hollow, On(0.012f, -0.022f), On(0.021f, -0.036f), out_, 0.0011f);
        Stroke(s, Hollow, On(0.014f, -0.018f), On(0.001f, -0.012f), out_, 0.0009f);
        Stroke(s, Hollow, On(0.021f, 0.013f), On(0.012f, 0.033f), out_, 0.0011f);
        Egg(s, china, On(-0.001f, -0.009f, -0.002f), V(0.0042f, 0.0058f, 0.006f), tilt, 4, 6);
        Stroke(s, Dried, On(-0.0085f, -0.0245f), On(0.0075f, -0.0235f), out_, 0.0028f);
        return Save(Good.Doll, s, 0.62f);
    }

    // The spout was bent by whoever held on to it. 28 x 24 x 16 cm.
    public static GameObject Teapot()
    {
        var s = new Sculpt();
        s.Lathe(Silver, Vector3.zero, Vector3.up, 18, P(0f, 0f), P(0.047f, 0f), P(0.044f, 0.012f), P(0.03f, 0.024f), P(0.056f, 0.045f), P(0.077f, 0.08f), P(0.078f, 0.115f), P(0.06f, 0.148f), P(0.046f, 0.158f), P(0.048f, 0.166f));
        // The lid does not fit any more.
        s.Lathe(Silver, V(0.004f, 0.163f, 0f), V(0.09f, 1f, 0.05f), 16, P(0.049f, 0f), P(0.046f, 0.008f), P(0.026f, 0.026f), P(0.008f, 0.034f), P(0.006f, 0.042f), P(0.013f, 0.052f), P(0.011f, 0.063f), P(0f, 0.069f));
        Rod(s, Silver, new[] { V(-0.062f, 0.075f, 0f), V(-0.092f, 0.088f, 0.002f), V(-0.103f, 0.118f, 0.012f), V(-0.104f, 0.146f, 0.026f), V(-0.12f, 0.172f, 0.03f), V(-0.133f, 0.178f, 0.024f) }, t => Mathf.Lerp(0.021f, 0.0085f, Mathf.Sqrt(t)), 8);
        Egg(s, Hollow, V(-0.137f, 0.18f, 0.0225f), V(0.003f, 0.0072f, 0.0072f), null, 4, 6);
        Rod(s, Black, new[] { V(0.058f, 0.142f, 0f), V(0.092f, 0.158f, 0f), V(0.124f, 0.146f, 0f), V(0.131f, 0.112f, 0f), V(0.112f, 0.076f, 0f), V(0.073f, 0.072f, 0f) }, _ => 0.0085f, 6);
        foreach (float y in new[] { 0.06f, 0.133f }) Rod(s, Silver, Circle(V(0f, y, 0f), V(y > 0.1f ? 0.07f : 0.067f, 0f, 0f), V(0f, 0f, y > 0.1f ? 0.07f : 0.067f), 16), _ => 0.003f, 4);
        for (int i = 0; i < s.Count; i++)
        {
            Vector3 p = s.Points[i], dent = p - V(-0.03f, 0.105f, 0.07f);
            s.Points[i] = p - V(-0.3f, 0f, 1f) * (0.013f * Mathf.Exp(-dent.sqrMagnitude / 0.0009f));
        }
        Flake(s, 0, "#0c0b0a", 0.56f, 17f);
        return Save(Good.Teapot, s, 0.65f);
    }

    // It has been dead for longer than the moths have been at it. 25 x 35 x 20 cm.
    public static GameObject Crow()
    {
        var s = new Sculpt();
        Paint feather = Paint.Of("#1a1a1d", 0.16f), skin = Paint.Of("#5a4a3a", 0.1f), beak = Paint.Of("#242019", 0.25f), leg = Paint.Of("#2b2620", 0.12f);
        s.Lathe(Wood, Vector3.zero, Vector3.up, 16, P(0f, 0f), P(0.082f, 0f), P(0.084f, 0.012f), P(0.074f, 0.019f), P(0.072f, 0.027f), P(0f, 0.029f));
        Block(s, Brass, V(0f, 0.0115f, 0.083f), V(0.022f, 0.006f, 0.002f));
        Rod(s, Wood, new[] { V(-0.07f, 0.05f, 0.004f), V(-0.02f, 0.062f, 0f), V(0.03f, 0.058f, 0.006f), V(0.066f, 0.078f, 0f) }, t => 0.012f - 0.004f * t, 6);
        Rod(s, Wood, 0.01f, 6, V(0f, 0.026f, 0f), V(0.004f, 0.06f, 0.002f));
        Quaternion lean = Quaternion.Euler(-38f, 0f, 0f);
        Vector3 body = V(0f, 0.182f, -0.012f);
        foreach (float side in Sides)
        {
            Rod(s, leg, 0.004f, 5, V(side * 0.026f, 0.148f, 0f), V(side * 0.027f, 0.105f, 0.012f), V(side * 0.027f, 0.072f, 0.003f));
            for (int i = -1; i < 2; i++) Rod(s, leg, 0.0028f, 4, V(side * 0.027f, 0.073f, 0.003f), V(side * 0.027f + i * 0.01f, 0.072f, 0.018f), V(side * 0.027f + i * 0.012f, 0.056f, 0.025f));
            // One wing hangs.
            Quaternion wing = lean * Quaternion.Euler(0f, 0f, side * (side < 0f ? 30f : 11f));
            Vector3 joint = body + V(side * 0.052f, 0.03f, 0.01f);
            for (int i = 0; i < 4; i++) Egg(s, feather.Times(1.2f - i * 0.12f), joint + wing * V(side * (0.007f - i * 0.002f), -0.025f - i * 0.018f, -0.012f - i * 0.009f), V(0.0085f, 0.052f - i * 0.002f, 0.026f - i * 0.003f), wing, 4, 4);
        }
        Egg(s, feather, body, V(0.054f, 0.092f, 0.054f), lean, 7, 10);
        for (int i = -1; i < 2; i++) Egg(s, feather.Times(0.8f), body + V(i * 0.017f, -0.085f, -0.069f), V(0.013f, 0.058f, 0.006f), Quaternion.Euler(40f, 0f, i * 8f), 5, 6);
        Vector3 head = V(0.006f, 0.302f, 0.034f);
        Rod(s, feather, new[] { body + V(0f, 0.05f, 0.028f), body + V(0.002f, 0.088f, 0.04f), head }, t => 0.042f - 0.01f * t, 9);
        Quaternion look = Quaternion.Euler(6f, 24f, -14f);
        Egg(s, feather, head, V(0.031f, 0.031f, 0.037f), look, 6, 8);
        Rod(s, beak, new[] { head + look * V(0f, 0.002f, 0.026f), head + look * V(0f, 0.001f, 0.05f), head + look * V(0f, -0.011f, 0.078f) }, t => 0.0125f * (1.08f - t), 6);
        Rod(s, beak, new[] { head + look * V(0f, -0.012f, 0.024f), head + look * V(0f, -0.018f, 0.044f), head + look * V(0f, -0.026f, 0.06f) }, t => 0.008f * (1.1f - t), 5);
        // One eye of glass, and where the other one was is stitched shut.
        Egg(s, Paint.Of("#7d6a2c", 0.35f), head + look * V(0.0265f, 0.009f, 0.013f), V(0.005f, 0.0072f, 0.0072f), look, 5, 7);
        Egg(s, Hollow, head + look * V(0.0305f, 0.009f, 0.014f), V(0.0022f, 0.0036f, 0.0036f), look, 4, 6);
        for (int i = 0; i < 3; i++) Rod(s, Cord, 0.0009f, 3, head + look * V(-0.0285f, 0.002f, 0.007f + i * 0.005f), head + look * V(-0.0282f, 0.015f, 0.009f + i * 0.005f));
        // Bald spots, with straw coming out.
        Egg(s, skin, body + V(0.012f, 0.0f, 0.047f), V(0.024f, 0.027f, 0.008f), lean, 6, 8);
        Egg(s, skin, head + look * V(-0.01f, 0.025f, -0.004f), V(0.014f, 0.0085f, 0.014f), look, 5, 7);
        for (int i = 0; i < 5; i++) Stroke(s, Cord, body + V(0.004f + i * 0.005f, -0.006f, 0.054f), body + V(-0.006f + i * 0.009f, -0.03f - i % 2 * 0.012f, 0.068f), Vector3.forward, 0.0011f);
        return Save(Good.Crow, s, 0.45f);
    }

    // The lid never shuts all the way. 20 x 12 x 14 cm.
    public static GameObject MusicBox()
    {
        var s = new Sculpt();
        foreach (float x in Sides) foreach (float z in Sides) Block(s, Brass, V(x * 0.078f, 0.004f, z * 0.057f), V(0.009f, 0.004f, 0.009f));
        // Four walls and a bottom, so that there is something in it.
        Block(s, Wood, V(0f, 0.012f, 0f), V(0.088f, 0.005f, 0.066f));
        foreach (float z in Sides) Block(s, Wood, V(0f, 0.046f, z * 0.0625f), V(0.088f, 0.034f, 0.0045f));
        foreach (float x in Sides) Block(s, Wood, V(x * 0.0835f, 0.046f, 0f), V(0.0045f, 0.034f, 0.058f));
        Block(s, Hollow, V(0f, 0.052f, 0f), V(0.079f, 0.001f, 0.058f));
        s.Lathe(Brass, V(-0.05f, 0.064f, 0.012f), Vector3.right, 10, P(0f, 0f), P(0.015f, 0f), P(0.015f, 0.1f), P(0f, 0.1f));
        for (int i = 0; i < 14; i++)
        {
            Quaternion turn = Quaternion.Euler(20f + i * 53f % 150f, 0f, 0f);
            Block(s, Brass, V(-0.044f + i * 0.0068f, 0.064f, 0.012f) + turn * V(0f, 0.016f, 0f), V(0.0009f, 0.0024f, 0.0009f), turn);
        }
        for (int i = 0; i < 9; i++) if (i != 5) Block(s, Silver, V(-0.044f + i * 0.0111f, 0.068f, 0.041f), V(0.0036f, 0.0008f, 0.014f));
        Quaternion open = Quaternion.Euler(-13f, 0f, 0f);
        Vector3 hinge = V(0f, 0.081f, -0.067f);
        Block(s, Wood, hinge + open * V(0f, 0.004f, 0.067f), V(0.092f, 0.0045f, 0.07f), open);
        Block(s, Wood, hinge + open * V(0f, 0.0105f, 0.067f), V(0.076f, 0.0025f, 0.054f), open);
        // A rose of brass, half of it gone.
        for (int i = 0; i < 5; i++) if (i != 2) Egg(s, Brass, hinge + open * (V(0f, 0.0125f, 0.067f) + Quaternion.Euler(0f, i * 72f, 0f) * V(0f, 0f, 0.016f)), V(0.009f, 0.0024f, 0.014f), open * Quaternion.Euler(0f, i * 72f, 0f), 4, 6);
        Egg(s, Brass, hinge + open * V(0f, 0.0135f, 0.067f), V(0.007f, 0.003f, 0.007f), open, 4, 7);
        Rod(s, Iron, 0.0026f, 5, V(0.086f, 0.044f, 0.01f), V(0.097f, 0.044f, 0.01f), V(0.098f, 0.022f, 0.014f));
        Egg(s, Black, V(0.0985f, 0.02f, 0.015f), V(0.006f, 0.0075f, 0.006f), null, 5, 6);
        Block(s, Brass, V(0f, 0.062f, 0.0675f), V(0.011f, 0.014f, 0.0012f));
        Stroke(s, Hollow, V(0f, 0.068f, 0.0689f), V(0f, 0.054f, 0.0689f), Vector3.forward, 0.0025f);
        // Something wanted to get in.
        for (int i = 0; i < 4; i++) Stroke(s, Paint.Of("#6b4a30", 0.05f), V(0.026f + i * 0.0085f, 0.074f, 0.0675f), V(0.021f + i * 0.0095f, 0.028f + i % 2 * 0.012f, 0.0675f), Vector3.forward, 0.0013f);
        return Save(Good.MusicBox, s, 0.5f);
    }

    // Somebody scratched the name away. 55 x 38 x 18 cm; the hand goes through it at Embrace.HandleHigh.
    public static GameObject Suitcase()
    {
        var s = new Sculpt();
        Paint strap = Paint.Of("#1f1510", 0.18f);
        const float Top = 0.33f;
        s.Box(Leather, V(0f, Top / 2f, 0f), V(0.268f, Top / 2f, 0.084f), 0.022f, null, 1);
        // Where it opens, and a corner of a shirt that was in a hurry.
        Block(s, Hollow, V(0f, Top / 2f, 0.012f), V(0.2695f, Top / 2f + 0.0012f, 0.0022f));
        s.Prism(Paint.Of("#6d6553", 0.05f).Worn(Pattern.Cloth, 0.6f, 5f), V(0.1f, Top - 0.004f, 0.012f), P(0.034f, 0.003f), V(0.118f, Top + 0.02f, 0.03f), P(0.012f, 0.002f));
        foreach (float x in Sides)
        {
            Block(s, strap, V(x * 0.15f, Top / 2f, 0f), V(0.017f, Top / 2f + 0.003f, 0.0872f));
            Block(s, Brass, V(x * 0.15f, 0.24f, 0.0885f), V(0.022f, 0.016f, 0.0025f));
            Block(s, strap, V(x * 0.15f, 0.24f, 0.0905f), V(0.0135f, 0.0095f, 0.0015f));
            foreach (float y in Sides) foreach (float z in Sides) Egg(s, Iron, V(x * 0.254f, Top / 2f + y * (Top / 2f - 0.02f), z * 0.07f), V(0.019f, 0.02f, 0.019f), null, 5, 8);
            Block(s, Brass, V(x * 0.063f, Top + 0.002f, 0f), V(0.01f, 0.005f, 0.009f));
        }
        const float Grip = Embrace.HandleHigh;
        Rod(s, strap, 0.0105f, 7, V(-0.063f, Top + 0.002f, 0f), V(-0.057f, Grip - 0.006f, 0f), V(-0.03f, Grip, 0f), V(0.03f, Grip, 0f), V(0.057f, Grip - 0.006f, 0f), V(0.063f, Top + 0.002f, 0f));
        Quaternion hangs = Quaternion.Euler(0f, 0f, -11f);
        Vector3 card = V(0.018f, 0.265f, 0.0862f);
        Rod(s, Cord, 0.0013f, 3, V(0.056f, Grip - 0.02f, 0.006f), V(0.046f, 0.325f, 0.0865f), card + hangs * V(0f, 0.03f, 0f));
        Block(s, Paint.Of("#8b7f60", 0.08f), card, V(0.046f, 0.029f, 0.0012f), hangs);
        for (int i = 0; i < 9; i++) Stroke(s, Hollow, card + hangs * V(-0.036f + i * 0.0075f, 0.016f - i % 3 * 0.006f, 0.0016f), card + hangs * V(-0.024f + i * 0.0065f, -0.018f + i % 2 * 0.01f, 0.0016f), Vector3.forward, 0.0013f);
        // Four nails, all the way down.
        for (int i = 0; i < 4; i++) Stroke(s, Paint.Of("#7c5a3c", 0.05f), V(-0.09f + i * 0.021f, 0.19f - i % 2 * 0.02f, 0.0848f), V(-0.112f + i * 0.023f, 0.05f + i * 0.008f, 0.0848f), Vector3.forward, 0.0028f);
        return Save(Good.Suitcase, s, 0.6f);
    }

    // Three arms, and one of them has let go. 30 x 45 x 12 cm.
    public static GameObject Candlestick()
    {
        var s = new Sculpt();
        s.Lathe(Silver, Vector3.zero, Vector3.up, 16, P(0f, 0f), P(0.06f, 0f), P(0.058f, 0.011f), P(0.034f, 0.021f), P(0.014f, 0.036f), P(0.011f, 0.07f), P(0.019f, 0.088f), P(0.01f, 0.106f), P(0.009f, 0.2f), P(0.018f, 0.216f), P(0.01f, 0.234f), P(0.008f, 0.3f));
        void Cup(Vector3 at, float candle, Vector3 up)
        {
            s.Lathe(Silver, at, up, 8, P(0f, 0f), P(0.009f, 0.002f), P(0.03f, 0.011f), P(0.031f, 0.015f), P(0.014f, 0.015f), P(0.0165f, 0.036f), P(0.011f, 0.036f));
            Vector3 way = up.normalized, foot = at + way * 0.03f;
            s.Lathe(Wax, foot, up, 7, P(0.0112f, 0f), P(0.0105f, candle), P(0.004f, candle - 0.003f), P(0f, candle - 0.004f));
            Rod(s, Hollow, 0.0011f, 3, foot + way * (candle - 0.005f), foot + way * (candle + 0.006f) + V(0.003f, 0f, 0f));
            // Old wax over the edge, always to the same side.
            foreach ((float turn, float down) in new[] { (15f, 0.045f), (80f, 0.028f), (190f, 0.06f) })
            {
                Vector3 side = Quaternion.Euler(0f, turn, 0f) * Vector3.forward;
                Rod(s, Wax, new[] { foot + side * 0.0098f + way * (candle * 0.9f), foot + side * 0.0165f + way * 0.004f, at + side * 0.0325f + V(0f, 0.012f, 0f), at + side * 0.0325f + V(0f, 0.012f - down, 0f) }, t => 0.0032f + 0.0016f * t, 4);
            }
        }
        Cup(V(0f, 0.3f, 0f), 0.108f, Vector3.up);
        Rod(s, Silver, new[] { V(0f, 0.225f, 0f), V(-0.045f, 0.196f, 0f), V(-0.09f, 0.202f, 0f), V(-0.115f, 0.235f, 0f), V(-0.116f, 0.268f, 0f) }, t => 0.0075f - 0.0015f * t, 6);
        Cup(V(-0.116f, 0.264f, 0f), 0.062f, Vector3.up);
        Rod(s, Silver, new[] { V(0f, 0.225f, 0f), V(0.045f, 0.19f, 0.006f), V(0.086f, 0.18f, 0.014f), V(0.108f, 0.198f, 0.02f), V(0.114f, 0.22f, 0.022f) }, t => 0.0075f - 0.0015f * t, 6);
        Cup(V(0.113f, 0.216f, 0.022f), 0.035f, V(0.2f, 1f, 0.12f));
        Flake(s, 0, "#0d0c0a", 0.3f, 24f);
        return Save(Good.Candlestick, s, 0.5f);
    }

    // The visor stands half open, and it is dark in there. 28 x 32 x 32 cm.
    public static GameObject Helmet()
    {
        var s = new Sculpt();
        Vector3 middle = V(0f, 0.178f, -0.022f), half = V(0.108f, 0.138f, 0.132f);
        Egg(s, Hollow, middle + V(0f, -0.004f, 0.004f), half * 0.95f, null, 6, 10);
        s.Lathe(Hollow, V(0f, 0.04f, -0.016f), Vector3.up, 10, P(0.09f, 0f), P(0.095f, 0.1f));
        // The bowl, open in front.
        (Vector3, Vector3) Bowl(float up, float around)
        {
            Vector3 n = V(Mathf.Cos(up) * Mathf.Sin(around), Mathf.Sin(up), -Mathf.Cos(up) * Mathf.Cos(around));
            return (middle + Vector3.Scale(n, half), V(n.x / half.x, n.y / half.y, n.z / half.z).normalized);
        }
        s.Sheet(Iron, (r, c) => Bowl(Mathf.Lerp(-0.85f, Mathf.PI / 2f, r), Mathf.Lerp(-1f, 1f, c) * Mathf.Lerp(2.05f, Mathf.PI, Mathf.Clamp01((r - 0.42f) / 0.2f))), 11, 19);
        Rod(s, Iron, Enumerable.Range(0, 10).Select(i => middle + V(0f, Mathf.Sin(Mathf.Lerp(0.5f, 2.9f, i / 9f)) * half.y * 1.02f, Mathf.Cos(Mathf.Lerp(0.5f, 2.9f, i / 9f)) * half.z * 1.02f)).ToArray(), t => 0.0055f + 0.0055f * Mathf.Sin(t * Mathf.PI), 5);
        // The chin, and the collar that spreads over the shoulders.
        s.Sheet(Iron, (r, c) =>
        {
            float around = Mathf.Lerp(-1.28f, 1.28f, c);
            Vector3 n = V(Mathf.Sin(around), 0f, Mathf.Cos(around));
            return (V(n.x * Mathf.Lerp(0.092f, 0.112f, r), Mathf.Lerp(0.045f, 0.145f, r), -0.022f + n.z * Mathf.Lerp(0.108f, 0.15f, Mathf.Sin(r * 2.2f))), (n + V(0f, -0.25f, 0f)).normalized);
        }, 4, 13);
        for (int k = 0; k < 2; k++) s.Lathe(Iron, V(0f, k * 0.026f, -0.012f), Vector3.up, 18, P(0.128f - k * 0.018f, 0f), P(0.13f - k * 0.018f, 0.004f), P(0.1f - k * 0.008f, 0.036f), P(0.09f, 0.042f));
        // The visor: a snout with slits, turned up on two bolts.
        Quaternion open = Quaternion.Euler(-27f, 0f, 0f);
        Vector3 bolt = middle + V(0f, 0.012f, 0.004f);
        (Vector3 point, Vector3 normal) Visor(float around, float r)
        {
            float snout = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(around)), 3f) * Mathf.Sin(Mathf.Clamp01(r * 1.15f) * Mathf.PI);
            Vector3 n = V(Mathf.Sin(around), Mathf.Lerp(-0.35f, 0.45f, r), Mathf.Cos(around)).normalized;
            return (bolt + open * V(Mathf.Sin(around) * 0.114f, Mathf.Lerp(-0.082f, 0.05f, r), Mathf.Cos(around) * (0.128f + 0.034f * snout)), open * n);
        }
        s.Sheet(Iron, (r, c) => Visor(Mathf.Lerp(-1.62f, 1.62f, c), r), 6, 15);
        Flake(s, 0, "#351b10", 0.55f, 19f);
        // Slits for the eyes and holes for the breath, after the rust so that they stay black.
        void Hole(float fromAround, float fromR, float toAround, float toR, float wide)
        {
            (Vector3 from, Vector3 out_) = Visor(fromAround, fromR);
            Stroke(s, Hollow, from + out_ * 0.003f, Visor(toAround, toR).point + out_ * 0.003f, out_, wide);
        }
        foreach (float side in Sides)
        {
            for (int i = 0; i < 3; i++) Hole(side * (0.12f + i * 0.24f), 0.79f, side * (0.35f + i * 0.24f), 0.79f, 0.0055f);
            for (int i = 0; i < 6; i++) Hole(side * (0.2f + i % 3 * 0.16f), 0.43f - i / 3 * 0.14f, side * (0.2f + i % 3 * 0.16f), 0.36f - i / 3 * 0.14f, 0.0035f);
            s.Lathe(Iron, bolt + V(side * 0.112f, 0f, 0f), V(side, 0f, 0f), 8, P(0.016f, 0f), P(0.014f, 0.006f), P(0f, 0.009f));
        }
        return Save(Good.Helmet, s, 0.45f);
    }

    // Green where the water stood, brown where it was not water. 40 x 14 x 40 cm.
    public static GameObject Basin()
    {
        var s = new Sculpt();
        Paint copper = Paint.Of("#5c3421", 0.22f, 0.3f);
        s.Lathe(copper, Vector3.zero, Vector3.up, 24, P(0f, 0.002f), P(0.088f, 0f), P(0.094f, 0.008f), P(0.13f, 0.045f), P(0.168f, 0.105f), P(0.176f, 0.123f), P(0.19f, 0.128f), P(0.19f, 0.134f), P(0.17f, 0.131f), P(0.158f, 0.105f), P(0.12f, 0.045f), P(0.085f, 0.014f), P(0f, 0.012f));
        // The bottom of the inside: a crust in the shape of a puddle.
        s.Sheet(Dried, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, far = r * (0.07f + 0.014f * Mathf.Sin(a * 3f) + 0.008f * Mathf.Sin(a * 5f + 1f));
            return (V(Mathf.Cos(a) * far + 0.012f, 0.0165f - 0.001f * r, Mathf.Sin(a) * far), Vector3.up);
        }, 3, 17);
        foreach (float side in Sides)
        {
            Block(s, copper, V(side * 0.172f, 0.099f, 0f), V(0.006f, 0.011f, 0.024f), Quaternion.Euler(0f, 0f, -side * 28f));
            Rod(s, Iron, Circle(V(side * 0.183f, 0.083f, 0f), V(0f, 0f, 0.03f), V(side * 0.012f, -0.026f, 0f), 12), _ => 0.0036f, 5);
        }
        for (int i = 0; i < s.Count; i++)
        {
            Vector3 p = s.Points[i];
            float around = Mathf.Atan2(p.x, p.z), high = Mathf.Clamp01(p.y / 0.13f);
            s.Points[i] = V(p.x, p.y + high * 0.0035f * Mathf.Sin(around * 3f + 0.6f), p.z * (1f - 0.02f * high * Mathf.Sin(around * 2f)));
        }
        Flake(s, 0, "#2f4a3c", 0.6f, 15f);
        return Save(Good.Basin, s, 0.5f);
    }

    // It turned towards you when you were not looking. 16 x 26 x 16 cm.
    public static GameObject EyeJar()
    {
        var s = new Sculpt();
        Paint fluid = Paint.Of("#5d5423", 0.42f), glass = Paint.Of("#2f3225", 0.45f);
        s.Lathe(glass, Vector3.zero, Vector3.up, 20, P(0f, 0f), P(0.07f, 0f), P(0.077f, 0.01f), P(0.077f, 0.022f));
        s.Lathe(fluid, Vector3.zero, Vector3.up, 20, P(0.077f, 0.022f), P(0.077f, 0.165f));
        // Above the fluid it is empty and fogged.
        s.Lathe(Paint.Of("#3a3c30", 0.4f), Vector3.zero, Vector3.up, 20, P(0.077f, 0.165f), P(0.074f, 0.184f), P(0.058f, 0.2f), P(0.054f, 0.21f));
        s.Lathe(glass, Vector3.zero, Vector3.up, 16, P(0.054f, 0.21f), P(0.061f, 0.213f), P(0.061f, 0.222f), P(0.054f, 0.225f));
        // The eye lies against the glass, with what it hung on behind it.
        Vector3 eye = V(0.008f, 0.094f, 0.05f), look = V(0.02f, 0.05f, 1f).normalized;
        Quaternion turn = Quaternion.LookRotation(look);
        Egg(s, Paint.Of("#a8a079", 0.42f), eye, V(0.0345f, 0.0345f, 0.0335f), turn, 8, 11);
        Vector3 On(float x, float y, float far) => eye + turn * (V(x, y, Mathf.Sqrt(Mathf.Max(0f, 1f - (x * x + y * y) / 0.00119f)) * 0.0335f) + V(0f, 0f, far));
        Egg(s, Paint.Of("#3f4a30", 0.42f), On(0f, 0f, -0.0045f), V(0.0152f, 0.0152f, 0.0062f), turn, 6, 12);
        Egg(s, Hollow, On(0f, 0f, 0.0006f), V(0.0068f, 0.0076f, 0.0018f), turn, 4, 9);
        foreach ((float a, float far) in new[] { (20f, 0.03f), (75f, 0.028f), (130f, 0.031f), (200f, 0.027f), (255f, 0.03f), (310f, 0.029f) })
        {
            Vector3 way = V(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0f), bend = V(-way.y, way.x, 0f) * 0.004f;
            Stroke(s, Paint.Of("#6b1a14", 0.3f), On(way.x * far, way.y * far, 0.0006f), On(way.x * 0.0225f + bend.x, way.y * 0.0225f + bend.y, 0.0008f), look, 0.0011f);
            Stroke(s, Paint.Of("#6b1a14", 0.3f), On(way.x * 0.0225f + bend.x, way.y * 0.0225f + bend.y, 0.0008f), On(way.x * 0.0165f, way.y * 0.0165f, 0.0008f), look, 0.0007f);
        }
        Rod(s, Paint.Of("#6e4a37", 0.35f), new[] { V(-0.022f, 0.079f, 0.068f), V(-0.041f, 0.063f, 0.0635f), V(-0.047f, 0.044f, 0.0595f), V(-0.036f, 0.032f, 0.067f) }, t => 0.0068f - 0.004f * t, 6);
        // Wood on it, and wax that ran all the way down.
        s.Lathe(Wood, V(0f, 0.222f, 0f), Vector3.up, 16, P(0.056f, 0f), P(0.059f, 0.012f), P(0.05f, 0.02f), P(0f, 0.022f));
        s.Lathe(Dried, V(0f, 0.217f, 0f), Vector3.up, 16, P(0.063f, 0f), P(0.064f, 0.012f), P(0.056f, 0.0245f), P(0.03f, 0.031f), P(0f, 0.032f));
        foreach ((float a, float down) in new[] { (12f, 0.05f), (55f, 0.022f), (110f, 0.07f), (170f, 0.03f), (215f, 0.055f), (262f, 0.02f), (318f, 0.085f) })
        {
            Vector3 way = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
            Rod(s, Dried, new[] { way * 0.06f + V(0f, 0.226f, 0f), way * 0.064f + V(0f, 0.212f, 0f), way * Mathf.Min(0.079f, 0.062f + down * 0.4f) + V(0f, 0.212f - down * 0.5f, 0f), way * Mathf.Min(0.079f, 0.062f + down * 0.6f) + V(0f, 0.212f - down, 0f) }, t => 0.0052f + 0.0018f * t, 4);
        }
        return Save(Good.EyeJar, s, 0.35f);
    }

    // Somebody could not stand being looked at. 30 x 40 x 5 cm.
    public static GameObject GoldFrame()
    {
        var s = new Sculpt();
        const float Wide = 0.15f, High = 0.4f, Bar = 0.021f;
        Block(s, Wood, V(0f, High / 2f, -0.012f), V(Wide - 0.012f, High / 2f - 0.012f, 0.004f));
        foreach (float side in Sides)
        {
            s.Prism(Gold, V(side * (Wide - Bar), 0f, 0f), P(Bar, 0.016f), V(side * (Wide - Bar), High, 0f), P(Bar, 0.016f));
            s.Prism(Gold, V(side * (Wide - Bar * 0.7f), 0.01f, 0.018f), P(Bar * 0.45f, 0.005f), V(side * (Wide - Bar * 0.7f), High - 0.01f, 0.018f), P(Bar * 0.45f, 0.005f));
            float y = High / 2f + side * (High / 2f - Bar);
            Block(s, Gold, V(0f, y, 0f), V(Wide - Bar * 2f, Bar, 0.016f));
            Block(s, Gold, V(0f, y + side * Bar * 0.3f, 0.018f), V(Wide - Bar * 1.4f, Bar * 0.45f, 0.005f));
            // Leaves on the corners. One is broken off.
            foreach (float up in Sides)
            {
                if (side > 0f && up > 0f) continue;
                Vector3 corner = V(side * (Wide - 0.024f), High / 2f + up * (High / 2f - 0.024f), 0.018f);
                for (int i = 0; i < 3; i++) Egg(s, Gold, corner - Quaternion.Euler(0f, 0f, (i - 1) * 38f) * V(side * 0.014f, up * 0.014f, 0f), V(0.0085f, 0.022f, 0.0065f), Quaternion.Euler(0f, 0f, side * up * -45f + (i - 1) * 38f), 5, 7);
            }
        }
        // The one who was painted: dark on dark, only the face is still there.
        const float Z = 0.0045f;
        Vector3 Flat(float x, float y, float z) => V(x, High / 2f + y, Z + z);
        void Shape(Paint paint, float x, float y, float wide, float high, float z, float turn = 0f, int sides = 14)
        {
            Quaternion way = Quaternion.Euler(0f, 0f, turn);
            int middle = s.Add(Flat(x, y, z), Vector3.forward, paint), first = s.Count;
            for (int i = 0; i < sides; i++) s.Add(Flat(x, y, z) + way * V(Mathf.Cos(i * 2f * Mathf.PI / sides) * wide, Mathf.Sin(i * 2f * Mathf.PI / sides) * high, 0f), Vector3.forward, paint);
            for (int i = 0; i < sides; i++) s.Triangle(middle, first + i, first + (i + 1) % sides);
        }
        Block(s, Paint.Of("#1b160f", 0.15f), V(0f, High / 2f, 0f), V(Wide - Bar * 1.9f, High / 2f - Bar * 1.9f, 0.0035f));
        Shape(Paint.Of("#120d0b", 0.12f), 0f, -0.125f, 0.082f, 0.075f, 0.0004f);
        Shape(Paint.Of("#5e5543", 0.1f), 0f, -0.072f, 0.027f, 0.021f, 0.0008f);
        Shape(Paint.Of("#0f0a08", 0.1f), 0f, 0.03f, 0.056f, 0.07f, 0.0008f);
        Shape(Paint.Of("#756a50", 0.12f), 0f, -0.046f, 0.016f, 0.03f, 0.0011f);
        Shape(Paint.Of("#857859", 0.12f), 0f, 0.014f, 0.04f, 0.057f, 0.0015f);
        Shape(Paint.Of("#5a4f3a", 0.12f), 0.017f, 0.006f, 0.021f, 0.046f, 0.0018f, 8f, 10);
        Shape(Paint.Of("#4d402e", 0.1f), 0.002f, 0.004f, 0.0045f, 0.016f, 0.0021f, 0f, 8);
        Shape(Paint.Of("#40130f", 0.1f), 0f, -0.022f, 0.0135f, 0.0036f, 0.0021f, 0f, 8);
        Shape(Paint.Of("#2a2117", 0.1f), -0.0155f, 0.024f, 0.0105f, 0.006f, 0.0021f, 0f, 8);
        Shape(Paint.Of("#2a2117", 0.1f), 0.0165f, 0.024f, 0.0105f, 0.006f, 0.0021f, 0f, 8);
        // Down to the bare canvas, again and again.
        Paint bare = Paint.Of("#b3a888", 0.05f);
        for (int i = 0; i < 9; i++)
        {
            float x = -0.034f + i * 0.0025f, y = 0.034f - i * 11 % 7 * 0.0028f;
            Stroke(s, bare, Flat(x, y, 0.0025f), Flat(x + 0.031f, y - 0.021f + i * 5 % 4 * 0.008f, 0.0025f), Vector3.forward, 0.0011f);
            Stroke(s, bare, Flat(0.044f - i * 0.0025f, y + 0.003f, 0.0027f), Flat(0.007f + i * 0.0014f, y - 0.017f + i * 3 % 4 * 0.007f, 0.0027f), Vector3.forward, 0.0011f);
        }
        Stroke(s, Hollow, Flat(0.03f, 0.018f, 0.003f), Flat(0.062f, -0.092f, 0.003f), Vector3.forward, 0.002f);
        // The prop behind it, so that it stands.
        s.Beam(Wood, V(0f, 0.25f, -0.016f), V(0f, 0.004f, -0.024f), 0.012f, 0.002f);
        Flake(s, 0, "#33251a", 0.3f, 31f);
        return Save(Good.GoldFrame, s, 0.42f);
    }
}
