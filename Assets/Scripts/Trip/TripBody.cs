using System;
using UnityEngine;

// What a trip does to a body, for everybody who sees it: the hand to the mouth, and during the finale on tiptoe with the head back and the mouth open.
// After Gait, Bags and Voice, which pose it first; before Tripping, which may do more.
[DefaultExecutionOrder(44)]
public class TripBody : MonoBehaviour
{
    // The heel comes up around the ball of the foot, see Walker.
    const float Ball = 0.1f, Sole = 0.085f, HeelUp = 50f, HeadBack = 52f, Rises = 1.6f, Falls = 0.5f, Sways = 1.4f;
    const float UpAt = 0.45f, DownAt = 0.7f;
    static readonly Vector3 Mouth = new Vector3(-0.03f, -0.15f, 0.24f), Low = new Vector3(-0.17f, -0.36f, 0.34f);

    // What the hand holds: of every body one of each TripKind.
    public GameObject[] Bites;

    readonly Walker[] walkers = new Walker[Crew.Most];
    readonly Face[] faces = new Face[Crew.Most];

    void Start()
    {
        for (int i = 0; i < Crew.Most; i++) (walkers[i], faces[i]) = (Crew.Now.Bodies[i].GetComponentInChildren<Walker>(true), Crew.Now.Bodies[i].GetComponentInChildren<Face>(true));
    }

    void LateUpdate()
    {
        for (int i = 0; i < Crew.Most; i++)
        {
            float at = Crew.Now.Bodies[i].gameObject.activeSelf && !Hunter.Now.IsHidden(i) ? Trips.Now.SecondsOf(i) : -1f;
            bool isEating = at >= 0f && at < TripRules.Eats;
            int bite = i * TripRules.Kinds + (int)Trips.Now.KindOf(i);
            if (isEating) Eat(walkers[i], Crew.Now.Bodies[i], Bites[bite].transform, at / TripRules.Eats);
            bool hasBite = isEating && at / TripRules.Eats < DownAt;
            for (int k = i * TripRules.Kinds; k < (i + 1) * TripRules.Kinds; k++) if (Bites[k].activeSelf != (hasBite && k == bite)) Bites[k].SetActive(hasBite && k == bite);
            int acts = Trips.Now.State.Acts[i];
            if (TripRules.IsRapt(at, acts) && i != Crew.Now.Me) Rapt(walkers[i], faces[i], Mathf.SmoothStep(0f, 1f, Mathf.Min((at - TripRules.EndingFrom(acts)) / Rises, (TripRules.WakesAt(acts) - at) / Falls)), Time.time + i * 3f);
        }
    }

    // With the left: the right hand may hold something.
    static void Eat(Walker walker, Player player, Transform bite, float t)
    {
        float up = Mathf.SmoothStep(0f, 1f, t / UpAt) * Mathf.SmoothStep(0f, 1f, (1f - t) / (1f - DownAt));
        Transform eye = player.Eye;
        Quaternion view = Quaternion.Euler(-player.State.Up, player.transform.eulerAngles.y, 0f);
        Vector3 at = walker.Has(0, eye.position + view * Vector3.Lerp(Low, Mouth, up), view * Quaternion.LookRotation(new Vector3(0.9f, 0.3f, 0.2f), new Vector3(0.2f, -0.2f, -1f)), true);
        bite.SetPositionAndRotation(at, view * Quaternion.Euler(-20f, 0f, 25f));
    }

    public static void Rapt(Walker walker, Face face, float much, float time)
    {
        Transform root = walker.transform;
        Vector3 forward = root.forward, right = root.right;
        float heel = HeelUp * much, up = Mathf.Sin(heel * Mathf.Deg2Rad), flat = 1f - Mathf.Cos(heel * Mathf.Deg2Rad);
        Vector3 lift = forward * (Ball * flat + Sole * up) + Vector3.up * (Ball * up - Sole * flat);
        Vector3 left = walker.Legs[0].End.position + lift, other = walker.Legs[1].End.position + lift;
        Quaternion leftTurn = walker.Legs[0].End.rotation, otherTurn = walker.Legs[1].End.rotation;
        // The toes hold him, so the rest goes slowly around above them.
        walker.Body.position += lift + right * (Mathf.Sin(time * 0.9f) * 0.012f * much);
        walker.Body.rotation = Quaternion.AngleAxis(Mathf.Sin(time * 0.9f) * Sways * much, forward) * Quaternion.AngleAxis(-9f * much, right) * walker.Body.rotation;
        walker.Legs[0].Reach(left, forward, forward);
        walker.Legs[1].Reach(other, forward, forward);
        (walker.Legs[0].End.rotation, walker.Legs[1].End.rotation) = (Quaternion.AngleAxis(heel, right) * leftTurn, Quaternion.AngleAxis(heel, right) * otherTurn);
        Quaternion back = root.rotation * Quaternion.Euler(-HeadBack + 3f * Mathf.Sin(time * 0.7f), 4f * Mathf.Sin(time * 0.43f), 0f);
        walker.Head.rotation = Quaternion.Slerp(walker.Head.rotation, back, much);
        face.Show(1.5f * much, 0.3f * much, much, new Vector2(0f, 25f * much), 0f);
    }
}
