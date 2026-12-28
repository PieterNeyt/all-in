using System;
using UnityEngine;

// What a hand has: a point on the bone and the way that goes on, how thick it is there, where the back of the hand is and where the fingers go over it.
public struct MinionGrip
{
    public Vector3 At, Along, Palm, Over;
    public float Thick;
}

// One moment of a minion. Hips, Turn and Head are in his own places, feet and hands in the world.
public class MinionPose
{
    public Vector3 Hips;
    public Quaternion Turn, Head;
    // Degrees that his mouth is open, how far the neck comes out, and what his eyes keep on.
    public float Jaw, Neck;
    public Vector3 Eyes;
    public readonly Vector3[] Ankles = new Vector3[2], Knees = new Vector3[2], Wrists = new Vector3[2], Elbows = new Vector3[2];
    public readonly Quaternion[] Feet = new Quaternion[2], Hands = new Quaternion[2];
    // From 0, open, to 1, all the way around something this thick.
    public readonly float[] Shut = new float[2], Thick = { 0.04f, 0.04f };
    // A foot or a hand that may not let go: the body comes along instead.
    public readonly bool[] Holds = new bool[2];
    // What is seen as the floor at a place in the world: a foot and a hand stand on a step, and not on the line over the steps.
    public Func<Vector3, Vector3> Floor = place => place;
}

// All parts of one minion in the scene, measured from MinionModels.
public class MinionRig
{
    public const float Straight = 0.985f;
    // How much longer the threads between his teeth get.
    const float Pulled = 2.3f;

    public readonly Transform Root, Body, Head, Jaw, Strings;
    public readonly Transform[] Eyes, UpperLegs, LowerLegs, Feet, UpperArms, LowerArms, Hands, Fingers, Tips, Thumbs;
    readonly Vector3 neck;
    readonly float leg, arm;

    // Gore is the setting: on Less his skin is whole and nothing of him is wet.
    public MinionRig(Transform root, bool gore)
    {
        (Root, Body) = (root, root.Find("Body"));
        Head = Body.Find("Head");
        (Jaw, Strings, neck) = (Head.Find("Jaw"), Head.Find("Strings"), Head.localPosition);
        Transform[] Both(Transform[] parents, string name) => new[] { parents[0].Find(name + " L"), parents[1].Find(name + " R") };
        Transform[] body = { Body, Body }, head = { Head, Head };
        Eyes = Both(head, "Eye");
        LowerLegs = Both(UpperLegs = Both(body, "Upper leg"), "Lower leg");
        Feet = Both(LowerLegs, "Foot");
        LowerArms = Both(UpperArms = Both(body, "Upper arm"), "Lower arm");
        Hands = Both(LowerArms, "Hand");
        Tips = Both(Fingers = Both(Hands, "Fingers"), "Fingertips");
        Thumbs = Both(Hands, "Thumb");
        leg = LowerLegs[0].localPosition.magnitude;
        arm = LowerArms[0].localPosition.magnitude;
        foreach (Transform part in new[] { Body, Head, Jaw, Strings, LowerArms[0], LowerArms[1], Hands[0], Hands[1] })
        {
            part.Find("Torn").gameObject.SetActive(gore);
            Transform whole = part.Find("Whole");
            if (whole != null) whole.gameObject.SetActive(!gore);
        }
    }

