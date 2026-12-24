using UnityEngine;

// How he gets behind the planks at the end of the stare: arm, head, chest, hips and legs, one after the other through one gap. Only a function of the time, so everybody sees the same.
// Measured outside Unity against the planks of GreatLock: whoever changes a number here has to measure again, see Drafts/Round11/worm/Check.
public class DemonWorm
{
    // Metres before the planks where he stops.
    const float Before = 1.18f;
    // He goes in askew, so that whoever stands in the hall sees all of him and not only his back: degrees, and where he crosses the planks from their middle.
    const float Slant = 42f, Crosses = -0.4f, Taken = 0.4f, Stiff = 0.7f, Rolling = 24f;

    // What is heard, and when.
    public static readonly (float at, string name, float loud)[] Sounds =
    {
        (0.12f, "Turn neck", 0.9f), (0.55f, "Turn spine", 0.9f), (0.85f, "Turn stretch", 0.8f), (1.12f, "Turn arm", 1f), (1.32f, "Creak", 0.7f), (1.5f, "Turn breath", 0.8f), (1.62f, "Turn twitch", 1f),
        (1.98f, "Creak", 0.9f), (2.05f, "Turn ribs", 0.9f), (2.4f, "Turn twitch", 1f), (2.72f, "Turn fingers", 1f), (2.95f, "Creak", 0.8f), (3.25f, "Turn twitch", 0.7f),
    };

