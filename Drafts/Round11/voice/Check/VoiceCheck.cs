using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public static class VoiceCheck
{
    const int Frame = TalkCodec.Frame, Rate = TalkCodec.Rate, Out = 48000, Block = 1024;

    public static void Main(string[] args)
    {
        float[][] voices = Directory.GetFiles(args[0], "*.wav").OrderBy(f => f).Select(Wave).ToArray();
        if (args.Length > 1)
        {
            Gates(voices);
            Demon(voices);
            return;
        }
        Rates(voices[0]);
        Codec(voices);
        foreach (double loss in new[] { 0.0, 0.01, 0.03, 0.05 }) foreach (double jitter in new[] { 0.02, 0.05, 0.08 }) Wire(voices[0], loss, jitter, 0, 300, 60);
        Wire(voices[0], 0.01, 0.05, 300, 1200, 60);
        Wire(voices[0], 0.01, 0.05, -300, 1200, 60);
        Wire(voices[0], 0.01, 0.05, 0, 300, 25);
        Sentences(voices[0]);
        foreach (double stuck in new[] { 0.1, 0.3, 0.6, 1.5 }) Hitch(voices[0], stuck);
        Clicks();
        Gates(voices);
        Levels(voices);
        Demon(voices);
        Together(voices);
    }

    static float[] Wave(string path)
    {
        byte[] file = File.ReadAllBytes(path);
        int at = 12;
        while (System.Text.Encoding.ASCII.GetString(file, at, 4) != "data") at += 8 + BitConverter.ToInt32(file, at + 4);
        return Enumerable.Range(0, (file.Length - at - 8) / 2).Select(i => BitConverter.ToInt16(file, at + 8 + i * 2) / 32768f).ToArray();
    }

    static double Db(double v) => 20 * Math.Log10(Math.Max(v, 1e-9));

    static List<float[]> Pieces(float[] wave, int rate)
    {
        var intake = new Intake(rate);
        var all = new List<float[]>();
        int part = rate / 100;
        for (int i = 0; i + part <= wave.Length; i += part) intake.Add(wave.AsSpan(i, part).ToArray(), part, () => all.Add((float[])intake.Piece.Clone()));
        return all;
    }

    // As a microphone of that rate would give it.
    static float[] At(float[] wave, int rate)
    {
        if (rate == 48000) return wave;
        double step = 48000.0 / rate;
        var sinc = new Sinc(0.46 * Math.Min(1, rate / 48000.0), (int)Math.Ceiling(16 * Math.Max(1, step)));
        return Enumerable.Range(0, (int)(wave.Length / step) - 200).Select(i => { double p = i * step; return sinc.At(wave, (long)p, (float)(p - (long)p)); }).ToArray();
    }

    static double Usual(List<float[]> pieces)
    {
        float[] all = pieces.Select(p => TalkCodec.Decibels(p, Frame)).ToArray();
        float peak = all.Max();
        float[] talk = all.Where(d => d > peak - 18f).OrderBy(d => d).ToArray();
        return talk[talk.Length / 2];
    }

    // The middle of the talking pieces goes there.
    static List<float[]> Level(List<float[]> pieces, double wanted)
    {
        float gain = (float)Math.Pow(10, (wanted - Usual(pieces)) / 20);
        return pieces.Select(p => p.Select(s => Math.Clamp(s * gain, -1f, 1f)).ToArray()).ToList();
    }

    static double Tone(float[] wave, double hertz, int rate)
    {
        double re = 0, im = 0;
        for (int i = 0; i < wave.Length; i++)
        {
            double w = 1 - Math.Cos(2 * Math.PI * i / wave.Length), t = 2 * Math.PI * hertz * i / rate;
            (re, im) = (re + wave[i] * w * Math.Cos(t), im + wave[i] * w * Math.Sin(t));
        }
        return 2 * Math.Sqrt(re * re + im * im) / wave.Length;
    }

    static float[] Sine(double hertz, double seconds, int rate, float loud = 0.5f) => Enumerable.Range(0, (int)(seconds * rate)).Select(i => loud * (float)Math.Sin(2 * Math.PI * hertz * i / rate)).ToArray();

    static void Rates(float[] voice)
    {
        Console.WriteLine("RATES");
        foreach (int rate in new[] { 48000, 44100, 32000, 22050, 16000, 11025, 8000 })
        {
            float[] Through(double hertz) => Pieces(Sine(hertz, 1, rate), rate).SelectMany(p => p).Skip(3200).Take(9600).ToArray();
            float[] mic = At(voice, rate);
            int pieces = Pieces(mic, rate).Count;
            Console.WriteLine($"  {rate,5} Hz: pieces/s {pieces / (mic.Length / (double)rate):0.00}, 100 Hz {Db(Tone(Through(100), 100, Rate) / 0.5):0.0} dB, 300 {Db(Tone(Through(300), 300, Rate) / 0.5):0.0}, 1000 {Db(Tone(Through(1000), 1000, Rate) / 0.5):0.0}, 3000 {Db(Tone(Through(3000), 3000, Rate) / 0.5):0.0}" + (rate > 24000 ? $", 10.5 kHz folds to {Db(Tone(Through(10500), 5500, Rate) / 0.5):0}" : rate < 12000 ? $", mirror of 3 kHz at {Db(Tone(Through(3000), rate - 3000, Rate) / 0.5):0}" : ""));
        }
    }

    static void Codec(float[][] voices)
    {
        Console.WriteLine($"CODEC packet {TalkCodec.Size} bytes, {TalkCodec.Size * 50 * 8 / 1000.0} kbit/s bare");
        foreach (double level in new[] { -19.0, -32, -45 })
            foreach (float[] wave in voices)
            {
                var state = new TalkCodec.State();
                var packet = new byte[TalkCodec.Size];
                var back = new float[Frame];
                double sound = 0, noise = 0;
                foreach (float[] p in Level(Pieces(wave, 48000), level))
                {
                    TalkCodec.Write(p, 1, false, ref state, packet);
                    TalkCodec.Read(packet, back, out _, out _);
                    for (int i = 0; i < Frame; i++) (sound, noise) = (sound + p[i] * p[i], noise + (p[i] - back[i]) * (p[i] - back[i]));
                }
                Console.WriteLine($"  speech at {level}: signal to noise {10 * Math.Log10(sound / noise):0.0} dB");
            }
    }

    static void Wire(float[] wave, double loss, double jitter, double ppm, double seconds, double fps)
    {
        var random = new Random(7);
        var pieces = Pieces(wave, 48000);
        var trips = new List<(double at, int n)>();
        double sent = 0;
        for (int p = 0; p * 0.02 < seconds; p++)
        {
            sent++;
            if (random.NextDouble() < loss) continue;
            double ready = (p + 1) * 0.02 * (1 + ppm / 1e6), leaves = Math.Ceiling(ready * fps) / fps, arrives = Math.Ceiling((leaves + 0.03 + random.NextDouble() * jitter) * fps) / fps;
            trips.Add((arrives, p));
        }
        trips = trips.OrderBy(t => t.at).ToList();
        var buffer = new JitterBuffer();
        var to = new float[Block];
        int next = 0, newest = -1;
        var waits = new List<double>();
        double slow = 9, fast = 0, lateAtTen = 0, lostAtTen = 0;
        for (double now = 0; now < seconds; now += Block / (double)Out)
        {
            for (; next < trips.Count && trips[next].at <= now; next++)
            {
                buffer.Add((ushort)trips[next].n, pieces[trips[next].n % pieces.Count]);
                newest = Math.Max(newest, trips[next].n);
            }
            if (!buffer.Read(to, Block, Out)) continue;
            if (now < 10)
            {
                (lateAtTen, lostAtTen) = (buffer.Late, buffer.Lost);
                continue;
            }
            // Mouth to the block that goes to the card.
            waits.Add(now - ((newest + 1) * 0.02 * (1 + ppm / 1e6) - buffer.Waits));
            (slow, fast) = (Math.Min(slow, buffer.Speed), Math.Max(fast, buffer.Speed));
        }
        waits.Sort();
        Console.WriteLine($"WIRE loss {loss * 100:0}% jitter {jitter * 1000:0} ms clocks {ppm} ppm {seconds / 60:0} min {fps} fps: too late {100 * (buffer.Late - lateAtTen) / sent:0.0}%, holes {100 * (buffer.Lost - lostAtTen) / sent:0.0}%, delay {waits[waits.Count / 2] * 1000:0} ms (95% {waits[waits.Count * 95 / 100] * 1000:0}, most {waits[^1] * 1000:0}), 30 of it the line; speed {slow:0.000}-{fast:0.000}");
    }

    // Push to talk: two seconds, then one of nothing.
    static void Sentences(float[] wave)
    {
        var random = new Random(3);
        var pieces = Pieces(wave, 48000);
        var trips = new List<(double at, int n)>();
        for (int p = 0; p < 15000; p++) if (p % 150 < 100) trips.Add((Math.Ceiling(((p + 1) * 0.02 + 0.03 + random.NextDouble() * 0.05) * 60) / 60, p));
        trips = trips.OrderBy(t => t.at).ToList();
        var buffer = new JitterBuffer();
        var to = new float[Block];
        int next = 0;
        for (double now = 0; now < 300; now += Block / (double)Out)
        {
            for (; next < trips.Count && trips[next].at <= now; next++) buffer.Add((ushort)trips[next].n, pieces[trips[next].n % pieces.Count]);
            buffer.Read(to, Block, Out);
        }
        Console.WriteLine($"SENTENCES of 2 s, 50 ms jitter: too late {100.0 * buffer.Late / trips.Count:0.0}%, holes inside {100.0 * buffer.Lost / trips.Count:0.0}%");
    }

    // Everything of that time comes at once, because one of the two games stood still.
    static void Hitch(float[] wave, double stuck)
    {
        var pieces = Pieces(wave, 48000);
        var buffer = new JitterBuffer();
        var to = new float[Block];
        double most = 0, over = 0, before = 0;
        int sent = 0;
        for (double now = 0; now < 30; now += Block / (double)Out)
        {
            bool isStuck = now > 10 && now < 10 + stuck;
            if (now < 10) before = buffer.Late;
            for (; !isStuck && (sent + 1) * 0.02 + 0.04 < now; sent++) buffer.Add((ushort)sent, pieces[sent % pieces.Count]);
            bool isOn = buffer.Read(to, Block, Out);
            if (now < 10 + stuck || !isOn) continue;
            double wait = now - (sent * 0.02 - buffer.Waits);
            most = Math.Max(most, wait);
            if (wait > 0.25) over = now - 10 - stuck;
        }
        Console.WriteLine($"HITCH {stuck} s: after it the delay is at most {most * 1000:0} ms, above 250 ms for {over:0.0} s, {buffer.Late - before} pieces too late");
    }

    // The largest step where it begins, stops and where a piece is lost, against that of the tone itself.
    static void Clicks()
    {
        float worst = 0f;
        float[] tone = Sine(200, 60, Rate);
        for (int run = 0; run < 200; run++)
        {
            var buffer = new JitterBuffer();
            var to = new float[240];
            var heard = new List<float>();
            for (int p = 0; p < 140; p++)
            {
                if (p < 40 && (p != 20 || run % 2 == 0)) buffer.Add((ushort)(p + 1), tone.AsSpan(p * Frame + run * 7, Frame).ToArray());
                for (int k = 0; k < 4; k++)
                {
                    buffer.Read(to, 240, Out);
                    heard.AddRange(to);
                }
            }
            for (int i = 1; i < heard.Count; i++) worst = Math.Max(worst, Math.Abs(heard[i] - heard[i - 1]));
        }
        Console.WriteLine($"CLICKS begin, stop and one lost in a tone: largest step {worst / (0.5 * 2 * Math.PI * 200 / Out):0.0} times that of the tone itself");
    }

    static void Gates(float[][] voices)
    {
        Console.WriteLine("OPEN MICROPHONE");
        var random = new Random(5);
        foreach (double noise in new[] { -70.0, -60, -50, -42 })
            foreach (double level in new[] { -20.0, -30, -38, -45 })
            {
                double cut = 0, speech = 0, loudCut = 0, open = 0, quiet = 0;
                foreach (float[] wave in voices)
                {
                    var gate = new Gate();
                    float loud = (float)Math.Pow(10, noise / 20) * 1.732f;
                    float[] Mixed(float[] p) => p.Select(s => s + loud * (float)(random.NextDouble() * 2 - 1)).ToArray();
                    // Ten seconds of the room first.
                    for (int i = 0; i < 500; i++)
                    {
                        bool isOn = gate.Hear(TalkCodec.Decibels(Mixed(new float[Frame]), Frame));
                        if (i <= 100) continue;
                        quiet++;
                        if (isOn) open++;
                    }
                    var talk = Level(Pieces(wave, 48000), level);
                    bool[] sent = talk.Select(p => gate.Hear(TalkCodec.Decibels(Mixed(p), Frame))).ToArray();
                    // What came just before it opened is sent after all.
                    for (int i = Gate.Waits; i < sent.Length; i++) if (sent[i] && !sent[i - 1]) for (int k = 1; k <= Gate.Waits; k++) sent[i - k] = true;
                    for (int i = 0; i < sent.Length; i++)
                    {
                        double own = TalkCodec.Decibels(talk[i], Frame);
                        if (own <= level - 18) continue;
                        speech++;
                        if (sent[i]) continue;
                        cut++;
                        if (own > level - 8) loudCut++;
                    }
                }
                Console.WriteLine($"  room {noise}, voice {level}: {100 * cut / speech:0.0}% of the speech not sent, {100 * loudCut / speech:0.0}% of the loud part, open in silence {100 * open / quiet:0.0}%");
            }
        // Keys: 6 ms of noise that dies away, two a second.
        foreach (double peak in new[] { -6.0, -20, -30 })
        {
            var wave = new float[48000 * 20];
            for (int i = 0; i < wave.Length; i++) wave[i] = 0.0008f * (float)(random.NextDouble() * 2 - 1);
            for (double t = 1; t < 19; t += 0.5 + random.NextDouble() * 0.1) for (int i = 0; i < 960; i++) wave[(int)(t * 48000) + i] += (float)(Math.Pow(10, peak / 20) * Math.Exp(-i / 200.0) * (random.NextDouble() * 2 - 1));
            var gate = new Gate();
            var pieces = Pieces(wave, 48000);
            Console.WriteLine($"  keyboard, clicks of {peak} dB, two a second: sent {100.0 * pieces.Count(p => gate.Hear(TalkCodec.Decibels(p, Frame))) / pieces.Count:0}% of the time");
        }
    }

    // As TalkVoice does it.
    static void Levels(float[][] voices)
    {
        Console.WriteLine("LOUDNESS between friends (usual level after the gain of TalkVoice, wanted -19)");
        foreach (double level in new[] { -10.0, -19, -28, -37, -46 })
        {
            var usual = new Ordinary();
            var pieces = Level(Pieces(voices[0], 48000), level);
            float Gain() => Math.Clamp(MathF.Pow(10f, (-19f - usual.Level) / 20f), 1f, 8f);
            var at = new List<string>();
            float before = Gain();
            double jump = 0;
            for (int i = 0; i < 3000; i++)
            {
                usual.Hear(TalkCodec.Decibels(pieces[i % pieces.Count], Frame));
                jump = Math.Max(jump, Math.Abs(Db(Gain() / before)));
                before = Gain();
                if (i is 50 or 250 or 1000 or 2999) at.Add($"{level + Db(Gain()):0} after {i * 0.02:0} s");
            }
            Console.WriteLine($"  microphone at {level}: {string.Join(", ", at)}; largest jump {jump:0.0} dB");
        }
    }

    // As TalkNet.Hear. Before the fixes: Math.Max(was, heard).
    static float Now(float was, float heard) => TalkLoud.Next(was, heard);

    // HunterRules.Voice.
    static float Reach(float loudness) => loudness < 0.12f ? 0f : loudness < 0.5f ? 2f + 4f * Math.Clamp((loudness - 0.25f) / 0.25f, 0f, 1f) : 6f + 6f * Math.Clamp((loudness - 0.5f) / 0.5f, 0f, 1f);

    // Every piece in as TalkNet does it; he listens ten times a second.
    static void Demon(float[][] voices)
    {
        Console.WriteLine("DEMON hears (metres; plan: voice 6, whisper 2)");
        foreach (float[] wave in voices)
        {
            var usual = new Ordinary();
            var pieces = Level(Pieces(wave, 48000), -25);
            void Try(string name, double by, int count)
            {
                float loudness = 0f, gain = (float)Math.Pow(10, by / 20);
                var reach = new List<float>();
                for (int i = 0; i < count; i++)
                {
                    float heard = usual.Hear(TalkCodec.Decibels(pieces[i % pieces.Count].Select(s => s * gain).ToArray(), Frame));
                    loudness = Now(Math.Max(0f, loudness - 0.08f), heard);
                    if (i % 5 == 0) reach.Add(Reach(loudness));
                }
                reach.Sort();
                Console.WriteLine($"  {name}: half of the time {reach[reach.Count / 2]:0.0}, one in ten {reach[reach.Count * 9 / 10]:0.0}, most {reach[^1]:0.0}; level known {usual.Level:0}");
            }
            Try("ordinary, first 3 s", 0, 150);
            Try("ordinary, next 40 s", 0, 2000);
            Try("whisper (-15 dB)", -15, 500);
            Try("shout (+14 dB)", 14, 500);
            Try("whisper for 5 min (-15 dB)", -15, 15000);
            Try("ordinary after that", 0, 1000);
        }
    }

    // Friends close by, each as TalkVoice sends them out, in the middle of the head (0.71 an ear).
    static void Together(float[][] voices)
    {
        Console.WriteLine("TOGETHER (in one ear; above 0 dB the card cuts it)");
        foreach (double level in new[] { -19.0, -30 })
            foreach (float by in new[] { 1f, 2f, 3f })
                foreach (int count in new[] { 1, 2, 3 })
                {
                    var sum = new float[Rate * 25];
                    for (int v = 0; v < count; v++)
                    {
                        float[] wave = Level(Pieces(voices[v % 2], 48000), level).SelectMany(p => p).ToArray();
                        float gain = Math.Clamp(MathF.Pow(10f, (-19f - (float)level) / 20f), 1f, 8f) * by;
                        var limiter = new Limiter(Rate);
                        for (int i = 0; i + Frame <= sum.Length; i += Frame)
                        {
                            float[] part = wave.AsSpan((i + v * 60000) % (wave.Length - Frame), Frame).ToArray();
                            limiter.Pass(part, Frame, gain);
                            for (int k = 0; k < Frame; k++) sum[i + k] += part[k] * 0.7071f;
                        }
                    }
                    Console.WriteLine($"  {count} at {level}, slider {by * 100:0}%: peak {Db(sum.Max(Math.Abs)):0.0} dB, {sum.Count(s => Math.Abs(s) > 1f)} samples cut of {sum.Length}");
                }
    }
}
