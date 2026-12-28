using System;
using UnityEngine;

// What sounds when on the last day: which piece begins on which bar, how loud every layer is, and how fast it goes. Without the scene; LastDayMusic plays it.
public class LastDayScore
{
    // Seconds: until what is asked for can begin, a layer that comes, the old piece below the new one, and when the day begins again or it is all over.
    const float Soon = 0.3f, Comes = 2.5f, Leaves = 1.4f, Breaks = 0.5f, Ends = 0.06f;
    // Of the speed, in a second.
    const float Hurries = 0.06f;

    readonly float bursts;
    readonly float[] pieces = new float[LastDayTune.Names.Length];
    readonly float[][] layers = Array.ConvertAll(LastDayTune.Names, names => new float[names.Length]);
    float leaves = Breaks;

    public EndPhase Phase { get; private set; }
    // When that piece begins, on the clock that Step gets.
    public double Starts { get; private set; }
    public float Pitch { get; private set; } = 1f;

    public LastDayScore(float bursts) => this.bursts = bursts;

    public float Loud(EndPhase phase, int layer) => pieces[(int)phase] * layers[(int)phase][layer];

    // Done is how much of the road is behind everybody, near how close he is, both from 0 to 1. True when another piece has to be set ready.
    public bool Step(double now, float delta, EndStage stage, float since, float done, float near, bool isLast)
    {
        // Asked a little earlier, so that the blow falls exactly when the clock flies open.
        EndPhase wanted = LastDayTune.PhaseOf(stage, since + Soon, bursts);
        bool isOther = wanted != Phase;
        if (isOther) Go(wanted, now, stage, since);
        bool hasBegun = now >= Starts;
        if (hasBegun) Pitch = Mathf.MoveTowards(Pitch, LastDayTune.Pitch(Phase, near, isLast), delta * Hurries);
        for (int p = 1; p < pieces.Length; p++)
        {
            if (p != (int)Phase)
            {
                if (hasBegun) pieces[p] = Mathf.MoveTowards(pieces[p], 0f, delta / leaves);
                continue;
            }
            // On its bar it is there at once.
            pieces[p] = 1f;
            for (int i = 0; i < layers[p].Length; i++) layers[p][i] = Mathf.MoveTowards(layers[p][i], LastDayTune.Loud(Phase, i, done, near, isLast), delta / Comes);
        }
        return isOther;
    }

    void Go(EndPhase next, double now, EndStage stage, float since)
    {
        double bar = LastDayTune.Bar(Phase);
        Starts = next switch
        {
            EndPhase.None => now,
            EndPhase.Broken when stage == EndStage.Turning => now + Math.Max(0.05, bursts - since),
            _ when Phase is EndPhase.None or EndPhase.Tone || now < Starts => now + Soon,
            _ => Starts + Math.Ceiling((now + 0.1 - Starts) / bar) * bar,
        };
        leaves = next != EndPhase.None ? Leaves : stage == EndStage.Out ? Ends : Breaks;
        Phase = next;
        if (next == EndPhase.None) return;
        Pitch = 1f;
        for (int i = 0; i < layers[(int)next].Length; i++) layers[(int)next][i] = LastDayTune.Loud(next, i, 0f, 0f, false);
    }
}
