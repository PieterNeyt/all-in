using System;
using UnityEngine;

public enum StashKind : byte { Open, Inside, Below, Behind }

// Owner of the type: loot. The rooms put 30 of these in every room prefab, as children of Spots, with the loot point as their own transform.
// Inside and most of Below and Behind have a Lid that turns or slides away with one click. The Lid is a child, with a solid.
public class Stash : MonoBehaviour, IUsable
{
    const float Takes = 0.45f;

    public int Number;
    public StashKind Kind;
    public Size Most;
    // The part that moves; none for a place without one.
    public Transform Lid;
    // How the Lid stands when it is open, in its own rest: degrees, and metres along its own axes.
    public Vector3 OpenTurn, OpenShift;
    // How far it can be heard when it opens, in metres; 0 for silent.
    public float Heard;
    // What lies here comes along with the Lid.
    public bool IsDrawer;

    [NonSerialized] public bool IsOpen;
    [NonSerialized] public int Room = -1;

    Vector3 restAt;
    Quaternion restTurn;
    float open;
    bool hasRest;

    // From 0 to 1.
    public float Opened => open;
    // Nothing of what lies in it can be seen.
    public bool IsDark => Lid != null && Kind == StashKind.Inside && open == 0f;
    // How far a drawer has carried what lies in it, in the world.
    public Vector3 Moved => IsDrawer && hasRest ? Lid.position - Lid.parent.TransformPoint(restAt) : Vector3.zero;

    public string Prompt => Lid == null ? "" : Kind == StashKind.Below ? IsOpen ? "Put back" : "Look under" : Kind == StashKind.Behind ? IsOpen ? "Put back" : "Look behind" : IsOpen ? "Close" : "Open";
    public void Use(Player player) => Bags.Now.Turn(this);

    void Awake() => enabled = false;

    // The same on every computer; Bags tells it.
    public void Show(bool isOpen, bool atOnce)
    {
        if (!hasRest) (restAt, restTurn, hasRest) = (Lid.localPosition, Lid.localRotation, true);
        IsOpen = isOpen;
        if (atOnce) Pose(isOpen ? 1f : 0f);
        else enabled = true;
    }

    void Update()
    {
        Pose(Mathf.MoveTowards(open, IsOpen ? 1f : 0f, Time.deltaTime / Takes));
        enabled = open != (IsOpen ? 1f : 0f);
    }

    void Pose(float now)
    {
        open = now;
        float t = Mathf.SmoothStep(0f, 1f, open);
        Lid.localPosition = restAt + restTurn * (OpenShift * t);
        Lid.localRotation = restTurn * Quaternion.Euler(OpenTurn * t);
    }
}
