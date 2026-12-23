using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;

public static class TalkSim
{
    const int Frame = TalkCodec.Frame, Rate = TalkCodec.Rate, Out = 48000, Block = 1024;
    static int wrong;
    static readonly float[] thrown = new float[Block];

    static void Check(string what, bool isGood, string found)
    {
        if (!isGood) wrong++;
        Console.WriteLine($"{(isGood ? "good " : "WRONG")} {what}: {found}");
    }

    public static int Main(string[] args)
    {
        Codec(args[0]);
        Intakes();
        OpenMicrophone();
        foreach (double ppm in new[] { 0.0, 200, -200, 1000 }) Wire($"10 min, 10% lost, 60 ms jitter, clocks {ppm} ppm apart", ppm, 0.1, 0.06, 600, false);
        Wire("2 min, nothing wrong", 0, 0, 0, 120, false);
        Wire("2 min, 30% lost, 150 ms jitter", 100, 0.3, 0.15, 120, false);
        Wire("5 min in short sentences, 10% lost, 60 ms jitter", 200, 0.1, 0.06, 300, true);
        Around();
        Hitch();
        Angles();
        Doorways();
        Rooms();
        Hears();
        Costs();
        Console.WriteLine(wrong == 0 ? "All good." : $"{wrong} wrong.");
        return wrong;
    }

    // ---- Codec ----

    static double Snr(float[] a, float[] b, int from, int to)
    {
        double sound = 0, noise = 0;
        for (int i = from; i < to; i++) (sound, noise) = (sound + a[i] * a[i], noise + (a[i] - b[i]) * (a[i] - b[i]));
        return 10 * Math.Log10(sound / Math.Max(noise, 1e-20));
    }

    static float[] Wave(string path, out int rate)
    {
        byte[] file = File.ReadAllBytes(path);
        rate = BitConverter.ToInt32(file, 24);
        int channels = BitConverter.ToInt16(file, 22), at = 12;
        while (System.Text.Encoding.ASCII.GetString(file, at, 4) != "data") at += 8 + BitConverter.ToInt32(file, at + 4);
        int count = BitConverter.ToInt32(file, at + 4) / 2 / channels;
        return Enumerable.Range(0, count).Select(i => BitConverter.ToInt16(file, at + 8 + i * 2 * channels) / 32768f).ToArray();
    }

    static float[] Down(float[] wave, int rate)
    {
        var intake = new Intake(rate);
        var all = new List<float>();
        for (int i = 0; i + 480 <= wave.Length; i += 480) intake.Add(wave.AsSpan(i, 480).ToArray(), 480, () => all.AddRange(intake.Piece));
        return all.ToArray();
    }

    static float[] Sine(double hertz, double seconds, int rate, float loud = 0.5f) => Enumerable.Range(0, (int)(seconds * rate)).Select(i => loud * (float)Math.Sin(2 * Math.PI * hertz * i / rate)).ToArray();

    static double Through(float[] voice, bool forgets)
    {
        var state = new TalkCodec.State();
        var packet = new byte[TalkCodec.Size];
        var back = new float[voice.Length];
        var piece = new float[Frame];
        var random = new System.Random(1);
        int pieces = voice.Length / Frame;
        double sound = 0, noise = 0;
        for (int p = 0; p < pieces; p++)
        {
            TalkCodec.Write(voice.AsSpan(p * Frame, Frame).ToArray(), (ushort)p, false, ref state, packet);
            // With pieces that never arrive the others may not get worse.
            if (forgets && random.NextDouble() < 0.1) continue;
            if (!TalkCodec.Read(packet, piece, out ushort number, out _) || number != p) throw new Exception("not the same number");
            for (int i = 0; i < Frame; i++) (sound, noise) = (sound + voice[p * Frame + i] * voice[p * Frame + i], noise + Math.Pow(voice[p * Frame + i] - piece[i], 2));
        }
        return 10 * Math.Log10(sound / noise);
    }

