using UnityEngine;

// What a visitor does now, worked out by Visitors. At: in the bedroom. LooksAt: in the world. Gone: metres from his place. Walks: from 0 to 1 and back in one walk.
public struct VisitorMoment
{
    // From the black behind the door to where he stands.
    public const float Way = 3.1f;

    public Vector3 At, LooksAt;
    public float Gone, Walks, Time, Since, SincePick;
    public VisitorStep Step;
    public bool IsOffended;
    public int Pick;
    // What lies on her tray, -1 where nothing lies.
    public int[] Cards;

    // From 0 to 1 when he comes to stand still, and back when he goes.
    public float Standing => Step == VisitorStep.Enters ? 0f : Step == VisitorStep.Leaves ? 1f - Mathf.SmoothStep(0f, 1f, Since / 0.7f) : Mathf.SmoothStep(0f, 1f, Since / 0.7f);
}

// An arm of two pieces and a hand, in the space of its shoulders. A hand hangs along -y, and its palm is on the side of the body.
public class VisitorArm
{
    readonly Transform upper, lower, hand;
    readonly float first, second, side;

    public Transform Hand => hand;

    public VisitorArm(Transform shoulders, string name, float side)
    {
        upper = shoulders.Find("Upper arm " + name);
        lower = upper.Find("Lower arm " + name);
        hand = lower.Find("Hand " + name);
        (first, second, this.side) = (-lower.localPosition.y, -hand.localPosition.y, side);
    }

    // Everything in the space of root: where the wrist goes, the way the elbow points, the fingers and the palm.
    public void Put(Transform root, Vector3 wrist, Vector3 elbow, Vector3 fingers, Vector3 palm)
    {
        Transform shoulders = upper.parent;
        Vector3 to = shoulders.InverseTransformPoint(root.TransformPoint(wrist)) - upper.localPosition;
        Reaching.Solve(to, shoulders.InverseTransformDirection(root.TransformDirection(elbow)), first, second, out Quaternion one, out Quaternion two);
        (upper.localRotation, lower.localRotation) = (one, two);
        Vector3 y = -fingers.normalized, x = -side * Vector3.ProjectOnPlane(palm, y).normalized;
        hand.rotation = root.rotation * Quaternion.LookRotation(Vector3.Cross(x, y), y);
    }
}

// The fortune teller: shawls down to the floor, a veil of coins with nothing behind it, and four pairs of arms.
public class TellerBody
{
    // The cards on the tray, in its space, and how a card is held up when it is turned.
    const float Apart = 0.19f, Held = 0.3f;