    public void Put(MinionPose now)
    {
        float size = Root.localScale.x;
        Body.localPosition = now.Hips;
        Body.localRotation = now.Turn;
        // What holds, holds: the weight pulls the body along. The feet have the last word.
        for (int i = 0; i < 6; i++)
        {
            for (int k = 0; k < 2; k++) if (now.Holds[k]) Follow(UpperArms[k], now.Wrists[k], 2f * arm * size * Straight);
            for (int k = 0; k < 2; k++) Follow(UpperLegs[k], now.Ankles[k], 2f * leg * size * Straight);
        }
        Head.localPosition = neck + Vector3.up * now.Neck;
        Head.localRotation = now.Head;
        Jaw.localRotation = Quaternion.Euler(now.Jaw, 0f, 0f);
        Strings.localScale = new Vector3(1f, 1f + Pulled * Mathf.Sin(now.Jaw * Mathf.Deg2Rad), 1f);
        for (int k = 0; k < 2; k++)
        {
            Eyes[k].localRotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.Inverse(Head.rotation) * Quaternion.LookRotation(now.Eyes - Eyes[k].position), 38f);
            Reach(UpperLegs[k], LowerLegs[k], now.Ankles[k], now.Knees[k], leg * size, 1f);
            Feet[k].rotation = now.Feet[k];
            Reach(UpperArms[k], LowerArms[k], now.Wrists[k], now.Elbows[k], arm * size, -1f);
            Hands[k].rotation = now.Hands[k];
            Close(k, now.Shut[k], now.Thick[k]);
        }
    }

    void Follow(Transform joint, Vector3 to, float most)
    {
        Vector3 way = to - joint.position;
        float far = way.magnitude;
        if (far > most) Body.position += way * (1f - most / far);
    }

    // Two bones of the same length. Bends towards the pole, and the front of the joint goes that way (1) or away from it (-1).
    static void Reach(Transform upper, Transform lower, Vector3 to, Vector3 pole, float bone, float front)
    {
        Vector3 from = upper.position, way = to - from;
        float far = Mathf.Clamp(way.magnitude, 0.02f * bone, 2f * bone * 0.9995f), half = far / 2f;
        way.Normalize();
        Vector3 side = Vector3.ProjectOnPlane(pole, way).normalized, middle = from + way * half + side * Mathf.Sqrt(bone * bone - half * half), end = from + way * far;
        upper.rotation = Along(middle - from, side * front);
        lower.rotation = Along(end - middle, side * front);
    }

    static Quaternion Along(Vector3 bone, Vector3 front) => Quaternion.LookRotation(Vector3.ProjectOnPlane(front, bone), -bone);

    void Close(int k, float shut, float thick)
    {
        float side = k == 0 ? -1f : 1f, wide = Mathf.InverseLerp(0.024f, 0.075f, thick);
        Fingers[k].localRotation = Quaternion.Euler(0f, 0f, -side * Mathf.LerpUnclamped(6f, Mathf.Lerp(MinionPoses.ShutThin.x, MinionPoses.ShutWide.x, wide), shut));
        Tips[k].localRotation = Quaternion.Euler(0f, 0f, -side * Mathf.LerpUnclamped(16f, Mathf.Lerp(MinionPoses.ShutThin.y, MinionPoses.ShutWide.y, wide), shut));
        Thumbs[k].localRotation = Quaternion.Slerp(Quaternion.Euler(-48f, 0f, -side * 18f), Quaternion.Euler(-6f, 0f, -side * 84f), shut);
    }
}

// How a minion moves: out of his portal, still, and then far too fast; on two feet and one hand while the other has you, and at the hook with both. Nothing is remembered: the same time and the same metres give the same moment on every computer.
public static class MinionPoses
{
    // In seconds of MinionRide.Since: the first hand on the rim, all of him, and when his hand is around the ankle.
    public const float Shows = 0.35f, Whole = 0.85f, Has = 1.42f;
    // In seconds of MinionRide.Hung: the chain flies through the ring, falls down, and is around the ankle.
    public const float Throws = 0.32f, Rings = 0.52f, Locks = 0.74f;
    // Before the face of whoever hangs, and after he was hit.
    public const float GloatLasts = 2.4f, SquealLasts = 1.1f, WallLasts = 2.5f;
    // In seconds of MinionRide.Hung at a cross: the rope is around the wrists, all of him is off the floor, he is turned round, and on the planks.
    public const float Lassos = 0.35f, Lifts = 1.2f, Turned = 1.65f, Tied = 2.1f;
    // Fingers and tips around the thinnest wrist and the thickest ankle, in degrees.
    public static readonly Vector2 ShutThin = new Vector2(78f, 110f), ShutWide = new Vector2(12f, 64f);

    const float Sole = 0.04f, Toes = 0.158f, Heel = 0.046f, OutOf = 0.4f, PastAnkle = 0.075f;
    // Of a run: metres for one round, the part of it that a foot stands, and how far aside.
    const float Stride = 1.12f, Stands = 0.32f, Aside = 0.085f, FootAhead = 0.14f, HandAside = 0.2f, HandAhead = 0.24f;
    // How a hand is shut that lies on the floor.
    const float Flat = -0.13f;
    // Not evenly: he limps, and the hand comes in between.
    static readonly float[] FootBeat = { 0.43f, 0f }, HandBeat = { 0.74f, 0.2f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Side(int k) => k == 0 ? -1f : 1f;
    static float In(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));
    static float Stays(float t, float a, float b, float c, float d) => In(t, a, b) * (1f - In(t, c, d));

    // From -1 to 1: stays where it is, and then is somewhere else at once.
    static float Jerk(float t, float often, float seed)
    {
        float at = t * often + 0.3f * Mathf.Sin(t * 1.7f + seed), whole = Mathf.Floor(at);
        float Some(float i) { float x = Mathf.Sin(i * 12.99f + seed * 78.2f) * 43758.55f; return (x - Mathf.Floor(x)) * 2f - 1f; }
        return Mathf.Lerp(Some(whole - 1f), Some(whole), In(at - whole, 0f, 0.2f));
    }