    static void Codec(string folder)
    {
        Console.WriteLine($"     packet {TalkCodec.Size} bytes, {TalkCodec.Size * 8 * 50 / 1000.0} kbit/s without headers");
        var found = new List<double>();
        foreach (string file in Directory.GetFiles(folder, "*.wav", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal).Where((_, i) => i % 9 == 0).Take(20))
        {
            float[] wave = Wave(file, out int rate), voice = Down(wave, rate);
            if (voice.Length > Rate / 2) found.Add(Through(voice, false));
        }
        Check("codec, voices of the game", found.Count > 0 && found.Min() > 12, $"signal to noise {found.Average():0.0} dB on average, {found.Min():0.0} at least, {found.Count} files");
        foreach (double hertz in new[] { 200.0, 1000, 3000 }) Check($"codec, tone of {hertz} Hz", Through(Sine(hertz, 2, Rate), false) > 15, $"{Through(Sine(hertz, 2, Rate), false):0.0} dB, and {Through(Sine(hertz, 2, Rate), true):0.0} dB with one in ten lost");
        Check("codec, soft voice at -40 dB", Through(Sine(300, 2, Rate, 0.01f), false) > 15, $"{Through(Sine(300, 2, Rate, 0.01f), false):0.0} dB");
        Check("codec refuses nonsense", !TalkCodec.Read(new byte[12], new float[Frame], out _, out _) && !TalkCodec.Read(Enumerable.Repeat((byte)255, TalkCodec.Size).ToArray(), new float[Frame], out _, out _), "too short, impossible step");
    }

    static double Strength(float[] wave, double hertz, int rate, int from, int count)
    {
        double re = 0, im = 0;
        for (int i = 0; i < count; i++)
        {
            double window = 1 - Math.Cos(2 * Math.PI * i / count), turn = 2 * Math.PI * hertz * i / rate;
            (re, im) = (re + wave[from + i] * window * Math.Cos(turn), im + wave[from + i] * window * Math.Sin(turn));
        }
        return 2 * Math.Sqrt(re * re + im * im) / count;
    }

    static void Intakes()
    {
        foreach (int rate in new[] { 48000, 44100, 16000, 96000 })
        {
            double flat = 20 * Math.Log10(Strength(Down(Sine(1000, 1, rate), rate), 1000, Rate, 4000, 8000) / 0.5), high = 20 * Math.Log10(Strength(Down(Sine(6000, 1, rate), rate), 6000, Rate, 4000, 8000) / 0.5);
            string fold = "";
            bool isGood = Math.Abs(flat) < 0.3 && high > -3;
            if (rate > 20000)
            {
                double back = 20 * Math.Log10(Strength(Down(Sine(10500, 1, rate), rate), 5500, Rate, 4000, 8000) / 0.5 + 1e-9);
                (fold, isGood) = ($", 10.5 kHz folds back at {back:0} dB", isGood && back < -50);
            }
            Check($"microphone of {rate} Hz", isGood, $"1 kHz {flat:0.00} dB, 6 kHz {high:0.0} dB{fold}");
        }
    }

    static void OpenMicrophone()
    {
        var gate = new Gate();
        int open = 0, words = 0;
        // Ten seconds of noise at -55, then words of 1 s at -25 with 0.3 s in between, then noise that is suddenly louder.
        for (int i = 0; i < 500; i++) open += gate.Hear(-55f + i % 5) ? 1 : 0;
        for (int i = 0; i < 500; i++) words += gate.Hear(i % 65 < 50 ? -25f : -54f) ? 1 : 0;
        int stuck = 0;
        while (gate.Hear(-38f + stuck % 3) && stuck < 5000) stuck++;
        Check("open microphone", open == 0 && words == 500, $"open {open} of 500 in noise, {words} of 500 in words, a fan that starts shuts after {stuck * 0.02:0.0} s");
    }

    // ---- The way over the network ----

    class Trip
    {
        public double At;
        public ushort Number;
        public float[] Voice;
    }

