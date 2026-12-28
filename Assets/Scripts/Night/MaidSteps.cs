using System;
using UnityEngine;

// Her feet: one stands where it came down, the other is on its way. She shuffles, and drags the right one.
public class MaidSteps
{
    const float Aside = 0.095f, Outward = 9f, Longest = 0.4f, Slowest = 0.52f, InPlace = 0.42f, TooFar = 0.09f, TooTurned = 24f, Settled = 0.03f;
    static readonly float[] Lifts = { 0.055f, 0.018f }, Lasts = { 0.88f, 1.12f }, Toes = { 14f, 26f };

    public readonly Vector3[] Ankles = new Vector3[2];
    public readonly Quaternion[] Soles = new Quaternion[2];
    readonly Vector3[] stands = new Vector3[2], from = new Vector3[2];
    readonly float[] turns = new float[2], fromTurn = new float[2];
    // Which foot is in the air, or -1, for how long already, and how long it takes.
    int moving = -1, last = 1;
    float since, takes;

    // Which foot, and where it came down.
    public event Action<int, Vector3> Landed;

    // Over which leg she hangs, from -1 to 1, and how high she is: 0 when a foot lands, 1 in between.
    public float Over { get; private set; }
    public float Rises { get; private set; }

    static float Side(int k) => k == 0 ? -1f : 1f;
    static Vector3 Beside(Vector3 at, float turn, int k) => at + Quaternion.Euler(0f, turn, 0f) * new Vector3(Side(k) * Aside, 0f, 0.02f);

    public void Begin(Vector3 at, float turn)
    {
        (moving, since) = (-1, 0f);
        for (int k = 0; k < 2; k++) (stands[k], turns[k]) = (Beside(at, turn, k), turn + Side(k) * Outward);
    }

    // The rooms were put elsewhere, and she with them.
    public void Carry(Matrix4x4 by, float turned)
    {
        for (int k = 0; k < 2; k++) (stands[k], from[k], turns[k], fromTurn[k]) = (by.MultiplyPoint3x4(stands[k]), by.MultiplyPoint3x4(from[k]), turns[k] + turned, fromTurn[k] + turned);
    }

    public void Walk(Vector3 at, float turn, Vector3 speed, float delta)
    {
        float pace = speed.magnitude;
        if (moving < 0) Lift(at, turn, pace);
        if (moving >= 0)
        {
            since += delta;
            float part = Mathf.Clamp01(since / takes), goes = Mathf.SmoothStep(0f, 1f, part), left = Mathf.Max(0f, takes - since);
            // As far ahead of her as it will be behind her when it goes up again.
            Vector3 to = Beside(at + speed * (left + takes * 0.5f), turn, moving);
            stands[moving] = Vector3.Lerp(from[moving], to, goes);
            turns[moving] = Mathf.LerpAngle(fromTurn[moving], turn + Side(moving) * Outward, goes);
            if (part >= 1f)
            {
                (last, moving) = (moving, -1);
                Landed?.Invoke(last, stands[last]);
            }
        }
        float air = moving < 0 ? 0f : Mathf.Sin(Mathf.Clamp01(since / takes) * Mathf.PI), small = moving < 0 ? 0f : Mathf.Clamp01((stands[moving] - from[moving]).magnitude / 0.12f + 0.25f);
        for (int k = 0; k < 2; k++)
        {
            float up = k == moving ? air * small : 0f, pitch = up * Toes[k] * (since < takes * 0.5f ? 1f : -0.5f);
            Ankles[k] = stands[k] + Vector3.up * (MaidRig.Ankle + Lifts[k] * up + (pitch > 0f ? 0.13f : 0.03f) * Mathf.Abs(Mathf.Sin(pitch * Mathf.Deg2Rad)));
            Soles[k] = Quaternion.Euler(pitch, turns[k], 0f);
        }
        float over = moving < 0 ? 0f : -Side(moving) * air;
        Over = Mathf.Lerp(Over, over, 1f - Mathf.Exp(-9f * delta));
        Rises = Mathf.Lerp(Rises, air, 1f - Mathf.Exp(-14f * delta));
    }

    void Lift(Vector3 at, float turn, float pace)
    {
        float Off(int k) => (stands[k] - Beside(at, turn, k)).magnitude;
        float Turned(int k) => Mathf.Abs(Mathf.DeltaAngle(turns[k], turn + Side(k) * Outward));
        int next = 1 - last;
        bool isWalking = pace > 0.08f;
        if (!isWalking && Off(next) < Settled && Turned(next) < 6f) next = last;
        if (!isWalking && Off(next) < TooFar && Turned(next) < TooTurned && Mathf.Max(Off(0), Off(1)) < TooFar && Mathf.Max(Turned(0), Turned(1)) < TooTurned) return;
        (moving, since, from[next], fromTurn[next]) = (next, 0f, stands[next], turns[next]);
        takes = (isWalking ? Mathf.Min(Slowest, Longest / pace) : InPlace) * Lasts[next];
    }
}
