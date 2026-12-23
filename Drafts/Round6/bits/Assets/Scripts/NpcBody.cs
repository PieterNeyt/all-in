using System;
using UnityEngine;

// What a friend does with their body, on every machine. Act and Seat come from Npc, or over the network; the rest follows from them.
// After Gait and Voice, which only know walking and talking.
[DefaultExecutionOrder(30)]
public class NpcBody : MonoBehaviour
{
    const float Sole = 0.085f, HipsAboveSeat = 0.12f, FlashTime = 0.14f, Fades = 0.3f, Finds = 1.6f;
    static readonly Vector3 InPalm = new Vector3(-0.026f, -0.1f, 0f);
    static readonly float[] OneFlash = { 1.5f }, TwoFlashes = { 1.6f, 3.3f }, NoFlash = new float[0];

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

    // The bit that shows, also while it fades after it was broken off.
    NpcAct shown;
    float shownFor, much;
    NpcProp prop;
    Vector3 wood;

    bool IsBro => Gait.Walker.Who == Speaker.Bro;

    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

    // Before Gait, that walks with these.
    void Update()
    {
        float past = since;
        since = Act == last ? since + Time.deltaTime : 0f;
        last = Act;
        Gait.Arms = Act switch
        {
            NpcAct.Photo or NpcAct.CloseUp or NpcAct.Pictures or NpcAct.Squats or NpcAct.Startled => Gait.Posture.Hold,
            NpcAct.Flex => Gait.Posture.Flex,
            NpcAct.Wink or NpcAct.Hips => Gait.Posture.Hips,
            _ => Gait.Posture.Hang,
        };
        Gait.Crouch = Mathf.MoveTowards(Gait.Crouch, Act switch
        {
            NpcAct.Squats => since > 1f ? 0.4f - 0.4f * Mathf.Cos((since - 1f) * 2f * Mathf.PI / 1.6f) : 0f,
            NpcAct.Startled => 0.12f,
            _ => NpcPose.Of(Act, since, IsBro).Low,
        }, Time.deltaTime * 2.5f);
        // Through the pictures that were taken.
        if (Act == NpcAct.Pictures) (Gait.HasLook, Gait.LookAt) = (true, transform.position + transform.forward * 0.4f + Vector3.up * 0.8f);
        foreach (float hit in NpcPose.Hits(Act)) if (past < hit && since >= hit) Mixer.Here.Play("Wood knock", wood, 0.5f);
        if (Flash == null) return;
        float flash = 0f;
        foreach (float at in Act == NpcAct.Photo ? OneFlash : Act == NpcAct.CloseUp ? TwoFlashes : NoFlash)
        {
            if (past < at && since >= at) Click.Play();
            if (since >= at) flash = 1f - Mathf.Clamp01((since - at) / FlashTime);
        }
        Flash.enabled = flash > 0f;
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
        Play(Time.deltaTime);
    }

    void Play(float delta)
    {
        much = Mathf.MoveTowards(much, Act == shown && NpcPose.Has(shown) ? 1f : 0f, delta / Fades);
        if (Act != shown && much <= 0f)
        {
            shown = Act;
            if (!NpcPose.Has(shown)) return;
            prop = NpcProp.Nearest(shown, transform.position, Finds);
            wood = Wood();
            much = Mathf.Min(1f, delta / Fades);
        }
        if (much <= 0f) return;
        shownFor = Act == shown ? since : shownFor + delta;
        Show(NpcPose.Of(shown, shownFor, IsBro), Ease(much));
    }

