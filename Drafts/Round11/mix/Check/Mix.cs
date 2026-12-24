using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// Plays sound files through the real Head, Echo and Limiter of the game and measures what comes out at the ear. No Unity.
// Lines of cases.txt: name | file | volume | minDistance | metres | degrees to the right | behind | room | kind (3d, flat, clock, voice, loop) and "=" then the values after: volume | minDistance
static class Mix
{
    const int Rate = 48000, Block = 1024;
    static string sounds;
    static readonly Dictionary<string, (float s, float d, float w)> Rooms = new() { ["hall"] = (2.8f, 0.35f, 0.3f), ["library"] = (0.45f, 1f, 0.1f), ["corridor"] = (1.6f, 0.4f, 0.3f), ["bedroom"] = (0.5f, 0.75f, 0.15f), ["dining"] = (2f, 0.4f, 0.3f) };

    static (float[] l, float[] r) Read(string path)
    {
        byte[] b = File.ReadAllBytes(path);
        int ch = BitConverter.ToInt16(b, 22), at = 12;
        while (System.Text.Encoding.ASCII.GetString(b, at, 4) != "data") at += 8 + BitConverter.ToInt32(b, at + 4);
        int n = Math.Min(BitConverter.ToInt32(b, at + 4), b.Length - at - 8) / 2 / ch;
        int rate = BitConverter.ToInt32(b, 24);
        float S(int i, int c) => BitConverter.ToInt16(b, at + 8 + 2 * (Math.Min(i, n - 1) * ch + Math.Min(c, ch - 1))) / 32768f;
        int m = (int)((long)n * Rate / rate);
        float[] l = new float[m], r = new float[m];
        for (int i = 0; i < m; i++) { float p = (float)i * rate / Rate; int k = (int)p; float t = p - k; l[i] = S(k, 0) * (1 - t) + S(k + 1, 0) * t; r[i] = S(k, 1) * (1 - t) + S(k + 1, 1) * t; }
        return (l, r);
    }

    static double[] K(float[] x)
    {
        double[] y = x.Select(v => (double)v).ToArray();
        foreach (var (b0, b1, b2, a1, a2) in new[] { (1.53512485958697, -2.69169618940638, 1.19839281085285, -1.69065929318241, 0.73248077421585), (1.0, -2.0, 1.0, -1.99004745483398, 0.99007225036621) })
        {
            double u1 = 0, u2 = 0, v1 = 0, v2 = 0;
            for (int i = 0; i < y.Length; i++) { double u = y[i], v = b0 * u + b1 * u1 + b2 * u2 - a1 * v1 - a2 * v2; (u2, u1, v2, v1) = (u1, u, v1, v); y[i] = v; }
        }
        return y;
    }

    static double Db(double p) => 10 * Math.Log10(p + 1e-12);

    // Loudest 400 ms, average, peak in dB, and how much louder the right ear is.
    static (double most, double all, double peak, double side) Measure(float[] l, float[] r)
    {
        double[] a = K(l), b = K(r);
        int w = Rate * 2 / 5; double sum = 0, most = 0, la = 0, ra = 0, fa = 0, fb = 0; float top = Math.Max(l.Max(Math.Abs), r.Max(Math.Abs)); int at = Array.FindIndex(r, x => Math.Abs(x) > top * 0.05f);
        for (int i = 0; i < a.Length; i++) { sum += a[i] * a[i] + b[i] * b[i]; if (at >= 0 && i >= at && i < at + Rate / 45) { fa += a[i] * a[i]; fb += b[i] * b[i]; } la += a[i] * a[i]; ra += b[i] * b[i]; if (i >= w) sum -= a[i - w] * a[i - w] + b[i - w] * b[i - w]; most = Math.Max(most, sum / w); }
        return (Db(most) - 0.691, Db((la + ra) / a.Length) - 0.691, 20 * Math.Log10(Math.Max(l.Max(Math.Abs), r.Max(Math.Abs)) + 1e-9), Db(fb) - Db(fa));
    }

    public static float VoiceFade(float d) { if (d <= 4) return 1; float far = Math.Clamp((d - 4) / 18, 0, 1); return 4 / d * (1 - far * far); }

