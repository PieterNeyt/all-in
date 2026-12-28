using System;
using UnityEngine;

// The film of how the host breaks and becomes the demon. Everything follows from the time, so it is the same on every computer, at every frame rate, and in the trailer.
// Whoever plays it puts him somewhere, calls Show with the seconds, and films from Eye.
public class DemonTurn
{
    // What only this film needs, on the prefab. Hidden otherwise.
    [Serializable]
    public class Things
    {
        public Transform[] Ribs;
        public Transform Gash, Splinter, Place;
        public GameObject Blob, Chip;
        public Light Rim;

        public void Show(bool isOn)
        {
            foreach (Transform rib in Ribs) rib.gameObject.SetActive(isOn);
            foreach (Component thing in new Component[] { Gash, Splinter, Place, Rim }) thing.gameObject.SetActive(isOn);
        }
    }

    enum Limbs { Body, Legs, Head, ArmL, ArmR, Hands }

    struct Burst
    {
        public float At;
        public string From;
        public Vector3 Way;
        public int Count;
        public bool IsChip;
    }

    public const float Scream = 7.35f;
    const float Snap = 1.55f, Tears = 1.98f, Breaks = 3.55f, Lands = 6.42f, Black = 8.1f;
    public const float Ends = 8.4f;
    // The cuts, and what of it is shown on later nights.
    static readonly float[] Cuts = { 0f, 1.3f, 2.35f, 3.45f, 4.35f, 5.05f, 6.15f, 7.05f };
    const int Most = 40;

    public static readonly (float at, string name)[] Sounds =
    {
        (0f, "Turn drone"), (0.62f, "Turn twitch"), (1.02f, "Turn twitch"), (Snap, "Turn neck"), (Tears, "Turn neck"), (Tears, "Turn mask"), (2.45f, "Turn spine"), (2.8f, "Turn ribs"), (Breaks, "Turn arm"),
        (3.72f, "Turn strings"), (3.8f, "Turn stretch"), (4.42f, "Turn fingers"), (5.15f, "Turn jaw"), (5.35f, "Turn tear"), (5.72f, "Turn horns"), (Lands, "Turn fall"), (6.78f, "Turn breath"), (Scream, "Turn scream"),
    };

    // ---- Time and value in turn, smooth in between ----

