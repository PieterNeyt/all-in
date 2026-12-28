using System;
using UnityEngine;

// The arm that lay in the wood of the tree, until it takes somebody's wrist.
[Serializable]
public class WoodsTrunkGrip
{
    // How long he is from shoulder to elbow and from elbow to wrist, as he was made.
    public const float Upper = 0.27f, Lower = 0.248f;

    // Upper arm, lower arm, hand, and two joints of every finger with the thumb last. All hang straight down when they are not turned.
    public Transform[] Bones;
    // Where his elbow and wrist lie in the wood, as seen from his shoulder.
    public Vector3 Elbow, Wrist;

    // Much: 0 in the wood, 1 around the wrist at this place, measured from his shoulder. Shake: how hard he holds on.
    public void Reach(Vector3 to, float much, float shake)
    {
        // He first tears himself up out of the wood and only then goes for you.
        float loose = Mathf.SmoothStep(0f, 1f, much / 0.35f), there = Mathf.SmoothStep(0f, 1f, (much - 0.25f) / 0.6f), shut = Mathf.SmoothStep(0f, 1f, (much - 0.8f) / 0.2f);
        // The hand holds from above, so the wrist stays before what it holds.
        Vector3 aim = Vector3.ClampMagnitude(to - 0.085f * to.normalized + Vector3.up * 0.03f, (Upper + Lower) * 0.985f), wrist = Vector3.Lerp(Wrist + Vector3.forward * (0.14f * loose), aim, there);
        wrist += new Vector3(Mathf.PerlinNoise1D(Time.time * 23f) - 0.5f, Mathf.PerlinNoise1D(Time.time * 27f + 9f) - 0.5f, 0f) * (0.02f * shake * much);
        Vector3 elbow = Vector3.Lerp(Elbow, Bent(wrist), loose);
        Quaternion rest = Quaternion.Euler(0f, 180f, 0f), upper = Quaternion.FromToRotation(Vector3.down, elbow) * rest, lower = Quaternion.FromToRotation(Vector3.down, wrist - elbow) * rest;
        Bones[0].localRotation = upper;
        Bones[1].localRotation = Quaternion.Inverse(upper) * lower;
        // The palm turns down over the wrist it takes.
        Bones[2].localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(lower) * Quaternion.LookRotation(Vector3.down, -(wrist - elbow).normalized), there);
        for (int finger = 0; finger < 5; finger++)
        {
            // Wide open on its way, and then shut one after the other.
            float open = Mathf.Lerp(14f, -16f, there), close = Mathf.Clamp01(shut * 1.6f - finger * 0.12f), bend = Mathf.Lerp(open, finger == 4 ? 34f : 62f, close);
            Bones[3 + finger * 2].localRotation = Quaternion.Euler(-bend, 0f, 0f);
            Bones[4 + finger * 2].localRotation = Quaternion.Euler(-Mathf.Lerp(18f, finger == 4 ? 40f : 70f, close), 0f, 0f);
        }
    }

    // Where the elbow has to be for the wrist to get there: out to his side and down.
    static Vector3 Bent(Vector3 wrist)
    {
        float far = Mathf.Max(wrist.magnitude, 0.05f), along = (Upper * Upper - Lower * Lower + far * far) / (2f * far), aside = Mathf.Sqrt(Mathf.Max(0f, Upper * Upper - along * along));
        Vector3 way = wrist / far, pole = Vector3.ProjectOnPlane(new Vector3(-1f, -0.45f, 0.1f), way).normalized;
        return way * along + pole * aside;
    }
}
