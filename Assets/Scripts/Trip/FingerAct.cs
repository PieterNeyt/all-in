using System.Collections.Generic;
using UnityEngine;

// Your own two hands come up. The fingers grow far too long, joint by joint, and out of every tip comes the head of a friend.
// They whisper to each other, talk with the real voices, and then they all look at you.
public class FingerAct : TripAct
{
    const int Each = 5, Bones = 6;
    // Seconds.
    const float Rises = 1f, Grows = 1.15f, Joint = 0.23f, Born = 0.75f, Stares = 5.7f, Nears = 6.3f, Closes = 0.4f;
    // Everything stands this much closer and smaller than it seems, so that a wall never cuts through it.
    const float Small = 0.55f, HeadSize = 0.25f, Neck = 0.058f;

    // Where the heads end up before the eye, for the right hand: first finger to little finger, thumb.
    static readonly Vector3[] Tips = { new Vector3(0.36f, 0.135f, 0.44f), new Vector3(0.235f, 0.2f, 0.47f), new Vector3(0.115f, 0.125f, 0.5f), new Vector3(0.075f, -0.035f, 0.45f), new Vector3(0.4f, -0.055f, 0.4f) };
    // Seconds that every finger waits, and who whispers with whom: neighbours on the screen.
    static readonly float[] Waits = { 0.35f, 0f, 0.6f, 0.95f, 0.75f };
    static readonly int[] Partner = { 1, 0, 3, 2, 0 };

    // By number of the Speaker, and left before right.
    public TripHand[] Hands;
    public TripHead[] Heads;

    readonly TripHand[] hands = new TripHand[2];
    readonly TripHead[] heads = new TripHead[Each * 2];
    readonly TripFriend[] voices = new TripFriend[Each * 2];
    readonly Vector3[] points = new Vector3[Bones + 1];
    readonly float[] mouths = new float[Each * 2], lengths = new float[Bones];
    readonly List<Renderer> arms = new List<Renderer>();
    Transform root;
    Quaternion follows;
    float before, talking;
    int cracked;

    public override void Begin(Tripping trip)
    {
        Speaker me = TripCopy.Me(trip);
        root = new GameObject("Trip fingers").transform;
        for (int i = 0; i < 2; i++) hands[i] = Instantiate(Hands[(int)me * 2 + i], root);
        for (int i = 0; i < heads.Length; i++)
        {
            // Alone it is everybody, you too.
            voices[i] = trip.Friends.Count == 0 ? null : trip.Friends[i % trip.Friends.Count];
            heads[i] = Instantiate(Heads[voices[i] == null ? (i + (int)trip.Seed % 4) % 4 : (int)voices[i].Who], root);
            mouths[i] = 0f;
        }
        arms.Clear();
        foreach (OwnBody own in trip.View.GetComponentInParent<Player>().GetComponentsInChildren<OwnBody>())
            foreach (Walker.Limb arm in own.Gait.Walker.Arms) arms.AddRange(arm.Upper.GetComponentsInChildren<Renderer>(true));
        foreach (Renderer part in arms) part.forceRenderingOff = true;
        (follows, before, talking, cracked) = (trip.View.transform.rotation, 0f, 0f, 0);
    }

    public override void End(Tripping trip)
    {
        foreach (Renderer part in arms) if (part != null) part.forceRenderingOff = false;
        Destroy(root.gameObject);
    }

