using System;
using System.Collections.Generic;
using UnityEngine;

// How somebody writes. Lean is sideways per height, Shake in units of the letters, Wide the thickness of the line in them.
public class Pen
{
    public Color Color;
    public float Lean, Shake, Wide = 0.62f;

    public static readonly Pen
        Neat = new Pen { Color = new Color(0.012f, 0.014f, 0.035f), Lean = 0.05f, Shake = 0.12f },
        Round = new Pen { Color = new Color(0.03f, 0.02f, 0.015f), Lean = -0.08f, Shake = 0.3f, Wide = 0.78f },
        Host = new Pen { Color = new Color(0.13f, 0.012f, 0.02f), Lean = 0.32f, Shake = 0.05f, Wide = 0.55f },
        // Nobody writes like this.
        Nobody = new Pen { Color = new Color(0.07f, 0.016f, 0.01f), Lean = -0.22f, Shake = 0.55f, Wide = 0.5f },
        Faded = new Pen { Color = new Color(0.3f, 0.24f, 0.17f), Lean = 0.1f, Shake = 0.25f, Wide = 0.55f };
}

// Writing and drawing by hand, as a mesh for the clay of all models, so that it lies in the light of the room like everything else.
// It lies in x (right) and y (up) and is read from -z. No fonts: every letter is a few pulls of the pen.
public class Ink
{
    // A point is two characters: x, and y counted from 3 below the line. The line is 3, small letters go up to 7, tall ones to A.
    // The same point twice is a sharp corner. In front of the points: how wide the letter is.
    const string Letters =
        "a5:36 27 05 13 34 37 37 34 43|b5:0A 0A 03 03 05 27 35 23 03|c4:36 27 05 13 34|d5:36 17 05 13 34 3A 3A 34 43|e4:05 05 35 36 17 05 13 34|f4:39 2A 19 13,07 27|g5:36 17 05 14 35 37 37 31 10 01|"
        + "h5:0A 0A 03 03 05 27 36 33|i2:07 07 04 13,09|j3:17 17 11 00,19|k4:0A 03,36 05 05 33|l2:0A 0A 04 13|m7:07 07 03 03 06 17 26 23 23 26 47 56 53|n5:07 07 03 03 05 27 36 33|o5:27 06 04 23 34 36 27|"
        + "p5:07 07 00 00 05 27 35 23 04|q5:36 17 05 14 35 37 37 30 41|r4:07 07 03 03 05 27 36|s4:36 17 06 25 34 13 04|t4:19 19 14 23 33,07 27|u5:07 07 04 13 34 37 37 34 43|v5:07 07 23 23 47|"
        + "w6:07 07 13 13 26 26 43 43 57|x4:07 33,37 03|y5:07 05 14 35 37 37 31 10 01|z4:07 07 37 37 03 03 33|"
        + "A5:03 03 2A 2A 43,15 35|B5:0A 03,0A 2A 38 17 07,17 36 34 23 03|C5:49 2A 07 05 23 44|D5:0A 0A 03 03 23 45 48 2A 0A|E4:3A 3A 0A 0A 03 03 33,07 27|F4:3A 3A 0A 0A 03,07 27|G5:49 2A 07 05 23 44 46 46 26|"
        + "H5:0A 03,4A 43,07 47|I2:0A 03|J4:3A 3A 34 13 04|K5:0A 03,4A 06 06 43|L4:0A 0A 03 03 33|M6:03 03 0A 0A 26 26 4A 4A 43|N5:03 03 0A 0A 43 43 4A|O5:2A 08 05 23 45 48 2A|P5:03 03 0A 0A 2A 38 26 06|"
        + "Q5:2A 08 05 23 45 48 2A,25 43|R5:03 03 0A 0A 2A 38 26 06,16 43|S4:39 2A 08 17 35 23 04|T5:0A 4A,2A 23|U5:0A 0A 05 23 45 4A 4A|V5:0A 0A 23 23 4A|W6:0A 0A 13 13 28 28 43 43 5A|X5:0A 43,4A 03|Y5:0A 26 26 4A,26 23|Z5:0A 0A 4A 4A 03 03 43|"
        + "04:1A 08 05 13 35 38 1A|13:08 08 1A 1A 13|24:08 1A 39 37 03 03 33|34:09 1A 38 17 17 35 13 04|45:2A 2A 05 05 45,37 33|54:3A 3A 0A 0A 07 27 35 13 04|64:3A 08 05 13 34 16 05|74:0A 0A 3A 3A 13|84:28 1A 08 26 35 13 04 16 28|94:37 17 09 2A 39 37 13|"
        + ".2:03|,2:14 02|'2:0A 08|\"3:0A 08,1A 18|!2:0A 05,03|?4:09 1A 38 16 15,13|::06,03|-3:05 25|(3:2A 07 05 22|)3:0A 27 25 02|/4:03 3A|;2:06,14 02";

