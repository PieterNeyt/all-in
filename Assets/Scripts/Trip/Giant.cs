using UnityEngine;

// The host as whoever owns the dollhouse. On the prefab "Giant host", made in ordinary metres: head and shoulders, neck at the origin, looks along +z. The finale scales him by 60.
public class Giant : MonoBehaviour
{
    const float Aside = 30f, Up = 22f, Down = 27f;
    // An eye this large takes its time, also for a jump.
    const float JumpSeconds = 0.16f, Near = 1.5f;

    // Of an arm, in ordinary metres. Too long, as with every puppet.
    public const float UpperLong = 0.35f, ForeLong = 0.33f;
    // From the neck: where his body ends and the coat goes on, straight down whatever he bends over.
    public static readonly Vector3 Hips = new Vector3(0f, -0.555f, -0.058f);

    // Never quite straight, so that the elbow does not jump when he reaches far.
    const float Straightest = 0.98f;
    // Which way an elbow goes, of the right arm: outward, down, back. And how much it follows the hand, so that the wrist bends less.
    static readonly Vector3 elbowed = new Vector3(1f, -0.8f, -0.5f);
    const float Follows = 0.5f;
    // From this way an arm turns without a twist, and how far a shoulder piece stays off the arm.
    static readonly Vector3 easy = new Vector3(0.45f, -0.85f, 0.28f), padded = new Vector3(0.276f, 0.961f, 0f);
    const float PadOff = 0.05f;
    // Hands behind his back.
    static readonly Vector3 idle = new Vector3(0.3f, -0.93f, -0.22f), folded = new Vector3(-0.8f, -0.32f, -0.5f);

    public Transform Neck, EyeL, EyeR;
    // The joints that GiantModel made. Jaws holds the wooden chin and carries the lower teeth.
    public Transform Head, Jaws, UpperL, UpperR, LowerL, LowerR;
    public SkinnedMeshRenderer Mask;
    public Renderer BallL, BallR;
    // Left before right. Uppers begin in the shoulder and Pads lie on it; Empties are the sleeves of an arm that has no hand here.
    public Transform[] Uppers, Pads, Empties;
    // Halfway between his body and his head.
    public Transform Legs, Throat;

    // How far each goes, from 0 to 1. Fear pulls the brows up and shrinks the pupils.
    [System.NonSerialized] public float Jaw, Grin, Fear, Lids;

    // One eye. X is up, y is to the side, in degrees.
    struct Ball
    {
        public Vector2 From, Now, To, Wanted;
        public float Jumped, Next;
    }

    static readonly int pupil = Shader.PropertyToID("_Pupil");

    Ball left, right;
    MaterialPropertyBlock block;
    bool hasLooked;

    // Both eyes at a place in the world. The head stays where the finale puts it.
    public virtual void LookAt(Vector3 place)
    {
        left.Wanted = Towards(EyeL, place);
        right.Wanted = Towards(EyeR, place);
        if (!hasLooked) Settle();
    }

    // Both eyes are where they have to be, without a jump: for the first picture.
    public void Settle()
    {
        hasLooked = true;
        left.From = left.Now = left.To = left.Wanted;
        right.From = right.Now = right.To = right.Wanted;
    }

    Vector2 Towards(Transform eye, Vector3 place)
    {
        Vector3 away = eye.parent.InverseTransformPoint(place) - eye.localPosition;
        float up = -Mathf.Atan2(away.y, new Vector2(away.x, away.z).magnitude) * Mathf.Rad2Deg, side = Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg;
        return new Vector2(Mathf.Clamp(up, -Up, Down), Mathf.Clamp(side, -Aside, Aside));
    }

    // Puts everything above on the meshes. Once a frame.
    public virtual void Pose()
    {
        block ??= new MaterialPropertyBlock();
        float time = Time.time;
        // The left one finds you. The other follows when it feels like it.
        Move(ref left, time, 0.05f, 0f);
        Move(ref right, time, 0.34f, 7.3f);
        Turn(EyeL, UpperL, LowerL, left.Now);
        Turn(EyeR, UpperR, LowerR, right.Now);

        // Never quite still, as in everything that lives.
        float narrow = Mathf.Clamp01(Mathf.Lerp(0.06f, 1f, Fear) + 0.035f * Mathf.Sin(time * 1.9f) + 0.02f * Mathf.Sin(time * 4.3f));
        block.SetFloat(pupil, narrow);
        BallL.SetPropertyBlock(block);
        BallR.SetPropertyBlock(block);

        Mask.SetBlendShapeWeight(0, Grin * 100f);
        Mask.SetBlendShapeWeight(1, Fear * 100f);
        Jaws.localRotation = Quaternion.Euler(Jaw * 13f, 0f, 0f);
        Throat.rotation = Quaternion.Slerp(transform.rotation, Neck.rotation, 0.5f);
        Vector3 up = Above;
        Legs.rotation = Quaternion.LookRotation(Vector3.Cross(transform.right, up), up);
    }

