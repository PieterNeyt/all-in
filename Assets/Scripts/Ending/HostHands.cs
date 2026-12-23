using System;
using UnityEngine;

// What the host does at the end and nowhere else: he waves, looks at his hand, and sits down at his own table. After HostActor.
[DefaultExecutionOrder(12)]
public class HostHands : MonoBehaviour
{
    const float Shin = 0.42f, Knee = 0.44f, Bites = 1.6f;

    public Gait Gait;
    // In his right hand, only while he eats.
    public Transform Meal;

    // See EscapeState.HostWave.
    [NonSerialized] public int Wave;
    // Where his hips are when he sits. Its z is ahead.
    [NonSerialized] public Transform Seat;
    // He is there, but nobody sees him.
    [NonSerialized] public bool IsUnseen;
    [NonSerialized] public bool IsEating;

    Renderer[] parts;
    bool wasUnseen;

    void Awake() => parts = Gait.GetComponentsInChildren<Renderer>(true);

    // Beside the head, slowly from left to right and back.
    public static void Raise(Walker walker, int hand, float time)
    {
        Transform body = walker.transform;
        float side = hand == 0 ? -1f : 1f;
        walker.Hand(hand, walker.Arms[hand].Upper.position + Vector3.up * 0.36f + body.right * (side * 0.2f + Mathf.Sin(time * 5f) * 0.1f) + body.forward * 0.14f, 1f);
    }

    void LateUpdate()
    {
        if (IsUnseen != wasUnseen) foreach (Renderer part in parts) part.forceRenderingOff = IsUnseen;
        wasUnseen = IsUnseen;
        if (Meal != null && Meal.gameObject.activeSelf != IsEating) Meal.gameObject.SetActive(IsEating);
        if (!Gait.gameObject.activeSelf) return;
        Walker walker = Gait.Walker;
        if (Seat != null) Sit(walker);
        if (IsEating) Eat(walker);
        if (Wave == 1 || Wave == 3) Raise(walker, Wave == 1 ? 1 : 0, Time.time);
        if (Wave == 2)
        {
            Vector3 palm = walker.Head.position + walker.transform.forward * 0.3f + walker.transform.right * 0.12f - Vector3.up * 0.06f;
            walker.Hand(1, palm, 0.6f);
            walker.Head.rotation = Quaternion.LookRotation(palm - walker.Head.position - Vector3.up * 0.1f);
        }
    }

    // A small bite now and then, and a hand below it for the crumbs. He looks at you meanwhile.
    void Eat(Walker walker)
    {
        Transform head = walker.Head, body = walker.Body;
        float bite = Mathf.Pow(Mathf.Clamp01(Mathf.Sin(Time.time * Bites)), 0.6f);
        Vector3 mouth = head.position + head.up * 0.05f + head.forward * 0.21f, low = body.position + body.up * 0.4f + body.forward * 0.31f + body.right * 0.05f;
        Vector3 meal = Vector3.Lerp(low, mouth, bite);
        Meal.SetPositionAndRotation(meal, Quaternion.LookRotation(-body.forward, body.up));
        walker.Hand(1, meal + body.right * 0.06f - body.up * 0.1f, 0.7f);
        walker.Hand(0, meal - body.right * 0.05f - body.up * 0.17f, 0.7f);
    }

    void Sit(Walker walker)
    {
        walker.Body.SetPositionAndRotation(Seat.position, Seat.rotation);
        for (int i = 0; i < 2; i++)
        {
            Vector3 foot = walker.Legs[i].Upper.position + Seat.forward * Knee - Vector3.up * Shin;
            walker.Legs[i].Reach(foot, Seat.forward + Vector3.up, Seat.forward);
            walker.Legs[i].End.rotation = Seat.rotation;
        }
    }
}