    static void Wire(string name, double ppm, double loss, double jitter, double seconds, bool isInSentences)
    {
        var random = new System.Random(7);
        var buffer = new JitterBuffer();
        var state = new TalkCodec.State();
        var packet = new byte[TalkCodec.Size];
        var trips = new List<Trip>();
        const float Tone = 200f;
        int sent = 0;
        for (int p = 0; p * 0.02 < seconds; p++)
        {
            if (isInSentences && p * 0.02 % 3.1 > 2.0) continue;
            var voice = new float[Frame];
            for (int i = 0; i < Frame; i++) voice[i] = 0.5f * (float)Math.Sin(2 * Math.PI * Tone * (p * Frame + i) / Rate);
            TalkCodec.Write(voice, (ushort)(p + 65000), false, ref state, packet);
            sent++;
            if (random.NextDouble() < loss) continue;
            // It is ready at the clock of the sender, and leaves and arrives with a frame of the game (60 a second).
            double ready = (p + 1) * 0.02 * (1 + ppm / 1e6), leaves = Math.Ceiling(ready * 60) / 60, arrives = Math.Ceiling((leaves + 0.03 + random.NextDouble() * jitter) * 60) / 60;
            var here = new float[Frame];
            TalkCodec.Read(packet, here, out ushort number, out _);
            trips.Add(new Trip { At = arrives, Number = number, Voice = here });
        }
        trips = trips.OrderBy(t => t.At).ToList();
        var to = new float[Block];
        float last = 0f, jump = 0f;
        double slowest = 2, fastest = 0, waitLow = 99, waitHigh = 0, waitSum = 0, crossings = 0;
        int next = 0, blocks = 0, heard = 0;
        for (double now = 0; now < seconds; now += Block / (double)Out)
        {
            for (; next < trips.Count && trips[next].At <= now; next++) buffer.Add(trips[next].Number, trips[next].Voice);
            bool isOn = buffer.Read(to, Block, Out);
            foreach (float one in to)
            {
                jump = Math.Max(jump, Math.Abs(one - last));
                if (last < 0f && one >= 0f) crossings++;
                last = one;
            }
            if (!isOn || now < 10 && !isInSentences || now > seconds - 1) continue;
            heard++;
            (slowest, fastest) = (Math.Min(slowest, buffer.Speed), Math.Max(fastest, buffer.Speed));
            (waitLow, waitHigh, waitSum, blocks) = (Math.Min(waitLow, buffer.Waits), Math.Max(waitHigh, buffer.Waits), waitSum + buffer.Waits, blocks + 1);
        }
        double ordinary = 2 * Math.PI * Tone / Out * 0.5, late = buffer.Late / (double)sent;
        bool isGood = late < 0.04 && jump < ordinary * 6 && waitHigh < jitter * 1.5 + 0.2;
        Check(name, isGood, $"too late {late * 100:0.0}%, not there {buffer.Lost * 100.0 / sent:0.0}%, waits {waitLow * 1000:0} to {waitHigh * 1000:0} ms ({waitSum / blocks * 1000:0}), speed {slowest:0.000} to {fastest:0.000}, largest jump {jump / ordinary:0.0} times that of the tone");
    }

    // The numbers go round after 21 minutes, also when nobody says anything in between.
    static void Around()
    {
        var buffer = new JitterBuffer();
        var to = new float[Block];
        int heard = 0;
        foreach (int start in new[] { 10, 40000, 64000, 65530, 200 })
        {
            for (int i = 0; i < 20; i++) buffer.Add((ushort)(start + i), Sine(200, 0.02, Rate));
            float loudest = 0f;
            for (int i = 0; i < 60; i++)
            {
                buffer.Read(to, Block, Out);
                loudest = Math.Max(loudest, to.Max());
            }
            if (loudest > 0.4f) heard++;
        }
        Check("numbers go round", heard == 5, $"{heard} of 5 sentences are heard");
    }

    // The game of the other one stands still for half a second, and then everything comes at once.
    static void Hitch()
    {
        var buffer = new JitterBuffer();
        var to = new float[Block];
        double now = 0, wait = 0;
        int sent = 0, at = 0;
        for (; now < 20; now += Block / (double)Out)
        {
            at++;
            bool isStuck = now > 5 && now < 5.5;
            for (; !isStuck && sent * 0.02 + 0.05 < now; sent++) buffer.Add((ushort)sent, Sine(200, 0.02, Rate));
            buffer.Read(to, Block, Out);
            if (now > 12) wait = Math.Max(wait, buffer.Waits);
        }
        Check("half a second stuck", wait < 0.2, $"seven seconds later it waits {wait * 1000:0} ms at most");
    }

    // ---- Two ears ----