    // ---- For whoever places him

    // Metres along the way: a little further than MinionRide.Far while he hangs out of the portal.
    public static float Metres(float far, float since) => far + OutOf * In(since, Shows, Whole) * (1f - Mathf.InverseLerp(MinionRide.Comes, MinionRide.Grabs, since));
    public static float Size(float since) => Mathf.Lerp(0.5f, 1f, In(since, Shows, Whole));

    // Which way he looks after a turn. When he has the ankle he goes round over his left, so that it stays at his right hand.
    public static float TurnsTo(float turn, float wanted, float since)
    {
        float over = Mathf.DeltaAngle(turn, wanted);
        return turn + (over > 60f && since >= MinionRide.Grabs && since < 2f ? over - 360f : over);
    }

    // Above the shoe, where the shin is thinnest.
    public static MinionGrip Ankle(Walker body, int leg)
    {
        Vector3 ankle = body.Legs[leg].End.position, up = (body.Legs[leg].Lower.position - ankle).normalized;
        return new MinionGrip { At = ankle + up * PastAnkle, Along = up, Palm = body.transform.right, Over = Vector3.down, Thick = body.Who == Speaker.Driver ? 0.075f : 0.042f };
    }

    // ---- The hands

    // Fingers over it, the palm against it. The wrist follows from that.
    static void Hold(MinionPose now, int k, in MinionGrip grip, float shut, float much, float size = 1f)
    {
        Vector3 palm = Vector3.ProjectOnPlane(grip.Palm, grip.Along).normalized, over = Vector3.Cross(grip.Along, palm);
        if (Vector3.Dot(over, grip.Over) < 0f) over = -over;
        Quaternion turn = Hand(k, over, palm);
        Vector3 wrist = grip.At - palm * ((grip.Thick + 0.015f) * size) - over * ((grip.Thick + 0.018f) * size);
        now.Wrists[k] = Vector3.Lerp(now.Wrists[k], wrist, much);
        now.Hands[k] = Quaternion.Slerp(now.Hands[k], turn, much);
        (now.Shut[k], now.Thick[k], now.Holds[k]) = (Mathf.Lerp(now.Shut[k], shut, much), grip.Thick, much > 0.999f);
    }

    // Where the middle of what he holds is, from the wrist: to measure with.
    public static Vector3 Held(int k, Vector3 wrist, Quaternion hand, float thick) => wrist + hand * V(-Side(k) * (thick + 0.015f), -thick - 0.018f, 0f);

    static Quaternion Hand(int k, Vector3 fingers, Vector3 palm)
    {
        Vector3 up = -fingers.normalized, right = Vector3.ProjectOnPlane(palm * -Side(k), up).normalized;
        return Quaternion.LookRotation(Vector3.Cross(right, up), up);
    }

    static void Free(MinionPose now, int k, Vector3 wrist, Vector3 fingers, Vector3 palm, Vector3 elbow, float shut)
    {
        (now.Wrists[k], now.Hands[k], now.Elbows[k], now.Shut[k], now.Holds[k]) = (wrist, Hand(k, fingers, palm), elbow, shut, false);
    }

    // ---- The feet

    // As high as an ankle has to be so that neither toes nor heel go into the floor. Pitch above 0 is toes down.
    static float OffFloor(float pitch)
    {
        float turn = pitch * Mathf.Deg2Rad;
        return Sole * Mathf.Cos(turn) + Mathf.Max(Toes * Mathf.Sin(turn), -Heel * Mathf.Sin(turn), 0f);
    }

    // On the way: where it came down, where it goes, and how far it is between those. It never moves while it stands.
    static (float from, float to, float through) Step(float metres, float beat)
    {
        float at = metres / Stride + beat, whole = Mathf.Floor(at), part = at - whole, down = (whole - beat + Stands / 2f) * Stride;
        return (down, down + Stride, Mathf.InverseLerp(Stands, 1f, part));
    }

    static Vector3 OnWay(MinionPose now, Func<float, Pose> way, float metres, float aside, float ahead)
    {
        Pose at = way(metres);
        return now.Floor(at.position + at.rotation * V(aside, 0f, ahead));
    }

    static void Feet(MinionPose now, Func<float, Pose> way, float metres, float high)
    {
        for (int k = 0; k < 2; k++)
        {
            (float from, float to, float through) = Step(metres, FootBeat[k]);
            float goes = Mathf.SmoothStep(0f, 1f, through), pitch = 42f * Stays(through, 0f, 0.18f, 0.25f, 0.6f) - 20f * Stays(through, 0.55f, 0.8f, 0.85f, 1f);
            Quaternion turn = Quaternion.Slerp(way(from).rotation, way(to).rotation, goes);
            now.Ankles[k] = Vector3.Lerp(OnWay(now, way, from, Side(k) * Aside, FootAhead), OnWay(now, way, to, Side(k) * Aside, FootAhead), goes) + Vector3.up * (OffFloor(pitch) + high * Mathf.Sin(through * Mathf.PI));
            now.Feet[k] = turn * Quaternion.Euler(pitch, Side(k) * 16f, 0f);
            now.Knees[k] = turn * V(Side(k) * 0.55f, 0.15f, 1f);
        }
    }