    // Second and value, one after the other. Metres are through the planks, up from the floor and aside, from the middle of the gap on the floor.
    static readonly float[]
        HipIn = { 0.35f, -1.18f, 0.8f, -1.26f, 1.2f, -1.26f, 1.36f, -0.98f, 1.55f, -0.98f, 1.7f, -0.62f, 1.95f, -0.62f, 2.08f, -0.2f, 2.35f, -0.2f, 2.48f, 0.2f, 2.86f, 0.24f, 2.99f, 0.78f, 3.18f, 0.8f, 3.34f, 1.55f, 3.8f, 3f, 4.3f, 4.3f },
        HipUp = { 0.35f, 0.99f, 0.7f, 0.8f, 1.2f, 0.93f, 1.55f, 1.05f, 3.34f, 1.03f, 3.7f, 0.42f },
        HipAside = { 2.99f, 0f, 3.34f, -0.15f, 3.7f, -0.9f, 4f, -0.9f, 4.3f, 0.9f },
        Bows = { 0.35f, 2f, 0.72f, 56f, 1.2f, 87f, 1.55f, 91f, 1.7f, 87f, 2.08f, 90f, 2.35f, 86f, 2.48f, 94f, 2.68f, 96f, 2.86f, 97f, 3.34f, 98f, 3.7f, 84f },
        Rolls = { 0.5f, 0f, 0.7f, 9f, 1.2f, -10f, 1.36f, 14f, 1.55f, 12f, 1.7f, -22f, 1.95f, -18f, 2.08f, 24f, 2.35f, 20f, 2.48f, -14f, 2.86f, -10f, 2.99f, 12f, 3.34f, 0f },
        Winds = { 1.2f, 0f, 1.36f, 5f, 1.7f, -7f, 2.08f, 8f, 2.48f, -7f, 2.99f, 6f, 3.34f, -14f, 3.7f, -40f, 4.1f, 30f },
        // The head: how far it is turned back to you while he stands, how flat it then lies along his way, and round which side.
        LooksBack = { 0.05f, 0f, 0.17f, 80f, 0.3f, 80f, 0.38f, 138f, 1f, 140f },
        HeadFlat = { 0.78f, 0f, 1.18f, 1f },
        HeadRolls = { 1.18f, -150f, 1.36f, -105f, 1.62f, -105f, 1.68f, -70f, 1.95f, -78f, 2.08f, -20f, 3.3f, 20f },
        // Once it is through it comes round to you, lying on its side, and looks out at you.
        Peeks = { 2.1f, 0f, 2.2f, 1f, 2.38f, 1f, 2.46f, 0f, 2.7f, 0f, 2.8f, 1f, 3.5f, 1f, 3.7f, 0f },
        // The arm that goes first, and how much longer it gets.
        HandIn = { 0.55f, -0.75f, 0.85f, -0.4f, 1.0f, -0.36f, 1.18f, 0.22f, 1.3f, 0.14f, 2.32f, 0.16f, 2.48f, 0.9f, 2.99f, 1.5f, 3.34f, 2.1f, 3.7f, 2.9f, 4.3f, 3.7f },
        HandUp = { 0.55f, 0.75f, 0.85f, 1.12f, 1.18f, 1.07f, 1.3f, 0.93f, 2.28f, 0.93f, 2.36f, 1.04f, 2.48f, 0.98f, 2.99f, 0.35f, 3.34f, 0.2f, 3.6f, 0.2f },
        HandAside = { 0.55f, 0.3f, 1f, 0.22f, 2.3f, 0.3f, 2.48f, 0.34f, 3.34f, 0.1f, 3.7f, -0.8f, 4f, -0.7f, 4.3f, 1.2f },
        Long = { 0.7f, 1f, 1.18f, 1.34f, 1.7f, 1.12f, 2.6f, 1.12f, 3.3f, 1f },
        // Its hand: 0 along the arm, 90 straight down behind the plank.
        HandHangs = { 1.18f, 0f, 1.3f, 82f, 2.3f, 82f, 2.42f, 0f },
        OtherIn = { 0.6f, -1f, 1.2f, -0.5f, 1.45f, -0.22f, 2.1f, -0.22f },
        OtherUp = { 0.6f, 0.5f, 1.2f, 1.0f, 1.45f, 0.96f, 2.1f, 0.96f },
        // Then it lies along him, pointing back at you.
        OtherTrails = { 2.1f, 0f, 2.3f, 1f, 3.34f, 1f, 3.6f, 0f },
        // The legs: the floor they stand on, how much they have left it, and where thigh and shin point then: 0 back at you, 90 down.
        FootLIn = { 0.3f, -1.18f, 0.55f, -0.98f },
        FootRIn = { 0.45f, -1.18f, 0.7f, -1.38f, 1.36f, -1.38f, 1.6f, -0.62f },
        LeavesL = { 1.55f, 0f, 1.8f, 1f }, LeavesR = { 1.98f, 0f, 2.12f, 1f },
        ThighL = { 1.6f, 60f, 1.8f, 14f, 1.95f, 22f, 2.08f, 4f, 3.34f, 2f, 3.6f, 18f }, ShinL = { 1.58f, 70f, 1.85f, -62f, 1.95f, -30f, 2.08f, -84f, 2.35f, -76f, 2.5f, -92f, 2.58f, -70f, 2.66f, -2f, 3.34f, 0f },
        ThighR = { 1.98f, 60f, 2.12f, 38f, 2.35f, 38f, 2.48f, 5f, 3.34f, 1f, 3.6f, 22f }, ShinR = { 1.98f, 88f, 2.35f, 94f, 2.5f, 78f, 2.68f, 84f, 2.74f, 40f, 2.79f, 52f, 2.86f, -4f, 3.34f, 0f };

    readonly DemonLook look;
    readonly Walker walker;
    readonly Transform[] sleeves = new Transform[2], cuffs = new Transform[2];

    public DemonWorm(DemonLook look)
    {
        (this.look, walker) = (look, look.Walker);
        for (int i = 0; i < 2; i++) (sleeves[i], cuffs[i]) = (walker.Arms[i].Upper.Find(i == 0 ? "Sleeve L" : "Sleeve R"), walker.Arms[i].Lower.Find(i == 0 ? "Cuff L" : "Cuff R"));
    }

    static float At(float[] track, float t)
    {
        if (t <= track[0]) return track[1];
        for (int i = 2; i < track.Length; i += 2)
            if (t < track[i]) return Mathf.SmoothStep(track[i - 1], track[i + 1], (t - track[i - 2]) / (track[i] - track[i - 2]));
        return track[track.Length - 1];
    }

    // Where he stops, and how he stands there. Planks: on the floor in the middle of them, looking through.
    public static Quaternion Heading(Transform planks) => planks.rotation * Quaternion.Euler(0f, Slant, 0f);
    public static Vector3 Start(Transform planks) => planks.TransformPoint(Crosses, 0f, 0f) + Heading(planks) * Vector3.back * Before;