    static readonly float[]
        BodyGrows = { 2.4f, 0f, 2.75f, 0.35f, 2.8f, 0.4f, 2.84f, 0.85f, 6.1f, 0.85f, 6.3f, 1f },
        LegsGrow = { 2.4f, 0f, 3.4f, 0.5f, 6.1f, 0.6f, 6.35f, 1f },
        HeadGrows = { Tears, 0f, 2.05f, 0.42f, 5.15f, 0.5f, 5.35f, 0.55f, 5.6f, 0.74f, 5.72f, 0.76f, 5.8f, 0.86f, 5.92f, 0.88f, 6.02f, 1f },
        ArmRGrows = { Breaks, 0.1f, 3.6f, 0.4f, 3.8f, 0.42f, 3.9f, 0.62f, 3.98f, 0.62f, 4.08f, 0.84f, 4.14f, 0.84f, 4.26f, 1f },
        ArmLGrows = { 2.6f, 0f, 3.4f, 0.4f, 4.34f, 0.5f, 4.35f, 1f },
        HandsGrow = { 3.6f, 0f, 4.3f, 0.12f, 4.42f, 0.14f, 4.46f, 0.36f, 4.52f, 0.36f, 4.56f, 0.55f, 4.62f, 0.55f, 4.66f, 0.72f, 4.72f, 0.72f, 4.76f, 0.88f, 4.82f, 0.88f, 4.88f, 1f },
        Opens = { Snap, 0f, 1.6f, 0.35f, 1.9f, 0.1f, Tears, 0.1f, 2.04f, 0.6f, 2.35f, 0.15f, 2.5f, 0.8f, 3.4f, 0.55f, 5.05f, 0.05f, 5.15f, 0.05f, 5.2f, 0.62f, 5.26f, 0.5f, 5.35f, 0.55f, 5.6f, 0.98f, 5.72f, 0.8f, 5.8f, 1f, 6.15f, 0.95f, 6.45f, 0.45f, 7.05f, 0.3f, 7.25f, 0.16f, Scream, 0.2f, 7.42f, 1f },
        Bleeds = { 1.5f, 0f, 2.1f, 0.12f, 2.8f, 0.2f, 3.1f, 0.75f, 5.1f, 0.8f, 5.8f, 1f, 6.4f, 1.05f, 8f, 1.2f },
        // How far he has fallen on his hands.
        Falls = { 6.2f, 0f, Lands, 1f },
        Pitch = { 0f, 1f, 2.34f, 4f, 2.35f, 14f, 2.45f, 16f, 2.62f, -10f, 2.68f, -8f, 2.82f, -30f, 3.2f, -36f, 3.44f, -33f, 3.45f, 4f, Breaks, 6f, 3.62f, 20f, 4.34f, 10f, 4.35f, 2f, 5.15f, 0f, 5.35f, -9f, 5.72f, 6f, 5.85f, -10f, 6.14f, -6f, 6.15f, 18f },
        Yaw = { 0.6f, 0f, 0.64f, 9f, 0.72f, -3f, 0.86f, 0f, 1f, 0f, 1.04f, -14f, 1.14f, 3f, 1.26f, 0f, Snap, 0f, 1.6f, 10f, 1.9f, 4f, 2f, -8f, 2.3f, 0f, Breaks, 0f, 3.6f, 14f, 3.8f, 4f, 4.3f, 10f, 4.4f, 0f },
        Roll = { 0.6f, 0f, 0.65f, -5f, 0.8f, 0f, 1f, 0f, 1.05f, 7f, 1.2f, 0f, Snap, 0f, 1.61f, 9f, Tears, 5f, 2.04f, -8f, 2.34f, 0f, 3.54f, 0f, 3.6f, -12f, 4.34f, -8f, 4.4f, 0f },
        // Of the head, in the place where he stands and not on his back.
        HeadPitch = { 0f, 3f, 0.6f, 3f, 0.65f, 12f, 0.8f, 2f, Snap, 3f, 1.6f, -6f, Tears, 0f, 2.05f, 14f, 2.34f, 10f, 2.4f, 30f, 2.5f, 30f, 2.64f, -34f, 2.85f, -62f, 3.44f, -56f, 3.45f, 22f, Breaks, 26f, 3.62f, -18f, 4.3f, 8f, 5.05f, 16f, 5.14f, 18f, 5.2f, 3f, 5.35f, 0f, 5.6f, -9f, 5.71f, 10f, 5.78f, 15f, 6.1f, -4f, 6.2f, 24f, Lands, 34f, 6.5f, 54f, 6.7f, 40f, 7.05f, 46f, 7.27f, -2f, Scream, 3f, 7.43f, 1f, 8.1f, 7f },
        HeadYaw = { 0.6f, 0f, 0.65f, -12f, 0.75f, 0f, 1f, 0f, 1.05f, 16f, 1.2f, 0f, Snap, 0f, 1.6f, -14f, Tears, -10f, 2.04f, 12f, 2.34f, 8f, 2.35f, 0f, 3.44f, 0f, 3.45f, 26f, 4.34f, 34f, 4.35f, 0f },
        HeadRoll = { 1f, 0f, 1.04f, -9f, 1.2f, 0f, Snap, 0f, 1.6f, 74f, 1.66f, 58f, 1.9f, 63f, Tears, 60f, 2.04f, 122f, 2.1f, 104f, 2.34f, 109f, 2.35f, 30f, 3.44f, 12f, 3.45f, -14f, 4.3f, 12f, 5.05f, -5f, 5.14f, -7f, 5.2f, 11f, 5.6f, 4f, 5.72f, -8f, 5.8f, 10f, 6.1f, 0f, 7.05f, 24f, 7.27f, 17f, 7.42f, -7f, 8.1f, 6f },
        // An arm: forward, outwards, the elbow (below 0 is how it should bend) and the wrist.
        RaisesR = { 1f, 3f, 1.04f, 14f, 1.2f, 3f, 2.35f, 5f, 2.7f, -30f, 3.44f, -42f, 3.45f, 84f, Breaks, 90f, 3.6f, 66f, 3.7f, 80f, 4.34f, 88f, 4.35f, 64f, 5.04f, 68f, 5.05f, -14f, 6.14f, -22f, 6.15f, 10f },
        AsideR = { 0f, 5f, 2.35f, 6f, 2.8f, 34f, 3.44f, 42f, 3.45f, 8f, 4.34f, 12f, 4.35f, 34f, 5.04f, 32f, 5.05f, 36f, 5.72f, 32f, 5.8f, 46f, 6.14f, 42f, 6.15f, 14f },
        ElbowR = { 0.6f, -4f, 0.64f, -26f, 0.8f, -4f, 2.35f, -6f, 2.6f, -50f, 3.44f, -30f, 3.45f, -8f, 3.53f, -4f, 3.57f, 122f, 3.64f, 88f, 3.72f, 112f, 3.8f, 104f, 3.9f, 72f, 3.98f, 84f, 4.08f, 46f, 4.14f, 60f, 4.3f, 26f, 4.35f, -84f, 5.04f, -88f, 5.05f, -14f },
        WristR = { 3.53f, 0f, 3.58f, 60f, 3.7f, 20f, 3.9f, -50f, 4.3f, -20f, 4.35f, -14f, 4.42f, -10f, 4.48f, -34f, 4.6f, -4f, 4.68f, -30f, 4.8f, 0f, 4.9f, -26f, 5.04f, -8f, 5.05f, 0f },
        RaisesL = { 0.6f, 3f, 0.64f, 14f, 0.78f, 3f, 2.35f, 5f, 2.7f, -34f, 3.44f, -46f, 3.45f, 6f, 5.04f, -10f, 5.05f, -14f, 6.14f, -22f, 6.15f, 10f },
        AsideL = { 0f, 5f, 2.35f, 6f, 2.8f, 38f, 3.44f, 40f, 3.45f, 26f, 5.04f, 26f, 5.05f, 36f, 5.72f, 32f, 5.8f, 46f, 6.14f, 42f, 6.15f, 14f },
        ElbowL = { 1f, -4f, 1.04f, -30f, 1.2f, -4f, 2.35f, -6f, 2.6f, -64f, 3.44f, -40f, 3.45f, -10f, 5.05f, -14f },
        // When every rib comes through.
        RibComes = { 2.8f, 2.89f, 2.98f, 3.07f, 2.92f, 3.16f, 3.25f, 3.12f };

