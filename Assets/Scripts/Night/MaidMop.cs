using UnityEngine;

// The mop: a stick, and strings that hang, drag behind and lie down on a floor.
public class MaidMop
{
    public const float Long = 1.42f, Strings = 0.27f;
    // How high the strings are tied above the floor that they lie on.
    public const float High = 0.075f;
    const float Late = 9f, Wide = 2.4f;

    public readonly Transform Root;
    readonly Transform ends;
    Vector3 hangs;

    public Vector3 At => Root.position;
    public Vector3 Up => Root.up;

    public MaidMop(Transform root) => (Root, ends) = (root, root.Find("Ends"));

    public Vector3 On(float metres) => Root.position + Root.up * metres;

    public void Begin(Vector3 at, Vector3 up)
    {
        Root.SetPositionAndRotation(at, Quaternion.FromToRotation(Vector3.up, up));
        hangs = at + Vector3.down * Strings;
    }

    public void Carry(Matrix4x4 by) => hangs = by.MultiplyPoint3x4(hangs);

    // Lies: how much of its weight is on the floor, from 0 to 1.
    public void Put(Vector3 at, Vector3 up, Vector3 front, float lies, float delta)
    {
        Root.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.ProjectOnPlane(front, up), up));
        Vector3 rests = at + Vector3.down * Mathf.Lerp(Strings, High - 0.018f, lies);
        hangs = Vector3.Lerp(hangs, rests, 1f - Mathf.Exp(-Late * delta));
        Vector3 drags = Vector3.ClampMagnitude(hangs - rests, Mathf.Lerp(0.12f, 0.15f, lies));
        hangs = rests + drags;
        if (lies > 0.5f) hangs.y = rests.y;
        ends.SetPositionAndRotation(hangs, Quaternion.LookRotation(Vector3.ProjectOnPlane(front, Vector3.up).normalized));
        ends.localScale = new Vector3(Mathf.Lerp(1f, Wide, lies), Mathf.Lerp(1f, 0.25f, lies), Mathf.Lerp(1f, Wide, lies));
    }
}
