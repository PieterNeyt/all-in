using UnityEngine;

// Keeps turning, such as birds around a tower.
public class Turning : MonoBehaviour
{
    public float DegreesPerSecond = 12f;

    void Update() => transform.Rotate(0f, DegreesPerSecond * Time.deltaTime, 0f);
}