    static (float[] l, float[] r) Play(string file, float volume, float near, float d, float degrees, float behind, string room, string kind)
    {
        var (fl, fr) = Read(file);
        if (kind == "flat") return (fl.Select(x => x * volume).ToArray(), fr.Select(x => x * volume).ToArray());
        var (seconds, damp, wet) = Rooms[room];
        int n = (fl.Length + (kind == "voice" ? 0 : Rate * 2)) / Block * Block;
        float[] mono = new float[n];
        for (int i = 0; i < Math.Min(n, fl.Length); i++) mono[i] = (fl[i] + fr[i]) / 2;
        float gain = volume;
        if (kind == "voice")
        {
            // As TalkVoice: the ordinary voice comes to -19 dB, then the limiter.
            double p = 0; int c = 0;
            for (int i = 0; i + 960 < n; i += 960) { double q = 0; for (int k = 0; k < 960; k++) q += mono[i + k] * mono[i + k]; q /= 960; if (Db(q) > -45) { p += Db(q); c++; } }
            float up = (float)Math.Pow(10, (-19 - p / c) / 20);
            var limiter = new Limiter(Rate);
            var part = new float[Block];
            for (int i = 0; i < n; i += Block) { Array.Copy(mono, i, part, 0, Block); limiter.Pass(part, Block, up); Array.Copy(part, 0, mono, i, Block); }
            gain *= VoiceFade(d);
        }
        else { float fade = Math.Min(1, near / Math.Max(near, d)); gain *= kind == "clock" ? 0.4f + 0.6f * fade : fade; }
        var head = new Head(Rate); var echo = new Echo(Rate);
        float turn = degrees * MathF.PI / 180, apart = Math.Clamp(d / 0.5f, 0, 1) * (kind == "clock" ? 0.6f : 1);
        head.Aim(MathF.Sin(turn) * apart, 0, MathF.Cos(turn) * apart, behind == 0 ? 22000 : 22000 * MathF.Pow(750f / 22000, Math.Min(behind, 1.2f)), MathF.Pow(0.45f, behind), wet * Math.Min(2.5f, 1 + d / 8), true);
        head.Forget();
        float[] l = new float[n], r = new float[n], data = new float[Block * 2], thrown = new float[4096], back = new float[Block * 2];
        for (int i = 0; i < n; i += Block)
        {
            for (int k = 0; k < Block; k++) data[2 * k] = data[2 * k + 1] = mono[i + k] * gain * 0.70710678f;
            Array.Clear(thrown); head.Pass(data, thrown);
            Array.Fill(back, 1f); echo.Pass(thrown, back, Block, seconds, damp);
            for (int k = 0; k < Block; k++) (l[i + k], r[i + k]) = (data[2 * k] + back[2 * k], data[2 * k + 1] + back[2 * k + 1]);
        }
        return (l, r);
    }

    // "new/" is what Make/run.sh made.
    static string[] Files(string name) => name.StartsWith("new/") ? Directory.GetFiles(Environment.GetEnvironmentVariable("NEW"), name.Substring(4) + " ?.wav").OrderBy(f => f).ToArray() : name.Contains('/') ? new[] { name } : File.Exists($"{sounds}/{name}.wav") ? new[] { $"{sounds}/{name}.wav" } : Directory.GetFiles(sounds, name + " ?.wav").OrderBy(f => f).ToArray();
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    static void Main(string[] args)
    {
        sounds = args[0];
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Console.WriteLine("| what | loudest 0.4 s | peak dB | right ear over left, first 22 ms | after: loudest | peak | right over left |\n|---|---|---|---|---|---|---|");
        foreach (string line in File.ReadLines(args[1]).Where(x => x.Contains('|')))
        {
            string[] both = line.Split('='), p = both[0].Split('|').Select(x => x.Trim()).ToArray(), q = both.Length > 1 ? both[1].Split('|').Select(x => x.Trim()).ToArray() : null;
            (double, double, double, double) At(float volume, float near, string file)
            {
                var all = Files(file).Select(f => { var (l, r) = Play(f, volume, near, F(p[4]), F(p[5]), F(p[6]), p[7], p[8] == "loop" ? "3d" : p[8]); return Measure(l, r); }).ToArray();
                return (all.Average(a => p[0].StartsWith("bed") ? a.all : a.most), all.Average(a => a.all), all.Max(a => a.peak), all.Average(a => a.side));
            }
            var was = At(F(p[2]), F(p[3]), p[1]);
            string now = "| | | |";
            if (q != null) { var n = At(F(q[0]), F(q[1]), q.Length > 2 ? q[2] : p[1]); now = $"| {n.Item1:F1} | {n.Item3:F1} | {n.Item4:F1} |"; }
            Console.WriteLine($"| {p[0]} | {was.Item1:F1} | {was.Item3:F1} | {was.Item4:F1} {now}");
        }
        if (args.Length > 2) Scare(args[2], F(args[3]));
    }

    // Everything at once on the screen of the victim: the scream, a friend who shouts at 2 m (the limiter lets 0.6 through) and the music that is left.
    static void Scare(string voice, float after)
    {
        var (sl, sr) = Read($"{sounds}/Demon screams.wav");
        var (vl, vr) = Play(voice, 1f, 0, 2, 0, 0, "hall", "voice");
        foreach (float loud in new[] { 1f, after })
        {
            float most = 0; int over = 0;
            // Every place of the voice against the scream.
            for (int shift = 0; shift < vl.Length; shift += 4800)
                for (int i = 0; i < sl.Length; i++) { float x = Math.Max(Math.Abs(sl[i] * loud + vl[(i + shift) % vl.Length]), Math.Abs(sr[i] * loud + vr[(i + shift) % vr.Length])); most = Math.Max(most, x); if (x > 1) over++; }
            Console.WriteLine($"scream at {loud:F2} with a friend at 2 m: highest {20 * Math.Log10(most):F1} dB, samples over the top {over}");
        }
        int first = Array.FindIndex(sl, x => Math.Abs(x) > 0.5f);
        Console.WriteLine($"the scream is at half its height after {first / 48f:F1} ms");
    }
}
