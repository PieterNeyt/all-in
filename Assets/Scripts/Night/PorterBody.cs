using System.Collections.Generic;
using UnityEngine;

// The parts of the porter and how he stands behind his desk. Everything in the space of the desk: guests are at +z.
public class PorterBody
{
    const float Behind = -0.85f, Forward = 0.2f, Upright = 20f, Over = 50f, MostTurn = 150f;

    // How far below his place he is, how far he leans over the desk, how much his head is up, how it hangs aside and how far it is turned round, in degrees.
    public float Down, Lean, HeadUp = 1f, Tilt, Twist;
    // From 0 to 1: his left elbow beside him, or straight up.
    public float Raised;
    // In the world.
    public Vector3 LooksAt;
    public readonly Vector3[] Wrists = new Vector3[2], Fingers = new Vector3[2], Palms = new Vector3[2];

    readonly Transform root, chest, neck;
    readonly Transform[] uppers = new Transform[2], lowers = new Transform[2], hands = new Transform[2];
    readonly float upper, lower;
    public readonly Transform Head;

    // How fast he moves, in metres a second: so loud are his keys.
    public float Stir { get; private set; }

    // Bundles of keys with their hook at the origin, and where each hook was a moment ago.
    readonly List<Transform> bundles = new List<Transform>();
    readonly List<Vector3> trails = new List<Vector3>();
    readonly Vector3[] before = new Vector3[4];
    float swung;

    public PorterBody(Transform figure)
    {
        root = figure;
        chest = figure.Find("Hips/Chest");
        neck = chest.Find("Neck");
        Head = neck.Find("Head");
        foreach (Transform part in chest) if (part.name.StartsWith("Keys ")) bundles.Add(part);
        foreach (Transform one in bundles) trails.Add(InDesk(one.position));
        for (int i = 0; i < 2; i++)
        {
            string side = i == 0 ? " L" : " R";
            uppers[i] = chest.Find("Upper arm" + side);
            lowers[i] = uppers[i].Find("Lower arm" + side);
            hands[i] = lowers[i].Find("Hand" + side);
        }
        (upper, lower) = (lowers[0].localPosition.magnitude, hands[0].localPosition.magnitude);
    }

    public Transform Hand(int i) => hands[i];

    public Vector3 InDesk(Vector3 world) => root.parent.InverseTransformPoint(world);
    public Vector3 InWorld(Vector3 desk) => root.parent.TransformPoint(desk);

    // After Put. The keys hang straight down, stay behind when he moves, and tremble on for a moment.
    public void Swing(float delta)
    {
        if (delta <= 0f) return;
        Vector3[] now = { InDesk(chest.TransformPoint(0f, 0.6f, 0f)), InDesk(Head.TransformPoint(0f, 0.1f, 0.3f)), Wrists[0], Wrists[1] };
        float fast = 0f;
        for (int i = 0; i < now.Length; i++) (fast, before[i]) = (Mathf.Max(fast, (now[i] - before[i]).magnitude / delta), now[i]);
        Stir = Mathf.Lerp(Stir, Mathf.Min(fast, 3f), 1f - Mathf.Exp(-(fast > Stir ? 14f : 2.5f) * delta));
        swung += delta;
        for (int i = 0; i < bundles.Count; i++)
        {
            Vector3 hook = InDesk(bundles[i].position);
            trails[i] = Vector3.Lerp(trails[i], hook, 1f - Mathf.Exp(-6f * delta));
            Vector3 behind = Vector3.ClampMagnitude(trails[i] - hook, 0.12f) * 260f;
            float trembles = 5f * Mathf.Min(Stir, 1.5f) * Mathf.Sin(swung * (8.5f + i * 0.7f) + i * 2f);
            bundles[i].rotation = root.parent.rotation * Quaternion.Euler(trembles - behind.z, 0f, behind.x + trembles * 0.7f);
        }
    }

    public void Put()
    {
        Transform desk = root.parent;
        // As straight as a pole and a bit further back while he is behind the edge: else his head would go through it.
        float bow = Mathf.InverseLerp(-0.7f, -0.1f, Down);
        root.localPosition = new Vector3(0f, Down, Behind + Forward * Lean - 0.1f * (1f - bow));
        chest.localRotation = Quaternion.Euler(Mathf.Lerp(Upright, Over, Lean) * bow, 0f, 0f);
        neck.localRotation = Quaternion.Euler(Mathf.Lerp(28f, 8f, Lean) * bow, 0f, 0f);
        Vector3 way = desk.InverseTransformDirection(LooksAt - Head.position);
        float yaw = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -MostTurn, MostTurn), pitch = -Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg;
        Head.rotation = desk.rotation * Quaternion.Slerp(Quaternion.Euler(85f, 0f, 0f), Quaternion.Euler(Mathf.Clamp(pitch, -50f, 60f), yaw + Twist, Tilt), HeadUp);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Vector3 to = chest.InverseTransformPoint(desk.TransformPoint(Wrists[i])) - uppers[i].localPosition, pole = chest.InverseTransformDirection(desk.TransformDirection(Vector3.Lerp(new Vector3(side, 0.7f, -0.3f), new Vector3(0.3f, 1f, 0f), i == 0 ? Raised : 0f)));
            Reaching.Solve(to, pole, upper, lower, out Quaternion first, out Quaternion second);
            (uppers[i].localRotation, lowers[i].localRotation) = (first, second);
            Vector3 x = -side * Palms[i], y = -Fingers[i];
            hands[i].rotation = desk.rotation * Quaternion.LookRotation(Vector3.Cross(x, y), y);
        }
    }
}
