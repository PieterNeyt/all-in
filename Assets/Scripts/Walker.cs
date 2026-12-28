using System;
using UnityEngine;

// A body that stands and walks by itself: a foot stays where it stands until it is lifted, also on stairs. Hands reach and carry.
public class Walker : MonoBehaviour
{
    const float Sole = 0.085f, Ball = 0.1f, Swing = 0.4f, HeelUp = 52f;

    public enum Hold { Side }

    // Where a handle goes through the closed left hand, the same as in Gait. And where it is on a case.
    static readonly Vector3 Grip = new Vector3(0.026f, -0.1f, 0f);
    const float Handle = 0.522f;

    [Serializable]
    public struct Limb
    {
        public Transform Upper, Lower, End;

        // Bends two bones so that the end lands on the target; the joint points towards the bend.
        public void Reach(Vector3 target, Vector3 bend, Vector3 forward)
        {
            float a = (Lower.position - Upper.position).magnitude, b = (End.position - Lower.position).magnitude;
            Vector3 way = target - Upper.position;
            float far = Mathf.Clamp(way.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.002f), angle = Mathf.Acos(Mathf.Clamp((a * a + far * far - b * b) / (2f * a * far), -1f, 1f));
            way.Normalize();
            Vector3 side = Vector3.ProjectOnPlane(bend, way).normalized, bone = way * Mathf.Cos(angle) + side * Mathf.Sin(angle), end = Upper.position + way * far;
            Turn(Upper, bone, forward);
            Turn(Lower, (end - Lower.position).normalized, forward);
        }

