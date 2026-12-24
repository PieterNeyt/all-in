using System;
using UnityEngine;

// The night is over and nobody goes anywhere: in the bedroom the moon sinks, there is a grey day for a moment, the candle burns down and is lit again. Then it is the next evening.
// The clock of the night stands still meanwhile. Whoever opens the door before that has the evening at once.
public class Evenings
{
    // In seconds.
    const float Long = 9f;
    static readonly Color Day = new Color(1f, 0.8f, 0.68f);

    readonly RoomLight bounced;
    readonly Light moon, candle;
    readonly float moonFull, candleFull;
    readonly Color moonColor;
    NightPhase before;
    float at = 1f;

    public Evenings(Room bedroom)
    {
        bounced = bedroom.GetComponent<RoomLight>();
        (moon, candle) = (Array.Find(bedroom.Lamps, l => l.name == "Moon"), Array.Find(bedroom.Lamps, l => l.name == "Candle"));
        if (moon == null || candle == null) throw new InvalidOperationException("The bedroom has no Moon or no Candle.");
        (moonFull, moonColor, candleFull) = (moon.intensity, moon.color, candle.intensity);
    }

    static float Go(float from, float to, float at) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, at));

    public void Show(float delta, bool isIn)
    {
        NightPhase now = Night.Now.State.Phase;
        // A kept game begins in the evening already.
        if (now == NightPhase.Home && before is NightPhase.Out or NightPhase.Demon && isIn) at = 0f;
        before = now;
        if (at >= 1f) return;
        at = now == NightPhase.Home ? Mathf.Min(1f, at + delta / Long) : 1f;
        float night = 1f - Go(0f, 0.28f, at) + Go(0.78f, 1f, at), day = Go(0.25f, 0.45f, at) * (1f - Go(0.55f, 0.8f, at));
        moon.color = Color.Lerp(moonColor, Day, Go(0.24f, 0.3f, at) * (1f - Go(0.76f, 0.82f, at)));
        moon.intensity = moonFull * Mathf.Max(night, 1.25f * day);
        // Lower and lower, out, and a new one.
        candle.intensity = candleFull * Mathf.Max(1f - 0.95f * Go(0.05f, 0.7f, at) - 0.05f * Go(0.7f, 0.72f, at), Go(0.82f, 0.88f, at));
        bounced.Power = 1f - 0.45f * Go(0f, 0.25f, at) * (1f - Go(0.3f, 0.45f, at)) - 0.55f * Go(0.55f, 0.75f, at) * (1f - Go(0.82f, 1f, at));
    }
}
