using System;
using UnityEngine;

// A joint that moves while he grows, with its place in the four stages of DemonPart.
[Serializable]
public struct DemonJoint
{
    public Transform Joint;
    public Vector3[] Places;

    public void Show(float danger) => Joint.localPosition = At(danger);

    // Share: how much it goes with his left side, see DemonHalf.
    public void Show(float right, float left, float share) => Joint.localPosition = Vector3.Lerp(At(right), At(left), share);

    public Vector3 At(float danger)
    {
        int k = danger < DemonPart.Stages[1] ? 0 : danger < DemonPart.Stages[2] ? 1 : 2;
        return Vector3.Lerp(Places[k], Places[k + 1], Mathf.InverseLerp(DemonPart.Stages[k], DemonPart.Stages[k + 1], danger));
    }
}
