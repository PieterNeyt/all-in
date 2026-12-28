using UnityEngine;

// One of those who live, in the film in which the Glutton spits them out: head first over the floor, on his side with the heart if he has it, then up on hands and knees and on his feet. Everything follows from the time since he came out.
public class WoodsSpitFriend
{
    // Heights and lengths of the legs in legs, of the arms in arms. Hang: 1 is an arm that hangs, Flat: 1 is on his soles, Step: how far the right foot stands before the left one.
    readonly struct Pose
    {
        public readonly float At, High, Back, Pitch, HandAhead, HandWide, Hang, FootBack, Step, Flat, Looks;
        public Pose(float at, float high, float back, float pitch, float handAhead, float handWide, float hang, float footBack, float step, float flat, float looks) => (At, High, Back, Pitch, HandAhead, HandWide, Hang, FootBack, Step, Flat, Looks) = (at, high, back, pitch, handAhead, handWide, hang, footBack, step, flat, looks);
        public static Pose Between(Pose a, Pose b, float t) => new Pose(0f, Mathf.Lerp(a.High, b.High, t), Mathf.Lerp(a.Back, b.Back, t), Mathf.Lerp(a.Pitch, b.Pitch, t), Mathf.Lerp(a.HandAhead, b.HandAhead, t), Mathf.Lerp(a.HandWide, b.HandWide, t), Mathf.Lerp(a.Hang, b.Hang, t), Mathf.Lerp(a.FootBack, b.FootBack, t), Mathf.Lerp(a.Step, b.Step, t), Mathf.Lerp(a.Flat, b.Flat, t), Mathf.Lerp(a.Looks, b.Looks, t));
    }

    public const float Flies = 0.5f, Slides = 0.7f;
    // On hands and knees; whoever plays here does not get any further in the film.
    const float OnKnees = 2.1f;
    const float Inside = 2.6f, Glides = 0.75f, Sole = 0.085f, OnSide = 78f;

    static readonly Pose[] poses =
    {
        new Pose(0f, 0.2f, 0f, 86f, 0.85f, 0.1f, 0f, 0.95f, 0f, 0f, 0.1f),
        new Pose(0.8f, 0.19f, 0f, 90f, 0.45f, 0.4f, 0f, 0.93f, 0.1f, 0f, 0f),
        new Pose(1.45f, 0.19f, 0f, 90f, 0.3f, 0.4f, 0f, 0.93f, 0.15f, 0f, 0.05f),
        new Pose(OnKnees, 0.57f, 0.12f, 72f, 0.1f, 0.12f, 0f, 0.42f, 0f, 0f, 0.2f),
        new Pose(2.6f, 0.57f, 0.12f, 72f, 0.1f, 0.12f, 0f, 0.42f, 0f, 0f, 0.55f),
        new Pose(3.1f, 0.6f, 0f, 34f, 0.2f, 0.1f, 0.6f, 0.45f, 0.85f, 0.5f, 0.6f),
        new Pose(3.9f, 0.96f, 0f, 9f, 0f, 0f, 1f, 0.05f, 0.1f, 1f, 0.8f),
    };

    readonly GameObject root;
    readonly Walker walker;
    readonly Face face;
    readonly Transform heart;
    readonly Renderer[] parts;
    readonly float leg, arm, shoulderHigh, shoulderWide, footWide, rolls, turn;
    readonly bool isMine;

    public Transform Head => walker.Head;
    public Vector3 Hips => walker.Body.position;

    // Place: which one he is on the floor. Heart: its model, or null for whoever does not have it.
    public WoodsSpitFriend(GameObject model, Speaker who, int place, GameObject heart, bool isMine)
    {
        this.isMine = isMine;
        root = Object.Instantiate(model);
        walker = root.AddComponent<Walker>();
        walker.Find(who, Walker.Hold.Side);
        face = root.AddComponent<Face>();
        face.Find();
        for (int i = 0; i < 2; i++) walker.Open(i);
        if (heart != null)
        {
            this.heart = Object.Instantiate(heart, root.transform).transform;
            foreach (Collider solid in this.heart.GetComponentsInChildren<Collider>()) Object.Destroy(solid);
        }
        leg = walker.Legs[0].Lower.localPosition.magnitude + walker.Legs[0].End.localPosition.magnitude;
        arm = walker.ArmLength;
        Vector3 shoulder = walker.Body.InverseTransformPoint(walker.Arms[1].Upper.position);
        (shoulderHigh, shoulderWide, footWide) = (shoulder.y, Mathf.Abs(shoulder.x), Mathf.Abs(walker.Apart(1)));
        // Every second one turns over once, the others only half want to.
        float side = place < 2 ? -1f : 1f;
        (rolls, turn) = (side * (place % 2 == 0 ? 360f : 50f), -side * 24f);
        House.Mark(root.transform, NightRing.Glutton);
        parts = root.GetComponentsInChildren<Renderer>();
        See(false);
    }

    public void See(bool isSeen)
    {
        foreach (Renderer part in parts) part.forceRenderingOff = !isSeen;
    }

    public void Gone() => Object.Destroy(root);