    // The nearest top of something in front of them that a hand can lie on.
    Vector3 Wood()
    {
        Vector3 shoulder = Gait.Walker.Arms[1].Upper.position, forward = transform.forward;
        for (float far = 0.3f; far < 0.85f; far += 0.05f)
        {
            if (!Physics.Raycast(shoulder + forward * far + Vector3.up * 0.4f, Vector3.down, out RaycastHit hit, 1.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.point.y < transform.position.y + 0.3f) continue;
            return hit.point + forward * 0.07f + Vector3.up * 0.03f;
        }
        return shoulder + forward * 0.45f - Vector3.up * 0.4f;
    }

    // Over what Gait has shown: the body bends in the hips, the feet stay where they stand, and the hands go where they have to be.
    void Show(NpcPose pose, float share)
    {
        Walker walker = Gait.Walker;
        Quaternion heading = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        Vector3 forward = heading * Vector3.forward;
        var ankles = new (Vector3 at, Quaternion turn, Vector3 knee)[2];
        for (int i = 0; i < 2; i++)
        {
            Walker.Limb leg = walker.Legs[i];
            ankles[i] = (leg.End.position, leg.End.rotation, leg.Lower.position - (leg.Upper.position + leg.End.position) / 2f + forward * 0.02f);
        }
        walker.Body.SetPositionAndRotation(walker.Body.position + forward * (pose.Ahead * share), heading * Quaternion.Euler(pose.Tilt * share) * Quaternion.Inverse(heading) * walker.Body.rotation);
        for (int i = 0; i < 2; i++)
        {
            Bend(walker.Legs[i], ankles[i].at, ankles[i].knee);
            walker.Legs[i].End.rotation = ankles[i].turn;
        }
        // The head stays upright as far as it can.
        walker.Head.rotation = heading * Quaternion.Euler(pose.Head * share) * Quaternion.Inverse(heading) * Quaternion.Slerp(walker.Head.rotation, heading * Quaternion.Euler(-pose.Tilt * share) * Quaternion.Inverse(heading) * walker.Head.rotation, 0.6f);

        bool isHeld = prop != null && shown == Act && shownFor > (shown == NpcAct.Curl ? NpcPose.CurlFrom : NpcPose.StampFrom) && shownFor < (shown == NpcAct.Curl ? NpcPose.CurlUntil : NpcPose.StampUntil);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Walker.Limb arm = walker.Arms[i];
            NpcHand hand = i == 0 ? pose.Left : pose.Right;
            Vector3 Out(Vector3 v) => heading * new Vector3(v.x * side, v.y, v.z);
            Vector3 place = arm.Upper.position + Out(hand.Place) * (arm.Lower.localPosition.magnitude + arm.End.localPosition.magnitude);
            if (i == 1) place = Vector3.Lerp(place, Touched() + Vector3.up * pose.Lift, pose.Touch);
            place = Vector3.Lerp(place, walker.Legs[i].Lower.position + Vector3.up * 0.09f + forward * 0.05f, pose.Knees);
            float most = Mathf.Max(hand.Much, pose.Knees) * share;
            if (most <= 0f) continue;
            Quaternion open = arm.End.rotation;
            Bend(arm, Vector3.Lerp(arm.End.position, place, most), Out(Vector3.Lerp(hand.Elbow, new Vector3(1f, 0f, -0.3f), pose.Knees)));
            if (hand.Much > pose.Knees) arm.End.rotation = Quaternion.Slerp(open, Held(Out(hand.Fingers), Out(hand.Palm), side), most);
        }
        if (isHeld) prop.Carry(walker.Arms[1].End.TransformPoint(InPalm), walker.Arms[1].End.rotation, heading);
    }

    // What the right hand goes to: first the thing, then the wood, and at the end back to where the thing belongs.
    Vector3 Touched()
    {
        if (prop == null) return wood;
        Vector3 grip = prop.HomeGrip + Vector3.up * 0.09f;
        return shown == NpcAct.Curl ? grip : Vector3.Lerp(grip, wood + Vector3.up * 0.13f, Ease((shownFor - NpcPose.StampFrom) / 0.3f) * Ease((NpcPose.StampUntil - shownFor) / 0.3f));
    }

    // Bones turn with the knee or the elbow, so that they do not flip when they point forward.
    static void Bend(Walker.Limb limb, Vector3 target, Vector3 to)
    {
        limb.Reach(target, to, to);
        Vector3 upper = limb.Lower.position - limb.Upper.position, lower = limb.End.position - limb.Lower.position, axis = Vector3.Cross(to, limb.End.position - limb.Upper.position).normalized;
        limb.Upper.rotation = Quaternion.LookRotation(Vector3.Cross(upper, axis), -upper);
        limb.Lower.rotation = Quaternion.LookRotation(Vector3.Cross(lower, axis), -lower);
    }

    // The hand model hangs with its fingers down, the palm towards the leg and the thumb in front.
    static Quaternion Held(Vector3 fingers, Vector3 palm, float side)
    {
        Vector3 up = -fingers.normalized, across = -side * Vector3.ProjectOnPlane(palm, up).normalized;
        return Quaternion.LookRotation(Vector3.Cross(across, up), up);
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
