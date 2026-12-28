using UnityEngine;

// Upside down by one ankle, the other leg bent loose and the arms down: how he hangs and breathes, and how he squirms now and then: half up, his hands to his ankle, and down again. TiedKnot winds the ropes around exactly this.
public static class TiedBody
{
    // What he does at this moment, from 0 to 1. Squirm is how far he comes up, Lift how far a friend holds him up.
    // Pull is how far he throws himself aside to get loose, from -1 to 1 as he sees it, and Grasp how far his hands go to his ankle.
    public struct Effort
    {
        public float Squirm, Lift, Time, Pull, Grasp;
        // In the world: the iron around his ankle, the floor below, where his chest looks when he hangs straight, and how far he swings from that.
        public Vector3 Ankle;
        public float Floor;
        public Quaternion Faces, Sways;
    }

    const float Sole = 0.085f, Straight = 0.985f, Bent = 0.93f, KneeGives = 0.1f, Lifts = 0.06f, HandLong = 0.19f;
    // In degrees: how far he comes up. In seconds: when he squirms first, how often and how long.
    const float Folds = 62f, First = 5f, Every = 11f, Lasts = 3.4f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static float LegOf(Walker body) => body.Legs[1].Lower.localPosition.magnitude + body.Legs[1].End.localPosition.magnitude;
    public static float HipsHigh(Walker body) => LegOf(body) + Sole;

    // From his ankle to the top of his head.
    public static float Long(Walker body) => LegOf(body) + body.Head.localPosition.y + 0.34f * body.Head.localScale.x;

    // His own directions while he hangs: up is to the floor, forward where his chest looks.
    public static Quaternion Down(in Effort now) => now.Sways * now.Faces * Quaternion.Euler(0f, 0f, 180f);

    // The highest of the belly around here: she has a camera on it.
    public static float Belly(Walker body, float high) => Mathf.Max(Girth.Front(body, high - 0.06f, 0f), Girth.Front(body, high, 0f), Girth.Front(body, high + 0.06f, 0f));

    // How far he comes up after hanging so long. He goes for it twice, and the second time he comes less far.
    public static float Squirms(float hung)
    {
        float t = hung < First ? 1f : Mathf.Repeat(hung - First, Every) / Lasts;
        return t >= 1f ? 0f : t < 0.55f ? Mathf.Pow(Mathf.Sin(t / 0.55f * Mathf.PI), 2f) : 0.6f * Mathf.Pow(Mathf.Sin((t - 0.55f) / 0.45f * Mathf.PI), 2f);
    }

    // Whether this part of a round, from 0 to 1, begins between these two moments. For the sounds that belong to it.
    public static bool Begins(float before, float hung, float part) => hung >= First && Mathf.Floor((before - First) / Every - part) < Mathf.Floor((hung - First) / Every - part);

    public static void Hang(Stance to, Walker body, in Effort now)
    {
        Quaternion down = Down(now);
        float all = LegOf(body), leg = all * (Straight - KneeGives * now.Squirm) - Lifts * now.Lift, hipAside = Mathf.Abs(body.Legs[1].Upper.localPosition.x);
        float breath = Mathf.Sin(now.Time * 1.9f), pulls = now.Squirm * Mathf.Sin(now.Time * 4.3f);
        to.Turn = down * Quaternion.Euler(Folds * now.Squirm + breath, 14f * pulls, 4f + 8f * pulls);
        // The weight is below the ankle, so the hips are not.
        to.Hips = now.Ankle + down * V(hipAside * 0.5f, leg, 0f) - to.Turn * body.Legs[1].Upper.localPosition;
        to.Head = to.Turn;
        to.Ankles[1] = now.Ankle;
        to.Knees[1] = down * V(0.8f, 0f, 0.6f);
        to.Feet[1] = down * Quaternion.Euler(22f, 0f, 0f);
        Loose(to, body, now, down, all);
        for (int i = 0; i < 2; i++) Arm(to, body, now, down, i);
    }

    // The other leg falls forward and aside, and kicks along when he squirms.
    static void Loose(Stance to, Walker body, in Effort now, Quaternion down, float leg)
    {
        float kicks = now.Squirm * (0.12f + 0.1f * Mathf.Sin(now.Time * 5.5f)), sways = 0.03f * Mathf.Sin(now.Time * 1.3f);
        Vector3 hip = to.Hip(body, 0);
        to.Ankles[0] = hip + down * V(-0.34f + sways, 0.04f - kicks, 0.36f - 0.5f * sways) * leg;
        to.Knees[0] = down * V(-0.3f, -0.8f, 0.5f);
        Vector3 shin = (to.Ankles[0] - Joint(hip, to.Ankles[0], to.Knees[0], body.Legs[0])).normalized;
        to.Feet[0] = Quaternion.LookRotation(Vector3.ProjectOnPlane(to.Knees[0], shin), -shin) * Quaternion.Euler(30f, 0f, 0f);
    }

    // Where the knee or the elbow comes, the same as Walker.Limb.Reach.
    public static Vector3 Joint(Vector3 from, Vector3 to, Vector3 bend, Walker.Limb limb)
    {
        float a = limb.Lower.localPosition.magnitude, b = limb.End.localPosition.magnitude;
        Vector3 way = to - from;
        float far = Mathf.Clamp(way.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.002f), along = (a * a + far * far - b * b) / (2f * far);
        way.Normalize();
        return from + way * along + Vector3.ProjectOnPlane(bend, way).normalized * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
    }

    static void Arm(Stance to, Walker body, in Effort now, Quaternion down, int i)
    {
        float side = Stance.Side(i), has = Mathf.Max(0.85f * now.Squirm, now.Grasp), trails = 0.05f * Mathf.Sin(now.Time * 1.7f + i);
        Vector3 shoulder = to.Shoulder(body, i), ahead = to.Turn * Vector3.forward;

        // Limp past his head, and never into the floor.
        Vector3 limp = shoulder + down * V(side * 0.2f + trails, 1f, 0.14f + trails).normalized * (body.ArmLength * Bent);
        limp.y = Mathf.Max(limp.y, now.Floor + HandLong);
        Quaternion fallen = Quaternion.LookRotation(Vector3.ProjectOnPlane(down * V(side * 0.3f, 0f, -1f), limp - shoulder), shoulder - limp);

        // Open hands to his ankle, and he does not get there. Around the front, not through his own shoulder.
        Vector3 along = (now.Ankle - shoulder).normalized, from = limp - shoulder;
        Quaternion grasps = Quaternion.LookRotation(Vector3.ProjectOnPlane(to.Turn * Vector3.up, along), -along);
        to.Wrists[i] = shoulder + from * ((1f - has) * (1f - has)) + (ahead * (2f * has * (1f - has)) + along * (has * has)) * (body.ArmLength * Bent);
        to.Hands[i] = Quaternion.Slerp(fallen, grasps, has);
        to.Elbows[i] = to.Turn * V(side, -0.2f - 0.5f * has, 0.35f - 0.6f * has);
    }
}
