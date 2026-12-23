using System.Collections.Generic;
using UnityEngine;

// What stands along the road up.
public static class Roadside
{
    static readonly Paint Iron = Paint.Of("#1c1b20", 0.4f, 0.5f), Wood = Paint.Of("#6b4a2c", 0.1f), Light = Paint.Of("#ff8a24", 0.4f, 0f, 5f), White = Paint.Of("#efe6d0", 0.15f), Star = Paint.Of("#f2b632", 0.4f, 0f, 0.4f);

    // Letters of three by five blocks.
    static readonly Dictionary<char, string> Letters = new Dictionary<char, string>
    {
        ['A'] = "010101111101101", ['C'] = "011100100100011", ['E'] = "111100110100111", ['L'] = "100100100100111", ['O'] = "010101101101010", ['S'] = "011100010001110", ['T'] = "111010010010010", ['Y'] = "101101010010010", ['Z'] = "111001010100111", [' '] = "000000000000000",
    };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float z) => new Vector2(x, z);

    public static GameObject Lantern()
    {
        var model = new Model("Lantern");
        var s = new Sculpt();
        s.Prism(Iron, V(0f, -0.4f, 0f), H(0.14f, 0.14f), V(0f, 0.35f, 0f), H(0.09f, 0.09f));
        s.Tube(Iron, new[] { V(0f, 0.3f, 0f), V(0.03f, 1.6f, 0f), V(-0.02f, 2.8f, 0f), V(0.12f, 3.25f, 0f), V(0.45f, 3.35f, 0f), V(0.66f, 3.15f, 0f) }, t => Mathf.Lerp(0.055f, 0.028f, t), 6);
        Vector3 lamp = V(0.66f, 2.6f, 0f);
        s.Prism(Light, lamp, H(0.09f, 0.09f), lamp + Vector3.up * 0.34f, H(0.14f, 0.14f));
        s.Prism(Iron, lamp + Vector3.up * 0.34f, H(0.2f, 0.2f), lamp + Vector3.up * 0.56f, H(0.02f, 0.02f));
        s.Prism(Iron, lamp - Vector3.up * 0.05f, H(0.11f, 0.11f), lamp, H(0.11f, 0.11f));
        foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -1f, 1f }) s.Beam(Iron, lamp + V(x * 0.095f, 0f, z * 0.095f), lamp + V(x * 0.145f, 0.34f, z * 0.145f), 0.012f, 0.012f);
        model.Part("Lantern", null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject Sign()
    {
        var model = new Model("Sign");
        var s = new Sculpt();
        foreach (float side in new[] { -1f, 1f }) s.Prism(Wood.Times(0.7f), V(side * 1.35f, -0.5f, 0.08f), H(0.08f, 0.08f), V(side * 1.3f, 2.5f + side * 0.12f, 0.08f), H(0.07f, 0.07f));
        for (int i = 0; i < 4; i++) s.Prism(Wood.Times(i % 2 == 0 ? 1f : 0.85f), V(0.02f * i, 0.95f + i * 0.33f, 0f), H(1.55f - 0.04f * (i % 3), 0.035f), V(0f, 1.26f + i * 0.33f, 0f), H(1.55f - 0.04f * (i % 3), 0.035f));
        // Reads from the side the van comes from.
        const string text = "COZY CASTLE";
        const float dot = 0.058f;
        for (int i = 0; i < text.Length; i++)
            for (int k = 0; k < 15; k++)
            {
                if (Letters[text[i]][k] == '0') continue;
                Vector3 at = V((i - (text.Length - 1) / 2f) * dot * 4.2f + (k % 3 - 1) * dot, 1.98f - k / 3 * dot + 0.02f * Mathf.Sin(i * 2f), -0.05f);
                s.Prism(White, at - Vector3.up * dot / 2f, H(dot * 0.52f, 0.012f), at + Vector3.up * dot / 2f, H(dot * 0.52f, 0.012f));
            }
        var stars = new Sculpt();
        // Five stars, given by the host. The last one is coming loose.
        for (int i = 0; i < 5; i++)
        {
            Vector3 middle = V(-0.72f + i * 0.36f, i == 4 ? 1.2f : 1.3f, -0.06f);
            float turn = i == 4 ? 0.5f : 0f;
            int first = stars.Add(middle, Vector3.back, Star);
            for (int k = 0; k < 10; k++) stars.Add(middle + V(Mathf.Sin(k * Mathf.PI / 5f + turn), Mathf.Cos(k * Mathf.PI / 5f + turn), 0f) * (k % 2 == 0 ? 0.15f : 0.065f), Vector3.back, Star);
            for (int k = 0; k < 10; k++) stars.Triangle(first, first + 1 + k, first + 1 + (k + 1) % 10);
        }
        model.Part("Sign", null, Vector3.zero, s);
        model.Part("Stars", null, Vector3.zero, stars);
        return model.Save();
    }
}