    static float Shiver(float t, float seed) => Mathf.Sin(t * 47f + seed) * Mathf.Sin(t * 31f + seed * 2.3f);

    // After DemonLook has posed him.
    public void Show(Transform planks, float t, Vector3 view)
    {
        float share = Mathf.SmoothStep(0f, 1f, t / Taken), hurts = Mathf.InverseLerp(0.4f, 0.9f, t);
        Quaternion heading = Heading(planks), you = planks.rotation * Quaternion.Euler(0f, 180f, 0f);
        Vector3 middle = planks.TransformPoint(Crosses, 0f, 0f);
        Vector3 Place(float along, float up, float aside) => middle + heading * new Vector3(aside, up, along);

        Vector3 hips = Vector3.Lerp(walker.Body.position, Place(At(HipIn, t), At(HipUp, t) + 0.004f * hurts * Shiver(t, 1f), At(HipAside, t)), share);
        Quaternion bowed = heading * Quaternion.Euler(0f, At(Winds, t), 0f) * Quaternion.Euler(At(Bows, t), 0f, 0f) * Quaternion.Euler(0f, At(Rolls, t) + 1.5f * hurts * Shiver(t, 3f), 0f);
        Quaternion before = walker.Head.rotation;
        // What the gait made of the arms and legs, before the body takes them along.
        var was = new Quaternion[12];
        for (int i = 0; i < 4; i++)
        {
            Walker.Limb limb = i < 2 ? walker.Arms[i] : walker.Legs[i - 2];
            (was[i * 3], was[i * 3 + 1], was[i * 3 + 2]) = (limb.Upper.rotation, limb.Lower.rotation, limb.End.rotation);
        }
        walker.Body.SetPositionAndRotation(hips, Quaternion.Slerp(walker.Body.rotation, bowed, share));

        // Upright it turns on his neck; then it lies along his way, on one cheek.
        look.Neck.localRotation = Quaternion.Slerp(look.Neck.localRotation, Quaternion.identity, share);
        Quaternion back = heading * Quaternion.Euler(0f, At(LooksBack, t), 0f) * Quaternion.Euler(-4f, 0f, 9f * Mathf.InverseLerp(0.3f, 0.4f, t));
        Quaternion flat = heading * Quaternion.Euler(0f, At(Winds, t), 0f) * Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, At(HeadRolls, t) + 2f * hurts * Shiver(t, 5f), 0f);
        Quaternion peeks = you * Quaternion.Euler(0f, 0f, 96f + 3f * Shiver(t, 5f));
        walker.Head.rotation = Quaternion.Slerp(before, Quaternion.Slerp(Quaternion.Slerp(back, flat, At(HeadFlat, t)), peeks, At(Peeks, t)), Mathf.Clamp01(t / 0.1f));

