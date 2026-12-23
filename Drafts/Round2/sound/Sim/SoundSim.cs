using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public static class SoundSim
{
    public static void Main(string[] args)
    {
        string assets = args[0];
        switch (args[1])
        {
            case "measure":
                foreach (string file in Directory.GetFiles(args.Length > 2 ? args[2] : assets + "/Sounds", "*.wav").OrderBy(f => f, StringComparer.Ordinal)) Report(file);
                break;
            // Any of the Make functions, with the names to make again.
            case "make":
                Directory.CreateDirectory("Assets/Sounds");
                Console.WriteLine(HallSound.Make());
                foreach (var make in new Func<string[], string>[] { Music.Make, RoomSound.Make, ThingSound.Make, ScareSound.Make }) make(args.Skip(2).ToArray());
                foreach (string file in Directory.GetFiles("Assets/Sounds").OrderBy(f => f, StringComparer.Ordinal)) Report(file);
                break;
            // How loud every half second is: over <file>.
            case "over":
                float[][] whole = Load(args[2]);
                for (int at = 0; at < whole[0].Length; at += 24000) Console.Write($"{at / 48000f:F1}: {Measure(whole.Select(s => s.Skip(at).Take(24000).ToArray()).ToArray()).most:F0}  ");
                Console.WriteLine();
                break;
            case "voices":
                Voices(assets);
                break;
            case "limiter":
                Limit();
                break;
        }
    }

    // Every speaker, as they are in the game now and as Babble makes them: loudness, tone in Hz, how high the sound lies, and how much of the time there is sound.
    static void Voices(string assets)
    {
        Directory.CreateDirectory("Assets/Resources/Parts");
        File.Copy(assets + "/Resources/lines.json", "Assets/Resources/lines.json", true);
        foreach (string part in Directory.GetFiles(assets + "/Resources/Parts", "*.json")) File.Copy(part, "Assets/Resources/Parts/" + Path.GetFileName(part), true);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Console.WriteLine(VoiceSound.Make() + " in " + clock.Elapsed.TotalSeconds.ToString("F0") + " s");
        Lines.Entry[] all = Directory.GetFiles("Assets/Resources/Parts", "*.json").Prepend("Assets/Resources/lines.json").SelectMany(p => Lines.Read(File.ReadAllText(p))).ToArray();
        foreach (string where in new[] { assets, "Assets" })
        {
            Console.WriteLine(where == assets ? "NOW IN THE GAME" : "NEW");
            foreach (var who in all.GroupBy(e => e.Who).OrderBy(g => g.Key))
            {
                var sounds = who.OrderByDescending(e => e.text.Length).Take(20).Select(e => $"{where}/Resources/{e.Clip(0)}.wav").Where(File.Exists).Select(Load).ToArray();
                if (sounds.Length == 0) continue;
                var loud = sounds.Select(Measure).ToArray();
                var looks = sounds.Select(s => Look(s[0])).ToArray();
                float Middle(Func<(float tone, float bright, float on, float cuts), float> what) => looks.Select(what).OrderBy(x => x).ElementAt(looks.Length / 2);
                Console.WriteLine($"{who.Key,-8} loudest {loud.Average(l => l.most),6:F1} ({loud.Min(l => l.most):F1} to {loud.Max(l => l.most):F1})  peak {loud.Max(l => l.peak):F2}  tone {Middle(l => l.tone),4:F0} Hz  bright {Middle(l => l.bright),5:F0} Hz  sounds {Middle(l => l.on) * 100,3:F0}%  bits a second {Middle(l => l.cuts):F1}");
            }
        }
    }

    static (float tone, float bright, float on, float cuts) Look(float[] sound)
    {
        const int Block = 2400;
        var tones = new List<float>();
        double high = 0, all = 0;
        int on = 0, blocks = 0, cuts = 0;
        for (int i = 1; i < sound.Length; i++)
        {
            high += (sound[i] - sound[i - 1]) * (sound[i] - sound[i - 1]);
            all += sound[i] * sound[i];
        }
        float most = sound.Max(MathF.Abs);
        bool was = false;
        for (int at = 0; at + 480 < sound.Length; at += 480)
        {
            float size = 0;
            for (int i = at; i < at + 480; i++) size = MathF.Max(size, MathF.Abs(sound[i]));
            bool now = size > most * (was ? 0.08f : 0.2f);
            blocks++;
            if (now) on++;
            if (now && !was) cuts++;
            was = now;
            if (size < most * 0.3f || at + Block * 2 > sound.Length) continue;
            double best = 0, energy = 1e-9;
            for (int i = 0; i < Block; i += 2) energy += sound[at + i] * sound[at + i];
            int lag = 0;
            for (int k = 96; k < 900; k++)
            {
                double same = 0;
                for (int i = 0; i < Block; i += 2) same += sound[at + i] * sound[at + i + k];
                if (same > best * 1.08) (best, lag) = (same, k);
            }
            if (best > energy * 0.3) tones.Add(48000f / lag);
        }
        tones.Sort();
        return (tones.Count == 0 ? 0 : tones[tones.Count / 2], (float)(Math.Sqrt(high / all) * 48000 / (2 * Math.PI)), on / (float)blocks, cuts / (sound.Length / 48000f));
    }

    // Speech from whisper to scream through the limiter, at every setting: never over the ceiling, and soft speech untouched.
    static void Limit()
    {
        float[] voice = Load(Directory.GetFiles("Assets/Resources/Voices").First(f => f.Contains("welcome")))[0];
        float most = voice.Max(MathF.Abs);
        foreach (float peak in new[] { 0.03f, 0.1f, 0.3f, 1f })
            foreach (float loud in new[] { 1f, 4f, 12f, 24f })
            {
                var limiter = new Limiter(48000);
                float[] wave = voice.Select(v => v / most * peak).ToArray(), part = new float[1024], made = new float[wave.Length];
                for (int at = 0; at + 1024 <= wave.Length; at += 1024)
                {
                    Array.Copy(wave, at, part, 0, 1024);
                    limiter.Pass(part, 1024, loud);
                    Array.Copy(part, 0, made, at, 1024);
                }
                // What a hard clip would have touched instead of turning down.
                int flat = made.Count(v => MathF.Abs(v) >= Limiter.Ceiling * 0.99999f);
                Console.WriteLine($"in {peak:F2} x{loud,2}: out {made.Max(MathF.Abs):F3}, loudest {Measure(new[] { made, made }).most:F1}, at the ceiling {flat} of {made.Length}");
            }
    }

    public static float[][] Load(string path)
    {
        using var file = new BinaryReader(File.OpenRead(path));
        file.ReadBytes(12);
        int channels = 0;
        while (true)
        {
            string name = new string(file.ReadChars(4));
            int size = file.ReadInt32();
            if (name == "fmt ")
            {
                file.ReadInt16();
                channels = file.ReadInt16();
                file.ReadBytes(size - 4);
            }
            else if (name == "data")
            {
                int count = size / 2 / channels;
                var sound = new[] { new float[count], new float[count] };
                for (int i = 0; i < count; i++) for (int c = 0; c < channels; c++) sound[c][i] = file.ReadInt16() / 32768f;
                if (channels == 1) sound[1] = sound[0];
                return sound;
            }
            else file.ReadBytes(size);
        }
    }

    static double[] Pass(double[] x, double b0, double b1, double b2, double a1, double a2)
    {
        var y = new double[x.Length];
        double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
        for (int i = 0; i < x.Length; i++)
        {
            y[i] = b0 * x[i] + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            (x2, x1, y2, y1) = (x1, x[i], y1, y[i]);
        }
        return y;
    }

    // As the ear hears it (BS.1770): the loudest 0.4 s and the whole, in LUFS. The whole leaves the silences out.
    public static (float peak, float most, float whole) Measure(float[][] sound)
    {
        float peak = sound.Max(s => s.Max(MathF.Abs));
        double[][] heard = sound.Select(s => Pass(Pass(s.Select(v => (double)v).Concat(new double[19200]).ToArray(), 1.53512485958697, -2.69169618940638, 1.19839281085285, -1.69065929318241, 0.73248077421585), 1, -2, 1, -1.99004745483398, 0.99007225036621)).ToArray();
        var blocks = new List<double>();
        for (int at = 0; at + 19200 <= heard[0].Length; at += 4800)
        {
            double sum = 0;
            for (int i = at; i < at + 19200; i++) sum += heard[0][i] * heard[0][i] + heard[1][i] * heard[1][i];
            blocks.Add(sum / 19200);
        }
        double Loud(double power) => -0.691 + 10 * Math.Log10(power + 1e-12);
        double most = Loud(blocks.Max());
        double[] on = blocks.Where(b => Loud(b) > -70).ToArray();
        double gate = on.Length == 0 ? 0 : on.Average() * 0.1;
        return (peak, (float)most, on.Length == 0 ? -99f : (float)Loud(on.Where(b => b >= gate).Average()));
    }

    static void Report(string file)
    {
        float[][] sound = Load(file);
        (float peak, float most, float whole) = Measure(sound);
        Console.WriteLine($"{Path.GetFileNameWithoutExtension(file),-24} {sound[0].Length / 48000f,6:F1} s  peak {peak:F2}  loudest {most,6:F1}  whole {whole,6:F1}");
    }
}