    readonly Transform root, chest, veil;
    readonly Transform[] cards = new Transform[3], faces = new Transform[VisitorRules.Count];
    readonly VisitorArm[] arms = new VisitorArm[8];
    public readonly Transform Head, Tray;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Smooth(float from, float to, float now) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, now));

    public TellerBody(Transform figure)
    {
        root = figure;
        chest = figure.Find("Chest");
        Head = chest.Find("Head");
        veil = Head.Find("Veil");
        Tray = figure.Find("Tray");
        for (int i = 0; i < 3; i++) cards[i] = Tray.Find("Card " + i);
        for (int i = 0; i < faces.Length; i++) faces[i] = Tray.Find("Face " + i);
        for (int i = 0; i < 8; i++) arms[i] = new VisitorArm(chest, i.ToString(), i % 2 == 0 ? 1f : -1f);
    }

    public Transform Card(int i) => cards[i];

    public void Pose(VisitorMoment now, float delta)
    {
        float t = now.Time, stands = now.Standing, turned = now.Pick >= 0 ? now.SincePick : -1f, shows = now.Pick >= 0 ? Smooth(0f, 0.9f, turned) * (1f - Smooth(VisitorRules.Shows - VisitorRules.Sweeps, VisitorRules.Shows, turned)) : 0f;
        Vector3 eye = root.parent.InverseTransformPoint(now.LooksAt) - now.At;
        float yaw = Mathf.Clamp(Mathf.Atan2(eye.x, eye.z) * Mathf.Rad2Deg, -70f, 70f);
        // She glides: nothing below the hem that walks, only the hem that swings.
        root.localPosition = now.At + V(0.05f * Mathf.Sin(now.Gone * 4.2f), 0.02f * Mathf.Sin(now.Gone * 8.4f), 0f);
        root.localRotation = Quaternion.Euler(0f, 0.6f * yaw * stands, 2.5f * Mathf.Sin(now.Gone * 4.2f + 1f));
        chest.localRotation = Quaternion.Euler(5f + 1.2f * Mathf.Sin(t * 1.1f) + 5f * now.Walks, 1.5f * Mathf.Sin(t * 0.6f), 1.5f * Mathf.Sin(t * 0.83f));
        Vector3 to = root.InverseTransformPoint(now.LooksAt) - root.InverseTransformPoint(Head.position);
        float up = -Mathf.Atan2(to.y, Mathf.Max(0.3f, V(to.x, 0f, to.z).magnitude)) * Mathf.Rad2Deg;
        // Too far aside, and now and then a little shake that makes the coins speak.
        float shake = 4f * Mathf.Sin(t * 21f) * Mathf.Exp(-3f * Mathf.Repeat(t, 4.3f));
        Head.localRotation = Quaternion.Euler(Mathf.Clamp(up, -25f, 30f), Mathf.Clamp(0.4f * yaw, -35f, 35f) * stands + shake, 13f * Mathf.Sin(t * 0.7f) + (now.IsOffended ? 9f : 0f));
        veil.localRotation = Quaternion.Euler(-6f * now.Walks + 2f * Mathf.Sin(t * 1.9f), 0f, -0.35f * shake - 5f * Mathf.Sin(t * 0.7f + 0.5f));
        PoseCards(now, turned, shows);
        PoseArms(now, t, stands, shows, to);
    }

    void PoseCards(VisitorMoment now, float turned, float shows)
    {
        bool isPicked = now.Pick >= 0;
        float swept = Smooth(VisitorRules.Shows - VisitorRules.Sweeps, VisitorRules.Shows, turned), missed = Smooth(1.5f, 2f, turned);
        foreach (Transform face in faces) face.gameObject.SetActive(false);
        for (int i = 0; i < 3; i++)
        {
            // From the heap in the middle to their places, one after the other.
            float dealt = now.Step != VisitorStep.Stands ? 0f : Smooth(0.2f + 0.3f * i, 0.6f + 0.3f * i, now.Since) * (1f - swept);
            bool isIt = now.Pick == i, isThere = now.Step == VisitorStep.Enters || now.Cards[i] >= 0;
            cards[i].gameObject.SetActive(isThere);
            Vector3 lies = Vector3.Lerp(V(0f, 0.012f + 0.005f * i, 0f), V((i - 1) * Apart, 0.012f, 0f), dealt);
            // The one that was turned lifted with its back to everybody, and then around. The other two where they lie, so that everybody sees what he missed.
            float over = isIt ? Smooth(0.9f, 1.4f, turned) * (1f - swept) : isPicked ? missed * (1f - swept) : 0f;
            cards[i].localPosition = isIt ? Vector3.Lerp(lies, V(0f, Held, 0.05f), shows) : lies + V(0f, 0.09f * Mathf.Sin(over * Mathf.PI), 0f);
            cards[i].localRotation = isIt ? Quaternion.Euler(78f * shows, 0f, 180f * over) : Quaternion.Euler(0f, (i - 1) * 4f * dealt, 180f * over);
            if (!isPicked || !isThere || over <= 0.5f) continue;
            Transform shown = faces[now.Cards[i]];
            shown.gameObject.SetActive(true);
            (shown.localPosition, shown.localRotation) = (cards[i].localPosition, cards[i].localRotation);
        }
    }

    void PoseArms(VisitorMoment now, float t, float stands, float shows, Vector3 to)
    {
        float Sway(int i, float fast) => Mathf.Sin(t * fast + i * 1.7f);
        // The first arm points, longer than an arm is; with the other one of that pair she beckons.
        float points = stands * (1f - shows);
        Vector3 way = Vector3.ProjectOnPlane(to, Vector3.up).normalized, tip = V(0.24f, 1.68f, 0.05f) + way * 0.86f + V(0f, 0.03f * Sway(0, 2.3f), 0f);
        Vector3 folded = V(0.17f, 1.5f + 0.02f * Sway(0, 1.3f), 0.36f);
        arms[0].Put(root, Vector3.Lerp(folded, tip, points), V(1f, -0.4f, -0.2f), Vector3.Lerp(V(-0.5f, 0.8f, 0.2f), way, points), Vector3.Lerp(V(-0.4f, 0f, -1f), V(-0.2f, -1f, 0f), points));
        float beckons = 0.5f + 0.5f * Mathf.Sin(t * 3.1f);
        arms[1].Put(root, V(-0.3f, 1.62f + 0.05f * beckons + 0.02f * Sway(1, 1.1f), 0.46f + 0.05f * beckons), V(-1f, -0.5f, -0.1f), V(0.25f, 0.9f, 0.7f - 0.9f * beckons), V(0.1f, 0.3f, -1f));
        // Two hold the tray.
        for (int i = 2; i < 4; i++)
        {
            float side = i == 2 ? 1f : -1f;
            arms[i].Put(root, root.InverseTransformPoint(Tray.position) + V(side * 0.375f, -0.035f, -0.08f), V(side, -0.6f, -0.3f), V(-side * 0.55f, -0.05f, 0.85f), Vector3.up);
        }
        // Two deal the cards, hover above them, and one of them lifts what was turned.
        for (int i = 4; i < 6; i++)
        {
            float side = i == 4 ? 1f : -1f, deals = now.Step == VisitorStep.Stands ? Smooth(0f, 0.3f, now.Since) * (1f - Smooth(1.1f, 1.5f, now.Since)) : 0f;
            Vector3 tray = root.InverseTransformPoint(Tray.position), above = tray + V(side * (0.13f + 0.1f * Mathf.Sin(t * 9f + i) * deals + 0.03f * Sway(i, 0.9f)), 0.19f + 0.02f * Sway(i, 1.7f), -0.17f + 0.05f * Mathf.Cos(t * 9f + i) * deals);
            Vector3 holds = tray + V(side * 0.085f, Held - 0.17f, -0.06f);
            // Both flat behind the card: look.
            arms[i].Put(root, Vector3.Lerp(above, holds, shows), V(side, 0.3f, -0.2f), Vector3.Lerp(V(-side * 0.3f, -0.6f, 0.8f), V(-side * 0.12f, 1f, 0.12f), shows), Vector3.Lerp(V(0f, -1f, -0.5f), V(0f, 0f, 1f), shows));
        }
        // And two that nobody asked for wring each other, low against her belly.
        for (int i = 6; i < 8; i++)
        {
            float side = i == 6 ? 1f : -1f, rubs = 0.03f * Mathf.Sin(t * 2.6f) * side;
            arms[i].Put(root, V(side * 0.115f, 0.79f + rubs, 0.52f + 0.5f * rubs), V(side, -0.5f, -0.1f), V(-side * 0.85f, 0.25f + 6f * rubs, 0.5f), V(-side * 0.3f, 0f, -1f));
        }
    }
}