    // Flat on the floor with a slap, and claws over it on the way to the next.
    static void Paw(MinionPose now, int k, Func<float, Pose> way, float metres)
    {
        (float from, float to, float through) = Step(metres, HandBeat[k]);
        float goes = Mathf.SmoothStep(0f, 1f, through), up = Mathf.Sin(through * Mathf.PI);
        Quaternion turn = Quaternion.Slerp(way(from).rotation, way(to).rotation, goes);
        Vector3 at = Vector3.Lerp(OnWay(now, way, from, Side(k) * HandAside, HandAhead), OnWay(now, way, to, Side(k) * HandAside, HandAhead), goes) + Vector3.up * (0.026f + 0.19f * up);
        Free(now, k, at, turn * V(Side(k) * 0.3f, -0.6f * up, 1f), turn * V(0f, -1f, -0.6f * up), turn * V(Side(k) * 0.8f, 1f, -0.5f), Flat + 0.4f * up);
    }

    // ---- The moments

    // Out of the portal, a look that lasts too long, to you on three limbs, the ankle, and away with it.
    // Root is where he stands now; the way gives a place for every metre; the portal looks to where he goes. Victim is his head.
    public static void Ride(MinionPose now, Transform root, Func<float, Pose> way, float metres, float since, Pose portal, in MinionGrip ankle, Vector3 victim)
    {
        if (since < MinionRide.Comes) Climb(now, root, way, metres, since, portal, victim);
        else if (since < MinionRide.Grabs) Grab(now, root, way, metres, since, ankle, victim);
        else Drag(now, root, way, metres, since, ankle, victim);
    }

    // First the fingers around the rim, one hand after the other. Then all of him at once, and then nothing moves but his head.
    static void Climb(MinionPose now, Transform root, Func<float, Pose> way, float metres, float t, Pose portal, Vector3 victim)
    {
        float size = root.localScale.x, comes = In(t, 0.5f, Whole), looks = In(t, 0.86f, 0.92f);
        Feet(now, way, metres, 0f);
        now.Hips = V(0f, Mathf.Lerp((portal.position.y - root.position.y) / size - 0.2f, 0.33f, comes), Mathf.Lerp(-0.1f, 0f, comes));
        now.Turn = Quaternion.Euler(Mathf.Lerp(12f, 38f, comes), 0f, 6f * looks);
        // Far to one side, as if the neck were broken.
        now.Head = Quaternion.Euler(-32f * comes, 0f, 7f + 48f * looks);
        (now.Jaw, now.Neck, now.Eyes) = (2f + 7f * looks, 0.02f * looks, victim);
        for (int k = 0; k < 2; k++)
        {
            // The knees come over the rim before the feet find the floor.
            float steps = In(t, k == 0 ? 0.6f : 0.68f, k == 0 ? 0.76f : Whole);
            Vector3 tucked = root.TransformPoint(now.Hips + V(Side(k) * 0.12f, -0.2f, 0.12f));
            now.Ankles[k] = Vector3.Lerp(tucked, now.Ankles[k], steps) + Vector3.up * (0.05f * size * Mathf.Sin(steps * Mathf.PI));
            now.Feet[k] = Quaternion.Slerp(root.rotation * Quaternion.Euler(30f, Side(k) * 16f, 0f), now.Feet[k], steps);
            float takes = In(t, Shows + 0.07f * k, Shows + 0.12f + 0.07f * k), lets = In(t, 0.74f + 0.05f * k, 0.86f);
            Vector3 rim = portal.position + portal.rotation * V(Side(k) * 0.37f, -0.2f, 0.03f), chest = root.TransformPoint(now.Hips + V(Side(k) * 0.15f, 0.2f, 0.3f));
            Vector3 waits = root.TransformPoint(V(Side(k) * 0.27f, 0.03f, 0.33f - 0.06f * k));
            Free(now, k, Vector3.Lerp(Vector3.Lerp(chest, rim, takes), waits, lets), Vector3.Slerp(root.TransformDirection(V(Side(k), 0f, 0.5f)), root.TransformDirection(V(Side(k) * 0.35f, 0f, 1f)), lets), root.TransformDirection(Vector3.Slerp(V(0f, -0.4f, -1f), Vector3.down, lets)), root.TransformDirection(V(Side(k), 0.9f, -0.4f)), Mathf.Lerp(0.55f * takes, Flat, lets));
        }
    }

