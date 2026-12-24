using System;

// Everything about the voice that is only counting: no Unity in here, so TalkSim can try it.
// A voice is 16000 numbers a second in pieces of 20 ms.
public static class TalkCodec
{
    public const int Rate = 16000, Frame = 320;
    // Number of the piece (2), where the wave is (2), how big its steps are (1), and then 4 bits for every sample.
    public const int Size = 5 + Frame / 2;
    const int Private = 128;

    static readonly int[] Steps =
    {
        7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209, 230, 253, 279, 307, 337, 371, 408, 449,
        494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493,
        10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767
    };
    static readonly int[] Grows = { -1, -1, -1, -1, 2, 4, 6, 8 };

    // IMA ADPCM. The state goes in front of every piece, so each can be read without the one before.
    public struct State
    {
        public int Wave, Step;
    }

    static int Clamp(int v, int low, int high) => v < low ? low : v > high ? high : v;

    static void Follow(ref State state, int code)
    {
        int step = Steps[state.Step], change = step >> 3;
        if ((code & 4) != 0) change += step;
        if ((code & 2) != 0) change += step >> 1;
        if ((code & 1) != 0) change += step >> 2;
        state.Wave = Clamp(state.Wave + ((code & 8) != 0 ? -change : change), -32768, 32767);
        state.Step = Clamp(state.Step + Grows[code & 7], 0, Steps.Length - 1);
    }

    static int Code(ref State state, int sample)
    {
        int off = sample - state.Wave, step = Steps[state.Step], code = 0;
        if (off < 0) (code, off) = (8, -off);
        if (off >= step) (code, off) = (code | 4, off - step);
        if (off >= step >> 1) (code, off) = (code | 2, off - (step >> 1));
        if (off >= step >> 2) code |= 1;
        Follow(ref state, code);
        return code;
    }

    // Private: the other computer may play it, but the host of the castle may not hear it.
    public static void Write(float[] voice, ushort number, bool isPrivate, ref State state, byte[] packet)
    {
        (packet[0], packet[1], packet[2], packet[3], packet[4]) = ((byte)number, (byte)(number >> 8), (byte)state.Wave, (byte)(state.Wave >> 8), (byte)(state.Step | (isPrivate ? Private : 0)));
        for (int i = 0; i < Frame; i += 2)
        {
            int first = Code(ref state, Whole(voice[i])), second = Code(ref state, Whole(voice[i + 1]));
            packet[5 + i / 2] = (byte)(first | second << 4);
        }
    }

    static int Whole(float sample) => Clamp((int)MathF.Round(sample * 32767f), -32768, 32767);

    // False for something that cannot be a piece of voice.
    public static bool Read(byte[] packet, float[] voice, out ushort number, out bool isPrivate)
    {
        (number, isPrivate) = (0, false);
        if (packet.Length != Size || (packet[4] & ~Private) >= Steps.Length) return false;
        isPrivate = (packet[4] & Private) != 0;
        number = (ushort)(packet[0] | packet[1] << 8);
        var state = new State { Wave = (short)(packet[2] | packet[3] << 8), Step = packet[4] & ~Private };
        for (int i = 0; i < Frame; i += 2)
        {
            int both = packet[5 + i / 2];
            Follow(ref state, both & 15);
            voice[i] = state.Wave / 32768f;
            Follow(ref state, both >> 4);
            voice[i + 1] = state.Wave / 32768f;
        }
        return true;
    }

    public static float Decibels(float[] voice, int count)
    {
        float sum = 0f;
        for (int i = 0; i < count; i++) sum += voice[i] * voice[i];
        return 10f * MathF.Log10(sum / count + 1e-10f);
    }

    // From 0 for a whisper to 1 for a shout.
    public static float Loudness(float decibels) => Math.Clamp((decibels + 48f) / 36f, 0f, 1f);
}

// Reads a wave between its samples: a short piece of sinc for each of 64 places in between.
public class Sinc
{
    const int Places = 64;

    public readonly int Half;
    readonly float[] table;

    // Cutoff as a share of the rate that is read, below 0.5.
    public Sinc(double cutoff, int half)
    {
        Half = half;
        int taps = half * 2;
        table = new float[(Places + 1) * taps];
        for (int p = 0; p <= Places; p++)
        {
            double all = 0;
            for (int k = 0; k < taps; k++)
            {
                double x = k - half + 1 - p / (double)Places, turn = 2 * Math.PI * cutoff * x, window = Math.Cos(Math.PI * x / taps);
                double value = (Math.Abs(turn) < 1e-9 ? 1 : Math.Sin(turn) / turn) * window * window;
                table[p * taps + k] = (float)value;
                all += value;
            }
            for (int k = 0; k < taps; k++) table[p * taps + k] /= (float)all;
        }
    }

