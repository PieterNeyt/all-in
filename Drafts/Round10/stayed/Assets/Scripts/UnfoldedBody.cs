using UnityEngine;

// STUB with the final interface. Will be filled in by `stayed`.
public class UnfoldedBody : MonoBehaviour
{
    public const float OpenSeconds = 3.2f;
    public bool IsFrozen;
    public Transform Key;
    public Vector3 FaceAt => transform.position;
    public Vector3 HandAt(int i) => transform.position;
    public void Open(Walker copy, float amount) { }
    public void Go(Vector3 place, Vector3 normal, float speed, Vector3 look) { }
}