    static readonly Burst[] Bursts =
    {
        new Burst { At = Tears, From = "Head", Way = new Vector3(0.7f, 0.5f, 1.1f), Count = 16, IsChip = true },
        new Burst { At = 2.8f, From = "Chest", Way = new Vector3(0.6f, 0.9f, 1.5f), Count = 20 },
        new Burst { At = 2.98f, From = "Chest", Way = new Vector3(-0.3f, 0.7f, 1.7f), Count = 20 },
        new Burst { At = 3.56f, From = "Lower arm R", Way = new Vector3(0.6f, 0.8f, 0.8f), Count = 26 },
        new Burst { At = 4.46f, From = "Hand R", Way = new Vector3(0.2f, 0.9f, 0.4f), Count = 12 },
        new Burst { At = 4.66f, From = "Hand R", Way = new Vector3(-0.2f, 0.9f, 0.4f), Count = 14 },
        new Burst { At = 5.38f, From = "Head", Way = new Vector3(0f, -0.2f, 0.9f), Count = 22 },
        new Burst { At = 5.78f, From = "Eye R", Way = new Vector3(0.3f, 1.6f, 0.4f), Count = 26 },
        new Burst { At = Lands, From = "Head", Way = new Vector3(0f, 0.4f, 0.9f), Count = 30 },
        new Burst { At = 7.38f, From = "Head", Way = new Vector3(0f, -0.5f, 0.8f), Count = 14 },
    };

    readonly DemonLook look;
    readonly Walker walker;
    readonly Things things;
    readonly bool isGory, isFewer, isCalm;
    // How he looked when it began: no limb is ever less than that. Of his right side, his left side, and how much a joint goes with the left.
    readonly float right, left, stained;
    readonly float[] shares;
    readonly Limbs[] ofPart, ofJoint;
    // The joints that make him tall.
    static readonly string[] Upwards = { "Lower leg R", "Foot R", "Neck", "Head" };
    readonly int[] tall;
    readonly Vector3 hatAt;
    readonly float sheenRange;
    readonly Quaternion hatTurn;
    readonly Vector3[] ribs, from = new Vector3[Bursts.Length];
    readonly Transform[] drops = new Transform[Most], chips = new Transform[Most], joints;
    float last;

    // Where it is filmed from, for whoever has a camera.
    public Vector3 Eye { get; private set; }
    public Quaternion Turn { get; private set; }
    public float View { get; private set; }
    public bool IsBlack { get; private set; }

