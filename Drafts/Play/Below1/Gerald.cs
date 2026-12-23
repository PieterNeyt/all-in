using System;
using UnityEngine;

// Gerald in his poses. He flies in over your heads from the side where the air is fresh, lands in the corridor on the left and holds his stick across it.
// Everything comes from what he does and since when, so that it is the same on both computers.
[DefaultExecutionOrder(15)]
public class Gerald : MonoBehaviour
{
    // Where his hips are, in x and z of the tunnel. From dark to standing, and back.
    // Below every arch he has to duck, over the junction there is room.
    static readonly float[] ComesAt = { 0f, 0.13f, 0.32f, 0.4f, 0.48f, 0.63f, 0.73f, 0.85f, 1f }, LeavesAt = { 0f, 0.1f, 0.22f, 0.32f, 0.42f, 0.56f, 0.65f, 0.71f, 0.89f, 1f };
    static readonly Vector3[] Comes = { V(8.5f, 2.9f, 5.1f), V(8.5f, 1.64f, 3.9f), V(8.45f, 1.66f, 1.6f), V(8f, 1.78f, 0.6f), V(7.1f, 1.66f, 0.2f), V(5.3f, 1.68f, 0.2f), V(4f, 2.25f, 0.2f), V(2.5f, 1.35f, 0.4f), Stand };
    static readonly Vector3[] Leaves = { Stand, V(1.55f, 0.66f, 0.72f), V(2.5f, 1.35f, 0.4f), V(4f, 2.25f, 0.2f), V(5.3f, 1.68f, 0.2f), V(7.1f, 1.66f, 0.2f), V(8f, 1.78f, 0.6f), V(8.45f, 1.66f, 1.6f), V(8.5f, 1.64f, 3.9f), V(8.5f, 3f, 5.1f) };
    // Seen from where he stands: the way with the fresh air.
    static readonly Vector3 Air = V(7f, 1.5f, 0.2f);
    const float Hips = 0.79f, Beats = 2.3f, Prone = 68f, Sinks = 0.165f;
    static Vector3 Stand => V(1.55f, Hips, 0.7f);

    // Angles in degrees; the rest from 0 to 1.
    struct Pose
    {
        public float Prone, Fold, Flap, ArmR, ArmL, ElbowL, Stick, Slump, Crouch, Legs;

        public static Pose Toward(Pose a, Pose b, float t) => new Pose
        {
            Prone = Mathf.Lerp(a.Prone, b.Prone, t), Fold = Mathf.Lerp(a.Fold, b.Fold, t), Flap = b.Flap, ArmR = Mathf.Lerp(a.ArmR, b.ArmR, t), ArmL = Mathf.Lerp(a.ArmL, b.ArmL, t), ElbowL = Mathf.Lerp(a.ElbowL, b.ElbowL, t),
            Stick = Mathf.Lerp(a.Stick, b.Stick, t), Slump = Mathf.Lerp(a.Slump, b.Slump, t), Crouch = Mathf.Lerp(a.Crouch, b.Crouch, t), Legs = Mathf.Lerp(a.Legs, b.Legs, t),
        };
    }

    public Transform Body, Head, StickEnd;
    // Left, right.
    public Transform[] Wings, UpperArms, LowerArms, UpperLegs, LowerLegs, Lids;
    // Three of every wing, the left ones first.
    public Transform[] Fans;
    public Renderer[] Parts;

    Pose pose;
    Quaternion[] lidRests;
    Quaternion look = Quaternion.identity;
    Vector3 stickRest;
    float untilBlink = 2f, blinking = 1f;
    int beat;
    bool isShown = true;
    GeraldDoes did;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    void Awake()
    {
        lidRests = Array.ConvertAll(Lids, l => l.localRotation);
        stickRest = StickEnd.localPosition;
        Seen(false);
    }

    void Seen(bool isSeen)
    {
        if (isSeen == isShown) return;
        isShown = isSeen;
        foreach (Renderer part in Parts) part.enabled = isSeen;
    }

