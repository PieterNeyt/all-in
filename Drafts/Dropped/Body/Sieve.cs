using UnityEngine;

// Lets one band of a sound through while it plays. Tune is slow: once per few samples is enough.
public struct Sieve
{
    float g, k, d, a, b;
    public float Low, Band, High;

    public void Tune(float frequency, float sharpness, float rate)
    {
        g = Mathf.Tan(Mathf.PI * Mathf.Min(frequency, rate * 0.42f) / rate);
        k = 1f / sharpness;
        d = 1f / (1f + g * (g + k));
    }

    public void Pass(float input)
    {
        // Numbers that sink towards nothing are very slow to calculate with.
        input += 1e-15f;
        High = (input - (k + g) * a - b) * d;
        Band = g * High + a;
        Low = g * Band + b;
        a = g * High + Band;
        b = g * Band + Low;
    }
}