    // The middle of a tall letter is this far below the corner where Write begins.
    public const float LineHigh = 11f, TallMiddle = 4.5f;
    const float Space = 3f, Under = 3f;
    const int Smooth = 2;

    class Letter
    {
        public float Wide;
        public Vector2[][] Pulls;
    }

    static Dictionary<char, Letter> letters;

    public readonly List<Vector3> Points = new List<Vector3>();
    public readonly List<int> Triangles = new List<int>();
    public readonly List<Color> Colors = new List<Color>();

    readonly List<Vector2> path = new List<Vector2>();
    readonly System.Random chance;

    // The same seed gives the same hand on both computers.
    public Ink(int seed) => chance = new System.Random(seed);

    static Dictionary<char, Letter> All => letters ??= Read();

    static Dictionary<char, Letter> Read()
    {
        var all = new Dictionary<char, Letter>();
        foreach (string one in Letters.Split('|'))
        {
            // The colon itself has no number in front.
            bool isColon = one.StartsWith("::");
            all[one[0]] = new Letter { Wide = isColon ? 2f : one[1] - '0', Pulls = Array.ConvertAll(one.Substring(isColon ? 2 : 3).Split(','), pull => Array.ConvertAll(pull.Split(' '), p => new Vector2(p[0] - '0', (p[1] == 'A' ? 10 : p[1] - '0') - Under))) };
        }
        return all;
    }

    float Off(float most) => ((float)chance.NextDouble() * 2f - 1f) * most;

    public static float Wide(string words)
    {
        float wide = 0f;
        foreach (char letter in words) wide += letter == ' ' ? Space : Of(letter).Wide;
        return wide;
    }

    public static bool Knows(char letter) => All.ContainsKey(letter);

    static Letter Of(char letter) => All.TryGetValue(letter, out Letter known) ? known : throw new ArgumentException($"Nobody can write '{letter}' by hand yet.");

    // Broken into lines that are no wider than this, in units of the letters.
    public static List<string> Lines(string words, float most)
    {
        var lines = new List<string>();
        string line = "";
        foreach (string word in words.Split(' '))
        {
            string longer = line == "" ? word : line + " " + word;
            if (line != "" && Wide(longer) > most)
            {
                lines.Add(line);
                line = word;
            }
            else line = longer;
        }
        lines.Add(line);
        return lines;
    }

    // Writes from the top left corner, and gives how high it became. Size: metres in one unit; a small letter is 4 high.
    public float Write(Pen pen, string words, Vector2 corner, float size, float wide, bool isMiddle = false)
    {
        List<string> lines = Lines(words, wide / size);
        for (int i = 0; i < lines.Count; i++)
        {
            float x = corner.x + (isMiddle ? (wide - Wide(lines[i]) * size) / 2f : 0f), y = corner.y - (i * LineHigh + 8f) * size;
            foreach (char letter in lines[i])
            {
                if (letter == ' ')
                {
                    x += Space * size;
                    continue;
                }
                Letter known = Of(letter);
                float up = Off(pen.Shake), big = 1f + Off(pen.Shake * 0.12f);
                foreach (Vector2[] pull in known.Pulls)
                {
                    path.Clear();
                    foreach (Vector2 p in pull) path.Add(new Vector2(x + (p.x + 0.5f + p.y * pen.Lean + Off(pen.Shake * 0.4f)) * big * size, y + (p.y * big + up + Off(pen.Shake * 0.3f)) * size));
                    // A dot is a very short line.
                    if (path.Count == 1) path.Add(path[0] + new Vector2(0.3f, -0.3f) * size);
                    Pull(pen.Color, pen.Wide * size);
                }
                x += known.Wide * size;
            }
        }
        return lines.Count * LineHigh * size;
    }