    static void Grab(MinionPose now, Transform root, Func<float, Pose> way, float metres, float t, in MinionGrip ankle, Vector3 victim)
    {
        float has = In(t, 1.2f, Has), first = 1f - In(t, 1f, 1.1f);
        Feet(now, way, metres, 0.1f);
        now.Hips = V(0f, 0.33f + 0.03f * has, 0.03f - 0.09f * has);
        now.Turn = Quaternion.Euler(38f - 14f * has, -20f * has, 6f * first);
        now.Head = Quaternion.Euler(-36f + 14f * has, 16f * has, 7f + 48f * first);
        // The mouth goes open while he comes.
        (now.Jaw, now.Neck, now.Eyes) = (Mathf.Lerp(9f, 30f, In(t, 1f, 1.3f)) - 18f * In(t, Has, 1.5f), 0.02f, victim);
        Paw(now, 0, way, metres);
        // Back and up before it shoots out.
        float lifts = Stays(t, 1f, 1.14f, 1.2f, Has);
        Free(now, 1, root.TransformPoint(V(0.26f, 0.18f + 0.45f * lifts, 0.36f - 0.12f * lifts)), root.TransformDirection(V(0f, -0.4f, 1f)), root.TransformDirection(V(0f, -1f, 0.2f)), root.TransformDirection(V(1f, 0.9f, -0.4f)), 0.1f);
        Hold(now, 1, ankle, In(t, Has - 0.06f, Has + 0.02f), has);
    }

    static void Drag(MinionPose now, Transform root, Func<float, Pose> way, float metres, float t, in MinionGrip ankle, Vector3 victim)
    {
        Feet(now, way, metres, 0.085f);
        Vector3 to = root.InverseTransformPoint(ankle.At);
        // 0 when the ankle is straight behind him, above 0 on his left.
        float behind = Mathf.Atan2(-to.x, -to.z) * Mathf.Rad2Deg, back = 1f - Mathf.InverseLerp(95f, 150f, Mathf.Abs(behind)), beat = metres / Stride * 2f * Mathf.PI;
        float yanks = Stays(t, 1.5f, 1.6f, 1.66f, 1.9f), looks = Looks(t);
        now.Hips = V(0.015f * Mathf.Sin(beat), 0.345f - 0.02f * yanks + 0.018f * Mathf.Sin(beat * 2f + 0.8f) + 0.01f * Mathf.Sin(beat), 0.045f * back);
        now.Turn = Quaternion.Euler(27f + 9f * yanks + 3f * Mathf.Sin(beat * 2f), Mathf.Clamp(30f + behind * 0.45f, -20f, 62f) * back + 5f * Mathf.Sin(beat), 7f * Mathf.Sin(beat + 0.6f));
        Quaternion ahead = Quaternion.Euler(-24f + 7f * Jerk(t, 2.3f, 1f), -24f * back + 22f * Jerk(t, 2.9f, 2f), 7f + 20f * Jerk(t, 2.1f, 3f)), over = Quaternion.Euler(-20f, 118f, -16f);
        // Round by the right shoulder, further than a neck goes.
        now.Head = looks < 0.5f ? Quaternion.Slerp(ahead, Quaternion.Euler(-24f, 58f, -4f), looks * 2f) : Quaternion.Slerp(Quaternion.Euler(-24f, 58f, -4f), over, looks * 2f - 1f);
        (now.Jaw, now.Neck) = (Mathf.Lerp(6f + 6f * Mathf.Abs(Jerk(t, 5f, 4f)), 17f, looks), 0.02f + 0.035f * looks);
        now.Eyes = looks > 0.4f ? victim : root.TransformPoint(V(0.5f * Jerk(t, 2.9f, 2f), 0.5f, 2f));
        Paw(now, 0, way, metres);
        now.Wrists[1] = ankle.At;
        now.Elbows[1] = root.TransformDirection(V(0.7f, 1f, 0.2f));
        Hold(now, 1, ankle, 1f, 1f);
    }

    // How much he looks back at whom he has. Not after the same time every time, and he holds it while he runs on.
    public static float Looks(float since)
    {
        float t = since - 2.1f, round = Mathf.Floor(t / 2.9f), at = t - round * 2.9f, late = 0.5f * Mathf.Abs(Mathf.Sin(round * 2.4f));
        return t < 0f ? 0f : Stays(at, late, late + 0.16f, late + 1f, late + 1.18f);
    }

    // ---- Below the hook

