using UnityEngine;

// A body that has no breath left, on top of how Gait placed it this frame. Only how it looks.
public static class WearyPose
{
    public enum Kind { Leans, Rubs, Sits }

    const float LeanPitch = 46f, RubPitch = 13f, SitPitch = 24f, NeckTurns = 55f, SeatHigh = 0.09f;

    // From one a second to one in two seconds, and never two alike.
    static float Breath(float since, int body) => Mathf.Sin((0.55f * since + 11f * (1f - Mathf.Exp(-since / 25f)) + body * 0.3f) * 2f * Mathf.PI);

    public static float PitchOf(int body) => 0.9f + 0.08f * body;

    public static void Show(Walker body, Kind kind, float much, float since, int number, Pose seat)
    {
        Transform hips = body.Body;
        float breath = Breath(since, number), heavy = Mathf.Lerp(1f, 0.45f, since / 50f);
        Vector3[] ankles = { body.Legs[0].End.position, body.Legs[1].End.position };
        Quaternion[] feet = { body.Legs[0].End.rotation, body.Legs[1].End.rotation };
        Quaternion faces = kind == Kind.Sits ? seat.rotation : body.transform.rotation, was = hips.rotation;
        Vector3 ahead = faces * Vector3.forward, right = faces * Vector3.right, stood = hips.position;
        float thigh = body.Legs[0].Lower.localPosition.magnitude, shin = body.Legs[0].End.localPosition.magnitude;

        float pitch = (kind == Kind.Leans ? LeanPitch : kind == Kind.Rubs ? RubPitch : SitPitch) - breath * 5f * heavy;
        float sway = Mathf.Sin(since * 0.7f + number) * 1.5f;
        Vector3 rests = kind == Kind.Sits ? seat.position + Vector3.up * SeatHigh : stood - Vector3.up * (kind == Kind.Leans ? 0.1f * (thigh + shin) : 0.02f) - ahead * (kind == Kind.Leans ? 0.12f : 0.02f);
        hips.position = Vector3.Lerp(stood, rests, much) + Vector3.up * breath * 0.006f * heavy * much;
        hips.rotation = Quaternion.Slerp(was, faces * Quaternion.Euler(pitch, 0f, sway), much);

        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Vector3 ankle = ankles[i];
            Quaternion foot = feet[i];
            if (kind == Kind.Sits)
            {
                // The bed is high: short legs do not reach the floor, and dangle.
                Vector3 hip = body.Legs[i].Upper.position, knee = hip + ahead * thigh * 0.97f + right * side * 0.05f - Vector3.up * 0.03f;
                float floor = ankles[i].y, hangs = Mathf.Max(floor, knee.y - shin * 0.97f);
                float swings = hangs > floor + 0.03f ? Mathf.Sin(since * 1.6f + i * 1.3f) * 0.035f : 0f;
                ankle = new Vector3(knee.x, hangs, knee.z) + ahead * (0.04f + swings);
                foot = faces * Quaternion.Euler(hangs > floor + 0.03f ? 18f : 0f, side * 7f, 0f);
            }
            body.Legs[i].Reach(Vector3.Lerp(ankles[i], ankle, much), Vector3.Slerp(body.transform.forward, ahead + right * side * 0.12f, much), Vector3.Slerp(body.transform.forward, ahead, much));
            body.Legs[i].End.rotation = Quaternion.Slerp(feet[i], foot, much);
        }

        if (kind == Kind.Rubs) Rub(body, faces, much, since);
        else
            for (int i = 0; i < 2; i++)
            {
                // Just above the knee, thumbs inwards.
                float side = i == 0 ? -1f : 1f;
                Transform knee = body.Legs[i].Lower;
                Vector3 up = (body.Legs[i].Upper.position - knee.position).normalized, over = Vector3.ProjectOnPlane(kind == Kind.Sits ? Vector3.up : ahead, up).normalized;
                Quaternion palm = Quaternion.LookRotation(over, -(up * -0.75f + right * side * -0.35f).normalized);
                Hold(body, i, knee.position + up * 0.09f + over * 0.075f, palm, much);
            }
        body.Head.rotation = Quaternion.Slerp(body.Head.rotation, hips.rotation * Quaternion.Euler(kind == Kind.Rubs ? 24f : kind == Kind.Sits ? 14f : -12f - breath * 4f * heavy, 0f, 0f), much * 0.85f);
    }

    // One hand goes around the wrist of the other, and then the other way round.
    static void Rub(Walker body, Quaternion faces, float much, float since)
    {
        float swap = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(since * 0.28f, 1f) * 4f - 1.5f), stroke = Mathf.Sin(since * 7f) * 0.028f;
        Vector3 middle = (body.Arms[0].Upper.position + body.Arms[1].Upper.position) / 2f + faces * new Vector3(0f, -0.3f * body.ArmLength / 0.55f, 0.25f * body.ArmLength / 0.55f);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f, holds = i == 0 ? swap : 1f - swap;
            // The one that is rubbed lies still before the belly, the other goes up and down over its wrist.
            Vector3 lies = middle + faces * new Vector3(side * -0.02f, 0f, 0f), rubs = middle + faces * new Vector3(side * (0.05f + stroke), 0.045f, 0.012f);
            Quaternion flat = faces * Quaternion.LookRotation(new Vector3(0f, 0.9f, 0.3f), new Vector3(side, 0.15f, -0.35f)), around = faces * Quaternion.LookRotation(new Vector3(0f, 0.5f, 0.8f), new Vector3(side, 0.45f, -0.2f));
            Hold(body, i, Vector3.Lerp(lies, rubs, holds), Quaternion.Slerp(flat, around, holds), much);
        }
    }

    static void Hold(Walker body, int i, Vector3 at, Quaternion turn, float much) => body.Has(i, Vector3.Lerp(body.Arms[i].End.position, at, much), Quaternion.Slerp(body.Arms[i].End.rotation, turn, much), false);

    public static void LookAt(Walker body, Vector3 place, float much)
    {
        Quaternion wanted = Quaternion.RotateTowards(body.Body.rotation, Quaternion.LookRotation(place - body.Head.position), NeckTurns);
        body.Head.rotation = Quaternion.Slerp(body.Head.rotation, wanted, much);
    }
}
