using System;
using UnityEngine;

// One hand of your own whose fingers can become far too long. Wrist at the origin, fingers along -y, thumb in front (+z), as the hands of People.
public class TripHand : MonoBehaviour
{
    [Serializable]
    public struct Finger
    {
        // Where it begins, and which way it was made.
        public Vector3 Root, Way;
        // In a row from the palm to the tip, all of them children of the hand, and the torn skin at the end.
        public Transform[] Joints;
        public Transform Rim;
        // Metres of every bone when it is as long as it gets, and how much of that an ordinary finger has.
        public float[] Lengths;
        public float Ordinary;
    }

    public SkinnedMeshRenderer Skin;
    // First finger to little finger, and the thumb.
    public Finger[] Fingers;

    // Every bone from one point to the next. Points in the hand, one more than there are bones. Back: where the back of the finger is. Ordinary: 1 before it began to grow.
    public void Bend(int finger, Vector3[] points, Vector3 back, float ordinary, float rim)
    {
        Skin.SetBlendShapeWeight(finger, 100f * ordinary);
        Finger one = Fingers[finger];
        for (int i = 0; i < one.Joints.Length; i++)
        {
            Vector3 along = points[i + 1] - points[i];
            one.Joints[i].SetLocalPositionAndRotation(points[i], Quaternion.LookRotation(Vector3.ProjectOnPlane(back, along), -along));
            one.Joints[i].localScale = new Vector3(1f, along.magnitude / one.Lengths[i], 1f);
        }
        Transform last = one.Joints[one.Joints.Length - 1];
        one.Rim.SetLocalPositionAndRotation(points[points.Length - 1], last.localRotation);
        one.Rim.localScale = Vector3.one * Mathf.Max(0.001f, rim);
    }
}
