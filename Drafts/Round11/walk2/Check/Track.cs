using System;
using System.Collections.Generic;
using UnityEngine;

public static class Floor
{
    public static int Asked;
    // Steps of 0.17 m up and down again, or flat.
    public static bool HasStairs;
    public static float At(float z) => !HasStairs ? 0f : 0.17f * Mathf.Clamp(MathF.Floor(MathF.Min(z - 3f, 13f - z) / 0.3f) + 1f, 0f, 9f);
    public static float Slope(float z) => !HasStairs ? 0f : Mathf.Clamp((MathF.Min(z - 3f, 13f - z) / 0.3f + 0.5f) * 0.17f, 0f, 1.53f);
}

// Where he is as HunterRules.Follow moves him, sent now and then, and glided as in Hunter.Glide.
class Track
{
    const float Glides = 0.1f;
    readonly System.Random chance = new System.Random(3);
    readonly float every;
    float untilSend, turnsTo, turn, sentTurn;
    Vector3 at, sent, glide;
    public readonly List<Vector3> Way = new List<Vector3>();
    int corner;
    public Vector3 Place, Speed;
    public float Turn;
    public float? Faces;

    public Track(float hertz) => every = hertz <= 0f ? 0f : 1f / hertz;

    public void Step(float delta, float speed, float quick)
    {
        float left = speed * delta;
        while (Faces == null && corner < Way.Count && left > 0f)
        {
            Vector3 to = Way[corner] - at;
            to.y = 0f;
            float far = to.magnitude;
            if (far > 0.02f) turnsTo = MathF.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            if (far > 0.3f && MathF.Abs(Angle(turnsTo - turn)) > 100f) break;
            if (far > left) { at += to / far * left; break; }
            left -= far;
            at = Way[corner++];
        }
        if (Faces != null) turnsTo = Faces.Value;
        turn += Mathf.Clamp(Angle(turnsTo - turn), -quick * delta, quick * delta);
        at.y = Floor.Slope(at.z);
        untilSend -= delta;
        if (untilSend <= 0f) (untilSend, sent, sentTurn) = (every * (0.8f + 0.4f * (float)chance.NextDouble()), at, turn);
        Place = SmoothDamp(Place, sent, ref glide, Glides, delta);
        Turn += Angle(sentTurn - Turn) * (1f - MathF.Exp(-delta / Glides));
        Speed = glide;
    }

    static float Angle(float a) { a %= 360f; return a > 180f ? a - 360f : a < -180f ? a + 360f : a; }

    // As Unity does it.
    static Vector3 SmoothDamp(Vector3 now, Vector3 to, ref Vector3 speed, float time, float delta)
    {
        float omega = 2f / time, x = omega * delta, exp = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x);
        Vector3 change = now - to, temp = (speed + change * omega) * delta;
        speed = (speed - temp * omega) * exp;
        Vector3 outcome = to + (change + temp) * exp;
        if (Vector3.Dot(to - now, outcome - to) > 0f) (outcome, speed) = (to, Vector3.zero);
        return outcome;
    }
}
