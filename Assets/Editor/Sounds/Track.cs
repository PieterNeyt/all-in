using System;
using System.IO;
using UnityEngine;

// A filter that lets one band of a sound through. Low, Band and High come out at once.
public class Filter
{
    float a, b;
    public float Low, Band, High;

    public void Pass(float input, float frequency, float sharpness)
    {
        float g = Mathf.Tan(Mathf.PI * Mathf.Min(frequency, 20000f) / Track.Rate), k = 1f / sharpness, d = 1f / (1f + g * (g + k));
        High = (input - (k + g) * a - b) * d;
        Band = g * High + a;
        Low = g * Band + b;
        a = g * High + Band;
        b = g * Band + Low;
    }
}

// A piece of stereo sound, drawn sample by sample.
public class Track
{
    public const int Rate = 48000;
    public readonly float[] Left, Right;
    public int Length => Left.Length;

    public Track(float seconds)
    {
        Left = new float[Mathf.RoundToInt(seconds * Rate)];
        Right = new float[Left.Length];
    }

    // Side: -1 is left, 1 is right.
    public void Add(float start, float[] sound, float volume, float side = 0f)
    {
        int first = (int)(start * Rate);
        float left = volume * Mathf.Sqrt(0.5f - side * 0.5f) * 1.414f, right = volume * Mathf.Sqrt(0.5f + side * 0.5f) * 1.414f;
        for (int i = Math.Max(0, -first); i < sound.Length && first + i < Length; i++)
        {
            Left[first + i] += sound[i] * left;
            Right[first + i] += sound[i] * right;
        }
    }

    public void Mix(Track other, Func<float, float> volume)
    {
        float now = 0f;
        for (int i = 0; i < Length; i++)
        {
            if (i % 64 == 0) now = volume(i / (float)Rate);
            Left[i] += other.Left[i] * now;
            Right[i] += other.Right[i] * now;
        }
    }

    // A large stone room: echoes on echoes.
    public Track Echo(float length)
    {
        var wet = new Track(Length / (float)Rate);
        foreach (bool isLeft in new[] { true, false })
        {
            float[] from = isLeft ? Left : Right, to = isLeft ? wet.Left : wet.Right;
            foreach (int delay in isLeft ? new[] { 1687, 1931, 2293, 2677 } : new[] { 1723, 2011, 2351, 2609 })
            {
                var line = new float[delay];
                float back = Mathf.Pow(0.001f, delay / (length * Rate)), dull = 0f;
                for (int i = 0, k = 0; i < Length; i++, k = k + 1 == delay ? 0 : k + 1)
                {
                    float heard = line[k];
                    dull += (heard - dull) * 0.45f;
                    line[k] = from[i] * 0.25f + dull * back;
                    to[i] += heard;
                }
            }
            foreach (int delay in new[] { 241, 577 })
            {
                var line = new float[delay];
                for (int i = 0, k = 0; i < Length; i++, k = k + 1 == delay ? 0 : k + 1)
                {
                    float heard = line[k], into = to[i] + heard * 0.6f;
                    line[k] = into;
                    to[i] = heard - into * 0.6f;
                }
            }
        }
        return wet;
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using var file = new BinaryWriter(File.Create(path));
        int size = Length * 4;
        file.Write("RIFF".ToCharArray()); file.Write(36 + size); file.Write("WAVEfmt ".ToCharArray()); file.Write(16);
        file.Write((short)1); file.Write((short)2); file.Write(Rate); file.Write(Rate * 4); file.Write((short)4); file.Write((short)16);
        file.Write("data".ToCharArray()); file.Write(size);
        // Loud peaks bend instead of break.
        for (int i = 0; i < Length; i++)
        {
            file.Write((short)(Bend(Left[i]) * 32000f));
            file.Write((short)(Bend(Right[i]) * 32000f));
        }
    }

    static float Bend(float x) => Mathf.Abs(x) < 0.7f ? x : Mathf.Sign(x) * (0.7f + 0.3f * (float)Math.Tanh((Mathf.Abs(x) - 0.7f) / 0.3f));
}
