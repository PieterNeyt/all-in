using UnityEngine;

// As it was in 0.3.1: DinnerBodies.PoseSit, DinnerPoses.SitHost, NpcBody.Sit and EndingScene.Sit, word for word.
public static class Before
{
    public static void PoseSit(Walker walker, Vector3 floor, float turn, float seat, bool hasHands)
    {
        Quaternion heading = Quaternion.Euler(0f, turn, 0f);
        Vector3 forward = heading * Vector3.forward, right = heading * Vector3.right;
        walker.transform.SetPositionAndRotation(floor, heading);
        walker.Body.position = floor + Vector3.up * (seat + 0.12f);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            walker.Legs[i].Reach(floor + forward * 0.42f + right * (walker.Apart(i) + side * 0.03f) + Vector3.up * 0.085f, forward + Vector3.up, forward);
            walker.Legs[i].End.rotation = heading * Quaternion.Euler(0f, side * 8f, 0f);
            if (!hasHands) continue;
            Vector3 knee = walker.Legs[i].Lower.position + Vector3.up * 0.09f - forward * 0.05f;
            walker.Arms[i].Reach(knee, right * side - forward * 0.4f, forward);
        }
        if (hasHands) return;
        for (int i = 0; i < 2; i++) walker.Hand(i, walker.Body.position + forward * 0.42f + right * (i == 0 ? -1f : 1f) * 0.05f + Vector3.up * 0.4f, 0.5f);
    }

    public static void Still(Walker walker, Vector3 seat, bool isDriving)
    {
        Transform friend = walker.transform;
        friend.localPosition = seat - Vector3.up * (walker.Body.localPosition.y - 0.06f);
        for (int i = 0; i < 2; i++)
        {
            float inward = i == 0 ? 1f : -1f;
            walker.Legs[i].Upper.localRotation = Quaternion.Euler(-84f, 0f, 0f);
            walker.Legs[i].Lower.localRotation = Quaternion.Euler(86f, 0f, 0f);
            walker.Arms[i].Upper.localRotation = Quaternion.Euler(isDriving ? -52f : -22f, 0f, inward * -4f);
            walker.Arms[i].Lower.localRotation = Quaternion.Euler(isDriving ? -30f : -50f, 0f, inward * 14f);
        }
    }
}