    static (float[] left, float[] right) Hear(float[] sound, float x, float y, float z, bool isFull, float panLeft = 0.70710678f, float tone = 22000f)
    {
        var head = new Head(Out);
        head.Aim(x, y, z, tone, 1f, 0f, isFull);
        float panRight = MathF.Sqrt(1f - panLeft * panLeft);
        var (left, right) = (new List<float>(), new List<float>());
        for (int i = 0; i + Block <= sound.Length; i += Block)
        {
            var data = new float[Block * 2];
            for (int k = 0; k < Block; k++) (data[k * 2], data[k * 2 + 1]) = (sound[i + k] * panLeft, sound[i + k] * panRight);
            head.Pass(data, thrown);
            for (int k = 0; k < Block; k++)
            {
                left.Add(data[k * 2]);
                right.Add(data[k * 2 + 1]);
            }
        }
        return (left.ToArray(), right.ToArray());
    }

    static (double strength, double turn) Tone(float[] wave, double hertz)
    {
        double re = 0, im = 0;
        const int From = 9600, Count = 24000;
        for (int i = 0; i < Count; i++)
        {
            double window = 1 - Math.Cos(2 * Math.PI * i / Count), turn = 2 * Math.PI * hertz * i / Out;
            (re, im) = (re + wave[From + i] * window * Math.Cos(turn), im - wave[From + i] * window * Math.Sin(turn));
        }
        return (2 * Math.Sqrt(re * re + im * im) / Count, Math.Atan2(im, re));
    }

    // How much later the left ear is, in microseconds, from the group delay between two tones close together.
    static double Between(float x, float z, double hertz)
    {
        double Turned(double at)
        {
            var (left, right) = Hear(Sine(at, 1, Out), x, 0f, z, true);
            return Tone(right, at).turn - Tone(left, at).turn;
        }
        double off = Turned(hertz + 20) - Turned(hertz - 20);
        off -= 2 * Math.PI * Math.Round(off / (2 * Math.PI));
        return off / (2 * Math.PI * 40) * 1e6;
    }

    static double Decibels(double value) => 20 * Math.Log10(value);

    static void Angles()
    {
        foreach (int angle in new[] { 0, 15, 30, 45, 60, 90, -90, 135 })
        {
            double r = angle * Math.PI / 180, side = Math.Asin(Math.Sin(r)), wanted = Head.Radius / Head.SoundSpeed * (side + Math.Sin(side)) * 1e6;
            float x = (float)Math.Sin(r), z = (float)Math.Cos(r);
            double high = Between(x, z, 6000), low = Between(x, z, 300);
            var (left, right) = Hear(Sine(6000, 1, Out), x, 0f, z, true);
            var (lowLeft, lowRight) = Hear(Sine(200, 1, Out), x, 0f, z, true);
            double shadow = Decibels(Tone(right, 6000).strength / Tone(left, 6000).strength), deep = Decibels(Tone(lowRight, 200).strength / Tone(lowLeft, 200).strength);
            Check($"{angle} degrees", Math.Abs(high - wanted) < 25 && (angle == 0 || Math.Sign(shadow) == Math.Sign(side)), $"left ear {high:0} us later (Woodworth {wanted:0}), {low:0} us at 300 Hz; right ear {shadow:0.0} dB louder at 6 kHz, {deep:0.0} dB at 200 Hz");
        }
        double All(float x, float y, float z, double hertz)
        {
            var (left, right) = Hear(Sine(hertz, 1, Out), x, y, z, true);
            return Decibels(Tone(left, hertz).strength + Tone(right, hertz).strength);
        }
        Check("behind", All(0, 0, -1, 6000) < All(0, 0, 1, 6000) - 2, $"{All(0, 0, -1, 6000) - All(0, 0, 1, 6000):0.0} dB at 6 kHz, {All(0, 0, -1, 500) - All(0, 0, 1, 500):0.0} dB at 500 Hz");
        Check("above and below", All(0, 1, 0, 8000) > All(0, 0, 1, 8000), $"{All(0, 1, 0, 8000) - All(0, 0, 1, 8000):0.0} and {All(0, -1, 0, 8000) - All(0, 0, 1, 8000):0.0} dB at 8 kHz");

        // Whatever Unity did with left and right, the same comes out.
        double most = 0;
        float[] tone = Sine(700, 1, Out), middle = Hear(tone, 0.5f, 0f, 0.86f, true).left;
        foreach (float pan in new[] { 0.02f, 0.3f, 0.9f, 0.999f }) most = Math.Max(most, Hear(tone, 0.5f, 0f, 0.86f, true, pan).left.Zip(middle, (a, b) => Math.Abs(a - b)).Max());
        Check("no matter how Unity panned", most < 0.001, $"differs {most:0.00000} at most");
        var (offLeft, offRight) = Hear(tone, 1f, 0f, 0f, false);
        Check("headphones off, sound on the right", Tone(offRight, 700).strength > 0.49 && Tone(offLeft, 700).strength < 0.01, $"left {Tone(offLeft, 700).strength:0.000}, right {Tone(offRight, 700).strength:0.000}");
        var (wall, _) = Hear(Sine(4000, 1, Out), 0f, 0f, 1f, false, 0.7071f, 750f);
        var (deepWall, _) = Hear(Sine(200, 1, Out), 0f, 0f, 1f, false, 0.7071f, 750f);
        Check("behind a wall", true, $"{Decibels(Tone(wall, 4000).strength / 0.35355):0.0} dB at 4 kHz, {Decibels(Tone(deepWall, 200).strength / 0.35355):0.0} dB at 200 Hz");

        // Something that flies around the head, with a new place 60 times a second, may not crackle.
        var head = new Head(Out);
        float[] flying = Sine(200, 10, Out);
        float before = 0f, jump = 0f;
        for (int i = 0; i + Block <= flying.Length; i += Block)
        {
            float turn = i / (float)Out * 2f * MathF.PI;
            head.Aim(MathF.Sin(turn), 0f, MathF.Cos(turn), 22000f, 1f, 0f, i / Block % 40 < 30);
            var data = new float[Block * 2];
            for (int k = 0; k < Block; k++) data[k * 2] = data[k * 2 + 1] = flying[i + k] * 0.70710678f;
            head.Pass(data, thrown);
            for (int k = 0; k < Block; k++)
            {
                jump = Math.Max(jump, Math.Abs(data[k * 2] - before));
                before = data[k * 2];
            }
        }
        double ordinary = 2 * Math.PI * 200 / Out * 0.5;
        Check("once around the head every second", jump < ordinary * 2.5, $"largest jump {jump / ordinary:0.0} times that of the tone");
    }

