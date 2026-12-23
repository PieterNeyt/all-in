using System;
using System.IO;
using UnityEngine;

// Every part has a file of its own with tests; the first thing that is wrong stops it.
public static class Sim
{
    static int checks;

    public static void Main(string[] args)
    {
        BookSim.Run(args.Length > 0 ? args[0] : null);
        CarrySim.Run();
        NoteSim.Run();
        AlbumSim.Run();
        Console.WriteLine($"All right: {checks} checks.");
    }

    public static void Is(bool isSo, string what)
    {
        checks++;
        if (!isSo) throw new Exception("Not so: " + what);
    }

    // The mesh of a page from above, as a picture without any library. Pixels per metre.
    public static void Draw(Ink ink, float wide, float high, float scale, string path)
    {
        int w = (int)(wide * scale), h = (int)(high * scale), row = (w * 3 + 3) / 4 * 4;
        var pixels = new byte[row * h];
        Array.Fill(pixels, (byte)215);
        Vector2 On(int i) => new Vector2((ink.Points[i].x + wide / 2f) * scale, (ink.Points[i].y + high / 2f) * scale);
        const int fine = 3;
        var ground = new float[w * h, 4];
        for (int t = 0; t < ink.Triangles.Count; t += 3)
        {
            Vector2 a = On(ink.Triangles[t]), b = On(ink.Triangles[t + 1]), c = On(ink.Triangles[t + 2]);
            Color color = ink.Colors[ink.Triangles[t]];
            for (int y = Math.Max(0, (int)Mathf.Min(a.y, Mathf.Min(b.y, c.y))); y <= Math.Min(h - 1, (int)Mathf.Max(a.y, Mathf.Max(b.y, c.y))); y++)
                for (int x = Math.Max(0, (int)Mathf.Min(a.x, Mathf.Min(b.x, c.x))); x <= Math.Min(w - 1, (int)Mathf.Max(a.x, Mathf.Max(b.x, c.x))); x++)
                {
                    int hit = 0;
                    for (int s = 0; s < fine * fine; s++)
                    {
                        var p = new Vector2(x + (s % fine + 0.5f) / fine, y + (s / fine + 0.5f) / fine);
                        float Side(Vector2 u, Vector2 v) => (v.x - u.x) * (p.y - u.y) - (v.y - u.y) * (p.x - u.x);
                        float d = Side(a, b), e = Side(b, c), f = Side(c, a);
                        // Only what faces the reader counts.
                        if (d <= 0f && e <= 0f && f <= 0f) hit++;
                    }
                    if (hit == 0) continue;
                    int at = y * w + x;
                    ground[at, 3] = Math.Min(1f, ground[at, 3] + hit / (float)(fine * fine));
                    (ground[at, 0], ground[at, 1], ground[at, 2]) = (color.b, color.g, color.r);
                }
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                for (int k = 0; k < 3; k++)
                {
                    float paper = new[] { 0.45f, 0.62f, 0.7f }[k], much = ground[y * w + x, 3];
                    pixels[y * row + x * 3 + k] = (byte)(255f * Mathf.Pow(paper + (ground[y * w + x, k] - paper) * much, 1f / 2.2f));
                }
        using var file = new BinaryWriter(File.Create(path));
        file.Write(new[] { 'B', 'M' });
        foreach (int number in new[] { 54 + pixels.Length, 0, 54, 40, w, h, 1 | 24 << 16, 0, pixels.Length, 0, 0, 0, 0 }) file.Write(number);
        file.Write(pixels);
    }
}
