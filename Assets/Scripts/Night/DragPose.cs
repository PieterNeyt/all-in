using UnityEngine;

// Whoever is dragged: on his back, one ankle in a hand, the other leg loose, and limp arms that trail behind his head. The same on every computer.
public static class DragPose
{
    // How high the hand is that has the ankle.
    public const float EyeHigh = 0.44f, OverBelly = 0.1f, ByDemon = 0.66f, ByMinion = 0.38f;
    // The ankle is this far behind the feet of whoever has him.
    public const float HeldNear = 0.42f;
    const float OffFloor = 0.02f, Sole = 0.085f, HeldAside = 0.2f, ArmStraight = 0.9f, HandHigh = 0.075f;

    // His own eyes: he holds his head up, or he would only see his belly and not what has him.
    public static float Sees(Walker body) => Mathf.Max(0.56f, Girth.Back(body) + OffFloor + Mathf.Max(Girth.Front(body, 0.12f, 0f), Girth.Front(body, 0.24f, 0f)) + OverBelly);

    static float LegOf(Walker body) => body.Legs[1].Lower.localPosition.magnitude + body.Legs[1].End.localPosition.magnitude;

    public static Vector3 Flat(Vector3 way) => new Vector3(way.x, 0f, way.z).normalized;

    // The ankle: beside whoever stands here and has him, on the side of the one he has.
    public static Vector3 Held(Vector3 demon, Vector3 head, float high)
    {
        Vector3 to = Flat(head - demon);
        return demon + to * HeldNear + Vector3.Cross(Vector3.up, -to) * HeldAside + Vector3.up * high;
    }

    // From the head to the demon, when the leg is straight.
    public static float Reach(Walker body, float tall, float high)
    {
        float leg = LegOf(body), up = high - Girth.Back(body) - OffFloor;
        return HeldNear + Trunk(body, tall) + Mathf.Sqrt(Mathf.Max(0.04f, leg * leg - up * up));
    }

    // Between the hips and the eyes. Tall is from the feet to the eyes.
    public static float Trunk(Walker body, float tall) => tall - LegOf(body) - Sole;

    // Over a flat floor: from the head straight to whoever has him. Gone is how many metres he has been dragged.
    public static void Lie(Walker body, float tall, Vector3 head, Vector3 demon, Vector3 held, float gone)
    {
        Vector3 toFeet = Flat(demon - head);
        body.transform.SetPositionAndRotation(head + toFeet * tall + Vector3.up * (Girth.Back(body) + OffFloor), Quaternion.LookRotation(toFeet) * Quaternion.Euler(-90f, 0f, 0f));
        Limbs(body, held, toFeet, Vector3.Cross(Vector3.up, toFeet), Vector3.up, head, 0f, gone);
    }

    // Over any floor, also stairs and around a corner: head and hip are the floor below his eyes and below his hips.
    public static void Trail(Walker body, Vector3 head, Vector3 hip, Vector3 held, float gone)
    {
        Vector3 off = Vector3.up * (Girth.Back(body) + OffFloor);
        Put(body, head + off, hip + off, Flat(head - hip), held, head.y, 0f, gone);
    }

    // Whoever is pulled up by one ankle is a chain of a leg and a trunk: what does not hang yet, lies on the floor. Gives the middle of his trunk at the hips and at the head.
    public static void Hang(Walker body, float tall, Vector3 held, float floor, Vector3 away, out Vector3 hip, out Vector3 head)
    {
        float leg = LegOf(body) * 0.98f, trunk = Trunk(body, tall), lies = floor + Girth.Back(body) + OffFloor;
        float up = Mathf.Max(0f, held.y - lies), hipUp = Mathf.Max(0f, up - leg), headUp = Mathf.Max(0f, hipUp - trunk);
        hip = new Vector3(held.x, lies + hipUp, held.z) + away * Mathf.Sqrt(Mathf.Max(0f, leg * leg - up * up));
        head = new Vector3(hip.x, lies + headUp, hip.z) + away * Mathf.Sqrt(Mathf.Max(0f, trunk * trunk - hipUp * hipUp));
    }

    // From 0, on the floor, to 1: only his head still touches it.
    public static float Lift(Walker body, float tall, Vector3 hip, float floor) => Mathf.Clamp01((hip.y - floor - Girth.Back(body) - OffFloor) / Trunk(body, tall));

    // Hip and head are the middle of his trunk. Away goes from his feet to his head, flat, also when he hangs: that way his belly then looks.
    public static void Put(Walker body, Vector3 head, Vector3 hip, Vector3 away, Vector3 held, float floor, float lift, float gone)
    {
        Vector3 up = (head - hip).normalized, right = Vector3.Cross(Vector3.up, -away), belly = Vector3.Cross(right, up);
        Quaternion turn = Quaternion.LookRotation(belly, up);
        body.transform.SetPositionAndRotation(hip - up * (LegOf(body) + Sole), turn);
        // Gait lets him run or breathe there, and then he shakes while he lies.
        body.Body.SetPositionAndRotation(hip, turn);
        Limbs(body, held, -up, right, belly, head - belly * (Girth.Back(body) + OffFloor), lift, gone);
        if (lift <= 0f) return;
        foreach (Walker.Limb arm in body.Arms)
        {
            Vector3 hand = arm.End.position;
            Quaternion kept = arm.End.rotation;
            if (hand.y >= floor + HandHigh) continue;
            arm.Reach(new Vector3(hand.x, floor + HandHigh, hand.z), away, belly);
            arm.End.rotation = kept;
        }
    }

    // The ankle that is held, the leg that is not, and arms that lie over the floor behind his head or hang down past it. Floor is a place on what he lies on.
    static void Limbs(Walker body, Vector3 held, Vector3 toFeet, Vector3 right, Vector3 belly, Vector3 floor, float lift, float gone)
    {
        Leg(body.Legs[1], held, toFeet, belly);
        Vector3 falls = Vector3.Lerp(toFeet, belly * 0.8f - right * 0.35f + toFeet * 0.35f, lift * 0.8f).normalized;
        Leg(body.Legs[0], body.Legs[0].Upper.position + falls * (0.93f * LegOf(body)) + right * (0.1f * Mathf.Sin(gone * 4f) - 0.08f) - belly * 0.04f, toFeet, belly);
        for (int i = 0; i < 2; i++)
        {
            // Limp over the floor behind the head, and they sway a little after every step.
            Walker.Limb arm = body.Arms[i];
            float side = i == 0 ? -1f : 1f, sway = 0.07f * Mathf.Sin(gone * 4f + i * 1.3f);
            Vector3 aside = right * side, trails = Vector3.Lerp((-toFeet + aside * (0.5f + sway)).normalized, Vector3.down + aside * 0.15f, lift).normalized;
            Vector3 hand = arm.Upper.position + trails * (ArmStraight * (arm.Lower.localPosition.magnitude + arm.End.localPosition.magnitude));
            arm.Reach(hand - belly * ((Vector3.Dot(hand - floor, belly) - HandHigh) * (1f - lift)), aside, belly);
            Vector3 fingers = (trails - aside * 0.35f).normalized;
            arm.End.rotation = Quaternion.LookRotation(Vector3.Cross(-belly * side, -fingers), -fingers);
        }
    }

    static void Leg(Walker.Limb leg, Vector3 ankle, Vector3 toFeet, Vector3 belly)
    {
        leg.Reach(ankle, belly, belly);
        Vector3 shin = (leg.End.position - leg.Lower.position).normalized;
        leg.End.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(belly - toFeet * 0.3f, shin), -shin);
    }
}