        static void Turn(Transform joint, Vector3 along, Vector3 forward) => joint.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(forward, along), -along);
    }

    public Speaker Who;
    public Transform Body, Head;
    public Limb[] Legs, Arms; // left, right
    public Transform[] Cases; // right hand, and for the strong one also left
    public Hold How;

    public void Find(Speaker who, Hold how, params Transform[] cases)
    {
        Transform Named(string name) => Array.Find(GetComponentsInChildren<Transform>(), t => t.name == name);
        Limb Of(string kind, string end, string side) => new Limb { Upper = Named($"Upper {kind} {side}"), Lower = Named($"Lower {kind} {side}"), End = Named($"{end} {side}") };
        (Who, How, Cases, Body, Head) = (who, how, cases, Named(who == Speaker.Host ? "Hips" : "Body"), Named("Head"));
        Legs = new[] { Of("leg", "Foot", "L"), Of("leg", "Foot", "R") };
        Arms = new[] { Of("arm", "Hand", "L"), Of("arm", "Hand", "R") };
    }

    float LegLength => Legs[0].Lower.localPosition.magnitude + Legs[0].End.localPosition.magnitude;
    public float ArmLength => Arms[0].Lower.localPosition.magnitude + Arms[0].End.localPosition.magnitude;

    // How far a foot stands from the middle.
    // From -1 to 1: how far the weight is over the right foot, a moment later. Set by Gait, for what he holds.
    [System.NonSerialized] public float Rocks;
    // His hands are at a task: the body faces it. Set by ChoreHands.
    [System.NonSerialized] public bool IsAtWork;

    public float Apart(int i) => (i == 0 ? -1f : 1f) * Mathf.Abs(Legs[i].Upper.localPosition.x) * 1.15f;

    // Where a hand is that does nothing.
    public Vector3 Hanging(int i) => Arms[i].Upper.position - Vector3.up * ArmLength * 0.93f + transform.right * (i == 0 ? -1f : 1f) * Mathf.Abs(Arms[i].Upper.localPosition.x) * 0.45f;

    // Where both arms hold something heavy.
    public Vector3 Chest => (Arms[0].Upper.position + Arms[1].Upper.position) / 2f + transform.forward * 0.3f - Vector3.up * 0.27f;

    // Places the whole body over two feet. The turn of the body comes on top of the heading; the feet stay where they are.
    public void Stand(Vector3 place, Quaternion heading, Vector3 left, Vector3 right, Quaternion turn, float bounce = 0f)
    {
        float leg = LegLength;
        Vector3 forward = heading * Vector3.forward;
        transform.SetPositionAndRotation(place, heading);
        Body.localPosition = new Vector3(0f, leg * 0.985f + Sole + 0.01f + bounce, 0f);
        Body.localRotation = turn;
        // The hips sink as far as the lowest foot needs.
        float sink = 0f;
        for (int i = 0; i < 2; i++)
        {
            Vector3 foot = (i == 0 ? left : right) + Vector3.up * Sole, hip = Legs[i].Upper.position, flat = Vector3.ProjectOnPlane(foot - hip, Vector3.up);
            sink = Mathf.Max(sink, hip.y - foot.y - Mathf.Sqrt(Mathf.Max(0f, (leg - 0.004f) * (leg - 0.004f) - flat.sqrMagnitude)));
        }
        Body.localPosition -= Vector3.up * sink;
        for (int i = 0; i < 2; i++)
        {
            Legs[i].Reach((i == 0 ? left : right) + Vector3.up * Sole, forward, forward);
            Legs[i].End.rotation = heading * Quaternion.Euler(0f, i == 0 ? -7f : 7f, 0f);
        }
    }

    public void Hand(int i, Vector3 target, float outwards = 0f) => Arms[i].Reach(target, -transform.forward + transform.right * (i == 0 ? -outwards : outwards) - Vector3.up * outwards * 0.5f, transform.forward);

    static float Side(int i) => i == 0 ? -1f : 1f;

    // One hand is two models: open, and closed around a handle.
    void Close(int i, bool isClosed)
    {
        Transform hand = Arms[i].End;
        hand.Find("Fist").gameObject.SetActive(isClosed);
        hand.GetComponent<MeshRenderer>().enabled = !isClosed;
    }

    // An empty hand, as the model was made.
    public void Open(int i)
    {
        Close(i, false);
        Arms[i].End.localRotation = Quaternion.Euler(-6f, Side(i) * -14f, 0f);
    }

    public Vector3 GripOf(int i) => Vector3.Scale(new Vector3(Grip.x * -Side(i), Grip.y, Grip.z), Arms[i].End.lossyScale);

    // Where the hand is when it holds something at this point.
    public Vector3 HandAt(int i, Vector3 handle) => handle - transform.rotation * GripOf(i);

    // The middle of an open palm.
    static readonly Vector3 Palm = new Vector3(0.021f, -0.075f, 0f);

    readonly Wrist[] wrists = { new Wrist(), new Wrist() };

    Vector3 PalmOf(int i) => Vector3.Scale(new Vector3(Palm.x * -Side(i), Palm.y, Palm.z), Arms[i].End.lossyScale);

    // The palm or the closed hand at this place and turned like this, as far as a wrist bends. Gives where it came: an arm is only so long.
    public Vector3 Has(int i, Vector3 at, Quaternion turn, bool isClosed)
    {
        Transform hand = Arms[i].End;
        Vector3 held = isClosed ? GripOf(i) : PalmOf(i);
        // The elbow of an arm that hangs down is behind it, or it would be in line with the arm and flip around.
        float low = Mathf.Clamp01(Vector3.Dot((at - turn * held - Arms[i].Upper.position).normalized, Vector3.down));
        Vector3 bend = transform.right * Side(i) * 0.6f - transform.forward * (0.3f + low) - Vector3.up * (1f - low * low);
        wrists[i].Reach(Arms[i], transform.rotation, Side(i), at, turn, held, bend, isClosed);
        return hand.position + hand.rotation * held;
    }

    // What a thing in this hand has to turn along with it: it was asked to be turned like this, and a wrist bends only so far.
    public Quaternion Gives(int i, Quaternion turn, bool isClosed) => Wrist.Gives(Arms[i].End.rotation, turn, isClosed);

    // An open hand that something else has put there: the palm stays, and the arm makes it easy for the wrist.
    public void Ease(int i, Vector3 bend)
    {
        Transform hand = Arms[i].End;
        wrists[i].Reach(Arms[i], transform.rotation, Side(i), hand.position + hand.rotation * PalmOf(i), hand.rotation, PalmOf(i), bend, false);
    }

    public void Grab(int i, Vector3 handle)
    {
        Close(i, true);
        Hand(i, HandAt(i, handle));
        Arms[i].End.rotation = transform.rotation;
    }

    // The weight keeps the arm straight, just beside the leg. On stairs it only bends as far as the case needs to stay clear of the next step.
    public void Carry(int i, int held, float swing, float ahead = 0f)
    {
        Transform item = Cases[held], hand = Arms[i].End;
        Vector3 shoulder = Arms[i].Upper.position, forward = transform.forward, right = transform.right;
        float aside = Mathf.Max(Mathf.Abs(Arms[i].Upper.localPosition.x) * 1.45f, Mathf.Abs(Apart(i)) + 0.2f), reach = ArmLength * 0.975f;
        Vector3 across = right * (Side(i) * aside - Vector3.Dot(shoulder - transform.position, right)) + forward * ahead;
        Vector3 place = shoulder + across - Vector3.up * Mathf.Sqrt(Mathf.Max(0f, reach * reach - across.sqrMagnitude));
        place.y = Mathf.Max(place.y, Plan.Over(place.z + 0.33f * item.localScale.y) + Handle * item.localScale.y - GripOf(i).y + 0.015f);
        Close(i, true);
        Hand(i, place);
        hand.rotation = Quaternion.AngleAxis(swing, right) * transform.rotation;
        Quaternion turn = hand.rotation * Quaternion.Euler(0f, 90f, 0f);
        item.SetPositionAndRotation(hand.position + hand.rotation * GripOf(i) - turn * Vector3.up * Handle * item.localScale.y, turn);
    }

    public void Show(Walk walk, float at)
    {
        float gone = walk.Gone(at), moving = Mathf.Clamp01((walk.Gone(at + 0.05f) - gone) / 0.05f / walk.Speed), leg = LegLength;
        float stride = walk.Stride > 0f ? walk.Stride : leg * 1.55f, wave = gone / stride * 2f * Mathf.PI;
        Vector3 place = walk.At(gone), ahead = walk.At(gone + 0.3f) - walk.At(gone - 0.3f);
        Quaternion heading = Quaternion.LookRotation(ahead);
        // The last one turns around on the spot.
        if (walk.TurnsAround > 0f) heading *= Quaternion.Euler(0f, 180f * Mathf.SmoothStep(0f, 1f, (at - walk.TurnsAround) / 0.7f), 0f);

        var feet = new Vector3[2];
        var heels = new float[2];
        for (int i = 0; i < 2; i++)
        {
            float phase = gone / stride + i * 0.5f, n = Mathf.Floor(phase), f = phase - n;
            Vector3 Plant(float step)
            {
                float where = (step + Swing + 0.3f - i * 0.5f) * stride;
                return Plan.Tread(walk.At(where) + Quaternion.LookRotation(walk.At(where + 0.2f) - walk.At(where - 0.2f)) * Vector3.right * Apart(i));
            }
            float t = Mathf.Clamp01(f / Swing), smooth = Mathf.SmoothStep(0f, 1f, t);
            Vector3 from = Plant(n - 1f), to = Plant(n), step = Vector3.Lerp(from, to, smooth) + Vector3.up * Mathf.Sin(t * Mathf.PI) * (0.11f * leg + Mathf.Abs(to.y - from.y) * 0.55f);
            // The heel comes up before the foot does, around the ball. Without it the hips fall at every step of the stairs.
            heels[i] = HeelUp * moving * (f < Swing ? 1f - Mathf.SmoothStep(0f, 1f, t / 0.7f) : Mathf.SmoothStep(0f, 1f, (f - 0.62f) / 0.38f));
            float up = Mathf.Sin(heels[i] * Mathf.Deg2Rad), flat = 1f - Mathf.Cos(heels[i] * Mathf.Deg2Rad);
            step += Quaternion.LookRotation(ahead) * Vector3.forward * (Ball * flat + Sole * up) + Vector3.up * (Ball * up - Sole * flat);
            feet[i] = Vector3.Lerp(Plan.Tread(place + heading * Vector3.right * Apart(i)), step, moving);
        }
        Stand(new Vector3(place.x, Plan.Slope(place.z), place.z), heading, feet[0], feet[1], Quaternion.Euler(4f * moving, Mathf.Sin(wave) * 5f * moving, Mathf.Cos(wave) * 2.5f * moving), Mathf.Cos(wave * 2f) * 0.012f * moving - 0.12f * Plan.OnStairs(place.z));
        for (int i = 0; i < 2; i++)
        {
            Legs[i].End.rotation *= Quaternion.Euler(heels[i], 0f, 0f);
            int held = i == 1 ? 0 : 1;
            if (held < Cases.Length)
            {
                Carry(i, held, Mathf.Sin(wave - 0.6f) * 4f * moving, Mathf.Sin(wave) * 0.04f * moving);
                continue;
            }
            // The host has only one kind of hand, and Manners moves it.
            if (Who != Speaker.Host) Open(i);
            Hand(i, Hanging(i) + transform.forward * (Mathf.Sin(wave) * ArmLength * 0.42f * moving));
        }
    }
}
