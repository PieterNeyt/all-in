using UnityEngine;

// The van on its road. Everything follows from the distance, so any moment can be shown.
public class Drive : MonoBehaviour
{
    const float Step = 2f, Behind = 9.5f, WheelRadius = 0.36f;

    public Vector3[] Road; // a point every two metres
    public Transform Sight;
    public Transform[] Wheels;

    public float Length => (Road.Length - 1) * Step;

    Vector3 At(float distance)
    {
        float t = Mathf.Clamp(distance / Step, 0f, Road.Length - 1.001f);
        return Vector3.Lerp(Road[(int)t], Road[(int)t + 1], t - (int)t);
    }

    static float Bump(float distance, float seed) => Mathf.PerlinNoise(distance * 0.12f, seed) - 0.5f;

    public void Place(float distance, float shake)
    {
        Vector3 back = At(distance - 1.6f), front = At(distance + 1.6f);
        if (distance + 1.6f > Length) front = At(Length) + (At(Length) - At(Length - 2f)).normalized * (distance + 1.6f - Length);
        transform.SetPositionAndRotation((back + front) / 2f + Vector3.up * Bump(distance, 0f) * shake * 0.08f, Quaternion.LookRotation(front - back) * Quaternion.Euler(Bump(distance, 0f) * shake * 2f, 0f, Bump(distance, 7f) * shake * 2.4f));
        foreach (Transform wheel in Wheels) wheel.localRotation = Quaternion.Euler(distance / WheelRadius * Mathf.Rad2Deg % 360f, 0f, 0f);
    }

    // The camera low on the road behind the van.
    public void Follow(Transform eye, float distance, float shake)
    {
        eye.position = Vector3.Lerp(At(distance - Behind), At(distance - Behind - 3f), 0.5f) + Vector3.up * (1.9f + Bump(distance, 0f) * shake * 0.05f);
        Vector3 van = transform.position + Vector3.up * 2.2f - eye.position, castle = Sight.position - eye.position;
        // Glances at the castle, but never loses the van.
        float glance = Mathf.Min(Vector3.Angle(van, castle) * 0.3f, 6f);
        eye.rotation = Quaternion.LookRotation(Vector3.RotateTowards(van.normalized, castle.normalized, glance * Mathf.Deg2Rad, 0f));
    }
}
