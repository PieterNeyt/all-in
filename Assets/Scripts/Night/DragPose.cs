using UnityEngine;

// Whoever he drags: on his back, one ankle in his hand, the other leg loose, and limp arms that trail behind his head. The same on every computer.
public static class DragPose
{
    public const float EyeHigh = 0.44f;
    const float OffFloor = 0.02f, HeldHigh = 0.66f, HeldNear = 0.42f, HeldAside = 0.2f, ArmStraight = 0.9f, HandHigh = 0.075f;

    static float LegOf(Walker body) => body.Legs[1].Lower.localPosition.magnitude + body.Legs[1].End.localPosition.magnitude;

    static Vector3 Flat(Vector3 way) => new Vector3(way.x, 0f, way.z).normalized;

    // The ankle: beside the demon who stands here, on the side of whoever he has.
    public static Vector3 Held(Vector3 demon, Vector3 head)
    {
        Vector3 to = Flat(head - demon);
        return demon + to * HeldNear + Vector3.Cross(Vector3.up, -to) * HeldAside + Vector3.up * HeldHigh;
    }

    // From the head to the demon, when the leg is straight.
    public static float Reach(Walker body, float tall)
    {
        float leg = LegOf(body), up = HeldHigh - Girth.Back(body) - OffFloor;
        return HeldNear + tall - leg - 0.085f + Mathf.Sqrt(Mathf.Max(0.04f, leg * leg - up * up));
    }

    // Tall is from the feet to the eyes, gone how many metres he has been dragged.
    public static void Lie(Walker body, float tall, Vector3 head, Vector3 demon, Vector3 held, float gone)
    {
        Vector3 toFeet = Flat(demon - head), right = Vector3.Cross(Vector3.up, toFeet);
        body.transform.SetPositionAndRotation(head + toFeet * tall + Vector3.up * (Girth.Back(body) + OffFloor), Quaternion.LookRotation(toFeet) * Quaternion.Euler(-90f, 0f, 0f));
        Leg(body.Legs[1], held, toFeet);
        Leg(body.Legs[0], body.Legs[0].Upper.position + toFeet * (0.93f * LegOf(body)) + right * (0.1f * Mathf.Sin(gone * 4f) - 0.08f) + Vector3.down * 0.04f, toFeet);
        for (int i = 0; i < 2; i++)
        {
            // Limp over the floor behind the head, and they sway a little after every step.
            Walker.Limb arm = body.Arms[i];
            float side = i == 0 ? -1f : 1f, sway = 0.07f * Mathf.Sin(gone * 4f + i * 1.3f);
            Vector3 aside = right * side, trails = (-toFeet + aside * (0.5f + sway)).normalized;
            Vector3 hand = arm.Upper.position + trails * (ArmStraight * (arm.Lower.localPosition.magnitude + arm.End.localPosition.magnitude));
            arm.Reach(new Vector3(hand.x, head.y + HandHigh, hand.z), aside, Vector3.up);
            Vector3 fingers = (trails - aside * 0.35f).normalized;
            arm.End.rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.down * side, -fingers), -fingers);
        }
    }

    static void Leg(Walker.Limb leg, Vector3 ankle, Vector3 toFeet)
    {
        leg.Reach(ankle, Vector3.up, Vector3.up);
        Vector3 shin = (leg.End.position - leg.Lower.position).normalized;
        leg.End.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.up - toFeet * 0.3f, shin), -shin);
    }
}
