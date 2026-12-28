using UnityEngine;

// The parts of the pit boss, and how he sits behind his table. Everything in the space of the table: guests are at +z.
// Whoever poses him says where everything should be; it gets there by itself, so between two poses nothing jumps.
public class PitBossBody
{
    public const int Arms = 4;
    // From the wrist, in the space of the hand: between the tips of the fingers and the thumb.
    const float GripIn = 0.135f, GripFar = 0.3f;
    // Degrees at the two joints of the fingers when they are shut.
    const float RootShuts = 55f, TipsShut = 75f;
    // From this speed on a hand stays on what it moves.
    public const float Follows = 20f;
    // The top of the table, half of it, and how far his nails stay off it.
    const float High = 0.95f, HalfX = 2.98f, HalfZ = 0.7f, Off = 0.004f;
    // The nail of his thumb in the space of the hand, for the right one, and those of his fingers in the space of their tips. As PitBossModel makes them.
    static readonly Vector3 thumbNail = new Vector3(-0.126f, -0.258f, 0.075f);
    static readonly Vector3[] nails = { new Vector3(0f, -0.2f, 0.08f), new Vector3(0f, -0.235f, 0.03f), new Vector3(0f, -0.223f, -0.03f), new Vector3(0f, -0.187f, -0.08f) };
    // Metres a second, for a hand that is on its way.
    const float Fastest = 5f;

    public struct Hand
    {
        // Where the grip has to come, which way the fingers go and where the palm looks; how far they are shut; how fast it goes there, and which way the elbow.
        public Vector3 Grip, Fingers, Palm, Pole;
        public float Shut, Drums, Speed;
        // Two fingers up and the other two shut: be quiet.
        public bool Counts;
    }

    // What is asked for in this frame.
    public readonly Hand[] Hands = new Hand[Arms];
    public Vector3 HeadAt, LooksAt;
    // Lean: from upright to over the table, in degrees. Roll and Twist: his weight. Jaw: degrees. Slow: how fast he goes there.
    public float Lean, Roll, Twist, Jaw, Tilt, Nod, Speed = 4f, Turns = 5f;

    readonly Hand[] now = new Hand[Arms];
    readonly float[] folds = new float[Arms];
    readonly Vector3[] goals = new Vector3[Arms], pace = new Vector3[Arms];
    readonly Transform root, chest, neck, jaw;
    readonly Transform[] uppers = new Transform[Arms], lowers = new Transform[Arms], hands = new Transform[Arms];
    readonly Transform[] fingers = new Transform[Arms * 2], tips = new Transform[Arms * 2];
    readonly float upper, lower, neckLong;
    readonly Vector3 neckAt;
    Vector3 head;
    Quaternion looks = Quaternion.identity;
    float lean, roll, twist, open;
    bool isSet;
    public readonly Transform Head;

    static float Side(int arm) => arm % 2 == 0 ? -1f : 1f;

    public PitBossBody(Transform figure)
    {
        root = figure;
        chest = figure.Find("Chest");
        neck = chest.Find("Neck");
        Head = chest.Find("Head");
        jaw = Head.Find("Jaw");
        (neckAt, neckLong) = (neck.localPosition, Head.localPosition.y - neck.localPosition.y);
        for (int i = 0; i < Arms; i++)
        {
            uppers[i] = chest.Find($"Upper arm {i}");
            lowers[i] = uppers[i].Find($"Lower arm {i}");
            hands[i] = lowers[i].Find($"Hand {i}");
            for (int pair = 0; pair < 2; pair++) tips[i * 2 + pair] = (fingers[i * 2 + pair] = hands[i].Find($"Fingers {pair}")).Find("Tips");
        }
        (upper, lower) = (lowers[0].localPosition.magnitude, hands[0].localPosition.magnitude);
    }

    static Quaternion TurnOf(int arm, Vector3 fingers, Vector3 palm)
    {
        Vector3 x = -Side(arm) * palm, y = -fingers;
        return Quaternion.LookRotation(Vector3.Cross(x, y), y);
    }

    static Vector3 GripOf(int arm) => new Vector3(-Side(arm) * GripIn, -GripFar, 0.01f);

    // Where the fingers of this hand really are, on the table.
    public Vector3 Held(int arm) => root.parent.InverseTransformPoint(hands[arm].TransformPoint(GripOf(arm)));
    public Quaternion HeldTurn(int arm) => Quaternion.Inverse(root.parent.rotation) * hands[arm].rotation;
    public Vector3 Mouth => root.parent.InverseTransformPoint(Head.TransformPoint(new Vector3(0f, 0.1f, 0.27f)));

    // Below his chin.
    public Vector3 Tie => root.parent.InverseTransformPoint(neck.position) + new Vector3(0f, -0.02f, 0.2f);
    // Which way his face looks.
    public Vector3 Ahead => root.parent.InverseTransformDirection(Head.forward);

    static float Near(float speed, float delta) => 1f - Mathf.Exp(-speed * delta);

