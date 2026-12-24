using System.Linq;
using UnityEngine;

// Whoever unties a friend works at a knot at the edge of the ropes: bent over the bed, or on his knees on it when the knot is too far in. Only how it looks.
public static class Untying
{
    const float Steepest = 72f, KneelsAt = 43f, Reaches = 0.93f, Ankle = 0.07f, Pull = 0.07f, HandsApart = 0.06f, AboveKnot = 0.065f, BeforeKnees = 0.13f, Kneeler = 1.2f;

    // The knot closest to where he stands with room to kneel at it: not on a neighbour who is tied too. Past the feet there always is.
    public static Transform Nearest(Transform[] knots, Vector3 ropes, Vector3[] neighbours, Vector3 stands) => knots.Where(k => !neighbours.Any(n => Vector3.Dot(ropes - n, k.forward) is > 0.1f and < Kneeler)).OrderBy(k => (k.position - stands).sqrMagnitude).First();

    // After Gait, that lets him stand. The knot looks at whoever is tied. Much goes from 0 to 1 while he goes down to it.
    public static void Pose(Walker body, Transform place, float much, float time)
    {
        Transform hips = body.Body;
        Vector3 knot = place.position, stood = hips.position, way = Vector3.ProjectOnPlane(knot - stood, Vector3.up);
        float far = way.magnitude;
        // Whoever stands on the bed can be right above it.
        way = far > 0.01f ? way / far : place.forward;
        Quaternion faces = Quaternion.LookRotation(way), was = hips.rotation;
        Vector3[] ankles = { body.Legs[0].End.position, body.Legs[1].End.position };
        Quaternion[] feet = { body.Legs[0].End.rotation, body.Legs[1].End.rotation };

        float thigh = body.Legs[0].Lower.localPosition.magnitude, shin = body.Legs[0].End.localPosition.magnitude, seat = 0f, high = stood.y - knot.y, pitch = 10f;
        while (pitch < Steepest && Ahead(body, high, pitch) < far) pitch += 1f;
        bool isKneeling = pitch >= Steepest;
        Vector3 sits = stood;
        float eased = Mathf.SmoothStep(0f, 1f, much);
        if (isKneeling)
        {
            // Sits on his heels, beside whoever lies there also when he came from the foot of the bed.
            way = (way + place.forward * 5f).normalized;
            faces = Quaternion.LookRotation(way);
            seat = Ankle + 0.17f * (thigh + shin);
            pitch = KneelsAt;
            // The knot lies before his knees.
            while (pitch < Steepest && Ahead(body, seat, pitch) < thigh + BeforeKnees) pitch += 1f;
            sits = knot - way * Ahead(body, seat, pitch) + Vector3.up * seat;
        }
        // Over whoever lies in between.
        Vector3 hop = Vector3.up * (isKneeling ? Mathf.Sin(eased * Mathf.PI) * 0.3f * (sits - stood).magnitude : 0f);
        hips.position = Vector3.Lerp(stood, sits, eased) + hop;
        hips.rotation = Quaternion.Slerp(was, faces * Quaternion.Euler(pitch, 0f, 0f), eased);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Vector3 ankle = ankles[i], knee = way;
            Quaternion foot = feet[i];
            if (isKneeling)
            {
                Vector3 aside = faces * Vector3.right * side;
                // The shins lie flat.
                ankle = sits + way * (Mathf.Sqrt(thigh * thigh - (seat - Ankle) * (seat - Ankle)) - shin) + aside * Mathf.Abs(body.Legs[i].Upper.localPosition.x) * 1.2f;
                ankle.y = knot.y + Ankle;
                knee = way + aside * 0.25f;
                foot = faces * Quaternion.Euler(168f, 0f, 0f);
            }
            body.Legs[i].Reach(Vector3.Lerp(ankles[i], ankle, eased) + hop, knee, way);
            body.Legs[i].End.rotation = Quaternion.Slerp(feet[i], foot, eased);

            // One hand holds the knot while the other pulls.
            float pull = Mathf.Max(0f, Mathf.Sin(time * 6f + i * Mathf.PI)) * Pull;
            Vector3 at = knot + faces * new Vector3(side * (HandsApart + pull * 0.5f), AboveKnot + pull, -pull);
            Quaternion hand = faces * Quaternion.LookRotation(new Vector3(-0.35f * side, 0.75f, 0.6f), new Vector3(0.25f * side, 0.3f, -0.93f));
            body.Has(i, Vector3.Lerp(body.Arms[i].End.position, at, eased), Quaternion.Slerp(body.Arms[i].End.rotation, hand, eased), false);
        }
        body.Head.rotation = Quaternion.Slerp(body.Head.rotation, Quaternion.RotateTowards(hips.rotation, Quaternion.LookRotation(knot - body.Head.position), 45f), eased);
    }

    // How far before the hips the hands come when he bends this much, with the hips this high above the knot.
    static float Ahead(Walker body, float high, float pitch)
    {
        float back = body.Arms[0].Upper.localPosition.y, arm = body.ArmLength * Reaches, down = high + Mathf.Cos(pitch * Mathf.Deg2Rad) * back - AboveKnot;
        return down > arm ? 0f : Mathf.Sin(pitch * Mathf.Deg2Rad) * back + Mathf.Sqrt(arm * arm - down * down);
    }
}
