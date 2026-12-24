using UnityEngine;

public enum StayedPose : byte { Sit, Stand, Reach }

// STUB with the final interface. Will be filled in by `stayed`.
public class StayedBody : MonoBehaviour
{
    public Vector3 HandAt;
    [Range(0f, 1f)] public float Bare, Breath = 1f;
    public Vector3 FaceAt => transform.position + Vector3.up * 1.5f;
    public Vector3 MouthAt => FaceAt;
    public Vector3 Fingers => transform.position + Vector3.up;
    public bool IsBreathingIn => false;
    public void Show(StayedPose pose, float amount, Vector3 lookAt) { }
    public void Wear(Transform face) { }
}