    // Breath: metres that his chest rises.
    public void Put(float delta, float breath)
    {
        Transform table = root.parent;
        float slow = isSet ? Near(Speed, delta) : 1f;
        (lean, roll, twist) = (Mathf.Lerp(lean, Lean, slow), Mathf.Lerp(roll, Roll, slow), Mathf.Lerp(twist, Twist, slow));
        head = isSet ? Vector3.Lerp(head, HeadAt, slow) : HeadAt;
        open = isSet ? Mathf.Lerp(open, Jaw, Near(22f, delta)) : Jaw;

        root.localPosition = new Vector3(root.localPosition.x, breath, root.localPosition.z);
        chest.localRotation = Quaternion.Euler(lean, twist, roll);
        // The neck is as long as it has to be.
        Vector3 foot = chest.localPosition + root.localPosition + chest.localRotation * neckAt, along = head + Vector3.up * breath - foot;
        neck.rotation = table.rotation * Quaternion.FromToRotation(Vector3.up, along);
        float stretch = along.magnitude / neckLong, thin = 1f / Mathf.Sqrt(Mathf.Max(1f, stretch * 0.7f));
        neck.localScale = new Vector3(thin, stretch, thin);
        Head.position = table.TransformPoint(foot + along);
        Vector3 way = LooksAt - (foot + along);
        float yaw = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -125f, 125f), pitch = Mathf.Clamp(-Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -40f, 75f);
        Quaternion wanted = Quaternion.Euler(pitch + Nod, yaw, Tilt);
        looks = isSet ? Quaternion.Slerp(looks, wanted, Near(Turns, delta)) : wanted;
        Head.rotation = table.rotation * looks;
        jaw.localRotation = Quaternion.Euler(open, 0f, 0f);
        for (int i = 0; i < Arms; i++) Arm(i, delta, table);
        isSet = true;
    }

    void Arm(int i, float delta, Transform table)
    {
        Hand to = Hands[i];
        float side = Side(i), step = isSet ? Near(to.Speed, delta) : 1f;
        ref Hand own = ref now[i];
        Vector3 off = own.Grip - to.Grip;
        if (!isSet) own.Grip = to.Grip;
        else if (to.Speed >= Follows)
        {
            // What it holds may go as fast as it likes: only what the hand was off dies out.
            if ((to.Grip - goals[i]).sqrMagnitude < 0.01f) off = own.Grip - goals[i];
            own.Grip = to.Grip + off * (1f - step);
            pace[i] = (to.Grip - goals[i]) / Mathf.Max(delta, 0.001f);
        }
        else
        {
            // Over what stands on the table, and not through it.
            float hops = Mathf.Min(0.2f, 0.5f * Mathf.Max(0f, new Vector2(off.x, off.z).magnitude - 0.1f));
            pace[i] = Vector3.ClampMagnitude(pace[i], Fastest);
            own.Grip = Vector3.SmoothDamp(own.Grip, to.Grip + Vector3.up * hops, ref pace[i], 1.25f / to.Speed, Fastest, delta);
        }
        goals[i] = to.Grip;
        own.Fingers = isSet ? Vector3.Slerp(own.Fingers, to.Fingers, step).normalized : to.Fingers;
        own.Palm = Vector3.ProjectOnPlane(isSet ? Vector3.Slerp(own.Palm, to.Palm, step) : to.Palm, own.Fingers).normalized;
        own.Pole = isSet ? Vector3.Slerp(own.Pole, to.Pole, step) : to.Pole;
        own.Shut = Mathf.Lerp(own.Shut, to.Shut, step);
        folds[i] = Mathf.Lerp(folds[i], to.Counts ? 0.9f : 0f, step);
        own.Drums = Mathf.Lerp(own.Drums, to.Drums, isSet ? Near(6f, delta) : 1f);

        Quaternion turn = TurnOf(i, own.Fingers, own.Palm);
        Fold(i, side);
        Vector3 wrist = own.Grip - turn * GripOf(i);
        wrist.y += Sinks(i, side, wrist, turn);
        Reaching.Solve(chest.InverseTransformPoint(table.TransformPoint(wrist)) - uppers[i].localPosition, chest.InverseTransformDirection(table.TransformDirection(own.Pole)), upper, lower, out Quaternion first, out Quaternion second);
        (uppers[i].localRotation, lowers[i].localRotation) = (first, second);
        hands[i].rotation = table.rotation * turn;
    }

    // How far the lowest nail would be in the table.
    float Sinks(int arm, float side, Vector3 wrist, Quaternion turn)
    {
        float deep = Below(wrist + turn * new Vector3(side * thumbNail.x, thumbNail.y, thumbNail.z));
        for (int k = 0; k < nails.Length; k++)
        {
            Transform finger = fingers[arm * 2 + k / 2], tip = tips[arm * 2 + k / 2];
            deep = Mathf.Max(deep, Below(wrist + turn * (finger.localPosition + finger.localRotation * (tip.localPosition + tip.localRotation * nails[k]))));
        }
        return deep;
    }

    // Fades out over the edge, so that a hand that comes from behind the table does not jump.
    static float Below(Vector3 p)
    {
        float inside = Mathf.Min(HalfX - Mathf.Abs(p.x), HalfZ - Mathf.Abs(p.z));
        return p.y < High - 0.4f ? 0f : Mathf.Max(0f, High + Off - p.y) * Mathf.Clamp01(inside / 0.04f);
    }

    void Fold(int i, float side)
    {
        Hand own = now[i];
        for (int pair = 0; pair < 2; pair++)
        {
            // One pair after the other, as somebody drums who has all night.
            float lifts = own.Drums * Mathf.Max(0f, Mathf.Sin(Time.time * 9f + i * 1.3f - pair * 2.2f)), shut = own.Shut - 0.22f * lifts + folds[i] * pair;
            fingers[i * 2 + pair].localRotation = Quaternion.Euler(0f, 0f, -side * RootShuts * shut);
            tips[i * 2 + pair].localRotation = Quaternion.Euler(0f, 0f, -side * TipsShut * Mathf.Max(0f, shut));
        }
    }
}
