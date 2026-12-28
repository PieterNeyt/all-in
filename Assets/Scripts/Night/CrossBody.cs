using UnityEngine;

// Tied to a cross on the wall, arms up and legs apart along the planks: how he hangs, breathes and pulls. TiedKnot winds the ropes around exactly this.
// The cross is its foot against the wall; it looks into the room. Measures of the planks are those of MinionModels.
public static class CrossBody
{
    // Of the planks: where they cross, how far aside for every metre up, their front, and where a rope ends at most.
    const float Middle = 1.07f, Slope = 0.405f / 0.94f, Highest = 1.93f, Lowest = 0.2f;
    public const float Front = 0.112f;
    const float Bent = 0.9f, OffWood = 0.045f, Sinks = 0.05f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // How far his feet hang above the floor: whoever is small hangs higher.
    static float Lift(Walker body) => 0.08f + 0.5f * (Physique.Thin.Eye - Physique.Of(body.Who).Eye);

    // Below his eyes, in the places of the cross: there the player is.
    public static Vector3 Feet(Walker body) => V(0f, Lift(body), Front + Girth.Back(body));

    // How high his head comes.
    public static float Top(Walker body) => Lift(body) + Physique.Of(body.Who).Tall - 0.05f;

    // The knot before his belly, in the world.
    public static Vector3 Knot(Stance now, Walker body) => now.Hips + now.Turn * V(0f, TiedKnot.Belt, TiedBody.Belly(body, TiedKnot.Belt) + 0.03f);

    public static void Hang(Stance to, Walker body, Transform cross, in TiedBody.Effort now)
    {
        float tight = Mathf.Abs(now.Pull), twist = now.Pull * tight, breath = Mathf.Sin(now.Time * 1.9f), shiver = tight * tight * Mathf.Sin(now.Time * 47f);
        to.Turn = cross.rotation * Quaternion.Euler(3f - 0.7f * breath + 5f * tight, 6f * twist, -4f * twist);
        to.Hips = cross.TransformPoint(Feet(body) + V(twist * 0.04f + 0.002f * shiver, TiedBody.HipsHigh(body) - Sinks + 0.02f * tight, 0.02f + 0.03f * tight));
        to.Head = to.Turn;
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i), tugs = tight * Mathf.Clamp01(0.4f + side * now.Pull);
            Vector3 shoulder = cross.InverseTransformPoint(to.Shoulder(body, i)), hip = cross.InverseTransformPoint(to.Hip(body, i));
            Vector3 wrist = OnPlank(shoulder, side, body.ArmLength * Bent, 1f) + V(-side * 0.012f, -0.02f, 0.03f) * tugs + V(0f, 0.003f, 0f) * shiver, along = (wrist - shoulder).normalized;
            to.Wrists[i] = cross.TransformPoint(wrist);
            to.Elbows[i] = cross.TransformDirection(V(side * 0.7f, -0.35f, 0.5f));
            to.Hands[i] = cross.rotation * Palm(side, along) * Quaternion.Euler(-12f * tugs, 25f * twist, 0f);
            to.Ankles[i] = cross.TransformPoint(OnPlank(hip, side, TiedBody.LegOf(body) * 0.985f, -1f));
            to.Knees[i] = cross.TransformDirection(V(side * 0.35f, 0f, 1f));
            to.Feet[i] = cross.rotation * Quaternion.Euler(28f - 14f * tight * Mathf.Max(0f, Mathf.Sin(now.Time * 5.5f + i * Mathf.PI)), side * 22f, 0f);
        }
    }

    // The palm to the room, the thumb to the head, and the fingers go on along the arm.
    static Quaternion Palm(float side, Vector3 along) => Quaternion.LookRotation(Vector3.ProjectOnPlane(V(-side, 0f, 0.25f), along), -along);

    // By his wrists before the cross, just before he is on it. Faces is where his chest looks.
    public static void Dangle(Stance to, Walker body, Transform cross, Quaternion faces)
    {
        to.Turn = to.Head = faces;
        to.Hips = cross.TransformPoint(Feet(body) + V(0f, TiedBody.HipsHigh(body) - Sinks, 0.3f));
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i);
            to.Wrists[i] = to.Shoulder(body, i) + faces * V(-side * 0.1f, 1f, 0.1f).normalized * (body.ArmLength * Bent);
            to.Elbows[i] = faces * V(side, 0f, 0.4f);
            to.Hands[i] = faces * Palm(side, Vector3.up);
            to.Ankles[i] = to.Hip(body, i) + Vector3.down * (TiedBody.LegOf(body) * 0.97f);
            to.Knees[i] = faces * Vector3.forward;
            to.Feet[i] = faces * Quaternion.Euler(28f, side * 10f, 0f);
        }
    }

    // The place on his plank this far from a joint, up or down. Never past its end.
    static Vector3 OnPlank(Vector3 joint, float side, float far, float way)
    {
        float deep = Front + OffWood - joint.z, a = side * way * Slope * (joint.y - Middle) - joint.x, b = side * way * Slope, square = 1f + b * b;
        float further = (-a * b + way * Mathf.Sqrt(Mathf.Max(0f, a * a * b * b - square * (a * a + deep * deep - far * far)))) / square, y = Mathf.Clamp(joint.y + further, Lowest, Highest);
        return V(side * way * Slope * (y - Middle), y, Front + OffWood);
    }
}