    // Three pulls, and between them his hands go up again.
    static readonly float[] Pulls = { 0.85f, 1.3f, 1.75f };
    const float PullLasts = 0.29f, Again = 0.16f;

    // How far up the ankle is: from 0, where he let go of it, to 1, at the ring.
    public static float Raised(float t)
    {
        float up = 0f;
        foreach (float at in Pulls) up += In(t, at, at + PullLasts) / Pulls.Length;
        return up;
    }

    static float Pulled(float t)
    {
        float down = 0f;
        foreach (float at in Pulls) down += In(t, at, at + PullLasts) - In(t, at + PullLasts, at + PullLasts + Again);
        return down;
    }

    // Where the chain comes out of his hands.
    public static Vector3 Hands(MinionPose now, Transform root, float t) => Vector3.Lerp(now.Wrists[0], Chain(root, t), In(t, Locks, Locks + 0.1f));

    static Vector3 Chain(Transform root, float t) => root.TransformPoint(V(0f, 0.92f - 0.45f * Pulled(t), 0.27f));

    // He turns round with the ankle in his hand, throws the chain through the ring and around the ankle, and hangs on it with all he weighs. T is MinionRide.Hung.
    public static void Hoist(MinionPose now, Transform root, Func<float, Pose> way, float metres, float since, float t, in MinionGrip ankle, Vector3 ring, Vector3 victim)
    {
        Drag(now, root, way, metres, since, ankle, victim);
        float stands = In(t, 0.05f, 0.35f), throws = Stays(t, 0.08f, 0.26f, Rings, Locks), pulled = Pulled(t), has = In(t, Locks, Locks + 0.1f);
        now.Hips = Vector3.Lerp(now.Hips, V(0f, 0.37f - 0.13f * pulled + 0.02f * throws, -0.05f - 0.07f * pulled), stands);
        now.Turn = Quaternion.Slerp(now.Turn, Quaternion.Euler(12f + 22f * pulled - 10f * throws, 8f * throws, 0f), stands);
        // First up to the ring, then he does not take his eyes off you.
        now.Head = Quaternion.Slerp(now.Head, Quaternion.Euler(-16f - 34f * throws - 12f * pulled, 0f, 7f + 24f * Stays(t, 0.9f, 1f, 2.1f, 2.3f)), stands);
        now.Eyes = throws > 0.5f ? ring : victim;
        now.Jaw = Mathf.Lerp(now.Jaw, 5f + 22f * pulled, stands);
        Vector3 swings = root.TransformPoint(V(-0.16f, 0.3f + 0.8f * In(t, 0.2f, Throws), 0.12f + 0.24f * In(t, 0.2f, Throws)));
        now.Wrists[0] = Vector3.Lerp(now.Wrists[0], swings, throws);
        now.Hands[0] = Quaternion.Slerp(now.Hands[0], Hand(0, root.TransformDirection(V(0f, 1f, 0.5f)), root.forward), throws);
        now.Shut[0] = Mathf.Lerp(now.Shut[0], 0.7f, throws);
        if (has <= 0f) return;
        Vector3 chain = Chain(root, t), along = (ring - chain).normalized;
        for (int k = 0; k < 2; k++)
        {
            now.Elbows[k] = root.TransformDirection(V(Side(k), 0.3f, -0.4f));
            Hold(now, k, new MinionGrip { At = chain + along * (0.11f * k), Along = along, Palm = root.forward, Over = root.right * -Side(k), Thick = 0.024f }, 1f, has);
        }
    }

    // How far he is on his way before the face, and then backwards into his portal: from 0 to 1, and from 0 to 1.
    public static float Rounds(float t) => In(t, 0f, 0.42f);
    public static float Retreats(float t) => Mathf.Pow(Mathf.InverseLerp(1.62f, 2.15f, t), 1.6f);
    public static float SizeGone(float t) => 1f - 0.8f * In(t, 2.02f, 2.22f);