// The photographer: under the black cloth his neck goes over into the camera. The camera walks on its three legs, and the coat comes along.
public class PhotographerBody
{
    const float Hinge = 1.42f, Wide = 0.56f, Stride = 0.62f, High = 0.16f;

    readonly Transform root, coat, camera;
    readonly Transform[] legs = new Transform[3], feet = new Transform[3];
    readonly VisitorArm[] arms = new VisitorArm[2];
    readonly float lens;
    float yaw, pitch;
    public readonly Transform Lens, Powder;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Smooth(float from, float to, float now) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, now));

    public PhotographerBody(Transform figure)
    {
        root = figure;
        coat = figure.Find("Coat");
        camera = figure.Find("Camera");
        Lens = camera.Find("Lens");
        for (int i = 0; i < 3; i++)
        {
            legs[i] = figure.Find("Leg " + i);
            feet[i] = legs[i].Find("Foot " + i);
        }
        for (int i = 0; i < 2; i++) arms[i] = new VisitorArm(coat, i.ToString(), i == 0 ? 1f : -1f);
        Powder = arms[0].Hand.Find("Powder");
        lens = Lens.localPosition.y;
    }

    public void Pose(VisitorMoment now, float delta)
    {
        float t = now.Time, stands = now.Standing, flashed = now.Step == VisitorStep.Stands ? now.Since - VisitorRules.FlashAt : -1f;
        float kick = flashed > 0f ? Mathf.Exp(-6f * flashed) : 0f;
        Vector3 to = root.parent.InverseTransformPoint(now.LooksAt) - now.At - V(0f, Hinge + lens, 0f);
        // As a bird: still, then at once somewhere else.
        float follows = 1f - Mathf.Exp(-14f * delta);
        yaw = Mathf.Lerp(yaw, Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -60f, 60f) * stands, follows);
        pitch = Mathf.Lerp(pitch, Mathf.Clamp(-Mathf.Atan2(to.y, Mathf.Max(0.4f, V(to.x, 0f, to.z).magnitude)) * Mathf.Rad2Deg, -16f, 16f) * stands, follows);
        float bounce = 0.03f * Mathf.Abs(Mathf.Sin(now.Gone * 3f * Mathf.PI / Stride)) * now.Walks;
        root.localPosition = now.At + V(0f, bounce, 0f);
        // The cloth takes what the camera turns more than he does.
        root.localRotation = Quaternion.Euler(0f, 0.75f * yaw, 0f);
        camera.localRotation = Quaternion.Euler(pitch - 5f * kick, 0.25f * yaw, 4f * Mathf.Sin(t * 0.6f) * stands);
        coat.localRotation = Quaternion.Euler(1.5f * Mathf.Sin(t * 1.2f) + 4f * now.Walks, 0f, 2f * Mathf.Sin(t * 0.9f) + 3f * Mathf.Sin(now.Gone * 5f) * now.Walks);
        for (int i = 0; i < 3; i++) Walk(i, now, bounce);
        // The powder high beside him, the ball of the shutter low in the other hand.
        float lifts = now.Step == VisitorStep.Stands ? Smooth(0.6f, 1.4f, now.Since) * (1f - Smooth(1.6f, 2.4f, flashed)) : 0f;
        Vector3 carried = V(0.42f, 1.2f + 0.02f * Mathf.Sin(t * 1.3f), 0.02f), high = V(0.5f, 1.74f + 0.012f * Mathf.Sin(t * 1.7f) - 0.05f * kick, 0.02f);
        arms[0].Put(root, Vector3.Lerp(carried, high, lifts), V(1f, -0.6f, -0.4f), V(0f, 1f, 0.1f), V(-0.2f, 0f, 1f));
        float squeezes = flashed > -0.25f && flashed < 0.3f ? 1f : 0f;
        arms[1].Put(root, V(-0.4f, 1.12f + 0.02f * squeezes, 0.16f + 0.015f * Mathf.Sin(t * 1.5f)), V(-1f, -0.6f, -0.4f), V(0.3f, 0.35f, 1f), V(0.6f, 0.7f, 0f));
    }

    // One ahead and two aside, one in the air at a time. What stands stays where it is while he goes on.
    void Walk(int i, VisitorMoment now, float bounce)
    {
        float turn = i * 120f * Mathf.Deg2Rad, along = 0f, up = 0f;
        float phase = Mathf.Repeat(now.Gone / Stride + i / 3f, 1f), isWalking = Mathf.InverseLerp(0f, 0.15f, now.Walks);
        const float air = 0.34f;
        // Gone grows backwards, so a foot that stands comes forward against him.
        if (phase < 1f - air) along = Mathf.Lerp(-0.5f, 0.5f, phase / (1f - air));
        else
        {
            float t = (phase - 1f + air) / air;
            (along, up) = (Mathf.SmoothStep(0.5f, -0.5f, t), Mathf.Sin(t * Mathf.PI));
        }
        Vector3 hinge = legs[i].localPosition, foot = V(Mathf.Sin(turn) * Wide, 0f, Mathf.Cos(turn) * Wide);
        foot += root.InverseTransformDirection(root.parent.TransformDirection(V(0f, 0f, along * Stride * (1f - air) * isWalking))) + V(0f, up * High * isWalking - bounce, 0f);
        // Now and then one that taps.
        if (now.Step == VisitorStep.Stands && i == 1) foot += V(0f, 0.05f * Mathf.Max(0f, Mathf.Sin(now.Time * 9f)) * (Mathf.Repeat(now.Time, 3.7f) < 0.7f ? 1f : 0f), 0f);
        Vector3 way = foot - hinge;
        legs[i].localRotation = Quaternion.LookRotation(Vector3.Cross(Vector3.right, -way.normalized), -way.normalized);
        // The lower half slides out of the upper one, as long as it has to be.
        feet[i].localPosition = V(0f, -way.magnitude, 0f);
    }
}
