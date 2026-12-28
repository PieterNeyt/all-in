using UnityEngine;

// How somebody sits in her cart and how he falls on a wet floor. Only how it looks, for every body on every computer.
public static class MaidBody
{
    const float Sole = 0.085f, OffFloor = 0.02f, HandHigh = 0.07f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float ThighOf(Walker body) => body.Legs[0].Lower.localPosition.magnitude;
    static float LegOf(Walker body) => ThighOf(body) + body.Legs[0].End.localPosition.magnitude;

    // On his behind between the brushes: knees up, feet over the edge before him, hands on both sides. Leans is from -1 to 1.
    public static void Sit(Stance to, Walker body, Transform seat, float leans)
    {
        float leg = LegOf(body), hips = Girth.Back(body) * 0.8f;
        Quaternion turn = seat.rotation * Quaternion.Euler(0f, 0f, -24f * leans);
        to.Hips = seat.position + seat.up * hips + seat.right * (0.06f * leans);
        to.Turn = turn * Quaternion.Euler(-22f, 0f, 0f);
        to.Head = to.Turn * Quaternion.Euler(18f, 0f, 0f);
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i);
            to.Ankles[i] = to.Hips + turn * V(side * 0.13f, 0.18f + 0.04f * side * leans, 1f).normalized * (leg * 0.84f);
            to.Knees[i] = turn * V(side * 0.25f, 1f, 0f);
            to.Feet[i] = turn * Quaternion.Euler(-38f, side * 12f, 0f);
            to.Hands[i] = turn * Quaternion.LookRotation(V(0f, 0.2f, 1f), Vector3.up) * Quaternion.Euler(0f, side * 10f, 0f);
            to.Elbows[i] = turn * V(side, 0.2f, -0.7f);
            to.Wrists[i] = to.Shoulder(body, i) + turn * V(side * 0.35f, -0.75f, 0.35f).normalized * (body.ArmLength * 0.8f);
        }
    }

    // Flat on his back with both legs in the air. Feet is the floor where he slipped, faces the way he slides.
    public static void Lie(Stance to, Walker body, Vector3 feet, Quaternion faces, float kicks)
    {
        float leg = LegOf(body);
        to.Turn = faces * Quaternion.Euler(-84f, 0f, 0f);
        to.Hips = feet + Vector3.up * (Girth.Back(body) + OffFloor) + faces * V(0f, 0f, 0.15f);
        to.Head = to.Turn * Quaternion.Euler(26f, 0f, 0f);
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i);
            to.Ankles[i] = to.Hips + faces * V(side * (0.16f + 0.05f * i), 0.72f - 0.14f * i + 0.08f * Mathf.Sin(kicks + i * 2f), 0.62f + 0.1f * i) * (leg * 0.93f);
            to.Knees[i] = faces * V(side * 0.2f, 1f, -0.4f);
            to.Feet[i] = faces * Quaternion.Euler(-62f, side * 14f, 0f);
            Vector3 hand = to.Shoulder(body, i) + faces * V(side, 0f, 0.25f).normalized * (body.ArmLength * 0.92f);
            hand.y = feet.y + HandHigh;
            to.Wrists[i] = hand;
            to.Elbows[i] = faces * V(0f, 0.6f, -1f);
            to.Hands[i] = Quaternion.LookRotation(faces * V(0f, 1f, 0f), faces * V(-side, 0f, -0.25f));
        }
    }

    // On the way up: on his behind, a hand on the floor behind him.
    public static void SitsUp(Stance to, Walker body, Vector3 feet, Quaternion faces)
    {
        float thigh = ThighOf(body);
        to.Turn = faces * Quaternion.Euler(-18f, 0f, 0f);
        to.Hips = feet + Vector3.up * (Girth.Back(body) * 0.9f + OffFloor);
        to.Head = faces * Quaternion.Euler(8f, 0f, 0f);
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i);
            Vector3 ankle = to.Hips + faces * V(side * 0.15f, 0f, thigh * (i == 0 ? 0.95f : 1.25f));
            ankle.y = feet.y + Sole;
            (to.Ankles[i], to.Knees[i], to.Feet[i]) = (ankle, faces * V(side * 0.3f, 1f, 0.2f), faces * Quaternion.Euler(0f, side * 9f, 0f));
            Vector3 hand = to.Shoulder(body, i) + faces * V(side * 0.35f, -1f, -0.45f).normalized * (body.ArmLength * 0.95f);
            hand.y = Mathf.Max(hand.y, feet.y + HandHigh);
            to.Wrists[i] = hand;
            to.Elbows[i] = faces * V(side, 0f, -0.6f);
            to.Hands[i] = Quaternion.LookRotation(faces * V(side * 0.4f, 1f, -0.3f), faces * V(-side * 0.35f, 0.3f, 0.45f));
        }
    }
}