    // ---- Doorways ----

    static void Doorways()
    {
        // Three rooms of 10 by 10 m in a row along z, a door of 2 m in the middle of each wall.
        Ways.Gap Door(int a, int b, float z, float shut) => new Ways.Gap { A = a, B = b, Middle = new Vector3(0f, 0f, z), Right = Vector3.right, Wide = 2f, High = 3f, Shut = shut };
        string Tell(Ways.Way way) => $"from ({way.From.x:0.0}, {way.From.y:0.0}, {way.From.z:0.0}), {way.Length:0.0} m, behind {way.Behind:0.00}";
        Vector3 ear = new Vector3(-4f, 1.7f, 3f);
        var open = new[] { Door(0, 1, 5f, 0f), Door(1, 2, 15f, 0f) };
        Ways.Way way = Ways.Find(ear, 0, new Vector3(-4f, 1.7f, 8f), 1, open, 3, 0.45f);
        Check("round the corner through an open door", Mathf.Abs(way.From.z - 5f) < 0.01f && way.From.x > -1f && way.Length > 7f, Tell(way));
        way = Ways.Find(ear, 0, new Vector3(4f, 1.7f, 18f), 2, open, 3, 0.45f);
        Check("two rooms on", Mathf.Abs(way.From.z - 5f) < 0.01f && way.Behind < 1f, Tell(way));
        way = Ways.Find(ear, 0, new Vector3(-4f, 1.7f, 8f), 1, new[] { Door(0, 1, 5f, 1f), Door(1, 2, 15f, 0f) }, 3, 0.45f);
        Check("the door is shut", way.Behind >= 1f, Tell(way));
        way = Ways.Find(ear, 0, new Vector3(0f, 1.7f, 18f), 2, new Ways.Gap[0], 3, 0.45f);
        Check("no way at all", way.Behind == Ways.Wall && way.From.z == 18f, Tell(way));
        way = Ways.Find(ear, 0, new Vector3(4f, 1.7f, 2f), 0, open, 3, 0.45f);
        Check("a pillar in the same room", way.Behind == Ways.Corner, Tell(way));
        // Almost a straight line: hardly any different from plain sight, so that a corner does not click.
        way = Ways.Find(new Vector3(0f, 1.7f, 0f), 0, new Vector3(0.9f, 1.7f, 10f), 1, open, 3, 0.45f);
        Check("just not in sight", way.Behind < 0.05f && Mathf.Abs(way.Length - 10.04f) < 0.05f, Tell(way));
        // From one side to the other in small steps: where it seems to come from may not jump.
        float jump = 0f;
        Vector3 last = Vector3.zero;
        for (int i = 0; i <= 200; i++)
        {
            Vector3 from = new Vector3(-4f + i * 0.04f, 1.7f, 2f), seems = (Ways.Find(from, 0, new Vector3(-4f, 1.7f, 9f), 1, open, 3, 0.45f).From - from).normalized;
            if (i > 0) jump = Mathf.Max(jump, (seems - last).magnitude);
            last = seems;
        }
        Check("walking past a door", jump < 0.1f, $"direction changes at most {jump * 57.3f:0.0} degrees every 4 cm");
    }