    // He is before your face, that hangs upside down, turns his own as far round as it goes, and laughs. Then he is gone, and looks at you until the end.
    public static void Gloat(MinionPose now, Transform root, Func<float, Pose> way, float metres, float t, Vector3 victim)
    {
        float laughs = Giggle(t - 0.62f), near = Stays(t, 0.4f, 0.52f, 1.5f, 1.64f), size = root.localScale.x;
        Feet(now, way, metres, 0.1f);
        now.Hips = V(0f, 0.345f + 0.03f * near + 0.006f * laughs, 0.05f * near);
        now.Turn = Quaternion.Euler(Mathf.Lerp(36f, 20f, near), 0f, 4f * laughs);
        now.Head = Quaternion.Euler(-28f - 5f * laughs, 0f, 7f + 95f * Stays(t, 0.5f, 0.6f, 1.44f, 1.56f) + 6f * laughs);
        (now.Jaw, now.Neck, now.Eyes) = (6f + 12f * near + 14f * Mathf.Abs(laughs), 0.045f * near, victim);
        for (int k = 0; k < 2; k++)
        {
            Paw(now, k, way, metres);
            Vector3 wrist = root.TransformPoint(V(Side(k) * 0.36f, 0.72f + 0.05f * k, 0.3f));
            now.Wrists[k] = Vector3.Lerp(now.Wrists[k], wrist, near);
            now.Hands[k] = Quaternion.Slerp(now.Hands[k], Hand(k, root.TransformDirection(V(-Side(k) * 0.2f, 1f, 0.3f)), root.TransformDirection(V(-Side(k), 0f, 0.3f))), near);
            now.Elbows[k] = Vector3.Slerp(now.Elbows[k], root.TransformDirection(V(Side(k), -0.2f, -0.4f)), near);
            now.Shut[k] = Mathf.Lerp(now.Shut[k], 0.2f + 0.5f * Mathf.Abs(laughs), near);
            if (size < 1f) (now.Ankles[k], now.Wrists[k]) = (Shrunk(now.Ankles[k], root.position, size), Shrunk(now.Wrists[k], root.position, size));
        }
    }

    // ---- Above a cross

    // The time of Wall while he pulls somebody up: one heave to get him off the floor and one to tie him. After MinionRide.Hoists it goes on by itself.
    public const float WallTied = 1.05f;
    public static float WallTime(float t) => t < Lassos ? t : t < Turned ? Mathf.Lerp(Lassos, 0.7f, Mathf.InverseLerp(Lassos, Turned, t)) : Mathf.Lerp(0.7f, WallTied, Mathf.InverseLerp(Turned, MinionRide.Hoists, t));

    // Below the rope. He hangs above it and takes it from the front.
    public static MinionGrip Wrist(Walker body, int arm, Vector3 toRoom)
    {
        Vector3 wrist = body.Arms[arm].End.position, down = (body.Arms[arm].Lower.position - wrist).normalized;
        return new MinionGrip { At = wrist + down * 0.03f, Along = down, Palm = -toRoom, Over = wrist - body.Head.position, Thick = 0.032f };
    }

    // With his back to the wall and his head down, above the head of whoever is tied. From is where he stood, and top how high that head comes, both from the foot of the cross. Root is his middle here.
    public static void OnWall(Transform root, Transform cross, Vector3 from, float top, float t)
    {
        float jumps = Mathf.InverseLerp(0.08f, 0.3f, t), leaves = In(t, 2.05f, 2.4f);
        Vector3 at = Vector3.Lerp(from + Vector3.up * 0.43f, V(0f, top + 0.68f, 0.16f), Mathf.SmoothStep(0f, 1f, jumps)) + V(0f, 0.1f, 0.35f) * Mathf.Sin(jumps * Mathf.PI) + Vector3.up * (0.55f * leaves);
        root.SetPositionAndRotation(cross.TransformPoint(at), cross.rotation * Quaternion.Euler(0f, 0f, 180f * In(jumps, 0.1f, 0.9f)) * Quaternion.Euler(0f, 180f * (1f - In(jumps, 0f, 0.6f)), 0f));
        root.localScale = Vector3.one * (1f - 0.8f * In(t, 2.25f, WallLasts));
    }