    // A straight line by somebody without a ruler.
    public void Line(Pen pen, Vector2 a, Vector2 b, float wide, float shake)
    {
        path.Clear();
        Vector2 way = b - a, across = new Vector2(-way.y, way.x).normalized;
        int steps = Mathf.Clamp(Mathf.CeilToInt(way.magnitude / 0.012f), 1, 12);
        for (int i = 0; i <= steps; i++) path.Add(a + way * (i / (float)steps) + across * Off(shake) + way.normalized * (i == 0 ? -shake : i == steps ? shake : 0f));
        Pull(pen.Color, wide);
    }

    // Round through all points, by a hand that is never quite still.
    public void Curve(Pen pen, Vector2[] points, float wide, float shake)
    {
        path.Clear();
        foreach (Vector2 point in points) path.Add(point + new Vector2(Off(shake), Off(shake)));
        Pull(pen.Color, wide);
    }

    // Round through all points; a point that is there twice stays sharp.
    void Pull(Color color, float wide)
    {
        int first = Points.Count, rows = 0, last = path.Count - 1;
        Vector2 at = path[0], way = Vector2.right;
        void Row(Vector2 next, Vector2 along, float much)
        {
            if (along.sqrMagnitude > 1e-12f) way = along.normalized;
            Vector2 across = new Vector2(-way.y, way.x) * (wide / 2f * much);
            Points.Add(next + across);
            Points.Add(next - across);
            Colors.Add(color);
            Colors.Add(color);
            rows++;
            at = next;
        }
        for (int i = 0; i < last; i++)
        {
            Vector2 a = path[i], b = path[i + 1], before = path[Mathf.Max(0, i - 1)], after = path[Mathf.Min(last, i + 2)];
            if ((b - a).sqrMagnitude < 1e-12f) continue;
            for (int k = rows == 0 ? 0 : 1; k <= Smooth; k++)
            {
                float t = k / (float)Smooth;
                Vector2 next = 0.5f * (2f * a + (b - before) * t + (2f * before - 5f * a + 4f * b - after) * (t * t) + (3f * a - before - 3f * b + after) * (t * t * t));
                // The pen lands and leaves lightly.
                Row(next, rows == 0 ? b - a : next - at, (i == 0 && k == 0) || (i >= last - 1 && k == Smooth) ? 0.6f : 1f);
            }
        }
        for (int i = 0; i < rows - 1; i++)
        {
            int a = first + i * 2;
            Triangles.AddRange(new[] { a, a + 2, a + 3, a, a + 3, a + 1 });
        }
    }

    // Same channels as Sculpt: no gloss, no pattern.
    public Mesh ToMesh(Mesh old)
    {
        if (old == null) old = new Mesh { name = "Ink" };
        old.Clear();
        old.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        var normals = new Vector3[Points.Count];
        var surfaces = new Vector4[Points.Count];
        for (int i = 0; i < normals.Length; i++) (normals[i], surfaces[i]) = (Vector3.back, new Vector4(0.15f, 0f, 0f, 1f));
        old.SetVertices(Points);
        old.SetNormals(normals);
        old.SetColors(Colors);
        old.SetUVs(0, surfaces);
        old.SetUVs(2, new Vector4[Points.Count]);
        old.SetTriangles(Triangles, 0);
        old.RecalculateBounds();
        return old;
    }
}
