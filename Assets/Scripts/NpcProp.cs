using System.Collections.Generic;
using UnityEngine;

// A small thing that a friend picks up for one bit, such as the candlestick that is a dumbbell. Goes back to its place as soon as nobody carries it.
// After NpcBody, which carries it. Every machine moves its own.
[DefaultExecutionOrder(31)]
public class NpcProp : MonoBehaviour
{
    const float GoesBack = 0.4f, TurnsIn = 0.45f;

    static readonly List<NpcProp> all = new List<NpcProp>();

    public NpcAct For;
    public Vector3 Grip; // where the hand goes, in the thing itself
    // A case hangs straight down, whatever the hand does.
    public bool Hangs;
    public Quaternion InHand = Quaternion.identity;

    Vector3 home, from;
    Quaternion homeTurn, fromTurn;
    float back = 1f, held;
    bool isCarried;

    Vector3 GripAt(Quaternion turn) => turn * Vector3.Scale(Grip, transform.lossyScale);
    Vector3 Home => transform.parent == null ? home : transform.parent.TransformPoint(home);
    Quaternion HomeTurn => transform.parent == null ? homeTurn : transform.parent.rotation * homeTurn;
    public Vector3 HomeGrip => Home + GripAt(HomeTurn);

    void Awake() => (home, homeTurn) = (transform.localPosition, transform.localRotation);
    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    public static NpcProp Nearest(NpcAct act, Vector3 place, float within)
    {
        NpcProp best = null;
        foreach (NpcProp one in all)
        {
            float far = (one.transform.position - place).magnitude;
            if (one.For == act && far < within) (best, within) = (one, far);
        }
        return best;
    }

    // Every frame, as long as it is held. The heading is that of whoever holds it.
    public void Carry(Vector3 palm, Quaternion hand, Quaternion heading)
    {
        held += Time.deltaTime;
        Quaternion turn = Quaternion.Slerp(HomeTurn, Hangs ? heading : hand * InHand, Mathf.SmoothStep(0f, 1f, held / TurnsIn));
        transform.SetPositionAndRotation(palm - GripAt(turn), turn);
        (isCarried, back) = (true, 0f);
        (from, fromTurn) = (transform.localPosition, transform.localRotation);
    }

    void LateUpdate()
    {
        if (!isCarried)
        {
            held = 0f;
            if (back < 1f)
            {
                back = Mathf.Min(1f, back + Time.deltaTime / GoesBack);
                float t = Mathf.SmoothStep(0f, 1f, back);
                transform.localPosition = Vector3.Lerp(from, home, t);
                transform.localRotation = Quaternion.Slerp(fromTurn, homeTurn, t);
            }
        }
        isCarried = false;
    }
}