    // He pulls the ropes shut, puts his face before yours, giggles and goes up into the wall.
    public static void Wall(MinionPose now, Transform root, Transform cross, float t, in MinionGrip left, in MinionGrip right, Vector3 victim)
    {
        float size = root.localScale.x, clings = In(t, 0.16f, 0.3f), holds = In(t, 0.3f, 0.4f) * (1f - In(t, 1.95f, 2.05f)), heaves = Stays(t, 0.42f, 0.55f, 0.58f, 0.68f) + Stays(t, 0.76f, 0.88f, 0.92f, 1.02f), giggles = Giggle(t - 1.15f), leaves = In(t, 2.05f, 2.4f);
        now.Hips = V(0f, -0.05f * heaves + 0.006f * giggles, 0f);
        now.Turn = Quaternion.Euler(Mathf.Lerp(30f, 5f + 5f * heaves, clings), 0f, 3f * giggles);
        // His face hangs upside down before the other one, and tilts.
        now.Head = Quaternion.Euler(Mathf.Lerp(-30f, -34f, clings) - 5f * giggles, 0f, 7f + 30f * Stays(t, 1.02f, 1.08f, 1.9f, 2f) + 5f * giggles);
        (now.Jaw, now.Neck, now.Eyes) = (4f + 5f * heaves + 11f * Mathf.Abs(giggles) + 12f * Stays(t, 1.02f, 1.12f, 1.2f, 1.4f), 0.01f, victim);
        for (int k = 0; k < 2; k++)
        {
            // Soles flat on the wall and the knees out: a spider.
            float climbs = leaves * 5f + k * 0.5f, paws = leaves > 0f && leaves < 1f ? Mathf.Abs(Mathf.Sin(climbs * Mathf.PI)) : 0f;
            Vector3 middle = cross.InverseTransformPoint(root.position), wall = cross.TransformPoint(middle.x - Side(k) * (0.24f + 0.03f * k) * size, middle.y + (0.2f + 0.05f * k) * size, Sole * size + 0.01f + 0.06f * paws);
            Vector3 air = root.TransformPoint(now.Hips + V(Side(k) * 0.11f, -0.3f, 0.06f));
            now.Ankles[k] = Vector3.Lerp(air, wall, clings);
            now.Feet[k] = Quaternion.Slerp(root.rotation * Quaternion.Euler(35f, 0f, 0f), Quaternion.LookRotation(cross.TransformDirection(V(-Side(k) * 0.6f, 1f, 0f)), cross.forward), clings);
            now.Knees[k] = cross.TransformDirection(V(-Side(k) * 1f, 0.1f, 1f));
            // Hands that wait beside his head, with the fingers open.
            Free(now, k, root.TransformPoint(now.Hips + V(Side(k) * 0.33f, 0.42f, 0.24f)), root.TransformDirection(V(-Side(k) * 0.2f, 1f, 0.3f)), root.TransformDirection(V(-Side(k), 0f, 0.3f)), root.TransformDirection(V(Side(k), -0.2f, 0.7f)), 0.2f + 0.5f * Mathf.Abs(giggles));
            // Upside down his left is at the other side.
            Hold(now, k, k == 0 ? right : left, 1f, holds, size);
        }
    }

    // Shakes from 0 to 1 and back, fast, in two fits with a breath between them.
    public static float Giggle(float t) => Mathf.Sin(t * 58f) * (Stays(t, 0f, 0.06f, 0.2f, 0.42f) + 0.8f * Stays(t, 0.46f, 0.52f, 0.62f, 0.85f));

    // ---- Hit

    // Metres on from where he was: thrown back first, then on all fours into his portal, which stands at the end of it.
    public const float Flees = 0.9f;
    public static float Fled(float t) => Flees * Mathf.Pow(Mathf.InverseLerp(0.36f, 0.9f, t), 1.5f);
    public static float SizeFled(float t) => 1f - 0.8f * In(t, 0.78f, 0.95f);

    // The hands fly open, he screams with everything that can open, and then he is gone.
    public static void Squeal(MinionPose now, Transform root, Func<float, Pose> way, float metres, float t, Vector3 victim)
    {
        float hurts = Stays(t, 0f, 0.06f, 0.26f, 0.38f), size = root.localScale.x;
        Feet(now, way, metres, 0.11f);
        now.Hips = V(0.02f * Mathf.Sin(t * 70f) * hurts, 0.345f + 0.03f * hurts, -0.05f * hurts);
        now.Turn = Quaternion.Euler(Mathf.Lerp(36f, -16f, hurts), 0f, 9f * hurts * Mathf.Sin(t * 41f));
        now.Head = Quaternion.Euler(-32f, 0f, 7f + 26f * hurts * Mathf.Sin(t * 53f));
        (now.Jaw, now.Neck, now.Eyes) = (Mathf.Lerp(14f, 36f, hurts), 0.03f * hurts, victim);
        for (int k = 0; k < 2; k++)
        {
            Paw(now, k, way, metres);
            Vector3 wrist = root.TransformPoint(V(Side(k) * 0.46f, 0.86f + 0.06f * k, 0.12f));
            now.Wrists[k] = Vector3.Lerp(now.Wrists[k], wrist, hurts);
            now.Hands[k] = Quaternion.Slerp(now.Hands[k], Hand(k, root.TransformDirection(V(Side(k) * 0.5f, 1f, -0.2f)), root.TransformDirection(V(0f, 0f, 1f))), hurts);
            now.Elbows[k] = Vector3.Slerp(now.Elbows[k], root.TransformDirection(V(Side(k), -0.3f, -0.5f)), hurts);
            now.Shut[k] = Mathf.Lerp(now.Shut[k], -0.3f, hurts);
            // While he shrinks into the hole his limbs do too.
            if (size < 1f) (now.Ankles[k], now.Wrists[k]) = (Shrunk(now.Ankles[k], root.position, size), Shrunk(now.Wrists[k], root.position, size));
        }
    }

    static Vector3 Shrunk(Vector3 at, Vector3 middle, float size) => middle + (at - middle) * size;
}
