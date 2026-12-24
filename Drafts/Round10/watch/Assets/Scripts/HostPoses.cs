using UnityEngine;

// How the host sits, leans, peeps, lies and stands around where somebody can see him from far. After Gait and before the sound, on every machine.
// All places are seen from his own floor, z the way he faces.
public static class HostPoses
{
    // Of a railing, and of a low wall that only his fingers come over.
    const float Rail = 1.14f, Wall = 1.33f, Neck = 1.55f;
    static readonly Seating.Shape shape = new Seating.Shape();

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static float Side(int i) => i == 0 ? -1f : 1f;

    // The others are up to HostActor.
    public static bool IsOne(Gesture pose) => pose >= Gesture.Sit;

    // The middle of what there is to see of him, to look for with a ray.
    public static Vector3 FaceOf(Gesture pose) => pose switch
    {
        Gesture.Sit => V(0f, 1.46f, 0.02f),
        Gesture.SitOwn => V(0f, 1.55f, 0.02f),
        Gesture.Lean => V(0f, 1.74f, 0.27f),
        Gesture.PeepLeft => V(-0.36f, 1.78f, 0.08f),
        Gesture.PeepRight => V(0.36f, 1.78f, 0.08f),
        Gesture.Hands => V(0f, Wall + 0.05f, 0.3f),
        Gesture.Lie => V(0f, 0.24f, 0.25f),
        _ => V(0f, 1.85f, 0.1f),
    };

    public static void Show(Walker walker, Gesture pose, Vector3 floor, float turn, Quaternion head)
    {
        Quaternion heading = Quaternion.Euler(0f, turn, 0f);
        if (pose == Gesture.Sit || pose == Gesture.SitOwn)
        {
            walker.transform.SetPositionAndRotation(floor, heading);
            walker.Head.rotation = head;
            Seating.Work(shape, walker, pose == Gesture.Sit ? SeatKind.Soft : SeatKind.Dining, floor, heading, Seating.LookOf(walker, turn), 0f);
            shape.Put(walker);
            // Only the seat has a table in front of it, he has not: his hands lie on his knees.
            for (int i = 0; i < 2; i++) Put(walker, i, walker.Legs[i].Lower.position + heading * V(Side(i) * -0.01f, 0.1f, -0.07f), heading * V(Side(i) * 0.6f, 0f, -1f), Quaternion.Euler(-78f, 0f, 0f));
            return;
        }

        if (pose == Gesture.Lie)
        {
            // Flat on his belly with his cheek on the floor, and one hand further forward than the rest of him.
            walker.Stand(floor, heading, floor + heading * V(walker.Apart(0), 0f, 0f), floor + heading * V(walker.Apart(1), 0f, 0f), Quaternion.identity);
            for (int i = 0; i < 2; i++) Put(walker, i, walker.Hanging(i), heading * Vector3.back, Quaternion.identity);
            walker.transform.SetPositionAndRotation(floor + heading * V(0f, 0.15f, -Neck), heading * Quaternion.Euler(90f, 0f, 0f));
            walker.Head.rotation = head * Quaternion.Euler(0f, 0f, 68f);
            walker.Arms[1].Reach(floor + heading * V(0.3f, 0.05f, 0.3f), Vector3.up + heading * Vector3.right, Vector3.up);
            walker.Arms[1].End.rotation = heading * Quaternion.Euler(-88f, 0f, 0f);
            return;
        }

        (Quaternion body, float low) = pose switch
        {
            Gesture.Lean => (Quaternion.Euler(24f, 0f, 0f), 0.06f),
            Gesture.PeepLeft => (Quaternion.Euler(3f, 0f, 19f), 0.03f),
            Gesture.PeepRight => (Quaternion.Euler(3f, 0f, -19f), 0.03f),
            Gesture.Hands => (Quaternion.Euler(12f, 0f, 0f), 0.62f),
            _ => (Quaternion.identity, 0f),
        };
        walker.Stand(floor, heading, floor + heading * V(walker.Apart(0), 0f, 0f), floor + heading * V(walker.Apart(1), 0f, 0f), body, -low);
        // From behind you cannot see whether he knows that you are there.
        walker.Head.rotation = pose == Gesture.Back ? heading * Quaternion.Euler(0f, 0f, 7f) : head;
        for (int i = 0; i < 2; i++)
        {
            float side = Side(i);
            switch (pose)
            {
                case Gesture.Lean:
                    Put(walker, i, floor + heading * V(side * 0.21f, Rail + 0.03f, 0.42f), heading * V(side, -0.7f, -0.3f), Quaternion.Euler(-82f, side * -24f, 0f));
                    break;
                // One hand holds on to the edge that he comes out from behind.
                case Gesture.PeepLeft when i == 0:
                case Gesture.PeepRight when i == 1:
                    Put(walker, i, floor + heading * V(side * 0.3f, 1.3f, 0.24f), heading * V(side * -0.4f, -1f, -0.4f), Quaternion.Euler(-160f, 0f, 0f));
                    break;
                case Gesture.Hands:
                    Put(walker, i, floor + heading * V(side * 0.17f, Wall, 0.3f), heading * V(side, -1f, -0.3f), Quaternion.Euler(-75f, 0f, 0f));
                    break;
                default:
                    Put(walker, i, walker.Hanging(i), heading * Vector3.back, Quaternion.identity);
                    break;
            }
        }
    }

    // The hand model hangs with its fingers down, so its turn is told from there.
    static void Put(Walker walker, int i, Vector3 hand, Vector3 elbow, Quaternion turn)
    {
        walker.Arms[i].Reach(hand, elbow, walker.transform.forward);
        walker.Arms[i].End.rotation = walker.transform.rotation * turn;
    }
}
