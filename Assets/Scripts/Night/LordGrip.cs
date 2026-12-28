using UnityEngine;

// A hand of the lord exactly around something in the world, after Lord.Show. His arm is only so long: Gap says what is left between them.
public static class LordGrip
{
    // The middle of a closed hand, seen from the wrist.
    static readonly Vector3 Hollow = new Vector3(0f, -0.15f, 0.05f);

    public static Vector3 At(int i) => Lord.Now.Bones.Arms[i].End.TransformPoint(Hollow);

    // Fingers and palm are ways in the world. Much: how far he has it already, from 0 to 1.
    public static void Take(int i, Vector3 at, Vector3 fingers, Vector3 palm, float much = 1f)
    {
        if (much <= 0f) return;
        Transform body = Lord.Now.transform;
        Walker.Limb arm = Lord.Now.Bones.Arms[i];
        fingers = Vector3.Slerp(-arm.End.up, fingers.normalized, much);
        Quaternion hand = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.Slerp(arm.End.forward, palm.normalized, much), fingers), -fingers);
        Vector3 wrist = Vector3.Lerp(arm.End.position, at - hand * Hollow, much);
        arm.Reach(wrist, body.rotation * new Vector3(i == 0 ? -0.9f : 0.9f, -0.35f, -0.5f), body.forward);
        // The lower arm turns along with the hand, or the skin at the wrist would be wrung.
        Vector3 low = (arm.End.position - arm.Lower.position).normalized;
        Vector3 turned = Quaternion.FromToRotation(fingers, low) * hand * Vector3.forward;
        arm.Lower.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.Slerp(Vector3.ProjectOnPlane(arm.Upper.forward, low), turned, 0.7f), low), -low);
        arm.End.rotation = hand;
    }

    public static float Gap(int i, Vector3 at) => (At(i) - at).magnitude;
}
