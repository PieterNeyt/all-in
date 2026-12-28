using System;
using UnityEngine;

// The feet of the lord. What stands on the floor stays there until it is lifted, at any speed; where it lands is worked out from where he will be by then.
// A long step without haste, and running the same step with both feet off the floor in between.
public class LordFeet
{
    class Foot
    {
        public Vector3 At, From, To;
        public float Turn, FromTurn, Through = 1f, Lasts = 0.5f, Before;
        public bool IsUp => Through < 1f;
    }

    // Metres for two steps, and how much of that a foot stands.
    const float WalkStride = 2.15f, RunStride = 4.1f, WalkStands = 0.62f, RunStands = 0.36f, RunsFrom = 2.6f, Runs = 4.4f, LeastPace = 0.12f;
    // Standing: how far a foot may be from below him before he puts it down again.
    const float Settles = 0.24f, Turns = 28f, Longest = 1.02f;
    // From the ankle to the ball, how high the ankle is, and how far a foot points outwards.
    const float Ball = 0.15f, AnkleHigh = 0.13f, Outwards = 9f;

    readonly Foot[] feet = { new Foot(), new Foot() };
    Vector3 last, going;
    float clock, moves, runs;
    bool isPlaced;

    // A foot comes down here, this hard from 0 to 1.
    public event Action<Vector3, float> Lands;
    public float Wave => clock;
    public float Moves => moves;
    public float Running => runs;

    public void Forget() => isPlaced = false;

    static float Ground(Vector3 at) => Physics.Raycast(at + Vector3.up * 1.1f, Vector3.down, out RaycastHit hit, 2.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.point.y : at.y;

    static Vector3 Home(int i, Vector3 at, float turn, float wide) => at + Quaternion.Euler(0f, turn, 0f) * new Vector3((i == 0 ? -1f : 1f) * wide, 0f, 0.02f);

    public void Move(float delta, Vector3 at, float turn, float speed)
    {
        if (!isPlaced || (at - last).sqrMagnitude > 4f)
        {
            for (int i = 0; i < 2; i++) feet[i] = new Foot { At = Grounded(Home(i, at, turn, 0.25f) + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * (i == 0 ? 0.14f : -0.12f)), Turn = turn };
            (isPlaced, last, going, clock) = (true, at, Vector3.zero, 0f);
        }
        if (delta <= 0f) return;
        Vector3 moved = (at - last) / delta;
        moved.y = 0f;
        last = at;
        going = Vector3.Lerp(going, moved, 1f - Mathf.Exp(-10f * delta));
        float pace = Mathf.Max(speed, going.magnitude);
        moves = Mathf.MoveTowards(moves, pace > LeastPace ? Mathf.Clamp01(pace / 0.9f) : 0f, 3f * delta);
        runs = Mathf.MoveTowards(runs, Mathf.InverseLerp(RunsFrom, Runs, pace), 2.6f * delta);
        float stride = Mathf.Lerp(Mathf.Lerp(1.2f, WalkStride, Mathf.Clamp01(pace / 1.3f)), RunStride, runs), stands = Mathf.Lerp(WalkStands, RunStands, runs), cycle = stride / Mathf.Max(pace, 0.05f);
        bool isGoing = pace > LeastPace;
        if (isGoing) clock += delta / cycle;
        for (int i = 0; i < 2; i++)
        {
            Foot foot = feet[i], other = feet[1 - i];
            float phase = Mathf.Repeat(clock + i * 0.5f, 1f), wide = Mathf.Lerp(0.23f, 0.13f, runs);
            Vector3 home = Home(i, at, turn, wide);
            if (!foot.IsUp)
            {
                float away = Vector3.ProjectOnPlane(foot.At - home, Vector3.up).magnitude;
                bool isDue = isGoing ? foot.Before < stands && phase >= stands || away > Longest : !other.IsUp && (away > Settles || Mathf.Abs(Mathf.DeltaAngle(foot.Turn, turn)) > Turns);
                if (isDue) (foot.From, foot.FromTurn, foot.Through, foot.Lasts) = (foot.At, foot.Turn, 0f, isGoing ? Mathf.Clamp((1f - stands) * cycle, 0.16f, 0.8f) : 0.55f);
            }
            foot.Before = phase;
            if (!foot.IsUp) continue;
            foot.Through = Mathf.Min(1f, foot.Through + delta / foot.Lasts);
            float left = (1f - foot.Through) * foot.Lasts;
            foot.To = isGoing ? home + going * (left + stands * cycle * 0.5f) : home;
            foot.To = Grounded(foot.To);
            float through = Mathf.SmoothStep(0f, 1f, foot.Through);
            foot.Turn = Mathf.LerpAngle(foot.FromTurn, turn, through);
            foot.At = Vector3.Lerp(foot.From, foot.To, through) + Vector3.up * (Mathf.Sin(Mathf.Pow(foot.Through, 0.8f) * Mathf.PI) * Mathf.Lerp(isGoing ? 0.13f : 0.09f, 0.4f, runs));
            if (foot.Through >= 1f)
            {
                foot.At = foot.To;
                Lands?.Invoke(foot.At, isGoing ? Mathf.Lerp(0.45f, 1f, runs) : 0.3f);
            }
        }
    }

    static Vector3 Grounded(Vector3 at)
    {
        at.y = Ground(at);
        return at;
    }

    // Where the ankle is and how the foot lies. A foot that stays behind comes up on its ball, one that lands comes down on its heel.
    public Vector3 Ankle(int i, Vector3 at, float turn, out Quaternion lies)
    {
        Foot foot = feet[i];
        Quaternion flat = Quaternion.Euler(0f, foot.Turn + (i == 0 ? -Outwards : Outwards), 0f);
        float ahead = Vector3.Dot(foot.At - at, Quaternion.Euler(0f, turn, 0f) * Vector3.forward), roll;
        if (foot.IsUp) roll = Mathf.Lerp(Mathf.Lerp(52f, 34f, runs), -20f, Mathf.SmoothStep(0f, 1f, foot.Through * 1.15f)) * Mathf.Clamp01(moves * 2f) * Mathf.Clamp01((1f - foot.Through) * 5f + 0.75f);
        else roll = moves * (52f * Mathf.SmoothStep(0f, 1f, (-ahead - 0.18f) / 0.6f) - 15f * Mathf.SmoothStep(0f, 1f, (ahead - 0.34f) / 0.3f));
        Vector3 turns = roll > 0f ? new Vector3(0f, 0.02f, Ball) : new Vector3(0f, 0.02f, -0.08f), ankle = new Vector3(0f, AnkleHigh, 0f);
        lies = flat * Quaternion.Euler(roll, 0f, 0f);
        return foot.At + flat * turns + lies * (ankle - turns);
    }

    public Vector3 Middle => (feet[0].At + feet[1].At) / 2f;
}