    static float Soft(float from, float to, float at) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, at));
    // Past the end and back.
    static float Pop(float t) => t <= 0f ? 0f : t >= 1f ? 1f : 1f + 2.2f * Mathf.Pow(t - 1f, 3f) + 1.2f * Mathf.Pow(t - 1f, 2f);
    static float Drift(float at, float seed) => Mathf.PerlinNoise(at, seed * 7.3f) * 2f - 1f;

    public override void Show(Tripping trip, float at, float length)
    {
        float delta = Mathf.Max(0f, at - before), calm = trip.IsCalm ? 0.35f : 1f;
        before = at;
        Transform eye = trip.View.transform;
        // They come along with the head a moment later.
        follows = Quaternion.Slerp(eye.rotation, Quaternion.Slerp(follows, eye.rotation, 1f - Mathf.Exp(-11f * delta)), calm);
        root.SetPositionAndRotation(eye.position, follows);
        root.localScale = Vector3.one * Small;

        float near = Soft(Nears, length - 0.15f, at) * calm;
        float loudest = 0f;
        for (int i = 0; i < voices.Length; i++) if (voices[i] != null) loudest = Mathf.Max(loudest, voices[i].Voice());
        talking = Mathf.MoveTowards(talking, loudest > 0.06f ? 1f : 0f, delta * 3f);
        for (int side = 0; side < 2; side++) Hand(side, at, near, calm, delta, eye);
        TripCopy.Shut(Soft(length - Closes, length - 0.12f, at));
    }

    void Hand(int side, float at, float near, float calm, float delta, Transform eye)
    {
        TripHand hand = hands[side];
        float way = side == 0 ? -1f : 1f, rise = Soft(0f, Rises, at - side * 0.12f), shiver = Soft(Grows, 3f, at) * calm;
        // The palm towards you, the arm down out of the picture. First you just look at them.
        Vector3 wrist = new Vector3(way * Mathf.Lerp(0.15f, 0.2f, Soft(1f, 3f, at)), Mathf.Lerp(-0.62f, -0.235f, rise) + 0.004f * Drift(at * 0.7f, side) - 0.03f * near, 0.44f - 0.05f * near);
        Quaternion turn = Quaternion.Euler(-14f + 6f * (1f - rise) + 1.6f * shiver * Drift(at * 9f, side + 3f), way * (8f + 10f * Mathf.Sin(at * 1.7f) * (1f - Soft(1f, 2f, at))), way * -7f) * Quaternion.LookRotation(Vector3.right * way, Vector3.down);
        hand.transform.SetLocalPositionAndRotation(wrist, turn);
        Quaternion back = Quaternion.Inverse(turn);
        for (int i = 0; i < Each; i++) Finger(hand, side, i, way, at, near, calm, delta, eye, wrist, back);
    }

    void Finger(TripHand hand, int side, int i, float way, float at, float near, float calm, float delta, Transform eye, Vector3 wrist, Quaternion back)
    {
        TripHand.Finger one = hand.Fingers[i];
        int number = side * Each + i;
        float begins = Grows + Waits[i] + 0.17f * side, all = 0f, whole = 0f;
        for (int k = 0; k < Bones; k++)
        {
            // One joint after the other, each with a jerk.
            float grown = Pop((at - begins) / Joint - k);
            lengths[k] = one.Lengths[k] * Mathf.LerpUnclamped(one.Ordinary, 1f, grown);
            all += lengths[k];
            whole += one.Lengths[k];
        }
        if (Mixer.Here != null && number == cracked && at > begins + Joint)
        {
            cracked++;
            if (cracked % 2 == 1) Mixer.Here.Play("Bone cracks", eye.position + eye.forward * 0.5f, 0.22f);
        }
        float far = Mathf.InverseLerp(one.Ordinary, 1f, all / whole), born = Pop((at - begins - Joint * Bones - 0.1f) / Born);

        // As it was made, a little bent. And on its way to its place before your eyes.
        Vector3 first = one.Root, straight = one.Way, inward = new Vector3(-way, 0f, 0f);
        points[0] = first;
        Vector3 tip = Tips[i];
        tip.x *= way * (side == 0 ? 1.06f : 1f);
        tip.y += side == 0 ? -0.012f : 0.01f;
        tip += new Vector3(Drift(at * 0.55f, number + 1f), Drift(at * 0.6f, number + 21f), Drift(at * 0.5f, number + 41f)) * 0.018f * calm;
        tip = Vector3.Lerp(tip, new Vector3(tip.x * 0.74f, tip.y * 0.56f, 0.3f), near);
        Vector3 end = back * (tip - wrist), last = back * new Vector3(tip.x * 0.55f, 1f, -0.25f).normalized;
        float step = 0f;
        for (int k = 0; k < Bones; k++)
        {
            step += lengths[k];
            float t = step / all, s = 1f - t;
            Vector3 plain = first + straight * step + inward * (step * step * 2.2f);
            Vector3 bow = first * (s * s * s) + (first + straight * all * 0.42f) * (3f * s * s * t) + (end - last * all * 0.3f) * (3f * s * t * t) + end * (t * t * t);
            points[k + 1] = Vector3.Lerp(plain, bow, Mathf.SmoothStep(0f, 1f, far));
            // Every joint bends another way than it should, and gets a jerk now and then.
            if (k == Bones - 1) continue;
            float jerk = Mathf.Pow(Mathf.PerlinNoise(at * 1.1f, number * 3.7f + k * 11f), 6f) * 3f * calm;
            points[k + 1] += new Vector3(Mathf.Sin(number * 2.4f + k * 2.7f), 0f, Mathf.Cos(number * 1.3f + k * 3.1f)) * (0.017f + 0.02f * jerk) * far * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.15f));
        }
        hand.Bend(i, points, new Vector3(way, 0f, 0f), 1f - Mathf.Clamp01((at - begins) / Joint - Bones + 1.4f), born);
        Head(number, side * Each + Partner[i], hand.transform, at, born, begins + Joint * Bones + 0.1f, near, delta, eye);
    }

    void Head(int number, int partner, Transform hand, float at, float born, float since, float near, float delta, Transform eye)
    {
        TripHead head = heads[number];
        bool isBorn = born > 0.001f;
        if (head.gameObject.activeSelf != isBorn) head.gameObject.SetActive(isBorn);
        if (!isBorn) return;
        Vector3 place = hand.localPosition + hand.localRotation * points[Bones], along = hand.localRotation * (points[Bones] - points[Bones - 1]).normalized;
        float stares = Soft(Stares + 0.05f * (number * 7 % 10) * 0.4f, Stares + 0.14f + 0.02f * (number * 7 % 10), at);
        // The finger is their neck.
        Vector3 up = Vector3.Slerp(along, Vector3.up, 0.45f + 0.3f * stares), towards = -place;
        Quaternion me = Quaternion.LookRotation(towards, up), him = me;
        if (heads[partner].gameObject.activeSelf)
        {
            Vector3 other = heads[partner].transform.localPosition - head.transform.localPosition;
            if (other.sqrMagnitude > 1e-4f) him = Quaternion.LookRotation(other.normalized * 0.8f + towards.normalized * 0.75f, up);
        }

        // Out of the finger with the eyes shut. Then they find each other.
        float seen = at - since, voice = voices[number] == null ? 0f : voices[number].Voice(), turn = Mathf.PerlinNoise(at * 0.8f, number * 5.1f), whispers = Soft(0.9f, 1.4f, seen) * (1f - stares);
        // Whoever talks says it to you.
        float aside = whispers * Mathf.SmoothStep(0f, 1f, (turn - 0.3f) * 4f) * (1f - Mathf.Clamp01(voice * 6f));
        Quaternion nod = Quaternion.Euler(5f * Mathf.Sin(at * 7f + number) * (whispers * 0.5f + voice), 0f, 7f * Drift(at * 0.9f, number + 60f) + 13f * stares * Mathf.Sin(number * 2.9f));
        Quaternion to = Quaternion.Slerp(me, him, aside) * nod;
        float size = HeadSize * born * (1f + 0.12f * near);
        // It turns where the neck comes out.
        head.transform.SetLocalPositionAndRotation(place + to * Vector3.up * (Neck * size) - along * 0.002f, to);
        head.transform.localScale = Vector3.one * size;

        // In turns, too soft to understand.
        bool isTurn = Mathf.Repeat(at * 0.9f + (number < partner ? 0f : 0.5f) + number * 0.13f, 1f) < 0.5f;
        float whisper = whispers * (isTurn ? 0.42f * Mathf.Abs(Mathf.Sin(at * 13f + number)) * Mathf.PerlinNoise(at * 5f, number) * 1.6f : 0f) * (1f - talking);
        float wanted = Mathf.Max(voice, whisper);
        mouths[number] = Mathf.MoveTowards(mouths[number], wanted, delta * (wanted > mouths[number] ? 14f : 8f));
        head.Open(mouths[number] * (1f - near));
        // One after the other they scream, and nothing comes out.
        head.Scream(Soft(0.1f + 0.05f * (number * 7 % 10), 0.5f + 0.05f * (number * 7 % 10), near) * (0.93f + 0.07f * Mathf.Sin(at * 31f + number)));
        float blink = Mathf.Clamp01(1.6f - Mathf.Abs(Mathf.Repeat(at * 0.41f + number * 0.37f, 1f) - 0.5f) * 55f) * (1f - stares);
        // Wide open in the end: the lids go up behind the eye.
        head.Blink(Mathf.Max(1f - Soft(0.55f, 0.8f, seen), blink) - 0.35f * stares);
        head.LookAt(Vector3.Lerp(eye.position, heads[partner].transform.position, aside > 0.5f && turn > 0.62f ? 1f : 0f));
    }
}
