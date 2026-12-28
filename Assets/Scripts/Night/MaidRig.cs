using UnityEngine;

// One moment of the cleaning lady, in the places of her own body; only what her eyes keep on is in the world.
public class MaidFrame
{
    public Vector3 Hips, Eyes;
    public Quaternion Bend, Waist, Chest, Neck, Head;
    // How much her head goes to where her eyes are, how far it lies on one shoulder, and how far her mouth hangs open.
    public float Aims, Tilt, Jaw;
    public readonly Vector3[] Wrists = new Vector3[2], Elbows = new Vector3[2];
    public readonly Quaternion[] Hands = { Quaternion.identity, Quaternion.identity };
    public readonly float[] Shut = new float[2];

    // Degrees forward: the hips, the waist, the chest, and how far the head is thrown back again.
    public void Stoop(float hips, float waist, float chest, float back) =>
        (Bend, Waist, Chest, Neck, Head) = (Quaternion.Euler(hips, 0f, 0f), Quaternion.Euler(waist, 0f, 0f), Quaternion.Euler(chest, 0f, 0f), Quaternion.Euler(-back * 0.35f, 0f, 0f), Quaternion.Euler(-back * 0.65f, 0f, 0f));

    // Along the fingers, and the way the palm looks.
    public void Hand(int k, Vector3 wrist, Vector3 fingers, Vector3 palm, Vector3 elbow, float shut)
    {
        Vector3 up = -fingers.normalized, right = Vector3.ProjectOnPlane(palm * -Side(k), up).normalized;
        (Wrists[k], Hands[k], Elbows[k], Shut[k]) = (wrist, Quaternion.LookRotation(Vector3.Cross(right, up), up), elbow, shut);
    }

    public static float Side(int k) => k == 0 ? -1f : 1f;

    public void Mix(MaidFrame from, MaidFrame to, float t)
    {
        (Hips, Eyes) = (Vector3.Lerp(from.Hips, to.Hips, t), to.Eyes);
        (Bend, Waist, Chest) = (Quaternion.Slerp(from.Bend, to.Bend, t), Quaternion.Slerp(from.Waist, to.Waist, t), Quaternion.Slerp(from.Chest, to.Chest, t));
        (Neck, Head) = (Quaternion.Slerp(from.Neck, to.Neck, t), Quaternion.Slerp(from.Head, to.Head, t));
        (Aims, Tilt, Jaw) = (Mathf.Lerp(from.Aims, to.Aims, t), Mathf.Lerp(from.Tilt, to.Tilt, t), Mathf.Lerp(from.Jaw, to.Jaw, t));
        for (int k = 0; k < 2; k++) MixHand(k, from, to, t);
    }

    public void MixHand(int k, MaidFrame from, MaidFrame to, float t) => (Wrists[k], Elbows[k], Hands[k], Shut[k]) = (Vector3.Lerp(from.Wrists[k], to.Wrists[k], t), Vector3.Slerp(from.Elbows[k], to.Elbows[k], t), Quaternion.Slerp(from.Hands[k], to.Hands[k], t), Mathf.Lerp(from.Shut[k], to.Shut[k], t));
}

// All her joints, measured from MaidModel.
public class MaidRig
{
    public const float HipHigh = 1f, Thigh = 0.46f, Shin = 0.45f, Upper = 0.39f, Lower = 0.4f, Ankle = 0.07f;
    const float Straight = 0.99f, JawTurns = 20f, JawFalls = 0.062f, EyeGoes = 30f, NeckTakes = 0.4f, HeadGoes = 85f;

    public readonly Transform Root, Head;
    readonly Transform hips, waist, chest, neck, jaw, skirt;
    readonly Transform[] eyes, upperArms, lowerArms, hands, fingers, tips, thumbs, upperLegs, lowerLegs, feet;
    readonly Vector3 jawAt;

    public MaidRig(Transform root)
    {
        Root = root;
        hips = root.Find("Hips");
        waist = hips.Find("Waist");
        chest = waist.Find("Chest");
        neck = chest.Find("Neck");
        Head = neck.Find("Head");
        jaw = Head.Find("Jaw");
        skirt = hips.Find("Skirt");
        jawAt = jaw.localPosition;
        Transform[] Both(Transform a, Transform b, string name) => new[] { a.Find(name + " L"), b.Find(name + " R") };
        eyes = Both(Head, Head, "Eye");
        upperArms = Both(chest, chest, "Upper arm");
        lowerArms = Both(upperArms[0], upperArms[1], "Lower arm");
        hands = Both(lowerArms[0], lowerArms[1], "Hand");
        fingers = Both(hands[0], hands[1], "Fingers");
        tips = Both(fingers[0], fingers[1], "Fingertips");
        thumbs = Both(hands[0], hands[1], "Thumb");
        upperLegs = Both(hips, hips, "Upper leg");
        lowerLegs = Both(upperLegs[0], upperLegs[1], "Lower leg");
        feet = Both(lowerLegs[0], lowerLegs[1], "Foot");
    }

