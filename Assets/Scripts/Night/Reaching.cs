using UnityEngine;

// Two pieces that hang straight down and have to end at a place: an arm. Everything in the space of the shoulder.
public static class Reaching
{
    // Pole: the way the elbow goes. Upper is the turn of the first piece, lower that of the second in the space of the first.
    public static void Solve(Vector3 target, Vector3 pole, float first, float second, out Quaternion upper, out Quaternion lower)
    {
        float far = Mathf.Clamp(target.magnitude, 0.05f, (first + second) * 0.999f);
        Vector3 way = target.normalized, aside = (pole - way * Vector3.Dot(pole, way)).normalized;
        float along = (first * first - second * second + far * far) / (2f * far), off = Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
        Vector3 elbow = way * along + aside * off, hand = way * far, axis = Vector3.Cross(way, aside);
        upper = Frame(elbow, axis);
        lower = Quaternion.Inverse(upper) * Frame(hand - elbow, axis);
    }

    // The piece hangs along -y, x stays on the axis of the elbow.
    static Quaternion Frame(Vector3 down, Vector3 axis) => Quaternion.LookRotation(Vector3.Cross(axis, -down), -down);
}