    static float Ease(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

    static Pose PoseAt(float t)
    {
        int next = System.Array.FindIndex(poses, p => p.At > t);
        if (next < 0) return poses[poses.Length - 1];
        return Pose.Between(poses[next - 1], poses[next], Ease(poses[next - 1].At, poses[next].At, t));
    }

    // Mouth and place: in the room, between his lips and where the hips end up. Before he is out he is not seen.
    public void Show(float since, Transform room, Vector3 mouth, Vector3 place, System.Func<float, float> floor)
    {
        See(since >= 0f);
        if (since < 0f) return;
        float t = isMine ? Mathf.Min(since, OnKnees + 0.2f) : since, free = 1f - Ease(1.3f, OnKnees, t);
        Pose pose = PoseAt(t);

        // Out of his mouth in a bow, and on over the slime until it holds him.
        Vector3 lands = new Vector3(Mathf.Lerp(mouth.x, place.x, 0.7f), 0f, place.z + Glides), at;
        if (t < Flies)
        {
            float u = t / Flies, over = floor(lands.z);
            at = Vector3.Lerp(mouth + Vector3.forward * (shoulderHigh + 0.35f), lands, u);
            at.y = Mathf.Lerp(mouth.y - pose.High * leg, over, u * u) + 0.12f * Mathf.Sin(u * Mathf.PI);
        }
        else
        {
            at = Vector3.Lerp(lands, place, 1f - Mathf.Pow(1f - Mathf.Clamp01((t - Flies) / Slides), 2.5f));
            at.y = floor(at.z);
        }
        float gone = Mathf.Clamp01(t / (Flies + Slides)), roll = rolls * Mathf.Pow(1f - gone, 1.6f) + (heart != null ? OnSide * free * Ease(0.2f, 0.8f, t) : 0f), over_ = Mathf.Abs(Mathf.Sin(roll * Mathf.Deg2Rad));
        Quaternion heading = room.rotation * Quaternion.Euler(0f, 180f + turn * free, 0f), rolled = heading * Quaternion.Euler(0f, 0f, roll);
        Vector3 feet = room.TransformPoint(at), forward = heading * Vector3.forward, up = room.up;
        float high = pose.High * leg + 0.12f * over_;
        Vector3 hips = feet + up * high - forward * (pose.Back * leg), axis = feet + up * high;
        float FloorUnder(Vector3 world) => floor(room.InverseTransformPoint(world).z) - at.y;

        root.transform.SetPositionAndRotation(feet, heading);
        // He coughs while he lies there and on his knees.
        float coughs = Mathf.Max(0f, Mathf.Sin(t * 11f)) * Ease(1.2f, 1.5f, t) * (1f - Ease(2.6f, 3.1f, t));
        walker.Body.SetPositionAndRotation(hips, rolled * Quaternion.Euler(pose.Pitch + 5f * coughs, 0f, 0f));

        Vector3 Placed(float aside, float above, float ahead)
        {
            Vector3 flat = feet + heading * new Vector3(aside, above, ahead);
            flat += up * (FloorUnder(flat) * (1f - over_));
            return axis + rolled * (Quaternion.Inverse(heading) * (flat - axis));
        }
        // The front of a limb: down where it lies, ahead where it stands.
        Vector3 front = rolled * new Vector3(0f, -0.6f, 1f).normalized;
        float ahead = Mathf.Sin(pose.Pitch * Mathf.Deg2Rad) * shoulderHigh - pose.Back * leg, flails = 1f - Ease(0.4f, 1.1f, t);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f, kicks = Mathf.Sin(t * 17f + i * 2.4f) * flails;
            Vector3 foot = Placed(side * (footWide + 0.05f * leg), Sole + 0.12f * Mathf.Max(0f, kicks), leg * (-pose.Back - pose.FootBack + (i == 1 ? pose.Step : 0f)));
            walker.Legs[i].Reach(foot, rolled * new Vector3(side * 0.35f, -0.4f, 1f), front);
            walker.Legs[i].End.rotation = rolled * Quaternion.Euler(Mathf.Lerp(75f, 0f, i == 1 ? Mathf.Clamp01(pose.Flat * 2f) : Ease(0.5f, 1f, pose.Flat)), side * 8f, 0f);

            bool holds = i == 0 && heart != null;
            Vector3 hand = holds ? walker.Body.TransformPoint(0.04f, shoulderHigh * 0.62f, 0.26f) : Vector3.Lerp(Placed(side * (shoulderWide + pose.HandWide * arm), 0.05f + 0.1f * Mathf.Max(0f, kicks), ahead + (pose.HandAhead + 0.12f * kicks) * arm), walker.Hanging(i), pose.Hang);
            walker.Arms[i].Reach(hand, rolled * new Vector3(side, 0.35f, -0.5f), front);
            walker.Arms[i].End.rotation = holds ? walker.Body.rotation * Quaternion.Euler(-60f, 60f, 0f) : Quaternion.Slerp(rolled * Quaternion.Euler(-85f, side * 14f, 0f), walker.Arms[i].Lower.rotation, pose.Hang);
        }
        if (heart != null) heart.SetPositionAndRotation(walker.Body.TransformPoint(0.02f, shoulderHigh * 0.5f, 0.27f), walker.Body.rotation);
        walker.Head.rotation = Quaternion.Slerp(walker.Body.rotation, heading, pose.Looks) * Quaternion.Euler(12f * coughs, 0f, 0f);
        float gasps = t < 0.9f ? 1f : 0.7f * coughs + 0.25f * Ease(2.6f, 3.2f, t);
        face.Show(gasps, 0f, 1f, Vector2.zero, t < 1.2f || coughs > 0.5f ? 1f : 0.2f);
    }
}