    // Fewer leaves out the scream into the lens, calm holds the camera still.
    public DemonTurn(DemonLook look, bool isGory = true, bool isFewer = false, bool isCalm = false, float danger = 0f)
    {
        (right, left, stained) = (DemonHalf.Right(danger), DemonHalf.Left(danger), danger * DemonLook.BloodEnds);
        shares = Array.ConvertAll(look.Joints, joint => DemonHalf.Share(joint.Joint.name));
        tall = Array.ConvertAll(Upwards, name => Array.FindIndex(look.Joints, joint => joint.Joint.name == name));
        (this.look, walker, things, this.isGory, this.isFewer, this.isCalm) = (look, look.Walker, look.Turn, isGory, isFewer, isCalm);
        (hatAt, hatTurn, sheenRange) = (look.Hat.localPosition, look.Hat.localRotation, look.Sheen.range);
        ofPart = Array.ConvertAll(look.Parts, part => Of(part.Filter.name));
        ofJoint = Array.ConvertAll(look.Joints, joint => Of(joint.Joint.name));
        ribs = Array.ConvertAll(things.Ribs, rib => rib.localPosition);
        Transform[] all = look.GetComponentsInChildren<Transform>(true);
        joints = Array.ConvertAll(Bursts, burst => Array.Find(all, t => t.name == burst.From));
        for (int i = 0; i < Most; i++) (drops[i], chips[i]) = (Copy(things.Blob), Copy(things.Chip));
        things.Show(true);
        look.Chest.localRotation = DemonGait.ChestLies;
        look.Flesh.Filter.gameObject.SetActive(true);
    }

    Transform Copy(GameObject thing)
    {
        Transform copy = UnityEngine.Object.Instantiate(thing).transform;
        copy.SetParent(look.transform, false);
        return copy;
    }

    static Limbs Of(string name) => name switch
    {
        "Chest" or "Chest skin" or "Neck" or "Throat" or "Upper arm L" or "Upper arm R" => Limbs.Body,
        "Sleeve L" or "Cuff L" or "Lower arm L" or "Hand L" => Limbs.ArmL,
        "Sleeve R" or "Cuff R" or "Lower arm R" or "Hand R" => Limbs.ArmR,
        "Fingers L" or "Fingers R" => Limbs.Hands,
        "Head" or "Face" or "Mouth" or "Horns" or "Eye L" or "Eye R" or "Eye L ball" or "Eye R ball" => Limbs.Head,
        _ => Limbs.Legs,
    };

    // Everything of this film is gone. How he looks is up to DemonLook again.
    public void Leave()
    {
        things.Show(false);
        for (int i = 0; i < Most; i++)
        {
            UnityEngine.Object.Destroy(drops[i].gameObject);
            UnityEngine.Object.Destroy(chips[i].gameObject);
        }
        for (int i = 0; i < ribs.Length; i++) things.Ribs[i].localPosition = ribs[i];
        look.Flesh.Filter.gameObject.SetActive(false);
        look.Hat.SetLocalPositionAndRotation(hatAt, hatTurn);
        look.Chest.localScale = Vector3.one;
        look.Lamp.enabled = false;
        look.Sheen.range = sheenRange;
    }

    public static float At(float[] track, float t)
    {
        if (t <= track[0]) return track[1];
        for (int i = 2; i < track.Length; i += 2)
            if (t < track[i]) return Mathf.SmoothStep(track[i - 1], track[i + 1], (t - track[i - 2]) / (track[i] - track[i - 2]));
        return track[track.Length - 1];
    }

    static float Own(int i, float seed) => Mathf.Repeat(Mathf.Sin(i * 12.9f + seed * 78.2f) * 437.5f, 1f);

    static float Shiver(float t, float seed) => Mathf.Sin(t * 47f + seed) * Mathf.Sin(t * 31f + seed * 2.3f);

    // How he is at this second of the film. His root stands where the film is made.
    public void Show(float seconds)
    {
        float delta = Mathf.Clamp(seconds - last, 0f, 0.1f);
        last = seconds;
        Shape(seconds);
        Pose(seconds);
        Break(seconds);
        look.Slime.Show(delta, look.Parts[look.Mouth], At(HeadGrows, seconds));
        Aim(seconds);
        Stare(seconds);
        Spray(seconds);
        IsBlack = seconds >= Black || isFewer && seconds >= Scream + 0.25f;
    }

    static float Grown(Limbs limbs, float t) => At(limbs switch { Limbs.Body => BodyGrows, Limbs.Legs => LegsGrow, Limbs.Head => HeadGrows, Limbs.ArmL => ArmLGrows, Limbs.ArmR => ArmRGrows, _ => HandsGrow }, t);