    // ---- Arms. Side 0 is left, 1 is right.

    Vector3 Above => transform.parent == null ? Vector3.up : transform.parent.up;

    static Vector3 Mirrored(Vector3 way, int side) => side == 0 ? new Vector3(-way.x, way.y, way.z) : way;

    public Vector3 Shoulder(int side) => Uppers[side].position;

    // From the shoulder to this hand, after both were placed. How many ordinary metres the wrist is too far away; then the sleeve gives way.
    public float Reach(int side, GiantHand hand)
    {
        float metre = transform.lossyScale.x, upper = UpperLong * metre, fore = ForeLong * metre;
        Vector3 from = Shoulder(side), wrist = hand.transform.position, way = wrist - from;
        float far = Mathf.Max(way.magnitude, 0.05f * metre), stretched = Mathf.Max(upper, far / Straightest - fore);
        way = far > way.magnitude ? -Above : way / far;
        // Out, down and back of whoever stands, also when he lies over the table.
        Vector3 up = Above, right = Vector3.ProjectOnPlane(transform.right, up).normalized, ahead = Vector3.Cross(right, up), goes = Mirrored(elbowed, side);
        Vector3 pole = Vector3.ProjectOnPlane((right * goes.x + up * goes.y + ahead * goes.z).normalized + hand.transform.up * Follows, way).normalized;
        float along = (stretched * stretched - fore * fore + far * far) / (2f * far);
        Vector3 elbow = from + way * along + pole * Mathf.Sqrt(Mathf.Max(0f, stretched * stretched - along * along));
        Hang(side, elbow - from, stretched / upper);
        hand.Point(elbow - wrist);
        Empties[side].gameObject.SetActive(false);
        return Mathf.Max(0f, far / metre - UpperLong - ForeLong);
    }

    // Without a hand to see: it is behind his back.
    public void Rest(int side)
    {
        Hang(side, transform.TransformDirection(Mirrored(idle, side)), 1f);
        Transform sleeve = Empties[side];
        sleeve.gameObject.SetActive(true);
        sleeve.SetPositionAndRotation(Uppers[side].TransformPoint(0f, -UpperLong, 0f), Quaternion.FromToRotation(-transform.up, transform.TransformDirection(Mirrored(folded, side))) * transform.rotation);
    }

    void Hang(int side, Vector3 way, float longer)
    {
        Vector3 from = transform.TransformDirection(Mirrored(easy, side)).normalized;
        way.Normalize();
        Uppers[side].rotation = Quaternion.FromToRotation(from, way) * Quaternion.FromToRotation(-transform.up, from) * transform.rotation;
        Uppers[side].localScale = new Vector3(1f, longer, 1f);
        // The shoulder piece slides to the neck when the arm comes up under it.
        Vector3 lies = transform.TransformDirection(Mirrored(padded, side)), inward = transform.TransformDirection(Mirrored(Vector3.left, side)), pad = lies + inward * (0.8f * Mathf.Max(0f, Vector3.Dot(lies, way)));
        float over = Vector3.Dot(pad.normalized, way) + PadOff;
        if (over > 0f) pad = pad.normalized - way * over;
        Pads[side].rotation = Quaternion.FromToRotation(lies, pad) * transform.rotation;
    }

    static void Move(ref Ball ball, float time, float waits, float seed)
    {
        // Rests, and then looks at something else about you. Or jumps after you when you have gone too far.
        float gone = (ball.Wanted - ball.To).magnitude;
        if (gone < Near) ball.Next = Mathf.Min(ball.Next, time + 1.6f);
        else if (ball.Next > time + waits) ball.Next = time + waits;
        if (time >= ball.Next || ball.Next > time + 10f)
        {
            Vector2 about = new Vector2(Mathf.Sin(time * 12.9f + seed), Mathf.Sin(time * 7.7f + seed * 2f)) * 0.7f;
            (ball.From, ball.To, ball.Jumped) = (ball.Now, ball.Wanted + about, time);
            ball.Next = time + 0.7f + 0.9f * Mathf.Abs(Mathf.Sin(time * 3.1f + seed));
        }
        ball.Now = Vector2.Lerp(ball.From, ball.To, Mathf.SmoothStep(0f, 1f, (time - ball.Jumped) / JumpSeconds));
    }

    void Turn(Transform eye, Transform upper, Transform lower, Vector2 now)
    {
        eye.localRotation = Quaternion.Euler(now.x, now.y, 0f);
        // The lids go along with the ball, and shut below its middle.
        float open = Mathf.Lerp(-35f, -44f, Fear) + now.x * 0.6f, under = Mathf.Lerp(28f, 33f, Fear) + now.x * 0.6f - Grin * 6f;
        upper.localRotation = Quaternion.Euler(Mathf.Lerp(open, 12f, Lids), 0f, 0f);
        lower.localRotation = Quaternion.Euler(Mathf.Lerp(under, 12f, Lids), 0f, 0f);
    }
}