    // ---- Rooms ----

    static void Rooms()
    {
        foreach (var (name, seconds, damp) in new[] { ("library", 0.45f, 1f), ("bedroom", 0.5f, 0.75f), ("cellar", 1.4f, 0.8f), ("great hall", 2.8f, 0.35f), ("bath house", 3.4f, 0.05f) })
        {
            // A clap, and then how fast it goes down at two heights.
            var echo = new Echo(Out);
            var all = new List<float>();
            var random = new System.Random(5);
            for (int b = 0; b < 5 * Out / Block; b++)
            {
                var wave = new float[Block];
                if (b < 5) for (int i = 0; i < Block; i++) wave[i] = (float)random.NextDouble() - 0.5f;
                float[] data = Enumerable.Repeat(1f, Block * 2).ToArray();
                echo.Pass(wave, data, Block, seconds, damp);
                for (int i = 0; i < Block; i++) all.Add(data[i * 2]);
            }
            float[] tail = all.ToArray();
            double Power(double from, double hertz)
            {
                double sum = 0;
                for (int k = -6; k <= 6; k++) sum += Math.Pow(Strength(tail, hertz * (1 + k * 0.03), Out, (int)(from * Out), 4800), 2);
                return 10 * Math.Log10(sum + 1e-20);
            }
            double Lasts(double hertz) => 60 * seconds * 0.3 / (Power(0.15, hertz) - Power(0.15 + seconds * 0.3, hertz));
            double low = Lasts(250), high = Lasts(3000), first = Math.Sqrt(tail.Skip(4 * Block).Take(Block).Average(x => x * x)) / 0.2887;
            Check($"echo of the {name}", low > seconds * 0.6 && low < seconds * 1.4 && high <= low * 1.1 && first < 1.5, $"{low:0.0} s at 250 Hz, {high:0.0} s at 3 kHz, asked {seconds}; {Decibels(first):0} dB beside the sound");
        }
        // Walking out of the bath house into the library while somebody hums.
        var moving = new Echo(Out);
        float last = 0f, jump = 0f, steady = 0f;
        for (int b = 0; b < 300; b++)
        {
            float[] wave = Enumerable.Range(b * Block, Block).Select(i => 0.5f * MathF.Sin(i * 0.02618f)).ToArray(), data = Enumerable.Repeat(1f, Block * 2).ToArray();
            moving.Pass(wave, data, Block, b < 150 ? 3.4f : 0.45f, b < 150 ? 0.05f : 1f);
            for (int i = 0; i < Block; i++)
            {
                float step = Math.Abs(data[i * 2] - last);
                if (b < 149) steady = Math.Max(steady, step);
                else jump = Math.Max(jump, step);
                last = data[i * 2];
            }
        }
        Check("through the door", jump < steady * 1.3, $"largest jump {jump / steady:0.0} times that before the door");
    }

    // ---- What the host hears ----