    void Shape(float t)
    {
        float blood = isGory ? Mathf.Max(stained, At(Bleeds, t)) : 0f, open = At(Opens, t);
        // The jaw trembles where it hangs.
        if (t > 5.2f) open = Mathf.Clamp01(open - 0.05f * Mathf.Abs(Shiver(t, 1f)) * open);
        for (int i = 0; i < ofPart.Length; i++)
        {
            look.Parts[i].Blood = blood;
            look.Parts[i].Show(Mathf.Max(right, Grown(ofPart[i], t)), Mathf.Max(left, Grown(ofPart[i], t)), open);
        }
        for (int i = 0; i < ofJoint.Length; i++) look.Joints[i].Show(Mathf.Max(right, Grown(ofJoint[i], t)), Mathf.Max(left, Grown(ofJoint[i], t)), shares[i]);
        look.Flesh.Show(Mathf.Max(right, Grown(Limbs.Head, t)), Mathf.Max(left, Grown(Limbs.Head, t)), open);
        // Thrown off by the second snap.
        float gone = Mathf.Max(0f, t - Tears);
        look.Hat.gameObject.SetActive(gone < 0.9f);
        look.Hat.SetLocalPositionAndRotation(hatAt + new Vector3(-0.5f, 1.1f - 1.5f * gone, 0.4f) * gone, hatTurn * Quaternion.Euler(-200f * gone, 40f * gone, 330f * gone));
    }