        foreach (Transform eye in look.Eyes) eye.localRotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.LookRotation(Quaternion.Inverse(walker.Head.rotation) * (view - eye.position)), Rolling);

        for (int i = 0; i < 2; i++)
        {
            Arm(i, t, heading, Place);
            Leg(i, t, heading, Place);
        }
        for (int i = 0; i < 4 && share < 1f; i++)
        {
            Walker.Limb limb = i < 2 ? walker.Arms[i] : walker.Legs[i - 2];
            Quaternion lower = limb.Lower.rotation, end = limb.End.rotation;
            limb.Upper.rotation = Quaternion.Slerp(was[i * 3], limb.Upper.rotation, share);
            limb.Lower.rotation = Quaternion.Slerp(was[i * 3 + 1], lower, share);
            limb.End.rotation = Quaternion.Slerp(was[i * 3 + 2], end, share);
        }
    }

    void Arm(int i, float t, Quaternion heading, System.Func<float, float, float, Vector3> place)
    {
        Walker.Limb limb = walker.Arms[i];
        float side = i == 0 ? -1f : 1f, longer = i == 1 ? At(Long, t) : 1f, loose = Mathf.InverseLerp(0.95f, 1.12f, t) * (1f - Mathf.InverseLerp(3.3f, 3.6f, t));
        // Out of the joint: the first one ahead, the other one left behind.
        limb.Upper.localPosition += new Vector3(-side * 0.03f, i == 1 ? 0.1f : -0.06f, 0f) * loose;
        limb.Lower.localPosition *= longer;
        limb.End.localPosition *= longer;
        sleeves[i].localScale = cuffs[i].localScale = new Vector3(1f, longer, 1f);
        Vector3 forward = heading * Vector3.forward, aside = heading * Vector3.right * side;
        Vector3 wrist = i == 1 ? place(At(HandIn, t), At(HandUp, t), At(HandAside, t)) : place(At(OtherIn, t), At(OtherUp, t), -0.27f);
        limb.Reach(wrist, aside + Vector3.down * 0.15f, forward);
        Quaternion Along(Vector3 way) => Quaternion.LookRotation(Vector3.ProjectOnPlane(aside, way), -way);
        float hangs = i == 1 ? At(HandHangs, t) : Mathf.Lerp(0f, 78f, Mathf.InverseLerp(1.2f, 1.45f, t));
        Vector3 arm = limb.End.position - limb.Lower.position;
        limb.End.rotation = Along(Vector3.Slerp(arm.normalized, Vector3.down, hangs / 90f));
        float trails = i == 0 ? At(OtherTrails, t) : 0f;
        if (trails <= 0f) return;
        Quaternion behind = Along((-forward + aside * 0.03f).normalized);
        limb.Upper.rotation = Quaternion.Slerp(limb.Upper.rotation, behind, trails);
        limb.Lower.rotation = Quaternion.Slerp(limb.Lower.rotation, behind, trails);
        limb.End.rotation = Quaternion.Slerp(limb.End.rotation, behind, trails);
    }

    void Leg(int i, float t, Quaternion heading, System.Func<float, float, float, Vector3> place)
    {
        Walker.Limb limb = walker.Legs[i];
        float side = i == 0 ? -1f : 1f, left = At(i == 0 ? LeavesL : LeavesR, t), wide = Mathf.Lerp(0.09f, 0.17f, Mathf.InverseLerp(0.4f, 0.8f, t));
        Vector3 forward = heading * Vector3.forward, knee = heading * new Vector3(side * 0.5f, 0f, 1f), foot = place(At(i == 0 ? FootLIn : FootRIn, t), 0.085f, side * wide);
        // The heel comes up when he reaches too far.
        float far = Vector3.ProjectOnPlane(foot - limb.Upper.position, Vector3.up).magnitude, leg = limb.Lower.localPosition.magnitude + limb.End.localPosition.magnitude;
        float up = Mathf.Clamp(limb.Upper.position.y - foot.y - Mathf.Sqrt(Mathf.Max(0f, leg * leg * 0.99f - far * far)), 0f, 0.15f);
        limb.Reach(foot + Vector3.up * up, knee, forward);
        Quaternion Along(Vector3 way, Vector3 front) => Quaternion.LookRotation(Vector3.ProjectOnPlane(front, way), -way);
        limb.End.rotation = heading * Quaternion.Euler(8f + 330f * up, side * 12f, 0f);
        if (left <= 0f) return;
        // Face down, so his knees point at the floor.
        Vector3 Way(float down) => heading * new Vector3(side * 0.02f, -Mathf.Sin(down * Mathf.Deg2Rad), -Mathf.Cos(down * Mathf.Deg2Rad));
        Vector3 thigh = Way(At(i == 0 ? ThighL : ThighR, t)), shin = Way(At(i == 0 ? ShinL : ShinR, t) + 2f * Shiver(t, i + 7f)), front = Vector3.down + forward * 0.8f;
        limb.Upper.rotation = Quaternion.Slerp(limb.Upper.rotation, Along(thigh, front), left);
        limb.Lower.rotation = Quaternion.Slerp(limb.Lower.rotation, Along(shin, front), left);
        // The toes point along.
        limb.End.rotation = Quaternion.Slerp(limb.End.rotation, limb.Lower.rotation * Quaternion.Euler(Stiff * 90f, 0f, 0f), left);
    }

    // As the models were made. The joints themselves DemonLook puts back every frame.
    public void Leave()
    {
        for (int i = 0; i < 2; i++) sleeves[i].localScale = cuffs[i].localScale = Vector3.one;
    }
}
