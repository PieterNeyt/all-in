using System;
using UnityEngine;

// When which layer of the music of a trip is heard, and how it slides. Only by the time, without the scene.
public static class TripTune
{
    // Seconds: of every layer, and of a heartbeat, the beat of the green one.
    public const float Loop = 28.8f, GreenBeat = 0.9f;
    public const int Layers = 4;
    // How long a layer comes, and the music makes place for that of the castle again.
    public const float Comes = 2.5f, Returns = 4f;
    // The castle sinks in the first silence. Before the finale there is one more, as long as TripSounds has it.
    const float Sinks = 5f, Hushed = 1.5f, Back = 6.4f;
    const float Sinking = 0.16f, Wobbles = 0.05f, WobblesEvery = 2.7f, Late = 45f;

    // By TripKind and by layer.
    public static readonly string[][] Names =
    {
        new[] { "Trip green strings", "Trip green drips", "Trip green song", "Trip green choir" },
        new[] { "Trip blue box", "Trip blue celesta", "Trip blue glass", "Trip blue choir" },
        new[] { "Trip red organ", "Trip red tune", "Trip red limp", "Trip red crowd" },
    };

    static float Soft(float from, float lasts, float at) => Mathf.SmoothStep(0f, 1f, (at - from) / lasts);

    // Begins: of every act, and last of the ending.
    public static float Loud(int layer, float at, float[] begins, bool hasFinale)
    {
        float ending = begins[begins.Length - 1], returns = Going(at, ending, hasFinale);
        bool isPeak = layer == Layers - 1;
        if (hasFinale && at >= ending) return Soft(ending + Back, Comes, at) * Mathf.Cos(returns * Mathf.PI / 2f);
        if (isPeak || layer >= begins.Length - 1) return 0f;
        return Soft(begins[layer], Comes, at) * (hasFinale ? 1f - Soft(ending - Hushed, Hushed, at) : Mathf.Cos(returns * Mathf.PI / 2f));
    }

    // Of the music of the castle.
    public static float Castle(float at, float ending, bool hasFinale) => at < TripRules.Quiet ? 1f - Soft(TripRules.Quiet - Sinks, Sinks, at) : Mathf.Sin(Going(at, ending, hasFinale) * Mathf.PI / 2f);

    static float Going(float at, float ending, bool hasFinale) => Mathf.InverseLerp(0f, Returns, at - (hasFinale ? ending + TripRules.FinaleLong - Returns : ending));

    // The blue one runs down, the red one is wound by somebody who can no longer stand.
    public static float Pitch(TripKind kind, float at)
    {
        float gone = Mathf.Clamp01((at - TripRules.Quiet) / Late);
        return kind switch
        {
            TripKind.Blue => 1f - Sinking * gone,
            TripKind.Red => 1f + Wobbles * gone * Mathf.Sin(2f * Mathf.PI * at / WobblesEvery) - 0.04f * gone,
            _ => 1f,
        };
    }
}
