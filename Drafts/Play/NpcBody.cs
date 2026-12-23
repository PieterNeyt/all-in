using System;
using UnityEngine;

// What a friend does with their body, on every machine. Act and Seat come from Npc, or over the network; the rest follows from them.
// After Gait and Voice, which only know walking and talking.
[DefaultExecutionOrder(30)]
public class NpcBody : MonoBehaviour
{
    const float Sole = 0.085f, HipsAboveSeat = 0.12f, FlashAt = 1.5f, FlashTime = 0.14f;

    public Gait Gait;
    public Light Flash; // of the camera, only the tourist has one
    public AudioSource Click;
    public float FlashPower = 60f;

    // What has to be sent.
    [NonSerialized] public NpcAct Act;
    [NonSerialized] public float Seat = 0.46f;

    NpcAct last;
    float since, sitting;
    Vector3 before;

    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

    // Before Gait, that walks with these.
    void Update()
    {
        float past = since;
        since = Act == last ? since + Time.deltaTime : 0f;
        last = Act;
        Gait.Arms = Act switch
        {
            NpcAct.Photo or NpcAct.Pictures or NpcAct.Squats or NpcAct.Lift or NpcAct.Startled => Gait.Posture.Hold,
            NpcAct.Flex => Gait.Posture.Flex,
            NpcAct.Wink or NpcAct.Hips => Gait.Posture.Hips,
            _ => Gait.Posture.Hang,
        };
        Gait.Crouch = Mathf.MoveTowards(Gait.Crouch, Act switch
        {
            NpcAct.Squats => since > 1f ? 0.4f - 0.4f * Mathf.Cos((since - 1f) * 2f * Mathf.PI / 1.6f) : 0f,
            // Down, pull, pull, nothing.
            NpcAct.Lift => since < 3f ? 0.75f - (since > 1f ? 0.1f * Mathf.Abs(Mathf.Sin((since - 1f) * 3f)) : 0f) : 0f,
            NpcAct.Startled => 0.12f,
            _ => 0f,
        }, Time.deltaTime * 2.5f);
        // Through the pictures that were taken.
        if (Act == NpcAct.Pictures) (Gait.HasLook, Gait.LookAt) = (true, transform.position + transform.forward * 0.4f + Vector3.up * 0.8f);
        if (Flash == null) return;
        if (Act == NpcAct.Photo && past < FlashAt && since >= FlashAt) Click.Play();
        float flash = Act == NpcAct.Photo ? 1f - Mathf.Clamp01((since - FlashAt) / FlashTime) : 0f;
        Flash.enabled = flash > 0f && since >= FlashAt;
        Flash.intensity = FlashPower * flash;
    }

    void LateUpdate()
    {
        if (Act == NpcAct.Wink) Wink(Ease((since - 1f) / 0.09f) * Ease((1.5f - since) / 0.12f));
        // First back to the chair on their feet, and then down.
        bool isDown = Act == NpcAct.Sit && since > 0.4f && (transform.position - before).magnitude < 0.12f * Time.deltaTime;
        before = transform.position;
        sitting = Mathf.MoveTowards(sitting, isDown ? 1f : Act == NpcAct.Sit ? sitting : 0f, Time.deltaTime / 0.7f);
        if (sitting > 0f) Sit(Ease(sitting));
    }

    void Wink(float shut) => Gait.Face.Lids[0].localRotation = Quaternion.Slerp(Gait.Face.Lids[0].localRotation, Quaternion.Euler(78f, 0f, 0f), shut);

    // From how Gait lets them stand to the seat: hips down, feet in front, hands on the knees.
    void Sit(float much)
    {
        Walker walker = Gait.Walker;
        Vector3 forward = transform.forward, right = transform.right;
        var feet = new Vector3[2];
        for (int i = 0; i < 2; i++) feet[i] = walker.Legs[i].End.position;
        Vector3 hips = walker.Body.position;
        hips.y = transform.position.y + Seat + HipsAboveSeat;
        walker.Body.position = Vector3.Lerp(walker.Body.position, hips, much);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Vector3 foot = transform.position + forward * 0.42f + right * (walker.Apart(i) + side * 0.03f) + Vector3.up * Sole;
            walker.Legs[i].Reach(Vector3.Lerp(feet[i], foot, much), forward + Vector3.up, forward);
            walker.Legs[i].End.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(0f, side * 8f, 0f);
            Vector3 knee = walker.Legs[i].Lower.position + Vector3.up * 0.09f - forward * 0.05f;
            walker.Arms[i].Reach(Vector3.Lerp(walker.Arms[i].End.position, knee, much), right * side - forward * 0.4f, forward);
        }
    }
}