    void Pose(float t)
    {
        Vector3 place = look.transform.position;
        Quaternion heading = look.transform.rotation;
        float leg = walker.Legs[0].Lower.localPosition.magnitude + walker.Legs[0].End.localPosition.magnitude, fall = At(Falls, t);
        // A blow goes through him when he lands.
        float since = t - Lands, hit = since > 0f ? Mathf.Exp(-since * 9f) * Mathf.Sin(since * 26f) : 0f, hurts = Mathf.InverseLerp(1.4f, 2.8f, t), arched = Mathf.InverseLerp(2.5f, 2.8f, t) * (1f - Mathf.InverseLerp(3.4f, 3.46f, t));
        Quaternion upright = Quaternion.Euler(At(Pitch, t) + 1.6f * hurts * Shiver(t, 0f), At(Yaw, t) + 1.6f * hurts * Shiver(t, 2f), At(Roll, t) + 1.2f * hurts * Shiver(t, 4f));
        Quaternion fallen = Quaternion.Euler(70f + 6f * hit - 14f * Mathf.InverseLerp(7.05f, 7.3f, t), 0f, 4f * hit);
        float down = Mathf.Lerp(0.02f + 0.05f * hurts, leg * 0.4f + 0.05f * hit, fall);
        Vector3 Foot(int i) => place + heading * new Vector3(walker.Apart(i) * Mathf.Lerp(1f, 1.7f, fall), 0f, Mathf.Lerp(0f, i == 0 ? -0.34f : -0.1f, fall));
        walker.Stand(place, heading, Foot(0), Foot(1), Quaternion.Slerp(upright, fallen, fall), -down);
        for (int i = 0; i < 2; i++)
        {
            Gait.Hinge(walker.Legs[i], heading * Vector3.right);
            walker.Legs[i].End.rotation = heading * Quaternion.Euler(Mathf.Lerp(8f, 34f, fall), i == 0 ? -7f : 7f, 0f);
        }
        // The neck goes half the way of the head, otherwise it sticks out beside it.
        look.Neck.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 44f, Grown(Limbs.Body, t)) * Mathf.Lerp(1f, -0.4f, arched), 0f, Mathf.Clamp(At(HeadRoll, t) * 0.5f, -45f, 45f));
        walker.Head.rotation = heading * Quaternion.Euler(At(HeadPitch, t) + 1.5f * hurts * Shiver(t, 6f), At(HeadYaw, t), At(HeadRoll, t) + 2.5f * hurts * Shiver(t, 8f));
        // The skin swells where something pushes from inside.
        look.Chest.localScale = new Vector3(1f + 0.05f * arched * Shiver(t, 3f), 1f, 1f + arched * (0.1f + 0.07f * Shiver(t * 0.8f, 5f)));
        for (int i = 0; i < 2; i++) Arm(i, t, heading, upright, place, fall);
    }

    void Arm(int i, float t, Quaternion heading, Quaternion upright, Vector3 place, float fall)
    {
        float side = i == 0 ? -1f : 1f;
        Walker.Limb limb = walker.Arms[i];
        Quaternion upper = heading * Quaternion.Slerp(Quaternion.identity, upright, 0.6f) * Quaternion.Euler(-At(i == 0 ? RaisesL : RaisesR, t), 0f, 0f) * Quaternion.Euler(0f, 0f, side * At(i == 0 ? AsideL : AsideR, t));
        Quaternion lower = upper * Quaternion.Euler(At(i == 0 ? ElbowL : ElbowR, t), 0f, 0f), hand = lower * Quaternion.Euler(i == 0 ? 0f : At(WristR, t), side * -14f, 0f);
        // Before his own eyes, the palm to him.
        if (i == 1 && t >= Cuts[4] && t < Cuts[5]) hand = lower * Quaternion.Euler(At(WristR, t) + 4f * Shiver(t, 9f), -78f, 0f);
        (limb.Upper.rotation, limb.Lower.rotation, limb.End.rotation) = (upper, lower, hand);
        if (fall <= 0f) return;
        // Down on his claws, the left one first.
        float down = Mathf.SmoothStep(0f, 1f, (t - (i == 0 ? 6.24f : 6.28f)) / 0.16f);
        Vector3 floor = place + heading * new Vector3(side * (i == 0 ? 0.36f : 0.42f), 0.17f, i == 0 ? 0.82f : 0.62f);
        limb.Reach(Vector3.Lerp(limb.End.position, floor, down), heading * new Vector3(side, 0f, -1f), heading * Vector3.forward);
        Gait.Hinge(limb, heading * Vector3.right);
        limb.End.rotation = Quaternion.Slerp(hand, heading * Quaternion.Euler(-74f, side * 16f, 0f), down);
    }

    // The ribs lie in him and spring open; the elbow sticks out until the arm has grown over it.
    void Break(float t)
    {
        for (int i = 0; i < things.Ribs.Length; i++)
        {
            float since = t - RibComes[i], through = Mathf.Clamp01(since / 0.07f), side = i % 2 == 0 ? 1f : -1f, spring = since > 0f ? Mathf.Exp(-since * 8f) * Mathf.Sin(since * 40f) : 0f;
            Transform rib = things.Ribs[i];
            rib.gameObject.SetActive(since > 0f && t < Cuts[6]);
            rib.localPosition = ribs[i] + new Vector3(0f, 0f, -0.05f * (1f - through));
            rib.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, through);
            rib.localRotation = Quaternion.Euler(-8f + 5f * Own(i, 2f) + 12f * spring, side * (-50f * (1f - through) + 16f + 14f * spring + 3f * Shiver(t, i)), side * 6f);
        }
        float split = Mathf.Clamp01((t - 2.8f) / 0.08f) * Mathf.Lerp(0.7f, 1f, Mathf.InverseLerp(2.88f, 3.3f, t));
        things.Gash.gameObject.SetActive(isGory && split > 0f && t < Cuts[6]);
        things.Gash.localScale = new Vector3(Mathf.Max(0.01f, split) * (1f + 0.06f * Shiver(t, 7f)), 1f, 1f);
        bool isBroken = t >= Breaks && t < Cuts[4];
        things.Splinter.gameObject.SetActive(isBroken);
        if (!isBroken) return;
        things.Splinter.SetPositionAndRotation(walker.Arms[1].Lower.position, walker.Arms[1].Upper.rotation);
        things.Splinter.localScale = Vector3.one * Mathf.SmoothStep(1.15f, 0.55f, (t - 3.85f) / 0.45f);
    }

    // First he looks at you. Then they roll away, each its own way, and at the end they have you again.
    void Stare(float t)
    {
        float wild = Mathf.InverseLerp(Snap, 1.65f, t) * (1f - Mathf.InverseLerp(7.1f, 7.25f, t));
        for (int i = 0; i < 2; i++)
        {
            float turn = Mathf.Floor(t * 11f + i * 0.5f);
            Quaternion away = Quaternion.Euler(-14f + 12f * Mathf.Sin(turn * 12.9f), 16f * Mathf.Sin(turn * 7.7f + i * 2f), 0f), at = Quaternion.LookRotation(Quaternion.Inverse(walker.Head.rotation) * (Eye - look.Eyes[i].position));
            look.Eyes[i].localRotation = Quaternion.Slerp(Quaternion.RotateTowards(Quaternion.identity, at, 26f), away, wild) * Quaternion.Euler(0.8f * Shiver(t * 2f, i), 0.8f * Shiver(t * 2f, i + 3f), 0f);
        }
    }

    // What flies off him: always of the last burst of its kind.
    void Spray(float t)
    {
        foreach (bool isChip in new[] { false, true })
        {
            Transform[] all = isChip ? chips : drops;
            int now = -1;
            for (int i = 0; i < Bursts.Length; i++) if (Bursts[i].At <= t && Bursts[i].IsChip == isChip) now = i;
            float since = now < 0 ? 9f : t - Bursts[now].At;
            // Only once: what flies does not come along with him.
            if (now >= 0 && from[now] == Vector3.zero) from[now] = joints[now].TransformPoint(Middle(Bursts[now].From));
            for (int i = 0; i < Most; i++)
            {
                bool isOn = now >= 0 && i < Bursts[now].Count && since < 1.4f && (isGory || isChip);
                all[i].gameObject.SetActive(isOn);
                if (!isOn) continue;
                float quick = 0.5f + 1.3f * Own(i, 1f), floor = look.transform.position.y + 0.004f, size = isChip ? 0.25f + 0.7f * Own(i, 5f) : 0.5f + 2.2f * Own(i, 5f) * Own(i, 6f);
                Vector3 speed = look.transform.rotation * ((Bursts[now].Way + new Vector3(Own(i, 2f) - 0.5f, Own(i, 3f) - 0.4f, Own(i, 4f) - 0.5f) * 1.7f) * quick);
                Vector3 at = from[now] + speed * since + Vector3.down * (4.9f * since * since), moves = speed + Vector3.down * (9.8f * since);
                bool lies = at.y < floor;
                if (lies) at.y = floor;
                all[i].SetPositionAndRotation(at, lies ? Quaternion.Euler(90f, 360f * Own(i, 7f), 0f) : isChip ? Quaternion.Euler(900f * since * Own(i, 7f), 700f * since * Own(i, 8f), 0f) : Quaternion.LookRotation(moves));
                all[i].localScale = isChip ? Vector3.one * size : lies ? new Vector3(size * 1.6f, size * 1.6f, size * 0.2f) : new Vector3(size, size, size * (1f + 0.45f * moves.magnitude));
            }
        }
    }

    // The mouth, the breast and the root of a horn, on their joints.
    static Vector3 Middle(string joint) => joint switch { "Head" => new Vector3(0f, 0.06f, 0.14f), "Chest" => new Vector3(0f, 0.42f, 0.16f), "Eye R" => new Vector3(0.05f, 0.14f, 0f), _ => Vector3.zero };

    // ---- The camera and the light ----

    static float Knock(float t, float at) => t < at ? 0f : Mathf.Exp(-(t - at) * 9f);

    void Aim(float t)
    {
        int cut = Cuts.Length - 1;
        while (t < Cuts[cut]) cut--;
        float s = (t - Cuts[cut]) / ((cut < Cuts.Length - 1 ? Cuts[cut + 1] : Black) - Cuts[cut]), shakes = 0f, keyLight, rimLight, lowLight = 2f, tilt = 0f;
        Vector3 head = Local(walker.Head.position), hand = Local(walker.Arms[1].End.position), low = new Vector3(1.4f, 2.6f, -1.6f), eye, at, key, rim;
        switch (cut)
        {
            // Quite still, and too far away to be sure.
            case 0:
                (eye, at, View) = (new Vector3(0.1f, 1.05f, Mathf.Lerp(3.7f, 3.2f, s)), new Vector3(0f, 1.2f, 0f), 34f);
                (key, keyLight, rim, rimLight) = (new Vector3(0.6f, 2.9f, 0.9f), 7f, new Vector3(-1.1f, 2.3f, -1.2f), 8f);
                (low, lowLight) = (new Vector3(0.2f, 3.2f, 0.1f), 6f);
                break;
            // His face, from below.
            case 1:
                (eye, at, View) = (new Vector3(-0.1f, 1.6f, 0.98f - 0.1f * s), Vector3.Lerp(new Vector3(0f, 1.72f, 0.04f), Local(walker.Head.TransformPoint(new Vector3(0f, 0.17f, 0.08f))) - Taller(t), 0.65f), 37f);
                (key, keyLight, rim, rimLight) = (new Vector3(0.6f, 2.2f, 1f), 2.2f, new Vector3(-0.8f, 2.1f, -0.7f), 4f);
                shakes = Knock(t, Snap) + Knock(t, Tears);
                break;
            // His ribs, from above his own breast.
            case 2:
                (eye, at, View, tilt) = (new Vector3(0.6f - 0.1f * s, 1.62f, 1f - 0.14f * s), new Vector3(0f, 1.47f, 0.04f), 41f, 8f);
                (key, keyLight, rim, rimLight) = (new Vector3(-0.6f, 2.05f, 0.95f), 4.5f, new Vector3(0.9f, 1.9f, -0.5f), 2.5f);
                shakes = Knock(t, 2.8f) + 0.6f * Knock(t, 2.98f) + 0.6f * Knock(t, 3.16f);
                break;
            // The elbow, from the side.
            case 3:
                (eye, at, View, tilt) = (new Vector3(1.5f, 1.5f, 0.75f - 0.06f * s), new Vector3(0.2f, 1.45f, 0.38f), 46f, -5f);
                (key, keyLight, rim, rimLight) = (new Vector3(1f, 2.3f, 1.2f), 4.5f, new Vector3(-0.7f, 1.9f, 0.5f), 6f);
                shakes = 1.3f * Knock(t, Breaks);
                break;
            // His fingers, and behind them his face.
            case 4:
                (eye, at, View) = (hand + new Vector3(0.1f, 0.02f, 0.6f - 0.05f * s), hand + new Vector3(-0.1f, 0.13f, 0f), 50f);
                (key, keyLight, rim, rimLight) = (hand + new Vector3(0.45f, 0.45f, 0.6f), 3.6f, hand + new Vector3(0.5f, 0.35f, -0.4f), 2.4f);
                break;
            // The jaw and the horns.
            case 5:
                (eye, at, View) = (new Vector3(0.16f, 1.66f - 0.05f * s, 1.16f - 0.12f * s), new Vector3(0f, Mathf.Lerp(1.8f, 1.9f, Mathf.InverseLerp(5.6f, 5.8f, t)), 0.12f), 52f);
                (key, keyLight, rim, rimLight) = (new Vector3(-0.55f, 2.3f, 1f), 2.6f, new Vector3(0.9f, 2.4f, -0.6f), 4f);
                shakes = 0.7f * Knock(t, 5.15f) + Knock(t, 5.76f);
                break;
            // Far and low: he falls towards you.
            case 6:
                (eye, at, View) = (new Vector3(0.75f, 0.24f, 2.7f - 0.12f * s), new Vector3(0f, Mathf.Lerp(1.2f, 0.66f, At(Falls, t)), 0.2f), Mathf.Lerp(54f, 40f, At(Falls, t)));
                (key, keyLight, rim, rimLight) = (new Vector3(-1.2f, 1.3f, 1.5f), 7f, new Vector3(1.3f, 1.7f, -0.2f), 9f);
                (low, lowLight) = (new Vector3(-0.4f, 3f, 0.9f), 9f);
                shakes = 1.6f * Knock(t, Lands);
                break;
            // Into the lens. With fewer it stays where it is.
            default:
                float comes = isFewer ? 0f : Mathf.SmoothStep(0f, 1f, (t - Scream) / 0.09f);
                Vector3 mouth = head + new Vector3(0f, 0.08f, 0.1f);
                eye = Vector3.Lerp(new Vector3(0.05f, 0.5f, 1.75f), mouth + new Vector3(0.02f, -0.02f, 0.39f - 0.09f * Mathf.InverseLerp(Scream, Black, t)), comes);
                (at, View) = (Vector3.Lerp(head + new Vector3(0f, 0.02f, 0f), mouth, comes), Mathf.Lerp(38f, 60f, comes));
                (key, keyLight, rim, rimLight) = (Vector3.Lerp(new Vector3(0.45f, 1.5f, 1.5f), eye + new Vector3(0.12f, 0.1f, 0.02f), comes), Mathf.Lerp(3f, 0.12f, comes), new Vector3(-0.7f, 1.7f, -0.3f), 5f);
                // The one light is before his mouth, as in the scare: the room falls away.
                if (comes > 0f) (low, lowLight) = (eye + new Vector3(0f, -0.24f, -0.06f), 1f);
                shakes = comes * (0.45f + 0.3f * Mathf.Sin(t * 61f));
                break;
        }
        // The shots are made for somebody who begins as the host. His hand is where it is.
        if (cut != 4)
        {
            Vector3 taller = Taller(t);
            (eye, at, key, rim, low) = (eye + taller, at + taller, key + taller, rim + taller, low + taller);
        }
        Eye = look.transform.TransformPoint(eye);
        // Held by hand, and knocked at every break.
        Vector3 jolt = isCalm ? Vector3.zero : new Vector3(0.3f * Mathf.Sin(t * 5.1f) + 2.4f * shakes * Mathf.Sin(t * 71f), 0.3f * Mathf.Sin(t * 3.7f + 1f) + 2.4f * shakes * Mathf.Sin(t * 83f + 1f), 1.2f * shakes * Mathf.Sin(t * 57f));
        Turn = Quaternion.LookRotation(look.transform.TransformPoint(at) - Eye) * Quaternion.Euler(jolt.x, jolt.y, jolt.z + tilt);
        Put(look.Sheen, key, keyLight, 6f);
        Put(things.Rim, rim, rimLight, 6f);
        // The only one that the room sees.
        Put(look.Lamp, low, lowLight, 7f);
    }

    // How much he is above what he would be if he had begun as the host.
    Vector3 Taller(float t)
    {
        float high = 0f;
        foreach (int i in tall) high += Mathf.Abs(look.Joints[i].Joint.localPosition.y) - Mathf.Abs(look.Joints[i].At(Grown(ofJoint[i], t)).y);
        return Vector3.up * high;
    }

    Vector3 Local(Vector3 world) => look.transform.InverseTransformPoint(world);

    void Put(Light light, Vector3 at, float much, float range)
    {
        (light.enabled, light.intensity, light.range) = (true, much, range);
        light.transform.position = look.transform.TransformPoint(at);
    }
}