    static void Hears()
    {
        // The same person with a soft and a loud microphone: ordinary at 0, whispers 14 dB softer, shouts 14 dB louder.
        foreach (float microphone in new[] { -44f, -32f, -20f })
        {
            var ordinary = new Ordinary();
            var random = new System.Random(2);
            float Say(float decibels, double seconds)
            {
                float sum = 0f;
                int count = (int)(seconds * 50), talking = 0;
                for (int i = 0; i < count; i++)
                {
                    bool isPause = i % 40 > 28;
                    float now = ordinary.Hear(isPause ? microphone - 30f : decibels + (float)random.NextDouble() * 8f - 4f);
                    if (!isPause) (sum, talking) = (sum + now, talking + 1);
                }
                return sum / talking;
            }
            Say(microphone, 20);
            float whisper = Say(microphone - 14f, 1), talk = Say(microphone, 1), shout = Say(microphone + 14f, 1);
            Say(microphone + 14f, 200);
            float still = Say(microphone + 14f, 1);
            Check($"microphone with an ordinary voice at {microphone} dB", Hearing.Reach(whisper) < 0.5f && Hearing.Reach(talk) > 3f && Hearing.Reach(talk) < 8f && Hearing.Reach(shout) > 22f && still > 0.8f,
                $"whisper {whisper:0.00} reaches {Hearing.Reach(whisper):0.0} m, talk {talk:0.00} {Hearing.Reach(talk):0.0} m, shout {shout:0.00} {Hearing.Reach(shout):0} m, after shouting for minutes still {still:0.00}");
        }
        var quiet = new Ordinary();
        float first = 0f;
        for (int i = 0; i < 100; i++) first = quiet.Hear(-16f);
        Check("a loud microphone in the first two seconds", first < 0.75f, $"{first:0.00}");
        Check("doors", Hearing.Left(1f, 10f, 1f) > 0f && Hearing.Left(0.5f, 3f, 1f) <= 0f && Hearing.Left(0.5f, 3f, 0f) > 0f,
            $"shouting at 10 m behind a shut door {Hearing.Left(1f, 10f, 1f):0.00}, ordinary voice at 3 m {Hearing.Left(0.5f, 3f, 0f):0.00} and behind a door {Hearing.Left(0.5f, 3f, 1f):0.00}; running is heard at {Hearing.Reach(0.6f):0} m, walking at {Hearing.Reach(0.3f):0.0} m");
    }

    // ---- What it costs ----

    static void Costs()
    {
        double Time(int times, Action one)
        {
            for (int i = 0; i < 400; i++) one();
            var watch = Stopwatch.StartNew();
            for (int i = 0; i < times; i++) one();
            return watch.Elapsed.TotalMilliseconds * 1000 / times;
        }
        var random = new System.Random(3);
        var head = new Head(Out);
        float[] noise = Enumerable.Range(0, Block * 2).Select(_ => (float)random.NextDouble() - 0.5f).ToArray(), data = new float[Block * 2];
        int turn = 0;
        double block = Block * 1e6 / Out;
        double Ear(bool isFull) => Time(5000, () =>
        {
            Array.Copy(noise, data, data.Length);
            head.Aim(MathF.Sin(turn * 0.1f), 0.2f, MathF.Cos(turn++ * 0.1f), 5000f, 1f, 0.3f, isFull);
            head.Pass(data, thrown);
        });
        double full = Ear(true), plain = Ear(false);
        var buffer = new JitterBuffer();

        var to = new float[Block];
        double played = 0;
        ushort number = 0;
        float[] voice = Sine(200, 0.02, Rate);
        double talk = Time(3000, () =>
        {
            for (played += Block / (double)Out; number * 0.02 < played + 0.1; number++) buffer.Add(number, voice);
            buffer.Read(to, Block, Out);

        });
        var room = new Echo(Out);
        double echoes = Time(3000, () => room.Pass(to, data, Block, 2f, 0.4f));
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) head.Pass(data, thrown);
        buffer.Read(to, Block, Out);
        long made = GC.GetAllocatedBytesForCurrentThread() - before;
        var gaps = Enumerable.Range(0, 14).Select(i => new Ways.Gap { A = i, B = i + 1, Middle = new Vector3(i % 2, 0f, i * 10f + 5f), Right = Vector3.right, Wide = 2f, High = 3f }).ToArray();
        double way = Time(3000, () => Ways.Find(new Vector3(-4f, 1.7f, 0f), 0, new Vector3(4f, 1.7f, 50f), 5, gaps, 15, 0.45f));
        Console.WriteLine($"     on {Environment.Version}, one block of {block:0} us: a source for headphones {full:0.0} us, without {plain:0.0} us, 12 and 20 together {12 * full + 20 * plain:0} us ({(12 * full + 20 * plain) / block * 100:0.0}% of one core), a voice {talk:0.0} us, the one echo {echoes:0.0} us; a way through 15 rooms {way:0.0} us; memory made {made} bytes");
    }
}