    // The ring goes round; whole is a place in it that may be beyond its end.
    public float At(float[] ring, long whole, float part)
    {
        // Part can be rounded up to exactly 1.
        int taps = Half * 2, place = Math.Min((int)(part * Places), Places - 1), row = place * taps;
        float share = part * Places - place, sum = 0f;
        int i = (int)((whole - Half + 1 + ring.Length) % ring.Length);
        for (int k = 0; k < taps; k++)
        {
            sum += ring[i] * (table[row + k] + (table[row + taps + k] - table[row + k]) * share);
            if (++i == ring.Length) i = 0;
        }
        return sum;
    }
}

// The wave of the microphone, at whatever rate it has, to pieces of 20 ms.
public class Intake
{
    readonly Sinc sinc;
    readonly float[] ring = new float[8192];
    readonly double step;
    long written;
    double at;
    float before, high;

    public readonly float[] Piece = new float[TalkCodec.Frame];
    int filled;

    public Intake(int rate)
    {
        step = rate / (double)TalkCodec.Rate;
        double cutoff = 0.46 * Math.Min(1.0, TalkCodec.Rate / (double)rate);
        sinc = new Sinc(cutoff, (int)Math.Ceiling(8 * Math.Max(1.0, step)));
    }

    // At most 4096 at once. Whole is called for every full piece.
    public void Add(float[] wave, int count, Action whole)
    {
        for (int i = 0; i < count; i++) ring[written++ % ring.Length] = wave[i];
        while ((long)at + sinc.Half + 1 < written)
        {
            float now = sinc.At(ring, (long)at, (float)(at - (long)at));
            at += step;
            // Below 75 Hz there is only rumble.
            high = 0.97f * (high + now - before);
            before = now;
            Piece[filled++] = high;
            if (filled < Piece.Length) continue;
            filled = 0;
            whole();
        }
    }
}

// Open microphone: a voice is what stands out above the noise of the room, and it stays open between two words.
public class Gate
{
    const float Above = 10f, Softest = -52f, Rises = 2f, Holds = 0.4f;
    const float Seconds = TalkCodec.Frame / (float)TalkCodec.Rate;
    // Pieces before it opens: a key of the keyboard is over by then. Talk sends them after all.
    public const int Waits = 3;

    float noise = -50f, left;
    int loud;

    public bool Hear(float decibels)
    {
        // The noise is the softest that was heard lately.
        noise = Math.Max(-80f, Math.Min(noise + Rises * Seconds, decibels));
        loud = decibels > Math.Max(noise + Above, Softest) ? loud + 1 : 0;
        left = loud >= Waits || loud > 0 && left > 0f ? Holds : left - Seconds;
        return left > 0f;
    }
}

// Puts the pieces that arrive in order and plays them at an even pace. Add on the main thread, Read on the audio thread.
public class JitterBuffer
{
    const int Slots = 64, Frame = TalkCodec.Frame, Heard = 128, Enough = 25;
    // The latest pieces must still be this much in time. One in forty may miss.
    const double Safety = 200, First = 1280, Shortest = 480, Longest = 4000;
    const double TooLate = 1600;
    const int GivesUp = 8, FadesIn = 80, Row = 8;

    readonly object door = new object();
    readonly Sinc sinc = new Sinc(0.47, 8);
    readonly float[] ring = new float[Slots * Frame];
    readonly long[] held = new long[Slots];
    readonly double[] leads = new double[Heard], sorted = new double[Heard];
    int count, missing;
    long newest = -1, prepared, begins;
    // Where it plays, in samples of the sender, and how far it was hurried in all.
    double at, hurried, speed = 1, spread = First - Safety;
    bool isOn, wasReal, isJump;
    float last, seam;
    volatile float level;

    public int Lost { get; private set; }
    public int Late { get; private set; }
    public double Speed => speed;
    // Seconds between the newest that is here and what is heard.
    public double Waits => (newest * Frame + Frame - at) / TalkCodec.Rate;
    // How loud it is at this moment, 0 to 1.
    public float Level => level;

    public JitterBuffer()
    {
        Array.Fill(held, -1);
    }