    // Since: how long he does this. LookAt: the eyes of whoever is closest.
    public void Show(GeraldDoes what, int tunnel, float since, Vector3 lookAt, float delta)
    {
        bool isNew = what != did;
        did = what;
        Seen(what != GeraldDoes.Away);
        if (what == GeraldDoes.Away) return;
        bool isComing = what == GeraldDoes.Comes, isLeaving = what == GeraldDoes.Leaves, isFlying = isComing || isLeaving;
        float t = isFlying ? Mathf.Clamp01(since / (isComing ? CellarRules.ComesSeconds : CellarRules.LeavesSeconds)) : 1f;
        Vector3 hips = !isFlying ? Stand : isComing ? On(ComesAt, Comes, t) : On(LeavesAt, Leaves, t), ahead = Vector3.zero;
        if (isFlying) ahead = (isComing ? On(ComesAt, Comes, Mathf.Min(1f, t + 0.02f)) : On(LeavesAt, Leaves, Mathf.Min(1f, t + 0.02f))) - hips;

        // Towards the junction, that is 90 in the tunnel.
        float turn = 90f;
        if (isFlying && new Vector2(ahead.x, ahead.z).sqrMagnitude > 1e-6f) turn = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg;
        // In the mouth of the corridor he spins around, like a parasol that somebody lets go.
        if (isComing) turn = Mathf.LerpAngle(turn, 90.01f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.74f, 0.96f, t)));
        if (isLeaving && t < 0.12f) turn = 90f;

        Pose wanted = isFlying ? Flying(isComing, t, since) : Standing(what, since);
        bool isJump = isNew && since > 0.5f;
        pose = isJump ? wanted : Pose.Toward(pose, wanted, 1f - Mathf.Exp((isFlying ? -11f : -5f) * delta));
        hips.y -= pose.Crouch * Sinks;
        transform.SetPositionAndRotation(CellarMap.World(tunnel, hips) - Vector3.up * Hips, Quaternion.Euler(0f, turn + CellarMap.Turned, 0f));
        Set();
        LookAround(what, tunnel, since, lookAt, delta);
        if (isFlying) Sound(isNew && !isJump, isComing, t, since);
    }

    Pose Flying(bool isComing, float t, float since)
    {
        // How much he lies on the air, and how far the parasols are open: hardly in the narrow parts.
        float lies = isComing ? Mathf.InverseLerp(0f, 0.1f, t) * Mathf.InverseLerp(0.9f, 0.72f, t) : Mathf.InverseLerp(0.12f, 0.32f, t);
        float landed = isComing ? Mathf.InverseLerp(0.88f, 1f, t) : Mathf.InverseLerp(0.12f, 0.04f, t);
        float narrow = Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 4f)) * 0.25f + 0.15f;
        return new Pose
        {
            Prone = Prone * lies, Fold = Mathf.Lerp(narrow, 1f, landed), Flap = Mathf.Sin(since * Beats * 2f * Mathf.PI) * 38f * (1f - landed), ArmR = Mathf.Lerp(18f, 90f, isComing ? landed : 0f), ArmL = 20f, ElbowL = 25f,
            Stick = isComing ? landed : 0f, Crouch = isComing ? Mathf.Sin(landed * Mathf.PI) : Mathf.InverseLerp(0f, 0.1f, t) * Mathf.InverseLerp(0.2f, 0.12f, t), Legs = lies,
        };
    }

    static Pose Standing(GeraldDoes what, float since)
    {
        var pose = new Pose { Fold = 1f, ArmR = 90f, ArmL = 38f, ElbowL = 95f, Stick = 1f };
        if (what == GeraldDoes.Sighs && since < CellarRules.SighSeconds - 0.7f) (pose.ArmR, pose.ArmL, pose.ElbowL, pose.Slump, pose.Stick) = (24f, 6f, 8f, 1f, 0.3f);
        if (what == GeraldDoes.Listens && since > 0.8f) (pose.ArmR, pose.ArmL, pose.ElbowL, pose.Slump, pose.Stick) = (15f, 6f, 10f, 0.35f, 0f);
        return pose;
    }

    void Set()
    {
        Body.localPosition = Vector3.up * Hips;
        Body.localRotation = Quaternion.Euler(pose.Prone + pose.Slump * 11f, 0f, 0f);
        StickEnd.localPosition = Vector3.Lerp(new Vector3(stickRest.x, -0.12f, stickRest.z), stickRest, pose.Stick);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f, flutter = Mathf.Sin(Time.time * 9f + i * 2f) * 7f * pose.Legs;
            // Shut they hang behind him, like umbrellas in a stand.
            Wings[i].localRotation = Quaternion.Euler(0f, side * (75f * pose.Fold + pose.Flap), side * -65f * pose.Fold);
            for (int k = 0; k < 3; k++) Fans[i * 3 + k].localRotation = Quaternion.Euler(0f, 0f, side * 43f * k * pose.Fold);
            UpperArms[i].localRotation = Quaternion.Euler(0f, 0f, side * (i == 0 ? pose.ArmL : pose.ArmR));
            LowerArms[i].localRotation = Quaternion.Euler(0f, 0f, i == 0 ? pose.ElbowL : 0f);
            UpperLegs[i].localRotation = Quaternion.Euler(12f * pose.Legs + flutter - 40f * pose.Crouch, 0f, 0f);
            LowerLegs[i].localRotation = Quaternion.Euler(20f * pose.Legs + 75f * pose.Crouch, 0f, 0f);
        }
    }

    void LookAround(GeraldDoes what, int tunnel, float since, Vector3 lookAt, float delta)
    {
        // To the fresh air, at you, and to the fresh air again.
        bool isAway = what == GeraldDoes.Listens && (since < 3f || since > 6f);
        Vector3 way = Body.InverseTransformDirection((isAway ? CellarMap.World(tunnel, Air) : lookAt) - Head.position);
        Quaternion wanted = Quaternion.identity;
        // Lying on the air he looks where he goes.
        if (pose.Prone > 20f) wanted = Quaternion.Euler(-pose.Prone * 0.7f, 0f, 0f);
        else if (what == GeraldDoes.Sighs && since < CellarRules.SighSeconds - 0.7f) wanted = Quaternion.Euler(26f, 0f, 0f);
        else if (way.sqrMagnitude > 0.01f)
        {
            float across = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -72f, 72f), up = Mathf.Clamp(-Mathf.Asin(way.normalized.y) * Mathf.Rad2Deg, -25f, 30f);
            wanted = Quaternion.Euler(up, across, what == GeraldDoes.Bars ? Mathf.Sin(Time.time * 1.3f) * 5f : 0f);
        }
        look = Quaternion.Slerp(look, wanted, 1f - Mathf.Exp(-5f * delta));
        Head.localRotation = look;

        untilBlink -= delta;
        blinking += delta / 0.22f;
        if (untilBlink < 0f) (untilBlink, blinking) = (UnityEngine.Random.Range(1.5f, 5f), 0f);
        float shut = blinking < 1f ? Mathf.Sin(blinking * Mathf.PI) : 0f;
        // The one eye is always a little later than the other.
        for (int i = 0; i < 2; i++) Lids[i].localRotation = Quaternion.Slerp(lidRests[i], Quaternion.Euler(60f, 0f, 0f), i == 0 ? shut : shut * shut);
    }

    void Sound(bool isNew, bool isComing, float t, float since)
    {
        if (isNew) (beat, _) = (0, Mixer.Here.Play("Canvas creaks", Body.position, 1f));
        int now = Mathf.FloorToInt(since * Beats);
        if (now <= beat || t > 0.9f) return;
        beat = now;
        AudioSource clap = Mixer.Here.Play("Cloth slides", Body.position, 0.8f);
        clap.pitch = UnityEngine.Random.Range(1.3f, 1.6f);
        if (isComing && t > 0.8f) Mixer.Here.Step(transform.position, 1f);
    }

    // A smooth line through the points.
    static Vector3 On(float[] at, Vector3[] points, float t)
    {
        int i = 0;
        while (i < at.Length - 2 && t > at[i + 1]) i++;
        float length = at[i + 1] - at[i], s = Mathf.Clamp01((t - at[i]) / length), s2 = s * s, s3 = s2 * s;
        return points[i] * (2f * s3 - 3f * s2 + 1f) + points[i + 1] * (3f * s2 - 2f * s3) + Slope(at, points, i) * (length * (s3 - 2f * s2 + s)) + Slope(at, points, i + 1) * (length * (s3 - s2));
    }

    static Vector3 Slope(float[] at, Vector3[] points, int i) => i == 0 || i == at.Length - 1 ? Vector3.zero : (points[i + 1] - points[i - 1]) / (at[i + 1] - at[i - 1]);
}
