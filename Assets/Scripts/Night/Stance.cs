using UnityEngine;

// How a body holds itself, in the world: hips, feet, hands and head. Two of them can be mixed, so nobody jumps from one into the other.
public class Stance
{
    public Vector3 Hips;
    public Quaternion Turn, Head;
    // Left and right: the ankle and the wrist, and the way the knee and the elbow point.
    public readonly Vector3[] Ankles = new Vector3[2], Knees = new Vector3[2], Wrists = new Vector3[2], Elbows = new Vector3[2];
    public readonly Quaternion[] Feet = new Quaternion[2], Hands = new Quaternion[2];

    // The middle of an open palm and of a closed fist on the right, from the wrist.
    static readonly Vector3 Palm = new Vector3(-0.021f, -0.075f, 0f), Fist = new Vector3(-0.026f, -0.1f, 0f);

    public static float Side(int i) => i == 0 ? -1f : 1f;

    // As he stands now.
    public void Read(Walker body)
    {
        (Hips, Turn, Head) = (body.Body.position, body.Body.rotation, body.Head.rotation);
        for (int i = 0; i < 2; i++)
        {
            Walker.Limb leg = body.Legs[i], arm = body.Arms[i];
            (Ankles[i], Knees[i], Feet[i]) = (leg.End.position, Bend(leg), leg.End.rotation);
            (Wrists[i], Elbows[i], Hands[i]) = (arm.End.position, Bend(arm), arm.End.rotation);
        }
    }

    static Vector3 Bend(Walker.Limb limb) => Vector3.ProjectOnPlane(limb.Lower.position - limb.Upper.position, limb.End.position - limb.Upper.position).normalized;

    public void Mix(Stance a, Stance b, float t)
    {
        (Hips, Turn, Head) = (Vector3.Lerp(a.Hips, b.Hips, t), Quaternion.Slerp(a.Turn, b.Turn, t), Quaternion.Slerp(a.Head, b.Head, t));
        for (int i = 0; i < 2; i++)
        {
            // A foot that turns over is lifted, so that the toes do not go through what he kneels on.
            Vector3 lift = Vector3.up * (0.2f * t * (1f - t) * Mathf.InverseLerp(20f, 120f, Quaternion.Angle(a.Feet[i], b.Feet[i])) * 2f);
            (Ankles[i], Knees[i], Feet[i]) = (Vector3.Lerp(a.Ankles[i], b.Ankles[i], t) + lift, Vector3.Lerp(a.Knees[i], b.Knees[i], t), Quaternion.Slerp(a.Feet[i], b.Feet[i], t));
            (Wrists[i], Elbows[i], Hands[i]) = (Vector3.Lerp(a.Wrists[i], b.Wrists[i], t), Vector3.Lerp(a.Elbows[i], b.Elbows[i], t), Quaternion.Slerp(a.Hands[i], b.Hands[i], t));
        }
    }

    public void Put(Walker body)
    {
        body.transform.SetPositionAndRotation(Hips, Turn);
        body.Body.SetPositionAndRotation(Hips, Turn);
        for (int i = 0; i < 2; i++)
        {
            Bend(body.Legs[i], Ankles[i], Knees[i], -1f);
            body.Legs[i].End.rotation = Feet[i];
            Bend(body.Arms[i], Wrists[i], Elbows[i], 1f);
            body.Arms[i].End.rotation = Hands[i];
        }
        body.Head.rotation = Head;
    }

    // After Put, for whoever is alive and well: no wrist bends further than a wrist goes.
    public void Ease(Walker body)
    {
        for (int i = 0; i < 2; i++) body.Ease(i, Elbows[i]);
    }

    void Bend(Walker.Limb limb, Vector3 end, Vector3 bend, float way)
    {
        limb.Reach(end, bend, Turn * Vector3.forward);
        Gait.Hinge(limb, Vector3.Cross(end - limb.Upper.position, bend).normalized * way);
    }

    public Vector3 Shoulder(Walker body, int i) => Hips + Turn * body.Arms[i].Upper.localPosition;
    public Vector3 Hip(Walker body, int i) => Hips + Turn * body.Legs[i].Upper.localPosition;

    // Where the elbow comes.
    public Vector3 Elbow(Walker body, int i)
    {
        Walker.Limb arm = body.Arms[i];
        Vector3 shoulder = Shoulder(body, i), way = Wrists[i] - shoulder;
        float a = arm.Lower.localPosition.magnitude, b = arm.End.localPosition.magnitude, far = Mathf.Clamp(way.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.002f), along = (a * a + far * far - b * b) / (2f * far);
        way.Normalize();
        return shoulder + way * along + Vector3.ProjectOnPlane(Elbows[i], way).normalized * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
    }

    // Puts the wrist so that the palm, or what the fist holds, is at this place. An arm is only so long.
    public void Hold(Walker body, int i, Vector3 at, bool isShut)
    {
        Vector3 shoulder = Shoulder(body, i);
        Wrists[i] = shoulder + Vector3.ClampMagnitude(at - Hands[i] * In(body, i, isShut) - shoulder, body.ArmLength - 0.004f);
    }

    public Vector3 Held(Walker body, int i, bool isShut) => Wrists[i] + Hands[i] * In(body, i, isShut);

    static Vector3 In(Walker body, int i, bool isShut)
    {
        Vector3 at = (isShut ? Fist : Palm) * body.Arms[i].End.localScale.x;
        return new Vector3(at.x * Side(i), at.y, at.z);
    }

    // One hand is two models: open, and shut around something.
    public static void Shut(Walker body, int i, bool isShut)
    {
        Transform hand = body.Arms[i].End;
        GameObject fist = hand.Find("Fist").gameObject;
        if (fist.activeSelf == isShut) return;
        fist.SetActive(isShut);
        hand.GetComponent<MeshRenderer>().enabled = !isShut;
    }
}