    public void Add(ushort number, float[] voice)
    {
        lock (door)
        {
            int ahead = newest < 0 ? 1 : (short)(number - (ushort)newest);
            // After a very long silence the numbers have gone round.
            if (!isOn && ahead <= -Slots) ahead += 65536;
            long n = newest < 0 ? number : newest + ahead;
            if (!isOn)
            {
                if (ahead <= 0) return;
                Start(n);
            }
            else if (n * Frame - at > (Slots - 6) * Frame) Start(n);
            Pace(n * Frame - at);
            newest = Math.Max(newest, n);
            if (n < prepared)
            {
                Late++;
                return;
            }
            int slot = (int)(n % Slots);
            Array.Copy(voice, 0, ring, slot * Frame, Frame);
            held[slot] = n;
        }
    }

    void Start(long n)
    {
        at = n * Frame - Math.Clamp(Safety + spread, Shortest, Longest);
        prepared = (long)Math.Floor((at - sinc.Half) / Frame);
        (isOn, wasReal, isJump, missing, count, speed, hurried) = (true, false, true, 0, 0, 1, 0);
        // What was played before may not sound through.
        Array.Clear(ring, 0, ring.Length);
        Array.Fill(held, -1);
        begins = n;
    }

    // Both computers have their own clock and the way between them is never the same. All that counts is how much in time
    // the latest pieces are: too much and it plays a little faster, too little and a little slower.
    void Pace(double lead)
    {
        leads[count++ % Heard] = lead + hurried;
        int known = Math.Min(count, Heard);
        Array.Copy(leads, sorted, known);
        Array.Sort(sorted, 0, known);
        double low = sorted[known / 40] - hurried, soonest = lead;
        for (int i = 1; i < Math.Min(known, Row); i++) soonest = Math.Min(soonest, leads[(count - 1 - i) % Heard] - hurried);
        // A whole row far too early: one of the two games stood still, and this is what was left waiting.
        if (known >= Row && soonest > Safety + spread + TooLate)
        {
            double over = Math.Floor((soonest - Safety - spread) / Frame) * Frame;
            (at, hurried, speed, isJump, count) = (at + over, hurried + over, 1, true, 0);
            return;
        }
        if (known >= Enough) spread = sorted[known * 7 / 8] - hurried - low;
        // After somebody stood still for a moment everything comes at once: over it, rather than late for minutes.
        if (known >= Enough && low > Safety + TooLate)
        {
            double over = Math.Floor((low - Safety) / Frame) * Frame;
            (at, hurried, low, isJump) = (at + over, hurried + over, low - over, true);
        }
        speed = known < Enough && low > Safety ? 1 : 1 + Math.Clamp((low - Safety) / TalkCodec.Rate * 0.3, -0.03, 0.02);
    }

    // Nobody reads it now: what waits here is old by the time somebody does.
    public void Stop()
    {
        lock (door) (isOn, last, level) = (false, 0f, 0f);
    }

    // Rate is that of the speakers. False when there is nothing to hear.
    public bool Read(float[] to, int length, int rate)
    {
        lock (door)
        {
            int i = 0;
            float sum = 0f;
            double even = TalkCodec.Rate / (double)rate;
            for (; i < length && isOn; i++)
            {
                long whole = (long)Math.Floor(at);
                while (isOn && (whole + sinc.Half + 1) >= prepared * Frame) Prepare(prepared++);
                float now = whole < sinc.Half ? 0f : sinc.At(ring, whole, (float)(at - whole));
                // From where it was to where it is now, so that a jump does not click.
                if (isJump) (isJump, seam) = (false, last - now);
                to[i] = last = now += seam;
                seam *= 0.995f;
                sum += now * now;
                at += even * speed;
                hurried += even * (speed - 1);
            }
            if (!isOn) last = 0f;
            Array.Clear(to, i, length - i);
            level = TalkCodec.Loudness(10f * MathF.Log10(sum / length + 1e-10f));
            return i > 0;
        }
    }

    void Prepare(long n)
    {
        int slot = (int)(((n % Slots) + Slots) % Slots), from = slot * Frame;
        if (n >= 0 && held[slot] == n)
        {
            if (!wasReal) for (int i = 0; i < FadesIn; i++) ring[from + i] *= i / (float)FadesIn;
            (wasReal, missing) = (true, 0);
            return;
        }
        if (n >= begins && n < newest) Lost++;
        // A lost piece: the last one backwards and away, so that nothing jumps.
        for (int i = 0; i < Frame; i++)
        {
            float left = 1f - (i + 1) / (float)Frame;
            ring[from + i] = wasReal ? ring[(from - 1 - i + ring.Length) % ring.Length] * left * left : 0f;
        }
        wasReal = false;
        if (n > newest && ++missing >= GivesUp) isOn = false;
    }
}