    // Ankles, and how the feet are turned, in the world. Swings: how far the skirt hangs behind, in degrees.
    public void Put(MaidFrame now, Vector3[] ankles, Quaternion[] soles, Vector3 swings)
    {
        hips.localPosition = now.Hips;
        hips.localRotation = now.Bend;
        // The feet have the last word.
        for (int i = 0; i < 4; i++) for (int k = 0; k < 2; k++) Follow(upperLegs[k], ankles[k], (Thigh + Shin) * Straight);
        // The cloth hangs, however far she bends.
        skirt.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(now.Bend), 0.8f) * Quaternion.Euler(swings);
        waist.localRotation = now.Waist;
        chest.localRotation = now.Chest;
        (neck.localRotation, Head.localRotation) = (now.Neck, now.Head);
        Quaternion tilt = Quaternion.Euler(0f, 0f, now.Tilt), straight = Head.rotation, looks = Quaternion.LookRotation(now.Eyes - Head.position, Vector3.Slerp(Vector3.up, Root.up, 0.5f));
        looks = Quaternion.RotateTowards(straight, looks, HeadGoes);
        neck.rotation = Quaternion.Slerp(Quaternion.identity, looks * Quaternion.Inverse(straight), now.Aims * NeckTakes) * neck.rotation;
        Head.rotation = Quaternion.Slerp(straight, looks, now.Aims) * tilt;
        (jaw.localRotation, jaw.localPosition) = (Quaternion.Euler(now.Jaw * JawTurns, 0f, 0f), jawAt + Vector3.down * (now.Jaw * JawFalls));
        // The small one looks a little past you.
        for (int k = 0; k < 2; k++) eyes[k].localRotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.Inverse(Head.rotation) * Quaternion.LookRotation(now.Eyes - eyes[k].position) * Quaternion.Euler(k * -4f, k * 9f, 0f), EyeGoes);
        for (int k = 0; k < 2; k++)
        {
            float side = MaidFrame.Side(k);
            Reach(upperLegs[k], lowerLegs[k], ankles[k], soles[k] * new Vector3(side * 0.18f, 0.1f, 1f), Thigh, Shin, 1f);
            feet[k].rotation = soles[k];
            Reach(upperArms[k], lowerArms[k], Root.TransformPoint(now.Wrists[k]), Root.TransformDirection(now.Elbows[k]), Upper, Lower, -1f);
            hands[k].rotation = Root.rotation * now.Hands[k];
            float shut = now.Shut[k];
            fingers[k].localRotation = Quaternion.Euler(0f, 0f, -side * Mathf.LerpUnclamped(8f, 72f, shut));
            tips[k].localRotation = Quaternion.Euler(0f, 0f, -side * Mathf.LerpUnclamped(16f, 96f, shut));
            thumbs[k].localRotation = Quaternion.Slerp(Quaternion.Euler(-34f, 0f, -side * 12f), Quaternion.Euler(-8f, 0f, -side * 74f), shut);
        }
    }

    void Follow(Transform joint, Vector3 to, float most)
    {
        Vector3 way = to - joint.position;
        if (way.magnitude > most) hips.position += way * (1f - most / way.magnitude);
    }

    // Two bones of different length. Bends towards the pole, and the front of the joint goes that way (1) or away from it (-1).
    static void Reach(Transform upper, Transform lower, Vector3 to, Vector3 pole, float first, float second, float front)
    {
        Vector3 from = upper.position, way = to - from;
        float far = Mathf.Clamp(way.magnitude, Mathf.Abs(first - second) + 0.02f, (first + second) * 0.9995f), along = (first * first - second * second + far * far) / (2f * far);
        way.Normalize();
        Vector3 side = Vector3.ProjectOnPlane(pole, way).normalized, middle = from + way * along + side * Mathf.Sqrt(Mathf.Max(0f, first * first - along * along)), end = from + way * far;
        upper.rotation = Along(middle - from, side * front);
        lower.rotation = Along(end - middle, side * front);
    }

    static Quaternion Along(Vector3 bone, Vector3 front) => Quaternion.LookRotation(Vector3.ProjectOnPlane(front, bone), -bone);
}
